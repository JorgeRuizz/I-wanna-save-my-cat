using UnityEngine;

/// <summary>
/// "Grieta" de invocación — versión física y rompible de lo que antes eran
/// los `spawnPoints` invisibles de `WaveManager` (marcadores `Transform`
/// sueltos, sin vida ni sprite). El jugador puede romperla a golpes como
/// cualquier `BreakableCrate` — reusa toda esa base (`BreakableLootObjectBase`:
/// vida, sprite según daño, partículas al romperse, recordar si ya se rompió)
/// — con un comportamiento propio encima, "último intento de defensa": al
/// romperse (`DropLoot`), además de un puñado de monedas (nada de flechas ni
/// habilidades especiales — romper Grietas nunca debe competir con matar
/// goblins de verdad como MEJOR fuente de loot), suelta UN enemigo reforzado
/// (más grande, con más vida y que pega más fuerte, ver `GoblinAI.
/// ApplyLastStandBuff`) parado en su misma posición — hoy probando con un
/// Goblin Espada agrandado. Al morir ESE enemigo, suelta una llave (ver
/// `LockKeyPickup`) del mismo color que esta Grieta (`Lock Color`) — la
/// puerta del nivel (`LevelExitDoor`) muestra un candado por Grieta y no
/// deja pasar hasta que estén todos abiertos.
/// </summary>
public class SpawnPointObjective : BreakableLootObjectBase
{
    [Header("Último intento de defensa — al romperse, suelta un enemigo reforzado en su lugar; al morir ESE enemigo, suelta la llave de esta Grieta")]
    [SerializeField] private GoblinAI lastStandPrefab;
    [Tooltip("Tildado: \"Last Stand Health Multiplier\" es relativo a la vida máxima de ESTA Grieta (ej. 5 = el jefe arranca con 5 veces la vida del portal) en vez de relativo a la vida base del propio Prefab del jefe.")]
    [SerializeField] private bool lastStandHealthRelativeToRift = false;
    [Tooltip("x5 sobre lo que era antes (2) a pedido del usuario — el jefe queda bastante más resistente.")]
    [SerializeField] private float lastStandHealthMultiplier = 10f;
    [Tooltip("TECHO a la vida del jefe, como fracción de la vida de ESTA Grieta. 0 lo desactiva. Va de la mano con \"Last Stand Health Floor Relative To Rift\": los dos juntos son una BANDA (ver el comentario de SpawnLastStandDefender).\n\nCAMPO NUEVO A PROPÓSITO, igual que \"Electric Bolts Per Tick\": los multiplicadores de arriba están serializados en las tres Grietas de SampleScene.unity, así que bajarles el default acá no haría nada. Uno nuevo no está en la escena y entonces este default SÍ manda.\n\nLA CUENTA QUE LO JUSTIFICA. Con \"Relative To Rift\" tildado, el multiplicador se aplica sobre la vida del PORTAL, que está en miles: la Grieta de 3000 con x20 daba un jefe de 60.000 de vida, y la de 5000 con x5 uno de 25.000 — contra un portal que ya costaba 3000 y 5000. O sea que el jefe, que es el epílogo de la pelea, tenía entre 5 y 20 veces la vida de la pelea entera.\n\n0.6 deja al jefe en poco más de la mitad del portal que lo soltó: 1800 y 3000 en esas dos Grietas. Sigue siendo el enemigo más duro del nivel, pero se le ve bajar la barra.")]
    [SerializeField] private float lastStandHealthCapRelativeToRift = 0.6f;
    [Tooltip("PISO a la vida del jefe, como fracción de la vida de ESTA Grieta. 0 lo desactiva. Es el espejo del techo de arriba y existe por el MISMO problema, al revés.\n\nLA TERCERA GRIETA no tiene \"Relative To Rift\" tildado, así que su x12 se aplica sobre la vida base del Prefab del jefe (16, 20 o 24 según cuál le toque) y daba un jefe de 192 a 288 de vida — contra un portal de 10.000. O sea: rompés el portal más duro del nivel y lo que sale a defenderlo se muere en dos segundos. Los tres jefes salían 60.000 / 25.000 / 288.\n\n0.35 lo deja en 3500 ahí, y no toca a los otros dos (que con el techo quedan en 1800 y 3000, los dos por encima de su propio piso). Así los tres jefes quedan ordenados igual que sus portales: 3000 → 1800, 5000 → 3000, 10.000 → 3500.\n\nPor qué un 35% y no un 60% como el techo: a esa altura de la partida el jugador pega muchísimo más que cuando abrió la primera Grieta, así que la misma fracción de un portal más grande se siente más larga, no igual.")]
    [SerializeField] private float lastStandHealthFloorRelativeToRift = 0.35f;
    [Tooltip("x5 sobre lo que era antes (3) a pedido del usuario.")]
    [SerializeField] private float lastStandDamageMultiplier = 15f;
    [Tooltip("Bonus FIJO que se suma al daño del jefe después del multiplicador (ej. 100 = +100 de daño de verdad, no otro porcentaje) — para cuando el pedido es un número concreto, no un \"más fuerte\" genérico.")]
    [SerializeField] private int lastStandDamageFlatBonus = 0;

    [Tooltip("Qué fracción de la vida MÁXIMA del jugador saca un golpe del jefe, como mínimo y como máximo. 0 apaga la banda.\n\nPOR QUE ESTO EXISTE. El golpe del jefe salía de multiplicar el daño del Prefab que le tocó por los multiplicadores de ESTA Grieta, y esas dos tablas nunca se diseñaron juntas. Peor: BossTierAssignment reparte los 3 Prefabs entre las 3 Grietas AL AZAR cada partida, así que la combinación cambia sola. Lo medido, sobre un jugador de ~140 de vida: un jefe pegaba 2-4 (el 2% de la barra, o sea nada) y otro 103-106 (el 75%, o sea muerte en dos golpes). La misma pelea, con dos sentidos opuestos, sorteados.\n\nPOR QUE COMO FRACCION DE LA VIDA DEL JUGADOR Y NO UN NUMERO. Porque la vida del jugador CRECE durante la partida y el daño del jefe no: cualquier número fijo que esté bien al principio está mal al final. Atado a la barra, un golpe siempre cuesta lo mismo en la única unidad que el jugador entiende, que es cuánto le queda.\n\nLOS NUMEROS. 0.08 y 0.15 dan entre 12 y 7 golpes para matar desde la vida llena. Con el jefe más rápido (cooldown x0.6) el peor caso son unos 4.5 segundos pegado a él: una amenaza de verdad, y ninguna muerte que llegue sin aviso.\n\nCAMPO NUEVO A PROPOSITO, igual que \"Last Stand Health Cap Relative To Rift\": los multiplicadores de arriba están serializados en las tres Grietas de SampleScene.unity, así que ajustarlos acá no haría nada. Uno nuevo no está en la escena y entonces este default SI manda.")]
    [SerializeField] private float lastStandMinDamageFractionOfPlayer = 0.08f;
    [SerializeField] private float lastStandMaxDamageFractionOfPlayer = 0.15f;
    [SerializeField] private float lastStandSizeMultiplier = 2f;
    [SerializeField] private float lastStandSpeedMultiplier = 1f;
    [Tooltip("Menor a 1 = ataca más seguido (es un multiplicador del COOLDOWN entre ataques, no de la velocidad del golpe en sí).")]
    [SerializeField] private float lastStandAttackCooldownMultiplier = 1f;
    [Tooltip("Desde que distancia se ve la vida del jefe. Generoso: un jefe se pelea de lejos tambien (tiene ataques a distancia y embestidas), asi que el numero tiene que estar a la vista desde donde de verdad se lo pelea, no solo pegado a el.")]
    [SerializeField] private float bossHealthNumberRadius = 9f;

    [Tooltip("Tamanio del numero de vida del JEFE, aparte del de la Grieta. La Grieta es mucho mas grande que un jefe, asi que el numero que a ella le queda bien a el le queda enorme. En unidades de mundo: se compensa solo la escala del Prefab del jefe (ver SpawnDefender).")]
    [SerializeField] private float bossHealthNumberScale = 0.055f;

    [Tooltip("Cuerpo de letra del numero de vida del jefe. Ver Boss Health Number Scale: va aparte del de la Grieta por el mismo motivo.")]
    [SerializeField] private int bossHealthNumberFontSize = 22;
    [Tooltip("A que altura flota el numero sobre el jefe. Mas alto que el de la Grieta porque el jefe es grande (hasta el doble de escala) y el numero se le encimaria al cuerpo.")]
    [SerializeField] private Vector3 bossHealthNumberOffset = new Vector3(0f, 1.1f, 0f);
    [SerializeField] private LockKeyPickup lockKeyPrefab;

    [Header("Candado — color propio de esta Grieta, se ve en el HUD de LevelExitDoor y tiñe tanto la llave como el ícono de candado correspondiente. Poné uno distinto por Grieta.")]
    [SerializeField] private Color lockColor = Color.white;

    [Header("Aspecto — grieta tipo portal negro con partículas ambiente todo el tiempo (no solo al romperse)")]
    [SerializeField] private Color voidParticleColor = new Color(0.55f, 0.15f, 0.85f);
    [Tooltip("Partículas promedio por segundo (no una probabilidad 0-1 — es una tasa, así que puede ser mayor a 1 sin problema).")]
    [SerializeField] private float ambientParticleChancePerSecond = 2f;
    [SerializeField] private float ambientParticleSize = 0.05f;
    [SerializeField] private float ambientParticleLifetime = 0.35f;
    [SerializeField] private float ambientParticleSpread = 0.3f;

    [Header("Electricidad — \"como el Centro de Energía\" (mismo mecanismo que EnergyCenterEffects: chispas que salen disparadas hacia afuera + rayos quebrados de LineRenderer), acá con un radio fijo en vez de uno derivado de un sprite \"corazón\"")]
    [Tooltip("SUBIDOS A PROPOSITO, y bastante. Acercarse a una Grieta mata con el total de la vida actual (ver hasShockField): es la unica cosa del juego que no perdona un error de distancia, asi que el aviso visual tiene que llegar ANTES de que el jugador averigue a que distancia empieza a morir.\n\nEl radio pasa de 0.5 a 0.95 por ese motivo: los arcos ahora llegan visiblemente hacia afuera, hacia el radio de 1.5 celdas donde el campo mata, en vez de quedarse pegados al portal. La idea es que el peligro se vea donde esta, no donde esta su centro.")]
    [SerializeField] private Color electricColor = new Color(0.6f, 0.9f, 1f);
    [SerializeField] private float electricRadius = 0.95f;
    [SerializeField] private float electricSparkInterval = 0.05f;
    [SerializeField] private int electricSparksPerTick = 5;
    [SerializeField] private float electricSparkSize = 0.08f;
    [SerializeField] private float electricSparkLifetime = 0.3f;
    [SerializeField] private float electricBoltInterval = 0.11f;
    [SerializeField] private float electricBoltWidth = 0.055f;
    [SerializeField] private float electricBoltLifetime = 0.18f;

