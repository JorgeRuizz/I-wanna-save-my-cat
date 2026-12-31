using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Puramente visual — hace que el Centro de Energía se sienta más "vivo" en
/// vez de un sprite estático quieto: rueda apoyado en el suelo por defecto y
/// flota con un bamboleo suave al comprar Levitación, pulsa de tamaño como si
/// respirara energía, y chispas de electricidad salen
/// disparadas desde el borde del planeta hacia afuera, cerquita (no giran
/// alrededor, ni viajan lejos — a pedido del usuario, después de ver que la
/// primera versión con rayos de línea llegaba demasiado lejos y se veía rara).
///
/// El planeta se dibuja en un GameObject hijo ("Visual") con su propia
/// escala, no directo en la raíz — así el tamaño en pantalla se controla
/// aparte (`Core Visual Scale`) sin tocar el transform real del Centro (el
/// que usan Health/HitFeedback/Targetable). El SpriteRenderer que ya traía
/// el Prefab en la raíz se apaga en vez de reusarlo (mismo criterio que
/// terminó necesitando `AbilityPickup` — más confiable crear uno nuevo).
///
/// También implementa `IKnockbackable` — el jugador puede empujar el Centro
/// con la daga para acomodarlo de lugar (sin hacerle daño, ver
/// `PlayerMelee.PerformAttack`) y los goblins lo empujan un poco al pegarle
/// de verdad (mismo `HitFeedback` de siempre, generalizado — ver
/// `IKnockbackable`). El empujón mueve la posición de "reposo" del Centro
/// para siempre, no es un rebote que vuelve solo — así el jugador puede
/// reacomodarlo a su gusto. Esa posición sobrevive rondas y reinicios de
/// ronda solos (el GameObject nunca se destruye entre rondas, solo revive su
/// Health — ver `RoundHealReset`) y solo vuelve a la original de fábrica con
/// "Empezar de Nuevo" (que recarga la escena entera).
///
/// Al morir (`Health.OnDied`), en vez de desaparecer el GameObject entero
/// (rompería a `RoundHealReset`/`EnergyCenterGuard`, que lo buscan por tag
/// para revivirlo/matarlo la próxima ronda), se oculta el planeta y explota
/// en chispas eléctricas azules que salen disparadas y se desvanecen. Vuelve a
/// aparecer solo si algo lo revive (`Health.ReviveFull`, al empezar la
/// siguiente ronda).
/// </summary>
public class EnergyCenterEffects : MonoBehaviour, IKnockbackable
{
    /// <summary>True durante el foco ralentizado de muerte del Centro. El
    /// flujo de Game Over del jugador espera a que esta presentación termine.</summary>
    public static bool IsDeathPresentationActive { get; private set; }

    /// <summary>Con qué queda registrada la muerte de un Centro que se cayó a
    /// un hueco. Va aparte de las otras causas para que, si algún día la
    /// pantalla de Game Over quiere distinguir "te lo rompieron" de "se te
    /// cayó", el dato ya esté.</summary>
    public const string HoleFallSourceName = "Centro caído al hueco";

    /// <summary>El color con el que se identifica al Centro de Energía fuera
    /// del mundo — hoy lo usa la torre de progreso del HUD para prender la
    /// ventana del piso (ver `TowerProgressHud`).
    ///
    /// Es el mismo celeste eléctrico de sus chispas y sus rayos
    /// (`sparkColor`/`boltColor`), que es lo que de verdad lo identifica de
    /// un vistazo: el planeta en sí es azul y verde como cualquier mundo,
    /// pero la electricidad alrededor es suya y de nadie más. Vive acá, en el
    /// propio Centro, para que el día que se le cambie el color no haya que
    /// acordarse de ir a buscar dónde más estaba copiado a mano.</summary>
    public static readonly Color SignatureColor = new Color(0.6f, 0.9f, 1f);

    [Header("Sprite del núcleo (opcional — dejalo en None para usar el planeta Tierra generado por código, ver EarthSpriteFactory. El Orbe Orbital del jugador sigue usando el corazón de siempre, HeartSpriteFactory — son dibujos separados a propósito)")]
    [SerializeField] private Sprite coreSprite;

    [Tooltip("Color de la barra de vida del Centro en el mundo. Es el MISMO azul cielo que usa su barra en el HUD de arriba (ver TopHud.energyHpColor): el Centro es un aliado, y una barra roja lo contaba como enemigo.")]
    [SerializeField] private Color worldHealthBarColor = new Color(0.2f, 0.75f, 0.85f);

    /// <summary>Pinta la barra de vida del Centro del color de los aliados.
    ///
    /// POR QUE EN CODIGO Y NO EN LA ESCENA. La barra ("EnergyWorldBarFill")
    /// viene armada a mano en la escena y su color tambien, asi que cambiarlo
    /// ahi obligaria a abrir Unity y guardar. Pintarla al arrancar da el mismo
    /// resultado y vale para cualquier Centro, incluidos los que aparezcan por
    /// codigo mas adelante.
    ///
    /// El rojo venia de copiar la barra de los enemigos, y ese es exactamente
    /// el problema: el juego usa el color para decir de que lado esta cada
    /// cosa. Rojo es lo que hay que romper (la jaula del gato, ver
    /// `TrappedCat`), azul y verde es lo que hay que cuidar. Un aliado con
    /// barra roja contradice esa regla justo en el objeto que el jugador tiene
    /// que aprender a proteger.</summary>
    private void ApplyWorldHealthBarColor()
    {
        foreach (WorldHealthBar bar in GetComponentsInChildren<WorldHealthBar>(true))
        {
            SpriteRenderer renderer = bar.GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.color = worldHealthBarColor;
        }
    }

    /// <summary>El sprite con el que el Centro se ve DE VERDAD.
    ///
    /// Hace falta exponerlo porque el `SpriteRenderer` de la raíz no sirve: ese
    /// tiene el sprite viejo del prefab y queda APAGADO (ver `legacyRenderer`),
    /// mientras que el aspecto real se dibuja en el hijo "Visual". Quien quiera
    /// un retrato del Centro y agarre el renderer de la raíz se lleva la imagen
    /// equivocada — que es justo lo que le pasaba al tutorial.</summary>
    public Sprite CoreSprite => coreSprite != null ? coreSprite : GetFallbackCoreSprite();
    /// <summary>Orden visual vigente del núcleo. Los escudos decorativos que
    /// lo rodean pueden seguir la banda de profundidad del Centro.</summary>
    public int CoreVisualSortingOrder => coreRenderer != null ? coreRenderer.sortingOrder : coreSortingOrder;
    public int CoreVisualSortingLayerID => coreRenderer != null
        ? coreRenderer.sortingLayerID
        : SortingLayer.NameToID("Default");

    /// <summary>Le cambia la cara a ESTE Centro, y solo a este.
    ///
    /// EXISTE PARA LA LUNA. El segundo Centro se crea CLONANDO al primero (ver
    /// `DormantEnergyCenter.Awaken`), que es lo correcto: asi hereda gratis la
    /// vida, las defensas compradas, el empuje, la barra y todo lo demas, sin
    /// mantener dos prefabs en paralelo. Lo unico que no debe heredar es el
    /// dibujo, porque entonces el segundo Centro es otra Tierra.
    ///
    /// SE PISA EL RENDERER YA CONSTRUIDO Y NO SOLO EL CAMPO. El clon copia un
    /// renderer que ya tiene puesto el sprite del original, asi que cambiar
    /// unicamente `coreSprite` no se veria hasta que algo lo reconstruyera.
    /// Esto cambia las dos cosas a la vez.</summary>
    public void SetCoreSprite(Sprite sprite)
    {
        if (sprite == null) return;

        coreSprite = sprite;

        // El dibujo vive en el hijo "Visual" y no en la raiz (la raiz tiene
        // su SpriteRenderer apagado a proposito, ver el comentario de la
        // clase), asi que se le pregunta a `visual`, que es quien lo
        // referencia.
        if (coreRenderer != null) coreRenderer.sprite = sprite;
    }
    [Tooltip("Qué tan grande se ve el planeta (independiente de la escala real del GameObject) — bajalo si se ve muy grande.")]
    [SerializeField] [Range(0.1f, 1.5f)] private float coreVisualScale = 0.5f;
    [Tooltip("Orden de dibujo que usa el núcleo mientras tiene Levitación. Sin Levitación comparte la profundidad del suelo (orden 4), así jugador y enemigos pueden pasar delante según su posición.")]
    [SerializeField] private int coreSortingOrder = 6;
    [Tooltip("La sombra, al revés que el planeta, se dibuja PINTADA EN EL PISO — por debajo del sortingOrder de los enemigos, para que un enemigo caminando por ese punto la pise en vez de taparla desde abajo.")]
    [SerializeField] private int shadowSortingOrder = 3;

    [Header("Flotación")]
    [SerializeField] private float floatAmplitude = 0.08f;
    [SerializeField] private float floatSpeed = 1.2f;

    [Header("Pulso de tamaño (\"respirando\" energía)")]
    [SerializeField] [Range(0f, 0.5f)] private float pulseAmount = 0.06f;
    [SerializeField] private float pulseSpeed = 1.8f;

    [Header("Chispas de electricidad saliendo del borde del planeta hacia afuera — misma cadencia que SpawnPointObjective (las Grietas), que quedó más sutil que la original de acá")]
    [SerializeField] private float sparkInterval = 0.12f;
    [Tooltip("Cuántas chispas salen disparadas en cada tanda, cada una en un ángulo al azar distinto.")]
    [SerializeField] private int sparksPerTick = 2;
    [Tooltip("Dónde arranca cada chispa, como fracción del radio del planeta — 1 = justo en el borde, menos que 1 = un poco adentro todavía.")]
    [SerializeField] [Range(0.5f, 1.2f)] private float sparkStartRadiusFraction = 0.9f;
    [Tooltip("Cuánto viaja cada chispa MÁS ALLÁ de donde arranca, como fracción del radio del planeta — a propósito chico para que se quede pegada cerca del borde en vez de salir disparada lejos.")]
    [SerializeField] private float sparkTravelMinFraction = 0.15f;
    [SerializeField] private float sparkTravelMaxFraction = 0.45f;
    [SerializeField] private float sparkSize = 0.05f;
    [SerializeField] private float sparkLifetime = 0.22f;
    [SerializeField] private Color sparkColor = new Color(0.6f, 0.9f, 1f);

    [Header("Rayos de electricidad (líneas quebradas desde el centro, además de las chispas — al usuario le gustaban los dos juntos) — misma cadencia que las Grietas")]
    [SerializeField] private float boltInterval = 0.3f;
    [SerializeField] private int boltsPerTick = 1;
    [Tooltip("Dónde arranca cada rayo, como fracción del radio del planeta (0 = justo en el centro).")]
    [SerializeField] [Range(0f, 0.6f)] private float boltStartRadiusFraction = 0.1f;
    [Tooltip("Hasta dónde llega cada rayo, como fracción del radio del planeta — un poco más de 1 para que pase apenas el borde, no varias veces el radio como la primera versión.")]
    [SerializeField] private float boltEndRadiusMinFraction = 0.9f;
    [SerializeField] private float boltEndRadiusMaxFraction = 1.3f;
    [Tooltip("Qué tan quebrado se ve cada rayo (0 = línea recta derecha hacia afuera).")]
    [SerializeField] private float boltJitter = 0.04f;
    [SerializeField] private float boltWidth = 0.03f;
    [SerializeField] private float boltLifetime = 0.15f;
    [SerializeField] private Color boltColor = new Color(0.6f, 0.9f, 1f);

    [Header("Empujón (daga del jugador / golpes de goblins) — se mueve como un GLOBO: sale disparado y frena de golpe, no se arrastra parejo por el piso")]
    [Tooltip("Qué tan \"grueso\" es el Centro para chocar contra una pared al empujarlo — el chequeo de pared mira un poco más allá del centro, en la dirección hacia la que se mueve, para que el CONTORNO no termine metido en la pared aunque el punto central todavía esté en una celda caminable. Conviene que coincida con el radio real del Circle Collider 2D (Radius × escala del objeto).")]
    [SerializeField] private float collisionRadius = 0.45f;
    [Tooltip("La forma de la frenada. 1 = frena parejo (aburrido). Más alto = arranca MUCHO más rápido y se apaga antes: con 2.2, en el primer cuarto del tiempo ya recorrió más de la mitad del camino. No cambia cuánto viaja en total (eso sigue siendo fuerza × duración, lo mismo que antes), solo cómo se reparte: lo que cambia es que ahora se siente un globazo en vez de un arrastre.")]
    [SerializeField] [Range(1f, 4f)] private float knockbackDecayPower = 2.2f;

    [Header("Rodar como canica — ver RollFriction. Con la Levitación comprada (EnergyCenterUpgrades.Levitation, por Centro) se vuelve al flote de siempre.")]
    /// <summary>Cuánto lo frena el piso, en unidades por segundo al cuadrado.
    /// La canica conserva velocidad y la pierde poco a poco, en vez de detenerse
    /// al agotarse un cronómetro. Con el golpe de daga actual recorre 9.1
    /// unidades y tarda cerca de 1.1 segundos en pararse: un impulso claro,
    /// con recorrido largo y una frenada que todavía se siente pesada.</summary>
    [Tooltip("Cuánto lo frena el piso, en unidades por segundo al cuadrado. 15 da más inercia: un impulso de 9.1 unidades tarda cerca de 1.1 segundos en detenerse.")]
    [SerializeField] private float rollFriction = 15f;

    [Tooltip("Cuántos grados gira por unidad recorrida. 127 es el giro real de una esfera del radio de su collider (0.45): 360 / (2·pi·0.45). Proporcional a la DISTANCIA y no al tiempo — si girara por tiempo, patinaría.")]
    [SerializeField] private float rollDegreesPerUnit = 127f;

    [Tooltip("Por debajo de esta velocidad se considera detenido.")]
    [SerializeField] private float rollStopSpeed = 0.35f;

    [Header("Rebote contra las paredes — al rodar conserva parte del impulso normal; al levitar mantiene su frenada actual")]
    [Tooltip("Qué fracción de la fuerza pierde en cada rebote mientras levita. Pega el doble de lo que parece: baja la velocidad Y acorta el tiempo que le queda de vuelo, así que con 0.35 lo que le queda por recorrer después del rebote es más o menos el 42% de lo que le quedaba.")]
    [SerializeField] [Range(0f, 0.9f)] private float bounceEnergyLoss = 0.35f;
    [Tooltip("Fracción de velocidad que conserva el Centro al rebotar contra una pared mientras rueda. 0.75 iguala la restitución del minijuego 1; el rozamiento del piso sigue frenando el movimiento.")]
    [SerializeField] [Range(0f, 1f)] private float rollBounceRestitution = 0.75f;
    [Tooltip("Por debajo de esta velocidad (unidades/segundo) ya no vale la pena seguir rebotando: se queda donde está.")]
    [SerializeField] private float minBounceSpeed = 1.2f;
    [SerializeField] private int bounceSparkCount = 10;
    [Tooltip("Tramo más largo que puede avanzar de un saque antes de volver a chequear si hay pared. Tiene que quedar por debajo de Collision Radius: si fuera más largo, a toda velocidad (más de medio tile por cuadro) podría cruzar una pared finita sin llegar a mirarla nunca.")]
    [SerializeField] private float maxSubStepDistance = 0.18f;
    [Tooltip("El achatamiento del planeta al golpear la pared (como un globo que se aplasta contra algo) y cuánto dura.")]
    [SerializeField] [Range(0f, 0.6f)] private float bounceSquashAmount = 0.3f;
    [SerializeField] private float bounceSquashDuration = 0.22f;

    [Tooltip("Velocidad a la que deja un rastro de chispas constante mientras vuela — más despacio que eso, el rastro va saliendo cada vez más ralo hasta desaparecer.")]
    [SerializeField] private float trailFullSpeed = 12f;

    [Header("Esquiva (ver EnergyCenterDodge, que es quien DECIDE cuando; esto es solo el movimiento)")]
    [Tooltip("Velocidad del salto, en unidades por segundo. Alto a proposito: tiene que leerse como un dash, no como que se corrio caminando. De referencia, el empujon de la daga arranca por arriba de 30 y el vagabundeo normal no llega a 1.")]
    [SerializeField] private float dodgeSpeed = 9f;
    [Tooltip("Color del rastro y del chispazo del salto. Celeste como el resto del Centro, para que se lea como algo que hace EL, y no como un golpe que recibio.")]
    [SerializeField] private Color dodgeTrailColor = new Color(0.55f, 0.95f, 1f);

    [Header("Caerse a un hueco (ver TryStartHoleFall) — pasa solo si ALGO lo empujó ahí: la daga del jugador o el golpe de un goblin")]
    [Tooltip("Cuánto tarda en perderse en un hueco común. Largo, porque el fondo está lejos.")]
    [SerializeField] private float voidHoleFallDuration = 0.85f;
    [Tooltip("Cuánto tarda en hundirse en uno de lava. Corto: la lava llega casi hasta el borde, así que no hay nada que caer.")]
    [SerializeField] private float lavaHoleFallDuration = 0.22f;
    [SerializeField] [Range(0f, 1f)] private float voidHoleMinScale = 0.05f;
    [Tooltip("En la lava no se achica casi: no se pierde en la distancia, se hunde — y algo que se hunde se tapa, no se aleja.")]
    [SerializeField] [Range(0f, 1f)] private float lavaHoleMinScale = 0.6f;
    [SerializeField] private float holeFallSpinSpeed = 320f;

    [Header("Sombra en el piso (un óvalo sólido y pixeleado; pegada debajo al rodar y proyectada más lejos al levitar)")]
    [Tooltip("En unidades LOCALES — el transform raíz del Centro tiene escala 1.5, así que el ancho REAL en pantalla es esto × 1.5.\n\nLa cuenta: el planeta ocupa 0.798 del sprite (GlobeRadius 0.95 × DomainScale 0.42 × 2), × coreVisualScale 0.5 × 1.5 de la raíz = 0.598 unidades de diámetro real. Con 0.26 acá, la sombra mide 0.39 = 65% del planeta — se lee como un óvalo de verdad, ni un manchón más grande que el planeta (el 0.46 original daba 115%) ni un puntito perdido (el 0.22 de la vuelta anterior daba 55%, pero además iba MUY achatado — ver Shadow Height — y terminaba leyéndose como una rayita pegada al sprite en vez de un óvalo separado).\n\nY SE SUBIÓ OTRA VEZ, de 0.26 a 0.33, porque en juego se seguía viendo como una manchita: 65% del planeta sonaba bien en la cuenta pero en pantalla son 19 píxeles contra 29 del planeta, y encima medio tapados por el propio sprite. Con 0.33 queda en 83% — se lee como la sombra de ESTE objeto y no como una mancha genérica. El alto acompaña (0.165) para no achatarla al estirarla, y Shadow Roll Offset la baja un poco más para que asome entera.")]
    [SerializeField] private float shadowWidth = 0.33f;
    [Tooltip("Antes iba muy achatada (0.095, un aspecto de apenas 0.43 contra el ancho) y a este tamaño una elipse tan chata se pierde — casi no le queda alto que mostrar. Con 0.13 el aspecto sube a 0.5: sigue siendo claramente una sombra acostada (no un círculo), pero con cuerpo suficiente para leerse como óvalo separado del sprite en vez de una línea.")]
    [SerializeField] private float shadowHeight = 0.165f;
    [Tooltip("Cuánto más abajo del planeta se dibuja, en unidades LOCALES (× 1.5 de la raíz para el valor real). Es lo que de verdad vende la altura: cuanto más lejos, más alto se ve que está flotando.\n\nCon 0.7 el hueco real entre el borde de abajo del planeta y el borde de arriba de la sombra queda por encima de 0.5 unidades — casi un diámetro entero del propio planeta de distancia.")]
    [SerializeField] private float shadowYOffset = 0.7f;

    [Tooltip("Separación vertical local de la sombra cuando el Centro rueda. La sombra se mete DEBAJO del sprite, no se apoya en su borde: el Centro se dibuja delante, así que lo que se ve es el óvalo asomando por abajo, y eso es lo que lo pega al piso. Con 0.27 el óvalo entero quedaba por debajo del planeta y se leía como una mancha suelta — el Centro parecía flotar, que es justo lo que NO hace hasta comprar Levitación. 0.15 lo sube ~10 píxeles de pantalla y deja asomando la franja justa para que se siga leyendo como sombra (medido en Tools/sim_centro.py).")]
    [SerializeField] private float shadowRollOffset = 0.21f;
    [Tooltip("Profundidad local de la sombra hacia la cámara. Negativo la acerca al núcleo sin ponerla por delante de jugadores y enemigos, que conservan mayor orden de dibujo.")]
    [SerializeField] private float shadowDepthOffset = -0.05f;
    [SerializeField] private Color shadowColor = new Color(0f, 0f, 0f, 0.6f);
    [Tooltip("Cuánto se achica/agranda (y se aclara/oscurece) entre el punto más alto y el más bajo de la flotación.")]
    [SerializeField] [Range(0f, 0.5f)] private float shadowFloatResponse = 0.16f;
    [Tooltip("Qué fracción del vagabundeo horizontal copia la sombra cuando el Centro levita. En estado normal, la sombra acompaña por completo el movimiento visual para permanecer justo debajo del Centro.")]
    [SerializeField] [Range(0f, 1f)] private float shadowDriftFollow = 0.55f;

    [Header("Vagabundeo caótico del núcleo — en vez de quedarse clavado en un solo punto mientras flota, deriva de a poco en cualquier dirección sin alejarse nunca mucho del centro (puro cosmético: mueve el sprite \"Visual\", nunca la raíz, así que no toca el collider ni la física del empujón)")]
    [Tooltip("Qué tan lejos del centro puede llegar a derivar, en unidades LOCALES.")]
    [SerializeField] private float chaoticDriftRadius = 0.09f;
    [Tooltip("Qué tan rápido cambia de rumbo el vagabundeo. Más alto = más inquieto; más bajo = deriva lenta y perezosa.")]
    [SerializeField] private float chaoticDriftSpeed = 0.35f;

    [Header("Repulsión de pared (\"imán con polos iguales\" — si queda muy pegado a una pared, se aleja solo, para que el jugador se pueda meter entre el Centro y la pared y seguir empujándolo desde ahí; antes, una vez bien pegado, no había hueco donde pararse para seguir moviéndolo)")]
    [Tooltip("A qué distancia de sí mismo (en las 4 direcciones cardinales) revisa si hay pared — bien mayor que Collision Radius a propósito: con distancia corta, un goblin empujándolo repetido contra la pared (cada golpe vuelve a acercarlo) le ganaba de mano a este acomodo, que reaccionaba recién cuando ya estaba pegado — ahí se veía \"trabado\" tratando de atravesar la pared unos segundos mientras el goblin seguía pegándole. Con más distancia, el imán ya está empujando ANTES de que el golpe siguiente lo alcance a pegar de verdad.")]
    [SerializeField] private float wallRepelCheckDistance = 1.1f;
    [Tooltip("Qué tan rápido se aleja solo mientras esté tocando una pared — tiene que ganarle en velocidad a los empujones repetidos de un goblin pegándole contra la pared (cada golpe es instantáneo), así que ya no es el acomodo lento de antes.")]
    [SerializeField] private float wallRepelSpeed = 2.5f;

    [Header("Descarga al ser destruido (chispas eléctricas azules, y el planeta se oculta)")]
    [SerializeField] private int deathSparkCount = 26;
    [SerializeField] private float deathSparkMinSpeed = 1.5f;
    [SerializeField] private float deathSparkMaxSpeed = 4.5f;
    [Tooltip("Impulso extra hacia arriba para que la descarga se abra en abanico.")]
    [SerializeField] private float deathSparkUpwardBiasMin = 0.5f;
    [SerializeField] private float deathSparkUpwardBiasMax = 2f;
    [SerializeField] private float deathSparkLifetime = 0.55f;
    [SerializeField] private float deathSparkSize = 0.1f;
    [SerializeField] private Color deathSparkColor = new Color(0.35f, 0.82f, 1f);
    [SerializeField] private int deathBoltCount = 5;

    [Header("Puerta de salida — a pedido del usuario: con los 3 candados abiertos, el jugador tiene que ADEMÁS traer este Centro cerca de la puerta para poder abrirla (ver LevelExitDoor.EnergyCenterRequiredRange, que manda sobre el rango de verdad). Mientras esté en rango, sube de voltaje (más chispas/rayos, más seguido) y le salen rayos dirigidos a cada candado que YA esté abierto — ninguno a los que sigan cerrados.")]
    [SerializeField] private float doorBoostIntervalDivisor = 3f;
    [SerializeField] private float doorBoostCountMultiplier = 2.5f;
    [SerializeField] private Color doorBoltGlowColor = new Color(0.55f, 0.85f, 1f, 0.55f);
    [SerializeField] private Color doorBoltCoreColor = new Color(0.9f, 0.98f, 1f, 1f);
    [SerializeField] private float doorBoltJitter = 0.1f;
    [SerializeField] private int doorBoltSegments = 10;
    [SerializeField] private float doorBoltRefreshInterval = 0.06f;

    private Vector3 restPosition;
    private float phase;
    private Transform visual;
    private SpriteRenderer coreRenderer;
    private float sparkTimer;
    private float boltTimer;
    private Health health;
    private Coroutine deathPresentationRoutine;
    private CameraFollow deathPresentationCamera;
    private bool isDead;
    private bool isVortexSucked;
    private bool bookReadingAbsorbed;
    private float bookAbsorptionProgress;
    private SpriteRenderer[] absorbedRenderers;
    private bool[] absorbedRendererStates;
    private Collider2D[] absorbedColliders;
    private bool[] absorbedColliderStates;
    private Targetable absorbedTargetable;
    private bool absorbedTargetableWasEnabled;

    private bool isDodging;
    // El libro guía temporalmente al Centro hasta la posición de lectura y lo
    // mantiene quieto durante el desafío. Un golpe o una caída lo libera.
    private bool bookReadingLocked;
    private Vector2 dodgeDirection;
    private float dodgeRemaining;

    /// <summary>True mientras dura el salto de la esquiva. Lo miran el
    /// vagabundeo guiado por el jugador (`DriftToward`, o sea Energia
    /// Estatica) y la propia habilidad, para no pisarse entre ellos.</summary>
    public bool IsDodging => isDodging;

    private bool isFallingIntoHole;
    private float holeFallTimer;
    private float holeFallDuration;
    private Vector3 holeFallStart;
    private Vector3 holeFallImpact;
    private bool holeFallIntoLava;

    /// <summary>Pública para que `LevelExitDoor` pueda descartar a un
    /// Centro recién explotado al decidir si "hay un Centro cerca" — uno
    /// muerto no debería poder abrir la puerta.</summary>
    public bool IsAlive => !isDead && !wentDownAhead;
    public bool IsBookReadingLocked => bookReadingLocked;
    public bool IsBookReadingAbsorbed => bookReadingAbsorbed;

    /// <summary>QUE libro se lo tragó.
    ///
    /// ====================== POR QUE HACE FALTA SABERLO ======================
    ///
    /// Un piso puede tener varios libros de conocimiento, y "el Centro está
    /// adentro de un libro" no alcanza para ninguno de ellos: cada uno
    /// necesita saber si está adentro DEL SUYO. Antes cada libro llevaba su
    /// propia copia de la respuesta (`centerAbsorbed`), y esa copia es la que
    /// se desincronizó en el bug de morir con el minijuego abierto. Ahora la
    /// respuesta es una sola y vive acá, con el nombre del dueño.
    ///
    /// Se limpia al soltarlo, en `ReleaseFromBookAbsorption`.</summary>
    public Object BookReadingOwner { get; private set; }

