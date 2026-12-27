using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// El "modo gatito": mientras un gato liberado te acompaña (ver `TrappedCat`),
/// traés superpoderes prestados. Vive en el JUGADOR y no en el gato a
/// propósito — el gato se destruye cuando se le acaba el tiempo, y lo último
/// que tiene que pasar justo en ese momento es que el objeto que guarda cómo
/// devolver tus stats desaparezca con él.
///
/// Tres sorteos corren en paralelo, cada uno con su propio reloj (ver los
/// Intervalos en el Inspector), que es lo que hace que se sienta caótico y no
/// como un buff plano:
///
/// 1. STATS (`RerollStats`) — cada pocos segundos te sube TODO (velocidad,
///    daño de flecha y de daga, alcance, cadencia, carga, crítico, suerte)
///    con números al azar. Siempre quita el regalo anterior antes de dar el
///    nuevo, así nunca se acumula. La vida máxima es la ÚNICA que queda
///    afuera del sorteo y se da una sola vez al principio — ver
///    `ApplyLifeBonus`, que explica por qué sortearla regalaba curación
///    infinita.
/// 2. HABILIDADES ESPECIALES (`RerollAbilities`) — te presta un puñado al
///    azar de entre TODAS las del jugador, y al siguiente sorteo te presta
///    otras. Las que ya tenías tuyas son el PISO: nunca se apagan, solo se
///    suman prestadas encima (ver `unlockSnapshot`). Un buff no puede
///    sentirse como un castigo quitándote lo que te ganaste.
/// 3. MEJORAS (`RerollUpgrades`) — reparte niveles de mejora al azar entre el
///    nivel que ya tenías y el tope de 5, otra vez usando lo tuyo como piso.
///
/// Cuando se vence el tiempo, `Restore` devuelve TODO exactamente a como
/// estaba: los deltas de stats se restan con el mismo número con el que se
/// sumaron (no se recalculan), los flags de desbloqueo y los niveles de
/// mejora vuelven desde el snapshot que se tomó al empezar.
///
/// Si se libera un segundo gato estando ya activo, `Begin` NO vuelve a tomar
/// el snapshot (si lo hiciera, guardaría los stats ya hackeados como si
/// fueran los de verdad y al terminar te quedarías con los superpoderes para
/// siempre) — solo le suma tiempo al que ya corre.
/// </summary>
public class LuckyCatBuff : MonoBehaviour
{
    /// <summary>Solo habilidades del JUGADOR — las `Centro*` quedan afuera a
    /// propósito: viven en `EnergyCenterProgress`, son defensas del Centro de
    /// Energía y no "poderes" que el gato te pueda prestar a vos.</summary>
    private static readonly SpecialAbilityType[] HackableAbilities =
    {
        SpecialAbilityType.DagaAutomatica,
        SpecialAbilityType.Boomerang,
        SpecialAbilityType.LluviaDeMeteoros,
        SpecialAbilityType.MeteorosDirigidos,
        SpecialAbilityType.HachaVoladora,
        SpecialAbilityType.DagasArrojadizas,
        SpecialAbilityType.DisparoTriple,
        SpecialAbilityType.CrossbowAutomatico,
        SpecialAbilityType.VentiscaHelada,
        SpecialAbilityType.Dash,
        SpecialAbilityType.HuesoRebotante,
        SpecialAbilityType.RafagaDeHuesos,
        SpecialAbilityType.TormentaElectrica,
        SpecialAbilityType.AuraDeEspinas,
        SpecialAbilityType.OrbeOrbital,
        SpecialAbilityType.VampiroAcompanante,
        SpecialAbilityType.ImanDeLoot,
        SpecialAbilityType.TrampasAlMorir,
        SpecialAbilityType.FlechasTridente,
        SpecialAbilityType.GolpeCongelante,
        SpecialAbilityType.Desvio,
        SpecialAbilityType.Cetro,
        SpecialAbilityType.VaritaDeCuracion,
        SpecialAbilityType.Proyectada,
        SpecialAbilityType.Sombra,

        // El Ninja del Sol entra: es del jugador, es automatica y lo que
        // presta el gato son justamente poderes que trabajan solos. Y se
        // presta sin riesgo porque la mejora sigue pidiendo PROPIEDAD en la
        // tienda (ver `AbilityPickup.IsOwned`): mientras dure el prestamo se
        // pueden tirar estrellas, pero no comprarle niveles a algo que se va
        // a apagar solo.
        SpecialAbilityType.NinjaDelSol
    };

