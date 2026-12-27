using UnityEngine;
using UnityEngine.UI;

/// <summary>Controles compartidos del Peso del mundo y el Puente de ceniza.
/// Reciben los callbacks de cada juego sin hacerse cargo de su sesión.</summary>
internal static class BookChallengeHud
{
    internal const float PadReserve = 124f;
    internal static Sprite Difficulty(DifficultyLevel level)
    {
        return level == DifficultyLevel.Facil ? BannerSymbols.Leaf
            : level == DifficultyLevel.Normal ? BannerSymbols.Star : BannerSymbols.Flame;
    }

    // Las tres placas comparten arte y tipografía. Solo los dos botones
    // interceptan pulsaciones; la esquina del reloj sigue siendo jugable.
    internal static Text Plate(Transform parent, string name, float offset, float width,
        Sprite glyph, Color tint, UnityEngine.Events.UnityAction press)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        Image background = obj.GetComponent<Image>();
        RectTransform rect = background.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(offset > 0f ? 0f : 1f, 1f);
        rect.anchoredPosition = new Vector2(offset, -6f);
        rect.sizeDelta = new Vector2(width, 28f);
        MedievalMenuArt.Style(background, press == null ? MedievalMenuArt.Slot : MedievalMenuArt.Button, tint);
        background.pixelsPerUnitMultiplier = 1.8f;
        background.raycastTarget = press != null;
        if (press != null)
        {
            Button button = obj.AddComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(press);
        }

        Image icon = new GameObject("Emblema", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        icon.transform.SetParent(rect, false);
        icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        icon.rectTransform.anchoredPosition = new Vector2(16f, 0f);
        icon.rectTransform.sizeDelta = Vector2.one * 16f;
        icon.sprite = glyph;
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        Text label = new GameObject("Texto", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(rect, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(24f, 2f);
        label.rectTransform.offsetMax = new Vector2(-7f, -2f);
        label.font = UiFont.Pixel;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = MedievalMenuArt.Text;
        label.raycastTarget = false;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 9;
        label.resizeTextMaxSize = label.fontSize = press == null ? 13 : 11;
        return label;
    }

    internal static Image Progress(Transform parent, float currentProgress, bool bridge, bool circuit = false)
    {
        GameObject trackObject = new GameObject("ProgresoDelRecorrido", typeof(RectTransform), typeof(Image));
        trackObject.transform.SetParent(parent, false);

        RectTransform trackRect = trackObject.GetComponent<RectTransform>();
        // Los botones de pausa y salida ocupan la franja superior. El progreso
        // ahora vive centrado en el borde inferior para no quedar debajo de
        // ninguno de ellos.
        trackRect.anchorMin = new Vector2(0.2f, 0f);
        trackRect.anchorMax = new Vector2(0.8f, 0f);
        trackRect.pivot = new Vector2(0.5f, 0f);
        trackRect.anchoredPosition = new Vector2(0f, 7f);
        trackRect.sizeDelta = new Vector2(0f, 13f);
        if ((bridge || circuit) && InputMode.IsTouch)
        {
            // El pad del puente ocupa el rincón inferior izquierdo.
            trackRect.anchorMin = Vector2.zero;
            trackRect.anchorMax = new Vector2(1f, 0f);
            trackRect.offsetMin = new Vector2(PadReserve + 8f, 7f);
            trackRect.offsetMax = new Vector2(-18f, 20f);
        }

        Image track = trackObject.GetComponent<Image>();
        MedievalMenuArt.Style(track, MedievalMenuArt.Slot, Color.white);
        track.pixelsPerUnitMultiplier = 3f;
        track.raycastTarget = false;

        GameObject fillObject = new GameObject("Relleno", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(trackObject.transform, false);
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(6f, 3f);
        fillRect.offsetMax = new Vector2(-6f, -3f);

        Image progressBarFill = fillObject.GetComponent<Image>();
        progressBarFill.type = Image.Type.Filled;
        progressBarFill.fillMethod = Image.FillMethod.Horizontal;
        progressBarFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        progressBarFill.fillAmount = currentProgress;
        progressBarFill.sprite = BalanceBookArt.Progress;
        progressBarFill.raycastTarget = false;
        for (int end = 0; end < 2; end++)
        {
            Image jewel = new GameObject("Broche", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            jewel.transform.SetParent(trackRect, false);
            jewel.rectTransform.anchorMin = jewel.rectTransform.anchorMax = new Vector2(end, 0.5f);
            jewel.rectTransform.anchoredPosition = Vector2.zero;
            jewel.rectTransform.sizeDelta = Vector2.one * 15f;
            jewel.sprite = circuit ? CircuitBookArt.Amber : bridge ? BalanceBookArt.Sapphire : BalanceBookArt.Clasp;
            jewel.raycastTarget = false;
        }
        return progressBarFill;
    }
}
