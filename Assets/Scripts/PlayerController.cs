using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerController : MonoBehaviour, IKnockbackable
{
    [SerializeField] private float moveSpeed = 3f;

    [Header("Arte nuevo del jugador")]
    [SerializeField] private Texture2D walkDownSheet;
    [SerializeField] private Texture2D walkUpSheet;
    [SerializeField] private Texture2D walkSideSheet;
    [SerializeField] private Texture2D idleDownSheet;
    [SerializeField] private Texture2D idleUpSheet;
    [SerializeField] private Texture2D idleSideSheet;

    [Header("Muerte — una sola pasada, y después el Gato levanta el cuerpo")]
    [Tooltip("De frente (Wizard_Light_Dissolve_sheet), de espaldas (Purple_Character_Fall_sheet) y de perfil. DE PERFIL NO HAY: este personaje solo trae esas dos, así que muriendo de lado se usa la de frente — ver DeathFramesForFacing. Son opcionales: sin ninguna, la muerte sigue siendo el giro por código de siempre.")]
    [SerializeField] private Texture2D deathDownSheet;
    [SerializeField] private Texture2D deathUpSheet;
    [SerializeField] private Texture2D deathSideSheet;

    [Header("Dagazo — una sola pasada, vuelve solo a caminar o quieto")]
    [SerializeField] private Texture2D attackDownSheet;
    [SerializeField] private Texture2D attackUpSheet;
    [SerializeField, Min(0.01f)] private float walkFrameDuration = 0.12f;
    [SerializeField, Min(0.01f)] private float idleFrameDuration = 0.18f;

    /// <summary>Cuánto dura cada cuadro del dagazo.
    ///
    /// Más corto que caminar: son ocho cuadros y el golpe de la daga se
    /// resuelve en un cuarto de segundo. A 0.055 la pasada entera dura 0.44 s,
    /// que entra holgada en el enfriamiento de la daga.</summary>
    [SerializeField, Min(0.01f)] private float attackFrameDuration = 0.035f;

    [Header("Resbalar sobre la nieve (Tormenta de Nieve de las Grietas, ver SnowField)")]
    [Tooltip("Qué tan rápido alcanza la velocidad que querés sobre la nieve MENOS resbalosa (la semi-líquida). Más alto = responde más.")]
    /// <summary>Cuánto tarda el mago en alcanzar su velocidad máxima,
    /// recién empezada la partida.
    ///
    /// ====================== POR QUE EN SEGUNDOS ======================
    ///
    /// Pedido: "lo nuevo es la aceleración, cuanto tarda player en alcanzar la
    /// velocidad máxima para que se sienta más natural el movimiento (...)
    /// cada nivel de velocidad aumenta un poquito también en proporción la
    /// aceleración".
    ///
    /// La aceleración de verdad se mide en unidades por segundo al cuadrado, y
    /// si el número que se guarda fuera ESE, comprar velocidad máxima haría la
    /// rampa MAS LARGA: más camino que recorrer con el mismo empuje. O sea lo
    /// contrario de lo pedido, y encima un efecto que el jugador sentiría como
    /// que la mejora lo volvió pesado.
    ///
    /// Guardando el TIEMPO, la aceleración sale de dividir
    /// (`velocidad / tiempo`) y entonces sube sola con cada nivel de
    /// velocidad, "en proporción", exactamente como se pidió — y el tiempo que
    /// el jugador siente es el que está escrito acá.</summary>
    [SerializeField] private float rampSecondsAtLevelZero = 0.26f;

    /// <summary>Cuánto se acorta esa rampa por cada nivel de "Velocidad de
    /// Movimiento" comprado en la Tienda.
    ///
    /// Multiplicativo y no una resta fija: con una resta, los últimos niveles
    /// recortan una fracción cada vez más grande de lo que queda y la rampa se
    /// cae de golpe a cero. Multiplicando, cada nivel saca el mismo
    /// PORCENTAJE, que es como se lee "un poquito más en proporción".</summary>
    [SerializeField] [Range(0.5f, 1f)] private float rampSecondsFactorPerSpeedLevel = 0.86f;

    /// <summary>Lo más corta que puede llegar a ser la rampa, pase lo que pase.
    ///
    /// ====================== EL PISO ES EL PEDIDO ======================
    ///
    /// "Pero que se note siempre la aceleración, que no sea muy rápida
    /// instantánea, sino que aun en nivel 5 se alcance a percibir el player
    /// acelerando hasta el tope."
    ///
    /// 0.15 s son 7 pasos de física (el paso fijo del proyecto es 0.02) y 4
    /// cuadros y medio a 30 fps, que es la peor máquina que se mide en este
    /// proyecto. Y es la misma duración que el juego ya trata como "breve pero
    /// se ve" en otra parte: el destello rojo de `HitFeedback` dura 0.15.
    ///
    /// OJO: que el TIEMPO toque su piso no significa que la mejora deje de
    /// hacer algo. La aceleración sigue subiendo con cada nivel, porque la
    /// velocidad máxima sigue subiendo y la rampa tiene que cubrirla en el
    /// mismo rato. Ver `Tools/sim_aceleracion.py`.</summary>
    [SerializeField] private float rampSecondsFloor = 0.15f;

    [SerializeField] private float iceAccelerationMax = 14f;
    [Tooltip("Lo mismo pero sobre la nieve MÁS resbalosa (la sólida). Bajalo para que patine más; subilo si se vuelve injugable.")]
    [SerializeField] private float iceAccelerationMin = 5f;

    [Header("Arrastre de la Avalancha (ver AvalancheMass)")]
    [Tooltip("Cuánto control te queda PERPENDICULAR a la avalancha mientras te lleva. Por encima de 1 te movés de costado más rápido de lo normal — es a propósito: salirse de costado tiene que sentirse posible y premiar la reacción rápida.")]
    [SerializeField] private float carryLateralControl = 1.15f;
    [Tooltip("Cuánto control te queda A FAVOR o EN CONTRA de la avalancha. Bajo a propósito: pelearle de frente a la corriente casi no sirve, lo que sirve es salirse de costado.")]
    [SerializeField] private float carryAlongControl = 0.3f;

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;

    private Vector2 moveInput;
    private Vector2 facingDirection = Vector2.down;
    private PlayerAttack playerAttack;
    private bool animateWalk;
    private string currentState = "";
    private Sprite[] walkDownFrames;
    private Sprite[] walkUpFrames;
    private Sprite[] walkSideFrames;
    private Sprite[] idleDownFrames;
    private Sprite[] attackDownFrames;
    private Sprite[] attackUpFrames;

    /// <summary>Hasta cuándo dura el dagazo que se está viendo.
    ///
    /// Cero quiere decir que no hay ninguno: el estado visual vuelve a salir
    /// de caminar o estar quieto, como siempre.</summary>
    private float attackVisualUntil;
    private Sprite[] idleUpFrames;
    private Sprite[] idleSideFrames;
    private Sprite[] deathDownFrames;
    private Sprite[] deathUpFrames;
    private Sprite[] deathSideFrames;
    private Sprite[] displayedFrames;
    private static bool avisoPadLlego;
    private string displayedVisualState = "";
    private int displayedFrameIndex;
    private float displayedFrameTimer;
    private float displayedFrameDuration;
    private UnityEngine.UI.Image hudPortrait;
    private int hudPortraitFrameIndex;
    private float hudPortraitFrameTimer;

    private Vector2 knockbackVelocity;
    private float knockbackTimer;
    private bool firePassThroughActive;
    private bool bookReturnRequested;
    private bool bookReturnNeedsPath = true;
    private Vector2 bookReturnTarget;
    private readonly System.Collections.Generic.List<Vector2> bookReturnPath =
        new System.Collections.Generic.List<Vector2>();
    private int bookReturnWaypoint;
    private float bookReturnRetry;
    private readonly Collider2D[] bookReturnOverlapBuffer = new Collider2D[16];

    private Vector2 dashVelocity;
    private float dashTimer;

    /// <summary>Cuánto sobrevive el arrastre sin que lo refresquen. Corto a
    /// propósito: es una red de seguridad, no un efecto con duración.</summary>
    private const float CarryTimeout = 0.12f;

    private Vector2 carryVelocity;
    private float carryTimer;
    private object carryOwner;

    private Vector2? facingOverride;

    // ------------------------------------------------- modo cuadricula
    //
    // Ver `GridMovementMode` y `GridRails`. Todo esto duerme mientras el modo
    // sea Libre: el camino viejo de `FixedUpdate` queda intacto.

    /// <summary>El centro de celda al que vamos ahora mismo, si vamos a
    /// alguno, y el de la celda de la que salimos.
    ///
    /// El de origen se guarda en vez de recalcularlo restando la direccion:
    /// asi la marcha atras no necesita saber cuanto mide una celda. El unico
    /// que lo sabe es `GridRails`, y lo sabe porque se lo pregunta al
    /// Tilemap.</summary>
    private Vector2 railTarget;
    private Vector2 railOrigin;
    private bool railHasTarget;

    /// <summary>En celdas, el paso que estamos dando. Hace falta guardarlo
    /// (y no derivarlo de la velocidad) para dos cosas: dar marcha atras sin
    /// terminar la casilla, y saber en que direccion resbalar sobre la
    /// nieve.</summary>
    private Vector2Int railDir;

    /// <summary>Cuanto tiempo lleva el paso actual, y cuanto se le permite.
    ///
    /// ESTO ES LO QUE EVITA QUEDARSE CLAVADO PARA SIEMPRE, y su falta fue un
    /// bug de verdad: si el cuerpo no puede LLEGAR al centro al que apunta el
    /// paso —porque un collider se lo impide, porque arranco adentro de una
    /// pared, porque la animacion de camara lo dejo en una esquina— el tramo
    /// "todavia no llegue, sigo yendo" se cumplia todos los cuadros y **el
    /// input no se volvia a leer nunca**. El jugador quedaba empujando contra
    /// la pared, sin poder moverse, pero pudiendo disparar (porque
    /// `PlayerAttack` es otro componente). Exactamente el reporte.
    ///
    /// El limite se calcula al arrancar cada paso a partir de lo que mide y de
    /// la velocidad, por tres, asi que el juego normal no lo roza nunca: un
    /// paso de una celda a velocidad 5 tarda 0.2s y tiene 0.6s de margen.</summary>
    private float railElapsed;
    private float railTimeout;

    /// <summary>Cuanto lleva parado en una celda que no se puede pisar, y
    /// cuanto se tolera antes de sacarlo de ahi. Ver donde se usa: el margen
    /// tiene que ser MAYOR que el confirmado de `WallWalkState` (0.35s), o el
    /// rescate pisaria la mecanica de Trepar Paredes.</summary>
    private float railBlockedTimer;

    private const float RailBlockedGrace = 0.6f;

    public float CurrentSpeed => rb.velocity.magnitude;

    /// <summary>La velocidad a la que el jugador CAMINA, mejoras incluidas —
    /// no la que lleva ahora mismo.
    ///
    /// Existe para que lo que persigue al jugador pueda calibrarse contra el
    /// jugador de verdad (ver `MirrorShade`). `CurrentSpeed` no sirve para
    /// eso: vale cero cuando el mago esta quieto, y un perseguidor que se
    /// frena cuando te detienes no persigue nada.</summary>
    public float WalkSpeed => moveSpeed;

    /// <summary>La velocidad de base, antes de cualquier mejora: el ritmo al
    /// que la animacion de caminar se dibujo.</summary>
    private float baseWalkSpeed;

    /// <summary>Qué fracción de su velocidad conserva el jugador cuando
    /// camina DE FRENTE contra una corriente (ver `GetCarriedVelocity`).
    ///
    /// Se expone porque es la mitad de una cuenta que no se puede escribir a
    /// mano en otro lado: `WalkSpeed * CarryAlongControl` es, exactamente, lo
    /// que el jugador le puede oponer a un arrastre. `VortexEffect` la usa
    /// para saber a partir de qué distancia su tirón deja de poder pelearse
    /// —y para no hacer reaparecer a nadie adentro de esa zona—. Si alguien
    /// cambia estos valores en la escena, esa distancia lo sigue solo.</summary>
    public float CarryAlongControl => carryAlongControl;
    public bool IsKnockedBack => knockbackTimer > 0f;
    public float KnockbackSpeed => knockbackVelocity.magnitude;
    public Vector2 KnockbackVelocity => knockbackVelocity;
    public float KnockbackTimeRemaining => knockbackTimer;
    public bool FirePassThroughActive => firePassThroughActive;

    /// <summary>La altura mundial a la que se normalizan TODAS las hojas del
    /// jugador, sin importar cuantos pixeles midan.
    ///
    /// ====================== POR QUE 1.12 Y NO 1.3 ======================
    ///
    /// Pedido: "hay que hacer mas chico el tamanio del personaje para que se
    /// acomode bien a la cuadricula del piso".
    ///
    /// Y el numero no se eligio a ojo, sale de medir el arte contra la
    /// celda. El dibujo del mago ocupa 44 de los 52 px del cuadro, o sea el
    /// 84.6% de su alto. Con 1.3 eso daba:
    ///
    ///     44/52 * 1.3 = 1.10 celdas DE ANCHO
    ///
    /// — mas ancho que la casilla. Un personaje mas ancho que la celda no se
    /// puede ver "sentado" en una celda por mucho que el paso sea exacto:
    /// siempre pisa dos. Con 1.12 queda en 0.95 celdas de ancho, adentro de
    /// la casilla y con margen a la vista.
    ///
    /// Sigue siendo mas grande que el Goblin (1.07 de alto, 0.90 de ancho),
    /// que es lo que se queria al subirlo de 1.1 en su momento: es el
    /// personaje que uno mira todo el tiempo.
    ///
    /// VIVE ACA —y no adentro del cortador— porque `RootAnchor` y
    /// `ChestHeightLocal` salen de el. Al cambiar este numero, el rayo del
    /// Centro y la altura del arco se acomodan solos; si fueran distancias
    /// escritas a mano habria que volver a medir las tres cosas.</summary>
    private const float GoblinReferenceWorldHeight = 1.12f;

    /// <summary>En que fila del cuadro esta la pelvis, como fraccion del
    /// alto.
    ///
    /// NO ESTA ELEGIDA A OJO: en la hoja de reposo lateral (52 px de alto)
    /// la silueta es una sola masa hasta la fila 43 y se parte en dos
    /// piernas en la 44. Esa particion ES la pelvis, y se midio sobre el
    /// arte.</summary>
    private const float PelvisRowFraction = 44f / 52f;

    /// <summary>La "raiz": el punto de la zona pelvica, en coordenadas de
    /// mundo. De aca salen los efectos que tienen que leerse anclados al
    /// cuerpo bajo y no a la cara.
    ///
    /// POR QUE NO ALCANZA `transform.position`. El sprite tiene pivote al
    /// centro, asi que el transform cae en el MEDIO del cuadro — y con esta
    /// skin el medio del cuadro es la cara. El lazo del Centro de Energia
    /// salia de la boca justamente por eso.
    ///
    /// Se deriva de `GoblinReferenceWorldHeight` en vez de ser una distancia
    /// fija para que no haya que volver a medirla cada vez que el jugador
    /// cambie de tamanio, como ya paso una vez.</summary>
    public Vector3 RootAnchor => transform.position
        + Vector3.down * BelowTransform(PelvisRowFraction);

    /// <summary>A cuantas unidades por DEBAJO del transform queda una fila
    /// del cuadro.
    ///
    /// SE MIDE DESDE LOS PIES Y NO DESDE EL CENTRO DEL CUADRO. Antes el
    /// pivote estaba al centro y alcanzaba con restar 0.5; ahora el pivote
    /// se corre para que los pies apoyen en el borde de la celda (ver
    /// `SliceHorizontalSheet`), asi que el centro del cuadro ya no es el
    /// transform. El punto fijo pasó a ser la linea de los pies, que queda
    /// exactamente a media celda, y todo lo demas se cuelga de ahi.
    ///
    /// Si esto no se hubiera actualizado, el rayo del Centro y el arco
    /// habrian quedado 2 px corridos: son las dos cosas que salen de aca.</summary>
    private static float BelowTransform(float rowFraction)
    {
        return HalfCell
            - (FeetRowFraction - rowFraction) * GoblinReferenceWorldHeight;
    }

    /// <summary>En que fila del cuadro esta el pecho, como fraccion del alto.
    ///
    /// MEDIDA SOBRE EL ARTE, igual que la pelvis: en la hoja de reposo
    /// lateral la cara termina en la fila 26, los hombros van de la 27 a la
    /// 32 y las MANOS empiezan en la 33. La 34 es la primera fila de torso
    /// con las manos ya presentes — o sea, donde un personaje sostiene un
    /// arco.</summary>
    private const float ChestRowFraction = 34f / 52f;

    /// <summary>En que fila del cuadro apoyan los pies.
    ///
    /// Es la fila dibujada MAS BAJA de las seis hojas: en reposo el mago
    /// llega a la 50 y caminando a la 51. Se toma la mas baja para que
    /// ningun cuadro se hunda por debajo de la loseta — flotar un pixel se
    /// perdona, hundirse es justo lo reportado.</summary>
    private const float FeetRowFraction = 51f / 52f;

    /// <summary>Media cuadricula. El piso usa celdas de 1 unidad
    /// (`Grid.cellSize` en la escena), asi que el borde de abajo de la celda
    /// esta a esta distancia del centro.</summary>
    private const float HalfCell = 0.5f;

    /// <summary>Altura del pecho respecto del transform, en unidades LOCALES
    /// del jugador (las de sus hijos, que es donde cuelga el arco).
    ///
    /// POR QUE NO UN NUMERO EN LA ESCENA. `PlayerAttack.bowCenterHeight`
    /// tenia 0.133, que con la escala raiz 2 son 0.266 unidades de mundo por
    /// ENCIMA del transform. Y el transform esta en el medio del cuadro, que
    /// con esta skin es la cara: el arco quedaba a la altura del sombrero.
    ///
    /// Derivarlo del arte en vez de corregir el numero a mano significa que
    /// no hay que volver a medirlo cuando el jugador cambie de tamanio, y
    /// que no hace falta tocar la escena para arreglarlo.</summary>
    public float ChestHeightLocal
    {
        get
        {
            float rootScale = Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.y));
            return -BelowTransform(ChestRowFraction) / rootScale;
        }
    }

    /// <summary>Fotograma del arte del player para una orientación dada. La
    /// Sombra usa el mismo ciclo, pero consulta la dirección opuesta.</summary>
    public Sprite GetVisualSpriteForFacing(Vector2 direction)
    {
        Sprite[] frames = DirectionalVisualFrames(direction, IsMoving);
        if (frames == null || frames.Length == 0) return spriteRenderer != null ? spriteRenderer.sprite : null;
        return frames[Mathf.Clamp(displayedFrameIndex, 0, frames.Length - 1)];
    }

    internal Sprite GetVisualSpriteForFacing(Vector2 direction, bool moving, float elapsed)
    {
        Sprite[] frames = DirectionalVisualFrames(direction, moving);
        if (frames == null || frames.Length == 0) return spriteRenderer != null ? spriteRenderer.sprite : null;
        float frameDuration = moving ? walkFrameDuration : idleFrameDuration;
        int index = Mathf.FloorToInt(elapsed / Mathf.Max(0.01f, frameDuration)) % frames.Length;
        return frames[index];
    }

    /// <summary>Los cuadros de la muerte para esa orientacion, o null si no
    /// hay hoja asignada.
    ///
    /// ====================== DE PERFIL NO HAY, Y NO ES UN OLVIDO ======================
    ///
    /// Este personaje trae DOS hojas de muerte, no tres: de frente
    /// (`Wizard_Light_Dissolve_sheet`) y de espaldas
    /// (`Purple_Character_Fall_sheet`). No existe una de perfil, asi que
    /// muriendo de lado se usa la de frente.
    ///
    /// Y es mejor asi que la alternativa: un cuerpo que cae de frente estando
    /// de perfil se lee perfectamente —es un mago desplomandose— mientras que
    /// la unica otra salida seria el giro de 90 grados por codigo, que es
    /// justamente lo que estas hojas vinieron a reemplazar. El dia que
    /// aparezca una de perfil se arrastra a su ranura y esta linea deja de
    /// hacer nada.
    ///
    /// EL MISMO REPARTO que el resto del arte del jugador (ver
    /// `DirectionalVisualFrames`): de perfil cuando manda la X, y si no,
    /// arriba o abajo segun el signo de la Y. Sin esto habria dos criterios
    /// distintos de "hacia donde mira" en el mismo personaje.</summary>
    public Sprite[] DeathFramesForFacing(Vector2 direction)
    {
        Sprite[] chosen;

        if (Mathf.Abs(direction.y) < Mathf.Abs(direction.x)) chosen = deathSideFrames;
        else chosen = direction.y > 0f ? deathUpFrames : deathDownFrames;

        if (chosen != null && chosen.Length > 0) return chosen;

        return deathDownFrames != null && deathDownFrames.Length > 0
            ? deathDownFrames
            : null;
    }

    private Sprite[] DirectionalVisualFrames(Vector2 direction, bool moving)
    {
        if (Mathf.Abs(direction.y) < Mathf.Abs(direction.x))
            return moving ? walkSideFrames : idleSideFrames;

        return direction.y > 0f
            ? (moving ? walkUpFrames : idleUpFrames)
            : (moving ? walkDownFrames : idleDownFrames);
    }

    /// <summary>Un impacto fuerte permite atravesar el fuego que ya se está
    /// cruzando. El permiso dura solo mientras el jugador permanezca sobre
    /// alguna llama; caminar contra ella sin un impacto sigue provocando el
    /// empujón de FirePatch.</summary>
    public void AllowFirePassThrough()
    {
        firePassThroughActive = true;
    }

    /// <summary>Hacia dónde "mira" el jugador ahora mismo: la última dirección
    /// en la que se movió (o hacia el mouse, mientras carga el arco — ver
    /// SetFacingOverride). Sirve para que otras habilidades (ej. Dagas
    /// Arrojadizas) sepan hacia dónde disparar sin depender del mouse ni de
    /// buscar el goblin más cercano.</summary>
    public Vector2 FacingDirection => facingDirection;

    /// <summary>True mientras haya input de movimiento — lo mira la Sombra
    /// (ver `ShadowCloneAbility`) para elegir entre los estados Walk_ e Idle_
    /// igual que `UpdateAnimation` de acá abajo. A propósito es el INPUT y no
    /// `rb.velocity`: con la velocidad, un empujón de knockback (que mueve el
    /// cuerpo sin que el jugador camine) dejaría a la sombra caminando sola.
    ///
    /// EL PASO EN CURSO DEL MODO CUADRICULA TAMBIEN CUENTA. Ahi el jugador
    /// puede soltar las teclas a mitad de casilla y el cuerpo sigue andando
    /// hasta el centro (ver `GetRailVelocity`): sin esto, ese ultimo tramo se
    /// veria con el jugador en pose de quieto, deslizandose. Y no contradice lo
    /// de arriba — ese tramo lo empezo el jugador apretando una tecla, no un
    /// empujon ajeno.</summary>
    public bool IsMoving => moveInput.sqrMagnitude > 0.01f || railHasTarget;

    public void ApplyKnockback(Vector2 velocity, float duration)
    {
        knockbackVelocity = velocity;
        knockbackTimer = duration;
        if (bookReturnRequested) bookReturnNeedsPath = true;
    }

    /// <summary>Mientras el jugador lee un reto, conserva la loseta desde la
    /// que interactuó como sitio de retorno si un golpe lo desplaza. El camino
    /// se calcula al terminar el empujón y respeta la grilla del gameplay.</summary>
    public void SetBookReadingReturnTarget(Vector2 target)
    {
        bool changed = !bookReturnRequested || Vector2.Distance(bookReturnTarget, target) > 0.1f;
        if (changed)
        {
            bookReturnNeedsPath = true;
            ClearRailStep();
        }
        bookReturnRequested = true;
        bookReturnTarget = target;
    }

    public void ClearBookReadingReturnTarget()
    {
        if (bookReturnRequested && rb != null) rb.velocity = Vector2.zero;
        bookReturnRequested = false;
        bookReturnNeedsPath = true;
        bookReturnPath.Clear();
        bookReturnWaypoint = 0;
    }

    public bool TryFindSafeBookReadingPosition(Vector2 origin, out Vector2 position)
    {
        Vector2 nearest = GridRails.NearestSafeCellCenter(origin);
        if (IsSafeBookReturnPosition(nearest))
        {
            position = nearest;
            return true;
        }

        Vector2 center = GridRails.CellCenter(origin);
        if (IsSafeBookReturnPosition(center))
        {
            position = center;
            return true;
        }

        const int maxRadius = 8;
        for (int radius = 1; radius <= maxRadius; radius++)
        {
            Vector2 best = center;
            float bestDistance = float.MaxValue;
            bool found = false;
            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) != radius) continue;
                    Vector2 candidate = center + new Vector2(x, y);
                    if (!IsSafeBookReturnPosition(candidate)) continue;
                    float distance = (candidate - origin).sqrMagnitude;
                    if (distance >= bestDistance) continue;
                    best = candidate;
                    bestDistance = distance;
                    found = true;
                }
            }
            if (found)
            {
                position = best;
                return true;
            }
        }

        // No mandar al lector a una celda que solo sea transitable para un
        // punto pero no para su collider completo. El llamador puede esperar
        // y volver a intentar si el espacio se despeja.
        position = origin;
        return false;
    }

    private bool IsSafeBookReturnPosition(Vector2 position)
    {
        if (!GridRails.IsCellSafe(position) || !LavaTerrain.IsLandable(position)) return false;
        Collider2D bodyCollider = GetComponent<Collider2D>();
        if (bodyCollider == null || !bodyCollider.enabled) return true;

        Bounds bounds = bodyCollider.bounds;
        Vector2 offset = (Vector2)(bounds.center - transform.position);
        Vector2 size = new Vector2(Mathf.Max(0.02f, bounds.size.x - 0.02f),
            Mathf.Max(0.02f, bounds.size.y - 0.02f));
        Vector2 candidateCenter = position + offset;
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                Vector2 sample = candidateCenter + Vector2.Scale(size * 0.45f, new Vector2(x, y));
                if (!GridRails.IsCellSafe(sample) || !LavaTerrain.IsLandable(sample)) return false;
            }
        }

        int count = Physics2D.OverlapBoxNonAlloc(candidateCenter, size,
            transform.eulerAngles.z, bookReturnOverlapBuffer);
        for (int i = 0; i < count; i++)
        {
            Collider2D other = bookReturnOverlapBuffer[i];
            bookReturnOverlapBuffer[i] = null;
            if (other == null || other.isTrigger || other.transform.root == transform.root) continue;
            return false;
        }

        return true;
    }

    /// <summary>Habilidad "Dash": toma control total del movimiento por
    /// "duration" (tiene MÁS prioridad que el knockback — un dash se siente
    /// imparable) — quien la llama es responsable de manejar la invencibilidad
    /// (ver Health.IsInvulnerable), esto solo mueve el cuerpo.</summary>
    public void StartDash(Vector2 velocity, float duration)
    {
        dashVelocity = velocity;
        dashTimer = duration;
    }

    public bool IsDashing => dashTimer > 0f;

    public void SetFacingOverride(Vector2? direction)
    {
        facingOverride = direction;
    }

    public void IncreaseMoveSpeed(float amount)
    {
        moveSpeed += amount;
    }

    /// <summary>Te lleva una avalancha (ver `AvalancheMass`). Hay que llamarla
    /// TODOS los cuadros mientras el jugador siga atrapado: el arrastre se
    /// vence solo en `CarryTimeout` si dejan de refrescarlo.
    ///
    /// Ese vencimiento no es pereza, es la forma segura de hacerlo: si en vez
    /// de esto hubiera un `ClearCarry()` explícito, cualquier camino por el
    /// que la avalancha desaparezca sin llamarlo —el jugador muere, se recarga
    /// el nivel, se destruye el objeto a mitad de un cuadro— dejaría al
    /// jugador arrastrado para siempre por una avalancha que ya no existe.
    /// Refrescando un timer, el caso malo se arregla solo en una décima de
    /// segundo.</summary>
    public void ApplyCarry(Vector2 flowVelocity)
    {
        ApplyCarry(null, flowVelocity);
    }

    /// <summary>Arrastra al jugador bajo responsabilidad de un efecto concreto.
    /// El dueño puede cancelar su arrastre sin borrar el de otra habilidad.</summary>
    public void ApplyCarry(object owner, Vector2 flowVelocity)
    {
        carryOwner = owner;
        carryVelocity = flowVelocity;
        carryTimer = CarryTimeout;
    }

    /// <summary>Retira el arrastre solo si sigue perteneciendo al mismo efecto.</summary>
    public void ReleaseCarry(object owner)
    {
        if (!ReferenceEquals(carryOwner, owner)) return;
        carryOwner = null;
        carryVelocity = Vector2.zero;
        carryTimer = 0f;
        if (rb != null && dashTimer <= 0f && knockbackTimer <= 0f)
            rb.velocity = Vector2.zero;
    }

    /// <summary>La velocidad mientras una avalancha te lleva: la corriente más
    /// lo que vos puedas hacer contra ella, y lo que podés hacer depende de
    /// HACIA DÓNDE empujes.
    ///
    /// El input se parte en dos: la parte PERPENDICULAR a la corriente
    /// conserva el control (incluso un poco más que caminando normal) y la
    /// parte PARALELA queda casi anulada. Eso es todo el diseño del ataque en
    /// tres líneas: pelearle de frente a la avalancha no sirve, salirse de
    /// costado sí — y como te lleva a la misma velocidad a la que ella baja,
    /// el que reacciona rápido se escapa y el que se queda tildado termina
    /// afuera de la pantalla.</summary>
    private Vector2 GetCarriedVelocity()
    {
        if (moveInput.sqrMagnitude < 0.0001f || carryVelocity.sqrMagnitude < 0.0001f) return carryVelocity;

        Vector2 flowDirection = carryVelocity.normalized;
        Vector2 input = moveInput.normalized;

        Vector2 alongComponent = flowDirection * Vector2.Dot(input, flowDirection);
        Vector2 lateralComponent = input - alongComponent;

        Vector2 control = lateralComponent * carryLateralControl + alongComponent * carryAlongControl;

        return carryVelocity + control * moveSpeed;
    }

    private void Awake()
    {
        playerAttack = GetComponent<PlayerAttack>();
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();

        // La velocidad con la que el mago nace, que es el ritmo al que su
        // animacion de caminar fue dibujada. Todo lo que lo acelere o lo
        // frene despues se mide contra esto. Ver donde se escribe
        // `animator.speed`.
        baseWalkSpeed = moveSpeed;
        spriteRenderer = GetComponent<SpriteRenderer>();
        walkDownFrames = SliceHorizontalSheet(walkDownSheet, nameof(walkDownSheet));
        walkUpFrames = SliceHorizontalSheet(walkUpSheet, nameof(walkUpSheet));
        walkSideFrames = SliceHorizontalSheet(walkSideSheet, nameof(walkSideSheet));
        idleDownFrames = SliceHorizontalSheet(idleDownSheet, nameof(idleDownSheet));
        attackDownFrames = SliceHorizontalSheet(attackDownSheet, nameof(attackDownSheet));
        attackUpFrames = SliceHorizontalSheet(attackUpSheet, nameof(attackUpSheet));
        idleUpFrames = SliceHorizontalSheet(idleUpSheet, nameof(idleUpSheet));
        idleSideFrames = SliceHorizontalSheet(idleSideSheet, nameof(idleSideSheet));

        // EN SILENCIO LAS TRES, y es la unica diferencia con las de arriba:
        // son opcionales. Avisar por consola de una hoja de muerte sin
        // asignar seria tres advertencias en cada carga de escena por algo
        // que tiene una salida perfectamente buena (el giro de siempre).
        deathDownFrames = SliceHorizontalSheet(deathDownSheet, null);
        deathUpFrames = SliceHorizontalSheet(deathUpSheet, null);
        deathSideFrames = SliceHorizontalSheet(deathSideSheet, null);
        // La radio ya va en el cinturón del guardián. La capa aparte queda para el sprite de respaldo.
        if (idleDownFrames == null && GetComponent<PlayerBeltRadioVisual>() == null)
            gameObject.AddComponent<PlayerBeltRadioVisual>();
        if (TutorialProgress.Done)
            PlayerHeadphoneMusic.StartAfterTutorial();
        ApplyHudPortrait();

        // El jugador es un cuerpo parado en el piso como cualquier otro: misma
        // banda, mismo criterio de ancla (ver `GroundDepth`). Su orden no
        // cambia —ya estaba en 4—; lo que cambia es que deja de ordenarse por
        // el medio de su dibujo.
        GroundDepth.Apply(spriteRenderer);

        // Que la sombra no se dibuje encima de un muro que esta abajo. El
        // oval es hijo de la escena con su desfase ya puesto, asi que el
        // componente lo lee de ahi y no hay nada que configurar.
        // LA SOMBRA ACOMPANIA A LOS PIES. Al subir el sprite para que apoye
        // en el borde de la celda, el ovalo se habria quedado 2 px mas abajo
        // y se vería despegado. Va ANTES de `Attach` a proposito:
        // `GroundShadowHug` toma esta posicion como su desfase de reposo en
        // su `Awake`, que corre dentro del `AddComponent`.
        Transform ownShadow = transform.Find("Shadow");
        if (ownShadow != null)
        {
            float rootScaleY = Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.y));
            Vector3 shadowLocal = ownShadow.localPosition;
            shadowLocal.y = -HalfCell / rootScaleY;
            ownShadow.localPosition = shadowLocal;
        }

        GroundShadowHug.Attach(ownShadow);

        // El acceso al banco del Centro, abajo a la derecha. Va acá porque
        // este es el punto en que hay gameplay —y por lo tanto Centro al que
        // guardarle monedas—; es idempotente, así que no importa cuántas
        // veces se llame.
        EnergyCenterBankHud.Ensure();

        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        // Las piezas del bug de las paredes convertido en mecanica (ver
        // `PLAN.md` 8.3). Se agregan por codigo y no en la escena para que no
        // dependan de que alguien se acuerde de arrastrarlas al prefab.
        WallWalkState.Ensure(gameObject);
        VoidFall.Ensure(gameObject);

        // El Desvio se agrega SIEMPRE y se pregunta por el desbloqueo adentro
        // (ver `DeflectAbility.Update`), no se agrega al desbloquearse: asi no
        // hace falta que nadie se acuerde de crearlo en el momento en que cae el
        // item, y una partida cargada con la habilidad ya ganada la trae puesta
        // sin ningun paso extra.
        DeflectAbility.Ensure(gameObject);
        ScepterAbility.Ensure(gameObject);
        HealingWandAbility.Ensure(gameObject);
        ProjectedBeamAbility.Ensure(gameObject);
        PlayerFireDamageProtection.Ensure(gameObject);
        StaticPullAbility.Ensure(gameObject);

        // Migración de partidas anteriores al desbloqueo tutorial de Energía
        // Estática: quien ya superó el techo también recibe esta habilidad.
        if (TutorialProgress.Done && !AbilityPickup.IsUnlocked(SpecialAbilityType.EnergiaEstatica))
        {
            StaticPullAbility.GrantFromTutorial();
        }

        // ====================== EL NINJA DEL SOL, PUESTO DE ENTRADA ======================
        //
        // Pedido: "activa ahora de primeras al empezar el 1er nivel (no
        // tutorial) la habilidad de ninja de sol, para hacer mis pruebas de
        // primeras".
        //
        // ES UN INTERRUPTOR DE PRUEBAS, NO BALANCE. Regalar una pasiva que
        // normalmente sale de un cofre cambia la curva del primer piso entero,
        // asi que vive detras de una constante con nombre: apagarlo es poner
        // `false` en la linea de abajo, y el dia que alguien se pregunte por
        // que el Ninja viene puesto, la respuesta esta en el mismo lugar que el
        // interruptor.
        //
        // EN EL NIVEL 1 Y NO EN EL TECHO: `TutorialProgress.Done` es lo que
        // separa al tutorial del juego (ver `TutorialLevel`). En el techo el
        // tutorial reparte sus propias habilidades de a una y en el orden que
        // le conviene; meterle una pasiva que dispara sola estrellas a los
        // enemigos le arruinaria el primer ejercicio.
        if (SunNinjaFromTheStart && TutorialProgress.Done
            && !AbilityPickup.IsUnlocked(SpecialAbilityType.NinjaDelSol))
        {
            AbilityPickup.SetUnlocked(SpecialAbilityType.NinjaDelSol);
        }

        // Trepar Paredes solo si el jugador YA se la gano en una partida
        // anterior: el progreso sobrevive a morir y a la tecla R, asi que la
        // habilidad tiene que volver con el.
        // ====================== LA TECLA DE TREPAR SE QUITO ======================
        //
        // Aca se agregaba `WallClimbAbility`, que ofrecia un cartel "[F] para
        // trepar" y teletransportaba al jugador adentro de la pared. Se quito
        // a pedido: a las paredes se sube con el bug y nada mas.
        //
        // Lo que NO se toco es `WallClimbProgress`: sigue anotando el
        // descubrimiento, sigue guardandose en la partida y lo sigue
        // consultando `WallWalkState`. Lo unico que desaparecio es el atajo
        // por tecla.
    }

    /// <summary>Si el Ninja del Sol viene desbloqueado al entrar al nivel 1.
    ///
    /// EN TRUE A PEDIDO, PARA PROBAR. Ponerlo en false lo devuelve a lo
    /// normal: se consigue como cualquier otra, de un cofre o de un librero.</summary>
    private const bool SunNinjaFromTheStart = true;

    private void Update()
    {
        moveInput.x = Input.GetAxisRaw("Horizontal");
        moveInput.y = Input.GetAxisRaw("Vertical");

        // ====================== EL PAD DEL CELULAR ======================
        //
        // Entra acá, en el mismo lugar donde se leen los ejes del teclado, y
        // ANTES de las maldiciones: con los controles invertidos el pad se
        // invierte igual que el teclado (ver el comentario de abajo, que dice
        // lo mismo del pad del libro).
        //
        // Y PISA LOS EJES en vez de sumarse: en el celular no hay teclado que
        // sumar, y sumar dejaría a un eje trabado si algún día conviven los
        // dos. Mientras no haya dedo apoyado, `Current` devuelve cero y el
        // teclado sigue mandando como siempre — en modo computadora esto no
        // existe (ver `MobileMoveInput.Current`).
        Vector2 touchPad = MobileMoveInput.Current;
        if (touchPad.sqrMagnitude > 0.01f) moveInput = touchPad;

        // ====================== EL LIBRO DEJA UNA PUERTA ABIERTA ======================
        //
        // Con el libro abierto el teclado es de la bola, no del mago (ver
        // `PlayerInputLock`), y el mago se quedaba parado comiendo golpes sin
        // poder esquivar. Las cuatro flechas de la ventanita de la pelea
        // entran por aca (ver `BookEscortInput`, que se apaga sola si el
        // libro no esta abierto — el bloqueo de la arania o del aturdimiento
        // siguen dejandolo quieto).
        //
        // VA ANTES DE LAS MALDICIONES A PROPOSITO: con los controles
        // invertidos, el pad se invierte igual que el teclado. Si entrara
        // despues, el libro seria una forma de escaparle a la maldicion.
        bool fromEscortPad = false;

        if (LevelIntroSequence.BlocksGameplay || PlayerInputLock.IsLocked)
        {
            moveInput = BookEscortInput.Current;
            fromEscortPad = moveInput.sqrMagnitude > 0.01f;

            // SONDA (ver `BookEscortPad.OnPointerDown`): la otra mitad de la
            // cadena. Si sale esta linea y el mago igual no se mueve, lo que
            // come el movimiento esta mas abajo —una maldicion, el fuego
            // magico, un congelamiento—; si no sale pero si salio la del
            // pad, el que falla es el candado o la visibilidad del pad.
            if (!avisoPadLlego && moveInput.sqrMagnitude > 0.01f)
            {
                avisoPadLlego = true;
                Debug.Log("PlayerController: la direccion del pad SI llega ("
                    + moveInput + ").", this);
            }
        }

        // LAS MALDICIONES DE LAS GRIETAS OPINAN ACA Y EN NINGUN OTRO LADO.
        // Este es el unico punto del juego donde se lee el teclado, asi que
        // tanto "controles invertidos" como "paso borracho" entran con una
        // sola linea y sin ensuciar el resto del movimiento. Fuera de una
        // maldicion activa, `TransformInput` devuelve lo mismo que recibio.
        moveInput = RiftCurse.TransformInput(moveInput);

        // ====================== Y EL FUEGO MAGICO LE SACA LAS PIERNAS ======================
        //
        // Pedido (L2-22): atrapado por la energia purpura, el mago no camina
        // —pero sigue apuntando y disparando, que es lo unico que le queda—.
        //
        // VA DESPUES DE LA MALDICION Y NO ANTES: con los controles invertidos
        // o el paso borracho, lo que hay que anular es el paso que el mago
        // IBA a dar, no la tecla cruda. Puesto antes, `TransformInput` podria
        // devolver movimiento a partir de un cero.
        //
        // Y SE ANULA EL INPUT en vez de la velocidad: asi tambien se cae el
        // paso de cuadricula, que nace de este mismo vector (ver
        // `GetRailVelocity`). El paso YA empezado se deja terminar a
        // proposito —es media celda— porque cortarlo en seco lo dejaria
        // descolocado entre dos casillas, que es justo lo que el modo de
        // rieles existe para evitar.
        // ====================== Y LAS FLECHAS DE LA VENTANITA PASAN ======================
        //
        // Esta linea es la que borraba el pad: el libro toma el bloqueo
        // completo, el bloqueo completo tambien quita las piernas, y lo que
        // las cuatro flechas acababan de escribir se perdia aca.
        //
        // `AllowsEscortMovement` es mas estrecho que "hay un bloqueo": pide
        // que TODOS los bloqueos que haya sean del libro. Con la arania
        // encima o aturdido, el mago se queda quieto igual que siempre.
        if (!PlayerInputLock.AllowsMovement
            && !(fromEscortPad && PlayerInputLock.AllowsEscortMovement))
        {
            moveInput = Vector2.zero;
        }

        // ====================== CONTRA EL CHORRO NO SE CAMINA ======================
        //
        // Va al final del bloque de entrada, DESPUES de la maldicion y del
        // bloqueo, por el mismo motivo que ellos: este es el unico punto del
        // juego donde se arma `moveInput`, y de aca salen los dos modos. Con
        // una sola linea, el teclado, el pad tactil, el modo Libre y el de
        // Cuadricula quedan cubiertos — el paso de cuadricula nace de este
        // mismo vector (ver `RailInputDirection`).
        moveInput = WithoutPushingIntoBeam(moveInput);

        ApplyCurseSize();

        Vector2 movementFacing = moveInput;
        if (movementFacing.sqrMagnitude <= 0.01f && railHasTarget)
            movementFacing = new Vector2(railDir.x, railDir.y);

        // El dash fija el rumbo. La puntería del arco se aplica al final del
        // cuadro, cuando PlayerAttack ya actualizó la carga y su dirección.
        if (dashTimer > 0f && facingOverride.HasValue)
        {
            facingDirection = facingOverride.Value;
        }
        else if (movementFacing.sqrMagnitude > 0.01f)
        {
            facingDirection = movementFacing;
        }
        else if (facingOverride.HasValue)
        {
            facingDirection = facingOverride.Value;
        }

        // RESBALAR NO ES CAMINAR.
        //
        // Sobre hielo el cuerpo se sigue moviendo despues de soltar las teclas
        // —esa inercia ES el hielo— y hasta ahora seguia moviendo tambien las
        // piernas. Se veia raro por una razon concreta: la animacion de
        // caminata dice "estoy empujando contra el piso", y lo que esta pasando
        // es exactamente lo contrario, que el piso no agarra. Quieto y
        // desplazandose, el cuerpo cuenta solo: no estoy caminando, me estan
        // llevando.
        //
        // EL TRAMO FINAL DE UN PASO EN CUADRICULA SI SIGUE ANIMANDO. Ahi el
        // jugador solto la tecla a mitad de casilla y el cuerpo termina el paso
        // por su cuenta (ver `GetRailVelocity`): eso SI es caminar, es el final
        // de un paso que el pidio. Por eso no alcanza con mirar solo el input.
        bool pressing = moveInput.sqrMagnitude > 0.01f;
        bool slipping = !pressing && SnowField.GetSlip(transform.position) > 0f;

        animateWalk = pressing || (IsMoving && !slipping);
    }

    /// <summary>Tira a la basura el paso de cuadricula en curso.
    ///
    /// HACE FALTA CADA VEZ QUE OTRO MUEVE EL CUERPO. El destino de un paso es
    /// "la celda de al lado de donde estaba el jugador": si en el medio lo
    /// empuja una avalancha, lo arrastra un vortice, muere y reaparece en otro
    /// lado, o lo mueve una secuencia de camara, ese destino pasa a apuntar a
    /// una celda que puede estar lejos o del otro lado de una pared. Sin tirarlo,
    /// al recuperar el control el jugador se iria caminando solo hasta la celda
    /// donde estaba antes.</summary>
    private bool railUsedMeltSlide;

    private void ClearRailStep()
    {
        railHasTarget = false;
        railDir = Vector2Int.zero;
        railElapsed = 0f;
        railUsedMeltSlide = false;
    }

    /// <summary>Apagar y volver a prender este componente (morir y reintentar,
    /// la caida por el hueco, el tutorial) tampoco puede dejar un paso
    /// colgado — ver `ClearRailStep`.</summary>
    private void OnEnable()
    {
        ClearRailStep();
    }

    /// <summary>El encogimiento de la maldicion "TE HICIERON PEQUENIO".
    ///
    /// SE GUARDA LA ESCALA DE ORIGEN LA PRIMERA VEZ y se multiplica sobre esa,
    /// nunca sobre la actual. Multiplicar sobre la actual encoge de nuevo en
    /// cada cuadro y el jugador desaparece en dos segundos — y lo peor es que
    /// al terminar la maldicion no habria a que volver.
    ///
    /// La Sombra no necesita nada: ya se copia la escala del jugador (ver
    /// `ShadowCloneAbility`), asi que encoge sola y con el mismo numero.</summary>
    private void ApplyCurseSize()
    {
        if (!hasBaseScale)
        {
            baseScale = transform.localScale;
            hasBaseScale = true;
        }

        float wanted = RiftCurse.SizeMultiplier;

        // Suave en los dos sentidos: encoger de golpe se lee como un cambio de
        // sprite, y encogerse se tiene que leer como algo que te pasa.
        curseScale = Mathf.MoveTowards(curseScale, wanted, Time.deltaTime * 1.6f);

        transform.localScale = baseScale * curseScale;
    }

    private Vector3 baseScale;
    private bool hasBaseScale;
    private float curseScale = 1f;

    // ====================== EL RETROCESO DE PROYECTADA ======================
    //
    // Pedido: mientras el chorro rojo este encendido el mago retrocede lento y
    // continuo, no puede avanzar hacia donde dispara, y SI puede moverse de
    // costado para esquivar un hueco o frenar contra una pared.
    //
    // POR QUE NO ES UN `ApplyKnockback`. El empujon del proyecto tiene
    // prioridad sobre todo: su rama de `FixedUpdate` escribe la velocidad y se
    // va, asi que mientras dura el jugador no maneja nada. Llamandolo cada
    // cuadro —que es lo que haria falta para que el empuje sea continuo— el
    // mago quedaria arrastrado SIN control lateral, que es justo lo que el
    // pedido quiere conservar.
    //
    // Es una deriva que se SUMA al caminar normal, y por eso vive acá, al lado
    // del resto del movimiento, y no en la habilidad. Las prioridades de
    // siempre quedan intactas: el dash, el empujon, el arrastre y el regreso
    // del libro siguen cortando antes (ver `FixedUpdate`), asi que ninguno
    // pierde su turno por culpa del chorro.

    /// <summary>Le saca al paso la parte que empuja hacia el chorro, y deja
    /// intacto lo lateral y lo que va hacia atras.
    ///
    /// Es una proyeccion y no un corte por ejes: en diagonal hay que quitar
    /// SOLO la componente que avanza contra el eje de puntería. Anulando el
    /// vector entero, apuntar en diagonal dejaria al mago clavado; anulando un
    /// eje, apuntar en diagonal le quitaria medio control lateral.</summary>
    private static Vector2 WithoutPushingIntoBeam(Vector2 input)
    {
        Vector2 aim = ProjectedBeamAbility.CastingAim;
        if (aim.sqrMagnitude < 0.0001f) return input;

        float forward = Vector2.Dot(input, aim);
        if (forward <= 0f) return input;

        return input - aim * forward;
    }

    /// <summary>La deriva hacia atras, en unidades por segundo. Cero si no hay
    /// chorro.</summary>
    private static Vector2 BeamRecoil()
    {
        Vector2 aim = ProjectedBeamAbility.CastingAim;
        if (aim.sqrMagnitude < 0.0001f) return Vector2.zero;

        return -aim * ProjectedBeamAbility.RecoilSpeed;
    }

    private void FixedUpdate()
    {
        if (firePassThroughActive && !FirePatch.PlayerOverlapsVisibleFire(this))
            firePassThroughActive = false;

        // Las tres salidas de abajo mueven el cuerpo por su cuenta. Se descarta
        // acá, en un solo lugar, en vez de repetirlo en cada una.
        if (railHasTarget && (dashTimer > 0f || knockbackTimer > 0f || carryTimer > 0f))
        {
            ClearRailStep();
        }

        if (dashTimer > 0f)
        {
            dashTimer -= Time.fixedDeltaTime;
            rb.velocity = dashVelocity;
            return;
        }

        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.fixedDeltaTime;
            rb.velocity = knockbackVelocity;
            return;
        }

        if (carryTimer > 0f)
        {
            carryTimer -= Time.fixedDeltaTime;
            if (carryTimer > 0f)
            {
                rb.velocity = GetCarriedVelocity();
                return;
            }

            carryTimer = 0f;
            carryVelocity = Vector2.zero;
            carryOwner = null;
        }

        if (bookReturnRequested)
        {
            UpdateBookReadingReturn();
            return;
        }

        // MODO CUADRICULA. Va DESPUES del dash, del empujon y del arrastre a
        // proposito: todos esos siguen moviendo el cuerpo libremente, en
        // cualquier angulo, sin enterarse de la grilla.
        //
        // Y no hace falta que se enteren. La regla es "cuando nada te esta
        // empujando, estas en la grilla": apenas el empujon termina, el paso de
        // abajo encuentra al jugador descolocado y lo lleva al centro de la
        // celda mas cercana. Eso salva de un golpe la avalancha, el knockback,
        // el vortice, la embestida del jefe y la daga sobre el Centro, sin
        // reescribir ninguno.
        //
        if (GridMovementMode.OnRails && GridRails.Ready)
        {
            // Trepar Paredes apaga la cuadricula: ahi el jugador esta DENTRO de
            // celdas de pared (ver PLAN 8.3), que no son caminables, asi que
            // cualquier paso con chequeo de grilla lo dejaria clavado para
            // siempre. Y el paso en curso se descarta, porque al salir de la
            // pared va a estar en otra celda.
            if (WallWalkState.IsActive)
            {
                ClearRailStep();
            }
            else
            {
                // ====================== EL PASO VIEJO NO TE SIGUE EMPUJANDO ======================
                //
                // En Cuadricula el movimiento es un paso YA decidido hacia el
                // centro de una celda. Si el jugador apunto el chorro justo
                // despues de arrancar un paso hacia adelante, ese paso seguiria
                // llevandolo contra su propio chorro durante media celda —
                // `WithoutPushingIntoBeam` solo limpia pasos NUEVOS, porque el
                // que ya empezo no vuelve a mirar el input.
                //
                // Se descarta y listo. El modo de rieles ya sabe recomponerse
                // desde cualquier lado: en cuanto nada lo empuja, el paso
                // siguiente lo lleva al centro de la celda mas cercana (es el
                // mismo mecanismo que lo salva del knockback y del vortice).
                if (railHasTarget && Vector2.Dot(
                        new Vector2(railDir.x, railDir.y),
                        ProjectedBeamAbility.CastingAim) > 0f)
                {
                    ClearRailStep();
                }

                // La telarania tambien frena sobre rieles. Va aca y no adentro
                // de `GetRailVelocity` porque ahi se decide A DONDE se va el
                // paso, y eso no cambia: lo unico que cambia es cuanto tarda en
                // llegar. Mezclarlo adentro ademas estiraria los tiempos limite
                // de cada paso, que estan calculados a velocidad plena.
                //
                // Y la deriva del chorro se SUMA al paso: sobre rieles el mago
                // sigue yendo de centro a centro, pero mientras tanto el
                // retroceso lo va corriendo. El paso siguiente nace de donde
                // quedo, asi que la grilla se reacomoda sola.
                rb.velocity = GetRailVelocity() * WebSlowdown() + BeamRecoil();
                return;
            }
        }

        Vector2 desired = moveInput.normalized * moveSpeed * WebSlowdown() * RiftCurse.SpeedMultiplier;

        // Y el retroceso del chorro se suma al paso pedido, no se escribe
        // encima: asi la rampa de abajo lo acelera igual que a todo lo demas
        // —el empuje ENTRA de a poco, que es lo que lo hace "lento y
        // continuo"— y caminar de costado se nota entero, porque la velocidad
        // lateral (5) le gana de lejos a la deriva (1.8).
        desired += BeamRecoil();

        // Sobre piso normal la velocidad SUBE hasta la pedida en vez de
        // saltar a ella. Ver `WalkVelocityWithRamp`.
        float slip = SnowField.GetSlip(transform.position);
        if (slip <= 0f)
        {
            rb.velocity = WalkVelocityWithRamp(desired);
            return;
        }

        // Sobre nieve, en cambio, la velocidad se ACERCA a la deseada en vez
        // de saltar a ella. Ese retardo es todo el efecto: arrancar cuesta,
        // frenar cuesta más, y cambiar de dirección te lleva de largo porque
        // la velocidad vieja todavía no terminó de morir. No se toca
        // `moveSpeed` a propósito — el jugador no va más lento, va más
        // torpe, que es lo que hace que resbalar hacia un pozo sea culpa de
        // la inercia y no de un número escondido.
        float acceleration = Mathf.Lerp(iceAccelerationMax, iceAccelerationMin, slip);
        rb.velocity = Vector2.MoveTowards(rb.velocity, desired, acceleration * Time.fixedDeltaTime);
    }

    /// <summary>La velocidad de este cuadro: la dirección que se pide, con la
    /// rapidez que la rampa permite todavía.
    ///
    /// ====================== ES EL MISMO MECANISMO DE LA NIEVE ======================
    ///
    /// `Vector2.MoveTowards` acercándose a lo deseado es exactamente lo que ya
    /// hacía el campo de nieve tres líneas más abajo. Lo único que cambia es
    /// de dónde sale el empuje: la nieve usa un número suelto y pensado para
    /// sentirse torpe, y esto lo calcula para que la rampa dure lo que dice
    /// `rampSecondsAtLevelZero`.
    ///
    /// La nieve sigue siendo mucho más torpe que el piso normal, y eso no es
    /// casualidad: su empuje máximo (`iceAccelerationMax`, 14) es menos de la
    /// mitad del que da esta rampa en el nivel 0. Ver
    /// `Tools/sim_aceleracion.py`, que compara los dos.
    ///
    /// ====================== LO QUE NO SE TOCO ======================
    ///
    /// FRENAR. Al soltar la tecla, el mago se para en seco igual que siempre.
    /// Se pidió la aceleración —"cuanto tarda player en alcanzar la velocidad
    /// máxima"— y una frenada con inercia es otra cosa: de la posición exacta
    /// en la que uno se detiene dependen el borde de un hueco, la lava y los
    /// pinchos, así que deslizarse al soltar agregaría muertes que nadie pidió.
    ///
    /// DOBLAR. La rampa mira cuánta velocidad lleva el cuerpo SIN mirar hacia
    /// dónde, así que cambiar de dirección no la reinicia: el que dobla a toda
    /// velocidad sigue a toda velocidad. Reiniciar en cada giro se leería como
    /// que el mago se traba, y lo que se pidió que se sienta es el arranque.
    ///
    /// Y UN EMPUJON NO ES UN IMPULSO. Si el cuerpo viene MAS rápido que lo que
    /// se pide —el final de un empujón, de un dash o de un arrastre—
    /// `MoveTowards` lo baja con el mismo empuje en vez de dejarlo correr: un
    /// golpe no se convierte en una carrerita gratis.</summary>
    private Vector2 WalkVelocityWithRamp(Vector2 desired)
    {
        float target = desired.magnitude;

        // Sin tecla apretada no hay rampa que calcular: frena como siempre.
        if (target < 0.0001f) return Vector2.zero;

        float acceleration = target / Mathf.Max(0.0001f, CurrentRampSeconds());
        float speed = Mathf.MoveTowards(rb.velocity.magnitude, target,
            acceleration * Time.fixedDeltaTime);

        return desired / target * speed;
    }

    /// <summary>Lo que tarda hoy la rampa, según los niveles de "Velocidad de
    /// Movimiento" que el jugador haya comprado.
    ///
    /// ====================== EL NIVEL COMPRADO, NO LA VELOCIDAD ======================
    ///
    /// Se mira `PlayerProgress.MoveSpeedPurchases` y no `moveSpeed`, y la
    /// diferencia es el gato: su mejora SUMA velocidad por un rato
    /// (`LuckyCatBuff`), y la donación de energía la resta. Si la rampa se
    /// midiera sobre la velocidad actual, un buff temporal también le
    /// mejoraría la aceleración —una mejora que el jugador no compró— y al
    /// vencerse se la quitaría.
    ///
    /// Con el nivel comprado, el gato hace lo suyo: corre más rápido, y la
    /// rampa tarda lo mismo en llevarlo a esa velocidad más alta. O sea que
    /// acelera MAS fuerte sin acelerar durante menos tiempo.</summary>
    public float CurrentRampSeconds()
    {
        int level = Mathf.Max(0, PlayerProgress.MoveSpeedPurchases);
        float seconds = rampSecondsAtLevelZero
            * Mathf.Pow(rampSecondsFactorPerSpeedLevel, level);

        return Mathf.Max(rampSecondsFloor, seconds);
    }

    private void UpdateBookReadingReturn()
    {
        Vector2 current = rb.position;
        if (Vector2.Distance(current, bookReturnTarget) <= 0.12f)
        {
            rb.velocity = Vector2.zero;
            bookReturnPath.Clear();
            bookReturnWaypoint = 0;
            bookReturnNeedsPath = false;
            return;
        }

        bookReturnRetry -= Time.fixedDeltaTime;
        if (bookReturnNeedsPath || (bookReturnPath.Count == 0 && bookReturnRetry <= 0f))
        {
            bookReturnPath.Clear();
            System.Collections.Generic.List<Vector2> route =
                GridRails.FindSafePath(current, bookReturnTarget);
            // Una ruta puede no existir si se cerró el paso mientras el
            // jugador leía. Deja la lista vacía para esperar y volver a buscar
            // en el siguiente intervalo, en vez de lanzar ArgumentNullException.
            if (route != null) bookReturnPath.AddRange(route);
            bookReturnWaypoint = 0;
            while (bookReturnWaypoint < bookReturnPath.Count
                && Vector2.Distance(current, bookReturnPath[bookReturnWaypoint]) <= 0.12f)
                bookReturnWaypoint++;
            bookReturnNeedsPath = false;
            bookReturnRetry = 0.5f;
        }

        if (bookReturnWaypoint >= bookReturnPath.Count)
        {
            rb.velocity = Vector2.zero;
            return;
        }

        Vector2 waypoint = bookReturnPath[bookReturnWaypoint];
        if (!IsSafeBookReturnPosition(waypoint))
        {
            bookReturnNeedsPath = true;
            rb.velocity = Vector2.zero;
            return;
        }

        Vector2 toWaypoint = waypoint - current;
        if (toWaypoint.magnitude <= Mathf.Max(0.01f, moveSpeed * Time.fixedDeltaTime))
        {
            rb.velocity = Vector2.zero;
            bookReturnWaypoint++;
            return;
        }

        rb.velocity = toWaypoint.normalized * moveSpeed;
    }

    /// <summary>El movimiento sobre rieles, de un cuadro de fisica.
    ///
    /// LA REGLA QUE DEFINE EL FEELING, y es la razon por la que esto no se
    /// siente como un juego por turnos: **nunca frena**. Cuando el jugador
    /// suelta las teclas a mitad de casilla, el cuerpo SIGUE a velocidad plena
    /// hasta el centro; y cuando llega con una tecla apretada, arranca la
    /// casilla siguiente en el mismo cuadro, sin pausa. Si en vez de eso
    /// desacelerara al llegar, aparecerian el "paso, pausa, paso" y la
    /// sensacion de turnos, que es justo lo que no se queria.
    ///
    /// Lo que SI cambia respecto del movimiento libre es que **girar solo se
    /// puede en un centro de celda**. A 5 celdas por segundo eso es hasta 0.2s
    /// de espera para doblar. No es un bug: es la consecuencia directa de
    /// moverse sobre rieles, y es lo primero que hay que juzgar al probarlo.
    ///
    /// DOS CONCESIONES para que no se sienta pegajoso, las dos a mitad de paso:
    ///
    /// - **Marcha atras inmediata.** Si el jugador pide justo la direccion
    ///   contraria, el destino pasa a ser la celda de la que salio, sin esperar
    ///   a terminar la actual. Sin esto, arrepentirse de un paso cuesta medio
    ///   paso mas, que es exactamente la clase de demora que se lee como
    ///   controles pesados.
    /// - **Diagonal que no entra, se parte.** Si se aprietan arriba+derecha y
    ///   la diagonal esta bloqueada, se prueba arriba y despues derecha. Asi
    ///   caminar contra una esquina sigue avanzando por donde si se puede, en
    ///   vez de dejar al jugador clavado apretando dos teclas.</summary>
    /// <summary>Cuanto lo frena la telarania que esta pisando: 1 sin tela,
    /// hasta casi detenido dentro de una bomba de la Arania.
    ///
    /// SE MULTIPLICA LA VELOCIDAD Y NO SE BLOQUEA EL CONTROL. La diferencia es
    /// todo el ataque: un jugador inmovilizado mira; un jugador lentisimo PELEA
    /// por salir, y elige hacia donde arrastrarse. Lo segundo es una situacion
    /// de juego, lo primero es una pausa.
    ///
    /// Y es lo mismo que ya hace la nieve con el resbalon, por el mismo motivo:
    /// el piso cambia como te movés, nunca si te movés.</summary>
    private float WebSlowdown()
    {
        float stick = WebField.GetStick(transform.position, gameObject);
        if (stick <= 0f) return 1f;

        // Queda un piso de velocidad aunque la tela sea la peor: arrastrarse
        // tiene que seguir llevandote a algun lado. Con cero, la bomba dejaria
        // de ser una trampa de la que se sale y pasaria a ser una espera.
        return Mathf.Max(MinWebSpeedFraction, 1f - stick);
    }

    /// <summary>Lo mas lento que puede dejarte una telarania, como fraccion de
    /// tu velocidad. Ver `WebSlowdown`.</summary>
    private const float MinWebSpeedFraction = 0.12f;

    private Vector2 GetRailVelocity()
    {
        Vector2 pos = rb.position;

        if (railHasTarget)
        {
            Vector2Int input = RailInputDirection();

            // Marcha atras: destino y origen se dan vuelta.
            bool reversing = railDir != Vector2Int.zero
                && input.x == -railDir.x && input.y == -railDir.y;

            if (reversing)
            {
                Vector2 previousTarget = railTarget;
                railTarget = railOrigin;
                railOrigin = previousTarget;
                railDir = input;
            }

            Vector2 delta = railTarget - pos;

            // "Llegue" es "este cuadro me pasaria de largo". Comparar contra un
            // epsilon fijo no sirve: a velocidad plena el cuerpo avanza
            // `moveSpeed * fixedDeltaTime` por cuadro (0.1 celdas con los
            // numeros de hoy), asi que con un epsilon mas chico que eso nunca
            // se daria por llegado y oscilaria alrededor del centro para
            // siempre.
            float reach = Mathf.Max(0.01f, moveSpeed * Time.fixedDeltaTime);

            if (delta.magnitude > reach)
            {
                // EL RELOJ DEL PASO CORRE AL RITMO AL QUE SE AVANZA, no al del
                // mundo. El tiempo limite esta calculado a velocidad plena (ver
                // mas abajo), asi que en una telarania —que deja al jugador al
                // 12%— cualquier paso se pasaria de tiempo y el rescate lo
                // teletransportaria fuera de la trampa. O sea que la telarania
                // habria sido la forma mas rapida de escaparse de la telarania.
                //
                // Contando el tiempo ya escalado, el limite sigue midiendo lo
                // unico que tiene que medir: si el paso AVANZA o esta trabado.
                railElapsed += Time.fixedDeltaTime * WebSlowdown();

                // Todavia tiene tiempo: sigue yendo.
                if (railElapsed <= railTimeout) return delta.normalized * moveSpeed;

                // SE ACABO EL TIEMPO: el paso no se puede completar. Ver el
                // comentario de `railElapsed`. En vez de seguir empujando
                // contra lo que sea que lo frena, se rinde y se lo saca de ahi.
                ClearRailStep();
                RescueToSafeCell();
                pos = rb.position;
            }
            else
            {
                // Clavado exacto en el centro. Es lo que garantiza el "siempre
                // termina en el medio de la casilla" sin acumular error cuadro
                // a cuadro.
                rb.position = railTarget;
                pos = railTarget;
                railHasTarget = false;
            }
        }

        // Parado en un centro: se decide el paso siguiente.
        Vector2Int wanted = RailInputDirection();

        // LA NIEVE, TRADUCIDA A LA GRILLA. Resbalar es inercia, o sea
        // movimiento continuo por definicion: sobre rieles se convierte en
        // "te pasas de largo". Si el jugador suelta las teclas sobre nieve,
        // igual se va una casilla mas en la direccion que traia.
        //
        // Sin esto la nieve de las Grietas simplemente no existiria en modo
        // cuadricula, y es un ataque entero del juego.
        if (wanted != Vector2Int.zero)
        {
            railUsedMeltSlide = false;
        }
        else if (railDir != Vector2Int.zero)
        {
            float slip = SnowField.GetSlip(pos);
            if (slip >= 1f || (slip > 0f && !railUsedMeltSlide))
            {
                wanted = railDir;
                if (slip < 1f) railUsedMeltSlide = true;
            }
        }

        if (wanted != Vector2Int.zero && TryStartRailStep(pos, wanted))
        {
            return (railTarget - pos).normalized * moveSpeed;
        }

        railDir = Vector2Int.zero;

        // DESCOLOCADO POR UN EMPUJON: de vuelta al centro. Es la otra mitad de
        // "cuando nada te empuja, estas en la grilla" (ver la bifurcacion en
        // FixedUpdate). Se hace con el mismo paso de siempre, asi que el
        // reencuadre se ve como un ultimo tramo de caminata y no como un salto.
        //
        // PERO SOLO SI ESA CELDA SE PUEDE PISAR, y esa condicion faltaba. Si el
        // jugador quedo medio metido en una pared (una esquina, el final de la
        // animacion de camara, un empujon fuerte), su celda ES la pared — y
        // esto lo mandaba a caminar hacia el centro de la pared, donde la
        // fisica no lo deja entrar. Nunca llegaba, y combinado con la falta de
        // tiempo limite de arriba, quedaba trabado para siempre.
        if (!GridRails.IsCellFree(pos))
        {
            railBlockedTimer += Time.fixedDeltaTime;

            // CON PACIENCIA, Y LA PACIENCIA NO ES OPCIONAL: meterse dentro de
            // una pared es una MECANICA de este juego (Trepar Paredes, PLAN
            // 8.3), y `WallWalkState` tarda 0.35s en confirmarla. Rescatar al
            // instante le arrancaria al jugador la pared justo cuando acaba de
            // entrar, y esa habilidad dejaria de existir.
            //
            // Esperando mas que ese confirmado, el caso legitimo se resuelve
            // solo: para cuando este timer llega, `WallWalkState.IsActive` ya
            // es true y la rama de cuadricula ni siquiera corre (ver
            // FixedUpdate). Lo unico que llega hasta aca es quedarse de verdad
            // atascado.
            if (railBlockedTimer < RailBlockedGrace) return Vector2.zero;

            RescueToSafeCell();
            railBlockedTimer = 0f;
            return Vector2.zero;
        }

        railBlockedTimer = 0f;

        // Y EL REENCUADRE NUNCA TE CAMINA HACIA UN POZO.
        //
        // ESTE ERA EL BUCLE DE LOS HUECOS. El chequeo de arriba usa
        // `IsCellFree`, que deja pisar huecos a proposito —caerse es una forma
        // legitima de moverse— asi que un jugador descolocado con el pivot
        // sobre un hueco pasaba de largo por ahi y caia en este reencuadre, que
        // lo mandaba derecho al centro del pozo. Sin apretar nada. Y como al
        // reaparecer volvia a quedar cerca del mismo borde, lo volvia a hacer:
        // el jugador miraba como su personaje caminaba solo al hueco, una y
        // otra vez.
        //
        // NO SE LO RESCATA, SE LO DEJA QUIETO. Rescatar a cualquiera que tenga
        // el pivot sobre un hueco romperia caerse del todo: entre pisar el
        // hueco y caer hay 0.15s de gracia (ver `HoleFallHazard`), y durante
        // esos 0.15s el control sigue encendido. Sacarlo de ahi seria sacarlo
        // de todas las caidas, incluida la bajada al nivel siguiente, que es
        // algo que el jugador HACE A PROPOSITO.
        //
        // Quieto es la respuesta correcta para los dos casos: si entro
        // caminando, se cae como siempre; si lo dejaron ahi de prepo, al menos
        // no lo empuja nada hacia el centro.
        if (!GridRails.IsCellSafe(pos)) return Vector2.zero;

        Vector2 center = GridRails.CellCenter(pos);
        Vector2 toCenter = center - pos;

        if (toCenter.magnitude > Mathf.Max(0.01f, moveSpeed * Time.fixedDeltaTime))
        {
            railOrigin = pos;
            railTarget = center;
            railHasTarget = true;

            // Su propio tiempo limite, y no el que quedo del paso anterior:
            // este tramo tambien puede quedar bloqueado (un enemigo parado
            // justo en el centro al que vuelve), y sin un margen propio
            // heredaria un numero que no tiene nada que ver con lo que mide.
            railElapsed = 0f;
            railTimeout = toCenter.magnitude / Mathf.Max(0.5f, moveSpeed) * 3f + 0.15f;

            return toCenter.normalized * moveSpeed;
        }

        // Solo si de verdad falta algo. Escribirle la posicion a un cuerpo
        // dinamico es un teletransporte para la fisica, y hacerlo todos los
        // cuadros estando ya en el centro seria pelearse con el solver de
        // gratis.
        if (toCenter.sqrMagnitude > 0.000001f) rb.position = center;

        return Vector2.zero;
    }

    /// <summary>Las teclas, recortadas a los nueve valores posibles. La
    /// diagonal sale de apretar DOS teclas, que es exactamente lo pedido:
    /// `GetAxisRaw` ya devuelve -1, 0 o 1 por eje, asi que arriba+derecha da
    /// (1,1) sin ningun trabajo extra.</summary>
    private Vector2Int RailInputDirection()
    {
        int x = moveInput.x > 0.5f ? 1 : (moveInput.x < -0.5f ? -1 : 0);
        int y = moveInput.y > 0.5f ? 1 : (moveInput.y < -0.5f ? -1 : 0);

        return new Vector2Int(x, y);
    }

    /// <summary>Lo saca de donde no puede estar y lo deja centrado en la celda
    /// pisable mas cercana.
    ///
    /// Es un teletransporte corto y se nota, pero es la salida correcta: la
    /// alternativa es el jugador trabado sin poder moverse, que es peor de
    /// lejos. Usa el mismo rescate que ya usan `GoblinAI` para un goblin que el
    /// Vortice dejo fuera del piso y `HoleFallHazard` para no reaparecer dentro
    /// del mismo pozo.</summary>
    private void RescueToSafeCell()
    {
        rb.position = GridRails.NearestSafeCellCenter(rb.position);
        rb.velocity = Vector2.zero;
    }

    private bool TryStartRailStep(Vector2 from, Vector2Int dir)
    {
        if (GridRails.TryGetStep(from, dir, out Vector2 target))
        {
            // El fuego no bloquea la celda: el jugador puede cruzarla, pero
            // FirePatch lo quema y lo devuelve mientras intenta avanzar solo
            // caminando. Un impacto fuerte habilita el paso temporalmente.
            // La regla vive en el efecto de la llama, no en la grilla, así
            // los enemigos conservan su comportamiento de caminar y arder.

            railOrigin = GridRails.CellCenter(from);
            railTarget = target;
            railDir = dir;
            railHasTarget = true;

            // El margen se calcula por paso y no es una constante: un paso
            // diagonal mide la raiz de dos, y la velocidad del jugador sube con
            // las mejoras. Por tres para que el juego normal no lo roce nunca.
            railElapsed = 0f;
            railTimeout = Vector2.Distance(railOrigin, railTarget)
                / Mathf.Max(0.5f, moveSpeed) * 3f + 0.15f;

            return true;
        }

        // Diagonal bloqueada: se parte en sus dos componentes rectas (ver el
        // comentario de GetRailVelocity). Las llamadas de abajo nunca vuelven a
        // entrar acá, porque sus direcciones ya son rectas.
        if (dir.x != 0 && dir.y != 0)
        {
            if (TryStartRailStep(from, new Vector2Int(dir.x, 0))) return true;
            if (TryStartRailStep(from, new Vector2Int(0, dir.y))) return true;
        }

        return false;
    }

    private void UpdateAnimation(bool isMoving)
    {
        string direction;
        if (Mathf.Abs(facingDirection.y) >= Mathf.Abs(facingDirection.x))
        {
            direction = facingDirection.y > 0 ? "Up" : "Down";
            if (!AttackVisualPlaying) spriteRenderer.flipX = false;
        }
        else
        {
            direction = "Side";
            // La hoja lateral nueva mira hacia la derecha por defecto; solo
            // se espeja cuando el personaje mira hacia la izquierda.
            if (!AttackVisualPlaying) spriteRenderer.flipX = facingDirection.x < 0;
        }

        // ====================== LOS PASOS VAN AL RITMO DE LA CAMINATA ======================
        //
        // Reporte: "cuando player se mueva mas rapido por tener mejorado su
        // stat de velocidad, la animacion de caminar tambien debe acelerarse
        // en proporcion (...) actualmente no se sincronizan los pasos cuando
        // player camina rapido".
        //
        // Y era literal: el `Animator` corria siempre a velocidad 1, asi que
        // con la mejora de velocidad comprada el mago se deslizaba — los pies
        // daban los mismos pasos por segundo mientras el cuerpo cubria el
        // doble de distancia.
        //
        // SALE DE LA VELOCIDAD REAL Y NO DEL STAT, y eso cubre mas de lo que
        // el pedido pide: la telarania que lo frena al 12%, la maldicion que
        // lo ralentiza y la nieve que lo desliza tambien quedan sincronizadas,
        // porque todas terminan en la misma velocidad del cuerpo. Un factor
        // calculado desde `PlayerProgress.MoveSpeedPurchases` habria arreglado
        // solo el caso del reporte.
        //
        // SOLO MIENTRAS CAMINA: el dagazo y el idle corren a su ritmo. Un
        // `animator.speed` global acelerado dejaria el navajazo en el doble de
        // rapido por tener las piernas rapidas.
        if (animator != null)
        {
            float wanted = isMoving && baseWalkSpeed > 0.01f
                ? Mathf.Clamp(rb.velocity.magnitude / baseWalkSpeed, 0.35f, 2.5f)
                : 1f;

            if (!Mathf.Approximately(animator.speed, wanted)) animator.speed = wanted;
        }

        string state = (isMoving ? "Walk_" : "Idle_") + direction;
        if (state != currentState)
        {
            if (animator != null && animator.runtimeAnimatorController != null)
                animator.Play(state);
            currentState = state;
        }

        SetVisualState(state);
    }

    /// <summary>Muestra el dagazo, una sola pasada.
    ///
    /// ====================== POR QUE EXISTE ======================
    ///
    /// El mago pegaba con la daga sin que su dibujo hiciera nada: seguía con
    /// el ciclo de caminar o quieto mientras el golpe salía. Las hojas de
    /// ataque que había en el proyecto (`1 Characters/1/Attack_*.anim`)
    /// apuntan al mago azul viejo y no se reproducen nunca.
    ///
    /// ====================== LAS TRES DIRECCIONES CON DOS HOJAS ======================
    ///
    /// Hacia abajo y de costado va la hoja de frente; hacia arriba, la de
    /// espaldas. De costado no hay hoja propia y se usa la de frente: el
    /// sombrero y la capa son casi simétricos, así que lo que se lee es el
    /// brazo saliendo, y eso vale para los dos lados. Mejor eso que un
    /// dagazo sin animación la mitad de las veces.
    ///
    /// Se llama desde `PlayerMelee` en el momento del golpe.</summary>
    public void PlayAttackVisual(Vector2 aimDirection)
    {
        if (aimDirection.sqrMagnitude > 0.0001f)
        {
            facingDirection = aimDirection.normalized;
            if (Mathf.Abs(facingDirection.y) < Mathf.Abs(facingDirection.x))
                spriteRenderer.flipX = facingDirection.x < 0f;
            else
                spriteRenderer.flipX = false;
        }

        Sprite[] frames = facingDirection.y > 0f && Mathf.Abs(facingDirection.y)
            >= Mathf.Abs(facingDirection.x)
            ? attackUpFrames
            : attackDownFrames;

        // Sin hoja asignada no pasa nada: el mago sigue como estaba, que es
        // exactamente como estaba antes de esto.
        if (frames == null || frames.Length == 0) return;

        displayedVisualState = "Attack";
        displayedFrames = frames;
        displayedFrameIndex = 0;
        displayedFrameTimer = 0f;
        displayedFrameDuration = Mathf.Max(0.01f, attackFrameDuration);

        attackVisualUntil = Time.time + displayedFrameDuration * frames.Length;

        ApplyDisplayedFrame();
    }

    /// <summary>Si el dagazo todavía se está viendo.</summary>
    private bool AttackVisualPlaying => attackVisualUntil > 0f
        && Time.time < attackVisualUntil;

    private void SetVisualState(string state)
    {
        // EL DAGAZO MANDA MIENTRAS DURA. Sin esto, el primer cuadro en que el
        // jugador se mueve —o deja de moverse— lo cortaria por la mitad, que
        // es justo cuando se da un dagazo: caminando.
        if (AttackVisualPlaying) return;

        if (displayedVisualState == state) return;

        displayedVisualState = state;
        displayedFrameIndex = 0;
        displayedFrameTimer = 0f;
        displayedFrameDuration = state.StartsWith("Walk_")
            ? Mathf.Max(0.01f, walkFrameDuration)
            : Mathf.Max(0.01f, idleFrameDuration);

        string direction = state.Substring(state.IndexOf('_') + 1);
        bool walking = state.StartsWith("Walk_");
        switch (direction)
        {
            case "Up": displayedFrames = walking ? walkUpFrames : idleUpFrames; break;
            case "Side": displayedFrames = walking ? walkSideFrames : idleSideFrames; break;
            default: displayedFrames = walking ? walkDownFrames : idleDownFrames; break;
        }

        ApplyDisplayedFrame();
    }

    private void LateUpdate()
    {
        Vector2? chargeFacing = playerAttack != null ? playerAttack.ChargeFacing : null;
        if (!IsDashing && !AttackVisualPlaying && chargeFacing.HasValue)
            facingDirection = chargeFacing.Value;

        UpdateAnimation(animateWalk);
        TickHudPortrait();

        // ====================== EL DAGAZO NO SE REPITE ======================
        //
        // Las demas animaciones son ciclos; esta es una sola pasada. Al
        // terminar se suelta el mando y el estado de siempre —caminar o
        // quieto— se vuelve a aplicar en el cuadro siguiente.
        if (attackVisualUntil > 0f && Time.time >= attackVisualUntil)
        {
            attackVisualUntil = 0f;
            displayedVisualState = "";

            SetVisualState(currentState.Length > 0 ? currentState : "Idle_Down");
        }

        if (displayedFrames == null || displayedFrames.Length == 0 || spriteRenderer == null) return;

        if (displayedFrames.Length > 1)
        {
            displayedFrameTimer += Time.deltaTime;
            while (displayedFrameTimer >= displayedFrameDuration)
            {
                displayedFrameTimer -= displayedFrameDuration;

                // El dagazo se clava en su ultimo cuadro en vez de volver al
                // primero: dar la vuelta se veria como dos golpes.
                if (AttackVisualPlaying && displayedFrameIndex >= displayedFrames.Length - 1)
                {
                    displayedFrameIndex = displayedFrames.Length - 1;
                    break;
                }

                displayedFrameIndex = (displayedFrameIndex + 1) % displayedFrames.Length;
            }
        }

        ApplyDisplayedFrame();
    }

    private void ApplyDisplayedFrame()
    {
        if (spriteRenderer != null && displayedFrames != null && displayedFrames.Length > 0)
            spriteRenderer.sprite = displayedFrames[Mathf.Clamp(displayedFrameIndex, 0, displayedFrames.Length - 1)];
    }

    private Sprite[] SliceHorizontalSheet(Texture2D texture, string sheetName)
    {
        // POR QUE AVISA. Antes devolvia null callado, y como el
        // SpriteRenderer se queda con el sprite que ya tenga puesto, una
        // hoja sin asignar o mal cortada se ve EXACTAMENTE igual que "el
        // cambio de skin no se aplico": el personaje viejo en pantalla y la
        // consola limpia. Avisar aca convierte eso en una linea de consola
        // que dice cual hoja es y por que.
        if (texture == null)
        {
            // `sheetName` en null = hoja opcional, no se avisa. Ver las tres
            // de muerte en `Awake`.
            if (sheetName != null)
                Debug.LogWarning("PlayerController: la hoja '" + sheetName
                    + "' no esta asignada en la escena; se queda el sprite "
                    + "anterior.", this);
            return null;
        }

        // ============== LA CANTIDAD DE CUADROS SE DEDUCE, NO SE FIJA ==============
        //
        // Antes venia escrita en cada llamada: 8, 8, 8, 7, 8, 8. Esos numeros
        // salian de las hojas viejas, y el 7 era el peor: una hoja de reposo
        // nueva con 4 o con 8 cuadros no cortaba, devolvia null y se quedaba
        // el sprite anterior — el mismo fallo mudo que costo una sesion
        // entera de buscar a ciegas.
        //
        // Los cuadros de este juego son CUADRADOS (ver
        // Assets/Docs/ESTILO_PIXEL.md), asi que la cantidad ya esta en la
        // imagen: ancho / alto. Deducirla hace que mande el arte y que el
        // codigo se adapte, en vez de obligar al arte a adivinar un numero.
        int frameHeight = texture.height;
        if (frameHeight <= 0 || texture.width % frameHeight != 0)
        {
            Debug.LogWarning("PlayerController: la hoja '" + sheetName
                + "' (" + texture.name + ") mide " + texture.width + "x"
                + texture.height + ", y el ancho no es un multiplo del alto: "
                + "los cuadros tienen que ser cuadrados. Se queda el sprite "
                + "anterior.", this);
            return null;
        }

        int frameWidth = frameHeight;
        int frameCount = texture.width / frameHeight;

        // El jugador y el Goblin tienen escala raíz 2. Los sprites del Goblin
        // usan 73 PPU y un fotograma de 38 px: su alto visible queda cerca de
        // 1.1 unidades. Normalizamos las hojas del jugador a esa misma altura
        // mundial para que las que miden 38–42 px no cambien de tamaño al
        // cambiar de dirección. Usar solo frameHeight hacía que el jugador
        // midiera dos losetas; multiplicarlo sin margen lo dejó más pequeño
        // visualmente que el Goblin. El filtrado Point conserva el pixel art.
        texture.filterMode = FilterMode.Point;
        Sprite[] frames = new Sprite[frameCount];
        float rootScale = Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.y));
        // SUBIO DE 1.1 A 1.3. El 1.1 salió de igualar la altura del Goblin, y
        // la cuenta estaba bien, pero en pantalla el mago quedó chico: es el
        // personaje que el jugador mira todo el tiempo y no tiene por qué
        // medir lo mismo que la tropa. No se toca nada más —ni el collider,
        // ni la sombra, ni el ancla de profundidad— porque todo eso cuelga de
        // la escala raíz, que sigue igual: lo único que cambia es a qué altura
        // mundial se normalizan las hojas.
        float pixelsPerUnit = frameHeight * rootScale / GoblinReferenceWorldHeight;
        // ============ EL PIVOTE NO VA AL CENTRO ============
        //
        // Reporte: "player sigue quedando descuadrado al caminar: llega unos
        // pixeles mas abajo de los limites de la cuadricula".
        //
        // Con el pivote al centro, el transform cae en el MEDIO del cuadro y
        // los pies quedan a 0.53 unidades por debajo — media celda es 0.50,
        // asi que el mago se hundia ~2 px de pantalla bajo la loseta. La
        // grilla estaba bien (los cuatro tilemaps comparten origen y ancla);
        // lo que estaba corrido era el dibujo contra su propio transform.
        //
        // Se baja el pivote para que el sprite suba: asi los pies apoyan
        // EXACTAMENTE en el borde de abajo de la celda que ocupa.
        float halfCellPixels = HalfCell * frameHeight / GoblinReferenceWorldHeight;
        float pivotY = 1f - (FeetRowFraction * frameHeight + 0.5f - halfCellPixels)
            / frameHeight;

        for (int i = 0; i < frameCount; i++)
        {
            frames[i] = Sprite.Create(texture,
                new Rect(i * frameWidth, 0, frameWidth, frameHeight),
                new Vector2(0.5f, pivotY), pixelsPerUnit, 0, SpriteMeshType.FullRect);
            if (frames[i] != null) frames[i].name = texture.name + "_Frame_" + i;
        }

        return frames;
    }

    private void ApplyHudPortrait()
    {
        if (idleSideFrames == null || idleSideFrames.Length == 0) return;
        GameObject portraitObject = GameObject.Find("PortraitImage");
        hudPortrait = portraitObject != null
            ? portraitObject.GetComponent<UnityEngine.UI.Image>()
            : null;
        if (hudPortrait == null) return;

        hudPortrait.sprite = idleSideFrames[0];
        hudPortraitFrameIndex = 0;
        hudPortraitFrameTimer = 0f;

        // ====================== MIRANDO A LA DERECHA ======================
        //
        // El contenedor `PortraitMask` TIENE la escala en x en -1. Yo habia
        // escrito que estaba en 1, y estaba mal: lo medi sobre el nodo
        // equivocado —la imagen en vez de su padre—. Por eso forzar el
        // positivo dejaba el retrato espejado igual: -1 por +1 sigue siendo
        // -1, y el mago seguia mirando a la izquierda.
        //
        // Fijar el signo a mano es volver a equivocarse la proxima vez que
        // alguien toque el contenedor o entre arte nuevo. Se calcula el
        // signo que deja la escala ACUMULADA positiva, o sea el retrato tal
        // como esta dibujado — y las hojas de esta skin miran a la derecha.
        float parentSign = 1f;
        for (Transform t = hudPortrait.rectTransform.parent; t != null; t = t.parent)
            if (t.localScale.x < 0f) parentSign = -parentSign;

        Vector3 portraitScale = hudPortrait.rectTransform.localScale;
        portraitScale.x = parentSign * Mathf.Abs(portraitScale.x);
        hudPortrait.rectTransform.localScale = portraitScale;

        // Y MAS CHICO. Eran 64 sobre un marco de ~88: el dibujo lo llenaba
        // casi entero y se leía como un sprite pegado encima del HUD en vez
        // de un retrato adentro de su marco. Con 44 queda la mitad del marco
        // y el borde vuelve a verse.
        hudPortrait.rectTransform.sizeDelta = new Vector2(44f, 44f);

        // Y UNOS PIXELES MAS ARRIBA, a pedido: quedaba hundido contra el
        // resto del HUD. Se fija la altura en vez de sumarle, porque esto
        // puede correr mas de una vez y sumando se iria subiendo solo.
        //
        // EL TECHO NO ES LIBRE: `PortraitMask` es un Mask de verdad, asi que
        // RECORTA a sus hijos. Desde la posicion vieja (-12) hay 27 px hasta
        // el borde de arriba; pasados esos, al mago le corta el sombrero en
        // seco. Por eso se sube a 0 y no mas: levanta la cabeza y deja 15 px
        // de aire. Para que asome POR FUERA del marco habria que sacar la
        // imagen de `PortraitMask` y ponerla despues de `PortraitFrame`,
        // que hoy se dibuja encima.
        Vector2 portraitPos = hudPortrait.rectTransform.anchoredPosition;
        portraitPos.y = 0f;
        hudPortrait.rectTransform.anchoredPosition = portraitPos;
    }

    private void TickHudPortrait()
    {
        if (hudPortrait == null || idleSideFrames == null || idleSideFrames.Length == 0)
            return;

        hudPortraitFrameTimer += Time.deltaTime;
        float frameDuration = Mathf.Max(0.01f, idleFrameDuration);
        while (hudPortraitFrameTimer >= frameDuration)
        {
            hudPortraitFrameTimer -= frameDuration;
            hudPortraitFrameIndex = (hudPortraitFrameIndex + 1) % idleSideFrames.Length;
        }

        hudPortrait.sprite = idleSideFrames[hudPortraitFrameIndex];
    }

    private void OnDestroy()
    {
        DestroyFrames(walkDownFrames);
        DestroyFrames(walkUpFrames);
        DestroyFrames(walkSideFrames);
        DestroyFrames(idleDownFrames);
        DestroyFrames(idleUpFrames);
        DestroyFrames(idleSideFrames);
    }

    private static void DestroyFrames(Sprite[] frames)
    {
        if (frames == null) return;
        for (int i = 0; i < frames.Length; i++)
        {
            if (frames[i] != null) Destroy(frames[i]);
        }
    }
}
