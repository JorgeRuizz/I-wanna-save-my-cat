using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Gatito atrapado en una jaula gris. Es el bonus más fuerte del juego, y por
/// eso la jaula tiene MUCHA vida: rescatarlo tiene que costar.
///
/// De dónde salen (dos caminos distintos, a propósito):
/// - De 1 a 3 repartidos por el mapa al generar el nivel (ver
///   `ProceduralLevelGenerator.PlaceTrappedCats`). Siempre sale al menos uno.
/// - Escupido por una Grieta junto con su jefe, en los DOS primeros portales
///   que el jugador rompa (ver `TrySpawnBossRescue`). Ese es opcional a
///   propósito: está ahí, al alcance, mientras el jefe te persigue. Romper la
///   jaula en medio de esa pelea es una decisión, no un trámite — y si no te
///   da el cuero, queda para una ronda futura.
///
/// Vive dos etapas bien distintas en el mismo GameObject:
///
/// LA JAULA ESTÁ ELECTRIFICADA, y eso es lore antes que adorno. El gato suelto
/// es el bonus más fuerte del juego: te presta poderes, te contesta los ataques
/// de las Grietas con rayos y encima te saca de un pozo si te caes. Un bicho que
/// puede hacer todo eso **no se queda adentro de una jaula de barrotes porque
/// sí** — la pregunta "¿y por qué no se escapa?" se la hace cualquiera que mire
/// la escena dos segundos. Los chispazos la contestan sin una línea de diálogo:
/// no son los barrotes los que lo retienen, es la corriente.
///
/// Y de paso hace algo que al juego le faltaba acá: la jaula tiene MUCHA vida a
/// propósito (rescatarlo tiene que costar), pero nada en el dibujo decía que
/// fuera dura. Una jaula que crepita se lee como algo serio antes del primer
/// flechazo.
///
/// ATRAPADO — la jaula tiene vida propia (`Health` en este objeto, igual que
/// una Caja rompible) y se rompe a flechazos o a dagazos: cualquier cosa con
/// `Health` y un collider NO-trigger es blanco válido para el jugador (ver
/// `PlayerMelee.PerformAttack` y `Arrow.OnTriggerEnter2D`), así que no hubo
/// que tocar ningún arma. A propósito NO entra en `EnemyTargeting`: las
/// habilidades de área y las que buscan blanco solas la ignoran, porque
/// liberar al gato tiene que ser una decisión del jugador y no algo que le
/// pase de casualidad mientras pelea al lado.
///
/// RESCATADO — el gato no camina: FLOTA. Se acuesta con las patas dobladas
/// (ver `CatSpriteFactory.GetFloatingSprite`) y gira como una MONEDA sobre su
/// eje vertical, mostrando la cara y el lomo (ver `UpdateCoinSpin`), cambiando
/// de sentido cada tanto. Va y viene a toda velocidad entre puntos cerca del
/// jugador, y cada tanto frena en seco y se queda brincando en el lugar (ver
/// `UpdateIdleHop`). Todo está regulado para leerse como FESTEJO: lo que tiene
/// que transmitir es un bicho que acaba de salir de una jaula, así que el
/// movimiento es rápido, cortado y difícil de predecir a propósito — un gato
/// que se desplaza prolijo y parejo no cuenta eso.
///
/// Y si el jugador le pega a una Grieta mientras el gato está suelto, el gato
/// DEFIENDE: a cada nube de tormenta que tira su primer ataque le contesta con
/// un rayo que la revienta en energía (ver `CatCounterStrike`).
///
/// Y NO TE DEJA CAER POR UN HUECO (ver `TryHoleRescue` y PLAN 10.2): si el
/// jugador se está cayendo, a mitad de la caída el gato se mete debajo y lo
/// saca. Una sola vez, y le cuesta la escolta entera.
///
/// Todo esto es parte de la misma fiesta que la lluvia de gatitos en pantalla
/// (ver `CatRainOverlay`). Alrededor le arde un
/// halo amarillo con rayos de sol girando y chispas saliendo disparadas (ver
/// `GlowSpriteFactory`) — todo eso son objetos APARTE, delante y detrás del
/// gato, que nunca tocan su textura: el pixel art de cada paleta queda
/// intacto.
///
/// El gato rescatado NO tiene `Health` ni collider: no es que sea difícil de
/// matar, es que literalmente no hay nada a lo que pegarle, que es la única
/// forma de garantizar de verdad que "no puede recibir daño de ningún tipo"
/// sin tener que acordarse de excluirlo en cada arma nueva.
///
/// Y cuando se le acaba el tiempo no desaparece: se despide, se le enciende
/// todo el cuerpo como si cargara energía, revienta en monedas hacia todos
/// lados, y recién después sale disparado hacia arriba hasta salirse de la
/// pantalla (ver `CatPhase`).
/// </summary>
public class TrappedCat : MonoBehaviour
{
    /// <summary>Las etapas del gato ya rescatado. El orden es el del show:
    /// baila hasta que se le acaba el tiempo, carga energía, revienta en
    /// monedas y se va para arriba.</summary>
    private enum CatPhase
    {
        Caged,
        Dancing,
        Charging,
        Showering,
        Ascending
    }

    [Header("Jaula")]
    [Tooltip("Mucha vida a propósito: el gatito es el bonus más fuerte del juego, así que rescatarlo tiene que costar de verdad.")]
    [SerializeField] private int cageHealth = 120;
    [SerializeField] private Vector2 cageColliderSize = new Vector2(1f, 2f);

    [Header("Cuánto te acompaña el gato una vez libre (segundos)")]
    [Tooltip("Se sortea al liberarlo. 30 segundos a 3 minutos — el rango que hace que valga la pena romper la jaula apenas la ves, sin saber si te tocó el premio corto o el largo.")]
    [SerializeField] private Vector2 followDurationRange = new Vector2(30f, 180f);

    [Header("Flotar — el gato rescatado no camina, levita")]
    [SerializeField] private float floatHeight = 0.55f;
    [SerializeField] private float bobAmplitude = 0.2f;
    [SerializeField] private float bobSpeed = 6.5f;
    [Tooltip("Grados por segundo del giro de moneda. 360 es una vuelta completa, o sea cara-canto-lomo-canto-cara: a 950 son dos vueltas y media por segundo. Muy rápido a propósito (el gato está festejando), pero no más: pasado eso las dos caras se licúan y el giro deja de leerse.")]
    [SerializeField] private Vector2 spinSpeedRange = new Vector2(450f, 950f);
    [Tooltip("Cada cuánto cambia el SENTIDO del giro (segundos, Min y Max).")]
    [SerializeField] private Vector2 spinFlipInterval = new Vector2(0.35f, 1.3f);

    [Header("Mudanzas alrededor del jugador")]
    [Tooltip("TECHO de cuánto puede tardar en elegir otro punto. Casi nunca se usa, porque en cuanto LLEGA al punto ya sale para el siguiente (ver UpdateHoverMovement); esto es el seguro para cuando no puede llegar.")]
    [SerializeField] private Vector2 relocateInterval = new Vector2(0.35f, 1.1f);
    [SerializeField] private Vector2 hoverRadiusRange = new Vector2(0.9f, 3f);
    [Tooltip("Lo MÍNIMO que tiene que medir un viaje para que el gato se moleste en hacerlo. Es el arreglo del temblor y no un detalle: como ahora sale para el punto siguiente en cuanto llega al anterior, un destino sorteado a dos píxeles de donde ya está lo haría llegar en un cuadro y volver a salir, y eso en pantalla es exactamente el gato convulsionando en el lugar.")]
    [SerializeField] private float minDartTravel = 0.9f;
    [SerializeField] private float driftSpeed = 11f;
    [Tooltip("Si el jugador se le va más lejos que esto, deja de bailar en el lugar y vuela derecho a alcanzarlo.")]
    [SerializeField] private float catchUpDistance = 4.2f;
    [SerializeField] private float catchUpSpeed = 18f;

    [Header("Frenadas: cada tanto se para en un lugar y brinca ahí mismo")]
    [Tooltip("Probabilidad de que, al elegir destino, en vez de salir disparado se quede donde está un rato brincando.")]
    [SerializeField] [Range(0f, 1f)] private float pauseChance = 0.18f;
    [Tooltip("Cuánto dura esa frenada (segundos, Min y Max). Cuidado al subirlo: cada viaje dura unas dos décimas, así que una frenada de un segundo pesa como cinco viajes. Con frenadas de 2 s y 30% de probabilidad, el gato frenaba en una de cada tres mudanzas pero se pasaba tres cuartos del TIEMPO quieto — y así es como se veía.")]
    [SerializeField] private Vector2 pauseDuration = new Vector2(0.5f, 1.4f);
    [Tooltip("Fuerza de cada brinco en el lugar. Con la gravedad de abajo, 2.4 es un brinquito y 5.2 un salto alto — sortear entre los dos es lo que hace que los brincos no se vean en loop.")]
    [SerializeField] private Vector2 idleHopImpulse = new Vector2(2.4f, 5.2f);
    [Tooltip("Cuánto espera entre un brinco y el siguiente (segundos, Min y Max).")]
    [SerializeField] private Vector2 idleHopDelay = new Vector2(0.04f, 0.35f);

    [Header("Resplandor (objetos aparte — nunca tocan el sprite del gato)")]
    [SerializeField] private Color glowColor = new Color(1f, 0.85f, 0.3f);
    [SerializeField] private float haloScale = 2.1f;
    [SerializeField] private float haloPulseAmount = 0.18f;
    [SerializeField] private float haloPulseSpeed = 3.2f;
    [SerializeField] private float raysScale = 2.9f;
    [Tooltip("Grados por segundo del giro de los rayos de sol, en Z. Subido de 26 a 90 cuando el gato dejó de girar en Z: antes los rayos giraban DESCONTANDO la velocidad del gato, así que el 26 se convertía en unos 150 grados por segundo reales. Con el descuento sacado, 26 los dejaba casi quietos.")]
    [SerializeField] private float raysSpinSpeed = 90f;
    [SerializeField] private Vector2 sparkInterval = new Vector2(0.05f, 0.14f);

