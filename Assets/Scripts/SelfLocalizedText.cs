using UnityEngine;

/// <summary>Marca un `Text` cuyo dueño se encarga él mismo del idioma.
///
/// ====================== POR QUE HACE FALTA ======================
///
/// `LocalizedTextRuntime` barre la escena cada 0.4 s, traduce lo que
/// encuentra, y si en el barrido siguiente el texto cambió asume que el juego
/// lo actualizó y vuelve a tomarlo como español nuevo.
///
/// Eso funciona para un cartel que se escribe una vez. Con un panel que
/// REESCRIBE SU PROPIO TEXTO cada tanto se convierte en una pelea: el panel
/// pone español, 0.4 s después el barrido pone inglés, 0.1 s después el panel
/// vuelve a poner español. Es exactamente el parpadeo que se reportó en la
/// lista de objetivos del tutorial, que se refresca cada 0.5 s contra un
/// barrido de 0.4 s.
///
/// Y con el diálogo del Gato la pelea la gana el dueño directamente: la
/// máquina de escribir reescribe el cuerpo CADA CUADRO mientras revela, así
/// que la traducción no sobrevive ni un cuadro. Por eso el tutorial seguía en
/// español entero.
///
/// ====================== LA SALIDA ======================
///
/// Quien reescribe su texto, lo traduce él mismo —en el momento en que lo
/// escribe, con `GameLanguage.Translate`— y se pone esta marca para que el
/// barrido no lo toque. Deja de haber dos dueños del mismo texto, que es lo
/// que causaba las dos cosas.</summary>
public sealed class SelfLocalizedText : MonoBehaviour
{
    /// <summary>Se la pone a ese objeto, si no la tenía.</summary>
    public static void Mark(Component target)
    {
        if (target == null) return;
        if (target.GetComponent<SelfLocalizedText>() != null) return;

        target.gameObject.AddComponent<SelfLocalizedText>();
    }
}
