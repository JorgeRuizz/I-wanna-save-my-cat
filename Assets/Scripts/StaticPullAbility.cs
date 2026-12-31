using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// LAZO ELÉCTRICO: una cuerda de electricidad mantiene a los Centros de
/// Energía cercanos atados al jugador. Mientras nadie los golpee, la cuerda
/// se acorta y los trae detrás; un dagazo los lanza sin soltarlos.
///
/// ====================== ERAN DOS HABILIDADES Y SE ESTORBABAN ======================
///
/// Energía Estática traía el Centro detrás del jugador. El YoYo Eléctrico
/// —una compra aparte, del Centro— le ponía una cuerda y lo disparaba de un
/// dagazo. Las dos tiraban del mismo objeto sin saber una de la otra, y la
/// segunda había que comprarla para que la primera se viera completa.
///
/// Fundidas, cada mitad explica a la otra: la cuerda es por qué el Centro te
/// sigue, y es también por qué no se va cuando lo lanzás. El reparto de
/// trabajo quedó así:
///
/// - ESTE archivo decide QUIÉNES están enlazados y hace el acercamiento, con
///   su pathfinding de siempre.
/// - `EnergyCenterEffects` dibuja la cuerda y maneja el impulso del dagazo,
///   los rebotes y el tope de cinco losas (ver `SetLassoed`).
///
/// El tope del YoYo pasó de ser "hasta dónde llega el tirón" a ser el LARGO
/// DE LA CUERDA: cinco losas de separación máxima, medidas contra el jugador
/// cuadro a cuadro, así que alejarse durante el tirón tampoco la estira.
///
/// QUE PROBLEMA RESUELVE. Mover un Centro era a dagazos: pegarle, mirar para
/// dónde salió, correr, pegarle otra vez. Funciona, pero convierte en una tarea
/// algo que el juego te pide hacer seguido —llevarlo a la puerta, traerlo donde
/// peleas— y una tarea repetida no se vuelve más interesante por repetirla. Esto
/// no la hace automática: la hace una DECISIÓN. Mientras la tienes encendida el
/// Centro te sigue, y mientras te sigue está fuera de su lugar.
///
/// SE PRENDE Y SE APAGA con N o desde el botón junto al retrato; no se dispara
/// ni se gasta. Y ese "cuándo" importa de verdad, porque un Centro que te sigue
/// es un Centro que ya no está donde lo dejaste defendiendo.
///
/// SE DETIENE SI TE ALEJAS DEMASIADO. No es una correa: es un campo. Salirte del
/// rango lo suelta donde quedó, y volver lo vuelve a enganchar. Eso es lo que
/// hace que se pueda usar para ACOMODAR un Centro —lo traes dos celdas, te
/// alejas, se queda— en vez de solo arrastrarlo a todos lados.
///
/// LA ATRACCIÓN FRENA A `stopDistance`, pero no bloquea al jugador. Esa
/// distancia solo evita que el seguimiento automático intente ocupar el mismo
/// punto que el jugador; el Centro no lo repele y el jugador puede pasar por
/// encima gracias a la profundidad normal del suelo.
///
/// VARIOS A LA VEZ SE EVITAN ENTRE ELLOS. Con la mejora, el rango alcanza para
/// enganchar más de uno, y dos Centros apuntando al mismo lugar terminarían
/// montados uno encima del otro. La fuerza de separación los abre en abanico
/// alrededor del jugador — es la misma idea que ya usan los enemigos para no
/// caminar fundidos (ver `GoblinAI.ApplySeparation`) y que las llaves para no
/// apilarse.
/// </summary>
[DisallowMultipleComponent]
public class StaticPullAbility : MonoBehaviour
{
    [Tooltip("Prende y apaga el Lazo Eléctrico. También se puede alternar desde el botón del HUD junto al retrato.")]
    [SerializeField] private KeyCode toggleKey = KeyCode.N;

    /// <summary>Hasta dónde llega el campo, por nivel de mejora.
    ///
    /// Sube bastante entre nivel y nivel a propósito: el rango es lo que decide
    /// CUANTOS Centros alcanza a enganchar, así que es la mitad visible de la
    /// mejora. Con el rango base alcanza uno cómodo; con el máximo, los de toda
    /// una sala.</summary>
    private static readonly float[] RangeByLevel = { 6.5f, 9f, 12f, 15f };

    /// <summary>Qué FRACCION de la velocidad del jugador alcanza el Centro,
    /// por nivel de mejora.
    ///
    /// ====================== ANTES ERA UN NUMERO ABSOLUTO ======================
    ///
    /// Eran celdas por segundo fijas (1.1 a 2.4), y por eso mejorar la
    /// velocidad del jugador EMPEORABA el Lazo: cuanto más rápido corría,
    /// más lo esperaba. El Centro no sabía nada de él.
    ///
    /// Ahora va atado a su velocidad real, así que la mejora del jugador
    /// arrastra al Centro con ella. Las fracciones suben de 0.55 a 0.92
    /// —nunca llegan a 1— porque esperar un poco ES la habilidad: si el
    /// Centro igualara al jugador, tenerla encendida dejaría de costar nada
    /// y el tope de cinco losas no tendría a qué oponerse. Lo que cambia con
    /// las mejoras es CUANTO se espera, no SI se espera.</summary>
    private static readonly float[] SpeedFractionByLevel = { 0.55f, 0.68f, 0.80f, 0.92f };

    /// <summary>Piso de velocidad, en celdas por segundo. Con el jugador
    /// quieto o muy lento la fracción daría casi cero y el Centro no
    /// terminaría de acomodarse nunca.</summary>
    private const float MinimumPullSpeed = 1.1f;

