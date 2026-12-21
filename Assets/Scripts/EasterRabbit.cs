using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Una única coneja recorre los huevos activos del piso. No huye del jugador:
/// sus saltos cortos entre centros de celdas lo llevan de un huevo al
/// siguiente y, cuando queda uno, patrulla las celdas cercanas.
/// </summary>
public class EasterRabbit : MonoBehaviour, IFreezable, IVortexSuckable, IKnockbackable
{
    private const int MaxHealthPoints = 333;
    private const float HopDuration = 0.12f;
    private const float MinimumWebHopSpeed = 0.15f;
    private const float HopHeight = 0.32f;
    private const float MinHopPause = 0.14f;

    // ====================== EL MODO HUIDA ======================
    //
    // Pedido: "cuando esta reciba de forma consecutiva + de 3 golpes de daño,
    // debe poder brincar saltándose hasta 1 losa del piso (...) si la coneja
    // recibe esos 3 golpes de manera muy rápida, significa que está en
    // peligro y ella toma modo huida (...) por si es atrapada en una horda de
    // escarabajos o es acorralada".
    //
    // MÁS DE 3, y seguidos: el cuarto golpe dentro de la ventana es el que la
    // dispara. Sin ventana, cuatro golpes repartidos en toda la partida la
    // pondrían a huir de nada.

    /// <summary>Cuántos golpes seguidos hacen falta.</summary>
    private const int PanicHits = 4;

    /// <summary>Cuánto puede pasar entre un golpe y el siguiente para que
    /// cuenten como seguidos. Más que eso y la cuenta vuelve a cero: dos
    /// golpes separados por dos segundos son dos accidentes, no una paliza.</summary>
    private const float PanicWindow = 1.6f;

    /// <summary>Cuánto dura la huida. Lo suficiente para cruzar una horda y
    /// no tanto como para que la coneja deje de hacer lo suyo.</summary>
    private const float PanicSeconds = 3.5f;

    /// <summary>El salto de huida: más alto y más rápido que el de siempre.
    /// Lo alto es lo que lo hace leerse como un brinco de verdad y no como la
    /// misma coneja caminando apurada.</summary>
    private const float PanicHopHeight = 0.72f;
    private const float PanicHopSpeed = 1.9f;
    private const float MaxHopPause = 0.32f;
    private const float MinEggPause = 0.45f;
    private const float MaxEggPause = 0.9f;
    private const int RouteCurveAttempts = 10;

    private static EasterRabbit current;

    public static EasterRabbit Companion
    {
        get { return current != null && current.IsCompanion ? current : null; }
    }

    private SpriteRenderer art;
    private Transform visual;
    private Tilemap[] obstacleTilemaps;
    private Tilemap grid;
    private System.Random random;
    private readonly List<Vector2> route = new List<Vector2>(64);
    private readonly HashSet<int> visitedEggs = new HashSet<int>();

    private SecretEgg targetEgg;
    private Vector3Int plannedEggCell;
    private int routeIndex;
    private int frame;
    private float waitTimer;
    private bool waitingForNextDecision;
    private bool hopping;

    /// <summary>Lo que queda de huida, los golpes seguidos que lleva y cuándo
    /// fue el último.</summary>
    private float panicRemaining;
    private int consecutiveHits;
    private float lastHitAt = -99f;

    /// <summary>La invulnerabilidad que tenía antes del brinco, para
    /// devolverla tal cual. Es el mismo recaudo que toma el vórtice (ver
    /// `vortexWasInvulnerable`): pisarla con un `false` fijo le sacaría al
    /// vórtice la suya.</summary>
    private bool panicWasInvulnerable;

    /// <summary>Si está huyendo. Es lo que leen el paso y el salto.</summary>
    private bool Panicking => panicRemaining > 0f;
    private Health health;
    private Collider2D damageCollider;
    private Color artColor = Color.white;
    private float hitFlashTimer;
    private float frozenSeconds;
    private float freezeProcCooldown;
    private float knockbackRemaining;
    private Vector2 knockbackVelocity;
    private bool vortexCaught;
    private bool vortexWasInvulnerable;
    private bool vortexWasTrigger;
    private bool rescuing;
    private bool permanentLossHandled;
    private RescueKind rescueKind;
    private int vortexRescueCount;
    private int fallRescueCount;

    private enum RescueKind { None, Vortex }

    /// <summary>Reemplaza cualquier coneja residual y crea una para los huevos
    /// activos. El orden de visita y las curvas varían por piso/partida.</summary>
    // ====================== EL MISMO CONEJO, OTRO TRABAJO ======================
    //
    // Al final del tutorial el Gato presenta a la coneja y ella se queda
    // acompaniando al jugador (ver `RooftopTutorial`). Es ESTA coneja, no
    // uno nuevo: mismo dibujo, mismos saltos, misma forma de deambular.
    //
    // Lo unico que cambia es alrededor de QUE deambula. Cuando solo queda un
    // huevo, esta coneja ya patrulla a su alrededor en vez de ir a buscar
    // otro (ver `ChooseNextDestination`); en modo acompaniante hace
    // exactamente eso, pero el punto de referencia es el jugador.
    //
    // Por eso no hay un segundo script de coneja: habria sido copiar el
    // salto, la ruta curva y la animacion para cambiar una sola linea.
    private Transform companionAnchor;

    public bool IsCompanion => companionAnchor != null;

    /// <summary>La coneja que el Gato presenta. Aparece donde se
    /// hizo el cambio y se queda dando vueltas alrededor de `follow`.</summary>
    public static EasterRabbit SpawnAsCompanion(Vector2 at, Transform follow)
    {
        GameObject obj = new GameObject("ConejaAcompaniante");
        obj.transform.position = at;

        EasterRabbit rabbit = obj.AddComponent<EasterRabbit>();
        rabbit.BuildBody();
        rabbit.companionAnchor = follow;

        // El botiquin que la sigue cuando esta malherida. Se agrega aca y no
        // en la escena para que no dependa de que nadie se acuerde de
        // arrastrarlo, igual que el resto de las piezas del jugador (ver
        // `PlayerController.Awake`). Es UNO para toda la partida: se cuida
        // solo de no duplicarse.
        RabbitHealButton.Ensure();
        rabbit.random = new System.Random(Random.Range(0, int.MaxValue));
        current = rabbit;

        rabbit.AttachAllyBar();

        return rabbit;
    }

    /// <summary>La barra verde de aliado.
    ///
    /// SIN ELLA NO SE LEE COMO QUE AYUDA: una coneja blanca dando vueltas es
    /// decorado. El verde es como este juego dice "esto esta de tu lado"
    /// (ver el comentario de `GoblinAI.allyHealthBarColor`), asi que ponerle
    /// la misma barra lo mete en esa categoria sin una sola palabra.</summary>
    private void AttachAllyBar()
    {
        GameObject barObject = new GameObject("BarraAliado");
        barObject.transform.SetParent(transform, false);
        barObject.transform.localPosition = new Vector3(0f, 0.42f, -0.2f);
        barObject.transform.localScale = new Vector3(0.5f, 0.07f, 1f);

        SpriteRenderer barArt = barObject.AddComponent<SpriteRenderer>();

        // Un pixel solido estirado, como todas las barras del juego. (El
        // primer intento uso el sprite de la propia coneja de relleno, que se
        // veia como un conejito aplastado flotando sobre su cabeza.)
        barArt.sprite = SolidPixel;
        barArt.color = new Color(0.35f, 0.9f, 0.45f);
        barArt.sortingOrder = GroundDepth.GroundOrder + 6;

        WorldHealthBar bar = barObject.AddComponent<WorldHealthBar>();
        bar.Setup(health, barObject.transform);
    }

    /// <summary>El cuerpo, compartido por los dos modos de nacer.</summary>
    private static Sprite solidPixel;

