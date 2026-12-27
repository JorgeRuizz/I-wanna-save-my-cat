using UnityEngine;

/// <summary>
/// Habilidad especial "Sombra" — un clon tuyo completamente negro, la pura
/// silueta del jugador, que te sigue parado espalda con espalda: se ubica justo detrás de vos (del lado opuesto
/// a hacia dónde estás mirando) y mira para el lado contrario, como si fueran
/// dos jugadores cuidándose las espaldas. Si vos mirás hacia abajo, él mira
/// hacia arriba; si caminás, camina; si te das vuelta, se da vuelta con vos.
///
/// Que mire para el lado contrario no es solo estético: TODO lo que hagas, lo
/// hace la sombra hacia el lado opuesto. Si apuntás a 45° y disparás una
/// flecha de fuego, la sombra apunta a 225° y dispara la misma flecha de
/// fuego; lo mismo con la daga, la Daga Automática, el Boomerang, las Dagas
/// Arrojadizas, los Meteoros Dirigidos, los Huesos y las Hachas. Cada copia
/// tira sus PROPIAS variantes al azar (cuántos proyectiles, dispersión,
/// retrasos, críticos), así que no es un calco cuadro por cuadro: es la misma
/// habilidad, al mismo tiempo, para el otro lado.
///
/// Cómo se engancha cada habilidad: ninguna sabe nada de esta clase. Todas
/// preguntan por `ShadowClone` (el punto único de consulta) al final de su
/// propio lanzamiento de siempre. Ver ese archivo para el oscurecido de los
/// sprites/partículas de la sombra y para el multiplicador de daño.
///
/// La silueta no necesita arte nuevo ni shader propio: usa el MISMO
/// Animator Controller del jugador (mismos clips, mismos estados Idle_/Walk_
/// Up/Down/Side) pero reproduciendo el estado de la dirección CONTRARIA, con
/// el color del SpriteRenderer en casi negro. Como "Sprites/Default"
/// multiplica el color por el del sprite, eso da la silueta exacta del
/// jugador (recortada por el alfa del propio sprite) sin dibujar nada.
///
/// SE ENCIENDE Y SE APAGA A GUSTO (tecla X). Es el primer tipo de habilidad
/// de este juego que funciona así: las demás son pasivas (están siempre) o de
/// un uso con recarga. Esta se queda prendida indefinidamente hasta que el
/// jugador decida apagarla, y vuelve con otra pulsación.
///
/// NO ES UN LUJO. La Sombra copia TODO ataque hacia el lado contrario, y eso a
/// veces es justo lo que no querés: una Flecha de Luz disparada al revés
/// convierte a un enemigo que tenías de espaldas, los meteoros caen donde no
/// mirás, y la silueta encima tapa cosas. Una habilidad que no se puede apagar
/// es una habilidad que en algunas situaciones juega en contra, y el jugador no
/// tiene con qué responder.
///
/// El apagado NO desbloquea ni bloquea nada: `PlayerProgress.ShadowCloneUnlocked`
/// sigue en true y la fila del HUD sigue ahí, nada más que atenuada. Es un
/// interruptor, no una pérdida.
///
/// Mejora propia en la Tienda de Habilidades — UN solo botón, 5 niveles
/// (`PlayerProgress.ShadowCloneUpgradePurchases`): sube cuánto pega la copia,
/// del 50% del daño tuyo (sin mejoras) al 100% en el nivel 5. Ver
/// `ShadowClone.DamageMultiplier`.
/// </summary>
public class ShadowCloneAbility : MonoBehaviour
{
    [Header("Dónde se para (espalda con espalda: detrás del jugador, del lado opuesto a hacia dónde mira)")]
    [Tooltip("Distancia entre el jugador y la sombra. Chica a propósito: tienen que leerse como dos espaldas pegadas, no como un acompañante que te sigue de lejos (para eso ya está el Vampiro Acompañante).")]
    [SerializeField] private float backOffset = 0.5f;
    [Tooltip("Qué tan rápido se acomoda a su lugar cuando girás o te movés. Alto a propósito: si se retrasa mucho, los ataques de la sombra salen desde donde estaba hace un rato y se sienten desincronizados de los tuyos.")]
    [SerializeField] private float followLerpSpeed = 16f;

    [Header("Modo defensor")]
    [SerializeField] private float threatRadius = 5f;
    [SerializeField] private float defensiveRingRadius = 0.72f;
    [SerializeField] private float defensiveArrowInterval = 1.15f;
    [SerializeField] private float defensiveDaggerInterval = 0.65f;
    [SerializeField] private float defensiveDaggerRange = 1.8f;
    [SerializeField] private float defensiveMoveSpeed = 8f;
    [SerializeField] private float defensiveTargetRefresh = 0.18f;

    [Header("Silueta (negro casi puro — el alfa del propio sprite del jugador es el que le da la forma)")]
    [SerializeField] private Color silhouetteColor = new Color(0.03f, 0.03f, 0.06f, 0.92f);

    [Header("Profundidad — se ordena sola según quién esté más abajo en pantalla, como cualquier otro cuerpo (ver UpdateDepthSorting)")]
    [Tooltip("Cuánto se le suma al orden del jugador cuando la sombra está MÁS ABAJO que él (o sea más cerca de la cámara): va por delante y lo tapa.")]
    [SerializeField] private int frontSortingOrderOffset = 1;
    [Tooltip("Cuánto se le suma al orden del jugador cuando la sombra está MÁS ARRIBA (más lejos): va por detrás y el jugador la tapa.")]
    [SerializeField] private int backSortingOrderOffset = -1;
    [Tooltip("Zona muerta, en unidades de mundo, para no parpadear cuando los dos están casi a la misma altura (caminando de costado, por ejemplo): mientras la diferencia de altura sea menor que esto, se queda en el orden que ya tenía en vez de cambiar varias veces por segundo.")]
    [SerializeField] private float depthFlipDeadzone = 0.05f;