    /// <summary>Cuánta separación se exigen entre ellos cuando son
    /// varios.</summary>
    private const float MinSeparation = 2.3f;

    /// <summary>Cada cuánto se vuelve a buscar qué Centros hay.
    ///
    /// No cada cuadro: los Centros no aparecen ni desaparecen seguido, y
    /// `FindObjectsOfType` recorre la escena entera. El movimiento SI se
    /// recalcula todos los cuadros — lo que se cachea es la lista, no las
    /// posiciones.</summary>
    private const float RescanInterval = 1.5f;

    private static readonly List<EnergyCenterEffects> centers = new List<EnergyCenterEffects>();
    private static readonly List<EnergyCenterEffects> pulled = new List<EnergyCenterEffects>();

    private float rescanTimer;
    private Transform player;
    private PlayerController walker;

    /// <summary>Si el campo está encendido. Se recuerda entre partidas: es una
    /// preferencia de cómo jugar, no algo que haya que volver a decidir cada
    /// vez que se abre el juego.</summary>
    /// <summary>La PREFERENCIA del jugador: si prendió o apagó el Lazo.
    ///
    /// No es lo mismo que si está tirando ahora mismo — eso es `Active`.</summary>
    public static bool Enabled { get; private set; } = true;

    /// <summary>Cuántas cosas lo tienen suspendido ahora mismo.
    ///
    /// ====================== SUSPENDER NO ES APAGAR ======================
    ///
    /// Hay momentos guionados en los que el Lazo NO puede estar tirando: el
    /// tutorial necesita que el Centro se caiga al hueco que abre el
    /// meteorito, y con el Lazo puesto el Centro vuelve solo y el paso no
    /// termina nunca.
    ///
    /// Apagarlo con `Toggle` habría servido y habría estado mal por tres
    /// motivos, y los tres son visibles para el jugador: escribe la
    /// preferencia en `PlayerPrefs` (o sea que el Lazo quedaría apagado la
    /// próxima partida), saca el cartel de "LAZO ELÉCTRICO APAGADO" en medio
    /// de la escena, y si el paso se interrumpe queda apagado para siempre.
    ///
    /// Suspender no toca nada de eso: la preferencia queda intacta y al
    /// soltarla el Lazo vuelve exactamente a como estaba.
    ///
    /// ES UN CONTADOR Y NO UN BOOLEANO por el mismo motivo que
    /// `PlayerInputLock`: si dos cosas suspenden a la vez, la primera en
    /// soltar no puede devolverle el tirón a la otra.</summary>
    private static int suspensions;

    /// <summary>Si el Lazo está TIRANDO ahora mismo: lo tiene el jugador
    /// prendido y nada lo está suspendiendo.
    ///
    /// Es lo que pregunta todo lo que depende del comportamiento. Lo único
    /// que sigue mirando `Enabled` es el tilde del botón de interruptor, que
    /// habla de la preferencia y no de este instante.</summary>
    public static bool Active => Enabled && suspensions <= 0;

    /// <summary>Indica que este Centro está efectivamente dentro del campo
    /// del Lazo en este momento. No basta con que la habilidad esté
    /// desbloqueada: debe estar encendida y el Centro dentro de su rango.</summary>
    public static bool IsConnectedTo(EnergyCenterEffects center)
    {
        return center != null && center.IsAlive && Active && pulled.Contains(center);
    }

    /// <summary>Consulta la conexión capturada por el último ciclo del Lazo
    /// durante el callback de muerte. A diferencia de `IsConnectedTo`, no
    /// exige que el Centro siga vivo: `Health.OnDied` puede dispararse después
    /// de que su vida llegó a cero, pero antes de que `HandleDied` suelte la
    /// cuerda y limpie el estado. `pulled` conserva si el Lazo estaba activo y
    /// realmente lo tenía dentro de su campo justo antes de ese callback.</summary>
    public static bool WasConnectedAtDeath(EnergyCenterEffects center)
    {
        return center != null && Active && pulled.Contains(center);
    }

    /// <summary>Vuelca en `into` los Centros que el Lazo tiene agarrados
    /// ahora mismo.
    ///
    /// PASA CADA UNO POR `IsConnectedTo` en vez de copiar `pulled` tal cual,
    /// para que haya UNA sola definición de "conectado": si mañana conectar
    /// pide una condición más, se agrega en un lugar y esto la hereda.</summary>
    public static void CollectConnected(List<EnergyCenterEffects> into)
    {
        if (into == null) return;

        into.Clear();

        for (int i = 0; i < pulled.Count; i++)
        {
            if (IsConnectedTo(pulled[i])) into.Add(pulled[i]);
        }
    }

    /// <summary>Lo suspende hasta que alguien llame a `Resume`. Ver
    /// `suspensions`.</summary>
    public static void Suspend()
    {
        suspensions++;
    }

    public static void Resume()
    {
        if (suspensions > 0) suspensions--;
    }

    /// <summary>Lo suelta todo. La llama el arranque de partida: una
    /// suspensión que quedó colgada de una escena anterior dejaría el Lazo
    /// muerto sin que nada lo explique.</summary>
    public static void ClearSuspensions()
    {
        suspensions = 0;
    }

    private const string SavedKey = "LazoElectricoOn";

