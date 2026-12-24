using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Arrow : MonoBehaviour
{
    [SerializeField] private float lifetime = 20f;
    [SerializeField] private Transform visual;
    [SerializeField] private float arcHeight = 0.35f;

    [Header("Imán al quedar en el piso")]
    [SerializeField] private float magnetRange = 1.5f;
    [SerializeField] private float magnetSpeed = 6f;
    [SerializeField] private float pickupDistance = 0.15f;

    /// <summary>Piso para `pickupDistance`: media anchura del dibujo del
    /// jugador. Ver el comentario en `UpdateMagnet`.</summary>
    private const float MinPickupDistance = 0.45f;

    [Header("Flecha de veneno (daño en el tiempo)")]
    [SerializeField] private int poisonTickDamage = 4;
    [SerializeField] private float poisonTickInterval = 1f;
    [SerializeField] private float poisonDuration = 4f;
    [SerializeField] private Color poisonParticleColor = new Color(0.3f, 0.9f, 0.3f);

    [Header("Flecha de fuego (daño en el tiempo + se contagia a goblins cerca)")]
    [SerializeField] private int fireTickDamageMin = 1;
    [SerializeField] private int fireTickDamageMax = 3;
    [SerializeField] private float fireTickInterval = 0.9f;
    [SerializeField] private float fireDuration = 3f;
    [SerializeField] private float fireSpreadRadius = 2f;
    [SerializeField] private float fireSpreadCheckInterval = 1f;
    [SerializeField] private Color fireParticleColor = new Color(1f, 0.45f, 0.1f);

    [Header("Flecha explosiva (daño en área, reemplaza el golpe directo)")]
    [SerializeField] private float explosionRadius = 2.6f;
    [SerializeField] private float explosionDamageMultiplier = 1.4f;
    [Tooltip("Fracción del daño que recibe un goblin parado justo en el BORDE del radio (1 = sin caída, todos reciben el 100% sin importar la distancia — así estaba antes de nivelarla). El centro de la explosión siempre pega el 100%.")]
    [SerializeField] [Range(0f, 1f)] private float explosionMinDamageFraction = 0.4f;
    [SerializeField] private Color explosionParticleColor = new Color(1f, 0.85f, 0.3f);
    [SerializeField] private float explosionKnockbackForce = 14f;
    [SerializeField] private float explosionKnockbackDuration = 0.3f;

    /// <summary>Con qué empiezan los nombres de daño de TODAS las flechas
    /// del jugador: "Flecha", "Flecha de Hielo", "Flecha Explosiva"...
    ///
    /// Existe para poder preguntar "¿esto lo disparó el jugador?" sin
    /// enumerar los nueve tipos. Ningún daño que NO sea del arco empieza
    /// así: los del enemigo son "Vampiro", "Fuego de la Grieta", "Arpón de
    /// la Araña"; los de las habilidades, "Boomerang", "Hacha Voladora",
    /// "Daga Arrojadiza". Ver `PlayerMelee.IsManualPlayerAttack`.</summary>
    public const string SourceNamePrefix = "Flecha";

    [Header("Flecha de rayo (se propaga al goblin vivo más cercano, perdiendo daño en cada salto)")]
    [SerializeField] private float lightningChainRadius = 3.5f;
    [SerializeField] private int lightningDamageFalloff = 1;
    [SerializeField] private int lightningMaxChains = 8;
    [SerializeField] private Color lightningParticleColor = new Color(0.6f, 0.85f, 1f);
    [SerializeField] private Color lightningCoreColor = new Color(0.85f, 0.95f, 1f);
    [SerializeField] private Color lightningGlowColor = new Color(0.3f, 0.6f, 1f, 0.6f);
    [SerializeField] private float lightningJitter = 0.18f;
    [SerializeField] private int lightningSegmentsPerHop = 4;
    [SerializeField] private float lightningHopDelay = 0.18f;

    [Header("Flecha Perforante (atraviesa todo — pierde fuerza en cada enemigo que cruza)")]
    [Tooltip("Cuánto daño pierde (multiplicativo) por cada enemigo que YA atravesó antes de este golpe — 0.1 = 10% menos en cada uno (100%, 90%, 81%, 72.9%...). En 0 pega siempre lo mismo, como antes.")]
    [SerializeField] [Range(0f, 1f)] private float piercingDamageFalloffPerHit = 0.1f;

    [Header("Impacto genérico al golpear un enemigo (flecha Normal y Perforante — el resto de las especiales ya tiran su propia explosión de partículas)")]
    [SerializeField] private Color impactParticleColor = new Color(0.85f, 0.85f, 0.8f);
    [SerializeField] private int impactParticleCount = 10;
    [SerializeField] private float impactParticleSize = 0.11f;
    [SerializeField] private float impactParticleLifetime = 0.22f;
    [SerializeField] private float impactParticleSpread = 0.12f;

    [Header("Flecha de hielo (al chocar, el hielo se esparce en área y congela gradualmente a los goblins cercanos)")]
    [SerializeField] private float iceSpreadRadius = 2.2f;
    [SerializeField] private float iceFreezeRampDuration = 1.2f;
    [SerializeField] private float iceFreezeHoldDuration = 8.8f;
    [SerializeField] private Color iceParticleColor = new Color(0.65f, 0.88f, 1f);

    [Header("Flecha de viento (poco daño, pero un empujón grande en área — para despejar el camino, no para matar)")]
    [SerializeField] [Range(0f, 1f)] private float windDamageMultiplier = 0.5f;

    [Header("Flecha de Telaraña")]
    [Tooltip("La telaraña es utilitaria, no un arma: pega menos que una flecha normal a propósito. Lo que compra es la ZONA lenta que deja donde cae (ver `PlantWeb`, que planta la misma tela que la Araña).")]
    [SerializeField] [Range(0f, 1f)] private float webDamageMultiplier = 0.4f;
    [Tooltip("La telaraña es AMPLIA: también envuelve a los enemigos a esta distancia del impacto.")]
    [SerializeField] private float webSplashRadius = 1.1f;
    [SerializeField] private Color webParticleColor = new Color(0.92f, 0.93f, 0.84f);
    [SerializeField] private float windPushRadius = 2.2f;
    [SerializeField] private float windKnockbackForce = 20f;
    [SerializeField] private float windKnockbackDuration = 0.35f;
    [SerializeField] private Color windParticleColor = new Color(0.85f, 0.95f, 0.9f);

    [Header("Flecha de Vórtice (succiona en línea recta y elimina a los objetivos cercanos)")]
    [Tooltip("Cuánto dura el vórtice antes de apagarse. Deja tiempo suficiente para que los objetivos atrapados lleguen al centro y elimina a enemigos, aliados convertidos, al jugador y al centro de energía si entran en el radio.")]
    [SerializeField] private float vortexLifetime = 5.5f;
    [Tooltip("Radio dentro del cual el vórtice succiona enemigos, aliados, al jugador y al centro de energía. Una vez atrapados, van en línea recta al núcleo aunque el trayecto cruce una pared.")]
    [SerializeField] private float vortexPullRadius = 2f;
    [Tooltip("Qué tan cerca del núcleo debe llegar un objetivo para ser eliminado por el vórtice.")]
    [SerializeField] private float vortexKillRadius = 0.35f;
    [Tooltip("Cuánto tarda en llegar al núcleo un objetivo atrapado justo en el borde del radio; los que están más cerca llegan antes. BAJO DE 1.8 A 0.9 a pedido (\"el efecto de tragado quiero que sea más violento en el sentido que jale más rápido al enemigo\"): el tirón pasa de poco más de una unidad por segundo a más de dos. No puede bajar mucho más sin que la espiral deje de verse: por debajo de medio segundo el bicho desaparece antes de dar una vuelta y el tragado se lee como un borrado.")]
    [SerializeField] private float vortexAbsorbDuration = 0.9f;
    [Tooltip("Variación de duración entre objetivos atrapados para que no lleguen todos al núcleo a la vez.")]
    [SerializeField] [Range(0f, 1f)] private float vortexVariation = 0.35f;
    [Tooltip("Tamaño mínimo al llegar al núcleo. Los objetivos se encogen gradualmente mientras se acercan.")]
    [SerializeField] [Range(0.01f, 1f)] private float vortexMinAbsorbScale = 0.05f;
    [SerializeField] private float vortexScale = 2.2f;
    [Tooltip("A qué velocidad gira el dibujo del remolino. SUBIO DE 90 A 220 por el mismo pedido de \"más violento\": noventa grados por segundo es un cuarto de vuelta, que a ojo casi no se lee como giro. OJO: este valor está guardado en el Prefab de la flecha, así que cambiarlo acá solo no alcanza.")]
    [SerializeField] private float vortexSpinDegreesPerSecond = 220f;
    [SerializeField] private Sprite vortexSprite;
    [SerializeField] private Color vortexTintColor = Color.white;
    [SerializeField] private Color vortexParticleColor = new Color(0.4f, 0.1f, 0.55f);

    [Header("Las especiales pegan más fuerte en rondas más altas (no aplica a la normal)")]
    [SerializeField] private RoundManager roundManager;
    [SerializeField] private float specialDamagePerRoundBonus = 0.1f;

    [Header("Habilidad pasiva \"Flechas Tridente\" — con esto desbloqueado, CUALQUIER flecha (normal o especial) sale más grande, pega más fuerte, atraviesa a todo enemigo que cruce (como la Perforante, incluso si ya era Perforante) y tiene más chance de crítico")]
    [SerializeField] private float tridentDamageMultiplier = 1.4f;
    [SerializeField] private float tridentExtraCritChance = 0.25f;
    [SerializeField] private float tridentVisualScale = 0.65f;

    [Header("Rastro mientras vuela (según el tipo de flecha) — ver UpdateTypeTrail antes de subir estos números")]
    [SerializeField] private float trailInterval = 0.05f;
    [SerializeField] private int trailParticleCount = 1;
    [SerializeField] private float trailParticleSize = 0.085f;
    [SerializeField] private float trailParticleLifetime = 0.28f;
    [SerializeField] private float trailParticleSpread = 0.05f;

    private float trailTimer;

    private ArrowType arrowType = ArrowType.Normal;

    /// <summary>De qué tipo es. Lo pregunta la Araña para reconocer una Flecha
    /// de Luz en el aire antes de que le llegue (ver `SpiderAI`).</summary>
    public ArrowType Type
    {
        get { return arrowType; }
    }

    /// <summary>Si quedó pegada en una telaraña. Una flecha atrapada NO estalla
    /// al aterrizar: se queda tirada.</summary>
    private bool webbed;

    /// <summary>La Araña la atrapa en el aire con su telaraña.
    ///
    /// LO QUE SE LE QUITA ES EL ESTALLIDO, NO EL VUELO. La Flecha de Luz no
    /// hace daño: lo que hace es REVENTAR EN LUZ al aterrizar, y ese estallido
    /// es lo que convierte enemigos. Una flecha pegada en la tela llega al piso
    /// igual, pero llega apagada — y eso es exactamente lo que el jugador tiene
    /// que ver: la flecha está ahí, enredada, sin haber llegado a abrirse.
    ///
    /// NO SE LA DESTRUYE, A PROPOSITO. Que desaparezca se leería como que nunca
    /// existió; que quede en el piso enredada cuenta qué pasó y deja la lección
    /// a la vista — a esta Araña hay que acercarse de otra forma.</summary>
    /// <summary>La atrapa en la tela. Devuelve si ESTA llamada fue la que la
    /// atrapo: false si ya estaba atrapada o ya habia pegado.
    ///
    /// EL VALOR DE VUELTA NO ES UN DETALLE, ES LA PIEZA QUE FALTABA. Quien
    /// defiende necesita saber si hizo algo, porque una flecha atrapada NO
    /// DESAPARECE: una de Luz entelada se saltea el estallido a proposito (ver
    /// `Land`) y se queda en el mapa para que el jugador la recoja. O sea que
    /// sigue siendo, para siempre, una flecha de Luz al lado de quien la
    /// atrapo.
    ///
    /// Sin esta respuesta, el que pregunta cuadro a cuadro "hay flechas de Luz
    /// cerca?" contesta que si eternamente, y vuelve a defenderse de la misma
    /// flecha mil veces. Ver `SpiderAI.GuardAgainstLightArrows`.</summary>
    /// <summary>La apaga sin que ejecute nada de lo suyo.
    ///
    /// ====================== PARA QUE EXISTE ======================
    ///
    /// La pide el fuego púrpura del Esqueleto, que se traga las flechas de Luz
    /// y de Vórtice (ver `FirePatch` y `SkeletonPurpleFire`): la flecha tiene
    /// que desaparecer SIN convertir, sin reventar, sin succionar y sin dejar
    /// vórtice.
    ///
    /// No alcanzaba con `TrapInWeb` —la única forma que había de frenar una
    /// flecha en el aire— porque esa deja una telaraña pegada donde la paró:
    /// correcto para la Araña, que se está defendiendo con tela, y absurdo
    /// para una llama.
    ///
    /// Y no alcanza con `Destroy` a secas: `hasHit` es lo que impide que la
    /// flecha haga algo en el mismo cuadro en que la destruyen, y además lo
    /// que marca que ya no es recuperable.
    ///
    /// Devuelve false si ya estaba consumida: el que llama puede usarlo para
    /// no cobrar dos veces la misma flecha.</summary>
    public bool ConsumeWithoutImpact()
    {
        if (hasHit || webbed) return false;

        hasHit = true;
        isCollectible = false;

        if (rb != null) rb.velocity = Vector2.zero;

        Destroy(gameObject);
        return true;
    }

    public bool TrapInWeb(GameObject webOwner)
    {
        if (webbed || hasHit) return false;

        webbed = true;

        rb.velocity = Vector2.zero;
        isLanded = true;

        // La telita donde quedó enganchada, para que se entienda por qué se
        // frenó en el aire.
        // El dueño es quien se defendió: esta tela cae encima de ella, así que
        // sin dueño se estaría frenando a sí misma por haberse defendido.
        WebPatch.Spawn(transform.position, false, webOwner);

        return true;
    }
    private Transform player;

    private Rigidbody2D rb;
    private Collider2D col;
    private SpriteRenderer spriteRenderer;
    private PlayerAttack owner;
    private int damage;
    private float mirageDuration;
    private float mirageRadius;
    private bool hasHit;
    private bool isLanded;
    private bool isCollectible = true;
    private bool landedByRange;
    private bool isShadow;
    private bool canBreakMirrors;
    private int piercingHitCount;

    private Vector2 startPosition;
    private float maxDistance;
    private Collider2D shooterCollider;

    /// <summary>Perforante atraviesa por su cuenta de siempre; con "Flechas
    /// Tridente" desbloqueada, CUALQUIER tipo atraviesa también (ver
    /// OnTriggerEnter2D/ApplyHit) — ambas comparten el mismo mecanismo de
    /// pérdida de fuerza por enemigo ya cruzado (piercingHitCount).</summary>
    /// <summary>La de Luz atraviesa SIN LIMITE: no se queda en el primero que
    /// toca, porque cada enemigo que cruza es un aliado mas. Frenarla en el
    /// primero la volveria una flecha normal con un efecto raro.</summary>
    /// <summary>Si sigue de largo despues de pegar.
    ///
    /// LA DE VORTICE NUNCA, ni con Flechas Tridente. Perforando dejaba UN
    /// VORTICE POR CADA enemigo que atravesaba, y el encargo pide que haya
    /// uno solo a la vez. Se detiene en el primero, que ademas es lo que
    /// hace que apuntar con ella sea una decision.</summary>
    private bool Pierces => arrowType != ArrowType.Vortice && arrowType != ArrowType.Espejismo
        && (arrowType == ArrowType.Perforante || arrowType == ArrowType.Luz
            || PlayerProgress.TridentUnlocked);

    /// <summary>Cuántos enemigos puede convertir UNA flecha de Luz.
    ///
    /// ====================== POR QUE TIENE TOPE ======================
    ///
    /// Pedido: "flechas de luz que solo puedan atravesar hasta 3 enemigos,
    /// hasta la 3era explosión de luz; la flecha para. Es que si se dispara a
    /// muchos enemigos en bola es mucho atravesar todo convirtiendo a todos".
    ///
    /// Y es cierto: contra una bola de ocho, una sola flecha dejaba ocho
    /// aliados. La flecha sigue atravesando —eso es lo suyo— pero ahora
    /// paga: a la tercera conversión se termina.
    ///
    /// ====================== SE CUENTAN CONVERSIONES, NO GOLPES ======================
    ///
    /// El pedido habla de "explosiones de luz", y eso es exactamente lo que
    /// se cuenta. La diferencia importa: una flecha que cruza un aliado, un
    /// slime, una telaraña o una pared NO gasta cupo, porque no convirtió a
    /// nadie. Si se contaran colisiones, atravesar a los propios aliados —que
    /// es justo lo que esta flecha fabrica— le comería el alcance.</summary>
    private const int MaxLightConversions = 3;

    private int lightConversions;

    [Header("Flecha de Luz — no mata, convierte (ver ArrowType.Luz)")]
    [Tooltip("Radio de la explosion de luz que suelta al chocar contra una pared. Todo enemigo adentro tambien cambia de bando.")]
    [SerializeField] private float lightBurstRadius = 2.6f;
    [SerializeField] private Color lightColor = new Color(1f, 0.93f, 0.55f);

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        rb.gravityScale = 0f;
        rb.bodyType = RigidbodyType2D.Kinematic;
        col.isTrigger = true;

        // CONTINUA, PARA QUE NO SE CUELE POR UNA PARED FINA. Una flecha viaja
        // varias unidades por segundo y la fisica avanza a saltos: con la
        // deteccion discreta, entre un paso y el siguiente puede aparecer del
        // otro lado de un muro de una celda sin haber estado nunca adentro, y
        // entonces no hay colision que resolver porque nunca ocurrio. En modo
        // continuo Unity barre el camino entre los dos pasos.
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        if (roundManager == null) roundManager = FindObjectOfType<RoundManager>();

        if (PlayerProgress.TridentUnlocked && spriteRenderer != null)
        {
            spriteRenderer.sprite = TridentSpriteFactory.BuildProjectileSprite();
            transform.localScale = Vector3.one * tridentVisualScale;
        }
    }

    public void Launch(Vector2 direction, float speed, int damageAmount, Collider2D ignoreCollider, float range, PlayerAttack owningPlayer, ArrowType type = ArrowType.Normal, bool allowMirrorBreak = false)
    {
        damage = damageAmount;
        maxDistance = range;
        startPosition = transform.position;
        owner = owningPlayer;
        // El permiso se concede explícitamente desde PlayerAttack al crear
        // tiros del jugador o de su Sombra aliada. Tener una referencia al
        // componente que disparó no convierte por sí sola una flecha enemiga
        // en aliada.
        canBreakMirrors = allowMirrorBreak && owningPlayer != null;
        arrowType = type;

        rb.velocity = direction * speed;

        // El tramo a revisar arranca donde nace la flecha, no en el origen del
        // mundo: sin esto el primer cuadro mediria medio mapa de recorrido.
        wallProbeFrom = transform.position;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        shooterCollider = ignoreCollider;
        if (shooterCollider != null)
        {
            Physics2D.IgnoreCollision(col, shooterCollider);
        }

        StartCoroutine(LifetimeRoutine());
    }

    /// <summary>Conserva la vida total actual del proyectil. Si una flecha
    /// recuperable alcanza su distancia máxima y aterriza sin haber impactado,
    /// le deja tres segundos adicionales en el suelo para poder recogerla.</summary>
    private System.Collections.IEnumerator LifetimeRoutine()
    {
        yield return new WaitForSeconds(lifetime);

        if (landedByRange && isLanded && isCollectible && !webbed)
            yield return new WaitForSeconds(3f);

        if (this != null) Destroy(gameObject);
    }

    /// <summary>Las flechas "extra" de un abanico (Disparo Triple, Hacha
    /// Voladora, etc.) gastan la MISMA munición que un disparo normal — si
    /// las 3+ que salen de una sola pudieran recogerse todas, cada disparo
    /// dejaría más flechas en el piso de las que costó, un "duplicado" de
    /// munición infinita disparando despacito y volviendo a caminar sobre
    /// ellas. Llamado antes de Launch con "false" en todas menos una del
    /// abanico — las no-recolectables simplemente desaparecen al llegar a su
    /// alcance máximo en vez de quedarse esperando a que las levantes.</summary>
    public void SetCollectible(bool collectible)
    {
        isCollectible = collectible;
    }

    /// <summary>Esta flecha la disparó la Sombra (ver `ShadowCloneAbility`),
    /// no el jugador: va oscura y pega una fracción del daño (ver
    /// `ShadowClone`). Llamar ANTES de Launch.
    ///
    /// Los colores se oscurecen de una sola vez acá, pisando los campos de
    /// ESTA instancia, en vez de preguntar "¿soy de la sombra?" en cada uno
    /// de los ~15 lugares donde se usan más abajo — son campos por instancia,
    /// así que esto no afecta en nada a las flechas del jugador. El sprite en
    /// sí lo maneja `ShadowClone.Tint`, que se encarga igual de cómo esté
    /// armado el Prefab por dentro (raíz + hijo "visual") y de cuándo aparezca
    /// cada SpriteRenderer.
    ///
    /// Ojo con la de Vórtice: la copia de la sombra también mata al instante
    /// al que impacta (es la misma flecha, no una versión debilitada — el
    /// multiplicador de daño no aplica porque ese tipo no hace daño, mata), o
    /// sea que un tiro de Vórtice con la Sombra desbloqueada puede dejar dos
    /// remolinos, uno a cada lado.</summary>
    public void MarkAsShadow()
    {
        isShadow = true;
        ShadowClone.Tint(gameObject);

        fireParticleColor = ShadowClone.Darken(fireParticleColor);
        poisonParticleColor = ShadowClone.Darken(poisonParticleColor);
        explosionParticleColor = ShadowClone.Darken(explosionParticleColor);
        lightningParticleColor = ShadowClone.Darken(lightningParticleColor);
        lightningCoreColor = ShadowClone.Darken(lightningCoreColor);
        lightningGlowColor = ShadowClone.Darken(lightningGlowColor);
        iceParticleColor = ShadowClone.Darken(iceParticleColor);
        windParticleColor = ShadowClone.Darken(windParticleColor);
        vortexParticleColor = ShadowClone.Darken(vortexParticleColor);
        vortexTintColor = ShadowClone.Darken(vortexTintColor);
        impactParticleColor = ShadowClone.Darken(impactParticleColor);
    }

    private void Update()
    {
        if (hasHit) return;

        if (isLanded)
        {
            UpdateMagnet();
            return;
        }

        UpdateTypeTrail();

        float traveled = Vector2.Distance(startPosition, transform.position);

        if (visual != null && maxDistance > 0f)
        {
            float t = Mathf.Clamp01(traveled / maxDistance);
            float hump = 4f * t * (1f - t);
            visual.localPosition = new Vector3(0f, arcHeight * hump, 0f);
        }

        // AHORA LAS PAREDES PARAN A TODAS LAS FLECHAS, y antes no.
        //
        // Lo que decia aca era que "las flechas de este juego son triggers y
        // vuelan por encima de los muros: nada las detiene salvo quedarse sin
        // alcance", y que la de Luz era la excepcion porque su mecanica entera
        // depende de topar contra algo. Esa excepcion paso a ser la regla: una
        // flecha que atraviesa la piedra y sigue viva del otro lado se lee como
        // un error, no como una licencia.
        //
        // La de Luz conserva lo suyo —revienta en vez de caerse— y eso se
        // decide adentro (ver `CheckWallAhead`).
        if (CheckWallAhead()) return;

        if (traveled >= maxDistance)
        {
            landedByRange = true;
            Land();
        }
    }

    /// <summary>Mira si la flecha se topo con una pared en lo que lleva
    /// recorrido DESDE EL CUADRO ANTERIOR, y la frena ahi. True si se la
    /// comio una pared.
    ///
    /// SE MIRA EL CAMINO, NO LA POSICION. Preguntar solo por donde esta ahora
    /// deja pasar el caso que importa: a la velocidad a la que vuela una
    /// flecha, entre dos cuadros hay mas de una celda de distancia, asi que
    /// una pared de una celda puede quedar entera ENTRE las dos muestras y la
    /// flecha aparece del otro lado sin haberla tocado nunca. Recorriendo el
    /// tramo de a pedacitos no hay pared que se pueda saltear, y ademas se
    /// sabe en que punto exacto chocar.
    ///
    /// SE REUSA EL MISMO JUEZ QUE YA USABA LA DE LUZ: `LavaTerrain.IsBlocked`,
    /// que pregunta por el tilemap de muros y el de objetos. Se consulta el
    /// tilemap y no un collider por la misma razon que explicaba el comentario
    /// de la flecha de Luz: un collider la haria chocar tambien con los
    /// enemigos que tiene que atravesar.</summary>
    private bool CheckWallAhead()
    {
        Vector2 now = transform.position;
        Vector2 from = wallProbeFrom;

        wallProbeFrom = now;

        Vector2 step = now - from;
        float distance = step.magnitude;

        // El primer cuadro no tiene tramo anterior del que hablar.
        if (distance < 0.0001f) return false;

        Vector2 direction = step / distance;
        int samples = Mathf.Max(1, Mathf.CeilToInt(distance / WallProbeStep));

        Vector2 lastClear = from;

        for (int i = 1; i <= samples; i++)
        {
            Vector2 point = from + direction * Mathf.Min(i * WallProbeStep, distance);

            if (!LavaTerrain.IsBlocked(point))
            {
                lastClear = point;
                continue;
            }

            // El espejo cuelga en una celda de pared, así que este sondeo lo
            // detecta antes de frenar el proyectil. Solo las flechas con
            // permiso —jugador y Sombra aliada— lo rompen; las demás chocan
            // con el muro sin afectar el cristal.
            if (canBreakMirrors)
            {
                BreakableMirror mirror = BreakableMirror.FindWholeAt(point);
                if (mirror != null) mirror.Shatter();
            }

            // LA DE LUZ SIGUE REVENTANDO CONTRA EL MURO. Es su mecanica
            // entera —"atraviesa enemigos hasta topar con pared y explota",
            // ver `Land`/`BurstIntoLight`— y no es el impacto que esta tarea
            // viene a arreglar.
            if (arrowType == ArrowType.Luz)
            {
                Land();
                return true;
            }

            HitWall(lastClear, direction);
            return true;
        }

        return false;
    }

    /// <summary>Cada cuanto se pregunta a lo largo del tramo recorrido. Medio
    /// tile: mas fino no encuentra nada nuevo —no hay paredes mas angostas que
    /// una celda— y mas grueso vuelve a abrir el hueco por el que se colaba.
    /// </summary>
    private const float WallProbeStep = 0.5f;

    /// <summary>Donde estaba la flecha el cuadro pasado. Es el principio del
    /// tramo que `CheckWallAhead` revisa.</summary>
    private Vector2 wallProbeFrom;

    /// <summary>Rastro de partículas mientras la flecha vuela, del color de
    /// su tipo — fuego naranja, hielo celeste, veneno verde, etc. Reusa los
    /// mismos colores que ya tenía cada tipo para su impacto, así el rastro
    /// y el golpe se leen como la misma flecha.
    ///
    /// Va MUY medido a propósito: cada partícula de `ArrowFx` es un
    /// GameObject con su SpriteRenderer y su MonoBehaviour, que se crea y se
    /// destruye. Con una sola partícula cada 0.05s y 0.28s de vida quedan
    /// ~6 vivas por flecha; subir el ritmo o la cantidad se multiplica por
    /// cada flecha en el aire (ojo con Disparo Triple y el Crossbow).
    ///
    /// Las flechas Normal y Perforante no dejan rastro — no tienen ningún
    /// elemento que justifique uno.</summary>
    private void UpdateTypeTrail()
    {
        if (!TryGetTrailColor(out Color color)) return;

        trailTimer -= Time.deltaTime;
        if (trailTimer > 0f) return;
        trailTimer = trailInterval;

        ArrowFx.Burst(transform.position, trailParticleCount, color, trailParticleSize, trailParticleLifetime, trailParticleSpread);
    }

    private bool TryGetTrailColor(out Color color)
    {
        switch (arrowType)
        {
            case ArrowType.Fuego: color = fireParticleColor; return true;
            case ArrowType.Veneno: color = poisonParticleColor; return true;
            case ArrowType.Explosiva: color = explosionParticleColor; return true;
            case ArrowType.Rayo: color = lightningParticleColor; return true;
            case ArrowType.Hielo: color = iceParticleColor; return true;
            case ArrowType.Viento: color = windParticleColor; return true;
            case ArrowType.Vortice: color = vortexParticleColor; return true;

            // Dorada y brillante en vuelo: es la unica flecha que el jugador
            // tiene que poder reconocer EN EL AIRE, porque lo que hace no se
            // puede deshacer y no quiere gastarla por error.
            case ArrowType.Luz: color = lightColor; return true;
            case ArrowType.Telarana: color = webParticleColor; return true;
            case ArrowType.Espejismo: color = ArrowTypeColors.Of(arrowType); return true;
            default: color = Color.white; return false;
        }
    }

    /// <summary>Convierte a un enemigo en aliado, si es que lo que se toco es
    /// un enemigo convertible.
    ///
    /// Las Grietas y las cajas NO se convierten aunque tengan `Health`: una
    /// Grieta de nuestro lado no tendria a quien atacar ni como leerse, y una
    /// caja no pelea. Solo lo que camina cambia de bando.</summary>
    /// <summary>Si tiene sentido envenenar o quemar a esto.
    ///
    /// UNA CAJA NO SE ENVENENA. El veneno le pegaba a las cajas, a los cofres y
    /// a las estanterías igual que a un goblin, porque todo eso tiene `Health` y
    /// el efecto solo preguntaba por eso. Pero el daño en el tiempo es una cosa
    /// que le pasa a un CUERPO: una caja de madera no tiene sangre que
    /// envenenar, y ver un numerito de veneno saliendo de un cofre rompe la
    /// ilusión mas de lo que aporta.
    ///
    /// El golpe directo de la flecha SÍ le pega — una flecha es una flecha. Lo
    /// que se saltea es el efecto prolongado.
    ///
    /// Se pregunta por lo que SÍ está vivo y no por lo que no (el jugador, los
    /// enemigos, la cobra del día de mañana): con una lista negra, cada objeto
    /// rompible nuevo que alguien invente nacería envenenable hasta que se
    /// acuerden de venir a agregarlo acá.</summary>
    private static bool IsAlive(Health target)
    {
        return StatusEffectTargets.CanReceiveBodyEffects(target);
    }

    /// <summary>La flecha se hunde y se apaga, en vez de quedar flotando.
    ///
    /// SE HUNDE, NO DESAPARECE. Un sprite que se borra de golpe se lee como un
    /// objeto que dejó de existir; uno que baja achicándose cuenta que se fue
    /// por el agujero. Son las mismas dos décimas y la diferencia es entera —
    /// es el mismo criterio con el que caen los cuerpos (ver `HoleFallHazard`).
    ///
    /// Y SE DESARMA PRIMERO: sin collider y sin velocidad. Si no, en esas dos
    /// décimas todavía podría pegarle a algo o ser recogida mientras se cae,
    /// que es justo lo que se está quitando.</summary>
    private System.Collections.IEnumerator FallIntoVoidRoutine()
    {
        hasHit = true;
        isLanded = false;

        if (rb != null) rb.velocity = Vector2.zero;

        foreach (Collider2D col in GetComponents<Collider2D>()) col.enabled = false;

        Transform body = visual != null ? visual : transform;

        Vector3 startScale = body.localScale;
        Vector3 startPosition = transform.position;

        SpriteRenderer renderer = GetComponentInChildren<SpriteRenderer>();
        Color startColor = renderer != null ? renderer.color : Color.white;

        float elapsed = 0f;

        while (elapsed < VoidFallSeconds)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / VoidFallSeconds);

            // Acelera al caer, como cualquier cosa que se va por un pozo.
            float eased = t * t;

            transform.position = startPosition + Vector3.down * (eased * VoidFallDistance);
            body.localScale = Vector3.Lerp(startScale, startScale * 0.2f, eased);

            if (renderer != null)
            {
                Color c = startColor;
                c.a = startColor.a * (1f - eased);
                renderer.color = c;
            }

            yield return null;
        }

        // El polvito de "se la tragó": poco y oscuro, porque lo que pasó es
        // que algo se perdió, no que explotó.
        ArrowFx.Burst(transform.position, 6, new Color(0.45f, 0.42f, 0.55f), 0.1f, 0.25f, 0.18f);

        Destroy(gameObject);
    }

    /// <summary>Cuánto tarda y cuánto baja al caerse al vacío.</summary>
    private const float VoidFallSeconds = 0.28f;
    private const float VoidFallDistance = 0.5f;

    // ======================================================== contra la pared

    /// <summary>Lo que le pasa a una flecha que choca un muro: se queda sin
    /// nada de impulso, se da vuelta y se cae.
    ///
    /// QUE SE ARREGLA. Antes esto era `Destroy(gameObject)` a secas: la flecha
    /// desaparecia en el aire en el cuadro del impacto, sin que se entendiera
    /// que habia chocado. Y las que no tenian collider de por medio ni siquiera
    /// eso — seguian de largo por encima del muro.
    ///
    /// EL IMPULSO SE VA POR TRES LADOS, no por uno, porque la flecha se mueve
    /// de tres maneras distintas y dejar cualquiera prendida la seguiria
    /// arrastrando:
    ///
    /// - `rb.velocity` a cero, que es lo que la empuja.
    /// - Los colliders apagados, para que no siga cobrando impactos mientras
    ///   se cae ni le pegue a algo que pase por abajo.
    /// - `hasHit` en true, que hace que `Update` salga en la primera linea —
    ///   y eso apaga de una el arco de vuelo (`visual.localPosition`), el
    ///   rastro de particulas y el chequeo de alcance, que si no le seguirian
    ///   escribiendo la posicion encima a la caida.
    ///
    /// SE PLANTA EN LA ULTIMA MUESTRA LIBRE y no donde la detectamos: la flecha
    /// tiene que quedar CONTRA el muro, no media celda adentro.</summary>
    private void HitWall(Vector2 restPosition, Vector2 travelDirection)
    {
        if (hasHit) return;

        hasHit = true;
        TryPlaceMirage(restPosition, travelDirection);
        isLanded = false;

        // La tela se planta donde la flecha se detuvo, no donde estaba al
        // empezar el cuadro: `restPosition` es el punto exacto del choque.
        PlantWeb(restPosition);

        transform.position = new Vector3(restPosition.x, restPosition.y, transform.position.z);

        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        foreach (Collider2D each in GetComponents<Collider2D>()) each.enabled = false;

        // SE BAJA LA JOROBA DEL VUELO. Mientras vuela, el hijo `visual` va
        // levantado para dibujar el arco de la trayectoria (ver `Update`), y
        // ese desplazamiento queda congelado en el valor del ultimo cuadro. Sin
        // bajarlo, la flecha se queda clavada flotando por encima del punto en
        // el que choco. `Land` hace exactamente lo mismo y por lo mismo.
        if (visual != null) visual.localPosition = Vector3.zero;

        // DE PUNTA PARA ATRAS. Rebotar de punta contra la piedra y quedar
        // mirando hacia adelante se lee como que la flecha sigue viajando; dada
        // vuelta se lee como que reboto, que es lo que paso. Se gira el eje de
        // vuelo y no 180 grados fijos para que valga en cualquier direccion.
        float angle = Mathf.Atan2(-travelDirection.y, -travelDirection.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        StartCoroutine(DropOffWallRoutine(travelDirection));
    }

    /// <summary>La caida: un respingo corto hacia atras, el desplome al piso y
    /// se apaga.
    ///
    /// EL RESPINGO VA PRIMERO Y DURA NADA. Es lo que vende el golpe: sin el, la
    /// flecha se desliza hacia abajo pegada al muro como si se hubiera cansado.
    /// Con un empujoncito de vuelta en los primeros centesimos, se lee el
    /// rebote.
    ///
    /// Y DESPUES SE DESVANECE EN VEZ DE DESAPARECER DE GOLPE. Una flecha que se
    /// esfuma en el cuadro en que toca el piso vuelve a dejar la duda de si
    /// llego a caer. Medio segundo quieta en el suelo y un apagado corto
    /// alcanzan para cerrar la lectura.
    ///
    /// NO SE RECOGE. Las flechas que se quedan sin alcance si se pueden juntar
    /// (ver `Land`, que lo explica como el consuelo de errar el tiro); esta se
    /// gasta, porque lo que se pidio es que desaparezca.</summary>
    private System.Collections.IEnumerator DropOffWallRoutine(Vector2 travelDirection)
    {
        SpriteRenderer renderer = GetComponentInChildren<SpriteRenderer>();
        Color startColor = renderer != null ? renderer.color : Color.white;

        Vector3 origin = transform.position;
        Vector3 bounce = -(Vector3)travelDirection * WallBounceDistance;

        float elapsed = 0f;

        while (elapsed < WallDropSeconds)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / WallDropSeconds);

            // El respingo se gasta enseguida; la caida acelera, como cualquier
            // cosa que se suelta.
            float kick = 1f - Mathf.Clamp01(t / WallBounceFraction);
            float drop = t * t * WallDropDistance;

            transform.position = origin + bounce * kick + Vector3.down * drop;

            yield return null;
        }

        // Un momento tirada en el piso antes de irse.
        yield return new WaitForSeconds(WallRestSeconds);

        elapsed = 0f;

        while (elapsed < WallFadeSeconds)
        {
            elapsed += Time.deltaTime;

            if (renderer != null)
            {
                Color c = startColor;
                c.a = startColor.a * (1f - Mathf.Clamp01(elapsed / WallFadeSeconds));
                renderer.color = c;
            }

            yield return null;
        }

        // El mismo polvito discreto que la caida al vacio: algo se perdio, no
        // exploto.
        ArrowFx.Burst(transform.position, 4, new Color(0.5f, 0.47f, 0.52f), 0.08f, 0.22f, 0.16f);

        Destroy(gameObject);
    }

    private const float WallDropSeconds = 0.3f;
    private const float WallDropDistance = 0.38f;

    /// <summary>Cuanto rebota hacia atras, y que parte de la caida dura ese
    /// respingo.</summary>
    private const float WallBounceDistance = 0.12f;
    private const float WallBounceFraction = 0.35f;

    private const float WallRestSeconds = 0.45f;
    private const float WallFadeSeconds = 0.25f;

    private void ConvertToAlly(Health target)
    {
        if (target == null) return;

        GoblinAI enemy = target.GetComponent<GoblinAI>();
        if (enemy != null)
        {
            // POR LUZ, y queda anotado: la explosión púrpura del Esqueleto
            // revierte solo a estos (ver `GoblinAI.WasConvertedByLight`).
            enemy.ConvertToAllyByLight();
            return;
        }

        // El escarabajo convertido pasa a ser una Rata aliada de esta ronda
        // (con su sprite de siempre): pelea como rata, no como escarabajo.
        RiftScarab scarab = target.GetComponent<RiftScarab>();
        if (scarab != null && scarab.BecomeRat(true) == null) scarab.ConvertToAlly();
    }

    /// <summary>La explosion de luz del final: al chocar contra una pared (o
    /// agotar su alcance), la flecha revienta y convierte a todo enemigo
    /// alrededor.
    ///
    /// ES EL SEGUNDO ACTO DE LA MISMA JUGADA. La flecha ya fue convirtiendo a
    /// todo lo que atraveso en linea recta; la explosion agarra a los que
    /// estaban al costado de esa linea. Juntas premian el tiro que cruza un
    /// grupo entero y termina contra el fondo, que es exactamente el tiro que
    /// esta flecha quiere ensenar a buscar.</summary>
    private void BurstIntoLight()
    {
        Vector2 center = transform.position;

        ArrowFx.Burst(center, 40, lightColor, 0.22f, 0.65f, lightBurstRadius * 0.8f);
        ArrowFx.Burst(center, 20, new Color(1f, 1f, 0.85f), 0.16f, 0.5f, lightBurstRadius * 0.5f);

        System.Collections.Generic.HashSet<Candelabra> ignitedCandelabras =
            new System.Collections.Generic.HashSet<Candelabra>();
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, lightBurstRadius))
        {
            if (hit == null) continue;

            // La explosión enciende cualquier candelabro que alcance, aunque
            // la flecha haya detonado en el suelo o contra una pared cercana.
            // También cubre las flechas de la Sombra: usan este mismo Arrow y
            // conservan ArrowType.Luz.
            Candelabra candelabra = hit.GetComponentInParent<Candelabra>();
            if (candelabra != null && ignitedCandelabras.Add(candelabra))
                candelabra.LightFromArrow();

            Health hitHealth = hit.GetComponentInParent<Health>();
            ConvertToAlly(hitHealth);
        }
    }

    internal void EnableMirageDecoy(float charge)
    {
        mirageDuration = Mathf.Lerp(2.2f, 3.2f, Mathf.Clamp01(charge));
        int power = Mathf.Clamp(PlayerProgress.DamagePurchases, 0, 20);
        mirageRadius = 3.2f + 0.05f * power;
    }

    private bool TryPlaceMirage(Vector2 position, Vector2 direction)
    {
        if (arrowType != ArrowType.Espejismo || mirageDuration <= 0f || webbed) return false;

        float duration = mirageDuration;
        mirageDuration = 0f;
        MirageArrowDecoy.Spawn(position, direction, mirageRadius, duration);
        return true;
    }

    private void Land()
    {
        PlantWeb(transform.position);

        if (TryPlaceMirage(transform.position, transform.right))
        {
            hasHit = true;
            isCollectible = false;
            Destroy(gameObject);
            return;
        }

        // La de Luz no se queda clavada para recogerla: termina reventando en
        // luz. Va antes del `isCollectible` de abajo justamente por eso — no es
        // una flecha que se recupera, es una que se gasta en el estallido.
        // Atrapada en la tela: llega al piso sin abrirse (ver `TrapInWeb`).
        if (arrowType == ArrowType.Luz && !webbed)
        {
            BurstIntoLight();
            hasHit = true;
            Destroy(gameObject);
            return;
        }

        if (!isCollectible)
        {
            hasHit = true;
            Destroy(gameObject);
            return;
        }

        // NO HAY DONDE APOYARSE: SE CAE.
        //
        // Una flecha que termina su vuelo sobre un hueco —o pasado el borde del
        // mapa— se quedaba quieta en el aire, con su imán y todo, esperando que
        // el jugador fuera a buscarla al vacío. Era la única cosa del juego que
        // no se caía por un agujero, y encima invitaba a caminar hacia uno.
        //
        // Cruzar un hueco EN VUELO sigue estando bien: esto solo mira el
        // momento de posarse. Una flecha que pasa por encima de un pozo y
        // aterriza del otro lado no cambia en nada.
        if (!LavaTerrain.IsLandable(transform.position))
        {
            StartCoroutine(FallIntoVoidRoutine());
            return;
        }

        isLanded = true;
        rb.velocity = Vector2.zero;

        if (visual != null)
        {
            visual.localPosition = Vector3.zero;
        }

        if (shooterCollider != null)
        {
            Physics2D.IgnoreCollision(col, shooterCollider, false);
        }

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }
    }

    /// <summary>Se guarda lo que haya volando de vuelta al jugador.
    ///
    /// ====================== POR QUE AL MORIR HAY QUE VACIARLO ======================
    ///
    /// Reporte: "siguen apareciendo montones de flecha todas en una misma
    /// cuadricula cuando player muere (en la cuadricula donde muere) y player
    /// al revivir las vuelve a recoger pero no deben salir, se miran mal".
    ///
    /// No las suelta nadie: son las que el jugador disparó y YA ESTABAN
    /// volviendo hacia él. El arreglo anterior cortó el imán mientras está
    /// muerto —que era necesario, porque antes seguían al cadáver y después
    /// al punto de reaparición— pero eso las deja CLAVADAS donde estaban: a
    /// un paso del jugador, o sea todas apiladas en la casilla donde murió.
    ///
    /// Así que al morir se cobran: vuelven a la aljaba (que es a donde iban) y
    /// desaparecen del piso. No es un regalo —`AddAmmo` topea en el máximo— y
    /// deja el suelo limpio, sin nada que volver a levantar al revivir.</summary>
    public static void AbsorbAllCollectible()
    {
        Arrow[] all = FindObjectsOfType<Arrow>();

        for (int i = 0; i < all.Length; i++)
        {
            Arrow arrow = all[i];
            if (arrow == null || !arrow.isCollectible || arrow.owner == null) continue;

            arrow.owner.ReturnAmmo(arrow.arrowType);
            arrow.hasHit = true;
            Destroy(arrow.gameObject);
        }
    }

    private void UpdateMagnet()
    {
        if (player == null || owner == null) return;

        // ============ MIENTRAS EL JUGADOR ESTA MUERTO, LA FLECHA NO LO SIGUE ============
        //
        // Reporte: "cuando respawneo a veces aparecen un monton de flechas
        // donde player murio y donde gato lo va respawnear: muchas flechas
        // todas centradas en el piso y giradas en diferentes angulos (...)
        // siempre vuelve a recogerlas".
        //
        // Una flecha aterrizada tiene iman y va hacia el jugador. Al morir,
        // `PlayerDeathHandler` suspende la recogida — pero esa suspension
        // vive en `PickupBase`, y una flecha NO es un `PickupBase`: es el
        // proyectil mismo, que se queda clavado y recogible. Asi que era la
        // unica cosa del juego que seguia persiguiendo al cadaver, y se
        // amontonaba sobre el —y despues sobre el punto de reaparicion—
        // mientras nadie podia levantarla.
        //
        // Se pregunta por el MISMO embudo que usa el resto del botin, no por
        // una bandera propia: dos formas de decir "ahora no se recoge" se
        // desincronizan solas.
        if (PickupBase.CollectionSuspended) return;

        float dist = Vector2.Distance(transform.position, player.position);

        // ====================== SE RECOGE AL TOCARLO, NO AL CENTRARSE ======================
        //
        // Reporte: "como que este bulto de flechas siempre persigue al player,
        // a veces logro verlas abajo de el: creo que son las flechas actuales
        // que tiene".
        //
        // `pickupDistance` vale 0.15, o sea que la flecha tenía que llegar a
        // quince centésimas del ORIGEN del jugador —un punto que está adentro
        // de su cuerpo— para que se la levante. Entre que entra al imán y que
        // llega ahí, el dibujo se le mete por debajo y varias juntas se ven
        // como un bulto pegado a los pies.
        //
        // El piso sale del cuerpo del mago: su dibujo mide 0.86 de ancho (lo
        // mide `sim_centro_pegado.py` del PNG), así que media anchura es 0.43.
        // A esa distancia la flecha ya lo está tocando y no tiene por qué
        // seguir acercándose.
        //
        // ES UN `const` Y NO EL CAMPO porque el campo está serializado en
        // `Arrow.prefab` con el 0.15: bajarle el default no haría nada.
        float reach = Mathf.Max(pickupDistance, MinPickupDistance);

        if (dist <= reach)
        {
            owner.ReturnAmmo(arrowType);
            hasHit = true;
            Destroy(gameObject);
            return;
        }

        if (dist <= magnetRange)
        {
            Vector2 dir = ((Vector2)player.position - (Vector2)transform.position).normalized;
            transform.position += (Vector3)(dir * magnetSpeed * Time.deltaTime);
        }
    }

    /// <summary>A quienes ya les pego ESTA flecha — ver `OnTriggerEnter2D`.
    /// Solo importa para las que siguen de largo despues de pegar (la
    /// Perforante, y cualquiera con Flechas Tridente desbloqueada): las demas
    /// se destruyen en el primer impacto y nunca llegan a un segundo.</summary>
    private readonly System.Collections.Generic.HashSet<Health> alreadyDamaged =
        new System.Collections.Generic.HashSet<Health>();

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHit) return;

        if (other.CompareTag("Hole")) return;

        // El Centro no recibe daño de las flechas del jugador en dificultades
        // sin fuego amigo. La Sombra sí puede golpearlo: su flecha lo empuja
        // con fuerza reducida como su daga; en Difícil se conserva además el
        // daño de fuego amigo que ya se permite para las flechas del jugador.
        // Resolver por componente también cubre colliders hijos sin tag.
        EnergyCenterEffects struckCenter = other.GetComponentInParent<EnergyCenterEffects>();
        if (struckCenter != null)
        {
            // ============ DE CERCA, LA FLECHA LE PASA POR ENCIMA ============
            //
            // El Centro es chiquito y el Lazo lo estaciona pegado al
            // jugador, asi que se cruza en casi todos los tiros. Disparado desde encima suyo, la flecha lo ignora
            // entero: no lo daña, no lo empuja y no se gasta.
            //
            // Se mide contra `startPosition` —de donde SALIO la flecha— y no
            // contra donde esta ahora: lo que decide es si el Centro estaba
            // encima de quien disparo, no si la flecha lo alcanzo despues de
            // volar media sala. Por eso sigue valiendo apuntarle de lejos.
            //
            // Vale para el jugador y para la Sombra sin preguntarlo: cada
            // flecha trae su propio punto de salida.
            if (Vector2.Distance(startPosition, struckCenter.transform.position)
                <= struckCenter.CloseQuartersRadius)
                return;

            if (struckCenter.IsBookReadingLocked || struckCenter.IsBookReadingAbsorbed)
                return;

            if (isShadow) ApplyShadowCenterArrowPush(struckCenter);

            if (!GameDifficulty.FriendlyFireOnEnergyCenter)
            {
                if (!isShadow) return;

                isCollectible = false;
                hasHit = true;
                ArrowFx.Burst(transform.position, 10, ArrowTypeColors.Of(arrowType),
                    0.12f, 0.25f, 0.22f);
                Destroy(gameObject);
                return;
            }
        }

        if (isLanded)
        {
            if (other.CompareTag("Player") && owner != null)
            {
                owner.ReturnAmmo(arrowType);
                hasHit = true;
                Destroy(gameObject);
            }
            return;
        }

        // El candelabro es un trigger para no estorbar el movimiento. La
        // flecha de Luz sí debe detenerse ahí: estalla en el punto de impacto,
        // convierte enemigos cercanos y lo enciende sin gastar energía.
        if (arrowType == ArrowType.Luz)
        {
            Candelabra candelabra = other.GetComponentInParent<Candelabra>();
            if (candelabra != null)
            {
                transform.position = candelabra.transform.position;
                BurstIntoLight();
                hasHit = true;
                Destroy(gameObject);
                return;
            }
        }

        // Cualquier cosa con Health cuenta como blanco válido (goblins Y
        // cajas rompibles) — antes acá se exigía además un GoblinAI, así
        // que una caja sin esa IA nunca podía recibir el golpe directo.
        // Los efectos de área de las flechas especiales (explosión, hielo,
        // rayo, viento) siguen siendo solo para goblins, eso no cambió.
        // Misma regla que en `EnemyTargeting`: a la serpiente que esta siendo
        // encantada no le pega nada del jugador, ni de frente.
        // EL BLANCO PUEDE ESTAR EN EL PADRE DEL COLLIDER. Un enemigo que se
        // agrando tanto que su cuerpo ya no entraba por un pasillo tiene el
        // bulto visible en un collider aparte, colgado de un hijo sin ningun
        // componente (ver `GoblinAI.FitBodyToGrid`): sin esta busqueda hacia
        // arriba, una flecha que le pega en el pecho a un jefe encuentra un
        // GameObject vacio, no encuentra Health, y le pasa de largo por adentro.
        //
        // El hijo esta vacio A PROPOSITO para que el danio en AREA no lo vea y
        // no cuente al mismo bicho dos veces — asi que el unico que tiene que
        // saber de el es el impacto directo, que es este.
        GoblinAI beingTamed = other.GetComponentInParent<GoblinAI>();
        if (beingTamed != null && beingTamed.IsBeingTamed) return;

        Health health = other.GetComponent<Health>();
        if (health == null) health = other.GetComponentInParent<Health>();

        // Solo las flechas del jugador (incluida su Sombra aliada) pueden
        // romper espejos. Un proyectil de otro origen choca contra el espejo
        // como contra una pared y no le aplica el daño genérico de Health.
        BreakableMirror struckMirror = other.GetComponentInParent<BreakableMirror>();
        if (struckMirror != null)
        {
            if (canBreakMirrors)
            {
                struckMirror.Shatter();
            }
            else
            {
                Vector2 mirrorCollisionHeading = rb != null && rb.velocity.sqrMagnitude > 0.0001f
                    ? rb.velocity.normalized
                    : (Vector2)transform.right;
                HitWall(transform.position, mirrorCollisionHeading);
                return;
            }
        }

        if (health != null)
        {
            // La inmunidad de respawn también protege contra el Kill directo
            // de la flecha de Vórtice y evita que aparezca un remolino encima
            // del jugador, Centro o aliado recién reaparecido.
            if (arrowType == ArrowType.Vortice && RespawnImmunity.IsActiveFor(health)) return;

            // UNA FLECHA NO LE PEGA DOS VECES AL MISMO. Antes esto lo garantizaba
            // Unity sola: un trigger no vuelve a dispararse contra el MISMO
            // collider. Con el cuerpo y la zona de danio separados en dos
            // colliders, una Perforante que atraviesa a un jefe entra por los
            // dos y cobraria doble.
            if (!alreadyDamaged.Add(health)) return;

            // LAS FLECHAS ATRAVIESAN A LOS SLIMES, TODAS, SIN PAGAR NADA.
            //
            // Es el pedido literal del encargo, y es exclusivo de los slimes:
            // la regla de penetracion de los enemigos normales no se toca. Un
            // slime es una masa de gelatina — una flecha le pasa por adentro,
            // que es tambien la unica forma de que partir uno en quince
            // cuerpos no se vuelva un castigo para el que dispara.
            //
            // Se decide por el componente y no por una capa ni un tag para no
            // tener que tocar la escena ni los prefabs, y se busca con
            // `GetComponentInParent` porque un enemigo puede tener el cuerpo y
            // la zona de danio en colliders hijos distintos (ver el comentario
            // de `alreadyDamaged`, justo arriba).
            // LA DE VORTICE TAMPOCO SE LA TRAGA LA GELATINA. Un slime deja
            // pasar las flechas —es una masa blanda, y ademas partirlo en
            // quince cuerpos no puede castigar al que dispara— pero la de
            // Vortice no hace danio: PLANTA algo. Atravesandolo, el remolino
            // nacia detras del slime o en la pared del fondo, que es
            // exactamente donde el jugador no apunto.
            bool passesThrough = arrowType != ArrowType.Vortice
                && other.GetComponentInParent<Slime>() != null;

            ApplyHit(health, other.transform.position, passesThrough);

            // UNA FLECHA QUE ACERTO YA NO SE RECUPERA. Recoger la flecha es el
            // consuelo de ERRAR el tiro: el jugador que tira flojo y no le da a
            // nadie no pierde la municion. Si ademas se recuperara al acertar,
            // tirar flojo pasaria a no tener ningun costo.
            //
            // Hace falta marcarlo aca y no alcanza con destruirla al pegar,
            // porque la Perforante —y CUALQUIER flecha con Flechas Tridente
            // desbloqueada— sigue de largo despues del impacto y recien aterriza
            // al quedarse sin rango. Esa era la que volvia: habia pegado, habia
            // hecho dano, y igual terminaba clavada en el piso esperando que la
            // levanten. `Land` ya sabe que hacer con una flecha no recuperable:
            // la gasta en vez de dejarla.
            isCollectible = false;

            // La Perforante (y, con "Flechas Tridente" desbloqueada,
            // CUALQUIER tipo — ver Pierces) es la única que NO se destruye
            // acá — sigue de largo atravesando lo que golpee (el trigger de
            // Unity ya se encarga de no volver a pegarle dos veces al mismo,
            // solo dispara de nuevo si sale y vuelve a entrar en su
            // collider). Se destruye igual al chocar con una pared (más
            // abajo) o al quedarse sin rango (Land(), como cualquier flecha).
            if (!Pierces && !passesThrough)
            {
                hasHit = true;
                Destroy(gameObject);
            }
            else if (arrowType == ArrowType.Luz
                     && lightConversions >= MaxLightConversions)
            {
                // LA TERCERA CONVERSION LA TERMINA. Se mira después de
                // aplicar el impacto, así que la tercera SI convierte: el
                // tope es de tres aliados, no de dos.
                //
                // Y se destruye seca, SIN pasar por `BurstIntoLight`: ese
                // estallido convierte a todos los enemigos cercanos, o sea
                // que remataría la flecha regalando justo lo que el tope
                // viene a limitar. El fogonazo de la tercera conversión
                // —el `ArrowFx.Burst` de arriba— ya es el cierre visual.
                hasHit = true;
                Destroy(gameObject);
            }

            return;
        }

        if (other.isTrigger) return;

        // SOLIDO QUE NO ES UN BLANCO = PARED, y se trata como tal. Antes esto
        // era un `Destroy` seco; ahora pasa por el mismo rebote que los muros
        // del tilemap para que una flecha que pega en una roca y una que pega
        // en un muro se vean igual — son el mismo golpe.
        Vector2 heading = rb != null && rb.velocity.sqrMagnitude > 0.0001f
            ? rb.velocity.normalized
            : (Vector2)transform.right;

        HitWall(transform.position, heading);
    }

    private void ApplyShadowCenterArrowPush(EnergyCenterEffects energyCenter)
    {
        if (energyCenter == null) return;

        PlayerMelee melee = owner != null ? owner.GetComponent<PlayerMelee>() : null;
        float force = melee != null ? melee.EnergyCenterPushForce : 8f;
        float duration = melee != null ? melee.EnergyCenterPushDuration : 0.4f;
        Vector2 direction = rb != null && rb.velocity.sqrMagnitude > 0.0001f
            ? rb.velocity.normalized
            : (Vector2)transform.right;

        energyCenter.ApplyKnockback(direction * force * ShadowClone.DamageMultiplier,
            duration);
    }

    /// <summary>Cuánto más pegan las especiales según la ronda actual — 1 en la
    /// ronda 1, y sube "Special Damage Per Round Bonus" por cada ronda extra
    /// (0.1 por defecto = +10% por ronda). La flecha normal no usa esto.</summary>
    private float GetRoundDamageMultiplier()
    {
        if (roundManager == null) return 1f;

        int round = Mathf.Max(1, roundManager.CurrentRound);
        return 1f + (round - 1) * specialDamagePerRoundBonus;
    }

    /// <param name="passesThrough">True cuando el blanco no frena la flecha
    /// ni le cobra nada — hoy, solo los slimes. Ver el comentario del lugar
    /// donde se decide, en `OnTriggerEnter2D`.</param>
    private void ApplyHit(Health health, Vector2 hitPosition, bool passesThrough = false)
    {
        float roundMultiplier = GetRoundDamageMultiplier();
        int scaledDamage = Mathf.Max(1, Mathf.RoundToInt(damage * roundMultiplier));

        // El impacto de una flecha usa la grabación que le corresponda a lo
        // que golpeó: carne o madera, lo decide `HitSound`.
        // Los slimes son la excepción: la flecha los atraviesa sin golpearlos.
        float impactStrength = health.MaxHealth > 0
            ? Mathf.Clamp01(0.45f + scaledDamage / (float)health.MaxHealth)
            : 1f;
        if (!passesThrough) HitSound.PlayArrowHit(impactStrength, health.gameObject);

        // "Flechas Tridente" y la pérdida de fuerza por penetración (antes
        // exclusiva de la Perforante, ver Pierces) se combinan en un único
        // multiplicador — así toda rama de abajo (incluida la Normal, que a
        // propósito NO usa scaledDamage/roundMultiplier, ver GetRoundDamage
        // Multiplier) solo tiene que multiplicar su propio daño base por
        // esto una vez, sin repetir la cuenta cada vez.
        bool trident = PlayerProgress.TridentUnlocked;
        float extraMultiplier = trident ? tridentDamageMultiplier : 1f;
        if (Pierces && piercingHitCount > 0)
        {
            extraMultiplier *= Mathf.Pow(1f - piercingDamageFalloffPerHit, piercingHitCount);
        }
        float critBonus = trident ? tridentExtraCritChance : 0f;

        // La copia de la Sombra pega una fracción del daño (ver ShadowClone):
        // se mete en el mismo multiplicador único de arriba, así vale para
        // TODAS las ramas de abajo sin repetir la cuenta en cada una.
        if (isShadow) extraMultiplier *= ShadowClone.DamageMultiplier;

        switch (arrowType)
        {
            case ArrowType.Fuego:
            {
                int fireDamage = Mathf.Max(1, Mathf.RoundToInt(scaledDamage * extraMultiplier));
                int hitDamage = CritSystem.Roll(fireDamage, out bool isCrit, critBonus);
                PlayerFireDamageProtection.TryTakeFireDamage(health, hitDamage, transform.position,
                    BurningEffect.SourceName, isCrit: isCrit, playHitSound: false);
                FreezeOnHitSystem.TryApply(health);
                ApplyBurning(health, roundMultiplier);
                ArrowFx.Burst(hitPosition, 28, fireParticleColor, 0.16f, 0.35f, 0.3f);
                break;
            }

            case ArrowType.Veneno:
            {
                int poisonHitDamage = Mathf.Max(1, Mathf.RoundToInt(scaledDamage * extraMultiplier));
                int hitDamage = CritSystem.Roll(poisonHitDamage, out bool isCrit, critBonus);
                health.TakeDamage(hitDamage, transform.position, PoisonEffect.SourceName, isCrit: isCrit, playHitSound: false);
                FreezeOnHitSystem.TryApply(health);
                ApplyPoison(health, roundMultiplier);
                ArrowFx.Burst(hitPosition, 28, poisonParticleColor, 0.15f, 0.35f, 0.3f);
                break;
            }

            case ArrowType.Explosiva:
                // No pega daño directo aparte — el que la recibió de lleno ya
                // queda adentro del radio de la explosión, así no se duplica.
                // Además, la explosión pega "Explosion Damage Multiplier" veces
                // más fuerte que una flecha normal del mismo cargo.
                int explosionDamage = Mathf.Max(1, Mathf.RoundToInt(scaledDamage * explosionDamageMultiplier * extraMultiplier));
                ArrowFx.Burst(hitPosition, 26, explosionParticleColor, 0.24f, 0.4f, explosionRadius * 0.65f);
                ApplyExplosion(hitPosition, explosionDamage, roundMultiplier, critBonus);
                break;

            case ArrowType.Rayo:
                ApplyLightning(health, hitPosition, Mathf.Max(1, Mathf.RoundToInt(scaledDamage * extraMultiplier)), critBonus);
                break;

            case ArrowType.Hielo:
            {
                int iceHitDamage = Mathf.Max(1, Mathf.RoundToInt(scaledDamage * extraMultiplier));
                int hitDamage = CritSystem.Roll(iceHitDamage, out bool isCrit, critBonus);
                health.TakeDamage(hitDamage, transform.position, "Flecha de Hielo", isCrit: isCrit, playHitSound: false);
                ArrowFx.Burst(hitPosition, 26, iceParticleColor, 0.18f, 0.35f, iceSpreadRadius * 0.6f);
                ApplyIceSpread(hitPosition);
                break;
            }

            case ArrowType.Luz:
            {
                // NO HACE DANO. Ni uno. Es la unica flecha del juego que no
                // resta vida, y es a proposito: lo que hace es cambiar de bando
                // al enemigo, y bajarle la vida de paso trabajaria en contra de
                // lo que la flecha busca — un aliado recien convertido sale
                // curado al 100%, asi que el dano seria borrado medio segundo
                // despues de hacerlo.
                ConvertToAlly(health);
                ArrowFx.Burst(hitPosition, 24, lightColor, 0.17f, 0.4f, 0.5f);

                // El cupo se gasta ACA y en ningún otro lado: donde hubo
                // estallido. Ver `MaxLightConversions`.
                lightConversions++;
                break;
            }

            case ArrowType.Espejismo:
            {
                int mirageDamage = Mathf.Max(1, Mathf.RoundToInt(scaledDamage * 0.35f * extraMultiplier));
                int hitDamage = CritSystem.Roll(mirageDamage, out bool isCrit, critBonus);
                health.TakeDamage(hitDamage, transform.position, "Flecha de Espejismo",
                    isCrit: isCrit, playHitSound: false);
                FreezeOnHitSystem.TryApply(health);
                ArrowFx.Burst(hitPosition, 12, ArrowTypeColors.Of(arrowType), 0.13f, 0.35f, 0.38f);
                if (!passesThrough) TryPlaceMirage(hitPosition, transform.right);
                break;
            }

            case ArrowType.Telarana:
            {
                // Pega poco a propósito (ver webDamageMultiplier): lo que
                // esta flecha compra es la LENTITUD, no la vida.
                int webDamage = Mathf.Max(1, Mathf.RoundToInt(scaledDamage * webDamageMultiplier * extraMultiplier));
                int hitDamage = CritSystem.Roll(webDamage, out bool isCrit, critBonus);
                health.TakeDamage(hitDamage, transform.position, "Flecha de Telaraña", isCrit: isCrit, playHitSound: false);
                FreezeOnHitSystem.TryApply(health);
                ArrowFx.Burst(hitPosition, 24, webParticleColor, 0.14f, 0.4f, webSplashRadius * 0.6f);
                PlantWeb(hitPosition);
                break;
            }

            case ArrowType.Perforante:
            {
                // La pérdida de fuerza por cada enemigo ya atravesado (el
                // primero 100%, el segundo 90%, el tercero 81%...) ya está
                // incluida en extraMultiplier de arriba.
                int piercingHitDamage = Mathf.Max(1, Mathf.RoundToInt(scaledDamage * extraMultiplier));
                int hitDamage = CritSystem.Roll(piercingHitDamage, out bool isCrit, critBonus);
                health.TakeDamage(hitDamage, transform.position, "Flecha Perforante", isCrit: isCrit, playHitSound: false);
                FreezeOnHitSystem.TryApply(health);
                ArrowFx.Burst(hitPosition, impactParticleCount, impactParticleColor, impactParticleSize, impactParticleLifetime, impactParticleSpread);
                break;
            }

            case ArrowType.Viento:
            {
                // A propósito pega menos que una flecha normal (Wind Damage
                // Multiplier < 1) — no está pensada para matar, sino para
                // abrir espacio: el empujón en área es lo importante acá.
                int windDamage = Mathf.Max(1, Mathf.RoundToInt(scaledDamage * windDamageMultiplier * extraMultiplier));
                int hitDamage = CritSystem.Roll(windDamage, out bool isCrit, critBonus);
                health.TakeDamage(hitDamage, transform.position, "Flecha de Viento", isCrit: isCrit, playHitSound: false);
                FreezeOnHitSystem.TryApply(health);
                ArrowFx.Burst(hitPosition, 22, windParticleColor, 0.2f, 0.3f, windPushRadius * 0.6f);
                ApplyWindPush(hitPosition);
                break;
            }

            case ArrowType.Vortice:
            {
                // El que recibió el impacto directo muere al instante, sin
                // importar cuánta vida le quedaba (no es un golpe con daño
                // normal), con su chance de loot normal de siempre — el
                // vórtice que queda flotando ahí se encarga del resto
                // (arrastra y mata a otros goblins cercanos) por su cuenta,
                // esos sí con una probabilidad de loot más baja. Con
                // "Flechas Tridente" desbloqueada, la flecha sigue de largo
                // (ver Pierces) y puede dejar un vórtice por cada goblin que
                // atraviese en vez de uno solo.
                // ====================== JEFES Y GRIETAS NO LOS BORRA ======================
                //
                // Pedido: "los bosses y grietas no deben poder ser eliminados
                // por flecha vórtice (...) el boss se mantendrá en el centro
                // como si estuviera atorado dando vueltas pero no muere y
                // cuando vórtice se va el boss vuelve a la normalidad".
                //
                // `health.Kill` borraba CUALQUIER cosa que la flecha tocara
                // sin mirar qué era, así que un solo tiro se llevaba una
                // Grieta de cinco mil de vida o al jefe que la defiende — el
                // epílogo entero de la pelea, de un flechazo.
                //
                // Siguen recibiendo daño, y el remolino se planta igual (el
                // jefe queda girando en su centro, ver
                // `VortexEffect.AdvanceCaughtGoblins`): lo único que no puede
                // es darles el golpe final, así que el tiro no se desperdicia
                // pero tampoco resuelve la pelea.
                bool protegido = health.GetComponentInParent<LastStandBossIdentity>() != null
                    || health.GetComponentInParent<SpawnPointObjective>() != null;

                if (protegido)
                {
                    int tope = Mathf.Max(0, health.CurrentHealth - 1);
                    int normal = Mathf.Max(1, Mathf.RoundToInt(damage * extraMultiplier));
                    int golpe = Mathf.Min(CritSystem.Roll(normal, out bool critVortice, critBonus), tope);

                    if (golpe > 0)
                        health.TakeDamage(golpe, transform.position, "Vórtice",
                            isCrit: critVortice);
                }
                else
                {
                    GoblinAI goblin = health.GetComponent<GoblinAI>();
                    if (goblin != null) goblin.KillFromVortexArrow();
                    else health.Kill("Vórtice");
                }

                ArrowFx.Burst(hitPosition, 20, vortexParticleColor, 0.2f, 0.4f, vortexPullRadius * 0.4f);
                SpawnVortex(hitPosition);
                break;
            }

            default:
            {
                int normalDamage = Mathf.Max(1, Mathf.RoundToInt(damage * extraMultiplier));
                int hitDamage = CritSystem.Roll(normalDamage, out bool isCrit, critBonus);
                health.TakeDamage(hitDamage, transform.position, "Flecha", isCrit: isCrit, playHitSound: false);
                FreezeOnHitSystem.TryApply(health);
                ArrowFx.Burst(hitPosition, impactParticleCount, impactParticleColor, impactParticleSize, impactParticleLifetime, impactParticleSpread);
                break;
            }
        }

        // LA CUENTA DE PENETRACIONES NO SUBE CON LOS SLIMES, y es la otra
        // mitad de "sin perder fuerza ni danio": `piercingHitCount` es lo que
        // le descuenta danio a cada impacto siguiente (ver `ApplyHit`, mas
        // arriba). Sin esta excepcion, una Perforante que cruza tres slimes
        // llegaria al goblin de atras pegando una fraccion de lo que pega —
        // o sea, los slimes le estarian cobrando igual, nada mas que el precio
        // lo pagaria el blanco siguiente.
        if (Pierces && !passesThrough) piercingHitCount++;
    }

    private void ApplyPoison(Health health, float roundMultiplier)
    {
        if (!IsAlive(health)) return;

        PoisonEffect effect = health.GetComponent<PoisonEffect>();
        if (effect == null) effect = health.gameObject.AddComponent<PoisonEffect>();

        int scaledTickDamage = Mathf.Max(1, Mathf.RoundToInt(poisonTickDamage * roundMultiplier));
        effect.Setup(scaledTickDamage, poisonTickInterval, poisonDuration, poisonParticleColor);
    }

    private void ApplyBurning(Health health, float roundMultiplier)
    {
        // No dejar un estado de quemadura pendiente durante inmunidad de
        // respawn: sus tics podrían empezar a dañar al terminar la protección.
        if (!IsAlive(health) || health.IsInvulnerable || RespawnImmunity.IsActiveFor(health)) return;

        BurningEffect effect = health.GetComponent<BurningEffect>();
        if (effect == null) effect = health.gameObject.AddComponent<BurningEffect>();

        int scaledMin = Mathf.Max(1, Mathf.RoundToInt(fireTickDamageMin * roundMultiplier));
        int scaledMax = Mathf.Max(scaledMin, Mathf.RoundToInt(fireTickDamageMax * roundMultiplier));
        effect.Setup(scaledMin, scaledMax, fireTickInterval, fireDuration, fireSpreadRadius, fireSpreadCheckInterval);
    }

    private void ApplyExplosion(Vector2 center, int explosionDamage, float roundMultiplier, float critBonus = 0f)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, explosionRadius);

        // UN CUERPO, UN GOLPE. Un enemigo con el cuerpo y su zona de daño en
        // dos colliders distintos entra dos veces en la lista y cobraría
        // doble — y ahora que la explosión también alcanza al jugador, cobrar
        // doble es la diferencia entre un susto y una muerte.
        System.Collections.Generic.HashSet<Health> already =
            new System.Collections.Generic.HashSet<Health>();

        foreach (Collider2D hit in hits)
        {
            // ====================== ESTA EXPLOSIÓN NO DISTINGUE ======================
            //
            // Antes preguntaba por `EnemyTargeting.GetDamageableHealth`, que
            // es el embudo de "¿esto es un enemigo válido?" y contesta que NO
            // para el jugador, para los aliados convertidos y para la serpiente
            // que se está amansando. O sea que el jugador podía reventar una
            // flecha explosiva a sus pies sin consecuencia.
            //
            // El encargo pide lo contrario, y tiene razón de diseño: una bomba
            // que elige a quién lastimar no es una bomba, es un ataque dirigido
            // con animación de bomba. Ahora alcanza a TODO lo que tenga vida
            // dentro del radio — enemigos, aliados y el propio mago.
            //
            // Es la segunda excepción deliberada del proyecto, junto con la del
            // Cañón de Meteoritos (`CannonMeteor`), y por el mismo motivo: las
            // dos son explosiones que el jugador decide dónde poner.
            //
            // NO SE TOCÓ NADA MÁS: mismo radio, mismo daño, misma caída con la
            // distancia, mismo fuego y mismo empujón.
            Health health = hit.GetComponentInParent<Health>();
            if (health == null) continue;
            if (health.CurrentHealth <= 0) continue;
            // La explosión también aplica empujón y quemadura aparte del daño;
            // omitir el objetivo protegido evita que cualquiera de esos efectos
            // atraviese la inmunidad de respawn.
            if (health.IsInvulnerable || RespawnImmunity.IsActiveFor(health)) continue;

            if (!already.Add(health)) continue;

            // Empujón Y daño caen con la distancia al centro — antes el daño
            // pegaba el 100% a cualquiera dentro del radio, sin importar
            // qué tan lejos del impacto estuviera parado, lo cual hacía que
            // un solo flechazo licuara a un grupo entero a máximo daño cada
            // uno. Ahora solo el que recibió el golpe directo pega el 100%;
            // el resto recibe menos cuanto más cerca del borde del radio.
            Vector2 away = (Vector2)hit.transform.position - center;
            float dist = away.magnitude;
            Vector2 dir = dist > 0.01f ? away / dist : Random.insideUnitCircle.normalized;
            float falloff = Mathf.Clamp01(1f - dist / explosionRadius);

            int falloffDamage = Mathf.Max(1, Mathf.RoundToInt(explosionDamage * Mathf.Lerp(explosionMinDamageFraction, 1f, falloff)));
            int damage = CritSystem.Roll(falloffDamage, out bool isCrit, critBonus);
            health.TakeDamage(damage, center, "Flecha Explosiva", isCrit: isCrit, playHitSound: false);
            FreezeOnHitSystem.TryApply(health);

            // A TODOS los que agarra la explosión les queda prendido
            // fuego, no solo al que recibió el golpe directo — mismo
            // fuego (y misma escala por ronda) que deja la Flecha de
            // Fuego de siempre.
            if (health.CurrentHealth > 0) ApplyBurning(health, roundMultiplier);

            // Empujón extra de la explosión (más fuerte que el knockback normal
            // de un golpe cualquiera) — más fuerte cuanto más cerca del centro
            // estaba parado, y siempre hacia afuera desde el punto de impacto.
            Vector2 knockback = dir * explosionKnockbackForce * Mathf.Max(0.35f, falloff);

            EnemyTargeting.ApplyKnockbackIfPossible(hit, knockback, explosionKnockbackDuration);
        }
    }

    /// <summary>El empujón de la flecha de viento no es radial como el de la
    /// explosiva (que empuja "hacia afuera" desde el centro) — todos los
    /// goblins en el área salen volando en la MISMA dirección: hacia donde
    /// iba volando la flecha (rb.velocity al momento del impacto). Así se
    /// siente como una ráfaga de viento que atraviesa y despeja un camino
    /// entero, no como una explosión que dispersa en todas direcciones.</summary>
    private void ApplyWindPush(Vector2 center)
    {
        Vector2 pushDir = rb.velocity.sqrMagnitude > 0.0001f ? rb.velocity.normalized : Vector2.up;
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, windPushRadius);

        foreach (Collider2D hit in hits)
        {
            if (EnemyTargeting.GetHealth(hit) == null) continue;

            EnemyTargeting.ApplyKnockbackIfPossible(hit, pushDir * windKnockbackForce, windKnockbackDuration);
        }
    }

    /// <summary>Deja la tela en el piso donde la flecha termino.
    ///
    /// ====================== LA MISMA TELA QUE LA DE LA ARAÑA ======================
    ///
    /// Reportado: "no esta homologado a la telaraña del mob araña, quiero que
    /// sea el mismo tipo de telaraña con el mismo efecto que se planta en una
    /// zona: donde choca con algo o llega a la maxima distancia y para simular
    /// que cae al suelo ahi se queda en zona del piso que se vuelve muy lenta
    /// si la tocan".
    ///
    /// Antes esta flecha hacia otra cosa: le pegaba una tela AL CUERPO de cada
    /// enemigo cercano (`StickyWeb`), que se la llevaba puesta caminando. Dos
    /// telarañas distintas en el mismo juego —una pegada al bicho y otra
    /// pegada al piso— es justo lo que se reporto.
    ///
    /// Ahora planta `WebPatch`, que es la tela de la Araña: la misma clase, el
    /// mismo dibujo, el mismo radio chico y el mismo frenado para cualquiera
    /// que la pise. El efecto pasa a ser del LUGAR y no del enemigo — un
    /// goblin que sale de la zona se despega, igual que con la tela de la
    /// Araña.
    ///
    /// ====================== SOBRE UN HUECO NO QUEDA TELA ======================
    ///
    /// Misma regla y por el mismo motivo que `SpiderWebShot`: una tela es algo
    /// pegado al piso, y flotando sobre un pozo mentiria sobre el terreno —
    /// parece suelo y el jugador la pisa confiado. La flecha se gasta igual.
    ///
    /// ====================== Y NO FRENA A QUIEN LA TIRO ======================
    ///
    /// Se planta a nombre del jugador, asi que `WebField` lo deja pasar (ver
    /// su `Register`: el dueño es el unico al que su propia tela no toca).
    /// Hasta ahora el jugador no ponia telas nunca y el caso no existia.</summary>
    private void PlantWeb(Vector2 at)
    {
        if (arrowType != ArrowType.Telarana || webPlanted) return;

        webPlanted = true;

        if (!LavaTerrain.IsLandable(at))
        {
            ArrowFx.Burst(at, 6, webParticleColor, 0.1f, 0.25f, 0.18f);
            return;
        }

        WebPatch.Spawn(at, false, owner != null ? owner.gameObject : null);
    }

    /// <summary>Si esta flecha ya dejo su tela. Una flecha termina de UNA sola
    /// manera —clavada en un enemigo, contra una pared o por quedarse sin
    /// alcance— pero los tres caminos pueden tocarse en el mismo cuadro, y dos
    /// telas en el mismo punto se dibujarian una encima de la otra.</summary>
    private bool webPlanted;

    /// <summary>Crea el agujero negro en el punto de impacto — el
    /// comportamiento en sí (arrastrar goblins, matar a los que lleguen al
    /// centro) vive en VortexEffect, que se destruye solo pasado Vortex
    /// Lifetime.</summary>
    private void SpawnVortex(Vector2 center)
    {
        GameObject go = new GameObject("Vortice");
        go.transform.position = center;

        VortexEffect vortex = go.AddComponent<VortexEffect>();
        vortex.Setup(vortexLifetime, vortexPullRadius, vortexKillRadius, vortexAbsorbDuration,
            vortexVariation, vortexSprite, vortexScale, vortexSpinDegreesPerSecond,
            vortexTintColor, vortexMinAbsorbScale);
    }

    /// <summary>Al momento del impacto (no algo que se va contagiando con el
    /// tiempo, como el fuego) el hielo se esparce de una en un área alrededor
    /// del punto de impacto — incluye al goblin que recibió el flechazo
    /// directo, más cualquier otro goblin cerca. Reusa el mismo mecanismo de
    /// congelamiento gradual de la Ventisca Helada (GoblinAI.ApplyFreeze),
    /// solo que con una rampa más corta — un flechazo debe sentirse más
    /// inmediato que el hechizo de área.</summary>
    private void ApplyIceSpread(Vector2 center)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, iceSpreadRadius);

        foreach (Collider2D hit in hits)
        {
            IFreezable freezable = hit.GetComponent<IFreezable>();
            if (freezable == null) continue;

            Health health = hit.GetComponent<Health>();
            if (health == null || health.CurrentHealth <= 0) continue;

            freezable.ApplyFreeze(iceFreezeRampDuration, iceFreezeHoldDuration);
        }
    }

    /// <summary>Le pega al primero, salta al goblin vivo más cercano que todavía
    /// no haya sido tocado por este mismo rayo, perdiendo "Lightning Damage
    /// Falloff" de daño en cada salto — se corta solo si el daño llega a 0, si
    /// no encuentra otro goblin en rango, o si se pasa de "Lightning Max Chains"
    /// (tope de seguridad para que nunca quede en un loop infinito).</summary>
    private void ApplyLightning(Health firstHit, Vector2 hitPosition, int startingDamage, float critBonus = 0f)
    {
        // Acá solo se arma la lista de a quién le toca y cuánto — el daño de
        // verdad se aplica después, salto por salto, a medida que el rayo va
        // "llegando" a cada uno (ver LightningChainRunner), para que se pueda
        // seguir con la vista cómo se propaga en vez de ser instantáneo.
        var alreadyHit = new System.Collections.Generic.HashSet<Health>();
        var hops = new System.Collections.Generic.List<LightningHop>();

        Health current = firstHit;
        Vector2 currentPos = hitPosition;
        int currentDamage = startingDamage;
        int chains = 0;

        while (current != null && currentDamage > 0 && chains < lightningMaxChains)
        {
            hops.Add(new LightningHop(current, currentPos, currentDamage));
            alreadyHit.Add(current);

            currentDamage -= lightningDamageFalloff;
            chains++;

            Health next = FindNearestUnhitGoblin(currentPos, alreadyHit);
            if (next == null) break;

            currentPos = next.transform.position;
            current = next;
        }

        LightningBoltFx.PlayChain(hops, lightningCoreColor, lightningGlowColor, lightningJitter,
            lightningSegmentsPerHop, lightningHopDelay, lightningParticleColor,
            critBonus: critBonus, healsEnergyCenters: true, playHitSound: false);
    }

    /// <summary>La vida de un aliado convertido, o null si eso no es un
    /// aliado. Solo la mira la cadena del Rayo (ver
    /// `FindNearestUnhitGoblin`).</summary>
    private static Health AlliedHealth(Collider2D hit)
    {
        if (hit == null) return null;

        GoblinAI creature = hit.GetComponentInParent<GoblinAI>();
        if (creature == null || !creature.IsConvertedAlly) return null;

        return creature.GetComponent<Health>();
    }

    private Health FindNearestUnhitGoblin(Vector2 fromPosition, System.Collections.Generic.HashSet<Health> alreadyHit)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(fromPosition, lightningChainRadius);

        Health nearest = null;
        float nearestDist = float.MaxValue;

        foreach (Collider2D hit in hits)
        {
            // LOS ALIADOS TAMBIEN ENTRAN EN LA CADENA, y se buscan aparte
            // porque `EnemyTargeting` los descarta a proposito: es la
            // punteria de las armas, y ninguna arma apunta a los propios.
            //
            // El rayo si los alcanza, pero para CURARLOS: quien decide eso es
            // `LightningBoltFx`, en el momento del impacto. Sin esta linea el
            // rayo saltaba por encima del aliado como si no existiera, y
            // curarlo solo pasaba si le pegaba la flecha de lleno.
            Health health = EnemyTargeting.GetDamageableHealth(hit)
                ?? AlliedHealth(hit);
            if (health == null || alreadyHit.Contains(health)) continue;

            float dist = Vector2.Distance(fromPosition, hit.transform.position);
            if (dist < nearestDist)
            {
                nearestDist = dist;
                nearest = health;
            }
        }

        return nearest;
    }
}
