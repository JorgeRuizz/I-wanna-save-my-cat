using UnityEngine;

using UnityEngine.Tilemaps;

[RequireComponent(typeof(Collider2D))]
public abstract class PickupBase : MonoBehaviour
{
    [Header("Imán base (siempre activo, sin necesidad de ninguna habilidad — corto de alcance a propósito, pero un snap rápido apenas entrás en rango, no una persecución pareja con tu propia velocidad)")]
    [SerializeField] private float weakMagnetRange = 1.2f;
    [SerializeField] private float weakMagnetSpeed = 15f;

    [Header("Imán potente (con la habilidad \"Imán de Loot\" desbloqueada — alcance global, todavía más rápido)")]
    [SerializeField] private float magnetSpeed = 22f;

    [SerializeField] private float pickupDistance = 0.15f;

    [Header("Efecto al soltarse")]
    [SerializeField] private float scatterRadius = 1.2f;
    [Tooltip("Nunca cae más cerca del punto de origen que esto — para que no quede pegado o encima del cofre/caja que lo soltó.")]
    [SerializeField] private float scatterMinRadius = 0.4f;
    [SerializeField] private float scatterDuration = 0.35f;
    [SerializeField] private float scatterArcHeight = 0.4f;

    protected Transform Player { get; private set; }

    /// <summary>Si ahi no se puede aterrizar. Un tipo concreto de pickup
    /// puede sumar sus propios descartes llamando a `base`.
    ///
    /// LA BASE YA DICE QUE NO ENCIMA DE UN MUEBLE: Cofres, Estantes y Cajas
    /// se dibujan por delante del loot, asi que una moneda que cae debajo
    /// queda invisible y pisada (ver `LootDropperBase.IsLootLandingBlocked`).
    /// Vale para TODO el loot y no solo para las monedas: una flecha o una
    /// habilidad debajo del Cofre se pierde igual.</summary>
    protected virtual bool IsScatterLandingBlocked(Vector2 position)
    {
        return LootDropperBase.IsLootLandingBlocked(position);
    }

    /// <summary>Restricción adicional para destinos de caída. Se comprueba
    /// únicamente al buscar el aterrizaje, no en el origen visual.</summary>
    protected virtual bool IsAdditionalScatterLandingBlocked(Vector2 position) => false;

    private Vector2 scatterFrom;
    private Vector2 scatterTo;
    private float scatterTimer;
    private bool isScattering;
    public bool IsScattering => isScattering;

    /// <summary>Posición plana a la que aterriza (o la posición actual si ya
    /// terminó el scatter), para coordinar pickups del mismo tipo.</summary>
    protected Vector2 ScatterLandingPosition => isScattering ? scatterTo : (Vector2)transform.position;

    /// <summary>Posición proyectada en el suelo del pickup. Durante la
    /// dispersión omite el arco visual para que objetos que caen en huecos
    /// puedan consultar el terreno real, aunque su sprite esté en el aire.</summary>
    protected Vector2 GroundPlanarPosition
    {
        get
        {
            if (!isScattering) return transform.position;
            float t = scatterDuration > 0.0001f
                ? Mathf.Clamp01(scatterTimer / scatterDuration) : 1f;
            float eased = 1f - (1f - t) * (1f - t);
            return Vector2.Lerp(scatterFrom, scatterTo, eased);
        }
    }

    private Vector2 scatterBiasDirection;
    private float scatterBiasHalfAngle;
    private bool hasScatterBias;

    /// <summary>Orden de dibujo minimo de cualquier botin tirado en el piso.
    ///
    /// LA NIEVE ESTA EN 1 (ver `SnowstormAttack.PatchSortingOrder`) y las
    /// monedas venian en 1 tambien, los pickups de habilidad en 0. Con el mismo
    /// orden, quien tapa a quien lo decide Unity por su cuenta: durante una
    /// tormenta el botin aparecia y desaparecia debajo de los parches de nieve,
    /// que es lo que se reporto. Los pickups de flecha y de llave ya venian en 2
    /// y nunca tuvieron el problema — esto nada mas lleva a los demas al mismo
    /// lugar.
    ///
    /// Se fuerza por codigo y no prefab por prefab porque es una regla del
    /// juego ("el botin se ve por encima del piso y de lo que caiga sobre el
    /// piso"), no una decision de cada objeto: asi un pickup nuevo nace bien sin
    /// que nadie se acuerde de este numero.
    ///
    /// Es un MINIMO, no una asignacion: quien ya este mas arriba se queda donde
    /// esta (la moneda, por ejemplo, sube a 3 para hacerle lugar a su propia
    /// sombra en 2).</summary>
    public const int LootSortingOrder = 2;

