using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// EL estilo de cartel del juego — uno solo, compartido. Cualquier aviso,
/// alerta o presentación que tenga que leerse en pantalla se arma desde acá,
/// así todos se ven como el mismo juego en vez de cada uno a su manera.
///
/// La receta (ver PLAN.md, sección "Estilo único de carteles/avisos"):
/// - Panel oscuro casi opaco, pegado al borde de ARRIBA y centrado. Se
///   autoajusta al texto (ContentSizeFitter), nunca tiene un tamaño fijo.
/// - Dos renglones: TITULAR en mayúsculas, dorado y en negrita, que dice QUÉ
///   pasa; y abajo, chico y en gris claro, un subtítulo que dice qué significa
///   o qué hacer. El subtítulo es opcional.
/// - Remates de bronce y cristal en los dos bordes. Las alertas los hacen palpitar.
/// - Dos tamaños nada más: `Story*` para los carteles que acompañan algo que
///   el jugador está mirando (la presentación del nivel), y `Alert*` para los
///   avisos que tienen que interrumpir y no se pueden pasar por alto (Ronda
///   de Asalto). Ningún tamaño intermedio a ojo.
///
/// Cómo se usa: `Build` una vez (deja el cartel apagado), después `ApplySize`
/// + escribir los textos + prenderlo. Ver `AbilityUnlockBanner` (avisos y
/// alertas) y `LevelIntroSequence` (presentación del nivel).
/// </summary>
public static class ScreenBannerFactory
{
    public static readonly Color HeadlineColor = new Color(1f, 0.86f, 0.35f);
    public static readonly Color SubtitleColor = new Color(0.88f, 0.9f, 0.95f);
    public static readonly Color BackgroundColor = new Color(0.04f, 0.04f, 0.07f, 0.88f);
    public static readonly Color AccentColor = new Color(0.85f, 0.2f, 0.18f);

    /// <summary>Tamaño "acompañando algo": el cartel no es la estrella, el
    /// jugador está mirando lo que la cámara le muestra.</summary>
    public const int StoryHeadlineFontSize = 32;
    public const int StorySubtitleFontSize = 17;

    /// <summary>Tamaño "no te lo podés perder": el cartel ES la noticia.
    /// Solo para titulares cortos (3-4 palabras) — un titular largo a este
    /// tamaño se sale de la pantalla.</summary>
    /// <summary>Ancho FIJO de todos los carteles, en píxeles. Ningún cartel
    /// se ensancha con el texto: si el texto no entra, salta de línea y el
    /// cartel crece hacia ABAJO, nunca a los costados.
    ///
    /// Antes el ancho lo decidía el contenido (`ContentSizeFitter` horizontal
    /// en el panel y en cada línea), así que un subtítulo largo estiraba el
    /// cartel hasta cruzar media pantalla y dos avisos seguidos se veían de
    /// tamaños distintos.
    ///
    /// El número sale del cartel de dificultad, que es el que el usuario tomó
    /// como referencia: sus botones miden 560 y el relleno lateral a tamaño
    /// Story es de 27 por lado (ver `ApplySize`), o sea 614 de ancho total.</summary>
    public const float PanelWidth = 614f;

    public const int AlertHeadlineFontSize = 60;
    public const int AlertSubtitleFontSize = 23;

    /// <summary>EL TERCER TAMAÑO: el mismo cartel, achicado, para cuando sale
    /// ENCIMA DEL GAMEPLAY sin pausarlo.
    ///
    /// POR QUE HACIA FALTA. El Canvas de este juego trabaja a 800x600 (ver el
    /// CanvasScaler de la escena), asi que los dos tamaños de arriba son
    /// enormes en proporcion: el panel mide 614 de ancho, o sea el 77% de la
    /// pantalla, y un titular de alerta a 60 se come un sexto del alto por
    /// renglon. Eso esta bien cuando el juego esta detenido y el cartel ES la
    /// pantalla (la presentacion del nivel, la dificultad, un dialogo), pero
    /// mientras estas peleando te tapa justamente lo que tenes que mirar.
    ///
    /// No es un tamaño nuevo "a ojo" (el encabezado de esta clase dice que no
    /// hay tamaños intermedios): es una REGLA, la misma para todos los
    /// carteles, y depende de una sola cosa — si el juego corre o no.</summary>
    public const float LivePlayScale = 0.6f;