    [Header("Despedida: cargar, reventar en monedas, salir volando")]
    [SerializeField] private float chargeDuration = 1.3f;
    [SerializeField] private Vector2Int coinBurstRange = new Vector2Int(50, 150);
    [SerializeField] private int coinValue = 1;
    [SerializeField] private Vector2 coinScatterRange = new Vector2(2f, 7.5f);
    [Tooltip("Cuánto se espera, después de reventar las monedas, antes de que el gato salga disparado hacia arriba.")]
    [SerializeField] private float showerLinger = 1.6f;
    [SerializeField] private float ascendAcceleration = 26f;

    [Header("Animación de la jaula")]
    [SerializeField] private float cagedFrameTime = 0.45f;

    [Header("Jaula electrificada — por qué el gato no se escapa (ver el encabezado)")]
    [Tooltip("Destildalo para volver a la jaula muda de antes.")]
    [SerializeField] private bool cageIsElectrified = true;
    [Tooltip("Violeta oscuro del sello, en el mismo tono mágico que las Grietas.")]
    [SerializeField] private Color cageSparkColor = new Color(0.72f, 0.34f, 1f);
    [Tooltip("Cada cuánto sale una tanda de chispas. Seguido: lo que tiene que leerse es un crepitar constante, no un chispazo cada tanto.")]
    [SerializeField] private Vector2 cageSparkInterval = new Vector2(0.06f, 0.16f);
    [SerializeField] private int cageSparksPerTick = 2;
    [SerializeField] private float cageSparkSize = 0.06f;
    [SerializeField] private float cageSparkLifetime = 0.26f;
    [Tooltip("Cada cuánto salta un arco quebrado de lado a lado de la jaula. Mucho más espaciado que las chispas: el arco es el acento, y si saliera todo el tiempo taparía al gato.")]
    [SerializeField] private Vector2 cageArcInterval = new Vector2(0.5f, 1.3f);
    [SerializeField] private float cageArcWidth = 0.035f;
    [SerializeField] private float cageArcLifetime = 0.14f;

    [Header("Sombra en el piso")]
    [SerializeField] private float groundShadowWidth = 0.3f;
    [SerializeField] private float groundShadowHeight = 0.12f;
    [SerializeField] private float groundShadowYOffset = 0.1f;
    [SerializeField] private Color groundShadowColor = new Color(0f, 0f, 0f, 0.5f);

    [Header("Rotura de la jaula")]
    [SerializeField] private int debrisCount = 12;
    [SerializeField] private Vector2 debrisSpeedRange = new Vector2(2.5f, 6f);
    [SerializeField] private float debrisLifetime = 0.8f;

    /// <summary>Cuántos puntos se sortean buscando dónde flotar antes de
    /// resignarse y quedarse donde está.</summary>
    private const int HoverPickAttempts = 12;

    /// <summary>A qué distancia del destino se considera que ya llegó y puede
    /// salir para el siguiente. Un número generoso a propósito: esperar a
    /// clavarlo al milímetro es lo que haría que frenara al final de cada
    /// trayecto, y el gato tiene que leerse como que nunca pierde el impulso.</summary>
    private const float ArrivalRadius = 0.16f;

    /// <summary>Qué tan angosto llega a verse el gato en el canto del giro.
    /// No es cero a propósito: una moneda de verdad desaparece de perfil,
    /// pero un dibujo de 24 píxeles achicado a nada titila, y en pantalla eso
    /// se lee como un error de dibujo y no como un giro.</summary>
    private const float MinSpinWidth = 0.12f;

    /// <summary>Cuánto se estira a lo alto en el canto del giro. Es el
    /// "squash and stretch" de toda la vida: sin esto el gato se ve achatarse
    /// y nada más, con esto se ve DAR LA VUELTA.</summary>
    private const float SpinStretch = 0.12f;

    /// <summary>Gravedad de los brincos en el lugar — no la del mundo, porque
    /// el gato no tiene física: brinca a mano (ver `UpdateIdleHop`).</summary>
    private const float IdleHopGravity = 22f;

    /// <summary>Diferencia de altura mínima contra el jugador para cambiar de
    /// profundidad (ver `UpdateDepthSorting`) — sin esto, flotar justo a la
    /// altura del jugador lo hace parpadear entre adelante y atrás.</summary>
    private const float DepthFlipDeadzone = 0.08f;

    /// <summary>Cuántos puntos intermedios se revisan sobre un trayecto para
    /// descartarlo si cruza una pared (ver `IsPathClear`).</summary>
    private const int PathSamples = 6;

    /// <summary>Cuántos gatitos de rescate puede escupir el nivel desde las
    /// Grietas — los dos primeros portales que el jugador rompa.</summary>
    private const int MaxBossRescueCats = 2;

    private const int CageSortingOrder = 3;
    private const int CagedCatSortingOrder = 2;

    private static int bossRescueCatsSpawned;

    /// <summary>Las jaulas que siguen cerradas. Existe para que la lava pueda
    /// preguntar dónde hay una sin tener que barrer la escena en cada cuadro
    /// de vuelo de cada bola de fuego (ver `BlocksProjectileAt`).
    ///
    /// Solo las CERRADAS: una vez libre el gato, la jaula se desarma y deja de
    /// ser un obstáculo — igual que deja de ser un blanco.</summary>
    private static readonly List<TrappedCat> cagedCats = new List<TrappedCat>();

    /// <summary>Cuantos gatitos quedan enjaulados en el nivel. Lo muestra la
    /// lista de objetivos (`LevelObjectivesPanel`): rescatarlos no cierra el
    /// piso, pero el juego se llama por ellos.</summary>
    public static int CagedCount => cagedCats.Count;

    /// <summary>Los gatitos que siguen enjaulados, de solo lectura.
    ///
    /// La lista ya existia para `CagedCount` y para el sondeo de
    /// proyectiles; se expone porque la coneja guia necesita el MAS CERCANO,
    /// no cuantos hay (ver `EasterRabbit.GuideAnchor`). Un
    /// `FindObjectsOfType` por decision de salto habria sido recorrer la
    /// escena entera varias veces por segundo para releer algo que este
    /// archivo ya tiene en la mano.</summary>
    public static IList<TrappedCat> CagedCats => cagedCats;

    /// <summary>Si este gatito sigue enjaulado. Lo mira `PeacefulMode`: una
    /// jaula sin romper es un blanco, y mientras haya uno cerca el jugador
    /// vuelve a estar armado.</summary>
    public bool IsCaged
    {
        get { return cagedCats.Contains(this); }
    }

    /// <summary>Radio de seguridad usado por sistemas que aproximan la jaula
    /// con un círculo. Las colisiones de proyectil usan el rectángulo real.</summary>
    public const float CageBlockRadius = 1.15f;

    /// <summary>True si en ese punto hay una jaula cerrada.
    ///
    /// Lo usan las bolas de fuego y los meteoritos de la lava para NO caer
    /// encima de una jaula: rebotan en ella y terminan cayendo a un costado.
    /// Es la diferencia entre que la lava pueda abrir una jaula de un golpe
    /// directo —gratis, sin que el jugador haga nada— y que solo la desgaste
    /// cuando algo revienta CERCA. La jaula tiene muchísima vida a propósito
    /// porque rescatar al gato tiene que costar; lo que no puede es volverse
    /// inmune, que era el otro extremo.</summary>
    public static bool BlocksProjectileAt(Vector2 point)
    {
        for (int i = cagedCats.Count - 1; i >= 0; i--)
        {
            TrappedCat cat = cagedCats[i];
            if (cat == null)
            {
                cagedCats.RemoveAt(i);
                continue;
            }

            Vector2 delta = point - (Vector2)cat.transform.position;
            Vector2 half = cat.cageCollider != null ? cat.cageCollider.size * 0.5f : new Vector2(0.5f, 1f);
            if (Mathf.Abs(delta.x) <= half.x + 0.12f && Mathf.Abs(delta.y) <= half.y + 0.12f) return true;
        }

        return false;
    }

    private Health health;
    private SpriteRenderer cageRenderer;

    private float cageSparkTimer;
    private float cageArcTimer;
    private SpriteRenderer catRenderer;
    private SpriteRenderer bodyGlowRenderer;
    private SpriteRenderer haloRenderer;
    private SpriteRenderer raysRenderer;
    private Transform catTransform;
    private Transform spinTransform;
    private Transform shadowTransform;
    private SpriteRenderer shadowRenderer;
    private BoxCollider2D cageCollider;
    private Vector2Int registeredCageUpperCell;
    private bool hasAlignedCageCells;
    private bool cageObstacleRegistered;
    private Transform player;
    private SpriteRenderer playerSprite;

    /// <summary>Paredes y objetos sólidos. Los POZOS quedan afuera a
    /// propósito: el gato vuela, así que puede cruzar un hueco por encima —
    /// pero vuela bajo, así que una pared sigue siendo una pared.</summary>
    private Tilemap[] blockingTilemaps;

    private CatPhase phase = CatPhase.Caged;
    private int palette;
    private float followRemaining;

    /// <summary>Cuantos gatos estan acompaniando al jugador en este momento.
    ///
    /// Estatico porque la pregunta es del juego, no de un gato: lo que el buff
    /// necesita saber es si queda ALGUNO, no si queda este. Ver
    /// `LuckyCatBuff.Update`.</summary>
    private static int escortingCount;

    /// <summary>True mientras quede aunque sea un gato acompaniando.</summary>
    public static bool AnyEscorting
    {
        get { return escortingCount > 0; }
    }

