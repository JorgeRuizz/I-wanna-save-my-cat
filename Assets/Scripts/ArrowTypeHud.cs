using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Selector de tipo de flecha equipada — mismo estilo que `QuickShopBar`/
/// `TopHud` (ícono generado por código, recuadro oscuro). Reemplaza la
/// cuadrícula vieja de 9 botones (Normal/Fuego/Veneno/Explosiva/Rayo/Hielo/
/// Perforante/Viento/Vórtice — ver `PlayerAttack.normalArrowRow` etc.) sin
/// tocar `PlayerAttack` más que llamando a su `SelectArrowType(int)` ya
/// público, así que toda la lógica de desbloqueo/munición sigue siendo la
/// misma de siempre.
///
/// Se arma 100% por código en `Awake()` y se cuelga del mismo "Player HUD"
/// que usa `TopHud`, debajo suyo — a pedido del usuario, que las barras
/// viejas y esta cuadrícula vieja quedaban encimadas. Como ambos paneles
/// ahora comparten el mismo esquema de anclaje (arriba-izquierda) y se
/// apilan uno debajo del otro en vez de superponerse, no hace falta tocar
/// `TopHud` para que coexistan bien.
///
/// Solo muestra los botones de tipos DESBLOQUEADOS (igual que
/// `PlayerAttack.IsRowVisible`) — un `GridLayoutGroup` los acomoda en una
/// cuadrícula de 3 columnas que se va llenando sola a medida que
/// desbloqueás más tipos, sin huecos.
/// </summary>
public class ArrowTypeHud : MonoBehaviour
{
    [Header("Referencias (se autocompletan solas si las dejás en None)")]
    [SerializeField] private PlayerAttack playerAttack;

    [Header("Dónde cuelga — mismo 'Player HUD' que usa TopHud, debajo suyo")]
    [SerializeField] private string hudParentName = "Player HUD";
    [SerializeField] private Vector2 anchoredPosition = new Vector2(10f, -200f);

    [Header("Tamaños")]
    [Tooltip("Cuántas filas se ven de una. Pasadas esas, el panel se queda de ese alto y las demás se alcanzan con la barra de desplazamiento. Tres: con la lista completa de flechas el panel llegaba casi al minimapa.")]
    [SerializeField] private int maxVisibleRows = 3;
    [SerializeField] private int iconSize = 22;
    [SerializeField] private int cellSize = 38;
    [SerializeField] private float cellSpacing = 5f;
    [SerializeField] private int columns = 3;

    [Header("Colores")]
    [SerializeField] private Color panelBackgroundColor = new Color(0.05f, 0.05f, 0.08f, 0.55f);
    [SerializeField] private Color buttonBackgroundColor = new Color(0.12f, 0.12f, 0.17f, 0.95f);
    [SerializeField] private Color borderColor = new Color(1f, 1f, 1f, 0.15f);
    [SerializeField] private Color selectedBorderColor = new Color(1f, 0.85f, 0.2f, 1f);
    [SerializeField] private Color textColor = Color.white;

    private struct Entry
    {
        public ArrowType type;
        public Sprite icon;
    }

    private struct ButtonRefs
    {
        public GameObject root;
        public Button button;
        public Image border;
        public Text ammoText;
    }

    private Entry[] entries;
    private ButtonRefs[] buttons;
    private Transform gridRoot;

    // ------------------------------------------------ el senialado del tutorial

    /// <summary>Cuanto dura el senialado, y como late.
    ///
    /// Dos latidos por segundo: mas lento no se lee como "mirame aca" y mas
    /// rapido se vuelve un parpadeo molesto que compite con el texto que el
    /// jugador esta tratando de leer.</summary>
    private const float HighlightPulsesPerSecond = 2f;

    /// <summary>Cuanto crece el boton en el pico del latido. Poco a proposito:
    /// la tira de flechas es una fila apretada, y un boton que se infla mucho
    /// se encima con sus vecinos.</summary>
    private const float HighlightScalePunch = 0.22f;

    private static ArrowTypeHud instance;

