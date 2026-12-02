using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Un botón de la Barra Rápida de Tienda (`QuickShopBar`) — nada más
/// detecta cuándo el mouse entra/sale de este botón puntual y le avisa a la
/// barra (`QuickShopBar.NotifyHover`), que es quien decide si le toca
/// mostrar su nombre o no. Toda la lógica de "qué tanto tiempo se queda
/// visible el nombre" vive en un solo lugar (la barra), no repartida botón
/// por botón.
/// </summary>
public class QuickShopButtonView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [HideInInspector] public QuickShopBar bar;
    [HideInInspector] public int index;
    [HideInInspector] public bool isSpecialUpgrade;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (bar == null) return;
        if (isSpecialUpgrade) bar.NotifySpecialHover(index, true);
        else bar.NotifyHover(index, true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (bar == null) return;
        if (isSpecialUpgrade) bar.NotifySpecialHover(index, false);
        else bar.NotifyHover(index, false);
    }
}
