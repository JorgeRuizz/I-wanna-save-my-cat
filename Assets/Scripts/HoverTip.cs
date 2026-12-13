using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Un cartelito que sale al pasar el mouse por encima de cualquier botón.
///
/// ====================== POR QUE UN COMPONENTE Y NO CODIGO EN CADA BOTON ======================
///
/// Unity entrega `OnPointerEnter` AL OBJETO QUE RECIBE EL RAYCAST, no a quien
/// lo creó, así que alguien tiene que estar puesto EN el botón. Hasta ahora
/// eso se resolvía con un relevo a medida por cada sitio que lo necesitaba
/// —`QuickShopButtonView` para la tienda rápida, `SwitchHoverRelay` para la
/// tira de interruptores—, cada uno avisándole a su panel.
///
/// Esos dos tienen motivo para existir: su panel decide qué dice el cartel
/// según cuál de sus botones se apuntó. Pero para un botón que SIEMPRE dice
/// lo mismo —"seguinos en Facebook", "este es tu banco"— ese ida y vuelta no
/// agrega nada: el texto se puede guardar acá y listo.
///
/// ====================== EL CARTEL ES EL DE SIEMPRE ======================
///
/// `AbilityBookTestTooltip`, el mismo que usan la tira de interruptores y el
/// botón del libro. Vive adentro de `AbilityBookTestButton.cs` por razones
/// históricas, pero es el único cartel de hover del proyecto y hacer otro
/// sería tener dos que se tienen que ver iguales a mano.
///
/// Cada `HoverTip` arma el suyo la primera vez que hace falta, colgado del
/// Canvas de su botón. Son cinco en todo el juego y mientras nadie apunte
/// nada no existen.
/// </summary>
public class HoverTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private string message;
    private float width;
    private bool above;

    private AbilityBookTestTooltip tip;

    /// <summary>Le cuelga un cartel a un botón que ya existe.
    ///
    /// `above` es para los que viven pegados al borde de ABAJO de la
    /// pantalla: el cartel sale debajo del botón por defecto, y debajo del
    /// contador del banco no hay pantalla.</summary>
    public static HoverTip Attach(GameObject target, string message,
        float width = 230f, bool above = false)
    {
        if (target == null || string.IsNullOrEmpty(message)) return null;

        HoverTip hover = target.GetComponent<HoverTip>();
        if (hover == null) hover = target.AddComponent<HoverTip>();

        hover.message = message;
        hover.width = width;
        hover.above = above;

        if (hover.tip != null) hover.tip.SetMessage(message);

        return hover;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        Ensure();
        if (tip == null) return;

        tip.SetMessage(message);
        tip.Show((RectTransform)transform);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (tip != null) tip.Show(null);
    }

    /// <summary>Si el botón se va mientras el mouse está encima, el cartel se
    /// quedaría flotando: el puntero nunca "sale" de algo que dejó de estar.
    /// Pasa de verdad —el contador de la deuda desaparece al terminar de
    /// pagarla.</summary>
    private void OnDisable()
    {
        if (tip != null) tip.Show(null);
    }

    private void Ensure()
    {
        if (tip != null) return;

        Transform canvas = transform.root;
        if (canvas == null) return;

        tip = AbilityBookTestTooltip.Create(canvas, message, width, 22f,
            "CartelHover");
        if (tip != null) tip.PlaceAbove = above;
    }
}