    private ArrowType highlightedType;
    private float highlightRemaining;
    private Vector3 highlightBaseScale = Vector3.one;
    private RectTransform highlightTarget;

    /// <summary>Hace que un tipo de flecha se quede latiendo en el HUD un rato,
    /// y de paso lo deja equipado.
    ///
    /// EXISTE PARA EL TUTORIAL, y resuelve un problema concreto: el gato
    /// explica las Flechas de Luz con palabras mientras el jugador mira el
    /// cuadro de dialogo, abajo en la pantalla. La tira donde se eligen las
    /// flechas esta en otro lado y no pasa nada ahi, asi que la explicacion y
    /// la cosa explicada nunca se tocan — el jugador termina de leer sabiendo
    /// QUE hacen las flechas de luz pero sin haber mirado nunca DONDE se
    /// eligen.
    ///
    /// Se hacen las dos cosas juntas a proposito. Equiparla sola seria un
    /// cambio silencioso que el jugador no registra; latir sin equipar lo
    /// obligaria a ir a buscarla despues. Juntas, el boton se enciende, se
    /// marca solo, y queda listo para disparar.</summary>
    public static void HighlightType(ArrowType type, float seconds)
    {
        if (instance == null) return;

        instance.BeginHighlight(type, seconds);
    }

    public static void ClearTypeHighlight()
    {
        if (instance != null) instance.ClearHighlight();
    }

    private void BeginHighlight(ArrowType type, float seconds)
    {
        if (buttons == null || entries == null) return;

        // Si estuviera en curso sobre otro boton, se le devuelve su tamanio
        // antes de cambiar de objetivo.
        ClearHighlight();

        int index = -1;
        for (int i = 0; i < entries.Length; i++)
        {
            if (entries[i].type != type) continue;
            index = i;
            break;
        }

        if (index < 0 || buttons[index].root == null) return;

        highlightTarget = buttons[index].root.GetComponent<RectTransform>();
        if (highlightTarget == null) return;

        highlightedType = type;
        highlightBaseScale = highlightTarget.localScale;
        highlightRemaining = Mathf.Max(0f, seconds);

        if (playerAttack != null) playerAttack.SelectArrowType((int)type);
    }

    private void ClearHighlight()
    {
        if (highlightTarget != null) highlightTarget.localScale = highlightBaseScale;

        highlightTarget = null;
        highlightRemaining = 0f;
    }

    /// <summary>El latido en si. TIEMPO SIN ESCALAR: el cuadro de dialogo que
    /// dispara esto pone `Time.timeScale` en 0, asi que con tiempo normal el
    /// boton se quedaria congelado a mitad del latido — justo mientras el
    /// jugador lee la explicacion, que es el unico momento en que esto tiene
    /// que estar vivo.</summary>
    private void UpdateHighlight()
    {
        if (highlightTarget == null) return;

        highlightRemaining -= Time.unscaledDeltaTime;

        if (highlightRemaining <= 0f)
        {
            ClearHighlight();
            return;
        }

        float wave = Mathf.Sin(Time.unscaledTime * HighlightPulsesPerSecond * Mathf.PI * 2f) * 0.5f + 0.5f;

        highlightTarget.localScale = highlightBaseScale * (1f + HighlightScalePunch * wave);

        // El borde va de su color normal al dorado de "seleccionada" y vuelve.
        // Se reusa ese color y no uno nuevo porque es el que el jugador va a
        // asociar con "esta es la que tengo puesta" el resto de la partida:
        // aprender el color aca le sirve despues.
        int index = IndexOf(highlightedType);
        if (index >= 0 && buttons[index].border != null)
        {
            buttons[index].border.color = Color.Lerp(borderColor, selectedBorderColor, wave);
        }
    }

    private int IndexOf(ArrowType type)
    {
        if (entries == null) return -1;

        for (int i = 0; i < entries.Length; i++)
        {
            if (entries[i].type == type) return i;
        }

        return -1;
    }

