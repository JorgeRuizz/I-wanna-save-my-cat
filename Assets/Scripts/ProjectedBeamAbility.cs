using UnityEngine;
using UnityEngine.UI;

/// <summary>Proyectada: un rayo rojo continuo que sale del mago y no para
/// hasta que termina la canción.
///
/// ====================== QUE SE PIDIO ======================
///
/// "Nueva habilidad con cooldown muy alto pero muy poderosa (...) debe durar
/// lo mismo que el audio ayuda.mp3 (...) un rayo laser rojo desde player y
/// bien grande como del ancho de 1 cuadricula del piso, continuo como si
/// fuera un lanzallamas (...) que siempre alcance hasta saliendose de la view
/// y atravesando paredes u objetos incluso (y en el caso de las cajas de loot
/// aplicarles el daño tambien) y el daño sera continuo, lo hace cada segundo
/// (...) el laser debe hacerse con puras particulas (...) poderosa pero
/// tampoco tanto que pueda matar bosses rapido".
///
/// ====================== LA DURACION ES LA CANCION, NO UN NUMERO ======================
///
/// No hay una constante de duracion: el rayo dura `clip.length`. Si mañana se
/// cambia el mp3 por uno mas largo, el rayo lo acompaña solo. Un numero
/// escrito a mano al lado de un audio es la clase de pareja que se desfasa en
/// cuanto alguien toca uno de los dos — y aca el desfase se VE: o el rayo se
/// apaga con la cancion sonando, o la cancion sigue con el rayo apagado.
///
/// ====================== EL WALKIE SE APAGA SOLO, Y NO SE PUEDE PRENDER ======================
///
/// Pedido: "se pausa sin poder quitarsela el walkietalkie con fade a lo que en
/// el momento se reproducia, y se inicia ayuda.mp3 (sin el walkie pero si con
/// fade para que no sea tan brusco el cambio)".
///
/// Eso ya existe y no hubo que escribirlo: es el canal de la cancion del Gato
/// atrapado (`PlayerHeadphoneMusic.TryBeginTrappedCatSong`). Marca en que
/// segundo iba la radio, la frena ahi, cruza con fade a la cancion nueva, y al
/// terminar vuelve con fade al mismo segundo. Y mientras ese canal esta
/// activo, los tres controles del aparato —elegir pista, pasar de pista y
/// play/pausa— se van sin hacer nada: el "sin poder quitarsela" sale gratis.
///
/// ====================== POR QUE ATRAVIESA PAREDES ======================
///
/// El daño se cobra con una CAJA (`OverlapBox`) y no con un rayo trazado. Un
/// trazo se detiene en lo primero que toca, que es justo lo que el pedido no
/// quiere; la caja pregunta "quien esta adentro de este rectangulo" y las
/// paredes no estan en esa pregunta. De paso, cualquier cosa con `Health` que
/// caiga adentro cobra —incluidas las cajas de loot— sin un caso aparte.
public class ProjectedBeamAbility : MonoBehaviour
{
    [Header("Activación")]
    [Tooltip("Z. Sigue la fila de abajo del teclado que ya usan las otras activables: X es la Sombra, C el Cetro y V la Varita.")]
    [SerializeField] private KeyCode activationKey = KeyCode.Z;

    // ====================== LOS NUMEROS, BARRIDOS NO ELEGIDOS ======================
    //
    // Ver `Tools/sim_rayo_proyectada.py`. Las condiciones que se le pidieron:
    // un goblin comun (20 de vida) tiene que caer rapido desde el nivel 0, al
    // nivel maximo tiene que caer de UN golpe, y el jefe —un goblin con diez
    // veces la vida, 240— NO puede morir dentro de una sola invocacion ni
    // siquiera al maximo, pero tampoco debe ser inmune.

    /// <summary>Cuanto pega cada golpe al empezar.
    ///
    /// ====================== LOS GOLPES SON CINCO VECES MAS SEGUIDOS ======================
    ///
    /// Antes cobraba 10 una vez por segundo. Ahora cobra 5 cada 0.2 s, o sea
    /// 25 por segundo contra los 10 de antes: el pedido es "reduce mucho el
    /// intervalo entre golpes y aumenta el dano efectivo por segundo", y son
    /// las dos cosas a la vez.
    ///
    /// Un golpe por segundo tambien se SENTIA mal: el chorro se veia continuo
    /// y el dano llegaba a tirones, con enemigos que entraban y salian del
    /// abanico sin cobrar nada porque justo no les toco el segundo.</summary>
    public const int BaseDamagePerTick = 5;

