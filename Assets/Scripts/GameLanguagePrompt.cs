using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Selector de idioma mostrado una vez al iniciar cada ejecución del
/// juego. Las banderas se dibujan en pixel art por código, sin assets externos.</summary>
public sealed class GameLanguagePrompt : MonoBehaviour
{
    private static bool alreadyShownThisSession;
    private GameObject root;
    private bool ownsPause;
    private bool ownsInputLock;
    private static Font pixelFont;

    public static bool IsOpen { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        alreadyShownThisSession = false;
        IsOpen = false;
        pixelFont = null;
    }

    public static bool ShowAtRunStart()
    {
        if (alreadyShownThisSession || IsOpen) return false;

        Canvas canvas = TopmostCanvas.GetMatchingGameCanvas("SelectorIdiomaCanvas", TopmostCanvas.Order.Menu + 100);
        if (canvas == null) return false;
        alreadyShownThisSession = true;

        GameObject host = new GameObject("SelectorIdiomaInicial", typeof(RectTransform));
        host.transform.SetParent(canvas.transform, false);
        GameLanguagePrompt prompt = host.AddComponent<GameLanguagePrompt>();
        prompt.Build();
        return true;
    }

    private void Build()
    {
        root = gameObject;
        RectTransform full = GetComponent<RectTransform>();
        Stretch(full);

        Image shade = gameObject.AddComponent<Image>();
        shade.color = new Color(0.025f, 0.035f, 0.075f, 0.96f);
        shade.raycastTarget = true;

        GameObject panel = Rect("Panel", transform);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        Center(panelRect, new Vector2(620f, 330f));
        Image border = panel.AddComponent<Image>();
        border.color = new Color(0.65f, 0.48f, 0.18f, 1f);

        GameObject inner = Rect("Fondo", panel.transform);
        RectTransform innerRect = inner.GetComponent<RectTransform>();
        StretchInset(innerRect, 4f);
        inner.AddComponent<Image>().color = new Color(0.065f, 0.075f, 0.12f, 1f);

        Color gold = new Color(1f, 0.83f, 0.28f);
        Color help = new Color(0.85f, 0.89f, 0.98f);
        AddText(panel.transform, "TituloES", "ELIGE TU IDIOMA",
            new Vector2(-145f, 118f), new Vector2(280f, 40f), 19, gold, FontStyle.Bold);
        AddText(panel.transform, "TituloEN", "CHOOSE YOUR LANGUAGE",
            new Vector2(145f, 118f), new Vector2(280f, 40f), 19, gold, FontStyle.Bold);
        AddText(panel.transform, "AyudaES", "Selecciona para empezar",
            new Vector2(-145f, 79f), new Vector2(270f, 30f), 15, help, FontStyle.Normal);
        AddText(panel.transform, "AyudaEN", "Select to begin",
            new Vector2(145f, 79f), new Vector2(270f, 30f), 15, help, FontStyle.Normal);

        CreateLanguageButton(panel.transform, "Espanol", "ESPAÑOL", "MÉXICO", BuildMexicoFlag(),
            new Vector2(-145f, -14f), GameLanguageCode.Spanish);
        CreateLanguageButton(panel.transform, "English", "ENGLISH", "UNITED STATES", BuildUsaFlag(),
            new Vector2(145f, -14f), GameLanguageCode.English);

        Color foot = new Color(0.62f, 0.68f, 0.8f);
        AddText(panel.transform, "PieES", "Cambia al reiniciar",
            new Vector2(-145f, -137f), new Vector2(270f, 28f), 13, foot, FontStyle.Normal);
        AddText(panel.transform, "PieEN", "Change on next launch",
            new Vector2(145f, -137f), new Vector2(270f, 28f), 13, foot, FontStyle.Normal);

        IsOpen = true;
        MobileTouchHud.HideForStartupSelection();
        PlayerInputLock.Acquire();
        ownsInputLock = true;
        ownsPause = true;
        GameplayTimeScale.RequestPause(this);
        transform.SetAsLastSibling();
    }

    private void CreateLanguageButton(Transform parent, string objectName, string language,
        string country, Sprite flag, Vector2 position, GameLanguageCode code)
    {
        GameObject buttonObject = Rect(objectName, parent);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        Center(rect, new Vector2(245f, 165f));
        rect.anchoredPosition = position;
        Image background = buttonObject.AddComponent<Image>();
        bool selected = GameLanguage.Current == code;
        background.color = selected
            ? new Color(0.23f, 0.25f, 0.19f, 1f)
            : new Color(0.15f, 0.2f, 0.31f, 1f);
        if (selected)
        {
            Outline outline = buttonObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.82f, 0.28f, 0.95f);
            outline.effectDistance = new Vector2(2f, 2f);
        }
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(() => Choose(code));
        if (selected && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(buttonObject);

        GameObject flagObject = Rect("Bandera", buttonObject.transform);
        RectTransform flagRect = flagObject.GetComponent<RectTransform>();
        Center(flagRect, new Vector2(142f, 82f));
        flagRect.anchoredPosition = new Vector2(0f, 30f);
        Image image = flagObject.AddComponent<Image>();
        image.sprite = flag;
        image.preserveAspect = true;
        image.raycastTarget = false;

        AddText(buttonObject.transform, "Idioma", language,
            new Vector2(0f, -36f), new Vector2(220f, 30f), 21, Color.white, FontStyle.Bold);
        AddText(buttonObject.transform, "Pais", country,
            new Vector2(0f, -61f), new Vector2(220f, 22f), 13, new Color(0.82f, 0.86f, 0.94f), FontStyle.Normal);
    }

