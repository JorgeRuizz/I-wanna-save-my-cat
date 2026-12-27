using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// La ventana al gameplay real mientras el libro está abierto: una cámara que
/// sigue al mago, metida en la esquina donde normalmente va el minimapa, con
/// la sangre de sus heridas pintada en el borde.
///
/// PARA QUÉ EXISTE. El libro no pausa nada (ver `AbilityBookWindow`): la ronda
/// sigue, los goblins siguen pegando y el mago se queda quieto porque sus
/// controles están bloqueados. Hasta ahora eso era información que el jugador
/// NO TENÍA — se enteraba de que lo estaban matando cuando moría. Esta ventana
/// le devuelve la decisión: seguir con el desafío, o cerrar el libro y
/// defenderse.
///
/// Y NO ES EL MINIMAPA CON OTRA CARA. El minimapa muestra puntos de colores en
/// un plano; esto muestra el JUEGO. La diferencia importa para lo que el
/// jugador tiene que decidir: un punto rojo al lado de uno verde no dice si la
/// Sombra ya lo está matando por él, y la imagen sí.
///
/// =================== POR QUÉ UNA CÁMARA Y NO UN DIBUJO ===================
///
/// Es el mismo recurso que ya usa el minijuego del libro (ver
/// `AbilityBookMiniCamera`): cámara secundaria + `RenderTexture` + `RawImage`.
/// Funciona por lo mismo que allá — la escena tiene UNA cámara principal con
/// un Canvas en Screen Space - Camera colgado de ella, así que una segunda
/// cámara no le mueve nada a la interfaz y no dibuja la interfaz adentro de la
/// ventanita.
///
/// MÁS ALTA QUE ANCHA, y es lo que se pidió: 200x300. En un juego donde el
/// peligro viene caminando, lo que hay que ver es cuánto espacio queda por
/// delante y por detrás — un encuadre apaisado muestra más pared y menos
/// amenaza.
///
/// DÓNDE VA, Y POR QUÉ AHÍ ENTRA. El libro mide 760x440 centrado en un lienzo
/// de 1280x720, o sea que ocupa de x=260 a x=1020. Esta ventana va pegada a la
/// esquina de abajo a la izquierda y termina en x=216: no se tocan. No es
/// casualidad ni suerte — es la razón por la que mide 200 de ancho y no 300.
///
/// LA SANGRE SALE DE LA VIDA DE VERDAD y se lee en cada cuadro, no de una
/// copia ni de un contador propio. Por eso no se puede desincronizar: si el
/// jugador se cura, si le pega un veneno, si una habilidad le devuelve vida,
/// el borde responde solo. Ver `Refresh`.
/// </summary>
public class PlayerPreviewWindow : MonoBehaviour
{
    // --------------------------------------------------------- las medidas

    private const float Width = 200f;
    private const float Height = 300f;
    private const float Margin = 16f;
    private const float BorderThickness = 3f;

    /// <summary>Cuántas casillas de ALTO se ven. Nueve: alcanza para ver al
    /// mago y a lo que lo está rodeando, y no tanto como para que el mago sea
    /// un punto. Con el encuadre vertical, a lo ancho entran seis.</summary>
    private const float VisibleCells = 9f;

    private const int TextureWidth = 200;
    private const int TextureHeight = 300;

    private static PlayerPreviewWindow current;

    /// <summary>True si la ventanita está abierta Y con su pad de flechas a
    /// la vista.
    ///
    /// Lo pregunta `BookEscortInput` para saber si esas flechas tienen que
    /// mover al mago. El dueño del pad es esta ventana, así que la respuesta
    /// vive acá: antes la daba `AbilityBookWindow.IsOpen`, y eso dejaba el
    /// pad muerto en cualquier otra ventana que abriera la vista viva (el
    /// libro de asistencia, por ejemplo), con el mago clavado y el mundo
    /// andando.</summary>
    public static bool WalkingControlsVisible => current != null && current.showWalkingControls;

    private Camera view;
    private RenderTexture texture;
    private Transform player;
    private Health health;

    private GameObject uiRoot;
    private Image blood;
    private RectTransform canvasRect;
    private Camera canvasCamera;
    private GameObject tooltipObject;
    private RectTransform tooltipRect;
    private bool tooltipVisible;
    private Image healthFill;
    private Image roundFill;
    private Text healthValue;
    private Text roundValue;
    private GameObject slowClockIcon;
    private WaveManager waveManager;
    private RoundManager roundManager;
    private float statusRefreshTimer;
    private System.Action previewClickAction;
    private string previewTooltipText = "Pausar minijuego y volver a la pelea";
    private bool previewClickEnabled = true;
    private bool showWalkingControls = true;

