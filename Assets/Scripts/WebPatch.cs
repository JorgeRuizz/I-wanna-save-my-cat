using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Dónde hay telaraña pegada en el piso, y cuánto frena.
///
/// POR QUÉ UN REGISTRO POR CÍRCULOS Y NO POR CELDAS. `SnowField` guarda celdas
/// porque la nieve cae por celdas; una telaraña es un círculo con un centro y
/// un radio, y redondearla a celdas le comería justo el borde — que es donde el
/// jugador pelea por salir. Son pocas a la vez (una bomba y un par de parches),
/// así que recorrerlas de punta a punta cuesta menos que mantener un
/// diccionario.
///
/// Y DEVUELVE EL VALOR MÁS FUERTE, no la suma: dos telas superpuestas no te
/// dejan más pegado que la peor de las dos. Sumando, dos parches encimados te
/// clavarían en el lugar para siempre.
///
/// CADA TELA SABE QUIEN LA PUSO, y a ése no lo frena.
///
/// Esto antes no existía, y la explicación que había acá era que la Araña "no
/// preguntaba". Dejó de ser cierto el día que los enemigos empezaron a atorarse
/// en las telas: la Araña se mueve con `GoblinAI`, y `GoblinAI` SÍ pregunta
/// (ver `GoblinAI.WebSlowdown`). Desde entonces la Araña se atrapaba sola con
/// su propia bomba — tiraba la trampa a sus pies, que es justo para lo que
/// sirve, y se quedaba pegada adentro.
///
/// SE EXCLUYE AL DUEÑO Y NO A "LAS ARAÑAS". Es la diferencia entre una regla y
/// una excepción: una araña no es inmune a la seda, es inmune a LA SUYA. Así,
/// una segunda Araña sí se frena con la tela de la primera —es otro enemigo,
/// que es lo que corresponde— sin que nadie tenga que acordarse de escribir ese
/// caso. Y el día que algo más ponga telas, la regla ya está puesta.
/// </summary>
public static class WebField
{
    private struct Patch
    {
        public Vector2 center;
        public float radius;
        public float stick;

        /// <summary>Quién la puso, como id de instancia y no como referencia.
        ///
        /// El id porque esto se compara en el bucle más caliente del juego —una
        /// vez por cuadro por cada enemigo que camina— y comparar dos enteros
        /// no tiene nada del costo ni de los bordes raros de comparar dos
        /// referencias de Unity, que para un objeto ya destruido pasan por una
        /// comprobación especial. Y sirve igual: el dueño muerto simplemente no
        /// coincide con nadie.
        ///
        /// 0 = sin dueño. Esa tela frena a todos.</summary>
        public int ownerId;
    }

    private static readonly List<Patch> patches = new List<Patch>();

    /// <summary>Cuánto frena la tela de un disparo: camina lento, pero camina.
    /// </summary>
    public const float ShotStick = 0.72f;

    /// <summary>Y cuánto la bomba: casi clavado. No es 1 a propósito —
    /// inmovilizar del todo al jugador es quitarle el juego de las manos, y lo
    /// que esta trampa tiene que producir es que PELEE por salir, no que mire.
    /// Con 0.9 se arrastra, y arrastrarse hacia el borde es una decisión.
    /// </summary>
    public const float BombStick = 0.9f;

    /// <summary>Anota una tela. `owner` es quien la puso, y es el único al que
    /// no va a frenar; null si no la puso nadie en particular.</summary>
    public static int Register(Vector2 center, float radius, float stick, GameObject owner)
    {
        patches.Add(new Patch
        {
            center = center,
            radius = radius,
            stick = stick,
            ownerId = owner != null ? owner.GetInstanceID() : 0,
        });

        return patches.Count - 1;
    }

    /// <summary>Cuánto frena el piso en ese punto PARA QUIEN PREGUNTA: 0 sin
    /// tela, hasta casi 1 dentro de una bomba.
    ///
    /// `asker` es el que se va a frenar. Se pide siempre, aunque el jugador no
    /// ponga telas nunca: un parámetro opcional acá sería una trampa para el
    /// próximo que agregue algo que camine, porque olvidárselo no da error — da
    /// un bicho que se atrapa solo, y eso recién se ve jugando.</summary>
    public static float GetStick(Vector2 worldPosition, GameObject asker)
    {
        float worst = 0f;
        int askerId = asker != null ? asker.GetInstanceID() : 0;

        for (int i = 0; i < patches.Count; i++)
        {
            Patch p = patches[i];

            // Su propia tela no lo toca.
            if (p.ownerId != 0 && p.ownerId == askerId) continue;

            if ((worldPosition - p.center).sqrMagnitude > p.radius * p.radius) continue;
            if (p.stick > worst) worst = p.stick;
        }

        return worst;
    }