    /// <summary>La clave vieja, de cuando esto se llamaba Energía Estática.
    ///
    /// SE SIGUE LEYENDO a propósito: el pedido es que la habilidad arranque
    /// encendida, PERO que se respete un apagado que el jugador ya hubiera
    /// elegido. Si solo se estrenara la clave nueva, a todo el que la tenía
    /// apagada se le volvería a encender sola.</summary>
    private const string LegacySavedKey = "StaticPullOn";

    /// <summary>Se la agrega sola al jugador, igual que el Desvío y el Cetro
    /// (ver `PlayerController`).</summary>
    public static void Ensure(GameObject playerObject)
    {
        if (playerObject == null) return;
        if (playerObject.GetComponent<StaticPullAbility>() != null) return;

        playerObject.AddComponent<StaticPullAbility>();
        LassoStatusBars.Ensure(playerObject);
    }

    /// <summary>El Lazo Eléctrico se entrega junto con el primer Centro del
    /// tutorial, encendido desde el principio. No vuelve a forzar el estado si
    /// el jugador ya lo había apagado antes de morir o recargar el nivel.
    ///
    /// Hoy esto es casi siempre un no-op porque la habilidad ya viene
    /// desbloqueada de arranque (ver `PlayerProgress.ResetAll`), pero se deja
    /// para las partidas guardadas que la tenían bloqueada.</summary>
    public static void GrantFromTutorial()
    {
        if (AbilityPickup.IsUnlocked(SpecialAbilityType.EnergiaEstatica)) return;

        AbilityPickup.SetUnlocked(SpecialAbilityType.EnergiaEstatica);
        Enabled = true;
        PlayerPrefs.SetInt(SavedKey, 1);
    }

    private void Awake()
    {
        player = transform;
        Enabled = LoadEnabled();

        // Y se sueltan las suspensiones. El contador es estatico y sobrevive
        // a recargar la escena, asi que una que quedara colgada —el jugador
        // recarga con R justo en el paso del meteorito— dejaria el Lazo
        // muerto el resto de la partida sin que nada lo explicara.
        ClearSuspensions();
    }

    /// <summary>Encendido salvo que el jugador lo haya apagado él mismo.
    ///
    /// Se mira primero la clave nueva; si todavía no existe, se hereda la
    /// vieja; y si tampoco, arranca encendido. Un guardado que no sabe nada
    /// de esta habilidad tiene que empezar con ella puesta, no apagada.</summary>
    private static bool LoadEnabled()
    {
        if (PlayerPrefs.HasKey(SavedKey)) return PlayerPrefs.GetInt(SavedKey, 1) == 1;
        if (PlayerPrefs.HasKey(LegacySavedKey)) return PlayerPrefs.GetInt(LegacySavedKey, 1) == 1;

        return true;
    }

    /// <summary>Prende y apaga el campo desde el teclado o el botón del HUD junto al retrato.</summary>
    public static void Toggle()
    {
        if (!PlayerProgress.StaticPullUnlocked) return;

        Enabled = !Enabled;
        PlayerPrefs.SetInt(SavedKey, Enabled ? 1 : 0);

        Announce();
    }

    private static void Announce()
    {
        if (Enabled)
        {
            AbilityUnlockBanner.Alert("LAZO ELÉCTRICO ENCENDIDO",
                "El Centro va atado: te sigue, y un dagazo lo lanza sin soltarlo");
            return;
        }

        AbilityUnlockBanner.Alert("LAZO ELÉCTRICO APAGADO",
            "Los Centros se quedan donde están");
    }

    // ====================== SU ICONO ESTA ARRIBA A LA IZQUIERDA ======================
    //
    // Y en un solo lado. El Lazo llego a tener DOS: el boton de interruptor
    // de siempre, arriba a la izquierda, y una fila propia en la tira de la
    // derecha que se le habia agregado para tener donde colgarle el tilde
    // verde. El mismo icono dos veces, y el tilde en el grupo equivocado —
    // la tira derecha es de habilidades que se invocan y se enfrian, que no
    // tienen dos estados que marcar.
    //
    // La fila de la derecha se fue. Quien dibuja el icono y el tilde es
    // `SwitchableAbilityButtons`, que ya lo hacia.