    /// <summary>Piso de legibilidad para el achique. Un subtitulo de 18 por
    /// 0.6 da 11, y a 11 pixeles en 800x600 el renglon chico deja de leerse de
    /// un vistazo, que es la unica forma en que se lee algo mientras peleas.</summary>
    public const int LivePlayMinFontSize = 13;

    /// <summary>Ancho del panel encima del gameplay: 55% de la pantalla en vez
    /// del 77%. No baja mas porque el titular de una alerta tiene que entrar en
    /// un solo renglon ("¡RONDA DE ASALTO!" a 36 mide casi 340 y el relleno
    /// lateral se come 62), y un titular de alerta partido en dos se lee peor
    /// que uno grande.</summary>
    public const float LivePlayPanelWidth = 440f;

    /// <summary>True si el juego esta corriendo de verdad.
    ///
    /// `Time.timeScale` es el unico interruptor que comparten TODAS las pausas
    /// de este juego —el menu, la Tienda, el game over, los dialogos del gato,
    /// el cartel de dificultad, la donacion, la ventana de bug— porque todas
    /// ponen 0 y lo restauran al cerrarse. Preguntar por los paneles por nombre
    /// cubriria solo algunos, y cada pantalla nueva habria que acordarse de
    /// agregarla aca.</summary>
    public static bool IsLivePlay => Time.timeScale > 0.01f;

    /// <summary>Achica un tamaño de letra para el modo "encima del
    /// gameplay".</summary>
    public static int LivePlayFontSize(int fontSize)
    {
        return Mathf.Max(LivePlayMinFontSize, Mathf.RoundToInt(fontSize * LivePlayScale));
    }

    /// <summary>Le devuelve los clics a un cartel que SI tiene botones.
    ///
    /// ====================== EL DEFECTO QUE ESTO ARREGLA ======================
    ///
    /// Los botones "RECOGER" y "APOSTAR" de los huevos de pascua no hacian
    /// nada al tocarlos. No era culpa de los botones: estaban bien armados,
    /// con su `Button` y su listener. Era que viven adentro de un cartel de
    /// esta fabrica, y el `CanvasGroup` del cartel viene con
    /// `interactable = false` — que apaga cualquier `Selectable` de todo el
    /// subarbol, sin importar como este cada uno.
    ///
    /// Se arregla aca y no poniendo dos lineas sueltas en los huevos para
    /// que el siguiente que ponga un boton en un cartel encuentre el metodo
    /// en vez del sintoma.</summary>
    public static void MakeInteractive(Parts parts)
    {
        if (parts == null || parts.Group == null) return;

        parts.Group.blocksRaycasts = true;
        parts.Group.interactable = true;
    }

    /// <summary>Lo armado por `Build`, para que quien lo pidió pueda escribir
    /// los textos y animarlo sin volver a buscar nada por nombre.</summary>
    public class Parts
    {
        public GameObject Root;
        public RectTransform Rect;
        public CanvasGroup Group;
        public Text Headline;
        public Text Subtitle;
        public Image TopAccent;
        public Image BottomAccent;
    }

    /// <summary>Arma el cartel como hijo del Canvas y lo devuelve APAGADO.
    /// Null si no hay Canvas en la escena.</summary>
    public static Parts Build(string name, Vector2 anchoredPosition, int headlineFontSize, int subtitleFontSize)
    {
        return Build(name, anchoredPosition, headlineFontSize, subtitleFontSize,
            HeadlineColor, SubtitleColor, BackgroundColor, AccentColor);
    }