    public static void Unregister(Vector2 center, float radius)
    {
        for (int i = patches.Count - 1; i >= 0; i--)
        {
            if (patches[i].center != center) continue;
            if (!Mathf.Approximately(patches[i].radius, radius)) continue;

            patches.RemoveAt(i);
            return;
        }
    }

    /// <summary>Se limpia al recargar el nivel. Sin esto, el jugador del nivel
    /// siguiente camina lento sobre telarañas que ya no existen — el mismo
    /// motivo por el que `SnowField` y `ExitHole` también se limpian.</summary>
    public static void ClearAll()
    {
        patches.Clear();
    }
}

/// <summary>
/// Una telaraña puesta en el piso: el dibujo, su registro en `WebField` y lo
/// que tarda en secarse.
///
/// Y PUEDE ESTAR ARDIENDO (ver `Spawn` con daño): la tela de la Araña de Lava
/// atrapa y quema a la vez, que es una cosa sola y no dos trampas encimadas —
/// te frena JUSTO donde te está quemando, así que el costo de salir y el daño
/// por quedarte son el mismo problema. Una tela normal te hace perder tiempo;
/// ésta te hace perder vida por el tiempo que perdés.
///
/// SE APAGA DESVANECIÉNDOSE Y SE DESREGISTRA ANTES DE DESAPARECER DEL TODO, a
/// propósito. Si la tela dejara de frenar en el mismo instante en que se vuelve
/// invisible, el jugador tendría medio segundo de pelear contra algo que ya no
/// ve; soltándolo antes, lo último que pasa es que ya puede correr aunque
/// todavía quede un rastro dibujado. De los dos errores posibles, ése es el que
/// no se siente injusto.
/// </summary>
public class WebPatch : MonoBehaviour
{
    private float radius;
    private float life;
    private float maxLife;
    private bool registered;

    /// <summary>LOS LIMITES DEL FUEGO, todos juntos y explicados, porque una
    /// trampa que quema mientras te frena es lo más fácil de volver injusto que
    /// tiene este juego: no te deja irte Y te saca vida.
    ///
    ///  - `BurnTickInterval` es cada cuánto cobra. Lo bastante espaciado como
    ///    para que entrar y salir rápido cueste UN tic y no una ráfaga: el
    ///    jugador que reacciona bien tiene que poder pagar poco.
    ///  - `MaxBurnTickDamage` es el techo del escalado por ronda. Una trampa de
    ///    la que no se sale no puede además crecer sin límite, o en las rondas
    ///    altas pisarla una vez sería morirse.
    ///  - Y la quemadura PERSISTENTE (`BurningEffect`) solo se prende si la
    ///    víctima no está ya ardiendo. Ese es el "cooldown" y es el más claro
    ///    posible: no se puede estar más en llamas que en llamas. Quedarse
    ///    adentro no apila nada — vuelve a prenderte recién cuando se te
    ///    apagó.</summary>
    private const float BurnTickInterval = 0.55f;
    public const int MaxBurnTickDamage = 9;

    private const string BurnSourceName = "Telaraña ardiente";

    private static readonly Color BurnWebColor = new Color(1f, 0.42f, 0.12f);
    private static readonly Color EmberColor = new Color(1f, 0.62f, 0.15f);

    /// <summary>La quemadura que deja encima: corta, porque la tela ya te está
    /// cobrando mientras estás adentro. Lo que esto agrega es que salir no sea
    /// gratis del todo.</summary>
    private const float StuckBurnDuration = 2.2f;
    private const float StuckBurnTickInterval = 0.8f;

    /// <summary>Quién la puso. `WebField` ya lo sabe para el freno, pero el
    /// fuego lo cobra desde acá, así que el parche necesita su propia copia.
    /// Dos lugares que guardan lo mismo es un riesgo conocido — acá se banca
    /// porque los dos los escribe la MISMA línea de `Spawn`, así que no hay
    /// camino por el que puedan discrepar.</summary>
    private GameObject ownerObject;

    private int burnTickDamage;
    private float fireIntensity;
    private float burnTimer;
    private float emberTimer;