    /// <summary>Y cuanto suma cada nivel. Al quinto son 10 por golpe, o sea
    /// 50 por segundo: un goblin comun (20 de vida) en menos de medio
    /// segundo.</summary>
    public const int DamagePerLevel = 1;

    /// <summary>Lo que cobra un jefe, en fraccion.
    ///
    /// EXISTE PARA QUE NO SE LO COMA EN UNA PASADA.
    ///
    /// ====================== POR QUE BAJO DE 0.35 A 0.12 ======================
    ///
    /// Porque es un factor POR GOLPE y los golpes pasaron a ser cinco veces
    /// mas seguidos. Dejandolo en 0.35, el jefe pasaba de cobrar 7 por segundo
    /// a cobrar 35, y los 240 de vida se le iban en siete segundos: un cuarto
    /// de la cancion. El rayo pasaba de "la mejor herramienta contra el jefe"
    /// a "el jefe ya no existe".
    ///
    /// Con 0.12 el jefe vuelve a cobrar 6 por segundo al nivel maximo — un
    /// poco menos que los 7 de antes— asi que necesita 40 segundos de rayo y
    /// la cancion dura unos 30: no muere dentro de una sola invocacion, que es
    /// justo lo que esta constante vino a garantizar. Lo que subio de verdad
    /// es el dano a todo lo demas.</summary>
    public const float BossDamageFactor = 0.12f;

    /// <summary>Cada cuanto cobra, por enemigo.
    ///
    /// El pedido pide "un intervalo de 0,15 a 0,25 segundos de juego por
    /// enemigo"; 0.2 es el medio. ES TIEMPO DE JUEGO (`Time.deltaTime`), no de
    /// pared: con el mundo en camara lenta por un minijuego, el rayo cobra
    /// tambien mas lento, igual que todo lo demas.</summary>
    public const float TickSeconds = 0.2f;

    /// <summary>Enfriamiento al empezar y al nivel maximo. Muy alto a
    /// proposito: con la cancion durando medio minuto, tres minutos de espera
    /// dejan el rayo encendido el 15% del tiempo, y dos minutos el 21%.</summary>
    public const float BaseCooldown = 180f;
    public const float MaxLevelCooldown = 120f;

    // ====================== LA FORMA DEL RAYO ======================

    /// <summary>Lo que abre el abanico, en grados de punta a punta.
    ///
    /// ====================== DE RAYO RECTO A V ======================
    ///
    /// Era un rectangulo de una celda de ancho (`BeamWidth`). Ahora es una V
    /// con el jugador en el vertice: 40 grados de apertura, o sea 20 para cada
    /// lado del eje de puntería. A la distancia a la que termina (unas 12
    /// celdas) la boca mide mas de ocho celdas, asi que barre media pantalla.
    ///
    /// ES EL MISMO NUMERO PARA LO QUE SE VE Y PARA LO QUE DUELE, y eso es
    /// medio arreglo de por si: con dos aperturas distintas el jugador aprende
    /// una —la que ve— y el juego usa la otra.</summary>
    public const float FanDegrees = 40f;

    /// <summary>La boca de la V no es un punto: las particulas nacen
    /// repartidas en este ancho para que el vertice no se vea como una fuente
    /// de chispas.</summary>
    public const float MuzzleWidth = 0.5f;

    /// <summary>Largo de respaldo, por si no hubiera camara a la que
    /// preguntarle. Mas que la diagonal de la pantalla.</summary>
    private const float FallbackLength = 24f;

    /// <summary>Cuanto se pasa del borde de la pantalla. El pedido quiere que
    /// "siempre alcance hasta saliendose de la view": se mide la media
    /// diagonal de la camara y se le suma esto, asi el final del rayo nunca
    /// se ve aunque el jugador este pegado a una esquina.</summary>
    private const float OverreachUnits = 3f;

    /// <summary>Por encima del dagazo (10) y del suelo: el rayo tapa lo que
    /// atraviesa, que es lo que hace que se lea como algo que pasa POR ENCIMA
    /// de la escena y no entre sus pedazos.</summary>
    private const int ParticleSortingOrder = 14;