    protected virtual void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;

        // SE GUARDAN ACA Y NO SE BUSCAN DESPUES, por lo mismo que los
        // ordena: son los de este objeto y no cambian. El apagado de la
        // niebla necesita ademas su color de origen, que es el unico lugar
        // donde se lo puede leer sin riesgo de leer ya un color apagado.
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        originalColors = new Color[renderers.Length];

        // Y SU TAMANIO DE ORIGEN, por el mismo motivo y para lo mismo: ver
        // `RestoreAppearance`.
        originalScale = transform.localScale;

        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer renderer = renderers[i];
            if (renderer == null) continue;

            if (renderer.sortingOrder < LootSortingOrder) renderer.sortingOrder = LootSortingOrder;
            originalColors[i] = renderer.color;
        }
    }

    /// <summary>Llamado por quien lo instancia (Chest/BreakableCrate/
    /// GoblinAI, ver LootDropperBase) ANTES de que este objeto llegue a
    /// correr su propio Start() — limita el desparramo a un arco centrado
    /// en "direction" (± halfAngle) en vez de un círculo completo, para que
    /// el loot no caiga hacia atrás de una pared u obstáculo (ej. un cofre
    /// pegado a una pared). Si nunca se llama, se desparrama en círculo
    /// completo como siempre.</summary>
    public void SetScatterDirection(Vector2 direction, float halfAngle)
    {
        if (direction.sqrMagnitude < 0.0001f) return;

        scatterBiasDirection = direction.normalized;
        scatterBiasHalfAngle = halfAngle;
        hasScatterBias = true;
    }

    /// <summary>Agranda (o achica) qué tan lejos sale despedido este pickup al
    /// soltarse. Como `SetScatterDirection`, hay que llamarla ANTES de que
    /// corra su Start, que es donde se calcula el destino del desparramo.
    ///
    /// La usa la explosión de monedas del gatito rescatado (ver `TrappedCat`),
    /// que necesita que salgan disparadas mucho más lejos que el desparramo
    /// corto de un cofre: ahí son unas pocas monedas cayendo al lado del
    /// mueble, acá son más de cien reventando hacia todos lados, y con el
    /// radio de siempre quedarían todas apiladas en el mismo punto.</summary>
    /// <summary>Apaga el esparcido de esta clase.
    ///
    /// La pide el estallido de energia de la muerte (`DeathEnergyBurst`), que
    /// mueve las monedas el mismo — con rebotes y perdiendose en los huecos,
    /// que es justo lo que el esparcido normal evita a proposito. Dos
    /// sistemas moviendo el mismo objeto es el objeto temblando entre dos
    /// destinos.</summary>
    public void CancelScatter()
    {
        isScattering = false;

        // Y QUEDA CANCELADO PARA SIEMPRE, no solo ahora.
        //
        // ACA ESTABA EL BUG DE LAS MONEDAS "QUE BUSCAN POSICION". `Start` pone
        // `isScattering = true`, y `Start` corre al FINAL del cuadro — despues
        // de que `DeathEnergyBurst.SpawnCoin` llamo a este metodo sobre la
        // moneda recien instanciada. O sea que la cancelacion se pisaba sola y
        // el esparcido arrancaba igual.
        //
        // Lo que se veia era literalmente dos sistemas peleando por la misma
        // moneda: el estallido escribiendo `transform.position` con su rebote,
        // y `UpdateScatter` pisandola cada cuadro con una interpolacion hacia
        // un destino que ADEMAS se elige buscando piso valido
        // (`ResolveScatterTarget`). De ahi el movimiento de "se acomodan
        // solas" en vez de salir disparadas.
        scatterCancelled = true;
    }

    private bool scatterCancelled;

    public void SetScatterRadius(float radius, float minRadius)
    {
        if (radius <= 0f) return;

        scatterRadius = radius;
        scatterMinRadius = Mathf.Min(minRadius, radius);
    }

    /// <summary>Ajusta el desparramo de este botín para una explosión fuerte,
    /// antes de que Start calcule su recorrido normal.</summary>
    public void SetViolentScatter(float radius, float minRadius, float duration, float arcHeight)
    {
        SetScatterRadius(radius, minRadius);
        scatterDuration = Mathf.Max(0.05f, duration);
        scatterArcHeight = Mathf.Max(0f, arcHeight);
    }

    protected virtual void Start()
    {
        // No esperar al primer Update: el pickup puede estar dentro del rango
        // de colección/apuesta desde el mismo frame en que se instancia.
        RefreshDarkFog();

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            Player = playerObj.transform;
        }

        // Quien ya dijo que mueve esta cosa el mismo, la mueve el mismo. Ni
        // siquiera se calcula el destino: `ResolveScatterTarget` barre celdas
        // buscando piso valido y seria trabajo tirado.
        if (scatterCancelled) return;

        scatterFrom = transform.position;

        // Si este pickup tiene una huella visual que no debe tapar otro
        // objeto (hoy, las monedas y los libreros), tampoco lo dejes nacer
        // oculto antes de que empiece el desparramo.
        if (IsScatterLandingBlocked(scatterFrom))
        {
            EnsureScatterTilemaps();
            Vector2 clearOrigin = FindNearestClearScatterLanding(scatterFrom);
            if (!IsScatterLandingBlocked(clearOrigin))
            {
                scatterFrom = clearOrigin;
                transform.position = new Vector3(clearOrigin.x, clearOrigin.y, transform.position.z);
            }
        }

        scatterTo = ResolveScatterTarget(scatterFrom + GetScatterOffset());
        scatterTimer = 0f;
        isScattering = true;
    }

    /// <summary>Corrige el destino del desparramo para que no termine adentro
    /// de una pared ni de un hueco.
    ///
    /// EL CASO QUE LO HIZO NECESARIO: las monedas que suelta una nube de
    /// tormenta al reventar (ver `AngryCloud.PopIntoEnergy`). Esa nube está
    /// pegada al borde de arriba de la pantalla, o sea muy probablemente sobre
    /// pared maciza, así que sus monedas caían dentro de muros y de huecos del
    /// tileset — visibles pero imposibles de juntar.
    ///
    /// Se arregla acá y no allá a propósito: TODO el botín del juego usa este
    /// mismo desparramo (goblins, cofres, cajas, la explosión del gatito), y
    /// cualquiera de ellos puede soltar algo cerca de una pared. Resolverlo en
    /// el origen común lo arregla para todos de una vez.
    ///
    /// No empuja el objeto a cualquier lado: lo trae DE VUELTA sobre su propia
    /// línea de vuelo, probando puntos cada vez más cerca del origen. Así el
    /// botín siempre aterriza en la dirección en la que salió despedido, solo
    /// que más corto — que es exactamente lo que pasaría de verdad si rebotara
    /// contra la pared.</summary>
    private Vector2 ResolveScatterTarget(Vector2 target)
    {
        EnsureScatterTilemaps();
        if (IsValidScatterLanding(target)) return target;

        for (int i = ScatterPullbackSteps - 1; i >= 1; i--)
        {
            Vector2 pulled = Vector2.Lerp(scatterFrom, target, i / (float)ScatterPullbackSteps);
            if (IsValidScatterLanding(pulled)) return pulled;
        }

        // NI SIQUIERA EL ORIGEN SIRVE, y lejos de ser el caso raro es el caso
        // NORMAL de las monedas de una nube reventada: la nube vive pegada al
        // borde de arriba de la pantalla, o sea casi siempre sobre pared
        // maciza, así que TODA su línea de vuelo arranca adentro del muro.
        // Rendirse acá dejaba el piso sembrado de monedas incrustadas en las
        // paredes — justo lo que se veía.
        //
        // Se busca la celda caminable más cercana, el mismo rescate que usa
        // `GoblinAI` para un enemigo que quedó fuera del piso jugable.
        if (scatterObstacles == null || scatterObstacles[0] == null) return scatterFrom;

        Vector2 rescued = GridPathfinder.FindNearestWalkable(scatterFrom, scatterObstacles, ScatterRescueRadius);
        if (IsValidScatterLanding(rescued)) return rescued;

        return FindNearestClearScatterLanding(rescued);
    }

    /// <summary>Permite que ESTE objeto termine sobre un hueco y se pierda.
    ///
    /// Por omision el desparramo NUNCA deja caer nada en un pozo: trae el
    /// aterrizaje de vuelta sobre su linea de vuelo hasta encontrar piso. Eso
    /// esta bien para el botin de un cofre, pero no para lo que el Vortice
    /// escupe: ahi la posibilidad de perderlo es parte del trato, y es lo que
    /// hace que matar un Slime cargado adentro de un remolino sea una
    /// decision y no un regalo.
    ///
    /// Las PAREDES se siguen esquivando igual. Caer en un pozo es perder algo;
    /// quedar incrustado en un muro es un objeto roto que nadie puede juntar
    /// ni perder.</summary>
    // ====================== A SALVO DE LOS SLIMES ======================
    //
    // Lo que cae de una division indivisible (ver
    // `SlimeSpawner.DropIndivisible`) no puede ser tragado de nuevo
    // enseguida: en un mapa con veintiun slimes, el objeto que el jugador
    // acaba de liberar desaparecia en la panza del siguiente antes de que
    // llegara a juntarlo, y la pelea no terminaba nunca.
    //
    // Es una marca del OBJETO y no del slime: el que tiene que estar
    // protegido es el botin, lo trague quien lo trague.
    private float slimeProofUntil;

    /// <summary>Que ningun slime pueda tragarlo durante estos segundos.</summary>
    public void MakeSlimeProof(float seconds)
    {
        slimeProofUntil = Mathf.Max(slimeProofUntil, Time.time + Mathf.Max(0f, seconds));
    }

    /// <summary>Si ahora mismo un slime puede tragarlo. Lo pregunta
    /// `SlimeLootStomach.TrySwallow`.</summary>
    public bool CanBeSwallowedBySlime => Time.time >= slimeProofUntil;

    /// <summary>El tamaño con el que nació, antes de que nadie lo encogiera.
    /// </summary>
    private Vector3 originalScale;

    /// <summary>Ese mismo, para quien necesite ENCOGERLO sin encadenar.
    ///
    /// La panza del Slime lo usa para calcular su tamaño de adentro: tomando
    /// el que encuentra, un objeto que ya venía encogido entraba a la panza al
    /// 42% del 42%.</summary>
    public Vector3 BornScale => originalScale;

    /// <summary>Devuelve este botín a como se veía recién soltado: tamaño,
    /// color, componente y colliders.
    ///
    /// ====================== POR QUE ES ABSOLUTO Y NO RELATIVO ======================
    ///
    /// Reporte: "sigue apareciendo loot bug que no puedo recoger porque está
    /// de menor tamaño y con opacidad perdida (...) como si hubieran sido
    /// tragados por un slime".
    ///
    /// Tres cosas encogen y apagan el botín —la panza del Slime, la retirada
    /// de la mesa de dados y ahora el Vórtice— y cada una se anotaba el
    /// tamaño y el alfa QUE ENCONTRO al agarrarlo, para devolvérselos
    /// después. Eso funciona una vez. Encadenadas no: lo que la segunda
    /// anota como "original" es lo que la primera ya había encogido, así que
    /// al soltarlo lo deja al 42% del 42%, apagado, y con un collider
    /// diminuto que casi no se puede tocar. Y basta con que UN camino suelte
    /// sin restaurar para que el siguiente herede la medida mala.
    ///
    /// Acá no se recuerda nada en el momento de agarrar: se vuelve a lo que
    /// el objeto medía en su `Awake`, que es antes de que exista ninguno de
    /// los tres. Encadenar deja de importar.</summary>
    public void RestoreAppearance()
    {
        transform.localScale = originalScale;

        if (renderers != null && originalColors != null)
        {
            for (int i = 0; i < renderers.Length && i < originalColors.Length; i++)
            {
                if (renderers[i] != null) renderers[i].color = originalColors[i];
            }
        }

        enabled = true;

        Collider2D[] colliders = GetComponentsInChildren<Collider2D>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null) colliders[i].enabled = true;
        }
    }

    public void AllowHoleLoss()
    {
        canFallInHoles = true;
    }

    private bool canFallInHoles;

    /// <summary>Los mismos tilemaps, menos el de huecos. Ver `AllowHoleLoss`.
    /// Se arma una sola vez y se comparte, como el otro.</summary>
    private static UnityEngine.Tilemaps.Tilemap[] scatterWallsOnly;

    protected virtual bool IsValidScatterLanding(Vector2 position)
    {
        UnityEngine.Tilemaps.Tilemap[] mapas = scatterObstacles;

        if (canFallInHoles && scatterObstacles != null)
        {
            if (scatterWallsOnly == null || scatterWallsOnly[0] != scatterObstacles[0])
            {
                scatterWallsOnly = new[]
                {
                    scatterObstacles[0],
                    scatterObstacles.Length > 1 ? scatterObstacles[1] : null,
                    null,
                };
            }

            mapas = scatterWallsOnly;
        }

        if (mapas != null && !GridPathfinder.IsWalkableWorld(position, mapas)) return false;
        if (IsScatterLandingBlocked(position)) return false;

        // ====================== Y EL CAMINO TAMBIEN CUENTA ======================
        //
        // Reporte: "las monedas deben chocar [con] el bookshelf: actualmente
        // lo atraviesan y cruzan el pasillo".
        //
        // Hasta acá solo se miraba DONDE CAE. El vuelo es una interpolación
        // recta desde donde salió, así que un destino limpio del otro lado de
        // un librero daba por bueno un trayecto que lo atraviesa entero: la
        // moneda pasaba por adentro del mueble y aterrizaba en el pasillo de
        // enfrente.
        //
        // Se usa la MISMA regla para el camino que para el aterrizaje
        // (`IsScatterLandingBlocked`, que ya conoce la huella de cada
        // mueble), así que no hay dos criterios que se puedan desincronizar:
        // lo que no sirve para caer tampoco sirve para cruzar.
        return !IsScatterPathBlocked(position);
    }

    /// <summary>Si el punto caminable más cercano cae dentro del área visual
    /// de un objeto que oculta el pickup, busca la primera celda libre a su
    /// alrededor.</summary>
    /// <summary>Si el vuelo recto hasta ahí cruza un mueble.
    ///
    /// Se muestrea el segmento en pasos de un quinto de celda: más fino no
    /// cambia el resultado —la huella más angosta del juego es más ancha que
    /// eso— y más grueso deja colar la esquina de un librero.
    ///
    /// SI EL ORIGEN YA ESTA ADENTRO DE UN MUEBLE no se mira nada: es el caso
    /// normal de lo que suelta el propio librero al romperse, y ahí exigir un
    /// camino limpio rechazaría todos los destinos y el botín se quedaría
    /// amontonado en su celda.</summary>
    private bool IsScatterPathBlocked(Vector2 target)
    {
        if (IsScatterLandingBlocked(scatterFrom)) return false;

        float distance = Vector2.Distance(scatterFrom, target);
        int steps = Mathf.CeilToInt(distance / ScatterPathStep);

        for (int i = 1; i <= steps; i++)
        {
            Vector2 point = Vector2.Lerp(scatterFrom, target, i / (float)steps);

            if (IsScatterLandingBlocked(point)) return true;
        }

        return false;
    }

    private const float ScatterPathStep = 0.2f;

    private Vector2 FindNearestClearScatterLanding(Vector2 origin)
    {
        if (scatterObstacles == null || scatterObstacles[0] == null) return origin;

        Tilemap grid = scatterObstacles[0];
        Vector3Int center = grid.WorldToCell(origin);

        for (int radius = 1; radius <= ScatterRescueRadius; radius++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) != radius) continue;

                    Vector3 candidate = grid.GetCellCenterWorld(center + new Vector3Int(x, y, 0));
                    if (IsValidScatterLanding(candidate)) return candidate;
                }
            }
        }

        return origin;
    }

    /// <summary>En cuántos pasos se prueba el camino de vuelta. Pocos a
    /// propósito: esto corre una vez por objeto soltado y una moneda no
    /// necesita precisión de milímetro para quedar agarrable.</summary>
    private const int ScatterPullbackSteps = 6;

    /// <summary>Hasta qué distancia, en celdas, se busca piso cuando el objeto
    /// nació adentro de una pared. Generoso porque una nube puede reventar
    /// bastante adentro de un bloque macizo.</summary>
    private const int ScatterRescueRadius = 10;

    private static UnityEngine.Tilemaps.Tilemap[] scatterObstacles;

    /// <summary>Los mismos tres tilemaps que mira todo el mundo en este
    /// proyecto, buscados por nombre una sola vez para TODOS los pickups: con
    /// cien monedas cayendo a la vez, buscarlos por objeto sería cien búsquedas
    /// de escena en el mismo cuadro.</summary>
    private static void EnsureScatterTilemaps()
    {
        if (scatterObstacles != null && scatterObstacles[0] != null) return;

        GameObject walls = GameObject.Find("Tilemap");
        GameObject objects = GameObject.Find("Objects");
        GameObject holes = GameObject.Find("Tilemap - Holes");

        if (walls == null) return;

        scatterObstacles = new[]
        {
            walls.GetComponent<UnityEngine.Tilemaps.Tilemap>(),
            objects != null ? objects.GetComponent<UnityEngine.Tilemaps.Tilemap>() : null,
            holes != null ? holes.GetComponent<UnityEngine.Tilemaps.Tilemap>() : null,
        };
    }

    private Vector2 GetScatterOffset()
    {
        // Mismo radio que un círculo completo (Random.insideUnitCircle),
        // pero nunca más cerca que Scatter Min Radius (para no quedar
        // pegado al cofre/caja) — y si hay un sesgo de dirección puesto, el
        // ÁNGULO se limita a un arco de ±halfAngle alrededor de esa
        // dirección en vez de cualquier ángulo entre 0 y 360.
        float minRadius = Mathf.Min(scatterMinRadius, scatterRadius);
        float radius = Mathf.Lerp(minRadius, scatterRadius, Mathf.Sqrt(Random.value));

        if (!hasScatterBias)
        {
            float freeAngleRad = Random.value * Mathf.PI * 2f;
            return new Vector2(Mathf.Cos(freeAngleRad), Mathf.Sin(freeAngleRad)) * radius;
        }

        float baseAngleDeg = Mathf.Atan2(scatterBiasDirection.y, scatterBiasDirection.x) * Mathf.Rad2Deg;
        float angleDeg = baseAngleDeg + Random.Range(-scatterBiasHalfAngle, scatterBiasHalfAngle);
        float angleRad = angleDeg * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad)) * radius;
    }

    /// <summary>Cada cuanto se revisa si quedo sobre un hueco. No por cuadro:
    /// un pickup quieto sobre piso firme no se cae solo, y esto corre para
    /// TODOS los que haya en el piso.</summary>
    // ==================================================== el loot en la niebla

    /// <summary>Cada cuanto se vuelve a preguntar si sigue bajo la niebla.
    ///
    /// NO ALCANZA CON DECIDIRLO AL CAER, y por eso esto es un reloj y no una
    /// bandera que se escribe una vez: una zona oscura se LIMPIA a mitad de
    /// partida (ver `DarkZone.cleared`), y en ese momento todo el loot que
    /// quedo adentro tiene que volver a ser recogible y volver a su color.
    ///
    /// Un tercio de segundo, el mismo ritmo que la revision del hueco de
    /// abajo: es un cambio que el jugador provoca caminando, no un cuadro
    /// critico.</summary>
    private const float DarkFogCheckSeconds = 0.3f;

    /// <summary>Cuanto se apaga el dibujo bajo la niebla.
    ///
    /// Tiene que leerse como "esto no se puede agarrar" sin que el objeto
    /// desaparezca: si no se viera nada, el jugador no sabria que hay loot
    /// esperando a que limpie la zona, que es justamente el anzuelo.
    /// Oscurecer Y transparentar las dos cosas, porque solo bajar el alfa
    /// sobre un piso oscuro casi no cambia nada.</summary>
    private const float DarkFogDim = 0.42f;
    private const float DarkFogAlpha = 0.55f;

    private SpriteRenderer[] renderers;
    private Color[] originalColors;
    private float darkFogTimer;
    private bool underDarkFog;

    /// <summary>Si esta bajo la niebla de una zona oscura sin limpiar.
    ///
    /// ====================== LAS CUATRO PUERTAS ======================
    ///
    /// El pedido era que el loot de las zonas oscuras "no se pueda recoger ni
    /// apostar en la ruleta (ni lo debe detectar)" y que se vea apagado. Eso
    /// son cuatro cosas y las cuatro preguntan ESTO:
    ///
    ///   1. no se recoge        -> `Update`, junto a la pausa del loot
    ///   2. no lo persigue el iman -> el mismo `return` que la anterior
    ///   3. no se apuesta       -> `LuckyDiceStake.Describe` devuelve null
    ///   4. se ve apagado       -> `ApplyDarkFogTint`
    ///
    /// LA SEGUNDA NO ES UN ADORNO. Si el iman pudiera arrastrarlo, lo sacaria
    /// de la zona oscura — y afuera ya seria recogible. Seria un agujero que
    /// anula la regla entera, no un detalle de comodidad. Es el mismo motivo
    /// que explica la pausa del loot unas lineas mas abajo.</summary>
    public bool UnderDarkFog
    {
        get
        {
            // La apuesta puede consultar un pickup antes de su primer Update,
            // y DarkZone puede haberse limpiado entre dos revisiones visuales.
            // Mantener esta puerta sincronizada también protege esos accesos.
            RefreshDarkFog();
            return underDarkFog;
        }
    }

    /// <summary>Vuelve a preguntar y, si cambio, apaga o devuelve el color.
    ///
    /// El color se escribe SOLO EN EL CAMBIO y no cuadro a cuadro: varios
    /// pickups animan su propio color al morir (la moneda que se cae al vacio
    /// se desvanece, ver `CoinPickup`), y repintar todos los cuadros les
    /// pisaria la animacion.</summary>
    private void RefreshDarkFog()
    {
        bool dark = DarkZone.ZoneAt(transform.position) != null;
        if (dark == underDarkFog) return;

        underDarkFog = dark;
        ApplyDarkFogTint(dark);
    }

    private void ApplyDarkFogTint(bool dark)
    {
        if (renderers == null) return;

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;

            Color origin = originalColors[i];
            renderers[i].color = dark
                ? new Color(origin.r * DarkFogDim, origin.g * DarkFogDim,
                    origin.b * DarkFogDim, origin.a * DarkFogAlpha)
                : origin;
        }
    }

    private const float HoleCheckSeconds = 0.35f;

    private float holeCheckTimer;

    /// <summary>Se lo traga el vacio.
    ///
    /// ====================== POR QUE HACE FALTA UNA RED DE SEGURIDAD ======================
    ///
    /// El desparramo YA evita los huecos al elegir donde aterrizar (ver
    /// `IsValidScatterLanding`). Pero elegir bien el destino no alcanza,
    /// porque despues de aterrizar al loot lo siguen moviendo otras cosas: un
    /// empujon, el Vortice, una explosion, el iman cuando el jugador muere a
    /// mitad del tiron.
    ///
    /// Asi que ademas de elegir bien, se revisa. Si quedo sobre un hueco, se
    /// cae — con el mismo polvo con el que se pierden las monedas de la
    /// muerte (`DeathEnergyBurst.Lose`), para que se lea como que se lo trago
    /// el pozo y no como que desaparecio.</summary>
    private void SwallowIfOverHole()
    {
        if (!LavaTerrain.IsHole(transform.position)) return;

        ArrowFx.Burst(transform.position, 4, new Color(0.55f, 0.48f, 0.3f),
            0.08f, 0.25f, 0.2f);

        Destroy(gameObject);
    }

    protected virtual void Update()
    {
        // ANTES DEL DESPARRAMO Y NO DESPUES: el loot que un cofre escupe
        // dentro de una zona oscura tiene que verse apagado desde que vuela,
        // no recien cuando se detiene.
        darkFogTimer -= Time.deltaTime;
        if (darkFogTimer <= 0f)
        {
            darkFogTimer = DarkFogCheckSeconds;
            RefreshDarkFog();
        }

        if (isScattering)
        {
            UpdateScatter();
            return;
        }

        // Ya quieto: se revisa que el suelo siga ahi. Ver `SwallowIfOverHole`.
        holeCheckTimer -= Time.deltaTime;
        if (holeCheckTimer <= 0f)
        {
            holeCheckTimer = HoleCheckSeconds;
            SwallowIfOverHole();
        }

        if (Player == null) return;

        float dist = Vector2.Distance(transform.position, Player.position);

        // EL LOOT PAUSADO NI SE RECOGE NI SE PERSIGUE. Las dos cosas, y la
        // segunda importa tanto como la primera: si solo se frenara la
        // recogida, el iman seguiria amontonando todo encima del jugador y en
        // el instante en que la pausa termina lo levantaria igual de golpe.
        // Pausado, el loot se queda donde cayo.
        if (CollectionSuspended) return;

        // Y LO MISMO EL LOOT BAJO LA NIEBLA, por los dos motivos de arriba:
        // no se recoge, y tampoco se deja arrastrar por el iman hasta
        // afuera de la zona. Ver `UnderDarkFog`.
        if (UnderDarkFog) return;

        if (dist <= pickupDistance)
        {
            // UN PICKUP PUEDE DECIR QUE NO, y entonces NO se destruye: se queda
            // en el piso esperando. Lo usa la munición cuando el carcaj de ese
            // tipo está lleno (ver `ArrowPickup.CanCollect`).
            //
            // Es importante que la negativa venga de acá y no de un `Collect`
            // que no haga nada: si el objeto se destruyera igual, el jugador
            // habría PERDIDO el loot por tener el inventario lleno — que es lo
            // contrario de lo que se busca.
            if (Held) return;
            if (!CanCollect()) return;

            Collect();
            Destroy(gameObject);
            return;
        }

        // TENERLO Y USARLO SON DOS COSAS. El iman se puede apagar con la M
        // (ver `LuckyDiceAbility`): apagado, las cosas se quedan en el piso,
        // que es de donde salen las apuestas de los Dados de la Suerte. El
        // iman flojo de base sigue funcionando igual, apagado o no — es el que
        // evita tener que pisar cada moneda con precision.
        // Lo retenido no se mueve ni con el iman mas fuerte: el cristal de
        // Midas esta clavado al piso hasta que alguien lo rompe.
        if (Held) return;

        bool strongMagnet = PlayerProgress.LootMagnetUnlocked && PlayerProgress.LootMagnetEnabled;

        // Sin la habilidad, el imán "de base" solo actúa si ya estás bastante
        // cerca (Weak Magnet Range) — apenas se nota, nada de perseguir desde
        // lejos. Con la habilidad desbloqueada no hay límite de distancia a
        // propósito: SIEMPRE va detrás del jugador, sin importar qué tan
        // lejos esté (alcance global, como se pidió), y bastante más rápido.
        if (!strongMagnet && dist > weakMagnetRange) return;

        float speed = strongMagnet ? magnetSpeed : weakMagnetSpeed;
        Vector2 dir = ((Vector2)Player.position - (Vector2)transform.position).normalized;
        transform.position += (Vector3)(dir * speed * Time.deltaTime);
    }

    // ==================================================== la pausa del loot

    /// <summary>Cuantas cosas estan pidiendo que el loot no se recoja ahora.
    ///
    /// SE CUENTA EN VEZ DE SER UN BOOL, por el mismo motivo que
    /// `PlayerInputLock`: si dos sistemas lo piden a la vez, el primero que
    /// suelte no puede destrabarlo por el otro.
    ///
    /// EXISTE POR EL ESTALLIDO DE ENERGIA. Al morir, el jugador escupe toda su
    /// energia en monedas (ver `DeathEnergyBurst`) — y reaparece EN EL MISMO
    /// SITIO donde acaban de caer. Sin esta pausa las recogia todas en el
    /// primer cuadro, asi que el estallido no se veia nunca y perder la
    /// energia no costaba nada: el castigo existia en el codigo y no en la
    /// partida.
    ///
    /// VA EN `PickupBase` Y NO EN UN SISTEMA APARTE porque este es el unico
    /// lugar por el que pasa TODO el loot del juego: monedas, flechas,
    /// habilidades y llaves. Un segundo sistema de recogida seria un segundo
    /// lugar donde arreglar el proximo bug de recogida.</summary>
    private static int collectionHolds;

    /// <summary>True mientras el loot no se pueda recoger.</summary>
    public static bool CollectionSuspended => collectionHolds > 0;

    public static void SuspendCollection()
    {
        collectionHolds++;
    }

    public static void ResumeCollection()
    {
        collectionHolds--;
        if (collectionHolds < 0) collectionHolds = 0;
    }

    /// <summary>Destraba todo. La llama la carga de una partida y "Empezar de
    /// Nuevo": una cuenta que sobreviva a cambiar de partida dejaria el loot
    /// intocable para siempre, y eso es peor que cualquier cosa que esta pausa
    /// pueda estar evitando.</summary>
    public static void ResumeAllCollection()
    {
        collectionHolds = 0;
    }

    protected abstract void Collect();

    /// <summary>Si el jugador puede llevárselo AHORA. False lo deja en el piso.
    /// Por defecto todo se puede agarrar; solo lo sobrescribe quien tenga un
    /// límite (ver `ArrowPickup`).</summary>
    /// <summary>Si algo lo tiene retenido en el piso: no se recoge y el iman
    /// no lo mueve.
    ///
    /// EXISTE PARA EL ORO ENCADENADO (ver `MidasSealCurse`), pero se pregunta
    /// aca y no alla por el motivo de siempre: este es el unico punto por el
    /// que pasa TODO el loot del juego. Una segunda via de recogida que no
    /// mirara el sello seria una forma de cobrar las monedas selladas sin
    /// romper el cristal.</summary>
    protected virtual bool Held => false;

    protected virtual bool CanCollect()
    {
        return true;
    }

    private void UpdateScatter()
    {
        scatterTimer += Time.deltaTime;
        float t = Mathf.Clamp01(scatterTimer / scatterDuration);
        float eased = 1f - (1f - t) * (1f - t);

        Vector2 flatPos = Vector2.Lerp(scatterFrom, scatterTo, eased);
        float arc = scatterArcHeight * 4f * t * (1f - t);
        transform.position = new Vector3(flatPos.x, flatPos.y + arc, transform.position.z);

        if (t >= 1f)
        {
            isScattering = false;
            transform.position = scatterTo;
        }
    }
}