    [Header("Sombra EN EL PISO de la propia Sombra — mismo estilo sólido pixeleado que el resto del juego (Centro de Energía, Goblins, Vampiro): un óvalo fijo a sus pies. A diferencia de esos, no necesita ningún truco de \"se queda quieta mientras el cuerpo flota\" — el clon camina pegado al piso igual que el jugador, así que alcanza con que lo siga tal cual, sin tocarlo cuadro a cuadro.")]
    [SerializeField] private float groundShadowWidth = 0.42f;
    [SerializeField] private float groundShadowHeight = 0.18f;
    [Tooltip("En unidades LOCALES relativas al clon ('Sombra'), que cada cuadro copia la escala del JUGADOR (ver Update) — y el jugador en esta escena tiene escala 2, así que el offset real en pantalla termina siendo el DOBLE de este número. 0.11 es a propósito el mismo valor que ya usa la sombra de verdad del jugador (el GameObject \"Shadow\" bajo Player en la escena) — antes esto estaba en 0.22 sin tener en cuenta esa escala, y la sombra salía el doble de abajo de lo que debía.")]
    [SerializeField] private float groundShadowYOffset = 0.11f;
    [SerializeField] private Color groundShadowColor = new Color(0f, 0f, 0f, 0.55f);

    [Header("PRUEBA — arranca desbloqueada, sin tener que buscar el item")]
    // APAGADO. Estaba prendido y rompia el tutorial de dos formas a la vez: el
    // jugador aparecia con la Sombra YA puesta antes de que el gato se la
    // regalara, y como ya la tenia, el item de la caja se contaba como MEJORA en
    // vez de como desbloqueo — asi que el dialogo "acabas de aprender la
    // habilidad mas importante" salia despues de recibir una mejora de algo que
    // el jugador nunca vio aparecer.
    [Tooltip("Prendido, la habilidad ya está desbloqueada al iniciar la partida, como si hubieras agarrado el item del cofre — está así para poder probarla cómodo.\n\nAPAGALO cuando la quieras jugar de verdad: mientras esté prendido, la Sombra nunca se gana agarrando el item (siempre va a estar), y los cofres que la saquen la van a ofrecer como MEJORA en vez de como desbloqueo.")]
    [SerializeField] private bool unlockedForTesting = false;

    [Header("Interruptor — la Sombra se enciende y se apaga a gusto")]
    [Tooltip("X: libre, al alcance de la mano izquierda sin soltar WASD, y sin choques (Q y E son rotar/interactuar, Espacio es Dash, F es Ventisca y Trepar, R reinicia, Escape cierra paneles).")]
    [SerializeField] private KeyCode toggleKey = KeyCode.X;
    [Tooltip("Que tan atenuada queda su fila del HUD mientras esta apagada. Atenuada y NO escondida a proposito: esconderla diria \"perdiste la habilidad\", y lo que paso es que la apagaste.")]
    [SerializeField] [Range(0f, 1f)] private float hudAlphaWhenOff = 0.35f;

    [Header("Indicador en el HUD (solo ícono, sin selección)")]
    [Tooltip("La fila del HUD. Se puede dejar en None: si no esta asignada se busca por nombre la que arma AbilitiesHudIconStyler (ver ResolveHudRow). De hecho nunca estuvo asignada, y por eso la Sombra fue la unica habilidad del juego sin icono en el HUD.")]
    [SerializeField] private GameObject shadowHudRow;