    public static Parts Build(string name, Vector2 anchoredPosition, int headlineFontSize, int subtitleFontSize,
        Color headlineColor, Color subtitleColor, Color backgroundColor, Color accentColor)
    {
        // ============ LOS CARTELES VAN FUERA DEL CRISTAL ROTO ============
        //
        // Pedido: "todas las alertas de mensajes deben estar por encima del
        // efecto espejo roto".
        //
        // Colgaban del Canvas del juego, que está en Screen Space - Camera:
        // ahí el post-proceso del espejo (`MirrorShatterEffect`) los agarra
        // igual que al mundo y los devuelve partidos y corridos. Y por la
        // regla 6.1 TODO cartel del juego sale de acá, así que moverlo una
        // vez los saca a todos.
        //
        // `GetMatchingGameCanvas` copia la escala del Canvas del juego, así
        // que ningún cartel cambia de tamaño ni de lugar al mudarse. Quien
        // necesite otro orden lo reubica después, como ya hace la ruleta de
        // huevos.
        Canvas overlay = TopmostCanvas.GetMatchingGameCanvas(
            "CanvasCarteles", TopmostCanvas.Order.Banner);

        if (overlay == null) return null;

        Parts parts = new Parts();

        parts.Root = CreateUIObject(name, overlay.transform);
        parts.Rect = parts.Root.GetComponent<RectTransform>();
        parts.Rect.anchorMin = new Vector2(0.5f, 1f);
        parts.Rect.anchorMax = new Vector2(0.5f, 1f);
        parts.Rect.pivot = new Vector2(0.5f, 1f);

        // Los carteles van centrados arriba, y "centrado" ahora quiere decir
        // sobre el mago y no sobre la pantalla: se inclinan con el resto de la
        // composicion (ver `HudLean`). Se hace aca, en la fabrica, y no en cada
        // uno de los que la llaman — son varios y se irian despegando.
        parts.Rect.anchoredPosition = anchoredPosition
            + Vector2.right * HudLean.InCanvas(overlay.GetComponent<Canvas>());

        Image background = parts.Root.AddComponent<Image>();
        // El color de fondo anterior era un relleno plano muy oscuro. Usarlo de
        // tinte ocultaría el latón, así que sólo se conserva su transparencia.
        Color plate = AbilityHudArt.PlateOn;
        plate.a = backgroundColor.a;
        MedievalMenuArt.Style(background, MedievalMenuArt.Panel, plate);
        background.raycastTarget = false;

        // ====================== UN CARTEL NO SE TOCA ======================
        //
        // `blocksRaycasts = false` para que el cartel no se coma los clics de
        // lo que tiene debajo, e `interactable = false` por lo mismo. Es lo
        // correcto para el 95% de los carteles, que son texto y nada mas.
        //
        // Pero un `CanvasGroup` asi APAGA TODOS los botones que cuelguen de
        // el, por mas que cada boton este perfecto. Quien le ponga botones
        // adentro tiene que pedir `MakeInteractive` — ver ahi.
        parts.Group = parts.Root.AddComponent<CanvasGroup>();
        parts.Group.blocksRaycasts = false;
        parts.Group.interactable = false;

        VerticalLayoutGroup layout = parts.Root.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 2f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        // Expandir a lo ancho SÍ: con el panel a ancho fijo, esto es lo que
        // hace que cada línea y cada botón ocupen todo el ancho disponible —
        // y por lo tanto que el texto sepa dónde tiene que cortar para saltar
        // de línea.
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = parts.Root.AddComponent<ContentSizeFitter>();
        // Horizontal SIN ajuste: el ancho lo fija `ApplySize` y no el
        // contenido. Vertical sí, para que el cartel crezca hacia abajo
        // cuando un texto largo salta de línea.
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        parts.Headline = BuildLine(parts.Root.transform, headlineFontSize, FontStyle.Bold, headlineColor);
        Shadow relief = parts.Headline.gameObject.AddComponent<Shadow>();
        relief.effectColor = new Color32(10, 6, 19, 230);
        relief.effectDistance = new Vector2(0f, -2f);
        parts.Subtitle = BuildLine(parts.Root.transform, subtitleFontSize, FontStyle.Normal, subtitleColor);

        parts.TopAccent = BuildAccent(parts.Root.transform, "AccentTop", 1f, accentColor);
        parts.BottomAccent = BuildAccent(parts.Root.transform, "AccentBottom", 0f, accentColor);

        ApplySize(parts, headlineFontSize, subtitleFontSize);

        // ====================== EL MARGEN DE ARRIBA, PARA TODOS ======================
        //
        // Con un espejo roto hay una barra de botones pegada al borde de
        // arriba (`MirrorRepairHud`) y ningun cartel puede salir a esa
        // altura. Se le pega aca y no en cada llamador: el `anchoredPosition`
        // de cada cartel esta escrito a mano en su propio archivo, y son
        // decenas. Ver `TopAlertMargin`.
        TopAlertMargin.Attach(parts.Rect);

        parts.Root.SetActive(false);
        return parts;
    }