    private void Awake()
    {
        instance = this;

        if (playerAttack == null) playerAttack = FindObjectOfType<PlayerAttack>();
        if (playerAttack == null) return;

        Transform parent = FindHudParent();
        if (parent == null) return;

        HideOldRows();
        FitViewport();
        BuildEntries();
        BuildUI(parent);
    }

    private void Update()
    {
        // Inmovilizado por el fuego morado no se cambia de flecha (ver
        // `PurpleFreeze`).
        PurpleFreeze.Apply(hudRoot);

        UpdateScrollbarFade();

        RefreshAll();

        // DESPUES de `RefreshAll` y no antes: ese metodo repinta el borde de
        // todos los botones en cada cuadro, asi que puesto arriba el latido se
        // perderia entero sin dejar rastro de por que.
        UpdateHighlight();
    }

    private Transform FindHudParent()
    {
        GameObject parentObj = GameObject.Find(hudParentName);
        if (parentObj != null) return parentObj.transform;

        GameObject canvasObj = GameObject.Find("Canvas");
        return canvasObj != null ? canvasObj.transform : null;
    }

    /// <summary>No destruye nada — solo apaga las filas/highlights viejos de
    /// `PlayerAttack` por nombre, igual que `TopHud.HideOldHud`.</summary>
    private void HideOldRows()
    {
        string[] oldNames =
        {
            "NormalArrow", "FireArrow", "PoisonArrow", "ExplosiveArrow", "ThunderboltArrow",
            "IceBoltArrow (1)", "PerforanteBoltArrow", "WindBoltArrow", "VorticeBoltArrow",
            "NormalSelectedHighlight", "FireSelectedHighlight", "PoisonSelectedHighlight",
            "ExplosiveSelectedHighlight", "ThunderboltSelectedHighlight", "IceSelectedHighlight",
            "PerforanteSelectedHighlight", "WindSelectedHighlight", "VorticeSelectedHighlight",
        };

        foreach (string objName in oldNames)
        {
            GameObject obj = GameObject.Find(objName);
            if (obj != null) obj.SetActive(false);
        }
    }

    private void BuildEntries()
    {
        ArrowType[] order = PlayerAmmo.GetArrowOrder();
        entries = new Entry[order.Length];
        for (int i = 0; i < order.Length; i++)
            entries[i] = new Entry { type = order[i], icon = ArrowSelectorIconFactory.Get(order[i]) };
    }

    /// <summary>Icono de la ficha de flechas del códice.</summary>
    public static Sprite IconForType(ArrowType type, int size)
    {
        Color color = ArrowTypeColors.Of(type);
        switch (type)
        {
            case ArrowType.Fuego: return QuickShopIconFactory.Flame(size, color);
            case ArrowType.Veneno: return QuickShopIconFactory.Droplet(size, color);
            case ArrowType.Explosiva: return QuickShopIconFactory.Bomb(size, color);
            case ArrowType.Rayo: return QuickShopIconFactory.Bolt(size, color);
            case ArrowType.Hielo: return QuickShopIconFactory.Snowflake(size, color);
            case ArrowType.Perforante: return QuickShopIconFactory.Spearhead(size, color);
            case ArrowType.Viento: return QuickShopIconFactory.Spiral(size, color, 2);
            case ArrowType.Vortice: return QuickShopIconFactory.Spiral(size, color, 3);
            case ArrowType.Luz: return QuickShopIconFactory.Star(size, color);
            case ArrowType.Telarana: return QuickShopIconFactory.Spiral(size, color, 4);
            case ArrowType.Espejismo: return ArrowSelectorIconFactory.Get(type);
            default: return QuickShopIconFactory.ArrowUp(size, color);
        }
    }

    public static bool IsUnlockedType(ArrowType type)
    {
        return IsUnlocked(type);
    }

    /// <summary>Reordena las mismas fichas vivas del HUD al cambiar el orden
    /// canónico desde el códice; no reconstruye munición ni cambia la equipada.</summary>
    public static void ApplySavedOrder()
    {
        if (instance != null) instance.ApplyCurrentOrder();
    }

