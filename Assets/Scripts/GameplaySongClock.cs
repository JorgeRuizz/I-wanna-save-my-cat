using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Las canciones del gameplay corren al mismo reloj que el mundo.
///
/// ====================== EL PROBLEMA ======================
///
/// Hay canciones que están atadas a algo que pasa en el juego: la de
/// "Proyectada", que dura exactamente lo que dura su chorro, y la del gato
/// liberado, que acompaña su ayuda. Esas dos no son música de fondo — son el
/// reloj del efecto, hecho sonido.
///
/// Y el mundo no siempre corre a velocidad normal. Abrir un minijuego lo pone
/// en cámara lenta (`ShadowCloneAbility` pide un tercio de velocidad cuando la
/// Sombra entra en modo defensivo), y una pausa lo detiene del todo. Hasta
/// ahora las canciones seguían a su ritmo: el chorro quedaba congelado en
/// pantalla mientras su canción corría, llegaba al final y el efecto seguía
/// ahí, mudo. Lo que tenía que durar lo mismo duraba distinto.
///
/// ====================== LA REGLA, ENTERA ======================
///
/// Si el mundo va al 33%, la canción va al 33% — más lenta y más grave, que es
/// exactamente lo que suena cuando algo se ralentiza de verdad. Si el mundo se
/// detiene, la canción se pausa donde está y sigue desde ahí al reanudar.
///
/// ====================== POR QUE UN SOLO LUGAR ======================
///
/// Porque las tres cosas delicadas de esto son fáciles de hacer mal, y cada
/// canción que lo resolviera por su cuenta las haría mal a su manera:
///
///  - **El pitch se escribe, no se multiplica.** Cada fuente guarda su pitch
///    original al registrarse y cada cuadro se escribe `base * escala`.
///    Multiplicando el valor actual por la escala, un par de segundos en
///    cámara lenta dejarían la canción en cero para siempre.
///  - **Solo se despausa lo que este sistema pausó.** Si la canción ya estaba
///    pausada por otro motivo —el botón del walkie, el dueño del efecto—
///    reanudarla sería desobedecer a quien la paró.
///  - **Nunca se llama a `Play`.** `Play` reinicia la pista desde cero;
///    `UnPause` la sigue donde quedó. Es la diferencia entre "el juego
///    continúa" y "la canción vuelve a empezar".
/// </summary>
public static class GameplaySongClock
{
    /// <summary>Por debajo de esto el mundo está detenido y la canción se
    /// pausa en vez de arrastrarse. Un pitch casi cero no suena a cámara
    /// lenta: suena a ruido roto.</summary>
    private const float PauseThreshold = 0.02f;

    private class Entry
    {
        public AudioSource source;
        public float basePitch;
        public bool pausedByUs;
    }

    private static readonly List<Entry> entries = new List<Entry>();
    private static Runner runner;

    /// <summary>Suma una canción al reloj del mundo. Idempotente.
    ///
    /// APLICA LA VELOCIDAD EN EL ACTO, antes de devolver: una canción que
    /// arranca con el minijuego ya abierto tiene que sonar lenta desde su
    /// primera nota, no desde el cuadro siguiente.</summary>
    public static void Register(AudioSource source)
    {
        if (source == null) return;

        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].source == source) return;
        }

        EnsureRunner();

        entries.Add(new Entry
        {
            source = source,
            basePitch = Mathf.Approximately(source.pitch, 0f) ? 1f : source.pitch,
        });

        Apply(entries[entries.Count - 1], GameplayTimeScale.EffectiveMultiplier);
    }

    /// <summary>La saca y le devuelve su pitch. No la despausa si la pausa no
    /// era de este sistema.</summary>
    public static void Unregister(AudioSource source)
    {
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            if (entries[i].source != source) continue;

            Restore(entries[i]);
            entries.RemoveAt(i);
            return;
        }
    }

    private static void Restore(Entry entry)
    {
        if (entry.source == null) return;

        entry.source.pitch = entry.basePitch;

        if (entry.pausedByUs)
        {
            entry.source.UnPause();
            entry.pausedByUs = false;
        }
    }

    private static void Apply(Entry entry, float scale)
    {
        AudioSource source = entry.source;
        if (source == null) return;

        if (scale <= PauseThreshold)
        {
            // Se pausa SOLO si está sonando. Si ya estaba pausada por otro, no
            // se toca y tampoco se anota: así el que la pausó sigue siendo el
            // único que puede reanudarla.
            if (source.isPlaying)
            {
                source.Pause();
                entry.pausedByUs = true;
            }

            return;
        }

        if (entry.pausedByUs)
        {
            entry.source.UnPause();
            entry.pausedByUs = false;
        }

        // Se escribe, no se acumula. Ver el comentario de la clase.
        float wanted = entry.basePitch * scale;
        if (!Mathf.Approximately(source.pitch, wanted)) source.pitch = wanted;
    }

    private static void Tick()
    {
        if (entries.Count == 0) return;

        float scale = GameplayTimeScale.EffectiveMultiplier;

        for (int i = entries.Count - 1; i >= 0; i--)
        {
            Entry entry = entries[i];

            // Las fuentes destruidas se van solas: el dueño de una canción
            // puede llevarse su objeto sin avisar (el fade del gato lo hace,
            // ver `AudioFadeOut`), y perseguir ese aviso sería pedirle a cada
            // dueño que se acuerde.
            if (entry.source == null)
            {
                entries.RemoveAt(i);
                continue;
            }

            Apply(entry, scale);
        }
    }

    private static void EnsureRunner()
    {
        if (runner != null) return;

        GameObject host = new GameObject("RelojDeCanciones");
        Object.DontDestroyOnLoad(host);
        runner = host.AddComponent<Runner>();
    }

    /// <summary>Corre en `LateUpdate` para escribir DESPUÉS de que el dueño de
    /// cada canción haya hecho lo suyo ese cuadro — si el dueño escribe el
    /// pitch o reanuda la fuente, esto le gana y el resultado no depende del
    /// orden en que Unity ejecute los componentes.</summary>
    private class Runner : MonoBehaviour
    {
        private void LateUpdate()
        {
            Tick();
        }
    }
}
