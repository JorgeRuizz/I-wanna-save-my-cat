using UnityEngine;
using UnityEngine.UI;

/// <summary>Archivo consultable de los tres minijuegos. Seleccionar un título
/// solo muestra su ficha; jugar exige una victoria previa y una rutina real.</summary>
public class BookshelfArchiveWindow : MonoBehaviour
{
    // ====================== EL MISMO LIBRO QUE LOS MINIJUEGOS ======================
    //
    // Era de 760x440 fijo mientras el libro de los minijuegos crecia con la
    // pantalla (ver `AbilityBookWindow.MeasureWindow`), asi que abrir uno y
    // otro daba dos libros de distinto porte — y el jugador no tiene forma
    // de saber por que.
    //
    // Todo el libro usa una maqueta de 760x440. Escalamos el objeto raíz
    // completo para que portada, páginas y contenido crezcan juntos; cambiar
    // solo el fondo deja el texto amontonado en páginas pequeñas.
    private const float MinWindowWidth = 760f;
    private const float MaxWindowWidth = 1180f;
    private const float WindowAspect = 760f / 440f;
    private const float LeftReserve = 215f;
    private const float SideMargin = 16f;
    private const float VerticalMargin = 14f;

    private float windowScale = 1f;

    private void MeasureWindow()
    {
        RectTransform canvasRect = root != null
            ? root.transform.parent as RectTransform
            : null;

        float canvasWidth = canvasRect != null ? canvasRect.rect.width : 800f;
        float canvasHeight = canvasRect != null ? canvasRect.rect.height : 600f;

        float availableWidth = canvasWidth - LeftReserve - SideMargin * 2f;
        float availableHeight = canvasHeight - VerticalMargin * 2f;
        float maxScaleByWidth = availableWidth / MinWindowWidth;
        float maxScaleByHeight = availableHeight / (MinWindowWidth / WindowAspect);
        float maxScale = MaxWindowWidth / MinWindowWidth;
        windowScale = Mathf.Max(0.5f,
            Mathf.Min(maxScaleByWidth, maxScaleByHeight, maxScale));
    }

    public static bool IsOpen { get; private set; }
    private static BookshelfArchiveWindow current;

    private GameObject root;
    private RectTransform readingContent;
    private int selectedGame;
    private bool releasedInput;

    /// <summary>La cierra porque el jugador se murió.
    ///
    /// ====================== POR QUE AL EMPEZAR LA MUERTE ======================
    ///
    /// Reporte: "al morir teniendo abierta la interfaz del bookshelf hay que
    /// cerrar el bookshelf y volver a la partida normal para terminar de ver
    /// la animación de muerte del player y seguido de eso el menú game over".
    ///
    /// El minijuego y los paneles de las trampas ya se cerraban solos en
    /// `PlayerDeathHandler.HandleDied`; esta ventana no estaba en esa lista y
    /// se quedaba encima, tapando la muerte. Y el Game Over llega después de
    /// la animación, así que lo que el jugador veía era su ventana del
    /// estante y nada más, hasta que la cerraba a mano.
    ///
    /// Se llama desde el MISMO lugar que las otras: el arranque de la muerte,
    /// antes de que el cuerpo se voltee.</summary>
    public static void CloseForPlayerDeath()
    {
        if (current != null) current.Close();
    }

    public static BookshelfArchiveWindow Open()
    {
        if (current != null) current.Close();

        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return null;

        GameObject obj = new GameObject("ArchivoDeMinijuegos", typeof(RectTransform));
        obj.transform.SetParent(canvas.transform, false);

        BookshelfArchiveWindow window = obj.AddComponent<BookshelfArchiveWindow>();
        window.root = obj;
        current = window;
        IsOpen = true;
        window.Build();
        return window;
    }