    [Tooltip("Cuantos arcos salen por tanda. CAMPO NUEVO A PROPOSITO: los demas valores de electricidad estan serializados en las tres Grietas de SampleScene.unity, asi que cambiarles el default en el codigo no haria nada. Uno nuevo no esta en la escena, y entonces el default de aca SI manda.\n\nTres por tanda, con la tanda cada 0.11s y cada arco durando 0.18s, deja alrededor de media docena de arcos vivos a la vez: suficiente para que el portal se lea como algo que crepita entero y no como una chispita cada tanto.")]
    [SerializeField] private int electricBoltsPerTick = 3;

    [Tooltip("Con que frecuencia un arco se bifurca. Un rayo recto se lee como un palo; lo que hace que la electricidad parezca electricidad es que se abra buscando camino.")]
    [SerializeField, Range(0f, 1f)] private float electricBoltForkChance = 0.7f;

    [Header("Sombra en el piso — la Grieta es un portal FLOTANDO, así que lleva sombra igual que el Centro de Energía y los goblins (mismo óvalo sólido pixeleado, ver GetGroundShadowSprite). Se apaga sola al romperse, junto con la barra de vida y la electricidad.")]
    [SerializeField] private bool hasGroundShadow = true;
    [Tooltip("La Grieta está a escala 1 en la escena, así que estos valores SON los de mundo (a diferencia del Centro de Energía o los goblins, donde hay que multiplicarlos por la escala de su transform). El dibujo de la Grieta mide ~0.44 de ancho (half-width 7px de un sprite de 32 a 32 PPU), así que 0.26 deja la sombra en ~59% de su ancho.")]
    [SerializeField] private float groundShadowWidth = 0.26f;
    [Tooltip("Subido de 0.11 a 0.13 para que el óvalo tenga el mismo aspecto (0.5) que el del Centro de Energía. A 0.11 el aspecto era 0.42 y a este tamaño una elipse tan chata casi no tiene alto que mostrar: se leía como una rayita pegada al sprite en vez de como una sombra acostada.")]
    [SerializeField] private float groundShadowHeight = 0.13f;
    [Tooltip("CUÁNTO SE VE QUE FLOTA sale casi todo de acá. Subido de 0.45 a 1 a pedido, tomando como referencia al Centro de Energía.\n\nLa cuenta: el óvalo del portal mide 0.39 de medio alto (21px de alto sobre un sprite de 32 a 32 PPU, más dos pasadas de contorno de 1px cada una). Con 0.45, el borde de arriba de la sombra quedaba a 0.004 del borde de abajo del portal — cuatro milésimas, o sea TOCÁNDOLO — o sea PEGADOS, dentro del mismo recuadro, que es exactamente lo que se veía mal. Con 1 el hueco real pasa a 0.55, muy parecido al 0.65 del Centro de Energía.")]
    [SerializeField] private float groundShadowYOffset = 1f;
    [SerializeField] private Color groundShadowColor = new Color(0f, 0f, 0f, 0.5f);

    [Header("Flotación — el hueco contra la sombra dice que está ALTO, pero sin movimiento el conjunto igual se lee como un dibujo pegado al fondo")]
    [SerializeField] private float floatAmplitude = 0.07f;
    [SerializeField] private float floatSpeed = 1.1f;
    [Tooltip("Qué fracción del sube y baja copia la sombra. En 0 la sombra se queda CLAVADA en el piso mientras el portal flota, que es lo correcto — una sombra que acompaña el movimiento vertical delata que las dos cosas son el mismo objeto. Un poquito de respuesta (achicarse y aclararse cuando sube) sí se aplica siempre, ver UpdateFloat.")]
    [SerializeField] [Range(0f, 1f)] private float shadowFloatResponse = 0f;

    /// <summary>Cuánto se corre la Grieta de golpe cuando le pegan, en
    /// unidades, medido en el pico.
    ///
    /// El cuerpo del portal mide 32 píxeles a 32 PPU, o sea UNA unidad: 0.08
    /// son dos píxeles y medio del dibujo. Es poco a propósito —el pedido fue
    /// "que se muevan un poco (...) para que no se note tan estática", no que
    /// se corra de lugar— pero alcanza para verse, que es más de lo que había.
    ///
    /// Ver `Tools/sim_grieta_feeling.py` para la banda: por debajo de 1.5
    /// píxeles el sacudón no se distingue del sube y baja, y por encima de 4 ya
    /// se lee como que la Grieta se movió de su lugar.</summary>
    [Header("Sacudón al recibir daño — el tinte rojo NO está acá, lo hace HitFeedback (ver UpdateHitShake)")]
    [SerializeField] private float hitShakeDistance = 0.08f;

    /// <summary>Lo que dura el sacudón entero.
    ///
    /// El techo lo pone la daga automática: con "Carga Daga" al máximo pega
    /// cada 0.35 segundos (`baseCooldown` por `minCooldownFraction`), así que
    /// un sacudón más largo que eso se empalmaría con el siguiente y la Grieta
    /// quedaría temblando de corrido en vez de dar un respingo por golpe.</summary>
    [SerializeField] private float hitShakeDuration = 0.22f;

    /// <summary>Cuántas idas y vueltas da en ese rato.
    ///
    /// Lo limita la tasa de cuadros, no el gusto: a 30 fps, 0.22 segundos son
    /// 6 cuadros y medio, y cada medio vaivén necesita por lo menos dos para
    /// que se vea como un vaivén y no como un parpadeo. De ahí 1.5 — con 2.5
    /// el sacudón se alias­ea y en una máquina lenta se ve como un corrimiento
    /// fijo. Ver `Tools/sim_grieta_feeling.py`.</summary>
    [SerializeField] private float hitShakeOscillations = 1.5f;

    [Header("Cerca eléctrica — acercarse MATA (ver RiftShock)")]
    [Tooltip("Tildado: la Grieta fulmina al jugador que se le acerque. Destildalo para volver al comportamiento viejo de portal inofensivo al tacto.")]
    [SerializeField] private bool hasShockField = true;
    [Tooltip("Radio de muerte, en recuadros, medido desde el CENTRO de la Grieta. Con 1.5, y descontando el medio ancho del propio portal (~0.28), quedan ~1.2 recuadros de piso de seguridad alrededor.\n\nOJO CON EL ALCANCE DE LA DAGA: hoy es 1.1 en la escena, o sea MENOS que esto, así que con la cerca puesta la Grieta ya no se puede golpear cuerpo a cuerpo salvo que se compren mejoras de alcance. Es a propósito —\"no podés tocarla\"— pero es un cambio de balance real: pasa a ser un objetivo de ataques a distancia.")]
    [SerializeField] private float shockRadius = 1.5f;

    [Header("Barra de vida — a propósito más grande que la de un enemigo (Health Bar Size), para que se note bien cuánto falta para romperla")]
    [SerializeField] private bool autoCreateHealthBar = true;
    [SerializeField] private Vector2 healthBarOffset = new Vector2(0f, 0.75f);
    [SerializeField] private Vector2 healthBarSize = new Vector2(1f, 0.16f);
    [SerializeField] private Color healthBarColor = new Color(1f, 0.14515862f, 0f, 0.87f);

    /// <summary>Orden de dibujado de la barra de vida de la Grieta. Por encima
    /// de los enemigos (4) y por debajo de los proyectiles en vuelo (15).</summary>
    /// <summary>La barra, dos escalones sobre el cuerpo: entre los dos entra
    /// la electricidad, que sale del portal y tiene que verse delante de él y
    /// detrás del dato.</summary>
    private const int HealthBarSortingOrder = GroundDepth.FloatingRiftOrder + 3;

    private GameObject healthBarObj;
    private GameObject groundShadowObj;
    private SpriteRenderer groundShadowRenderer;
    private Transform player;
    private Health playerHealth;
    private float floatPhase;
    private float baseY;
    private float baseX;
    private bool floatBaseCaptured;

    private Vector2 hitShakeDirection;
    private float hitShakeTimer;
    private bool hitShakeRestPending;
    private float electricSparkTimer;
    private float electricBoltTimer;
    private GoblinAI currentDefender;

    public Color LockColor => lockColor;
    public string LockProgressId => objectId;
    public bool HasInsertedKey => LockProgress.IsKeyInserted(objectId);

    /// <summary>Le fija el color del candado a esta Grieta, y con el el de su
    /// llave (ver `LockKeyPickup.Setup`, que lo copia).
    ///
    /// LO REPARTE EL GENERADOR POR INDICE. El campo serializado de arriba lo
    /// traia cada Grieta puesto a mano desde la escena, y con un solo prefab
    /// eso significaba colores repetidos: habia dos para tres candados, asi
    /// que dos llaves eran indistinguibles. Ver `LockColors`.</summary>
    public void SetLockColor(Color color)
    {
        lockColor = color;
    }

    /// <summary>Que numero de candado es, de 0 en adelante. Se lo pone el
    /// generador junto con el color, y es lo que deja preguntar "cual de los
    /// tres es este" sin volver a buscar la Grieta en ninguna lista.</summary>
    public int LockIndex { get; private set; }

    public void SetLockIndex(int index)
    {
        LockIndex = index;
    }

    /// <summary>Si WaveManager todavía puede elegir esta Grieta como origen
    /// de un enemigo — false apenas se rompe (currentHealth llega a 0). OJO:
    /// no alcanza con mirar currentHealth solo — Health.Awake() siempre
    /// arranca en currentHealth = maxHealth (llena), así que una Grieta que
    /// YA estaba rota de una partida anterior (CrateProgress, ver
    /// HandleAlreadyBroken) tendría vida llena de nuevo al recargar la
    /// escena si no se chequeara también startedBroken acá.</summary>
    public bool IsAlive => !startedBroken && health != null && health.CurrentHealth > 0;
    /// <summary>True while the last-hit collapse is still playing. Keeps
    /// floor progress UI available until the rift has actually finished
    /// resolving instead of reacting to health reaching zero mid-animation.</summary>
    public bool IsResolutionPending { get; private set; }

    /// <summary>Si el candado de esta Grieta ya está abierto — lo pone en
    /// true LockKeyPickup.Collect() cuando el jugador recoge la llave que
    /// soltó el "último intento de defensa" de ESTA Grieta en particular.
    /// LevelExitDoor no deja pasar hasta que todas den true.</summary>
    /// <summary>Si el candado de esta Grieta ya está abierto.
    ///
    /// Se consulta a `LockProgress` y NO a un campo propio: un campo de
    /// instancia muere con la escena, y morir recarga la escena. Así que todos
    /// los candados ya abiertos volvían a cerrarse al morir — y eso no es un
    /// retroceso cualquiera, es una partida imposible de terminar: la llave de
    /// una Grieta la suelta su jefe UNA vez, y esa Grieta ya está rota.</summary>
    public bool IsUnlocked => LockProgress.IsUnlocked(objectId);

