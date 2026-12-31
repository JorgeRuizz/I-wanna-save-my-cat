using UnityEngine;

/// <summary>
/// La canción de la fiesta del gato, prestada a las dos ruletas mientras giran.
///
/// ====================== EL PEDIDO ======================
///
/// "Cuando player decide tirar de alguna de estas 2 ruletas, solo durante la
/// animación de la ruleta deberás reproducir la misma canción que se reproduce
/// cuando se rescata a gato (...) la misma canción pero de forma random elegir
/// un punto de comienzo (...) antes de girar la ruleta, el primer segundo que
/// se mutee la canción que ya se tiene (...) y con fade para no sentir de golpe
/// el cambio."
///
/// ====================== NO HAY MECANISMO NUEVO ======================
///
/// `PlayerHeadphoneMusic` ya sabe hacer exactamente esto: `TryBeginTrappedCatSong`
/// baja la radio con un crossfade, se guarda por qué compás iba y le deja el
/// aire a la canción del gato; `EndTrappedCatSong` la devuelve al mismo punto.
/// Es lo que pasa al rescatar un gato, y es lo que se pidió que pase al girar.
///
/// Lo único que había que agregar es DÓNDE EMPIEZA. La canción del rescate
/// arranca siempre en cero porque es el premio de una escena; una ruleta que
/// suena igual cada vez se vuelve previsible a la tercera tirada. Entrar por un
/// punto al azar hace que cada giro tenga su propio pedazo de música.
///
/// ====================== POR QUE NO EMPIEZA EN CUALQUIER PUNTO ======================
///
/// Se descarta el final: si el azar cayera a dos segundos del cierre, la
/// canción se acabaría a mitad del giro y la ruleta terminaría en silencio —
/// que es peor que no haber puesto música. Se reserva una cola del largo de un
/// giro entero más su margen (ver `TailReserve`).
///
/// ====================== Y CUENTA CUANTOS LA PIDEN ======================
///
/// Las dos ruletas viven en el mismo libro y el jugador puede pasar de una
/// pestaña a la otra. Con un bool, la primera que terminara apagaría la música
/// de la otra. Con el contador, la canción se va cuando se va la última.
/// </summary>
public static class RouletteSong
{
    /// <summary>Lo que se espera desde que se pide el giro hasta que la rueda
    /// se mueve, para que el cambio de canción no llegue de golpe.
    ///
    /// UN SEGUNDO Y CUARTO, no uno: el crossfade de `PlayerHeadphoneMusic` dura
    /// 0,9 s, y parar exactamente ahí deja que el último suspiro de la canción
    /// vieja se oiga por debajo del primer compás de la nueva. Con 1,25 el
    /// relevo está terminado y sobra un cuarto de segundo de respiro — que
    /// además hace de anticipación: la rueda arranca cuando la música ya está,
    /// y eso se lee como que la música la empuja.</summary>
    public const float LeadInSeconds = 1.25f;

    /// <summary>Lo que se reserva al final de la canción para no entrar por
    /// ahí. Un giro largo de la ruleta de cartas es de unos diez segundos
    /// (`AutoStop` más el frenado); veinte deja margen de sobra.</summary>
    private const float TailReserve = 20f;

    /// <summary>Con qué suavidad se devuelve la música de antes. Más corto que
    /// la entrada a propósito: al terminar el giro el jugador está mirando la
    /// carta que le tocó, y una vuelta lenta de la radio por debajo distrae.</summary>
    private const float ReturnFadeSeconds = 0.6f;

    private static AudioClip clip;
    private static int holders;

    /// <summary>Si ahora mismo hay alguna ruleta sonando.</summary>
    public static bool Playing => holders > 0;

    /// <summary>Arranca la canción en un punto al azar. Devuelve cuánto hay que
    /// esperar antes de mover la rueda; si no hubo canción que poner, cero —
    /// sin música no hay nada que fundir, y hacer esperar al jugador un segundo
    /// y cuarto mirando una rueda quieta sería un castigo por un archivo que
    /// falta.</summary>
    public static float Begin()
    {
        if (holders > 0)
        {
            // Ya está sonando: la segunda ruleta se suma sin reiniciar nada.
            holders++;
            return 0f;
        }

        if (clip == null) clip = Resources.Load<AudioClip>("FreeCatSong");
        if (clip == null) return 0f;

        float usable = Mathf.Max(0f, clip.length - TailReserve);
        float from = usable > 1f ? Random.Range(0f, usable) : 0f;

        if (!PlayerHeadphoneMusic.TryBeginTrappedCatSong(clip, from)) return 0f;

        holders++;
        return LeadInSeconds;
    }

    /// <summary>Devuelve la música de antes. Seguro de llamar de más: si nadie
    /// la había pedido, no hace nada.</summary>
    public static void End()
    {
        if (holders <= 0) return;

        holders--;
        if (holders > 0) return;

        PlayerHeadphoneMusic.EndTrappedCatSong(ReturnFadeSeconds);
    }

    /// <summary>Al cerrar el libro o cambiar de nivel con una ruleta a medio
    /// girar, la cuenta vieja sobreviviría y la canción se quedaría puesta.</summary>
    public static void Forget()
    {
        if (holders <= 0) return;

        holders = 0;
        PlayerHeadphoneMusic.EndTrappedCatSong(ReturnFadeSeconds);
    }
}