    /// <summary>Se descuenta al destruirse y no al empezar la despedida, a
    /// proposito: entre que el gato anuncia que se va y de verdad se va de la
    /// pantalla pasan varios segundos de carga y monedas, y durante todos esos
    /// el gato SIGUE AHI. Descontarlo antes apagaria los poderes con el gato
    /// todavia brillando en escena, que es justo lo que el comentario de
    /// `LuckyCatBuff.Begin` pedia evitar.</summary>
    private bool isEscorting;
    private float phaseTimer;
    private bool depthInitialized;

    private Sprite[] cagedFrames;
    private Sprite floatingSprite;
    private Sprite floatingBackSprite;
    private int frameIndex;
    private float frameTimer;

    private Vector2 hoverTarget;
    private float relocateTimer;
    private float spinSpeed;
    private float spinFlipTimer;
    private float bobPhase;
    private float sparkTimer;

    /// <summary>Ángulo del giro de moneda, en grados. No es la rotación en Z
    /// de ningún transform: es el ángulo IMAGINARIO alrededor del eje
    /// vertical, del que después se saca el ancho del sprite.</summary>
    private float spinAngle;
    private bool showingBackFace;

    /// <summary>True mientras está parado en un lugar en vez de ir de un
    /// punto al otro. Es lo que prende los brincos.</summary>
    private bool pausing;
    private float hopOffset;
    private float hopVelocity;
    private float hopDelayTimer;

    /// <summary>Si ya gastó su rescate de hueco. Ver `TryHoleRescue`.</summary>
    private bool holeRescueSpent;

    /// <summary>El gato libre que está escoltando al jugador ahora mismo. Lo
    /// necesita el contraataque eléctrico (ver `CatCounterStrike`), que lo
    /// consulta desde una nube y no tiene por dónde llegar al gato si no.</summary>
    private static TrappedCat activeEscort;

    /// <summary>El ritmo de chispas de la etapa actual. Arranca en
    /// `sparkInterval` y cada etapa lo acelera; es un campo aparte para no
    /// pisar el valor que el Inspector trae configurado.</summary>
    private Vector2 currentSparkInterval;
    private float ascendSpeed;

    private Vector2 spitVelocity;
    private float spitTimer;

    /// <summary>True mientras el gato está libre y acompañando al jugador —
    /// o sea mientras el powerup está dando algo. Incluye la despedida
    /// (cargando y reventando monedas) porque el buff sigue activo ahí; deja
    /// afuera `Ascending`, que es el gato ya yéndose.</summary>
    public bool IsEscorting
    {
        get { return phase == CatPhase.Dancing || phase == CatPhase.Charging || phase == CatPhase.Showering; }
    }

    /// <summary>De dónde sale el rayo: la posición del CUERPO del gato allá
    /// arriba, no la de la raíz (que está pegada al piso, donde va la sombra).</summary>
    public Transform BoltAnchor
    {
        get { return catTransform != null ? catTransform : transform; }
    }

    public Color GlowColor
    {
        get { return glowColor; }
    }

    /// <summary>El gato que está escoltando al jugador ahora mismo, o null si
    /// no hay ninguno libre. Lo usa el contraataque eléctrico, que arranca
    /// desde una nube y no tiene otra forma de llegar al gato.
    ///
    /// Se guarda en un campo estático y se BUSCA solo cuando el guardado ya
    /// no sirve: `FindObjectsOfType` en medio de una tormenta, con una nube
    /// preguntando por cada disparo, sería un barrido de escena por disparo
    /// para encontrar siempre al mismo gato.</summary>
    public static TrappedCat ActiveEscort
    {
        get
        {
            if (activeEscort != null && activeEscort.IsEscorting) return activeEscort;

            activeEscort = null;

            TrappedCat[] cats = FindObjectsOfType<TrappedCat>();
            foreach (TrappedCat cat in cats)
            {
                if (cat != null && cat.IsEscorting)
                {
                    activeEscort = cat;
                    break;
                }
            }

            return activeEscort;
        }
    }

    /// <summary>El tirón del disparo: el gato se para en seco, se da vuelta de
    /// un golpe y se queda ahí el rato que dura el rayo. Un gato que sigue
    /// paseando mientras electrocuta una nube no se lee como que la está
    /// atacando — se lee como que el rayo le pasa por al lado.</summary>
    public void BraceForThunder(float seconds)
    {
        pausing = true;
        hoverTarget = transform.position;
        relocateTimer = Mathf.Max(relocateTimer, seconds);
        hopDelayTimer = 0f;

        // Un golpe de giro al disparar, como el retroceso de un arma.
        spinSpeed = Mathf.Sign(spinSpeed == 0f ? 1f : spinSpeed) * spinSpeedRange.y * 1.6f;
        spinFlipTimer = Mathf.Max(spinFlipTimer, seconds);

        for (int i = 0; i < 6; i++) SpawnOneSpark();
    }

    /// <summary>Arma un gato atrapado completo por código — jaula, gato
    /// adentro, barra de vida y sombra. No hace falta ningún Prefab ni nada
    /// puesto a mano en el Editor.</summary>
    public static TrappedCat Create(Vector3 worldPosition, int indexForName)
    {
        GameObject root = new GameObject("GatoAtrapado" + indexForName);
        root.transform.position = new Vector3(worldPosition.x, worldPosition.y, 0f);

        return root.AddComponent<TrappedCat>();
    }

    /// <summary>Reinicia la cuenta de gatitos escupidos por las Grietas — se
    /// llama al generar cada nivel, así el cupo de dos vuelve a estar
    /// disponible en el piso siguiente de la torre.</summary>
    public static void ResetBossRescueCount()
    {
        bossRescueCatsSpawned = 0;
    }

    /// <summary>La Grieta escupe un gatito enjaulado junto con su jefe (ver
    /// `SpawnPointObjective.SpawnLastStandDefender`). Solo en los DOS
    /// primeros portales rotos del nivel; después devuelve false y no pasa
    /// nada.
    ///
    /// Sale volando del portal con un arco corto en vez de aparecer de la
    /// nada: tiene que leerse como que el portal lo ESCUPIÓ, que es lo que lo
    /// conecta con el jefe que acaba de salir por el mismo agujero.</summary>
    public static bool TrySpawnBossRescue(Vector3 riftPosition)
    {
        if (bossRescueCatsSpawned >= MaxBossRescueCats) return false;

        bossRescueCatsSpawned++;

        TrappedCat cat = Create(riftPosition, 100 + bossRescueCatsSpawned);
        cat.LaunchFromRift();

        return true;
    }

    /// <summary>Se lleva a los gatos YA RESCATADOS — se llama cuando el
    /// jugador muere (ver `PlayerDeathHandler.HandleDied`), junto con
    /// `LuckyCatBuff.CancelAll`. Los que siguen ENJAULADOS no se tocan a
    /// propósito: esos siguen siendo un premio esperando al jugador cuando
    /// vuelva a nacer.</summary>
    public static void RemoveFreedCats()
    {
        TrappedCat[] cats = FindObjectsOfType<TrappedCat>();
        foreach (TrappedCat cat in cats)
        {
            if (cat != null && cat.phase != CatPhase.Caged) Destroy(cat.gameObject);
        }
    }

    private void Awake()
    {
        AlignCageToTwoGridCells();
        palette = CatSpriteFactory.RandomPalette();
        cagedFrames = CatSpriteFactory.GetSittingFrames(palette);
        floatingSprite = CatSpriteFactory.GetFloatingSprite(palette);
        floatingBackSprite = CatSpriteFactory.GetFloatingBackSprite(palette);

        BuildCat();
        BuildCage();
        BuildShadow();
        BuildHealthBar();

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerSprite = playerObj.GetComponent<SpriteRenderer>();
        }

        blockingTilemaps = new[] { FindTilemap("Tilemap"), FindTilemap("Objects") };

        cagedCats.Add(this);

