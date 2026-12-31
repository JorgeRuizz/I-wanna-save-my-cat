using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// El interruptor de los EFECTOS: golpes, arco y látigo. No la música.
///
/// ====================== EL PEDIDO ======================
///
/// "En menú hay que añadir a un lado del botón silenciar walkie talkie, otro
/// para mutear sonidos".
///
/// Son dos interruptores distintos a propósito y no uno solo: el walkie es la
/// radio —una canción de fondo que se elige y que se puede querer escuchar—, y
/// esto son los golpes. Quien baja uno casi nunca quiere bajar el otro: el que
/// está harto del chasquido del látigo no quiere quedarse sin música, y el que
/// quiere su propia playlist no quiere pelear en silencio.
///
/// ====================== POR QUE APAGA ALTAVOCES Y NO LLAMADAS ======================
///
/// Lo fácil sería un `if (Muted) return;` adentro de cada `Play`, pero eso solo
/// evita sonidos NUEVOS: un chasquido que ya empezó —y el del látigo dura más
/// de un segundo— seguiría sonando después de apretar el botón, que es
/// justamente el momento en que el jugador quiere silencio.
///
/// Con `AudioSource.mute` el que está sonando se calla en el acto. Y como cada
/// sistema de sonido arma su altavoz una sola vez y lo deja vivo
/// (`DontDestroyOnLoad`), basta con que cada uno se anote acá al nacer.
///
/// ====================== POR QUE NO `AudioListener.volume` ======================
///
/// Porque apagaría TAMBIÉN la radio, la canción del gato y la de las ruletas:
/// sería el botón del walkie y este botón a la vez, y entonces no harían falta
/// dos. El micrófono se deja en paz y se apagan los altavoces que son de
/// efectos, uno por uno.
///
/// ====================== Y SE ACUERDA ======================
///
/// En `PlayerPrefs`, como la pantalla completa (ver `FullscreenToggle`): quien
/// apagó los efectos los apagó porque le molestan, y volvérselos a prender en
/// la partida siguiente sería hacerle apretar el mismo botón para siempre.
/// </summary>
public static class SoundMute
{
    private const string PrefKey = "SonidosSilenciados";

    /// <summary>Los altavoces de efectos que hay que callar. Son tres —golpes,
    /// arco y látigo— y la lista existe para que el cuarto no tenga que tocar
    /// este archivo: le alcanza con llamar a `Register`.</summary>
    private static readonly List<AudioSource> speakers = new List<AudioSource>();

    private static bool loaded;
    private static bool muted;

    public static bool Muted
    {
        get
        {
            if (!loaded)
            {
                muted = PlayerPrefs.GetInt(PrefKey, 0) == 1;
                loaded = true;
            }

            return muted;
        }
    }

    public static void Toggle()
    {
        bool next = !Muted;

        muted = next;
        loaded = true;

        PlayerPrefs.SetInt(PrefKey, next ? 1 : 0);
        PlayerPrefs.Save();

        Apply();
    }

    /// <summary>Un sistema de sonido anota su altavoz. Devuelve el mismo que le
    /// pasaron para poder encadenarlo con el `return` de quien lo arma.</summary>
    public static AudioSource Register(AudioSource source)
    {
        if (source == null) return null;

        if (!speakers.Contains(source)) speakers.Add(source);
        source.mute = Muted;

        return source;
    }

    private static void Apply()
    {
        // De atrás para adelante porque va sacando: un altavoz destruido (un
        // cambio de escena que se llevó el objeto por delante) deja un hueco
        // que nadie más limpiaría, y `List` corre los índices al borrar.
        for (int i = speakers.Count - 1; i >= 0; i--)
        {
            AudioSource speaker = speakers[i];

            if (speaker == null)
            {
                speakers.RemoveAt(i);
                continue;
            }

            speaker.mute = muted;
        }
    }
}
