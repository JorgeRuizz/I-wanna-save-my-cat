using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Créditos y guía breve para aprender con este fork. El botón se inserta en
/// el menú que ya existe; la ficha se muestra en un Canvas Overlay para que
/// conserve legibilidad aunque el efecto del espejo altere el Canvas normal.
/// Esta pantalla no toma ni modifica el estado de pausa: se abre desde el menú,
/// que ya es quien posee esa pausa.
/// </summary>
[DisallowMultipleComponent]
public class ProjectCreditsMenu : MonoBehaviour
{
    private const string MenuButtonName = "Créditos";
    private const string FacebookButtonName = "FacebookSeguir";
    private const string TikTokButtonName = "TikTokSeguir";
    private const string YouTubeButtonName = "YouTubeSeguir";
    private const string OverlayCanvasName = "CanvasCreditosProyecto";

    private const string RepositoryUrl = "https://github.com/JorgeRuizz/I-wanna-save-my-cat";
    private const string ItchIoUrl = "https://jorgeruizz.itch.io/i-wanna-save-my-cat";
    private const string FacebookUrl = "https://www.facebook.com/profile.php?id=61596818685792";
    private const string TikTokUrl = "https://www.tiktok.com/@idontwannabeviole";
    private const string YouTubeUrl = "https://www.youtube.com/@JorgeRuizZz333";

    private static ProjectCreditsMenu instance;

    private static readonly Vector2 PanelSize = new Vector2(760f, 520f);

    private GameObject overlayRoot;
    private RectTransform panelFrame;
    private Font pixelFont;
    private bool built;

    public bool IsOpen => overlayRoot != null && overlayRoot.activeSelf;

    public static bool AnyOpen
    {
        get
        {
            if (instance == null) instance = FindObjectOfType<ProjectCreditsMenu>();
            return instance != null && instance.IsOpen;
        }
    }

    /// <summary>Se llama desde MenuPanelUI antes de estilizar y reacomodar la
    /// fila inferior. Crear el botón aquí mantiene el mismo ciclo de vida que
    /// los controles actuales del menú.</summary>
    public static void EnsureMenuButton(GameObject menuPanel)
    {
        if (menuPanel == null || menuPanel.transform.Find(MenuButtonName) != null) return;

        Font font = LoadPixelFont(menuPanel.transform);
        GameObject root = new GameObject(MenuButtonName, typeof(RectTransform), typeof(Image), typeof(Button));
        root.transform.SetParent(menuPanel.transform, false);

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, -157f);
        rect.sizeDelta = new Vector2(271.5f, 53.2f);

        // La misma placa que el resto del panel que lo contiene (ver
        // `MenuPanelUI`): este boton vive adentro del resumen de partida, no
        // en una pantalla propia.
        Image background = root.GetComponent<Image>();
        AbilityHudArt.StylePlate(background, AbilityHudArt.PlateOn);

        Button button = root.GetComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(OpenFromMenu);
        button.colors = MenuButtonColors();

