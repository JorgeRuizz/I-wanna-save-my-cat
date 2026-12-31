using UnityEngine;

/// <summary>
/// El arco tensándose: suena mientras la carga crece y termina justo cuando
/// llega al tope.
///
/// ====================== EL PEDIDO ======================
///
/// "Arco siendo cargado hasta el tope (usa efecto de reproducir en velocidad
/// rápida si player mejora su velocidad de carga) (...) deberás recortar el
/// 1er segundo y ajustar a la velocidad de carga máxima del player y si
/// player interrumpe la carga y lanza flecha, también el efecto de sonido
/// pues es solo de carga del arco hasta su máxima potencia."
///
/// ====================== EL CLIP YA VIENE RECORTADO ======================
///
/// La grabación dura 3.11 s y trae dos cosas: el tirón del arco hasta 1.25 s
/// y, tras un silencio, el impacto de la flecha. El impacto ya tiene su
/// propio efecto (ver `HitSound`), así que de `Resources/bow-draw.mp3` se usa
/// solo el primer tramo.
///
/// SE RECORTA AL CARGARLO Y NO EN EL ARCHIVO (ver `AudioSlice`): un MP3
/// cortado a mano empieza en mitad del flujo, y si el importador no lo
/// decodifica el clip entra mudo sin que nada falle a la vista.
///
/// ====================== POR QUE EL TONO SE ESTIRA ======================
///
/// El tirón grabado dura 1.254 s y la carga del arco sin mejoras dura 1.2
/// (ver `PlayerAttack.maxChargeTime`) — casi la misma. Pero cada compra de
/// "Velocidad de Carga" le resta 0.1 s, hasta el piso de 0.2.
///
/// Con el clip a velocidad fija, un arco mejorado dispararía con el sonido a
/// la mitad: el oído aprendería que el tirón NO dice cuándo está listo, que
/// es justo lo único que este sonido tiene que decir. Así que el tono se
/// calcula para que el tirón termine exactamente con la carga — y de paso
/// suena más rápido cuanto más rápido carga el arco, que es lo que se pidió.
///
/// EL TOPE DE 3 NO ES UNA DECISION, es el límite de `AudioSource.pitch`. Con
/// la carga en su piso de 0.2 s haría falta 6.25, así que a partir de ahí el
/// clip ADEMAS empieza más adelante: se entra por el medio del tirón y se
/// oye el final, que es el tramo que importa. La cuenta sale igual — el
/// sonido termina con la carga — solo que se oye menos tirón.
/// </summary>
public static class BowDrawSound
{
    /// <summary>El tirón recortado, en `Assets/Resources`.</summary>
    private const string ClipName = "bow-draw";

    /// <summary>Lo más rápido que Unity sabe reproducir algo.</summary>
    private const float MaxPitch = 3f;

    /// <summary>Por debajo de esto no se toca el tono: una carga de menos de
    /// un parpadeo no es una carga, y dividir por ella daría un tono
    /// absurdo.</summary>
    private const float MinCharge = 0.05f;

    private const float Volume = 0.55f;

    private static AudioClip clip;
    private static AudioSource source;
    private static bool drawing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        // Los estáticos sobreviven a recargar la escena. Sin esto, una
        // partida nueva arrancaría creyendo que el arco venía tensándose.
        clip = null;
        source = null;
        drawing = false;
    }

    /// <summary>Se llama TODOS LOS CUADROS con el estado de la carga, y el
    /// sonido se prende y se apaga solo.
    ///
    /// ====================== POR QUE ASI Y NO CON DOS LLAMADAS ======================
    ///
    /// Lo obvio era un `Begin()` donde empieza la carga y un `Stop()` donde
    /// termina. El problema son los finales: `PlayerAttack` cancela la carga
    /// al soltar el clic, con Escape, al abrir un diálogo, sobre un fragmento
    /// de espejo sin reparar, al quedarse sin flechas, al cambiar de tipo de
    /// flecha… y encima tiene portones que se van de `Update` SIN cancelar
    /// nada (colocar una barricada, por ejemplo). Un `Stop()` por cada uno es
    /// una lista que el día que crezca deja el arco sonando solo.
    ///
    /// Preguntando por cuadro no hay lista: el sonido sigue a la carga.</summary>
    public static void Follow(bool charging, float chargeSeconds)
    {
        if (charging == drawing) return;

        drawing = charging;

        if (charging) Begin(chargeSeconds);
        else Stop();
    }

    private static void Begin(float chargeSeconds)
    {
        AudioClip tiron = Clip();
        if (tiron == null) return;

        AudioSource speaker = Speaker();
        if (speaker == null) return;

        float seconds = Mathf.Max(MinCharge, chargeSeconds);
        float pitch = Mathf.Clamp(tiron.length / seconds, 1f, MaxPitch);

        // Donde entrar. Si al tono máximo el tirón todavía dura más que la
        // carga, se entra por el medio: lo que queda por delante
        // (`length - time`) reproducido a `pitch` tarda exactamente lo que
        // dura la carga.
        float start = Mathf.Max(0f, tiron.length - seconds * pitch);

        speaker.clip = tiron;
        speaker.pitch = pitch;
        speaker.time = Mathf.Min(start, Mathf.Max(0f, tiron.length - 0.01f));
        speaker.Play();
    }

    private static void Stop()
    {
        if (source != null && source.isPlaying) source.Stop();
    }

    /// <summary>Hasta donde llega el tirón, en segundos de la grabación. A
    /// partir de ahí hay silencio y después el impacto de la flecha. Medido
    /// con `Tools/sim_sonidos_de_flecha.py`.</summary>
    private const float DrawEnd = 1.254f;

    private static AudioClip Clip()
    {
        if (clip == null)
        {
            clip = AudioSlice.Cut(Resources.Load<AudioClip>(ClipName),
                0f, DrawEnd, "TironDeArco");
        }

        return clip;
    }

    /// <summary>Un altavoz propio, y no el de los golpes.
    ///
    /// `HitSound` usa `PlayOneShot`, que no se puede parar — y esto hay que
    /// poder cortarlo en seco cuando el jugador suelta antes de tiempo. Un
    /// `AudioSource` con su `clip` puesto sí se para.
    ///
    /// SIN ESPACIALIZAR: es el arco del jugador, que siempre está en el
    /// centro de su atención. Un tirón que suena más bajo según dónde esté
    /// el mago en la pantalla sería un tirón que a veces no se oye.</summary>
    private static AudioSource Speaker()
    {
        if (source != null) return source;

        GameObject obj = new GameObject("AltavozDelArco");
        Object.DontDestroyOnLoad(obj);

        source = obj.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.volume = Volume;

        // Ver `SoundMute`: el botón de efectos del menú también calla el arco.
        return SoundMute.Register(source);
    }
}