    private void Update()
    {
        // ====================== "OLVIDASTE LO QUE SABIAS" CORTA EL LAZO ======================
        //
        // Esa maldicion pone en cero TODO `PlayerProgress` por reflexion (ver
        // `RiftCurse.SuppressStats`), `StaticPullUnlocked` incluido. O sea que
        // el lazo ya se apagaba solo... y con el se apagaba tambien la cuenta
        // de la tension, porque el `return` de abajo se llevaba `TickBond`
        // puesto.
        //
        // Y eso era exactamente al reves de lo que tiene que pasar. Sin lazo
        // el jugador esta DESCONECTADO de su Centro, que es la definicion de
        // tener tension: la barra tiene que subir mientras dure la maldicion,
        // no congelarse.
        //
        // Asi que la cuenta sigue corriendo, siempre como "roto".
        if (!PlayerProgress.StaticPullUnlocked)
        {
            ReleaseAll();
            LassoBond.Tick(false, Time.deltaTime);
            return;
        }

        // ====================== UN MUERTO NO TIRA DE NADA ======================
        //
        // Pedido: "cuando player ya esta muerto o en animacion de muerte hay
        // que desenchufar en ese momento el lazo electrico (no desactivar la
        // habilidad solo que ya no se enlacen porque player murio)".
        //
        // Se SUELTA pero no se apaga: `StaticPullUnlocked` y el interruptor
        // quedan como estaban, asi que al reaparecer el lazo vuelve a
        // engancharse solo sin que el jugador tenga que prenderlo de nuevo.
        // Apagar la habilidad habria sido castigarlo por morirse.
        //
        // Y la cuenta de la tension sigue corriendo como "desconectado", que
        // es lo que de verdad esta pasando: el cadaver no esta atado a nada.
        if (PlayerIsDead())
        {
            ReleaseAll();
            LassoBond.Tick(false, Time.deltaTime);
            return;
        }

        if (toggleKey != KeyCode.None && ScreenBannerFactory.IsLivePlay
            && PlayerInputLock.Allows && Input.GetKeyDown(toggleKey))
        {
            Toggle();
        }

        // Apagada: se sueltan los que estuvieran atados. La restriccion es
        // explicita — al apagar el Lazo cesan la atraccion Y el YoYo, no se
        // queda una cuerda colgando de la ultima vez que estuvo encendido.
        // `Active` y no `Enabled`: acá se decide si TIRA, y eso incluye las
        // suspensiones guionadas. Soltar los atados es justamente lo que el
        // tutorial necesita para que el Centro se pueda caer.
        if (!Active)
        {
            ReleaseAll();

            // Apagado a mano es lo mismo que no tenerlo: desconectado, y la
            // tension sube. Antes se congelaba, y entonces apagar el Lazo era
            // la forma mas barata de dejar de pagar por alejarse.
            LassoBond.Tick(false, Time.deltaTime);
            return;
        }

        RefreshCenters();

        // ====================== CON EL CENTRO EN LA PARED, LA CUERDA NO TIRA ======================
        //
        // El lazo sigue puesto —la cuerda se ve, la tension corre y la
        // curacion llega, que es lo pedido— pero deja de ATRAER. Un Centro
        // metido en la pared que ademas intentara seguir al jugador estaria
        // peleando contra el muro todo el tiempo, y las flechas de rescate
        // (ver `EnergyCenterWallEscape`) no podrian ganarle ese pulso.
        if (!EnergyCenterWallEscape.AnyTrapped) PullCenters();

        TickBond();
    }

    // ====================== EL PREMIO POR SOSTENER EL VINCULO ======================
    //
    // Un minuto de lazo sin romperse y los dos se curan. Es un premio de
    // fondo, no un ritmo de pelea: lo suficientemente largo como para que
    // romper el lazo DUELA —la cuenta vuelve a cero— y lo suficientemente
    // grande como para que valga la pena llevar el Centro encima en vez de
    // dejarlo acomodado en un rincón.

    /// <summary>Qué fracción de la vida MAXIMA del jugador cura, como techo,
    /// por dificultad.
    ///
    /// ES PROPORCIONAL Y NO UN NUMERO FIJO porque una curación fija se
    /// vuelve insignificante en ronda alta: lo que en la ronda 1 era medio
    /// corazón, en la 20 no se nota. Atada al máximo, el premio pesa lo
    /// mismo toda la partida.</summary>
    private static float HealShareCeiling()
    {
        switch (GameDifficulty.Current)
        {
            case DifficultyLevel.Facil: return 0.30f;
            case DifficultyLevel.Dificil: return 0.20f;
            default: return 0.25f;
        }
    }

    /// <summary>Y el piso del sorteo. La dificultad mueve las dos puntas, no
    /// solo el techo: en Difícil no alcanza con que el mejor caso sea peor,
    /// el caso promedio también tiene que serlo.</summary>
    private static float HealShareFloor()
    {
        return HealShareCeiling() * 0.55f;
    }

    private void TickBond()
    {
        bool connected = pulled.Count > 0;

        // El aviso de la barra morada NO sale de aca: lo pide la barra cuando
        // de verdad aparece en pantalla (ver `ExplainTensionOnce`).

        // ====================== LA CUENTA CORRE SIEMPRE; LA CURACION NO ======================
        //
        // Son dos cosas distintas y antes estaban pegadas con un solo
        // `return`, que es un error que se nota recien cuando el piso queda
        // limpio:
        //
        // - LA TENSION es del VINCULO. Sube si estas lejos y baja si estas
        //   cerca, haya Grietas o no. Frenarla al limpiar el piso dejaba la
        //   barra clavada a mitad de camino sin forma de bajarla.
        //
        // - LA CURACION si necesita Grietas, y por un motivo concreto: desde
        //   que tambien sube el HP MAXIMO (ver `HealBoth`) es progreso
        //   permanente, y un premio permanente no se puede cobrar parado. Con
        //   el piso limpio, el minuto de lazo intacto no cuesta nada.
        bool healNow = LassoBond.Tick(connected, Time.deltaTime);

        if (healNow && RiftsAlive()) HealBoth();
    }