        // La jaula es un OBSTÁCULO para el pathfinding, igual que un cofre o
        // una caja (ver `DynamicObstacles` y `LootDropperBase`). Sin esto los
        // goblins trazaban camino derecho a través de ella, chocaban contra su
        // collider y se quedaban atascados empujando — que es exactamente el
        // defecto reportado. La jaula tiene collider sólido pero no es un
        // `LootDropperBase`, así que nadie la estaba registrando.
        RegisterCageObstacle();
    }

    /// <summary>Centra la prisión entre dos celdas verticales y dimensiona el
    /// collider en unidades de la cuadrícula. El punto original es el centro
    /// de la celda inferior; al moverlo media celda hacia arriba el rectángulo
    /// de 1 x 2 coincide con dos casillas completas.</summary>
    private void AlignCageToTwoGridCells()
    {
        Tilemap grid = FindTilemap("Tilemap");
        if (grid == null) return;

        Vector3Int lowerCell = grid.WorldToCell(transform.position);
        registeredCageUpperCell = new Vector2Int(lowerCell.x, lowerCell.y + 1);
        hasAlignedCageCells = true;
        Vector3 position = (grid.GetCellCenterWorld(lowerCell) +
                            grid.GetCellCenterWorld(lowerCell + Vector3Int.up)) * 0.5f;
        position.z = transform.position.z;
        transform.position = position;
        cageColliderSize = new Vector2(grid.cellSize.x, grid.cellSize.y * 2f);
    }

    private void RegisterCageObstacle()
    {
        Tilemap grid = FindTilemap("Tilemap");
        if (grid == null) return;

        // Se registran las dos celdas por índice. El centro de la jaula cae
        // justo en el borde entre ellas, así que convertir ese punto central
        // con WorldToCell podría escoger cualquiera de las dos por redondeo.
        if (!hasAlignedCageCells)
        {
            Vector3Int lower = grid.WorldToCell(transform.position);
            registeredCageUpperCell = new Vector2Int(lower.x, lower.y + 1);
        }
        DynamicObstacles.RegisterCell(registeredCageUpperCell);
        DynamicObstacles.RegisterCell(registeredCageUpperCell + Vector2Int.down);
        cageObstacleRegistered = true;
    }

    private void UnregisterCageObstacle()
    {
        if (!cageObstacleRegistered) return;
        DynamicObstacles.UnregisterCell(registeredCageUpperCell);
        DynamicObstacles.UnregisterCell(registeredCageUpperCell + Vector2Int.down);
        cageObstacleRegistered = false;
    }

    private static Tilemap FindTilemap(string objectName)
    {
        GameObject obj = GameObject.Find(objectName);
        return obj != null ? obj.GetComponent<Tilemap>() : null;
    }

    /// <summary>El gato son DOS transforms encastrados, no uno:
    ///
    /// - "Gato" (`catTransform`) es el que SUBE Y BAJA. De él cuelgan el halo
    ///   y los rayos de sol, así la luz lo acompaña en la flotada.
    /// - "Cuerpo" (`spinTransform`) es el que GIRA, y solo tiene el dibujo.
    ///
    /// Están partidos porque el giro de moneda se hace achicando el ancho con
    /// la escala, y la escala de un transform arrastra a todos sus hijos: con
    /// el sprite colgado directo de "Gato", el halo y los rayos se achatarían
    /// junto con el gato y la luz de alrededor latiría como un acordeón.
    /// Partido en dos, el gato da vueltas y su luz se queda redonda.</summary>
    private void BuildCat()
    {
        GameObject catObj = new GameObject("Gato");
        catObj.transform.SetParent(transform, false);
        catObj.transform.localPosition = new Vector3(0f, -0.08f, 0f);
        catTransform = catObj.transform;

        GameObject bodyObj = new GameObject("Cuerpo");
        bodyObj.transform.SetParent(catObj.transform, false);
        spinTransform = bodyObj.transform;

        catRenderer = bodyObj.AddComponent<SpriteRenderer>();
        catRenderer.sprite = cagedFrames[0];
        catRenderer.sortingOrder = CagedCatSortingOrder;
    }

    /// <summary>La jaula va en el GameObject raíz (el que tiene el `Health`),
    /// con sorting order MÁS ALTO que el gato — los barrotes tienen que
    /// dibujarse por delante para que se lea que el gato está adentro y no al
    /// lado.</summary>
    private void BuildCage()
    {
        cageRenderer = gameObject.AddComponent<SpriteRenderer>();
        cageRenderer.sprite = CageSpriteFactory.DamageStates[0];
        cageRenderer.sortingOrder = CageSortingOrder;

        // EL SELLO MAGICO ENCIMA DE LA REJA (runas, velo oscuro y las Z del
        // gato dormido). Va aca, junto con los barrotes, porque es parte de la
        // misma cosa: lo que retiene al gato no es el hierro, es el hechizo —
        // y si la reja existe sin el sello, el jugador se queda preguntando por
        // que el gato no la fuerza.
        CageSeal.Create(transform, CageSortingOrder);

        cageCollider = gameObject.AddComponent<BoxCollider2D>();
        cageCollider.size = cageColliderSize;
        cageCollider.isTrigger = false;

        health = gameObject.AddComponent<Health>();
        health.SetMaxHealth(cageHealth);
        health.OnHealthChanged.AddListener(UpdateCageSprite);
        health.OnDied.AddListener(Free);

        // El mismo feedback que cualquier cosa golpeable del juego: destello
        // rojo, sacudón de cámara y el "-N" flotante. Va DESPUÉS del Health
        // porque HitFeedback lo busca en su propio Awake. El Prefab del número
        // se lo pide prestado a cualquier otro HitFeedback de la escena,
        // porque acá no hay Inspector donde arrastrarlo.
        HitFeedback feedback = gameObject.AddComponent<HitFeedback>();
        feedback.Setup(HitFeedback.FindSharedDamageNumberPrefab());
    }

    private void BuildShadow()
    {
        GameObject shadowObj = new GameObject("Sombra");
        shadowObj.transform.SetParent(transform, false);
        shadowObj.transform.localPosition = new Vector3(0f, -groundShadowYOffset, 0f);
        shadowObj.transform.localScale = new Vector3(groundShadowWidth, groundShadowHeight, 1f);

        shadowRenderer = shadowObj.AddComponent<SpriteRenderer>();
        shadowRenderer.sprite = GetShadowSprite();
        shadowRenderer.color = groundShadowColor;
        shadowRenderer.sortingOrder = CagedCatSortingOrder - 1;

        shadowTransform = shadowObj.transform;
    }

    /// <summary>Misma barra que se arman solos los goblins (ver
    /// `GoblinAI.EnsureHealthBar`): un solo "fill" que se escala.</summary>
    private void BuildHealthBar()
    {
        GameObject barObj = new GameObject("HealthBarFill");
        barObj.transform.SetParent(transform, false);
        barObj.transform.localPosition = new Vector3(0f, 1.12f, -2f);
        barObj.transform.localScale = new Vector3(0.9f, 0.1f, 1f);

        SpriteRenderer barRenderer = barObj.AddComponent<SpriteRenderer>();
        barRenderer.sprite = GetSolidPixelSprite();
        // ROJO, no verde. La jaula no es el gato: es lo que lo tiene preso, o
        // sea una cosa que hay que romper. El juego usa el color para decir de
        // que lado esta cada cosa (el Centro de Energia tiene barra azul
        // justamente por aliado, ver `EnergyCenterEffects`), y con la barra
        // verde la jaula se leia como algo a cuidar.
        //
        // Ademas es lo que hace que las habilidades que buscan objetivos la
        // tomen sola, que es el cambio pedido: la jaula pasa a ser un blanco
        // mas, con lo bueno (tiene mucha vida y ayuda que algo mas le pegue) y
        // lo malo (si estas cerca, tus propias habilidades la pueden reventar
        // antes de que vos elijas el momento).
        barRenderer.color = new Color(0.85f, 0.2f, 0.22f);
        barRenderer.sortingOrder = CageSortingOrder + 2;

        WorldHealthBar bar = barObj.AddComponent<WorldHealthBar>();
        bar.Setup(health, barObj.transform);
    }

    /// <summary>Las tres piezas de luz, creadas recién al rescatarlo. Van como
    /// hijas del GATO y no de la raíz, así suben y bajan con él en vez de
    /// quedarse clavadas a la altura del piso.
    ///
    /// El halo y los rayos van DETRÁS del gato; el brillo de cuerpo va
    /// DELANTE, con el mismo sprite flotante y arrancando en alfa 0. Nada de
    /// esto toca el SpriteRenderer del gato: así el gato sigue siendo
    /// exactamente el pixel art de su paleta, y la luz es otra cosa dibujada
    /// alrededor.</summary>
    private void BuildGlow()
    {
        raysRenderer = CreateGlowChild("RayosDeSol", GlowSpriteFactory.Rays, raysScale, 0.55f, -2, catTransform);
        haloRenderer = CreateGlowChild("Halo", GlowSpriteFactory.Halo, haloScale, 0.75f, -1, catTransform);

        // Este sí va colgado del que GIRA: es la silueta del gato encendida,
        // así que tiene que achicarse y estirarse con él. Si se quedara
        // quieto mientras el gato gira, asomaría por los costados en el canto
        // del giro y se vería como un gato de más detrás del gato.
        bodyGlowRenderer = CreateGlowChild("BrilloDelCuerpo", floatingSprite, 1f, 0f, 1, spinTransform);
        bodyGlowRenderer.color = new Color(1f, 1f, 1f, 0f);
    }

    private SpriteRenderer CreateGlowChild(string name, Sprite sprite, float scale, float alpha, int orderOffset, Transform parent)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = Vector3.zero;
        obj.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = new Color(glowColor.r, glowColor.g, glowColor.b, alpha);
        renderer.sortingOrder = catRenderer.sortingOrder + orderOffset;

        return renderer;
    }

    private void UpdateCageSprite(int current, int max)
    {
        if (phase != CatPhase.Caged || cageRenderer == null || current <= 0) return;

        Sprite[] states = CageSpriteFactory.DamageStates;
        float lost = max > 0 ? 1f - (float)current / max : 0f;
        int index = Mathf.Clamp(Mathf.FloorToInt(lost * states.Length), 0, states.Length - 1);
        cageRenderer.sprite = states[index];
    }

    /// <summary>El arco corto de "me escupió el portal". Es puramente visual:
    /// la jaula sale despedida y frena sola, y recién ahí se queda donde haya
    /// caído.</summary>
    private void LaunchFromRift()
    {
        Vector2 direction = Random.insideUnitCircle;
        if (direction.sqrMagnitude < 0.0001f) direction = Vector2.down;

        spitVelocity = direction.normalized * Random.Range(5f, 8f);
        spitTimer = 0.45f;

        ArrowFx.Burst(transform.position, 14, new Color(0.75f, 0.45f, 1f), 0.15f, 0.4f, 0.35f);
    }

    /// <summary>La jaula revienta y empieza todo el show.</summary>
    private void Free()
    {
        if (phase != CatPhase.Caged) return;

        phase = CatPhase.Dancing;
        spitTimer = 0f;

        // Deja de ser jaula: ni blanco, ni obstáculo para el pathfinding, ni
        // escudo contra los proyectiles de la lava.
        cagedCats.Remove(this);
        UnregisterCageObstacle();

        SpawnCageDebris();
        ArrowFx.Burst(transform.position, 16, new Color(0.7f, 0.72f, 0.76f), 0.13f, 0.35f, 0.3f);

        // La jaula desaparece y con ella todo lo que la hacía un objetivo: sin
        // collider y sin barra de vida, al gato rescatado ya no hay con qué
        // pegarle ni por accidente.
        if (cageRenderer != null) cageRenderer.enabled = false;

        // Y EL SELLO SE VA CON LA REJA. Es lo que retenia al gato: dejarlo
        // encendido mostraria un gato libre, volando al lado del jugador, con
        // runas violetas girandole alrededor y echando Z mientras pelea. El
        // hechizo se rompio — tiene que verse que se rompio.
        CageSeal seal = GetComponent<CageSeal>();
        if (seal != null) seal.Dismiss();
        if (cageCollider != null) cageCollider.enabled = false;

        WorldHealthBar bar = GetComponentInChildren<WorldHealthBar>();
        if (bar != null) bar.gameObject.SetActive(false);

        spinAngle = 0f;
        showingBackFace = false;
        if (catRenderer != null) catRenderer.sprite = floatingSprite;

        BuildGlow();
        UpdateDepthSorting();

        spinSpeed = Random.Range(spinSpeedRange.x, spinSpeedRange.y) * (Random.value < 0.5f ? -1f : 1f);
        spinFlipTimer = Random.Range(spinFlipInterval.x, spinFlipInterval.y);
        hoverTarget = transform.position;
        relocateTimer = 0f;
        currentSparkInterval = sparkInterval;

        followRemaining = Random.Range(followDurationRange.x, followDurationRange.y);

        // Desde acá es EL gato de la escolta, el que contesta los ataques de
        // las Grietas (ver `CatCounterStrike`).
        activeEscort = this;
        isEscorting = true;

        // El buff cubre TODO el show, no solo el baile: el jugador conserva los
        // poderes mientras el gato carga energía y revienta en monedas, y recién
        // los pierde cuando el gato se sale de la pantalla. Que el powerup se
        // apagara al empezar la despedida dejaría tres segundos de gato
        // brillando en escena sin dar nada, que es justo lo contrario de lo que
        // la escena está contando.
        // CUANTOS GATOS ESTAN ACOMPANIANDO AHORA. Es lo que le permite al buff
        // durar exactamente lo que duran ellos, ni un segundo mas.
        escortingCount++;

        // EL BUFF YA NO SE CALCULA DE ANTEMANO, Y ESE ERA EL BUG. Antes se le
        // pedia `followRemaining + chargeDuration + showerLinger`: el tiempo
        // que ESTE gato iba a durar. Con UN gato daba justo. Con DOS, cada uno
        // pedia su propio numero —sorteado, asi que distinto— y el segundo
        // estiraba el reloj por encima de lo que le quedaba al primero. Los dos
        // gatos se iban y los poderes seguian puestos un buen rato mas, sin
        // ningun gato en pantalla que explicara por que.
        //
        // Ahora se pide solo LA COLA (la carga y la lluvia de monedas) y el
        // reloj no corre mientras haya gatos (ver `LuckyCatBuff.Update`). O sea
        // que el buff termina cuando se va el ultimo, no cuando se cumple una
        // cuenta hecha antes de saber cuantos iban a ser.
        LuckyCatBuff.Begin(chargeDuration + showerLinger);

        CatRainOverlay overlay = CatRainOverlay.Ensure();
        if (overlay != null) overlay.StartRain();

        ShowBanner("¡GRACIAS, HÉROE!",
            "El gatito rescatado te adopta. Mientras flote a tu lado, la torre juega de tu lado: la suerte, el filo y los poderes se vuelven locos a tu favor.");
    }

    /// <summary>EL GATO TE SACA DEL HUECO. Lo llama `HoleFallHazard` a mitad de
    /// la caída; devuelve true si de verdad lo rescató, y en ese caso la caída
    /// se cancela.
    ///
    /// POR QUE ESTO ES MAS QUE UN SALVAVIDAS (PLAN 10.2). Hasta hoy, liberar al
    /// gato era una ventaja medible y nada más: mejores números por un rato.
    /// Esto lo convierte en un vínculo — el gato que soltaste te saca de la
    /// muerte — y le da a la decisión de romper esa jaula un peso que ninguna
    /// estadística le iba a dar.
    ///
    /// UNA SOLA VEZ, Y LE CUESTA LA ESCOLTA ENTERA. Las dos reglas que el plan
    /// dejaba abiertas ("¿siempre o una vez?" y "¿qué le pasa al gato después?")
    /// se contestan con la misma línea: el rescate ADELANTA su despedida. La
    /// escolta dura entre 30 y 180 segundos, así que el jugador normalmente
    /// pierde la mayor parte de su powerup — el rescate se paga con lo que le
    /// quedaba al gato por darte, que es exactamente lo que "gastarse en
    /// salvarte" significa. Y como el gato se va, no hay segundo rescate que
    /// limitar: la regla "una sola vez" sale gratis de la regla del costo.
    ///
    /// Si querés otro, hay que liberar otro gato. Y por eso tampoco convierte
    /// las caídas en algo sin consecuencia: tener red de seguridad cuesta tener
    /// un gato suelto, y tenerlo suelto es lo que acabás de perder.
    ///
    /// SOLO MIENTRAS BAILA. Un gato que ya está en plena despedida (cargando
    /// energía o reventando en monedas) no rescata: ya no le queda escolta que
    /// adelantar, así que el rescate sería gratis.</summary>
    public bool TryHoleRescue(Vector3 playerPosition)
    {
        return TryHoleRescueAt(playerPosition, false);
    }

    /// <summary>El gato puede usar el mismo rescate para sacar al Centro de
    /// Energía de un hueco si todavía lo tiene enlazado al jugador.</summary>
    public bool TryHoleRescueEnergyCenter(Vector3 centerPosition)
    {
        return TryHoleRescueAt(centerPosition, true);
    }

    private bool TryHoleRescueAt(Vector3 rescuedPosition, bool rescuedCenter)
    {
        // EL GATO TE AGARRA SIEMPRE, PASE LO QUE PASE.
        //
        // Antes se negaba en dos casos, y los dos terminaban en el peor final
        // posible: el jugador VEIA al gato flotando a su lado y se moría igual.
        // Eso no se lee como una regla con excepciones, se lee como que el
        // rescate está roto — que es exactamente como lo reportó el usuario.
        //
        // 1. SI NO ESTABA BAILANDO. Si el gato ya había arrancado su despedida
        //    (cargando energía, reventando en monedas) se negaba. Pero esos
        //    segundos son los que MAS dura en pantalla: la probabilidad de
        //    caerse justo ahí no es chica. Ahora cancela lo que esté haciendo y
        //    va — un gato que te deja morir porque estaba ocupado despidiéndose
        //    no es el gato que el jugador liberó.
        //
        // 2. SI YA HABIA RESCATADO UNA VEZ. Mientras el gato siga contigo, no
        //    hay forma de terminar de caer. Lo que limita el rescate no es un
        //    contador: es que el gato se VA —y se va antes por haberte
        //    rescatado, ver el `Min` de más abajo—. Ese es el costo, y se
        //    entiende mirándolo.
        // Enjaulado todavia no puede ayudar a nadie, y subiendo ya se fue de
        // la pantalla: esos dos son los unicos "no" que quedan, y los dos son
        // casos en los que el gato NO esta a tu lado — o sea que el jugador no
        // ve a nadie negandose.
        if (phase == CatPhase.Caged || phase == CatPhase.Ascending) return false;

        // Lo que estuviera haciendo se corta acá: vuelve a flotar al lado del
        // jugador y la despedida se reinicia desde el rescate.
        phase = CatPhase.Dancing;
        phaseTimer = 0f;

        holeRescueSpent = true;

        // "Una velocidad imposible para ponerse debajo", dice el plan: se
        // teletransporta a los pies del jugador. A esta escala y con el
        // estallido encima, un salto instantáneo se lee como un borrón — y
        // cualquier vuelo real llegaría tarde, que es justo lo que no puede
        // pasar.
        transform.position = new Vector3(rescuedPosition.x, rescuedPosition.y, transform.position.z);
        hoverTarget = transform.position;
        relocateTimer = 0f;
        pausing = false;

        ArrowFx.Burst(rescuedPosition, 30, glowColor, 0.2f, 0.5f, 0.7f);
        ArrowFx.Burst(rescuedPosition, 14, Color.white, 0.14f, 0.35f, 0.4f);

        ShowBanner(rescuedCenter ? "¡SALVÉ AL CENTRO!" : "¡TE TENGO!",
            rescuedCenter
                ? "El lazo sigue unido. No dejaré caer su energía."
                : "Yo me encargo. Para eso me sacaste de esa jaula.");

        // Y arranca la despedida. `Min` y no una asignación directa: si al gato
        // ya le quedaba menos que esto, se va cuando le tocaba — esto solo
        // puede acortarle la escolta, nunca alargársela.
        followRemaining = Mathf.Min(followRemaining, RescueFarewellDelay);

        return true;
    }

    /// <summary>Cuánto tarda en empezar a despedirse después de rescatarte. No
    /// es cero para que las dos cosas se lean como dos momentos: primero te
    /// agarra y te deja en el piso, y recién después se va. Con cero, el cartel
    /// de la despedida tapaba el del rescate en el mismo cuadro y el jugador
    /// nunca llegaba a leer quién lo había salvado.</summary>
    private const float RescueFarewellDelay = 2.5f;

    private void SpawnCageDebris()
    {
        for (int i = 0; i < debrisCount; i++)
        {
            GameObject piece = new GameObject("PedazoDeJaula");
            piece.transform.position = transform.position + (Vector3)(Random.insideUnitCircle * 0.3f);
            piece.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            SpriteRenderer pieceRenderer = piece.AddComponent<SpriteRenderer>();
            pieceRenderer.sprite = CageSpriteFactory.BarPieceSprite;
            pieceRenderer.sortingOrder = CageSortingOrder + 1;

            CageDebris debris = piece.AddComponent<CageDebris>();
            debris.Launch(Random.insideUnitCircle.normalized * Random.Range(debrisSpeedRange.x, debrisSpeedRange.y),
                debrisLifetime);
        }
    }

    private void Update()
    {
        if (spitTimer > 0f) UpdateSpitArc();

        switch (phase)
        {
            case CatPhase.Caged:
                AnimateCaged();
                return;

            case CatPhase.Dancing:
                UpdateDancing();
                break;

            case CatPhase.Charging:
                UpdateCharging();
                break;

            case CatPhase.Showering:
                UpdateShowering();
                break;

            case CatPhase.Ascending:
                UpdateAscending();
                return;
        }

        UpdateFloatVisual();
        UpdateGlowVisual();
        UpdateDepthSorting();
    }

    private void UpdateSpitArc()
    {
        spitTimer -= Time.deltaTime;

        Vector2 step = spitVelocity * Time.deltaTime;
        Vector2 next = (Vector2)transform.position + step;

        if (!IsBlocked(next)) transform.position = new Vector3(next.x, next.y, transform.position.z);
        else spitTimer = 0f;

        // Frena parejo: sale fuerte del portal y se posa.
        spitVelocity *= 1f - Mathf.Min(0.95f, 5f * Time.deltaTime);
    }

    private void AnimateCaged()
    {
        if (cageIsElectrified) AnimateCageElectricity();

        if (catRenderer == null || cagedFrames == null || cagedFrames.Length == 0) return;

        frameTimer -= Time.deltaTime;
        if (frameTimer > 0f) return;

        frameTimer = cagedFrameTime;
        frameIndex = (frameIndex + 1) % cagedFrames.Length;
        catRenderer.sprite = cagedFrames[frameIndex];
    }

    /// <summary>El crepitar de la jaula: chispas seguidas y, cada tanto, un arco
    /// quebrado que la cruza.
    ///
    /// SON DOS RITMOS DISTINTOS A PROPÓSITO, y es lo que hace que se lea como
    /// electricidad y no como una fogata. Las chispas van rápido y constantes
    /// (dicen "esto está encendido") y el arco es raro y grande (dice "esto te
    /// electrocuta"). Un solo ritmo, al que sea, se vuelve un patrón y deja de
    /// mirarse a los diez segundos.
    ///
    /// Las chispas nacen en el BORDE de la jaula y no en su centro: la corriente
    /// corre por los barrotes, y chispas saliendo del medio se verían como si el
    /// que chispea fuera el gato.
    ///
    /// Reusa las mismas dos herramientas que la cerca eléctrica de las Grietas
    /// (`ArrowFx.Burst` y `RiftArcFx.Strike`), así que la jaula y el portal
    /// crepitan con el mismo idioma visual sin compartir una línea de
    /// código.</summary>
    private void AnimateCageElectricity()
    {
        float radius = Mathf.Sqrt(Mathf.Pow(cageColliderSize.x * 0.5f, 2f) +
                                  Mathf.Pow(cageColliderSize.y * 0.5f, 2f));

        cageSparkTimer -= Time.deltaTime;
        if (cageSparkTimer <= 0f)
        {
            cageSparkTimer = Random.Range(cageSparkInterval.x, cageSparkInterval.y);

            for (int i = 0; i < cageSparksPerTick; i++)
            {
                // Sobre el contorno, con un poco de desorden hacia adentro y
                // hacia afuera para que no se vea un anillo perfecto.
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector2 onEdge = (Vector2)transform.position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))
                    * radius * Random.Range(0.85f, 1.05f);

                ArrowFx.Burst(onEdge, 1, cageSparkColor, cageSparkSize, cageSparkLifetime, 0.08f);
            }
        }

        cageArcTimer -= Time.deltaTime;
        if (cageArcTimer <= 0f)
        {
            cageArcTimer = Random.Range(cageArcInterval.x, cageArcInterval.y);

            RiftArcFx.Strike(transform.position, radius * 0.6f, radius, cageSparkColor,
                cageArcWidth, cageArcLifetime, 0.45f);
        }
    }

    private void UpdateDancing()
    {
        followRemaining -= Time.deltaTime;
        if (followRemaining <= 0f)
        {
            StartCharging();
            return;
        }

        UpdateSpin();
        UpdateHoverMovement();
        EmitSparks();
    }

    /// <summary>El giro sobre sí mismo, con cambios de sentido al azar. Que
    /// invierta el sentido cada tanto es lo que lo hace leer como un gato
    /// jugando y no como un objeto girando en loop.</summary>
    private void UpdateSpin()
    {
        spinFlipTimer -= Time.deltaTime;
        if (spinFlipTimer <= 0f)
        {
            spinFlipTimer = Random.Range(spinFlipInterval.x, spinFlipInterval.y);
            spinSpeed = Random.Range(spinSpeedRange.x, spinSpeedRange.y) * (spinSpeed > 0f ? -1f : 1f);
        }
    }

    private void UpdateHoverMovement()
    {
        if (player == null) return;

        Vector2 position = transform.position;
        Vector2 playerPos = player.position;

        // Muy lejos: se olvida del baile y vuela derecho. Sin esto, el gato se
        // queda haciendo piruetas donde el jugador ESTABA.
        if (Vector2.Distance(position, playerPos) > catchUpDistance)
        {
            MoveTowards(playerPos, catchUpSpeed);
            hoverTarget = transform.position;
            relocateTimer = Random.Range(relocateInterval.x, relocateInterval.y);
            pausing = false;
            return;
        }

        relocateTimer -= Time.deltaTime;

        // Dos motivos para elegir otro punto, y el primero es el que da el
        // turbo: en cuanto LLEGA sale para el siguiente, sin esperar ningún
        // reloj. Esperar el reloj en cada llegada era exactamente lo que lo
        // hacía verse lento — se pasaba la mayor parte del tiempo detenido
        // entre viaje y viaje, y la fiesta quedaba en los huecos.
        //
        // El reloj queda como seguro para el caso contrario: destino que no
        // puede alcanzar (se metió una pared de por medio, el jugador se
        // movió) y se quedaría empujando contra algo para siempre.
        bool arrived = Vector2.Distance(position, hoverTarget) <= ArrivalRadius;

        if (relocateTimer <= 0f || (arrived && !pausing))
        {
            PickHoverTarget();
        }

        if (!pausing) MoveTowards(hoverTarget, driftSpeed);
    }

    /// <summary>Los brincos en el lugar, para cuando se para unos segundos en
    /// un punto. Es una gravedad de juguete y no la física del motor: el gato
    /// no tiene Rigidbody (no tiene NADA de física, es lo que lo hace
    /// invulnerable de verdad), así que el brinco se integra a mano.
    ///
    /// Cada brinco sortea su propia fuerza, así que salen de todas las
    /// alturas, y entre uno y otro espera un rato distinto. Esos dos sorteos
    /// son todo el "caóticamente de arriba a abajo": con una fuerza fija y una
    /// espera fija quedaría un rebote en loop, que es lo contrario de lo que
    /// tiene que leerse.</summary>
    private void UpdateIdleHop()
    {
        if (!pausing)
        {
            // Mientras viaja NO brinca, pero el brinco que estaba en el aire
            // se baja suave en vez de cortarse de golpe.
            hopVelocity = 0f;
            hopOffset = Mathf.MoveTowards(hopOffset, 0f, 4f * Time.deltaTime);
            return;
        }

        hopDelayTimer -= Time.deltaTime;

        if (hopOffset <= 0f && hopDelayTimer <= 0f)
        {
            hopDelayTimer = Random.Range(idleHopDelay.x, idleHopDelay.y);
            hopVelocity = Random.Range(idleHopImpulse.x, idleHopImpulse.y);
        }

        if (hopVelocity == 0f && hopOffset <= 0f) return;

        hopVelocity -= IdleHopGravity * Time.deltaTime;
        hopOffset += hopVelocity * Time.deltaTime;

        if (hopOffset <= 0f)
        {
            hopOffset = 0f;
            hopVelocity = 0f;
        }
    }

    /// <summary>Elige el próximo punto donde quedarse flotando, siempre en los
    /// alrededores del jugador y siempre sobre piso (o sobre un pozo — vuela,
    /// pero bajo, así que una pared sí lo frena). Si ningún punto sorteado
    /// sirve, se queda donde está en vez de forzar uno: forzar un destino sin
    /// revisar el camino es exactamente lo que metía al gato adentro de las
    /// paredes.</summary>
    private void PickHoverTarget()
    {
        Vector2 position = transform.position;
        Vector2 playerPos = player.position;

        // Cada tanto, en vez de salir disparado, FRENA: se queda donde está
        // unos segundos brincando en el lugar (ver `UpdateIdleHop`). El
        // contraste es lo que hace la gracia — si no frenara nunca, el ir y
        // venir constante se volvería un zumbido de fondo y dejaría de
        // leerse como emoción.
        if (Random.value < pauseChance)
        {
            pausing = true;
            hoverTarget = position;
            relocateTimer = Random.Range(pauseDuration.x, pauseDuration.y);
            hopDelayTimer = 0f;
            return;
        }

        pausing = false;
        relocateTimer = Random.Range(relocateInterval.x, relocateInterval.y);

        for (int attempt = 0; attempt < HoverPickAttempts; attempt++)
        {
            Vector2 direction = Random.insideUnitCircle;
            if (direction.sqrMagnitude < 0.0001f) continue;

            Vector2 candidate = playerPos + direction.normalized * Random.Range(hoverRadiusRange.x, hoverRadiusRange.y);

            if (Vector2.Distance(position, candidate) < minDartTravel) continue;
            if (IsBlocked(candidate)) continue;
            if (!IsPathClear(position, candidate)) continue;

            hoverTarget = candidate;
            return;
        }

        hoverTarget = position;
    }

    /// <summary>La altura y el giro del sprite. El gato es un HIJO de la raíz,
    /// así que esto mueve solo al gato mientras la sombra se queda abajo en la
    /// raíz — que es justo lo que vende la ilusión de que flota: la distancia
    /// entre el bicho y su sombra.</summary>
    private void UpdateFloatVisual()
    {
        if (catTransform == null) return;

        // El brinco se calcula ACÁ y no al final de `UpdateHoverMovement`,
        // que es donde se decide si está parado o viajando: ese método se
        // corta antes de llegar al final cuando el gato sale a perseguir al
        // jugador de lejos, y en esos tramos el brinco quedaba congelado a
        // media altura en vez de bajarse.
        UpdateIdleHop();

        bobPhase += Time.deltaTime * bobSpeed;
        float bob = Mathf.Sin(bobPhase) * bobAmplitude;
        float height = floatHeight + bob + hopOffset;

        catTransform.localPosition = new Vector3(0f, height, 0f);

        UpdateCoinSpin();

        // La sombra se achica y se aclara cuanto más alto está, como una
        // sombra de verdad. El brinco también cuenta: cuando pega un salto
        // alto, la sombra se achica abajo y eso es lo que le da el peso.
        if (shadowTransform != null && shadowRenderer != null)
        {
            float lift = Mathf.Clamp01(height / Mathf.Max(0.01f, floatHeight + bobAmplitude + idleHopImpulse.y * 0.1f));
            float shrink = Mathf.Lerp(1.05f, 0.8f, lift);

            shadowTransform.localScale = new Vector3(groundShadowWidth * shrink, groundShadowHeight * shrink, 1f);
            shadowRenderer.color = new Color(groundShadowColor.r, groundShadowColor.g, groundShadowColor.b,
                groundShadowColor.a * Mathf.Lerp(1.05f, 0.75f, lift));
        }
    }

    /// <summary>El giro de MONEDA — el gato dando vueltas sobre su eje
    /// vertical, mostrando la cara y el lomo.
    ///
    /// No es una rotación de verdad: en 2D no hay eje vertical para girar, y
    /// girar en Z (que es lo único que un sprite puede hacer solo) se ve como
    /// una calcomanía dando vueltas sobre la mesa, no como un bicho dándose
    /// vuelta. Así que se finge con dos cosas que juntas sí leen volumen:
    ///
    /// 1. EL ANCHO. Un objeto plano girando sobre su eje vertical se ve del
    ///    ancho del coseno del ángulo: entero de frente, nada de perfil. Eso
    ///    es la escala en X, y es lo que hace casi todo el trabajo.
    /// 2. LA CARA. Pasando los 90 grados, una moneda muestra el OTRO lado. Si
    ///    el dibujo no cambiara, el ojo lee "se achata y se desachata" en
    ///    lugar de "da la vuelta" — y por eso existe
    ///    `CatSpriteFactory.GetFloatingBackSprite`.
    ///
    /// Y encima un estirón a lo alto en el canto (`SpinStretch`), que es el
    /// squash and stretch clásico: compensa el área que se pierde a lo ancho
    /// y evita que el gato parezca desinflarse.</summary>
    private void UpdateCoinSpin()
    {
        if (spinTransform == null) return;

        spinAngle = Mathf.Repeat(spinAngle + spinSpeed * Time.deltaTime, 360f);

        float cos = Mathf.Cos(spinAngle * Mathf.Deg2Rad);
        float width = Mathf.Max(MinSpinWidth, Mathf.Abs(cos));

        spinTransform.localScale = new Vector3(width, 1f + (1f - Mathf.Abs(cos)) * SpinStretch, 1f);

        bool back = cos < 0f;
        if (back == showingBackFace) return;

        showingBackFace = back;
        SetFace(back ? floatingBackSprite : floatingSprite);
    }

    /// <summary>Cambia la cara visible. El brillo del cuerpo se cambia junto
    /// porque es la MISMA silueta encendida: si se quedara con la cara de
    /// adelante mientras el gato muestra el lomo, en la despedida (cuando el
    /// brillo sube a alfa lleno) se vería la cara de un gato encima del lomo
    /// del otro.</summary>
    private void SetFace(Sprite face)
    {
        if (face == null) return;

        if (catRenderer != null) catRenderer.sprite = face;
        if (bodyGlowRenderer != null) bodyGlowRenderer.sprite = face;
    }

    private void UpdateGlowVisual()
    {
        if (haloRenderer != null)
        {
            float pulse = 1f + Mathf.Sin(bobPhase * haloPulseSpeed) * haloPulseAmount;
            haloRenderer.transform.localScale = new Vector3(haloScale * pulse, haloScale * pulse, 1f);
        }

        // Los rayos sí giran en Z, parejo y a su propio ritmo. Antes giraban
        // descontando la velocidad del gato, porque el gato también giraba en
        // Z y había que despegar una cosa de la otra; ahora el gato gira como
        // moneda (no rota nada) y los rayos quedan libres de girar solos,
        // que es como se lee luz saliendo de atrás.
        if (raysRenderer != null)
        {
            raysRenderer.transform.localRotation = Quaternion.Euler(0f, 0f,
                raysRenderer.transform.localEulerAngles.z + raysSpinSpeed * Time.deltaTime);
        }
    }

    /// <summary>Emite chispas al ritmo de `currentSparkInterval`, que cada
    /// etapa va cambiando (más seguidas mientras carga, a lo loco cuando
    /// revienta). Se autorregula con su propio reloj: quien la llama lo hace
    /// todos los cuadros y no tiene que llevar ninguna cuenta aparte — tener
    /// DOS reloj es lo que hacía que las etapas finales no emitieran nada,
    /// porque el temporizador de afuera reseteaba el de adentro antes de que
    /// llegara a cero.</summary>
    private void EmitSparks()
    {
        sparkTimer -= Time.deltaTime;
        if (sparkTimer > 0f) return;

        sparkTimer = Random.Range(currentSparkInterval.x, currentSparkInterval.y);

        SpawnOneSpark();
    }

    private void SpawnOneSpark()
    {
        GameObject obj = new GameObject("ChispaDeGato");
        obj.transform.position = catTransform.position;

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = GlowSpriteFactory.Spark;
        renderer.color = glowColor;
        renderer.sortingOrder = catRenderer.sortingOrder + 2;

        Vector2 direction = Random.insideUnitCircle;
        if (direction.sqrMagnitude < 0.0001f) direction = Vector2.up;

        CatGlowSpark spark = obj.AddComponent<CatGlowSpark>();
        spark.Launch(direction.normalized * Random.Range(1.6f, 3.8f), Random.Range(0.3f, 0.6f),
            Random.Range(0.14f, 0.3f));
    }

    private void StartCharging()
    {
        phase = CatPhase.Charging;
        phaseTimer = chargeDuration;

        ShowBanner("EL GATITO SE DESPIDE",
            "Se va contento, cargado de luz. Lo que te deja al irse te lo ganaste tú.");
    }

    /// <summary>Carga de energía: el cuerpo entero se va poniendo blanco y el
    /// halo crece, el gato gira cada vez más rápido. Es el aviso visual de que
    /// algo grande está por pasar.</summary>
    private void UpdateCharging()
    {
        phaseTimer -= Time.deltaTime;

        float t = 1f - Mathf.Clamp01(phaseTimer / Mathf.Max(0.01f, chargeDuration));

        if (bodyGlowRenderer != null)
        {
            bodyGlowRenderer.color = new Color(1f, Mathf.Lerp(1f, 0.95f, t), Mathf.Lerp(1f, 0.75f, t), t * 0.9f);
        }

        if (haloRenderer != null)
        {
            float grown = haloScale * Mathf.Lerp(1f, 2.2f, t);
            haloRenderer.transform.localScale = new Vector3(grown, grown, 1f);
            haloRenderer.color = new Color(glowColor.r, glowColor.g, glowColor.b, Mathf.Lerp(0.75f, 1f, t));
        }

        // Se va embalando hasta el doble de su tope normal: el giro cada vez
        // más rápido es el aviso de que algo grande está por pasar.
        spinSpeed = Mathf.Sign(spinSpeed == 0f ? 1f : spinSpeed) * Mathf.Lerp(spinSpeedRange.y, 2200f, t);

        // Chispas cada vez más seguidas a medida que carga.
        currentSparkInterval = Vector2.Lerp(sparkInterval, new Vector2(0.015f, 0.04f), t);
        EmitSparks();
        UpdateHoverMovement();

        if (phaseTimer <= 0f) ExplodeIntoCoins();
    }

    /// <summary>La explosión de monedas. El gato NO desaparece acá a propósito:
    /// revienta de felicidad, se queda brillando en el aire mientras caen, y
    /// recién después se va para arriba.</summary>
    private void ExplodeIntoCoins()
    {
        phase = CatPhase.Showering;
        phaseTimer = showerLinger;

        ArrowFx.Burst(catTransform.position, 40, glowColor, 0.2f, 0.55f, 0.5f);

        CoinPickup prefab = LootDropperBase.FindSharedCoinPrefab();
        if (prefab != null)
        {
            int count = Random.Range(coinBurstRange.x, coinBurstRange.y + 1);
            for (int i = 0; i < count; i++)
            {
                CoinPickup coin = Instantiate(prefab, catTransform.position, Quaternion.identity);
                coin.Setup(coinValue);

                // Cada moneda con su propio radio: con uno solo saldrían todas
                // al mismo anillo y se vería como una rueda, no como una
                // explosión.
                coin.SetScatterRadius(Random.Range(coinScatterRange.x, coinScatterRange.y), 0.5f);
            }
        }

        // Una tanda grande de chispas de golpe, al ritmo del reventón. Van por
        // SpawnOneSpark directo y no por EmitSparks justamente para saltear el
        // reloj: acá no hay ritmo, es todo junto.
        for (int i = 0; i < 24; i++) SpawnOneSpark();
    }

    private void UpdateShowering()
    {
        phaseTimer -= Time.deltaTime;

        currentSparkInterval = new Vector2(0.04f, 0.1f);
        EmitSparks();

        UpdateSpin();
        UpdateHoverMovement();

        if (phaseTimer <= 0f)
        {
            phase = CatPhase.Ascending;
            ascendSpeed = 2.5f;
        }
    }

    /// <summary>Se va para arriba acelerando hasta salirse de la pantalla.
    /// Acá no se revisan paredes a propósito: ya está saliendo de la escena,
    /// y frenarlo contra un muro mientras se va se vería peor que dejarlo
    /// pasar.</summary>
    private void UpdateAscending()
    {
        ascendSpeed += ascendAcceleration * Time.deltaTime;
        transform.position += Vector3.up * ascendSpeed * Time.deltaTime;

        if (shadowRenderer != null) shadowRenderer.enabled = false;

        // Girando como un trompo mientras se va. Pasa por `UpdateCoinSpin`
        // igual que el resto del show, así no hay dos formas distintas de
        // hacer girar al mismo gato.
        spinSpeed = 1500f;
        UpdateCoinSpin();

        currentSparkInterval = new Vector2(0.02f, 0.045f);
        EmitSparks();

        if (IsOffScreenAbove()) Destroy(gameObject);
    }

    private bool IsOffScreenAbove()
    {
        Camera cam = Camera.main;
        if (cam == null) return transform.position.y > 1000f;

        Vector3 viewport = cam.WorldToViewportPoint(transform.position);
        return viewport.y > 1.3f;
    }

    /// <summary>Profundidad contra el jugador. Este proyecto no tiene orden por
    /// Y (en Graphics Settings el Transparency Sort Mode es Default sobre el
    /// eje Z), así que la profundidad la decide el sorting order a mano y nada
    /// se acomoda solo.</summary>
    private void UpdateDepthSorting()
    {
        if (catRenderer == null || playerSprite == null) return;

        float delta = transform.position.y - playerSprite.transform.position.y;

        if (depthInitialized && Mathf.Abs(delta) < DepthFlipDeadzone) return;
        depthInitialized = true;

        int baseOrder = playerSprite.sortingOrder;
        int order = delta < 0f ? baseOrder + 1 : baseOrder - 2;

        if (catRenderer.sortingOrder == order) return;

        ApplySortingOrder(order);
    }

    private void ApplySortingOrder(int order)
    {
        catRenderer.sortingOrder = order;

        if (shadowRenderer != null) shadowRenderer.sortingOrder = order - 1;
        if (raysRenderer != null) raysRenderer.sortingOrder = order - 2;
        if (haloRenderer != null) haloRenderer.sortingOrder = order - 1;
        if (bodyGlowRenderer != null) bodyGlowRenderer.sortingOrder = order + 1;
    }

    /// <summary>Mueve la raíz respetando paredes y objetos sólidos. El gato no
    /// tiene collider (es lo que lo hace invulnerable de verdad), así que la
    /// física no lo frena: la colisión se resuelve acá consultando los
    /// tilemaps. Si el paso cae en algo sólido se reintenta sobre un eje a la
    /// vez, que es lo que lo hace deslizarse a lo largo de la pared en vez de
    /// clavarse o atravesarla.</summary>
    private void MoveTowards(Vector2 target, float speed)
    {
        Vector2 position = transform.position;
        Vector2 next = Vector2.MoveTowards(position, target, speed * Time.deltaTime);

        if (IsBlocked(next))
        {
            Vector2 slideX = new Vector2(next.x, position.y);
            Vector2 slideY = new Vector2(position.x, next.y);

            if (!IsBlocked(slideX)) next = slideX;
            else if (!IsBlocked(slideY)) next = slideY;
            else return;
        }

        transform.position = new Vector3(next.x, next.y, transform.position.z);
    }

    /// <summary>True si ese punto cae en una pared o un objeto sólido. Los
    /// pozos NO cuentan: el gato vuela, así que un hueco lo cruza por arriba.</summary>
    private bool IsBlocked(Vector2 worldPosition)
    {
        if (blockingTilemaps == null) return false;

        for (int i = 0; i < blockingTilemaps.Length; i++)
        {
            Tilemap map = blockingTilemaps[i];
            if (map == null) continue;

            if (map.GetTile(map.WorldToCell(worldPosition)) != null) return true;
        }

        return false;
    }

    /// <summary>True si se puede ir en línea recta de un punto al otro sin
    /// cruzar nada sólido. Revisar solo el punto de llegada no alcanza: un
    /// destino válido del otro lado de una pared hace que el gato salga
    /// disparado y la atraviese.</summary>
    private bool IsPathClear(Vector2 from, Vector2 to)
    {
        for (int i = 1; i <= PathSamples; i++)
        {
            if (IsBlocked(Vector2.Lerp(from, to, i / (float)PathSamples))) return false;
        }

        return true;
    }

    private void OnDestroy()
    {
        // Ver `escortingCount`: se descuenta recién acá, cuando el gato de
        // verdad se fue de la pantalla, y no al empezar la despedida.
        if (isEscorting)
        {
            isEscorting = false;
            escortingCount = Mathf.Max(0, escortingCount - 1);
        }

        if (activeEscort == this) activeEscort = null;

        // Si se destruye estando todavía enjaulado (recarga de escena), hay que
        // soltar la celda igual: `DynamicObstacles` es estático y sobrevive.
        if (cagedCats.Remove(this)) UnregisterCageObstacle();
    }

    /// <summary>Cuanto mas se queda en pantalla lo que dice el gato.
    ///
    /// Lo que el gato dice al salir de la jaula no es un aviso de sistema: es
    /// una frase, y con los cuatro segundos de un aviso cualquiera se iba
    /// cuando el jugador —que ademas acaba de romper algo y esta mirando las
    /// particulas— recien empezaba a leerla.</summary>
    private const float BannerExtraSeconds = 3f;

    private void ShowBanner(string headline, string detail)
    {
        AbilityUnlockBanner banner = FindObjectOfType<AbilityUnlockBanner>();
        if (banner != null) banner.ShowAlert(headline, detail, BannerExtraSeconds);
    }

    private static Sprite solidPixelSprite;

    private static Sprite GetSolidPixelSprite()
    {
        if (solidPixelSprite != null) return solidPixelSprite;

        Texture2D tex = new Texture2D(1, 1);
        tex.filterMode = FilterMode.Point;
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();

        solidPixelSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1);
        return solidPixelSprite;
    }

    private static Sprite shadowSprite;

    /// <summary>Óvalo sólido pixelado, igual que la sombra del jugador y la de
    /// los goblins — un disco blanco de 16px con `FilterMode.Point` y Pixels
    /// Per Unit igual al tamaño, así el sprite mide exactamente 1 unidad de
    /// mundo y el ancho/alto los decide la escala del transform.</summary>
    private static Sprite GetShadowSprite()
    {
        if (shadowSprite != null) return shadowSprite;

        const int size = 16;
        Texture2D tex = new Texture2D(size, size);
        tex.filterMode = FilterMode.Point;

        float radius = size * 0.5f;
        Vector2 center = new Vector2(radius - 0.5f, radius - 0.5f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool inside = Vector2.Distance(new Vector2(x, y), center) <= radius - 0.5f;
                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
        }

        tex.Apply();
        shadowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return shadowSprite;
    }
}

