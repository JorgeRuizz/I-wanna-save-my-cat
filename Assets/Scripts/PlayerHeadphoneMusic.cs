using System;
using UnityEngine;

/// <summary>Radio del cinturón y prioridad musical del gato rescatado.
///
/// ====================== LA MUSICA NO SE PAUSA CON EL JUEGO ======================
///
/// Pedido: "una vez iniciada la música del Walkie-Talkie, debe continuar
/// reproduciéndose sin interrupciones, incluso cuando el juego entre en
/// estado de pausa (...) únicamente puede detenerse, pausarse o cambiar de
/// volumen mediante los controles de audio de la propia interfaz del
/// Walkie-Talkie".
///
/// Antes este componente miraba el reloj del juego: tenía un `gameplayPaused`
/// que salía de `Time.timeScale` y de `GameplayTimeScale`, y con eso llamaba
/// a `AudioSource.Pause()`. O sea que la música se cortaba con TODO lo que
/// detiene el gameplay — el menú, la Tienda, un diálogo del Gato, un
/// minijuego del libro, la ruleta, el tutorial— que en este juego es
/// constante. Y encima el `Update` se iba temprano mientras durara la pausa,
/// así que un fundido a medio camino se quedaba congelado ahí.
///
/// Ahora no hay reloj del juego en este archivo. Lo único que decide si el
/// transporte suena es lo que el jugador tocó en el aparato:
///
///   - `RadioPaused`, que es su botón de play/pausa, y
///   - `radioHeldForCat`, que es la canción del gato rescatado teniendo
///     prioridad — una decisión musical, no una pausa del juego.
///
/// LOS FUNDIDOS YA ANDABAN EN TIEMPO SIN ESCALAR (`Time.unscaledDeltaTime`),
/// así que al sacar la salida temprana del `Update` siguen corriendo con el
/// mundo detenido, que es lo que hace que abrir un menú a mitad de un cruce
/// entre pistas no deje el cruce colgado.
///
/// EL VOLUMEN ES UNA CONSTANTE y el aparato no tiene control de volumen ni
/// de silencio: sus botones son pista anterior, play/pausa, pista siguiente
/// y elegir pista de la lista (ver `WalkieTalkiePanel`).</summary>
public sealed class PlayerHeadphoneMusic : MonoBehaviour
{
    private const float CrossfadeSeconds = 0.9f;
    private const float TutorialFadeSeconds = 12f;

    // ====================== EL VOLUMEN LO PONE EL JUGADOR ======================
    //
    // Pedido: "agregar un control deslizante que permita ajustar el volumen
    // de 0% a 100%, aplicando los cambios inmediatamente durante la
    // reproduccion, sin reiniciar ni interrumpir la cancion".
    //
    // Era una constante de 0.28. Ahora `Volume` es la posicion de la palanca,
    // de 0 a 1, y lo que sale por el altavoz es esa posicion por `FullVolume`.
    //
    // EL TOPE NO ES 1 Y HAY DOS MOTIVOS. El golpe mas fuerte del juego suena
    // a 0.7 (ver `HitSound.HitVolume`): una radio al 1.0 se lo come, y el que
    // sube la musica no esta pidiendo dejar de oir el combate. Y mas alla del
    // doble de lo que sonaba deja de ser el mismo juego mas fuerte.
    //
    // Con 0.56, la palanca de fabrica cae JUSTO EN EL MEDIO: el que nunca la
    // toca oye lo de siempre, y tiene tanto para subir como para bajar.
    private const float FullVolume = 0.56f;

    /// <summary>Donde arranca la palanca: exactamente los 0.28 de siempre,
    /// para que quien nunca la toque oiga lo mismo que antes.</summary>
    private const float DefaultVolume = 0.28f / FullVolume;
    private const string TrackResourcePath = "HeadphoneMusic/FromOpus";

    private static PlayerHeadphoneMusic instance;
    private AudioClip[] tracks = Array.Empty<AudioClip>();
    private AudioSource radio;
    private AudioSource cat;
    private int trackIndex = -1;
    private int bookmarkSamples;
    private bool radioPlaying;
    private bool catPlaying;
    private bool radioHeldForCat;
    private bool autoStartPending;
    private bool tutorialStartPending;
    private float tutorialFadeRemaining;
    private float catFadeSeconds = CrossfadeSeconds;
    private float volume = DefaultVolume;