    [Header("Cada cuánto se vuelve a sortear cada cosa (segundos, Min y Max)")]
    [SerializeField] private Vector2 statRerollInterval = new Vector2(3f, 6f);
    [SerializeField] private Vector2 abilityRerollInterval = new Vector2(2.5f, 5f);
    [SerializeField] private Vector2 upgradeRerollInterval = new Vector2(4f, 8f);

    [Header("Cuántas habilidades especiales presta el gato por sorteo")]
    [SerializeField] private Vector2Int lentAbilityCount = new Vector2Int(3, 7);

    [Header("Rangos de los stats que regala (Min y Max de cada sorteo)")]
    [SerializeField] private Vector2 moveSpeedRange = new Vector2(1f, 3f);
    [SerializeField] private Vector2 arrowDamageRange = new Vector2(2f, 8f);
    [SerializeField] private Vector2Int meleeDamageRange = new Vector2Int(2, 8);
    [SerializeField] private Vector2 meleeRangeRange = new Vector2(0.3f, 1f);
    [SerializeField] private Vector2 meleeSpeedRange = new Vector2(0.05f, 0.18f);
    [Tooltip("Cuánto se le resta al tiempo de carga del arco. Ojo: PlayerAttack.IncreaseChargeSpeed tiene un piso de 0.2s, así que un valor exagerado acá no es reversible al 100% (al devolverlo quedaría una carga un pelín más rápida que la original). Con estos números no llega ni cerca del piso.")]
    [SerializeField] private Vector2 chargeSpeedRange = new Vector2(0.1f, 0.3f);
    [SerializeField] private Vector2 critChanceRange = new Vector2(0.15f, 0.5f);
    [SerializeField] private Vector2 luckRange = new Vector2(0.2f, 0.5f);
    [SerializeField] private Vector2Int maxHpRange = new Vector2Int(3, 10);

    private static LuckyCatBuff instance;
    private static AudioClip freeCatSongClip;

    /// <summary>True mientras haya al menos un gato acompañando — lo usan la
    /// lluvia de gatitos en pantalla y cualquier cosa que quiera saber si el
    /// jugador anda con los poderes prestados.</summary>
    public static bool Active => instance != null && instance.remaining > 0f;

    /// <summary>Segundos que le quedan al modo gatito (0 si no está activo).</summary>
    public static float Remaining => instance != null ? Mathf.Max(0f, instance.remaining) : 0f;

    /// <summary>Una mejora ganada mientras el gato presta niveles también
    /// debe sobrevivir cuando se devuelvan esos niveles temporales. El valor
    /// visible puede estar sorteado; el snapshot avanza desde el nivel real
    /// que el jugador tenía antes del buff.</summary>
    public static void PreservePermanentUpgrade(SpecialAbilityType type, int amount)
    {
        if (instance == null || instance.remaining <= 0f || amount <= 0) return;

        int level;
        if (!instance.levelSnapshot.TryGetValue(type, out level)) return;

        instance.levelSnapshot[type] = Mathf.Min(AbilityUpgradeRegistry.MaxLevel, level + amount);
    }

    internal static void PreservePermanentUnlock(SpecialAbilityType type)
    {
        if (Active && instance.unlockSnapshot.ContainsKey(type))
            instance.unlockSnapshot[type] = true;
    }

    internal static int OwnedUpgradeLevel(SpecialAbilityType type)
    {
        if (Active && instance.levelSnapshot.TryGetValue(type, out int level)) return level;

        return AbilityUpgradeRegistry.GetLevel(type);
    }

    private float remaining;
    private float statTimer;
    private float abilityTimer;
    private float upgradeTimer;

    private PlayerController playerController;
    private PlayerAttack playerAttack;
    private PlayerMelee playerMelee;
    private Health playerHealth;
    /// <summary>Lo que tarda la cancion en irse al acabarse el efecto.
    ///
    /// Medido contra lo que ya hay: el fade arranca cuando el efecto YA
    /// termino —`Restore` devuelve las stats y recien despues apaga la
    /// musica— asi que lo que se oye es una cola sobre la partida normal y no
    /// puede durar. El pulso del efecto son los rerolls de stats, cada 3 a 6
    /// segundos (`statRerollInterval`); el cambio de musica dura menos de un segundo.</summary>
    private const float FreeCatSongFadeSeconds = 0.9f;

