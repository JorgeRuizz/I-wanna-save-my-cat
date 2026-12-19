using UnityEngine;
using UnityEngine.UI;

/// <summary>Marco compartido de las ventanas de configuración de trampas.</summary>
internal sealed class TrapModalArt : MonoBehaviour
{
    private RectTransform window;
    private RectTransform backdrop;
    private RectTransform canvasRect;

    internal static Canvas GetCanvas()
    {
        return TopmostCanvas.GetMatchingGameCanvas("CanvasConfiguracionTrampas", TopmostCanvas.Order.TrapSetup);
    }

    internal static void Decorate(RectTransform rect, Sprite icon, Color accent, float headerY)
    {
        TrapModalArt art = rect.gameObject.AddComponent<TrapModalArt>();
        art.window = rect;
        art.canvasRect = (RectTransform)rect.GetComponentInParent<Canvas>().transform;

        Image dim = AddImage(rect, "Fondo modal");
        dim.color = new Color32(10, 6, 17, 238);
        dim.raycastTarget = true;
        art.backdrop = dim.rectTransform;

        Image frame = AddImage(rect, "Marco");
        frame.rectTransform.anchorMin = Vector2.zero;
        frame.rectTransform.anchorMax = Vector2.one;
        frame.rectTransform.offsetMin = Vector2.zero;
        frame.rectTransform.offsetMax = Vector2.zero;
        MedievalMenuArt.Style(frame, MedievalMenuArt.MagicPanel, Color.white);

        Image header = AddImage(rect, "Cabecera");
        RectTransform heading = header.rectTransform;
        heading.anchorMin = new Vector2(0f, 1f);
        heading.anchorMax = Vector2.one;
        heading.anchoredPosition = new Vector2(0f, -headerY);
        heading.sizeDelta = new Vector2(-22f, 44f);
        MedievalMenuArt.Style(header, MedievalMenuArt.MagicHeader, Color.white);

        Image plate = AddImage(heading, "Placa");
        MedievalMenuArt.Style(plate, MedievalMenuArt.Slot, accent);
        plate.rectTransform.anchorMin = plate.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        plate.rectTransform.anchoredPosition = new Vector2(25f, 0f);
        plate.rectTransform.sizeDelta = new Vector2(32f, 32f);

        Image emblem = AddImage(plate.transform, "Icono");
        emblem.sprite = icon;
        emblem.preserveAspect = true;
        emblem.rectTransform.sizeDelta = new Vector2(26f, 26f);

        art.Fit();
    }

    private static Image AddImage(Transform parent, string name)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        Image image = obj.GetComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    private void OnEnable() => Fit();
    private void LateUpdate() => Fit();

    private void Fit()
    {
        if (canvasRect == null || backdrop == null || Screen.width <= 0 || Screen.height <= 0) return;
        Vector2 canvasSize = canvasRect.rect.size;
        if (canvasSize.x <= 0f || canvasSize.y <= 0f) return;

        Rect safe = Screen.safeArea;
        Vector2 unitsPerPixel = new Vector2(canvasSize.x / Screen.width, canvasSize.y / Screen.height);
        Vector2 available = Vector2.Scale(safe.size, unitsPerPixel) - Vector2.one * 24f;
        float scale = Mathf.Clamp(Mathf.Min(available.x / window.rect.width, available.y / window.rect.height), 0.05f, 1f);
        Vector2 offset = Vector2.Scale(safe.center - new Vector2(Screen.width, Screen.height) * 0.5f, unitsPerPixel);
        window.anchoredPosition = offset;
        window.localScale = new Vector3(scale, scale, 1f);
        backdrop.anchoredPosition = -offset / scale;
        backdrop.sizeDelta = canvasSize / scale;
    }
}