    /// <summary>La posicion de la palanca, de 0 a 1.
    ///
    /// Se aplica sin tocar el transporte: el bucle lleva el volumen real
    /// hasta aca con el mismo movimiento con el que hace los fundidos, asi
    /// que mover la palanca no reinicia ni corta nada.</summary>
    internal float Volume
    {
        get { return volume; }
        set
        {
            volume = Mathf.Clamp01(value);
            tutorialFadeRemaining = 0f;
        }
    }

    internal float RadioVolumeDisplay => volume * (1f - tutorialFadeRemaining / TutorialFadeSeconds);

    /// <summary>Silencio, sin parar la cancion. Al quitarlo vuelve al mismo
    /// volumen que habia: el silencio no mueve la palanca.</summary>
    internal bool Muted { get; set; }

    internal static bool RadioMuted => instance != null && instance.Muted;
    internal static void ToggleRadioMute()
    {
        PlayerHeadphoneMusic radio = GetOrCreate();
        radio.Muted = !radio.Muted;
    }

    /// <summary>Si al terminar una cancion sigue otra al azar en vez de la
    /// siguiente de la lista.</summary>
    internal bool Shuffle { get; set; }

    // El silencio del walkie afecta solo a la radio. La canción del gato
    // conserva el volumen elegido aunque la radio esté silenciada.
    private float CatTargetVolume => volume * FullVolume;

    internal int TrackCount => tracks.Length;
    internal int TrackIndex => trackIndex;
    internal bool RadioPaused { get; private set; }
    internal bool CatSongActive { get; private set; }
    internal AudioClip CurrentTrack => trackIndex >= 0 ? tracks[trackIndex] : null;
    internal float TrackPosition => radio.clip == null ? 0f
        : (CatSongActive ? bookmarkSamples : radio.timeSamples) / (float)radio.clip.frequency;

    internal static void UnlockFromTutorial()
    {
        if (TutorialProgress.WalkieTalkieAvailable) return;

        TutorialProgress.MarkWalkieTalkieIntroduced();
        PlayerHeadphoneMusic music = GetOrCreate();
        if (music.TrackCount == 0) return;

        if (music.CatSongActive)
        {
            music.autoStartPending = true;
            music.tutorialStartPending = true;
        }
        else
        {
            music.StartTrack(music.RandomTrack(), true);
        }
    }

    public static void StartAfterTutorial()
    {
        PlayerHeadphoneMusic music = GetOrCreate();
        if (music.trackIndex >= 0 || music.TrackCount == 0) return;
        if (music.CatSongActive) music.autoStartPending = true;
        else music.StartTrack(music.RandomTrack());
    }

    /// <summary>Una cancion al azar que no sea la que esta sonando.
    ///
    /// Pedido: "al iniciar una partida, seleccionar automaticamente una
    /// cancion aleatoria; evitar que siempre comience con la misma" y
    /// "evitar reproducir inmediatamente la misma que acaba de terminar,
    /// siempre que haya otras disponibles".
    ///
    /// SE SORTEA ENTRE LAS OTRAS, no se sortea y se vuelve a tirar si
    /// repite: tirar de nuevo puede repetir muchas veces seguidas y con una
    /// sola cancion no termina nunca. Acá se elige entre las `n-1` que no
    /// son la actual y después se corre el indice, que no puede repetir y
    /// siempre termina.</summary>
    private int RandomTrack()
    {
        if (TrackCount <= 1) return 0;
        if (trackIndex < 0) return UnityEngine.Random.Range(0, TrackCount);

        int pick = UnityEngine.Random.Range(0, TrackCount - 1);
        return pick >= trackIndex ? pick + 1 : pick;
    }

    public static bool TryBeginTrappedCatSong(AudioClip clip)
    {
        return TryBeginTrappedCatSong(clip, 0f);
    }

    /// <summary>La misma canción, pero entrando por donde se le pida.
    ///
    /// EL RESCATE ENTRA EN CERO y la ruleta no (ver `RouletteSong`): la del
    /// gato es el premio de una escena y tiene que sonar entera desde el
    /// principio; la de la ruleta se oye diez segundos por tirada, y entrando
    /// siempre por el mismo compás se vuelve previsible a la tercera.</summary>
    public static bool TryBeginTrappedCatSong(AudioClip clip, float startSeconds)
    {
        if (clip == null) return false;
        GetOrCreate().BeginTrappedCatSong(clip, startSeconds);
        return true;
    }