    private void ApplyCurrentOrder()
    {
        if (entries == null || buttons == null || gridRoot == null) return;

        ArrowType[] order = PlayerAmmo.GetArrowOrder();
        if (order.Length != entries.Length) return;

        Entry[] reorderedEntries = new Entry[order.Length];
        ButtonRefs[] reorderedButtons = new ButtonRefs[order.Length];
        for (int i = 0; i < order.Length; i++)
        {
            int oldIndex = -1;
            for (int j = 0; j < entries.Length; j++)
            {
                if (entries[j].type == order[i]) { oldIndex = j; break; }
            }
            if (oldIndex < 0) return;

            reorderedEntries[i] = entries[oldIndex];
            reorderedButtons[i] = buttons[oldIndex];
        }

        ClearHighlight();
        entries = reorderedEntries;
        buttons = reorderedButtons;
        for (int i = 0; i < buttons.Length; i++)
            if (buttons[i].root != null) buttons[i].root.transform.SetSiblingIndex(i);

        RefreshAll();
    }

    /// <summary>El panel entero, para poder apagarlo de una (ver
    /// `PurpleFreeze`).</summary>
    private GameObject hudRoot;

    /// <summary>La ventanilla por la que se ven las filas, y el panel que
    /// scrollea adentro. Con pocas filas la ventanilla mide lo mismo que el
    /// panel y no se nota que existe.</summary>
    private RectTransform viewport;
    private RectTransform panelRect;
    private Scrollbar scrollbar;
    private CanvasGroup scrollbarFade;

    /// <summary>Cuanto se ve la barra cuando nadie la mira, y a que distancia
    /// del puntero se enciende.
    ///
    /// La distancia se mide en puntos de interfaz y es generosa a proposito:
    /// apuntar a una barra de seis puntos de ancho es incomodo, asi que se
    /// enciende bastante antes de que el puntero la toque.</summary>
    private const float IdleScrollbarAlpha = 0.35f;
    private const float NearScrollbarDistance = 48f;

    /// <summary>Alto de una fila con su separación. El alto del panel sale de
    /// acá y del relleno del grid, que es lo que hace que esta cuenta no se
    /// despegue del dibujo real.</summary>
    private float RowHeight => cellSize + cellSpacing;

    private const float GridPadding = 12f;

    /// <summary>Hasta dónde baja el selector, en coordenadas del HUD (negativo
    /// hacia abajo, como todo lo que cuelga de arriba a la izquierda).
    ///
    /// Lo pregunta la miniatura de la radio, que se acomoda justo debajo (ver
    /// `WalkieTalkieMini`). Se expone el BORDE y no el alto: el que se
    /// acomoda debajo no tiene por qué saber dónde empieza este panel.</summary>
    internal static float BottomEdgeY { get; private set; }

    /// <summary>Si existe en pantalla. Sin esto, la miniatura no sabría
    /// distinguir "el selector todavía no se armó" de "el selector está
    /// arriba del todo".</summary>
    internal static bool HasPanel { get; private set; }