    private static Sprite SolidPixel
    {
        get
        {
            if (solidPixel != null) return solidPixel;

            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white);
            tex.filterMode = FilterMode.Point;
            tex.Apply();

            solidPixel = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f), 1f);

            return solidPixel;
        }
    }

    private void BuildBody()
    {
        visual = new GameObject("Dibujo").transform;
        visual.SetParent(transform, false);

        art = visual.gameObject.AddComponent<SpriteRenderer>();
        art.sprite = RabbitSpriteFactory.Idle;
        artColor = art.color;

        // ====================== VA POR DEBAJO DE TODO LO QUE CAMINA ======================
        //
        // Estaba en `GroundOrder + 1`, o sea POR ENCIMA de enemigos y
        // aliados: un bicho chiquito tapando a un goblin se ve mal y encima
        // confunde sobre quien esta delante de quien. Es chico, va atras.
        art.sortingOrder = GroundDepth.GroundOrder - 1;
        art.spriteSortPoint = SpriteSortPoint.Pivot;

        BuildGroundShadow();

        // EL FUEGO DEL PISO NO LE HACE NADA (L2-19). `FireImmune` es la marca
        // que ya respetan `BurningEffect` y `FirePatch`, la misma que usa la
        // Araña de Lava: una línea en vez de una excepción nueva en cada sitio
        // donde el juego quema a alguien. Lo que sí la alcanza —una bola que
        // le cae encima— entra por otro lado, ver `HandleFireIgnited`.
        gameObject.AddComponent<FireImmune>();

        health = gameObject.AddComponent<Health>();
        health.SetMaxHealth(MaxHealthPoints);
        health.OnDamaged.AddListener(HandleDamaged);
        health.OnDied.AddListener(HandleDied);

        CircleCollider2D damage = gameObject.AddComponent<CircleCollider2D>();
        damageCollider = damage;
        damage.isTrigger = true;
        damage.radius = 0.18f;

        obstacleTilemaps = FindObstacleTilemaps();
        grid = obstacleTilemaps != null && obstacleTilemaps.Length > 0
            ? obstacleTilemaps[0]
            : null;
    }

    // ====================== LA SOMBRA DEL PISO ======================
    //
    // El óvalo oscuro que ya tienen el jugador y los goblins. La coneja era
    // la única cosa viva del piso que no lo tenía, y por eso se veía
    // despegada del suelo — flotando, aunque camine.
    //
    // NO REEMPLAZA LA SOMBRA GRIS DEL SPRITE, pedido explícito: esa es parte
    // del dibujo y cuenta el volumen del cuerpo. Esta cuenta otra cosa —
    // dónde se apoya— y por eso las dos conviven.

    /// <summary>Lo ancho y lo alto del óvalo.
    ///
    /// El sprite mide 16 píxeles por unidad. Su silueta visible ocupa unos 11
    /// píxeles de ancho; 0.58 unidades deja una sombra de unos 9 píxeles,
    /// debajo de casi todo el cuerpo. El ancho anterior, 0.26, apenas daba 4
    /// píxeles y parecía una mancha suelta en vez de la sombra de la coneja.</summary>
    private const float ShadowWidth = 0.58f;
    private const float ShadowHeight = 0.11f;

    /// <summary>Dónde van las patas, medido en el sprite.
    ///
    /// ====================== ESTO ESTABA MAL Y SE VEÍA ======================
    ///
    /// Reporte: "la sombra queda separada de ella como si flotara" parada en
    /// el piso. Estaba en 0.27 porque lo saqué del pivote (30% del alto) sin
    /// mirar el dibujo. Pero el pivote no es el piso: el sprite tiene 16
    /// píxeles, el pivote cae en la fila 4.8, y la fila más baja que
    /// `RabbitSpriteFactory` pinta es la 3 — las patas. O sea que las patas
    /// están 1.8 píxeles por debajo del pivote, que a 16 por unidad son
    /// 0.1125. Las otras cuatro filas de abajo del sprite están vacías.
    ///
    /// La posición se deja algo más abajo que el centro de las patas para
    /// que el óvalo oscuro siga asomando cuando la coneja está quieta. A 16
    /// píxeles por unidad, 0.15 equivale a unos 2.4 píxeles; el ajuste gradual
    /// de `GroundShadowHug` todavía la acerca al cuerpo si debajo hay pared.</summary>

    private const float ShadowYOffset = 0.15f;

    private static readonly Color ShadowTint = new Color(0f, 0f, 0f, 0.5f);

    /// <summary>Cuánto se encoge y se apaga la sombra en lo más alto del
    /// brinco.
    ///
    /// La ilusión de "flotar" la da sola la separación: la sombra cuelga de
    /// la raíz, que no sube, y el dibujo sí sube, así que el hueco entre los
    /// dos ES la altura del brinco y en el piso vale cero. Esto es el adorno
    /// que lo remata, el mismo que ya hace la sombra del Centro de Energía:
    /// más arriba el bicho, más chica y más tenue la mancha.
    ///
    /// Un 30% y no más: el brinco dura 0.12 segundos, así que esto se ve de
    /// reojo. Si fuera fuerte se leería como que la sombra titila.</summary>
    private const float ShadowHopResponse = 0.3f;

    private Transform shadowTransform;
    private SpriteRenderer shadowRenderer;

    private void BuildGroundShadow()
    {
        GameObject shadowObj = new GameObject("Sombra");

        // DE `transform` Y NO DE `visual`: el dibujo salta y se inclina al
        // correr, y una sombra que salta con él deja de ser una sombra. La
        // del goblin cuelga de su raíz por lo mismo.
        shadowObj.transform.SetParent(transform, false);
        shadowObj.transform.localPosition = new Vector3(0f, -ShadowYOffset, 0f);
        shadowObj.transform.localScale = new Vector3(ShadowWidth, ShadowHeight, 1f);

        SpriteRenderer shadow = shadowObj.AddComponent<SpriteRenderer>();
        shadow.sprite = GroundShadowSpriteFactory.Disc;
        shadow.color = ShadowTint;

        // Debajo del cuerpo, y debajo también de lo que la coneja ya tenía
        // por debajo: su dibujo va en `GroundOrder - 1`, así que la sombra
        // va un escalón más abajo todavía.
        shadow.sortingOrder = art.sortingOrder - 1;

        shadowTransform = shadowObj.transform;
        shadowRenderer = shadow;

        // Mismo arreglo que el jugador y los goblins. La coneja es la que
        // mas lo necesita: su desfase es 0.27, mas del doble.
        GroundShadowHug.Attach(shadowObj.transform);
    }

    /// <summary>La sombra, más chica y más tenue cuanto más alto esté la
    /// coneja.
    ///
    /// No le toca la POSICIÓN, y eso es a propósito por dos motivos: la
    /// sombra tiene que quedarse en el piso mientras el bicho sube —de eso
    /// vive la ilusión— y además de su `y` ya se encarga
    /// `GroundShadowHug`, que la sube cuando debajo hay muro. Dos cosas
    /// escribiendo el mismo valor pelearían cuadro a cuadro.</summary>
    private void ApplyShadowHeight(float height)
    {
        if (shadowTransform == null) return;

        float frac = HopHeight > 0.0001f ? Mathf.Clamp01(height / HopHeight) : 0f;
        float response = Mathf.Lerp(1f, 1f - ShadowHopResponse, frac);

        shadowTransform.localScale = new Vector3(
            ShadowWidth * response, ShadowHeight * response, 1f);

        if (shadowRenderer != null)
        {
            Color c = ShadowTint;
            c.a = ShadowTint.a * response;
            shadowRenderer.color = c;
        }
    }

    /// <summary>La coneja del piso, si el jugador ya la tiene.
    ///
    /// ====================== UNA SOLA CONEJA, DOS TRABAJOS ======================
    ///
    /// Hay una sola coneja en escena por diseno (`current`), y despues del
    /// tutorial el jugador tiene mascota. Entonces en una partida con huevos
    /// habria dos candidatos para el mismo lugar: la de los huevos y la
    /// acompaniante.
    ///
    /// No hay conflicto porque la acompaniante YA va a los huevos: desde que
    /// guia, los huevos secretos son uno de sus dos destinos (ver
    /// `GuideAnchor`). Asi que gana la acompaniante y el recorrido de huevos
    /// sale igual, con la diferencia de que vuelve con el jugador en vez de
    /// quedarse sola en la otra punta del piso.
    ///
    /// Devuelve null si el jugador todavia no la gano, y entonces el piso
    /// sigue con la coneja de huevos de siempre.</summary>
    public static EasterRabbit SpawnForFloor()
    {
        if (!PlayerProgress.RabbitGuideUnlocked) return null;

        GameObject player = GameObject.FindWithTag("Player");
        if (player == null) return null;

        ClearAll();

        // Al lado del jugador, no encima: nace donde habria orbitado.
        Vector2 at = (Vector2)player.transform.position + new Vector2(0.9f, -0.35f);

        EasterRabbit rabbit = SpawnAsCompanion(at, player.transform);
        current = rabbit;

        return rabbit;
    }

    public static EasterRabbit SpawnForEggs(int seed)
    {
        ClearAll();

        List<SecretEgg> eggs = FindAvailableEggs();
        if (eggs.Count == 0) return null;

        GameObject obj = new GameObject("ConejaDePascua");
        EasterRabbit rabbit = obj.AddComponent<EasterRabbit>();

        // ====================== UN SOLO CUERPO PARA LOS DOS MODOS ======================
        //
        // Aca habia una COPIA de `BuildBody` escrita a mano: las mismas trece
        // lineas, el mismo sprite, el mismo collider. Y la copia se quedo
        // vieja — tenia la coneja en `GroundOrder + 1`, o sea POR ENCIMA del
        // jugador y de los enemigos, mientras `BuildBody` ya habia pasado a
        // `GroundOrder - 1`.
        //
        // Ese era el defecto reportado: la coneja brincando por encima del
        // jugador. No era el numero —el numero estaba bien en un lado— era
        // que habia dos lados. Llamando al mismo metodo no puede volver a
        // pasar.
        rabbit.BuildBody();

        rabbit.random = new System.Random(unchecked(seed * 397 ^ Random.Range(0, int.MaxValue)));
        rabbit.PlaceBesideInitialEgg(eggs);
        current = rabbit;
        return rabbit;
    }

    public static void ClearAll()
    {
        EasterRabbit[] oldRabbits = FindObjectsOfType<EasterRabbit>();
        for (int i = 0; i < oldRabbits.Length; i++)
        {
            if (oldRabbits[i] == null) continue;
            oldRabbits[i].gameObject.SetActive(false);
            Destroy(oldRabbits[i].gameObject);
        }
        current = null;
    }

    private void PlaceBesideInitialEgg(List<SecretEgg> eggs)
    {
        SecretEgg first = eggs[random.Next(eggs.Count)];
        targetEgg = first;
        visitedEggs.Add(first.GetInstanceID());
        plannedEggCell = EggCell(first);

        Vector2 start;
        if (!TryFindNearbyCell(first.transform.position, 1, 2, false, out start))
            start = first.transform.position;

        transform.position = new Vector3(start.x, start.y, 0f);
        waitingForNextDecision = true;
        waitTimer = RandomRange(MinEggPause, MaxEggPause);
    }

    private void Update()
    {
        // La huida se vence sola. Va antes que nada: un cuadro de huida de
        // mas la dejaria dando un brinco grande cuando el peligro ya paso.
        if (panicRemaining > 0f) panicRemaining -= Time.deltaTime;

        if (freezeProcCooldown > 0f) freezeProcCooldown -= Time.deltaTime;
        if (frozenSeconds > 0f)
        {
            frozenSeconds = Mathf.Max(0f, frozenSeconds - Time.deltaTime);
            if (frozenSeconds <= 0f && art != null) art.color = artColor;
        }

        if (hitFlashTimer > 0f)
        {
            hitFlashTimer -= Time.deltaTime;
            if (hitFlashTimer <= 0f && art != null)
                art.color = frozenSeconds > 0f ? new Color(0.65f, 0.85f, 1f, 1f) : artColor;
        }

        // Si la lectura se abre después de una frase, no dejes el globo
        // motivacional flotando sobre la interfaz.
        if (AbilityBookWindow.IsOpen || BookshelfArchiveWindow.IsOpen)
        {
            if (scoldBubble != null) scoldBubble.Dismiss();
            if (guideBubble != null) guideBubble.Dismiss();
            scoldBubble = null;
            guideBubble = null;
        }

        if (rescuing || vortexCaught || frozenSeconds > 0f) return;

        if (knockbackRemaining > 0f)
        {
            float dt = Time.deltaTime;
            Vector2 knockbackPosition = (Vector2)transform.position + knockbackVelocity * dt;
            if (LavaTerrain.IsHole(knockbackPosition))
            {
                knockbackRemaining = 0f;
                knockbackVelocity = Vector2.zero;
                RescueFromFall();
                return;
            }

            transform.position = new Vector3(knockbackPosition.x, knockbackPosition.y, transform.position.z);
            knockbackRemaining = Mathf.Max(0f, knockbackRemaining - dt);
            knockbackVelocity = Vector2.MoveTowards(knockbackVelocity, Vector2.zero, 14f * dt);
            return;
        }

        // Cada salto es corto; terminamos de aterrizar antes de cambiar de
        // objetivo o recalcular una ruta.
        if (hopping) return;

        if (!IsCompanion && (targetEgg == null || !targetEgg.IsAvailableForRabbit))
        {
            targetEgg = null;
            route.Clear();
            routeIndex = 0;
            waitingForNextDecision = true;
            waitTimer = 0f;
        }

        if (targetEgg != null && EggCell(targetEgg) != plannedEggCell
            && !waitingForNextDecision)
        {
            PlanToEgg(targetEgg);
        }

        if (waitTimer > 0f)
        {
            waitTimer -= Time.deltaTime;
            return;
        }

        if (waitingForNextDecision)
        {
            waitingForNextDecision = false;
            ChooseNextDestination();
            return;
        }

        if (routeIndex >= route.Count)
        {
            waitingForNextDecision = true;
            waitTimer = RandomRange(MinEggPause, MaxEggPause);
            SetIdle();
            return;
        }

        Vector2 next = route[routeIndex++];

        // ====================== HUYENDO SE SALTEA UNA LOSA ======================
        //
        // Y la que se saltea no se mira: ese es el punto. Acorralada por una
        // horda, las celdas de alrededor están todas ocupadas, así que una
        // coneja que solo pisa celdas libres no tiene a dónde ir. El brinco
        // pasa POR ENCIMA de la de en medio y aterriza dos más allá.
        //
        // LA DE ATERRIZAJE SÍ SE MIRA, siempre: saltearse la comprobación
        // entera la dejaría cayendo dentro de una pared.
        if (Panicking && routeIndex < route.Count)
        {
            Vector2 beyond = route[routeIndex];
            if (GridPathfinder.IsWalkableWorld(beyond, obstacleTilemaps)
                && !FirePatch.BurnsAt(beyond))
            {
                next = beyond;
                routeIndex++;
            }
        }

        if (!GridPathfinder.IsWalkableWorld(next, obstacleTilemaps))
        {
            routeIndex = route.Count;
            waitingForNextDecision = true;
            waitTimer = 0.2f;
            return;
        }

        // FUEGO ADELANTE. Acá se decide, en el único punto del recorrido en
        // que la coneja está por meter la pata en una celda. Ver
        // `HandleFireAhead`.
        if (FirePatch.BurnsAt(next))
        {
            HandleFireAhead(next);
            return;
        }

        StartCoroutine(HopTo(next));
    }

    /// <summary>Hasta cuándo no vuelve a hablar el Gato por esto.
    ///
    /// Un dagazo no es un golpe: la daga pega cada segundo y el arco dispara
    /// seguido. Sin esto, dos clics seguidos sacarían dos frases encimadas.
    /// Ver `EasterRabbitHitPhrases.GapSeconds`.</summary>
    private float nextScoldAt;

    private OverlaySpeechBubble scoldBubble;
    private OverlaySpeechBubble guideBubble;
    private static readonly Color RabbitGuideInk = new Color(1f, 0.82f, 0.93f);

    private void HandleDamaged(int amount, Vector2 sourcePosition)
    {
        // ====================== ¿ESTO YA ES UNA PALIZA? ======================
        //
        // La cuenta se reinicia sola si pasó demasiado desde el golpe
        // anterior: lo que dispara la huida no es el total de golpes sino el
        // RITMO. Tres flechazos en toda la ronda no la asustan; cuatro
        // mordiscos en un segundo y medio, sí.
        consecutiveHits = Time.time - lastHitAt <= PanicWindow ? consecutiveHits + 1 : 1;
        lastHitAt = Time.time;

        if (consecutiveHits >= PanicHits)
        {
            consecutiveHits = 0;
            panicRemaining = PanicSeconds;
        }

        if (art != null)
        {
            art.color = new Color(1f, 0.35f, 0.35f, 1f);
            hitFlashTimer = 0.15f;
        }

        ScoldForManualHit();
        DamageNumber prefab = HitFeedback.FindSharedDamageNumberPrefab();
        if (prefab != null)
        {
            DamageNumber popup = Instantiate(prefab, transform.position + Vector3.up * 0.35f, Quaternion.identity);
            popup.Setup(amount, health != null && health.LastHitWasCrit);
        }
    }

    /// <summary>El Gato comenta el golpe, si fue el jugador el que lo dio.
    ///
    /// ====================== SOLO EL ATAQUE APUNTADO ======================
    ///
    /// Pedido: las frases salen "cuando un ataque del player manual (clic
    /// izquierdo o derecho) golpea a la coneja". O sea el dagazo y la flecha,
    /// y NADA MAS: una bola de fuego de un goblin, un pinchazo de trampa, un
    /// meteorito de la Grieta o una habilidad que dispara sola no son culpa
    /// de la puntería de nadie, y avisarle "cuidado al apuntar" por eso sería
    /// echarle la culpa de algo que no hizo.
    ///
    /// La pregunta vive en `PlayerMelee.IsManualPlayerAttack`, que es donde
    /// está el nombre del dagazo. Ahí está explicado por qué por nombre.</summary>
    private void ScoldForManualHit()
    {
        if (AbilityBookWindow.IsOpen || BookshelfArchiveWindow.IsOpen)
        {
            if (scoldBubble != null) scoldBubble.Dismiss();
            scoldBubble = null;
            return;
        }

        if (health == null) return;
        if (!PlayerMelee.IsManualPlayerAttack(health.LastDamageSourceName)) return;

        // Un golpe seguido de otro es el mismo accidente.
        if (Time.time < nextScoldAt) return;

        string phrase = EasterRabbitHitPhrases.Next();
        if (string.IsNullOrEmpty(phrase)) return;

        nextScoldAt = Time.time + Random.Range(
            EasterRabbitHitPhrases.GapSeconds.x,
            EasterRabbitHitPhrases.GapSeconds.y);

        // ====================== EN EL GLOBO DE INTERFAZ ======================
        //
        // `OverlaySpeechBubble` y no el globo del mundo, por el mismo motivo
        // que el reflejo del espejo (ver `MirrorShade`): el del mundo lo
        // dibuja la cámara y el efecto del cristal roto lo parte. Y en el
        // DORADO del Gato, que es su voz — el violeta es de las Grietas.
        if (scoldBubble != null) scoldBubble.Dismiss();

        scoldBubble = OverlaySpeechBubble.Show(transform, phrase,
            OverlaySpeechBubble.Gold);
    }

    private void HandleDied()
    {
        if (health == null) return;

        if (rescueKind == RescueKind.Vortex)
        {
            rescueKind = RescueKind.None;

            // LEJOS DEL VORTICE, o no hay rescate que valga.
            //
            // Revivia donde el Vortice la habia matado, o sea ADENTRO del
            // Vortice, que la volvia a tragar enseguida: moria otra vez,
            // entraba otra vez aca, y cada vuelta mandaba otro Gato. Lo que
            // se veia en el juego eran gatos bajando y subiendo sin parar
            // sobre el mismo remolino, juntandose ahi.
            //
            // Es el MISMO arreglo que ya tenian el jugador
            // (`RespawnCatCinematic.SafeLanding`) y el Centro
            // (`EnergyCenterEffects.FindCenteredSafeRespawn`), por el mismo
            // embudo. A la coneja le faltaba.
            Vector2 seguro = VortexEffect.PushOutOfRespawnClearance(transform.position);
            transform.position = new Vector3(seguro.x, seguro.y, transform.position.z);

            health.ReviveFull();
            rescuing = true;
            RespawnCatCinematic.PlayRabbitRescue(seguro, NextVortexRescuePhrase(),
                () => { if (this != null) rescuing = false; });
            return;
        }

        if (IsCompanion && !permanentLossHandled
            && PlayerMelee.IsManualPlayerAttack(health.LastDamageSourceName))
        {
            LoseCompanionPermanently();
            return;
        }

        // El entorno puede lastimarla, pero solo una flecha o la daga del
        // jugador pueden dar el golpe final a la compañera.
        health.ReviveFull();
    }

    private void LoseCompanionPermanently()
    {
        if (permanentLossHandled) return;
        permanentLossHandled = true;
        PlayerProgress.RabbitGuideUnlocked = false;
        PlayerProgress.RabbitRebuyAvailable = true;
        Vector2 at = transform.position;
        rescuing = true;
        if (health != null) health.ReviveFull();
        if (damageCollider != null) damageCollider.enabled = false;
        RespawnCatCinematic.PlayRabbitRescue(at,
            "El Gato llegó tarde para salvarla. Si quieres recuperarla, búscala en la tienda.",
            null,
            () =>
            {
                if (this == null) return;
                if (current == this) current = null;
                Destroy(gameObject);
            });
        SaveSlots.AutoSave();
    }

    private string NextVortexRescuePhrase()
    {
        string[] phrases =
        {
            "No te preocupes, a mi coneja no la mata el agujero negro.",
            "El vórtice se la llevó un instante, pero ya está a salvo.",
            "Ni la oscuridad pudo quedarse con mi compañera.",
            "Ya volvió. Esta vez vigila mejor el remolino."
        };
        int repetition = vortexRescueCount++;
        float chance = Mathf.Clamp01(1f - repetition * 0.1f);
        return Random.value <= chance ? phrases[repetition % phrases.Length] : null;
    }

    private void RescueFromFall()
    {
        if (!IsCompanion || rescuing) return;
        Vector2 at = transform.position;
        if (GridRails.Ready) at = GridRails.NearestSafeCellCenter(at);
        transform.position = new Vector3(at.x, at.y, transform.position.z);
        knockbackVelocity = Vector2.zero;
        rescuing = true;

        string[] phrases =
        {
            "¡La saqué del hueco! Hay que mirar por dónde camina.",
            "El piso casi se la traga. Cuídala un poco más.",
            "Ya está a salvo; no dejes que vuelva a caer."
        };
        int repetition = fallRescueCount++;
        string phrase = Random.value <= Mathf.Clamp01(1f - repetition * 0.1f)
            ? phrases[repetition % phrases.Length] : null;
        RespawnCatCinematic.PlayRabbitRescue(at, phrase,
            () => { if (this != null) rescuing = false; });
    }

    public void ApplyFreeze(float rampDuration, float holdDuration)
    {
        if (vortexCaught || health == null || health.CurrentHealth <= 0) return;
        frozenSeconds = Mathf.Max(frozenSeconds, Mathf.Max(0f, rampDuration) + Mathf.Max(0f, holdDuration));
        if (art != null) art.color = new Color(0.65f, 0.85f, 1f, 1f);
    }

    public bool CanReceiveFreezeOnHitProc() => !vortexCaught && frozenSeconds <= 0f && freezeProcCooldown <= 0f;
    public void StartFreezeOnHitCooldown(float duration) => freezeProcCooldown = Mathf.Max(freezeProcCooldown, duration);

    public void ApplyKnockback(Vector2 velocity, float duration)
    {
        if (vortexCaught || rescuing || health == null || health.CurrentHealth <= 0) return;
        if (hopping)
        {
            StopAllCoroutines();
            hopping = false;
            if (visual != null) visual.localPosition = Vector3.zero;
            ApplyShadowHeight(0f);
        }
        knockbackVelocity = velocity;
        knockbackRemaining = Mathf.Max(knockbackRemaining, duration);
    }

    public bool IsVortexCaught => vortexCaught;

    public void EnterVortex()
    {
        if (vortexCaught || health == null) return;
        vortexCaught = true;
        vortexWasInvulnerable = health.IsInvulnerable;
        health.IsInvulnerable = true;
        Collider2D body = GetComponent<Collider2D>();
        if (body != null) { vortexWasTrigger = body.isTrigger; body.isTrigger = true; }
        knockbackRemaining = 0f;
        if (hopping) { StopAllCoroutines(); hopping = false; }
    }

    public void MoveWhileVortexCaught(Vector2 position)
    {
        if (vortexCaught) transform.position = new Vector3(position.x, position.y, transform.position.z);
    }

    public void ReleaseFromVortex()
    {
        if (!vortexCaught) return;
        vortexCaught = false;
        if (health != null) health.IsInvulnerable = vortexWasInvulnerable;
        Collider2D body = GetComponent<Collider2D>();
        if (body != null) body.isTrigger = vortexWasTrigger;
    }

    public void KillWithReducedLoot(float lootChanceMultiplier, string sourceName,
        bool silent, bool violentLootBurst)
    {
        if (health == null || health.CurrentHealth <= 0) return;
        ReleaseFromVortex();
        rescueKind = RescueKind.Vortex;
        health.Kill(sourceName, true);
    }

    /// <summary>Un punto de vida, de un orbe que la rozo.
    ///
    /// DE A UNO, y por eso tiene su propio metodo en vez de reusar el del
    /// Lazo: el del Lazo multiplica por tres y saca un cartel rosa, que es su
    /// idioma. Este saca el verde de curacion que el juego ya usa cuando la
    /// Flecha de Rayo carga al Centro (ver `HitFeedback.ShowHealPopup`), que
    /// es lo pedido.
    ///
    /// Con la vida llena no hace nada Y NO SACA CARTEL: un "+0 HP" flotando
    /// cada vez que el orbe pasa seria ruido permanente mientras caminas
    /// junto a ella.</summary>
    public void HealFromOrb(Vector2 at)
    {
        if (!IsCompanion || health == null || health.CurrentHealth <= 0) return;
        if (health.CurrentHealth >= health.MaxHealth) return;

        int before = health.CurrentHealth;
        health.Heal(1);

        int healed = health.CurrentHealth - before;
        if (healed <= 0) return;

        HitFeedback.ShowHealPopup(at, healed);
    }

    /// <summary>Si le falta tanta vida como para que valga la pena ofrecerle
    /// el botiquin. Ver `RabbitHealButton`.</summary>
    public bool NeedsFirstAid => IsCompanion && health != null
        && health.CurrentHealth > 0 && health.MaxHealth > 0
        && health.CurrentHealth < health.MaxHealth * HealButtonThreshold;

    /// <summary>Por debajo de que fraccion de vida aparece el botiquin.</summary>
    public const float HealButtonThreshold = 0.33f;

    /// <summary>La cura del botiquin: la deja entera.
    ///
    /// ENTERA Y NO UN PEDAZO, porque es un botiquin: lo que el icono promete
    /// es que despues de usarlo el problema se resolvio. Curarla a medias
    /// dejaria el boton puesto y al jugador apretandolo tres veces seguidas.
    ///
    /// Devuelve cuanto curo, o cero si no habia nada que curar.</summary>
    public int HealFromFirstAid()
    {
        if (!IsCompanion || health == null || health.CurrentHealth <= 0) return 0;

        int before = health.CurrentHealth;
        health.Heal(health.MaxHealth);

        int healed = health.CurrentHealth - before;
        if (healed <= 0) return 0;

        HitFeedback.ShowHealPopup(transform.position, healed);
        ArrowFx.Burst(transform.position, 20, HitFeedback.HealInk, 0.14f, 0.5f, 0.45f);

        return healed;
    }

    public void HealFromLasso(int baseAmount)
    {
        if (!IsCompanion || health == null || health.CurrentHealth <= 0 || baseAmount <= 0) return;
        int before = health.CurrentHealth;
        health.Heal(baseAmount * 3);
        int healed = health.CurrentHealth - before;
        if (healed <= 0) return;
        DamageNumber prefab = HitFeedback.FindSharedDamageNumberPrefab();
        if (prefab == null) return;
        DamageNumber popup = Instantiate(prefab, transform.position + Vector3.up * 0.3f, Quaternion.identity);
        popup.Setup("+" + healed + " HP", new Color(1f, 0.44f, 0.66f));
    }

    /// <summary>Hasta que distancia del jugador busca algo que mostrarle.
    ///
    /// ====================== ERAN NUEVE, Y ESE ERA EL DEFECTO ======================
    ///
    /// El razonamiento de las nueve unidades —"mas lejos el jugador no puede
    /// relacionar a la coneja con una jaula que no ve"— valia para la
    /// primera version, la que se plantaba AL LADO de la cosa. Dejo de valer
    /// cuando se le puso el tope de pantalla: con el, la coneja no se va a
    /// la jaula, se adelanta hasta el borde del cuadro y espera. Un destino
    /// lejos no la manda a ningun lado que el jugador no vea; solo decide
    /// hacia donde se inclina.
    ///
    /// Y nueve en un piso de unas 45 x 48 unidades es muy poco: medido sobre
    /// pisos al azar con las cantidades reales del proyecto
    /// (`sim_coneja_prioridades.py`), se quedaba sin nada que mostrar el 37%
    /// del tiempo. Ese 37% orbita al jugador, y orbitar al jugador se lee
    /// exactamente como seguirlo — que es el defecto que se reporto.
    ///
    /// Veinticuatro es medio piso. Ahi la cuenta cae a 0.8% y el adelanto
    /// medio sube de 1.9 a 3.1 unidades sobre un tope de 3.6. Mas lejos no
    /// mejora nada: el barrido se aplana pasando las 20.</summary>
    private const float GuideRange = 24f;

    // ====================== Y NUNCA SE SALE DE LA PANTALLA ======================
    //
    // Este es el tope que de verdad importa, y el primer intento no lo tenia:
    // con la jaula como ancla directa, la coneja se plantaba AL LADO DE LA
    // JAULA, que puede estar a nueve unidades. El simulador la midio casi
    // cuatro segundos fuera de cuadro (`sim_coneja_guia.py`), y una
    // acompaniante que desaparece de la pantalla no se lee como que invita a
    // seguirla: se lee como que se escapo.
    //
    // La camara ve +-7.2 x +-5.4 unidades alrededor del jugador
    // (`CameraFollow.baseZoom` 5.4, pantalla 4:3; moviendose ve MAS, asi que
    // el caso ajustado es quieto). La coneja orbita hasta 3 unidades su
    // ancla, asi que el ancla puede adelantarse como maximo lo que sobra —
    // menos un margen para no quedar justo pisando el borde.
    //
    // Y ES RELATIVO AL JUGADOR, que es lo que hace que funcione como guia de
    // verdad: la coneja se adelanta hasta el borde del cuadro y espera ahi.
    // Si el jugador la sigue, el borde se corre con la camara y ella se
    // adelanta otro tanto. Lo lleva hasta la jaula en etapas, visible todo
    // el tiempo, sin una sola linea de "ir a buscar".
    private const float ViewHalfWidth = 7.2f;
    private const float ViewHalfHeight = 5.4f;
    private const float ViewMargin = 0.6f;
    private const int OrbitCells = 3;
    private const float OrbitRadius = OrbitCells;

    // ====================== POR QUE "NO DEJA DE SEGUIR AL JUGADOR" ======================
    //
    // Reporte del lote 8, que seguía abierto: "la coneja no deja de seguir al
    // jugador" aunque el simulador medía 0% de tiempo sin destino. Las dos
    // cosas eran ciertas y el defecto estaba en el medio.
    //
    // La coneja SIEMPRE tenía a dónde señalar; lo que no se podía LEER era la
    // seña. El ancla se adelanta `Lead` hacia la cosa y después la coneja
    // deambula `OrbitCells` alrededor del ancla. Con los valores de antes:
    //
    //     lead vertical máximo:  5.4 - 3 - 0.6 = 1.8
    //     ruido de la órbita:    3
    //
    // O sea que el ruido era casi el doble que la señal: con un huevo diez
    // unidades hacia arriba, la coneja podía estar POR DEBAJO del jugador. Y
    // una coneja que se mueve alrededor tuyo sin apuntar a nada es,
    // exactamente, una coneja que te sigue.
    //
    // ====================== EL ARREGLO: CUANTO MAS SE ADELANTA, MENOS DEAMBULA ======================
    //
    // La órbita ya no es fija. Cuando la coneja se adelanta a fondo, orbita
    // UNA celda en vez de tres: la seña queda limpia. Y cuando no tiene nada
    // que señalar vuelve a las tres, que es lo que la hace parecer viva al
    // lado del jugador.
    //
    // Con eso el tope del adelanto ya no tiene que reservar las tres celdas,
    // y queda: `vista - margen - lo que orbite de verdad`.
    private const int MinOrbitCells = 1;

    private const float LeadX = ViewHalfWidth - ViewMargin - MinOrbitCells;
    private const float LeadY = ViewHalfHeight - ViewMargin - MinOrbitCells;

    /// <summary>Cuántas celdas deambula, según cuánto se esté adelantando.
    ///
    /// Es lo que hace legible la seña: ver el comentario de `LeadX`.</summary>
    private static int OrbitCellsFor(Vector2 lead)
    {
        float far = Mathf.Clamp01(Mathf.Max(
            Mathf.Abs(lead.x) / LeadX, Mathf.Abs(lead.y) / LeadY));

        return Mathf.Max(MinOrbitCells,
            Mathf.RoundToInt(Mathf.Lerp(OrbitCells, MinOrbitCells, far)));
    }

    /// <summary>Cuánto deambula AHORA. Lo guarda `GuideAnchor` al calcular el
    /// ancla, porque las dos cosas salen del mismo adelanto.</summary>
    private int orbitNow = OrbitCells;

    /// <summary>Alrededor de QUE deambula: de lo que valga la pena si hay
    /// algo cerca, y del jugador si no.
    ///
    /// ====================== LA GUIA ES UN CAMBIO DE ANCLA, NADA MAS ======================
    ///
    /// El Gato promete en el tutorial que seguirla es buena idea porque va a
    /// donde hay algo que vale la pena. Cumplirlo no necesito ni un estado
    /// nuevo ni una maquina de "ir a buscar": la patrulla que ya existia
    /// orbita un punto, y alcanza con mover el punto.
    ///
    /// De ahi sale gratis lo que importa: la coneja NO se para encima de la
    /// jaula, la ronda — y rondar algo es lo que hace que el jugador mire
    /// ESO y no a ella. Cuando el gatito queda libre o el huevo se rompe,
    /// el candidato desaparece de la lista y ella vuelve sola al jugador.
    ///
    /// ====================== POR PRIORIDAD, NO POR CERCANIA ======================
    ///
    /// Antes se quedaba con el candidato MAS CERCANO de dos listas —jaulas y
    /// huevos— y no distinguia cual valia mas. Y como en el piso 1 muchas
    /// veces no hay ninguno de los dos a nueve unidades, el ancla se caia al
    /// jugador y la coneja terminaba pegada a el toda la partida: el defecto
    /// reportado.
    ///
    /// Ahora hay cuatro escalones y se bajan en orden:
    ///
    ///   1. HUEVOS DE PASCUA. Lo mas facil de perderse del piso entero: no
    ///      brillan, no suenan y no avisan nada (ver `SecretEgg`).
    ///
    ///   2. CANDELABROS APAGADOS, aunque la niebla oculte sus sprites.
    ///
    ///   3. GATITOS ENJAULADOS y COFRES ABIERTOS SIN RECOGER, alternando.
    ///      El cofre entra solo cuando de verdad hay algo tirado: su bandera
    ///      se prende al abrirse solo, que pasa unicamente al superar la
    ///      ronda record (ver `Chest.IsOpenAndUncollected`).
    ///
    ///   4. CAJAS DE LOOT. Las que quedan en pie.
    ///
    /// Y alternar no es sortear por tirada: el escalon 2 se queda con lo que
    /// eligio hasta que eso desaparece, y recien entonces cambia de tipo.
    /// Sorteando cada vez que replanifica, una jaula a la izquierda y un
    /// cofre a la derecha la harian ir y venir sin llevar a ningun lado.
    ///
    /// Si no hay NADA en los cuatro escalones, recien ahi vuelve al jugador.</summary>
    /// <summary>Lo que el escalon 2 eligio la ultima vez, para no soltarlo
    /// hasta que desaparezca. 0 = no hay nada elegido.</summary>
    private int tier2Id;

    /// <summary>De que tipo era. Al perder el elegido se da vuelta, y eso es
    /// todo lo que significa "alternar".</summary>
    private bool tier2WasCat;

    /// <summary>Se reusa en cada escalon y por eso es un campo y no una
    /// variable: esto corre cada vez que la coneja replanifica, y una lista
    /// nueva por escalon seria basura para el recolector sin ninguna
    /// ventaja.</summary>
    private readonly List<Transform> candidates = new List<Transform>();

    private Vector2 GuideAnchor()
    {
        Vector2 player = companionAnchor.position;

        Vector2 target;
        if (!TryPickTarget(player, out target)) return player;

        // El ancla se adelanta hacia la cosa, pero solo hasta el borde del
        // cuadro. Ver el comentario de `LeadX`.
        Vector2 lead = target - player;
        lead.x = Mathf.Clamp(lead.x, -LeadX, LeadX);
        lead.y = Mathf.Clamp(lead.y, -LeadY, LeadY);

        // Cuanto mas se adelanta, menos deambula: es lo que deja leer hacia
        // donde apunta. Ver el comentario de `LeadX`.
        orbitNow = OrbitCellsFor(lead);

        return player + lead;
    }

    /// <summary>Los tres escalones, EN EL ORDEN QUE EL JUGADOR ELIGIO.
    ///
    /// ====================== ANTES ERA EL ORDEN DEL CODIGO ======================
    ///
    /// Esto eran tres bloques escritos uno abajo del otro, y el orden de la
    /// ayuda era el orden en que estaban escritos. Pedido: "el player podra
    /// seleccionar el orden del tipo de ayuda que quiere recibir, que por
    /// defecto debe estar en perseguir los huevos de pascua, con fallback como
    /// una lista ordenable con clics".
    ///
    /// Un orden elegible no puede vivir en la forma del codigo, asi que vive
    /// en `RabbitHelpOrder` y aca se recorre. El orden de fabrica es el que
    /// estaba, con los huevos primero: quien no toque nada no nota nada.</summary>
    private bool TryPickTarget(Vector2 player, out Vector2 target)
    {
        // Durante Espejo roto la moneda es lo urgente: el jugador necesita
        // energía para reparar el cristal. Se buscan monedas en todo el piso;
        // la más cercana gana y el ancla existente guía por etapas si está
        // lejos. Si no queda ninguna recogible, sigue el orden configurado.
        if (IsCompanion && MirrorShatterEffect.Active
            && CoinPickup.TryFindNearestRabbitGuideCoin(player, out target))
        {
            SpeakMirrorCoinGuide();
            return true;
        }

        for (int i = 0; i < RabbitHelpOrder.Count; i++)
        {
            if (TryPickKind(RabbitHelpOrder.At(i), player, out target)) return true;
        }

        target = player;
        return false;
    }

    private float nextCoinSpeechAttempt;

    private void SpeakMirrorCoinGuide()
    {
        if (Time.time < nextCoinSpeechAttempt) return;
        nextCoinSpeechAttempt = Time.time + Random.Range(6f, 12f);
        if (Random.value > 0.38f) return;
        if (Time.time < nextScoldAt || guideBubble != null || scoldBubble != null
            || AbilityBookWindow.IsOpen || BookshelfArchiveWindow.IsOpen)
            return;

        string phrase = EasterRabbitHitPhrases.NextMirrorCoinGuide();
        if (string.IsNullOrEmpty(phrase)) return;

        // Comparte la cadencia existente de diálogos para no saturar la
        // pantalla con pistas mientras la coneja guía al jugador.
        nextScoldAt = Time.time + Random.Range(
            EasterRabbitHitPhrases.GapSeconds.x,
            EasterRabbitHitPhrases.GapSeconds.y);
        guideBubble = OverlaySpeechBubble.ShowAboveMirror(transform, phrase, RabbitGuideInk);
    }

    private bool TryPickKind(RabbitHelpKind kind, Vector2 player, out Vector2 target)
    {
        switch (kind)
        {
            case RabbitHelpKind.Huevos:
            {
                List<SecretEgg> eggs = FindAvailableEggs();
                candidates.Clear();
                for (int i = 0; i < eggs.Count; i++)
                    if (eggs[i] != null) candidates.Add(eggs[i].transform);

                return Nearest(player, out target);
            }

            case RabbitHelpKind.Candelabros:
            {
                candidates.Clear();
                Candelabra[] candelabras = FindObjectsOfType<Candelabra>();
                for (int i = 0; i < candelabras.Length; i++)
                {
                    Candelabra candelabra = candelabras[i];
                    if (candelabra != null && !candelabra.IsLit)
                        candidates.Add(candelabra.transform);
                }

                // FogCloak solo apaga renderers, así que la coneja conserva el
                // destino sin revelar por accidente el área oscura.
                return Nearest(player, out target);
            }

            case RabbitHelpKind.GatitosYCofres:
                return TryTierTwo(player, out target);

            case RabbitHelpKind.Cajas:
            {
                candidates.Clear();
                BreakableCrate[] crates = FindObjectsOfType<BreakableCrate>();
                for (int i = 0; i < crates.Length; i++)
                    if (crates[i] != null && crates[i].IsPlaced)
                        candidates.Add(crates[i].transform);

                return Nearest(player, out target);
            }
        }

        target = player;
        return false;
    }

    private bool TryTierTwo(Vector2 player, out Vector2 target)
    {
        // Lo elegido la vez pasada sigue valiendo mientras exista y este
        // cerca: ver por que en `GuideAnchor`.
        if (tier2Id != 0 && TryKeepTierTwo(player, out target)) return true;

        // Se perdio: le toca al otro tipo.
        if (tier2Id != 0) tier2WasCat = !tier2WasCat;
        tier2Id = 0;

        // Y si del tipo que toca no hay nada, se usa el otro — alternar no
        // puede significar perder el turno.
        for (int pass = 0; pass < 2; pass++)
        {
            bool cats = pass == 0 ? tier2WasCat : !tier2WasCat;

            CollectTierTwo(cats);

            Transform pick;
            if (NearestTransform(player, out pick))
            {
                tier2Id = pick.GetInstanceID();
                tier2WasCat = cats;
                target = pick.position;
                return true;
            }
        }

        target = player;
        return false;
    }

    private bool TryKeepTierTwo(Vector2 player, out Vector2 target)
    {
        CollectTierTwo(tier2WasCat);

        for (int i = 0; i < candidates.Count; i++)
        {
            if (candidates[i] == null) continue;
            if (candidates[i].GetInstanceID() != tier2Id) continue;

            Vector2 at = candidates[i].position;
            if ((at - player).sqrMagnitude > GuideRange * GuideRange) break;

            target = at;
            return true;
        }

        target = player;
        return false;
    }

    /// <summary>Llena `candidates` con un lado del escalon 2.</summary>
    private void CollectTierTwo(bool cats)
    {
        candidates.Clear();

        if (cats)
        {
            IList<TrappedCat> caged = TrappedCat.CagedCats;
            for (int i = 0; i < caged.Count; i++)
                if (caged[i] != null) candidates.Add(caged[i].transform);

            return;
        }

        Chest[] chests = FindObjectsOfType<Chest>();
        for (int i = 0; i < chests.Length; i++)
            if (chests[i] != null && chests[i].IsOpenAndUncollected)
                candidates.Add(chests[i].transform);
    }

    private bool Nearest(Vector2 player, out Vector2 target)
    {
        Transform pick;
        if (!NearestTransform(player, out pick))
        {
            target = player;
            return false;
        }

        target = pick.position;
        return true;
    }

    private bool NearestTransform(Vector2 player, out Transform pick)
    {
        float best = GuideRange * GuideRange;
        pick = null;

        for (int i = 0; i < candidates.Count; i++)
        {
            if (candidates[i] == null) continue;

            float distance = ((Vector2)candidates[i].position - player).sqrMagnitude;
            if (distance >= best) continue;

            best = distance;
            pick = candidates[i];
        }

        return pick != null;
    }

    private void ChooseNextDestination()
    {
        // ---- modo acompaniante: deambula alrededor de algo ----
        //
        // Es la MISMA patrulla que hace alrededor del ultimo huevo, unas
        // lineas mas abajo. Lo unico distinto es el punto de referencia, y
        // ese punto es TODA la mecanica de guia (ver `GuideAnchor`).
        if (IsCompanion)
        {
            if (companionAnchor == null)
            {
                waitTimer = 0.6f;
                waitingForNextDecision = true;
                return;
            }

            // `GuideAnchor` deja `orbitNow` al dia, asi que se pide primero.
            Vector2 anchor = GuideAnchor();

            if (!TryFindNearbyCell(anchor, 1, orbitNow, true,
                    out Vector2 besidePlayer)
                || !TryBuildCurvedRoute(transform.position, besidePlayer, route))
            {
                // ============ SI NO SE LLEGA AL ANCLA, SE ORBITA AL JUGADOR ============
                //
                // Reporte: "la coneja a veces se queda esquineada porque
                // quiere ir a otra room que esta brincando la pared donde se
                // atoro".
                //
                // `GuideAnchor` adelanta el ancla hacia la cosa que esta
                // senialando con una RESTA DE VECTORES, y una resta no sabe
                // de paredes: cuando el huevo —o la jaula, o el cofre— esta
                // en otra sala, el ancla cae del otro lado del muro.
                // `TryFindNearbyCell` prueba 40 celdas alrededor de ese punto
                // exigiendo camino, no encuentra ninguna, y el unico plan B
                // era esperar 0.45s y repetir. Como el ancla se recalcula
                // igual cada vez, volvia a fallar: la coneja se quedaba en el
                // rincon mas cercano a la pared, para siempre.
                //
                // EL JUGADOR SIEMPRE ES ALCANZABLE —la coneja viene
                // siguiendolo—, asi que el plan B es orbitarlo a el. Deja de
                // apuntar a la pared y vuelve a caminar; cuando el jugador
                // cruce la puerta, el ancla adelantada se vuelve alcanzable
                // sola y la guia sigue como si nada.
                orbitNow = OrbitCellsFor(Vector2.zero);

                if (!TryFindNearbyCell(companionAnchor.position, 1, orbitNow, true,
                        out besidePlayer)
                    || !TryBuildCurvedRoute(transform.position, besidePlayer, route))
                {
                    waitTimer = 0.45f;
                    waitingForNextDecision = true;
                    return;
                }
            }

            routeIndex = 0;
            SetIdle();
            return;
        }

        List<SecretEgg> eggs = FindAvailableEggs();
        if (eggs.Count == 0)
        {
            Destroy(gameObject);
            return;
        }

        if (eggs.Count == 1)
        {
            targetEgg = eggs[0];
            plannedEggCell = EggCell(targetEgg);
            if (!TryFindNearbyCell(targetEgg.transform.position, 1, 2, true, out Vector2 patrolPoint))
            {
                waitTimer = 0.45f;
                waitingForNextDecision = true;
                return;
            }

            if (!TryBuildCurvedRoute(transform.position, patrolPoint, route))
            {
                waitTimer = 0.45f;
                waitingForNextDecision = true;
                return;
            }

            routeIndex = 0;
            SetIdle();
            return;
        }

        List<SecretEgg> choices = new List<SecretEgg>(eggs.Count);
        for (int i = 0; i < eggs.Count; i++)
        {
            SecretEgg egg = eggs[i];
            if (egg == targetEgg) continue;
            if (!visitedEggs.Contains(egg.GetInstanceID())) choices.Add(egg);
        }

        // Visita los huevos en orden aleatorio antes de repetir el ciclo.
        if (choices.Count == 0)
        {
            visitedEggs.Clear();
            for (int i = 0; i < eggs.Count; i++)
                if (eggs[i] != targetEgg) choices.Add(eggs[i]);
        }

        if (choices.Count == 0) return;

        SecretEgg nextEgg = choices[random.Next(choices.Count)];
        visitedEggs.Add(nextEgg.GetInstanceID());
        targetEgg = nextEgg;
        if (!PlanToEgg(nextEgg))
        {
            visitedEggs.Remove(nextEgg.GetInstanceID());
            targetEgg = null;
            waitTimer = 0.3f;
            waitingForNextDecision = true;
        }
    }

    private bool PlanToEgg(SecretEgg egg)
    {
        if (egg == null || !egg.IsAvailableForRabbit) return false;
        plannedEggCell = EggCell(egg);
        Vector2 perch;
        if (!TryFindNearbyCell(egg.transform.position, 1, 2, true, out perch))
            perch = egg.transform.position;

        if (!TryBuildCurvedRoute(transform.position, perch, route)) return false;
        routeIndex = 0;
        waitingForNextDecision = false;
        SetIdle();
        return true;
    }

    // ====================== LA CELDA SIGUIENTE ESTA ARDIENDO ======================
    //
    // Pedido (L2-19): "si la ruta segura está cerrada y el único trayecto
    // cruza una zona encendida, no atravieses el campo caminando ni
    // teletransportes a la coneja. Busca una celda aterrizable más allá del
    // área y realiza un salto largo de dos cuadrículas (...) Solo usar ese
    // salto si no existe alternativa caminable segura y el aterrizaje está
    // libre; si tampoco hay aterrizaje seguro, quedarse en una celda segura y
    // reintentar de forma acotada".
    //
    // Tres respuestas, en ese orden exacto:
    //
    //   1. RODEARLO. Se vuelve a pedir el camino al mismo destino esquivando
    //      el fuego. Lo normal: el fuego se prendió después de armar la ruta.
    //   2. SALTARLO. Dos celdas en la dirección en la que iba.
    //   3. ESPERAR. Sin salto posible, se queda donde está —que es una celda
    //      segura, porque es donde está parada— y vuelve a decidir.
    //
    // Las tres terminan el cuadro: ninguna camina hacia la llama.

    /// <summary>Cuántas veces seguidas puede rebotar contra el fuego antes de
    /// rendirse y buscarse otro destino. "Reintentar de forma acotada" es
    /// literal: sin tope, una coneja rodeada de fuego se queda probando lo
    /// mismo para siempre.</summary>
    private const int MaxFireRetries = 3;

    /// <summary>El salto largo, en celdas. Lo pide el enunciado con ese
    /// número: "un salto largo de dos cuadrículas".</summary>
    private const int FireJumpCells = 2;

    private int fireRetries;

    private void HandleFireAhead(Vector2 burning)
    {
        Vector2 from = transform.position;

        // ---------- 1. rodearlo
        if (route.Count > 0)
        {
            List<Vector2> around = SafePath(from, route[route.Count - 1]);

            if (around != null && around.Count > 0)
            {
                route.Clear();
                route.AddRange(around);
                routeIndex = 0;
                fireRetries = 0;
                return;
            }
        }

        // ---------- 2. saltarlo
        if (TryFireJump(from, burning, out Vector2 landing))
        {
            fireRetries = 0;
            StartCoroutine(HopTo(landing));
            return;
        }

        // ---------- 3. esperar, acotado
        routeIndex = route.Count;
        waitingForNextDecision = true;
        waitTimer = 0.35f;

        if (++fireRetries >= MaxFireRetries)
        {
            // Se rindió con este destino: la próxima decisión busca otro, y
            // `TryFindNearbyCell` ya no elige celdas encendidas.
            fireRetries = 0;
            targetEgg = null;
        }
    }

    /// <summary>El salto de dos celdas por encima del fuego.
    ///
    /// SE VALIDA EL TRAMO ENTERO Y NO SOLO EL ATERRIZAJE. Lo único que se le
    /// permite al tramo es el fuego, que es lo que está saltando: una pared,
    /// un hueco o lava en el medio lo cancelan, porque saltarlos sería cruzar
    /// geometría.
    ///
    /// CON EL SALTO DE DOS CELDAS DE HOY, el único cuadro intermedio es la
    /// celda encendida, así que ese bucle nunca cancela nada. Está escrito
    /// igual porque el largo es una constante: subirla a tres sin el bucle
    /// sería estrenar el bug el día que alguien la toque.
    ///
    /// El aterrizaje, en cambio, no admite nada: ni pared, ni hueco (están en
    /// `obstacleTilemaps`, ver `FindObstacleTilemaps`), ni lava, ni fuego.</summary>
    private bool TryFireJump(Vector2 from, Vector2 burning, out Vector2 landing)
    {
        landing = from;

        if (grid == null) return false;

        Vector3Int origin = grid.WorldToCell(from);
        Vector3Int ahead = grid.WorldToCell(burning);

        Vector3Int step = new Vector3Int(
            Mathf.Clamp(ahead.x - origin.x, -1, 1),
            Mathf.Clamp(ahead.y - origin.y, -1, 1),
            0);

        if (step == Vector3Int.zero) return false;

        for (int i = 1; i < FireJumpCells; i++)
        {
            Vector3Int over = origin + step * i;
            if (!grid.cellBounds.Contains(over)) return false;

            Vector2 overWorld = grid.GetCellCenterWorld(over);

            // Por encima del fuego sí; por encima de una pared, un hueco o
            // lava, no.
            if (FirePatch.BurnsAt(overWorld)) continue;
            if (!GridPathfinder.IsWalkableWorld(overWorld, obstacleTilemaps)) return false;
            if (LavaTerrain.IsBlocked(overWorld)) return false;
        }

        Vector3Int target = origin + step * FireJumpCells;
        if (!grid.cellBounds.Contains(target)) return false;

        Vector2 spot = grid.GetCellCenterWorld(target);

        if (!GridPathfinder.IsWalkableWorld(spot, obstacleTilemaps)) return false;
        if (LavaTerrain.IsBlocked(spot)) return false;
        if (FirePatch.BurnsAt(spot)) return false;

        landing = spot;
        return true;
    }

    // ====================== LO UNICO QUE LA QUEMA ======================
    //
    // Pedido (L2-19): "la excepción es que una bola/ataque de fuego que cae
    // directamente en su posición o dentro de su hitbox la alcance: en ese
    // caso aplicar el daño real de impacto una sola vez y hacer que la coneja
    // escape rápidamente hacia una celda segura distinta. No usar un área
    // amplia que la dañe solo por estar cerca del campo".
    //
    // DENTRO DE SU HITBOX, literal: `OverlapPoint` contra su propio collider,
    // que mide 0.18 de radio. No un círculo generoso alrededor — estar al
    // lado del campo no cuenta.
    //
    // UNA SOLA VEZ por impacto, y por eso se mira el cuadro: un campo de 3×3
    // nace con nueve llamas en el mismo `Update`, y el pedido dice una.
    //
    // Y LA MARCA DE AVISO NO HACE NADA, gratis: `FireWarningMark` no es un
    // `FirePatch`, así que no dispara este aviso. "Una marca de aviso no
    // inflige daño; el impacto sí."

    private int lastFireImpactFrame = -1;

    private void OnEnable()
    {
        FirePatch.Ignited += HandleFireIgnited;
    }

    private void OnDisable()
    {
        FirePatch.Ignited -= HandleFireIgnited;
    }

    private void HandleFireIgnited(Vector2 at, int minDamage, int maxDamage)
    {
        if (health == null || health.CurrentHealth <= 0) return;
        if (damageCollider == null || !damageCollider.OverlapPoint(at)) return;
        if (lastFireImpactFrame == Time.frameCount) return;

        lastFireImpactFrame = Time.frameCount;

        health.TakeDamage(Random.Range(minDamage, maxDamage + 1), at,
            "Fuego de la Grieta");

        FleeFromFire();
    }

    /// <summary>Se va de ahí, a una celda segura y distinta.
    ///
    /// No es un destino nuevo de su rutina: es un tramo suelto que se mete
    /// adelante de todo. Al terminarlo vuelve a decidir normalmente, así que
    /// el huevo que estaba cuidando no se pierde.</summary>
    private void FleeFromFire()
    {
        if (hopping || vortexCaught || rescuing) return;

        for (int radius = 1; radius <= 3; radius++)
        {
            if (!TryFindNearbyCell(transform.position, radius, radius, true,
                    out Vector2 refuge)) continue;

            if (FirePatch.BurnsAt(refuge)) continue;

            // UNA RUTA, NO UNA CELDA SUELTA. `route` se consume celda por
            // celda y cada tramo es un salto de `HopTo`: metiendo acá un
            // destino a tres celdas, ese salto cruzaría lo que hubiera en el
            // medio. Se pide el camino que esquiva el fuego y, si no hay, el
            // normal — el paso a paso ya sabe qué hacer con una llama
            // adelante.
            List<Vector2> escape = SafePath(transform.position, refuge)
                ?? GridPathfinder.FindPath(transform.position, refuge, obstacleTilemaps);

            if (escape == null || escape.Count == 0) continue;

            route.Clear();
            route.AddRange(escape);
            routeIndex = 0;

            // SIN PAUSA: "escape rápidamente". La espera normal entre saltos
            // la dejaría un segundo sentada adentro del incendio.
            waitTimer = 0f;
            waitingForNextDecision = false;
            return;
        }
    }

    /// <summary>Elige una celda válida en el anillo pedido alrededor del huevo.
    /// Para destinos, exige que exista camino desde la posición actual.</summary>
    private bool TryFindNearbyCell(Vector2 anchor, int minRadius, int maxRadius,
        bool requirePath, out Vector2 destination)
    {
        destination = anchor;
        if (grid == null) return GridPathfinder.IsWalkableWorld(anchor, obstacleTilemaps);

        Vector3Int origin = grid.WorldToCell(anchor);
        BoundsInt bounds = grid.cellBounds;
        for (int attempt = 0; attempt < 40; attempt++)
        {
            int radius = random.Next(minRadius, maxRadius + 1);
            int dx = random.Next(-radius, radius + 1);
            int dy = random.Next(-radius, radius + 1);
            if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != radius) continue;

            Vector3Int cell = new Vector3Int(origin.x + dx, origin.y + dy, 0);
            if (!bounds.Contains(cell)) continue;
            if (requirePath && grid.WorldToCell(transform.position) == cell) continue;

            Vector2 candidate = grid.GetCellCenterWorld(cell);
            if (!GridPathfinder.IsWalkableWorld(candidate, obstacleTilemaps)) continue;

            // Un destino ARRIBA del fuego no es un destino: aunque se pudiera
            // llegar, llegar sería pararse en la llama.
            if (FirePatch.BurnsAt(candidate)) continue;

            if (requirePath && SafePath(transform.position, candidate) == null
                && GridPathfinder.FindPath(transform.position, candidate, obstacleTilemaps) == null) continue;

            destination = candidate;
            return true;
        }

        return false;
    }

    // ====================== EL FUEGO ES UNA ZONA PROHIBIDA, NO UNA PARED ======================
    //
    // Pedido (L2-19): "la coneja no debe pisar campos de fuego que ya estén en
    // el suelo. Cuando haya una ruta normal segura, elegirla y evitar el fuego
    // con prioridad alta".
    //
    // SE REUSA `FindPathAvoiding`, que existe desde que los escarabajos
    // hostiles rodean el humo insecticida: "busca camino para un agente que
    // debe evitar una zona adicional sin convertirla en obstáculo global para
    // el resto del juego". Es exactamente esto — el fuego sigue siendo
    // cruzable para todos los demás.
    //
    // Y NO SE INVENTA UNA CONSULTA DE FUEGO: `FirePatch.BurnsAt` es la que ya
    // contesta "¿acá hay fuego de piso?" en todo el proyecto.
    private static readonly System.Func<Vector2, bool> FireThere = FirePatch.BurnsAt;

    /// <summary>El camino de siempre, pero rodeando el fuego. Devuelve null si
    /// no hay ninguno que lo esquive — que es la señal de que toca saltar.</summary>
    private List<Vector2> SafePath(Vector2 from, Vector2 to)
    {
        return GridPathfinder.FindPathAvoiding(from, to, obstacleTilemaps, FireThere);
    }

    /// <summary>Parte de un camino válido y a veces añade un desvío lateral
    /// transitable. El rodeo crea curvas, pero siempre vuelve al mismo huevo.</summary>
    private bool TryBuildCurvedRoute(Vector2 from, Vector2 to, List<Vector2> result)
    {
        result.Clear();

        // PRIMERO EL QUE ESQUIVA EL FUEGO. Si no hay ninguno, se acepta el
        // directo: la coneja igual no va a pisar la llama — el paso a paso la
        // frena antes y resuelve con el salto (ver el hueco de fuego en
        // `Update`). Negarse a moverse acá la dejaría clavada mirando el
        // incendio.
        List<Vector2> direct = SafePath(from, to) ?? GridPathfinder.FindPath(from, to, obstacleTilemaps);
        if (direct == null) return false;

        if (grid != null && direct.Count >= 5)
        {
            for (int attempt = 0; attempt < RouteCurveAttempts; attempt++)
            {
                int index = random.Next(1, direct.Count - 1);
                Vector3Int before = grid.WorldToCell(direct[index - 1]);
                Vector3Int onPath = grid.WorldToCell(direct[index]);
                Vector3Int after = grid.WorldToCell(direct[index + 1]);
                int dx = after.x - before.x;
                int dy = after.y - before.y;
                if (dx == 0 && dy == 0) continue;

                int side = random.Next(0, 2) == 0 ? -1 : 1;
                int distance = random.Next(1, 3);
                Vector3Int detourCell = new Vector3Int(
                    onPath.x - dy * side * distance,
                    onPath.y + dx * side * distance,
                    0);
                if (!grid.cellBounds.Contains(detourCell)) continue;

                Vector2 detour = grid.GetCellCenterWorld(detourCell);
                if (!GridPathfinder.IsWalkableWorld(detour, obstacleTilemaps)) continue;

                if (FirePatch.BurnsAt(detour)) continue;

                List<Vector2> firstLeg = SafePath(from, detour);
                List<Vector2> secondLeg = SafePath(detour, to);
                if (firstLeg == null || secondLeg == null) continue;

                AppendRoute(result, firstLeg, false);
                AppendRoute(result, secondLeg, true);
                if (result.Count > direct.Count) return true;
                result.Clear();
            }
        }

        result.AddRange(direct);
        return true;
    }

    private static void AppendRoute(List<Vector2> destination, List<Vector2> part, bool skipFirst)
    {
        int start = skipFirst && part.Count > 0 ? 1 : 0;
        for (int i = start; i < part.Count; i++) destination.Add(part[i]);
    }

    private IEnumerator HopTo(Vector2 destination)
    {
        hopping = true;
        Vector3 start = transform.position;
        float elapsed = 0f;

        // ====================== EN EL AIRE NO LA PARA NADIE ======================
        //
        // Pedido: "si es necesario actívale algún tipo de inmunidad mientras
        // realice el brinco para que no haya más colisiones en esos momentos y
        // que sigan bloqueando a la coneja de pasar y seguir su huida".
        //
        // Es inmunidad al DAÑO, que es lo que `Health` sabe dar, y alcanza
        // para lo que el pedido busca: la coneja se mueve escribiendo su
        // posición (no empujando un cuerpo físico), así que cruzar por encima
        // de un escarabajo ya le salía — lo que la frenaba era llegar al otro
        // lado con la vida gastada por el camino.
        //
        // Se guarda lo que había y se devuelve al aterrizar: el vórtice usa
        // esta misma bandera (ver `vortexWasInvulnerable`), y dejarla en false
        // a lo bruto le sacaría la suya.
        bool panicHop = Panicking && health != null;
        if (panicHop)
        {
            panicWasInvulnerable = health.IsInvulnerable;
            health.IsInvulnerable = true;
        }

        float hopHeight = panicHop ? PanicHopHeight : HopHeight;
        frame = (frame + 1) % RabbitSpriteFactory.RunFrames.Length;
        if (art != null)
        {
            art.sprite = RabbitSpriteFactory.RunFrames[frame];
            art.flipX = destination.x < start.x;
        }

        while (elapsed < HopDuration)
        {
            // Las telarañas registran su ralentización por posición y dueño.
            // Consultar en cada paso hace que la coneja se frene al entrar y
            // recupere su ritmo al salir o cuando la red se destruye, sin
            // guardar un estado temporal que pueda quedarse pegado.
            float stick = Mathf.Max(
                WebField.GetStick(transform.position, gameObject),
                WebField.GetStick(destination, gameObject));
            float hopSpeed = Mathf.Max(MinimumWebHopSpeed, 1f - stick);
            if (panicHop) hopSpeed *= PanicHopSpeed;
            elapsed += Time.deltaTime * hopSpeed;
            float t = Mathf.Clamp01(elapsed / HopDuration);
            float eased = t * t * (3f - 2f * t);
            Vector3 end = new Vector3(destination.x, destination.y, start.z);
            transform.position = Vector3.Lerp(start, end, eased);
            float height = Mathf.Sin(t * Mathf.PI) * hopHeight;
            if (visual != null) visual.localPosition = Vector3.up * height;
            ApplyShadowHeight(height);
            yield return null;
        }

        if (panicHop && health != null) health.IsInvulnerable = panicWasInvulnerable;

        transform.position = new Vector3(destination.x, destination.y, start.z);
        if (visual != null) visual.localPosition = Vector3.zero;
        ApplyShadowHeight(0f);
        hopping = false;
        waitTimer = RandomRange(MinHopPause, MaxHopPause);
        if (art != null) art.sprite = RabbitSpriteFactory.Idle;
    }

    private void SetIdle()
    {
        if (art != null) art.sprite = RabbitSpriteFactory.Idle;
    }

    private float RandomRange(float min, float max)
    {
        return Mathf.Lerp(min, max, (float)random.NextDouble());
    }

    private Vector3Int EggCell(SecretEgg egg)
    {
        if (egg == null) return Vector3Int.zero;
        return grid != null ? grid.WorldToCell(egg.transform.position) : Vector3Int.zero;
    }

    private static List<SecretEgg> FindAvailableEggs()
    {
        SecretEgg[] found = FindObjectsOfType<SecretEgg>();
        List<SecretEgg> eggs = new List<SecretEgg>(found.Length);
        for (int i = 0; i < found.Length; i++)
            if (found[i] != null && found[i].IsAvailableForRabbit) eggs.Add(found[i]);
        return eggs;
    }

    private static Tilemap[] FindObstacleTilemaps()
    {
        GameObject walls = GameObject.Find("Tilemap");
        GameObject objects = GameObject.Find("Objects");
        GameObject holes = GameObject.Find("Tilemap - Holes");
        return new[]
        {
            walls != null ? walls.GetComponent<Tilemap>() : null,
            objects != null ? objects.GetComponent<Tilemap>() : null,
            holes != null ? holes.GetComponent<Tilemap>() : null
        };
    }

    private void OnDestroy()
    {
        if (health != null)
        {
            health.OnDamaged.RemoveListener(HandleDamaged);
            health.OnDied.RemoveListener(HandleDied);
        }
        if (current == this) current = null;
    }
}