    private void Build()
    {
        // ====================== NO PAUSA, COMO EL LIBRO DE LOS MINIJUEGOS ======================
        //
        // Pausaba el juego entero. El libro de los minijuegos no lo hace a
        // proposito —la ronda sigue, los goblins siguen pegando, y de eso
        // trata leer en medio de una pelea— y se pidio que este se comporte
        // igual.
        //
        // El teclado SI se sigue reservando (`PlayerInputLock`): el libro usa
        // las teclas y el mago queda quieto y expuesto, que es el precio.
        // Para poder esquivar esta el pad de la ventanita.
        PlayerInputLock.Acquire();
        GameplayHudHider.Hide(root);
        GameplayBlur.Show(root.transform.parent);
        UiAboveWorld.Ensure();

        // Y la ventanita de la pelea, por lo mismo: si el mundo sigue
        // corriendo, el jugador tiene que poder verlo.
        // En el archivo el jugador debe seguir junto al bookshelf. El pad de
        // esquiva sí se conserva para los minijuegos, donde Centro está atado
        // al libro y el jugador puede moverse.
        PlayerPreviewWindow.Open(null, null, false);

        MeasureWindow();

        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);

        // Corrido a la derecha para no tapar la ventanita, igual que el otro.
        rootRect.anchoredPosition = new Vector2(LeftReserve * 0.5f, 0f);
        rootRect.sizeDelta = new Vector2(MinWindowWidth, MinWindowWidth / WindowAspect);
        rootRect.localScale = Vector3.one * windowScale;

        Image cover = root.AddComponent<Image>();
        cover.sprite = BookPageSpriteFactory.Cover;
        cover.raycastTarget = true;