    /// <summary>Arma un cartel ya achicado, para los que SOLO aparecen encima
    /// del gameplay y nunca con el juego detenido (ver `LivePlayScale`).
    ///
    /// Los carteles que pueden salir de las dos formas no usan esto: deciden el
    /// tamaño al mostrarse, no al armarse. Ver `AbilityUnlockBanner`.</summary>
    public static Parts BuildForLivePlay(string name, Vector2 anchoredPosition, int headlineFontSize, int subtitleFontSize)
    {
        int headline = LivePlayFontSize(headlineFontSize);
        int subtitle = LivePlayFontSize(subtitleFontSize);

        Parts parts = Build(name, anchoredPosition, headline, subtitle);
        ApplySize(parts, headline, subtitle, LivePlayPanelWidth);

        return parts;
    }

    /// <summary>Cambia de tamaño un cartel ya armado (de Story a Alert y al
    /// revés) — el relleno y el grosor de las franjas se recalculan con el
    /// titular, así el cartel se ve con las mismas proporciones a cualquier
    /// tamaño en vez de quedar apretado o con aire de sobra.</summary>
    public static void ApplySize(Parts parts, int headlineFontSize, int subtitleFontSize)
    {
        ApplySize(parts, headlineFontSize, subtitleFontSize, PanelWidth);
    }

    /// <summary>Igual, con el ancho del panel explicito — para el tamaño
    /// "encima del gameplay", que no puede usar el ancho de siempre.</summary>
    public static void ApplySize(Parts parts, int headlineFontSize, int subtitleFontSize, float panelWidth)
    {
        if (parts == null) return;

        parts.Headline.fontSize = headlineFontSize;
        parts.Subtitle.fontSize = subtitleFontSize;

        bool compact = panelWidth <= LivePlayPanelWidth;
        int padX = compact ? 18 : Mathf.RoundToInt(headlineFontSize * 0.85f);
        int padY = Mathf.Max(compact ? 12 : 15, Mathf.RoundToInt(headlineFontSize * 0.3f));

        VerticalLayoutGroup layout = parts.Root.GetComponent<VerticalLayoutGroup>();
        if (layout != null) layout.padding = new RectOffset(padX, padX, padY, padY + 2);

        // El ancho se fija ACÁ y no en Build porque `ApplySize` también se
        // llama al cambiar de tamaño (Story <-> Alert <-> el chico de
        // gameplay), y cada uno trae el suyo.
        parts.Rect.sizeDelta = new Vector2(panelWidth, parts.Rect.sizeDelta.y);

        Vector2 trim = new Vector2(39f, 7f) * (compact ? 1.5f : 2f);
        parts.TopAccent.rectTransform.sizeDelta = trim;
        parts.BottomAccent.rectTransform.sizeDelta = trim;
    }

    /// <summary>Para latir las franjas de acento (lo usa la alerta de Ronda
    /// de Asalto): un cartel que titila se nota incluso si el jugador está
    /// mirando a otra parte de la pantalla.</summary>
    public static void SetAccentAlpha(Parts parts, float alpha)
    {
        if (parts == null) return;

        Color c = parts.TopAccent.color;
        c.a = alpha;
        parts.TopAccent.color = c;
        parts.BottomAccent.color = c;
    }

    private static Image BuildAccent(Transform parent, string name, float anchorY, Color color)
    {
        GameObject obj = CreateUIObject(name, parent);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, anchorY);
        rect.anchoredPosition = Vector2.zero;
        if (anchorY == 0f) rect.localScale = new Vector3(1f, -1f, 1f);
        Image image = obj.AddComponent<Image>();
        image.sprite = BannerSymbols.Crest;
        image.color = Color.Lerp(Color.white, color, 0.22f);
        image.raycastTarget = false;
        obj.AddComponent<LayoutElement>().ignoreLayout = true;