    private bool Burns
    {
        get { return burnTickDamage > 0 && fireIntensity > 0f; }
    }

    private SpriteRenderer spriteRenderer;
    private Vector2 center;

    /// <summary>Planta una telaraña. `big` elige entre la bomba y el parche de
    /// un disparo — cambia el dibujo, el radio, cuánto pega y cuánto dura, que
    /// son las cuatro cosas que las diferencian.
    ///
    /// `owner` es a quién NO va a frenar: la Araña que la puso (ver el
    /// comentario de `WebField`). null para una tela de nadie.</summary>
    public static WebPatch Spawn(Vector2 position, bool big, GameObject owner)
    {
        return Spawn(position, big, owner, 0, 0f);
    }

    /// <summary>Igual, pero ardiendo.
    ///
    /// `burnTickDamage` es lo que saca por tic a quien esté adentro, y
    /// `fireIntensity` (0 a 1) cuánto fuego se ve. VAN SEPARADOS Y ES A
    /// PROPOSITO: el daño lo decide el balance y lo ve el número de vida, pero
    /// lo que el jugador usa para decidir si entra o no es cuánto arde A LA
    /// VISTA. Que los dos crezcan con la ronda desde el mismo lugar (ver
    /// `SpiderAI`) es lo que hace que mirarla alcance para saber cuánto duele;
    /// que sean dos parámetros es lo que permite que eso se pueda ajustar sin
    /// mentir.
    ///
    /// Con cualquiera de los dos en cero, es una tela normal.</summary>
    public static WebPatch Spawn(Vector2 position, bool big, GameObject owner,
        int burnTickDamage, float fireIntensity)
    {
        GameObject obj = new GameObject(big ? "TelaranaBomba" : "Telarana");
        obj.transform.position = new Vector3(position.x, position.y, 0f);

        WebPatch patch = obj.AddComponent<WebPatch>();

        patch.center = position;
        patch.ownerObject = owner;
        patch.burnTickDamage = Mathf.Clamp(burnTickDamage, 0, MaxBurnTickDamage);
        patch.fireIntensity = Mathf.Clamp01(fireIntensity);
        patch.burnTimer = BurnTickInterval;
        patch.radius = big ? 3.1f : 0.95f;
        patch.maxLife = big ? 7f : 5f;
        patch.life = patch.maxLife;

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();

        // RECORTADA CONTRA LAS PAREDES. Una tela es un círculo de hasta 3.1 de
        // radio plantado donde cayó la Araña: contra cualquier muro, medio
        // dibujo quedaba encima de la pared y el resto asomaba del otro lado,
        // como si la seda atravesara la piedra.
        //
        // Se mide una distancia por radio y se corta cada uno donde encuentra
        // pared, así que la tela se detiene EN el límite en vez de pasarlo. En
        // piso abierto no se mide nada que cortar y se usa la textura cacheada
        // de siempre — que es el caso normal y no cuesta nada.
        float[] reach = MeasureReach(position, patch.radius, big, owner);

        if (reach == null)
        {
            renderer.sprite = big ? WebSpriteFactory.Big : WebSpriteFactory.Small;
        }
        else
        {
            renderer.sprite = WebSpriteFactory.BuildClipped(big, reach);
            patch.ownsSprite = true;
        }

        // Se reusa el dibujo de la tela normal, teñido. Una tela de fuego no es
        // otra cosa: es LA MISMA tela, prendida. Dibujar una distinta rompería
        // esa lectura y además obligaría al jugador a aprender dos siluetas
        // para una sola mecánica.
        if (patch.Burns) renderer.color = BurnWebColor;

        // Por debajo de todo lo que camina (cuerpos en 4) y por encima del piso
        // y los muebles (3): la tela está EN el suelo, y lo que la pisa tiene
        // que verse encima de ella.
        renderer.sortingOrder = 3;

        patch.spriteRenderer = renderer;

        // El sprite se dibuja a 32 px por unidad, así que hay que escalarlo
        // para que su radio dibujado sea el radio que de verdad frena. Si no,
        // el jugador se frena donde no hay nada dibujado — o peor, pisa tela
        // que no frena.
        float spriteRadius = renderer.sprite.bounds.extents.x;
        float scale = patch.radius / Mathf.Max(0.01f, spriteRadius);
        obj.transform.localScale = new Vector3(scale, scale, 1f);

        WebField.Register(position, patch.radius, big ? WebField.BombStick : WebField.ShotStick, owner);
        patch.registered = true;

        ArrowFx.Burst(position, big ? 26 : 10, new Color(1f, 0.45f, 0.25f), 0.14f, 0.5f, 0.45f);

        return patch;
    }

