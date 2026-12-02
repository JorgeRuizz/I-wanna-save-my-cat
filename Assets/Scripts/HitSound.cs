using UnityEngine;

/// <summary>
/// El golpe general se sintetiza por código; los impactos de flecha usan
/// `Resources/arrow-hit.mp3`.
///
/// ====================== POR QUÉ SINTETIZADO ======================
///
/// Los golpes generales todavía usan este sonido sintetizado. Las flechas
/// tienen su clip propio y entran por `PlayArrowHit`, sin reemplazar los golpes
/// de daga, enemigos, cajas u otros objetos.
///
/// Y se crea igual que todo lo demás acá: por código. Los sprites de este juego
/// se dibujan píxel a píxel en `*SpriteFactory`, así que un clip generado
/// muestra a muestra es la misma idea aplicada al oído. La ventaja concreta es
/// la misma, además: los parámetros quedan a la vista y se afinan cambiando un
/// número, sin volver a exportar un archivo.
///
/// ====================== CÓMO SE ARMA UN GOLPE ======================
///
/// Un impacto contundente son tres cosas a la vez, y ninguna dura nada:
///
///   1. UN CHASQUIDO de ruido blanco al principio, cortísimo. Es el "tac" del
///      contacto — lo que dice que dos cosas se tocaron.
///   2. UN CUERPO grave que baja de tono mientras se apaga. Es el peso: sin
///      esto el golpe suena a clic de ratón.
///   3. UN APAGADO RÁPIDO, exponencial. Un impacto no tiene cola; si la
///      tuviera sonaría a campana.
///
/// Es la receta de un golpe de madera/cuero, que es la sensación pedida —
/// parecida a la de Minecraft sin ser la de Minecraft: aquella es más seca y
/// más aguda, con el cuerpo casi ausente. Acá el cuerpo pesa más y el chasquido
/// es más corto.
///
/// ====================== NO SE PUEDE OÍR DESDE ACÁ ======================
///
/// Y hay que decirlo: no tengo forma de escuchar el resultado, así que los
/// números de abajo son una receta razonada, no una afinada de oído. Los cuatro
/// que importan están arriba del todo y comentados uno por uno para que
/// moverlos sea cuestión de un número.
/// </summary>
public static class HitSound
{
    /// <summary>Cuánto dura todo, en segundos. Muy corto a propósito: un golpe
    /// que dura más de un parpadeo deja de leerse como impacto.</summary>
    private const float Duration = 0.12f;

    /// <summary>Qué tan rápido se apaga. Más alto, más seco.</summary>
    private const float Decay = 38f;

    /// <summary>De qué tono a qué tono cae el cuerpo, en hercios. Grave porque
    /// es lo que le da peso; la caída es lo que lo hace sonar a golpe y no a
    /// nota.</summary>
    private const float BodyStartHz = 190f;
    private const float BodyEndHz = 55f;

    /// <summary>Cuánto del total es el chasquido inicial de ruido. Un décimo:
    /// lo justo para que se oiga el contacto.</summary>
    private const float ClickPortion = 0.1f;

    /// <summary>Cuánto pesa el ruido contra el cuerpo grave.</summary>
    private const float ClickLevel = 0.55f;
    private const float BodyLevel = 0.75f;

    private const int SampleRate = 44100;

    private static AudioClip clip;
    private static AudioClip arrowHitClip;
    private static AudioSource source;

    /// <summary>Suena un golpe. `strength` de 0 a 1 ajusta el volumen, para que
    /// un golpe fuerte se oiga más fuerte sin tener que sintetizar otro clip.</summary>
    public static void Play(float strength = 1f)
    {
        AudioSource speaker = Speaker();
        if (speaker == null) return;

        // UN POCO DE TONO AL AZAR EN CADA GOLPE. Es el detalle que evita el
        // efecto ametralladora: diez golpes idénticos seguidos se oyen como un
        // bug de audio, y variar el pitch un 12% los vuelve diez golpes.
        speaker.pitch = Random.Range(0.88f, 1.12f);

        speaker.PlayOneShot(Clip(), Mathf.Clamp01(strength) * 0.7f);
    }

    /// <summary>Sonido de impacto para una flecha que golpeó un blanco. Usa
    /// el clip `Resources/arrow-hit` y comparte el altavoz del resto de golpes.</summary>
    public static void PlayArrowHit(float strength = 1f)
    {
        if (arrowHitClip == null)
            arrowHitClip = Resources.Load<AudioClip>("arrow-hit");

        if (arrowHitClip == null) return;

        AudioSource speaker = Speaker();
        if (speaker == null) return;

        speaker.pitch = Random.Range(0.96f, 1.04f);
        speaker.PlayOneShot(arrowHitClip, Mathf.Clamp01(strength) * 0.7f);
    }

    private static AudioClip Clip()
    {
        if (clip != null) return clip;

        int samples = Mathf.RoundToInt(SampleRate * Duration);
        float[] data = new float[samples];

        int clickSamples = Mathf.Max(1, Mathf.RoundToInt(samples * ClickPortion));

        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)samples;

            // El cuerpo: un seno que baja de tono. Se integra la frecuencia en
            // vez de calcular `sin(2*pi*f*t)` con una f variable — hacerlo así
            // produciría saltos de fase audibles, que es el clásico de los
            // barridos de tono mal hechos.
            float hz = Mathf.Lerp(BodyStartHz, BodyEndHz, t);
            phase += 2f * Mathf.PI * hz / SampleRate;

            float body = Mathf.Sin(phase) * BodyLevel;

            // El chasquido: ruido, solo al principio.
            float click = i < clickSamples
                ? Random.Range(-1f, 1f) * ClickLevel * (1f - i / (float)clickSamples)
                : 0f;

            // Y el apagado exponencial, que es lo que lo deja seco.
            float envelope = Mathf.Exp(-Decay * t);

            data[i] = Mathf.Clamp((body + click) * envelope, -1f, 1f);
        }

        clip = AudioClip.Create("GolpeSintetizado", samples, 1, SampleRate, false);
        clip.SetData(data, 0);

        return clip;
    }

    /// <summary>Un único `AudioSource` para todos los golpes.
    ///
    /// UNO SOLO Y NO UNO POR ENEMIGO. `PlayOneShot` mezcla varias voces sobre
    /// la misma fuente, así que un solo altavoz basta para una pelea entera —
    /// y poner un `AudioSource` en cada goblin, cada caja y cada barricada
    /// (todo lo que lleva `HitFeedback`) serían cientos de componentes para
    /// reproducir el mismo clip.
    ///
    /// SIN ESPACIALIZAR, a propósito: el golpe es información para el jugador,
    /// no un objeto del mundo. Un impacto que suena más bajo porque pasó en el
    /// borde de la pantalla es un impacto que el jugador se pierde.</summary>
    private static AudioSource Speaker()
    {
        if (source != null) return source;

        GameObject obj = new GameObject("AltavozDeGolpes");
        Object.DontDestroyOnLoad(obj);

        source = obj.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;

        return source;
    }
}