    public static void EndTrappedCatSong(float fadeSeconds)
    {
        if (instance != null) instance.ReturnFromTrappedCatSong(fadeSeconds);
    }

    internal static PlayerHeadphoneMusic GetOrCreate()
    {
        if (instance == null)
            instance = new GameObject("WalkieTalkieMusic").AddComponent<PlayerHeadphoneMusic>();
        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        tracks = Resources.LoadAll<AudioClip>(TrackResourcePath);
        Array.Sort(tracks, (left, right) => StringComparer.OrdinalIgnoreCase.Compare(left.name, right.name));
        radio = CreateSource(false);
        cat = CreateSource(true);
    }

    internal string TrackFileNameAt(int index) => tracks[index].name + ".opus";

    internal string TrackNameAt(int index)
    {
        return tracks[index].name.Replace('_', ' ');
    }

    internal void SelectTrack(int index)
    {
        if (CatSongActive || index < 0 || index >= tracks.Length) return;
        RadioPaused = false;
        StartTrack(index);
    }

    internal void StepTrack(int direction)
    {
        if (CatSongActive || TrackCount == 0) return;
        int next = trackIndex < 0 ? direction < 0 ? TrackCount - 1 : 0
            : (trackIndex + direction + TrackCount) % TrackCount;
        StartTrack(next);
    }

    internal void ToggleRadioPause()
    {
        if (CatSongActive || TrackCount == 0) return;
        if (CurrentTrack == null)
        {
            StartTrack(0);
            return;
        }

        RadioPaused = !RadioPaused;
        SyncTransport();
    }

    private void StartTrack(int index, bool tutorialFade = false)
    {
        tutorialFadeRemaining = tutorialFade ? TutorialFadeSeconds : 0f;
        if (tutorialFade)
        {
            volume = 1f;
            RadioPaused = false;
        }

        trackIndex = index;
        radio.Stop();
        radio.clip = CurrentTrack;
        radio.volume = 0f;
        radio.Play();
        radioPlaying = true;
        SyncTransport();
    }

    private void BeginTrappedCatSong(AudioClip clip, float startSeconds = 0f)
    {
        if (CatSongActive) return;

        // ====================== ESTA CANCION ES UN RELOJ ======================
        //
        // Por este canal pasan las dos canciones que miden algo que esta
        // pasando en el juego: la del gato atrapado y la de "Proyectada", que
        // dura exactamente lo que dura su chorro (ver `ProjectedBeamAbility`).
        //
        // Una cancion que mide un efecto tiene que correr al mismo reloj que
        // el efecto: con el mundo en camara lenta por un minijuego, el chorro
        // se arrastra y la cancion tiene que arrastrarse con el. Y con el juego
        // en pausa, las dos se detienen. Ver `GameplaySongClock`.
        //
        // La radio NO entra: es musica de fondo, no mide nada, y el jugador la
        // maneja con los botones del walkie.
        GameplaySongClock.Register(cat);

        bookmarkSamples = radio.clip != null ? radio.timeSamples : 0;
        radioHeldForCat = false;
        CatSongActive = true;
        catFadeSeconds = CrossfadeSeconds;
        cat.Stop();
        cat.clip = clip;
        cat.volume = 0f;
        cat.Play();

        // DESPUES del Play: con la fuente parada, `timeSamples` no se puede
        // escribir y Unity lo descarta en silencio. Se recorta al último
        // sample valido para que un clip corto con un punto de entrada
        // grande no quede fuera de rango.
        if (startSeconds > 0f && clip.length > 0f)
        {
            cat.timeSamples = Mathf.Clamp(
                Mathf.RoundToInt(startSeconds * clip.frequency), 0,
                Mathf.Max(0, clip.samples - 1));
        }
        catPlaying = true;
        if (radio.volume <= 0f || RadioPaused) HoldRadioAtBookmark();
        SyncTransport();
    }