    private void BuildUI(Transform parent)
    {
        // ====================== LA VENTANILLA Y EL PANEL ======================
        //
        // Pedido: "hay que poner scrollbar visible cuando el container de
        // flechas supere las 3 filas de altura, debe lockearse la altura a 3
        // filas máximo y dejar scrollbar para scrollear hacia las demás".
        //
        // El panel con el grid sigue creciendo todo lo que quiera —su
        // `ContentSizeFitter` es el que sabe cuántas filas hay—, y lo que se
        // le pone es una ventanilla que lo recorta. Limitar el panel en vez de
        // recortarlo habría peleado con el fitter: uno estirando y el otro
        // achicando, cada cuadro.
        GameObject viewportRoot = CreateUIObject("ArrowTypeHudViewport", parent);
        viewport = viewportRoot.GetComponent<RectTransform>();
        viewport.anchorMin = new Vector2(0f, 1f);
        viewport.anchorMax = new Vector2(0f, 1f);
        viewport.pivot = new Vector2(0f, 1f);
        viewport.anchoredPosition = anchoredPosition;

        // EL FONDO VA EN LA VENTANILLA y no en el panel: es el recuadro que
        // el jugador ve, y tiene que medir lo que se ve, no lo que hay.
        Image background = viewportRoot.AddComponent<Image>();
        background.color = panelBackgroundColor;

        viewportRoot.AddComponent<RectMask2D>();

        GameObject panelRoot = CreateUIObject("ArrowTypeHud", viewportRoot.transform);
        hudRoot = viewportRoot;
        panelRect = panelRoot.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = Vector2.zero;

        ScrollRect scroll = viewportRoot.AddComponent<ScrollRect>();
        scroll.content = panelRect;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 25f;

        scrollbar = ShopRowListBuilder.BuildScrollbar(viewport);
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

        // ====================== LA BARRA SE APARTA HASTA QUE LA BUSCAN ======================
        //
        // Pedido: "semitransparente y que se vuelva visible al detectar el
        // mouse cerca, porque va a tapar las 3 habilidades hud de la derecha".
        //
        // `ScrollbarVisibility.Permanent` y no `AutoHide`: el auto de Unity la
        // esconde segun quepa o no el contenido, que es una decision que acá
        // ya se toma a mano (ver `FitViewport`). Lo que se le agrega encima es
        // la transparencia, que es cosa aparte: la barra EXISTE —se puede
        // arrastrar— pero no compite por la mirada mientras nadie la busque.
        scrollbarFade = scrollbar.gameObject.AddComponent<CanvasGroup>();
        scrollbarFade.alpha = IdleScrollbarAlpha;

        GridLayoutGroup grid = panelRoot.AddComponent<GridLayoutGroup>();
        grid.padding = new RectOffset(6, 6, 6, 6);
        grid.cellSize = new Vector2(cellSize, cellSize);
        grid.spacing = new Vector2(cellSpacing, cellSpacing);
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment = TextAnchor.UpperLeft;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;

        ContentSizeFitter fitter = panelRoot.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        buttons = new ButtonRefs[entries.Length];
        for (int i = 0; i < entries.Length; i++)
        {
            buttons[i] = BuildButton(panelRoot.transform, i);
        }

        FitViewport();
    }