    public void MarkUnlocked()
    {
        LockProgress.SetUnlocked(objectId);
    }

    /// <summary>Vuelve a fijar la vida según la dificultad ELEGIDA.
    ///
    /// Hace falta porque el `Awake` de acá corre muchísimo antes de que el
    /// jugador elija: la pregunta de dificultad recién sale al terminar la
    /// presentación de cámara. Hasta ese momento `GameDifficulty` devuelve su
    /// valor por defecto (Normal), así que TODAS las Grietas nacían con 5000 y
    /// se quedaban así — elegir Fácil no bajaba nada. Era exactamente el bug
    /// reportado: "puse fácil y las grietas tienen 5000".</summary>
    /// <summary>Cualquier golpe adelanta la ronda si estaba preparandose.
    ///
    /// NO SE FILTRA POR QUIEN PEGO, y es a proposito: el unico golpe que puede
    /// llegar aca sin ser del jugador es el de un aliado convertido, y ese ya
    /// avisa por su cuenta (`RoundManager.NotifyAllyAttackedRift`) sin
    /// arrancar la ronda. Que su golpe tambien la arranque es coherente: el
    /// aliado pelea del lado del jugador.</summary>
    private void HandleDamagedForRound(int amount, Vector2 from)
    {
        if (amount <= 0) return;

        RoundManager.NotifyPlayerAttackedRift();
    }

    public void ReapplyDifficultyHealth()
    {
        if (startedBroken || health == null) return;

        health.SetMaxHealth(GameDifficulty.GetRiftHealth());
    }

    protected override void Awake()
    {
        // El tamanio de origen, antes de que nada lo toque: es lo que hay que
        // devolverle si alguna vez revive despues de haber reventado (ver
        // `originalScale`).
        originalScale = transform.localScale;

        // Generado por código si no le asignaron arte propio en el
        // Inspector — mismo criterio que Serpiente/Rata/Vampiro/Tortuga,
        // cero dependencia de arte nuevo para poder probar esto de una.
        if (damageStateSprites == null || damageStateSprites.Length == 0) damageStateSprites = RiftSpriteFactory.DamageStates;

        base.Awake();

        ApplyFloatingSortingOrder();

        // Apuntable, para que los enemigos convertidos en aliados por una
        // Flecha de Luz puedan atacar el portal del que salieron (ver
        // `Targetable.FindNearestHostile`). No cambia nada del comportamiento
        // viejo: `FindNearest`, la que usan los enemigos, descarta
        // explicitamente a las Grietas — si no, un goblin encontraria su propio
        // portal como "objetivo mas cercano" y se pondria a romperlo.
        Targetable.Ensure(gameObject);

        // Pegarle a una Grieta con la ronda preparandose adelanta la ronda,
        // igual que tocar la campana. Ver `RoundManager.NotifyPlayerAttackedRift`.
        if (health != null) health.OnDamaged.AddListener(HandleDamagedForRound);

        // El respingo va en su propio oyente y no colgado del de la ronda:
        // son dos cosas distintas que casualmente escuchan lo mismo.
        if (health != null) health.OnDamaged.AddListener(HandleDamagedForShake);

        // Vida según la dificultad elegida (2500 / 5000 / 10000 — ver
        // `GameDifficulty.GetRiftHealth`). Va DESPUÉS de base.Awake porque
        // ahí es donde `Health` queda resuelto, y antes de cualquier cosa que
        // lea la vida: `SetMaxHealth` deja la Grieta llena, así que llamarlo
        // más tarde la curaría de golpe si ya hubiera recibido algún daño.
        if (!startedBroken && health != null) health.SetMaxHealth(GameDifficulty.GetRiftHealth());

        // Se anota para el reparto aleatorio-pero-fijo-por-partida de jefes
        // (ver BossTierAssignment) con SU PROPIO prefab de siempre — nunca
        // hace falta cablear nada nuevo a mano, el "pool" de los 3 jefes
        // posibles sale solo de lo que cada una de las 3 Grietas ya traía.
        BossTierAssignment.RegisterRift(objectId, lastStandPrefab);

        // Si ya estaba rota de antes (base.Awake ya corrió
        // HandleAlreadyBroken de acá abajo, sincrónico, antes de esta
        // línea), no tiene sentido armar una barra que arrancaría vacía —
        // ni una sombra, que es señal de "portal flotando activo".
        if (!startedBroken)
        {
            EnsureHealthBar();
            EnsureGroundShadow();

            // Las defensas del portal (ver `RiftAttackController`): una
            // Grieta rota ya no contraataca, por eso va adentro de este if.
            if (GetComponent<RiftAttackController>() == null) gameObject.AddComponent<RiftAttackController>();

            // Y lo que se ve moverse adentro del portal: motas girando y los
            // ojos que se asoman (ver `RiftInterior`). Va adentro de este if
            // por lo mismo que lo de arriba — un portal roto no tiene interior
            // que mostrar.
            RiftInterior.Ensure(gameObject);

            // Y la parvada de vampiros, que tiene SU PROPIO reloj (ver
            // `RiftVampireFlockSpawner`). Va aparte del controlador de arriba
            // a proposito: aquel ataca como respuesta a que le peguen a la
            // Grieta, y este sale solo, le esten pegando o no. Cada Grieta
            // lleva el suyo, asi que las tres sortean por separado y ninguna
            // pregunta que estan haciendo las otras.
            if (GetComponent<RiftVampireFlockSpawner>() == null)
            {
                gameObject.AddComponent<RiftVampireFlockSpawner>();
            }
        }
    }

    private bool startedBroken;

    /// <summary>El tamaño con el que nació, para poder devolvérselo si alguna
    /// vez revive. `ShatterRoutine` la encoge al reventarla, así que después de
    /// eso `transform.localScale` ya no sirve como referencia.</summary>
    private Vector3 originalScale = Vector3.one;

    /// <summary>El portal se dibuja POR ENCIMA de todo lo que está apoyado en
    /// el piso, porque no está apoyado en el piso: flota (su sombra, una celda
    /// más abajo, es justamente la prueba).
    ///
    /// EL BUG QUE ARREGLA. En la escena el sprite del portal venía en orden 0,
    /// el mismo que el tilemap del piso, y los parches de nieve se dibujan en 1
    /// (ver `SnowstormAttack.PatchSortingOrder`). O sea que una nevada le
    /// pasaba por encima y tapaba la Grieta — una cosa que flota, cubierta por
    /// nieve caída al suelo. No era un empate, era una inversión.
    ///
    /// Lo buscado es exactamente esto, de abajo hacia arriba:
    ///
    ///     piso (0) → capas de nieve (1) → portal
    ///     piso (0) → capas de nieve (1) → sombra del portal
    ///
    /// Así la nevada llena TODAS las celdas, la del portal y la de su sombra
    /// incluidas, y el portal queda flotando sobre un piso nevado. Que es lo
    /// que haría una nevada de verdad.
    ///
    /// POR QUÉ VA TAN ARRIBA, incluso por encima del jugador y los enemigos
    /// (que usan 4): porque es el único orden que no se pisa con nada y porque
    /// no puede causar problemas. Nada se puede parar lo bastante cerca como
    /// para solaparse con el portal — el campo de choque mata al jugador a 1.5
    /// celdas (ver `hasShockField`) — y lo único que sí aparece ahí son los
    /// enemigos que salen de la Grieta, que al quedar detrás del portal se leen
    /// justamente como lo que son: algo que está saliendo de adentro.</summary>
    private void ApplyFloatingSortingOrder()
    {
        SpriteRenderer renderer = GetComponent<SpriteRenderer>();
        if (renderer == null) return;

        renderer.sortingOrder = FloatingSortingOrder;
    }

    /// <summary>Por encima de todo lo que pisa el piso. El 5 está libre: 4 son
    /// el jugador y los enemigos que caminan, 6 son los proyectiles.</summary>
    /// <summary>El cuerpo de la Grieta, su electricidad y su barra salen todos
    /// de la misma banda: la de lo que flota.
    ///
    /// Antes eran 5, 9/11 y 12, sueltos, y cualquier efecto de gameplay les
    /// pasaba por encima. Ver `GroundDepth.FloatingRiftOrder` para la medida y
    /// el motivo.</summary>
    private const int FloatingSortingOrder = GroundDepth.FloatingRiftOrder;

    /// <summary>Por encima de la Grieta de la que sale. Ver `SpawnDefender`.
    /// </summary>
    /// <summary>El jefe, un escalón sobre los demás enemigos — el 6 de
    /// siempre, ahora derivado de su banda.
    ///
    /// NO VA EN LA BANDA DE LA GRIETA aunque salga de ella: la Grieta flota y
    /// se queda quieta, pero el jefe CAMINA por la sala. Subirlo con el portal
    /// lo dejaría dibujándose encima del jugador y de todo lo demás, que es el
    /// mismo defecto que se está arreglando, al revés.</summary>
    private const int BossSortingOrder = GroundDepth.GroundOrder + 2;

    /// <summary>Mismo patrón robusto que GoblinAI.EnsureHealthBar (divide por
    /// transform.lossyScale antes de asignar como valores locales, así
    /// Health Bar Offset/Size siempre representan el tamaño final en mundo
    /// sin importar la escala real de esta Grieta) — duplicado acá en vez de
    /// compartido porque SpawnPointObjective no hereda de GoblinAI.</summary>
    private void EnsureHealthBar()
    {
        if (!autoCreateHealthBar) return;
        if (GetComponentInChildren<WorldHealthBar>() != null) return;

        Vector3 lossy = transform.lossyScale;
        float scaleX = Mathf.Abs(lossy.x) > 0.0001f ? lossy.x : 1f;
        float scaleY = Mathf.Abs(lossy.y) > 0.0001f ? lossy.y : 1f;

        healthBarObj = new GameObject("HealthBarFill");
        healthBarObj.layer = gameObject.layer;
        healthBarObj.transform.SetParent(transform, false);
        healthBarObj.transform.localPosition = new Vector3(healthBarOffset.x / scaleX, healthBarOffset.y / scaleY, -2f);
        healthBarObj.transform.localScale = new Vector3(healthBarSize.x / scaleX, healthBarSize.y / scaleY, 1f);

        SpriteRenderer barRenderer = healthBarObj.AddComponent<SpriteRenderer>();
        barRenderer.sprite = GetSolidPixelSprite();
        barRenderer.color = healthBarColor;
        // La barra va POR ENCIMA de los enemigos (orden 4), no dos escalones
        // sobre la Grieta.
        //
        // Antes quedaba en 2, así que un enemigo recién nacido —que aterriza a
        // una o dos celdas del portal, muchas veces justo arriba— se dibujaba
        // encima y la tapaba. Una barra de vida es INFORMACIÓN: que un bicho se
        // le pare adelante justo mientras el jugador está midiendo cuánto le
        // falta a la Grieta es lo peor que puede pasarle.
        barRenderer.sortingOrder = HealthBarSortingOrder;

        WorldHealthBar bar = healthBarObj.AddComponent<WorldHealthBar>();
        bar.Setup(health, healthBarObj.transform);

        // ====================== EL ICONO VA EN UN PADRE APARTE ======================
        //
        // `healthBarObj` ES el relleno: `WorldHealthBar` le reescala el
        // `localScale.x` según la vida que queda. Colgar el ícono de ahí lo
        // estiraría y encogería con cada golpe.
        //
        // Así que se cuelga de un objeto nuevo puesto donde está la barra,
        // con escala limpia, que es lo que `BarIcon` espera.
        GameObject anchor = new GameObject("AnclaIconoVida");
        anchor.transform.SetParent(transform, false);
        anchor.transform.localPosition = healthBarObj.transform.localPosition;
        anchor.transform.localScale = new Vector3(1f / scaleX, 1f / scaleY, 1f);

        BarIcon.Attach(anchor.transform, MoodIconFactory.Heart, healthBarSize,
            HealthBarSortingOrder + 1);
    }