    /// <summary>Y lo que tarda cuando el mago MUERE.
    ///
    /// ====================== POR QUE TAMBIEN SE DESVANECE ======================
    ///
    /// Pedido: "cuando player muera con trapped cat activo hay que quitar la
    /// canción pero de forma fade progresiva: actualmente muere y es mute
    /// instantáneo y no da buen feeling".
    ///
    /// Acá había un corte seco a propósito, por miedo a que la cola de la
    /// canción se pisara con la música de la muerte. En la mano no se siente
    /// así: el corte llega con el golpe y lo que se oye es un silencio brusco
    /// justo en el momento que menos lo necesita.
    ///
    /// ====================== POR QUE MAS CORTO QUE EL OTRO ======================
    ///
    /// Porque no es el mismo final. Cuando el efecto se acaba solo, la
    /// partida sigue y la canción se despide sobre el juego normal (2 s).
    /// Acá hay algo que viene atrás —la animación de caerse dura
    /// `deathEffectDuration`, 0.8 s, y después el menú— así que la cola se
    /// mide contra eso: un poco más que la caída, para que la música termine
    /// cuando el mago ya está en el piso y no antes, y bastante menos que el
    /// otro fade, para no quedar sonando debajo del Game Over.</summary>
    private const float FreeCatSongDeathFadeSeconds = 1.2f;

    private AudioSource freeCatSongSource;
    private bool freeCatSongManagedByHeadphones;
    private bool freeCatSongStartedForBuff;
    private bool freeCatSongPausedByGameplay;

    // Lo que estaba antes de que empezara todo — el estado al que hay que
    // volver cuando se venza el tiempo.
    private readonly Dictionary<SpecialAbilityType, bool> unlockSnapshot = new Dictionary<SpecialAbilityType, bool>();
    private readonly Dictionary<SpecialAbilityType, int> levelSnapshot = new Dictionary<SpecialAbilityType, int>();

    // Los deltas que están aplicados AHORA — se guardan tal cual se sumaron
    // para poder restarlos idénticos, sin recalcular nada.
    private float appliedMoveSpeed;
    private float appliedArrowDamage;
    private int appliedMeleeDamage;
    private float appliedMeleeRange;
    private float appliedMeleeSpeed;
    private float appliedChargeSpeed;
    private float appliedCritChance;
    private float appliedLuck;
    private int appliedMaxHp;

    /// <summary>Arranca (o extiende) el modo gatito. Llamado por
    /// `TrappedCat` cuando el gato queda libre.
    ///
    /// LO QUE SE LE PIDE ES LA COLA, NO EL TOTAL: el reloj de abajo no corre
    /// mientras quede algun gato acompaniando (ver el `Update`), asi que estos
    /// segundos son los que sobreviven AL ULTIMO gato. Ver el comentario en
    /// `TrappedCat` para por que antes se pedia el total y por que estaba
    /// mal.</summary>
    public static void Begin(float seconds)
    {
        if (instance == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj == null) return;

            instance = playerObj.GetComponent<LuckyCatBuff>();
            if (instance == null) instance = playerObj.AddComponent<LuckyCatBuff>();
        }

