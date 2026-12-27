using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static CatManualText;

/// <summary>
/// El Libro de Asistencia del gato: dos páginas, índice a la izquierda y la
/// entrada abierta a la derecha.
///
/// ====================== REUSA EL LIBRO QUE YA EXISTE ======================
///
/// La tapa, el lomo y las páginas son los mismos dibujos del libro de los
/// desafíos (`BalanceBookArt`), y los colores de tinta son las mismas
/// constantes de `AbilityBookWindow`. Es deliberado: son dos libros del mismo
/// mago, así que tienen que verse hermanos. Lo único propio de este es cómo se
/// reparte el contenido adentro.
///
/// ====================== ÍNDICE A LA IZQUIERDA, TEXTO A LA DERECHA ======================
///
/// Y no una lista larga con todo desplegado. Con seis categorías y una entrada
/// por habilidad, la lista completa sería más larga que la pantalla y el
/// jugador tendría que recordar dónde estaba. Dos páginas resuelven eso igual
/// que lo resuelve un libro de verdad: el índice se queda quieto mientras uno
/// lee.
///
/// ====================== Y NO SE PUEDE PREGUNTAR NADA ======================
///
/// No hay campo de texto en ninguna parte. El jugador elige de una lista
/// cerrada y lee lo que esa entrada dice — que es exactamente lo que el encargo
/// pide cuando aclara que no es un chatbot.
/// </summary>
public class CatCodexWindow : MonoBehaviour
{
    // ====================== EL LIBRO OCUPA LA PANTALLA ======================
    //
    // Pedido (L2-13): "el libro ocupa casi todo el espacio disponible y deja
    // únicamente una preview viva del gameplay real, pequeña pero legible,
    // sin el HUD general detrás. (...) agranda la página/contenedor de
    // contenido, no los márgenes vacíos ni sprites decorativos fuera del
    // libro".
    //
    // Era una ventana fija de 760×440 en el medio de la pantalla. Ahora se
    // estira con el lienzo: no hay un ancho ni un alto escritos en ningún
    // lado, solo los márgenes, así que la página crece sola en cualquier
    // resolución y lo que crece es el papel, no el aire alrededor.

    /// <summary>El canal que se le deja libre a la vista viva, a la
    /// izquierda. Son sus 200 de ancho más su margen de 16 (ver
    /// `PlayerPreviewWindow`) y 16 de aire entre las dos cosas. Escrito acá y
    /// no adivinado: si la vista cambia de tamaño, este número se nota.</summary>
    private const float PreviewColumn = 232f;

    /// <summary>Lo que se deja de aire contra los otros tres bordes.</summary>
    private const float ScreenMargin = 20f;

    /// <summary>La cámara lenta del gameplay mientras se lee.
    ///
    /// NO ES UNA PAUSA, que es lo que hacía antes. El pedido es explícito:
    /// "este modo no pausa el juego: aplica una cámara lenta solo al gameplay
    /// real mediante el propietario/solicitud de escala vigente". Un cuarto
    /// de velocidad deja ver lo que pasa y da tiempo a reaccionar con las
    /// flechas de la vista viva, sin que la ronda quede congelada.</summary>
    private const float SlowMotion = 0.25f;

    private const float CoverPadding = 14f;
    private const float SpineWidth = 16f;
    private const float PageGap = 8f;

    /// <summary>El dorado de la energía: el color del gato y del ícono del
    /// HUD. Es el mismo que el juego ya usa para lo valioso.</summary>
    public static readonly Color Gold = new Color(1f, 0.82f, 0.3f);

    /// <summary>Y el dorado PARA LA PÁGINA, que es otro color.
    ///
    /// ESTO SALIÓ DE MIRAR LA MAQUETA. El dorado de arriba está pensado para
    /// fondo oscuro —el HUD, los carteles de pantalla completa— y sobre el
    /// papel crema de la página casi no se lee: la novedad se marcaba con un
    /// color que el jugador no alcanzaba a distinguir del texto normal, que es
    /// exactamente lo contrario de marcar una novedad.
    ///
    /// Es el mismo ámbar bajado de luminosidad, así que sigue leyéndose como
    /// "esto es de la familia del oro" sin pelearse con el papel. Dos colores
    /// y no uno porque son dos fondos distintos, no por capricho.</summary>
    public static readonly Color GoldOnPage = new Color(0.58f, 0.36f, 0.04f);

    private static CatCodexWindow current;

    public static bool IsOpen { get; private set; }

    private GameObject root;
    private RectTransform indexPage;
    private RectTransform readingPage;