    [Header("Referencias (se autocompletan solas si las dejás en None)")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private SpriteRenderer playerSprite;
    [Header("Caída por hueco")]
    [SerializeField] [Range(0.04f, 0.3f)] private float holeFallFadeDuration = 0.12f;

    /// <summary>Si el jugador la quiere prendida. Arranca en true: una
    /// habilidad recien ganada tiene que estar funcionando, no esperando a que
    /// alguien descubra que hay que encenderla.
    ///
    /// Es de instancia y no un estatico de `PlayerProgress`, asi que no se
    /// guarda con la partida: al volver a entrar, la Sombra esta prendida. Es
    /// la opcion indulgente — lo contrario seria que alguien retome su partida y
    /// no entienda por que su habilidad "no funciona".</summary>
    private bool switchedOn = true;

    private CanvasGroup hudRowGroup;
    private PlayerAttack playerAttack;
    private PlayerMelee playerMelee;
    private EnergyCenterEffects energyCenterEffects;
    private UnityEngine.Tilemaps.Tilemap[] shadowObstacleTilemaps;
    private readonly Collider2D[] threatBuffer = new Collider2D[64];
    private System.Collections.Generic.List<Vector2> normalFollowPath;
    private Vector2 normalFollowPathCell;
    private GoblinAI defensiveTarget;
    private int normalFollowPathIndex;
    private float targetRefreshTimer;
    private float defensiveArrowTimer;
    private float defensiveDaggerTimer;
    private float normalFollowPathRefreshTimer;
    private bool hasNormalFollowPathCell;
    private bool timeScaleRequested;
    private const float DefensiveTimeScale = 1f / 3f;
    private const float NormalFollowPathRefresh = 0.22f;
    private const float NormalFollowWaypointRadius = 0.12f;

    private GameObject shadow;
    private SpriteRenderer groundShadowSprite;
    private bool suppressedForHoleFall;
    private float holeFallFadeAlpha = 1f;

    // ====================== EL LIBRERO LA CORROMPE ======================
    //
    // El archivo de los minijuegos esta hecho de magia escrita, y la Sombra
    // es una COPIA del mago: algo que el mueble no sabe leer. Acercarla lo
    // hace cortocircuitar, y la copia se llena de estatica hasta apagarse.
    //
    // Son DOS umbrales y hacen cosas distintas (ver `BookshelfJammer`):
    //
    //  - A 5 casillas la Sombra deja de ATACAR y de copiar habilidades. Sigue
    //    ahi, visible, temblando — pero no sirve.
    //  - A 3 casillas directamente DESAPARECE, y el icono del HUD se corrompe
    //    con ella.
    //
    // Y SE DESHACE SOLO al alejarse, sin costo ni cooldown: el jugador tiene
    // que entender que no perdio la habilidad, y la unica forma de que lo
    // entienda es que todo vuelva exactamente a como estaba.
    private float jamAmount;
    private ShadowJamEffect jamEffect;

    /// <summary>Cuanto la esta corrompiendo el librero ahora mismo, de 0 a 1.
    /// Lo lee el icono del HUD (ver `SwitchableAbilityButtons`) para
    /// glitchearse junto con ella.</summary>
    public float JamAmount => jamAmount;

    /// <summary>Desde donde se midio la interferencia este cuadro (el
    /// jugador; ver el comentario largo en `Update`). Lo necesitan los
    /// libreros para saber su propia distancia SIN volver a elegir un ancla:
    /// dos anclas distintas serian dos verdades que se pueden desfasar, y se
    /// veria un mueble chispeando con la Sombra ya sana, o al reves.</summary>
    public Vector2 JamProbe => transform.position;
    private SpriteRenderer shadowSprite;
    private bool shadowInFront;

    /// <summary>Lo consulta `ShadowClone.Active`, que es lo que mira cada
    /// habilidad antes de copiarse. Incluye `enabled` a propósito: al morir,
    /// `PlayerDeathHandler` apaga este componente igual que el resto de las
    /// habilidades, así que con eso solo ya deja de copiar todo.</summary>
    /// <summary>Si la Sombra esta operativa AHORA.
    ///
    /// LA INTERFERENCIA ENTRA ACA Y NO EN CADA HABILIDAD, y eso es lo que
    /// hace que el pedido se cumpla entero con una linea: todo lo que copia
    /// un ataque a la Sombra pregunta por `ShadowClone.Active`, que es esto
    /// (la Rafaga de Huesos, la daga, las flechas, los meteoros...). Apagando
    /// la fuente, TODAS dejan de copiar a la vez — incluidas las que alguien
    /// agregue maniana.
    ///
    /// Notar que no exige que este INVISIBLE: entre las 5 y las 3 casillas la
    /// Sombra se sigue viendo, temblando, pero ya no sirve. Esa es
    /// justamente la ventana en la que el jugador puede darse cuenta y
    /// alejarse.</summary>
    public bool IsActive => PlayerProgress.ShadowCloneUnlocked && enabled && !suppressedForHoleFall
        && shadow != null && shadow.activeSelf && jamAmount <= 0f;

    /// <summary>Desde dónde salen los ataques de la sombra — su posición, no
    /// la del jugador.</summary>
    public Vector2 ShadowPosition => shadow != null ? (Vector2)shadow.transform.position : (Vector2)transform.position;
    public bool IsBookMinigameActive
    {
        get
        {
            if (energyCenterEffects == null) energyCenterEffects = FindObjectOfType<EnergyCenterEffects>();
            return energyCenterEffects != null && energyCenterEffects.IsBookReadingAbsorbed
                && AbilityBookWindow.IsOpen;
        }
    }
    public bool DefensiveModeActive => switchedOn && IsActive && IsBookMinigameActive;
    public bool HasNormalArrowForDefense => playerAttack != null
        && playerAttack.AmmoOf(ArrowType.Normal) > 0 && defensiveArrowTimer <= 0f;
    public bool HasValidDefensiveTarget => IsValidThreat(defensiveTarget);

    public Vector2 GetDefensiveAimDirection()
    {
        if (!IsValidThreat(defensiveTarget)) return GetFacing();
        Vector2 direction = (Vector2)defensiveTarget.transform.position - ShadowPosition;
        return direction.sqrMagnitude > 0.0001f ? direction.normalized : GetFacing();
    }

    private void Awake()
    {
        instance = this;

        ApplyTestingUnlock();

        if (playerController == null) playerController = GetComponent<PlayerController>();
        if (playerSprite == null) playerSprite = GetComponent<SpriteRenderer>();
        playerAttack = GetComponent<PlayerAttack>();
        playerMelee = GetComponent<PlayerMelee>();
        energyCenterEffects = FindObjectOfType<EnergyCenterEffects>();
        GameObject walls = GameObject.Find("Tilemap");
        GameObject objects = GameObject.Find("Objects");
        GameObject holes = GameObject.Find("Tilemap - Holes");
        shadowObstacleTilemaps = new UnityEngine.Tilemaps.Tilemap[3];
        shadowObstacleTilemaps[0] = walls != null ? walls.GetComponent<UnityEngine.Tilemaps.Tilemap>() : null;
        shadowObstacleTilemaps[1] = objects != null ? objects.GetComponent<UnityEngine.Tilemaps.Tilemap>() : null;
        shadowObstacleTilemaps[2] = holes != null ? holes.GetComponent<UnityEngine.Tilemaps.Tilemap>() : null;

        shadow = new GameObject("Sombra");
        shadow.transform.position = transform.position;

        shadowSprite = shadow.AddComponent<SpriteRenderer>();
        shadowSprite.color = silhouetteColor;
        if (playerSprite != null)
        {
            shadowSprite.sprite = playerSprite.sprite;
            shadowSprite.sortingLayerID = playerSprite.sortingLayerID;
            shadowSprite.sortingOrder = playerSprite.sortingOrder + backSortingOrderOffset;
        }

        // Sombra EN EL PISO del clon — hija de "Sombra" (el clon), no del
        // jugador, así lo sigue solo con el movimiento normal del padre sin
        // que haga falta ningún Update propio.
        GameObject groundShadowObj = new GameObject("SombraEnElPiso");
        groundShadowObj.transform.SetParent(shadow.transform, false);
        groundShadowObj.transform.localPosition = new Vector3(0f, -groundShadowYOffset, 0f);
        groundShadowObj.transform.localScale = new Vector3(groundShadowWidth, groundShadowHeight, 1f);

        SpriteRenderer groundShadowRenderer = groundShadowObj.AddComponent<SpriteRenderer>();
        groundShadowRenderer.sprite = GetGroundShadowSprite();
        groundShadowRenderer.color = groundShadowColor;
        groundShadowSprite = groundShadowRenderer;
        // Fijo, bien por debajo de los dos (jugador y silueta) — una sombra
        // pintada en el piso nunca necesita el vaivén de UpdateDepthSorting,
        // que es para cuerpos de verdad, no para una mancha plana.
        if (playerSprite != null) groundShadowRenderer.sortingOrder = playerSprite.sortingOrder - 2;

        // El player cicla las hojas azules en runtime. Copiar su controller
        // antiguo volvería a dibujar los sprites que estamos retirando; la
        // sombra tintada copia el cuadro ya animado del player en cada Update.

        shadow.SetActive(false);

        ShadowClone.Register(this);
    }

    private void OnDisable()
    {
        // Al morir, PlayerDeathHandler apaga este componente — que la sombra
        // desaparezca con él en vez de quedar parada sola en el lugar.
        if (shadow != null) shadow.SetActive(false);
        ResetNormalFollowPath();
        ReleaseTimeScale();
        defensiveTarget = null;
    }

    private void OnDestroy()
    {
        // Importa para la recarga completa de escena (tecla R): sin esto,
        // ShadowClone quedaría apuntando a un componente ya destruido.
        ShadowClone.Unregister(this);
        ReleaseTimeScale();

        if (shadow != null) Destroy(shadow);
    }

    /// <summary>Atajo de prueba (ver `unlockedForTesting`). Se vuelve a
    /// aplicar en cada Update y no solo en Awake a propósito: "Empezar de
    /// Nuevo" pasa por `PlayerProgress.ResetAll`, que apaga todos los
    /// desbloqueos — sin esto, la Sombra se perdería ahí y no volvería hasta
    /// recargar la escena. Para sacar el atajo del todo: borrar este método,
    /// las dos llamadas (Awake y Update) y el campo.</summary>
    private void ApplyTestingUnlock()
    {
        if (unlockedForTesting) PlayerProgress.ShadowCloneUnlocked = true;
    }

    private void Update()
    {
        ApplyTestingUnlock();

        // En cuanto empieza una caída se corta el movimiento y el ataque de
        // la copia. Solo el dibujo continúa durante unas centésimas para
        // desvanecerse; así no rodea el borde intentando perseguir al jugador.
        if (suppressedForHoleFall)
        {
            ReleaseTimeScale();
            holeFallFadeAlpha = Mathf.MoveTowards(holeFallFadeAlpha, 0f,
                Time.unscaledDeltaTime / Mathf.Max(0.01f, holeFallFadeDuration));
            if (holeFallFadeAlpha <= 0f && shadow != null && shadow.activeSelf)
                shadow.SetActive(false);
            return;
        }

        bool unlocked = PlayerProgress.ShadowCloneUnlocked;

        // El interruptor solo responde con el juego CORRIENDO: sin esto, la X
        // apagaria la Sombra mientras estas leyendo un dialogo del gato o
        // navegando la Tienda, donde la tecla no significa nada para el
        // jugador. `IsLivePlay` es el mismo "¿esta pausado?" que usan los
        // carteles (ver `ScreenBannerFactory`).
        if (unlocked && ScreenBannerFactory.IsLivePlay && PlayerInputLock.Allows && Input.GetKeyDown(toggleKey))
        {
            Toggle();
        }

        // ====================== SE MIDE DESDE EL JUGADOR ======================
        //
        // Y NO desde el cuerpo de la Sombra, aunque eso pareciera lo natural.
        // Medirlo desde ella se muerde la cola: cuando desaparece, su
        // transform deja de actualizarse y queda clavado donde se apago, asi
        // que la medicion tendria que saltar al jugador — y como la Sombra
        // esta media casilla por delante, la cuenta daria "afuera", volveria
        // a aparecer, volveria a dar "adentro" y se apagaria otra vez. Un
        // parpadeo de un cuadro justo en el borde, que ademas la dejaria
        // pegando de a ratos adentro del radio.
        //
        // Con el jugador como ancla no hay realimentacion: la distancia no
        // depende de nada que esta misma cuenta haya decidido. Es tambien lo
        // que el jugador tiene en la cabeza — se aleja EL del mueble — y la
        // media casilla de diferencia no se nota contra radios de 5 y 3.
        jamAmount = unlocked && switchedOn
            ? BookshelfJammer.AmountAt(transform.position)
            : 0f;

        // A 3 casillas desaparece: `jamAmount` llega a 1 y la Sombra se apaga
        // como si el juego no pudiera dibujarla.
        //
        // Y CON EL ROBO TOTAL DE UN ESPEJO, igual (ver `ShadowSiphon`): al
        // 100% chupado el jugador se queda sin Sombra y lo unico que queda de
        // ella es el reflejo que lo esta atacando con su energia.
        //
        // Sale por la MISMA puerta que el librero y no por una condicion
        // propia, porque esa puerta ya apaga todo lo demas de una: sin cuerpo
        // visible `IsActive` da false, y con eso ninguna de las diez
        // habilidades que la copian la copia. Es tambien lo que garantiza que
        // no quede una Sombra invisible pegando por su cuenta.
        bool shouldShow = unlocked && switchedOn && jamAmount < 1f
            && !ShadowSiphon.ShadowDrained;
        if (energyCenterEffects == null) energyCenterEffects = FindObjectOfType<EnergyCenterEffects>();
        bool shouldSlowGameplay = shouldShow && IsBookMinigameActive;
        if (shouldSlowGameplay && !timeScaleRequested)
        {
            GameplayTimeScale.RequestMultiplier(this, DefensiveTimeScale);
            timeScaleRequested = true;
        }
        else if (!shouldSlowGameplay) ReleaseTimeScale();

        // LA FILA DEL LISTADO GENERAL SE APAGA: esta habilidad ahora se mira y
        // se toca en el panel del jugador, al lado de su retrato (ver
        // `SwitchableAbilities`).
        //
        // Dejarla además en la lista de habilidades sería mostrar lo mismo dos
        // veces, y peor: en esa lista todo significa "la tengo", mientras que
        // de ésta lo que hay que leer es "está encendida". Dos cosas distintas
        // en el mismo lugar se leen como la misma.
        if (shadowHudRow == null) shadowHudRow = ResolveHudRow();
        if (shadowHudRow != null && shadowHudRow.activeSelf) shadowHudRow.SetActive(false);

        bool wasVisible = shadow.activeSelf;
        if (wasVisible != shouldShow)
        {
            shadow.SetActive(shouldShow);
            ResetNormalFollowPath();
        }

        // El temblor y las chispas (ver `ShadowJamEffect`). Se le avisa
        // SIEMPRE, tambien con cero: es lo que hace que al alejarse deje de
        // temblar en vez de quedarse vibrando.
        if (shadow != null)
        {
            if (jamEffect == null) jamEffect = ShadowJamEffect.Ensure(shadow);

            // ====================== EL ROBO DEL ESPEJO TAMBIEN SE VE ======================
            //
            // Pedido: "muestra el nivel de interferencia en el aspecto de la
            // Sombra mientras se drena".
            //
            // Se le pasa el MAYOR de los dos y no la suma: son dos cosas que
            // cuentan lo mismo —"esta Sombra se esta rompiendo"— y sumarlas
            // saturaria el efecto con el librero a media distancia y un espejo
            // apenas empezando.
            //
            // VA SOLO AL EFECTO, no al campo `jamAmount`. Ese campo es la
            // puerta que decide si la Sombra ATACA (ver `IsActive`), y
            // apagarle los ataques apenas un espejo empieza a chupar se comeria
            // todo el diseño del robo: la gracia es que la Sombra pega cada vez
            // MENOS, proporcional a lo que le sacaron, no que deje de pegar de
            // golpe. La supresion al 100% ya la hace `shouldShow`.
            if (jamEffect != null)
                jamEffect.SetAmount(Mathf.Max(jamAmount, ShadowSiphon.Stolen));
        }

        if (!shouldShow) return;

        UpdateDefensiveTarget();
        bool defending = DefensiveModeActive && IsValidThreat(defensiveTarget);
        Vector2 facing = defending
            ? ((Vector2)defensiveTarget.transform.position - (Vector2)shadow.transform.position).normalized
            : GetFacing();

        // Espalda con espalda: detrás del jugador respecto de hacia dónde
        // mira. Recién aparecida (o reaparecida después de morir) se planta de
        // una en su lugar, en vez de venir volando desde la posición vieja.
        Vector2 desired = defending ? ResolveDefensivePosition(defensiveTarget) : ResolveShadowPosition(facing);
        Vector2 current = shadow.transform.position;
        if (defending)
        {
            ResetNormalFollowPath();
            Vector2 next = Vector2.MoveTowards(current, desired,
                defensiveMoveSpeed * Time.deltaTime);
            if (!wasVisible && IsSafeShadowPosition(desired)) shadow.transform.position = desired;
            else if (IsSafeShadowPosition(next) && HasSafeSegment(current, next))
                shadow.transform.position = next;
        }
        else if (!wasVisible && IsSafeShadowPosition(desired))
        {
            shadow.transform.position = desired;
            ResetNormalFollowPath();
        }
        else
        {
            MoveNormalShadowAlongPath(current, desired, Time.deltaTime);
        }

        // Lo que le pase al cuerpo del jugador le pasa igual a la sombra — el
        // "pop" de escala de cada golpe de daga incluido.
        //
        // Y ENCIMA SE ACHICA CON LO QUE LE ROBEN (ver `ShadowSiphon`): es el
        // pedido textual, "cada unidad de energia robada hace que la sombra se
        // vuelva mas pequeña". Va multiplicado sobre la escala del jugador y
        // no escrito aparte, para que el "pop" de la daga siga notandose
        // tambien en una Sombra a medio comer.
        //
        // La mancha del piso cuelga de este mismo objeto, asi que se achica
        // con el: una sombra chiquita con su sombra de siempre en el piso se
        // leeria como que se alejo, no como que la estan consumiendo.
        shadow.transform.localScale = transform.localScale * ShadowSiphon.BodyScaleFactor;

        UpdateDepthSorting();
        UpdateMirroredAnimation(facing, !defending);
    }

    private void LateUpdate()
    {
        // EL COLOR SE ESCRIBE ACA Y SOLO ACA, y por eso el parpadeo de la
        // interferencia tambien: hacerlo desde `ShadowJamEffect` habria sido
        // una carrera entre dos `LateUpdate` de objetos distintos, cuyo orden
        // Unity no garantiza — el parpadeo se veria o no segun quien
        // escribiera ultimo.
        if (shadowSprite != null)
        {
            Color tint = silhouetteColor;

            if (jamAmount > 0f)
            {
                // Parpadeo IRREGULAR, sorteado por cuadro. Con un seno
                // quedaria un latido prolijo, y lo prolijo no se lee como
                // roto: se lee como que esta respirando.
                if (Random.value < jamAmount * 0.25f) tint.a *= 0.18f;

                // Y se destinie hacia el blanco de la estatica: la silueta
                // negra se va lavando a medida que el mueble la come.
                tint = Color.Lerp(tint, BookshelfJammer.Static, jamAmount * 0.35f);
            }

            tint.a *= holeFallFadeAlpha;

            // Y se destiñe con el robo, por el mismo motivo por el que la
            // caida por hueco se destiñe aca: este es el unico lugar donde se
            // escribe el color (ver el comentario de arriba). Achicandose nada
            // mas, el ultimo tramo —cuando ya casi no queda— se veria igual de
            // solido que una Sombra entera, y el apagon final seria un pop.
            tint.a *= ShadowSiphon.BodyAlphaFactor;

            shadowSprite.color = tint;
        }

        if (groundShadowSprite != null)
        {
            Color groundTint = groundShadowColor;
            groundTint.a *= holeFallFadeAlpha;
            groundTint.a *= ShadowSiphon.BodyAlphaFactor;
            groundShadowSprite.color = groundTint;
        }

        if (suppressedForHoleFall || !DefensiveModeActive || !shadow.activeSelf || Time.timeScale <= 0f) return;

        if (defensiveArrowTimer > 0f) defensiveArrowTimer -= Time.deltaTime;
        if (defensiveDaggerTimer > 0f) defensiveDaggerTimer -= Time.deltaTime;
        if (!IsValidThreat(defensiveTarget)) return;

        Vector2 toTarget = (Vector2)defensiveTarget.transform.position - ShadowPosition;
        if (playerAttack != null && defensiveArrowTimer <= 0f && playerAttack.AmmoOf(ArrowType.Normal) > 0)
        {
            if (playerAttack.TryFireDefensiveShadowArrow(defensiveTarget))
            {
                defensiveArrowTimer = defensiveArrowInterval;
                return;
            }
        }

        if (ShadowClone.SpecialAttackStartedThisFrame) return;
        float daggerReach = playerMelee != null
            ? Mathf.Min(defensiveDaggerRange, playerMelee.ManualEffectiveRange)
            : 0f;
        if (toTarget.magnitude <= daggerReach && defensiveDaggerTimer <= 0f && playerMelee != null
            && HasSafeSegment(ShadowPosition, defensiveTarget.transform.position))
        {
            if (playerMelee.TryDefensiveShadowAttack(defensiveTarget)) defensiveDaggerTimer = defensiveDaggerInterval;
        }
    }

    private void UpdateDefensiveTarget()
    {
        targetRefreshTimer -= Time.deltaTime;
        if (targetRefreshTimer > 0f && IsValidThreat(defensiveTarget)
            && Vector2.Distance(transform.position, defensiveTarget.transform.position) <= threatRadius * 1.2f) return;

        targetRefreshTimer = defensiveTargetRefresh;
        int count = Physics2D.OverlapCircleNonAlloc(transform.position, threatRadius, threatBuffer);
        GoblinAI nearest = null;
        float nearestSqr = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = threatBuffer[i];
            if (hit == null) continue;
            GoblinAI candidate = hit.GetComponent<GoblinAI>();
            if (candidate == null) candidate = hit.GetComponentInParent<GoblinAI>();
            if (!IsValidThreat(candidate)) continue;
            float sqr = ((Vector2)candidate.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (sqr < nearestSqr) { nearestSqr = sqr; nearest = candidate; }
        }
        defensiveTarget = nearest;
    }

    private static bool IsValidThreat(GoblinAI target)
    {
        if (target == null || !target.isActiveAndEnabled || target.IsConvertedAlly || target.IsBeingTamed) return false;
        Health health = target.GetComponent<Health>();
        return health != null && health.CurrentHealth > 0;
    }

    private Vector2 ResolveDefensivePosition(GoblinAI target)
    {
        Vector2 player = transform.position;
        Vector2 enemyDir = ((Vector2)target.transform.position - player).normalized;
        float start = Mathf.Atan2(enemyDir.y, enemyDir.x) * Mathf.Rad2Deg;
        for (int i = 0; i < 16; i++)
        {
            float angle = (start + i * 22.5f) * Mathf.Deg2Rad;
            Vector2 candidate = player + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * defensiveRingRadius;
            if (IsSafeShadowPosition(candidate)) return candidate;
        }
        return IsSafeShadowPosition(ShadowPosition) ? ShadowPosition : player;
    }

    private bool IsSafeShadowPosition(Vector2 point)
    {
        return LavaTerrain.IsLandable(point) && GridPathfinder.IsWalkableWorld(point, shadowObstacleTilemaps);
    }

    private bool HasSafeSegment(Vector2 from, Vector2 to)
    {
        const int samples = 5;
        for (int i = 1; i <= samples; i++)
            if (!IsSafeShadowPosition(Vector2.Lerp(from, to, i / (float)samples))) return false;
        return true;
    }

    /// <summary>El seguimiento normal también tiene que rodear obstáculos.
    /// Antes solo se aceptaba el segmento recto hacia el punto espalda con
    /// espalda; si una caja, pared o hueco quedaba entre ambos, la Sombra se
    /// quedaba quieta hasta que el jugador volvía a abrir una línea directa.</summary>
    private void MoveNormalShadowAlongPath(Vector2 current, Vector2 desired, float dt)
    {
        // Una caja puede aparecer sobre la celda donde estaba la Sombra. Si
        // quedó dentro de una celda bloqueada, rescatarla al piso caminable más
        // cercano permite que la siguiente ruta empiece desde un lugar válido.
        if (!IsSafeShadowPosition(current))
        {
            Vector2 rescued = GridPathfinder.FindNearestWalkable(current,
                shadowObstacleTilemaps, 4);
            if (IsSafeShadowPosition(rescued))
            {
                current = rescued;
                shadow.transform.position = rescued;
                ResetNormalFollowPath();
            }
        }

        Vector2 targetCell = GridPathfinder.SnapToCellCenter(desired, shadowObstacleTilemaps);
        normalFollowPathRefreshTimer -= dt;

        bool targetCellChanged = !hasNormalFollowPathCell
            || (targetCell - normalFollowPathCell).sqrMagnitude > 0.001f;
        if (targetCellChanged || normalFollowPathRefreshTimer <= 0f)
        {
            normalFollowPath = GridPathfinder.FindPath(current, desired, shadowObstacleTilemaps);
            normalFollowPathCell = targetCell;
            hasNormalFollowPathCell = true;
            normalFollowPathIndex = 0;
            normalFollowPathRefreshTimer = NormalFollowPathRefresh;
        }
        else if (normalFollowPath != null && normalFollowPath.Count > 0)
        {
            // La posición del jugador se mueve dentro de la misma celda con
            // frecuencia; actualizar el último punto evita recalcular A* cada
            // frame y mantiene el destino pegado a su espalda.
            normalFollowPath[normalFollowPath.Count - 1] = desired;
        }

        if (normalFollowPath == null || normalFollowPath.Count == 0) return;

        while (normalFollowPathIndex < normalFollowPath.Count
            && (current - normalFollowPath[normalFollowPathIndex]).sqrMagnitude
                <= NormalFollowWaypointRadius * NormalFollowWaypointRadius)
            normalFollowPathIndex++;

        if (normalFollowPathIndex >= normalFollowPath.Count)
        {
            if ((current - desired).sqrMagnitude
                <= NormalFollowWaypointRadius * NormalFollowWaypointRadius) return;
            normalFollowPathIndex = normalFollowPath.Count - 1;
        }

        Vector2 waypoint = normalFollowPath[normalFollowPathIndex];
        if (!IsSafeShadowPosition(waypoint))
        {
            normalFollowPathRefreshTimer = 0.12f;
            return;
        }

        Vector2 next = Vector2.MoveTowards(current, waypoint, followLerpSpeed * dt);
        if (IsSafeShadowPosition(next) && HasSafeSegment(current, next))
        {
            shadow.transform.position = next;
            return;
        }

        // Objetos dinámicos pueden aparecer mientras seguimos un camino.
        // Reintentar con A* en breve, sin una búsqueda costosa cada frame.
        normalFollowPathRefreshTimer = Mathf.Min(normalFollowPathRefreshTimer, 0.12f);
    }

    private void ResetNormalFollowPath()
    {
        normalFollowPath = null;
        normalFollowPathIndex = 0;
        normalFollowPathRefreshTimer = 0f;
        hasNormalFollowPathCell = false;
    }

    private void ReleaseTimeScale()
    {
        if (!timeScaleRequested) return;
        GameplayTimeScale.Release(this);
        timeScaleRequested = false;
    }

    /// <summary>Detiene de inmediato el clon durante la caída del jugador y
    /// desvanece su sprite rápidamente. Se conserva habilitado el componente
    /// para que pueda terminar el fade y restaurarse al rescatar o reaparecer.</summary>
    public void BeginHoleFallFade()
    {
        if (suppressedForHoleFall) return;

        suppressedForHoleFall = true;
        holeFallFadeAlpha = 1f;
        defensiveTarget = null;
        ResetNormalFollowPath();
        ReleaseTimeScale();
    }

    /// <summary>Devuelve la copia al control normal tras un rescate o un
    /// respawn. El siguiente Update la coloca en una posición segura junto al
    /// jugador antes de reanudar su seguimiento.</summary>
    public void RestoreAfterHoleFall()
    {
        suppressedForHoleFall = false;
        holeFallFadeAlpha = 1f;
        defensiveTarget = null;
        ResetNormalFollowPath();
    }

    /// <summary>Dónde se para la sombra: detrás del jugador, pero NUNCA dentro
    /// de una pared.
    ///
    /// EL PROBLEMA. Pegado a un muro y apuntando para el lado contrario, el
    /// lugar "detrás del jugador" cae adentro del muro. La sombra se plantaba
    /// igual y, como se dibuja un orden por encima o por debajo del jugador
    /// —nunca por debajo del muro—, quedaba encima de la pared: una silueta
    /// flotando sobre la piedra.
    ///
    /// LA SOLUCIÓN: ACERCARLA HASTA QUE QUEPA. Si el lugar de atrás está
    /// ocupado, se la va trayendo hacia el jugador por la misma línea y se
    /// toma el primer lugar libre. Cuando no hay ninguno —el jugador bien
    /// pegado al muro— termina exactamente encima de él, que es lo que el
    /// usuario pidió: que se fundan.
    ///
    /// Y FUNDIRSE ES LA LECTURA CORRECTA, no un parche. La sombra es el
    /// jugador: si no hay lugar atrás para que se separe, lo natural es que no
    /// se separe. Queda tapada por el cuerpo y reaparece sola apenas el jugador
    /// se despega del muro, sin ningún estado extra que recordar.
    ///
    /// El acercamiento es gradual y no un salto a cero porque entre "pegado al
    /// muro" y "a una celda del muro" hay posiciones intermedias que sí entran:
    /// cortar de una a cero haría que la sombra se desvanezca dentro del
    /// cuerpo cada vez que el jugador roza una pared, en vez de solo cuando de
    /// verdad no cabe.</summary>
    private Vector2 ResolveShadowPosition(Vector2 facing)
    {
        // ====================== CON EL CENTRO EN LA PARED, LO ACOMPANIA A EL ======================
        //
        // Mientras el Centro esta atrapado (ver `EnergyCenterWallEscape`), la
        // Sombra deja de ir espalda con espalda con el mago y se queda al
        // lado del Centro.
        //
        // NO CAMBIA DE FORMA ni de bando ni de nada mas: es la misma Sombra
        // haciendo lo mismo, solo que junto a otro. Eso fue pedido asi, y
        // ademas es lo que deja al jugador con las tres cosas a la vez —
        // mueve al mago, mueve al Centro con las flechas, y la Sombra cuida
        // el flanco que de verdad esta en peligro.
        Transform stranded = EnergyCenterWallEscape.Trapped;
        if (stranded != null)
        {
            Vector2 beside = (Vector2)stranded.position - facing * backOffset;

            if (IsSafeShadowPosition(beside)) return beside;

            // Si al lado del Centro es pared —y lo es, por eso esta
            // atrapado— se busca el piso mas cercano en vez de meterse al
            // muro con el.
            return GridPathfinder.FindNearestWalkable(stranded.position,
                GridPathfinder.SceneObstacles(), 5);
        }

        Vector2 origin = transform.position;

        for (int step = ShadowFitSteps; step > 0; step--)
        {
            float distance = backOffset * step / ShadowFitSteps;
            Vector2 candidate = origin - facing * distance;

            if (IsSafeShadowPosition(candidate)) return candidate;
        }

        // Ni el primer paso entra: se funde con el jugador.
        return origin;
    }

    /// <summary>En cuántos tramos se prueba el camino de vuelta hacia el
    /// jugador. Cuatro alcanza: la separación entera es menos de una celda, así
    /// que cada tramo es una fracción chica de celda y probar más veces no
    /// encontraría ningún hueco nuevo.</summary>
    private const int ShadowFitSteps = 4;

    /// <summary>La sombra es un cuerpo como cualquier otro, no una mancha
    /// pegada al piso: si está más ABAJO que el jugador está más cerca de la
    /// cámara (perspectiva de un juego visto de arriba), así que le toca ir
    /// POR DELANTE y taparlo — y al revés cuando está más arriba. Antes
    /// quedaba fija por detrás, y entonces caminando hacia arriba el jugador
    /// se la "pisaba" aunque la sombra estuviera adelante.
    ///
    /// El cambio tiene zona muerta (`depthFlipDeadzone`): caminando de
    /// costado las dos alturas quedan casi iguales y, sin eso, el orden se
    /// daría vuelta varias veces por segundo con cualquier temblor del
    /// seguimiento.</summary>
    private void UpdateDepthSorting()
    {
        if (playerSprite == null) return;

        float heightDelta = shadow.transform.position.y - transform.position.y;
        if (heightDelta < -depthFlipDeadzone) shadowInFront = true;
        else if (heightDelta > depthFlipDeadzone) shadowInFront = false;

        int offset = shadowInFront ? frontSortingOrderOffset : backSortingOrderOffset;
        int order = playerSprite.sortingOrder + offset;
        if (shadowSprite.sortingOrder != order) shadowSprite.sortingOrder = order;
    }

    /// <summary>Busca la fila del HUD por nombre.
    ///
    /// Esta habilidad se agrega por codigo (ver `PlayerDeathHandler`), asi que
    /// su campo del Inspector nunca se cableo y la fila quedaba en null: la
    /// Sombra era la unica habilidad del juego sin icono en la tira. La fila la
    /// crea `AbilitiesHudIconStyler` clonando otra, asi que lo unico que hace
    /// falta aca es encontrarla por su nombre.</summary>
    /// <summary>El cartelito al prender o apagar.
    ///
    /// Un aviso por cada pulsacion no es ruido: el jugador acaba de APRETAR una
    /// tecla, asi que la respuesta es lo que esta esperando. Y de paso es donde
    /// se entera de que la tecla existe — al apagarla por accidente, el cartel
    /// le dice como volver.</summary>
    private void AnnounceToggle()
    {
        if (switchedOn)
        {
            AbilityUnlockBanner.Alert("SOMBRA ENCENDIDA", "Copia cada ataque hacia el lado contrario");
        }
        else
        {
            AbilityUnlockBanner.Alert("SOMBRA APAGADA", GameLanguage.IsEnglish
                ? $"Press {toggleKey} again to turn it on"
                : $"Pulsa {toggleKey} otra vez para encenderla");
        }
    }

    /// <summary>Atenua la fila del HUD mientras esta apagada.
    ///
    /// Con un `CanvasGroup` y no pintando el icono: la fila la arma
    /// `AbilitiesHudIconStyler` (icono, candado, puntitos de mejora) y un
    /// CanvasGroup los atenua TODOS de una sin que esta clase tenga que saber
    /// como esta construida por dentro ni pisar ningun color que ese otro
    /// maneje.</summary>
    private void ApplyHudDim()
    {
        if (hudRowGroup == null)
        {
            hudRowGroup = shadowHudRow.GetComponent<CanvasGroup>();
            if (hudRowGroup == null) hudRowGroup = shadowHudRow.AddComponent<CanvasGroup>();
        }

        float target = switchedOn ? 1f : hudAlphaWhenOff;
        if (!Mathf.Approximately(hudRowGroup.alpha, target)) hudRowGroup.alpha = target;
    }

    /// <summary>Prende y apaga la Sombra. La llaman las DOS formas de pedirlo:
    /// la tecla y el clic en su fila del HUD.</summary>
    /// <summary>La Sombra que está puesta en el jugador. La usa el panel del
    /// jugador (`TopHud`) para prenderla y apagarla sin tener que buscarla cada
    /// cuadro.</summary>
    private static ShadowCloneAbility instance;

    /// <summary>Si está encendida AHORA. Es lo que el panel dibuja: de esta
    /// habilidad no interesa tenerla, interesa cómo está.</summary>
    public static bool IsSwitchedOn
    {
        get { return instance != null && instance.switchedOn; }
    }

    /// <summary>Atajo para el panel: prende o apaga la que haya.</summary>
    public static void ToggleCurrent()
    {
        if (instance != null) instance.Toggle();
    }

    public void Toggle()
    {
        if (suppressedForHoleFall || !PlayerProgress.ShadowCloneUnlocked) return;

        switchedOn = !switchedOn;
        AnnounceToggle();
    }

    private GameObject ResolveHudRow()
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return null;

        Transform row = canvas.transform.Find(AbilitiesHudIconStyler.SombraRowName);
        if (row == null) return null;

        WireRowClick(row.gameObject);

        return row.gameObject;
    }