        instance.BeginInternal(seconds);
    }

    /// <summary>Corta todo YA y devuelve los stats — para cuando el jugador
    /// muere, reinicia el nivel con R o arranca de nuevo. Sin esto, morir en
    /// pleno modo gatito dejaría los poderes prestados puestos para siempre
    /// (o peor: el snapshot viejo apuntando a stats que ya no existen).</summary>
    /// <summary>Si el jugador YA TENIA esta habilidad antes de que el gato
    /// se la prestara. Con el modo gatito apagado es la pregunta de siempre.
    ///
    /// EXISTE POR LA TIENDA. Reporte: "al tener al trapped cat rescatado (...)
    /// no deben salir las habilidades como desbloqueadas en la tienda, porque
    /// deja comprar mejoras pero cuando el gato se va no puedo usar esas
    /// habilidades otra vez".
    ///
    /// El buff prende los flags de desbloqueo de verdad —tiene que hacerlo,
    /// o las habilidades prestadas no se podrian usar— asi que desde afuera
    /// una prestada y una propia se ven iguales. La unica que sabe la
    /// diferencia es esta clase, que guardo el estado anterior en
    /// `unlockSnapshot` justamente para poder devolverlo.</summary>
    public static bool WasOwnedBeforeLoan(SpecialAbilityType type)
    {
        if (!Active || instance == null) return AbilityPickup.IsUnlocked(type);

        bool had;
        return instance.unlockSnapshot.TryGetValue(type, out had)
            ? had
            : AbilityPickup.IsUnlocked(type);
    }

    /// <summary>Los stats del jugador SIN lo que el gato le presta, para que
    /// el guardado no grabe los superpoderes.
    ///
    /// ====================== EL BUG QUE CIERRA ======================
    ///
    /// Reporte: "cerre el juego mientras tenia el trapped cat rescatado
    /// activo y se guardo el estado de mis mejoras pero no el gato: aparecí
    /// sin el gato activo pero si con las mejoras".
    ///
    /// Exacto. `Restore` devuelve todo al terminar, y `OnDestroy` lo llama
    /// al cambiar de escena o morir — pero el ARCHIVO se escribe con los
    /// numeros inflados puestos, y la foto para devolverlos vive en memoria.
    /// Cerrar el juego con el gato activo grababa las habilidades prestadas
    /// como propias, para siempre.
    ///
    /// ====================== POR QUE ESTE CAMINO ======================
    ///
    /// Es el mismo que ya existia para la maldicion que PONE LAS MEJORAS EN
    /// CERO (ver `RiftCurse.StatsBackupForSave`, y el comentario de
    /// `SaveSlots` que lo explica): un bonus temporal no puede dejar rastro
    /// permanente en el archivo, ni para arriba ni para abajo.
    ///
    /// Y se arma devolviendo SOLO lo que vive en `PlayerProgress`, que es lo
    /// unico que el guardado escribe: los dos bonos y los flags. Las demas
    /// mejoras del gato (velocidad, danio, alcance) viven en componentes y
    /// no se guardan, asi que no hay nada que protegerles.
    ///
    /// NO TIENE EFECTOS: se devuelve, se fotografia y se vuelve a prestar lo
    /// MISMO —no se sortea nada nuevo—, asi que guardar no le cambia los
    /// poderes al jugador.</summary>
    public static StaticFieldDump CleanProgressForSave()
    {
        StaticFieldDump conPrestamo = StaticFieldDump.Capture(typeof(PlayerProgress));

        if (instance == null || instance.remaining <= 0f) return conPrestamo;

        PlayerProgress.CritChanceBonus = Mathf.Max(0f,
            PlayerProgress.CritChanceBonus - instance.appliedCritChance);
        PlayerProgress.ArrowChanceBonus = Mathf.Max(0f,
            PlayerProgress.ArrowChanceBonus - instance.appliedLuck);

        instance.RestoreUnlocks();
        instance.RestoreUpgrades();

        StaticFieldDump limpio = StaticFieldDump.Capture(typeof(PlayerProgress));

        conPrestamo.Restore(typeof(PlayerProgress));

        return limpio;
    }

    /// <summary>Corta el buff ya.
    ///
    /// `fadeSong` lo pide quien sabe si despues de esto queda algo corriendo:
    /// la MUERTE si —el mago se cae, el menu tarda— asi que la cancion se
    /// desvanece. "Empezar de Nuevo" no: ahi se recarga la escena y el objeto
    /// de la musica se destruye con todo lo demas, asi que un fade no se
    /// oiria igual y encima quedaria a medias.</summary>
    public static void CancelAll(bool fadeSong = false)
    {
        // La muerte y "Empezar de Nuevo" también llaman esto como red de
        // seguridad. Si el buff ya terminó, su snapshot viejo no debe volver
        // a aplicarse: el jugador pudo comprar mejoras después de que acabara.
        if (instance == null) return;

        float fade = fadeSong ? FreeCatSongDeathFadeSeconds : 0f;

        if (instance.remaining <= 0f)
        {
            // El efecto ya se habia acabado solo: su cancion puede estar
            // justo desvaneciendose, y esto no la apura ni la corta.
            instance.StopFreeCatSong(fade);
            return;
        }

        instance.remaining = 0f;
        instance.Restore(fade);
    }

    private void Awake()
    {
        instance = this;

        playerController = GetComponent<PlayerController>();
        playerAttack = GetComponent<PlayerAttack>();
        playerMelee = GetComponent<PlayerMelee>();
        playerHealth = GetComponent<Health>();
    }

    /// <summary>Red de seguridad para TODOS los caminos que descargan la
    /// escena (la tecla R, "Empezar de Nuevo" de la Tienda, pasar de nivel por
    /// la puerta). Es imprescindible porque buena parte de lo que el gato
    /// hackea no vive en componentes —que se destruyen solos con la escena—
    /// sino en estáticos (`PlayerProgress.CritChanceBonus`,
    /// `ArrowChanceBonus`, los flags de desbloqueo, los niveles de mejora) que
    /// SOBREVIVEN al cambio de escena. Sin esto, morir o cambiar de nivel en
    /// pleno modo gatito dejaba los poderes prestados puestos para el resto de
    /// la partida, que es exactamente el bug que hace que un bonus temporal
    /// deje de ser temporal.</summary>
    private void OnDestroy()
    {
        if (remaining > 0f) Restore();
        else StopFreeCatSong();
        if (instance == this) instance = null;
    }

    private void BeginInternal(float seconds)
    {
        if (remaining > 0f)
        {
            // Segundo gato con el modo ya corriendo: solo suma tiempo. NO se
            // vuelve a snapshotear (ver el comentario de la clase).
            remaining += seconds;
            return;
        }

        TakeSnapshot();
        ApplyLifeBonus();

        remaining = seconds;
        statTimer = 0f;
        abilityTimer = 0f;
        upgradeTimer = 0f;
        StartFreeCatSong();
    }

    private void StartFreeCatSong()
    {
        if (freeCatSongClip == null)
            freeCatSongClip = Resources.Load<AudioClip>("FreeCatSong");
        if (freeCatSongClip == null)
        {
            Debug.LogWarning("No se encontró Resources/FreeCatSong.mp3 para la mejora del gato.");
            return;
        }

        if (PlayerHeadphoneMusic.TryBeginTrappedCatSong(freeCatSongClip))
        {
            freeCatSongManagedByHeadphones = true;
            freeCatSongStartedForBuff = true;
            return;
        }

        if (freeCatSongSource == null)
        {
            GameObject musicObject = new GameObject("TrappedCatUpgradeMusic");
            musicObject.transform.SetParent(transform, false);
            freeCatSongSource = musicObject.AddComponent<AudioSource>();
        }

        freeCatSongSource.playOnAwake = false;
        freeCatSongSource.loop = true;
        freeCatSongSource.spatialBlend = 0f;
        freeCatSongSource.ignoreListenerPause = false;
        freeCatSongSource.clip = freeCatSongClip;
        freeCatSongSource.Stop();
        freeCatSongSource.time = 0f;

        // Esta cancion acompania la ayuda del gato, asi que corre al reloj del
        // mundo: en camara lenta se arrastra con el, y en pausa se detiene
        // donde esta. Ver `GameplaySongClock`.
        //
        // SE REGISTRA ANTES DEL `Play` para que el primer instante ya salga a
        // la velocidad correcta: rescatando un gato con el minijuego abierto,
        // la cancion tiene que nacer lenta, no acelerar despues.
        GameplaySongClock.Register(freeCatSongSource);
        freeCatSongStartedForBuff = true;
        freeCatSongPausedByGameplay = false;
        freeCatSongSource.Play();

        if (IsGameplayPaused())
        {
            freeCatSongSource.Pause();
            freeCatSongPausedByGameplay = true;
        }
    }

    private void UpdateFreeCatSongPauseState()
    {
        // ====================== LA DEL WALKIE NO SE PAUSA ======================
        //
        // Cuando la canción del gato la está tocando el walkie-talkie, el
        // estado del gameplay no la toca: solo la tocan los controles del
        // propio aparato (ver `PlayerHeadphoneMusic`). Acá se le mandaba la
        // pausa del juego, que es exactamente lo que se vino a sacar.
        //
        // La otra rama —la fuente propia de este componente, cuando el
        // walkie no se hizo cargo— sigue igual que siempre: es otro sistema
        // de audio y no estaba en el pedido.
        if (freeCatSongManagedByHeadphones) return;
        if (!freeCatSongStartedForBuff || freeCatSongSource == null) return;

        if (IsGameplayPaused())
        {
            if (freeCatSongSource.isPlaying)
            {
                freeCatSongSource.Pause();
                freeCatSongPausedByGameplay = true;
            }
            return;
        }

        if (!freeCatSongPausedByGameplay) return;
        freeCatSongSource.UnPause();
        freeCatSongPausedByGameplay = false;
    }

    private static bool IsGameplayPaused()
    {
        return Time.timeScale <= 0f || GameplayTimeScale.EffectiveMultiplier <= 0f;
    }

    /// <summary>Apaga la musica del gato.
    ///
    /// ====================== CUANDO SE DESVANECE ======================
    ///
    /// Pedido: "cancion de trapped cat liberado debe quitarse con fade al
    /// acabarse el efecto del upgrade".
    ///
    /// Y SOLO AHI. El corte seco se queda para lo demas, porque no es lo
    /// mismo: cuando el efecto se acaba por su cuenta la cancion se despide,
    /// pero si el mago muere o el jugador le da a "Empezar de Nuevo", lo que
    /// sigue es la musica de la muerte o del menu — dejar la del gato
    /// desvaneciendose encima seria dos canciones peleandose.
    ///
    /// `fadeSeconds` en 0 es el corte de siempre.</summary>
    private void StopFreeCatSong(float fadeSeconds = 0f)
    {
        if (!freeCatSongStartedForBuff) return;

        if (freeCatSongManagedByHeadphones)
        {
            PlayerHeadphoneMusic.EndTrappedCatSong(fadeSeconds);
            freeCatSongManagedByHeadphones = false;
            freeCatSongStartedForBuff = false;
            freeCatSongPausedByGameplay = false;
            return;
        }

        if (freeCatSongSource != null)
        {
            GameObject musicObject = freeCatSongSource.gameObject;
            bool propio = musicObject != gameObject;

            // El que se apaga se encarga de su propio apagado: desde acá se
            // suelta la referencia en esta misma línea, así que no queda nadie
            // de este lado para ir bajándole el volumen (ver `AudioFadeOut`).
            if (propio && fadeSeconds > 0f)
            {
                AudioFadeOut.Begin(freeCatSongSource, fadeSeconds);
                freeCatSongSource = null;
                freeCatSongStartedForBuff = false;
                freeCatSongPausedByGameplay = false;
                return;
            }

            freeCatSongSource.Stop();
            freeCatSongSource.clip = null;
            freeCatSongSource = null;
            if (propio) Destroy(musicObject);
        }

        freeCatSongStartedForBuff = false;
        freeCatSongPausedByGameplay = false;
    }

    private void TakeSnapshot()
    {
        unlockSnapshot.Clear();
        levelSnapshot.Clear();

        foreach (SpecialAbilityType type in HackableAbilities)
        {
            unlockSnapshot[type] = AbilityPickup.IsUnlocked(type);
            if (AbilityUpgradeRegistry.HasUpgrade(type)) levelSnapshot[type] = AbilityUpgradeRegistry.GetLevel(type);
        }
    }

    private void Update()
    {
        if (remaining <= 0f)
        {
            StopFreeCatSong();
            return;
        }

        UpdateFreeCatSongPauseState();

        // EL RELOJ ESPERA A LOS GATOS, PERO LOS REGALOS NO.
        //
        // ====================== EL BUG QUE HABIA ======================
        //
        // Esto era `if (TrappedCat.AnyEscorting) return;` y cortaba el `Update`
        // ENTERO. La intencion era la correcta —que el buff no se gaste
        // mientras el gato acompaña— pero de paso congelaba los tres
        // temporizadores de regalos, que no tienen nada que ver con eso.
        //
        // De ese unico `return` salian los DOS sintomas que se reportaron, y
        // por eso se arreglan juntos:
        //
        // - **Minutos sin ninguna habilidad.** El gato acompaña entre 30
        //   segundos y 3 minutos (ver `TrappedCat.followDurationRange`), y en
        //   todo ese rato no se sorteaba nada. Justo mientras dura el premio.
        //
        // - **Rafagas de 5 o 6 de golpe.** `BeginInternal` deja los tres
        //   temporizadores en cero. Congelados durante toda la escolta, los
        //   tres vencen en el MISMO cuadro en cuanto el ultimo gato se va:
        //   stats, habilidades y mejoras caen juntas, y `RerollAbilities`
        //   presta de 3 a 7 habilidades de una (`lentAbilityCount`). Lo que el
        //   jugador veia no era una rafaga de mas: era la rafaga de siempre,
        //   toda amontonada al final en vez de repartida.
        //
        // Asi que la condicion se queda, pero rodeando SOLO a la cuenta
        // regresiva. Los sorteos corren desde el primer cuadro, que es lo que
        // el sistema siempre quiso hacer.
        //
        // No se toco ni `lentAbilityCount`, ni los intervalos, ni las rarezas:
        // el pedido era recuperar el comportamiento, no cambiarlo.
        if (!TrappedCat.AnyEscorting)
        {
            remaining -= Time.deltaTime;
            if (remaining <= 0f)
            {
                // El unico final que se despide con fade: se acabo el tiempo.
                Restore(FreeCatSongFadeSeconds);
                return;
            }
        }

        statTimer -= Time.deltaTime;
        if (statTimer <= 0f)
        {
            RerollStats();
            statTimer = Random.Range(statRerollInterval.x, statRerollInterval.y);
        }

        abilityTimer -= Time.deltaTime;
        if (abilityTimer <= 0f)
        {
            RerollAbilities();
            abilityTimer = Random.Range(abilityRerollInterval.x, abilityRerollInterval.y);
        }

        upgradeTimer -= Time.deltaTime;
        if (upgradeTimer <= 0f)
        {
            RerollUpgrades();
            upgradeTimer = Random.Range(upgradeRerollInterval.x, upgradeRerollInterval.y);
        }
    }

    /// <summary>Quita el regalo de stats anterior y da uno nuevo al azar. El
    /// orden importa: primero ClearStats (que resta los deltas guardados) y
    /// después los nuevos — si se sumara encima sin limpiar, en dos minutos
    /// de gato el jugador terminaría con números absurdos y la vuelta atrás
    /// no cerraría.</summary>
    private void RerollStats()
    {
        ClearStats();

        appliedMoveSpeed = Random.Range(moveSpeedRange.x, moveSpeedRange.y);
        appliedArrowDamage = Random.Range(arrowDamageRange.x, arrowDamageRange.y);
        appliedMeleeDamage = Random.Range(meleeDamageRange.x, meleeDamageRange.y + 1);
        appliedMeleeRange = Random.Range(meleeRangeRange.x, meleeRangeRange.y);
        appliedMeleeSpeed = Random.Range(meleeSpeedRange.x, meleeSpeedRange.y);
        appliedChargeSpeed = Random.Range(chargeSpeedRange.x, chargeSpeedRange.y);
        appliedCritChance = Random.Range(critChanceRange.x, critChanceRange.y);
        appliedLuck = Random.Range(luckRange.x, luckRange.y);

        if (playerController != null) playerController.IncreaseMoveSpeed(appliedMoveSpeed);
        if (playerAttack != null)
        {
            playerAttack.IncreaseDamage(appliedArrowDamage);
            playerAttack.IncreaseChargeSpeed(appliedChargeSpeed);
        }
        if (playerMelee != null)
        {
            playerMelee.IncreaseDamage(appliedMeleeDamage);
            playerMelee.IncreaseRange(appliedMeleeRange);
            playerMelee.IncreaseAttackSpeed(appliedMeleeSpeed);
        }

        // Crítico y suerte se leen EN VIVO desde PlayerProgress (ver
        // CritSystem.Roll y GoblinAI.DropLoot), así que mover el static ya
        // alcanza: no hay ningún componente al que avisarle.
        PlayerProgress.CritChanceBonus += appliedCritChance;
        PlayerProgress.ArrowChanceBonus += appliedLuck;

        if (CatRainOverlay.Instance != null) CatRainOverlay.Instance.Pulse();
    }

    /// <summary>Resta exactamente los mismos deltas que se sumaron y los deja
    /// en cero.</summary>
    private void ClearStats()
    {
        if (playerController != null) playerController.IncreaseMoveSpeed(-appliedMoveSpeed);
        if (playerAttack != null)
        {
            playerAttack.IncreaseDamage(-appliedArrowDamage);
            playerAttack.IncreaseChargeSpeed(-appliedChargeSpeed);
        }
        if (playerMelee != null)
        {
            playerMelee.IncreaseDamage(-appliedMeleeDamage);
            playerMelee.IncreaseRange(-appliedMeleeRange);
            playerMelee.IncreaseAttackSpeed(-appliedMeleeSpeed);
        }

        PlayerProgress.CritChanceBonus = Mathf.Max(0f, PlayerProgress.CritChanceBonus - appliedCritChance);
        PlayerProgress.ArrowChanceBonus = Mathf.Max(0f, PlayerProgress.ArrowChanceBonus - appliedLuck);

        appliedMoveSpeed = 0f;
        appliedArrowDamage = 0f;
        appliedMeleeDamage = 0;
        appliedMeleeRange = 0f;
        appliedMeleeSpeed = 0f;
        appliedChargeSpeed = 0f;
        appliedCritChance = 0f;
        appliedLuck = 0f;
    }

    /// <summary>El bonus de vida máxima va UNA SOLA VEZ al liberar al gato, y
    /// NO entra en los sorteos de `RerollStats` como el resto de los stats.
    /// Es a propósito, y vale explicarlo porque la versión obvia está mal:
    /// `IncreaseMaxHealth` sube el tope Y CURA por el mismo monto, mientras
    /// que `DecreaseMaxHealth` baja el tope pero (bien) no puede matar, así
    /// que solo recorta la vida actual si quedó por encima del nuevo tope. Con
    /// el bonus dentro del sorteo, cada vuelta era una curación gratis que no
    /// se devolvía: con un sorteo cada 3-6 segundos, tres minutos de gato
    /// regalaban más de 200 de vida y el jugador quedaba prácticamente
    /// inmortal — bastante más que el "un poquito más fácil" que se buscaba.
    /// Así es una sola curación al principio, que es lo que se siente como un
    /// premio por soltar al gato.</summary>
    private void ApplyLifeBonus()
    {
        if (playerHealth == null) return;

        appliedMaxHp = Random.Range(maxHpRange.x, maxHpRange.y + 1);
        playerHealth.IncreaseMaxHealth(appliedMaxHp);
    }

    private void ClearLifeBonus()
    {
        if (playerHealth != null && appliedMaxHp > 0) playerHealth.DecreaseMaxHealth(appliedMaxHp);
        appliedMaxHp = 0;
    }

    /// <summary>Devuelve todos los desbloqueos al snapshot y después presta
    /// un puñado nuevo al azar. Como las habilidades leen su flag EN VIVO en
    /// su propio Update (ej. `BoomerangAbility`, `OrbitalOrbsAbility`), esto
    /// se siente de inmediato y hasta las filas del HUD se prenden y apagan
    /// solas, sin tener que avisarle a nadie.</summary>
    private void RerollAbilities()
    {
        RestoreUnlocks();

        int count = Random.Range(lentAbilityCount.x, lentAbilityCount.y + 1);

        // Fisher-Yates sobre una copia, para no prestar dos veces la misma y
        // no tener que sortear "hasta que salga una que no tenga".
        List<SpecialAbilityType> pool = new List<SpecialAbilityType>(HackableAbilities);
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            SpecialAbilityType swap = pool[i];
            pool[i] = pool[j];
            pool[j] = swap;
        }

        for (int i = 0; i < count && i < pool.Count; i++)
        {
            AbilityPickup.SetUnlocked(pool[i], true);
        }

        if (CatRainOverlay.Instance != null) CatRainOverlay.Instance.Pulse();
    }

    /// <summary>Niveles de mejora al azar, nunca por debajo del que el
    /// jugador ya tenía comprado ("a partir del mínimo que tienes
    /// desbloqueado").</summary>
    private void RerollUpgrades()
    {
        foreach (KeyValuePair<SpecialAbilityType, int> entry in levelSnapshot)
        {
            int rolled = Random.Range(entry.Value, AbilityUpgradeRegistry.MaxLevel + 1);
            AbilityUpgradeRegistry.SetLevel(entry.Key, rolled);
        }
    }

    private void RestoreUnlocks()
    {
        foreach (KeyValuePair<SpecialAbilityType, bool> entry in unlockSnapshot)
        {
            AbilityPickup.SetUnlocked(entry.Key, entry.Value);
        }
    }

    private void RestoreUpgrades()
    {
        foreach (KeyValuePair<SpecialAbilityType, int> entry in levelSnapshot)
        {
            AbilityUpgradeRegistry.SetLevel(entry.Key, entry.Value);
        }
    }

    /// <summary>Devuelve los valores prestados y descarta el snapshot. La
    /// restauración debe ocurrir una sola vez: si se conserva el snapshot
    /// después de que vence el buff, una cancelación posterior (por ejemplo,
    /// al morir) podría borrar mejoras compradas desde entonces.</summary>
    /// <summary>Devuelve todo lo que el gato habia prestado.
    ///
    /// `songFadeSeconds` es lo que tarda la cancion en irse, y cada final
    /// trae el suyo: el efecto que llego a su fin se despide en
    /// `FreeCatSongFadeSeconds`, la muerte en `FreeCatSongDeathFadeSeconds`
    /// —mas corto, porque atras viene el menu— y el teardown en cero, porque
    /// ahi no queda nadie que pueda correr un fade.</summary>
    private void Restore(float songFadeSeconds = 0f)
    {
        remaining = 0f;
        StopFreeCatSong(songFadeSeconds);

        ClearStats();
        ClearLifeBonus();
        RestoreUnlocks();
        RestoreUpgrades();

        unlockSnapshot.Clear();
        levelSnapshot.Clear();
    }
}
