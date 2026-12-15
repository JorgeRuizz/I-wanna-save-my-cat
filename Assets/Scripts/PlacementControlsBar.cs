using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// La barra de confirmar / girar / cancelar del celular, abajo a la derecha.
///
/// Muestra lo que ofrezca el colocador activo (ver `PlacementControls`) y nada
/// cuando no hay ninguno. Solo se construye en modo celular: en la
/// computadora las teclas siguen siendo el camino.
///
/// ====================== DONDE VA ======================
///
/// Abajo a la DERECHA, del lado opuesto al pad de movimiento, porque mientras
/// se coloca algo el jugador sigue caminando para elegir el sitio: los dos
/// pulgares tienen que poder trabajar a la vez.
///
/// Y por encima del borde lo que pida la pantalla (ver `SafeAreaInsets`): una
/// barra de confirmar debajo de la barra del sistema es una trampa.
/// </summary>
public class PlacementControlsBar : MonoBehaviour
{
    private const float ButtonSize = 56f;
    private const float Gap = 10f;
    private const float Margin = 26f;

    private static readonly Color Face = new Color(0.12f, 0.12f, 0.17f, 0.92f);
    private static readonly Color ConfirmInk = new Color(0.55f, 0.95f, 0.55f);
    private static readonly Color RotateInk = new Color(0.85f, 0.88f, 0.98f);
    private static readonly Color CancelInk = new Color(1f, 0.55f, 0.5f);
    private static readonly Color Disabled = new Color(0.45f, 0.48f, 0.5f);

    private GameObject root;
    private RectTransform rootRect;
    private Canvas uiCanvas;

    private Button confirmButton;
    private Image confirmIcon;
    private GameObject rotateButton;

    private PlacementControls.Pending pending;

    public static void Ensure(GameObject player)
    {
        if (player == null || player.GetComponent<PlacementControlsBar>() != null) return;

        player.AddComponent<PlacementControlsBar>();
    }

    private void LateUpdate()
    {
        if (!InputMode.IsTouch)
        {
            if (root != null && root.activeSelf) root.SetActive(false);
            return;
        }

        if (!PlacementControls.TryTake(out pending))
        {
            if (root != null && root.activeSelf) root.SetActive(false);
            return;
        }

        // Ni encima del menu ni de la Tienda (ver `WorldButtonGate`). Sin el
        // espejo por el mismo motivo que el boton de daga: es un control fijo.
        if (WorldButtonGate.Hidden)
        {
            if (root != null && root.activeSelf) root.SetActive(false);
            return;
        }

        if (root == null && !Build()) return;

        if (!root.activeSelf) root.SetActive(true);

        // El de girar solo existe para lo que gira.
        bool canRotate = pending.Rotate != null;
        if (rotateButton.activeSelf != canRotate) rotateButton.SetActive(canRotate);

        confirmButton.interactable = pending.CanConfirm;
        confirmIcon.color = pending.CanConfirm ? ConfirmInk : Disabled;

        // La Safe Area puede cambiar al rotar el aparato, asi que se aplica
        // cada cuadro en vez de solo al construir.
        Vector2 inset = SafeAreaInsets.BottomRight(uiCanvas);
        rootRect.anchoredPosition = new Vector2(-(Margin + inset.x), Margin + inset.y);
    }

    private bool Build()
    {
        uiCanvas = TopmostCanvas.GetMatchingGameCanvas("CanvasControlesTactiles",
            TopmostCanvas.Order.Banner);
        if (uiCanvas == null) return false;

        root = new GameObject("BarraDeColocacion", typeof(RectTransform));
        root.transform.SetParent(uiCanvas.transform, false);

        rootRect = (RectTransform)root.transform;
        rootRect.anchorMin = new Vector2(1f, 0f);
        rootRect.anchorMax = new Vector2(1f, 0f);
        rootRect.pivot = new Vector2(1f, 0f);
        rootRect.sizeDelta = new Vector2(ButtonSize * 3f + Gap * 2f, ButtonSize);

        // De derecha a izquierda: confirmar primero, que es el que más se
        // aprieta y el que el pulgar alcanza sin estirarse.
        confirmButton = BuildButton(QuickShopIconFactory.Check(32, Color.white),
            ConfirmInk, 0f, () => Run(pending.Confirm), out confirmIcon).GetComponent<Button>();

        Image rotateIcon;
        rotateButton = BuildButton(QuickShopIconFactory.Rotate(32, Color.white),
            RotateInk, -(ButtonSize + Gap), () => Run(pending.Rotate), out rotateIcon);

        Image cancelIcon;
        BuildButton(QuickShopIconFactory.Close(32, Color.white),
            CancelInk, -(ButtonSize + Gap) * 2f, () => Run(pending.Cancel), out cancelIcon);

        root.SetActive(false);
        return true;
    }

    private GameObject BuildButton(Sprite icon, Color ink, float x,
        UnityEngine.Events.UnityAction onClick, out Image iconImage)
    {
        GameObject obj = new GameObject("Boton", typeof(RectTransform),
            typeof(Image), typeof(Button));
        obj.transform.SetParent(root.transform, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(x, 0f);
        rect.sizeDelta = new Vector2(ButtonSize, ButtonSize);

        obj.GetComponent<Image>().color = Face;

        Outline outline = obj.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(1f, -1f);

        GameObject iconObj = new GameObject("Icono", typeof(RectTransform), typeof(Image));
        iconObj.transform.SetParent(obj.transform, false);

        RectTransform iconRect = (RectTransform)iconObj.transform;
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(ButtonSize * 0.6f, ButtonSize * 0.6f);

        iconImage = iconObj.GetComponent<Image>();
        iconImage.sprite = icon;
        iconImage.color = ink;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;

        obj.GetComponent<Button>().onClick.AddListener(onClick);
        return obj;
    }

    /// <summary>Corre una de las tres acciones.
    ///
    /// La oferta se borra antes de correr, igual que en `InteractPromptButton`:
    /// confirmar o cancelar hace desaparecer al colocador, y un segundo clic
    /// en el mismo cuadro no puede volver a llamar a lo que ya no está.</summary>
    private void Run(System.Action action)
    {
        if (action == null) return;

        pending = default(PlacementControls.Pending);
        action();
    }
}
