using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// El primer cartel de la partida: "¿con qué vas a jugar?".
///
/// ====================== VA ANTES QUE TODO ======================
///
/// Antes que el idioma y antes que las ranuras, porque de la respuesta
/// dependen los controles con los que el jugador va a contestar los otros dos
/// carteles. Se encadena en los dos puntos de entrada del juego
/// (`LevelIntroSequence` y `RooftopTutorial`), igual que el de idioma: el que
/// llegue primero lo muestra y el otro no hace nada.
///
/// ====================== ES UN CLON DEL DE IDIOMA ======================
///
/// A propósito, igual que `GridMovementPrompt` es un clon del de dificultad:
/// mismo Canvas, mismo `PlayerInputLock`, misma pausa, mismo pixel art
/// dibujado por código y mismo `IsOpen` para que la corrutina de arranque
/// espere. Lo único distinto son los dos dibujos y a qué llaman.
/// </summary>
public sealed class InputModePrompt : MonoBehaviour
{
    private static bool alreadyShownThisSession;
    private static Font pixelFont;

    private GameObject root;
    private bool ownsPause;
    private bool ownsInputLock;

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

        Canvas canvas = TopmostCanvas.GetMatchingGameCanvas("SelectorControlesCanvas",
            TopmostCanvas.Order.Menu + 110);
        if (canvas == null) return false;
        alreadyShownThisSession = true;