    /// <summary>Mide hasta dónde puede llegar cada radio de la tela antes de
    /// toparse con una pared. Devuelve null si no hay nada que recortar.
    ///
    /// SE REUSA EL MISMO JUEZ QUE TODO LO DEMAS: `GridPathfinder
    /// .IsWalkableWorld`, que ya mira las tres capas de tilemap, las rocas
    /// (`DynamicObstacles`) y las barricadas. Preguntar por nuestra cuenta qué
    /// es pared sería una segunda definición de "pared" y, el día que cambie
    /// una, la tela sería lo único que no se entera.
    ///
    /// LOS TILEMAPS SALEN DE QUIEN TIRO LA TELA. La Araña es un `GoblinAI` y
    /// ya los tiene resueltos para su propio pathfinding, así que no hay que
    /// buscarlos de nuevo. Si no hay dueño —o el dueño no es un enemigo, como
    /// la flecha que arrastra seda— se buscan por nombre una sola vez, al
    /// nacer la tela, que pasa un puñado de veces por partida.
    ///
    /// SI NO HAY TILEMAPS, NO SE RECORTA NADA. `IsWalkableWorld` devuelve true
    /// con tilemaps vacíos, así que el resultado es "todo libre" y la tela sale
    /// exactamente como salía antes de este cambio.</summary>
    private static float[] MeasureReach(Vector2 center, float radius, bool big, GameObject owner)
    {
        Tilemap[] maps = ResolveObstacleTilemaps(owner);
        if (maps == null) return null;

        int spokes = big ? WebSpriteFactory.BigSpokes : WebSpriteFactory.SmallSpokes;

        // DOS MUESTRAS POR RADIO: la del radio y la del ángulo que queda entre
        // él y el siguiente. La de en medio es para las cuerdas — ver
        // `WebSpriteFactory.ChordFits`: entre dos radios de la tela grande hay
        // casi una celda de arco, suficiente para que una esquina de pared se
        // escondiera ahí y la cuerda le pasara por encima.
        int samples = spokes * 2;

        float[] reach = new float[samples];
        bool anyClipped = false;

        for (int i = 0; i < samples; i++)
        {
            float angle = i * Mathf.PI * 2f / samples;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            float limit = radius;
            float lastClear = 0f;

            // EL BORDE SE MUESTREA SIEMPRE, y por eso se cuentan pasos en vez
            // de sumar de a `ProbeStep` hasta pasarse. Con un radio de 3.1 y
            // un paso de 0.25, un bucle "mientras r <= radio" se detiene en
            // 3.00 y deja los últimos 0.1 sin mirar — justo la punta del
            // radio, que es la parte que se mete en la pared. El simulador
            // encontraba ahí los cuatro puntos que quedaban sobre la piedra.
            int steps = Mathf.CeilToInt(radius / ProbeStep);

            for (int step = 1; step <= steps; step++)
            {
                float r = Mathf.Min(step * ProbeStep, radius);

                if (GridPathfinder.IsWalkableWorld(center + dir * r, maps))
                {
                    lastClear = r;
                    continue;
                }

                // Se corta en la ÚLTIMA muestra libre, no en la que ya tocó
                // pared: la tela tiene que terminar contra el muro, no
                // metiéndose un paso adentro.
                limit = lastClear;
                anyClipped = true;
                break;
            }

            reach[i] = Mathf.Clamp01(limit / radius);
        }

        return anyClipped ? reach : null;
    }

    /// <summary>Cada cuánto se pregunta, al medir. Un cuarto de celda: más
    /// fino no cambia el dibujo —el radio se dibuja de a medio píxel de
    /// textura— y más grueso deja la tela asomando media celda sobre la
    /// pared.</summary>
    private const float ProbeStep = 0.25f;

    private static Tilemap[] ResolveObstacleTilemaps(GameObject owner)
    {
        if (owner != null)
        {
            GoblinAI brain = owner.GetComponent<GoblinAI>();
            if (brain != null && brain.ObstacleTilemaps != null) return brain.ObstacleTilemaps;
        }

        GameObject walls = GameObject.Find("Tilemap");
        GameObject objects = GameObject.Find("Objects");
        GameObject holes = GameObject.Find("Tilemap - Holes");

        if (walls == null && objects == null && holes == null) return null;

        return new[]
        {
            walls != null ? walls.GetComponent<Tilemap>() : null,
            objects != null ? objects.GetComponent<Tilemap>() : null,
            holes != null ? holes.GetComponent<Tilemap>() : null,
        };
    }