    private void Choose(GameLanguageCode language)
    {
        GameLanguage.Select(language);
        IsOpen = false;
        if (ownsInputLock)
        {
            PlayerInputLock.Release();
            ownsInputLock = false;
        }
        if (ownsPause)
        {
            ownsPause = false;
            GameplayTimeScale.Release(this);
        }
        Destroy(root);
    }

    private void OnDestroy()
    {
        if (IsOpen) IsOpen = false;
        if (ownsInputLock) PlayerInputLock.Release();
        ownsInputLock = false;
        if (ownsPause) GameplayTimeScale.Release(this);
        ownsPause = false;
    }

    private static void AddText(Transform parent, string name, string content, Vector2 position,
        Vector2 size, int fontSize, Color color, FontStyle style)
    {
        GameObject obj = Rect(name, parent);
        RectTransform rect = obj.GetComponent<RectTransform>();
        Center(rect, size);
        rect.anchoredPosition = position;
        Text text = obj.AddComponent<Text>();
        text.font = GetPixelFont();
        text.text = content;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
    }

    private static Font GetPixelFont()
    {
        if (pixelFont != null) return pixelFont;
        pixelFont = Resources.Load<Font>("PixelifySans-Regular");
        if (pixelFont == null) pixelFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return pixelFont;
    }

    private static GameObject Rect(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private static void Center(RectTransform rect, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void StretchInset(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static Sprite BuildMexicoFlag()
    {
        Texture2D tex = NewFlagTexture();
        Color green = new Color(0.0f, 0.39f, 0.24f);
        Color white = Color.white;
        Color red = new Color(0.81f, 0.07f, 0.16f);
        for (int y = 0; y < tex.height; y++)
            for (int x = 0; x < tex.width; x++)
                tex.SetPixel(x, y, x < tex.width / 3 ? green : x < tex.width * 2 / 3 ? white : red);

        // Águila simplificada pixelada al centro del escudo, sin importar una imagen externa.
        Color emblem = new Color(0.53f, 0.35f, 0.12f);
        DrawRect(tex, 45, 25, 6, 11, emblem);
        DrawRect(tex, 41, 27, 4, 4, emblem);
        DrawRect(tex, 51, 28, 5, 3, emblem);
        DrawRect(tex, 44, 22, 11, 3, new Color(0.18f, 0.48f, 0.25f));
        return MakeSprite(tex, "BanderaMexicoPixel");
    }

    private static Sprite BuildUsaFlag()
    {
        Texture2D tex = NewFlagTexture();
        Color red = new Color(0.7f, 0.08f, 0.16f);
        Color white = new Color(0.97f, 0.96f, 0.91f);
        int stripe = tex.height / 13;
        for (int y = 0; y < tex.height; y++)
            for (int x = 0; x < tex.width; x++)
            {
                int row = y / stripe;
                tex.SetPixel(x, y, y >= tex.height - 7 * stripe && x < tex.width * 0.42f ? new Color(0.1f, 0.18f, 0.39f) :
                    (row % 2 == 0 ? red : white));
            }

        // 50 estrellas claras en una matriz compacta de pixel art (5 x 10).
        Color star = new Color(1f, 0.97f, 0.83f);
        for (int row = 0; row < 5; row++)
            for (int col = 0; col < 10; col++)
            {
                int cx = 4 + col * 3;
                int cy = tex.height - 5 - row * 6;
                tex.SetPixel(cx, cy, star);
                tex.SetPixel(cx - 1, cy, star);
                tex.SetPixel(cx + 1, cy, star);
                tex.SetPixel(cx, cy - 1, star);
                tex.SetPixel(cx, cy + 1, star);
            }
        return MakeSprite(tex, "BanderaUSAPixel");
    }

    private static Texture2D NewFlagTexture()
    {
        Texture2D tex = new Texture2D(96, 64, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    private static void DrawRect(Texture2D tex, int x, int y, int width, int height, Color color)
    {
        for (int py = y; py < y + height; py++)
            for (int px = x; px < x + width; px++) tex.SetPixel(px, py, color);
    }

    private static Sprite MakeSprite(Texture2D texture, string name)
    {
        texture.Apply(false, true);
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), 100f);
        sprite.name = name;
        return sprite;
    }
}