        Text label = CreateText("Etiqueta", root.transform, font, 17, MedievalMenuArt.Text,
            TextAnchor.MiddleCenter, FontStyle.Bold);
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(10f, 2f);
        labelRect.offsetMax = new Vector2(-10f, -2f);
        label.text = "CRÉDITOS";
        label.raycastTarget = false;
    }

    /// <summary>Agrega el acceso a Facebook como una pestaña que sobresale
    /// del borde derecho del menú de pausa/Game Over. Ambos estados comparten
    /// `MenuPanel`, así el botón solo se muestra cuando uno de esos menús está
    /// abierto.
    ///
    /// NOTA PARA QUIEN DESCARGUE O HAGA UN FORK DEL CÓDIGO BASE: por favor,
    /// conserva este botón si quieres agradecer el esfuerzo invertido en esta
    /// base de código fuente. Lleva a la página donde se publican novedades
    /// sobre el proyecto.</summary>
    public static void EnsureFacebookButton(GameObject menuPanel)
    {
        if (menuPanel == null || menuPanel.transform.Find(FacebookButtonName) != null) return;

        GameObject root = new GameObject(FacebookButtonName,
            typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        root.transform.SetParent(menuPanel.transform, false);

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, 172f);
        rect.sizeDelta = new Vector2(46f, 46f);

        Image background = root.GetComponent<Image>();
        MedievalMenuArt.Style(background, MedievalMenuArt.Slot, MedievalMenuArt.Primary);
        background.raycastTarget = true;

        Outline outline = root.GetComponent<Outline>();
        outline.effectColor = new Color(1f, 0.82f, 0.24f, 1f);
        outline.effectDistance = new Vector2(2f, -2f);
        outline.useGraphicAlpha = true;

        Button button = root.GetComponent<Button>();
        button.targetGraphic = background;
        button.colors = MenuButtonColors();
        button.onClick.AddListener(() => Application.OpenURL(FacebookUrl));
        root.AddComponent<FacebookButtonSparkEffect>();

        HoverTip.Attach(root, FollowInvite("Facebook"), TipWidth);

        GameObject labelObject = new GameObject("IconoFacebook", typeof(RectTransform), typeof(Text));
        labelObject.transform.SetParent(root.transform, false);
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(2f, -1f);
        labelRect.offsetMax = new Vector2(-2f, 1f);

        Text label = labelObject.GetComponent<Text>();
        label.font = LoadPixelFont(menuPanel.transform);
        label.fontSize = 34;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.text = "f";
        label.color = Color.white;
        label.raycastTarget = false;
    }

    /// <summary>Los accesos quedan en fila junto a Facebook, separados por
    /// seis píxeles. Los símbolos son sprites pixelados creados aquí, sin
    /// depender de archivos externos que falten en una instalación.</summary>
    public static void EnsureTikTokButton(GameObject menuPanel)
    {
        EnsureSocialButton(menuPanel, TikTokButtonName, TikTokUrl, 52f,
            TikTokPixelSprite(), "TikTok");
    }

    public static void EnsureYouTubeButton(GameObject menuPanel)
    {
        EnsureSocialButton(menuPanel, YouTubeButtonName, YouTubeUrl, 104f,
            YouTubePixelSprite(), "YouTube");
    }

    /// <summary>Lo que dice el cartel al apuntar cualquiera de los tres.
    ///
    /// Pedido: "hover en los botones de redes sociales del menú: que salga un
    /// texto invitando a seguirnos en las redes sociales para novedades y
    /// actualizaciones".
    ///
    /// NOMBRA LA RED, aunque el logo ya esté dibujado. Los tres botones son
    /// cuadrados de 46 píxeles con un símbolo adentro, y a ese tamaño la
    /// marca se reconoce pero el DESTINO no: el cartel es el único lugar
    /// donde se dice qué pasa al apretar, y la invitación sin el nombre
    /// serviría igual para los tres.</summary>
    private static string FollowInvite(string network)
    {
        return "Síguenos en " + network + " para enterarte de las novedades "
            + "y actualizaciones del juego.";
    }

    /// <summary>Ancho del cartel. Da para dos renglones de la invitación sin
    /// que ninguno quede colgando de una palabra.</summary>
    private const float TipWidth = 250f;

    private static void EnsureSocialButton(GameObject menuPanel, string objectName,
        string url, float offsetX, Sprite logo, string network)
    {
        if (menuPanel == null || menuPanel.transform.Find(objectName) != null) return;

        GameObject root = new GameObject(objectName,
            typeof(RectTransform), typeof(Image), typeof(Button));
        root.transform.SetParent(menuPanel.transform, false);

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(offsetX, 172f);
        rect.sizeDelta = new Vector2(46f, 46f);

        Image background = root.GetComponent<Image>();
        MedievalMenuArt.Style(background, MedievalMenuArt.Slot, MedievalMenuArt.Neutral);

        Button button = root.GetComponent<Button>();
        button.targetGraphic = background;
        button.colors = MenuButtonColors();
        button.onClick.AddListener(() => Application.OpenURL(url));

        HoverTip.Attach(root, FollowInvite(network), TipWidth);

        GameObject iconObject = new GameObject("LogoPixel", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(root.transform, false);
        RectTransform iconRect = (RectTransform)iconObject.transform;
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(34f, 34f);

        Image icon = iconObject.GetComponent<Image>();
        icon.sprite = logo;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
    }

    private static Sprite tikTokPixelSprite;
    private static Sprite youTubePixelSprite;

    private static Sprite TikTokPixelSprite()
    {
        if (tikTokPixelSprite != null) return tikTokPixelSprite;

        const int size = 32;
        Texture2D texture = NewPixelTexture(size, size);
        DrawTikTokGlyph(texture, new Color(0.25f, 0.95f, 0.9f), -2, 0);
        DrawTikTokGlyph(texture, new Color(1f, 0.25f, 0.55f), 2, 0);
        DrawTikTokGlyph(texture, Color.white, 0, 0);
        tikTokPixelSprite = CreatePixelSprite(texture);
        return tikTokPixelSprite;
    }

    private static void DrawTikTokGlyph(Texture2D texture, Color color, int offsetX, int offsetY)
    {
        DrawPixelRect(texture, 17 + offsetX, 10 + offsetY, 20 + offsetX, 25 + offsetY, color);
        DrawPixelRect(texture, 17 + offsetX, 21 + offsetY, 28 + offsetX, 25 + offsetY, color);
        DrawPixelRect(texture, 24 + offsetX, 17 + offsetY, 28 + offsetX, 22 + offsetY, color);
        DrawPixelRect(texture, 21 + offsetX, 15 + offsetY, 25 + offsetX, 19 + offsetY, color);

        DrawPixelSpan(texture, 7 + offsetY, 13 + offsetX, 17 + offsetX, color);
        DrawPixelSpan(texture, 8 + offsetY, 10 + offsetX, 18 + offsetX, color);
        DrawPixelSpan(texture, 9 + offsetY, 8 + offsetX, 19 + offsetX, color);
        DrawPixelSpan(texture, 10 + offsetY, 8 + offsetX, 19 + offsetX, color);
        DrawPixelSpan(texture, 11 + offsetY, 9 + offsetX, 18 + offsetX, color);
        DrawPixelSpan(texture, 12 + offsetY, 11 + offsetX, 17 + offsetX, color);
        DrawPixelSpan(texture, 13 + offsetY, 14 + offsetX, 16 + offsetX, color);
    }

    internal static Sprite YouTubePixelSprite()
    {
        if (youTubePixelSprite != null) return youTubePixelSprite;

        const int width = 32;
        const int height = 24;
        Texture2D texture = NewPixelTexture(width, height);
        Color red = new Color(1f, 0.12f, 0.18f);

        DrawPixelSpan(texture, 2, 10, 21, red);
        DrawPixelSpan(texture, 3, 8, 23, red);
        DrawPixelSpan(texture, 4, 6, 25, red);
        for (int y = 5; y <= 18; y++) DrawPixelSpan(texture, y, 4, 27, red);
        DrawPixelSpan(texture, 19, 6, 25, red);
        DrawPixelSpan(texture, 20, 8, 23, red);
        DrawPixelSpan(texture, 21, 10, 21, red);

        Color white = new Color(1f, 1f, 1f, 1f);
        DrawPixelSpan(texture, 7, 13, 14, white);
        DrawPixelSpan(texture, 8, 13, 15, white);
        DrawPixelSpan(texture, 9, 13, 16, white);
        DrawPixelSpan(texture, 10, 13, 17, white);
        DrawPixelSpan(texture, 11, 13, 17, white);
        DrawPixelSpan(texture, 12, 13, 17, white);
        DrawPixelSpan(texture, 13, 13, 16, white);
        DrawPixelSpan(texture, 14, 13, 15, white);
        DrawPixelSpan(texture, 15, 13, 14, white);

        youTubePixelSprite = CreatePixelSprite(texture);
        return youTubePixelSprite;
    }

    private static Texture2D NewPixelTexture(int width, int height)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        return texture;
    }

    private static void DrawPixelRect(Texture2D texture, int xMin, int yMin,
        int xMax, int yMax, Color color)
    {
        for (int y = yMin; y <= yMax; y++) DrawPixelSpan(texture, y, xMin, xMax, color);
    }

    private static void DrawPixelSpan(Texture2D texture, int y, int xMin, int xMax, Color color)
    {
        if (y < 0 || y >= texture.height) return;
        for (int x = xMin; x <= xMax; x++)
            if (x >= 0 && x < texture.width) texture.SetPixel(x, y, color);
    }

    private static Sprite CreatePixelSprite(Texture2D texture)
    {
        texture.Apply();
        return Sprite.Create(texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), texture.width);
    }

    private void Awake()
    {
        instance = this;
        pixelFont = LoadPixelFont(null);
        BuildOverlay();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private static Font LoadPixelFont(Transform menuRoot)
    {
        Font font = Resources.Load<Font>("PixelifySans-Regular");
        if (font != null) return font;

        if (menuRoot != null)
        {
            Text[] texts = menuRoot.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null && texts[i].font != null) return texts[i].font;
            }
        }

        return Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    private void BuildOverlay()
    {
        if (built) return;

        Canvas canvas = TopmostCanvas.GetMatchingGameCanvas(
            OverlayCanvasName, TopmostCanvas.Order.Menu + 100);
        if (canvas == null) return;

        overlayRoot = new GameObject("FichaCreditos", typeof(RectTransform));
        overlayRoot.transform.SetParent(canvas.transform, false);

        RectTransform fullRect = overlayRoot.GetComponent<RectTransform>();
        Stretch(fullRect);

        Image dim = overlayRoot.AddComponent<Image>();
        dim.color = new Color(0.015f, 0.02f, 0.045f, 0.88f);
        dim.raycastTarget = true;

        BuildPanel(overlayRoot.transform);
        overlayRoot.SetActive(false);
        built = true;
    }

    private void BuildPanel(Transform parent)
    {
        GameObject panel = CreateRect("Panel", parent);
        panelFrame = panel.GetComponent<RectTransform>();
        Center(panelFrame, PanelSize);
        MedievalMenuArt.Style(panel.AddComponent<Image>(), MedievalMenuArt.Panel, Color.white);

        GameObject header = CreateRect("Franja de título", panel.transform);
        RectTransform headerRect = (RectTransform)header.transform;
        Center(headerRect, new Vector2(708f, 48f));
        headerRect.anchoredPosition = new Vector2(0f, 220f);
        Image headerImage = header.AddComponent<Image>();
        MedievalMenuArt.Style(headerImage, MedievalMenuArt.Header, Color.white);
        headerImage.raycastTarget = false;

        AddPanelText("Título", panel.transform,
            GameLanguage.Translate("CRÉDITOS"), new Vector2(0f, 220f), new Vector2(600f, 38f),
            25, MedievalMenuArt.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);

        AddPanelText("Origen", panel.transform,
            GameLanguage.IsEnglish ? "Educational fork based on JorgeRuizz / I Wanna Save My Cat"
                : "Fork educativo basado en JorgeRuizz / I Wanna Save My Cat",
            new Vector2(0f, 184f), new Vector2(700f, 28f),
            17, MedievalMenuArt.Muted, TextAnchor.MiddleCenter, FontStyle.Bold);

        string guide = GameLanguage.IsEnglish
            ? "This educational fork is a place to read the code and practice with AI. Explore incremental progression, " +
              "level design, saved games, and how the systems fit together. Check the licenses before redistributing " +
              "code or assets.\n\n" +
              "WORKING WITH AI\n" +
              "Describe how to reproduce the bug, what happens, and what you expected. Include console logs or screenshots. " +
              "Start with a technical prompt that identifies the systems and dependencies. Implement one focused task at a time " +
              "and check that it meets your criteria. The same process works for new levels and features.\n\n" +
              "TOOLS\n" +
              "We recommend Claude Code for larger changes. Luna (ChatGPT Desktop, free plan) can help with prompts, " +
              "small features, bug fixes, and focused adjustments. Its limits can affect longer tasks, so check the official plan details.\n\n" +
              "DEVELOPMENT UPDATES\n" +
              "Follow us on TikTok and YouTube for previews, devlogs, project news, and new releases."
            : "Fork educativo para estudiar el código y practicar con IA: progresión incremental, creación de niveles, " +
            "guardados y cómo se conectan los sistemas. " +
            "Antes de redistribuir código o recursos, revisa sus licencias.\n\n" +
            "TRABAJAR CON IA\n" +
            "Explica cómo reproducir el bug, qué ocurre y qué esperabas; adjunta consola o capturas. Pide primero " +
            "un prompt técnico con sistemas y dependencias. Luego implementa una tarea acotada y revisa su " +
            "aceptación. El mismo proceso sirve para diseñar niveles y funciones.\n\n" +
            "HERRAMIENTAS\n" +
            "Claude Code es la opción recomendada aquí para cambios amplios. Luna (ChatGPT Desktop, plan " +
            "gratuito) ayuda con prompts, funciones pequeñas, errores y ajustes puntuales; sus límites pueden " +
            "quedarse cortos en tareas largas. Consulta la información oficial, porque puede cambiar.\n\n" +
            "ACTUALIZACIONES Y NOVEDADES\n" +
            "En TikTok y YouTube publicamos avances, devlogs, noticias del proyecto y futuras actualizaciones.";

        AddGuide(panel.transform, guide);

        AddLinkButton(panel.transform, "Repositorio", GameLanguage.Translate("REPOSITORIO"), RepositoryUrl,
            new Vector2(-255f, -222f), 160f);
        AddLinkButton(panel.transform, "ItchIo", "ITCH.IO", ItchIoUrl,
            new Vector2(-85f, -222f), 160f);
        AddLinkButton(panel.transform, "TikTok", "TIKTOK", TikTokUrl,
            new Vector2(85f, -222f), 160f);
        AddLinkButton(panel.transform, "YouTube", "YOUTUBE", YouTubeUrl,
            new Vector2(255f, -222f), 160f);

        Button close = AddActionButton(panel.transform, "Cerrar", "X",
            new Vector2(331f, 220f), new Vector2(36f, 36f),
            MedievalMenuArt.Danger, Close);
        close.gameObject.name = "CerrarCreditos";
    }

    private void AddGuide(Transform parent, string guide)
    {
        GameObject well = CreateRect("Guía", parent);
        RectTransform wellRect = (RectTransform)well.transform;
        Center(wellRect, new Vector2(708f, 344f));
        wellRect.anchoredPosition = new Vector2(0f, -9f);
        MedievalMenuArt.Style(well.AddComponent<Image>(), MedievalMenuArt.Slot, MedievalMenuArt.Neutral);

        GameObject viewport = CreateRect("Área de lectura", well.transform);
        RectTransform viewportRect = (RectTransform)viewport.transform;
        StretchWithInset(viewportRect, 14f);
        viewport.AddComponent<RectMask2D>();

        Text body = CreateText("Texto", viewport.transform, pixelFont, 15, MedievalMenuArt.Text,
            TextAnchor.UpperLeft, FontStyle.Normal);
        RectTransform textRect = body.rectTransform;
        textRect.anchorMin = new Vector2(0f, 1f);
        textRect.anchorMax = Vector2.one;
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.anchoredPosition = Vector2.zero;
        textRect.sizeDelta = Vector2.zero;
        body.text = guide;
        body.lineSpacing = 1.05f;
        body.supportRichText = false;
        body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = well.AddComponent<ScrollRect>();
        scroll.viewport = viewportRect;
        scroll.content = textRect;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 35f;
        scroll.verticalNormalizedPosition = 1f;
    }

    private void AddLinkButton(Transform parent, string objectName, string label,
        string url, Vector2 position, float width)
    {
        bool available = !string.IsNullOrWhiteSpace(url)
            && (url.StartsWith("https://") || url.StartsWith("http://"));
        string shownLabel = available ? label : label + " · PENDIENTE";
        Button button = AddActionButton(parent, objectName, shownLabel, position,
            new Vector2(width, 42f), available ? MedievalMenuArt.Primary : MedievalMenuArt.Neutral,
            available ? (UnityEngine.Events.UnityAction)(() => Application.OpenURL(url)) : null);
        button.interactable = available;
    }

    private Button AddActionButton(Transform parent, string objectName, string label,
        Vector2 position, Vector2 size, Color color, UnityEngine.Events.UnityAction action)
    {
        GameObject root = CreateRect(objectName, parent);
        RectTransform rect = root.GetComponent<RectTransform>();
        Center(rect, size);
        rect.anchoredPosition = position;

        Image image = root.AddComponent<Image>();
        MedievalMenuArt.Style(image, MedievalMenuArt.Button, color);

        Button button = root.AddComponent<Button>();
        button.targetGraphic = image;
        button.colors = MenuButtonColors();
        if (action != null) button.onClick.AddListener(action);

        Text text = CreateText("Texto", root.transform, pixelFont, 15, MedievalMenuArt.Text,
            TextAnchor.MiddleCenter, FontStyle.Bold);
        StretchWithInset(text.rectTransform, 4f);
        text.text = label;
        text.raycastTarget = false;
        return button;
    }

    private Text AddPanelText(string objectName, Transform parent, string value,
        Vector2 position, Vector2 size, int fontSize, Color color,
        TextAnchor alignment, FontStyle style)
    {
        Text text = CreateText(objectName, parent, pixelFont, fontSize, color, alignment, style);
        Center(text.rectTransform, size);
        text.rectTransform.anchoredPosition = position;
        text.text = value;
        text.raycastTarget = false;
        return text;
    }

    private static GameObject CreateRect(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private static Text CreateText(string name, Transform parent, Font font,
        int size, Color color, TextAnchor alignment, FontStyle style)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        Text text = obj.GetComponent<Text>();
        text.font = font != null ? font : Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.fontStyle = style;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private static ColorBlock MenuButtonColors()
    {
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.92f, 0.68f, 1f);
        colors.pressedColor = new Color(0.78f, 0.72f, 0.55f, 1f);
        colors.disabledColor = new Color(0.5f, 0.5f, 0.55f, 0.55f);
        colors.fadeDuration = 0.08f;
        return colors;
    }

    private static void Center(RectTransform rect, Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void StretchWithInset(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static void OpenFromMenu()
    {
        if (instance == null) instance = FindObjectOfType<ProjectCreditsMenu>();
        if (instance != null) instance.Open();
    }

    public void Open()
    {
        if (!built) BuildOverlay();
        if (overlayRoot == null) return;

        overlayRoot.SetActive(true);
        FitPanel();
    }

    private void Update()
    {
        if (IsOpen) FitPanel();
    }

    private void FitPanel()
    {
        if (panelFrame == null || !(panelFrame.parent is RectTransform container)) return;

        Vector2 available = container.rect.size - Vector2.one * 24f;
        float scale = Mathf.Clamp01(Mathf.Min(available.x / PanelSize.x, available.y / PanelSize.y));
        if (scale > 0f && !Mathf.Approximately(panelFrame.localScale.x, scale))
            panelFrame.localScale = Vector3.one * scale;
    }

    public void Close()
    {
        if (overlayRoot != null) overlayRoot.SetActive(false);
    }

    public bool CloseIfOpen()
    {
        if (!IsOpen) return false;
        Close();
        return true;
    }
}
