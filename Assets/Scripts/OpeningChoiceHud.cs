using UnityEngine;

/// <summary>
/// Mientras el jugador elige dificultad o modo de movimiento, la pantalla es
/// de la elección y de nada más.
///
/// ====================== EL PEDIDO ======================
///
/// "Al elegir dificultad al empezar el nivel y el '¿cómo pisas la torre?' hay
/// que ocultar todo resto del hud a excepción del pulso del centro de energía
/// y el botón para poner pantalla completa, pero de ahí en fuera todo lo demás
/// oculto: hp bars, botones de pausa, habilidades switchs y normales, tienda
/// de habilidades, mini mapa y sprite de torre, botón de dagazo, objetivos,
/// etc. Solo debe quedar visible la elección para que player no se confunda
/// con el ruido del hud."
///
/// ====================== DOS MECANISMOS, PORQUE HAY DOS CLASES DE HUD ======================
///
/// No alcanza con uno, y el motivo es que el HUD de este juego se divide en
/// dos familias que se esconden de maneras distintas:
///
///   1. LO QUE NO DECIDE NADA: las barras de vida, el botón de pausa, el de
///      dagazo, las filas de habilidades de la escena. Son hijos del Canvas y
///      se quedan prendidos hasta que alguien los apaga. Para esos está
///      `GameplayHudHider`, que es el mismo escondite que ya usa el menú de
///      pausa: apaga, anota lo que apagó y devuelve exactamente eso.
///
///   2. LO QUE DECIDE SOLO, cuadro a cuadro: el minimapa, la torre, la barra
///      rápida de tienda, la hoja de objetivos, la tira de habilidades, el
///      walkie. Todos preguntan lo mismo —`FullScreenPanels.ContentWindowOpen`—
///      y apagarlos por fuera no sirve de nada: se vuelven a prender al cuadro
///      siguiente, porque esa línea es la que manda. A esos se los esconde
///      contestándoles que sí.
///
/// Por eso `IsOpen` de los dos carteles entra en `ContentWindowOpen`, y además
/// se llama al escondite. Cada familia por su camino.
///
/// ====================== LO QUE QUEDA ======================
///
/// EL PULSO, porque vive en su propio Canvas (`CanvasPulsoDelCentro`) y el
/// escondite solo recorre el del juego. No hace falta ninguna excepción escrita
/// para él: alcanza con dónde vive.
///
/// EL BOTÓN DE PANTALLA COMPLETA, que sí es hijo del Canvas y por eso se pasa
/// como `keep`. Es lo único de la lista que el jugador podría querer apretar
/// justo ahora: la pregunta sale al empezar la partida, que es exactamente
/// cuando uno acomoda la ventana.
///
/// Y EL CARTEL, que vive en `CanvasCarteles` por la misma razón que el pulso.
///
/// ====================== POR QUE UN CONTADOR Y NO UN BOOL ======================
///
/// Porque las dos preguntas van encadenadas: al elegir dificultad, ese cartel
/// se destruye y en el mismo cuadro nace el de movimiento (ver
/// `DifficultyPrompt.Choose`). Con un bool, el `OnDestroy` del primero
/// devolvería el HUD entero por debajo del segundo —`OnDestroy` corre al final
/// del cuadro, o sea DESPUÉS de que el segundo ya pidió el escondite— y el
/// jugador vería el HUD volver para la segunda pregunta.
///
/// Con el contador el escondite se levanta recién cuando se va el último.
/// </summary>
public static class OpeningChoiceHud
{
    /// <summary>De quién es el escondite. `GameplayHudHider` solo se lo
    /// devuelve a quien lo pidió, y acá los dos carteles son el mismo dueño a
    /// propósito: son una sola pregunta en dos partes.</summary>
    private static readonly object Owner = new object();

    private static int open;

    /// <summary>Si hay una pregunta de apertura en pantalla. Lo lee
    /// `FullScreenPanels.ContentWindowOpen`.</summary>
    public static bool Active => open > 0;

    public static void Enter()
    {
        open++;
        if (open != 1) return;

        GameplayHudHider.HideForModal(FullscreenToggle.ButtonObject, Owner);
    }

    public static void Leave()
    {
        if (open <= 0) return;

        open--;
        if (open != 0) return;

        GameplayHudHider.Show(Owner);
    }

    /// <summary>Al cargar un nivel nuevo el contador viejo sobreviviría: es
    /// estático y la escena no lo toca. Un cartel destruido por la recarga no
    /// alcanza a restar lo suyo.</summary>
    public static void Forget()
    {
        open = 0;
    }
}