    /// <summary>Le da a la ventanilla el alto que corresponde y prende la
    /// barra solo si hace falta.
    ///
    /// Se llama cada vez que cambia qué filas se ven (ver `HideOldRows`), que
    /// es cuando el panel cambia de alto — no cada cuadro: el `ContentSizeFitter`
    /// ya hace su trabajo solo y preguntarle sesenta veces por segundo sería
    /// recalcular un layout para no cambiar nada.</summary>
    /// <summary>Enciende la barra cuando el puntero se le acerca.
    ///
    /// EN TACTIL SE QUEDA ENCENDIDA: no hay puntero que detectar, y una barra
    /// al 35% que ademas hay que adivinar donde esta no se puede arrastrar.</summary>
    private void UpdateScrollbarFade()
    {
        if (scrollbarFade == null || scrollbar == null) return;
        if (!scrollbar.gameObject.activeInHierarchy) return;

        if (InputMode.IsTouch)
        {
            if (scrollbarFade.alpha < 1f) scrollbarFade.alpha = 1f;
            return;
        }

        RectTransform bar = scrollbar.transform as RectTransform;
        if (bar == null) return;

        Canvas canvas = bar.GetComponentInParent<Canvas>();
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;

        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            bar, Input.mousePosition, camera, out local)) return;

        // Distancia del puntero al rectangulo de la barra, cero si esta
        // adentro: asi "cerca" significa lo mismo por los cuatro lados.
        Rect rect = bar.rect;
        float dx = Mathf.Max(rect.xMin - local.x, 0f, local.x - rect.xMax);
        float dy = Mathf.Max(rect.yMin - local.y, 0f, local.y - rect.yMax);
        float distance = Mathf.Sqrt(dx * dx + dy * dy);

        float wanted = distance <= NearScrollbarDistance ? 1f : IdleScrollbarAlpha;
        scrollbarFade.alpha = Mathf.MoveTowards(scrollbarFade.alpha, wanted,
            6f * Time.unscaledDeltaTime);
    }

    private void FitViewport()
    {
        if (viewport == null || panelRect == null) return;

        LayoutRebuilder.ForceRebuildLayoutImmediate(panelRect);

        // ====================== TANTAS COLUMNAS COMO FLECHAS HAYA ======================
        //
        // Pedido: "el scroll y el tamaño completo de 3x3 solo debe crearse
        // conforme se van llenando los tipos de flechas".
        //
        // El `GridLayoutGroup` con tres columnas fijas reserva SIEMPRE el
        // ancho de las tres, tenga un hijo o nueve: su ancho preferido es el
        // de la restriccion, no el de lo que hay. Por eso el recuadro salia
        // de 3x3 desde la primera flecha, con dos huecos vacios al lado.
        //
        // Bajando la restriccion a lo que hay, el recuadro crece de a una
        // celda hasta llegar a tres y recien ahi empieza a hacer filas.
        int visibleButtons = 0;
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i].root != null && buttons[i].root.activeSelf) visibleButtons++;
        }

        GridLayoutGroup grid = panelRect.GetComponent<GridLayoutGroup>();
        if (grid != null)
        {
            int wanted = Mathf.Clamp(visibleButtons, 1, columns);
            if (grid.constraintCount != wanted)
            {
                grid.constraintCount = wanted;
                LayoutRebuilder.ForceRebuildLayoutImmediate(panelRect);
            }
        }

        float content = panelRect.rect.height;
        float cap = GridPadding + maxVisibleRows * cellSize
            + Mathf.Max(0, maxVisibleRows - 1) * cellSpacing;
        float visible = Mathf.Min(content, cap);

        viewport.sizeDelta = new Vector2(panelRect.rect.width, visible);

        bool needsBar = content > visible + 0.5f;
        if (scrollbar != null && scrollbar.gameObject.activeSelf != needsBar)
            scrollbar.gameObject.SetActive(needsBar);

        // Y lo que la miniatura de la radio necesita para acomodarse debajo.
        BottomEdgeY = viewport.anchoredPosition.y - visible;
        HasPanel = true;
    }

    private ButtonRefs BuildButton(Transform parent, int index)
    {
        Entry entry = entries[index];

        GameObject buttonObj = CreateUIObject($"ArrowType_{entry.type}", parent);
        Image border = buttonObj.AddComponent<Image>();
        border.color = borderColor;

        Button button = buttonObj.AddComponent<Button>();
        button.targetGraphic = border;
        int typeIndex = (int)entry.type;
        button.onClick.AddListener(() =>
        {
            if (playerAttack != null) playerAttack.SelectArrowType(typeIndex);
        });

        GameObject bgObj = CreateUIObject("Background", buttonObj.transform);
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = new Vector2(2f, 2f);
        bgRect.offsetMax = new Vector2(-2f, -2f);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = buttonBackgroundColor;
        bgImg.raycastTarget = false;

        GameObject iconObj = CreateUIObject("Icon", buttonObj.transform);
        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 1f);
        iconRect.anchorMax = new Vector2(0.5f, 1f);
        iconRect.pivot = new Vector2(0.5f, 1f);
        iconRect.anchoredPosition = new Vector2(0f, -4f);
        iconRect.sizeDelta = new Vector2(iconSize, iconSize);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = entry.icon;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        GameObject textObj = CreateUIObject("Ammo", buttonObj.transform);
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 0f);
        textRect.anchorMax = new Vector2(1f, 0f);
        textRect.pivot = new Vector2(0.5f, 0f);
        textRect.anchoredPosition = new Vector2(0f, 2f);
        textRect.sizeDelta = new Vector2(0f, 14f);
        Text text = textObj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = 10;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = textColor;
        text.raycastTarget = false;

        return new ButtonRefs { root = buttonObj, button = button, border = border, ammoText = text };
    }

    private GameObject CreateUIObject(string objName, Transform parent)
    {
        GameObject obj = new GameObject(objName, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private void RefreshAll()
    {
        if (buttons == null || playerAttack == null) return;

        bool anySpecialUnlocked = PlayerProgress.FireArrowUnlocked || PlayerProgress.PoisonArrowUnlocked
            || PlayerProgress.ExplosiveArrowUnlocked || PlayerProgress.LightningArrowUnlocked || PlayerProgress.IceArrowUnlocked
            || PlayerProgress.PiercingArrowUnlocked || PlayerProgress.WindArrowUnlocked || PlayerProgress.VortexArrowUnlocked
            // FALTABA LA DE LUZ, y eso escondia el boton de las flechas
            // NORMALES: este booleano decide si la fila de "Normal" se muestra,
            // asi que al conseguir Luz como primera especial el jugador quedaba
            // sin forma de volver a sus flechas de siempre.
            || PlayerProgress.LightArrowUnlocked || PlayerProgress.WebArrowUnlocked
            || PlayerProgress.MirageArrowUnlocked;

        ArrowType equipped = playerAttack.EquippedType;

        for (int i = 0; i < entries.Length; i++)
        {
            ArrowType type = entries[i].type;
            bool visible = type == ArrowType.Normal ? anySpecialUnlocked : IsUnlocked(type);

            if (buttons[i].root.activeSelf != visible) buttons[i].root.SetActive(visible);
            if (!visible) continue;

            buttons[i].border.color = type == equipped ? selectedBorderColor : borderColor;
            buttons[i].ammoText.text = FormatAmmo(type);
            if (buttons[i].button != null)
                buttons[i].button.interactable = playerAttack.AmmoOf(type) > 0;
        }
    }

    private string FormatAmmo(ArrowType type)
    {
        if (type == ArrowType.Normal)
        {
            int current = PlayerAmmo.CurrentAmmo;
            int max = playerAttack.MaxAmmo;
            return $"{current}/{max}";
        }

        return GetAmmoForType(type).ToString();
    }

    private static bool IsUnlocked(ArrowType type)
    {
        switch (type)
        {
            case ArrowType.Fuego: return PlayerProgress.FireArrowUnlocked;
            case ArrowType.Veneno: return PlayerProgress.PoisonArrowUnlocked;
            case ArrowType.Explosiva: return PlayerProgress.ExplosiveArrowUnlocked;
            case ArrowType.Rayo: return PlayerProgress.LightningArrowUnlocked;
            case ArrowType.Hielo: return PlayerProgress.IceArrowUnlocked;
            case ArrowType.Perforante: return PlayerProgress.PiercingArrowUnlocked;
            case ArrowType.Viento: return PlayerProgress.WindArrowUnlocked;
            case ArrowType.Vortice: return PlayerProgress.VortexArrowUnlocked;
            case ArrowType.Luz: return PlayerProgress.LightArrowUnlocked;
            case ArrowType.Telarana: return PlayerProgress.WebArrowUnlocked;
            case ArrowType.Espejismo: return PlayerProgress.MirageArrowUnlocked;
            default: return true;
        }
    }

    private static int GetAmmoForType(ArrowType type)
    {
        switch (type)
        {
            case ArrowType.Fuego: return PlayerAmmo.FireAmmo;
            case ArrowType.Veneno: return PlayerAmmo.PoisonAmmo;
            case ArrowType.Explosiva: return PlayerAmmo.ExplosiveAmmo;
            case ArrowType.Rayo: return PlayerAmmo.LightningAmmo;
            case ArrowType.Hielo: return PlayerAmmo.IceAmmo;
            case ArrowType.Perforante: return PlayerAmmo.PiercingAmmo;
            case ArrowType.Viento: return PlayerAmmo.WindAmmo;
            case ArrowType.Vortice: return PlayerAmmo.VortexAmmo;
            case ArrowType.Luz: return PlayerAmmo.LightAmmo;
            case ArrowType.Telarana: return PlayerAmmo.WebAmmo;
            case ArrowType.Espejismo: return PlayerAmmo.MirageAmmo;
            default: return PlayerAmmo.CurrentAmmo;
        }
    }
}
