using UnityEngine;
using UnityEngine.UI;

/// <summary>Plano de las dos caras de estado. Las medidas incluyen los 4 px
/// de margen del naipe de habilidades y la ventana de 66 x 32 píxeles a escala doble.</summary>
internal static class StatusCardLayout
{
    internal static void Prepare(AbilityCardFactory.Card card, string name, Sprite frame, bool curse)
    {
        RectTransform root = card.Root;
        root.name = name;
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 1f);
        root.anchoredPosition = Vector2.zero;
        card.Frame.sprite = frame;
        card.ArtBand.transform.parent.GetComponent<Image>().enabled = false;
        Band(card.Family, 8, 17, 14, 11);
        Band(card.Name, 92, 24, 9, 11);
        Band(card.Effect, 120, 58, curse ? 13 : 9, 10);
        card.Effect.lineSpacing = 0.92f;
        card.ArtBand.enabled = curse;
        Place(card.ArtBand.rectTransform, 6, 22, 132, 64);
        card.Art.rectTransform.offsetMin = card.Art.rectTransform.offsetMax = Vector2.zero;
    }

    internal static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f,1f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x,-y);
    }

    private static void Band(Text label, int top, int height, int margin, int size)
    {
        Image band = label.transform.parent.GetComponent<Image>();
        band.enabled = false;
        Place(band.rectTransform, margin-4, top-4, AbilityCardFactory.CardWidth-2*margin, height);
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        Fit(label, size);
    }

    private static void Fit(Text label, int size)
    {
        // Ambas barajas ya traen sus dos idiomas. Evitar el segundo barrido de traducción.
        SelfLocalizedText.Mark(label);
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 8;
        label.resizeTextMaxSize = label.fontSize = size;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
    }

    internal static Text Label(RectTransform root, string name, int x, int y, int w, int h)
    {
        Text label = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(root, false);
        Place(label.rectTransform, x,y,w,h);
        label.font = UiFont.Pixel;
        label.alignment = TextAnchor.MiddleCenter;
        label.fontStyle = FontStyle.Bold;
        label.raycastTarget = false;
        Fit(label, 10);
        return label;
    }

    internal static Image Picture(RectTransform root, string name, int x, int y, int w, int h)
    {
        Image image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(root, false);
        Place(image.rectTransform, x,y,w,h);
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }
}