    // ====================== EL CHORRO SALE DE LA BOCA Y VIAJA ======================
    //
    // La primera version sembraba particulas quietas a lo largo del rayo. Se
    // veia como una fila de chispas apagandose, no como algo que SALE del
    // mago: lo que da la sensacion de lanzallamas es que cada cuadradito
    // recorra el camino.
    //
    // Asi que nacen todas en la boca y vuelan hacia adelante. Eso ademas
    // cuesta menos: con las quietas hacia falta sembrar todo el largo cada
    // cuadro para que no quedaran huecos, y aca la misma cantidad alcanza
    // porque cada una va dibujando su propio tramo.
    //
    // LA VIDA SALE DEL LARGO Y LA VELOCIDAD, no es un numero aparte: cada
    // particula vive exactamente lo que tarda en llegar a la punta, asi que
    // el chorro termina donde termina el daño y no un metro antes o despues.
    private const int ParticlesPerSecond = 170;
    private const float MuzzleSpeed = 38f;

    /// <summary>Grandes, como se pidio: "particulas cuadradas grandes
    /// lanzandose a chorros".</summary>
    private const float ParticleSize = 0.38f;

    /// <summary>Cuanto se abre el chorro, en unidades por segundo de lado.
    /// Poco: un rayo que se abre mucho deja de leerse como rayo.</summary>
    private const float SpreadSpeed = 1.6f;

    /// <summary>El rojo de la referencia: encendido, no sangre.</summary>
    private static readonly Color CoreColor = new Color(1f, 0.93f, 0.82f);
    private static readonly Color BeamColor = new Color(1f, 0.16f, 0.09f);
    private static readonly Color EmberColor = new Color(1f, 0.52f, 0.12f);

    // ====================== EL CHORRO EMPUJA PARA ATRAS ======================
    //
    // Pedido: "mientras el chorro este activo, el jugador debe recibir un
    // empuje lento y continuo en direccion contraria al disparo (...) impide
    // avanzar hacia delante incluso si el jugador mantiene pulsada esa
    // direccion (...) permite desplazarse lateralmente".
    //
    // ESTO NO USA `ApplyKnockback`, y es a proposito. El empujon del proyecto
    // tiene PRIORIDAD sobre el movimiento normal: mientras dura, el jugador no
    // maneja nada (ver `PlayerController.FixedUpdate`, donde la rama del
    // knockback escribe la velocidad y se va). Llamandolo cada cuadro, el mago
    // quedaria arrastrado sin control lateral — que es lo contrario de lo que
    // se pide, porque el control lateral es lo que le deja esquivar el hueco al
    // que el retroceso lo esta llevando.
    //
    // Asi que el retroceso es una DERIVA que se suma al caminar normal, y vive
    // en `PlayerController` junto al resto del movimiento. Aca solo se publica
    // lo que esa deriva necesita saber: si hay chorro y hacia donde apunta.

    /// <summary>Celdas por segundo que empuja hacia atras. Un tercio de la
    /// velocidad del jugador (5), asi que caminar de costado sigue ganandole
    /// de lejos: el retroceso arrastra, no secuestra.</summary>
    public const float RecoilSpeed = 1.8f;

    /// <summary>Hacia donde apunta el chorro AHORA, o cero si no hay chorro.
    /// Lo lee `PlayerController` para la deriva y para cortar el avance.</summary>
    public static Vector2 CastingAim => Casting ? instance.lastAim : Vector2.zero;

    private Vector2 lastAim = Vector2.down;

    private static ProjectedBeamAbility instance;

    private PlayerAttack attack;
    private AudioClip song;
    private float cooldownRemaining;
    private float castRemaining;
    private float particleDebt;
    private GameObject hudRow;
    private Image cooldownFill;
    private bool hudBuilt;

    private static readonly Collider2D[] Hits = new Collider2D[64];

    /// <summary>Cuando le toca el proximo golpe a cada enemigo. Se crea UNA
    /// vez y se vacia al empezar cada invocacion: nada se asigna por cuadro ni
    /// por particula.</summary>
    private readonly System.Collections.Generic.Dictionary<Health, float> nextHitAt =
        new System.Collections.Generic.Dictionary<Health, float>(32);

    /// <summary>Si el rayo esta encendido ahora mismo.</summary>
    public static bool Casting => instance != null && instance.castRemaining > 0f;

    public static int Level => AbilityUpgradeRegistry.GetLevel(SpecialAbilityType.Proyectada);