    /// <summary>True si el sprite es una copia recortada de esta tela y no la
    /// textura compartida. Destruir la compartida dejaría sin dibujo a todas
    /// las telarañas que salgan después.</summary>
    private bool ownsSprite;

    /// <summary>El rojo del arco. El MISMO rojo del hilo de la tela
    /// (`WebSpriteFactory.Strand` es 0.85, 0.16, 0.08), un punto más encendido
    /// porque un arco tiene que verse como luz y no como hilo. Así la chispa
    /// se lee como algo que hace la tela, no como algo que le cayó
    /// encima.</summary>
    private static readonly Color ArcColor = new Color(1f, 0.26f, 0.16f);

    /// <summary>Cada cuánto salta un arco, en segundos. Uno cada tanto y no una
    /// lluvia: el efecto tiene que decir "esto hace algo" sin tapar el piso ni
    /// a lo que esté caminando encima. Se sortea entre los dos para que no
    /// lata a compás, que es lo que delata un temporizador.</summary>
    private static readonly Vector2 ArcIntervalRange = new Vector2(0.18f, 0.42f);

    /// <summary>Cuánto dura cada arco. Corto: un chispazo, no un rayo
    /// colgado.</summary>
    private const float ArcLifetime = 0.11f;
    private const float ArcWidth = 0.05f;

    /// <summary>Probabilidad de que el arco se bifurque. Baja — una telaraña
    /// chisporrotea, no tiene una tormenta adentro.</summary>
    private const float ArcForkChance = 0.22f;

    private float arcTimer;

    /// <summary>La electricidad roja que avisa que esto frena.
    ///
    /// QUE TIENE QUE DECIR. La tela ya se veía, pero no se veía que HACE algo:
    /// un parche rojo en el piso se lee igual que una mancha decorativa, y el
    /// jugador se enteraba de la ralentización pisándola. El chisporroteo
    /// convierte el dibujo en una advertencia.
    ///
    /// Y LLEGA HASTA DONDE FRENA, no hasta donde se vea lindo. Es la misma
    /// regla que ya sigue el arco de las Grietas (ver `RiftArcFx`, cuyo
    /// comentario la explica): el arco más largo toca justo el radio que
    /// registra `WebField`, así que lo que ves es exactamente lo que te agarra.
    /// Un efecto más corto que su efecto le estaría mintiendo al jugador sobre
    /// el único dato que importa.
    ///
    /// SE REUSA `RiftArcFx` TAL CUAL. Es el dibujo de electricidad que el juego
    /// ya tiene, con su propio quebrado y sus bifurcaciones; escribir un
    /// segundo haría que dos cosas eléctricas del mismo juego se vieran de
    /// familias distintas.</summary>
    private void UpdateArcs()
    {
        arcTimer -= Time.deltaTime;
        if (arcTimer > 0f) return;

        arcTimer = Random.Range(ArcIntervalRange.x, ArcIntervalRange.y);

        // SE APAGA CUANDO DEJA DE FRENAR, no cuando deja de verse. La tela se
        // da de baja de `WebField` antes de terminar de desvanecerse (ver el
        // `t < 0.18f` de `Update`): desde ese momento ya no agarra a nadie, y
        // seguir chispeando sería la misma mentira al revés — avisar de un
        // peligro que ya no está. `registered` es exactamente "esto todavía
        // frena", así que es el interruptor correcto.
        if (!registered) return;

        RiftArcFx.Strike(center, radius * 0.18f, radius, ArcColor,
            ArcWidth, ArcLifetime, ArcForkChance);
    }

    private void Update()
    {
        UpdateArcs();

        life -= Time.deltaTime;

        float t = Mathf.Clamp01(life / maxLife);

        if (Burns) UpdateFire(t);

        if (spriteRenderer != null)
        {
            Color c = spriteRenderer.color;

            // Se mantiene entera casi todo su tiempo y se apaga sobre el final:
            // una tela que empieza a desvanecerse apenas cae no se lee como
            // trampa, se lee como un efecto.
            c.a = Mathf.Clamp01(t * 3f);
            spriteRenderer.color = c;
        }

        // Ver el comentario de la clase: suelta antes de borrarse.
        if (registered && t < 0.18f)
        {
            WebField.Unregister(center, radius);
            registered = false;
        }

        if (life <= 0f) Destroy(gameObject);
    }