    /// <summary>Explica la barra morada, la primera vez que la barra morada
    /// esta en pantalla.
    ///
    /// ====================== SE EXPLICABA UNA BARRA QUE NO SE VEIA ======================
    ///
    /// Reportado: "al empezar nivel 1 empieza explicando la barra morada
    /// cuando eso no deberia aparecer hasta que aparezca por primera vez
    /// dicha barra morada".
    ///
    /// Y el motivo era que lo disparaba el ENGANCHE del lazo. El enganche
    /// pasa al llegar al piso 1, cuando la tension todavia esta en cero — y
    /// con la tension en cero la barra NO SE DIBUJA (ver
    /// `LassoStatusBars.Refresh`: `lassoOn && Tension > 0.001f`). El cartel
    /// salia señalando un hueco vacio arriba de la cabeza.
    ///
    /// Lo pide la propia barra al prenderse, que es la unica forma de que no
    /// puedan volver a separarse: la condicion que decide si se dibuja es la
    /// misma que decide si se explica, asi que no hay dos reglas que puedan
    /// quedar desfasadas.
    ///
    /// ====================== Y ES EL MEJOR MOMENTO, NO SOLO EL CORRECTO ======================
    ///
    /// La barra aparece la primera vez que el jugador se suelta del Centro y
    /// la tension empieza a subir. Ahi la explicacion llega con las dos cosas
    /// que necesita: la barra a la vista Y la causa recien hecha — se solto, y
    /// algo empezo a llenarse. "Mantén el lazo puesto y baja sola" pasa a ser
    /// una instruccion sobre lo que esta pasando en ese momento, en vez de
    /// una regla sobre algo que todavia no ocurrio.
    ///
    /// UNA VEZ POR PARTIDA (ver `PlayerProgress.LassoTensionExplained`): la
    /// barra aparece y desaparece decenas de veces por nivel.</summary>
    internal static void ExplainTensionOnce()
    {
        if (PlayerProgress.LassoTensionExplained) return;
        if (!LevelHasReallyStarted()) return;

        PlayerProgress.LassoTensionExplained = true;

        AbilityUnlockBanner.Alert("LA BARRA MORADA ES TU TENSIÓN",
            "Sube mientras estás lejos de tu Centro, y con ella te alcanzan "
            + "las maldiciones. Mantén el lazo puesto y baja sola.");
    }

    /// <summary>Si el nivel ya arranco de verdad, que es cuando este aviso
    /// puede salir.
    ///
    /// ====================== EL AVISO SE ENCIMABA A LA PRESENTACION ======================
    ///
    /// `LevelIntroSequence` arma SU PROPIO cartel con `ScreenBannerFactory`,
    /// y este aviso sale por `AbilityUnlockBanner`. Son dos sistemas
    /// distintos, asi que la cola de `AbilityUnlockBanner` —que si evita que
    /// sus propios carteles se pisen— no los conocia entre si: el lazo se
    /// engancha en los primeros segundos y el aviso caia justo encima de la
    /// camara paseando por las Grietas.
    ///
    /// ====================== LOS CUATRO CANDADOS ======================
    ///
    /// 1. La presentacion TERMINO (`LevelIntroSequence.IsPlaying`). Con eso
    ///    se va tambien su cartel, que vive exactamente lo que dura ella.
    /// 2. Y ni siquiera EMPEZO a estar pendiente (`LevelIntroState.IsPending`):
    ///    entre que se pide y arranca hay cuadros, y ahi `IsPlaying` todavia
    ///    es false.
    /// 3. Se eligio la dificultad.
    /// 4. Se eligio la forma de caminar.
    ///
    /// Los dos ultimos son el pedido literal — "hasta la eleccion de
    /// dificultad y de forma de caminar, que es cuando realmente inicia el
    /// nivel".
    ///
    /// ====================== POR QUE NO LLEVA UN RELOJ DE RESCATE ======================
    ///
    /// Porque las cuatro banderas no se pueden quedar trabadas. Las dos
    /// elecciones se preguntan al empezar una partida nueva, y en una partida
    /// retomada llegan ya en true desde el guardado (ver `GameDifficulty.Import`
    /// y `GridMovementMode.Import`). Un tope de tiempo solo serviria para que
    /// el aviso saliera igual en el unico caso en que no debe.
    ///
    /// Y no se pierde nada esperando: esto NO consume el aviso, lo pospone.
    /// El lazo se engancha y se suelta decenas de veces por nivel, asi que el
    /// primer enganche despues de que arranque el nivel lo dispara — que es
    /// justo el momento en que tiene que salir, con la barra bajando a la
    /// vista.</summary>
    private static bool LevelHasReallyStarted()
    {
        // En el tutorial no hay tension que explicar: la cuenta ni siquiera
        // corre (ver `LassoBond.Tick`). La explicacion espera al piso 1.
        if (TutorialLevel.IsActive) return false;

        if (LevelIntroSequence.IsPlaying || LevelIntroState.IsPending) return false;

        return GameDifficulty.HasChosen && GridMovementMode.HasChosen;
    }

    /// <summary>Si queda alguna Grieta viva en el piso.
    ///
    /// Se consulta una vez por segundo y no por cuadro: `FindObjectsOfType`
    /// barre la escena entera, y las Grietas no aparecen ni mueren tan rapido
    /// como para que la diferencia se note.</summary>
    private float riftScanTimer;
    private bool riftsAliveCached;

    private bool RiftsAlive()
    {
        riftScanTimer -= Time.deltaTime;
        if (riftScanTimer > 0f) return riftsAliveCached;

        riftScanTimer = 1f;
        riftsAliveCached = false;

        SpawnPointObjective[] rifts = FindObjectsOfType<SpawnPointObjective>();
        for (int i = 0; i < rifts.Length; i++)
        {
            if (rifts[i] == null || !rifts[i].IsAlive) continue;

            riftsAliveCached = true;
            break;
        }

        return riftsAliveCached;
    }

    /// <summary>Si el jugador esta muerto o muriendose.
    ///
    /// Se mira la VIDA y no una bandera de "esta muriendo": la vida llega a
    /// cero en el instante del golpe mortal, que es cuando el pedido quiere
    /// que se suelte la cuerda — antes de la animacion, no despues. Cualquier
    /// bandera que se prenda mas tarde dejaria al Centro arrastrado durante
    /// toda la caida del cuerpo.</summary>
    private bool PlayerIsDead()
    {
        if (player == null) return true;

        Health health = player.GetComponent<Health>();

        return health != null && health.CurrentHealth <= 0;
    }