        GameObject host = new GameObject("SelectorControlesInicial", typeof(RectTransform));
        host.transform.SetParent(canvas.transform, false);
        InputModePrompt prompt = host.AddComponent<InputModePrompt>();
        prompt.Build();
        return true;
    }

    private void Build()
    {
        root = gameObject;
        Stretch(GetComponent<RectTransform>());

        Image shade = gameObject.AddComponent<Image>();
        shade.color = new Color(0.025f, 0.035f, 0.075f, 0.96f);
        shade.raycastTarget = true;

        GameObject panel = Rect("Panel", transform);
        Center(panel.GetComponent<RectTransform>(), new Vector2(620f, 330f));
        panel.AddComponent<Image>().color = new Color(0.65f, 0.48f, 0.18f, 1f);

        GameObject inner = Rect("Fondo", panel.transform);
        StretchInset(inner.GetComponent<RectTransform>(), 4f);
        inner.AddComponent<Image>().color = new Color(0.065f, 0.075f, 0.12f, 1f);

        AddText(panel.transform, "Titulo", "¿CÓMO VAS A JUGAR?",
            new Vector2(0f, 118f), new Vector2(570f, 45f), 25, new Color(1f, 0.83f, 0.28f), FontStyle.Bold);
        AddText(panel.transform, "Ayuda", "Elige los controles de esta partida",
            new Vector2(0f, 79f), new Vector2(570f, 32f), 15, new Color(0.85f, 0.89f, 0.98f), FontStyle.Normal);

        CreateModeButton(panel.transform, "Computadora", "COMPUTADORA", "TECLADO Y MOUSE",
            BuildDesktopIcon(), new Vector2(-145f, -14f), InputModeKind.Pointer);
        CreateModeButton(panel.transform, "Celular", "CELULAR", "BOTONES EN PANTALLA",
            BuildPhoneIcon(), new Vector2(145f, -14f), InputModeKind.Touch);

        AddText(panel.transform, "Pie", "Puedes cambiar esta elección la próxima vez que abras el juego",
            new Vector2(0f, -137f), new Vector2(570f, 28f), 13, new Color(0.62f, 0.68f, 0.8f), FontStyle.Normal);

        IsOpen = true;
        MobileTouchHud.HideForStartupSelection();
        PlayerInputLock.Acquire();
        ownsInputLock = true;
        ownsPause = true;
        GameplayTimeScale.RequestPause(this);
        transform.SetAsLastSibling();
    }

    private void CreateModeButton(Transform parent, string objectName, string title,
        string subtitle, Sprite icon, Vector2 position, InputModeKind mode)
    {
        GameObject buttonObject = Rect(objectName, parent);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        Center(rect, new Vector2(245f, 165f));
        rect.anchoredPosition = position;

        Image background = buttonObject.AddComponent<Image>();
        bool preferred = InputMode.Preferred == mode;
        background.color = preferred
            ? new Color(0.23f, 0.25f, 0.19f, 1f)
            : new Color(0.15f, 0.2f, 0.31f, 1f);

        if (preferred)
        {
            Outline outline = buttonObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.82f, 0.28f, 0.95f);
            outline.effectDistance = new Vector2(2f, 2f);
        }

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(() => Choose(mode));
        if (preferred && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(buttonObject);

        GameObject iconObject = Rect("Dibujo", buttonObject.transform);
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        Center(iconRect, new Vector2(120f, 82f));
        iconRect.anchoredPosition = new Vector2(0f, 30f);
        Image image = iconObject.AddComponent<Image>();
        image.sprite = icon;
        image.preserveAspect = true;
        image.raycastTarget = false;

        AddText(buttonObject.transform, "Titulo", title,
            new Vector2(0f, -36f), new Vector2(220f, 30f), 21, Color.white, FontStyle.Bold);
        AddText(buttonObject.transform, "Detalle", subtitle,
            new Vector2(0f, -61f), new Vector2(220f, 22f), 12, new Color(0.82f, 0.86f, 0.94f), FontStyle.Normal);
    }

    private void Choose(InputModeKind mode)
    {
        InputMode.Select(mode);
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

    // ====================== LOS DOS DIBUJOS ======================
    //
    // Pixel art por código, como las banderas del cartel de idioma: a este
    // tamaño lo único que se lee de un ícono es su silueta, y una pantalla
    // ancha con patas contra un rectángulo alto de bordes redondeados se
    // distinguen de un vistazo sin tener que leer el texto de abajo.

    private static Sprite BuildDesktopIcon()
    {
        Texture2D tex = NewIconTexture();
        Color marco = new Color(0.72f, 0.78f, 0.9f);
        Color pantalla = new Color(0.16f, 0.52f, 0.78f);
        Color teclas = new Color(0.55f, 0.6f, 0.72f);

        // El monitor: marco, adentro la pantalla encendida.
        DrawRect(tex, 8, 24, 48, 34, marco);
        DrawRect(tex, 11, 27, 42, 28, pantalla);

        // El pie y la base.
        DrawRect(tex, 28, 18, 8, 6, marco);
        DrawRect(tex, 20, 15, 24, 3, marco);

        // Y el teclado, para que no se confunda con una tableta.
        DrawRect(tex, 14, 6, 36, 7, marco);
        for (int x = 17; x < 48; x += 4) DrawRect(tex, x, 8, 2, 3, teclas);

        return MakeSprite(tex, "IconoComputadoraPixel");
    }

    private static Sprite BuildPhoneIcon()
    {
        Texture2D tex = NewIconTexture();
        Color marco = new Color(0.72f, 0.78f, 0.9f);
        Color pantalla = new Color(0.18f, 0.6f, 0.45f);
        Color dedo = new Color(0.98f, 0.85f, 0.6f);

        // El cuerpo, alto y angosto, con las esquinas comidas para que se lea
        // redondeado sin tener que dibujar una curva.
        DrawRect(tex, 20, 6, 24, 52, marco);
        tex.SetPixel(20, 6, Color.clear);
        tex.SetPixel(43, 6, Color.clear);
        tex.SetPixel(20, 57, Color.clear);
        tex.SetPixel(43, 57, Color.clear);

        DrawRect(tex, 23, 12, 18, 40, pantalla);

        // El botón de abajo y la bocina de arriba.
        DrawRect(tex, 30, 8, 4, 2, new Color(0.4f, 0.45f, 0.55f));
        DrawRect(tex, 28, 54, 8, 2, new Color(0.4f, 0.45f, 0.55f));

        // Y un dedo apoyado en la pantalla, que es de lo que habla el cartel.
        DrawRect(tex, 33, 20, 5, 12, dedo);
        DrawRect(tex, 32, 30, 7, 4, dedo);

        return MakeSprite(tex, "IconoCelularPixel");
    }

    private static Texture2D NewIconTexture()
    {
        Texture2D tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color empty = Color.clear;
        for (int y = 0; y < tex.height; y++)
            for (int x = 0; x < tex.width; x++) tex.SetPixel(x, y, empty);

        return tex;
    }

    private static void DrawRect(Texture2D tex, int x, int y, int width, int height, Color color)
    {
        for (int py = y; py < y + height; py++)
            for (int px = x; px < x + width; px++)
            {
                if (px < 0 || py < 0 || px >= tex.width || py >= tex.height) continue;
                tex.SetPixel(px, py, color);
            }
    }

    private static Sprite MakeSprite(Texture2D texture, string name)
    {
        texture.Apply(false, true);
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), 100f);
        sprite.name = name;
        return sprite;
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
}