    private CatCodex.Category openCategory = CatCodex.Category.Mecanicas;
    private string openEntryId;
    private bool home = true;
    private float chapterPosition = 1f;
    private Text chapterTitle;
    private Image chapterGlyph;
    private Button chapterButton;
    private ScrollRect indexScroll, readingScroll;
    private RectTransform guide;


    public static void Toggle()
    {
        if (IsOpen) CloseCurrent();
        else Open();
    }

    /// <summary>Vuelve a dibujar la pagina abierta, si hay una.
    ///
    /// La usa el contenido propio de una entrada cuando cambia algo que esa
    /// misma pagina esta mostrando — hoy, la lista de prioridades de la coneja
    /// (ver `RabbitCodexEntry`). Sin esto, el jugador haria clic para subir
    /// una prioridad y la lista seguiria dibujada como antes.</summary>
    public static void RefreshCurrent()
    {
        if (current != null) current.Refresh();
    }

    public static void CloseCurrent()
    {
        if (current != null) current.Close();
    }

    public static CatCodexWindow Open()
    {
        CloseCurrent();

        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return null;

        GameObject obj = new GameObject("LibroDeAsistencia", typeof(RectTransform));
        obj.transform.SetParent(canvas.transform, false);

        CatCodexWindow window = obj.AddComponent<CatCodexWindow>();
        window.root = obj;
        window.Build();

        current = window;
        IsOpen = true;

        return window;
    }