    private void HealBoth()
    {
        if (player == null) return;

        Health playerHealth = player.GetComponent<Health>();
        if (playerHealth == null) return;

        // ---- cuánto ----
        int maxHealth = Mathf.Max(1, playerHealth.MaxHealth);
        float share = Random.Range(HealShareFloor(), HealShareCeiling());
        int amount = Mathf.Max(1, Mathf.RoundToInt(maxHealth * share));

        // ---- el círculo rosa: tiene que alcanzarlos a los dos ----
        //
        // El radio sale de la separación real del momento, más un margen:
        // pintado justo a la distancia exacta, cualquiera de los dos que se
        // mueva medio paso mientras dura la animación quedaría afuera de su
        // propia curación.
        Vector2 center = player.position;
        float reach = 1.2f;

        for (int i = 0; i < pulled.Count; i++)
        {
            if (pulled[i] == null) continue;

            reach = Mathf.Max(reach,
                Vector2.Distance(center, pulled[i].transform.position));
        }

        reach += HealRingMargin;

        // Se reusan los tres efectos de la Varita de Curación tal cual: el
        // anillo del suelo, el rosa de la magia y el cartel flotante. El
        // jugador ya sabe leer ese rosa como "esto cura".
        HealingAreaRing.Play(center, reach, HealMagicColor, HealRingSeconds);

        // Y la cuerda se carga, para que la curación se lea como obra DEL
        // LAZO y no como una habilidad suelta que pasó a estar.
        for (int i = 0; i < pulled.Count; i++)
        {
            if (pulled[i] != null) pulled[i].PulseLassoForHeal(HealRingSeconds);
        }

        ApplyHeal(playerHealth, amount, center, true);

        // ====================== Y DEJA UNA BENDICIÓN ======================
        //
        // Acá y no en `Health.Heal`: por ese método pasan la Varita, el
        // respawn, el minijuego y la curación de un aliado, y ninguna de esas
        // es "tuviste el Centro atado un minuto entero". La bendición premia
        // ESE minuto, así que cuelga del único sitio que lo sabe.
        //
        // Una por pulso, aunque el mismo pulso cure además al Centro, a la
        // coneja y a los aliados: ver `BlessingCard`.
        // Desde el aro: la carta nace en el centro de la curacion y vuela
        // hasta el HUD (ver `CurseStatusWindow.BeginFlight`).
        BlessingCard.Grant(center);

        for (int i = 0; i < pulled.Count; i++)
        {
            if (pulled[i] == null) continue;

            Health centerHealth = pulled[i].GetComponent<Health>();
            if (centerHealth == null) continue;

            ApplyHeal(centerHealth, amount, pulled[i].transform.position, true);
        }

        EasterRabbit rabbit = EasterRabbit.Companion;
        if (rabbit != null && Vector2.Distance(center, rabbit.transform.position) <= reach)
            rabbit.HealFromLasso(amount);

        HealAlliesInside(center, reach, amount);
    }