    /// <summary>Las brasas y el cobro, mientras la tela esté encendida.
    ///
    /// EL FUEGO SE APAGA CON LA TELA. `t` es cuánta vida le queda al parche, y
    /// las dos cosas se multiplican por él: una tela medio consumida arde menos
    /// y cobra menos. Sin eso, el último instante de la trampa pegaría igual
    /// que el primero y después desaparecería de golpe — y el jugador no tendría
    /// forma de ver que se estaba por apagar. Así, lo que se ve ES lo que
    /// cobra.</summary>
    private void UpdateFire(float t)
    {
        emberTimer -= Time.deltaTime;

        if (emberTimer <= 0f)
        {
            // Más chispas cuanto más intensa, pero nunca menos de una: una tela
            // ardiendo que por un momento no tira NADA se lee como apagada.
            int embers = Mathf.Max(1, Mathf.RoundToInt(fireIntensity * (radius > 2f ? 9f : 4f) * t));

            emberTimer = Mathf.Lerp(0.26f, 0.08f, fireIntensity);

            // Repartidas por todo el parche y no en el centro: lo que tiene que
            // quedar claro es DONDE quema, y eso es toda su superficie.
            ArrowFx.Burst(center, embers, EmberColor, 0.12f, 0.42f, radius * 0.85f);
        }

        burnTimer -= Time.deltaTime;
        if (burnTimer > 0f) return;

        burnTimer = BurnTickInterval;

        int damage = Mathf.Max(1, Mathf.RoundToInt(burnTickDamage * Mathf.Clamp01(t * 1.4f)));

        Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius);

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];
            if (hit == null) continue;

            // La misma gente a la que ya frenaba (ver `WebField`): el jugador y
            // los que caminan. No se amplía la lista de víctimas de paso —
            // prender fuego al Centro de Energía desde acá sería una mecánica
            // nueva disfrazada de efecto visual.
            if (!hit.CompareTag("Player") && hit.GetComponent<GoblinAI>() == null) continue;

            // Su dueña no (ver `WebField`), y nada que sea de fuego (ver
            // `FireImmune`).
            if (ownerObject != null && hit.gameObject == ownerObject) continue;
            if (hit.GetComponent<FireImmune>() != null) continue;

            Health victim = hit.GetComponent<Health>();
            if (victim == null || victim.CurrentHealth <= 0) continue;
            if (!StatusEffectTargets.CanReceiveBodyEffects(hit)) continue;

            victim.TakeDamage(damage, center, BurnSourceName);

            // Y SOLO SI NO ESTA YA ARDIENDO. Ver el comentario de
            // `BurnTickInterval`: éste es el cooldown, y es el único que no hay
            // que explicarle a nadie.
            if (victim.CurrentHealth > 0 && victim.GetComponent<BurningEffect>() == null)
            {
                BurningEffect burn = victim.gameObject.AddComponent<BurningEffect>();

                // Sin contagio (radio 0): la tela ya prende a todo el que está
                // adentro por su cuenta, y sumarle propagación haría que un
                // solo parche encendiera media sala.
                burn.Setup(1, Mathf.Max(1, damage / 2), StuckBurnTickInterval, StuckBurnDuration, 0f, 99f);
            }
        }
    }

    private void OnDestroy()
    {
        if (registered) WebField.Unregister(center, radius);

        ReleaseOwnSprite();
    }

    /// <summary>Tira la textura recortada de ESTA tela.
    ///
    /// Unity no recoge solo ni las texturas ni los `Sprite` creados por
    /// código: viven hasta que alguien los destruye. Una tela dura cinco o
    /// siete segundos y la Araña tira muchas en una partida, así que sin esto
    /// cada telaraña contra una pared dejaría 147 KB tirados para siempre.
    ///
    /// Y SOLO SI ES PROPIA. Las tres del `WebSpriteFactory` son compartidas por
    /// todas las telas del juego; destruir una de esas dejaría sin dibujo a
    /// todas las que salgan después.</summary>
    private void ReleaseOwnSprite()
    {
        if (!ownsSprite || spriteRenderer == null) return;

        Sprite sprite = spriteRenderer.sprite;
        if (sprite == null) return;

        Texture2D texture = sprite.texture;

        spriteRenderer.sprite = null;
        ownsSprite = false;

        Destroy(sprite);
        if (texture != null) Destroy(texture);
    }
}