    /// <summary>Lo abre YA EN una entrada.
    ///
    /// La usa el acceso contextual del HUD para abrir directamente una entrada
    /// conocida. Abrir el libro en el índice y pedirle al jugador que busque
    /// esa entrada sería contestar otra pregunta.</summary>
    public static CatCodexWindow OpenAt(string entryId)
    {
        CatCodexWindow window = Open();
        if (window == null) return null;

        CatCodex.Entry entry = null;
        System.Collections.Generic.List<CatCodex.Entry> all = CatCodex.All;

        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] != null && all[i].Id == entryId) entry = all[i];
        }

        // Si no se conoce todavía, se deja el libro en el índice: mostrar una
        // entrada que el jugador no descubrió rompería la regla del libro.
        if (entry == null || !entry.Known) return window;

        window.home = false;
        window.openCategory = entry.Category;
        window.openEntryId = entry.Id;
        window.Refresh(true);

        return window;
    }

    private void Build()
    {
        // CAMARA LENTA, NO PAUSA. Ver `SlowMotion`. Pasa por
        // `GameplayTimeScale` y no por `Time.timeScale` justamente para que
        // se componga con lo que ya hubiera pidiéndole velocidad al juego en
        // vez de pisarlo.
        GameplayTimeScale.RequestMultiplier(this, SlowMotion);

        // El teclado deja de ser del mago: pasa a la ventanita (ver
        // `BookEscortInput`, que es la puerta que `PlayerController` le deja
        // abierta a la vista viva). Así el mago puede esquivar mientras la
        // pelea sigue, despacio, detrás del libro.
        PlayerInputLock.Acquire();

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);

        // La columna de la izquierda es de la vista viva; los otros tres
        // bordes, margen parejo.
        rect.offsetMin = new Vector2(PreviewColumn, ScreenMargin);
        rect.offsetMax = new Vector2(-ScreenMargin, -ScreenMargin);

        Image cover = root.AddComponent<Image>();
        cover.sprite = BalanceBookArt.Cover;

        BuildSpine();

        indexPage = BuildPage("PaginaIndice", -1);
        readingPage = BuildPage("PaginaLectura", 1);

        BuildCloseButton();

        RefreshIndex();
        RefreshReading();

        // ====================== Y EL HUD SE VA ======================
        //
        // VA DESPUES DE ARMAR EL LIBRO Y ANTES DE ABRIR LA VISTA, y el orden
        // no es casual: `GameplayHudHider` apaga lo que encuentra prendido y
        // devuelve exactamente eso. El libro se le pasa como `keep`, y la
        // vista viva nace después, así que nunca entra en la lista — es el
        // mismo orden que usa `AbilityBookWindow.Build` y por eso no hace
        // falta ninguna excepción escrita.
        GameplayHudHider.Hide(root);

        // SIN CLIC EN LA IMAGEN: el clic de la vista existe para pausar un
        // minijuego y volver a la pelea, y acá no hay ningún minijuego
        // corriendo. El pedido lo pide con todas las letras: "no debe
        // reanudar/pausar un minijuego que no se está ejecutando".
        //
        // CON EL PAD DE MOVIMIENTO, en cambio, sí: el mundo sigue andando y
        // el mago tiene que poder correrse.
        PlayerPreviewWindow.Open(null, "Tu mago sigue en la pelea, en cámara lenta.",
            true, false);
    }

    private void BuildSpine()
    {
        GameObject spine = NewUI("Lomo", root.transform);

        RectTransform rect = spine.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(SpineWidth + PageGap * 2f, -CoverPadding * 2f);

        Image image = spine.AddComponent<Image>();
        image.sprite = BalanceBookArt.Spine;
        image.raycastTarget = false;
    }

    /// <summary>Una página del libro.
    ///
    /// NO SE ESPEJA LA IZQUIERDA, a diferencia del libro de los desafíos. Allá
    /// el espejado hace que las dos páginas se vean simétricas, pero acá la
    /// izquierda lleva BOTONES: espejada, el texto de los botones saldría al
    /// revés. Se pierde un detalle de simetría y se gana que el índice se
    /// pueda leer.</summary>
    private RectTransform BuildPage(string name, int side)
    {
        GameObject page = NewUI(name, root.transform);

        // MEDIO LIBRO CADA UNA, estirándose con la tapa. Antes el ancho y el
        // alto se calculaban de las medidas fijas de la ventana; con el libro
        // responsivo ese número no existe más, y anclar al medio es además
        // menos cuenta que hacer.
        bool left = side < 0;
        float gutter = SpineWidth * 0.5f + PageGap;

        RectTransform rect = page.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(left ? 0f : 0.5f, 0f);
        rect.anchorMax = new Vector2(left ? 0.5f : 1f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left ? CoverPadding : gutter, CoverPadding);
        rect.offsetMax = new Vector2(left ? -gutter : -CoverPadding, -CoverPadding);

        // El papel izquierdo se refleja solo en el fondo. El recorte y los
        // eventos del ScrollRect deben conservar una escala positiva.
        Image paper = NewUI("Pergamino", page.transform).AddComponent<Image>();
        paper.sprite = BalanceBookArt.Folio;
        paper.raycastTarget = false;
        Inset(paper.rectTransform, 0, 0, 0, 0);
        if (left) paper.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

        Image ribbon = NewUI("Cabecera", page.transform).AddComponent<Image>();
        RectTransform head = ribbon.rectTransform;
        head.anchorMin = new Vector2(0, 1);
        head.anchorMax = Vector2.one;
        head.offsetMin = new Vector2(20f, -68f);
        head.offsetMax = new Vector2(-20f, -18f);
        ribbon.sprite = BalanceBookArt.Heading;
        ribbon.raycastTarget = !left;
        Image symbol = Icon(head, left ? CatSpriteFactory.HeadIcon : CatManualArt.Compass, 30f, 26f);
        Text title = Caption(head, left ? L("MANUAL DEL GATO", "CAT'S GUIDE") : "",
            17, MedievalMenuArt.Gold, 47f, 40f);
        if (!left)
        {
            chapterTitle = title;
            chapterGlyph = symbol;
            chapterButton = ribbon.gameObject.AddComponent<Button>();
            chapterButton.targetGraphic = ribbon;
            chapterButton.onClick.AddListener(GoBack);
        }

        RectTransform column = NewUI("Contenido", rect).GetComponent<RectTransform>();
        ScrollRect scroll = AbilityBookWindow.BuildReader(rect, column,
            new Vector2(26f, 22f), new Vector2(-16f, -78f));
        if (left) indexScroll = scroll;
        else readingScroll = scroll;
        VerticalLayoutGroup layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 6f;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.childAlignment = TextAnchor.UpperLeft;
        return column;
    }

    private static void Inset(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static RectTransform Block(Transform parent, string name, float height)
    {
        GameObject obj = NewUI(name, parent);
        LayoutElement size = obj.AddComponent<LayoutElement>();
        size.minHeight = size.preferredHeight = height;
        return obj.GetComponent<RectTransform>();
    }

    private static Image Icon(Transform parent, Sprite sprite, float side, float x, float anchor = 0f)
    {
        Image image = NewUI("Ilustración", parent).AddComponent<Image>();
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(anchor, 0.5f);
        rect.sizeDelta = Vector2.one * side;
        rect.anchoredPosition = new Vector2(x, 0f);
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    private static Text Caption(Transform parent, string value, int fontSize, Color color,
        float left, float right, float top = 0, float bottom = 0)
    {
        Text text = NewUI("Rótulo", parent).AddComponent<Text>();
        Inset(text.rectTransform, left, bottom, right, top);
        text.font = UiFont.Pixel;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleLeft;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 10;
        text.resizeTextMaxSize = fontSize;
        text.raycastTarget = false;
        text.color = color;
        text.text = value;
        return text;
    }

    private static Button Clickable(Image image, UnityEngine.Events.UnityAction action)
    {
        image.raycastTarget = true;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1f, 0.94f, 0.75f);
        colors.pressedColor = new Color(0.82f, 0.69f, 0.56f);
        button.colors = colors;
        button.onClick.AddListener(action);
        return button;
    }

    internal static Button IllustratedRow(Transform parent, Sprite sprite, string title,
        string sub, UnityEngine.Events.UnityAction action, bool selected = false, int unread = 0, bool moveUp = false)
    {
        bool twoLines = !string.IsNullOrEmpty(sub);
        RectTransform row = Block(parent, title, twoLines ? 52f : InputMode.IsTouch ? 46f : 40f);
        Image plate = row.gameObject.AddComponent<Image>();
        MedievalMenuArt.Style(plate, selected ? MedievalMenuArt.MagicHeader : MedievalMenuArt.Button,
            selected ? Color.white : MedievalMenuArt.Neutral);
        plate.pixelsPerUnitMultiplier = 1.5f;
        if (sprite != null) Icon(row, sprite, twoLines ? 34f : 28f, 27f);
        float left = sprite != null ? 52f : 14f;
        float right = unread > 0 ? 60f : 32f;
        Caption(row, title, twoLines ? 15 : 14, selected ? MedievalMenuArt.Gold : MedievalMenuArt.Text,
            left, right, twoLines ? 6f : 4f, twoLines ? 24f : 4f);
        if (twoLines)
            Caption(row, sub, 11, MedievalMenuArt.Muted, left, right, 27f, 6f).fontStyle = FontStyle.Normal;
        if (unread > 0)
        {
            Image badge = Icon(row, MedievalMenuArt.Header, 25f, -43f, 1f);
            badge.type = Image.Type.Sliced;
            badge.pixelsPerUnitMultiplier = 2f;
            Caption(badge.transform, unread.ToString(), 12, MedievalMenuArt.Gold, 2, 2).alignment = TextAnchor.MiddleCenter;
        }
        Image marker = Icon(row, selected ? BalanceBookArt.Clasp : CatManualArt.Arrow(false), 16f, -17f, 1f);
        if (moveUp) marker.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        if (action != null) return Clickable(plate, action);
        plate.raycastTarget = false;
        return null;
    }

    private static Sprite ChapterIcon(CatCodex.Category category)
    {
        switch (category)
        {
            case CatCodex.Category.Mecanicas: return CatManualArt.Compass;
            case CatCodex.Category.Flechas: return ShopStatIconFactory.Quiver;
            case CatCodex.Category.Habilidades: return ShopStatIconFactory.CritStar;
            case CatCodex.Category.Libreros: return CatManualArt.Shelf;
            case CatCodex.Category.Minijuegos: return ObjectiveIconFactory.Lit(ObjectiveIcon.MiniGame);
            case CatCodex.Category.Centros: return ShopStatIconFactory.CenterHeart;
            default: return CatManualArt.Coins;
        }
    }

    private static string ChapterHint(CatCodex.Category category)
    {
        switch (category)
        {
            case CatCodex.Category.Mecanicas: return L("Consejos para sobrevivir", "Survival tips");
            case CatCodex.Category.Flechas: return L("Ordenar el carcaj", "Arrange your quiver");
            case CatCodex.Category.Habilidades: return L("Efectos y mejoras", "Effects and upgrades");
            case CatCodex.Category.Libreros: return L("Llaves y claves", "Keys and codes");
            case CatCodex.Category.Minijuegos: return L("Reglas y partidas", "Rules and replays");
            case CatCodex.Category.Centros: return L("Banco y compañeros", "Bank and companions");
            default: return L("Recoger y gastar", "Collect and spend");
        }
    }

    private static Sprite EntryIcon(CatCodex.Entry entry)
    {
        if (entry.Ability.HasValue) return CatManualArt.Ability(entry.Ability.Value);
        if (entry.PlayableGame >= 0)
        {
            var ball = EnergyCenterBallLibrary.ForCurrentFloor();
            return AbilityBookCoverFactory.ForGame(entry.PlayableGame,
                EnergyCenterBallLibrary.CurrentFloor, ball != null ? ball.Sprite : null);
        }
        switch (entry.Id)
        {
            case RabbitCodexEntry.Id: return RabbitSpriteFactory.Idle;
            case "mec.grietas": return ObjectiveIconFactory.Lit(ObjectiveIcon.Rift);
            case "mec.escolta": return ShopStatIconFactory.CenterHeart;
            case "mec.muerte": return CatSpriteFactory.PlayerCat;
            case "lib.que": return BalanceRelics.Key;
            case "lib.orden": return CatManualArt.Shelf;
            case "centro.tierra": return EnergyCenterBallLibrary.UpTo(1)[0].Sprite;
            case "centro.luna": return EnergyCenterBallLibrary.UpTo(2)[1].Sprite;
            case "ene.muerte": return PauseMenuGlyphs.Coin;
            default: return ChapterIcon(entry.Category);
        }
    }

    private void RefreshIndex()
    {
        ClearChildren(indexPage);
        foreach (CatCodex.Category category in System.Enum.GetValues(typeof(CatCodex.Category)))
        {
            List<CatCodex.Entry> known = CatCodex.KnownIn(category);
            if (known.Count == 0) continue;
            CatCodex.Category captured = category;
            IllustratedRow(indexPage, ChapterIcon(category), CatCodex.NameOf(category),
                ChapterHint(category), () => SelectCategory(captured),
                !home && category == openCategory, CatCodex.NewCountIn(category));
        }
        Rule(indexPage);
        Line(indexPage, L("El número dorado indica las fichas que aún no has leído.",
            "The gold number counts the entries you haven’t read yet."),
            12, FontStyle.Italic, AbilityBookWindow.InkSoft);
    }

    private void SelectCategory(CatCodex.Category category)
    {
        home = false;
        openCategory = category;
        openEntryId = category == CatCodex.Category.Flechas ? "arma.flechas" : null;
        chapterPosition = 1f;
        Refresh(true);
    }

    private void SelectEntry(CatCodex.Entry entry)
    {
        if (!entry.Known) return;
        chapterPosition = home ? 1f : readingScroll.verticalNormalizedPosition;
        home = false;
        openCategory = entry.Category;
        openEntryId = entry.Id;
        Refresh(true);
    }

    private void GoBack()
    {
        if (home) return;
        home = openEntryId == null || openCategory == CatCodex.Category.Flechas;
        openEntryId = null;
        Refresh(true);
        if (!home) readingScroll.verticalNormalizedPosition = chapterPosition;
    }

    private void RefreshReading()
    {
        ClearChildren(readingPage);
        guide = null;
        CatCodex.Entry entry = FindOpenEntry();
        chapterGlyph.sprite = home ? CatManualArt.Compass : CatManualArt.Arrow(true);
        chapterButton.enabled = !home;
        chapterTitle.text = home ? L("MI CUADERNO", "MY JOURNAL") :
            (entry == null ? CatCodex.NameOf(openCategory) : entry.Title).ToUpperInvariant();
        if (home) { Welcome(); return; }
        if (entry == null) { Chapter(); return; }

        CatCodexProgress.MarkRead(entry.Id);
        if (entry.Category != CatCodex.Category.Flechas && entry.Id != RabbitCodexEntry.Id)
            PictureStrip(entry);
        if (entry.Body != null)
        {
            foreach (string line in entry.Body)
                Line(readingPage, line, 14, FontStyle.Normal, AbilityBookWindow.Ink);
        }
        if (entry.ExtraContent != null) entry.ExtraContent(readingPage);
        if (entry.Ability.HasValue) AbilityLevel(entry.Ability.Value);
        if (entry.PlayableGame >= 0)
        {
            int game = entry.PlayableGame;
            if (AbilityBookProgress.IsDone(EnergyCenterBallLibrary.CurrentFloor, game))
                IllustratedRow(readingPage, PauseMenuGlyphs.Play, L("Volver a jugar", "Play again"), null,
                    () => OpenMiniGame(game));
            else Line(readingPage, L("Vence el desafío desde su libro para jugarlo de nuevo aquí.",
                "Beat this challenge in its book to replay it here."), 13, FontStyle.Italic, AbilityBookWindow.InkSoft);
        }
    }

    private void Welcome()
    {
        RectTransform scene = Block(readingPage, "Biblioteca", 146f);
        Image backdrop = scene.gameObject.AddComponent<Image>();
        backdrop.sprite = CatManualArt.Library;
        backdrop.raycastTarget = false;
        guide = Icon(scene, CatManualArt.Familiar, 72f, 0, 0.5f).rectTransform;
        guide.sizeDelta = new Vector2(144f, 72f);
        guide.anchoredPosition = new Vector2(0, 6f);
        Line(readingPage, L("¿Qué aprendimos hoy?", "What did we learn today?"),
            17, FontStyle.Bold, AbilityBookWindow.Heading);
        Line(readingPage, L("Elige un capítulo de la izquierda. Aquí voy anotando lo que descubres en la torre.",
            "Pick a chapter on the left. I keep notes on everything you discover in the tower."),
            14, FontStyle.Normal, AbilityBookWindow.Ink);
        Rule(readingPage);
        CatCodex.Entry first = CatCodex.All.Find(item => item.IsNew);
        if (first != null)
            IllustratedRow(readingPage, EntryIcon(first), first.Title,
                L("Siguiente ficha sin leer", "Next unread entry"), () => SelectEntry(first));
        IllustratedRow(readingPage, CatManualArt.Coins, L("Banco del Centro", "Core bank"),
            L("Guardado  ", "Saved  ") + EnergyCenterBank.Balance,
            () => SelectCategory(CatCodex.Category.Centros));
        Line(readingPage, L("La partida sigue en cámara lenta. Usa las flechas de la vista previa para mover al mago.",
            "The game continues in slow motion. Use the arrows in the preview to move your wizard."),
            12, FontStyle.Italic, AbilityBookWindow.InkSoft);
    }

    private void Chapter()
    {
        if (openCategory == CatCodex.Category.Centros) RefreshBank();
        if (openCategory == CatCodex.Category.Minijuegos || openCategory == CatCodex.Category.Libreros)
        {
            int floor = EnergyCenterBallLibrary.CurrentFloor;
            Meter(L("Desafíos superados", "Challenges won"), AbilityBookProgress.DoneCount(floor),
                AbilityBookProgress.GamesPerFloor);
        }
        if (openCategory == CatCodex.Category.Energia)
            IllustratedRow(readingPage, CatManualArt.Coins,
                L("En tu bolsa  ", "In your purse  ") + Currency.Amount,
                L("Abrir banco del Centro", "Open Core bank"), () => SelectCategory(CatCodex.Category.Centros));
        Line(readingPage, L("Elige una ficha para ver los detalles.", "Choose an entry to see its details."),
            12, FontStyle.Italic, AbilityBookWindow.InkSoft);
        foreach (CatCodex.Entry entry in CatCodex.KnownIn(openCategory))
        {
            string detail = entry.IsNew ? L("Sin leer", "Unread") : L("Leído", "Read");
            if (entry.Ability.HasValue && AbilityUpgradeRegistry.HasUpgrade(entry.Ability.Value))
                detail += L("   ·   Mejoras  ", "   ·   Upgrades  ") + AbilityUpgradeRegistry.GetLevel(entry.Ability.Value)
                    + "/" + AbilityUpgradeRegistry.MaxLevel;
            if (entry.PlayableGame >= 0)
                detail += AbilityBookProgress.IsDone(EnergyCenterBallLibrary.CurrentFloor, entry.PlayableGame)
                    ? L("   ·   Superado", "   ·   Completed") : L("   ·   Por superar", "   ·   Incomplete");
            IllustratedRow(readingPage, EntryIcon(entry), entry.Title, detail, () => SelectEntry(entry));
        }
    }

    private void PictureStrip(CatCodex.Entry entry)
    {
        RectTransform strip = Block(readingPage, "Lámina", 88f);
        Image plate = strip.gameObject.AddComponent<Image>();
        MedievalMenuArt.Style(plate, MedievalMenuArt.Slot, Color.white);
        plate.raycastTarget = false;
        Sprite before = null, after = null;
        Sprite middle = EntryIcon(entry);
        switch (entry.Id)
        {
            case "mini.0": before = BalanceRelics.Dagger; middle = BalanceRelics.Key; after = BalanceRelics.Closed; break;
            case "mini.1": before = BalanceRelics.Meteor; after = BalanceRelics.PushRing; break;
            case "mec.grietas": before = ShopStatIconFactory.Dagger; after = BalanceRelics.Key; break;
            case "mec.escolta": before = CatSpriteFactory.PlayerCat; after = ShopStatIconFactory.Dagger; break;
            case "mec.piso": before = ObjectiveIconFactory.Lit(ObjectiveIcon.Rift); after = BalanceRelics.Open; break;
            case "lib.que": before = ObjectiveIconFactory.Lit(ObjectiveIcon.Book); after = BalanceRelics.Open; break;
            case "lib.orden": before = BalanceRelics.Closed; after = BalanceRelics.Open; break;
            case "ene.muerte": before = ShopStatIconFactory.Heart; after = CatManualArt.Coins; break;
        }
        if (before != null)
        {
            Icon(strip, before, 42, 0, 0.18f);
            Icon(strip, CatManualArt.Arrow(false), 16, 0, 0.34f);
            Icon(strip, CatManualArt.Arrow(false), 16, 0, 0.66f);
            Icon(strip, after, 42, 0, 0.82f);
        }
        else
        {
            Icon(strip, BalanceBookArt.Rule, 64, 0, 0.17f);
            Icon(strip, BalanceBookArt.Rule, 64, 0, 0.83f);
        }
        Icon(strip, middle, 60f, 0, 0.5f);
    }

    private void Meter(string name, int level, int total)
    {
        Line(readingPage, name + "   " + level + " / " + total, 14, FontStyle.Bold, AbilityBookWindow.Heading);
        RectTransform strip = Block(readingPage, "Progreso", 26f);
        for (int i = 0; i < total; i++)
            Icon(strip, ObjectiveIconFactory.Mark(i < level), 22f, 0, (i + 0.5f) / total);
    }

    private void AbilityLevel(SpecialAbilityType type)
    {
        Rule(readingPage);
        if (AbilityUpgradeRegistry.HasUpgrade(type))
            Meter(L("Mejoras", "Upgrades"), AbilityUpgradeRegistry.GetLevel(type), AbilityUpgradeRegistry.MaxLevel);
        else Line(readingPage, L("Se desbloquea completa. No requiere mejoras.",
            "Fully unlocked. No upgrades needed."), 13, FontStyle.Bold, AbilityBookWindow.Heading);
        if (!AbilityPickup.IsOwned(type))
            Line(readingPage, L("El gato te presta esta habilidad por tiempo limitado.",
                "The cat is lending you this ability for a limited time."), 13, FontStyle.Italic, AbilityBookWindow.InkSoft);
    }

    private void RefreshBank()
    {
        int saved = EnergyCenterBank.Balance;
        Button withdraw = IllustratedRow(readingPage, CatManualArt.Coins,
            L("Banco del Centro   ", "Core bank   ") + saved,
            saved > 0 ? L("Cobrar todo", "Withdraw all") : L("Aún no hay monedas", "No coins saved yet"),
            () => { EnergyCenterBank.WithdrawAll(); Refresh(); });
        withdraw.interactable = saved > 0;
        Line(readingPage, L("Probabilidad de guardar cada moneda que toca el Centro. Las que recoges tú van a tu bolsa.",
            "Chance to bank each coin the Core touches. Your own pickups go to your purse."),
            13, FontStyle.Normal, AbilityBookWindow.Ink);
        RectTransform row = Block(readingPage, "Ahorro", 42f);
        int percent = EnergyCenterBank.AbsorbPercent;
        Caption(row, percent + "%", 18, AbilityBookWindow.Heading, 64f, 64f).alignment = TextAnchor.MiddleCenter;
        for (int i = 0; i < 2; i++)
        {
            int change = i == 0 ? -10 : 10;
            Image adjust = Icon(row, MedievalMenuArt.Button, 42f, i == 0 ? 34f : -34f, i);
            adjust.rectTransform.sizeDelta = new Vector2(68, 42);
            MedievalMenuArt.Style(adjust, MedievalMenuArt.Button, MedievalMenuArt.Neutral);
            Caption(adjust.transform, i == 0 ? "-10" : "+10", 15,
                MedievalMenuArt.Gold, 5f, 5f).alignment = TextAnchor.MiddleCenter;
            Clickable(adjust, () =>
            {
                EnergyCenterBank.AbsorbPercent += change;
                Refresh();
            }).interactable = i == 0 ? percent > 0 : percent < 100;
        }
        Rule(readingPage);
    }

    private void OpenMiniGame(int game)
    {
        AbilityBookGameInfo info = BookshelfChallenge.InfoForGame(game);
        if (info.BuildPlayArea == null
            || !AbilityBookProgress.IsDone(EnergyCenterBallLibrary.CurrentFloor, game)) return;

        Close();

        AbilityBookWindow.Open(info);
    }

    private CatCodex.Entry FindOpenEntry()
    {
        if (string.IsNullOrEmpty(openEntryId)) return null;

        List<CatCodex.Entry> all = CatCodex.All;

        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Id != openEntryId) continue;
            if (!all[i].Known) return null;

            return all[i];
        }

        return null;
    }

    private void Refresh(bool top = false)
    {
        // La lectura actualiza el contador del índice en este mismo clic.
        float left = indexScroll.verticalNormalizedPosition;
        float right = top ? 1f : readingScroll.verticalNormalizedPosition;
        RefreshReading();
        RefreshIndex();
        LayoutRebuilder.ForceRebuildLayoutImmediate(indexPage);
        LayoutRebuilder.ForceRebuildLayoutImmediate(readingPage);
        indexScroll.StopMovement();
        readingScroll.StopMovement();
        indexScroll.verticalNormalizedPosition = left;
        readingScroll.verticalNormalizedPosition = right;
    }

    // ==================================================== cerrar

    private void BuildCloseButton()
    {
        GameObject obj = NewUI("Cerrar", root.transform);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-2f, -2f);
        rect.sizeDelta = Vector2.one * (InputMode.IsTouch ? 40f : 34f);

        Image image = obj.AddComponent<Image>();
        MedievalMenuArt.Style(image, MedievalMenuArt.Button, MedievalMenuArt.Danger);
        image.pixelsPerUnitMultiplier = 1.5f;

        Button button = obj.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(Close);

        GameObject labelObj = NewUI("X", obj.transform);

        RectTransform labelRect = labelObj.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        Text text = labelObj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = 14;
        text.fontStyle = FontStyle.Bold;
        text.color = Gold;
        text.alignment = TextAnchor.MiddleCenter;
        text.text = "X";
        text.raycastTarget = false;
    }

    private void Update()
    {
        if (guide != null)
            guide.anchoredPosition = new Vector2(0, 6f + Mathf.Round(Mathf.Sin(Time.unscaledTime * 2.3f) * 3f));
        if (SaveSlotPanel.IsNamingRun) return;

        // LA MISMA TECLA QUE LO ABRIO lo cierra. La lee la ventana y no el
        // botón porque el botón ya no existe mientras esto está abierto: se
        // va con el HUD (ver `Build`). La constante sigue siendo una sola,
        // la de `CatCodexButton`.
        if (Input.GetKeyDown(KeyCode.Escape)
            || Input.GetKeyDown(CatCodexButton.Shortcut)) Close();
    }

    /// <summary>Devuelve el tiempo, el control, el HUD y la vista viva.
    ///
    /// UNA SOLA VEZ, pase lo que pase: la X, Escape, recargar la escena y
    /// `OnDestroy` pasan todos por acá, y el `overlayReleased` garantiza que
    /// el segundo no haga nada. Sin eso, cerrar el libro y que además se
    /// destruyera soltaría dos veces el `PlayerInputLock` —que es un
    /// contador— y el próximo bloqueo de verdad no se sentiría.</summary>
    private void ReleaseOverlay()
    {
        if (overlayReleased) return;
        overlayReleased = true;

        GameplayTimeScale.Release(this);

        // La vista viva y el HUD se devuelven en el orden inverso al que se
        // tomaron: primero se va la que nació última.
        PlayerPreviewWindow.Close();
        GameplayHudHider.Show();

        PlayerInputLock.Release();
    }

    private bool overlayReleased;

    private void Close()
    {
        if (root == null) return;

        ReleaseOverlay();

        if (current == this) current = null;
        IsOpen = false;

        GameObject dying = root;
        root = null;

        Destroy(dying);
    }

    /// <summary>Si la ventana se destruye por cualquier otro camino —recargar
    /// la escena con el libro abierto— ni el juego puede quedarse pausado ni el
    /// control bloqueado. Mismo recaudo que `EnergyDonationDialog`.</summary>
    private void OnDestroy()
    {
        ReleaseOverlay();

        if (root == null) return;

        root = null;

        if (current == this) current = null;
        IsOpen = false;
    }

    // ==================================================== utilería

    private static GameObject NewUI(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        return obj;
    }

    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            GameObject old = parent.GetChild(i).gameObject;
            old.SetActive(false);
            Destroy(old);
        }
    }

    /// <summary>PUBLICAS las tres primitivas de dibujo de la pagina
    /// (`Line`, `Rule`, `IllustratedRow`) porque ahora hay entradas que traen su
    /// propio contenido (ver `CatCodex.Entry.ExtraContent`). Si siguieran
    /// privadas, cada entrada que necesitara dibujar algo tendria que
    /// reinventar el renglon del libro — y entonces la pagina dejaria de
    /// verse como una sola cosa.</summary>
    public static Text Line(Transform parent, string content, int size,
        FontStyle style, Color color)
    {
        GameObject obj = NewUI("Linea", parent);

        Text text = obj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.UpperLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        // El grupo vertical mide Text a su ancho real. El ajuste de altura
        // vive solo en la columna para evitar dos escritores del mismo rect.
        text.text = content;

        return text;
    }

    public static void Rule(Transform parent)
    {
        GameObject obj = NewUI("Filete", parent);

        Image image = obj.AddComponent<Image>();
        image.sprite = BalanceBookArt.Rule;
        image.preserveAspect = true;
        image.raycastTarget = false;
        LayoutElement size = obj.AddComponent<LayoutElement>();
        size.minHeight = size.preferredHeight = 10f;
    }
}
