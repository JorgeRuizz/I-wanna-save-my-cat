using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Dice de qué flecha es el dibujo cuando el puntero se le para encima.
///
/// ====================== POR QUÉ HACE FALTA ======================
///
/// Pedido: "agregar hover en selector de flechas que diga el tipo porque puro
/// sprite confunde cuando son muchas las flechas desbloqueadas".
///
/// Con dos o tres tipos el dibujito alcanza. Con once —que es lo que el
/// jugador termina teniendo— la grilla son once iconos de 38 píxeles, y varios
/// comparten silueta: el de hielo y el de viento son los dos pálidos, el de
/// fuego y el de bomba los dos naranjas. El nombre resuelve la duda sin
/// obligar a abrir el códice.
///
/// ====================== Y NO SE DIBUJA CON EL CLIC ======================
///
/// Pasar el puntero no cambia nada: la flecha se elige haciendo clic, y eso
/// sigue igual. Este componente solo escucha entrar y salir, así que no le
/// quita el clic al botón que ya está debajo — un `EventTrigger` propio sí se
/// lo habría comido.
///
/// EN TÁCTIL NO HAY PUNTERO y por lo tanto no hay cartel, que es lo correcto:
/// en un teléfono el dedo tapa justo la celda que querría leer. Ahí el nombre
/// se ve al tocar, porque tocar también manda `PointerEnter`.
/// </summary>
public sealed class ArrowTypeHover : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler
{
    private ArrowType type;
    private ArrowTypeHud hud;
    private string label;

    public static void Attach(GameObject cell, ArrowType type, ArrowTypeHud hud)
    {
        if (cell == null || hud == null) return;

        ArrowTypeHover hover = cell.AddComponent<ArrowTypeHover>();
        hover.type = type;
        hover.hud = hud;

        // El nombre sale del códice y no de una lista propia: ver
        // `ArrowOrderCodexUI.LabelOf`.
        hover.label = ArrowOrderCodexUI.LabelOf(type);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (hud == null) return;

        // UNA FLECHA QUE TODAVÍA NO TIENE NO SE NOMBRA. La celda bloqueada ya
        // se ve apagada; decir su nombre sería contarle de antemano lo que
        // todavía no encontró.
        if (!ArrowTypeHud.IsUnlockedType(type)) return;

        hud.ShowHoverName(label);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (hud == null) return;

        hud.HideHoverName(label);
    }
}