    public static int DamageFor(int level)
    {
        int steps = Mathf.Clamp(level, 0, AbilityUpgradeRegistry.MaxLevel);

        return BaseDamagePerTick + steps * DamagePerLevel;
    }

    public static float CooldownFor(int level)
    {
        float t = Mathf.Clamp01(level / (float)AbilityUpgradeRegistry.MaxLevel);

        return Mathf.Lerp(BaseCooldown, MaxLevelCooldown, t);
    }

    public float Cooldown => CooldownFor(Level);

    public bool IsReady => PlayerProgress.ProjectedBeamUnlocked && cooldownRemaining <= 0f;

    /// <summary>Lo que el HUD dibuja: 1 cuando ya se puede, 0 recien usada.
    /// Es la convencion de todas las demas filas y la que lee el brillo.
    ///
    /// MIENTRAS EL CHORRO ESTA ENCENDIDO TAMBIEN DA 0, sin ningun caso
    /// especial: el enfriamiento arranca al activar, asi que durante la
    /// invocacion ya esta al maximo. El icono no se anuncia como disponible
    /// mientras la habilidad esta corriendo, que es lo pedido.</summary>
    public float ReadyFraction => 1f - CooldownFraction;

    public float CooldownFraction
    {
        get
        {
            float total = Cooldown;

            return total > 0f ? Mathf.Clamp01(cooldownRemaining / total) : 0f;
        }
    }

    public static void Ensure(GameObject player)
    {
        if (player == null || player.GetComponent<ProjectedBeamAbility>() != null) return;

        player.AddComponent<ProjectedBeamAbility>();
    }