        return image;
    }

    // Los cuadros de tamaño fijo comparten los remates de los carteles,
    // sin añadir un grupo de layout ni cambiar su interacción.
    internal static void StyleSelector(GameObject panel)
    {
        Image frame = panel.GetComponent<Image>();
        if (frame == null) frame = panel.AddComponent<Image>();
        MedievalMenuArt.Style(frame, MedievalMenuArt.Panel, Color.white);
        BuildAccent(panel.transform, "AccentTop", 1f, Color.white).rectTransform.sizeDelta =
            BuildAccent(panel.transform, "AccentBottom", 0f, Color.white).rectTransform.sizeDelta =
                new Vector2(78f, 14f);
    }

    // Los dos selectores de arranque tienen canvas propios y se crean
    // antes de que el jugador elija ratón o pantalla táctil.
    internal static void ScaleStartup(Canvas canvas)
    {
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) return;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = MobileTouchHud.DesignResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
    }

    internal static void StyleSelectorButton(Image image, bool selected)
    {
        if (selected) MedievalMenuArt.Style(image, MedievalMenuArt.RepairActive, Color.white);
        else AbilityHudArt.StylePlate(image, AbilityHudArt.PlateOn, AbilityHudArt.GamePixelPoints);
    }

    internal static void StyleButton(Image image, Color tint, bool locked = false)
    {
        MedievalMenuArt.Style(image, locked ? MedievalMenuArt.Slot : MedievalMenuArt.Button,
            locked ? AbilityHudArt.PlateOff : Color.Lerp(Color.white, tint, 0.4f));
    }

    // El emblema queda anclado en su propia columna. Ni las traducciones largas
    // ni un cambio de tamaño del texto pueden solaparlo o quitarle clics al botón.
    internal static void AddEmblem(Transform parent, Sprite sprite, float side)
    {
        GameObject icon = CreateUIObject("Emblema", parent);
        icon.AddComponent<LayoutElement>().ignoreLayout = true;
        Image image = icon.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        image.preserveAspect = true;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(14f, 0f);
        rect.sizeDelta = new Vector2(side, side);
    }

    internal static RectTransform AddChoice(Parts parts, string name, string title,
        string description, Color tint, Sprite emblem, System.Action choose)
    {
        bool locked = choose == null;
        GameObject obj = CreateUIObject(name, parts.Root.transform);
        Image background = obj.AddComponent<Image>();
        StyleButton(background, tint, locked);
        Button button = obj.AddComponent<Button>();
        button.targetGraphic = background;
        button.interactable = !locked;
        if (!locked) button.onClick.AddListener(() => choose());

        obj.AddComponent<LayoutElement>().minHeight = 56f;
        VerticalLayoutGroup group = obj.AddComponent<VerticalLayoutGroup>();
        group.padding = new RectOffset(56, 15, 11, 11);
        group.spacing = 2f;
        group.childControlWidth = group.childControlHeight = true;
        group.childForceExpandWidth = true;
        group.childForceExpandHeight = false;
        group.childAlignment = TextAnchor.MiddleLeft;
        AddEmblem(obj.transform, emblem, 32f);
        Text heading = BuildLine(obj.transform, InputMode.IsTouch ? 20 : 18, FontStyle.Bold,
            locked ? MedievalMenuArt.Muted : MedievalMenuArt.Gold);
        heading.alignment = TextAnchor.MiddleLeft;
        heading.text = title;
        Text detail = BuildLine(obj.transform, InputMode.IsTouch ? 16 : 14, FontStyle.Normal,
            locked ? MedievalMenuArt.Muted : MedievalMenuArt.Text);
        detail.alignment = TextAnchor.MiddleLeft;
        detail.text = GameLanguage.Translate(description);
        return background.rectTransform;
    }

    internal static void ShowChoices(Parts parts)
    {
        MakeInteractive(parts);
        parts.Root.GetComponent<VerticalLayoutGroup>().spacing = 6f;
        parts.Headline.text = GameLanguage.Translate(parts.Headline.text);
        parts.Subtitle.text = GameLanguage.Translate(parts.Subtitle.text);
        if (InputMode.IsTouch)
            ApplySize(parts, StoryHeadlineFontSize, 19, 744f);
        parts.Root.SetActive(true);
        parts.Root.transform.SetAsLastSibling();
        FitModal(parts);
    }

    // Los paneles con opciones crecen con el texto. En pantallas bajas
    // aprovechar primero el margen superior y reducir la escala sólo al final.
    internal static void FitModal(Parts parts)
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(parts.Rect);
        parts.Rect.GetComponent<TopAlertMargin>().FitModal();
    }

    private static Text BuildLine(Transform parent, int fontSize, FontStyle style, Color color)
    {
        GameObject obj = CreateUIObject("Line", parent);

        Text text = obj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.raycastTarget = false;
        // Wrap: un texto largo salta de línea en vez de estirar el cartel.
        //
        // Antes esto era Overflow a propósito, porque con Wrap la primera
        // pasada de layout podía medir el ancho en casi cero y cortar el
        // texto en la primera letra. Eso pasaba cuando el ancho del panel lo
        // decidía el propio contenido (la pescadilla que se muerde la cola:
        // el texto necesita el ancho para medirse, y el ancho salía del
        // texto). Ahora el panel tiene ancho FIJO desde el principio (ver
        // `PanelWidth`), así que el ancho ya se conoce en la primera pasada y
        // Wrap es seguro.
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        return text;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }
}