    /// <summary>Si el Centro esta donde el jugador NO puede alcanzarlo:
    /// cayendose por un hueco, o adentro de un libro.
    ///
    /// ====================== POR QUE HACIA FALTA DECIRLO ======================
    ///
    /// El boton de su tienda (`EnergyCenterShopButton`) aparece por
    /// CERCANIA, y la cercania es una mala aproximacion de "se puede
    /// interactuar". En el tutorial el Centro queda esperando abajo del
    /// hueco, el jugador se asoma al borde, y el boton sale: esta a dos
    /// metros en linea recta y a un piso de distancia de verdad.
    ///
    /// Lo mismo con un Centro absorbido por un libro — ahi ni siquiera se
    /// lo ve, y el boton saldria igual.
    ///
    /// La pregunta correcta no es "esta cerca" sino "se puede llegar", y
    /// esta propiedad es la mitad que faltaba.</summary>
    public bool IsUnreachable => isFallingIntoHole || bookReadingAbsorbed;

    /// <summary>Si el Centro quedo ADENTRO de una pared.
    ///
    /// Pasa: el impulso del dagazo atraviesa paredes mientras va rapido (ver
    /// `InFastYoYoImpulse`) y la repulsion que normalmente lo saca
    /// (`wallRepelSpeed`) no puede nada si quedo rodeado por los cuatro
    /// lados. Ahi el Centro es inalcanzable y el jugador no tiene forma de
    /// moverlo: la daga no llega.
    ///
    /// Lo mira `EnergyCenterWallEscape`, que le da al jugador unas flechas
    /// para sacarlo.</summary>
    public bool IsInsideWall
    {
        get
        {
            Tilemap[] maps = RollsOnTheFloor ? solidTilemaps : obstacleTilemaps;

            return !GridPathfinder.IsWalkableWorld(transform.position, maps);
        }
    }

    /// <summary>Corre el punto de reposo del Centro, si el destino es piso.
    ///
    /// ES LA UNICA PUERTA desde afuera, y chequea el destino a proposito: las
    /// flechas de rescate no pueden servir para meterlo MAS adentro de la
    /// pared ni para cruzarlo al otro lado del mapa.</summary>

    // ====================== LA AVALANCHA TAMBIEN SE LO LLEVA ======================
    //
    // Pedido: "Centro de energia debe poder ser arrastrado tambien por la
    // avalancha; a menos que tenga la habilidad levitacion; y siempre
    // pudiendo salir de la avalancha si player tiene el lazo activo y cerca
    // pero con resistencia de la misma avalancha, o si recibe un dagazo por
    // parte del player tambien darle un impulso que lo pueda sacar".

    /// <summary>Cuanto del arrastre le queda a la avalancha cuando el Lazo
    /// esta enganchado. No cero: el pedido es que el jugador pueda sacarlo
    /// "pero con resistencia de la misma avalancha", asi que la nieve sigue
    /// tirando y el Lazo tiene que ganarle remando.</summary>
    private const float AvalancheLassoResistance = 0.45f;

    /// <summary>Por encima de esta velocidad propia, la avalancha no lo
    /// agarra: viene de un dagazo y el impulso lo saca. Es la misma que ya
    /// separa un Centro rodando de un Centro quieto
    /// (`RollDamageMinSpeed`).</summary>
    private float AvalancheBreakoutSpeed => RollDamageMinSpeed;

    /// <summary>La avalancha intenta llevarselo. Devuelve true si de verdad
    /// se lo esta llevando.
    ///
    /// ====================== UNA SOLA PUERTA ======================
    ///
    /// La avalancha no sabe —ni tiene que saber— que es la Levitacion, que
    /// es el Lazo ni cuanta velocidad trae el Centro de un dagazo. Pregunta
    /// una vez y el Centro contesta.
    ///
    /// Y el movimiento sale por `TryNudgeRest`, que es la unica puerta que ya
    /// existia para moverlo desde afuera: asi la avalancha tampoco lo puede
    /// meter adentro de una pared.</summary>
    // ====================== EL FUEGO MORADO TAMBIEN LO AGARRA A EL ======================
    //
    // Pedido: "el ataque en area morada que lanza fuego morado debe
    // incapacitar tambien centro de energia en la cuadricula o posicion donde
    // haga contacto; a diferencia del player no le hara daño, solo lo
    // incapacitara sin ataques, defensas ni poder moverse".

    private float purpleStunRemaining;
    private float purpleStunFxTimer;

    /// <summary>True mientras el fuego morado lo tenga tieso.</summary>
    public bool PurpleStunned => purpleStunRemaining > 0f;

    /// <summary>Lo deja tieso por esos segundos. SIN DAÑO: a diferencia del
    /// mago, al Centro el campo no le muerde la vida — le quita el turno.
    ///
    /// Se estira, no se apila: las nueve celdas del 3x3 llaman todas acá
    /// mientras el Centro siga adentro, igual que con el mago (ver
    /// `PurpleFireTrap.Apply`).</summary>
    public void StunByPurpleFire(float seconds)
    {
        if (isDead || seconds <= 0f) return;

        purpleStunRemaining = Mathf.Max(purpleStunRemaining, seconds);
    }

    public bool DragByAvalanche(Vector2 velocity)
    {
        if (isDead || isFallingIntoHole || isVortexSucked) return false;

        // LEVITANDO NO SE LO LLEVA. Es lo mismo que se compra para que no se
        // caiga a un pozo: no necesita piso, y una avalancha es algo que
        // barre el piso.
        if (!RollsOnTheFloor) return false;

        // UN DAGAZO LO SACA. Si viene rodando fuerte, lo que manda es su
        // propio impulso; la nieve no lo frena.
        if (knockbackSpeed >= AvalancheBreakoutSpeed) return false;

        float strength = StaticPullAbility.IsConnectedTo(this)
            ? AvalancheLassoResistance
            : 1f;

        TryNudgeRest(velocity * strength * Time.deltaTime);

        return true;
    }

    public bool TryNudgeRest(Vector2 delta)
    {
        Vector3 candidate = restPosition + (Vector3)delta;

        Tilemap[] maps = RollsOnTheFloor ? solidTilemaps : obstacleTilemaps;

        // Adentro de la pared SI se permite moverse aunque el destino siga
        // siendo pared: si no, un Centro rodeado no podria dar el primer
        // paso hacia la salida.
        if (!IsInsideWall && !GridPathfinder.IsWalkableWorld(candidate, maps))
            return false;

        restPosition = candidate;
        transform.position = candidate;

        return true;
    }
    public Vector2 BookReadingPosition => transform.parent != null
        ? (Vector2)transform.parent.TransformPoint(restPosition)
        : (Vector2)restPosition;

    private LevelExitDoor exitDoor;
    private bool isNearDoor;

    /// <summary>El Centro que está forzando los candados ahora mismo, si hay
    /// alguno.
    ///
    /// Estático porque los que preguntan están lejos de él —el botón de la
    /// Tienda y los íconos de habilidades viven en la UI— y lo único que
    /// necesitan saber es si ESE Centro es el que está ocupado. Con una
    /// referencia alcanza y no hay que buscarlo cada cuadro.</summary>
    public static EnergyCenterEffects HackingCenter { get; private set; }

    /// <summary>Entre 0 y 1: cuánto lleva del trabajo. Lo escribe la puerta,
    /// que es la que lleva el reloj (ver `LevelExitDoor`).</summary>
    public float HackProgress { get; private set; }

    public bool IsHacking
    {
        get { return HackingCenter == this; }
    }

    /// <summary>Lo llama la puerta cuando el Centro llega a su rango y empieza
    /// a forzar los candados.
    ///
    /// EL CENTRO QUEDA OCUPADO, y eso es lo que hace que el momento se lea
    /// como un momento. Mientras trabaja no se le puede comprar nada ni se le
    /// ven las habilidades: toda su energía está yendo a los candados, y la
    /// pantalla lo dice sacando de en medio todo lo demás. Si siguiera
    /// mostrando su tienda, los trece segundos serían trece segundos de nada
    /// con un botón encima.</summary>
    public void BeginDoorHack()
    {
        CenterVoice.TellSeals();

        HackingCenter = this;
        HackProgress = 0f;
    }

    public void ReportHackProgress(float progress)
    {
        if (!IsHacking) return;

        HackProgress = Mathf.Clamp01(progress);
    }

    public void EndDoorHack()
    {
        if (HackingCenter == this) HackingCenter = null;

        HackProgress = 0f;
    }
    private readonly List<Vector2> unlockedLockPositionsBuffer = new List<Vector2>();
    private readonly List<DoorLightningBolt> doorBolts = new List<DoorLightningBolt>();

    private Vector2 knockbackDirection;
    private float knockbackSpeed;
    private float knockbackTimer;
    private float knockbackDuration;
    private readonly Collider2D[] rollImpactBuffer = new Collider2D[32];
    private readonly Dictionary<GoblinAI, float> rollImpactCooldowns = new Dictionary<GoblinAI, float>();
    private float playerDaggerImpulseExpiresAt;
    private float nextRollImpactScanAt;
    // ====================== EL LAZO ELECTRICO ======================
    //
    // Antes esto eran DOS cosas sueltas que tiraban del mismo objeto sin
    // saber una de la otra: Energía Estática (`StaticPullAbility`) traía al
    // Centro detrás del jugador, y el YoYo —una compra aparte del Centro— le
    // ponía una cuerda eléctrica y lo disparaba de un dagazo.
    //
    // Ahora son una sola habilidad: mientras el Lazo esté encendido hay
    // cuerda, y la cuerda hace las dos cosas según el momento — ATRAE cuando
    // nadie golpea, LANZA cuando entra un dagazo, y vuelve a atraer cuando el
    // impulso se agota.
    //
    // `lassoed` lo escribe `StaticPullAbility` cada cuadro: es él quien sabe
    // qué Centros están dentro del campo. Acá no se vuelve a decidir, para
    // que no haya dos respuestas a la misma pregunta.
    private bool lassoed;

    /// <summary>Cuándo se puede volver a lanzar. `PlayerMelee` golpea una vez
    /// por barrido, pero dos barridos encimados llegarían en el mismo cuadro
    /// y eso se leería como un tirón doble.</summary>
    private float nextYoYoLaunchAt;

    // ====================== EL LAZO SE CARGA AL CURAR ======================
    //
    // Durante el golpe de curación del Lazo (ver `StaticPullAbility`) la
    // cuerda se engrosa y tira más chispas. No es decoración: el círculo
    // rosa del suelo aparece y se va, y sin esto nada conectaría esa
    // curación CON EL LAZO — se leería como una habilidad suelta que pasó
    // a estar. Engordando la misma cuerda que ya se ve, la causa queda
    // dicha sin una sola palabra.
    private float healPulseRemaining;
    private float healPulseTotal;
    private float healSparkTimer;

    /// <summary>Cuánto más gruesa se pone en el pico.</summary>
    private const float HealPulseWidthFactor = 3.2f;

    /// <summary>Cada cuánto suelta una chispa mientras dura.</summary>
    private const float HealSparkInterval = 0.05f;

    private static readonly Color HealPulseColor = new Color(1f, 0.44f, 0.66f);

    private const float YoYoRelaunchCooldown = 0.12f;

    private Transform yoYoPlayer;
    private PlayerController yoYoPlayerController;
    private bool yoYoActive;
    private bool yoYoReturning;
    private float yoYoOutboundDistance;
    private float yoYoTurnDistance;

    /// <summary>A qué distancia del jugador se aleja este tirón. Es el radio
    /// de la vuelta, y NO es lo mismo que `yoYoTurnDistance`, que es cuánto
    /// recorre. Ver `StartYoYo`.</summary>
    private float yoYoReach;

    /// <summary>La cuerda quedó TIRANTE: el Centro chocó contra algo y vuelve
    /// derecho. Mientras esté puesta, el rayo se dibuja sin zigzag — ver
    /// `UpdateYoYoBolt`.</summary>
    private bool yoYoRopeTaut;

    /// <summary>De qué está hecho este Centro, que es lo que decide qué
    /// ataque extra agrega su yo-yo (ver `EnergyCenterShock`).
    ///
    /// ES UN CAMPO Y NO UNA CONSTANTE aunque hoy haya un solo valor: el plan
    /// tiene siete Centros (`largo_plazo.md`) y el generador va a tener que
    /// poder decir cuál colocó. Con una constante, ese día habría que tocar
    /// todos los usos en vez de una línea.</summary>
    [SerializeField] private EnergyCenterKind kind = EnergyCenterKind.Tierra;

    public EnergyCenterKind Kind => kind;

    /// <summary>Para que lado da la vuelta el tiron: +1 o -1, segun de que
    /// lado vino el dagazo. Ver `StartYoYo`.</summary>
    private float yoYoCurlSide = 1f;

    /// <summary>A qué fracción de su alcance el Centro empieza a torcer.
    /// Antes de eso va derecho hacia donde apuntó la daga. Ver el comentario
    /// del viraje en `UpdateYoYo`.</summary>
    private const float CurlStartShare = 0.45f;

    /// <summary>El radio donde TERMINA de virar, como parte de la cuerda.
    ///
    /// ====================== NO ES LO LEJOS QUE LLEGA ======================
    ///
    /// Y conviene no confundirlo, porque se llamaba `RopeReachShare` y eso es
    /// lo que daba a entender. El viraje es gradual: mientras la dirección se
    /// mezcla de radial a tangente, el Centro SIGUE alejándose, así que
    /// termina más lejos que este radio. Con 0.58 el radio de viraje son 2.9
    /// losas y el Centro llega a 4.3.
    ///
    /// BAJO DE 0.8 A 0.58 junto con la subida de velocidad. Se pidió "un poco
    /// menos de distancia (solo poco)", y a secas la velocidad hace lo
    /// contrario: yendo más rápido la fricción le quita menos empuje radial
    /// antes de que el viraje tome el control, así que llegaría MAS lejos.
    /// Barrido en `Tools/sim_yoyo.py`: 4.47 losas antes, 4.30 ahora.
    ///
    /// De paso la vuelta se alarga de 239 a 281 grados, que empuja en la
    /// dirección del "intentando completar el círculo" del pedido.</summary>
    private const float TurnRadiusShare = 0.58f;

    /// <summary>Cuántas veces la velocidad del dagazo sale el Centro.
    ///
    /// SUBIO DE 2 A 2.6. El tirón no se sentía natural y la causa era el
    /// tiempo: dos tercios de segundo es mucho para algo que tiene que leerse
    /// como un latigazo. A 2.6 el recorrido entero dura 0.47 s —un 28%
    /// menos— y la forma no cambia, porque el presupuesto de recorrido y el
    /// radio de viraje son los que deciden por dónde pasa.</summary>
    private const float LaunchSpeedFactor = 2.6f;
    private float yoYoLaunchSpeed;
    private float yoYoBoltRefresh;
    private float catBondSparkTimer;
    private LineRenderer yoYoGlow;
    private LineRenderer yoYoCore;
    private Material yoYoMaterial;
    private readonly List<Vector2> yoYoReturnPath = new List<Vector2>(32);
    private int yoYoReturnWaypoint;
    private float yoYoPathRefresh;
    private float yoYoReturnStallTimer;
    private Vector2Int yoYoTargetCell;
    private const float PlayerDaggerImpulseWindow = 1.25f;
    private const float RollDamageMinSpeed = 4.5f;
    private const float RollDamageCooldown = 0.55f;
    private const float RollDamageScanInterval = 0.08f;
    private float bounceSquashTimer;
    private bool bounceSquashIsHorizontal;
    /// <summary>Paredes, objetos Y HUECOS. Es contra lo que el Centro se
    /// mantiene alejado cuando está quieto (ver `UpdateWallRepulsion`): en
    /// reposo nunca tiene que irse solo hacia un agujero, porque perder el
    /// Centro sin que el jugador hiciera nada no sería una amenaza, sería un
    /// accidente.</summary>
    private Tilemap[] obstacleTilemaps;
    private Tilemap wallsTilemap;
    private readonly List<Vector2> staticPullPath = new List<Vector2>();
    private int staticPullWaypoint;
    private float staticPullPathRefresh;
    private Vector2Int staticPullTargetCell = new Vector2Int(int.MinValue, int.MinValue);

    /// <summary>Solo paredes y objetos. Es contra lo que REBOTA al salir
    /// despedido de un golpe, y la diferencia con el de arriba es toda la
    /// mecánica nueva: antes el empujón rebotaba también contra los huecos,
    /// así que el Centro no podía caerse a uno ni aunque le pegaran de lleno
    /// hacia ahí. Sacando los huecos de ESTE juego de mapas (y solo de este),
    /// un globazo puede mandarlo adentro de un agujero, pero el Centro quieto
    /// sigue sin acercarse solo.</summary>
    private Tilemap[] solidTilemaps;

    private Tilemap holesTilemap;
    private PlayerMelee playerMelee;

    private Transform shadow;
    private SpriteRenderer shadowRenderer;

    // Dos semillas AL AZAR por instancia (ver UpdateChaoticDrift) para que,
    // cuando haya más de un Centro en pantalla a la vez (ver
    // DormantEnergyCenter — un Centro despertado nace al lado del
    // original), cada uno derive para su lado en vez de vagabundear los
    // dos EXACTAMENTE igual y a la vez, que se vería como una sola
    // animación clonada en dos lugares.
    private float driftSeedX;
    private float driftSeedY;


    private void Awake()
    {
        // ====================== SUS PARTES, AL NACER ======================
        //
        // Las dos se instalaban adentro de la compra del camuflaje, por una
        // llave mal puesta (ver `EnergyCenterShop.BuyCamouflage`), y las dos
        // dicen en su propio comentario que van siempre. Van acá porque son
        // del Centro: `EnergyCenterUpgrades` es donde viven sus nueve
        // defensas, y TODO lo que cuelga de este objeto las consulta con un
        // `GetComponent` —la daga, el vampiro, las espinas, los iconos, la
        // propia tienda— así que si no existen, ninguno de ellos ve nada.
        EnergyCenterUpgrades.Ensure(gameObject);

        // Y la salida de quedar adentro de una pared, que no es una defensa
        // que se compre.
        EnergyCenterWallEscape.Ensure(gameObject);

        ApplyWorldHealthBarColor();

        // No se toca spriteRenderer.color acá (solo .sprite) — HitFeedback
        // captura "originalColor" en su propio Awake y lo usa para volver del
        // flash de golpe; si este script tiñera el color en vez de hornear el
        // color adentro de la textura, según el orden de Awake entre los dos
        // podría quedar pisado o desincronizado. El color del planeta vive en
        // los píxeles generados (EarthSpriteFactory), no en el tint.
        SpriteRenderer legacyRenderer = GetComponent<SpriteRenderer>();
        // La esfera rueda como cuerpo de suelo cuando no hay Levitación; al
        // comprarla vuelve a dibujarse por encima de los personajes.
        int sortingOrder = legacyRenderer != null
            ? Mathf.Max(legacyRenderer.sortingOrder, coreSortingOrder)
            : coreSortingOrder;
        if (legacyRenderer != null) legacyRenderer.enabled = false;

        GameObject visualObject = new GameObject("Visual");
        visualObject.transform.SetParent(transform, false);
        visualObject.transform.localScale = Vector3.one * coreVisualScale;

        coreRenderer = visualObject.AddComponent<SpriteRenderer>();
        coreRenderer.sprite = coreSprite != null ? coreSprite : GetFallbackCoreSprite();
        coreRenderer.sortingOrder = sortingOrder;
        coreRenderer.spriteSortPoint = SpriteSortPoint.Pivot;

        visual = visualObject.transform;
        UpdateCoreDepthOrder();

        // La sombra, en cambio, se queda pintada en el PISO — un enemigo
        // caminando por ese punto tiene que pisarla, no taparla desde abajo
        // ni quedar tapado por ella — así que se dibuja por debajo de los
        // enemigos a propósito (no simplemente "un paso por debajo del
        // Centro", que ya quedaría muy por encima de ellos).
        GameObject shadowObject = new GameObject("Sombra");
        shadowObject.transform.SetParent(transform, false);

        shadowRenderer = shadowObject.AddComponent<SpriteRenderer>();
        shadowRenderer.sprite = GetShadowSprite();
        shadowRenderer.color = shadowColor;
        shadowRenderer.sortingOrder = shadowSortingOrder;
        shadowRenderer.spriteSortPoint = SpriteSortPoint.Pivot;

        shadow = shadowObject.transform;

        restPosition = transform.localPosition;
        phase = Random.Range(0f, Mathf.PI * 2f);
        driftSeedX = Random.Range(0f, 1000f);
        driftSeedY = Random.Range(0f, 1000f);

        // Mismo Tilemap que usa GoblinAI para el pathfinding — así el
        // empujón de la daga/los goblins puede chequear que no lo esté
        // mandando adentro de una pared (o de un Cofre/Caja/Estante, ver
        // DynamicObstacles) antes de moverlo de verdad.
        GameObject wallsObj = GameObject.Find("Tilemap");
        wallsTilemap = wallsObj != null ? wallsObj.GetComponent<Tilemap>() : null;
        GameObject objectsObj = GameObject.Find("Objects");
        Tilemap objectsTilemap = objectsObj != null ? objectsObj.GetComponent<Tilemap>() : null;
        GameObject holesObj = GameObject.Find("Tilemap - Holes");
        holesTilemap = holesObj != null ? holesObj.GetComponent<Tilemap>() : null;

        obstacleTilemaps = new[] { wallsTilemap, objectsTilemap, holesTilemap };
        solidTilemaps = new[] { wallsTilemap, objectsTilemap };

        health = GetComponent<Health>();
        playerMelee = FindObjectOfType<PlayerMelee>();
        if (health != null)
        {
            health.OnDied.AddListener(HandleDied);
            health.OnHealthChanged.AddListener(HandleHealthChanged);

            // La primera vez que le pegan es el momento exacto para explicar la
            // escolta: el jugador acaba de ver que al Centro SE LE PUEDE pegar.
            health.OnDamaged.AddListener((amount, from) => CenterVoice.TellEscort());
        }

        exitDoor = FindObjectOfType<LevelExitDoor>();
    }

    private void UpdateCoreDepthOrder()
    {
        if (coreRenderer == null) return;

        // Rodando va DETRAS de todo lo que camina; flotando, delante. Ver
        // `GroundDepth.RollingCenterOrder`.
        int wantedOrder = RollsOnTheFloor
            ? GroundDepth.RollingCenterOrder
            : Mathf.Max(coreSortingOrder, GroundDepth.GroundOrder + 1);

        if (coreRenderer.sortingOrder != wantedOrder) coreRenderer.sortingOrder = wantedOrder;
        if (coreRenderer.spriteSortPoint != SpriteSortPoint.Pivot)
            coreRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
    }

    private void Update()
    {
        // `wentDownAhead` corta como la muerte aunque no sea muerte: el Centro
        // que ya bajo no flota, no chispea ni se vuelve a caer al mismo pozo
        // (ver `WaitBelowForNextFloor`).
        if (isDead || isVortexSucked || wentDownAhead) return;

        // EL LIBRO CORTA EL IMPULSO, NO LA CUERDA. El Centro absorbido sigue
        // enlazado: se ve el lazo saliendo del libro y siguiendo al jugador.
        // Lo que no puede es salir disparado desde adentro.
        if (bookReadingLocked || bookReadingAbsorbed) FinishYoYo(false);

        UpdateCoreDepthOrder();

        if (isFallingIntoHole)
        {
            FinishYoYo();
            UpdateHoleFall();
            return;
        }

        if (purpleStunRemaining > 0f) purpleStunRemaining -= Time.deltaTime;

        // ====================== TIESO SE QUEDA IGUAL QUE LEYENDO ======================
        //
        // El fuego morado entra por la MISMA rama que el libro y no por una
        // propia, porque pide exactamente lo mismo: que no siga a nadie, que
        // no se mueva por inercia y que no dispare nada, pero que siga vivo y
        // a la vista flotando. Una rama nueva seria una segunda definicion de
        // "quieto" que habria que mantener al dia.
        if (bookReadingLocked || purpleStunRemaining > 0f)
        {
            if (purpleStunRemaining > 0f)
            {
                purpleStunFxTimer -= Time.deltaTime;
                if (purpleStunFxTimer <= 0f)
                {
                    purpleStunFxTimer = 0.12f;
                    ArrowFx.Burst(transform.position, 3,
                        new Color(0.62f, 0.28f, 0.85f), 0.12f, 0.3f, 0.45f);
                }
            }

            // El libro ocupa el piso, no detiene el resto del gameplay. Solo
            // se suprime el seguimiento y la inercia del Centro mientras lee.
            float lockedFloat = RollsOnTheFloor
                ? 0f
                : Mathf.Sin((Time.time + phase) * floatSpeed) * floatAmplitude;
            transform.localPosition = restPosition + new Vector3(0f, lockedFloat, 0f);
            UpdateShadow(lockedFloat, Vector2.zero);
            if (visual != null)
            {
                float pulse = 1f + Mathf.Sin((Time.time + phase) * pulseSpeed) * pulseAmount;
                float remainingVisual = 1f - bookAbsorptionProgress;
                visual.localScale = ApplyBounceSquash(Vector3.one * coreVisualScale * pulse * remainingVisual);
                visual.localPosition = Vector2.zero;
            }

            // ====================== LA CUERDA NO SE CONGELA CON EL LIBRO ======================
            //
            // Este `return` se comia el `UpdateYoYo()` de mas abajo, y ese era
            // el defecto: el rayo quedaba dibujado contra la posicion que el
            // jugador tenia al abrir el libro. Si un golpe lo movia —y se
            // mueve, la ronda sigue corriendo— el rayo se quedaba clavado en
            // el aire apuntando a nadie.
            //
            // El Centro SI tiene que quedarse quieto mientras lee (de eso se
            // ocupa todo lo de arriba). La cuerda no: es lo unico que cuenta
            // que el Centro sigue siendo tuyo mientras esta adentro del libro,
            // y para contarlo tiene que seguir al jugador.
            //
            // `FinishYoYo(false)` ya corrio al principio del Update, asi que
            // `yoYoActive` es false y esto solo dibuja — no hay impulso ni
            // pathfinding compitiendo con el libro.
            UpdateYoYo();
            return;
        }

        RememberSafeRest();

        UpdateKnockback();
        UpdateYoYo();
        TickHealPulse();
        UpdateRollImpactDamage();

        UpdateDodge();

        // Se pregunta DESPUÉS del empujón y antes de todo lo demás: el
        // empujón es lo único que puede meterlo en un hueco, y si se dejara
        // para el final el Centro pasaría un cuadro entero flotando y
        // chispeando adentro del agujero antes de darse cuenta.
        TickBank();

        if (TryStartHoleFall()) return;

        // La repulsion de pared se toma el salto libre: empuja a 2.5 y el salto
        // va a 9, asi que lo unico que lograria es curvarle la linea recta
        // justo cuando mas importa que se lea derecha. El destino ya se eligio
        // lejos de las paredes, asi que no hay nada que corregir.
        if (!isDodging) UpdateWallRepulsion();

        float t = Time.time + phase;

        // EL FLOTE SOLO SI LO COMPRÓ. Apoyado en el piso no se bambolea:
        // es lo que separa visualmente a una canica de un globo, y sin esa
        // diferencia el jugador no tendría cómo saber qué compró.
        float floatY = RollsOnTheFloor ? 0f : Mathf.Sin(t * floatSpeed) * floatAmplitude;

        transform.localPosition = restPosition + new Vector3(0f, floatY, 0f);

        Vector2 drift = UpdateChaoticDrift();
        UpdateShadow(floatY, drift);

        if (visual != null)
        {
            float pulse = 1f + Mathf.Sin(t * pulseSpeed) * pulseAmount;
            visual.localScale = ApplyBounceSquash(Vector3.one * coreVisualScale * pulse);
            visual.localPosition = drift;
        }

        UpdateDoorBoost();

        // Sube de voltaje cerca de la puerta de salida (con chispas/rayos
        // ambiente MÁS seguidos y en mayor cantidad) — además de los rayos
        // dirigidos a cada candado abierto que dibuja UpdateDoorBoost.
        float sparkCountMultiplier = isNearDoor ? doorBoostCountMultiplier : 1f;
        float effectiveSparkInterval = isNearDoor ? sparkInterval / doorBoostIntervalDivisor : sparkInterval;
        float effectiveBoltInterval = isNearDoor ? boltInterval / doorBoostIntervalDivisor : boltInterval;
        int effectiveBoltsPerTick = isNearDoor ? Mathf.Max(1, Mathf.RoundToInt(boltsPerTick * doorBoostCountMultiplier)) : boltsPerTick;

        // FORZANDO LOS CANDADOS: la electricidad se vuelve INESTABLE.
        //
        // Cerca de la puerta el Centro ya sube de voltaje, pero eso es parejo
        // —más chispas, siempre igual— y parejo se lee como "está encendido".
        // Lo que estos trece segundos tienen que contar es otra cosa: que está
        // forzando algo que se le resiste. Por eso el ritmo no sube: FLUCTUA,
        // con tirones y pausas.
        //
        // La fluctuación se arma con dos ondas de períodos que no encajan entre
        // sí (3.7 y 11.3 veces por segundo). Dos ondas que no son múltiplos
        // nunca repiten el mismo patrón, así que el ojo no le encuentra el
        // ritmo y lo lee como errático en vez de como una animación en bucle —
        // que es exactamente la diferencia entre "inestable" y "parpadea".
        //
        // Y se pone peor hacia el final (`HackProgress`): el último tramo es el
        // más violento, así que la secuencia tiene una cuesta y no una meseta.
        if (IsHacking)
        {
            float now = Time.time;
            float flutter = Mathf.Sin(now * 3.7f) * 0.5f + Mathf.Sin(now * 11.3f) * 0.5f;
            float intensity = Mathf.Lerp(0.45f, 1f, HackProgress);

            // De 4 veces más rápido a 3 veces más lento, pasando por todo el
            // medio. El rango es amplio a propósito: una fluctuación chiquita
            // no se nota, y lo que esto tiene que ser es evidente.
            float swing = Mathf.Pow(2f, flutter * 2f * intensity);

            effectiveSparkInterval /= swing;
            effectiveBoltInterval /= swing;

            sparkCountMultiplier *= Mathf.Lerp(1f, swing, 0.6f);
            effectiveBoltsPerTick = Mathf.Max(1, Mathf.RoundToInt(effectiveBoltsPerTick * Mathf.Lerp(1f, swing, 0.6f)));
        }

        sparkTimer -= Time.deltaTime;
        if (sparkTimer <= 0f)
        {
            sparkTimer = effectiveSparkInterval;
            SpawnSparks(sparkCountMultiplier);
        }

        boltTimer -= Time.deltaTime;
        if (boltTimer <= 0f)
        {
            boltTimer = effectiveBoltInterval;
            for (int i = 0; i < effectiveBoltsPerTick; i++)
            {
                SpawnElectricBolt();
            }
        }
    }