    private void HoldRadioAtBookmark()
    {
        if (radioHeldForCat) return;

        radioHeldForCat = true;
        SyncSource(radio, false, ref radioPlaying);
        if (radio.clip != null)
            radio.timeSamples = Mathf.Clamp(bookmarkSamples, 0, Mathf.Max(0, radio.clip.samples - 1));
    }

    private void ReturnFromTrappedCatSong(float requestedFade)
    {
        if (!CatSongActive) return;

        HoldRadioAtBookmark();
        CatSongActive = false;
        radioHeldForCat = false;
        if (requestedFade <= 0f || cat.volume <= 0f) StopCatSource();
        else catFadeSeconds = Mathf.Min(CrossfadeSeconds, requestedFade);

        if (autoStartPending)
        {
            autoStartPending = false;
            bool tutorialFade = tutorialStartPending;
            tutorialStartPending = false;
            if (TrackCount > 0 && (tutorialFade || CurrentTrack == null))
                StartTrack(RandomTrack(), tutorialFade);
        }
        SyncTransport();
    }

    private void Update()
    {
        // EN TIEMPO SIN ESCALAR Y SIN PREGUNTAR POR LA PAUSA. Con el mundo
        // detenido los fundidos siguen corriendo y la pista sigue avanzando:
        // es lo que hace que abrir un menú no se oiga.
        // EL PASO DEL FUNDIDO NO DEPENDE DEL VOLUMEN ELEGIDO. Si dependiera,
        // con la palanca en cero el paso seria cero y el volumen no se
        // moveria nunca — la radio se quedaria muda incluso al volver a
        // subirla. Con el tope como referencia, un fundido siempre tarda lo
        // mismo.
        float dt = Time.unscaledDeltaTime;
        float step = dt * FullVolume;
        bool radioAvailable = TutorialProgress.WalkieTalkieAvailable;
        SyncSource(radio, radioAvailable && !RadioPaused && !radioHeldForCat, ref radioPlaying);

        if (tutorialFadeRemaining > 0f && radioAvailable && radio.isPlaying && !CatSongActive)
            tutorialFadeRemaining = Mathf.Max(0f, tutorialFadeRemaining - dt);

        float radioTarget = radioAvailable && !CatSongActive && !RadioPaused && !Muted
            ? RadioVolumeDisplay * FullVolume
            : 0f;
        radio.volume = Mathf.MoveTowards(radio.volume, radioTarget, step / CrossfadeSeconds);
        if (CatSongActive && radio.volume <= 0f) HoldRadioAtBookmark();

        if (cat.clip != null)
        {
            cat.volume = Mathf.MoveTowards(cat.volume, CatSongActive ? CatTargetVolume : 0f,
                step / catFadeSeconds);
            if (!CatSongActive && cat.volume <= 0f) StopCatSource();
        }

        // ====================== LA QUE SIGUE, O UNA AL AZAR ======================
        //
        // Con el azar apagado, la siguiente de la lista como siempre.
        if (radioAvailable && !CatSongActive && !RadioPaused && CurrentTrack != null &&
            radio.clip.loadState != AudioDataLoadState.Loading && !radio.isPlaying)
        {
            if (Shuffle) StartTrack(RandomTrack());
            else StepTrack(1);
        }
    }

    private void StopCatSource()
    {
        cat.Stop();
        cat.clip = null;
        cat.volume = 0f;
        catPlaying = false;
    }

    /// <summary>Pone a sonar o detiene cada fuente según lo que el jugador
    /// pidió, y nada más.
    ///
    /// Las dos condiciones que quedan son suyas: `RadioPaused` es su botón de
    /// pausa, y `radioHeldForCat` es la radio cediéndole el turno a la
    /// canción del gato rescatado. El estado del juego no entra acá — ver el
    /// comentario de la clase.</summary>
    private void SyncTransport()
    {
        SyncSource(radio, TutorialProgress.WalkieTalkieAvailable && !RadioPaused && !radioHeldForCat, ref radioPlaying);
        SyncSource(cat, true, ref catPlaying);
    }

    private static void SyncSource(AudioSource source, bool play, ref bool running)
    {
        if (source.clip == null || running == play) return;
        running = play;
        if (play) source.UnPause();
        else source.Pause();
    }

    private AudioSource CreateSource(bool loop)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        source.volume = 0f;
        return source;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