    [Header("Número de vida flotante — aparece un rato al recibir daño (la barra de arriba ya se ve todo el tiempo, esto es solo un dato extra momentáneo)")]
    [SerializeField] private float healthNumberHideDelay = 3f;
    [SerializeField] private Vector3 healthNumberOffset = new Vector3(0f, 1.05f, 0f);
    [SerializeField] private float healthNumberScale = 0.1f;
    [SerializeField] private int healthNumberFontSize = 26;

    /// <summary>A diferencia de Cajas/Estantes (que lo muestran por
    /// cercanía, ver BreakableLootObjectBase), la Grieta ya tiene su propia
    /// barra de vida SIEMPRE visible — el número exacto solo hace falta un
    /// rato después de cada golpe, no todo el tiempo.</summary>
    protected override void EnsureHealthNumberDisplay()
    {
        HealthNumberDisplay display = gameObject.AddComponent<HealthNumberDisplay>();
        display.Setup(HealthNumberTrigger.OnDamage, 0f, healthNumberHideDelay,
            healthNumberOffset, healthNumberScale, healthNumberFontSize, Color.white);
    }

    /// <summary>Óvalo sólido a los pies de la Grieta — la Grieta es un
    /// portal FLOTANDO, así que lleva sombra por el mismo motivo que el
    /// Centro de Energía: sin ella parece pegada al piso. A diferencia de la
    /// del Centro, esta no necesita compensar ninguna flotación (la Grieta
    /// no sube ni baja, se queda quieta), así que alcanza con un hijo fijo.</summary>
    private void EnsureGroundShadow()
    {
        if (!hasGroundShadow) return;
        if (transform.Find("Sombra") != null) return;

        groundShadowObj = new GameObject("Sombra");
        groundShadowObj.transform.SetParent(transform, false);
        groundShadowObj.transform.localPosition = new Vector3(0f, -groundShadowYOffset, 0f);
        groundShadowObj.transform.localScale = new Vector3(groundShadowWidth, groundShadowHeight, 1f);

        SpriteRenderer shadowRenderer = groundShadowObj.AddComponent<SpriteRenderer>();
        groundShadowRenderer = shadowRenderer;
        shadowRenderer.sprite = GetGroundShadowSprite();
        shadowRenderer.color = groundShadowColor;
        // Pintada en el piso: por debajo de la Grieta y de cualquier cosa que
        // camine, para que un enemigo que le pase por encima la pise en vez de
        // quedar tapado por ella. Y por ENCIMA de la nieve (que va en 1), así
        // la sombra sigue leyéndose sobre un piso nevado en vez de
        // desaparecer bajo la nevada.
        //
        // Es 2 y no 3 para no empatar con los bichos que se arrastran, que
        // ahora se dibujan en 3 (ver `GoblinAI.ApplyCreatureSortingOrder`): una
        // rata cruzando esta sombra habría parpadeado, porque entre dos cosas
        // del mismo orden el desempate lo decide el azar del orden de dibujo.
        //
        // Empatar en 2 con la capa "Objects2" y con las rocas del generador sí
        // es inofensivo: ninguna de las dos puede ocupar esta celda (el mapa la
        // tiene anotada como ocupada) y ningún sprite de esos se sale de su
        // propia celda, así que no se solapan nunca.
        shadowRenderer.sortingOrder = 2;
    }

    private static Sprite groundShadowSprite;

