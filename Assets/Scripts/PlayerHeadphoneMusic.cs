using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Música del comunicador. Después de la explicación del tutorial elige una
/// pista al azar de Resources/HeadphoneMusic/calm-01..05. Al rescatar un gato,
/// reutiliza FreeCatSong.mp3 como la segunda canción y la cruza con la anterior
/// en menos de un segundo. LuckyCatBuff devuelve la música relajante al terminar
/// su duración. Si los cinco MP3 aún no están, este sistema no reproduce nada y
/// LuckyCatBuff conserva su ruta de audio existente.
/// </summary>
public sealed class PlayerHeadphoneMusic : MonoBehaviour
{
    private const float CrossfadeSeconds = 0.9f;
    private const float MusicVolume = 0.28f;
    private static readonly string[] TrackPaths =
    {
        "HeadphoneMusic/calm-01", "HeadphoneMusic/calm-02",
        "HeadphoneMusic/calm-03", "HeadphoneMusic/calm-04",
        "HeadphoneMusic/calm-05"
    };

    private static PlayerHeadphoneMusic instance;

    private readonly List<AudioClip> relaxingTracks = new List<AudioClip>(5);
    private readonly AudioSource[] sources = new AudioSource[2];
    private int activeSource = -1;
    private int transitionVersion;
    private Coroutine transition;
    private AudioClip playlistClip;
    private float playlistTime;
    private bool playlistStarted;
    private bool catSongActive;
    private bool gameplayPaused;

    public static void StartAfterTutorial()
    {
        PlayerHeadphoneMusic music = GetOrCreate();
        if (music != null) music.BeginPlaylistIfAvailable();
    }

    /// <summary>True si el manager ya está reproduciendo la lista de audífonos
    /// y pudo hacerse cargo del tema de rescate. En caso contrario, la mejora
    /// del gato mantiene su AudioSource y su comportamiento previos.</summary>
    public static bool TryBeginTrappedCatSong(AudioClip clip)
    {
        return instance != null && instance.BeginTrappedCatSong(clip);
    }

    public static void EndTrappedCatSong(float fadeSeconds)
    {
        if (instance != null) instance.ReturnFromTrappedCatSong(fadeSeconds);
    }

    public static void SetTrappedCatSongPaused(bool paused)
    {
        if (instance != null) instance.SetGameplayPaused(paused);
    }

    private static PlayerHeadphoneMusic GetOrCreate()
    {
        if (instance != null) return instance;

        instance = FindObjectOfType<PlayerHeadphoneMusic>();
        if (instance != null) return instance;

        GameObject host = new GameObject("HeadphoneMusicManager");
        instance = host.AddComponent<PlayerHeadphoneMusic>();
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
        LoadRelaxingTracks();
        CreateSources();
    }

    private void Update()
    {
        bool shouldPause = Time.timeScale <= 0f
            || GameplayTimeScale.EffectiveMultiplier <= 0.0001f;
        if (shouldPause != gameplayPaused) SetGameplayPaused(shouldPause);
        if (gameplayPaused || !playlistStarted || catSongActive ||
            transition != null || activeSource < 0 || relaxingTracks.Count < 2)
            return;

        AudioSource current = sources[activeSource];
        if (current.clip != playlistClip || current.clip == null) return;
        if (current.isPlaying && current.clip.length - current.time > CrossfadeSeconds)
            return;

        int previous = relaxingTracks.IndexOf(playlistClip);
        int offset = Random.Range(1, relaxingTracks.Count);
        playlistClip = relaxingTracks[(previous + offset) % relaxingTracks.Count];
        playlistTime = 0f;
        CrossfadeTo(playlistClip, 0f, CrossfadeSeconds);
    }

    private void BeginPlaylistIfAvailable()
    {
        if (playlistStarted || relaxingTracks.Count == 0) return;

        playlistClip = relaxingTracks[Random.Range(0, relaxingTracks.Count)];
        playlistTime = 0f;
        playlistStarted = true;
        CrossfadeTo(playlistClip, playlistTime, CrossfadeSeconds);
    }

    private bool BeginTrappedCatSong(AudioClip clip)
    {
        if (clip == null || !playlistStarted) return false;
        if (catSongActive) return true;

        if (activeSource >= 0 && sources[activeSource].clip == playlistClip)
            playlistTime = sources[activeSource].time;

        catSongActive = true;
        CrossfadeTo(clip, 0f, CrossfadeSeconds);
        return true;
    }

