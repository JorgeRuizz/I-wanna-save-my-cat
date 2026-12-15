using UnityEngine;

/// <summary>
/// Recorta un pedazo de un `AudioClip` ya cargado.
///
/// ====================== POR QUE NO SE RECORTA EL ARCHIVO ======================
///
/// Se intentó, y fue un callejón: los tres efectos nuevos salieron cortados a
/// mano del MP3, marco por marco. El archivo queda válido para la norma, pero
/// empieza en mitad del flujo —sin cabecera y con el primer marco pidiéndole
/// datos prestados a uno que ya no está— y ahí depende de qué tan tolerante
/// sea el importador. Si Unity no lo decodifica, el clip entra con CERO
/// muestras: `PlayOneShot` no suena, no falla nada y no hay nada que mirar.
/// Es exactamente lo que se reportó — "de choque con enemigos no se escucha".
///
/// Así que a `Resources` van las grabaciones tal como vinieron, que Unity
/// sabe leer seguro, y el recorte se hace acá sobre las muestras ya
/// decodificadas. De paso sale al sample y no al marco: los 24 milisegundos
/// que mide un marco son margen de sobra para comerse el ataque de un
/// impacto.
///
/// ====================== SE PAGA UNA VEZ ======================
///
/// Cortar es copiar un pedazo de un arreglo de floats. Pasa la primera vez
/// que suena cada efecto y el resultado se guarda (ver quién lo llama); lo
/// que queda cargado de más es la cola de las grabaciones originales, que
/// entre las tres no llegan a tres segundos de audio.
/// </summary>
public static class AudioSlice
{
    /// <summary>Un clip nuevo con lo que hay entre esos dos segundos.
    ///
    /// Devuelve `null` —y no un clip vacío— si la fuente no se pudo leer: así
    /// quien lo pida se calla en vez de reproducir silencio, que es lo mismo
    /// pero cuesta una voz de mezcla.</summary>
    public static AudioClip Cut(AudioClip source, float fromSeconds, float toSeconds,
        string name)
    {
        if (source == null || source.samples <= 0 || source.channels <= 0) return null;

        int rate = source.frequency;
        int channels = source.channels;

        int first = Mathf.Clamp(Mathf.RoundToInt(fromSeconds * rate), 0, source.samples - 1);
        int last = Mathf.Clamp(Mathf.RoundToInt(toSeconds * rate), first + 1, source.samples);

        int wanted = last - first;
        if (wanted <= 0) return null;

        float[] all = new float[source.samples * channels];
        if (!source.GetData(all, 0)) return null;

        float[] cut = new float[wanted * channels];
        System.Array.Copy(all, first * channels, cut, 0, cut.Length);

        // ====================== LOS BORDES SE APAGAN ======================
        //
        // Un corte en seco deja la onda a mitad de camino, y eso es un
        // escalón: se oye como un "clic" pegado al principio y al final del
        // efecto. Dos milisegundos de subida y de bajada lo borran sin que se
        // note que el sonido entra o sale con rampa.
        int fade = Mathf.Min(Mathf.RoundToInt(0.002f * rate), wanted / 4);
        for (int i = 0; i < fade; i++)
        {
            float k = i / (float)fade;

            for (int c = 0; c < channels; c++)
            {
                cut[i * channels + c] *= k;
                cut[(wanted - 1 - i) * channels + c] *= k;
            }
        }

        AudioClip clip = AudioClip.Create(name, wanted, channels, rate, false);
        clip.SetData(cut, 0);

        return clip;
    }
}