    private void Awake()
    {
        instance = this;
        attack = GetComponent<PlayerAttack>();
        song = Resources.Load<AudioClip>("ayuda");
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // ====================== REGALADA PARA PROBARLA ======================
    //
    // Pedido: "ademas para probar quiero que esa habilidad me aparezca por
    // default al empezar el nivel 1; no tutorial".
    //
    // ES TEMPORAL Y SE APAGA CON UNA LINEA: poner esto en false la devuelve a
    // aparecer solo donde aparecen las demas —cofres, minijuegos, loot—, que
    // es como ya esta conectada. Queda aca arriba y no escondida adentro de un
    // metodo para que se encuentre el dia que haya que sacarla.
    private const bool UnlockedForTesting = true;

    private void Update()
    {
        if (UnlockedForTesting && !TutorialLevel.IsActive)
            PlayerProgress.ProjectedBeamUnlocked = true;

        if (cooldownRemaining > 0f) cooldownRemaining -= Time.deltaTime;

        if (!hudBuilt) BuildHudButton();
        if (hudRow != null) hudRow.SetActive(PlayerProgress.ProjectedBeamUnlocked);
        // ====================== EL RELLENO VA AL REVES ======================
        //
        // Acá se escribia `CooldownFraction` crudo, que vale 1 RECIEN USADA y
        // 0 cuando ya se puede. Y `AbilitiesHudIconStyler.UpdateGlows` lee
        // justo lo contrario: `fillAmount >= 0.999f` significa LISTA.
        //
        // O sea que el icono brillaba, latia y soltaba chispas durante los tres
        // minutos de espera, y se apagaba en el momento exacto en que la
        // habilidad volvia a estar disponible. Es el defecto reportado ("el
        // icono debe destacar cuando realmente se pueda volver a usar").
        //
        // El resto de las habilidades ya escribia `1 - fraccion` (ver
        // `DashAbility`, `HealingWandAbility`, `IceBlizzardAbility`); esta era
        // la unica que no.
        if (cooldownFill != null) cooldownFill.fillAmount = ReadyFraction;

        if (castRemaining > 0f)
        {
            // ====================== MORIRSE APAGA EL CHORRO ======================
            //
            // Pedido: "si el jugador muere durante la habilidad, corta de
            // inmediato el chorro, el dano, el retroceso y su cancion".
            //
            // Se mira la vida y no un evento porque este `Update` ya corre
            // cada cuadro y la vida es la verdad: `PlayerDeathHandler` apaga
            // componentes en un orden que no controlamos, y un evento perdido
            // dejaria el rayo encendido sobre un cadaver. `Cancel` ademas es
            // idempotente, asi que que lo llamen los dos no molesta.
            Health own = GetComponent<Health>();
            if (own != null && own.CurrentHealth <= 0)
            {
                Cancel();
                return;
            }

            Advance(Time.deltaTime);
            return;
        }

        if (PlayerInputLock.Allows && Input.GetKeyDown(activationKey)) TryActivate();
    }

    /// <summary>La llama la tecla y tambien el icono del HUD, para que los dos
    /// caminos pasen por las mismas condiciones.</summary>
    public void TryActivate()
    {
        if (!PlayerProgress.ProjectedBeamUnlocked) return;
        if (cooldownRemaining > 0f || castRemaining > 0f) return;
        if (!ScreenBannerFactory.IsLivePlay || !PlayerInputLock.Allows) return;
        if (song == null) return;

        Health own = GetComponent<Health>();
        if (own != null && own.CurrentHealth <= 0) return;

        // LA DURACION SALE DE LA CANCION. Ver el comentario de la clase.
        castRemaining = song.length;
        particleDebt = 0f;
        nextHitAt.Clear();
        lastAim = AimDirection();

        // EL ENFRIAMIENTO EMPIEZA AL ACTIVAR, no al terminar. Importa para la
        // muerte: lo que el jugador gasto al apretar fue la invocacion entera,
        // asi que morirse a la mitad no le devuelve nada ni le cobra de mas —
        // `Cancel` deja correr lo que quedaba. Ver `Cancel`.
        cooldownRemaining = Cooldown;

        PlayerHeadphoneMusic.TryBeginTrappedCatSong(song);
    }

    private void Advance(float dt)
    {
        castRemaining -= dt;

        Vector2 origin = transform.position;
        Vector2 direction = AimDirection();
        float length = BeamLength();

        // LA V ACOMPANIA AL JUGADOR porque el origen y la direccion se vuelven
        // a leer cada cuadro: si camina, el vertice camina con el; si gira la
        // mira, la V gira. No hay nada que mover — no existe un objeto "rayo".
        lastAim = direction;

        PaintBeam(origin, direction, length, dt);
        Burn(origin, direction, length);

        if (castRemaining > 0f) return;

        Finish(1f);
    }

    /// <summary>Apaga el chorro YA: sin dano, sin particulas nuevas, sin
    /// retroceso y sin cancion. Idempotente.
    ///
    /// EL ENFRIAMIENTO NO SE TOCA. Ya arranco al activar (ver `TryActivate`) y
    /// sigue corriendo solo: morirse a la mitad no lo reinicia ni lo borra, y
    /// reaparecer tampoco — el jugador vuelve con el tiempo que le quedaba,
    /// que es lo que el pedido pide ("si ya empezo al activar la habilidad,
    /// conserva el tiempo pendiente").</summary>
    public void Cancel()
    {
        if (castRemaining <= 0f) return;

        Finish(0.25f);
    }

    private void Finish(float fadeSeconds)
    {
        castRemaining = 0f;
        particleDebt = 0f;
        nextHitAt.Clear();

        // Se vuelve con el mismo fade con el que se fue: el pedido pide que el
        // cambio no sea brusco en ninguna de las dos puntas. Al morir el fade
        // es mas corto — lo que sigue es la musica de la muerte, y dos
        // canciones encimadas un segundo entero se pelean.
        PlayerHeadphoneMusic.EndTrappedCatSong(fadeSeconds);
    }

    /// <summary>Para que la muerte lo corte desde afuera sin tener la
    /// instancia en la mano.</summary>
    public static void CancelForDeath()
    {
        if (instance != null) instance.Cancel();
    }

    /// <summary>Hacia donde apunta. Es la MISMA mira del arco
    /// (`PlayerAttack.AimDirection`), no una propia: el jugador ya aprendio a
    /// apuntar con ella, y dos formas de apuntar en el mismo personaje se
    /// sienten como dos personajes.</summary>
    private Vector2 AimDirection()
    {
        if (attack != null)
        {
            Vector2 aim = attack.AimDirection;
            if (aim.sqrMagnitude > 0.0001f) return aim.normalized;
        }

        PlayerController controller = GetComponent<PlayerController>();
        if (controller != null && controller.FacingDirection.sqrMagnitude > 0.0001f)
            return controller.FacingDirection.normalized;

        return Vector2.down;
    }

    /// <summary>Largo suficiente para salirse de la pantalla desde donde sea.
    ///
    /// Se le pregunta a la camara en vez de escribir un numero: media diagonal
    /// de lo que se ve, mas un margen. Con un numero fijo, cambiar el zoom
    /// dejaria el rayo cortado en el aire.</summary>
    private static float BeamLength()
    {
        Camera camera = Camera.main;
        if (camera == null || !camera.orthographic) return FallbackLength;

        float half = camera.orthographicSize;
        float diagonal = Mathf.Sqrt(half * half + half * camera.aspect * (half * camera.aspect));

        return diagonal + OverreachUnits;
    }

    /// <summary>El rayo es PURA PARTICULA, como se pidio. No hay sprite ni
    /// linea debajo: lo que se ve son cuadraditos saliendo a chorros desde el
    /// mago y apagandose por el camino.
    ///
    /// SE EMITE POR LARGO Y POR TIEMPO, no una cantidad fija por cuadro: asi
    /// el chorro se ve igual de denso con el juego a 30 que a 144, y un rayo
    /// mas largo tiene mas particulas en vez de las mismas mas separadas.
    ///
    /// Y LLEVA DEUDA (`particleDebt`): a 60 cuadros por segundo toca menos de
    /// una particula por cuadro en los tramos finos, y redondeando hacia abajo
    /// cada cuadro no saldria ninguna nunca.</summary>
    private void PaintBeam(Vector2 origin, Vector2 direction, float length, float dt)
    {
        particleDebt += ParticlesPerSecond * dt;

        int count = Mathf.FloorToInt(particleDebt);
        if (count <= 0) return;

        particleDebt -= count;

        Vector2 across = new Vector2(-direction.y, direction.x);
        float half = FanDegrees * 0.5f;
        float life = length / MuzzleSpeed;

        for (int i = 0; i < count; i++)
        {
            // ====================== CADA UNA ELIGE SU RAYO DE LA V ======================
            //
            // El angulo se sortea parejo entre los dos bordes, asi que las
            // particulas salen en abanico y, como cada una recorre su propio
            // rayo, al cabo de unos cuadros el interior entero esta lleno —
            // del eje a los bordes— sin tener que sembrar la superficie.
            //
            // Es la misma cuenta que usa el dano (ver `Burn`): mismo vertice,
            // mismo eje, misma apertura, mismo alcance. Lo que se ve ES lo que
            // duele.
            float angle = Random.Range(-half, half);
            Vector2 ray = Rotate(direction, angle);

            // Repartidas en la boca, no todas en el mismo punto.
            float side = Random.Range(-0.5f, 0.5f) * MuzzleWidth;
            Vector2 at = origin + across * side + ray * Random.Range(0f, 0.35f);

            Vector2 velocity = ray * MuzzleSpeed * Random.Range(0.85f, 1.15f);

            // Tres tonos segun que tan al borde de la V salio: el blanco del
            // nucleo sobre el eje, el rojo del cuerpo, y la brasa en los
            // bordes. Es lo que le da volumen al abanico en vez de dejarlo
            // como una mancha roja pareja.
            float edge = half > 0.01f ? Mathf.Abs(angle) / half : 0f;
            Color tint = edge < 0.3f ? CoreColor : (edge < 0.72f ? BeamColor : EmberColor);

            ArrowFx.Trail(at, tint, ParticleSize * Random.Range(0.75f, 1.35f),
                life * Random.Range(0.8f, 1f), velocity, ParticleSortingOrder);
        }
    }

    /// <summary>Gira un vector unos grados. Sin `Quaternion`: esto corre
    /// cientos de veces por segundo y un Quaternion por particula seria
    /// basura que el recolector tiene que juntar.</summary>
    private static Vector2 Rotate(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);

        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }

    /// <summary>Cobra a todo lo que este adentro de la V.
    ///
    /// ====================== UN GOLPE POR ENEMIGO POR INTERVALO ======================
    ///
    /// Y NO UN RELOJ SOLO PARA TODOS, que es lo que habia. Con un reloj
    /// global, un enemigo que entraba al abanico justo despues del golpe
    /// esperaba el intervalo entero, y uno que entraba justo antes cobraba dos
    /// veces seguidas. Con el reloj POR ENEMIGO cada uno cobra a su propio
    /// ritmo desde que entra, que es lo que el pedido pide.
    ///
    /// Es tambien lo que garantiza "un solo golpe por intervalo aunque tenga
    /// varios colliders": la llave del diccionario es el `Health`, o sea el
    /// bicho, no la pieza que el `Overlap` encontro.
    ///
    /// EL CIRCULO Y DESPUES EL ANGULO. `OverlapCircle` con el alcance como
    /// radio trae de mas —todo el disco, no la porcion— y el filtro de angulo
    /// recorta la V exacta. No hay un `OverlapWedge` en Unity, y probar el
    /// angulo es una resta y una comparacion por candidato.</summary>
    private void Burn(Vector2 origin, Vector2 direction, float length)
    {
        int found = Physics2D.OverlapCircleNonAlloc(origin, length, Hits);
        int damage = DamageFor(Level);
        float half = FanDegrees * 0.5f;
        float now = Time.time;

        for (int i = 0; i < found; i++)
        {
            // `GetHealthIncludingCrates` Y NO `GetHealth`: el segundo contesta
            // "esto es un enemigo valido" y lo usan tambien los que ELIGEN
            // blanco, asi que las cajas no estan ahi a proposito. El pedido
            // pide que el rayo "en el caso de las cajas de loot aplicarles el
            // daño tambien", y esta es justo la pregunta de "golpe de area
            // que ademas revienta lo que haya en el medio".
            Health health = EnemyTargeting.GetHealthIncludingCrates(Hits[i]);
            if (health == null || health.CurrentHealth <= 0) continue;
            if (health.gameObject == gameObject) continue;

            // ¿Esta adentro de la V? El vertice es el jugador y el eje es la
            // mira: cualquier cosa a mas de medio abanico de ese eje queda
            // afuera, aunque el circulo la haya traido.
            Vector2 toTarget = (Vector2)health.transform.position - origin;
            if (toTarget.sqrMagnitude < 0.0001f) continue;
            if (Vector2.Angle(direction, toTarget) > half) continue;

            // Su propio reloj. `Time.time` es tiempo de JUEGO, asi que el
            // intervalo se estira solo con el mundo en camara lenta y no
            // depende de los cuadros por segundo.
            float next;
            bool known = nextHitAt.TryGetValue(health, out next);
            if (known && now < next) continue;

            // ====================== EL HORARIO SE SUMA, NO SE REINICIA ======================
            //
            // `now + TickSeconds` parece lo mismo y no lo es: el golpe nunca
            // cae en el instante exacto, cae en el primer cuadro DESPUES, y
            // partir de ahi arrastra ese atraso al siguiente. A 30 cuadros por
            // segundo el atraso es de hasta 33 ms por golpe, o sea un 8% menos
            // de golpes que a 144 — el dano del rayo dependeria de la maquina.
            //
            // Sumando sobre el horario anterior, los golpes caen en una
            // grilla fija (0.0, 0.2, 0.4...) y los cuadros solo deciden en
            // cual se cobra, no cuantos hay.
            //
            // El `Max` corta el otro extremo: un enemigo que salio del abanico
            // y volvio diez segundos despues tiene su horario en el pasado
            // remoto, y sin esto cobraria cincuenta golpes seguidos para
            // ponerse al dia.
            nextHitAt[health] = known
                ? Mathf.Max(now, next + TickSeconds)
                : now + TickSeconds;

            // EL JEFE COBRA MENOS, y se reconoce igual que en el Vortice de la
            // flecha: por `LastStandBossIdentity` o por ser el objetivo del
            // punto de aparicion. Que las dos cosas usen la misma pregunta es
            // lo que evita que mañana una diga jefe y la otra no.
            bool boss = health.GetComponentInParent<LastStandBossIdentity>() != null
                || health.GetComponentInParent<SpawnPointObjective>() != null;

            int dealt = boss
                ? Mathf.Max(1, Mathf.RoundToInt(damage * BossDamageFactor))
                : damage;

            health.TakeDamage(dealt, health.transform.position, "Proyectada",
                playHitSound: false);
        }
    }

    private void BuildHudButton()
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return;

        Transform row = canvas.transform.Find(AbilitiesHudIconStyler.ProyectadaRowName);
        if (row == null) return;

        hudBuilt = true;
        hudRow = row.gameObject;

        foreach (Image candidate in row.GetComponentsInChildren<Image>(true))
        {
            if (candidate.type != Image.Type.Filled) continue;

            cooldownFill = candidate;
            break;
        }

        Button existing = row.GetComponent<Button>();
        Button button = existing != null ? existing : row.gameObject.AddComponent<Button>();

        button.onClick.RemoveListener(TryActivate);
        button.onClick.AddListener(TryActivate);

        if (row.GetComponent<ClickableAbilityRow>() == null)
        {
            row.gameObject.AddComponent<ClickableAbilityRow>();
        }
    }
}