        BuildSpine();
        BuildIndexPage();
        BuildReadingPage();
        BuildCloseButton();
        RefreshReadingPage();
    }

    private void BuildSpine()
    {
        GameObject spine = NewUI("Lomo", root.transform);
        RectTransform rect = spine.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(16f, -28f);

        Image image = spine.AddComponent<Image>();
        image.sprite = BookPageSpriteFactory.Spine;
        image.raycastTarget = false;
    }

    private RectTransform BuildPage(string name, float x, float width)
    {
        GameObject page = NewUI(name, root.transform);
        RectTransform rect = page.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(width, 398f);
        rect.anchoredPosition = new Vector2(x, 0f);

        Image image = page.AddComponent<Image>();
        image.sprite = BookPageSpriteFactory.Page;
        image.raycastTarget = false;
        return rect;
    }

    private void BuildIndexPage()
    {
        RectTransform page = BuildPage("Indice", -188f, 354f);
        RectTransform inner = NewRect("ContenidoIndice", page, new Vector2(14f, 14f),
            new Vector2(-14f, -14f));

        Text heading = Line(inner, "ARCHIVO DE DESAFÍOS", 14, FontStyle.Bold,
            AbilityBookWindow.Heading);
        Place(heading.rectTransform, new Vector2(0f, 0f), new Vector2(326f, 24f));

        Text subtitle = Line(inner, "Selecciona un libro para consultar su ficha.",
            10, FontStyle.Italic, AbilityBookWindow.InkSoft);
        Place(subtitle.rectTransform, new Vector2(0f, -28f), new Vector2(326f, 34f));

        for (int i = 0; i < AbilityBookProgress.GamesPerFloor; i++)
            BuildGameButton(inner, i);

        Text footer = Line(inner, "Solo puedes rejugar desafíos ya vencidos.",
            9, FontStyle.Normal, AbilityBookWindow.InkSoft);
        Place(footer.rectTransform, new Vector2(0f, -350f), new Vector2(326f, 30f));
    }

    private void BuildGameButton(RectTransform parent, int game)
    {
        AbilityBookGameInfo info = BookshelfChallenge.InfoForGame(game);
        bool playable = CanReplay(game, info);
        string state = info.IsProvisional ? "PROVISIONAL" : playable ? "SUPERADO" : "PENDIENTE";
        Color stateColor = info.IsProvisional
            ? new Color(0.56f, 0.30f, 0.17f)
            : playable ? new Color(0.19f, 0.46f, 0.24f) : AbilityBookWindow.InkSoft;

        GameObject row = NewUI("Desafio" + game, parent);
        RectTransform rowRect = row.GetComponent<RectTransform>();
        Place(rowRect, new Vector2(0f, -74f - game * 88f), new Vector2(326f, 78f));

        Image bg = row.AddComponent<Image>();
        bg.color = selectedGame == game
            ? new Color(0.75f, 0.62f, 0.39f, 0.42f)
            : new Color(0.33f, 0.25f, 0.16f, 0.13f);

        Button button = row.AddComponent<Button>();
        button.targetGraphic = bg;
        int captured = game;
        button.onClick.AddListener(() => SelectGame(captured));

        GameObject imageObj = NewUI("Caratula", row.transform);
        RectTransform imageRect = imageObj.GetComponent<RectTransform>();
        imageRect.anchorMin = imageRect.anchorMax = new Vector2(0f, 0.5f);
        imageRect.pivot = new Vector2(0f, 0.5f);
        imageRect.anchoredPosition = new Vector2(7f, 0f);
        imageRect.sizeDelta = new Vector2(38f, 54f);
        Image icon = imageObj.AddComponent<Image>();
        icon.sprite = info.Cover != null ? info.Cover : BookPageSpriteFactory.ClosedBook;
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        Text title = Line(row.transform, info.Title, 10, FontStyle.Bold,
            AbilityBookWindow.Ink);
        Place(title.rectTransform, new Vector2(52f, 11f), new Vector2(265f, 28f));

        Text status = Line(row.transform, state, 9, FontStyle.Bold, stateColor);
        Place(status.rectTransform, new Vector2(52f, -17f), new Vector2(265f, 22f));
    }

    private void BuildReadingPage()
    {
        RectTransform page = BuildPage("Ficha", 188f, 354f);

        GameObject viewportObject = NewUI("VisorFicha", page);
        RectTransform viewportRect = viewportObject.GetComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = new Vector2(13f, 13f);
        viewportRect.offsetMax = new Vector2(-13f, -13f);
        Image viewportImage = viewportObject.AddComponent<Image>();
        viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
        viewportImage.raycastTarget = false;
        viewportObject.AddComponent<Mask>().showMaskGraphic = false;

        ScrollRect scroll = viewportObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.scrollSensitivity = 28f;

        GameObject content = NewUI("FichaDesplazable", viewportObject.transform);
        readingContent = content.GetComponent<RectTransform>();
        readingContent.anchorMin = new Vector2(0f, 1f);
        readingContent.anchorMax = new Vector2(1f, 1f);
        readingContent.pivot = new Vector2(0.5f, 1f);
        readingContent.anchoredPosition = Vector2.zero;
        readingContent.sizeDelta = Vector2.zero;

        VerticalLayoutGroup layout = content.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 4f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.childAlignment = TextAnchor.UpperLeft;

        ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewportRect;
        scroll.content = readingContent;
    }

    private void SelectGame(int game)
    {
        selectedGame = game;
        Transform index = root.transform.Find("Indice");
        if (index != null)
        {
            Destroy(index.gameObject);
            BuildIndexPage();
        }

        RefreshReadingPage();
    }

    private void RefreshReadingPage()
    {
        if (readingContent == null) return;
        ClearChildren(readingContent);

        AbilityBookGameInfo info = BookshelfChallenge.InfoForGame(selectedGame);
        bool completed = AbilityBookProgress.IsDone(
            EnergyCenterBallLibrary.CurrentFloor, selectedGame);
        bool canReplay = CanReplay(selectedGame, info);

        BuildHeader(info, completed, canReplay);
        Section("CÓMO SE JUEGA", info.Instructions);
        Section("CONTROLES", info.Controls);
        Section("OBJETIVO", info.Goal);
        Section("DIFICULTAD", info.Difficulty);
        if (!string.IsNullOrEmpty(info.Notes)) Section("TEN EN CUENTA", info.Notes);
        BuildRewards(info);

        if (info.IsProvisional)
        {
            Line(readingContent, "ESTA FICHA ES UNA IDEA TEMPORAL. El minijuego aún no está implementado.",
                10, FontStyle.Bold, new Color(0.56f, 0.30f, 0.17f));
        }
        else if (!completed)
        {
            Line(readingContent, "Aún no venciste este desafío. El archivo permite consultarlo; para aprenderlo tendrás que encontrar su libro en el mapa.",
                10, FontStyle.Normal, AbilityBookWindow.InkSoft);
        }

        if (canReplay)
        {
            Rule(readingContent);
            AddActionButton("▶  REJUGAR DESAFÍO", OnReplaySelected);
        }

        ScrollRect scroll = readingContent.GetComponentInParent<ScrollRect>();
        if (scroll != null) scroll.verticalNormalizedPosition = 1f;
    }

    private void BuildHeader(AbilityBookGameInfo info, bool completed, bool canReplay)
    {
        GameObject header = NewUI("Cabecera", readingContent);
        LayoutElement layout = header.AddComponent<LayoutElement>();
        layout.minHeight = 74f;
        layout.preferredHeight = 74f;

        HorizontalLayoutGroup row = header.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 8f;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
        row.childAlignment = TextAnchor.MiddleLeft;

        GameObject coverObj = NewUI("Caratula", header.transform);
        LayoutElement coverLayout = coverObj.AddComponent<LayoutElement>();
        coverLayout.preferredWidth = 50f;
        coverLayout.preferredHeight = 68f;
        Image cover = coverObj.AddComponent<Image>();
        cover.sprite = info.Cover != null ? info.Cover : BookPageSpriteFactory.ClosedBook;
        cover.preserveAspect = true;
        cover.raycastTarget = false;

        GameObject titleColumn = NewUI("TituloEstado", header.transform);
        LayoutElement titleLayout = titleColumn.AddComponent<LayoutElement>();
        titleLayout.flexibleWidth = 1f;
        VerticalLayoutGroup stack = titleColumn.AddComponent<VerticalLayoutGroup>();
        stack.spacing = 4f;
        stack.childControlWidth = true;
        stack.childControlHeight = true;
        stack.childForceExpandWidth = true;
        stack.childForceExpandHeight = false;

        Line(titleColumn.transform, info.Title.ToUpper(), 13, FontStyle.Bold,
            AbilityBookWindow.Heading);

        string state = info.IsProvisional ? "PROVISIONAL · NO JUGABLE"
            : canReplay ? "SUPERADO · PUEDES REJUGAR"
            : completed ? "SUPERADO · JUEGO NO DISPONIBLE"
            : "PENDIENTE · AÚN NO VENCIDO";
        Color color = info.IsProvisional
            ? new Color(0.56f, 0.30f, 0.17f)
            : canReplay ? new Color(0.19f, 0.46f, 0.24f)
            : AbilityBookWindow.InkSoft;
        Line(titleColumn.transform, state, 9, FontStyle.Bold, color);
    }

    private void BuildRewards(AbilityBookGameInfo info)
    {
        if (info.IsProvisional)
        {
            Section("RECOMPENSA", "Todavía sin definir.");
            return;
        }

        Line(readingContent, "RECOMPENSA", 11, FontStyle.Bold,
            AbilityBookWindow.Heading);
        if (info.TaughtAbilities == null || info.TaughtAbilities.Length == 0)
        {
            Line(readingContent, "Este desafío no enseña habilidades.", 10,
                FontStyle.Normal, AbilityBookWindow.InkSoft);
            return;
        }

        for (int i = 0; i < info.TaughtAbilities.Length; i++)
        {
            MiniGameRewards.Entry entry = info.TaughtAbilities[i];
            GameObject row = NewUI("RecompensaHabilidad", readingContent);
            LayoutElement rowLayout = row.AddComponent<LayoutElement>();
            rowLayout.minHeight = rowLayout.preferredHeight = 22f;

            HorizontalLayoutGroup group = row.AddComponent<HorizontalLayoutGroup>();
            group.spacing = 6f;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = false;
            group.childAlignment = TextAnchor.MiddleLeft;

            GameObject iconObject = NewUI("Icono", row.transform);
            LayoutElement iconLayout = iconObject.AddComponent<LayoutElement>();
            iconLayout.preferredWidth = iconLayout.preferredHeight = 18f;
            Image icon = iconObject.AddComponent<Image>();
            icon.sprite = AbilityIconRegistry.Get(entry.Ability, 24);
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            Text label = Line(row.transform, entry.Ability + "  × " + entry.Units,
                10, FontStyle.Normal, AbilityBookWindow.Ink);
            LayoutElement labelLayout = label.gameObject.AddComponent<LayoutElement>();
            labelLayout.flexibleWidth = 1f;
        }
    }

    private static bool CanReplay(int game, AbilityBookGameInfo info)
    {
        return info != null && info.BuildPlayArea != null
            && AbilityBookProgress.IsDone(EnergyCenterBallLibrary.CurrentFloor, game);
    }

    private void OnReplaySelected()
    {
        AbilityBookGameInfo info = BookshelfChallenge.InfoForGame(selectedGame);
        if (!CanReplay(selectedGame, info)) return;

        Close();
        AbilityBookWindow.Open(info);
    }

    private void Section(string heading, string body)
    {
        if (string.IsNullOrEmpty(body)) return;
        Line(readingContent, heading, 11, FontStyle.Bold, AbilityBookWindow.Heading);
        Line(readingContent, body, 10, FontStyle.Normal, AbilityBookWindow.Ink);
    }

    private void AddActionButton(string label, UnityEngine.Events.UnityAction action)
    {
        GameObject obj = NewUI("Accion", readingContent);
        LayoutElement layout = obj.AddComponent<LayoutElement>();
        layout.minHeight = 34f;
        layout.preferredHeight = 34f;

        Image image = obj.AddComponent<Image>();
        image.color = new Color(0.42f, 0.28f, 0.12f, 0.18f);
        Button button = obj.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);

        Text text = Line(obj.transform, label, 12, FontStyle.Bold,
            AbilityBookWindow.Heading);
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(7f, 2f);
        textRect.offsetMax = new Vector2(-7f, -2f);
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
    }

    private void BuildCloseButton()
    {
        GameObject obj = NewUI("Cerrar", root.transform);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-6f, -6f);
        rect.sizeDelta = new Vector2(26f, 26f);

        Image image = obj.AddComponent<Image>();
        image.color = new Color(0.25f, 0.16f, 0.1f, 0.85f);
        Button button = obj.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(Close);

        Text text = Line(obj.transform, "X", 14, FontStyle.Bold, CatCodexWindow.Gold);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = Vector2.zero;
        text.rectTransform.offsetMax = Vector2.zero;
        text.alignment = TextAnchor.MiddleCenter;
    }

    private void Update()
    {
        if (!SaveSlotPanel.IsNamingRun && Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    public void Close()
    {
        if (root == null) return;
        ReleaseInput();
        GameplayHudHider.Show();
        GameplayBlur.Hide();
        PlayerPreviewWindow.Close();
        if (current == this) current = null;
        IsOpen = false;

        GameObject dying = root;
        root = null;
        Destroy(dying);
    }

    private void ReleaseInput()
    {
        if (releasedInput) return;
        releasedInput = true;
        PlayerInputLock.Release();
    }

    private void OnDestroy()
    {
        GameplayTimeScale.Release(this);
        ReleaseInput();
        if (root == null) return;
        if (current != this) return;

        current = null;
        IsOpen = false;
        GameplayHudHider.Show();
        GameplayBlur.Hide();
    }

    private static GameObject NewUI(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private static RectTransform NewRect(string name, Transform parent,
        Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject obj = NewUI(name, parent);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return rect;
    }

    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
            Destroy(parent.GetChild(i).gameObject);
    }

    private static Text Line(Transform parent, string content, int size,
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
        text.text = content;

        ContentSizeFitter fitter = obj.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return text;
    }

    private static void Rule(Transform parent)
    {
        GameObject obj = NewUI("Separador", parent);
        Image image = obj.AddComponent<Image>();
        image.color = new Color(0.38f, 0.30f, 0.21f, 0.45f);
        image.raycastTarget = false;
        LayoutElement layout = obj.AddComponent<LayoutElement>();
        layout.minHeight = layout.preferredHeight = 2f;
    }
}
