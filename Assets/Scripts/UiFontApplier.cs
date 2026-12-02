using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Le pone Pixelify Sans a los textos que vienen de la escena.
///
/// POR QUÉ NO SE EDITÓ LA ESCENA. Los 108 textos del Canvas tienen la fuente
/// vieja arrastrada desde el Inspector, y cambiarla ahí significa reemplazar 89
/// referencias dentro de `SampleScene.unity` a mano. Es un cambio enorme,
/// invisible en el diff y difícil de revertir si la fuente nueva no convence —
/// justo lo que se pidió evitar ("no modifiques escenas indiscriminadamente").
///
/// Cambiarla en runtime hace lo mismo y se deshace borrando este archivo.
///
/// SOLO CAMBIA LA FUENTE. No toca tamaño, color, alineación, estilo,
/// interlineado, ni los `Outline` y `Shadow` que algunos textos tienen puestos
/// a propósito: esos siguen exactamente como estaban. Lo único que cambia es
/// con qué glifos se dibuja.
///
/// Y SOLO A LOS QUE TIENEN LA FUENTE VIEJA (o ninguna). Si alguien le pone a
/// un texto una tipografía distinta a mano, este componente no se la pisa: lo
/// que arregla es "el que quedó con la fuente sin acentos", no "todos".
///
/// UNA PASADA POR ESCENA Y LISTO. Los textos que el juego construye por código
/// no necesitan nada: ya piden la fuente a `UiFont.Pixel`, que ahora devuelve
/// Pixelify. Los de la escena existen todos desde el principio —incluidos los
/// paneles apagados, que `GetComponentsInChildren(true)` sí encuentra— así que
/// con recorrerlos al cargar alcanza.
/// </summary>
public static class UiFontApplier
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        Apply();

        // Cada nivel es una recarga de escena (ver `LevelExitDoor.Advance`), y
        // la escena nueva vuelve a traer sus textos con la fuente vieja.
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Apply();
    }

    private static void Apply()
    {
        Font pixelify = UiFont.Pixel;
        if (pixelify == null) return;

        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null) return;

        Font arial = Resources.GetBuiltinResource<Font>("Arial.ttf");

        foreach (Text text in canvasObj.GetComponentsInChildren<Text>(true))
        {
            if (text == null || text.font == pixelify) continue;

            // La vieja es la que hay que reemplazar; Arial es la que aparece
            // cuando algo se quedó sin fuente. Cualquier otra se respeta.
            if (text.font != null && text.font != arial && text.font.name != OldFontName)
            {
                continue;
            }

            text.font = pixelify;
        }
    }

    /// <summary>La fuente que se está reemplazando. Se compara por NOMBRE y no
    /// por referencia porque este código no la tiene cargada ni quiere
    /// cargarla: pedirla por `Resources.Load` obligaría a copiarla también a
    /// `Resources`, que es justo lo contrario de lo que se busca.</summary>
    private const string OldFontName = "TinyFontCraftpixPixel";
}