    /// <summary>Detiene el movimiento normal del Centro mientras el vórtice
    /// controla su posición.</summary>
    public bool BeginVortexSuction()
    {
        if (isDead || isFallingIntoHole || isVortexSucked) return false;
        isVortexSucked = true;
        StopCenterMotion();
        restPosition = transform.localPosition;
        return true;
    }

    public void MoveWhileVortexSucked(Vector2 position)
    {
        if (!isVortexSucked) return;
        transform.position = new Vector3(position.x, position.y, transform.position.z);
        restPosition = transform.localPosition;
    }

    public void EndVortexSuction()
    {
        if (!isVortexSucked) return;
        isVortexSucked = false;
        restPosition = transform.localPosition;
        StopCenterMotion();
    }

    /// <summary>Si este Centro está dentro del rango de la puerta y ya se
    /// entregaron los libros requeridos, mantiene un `DoorLightningBolt`
    /// persistente por cada candado YA abierto (nunca uno a un candado que
    /// sigue cerrado), reusando el pool en vez de crear/destruir cada frame.</summary>
    private void UpdateDoorBoost()
    {
        if (exitDoor == null)
        {
            isNearDoor = false;
            return;
        }

        // CON LA PUERTA YA ABIERTA, EL CENTRO SE APAGA.
        //
        // El refuerzo —los rayos dirigidos a cada candado y el subidón de
        // voltaje— cuenta una cosa concreta: "estoy trabajando en esto". Una
        // vez que los barrotes bajaron ya no hay nada en qué trabajar, y
        // seguir tirando rayos a candados que ya cedieron se lee como que
        // falta algo. Peor: el jugador no se anima a llevárselo, porque parece
        // que lo está usando.
        //
        // Apagado, el Centro vuelve a ser un Centro: se lo empuja y se lo lleva.
        isNearDoor = !exitDoor.IsOpened
            && exitDoor.AreRequiredBooksDelivered
            && Vector2.Distance(transform.position, exitDoor.transform.position) <= exitDoor.EnergyCenterRequiredRange;

        if (isNearDoor) exitDoor.GetUnlockedLockPositions(unlockedLockPositionsBuffer);
        else unlockedLockPositionsBuffer.Clear();

        int activeBolts = unlockedLockPositionsBuffer.Count;
        while (doorBolts.Count < activeBolts) doorBolts.Add(CreateDoorBolt());

        Vector2 origin = transform.position;
        for (int i = 0; i < doorBolts.Count; i++)
        {
            bool show = i < activeBolts;
            Vector2 target = show ? unlockedLockPositionsBuffer[i] : origin;
            doorBolts[i].UpdateBolt(origin, target, show);
        }
    }

    private DoorLightningBolt CreateDoorBolt()
    {
        GameObject go = new GameObject("DoorLightningBolt");
        DoorLightningBolt bolt = go.AddComponent<DoorLightningBolt>();
        bolt.Setup(doorBoltGlowColor, doorBoltCoreColor, doorBoltJitter, doorBoltSegments, doorBoltRefreshInterval);
        return bolt;
    }

    /// <summary>Corre TODO el tiempo (no solo mientras dura un empujón) —
    /// revisa las 4 direcciones cardinales a "Wall Repel Check Distance" de
    /// distancia; por cada una que caiga en pared/objeto/hueco, suma un
    /// empuje hacia el lado contrario. Con eso el Centro nunca queda
    /// PERFECTAMENTE pegado a una pared: se acomoda solo un toque más lejos,
    /// dejando un hueco angosto donde el jugador se puede parar para
    /// seguir empujándolo desde ahí — mismo espíritu que dos imanes con el
    /// mismo polo enfrentado, se rechazan solos sin que nadie los toque.
    /// Vuelve a chequear que el punto final sea caminable antes de moverse
    /// de verdad, por si las dudas (ej. un pasillo tan angosto que alejarse
    /// de una pared lo metería en la de enfrente).</summary>
    private void UpdateWallRepulsion()
    {
        Vector2 push = Vector2.zero;

        // LOS HUECOS YA NO LO REPELEN, Y ES EL PEDIDO. Esta comprobación
        // miraba `obstacleTilemaps`, que incluye el tilemap de huecos: en
        // reposo el Centro se apartaba solo de los pozos, así que tirarlo a uno
        // era casi imposible. El encargo pide lo contrario — que rodando
        // aumente el riesgo de caer.
        //
        // Las PAREDES siguen repeliendo, y eso no es una inconsistencia: lo que
        // esa repulsión resuelve es que el Centro quede perfectamente pegado a
        // un muro, sin un hueco donde el jugador pueda pararse a empujarlo. Sin
        // ella el Centro se vuelve irrecuperable contra cualquier pared, que es
        // un problema distinto del que el encargo quiere crear.
        //
        // Flotando se conserva el comportamiento viejo entero: un Centro que
        // levita no tiene por qué caerse en un pozo.
        Tilemap[] repelMaps = RollsOnTheFloor ? solidTilemaps : obstacleTilemaps;

        if (!GridPathfinder.IsWalkableWorld((Vector2)restPosition + Vector2.up * wallRepelCheckDistance, repelMaps)) push += Vector2.down;
        if (!GridPathfinder.IsWalkableWorld((Vector2)restPosition + Vector2.down * wallRepelCheckDistance, repelMaps)) push += Vector2.up;
        if (!GridPathfinder.IsWalkableWorld((Vector2)restPosition + Vector2.left * wallRepelCheckDistance, repelMaps)) push += Vector2.right;
        if (!GridPathfinder.IsWalkableWorld((Vector2)restPosition + Vector2.right * wallRepelCheckDistance, repelMaps)) push += Vector2.left;

        if (push.sqrMagnitude < 0.0001f) return;

        Vector3 candidate = restPosition + (Vector3)(push.normalized * wallRepelSpeed * Time.deltaTime);
        if (GridPathfinder.IsWalkableWorld(candidate, repelMaps))
        {
            restPosition = candidate;
        }
    }

    /// <summary>El jugador (con la daga, sin dañarlo — ver PlayerMelee) o un
    /// goblin (al pegarle de verdad, vía HitFeedback) pueden empujar el
    /// Centro para reacomodarlo — el empujón mueve la posición de "reposo"
    /// PARA SIEMPRE, no es un rebote que vuelve solo.
    ///
    /// Rodando, convierte fuerza × duración en un impulso que recorre esa
    /// distancia con fricción de suelo y suma velocidad si ya estaba rodando
    /// en la misma dirección. Con Levitación, conserva el recorrido ligado al
    /// tiempo y la frenada anterior. Quien quiera que llegue más lejos (la
    /// daga del jugador, ver PlayerMelee) sube su propia fuerza/duración, no
    /// toca esto.</summary>
    /// <summary>Si este Centro se mueve como canica o como globo.
    ///
    /// LA LEVITACIÓN DEJA DE SER GRATIS. Flotar era el comportamiento de
    /// fábrica; ahora es algo que se compra en la tienda del Centro, y sin
    /// ella el Centro rueda por el piso con inercia (ver `UpdateKnockback`).
    ///
    /// Es una sola pregunta y no dos caminos duplicados: todo el resto del
    /// movimiento —el rebote, los sub-pasos, la caída a huecos— es el mismo
    /// para los dos modos. Lo único que cambia es cómo decae la velocidad y si
    /// el cuerpo gira.</summary>
    /// <summary>Las defensas de ESTE Centro. Ver `EnergyCenterUpgrades`.</summary>
    private EnergyCenterUpgrades upgrades;

    private EnergyCenterUpgrades Upgrades =>
        upgrades != null ? upgrades : (upgrades = GetComponent<EnergyCenterUpgrades>());

    /// <summary>Si rueda por el piso o flota.
    ///
    /// DEJO DE SER ESTATICA. Leia la bandera global, asi que comprarle
    /// Levitacion a un Centro hacia flotar a TODOS los del piso. Ahora cada
    /// uno mira la suya.</summary>
    private bool RollsOnTheFloor => Upgrades == null || !Upgrades.Levitation;

    /// <summary>Si este blanco es un Centro que está FLOTANDO, y por lo tanto
    /// se salta lo que revienta contra el suelo.
    ///
    /// ====================== SOLO LO QUE CAE DEL CIELO ======================
    ///
    /// Los meteoritos de la Grieta aterrizan: el anillo marca una celda del
    /// piso y la roca revienta ahí. Un Centro con Levitación comprada no está
    /// en el piso, así que la onda le pasa por debajo — es la misma lógica por
    /// la que flotando tampoco se cae a los huecos (ver `TryStartHoleFall`), y
    /// es parte de lo que se paga al comprarla.
    ///
    /// LOS DIRECTOS SI LE PEGAN, y por eso esto lo preguntan únicamente los
    /// dos ataques que caen (`MeteorStormAttack` y `PredictiveMeteorBarrage`).
    /// Un meteorito dirigido viaja hacia el blanco en vez de aterrizar, así
    /// que flotar no lo salva de nada: marcar el tipo en quien ataca, y no
    /// adivinarlo en quien recibe, es lo que mantiene esa diferencia clara.</summary>
    public static bool FloatsOverGroundImpacts(Health victim)
    {
        if (victim == null) return false;

        EnergyCenterEffects center = victim.GetComponent<EnergyCenterEffects>();
        if (center == null) center = victim.GetComponentInParent<EnergyCenterEffects>();

        // Se pregunta por ESTE Centro y no por una bandera global: la
        // Levitacion dejo de ser de todos (ver `EnergyCenterUpgrades`).
        return center != null && !center.RollsOnTheFloor;
    }