/// <summary>Emblemas de los carteles con la paleta y el muestreo del HUD.</summary>
internal static class BannerSymbols
{
    private static Sprite crest, leaf, star, flame, grid, compass;

    internal static Sprite Crest => crest ?? (crest = AbilityHudArt.Render("BannerBronze", new[]
    {
        ".................ooooo.................",
        ".....oooooooooooo79997oooooooooooo.....",
        "ooooot77777777779awwaa97777777777tooooo",
        ".o59999ooooooo79a9xtt9a97ooooooo99995o.",
        "..ooo55o.....oo769trt967oo.....o55ooo..",
        "...............oo79r97oo...............",
        ".................ooooo................."
    }));

    internal static Sprite Leaf => leaf ?? (leaf = AbilityHudArt.Render("TowerLeaf", new[]
    {
        "................", "............oo..", ".........ooogo..", "......ooohhhgo..",
        ".....ohhhggggo..", "....ohhgggiggo..", "...ohhgggigGgo..", "...ohgggigGGgo..",
        "...oggGigGGGo...", "...ogGigGGGo....", "...oGigGGoo.....", "....igooo.......",
        "...igoo.........", "..ogo...........", "..oo............", "................"
    }));

    internal static Sprite Star => star ?? (star = AbilityHudArt.Render("TowerStar", new[]
    {
        ".......oo.......", "......o44o......", "......ojbo......", "....ooojbooo....",
        "...o99o4jo99o...", "...o9o4nnjo9o...", ".oooo4nwncjoooo.", "o44j4nw4njcbbBBo",
        "o4jjjn4njccbbbBo", ".oooobnjccBoooo.", "...o9objcco9o...", "...o99obBo99o...",
        "....ooobBooo....", "......obBo......", "......oBBo......", ".......oo......."
    }));

    internal static Sprite Flame => flame ?? (flame = AbilityHudArt.Render("TowerFlame", new[]
    {
        ".......oo.......", "......oto.......", ".....otto.......", ".....otfto......",
        "...o.otffto.o...", "..otoorrffoot...", "..otrrfffrtroo..", ".otrrfkkffrrto..",
        ".orrffkakffrro..", ".orrkfkaaafrrro.", ".orrfkaiaafrrro.", "..orfkaiakfrro..",
        "..oRrfkakfrrRo..", "...oRRfffrrRo...", "....ooRRRRoo....", "......oooo......"
    }));

    internal static Sprite Grid => grid ?? (grid = AbilityHudArt.Render("TowerGrid", new[]
    {
        "................", ".oooooooooooooo.", ".o443oo443oo443o", ".o322oo322oo322o",
        ".o211oo211oo211o", ".ooooooooooooooo", ".o443oowqqoo443o", ".o322ooqppoo322o",
        ".o211oopPPoo211o", ".ooooooooooooooo", ".o443oo443oo443o", ".o322oo322oo322o",
        ".o211oo211oo211o", ".oooooooooooooo.", "................", "................"
    }));

    internal static Sprite Compass => compass ?? (compass = AbilityHudArt.Render("TowerCompass", new[]
    {
        "................", ".......oo.......", "......o9ao......", "....oo9aa9oo....",
        "...oa9oooo9ajo..", "..oaooooobjooo..", "..o9oooobnbo9o..", ".o9aooowjbooa9o.",
        ".o99oo24wooo99o.", "..o9o232oooo9o..", "..ooo32oooo9ao..", "..o2a9oooo99o...",
        "....oo9999oo....", "......o99o......", ".......oo.......", "................"
    }));
}