/// <summary>
/// Un pedazo de barrote volando después de que revienta la jaula — sale
/// disparado girando, frena por roce y se desvanece. Vive acá y no en su
/// propio archivo por el mismo criterio que `ShadowTint` dentro de
/// `ShadowClone.cs`: no tiene ningún sentido fuera de la rotura de la jaula.
/// </summary>
public class CageDebris : MonoBehaviour
{
    private Vector2 velocity;
    private float spin;
    private float lifetime;
    private float timer;
    private SpriteRenderer renderer2d;

    public void Launch(Vector2 initialVelocity, float life)
    {
        velocity = initialVelocity;
        lifetime = Mathf.Max(0.05f, life);
        timer = lifetime;
        spin = Random.Range(-540f, 540f);
        renderer2d = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        timer -= Time.deltaTime;

        transform.position += (Vector3)(velocity * Time.deltaTime);
        transform.Rotate(0f, 0f, spin * Time.deltaTime);

        // Roce: frena parejo hasta quedarse quieto, como metal cayendo al piso.
        velocity *= 1f - Mathf.Min(0.95f, 4f * Time.deltaTime);

        if (renderer2d != null)
        {
            Color c = renderer2d.color;
            renderer2d.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(timer / lifetime));
        }

        if (timer <= 0f) Destroy(gameObject);
    }
}