    /// <summary>True si este Centro está flotando sobre un hueco y no queda
    /// piso al lado desde donde pegarle cuerpo a cuerpo.
    ///
    /// ====================== FLOTANDO SOBRE EL VACÍO NO ES UN BLANCO MELEE ======================
    ///
    /// Con la Levitación comprada, el Centro se puede quedar sobre un pozo: ya
    /// no se cae. Pero los enemigos de cuerpo a cuerpo seguían eligiéndolo como
    /// objetivo, y entonces se quedaban en el borde del pozo empujando contra
    /// el aire para siempre — ni lo alcanzaban ni se iban a hacer otra cosa.
    ///
    /// Es la misma situación que ya resuelve `WallWalkState.ShouldIgnoreAsTarget`
    /// con el jugador metido en una pared, y se resuelve igual: el inalcanzable
    /// sale de la lista de objetivos en vez de tildar a quien lo buscaba.
    ///
    /// NO ALCANZA CON "ESTÁ SOBRE UN HUECO". Un Centro flotando en el borde de
    /// un pozo, con piso a un paso, sí se puede golpear desde ese piso — y
    /// quitarlo de la lista ahí sería regalarle inmunidad por acercarse al
    /// agujero. Por eso se miran las ocho celdas de alrededor: basta UNA
    /// caminable para que siga siendo un blanco válido.
    ///
    /// Y LOS DE DISTANCIA NO SE ENTERAN: esto solo lo consulta quien pega de
    /// cerca (ver `Targetable.FindNearestEnergyCenter`). A un arquero el pozo
    /// no le molesta, así que su objetivo no cambia.</summary>
    public static bool IsOutOfMeleeReach(Transform center)
    {
        if (center == null) return false;

        EnergyCenterEffects effects = center.GetComponent<EnergyCenterEffects>();
        if (effects == null || effects.holesTilemap == null) return false;

        // Sin Levitación no hay caso: un Centro que rueda no se queda sobre un
        // pozo, se cae dentro. Se mira la de ESTE Centro.
        if (effects.RollsOnTheFloor) return false;

        Vector2 at = center.position;

        // Si el propio Centro no está sobre un hueco, se le llega igual.
        if (!effects.IsHoleAt(at)) return false;

        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;

                if (!effects.IsHoleAt(at + new Vector2(dx, dy))) return false;
            }
        }

        return true;
    }

    public void ApplyKnockback(Vector2 velocity, float duration)
    {
        // El bloqueo empieza durante la aproximación, antes de ocultar el
        // Centro, y sigue vigente mientras está dentro del libro. Un empujón
        // externo en cualquiera de esos estados no debe cancelar la lectura,
        // moverlo ni reactivarlo. Tampoco se saca con otro golpe de un hueco.
        if (isFallingIntoHole || isDead || bookReadingLocked || bookReadingAbsorbed) return;

        float averageSpeed = velocity.magnitude;
        if (averageSpeed < 0.0001f || duration <= 0f) return;

        // Ver `TryStartDodge`: lo que mueve el jugador le gana a lo que el
        // Centro decide solo.
        isDodging = false;

        if (RollsOnTheFloor)
        {
            // LA DISTANCIA NO CAMBIA, Y ESO NO ES NEGOCIABLE. A esta función la
            // llaman la daga del jugador, los goblins, las explosiones y el
            // viento, y todos esperan que un empujón de (v, d) recorra `v·d`
            // unidades — la daga recorre 9.1 de un golpe y el cuerpo da un
            // impulso corto al acercarse.
            //
            // Una canica lanzada a S0 con fricción f recorre S0²/(2f) antes de
            // parar. Despejando S0 sale la raíz de abajo: misma distancia de
            // siempre, pero ahora recorrida con velocidad propia en vez de con
            // una curva atada a un cronómetro. Ver `Tools/sim_canica.py`.
            float entrySpeed = Mathf.Sqrt(2f * rollFriction * averageSpeed * duration);

            // Y SE SUMA A LO QUE YA TRAÍA, que es la mitad de lo que significa
            // tener inercia: dos dagazos seguidos llegan más lejos que uno, y
            // un golpe a favor de la marcha acelera en vez de reiniciar.
            //
            // Sumar las VELOCIDADES y no los vectores es a propósito: lo que
            // manda la dirección es el golpe nuevo (el jugador apunta), y lo
            // que aporta el movimiento anterior es su impulso.
            bool sameWay = Vector2.Dot(knockbackDirection, velocity) > 0f;
            float carried = sameWay ? knockbackSpeed : 0f;

            knockbackDirection = velocity / averageSpeed;
            knockbackSpeed = entrySpeed + carried;
            knockbackDuration = 0f;
            knockbackTimer = 0f;

            return;
        }

        knockbackDirection = velocity / averageSpeed;
        knockbackSpeed = averageSpeed * (knockbackDecayPower + 1f);
        knockbackDuration = duration;
        knockbackTimer = duration;
    }

    /// <summary>Impulso de daga del jugador. Se mantiene aparte del empujón
    /// genérico para que el daño por rodamiento no se active con golpes de
    /// enemigos, explosiones u otras fuerzas.</summary>
    public void ApplyPlayerDaggerKnockback(Vector2 velocity, float duration)
    {
        ApplyPlayerDaggerKnockback(velocity, duration, null);
    }

    public void ApplyPlayerDaggerKnockback(Vector2 velocity, float duration,
        Vector2? assistedAimWorldPoint)
    {
        if (isFallingIntoHole || isDead || bookReadingLocked || bookReadingAbsorbed) return;

        // ====================== CON EL LAZO PUESTO, LA DAGA LANZA ======================
        //
        // Es la única puerta del dagazo del jugador: el Látigo, las
        // explosiones y los golpes de goblin entran por `ApplyKnockback` a
        // secas y por eso no pueden relanzar el YoYo — que es justo lo que se
        // pidió. La Sombra tampoco, porque `PlayerMelee` la manda por la otra
        // puerta.
        //
        // `velocity` ya viene apuntando en contra del impacto (ver
        // `PlayerMelee`: `toTarget` va del jugador al Centro), así que sirve
        // tal cual como dirección del tirón.
        if (lassoed && !isVortexSucked && health != null && health.CurrentHealth > 0)
        {
            if (yoYoPlayer == null)
            {
                GameObject playerObject = GameObject.FindWithTag("Player");
                if (playerObject != null) yoYoPlayer = playerObject.transform;
            }

            if (yoYoPlayer != null)
            {
                if (assistedAimWorldPoint.HasValue)
                {
                    Vector2 assisted = assistedAimWorldPoint.Value - (Vector2)transform.position;
                    if (assisted.sqrMagnitude > 0.0001f)
                        velocity = assisted.normalized * velocity.magnitude;
                }
                LaunchYoYo(yoYoPlayer, velocity);
                return;
            }
        }

        ApplyKnockback(velocity, duration);
        playerDaggerImpulseExpiresAt = Time.time + PlayerDaggerImpulseWindow;
    }

    private void UpdateRollImpactDamage()
    {
        if ((!RollsOnTheFloor && !yoYoActive) || Time.time > playerDaggerImpulseExpiresAt
            || knockbackSpeed < RollDamageMinSpeed || Time.time < nextRollImpactScanAt) return;

        nextRollImpactScanAt = Time.time + RollDamageScanInterval;
        int count = Physics2D.OverlapCircleNonAlloc(transform.position, collisionRadius + 0.12f, rollImpactBuffer);
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = rollImpactBuffer[i];
            rollImpactBuffer[i] = null;
            if (hit == null || hit.transform.root == transform.root) continue;

            GoblinAI enemy = hit.GetComponent<GoblinAI>();
            if (enemy == null) enemy = hit.GetComponentInParent<GoblinAI>();
            if (enemy == null || !enemy.isActiveAndEnabled || enemy.IsConvertedAlly || enemy.IsBeingTamed) continue;

            Health enemyHealth = enemy.GetComponent<Health>();
            if (enemyHealth == null || enemyHealth.CurrentHealth <= 0) continue;
            if (rollImpactCooldowns.TryGetValue(enemy, out float nextAllowed) && Time.time < nextAllowed) continue;

            if (playerMelee == null) playerMelee = FindObjectOfType<PlayerMelee>();
            if (playerMelee == null) continue;
            int damage = playerMelee.RollImpactDamage(out bool isCrit);
            if (yoYoActive) damage = Mathf.Max(1, damage * 2);
            enemyHealth.TakeDamage(damage, transform.position, PlayerMelee.SourceName, isCrit: isCrit);
            FreezeOnHitSystem.TryApply(enemyHealth);

            // ====================== Y EL EXTRA DEL CENTRO ======================
            //
            // Solo con el yo-yo: rodando suelto el Centro no es un ataque del
            // jugador, es un mueble que vino a los golpes. El extra es del
            // TIRON, que sí es algo que el jugador hizo a propósito.
            //
            // Qué extra depende de qué Centro sea — hoy hay uno (ver
            // `EnergyCenterKind`). Va DESPUES del daño, que es el orden del
            // pedido: primero el golpe, después queda electrificado.
            if (yoYoActive)
                EnergyCenterShock.OnYoYoHit(enemyHealth, transform.position, Kind);
            rollImpactCooldowns[enemy] = Time.time + RollDamageCooldown;
        }

        if (rollImpactCooldowns.Count > 48)
        {
            List<GoblinAI> stale = null;
            foreach (KeyValuePair<GoblinAI, float> pair in rollImpactCooldowns)
            {
                if (pair.Key != null && pair.Key.isActiveAndEnabled && Time.time < pair.Value) continue;
                if (stale == null) stale = new List<GoblinAI>();
                stale.Add(pair.Key);
            }
            if (stale != null)
                for (int i = 0; i < stale.Count; i++) rollImpactCooldowns.Remove(stale[i]);
        }
    }

    /// <summary>Enciende la carga del lazo por `seconds`. La llama el golpe
    /// de curación.</summary>
    public void PulseLassoForHeal(float seconds)
    {
        if (seconds <= 0f) return;

        healPulseTotal = seconds;
        healPulseRemaining = seconds;
    }

    /// <summary>Engorda la cuerda y suelta chispas mientras dure.
    ///
    /// LA CURVA SUBE DE GOLPE Y BAJA DESPACIO (`t * t` sobre lo que queda):
    /// un pulso simétrico se lee como que la cuerda respira; uno que
    /// estalla y se apaga se lee como una descarga, que es lo que es.</summary>
    private void TickHealPulse()
    {
        if (healPulseRemaining <= 0f) return;

        healPulseRemaining -= Time.deltaTime;

        float t = healPulseTotal <= 0f
            ? 0f
            : Mathf.Clamp01(healPulseRemaining / healPulseTotal);
        float strength = t * t;
        bool catBondActive = LuckyCatBuff.Active
            && TrappedCat.ActiveEscort != null
            && StaticPullAbility.IsConnectedTo(this);

        if (yoYoGlow != null)
        {
            float baseWidth = catBondActive ? 0.34f : 0.14f;
            float width = baseWidth * (1f + (HealPulseWidthFactor - 1f) * strength);
            yoYoGlow.startWidth = width;
            yoYoGlow.endWidth = width;
            yoYoGlow.startColor = Color.Lerp(
                catBondActive
                    ? new Color(0.12f, 0.72f, 1f, 0.96f)
                    : new Color(0.15f, 0.55f, 1f, 0.55f),
                HealPulseColor, strength);
            yoYoGlow.endColor = yoYoGlow.startColor;
        }

        if (yoYoCore != null)
        {
            float baseWidth = catBondActive ? 0.095f : 0.045f;
            float width = baseWidth * (1f + (HealPulseWidthFactor - 1f) * strength);
            yoYoCore.startWidth = width;
            yoYoCore.endWidth = width;
        }

        // Las chispas salen A LO LARGO de la cuerda, no en las puntas: es lo
        // que hace que se lea cargada entera y no que algo explotó al lado.
        healSparkTimer -= Time.deltaTime;
        if (healSparkTimer > 0f || yoYoPlayer == null) return;

        healSparkTimer = HealSparkInterval;

        Vector2 along = Vector2.Lerp(transform.position, yoYoPlayer.position,
            Random.value);
        ArrowFx.Burst(along, 3, HealPulseColor, 0.09f, 0.3f, 0.2f);
    }

    /// <summary>Si este Centro está enlazado ahora mismo. Lo escribe
    /// `StaticPullAbility` cuadro a cuadro: habilidad encendida y Centro
    /// dentro del campo.
    ///
    /// Al apagarse se corta TODO lo del lazo —la cuerda y el impulso— porque
    /// el pedido es explícito: apagar la habilidad apaga también el
    /// comportamiento YoYo, no solo la atracción.</summary>
    /// <summary>Si ahora mismo tiene la cuerda puesta. Lo mira
    /// `StaticPullAbility` para darse cuenta del CUADRO EXACTO en que se
    /// rompe, que es cuando hay que cerrar el minijuego.</summary>
    public bool IsLassoed => lassoed;

    public void SetLassoed(bool on)
    {
        if (lassoed == on) return;

        lassoed = on;
        if (!on) FinishYoYo(true);
    }

    /// <summary>True mientras el Centro va disparado y rápido (la ida), que
    /// es la única fase que ignora los huecos.</summary>
    private bool InFastYoYoImpulse => yoYoActive && !yoYoReturning;

    /// <summary>El largo de la cuerda: cinco losas. Es el mismo número que
    /// antes topaba el recorrido del YoYo, ahora leído como lo que es — hasta
    /// dónde puede alejarse el Centro del jugador.</summary>
    private float RopeLength => GetYoYoMaxDistance();

    private void UpdateYoYo()
    {
        if (yoYoPlayer == null)
        {
            GameObject playerObject = GameObject.FindWithTag("Player");
            if (playerObject != null) yoYoPlayer = playerObject.transform;
        }
        if (yoYoPlayer == null) return;

        float contactRange = collisionRadius + 0.28f;

        // ====================== LA CUERDA EXISTE SIEMPRE ======================
        //
        // Antes solo aparecía durante el impulso y se destruía al terminarlo:
        // el YoYo era todo lo que había. Ahora el lazo es el estado normal,
        // así que la cuerda se dibuja mientras esté enlazado aunque nadie lo
        // golpee — es lo que cuenta que el Centro va ATADO y no simplemente
        // siguiéndote.
        //
        // Y el disparador ya no es tocarlo. Antes bastaba con caminarle
        // encima; ahora hace falta un dagazo, que entra por
        // `ApplyPlayerDaggerKnockback` y solo lo llama la daga del jugador.
        // ====================== TAMBIEN DESDE ADENTRO DEL LIBRO ======================
        //
        // La absorción solo apaga los renderers y los colliders del Centro
        // (ver `AbsorbIntoBook`): el transform se queda donde está el libro.
        // Así que la cuerda no necesita nada especial para salir de ahí —
        // alcanza con dejar de excluirla, y el ancla cae sola en el libro.
        //
        // Si el jugador se aleja, se rompe igual que siempre: quien decide
        // eso es el alcance del campo en `StaticPullAbility`, que no sabe ni
        // le importa que el Centro esté leyendo.
        if (lassoed && !isDead && !isFallingIntoHole && !isVortexSucked
            && health != null && health.CurrentHealth > 0)
        {
            CreateYoYoBolt();
        }

        if (!yoYoActive)
        {
            // Enlazado y sin dagazo: solo la cuerda. El acercamiento lo hace
            // `StaticPullAbility` con su pathfinding, que ya resuelve paredes
            // y obstáculos — no hay un segundo seguidor compitiendo con él.
            UpdateYoYoBolt();
            return;
        }

        // ---- la ida vira de la recta a la vuelta ----
        //
        // ====================== VIRA POR DISTANCIA AL JUGADOR, NO POR RECORRIDO ======================
        //
        // Antes el viraje se medía contra el recorrido: "virá en el primer
        // 30% de lo que vas a andar". Eso tiene un problema de fondo — el
        // recorrido incluye lo que se anda GIRANDO, así que el disparador se
        // retroalimenta y el Centro empieza a torcer antes de haber salido
        // para ningún lado. Es lo que lo dejaba girando encima del jugador.
        //
        // Contra la DISTANCIA no pasa: sale derecho hacia donde apunta la
        // daga hasta estar a `CurlStartShare` de su alcance, y recién ahí
        // empieza a torcer, quedando tangente justo al llegar. Y como la
        // tangente no aleja, el radio se queda ahí solo: no hace falta
        // frenarlo con nada.
        //
        // Barrido en `Tools/sim_yoyo.py`: con 0.45 salen 4.5 losas y 239
        // grados de vuelta. Virando antes (0.30) se gana vuelta pero se
        // pierde el tirón recto del principio, que es justo lo que se pidió
        // agrandar.
        if (!yoYoReturning && yoYoReach > 0.01f)
        {
            Vector2 fromPlayer = (Vector2)transform.position
                - (Vector2)yoYoPlayer.position;

            float radius = fromPlayer.magnitude;

            if (radius > 0.0001f)
            {
                Vector2 radial = fromPlayer / radius;
                Vector2 tangent = new Vector2(-radial.y, radial.x) * yoYoCurlSide;

                float straight = yoYoReach * CurlStartShare;
                float share = yoYoReach > straight
                    ? Mathf.Clamp01((radius - straight) / (yoYoReach - straight))
                    : 1f;

                Vector2 blended = Vector2.Lerp(knockbackDirection, tangent, share);
                if (blended.sqrMagnitude > 0.0001f)
                    knockbackDirection = blended.normalized;
            }
        }

        if (!yoYoReturning && (yoYoOutboundDistance >= yoYoTurnDistance || knockbackSpeed < rollStopSpeed))
            yoYoReturning = true;

        if (yoYoReturning)
        {
            Vector2 toPlayer = (Vector2)yoYoPlayer.position - (Vector2)transform.position;
            if (toPlayer.magnitude <= contactRange)
            {
                FinishYoYo();
                return;
            }
            Vector3Int targetCell3 = wallsTilemap != null
                ? wallsTilemap.WorldToCell(yoYoPlayer.position)
                : new Vector3Int(Mathf.RoundToInt(yoYoPlayer.position.x), Mathf.RoundToInt(yoYoPlayer.position.y), 0);
            Vector2Int targetCell = new Vector2Int(targetCell3.x, targetCell3.y);
            yoYoPathRefresh -= Time.deltaTime;
            if (targetCell != yoYoTargetCell || yoYoPathRefresh <= 0f)
            {
                yoYoTargetCell = targetCell;
                yoYoPathRefresh = 0.4f;
                yoYoReturnPath.Clear();
                yoYoReturnWaypoint = 0;
                // ====================== PARA EL YOYO, UN HUECO ES PISO ======================
                //
                // Reporte: "la habilidad yoyo ahora no funciona bien con
                // huecos: choca con ellos como si fueran pared cuando debe
                // interpretarlos como piso simplemente dejando que el yoyo
                // haga bien la habilidad de estirarse y contraerse".
                //
                // Y era literal: `obstacleTilemaps` incluye el tilemap de
                // huecos, asi que el pathfinder los trataba igual que una
                // pared y el Centro volvia rodeandolos — o se quedaba sin
                // ruta y colgado del otro lado. `solidTilemaps` es el mismo
                // juego sin los huecos.
                //
                // Y SE PUEDE, porque durante el ataque el Centro no se cae:
                // `TryStartHoleFall` corta en seco mientras `yoYoActive`, y
                // al terminar `FinishYoYo` lo devuelve a la ultima loseta
                // firme (ver `RescueFromHoleAfterImpulse`). Pasar por encima
                // de un pozo no tiene consecuencia, asi que esquivarlo solo
                // le quita alcance al ataque.
                //
                // SEGUIR AL JUGADOR CON EL LAZO SIGUE ESQUIVANDOLOS: ese es
                // otro camino (`staticPullPath`), con su propio
                // `avoidHazards`, y ahi el Centro SI se cae.
                List<Vector2> path = GridPathfinder.FindPath(transform.position, yoYoPlayer.position, solidTilemaps, true);
                if (path != null) yoYoReturnPath.AddRange(path);
                while (yoYoReturnWaypoint < yoYoReturnPath.Count
                    && Vector2.Distance(transform.position, yoYoReturnPath[yoYoReturnWaypoint]) < 0.18f)
                    yoYoReturnWaypoint++;
            }
            while (yoYoReturnWaypoint < yoYoReturnPath.Count
                && Vector2.Distance(transform.position, yoYoReturnPath[yoYoReturnWaypoint]) < 0.18f)
                yoYoReturnWaypoint++;
            if (yoYoReturnWaypoint < yoYoReturnPath.Count)
            {
                Vector2 toWaypoint = yoYoReturnPath[yoYoReturnWaypoint] - (Vector2)transform.position;
                if (toWaypoint.sqrMagnitude > 0.0001f) knockbackDirection = toWaypoint.normalized;
                knockbackSpeed = Mathf.Max(5f, yoYoLaunchSpeed * 0.55f);
                knockbackTimer = knockbackDuration;
            }
            else
            {
                knockbackSpeed = 0f;
                knockbackTimer = 0f;
                yoYoReturnStallTimer += Time.deltaTime;
                if (yoYoReturnStallTimer >= 0.85f)
                {
                    // Un camino imposible no puede dejar el modo YoYo activo
                    // indefinidamente. Si el Centro quedó sobre un hueco,
                    // FinishYoYo lo devuelve primero a su última loseta segura.
                    RescueFromHoleAfterImpulse();
                    FinishYoYo();
                    return;
                }
            }
        }

        // La cuerda electrocuta a lo que cruza, y se mira en el mismo sitio
        // donde se dibuja: lo que se ve es lo que pega.
        ShockAlongRope();

        UpdateYoYoBolt();
    }

    /// <summary>El dagazo. Lanza el Centro, o le devuelve la velocidad entera
    /// si ya venía disparado.
    ///
    /// EL TOPE SE MIDE CONTRA EL JUGADOR, no contra lo que lleva recorrido.
    /// Es la diferencia entre una cuerda y un presupuesto de viaje: con el
    /// recorrido acumulado, relanzar reiniciaba la cuenta y a dagazos se lo
    /// podía llevar de a cinco losas hasta la otra punta del mapa. Midiendo
    /// la separación, cinco losas son cinco losas siempre.</summary>
    private void LaunchYoYo(Transform playerTransform, Vector2 away)
    {
        // Cada tiron cobra una vez por enemigo (ver `ShockAlongRope`).
        ropeShocked.Clear();

        if (playerTransform == null) return;
        if (Time.time < nextYoYoLaunchAt) return;

        nextYoYoLaunchAt = Time.time + YoYoRelaunchCooldown;
        StartYoYo(playerTransform, away);
    }

    private void StartYoYo(Transform playerTransform)
    {
        StartYoYo(playerTransform, Vector2.zero);
    }

    private void StartYoYo(Transform playerTransform, Vector2 away)
    {
        yoYoActive = true;

        // ====================== Y NO LE PEGAN MIENTRAS VA ======================
        //
        // El yoyo es el Centro saliendo disparado y volviendo: va rápido, y
        // algo que va rápido no se queda a recibir. Sin esto, lanzarlo contra
        // un grupo lo devolvía con media vida menos —el Centro atraviesa a
        // todos los que golpea— y la habilidad castigaba usarla.
        //
        // Se guarda el valor anterior en vez de apagar la invulnerabilidad al
        // terminar: el Centro puede estar invulnerable por otra cosa (la
        // gracia de reaparición, el vórtice) y pisarle el estado al final del
        // yoyo se lo sacaría.
        if (health != null)
        {
            yoYoWasInvulnerable = health.LocalInvulnerability;
            health.IsInvulnerable = true;
        }
        yoYoReturning = false;
        yoYoRopeTaut = false;
        yoYoReturnStallTimer = 0f;
        yoYoPlayer = playerTransform;
        yoYoOutboundDistance = 0f;

        // La dirección es la del golpe —opuesta al impacto—; sin una, se cae
        // a la línea jugador→Centro, que es lo que usaba antes.
        Vector2 direction = away.sqrMagnitude > 0.001f
            ? away.normalized
            : ((Vector2)transform.position - (Vector2)playerTransform.position).normalized;
        if (direction.sqrMagnitude < 0.001f) direction = Vector2.right;

        if (playerMelee == null) playerMelee = FindObjectOfType<PlayerMelee>();
        float daggerForce = playerMelee != null ? playerMelee.EnergyCenterPushForce : 14f;
        float daggerDuration = playerMelee != null ? playerMelee.EnergyCenterPushDuration : 0.65f;
        float daggerSpeed = Mathf.Sqrt(2f * rollFriction * daggerForce * daggerDuration);
        yoYoLaunchSpeed = daggerSpeed * LaunchSpeedFactor
            * (1f + PlayerProgress.MeleeSpeedBonus);
        float calculatedDistance = daggerSpeed * daggerSpeed / (2f * rollFriction) * 2f;

        // ====================== DOS TOPES DISTINTOS, Y ANTES ERAN UNO ======================
        //
        // Acá el recorrido se capaba con la cuerda: `min(calculatedDistance,
        // slack)`. Y la cuerda NO limita cuánto recorre — limita cuán LEJOS
        // llega. Son dos cosas distintas en cuanto el Centro deja de ir en
        // línea recta: girando alrededor del jugador se recorre muchísimo sin
        // alejarse ni un centímetro más.
        //
        // Confundirlas costó caro. Con el jugador al lado del Centro la
        // cuerda deja unas 4 losas de holgura, así que el recorrido ENTERO
        // eran 4 losas — y como el viraje se comía el primer 30%, el Centro
        // terminaba a litro y medio de distancia dando una vueltita. Ese era
        // el reporte: "apenas 1.5 cuadrículas, antes llegaba como 5".
        //
        // Ahora:
        //   - EL RECORRIDO lo manda el dagazo y nada más (`calculatedDistance`,
        //     unas 18 losas con la daga base).
        //   - EL RADIO lo manda la cuerda, y ya estaba controlado cuadro a
        //     cuadro más abajo (ver "LA CUERDA NO SE ESTIRA"), que además es
        //     el único chequeo que se entera de que el jugador también se
        //     mueve. El de acá era redundante y encima el que rompía.
        yoYoTurnDistance = calculatedDistance;

        // ====================== HASTA DONDE SE ALEJA ======================
        //
        // Cuatro quintos de la cuerda. El quinto que sobra no es timidez: el
        // chequeo cuadro a cuadro aborta el tirón apenas la separación pasa
        // la cuerda, así que apuntar al 100% hace que cualquier paso de más
        // —o un jugador que retrocede medio paso— corte la vuelta a la mitad.
        // Barrido en `Tools/sim_yoyo.py`: al 80% salen 4.5 losas y 239
        // grados; al 90% la cuerda empieza a cortar y el barrido se desploma
        // a 152.
        float reach = RopeLength * TurnRadiusShare;

        // Y lo que haya en el camino lo recorta: si hay una pared a dos
        // losas, se aleja dos losas y gira ahí.
        for (float d = 0.1f; d <= calculatedDistance; d += 0.1f)
        {
            Vector3 candidate = restPosition + (Vector3)(direction * d);

            if (CanStep(candidate, direction))
            {
                if (Vector2.Distance(candidate, playerTransform.position) >= reach) break;
                continue;
            }

            reach = Mathf.Min(reach, Mathf.Max(0.35f,
                Vector2.Distance(candidate, playerTransform.position)
                - collisionRadius - 0.18f));
            break;
        }

        yoYoReach = reach;

        knockbackDirection = direction;
        knockbackSpeed = yoYoLaunchSpeed;
        knockbackDuration = Mathf.Max(0.2f, 0.65f);
        knockbackTimer = knockbackDuration;
        playerDaggerImpulseExpiresAt = Time.time + 5f;

        // ====================== EL YO-YO DA LA VUELTA AL JUGADOR ======================
        //
        // Sale en linea recta en la direccion del dagazo —eso es lo primero
        // que se ve y no cambia— y en el primer tercio del recorrido vira
        // hasta quedar girando ALREDEDOR del jugador. Despues el regreso que
        // ya existia lo trae de vuelta: entre las dos mitades queda el
        // recorrido de un yo-yo.
        //
        // ====================== CUANTO CIRCULO ENTRA, MEDIDO ======================
        //
        // El pedido dice "un circulo". Un circulo ENTERO no entra, y no por
        // como este escrito esto: la cuerda aguanta 5 losas
        // (`GetYoYoMaxDistance`) y eso es tambien todo lo que el tiron puede
        // recorrer. Dar la vuelta completa a un radio que se vea —digamos
        // 1.8 losas— cuesta 2*pi*1.8 = 11 losas de recorrido. Con 5 alcanza
        // para media vuelta larga.
        //
        // Barrido medido en `Tools/sim_yoyo.py`: 178 grados alrededor del
        // jugador, saliendo hasta 1.8 losas. O sea el Centro pasa por el otro
        // lado del jugador antes de volver — que es exactamente la forma de
        // un yo-yo dando la vuelta al mundo, y lo mas parecido al pedido que
        // la cuerda permite.
        //
        // ====================== Y NO SIEMPRE SE CUMPLE, A PROPOSITO ======================
        //
        // Pedido textual: "no necesariamente se va a cumplir porque a veces
        // chocara con objetos o con paredes". No hace falta hacer nada para
        // eso: el recorrido ya se corta contra lo que haya
        // (`yoYoTurnDistance` se recorta con `CanStep`). En una sala vacia
        // sale la vuelta entera; contra una pared, el pedazo que entre.

        // Para que lado gira: el del golpe. Con un signo fijo, dos dagazos
        // simetricos darian la vuelta para el mismo lado y se leeria como
        // una animacion enlatada.
        Vector2 toCenter = (Vector2)transform.position - (Vector2)playerTransform.position;
        yoYoCurlSide = (toCenter.x * direction.y - toCenter.y * direction.x) >= 0f ? 1f : -1f;
        CreateYoYoBolt();
    }

    /// <summary>Máximo de cinco losas medido en unidades de mundo. Toma el
    /// tamaño real de celda para que el límite siga correspondiendo a cinco
    /// losas si el Grid tiene una escala distinta de uno.</summary>
    private float GetYoYoMaxDistance()
    {
        float tileWidth = 1f;
        float tileHeight = 1f;

        if (wallsTilemap != null)
        {
            Vector3 origin = wallsTilemap.CellToWorld(Vector3Int.zero);
            float measuredWidth = Vector3.Distance(origin,
                wallsTilemap.CellToWorld(Vector3Int.right));
            float measuredHeight = Vector3.Distance(origin,
                wallsTilemap.CellToWorld(Vector3Int.up));
            if (measuredWidth > 0.001f) tileWidth = measuredWidth;
            if (measuredHeight > 0.001f) tileHeight = measuredHeight;
        }

        // Si una escena usa celdas rectangulares, la dimensión menor mantiene
        // el recorrido dentro de cinco losas en ambos ejes.
        return Mathf.Min(tileWidth, tileHeight) * 5f;
    }

    private void CreateYoYoBolt()
    {
        if (yoYoGlow != null) return;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) return;
        yoYoMaterial = new Material(shader);
        GameObject glowObject = new GameObject("YoYoElectricGlow");
        GameObject coreObject = new GameObject("YoYoElectricCore");
        yoYoGlow = glowObject.AddComponent<LineRenderer>();
        yoYoCore = coreObject.AddComponent<LineRenderer>();
        // ====================== LA CUERDA PASA POR ENCIMA DE LO QUE HAY EN EL PISO ======================
        //
        // Reporte: "por profundidad el lazo electrico debe estar por encima de
        // cofres, actualmente el lazo aparece por debajo lo cual no tiene
        // logica pues el cofre va pegado al suelo".
        //
        // Y la cuenta de antes lo dejaba debajo de TODO: el orden salia de
        // `GroundOrder + order - 10`, o sea 2 y 3 contra los 4 de los cofres,
        // los muebles y las cajas. La cuerda va del mago al Centro por el
        // aire, asi que meterse por debajo de un bauil apoyado en el piso es
        // exactamente al reves.
        //
        // 7 y 8: por encima de la banda del piso (4) y de los proyectiles (6),
        // y bien por debajo de la Grieta (50) y del HUD. Que quede tambien por
        // encima del mago y del Centro es lo correcto — es una cuerda que
        // ELLOS sostienen, y una soga que desaparece detras de la mano de
        // quien la tiene se ve peor que una que la cruza.
        ConfigureYoYoLine(yoYoGlow, new Color(0.15f, 0.55f, 1f, 0.55f), 0.14f, 7);
        ConfigureYoYoLine(yoYoCore, new Color(0.7f, 0.95f, 1f, 1f), 0.045f, 8);
    }

    private void ConfigureYoYoLine(LineRenderer line, Color color, float width, int order)
    {
        line.useWorldSpace = true;
        line.positionCount = 9;
        line.startWidth = width;
        line.endWidth = width;
        line.startColor = color;
        line.endColor = color;
        // El orden llega ya resuelto (ver quien llama): el glow una capa por
        // debajo del nucleo, los dos por encima de la banda del piso. Antes se
        // le restaban diez aca adentro, que es lo que los hundia.
        line.sortingOrder = order;
        line.material = yoYoMaterial;
    }

    /// <summary>Muestrea la cuerda viva desde el Centro (t=0) hacia el jugador
    /// (t=1). Los pulsos de conocimiento usan esta misma polilínea, evitando
    /// viajar por una recta separada del lazo.</summary>
    public bool TrySampleLassoPath(float t, out Vector2 point)
    {
        point = transform.position;
        if (!lassoed || yoYoGlow == null || yoYoPlayer == null || yoYoGlow.positionCount < 2)
            return false;

        t = Mathf.Clamp01(t);
        float total = 0f;
        int count = yoYoGlow.positionCount;
        for (int i = 1; i < count; i++)
            total += Vector2.Distance(yoYoGlow.GetPosition(i - 1), yoYoGlow.GetPosition(i));

        if (total <= 0.0001f)
        {
            point = yoYoGlow.GetPosition(count - 1);
            return true;
        }

        // LineRenderer va del jugador al Centro; invertir la fracción para
        // ofrecer al pulso la dirección pedida Centro→jugador.
        float remaining = t * total;
        for (int i = count - 1; i > 0; i--)
        {
            Vector3 a = yoYoGlow.GetPosition(i);
            Vector3 b = yoYoGlow.GetPosition(i - 1);
            float segment = Vector2.Distance(a, b);
            if (remaining <= segment || i == 1)
            {
                float along = segment > 0.0001f ? Mathf.Clamp01(remaining / segment) : 0f;
                point = Vector3.Lerp(a, b, along);
                return true;
            }
            remaining -= segment;
        }

        point = yoYoGlow.GetPosition(0);
        return true;
    }

    /// <summary>De donde sale la cuerda del lado del jugador: su raiz.
    ///
    /// Se cachea el `PlayerController` porque esto corre cada 0.045 s, y se
    /// revalida contra el Transform por si el jugador cambio (reaparicion,
    /// Sombra). Si no hubiera controlador, cae al transform de siempre.</summary>
    private Vector3 YoYoPlayerAnchor()
    {
        if (yoYoPlayer == null) return transform.position;

        if (yoYoPlayerController == null
            || yoYoPlayerController.transform != yoYoPlayer)
            yoYoPlayerController = yoYoPlayer.GetComponent<PlayerController>();

        return yoYoPlayerController != null
            ? yoYoPlayerController.RootAnchor
            : yoYoPlayer.position;
    }


    // ====================== Y EL LAZO TAMBIEN ELECTROCUTA ======================
    //
    // Pedido: "cuando se activa el yoyo el que hace el daño es el golpe con
    // el centro, pero si el centro no golpeo al enemigo y el lazo si
    // coincidio —o sea que el enemigo estuvo entre centro y player y el lazo
    // lo atraveso con su electricidad— quiero que le haga el efecto de
    // choque (...) solo en ataques yoyo, caminata normal del player no".

    private readonly RaycastHit2D[] ropeBuffer = new RaycastHit2D[32];

    /// <summary>A quienes ya electrocuto la cuerda EN ESTE TIRON. Se vacia
    /// al lanzar, asi que cada ataque cobra una vez por enemigo — si no, un
    /// enemigo parado sobre la cuerda recibiria un chispazo por cuadro.</summary>
    private readonly HashSet<GoblinAI> ropeShocked = new HashSet<GoblinAI>();

    /// <summary>Electrocuta a los que la cuerda atraviesa.
    ///
    /// ====================== POR QUE UN TRAZO Y NO UN CIRCULO ======================
    ///
    /// Porque la cuerda ES un segmento: va del mago al Centro, y lo que se
    /// pide es lo que quedo EN EL MEDIO. `Physics2D.LinecastAll` devuelve
    /// exactamente lo que cruza esa linea, que es la misma que se dibuja
    /// (ver `UpdateYoYoBolt`): lo que el jugador ve pasar por encima del
    /// enemigo es lo que le pega.
    ///
    /// ====================== SOLO AL QUE EL CENTRO NO GOLPEO ======================
    ///
    /// Es la condicion del pedido, y se contesta con lo que ya existe: el
    /// Centro anota en `rollImpactCooldowns` a quien acaba de golpear. Quien
    /// este ahi ya recibio su chispazo por el choque y no cobra dos veces.
    ///
    /// ====================== Y SOLO CON EL YOYO ======================
    ///
    /// Caminando con el Lazo puesto la cuerda tambien cruza enemigos, y eso
    /// no es un ataque: es el Centro siguiendo al mago. Esto se llama
    /// unicamente desde el tiron.</summary>
    private void ShockAlongRope()
    {
        // LA GUARDA VA ACA ADENTRO Y NO EN QUIEN LLAMA, y no es un detalle:
        // `UpdateYoYo` corre TAMBIEN con el lazo en reposo —la cuerda se
        // dibuja mientras el Centro este enlazado, no solo durante el
        // tiron—, asi que puesta afuera es una linea que alguien puede mover
        // sin darse cuenta y de golpe caminar electrocuta.
        if (!yoYoActive || yoYoPlayer == null) return;

        Vector2 from = yoYoPlayer.position;
        Vector2 to = transform.position;
        if ((to - from).sqrMagnitude < 0.0001f) return;

        int count = Physics2D.LinecastNonAlloc(from, to, ropeBuffer);

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = ropeBuffer[i].collider;
            ropeBuffer[i] = default(RaycastHit2D);
            if (hit == null || hit.transform.root == transform.root) continue;

            GoblinAI enemy = hit.GetComponent<GoblinAI>();
            if (enemy == null) enemy = hit.GetComponentInParent<GoblinAI>();
            if (enemy == null || !enemy.isActiveAndEnabled
                || enemy.IsConvertedAlly || enemy.IsBeingTamed) continue;

            if (ropeShocked.Contains(enemy)) continue;

            // Al que el Centro acaba de golpear no se le cobra de nuevo: ya
            // se electrocuto con el choque.
            if (rollImpactCooldowns.TryGetValue(enemy, out float nextAllowed)
                && Time.time < nextAllowed) continue;

            Health enemyHealth = enemy.GetComponent<Health>();
            if (enemyHealth == null || enemyHealth.CurrentHealth <= 0) continue;

            ropeShocked.Add(enemy);

            // EL CHISPAZO Y NADA MAS. El golpe es del Centro; la cuerda no
            // empuja ni resta vida por su cuenta — lo que se pidio es "ese
            // mismo choque", que es lo que hace `OnYoYoHit`.
            EnergyCenterShock.OnYoYoHit(enemyHealth, hit.transform.position, Kind);
        }
    }

    private void UpdateYoYoBolt()
    {
        if (yoYoGlow == null || yoYoPlayer == null) return;

        // ====================== EL RAYO NO VIVE EN TIEMPO DE JUEGO ======================
        //
        // El minijuego del libro corre en camara lenta. Con `Time.deltaTime`
        // y `Time.time` —los dos escalados— el refresco tardaba varias veces
        // mas y la fase del zigzag casi no avanzaba: el rayo se veia
        // CONGELADO aunque se estuviera recalculando.
        //
        // Y el zigzag no es simulacion, es dibujo: un rayo electrico se
        // sacude igual sin importar a que velocidad corra el mundo. Con el
        // libro abierto pasa a tiempo sin escalar y se ve igual que en la
        // pelea, que es lo pedido.
        //
        // Fuera del libro se queda en tiempo de juego a proposito: en una
        // pausa de verdad, una cuerda temblando detras del menu se leeria
        // como que el juego no se pauso.
        bool book = AbilityBookWindow.IsOpen;
        float boltDelta = book ? Time.unscaledDeltaTime : Time.deltaTime;
        float boltTime = book ? Time.unscaledTime : Time.time;

        yoYoBoltRefresh -= boltDelta;
        if (yoYoBoltRefresh > 0f) return;
        yoYoBoltRefresh = 0.045f;
        bool catBondActive = LuckyCatBuff.Active
            && TrappedCat.ActiveEscort != null
            && StaticPullAbility.IsConnectedTo(this);

        // La escolta del gato convierte el lazo en una descarga visible,
        // comparable a un rayo de habilidad: una corona azul intensa y un
        // núcleo casi blanco. Se restaura el aspecto normal al desconectarse.
        if (yoYoGlow != null)
        {
            float width = catBondActive ? 0.34f : 0.14f;
            Color color = catBondActive
                ? new Color(0.12f, 0.72f, 1f, 0.96f)
                : new Color(0.15f, 0.55f, 1f, 0.55f);
            yoYoGlow.startWidth = width;
            yoYoGlow.endWidth = width;
            yoYoGlow.startColor = color;
            yoYoGlow.endColor = color;
        }
        if (yoYoCore != null)
        {
            float width = catBondActive ? 0.095f : 0.045f;
            Color color = catBondActive
                ? new Color(0.88f, 0.99f, 1f, 1f)
                : new Color(0.7f, 0.95f, 1f, 1f);
            yoYoCore.startWidth = width;
            yoYoCore.endWidth = width;
            yoYoCore.startColor = color;
            yoYoCore.endColor = color;
        }
        // ============== LA CUERDA SALE DE LA RAIZ, NO DE LA CARA ==============
        //
        // Se enganchaba en `yoYoPlayer.position`, que es el transform, y el
        // transform esta en el MEDIO del cuadro del sprite. Con la skin
        // nueva el medio del cuadro cae a la altura de la cara: la cuerda
        // salia de la boca del mago.
        //
        // `RootAnchor` la baja a la zona pelvica — la "raiz" —, que es de
        // donde tiene que brotar. El punto lo da el jugador y no una resta
        // escrita aca, porque depende de su tamanio y ese ya cambio una vez.
        //
        // SOLO CAMBIA EL DIBUJO. El largo de la cuerda, el tope de cinco
        // losas y el tiron siguen midiendose contra el transform: mover el
        // extremo visual no tiene por que mover el alcance.
        Vector3 a = YoYoPlayerAnchor() + Vector3.forward * -0.1f;
        Vector3 b = transform.position + Vector3.forward * -0.1f;
        for (int i = 0; i < 9; i++)
        {
            float t = i / 8f;
            Vector3 p = Vector3.Lerp(a, b, t);
            // ====================== TIRANTE SE DIBUJA DERECHA ======================
            //
            // El zigzag cuenta una cuerda suelta con corriente andando por
            // ella. Cuando el Centro choca y el jugador tira, lo que hay que
            // contar es lo contrario: una cuerda estirada, sin juego. Sin
            // esto, el momento del tirón se vería igual que el resto y el
            // corte contra la pared no se leería como una decisión.
            if (!yoYoRopeTaut && i > 0 && i < 8)
            {
                float voltage = catBondActive ? 0.20f : 0.08f;
                float jitter = Mathf.Sin(boltTime * (catBondActive ? 72f : 45f) + i * 17f) * voltage;
                p += Vector3.right * jitter + Vector3.up * Mathf.Cos(boltTime * (catBondActive ? 63f : 38f) + i * 11f) * voltage;
            }
            yoYoGlow.SetPosition(i, p);
            yoYoCore.SetPosition(i, p);
        }

        if (catBondActive)
        {
            catBondSparkTimer -= boltDelta;
            if (catBondSparkTimer <= 0f)
            {
                catBondSparkTimer = 0.075f;
                Vector2 along = Vector2.Lerp(YoYoPlayerAnchor(), transform.position, Random.value);
                ArrowFx.Burst(along, 7, new Color(0.12f, 0.72f, 1f), 0.12f, 0.34f, 0.32f);
                ArrowFx.Burst(along, 4, new Color(0.9f, 1f, 1f), 0.08f, 0.24f, 0.18f);
            }
        }
        else
        {
            catBondSparkTimer = 0f;
        }
    }

    private void FinishYoYo()
    {
        FinishYoYo(false);
    }

    /// <summary>Termina el impulso. Con `force` además tira la cuerda.
    ///
    /// LA DISTINCION ES EL CORAZON DE LA FUSION. Terminar el impulso pasa
    /// todo el tiempo —se agotó, volvió al jugador— y después de eso el lazo
    /// SIGUE puesto. Tirar la cuerda es otra cosa: apagar la habilidad,
    /// morir, caerse, que se lo trague un libro. Antes las dos eran la misma
    /// función, y por eso la cuerda habría parpadeado con cada dagazo.</summary>
    /// <summary>Si ya era invulnerable antes de lanzar el yoyo. Ver
    /// `StartYoYo`.</summary>
    private bool yoYoWasInvulnerable;

    private void FinishYoYo(bool force)
    {
        // `bookReadingAbsorbed` NO entra en esta lista: adentro del libro el
        // Centro sigue atado, y la cuerda saliendo de la tapa es justamente
        // lo que cuenta que sigue siendo tuyo mientras lo lees.
        bool keepRope = lassoed && !force && !isDead && !isFallingIntoHole
            && !isVortexSucked;

        if (!yoYoActive
            && (keepRope || (yoYoGlow == null && yoYoCore == null && yoYoMaterial == null)))
            return;

        // ====================== NO SE CAE DESPUES DE FRENAR ======================
        //
        // El impulso rápido ignora los huecos (ver `TryStartHoleFall`), así
        // que al terminarlo el Centro puede haber quedado flotando sobre uno.
        // Sin esto se lo tragaría el cuadro siguiente, que se lee como una
        // caída tardía y arbitraria — el jugador ya vio que el tirón pasó
        // por encima del pozo.
        if (yoYoActive) RescueFromHoleAfterImpulse();

        yoYoActive = false;

        // Se le devuelve lo que tenia, no se apaga a secas: puede estar
        // invulnerable por otra cosa (ver `StartYoYo`).
        if (health != null) health.IsInvulnerable = yoYoWasInvulnerable;
        yoYoWasInvulnerable = false;
        yoYoReturning = false;

        // Y la cuerda vuelve a estar suelta. Sin esto, un tirón que terminó
        // contra una pared dejaría el rayo dibujado recto para siempre: la
        // bandera solo se limpiaba al salir el siguiente, y entre dagazo y
        // dagazo pueden pasar minutos con el lazo puesto.
        yoYoRopeTaut = false;

        knockbackSpeed = 0f;
        knockbackTimer = 0f;
        playerDaggerImpulseExpiresAt = Time.time + 0.1f;

        if (keepRope) return;

        if (yoYoGlow != null) Destroy(yoYoGlow.gameObject);
        if (yoYoCore != null) Destroy(yoYoCore.gameObject);
        yoYoGlow = null;
        yoYoCore = null;
        if (yoYoMaterial != null) Destroy(yoYoMaterial);
        yoYoMaterial = null;
    }

    /// <summary>
    /// El vuelo: sale rapidísimo y se apaga enseguida (velocidad =
    /// `knockbackSpeed × (tiempo que queda / duración) ^ Decay Power`, o sea
    /// que llega a cero justo al terminar, sin cortes bruscos), y si se lleva
    /// una pared por delante REBOTA perdiendo fuerza en vez de frenar en
    /// seco como antes.
    ///
    /// Por qué mueve el transform a mano y no por física: el Centro no es un
    /// Rigidbody con un collider sólido que lo frene solo, así que sin estos
    /// chequeos varios golpes seguidos lo mandaban derecho a través de una
    /// pared y se perdía afuera del mapa jugable.
    /// </summary>
    private void UpdateKnockback()
    {
        float speed;

        if (RollsOnTheFloor)
        {
            // RUEDA: la velocidad es suya y la baja el piso. No hay reloj.
            if (knockbackSpeed <= 0f) return;

            speed = knockbackSpeed;

            knockbackSpeed = Mathf.Max(0f, knockbackSpeed - rollFriction * Time.deltaTime);

            if (knockbackSpeed < rollStopSpeed) knockbackSpeed = 0f;
        }
        else
        {
            if (knockbackTimer <= 0f) return;

            knockbackTimer = Mathf.Max(0f, knockbackTimer - Time.deltaTime);

            speed = knockbackSpeed * Mathf.Pow(knockbackTimer / knockbackDuration, knockbackDecayPower);

            if (knockbackTimer <= 0f || speed < 0.01f)
            {
                knockbackTimer = 0f;
                return;
            }
        }

        SpawnFlightTrail(speed);

        // En los primeros cuadros va a más de 30 unidades por segundo, o sea
        // más de medio tile por cuadro — más que su propio diámetro. Movido
        // de un saque, el chequeo de pared se haría recién del otro lado de
        // una pared finita, o rebotaría medio tile antes de llegar a tocarla.
        // Por eso el recorrido del cuadro se parte en pasos cortos (nunca más
        // largos que `maxSubStepDistance`) y cada uno se chequea por separado.
        float frameDistance = speed * Time.deltaTime;
        if (yoYoActive && !yoYoReturning)
        {
            // El impulso puede avanzar más de una losa por frame. Limitar
            // también este paso evita que rebase el tope antes de invertirlo.
            float remainingYoYoDistance = Mathf.Max(0f, yoYoTurnDistance - yoYoOutboundDistance);
            frameDistance = Mathf.Min(frameDistance, remainingYoYoDistance);
            if (frameDistance <= 0.0001f) yoYoReturning = true;
        }

        int subSteps = Mathf.Clamp(Mathf.CeilToInt(frameDistance / maxSubStepDistance), 1, 16);
        float subDistance = frameDistance / subSteps;

        // Y GIRA LO QUE RECORRE. Proporcional a la DISTANCIA y no al
        // tiempo: una canica que gira por reloj patina — seguiría dando
        // vueltas mientras frena contra una pared, y se vería como una rueda
        // sin tracción en vez de como algo pesado que rueda.
        //
        // El signo sale del eje X del movimiento: rodando a la derecha gira en
        // sentido horario. En vertical puro no hay un sentido "correcto", así
        // que se usa la componente que haya.
        if (RollsOnTheFloor && visual != null)
        {
            float rolled = frameDistance * rollDegreesPerUnit;
            float sign = knockbackDirection.x != 0f
                ? -Mathf.Sign(knockbackDirection.x)
                : -Mathf.Sign(knockbackDirection.y);

            visual.Rotate(0f, 0f, rolled * sign);
        }

        for (int i = 0; i < subSteps; i++)
        {
            float stepDistance = subDistance;
            if (yoYoActive && !yoYoReturning)
                stepDistance = Mathf.Min(stepDistance,
                    Mathf.Max(0f, yoYoTurnDistance - yoYoOutboundDistance));

            if (stepDistance <= 0.0001f)
            {
                yoYoReturning = true;
                break;
            }

            Vector2 step = knockbackDirection * stepDistance;
            Vector3 candidatePosition = restPosition + (Vector3)step;

            // ====================== EL YOYO PASA POR ENCIMA DE LOS HUECOS ======================
            //
            // Reporte: "use yoyo y cuando el centro estaba regresandose al
            // player un hueco lo detuvo: como si fuera una pared pero
            // bugueado, porque el centro se quedo girando en el borde del
            // hueco en vez de detenerse o seguir avanzando".
            //
            // Aca estaba, y no era un bug raro: eran dos guardas que cortaban
            // el paso —con `break`— cuando el destino caia sobre una celda de
            // hueco o perdia apoyo. El Centro se quedaba al borde, pedia
            // camino otra vez, el camino volvia a pasar por el pozo, y vuelta
            // a empezar. Eso es el giro en el borde: no se detenia ni
            // avanzaba porque estaba haciendo las dos cosas cada cuadro.
            //
            // La regla pedida es la que tiene sentido: durante el ataque y la
            // vuelta, el yoyo NO PUEDE CAER pero SI PUEDE PASAR por encima.
            // Un hueco es un hueco, no una pared.
            //
            // Y no hace falta nada que lo sostenga mientras cruza: caerse ya
            // esta prohibido mientras dure el ataque (ver `TryStartHoleFall`,
            // que corta en seco con `yoYoActive`), y si el ataque termina con
            // el Centro sobre el pozo, `FinishYoYo` lo devuelve a la ultima
            // loseta firme (ver `RescueFromHoleAfterImpulse`). O sea que
            // cruzar no tiene consecuencia: la unica que tenia era esta.
            //
            // Vuelve a ser vulnerable cuando el yoyo volvio y el ataque
            // termino, que es cuando `yoYoActive` se apaga — y nunca, si
            // tiene Levitacion comprada.

            // ====================== LA CUERDA NO SE ESTIRA ======================
            //
            // El tope por recorrido (`yoYoTurnDistance`) se calcula al salir y
            // no sabe que el jugador también se mueve: alejándose durante el
            // tirón, el Centro podía terminar a más de cinco losas sin haber
            // recorrido más de cinco. Este chequeo mide la SEPARACION real
            // cuadro a cuadro, que es lo que de verdad limita una cuerda.
            if (yoYoActive && !yoYoReturning && yoYoPlayer != null)
            {
                float reach = Vector2.Distance(restPosition + (Vector3)step,
                    yoYoPlayer.position);

                if (reach > RopeLength)
                {
                    yoYoReturning = true;
                    break;
                }
            }

            if (CanStep(restPosition + (Vector3)step, knockbackDirection))
            {
                restPosition += (Vector3)step;
                yoYoReturnStallTimer = 0f;
                if (yoYoActive && !yoYoReturning) yoYoOutboundDistance += step.magnitude;
                continue;
            }

            // Chocó con algo. Para saber contra QUÉ pared (y poder rebotar
            // hacia el lado correcto) se prueba cada eje por separado: si
            // avanzar solo en X ya estaba bloqueado, la pared es vertical y lo
            // que se invierte es X; lo mismo con Y. Si los dos ejes por
            // separado estaban libres pero juntos no, es una esquina en
            // diagonal: se invierten los dos.
            bool blockedX = Mathf.Abs(step.x) > 0.0001f && !CanStep(restPosition + new Vector3(step.x, 0f, 0f), new Vector2(step.x, 0f));
            bool blockedY = Mathf.Abs(step.y) > 0.0001f && !CanStep(restPosition + new Vector3(0f, step.y, 0f), new Vector2(0f, step.y));
            if (!blockedX && !blockedY)
            {
                blockedX = true;
                blockedY = true;
            }

            // ====================== EL YO-YO NO REBOTA: SE TENSA Y VUELVE ======================
            //
            // Rebotar está bien para una canica, y para eso está `Bounce`.
            // Para el yo-yo en plena ida estaba mal, y se veía: al chocar, el
            // rebote invertía el eje bloqueado y el viraje volvía a empujarlo
            // contra la misma pared al cuadro siguiente. El resultado era el
            // Centro RASPANDO el muro mientras intenta seguir su círculo —
            // que es exactamente lo que se reportó como que "se arrastra
            // contra la pared y no tiene sentido".
            //
            // Lo pedido, y es lo que una cuerda haría: el jugador tira, la
            // cuerda queda tirante y derecha, y el Centro se vuelve aunque no
            // haya terminado la vuelta. Un círculo interrumpido por una pared
            // se lee perfecto; un círculo raspando la pared, no.
            //
            // Va ANTES del `Bounce` y no adentro: el rebote sigue siendo lo
            // correcto para todo lo demás que mueve al Centro —un dagazo
            // suelto, un empujón de goblin— y esto solo habla del tirón.
            if (yoYoActive && !yoYoReturning)
            {
                yoYoReturning = true;
                yoYoRopeTaut = true;
                break;
            }

            Bounce(blockedX, blockedY);

            // Un rebote por cuadro: en un rincón, seguir probando los pasos
            // que quedan podría hacerlo rebotar varias veces en el mismo
            // cuadro y temblar en el lugar.
            break;
        }
    }

    /// <summary>Descarta el movimiento al caer o al reaparecer. En el modo
    /// canica la velocidad no depende de `knockbackTimer`, así que apagar solo
    /// ese temporizador dejaba vivo el impulso y el Centro volvía a cruzar el
    /// mismo borde apenas reaparecía.</summary>
    private void StopCenterMotion()
    {
        knockbackSpeed = 0f;
        knockbackDirection = Vector2.zero;
        knockbackDuration = 0f;
        knockbackTimer = 0f;
        isDodging = false;
        dodgeRemaining = 0f;
    }

    /// <summary>Se fija si el Centro quedó encima de un hueco y, si sí,
    /// arranca la caída.
    ///
    /// POR QUÉ ES UNA AMENAZA Y NO UN CASTIGO INJUSTO. El Centro no se mueve
    /// solo hacia los huecos: en reposo la repulsión lo aleja de ellos igual
    /// que de las paredes. Para que caiga tiene que haber un GOLPE — la daga
    /// del jugador reacomodándolo mal, o un goblin pegándole en la dirección
    /// equivocada. O sea que siempre hay alguien que lo empujó, y eso es lo
    /// que lo vuelve una amenaza que se puede leer y prever en vez de mala
    /// suerte.
    ///
    /// Y pesa de verdad: perder un Centro mata al jugador (ver
    /// `EnergyCenterGuard`), así que un hueco cerca de un Centro convierte
    /// toda esa zona en un lugar donde hay que pelear con cuidado.</summary>
    // ------------------------------------------- el aviso de "me cai ahi"

    /// <summary>True desde que un Centro se cayo a un hueco hasta que alguien
    /// lee el aviso y lo limpia.
    ///
    /// EXISTE PARA EL TUTORIAL. El nivel 0 termina con el jugador empujando el
    /// Centro al agujero de salida, y para eso el guion necesita saber dos
    /// cosas que nadie contaba: que se cayo, y A CUAL se cayo — porque el techo
    /// tiene tres agujeros y solo uno es la salida. Ver
    /// `RooftopTutorial.SendTheCenterDown`.
    ///
    /// Es un aviso estatico y no un evento porque quien lo escucha es una
    /// corrutina que va y viene: un evento la obligaria a suscribirse y
    /// desuscribirse en cada vuelta del reintento, y olvidarse una sola vez
    /// dejaria el tutorial escuchando a un Centro que ya no existe.</summary>
    public static bool ReportedHoleFall { get; private set; }

    /// <summary>En que celda del tilemap de huecos se cayo. Solo vale la pena
    /// leerla mientras `ReportedHoleFall` este en true.</summary>
    public static Vector3Int ReportedHoleFallCell { get; private set; }

    public static void ClearHoleFallReport()
    {
        ReportedHoleFall = false;
    }

    /// <summary>VA EN `Start` Y NO EN `Awake`, y esa diferencia es un bug que
    /// ya se cobro una partida entera.
    ///
    /// `ProceduralLevelGenerator` TALLA EL MAPA EN SU PROPIO `Awake`, y Unity
    /// no garantiza en que orden corren los `Awake` de dos objetos distintos.
    /// Puesto ahi, esto se ejecutaba a veces ANTES de que el nivel existiera:
    /// leia los tilemaps del nivel anterior, decidia que el Centro estaba sobre
    /// un hueco que ya no iba a estar ahi, y lo mudaba a una celda que el
    /// generador convertia en pared un instante despues.
    ///
    /// El resultado era un Centro metido adentro de una pared: los enemigos no
    /// encontraban camino hasta el ("no se encontro camino hacia EnergyCenter"
    /// en consola) y, peor, podia terminar sobre un hueco de verdad, caerse,
    /// morir — y como la muerte del Centro mata al jugador
    /// (`EnergyCenterGuard`), la partida entraba en un bucle de muertes del que
    /// no se salia ni respawneando.
    ///
    /// Unity SI garantiza que todos los `Awake` corren antes que cualquier
    /// `Start`. Desde aca el mapa ya esta construido y lo que se lee es el
    /// nivel de verdad.</summary>
    private void Start()
    {
        // Estas defensas también deben existir en los Centros creados en juego.
        if (GetComponent<EnergyCenterDodge>() == null) gameObject.AddComponent<EnergyCenterDodge>();
        if (GetComponent<EnergyCenterSlowField>() == null) gameObject.AddComponent<EnergyCenterSlowField>();

        // Las habilidades del Centro LUNAR, por el mismo motivo que la
        // Esquiva: agregadas por codigo, no hay Centro que nazca sin ellas.
        // Ellas solas deciden si les toca trabajar (piso >= 2, compra).
        EnergyCenterMoonRocks.Ensure(gameObject);
        EnergyCenterEcho.Ensure(gameObject);
        EnergyCenterEclipse.Ensure(gameObject);

        // Lo primero que dice el Centro al llegar a un piso nuevo: qué se hace
        // acá. Ver `CenterVoice`, que se guarda la frase hasta que haya calma.
        CenterVoice.TellFloorGoal();

        // LAS 2x2 CASILLAS DE LUZ TENUE DEL CENTRO, que es el pedido textual.
        // Radio 1.4 para que el circulo iluminado mida unas dos casillas de
        // lado, y fuerza 0.55 para que sea INSUFICIENTE a proposito: alcanza
        // para no perder de vista al Centro en la oscuridad, y no alcanza para
        // pelear. Si alcanzara, el candelabro no haria falta nunca — bastaria
        // con empujar el Centro adentro de la sala oscura.
        DarkLight.Attach(gameObject, 1.4f, 0.55f);

        RescueFromHoleAtStart();

        // Y TAMBIEN EN CADA REINTENTO, que era el agujero que quedaba.
        //
        // El rescate de más abajo vivía solo en `Start`, o sea que solo corría
        // al CARGAR la escena. Pero el reintento después de morir no recarga
        // nada: revive al jugador y sigue la ronda donde estaba (ver
        // `PlayerDeathHandler.HandleRetryConfirmed`). Así que un Centro que se
        // cayó a un hueco revivía EN EL HUECO, se volvía a caer en el acto, y
        // la partida entraba en un bucle del que no se salía — ni con la daga,
        // porque entre que aparece y se cae no hay tiempo de empujarlo.
        //
        // Lo único que funcionaba era recargar la escena entera con R, que es
        // justamente lo que este rescate existe para no tener que hacer.
        Shop shop = FindObjectOfType<Shop>();
        if (shop != null) shop.OnRetryConfirmed.AddListener(HandleRetryConfirmed);
    }

    private void HandleRetryConfirmed(int round)
    {
        // UN CUADRO DESPUES, a propósito. En el mismo reintento hay varios que
        // tocan al Centro —revivirlo, devolverlo a su sitio guardado— y el
        // orden entre oyentes de un UnityEvent es el orden en que se
        // suscribieron, que nadie controla. Rescatarlo antes de que otro lo
        // devuelva al hueco no serviría de nada. Esperando un cuadro, se
        // rescata lo que de verdad quedó.
        StartCoroutine(RescueNextFrame());
    }

    private System.Collections.IEnumerator RescueNextFrame()
    {
        yield return null;

        RescueFromHoleAtStart();
    }

    /// <summary>Si al arrancar el nivel el Centro quedo sobre un hueco, se lo
    /// corre al piso firme mas cercano.
    ///
    /// EL BUG QUE ARREGLA, que era de los peores: si el Centro se caia por un
    /// hueco, moria — y al apretar R la escena recarga pero el Centro vuelve a
    /// su posicion guardada, que es EL HUECO. Volvia a caerse al instante, otra
    /// vez muerte, otra vez R. La partida quedaba imposible de reintentar y la
    /// unica salida era "Empezar de Nuevo", perdiendo todo el progreso.
    ///
    /// Se arregla aca y no en la caida porque asi cubre cualquier forma de
    /// terminar ahi: la caida, una posicion mal puesta a mano en la escena, o
    /// un generador que algun dia lo deje en mal lugar.</summary>
    private void RescueFromHoleAtStart()
    {
        if (holesTilemap == null) return;

        // SE MIRA `restPosition`, NO `transform.position`, y ese era el fallo.
        //
        // El Centro flota: su transform se mueve todo el tiempo alrededor de un
        // ancla, y el ancla es `restPosition`. El que decide si se cae es
        // `TryStartHoleFall`, que mira el ancla — asi que revisar el transform
        // era revisar la cosa equivocada. Podia dar "no estoy sobre un hueco"
        // en el instante justo en que el flote lo tenia fuera del pozo, el
        // rescate se iba sin hacer nada, y un cuadro despues el ancla lo volvia
        // a meter adentro.
        Vector3 worldRest = transform.parent != null
            ? transform.parent.TransformPoint(restPosition)
            : restPosition;
        Vector3Int cell = holesTilemap.WorldToCell(worldRest);
        if (!holesTilemap.HasTile(cell)) return;

        // Y SE VUELVE A DONDE ESTABA PARADO, no a la celda caminable mas
        // cercana. Buscar la mas cercana DESDE EL FONDO DEL POZO puede devolver
        // justo el borde por el que se cayo —o, con un hueco grande, el borde
        // de enfrente— y desde ahi el primer empujon lo manda de vuelta. Es el
        // mismo bucle que el jugador tenia con los huecos, y se arregla igual:
        // el ultimo lugar donde ESTUVO QUIETO SIN CAERSE no puede estar mal,
        // por definicion.
        Vector3 lastSafeWorld = hasSafeRest && transform.parent != null
            ? transform.parent.TransformPoint(lastSafeRest)
            : lastSafeRest;
        Vector3 safeLocal = hasSafeRest && IsSafeSpot(lastSafeWorld)
            ? lastSafeRest
            : FindCenteredSafeRespawn(worldRest);
        restPosition = safeLocal;
        transform.localPosition = safeLocal;
        Vector2 safe = transform.position;

        ArrowFx.Burst(safe, 16, sparkColor, 0.14f, 0.4f, 0.4f);
    }

    /// <summary>Devuelve el Centro al centro de una loseta segura. El primer
    /// candidato es la celda de su último punto de referencia; si esa celda
    /// es hueco/obstáculo o no admite todo su radio, busca las celdas vecinas
    /// más cercanas por distancia.</summary>
    private Vector3 FindCenteredSafeRespawn(Vector3 referenceWorld)
    {
        if (wallsTilemap == null && obstacleTilemaps != null && obstacleTilemaps.Length > 0)
            wallsTilemap = obstacleTilemaps[0];

        // LOS VORTICES PRIMERO. La celda donde un Vórtice mató al Centro es
        // perfectamente caminable, así que sin esto el Centro reaparecía
        // adentro del mismo remolino y el remolino se lo volvía a tragar. Es
        // el mismo arreglo que el del jugador en
        // `RespawnCatCinematic.SafeLanding`, y la distancia la decide el único
        // que sabe dónde hay vórtices.
        //
        // Va acá y no en `IsSafeSpot`: esa la usa también la ESQUIVA del
        // Centro, y esquivar cerca de un vórtice es otra cosa que nadie pidió
        // cambiar. Esto es solo dónde reaparece.
        Vector2 cleared = VortexEffect.PushOutOfRespawnClearance(referenceWorld);
        referenceWorld = new Vector3(cleared.x, cleared.y, referenceWorld.z);

        if (wallsTilemap == null)
        {
            Vector2 nearest = GridPathfinder.FindNearestWalkable(referenceWorld, obstacleTilemaps, 12);
            return transform.parent != null
                ? transform.parent.InverseTransformPoint(new Vector3(nearest.x, nearest.y, referenceWorld.z))
                : new Vector3(nearest.x, nearest.y, referenceWorld.z);
        }

        Vector3Int origin = wallsTilemap.WorldToCell(referenceWorld);
        Vector3 best = referenceWorld;
        float bestDistance = float.MaxValue;
        bool found = false;
        const int maxCellRadius = 6;

        for (int radius = 0; radius <= maxCellRadius; radius++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) != radius) continue;
                    Vector3Int cell = origin + new Vector3Int(x, y, 0);
                    Vector3 candidate = wallsTilemap.GetCellCenterWorld(cell);
                    if (!IsSafeSpot(candidate)) continue;
                    if (VortexEffect.IsInsideRespawnClearance(candidate)) continue;

                    float distance = (candidate - referenceWorld).sqrMagnitude;
                    if (distance >= bestDistance) continue;
                    best = candidate;
                    bestDistance = distance;
                    found = true;
                }
            }

            // Al terminar el primer anillo que produjo una celda válida ya
            // tenemos el destino más cercano en celdas.
            if (found) break;
        }

        if (!found)
        {
            Vector2 nearest = GridPathfinder.FindNearestWalkable(referenceWorld, obstacleTilemaps, 12);
            nearest = VortexEffect.PushOutOfRespawnClearance(nearest);
            best = new Vector3(nearest.x, nearest.y, referenceWorld.z);
        }

        return transform.parent != null ? transform.parent.InverseTransformPoint(best) : best;
    }

    /// <summary>El ultimo lugar donde el Centro estuvo apoyado sin caerse.
    ///
    /// Se anota cuadro a cuadro mientras no este cayendo y su ancla no este
    /// sobre un hueco. Es lo que le permite VOLVER a donde estaba en vez de
    /// aparecer al borde del pozo (ver `RescueFromHoleAtStart`).</summary>
    private Vector3 lastSafeRest;
    private bool hasSafeRest;

    /// <summary>Si la sombra entra entera en el piso a esa distancia del
    /// Centro.
    ///
    /// SE PRUEBAN DOS PUNTOS, el medio y el borde de abajo, y por eso son dos:
    /// la sombra es una elipse, no un punto, y lo que se ve mal es su BORDE
    /// trepado a la pared. Probando solo el medio, la mitad de abajo se sube al
    /// muro sin que nadie se entere — que es exactamente lo que pasaba.</summary>
    private bool ShadowFitsAt(float offset, Vector2 shadowDriftLocal)
    {
        // TODO ESTO VIVE EN UNIDADES LOCALES Y EL MAPA NO, y ahí estaba el
        // error. La raíz del Centro tiene escala 1.5 (ver el Tooltip de Shadow
        // Y Offset), así que un offset de 0.7 pone la sombra 1.05 unidades más
        // abajo en el mundo. Preguntándole al mapa por 0.7 se estaba mirando un
        // punto un tercio de celda MÁS ARRIBA que la sombra de verdad.
        //
        // Por eso fallaba de forma caprichosa: según dónde cayera el borde de
        // la celda, a veces el punto equivocado daba piso y la sombra igual
        // quedaba en la pared, y a veces al revés. No era que faltara arrimarla
        // más: era que se estaba midiendo otra cosa.
        float scale = RootScale();

        Vector2 ground = (Vector2)restPosition + shadowDriftLocal * scale + Vector2.down * (offset * scale);

        if (!GridPathfinder.IsWalkableWorld(ground, obstacleTilemaps)) return false;

        // El borde de abajo de la elipse, que es lo que de verdad se ve trepado
        // al muro. Se mide del sprite y no de un número a ojo: `shadowHeight`
        // es una ESCALA, no un alto, así que el alto real depende de cuánto
        // mide el sprite — y además se multiplica otra vez por la escala de la
        // raíz.
        float halfHeight = ShadowHalfHeightLocal() * scale;

        return GridPathfinder.IsWalkableWorld(ground + Vector2.down * halfHeight, obstacleTilemaps);
    }

    /// <summary>La mitad del alto de la sombra, en unidades LOCALES.</summary>
    private float ShadowHalfHeightLocal()
    {
        if (shadowRenderer == null || shadowRenderer.sprite == null) return shadowHeight * 0.5f;

        return shadowRenderer.sprite.bounds.extents.y * shadowHeight;
    }

    /// <summary>La escala de la raíz, que es lo que convierte las unidades
    /// locales de la sombra en unidades de mundo.</summary>
    private float RootScale()
    {
        float scale = Mathf.Abs(transform.localScale.y);
        return scale < 0.0001f ? 1f : scale;
    }

    /// <summary>De a cuánto se va arrimando la sombra mientras busca piso.
    /// Chico: con pasos grandes se saltearía el último lugar bueno y la sombra
    /// quedaría más arriba de lo necesario.</summary>
    private const float ShadowFitStep = 0.05f;

    /// <summary>Qué tan rápido se desliza al cambiar de lugar, en unidades por
    /// segundo. Ver el comentario en `UpdateShadow`.</summary>
    private const float ShadowSlideSpeed = 1.6f;

    /// <summary>Qué tan rápido sigue la sombra a los cambios de piso debajo.
    /// Despacio a propósito: ver el comentario de `UpdateShadow`.</summary>
    private const float ShadowGroundSlideSpeed = 2.2f;

    /// <summary>Cuánto piso tiene la sombra debajo, suavizado. Negativo
    /// mientras no se midió ni una vez — así la primera medición entra tal
    /// cual en vez de subir desde cero.</summary>
    private float shadowGround = -1f;

    /// <summary>El semiancho de la sombra en unidades de MUNDO, que es lo que
    /// `HoleSupport` necesita. `shadowWidth` es una escala local, así que hay
    /// que pasarlo por el sprite y por la escala de la raíz.</summary>
    private float ShadowHalfWidthWorld()
    {
        float spriteHalf = shadowRenderer != null && shadowRenderer.sprite != null
            ? shadowRenderer.sprite.bounds.extents.x
            : 0.5f;

        return spriteHalf * shadowWidth * RootScale();
    }

    /// <summary>El desplazamiento que se va a usar este cuadro, ya suavizado.
    /// Se saca aparte porque hace falta ANTES de escribirlo, para medir el
    /// piso en el sitio correcto.</summary>
    private float currentShadowOffsetTarget(float target)
    {
        return currentShadowOffset <= 0f ? target : currentShadowOffset;
    }

    /// <summary>Dónde está la sombra AHORA. Arranca en cero como marca de "sin
    /// estrenar", para que el primer cuadro se plante en su lugar en vez de
    /// deslizarse hasta él desde la nada.</summary>
    private float currentShadowOffset;

    private void RememberSafeRest()
    {
        if (holesTilemap == null) return;

        Vector3 worldRest = transform.parent != null
            ? transform.parent.TransformPoint(restPosition)
            : restPosition;
        if (holesTilemap.HasTile(holesTilemap.WorldToCell(worldRest))) return;

        // Guarda el centro de la loseta de apoyo, no la posición instantánea
        // del ancla. HoleSupport permite que el Centro avance un poco sobre el
        // borde antes de caer; guardar ese último fotograma lo dejaba
        // reaparecer pegado a la orilla.
        if (wallsTilemap == null) return;
        Vector3Int cell = wallsTilemap.WorldToCell(worldRest);
        Vector3 centeredWorld = wallsTilemap.GetCellCenterWorld(cell);
        if (!IsSafeSpot(centeredWorld)) return;

        Vector3 centeredLocal = transform.parent != null
            ? transform.parent.InverseTransformPoint(centeredWorld)
            : centeredWorld;
        lastSafeRest = new Vector3(centeredLocal.x, centeredLocal.y, restPosition.z);
        hasSafeRest = true;
    }

    /// <summary>El delegado que `HoleSupport` usa para preguntar "¿acá hay
    /// hueco?".
    ///
    /// SE GUARDA EN UN CAMPO Y NO SE ESCRIBE EN LA LLAMADA. Un grupo de metodos
    /// pasado directo como `System.Func` crea un delegado nuevo cada vez, y
    /// esto se pregunta por cuadro: serian basura constante para el recolector
    /// a cambio de nada.</summary>
    private System.Func<Vector2, bool> holeProbe;

    private System.Func<Vector2, bool> HoleProbe =>
        holeProbe != null ? holeProbe : (holeProbe = IsHoleAt);

    private bool IsHoleAt(Vector2 world)
    {
        if (holesTilemap == null) return false;

        return holesTilemap.GetTile(holesTilemap.WorldToCell(world)) != null;
    }

    /// <summary>Si el impulso terminó sobre un hueco, lo corre al piso firme
    /// más cercano.
    ///
    /// Primero vuelve a la última loseta segura registrada. Si no está
    /// disponible, recorre hacia atrás la trayectoria y finalmente busca una
    /// loseta centrada cercana para que el Centro nunca quede atrapado sobre
    /// el hueco al terminar el impulso.</summary>
    private void RescueFromHoleAfterImpulse()
    {
        if (holesTilemap == null || !RollsOnTheFloor) return;

        // Si YA empezo a caer, la caida es legitima y no la decidio el
        // impulso: rescatarlo ahora seria teletransportarlo a mitad de la
        // animacion. Esta guarda importa porque `Update` llama a
        // `FinishYoYo` justo dentro de la rama de `isFallingIntoHole`.
        if (isFallingIntoHole || isDead) return;

        if (!HoleSupport.LostSupport(restPosition, collisionRadius, HoleProbe)) return;

        // Durante el YoYo se omite la caída real. Si la trayectoria ya
        // alcanzó una posición sin apoyo (por ejemplo por una partida que
        // venía de un estado anterior), regresar a la última loseta centrada
        // evita que el pathfinder intente escapar desde dentro del hueco.
        Vector3 lastSafeWorld = hasSafeRest && transform.parent != null
            ? transform.parent.TransformPoint(lastSafeRest)
            : lastSafeRest;
        if (hasSafeRest && IsSafeSpot(lastSafeWorld))
        {
            restPosition = lastSafeRest;
            transform.localPosition = lastSafeRest;
            ArrowFx.Burst(transform.position, 8, sparkColor, 0.1f, 0.3f, 0.22f);
            return;
        }

        Vector2 back = -knockbackDirection;
        if (back.sqrMagnitude > 0.0001f)
        {
            back.Normalize();

            // Paso de un cuarto de losa, hasta el largo de la cuerda: más allá
            // no pudo haber llegado.
            for (float d = 0.25f; d <= RopeLength; d += 0.25f)
            {
                Vector3 candidate = restPosition + (Vector3)(back * d);

                if (!CanStep(candidate, back)) break;
                if (HoleSupport.LostSupport(candidate, collisionRadius, HoleProbe)) continue;

                restPosition = candidate;
                transform.position = candidate;
                ArrowFx.Burst(candidate, 8, sparkColor, 0.1f, 0.3f, 0.22f);
                return;
            }
        }

        Vector3 fallback = FindCenteredSafeRespawn(transform.position);
        Vector3 fallbackWorld = transform.parent != null
            ? transform.parent.TransformPoint(fallback)
            : fallback;
        if (!IsSafeSpot(fallbackWorld)) return;

        restPosition = fallback;
        transform.localPosition = fallback;
        ArrowFx.Burst(transform.position, 8, sparkColor, 0.1f, 0.3f, 0.22f);
    }

    // ====================== EL BANCO ======================
    //
    // Cada moneda que el Centro TOCA tiene la probabilidad que el jugador
    // eligio de quedar guardada en su banco (ver `EnergyCenterBank`). No es
    // un impuesto sobre todo lo que junta: es sobre lo que el Centro pisa
    // mientras rueda detras de el.
    //
    // ESCANEO PROPIO Y NO EL DEL RODAMIENTO. El de arriba
    // (`rollImpactBuffer`) solo corre mientras el Centro va rapido por un
    // dagazo, que es cuando reparte danio. El banco tiene que funcionar
    // tambien cuando lo arrastra el lazo o cuando va despacio: lo que importa
    // es que lo haya tocado, no a que velocidad.

    /// <summary>Cada cuanto busca monedas debajo. Tres veces por segundo: una
    /// moneda no se mueve sola y el Centro no es rapido, asi que preguntarlo
    /// por cuadro seria gastar sesenta busquedas para el mismo resultado.</summary>
    private const float BankScanInterval = 0.33f;

    private float nextBankScanAt;
    private static readonly Collider2D[] bankBuffer = new Collider2D[12];

    private void TickBank()
    {
        if (isDead || EnergyCenterBank.AbsorbPercent <= 0) return;
        if (Time.time < nextBankScanAt) return;

        nextBankScanAt = Time.time + BankScanInterval;

        int count = Physics2D.OverlapCircleNonAlloc(transform.position,
            collisionRadius, bankBuffer);

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = bankBuffer[i];
            bankBuffer[i] = null;
            if (hit == null) continue;

            CoinPickup coin = hit.GetComponentInParent<CoinPickup>();
            if (coin == null || !coin.isActiveAndEnabled) continue;

            // Lo que esta adentro de un slime no esta en el piso.
            if (coin.transform.parent != null) continue;

            if (!EnergyCenterBank.TryAbsorb(coin)) continue;

            // SE VE QUE SE LA GUARDO. Sin destello, al jugador le desaparece
            // una moneda del piso sin explicacion y lo que aprende es que el
            // Centro se las come, no que las esta guardando.
            ArrowFx.Burst(coin.transform.position, 12,
                new Color(0.55f, 0.85f, 1f), 0.11f, 0.4f, 0.28f);

            Destroy(coin.gameObject);
        }
    }

    private bool TryStartHoleFall()
    {
        if (holesTilemap == null || RespawnImmunity.IsActiveFor(health)) return false;

        // ====================== LEVITANDO NO SE CAE, Y PUNTO ======================
        //
        // Es lo que se compra. Sin esto, la Levitación solo cambiaba cómo se
        // MUEVE el Centro (flotar en vez de rodar) pero seguía tragándoselo el
        // primer pozo — o sea que la compra que existe justamente para quitar
        // el riesgo de perderlo en un agujero no lo quitaba.
        //
        // Va arriba del todo y no mezclado con el apoyo: flotar no es tener
        // más margen, es no necesitar piso.
        if (!RollsOnTheFloor) return false;

        // ====================== EL ATAQUE PASA POR ENCIMA DEL POZO ======================
        //
        // TODO EL ATAQUE, ida y vuelta. Antes era solo la ida rápida
        // (`InFastYoYoImpulse`), y el agujero estaba en el medio: en el punto
        // de retorno el yoyo llega a velocidad CERO por un instante —ya no va
        // y todavía no vuelve— y justo ahí se lo tragaba el pozo. Desde la
        // silla del jugador eso es el yoyo cayéndose solo en mitad de su
        // propio ataque.
        //
        // Sigue sin valer para "tener el lazo puesto": fuera del ataque el
        // Centro se cae como siempre, que es la restricción que importa. Lo
        // que cambia es que el ataque se considera entero.
        //
        // Lo que queda del otro lado lo resuelve `RescueFromHoleAfterImpulse`:
        // frenar sobre el pozo no puede dejarlo cayendo un cuadro después.
        if (yoYoActive) return false;

        Vector3Int cell = holesTilemap.WorldToCell(restPosition);
        if (!HoleFall.TryResolve(holesTilemap, cell, out holeFallImpact, out holeFallIntoLava)) return false;

        // Y ADEMAS TIENE QUE HABER PERDIDO EL APOYO DE VERDAD.
        //
        // La linea de arriba sola era toda la decision: con el punto central
        // sobre una celda de hueco, al pozo. Sin tamaño no hay tolerancia, asi
        // que rozar la esquina de un hueco con tres cuartos del cuerpo sobre
        // piso firme bastaba para desaparecer — y eso no se lee como caerse,
        // se lee como chocar con algo invisible.
        //
        // `HoleSupport` mide cuanta huella tiene piso debajo y decide con eso.
        // Va DESPUES del `TryResolve` y no antes por dos motivos: el primero es
        // barato (una sola consulta al tilemap) y descarta el 99% de los
        // cuadros, mientras que este mira 21 puntos; y el segundo es que
        // `TryResolve` ademas necesita que la celda central SEA un hueco para
        // saber a que pozo lo manda.
        if (!HoleSupport.LostSupport(restPosition, collisionRadius, HoleProbe)) return false;

        // El gato comparte su rescate con el Centro solo si sigue libre y el
        // Lazo continúa unido en este instante. Se busca una loseta segura
        // centrada antes de consumir el rescate, para no salvarlo en el borde
        // del mismo hueco.
        TrappedCat escort = LuckyCatBuff.Active ? TrappedCat.ActiveEscort : null;
        if (escort != null && StaticPullAbility.IsConnectedTo(this))
        {
            Vector3 safeLocal = FindCenteredSafeRespawn(transform.position);
            Vector3 safeWorld = transform.parent != null
                ? transform.parent.TransformPoint(safeLocal)
                : safeLocal;

            if (IsSafeSpot(safeWorld) && escort.TryHoleRescueEnergyCenter(safeWorld))
            {
                StopCenterMotion();
                restPosition = safeLocal;
                transform.localPosition = safeLocal;
                RememberSafeRest();
                ArrowFx.Burst(safeWorld, 24, new Color(0.2f, 0.78f, 1f), 0.16f, 0.42f, 0.48f);
                ArrowFx.Burst(safeWorld, 12, Color.white, 0.10f, 0.28f, 0.24f);
                return false;
            }
        }

        ReportedHoleFall = true;
        ReportedHoleFallCell = cell;

        // ¿ES LA BAJADA? Se decide ACA, con la celda en la mano, y no al final
        // de la caida: cuando la animacion termina, `restPosition` ya es el
        // fondo del pozo y preguntar por esa celda daria cualquier cosa.
        holeFallIsTheWayDown = TutorialHoleSite.IsTheWayDown(cell);

        isFallingIntoHole = true;
        holeFallTimer = 0f;
        holeFallStart = restPosition;
        holeFallDuration = holeFallIntoLava ? lavaHoleFallDuration : voidHoleFallDuration;

        // Se corta todo el movimiento, no solo el temporizador. En modo canica
        // el impulso usa `knockbackSpeed` y no consulta ese reloj; conservarlo
        // hacía que el Centro reapareciera y rodara otra vez hacia la misma lava.
        StopCenterMotion();

        ArrowFx.Burst(restPosition, 12,
            holeFallIntoLava ? new Color(0.9f, 0.4f, 0.08f) : sparkColor, 0.12f, 0.35f, 0.3f);

        return true;
    }

    /// <summary>La caída del Centro: se hunde hacia el punto de impacto
    /// girando y achicándose, con la sombra apagándose debajo.
    ///
    /// Es la MISMA forma que la caída del jugador (ver `HoleFallHazard`) y a
    /// propósito: las dos cosas se pierden por el mismo agujero, así que tienen
    /// que desaparecer igual. Lo único que cambia es que el Centro flota, así
    /// que lo que se hunde es su posición de reposo y no un cuerpo parado.</summary>
    private void UpdateHoleFall()
    {
        if (RespawnImmunity.IsActiveFor(health))
        {
            CancelHoleFall();
            return;
        }

        holeFallTimer += Time.deltaTime;

        float frac = Mathf.Clamp01(holeFallTimer / holeFallDuration);

        // La bajada usa ease-out (arranca rápida y se asienta) y el giro y el
        // achique usan ease-in (aceleran): mismo reparto que la caída del
        // jugador, y por el mismo motivo — con las dos cosas acelerando, todo
        // el recorrido quedaba comprimido al final y parecía que flotaba.
        float positionEased = 1f - (1f - frac) * (1f - frac);
        restPosition = Vector3.Lerp(holeFallStart, holeFallImpact, positionEased);
        transform.localPosition = restPosition;

        float sinkEased = frac * frac;

        if (visual != null)
        {
            visual.Rotate(0f, 0f, holeFallSpinSpeed * (1f + sinkEased * 2f) * Time.deltaTime);

            float minScale = holeFallIntoLava ? lavaHoleMinScale : voidHoleMinScale;
            visual.localScale = Vector3.one * coreVisualScale * Mathf.Lerp(1f, minScale, sinkEased);
        }

        // La sombra se apaga antes que el planeta: ya no hay piso abajo que la
        // reciba, y una sombra siguiendo a algo que se está cayendo adentro de
        // un agujero se lee como un error.
        if (shadowRenderer != null)
        {
            Color color = shadowColor;
            color.a = shadowColor.a * (1f - positionEased);
            shadowRenderer.color = color;
        }

        if (holeFallTimer < holeFallDuration) return;

        HoleFall.SpawnImpact(holeFallImpact, holeFallIntoLava);

        // ====================== POR LA BAJADA NO SE MUERE ======================
        //
        // Reporte: "en tutorial cuando player empuja al centro por el hueco
        // para pasar al nivel 1 (...) el pulso detecta como si murio por caida
        // de hueco, pero en este caso en particular no deberia; el centro lo
        // espera abajo vivo y con pulso animado".
        //
        // Y tenia toda la razon de ser un reporte: ese empujon es EL EJERCICIO
        // FINAL del tutorial, el gato te felicita ("ya esta abajo
        // esperandote")... y al mismo tiempo el HUD contaba que lo acababas de
        // perder, con el planeta del pulso reventando en pedazos. Dos lecturas
        // opuestas del mismo acierto.
        if (holeFallIsTheWayDown)
        {
            WaitBelowForNextFloor();
            return;
        }

        // La inmunidad de respawn se comprobó antes de avanzar la caída.
        // Una caída válida termina aunque haya otra defensa temporal activa.
        if (health != null) health.Kill(HoleFallSourceName, true);
        if (health == null || health.CurrentHealth > 0) CancelHoleFall();
    }

    /// <summary>Si el pozo al que esta cayendo es la bajada al piso siguiente.
    /// Lo contesta `TutorialHoleSite` y se guarda al empezar la caida.</summary>
    private bool holeFallIsTheWayDown;

    /// <summary>Si ya bajo por delante del jugador. No esta muerto: no esta
    /// AQUI.</summary>
    private bool wentDownAhead;

    /// <summary>Se adelanta al piso de abajo: se termina de hundir y deja de
    /// estar en este nivel, pero SIN MORIRSE.
    ///
    /// ====================== QUE SE APAGA Y QUE NO ======================
    ///
    /// La vida NO se toca, y es todo el punto: el pulso del HUD se anima
    /// mientras el Centro tenga vida (`TopHud` se lo empuja a `EarthPulseMini`
    /// cada cuadro), asi que dejarla quieta es exactamente "lo espera abajo
    /// vivo y con pulso animado".
    ///
    /// Lo que si se apaga es todo lo que lo ata a ESTE piso: el cuerpo —que ya
    /// se hundio girando—, los colliders y el registro de objetivo, para que
    /// nada lo pueda empujar, golpear ni enlazar dentro del pozo; y la cuerda,
    /// que colgando de un pozo vacio se lee como un error.
    ///
    /// Y `IsAlive` pasa a decir que no. Suena contradictorio al lado de la vida
    /// intacta, pero es lo correcto: todo el que pregunta eso —el campo de
    /// ralentizacion, la esquiva, los libros, los goblins aliados— esta
    /// preguntando "¿lo tengo aca para trabajar con el?", y la respuesta es
    /// que no, se adelanto.</summary>
    private void WaitBelowForNextFloor()
    {
        wentDownAhead = true;
        isFallingIntoHole = false;

        FinishYoYo(true);
        HideBodyForDeath();

        Collider2D[] bodies = GetComponentsInChildren<Collider2D>(true);
        for (int i = 0; i < bodies.Length; i++)
        {
            if (bodies[i] != null) bodies[i].enabled = false;
        }

        Targetable targetable = GetComponent<Targetable>();
        if (targetable != null) targetable.enabled = false;
    }

    /// <summary>Deshace una caída que no terminó en muerte y devuelve al
    /// Centro a un lugar donde se pueda estar.
    ///
    /// Es lo mismo que hace la vuelta a la vida (ver `HandleHealthChanged`) y
    /// por eso usa sus mismas piezas: el último reposo seguro que anota
    /// `RememberSafeRest`, `IsSafeSpot` para comprobar que siga siéndolo, y
    /// `FindCenteredSafeRespawn` como rescate cuando no hay ninguno. Lo que
    /// NO se puede hacer es dejarlo donde terminó la caída: eso es el fondo
    /// del pozo, y `TryStartHoleFall` lo volvería a tirar en el cuadro
    /// siguiente.</summary>
    private void CancelHoleFall()
    {
        isFallingIntoHole = false;
        holeFallTimer = 0f;
        StopCenterMotion();

        if (visual != null) visual.localScale = Vector3.one * coreVisualScale;
        if (shadowRenderer != null) shadowRenderer.color = shadowColor;

        Vector3 lastSafeWorld = hasSafeRest && transform.parent != null
            ? transform.parent.TransformPoint(lastSafeRest)
            : lastSafeRest;

        Vector3 safeLocal = hasSafeRest && IsSafeSpot(lastSafeWorld)
            ? lastSafeRest
            : FindCenteredSafeRespawn(transform.position);

        restPosition = safeLocal;
        transform.localPosition = safeLocal;
    }

    /// <summary>Al rodar, amortigua solo la componente que choca y conserva
    /// la tangencial, igual que el material físico del minijuego; el rozamiento
    /// del piso detiene el impulso. Al levitar, conserva la frenada temporal
    /// existente, reduciendo velocidad y tiempo juntos para que la curva siga
    /// siendo continua.</summary>
    private void Bounce(bool flipX, bool flipY)
    {
        if (RollsOnTheFloor)
        {
            // Como en el minijuego, el choque solo reduce la velocidad normal
            // a la pared; la componente tangencial se conserva. El rozamiento
            // del juego principal sigue frenando el rodamiento después.
            Vector2 velocity = knockbackDirection * knockbackSpeed;
            if (flipX) velocity.x = -velocity.x * rollBounceRestitution;
            if (flipY) velocity.y = -velocity.y * rollBounceRestitution;

            knockbackSpeed = velocity.magnitude;
            knockbackDirection = knockbackSpeed > 0.0001f
                ? velocity / knockbackSpeed
                : Vector2.zero;

            // Sin este umbral, una canica rebotando en un rincón no termina
            // de detenerse nunca.
            if (knockbackSpeed < rollStopSpeed) knockbackSpeed = 0f;
        }
        else
        {
            if (flipX) knockbackDirection.x = -knockbackDirection.x;
            if (flipY) knockbackDirection.y = -knockbackDirection.y;

            float keep = 1f - bounceEnergyLoss;
            knockbackSpeed *= keep;
            knockbackTimer *= keep;
            knockbackDuration *= keep;
        }

        // Se achata contra la pared como un globo: si rebotó contra una
        // pared vertical se angosta a lo ancho, y al revés.
        bounceSquashTimer = bounceSquashDuration;
        bounceSquashIsHorizontal = flipX;

        ArrowFx.Burst(restPosition, bounceSparkCount, sparkColor, sparkSize * 1.4f, sparkLifetime, 0.18f);

        if (knockbackSpeed < minBounceSpeed) knockbackTimer = 0f;
    }

    /// <summary>No alcanza con mirar el punto central: el Centro tiene un
    /// tamaño real (Collision Radius), así que se chequea TAMBIÉN un punto
    /// un poco más allá en la dirección hacia la que se mueve — si no, el
    /// centro podía seguir estando técnicamente en una celda caminable
    /// mientras el CONTORNO ya se metía adentro de la pared de al lado.</summary>
    /// <summary>Si el Centro puede avanzar hasta ahí volando. Mira
    /// `solidTilemaps` y NO `obstacleTilemaps`: contra una pared rebota, pero
    /// un hueco no lo frena — se mete adentro y se cae (ver
    /// `TryStartHoleFall`).</summary>
    /// <summary>Lo corre un poquito en esa direccion, si de ese lado hay lugar.
    ///
    /// LA USA `StaticPullAbility` PARA ARRASTRARLO, y mueve el ANCLA
    /// (`restPosition`) y no el transform a proposito: el transform lo escribe
    /// el flote en cada cuadro, asi que escribirlo desde afuera seria discutirle
    /// la posicion al flote sesenta veces por segundo y el Centro saldria
    /// temblando. Moviendo el ancla, el flote sigue haciendo lo suyo alrededor
    /// de un punto que ahora se desplaza — que se ve exactamente como un
    /// planeta pesado siendo arrastrado.
    ///
    /// Y SE PREGUNTA POR CADA EJE POR SEPARADO cuando el paso entero no entra.
    /// Sin eso, un Centro arrastrado en diagonal contra una pared se clava: el
    /// paso completo choca, y aunque uno de los dos ejes estuviera libre nadie
    /// lo probaba. Resolviendolo por eje, resbala a lo largo de la pared en vez
    /// de quedarse pegado — que es lo que el jugador espera de algo que esta
    /// tirando de el.</summary>
    /// <summary>True si el Centro puede quedarse parado ahi: PISO DE VERDAD,
    /// libre de peligro.
    ///
    /// Es la pregunta que separa una esquiva de un suicidio. El Centro no
    /// esquiva para sobrevivir un golpe: esquiva para seguir existiendo, y
    /// perderlo mata al jugador (ver `EnergyCenterGuard`). Un salto que lo deja
    /// adentro de un hueco, sobre unos pinchos o en un charco de lava le
    /// resuelve al goblin lo que el goblin estaba intentando hacer.
    ///
    /// SE MIDE EL CONTORNO, NO EL PUNTO. El Centro es un disco de
    /// `collisionRadius`, y un destino donde entra el centro pero no el cuerpo
    /// lo deja medio metido en la pared. Mismo criterio que usa la embestida
    /// del jefe (ver `GoblinChargeAttack.IsBodyClear`).
    ///
    /// Lo SOLIDO se pregunta sobre todo el contorno; lo PELIGROSO, sobre la
    /// celda donde se va a apoyar y sus cuatro vecinas a la distancia del
    /// cuerpo. La diferencia no es capricho: media rueda apoyada en una pared
    /// se ve rota, pero exigir que no haya ni un pincho tocando el borde del
    /// disco dejaria al Centro sin ningun destino valido en cualquier sala
    /// medianamente armada, y una esquiva que nunca encuentra a donde ir es
    /// igual de inutil que no tenerla.</summary>
    public bool IsSafeSpot(Vector2 point)
    {
        // `obstacleTilemaps` y no `solidTilemaps`: la diferencia entre los dos
        // es justamente el tilemap de HUECOS. El empujon de la daga si puede
        // mandar al Centro a un agujero —es su riesgo, y es del jugador— pero
        // la esquiva jamas puede elegirlo sola.
        if (!GridPathfinder.IsWalkableWorld(point, obstacleTilemaps)) return false;

        float r = collisionRadius;
        float d = r * 0.70710678f;

        if (!GridPathfinder.IsWalkableWorld(point + new Vector2(r, 0f), obstacleTilemaps)) return false;
        if (!GridPathfinder.IsWalkableWorld(point + new Vector2(-r, 0f), obstacleTilemaps)) return false;
        if (!GridPathfinder.IsWalkableWorld(point + new Vector2(0f, r), obstacleTilemaps)) return false;
        if (!GridPathfinder.IsWalkableWorld(point + new Vector2(0f, -r), obstacleTilemaps)) return false;
        if (!GridPathfinder.IsWalkableWorld(point + new Vector2(d, d), obstacleTilemaps)) return false;
        if (!GridPathfinder.IsWalkableWorld(point + new Vector2(d, -d), obstacleTilemaps)) return false;
        if (!GridPathfinder.IsWalkableWorld(point + new Vector2(-d, d), obstacleTilemaps)) return false;
        if (!GridPathfinder.IsWalkableWorld(point + new Vector2(-d, -d), obstacleTilemaps)) return false;

        return IsHazardFree(point)
            && IsHazardFree(point + new Vector2(r, 0f))
            && IsHazardFree(point + new Vector2(-r, 0f))
            && IsHazardFree(point + new Vector2(0f, r))
            && IsHazardFree(point + new Vector2(0f, -r));
    }

    /// <summary>Las tres cosas que no bloquean el paso pero igual lastiman:
    /// trampas de Pinchos (`HazardGrid`), lava y fuego de la Tormenta.</summary>
    private bool IsHazardFree(Vector2 point)
    {
        if (GridPathfinder.IsHazardousWorld(point, obstacleTilemaps)) return false;
        if (LavaPit.IsLava(LavaTerrain.ToCell(point))) return false;
        if (FirePatch.BurnsAt(point)) return false;

        return true;
    }

    /// <summary>True si el Centro puede recorrer ENTERO el camino hasta
    /// "destination" sin pasar por encima de nada malo.
    ///
    /// Chequear solo el destino no alcanza: un salto de dos celdas que aterriza
    /// en piso bueno pero cruza un hueco por el medio es un salto que, mirado,
    /// pasa flotando por arriba de un agujero. Se muestrea mas fino que el
    /// cuerpo del Centro, asi que no hay forma de que algo se cuele entre dos
    /// muestras.</summary>
    public bool IsPathSafe(Vector2 direction, float distance)
    {
        if (direction.sqrMagnitude < 0.0001f || distance <= 0f) return false;

        Vector2 dir = direction.normalized;
        const float sampleStep = 0.25f;
        int steps = Mathf.Max(1, Mathf.CeilToInt(distance / sampleStep));

        for (int i = 1; i <= steps; i++)
        {
            float travelled = Mathf.Min(distance, sampleStep * i);
            if (!IsSafeSpot((Vector2)restPosition + dir * travelled)) return false;
        }

        return true;
    }

    /// <summary>Arranca el salto. Devuelve false —y no hace nada— si el camino
    /// no da, asi la habilidad no gasta su espera en una esquiva que no
    /// ocurrio.</summary>
    public bool TryStartDodge(Vector2 direction, float distance)
    {
        if (isDead || isFallingIntoHole || isDodging) return false;

        // EL EMPUJON MANUAL LE GANA A LA ESQUIVA AUTOMATICA, siempre. Si el
        // Centro viene volando de un dagazo, el jugador decidio hacia donde va
        // y cuando: meterle encima un salto automatico en otra direccion le
        // arruina la puntería y convierte el movimiento en algo que no se puede
        // predecir ni practicar.
        if (knockbackTimer > 0f) return false;

        if (!IsPathSafe(direction, distance)) return false;

        isDodging = true;
        dodgeDirection = direction.normalized;
        dodgeRemaining = distance;

        ArrowFx.Burst(restPosition, 10, dodgeTrailColor, 0.09f, 0.28f, 0.3f);
        return true;
    }

    private void UpdateDodge()
    {
        if (!isDodging) return;

        // Si algo lo empujo en el medio (un dagazo, una explosion, el golpe de
        // un goblin), ese empujon manda: el salto se corta aca.
        if (knockbackTimer > 0f)
        {
            isDodging = false;
            return;
        }

        float step = Mathf.Min(dodgeRemaining, dodgeSpeed * Time.deltaTime);
        Vector2 target = (Vector2)restPosition + dodgeDirection * step;

        // Segundo chequeo, en movimiento: el camino se valido al salir, pero el
        // mundo cambia mientras se esta en el aire (una llama nueva, un goblin
        // soltando una trampa). Frenar antes es siempre mejor que aterrizar mal.
        if (!IsSafeSpot(target))
        {
            isDodging = false;
            return;
        }

        restPosition = new Vector3(target.x, target.y, restPosition.z);
        SpawnFlightTrail(dodgeSpeed);

        dodgeRemaining -= step;

        // Llego: vuelve solo a flotar, vagabundear y dejarse llevar por Energia
        // Estatica, sin ningun estado que haya que desarmar a mano.
        if (dodgeRemaining <= 0.0001f)
        {
            isDodging = false;
            ArrowFx.Burst(restPosition, 8, dodgeTrailColor, 0.07f, 0.25f, 0.25f);
        }
    }

    public void DriftToward(Vector2 direction, float distance)
    {
        if (isDead || isFallingIntoHole || bookReadingLocked || distance <= 0f) return;

        // ENERGIA ESTATICA SE APARTA MIENTRAS DURA EL SALTO, y vuelve sola
        // apenas termina. No hace falta guardar ni restaurar nada: la habilidad
        // vuelve a decidir a quien tira y hacia donde en CADA cuadro (ver
        // `StaticPullAbility`), asi que el Centro retoma el seguimiento del
        // jugador en el primer cuadro despues de aterrizar, desde donde
        // aterrizo. Sin esto, el tiron del jugador le curvaria la linea del
        // salto y la esquiva terminaria a mitad de camino de otro lado.
        if (isDodging) return;

        if (direction.sqrMagnitude < 0.0001f) return;

        Vector2 step = direction.normalized * distance;
        Vector3 full = restPosition + (Vector3)step;

        if (CanDriftStep(full, step))
        {
            restPosition = full;
            return;
        }

        Vector3 onlyX = restPosition + new Vector3(step.x, 0f, 0f);
        if (Mathf.Abs(step.x) > 0.0001f && CanDriftStep(onlyX, new Vector2(step.x, 0f)))
        {
            restPosition = onlyX;
            return;
        }

        Vector3 onlyY = restPosition + new Vector3(0f, step.y, 0f);
        if (Mathf.Abs(step.y) > 0.0001f && CanDriftStep(onlyY, new Vector2(0f, step.y)))
        {
            restPosition = onlyY;
        }
    }

    /// <summary>Persigue al jugador usando una ruta de grid cuando hay
    /// geometría entre ambos. La atracción conserva su velocidad y movimiento
    /// continuo; el path se recalcula por intervalo, cambio de celda destino o
    /// cuando el siguiente paso deja de ser seguro.</summary>
    /// <summary>Olvida la ruta que traía calculada para seguir al jugador.
    ///
    /// La usa `StaticPullAbility` cuando deja de tirar a mitad de camino (hoy:
    /// mientras el arpón de la Araña se lleva al jugador). El seguimiento es
    /// por posición y no por fuerza, así que frenar no deja inercia — lo único
    /// que sobrevive es esta ruta, y una ruta vieja haría que el Centro diera
    /// un paso hacia donde el jugador estaba antes.</summary>
    public void CancelStaticPull()
    {
        staticPullPath.Clear();
        staticPullWaypoint = 0;
        staticPullTargetCell = new Vector2Int(int.MinValue, int.MinValue);
    }

    /// <summary>A que distancia del jugador descansa el Centro cuando el
    /// Lazo ya lo trajo entero.
    ///
    /// ====================== POR QUE 1.05 Y NO 2.1 ======================
    ///
    /// Reporte: "actualmente queda mucha separacion, mas de una cuadricula, y
    /// es incomodo cuando se usa el yoyo porque el player tiene que moverse
    /// para volverlo a usar".
    ///
    /// Y la cuenta le da la razon. El dagazo busca con
    /// `Physics2D.OverlapCircleAll(jugador, attackRange)` y en la escena
    /// `attackRange` vale 1.1. Como es un SOLAPAMIENTO, el radio del collider
    /// del Centro suma: 0.3 de radio por 1.5 de escala del prefab son 0.45.
    /// O sea que el dagazo alcanza hasta 1.55 entre centros — y el Centro
    /// descansaba a 2.1. Nunca lo alcanzaba sin caminar.
    ///
    /// Por abajo el limite son los dibujos: el del jugador ocupa 13 pixeles
    /// de ancho de su cuadro de 32 (medido del PNG, no estimado del cuadro),
    /// o sea 0.81 de mundo con escala 2, y el del Centro 0.48. Por debajo de
    /// 0.65 los dos sprites se montan y el Centro deja de leerse como un
    /// objeto aparte.
    ///
    /// Entre 0.65 y 1.55, entonces. 1.05 es una losa justa —"la siguiente
    /// cuadricula cercana al player", como pide el reporte—, deja medio metro
    /// de margen para el dagazo y 0.4 contra los dibujos. El barrido completo
    /// esta en `Tools/sim_centro_pegado.py`.
    ///
    /// ES UNA SOLA CONSTANTE PARA LAS DOS CUENTAS, el corte de "ya llegue" y
    /// el punto al que apunta. Antes eran dos 2.1 escritos a mano: separarlos
    /// haria que el Centro se frene a una distancia y camine hacia otra, o
    /// sea que tiemble para siempre.</summary>
    private const float StaticPullRestDistance = 1.05f;

    /// <summary>Hasta dónde se considera que el Centro está ENCIMA de quien
    /// dispara, y por lo tanto las flechas le pasan por arriba.
    ///
    /// Pedido: "si el centro de energía está muy cerca (colisión con player o
    /// sombra) debido al lazo de energía activo o simplemente por cercanía:
    /// las flechas deben ser inmunes al centro (...) pero si el centro está
    /// lejos y player aun dispara a su posición las flechas sí deben
    /// impactar".
    ///
    /// SALE DE LOS DOS NUMEROS QUE YA MANDAN, no de uno nuevo:
    ///
    ///   · `StaticPullRestDistance` — a esta distancia exacta estaciona el
    ///     Lazo al Centro (ver `DriftTowardPlayer`), o sea la causa principal
    ///     de que se cruce en el tiro. Si mañana se acorta la correa, esto la
    ///     sigue solo.
    ///   · `collisionRadius` — el cuerpo del propio Centro. Sin él, un Centro
    ///     estacionado justo en el límite queda medio adentro y medio afuera
    ///     de la regla, y eso parpadea tiro a tiro.
    ///
    /// Es PROPIEDAD y no constante a propósito: así lee el radio serializado
    /// de verdad, el del prefab, en vez de una copia del número.
    ///
    /// Da 1.5: el cuerpo del Centro estacionado llega hasta ahí. Más allá ya
    /// no está "encima" de nadie y la flecha le pega como siempre.</summary>
    public float CloseQuartersRadius => StaticPullRestDistance + collisionRadius;

    public void DriftTowardPlayer(Vector2 playerPosition, float distance)
    {
        if (isDead || isFallingIntoHole || bookReadingLocked || distance <= 0f || isDodging) return;

        Vector2 current = transform.position;
        Vector2 toPlayer = playerPosition - current;
        if (toPlayer.magnitude <= StaticPullRestDistance)
        {
            staticPullPath.Clear();
            staticPullWaypoint = 0;
            return;
        }

        Vector2 desired = playerPosition - toPlayer.normalized * StaticPullRestDistance;
        Vector3Int targetGridCell = wallsTilemap != null
            ? wallsTilemap.WorldToCell(desired)
            : new Vector3Int(Mathf.RoundToInt(desired.x), Mathf.RoundToInt(desired.y), 0);
        Vector2Int targetCell = new Vector2Int(targetGridCell.x, targetGridCell.y);
        staticPullPathRefresh -= Time.deltaTime;

        bool targetChanged = targetCell != staticPullTargetCell;
        if (targetChanged || staticPullPathRefresh <= 0f)
        {
            staticPullPath.Clear();
            staticPullWaypoint = 0;
            staticPullTargetCell = targetCell;
            staticPullPathRefresh = 0.45f;
            List<Vector2> route = GridPathfinder.FindPath(current, desired,
                obstacleTilemaps, avoidHazards: true);
            // El pathfinder devuelve null cuando no existe ruta o agota su
            // presupuesto de búsqueda. En ese caso se conserva una ruta vacía
            // y se vuelve a intentar al vencer el intervalo, sin detener el
            // movimiento del Centro con una excepción.
            if (route != null) staticPullPath.AddRange(route);
            while (staticPullWaypoint < staticPullPath.Count
                && Vector2.Distance(current, staticPullPath[staticPullWaypoint]) < 0.18f)
                staticPullWaypoint++;
        }

        if (staticPullWaypoint >= staticPullPath.Count) return;

        Vector2 waypoint = staticPullPath[staticPullWaypoint];
        Vector2 toWaypoint = waypoint - current;
        if (toWaypoint.sqrMagnitude < 0.0001f)
        {
            staticPullWaypoint++;
            return;
        }

        float step = Mathf.Min(distance, toWaypoint.magnitude);
        Vector2 direction = toWaypoint / toWaypoint.magnitude;
        Vector3 candidate = restPosition + (Vector3)(direction * step);
        if (!CanDriftStep(candidate, direction))
        {
            staticPullPathRefresh = 0f;
            return;
        }

        DriftToward(direction, step);
        if (step >= toWaypoint.magnitude - 0.01f) staticPullWaypoint++;
    }

    /// <summary>Fija el Centro durante la breve aproximación y la lectura.</summary>
    public bool BeginBookReading()
    {
        if (isDead || isVortexSucked || isFallingIntoHole || isDodging || bookReadingLocked) return false;
        bookReadingLocked = true;
        StopCenterMotion();
        return true;
    }

    /// <summary>Lo arrastra DERECHO al libro, atravesando lo que haya.
    ///
    /// ====================== POR QUE EXISTE, ADEMAS DE LA SEGURA ======================
    ///
    /// Pedido: "al tener el lazo prendido, el centro no tiene que estar cerca
    /// en rango al minijuego (...) y el path entre el centro y el minijuego
    /// debe ser ininterrumpido, en una línea recta que parezca que el libro
    /// succiona al centro con efecto imán, directo".
    ///
    /// `MoveForBookReading` no sirve para eso y no es un defecto suyo: ESTA
    /// HECHA para rechazar el paso cuando hay pared o hueco, porque el Centro
    /// llega rodando por el piso y atravesar un muro rodando no se vería como
    /// un imán, se vería como un bug. Lo que cambia con el Lazo prendido es
    /// que el Centro no camina: lo están tirando. Un imán no busca camino.
    ///
    /// El precedente está en el juego: lo que el Vórtice atrapa también "va
    /// en línea recta al núcleo aunque el trayecto cruce una pared".
    ///
    /// Devuelve true cuando ya llegó.</summary>
    public bool PullStraightToBook(Vector2 worldTarget, float maxStep)
    {
        if (!bookReadingLocked || isDead || isVortexSucked || isFallingIntoHole)
            return false;

        Vector2 current = transform.parent != null
            ? (Vector2)transform.parent.TransformPoint(restPosition)
            : (Vector2)restPosition;

        Vector2 delta = worldTarget - current;
        if (delta.sqrMagnitude < 0.0001f) return true;

        Vector2 step = Vector2.ClampMagnitude(delta, Mathf.Max(0.01f, maxStep));
        Vector2 next = current + step;

        restPosition = transform.parent != null
            ? transform.parent.InverseTransformPoint(next)
            : (Vector3)next;
        transform.position = new Vector3(next.x, next.y, transform.position.z);

        return delta.magnitude <= maxStep;
    }

    /// <summary>Mueve el Centro un paso seguro hacia el libro. La llamada
    /// comprueba la pared y el peligro durante toda la trayectoria, no solo el
    /// destino, para no atravesar obstáculos ni huecos.</summary>
    public bool MoveForBookReading(Vector2 worldTarget, float maxStep)
    {
        if (!bookReadingLocked || isDead || isVortexSucked || isFallingIntoHole) return false;

        Vector2 current = transform.parent != null
            ? (Vector2)transform.parent.TransformPoint(restPosition)
            : (Vector2)restPosition;
        Vector2 delta = worldTarget - current;
        if (delta.sqrMagnitude < 0.0001f) return true;

        Vector2 step = Vector2.ClampMagnitude(delta, Mathf.Max(0.01f, maxStep));
        Vector2 next = current + step;
        int samples = Mathf.Max(1, Mathf.CeilToInt(step.magnitude / Mathf.Max(0.05f, collisionRadius * 0.5f)));
        for (int i = 1; i <= samples; i++)
        {
            Vector2 point = Vector2.Lerp(current, next, i / (float)samples);
            if (!IsSafeSpot(point) || IsHoleAt(point)) return false;
            if (RollsOnTheFloor && HoleSupport.LostSupport(point, collisionRadius, HoleProbe))
                return false;
        }

        Vector3 localNext = transform.parent != null
            ? transform.parent.InverseTransformPoint(new Vector3(next.x, next.y, transform.position.z))
            : new Vector3(next.x, next.y, restPosition.z);
        restPosition = new Vector3(localNext.x, localNext.y, restPosition.z);
        transform.localPosition = restPosition;
        return true;
    }

    /// <summary>Reduce gradualmente el dibujo del Centro mientras el libro lo
    /// absorbe. Se mantiene separado del estado de física, de modo que puede
    /// seguir bloqueado en el libro después de cerrar el minijuego.</summary>
    public void SetBookAbsorptionProgress(float progress)
    {
        if (!bookReadingLocked || bookReadingAbsorbed) return;
        bookAbsorptionProgress = Mathf.Clamp01(progress);
    }

    /// <summary>Oculta y protege al Centro una vez que entra al libro. Se
    /// saca de la lista de objetivos y se desactivan sus colliders para que
    /// ningún enemigo o proyectil pueda atacarlo durante el desafío pausado o
    /// en curso.</summary>
    public void AbsorbIntoBook(Object owner)
    {
        if (isDead || bookReadingAbsorbed) return;

        bookReadingAbsorbed = true;
        BookReadingOwner = owner;
        bookAbsorptionProgress = 1f;

        absorbedRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        absorbedRendererStates = new bool[absorbedRenderers.Length];
        for (int i = 0; i < absorbedRenderers.Length; i++)
        {
            if (absorbedRenderers[i] == null) continue;
            absorbedRendererStates[i] = absorbedRenderers[i].enabled;
            absorbedRenderers[i].enabled = false;
        }
        if (shadowRenderer != null) shadowRenderer.enabled = false;

        absorbedColliders = GetComponentsInChildren<Collider2D>(true);
        absorbedColliderStates = new bool[absorbedColliders.Length];
        for (int i = 0; i < absorbedColliders.Length; i++)
        {
            if (absorbedColliders[i] == null) continue;
            absorbedColliderStates[i] = absorbedColliders[i].enabled;
            absorbedColliders[i].enabled = false;
        }

        absorbedTargetable = GetComponent<Targetable>();
        if (absorbedTargetable != null)
        {
            absorbedTargetableWasEnabled = absorbedTargetable.enabled;
            absorbedTargetable.enabled = false;
        }
    }

    /// <summary>Devuelve el Centro desde el libro al mismo lugar de la pelea y
    /// restaura exactamente sus renderers, colliders y registro de objetivo.</summary>
    public void ReleaseFromBookAbsorption()
    {
        if (!bookReadingAbsorbed) return;

        bookReadingAbsorbed = false;
        BookReadingOwner = null;
        bookAbsorptionProgress = 0f;

        // ====================== MUERTO NO SE TIRA LO GUARDADO ======================
        //
        // Reporte: "un bug al morir con el centro de energía dentro de un
        // minijuego dejó al centro invisible: respawneo player al morir y el
        // centro quedó invisible, todo igual pero invisible".
        //
        // Acá estaba. Devolver los dibujos estaba detrás de `!isDead` —y con
        // razón, un Centro muerto no tiene que reaparecer de golpe— pero las
        // tres líneas de abajo BORRABAN lo guardado igual, estuviera muerto o
        // no. Así que al revivir no quedaba nada que restaurar: sus
        // `SpriteRenderer` seguían apagados uno por uno y nadie sabía ya cuál
        // estaba prendido antes.
        //
        // Y revivir no lo arreglaba por su cuenta: `HandleHealthChanged`
        // vuelve a activar los OBJETOS (`visual` y `shadow`), que es otra
        // cosa — un `SpriteRenderer` apagado dentro de un objeto activo sigue
        // sin dibujarse. De ahí "todo igual pero invisible".
        //
        // Ahora lo guardado sobrevive a la muerte y se aplica al revivir (ver
        // `RestoreAbsorbedVisuals`).
        if (isDead) return;

        RestoreAbsorbedVisuals();
    }

    /// <summary>Devuelve los dibujos, los colliders y el blanco a como
    /// estaban antes de que el libro se lo tragara, y suelta lo guardado.
    ///
    /// Se llama al soltarlo del libro, y también al revivir: si murió estando
    /// adentro, la devolución quedó pendiente desde entonces.</summary>
    private void RestoreAbsorbedVisuals()
    {
        if (absorbedRenderers != null)
        {
            for (int i = 0; i < absorbedRenderers.Length; i++)
            {
                if (absorbedRenderers[i] != null)
                    absorbedRenderers[i].enabled = absorbedRendererStates[i];
            }
        }

        if (absorbedColliders != null)
        {
            for (int i = 0; i < absorbedColliders.Length; i++)
            {
                if (absorbedColliders[i] != null)
                    absorbedColliders[i].enabled = absorbedColliderStates[i];
            }
        }

        if (absorbedTargetable != null)
            absorbedTargetable.enabled = absorbedTargetableWasEnabled;

        absorbedRenderers = null;
        absorbedRendererStates = null;
        absorbedColliders = null;
        absorbedColliderStates = null;
        absorbedTargetable = null;
    }

    public void EndBookReading()
    {
        ReleaseFromBookAbsorption();

        // ====================== EL ENCOGIMIENTO SE DESHACE AQUI TAMBIEN ======================
        //
        // `ReleaseFromBookAbsorption` lo devuelve a cero, pero corta al toque
        // si el Centro no llego a estar absorbido — y hay un camino en que el
        // Centro queda a medio encoger SIN haber entrado: el viaje del Lazo
        // hacia el libro (`PullStraightToBook`), que lo va achicando mientras
        // viaja. Si ese viaje se aborta a mitad —el jugador se aleja, se abre
        // un panel— el Centro se quedaba chiquito para el resto de la
        // partida.
        bookAbsorptionProgress = 0f;

        bookReadingLocked = false;
        if (!isDead && !isFallingIntoHole) StopCenterMotion();
    }

    /// <summary>La atracción automática no debe tirar de una canica sobre
    /// huecos ni lava. Los empujones manuales siguen usando `CanStep` y pueden
    /// llevarla a un hueco intencionalmente; este chequeo solo protege el
    /// movimiento autónomo del imán.</summary>
    private bool CanDriftStep(Vector3 target, Vector2 direction)
    {
        if (!CanStep(target, direction)) return false;

        if (!RollsOnTheFloor) return true;

        Vector2 point = target;
        // El imán no manda al Centro a una celda de hueco/lava ni lo deja con
        // tan poco apoyo que el chequeo de caída lo hunda al cuadro siguiente.
        return !IsHoleAt(point) && !HoleSupport.LostSupport(point, collisionRadius, HoleProbe);
    }

    private bool CanStep(Vector3 target, Vector2 direction)
    {
        if (!GridPathfinder.IsWalkableWorld(target, solidTilemaps)) return false;
        if (direction.sqrMagnitude < 0.0001f) return true;

        return GridPathfinder.IsWalkableWorld((Vector2)target + direction.normalized * collisionRadius, solidTilemaps);
    }

    /// <summary>Rastro de chispas mientras vuela, cada vez más ralo a medida
    /// que frena — es lo que hace que el globazo se LEA como velocidad y no
    /// como un teletransporte, porque en los primeros cuadros el planeta se
    /// mueve más que su propio ancho por frame.</summary>
    private void SpawnFlightTrail(float speed)
    {
        if (Random.value > Mathf.Clamp01(speed / trailFullSpeed)) return;

        ArrowFx.Burst(restPosition, 1, sparkColor, sparkSize, sparkLifetime * 0.8f, 0.06f);
    }

    private Vector3 ApplyBounceSquash(Vector3 scale)
    {
        if (bounceSquashTimer <= 0f) return scale;

        bounceSquashTimer = Mathf.Max(0f, bounceSquashTimer - Time.deltaTime);

        float amount = bounceSquashAmount * (bounceSquashTimer / bounceSquashDuration);
        if (bounceSquashIsHorizontal)
        {
            scale.x *= 1f - amount;
            scale.y *= 1f + amount;
        }
        else
        {
            scale.x *= 1f + amount;
            scale.y *= 1f - amount;
        }

        return scale;
    }

    /// <summary>La sombra se queda a ras del piso: se le resta el MISMO
    /// `floatY` que el planeta acaba de sumar, así el planeta sube y baja
    /// pero ella no se mueve de su altura. Esa distancia que se abre y se
    /// cierra entre los dos es toda la ilusión; el achicarse y aclararse
    /// cuando el planeta está arriba (y lo contrario cuando baja) es lo que
    /// termina de venderla.</summary>
    /// <summary>El vagabundeo caótico del núcleo visual (ver el Header
    /// "Vagabundeo caótico" en los campos) — nunca mueve el transform RAÍZ
    /// para esto (ese solo sube y baja con floatY, igual que antes), así que
    /// es puramente cosmético y no empuja el collider ni interfiere con el
    /// empujón/repulsión de pared.
    ///
    /// Usa ruido Perlin (no seno puro) a propósito: dos senos sumados
    /// igual terminan repitiéndose en un patrón reconocible tarde o
    /// temprano, y se notaría "mecánico". Perlin da una curva suave que en
    /// la práctica nunca se repite — justo lo que pidió el usuario:
    /// "movimientos caóticos hacia todas direcciones pero siempre
    /// manteniéndose en donde mismo", caótico pero sin saltos ni temblor,
    /// porque Perlin es continuo.
    ///
    /// Devuelve el offset en unidades LOCALES del núcleo — `UpdateShadow`
    /// sigue el movimiento completo al rodar y una fracción (`shadowDriftFollow`)
    /// al levitar.</summary>
    private Vector2 UpdateChaoticDrift()
    {
        float t = Time.time * chaoticDriftSpeed;

        // Perlin devuelve [0, 1]; se remapea a [-1, 1] para poder vagabundear
        // hacia cualquier lado, no solo hacia valores positivos.
        float nx = Mathf.PerlinNoise(driftSeedX + t, 0f) * 2f - 1f;
        float ny = Mathf.PerlinNoise(0f, driftSeedY + t) * 2f - 1f;

        return new Vector2(nx, ny) * chaoticDriftRadius;
    }

    private void UpdateShadow(float floatY, Vector2 drift)
    {
        // La absorción ya apagó el SpriteRenderer junto con el resto del
        // Centro. No recalcular la sombra mientras está dentro del libro:
        // esta rutina vuelve a habilitarla cuando detecta piso.
        if (shadow == null || bookReadingAbsorbed) return;

        // LA SOMBRA SE ARRIMA AL CENTRO EN VEZ DE SUBIRSE A LA PARED.
        //
        // La sombra se proyecta unos píxeles más abajo que el Centro, así que
        // con el Centro pegado a una pared por debajo caía sobre el muro — y
        // una sombra dibujada encima de una pared se lee como un manchón
        // pegado, no como algo proyectado en el piso.
        //
        // EL INTENTO ANTERIOR ERA APAGARLA, y fallaba por dos motivos. Uno: se
        // probaba UN SOLO PUNTO, el centro de la elipse, y la elipse mide
        // `shadowHeight` de alto — así que su borde de abajo ya estaba pisando
        // el muro cuando el punto del medio todavía leía piso. Dos: aunque
        // hubiera acertado, una sombra que desaparece y reaparece al moverse
        // llama más la atención que la sombra mal puesta.
        //
        // Arrimarla cuenta la verdad: la luz viene de arriba, el Centro está
        // casi tocando la pared, y la sombra se le mete abajo. Es exactamente
        // lo que pasaría de verdad, y el ojo lo lee como perspectiva sin que
        // nadie tenga que explicarlo.
        // ====================== RODANDO, LA SOMBRA VA PEGADA ======================
        //
        // Y ESTE ERA EL BUG. El desplazamiento era siempre 0.7, que es el de
        // algo que flota — y está bien para algo que flota. Pero cuando la
        // Levitación NO está comprada el Centro no flota: rueda por el suelo.
        // Con la sombra igual de lejos, el dibujo seguía contando que estaba en
        // el aire, y lo que se veía era un planeta suspendido con una mancha
        // suelta muy por debajo.
        //
        // Los números, medidos: el planeta mide 0.399 de diámetro en local
        // (0.798 del sprite × coreVisualScale 0.5), o sea que su borde de abajo
        // está en -0.20. La sombra mide 0.13 de alto, así que su borde de
        // arriba queda en -offset + 0.065. Con 0.7 eso da -0.635: un hueco de
        // 0.435 locales entre el planeta y su propia sombra, más de dos veces
        // el radio del planeta.
        //
        // Con 0.27 el borde de la sombra se solapa apenas con la base del
        // sprite. La banda de dibujo deja el Centro delante de la sombra, así
        // que visualmente queda pegada al piso sin tapar la canica.
        //
        // FLOTANDO NO SE TOCA NADA: ahí 0.7 es justamente lo que cuenta la
        // altura, y es el comportamiento que hay que conservar.
        float driftFollow = RollsOnTheFloor ? 1f : shadowDriftFollow;
        Vector2 shadowDrift = new Vector2(drift.x * driftFollow, RollsOnTheFloor ? drift.y : 0f);
        Vector2 groundCheckDrift = RollsOnTheFloor ? shadowDrift : Vector2.zero;

        float targetOffset = RollsOnTheFloor ? shadowRollOffset : shadowYOffset;
        float minOffset = ShadowHalfHeightLocal() + 0.03f;

        while (targetOffset > minOffset && !ShadowFitsAt(targetOffset, groundCheckDrift))
        {
            targetOffset -= ShadowFitStep;
        }

        // ====================== SOBRE UN HUECO, LA SOMBRA SE VA ENCOGIENDO ======================
        //
        // Antes era todo o nada: si el punto de la sombra no daba piso, el
        // dibujo se apagaba entero. Con la Levitación comprada el Centro se
        // puede quedar flotando sobre un pozo, así que ese apagón se ve
        // seguido — y un objeto que pierde su sombra de golpe al cruzar un
        // borde invisible se lee como un error, no como un agujero.
        //
        // Lo que se pidió es esconder solo la PARTE de la sombra que entra en
        // el hueco, "si es viable sin complejidad desproporcionada". Recortar
        // media elipse de verdad pide una máscara; encogerla y apagarla en
        // proporción a cuánto piso le queda debajo cuenta lo mismo y no cuesta
        // nada. Es lo que hace una sombra real al caer en el borde de un pozo:
        // se parte y se pierde.
        //
        // SE REUSA `HoleSupport`, el mismo juez que decide si el Centro se cae
        // (ver `TryStartHoleFall`). No es una casualidad cómoda: son la misma
        // pregunta —cuánto piso hay debajo de esto— y tenerla contestada en dos
        // sitios sería que la sombra diga una cosa y la física otra.
        float ground = HoleSupport.SupportAt(
            (Vector2)restPosition + groundCheckDrift * RootScale() + Vector2.down * (currentShadowOffsetTarget(targetOffset) * RootScale()),
            ShadowHalfWidthWorld(), HoleProbe);

        // SE SUAVIZA, y eso es lo que mata el parpadeo que el encargo pide
        // evitar. El Centro vagabundea todo el tiempo, así que la fracción de
        // piso tiembla unos puntos cuadro a cuadro; sin suavizar, la sombra
        // latiría sola estando quieta.
        shadowGround = shadowGround < 0f
            ? ground
            : Mathf.MoveTowards(shadowGround, ground, ShadowGroundSlideSpeed * Time.deltaTime);

        bool anyFloor = shadowGround > 0.02f;

        if (shadowRenderer.enabled != anyFloor) shadowRenderer.enabled = anyFloor;
        if (!anyFloor) return;

        // SE DESLIZA, NO SALTA. El Centro vagabundea todo el tiempo, así que
        // sin suavizar, la sombra pegaría tirones cada vez que cruza el borde
        // de una celda — y un tirón se ve como un error, mientras que un
        // deslizamiento se ve como la luz cambiando de ángulo.
        currentShadowOffset = currentShadowOffset <= 0f
            ? targetOffset
            : Mathf.MoveTowards(currentShadowOffset, targetOffset, ShadowSlideSpeed * Time.deltaTime);

        float shadowYOffsetNow = currentShadowOffset;

        // La sombra normal copia todo el desplazamiento visual del Centro y
        // queda pegada a su base. Al levitar, conserva la proyección actual:
        // sigue una fracción en X y compensa el ascenso de la raíz.
        shadow.localPosition = new Vector3(shadowDrift.x, shadowDrift.y - shadowYOffsetNow - floatY, shadowDepthOffset);

        float heightFrac = floatAmplitude > 0.0001f ? Mathf.InverseLerp(-floatAmplitude, floatAmplitude, floatY) : 0.5f;
        float response = Mathf.Lerp(1f + shadowFloatResponse, 1f - shadowFloatResponse, heightFrac);

        // Y lo que quede de piso debajo manda sobre el tamaño y la opacidad:
        // media sombra sobre el hueco es media sombra.
        float onGround = Mathf.Clamp01(shadowGround);

        shadow.localScale = new Vector3(
            shadowWidth * response * Mathf.Lerp(0.55f, 1f, onGround),
            shadowHeight * response * Mathf.Lerp(0.55f, 1f, onGround),
            1f);

        Color c = shadowColor;
        c.a = Mathf.Clamp01(shadowColor.a * response * onGround);
        shadowRenderer.color = c;
    }

    private void HandleDied()
    {
        // Marcar primero permite que el escudo compartido valide esta muerte.
        // La conexión se consulta usando el último estado capturado por el
        // Lazo, que sigue disponible aunque la vida del Centro ya sea cero.
        // Todo esto ocurre antes de soltar la cuerda.
        RespawnImmunity.MarkDied(health);
        LassoDeathShield.CenterDied(this, health);

        // `force`: el Centro muerto no conserva cuerda aunque el Lazo siga
        // encendido. Un rayo colgando de un cadaver es el residuo clasico.
        FinishYoYo(true);
        // Igual que el jugador: se anota, no se cobra. El Centro cobra sus tres
        // segundos cuando su vida vuelva a subir de cero y su cuerpo reaparezca
        // (ver `HandleHealthChanged`), que es cuando su reaparicion termina de
        // verdad.
        if (isDead) return;
        isDead = true;

        // Un Centro recién explotado no puede seguir generando electricidad
        // — sin esto, los rayos hacia la puerta quedaban congelados a mitad
        // de animación en vez de apagarse (Update ya no corre más con
        // isDead=true, así que UpdateDoorBoost tampoco). Se destruyen en
        // vez de solo ocultarse: si el Centro revive, UpdateDoorBoost los
        // vuelve a crear solo, según haga falta.
        foreach (DoorLightningBolt bolt in doorBolts)
        {
            if (bolt != null) Destroy(bolt.gameObject);
        }
        doorBolts.Clear();
        isNearDoor = false;

        // NO EXPLOTA SI SE CAYO POR UN HUECO.
        //
        // Caerse ya tiene su propia animacion entera: se hunde girando, se
        // achica hasta perderse y la sombra se apaga debajo (ver
        // `UpdateHoleFall`). Reventar DESPUES de eso es contar dos muertes
        // distintas para el mismo hecho — y encima la explosion sale en la boca
        // del pozo, o sea en un lugar donde el Centro ya no esta.
        //
        // En el tutorial se nota todavia mas, porque ahi tirarlo al hueco es
        // justamente lo que el juego te pide hacer: acertar el ultimo ejercicio
        // terminaba con el Centro reventando como si lo hubieras perdido.
        bool fellDownAHole = health != null && health.LastDamageSourceName == HoleFallSourceName;

        if (fellDownAHole)
        {
            // Cayéndose, el cuerpo ya se hundió girando (`UpdateHoleFall`):
            // se esconde en el acto y no hay nada que presentar.
            HideBodyForDeath();
            return;
        }

        // ====================== LA EXPLOSION ESPERA A LA CAMARA ======================
        //
        // Reporte: "cuando muera centro de energía lejos de player hay que
        // pausar la animación de muerte del centro en el 1er frame, esperar a
        // que la cam enfoque al centro y reanudarla en ese momento, porque a
        // veces cuando está lejos parece que enfoca a nada".
        //
        // Antes las dos cosas arrancaban en el mismo cuadro: la cámara salía
        // a viajar y el Centro reventaba en el acto. Para cuando el viaje
        // terminaba, la explosión ya se había apagado y el cuerpo ya estaba
        // escondido — el enfoque aterrizaba sobre un pedazo de piso vacío.
        //
        // El "primer cuadro pausado" que pide el reporte es literalmente el
        // Centro quieto donde murió: `isDead` ya frenó su `Update`, así que
        // no se mueve ni genera nada, y su dibujo se queda. Cuando la cámara
        // avisa que llegó, el cuerpo desaparece y revienta.
        if (!BeginDeathPresentation())
        {
            // Sin presentación —tutorial, intro, o sin cámara— no hay a qué
            // esperar: pasa todo junto, como antes.
            HideBodyForDeath();
            SpawnExplosion();
        }
    }

    /// <summary>Esconde el cuerpo y su sombra. Es el momento en que el Centro
    /// deja de estar en pantalla; lo llama la presentación cuando la cámara
    /// llegó, o `HandleDied` directo cuando no hay presentación.</summary>
    private void HideBodyForDeath()
    {
        if (visual != null) visual.gameObject.SetActive(false);
        if (shadow != null) shadow.gameObject.SetActive(false);
    }

    /// <summary>Cuánto se espera a la cámara, como máximo.
    ///
    /// HACE FALTA UN TECHO: la cámara se recorta contra los bordes del mapa,
    /// así que hay lugares a los que no puede llegar — y `HasArrived` ya
    /// cubre ese caso mirando si se detuvo, pero si algo más la tiene tomada
    /// (otro foco, una cinemática) podría no detenerse nunca. Pasado el
    /// techo, la muerte sigue sin la sincronía antes que quedarse congelada.
    ///
    /// UN SEGUNDO NO ALCANZABA, y lo encontró el simulador: reproduciendo el
    /// `SmoothDamp` de la cámara con su suavizado de 0.32, cruzar cuarenta
    /// losas tarda 1.03 s. O sea que el techo se habría comido justo el caso
    /// que el reporte describe — el del Centro lejos. 1.4 deja margen hasta
    /// la punta más lejana de un piso (`Tools/sim_muerte_centro_camara.py`).</summary>
    private const float DeathCameraWaitCap = 1.4f;

    /// <summary>Arranca el foco y la presentación. Devuelve false si no hay
    /// presentación que hacer — y entonces el que llama se encarga de la
    /// explosión.</summary>
    private bool BeginDeathPresentation()
    {
        if (deathPresentationRoutine != null) return true;
        if (TutorialLevel.IsActive || LevelIntroSequence.IsPlaying) return false;

        deathPresentationCamera = FindObjectOfType<CameraFollow>();
        if (deathPresentationCamera == null) return false;

        deathPresentationCamera.FocusOn(transform, 0.32f, false);

        // Solicitud con propietario: pausas/menús prevalecen y al terminar
        // solo se retira esta ralentización.
        IsDeathPresentationActive = true;
        GameplayTimeScale.RequestMultiplier(this, 0.7f);
        deathPresentationRoutine = StartCoroutine(DeathPresentationRoutine());
        return true;
    }

    private IEnumerator DeathPresentationRoutine()
    {
        // ---- el primer cuadro, congelado hasta que la camara llegue ----
        //
        // Con tiempo SIN escalar: esta presentación baja el `timeScale` a 0.7
        // y además el jugador puede morir en el mismo instante y abrir su
        // propio menú. Con tiempo escalado, la espera se estiraría o se
        // detendría justo cuando tiene que terminar.
        float waited = 0f;

        while (waited < DeathCameraWaitCap)
        {
            if (deathPresentationCamera == null) break;
            if (deathPresentationCamera.HasArrived) break;

            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        HideBodyForDeath();
        SpawnExplosion();

        // El menú Game Over espera el estallido de monedas; este foco le da
        // tiempo a la cámara de llegar al Centro antes de que se abra.
        yield return new WaitForSecondsRealtime(1.7f);
        EndDeathPresentation();
    }

    private void EndDeathPresentation()
    {
        if (deathPresentationRoutine != null)
        {
            StopCoroutine(deathPresentationRoutine);
            deathPresentationRoutine = null;
        }

        if (deathPresentationCamera != null)
        {
            deathPresentationCamera.ReleaseFocus();
            deathPresentationCamera = null;
        }

        GameplayTimeScale.Release(this);
        IsDeathPresentationActive = false;
    }

    private void OnDestroy()
    {
        FinishYoYo(true);
        EndDeathPresentation();
    }

    /// <summary>La única forma de que la vida vuelva a subir de 0 es que algo
    /// lo reviva (`Health.ReviveFull`, en `RoundHealReset` al empezar la
    /// siguiente ronda) — ahí se deshace el efecto de "explotado" y vuelve a
    /// aparecer el planeta.</summary>
    private void HandleHealthChanged(int current, int max)
    {
        if (isDead && current > 0)
        {
            EndDeathPresentation();
            isDead = false;

            // Si la muerte fue con el Lazo conectado, la gracia se comparte
            // con la secuencia del jugador y se libera junto con el gato.
            RespawnImmunity.GrantIfDied(health);

            if (visual != null) visual.gameObject.SetActive(true);
            if (shadow != null) shadow.gameObject.SetActive(true);

            // Y LO QUE EL LIBRO SE HABIA LLEVADO, si murio estando adentro.
            // Reactivar los objetos no alcanza: lo que el libro apaga son los
            // `SpriteRenderer` uno por uno, y un renderer apagado adentro de
            // un objeto activo sigue sin dibujarse. Ver
            // `ReleaseFromBookAbsorption`.
            RestoreAbsorbedVisuals();

            // Y SE DESHACE LA CAIDA, que es lo que faltaba.
            //
            // `isFallingIntoHole` se prendia al caerse y no lo apagaba nadie.
            // O sea que un Centro revivido seguia, para el juego, cayendose:
            // `Update` entraba a `UpdateHoleFall` y volvia a lo mismo —
            // hundirlo, achicarlo y matarlo— en el cuadro siguiente. Revivirlo
            // lo mataba de nuevo, en bucle.
            //
            // Se veia como que el Centro "no volvia": la animacion de aparecer
            // si salia, pero lo que aparecia se mataba solo antes de que
            // llegara a verse.
            isFallingIntoHole = false;
            holeFallTimer = 0f;
            StopCenterMotion();

            // Y el tamanio, que la caida habia dejado en un 5%. Sin esto el
            // Centro volvia pero microscopico — mismo error que dejo a los
            // enemigos del tutorial diminutos.
            if (visual != null) visual.localScale = Vector3.one * coreVisualScale;

            // Y EL ANCLA VUELVE A DONDE ESTABA PARADO, NO A DONDE TERMINO LA
            // CAIDA. Esta linea era el bucle entero.
            //
            // `transform.localPosition` en este momento es EL FONDO DEL POZO:
            // la animacion de caida llevo al Centro hasta ahi, y revivirlo
            // tomaba esa posicion como su nuevo lugar de reposo. O sea que el
            // Centro revivia apoyado adentro del hueco, `TryStartHoleFall` lo
            // volvia a tirar en el cuadro siguiente, y de ahi no salia: ni
            // empujandolo con la daga, porque entre que aparece y se cae no hay
            // tiempo de llegar.
            //
            // El ultimo lugar donde estuvo quieto SIN caerse no puede estar
            // mal, por definicion (ver `RememberSafeRest`). Si no hay ninguno
            // guardado —se cayo en el primer segundo de la partida— queda el
            // rescate de siempre, que al menos lo saca del pozo.
            bool fellIntoHole = health.LastDamageSourceName == HoleFallSourceName;
            if (fellIntoHole)
            {
                Vector3 lastSafeWorld = hasSafeRest && transform.parent != null
                    ? transform.parent.TransformPoint(lastSafeRest)
                    : lastSafeRest;
                bool rememberedSpotStillSafe = hasSafeRest && IsSafeSpot(lastSafeWorld);
                Vector3 safeLocal = rememberedSpotStillSafe
                    ? lastSafeRest
                    : FindCenteredSafeRespawn(transform.position);
                restPosition = safeLocal;
                transform.localPosition = safeLocal;
            }
            else
            {
                restPosition = hasSafeRest ? lastSafeRest : transform.localPosition;
                transform.localPosition = restPosition;
                RescueFromHoleAtStart();
            }
        }
    }

    /// <summary>El estallido de la muerte, PERO SIN MORIR.
    ///
    /// ====================== EL PEDIDO ======================
    ///
    /// "Cuando player muera conectado por lazo al centro, el centro también
    /// en ese momento debe 'morir' estallando en partículas como si lo matara
    /// un enemigo, para que al revivir al player, el centro también tenga la
    /// inmunidad."
    ///
    /// ====================== POR QUE ES SOLO EL DIBUJO ======================
    ///
    /// Porque matarlo de verdad TERMINA LA PARTIDA. El Centro llegando a cero
    /// es la condición de derrota (ver `EnergyCenterGuard`), así que una
    /// muerte real acá convertiría cada muerte del jugador con el Lazo puesto
    /// en un Game Over del que no se vuelve — exactamente lo contrario de lo
    /// que el pedido quiere, que es que los dos vuelvan juntos.
    ///
    /// La palabra "morir" venía entrecomillada en el pedido y es la lectura
    /// correcta: lo que tiene que pasar es que SE VEA que al Centro también
    /// le pasó algo, para que la inmunidad compartida que ya existía
    /// (`LassoDeathShield`) tenga un motivo visible en pantalla en vez de ser
    /// una regla invisible.</summary>
    public void PlayBondedDeathBurst()
    {
        if (isDead) return;

        SpawnExplosion();
    }

    private void SpawnExplosion()
    {
        Vector2 center = transform.position;
        float coreRadius = GetCoreRadius();

        for (int i = 0; i < deathSparkCount; i++)
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float speed = Random.Range(deathSparkMinSpeed, deathSparkMaxSpeed);
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 velocity = dir * speed + Vector2.up * Random.Range(deathSparkUpwardBiasMin, deathSparkUpwardBiasMax);
            Vector2 sparkDirection = velocity.normalized;
            float travel = velocity.magnitude * deathSparkLifetime * 0.45f;

            GameObject go = new GameObject("EnergyCenterDeathSpark");
            go.AddComponent<OutwardSpark>().Setup(
                center + sparkDirection * (coreRadius * 0.2f), sparkDirection,
                travel, deathSparkLifetime, deathSparkColor, deathSparkSize);
            SpriteRenderer renderer = go.GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.sortingOrder = 20;
        }

        ArrowFx.Burst(center, 18, new Color(0.78f, 0.96f, 1f), 0.12f, 0.28f, coreRadius * 0.35f);

        for (int i = 0; i < deathBoltCount; i++)
        {
            SpawnElectricBolt();
        }
    }

    /// <summary>Radio real del planeta dibujado, en unidades del mundo —
    /// convierte la escala visible (`visual.lossyScale`, ya tiene en cuenta
    /// la escala del padre) al tamaño real del dibujo adentro del sprite
    /// (`EarthSpriteFactory.DomainScale`, el sprite en sí tiene bastante
    /// margen transparente alrededor del planeta).</summary>
    private float GetCoreRadius()
    {
        float visualScale = visual != null ? visual.lossyScale.x : coreVisualScale;
        return visualScale * EarthSpriteFactory.DomainScale;
    }

    private void SpawnSparks(float countMultiplier = 1f)
    {
        float coreRadius = GetCoreRadius();
        Vector2 center = transform.position;
        int count = Mathf.Max(1, Mathf.RoundToInt(sparksPerTick * countMultiplier));

        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            Vector2 startPos = center + dir * (coreRadius * sparkStartRadiusFraction);
            float travel = coreRadius * Random.Range(sparkTravelMinFraction, sparkTravelMaxFraction);

            GameObject go = new GameObject("EnergySpark");
            go.AddComponent<OutwardSpark>().Setup(startPos, dir, travel, sparkLifetime, sparkColor, sparkSize);
        }
    }

    /// <summary>Un rayo corto y quebrado que sale del centro del planeta
    /// hacia un ángulo al azar y se desvanece — a diferencia de la ronda
    /// anterior, el largo sale de `GetCoreRadius()` (no un número fijo en
    /// unidades del mundo), así que siempre queda calibrado al tamaño real
    /// del planeta sin importar qué tan grande/chico esté `Core Visual Scale`.</summary>
    private void SpawnElectricBolt()
    {
        float coreRadius = GetCoreRadius();
        Vector2 origin = (Vector2)transform.position + Random.insideUnitCircle * (coreRadius * boltStartRadiusFraction);

        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        Vector2 end = (Vector2)transform.position + dir * (coreRadius * Random.Range(boltEndRadiusMinFraction, boltEndRadiusMaxFraction));

        Vector2 perpendicular = new Vector2(-dir.y, dir.x);
        Vector2 mid = Vector2.Lerp(origin, end, 0.5f) + perpendicular * Random.Range(-boltJitter, boltJitter) * coreRadius;

        GameObject go = new GameObject("EnergyBolt");
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.positionCount = 3;
        lr.SetPosition(0, origin);
        lr.SetPosition(1, mid);
        lr.SetPosition(2, end);
        lr.startWidth = boltWidth;
        lr.endWidth = boltWidth * 0.15f;
        lr.useWorldSpace = true;
        lr.numCapVertices = 4;
        lr.material = GetLineMaterial();
        lr.startColor = boltColor;
        Color endColor = boltColor;
        endColor.a = 0f;
        lr.endColor = endColor;
        lr.sortingOrder = 9;

        go.AddComponent<FadingLineRenderer>().Setup(boltLifetime);
    }

    private static Material lineMaterial;

    private static Material GetLineMaterial()
    {
        if (lineMaterial != null) return lineMaterial;

        Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
        lineMaterial = shader != null ? new Material(shader) : null;
        return lineMaterial;
    }

    private static Sprite fallbackCoreSprite;
    private static int fallbackCoreFloor = -1;

    /// <summary>El planeta del piso actual, generado por código — 128px (más
    /// grande que el corazón de antes, que usaba 64) para que el dibujo se
    /// alcance a distinguir bien.
    ///
    /// ====================== EL NUCLEO CAMBIA CON EL PISO ======================
    ///
    /// Antes esto era siempre la Tierra; con el piso 2 el Centro pasa a ser
    /// la LUNA (pedido asi: "quitar sprite de tierra"). En vez de decidir aca
    /// con un if por piso, se le pregunta a `EnergyCenterBallLibrary`, que ya
    /// es la unica dueña de "que Centro corresponde a que piso" — los
    /// minijuegos usan la misma respuesta, asi que el nucleo y la bola del
    /// minijuego no se pueden desincronizar.
    ///
    /// LA CACHE RECUERDA DE QUE PISO ES: un sprite estatico cacheado sin esa
    /// marca sobreviviria al cambio de piso y la Luna no apareceria nunca en
    /// la misma sesion.</summary>
    private static Sprite GetFallbackCoreSprite()
    {
        int floor = EnergyCenterBallLibrary.CurrentFloor;
        if (fallbackCoreSprite != null && fallbackCoreFloor == floor) return fallbackCoreSprite;

        EnergyCenterBallLibrary.Ball ball = EnergyCenterBallLibrary.ForCurrentFloor();
        fallbackCoreSprite = ball != null
            ? ball.Sprite
            : EarthSpriteFactory.Build(128, new Color(0.15f, 0.45f, 0.85f), new Color(0.3f, 0.58f, 0.22f));
        fallbackCoreFloor = floor;
        return fallbackCoreSprite;
    }

    private static Sprite shadowSprite;

    /// <summary>Un disco blanco (se tiñe con `shadowColor` al asignarlo al
    /// SpriteRenderer) sólido parejo con el borde duro, SIN degradado ni
    /// antialiasing — a pedido del usuario, igual que la sombra del jugador
    /// (un óvalo pixeleado sólido y oscuro, no una mancha difuminada). Se
    /// genera chico a propósito (pocos píxeles reales) y con
    /// `FilterMode.Point` para que el borde se vea en escalones, no
    /// suavizado — es lo que lo hace leerse "pixeleado" en vez de una
    /// sombra de render 3D. Se genera redondo y lo achata a óvalo la escala
    /// no uniforme de `UpdateShadow`, así el mismo dibujo sirve para
    /// cualquier proporción.</summary>
    private static Sprite GetShadowSprite()
    {
        if (shadowSprite != null) return shadowSprite;

        const int size = 16;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float maxRadius = size / 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);

                // Blanco sólido opaco adentro, nada afuera — sin ningún paso
                // intermedio de alfa. El borde "pixeleado" sale solo de que
                // la textura es chica (16px) y Point no suaviza esa frontera.
                tex.SetPixel(x, y, dist <= maxRadius ? Color.white : new Color(1f, 1f, 1f, 0f));
            }
        }

        tex.filterMode = FilterMode.Point;
        tex.Apply();

        // Pixels Per Unit = size: así el sprite mide 1x1 unidad y el
        // ancho/alto de la sombra se controlan directo con la escala.
        shadowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return shadowSprite;
    }
}