    /// <summary>Mismo generador que `EnergyCenterEffects.GetShadowSprite` /
    /// `GoblinAI.GetGroundShadowSprite` — duplicado a propósito (cada
    /// generador de sprite de este proyecto vive en su propio archivo): un
    /// disco blanco sólido, sin degradado ni antialiasing, en una textura
    /// chica con `FilterMode.Point` para que el borde se vea en escalones.</summary>
    private static Sprite GetGroundShadowSprite()
    {
        if (groundShadowSprite != null) return groundShadowSprite;

        const int size = 16;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float maxRadius = size / 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                tex.SetPixel(x, y, dist <= maxRadius ? Color.white : new Color(1f, 1f, 1f, 0f));
            }
        }

        tex.filterMode = FilterMode.Point;
        tex.Apply();

        groundShadowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return groundShadowSprite;
    }

    private static Sprite solidPixelSprite;

    private static Sprite GetSolidPixelSprite()
    {
        if (solidPixelSprite != null) return solidPixelSprite;

        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.filterMode = FilterMode.Point;
        tex.Apply();

        solidPixelSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1);
        return solidPixelSprite;
    }

    /// <summary>Se hace en Start y no en Awake a propósito: reponer la llave
    /// instancia un pickup, y conviene que para entonces TODAS las Grietas ya
    /// hayan corrido su Awake y decidido si arrancan rotas o enteras.</summary>
    private void Start()
    {
        RestorePendingKey();
        RestorePendingDefender();
    }

    private void Update()
    {
        // Una vez rota, la Grieta queda como cicatriz apagada — ni
        // partículas violeta ni electricidad, esas son señal de "todavía
        // activa" (ver ShowFinalSprite/HideHealthBar, mismo momento en que
        // se apaga todo lo demás).
        if (!IsAlive) return;

        UpdateFloat();
        UpdateShockField();

        TellAboutRiftsWhenSeen();

        UpdateCurseShot();

        EnsureOwnLight();

        if (Random.value < ambientParticleChancePerSecond * Time.deltaTime)
        {
            ArrowFx.Burst(transform.position, 1, voidParticleColor, ambientParticleSize, ambientParticleLifetime, ambientParticleSpread);
        }

        electricSparkTimer -= Time.deltaTime;
        if (electricSparkTimer <= 0f)
        {
            electricSparkTimer = electricSparkInterval;
            SpawnElectricSparks();
        }

        electricBoltTimer -= Time.deltaTime;
        if (electricBoltTimer <= 0f)
        {
            electricBoltTimer = electricBoltInterval;
            SpawnElectricBolt();
        }
    }

    /// <summary>El sube y baja del portal, con la sombra quedándose en el
    /// piso.
    ///
    /// Mueve la RAÍZ (el sprite de la Grieta vive ahí, no en un hijo) y
    /// después le resta ese mismo movimiento a la sombra, que es hija: así la
    /// sombra se queda clavada en su altura del piso mientras el portal sube y
    /// baja encima. Si la sombra lo acompañara, las dos cosas se leerían como
    /// un solo dibujo que se desplaza, y el efecto se perdería entero — es
    /// justamente la distancia CAMBIANTE entre el bicho y su sombra lo que
    /// comunica que hay aire en el medio.
    ///
    /// El collider se mueve esos pocos centímetros junto con la raíz. No
    /// importa: son 7 centésimas de unidad sobre un blanco de casi media
    /// unidad de ancho, imperceptible para apuntarle.</summary>
    /// <summary>A qué distancia cuenta como que el jugador YA LA VIO de cerca.
    /// Cuatro celdas y media: lo bastante cerca como para que la grieta ocupe
    /// pantalla y la frase hable de algo que se está mirando, y lo bastante
    /// lejos como para no esperar a que esté peleando encima de ella.</summary>
    private const float RiftNoticeRange = 4.5f;

    /// <summary>Cada cuánto se mide esa distancia. Esto corre en TODAS las
    /// grietas vivas del piso a la vez, así que no tiene por qué hacerlo todos
    /// los cuadros — y en cuanto el tema ya se contó, deja de costar nada.</summary>
    private const float RiftNoticeInterval = 0.5f;

    private float riftNoticeTimer;

    private void TellAboutRiftsWhenSeen()
    {
        if (CenterLoreProgress.RiftsToldOnce) return;

        riftNoticeTimer -= Time.deltaTime;
        if (riftNoticeTimer > 0f) return;

        riftNoticeTimer = RiftNoticeInterval;

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null) return;

        if (Vector2.Distance(playerObj.transform.position, transform.position) > RiftNoticeRange) return;

        CenterVoice.TellRifts();
    }

    // ================================================ el meteorito de maldicion

    /// <summary>Cada cuanto PUEDE tirar una. No es cada cuanto tira: casi
    /// siempre que el reloj se cumple no hay a quien marcar (lejos, o ya hay
    /// una maldicion dando vueltas) y se reintenta mas tarde.</summary>
    private const float CurseShotIntervalMin = 14f;
    private const float CurseShotIntervalMax = 26f;

    /// <summary>Desde que distancia apunta. Mas o menos una pantalla: tirar a
    /// algo que no se ve es gastar el tiro, y recibir un meteorito de una
    /// Grieta que no entra en pantalla es recibirlo de la nada.</summary>
    private const float CurseShotRange = 11f;

    private float curseShotTimer = -1f;

    /// <summary>Las Grietas marcan al jugador cada tanto (ver `RiftCurse`).
    ///
    /// EL FRENO DE VERDAD NO ESTA ACA, y es importante: por mas Grietas vivas
    /// que haya en un piso, el que decide si se puede marcar es
    /// `RiftCurse.HasRoomForMark`. Seis Grietas disparando no dan seis
    /// maldiciones encima: dan como mucho una puesta y tres marcas haciendo
    /// cola, que se cobran de a una (ver `RiftCurse.MaxWaitingMarks`). El
    /// reloj de aca solo evita que el cielo se llene de meteoritos.</summary>
    private void UpdateCurseShot()
    {
        if (curseShotTimer < 0f)
        {
            // Arranca con el reloj ya corriendo y desfasado por Grieta, para
            // que dos Grietas creadas en el mismo cuadro no disparen juntas.
            curseShotTimer = ShatteredMirrorRage.Hasten(
            Random.Range(CurseShotIntervalMin, CurseShotIntervalMax));
        }

        curseShotTimer -= Time.deltaTime;
        if (curseShotTimer > 0f) return;

        curseShotTimer = ShatteredMirrorRage.Hasten(
            Random.Range(CurseShotIntervalMin, CurseShotIntervalMax));

        // Ni durante el cine, ni con un cartel de dialogo abierto, ni con el
        // juego detenido: el jugador tiene que poder esquivarlo.
        if (Time.timeScale <= 0.01f) return;
        if (CatDialogue.IsActive || DialogueBox.IsOpen) return;
        if (RespawnCatCinematic.IsPlaying || LevelIntroSequence.IsPlaying) return;

        // Si no entra una marca mas no se gasta el tiro. Antes aca se
        // preguntaba si habia ALGUNA maldicion en curso, y esa era la razon
        // de fondo de que las marcas no se acumularan: con una puesta,
        // ninguna Grieta del piso volvia a disparar. Ahora la pregunta la
        // contesta `RiftCurse`, que es quien sabe cuantas caben en la cola.
        if (!RiftCurse.HasRoomForMark) return;

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null) return;

        Vector2 target = playerObj.transform.position;
        if (Vector2.Distance(transform.position, target) > CurseShotRange) return;

        RiftCurseProjectile.Launch(transform.position, target);
    }

    private bool lightAttached;

    /// <summary>La Grieta se anota como fuente de luz (ver `DarkLight`).
    ///
    /// NO ES LUZ NUEVA: la Grieta ya chispea y tira arcos electricos desde
    /// siempre. Lo que hace esto es que el sistema de oscuridad lo SEPA, para
    /// que no pinte negro encima de algo que visiblemente brilla. Sin esto, una
    /// Grieta en una sala con niebla se veria tapada por su propia penumbra.
    ///
    /// Va en `Update` y no en `Start` porque las Grietas de un nivel procedural
    /// se crean y se mueven durante la generacion; para cuando este Update
    /// corre, ya estan donde van a quedar.</summary>
    private void EnsureOwnLight()
    {
        if (lightAttached) return;

        lightAttached = true;
        DarkLight.Attach(gameObject, 3.2f, 0.7f);
    }

    /// <summary>Arranca el respingo: la Grieta se corre en contra de donde
    /// vino el golpe y se sacude de vuelta a su lugar.
    ///
    /// ====================== POR QUE NO ES UN EMPUJON ======================
    ///
    /// `HitFeedback` ya reparte retrocesos por `IKnockbackable`, y la Grieta a
    /// propósito NO la implementa: un empujón la DEJA corrida, y un portal que
    /// se va caminando de su lugar a flechazos rompe todo lo que cuelga de su
    /// posición (los enemigos salen de ahí, la cerca eléctrica mide desde ahí).
    /// Los tres portales de la escena traen `knockbackForce` en 0 justamente
    /// por eso.
    ///
    /// Lo que se pidió es otra cosa: "que se muevan un poco temblando
    /// alrededor de su posición en contraria a donde recibió el golpe pero
    /// siempre volviendo al centro". O sea un respingo que vuelve, no un
    /// desplazamiento — y por eso vive acá, con la posición de reposo a mano,
    /// en vez de pasar por el embudo de los empujones.</summary>
    private void HandleDamagedForShake(int amount, Vector2 from)
    {
        if (!IsAlive || hitShakeDistance <= 0f || hitShakeDuration <= 0f) return;

        Vector2 away = (Vector2)transform.position - from;

        // Un golpe desde su mismo centro (venenos, cosas de área) no tiene
        // "de dónde": ahí se elige un lado al azar en vez de no temblar.
        hitShakeDirection = away.sqrMagnitude < 0.0001f
            ? Random.insideUnitCircle.normalized
            : away.normalized;

        hitShakeTimer = hitShakeDuration;
        hitShakeRestPending = true;
    }

    /// <summary>Cuánto hay que correr la Grieta de su lugar en este cuadro.
    ///
    /// ====================== POR QUE VUELVE SIEMPRE ======================
    ///
    /// Porque lo que se guarda es la posición DE REPOSO (`baseX`, `baseY`) y
    /// lo de acá es un desvío que se le suma. Nunca se lee la posición actual
    /// para moverla desde ahí, así que no hay nada que se pueda acumular: dos
    /// golpes seguidos reinician el desvío en vez de sumarse, y el cuadro en
    /// que el cronómetro llega a cero devuelve exactamente cero.
    ///
    /// El coseno arranca en 1 —el primer tirón va para el lado contrario al
    /// golpe, que es lo pedido— y cruza el centro en cada medio vaivén, que es
    /// lo que hace que se lea como un temblor y no como un corrimiento. La
    /// amplitud se apaga lineal para que el último vaivén muera en cero.</summary>
    private Vector2 UpdateHitShake()
    {
        if (hitShakeTimer <= 0f)
        {
            // EL CUADRO DE VOLVER AL LUGAR. El cronómetro se gastó el cuadro
            // pasado dejando un desvío chiquito sin terminar de apagarse; este
            // devuelve cero para que `UpdateFloat` escriba la posición de
            // reposo exacta. Sin esto, una Grieta con la flotación apagada se
            // quedaría para siempre con ese resto encima: nadie más le vuelve
            // a escribir la posición.
            hitShakeRestPending = false;
            return Vector2.zero;
        }

        // LA CUENTA VA ANTES DE DESCONTAR EL TIEMPO, y eso es justo el tirón.
        // Al revés, el primer cuadro ya cae con el coseno girado y la amplitud
        // gastada: el pico que se ve queda en un 70% del pedido, y encima
        // cambia con los cuadros por segundo de la máquina. Así, el primer
        // cuadro muestra el tirón entero y siempre el mismo.
        float t = 1f - hitShakeTimer / hitShakeDuration;

        hitShakeTimer -= Time.deltaTime;
        if (hitShakeTimer < 0f) hitShakeTimer = 0f;

        float fade = 1f - t;
        float wave = Mathf.Cos(t * hitShakeOscillations * 2f * Mathf.PI);

        return hitShakeDirection * (hitShakeDistance * fade * wave);
    }

    private void UpdateFloat()
    {
        // EL RESPINGO TAMBIEN PASA POR ACA. Esta función es la única dueña de
        // la posición de la Grieta, y dos dueños de una posición es una
        // posición que parpadea entre dos valores. Por eso el `return` de
        // abajo mira las dos cosas: sin flotación Y sin respingo no hay nada
        // que escribir, y así una Grieta con la flotación apagada sigue
        // quedando libre de que esto le toque la posición.
        bool shaking = hitShakeTimer > 0f || hitShakeRestPending;
        if (floatAmplitude <= 0f && !shaking) return;

        // La altura de referencia se toma en el PRIMER Update y no en Awake:
        // el generador procedural reubica las Grietas durante su propio Awake,
        // así que leerla antes guardaría la posición que traían de la escena.
        // Con un bool y no con "si es cero" porque una Grieta puede caer en
        // y = 0 de verdad, y ahí se recapturaría todos los cuadros sobre una
        // posición que ya incluye el sube y baja: el portal se iría hundiendo.
        if (!floatBaseCaptured)
        {
            baseY = transform.position.y;
            baseX = transform.position.x;
            floatBaseCaptured = true;
        }

        float bob = 0f;
        if (floatAmplitude > 0f)
        {
            floatPhase += Time.deltaTime * floatSpeed;
            bob = Mathf.Sin(floatPhase) * floatAmplitude;
        }

        Vector2 shake = UpdateHitShake();

        Vector3 position = transform.position;
        position.x = baseX + shake.x;
        position.y = baseY + bob + shake.y;
        transform.position = position;

        // La sombra sigue al sube y baja, no al respingo: una sombra que copia
        // el temblor lo convierte en "las dos cosas se movieron", y lo que se
        // movió es el portal.
        if (groundShadowObj == null || floatAmplitude <= 0f) return;

        // La sombra descuenta el sube y baja (salvo la fracción que se le
        // permita copiar) y además se achica y se aclara cuando el portal
        // sube, como una sombra de verdad.
        float followed = bob * shadowFloatResponse;
        groundShadowObj.transform.localPosition = new Vector3(0f, -groundShadowYOffset - bob + followed, 0f);

        float lift = Mathf.InverseLerp(-floatAmplitude, floatAmplitude, bob);
        float shrink = Mathf.Lerp(1.06f, 0.88f, lift);

        groundShadowObj.transform.localScale = new Vector3(groundShadowWidth * shrink, groundShadowHeight * shrink, 1f);

        if (groundShadowRenderer != null)
        {
            groundShadowRenderer.color = new Color(groundShadowColor.r, groundShadowColor.g, groundShadowColor.b,
                groundShadowColor.a * Mathf.Lerp(1.05f, 0.8f, lift));
        }
    }

    /// <summary>La cerca eléctrica. Se mira por distancia y no con un collider
    /// de trigger a propósito: un trigger solo avisa cuando se CRUZA el borde,
    /// y hay un montón de formas de aparecer adentro del radio sin cruzarlo
    /// (un empujón de un goblin, el dash, revivir ahí). Por distancia, estar
    /// adentro alcanza, se haya llegado como se haya llegado.</summary>
    private void UpdateShockField()
    {
        if (!hasShockField || shockRadius <= 0f) return;

        if (player == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj == null) return;

            player = playerObj.transform;
            playerHealth = playerObj.GetComponent<Health>();
        }

        if (playerHealth == null || playerHealth.CurrentHealth <= 0) return;

        if (Vector2.Distance(player.position, transform.position) > shockRadius) return;

        RiftShock.Strike(transform, spriteRenderer != null ? spriteRenderer.sprite : null,
            electricColor, player, playerHealth);
    }

    /// <summary>Chispas que salen disparadas desde el borde de la Grieta
    /// hacia afuera — mismo componente reusable (OutwardSpark) que ya usa
    /// EnergyCenterEffects.SpawnSparks para el corazón, solo que acá el
    /// radio de arranque es fijo (Electric Radius) en vez de derivado de un
    /// sprite.</summary>
    private void SpawnElectricSparks()
    {
        Vector2 center = transform.position;

        for (int i = 0; i < electricSparksPerTick; i++)
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 startPos = center + dir * electricRadius;

            GameObject go = new GameObject("RiftSpark");
            go.AddComponent<OutwardSpark>().Setup(startPos, dir, electricRadius * 0.3f, electricSparkLifetime, electricColor, electricSparkSize);
        }
    }

    /// <summary>Los arcos electricos de la Grieta. Ver `RiftArcFx` para el
    /// detalle de como se dibujan y por que.
    ///
    /// LLEGAN HASTA `shockRadius`, NO HASTA `electricRadius`. Ese cambio de una
    /// palabra es lo importante de toda esta parte. El campo mata a 1.5 celdas y
    /// los arcos salian a 0.95: el jugador veia la electricidad terminar bien
    /// adentro de la zona donde ya estaba muerto, o sea que el efecto le estaba
    /// mintiendo justo sobre el unico dato que necesitaba. `electricRadius`
    /// sigue mandando sobre las CHISPAS, que son el borde del portal — otra
    /// cosa, y esa si vive ahi.
    ///
    /// Si la Grieta no tuviera campo (`hasShockField` apagado) no hay radio
    /// letal que anunciar, y entonces los arcos se quedan en el borde del
    /// portal: anunciar un peligro que no existe seria la mentira simetrica.</summary>
    private void SpawnElectricBolt()
    {
        float reach = hasShockField && shockRadius > 0f ? shockRadius : electricRadius;

        for (int i = 0; i < electricBoltsPerTick; i++)
        {
            // Su banda, no la de siempre: la electricidad del portal es parte
            // del portal, y el portal flota por encima del gameplay.
            RiftArcFx.Strike(transform.position, electricRadius, reach, electricColor,
                electricBoltWidth, electricBoltLifetime, electricBoltForkChance,
                GroundDepth.FloatingRiftOrder + 1);
        }
    }

    protected override void DropLoot()
    {
        DropCoins();
        SpawnLastStandDefender();
    }

    /// <summary>"Last Stand Health Relative To Rift" cambia qué significa
    /// el multiplicador de vida: si está tildado, no es relativo a la vida
    /// base del Prefab del jefe — es relativo a la vida máxima de ESTA
    /// Grieta (ej. 5 = el jefe arranca con 5 veces la vida del portal,
    /// sin importar qué Prefab se use ni qué vida traiga de base).</summary>
    private void SpawnLastStandDefender()
    {
        if (lastStandPrefab == null) return;

        // Qué prefab de verdad sale acá puede no ser el nativo de ESTA
        // Grieta — ver BossTierAssignment: el reparto de los 3 jefes entre
        // las 3 Grietas es aleatorio por partida, pero fijo mientras dure.
        GoblinAI prefabToSpawn = BossTierAssignment.GetAssignedPrefab(objectId, lastStandPrefab);

        GoblinAI defender = BossTierAssignment.InstantiateBoss(
            prefabToSpawn, transform.position, Quaternion.identity);
        Health defenderHealth = defender.GetComponent<Health>();

        float effectiveHealthMultiplier = lastStandHealthMultiplier;
        if (lastStandHealthRelativeToRift && health != null && defenderHealth != null && defenderHealth.MaxHealth > 0)
        {
            effectiveHealthMultiplier = (GetScalingHealth() * lastStandHealthMultiplier) / defenderHealth.MaxHealth;
        }

        // LA VIDA DEL JEFE QUEDA EN UNA BANDA RELATIVA A SU PROPIA GRIETA, y
        // eso es lo que arregla el desastre que habia: los tres jefes del nivel
        // salian con 60.000, 25.000 y 288 de vida. No por tier ni por
        // dificultad — por COMO estaba configurada la Grieta que los soltaba.
        //
        // De donde venia cada numero. Dos Grietas tienen "Relative To Rift"
        // tildado, asi que su multiplicador se aplica sobre la vida del PORTAL
        // (3000 x20 = 60.000; 5000 x5 = 25.000). La tercera NO lo tiene, asi que
        // su x12 se aplica sobre la vida base del PREFAB del jefe (16, 20 o 24)
        // y daba 288. Un epilogo con veinte veces la vida de la pelea entera en
        // dos casos, y uno que se muere en dos segundos en el otro.
        //
        // Y ninguno de los tres numeros era culpa del jefe: el reparto de
        // prefabs entre Grietas se baraja por partida (ver
        // `BossTierAssignment`), asi que el MISMO Goblin Espada podia salir con
        // 60.000 o con 288 segun donde cayera. Por eso la banda es relativa a la
        // Grieta y no al prefab — es la Grieta la que define que tan dura fue la
        // pelea que acaba de terminar, y el jefe tiene que medirse contra eso.
        //
        // Con 0.35 y 0.6 los tres quedan 1800 / 3000 / 3500, ordenados igual que
        // sus portales (3000 / 5000 / 10.000).
        if (health != null && defenderHealth != null && defenderHealth.MaxHealth > 0)
        {
            // Cuanto multiplicador equivale a "una vez la vida de la Grieta".
            float perRiftHealth = GetScalingHealth() / (float)defenderHealth.MaxHealth;

            float cap = lastStandHealthCapRelativeToRift > 0f
                ? perRiftHealth * lastStandHealthCapRelativeToRift
                : float.MaxValue;

            // El piso nunca puede pasar al techo: si alguien deja los dos
            // campos cruzados, manda el techo en vez de salir un jefe con mas
            // vida que el maximo que alguien escribio a proposito.
            float floor = lastStandHealthFloorRelativeToRift > 0f
                ? Mathf.Min(perRiftHealth * lastStandHealthFloorRelativeToRift, cap)
                : 0f;

            effectiveHealthMultiplier = Mathf.Clamp(effectiveHealthMultiplier, floor, cap);
        }

        // Velocidad escalada por tier además del multiplicador propio de
        // esta Grieta — a pedido del usuario, los 3 jefes vienen más
        // rápidos que un goblin normal, escalando con la dificultad (el
        // Tier 3, el final, es el más rápido de los 3).
        float tierSpeedMultiplier = GetTierSpeedMultiplier(defender.AttackSourceName);
        defender.ApplyLastStandBuff(effectiveHealthMultiplier, lastStandDamageMultiplier, lastStandSizeMultiplier,
            lastStandSpeedMultiplier * tierSpeedMultiplier, lastStandAttackCooldownMultiplier, lastStandDamageFlatBonus);

        // Y RECIEN AHORA SE LE MIDE EL GOLPE CONTRA EL JUGADOR.
        //
        // Va DESPUES del buff a propósito: lo que hay que corregir no es el
        // multiplicador de esta Grieta ni el daño de este Prefab, es lo que
        // salió de multiplicarlos. Puesto antes, la banda la pisaría el buff y
        // volveríamos a depender del sorteo.
        //
        // Ver `lastStandMinDamageFractionOfPlayer` para por qué se mide contra
        // el jugador y no en puntos fijos.
        ApplyDamageBandAgainstPlayer(defender);

        // El jefe suma una habilidad propia (ráfaga de proyectiles en
        // círculo) al nacer — se agrega acá por código para no depender de
        // tenerla puesta a mano en el Prefab del "último intento de
        // defensa" (así cualquiera que se use ahí la tiene automáticamente).
        if (defender.GetComponent<LastStandBoneBurst>() == null) defender.gameObject.AddComponent<LastStandBoneBurst>();

        // QUIÉN ES JEFE SE SABE ACÁ Y EN NINGÚN OTRO LADO. Un jefe de Grieta
        // es un `GoblinAI` igual que cualquier goblin, así que después de
        // matar al jugador no hay forma de distinguirlo: `Health` solo guarda
        // el nombre de quien pegó. Anotándolo en el momento en que la Grieta
        // lo suelta, ese nombre alcanza (ver
        // `RespawnCatSpecialPhrases.MarkBossSource`).
        //
        // Es solo para que el gato sepa qué comentar al reaparecer: no cambia
        // nada del jefe ni de la pelea.
        RespawnCatSpecialPhrases.MarkBossSource(defender.AttackSourceName);

        // VIGILANTE DE ATASCOS, que al jefe le faltaba. Se lo pone `WaveManager`
        // a cada goblin que spawnea, y el jefe no nace por ahi sino aca, asi que
        // era el unico enemigo del juego sin red: si quedaba trabado, se quedaba
        // trabado hasta que el jugador lo matara.
        //
        // Ver `EnemyStuckWatchdog.Resolve`: para un jefe el rescate es distinto
        // —lo destraba en el lugar y nunca lo mata— justamente porque es el
        // unico enemigo al que esas dos cosas le cambiarian la partida al
        // jugador.
        if (defender.GetComponent<EnemyStuckWatchdog>() == null) defender.gameObject.AddComponent<EnemyStuckWatchdog>();

        // Encima de esa habilidad compartida, cada tier suma la suya propia
        // (ver GoblinChargeAttack/BossAreaSlam/BossTeleportDodge) — los 3
        // jefes escalando en dificultad, a pedido del usuario.
        AddTierAbilities(defender);

        // El guardián recién nacido: el Centro explica de dónde salió y qué
        // guarda, justo cuando el jugador lo tiene enfrente.
        CenterVoice.TellBoss();

        // Deja marcado de qué Grieta salió este jefe — lo usa
        // PlayerDeathHandler para el castigo de "perdiste contra el jefe"
        // (ver LastStandPunishment), y acá mismo para poder destruirlo si
        // ese castigo se dispara mientras sigue vivo.
        // LA VIDA DEL JEFE, A LA VISTA, como la de la Grieta que lo solto.
        //
        // Reemplaza al intento anterior de poner la vida restante en cada cartel
        // de daño (ver `DamageNumber.Setup`): aquello llenaba el campo de
        // batalla de numeros por cada golpe a cada enemigo. La necesidad era de
        // los JEFES —son los unicos con tanta vida que la barrita no alcanza a
        // moverse— asi que la respuesta va solo en ellos.
        //
        // `Proximity` y no `OnDamage`: asi aparece tambien cuando te le acercas
        // sin haberlo tocado todavia, que es lo que se pidio. Y como un jefe te
        // persigue, en la practica esta a la vista toda la pelea — igual que la
        // barra de la Grieta.
        HealthNumberDisplay bossHealthNumber = defender.gameObject.AddComponent<HealthNumberDisplay>();
        // EL NUMERO SE MIDE EN UNIDADES DE MUNDO, NO DEL JEFE.
        //
        // `Setup` escribe una posicion y una escala LOCALES, y el jefe viene
        // con escala propia de su Prefab (los goblins andan en 2). O sea que un
        // offset de 1.1 terminaba a 2.2 celdas sobre su cabeza y el texto salia
        // al doble de grande: por eso se veia despegadisimo y enorme.
        //
        // Dividiendo por la escala del cuerpo, los numeros de abajo significan
        // lo que dicen —celdas de verdad— y el cartel se ve igual sobre
        // cualquier jefe, mida lo que mida.
        float bossScale = Mathf.Abs(defender.transform.lossyScale.y);
        if (bossScale < 0.01f) bossScale = 1f;

        bossHealthNumber.Setup(HealthNumberTrigger.Proximity, bossHealthNumberRadius, 0f,
            bossHealthNumberOffset / bossScale,
            bossHealthNumberScale / bossScale,
            bossHealthNumberFontSize, Color.white);

        // EL JEFE SE DIBUJA POR DELANTE DE SU GRIETA.
        //
        // Sale DE la Grieta y se queda peleando justo ahi, asi que lo que el
        // jugador tiene delante es el jefe y detras el portal. Pero un enemigo
        // va en orden 4 y la Grieta en 5 (`FloatingSortingOrder`), o sea que el
        // cuerpo quedaba metido por detras del portal — y con la Grieta ya
        // muerta, por detras de un dibujo apagado, que es cuando mas se nota.
        //
        // 6 lo deja por encima de ella sin treparse al resplandor (9) ni a los
        // meteoros (15), que son las dos cosas que SI tienen que pasarle por
        // delante.
        SpriteRenderer defenderRenderer = defender.GetComponent<SpriteRenderer>();
        if (defenderRenderer != null) defenderRenderer.sortingOrder = BossSortingOrder;

        LastStandBossIdentity identity = defender.gameObject.AddComponent<LastStandBossIdentity>();
        identity.sourceRift = this;
        RiftSpawnedEnemyTension.Attach(defender.gameObject, this);
        defender.PlaceHealthBarAboveBody(0.25f);
        currentDefender = defender;

        if (defenderHealth != null) defenderHealth.OnDied.AddListener(HandleDefenderDied);

        // Por el mismo agujero por el que salió el jefe, la Grieta escupe
        // además un gatito enjaulado (ver `TrappedCat.TrySpawnBossRescue`) —
        // solo en los DOS primeros portales del nivel; del tercero en adelante
        // esto no hace nada.
        //
        // La gracia es que es OPCIONAL: ahí queda, al alcance, mientras el jefe
        // te persigue. Romperle la jaula en plena pelea es una apuesta (la
        // jaula aguanta mucho y el jefe no espera), y si no te da el cuero, el
        // gatito se queda enjaulado esperando para una ronda futura. Nunca
        // obliga a nada, solo ofrece.
        TrappedCat.TrySpawnBossRescue(transform.position);
    }

    private static float GetTierSpeedMultiplier(string attackSourceName)
    {
        switch (attackSourceName)
        {
            case "Goblin de Fuego": return 1.2f;
            case "Goblin": return 1.15f;
            case "Goblin Espada": return 1.3f;
            default: return 1f;
        }
    }

    /// <summary>Comparado por AttackSourceName (cada Prefab de enemigo trae
    /// el suyo propio, ver GoblinAI) en vez de por identidad de Prefab,
    /// porque "defender" ya es una instancia clonada (Instantiate), no el
    /// asset original — asume que los únicos 3 Prefabs que se usan como
    /// "último intento de defensa" son GoblinFireball/Goblin/GoblinSword
    /// (los únicos con estos 3 nombres hoy); si algún día se usa otro
    /// Prefab de jefe con uno de estos mismos nombres por error, se
    /// llevaría puesta la habilidad que no le corresponde.</summary>
    /// <summary>Deja el golpe del jefe entre un piso y un techo medidos sobre
    /// la vida máxima del jugador.
    ///
    /// CORRIGE LAS DOS PUNTAS, Y LA DE ARRIBA ES LA QUE NADIE PIDIO. Lo
    /// reportado fue un jefe que pegaba 4 y no asustaba a nadie; buscando por
    /// qué, apareció que otra Grieta lleva un bono fijo de +100 al daño, o sea
    /// un jefe que mata en dos golpes a un jugador de 140. Las dos cosas son la
    /// misma falla —nadie midió el golpe contra la barra— y el mismo piso y
    /// techo las arreglan juntas.
    ///
    /// SIN JUGADOR NO HACE NADA. No hay contra qué medir, y un valor inventado
    /// sería peor que el que ya tiene: se deja el del buff.
    ///
    /// Solo toca el golpe CUERPO A CUERPO. La ráfaga de huesos
    /// (`LastStandBoneBurst`) lleva su propio daño y no sale de acá — es otra
    /// decisión, con su propio número, y mezclarlas haría que ajustar una
    /// moviera la otra sin avisar.</summary>
    private void ApplyDamageBandAgainstPlayer(GoblinAI defender)
    {
        if (defender == null) return;
        if (lastStandMinDamageFractionOfPlayer <= 0f) return;

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null) return;

        Health playerHealth = playerObj.GetComponent<Health>();
        if (playerHealth == null || playerHealth.MaxHealth <= 0) return;

        float max = Mathf.Max(lastStandMinDamageFractionOfPlayer, lastStandMaxDamageFractionOfPlayer);

        defender.ClampAttackDamageToAverageBand(
            Mathf.Max(1, Mathf.RoundToInt(playerHealth.MaxHealth * lastStandMinDamageFractionOfPlayer)),
            Mathf.Max(1, Mathf.RoundToInt(playerHealth.MaxHealth * max)));
    }

    private void AddTierAbilities(GoblinAI defender)
    {
        switch (defender.AttackSourceName)
        {
            case "Goblin de Fuego":
                if (defender.GetComponent<BossAreaSlam>() == null) defender.gameObject.AddComponent<BossAreaSlam>();
                break;

            case "Goblin":
                if (defender.GetComponent<GoblinChargeAttack>() == null) defender.gameObject.AddComponent<GoblinChargeAttack>();
                // Esquive por swing — mismo sistema que ya usa el Vampiro
                // (GoblinAI.canDodgeArrows), prendido acá por código con
                // cadencia más seguida que la suya para que se sienta "de
                // jefe".
                defender.EnableArrowDodge(7f, 0.22f, 1.6f);
                break;

            case "Goblin Espada":
                if (defender.GetComponent<BossTeleportDodge>() == null) defender.gameObject.AddComponent<BossTeleportDodge>();
                break;
        }
    }

    /// <summary>La llave YA se soltaba con la muerte del jefe (este método
    /// está enganchado a `defenderHealth.OnDied`, no a que se rompa el
    /// portal) — el bug real era DÓNDE aparecía: `transform.position` acá
    /// es la posición del PORTAL, no la del jefe. El jefe persigue al
    /// jugador y puede morir lejos de donde nació, así que la llave salía
    /// en el portal de siempre mientras el cadáver (y el loot normal de
    /// cualquier enemigo — monedas, flechas) quedaba tirado en otro lado.
    /// Por eso "había que volver al portal" — se soluciona guardando la
    /// posición del jefe ANTES de soltar la referencia.</summary>
    private void HandleDefenderDied()
    {
        Vector3 deathPosition = currentDefender != null ? currentDefender.transform.position : transform.position;
        currentDefender = null;

        if (lockKeyPrefab == null) return;

        // Queda anotado que la llave de esta Grieta ya salió. Si el jugador
        // muere antes de levantarla, la escena se recarga y la llave tirada en
        // el piso desaparece con ella — sin esta anotación no habría forma de
        // saber que hay que reponerla, y el candado quedaría imposible de
        // abrir para siempre.
        LockProgress.SetKeyDropped(objectId);

        CenterVoice.TellKeys();

        DropKeyAt(deathPosition);
    }

    private void DropKeyAt(Vector3 position)
    {
        LockKeyPickup key = Instantiate(lockKeyPrefab, position, Quaternion.identity);
        key.Setup(this);
    }

    /// <summary>Repone la llave si el jefe ya la había soltado pero el jugador
    /// se murió sin levantarla.
    ///
    /// Sale del propio portal y no del lugar donde murió el jefe: ese lugar no
    /// se guarda, y el portal es de todos modos el sitio que el jugador asocia
    /// con esa llave. Se llama al cargar el nivel, después de que las Grietas
    /// ya resolvieron si arrancan rotas o enteras.</summary>
    private void RestorePendingKey()
    {
        if (lockKeyPrefab == null) return;
        if (!LockProgress.IsKeyPending(objectId)) return;

        // Solo si de verdad no hay ninguna dando vueltas: al recargar la escena
        // no debería haber, pero recargar no es la única forma de llegar acá.
        foreach (LockKeyPickup existing in FindObjectsOfType<LockKeyPickup>())
        {
            if (existing != null && existing.BelongsTo(this)) return;
        }

        DropKeyAt(transform.position);
    }

    /// <summary>Si esta Grieta quedo debiendo su jefe, lo trae de vuelta.
    ///
    /// ================== EL CANDADO IMPOSIBLE ==================
    ///
    /// Este es el bug reportado: candados que al cargar vuelven cerrados y sin
    /// ninguna forma de abrirlos.
    ///
    /// La llave de una Grieta la suelta SU JEFE al morir, y el jefe sale cuando
    /// la Grieta se rompe (`DropLoot` llama a `SpawnLastStandDefender`). O sea
    /// que entre romper la Grieta y matar al jefe hay un rato — puede ser
    /// larguisimo, es la pelea mas dura del piso — en el que la Grieta YA esta
    /// anotada como rota en `CrateProgress` pero la llave todavia no existe.
    ///
    /// Guardar, morir o recargar ahi dentro dejaba la partida trabada. Al volver,
    /// la Grieta nacia rota (`HandleAlreadyBroken`) y por eso NO pasaba por
    /// `DropLoot`: el jefe no salia. Y como nunca habia muerto, tampoco habia
    /// llave pendiente que `RestorePendingKey` pudiera reponer. Candado cerrado,
    /// Grieta ya rota que no se puede volver a romper, jefe inexistente, llave
    /// que nadie va a soltar. La puerta no abria nunca mas.
    ///
    /// ================== LOS CUATRO ESTADOS ==================
    ///
    /// La verdad de una Grieta se deduce de lo que YA se guardaba — no hubo que
    /// agregar ningun campo al archivo — y ahora los cuatro estados posibles
    /// tienen los dos salida:
    ///
    /// - no esta rota                 → la Grieta esta ahi; al romperla sale el jefe.
    /// - rota + candado abierto       → resuelta, no se debe nada.
    /// - rota + llave pendiente       → el jefe murio; `RestorePendingKey` repone la llave.
    /// - rota + ni una ni la otra     → EL JEFE SIGUE DEBIENDO LA LLAVE → sale de nuevo.
    ///
    /// El cuarto era el agujero. Ya no hay estado sin salida.
    ///
    /// ================== VUELVE CON LA VIDA LLENA ==================
    ///
    /// El archivo de guardado no anota cuanta vida le quedaba al jefe, y no se
    /// le va a agregar: seria un campo nuevo por jefe para describir una pelea
    /// que de todos modos se reinicia (los enemigos de la oleada, las flechas en
    /// el aire y la posicion del jugador tampoco se guardan). Vuelve al 100%,
    /// que es lo mismo que ya hacia el castigo por perder contra el
    /// (`ResetForPunishment`, cuyo comentario lo dice). Es un reinicio
    /// explicito de la pelea, no un estado a medias.</summary>
    private void RestorePendingDefender()
    {
        // La Grieta viva no debe nada: su jefe va a salir cuando se rompa.
        if (!startedBroken) return;

        if (LockProgress.IsUnlocked(objectId)) return;
        if (LockProgress.IsKeyPending(objectId)) return;

        if (currentDefender != null) return;

        SpawnLastStandDefender();
    }

    /// <summary>La vida que se usa como referencia para escalar al jefe.
    ///
    /// Existe porque el `Awake` SALTEA `SetMaxHealth` cuando la Grieta nace rota
    /// —`SetMaxHealth` la deja llena, y una Grieta rota no tiene que verse
    /// llena— asi que en ese caso `health.MaxHealth` no es la vida de la
    /// dificultad elegida sino la que quedo serializada en la escena. Escalar al
    /// jefe contra ESE numero le daba una vida que no corresponde a la pelea que
    /// el jugador acababa de dar: exactamente el descalabro de 60.000 / 25.000 /
    /// 288 que el comentario de `SpawnLastStandDefender` explica.
    ///
    /// Durante el juego normal devuelve lo mismo que antes (`health.MaxHealth`),
    /// que es la autoridad mientras la Grieta este viva.</summary>
    private float GetScalingHealth()
    {
        if (!startedBroken && health != null) return health.MaxHealth;

        return GameDifficulty.GetRiftHealth();
    }

    /// <summary>Castigo por perder contra el jefe de ESTA Grieta (ver
    /// `LastStandPunishment`, que decide cuándo llamar a esto) — la deja
    /// lista para romperse de nuevo: vida llena, sprite sano, collider
    /// activo, barra de vida visible, y borra el "ya rota" de
    /// `CrateProgress` para esta Grieta puntual (ninguna otra se toca). El
    /// jefe que seguía vivo se destruye — narrativamente "vuelve a la
    /// Grieta" — así que la próxima vez que se rompa sale uno NUEVO, con la
    /// vida recuperada del todo sin tener que hacer nada especial para eso
    /// (SpawnLastStandDefender ya arranca cualquier jefe al 100%).
    ///
    /// BUG real reportado por el usuario: si ESTA era la ÚLTIMA Grieta que
    /// faltaba romper cuando el jefe mató al jugador, `LevelExitController`
    /// ya había pausado el loop de rondas entero (`RoundManager.
    /// PauseRounds`, pensado para frenar oleadas nuevas mientras se pelea la
    /// ronda de jefes final) — y nada revertía esa pausa al revivir la
    /// Grieta acá. Resultado tal cual se reportó: la Grieta "volvía a
    /// aparecer" sana por fuera, pero no salía NINGÚN enemigo más y no había
    /// forma de avanzar de ronda — solo se arreglaba recargando el nivel
    /// entero con R. `RoundManager.ResumeRounds()` ya existía para esto
    /// exacto (su propio comentario lo dice) pero nadie lo llamaba nunca —
    /// es un no-op seguro si el loop no estaba pausado, así que llamarlo acá
    /// siempre es seguro.</summary>
    public void ResetForPunishment()
    {
        if (currentDefender != null) Destroy(currentDefender.gameObject);
        currentDefender = null;

        startedBroken = false;
        IsResolutionPending = false;
        CrateProgress.ClearBroken(objectId);

        // Si la Grieta vuelve a estar viva, su llave vuelve a estar por
        // ganarse: dejar el candado abierto regalaría un tercio de la puerta.
        LockProgress.ClearRift(objectId);

        // ===================================================================
        // TODO LO QUE SIGUE HAY QUE REPONERLO A MANO, y el motivo es uno solo:
        // cuando esta Grieta arranca YA ROTA —que es el caso normal al volver
        // de una muerte, porque la escena se recarga y `CrateProgress` se
        // acuerda— el `Awake` se saltea su bloque de inicialización entero
        // (ver el `if (!startedBroken)` de arriba). O sea que al revivirla no
        // hay nada que "reactivar": nunca se construyó.
        //
        // Antes acá solo se reactivaba lo que existiera, así que la Grieta
        // revivida quedaba sin barra de vida, sin vida de dificultad y sin
        // defensas. Era el bug de "volvió a aparecer pero sin hp y ya no se
        // puede destruir ni salen enemigos".
        // ===================================================================

        // 1. La vida, según la dificultad ELEGIDA. El Awake de una Grieta rota
        //    nunca la fijó, así que sin esto revive con el número que trajera
        //    de la escena, que puede no tener nada que ver con la dificultad.
        if (health != null)
        {
            health.SetMaxHealth(GameDifficulty.GetRiftHealth());
            health.ReviveFull();
        }

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = true;

        // 1.b DESHACER EL ESTALLIDO. Romperla la encoge y la apaga (ver
        //     `ShatterRoutine`), y eso NO se deshace solo: una Grieta revivida
        //     volvería invisible y del tamaño de una moneda. Como hoy nadie
        //     llama a este método, el día que alguien lo prenda el síntoma
        //     sería "revive pero no está", que es de los peores de encontrar.
        StopAllCoroutines();

        transform.localScale = originalScale;
        if (spriteRenderer != null) spriteRenderer.enabled = true;

        InitializeVisual();

        // Una Grieta reanimada vuelve a tener interior; Ensure también
        // reconstruye los efectos si el componente existía pero fue detenido
        // al romperse antes.
        RiftInterior.Ensure(gameObject);

        // 2. La barra de vida. Si nunca se armó, se arma ahora; si existe, se
        //    reactiva. Faltaba justamente el primer caso.
        if (healthBarObj != null) healthBarObj.SetActive(true);
        else EnsureHealthBar();

        // 3. Las defensas del portal. Una Grieta viva contraataca; una revivida
        //    sin este componente se quedaba muda para siempre.
        if (GetComponent<RiftAttackController>() == null) gameObject.AddComponent<RiftAttackController>();

        // Vuelve a flotar: la sombra vuelve con ella. Si la Grieta arrancó
        // ya rota en este intento, Awake se la salteó, así que acá se arma
        // por primera vez en vez de solo reactivarse.
        if (groundShadowObj != null) groundShadowObj.SetActive(true);
        else EnsureGroundShadow();

        RoundManager roundManager = FindObjectOfType<RoundManager>();
        if (roundManager != null) roundManager.ResumeRounds();
    }

    protected override Sprite GetFallbackSprite()
    {
        return RiftSpriteFactory.DamageStates[0];
    }

    /// <summary>A diferencia de una Caja (que desaparece del todo), la
    /// grieta se queda en el mundo como cicatriz permanente — es un punto de
    /// spawn cerrado para siempre, no un drop efímero. Que WaveManager la
    /// siga "viendo" (inactiva para elegir vía IsAlive, pero presente en el
    /// array) es justo lo que evita quedarse con un hueco null a mitad de
    /// partida.</summary>
    protected override void OnBroken()
    {
        IsResolutionPending = true;
        ClearInteriorEffects();
        HideHealthBar();

        // Ya no flota: pierde la sombra junto con las partículas y la
        // electricidad.
        if (groundShadowObj != null) groundShadowObj.SetActive(false);

        StartCoroutine(ShatterRoutine());
    }

    /// <summary>La Grieta revienta en pedazos rojos y DESAPARECE.
    ///
    /// ANTES SE QUEDABA COMO CICATRIZ Y SE VEIA MAL. La idea era buena —un
    /// portal cerrado para siempre, la marca de lo que pasó ahí— pero en
    /// pantalla era un dibujo apagado en el medio de la sala que no hacía nada,
    /// y que el jugador leía como un objeto que todavía le faltaba. Terminaba
    /// explicando menos que nada.
    ///
    /// Reventando, la información llega mejor y de una sola vez: lo que estaba
    /// ahí se destruyó y el lugar quedó libre. Es además el único momento de
    /// recompensa del enfrentamiento entero, y antes no tenía ninguno.
    ///
    /// EL OBJETO NO SE DESTRUYE, SOLO SE DEJA DE VER. `WaveManager` lo sigue
    /// teniendo en su array y lo descarta por `IsAlive`; destruirlo de verdad
    /// le dejaría un hueco null a mitad de partida. Lo mismo vale para el
    /// candado de la puerta, que sigue preguntándole a esta Grieta si está
    /// abierta.</summary>
    private System.Collections.IEnumerator ShatterRoutine()
    {
        Vector2 center = transform.position;

        // TRES ESTALLIDOS Y NO UNO. Una sola explosión se ve como un fogonazo;
        // encadenada, se ve como algo que se parte, aguanta un instante y
        // termina de romperse. Cada tanda sale más abierta y más rápida que la
        // anterior.
        for (int i = 0; i < 3; i++)
        {
            float t = i / 2f;

            ArrowFx.Burst(center, 26 + i * 10, voidParticleColor,
                0.17f, 0.55f + t * 0.9f, 0.5f + t * 0.35f);

            // Y una tanda de rojo bien saturado encima, que es lo que le da el
            // color de la rotura: el violeta de la Grieta cuenta de qué era, el
            // rojo cuenta que se rompió.
            ArrowFx.Burst(center, 20 + i * 8, new Color(1f, 0.2f, 0.12f),
                0.15f, 0.6f + t, 0.45f + t * 0.3f);

            // El cuerpo se encoge entre estallido y estallido: colapsa sobre sí
            // mismo mientras escupe pedazos, en vez de quedarse entero hasta
            // desaparecer de golpe.
            transform.localScale *= 0.72f;

            yield return new WaitForSeconds(0.09f);
        }

        if (spriteRenderer != null) spriteRenderer.enabled = false;
        IsResolutionPending = false;
    }

    protected override void HandleAlreadyBroken()
    {
        startedBroken = true;
        IsResolutionPending = false;
        ClearInteriorEffects();

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        // SIN EXPLOSION: esta ya estaba rota antes de que el jugador llegara
        // (recargó la escena, o volvió a un piso que ya había limpiado).
        // Reventarla acá sería festejar algo que no acaba de pasar, y encima le
        // escupiría partículas en la cara al entrar a la sala.
        if (spriteRenderer != null) spriteRenderer.enabled = false;
        if (groundShadowObj != null) groundShadowObj.SetActive(false);

        HideHealthBar();
    }

    private void ClearInteriorEffects()
    {
        RiftInterior interior = GetComponent<RiftInterior>();
        if (interior != null) interior.StopAndClear();

        // La búsqueda raíz incluye hijos visuales separados y además cubre
        // pares de ojos que ya no estén en la lista interna del animador.
        RiftEyes[] childEyes = GetComponentsInChildren<RiftEyes>(true);
        for (int i = 0; i < childEyes.Length; i++)
        {
            if (childEyes[i] != null) childEyes[i].RemoveImmediately();
        }
    }

    private void HideHealthBar()
    {
        if (healthBarObj != null) healthBarObj.SetActive(false);
    }

    // `ShowFinalSprite` se fue con la cicatriz: ponía el último sprite de daño
    // para dejar la Grieta rota dibujada en el mapa. Ahora una Grieta rota no
    // se dibuja — revienta y desaparece (ver `ShatterRoutine`), así que no hay
    // ningún sprite final que mostrar.
}