    /// <summary>Y a los aliados que esten adentro del circulo.
    ///
    /// ====================== EL CIRCULO CURA LO QUE TOCA ======================
    ///
    /// Curaba solo al jugador y a su Centro, pero el circulo rosa se pinta
    /// sobre el piso y se ve pasar por encima de los goblins convertidos por
    /// una flecha de Luz. Dejarlos afuera se lee como que el efecto falla,
    /// no como una regla: lo que el jugador ve es un aura de curacion que
    /// atraviesa a su aliado sin hacerle nada.
    ///
    /// Y encima son los que mas lo necesitan: un aliado convertido no tiene
    /// otra forma de curarse en toda la partida.
    ///
    /// SE PREGUNTA POR `IsConvertedAlly` Y NO POR BANDO: los goblins
    /// normales estan en el mismo barrido y no tienen que recibir nada.</summary>
    private static void HealAlliesInside(Vector2 center, float radius, int amount)
    {
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, radius))
        {
            if (hit == null) continue;

            GoblinAI goblin = hit.GetComponent<GoblinAI>();
            if (goblin == null) goblin = hit.GetComponentInParent<GoblinAI>();

            if (goblin != null && goblin.IsConvertedAlly)
            {
                ApplyHeal(goblin.GetComponent<Health>(), amount,
                    goblin.transform.position);
                continue;
            }

            // Los escarabajos de Grieta convertidos tambien: hoy se vuelven
            // Ratas aliadas (ver `RiftScarab.BecomeRat`), pero los que quedan
            // con su propio modo aliado entran por aca.
            RiftScarab scarab = hit.GetComponent<RiftScarab>();
            if (scarab != null && scarab.IsConvertedAlly)
            {
                ApplyHeal(scarab.GetComponent<Health>(), amount,
                    scarab.transform.position);
            }
        }
    }

    /// <summary>Cuanto sube el tope de vida por cada curacion del lazo.
    ///
    /// UNO. Parece poco y es justamente el punto: el pulso llega cada minuto
    /// de lazo intacto (`LassoBond.HealInterval`), asi que una partida larga
    /// con el Centro bien cuidado suma unos pocos puntos de tope. Es un
    /// premio que se nota al final, no una via para volverse invencible — y
    /// por eso tampoco hace falta ponerle techo.</summary>
    private const int MaxHealthPerHeal = 1;

    /// <summary>`raisesCap` = ademas sube el tope de vida.
    ///
    /// SOLO EL JUGADOR Y EL CENTRO, que es el pedido literal. Los aliados
    /// convertidos por Flecha de Luz entran al circulo y se curan igual —eso
    /// se agrego antes y se mantiene— pero no suben de tope: duran una
    /// ronda, y un premio permanente sobre algo que se va al terminar la
    /// oleada no premia nada.</summary>
    private static void ApplyHeal(Health target, int amount, Vector2 where,
        bool raisesCap = false)
    {
        if (target == null || target.CurrentHealth <= 0) return;

        // ====================== PRIMERO EL TOPE, DESPUES LA CURA ======================
        //
        // `IncreaseMaxHealth` sube el maximo Y la vida actual en la misma
        // cantidad, asi que al reves —curar y despues subir el tope— el
        // jugador a vida llena perderia el punto de cura: se le llena antes
        // de que el tope crezca.
        if (raisesCap) target.IncreaseMaxHealth(MaxHealthPerHeal);

        target.Heal(amount);

        DamageNumber prefab = HitFeedback.FindSharedDamageNumberPrefab();
        if (prefab == null) return;

        DamageNumber number = Object.Instantiate(prefab,
            where + Vector2.up * 0.35f, Quaternion.identity);

        // El cartel dice las DOS cosas: si solo dijera la cura, el tope
        // subiendo seria un cambio invisible que nadie relaciona con el lazo.
        number.Setup(raisesCap
            ? "+" + amount + " HP  ·  +" + MaxHealthPerHeal + " MÁX"
            : "+" + amount + " HP",
            HealMagicColor);
    }

    /// <summary>Margen del círculo, en celdas, por encima de la separación
    /// real entre el jugador y el Centro más lejano.</summary>
    private const float HealRingMargin = 0.9f;
    private const float HealRingSeconds = 2.6f;

    private static readonly Color HealMagicColor = new Color(1f, 0.44f, 0.66f);

    /// <summary>Suelta las cuerdas. Se llama al apagar la habilidad y al
    /// destruir el componente (cambio de escena, muerte del jugador): una
    /// cuerda que sobrevive a su dueño es el residuo clásico.
    ///
    /// ====================== Y NO TOCA LA TENSION ======================
    ///
    /// Acá había un `LassoBond.Reset()`, con el argumento de que "la tensión
    /// es del vínculo: sin vínculo no hay de qué tenerla". Sonaba bien y
    /// rompía las dos reglas del sistema a la vez:
    ///
    ///  1. MORIR LA BORRABA. Morir recarga la escena, la escena destruye este
    ///     componente, y `OnDestroy` llamaba acá. El propio comentario de
    ///     `LassoBond.Reset` dice lo contrario —"morir no la borra (…) si
    ///     morir la limpiara, alejarse del Centro dejaría de tener precio"—
    ///     así que los dos archivos decían cosas distintas y el que mandaba
    ///     era el equivocado.
    ///
    ///  2. APAGAR EL LAZO LA DEJABA EN CERO. Mientras está apagado, el
    ///     `Update` llama acá TODOS LOS CUADROS y después hace
    ///     `LassoBond.Tick(false, …)`: la tensión se borraba y volvía a subir
    ///     un cuadro, o sea que se quedaba clavada en casi cero. Apagar el
    ///     Lazo era la forma más barata de limpiarla, que es exactamente lo
    ///     que ese `Tick` existía para impedir.
    ///
    /// La tensión ahora solo la borra el "Empezar de Nuevo" (ver
    /// `LassoBond.Reset`, que quedó para eso).</summary>
    private static void ReleaseAll()
    {
        for (int i = 0; i < centers.Count; i++)
        {
            if (centers[i] != null) centers[i].SetLassoed(false);
        }

        pulled.Clear();
    }

    private void OnDestroy()
    {
        ReleaseAll();
    }

    /// <summary>La velocidad a la que camina el jugador ahora mismo.
    ///
    /// Se le pregunta al `PlayerController` y no a `PlayerProgress`: las
    /// mejoras se suman sobre su propio `moveSpeed` (ver `PlayerController`,
    /// linea 266), asi que `WalkSpeed` ya es la velocidad REAL con todo
    /// aplicado — el bono guardado aparte seria solo una parte. Si no se lo
    /// encuentra, se cae a un valor de base para que el Lazo nunca quede sin
    /// tirar.</summary>
    private float PlayerWalkSpeed()
    {
        if (walker == null && player != null)
            walker = player.GetComponent<PlayerController>();

        float baseSpeed = walker != null ? walker.WalkSpeed : 4f;

        return baseSpeed > 0.01f ? baseSpeed : 4f;
    }

    private void RefreshCenters()
    {
        rescanTimer -= Time.deltaTime;
        if (rescanTimer > 0f && centers.Count > 0) return;

        rescanTimer = RescanInterval;

        centers.Clear();
        centers.AddRange(FindObjectsOfType<EnergyCenterEffects>());
    }

    private void PullCenters()
    {
        // ====================== NO MIENTRAS LO ARRASTRAN ======================
        //
        // El arpón de la Araña (`SpiderHarpoonWeb`) trae al jugador hasta
        // ella moviéndole la posición cuadro a cuadro. Si el imán siguiera
        // trabajando durante ese viaje, los Centros irían detrás y
        // terminarían a los pies de la Araña — que es exactamente lo que se
        // veía, y se leía como si la telaraña hubiera enganchado al Centro.
        //
        // Esto NO es una correa que se corta: es el campo que deja de
        // aplicarse mientras el jugador no se mueve por su cuenta. Soltado el
        // arpón, vuelve solo.
        if (SpiderHarpoonWeb.DraggingPlayer)
        {
            // El interruptor sigue encendido, pero la unión física se rompe
            // durante el agarre: desaparece la cuerda y el Centro deja de
            // seguir al jugador hasta que se libere. Al soltarse, el ciclo
            // normal vuelve a conectarlos si siguen dentro del rango.

            // Y se tira la ruta que tenían calculada. Sin esto, al soltarlos
            // avanzarían un tramo hacia donde el jugador YA NO está, que es
            // justo el residuo que se quiere evitar.
            for (int i = 0; i < centers.Count; i++)
            {
                EnergyCenterEffects center = centers[i];
                if (center == null || !center.IsLassoed) continue;
                center.CancelStaticPull();
                center.SetLassoed(false);
            }

            pulled.Clear();
            return;
        }

        int level = Mathf.Clamp(AbilityUpgradeRegistry.GetLevel(SpecialAbilityType.EnergiaEstatica), 1, RangeByLevel.Length);

        float range = RangeByLevel[level - 1];
        float speed = Mathf.Max(MinimumPullSpeed,
            PlayerWalkSpeed() * SpeedFractionByLevel[level - 1]);

        Vector2 playerPosition = player.position;

        // Primero se junta QUIENES entran al campo, y recién después se mueve a
        // cada uno. Hace falta en dos pasadas porque la separación de uno
        // depende de dónde están los otros: moviéndolos de a uno, el primero se
        // separaría de posiciones que el segundo está por abandonar.
        pulled.Clear();

        for (int i = 0; i < centers.Count; i++)
        {
            EnergyCenterEffects center = centers[i];

            if (center == null || !center.IsAlive) continue;

            // El que está forzando los candados NO se mueve. Arrastrarlo a
            // mitad del trabajo lo sacaría de rango y pausaría la apertura, y
            // el jugador no tendría forma de entender por qué se frenó.
            if (center.IsHacking) continue;

            if (Vector2.Distance(playerPosition, center.transform.position) > range) continue;

            pulled.Add(center);
        }

        // ====================== QUIEN QUEDA ATADO Y QUIEN NO ======================
        //
        // La cuerda la dibuja el Centro, pero quién la tiene puesta se decide
        // acá, que es donde ya se sabe quién entra al campo. Se avisa a TODOS
        // los conocidos y no solo a los de la lista: el que acaba de salir de
        // rango tiene que enterarse de que se le soltó, o se quedaría con una
        // cuerda colgando hacia un jugador que ya está lejos.
        for (int i = 0; i < centers.Count; i++)
        {
            EnergyCenterEffects center = centers[i];
            if (center == null) continue;

            bool keeps = pulled.Contains(center);

            // ====================== EL LAZO ES EL QUE CIERRA EL LIBRO ======================
            //
            // Antes "alejarse demasiado" queria decir dos cosas distintas
            // segun estuvieras leyendo o peleando: el minijuego tenia su
            // propio criterio de distancia y el lazo el suyo.
            //
            // Ahora hay una sola regla, y sale gratis: el rango del libro ES
            // el rango del lazo porque es LITERALMENTE el mismo chequeo — el
            // de unas lineas mas arriba. Si el Centro que estas leyendo se
            // sale del campo, se corta la cuerda, y cortar la cuerda cierra
            // el libro.
            //
            // SE PAUSA, NO SE PIERDE. Es el mismo par que ya usa el boton de
            // "volver a la pelea" de la ventanita (ver
            // `PlayerPreviewWindow.PauseMiniGameAndReturnToFight`): el
            // minijuego queda guardado y se reanuda al volver.
            if (center.IsLassoed && !keeps && center.IsBookReadingAbsorbed
                && AbilityBookWindow.IsOpen)
            {
                BookMiniGameRuntime.PauseLive();
                AbilityBookWindow.CloseCurrent();
            }

            center.SetLassoed(keeps);
        }

        for (int i = 0; i < pulled.Count; i++)
        {
            EnergyCenterEffects center = pulled[i];

            Vector2 position = center.transform.position;

            // Mantiene el espacio entre Centros como el campo anterior, y
            // resuelve la ruta alrededor de obstáculos para el avance restante.
            Vector2 separation = SeparationFor(i, position);
            Vector2 target = playerPosition + separation * 0.35f;
            center.DriftTowardPlayer(target, speed * Time.deltaTime);
        }
    }

    /// <summary>Cuánto tiene que apartarse este Centro de sus compañeros.
    ///
    /// Es más fuerte cuanto más cerca están, y cero pasada `MinSeparation`:
    /// mientras hay lugar, todos van derecho al jugador y la fuerza no existe;
    /// cuando se juntan, los abre. Una fuerza constante los mantendría
    /// separados siempre, incluso cruzando un pasillo donde lo que hace falta
    /// es que vayan en fila.</summary>
    private static Vector2 SeparationFor(int index, Vector2 position)
    {
        Vector2 push = Vector2.zero;

        for (int i = 0; i < pulled.Count; i++)
        {
            if (i == index || pulled[i] == null) continue;

            Vector2 away = position - (Vector2)pulled[i].transform.position;
            float distance = away.magnitude;

            if (distance >= MinSeparation) continue;

            // Dos exactamente encimados no tienen dirección de separación: se
            // les inventa una al azar para que se despeguen en vez de quedar
            // trabados sumando cero.
            if (distance < 0.01f)
            {
                push += Random.insideUnitCircle.normalized;
                continue;
            }

            push += away / distance * (1f - distance / MinSeparation);
        }

        return push;
    }
}
