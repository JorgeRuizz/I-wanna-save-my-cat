using UnityEngine;

/// <summary>
/// El chasquido del látigo.
///
/// ====================== EL PEDIDO ======================
///
/// "Añadir sonido a latigazo, whip-sound-effect.mp3: como tendrá sonido para
/// que no sea tan molesto cambiaremos propiedades - será el triple de dañino
/// pero con el triple también de cooldown base."
///
/// El sonido suena UNA VEZ POR LATIGAZO y no una por tanda: la tanda son
/// cuatro latigazos en cuatro direcciones (ocho en el nivel 5, ver
/// `WhipAbility.Sequence`), y cada uno es un chasquido que se ve en pantalla.
/// Con un solo sonido para los cuatro, tres de ellos quedarían mudos.
///
/// ====================== POR QUE `Play` Y NO `PlayOneShot` ======================
///
/// El clip dura 1,10 s y los latigazos salen cada 0,26 s (0,19 con las mejoras
/// al máximo). Con `PlayOneShot` —que mezcla una voz nueva por cada llamada y
/// no se puede parar— habría CUATRO COPIAS sonando encimadas, cada una
/// arrastrando la cola de la anterior: eso no es una tanda de latigazos, es
/// ruido.
///
/// `Play()` sobre un altavoz con su clip puesto REEMPIEZA: el chasquido nuevo
/// corta en seco al anterior. Así cada latigazo se oye entero hasta que sale el
/// siguiente, y el último —que no tiene quien lo corte— suelta la cola
/// completa y cierra la tanda. Es el mismo truco que `BowDrawSound`, por la
/// misma razón.
///
/// Y de regalo: no hace falta saber en qué parte del archivo está el golpe. Sea
/// el chasquido al principio o después de un silbido, siempre se oye desde el
/// principio y siempre se corta por el final.
/// </summary>
public static class WhipSound
{
    private const string ClipName = "whip-sound-effect";

    /// <summary>Por debajo del arco (0,55) a propósito: el arco lo dispara el
    /// jugador y el látigo sale solo cada tantos segundos. Un sonido que nadie
    /// pidió tiene que ser más discreto que uno que se pidió apretando un
    /// botón.</summary>
    private const float Volume = 0.3f;

    private static AudioSource source;
    private static bool missing;

    /// <summary>Un chasquido. Se llama al salir cada latigazo.</summary>
    public static void Crack()
    {
        AudioSource speaker = Speaker();
        if (speaker == null) return;

        // EL MISMO DESAFINE QUE LOS GOLPES (ver `HitSound.Play`): cuatro
        // chasquidos idénticos seguidos se oyen como un sample trabado, y
        // moverlos un 10% los vuelve cuatro latigazos distintos.
        speaker.pitch = Random.Range(0.9f, 1.1f);
        speaker.Play();
    }

    private static AudioSource Speaker()
    {
        if (source != null) return source;
        if (missing) return null;

        AudioClip clip = Resources.Load<AudioClip>(ClipName);
        if (clip == null)
        {
            // Sin el archivo no hay nada que hacer, y preguntar por él en cada
            // latigazo para siempre sería buscar en disco cuatro veces por
            // tanda. Se pregunta una vez.
            missing = true;
            return null;
        }

        GameObject obj = new GameObject("AltavozDelLatigo");
        Object.DontDestroyOnLoad(obj);

        source = obj.AddComponent<AudioSource>();
        source.clip = clip;
        source.playOnAwake = false;
        source.loop = false;

        // SIN ESPACIALIZAR, como el resto: el látigo sale del mago, que está
        // siempre en el centro de la atención del jugador.
        source.spatialBlend = 0f;
        source.volume = Volume;

        // Y se anota en el interruptor de efectos del menú.
        return SoundMute.Register(source);
    }
}