    /// <summary>Hace que la fila del HUD se pueda APRETAR, no solo mirar.
    ///
    /// FALTABA, Y SE NOTABA JUSTO DONDE MAS IMPORTA. La Sombra era la unica
    /// habilidad de prender-y-apagar cuyo unico interruptor era una tecla. Una
    /// tecla hay que sabersela; una fila del HUD con el ícono de la habilidad
    /// se ve, y lo primero que hace cualquiera cuando quiere apagar algo que ve
    /// en pantalla es hacerle clic. El que no sabia que existia la X no tenia
    /// forma de apagarla.
    ///
    /// LA TECLA NO SE VA: quedan las dos. Quien ya se acostumbro a la X la
    /// sigue teniendo, y el que no, ahora tiene por donde.
    ///
    /// El `ClickableAbilityRow` es la etiqueta que le dice al HUD que a esta
    /// fila le toca el resplandor de "clickeame" — ver ese archivo para por que
    /// hace falta una etiqueta y no se puede deducir.</summary>
    private void WireRowClick(GameObject row)
    {
        if (row == null || row.GetComponent<ClickableAbilityRow>() != null) return;

        UnityEngine.UI.Button button = row.GetComponent<UnityEngine.UI.Button>();
        if (button == null) button = row.AddComponent<UnityEngine.UI.Button>();

        button.onClick.AddListener(Toggle);

        row.AddComponent<ClickableAbilityRow>();
    }