    private void ReturnFromTrappedCatSong(float requestedFade)
    {
        if (!catSongActive) return;
        catSongActive = false;

        // El corte inmediato se conserva para muerte/reintento. Cuando el
        // efecto termina normalmente se devuelve la canción de audífonos.
        if (requestedFade <= 0f)
        {
            StopSources();
            playlistStarted = false;
            return;
        }

        if (playlistClip == null)
        {
            StopSources();
            playlistStarted = false;
            return;
        }

        CrossfadeTo(playlistClip, playlistTime,
            Mathf.Min(CrossfadeSeconds, requestedFade));
    }

    private void LoadRelaxingTracks()
    {
        relaxingTracks.Clear();
        for (int i = 0; i < TrackPaths.Length; i++)
        {
            AudioClip clip = Resources.Load<AudioClip>(TrackPaths[i]);
            if (clip != null) relaxingTracks.Add(clip);
        }
    }

    private void CreateSources()
    {
        for (int i = 0; i < sources.Length; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = false;
            source.volume = 0f;
            sources[i] = source;
        }
    }

    private void CrossfadeTo(AudioClip clip, float startTime, float seconds)
    {
        if (clip == null || sources[0] == null || sources[1] == null) return;

        if (transition != null)
        {
            StopCoroutine(transition);
            transition = null;
            KeepLouderSource();
        }

        int oldIndex = activeSource;
        int nextIndex = oldIndex < 0 ? 0 : 1 - oldIndex;
        AudioSource next = sources[nextIndex];
        next.Stop();
        next.clip = clip;
        next.loop = clip != playlistClip;
        next.volume = 0f;
        next.time = clip.length > 0f ? Mathf.Clamp(startTime, 0f, clip.length - 0.01f) : 0f;
        next.Play();
        if (gameplayPaused) next.Pause();

        int version = ++transitionVersion;
        if (seconds <= 0.01f)
        {
            if (oldIndex >= 0)
            {
                sources[oldIndex].Stop();
                sources[oldIndex].volume = 0f;
            }
            next.volume = MusicVolume;
            activeSource = nextIndex;
            return;
        }

        float oldVolume = oldIndex >= 0 ? sources[oldIndex].volume : 0f;
        transition = StartCoroutine(CrossfadeRoutine(oldIndex, nextIndex,
            oldVolume, seconds, version));
    }

    private IEnumerator CrossfadeRoutine(int oldIndex, int nextIndex,
        float oldVolume, float seconds, int version)
    {
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            if (version != transitionVersion) yield break;
            if (gameplayPaused) { yield return null; continue; }

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / seconds);
            sources[nextIndex].volume = Mathf.Lerp(0f, MusicVolume, t);
            if (oldIndex >= 0)
                sources[oldIndex].volume = Mathf.Lerp(oldVolume, 0f, t);
            yield return null;
        }

        sources[nextIndex].volume = MusicVolume;
        if (oldIndex >= 0)
        {
            sources[oldIndex].Stop();
            sources[oldIndex].volume = 0f;
        }

        activeSource = nextIndex;
        transition = null;
    }

    private void KeepLouderSource()
    {
        int winner = sources[0].volume >= sources[1].volume ? 0 : 1;
        int loser = 1 - winner;
        sources[loser].Stop();
        sources[loser].volume = 0f;
        activeSource = winner;
    }

    private void SetGameplayPaused(bool paused)
    {
        if (gameplayPaused == paused) return;
        gameplayPaused = paused;
        for (int i = 0; i < sources.Length; i++)
        {
            if (sources[i] == null) continue;
            if (paused)
            {
                if (sources[i].isPlaying) sources[i].Pause();
            }
            else if (sources[i].clip != null)
            {
                sources[i].UnPause();
            }
        }
    }

    private void StopSources()
    {
        transitionVersion++;
        if (transition != null)
        {
            StopCoroutine(transition);
            transition = null;
        }

        for (int i = 0; i < sources.Length; i++)
        {
            if (sources[i] == null) continue;
            sources[i].Stop();
            sources[i].clip = null;
            sources[i].volume = 0f;
        }
        activeSource = -1;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