    private const float TooltipWidth = 280f;
    private const float TooltipHeight = 30f;

    /// <summary>Refuerzo momentáneo al recibir un golpe. Ver `OnDamaged`.</summary>
    private float flash;

    private int shownStep = -1;

    // ================================================================ abrir

    public static void Open()
    {
        Open(null, null, true);
    }

    /// <summary>Abre la cámara viva con acción y texto de hover configurables.</summary>
    public static void Open(System.Action onPreviewClick, string tooltipText)
    {
        Open(onPreviewClick, tooltipText, true, true);
    }

    /// <summary>Abre la vista viva y permite ocultar el pad de movimiento en
    /// ventanas que requieren que el jugador permanezca junto a un objeto,
    /// como el archivo del bookshelf. Los minijuegos conservan el pad.</summary>
    public static void Open(System.Action onPreviewClick, string tooltipText,
        bool allowWalkingControls)
    {
        Open(onPreviewClick, tooltipText, allowWalkingControls, true);
    }

    /// <summary>Abre la vista viva. `allowPreviewClick` permite dejar la imagen
    /// como observación solamente; los minijuegos usan su propio botón de pausa.</summary>
    public static void Open(System.Action onPreviewClick, string tooltipText,
        bool allowWalkingControls, bool allowPreviewClick)
    {
        if (current != null) return;

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null) return;

        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null) return;

        GameObject host = new GameObject("VistaDelJugador");

        current = host.AddComponent<PlayerPreviewWindow>();
        current.player = playerObj.transform;
        current.health = playerObj.GetComponent<Health>();
        bool challengeRunning = BookMiniGameRuntime.HasLiveChallenge;
        current.previewClickAction = onPreviewClick != null
            ? onPreviewClick
            : current.PauseMiniGameAndReturnToFight;
        // UN TEXTO VACIO QUIERE DECIR "SIN CARTEL", y es lo que pide el
        // minijuego: ahi la ventanita no es un boton, es un pad para mover al
        // mago, y un cartel pegado al cursor lo tapa.
        current.previewTooltipText = challengeRunning
            ? null
            : string.IsNullOrEmpty(tooltipText) && allowPreviewClick
                ? "Pausar minijuego y volver a la pelea"
                : tooltipText;
        current.previewClickEnabled = allowPreviewClick && !challengeRunning;
        current.showWalkingControls = allowWalkingControls;
        if (!allowWalkingControls) BookEscortInput.ReleaseAll();
        current.Build(canvasObj.transform);
    }

    /// <summary>Cierra la que esté abierta. Idempotente: la llaman los dos
    /// caminos que cierran el libro.</summary>
    public static void Close()
    {
        if (current == null) return;

        // Un boton del pad que se destruye apretado nunca manda su "arriba",
        // y el mago se quedaria caminando solo para siempre.
        BookEscortInput.ReleaseAll();

        Destroy(current.gameObject);
        current = null;
    }

    // =============================================================== armado

    private void Build(Transform canvas)
    {
        texture = new RenderTexture(TextureWidth, TextureHeight, 16)
        {
            name = "VistaDelJugadorRT",

            // Punto, como todo el arte de este juego: filtrada, la ventanita
            // sería un borrón de píxeles estirados.
            filterMode = FilterMode.Point,
        };

        view = gameObject.AddComponent<Camera>();
        view.orthographic = true;
        view.orthographicSize = VisibleCells * 0.5f;
        view.aspect = Width / Height;
        view.targetTexture = texture;

        // Fondo opaco y oscuro: lo que quede fuera del mapa tiene que leerse
        // como "acá no hay nada", no como un agujero en la interfaz.
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = new Color(0.04f, 0.04f, 0.07f);

        // Por debajo de la principal. No cambia nada mientras dibuje a una
        // textura, pero deja dicho que no compite por la pantalla.
        view.depth = -9;

        SnapToPlayer();
        BuildUi(canvas);

        if (health != null) health.OnDamaged.AddListener(HandleDamaged);
    }

    private void BuildUi(Transform canvas)
    {
        canvasRect = canvas as RectTransform;
        Canvas canvasComponent = canvas.GetComponent<Canvas>();
        if (canvasComponent != null) canvasCamera = canvasComponent.worldCamera;

        uiRoot = NewUi("VistaDelJugador", canvas);

        RectTransform rect = uiRoot.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(Margin, Margin);
        rect.sizeDelta = new Vector2(Width, Height);

        // Un píxel de arte por punto de interfaz. El bisel conserva el hueco
        // original de la cámara y la misma superficie de clic.
        Image border = uiRoot.AddComponent<Image>();
        MedievalMenuArt.Style(border, MedievalMenuArt.Panel, Color.white);
        border.pixelsPerUnitMultiplier = 2f;

        // En los minijuegos la preview solo observa: la pausa pertenece al
        // botón azul del desafío. Otros paneles pueden conservar su acción
        // contextual explícita.
        if (previewClickEnabled)
        {
            Button closeBook = uiRoot.AddComponent<Button>();
            closeBook.targetGraphic = border;
            closeBook.transition = Selectable.Transition.None;
            closeBook.onClick.AddListener(HandlePreviewClick);
        }

        EventTrigger hover = uiRoot.AddComponent<EventTrigger>();
        hover.triggers = new System.Collections.Generic.List<EventTrigger.Entry>();
        AddHoverEvent(hover, EventTriggerType.PointerEnter, ShowTooltip);
        AddHoverEvent(hover, EventTriggerType.PointerExit, HideTooltip);

        GameObject feed = NewUi("Imagen", uiRoot.transform);

        RectTransform feedRect = feed.GetComponent<RectTransform>();
        feedRect.anchorMin = Vector2.zero;
        feedRect.anchorMax = Vector2.one;
        feedRect.offsetMin = new Vector2(BorderThickness, BorderThickness);
        feedRect.offsetMax = new Vector2(-BorderThickness, -BorderThickness);

        RawImage image = feed.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;

        // La sangre va ENCIMA de la imagen y adentro del marco: es una herida
        // en el cristal, no un borde decorativo.
        GameObject bloodObj = NewUi("Sangre", feed.transform);

        RectTransform bloodRect = bloodObj.GetComponent<RectTransform>();
        bloodRect.anchorMin = Vector2.zero;
        bloodRect.anchorMax = Vector2.one;
        bloodRect.offsetMin = Vector2.zero;
        bloodRect.offsetMax = Vector2.zero;

        blood = bloodObj.AddComponent<Image>();
        blood.raycastTarget = false;
        blood.enabled = false;

        Image crest = NewUi("Filete", uiRoot.transform).AddComponent<Image>();
        crest.sprite = BalanceBookArt.Rule;
        crest.raycastTarget = false;
        RectTransform crestRect = crest.rectTransform;
        crestRect.anchorMin = crestRect.anchorMax = crestRect.pivot = new Vector2(0.5f, 1f);
        crestRect.sizeDelta = crest.sprite.rect.size;
        crestRect.anchoredPosition = new Vector2(0f, -1f);

        BuildStatusOverlay(uiRoot.transform);

        // Las cuatro flechas para esquivar sin cerrar el libro. Van DESPUES
        // del recuadro para quedar encima de el: el recuadro entero es un
        // boton ("pausar y volver a la pelea") y un clic en una flecha no
        // tiene que cerrar el minijuego.
        if (showWalkingControls)
            BookEscortPad.Build(uiRoot.transform);

        // Y las habilidades que valen la pena acá: las de clic con
        // enfriamiento, las únicas donde el momento importa. Ver
        // `AbilityPreviewPad`, que decide cuáles solas.
        //
        // A la misma altura que el pad y del otro lado: las flechas van a la
        // derecha y esto a la izquierda, así ninguna mano tapa a la otra.
        AbilityPreviewPad.Build(uiRoot.transform, BookEscortPad.Bottom);
        BuildSlowClockIcon(uiRoot.transform);

        // POR ENCIMA DEL MUNDO, como el resto de la interfaz armada por
        // código (ver `UiAboveWorld`): sin esto, en una zona oscura la
        // penumbra se dibuja sobre la ventanita.
        UiAboveWorld.Ensure();

        // Y adelante de todo lo que ya estaba en el lienzo: el minimapa se
        // esconde solo mientras el libro está abierto (ver `Minimap`), pero
        // lo que venga después no tiene por qué saberlo.
        uiRoot.transform.SetAsLastSibling();
        // Sin texto no se arma: no alcanza con dejarlo en blanco, porque el
        // recuadro del cartel igual aparecería pegado al cursor.
        if (!string.IsNullOrEmpty(previewTooltipText)) BuildTooltip(canvas);
    }

    private void BuildStatusOverlay(Transform parent)
    {
        GameObject panel = NewUi("EstadoDelGameplay", parent);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.zero;
        panelRect.pivot = Vector2.zero;
        panelRect.anchoredPosition = new Vector2(5f, 5f);
        panelRect.sizeDelta = new Vector2(190f, 43f);

        Image panelImage = panel.AddComponent<Image>();
        MedievalMenuArt.Style(panelImage, MedievalMenuArt.Header, Color.white);
        panelImage.pixelsPerUnitMultiplier = 2f;
        panelImage.raycastTarget = false;

        CreateStatusRow(panel.transform, "Vida", "HP", 22f,
            BarRowSpriteFactory.Stat.Health, out healthFill, out healthValue);
        CreateStatusRow(panel.transform, "Ronda", GameLanguage.IsEnglish ? "ROUND" : "RONDA", 5f,
            BarRowSpriteFactory.Stat.Round, out roundFill, out roundValue);
        waveManager = FindObjectOfType<WaveManager>();
        roundManager = FindObjectOfType<RoundManager>();
        RefreshStatusOverlay();
    }

    private void CreateStatusRow(Transform parent, string objectName, string title, float y,
        BarRowSpriteFactory.Stat stat, out Image fill, out Text value)
    {
        bool isRound = stat == BarRowSpriteFactory.Stat.Round;
        RectTransform row = (RectTransform)NewUi(objectName, parent).transform;
        row.anchorMin = row.anchorMax = row.pivot = Vector2.zero;
        row.anchoredPosition = new Vector2(5f, y);
        row.sizeDelta = new Vector2(180f, 16f);

        Image badge = NewUi("Sello", row).AddComponent<Image>();
        badge.sprite = isRound ? ShopStatIconFactory.Hourglass : ShopStatIconFactory.Heart;
        badge.preserveAspect = true;
        badge.raycastTarget = false;
        badge.rectTransform.anchorMin = badge.rectTransform.anchorMax = badge.rectTransform.pivot = Vector2.zero;
        badge.rectTransform.sizeDelta = new Vector2(16f, 16f);

        Image slot = NewUi("Placa", row).AddComponent<Image>();
        AbilityHudArt.StylePlate(slot, AbilityHudArt.PlateOn, 1f);
        slot.raycastTarget = false;
        slot.rectTransform.anchorMin = Vector2.zero;
        slot.rectTransform.anchorMax = Vector2.one;
        slot.rectTransform.offsetMin = new Vector2(18f, 0f);
        slot.rectTransform.offsetMax = Vector2.zero;

        // Como en TopHud, los corazones y las gemas se recortan sobre su
        // silueta apagada. El título de ronda gana el ancho de dos sellos.
        Sprite meter = BarRowSpriteFactory.Row(stat, true);
        Image track = NewUi("Barra", row).AddComponent<Image>();
        track.sprite = BarRowSpriteFactory.Row(stat, false);
        track.raycastTarget = false;
        RectTransform trackRect = track.rectTransform;
        trackRect.anchorMin = trackRect.anchorMax = trackRect.pivot = new Vector2(0f, 0.5f);
        trackRect.sizeDelta = meter.rect.size;
        float left = 107f - meter.rect.width;
        trackRect.anchoredPosition = new Vector2(left, 0f);

        fill = NewUi("Relleno", trackRect).AddComponent<Image>();
        fill.sprite = meter;
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = Vector2.one;
        fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.raycastTarget = false;

        CreateOverlayText(row, title, 24f, left - 3f, TextAnchor.MiddleLeft, 10, MedievalMenuArt.Gold);
        value = CreateOverlayText(row, "--", 111f, 174f, TextAnchor.MiddleRight, 11, MedievalMenuArt.Text);
    }

    private Text CreateOverlayText(Transform parent, string text, float left, float right,
        TextAnchor alignment, int fontSize, Color color)
    {
        Text label = NewUi("Texto", parent).AddComponent<Text>();
        RectTransform rect = label.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(0f, 1f);
        rect.offsetMin = new Vector2(left, 0f);
        rect.offsetMax = new Vector2(right, 0f);
        label.font = UiFont.Pixel;
        label.fontSize = label.resizeTextMaxSize = fontSize;
        label.resizeTextMinSize = 8;
        label.resizeTextForBestFit = true;
        label.fontStyle = FontStyle.Bold;
        label.color = color;
        label.alignment = alignment;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.raycastTarget = false;
        label.text = text;
        return label;
    }

    private static Sprite clockSprite;

    private void BuildSlowClockIcon(Transform parent)
    {
        slowClockIcon = NewUi("RelojDeCamaraLenta", parent);
        RectTransform rect = (RectTransform)slowClockIcon.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        rect.anchoredPosition = new Vector2(-7f, -7f);
        rect.sizeDelta = new Vector2(20f, 20f);

        if (clockSprite == null)
            clockSprite = AbilityHudArt.Render("RelojDeBronce", new[] {
                ".....oooooo.....", "...oo9iaa99oo...", "..o9a97777999o..", ".o9a7ooccoo789o.",
                ".oa7oCBBBCCo78o.", "o97oCBjwBBCCo78o", "o97oBBjwBBBCo78o", "oa7cBBjwBBBCc68o",
                "o97cBBjwwwnCc68o", "o97oCCBjjjBCo68o", "o87oCCBBBBCCo68o", ".o87oCCCCCCo68o.",
                ".o887ooccoo668o.", "..o8866666888o..", "...oo888888oo...", ".....oooooo....."
            });
        Image face = slowClockIcon.AddComponent<Image>();
        face.sprite = clockSprite;
        face.raycastTarget = false;
        slowClockIcon.SetActive(false);
    }

    private void RefreshStatusOverlay()
    {
        if (healthFill != null)
        {
            float fraction = health != null && health.MaxHealth > 0
                ? Mathf.Clamp01(health.CurrentHealth / (float)health.MaxHealth)
                : 0f;
            healthFill.fillAmount = fraction;
            if (healthValue != null)
                healthValue.text = health != null
                    ? health.CurrentHealth + "/" + health.MaxHealth
                    : "--";
        }

        if (waveManager == null) waveManager = FindObjectOfType<WaveManager>();
        if (roundManager == null) roundManager = FindObjectOfType<RoundManager>();
        if (roundFill != null)
        {
            int total = waveManager != null ? waveManager.RoundTotalEnemyHealth : 0;
            int dealt = waveManager != null ? waveManager.DamageDealtThisRound : 0;
            roundFill.fillAmount = total > 0 ? Mathf.Clamp01(dealt / (float)total) : 0f;
            if (roundValue != null)
                roundValue.text = roundManager != null
                    ? roundManager.CurrentRound + "/" + roundManager.TotalRounds
                    : "--";
        }

        if (slowClockIcon != null)
        {
            float scale = GameplayTimeScale.EffectiveMultiplier;
            bool slowed = scale > 0f && scale < 0.99f;
            if (slowClockIcon.activeSelf != slowed) slowClockIcon.SetActive(slowed);
        }
    }

    private void PauseMiniGameAndReturnToFight()
    {
        BookMiniGameRuntime.PauseAndReturnToFight();
    }

    private void EnforceReadOnlyDuringChallenge()
    {
        if (!previewClickEnabled || !BookMiniGameRuntime.HasLiveChallenge) return;

        previewClickEnabled = false;
        previewClickAction = null;
        previewTooltipText = "Usa el botón azul de arriba a la derecha para pausar el minijuego.";
        if (uiRoot == null) return;

        Button previewButton = uiRoot.GetComponent<Button>();
        if (previewButton == null) return;
        previewButton.onClick.RemoveListener(HandlePreviewClick);
        Destroy(previewButton);
    }

    private void HandlePreviewClick()
    {
        if (BookMiniGameRuntime.HasLiveChallenge)
        {
            EnforceReadOnlyDuringChallenge();
            return;
        }
        if (previewClickAction != null) previewClickAction.Invoke();
        else PauseMiniGameAndReturnToFight();
    }

    private static void AddHoverEvent(EventTrigger trigger, EventTriggerType type,
        System.Action action)
    {
        EventTrigger.Entry entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(_ => action?.Invoke());
        trigger.triggers.Add(entry);
    }

    private void BuildTooltip(Transform canvas)
    {
        tooltipObject = NewUi("AvisoPreview", canvas);
        tooltipRect = tooltipObject.GetComponent<RectTransform>();
        tooltipRect.anchorMin = Vector2.zero;
        tooltipRect.anchorMax = Vector2.zero;
        tooltipRect.pivot = new Vector2(0f, 1f);
        tooltipRect.sizeDelta = new Vector2(TooltipWidth, TooltipHeight);

        Image background = tooltipObject.AddComponent<Image>();
        MedievalMenuArt.Style(background, MedievalMenuArt.Panel, Color.white);
        background.pixelsPerUnitMultiplier = 2f;
        background.raycastTarget = false;

        GameObject labelObject = NewUi("Texto", tooltipObject.transform);
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(8f, 2f);
        labelRect.offsetMax = new Vector2(-8f, -2f);

        Text label = labelObject.AddComponent<Text>();
        label.font = UiFont.Pixel;
        label.fontSize = 12;
        label.fontStyle = FontStyle.Bold;
        label.color = MedievalMenuArt.Gold;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 8;
        label.resizeTextMaxSize = 12;
        label.alignment = TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
        label.text = GameLanguage.Translate(previewTooltipText);

        Outline outline = labelObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(1f, -1f);

        tooltipObject.SetActive(false);
    }

    private void ShowTooltip()
    {
        tooltipVisible = true;
        if (tooltipObject == null) return;

        tooltipObject.SetActive(true);
        tooltipObject.transform.SetAsLastSibling();
        UpdateTooltipPosition();
    }

    private void HideTooltip()
    {
        tooltipVisible = false;
        if (tooltipObject != null) tooltipObject.SetActive(false);
    }

    private void UpdateTooltipPosition()
    {
        if (!tooltipVisible || tooltipRect == null || canvasRect == null) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, Input.mousePosition, canvasCamera, out Vector2 local)) return;

        Rect area = canvasRect.rect;
        float x = local.x - area.xMin + 18f;
        float y = local.y - area.yMin - 18f;
        x = Mathf.Clamp(x, 4f, area.width - TooltipWidth - 4f);
        y = Mathf.Clamp(y, TooltipHeight + 4f, area.height - 4f);
        tooltipRect.anchoredPosition = new Vector2(x, y);
    }

    // ================================================================ vivir

    private void LateUpdate()
    {
        if (player == null)
        {
            // El mago murió o se lo llevó una recarga: la ventana no tiene a
            // quién mirar.
            Close();
            return;
        }

        // La preview puede abrirse antes de que el minijuego cree su runtime.
        // Si el desafío arranca después, retirar también el botón que pudiera
        // haber quedado sobre la imagen.
        EnforceReadOnlyDuringChallenge();

        Follow();
        Refresh();
        statusRefreshTimer -= Time.unscaledDeltaTime;
        if (statusRefreshTimer <= 0f)
        {
            statusRefreshTimer = 0.15f;
            RefreshStatusOverlay();
        }
        UpdateTooltipPosition();
    }

    /// <summary>Encuadra al jugador Y al libro. SIN SUAVIZADO A PROPÓSITO:
    /// esto no es una cámara de juego sino un monitor, y un monitor que se
    /// arrastra detrás del sujeto hace dudar de si lo que se ve está pasando
    /// ahora.
    ///
    /// ====================== POR QUE NO SIGUE SOLO AL JUGADOR ======================
    ///
    /// Seguia al jugador y nada mas, o sea que el jugador quedaba CLAVADO en
    /// el centro exacto de la ventanita para siempre. Un golpe lo movia de
    /// verdad —su posicion cambiaba— pero la camara se movia con el, asi que
    /// desde afuera se veia como si algo lo devolviera al libro. No habia tal
    /// mecanica: era el encuadre.
    ///
    /// Apuntando al PUNTO MEDIO entre los dos, el jugador se corre del centro
    /// cuando lo empujan y el libro se corre para el otro lado. Esa separacion
    /// es justo el dato que hace falta mirar, porque alejarse de mas cierra el
    /// minijuego (ver `StaticPullAbility`).
    ///
    /// ====================== Y LOS DOS ENTRAN SIEMPRE ======================
    ///
    /// Con el punto medio, cada uno queda a la MITAD de la separacion del
    /// centro del cuadro. La cuerda aguanta 5 losas
    /// (`EnergyCenterEffects.GetYoYoMaxDistance`), asi que lo mas lejos que
    /// pueden estar del centro es 2.5 — y la ventanita ve +-3.0 de ancho y
    /// +-4.5 de alto (`VisibleCells` 9, textura 200x300). Entran los dos
    /// hasta el ultimo centimetro antes de que se corte, sin tocar el zoom.
    /// Medido en `Tools/sim_libro_lazo.py`.</summary>
    private void Follow()
    {
        Vector2 look = player.position;

        EnergyCenterEffects book = BookMiniGameRuntime.AbsorbedCenter();
        if (book != null) look = (look + (Vector2)book.transform.position) * 0.5f;

        transform.position = new Vector3(look.x, look.y, -10f);
    }

    private void SnapToPlayer()
    {
        if (player != null) Follow();
    }

    /// <summary>La sangre, leída de la vida de verdad en cada cuadro.
    ///
    /// SE LEE Y NO SE ACUMULA, y esa es toda la garantía de que no se
    /// desincronice. Un contador propio que subiera con cada golpe habría que
    /// bajarlo con cada curación, con cada corazón recogido, con cada
    /// habilidad que devuelve vida — y el día que aparezca una fuente nueva de
    /// vida, alguien se olvidaría. Preguntando `CurrentHealth / MaxHealth` no
    /// hay nada que olvidar.
    ///
    /// EL NIVEL SE REDONDEA A PASOS para no redibujar la textura en cada
    /// cuadro: lo que cambia seguido es el ALFA (el refuerzo del golpe, que es
    /// barato), y la mancha en sí solo se cambia cuando la vida cruza un
    /// escalón.</summary>
    private void Refresh()
    {
        if (blood == null) return;

        if (flash > 0f) flash = Mathf.Max(0f, flash - Time.deltaTime * 1.8f);

        float fraction = 1f;

        if (health != null && health.MaxHealth > 0)
        {
            fraction = Mathf.Clamp01(health.CurrentHealth / (float)health.MaxHealth);
        }

        float hurt = 1f - fraction;
        int step = Mathf.Clamp(Mathf.RoundToInt(hurt * BloodSteps), 0, BloodSteps);

        if (step != shownStep)
        {
            shownStep = step;
            blood.sprite = BloodSprite(step);
            blood.enabled = step > 0;
        }

        if (!blood.enabled) return;

        // El refuerzo del golpe: sube el alfa un momento y vuelve. No cambia
        // la mancha, así que no cuesta nada y no miente sobre la vida.
        blood.color = new Color(1f, 1f, 1f, Mathf.Clamp01(0.75f + flash * 0.25f));
    }

    private void HandleDamaged(int amount, Vector2 from)
    {
        flash = 1f;
    }

    private void OnDestroy()
    {
        if (health != null) health.OnDamaged.RemoveListener(HandleDamaged);

        if (uiRoot != null) Destroy(uiRoot);
        if (tooltipObject != null) Destroy(tooltipObject);

        if (texture != null)
        {
            if (view != null) view.targetTexture = null;

            texture.Release();
            Destroy(texture);
            texture = null;
        }

        if (current == this) current = null;
    }

    private static GameObject NewUi(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        return obj;
    }

    // ======================================================== la sangre

    /// <summary>En cuántos escalones se reparte la herida. Doce: la diferencia
    /// entre un escalón y el siguiente es menor que lo que pega un goblin, así
    /// que la mancha crece con cada golpe y nunca de un salto.</summary>
    private const int BloodSteps = 12;

    /// <summary>Lo más adentro que puede llegar la mancha, pase lo que pase.
    ///
    /// LA VENTANA EXISTE PARA VER. Una que se tapa justo cuando la vida está
    /// baja —o sea justo cuando hay que mirarla— sería exactamente al revés de
    /// útil: el jugador necesita ver si la Sombra lo está defendiendo
    /// PRECISAMENTE en el momento en que le queda poca vida.</summary>
    private const float MaxReach = 0.56f;

    private const int BloodWidth = 100;
    private const int BloodHeight = 150;

    private static Sprite[] bloodSprites;

    /// <summary>Los chorretones: dónde está cada uno (en grados), cuánto
    /// abarca y cuánto más hondo entra que el resto de la mancha.
    ///
    /// SON FIJOS Y ESCRITOS A MANO, no sorteados. Sorteándolos, cada escalón
    /// de herida tendría los chorretones en otro lado y la mancha parecería
    /// moverse sola cuando al jugador le pegan — lo que tiene que crecer es la
    /// mancha, no cambiar de forma. Con la tabla fija, cada escalón es el
    /// anterior un poco más adentro.
    ///
    /// Los ángulos no son múltiplos ni opuestos entre sí a propósito: en
    /// cuanto dos se enfrentan, el ojo ve un patrón.</summary>
    private static readonly float[] DripAngle = { 18f, 76f, 123f, 170f, 214f, 268f, 331f };
    private static readonly float[] DripWidth = { 0.30f, 0.22f, 0.38f, 0.19f, 0.34f, 0.26f, 0.21f };
    private static readonly float[] DripDepth = { 0.55f, 0.32f, 0.70f, 0.28f, 0.48f, 0.62f, 0.36f };

    private static Sprite BloodSprite(int step)
    {
        if (step <= 0) return null;

        if (bloodSprites == null) bloodSprites = new Sprite[BloodSteps + 1];
        if (bloodSprites[step] != null) return bloodSprites[step];

        return bloodSprites[step] = BuildBlood(step / (float)BloodSteps);
    }

    /// <summary>Dibuja la sangre del borde para un nivel de herida.
    ///
    /// ====================== QUE SE VEAN MANCHAS Y NO UN AURA ======================
    ///
    /// Un degradado rojo parejo desde el borde se lee como un filtro de
    /// pantalla, no como sangre. Lo que hace la diferencia es que el límite
    /// sea IRREGULAR: la profundidad a la que llega la mancha cambia con el
    /// ángulo, mezclando varias ondas de distinto tamaño. Como son senos con
    /// números fijos, el dibujo es el mismo siempre — la mancha crece hacia
    /// adentro con las heridas, pero no "hierve" de un cuadro al otro.
    ///
    /// Y SE MIDE EN CUADRADO, no en círculo: `max(|x|,|y|)` da una distancia
    /// al borde del RECTÁNGULO, así que la sangre entra pareja desde los
    /// cuatro lados. Con una distancia circular, las esquinas se llenarían
    /// mucho antes que el medio de los lados y parecería un ojo de cerradura.
    ///
    /// EL CENTRO NUNCA SE TAPA. Incluso al máximo la mancha llega a dos
    /// tercios del camino: la ventana existe para poder VER, y una que se
    /// tapa justo cuando el peligro es mayor sería exactamente al revés de
    /// útil.</summary>
    private static Sprite BuildBlood(float hurt)
    {
        Color[] px = new Color[BloodWidth * BloodHeight];

        // Hasta dónde llega la mancha de base, antes de las irregularidades.
        float reach = Mathf.Lerp(0.1f, 0.46f, hurt);

        // Y cuánto tapa lo que alcanza. Las dos cosas crecen juntas: una
        // herida grande es más extensa Y más oscura.
        float opacity = Mathf.Lerp(0.45f, 0.95f, hurt);

        for (int y = 0; y < BloodHeight; y++)
        {
            float ny = y / (float)(BloodHeight - 1) * 2f - 1f;

            for (int x = 0; x < BloodWidth; x++)
            {
                float nx = x / (float)(BloodWidth - 1) * 2f - 1f;

                // Distancia al borde del rectángulo: 0 en el centro, 1 pegado
                // al marco.
                float edge = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));

                // El límite irregular. Tres ondas de frecuencias que no son
                // múltiplos entre sí, para que el contorno no se repita.
                float angle = Mathf.Atan2(ny, nx);
                float wobble =
                    Mathf.Sin(angle * 3f + 0.7f) * 0.26f +
                    Mathf.Sin(angle * 7f + 2.1f) * 0.14f +
                    Mathf.Sin(angle * 13f + 4.4f) * 0.07f;

                // LOS CHORRETONES, Y SIN ELLOS ESTO NO ERA SANGRE. Solo con
                // las ondas de arriba el contorno salía SIMÉTRICO —`atan2` y
                // los senos espejan arriba con abajo— y el resultado se leía
                // como un estandarte, no como algo derramado. Estos siete
                // bultos están puestos en ángulos que no guardan relación
                // entre sí: son los que rompen la simetría y los que hacen
                // que la mancha tenga lugares donde entra más hondo.
                float drip = 0f;

                for (int d = 0; d < DripAngle.Length; d++)
                {
                    float diff = Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg,
                        DripAngle[d])) * Mathf.Deg2Rad;

                    if (diff >= DripWidth[d]) continue;

                    // Redondeado y no en punta: con `f * f` los chorretones
                    // salían picudos y se leían como rayos de luz saliendo
                    // del borde. Suavizados, son bultos.
                    float f = 1f - diff / DripWidth[d];

                    drip = Mathf.Max(drip, DripDepth[d] * f * f * (3f - 2f * f));
                }

                // EL TOPE ES LO QUE DE VERDAD DEJA EL CENTRO LIBRE, y hacía
                // falta: la ondulación suma hasta +0.47 y un chorretón hasta
                // +0.70, así que al máximo de heridas el borde se comía la
                // ventana entera y quedaba una rendija. El dibujo lo delató —
                // el comentario de arriba prometía "dos tercios" y el código
                // no lo estaba cumpliendo.
                //
                // Y es el tope el que tiene que estar, no una ondulación más
                // chica: la irregularidad es lo que hace que parezca sangre, y
                // recortarla para que entre sería cambiar lo que se ve por una
                // cuenta que no cierra.
                float spread = Mathf.Min(reach * (1f + wobble + drip), MaxReach);

                float inner = 1f - spread;
                if (edge <= inner) continue;

                float t = Mathf.Clamp01((edge - inner) / Mathf.Max(0.001f, 1f - inner));

                // SUBE RÁPIDO Y DESPUÉS SE APLANA. Con un `smoothstep` la
                // mancha ganaba opacidad despacio a lo largo de TODA la
                // banda, y el resultado se leía como un resplandor rojo en
                // vez de como algo derramado. Con esta curva, apenas pasado
                // el límite ya hay mancha de verdad y el degradado se gasta
                // en el primer tramo: queda un borde interior difuso y un
                // cuerpo sólido, que es como se ve la sangre sobre un cristal.
                float alpha = Mathf.Pow(t, 0.55f) * opacity;

                // Del rojo encendido en la punta de la mancha al casi negro
                // pegado al marco: la sangre vieja se oscurece.
                Color tone = Color.Lerp(new Color(0.62f, 0.04f, 0.05f),
                    new Color(0.17f, 0.01f, 0.02f), t);

                px[y * BloodWidth + x] = new Color(tone.r, tone.g, tone.b, alpha);
            }
        }

        Texture2D tex = new Texture2D(BloodWidth, BloodHeight, TextureFormat.RGBA32, false);

        tex.SetPixels(px);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, BloodWidth, BloodHeight),
            new Vector2(0.5f, 0.5f), 100f);
    }
}
