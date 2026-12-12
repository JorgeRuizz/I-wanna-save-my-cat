using UnityEngine;

/// <summary>
/// Baja el volumen de un `AudioSource` hasta cero y se lleva su objeto.
///
/// ====================== POR QUE VIVE APARTE ======================
///
/// Pedido: "canción de trapped cat liberado debe quitarse con fade al
/// acabarse el efecto del upgrade".
///
/// El dueño de la música —`LuckyCatBuff`— suelta la referencia en el mismo
/// momento en que el efecto termina: pone su campo en null y sigue con lo
/// suyo. Si el apagado viviera ahí, habría que mantener viva una referencia
/// a algo que ya no le pertenece, y cualquier cosa que reinicie el buff en
/// esos dos segundos lo cortaría a la mitad.
///
/// Acá el que se apaga es dueño de su propio apagado: se le pega al objeto de
/// la música, baja el volumen y se destruye solo.
///
/// ====================== CON EL RELOJ DE PARED ======================
///
/// Con `Time.deltaTime` un fade se congela si el juego se pausa, y lo que se
/// oiría es la canción clavada a medio bajar mientras el jugador mira un
/// menú. Pero si la fuente está EN PAUSA no avanza: ahí no hay nada sonando,
/// y seguir bajándole el volumen la haría volver muda.
/// </summary>
public class AudioFadeOut : MonoBehaviour
{
    private AudioSource source;
    private float seconds;
    private float startVolume;
    private float elapsed;
    private float stalled;

    /// <summary>Cuanto se le aguanta a una fuente que no suena antes de
    /// llevarsela igual. Sin esto, una pausa que nadie deshace —el dueno ya
    /// solto la referencia, no queda nadie para reanudarla— dejaria el objeto
    /// vivo y callado para siempre.</summary>
    private const float MaxStalledSeconds = 6f;

    /// <summary>Arranca el apagado. Si ya había uno, lo reemplaza.</summary>
    public static void Begin(AudioSource source, float seconds)
    {
        if (source == null) return;

        if (seconds <= 0.01f)
        {
            Destroy(source.gameObject);
            return;
        }

        // Si no esta sonando no hay nada que bajar.
        if (!source.isPlaying)
        {
            Destroy(source.gameObject);
            return;
        }

        AudioFadeOut fade = source.GetComponent<AudioFadeOut>();
        if (fade == null) fade = source.gameObject.AddComponent<AudioFadeOut>();

        fade.source = source;
        fade.seconds = seconds;
        fade.startVolume = source.volume;
        fade.elapsed = 0f;
        fade.stalled = 0f;
    }

    private void Update()
    {
        if (source == null)
        {
            Destroy(gameObject);
            return;
        }

        // En pausa no suena: dejarla bajar la devolvería muda. Pero no se
        // espera para siempre (ver `MaxStalledSeconds`).
        if (!source.isPlaying)
        {
            stalled += Time.unscaledDeltaTime;
            if (stalled > MaxStalledSeconds) Destroy(gameObject);
            return;
        }

        elapsed += Time.unscaledDeltaTime;

        float t = Mathf.Clamp01(elapsed / seconds);
        source.volume = startVolume * (1f - t);

        if (t < 1f) return;

        source.Stop();
        Destroy(gameObject);
    }
}
