using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Le avisa a la tira de interruptores que el mouse entró o salió de
/// uno de sus botones.
///
/// ====================== POR QUE UN COMPONENTE APARTE ======================
///
/// Unity entrega `OnPointerEnter` al objeto que recibe el raycast, no al panel
/// que lo creó, así que alguien tiene que estar puesto EN el botón. Es el
/// mismo reparto que ya usa la tienda rápida (`QuickShopButtonView`): un
/// relevo mínimo en cada botón que no sabe nada más que a quién avisarle.
///
/// No lleva la lógica del cartel —qué dice, dónde va, cuándo no corresponde—
/// porque eso es de la tira: si viviera acá, estaría escrito una vez por
/// botón en vez de una vez.</summary>
public class SwitchHoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [HideInInspector] public SwitchableAbilityButtons panel;
    [HideInInspector] public GameObject slotRoot;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (panel != null) panel.ShowSwitchHint(slotRoot);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (panel != null) panel.HideSwitchHint(slotRoot);
    }

    /// <summary>Si el botón se va mientras el mouse está encima, el cartel se
    /// iría con él y quedaría flotando. Pasa de verdad: la tira se rearma
    /// sola cuando el jugador desbloquea una habilidad.</summary>
    private void OnDisable()
    {
        if (panel != null) panel.HideSwitchHint(slotRoot);
    }
}
