using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// A pesar del nombre (quedó así por historia, cambiarlo tocaría ~20
/// archivos que hacen `GetComponent&lt;GoblinAI&gt;()` para reconocer "esto es
/// un enemigo" — ver Arrow.cs, todas las habilidades de área, VortexEffect,
/// WaveManager, etc.), este script representa a CUALQUIER enemigo terrestre
/// cuerpo a cuerpo del juego, no solo al Goblin — la Serpiente (2do tipo de
/// enemigo) es este MISMO script con un Prefab distinto: sin Animator (usa
/// `ProceduralSpriteAnimator` en su lugar, ver `PlayAnim`/`SetAnimSpeed`),
/// `Applies Poison On Hit` tildado, y su propio `Attack Source Name`. Todo
/// lo demás (pathfinding, targeting, barricadas, drops) se comparte tal
/// cual entre los dos, sin duplicar nada.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Health))]
[RequireComponent(typeof(SpriteRenderer))]
public class GoblinAI : MonoBehaviour, IEnemyStatOverride, IKnockbackable, IFreezable,
    IVortexSuckable
{
    [SerializeField] private float moveSpeed = 1.5f;
    [SerializeField] private float attackRange = 0.6f;
    [SerializeField] private float attackCooldown = 1f;
    [SerializeField] private int minAttackDamage = 1;
    [SerializeField] private int maxAttackDamage = 2;

    // Ajuste local para cuerpos cuerpo a cuerpo pequeños. La mayoría usa 1;
    // algunas criaturas necesitan acercarse más antes de que su golpe alcance.
    private float meleeAttackRangeMultiplier = 1f;

    [SerializeField] private Tilemap wallsTilemap;
    [SerializeField] private Tilemap objectsTilemap;
    [SerializeField] private Tilemap holesTilemap;
    [SerializeField] private float pathRecalcInterval = 0.4f;
    [Tooltip("Si no se encontró NINGÚN camino hacia el objetivo (quedó sellado, ej. adentro de una pared), cuánto se espera antes de volver a intentar — bien más alto que Path Recalc Interval a propósito: reintentar una búsqueda completa cada rato es cara, y con varios goblins detrás del mismo objetivo sellado al mismo tiempo, reintentarla tan seguido como un camino normal podía sentirse como que el juego se trababa un momento.")]
    [SerializeField] private float failedPathRetryDelay = 2f;
    [SerializeField] private float waypointReachedDistance = 0.15f;

    [Header("Barricadas — decisión de rodear vs romper")]
    [Tooltip("Compara el camino directo (como si la barrera no estuviera) contra el de rodearla de verdad — si rodear cuesta más de esta cantidad de VECES el camino directo, conviene más romperla. Ej: con 2.5, un rodeo de hasta 2.5x el camino directo se toma; más largo que eso, ataca. Sin ninguna ruta real (sellado del todo), siempre ataca sin importar este número.")]
    [SerializeField] private float barricadeDetourCostMultiplier = 2.5f;
    [Tooltip("Rango de ataque especial contra una barrera — un poco más largo que Attack Range normal para que el goblin le pegue parado en la celda de al lado, sin tener que encimarse a su collider sólido.")]
    [SerializeField] private float barricadeAttackRange = 1.1f;
    [Tooltip("Prefiere rodear los pinchos si hay otro camino. Puede cruzarlos si bloquean la única ruta.")]
    [SerializeField] private bool avoidsSpikeTraps = false;

    [Header("Ronda de Asalto — cómo vienen de \"enojados\" los enemigos de esa ronda")]
    [SerializeField] private float assaultMoveSpeedMultiplier = 1.5f;
    [SerializeField] private float assaultDamageMultiplier = 2f;
    [SerializeField] private Color assaultTint = new Color(1f, 0.42f, 0.38f);

    [Header("Esquive de flechas — pensado para el VAMPIRO; dejalo destildado en el resto de los enemigos")]
    [Tooltip("Tildado, este enemigo hace un quite lateral rápido cuando el jugador lo está apuntando CON la flecha cargándose.")]
    [SerializeField] private bool canDodgeArrows = false;
    [SerializeField] private float dodgeSpeed = 6.5f;
    [SerializeField] private float dodgeDuration = 0.22f;
    [Tooltip("Cuánto tiene que esperar entre un quite y el siguiente — es lo que evita que se vuelva inesquivable.")]
    [SerializeField] private float dodgeCooldown = 2.4f;
    [Tooltip("Qué tan alineada tiene que estar la puntería del jugador con este enemigo para que cuente como \"me está apuntando\". 1 = exacto; 0.85 ≈ 32° de tolerancia.")]
    [SerializeField] [Range(0f, 1f)] private float dodgeAimDot = 0.85f;
    [Tooltip("Probabilidad POR SEGUNDO de arrancar el quite mientras lo apuntan y cargan. A propósito NO es certeza: el momento exacto se sortea, así que a veces el quite cae justo cuando sale la flecha y la esquiva, y a veces salta demasiado pronto o tarde y se la come.")]
    [SerializeField] private float dodgeChancePerSecond = 2.2f;
    [Tooltip("Más lejos que esto ni se molesta en esquivar.")]
    [SerializeField] private float dodgeMaxDistance = 9f;

    [Header("Aggro (al recibir daño, te persigue a la fuerza un rato)")]
    [SerializeField] private float aggroDuration = 5f;

    [Header("Anti-atascamiento (recentrar y recalcular ruta)")]
    [SerializeField] private float stuckCheckInterval = 0.5f;
    [SerializeField] private float stuckDistanceThreshold = 0.1f;
    [SerializeField] private float unstuckNudgeDuration = 0.25f;

    [Header("Cuerpo que choca vs. zona que recibe flechas")]
    [Tooltip("Radio MAXIMO, en unidades de mundo, del cuerpo con el que este enemigo choca contra paredes, cajas y barricadas.\n\nUna celda del Tilemap mide 1, asi que un cuerpo de mas de 0.5 de radio YA NO ENTRA en un pasillo de un solo tile: se queda trabado en la boca empujando contra las dos paredes a la vez, y ni el empujon al azar de Anti-atascamiento ni el pathfinding pueden hacer nada, porque el problema no es por donde va sino cuanto mide.\n\nUn goblin normal tiene 0.32 y pasa holgado. Los 3 jefes de Grieta se agrandan x1.6/x1.8/x2 (ver SpawnPointObjective.lastStandSizeMultiplier) y terminaban con 0.51, 0.58 y 0.64: LOS TRES MAS ANCHOS QUE EL PASILLO. 0.36 les deja el mismo margen que a un goblin normal.\n\nEs un TECHO, no un valor: al que ya entra no se le toca nada.")]
    [SerializeField] private float gridBodyRadiusCap = 0.36f;

    [Tooltip("Donde queda ese cuerpo dentro del dibujo, en unidades del sprite (el sprite mide 1x1, el pivote esta en el centro). Negativo = mas abajo.\n\n-0.08 lo baja a las PIERNAS. En un juego de vista cenital lo que choca contra una pared es lo que pisa el piso, no el torso: con el cuerpo a la altura de las piernas, un jefe puede tener la cabeza y los hombros por encima del borde de una pared sin que eso lo frene, que es exactamente como se lee en pantalla.")]
    [SerializeField] private float gridBodyCenterOnSprite = -0.08f;

    [Tooltip("Tamanio de la ZONA DE DANIO (lo que las flechas tienen que poder acertar), en unidades del sprite. Solo se crea cuando el cuerpo tuvo que achicarse por el techo de arriba: mientras el cuerpo alcance para cubrir el dibujo, el collider de siempre hace las dos cosas y no se agrega nada.\n\nSALE DE MEDIR EL DIBUJO: dentro del cuadro de 32x32 el goblin ocupa 10 px de ancho por 15 de alto (0.31 x 0.47). 0.33 x 0.48 es eso con unos pixeles de sobra, asi que la flecha pega donde se ve el bicho y no en el aire de al lado.")]
    [SerializeField] private Vector2 hurtboxSizeOnSprite = new Vector2(0.33f, 0.48f);

    [Tooltip("Centro de esa zona de danio dentro del sprite. El dibujo no esta centrado en el cuadro: le sobra aire abajo, asi que la caja va un poco mas arriba del pivote.")]
    [SerializeField] private Vector2 hurtboxCenterOnSprite = new Vector2(0f, 0.047f);

    [Header("Separación entre goblins (evita que se amontonen, no toca la colisión)")]
    [SerializeField] private float separationRadius = 0.5f;
    [SerializeField] private float separationWeight = 0.6f;

    [Header("Recompensa - Monedas")]
    [SerializeField] private CoinPickup coinPickupPrefab;
    [Tooltip("Probabilidad de que este kill suelte moneda SIQUIERA — antes era siempre 100% y solo variaba la cantidad (Min/Max Coin Drop). No afecta a cofres/cajas, que tienen su propio sistema de loot aparte (LootDropperBase.DropCoins).")]
    [SerializeField] [Range(0f, 1f)] private float coinDropChance = 0.45f;
    [SerializeField] private int coinValue = 1;
    [SerializeField] private int minCoinDrop = 1;
    [SerializeField] private int maxCoinDrop = 5;

    [Header("Recompensa - Flechas")]
    [SerializeField] private ArrowPickup arrowPickupPrefab;
    [SerializeField] [Range(0f, 1f)] private float arrowDropChance = 0.595f;
    [SerializeField] private int minArrowDrop = 1;
    [SerializeField] private int maxArrowDrop = 4;

    [Header("Recompensa - Flechas especiales (solo dropean si ya las desbloqueaste en la tienda)")]
    [Tooltip("Multiplicador BASE sobre la chance de flecha normal — de acá salen todas las especiales antes de sus propios ajustes de abajo (Veneno más, Explosiva/Vórtice menos).")]
    [SerializeField] [Range(0f, 1f)] private float specialArrowDropChanceMultiplier = 0.084f;
    [SerializeField] private float poisonDropChanceBonusMultiplier = 0.91f;
    [Tooltip("La Explosiva ya de por sí pega fuerte en área — sale bastante menos seguido que el resto de las especiales.")]
    [SerializeField] private float explosiveDropChanceMultiplier = 0.35f;
    [Tooltip("La de Vórtice mata instantáneo y arrastra en área a todo alrededor — la más fuerte de todas, así que es la más escasa.")]
    [SerializeField] private float vortexDropChanceMultiplier = 0.21f;
    [Tooltip("Multiplicador exclusivo de la Flecha de Luz sobre la probabilidad de flecha especial. Se mantiene rara porque convierte enemigos en aliados, pero esta ligeramente por encima del valor anterior para que aparezca con menos demora.")]
    [SerializeField] private float lightDropChanceMultiplier = 0.22f;

    [Header("Vórtice — si sobrevivió parado en una pared/hueco de tileset, cuánto tiempo de gracia tiene para volver caminando a piso jugable antes de que su collider vuelva a ser sólido a la fuerza")]
    [SerializeField] private float vortexReturnToFloorMaxDuration = 2.5f;

    [Header("Habilidad especial \"Trampas al Morir\" (pasiva del jugador) — solo dropea si ya está desbloqueada")]
    [Tooltip("Prefabs de trampa entre los que se elige uno al azar cada vez que toca soltar una — por ahora solo la de Pinchos, pero dejá el array así (en vez de un campo suelto) para poder sumar más tipos después sin tocar código.")]
    [SerializeField] private GameObject[] deathTrapPrefabs;
    [SerializeField] [Range(0f, 1f)] private float deathTrapDropChance = 0.084f;
    [Tooltip("Radio alrededor de donde murió el goblin en el que se busca dónde cae la trampa — el punto elegido se encaja solo al centro de la celda caminable más cercana (nunca queda en una pared o en un hueco).")]
    [SerializeField] private float deathTrapScatterRadius = 1.2f;
    [SerializeField] private float deathTrapFallHeight = 2.5f;
    [SerializeField] private float deathTrapFallDuration = 0.4f;
    [SerializeField] private Color deathTrapDustColor = new Color(0.5f, 0.42f, 0.32f);
    [Tooltip("Z al que se instancia la trampa — a propósito NO se usa el Z que trae el Prefab de la trampa (puede venir con cualquier cosa según cómo se haya guardado) ni el de este goblin. -1 es el mismo Z que usan las trampas de Pinchos puestas a mano en el nivel.")]
    [SerializeField] private float deathTrapSpawnZ = -1f;

    [Header("Mejora propia \"Trampas al Morir\" en la Tienda de Habilidades (tope 5, un solo botón) — Death Trap Drop Chance/Element 0 de arriba son el nivel 0 (sin comprar); estos arrays son los niveles 1 a 5")]
    [Tooltip("Drop Chance en cada nivel comprado (Element 0 = nivel 1, ... Element 4 = nivel 5) — reemplaza a Death Trap Drop Chance de arriba apenas se compra el primer nivel.")]
    [SerializeField] private float[] deathTrapDropChanceByLevel = { 0.14f, 0.196f, 0.252f, 0.315f, 0.42f };
    [Tooltip("Cuántas rondas dura la trampa como máximo en cada nivel (sin comprar ninguno, siempre 1 — ver DeathTrapLifetime).")]
    [SerializeField] private int[] deathTrapLifetimeRoundsByLevel = { 1, 2, 2, 3, 3 };
    [Tooltip("En el nivel 5 (máximo), cada vez que toca soltar suelta esta cantidad de trampas en vez de una sola, separadas entre sí para no encimarse (ver Death Trap Multi Drop Min Separation).")]
    [SerializeField] private int deathTrapMultiDropCountAtMaxLevel = 2;
    [SerializeField] private float deathTrapMultiDropMinSeparation = 0.8f;

    [Header("Cajas que sueltan los enemigos al morir (misma vida que el enemigo que la suelta, y cae/se encaja a la grilla igual que las trampas de arriba)")]
    [Tooltip("Prefabs de caja entre los que se elige uno al azar cada vez que toca soltar una — array (en vez de un campo suelto) por si algún día hay más de un tipo. Tienen que ser una Prefab Variant de BreakableCrate con \"Is Ephemeral Runtime Drop\" tildado (ver BreakableLootObjectBase) — si no, la primera que rompas deja invisibles a todas las próximas que sueltan los demás goblins.")]
    [SerializeField] private BreakableCrate[] crateDropPrefabs;
    [Tooltip("EXAGERADO a propósito para poder probar de una — bajalo a algo como 0.06-0.1 cuando confirmes que anda bien.")]
    [SerializeField] [Range(0f, 1f)] private float crateDropChance = 0.63f;
    [SerializeField] private float crateScatterRadius = 1.2f;
    [SerializeField] private float crateFallHeight = 2.5f;
    [SerializeField] private float crateFallDuration = 0.4f;
    [SerializeField] private Color crateDustColor = new Color(0.6f, 0.45f, 0.3f);
    [Tooltip("Mismo criterio que Death Trap Spawn Z de arriba — Z fijo, no el que traiga el Prefab.")]
    [SerializeField] private float crateSpawnZ = -1f;

    [Header("Identidad (para el texto de \"Cómo perdiste\" y el feedback de golpe — cambialo en el Prefab de cada tipo de enemigo)")]
    [SerializeField] private string attackSourceName = "Goblin";

    /// <summary>Público para que otros sistemas (ver `ThornsAuraAbility`)
    /// puedan reconocer "esto fue un golpe cuerpo a cuerpo de ESTE
    /// GoblinAI" sin tener que hardcodear el nombre de un solo tipo de
    /// enemigo — cada Prefab (Goblin, Serpiente, Rata, los que se sumen)
    /// tiene el suyo propio.</summary>
    public string AttackSourceName => attackSourceName;

    [Header("Ataque envenenado (para la Serpiente — dejalo destildado para un enemigo que pega \"seco\", como el Goblin normal)")]
    [Tooltip("Si está tildado, cada golpe directo al JUGADOR (no aplica a Centro de Energía ni Barricadas, envenenarlas no tiene sentido) además lo deja envenenado. El daño del veneno es EXACTAMENTE el mismo que se tiró para el golpe directo (Min/Max Attack Damage, ya escalado por ronda vía el RoundConfig de siempre) — no se vuelve a tirar aparte.")]
    /// <summary>Si su golpe cuerpo a cuerpo además PRENDE FUEGO.
    ///
    /// Es el gemelo exacto de `appliesPoisonOnHit`, y está escrito así a
    /// propósito: la Araña de Lava necesitaba quemar al golpear, y el juego ya
    /// tenía resuelto "este enemigo deja un efecto al pegar" para el veneno.
    /// Inventar un camino nuevo al lado del que ya existe habría dejado dos
    /// formas de hacer lo mismo, que es como terminan apareciendo enemigos a
    /// los que un arreglo les llega y al otro no.
    ///
    /// SOLO AL JUGADOR, igual que el veneno. No es una limitación técnica: que
    /// un enemigo pueda prender fuego al Centro de Energía desde su golpe
    /// normal sería una mecánica nueva, y ésta no es la línea donde eso se
    /// decide.
    ///
    /// LOS LIMITES SON LOS DEL COMBATE QUE YA HABIA: se aplica una vez por
    /// golpe, así que el cooldown es el de atacar. No hace falta ninguno
    /// propio, y agregarle uno sería un segundo reloj que podría desincronizar
    /// del primero.</summary>
    [SerializeField] private bool appliesBurnOnHit = false;
    [SerializeField] private float burnTickInterval = 0.8f;
    [SerializeField] private float burnDuration = 2.6f;

    /// <summary>Lo prende desde afuera (ver `SpiderSpawner.Dress`). Hace falta
    /// porque la Araña no es un Prefab propio: se viste en runtime clonando al
    /// Goblin Espada, así que no hay dónde tildar la casilla.</summary>
    public void EnableBurnOnHit(float tickInterval, float duration)
    {
        appliesBurnOnHit = true;
        burnTickInterval = Mathf.Max(0.1f, tickInterval);
        burnDuration = Mathf.Max(0.1f, duration);
    }

    [SerializeField] private bool appliesPoisonOnHit = false;
    [Tooltip("Cada cuántos segundos pega un tic de veneno.")]
    [SerializeField] private float poisonTickInterval = 3f;
    [Tooltip("Cuánto dura envenenado en total — con Tick Interval=3 y Duration=10, entran exactamente 3 tics (a los 3s, 6s y 9s).")]
    [SerializeField] private float poisonDuration = 10f;
    [SerializeField] private Color poisonParticleColor = new Color(0.3f, 0.9f, 0.3f);

    [Header("Ataque a distancia (para el Vampiro — dejalo destildado para un enemigo cuerpo a cuerpo como el Goblin/Serpiente/Rata)")]
    [Tooltip("Tildado, el ataque directo (cuando Attack Range da alcance) dispara un proyectil en vez de pegar de una — pensado para usarse junto con un Attack Range grande, así el enemigo se queda tirando desde lejos en vez de acercarse a pegar. Min/Max Attack Damage y Attack Cooldown de arriba se siguen usando igual (el daño lo tira el proyectil al pegarle al jugador, no un golpe directo acá).")]
    [SerializeField] private bool isRangedAttacker = false;
    [SerializeField] private float projectileSpeed = 6f;
    [SerializeField] private float projectileHitRadius = 0.25f;
    [SerializeField] private float projectileLifetime = 3f;
    [SerializeField] private Sprite projectileSprite;
    [SerializeField] private float projectileScale = 0.3f;
    [SerializeField] private Color projectileColor = new Color(0.75f, 0.15f, 0.2f);
    [SerializeField] private float projectileSpinDegreesPerSecond = 300f;
    [Tooltip("Antes de disparar, se traza una línea recta hasta el objetivo contra esta capa — si hay una pared/obstáculo en el medio, no dispara (evita tirar \"a través\" de una pared). Capa 8 = Obstacles, la misma que ya usan el Aura de Espinas y el Vampiro Acompañante.")]
    [SerializeField] private LayerMask projectileObstacleLayerMask = 1 << 8;
    [Tooltip("Si el objetivo se le acerca más que esto, en vez de quedarse plantado disparando retrocede alejándose (y sigue disparando mientras retrocede, si el cooldown ya dio) — así no se deja golpear cuerpo a cuerpo. 0 = nunca retrocede, se queda plantado como cualquier atacante cuerpo a cuerpo. Si hay una pared justo detrás y no puede seguir alejándose, se queda quieto sin más (no se las ingenia para bordear).")]
    [SerializeField] private float retreatDistance = 0f;
    [Tooltip("Tildalo para un enemigo que \"flota\" en vez de caminar (ej. el Vampiro) — además de no congelar la animación al plantarse a atacar (ver más abajo), hace que se mueva solo de a poquito en el lugar (arriba/abajo + un lateral, con fase al azar para que dos no queden sincronizados) en vez de quedarse una estatua perfectamente quieta.")]
    [SerializeField] private bool animateWhileStationary = false;
    [SerializeField] private float hoverVerticalAmplitude = 0.08f;
    [SerializeField] private float hoverVerticalSpeed = 2.2f;
    [SerializeField] private float hoverHorizontalAmplitude = 0.05f;
    [SerializeField] private float hoverHorizontalSpeed = 1.5f;

    [Header("Sombra en el piso — mismo estilo que la del jugador (óvalo sólido pixeleado, sin degradado): apagada por defecto, se prende por Prefab (Goblin/Goblin de Fuego/Goblin Espada, que son \"altos\" y si no parecen pegados al piso, y el Vampiro para que se note que vuela separado del suelo — Rata/Serpiente/Tortuga se quedan sin ella, ya se ven pegados al piso de por sí)")]
    [SerializeField] private bool hasGroundShadow = false;
    [Tooltip("En unidades LOCALES — Goblin/Goblin de Fuego/Goblin Espada tienen escala 2 en sus Prefabs, así que el ancho REAL es esto × 2. Con 0.26 la sombra mide 0.52 de ancho real, aproximadamente la mitad del cuerpo del goblin (que ocupa ~1.0-1.2 unidades reales) — una sombra a los pies, no una alfombra debajo de todo el cuerpo. Venía de 0.42 (0.84 real), que se veía casi tan ancha como el propio enemigo.")]
    [SerializeField] private float groundShadowWidth = 0.26f;
    [SerializeField] private float groundShadowHeight = 0.11f;
    [Tooltip("En unidades LOCALES — Goblin/Goblin de Fuego/Goblin Espada tienen escala 2 en sus Prefabs, así que el offset real en pantalla es el DOBLE de este número. 0.11 es a propósito el mismo valor que ya usa la sombra de verdad del jugador (\"Shadow\" bajo Player en la escena, también con escala 2) — antes esto estaba en 0.22 sin tener en cuenta la escala del Prefab, y salía el doble de abajo de lo que debía. En un enemigo que camina alcanza con eso (apenas separarla de los pies); en uno que vuela (Vampiro, escala 0.7 — bien distinta) conviene bastante más, para que se note la altura — mismo truco que la sombra del Centro de Energía.")]
    [SerializeField] private float groundShadowYOffset = 0.11f;
    [SerializeField] private Color groundShadowColor = new Color(0f, 0f, 0f, 0.55f);

    [Header("Proyectil explosivo (para el Goblin de Fuego — mismo mecanismo que la Flecha Explosiva del jugador: daño/empujón caen con la distancia, y a quien sobreviva le queda prendido fuego)")]
    [SerializeField] private bool projectileIsExplosive = false;
    [SerializeField] private float explosionRadius = 2.6f;
    [SerializeField] [Range(0f, 1f)] private float explosionMinDamageFraction = 0.4f;
    [SerializeField] private float explosionKnockbackForce = 14f;
    [SerializeField] private float explosionKnockbackDuration = 0.3f;
    [SerializeField] private Color explosionParticleColor = new Color(1f, 0.85f, 0.3f);
    [SerializeField] private int fireTickDamageMin = 1;
    [SerializeField] private int fireTickDamageMax = 3;
    [SerializeField] private float fireTickInterval = 0.9f;
    [SerializeField] private float fireDuration = 3f;
    [SerializeField] private float fireSpreadRadius = 2f;
    [SerializeField] private float fireSpreadCheckInterval = 1f;

    [Header("Barra de vida flotante (mismo look que la del Goblin real — fill rojo-naranja semitransparente que se achica con la vida)")]
    [Tooltip("Si el Prefab YA trae su propia barra armada a mano (ver GoblinBarFill dentro de Goblin.prefab), esto no hace nada — se detecta sola y no se duplica. Pensado para enemigos nuevos (como la Serpiente) que todavía no tienen nada armado en el Editor: así salen con barra de vida de una, sin ningún paso extra ahí.")]
    [SerializeField] private bool autoCreateHealthBarIfMissing = true;
    [SerializeField] private Vector2 healthBarOffset = new Vector2(0f, 0.4f);
    [Tooltip("El Goblin real termina con una barra de 0.64x0.08 en tamaño de MUNDO (su Prefab la arma más chica, 0.32x0.04, pero su Transform raíz está escalado 2x, así que se ve el doble). Este enemigo puede no tener ese mismo 2x en su propio Transform (la Serpiente no lo tiene), así que estos valores ya están pensados en tamaño de mundo directamente, para que la barra se vea igual de gruesa que la del Goblin sin importar a qué escala esté el sprite.")]
    [SerializeField] private Vector2 healthBarSize = new Vector2(0.64f, 0.08f);
    [SerializeField] private Color healthBarColor = new Color(1f, 0.14515862f, 0f, 0.67058825f);

    [Header("Debug")]
    [SerializeField] private bool showDebugGizmos = false;

    private Rigidbody2D rb;
    private Health health;
    private bool enemyHealthMultiplierApplied;
    private bool difficultyScaleApplied;
    private DifficultyLevel difficultyScaleAppliedFor;
    private Animator animator;
    private IEnemyAnimator proceduralAnimator;
    private GoblinDeathSheetAnimator deathSheetAnimator;
    private SpriteRenderer spriteRenderer;
    private Collider2D col;

    /// <summary>Ver `FitBodyToGrid` — el collider aparte, en trigger y colgado
    /// de un hijo, con el que las flechas aciertan al bulto visible de un
    /// enemigo cuyo CUERPO tuvo que achicarse para poder pasar por un pasillo.
    /// Null en todos los enemigos que entran por su cuenta, que son casi
    /// todos.</summary>
    private BoxCollider2D hurtbox;
    private HitFeedback hitFeedback;

    private Targetable currentTarget;
    private Targetable mirageTarget;
    private float nextMirageSearchTime;
    private bool pursuingMirage;
    private Targetable playerTarget;

    /// <summary>Ver `GridCrowding` — en modo cuadricula cada perseguidor
    /// cuerpo a cuerpo camina a SU casilla alrededor del objetivo, no al
    /// objetivo, y ahi es donde se planta a pegar. Falso en modo libre, para
    /// los enemigos a distancia y cuando no quedo ninguna casilla.</summary>
    private bool hasApproachSlot;

    // ====================== EL BAILE EN LA MISMA LOSA ======================
    //
    // Reportado en el tutorial: un goblin "se quedo atorado caminando hacia
    // abajo y hacia arriba cuando player estaba por debajo y sin poder salir
    // de ese bucle, se quedaba en la misma losa del piso".
    //
    // EL MECANISMO. Ya en alcance de ataque, el goblin sigue caminando para
    // terminar de meterse en la casilla que le toca (ver `IsSettlingIntoSlot`:
    // existe para que el segundo que llega no frene encima del primero). Pero
    // ese acomodarse no tiene salida propia: mientras no llegue a
    // `approachStand` sigue diciendo que si, y el camino hacia esa casilla se
    // recalcula cada tanto.
    //
    // Si la casilla no se puede alcanzar —en el techo del tutorial hay bordes
    // y huecos, y el A* no siempre tiene por donde— el ciclo se cierra solo:
    // camina hacia la ranura, el camino se le acaba antes de llegar, se
    // detiene, se recalcula, vuelve a caminar. Arriba y abajo, en la misma
    // losa, para siempre.
    //
    // LA SALIDA ES SOLTAR LA RANURA. No hace falta adivinar por que no se
    // llega: alcanza con notar que no se avanza. Y soltarla no le cuesta nada
    // al goblin, porque para atacar ya esta donde tiene que estar — lo unico
    // que pierde es el acomodo, que es un lujo.

    /// <summary>Cuanto puede quedarse acomodandose sin moverse de su sitio
    /// antes de que se le de por imposible. Un acomodo de verdad es de una
    /// casilla y se resuelve en menos de medio segundo; esto le deja el
    /// doble.</summary>
    private const float SettleGiveUpSeconds = 1.2f;

    /// <summary>Cuanto tiene que haberse movido para que cuente como avance.
    /// Media casilla: el baile reportado pasa dentro de una.</summary>
    private const float SettleProgressDistance = 0.5f;

    private float settleStuckTimer;
    private Vector2 settleStuckOrigin;
    private bool settleStuckTracking;
    private Vector2 approachStand;
    private float aggroTimer;

    /// <summary>Cuanto dura la defensa propia de un aliado convertido.
    ///
    /// Pedido: "serian 3 segundos de defensa en caso de recibir golpe de
    /// otro enemigo, si pasa la defensa y ya no lo estan golpeando entonces
    /// si seguir a la siguiente prioridad".
    ///
    /// Cada golpe nuevo lo reinicia, asi que mientras le sigan pegando no
    /// suelta al agresor.</summary>
    private const float AllySelfDefenseSeconds = 3f;

    private Targetable selfDefenseTarget;
    private float selfDefenseTimer;
    private Vector2 spawnPoint;
    private bool isRetreating;
    // Durante la retirada, a cuál grieta/spawn está yendo AHORA — puede no
    // ser "spawnPoint" (el propio) si ese quedó sellado y se cambió a otro
    // disponible (ver RecomputeRetreatPath, prioridad 2).
    private Vector2 retreatDestination;
    private WaveManager waveManagerCache;
    [Tooltip("WaveManager.RetreatAll llama BeginRetreat de TODOS los enemigos activos en el mismo frame (al morir el jugador) — sin escalonar, con una ronda grande (30+ enemigos) eso son cientos de búsquedas de pathfinding (más todavía si hay Barricadas de por medio, ver RecomputeRetreatPath) apiladas en un solo frame, y el juego se trababa varios segundos justo al morir/explotar el centro. Cada goblin espera un tiempo al azar entre 0 y este número antes de calcular su ruta de verdad, repartiendo el costo en vez de pagarlo todo junto.")]
    [SerializeField] private float retreatStartDelayMax = 0.6f;
    private float retreatStartDelay;

    private List<Vector2> path;
    private int pathIndex;
    private float pathRecalcTimer;
    private Tilemap[] obstacleTilemaps;

    private float attackTimer;
    private string currentState = "";
    private string lastDirection = "Down";
    private Vector2 lastFacing = Vector2.down;

    /// <summary>Las pasadas de "me pegaron" y "pego", si este goblin las
    /// tiene (ver `GoblinReactionSheets`). Puede no estar: la mayoría de los
    /// enemigos sigue sin esas hojas, y entonces esto es `null` y nada
    /// cambia.</summary>
    private GoblinReactionSheets reactionSheets;

    /// <summary>Si está mirando hacia abajo, que es la única dirección para
    /// la que hay hojas dibujadas. Ver `GoblinReactionSheets`.</summary>
    private bool FacingDownForReaction => lastDirection == "Down";
    [Tooltip("Actívalo si los sprites de perfil de este prefab miran a la derecha de forma nativa. Los sprites antiguos miran a la izquierda.")]
    [SerializeField] private bool sideSpriteFacesRight;
    [Tooltip("Sincroniza los pasos con la distancia recorrida. Activado solo en los prefabs de goblin para que la animación no corra más rápido que su movimiento real.")]
    [SerializeField] private bool syncWalkAnimationToMovement;
    private bool isDead;
    private bool isAssaultMode;
    private bool lastPathFindFailed;
    private Targetable rangedPathTarget;
    private bool lastRangedLineBlocked;
    private bool rangedPathHasNoFiringPoint;

    // Barricada que este goblin decidió romper porque le tapa el camino y
    // rodearla sale muy caro (ver RecomputePathTowards) — su objetivo "de
    // verdad" (currentTarget) se mantiene intacto mientras tanto, así apenas
    // la rompe (o se abre una ruta más corta) vuelve a perseguirlo.
    /// <summary>Solo lo tiene la Rata (ver `RatAgility`). En cualquier otro
    /// enemigo queda en null y nada de esto corre.</summary>
    private RatAgility agility;

    private IPathBlocker attackBarricade;

    /// <summary>Si ahora mismo esta plantado rompiendo un bloqueador.
    ///
    /// EL CAST A MonoBehaviour NO ES ADORNO. `attackBarricade` paso a ser una
    /// interfaz (`IPathBlocker`) para que la Reja de Hierro reuse esta misma
    /// decision, y un `!= null` sobre una interfaz NO usa el null falso de
    /// Unity: un objeto ya destruido daria "no es null" y el goblin seguiria
    /// pegandole a algo que ya no existe. Comparando el MonoBehaviour si entra
    /// la sobrecarga de Unity.</summary>
    private bool HasBlockerTarget
    {
        get
        {
            MonoBehaviour behaviour = attackBarricade as MonoBehaviour;
            return behaviour != null && !attackBarricade.IsBroken && attackBarricade.IsPlaced;
        }
    }
    private Health attackBarricadeHealth;

    private void ClearAttackBlocker()
    {
        if (attackBarricade is BreakableCrate crate && crate != null)
            crate.ReleaseEnemyAttacker(this);

        attackBarricade = null;
        attackBarricadeHealth = null;
    }

    private bool TrySetAttackBlocker(IPathBlocker blocker)
    {
        ClearAttackBlocker();
        if (blocker == null) return false;

        if (blocker is BreakableCrate crate && !crate.TryClaimEnemyAttacker(this))
            return false;

        attackBarricade = blocker;
        attackBarricadeHealth = blocker.BlockerHealth;
        return true;
    }

    private Vector2 knockbackVelocity;
    private float knockbackTimer;
    private float pendingLootChanceMultiplier = 1f;

    /// <summary>El multiplicador de botin PERMANENTE de este enemigo, al que
    /// vuelve `pendingLootChanceMultiplier` despues de cada muerte.
    ///
    /// EXISTE PARA LOS SLIMES. `KillWithReducedLoot` ya sabia bajarle el botin
    /// a UNA muerte concreta —la del goblin que el Vortice arrastra— y se
    /// resetea sola, que es lo correcto para un caso puntual. Un slime no es un
    /// caso puntual: nace con su botin reducido y muere de cualquier cosa, asi
    /// que necesita que la reduccion viva en el cuerpo y no en la muerte. Ver
    /// `Slime.ApplyStatsForHealth`.</summary>
    private float baseLootChanceMultiplier = 1f;

    /// <summary>Le fija el botin permanente a este enemigo. 1 es lo normal.
    ///
    /// No pisa a `KillWithReducedLoot`: esa sigue mandando sobre la muerte que
    /// le toque, y despues el cuerpo vuelve a este valor.</summary>
    public void SetLootChanceMultiplier(float multiplier)
    {
        baseLootChanceMultiplier = Mathf.Clamp01(multiplier);
        pendingLootChanceMultiplier = baseLootChanceMultiplier;
    }
    private bool pendingSilentDeath;
    private bool pendingVortexLootBurst;
    private bool isVortexCaught;
    private bool colWasTriggerBeforeVortex;
    private bool isReturningToFloor;
    private float returnToFloorTimer;

    // Flote en el lugar (ver "Animate While Stationary") — "hoverAnchor" es
    // el punto alrededor del cual se mueve, capturado la primera vez que se
    // queda plantado; se invalida apenas vuelve a moverse de verdad (ver
    // MoveAlongPath) para que la próxima vez que se plante recapture un
    // punto nuevo, no siga orbitando uno viejo de kilómetros de distancia.
    private Vector2 hoverAnchor;
    private bool hasHoverAnchor;
    private float hoverPhase;

    // Congelamiento (lo aplica IceBlizzardAbility/las flechas de Hielo desde
    // afuera) — no hay nada que configurar acá en el Inspector, son puros
    // valores de estado que llegan por ApplyFreeze(). "freezeRampRemaining"
    // se lleva APARTE de "freezeTimer" (el total restante del efecto) a
    // propósito: si no, un segundo golpe mientras ya está congelándose (o ya
    // totalmente congelado) reseteaba los dos juntos, y el cálculo de
    // GetFreezeProgress volvía a arrancar la rampa desde cero — se veía como
    // que el segundo golpe "descongelaba" al enemigo un instante para volver
    // a animarlo congelándose. Ahora un golpe repetido solo estira
    // freezeTimer (cuánto le queda de efecto en total); freezeRampRemaining
    // sigue su curso normal, así que si ya estaba congelado, se queda
    // congelado sin más — solo dura más.
    private float freezeRampDuration;
    private float freezeHoldDuration;
    private float freezeTimer;
    private float freezeRampRemaining;

    // Ralentización externa de campos/estados — 1 = velocidad normal, más
    // chico = más lento. Cada sistema tiene su propia entrada: se usa el
    // factor más bajo y al salir de un campo solo se elimina esa fuente. Esto
    // evita que la nieve, el Centro y futuras trampas se cancelen entre sí.
    // Afecta movimiento, cadencia de ataque y velocidad de proyectiles.
    private float externalSlowFactor = 1f;
    private readonly Dictionary<int, float> externalSlowSources = new Dictionary<int, float>();
    private const int LegacySlowSource = 0;

    // Anti-"permastun" de la habilidad Golpe Congelante (ver
    // FreezeOnHitSystem) — con habilidades que pegan muchas veces por
    // segundo (Disparo Triple, Orbe Orbital, Rayo en cadena...), sin este
    // freno este mismo goblin podría re-tirar el dado de congelar en cada
    // uno de esos golpes y quedar congelado sin cortes. No tiene nada que
    // ver con freezeTimer/freezeRampRemaining de arriba (esos son el efecto
    // en sí, ya en curso); esto solo decide si TODAVÍA se le puede volver a
    // APLICAR un nuevo congelamiento por esta habilidad puntual.
    private float freezeOnHitCooldownTimer;

    private bool assaultBuffApplied;

    private int hitsWhileOnCenter;
    private int hitsWhileOnCenterLimit;

    [Header("Defensa de las Grietas")]
    [Tooltip("Que tan cerca de una Grieta tiene que estar un enemigo —o haber nacido— para sentirse su defensor. Generoso a proposito: los que salieron de ese portal cuentan aunque ya anden lejos.")]
    [SerializeField] private float riftDefenseRadius = 9f;
    [Tooltip("Que tan pegado a la Grieta tiene que estar un aliado convertido para que cuente como que la esta atacando. Chico: pasar cerca no es atacarla.")]
    [SerializeField] private float riftDefenseThreatRadius = 3.5f;
    [Tooltip("Cuantos segundos se queda comprometido con el aliado que eligio. Sin esto, apenas lo persigue dos pasos fuera del radio dejaria de verlo como amenaza, volveria, lo volveria a ver, y quedaria yendo y viniendo para siempre.")]
    [SerializeField] private float riftDefenseCommitSeconds = 4f;

    private Targetable riftDefenseTarget;
    private float riftDefenseTimer;

    [Header("Convertido en aliado por una Flecha de Luz")]
    [Tooltip("Por cuanto se multiplican la vida y el dano al convertirse en aliado.")]
    [SerializeField] private float allyStatMultiplier = 3f;
    [Tooltip("Por cuanto se multiplica la velocidad al convertirse en aliado.")]
    [SerializeField] private float allySpeedMultiplier = 2.2f;
    [Tooltip("Color de la barra de vida de un aliado convertido. Verde, que es como este juego dice \"esto esta de tu lado\" (el Centro de Energia usa azul cielo por lo mismo, y la jaula del gato rojo por lo contrario).")]
    [SerializeField] private Color allyHealthBarColor = new Color(0.35f, 0.9f, 0.4f);

    private bool isConvertedAlly;

    /// <summary>Si este enemigo cambio de bando. Lo miran los dos buscadores de
    /// `Targetable` para decidir de que lado ponerlo.</summary>
    public bool IsConvertedAlly => isConvertedAlly;

    // ====================== DE DONDE SALIO EL ALIADO ======================
    //
    // Hace falta porque la explosión púrpura del Esqueleto revierte "los
    // aliados que fueron convertidos por la flecha de Luz" y NO a los demás.
    // Sin esta marca habría que adivinarlo, y adivinarlo mal significa
    // volverle hostil al jugador un aliado que consiguió de otra forma.
    //
    // ES UNA MARCA, NO UNA LISTA DE CAUSAS: lo único que alguien necesita
    // saber hoy es si fue la Luz. El día que haya una segunda fuente que
    // importe, se vuelve un enum; hoy sería inventar una taxonomía para un
    // solo caso.
    private bool convertedByLight;

    public bool WasConvertedByLight => isConvertedAlly && convertedByLight;

    /// <summary>Convertir, dejando dicho que fue la Luz.</summary>
    public void ConvertToAllyByLight()
    {
        bool before = isConvertedAlly;

        ConvertToAlly();

        // Solo si la conversión PRENDIO: un jefe rebota (ver `ConvertToAlly`)
        // y marcarlo dejaría una procedencia de algo que no pasó.
        if (!before && isConvertedAlly) convertedByLight = true;
    }

    /// <summary>Lo devuelve al bando hostil.
    ///
    /// ====================== SOLO PARA DESHACER LA LUZ ======================
    ///
    /// Lo llama la explosión púrpura, y por eso empieza preguntando por la
    /// procedencia: revertir un aliado que no vino de la Luz sería quitarle al
    /// jugador algo que consiguió por otro camino.
    ///
    /// Y NO ES "convertir al revés": no le devuelve la vida ni le quita las
    /// estadísticas de aliado, porque eso lo volvería un enemigo nuevo con
    /// vida llena. Lo que hace es cambiarle el bando y limpiar lo que depende
    /// del bando — el objetivo y el camino que llevaba.</summary>
    public bool RevertLightConversion()
    {
        if (!WasConvertedByLight) return false;

        isConvertedAlly = false;
        selfDefenseTarget = null;
        selfDefenseTimer = 0f;
        convertedByLight = false;

        // Lo que dependía de ser aliado: a quién iba y por dónde.
        currentTarget = null;
        path = null;
        aggroTimer = 0f;

        return true;
    }

    /// <summary>True mientras le estan tocando la flauta (ver `CobraAbility`).
    ///
    /// DESDE LA PRIMERA NOTA YA ES DE LOS NUESTROS, y eso significa dos cosas a
    /// la vez: se queda quieta y nada del jugador le hace dano. Lo segundo es lo
    /// importante — un flechazo perdido a mitad del rito mataria a la serpiente
    /// que el jugador acaba de elegir, que es el peor final posible para algo
    /// que acaba de decidir. Los enemigos SI le pueden pegar: todavia no esta
    /// de este lado para ellos.</summary>
    public bool IsBeingTamed { get; private set; }

    /// <summary>La llama `CobraAbility` al soltar la primera nota.</summary>
    /// <summary>Hace que este enemigo suelte energia SI O SI al morir.
    ///
    /// HACE FALTA PARA EL TUTORIAL Y ERA UN BUG DE VERDAD. Un enemigo normal
    /// suelta moneda el 45% de las veces (`coinDropChance`), y eso esta bien en
    /// una partida — el loot es una sorpresa. Pero el tutorial le explica al
    /// jugador que es la energia JUSTO DESPUES de que recoja la primera, asi que
    /// con la probabilidad normal, mas de la mitad de las partidas empezaban con
    /// el tutorial esperando una moneda que nunca iba a existir.
    ///
    /// Una leccion no puede depender de una tirada de dados. Esto no cambia nada
    /// del juego: solo lo usan los tres enemigos del techo.</summary>
    public void GuaranteeLootDrop()
    {
        coinDropChance = 1f;

        // Y al menos dos monedas: una sola pila chiquita en un techo vacio se
        // puede pasar por alto, y el tutorial necesita que el jugador la VEA.
        minCoinDrop = Mathf.Max(minCoinDrop, 2);
    }

    public void BeginTaming()
    {
        if (IsBeingTamed) return;

        IsBeingTamed = true;
        movementSuppressed = true;
        currentTarget = null;
        path = null;

        ArrowFx.Burst(transform.position, 14, new Color(1f, 0.9f, 0.5f), 0.13f, 0.4f, 0.35f);
    }

    /// <summary>Lo convierte en aliado del jugador: curado al 100%, con vida y
    /// dano triples, velocidad a 2.2x, barra verde, y peleando contra todo enemigo —
    /// Grietas incluidas.
    ///
    /// QUE LO HACE DISTINTO DE MATARLO. Un enemigo muerto es una amenaza menos;
    /// uno convertido es una amenaza menos Y una unidad propia atacando al resto
    /// — y los enemigos que quedan ahora tienen que repartirse entre el jugador
    /// y el, asi que el jugador recibe menos presion de la que recibia. Por eso
    /// sus mejoras de vida y dano no son solo numeros generosos: hacen
    /// que convertir se sienta mejor que matar, que es de lo que se trata la
    /// Flecha de Luz.
    ///
    /// Es IRREVERSIBLE y no tiene duracion. Un aliado temporal obligaria al
    /// jugador a llevar la cuenta de cuanto le queda a cada uno, que es
    /// exactamente la clase de contabilidad que este juego evita.</summary>
    public void ConvertToAlly()
    {
        if (isConvertedAlly) return;

        // LOS JEFES NO SE CONVIERTEN, por lo mismo que las Grietas tampoco: son
        // el objetivo de la ronda, no una pieza del tablero. Un jefe con el
        // triple de estadisticas peleando de tu lado no es un premio, es
        // saltear la pelea — y encima el jefe es el que suelta la llave de su
        // Grieta al morir, asi que convertirlo dejaria esa llave del otro lado
        // de una puerta que no se abre nunca mas.
        //
        // Se pregunta por `LastStandBossIdentity` porque es lo que marca a un
        // jefe sin importar de que Prefab salio (lo pone
        // `SpawnPointObjective.SpawnLastStandDefender`): el reparto de los tres
        // jefes entre las tres Grietas se baraja por partida, asi que preguntar
        // por el Prefab no serviria de nada.
        if (GetComponent<LastStandBossIdentity>() != null)
        {
            ShowLightImmunity();
            return;
        }

        isConvertedAlly = true;

        // Sale del modo asalto si venia en el: ya no va a los Centros.
        isAssaultMode = false;

        // El aggro hacia el jugador se limpia y deja de aplicar (ver el bloque
        // de eleccion de objetivo): un aliado al que le pegan no se da vuelta
        // contra quien lo convirtio.
        aggroTimer = 0f;
        currentTarget = null;
        path = null;

        moveSpeed *= allySpeedMultiplier;
        minAttackDamage = Mathf.Max(1, Mathf.RoundToInt(minAttackDamage * allyStatMultiplier));
        maxAttackDamage = Mathf.Max(minAttackDamage, Mathf.RoundToInt(maxAttackDamage * allyStatMultiplier));

        // Si se convierte mientras el fuego temporal está activo, su base de
        // retorno también pasa a ser la de aliado; al extinguirse no se deben
        // borrar las mejoras permanentes que acaba de recibir.
        if (fireWalker && !fireWalkerHadBurningBuff)
        {
            fireWalkerPreviousMoveSpeed *= allySpeedMultiplier;
            fireWalkerPreviousMinDamage = Mathf.Max(1,
                Mathf.RoundToInt(fireWalkerPreviousMinDamage * allyStatMultiplier));
            fireWalkerPreviousMaxDamage = Mathf.Max(fireWalkerPreviousMinDamage,
                Mathf.RoundToInt(fireWalkerPreviousMaxDamage * allyStatMultiplier));
        }

        if (health != null)
        {
            health.SetMaxHealth(Mathf.Max(1, Mathf.RoundToInt(health.MaxHealth * allyStatMultiplier)));
            health.ReviveFull();
        }

        ApplyAllyHealthBarColor();

        // Y se le apagan los ojos rojos. El color de la barra ya decia que
        // cambio de bando; esto lo dice tambien en la cara, que es donde el
        // jugador mira cuando algo se le viene encima. Ver `AllyEyeRecolor`:
        // cambia el sprite por un gemelo, no tiñe el cuerpo ni repinta la
        // textura compartida de toda la especie.
        AllyEyeRecolor.Ensure(gameObject);

        // Ahora es un blanco valido para los enemigos (ver
        // `Targetable.FindNearest`): cambio de bando, asi que se lo pelean.
        Targetable.Ensure(gameObject);

        ArrowFx.Burst(transform.position, 30, new Color(1f, 0.92f, 0.5f), 0.2f, 0.6f, 0.7f);
        ArrowFx.Burst(transform.position, 16, new Color(0.4f, 1f, 0.5f), 0.16f, 0.5f, 0.6f);
    }

    /// <summary>El cartelito de que la Luz le reboto.
    ///
    /// HACE FALTA. La Flecha de Luz es la unica del juego que no hace daño, asi
    /// que un tiro de Luz contra un jefe, sin este aviso, no produce
    /// absolutamente nada en pantalla: ni un numero, ni un destello, ni una
    /// conversion. El jugador no concluye "los jefes son inmunes", concluye "la
    /// flecha fallo" — y la vuelve a probar. Una regla que no se puede ver no
    /// es una regla.</summary>
    private void ShowLightImmunity()
    {
        ArrowFx.Burst(transform.position, 18, new Color(1f, 0.95f, 0.7f), 0.12f, 0.35f, 0.5f);

        DamageNumber prefab = HitFeedback.FindSharedDamageNumberPrefab();
        if (prefab == null) return;

        DamageNumber number = Instantiate(prefab, transform.position + Vector3.up * 0.5f, Quaternion.identity);
        number.Setup("¡Inmune a la Luz!", new Color(1f, 0.95f, 0.7f), 1.1f, 0.42f);
    }

    private void ApplyAllyHealthBarColor()
    {
        foreach (WorldHealthBar bar in GetComponentsInChildren<WorldHealthBar>(true))
        {
            SpriteRenderer renderer = bar.GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.color = allyHealthBarColor;
        }
    }
    private PlayerAttack playerAttack;
    private float dodgeCooldownTimer;
    private float dodgeTimer;
    private Vector2 dodgeDirection;

    // Para habilidades de jefe que necesitan tomar control TOTAL del
    // movimiento (ver GoblinChargeAttack/BossTeleportDodge) — mientras esté
    // en true, el Update normal de acá ni se molesta en tocar rb.velocity,
    // pathfinding, aggro ni ataques: el componente externo es dueño
    // absoluto hasta que lo vuelva a poner en false. Mismo espíritu que
    // "isVortexCaught", pero genérico para cualquier habilidad futura en vez
    // de ser exclusivo del Vórtice.
    private bool movementSuppressed;

    private Vector2 stuckCheckPosition;
    private float stuckCheckTimer;
    private float unstuckRecoveryTimer;
    private Vector2 lastPhysicsPosition;
    private float actualMovementSpeed;

    /// <summary>Por debajo de esta fuerza, a un jefe no lo mueve nada. Ver
    /// `ApplyKnockback` para de donde sale el numero.</summary>
    private const float BossKnockbackThreshold = 10f;

    public void ApplyKnockback(Vector2 velocity, float duration)
    {
        // Mientras el Vórtice tiene atrapado a este goblin, tiene prioridad
        // total: cualquier otro empujón (Explosión, Viento, Meteoros...) se
        // ignora por completo, para que no lo saque del remolino a mitad de
        // camino. Ver EnterVortex/ReleaseFromVortex.
        if (isVortexCaught) return;

        // UN JEFE EN MEDIO DE SU ATAQUE NO SE MUEVE.
        //
        // Se veia mal y jugaba peor: los flechazos lo arrastraban de costado
        // mientras embestia, asi que la animacion contaba una cosa y el cuerpo
        // iba para otra. Y encima rompia la unica forma justa de esquivar la
        // embestida, que es leer hacia donde apunta — si el ataque termina a
        // tres celdas de donde se anuncio, leerlo no sirve de nada.
        //
        // Solo se le quita el EMPUJON. El dano sigue igual: pegarle durante su
        // ataque sigue valiendo exactamente lo mismo.
        GoblinChargeAttack charge = GetComponent<GoblinChargeAttack>();
        if (charge != null && charge.IsPerformingAbility) return;

        // Y UN JEFE ES PESADO SIEMPRE, no solo mientras ataca.
        //
        // Un cuerpo del tamanio de un jefe saliendo despedido de un flechazo se
        // lee como liviano, y eso le quita lo que lo hace un jefe: que avanza
        // igual, hagas lo que hagas. El dano no cambia — pegarle sigue valiendo
        // exactamente lo mismo, lo unico que no pasa es que se mueva.
        //
        // SE MIDE POR FUERZA Y NO POR QUIEN PEGO. Preguntar "fue una flecha
        // normal?" obligaria a que cada ataque del juego se presente al
        // empujar, y el dia que alguien agregue uno nuevo se va a olvidar. La
        // fuerza ya dice lo que hace falta saber: el flechazo normal empuja con
        // 7 y los meteoros con 6, mientras que la Explosion manda 14 y el Viento
        // 20. Con el corte en 10, lo cotidiano le rebota y lo que de verdad es
        // un golpe grande lo sigue moviendo — que es justo la diferencia que el
        // jugador tiene que poder sentir.
        if (velocity.magnitude < BossKnockbackThreshold
            && GetComponent<LastStandBossIdentity>() != null)
        {
            return;
        }

        knockbackVelocity = velocity;
        knockbackTimer = duration;

        // El empujón lo saca del punto donde estaba "flotando" (ver
        // HoverInPlace) — sin este reseteo, al terminar el empujón el hover
        // trataba de volver de un salto al ancla vieja (a veces lejísimos),
        // un teletransporte feo. Que retome el flote fresco desde donde cayó.
        hasHoverAnchor = false;
    }

    /// <summary>True mientras algún vórtice tiene atrapado a este goblin —
    /// lo consulta VortexEffect para no "robárselo" a otro vórtice si dos
    /// llegaran a superponerse (si no, el segundo guardaría como "tamaño
    /// original" el tamaño ya encogido por el primero, y el goblin quedaría
    /// chico para siempre en vez de recuperar su tamaño real).</summary>
    public bool IsVortexCaught => isVortexCaught;
    public bool IsReturningToFloor => isReturningToFloor;

    /// <summary>Uso exclusivo de VortexEffect: el remolino acaba de atrapar a
    /// este goblin. Mientras dure, el vórtice es DUEÑO ABSOLUTO de su
    /// posición (se la escribe con MoveWhileVortexCaught; ver el Update de
    /// más abajo, que corta en seco y no deja que nada más le toque la
    /// velocidad) y el goblin tiene prioridad total sobre todo lo demás: es
    /// invulnerable a cualquier otro daño (Health.Kill directo lo sigue
    /// matando sin problema, eso no pasa por acá), ningún ApplyKnockback de
    /// otro origen puede interrumpir el arrastre, y su collider pasa a ser
    /// trigger (atraviesa paredes y otros goblins en vez de quedar atorado
    /// contra ellos mientras lo arrastra el remolino).
    ///
    /// Ojo con `colWasTriggerBeforeVortex`: si el goblin venía de la gracia
    /// post-vórtice (isReturningToFloor) su collider YA era trigger, así que
    /// guardar ese valor como "el original" lo dejaría trigger para siempre.
    /// En ese caso el valor guardado de antes es el bueno y no se pisa.</summary>
    public void EnterVortex()
    {
        if (isVortexCaught) return;

        isVortexCaught = true;
        if (health != null) health.IsInvulnerable = true;

        // ====================== Y LE ROMPE EL HIELO ======================
        //
        // El encargo pide que los vortices se lleven tambien a los
        // congelados. En el codigo ya mandaba el vortice —su rama del Update
        // va antes que la del hielo, a proposito— pero el bicho se iba
        // girando con el tinte celeste puesto y la pose clavada, y eso se
        // lee como "el hielo sigue y el remolino no lo esta afectando".
        //
        // Se le corta el congelamiento al entrar. Un torbellino que te
        // arranca del piso te saca la escarcha: ademas de verse bien, deja
        // una sola cosa mandando sobre el cuerpo en vez de dos.
        freezeTimer = 0f;
        freezeRampRemaining = 0f;
        if (hitFeedback != null) hitFeedback.SetFreezeAmount(0f);

        if (col != null)
        {
            if (!isReturningToFloor) colWasTriggerBeforeVortex = col.isTrigger;
            col.isTrigger = true;
        }
        isReturningToFloor = false;

        // Que no quede nada del estado de movimiento anterior peleándole al
        // remolino: ni un knockback a medio terminar, ni un camino viejo.
        knockbackVelocity = Vector2.zero;
        knockbackTimer = 0f;
        path = null;
        if (rb != null) rb.velocity = Vector2.zero;
    }

    /// <summary>Uso exclusivo de VortexEffect: le escribe al goblin la
    /// posición exacta que le toca sobre la espiral, en vez de pasarle una
    /// velocidad para que la física la integre.
    ///
    /// Esto es a propósito y es el corazón del arreglo. Antes el vórtice le
    /// dejaba cargada una velocidad grande (`knockbackVelocity`) que la
    /// física seguía integrando por su cuenta: además de deformar la espiral
    /// (el error de Euler en una órbita empuja siempre hacia afuera), esa
    /// velocidad le seguía viva ~0.15s DESPUÉS de soltarlo, y lo mandaba
    /// disparado por la tangente. Escribiendo la posición y forzando la
    /// velocidad a cero en cada paso, no queda ninguna inercia guardada que
    /// lo pueda empujar al liberarlo.</summary>
    public void MoveWhileVortexCaught(Vector2 position)
    {
        if (!isVortexCaught) return;

        if (rb != null) rb.velocity = Vector2.zero;
        transform.position = new Vector3(position.x, position.y, transform.position.z);
    }

    /// <summary>El vórtice se apagó con este goblin todavía a medio tragar
    /// (ya no puede "escaparse" del radio a mitad de camino: la espiral es
    /// una trayectoria cerrada que siempre termina en el centro, así que esto
    /// solo pasa si algo destruye el vórtice antes de tiempo) — deja de ser
    /// invulnerable y vuelve a responder a empujones normales. El collider
    /// vuelve a ser sólido de
    /// una si quedó parado en piso caminable de siempre; si el remolino lo
    /// dejó adentro de una pared o un hueco de tileset (podía arrastrarlo por
    /// cualquier lado atravesando todo), en vez de "trabar" el collider sólido
    /// ahí mismo se le da unos segundos de gracia caminando de vuelta al piso
    /// jugable más cercano (ver UpdateReturnToFloor) antes de volverlo sólido.</summary>
    public void ReleaseFromVortex()
    {
        if (!isVortexCaught) return;

        isVortexCaught = false;
        if (health != null) health.IsInvulnerable = false;

        // Cortar TODA la inercia antes de devolverle el control a la IA. Sin
        // esto, un goblin liberado salía disparado: le quedaba cargada la
        // última velocidad del arrastre y la rama de knockback del Update se
        // la seguía aplicando durante lo que restara del temporizador.
        knockbackVelocity = Vector2.zero;
        knockbackTimer = 0f;
        path = null;
        if (rb != null) rb.velocity = Vector2.zero;

        bool onWalkableTile = GridPathfinder.IsWalkableWorld(transform.position, obstacleTilemaps);
        if (onWalkableTile)
        {
            if (col != null) col.isTrigger = colWasTriggerBeforeVortex;
        }
        else
        {
            isReturningToFloor = true;
            returnToFloorTimer = vortexReturnToFloorMaxDuration;
        }
    }

    /// <summary>Mientras dura la gracia post-Vórtice, el collider se queda en
    /// trigger (puede seguir atravesando paredes/huecos) y el goblin camina
    /// derecho hacia la celda caminable más cercana, ignorando pathfinding y
    /// objetivo normal — apenas pisa piso jugable (o se acaba el tiempo de
    /// gracia, tope de seguridad por si quedó en un rincón raro) se le
    /// devuelve el collider sólido de siempre y sigue con su IA normal.</summary>
    private void UpdateReturnToFloor()
    {
        returnToFloorTimer -= Time.deltaTime;

        Vector2 myPos = transform.position;
        if (GridPathfinder.IsWalkableWorld(myPos, obstacleTilemaps) || returnToFloorTimer <= 0f)
        {
            isReturningToFloor = false;
            if (col != null) col.isTrigger = colWasTriggerBeforeVortex;
            rb.velocity = Vector2.zero;
            path = null;
            return;
        }

        Vector2 target = GridPathfinder.FindNearestWalkable(myPos, obstacleTilemaps, 8);
        Vector2 dir = (target - myPos).sqrMagnitude > 0.0001f ? (target - myPos).normalized : Vector2.zero;
        rb.velocity = dir * moveSpeed;
        SetAnimSpeed(1f);
        UpdateAnimation(dir);
    }

    /// <summary>Mata al goblin al instante (sin importar cuánta vida le
    /// quede), igual que Health.Kill, pero además ajusta la chance de que
    /// suelte loot al morir — usado por el Vórtice para los goblins que
    /// arrastra hasta el centro, que sueltan MENOS que un kill normal (1 =
    /// chance normal sin cambios, 0 = nunca suelta nada). Si "silent" es
    /// true (el Vórtice lo usa siempre) se salta la animación de muerte y el
    /// cadáver de 1 segundo de siempre, porque el goblin ya llega encogido
    /// hasta casi nada — ver HandleDied, que es donde se aplica todo esto de
    /// verdad.</summary>
    /// <summary>Agranda o achica al enemigo entero: su dibujo, su golpe y su
    /// collider.
    ///
    /// LAS TRES COSAS JUNTAS O NINGUNA. Un enemigo que se ve el doble de grande
    /// pero pega y se deja golpear como uno chico es una mentira visual: el
    /// jugador aprende a leer el tamanio y el juego le miente. Por eso esto no
    /// es `transform.localScale` a secas.
    ///
    /// La usa el sorteo de tamanios de la Rata (ver `RatAgility`), que hace
    /// ratas mas grandes a medida que suben las rondas.</summary>
    public void ApplyBodyScale(float factor)
    {
        if (factor <= 0f) return;

        transform.localScale *= factor;

        minAttackDamage = Mathf.Max(1, Mathf.RoundToInt(minAttackDamage * factor));
        maxAttackDamage = Mathf.Max(minAttackDamage, Mathf.RoundToInt(maxAttackDamage * factor));

        // El collider NO escala solo con el transform si tiene su propia
        // medida — y aunque escalara, conviene decirlo: un bicho mas grande
        // tiene que ser mas facil de acertar, no igual de dificil.
        //
        // Pasa por `LocalBodyRadius` para que valga igual con el cuerpo
        // redondo de la rata y con el cuadrado del goblin.
        float grown = LocalBodyRadius;
        if (grown > 0f) SetLocalBodyRadius(grown * factor);

        // Misma razon que en `ApplyLastStandBuff`: una rata lo bastante grande
        // tendria el mismo problema de pasillo que tenian los 3 jefes.
        FitBodyToGrid();
    }

    public void KillWithReducedLoot(float lootChanceMultiplier, string sourceName, bool silent = false, bool violentLootBurst = false)
    {
        pendingLootChanceMultiplier = Mathf.Clamp01(lootChanceMultiplier);
        pendingSilentDeath = silent;
        pendingVortexLootBurst = violentLootBurst;

        // ====================== TIENE QUE ATRAVESAR LA INVULNERABILIDAD ======================
        //
        // Quien llama a esto es el Vortice cuando el bicho llega al centro, y
        // el Vortice le puso `IsInvulnerable = true` EL MISMO al atraparlo
        // (ver `EnterVortex`, que lo hace para que nada lo mate a mitad de la
        // espiral).
        //
        // Con `Kill(sourceName)` a secas —sin ignorar la invulnerabilidad— la
        // muerte se descartaba en silencio: `Health.Kill` corta al toque si
        // `IsInvulnerable`. El Vortice se tragaba al bicho, lo encogia, y
        // despues no lo mataba. Peor: lo sacaba igual de su lista, asi que
        // quedaba chiquito, quieto y para siempre invulnerable — el defecto
        // reportado con slimes y escarabajos.
        //
        // Es exactamente el caso para el que existe `ignoreInvulnerability`:
        // una muerte que es una REGLA (llegaste al centro del Vortice) y no
        // un golpe.
        if (health != null) health.Kill(sourceName, true);
    }

    /// <summary>El impacto directo de la Flecha de Vórtice conserva la muerte
    /// normal del enemigo, pero prepara su loot para salir disparado.</summary>
    public void KillFromVortexArrow()
    {
        pendingLootChanceMultiplier = baseLootChanceMultiplier;
        pendingSilentDeath = false;
        pendingVortexLootBurst = true;
        if (health != null) health.Kill("Vórtice");
    }

    private static void ApplyVortexLootBurst(PickupBase pickup)
    {
        if (pickup != null) pickup.SetViolentScatter(3.6f, 0.8f, 0.62f, 1.25f);
    }

    /// <summary>Habilidad "Ventisca Helada" y las flechas de Hielo: empieza
    /// la secuencia de congelamiento — camina cada vez más lento durante
    /// "rampDuration", se queda completamente inmóvil durante
    /// "holdDuration", y después vuelve a la normalidad solo. Si YA estaba
    /// congelándose (o ya totalmente congelado) cuando llega este nuevo
    /// golpe, NO reinicia la animación de congelamiento desde cero — la
    /// rampa sigue donde iba (si ya estaba a pleno, se queda a pleno) y
    /// este golpe solo estira cuánto le queda de efecto en total.</summary>
    public void ApplyFreeze(float rampDuration, float holdDuration)
    {
        rampDuration = Mathf.Max(0.01f, rampDuration);
        holdDuration = Mathf.Max(0f, holdDuration);

        bool alreadyAffected = freezeTimer > 0f;

        freezeRampDuration = rampDuration;
        freezeHoldDuration = holdDuration;
        if (!alreadyAffected) freezeRampRemaining = rampDuration;

        freezeTimer = Mathf.Max(freezeTimer, rampDuration + holdDuration);
    }

    /// <summary>Ver FreezeOnHitSystem — true si este goblin ya puede volver
    /// a ser elegido para el proc de Golpe Congelante (pasó el cooldown
    /// interno desde la última vez que le pegó).</summary>
    public bool CanReceiveFreezeOnHitProc()
    {
        return freezeOnHitCooldownTimer <= 0f;
    }

    public void StartFreezeOnHitCooldown(float duration)
    {
        freezeOnHitCooldownTimer = duration;
    }

    /// <summary>Actualiza el factor de una fuente concreta. El factor 1
    /// elimina solo esa fuente; 0.5 representa mitad de velocidad. Se puede
    /// refrescar cada frame o en intervalos, según el sistema que lo aplique.
    /// </summary>
    public void SetSlowFactor(Object source, float factor)
    {
        if (source == null) return;

        int sourceId = source.GetInstanceID();
        factor = Mathf.Clamp(factor, 0.05f, 1f);
        if (factor >= 0.9999f) externalSlowSources.Remove(sourceId);
        else externalSlowSources[sourceId] = factor;

        RecalculateExternalSlowFactor();
    }

    /// <summary>Quita una fuente cuando su efecto termina o su componente se
    /// desactiva.</summary>
    public void ClearSlowFactor(Object source)
    {
        if (source == null) return;
        if (externalSlowSources.Remove(source.GetInstanceID())) RecalculateExternalSlowFactor();
    }

    /// <summary>Compatibilidad para llamadores antiguos. Los sistemas de área
    /// del juego deben usar la sobrecarga con fuente para no pisarse.</summary>
    public void SetSlowFactor(float factor)
    {
        factor = Mathf.Clamp(factor, 0.05f, 1f);
        if (factor >= 0.9999f) externalSlowSources.Remove(LegacySlowSource);
        else externalSlowSources[LegacySlowSource] = factor;
        RecalculateExternalSlowFactor();
    }

    public float ExternalSlowFactor => externalSlowFactor;

    private void RecalculateExternalSlowFactor()
    {
        float strongest = 1f;
        foreach (float factor in externalSlowSources.Values)
            if (factor < strongest) strongest = factor;

        externalSlowFactor = strongest;
    }

    /// <summary>0 = normal, 1 = completamente congelado. Sube gradualmente
    /// a medida que "freezeRampRemaining" baja a 0, se queda en 1 mientras
    /// dura el congelamiento, y vuelve a 0 en cuanto se acaba el efecto del
    /// todo (freezeTimer llega a 0).</summary>
    private float GetFreezeProgress()
    {
        if (freezeTimer <= 0f) return 0f;
        if (freezeRampDuration <= 0f) return 1f;
        return 1f - Mathf.Clamp01(freezeRampRemaining / freezeRampDuration);
    }

    private bool IsFullyFrozen()
    {
        return freezeTimer > 0f && GetFreezeProgress() >= 1f;
    }

    /// <summary>Completamente congelado. Lo consultan las habilidades de jefe,
    /// que viven en componentes aparte y por lo tanto NO se enteran de que el
    /// `Update` de aca esta frenado: por eso un jefe escarchado y quieto seguia
    /// soltando rafagas, embestidas y golpes de area. Ver
    /// `LastStandBoneBurst`, `GoblinChargeAttack`, `BossAreaSlam` y
    /// `BossTeleportDodge`.
    ///
    /// Es la mitad "mientras dura" de `IsAvailableForSpecialAttack`, que es la
    /// que miran para ARRANCAR. Una habilidad ya en curso no puede usar esa
    /// otra: para entonces ella misma ya puso `movementSuppressed` en true, y se
    /// veria frenada por su propia mano.</summary>
    public bool IsFrozen => IsFullyFrozen();

    /// <summary>Su velocidad de caminata. La lee `SpiderAI` para huir mas
    /// rapido de lo que persigue, en proporcion y no con un numero suelto: asi
    /// sigue siendo "mas rapida que ella misma" aunque alguien le ajuste la
    /// velocidad base.</summary>
    public float MoveSpeed => moveSpeed;

    // ====================== EL LATIDO DELATOR ======================
    //
    // Lo llama `TellTaleHeartCurse` cada cuatro segundos sobre los enemigos
    // que tiene cerca. Devuelve si ESTE se entero de algo nuevo: el que ya
    // venia persiguiendo al jugador no se entera de nada, y es importante que
    // lo diga —la maldicion solo dibuja el signo de exclamacion sobre los que
    // de verdad acaban de descubrirlo, porque un signo sobre alguien que ya
    // te estaba corriendo atras no informa nada.
    //
    // EL APURO SE MULTIPLICA Y SE DESHACE, no se asigna: `moveSpeed` ya viene
    // escalado por la dificultad, el piso, el prefab y lo que la haya tocado
    // antes (ver `MultiplyMoveSpeed`). Asignarle un numero le borraria todo
    // eso. El guardia `rushing` evita que dos latidos seguidos lo dejen al
    // cuadrado.
    private bool rushing;

    public bool HearCursedHeartbeat(Vector2 from, float rushFactor, float rushSeconds)
    {
        if (isConvertedAlly || health == null || health.CurrentHealth <= 0) return false;

        bool alreadyKnew = aggroTimer > 0f;

        aggroTimer = aggroDuration;

        if (!rushing && rushFactor > 1f && rushSeconds > 0f)
            StartCoroutine(RushRoutine(rushFactor, rushSeconds));

        return !alreadyKnew;
    }

    private System.Collections.IEnumerator RushRoutine(float factor, float seconds)
    {
        rushing = true;
        moveSpeed *= factor;

        yield return new WaitForSeconds(seconds);

        moveSpeed /= factor;
        rushing = false;
    }

    /// <summary>Deja de usar el Animator del Prefab y pasa a los dibujos
    /// procedurales.
    ///
    /// POR QUE NO ALCANZA CON APAGAR EL ANIMATOR. `Awake` resuelve una vez cual
    /// de los dos manda —si hay Animator, gana el Animator— y se queda con esa
    /// decision para siempre. Apagar el componente desde afuera no deshace la
    /// eleccion: `GoblinAI` sigue mandandole estados a un Animator apagado y el
    /// animador procedural nunca llega a dibujar nada. El enemigo se queda
    /// clavado en un solo fotograma, sin ningun error.
    ///
    /// Lo necesita la Arania, que se clona del Goblin Espada para heredarle el
    /// golpe y despues tiene que dejar de parecerse a el (ver
    /// `SpiderSpawner.Dress`).</summary>
    public void UseProceduralAnimator()
    {
        if (animator != null)
        {
            animator.enabled = false;
            animator = null;
        }

        proceduralAnimator = GetComponent<IEnemyAnimator>();
    }

    /// <summary>Quita las pasadas de golpe/ataque que pertenecen al goblin
    /// cuando este mismo cuerpo se reutiliza para una especie distinta, como
    /// la Araña. El animador procedural seguirá dibujando su familia propia.</summary>
    public void SuppressGoblinReactionSheets()
    {
        GoblinReactionSheets reactions = reactionSheets;
        if (reactions == null) reactions = GetComponent<GoblinReactionSheets>();

        reactionSheets = null;
        if (reactions == null) return;

        reactions.enabled = false;
        Destroy(reactions);
    }

    /// <summary>Lo usa `SpiderSpawner` al convertir un Goblin Espada en Arania.
    /// Se multiplica en vez de asignar para no perder lo que el Prefab ya
    /// decidia — si manana el Goblin Espada camina distinto, la Arania sigue
    /// siendo proporcionalmente mas rapida que el.</summary>
    public void MultiplyMoveSpeed(float factor)
    {
        moveSpeed *= factor;
    }

    /// <summary>Escala SOLO el golpe cuerpo a cuerpo. Hermana de
    /// `MultiplyMoveSpeed`, y existe por el mismo motivo: dejar que quien arma
    /// un enemigo especial lo ajuste sin tener que duplicar el prefab.
    ///
    /// CUERPO A CUERPO Y NADA MAS. `minAttackDamage`/`maxAttackDamage` son los
    /// numeros del golpe de contacto; lo que tira un enemigo a distancia sale
    /// de su propio proyectil, y los efectos (veneno, quemadura, telaraña) de
    /// sus propias cuentas. Asi que tocar esto no puede filtrarse a otro
    /// ataque aunque el enemigo tenga varios — es el caso de la Araña, que
    /// muerde, escupe tela y quema, y las otras dos no pasan por aca.
    ///
    /// El piso de 1 es el de siempre: un ataque que hace 0 no es un ataque
    /// debil, es un enemigo roto que no hace nada.</summary>
    public void MultiplyMeleeDamage(float factor)
    {
        if (factor <= 0f) return;

        minAttackDamage = Mathf.Max(1, Mathf.RoundToInt(minAttackDamage * factor));
        maxAttackDamage = Mathf.Max(minAttackDamage, Mathf.RoundToInt(maxAttackDamage * factor));
    }

    /// <summary>Le FIJA el golpe cuerpo a cuerpo, en vez de multiplicar el que
    /// trae.
    ///
    /// EXISTE PARA LOS SLIMES, y la diferencia con `MultiplyMeleeDamage` no es
    /// cosmetica. Un slime se divide muchas veces, y cada mitad tiene que pegar
    /// en proporcion a SU vida — calculado siempre desde el numero base del
    /// linaje (ver `Slime.ApplyStatsForHealth`). Multiplicando sobre lo que el
    /// cuerpo ya tiene, el factor se compondria en cada division y un slime de
    /// cuarta generacion terminaria pegando cero.
    ///
    /// Cuerpo a cuerpo y nada mas, igual que su hermana: lo que tira un enemigo
    /// a distancia sale de su propio proyectil.</summary>
    public void SetMeleeDamage(int min, int max)
    {
        minAttackDamage = Mathf.Max(1, min);
        maxAttackDamage = Mathf.Max(minAttackDamage, max);
    }

    /// <summary>Reduce el alcance cuerpo a cuerpo de una criatura concreta sin
    /// cambiar el de los demás enemigos ni el alcance de los proyectiles.</summary>
    public void SetMeleeAttackRangeMultiplier(float multiplier)
    {
        meleeAttackRangeMultiplier = Mathf.Clamp(multiplier, 0.1f, 1f);
    }

    /// <summary>El golpe cuerpo a cuerpo que tiene puesto. Lo lee
    /// `SlimeSpawner` del clon recien instanciado para guardarse el numero base
    /// del linaje — leido ahi, la dificultad ya esta aplicada.</summary>
    public int MinMeleeDamage => minAttackDamage;

    public int MaxMeleeDamage => maxAttackDamage;

    /// <summary>True cuando este enemigo está quieto POR UNA RAZÓN válida y
    /// no porque se trabó. Lo consulta el vigilante de atascos (ver
    /// `EnemyStuckWatchdog`) para no "rescatar" a alguien que en realidad
    /// está haciendo su trabajo.
    ///
    /// Cuenta como válido: estar muerto, estar atrapado por un vórtice,
    /// estar volviendo al piso, estar congelado, y —la más importante— estar
    /// pegado a su objetivo, que es como se ve un enemigo que está
    /// ATACANDO. Sin esa última, cualquier goblin golpeando al Centro de
    /// Energía unos segundos se contaría como trabado y se lo teletransportaría
    /// en medio del ataque.</summary>
    public bool IsStationaryOnPurpose
    {
        get
        {
            if (isDead || isVortexCaught || isReturningToFloor || IsFullyFrozen()) return true;
            if (currentTarget == null) return false;

            // Un poco más que el alcance exacto: entre el alcance y la
            // distancia real a la que se planta a pegar siempre hay unos
            // centímetros de diferencia.
            return Vector2.Distance(transform.position, currentTarget.transform.position) <= EffectiveAttackRadius * 1.4f;
        }
    }

    /// <summary>Dónde está la Grieta de la que salió — a dónde lo manda de
    /// vuelta el rescate.</summary>
    public Vector2 SpawnPoint => spawnPoint;

    /// <summary>Deja todo para ir a sacar a un aliado de encima de una Grieta.
    /// Devuelve true si tomo el control del objetivo.
    ///
    /// POR QUE ES UNA PRIORIDAD Y NO UNA DISTANCIA MAS. Porque la cuenta por
    /// cercania no puede expresar urgencia: un aliado desarmando el portal a
    /// diez metros es MAS importante que el jugador a dos, y cualquier formula
    /// de distancia dice lo contrario. Esto es lo que hace que las Grietas se
    /// sientan algo que el enemigo tiene, en vez de decorado con vida.
    ///
    /// NO LE GANA A LA RONDA DE ASALTO, a proposito: esa ronda es una decision
    /// de disenio explicita —van por los Centros y no les importa nada— y
    /// dejarla interrumpir por esto le sacaria lo que la hace memorable. El
    /// orden de arriba lo deja despues del asalto y antes de todo lo demas.
    ///
    /// EL COMPROMISO (ver `riftDefenseCommitSeconds`) es lo que lo vuelve
    /// legible. Sin el, el enemigo persigue al aliado, se aleja del portal,
    /// deja de considerarlo amenaza, vuelve, lo vuelve a ver y arranca de
    /// nuevo: un bicho temblando entre dos ideas. Con el, sale, pelea, y recien
    /// despues reconsidera.</summary>
    private bool TryDefendRift(bool shouldRecalc)
    {
        if (riftDefenseTimer > 0f) riftDefenseTimer -= Time.deltaTime;

        // El compromiso se cae solo si el blanco dejo de existir o dejo de ser
        // un aliado: perseguir a un muerto seria peor que no defender nada.
        if (riftDefenseTarget != null)
        {
            GoblinAI asAlly = riftDefenseTarget.GetComponent<GoblinAI>();

            if (!riftDefenseTarget.isActiveAndEnabled || asAlly == null || !asAlly.IsConvertedAlly)
            {
                riftDefenseTarget = null;
                riftDefenseTimer = 0f;
            }
        }

        // Se busca solo cuando toca recalcular camino, igual que todo lo demas
        // de esta cadena: es un barrido sobre los objetivos vivos y no tiene
        // por que correr todos los cuadros.
        if (shouldRecalc)
        {
            Targetable threat = Targetable.FindAllyAttackingRift(transform.position,
                spawnPoint, riftDefenseRadius, riftDefenseThreatRadius);

            if (threat != null)
            {
                riftDefenseTarget = threat;
                riftDefenseTimer = riftDefenseCommitSeconds;
            }
        }

        if (riftDefenseTarget == null || riftDefenseTimer <= 0f) return false;

        if (currentTarget != riftDefenseTarget)
        {
            currentTarget = riftDefenseTarget;
            path = null;
        }

        return true;
    }

    /// <summary>Todo lo que hace falta para saber POR QUE un enemigo no se
    /// mueve, en una linea. Lo usa `EnemyStuckWatchdog` al detectar un atasco.
    ///
    /// POR QUE ESTO Y NO MAS AVISOS SUELTOS. "No se mueve" tiene causas muy
    /// distintas y desde afuera se ven todas iguales: puede no tener objetivo,
    /// puede tener objetivo y no tener camino, puede tener camino y haberlo
    /// terminado sin llegar, puede tener la IA apagada (el efecto de aparicion
    /// que no termino), o puede estar fisicamente trabado contra algo con un
    /// camino perfecto. Cada una se arregla en otro lado, asi que lo primero es
    /// saber cual es — y el vigilante es el unico que sabe de verdad cuando hay
    /// un atasco, asi que es el lugar correcto para preguntar.
    ///
    /// Es solo para diagnostico: no decide nada del juego.</summary>
    public string DebugStateSummary
    {
        get
        {
            string target = currentTarget != null ? currentTarget.name : "SIN OBJETIVO";
            string pathInfo = path == null
                ? "sin camino"
                : "camino de " + path.Count + " pasos, vamos por el " + pathIndex;

            return "IA " + (enabled ? "encendida" : "APAGADA")
                + " | objetivo: " + target
                + " | " + pathInfo
                + " | ultimo calculo fallo: " + lastPathFindFailed
                + " | retirandose: " + isRetreating
                + " | movimiento suprimido: " + movementSuppressed
                + " | velocidad: " + (rb != null ? rb.velocity.magnitude.ToString("0.00") : "sin rb");
        }
    }

    /// <summary>Saca a este enemigo de donde se haya trabado y lo devuelve a
    /// su Grieta. Lo llama `EnemyStuckWatchdog`.
    ///
    /// Limpia TODOS los estados que pueden tenerlo paralizado, no solo la
    /// posición: un enemigo trabado puede estarlo por quedar dentro de una
    /// pared, pero también por haberse quedado con el collider en trigger, el
    /// `movementSuppressed` prendido, un empujón que nunca terminó o el
    /// propio componente de IA apagado (eso último pasa, por ejemplo, si el
    /// efecto de aparición `EnemySpawnLaunch` no llegó a terminar). Mover la
    /// posición sin limpiar eso lo dejaría igual de trabado, solo que en otro
    /// lado.</summary>
    public void RescueToSpawn()
    {
        RescueTo(spawnPoint);
    }

    /// <summary>Lo mismo que `RescueToSpawn`, pero SIN moverlo de donde esta:
    /// lo destraba en el lugar, en la celda caminable mas cercana a donde ya
    /// estaba parado.
    ///
    /// Es la version para un JEFE. Mandar a un jefe de vuelta a su Grieta a
    /// mitad de la pelea final le borra al jugador todo el terreno que le
    /// gano, y matarlo —que es a donde termina yendo el rescate generico
    /// despues de un par de intentos, ver `EnemyStuckWatchdog.Resolve`— le
    /// regala la pelea entera. Un jefe trabado tiene que volver a pelear, no
    /// desaparecer.</summary>
    public void RescueInPlace()
    {
        RescueTo(transform.position);
    }

    private void RescueTo(Vector2 reference)
    {
        if (isDead) return;

        Vector2 destination = GridPathfinder.FindNearestWalkable(reference, obstacleTilemaps, 8);

        isVortexCaught = false;
        isReturningToFloor = false;
        movementSuppressed = false;
        isRetreating = false;
        retreatStartDelay = 0f;
        knockbackTimer = 0f;
        knockbackVelocity = Vector2.zero;
        freezeTimer = 0f;
        freezeRampRemaining = 0f;
        path = null;
        currentTarget = null;
        riftDefenseTarget = null;
        rangedPathTarget = null;
        lastPathFindFailed = false;
        lastRangedLineBlocked = false;
        rangedPathHasNoFiringPoint = false;
        pathRecalcTimer = 0f;
        ClearAttackBlocker();
        GridCrowding.Release(this);
        hasApproachSlot = false;

        if (col != null)
        {
            col.enabled = true;
            col.isTrigger = colWasTriggerBeforeVortex;
        }

        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.position = destination;
        }

        transform.position = new Vector3(destination.x, destination.y, transform.position.z);

        enabled = true;
    }

    public void SetSpawnPoint(Vector2 point)
    {
        spawnPoint = point;
        EnemyWallRecovery recovery = GetComponent<EnemyWallRecovery>();
        if (recovery != null) recovery.SetSpawnPoint(point);
    }

    /// <summary>Ronda de Asalto (WaveManager la llama al spawnear, una sola
    /// vez, según si la ronda actual salió sorteada como ronda de asalto) —
    /// mientras esté en true, este goblin ignora al jugador por completo
    /// (ni el aggro por recibir daño lo hace cambiar de objetivo) y va
    /// derecho al centro de energía más cercano.</summary>
    public void SetAssaultMode(bool isAssault)
    {
        isAssaultMode = isAssault;
        ApplyAssaultBuff();
    }

    internal void ConfigureRainSnake()
    {
        transform.localScale *= 0.5f;
        health.SetMaxHealth(Mathf.Max(1, Mathf.RoundToInt(health.MaxHealth * 0.25f)));
        minAttackDamage = Mathf.Max(1, Mathf.RoundToInt(minAttackDamage * 0.5f));
        maxAttackDamage = Mathf.Max(minAttackDamage, Mathf.RoundToInt(maxAttackDamage * 0.5f));
        poisonDuration *= 0.5f;
        SetLootChanceMultiplier(0.15f);
    }

    public void ApplyStatOverride(EnemyStatOverride stats)
    {
        if (stats == null) return;

        moveSpeed = stats.moveSpeed;
        attackCooldown = stats.attackCooldown;
        minAttackDamage = stats.minDamage;
        maxAttackDamage = stats.maxDamage;

        if (health != null)
        {
            health.SetMaxHealth(stats.maxHealth);
            enemyHealthMultiplierApplied = false;
            difficultyScaleApplied = false;

            // La del piso tambien: esto acaba de escribir la vida cruda de la
            // ronda, asi que el peso del piso hay que volver a ponerlo encima.
            floorScaleApplied = false;

            // Y los stats de la serpiente grande. Solo ESOS: el cuerpo ya
            // crecio y no vuelve a crecer (ver `snakeBodyScaled`).
            snakeStatsScaled = false;
        }

        // Esto acaba de PISAR velocidad y daño con los de la ronda, así que
        // el buff de asalto hay que volver a aplicarlo encima. Hace falta
        // porque `WaveManager` llama a `SetAssaultMode` ANTES que a esto
        // (ver su SpawnEnemy): sin este re-apply, el buff se perdía siempre.
        assaultBuffApplied = false;
        ApplyAssaultBuff();

        // Va al final: lo de arriba acaba de pisar daño/vida/velocidad con los
        // valores crudos de la ronda, borrando el escalado que ya había hecho
        // Awake. Ver `ApplyDifficultyScale`.
        ApplyDifficultyScale();
    }

    /// <summary>Ronda de Asalto: además de ir derecho a los Centros, los
    /// enemigos vienen "enojados" — más rápidos, pegan el doble y se ven
    /// rojos. Idempotente (`assaultBuffApplied`) porque se la llama desde
    /// dos lados que pueden ocurrir en cualquier orden.</summary>
    private void ApplyAssaultBuff()
    {
        if (!isAssaultMode || assaultBuffApplied) return;
        assaultBuffApplied = true;

        ApplyBurningBuff(assaultTint);
    }

    /// <summary>La parte de "arde y pega más fuerte" del asalto, SIN el cambio
    /// de objetivo.
    ///
    /// ====================== POR QUE SE SEPARO ======================
    ///
    /// La usan dos cosas: la ronda de asalto y el enemigo que cruzó el fuego
    /// (ver `IgniteAsFireWalker`). Lo que NO comparten es a quién le van: una
    /// ronda de asalto ignora al jugador y va por los Centros, y un goblin que
    /// se prendió fuego sigue yendo por donde iba. Prender `isAssaultMode`
    /// para reusar el buff le habría cambiado el objetivo, que es un cambio de
    /// comportamiento que nadie pidió.</summary>
    private void ApplyBurningBuff(Color tint)
    {
        if (burningBuffApplied) return;
        burningBuffApplied = true;

        moveSpeed *= assaultMoveSpeedMultiplier;
        minAttackDamage = Mathf.Max(1, Mathf.RoundToInt(minAttackDamage * assaultDamageMultiplier));
        maxAttackDamage = Mathf.Max(minAttackDamage, Mathf.RoundToInt(maxAttackDamage * assaultDamageMultiplier));

        // Vía HitFeedback y no pisando el SpriteRenderer: así el rojo
        // convive con el destello de golpe y con el tinte de congelado en
        // vez de que el primero de esos lo borre.
        if (hitFeedback != null) hitFeedback.SetBaseColor(tint);
        else if (spriteRenderer != null) spriteRenderer.color = tint;

        // Y además arden de verdad: partículas encima todo el tiempo, queman al
        // que los toca, y al morir dejan el piso en llamas (ver
        // `AssaultFlames`). El tinte rojo de arriba decía que estaban
        // enojados; esto hace que estar cerca de ellos cueste algo, que es lo
        // que saca de la mesa la táctica de taparlos con el cuerpo.
        if (GetComponent<AssaultFlames>() == null) gameObject.AddComponent<AssaultFlames>();
    }

    private bool burningBuffApplied;
    private bool fireWalker;
    private float fireWalkerTimeRemaining;
    private bool fireWalkerHadBurningBuff;
    private bool fireWalkerAddedFireImmune;
    private bool fireWalkerAddedAssaultFlames;
    private float fireWalkerPreviousMoveSpeed;
    private int fireWalkerPreviousMinDamage;
    private int fireWalkerPreviousMaxDamage;
    private Color fireWalkerPreviousTint;

    /// <summary>True si este enemigo ya cruzó el fuego y se prendió.</summary>
    public bool IsFireWalker => fireWalker;

    /// <summary>El naranja del que anda en llamas. Distinto del rojo del
    /// asalto a propósito: son dos cosas distintas y el jugador tiene que
    /// poder distinguirlas de un vistazo.</summary>
    private static readonly Color FireWalkerTint = new Color(1f, 0.62f, 0.26f);

    /// <summary>Lo prende: cruzó fuego y se vuelve temporalmente un caminante
    /// de fuego. Cada contacto posterior renueva el tiempo; si deja de tocar
    /// llamas y enemigos encendidos, vuelve a sus stats y estado previos.
    ///
    /// ====================== EL PEDIDO ======================
    ///
    /// "El enemigo no intentará sacarle la vuelta: será el único que podrá
    /// atravesar el fuego, convirtiéndolo en un enemigo más poderoso, como si
    /// fuera un enemigo de la ronda asalto encendido en fuego y con stats más
    /// poderosos, contagiando el fuego a quien toca, independientemente del
    /// tipo de enemigo."
    ///
    /// Las cuatro cosas salen de piezas que ya existen, y eso es lo que hace
    /// que "independientemente del tipo de enemigo" se cumpla gratis — esto
    /// vive en `GoblinAI`, que es el cerebro de TODOS los enemigos que
    /// caminan (goblin, espadachín, lanza-bolas, rata, serpiente, tortuga y
    /// los jefes):
    ///
    ///   - "como si fuera un enemigo de la ronda asalto": `ApplyBurningBuff`,
    ///     el mismo buff y las mismas llamas (`AssaultFlames`);
    ///   - "contagiando el fuego a quien toca": eso ya lo hace
    ///     `AssaultFlames`;
    ///   - "será el único que podrá atravesar el fuego": `FireImmune`, la
    ///     marca que ya usa la Araña de Lava para no matarse con su propio
    ///     fuego; dura lo mismo que el estado temporal;
    ///   - y "stats más poderosos" son los multiplicadores del asalto.
    ///
    /// ES UN ESTADO Y NO UN TIPO, como el plan pedía: cualquier enemigo puede
    /// prenderse, y prenderse es agregarle dos componentes y multiplicarle
    /// tres números. No hay un "GoblinEnLlamas" que haya que mantener en
    /// paralelo.</summary>
    public void IgniteAsFireWalker()
    {
        if (fireWalker)
        {
            // Otro contacto con una llama renueva el estado completo: mientras
            // el enemigo siga tocando fuego o a otro enemigo en llamas, no se
            // extingue por quedarse quieto unos segundos.
            fireWalkerTimeRemaining = FireWalkerDuration();
            return;
        }

        fireWalkerHadBurningBuff = burningBuffApplied;
        fireWalkerAddedFireImmune = GetComponent<FireImmune>() == null;
        fireWalkerAddedAssaultFlames = GetComponent<AssaultFlames>() == null;
        fireWalkerPreviousMoveSpeed = moveSpeed;
        fireWalkerPreviousMinDamage = minAttackDamage;
        fireWalkerPreviousMaxDamage = maxAttackDamage;
        fireWalkerPreviousTint = hitFeedback != null
            ? hitFeedback.BaseColor
            : (spriteRenderer != null ? spriteRenderer.color : Color.white);

        fireWalker = true;
        fireWalkerTimeRemaining = FireWalkerDuration();

        // Lo primero, antes del buff: desde este instante el fuego no le hace
        // nada. Si se pusiera después, el mismo tic que lo prende le cobraría
        // el daño.
        if (fireWalkerAddedFireImmune) gameObject.AddComponent<FireImmune>();

        ApplyBurningBuff(FireWalkerTint);
    }

    private static float FireWalkerDuration()
    {
        switch (GameDifficulty.Current)
        {
            case DifficultyLevel.Facil: return 5f;
            case DifficultyLevel.Dificil: return 10f;
            default: return 7f;
        }
    }

    private void UpdateFireWalkerState()
    {
        if (!fireWalker) return;

        fireWalkerTimeRemaining -= Time.deltaTime;
        if (fireWalkerTimeRemaining <= 0f) ExtinguishFireWalker();
    }

    private void ExtinguishFireWalker()
    {
        if (!fireWalker) return;

        fireWalker = false;
        fireWalkerTimeRemaining = 0f;

        // Solo retirar componentes que pertenecen a este estado. La Ronda de
        // Asalto tiene sus propias llamas permanentes y conserva su explosión
        // de muerte aunque también se haya prendido al cruzar otra llama.
        if (fireWalkerAddedFireImmune)
        {
            FireImmune immunity = GetComponent<FireImmune>();
            if (immunity != null) Destroy(immunity);
        }

        if (fireWalkerAddedAssaultFlames)
        {
            AssaultFlames flames = GetComponent<AssaultFlames>();
            if (flames != null) Destroy(flames);
        }

        if (!fireWalkerHadBurningBuff)
        {
            moveSpeed = fireWalkerPreviousMoveSpeed;
            minAttackDamage = fireWalkerPreviousMinDamage;
            maxAttackDamage = fireWalkerPreviousMaxDamage;
            burningBuffApplied = false;

            if (hitFeedback != null) hitFeedback.SetBaseColor(fireWalkerPreviousTint);
            else if (spriteRenderer != null) spriteRenderer.color = fireWalkerPreviousTint;
        }

        fireWalkerAddedFireImmune = false;
        fireWalkerAddedAssaultFlames = false;
    }

    /// <summary>Para el "último intento de defensa" de una Grieta (ver
    /// SpawnPointObjective) — a diferencia de ApplyStatOverride (que
    /// REEMPLAZA las stats por las de la ronda), esto MULTIPLICA lo que este
    /// goblin ya traía de su Prefab (o lo que ya le haya aplicado
    /// ApplyStatOverride antes, si se llama después) y además agranda su
    /// tamaño real (transform.localScale) — sprite, collider y barra de vida
    /// escalan solos con él, EnsureHealthBar ya es robusto a esto porque
    /// divide por lossyScale (ver 5.7x). Se llama una sola vez, justo
    /// después de Instantiate.</summary>
    /// <summary>"speedMultiplier"/"attackCooldownMultiplier" dejalos en 1
    /// para no tocar esas dos — un cooldown MENOR a 1 es lo que hace que
    /// ataque más seguido (no al revés). "flatDamageBonus" se suma DESPUÉS
    /// del multiplicador (ej. +100 de verdad es +100, no otro multiplicador
    /// más) — pensado para el jefe de la última Grieta, donde el pedido fue
    /// un número de daño concreto, no otro porcentaje.</summary>
    /// <summary>Cuanto agrando (o achico) el transform a este enemigo respecto
    /// del sprite original — el factor que convierte las medidas en unidades de
    /// sprite de los campos de arriba en unidades de mundo.</summary>
    private float BodyScale =>
        Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));

    /// <summary>Radio REAL, en unidades de mundo, del cuerpo con el que este
    /// enemigo choca contra el mundo.
    ///
    /// Lo mira la embestida del jefe (`GoblinChargeAttack`) para frenar cuando
    /// su CUERPO toca la pared en vez de cuando la toca su centro — que es toda
    /// la diferencia entre un jefe que se estrella contra la pared y uno que se
    /// mete adentro de la pared y despues la fisica lo escupe para afuera.</summary>
    public float BodyRadius => LocalBodyRadius * BodyScale;

    // ====================== EL CUERPO PUEDE SER REDONDO O CUADRADO ======================
    //
    // A pedido se pasaron los goblins a `BoxCollider2D` ("probar enemigos con
    // collider cuadrados: actualmente si empujo a uno se mueve a un lado y
    // entiendo que es por el collider circular"), y los demas enemigos siguen
    // con el suyo redondo: la rata, la serpiente, la tortuga y el vampiro se
    // crean con `CircleCollider2D`.
    //
    // Asi que todo lo que medía el cuerpo preguntando `col as
    // CircleCollider2D` se quedaba con CERO en los goblins — y cero es
    // justamente el valor que hace que las comprobaciones de pared se
    // pregunten por el centro del bicho en vez de por su cuerpo, o sea el
    // defecto que esos comentarios dicen estar evitando. Eran cuatro lugares,
    // y ahora los cuatro pasan por aca.
    //
    // PARA UN CUADRADO, EL "RADIO" ES EL MEDIO LADO y no la media diagonal.
    // Lo que todos esos lugares quieren saber es a que distancia su cuerpo
    // toca una pared, y una pared se toca con la CARA: la esquina solo cuenta
    // si el bicho va en diagonal contra una esquina, que es el caso raro. Con
    // la media diagonal, un goblin se frenaria a 0.45 de un muro teniendo
    // 0.32 de cara — se veria flotando a medio paso.

    /// <summary>El medio ancho del cuerpo en unidades LOCALES, redondo o
    /// cuadrado.</summary>
    private float LocalBodyRadius
    {
        get
        {
            CircleCollider2D circle = col as CircleCollider2D;
            if (circle != null) return circle.radius;

            BoxCollider2D box = col as BoxCollider2D;
            if (box != null) return Mathf.Max(box.size.x, box.size.y) * 0.5f;

            return 0f;
        }
    }

    /// <summary>Le fija ese medio ancho. Lo usan el crecimiento y el ajuste al
    /// pasillo, que son los dos unicos que le tocan el tamanio al cuerpo.</summary>
    private void SetLocalBodyRadius(float value)
    {
        CircleCollider2D circle = col as CircleCollider2D;
        if (circle != null)
        {
            circle.radius = value;
            return;
        }

        BoxCollider2D box = col as BoxCollider2D;
        if (box != null) box.size = new Vector2(value * 2f, value * 2f);
    }

    /// <summary>De cuanto corre el cuerpo respecto del transform, en unidades
    /// de mundo. No es cero: el cuerpo de un enemigo grande vive a la altura de
    /// las PIERNAS (ver `gridBodyCenterOnSprite`), bastante mas abajo que su
    /// pivote, y preguntar si una pared le pega sin tener en cuenta eso seria
    /// preguntar por un cuerpo que no esta donde se lo mide.</summary>
    public Vector2 BodyOffset
    {
        get
        {
            // `offset` lo tiene cualquier `Collider2D`, redondo o cuadrado:
            // esto no necesita saber la forma.
            return col != null ? col.offset * BodyScale : Vector2.zero;
        }
    }

    /// <summary>Media ANCHURA del bulto visible, en unidades de mundo — la zona
    /// de danio si la hay, y si no el cuerpo, que en ese caso son lo mismo.
    /// La usa la embestida para saber a que distancia ya atropello al jugador:
    /// un jefe que le pasa el dibujo por encima sin tocarlo es el mismo bug que
    /// una flecha que lo atraviesa, nomas que al reves.</summary>
    public float HurtHalfWidth =>
        hurtbox != null ? hurtbox.size.x * 0.5f * BodyScale : BodyRadius;

    /// <summary>SEPARA LO QUE CHOCA DE LO QUE SE DEJA GOLPEAR, y solo para los
    /// enemigos a los que les hizo falta.
    ///
    /// EL PROBLEMA. `ApplyLastStandBuff` agranda al jefe con
    /// `transform.localScale`, y eso le agranda TAMBIEN el collider: los 3
    /// jefes de Grieta terminaban con un cuerpo de 1.03, 1.15 y 1.28 de
    /// diametro. Una celda mide 1. Los tres eran, literalmente, mas anchos que
    /// un pasillo de un solo tile — no es que se trabaran a veces, es que no
    /// entraban nunca: el pathfinding les marcaba un camino correcto por el
    /// medio del pasillo y la fisica los frenaba en la boca empujandolos contra
    /// las dos paredes a la vez. Desde afuera se ve un jefe vibrando contra una
    /// esquina para siempre.
    ///
    /// POR QUE NO ALCANZA CON ACHICAR EL COLLIDER Y LISTO. Porque ese mismo
    /// collider es con el que las flechas le aciertan. Un jefe que se dibuja de
    /// 1.25 de ancho y se deja pegar en un circulo de 0.72 es un jefe al que le
    /// tiras al cuerpo y la flecha le pasa por adentro — exactamente el bug
    /// opuesto, y mas injusto, porque este el jugador lo ve.
    ///
    /// LA SEPARACION. El collider de siempre se queda como CUERPO: se achica
    /// hasta el techo y baja a las piernas, y es lo unico que choca contra
    /// paredes, cajas y barricadas. El bulto visible pasa a un collider nuevo en
    /// trigger, colgado de un hijo, que es la ZONA DE DANIO.
    ///
    /// POR QUE EL HIJO NO LLEVA NINGUN COMPONENTE, y es a proposito: todo lo que
    /// pega en area en este juego barre con `Physics2D.OverlapCircleAll` y
    /// resuelve el blanco con `GetComponent` sobre cada collider que encuentra
    /// (ver `EnemyTargeting.GetDamageableHealth`, `Arrow.ApplyExplosion`,
    /// `PlayerMelee`). Dos colliders con Health sobre el mismo bicho serian dos
    /// blancos distintos para cada explosion: danio doble, fuego doble, empujon
    /// doble, en treinta y pico de archivos. Sin componentes, el hijo es
    /// invisible para todos ellos y el area sigue acertando por el cuerpo, una
    /// sola vez. El unico que lo ve es el impacto DIRECTO de una flecha, que
    /// pregunta por el padre (ver `Arrow.OnTriggerEnter2D`).
    ///
    /// Es idempotente y no hace nada si el enemigo ya entra por un pasillo, que
    /// es el caso de todos los enemigos normales del juego.</summary>
    public void FitBodyToGrid()
    {
        if (col == null) return;

        float local = LocalBodyRadius;
        if (local <= 0f) return;

        float scale = BodyScale;
        if (scale <= 0.0001f || gridBodyRadiusCap <= 0f) return;

        if (local * scale <= gridBodyRadiusCap) return;

        // La zona de danio se crea ANTES de achicar el cuerpo: la idea es que el
        // bulto que se podia acertar hasta recien no se pierda, no que se
        // reemplace por uno mas chico.
        EnsureHurtbox();

        SetLocalBodyRadius(gridBodyRadiusCap / scale);
        col.offset = new Vector2(col.offset.x, gridBodyCenterOnSprite);
    }

    private void EnsureHurtbox()
    {
        if (hurtbox != null) return;

        GameObject go = new GameObject("ZonaDeDanio");
        // worldPositionStays en false deja la escala local del hijo en 1, o sea
        // que hereda la del jefe — las medidas de arriba quedan expresadas en
        // unidades de sprite y acompanian solas cualquier cambio de tamanio.
        go.transform.SetParent(transform, false);
        go.layer = gameObject.layer;

        hurtbox = go.AddComponent<BoxCollider2D>();
        hurtbox.isTrigger = true;
        hurtbox.size = hurtboxSizeOnSprite;
        hurtbox.offset = hurtboxCenterOnSprite;
    }

    /// <summary>Ajusta la zona adicional que reciben las flechas sin mover
    /// el collider bajo que el enemigo usa para caminar y chocar con paredes.
    /// El hijo no lleva `Health` ni `GoblinAI`: el impacto directo de `Arrow`
    /// resuelve el blanco por su padre, mientras que los ataques de área
    /// siguen contando una sola vez usando el collider del cuerpo.</summary>
    public void ConfigureProjectileHurtbox(Vector2 sizeOnSprite, Vector2 centerOnSprite)
    {
        EnsureHurtbox();
        if (hurtbox == null) return;

        hurtbox.size = new Vector2(Mathf.Max(0.01f, sizeOnSprite.x),
            Mathf.Max(0.01f, sizeOnSprite.y));
        hurtbox.offset = centerOnSprite;
    }

    public void ApplyLastStandBuff(float healthMultiplier, float damageMultiplier, float sizeMultiplier, float speedMultiplier = 1f, float attackCooldownMultiplier = 1f, int flatDamageBonus = 0)
    {
        minAttackDamage = Mathf.Max(1, Mathf.RoundToInt(minAttackDamage * damageMultiplier) + flatDamageBonus);
        maxAttackDamage = Mathf.Max(minAttackDamage, Mathf.RoundToInt(maxAttackDamage * damageMultiplier) + flatDamageBonus);

        if (health != null)
        {
            int newMax = Mathf.Max(1, Mathf.RoundToInt(health.MaxHealth * healthMultiplier));
            health.SetMaxHealth(newMax);
        }

        if (sizeMultiplier > 0f) transform.localScale *= sizeMultiplier;
        if (speedMultiplier > 0f) moveSpeed *= speedMultiplier;
        if (attackCooldownMultiplier > 0f) attackCooldown *= attackCooldownMultiplier;

        // Agrandar es lo que rompe el paso por los pasillos — ver
        // `FitBodyToGrid`, que es donde se arregla. Va aca y no en quien llama
        // para que no se pueda olvidar: cualquier Grieta nueva, con cualquier
        // multiplicador, sale con el cuerpo que entra.
        FitBodyToGrid();
    }

    /// <summary>Mete el golpe de este enemigo dentro de una banda, sin
    /// aplastar su dispersión.
    ///
    /// SE MUEVE EL PROMEDIO, NO SE RECORTAN LOS EXTREMOS. Un `Clamp` sobre el
    /// mínimo y el máximo por separado convertiría 2-4 en 11-11: un enemigo que
    /// pega SIEMPRE lo mismo, y eso se siente a máquina. Escalando los dos por
    /// el mismo factor, 2-4 pasa a 8-15 — el mismo bicho irregular, pegando lo
    /// que tiene que pegar.
    ///
    /// Si el golpe ya cae dentro de la banda, no se toca nada: la banda es un
    /// piso y un techo, no un valor.</summary>
    public void ClampAttackDamageToAverageBand(int minAverage, int maxAverage)
    {
        if (minAverage <= 0 || maxAverage < minAverage) return;

        float average = (minAttackDamage + maxAttackDamage) * 0.5f;
        if (average <= 0f) return;

        float target = Mathf.Clamp(average, minAverage, maxAverage);
        float factor = target / average;

        if (Mathf.Approximately(factor, 1f)) return;

        minAttackDamage = Mathf.Max(1, Mathf.RoundToInt(minAttackDamage * factor));
        maxAttackDamage = Mathf.Max(minAttackDamage, Mathf.RoundToInt(maxAttackDamage * factor));
    }

    /// <summary>Para los jefes de Grieta que suman esquive (ver
    /// GoblinChargeAttack, Tier 2) — el Vampiro ya trae "Can Dodge Arrows"
    /// tildado a mano en su Prefab; un jefe no tiene por qué compartir Prefab
    /// con él, así que esto prende el mismo sistema por código, con su
    /// propia cadencia (normalmente más seguido, para que se sienta "de
    /// jefe").</summary>
    public void EnableArrowDodge(float speed, float duration, float cooldown)
    {
        canDodgeArrows = true;
        dodgeSpeed = speed;
        dodgeDuration = duration;
        dodgeCooldown = cooldown;
    }

    /// <summary>Ver el comentario de "movementSuppressed" — una habilidad de
    /// jefe externa llama esto con true justo antes de tomar control total
    /// del movimiento, y con false al devolverlo. Corta cualquier
    /// movimiento que haya quedado cargado (igual que EnterVortex) para que
    /// no arranque con una inercia vieja apenas se le devuelve el control.</summary>
    /// <summary>Si alguien ya le tiene tomado el movimiento.
    ///
    /// Lo pregunta quien esta por suprimirlo tambien, para saber si al
    /// terminar le corresponde devolverlo o no (ver `CursedEnemy`): soltar a
    /// un enemigo que otro sistema dejo agarrado a proposito es como se rompen
    /// estos estados.</summary>
    public bool MovementSuppressed => movementSuppressed;

    public void SetMovementSuppressed(bool suppressed)
    {
        movementSuppressed = suppressed;
        if (suppressed && rb != null) rb.velocity = Vector2.zero;
    }

    /// <summary>Si es un buen momento para que una habilidad de jefe externa
    /// (ver GoblinChargeAttack/BossTeleportDodge) tome control del
    /// movimiento — ninguna otra cosa con prioridad más alta (Vórtice,
    /// congelamiento, gracia post-Vórtice, knockback, retirada, ya
    /// suprimido por otra habilidad) tiene que estar en curso al mismo
    /// tiempo.</summary>
    /// <summary>Si el cuerpo a cuerpo de este enemigo alcanza esa posicion.
    ///
    /// EN MODO CUADRICULA NO ES UN RADIO, ES "LA CASILLA DE AL LADO" — la
    /// distancia de Chebyshev, o sea el mayor de los dos ejes. Ver
    /// `GridMovementMode.MeleeReachPerAxisOnRails`, que explica por que un radio
    /// de 1.5 (el intento anterior) dejaba a los enemigos pegando desde media
    /// casilla de aire, y desde mas lejos de lo que el jugador podia contestar
    /// con la daga.
    ///
    /// SOLO AL CUERPO A CUERPO. Los de distancia siguen con su radio de siempre:
    /// el Vampiro tiene 5.5 y retrocede, asi que la grilla no le cambia nada y
    /// meterlo en una caja de una casilla lo dejaria sin poder disparar.</summary>
    private bool IsWithinAttackRange(Vector2 myPos, Vector2 targetPos)
    {
        if (isRangedAttacker)
        {
            return Vector2.Distance(myPos, targetPos) <= attackRange;
        }

        if (!GridMovementMode.OnRails)
        {
            return Vector2.Distance(myPos, targetPos)
                <= attackRange * meleeAttackRangeMultiplier;
        }

        // El maximo de los dos ejes: una casilla en cruz y una en diagonal valen
        // lo mismo, y media casilla de aire en linea recta no vale.
        //
        // LA CAJA DEL ATAQUE NO ES LA DE LA CASILLA, y confundirlas era un bug:
        // el enemigo frena con hasta `SlotArrivalSlackOnRails` de holgura
        // respecto del punto que reservo, asi que midiendo el ataque con la
        // caja de la casilla quedaba quieto a un paso del jugador sin pegar.
        // Pasaba siempre en diagonal y nunca en las rectas — ver
        // `GridMovementMode.MeleeAttackReachPerAxisOnRails`, que tiene la
        // cuenta entera y las dos alternativas que no se tomaron.
        float reach = Mathf.Max(attackRange,
            GridMovementMode.MeleeAttackReachPerAxisOnRails) * meleeAttackRangeMultiplier;
        Vector2 delta = targetPos - myPos;

        return Mathf.Abs(delta.x) <= reach && Mathf.Abs(delta.y) <= reach;
    }

    /// <summary>Un radio equivalente, para lo que necesita un numero y no una
    /// caja: el vigilante de atascos y los gizmos del Editor. No decide ningun
    /// ataque.</summary>
    private float EffectiveAttackRadius
    {
        get
        {
            if (isRangedAttacker) return attackRange;

            if (!GridMovementMode.OnRails)
                return attackRange * meleeAttackRangeMultiplier;

            return Mathf.Max(attackRange, GridMovementMode.MeleeRadiusOnRails)
                * meleeAttackRangeMultiplier;
        }
    }

    public bool IsAvailableForSpecialAttack =>
        !isDead && !isVortexCaught && !isReturningToFloor && !isRetreating &&
        !movementSuppressed && knockbackTimer <= 0f && !IsFullyFrozen();

    /// <summary>Mismas 3 tilemaps (paredes/objetos/huecos) que usa el
    /// pathfinding de este goblin para decidir qué es caminable — para que
    /// una habilidad de jefe externa (ver GoblinChargeAttack) chequee
    /// paredes con el EXACTO mismo criterio que el resto de la IA, en vez de
    /// buscarlas de nuevo por su cuenta.</summary>
    public Tilemap[] ObstacleTilemaps => obstacleTilemaps;

    public void BeginRetreat()
    {
        if (isDead) return;

        isRetreating = true;
        currentTarget = null;
        ClearAttackBlocker();
        retreatDestination = spawnPoint;

        // Se va: su casilla alrededor del jugador queda libre para el que
        // venga. Sin esto, una retirada masiva dejaria reservado medio mapa
        // por enemigos que ya estan del otro lado.
        GridCrowding.Release(this);
        hasApproachSlot = false;
        retreatStartDelay = Random.Range(0f, retreatStartDelayMax);
        path = null;
    }

    public void CancelRetreat()
    {
        isRetreating = false;
        ClearAttackBlocker();
        path = null;
    }

    // ====================== LO QUE LE HACE EL NINJA DEL SOL ======================
    //
    // Cuatro efectos, cuatro temporizadores y ni una lista: cada estrella
    // REFRESCA lo que ya había en vez de apilarse (ver `SunNinjaEffects`).
    //
    // VAN ACÁ ADENTRO y no en un componente aparte pegado al goblin porque lo
    // que hacen es exactamente lo que esta clase ya sabe hacer —caminar hacia
    // un punto, no atacar, pegarle a otro— y un componente de afuera
    // escribiéndole la velocidad al mismo Rigidbody2D que escribe este Update
    // es la receta para que los dos se peleen un cuadro sí y otro no.

    /// <summary>Destello Solar: no ataca ni se mueve por este rato.</summary>
    private float sunNinjaDazeTimer;

    /// <summary>Rastro Falso: a dónde cree que fue el jugador, y por cuánto
    /// tiempo lo va a seguir creyendo.</summary>
    private float sunNinjaTrailTimer;
    private Vector2 sunNinjaTrailPoint;

    /// <summary>Brújula Rota: para qué lado se está yendo, y cuánto le queda.</summary>
    private float sunNinjaStepTimer;
    private Vector2 sunNinjaStepDirection;

    /// <summary>Señal Cruzada: a quién le va a pegar el próximo golpe, y hasta
    /// cuándo vale el desvío. Con el plazo corriendo y la víctima en null, el
    /// próximo golpe va al aire — que es lo que pasa cuando no había nadie
    /// más cerca a quien confundirle el objetivo.</summary>
    private float sunNinjaSignalTimer;
    private Targetable sunNinjaSignalVictim;

    /// <summary>Si está aturdido por un Destello Solar. Lo mira el disparo a
    /// distancia para cortar una preparación en curso.</summary>
    private bool IsSunNinjaDazed => sunNinjaDazeTimer > 0f;

    /// <summary>Si los efectos que lo MUEVEN pueden aplicarse.
    ///
    /// LOS JEFES QUEDAN AFUERA de los tres que mueven, y el motivo es el mismo
    /// por el que `LastStandBossIdentity` ya aparece en media docena de
    /// guardas de este archivo: sus embestidas y sus ataques guionados escriben
    /// la posición ellos mismos durante varios segundos. Un paso lateral en el
    /// medio de eso no se ve como un paso lateral, se ve como un jefe que
    /// tartamudea. El daño y el destello sí les llegan, y el aturdimiento
    /// también —ése sólo atrasa un ataque ordinario, que es lo que el pedido
    /// permite.</summary>
    private bool AcceptsSunNinjaMovement =>
        !isDead && GetComponent<LastStandBossIdentity>() == null;

    /// <summary>Le interrumpe la preparación del ataque y lo deja sin saber a
    /// quién pegarle.
    ///
    /// EL ATAQUE NO SE CANCELA: SE ATRASA. `attackTimer` deja de descontarse
    /// mientras dura el aturdimiento (ver `UpdateSunNinja`), así que al
    /// terminar el enemigo retoma su lógica de siempre con el mismo tiempo
    /// que le faltaba. Un proyectil que ya salió sigue su curso: esto no toca
    /// nada que esté en vuelo.</summary>
    public void ApplySunNinjaDaze(float seconds)
    {
        if (isDead || seconds <= 0f) return;

        sunNinjaDazeTimer = Mathf.Max(sunNinjaDazeTimer, seconds);
    }

    /// <summary>Lo manda al punto donde estaba el jugador cuando le pegó la
    /// estrella.
    ///
    /// NO ES UN SEÑUELO (pedido explícito: "sin crear un señuelo que bloquee o
    /// reciba golpes"). No hay objeto, no hay collider y no hay nada que
    /// matar: es un punto guardado en este campo. La Flecha de Espejismo, que
    /// sí arma un señuelo de verdad, sigue funcionando igual porque esto no
    /// toca su camino (ver `GetMirageTarget`).
    ///
    /// Y VA DERECHO, SIN BUSCAR CAMINO. Si hay una pared en el medio se queda
    /// trabado contra ella hasta que se le acaba el plazo, y está bien que
    /// así sea: el que lo mandó ahí fue un engaño, no un mapa.</summary>
    public void ApplySunNinjaFalseTrail(Vector2 point, float seconds)
    {
        if (!AcceptsSunNinjaMovement || seconds <= 0f) return;

        sunNinjaTrailPoint = point;
        sunNinjaTrailTimer = Mathf.Max(sunNinjaTrailTimer, seconds);
    }

    /// <summary>Lo saca de lado: un paso lateral o diagonal a una celda
    /// válida.
    ///
    /// EL LADO SE ELIGE ACÁ, UNA VEZ, y no cuadro a cuadro: sorteándolo cada
    /// cuadro el enemigo vibraría en el lugar en vez de apartarse. Si los dos
    /// lados están bloqueados no se aplica nada y sigue normal, que es lo que
    /// pide el plan — un efecto que no puede pasar no tiene que dejar al
    /// enemigo plantado.</summary>
    public void ApplySunNinjaSideStep(float seconds)
    {
        if (!AcceptsSunNinjaMovement || seconds <= 0f) return;

        Vector2 facing = lastFacing;

        Vector2 left = new Vector2(-facing.y, facing.x);
        bool preferLeft = Random.value < 0.5f;

        Vector2 first = preferLeft ? left : -left;
        Vector2 second = -first;

        // Diagonal y no perpendicular pura: mezclada con hacia dónde mira,
        // el paso se lee como un quite y no como un teletransporte lateral.
        Vector2 chosen = Vector2.zero;
        if (CanSunNinjaStep(first + facing * 0.5f)) chosen = (first + facing * 0.5f).normalized;
        else if (CanSunNinjaStep(second + facing * 0.5f)) chosen = (second + facing * 0.5f).normalized;
        else if (CanSunNinjaStep(first)) chosen = first;
        else if (CanSunNinjaStep(second)) chosen = second;

        if (chosen == Vector2.zero) return;

        sunNinjaStepDirection = chosen;
        sunNinjaStepTimer = Mathf.Max(sunNinjaStepTimer, seconds);
    }

    /// <summary>Si la celda de ese lado está libre. Se valida contra la misma
    /// capa de obstáculos que usa su propia línea de tiro, con su propio radio
    /// de cuerpo: un bicho grande no entra donde entra uno chico.</summary>
    private bool CanSunNinjaStep(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.0001f) return false;

        Vector2 destination = (Vector2)transform.position + direction.normalized;

        return Physics2D.OverlapCircle(destination, BodyRadius * 0.9f,
            projectileObstacleLayerMask) == null;
    }

    /// <summary>Corona Solar: lo corre una loseta para el lado contrario al
    /// jugador.
    ///
    /// USA EL EMPUJÓN DE SIEMPRE (`ApplyKnockback`), que ya conserva la
    /// colisión y ya tiene prioridad sobre el resto del movimiento. Escribirle
    /// la posición a mano habría sido un segundo sistema de empuje con sus
    /// propios bugs.
    ///
    /// Y SE FRENA DONDE SE ACABA EL PISO: antes de empujarlo se prueba el
    /// destino y, si cae en un hueco o adentro de una pared, se va acortando.
    /// Sin eso, la Corona Solar sería además una forma de tirar enemigos a los
    /// huecos — un efecto mucho más fuerte que "retrocede una loseta", y uno
    /// que el jugador no pidió.</summary>
    public void ApplySunNinjaPushback(Vector2 away, float distance, float seconds)
    {
        if (!AcceptsSunNinjaMovement || seconds <= 0f) return;
        if (away.sqrMagnitude < 0.0001f) return;

        Vector2 direction = away.normalized;
        float usable = 0f;

        for (float probe = distance; probe >= 0.25f; probe -= 0.25f)
        {
            if (!SunNinjaLandingIsSafe(direction * probe)) continue;

            usable = probe;
            break;
        }

        if (usable <= 0f) return;

        ApplyKnockback(direction * (usable / seconds), seconds);
    }

    private bool SunNinjaLandingIsSafe(Vector2 offset)
    {
        Vector2 destination = (Vector2)transform.position + offset;

        if (Physics2D.OverlapCircle(destination, BodyRadius * 0.9f,
            projectileObstacleLayerMask) != null) return false;

        Collider2D[] here = Physics2D.OverlapCircleAll(destination, 0.1f);
        for (int i = 0; i < here.Length; i++)
        {
            if (here[i] != null && here[i].CompareTag("Hole")) return false;
        }

        return true;
    }

    /// <summary>Señal Cruzada: le confunde el PRÓXIMO golpe.
    ///
    /// `victim` en null con el plazo corriendo significa golpe al aire, que es
    /// lo que pide el plan cuando no hay otro hostil cerca ("fija el siguiente
    /// ataque hacia un costado libre"). Vencido el plazo sin haber atacado,
    /// recupera su objetivo solo.</summary>
    public void ApplySunNinjaCrossedSignal(Targetable victim, float seconds)
    {
        if (isDead || seconds <= 0f) return;

        sunNinjaSignalVictim = victim;
        sunNinjaSignalTimer = Mathf.Max(sunNinjaSignalTimer, seconds);
    }

    /// <summary>Gasta el desvío si lo hay. Devuelve true si este golpe está
    /// desviado, y dentro de `victim` a quién le toca (null = al aire).
    ///
    /// SE GASTA AL ATACAR, no al vencer: es "el próximo ataque", uno solo.</summary>
    private bool TryConsumeSunNinjaSignal(out Targetable victim)
    {
        victim = null;
        if (sunNinjaSignalTimer <= 0f) return false;

        sunNinjaSignalTimer = 0f;

        // El que estaba elegido pudo morir en el ínterin. Sin él, el golpe va
        // al aire igual: el desvío ya ocurrió.
        if (sunNinjaSignalVictim != null && sunNinjaSignalVictim.isActiveAndEnabled)
            victim = sunNinjaSignalVictim;

        sunNinjaSignalVictim = null;

        return true;
    }

    /// <summary>Los tres efectos que mandan sobre el movimiento, en orden de
    /// prioridad. Devuelve true si este cuadro ya quedó resuelto.
    ///
    /// EL ORDEN: el aturdimiento gana sobre el engaño y el engaño sobre el
    /// paso lateral. Es el orden de cuánto le sacan el control: el que no
    /// puede moverse no puede ir a ningún lado, y el que va corriendo a un
    /// lugar equivocado no está esquivando.
    ///
    /// Y MIENTRAS ALGUNO CORRA, `attackTimer` NO SE DESCUENTA: eso pasa unas
    /// líneas más abajo en el Update, después de este `return`. Es lo que
    /// convierte al aturdimiento en una interrupción de verdad sin tener que
    /// cancelar nada.</summary>
    private bool UpdateSunNinja()
    {
        if (sunNinjaSignalTimer > 0f) sunNinjaSignalTimer -= Time.deltaTime;

        if (sunNinjaDazeTimer > 0f)
        {
            sunNinjaDazeTimer -= Time.deltaTime;

            if (animateWhileStationary) HoverInPlace();
            else rb.velocity = Vector2.zero;

            SetAnimSpeed(animateWhileStationary ? 1f : 0f);
            return true;
        }

        if (sunNinjaTrailTimer > 0f)
        {
            sunNinjaTrailTimer -= Time.deltaTime;

            Vector2 toPoint = sunNinjaTrailPoint - (Vector2)transform.position;

            // Llegó al punto: se acabó el engaño y vuelve a elegir objetivo
            // por su cuenta (el `currentTarget` lo recalcula el Update normal
            // en cuanto esto deja de devolver true).
            if (toPoint.magnitude <= waypointReachedDistance)
            {
                sunNinjaTrailTimer = 0f;
                return false;
            }

            Vector2 heading = toPoint.normalized;
            rb.velocity = heading * CurrentMoveSpeed();
            SetFacing(heading);
            SetAnimSpeed(1f);
            return true;
        }

        if (sunNinjaStepTimer > 0f)
        {
            sunNinjaStepTimer -= Time.deltaTime;

            rb.velocity = sunNinjaStepDirection * CurrentMoveSpeed();
            SetAnimSpeed(1f);
            return true;
        }

        return false;
    }

    /// <summary>Lo que camina hoy, con la ralentización puesta. Los efectos
    /// del Ninja del Sol lo usan para no andar más rápido que él mismo: un
    /// enemigo congelado que sale disparado hacia un rastro falso sería la
    /// forma más rara posible de romper el hielo.</summary>
    private float CurrentMoveSpeed()
    {
        return moveSpeed * externalSlowFactor * (1f - GetFreezeProgress());
    }

    [Tooltip("YA NO SE USA. Era la banda aparte de los bichos que se arrastran, y ese era el bug: valia siempre, asi que una rata dos celdas mas abajo tambien se dibujaba detras de un goblin. Ahora todos los cuerpos que pisan el suelo comparten banda y los ordena la Y (ver GroundDepth). Se deja el campo para no perder el valor por si algun dia se quiere volver a separarlos.")]
    [SerializeField] private int groundCrawlerSortingOrder = 3;

    /// <summary>Baja a los bichos que se arrastran por debajo de los que
    /// caminan.
    ///
    /// EL PROBLEMA NO ERA QUE LA RATA ESTUVIERA ALTA, era que estaba EMPATADA.
    /// Todos los enemigos compartían el mismo orden de dibujado, y este juego
    /// no ordena por Y (ver el modo de orden del eje Z de la escena), así que
    /// entre dos cosas del mismo orden decide el azar del orden de dibujo. Por
    /// eso a veces se veía una rata encima de un goblin y a veces no: no había
    /// ninguna regla, y el empate se resolvía distinto cada vez.
    ///
    /// Una rata, una serpiente o una tortuga van a ras del suelo, así que un
    /// goblin les pasa por encima y no al revés. El murciélago queda como
    /// estaba a propósito: vuela, no se arrastra.
    ///
    /// Se asigna un valor ABSOLUTO y no un "-1" para que llamarlo dos veces no
    /// hunda al bicho dos niveles.</summary>
    private void ApplyCreatureSortingOrder()
    {
        if (spriteRenderer == null) return;

        ProceduralSpriteAnimator procedural = GetComponent<ProceduralSpriteAnimator>();
        if (procedural == null) return;

        switch (procedural.Kind)
        {
            case ProceduralEnemyKind.Rat:
            case ProceduralEnemyKind.Scarab:
            case ProceduralEnemyKind.Snake:
            case ProceduralEnemyKind.Turtle:
                // RASTREROS Y CAMINANTES COMPARTEN BANDA (ver `GroundDepth`).
                //
                // Estaban una banda más abajo para que una rata se viera
                // pasando por debajo de un goblin. El problema es que eso valía
                // SIEMPRE: una rata dos celdas más abajo —o sea, claramente
                // delante— también se dibujaba detrás. Dejar que la Y decida
                // arregla el caso que importa sin perder el otro: una rata
                // pegada a los pies de un goblin tiene la Y casi igual, y la de
                // abajo gana por poco, que es justo lo que se quería.
                GroundDepth.Apply(spriteRenderer);
                break;

            default:
                // Los que caminan ya estaban en esta banda; lo que les cambia
                // es el criterio de ancla (ver `GroundDepth`): dejan de
                // ordenarse por el medio del dibujo y pasan a hacerlo por
                // donde estan parados. Sin esto, un cuerpo alto le seguiria
                // ganando a uno bajo parado en la misma linea de piso solo por
                // ser mas alto.
                GroundDepth.Apply(spriteRenderer);
                break;
        }
    }

    private void Awake()
    {
        // INVISIBLE ADENTRO DE LA NIEBLA, y nada más que eso: la IA, los
        // colliders y el combate siguen exactamente igual (ver `FogCloak`).
        //
        // VA ACÁ Y NO EN CADA PREFAB porque esta clase ES el enemigo de este
        // juego: Goblin, Rata, Serpiente, Tortuga, Vampiro y hasta la Araña
        // (que le suma `SpiderAI` encima) pasan todos por este `Awake`. Una
        // sola línea cubre a todos los que hay y a los que vengan — que es lo
        // que se pidió: la invisibilidad es la regla, no la excepción.
        //
        // Las excepciones se declaran quitándolo: la Araña de Lava lo hace en
        // `SpiderAI.MakeLavaVariant` porque su propio fuego la delata igual.
        FogCloak.Ensure(gameObject);

        // Todos los enemigos (Goblin y el resto, todos en la capa "Goblin",
        // #9) dejan de colisionar FÍSICAMENTE entre sí — nunca hizo falta
        // que se empujaran de verdad (para eso ya está la separación por
        // steering de ApplySeparation, mucho más barata), y ese choque sólido
        // se volvía carísimo cuando muchos convergían apretados en un mismo
        // punto (ej. una retirada masiva hacia una sola Grieta, ver
        // WaveManager.RetreatAll) — Unity tenía que resolver físicamente
        // docenas de cuerpos superpuestos peleando por el mismo lugar, TODOS
        // los pasos de física, durante varios segundos — eso, no el
        // pathfinding, era la traba real. Sigue colisionando normal con el
        // jugador y las paredes (esto solo afecta la capa 9 contra sí misma).
        // Barato e idempotente (nomás pisa un bit) — se llama en cada Awake
        // sin guardia a propósito, así se re-establece solo después de
        // recargar la escena (R, o la puerta de salida de nivel) sin
        // depender de si Unity conserva o no esta configuración entre cargas.
        Physics2D.IgnoreLayerCollision(9, 9, true);

        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        animator = GetComponent<Animator>();
        deathSheetAnimator = GetComponent<GoblinDeathSheetAnimator>();
        // Sin Animator (ej. la Serpiente, que anima ciclando sprites
        // generados por código en vez de con un Animator Controller armado a
        // mano) — PlayAnim/SetAnimSpeed usan esto en su lugar.
        if (animator == null) proceduralAnimator = GetComponent<IEnemyAnimator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        // Antes de EnsureHealthBar/EnsureGroundShadow, que sacan su propio
        // orden de dibujado a partir de éste.
        ApplyCreatureSortingOrder();

        col = GetComponent<Collider2D>();
        hitFeedback = GetComponent<HitFeedback>();

        stuckCheckPosition = rb.position;
        stuckCheckTimer = stuckCheckInterval;
        lastPhysicsPosition = rb.position;

        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        health.OnDied.AddListener(HandleDied);
        reactionSheets = GetComponent<GoblinReactionSheets>();

        health.OnDamaged.AddListener(HandleTookDamage);

        hoverPhase = Random.Range(0f, Mathf.PI * 2f);

        EnsureHealthBar();
        EnsureGroundShadow();

        // Apuntable desde el primer cuadro. Hace falta para que los aliados
        // convertidos por la Flecha de Luz puedan elegirlo como objetivo (ver
        // `Targetable.FindNearestHostile`), y no cambia nada del comportamiento
        // viejo: `FindNearest`, que es la que usan los enemigos, descarta
        // explicitamente a los enemigos sin convertir.
        Targetable.Ensure(gameObject);

        if (wallsTilemap == null)
        {
            GameObject wallsObj = GameObject.Find("Tilemap");
            if (wallsObj != null) wallsTilemap = wallsObj.GetComponent<Tilemap>();
        }
        if (objectsTilemap == null)
        {
            GameObject objectsObj = GameObject.Find("Objects");
            if (objectsObj != null) objectsTilemap = objectsObj.GetComponent<Tilemap>();
        }
        if (holesTilemap == null)
        {
            GameObject holesObj = GameObject.Find("Tilemap - Holes");
            if (holesObj != null) holesTilemap = holesObj.GetComponent<Tilemap>();
        }

        obstacleTilemaps = new[] { wallsTilemap, objectsTilemap, holesTilemap };

        // Los huecos ahora se los pueden tragar (ver `EnemyHoleFall`). Se
        // agrega por codigo y no en cada prefab para que valga para TODOS los
        // enemigos de una, incluidos los que se agreguen manana.
        EnemyHoleFall.Ensure(gameObject);
        EnemyWallRecovery.Ensure(gameObject);

        // LA RATA SE PONE SU PROPIO COMPONENTE.
        //
        // Se mira el tipo de dibujo (`ProceduralEnemyKind.Rat`) en vez de
        // agregarlo a mano al prefab, por el mismo motivo que el resto de las
        // piezas que se agregan por codigo: asi vale para cualquier Rata que
        // exista hoy o manana, sin depender de que alguien se acuerde de
        // arrastrar el componente en el Editor.
        ProceduralSpriteAnimator kindSource = GetComponent<ProceduralSpriteAnimator>();

        // El Escarabajo que pasa a pelear ES una Rata por dentro (sale del
        // mismo Prefab, ver `RiftScarab.BecomeRat`): le toca la misma
        // agilidad, o se movería como una rata torpe y se notaría.
        if (kindSource != null
            && (kindSource.Kind == ProceduralEnemyKind.Rat
                || kindSource.Kind == ProceduralEnemyKind.Scarab))
        {
            RatAgility.Ensure(gameObject);
        }

        agility = GetComponent<RatAgility>();

        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject != null)
        {
            playerTarget = playerObject.GetComponent<Targetable>();
            playerAttack = playerObject.GetComponent<PlayerAttack>();
        }

        ApplyDifficultyScale();
    }

    /// <summary>Duplica una vez la vida base de los enemigos normales y aplica
    /// el escalado de daño, vida y velocidad de la dificultad elegida (ver
    /// `GameDifficulty`). Los jefes de Grieta omiten solo el nuevo x2.
    ///
    /// Se llama al despertar y al final de `ApplyStatOverride`: este último
    /// repone los valores crudos de la ronda, así que vuelve a aplicar el x2
    /// una sola vez a ese nuevo valor antes de la dificultad.</summary>
    /// <summary>Vuelve a aplicar la dificultad a un enemigo que YA está en el
    /// mapa. La llama `DifficultyApplier` cuando el jugador recién elige.
    ///
    /// Es seguro llamarla de más: el x2 tiene una marca propia para no
    /// acumularse y la escala de dificultad solo entra cuando corresponde.
    /// Así también se actualizan los enemigos que ya estaban en el mapa cuando
    /// el jugador eligió.</summary>
    public void ReapplyDifficulty()
    {
        ApplyDifficultyScale();
    }

    private void ApplyDifficultyScale()
    {
        // La presentación puede volver a llamar ApplyToWorld en una escena
        // cargada con dificultad guardada: Awake ya la aplicó al nacer. No
        // acumular el factor en esos dos caminos.
        if (difficultyScaleApplied && difficultyScaleAppliedFor == GameDifficulty.Current) return;

        float scale = GameDifficulty.EnemyScale;

        // Doble vida para enemigos normales en cualquier dificultad. Se
        // aplica una vez por cada valor base: ApplyStatOverride vuelve a
        // escribir la vida cruda de la ronda y reinicia esta marca. El jefe
        // de Grieta se instancia dentro del contexto de BossTierAssignment y
        // conserva su balance propio.
        if (health != null && !enemyHealthMultiplierApplied)
        {
            if (!BossTierAssignment.IsSpawningLastStandBoss)
            {
                int doubledHealth = Mathf.Max(1, Mathf.RoundToInt(
                    health.MaxHealth * GameDifficulty.EnemyHealthMultiplier));
                health.SetMaxHealth(doubledHealth);
            }

            enemyHealthMultiplierApplied = true;
        }

        if (!Mathf.Approximately(scale, 1f))
        {
            minAttackDamage = GameDifficulty.ScaleInt(minAttackDamage);
            maxAttackDamage = Mathf.Max(minAttackDamage, GameDifficulty.ScaleInt(maxAttackDamage));

            moveSpeed *= GameDifficulty.EnemySpeedScale;

            if (health != null) health.SetMaxHealth(GameDifficulty.ScaleInt(health.MaxHealth));
        }

        difficultyScaleApplied = true;
        difficultyScaleAppliedFor = GameDifficulty.Current;

        ApplyFloorScale();
        ApplySnakeStature();
    }

    // ====================== LA SERPIENTE GRANDE PESA MAS ======================
    //
    // Pedido: "haz que una serpiente de mayor tamanio tenga mas vida y cause
    // mas danio que una pequenia. La diferencia debe notarse jugando y crecer
    // de forma monotonica con el tamanio efectivo de la instancia".
    //
    // Hasta ahora las serpientes salian TODAS del mismo tamanio: el sorteo de
    // tamanios existia solo para la Rata (ver `RatAgility`). Asi que esto hace
    // las dos cosas a la vez — sortea el tamanio y lo hace valer.
    //
    // ====================== UN SOLO NUMERO PARA LAS TRES COSAS ======================
    //
    // Cuerpo, danio y vida se multiplican por el MISMO factor. Es la unica
    // forma de que el jugador pueda leer el peligro de un vistazo: una
    // serpiente que se ve un 45% mas grande pega un 45% mas fuerte y aguanta un
    // 45% mas. Con curvas distintas para cada cosa, el tamanio dejaria de
    // informar.
    //
    // ====================== EL CUERPO UNA VEZ, LOS STATS CADA VEZ ======================
    //
    // Y son DOS marcas, no una, porque son dos cosas con vidas distintas:
    //
    //  - `ApplyBodyScale` MULTIPLICA `transform.localScale`. Llamarlo dos veces
    //    deja una serpiente del doble de grande, asi que corre una sola vez en
    //    la vida del bicho.
    //  - La vida y el danio, en cambio, los PISA `ApplyStatOverride` con los
    //    valores crudos de la ronda cada vez que la oleada los reescribe. Esos
    //    hay que volver a ponerlos encima, igual que hacen la dificultad y el
    //    piso.
    //
    // Con una sola marca pasaba una de las dos cosas mal: o la serpiente crecia
    // en cada reescritura, o perdia su vida y su danio en la primera.
    //
    // El TAMANIO se sortea una sola vez y se guarda (`snakeStature`), asi que
    // nada de esto puede cambiarle el tamanio a una serpiente ya nacida.

    /// <summary>Los tamanios posibles. El 1 es la serpiente de siempre, con
    /// sus valores actuales intactos: las variantes nuevas son las dos de
    /// arriba.</summary>
    private static readonly float[] SnakeStatures = { 1f, 1.2f, 1.45f };

    private float snakeStature = -1f;
    private bool snakeBodyScaled;
    private bool snakeStatsScaled;

    /// <summary>Si es una serpiente ENEMIGA. La Cobra aliada queda afuera: al
    /// domarla, `CobraCompanion.Convert` DESTRUYE este componente, asi que de
    /// ahi en mas nada de esto puede correrle. La bandera de aliado cubre el
    /// otro camino, el de la flecha de luz, donde el componente sobrevive.</summary>
    private bool IsEnemySnake
    {
        get
        {
            if (isConvertedAlly) return false;

            ProceduralSpriteAnimator animator = GetComponent<ProceduralSpriteAnimator>();

            return animator != null && animator.Kind == ProceduralEnemyKind.Snake;
        }
    }

    private void ApplySnakeStature()
    {
        if (!IsEnemySnake) return;

        if (snakeStature < 0f) snakeStature = RollSnakeStature();

        // El 1 no cambia nada, y es el caso mas comun: ni se toca el cuerpo.
        if (Mathf.Approximately(snakeStature, 1f)) return;

        if (!snakeBodyScaled)
        {
            snakeBodyScaled = true;

            // Cuerpo, collider y danio de una: `ApplyBodyScale` ya escala el
            // golpe con el mismo factor.
            ApplyBodyScale(snakeStature);
            ScaleSnakeHealth();
            snakeStatsScaled = true;

            return;
        }

        if (snakeStatsScaled) return;
        snakeStatsScaled = true;

        // El cuerpo ya esta grande; lo que la ronda acaba de pisar es el danio
        // y la vida.
        minAttackDamage = Mathf.Max(1, Mathf.RoundToInt(minAttackDamage * snakeStature));
        maxAttackDamage = Mathf.Max(minAttackDamage,
            Mathf.RoundToInt(maxAttackDamage * snakeStature));

        ScaleSnakeHealth();
    }

    /// <summary>`SetMaxHealth` la deja llena, que es lo correcto para un
    /// enemigo que acaba de nacer, y la barra se arma leyendo `MaxHealth` — asi
    /// que muestra el total final y no el de antes de crecer.</summary>
    private void ScaleSnakeHealth()
    {
        if (health == null) return;

        health.SetMaxHealth(Mathf.Max(1,
            Mathf.RoundToInt(health.MaxHealth * snakeStature)));
    }

    /// <summary>El tamanio, sorteado con sesgo por ronda — mismo criterio que
    /// la Rata: en las primeras rondas solo salen normales, y las enormes
    /// recien aparecen cuando el jugador ya sabe lo que es una serpiente.</summary>
    private float RollSnakeStature()
    {
        RoundManager rounds = FindObjectOfType<RoundManager>();
        int round = rounds != null ? rounds.CurrentRound : 1;

        int highest = round <= 2 ? 0 : (round <= 5 ? 1 : SnakeStatures.Length - 1);

        return SnakeStatures[Random.Range(0, highest + 1)];
    }

    /// <summary>Y encima, lo que pesa el piso (ver `FloorProgression`).
    ///
    /// ====================== POR QUE ES UN PASO APARTE Y NO UN FACTOR MAS ======================
    ///
    /// Porque son dos preguntas distintas que se responden en momentos
    /// distintos: la dificultad la elige el jugador y puede cambiar en pleno
    /// juego (la presentacion vuelve a llamar a `ApplyToWorld`), mientras que
    /// el piso no cambia mientras el piso dura. Metidos en el mismo factor,
    /// la marca de "ya lo aplique" de la dificultad decidiria tambien por el
    /// piso, y al reelegir dificultad el piso se aplicaria dos veces.
    ///
    /// Cada uno con su marca, cada uno una sola vez. En el piso 1 no hace
    /// nada: el factor es 1 exacto.
    private bool floorScaleApplied;
    private int floorScaleAppliedFor = -1;

    private void ApplyFloorScale()
    {
        int floor = FloorProgression.Floor;
        if (floorScaleApplied && floorScaleAppliedFor == floor) return;

        floorScaleApplied = true;
        floorScaleAppliedFor = floor;

        float scale = FloorProgression.EnemyScale;
        if (Mathf.Approximately(scale, 1f)) return;

        minAttackDamage = FloorProgression.ScaleInt(minAttackDamage);
        maxAttackDamage = Mathf.Max(minAttackDamage, FloorProgression.ScaleInt(maxAttackDamage));

        moveSpeed *= FloorProgression.SpeedScale;

        if (health != null) health.SetMaxHealth(FloorProgression.ScaleInt(health.MaxHealth));
    }

    private static Sprite solidPixelSprite;

    /// <summary>Sprite de 1x1 blanco opaco generado por código, reusado para
    /// cualquier barra de vida armada acá — el tinte de verdad lo pone el
    /// SpriteRenderer.color de cada barra, este solo hace falta como base.</summary>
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

    /// <summary>Ovalo sólido pixeleado a los pies — igual criterio que
    /// `Sombra` de arriba: apagada por defecto, un hijo nuevo por Prefab que
    /// la tenga tildada. Es un hijo normal (sin ningún sistema propio de
    /// "quedate en el piso mientras el cuerpo flota", como sí tiene el
    /// Centro de Energía) — acá alcanza con que siga al cuerpo tal cual,
    /// la DISTANCIA fija (Y Offset) ya es lo que vende "está más arriba del
    /// piso" en el Vampiro. Reusa automáticamente el tamaño/posición si el
    /// jefe de "último intento de defensa" agranda este GameObject entero
    /// (ApplyLastStandBuff): al ser un hijo, la escala local se multiplica
    /// sola con la del padre, sin tocar nada acá.</summary>
    private void EnsureGroundShadow()
    {
        if (!hasGroundShadow) return;
        if (transform.Find("Sombra") != null) return;

        GameObject shadowObj = new GameObject("Sombra");
        shadowObj.transform.SetParent(transform, false);
        shadowObj.transform.localPosition = new Vector3(0f, -groundShadowYOffset, 0f);
        shadowObj.transform.localScale = new Vector3(groundShadowWidth, groundShadowHeight, 1f);

        SpriteRenderer shadowSpriteRenderer = shadowObj.AddComponent<SpriteRenderer>();
        shadowSpriteRenderer.sprite = GetGroundShadowSprite();
        shadowSpriteRenderer.color = groundShadowColor;
        shadowSpriteRenderer.sortingOrder = (spriteRenderer != null ? spriteRenderer.sortingOrder : 0) - 1;

        // Mismo arreglo que el jugador: pegado a un muro que esta abajo, el
        // desfase fijo cae dentro del ladrillo.
        GroundShadowHug.Attach(shadowObj.transform);
    }

    private static Sprite groundShadowSprite;

    /// <summary>Mismo generador que `EnergyCenterEffects.GetShadowSprite` —
    /// duplicado acá a propósito en vez de compartido (mismo criterio que
    /// ya usan los demás generadores de sprite de este proyecto, cada uno
    /// vive en su propio archivo): un disco blanco sólido, SIN degradado ni
    /// antialiasing, en una textura chica con `FilterMode.Point` — el borde
    /// sale en escalones a propósito, para leerse "pixeleado" como la sombra
    /// del jugador en vez de una mancha difusa de render 3D. Se tiñe con
    /// `groundShadowColor` al asignarlo, y la escala no uniforme del padre
    /// lo achata a óvalo.</summary>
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

    /// <summary>Si el Prefab no trae ya su propia barra armada a mano (busca
    /// cualquier WorldHealthBar entre los hijos, como el "GoblinBarFill" que
    /// ya tiene Goblin.prefab), arma una idéntica por código: mismo color,
    /// mismo tamaño relativo, mismo criterio de "se achica desde el centro
    /// según % de vida" (WorldHealthBar.UpdateBar) — para que un enemigo
    /// nuevo (la Serpiente) salga con barra de vida sin necesitar ningún
    /// paso extra en el Editor.
    ///
    /// "Health Bar Size"/"Health Bar Offset" SIEMPRE representan el tamaño
    /// FINAL en el mundo (así todos los enemigos terminan con la barra del
    /// mismo tamaño en pantalla, sea cual sea su propia escala) — como esta
    /// barra se cuelga como HIJA de este Transform, Unity multiplica su
    /// escala local por la del padre para calcular el tamaño final; acá se
    /// divide por la escala del padre ANTES de asignarla como local
    /// (`transform.lossyScale`, la escala de MUNDO real, no solo la de este
    /// nivel — cubre cualquier padre en 2x, 0.5x, lo que sea) para que esa
    /// multiplicación de Unity termine dando siempre el mismo resultado,
    /// sin tener que ir ajustando el valor a mano por Prefab según su
    /// propia escala (eso fue justo lo que salió mal la primera vez con el
    /// Goblin Espada/de Fuego, que están en 2x).</summary>
    private void EnsureHealthBar()
    {
        if (!autoCreateHealthBarIfMissing) return;
        if (GetComponentInChildren<WorldHealthBar>() != null) return;

        BuildHealthBar(1f, healthBarOffset);
    }

    /// <summary>Tira la barra que haya y arma una nueva, con la escala que el
    /// cuerpo tiene AHORA.
    ///
    /// POR QUE HACE FALTA. La barra se arma en `Awake` y su tamaño se calcula
    /// dividiendo por la escala del cuerpo en ESE momento, justamente para que
    /// todos los enemigos terminen con la barra del mismo tamaño en pantalla
    /// sin importar cuánto mida cada uno. La cuenta es correcta — mientras
    /// nadie le cambie la escala al cuerpo DESPUES.
    ///
    /// Y eso es exactamente lo que hace la Araña: se clona del Goblin Espada
    /// (escala 2), y `SpiderSpawner.Dress` le pone la suya (0.88) una vez que
    /// el `Awake` ya pasó. La barra quedaba calculada para un cuerpo que medía
    /// más del doble: 44% del ancho que le tocaba, y pegada al cuerpo en vez de
    /// por encima, porque el desplazamiento se encoge igual. En una enemiga ya
    /// chica, eso no es "una barra chiquita", es "no hay barra".
    ///
    /// SE REHACE EN VEZ DE REESCALARSE porque `WorldHealthBar` se guarda el
    /// ancho de barra llena al configurarse y lo usa como base para pintar el
    /// porcentaje: tocarle la escala desde afuera se lo pisa el primer golpe
    /// que reciba. Rehacerla deja una sola verdad.
    ///
    /// `sizeMultiplier` es para los que tienen que llamar la atención: una
    /// barra más grande es la forma más barata de decir "esta no es como las
    /// otras" antes de que el jugador le pegue una sola vez.</summary>
    public void RebuildHealthBar(float sizeMultiplier, Vector2 worldOffset)
    {
        // ====================== SE BORRAN TODAS, NO LA PRIMERA ======================
        //
        // Buscaba UNA con `GetComponentInChildren`, y eso dejaba pasar dos
        // casos que en el jefe melee se daban juntos: que hubiera mas de una,
        // y que alguna fuera una barra del Prefab SIN el componente
        // `WorldHealthBar` — invisible para esa busqueda, asi que se armaba
        // otra al lado y quedaban las dos. Esa era la barra de mas que salia
        // con el tamanio y la posicion equivocados.
        //
        // Ahora se barre por componente Y por nombre. `BuildHealthBar` las
        // llama siempre "HealthBarFill", asi que el nombre alcanza para
        // reconocer tambien a las que vienen armadas a mano.
        //
        // Inmediato y no diferido: `Destroy` normal recién borra al final del
        // cuadro, así que la barra vieja seguiría acá cuando armemos la nueva y
        // quedarían las dos puestas.
        WorldHealthBar[] existing = GetComponentsInChildren<WorldHealthBar>(true);
        for (int i = 0; i < existing.Length; i++)
        {
            if (existing[i] != null) DestroyImmediate(existing[i].gameObject);
        }

        Transform leftover = transform.Find("HealthBarFill");
        if (leftover != null) DestroyImmediate(leftover.gameObject);

        // Y el fondo, que es hermano del relleno y no hijo (ver
        // `BuildHealthBar`): sin esto quedarian fondos apilados.
        Transform leftoverBack = transform.Find("HealthBarBack");
        if (leftoverBack != null) DestroyImmediate(leftoverBack.gameObject);

        BuildHealthBar(sizeMultiplier, worldOffset);
    }

    /// <summary>Coloca la barra por encima del sprite visible. Se usa en los
    /// jefes que salen de una Grieta, cuyo cuerpo ocupa más espacio que un
    /// enemigo normal y puede tapar una barra colocada con el offset común.</summary>
    /// <summary>Cuanto despega la barra de la coronilla, en unidades de
    /// mundo. Un cuarto de losa: lo pedido es "por encima de la cabeza pero
    /// no tanto".</summary>
    private const float BossBarClearance = 0.25f;

    /// <summary>El fondo de las barras de vida. El mismo casi-negro de las
    /// dos barras del Lazo (`LassoStatusBars.BackColor`): que todas las
    /// barras del juego compartan fondo es lo que las hace leerse como la
    /// misma clase de informacion.</summary>
    private static readonly Color HealthBarBackColor =
        new Color(0.06f, 0.05f, 0.10f, 0.82f);

    public void PlaceHealthBarAboveBody(float clearance)
    {
        // ====================== SE MIDE EL CUERPO, Y NADA MAS ======================
        //
        // Esto tomaba el MAYOR entre la coronilla y el `healthBarOffset` del
        // Prefab. Y ese offset esta calculado para un goblin normal, a la
        // escala de un goblin normal: en un jefe —mas grande, y encima
        // reescalado despues del Awake— ganaba el offset y la barra terminaba
        // flotando casi una losa arriba de la cabeza. Era el defecto
        // reportado.
        //
        // El metodo existe justamente para colocarla contra el cuerpo REAL,
        // asi que el offset del Prefab no tiene voz aca. Si no hay sprite del
        // que medir, entonces si: es el unico dato que queda.
        if (spriteRenderer == null)
        {
            RebuildHealthBar(1f, healthBarOffset);
            return;
        }

        float topY = spriteRenderer.bounds.max.y - transform.position.y;
        float gap = clearance > 0f ? clearance : BossBarClearance;

        RebuildHealthBar(1f, new Vector2(healthBarOffset.x, topY + gap));
    }

    /// <summary>El armado en sí. No mira `autoCreateHealthBarIfMissing`: esa
    /// bandera contesta "¿hay que ponerle una si no la trae?", y quien llama
    /// acá ya decidió que quiere una.</summary>
    private void BuildHealthBar(float sizeMultiplier, Vector2 worldOffset)
    {
        Vector3 lossy = transform.lossyScale;
        float scaleX = Mathf.Abs(lossy.x) > 0.0001f ? lossy.x : 1f;
        float scaleY = Mathf.Abs(lossy.y) > 0.0001f ? lossy.y : 1f;

        GameObject barObj = new GameObject("HealthBarFill");
        barObj.layer = gameObject.layer;
        barObj.transform.SetParent(transform, false);
        barObj.transform.localPosition = new Vector3(worldOffset.x / scaleX, worldOffset.y / scaleY, -2f);

        barObj.transform.localScale = new Vector3(
            healthBarSize.x * sizeMultiplier / scaleX,
            healthBarSize.y * sizeMultiplier / scaleY,
            1f);

        SpriteRenderer barRenderer = barObj.AddComponent<SpriteRenderer>();
        barRenderer.sprite = GetSolidPixelSprite();
        barRenderer.color = healthBarColor;
        barRenderer.sortingOrder = (spriteRenderer != null ? spriteRenderer.sortingOrder : 0) + 2;

        // ====================== EL FONDO OSCURO ======================
        //
        // Sin el, una barra a la mitad son "cuatro pixeles de color" y no hay
        // forma de saber cuanto es la mitad DE QUE: falta la referencia del
        // largo total. Con el fondo, el hueco que deja el relleno al
        // vaciarse es la informacion.
        //
        // Va como HERMANO y no como hijo del relleno, porque el relleno se
        // encoge y se corre (ver `WorldHealthBar.UpdateBar`) y arrastraria al
        // fondo con el. Y nace ANTES para quedar por debajo.
        GameObject backObj = new GameObject("HealthBarBack");
        backObj.layer = gameObject.layer;
        backObj.transform.SetParent(barObj.transform.parent, false);
        backObj.transform.localPosition = barObj.transform.localPosition;
        backObj.transform.localScale = barObj.transform.localScale;

        SpriteRenderer backRenderer = backObj.AddComponent<SpriteRenderer>();
        backRenderer.sprite = GetSolidPixelSprite();
        backRenderer.color = HealthBarBackColor;
        backRenderer.sortingOrder = barRenderer.sortingOrder - 1;

        // Y se va con el relleno: `RebuildHealthBar` borra por nombre, asi
        // que el fondo se llama como para que lo encuentre.
        backObj.transform.SetSiblingIndex(barObj.transform.GetSiblingIndex());

        WorldHealthBar bar = barObj.AddComponent<WorldHealthBar>();
        bar.Setup(health, barObj.transform);
    }

    /// <summary>Fuentes de daño que son el Centro de Energía CONTRAATACANDO
    /// al enemigo que lo está atacando a él (sus 4 defensas con daño
    /// directo — Daga del Centro, Contragolpe Eléctrico, Barrera de
    /// Espinas, Vampiro Guardia; Golpe Congelante y Campo de Ralentización
    /// no infligen daño, así que ni hace falta listarlas). El aggro NO
    /// tiene que dispararse con estas: que el Centro se defienda solo no es
    /// "me está atacando el jugador", y antes sí lo contaba — un goblin
    /// atacando al Centro, apenas el Centro le devolvía el golpe, soltaba
    /// el Centro y se iba derecho al jugador, que no tiene sentido (el
    /// jugador ni lo tocó).</summary>
    private static readonly HashSet<string> EnergyCenterCounterAttackSources = new HashSet<string>
    {
        "Daga del Centro",
        "Contragolpe Eléctrico",
        "Barrera de Espinas",
        "Vampiro Guardia",
    };

    private void HandleTookDamage(int amount, Vector2 sourcePosition)
    {
        if (isDead) return;

        // ====================== Y SE LE VE EL GOLPE ======================
        //
        // Solo si esta mirando hacia abajo: es la unica direccion dibujada, y
        // darlo vuelta para mostrar el golpe seria peor que no mostrarlo. Ver
        // `GoblinReactionSheets`.
        if (reactionSheets != null) reactionSheets.PlayHurt(FacingDownForReaction);

        // LA PRIORIDAD #1 DE UN ALIADO ES DEFENDERSE, y va antes que todo lo
        // demas de este metodo: lo reportado es un convertido al que estaban
        // golpeando y que igual se iba contra otro enemigo lejano.
        if (isConvertedAlly) NoteAllyWasAttacked(sourcePosition);
        if (EnergyCenterCounterAttackSources.Contains(health.LastDamageSourceName)) return;

        // SI ESTA ATACANDO UN CENTRO DE ENERGIA, aguanta unos cuantos golpes
        // antes de darse vuelta (cuantos lo decide la dificultad, ver
        // `GameDifficulty.GetHitsBeforeLeavingEnergyCenter`).
        //
        // Antes bastaba UNO: un flechazo y el enemigo soltaba el Centro. Eso
        // hacia que defender no tuviera decision — alcanzaba con repartir
        // flechazos sin mirar. Ahora el jugador tiene que elegir entre seguir
        // castigando al que esta rompiendo el Centro o atender lo suyo.
        //
        // El umbral se sortea UNA vez por racha y no en cada golpe: sorteandolo
        // cada vez, el enemigo se daria vuelta en cuanto saliera un 1, y el
        // rango no significaria nada.
        if (IsAttackingEnergyCenter())
        {
            if (hitsWhileOnCenterLimit <= 0) hitsWhileOnCenterLimit = GameDifficulty.GetHitsBeforeLeavingEnergyCenter();

            hitsWhileOnCenter++;

            if (hitsWhileOnCenter < hitsWhileOnCenterLimit) return;
        }

        ResetEnergyCenterPatience();
        aggroTimer = aggroDuration;
    }

    /// <summary>Un aliado convertido acaba de recibir un golpe: se queda con
    /// el agresor por `AllySelfDefenseSeconds`.
    ///
    /// SOLO CUENTA EL GOLPE DE UN ENEMIGO. Una flecha perdida del jugador no
    /// tiene por que mandar al aliado a buscar a nadie — se descarta con
    /// `PlayerMelee.IsManualPlayerAttack`, el mismo embudo que usan la coneja
    /// y la caida al hueco para preguntar lo mismo.
    ///
    /// EL AGRESOR SE DEDUCE DE LA POSICION del golpe y no de su nombre:
    /// `Health` guarda de donde vino el daño, y el hostil mas cercano a ese
    /// punto es quien pego. Sirve igual para el que pega cuerpo a cuerpo y
    /// para el que dispara, porque la posicion es la del proyectil.</summary>
    private void NoteAllyWasAttacked(Vector2 sourcePosition)
    {
        if (PlayerMelee.IsManualPlayerAttack(health.LastDamageSourceName)) return;

        Targetable attacker = Targetable.FindNearestHostile(sourcePosition, transform);
        if (attacker == null) return;

        selfDefenseTarget = attacker;
        selfDefenseTimer = AllySelfDefenseSeconds;
    }

    /// <summary>Si en este momento su objetivo es un Centro de Energia.</summary>
    private bool IsAttackingEnergyCenter()
    {
        return currentTarget != null && currentTarget.CompareTag("EnergyCenter");
    }

    /// <summary>Borra la cuenta de golpes aguantados y vuelve a sortear el
    /// umbral la proxima vez. Se llama al girarse hacia el jugador y al cambiar
    /// de objetivo: la paciencia es por racha, no de por vida — si vuelve a
    /// atacar un Centro mas tarde, vuelve a aguantar.</summary>
    private void ResetEnergyCenterPatience()
    {
        hitsWhileOnCenter = 0;
        hitsWhileOnCenterLimit = 0;
    }

    /// <summary>Soltar la casilla reservada es obligatorio: una reserva sin
    /// dueno le tapa el lugar a los vivos para siempre, y el sintoma seria
    /// exactamente el bug que esto viene a arreglar — enemigos amontonados
    /// porque "no hay lugar" alrededor de un jugador que esta solo.</summary>
    private void OnDisable()
    {
        ClearAttackBlocker();
        GridCrowding.Release(this);
        hasApproachSlot = false;
    }

    private void FixedUpdate()
    {
        if (!syncWalkAnimationToMovement || isDead || rb == null) return;

        Vector2 position = rb.position;
        actualMovementSpeed = Vector2.Distance(lastPhysicsPosition, position) / Time.fixedDeltaTime;
        lastPhysicsPosition = position;
    }

    private void LateUpdate()
    {
        if (!syncWalkAnimationToMovement || isDead || rb == null)
            return;

        if (currentState != "Walk_Down" && currentState != "Walk_Up" && currentState != "Walk_Side")
            return;

        float movementSpeed = Mathf.Min(actualMovementSpeed, rb.velocity.magnitude);
        float animationCycleDuration = GetCurrentWalkAnimationCycleDuration();

        // Un ciclo de caminata por unidad recorrida: los enemigos que van más
        // lento también mueven las patas más lento, y los rápidos no patinan.
        float animationSpeed = movementSpeed < 0.03f
            ? 0f
            : Mathf.Clamp(movementSpeed * animationCycleDuration, 0f, 3.5f);

        SetAnimSpeed(animationSpeed);
    }

    private float GetCurrentWalkAnimationCycleDuration()
    {
        if (animator != null)
        {
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.length > 0.01f)
                return state.length;
        }

        if (proceduralAnimator is SpriteSheetAnimator spriteSheetAnimator)
            return spriteSheetAnimator.CurrentCycleDuration;

        return 1f;
    }

    private Targetable GetMirageTarget()
    {
        if (isConvertedAlly || !MirageArrowDecoy.AnyActive)
        {
            mirageTarget = null;
            nextMirageSearchTime = 0f;
            return null;
        }

        if (Time.time >= nextMirageSearchTime)
        {
            nextMirageSearchTime = Time.time + 0.18f;
            mirageTarget = GetComponent<LastStandBossIdentity>() == null
                ? MirageArrowDecoy.FindTarget(transform.position)
                : null;
        }

        return mirageTarget != null && mirageTarget.isActiveAndEnabled ? mirageTarget : null;
    }

    private void Update()
    {
        if (isDead) return;

        // El fuego propagado caduca con tiempo de juego y sigue avanzando aun
        // si otra habilidad controla temporalmente el movimiento del enemigo.
        UpdateFireWalkerState();

        if (freezeOnHitCooldownTimer > 0f) freezeOnHitCooldownTimer -= Time.deltaTime;

        if (freezeTimer > 0f)
        {
            freezeTimer -= Time.deltaTime;
            if (freezeTimer < 0f) freezeTimer = 0f;

            if (freezeRampRemaining > 0f)
            {
                freezeRampRemaining -= Time.deltaTime;
                if (freezeRampRemaining < 0f) freezeRampRemaining = 0f;
            }
        }

        if (hitFeedback != null) hitFeedback.SetFreezeAmount(GetFreezeProgress());

        // EL HIELO CORRE AUNQUE OTRO TENGA EL VOLANTE. Esta salida quedo DESPUES
        // del congelamiento, y antes estaba arriba de todo: mientras una
        // habilidad de jefe toma control del movimiento, `movementSuppressed`
        // queda en true varios segundos, y con el `return` arriba el
        // congelamiento no avanzaba ni un frame. Se quedaba clavado en el avance
        // que tenia, el tinte celeste dejaba de profundizarse, y el jefe nunca
        // llegaba a contar como congelado del todo — asi que nada podia
        // cortarle la embestida. El veneno y el fuego nunca dependieron de esto;
        // el hielo tampoco deberia.
        if (movementSuppressed) return;

        // Atrapado por un vórtice: el remolino le escribe la posición él
        // mismo desde su FixedUpdate (ver MoveWhileVortexCaught), así que acá
        // no hay nada que hacer más que asegurarse de que NADA le toque la
        // velocidad — cualquier resto de velocidad se integraría entre un
        // paso del vórtice y el siguiente, y saldría corriéndose de la
        // espiral. Va antes que todo lo demás (congelamiento, vuelta al
        // piso, knockback, pathfinding) porque el vórtice manda sobre todo.
        if (isVortexCaught)
        {
            rb.velocity = Vector2.zero;
            return;
        }

        if (IsFullyFrozen())
        {
            rb.velocity = Vector2.zero;
            SetAnimSpeed(0f);
            return;
        }

        if (isReturningToFloor)
        {
            UpdateReturnToFloor();
            return;
        }

        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.deltaTime;
            rb.velocity = knockbackVelocity;
            return;
        }

        if (isRetreating)
        {
            UpdateRetreat();
            return;
        }

        // Las estrellas del Ninja del Sol. Van DESPUÉS del empujón, del
        // congelamiento y de la retirada —los tres le sacan el control por
        // motivos más fuertes— y ANTES de perseguir y atacar, que es
        // justamente lo que vienen a desacomodar. Ver `UpdateSunNinja`.
        if (UpdateSunNinja()) return;

        // Va acá: después del empujón y del congelamiento (que mandan sobre
        // todo) pero antes de perseguir, porque mientras dura el quite el
        // enemigo deja de ir hacia su objetivo.
        if (UpdateDodge()) return;

        if (aggroTimer > 0f)
        {
            aggroTimer -= Time.deltaTime;
        }

        attackTimer -= Time.deltaTime;
        pathRecalcTimer -= Time.deltaTime;

        Targetable distraction = GetMirageTarget();
        bool hasDistraction = distraction != null;
        if (hasDistraction != pursuingMirage || (hasDistraction && currentTarget != distraction))
        {
            pursuingMirage = hasDistraction;
            currentTarget = distraction;
            path = null;
            lastPathFindFailed = false;
            pathRecalcTimer = 0f;
            ClearAttackBlocker();
            ResetEnergyCenterPatience();
        }

        // Mientras está plantado rompiendo una barrera (ya llegó y le pega),
        // NO se recalcula por "camino consumido" (el path corto hasta la
        // barrera ya se gastó) — solo se reevalúa cada Path Recalc Interval.
        // Sin esto, correría dos búsquedas A* por FRAME. Y esa reevaluación
        // periódica es justo lo que le permite abandonar la barrera si
        // mientras tanto se abrió una ruta más corta hacia su objetivo real.
        bool attackingBarricade = HasBlockerTarget;
        bool arrivedAtBarricade = attackingBarricade
            && Vector2.Distance(transform.position, attackBarricade.ClosestPoint(transform.position)) <= barricadeAttackRange;
        bool currentTargetDisabled = currentTarget != null && !currentTarget.isActiveAndEnabled;

        // Y SI EL OBJETIVO SE VOLVIO INTOCABLE, se recalcula YA.
        //
        // `Targetable.FindNearest` ya deja fuera de la lista a lo que esta
        // bajo inmunidad de respawn, asi que tarde o temprano este enemigo se
        // iria a otra cosa. Pero "tarde o temprano" es hasta un `Path Recalc
        // Interval` entero, y la inmunidad dura pocos segundos: esperar un
        // ciclo significa quedarse plantado pegandole al aire justo durante
        // la mitad de la ventana.
        //
        // Forzando el recalculo en el mismo cuadro, el enemigo se va al
        // siguiente objetivo valido —tipicamente un aliado convertido por
        // Flecha de Luz, que es a quien ignoraba— sin pausa visible.
        bool currentTargetImmune = currentTarget != null
            && RespawnImmunity.IsActiveFor(currentTarget.GetComponent<Health>());

        currentTargetDisabled = currentTargetDisabled || currentTargetImmune;
        bool shouldRecalc = currentTargetDisabled || (arrivedAtBarricade
            ? pathRecalcTimer <= 0f
            : (path == null || pathIndex >= path.Count || pathRecalcTimer <= 0f));

        // --- Elegir el objetivo REAL (jugador / centro de energía / el más
        // cercano). currentTarget SIEMPRE es el objetivo de verdad — nunca se
        // pisa con una barrera; romper una barrera es un desvío aparte
        // (attackBarricade), así que apenas la rompe sigue con este objetivo. ---
        if (hasDistraction)
        {
            // Reutiliza la persecución y el ataque normales mientras dura el engaño.
            currentTarget = distraction;
        }
        else if (isConvertedAlly)
        {
            if (selfDefenseTimer > 0f) selfDefenseTimer -= Time.deltaTime;

            // El compromiso se cae si el agresor murio o cambio de bando:
            // perseguir a un aliado seria peor que no defenderse.
            if (selfDefenseTarget != null)
            {
                GoblinAI attackerAi = selfDefenseTarget.GetComponent<GoblinAI>();

                if (!selfDefenseTarget.isActiveAndEnabled
                    || (attackerAi != null && attackerAi.IsConvertedAlly))
                {
                    selfDefenseTarget = null;
                    selfDefenseTimer = 0f;
                }
            }

            // ============ DEFENDERSE GANA SIEMPRE ============
            //
            // Y GANA EN EL ACTO, sin esperar a `shouldRecalc`. Esa espera es
            // justo lo reportado: el aliado se quedaba comprometido con un
            // enemigo lejano mientras otro le pegaba al lado, porque el
            // blanco solo se revisaba al tocar recalculo de camino.
            if (selfDefenseTarget != null && selfDefenseTimer > 0f)
            {
                if (currentTarget != selfDefenseTarget)
                {
                    currentTarget = selfDefenseTarget;
                    path = null;
                }
            }
            else if (shouldRecalc)
            {
                // Ya nadie lo golpea: vuelve a la prioridad de siempre, el
                // hostil mas cercano. Y el aggro no aplica — que le peguen no
                // lo hace volver con los suyos.
                Targetable newTarget = Targetable.FindNearestHostile(transform.position, transform);
                if (newTarget != currentTarget)
                {
                    currentTarget = newTarget;
                    path = null;
                }
            }
        }
        else if (isAssaultMode)
        {
            // Ronda de Asalto: prioriza los centros de energía y no le importa
            // el aggro. Si todos están temporalmente fuera del mundo (por
            // ejemplo, dentro de un minijuego), busca otro blanco disponible
            // para que la horda no se quede inmóvil.
            if (shouldRecalc)
            {
                Targetable newTarget = Targetable.FindNearestEnergyCenter(transform.position, !isRangedAttacker);
                if (newTarget == null)
                    newTarget = Targetable.FindNearest(transform.position, !isRangedAttacker);

                if (newTarget != currentTarget)
                {
                    currentTarget = newTarget;
                    path = null;
                    lastPathFindFailed = false;
                    pathRecalcTimer = 0f;
                }
            }
        }
        else if (TryDefendRift(shouldRecalc))
        {
            // Ya quedo puesto el objetivo adentro (un aliado encima de una
            // Grieta propia). Va ACA, antes del aggro, porque defender el
            // portal gana incluso contra "me acaba de flechar el jugador": lo
            // que el aliado esta rompiendo es de donde salen todos.
        }
        else if (aggroTimer > 0f && !WallWalkState.IsActive)
        {
            // La condicion de la pared va ACA ADEMAS de en `FindNearest`: el
            // aggro por haber recibido un flechazo pone al jugador de objetivo
            // sin pasar por la busqueda del mas cercano, asi que sin esto
            // bastaba con que el jugador disparara desde la pared para que
            // todos volvieran a perseguirlo — justo lo que el estado dice que
            // no pasa.
            if (currentTarget != playerTarget)
            {
                currentTarget = playerTarget;
                path = null;
            }
        }
        else if (shouldRecalc)
        {
            Targetable newTarget = Targetable.FindNearest(transform.position, !isRangedAttacker);
            if (newTarget != currentTarget)
            {
                currentTarget = newTarget;
                path = null;

                ResetEnergyCenterPatience();
            }
        }

        if (currentTarget == null || !currentTarget.isActiveAndEnabled)
        {
            currentTarget = null;
            rangedPathTarget = null;
            lastRangedLineBlocked = false;
            rangedPathHasNoFiringPoint = false;
            ClearAttackBlocker();

            // ACA ESTABA EL CONGELAMIENTO: `rb.velocity = Vector2.zero` y
            // afuera. Ver `GuardPatrol`.
            GuardPatrol();
            return;
        }

        // HAY OBJETIVO: la guardia se corta en UN solo lugar, y es este. Todas
        // las ramas que asignan objetivo pasan por acá abajo, así que no hay
        // forma de volver al combate con un paseo a medio terminar colgado.
        if (patrolling) StopGuardPatrol();

        Vector2 myPos = transform.position;
        Vector2 realTargetPos = currentTarget.transform.position;

        bool rangedTargetChanged = isRangedAttacker && rangedPathTarget != currentTarget;
        if (rangedTargetChanged)
        {
            rangedPathTarget = currentTarget;
            lastRangedLineBlocked = false;
            rangedPathHasNoFiringPoint = false;
            lastPathFindFailed = false;
            pathRecalcTimer = 0f;
            shouldRecalc = true;
        }

        bool projectileLineBlocked = isRangedAttacker &&
            Vector2.Distance(myPos, realTargetPos) <= attackRange &&
            Physics2D.Linecast(myPos, realTargetPos, projectileObstacleLayerMask);
        bool lostRangedLineOfSight = projectileLineBlocked && !lastRangedLineBlocked;
        lastRangedLineBlocked = projectileLineBlocked;

        if (projectileLineBlocked && Vector2.Distance(myPos, realTargetPos) <= attackRange &&
            path != null && pathIndex >= path.Count)
        {
            // El punto de tiro pudo quedar detrás del margen de llegada del
            // waypoint. En ese caso, esperar el siguiente intervalo antes de
            // volver a buscar evita reconstruir la misma ruta cada frame.
            rangedPathHasNoFiringPoint = true;
        }

        // Perder la línea de tiro invalida la ruta actual una sola vez. Si una
        // ruta termina sin hallar punto de disparo, se conserva el backoff y
        // se reintenta al vencer pathRecalcTimer, no cada frame.
        if (lostRangedLineOfSight)
        {
            pathRecalcTimer = 0f;
            shouldRecalc = true;
        }
        if (!projectileLineBlocked) rangedPathHasNoFiringPoint = false;

        bool rangedRetryDeferred = isRangedAttacker && rangedPathHasNoFiringPoint &&
            pathRecalcTimer > 0f && !rangedTargetChanged && !lostRangedLineOfSight;
        if (rangedRetryDeferred && (path == null || pathIndex >= path.Count))
            shouldRecalc = false;

        // "shouldRecalc" solo por "path == null" se queda en true PARA SIEMPRE
        // mientras el objetivo siga inalcanzable — sin el backoff aparte, se
        // reintentaría la búsqueda cara cada frame (ver failedPathRetryDelay).
        bool blockedByRecentFailure = lastPathFindFailed && pathRecalcTimer > 0f;

        if (shouldRecalc && !blockedByRecentFailure)
        {
            UpdateApproachSlot(myPos, ref realTargetPos);

            RecomputePathTowards(myPos, hasApproachSlot ? approachStand : realTargetPos);

            if (isRangedAttacker && projectileLineBlocked &&
                Vector2.Distance(myPos, realTargetPos) <= attackRange && !HasBlockerTarget)
            {
                bool foundFiringPoint = TrimPathAtVisibleFiringPoint(realTargetPos);
                rangedPathHasNoFiringPoint = !foundFiringPoint;

                if (!foundFiringPoint && path != null)
                {
                    // La ruta es transitable, pero no ofrece ahora una casilla
                    // de tiro dentro del alcance y con visión. Avanza con
                    // control y vuelve a evaluarla tras el intervalo normal.
                    pathRecalcTimer = Mathf.Max(pathRecalcTimer, pathRecalcInterval);
                }
            }

            // A LA CASILLA NO SE LLEGA: se suelta y se va derecho al objetivo.
            // Puede pasar con una vecina al otro lado de una pared, o separada
            // por una Barricada. Amontonado se ve mal; parado esperando un
            // camino que no existe se ve roto, y ademas es justo lo que habia
            // que evitar.
            if (hasApproachSlot && lastPathFindFailed)
            {
                GridCrowding.Release(this);
                hasApproachSlot = false;
                RecomputePathTowards(myPos, realTargetPos);
            }

            // El A* devuelve CENTROS de celda, asi que el ultimo paso pierde el
            // lugar que le tocaba adentro de la casilla compartida. Se lo
            // devuelve aca: el punto sigue siendo de la misma casilla, lo unico
            // que cambia es donde exactamente se planta.
            if (hasApproachSlot && !HasBlockerTarget && path != null && path.Count > 0)
            {
                path[path.Count - 1] = approachStand;
            }
        }

        // --- Si en ese recálculo decidió romper una barrera, ELLA es su
        // blanco por ahora (sin perder de vista el objetivo real). ---
        if (HasBlockerTarget)
        {
            // El punto mas cercano del bloqueador, no su transform: una Reja de
            // Hierro mide hasta ocho celdas y su transform esta en una punta.
            // Ver `IPathBlocker.ClosestPoint`.
            Vector2 barricadePos = attackBarricade.ClosestPoint(myPos);

            if (Vector2.Distance(myPos, barricadePos) <= barricadeAttackRange)
            {
                if (animateWhileStationary) HoverInPlace();
                else rb.velocity = Vector2.zero;
                SetFacing((barricadePos - myPos).normalized);
                SetAnimSpeed(animateWhileStationary ? 1f : 0f);

                if (attackTimer <= 0f)
                {
                    if (attackBarricadeHealth != null)
                    {
                        // Nunca lleva veneno — no tiene sentido envenenar un
                        // obstáculo de madera.
                        attackBarricadeHealth.TakeDamage(Random.Range(minAttackDamage, maxAttackDamage + 1), transform.position, attackSourceName, spriteRenderer.sprite);
                    }
                    attackTimer = attackCooldown;
                }

                return;
            }

            MoveAlongPath();
            return;
        }

        // La barrera se rompió o dejó de valer — se descarta y sigue normal.
        ClearAttackBlocker();

        // --- Objetivo real: acercarse y atacar. ---
        float distanceToTarget = Vector2.Distance(myPos, realTargetPos);

        if (IsWithinAttackRange(myPos, realTargetPos))
        {
            if (isRangedAttacker && projectileLineBlocked)
            {
                // No quedarse quieto dentro del rango intentando disparar a
                // través del muro. La ruta A* sigue respetando paredes, huecos,
                // puertas y DynamicObstacles; cuando no hay avance posible,
                // espera y vuelve a evaluar con el backoff de pathfinding.
                bool hasWaypoint = path != null && pathIndex < path.Count;
                if (hasWaypoint)
                    MoveAlongPath();
                else if (animateWhileStationary)
                    HoverInPlace();
                else
                    rb.velocity = Vector2.zero;

                SetAnimSpeed(hasWaypoint || animateWhileStationary ? 1f : 0f);
                return;
            }

            bool tooClose = retreatDistance > 0f && distanceToTarget < retreatDistance;
            if (tooClose)
            {
                // Se está alejando de verdad — invalida el ancla del flote
                // para que, apenas vuelva a plantarse, arranque uno nuevo
                // desde donde haya quedado en vez de intentar volver de un
                // tirón al punto viejo (cerca del jugador, justo lo que
                // Retreat está tratando de evitar).
                hasHoverAnchor = false;
                Retreat(myPos, realTargetPos);
            }
            else if (IsSettlingIntoSlot(myPos) && !SettleWentNowhere(myPos))
            {
                // YA ESTA EN ALCANCE PERO TODAVIA NO EN SU LUGAR, y sigue
                // caminando igual. Este `else` era `velocity = Vector2.zero` a
                // secas, y ESE era el amontonamiento: el alcance es una caja de
                // una casilla alrededor del objetivo, asi que el primero que
                // entraba en la caja frenaba ahi mismo y el que venia atras
                // frenaba encima suyo. Todos clavados en la fila por la que
                // llegaron.
                //
                // Sigue PEGANDO igual —el ataque de mas abajo no depende de
                // esto, solo de estar en alcance— asi que acomodarse no le
                // cuesta un solo golpe. Es nada mas que, mientras tanto,
                // termina de llegar a donde le toca.
                MoveAlongPath();
            }
            else
            {
                // No se esta acomodando: la vigilancia del bucle arranca de
                // cero la proxima vez. Sin esto, dos acomodos cortos separados
                // por un rato quieto se sumarian como si fueran uno solo.
                ClearSettleWatch();

                if (animateWhileStationary) HoverInPlace();
                else rb.velocity = Vector2.zero;
            }

            Vector2 attackFacing = (realTargetPos - myPos).normalized;
            SetFacing(attackFacing);
            if (isRangedAttacker && proceduralAnimator is SpriteSheetAnimator)
                UpdateAnimation(attackFacing);
            SetAnimSpeed(tooClose || animateWhileStationary || IsSettlingIntoSlot(myPos) ? 1f : 0f);

            if (attackTimer <= 0f)
            {
                if (isRangedAttacker)
                {
                    // La línea ya se validó antes de entrar a la rama de
                    // ataque; si está despejada, dispara con su lógica normal.
                    BeginRangedAttack(myPos, realTargetPos);
                }
                else
                {
                    // LA SEÑAL CRUZADA SE GASTA ACÁ, en el golpe, no antes:
                    // el desvío vale para UN ataque y éste es el ataque. Con
                    // `redirected` en true, `attackedTarget` puede ser otro
                    // hostil o directamente null —el golpe al aire de cuando
                    // no había a quién confundirle el objetivo—.
                    bool redirected = TryConsumeSunNinjaSignal(out Targetable confused);
                    Targetable attackedTarget = redirected ? confused : currentTarget;

                    SpawnPointObjective attackedRift = attackedTarget != null
                        ? attackedTarget.GetComponent<SpawnPointObjective>()
                        : null;
                    Health targetHealth = attackedTarget != null
                        ? attackedTarget.GetComponent<Health>()
                        : null;
                    if (targetHealth != null)
                    {
                        int hitDamage = Random.Range(minAttackDamage, maxAttackDamage + 1);
                        targetHealth.TakeDamage(hitDamage, transform.position, attackSourceName, spriteRenderer.sprite);

                        if (isConvertedAlly && attackedRift != null)
                            RoundManager.NotifyAllyAttackedRift();

                        // Solo envenena al JUGADOR (nunca al Centro de Energía) —
                        // con el MISMO daño que el golpe directo, no uno nuevo.
                        // "currentTarget != null" hace falta acá aunque ya se
                        // haya chequeado antes: si ESTE golpe fue el que mató
                        // al jugador, Health.OnDied ya disparó en la línea de
                        // arriba (TakeDamage es síncrono) — y eso corre
                        // PlayerDeathHandler.HandleDied → WaveManager.RetreatAll
                        // → GoblinAI.BeginRetreat de CADA enemigo activo,
                        // incluido este mismo, que pone currentTarget en null
                        // en pleno medio de este método. Sin este chequeo,
                        // tirar la última flecha envenenada que remata al
                        // jugador reventaba con NullReferenceException acá.
                        // `!redirected` porque el veneno se mira contra
                        // `currentTarget` —el objetivo de verdad— y con el
                        // golpe desviado ese ya no es a quien le pegó. Sin
                        // esto, una Señal Cruzada contra un goblin venenoso
                        // envenenaría al OTRO goblin con la excusa de que el
                        // jugador seguía siendo su objetivo.
                        if (!redirected && appliesPoisonOnHit && currentTarget != null && currentTarget.CompareTag("Player"))
                        {
                            PoisonEffect poison = targetHealth.GetComponent<PoisonEffect>();
                            if (poison == null) poison = targetHealth.gameObject.AddComponent<PoisonEffect>();
                            poison.Setup(hitDamage, poisonTickInterval, poisonDuration, poisonParticleColor);
                        }

                        // LA QUEMADURA, con el mismo recaudo del `currentTarget
                        // != null` de arriba y por el mismo motivo: si ESTE
                        // golpe mató al jugador, el objetivo ya se puso en null
                        // en el medio de este método.
                        if (!redirected && appliesBurnOnHit && currentTarget != null && currentTarget.CompareTag("Player")
                            && !targetHealth.IsInvulnerable && !RespawnImmunity.IsActiveFor(targetHealth))
                        {
                            BurningEffect burn = targetHealth.GetComponent<BurningEffect>();
                            if (burn == null) burn = targetHealth.gameObject.AddComponent<BurningEffect>();

                            // La mitad del golpe por tic, y SIN CONTAGIO (radio
                            // 0): lo que se está contando es que te quemó ella,
                            // no que se prendió fuego la sala. El contagio es
                            // de las explosiones.
                            burn.Setup(1, Mathf.Max(1, hitDamage / 2), burnTickInterval, burnDuration, 0f, 99f);
                        }
                    }
                }

                // Dividido por el factor de ralentización — más lento =
                // tarda más en volver a estar listo (ver "Campo de
                // Ralentización" del Centro, EnergyCenterSlowField).
                // El golpe se ve, con la misma regla que recibirlo: de frente.
                if (reactionSheets != null)
                    reactionSheets.PlayAttack(FacingDownForReaction);

                attackTimer = attackCooldown / externalSlowFactor;
            }

            return;
        }

        MoveAlongPath();
    }

    /// <summary>Dispara un `EnemyProjectile` en línea recta hacia donde
    /// estaba el objetivo AL DISPARAR (sin homing, mismo criterio que el
    /// resto de los proyectiles de este juego) — el daño lo tira el
    /// proyectil recién si de verdad llega a tocar al jugador, no acá.</summary>
    private void FireRangedAttack(Vector2 origin, Vector2 targetPos, Sprite sourceSprite = null)
    {
        Vector2 dir = (targetPos - origin).normalized;
        GameObject go = new GameObject("ProyectilEnemigo");
        EnemyProjectile projectile = go.AddComponent<EnemyProjectile>();
        // La velocidad de vuelo queda "grabada" al disparar, según qué tan
        // ralentizado esté el goblin en ese instante (ver "Campo de
        // Ralentización" del Centro) — así el proyectil también se siente
        // en cámara lenta, no solo la cadencia de disparo.
        projectile.Launch(origin, dir, projectileSpeed * externalSlowFactor, minAttackDamage, maxAttackDamage, projectileHitRadius,
            projectileLifetime, projectileSprite, projectileScale, projectileSpinDegreesPerSecond, projectileColor,
            0.4f, attackSourceName, sourceSprite != null ? sourceSprite : spriteRenderer.sprite);

        // Si este bicho cambio de bando, su tiro tambien (ver
        // `EnemyProjectile.MarkAsFiredByAlly`). Va antes de configurar la
        // explosion, asi que un Goblin de Fuego convertido revienta DEL LADO
        // correcto tambien cuando explota.
        if (isConvertedAlly) projectile.MarkAsFiredByAlly();

        if (projectileIsExplosive)
        {
            projectile.ConfigureExplosion(explosionRadius, explosionMinDamageFraction, explosionKnockbackForce,
                explosionKnockbackDuration, explosionParticleColor, fireTickDamageMin, fireTickDamageMax,
                fireTickInterval, fireDuration, fireSpreadRadius, fireSpreadCheckInterval);
        }
    }

    /// <summary>El Goblin Mago conjura antes de lanzar. Los atacantes a
    /// distancia sin cuadros de conjuro conservan el disparo inmediato.</summary>
    private void BeginRangedAttack(Vector2 origin, Vector2 targetPos)
    {
        SpriteSheetAnimator sheetAnimator = proceduralAnimator as SpriteSheetAnimator;
        if (sheetAnimator != null && sheetAnimator.PlayCast(() =>
            {
                // ACÁ SE INTERRUMPE EL DESTELLO SOLAR. La animación de
                // preparación ya está corriendo cuando llega la estrella, y
                // cortarla por la mitad dejaría al arquero con la pose a
                // medias. Lo que se corta es lo único que importa: el
                // disparo. El brazo termina su gesto y no sale nada, que es
                // exactamente como se ve un tiro arruinado.
                if (!isDead && !IsSunNinjaDazed)
                    FireRangedAttack(transform.position, targetPos,
                        spriteRenderer != null ? spriteRenderer.sprite : null);
            }, () =>
            {
                if (isDead) return;
                string resumeState = "Walk_" + lastDirection;
                sheetAnimator.Play(resumeState);
                currentState = resumeState;
            }))
            return;

        FireRangedAttack(origin, targetPos);
    }

    /// <summary>Quite lateral para esquivar flechas (el Vampiro). Devuelve
    /// true si está esquivando, y en ese caso ya se encargó del movimiento
    /// de este frame.
    ///
    /// La idea que pidió el usuario: que NO sea un esquive garantizado. El
    /// quite solo se considera mientras el jugador lo apunta y tiene la
    /// flecha cargándose, y a partir de ahí el instante exacto en que
    /// arranca se sortea frame a frame. Así a veces el movimiento coincide
    /// justo con el disparo y la flecha pasa de largo, y otras veces salta
    /// antes de tiempo y se la come igual — la sensación es que el bicho
    /// está tratando de adivinar cuándo vas a soltar.</summary>
    private bool UpdateDodge()
    {
        if (!canDodgeArrows) return false;

        if (dodgeCooldownTimer > 0f) dodgeCooldownTimer -= Time.deltaTime;

        if (dodgeTimer > 0f)
        {
            dodgeTimer -= Time.deltaTime;
            rb.velocity = dodgeDirection * dodgeSpeed * externalSlowFactor;
            SetAnimSpeed(1f);
            UpdateAnimation(dodgeDirection);
            return true;
        }

        if (dodgeCooldownTimer > 0f) return false;
        if (!IsPlayerAimingAtMe()) return false;
        if (Random.value >= dodgeChancePerSecond * Time.deltaTime) return false;
        if (!TryStartDodge()) return false;

        rb.velocity = dodgeDirection * dodgeSpeed * externalSlowFactor;
        return true;
    }

    private bool IsPlayerAimingAtMe()
    {
        if (playerAttack == null || !playerAttack.IsCharging) return false;

        Vector2 toMe = (Vector2)transform.position - (Vector2)playerAttack.transform.position;
        float distance = toMe.magnitude;
        if (distance > dodgeMaxDistance || distance < 0.01f) return false;

        return Vector2.Dot(toMe / distance, playerAttack.AimDirection) >= dodgeAimDot;
    }

    /// <summary>Elige un costado al azar PERPENDICULAR a la línea de tiro —
    /// que es la dirección que de verdad saca el cuerpo de la trayectoria de
    /// la flecha. Si de ese lado hay pared o un hueco prueba el otro, y si
    /// tampoco se puede, no esquiva (mejor comerse la flecha que quedar
    /// clavado contra un muro).</summary>
    private bool TryStartDodge()
    {
        Vector2 toMe = (Vector2)transform.position - (Vector2)playerAttack.transform.position;
        Vector2 side = new Vector2(-toMe.y, toMe.x).normalized;
        if (Random.value < 0.5f) side = -side;

        float lookAhead = dodgeSpeed * dodgeDuration;
        if (!GridPathfinder.IsWalkableWorld((Vector2)transform.position + side * lookAhead, obstacleTilemaps))
        {
            side = -side;
            if (!GridPathfinder.IsWalkableWorld((Vector2)transform.position + side * lookAhead, obstacleTilemaps)) return false;
        }

        dodgeDirection = side;
        dodgeTimer = dodgeDuration;
        dodgeCooldownTimer = dodgeCooldown;

        // El quite lo saca del punto donde estaba flotando (el Vampiro usa
        // Animate While Stationary) — sin esto, al terminar trataría de
        // volver de un salto al ancla vieja.
        hasHoverAnchor = false;
        return true;
    }

    /// <summary>Se aleja del objetivo en línea recta (nada de pathfinding
    /// acá, mismo criterio "manual" que el resto de las trayectorias de
    /// este juego) — solo si el paso hacia atrás cae en una celda caminable;
    /// si hay una pared/obstáculo justo detrás, se queda quieto en vez de
    /// intentar bordear (para eso ya se acerca demasiado el objetivo la
    /// próxima vez, no hace falta resolverlo acá).</summary>
    private void Retreat(Vector2 myPos, Vector2 targetPos)
    {
        Vector2 away = (myPos - targetPos).normalized;
        if (away.sqrMagnitude < 0.0001f) away = Vector2.down;

        Vector2 stepAhead = myPos + away * 0.5f;
        if (GridPathfinder.IsWalkableWorld(stepAhead, obstacleTilemaps))
        {
            rb.velocity = away * moveSpeed;
        }
        else
        {
            rb.velocity = Vector2.zero;
        }
    }

    /// <summary>Para un enemigo "flotante" (Animate While Stationary) que se
    /// quedó plantado atacando: en vez de congelarse en un punto exacto,
    /// oscila suavemente alrededor de donde se plantó (el "hoverAnchor",
    /// capturado la primera vez que llega acá — ver el reseteo en
    /// MoveAlongPath). El desfase de 90° entre el seno vertical y el
    /// horizontal traza una especie de ochito/elipse en vez de una línea
    /// diagonal recta, y `hoverPhase` (al azar por instancia) evita que
    /// varios queden perfectamente sincronizados. Mueve por velocidad
    /// (no teletransportando la posición) para no perder colisiones.</summary>
    private void HoverInPlace()
    {
        if (!hasHoverAnchor)
        {
            hoverAnchor = rb.position;
            hasHoverAnchor = true;
        }

        Vector2 offset = new Vector2(
            Mathf.Sin(Time.time * hoverHorizontalSpeed + hoverPhase + 1.5708f) * hoverHorizontalAmplitude,
            Mathf.Sin(Time.time * hoverVerticalSpeed + hoverPhase) * hoverVerticalAmplitude);

        Vector2 desiredPos = hoverAnchor + offset;
        Vector2 correction = Time.deltaTime > 0f ? (desiredPos - rb.position) / Time.deltaTime : Vector2.zero;

        // Tope de velocidad — SIN esto, si el ancla quedó lejos de la
        // posición real por lo que sea (un caso que no se invalidó a mano),
        // la corrección de este frame podría ser gigante y el enemigo
        // "teletransportarse" de un salto en vez de deslizarse. Con el tope
        // simplemente tarda un poco más en volver a acomodarse, sin saltos.
        const float maxCorrectionSpeed = 2f;
        if (correction.sqrMagnitude > maxCorrectionSpeed * maxCorrectionSpeed)
        {
            correction = correction.normalized * maxCorrectionSpeed;
        }

        rb.velocity = correction;
    }

    /// <summary>Recalcula la ruta hacia el objetivo real y, de paso, decide
    /// si a este goblin le conviene RODEAR las barreras que se le crucen o
    /// ROMPER una. La cuenta: compara "el camino que se interpone" (el
    /// directo, como si la barrera no estuviera) contra "el camino de
    /// sacarle la vuelta" (rodeándola de verdad) — si el rodeo no se pasa de
    /// `Barricade Detour Cost Multiplier` veces el directo, lo toma; si se
    /// pasa (o de plano no hay ninguna ruta real, objetivo sellado), se
    /// planta a romperla. Como esto se recalcula cada tanto, si mientras
    /// rompe se abre una ruta más corta (rompió otra barrera, etc.) en el
    /// siguiente recálculo la abandona y rodea.</summary>
    /// <summary>Elige (o conserva) la casilla desde la que este enemigo va a
    /// atacar, y si no queda ninguna lo manda al Centro de Energia.
    ///
    /// SOLO EN MODO CUADRICULA Y SOLO CUERPO A CUERPO. En modo libre no hace
    /// falta: la separacion por steering alcanza y el modo libre esta bien como
    /// esta. Y los de distancia ya resuelven el amontonamiento solos, porque se
    /// paran lejos y en circulo (el Vampiro tiene 5.5 de alcance y ademas
    /// retrocede); meterlos en una casilla de al lado seria acercarlos.
    ///
    /// EL CAMBIO AL CENTRO ES EL PEDIDO LITERAL, y tambien es lo correcto: un
    /// enemigo que no tiene de donde pegarle al jugador no se queda haciendo
    /// fila: se va a romper lo otro que el jugador necesita. Mantiene la presion
    /// en vez de volverse un espectador.</summary>
    private void UpdateApproachSlot(Vector2 myPos, ref Vector2 realTargetPos)
    {
        if (isRangedAttacker || !GridMovementMode.OnRails || !GridRails.Ready || HasBlockerTarget)
        {
            if (hasApproachSlot)
            {
                GridCrowding.Release(this);
                hasApproachSlot = false;
            }

            return;
        }

        float reach = Mathf.Max(attackRange, GridMovementMode.MeleeReachPerAxisOnRails);

        if (GridCrowding.TryClaimSlot(this, myPos, realTargetPos, reach, out approachStand))
        {
            hasApproachSlot = true;
            return;
        }

        hasApproachSlot = false;

        // Sin lugar alrededor del objetivo. Si el objetivo era el jugador, hay
        // a donde ir; si YA era un Centro, no hay a donde mudarse y se sigue
        // como siempre (encimado, pero persiguiendo) — nunca quieto.
        if (currentTarget != playerTarget) return;

        Targetable center = Targetable.FindNearestEnergyCenter(myPos);
        if (center == null || center == currentTarget) return;

        currentTarget = center;
        realTargetPos = center.transform.position;
        path = null;
        ResetEnergyCenterPatience();
    }

    /// <summary>True si ya puede pegar pero todavia no llego al lugar que le
    /// tocaba. Ver el comentario de donde se usa.</summary>
    /// <summary>True cuando lleva demasiado acomodandose sin moverse de
    /// lugar — y en ese caso suelta la ranura, que es lo que corta el bucle.
    ///
    /// SE MIDE EL AVANCE, NO EL TIEMPO A SECAS: un goblin que esta dando la
    /// vuelta a una pared para llegar a su casilla tarda, pero se mueve. El
    /// que esta en el bucle no sale de su propia losa, y eso es lo unico que
    /// los distingue sin tener que adivinar la forma del mapa.
    ///
    /// Al soltar la ranura, `IsSettlingIntoSlot` pasa a devolver false sola
    /// —mira `hasApproachSlot`— asi que el goblin se planta y pelea desde
    /// donde esta. Y la ranura queda libre para otro, que es mejor que
    /// tenerla reservada por alguien que no puede ocuparla.</summary>
    private bool SettleWentNowhere(Vector2 myPos)
    {
        if (!settleStuckTracking)
        {
            settleStuckTracking = true;
            settleStuckOrigin = myPos;
            settleStuckTimer = 0f;
            return false;
        }

        if ((myPos - settleStuckOrigin).sqrMagnitude
            > SettleProgressDistance * SettleProgressDistance)
        {
            settleStuckOrigin = myPos;
            settleStuckTimer = 0f;
            return false;
        }

        settleStuckTimer += Time.deltaTime;
        if (settleStuckTimer < SettleGiveUpSeconds) return false;

        GridCrowding.Release(this);
        hasApproachSlot = false;
        path = null;
        ClearSettleWatch();

        return true;
    }

    private void ClearSettleWatch()
    {
        settleStuckTracking = false;
        settleStuckTimer = 0f;
    }

    private bool IsSettlingIntoSlot(Vector2 myPos)
    {
        if (!hasApproachSlot) return false;

        // Sin camino que seguir no hay nada que acomodar, y decir que si
        // dejaria la animacion de caminar corriendo sobre un cuerpo quieto.
        if (path == null || pathIndex >= path.Count) return false;

        float tolerance = waypointReachedDistance;
        return (approachStand - myPos).sqrMagnitude > tolerance * tolerance;
    }

    private void RecomputePathTowards(Vector2 myPos, Vector2 targetPos)
    {
        pathIndex = 0;
        ClearAttackBlocker();

        // El jugador es un cuerpo sólido, pero el A* solo conoce paredes,
        // objetos y barricadas. Cuando un enemigo persigue a un aliado
        // convertido, trata la celda del jugador como ocupada para que la ruta
        // lo rodee en vez de empujarlo intentando cruzarlo.
        Vector2? extraBlockedWorld = null;
        GoblinAI alliedTarget = currentTarget != null ? currentTarget.GetComponent<GoblinAI>() : null;
        if (!isConvertedAlly && playerTarget != null && alliedTarget != null && alliedTarget.IsConvertedAlly)
            extraBlockedWorld = playerTarget.transform.position;

        // Sin ninguna barrera colocada (el caso común), el camino de siempre
        // — barato, sin nada de lo de abajo.
        if (BarricadeGrid.IsEmpty)
        {
            path = GridPathfinder.FindPath(myPos, targetPos, obstacleTilemaps, avoidsSpikeTraps, extraBlockedWorld);
            HandlePathResult();
            return;
        }

        Tilemap grid = obstacleTilemaps != null && obstacleTilemaps.Length > 0 ? obstacleTilemaps[0] : null;

        // Camino IDEAL (barreras como si no existieran) — "el camino que se
        // interpone entre el enemigo y el objetivo", el más corto posible si
        // la barrera no estuviera. Si NO cruza ninguna barrera, ese mismo
        // camino ya es caminable de verdad — se usa tal cual con UNA sola
        // búsqueda. Así, con barreras puestas lejos, los goblins que no las
        // tienen en su ruta no pagan la segunda búsqueda.
        List<Vector2> idealPath = GridPathfinder.FindPath(myPos, targetPos, obstacleTilemaps, true, out int idealCost, avoidsSpikeTraps, extraBlockedWorld);
        IPathBlocker blocker = BarricadeGrid.FirstOnPath(idealPath, grid);

        if (blocker == null)
        {
            path = idealPath; // no cruza barreras => real-caminable tal cual (o null = sellado por paredes)
            HandlePathResult();
            return;
        }

        if (blocker is BreakableCrate crate && !crate.HasEnemyAttackerCapacity(this))
        {
            // Dos enemigos ya están atendiendo esta caja. Esperar evita que
            // todos repitan la búsqueda del rodeo y se amontonen en el mismo
            // pasillo; el backoff existente reintenta cuando pueda abrirse.
            path = null;
            lastPathFindFailed = true;
            pathRecalcTimer = failedPathRetryDelay;
            return;
        }

        // Su ruta más corta cruza una barrera: recién ACÁ se paga la segunda
        // búsqueda — "el camino de sacarle la vuelta" — para comparar contra
        // el ideal.
        List<Vector2> realPath = GridPathfinder.FindPath(myPos, targetPos, obstacleTilemaps, false, out int realCost, avoidsSpikeTraps, extraBlockedWorld);

        // Rodea solo si el desvío no se pasa de Barricade Detour Cost
        // Multiplier veces el camino directo — un rodeo corto/razonable
        // (barrera mal puesta que casi no estorba, o un atajo cerca) se
        // toma; un rodeo MUCHO más largo que ir derecho hace que convenga
        // más romperla. Sin salida real (sellado del todo) siempre rompe.
        bool detourAcceptable = realPath != null && realCost <= idealCost * barricadeDetourCostMultiplier;

        if (detourAcceptable)
        {
            path = realPath;
            lastPathFindFailed = false;
            pathRecalcTimer = pathRecalcInterval;
            return;
        }

        // El rodeo sale muy caro (o no hay ninguna salida real) — se planta a
        // romper la barrera que le tapa el atajo. Camina hasta ella (path
        // recortado ahí).
        if (!TrySetAttackBlocker(blocker))
        {
            // La caja ya tiene el cupo de atacantes ocupado. Si hay un rodeo,
            // aunque sea largo, usarlo evita que toda la horda se amontone.
            path = realPath;
            if (path != null)
            {
                lastPathFindFailed = false;
                pathRecalcTimer = pathRecalcInterval;
            }
            else
            {
                lastPathFindFailed = true;
                pathRecalcTimer = failedPathRetryDelay;
            }
            return;
        }

        path = BarricadeGrid.TruncateAtBarricade(idealPath, blocker, grid);
        lastPathFindFailed = false;
        pathRecalcTimer = pathRecalcInterval;
    }

    /// <summary>Acorta la ruta existente al primer waypoint transitable desde
    /// el que el proyectil ve al objetivo y conserva la distancia de ataque.
    /// La ruta A* ya incorpora paredes, huecos, DynamicObstacles y las reglas
    /// de barricadas; aquí solo se elige dónde detenerse en esa ruta.</summary>
    private bool TrimPathAtVisibleFiringPoint(Vector2 targetPos)
    {
        if (path == null || pathIndex >= path.Count) return false;

        float minRange = retreatDistance > 0f
            ? retreatDistance + Mathf.Max(0.25f, waypointReachedDistance)
            : Mathf.Max(0.25f, waypointReachedDistance);
        float maxRange = attackRange - Mathf.Max(0.1f, waypointReachedDistance);
        if (maxRange <= minRange) minRange = Mathf.Max(0f, maxRange * 0.5f);

        for (int i = pathIndex; i < path.Count; i++)
        {
            Vector2 candidate = path[i];
            float distance = Vector2.Distance(candidate, targetPos);
            if (distance < minRange || distance > maxRange) continue;
            if (!GridPathfinder.IsWalkableWorld(candidate, obstacleTilemaps)) continue;
            if (Physics2D.Linecast(candidate, targetPos, projectileObstacleLayerMask)) continue;

            if (i + 1 < path.Count)
                path.RemoveRange(i + 1, path.Count - i - 1);
            return true;
        }

        return false;
    }

    private void HandlePathResult()
    {
        if (path == null)
        {
            lastPathFindFailed = true;
            pathRecalcTimer = failedPathRetryDelay;

            // EL AVISO DICE DONDE, NO SOLO QUE. Antes decia nada mas "no se
            // encontro camino", y con eso no se puede diagnosticar nada: no
            // distingue "mi celda esta bloqueada" de "la celda del objetivo esta
            // bloqueada" de "hay una pared en el medio", que son tres problemas
            // distintos con tres arreglos distintos.
            //
            // Con las dos celdas y si cada una es caminable, el proximo reporte
            // se resuelve leyendo la consola en vez de midiendo colliders a
            // mano.
            Tilemap grid = obstacleTilemaps != null && obstacleTilemaps.Length > 0 ? obstacleTilemaps[0] : null;

            if (grid != null)
            {
                Vector3Int myCell = grid.WorldToCell(transform.position);
                Vector3Int targetCell = grid.WorldToCell(currentTarget.transform.position);

                Debug.LogWarning(
                    $"{name}: no se encontró camino hacia {currentTarget.name}. " +
                    $"Mi celda {myCell} (caminable: {GridPathfinder.IsWalkableWorld(transform.position, obstacleTilemaps)}), " +
                    $"celda objetivo {targetCell} (caminable: {GridPathfinder.IsWalkableWorld(currentTarget.transform.position, obstacleTilemaps)})",
                    this);
            }
            else
            {
                Debug.LogWarning($"{name}: no se encontró camino hacia {currentTarget.name} (sin tilemap de referencia)", this);
            }
        }
        else
        {
            lastPathFindFailed = false;
            pathRecalcTimer = pathRecalcInterval;
        }
    }

    // ====================== LA GUARDIA ======================
    //
    // Pedido (L2-17): "cuando un enemigo hostil no tenga ningún objetivo
    // válido al que atacar, no debe quedarse inmóvil en el mismo punto como
    // si se hubiera congelado: debe recorrer aleatoriamente los alrededores
    // en modo guardia mientras espera a que aparezca un objetivo".
    //
    // ====================== CUANDO PASA ESTO ======================
    //
    // Más seguido de lo que parece, y por eso se notaba tanto: el jugador
    // muerto y el Centro que acaba de reaparecer no son objetivos válidos
    // —`RespawnImmunity` les apaga el `Targetable` justamente para que nadie
    // los elija— así que durante toda la cinemática del gato la sala entera
    // se quedaba clavada en pose.
    //
    // ====================== NO HAY MOVIMIENTO NUEVO ======================
    //
    // El paseo usa EXACTAMENTE las mismas piezas que la persecución y la
    // retirada: `RecomputePathTowards` para el camino (con los mismos
    // tilemaps, el mismo `avoidsSpikeTraps` y las mismas barricadas) y
    // `MoveAlongPath` para caminarlo (con su separación entre cuerpos, su
    // detección de atascos, su animación y su frenado por congelamiento).
    // Lo único propio de acá es ELEGIR A DONDE, que es la pregunta que no
    // existía.
    //
    // ====================== Y NO CORRE EN NINGUN ESTADO MALO ======================
    //
    // No hace falta repetir la lista de "durante ataque, aturdimiento,
    // empujón, muerte, retirada, hueco o respawn": `Update` ya devuelve antes
    // de llegar hasta acá en todos esos casos (muerto, movimiento suprimido
    // —que es lo que pone el ataque—, vórtice, congelado, volviendo al piso,
    // empujado, retirándose, esquivando). La única que falta es la pausa, y
    // esa se pregunta abajo.

    /// <summary>Qué tan lejos del puesto se aleja. Dos celdas y media: lo
    /// suficiente para que se vea que camina, lo bastante poco para que siga
    /// pareciendo que cuida ese lugar.</summary>
    private const float GuardRadius = 2.5f;

    /// <summary>El destino tiene que estar al menos a una celda. Sin esto,
    /// la mitad de los sorteos caen encima del propio cuerpo y el enemigo
    /// tiembla en el lugar en vez de caminar.</summary>
    private const float GuardMinStep = 1f;

    /// <summary>La pausa entre tramos, sorteada. ES UN RANGO Y NO UN NUMERO
    /// a propósito: con una pausa fija, diez goblins sin objetivo arrancan y
    /// frenan todos juntos y se ve una coreografía, no una guardia.</summary>
    private static readonly Vector2 GuardPauseSeconds = new Vector2(0.6f, 1.8f);

    /// <summary>Lo que espera cuando el sorteo no encontró nada. Corto, pero
    /// no cero: reintentar cada cuadro sería pagar una búsqueda por cuadro,
    /// que es justo lo que el pedido prohíbe.</summary>
    private const float GuardRetrySeconds = 0.5f;

    /// <summary>Cuántos destinos sortea por intento. Seis alcanzan de sobra
    /// en una sala normal y acotan el trabajo del peor caso (un enemigo en un
    /// rincón cerrado) a seis consultas de celda.</summary>
    private const int GuardCandidates = 6;

    private bool patrolling;
    private Vector2 guardAnchor;
    private Vector2 guardDestination;
    private bool hasGuardDestination;
    private float guardWaitTimer;

    private void GuardPatrol()
    {
        // `Update` corre con el juego pausado y `Time.deltaTime` vale 0: sin
        // esto, la pausa dejaría una velocidad escrita esperando el primer
        // cuadro de la reanudación.
        if (Time.timeScale <= 0.001f)
        {
            rb.velocity = Vector2.zero;
            return;
        }

        if (!patrolling)
        {
            patrolling = true;

            // EL PUESTO ES DONDE PERDIO EL OBJETIVO, no donde nació: un
            // goblin que persiguió al jugador media sala y se quedó sin
            // blanco cuida el lugar donde está, no uno al que tendría que
            // volver cruzando el mapa.
            guardAnchor = transform.position;
            hasGuardDestination = false;
            path = null;

            // La primera pausa también es sorteada, y eso es lo que desarma
            // la salida en bloque cuando media sala pierde el objetivo en el
            // mismo cuadro (el jugador muriéndose, por ejemplo).
            guardWaitTimer = Random.Range(GuardPauseSeconds.x, GuardPauseSeconds.y);
        }

        if (guardWaitTimer > 0f)
        {
            guardWaitTimer -= Time.deltaTime;
            StandStill();
            return;
        }

        if (hasGuardDestination
            && Vector2.Distance(transform.position, guardDestination) <= waypointReachedDistance)
        {
            hasGuardDestination = false;
            path = null;
            guardWaitTimer = Random.Range(GuardPauseSeconds.x, GuardPauseSeconds.y);
            StandStill();
            return;
        }

        if (!hasGuardDestination || path == null || pathIndex >= path.Count)
        {
            if (!PickGuardDestination(out guardDestination))
            {
                guardWaitTimer = GuardRetrySeconds;
                StandStill();
                return;
            }

            hasGuardDestination = true;
            RecomputePathTowards(transform.position, guardDestination);

            // EL CAMINO ES EL JUEZ FINAL de si ese destino servía. Una celda
            // caminable del otro lado de una pared pasa el sorteo y no tiene
            // ruta; acá se descarta y se prueba otra. Es también lo que cuida
            // los bordes del mapa sin tener que saber dónde están.
            if (path == null || path.Count == 0)
            {
                hasGuardDestination = false;
                guardWaitTimer = GuardRetrySeconds;
                StandStill();
                return;
            }
        }

        MoveAlongPath();
    }

    /// <summary>Sortea una celda cercana al puesto donde de verdad se pueda
    /// estar.
    ///
    /// Las paredes, las puertas, los estantes, las cajas y las barricadas las
    /// contesta `GridPathfinder.IsWalkableWorld`, que es el embudo de "acá se
    /// puede estar" de todo el proyecto. La lava y las trampas van aparte
    /// porque el pathfinding las trata distinto a propósito: para el A* una
    /// trampa es cara pero cruzable (ver `HazardStepPenalty`), y eso está
    /// bien para escapar o perseguir — pero pasear encima de pinchos por
    /// gusto, no.</summary>
    private bool PickGuardDestination(out Vector2 destination)
    {
        destination = transform.position;

        for (int i = 0; i < GuardCandidates; i++)
        {
            Vector2 candidate = guardAnchor + Random.insideUnitCircle * GuardRadius;

            if (Vector2.Distance(candidate, transform.position) < GuardMinStep) continue;
            if (!GridPathfinder.IsWalkableWorld(candidate, obstacleTilemaps)) continue;
            if (LavaTerrain.IsBlocked(candidate)) continue;

            if (avoidsSpikeTraps
                && GridPathfinder.IsHazardousWorld(candidate, obstacleTilemaps)) continue;

            destination = candidate;
            return true;
        }

        return false;
    }

    /// <summary>Quieto, pero sin fundirse con el de al lado: se reusa la
    /// separación de `MoveAlongPath` con el camino vacío, que es el mismo
    /// caso de "no tengo a dónde ir" que esa función ya resolvió.</summary>
    private void StandStill()
    {
        List<Vector2> keep = path;
        path = null;

        MoveAlongPath();

        path = keep;
    }

    private void StopGuardPatrol()
    {
        patrolling = false;
        hasGuardDestination = false;
        guardWaitTimer = 0f;

        // EL CAMINO DEL PASEO SE TIRA. Si quedara, el primer cuadro de
        // combate caminaría hacia el destino de la guardia creyendo que va
        // hacia el objetivo.
        path = null;
    }

    private void UpdateRetreat()
    {
        // Escalonado a propósito (ver Retreat Start Delay Max) — así el
        // pathfinding real de cada goblin no cae todo en el mismo frame
        // cuando WaveManager.RetreatAll los pone a todos a retirarse juntos.
        if (retreatStartDelay > 0f)
        {
            retreatStartDelay -= Time.deltaTime;
            rb.velocity = Vector2.zero;
            SetAnimSpeed(0f);
            return;
        }

        Vector2 myPos = transform.position;

        // Llegó (a su propia Grieta o a la que haya elegido en el camino,
        // ver RecomputeRetreatPath) — la Grieta se lo traga: sin loot, sin
        // animación de muerte, desaparece con un efecto en vez de quedarse
        // pegado al lado de la Grieta para siempre "tocando timbre".
        if (Vector2.Distance(myPos, retreatDestination) <= waypointReachedDistance)
        {
            EnterSpawnPoint(myPos);
            return;
        }

        pathRecalcTimer -= Time.deltaTime;

        // Prioridad 3 en curso — plantado rompiendo la única Barricada que
        // le tapaba TODAS las salidas de vuelta. Mismo patrón que el ataque
        // a Barricada del Update() normal (ver más abajo en este archivo),
        // separado acá porque durante la retirada nunca se llega a ese otro
        // bloque (currentTarget queda en null todo este tiempo).
        if (HasBlockerTarget)
        {
            // Ver `IPathBlocker.ClosestPoint`.
            Vector2 barricadePos = attackBarricade.ClosestPoint(myPos);

            if (Vector2.Distance(myPos, barricadePos) <= barricadeAttackRange)
            {
                rb.velocity = Vector2.zero;
                SetFacing((barricadePos - myPos).normalized);
                SetAnimSpeed(1f);

                if (attackTimer <= 0f)
                {
                    if (attackBarricadeHealth != null)
                    {
                        attackBarricadeHealth.TakeDamage(Random.Range(minAttackDamage, maxAttackDamage + 1), transform.position, attackSourceName, spriteRenderer.sprite);
                    }
                    attackTimer = attackCooldown;
                }

                return;
            }

            MoveAlongPath();
            return;
        }

        // La Barricada se rompió (o dejó de valer) mientras la retirada
        // seguía en curso — se descarta y se recalcula normal.
        ClearAttackBlocker();

        bool shouldRecalc = path == null || pathIndex >= path.Count || pathRecalcTimer <= 0f;

        // Mismo problema y mismo arreglo que en RecomputePathTowards (ver
        // comentario ahí): con "path == null" bastando para forzar
        // shouldRecalc, un goblin cuyo mapa quedó sellado (ninguna Grieta
        // alcanzable) reintentaría la búsqueda cara CADA FRAME para siempre
        // — y como el cupo de abajo es compartido entre todos, unos pocos
        // goblins así podían acaparar el cupo entero y trabar a todos los
        // demás que sí tenían a dónde ir. Sin este freno, esto (no el
        // pathfinding en sí ni la física) era la causa real de la traba
        // larga al morir el jugador/el centro.
        bool blockedByRecentFailure = lastPathFindFailed && pathRecalcTimer > 0f;

        // Además del escalonado al azar de arriba (Retreat Start Delay Max),
        // un tope DURO de cuántos goblins pueden calcular su ruta de
        // retirada en el mismo frame — el escalonado reparte CUÁNDO arranca
        // cada uno, pero por azar igual podían coincidir varios en el mismo
        // frame; esto lo garantiza. El que no consigue turno este frame
        // simplemente reintenta el próximo (path sigue en null, shouldRecalc
        // vuelve a dar true), formando una cola en vez de trabarse todos juntos.
        if (shouldRecalc && !blockedByRecentFailure && TryConsumeRetreatPathBudget())
        {
            RecomputeRetreatPath(myPos);
        }

        MoveAlongPath();
    }

    // Tope de cuántos goblins (en total, no por instancia — por eso es
    // "const" y no un [SerializeField] de Inspector, que solo configuraría
    // esta UNA instancia) pueden calcular su ruta de retirada en el mismo
    // frame — ver el comentario en UpdateRetreat.
    private const int RetreatPathBudgetPerFrame = 4;
    private static int retreatPathBudgetFrame = -1;
    private static int retreatPathBudgetUsed;

    private static bool TryConsumeRetreatPathBudget()
    {
        if (Time.frameCount != retreatPathBudgetFrame)
        {
            retreatPathBudgetFrame = Time.frameCount;
            retreatPathBudgetUsed = 0;
        }

        if (retreatPathBudgetUsed >= RetreatPathBudgetPerFrame) return false;

        retreatPathBudgetUsed++;
        return true;
    }

    /// <summary>Decide por dónde retirarse, en 3 prioridades (nunca romper
    /// una Barricada de entrada, solo como último recurso):
    /// 1. Ruta directa/rodeando Barricadas hacia SU PROPIA Grieta, si el
    ///    rodeo no sale demasiado caro (mismo criterio de Barricade Detour
    ///    Cost Multiplier que ya usa RecomputePathTowards para perseguir).
    /// 2. Si esa sale sellada o el rodeo es carísimo, prueba lo mismo hacia
    ///    CUALQUIER OTRA Grieta que siga viva (WaveManager.
    ///    GetAliveSpawnPositions) — la primera que le dé una ruta
    ///    razonable.
    /// 3. Si NINGUNA Grieta tiene una ruta razonable (todas selladas por
    ///    Barricadas), recién ahí se planta a romper la que le tapa el
    ///    camino a la primera que probó — la única situación donde un
    ///    enemigo retirándose rompe una Barricada.</summary>
    private void RecomputeRetreatPath(Vector2 myPos)
    {
        pathIndex = 0;
        ClearAttackBlocker();
        pathRecalcTimer = pathRecalcInterval;
        lastPathFindFailed = false;

        if (BarricadeGrid.IsEmpty)
        {
            // Sin ninguna Barricada puesta en el mapa, el camino de
            // siempre — barato, sin nada de la prioridad 2/3 de abajo.
            retreatDestination = spawnPoint;
            path = GridPathfinder.FindPath(myPos, spawnPoint, obstacleTilemaps, avoidsSpikeTraps);
            if (path == null)
            {
                lastPathFindFailed = true;
                pathRecalcTimer = failedPathRetryDelay;
            }
            return;
        }

        Tilemap grid = obstacleTilemaps != null && obstacleTilemaps.Length > 0 ? obstacleTilemaps[0] : null;
        List<Vector2> candidates = GetRetreatCandidates();

        Vector2 fallbackTarget = spawnPoint;
        IPathBlocker fallbackBlocker = null;
        List<Vector2> fallbackIdealPath = null;
        List<Vector2> fallbackRealPath = null;

        foreach (Vector2 candidate in candidates)
        {
            List<Vector2> idealPath = GridPathfinder.FindPath(myPos, candidate, obstacleTilemaps, true, out int idealCost, avoidsSpikeTraps);
            if (idealPath == null) continue; // ni rodeando Barricadas hay forma — paredes lo sellan del todo, probar la siguiente Grieta

            IPathBlocker blocker = BarricadeGrid.FirstOnPath(idealPath, grid);

            if (blocker == null)
            {
                // No cruza ninguna Barricada — es caminable tal cual.
                retreatDestination = candidate;
                path = idealPath;
                return;
            }

            List<Vector2> realPath = GridPathfinder.FindPath(myPos, candidate, obstacleTilemaps, false, out int realCost, avoidsSpikeTraps);
            bool detourAcceptable = realPath != null && realCost <= idealCost * barricadeDetourCostMultiplier;

            if (detourAcceptable)
            {
                retreatDestination = candidate;
                path = realPath;
                return;
            }

            // Se guarda como candidato de prioridad 3 (romper) — solo el
            // PRIMERO que se encuentre así, ninguna Grieta dio ruta
            // razonable todavía.
            if (fallbackBlocker == null)
            {
                fallbackTarget = candidate;
                fallbackBlocker = blocker;
                fallbackIdealPath = idealPath;
                fallbackRealPath = realPath;
            }
        }

        // Ninguna Grieta (la propia ni ninguna otra viva) tiene una ruta
        // razonable — prioridad 3: romper la que tapaba la primera.
        if (fallbackBlocker != null)
        {
            retreatDestination = fallbackTarget;
            if (!TrySetAttackBlocker(fallbackBlocker))
            {
                path = fallbackRealPath;
                if (path != null)
                {
                    lastPathFindFailed = false;
                    pathRecalcTimer = pathRecalcInterval;
                }
                else
                {
                    lastPathFindFailed = true;
                    pathRecalcTimer = failedPathRetryDelay;
                }
                return;
            }

            path = BarricadeGrid.TruncateAtBarricade(fallbackIdealPath, fallbackBlocker, grid);
            return;
        }

        // Ni siquiera ignorando Barricadas hay ruta a NINGUNA Grieta (mapa
        // sellado por paredes de verdad) — no queda nada mejor que
        // plantarse. Se marca como fallo para que el backoff largo
        // (Failed Path Retry Delay) evite reintentar esta búsqueda cara
        // cada frame mientras siga sellado (ver blockedByRecentFailure en
        // UpdateRetreat).
        path = null;
        lastPathFindFailed = true;
        pathRecalcTimer = failedPathRetryDelay;
    }

    /// <summary>La propia Grieta primero, después las demás que sigan vivas
    /// — así siempre se prioriza volver "a casa" antes que a cualquier
    /// otra.</summary>
    private List<Vector2> GetRetreatCandidates()
    {
        var candidates = new List<Vector2> { spawnPoint };

        if (waveManagerCache == null) waveManagerCache = FindObjectOfType<WaveManager>();
        if (waveManagerCache == null) return candidates;

        foreach (Vector2 alive in waveManagerCache.GetAliveSpawnPositions())
        {
            if (Vector2.Distance(alive, spawnPoint) > 0.01f) candidates.Add(alive);
        }

        return candidates;
    }

    /// <summary>La Grieta se lo traga — sin loot, sin animación de muerte
    /// (KillWithReducedLoot con silent=true, mismo mecanismo que ya usa el
    /// Vórtice), con un estallido de partículas violeta en el lugar para
    /// vender el "absorbido" en vez de desaparecer de la nada.</summary>
    private void EnterSpawnPoint(Vector2 position)
    {
        ArrowFx.Burst(position, 16, new Color(0.55f, 0.15f, 0.85f), 0.12f, 0.3f, 0.2f);
        KillWithReducedLoot(0f, "Grieta", silent: true);
    }

    private void MoveAlongPath()
    {
        hasHoverAnchor = false;
        float speedMultiplier = (1f - GetFreezeProgress()) * externalSlowFactor;
        Vector2 myPos = rb.position;

        if (path == null || pathIndex >= path.Count)
        {
            stuckCheckPosition = myPos;
            stuckCheckTimer = stuckCheckInterval;
            unstuckRecoveryTimer = 0f;

            // SIN CAMINO NO AVANZAN, PERO SI SE APARTAN. Antes esto era
            // `velocity = Vector2.zero` a secas, y eso devolvia ANTES de la
            // fuerza de separacion: cuatro enemigos sin camino quedaban
            // exactamente encimados, fundidos en un solo bulto de cuatro
            // cabezas contra la pared. Era medio reporte de bug por si solo.
            //
            // Esto no arregla que no encuentren camino —eso es otra cosa— pero
            // al menos se ven como cuatro cuerpos y no como uno roto, y el
            // vigilante de atascos (`EnemyStuckWatchdog`) tiene su chance de
            // moverlos.
            Vector2 apart = ApplySeparation(Vector2.zero);

            rb.velocity = apart.sqrMagnitude > 0.0001f
                ? apart.normalized * moveSpeed * 0.35f
                : Vector2.zero;

            SetAnimSpeed(0f);
            return;
        }

        Vector2 waypoint = path[pathIndex];
        Vector2 toWaypoint = waypoint - myPos;

        if (toWaypoint.magnitude <= waypointReachedDistance)
        {
            pathIndex++;
            if (pathIndex >= path.Count)
            {
                rb.velocity = Vector2.zero;
                SetAnimSpeed(0f);
                return;
            }
            waypoint = path[pathIndex];
            toWaypoint = waypoint - myPos;
        }

        float movementSpeed = moveSpeed * speedMultiplier * WebSlowdown();
        UpdateStuckDetection(myPos, movementSpeed);

        bool recovering = unstuckRecoveryTimer > 0f;
        if (recovering)
        {
            unstuckRecoveryTimer -= Time.deltaTime;
            Vector2 center = GridPathfinder.SnapToCellCenter(myPos, obstacleTilemaps);
            Vector2 toCenter = center - myPos;
            if (toCenter.sqrMagnitude > 0.0064f &&
                GridPathfinder.IsWalkableWorld(center, obstacleTilemaps))
            {
                rb.velocity = Vector2.ClampMagnitude(toCenter / Time.fixedDeltaTime, movementSpeed);
                SetAnimSpeed(1f);
                UpdateAnimation(toCenter.normalized);
                return;
            }
        }

        bool onRails = GridMovementMode.OnRails && GridRails.Ready;

        // LA SEPARACION CORRE SIEMPRE, TAMBIEN SOBRE RIELES. Y sobre rieles
        // ademas hay que redondear el resultado a las ocho direcciones de la
        // grilla.
        //
        // EL INTENTO ANTERIOR FUE AL REVES Y ESTABA MAL. Se habia sacado la
        // separacion en modo cuadricula con el argumento de que es una fuerza
        // en cualquier angulo, o sea justo lo que saca a un enemigo de la
        // linea. El razonamiento cerraba y el resultado era feo: tres goblins
        // persiguiendo al jugador reciben el MISMO camino del A*, asi que sin
        // nada que los aparte convergen todos sobre la misma fila de celdas y
        // caminan encimados como un solo bicho de tres cabezas. Y la fuerza de
        // sus colliders no alcanza para despegarlos, porque la velocidad del
        // riel los vuelve a meter cada cuadro.
        //
        // Que se estorben entre ellos no es un efecto secundario: es parte de
        // como se lee una turba. Un grupo que se empuja y se traba se ve como
        // muchos, y uno que camina en fila india se ve como uno solo.
        //
        // Redondear a 45 grados (`SnapDirection`) y no quedarse con el eje
        // dominante es lo que deja que se esquiven en diagonal; con el eje
        // dominante solo podrian apartarse en cruz y se traban mucho mas.
        //
        // Sigue sin haber ocupacion exclusiva: la separacion es una fuerza
        // blanda, asi que cuando el lugar escasea igual comparten casilla.
        Vector2 moveDir = toWaypoint.normalized;
        if (!recovering) moveDir = ApplySeparation(moveDir);

        if (onRails) moveDir = SnapToFreeRail(myPos, moveDir, toWaypoint);

        // LA RATA TUERCE SU RUMBO ACA, Y SOLO ELLA.
        //
        // Es el unico punto en el que `RatAgility` toca el movimiento: el
        // pathfinding, la separacion y todo lo demas siguen siendo los de
        // siempre, para la Rata y para todos. Lo unico que cambia es que, en el
        // ultimo instante, alguien desvia la direccion ya decidida.
        //
        // Se hace asi y no metiendo el zigzag adentro de este script porque
        // `GoblinAI` lo comparten TODOS los enemigos — Goblin, Serpiente,
        // Tortuga, Vampiro y los jefes. Un zigzag aca adentro se lo comerian
        // todos, y ajustar la Rata pasaria a significar ajustar el juego
        // entero.
        float agilityBoost = 1f;

        if (agility != null)
        {
            // EL ZIGZAG DE LA RATA NO SOBREVIVE A LOS RIELES, y es mejor
            // apagarlo que dejarlo a medias. Todo su diseño es salir de la
            // linea en angulos imprevisibles; recortado a los ejes se
            // convierte en un vaiven de una casilla a izquierda y derecha, que
            // es MAS legible y mas facil de acertar que ir derecho — o sea lo
            // contrario de lo que la Rata busca.
            //
            // El acelerón si se queda: una rata rapida sigue siendo una rata
            // rapida sobre rieles. Lo que se pierde es la imprevisibilidad, y
            // eso queda anotado como rediseño pendiente en PLAN 10.6.
            if (!onRails && !recovering) moveDir = agility.Steer(moveDir);

            agilityBoost = agility.SpeedMultiplier;
        }

        // Encerrado: `SnapToFreeRail` no encontro ni una direccion libre. Se
        // queda quieto Y CON LA ANIMACION QUIETA — si no, se queda haciendo el
        // paso de caminata sin avanzar, que es la cara clasica de un enemigo
        // roto. Que salga de ahi es cosa de `EnemyStuckWatchdog`.
        if (moveDir.sqrMagnitude < 0.0001f)
        {
            rb.velocity = Vector2.zero;
            SetAnimSpeed(0f);
            return;
        }

        // LA TELARAÑA TAMBIEN LOS FRENA A ELLOS.
        //
        // Antes solo frenaba al jugador, y eso volvía la trampa de la Araña un
        // arma de un solo filo: ella cubría el piso y su propia horda caminaba
        // por encima como si nada. Peor, el jugador atrapado veía a los goblins
        // cruzar la tela a toda velocidad para alcanzarlo.
        //
        // Frenando a todos, la tela pasa a ser TERRENO —algo que está en el
        // mapa y le pasa a quien lo pise— en vez de un efecto dirigido. Eso
        // además le abre un uso al jugador: meterse en la tela puede convenir
        // si del otro lado viene la horda.
        //
        // La Araña se sigue excluyendo sola porque no pregunta (ver `WebField`).
        Vector2 velocity = moveDir * movementSpeed * agilityBoost;

        // Ver `RailRecentering`: va SUMADO y no mezclado, para que volver al
        // carril no le cueste velocidad de avance.
        if (onRails) velocity += RailRecentering(myPos, moveDir) * moveSpeed * speedMultiplier;

        rb.velocity = velocity;
        SetAnimSpeed(1f);
        UpdateAnimation(moveDir);
    }

    // Buffer estático (compartido entre TODAS las instancias, pero nunca
    // reentrante: ApplySeparation no llama nada que vuelva a usarlo antes
    // de terminar de leerlo) para no reservar un array nuevo en cada
    // llamada — esto corre TODOS los frames, para TODOS los goblins que se
    // están moviendo, así que era la fuente de basura más grande y más
    // directamente ligada a "cuantos más enemigos, peor" de todo el juego
    // (ver pedido de optimización). 16 alcanza de sobra para un radio de
    // separación tan chico.
    private static readonly Collider2D[] separationBuffer = new Collider2D[16];

    /// <summary>Cuánto lo frena la telaraña que está pisando: 1 sin tela, hasta
    /// casi detenido dentro de una bomba.
    ///
    /// Queda un piso de velocidad aunque la tela sea la peor: un enemigo
    /// clavado del todo deja de leerse como atrapado y pasa a leerse como roto,
    /// y además el jugador no podría saber si sigue vivo. Es el mismo criterio
    /// —y casi el mismo número— que el del jugador en `PlayerController`.</summary>
    private float WebSlowdown()
    {
        // Se pasa a sí mismo: la Araña se mueve con este mismo componente, y
        // es acá donde se atrapaba con su propia bomba. Ver `WebField`.
        float stick = WebField.GetStick(transform.position, gameObject);
        if (stick <= 0f) return 1f;

        return Mathf.Max(0.15f, 1f - stick);
    }

    private Vector2 ApplySeparation(Vector2 desiredDir)
    {
        Vector2 push = Vector2.zero;
        int count = 0;

        int hitCount = Physics2D.OverlapCircleNonAlloc(transform.position, separationRadius, separationBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            Collider2D other = separationBuffer[i];
            if (other == col) continue;

            GoblinAI otherGoblin = other.GetComponentInParent<GoblinAI>();
            bool playerObstacle = isConvertedAlly && playerTarget != null
                && other.transform.root == playerTarget.transform.root;
            if (otherGoblin == null && !playerObstacle) continue;
            if (otherGoblin == this) continue;

            Vector2 away = (Vector2)transform.position - (Vector2)other.transform.position;
            float dist = away.magnitude;

            if (dist < 0.01f)
            {
                away = Random.insideUnitCircle;
                dist = 0.01f;
            }

            push += away.normalized / dist;
            count++;
        }

        if (count == 0) return desiredDir;

        Vector2 blended = desiredDir + (push / count).normalized * separationWeight;
        return blended.sqrMagnitude > 0.0001f ? blended.normalized : desiredDir;
    }

    /// <summary>Recorta la direccion a los rieles, PERO SOLO A UNA QUE ESTE
    /// LIBRE DE VERDAD.
    ///
    /// ESTE ERA EL ATASCO. Antes aca se llamaba `GridRails.SnapDirection` a
    /// secas: redondeaba a las ocho direcciones de la grilla y se la entregaba
    /// a la fisica sin preguntarle al mapa si por ahi se podia pasar. Cuando el
    /// redondeo caia contra una pared —o contra un Cofre, que ocupa su casilla
    /// igual que una pared— el cuerpo quedaba empujandola, la fisica le anulaba
    /// la velocidad, y el enemigo se quedaba ahi para siempre con un camino
    /// perfecto en la mano y `pathIndex` clavado en el primer waypoint. Visto
    /// desde el juego era exactamente "los enemigos quieren llegar atravesando
    /// la pared en vez de sacarle la vuelta".
    ///
    /// El error de fondo era una asimetria: el JUGADOR sobre rieles se mueve
    /// con `GridRails.TryGetStep`, que no deja entrar a una casilla ocupada ni
    /// cortar esquinas en diagonal. Los enemigos no pasaban por ahi. Ahora si,
    /// y ademas quedan las dos cosas con la misma idea de "libre" —
    /// `TryGetStep` consulta tambien los Cofres y las Barricadas, que no son
    /// tiles y no se ven mirando el tilemap.
    ///
    /// EL ORDEN DE LOS CANDIDATOS ES EL DISENO. La separacion es un empujon
    /// entre vecinos; el camino es la intencion. Asi que si el empujon lo manda
    /// contra la madera, lo que se abandona es el empujon, no el camino.</summary>
    private Vector2 SnapToFreeRail(Vector2 myPos, Vector2 blended, Vector2 toWaypoint)
    {
        // ACOMODARSE ADENTRO DE LA PROPIA CASILLA NO ES UN PASO DE RIEL, y
        // tratarlo como tal era el otro bug de las diagonales.
        //
        // EL CASO. El enemigo entra en diagonal a la casilla que reservo y
        // queda descentrado — en diagonal `RailRecentering` esta apagado a
        // proposito, asi que nadie lo trae al centro. Para terminar de
        // plantarse le falta, digamos, bajar media casilla.
        //
        // `IsRailStepFree` le pregunta a `GridRails.TryGetStep` si puede dar
        // ese paso, y `TryGetStep` entiende "paso" como "entrar a la celda de
        // al lado". Cuando esa vecina es pared contesta que no — bien, para la
        // pregunta que le hicieron. Pero el cuerpo no queria cambiar de celda:
        // queria moverse ADENTRO de la suya, que ya es pisable porque esta
        // parado en ella.
        //
        // Y el respaldo de mas abajo existe solo para las diagonales: con un
        // EJE bloqueado no hay a donde bajarse, asi que se devolvia
        // `Vector2.zero` y `MoveAlongPath` lo dejaba con velocidad y animacion
        // en cero. Congelado a media casilla de su lugar, pegado al jugador y
        // descentrado — o sea tambien fuera de la caja de ataque. "No avanza y
        // no pega", que es el reporte textual.
        //
        // Medido en `Tools/sim_diagonales.py`: pasaba en el 100% de los
        // acercamientos diagonales con una pared al lado del jugador, y en
        // ninguno de los rectos. Esa es la asimetria del reporte.
        //
        // NO ABRE NINGUN AGUJERO. El destino esta adentro de una celda en la
        // que el cuerpo YA esta parado, asi que no hay pared que cruzar ni
        // vertice que cortar: no se puede atravesar nada que no se estuviera
        // pisando. La regla de las diagonales queda intacta para todo paso que
        // si cambia de celda.
        if (StaysInsideOwnCell(myPos, toWaypoint))
        {
            Vector2 inPlace = GridRails.SnapDirection(toWaypoint);
            if (inPlace.sqrMagnitude > 0.0001f) return inPlace;
        }

        Vector2 withSeparation = GridRails.SnapDirection(blended);
        if (IsRailStepFree(myPos, withSeparation)) return withSeparation;

        Vector2 towardPath = GridRails.SnapDirection(toWaypoint);
        if (towardPath != withSeparation && IsRailStepFree(myPos, towardPath)) return towardPath;

        // Y si lo que esta tapado es la DIAGONAL, se baja a los ejes en vez de
        // darse por vencido: primero el eje al que le falta mas camino. Es la
        // forma de rozar una esquina y seguir, que es justo lo que el A* espera
        // que pase — el camino sigue siendo bueno, lo unico que no se podia era
        // cruzar el vertice.
        Vector2Int dir = ToRailDir(towardPath);

        if (dir.x != 0 && dir.y != 0)
        {
            bool xFirst = Mathf.Abs(toWaypoint.x) >= Mathf.Abs(toWaypoint.y);

            Vector2 primary = xFirst ? new Vector2(dir.x, 0f) : new Vector2(0f, dir.y);
            Vector2 secondary = xFirst ? new Vector2(0f, dir.y) : new Vector2(dir.x, 0f);

            if (IsRailStepFree(myPos, primary)) return primary;
            if (IsRailStepFree(myPos, secondary)) return secondary;
        }

        // Encerrado de verdad. Se queda quieto a proposito y no se fuerza nada:
        // el que sabe sacarlo de un lugar imposible es `EnemyStuckWatchdog`, y
        // forzarle aca una direccion contra la pared es volver al bug.
        return Vector2.zero;
    }

    /// <summary>True si lo que le falta para llegar al waypoint no lo saca de
    /// la celda en la que ya esta. Ver el comentario de `SnapToFreeRail`.
    ///
    /// Se compara CELDA CONTRA CELDA y no por distancias para que el criterio
    /// sea el mismo que usa `GridRails` en todos lados — un umbral aparte se
    /// desincroniza del tamaño de celda en cuanto alguien lo cambie.</summary>
    private static bool StaysInsideOwnCell(Vector2 myPos, Vector2 toWaypoint)
    {
        if (!GridRails.Ready) return false;

        return GridRails.CellCenter(myPos + toWaypoint) == GridRails.CellCenter(myPos);
    }

    /// <summary>Si el enemigo puede dar ESE paso de riel.
    ///
    /// ====================== EL REBOTE AL LADO DE LA ESCALERA ======================
    ///
    /// Reporte: "goblin se atoro a un lado de escalera subiendo y bajando en
    /// bucle un buen rato hasta que solo se desatoro".
    ///
    /// LA CAUSA eran DOS SISTEMAS QUE NO SE PONIAN DE ACUERDO SOBRE LOS HUECOS:
    ///
    ///  - El A* del enemigo usa `obstacleTilemaps`, que SI incluye
    ///    "Tilemap - Holes" (ver donde se arma, en `ResolveTilemaps`). Para el
    ///    camino, un hueco es pared: lo rodea.
    ///  - `GridRails.TryGetStep` usa `BlockingTilemaps`, que NO los incluye, y
    ///    con razon: para el JUGADOR caerse es una forma legitima de moverse
    ///    —el hueco del final del pasillo ES la bajada al piso siguiente— asi
    ///    que los rieles lo dejan pisar.
    ///
    /// Puesto uno al lado del otro, el bucle se arma solo:
    ///
    ///   1. El A* traza un camino que RODEA el hueco.
    ///   2. La separacion entre vecinos corre la direccion un poco, y
    ///      `SnapDirection` la redondea al eje mas cercano — que al lado de un
    ///      hueco de 2x2 puede ser el que apunta ADENTRO.
    ///   3. `TryGetStep` dice que si, porque los huecos no le bloquean nada.
    ///   4. El enemigo se mete hacia el hueco, se sale del camino.
    ///   5. El repath siguiente lo saca, porque el A* vuelve a rodear.
    ///   6. Volver al 2.
    ///
    /// Eso es el "sube y baja" del reporte, y tambien explica que se
    /// desatorara solo: basta con que un repath o la separacion den una
    /// direccion que no apunte al hueco para que la pelea termine.
    ///
    /// ====================== EL ARREGLO ES PONERLOS DE ACUERDO ======================
    ///
    /// No se toca `GridRails`: cambiarlo ahi le sacaria al jugador la caida
    /// deliberada, que es una mecanica (la bajada de piso, el rescate del gato
    /// en el pozo). Lo que se agrega es que el enemigo, ademas de preguntar si
    /// el riel lo deja, pregunte si el destino es pisable PARA EL — con sus
    /// propios tilemaps, los mismos que uso su A*.
    ///
    /// Con las dos respuestas de acuerdo, el paso hacia el hueco deja de ser
    /// legal y el camino que el A* ya habia trazado se respeta. No hay
    /// teletransporte, ni empujon, ni cambio de velocidad, ni se toca el
    /// `EnemyStuckWatchdog`: lo unico que cambia es que las dos mitades del
    /// movimiento miran el mismo mapa.</summary>
    private bool IsRailStepFree(Vector2 from, Vector2 snapped)
    {
        Vector2 destination;
        if (!GridRails.TryGetStep(from, ToRailDir(snapped), out destination)) return false;

        // Y el hueco tampoco. Sin tilemaps todavia resueltos se deja pasar: es
        // el primer cuadro de vida del enemigo, y frenarlo ahi seria inventar
        // un atasco en vez de arreglar uno.
        if (obstacleTilemaps == null) return true;

        return GridPathfinder.IsWalkableWorld(destination, obstacleTilemaps);
    }

    /// <summary>De la direccion redondeada (donde una diagonal vale 0.707) al
    /// paso de celdas que entiende `GridRails`.</summary>
    private static Vector2Int ToRailDir(Vector2 snapped)
    {
        return new Vector2Int(Mathf.RoundToInt(snapped.x), Mathf.RoundToInt(snapped.y));
    }

    /// <summary>Lo que le falta para estar centrado en su carril, perpendicular
    /// a donde camina.
    ///
    /// POR QUE HACE FALTA. Comprobar que la casilla de al lado este libre no
    /// alcanza si el cuerpo no va centrado en su fila: un enemigo a media
    /// casilla de altura que camina hacia la izquierda tiene medio cuerpo
    /// metido en la fila de abajo, y si ahi hay pared choca con ella aunque el
    /// paso que pidio fuera legal. La casilla estaba libre; el cuerpo no cabia.
    /// Eso tambien terminaba en velocidad cero.
    ///
    /// Y es lo que hace que se vean sobre rieles y no a la deriva: el A* da
    /// centros de casilla, pero la separacion entre vecinos los va corriendo de
    /// la linea, y sin nada que los traiga de vuelta ese corrimiento se queda
    /// para siempre. Caminar en horizontal converge a la linea de la fila,
    /// caminar en vertical a la de la columna.
    ///
    /// EN DIAGONAL NO SE APLICA: ahi los dos ejes ya se estan moviendo y no hay
    /// ningun carril al que volver.</summary>
    private static Vector2 RailRecentering(Vector2 myPos, Vector2 moveDir)
    {
        bool horizontal = Mathf.Abs(moveDir.x) > 0.5f && Mathf.Abs(moveDir.y) < 0.5f;
        bool vertical = Mathf.Abs(moveDir.y) > 0.5f && Mathf.Abs(moveDir.x) < 0.5f;

        if (!horizontal && !vertical) return Vector2.zero;

        Vector2 center = GridRails.CellCenter(myPos);
        float offset = horizontal ? center.y - myPos.y : center.x - myPos.x;

        // Proporcional y con techo: sin techo, un cuerpo recien empujado lejos
        // de su carril pegaria un tiron lateral mas rapido que su propia
        // caminata, y se leeria como un resbalon. Con techo, vuelve al carril
        // mientras avanza.
        float pull = Mathf.Clamp(offset * RailRecenterGain, -RailRecenterMax, RailRecenterMax);

        return horizontal ? new Vector2(0f, pull) : new Vector2(pull, 0f);
    }

    /// <summary>Cuanto tira el recentrado por casilla de desvio.</summary>
    private const float RailRecenterGain = 4f;

    /// <summary>Techo del recentrado, como fraccion de su velocidad.</summary>
    private const float RailRecenterMax = 0.5f;

    private void UpdateStuckDetection(Vector2 position, float intendedSpeed)
    {
        stuckCheckTimer -= Time.deltaTime;
        if (stuckCheckTimer > 0f) return;

        float moved = Vector2.Distance(position, stuckCheckPosition);
        stuckCheckPosition = position;
        stuckCheckTimer = stuckCheckInterval;

        // Una telaraña o el hielo pueden reducir mucho el avance sin que
        // haya un obstáculo. Compara con el avance posible en este intervalo.
        float threshold = Mathf.Min(stuckDistanceThreshold, intendedSpeed * stuckCheckInterval * 0.4f);
        if (moved >= threshold) return;

        // Deja de empujar en la dirección elegida por la separación. Busca
        // un rodeo con la grilla actual y vuelve al centro del carril si hace falta.
        unstuckRecoveryTimer = unstuckNudgeDuration;
        pathRecalcTimer = 0f;
    }

    private void SetFacing(Vector2 facing)
    {
        if (facing == Vector2.zero) return;
        if (proceduralAnimator is SpriteSheetAnimator activeSheet
            && activeSheet.IsPlayingOneShot)
            return;

        lastFacing = facing.normalized;

        if (Mathf.Abs(facing.y) >= Mathf.Abs(facing.x))
        {
            lastDirection = facing.y > 0 ? "Up" : "Down";
            spriteRenderer.flipX = false;
        }
        else
        {
            lastDirection = "Side";
            spriteRenderer.flipX = sideSpriteFacesRight ? facing.x < 0 : facing.x > 0;
        }
    }

    private void UpdateAnimation(Vector2 facing)
    {
        // Conserva el conjuro de una sola reproducción hasta que termine.
        if (proceduralAnimator is SpriteSheetAnimator activeSheet
            && activeSheet.IsPlayingOneShot)
            return;

        if (facing == Vector2.zero) return;

        SetFacing(facing);

        string state = "Walk_" + lastDirection;
        bool sheetNeedsState = proceduralAnimator is SpriteSheetAnimator sheetAnimator
            && !sheetAnimator.IsPlayingOneShot
            && sheetAnimator.CurrentState != state;
        if (state != currentState || sheetNeedsState)
        {
            PlayAnim(state);
            currentState = state;
        }
    }

    /// <summary>Usa el Animator real si hay uno asignado — si no (ver
    /// proceduralAnimator, ej. la Serpiente), cae al reemplazo liviano que
    /// cicla sprites generados por código.</summary>
    private void PlayAnim(string state)
    {
        if (state == "Death_Down")
        {
            // MORIR CORTA LA PASADA DE "ME PEGARON". Si no, sus cuadros le
            // seguirian reescribiendo el sprite al cadaver: el goblin se
            // quedaria de pie encima de su propia animacion de morir.
            if (reactionSheets != null) reactionSheets.Stop();
        }

        if (state == "Death_Down" && deathSheetAnimator != null)
        {
            // Detén el clip de caminata antes de que pueda sobrescribir los
            // sprites que va cambiando GoblinDeathSheetAnimator.
            if (animator != null)
                animator.enabled = false;

            if (deathSheetAnimator.PlayDeath())
                return;

            if (animator != null)
                animator.enabled = true;
        }

        if (animator != null) animator.Play(state);
        else proceduralAnimator?.Play(state);
    }

    /// <summary>Para quien mueve al enemigo por su cuenta y necesita que las
    /// patas acompanien — hoy la embestida del jefe (ver
    /// `GoblinChargeAttack`), que lo desplaza mucho mas rapido que su caminata
    /// normal y con la animacion al ritmo de siempre se veia patinando.</summary>
    public void OverrideAnimSpeed(float speed)
    {
        SetAnimSpeed(speed);
    }

    /// <summary>Su velocidad de caminata actual, ya con las mejoras aplicadas.
    /// La embestida la usa para saber cuanto mas rapido va que de costumbre y
    /// acelerar la animacion en esa misma proporcion.</summary>
    public float WalkSpeed => moveSpeed;

    private void SetAnimSpeed(float speed)
    {
        if (animator != null) animator.speed = speed;
        else if (proceduralAnimator != null) proceduralAnimator.Speed = speed;
    }

    private void OnDrawGizmos()
    {
        if (!showDebugGizmos) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, EffectiveAttackRadius);

        Tilemap[] tilemapsForGizmo = obstacleTilemaps ?? new[] { wallsTilemap, objectsTilemap };

        int radius = 6;
        Vector2 origin = transform.position;
        for (int dx = -radius; dx <= radius; dx++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                Vector2 sample = origin + new Vector2(dx, dy);
                Vector2 cellCenter = GridPathfinder.DebugCellCenter(sample, tilemapsForGizmo);
                bool walkable = GridPathfinder.IsWalkableWorld(sample, tilemapsForGizmo);
                Gizmos.color = walkable ? new Color(0, 1, 0, 0.35f) : new Color(1, 0, 0, 0.55f);
                Gizmos.DrawCube(cellCenter, Vector3.one * 0.85f);
            }
        }

        if (path == null || path.Count == 0) return;

        Gizmos.color = Color.cyan;
        Vector3 prev = transform.position;
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 point = path[i];
            Gizmos.DrawLine(prev, point);
            Gizmos.DrawSphere(point, i == pathIndex ? 0.12f : 0.07f);
            prev = point;
        }
    }

    private void HandleDied()
    {
        ClearAttackBlocker();

        // Si era la Arania, se libera el lugar: la regla de "nunca dos a la
        // vez" la lleva el spawner, y sin este aviso creeria para siempre que
        // sigue viva y no saldria ninguna mas en toda la partida.
        SpiderSpawner.NotifyDied(this);

        // Un cadaver no ocupa lugar. `OnDisable` tambien suelta la casilla,
        // pero el cuerpo se queda en pantalla un segundo antes de destruirse y
        // ese segundo es justo cuando otro quiere entrar a pegar.
        GridCrowding.Release(this);
        hasApproachSlot = false;

        isDead = true;
        PlayerProgress.EnemiesKilled++;
        rb.velocity = Vector2.zero;
        if (col != null) col.enabled = false;

        bool silent = pendingSilentDeath;
        pendingSilentDeath = false;
        bool vortexLootBurst = pendingVortexLootBurst;
        pendingVortexLootBurst = false;

        if (silent)
        {
            // Absorbido por el Vórtice: ya se fue encogiendo hasta casi
            // desaparecer (ver VortexEffect) — se lo traga sin animación de
            // muerte ni dejar cadáver tirado.
            spriteRenderer.enabled = false;
        }
        else
        {
            SetAnimSpeed(1f);
            PlayAnim("Death_Down");
        }

        // Casi siempre 1 (chance normal, sin cambios) — el Vórtice es el
        // único que la baja, para los goblins que arrastra hasta el centro
        // (ver KillWithReducedLoot). Se resetea acá mismo para no arrastrar
        // el valor si este componente se llegara a reusar alguna vez.
        float lootChance = pendingLootChanceMultiplier;
        pendingLootChanceMultiplier = baseLootChanceMultiplier;

        if (Random.value <= lootChance)
        {
            if (coinPickupPrefab != null && Random.value <= coinDropChance)
            {
                int dropCount = Random.Range(minCoinDrop + PlayerProgress.CoinDropBonus, maxCoinDrop + PlayerProgress.CoinDropBonus + 1);
                int totalValue = dropCount * coinValue;

                // En vez de una CoinPickup por unidad (podía ser un montón de monedas
                // sueltas con loot grande), se reparte en pocas pilas agrupadas — ver CoinStacker.
                foreach (int stackValue in CoinStacker.Split(totalValue))
                {
                    CoinPickup coin = Instantiate(coinPickupPrefab, transform.position, Quaternion.identity);
                    if (vortexLootBurst) ApplyVortexLootBurst(coin);
                    coin.Setup(stackValue);
                }
            }

            float effectiveArrowDropChance = Mathf.Clamp01(arrowDropChance + PlayerProgress.ArrowChanceBonus);
            if (arrowPickupPrefab != null && Random.value <= effectiveArrowDropChance)
            {
                int arrowCount = Random.Range(minArrowDrop, maxArrowDrop + 1);
                for (int i = 0; i < arrowCount; i++)
                {
                    ArrowPickup pickup = Instantiate(arrowPickupPrefab, transform.position, Quaternion.identity);
                    if (vortexLootBurst) ApplyVortexLootBurst(pickup);
                }
            }

            // La chance de flecha especial parte de una fracción CHICA de la
            // chance de flecha común de ESE mismo goblin (incluye el bono de
            // Suerte) — no un número fijo aparte, así sube/baja junto con la
            // flecha normal, pero sin acumularse tan rápido como antes.
            float specialArrowDropChance = effectiveArrowDropChance * specialArrowDropChanceMultiplier;

            // El veneno es más débil que las otras, así que compensa saliendo
            // un poco más seguido — mismo criterio que ya tienen los stats por
            // ronda. La Explosiva y el Vórtice pegan mucho más fuerte que el
            // resto, así que van al revés: salen bastante menos seguido.
            float poisonDropChance = Mathf.Clamp01(specialArrowDropChance * poisonDropChanceBonusMultiplier);
            float explosiveDropChance = specialArrowDropChance * explosiveDropChanceMultiplier;
            float vortexDropChance = specialArrowDropChance * vortexDropChanceMultiplier;
            float lightDropChance = specialArrowDropChance * lightDropChanceMultiplier;

            DropSpecialArrow(ArrowType.Fuego, PlayerProgress.FireArrowUnlocked, specialArrowDropChance, vortexLootBurst);
            DropSpecialArrow(ArrowType.Veneno, PlayerProgress.PoisonArrowUnlocked, poisonDropChance, vortexLootBurst);
            DropSpecialArrow(ArrowType.Explosiva, PlayerProgress.ExplosiveArrowUnlocked, explosiveDropChance, vortexLootBurst);
            DropSpecialArrow(ArrowType.Rayo, PlayerProgress.LightningArrowUnlocked, specialArrowDropChance, vortexLootBurst);
            DropSpecialArrow(ArrowType.Hielo, PlayerProgress.IceArrowUnlocked, specialArrowDropChance, vortexLootBurst);
            DropSpecialArrow(ArrowType.Luz, PlayerProgress.LightArrowUnlocked, lightDropChance, vortexLootBurst);
            DropSpecialArrow(ArrowType.Perforante, PlayerProgress.PiercingArrowUnlocked, specialArrowDropChance, vortexLootBurst);
            DropSpecialArrow(ArrowType.Viento, PlayerProgress.WindArrowUnlocked, specialArrowDropChance, vortexLootBurst);
            DropSpecialArrow(ArrowType.Telarana, PlayerProgress.WebArrowUnlocked, specialArrowDropChance, vortexLootBurst);
            DropSpecialArrow(ArrowType.Espejismo, PlayerProgress.MirageArrowUnlocked, specialArrowDropChance, vortexLootBurst);
            DropSpecialArrow(ArrowType.Vortice, PlayerProgress.VortexArrowUnlocked, vortexDropChance, vortexLootBurst);

            TryDropDeathTrap();
            TryDropCrate();
        }

        Destroy(gameObject, silent ? 0f : 1f);
    }

    /// <summary>Al morir, este goblin tiene una chance de dejar una caja
    /// rompible tirada cerca — mismo mecanismo que Trampas al Morir (cae
    /// desde arriba con FallingTrapSpawn, encajada al centro de la celda
    /// caminable más cercana) pero con la vida MÁXIMA actual de este mismo
    /// goblin (`health.MaxHealth`, ya escalada por ronda) en vez de la que
    /// trae el Prefab. A diferencia de Trampas al Morir, esto NO depende de
    /// ninguna habilidad desbloqueada — es un drop base, como las monedas o
    /// las flechas.</summary>
    /// <summary>Lo mas dura que puede llegar a ser una caja soltada, en
    /// multiplos de la vida que trae su propio Prefab. Ver `TryDropCrate`.
    /// </summary>
    private const int CrateHealthMaxMultiplier = 3;

    private void TryDropCrate()
    {
        // En el techo, la caja de muestra la coloca RooftopTutorial en el
        // momento exacto de explicarla. Los drops aleatorios de enemigos
        // pueden adelantarse y confundirse con esa caja. TutorialLevel usa
        // TutorialProgress, así que esta restricción termina al cerrar o
        // saltar el tutorial y no afecta el nivel 1 aunque recargue la misma
        // escena.
        if (TutorialLevel.IsActive) return;

        if (crateDropPrefabs == null || crateDropPrefabs.Length == 0) return;
        if (Random.value > crateDropChance) return;

        BreakableCrate prefab = crateDropPrefabs[Random.Range(0, crateDropPrefabs.Length)];
        if (prefab == null) return;

        Vector2 candidate = (Vector2)transform.position + Random.insideUnitCircle * crateScatterRadius;
        Vector2 landingSpot = GridPathfinder.FindNearestWalkable(candidate, obstacleTilemaps, 6);

        // A diferencia de las trampas (que se instancian y recién DESPUÉS se
        // reposicionan), acá conviene instanciar YA en la posición final: la
        // caja se registra sola como obstáculo de pathfinding en su propio
        // Awake (LootDropperBase, igual que Cofre/Estante) — si se moviera
        // recién después, quedaría registrada en la celda vieja (la del
        // Prefab) en vez de donde realmente cae.
        Vector3 spawnPosition = new Vector3(landingSpot.x, landingSpot.y, crateSpawnZ);
        BreakableCrate crate = Instantiate(prefab, spawnPosition, Quaternion.identity);
        crate.SetSnowSurfacePlacement(SnowField.HasSnow(landingSpot));

        // LA CAJA NO HEREDA LA VIDA DEL GOBLIN TAL CUAL, Y ESE ERA EL BUG.
        //
        // La idea original tenia sentido: un enemigo mas duro deja una caja mas
        // dura. El problema es que la vida de un goblin crece sin techo ronda a
        // ronda, asi que en rondas altas aparecian cajas de MADERA con 2900 de
        // vida — mas que varios jefes. Una caja que aguanta eso deja de leerse
        // como algo rompible y pasa a ser una pared que da monedas.
        //
        // Ahora el piso es lo que dice su propio Prefab y el techo es un
        // multiplo de eso. Sigue escalando —una caja de ronda 10 es mas dura
        // que una de ronda 1— pero nunca mas alla de lo que una caja de madera
        // puede ser sin dejar de parecerlo.
        Health crateHealth = crate.GetComponent<Health>();

        if (crateHealth != null && health != null)
        {
            int natural = Mathf.Max(1, crateHealth.MaxHealth);
            int capped = Mathf.Min(health.MaxHealth, natural * CrateHealthMaxMultiplier);

            crateHealth.SetMaxHealth(Mathf.Max(natural, capped));
        }

        FallingTrapSpawn fall = crate.gameObject.AddComponent<FallingTrapSpawn>();
        fall.Setup(crateFallHeight, crateFallDuration, crateDustColor);
    }

    /// <summary>Nivel actual (0 a 5) de la mejora propia de esta habilidad
    /// en la Tienda — 0 = sin comprar nada, usa Death Trap Drop Chance tal
    /// cual.</summary>
    private int GetDeathTrapUpgradeLevel()
    {
        return Mathf.Clamp(PlayerProgress.DeathTrapsUpgradePurchases, 0, deathTrapDropChanceByLevel.Length);
    }

    private float GetEffectiveDeathTrapDropChance()
    {
        int level = GetDeathTrapUpgradeLevel();
        return level <= 0 ? deathTrapDropChance : deathTrapDropChanceByLevel[level - 1];
    }

    private int GetEffectiveDeathTrapLifetimeRounds()
    {
        int level = GetDeathTrapUpgradeLevel();
        return level <= 0 ? 1 : deathTrapLifetimeRoundsByLevel[level - 1];
    }

    /// <summary>Habilidad "Trampas al Morir" — si está desbloqueada, este
    /// goblin tiene una chance (según el nivel comprado) de dejar una o más
    /// trampas tiradas cerca de donde murió (más de una solo en el nivel 5,
    /// ver Death Trap Multi Drop Count At Max Level). Cada punto se encaja
    /// solo al centro de la celda caminable más cercana (nunca en una
    /// pared/hueco), separado de las demás trampas de esta misma tanda para
    /// que no se encimen, y la trampa instanciada "cae" desde arriba con
    /// `FallingTrapSpawn` en vez de aparecer de golpe.</summary>
    private void TryDropDeathTrap()
    {
        if (!PlayerProgress.DeathTrapsUnlocked) return;
        if (deathTrapPrefabs == null || deathTrapPrefabs.Length == 0) return;
        if (Random.value > GetEffectiveDeathTrapDropChance()) return;

        int level = GetDeathTrapUpgradeLevel();
        int count = level >= deathTrapDropChanceByLevel.Length ? deathTrapMultiDropCountAtMaxLevel : 1;
        int lifetimeRounds = GetEffectiveDeathTrapLifetimeRounds();

        var placedSpots = new List<Vector2>(count);

        for (int i = 0; i < count; i++)
        {
            GameObject prefab = deathTrapPrefabs[Random.Range(0, deathTrapPrefabs.Length)];
            if (prefab == null) continue;

            Vector2 landingSpot = FindDeathTrapLandingSpot(placedSpots);
            placedSpots.Add(landingSpot);

            // Ojo con esto: NI "landingSpot" (Vector2, se pasaría con Z=0) NI
            // el Z propio del Prefab de la trampa sirven acá — el Prefab base
            // (Spike) y por lo tanto este Variant tienen un Z guardado roto
            // (-1047.68, un valor perdido de algún momento anterior) que no
            // tiene nada que ver con el que usan las trampas puestas a mano
            // en el nivel (esas sí están bien, en -1). Con cualquiera de esos
            // dos Z la trampa queda funcionando bien para la colisión (2D no
            // le importa el Z) pero renderizada fuera de foco/del rango
            // visible de la cámara — invisible pero sigue lastimando. Por eso
            // acá se fuerza explícitamente el mismo Z que usan las trampas
            // puestas a mano (deathTrapSpawnZ), sin importar qué traiga el
            // Prefab.
            GameObject trap = Instantiate(prefab);
            Vector3 trapPosition = trap.transform.position;
            trapPosition.x = landingSpot.x;
            trapPosition.y = landingSpot.y;
            trapPosition.z = deathTrapSpawnZ;
            trap.transform.position = trapPosition;

            // Es una trampa DEL JUGADOR (la suelta su habilidad "Trampas al
            // Morir"), así que no puede lastimarlo a él. Era el caso que
            // destapó el gatito rescatado: su powerup prende habilidades al
            // azar, entre ellas esta, y de golpe el mapa se llenaba de pinchos
            // propios con los que el jugador se lastimaba.
            Spike trapSpike = trap.GetComponent<Spike>();
            if (trapSpike != null) trapSpike.SetOnlyDamageGoblins();

            FallingTrapSpawn fall = trap.AddComponent<FallingTrapSpawn>();
            fall.Setup(deathTrapFallHeight, deathTrapFallDuration, deathTrapDustColor);

            // Nunca dura más de "lifetimeRounds" rondas completas — se
            // autodestruye sola apenas arrancan esa cantidad de rondas
            // nuevas desde que se soltó (ver DeathTrapLifetime).
            DeathTrapLifetime lifetime = trap.AddComponent<DeathTrapLifetime>();
            lifetime.Setup(lifetimeRounds);
        }
    }

    /// <summary>Busca un punto de aterrizaje que no quede pegado a ninguno
    /// de los ya elegidos en esta misma tanda (Death Trap Multi Drop Min
    /// Separation) — hasta 8 intentos; si ninguno da separado (mapa muy
    /// angosto, mala suerte), se queda con el último candidato de todos
    /// modos, mejor una trampa encimada que ninguna.</summary>
    private Vector2 FindDeathTrapLandingSpot(List<Vector2> alreadyPlaced)
    {
        for (int attempt = 0; attempt < 8; attempt++)
        {
            Vector2 candidate = (Vector2)transform.position + Random.insideUnitCircle * deathTrapScatterRadius;
            Vector2 spot = GridPathfinder.FindNearestWalkable(candidate, obstacleTilemaps, 6);

            bool tooClose = false;
            foreach (Vector2 other in alreadyPlaced)
            {
                if (Vector2.Distance(spot, other) < deathTrapMultiDropMinSeparation)
                {
                    tooClose = true;
                    break;
                }
            }

            if (!tooClose) return spot;
        }

        Vector2 fallbackCandidate = (Vector2)transform.position + Random.insideUnitCircle * deathTrapScatterRadius;
        return GridPathfinder.FindNearestWalkable(fallbackCandidate, obstacleTilemaps, 6);
    }

    /// <summary>Cuanto mas probable es que caiga un tipo que el jugador YA
    /// tiene. Pedido textual: "el doble".
    ///
    /// ====================== POR QUE PREMIAR LO QUE YA TENES ======================
    ///
    /// Suena al reves —parece que deberia regalarte lo que te falta— y no lo
    /// es. Con todos los tipos igual de probables, el jugador junta de a una
    /// flecha de siete clases distintas y no llega a usar ninguna: cada tipo
    /// se gasta en dos disparos y vuelve a quedarse sin.
    ///
    /// Doblando lo que ya tenes, las tiradas se ACUMULAN sobre lo que
    /// empezaste a usar. Se arma solo un tipo favorito por partida sin que
    /// nadie lo elija, y el jugador llega a tener suficientes de algo como
    /// para que ese algo cambie como pelea.</summary>
    private const float KnownArrowBias = 2f;

    private void DropSpecialArrow(ArrowType type, bool unlocked, float dropChance, bool vortexLootBurst = false)
    {
        if (!unlocked || arrowPickupPrefab == null) return;

        if (PlayerAttack.PlayerHasArrowsOf(type))
            dropChance = Mathf.Clamp01(dropChance * KnownArrowBias);

        if (Random.value > dropChance) return;

        ArrowPickup pickup = Instantiate(arrowPickupPrefab, transform.position, Quaternion.identity);
        if (vortexLootBurst) ApplyVortexLootBurst(pickup);
        pickup.Setup(type);
    }
}