    private Vector2 GetFacing()
    {
        Vector2 facing = playerController != null ? playerController.FacingDirection : Vector2.down;
        return facing.sqrMagnitude > 0.0001f ? facing.normalized : Vector2.down;
    }

    /// <summary>Misma cuenta que `PlayerController.UpdateAnimation` (de ahí
    /// salen los nombres de estado Idle_/Walk_ + Up/Down/Side y el flipX),
    /// pero alimentada con la dirección CONTRARIA — por eso se ve de espaldas
    /// cuando el jugador se ve de frente.</summary>
    private void UpdateMirroredAnimation(Vector2 facing, bool mirror = true)
    {
        Vector2 mirrored = mirror ? ShadowClone.Mirror(facing) : facing;

        if (Mathf.Abs(mirrored.y) >= Mathf.Abs(mirrored.x))
        {
            shadowSprite.flipX = false;
        }
        else
        {
            // Las hojas nuevas miran a la derecha por defecto, igual que el
            // sprite del jugador; invertir a la izquierda requiere flipX.
            shadowSprite.flipX = mirrored.x < 0f;
        }

        // Usa el mismo ciclo azul con la orientación opuesta del player, como
        // hacía el controller compartido antes de retirar las hojas antiguas.
        Sprite mirroredSprite = playerController != null
            ? playerController.GetVisualSpriteForFacing(mirrored)
            : null;
        if (mirroredSprite != null) shadowSprite.sprite = mirroredSprite;
        else if (playerSprite != null) shadowSprite.sprite = playerSprite.sprite;
    }

    private static Sprite generatedGroundShadowSprite;

    /// <summary>Mismo generador que `EnergyCenterEffects.GetShadowSprite`/
    /// `GoblinAI.GetGroundShadowSprite` — duplicado acá a propósito (cada
    /// generador de sprite de este proyecto vive en su propio archivo, sin
    /// base compartida): un disco blanco sólido, SIN degradado ni
    /// antialiasing, en una textura chica con `FilterMode.Point` — el borde
    /// sale en escalones a propósito, para leerse "pixeleado" en vez de una
    /// mancha difusa de render 3D.</summary>
    private static Sprite GetGroundShadowSprite()
    {
        if (generatedGroundShadowSprite != null) return generatedGroundShadowSprite;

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

        generatedGroundShadowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return generatedGroundShadowSprite;
    }
}
