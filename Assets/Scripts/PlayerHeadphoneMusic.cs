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
    private const float MusicVolume = 0.28f;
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
    private float catFadeSeconds = CrossfadeSeconds;

    internal int TrackCount => tracks.Length;
    internal int TrackIndex => trackIndex;
    internal bool RadioPaused { get; private set; }
    internal bool CatSongActive { get; private set; }
    internal AudioClip CurrentTrack => trackIndex >= 0 ? tracks[trackIndex] : null;
    internal float TrackPosition => radio.clip == null ? 0f
        : (CatSongActive ? bookmarkSamples : radio.timeSamples) / (float)radio.clip.frequency;

    public static void StartAfterTutorial()
    {
        PlayerHeadphoneMusic music = GetOrCreate();
        if (music.trackIndex >= 0 || music.TrackCount == 0) return;
        if (music.CatSongActive) music.autoStartPending = true;
        else music.StartTrack(0);
    }

    public static bool TryBeginTrappedCatSong(AudioClip clip)
    {
        if (clip == null) return false;
        GetOrCreate().BeginTrappedCatSong(clip);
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

    private void StartTrack(int index)
    {
        trackIndex = index;
        radio.Stop();
        radio.clip = CurrentTrack;
        radio.volume = 0f;
        radio.Play();
        radioPlaying = true;
        SyncTransport();
    }

    private void BeginTrappedCatSong(AudioClip clip)
    {
        if (CatSongActive) return;

        bookmarkSamples = radio.clip != null ? radio.timeSamples : 0;
        radioHeldForCat = false;
        CatSongActive = true;
        catFadeSeconds = CrossfadeSeconds;
        cat.Stop();
        cat.clip = clip;
        cat.volume = 0f;
        cat.Play();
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
            if (CurrentTrack == null && TrackCount > 0) StartTrack(0);
        }
        SyncTransport();
    }

    private void Update()
    {
        // EN TIEMPO SIN ESCALAR Y SIN PREGUNTAR POR LA PAUSA. Con el mundo
        // detenido los fundidos siguen corriendo y la pista sigue avanzando:
        // es lo que hace que abrir un menú no se oiga.
        float step = Time.unscaledDeltaTime * MusicVolume;
        float radioTarget = CatSongActive || RadioPaused ? 0f : MusicVolume;
        radio.volume = Mathf.MoveTowards(radio.volume, radioTarget, step / CrossfadeSeconds);
        if (CatSongActive && radio.volume <= 0f) HoldRadioAtBookmark();

        if (cat.clip != null)
        {
            cat.volume = Mathf.MoveTowards(cat.volume, CatSongActive ? MusicVolume : 0f,
                step / catFadeSeconds);
            if (!CatSongActive && cat.volume <= 0f) StopCatSource();
        }

        if (!CatSongActive && !RadioPaused && CurrentTrack != null &&
            radio.clip.loadState != AudioDataLoadState.Loading && !radio.isPlaying)
            StepTrack(1);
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
        SyncSource(radio, !RadioPaused && !radioHeldForCat, ref radioPlaying);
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