/// <summary>
/// Una chispa de luz saliendo disparada del gatito rescatado: vuela hacia
/// afuera, se achica y se apaga. Misma idea que `CageDebris` — vive al lado de
/// quien la usa porque no tiene sentido en ningún otro lado.
/// </summary>
public class CatGlowSpark : MonoBehaviour
{
    private Vector2 velocity;
    private float lifetime;
    private float timer;
    private float startScale;
    private SpriteRenderer renderer2d;

    public void Launch(Vector2 initialVelocity, float life, float scale)
    {
        velocity = initialVelocity;
        lifetime = Mathf.Max(0.05f, life);
        timer = lifetime;
        startScale = scale;
        renderer2d = GetComponent<SpriteRenderer>();

        transform.localScale = new Vector3(scale, scale, 1f);
    }

    private void Update()
    {
        timer -= Time.deltaTime;

        transform.position += (Vector3)(velocity * Time.deltaTime);
        velocity *= 1f - Mathf.Min(0.95f, 2.5f * Time.deltaTime);

        float t = Mathf.Clamp01(timer / lifetime);
        transform.localScale = new Vector3(startScale * t, startScale * t, 1f);

        if (renderer2d != null)
        {
            Color c = renderer2d.color;
            renderer2d.color = new Color(c.r, c.g, c.b, t);
        }

        if (timer <= 0f) Destroy(gameObject);
    }
}
