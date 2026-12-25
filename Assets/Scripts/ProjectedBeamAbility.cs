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

    /// <summary>Cuanto pega cada golpe al empezar. Con 10, un goblin de 20
    /// cae en dos segundos de rayo.</summary>
    public const int BaseDamagePerTick = 10;

    /// <summary>Y cuanto suma cada nivel. Al quinto son 20: un goblin comun
    /// de un solo golpe.</summary>
    public const int DamagePerLevel = 2;

    /// <summary>Lo que cobra un jefe, en fraccion.
    ///
    /// EXISTE PARA QUE NO SE LO COMA EN UNA PASADA. Sin esto, al nivel maximo
    /// el rayo le haria 20 por segundo y lo bajaria en 12 segundos — menos de
    /// la mitad de la cancion. Con 0.35 necesita 35 golpes, o sea MAS de una
    /// invocacion entera, y al nivel 0 necesita 69: dos invocaciones y media.
    /// Sigue siendo la mejor herramienta que hay contra el jefe, pero no lo
    /// resuelve sola.</summary>
    public const float BossDamageFactor = 0.35f;

    /// <summary>Cada cuanto cobra. El pedido dice "cada segundo".</summary>
    public const float TickSeconds = 1f;

    /// <summary>Enfriamiento al empezar y al nivel maximo. Muy alto a
    /// proposito: con la cancion durando medio minuto, tres minutos de espera
    /// dejan el rayo encendido el 15% del tiempo, y dos minutos el 21%.</summary>
    public const float BaseCooldown = 180f;
    public const float MaxLevelCooldown = 120f;

    // ====================== LA FORMA DEL RAYO ======================

    /// <summary>Ancho, en unidades de mundo. Una celda del piso justa: la
    /// rejilla de la escena es de 1 x 1 (ver el `Grid` de `SampleScene`), y el
    /// pedido pide "del ancho de 1 cuadricula".</summary>
    public const float BeamWidth = 1f;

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

    private static ProjectedBeamAbility instance;

    private PlayerAttack attack;
    private AudioClip song;
    private float cooldownRemaining;
    private float castRemaining;
    private float tickRemaining;
    private float particleDebt;
    private GameObject hudRow;
    private Image cooldownFill;
    private bool hudBuilt;

    private static readonly Collider2D[] Hits = new Collider2D[64];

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
        if (cooldownFill != null) cooldownFill.fillAmount = CooldownFraction;

        if (castRemaining > 0f)
        {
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
        tickRemaining = 0f;
        particleDebt = 0f;
        cooldownRemaining = Cooldown;

        PlayerHeadphoneMusic.TryBeginTrappedCatSong(song);
    }

    private void Advance(float dt)
    {
        castRemaining -= dt;

        Vector2 origin = transform.position;
        Vector2 direction = AimDirection();
        float length = BeamLength();

        PaintBeam(origin, direction, length, dt);

        tickRemaining -= dt;
        if (tickRemaining <= 0f)
        {
            tickRemaining += TickSeconds;
            Burn(origin, direction, length);
        }

        if (castRemaining > 0f) return;

        castRemaining = 0f;

        // Se vuelve con el mismo fade con el que se fue: el pedido pide que el
        // cambio no sea brusco en ninguna de las dos puntas.
        PlayerHeadphoneMusic.EndTrappedCatSong(1f);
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
        float life = length / MuzzleSpeed;

        for (int i = 0; i < count; i++)
        {
            // Nacen repartidas en la boca, no todas en el mismo punto: un
            // punto solo se ve como una fuente de chispas.
            float side = Random.Range(-0.5f, 0.5f) * BeamWidth;
            Vector2 at = origin + across * side + direction * Random.Range(0f, 0.4f);

            // Y cada una se abre un poco al salir, que es lo que convierte la
            // linea en una lengua.
            Vector2 velocity = direction * MuzzleSpeed * Random.Range(0.85f, 1.15f)
                + across * (side * SpreadSpeed);

            // Tres tonos segun donde nacio: el blanco del nucleo, el rojo del
            // cuerpo y la brasa del borde. El centro solo cerca del eje, que
            // es lo que hace que se lea como un rayo y no como humo rojo.
            float edge = Mathf.Abs(side) * 2f;
            Color tint = edge < 0.3f ? CoreColor : (edge < 0.75f ? BeamColor : EmberColor);

            ArrowFx.Trail(at, tint, ParticleSize * Random.Range(0.75f, 1.35f),
                life * Random.Range(0.8f, 1f), velocity, ParticleSortingOrder);
        }
    }

    /// <summary>Cobra el golpe del segundo a todo lo que este adentro del
    /// rectangulo del rayo.</summary>
    private void Burn(Vector2 origin, Vector2 direction, float length)
    {
        Vector2 center = origin + direction * (length * 0.5f);
        Vector2 size = new Vector2(length, BeamWidth);
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        int found = Physics2D.OverlapBoxNonAlloc(center, size, angle, Hits);
        int damage = DamageFor(Level);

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