/// <summary>Apaga un LineRenderer gradualmente hasta desaparecer del todo, y
/// se destruye solo — usado por los rayos de electricidad (ver
/// `EnergyCenterEffects.SpawnElectricBolt`).</summary>
internal class FadingLineRenderer : MonoBehaviour
{
    private LineRenderer lr;
    private float duration;
    private float t;
    private Color startColorA;
    private Color startColorB;

    public void Setup(float lifetime)
    {
        lr = GetComponent<LineRenderer>();
        duration = Mathf.Max(0.02f, lifetime);
        startColorA = lr.startColor;
        startColorB = lr.endColor;
    }

    private void Update()
    {
        t += Time.deltaTime;
        float alphaMul = 1f - Mathf.Clamp01(t / duration);

        Color a = startColorA;
        a.a *= alphaMul;
        Color b = startColorB;
        b.a *= alphaMul;
        lr.startColor = a;
        lr.endColor = b;

        if (t >= duration) Destroy(gameObject);
    }
}

/// <summary>Una chispa chiquita que nace ya casi en el borde del planeta y
/// viaja un poquito más hacia afuera en línea recta mientras se desvanece,
/// después se destruye sola — usada por `EnergyCenterEffects.SpawnSparks`.
/// A propósito NO es un `ArrowFx.Burst` (esos aparecen y se quedan quietos
/// en el lugar mientras se apagan) — acá SÍ importa que se vea que viaja
/// hacia afuera, como una chispa de electricidad de verdad.</summary>
internal class OutwardSpark : MonoBehaviour
{
    private Vector2 origin;
    private Vector2 dir;
    private float distance;
    private float duration;
    private float t;
    private SpriteRenderer sr;
    private Color startColor;

    public void Setup(Vector2 startPos, Vector2 direction, float travelDistance, float lifetime, Color color, float size)
    {
        origin = startPos;
        dir = direction;
        distance = travelDistance;
        duration = Mathf.Max(0.02f, lifetime);
        startColor = color;

        transform.position = startPos;
        transform.localScale = Vector3.one * size;

        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = GetDotSprite();
        sr.color = color;
        sr.sortingOrder = 9;
    }

    private void Update()
    {
        t += Time.deltaTime;
        float frac = Mathf.Clamp01(t / duration);

        transform.position = origin + dir * (distance * frac);

        Color c = startColor;
        c.a = startColor.a * (1f - frac);
        sr.color = c;

        if (t >= duration) Destroy(gameObject);
    }

    private static Sprite dotSprite;

    private static Sprite GetDotSprite()
    {
        if (dotSprite != null) return dotSprite;

        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.filterMode = FilterMode.Point;
        tex.Apply();

        dotSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        return dotSprite;
    }
}

