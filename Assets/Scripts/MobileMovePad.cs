using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Un pad de cuatro flechas: una por dirección, con su triángulo girado.
///
/// ====================== YA NO ES EL CONTROL DEL MAGO ======================
///
/// Lo fue: era la cruceta del celular, abajo a la izquierda. Caminar en el
/// celular pasó a ser un arrastre sobre el minimapa (ver `MobileMoveStick`),
/// y la cruceta se fue con sus 174 píxeles de esquina.
///
/// Lo que queda es el pad GENÉRICO, que sigue usando el minijuego del libro
/// (`MiniGameTouchPad`): mismos eventos —`OnPointerDown` / `OnPointerUp` /
/// `OnPointerExit`— y el triángulo de `QuickShopIconFactory.ArrowUp` girado
/// cuatro veces. Quien lo arma le pasa el tamaño, el sitio y a quién le
/// avisa.
///
/// `OnPointerExit` suelta la dirección: arrastrando el pulgar fuera del botón
/// el mago se para, en vez de quedarse caminando porque el "arriba" del dedo
/// llegó afuera del rectángulo.
/// </summary>
public class MobileMovePad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
    IPointerExitHandler
{
    private Vector2Int direction;

    /// <summary>A quien le avisa este boton. Por defecto al canal del mago;
    /// el pad de los minijuegos pasa el suyo (ver `MiniGameTouchInput`).
    ///
    /// SE PASA UN DESTINO EN VEZ DE COPIAR EL DIBUJO: las cuatro flechas, el
    /// triangulo girado, el contorno y los tres caminos de soltar son los
    /// mismos para los dos pads. Lo unico distinto es a quien le hablan.</summary>
    private System.Action<Vector2Int, bool> report;

    /// <summary>El aire entre flecha y flecha.</summary>
    private const float Gap = 6f;

    private static readonly Color Face = new Color(0.12f, 0.11f, 0.16f, 0.55f);
    private static readonly Color Ink = new Color(0.92f, 0.90f, 0.98f, 0.75f);

    /// <summary>El mismo pad, para otro destino y en otro sitio.</summary>
    public static GameObject Build(Transform parent, System.Action<Vector2Int, bool> report,
        Vector2 anchoredPosition, float buttonSize, string name)
    {
        GameObject root = new GameObject(name, typeof(RectTransform));
        root.transform.SetParent(parent, false);

        RectTransform rootRect = (RectTransform)root.transform;
        rootRect.anchorMin = new Vector2(0f, 0f);
        rootRect.anchorMax = new Vector2(0f, 0f);
        rootRect.pivot = new Vector2(0f, 0f);
        rootRect.anchoredPosition = anchoredPosition;
        rootRect.sizeDelta = new Vector2(buttonSize * 3f + Gap * 2f,
            buttonSize * 3f + Gap * 2f);

        float step = buttonSize + Gap;
        Arrow(rootRect, new Vector2Int(0, 1), new Vector2(0f, step), 0f, buttonSize, report);
        Arrow(rootRect, new Vector2Int(0, -1), new Vector2(0f, -step), 180f, buttonSize, report);
        Arrow(rootRect, new Vector2Int(-1, 0), new Vector2(-step, 0f), 90f, buttonSize, report);
        Arrow(rootRect, new Vector2Int(1, 0), new Vector2(step, 0f), -90f, buttonSize, report);

        return root;
    }

    private static void Arrow(RectTransform parent, Vector2Int direction,
        Vector2 offset, float spin, float buttonSize,
        System.Action<Vector2Int, bool> report)
    {
        GameObject obj = new GameObject("Flecha" + direction.x + "_" + direction.y,
            typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = offset;
        rect.sizeDelta = new Vector2(buttonSize, buttonSize);

        Image face = obj.GetComponent<Image>();
        face.color = Face;

        Outline outline = obj.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(1f, -1f);

        GameObject tip = new GameObject("Punta", typeof(RectTransform), typeof(Image));
        tip.transform.SetParent(obj.transform, false);

        RectTransform tipRect = (RectTransform)tip.transform;
        tipRect.anchorMin = new Vector2(0.5f, 0.5f);
        tipRect.anchorMax = new Vector2(0.5f, 0.5f);
        tipRect.pivot = new Vector2(0.5f, 0.5f);
        tipRect.sizeDelta = new Vector2(buttonSize * 0.55f, buttonSize * 0.55f);
        tipRect.localRotation = Quaternion.Euler(0f, 0f, spin);

        Image tipImage = tip.GetComponent<Image>();
        tipImage.sprite = QuickShopIconFactory.ArrowUp(32, Color.white);
        tipImage.color = Ink;
        tipImage.raycastTarget = false;

        MobileMovePad pad = obj.AddComponent<MobileMovePad>();
        pad.direction = direction;
        pad.report = report;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        Report(true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Report(false);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Report(false);
    }

    private void OnDisable()
    {
        Report(false);
    }

    private void Report(bool down)
    {
        if (report != null) report(direction, down);
    }
}
