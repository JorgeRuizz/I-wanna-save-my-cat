using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Barra de compra rápida, siempre visible mientras se juega (sin tener que
/// pausar y abrir la Tienda grande) — a pedido del usuario. Muestra las
/// monedas actuales y, por cada mejora de stats y mejora especial comprable,
/// un botón con ícono y precio. Las mejoras especiales van debajo de los stats
/// y muestran el nivel siguiente. El nombre aparece flotando arriba al pasar
/// el mouse, y la compra especial confirma el resultado con un mensaje breve.
///
/// Un botón se ve "apagado" (borde tenue, sin poder clickearse) hasta que
/// al jugador le alcanzan las monedas — ahí cambia a un borde dorado
/// llamativo y se vuelve clickeable. Esto es DISTINTO al panel grande de
/// `Shop` (ahí los botones siempre se pueden clickear, y si no alcanza
/// rechaza con un sacudido de cámara) — a propósito, el usuario pidió
/// explícitamente este comportamiento distinto para la barra rápida.
///
/// Se arma 100% por código en `Awake()` (mismo patrón que
/// `LevelTimerDisplay`/`LevelExitDoor.ShowResultsPanel`) — no hace falta
/// nada en el Editor ni un Prefab propio; `Shop.Start()` agrega este
/// componente solo si no existe. Los íconos son placeholders generados por
/// `QuickShopIconFactory` — se pueden reemplazar por sprites reales
/// llenando el array `customIcons` en el Inspector (tiene prioridad).
/// </summary>
public class QuickShopBar : MonoBehaviour
{
    [Header("Referencias (se autocompletan solas si las dejás en None)")]
    [SerializeField] private Shop shop;
    [SerializeField] private Canvas canvas;

    [Header("Íconos reales opcionales — mismo orden que QuickUpgradeType (PlayerHp, EnergyCenterHp, MaxAmmo, MoveSpeed, Damage, ChargeSpeed, MeleeDamage, MeleeRange, MeleeSpeed, Luck, CritChance). Dejá en None los que quieras que sigan usando el ícono generado por código.")]
    [SerializeField] private Sprite[] customIcons = new Sprite[EntryCount];

    [Header("Tamaños — la fila de stats conserva sus 11 mejoras; las especiales se acomodan debajo")]
    [SerializeField] private int iconSize = 28;
    [SerializeField] private int buttonWidth = 46;
    [SerializeField] private int buttonHeight = 54;
    [SerializeField] private float buttonSpacing = 4f;
    [SerializeField] private Vector2 anchoredPosition = new Vector2(0f, 14f);

    [Header("Revelado del nombre")]
    [SerializeField] private float clickRevealDuration = 2.5f;

    [Header("Colores")]
    [SerializeField] private Color panelBackgroundColor = new Color(0.05f, 0.05f, 0.08f, 0.55f);
    [SerializeField] private Color buttonBackgroundColor = new Color(0.12f, 0.12f, 0.17f, 0.95f);
    [SerializeField] private Color lockedBorderColor = new Color(1f, 1f, 1f, 0.18f);
    [SerializeField] private Color affordableBorderColor = new Color(1f, 0.82f, 0.15f, 1f);
    [SerializeField] private Color maxedBorderColor = new Color(0.4f, 0.78f, 1f, 0.95f);
    [SerializeField] private Color costTextColor = Color.white;
    [SerializeField] private Color nameLabelColor = Color.white;
    [SerializeField] private Color coinColor = new Color(1f, 0.85f, 0.2f);

    private const int EntryCount = 11;

    private struct Entry
    {
        public Shop.QuickUpgradeType type;
        public string label;
        public Sprite icon;
    }

    private struct ButtonRefs
    {
        public GameObject root;
        public Button button;
        public Image border;
        public Text costText;

    }

    private struct SpecialButtonRefs
    {
        public GameObject root;
        public Button button;
        public Image border;
        public Text costText;
        public Text levelText;
        public RectTransform rect;
    }

    private Entry[] entries;
    private ButtonRefs[] buttons;
    private List<ShopRowData> specialRows;
    private SpecialButtonRefs[] specialButtons;
    private GameObject moreButtonRoot;
    private RectTransform moreButtonRect;
    private GameObject panelRoot;
    private GameObject specialRowRoot;
    private GridLayoutGroup specialGrid;
    private Text coinText;

    private Image balanceCoin;
    private QuickShopCoinStream coinStream;
    private PendingUpgrade pendingUpgrade;
    private int displayedCoins = -1;

    private sealed class PendingUpgrade
    {
        public ShopRowData row;
        public int level;
        public int cost;

        /// <summary>En cuantos viajes se paga y cuanto lleva cada uno. El
        /// vuelo se cuenta en PAQUETES y el saldo en MONEDAS, asi que hacen
        /// falta los dos numeros para pasar de uno a otro (ver `CoinsFor`).</summary>
        public int packets;
        public int coinsPerPacket;
        public Health player;
        public HitFeedback feedback;
        public Camera camera;
    }

    private int hoveredIndex = -1;
    private int hoveredSpecialIndex = -1;
    private string clickRevealText;
    private RectTransform clickRevealTarget;
    private bool clickRevealForce;
    private float clickRevealTimer;
    private float specialRefreshTimer;

    private void Awake()
    {
        if (shop == null) shop = GetComponent<Shop>();
        if (shop == null) shop = FindObjectOfType<Shop>();

        if (canvas == null)
        {
            GameObject canvasObj = GameObject.Find("Canvas");
            if (canvasObj != null) canvas = canvasObj.GetComponent<Canvas>();
        }

        if (canvas == null || shop == null) return;

        BuildEntries();
        specialRows = BuildSpecialRows();
        BuildUI();
        RefreshAll();

        Currency.OnChanged.AddListener(OnCurrencyChanged);
    }

    private void OnDisable()
    {
        CancelPendingUpgrade();
    }

    private void OnDestroy()
    {
        Currency.OnChanged.RemoveListener(OnCurrencyChanged);
    }

    private void OnCurrencyChanged(int amount)
    {
        if (pendingUpgrade != null && !Currency.HasReservation(pendingUpgrade))
            CancelPendingUpgrade();

        RefreshAll();
    }

    /// <summary>Lo que se puede comprar en el segundo renglón.
    ///
    /// ====================== SOLO LO QUE YA ES TUYO ======================
    ///
    /// Pedido: "no deben salir habilidades en esta tienda si aún no las tengo
    /// desbloqueadas (...) solo debo poder comprar mejoras de habilidades que
    /// ya tengo, si no las tengo no tiene caso y es dinero perdido".
    ///
    /// Las MEJORAS de habilidad ya lo cumplían: cada fila de
    /// `Shop.GetAbilityShopRows` viene con su `isLocked` y
    /// `IsSpecialUpgradeAffordable` la descarta si el jugador no tiene la
    /// habilidad. Las trampas también, porque son objetos que se compran y se
    /// ponen, no mejoras de nada.
    ///
    /// EL AGUJERO ERAN LAS DEL CENTRO, y acá se tapa. Este método les pegaba
    /// un "Centro · " adelante y las metía en la fila: diez desbloqueos de
    /// habilidades que el Centro NO tiene, con su insignia de nivel 1, que es
    /// exactamente lo que se ve como "mejoras de habilidades que ni siquiera
    /// tengo". Y encima las agregaba SIEMPRE: `FindNearestForQuickShop`
    /// devuelve el Centro más cercano del piso, sin límite de distancia, así
    /// que salían aunque el jugador estuviera en la otra punta.
    ///
    /// No se pierde nada: el Centro tiene su propio panel de tienda, con su
    /// botón de proximidad, que es donde esas compras se entienden —ahí se ve
    /// de qué Centro se está hablando.</summary>
    private List<ShopRowData> BuildSpecialRows()
    {
        List<ShopRowData> rows = shop.GetAbilityShopRows();
        rows.AddRange(shop.GetQuickTrapShopRows());

        return rows;
    }

    private void BuildEntries()
    {
        Sprite[] icons = BuildDefaultIcons();

        entries = new Entry[EntryCount]
        {
            new Entry { type = Shop.QuickUpgradeType.PlayerHp, label = "Vida", icon = PickIcon(0, icons[0]) },
            new Entry { type = Shop.QuickUpgradeType.EnergyCenterHp, label = "Vida Centros", icon = PickIcon(1, icons[1]) },
            new Entry { type = Shop.QuickUpgradeType.MaxAmmo, label = "Capacidad de Flechas", icon = PickIcon(2, icons[2]) },
            new Entry { type = Shop.QuickUpgradeType.MoveSpeed, label = "Velocidad de Movimiento", icon = PickIcon(3, icons[3]) },
            new Entry { type = Shop.QuickUpgradeType.Damage, label = "Daño de Disparo", icon = PickIcon(4, icons[4]) },
            new Entry { type = Shop.QuickUpgradeType.ChargeSpeed, label = "Velocidad de Carga", icon = PickIcon(5, icons[5]) },
            new Entry { type = Shop.QuickUpgradeType.MeleeDamage, label = "Daño de Daga", icon = PickIcon(6, icons[6]) },
            new Entry { type = Shop.QuickUpgradeType.MeleeRange, label = "Alcance de Daga", icon = PickIcon(7, icons[7]) },
            new Entry { type = Shop.QuickUpgradeType.MeleeSpeed, label = "Velocidad de Daga", icon = PickIcon(8, icons[8]) },
            new Entry { type = Shop.QuickUpgradeType.Luck, label = "Suerte", icon = PickIcon(9, icons[9]) },
            new Entry { type = Shop.QuickUpgradeType.CritChance, label = "Probabilidad Crítica", icon = PickIcon(10, icons[10]) },
        };
    }

    private Sprite PickIcon(int index, Sprite generated)
    {
        if (customIcons != null && index < customIcons.Length && customIcons[index] != null) return customIcons[index];
        return generated;
    }

    /// <summary>Los once iconos del renglon de stats.
    ///
    /// EL TAMANIO YA NO SE PIDE, y es a proposito. Antes cada icono se
    /// generaba del tamanio exacto del boton (`iconSize`), asi que la tienda
    /// grande y esta barra construian dos texturas distintas del mismo
    /// dibujo. Los de `ShopStatIconFactory` son pixel art de 24: se dibujan
    /// una vez y los agranda la UI, que es lo que corresponde — y de paso
    /// estos botones y las filas de la Tienda muestran EXACTAMENTE la misma
    /// imagen en vez de dos versiones parecidas.
    ///
    /// El tercero es el carcaj y no una flecha porque lo que se mejora aca es
    /// la CAPACIDAD; la flecha suelta es el boton de comprar munición, que
    /// solo existe en la Tienda grande.</summary>
    private Sprite[] BuildDefaultIcons()
    {
        return new Sprite[EntryCount]
        {
            ShopStatIconFactory.Heart,
            ShopStatIconFactory.CenterHeart,
            ShopStatIconFactory.Quiver,
            ShopStatIconFactory.WingedBoot,
            ShopStatIconFactory.Broadhead,
            ShopStatIconFactory.Hourglass,
            ShopStatIconFactory.Dagger,
            ShopStatIconFactory.DaggerReach,
            ShopStatIconFactory.DaggerSpeed,
            ShopStatIconFactory.Clover,
            ShopStatIconFactory.CritStar,
        };
    }

    private void BuildUI()
    {
        panelRoot = CreateUIObject("QuickShopBar", canvas.transform);
        RectTransform panelRect = panelRoot.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0f);
        panelRect.anchorMax = new Vector2(0.5f, 0f);
        panelRect.pivot = new Vector2(0.5f, 0f);
        // ====================== LA QUE EL PEDIDO NOMBRA ======================
        //
        // "El hud de tienda de habilidades queda casi a la orilla derecha
        // pegado, mientras que a la izquierda si tiene mas margen". Esta tira
        // va centrada abajo, asi que correrla a la derecha es exactamente eso:
        // se pega a la derecha y le queda mas aire a la izquierda.
        //
        // Y CON TOPE: la tira crece con los botones desbloqueados hasta ocupar
        // casi todo el ancho, asi que el corrimiento se recorta a lo que
        // quede libre (ver `HudLean.CenteredFit`). Se vuelve a medir en
        // `PlaceBar` porque el ancho cambia cada vez que se desbloquea algo.
        barRect = panelRect;
        PlaceBar();

        Image background = panelRoot.AddComponent<Image>();
        background.color = panelBackgroundColor;

        VerticalLayoutGroup layout = panelRoot.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 3f;
        layout.padding = new RectOffset(6, 6, 5, 5);
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = panelRoot.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject statsRow = CreateUIObject("StatUpgradesRow", panelRoot.transform);
        HorizontalLayoutGroup statsLayout = statsRow.AddComponent<HorizontalLayoutGroup>();
        statsLayout.spacing = buttonSpacing;
        statsLayout.childAlignment = TextAnchor.MiddleCenter;
        statsLayout.childControlWidth = true;
        statsLayout.childControlHeight = true;
        statsLayout.childForceExpandWidth = false;
        statsLayout.childForceExpandHeight = false;
        ContentSizeFitter statsFitter = statsRow.AddComponent<ContentSizeFitter>();
        statsFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        statsFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Se reserva el array antes de construir botones para que Update no
        // pueda recorrer una estructura incompleta si una creación falla.
        buttons = new ButtonRefs[entries.Length];

        BuildCoinDisplay(statsRow.transform);

        for (int i = 0; i < entries.Length; i++)
        {
            buttons[i] = BuildButton(statsRow.transform, i);
        }

        specialRowRoot = CreateUIObject("AffordableSpecialUpgrades", panelRoot.transform);
        specialGrid = specialRowRoot.AddComponent<GridLayoutGroup>();
        specialGrid.cellSize = new Vector2(buttonWidth, buttonHeight);
        specialGrid.spacing = new Vector2(buttonSpacing, buttonSpacing);
        specialGrid.padding = new RectOffset(0, 0, 0, 0);
        specialGrid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        specialGrid.startAxis = GridLayoutGroup.Axis.Horizontal;
        specialGrid.childAlignment = TextAnchor.MiddleCenter;
        specialGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        specialGrid.constraintCount = 1;
        ContentSizeFitter specialFitter = specialRowRoot.AddComponent<ContentSizeFitter>();
        specialFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        specialFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        specialButtons = new SpecialButtonRefs[specialRows != null ? specialRows.Count : 0];
        for (int i = 0; i < specialButtons.Length; i++)
        {
            specialButtons[i] = BuildSpecialButton(specialRowRoot.transform, i);
            specialButtons[i].root.SetActive(false);
        }

        // ÚLTIMO HERMANO, SIEMPRE. El renglón lo acomoda un `GridLayoutGroup`,
        // que ordena por orden de hermano y saltea a los apagados: creándolo
        // al final, el botón cae solo en la casilla siguiente a la última
        // compra visible, sea la tercera o la décima.
        BuildMoreButton(specialRowRoot.transform);

        specialRowRoot.SetActive(false);

        BuildNameLabel(panelRoot.transform);
    }

    /// <summary>El cartelito con el nombre de la mejora, UNO SOLO para toda la
    /// barra.
    ///
    /// ANTES HABIA UNO POR BOTON, Y ESA ERA LA CAUSA DE QUE SE TAPARAN. Cada
    /// etiqueta era hija de SU botón, y los botones son hermanos en una fila:
    /// en una UI, un hermano posterior se dibuja encima de los anteriores. O
    /// sea que el nombre del primer botón quedaba tapado por el fondo del
    /// segundo, el del segundo por el tercero, y así. No era un problema de
    /// tamaño: era de a quién le colgaba.
    ///
    /// Subirlo al panel y crearlo AL FINAL lo deja por encima de todos los
    /// botones, sin tocar el orden de la fila. (Mandar el botón al frente
    /// habría sido lo otro obvio, pero los botones se acomodan por orden de
    /// hermano: el botón apuntado se iría saltando al final de la barra.)
    ///
    /// Y como solo se ve uno por vez —o el apuntado, o el recién comprado— uno
    /// solo alcanza: se le cambia el texto y se lo mueve.</summary>
    private void BuildNameLabel(Transform parent)
    {
        GameObject nameObj = CreateUIObject("NameLabel", parent);

        // Fuera del layout de filas: su lugar lo decide `ShowNameLabel`.
        nameObj.AddComponent<LayoutElement>().ignoreLayout = true;

        nameRect = nameObj.GetComponent<RectTransform>();
        nameRect.anchorMin = new Vector2(0.5f, 0f);
        nameRect.anchorMax = new Vector2(0.5f, 0f);
        nameRect.pivot = new Vector2(0.5f, 0f);
        nameRect.sizeDelta = new Vector2(NameLabelWidth, NameLabelHeight);

        nameLabel = nameObj.AddComponent<Text>();
        nameLabel.font = UiFont.Pixel;
        nameLabel.fontSize = 15;
        nameLabel.alignment = TextAnchor.LowerCenter;
        nameLabel.color = nameLabelColor;
        nameLabel.raycastTarget = false;

        // SE PARTE EN DOS LINEAS ANTES QUE CORTARSE. Varios nombres no entran
        // en un renglón al ancho de un botón, y recortarlos deja al jugador
        // leyendo media palabra. `Overflow` en vertical permite que la segunda
        // línea crezca hacia arriba sin que la caja la recorte.
        nameLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
        nameLabel.verticalOverflow = VerticalWrapMode.Overflow;

        Outline outline = nameObj.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        outline.effectDistance = new Vector2(1.2f, -1.2f);

        nameObj.SetActive(false);
    }

    /// <summary>Muestra el nombre encima del botón `index`, o lo esconde si es
    /// -1.
    ///
    /// SE MIDEN LAS ESQUINAS DEL BOTON en vez de leer su posición: los botones
    /// los acomoda un HorizontalLayoutGroup, así que su `anchoredPosition` no
    /// vale nada hasta que el layout corre — y leerlo antes da cero.
    ///
    /// Y SE RECORTA CONTRA LA PANTALLA. Centrado sobre el primer o el último
    /// botón, un cartel de 230 píxeles se sale por el costado; empujándolo
    /// hacia adentro queda descentrado respecto del botón pero ENTERO, que es
    /// lo que importa — un nombre a medias no se puede leer, uno corrido sí.
    /// </summary>
    private void ShowNameLabel(string text, RectTransform target)
    {
        if (nameLabel == null) return;

        bool show = !string.IsNullOrEmpty(text);

        if (nameLabel.gameObject.activeSelf != show) nameLabel.gameObject.SetActive(show);
        if (!show) return;

        nameLabel.text = text;

        RectTransform parent = nameRect.parent as RectTransform;
        if (parent == null) return;

        Rect parentRect = parent.rect;
        Vector2 topCenter;
        if (target != null && target.gameObject.activeInHierarchy)
        {
            Vector3[] corners = new Vector3[4];
            target.GetWorldCorners(corners);
            // El medio del borde de arriba del botón, en coordenadas del panel.
            topCenter = parent.InverseTransformPoint((corners[1] + corners[2]) * 0.5f);
        }
        else
        {
            // La confirmación de una compra especial va aquí para que siga
            // visible aunque su botón desaparezca al gastar las monedas.
            topCenter = new Vector2(0f, parentRect.yMax);
        }

        Vector2 anchorLocal = new Vector2(
            parentRect.xMin + parentRect.width * nameRect.anchorMin.x,
            parentRect.yMin + parentRect.height * nameRect.anchorMin.y);

        float x = topCenter.x;

        // Adentro de la pantalla: se mide contra el Canvas, que es lo que de
        // verdad limita, y no contra el panel —que es más angosto y recortaría
        // de más.
        Canvas canvas = nameLabel.canvas;
        RectTransform canvasRect = canvas != null ? canvas.transform as RectTransform : null;

        if (canvasRect != null)
        {
            float half = NameLabelWidth * 0.5f;

            Vector2 centerInCanvas = canvasRect.InverseTransformPoint(parent.TransformPoint(new Vector3(x, topCenter.y, 0f)));
            float clamped = Mathf.Clamp(centerInCanvas.x, canvasRect.rect.xMin + half, canvasRect.rect.xMax - half);

            x = parent.InverseTransformPoint(canvasRect.TransformPoint(new Vector3(clamped, 0f, 0f))).x;
        }

        nameRect.anchoredPosition = new Vector2(
            x - anchorLocal.x,
            topCenter.y + NameLabelMargin - anchorLocal.y);
    }

    /// <summary>Ancho y alto del cartel del nombre, y cuánto se separa del
    /// botón. El alto es el de UNA línea: si el nombre necesita dos, la segunda
    /// crece hacia arriba (ver `verticalOverflow`).</summary>
    private const float NameLabelWidth = 230f;
    private const float NameLabelHeight = 18f;
    private const float NameLabelMargin = 4f;

    private Text nameLabel;
    private RectTransform nameRect;

    private void BuildCoinDisplay(Transform parent)
    {
        GameObject coinObj = CreateUIObject("CoinDisplay", parent);
        LayoutElement coinLayout = coinObj.AddComponent<LayoutElement>();
        coinLayout.preferredWidth = 50f;
        coinLayout.preferredHeight = buttonHeight;

        GameObject iconObj = CreateUIObject("CoinIcon", coinObj.transform);
        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 1f);
        iconRect.anchorMax = new Vector2(0.5f, 1f);
        iconRect.pivot = new Vector2(0.5f, 1f);
        iconRect.anchoredPosition = new Vector2(0f, -3f);
        iconRect.sizeDelta = new Vector2(20f, 20f);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = QuickShopIconFactory.Coin(32, coinColor);
        iconImg.preserveAspect = true;

        GameObject textObj = CreateUIObject("CoinText", coinObj.transform);
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 0f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.offsetMin = new Vector2(0f, 3f);
        textRect.offsetMax = new Vector2(0f, -24f);
        coinText = textObj.AddComponent<Text>();
        coinText.font = UiFont.Pixel;
        coinText.fontSize = 13;
        coinText.alignment = TextAnchor.MiddleCenter;
        coinText.color = coinColor;
        balanceCoin = iconImg;
        RefreshCoinText();
    }

    private ButtonRefs BuildButton(Transform parent, int index)
    {
        Entry entry = entries[index];

        GameObject buttonObj = CreateUIObject($"QuickUpgrade_{entry.type}", parent);
        LayoutElement layoutElement = buttonObj.AddComponent<LayoutElement>();
        layoutElement.preferredWidth = buttonWidth;
        layoutElement.preferredHeight = buttonHeight;

        Image border = buttonObj.AddComponent<Image>();
        border.color = lockedBorderColor;

        Button button = buttonObj.AddComponent<Button>();
        button.targetGraphic = border;
        int capturedIndex = index;
        button.onClick.AddListener(() => OnButtonClicked(capturedIndex));

        QuickShopButtonView view = buttonObj.AddComponent<QuickShopButtonView>();
        view.bar = this;
        view.index = index;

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
        iconRect.anchoredPosition = new Vector2(0f, -3f);
        iconRect.sizeDelta = new Vector2(iconSize, iconSize);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = entry.icon;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        GameObject costObj = CreateUIObject("Cost", buttonObj.transform);
        RectTransform costRect = costObj.GetComponent<RectTransform>();
        costRect.anchorMin = new Vector2(0f, 0f);
        costRect.anchorMax = new Vector2(1f, 0f);
        costRect.pivot = new Vector2(0.5f, 0f);
        costRect.anchoredPosition = new Vector2(0f, 4f);
        costRect.sizeDelta = new Vector2(0f, 16f);
        Text costText = costObj.AddComponent<Text>();
        costText.font = UiFont.Pixel;
        costText.fontSize = 11;
        costText.alignment = TextAnchor.MiddleCenter;
        costText.color = costTextColor;
        costText.raycastTarget = false;

        return new ButtonRefs
        {
            root = buttonObj,
            button = button,
            border = border,
            costText = costText,
        };
    }

    private SpecialButtonRefs BuildSpecialButton(Transform parent, int index)
    {
        ShopRowData data = specialRows[index];
        GameObject buttonObj = CreateUIObject($"SpecialUpgrade_{index}", parent);
        LayoutElement layoutElement = buttonObj.AddComponent<LayoutElement>();
        layoutElement.preferredWidth = buttonWidth;
        layoutElement.preferredHeight = buttonHeight;

        Image border = buttonObj.AddComponent<Image>();
        border.color = lockedBorderColor;

        Button button = buttonObj.AddComponent<Button>();
        button.targetGraphic = border;
        int capturedIndex = index;
        button.onClick.AddListener(() => OnSpecialButtonClicked(capturedIndex));

        QuickShopButtonView view = buttonObj.AddComponent<QuickShopButtonView>();
        view.bar = this;
        view.index = index;
        view.isSpecialUpgrade = true;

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
        iconRect.anchoredPosition = new Vector2(0f, -3f);
        iconRect.sizeDelta = new Vector2(iconSize, iconSize);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = data.icon;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        GameObject levelBadge = CreateUIObject("NextLevelBadge", buttonObj.transform);
        levelBadge.SetActive(data.maxLevel > 0);
        RectTransform badgeRect = levelBadge.GetComponent<RectTransform>();
        badgeRect.anchorMin = new Vector2(1f, 1f);
        badgeRect.anchorMax = new Vector2(1f, 1f);
        badgeRect.pivot = new Vector2(1f, 1f);
        badgeRect.anchoredPosition = new Vector2(-2f, -2f);
        badgeRect.sizeDelta = new Vector2(20f, 12f);
        Image badgeBackground = levelBadge.AddComponent<Image>();
        badgeBackground.color = new Color(0.04f, 0.04f, 0.07f, 0.96f);
        badgeBackground.raycastTarget = false;
        Text levelText = CreateUIObject("Text", levelBadge.transform).AddComponent<Text>();
        RectTransform levelRect = levelText.rectTransform;
        levelRect.anchorMin = Vector2.zero;
        levelRect.anchorMax = Vector2.one;
        levelRect.offsetMin = Vector2.zero;
        levelRect.offsetMax = Vector2.zero;
        levelText.font = UiFont.Pixel;
        levelText.fontSize = 8;
        levelText.alignment = TextAnchor.MiddleCenter;
        levelText.color = coinColor;
        levelText.raycastTarget = false;

        GameObject costObj = CreateUIObject("Cost", buttonObj.transform);
        RectTransform costRect = costObj.GetComponent<RectTransform>();
        costRect.anchorMin = new Vector2(0f, 0f);
        costRect.anchorMax = new Vector2(1f, 0f);
        costRect.pivot = new Vector2(0.5f, 0f);
        costRect.anchoredPosition = new Vector2(0f, 4f);
        costRect.sizeDelta = new Vector2(0f, 16f);
        Text costText = costObj.AddComponent<Text>();
        costText.font = UiFont.Pixel;
        costText.fontSize = 10;
        costText.alignment = TextAnchor.MiddleCenter;
        costText.color = costTextColor;
        costText.raycastTarget = false;

        return new SpecialButtonRefs
        {
            root = buttonObj,
            button = button,
            border = border,
            costText = costText,
            levelText = levelText,
            rect = buttonObj.GetComponent<RectTransform>(),
        };
    }

    /// <summary>Cuántas compras entran en el segundo renglón.
    ///
    /// Pedido: "limitar la cantidad de items nuevos que aparecen abajo en el
    /// 2do renglón para que no se desborden del container tapando los
    /// objetivos a la derecha: que sean 10 como máximo y si llega un 11
    /// aparecerá en la posición del 11 un botón para abrir la tienda".
    ///
    /// El renglón no tenía tope: se estiraba hasta donde entrara en el Canvas
    /// (ver `maxColumns`), y como el panel está centrado, crecía hacia los dos
    /// costados hasta meterse debajo del panel de objetivos. Diez compras más
    /// el botón son once casillas de 50 píxeles: 546, que es más o menos lo
    /// mismo que mide el renglón de stats de arriba y entra sin tocar
    /// nada.</summary>
    private const int MaxSpecialButtons = 10;

    /// <summary>El botón de la casilla 11: abre la Tienda de Habilidades.
    ///
    /// No es una compra, así que no lleva ni precio ni insignia de nivel: lo
    /// único que dice es "hay más". Se le pone el mismo marco dorado que a lo
    /// comprable porque es clickeable, y eso es lo que el marco dorado
    /// significa en esta barra.</summary>
    private void BuildMoreButton(Transform parent)
    {
        GameObject buttonObj = CreateUIObject("VerMasEnLaTienda", parent);
        LayoutElement layoutElement = buttonObj.AddComponent<LayoutElement>();
        layoutElement.preferredWidth = buttonWidth;
        layoutElement.preferredHeight = buttonHeight;

        Image border = buttonObj.AddComponent<Image>();
        border.color = affordableBorderColor;

        Button button = buttonObj.AddComponent<Button>();
        button.targetGraphic = border;
        button.onClick.AddListener(OnMoreButtonClicked);

        QuickShopButtonView view = buttonObj.AddComponent<QuickShopButtonView>();
        view.bar = this;
        view.index = MoreButtonIndex;
        view.isSpecialUpgrade = true;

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
        iconRect.anchoredPosition = new Vector2(0f, -3f);
        iconRect.sizeDelta = new Vector2(iconSize, iconSize);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = ShopStatIconFactory.MoreInShop;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        GameObject labelObj = CreateUIObject("Label", buttonObj.transform);
        RectTransform labelRect = labelObj.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(1f, 0f);
        labelRect.pivot = new Vector2(0.5f, 0f);
        labelRect.anchoredPosition = new Vector2(0f, 4f);
        labelRect.sizeDelta = new Vector2(0f, 16f);
        Text label = labelObj.AddComponent<Text>();
        label.font = UiFont.Pixel;
        label.fontSize = 10;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = coinColor;
        label.fontStyle = FontStyle.Bold;
        label.text = "MÁS";
        label.raycastTarget = false;

        moreButtonRoot = buttonObj;
        moreButtonRect = buttonObj.GetComponent<RectTransform>();
        moreButtonRoot.SetActive(false);
    }

    /// <summary>El índice con el que el botón de "ver más" se anuncia al pasar
    /// el mouse. Negativo a propósito: así `NotifySpecialHover` lo distingue de
    /// cualquier fila real sin tener que preguntar nada más.</summary>
    private const int MoreButtonIndex = -2;

    private void OnMoreButtonClicked()
    {
        if (shop != null) shop.OpenShop();
    }

    private GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    public void NotifyHover(int index, bool entered)
    {
        if (entered)
        {
            hoveredIndex = index;
        }
        else if (hoveredIndex == index)
        {
            hoveredIndex = -1;
        }
    }

    public void NotifySpecialHover(int index, bool entered)
    {
        if (entered)
        {
            hoveredSpecialIndex = index;
        }
        else if (hoveredSpecialIndex == index)
        {
            hoveredSpecialIndex = -1;
        }
    }

    private void OnButtonClicked(int index)
    {
        if (shop == null || index < 0 || index >= entries.Length) return;

        Entry entry = entries[index];
        StartUpgrade(new ShopRowData
        {
            label = entry.label,
            getCost = () => shop.GetQuickUpgradeCost(entry.type),
            getPurchases = () => shop.GetQuickUpgradePurchases(entry.type),
            maxLevel = shop.QuickUpgradeMaxLevel,
            buy = () => shop.BuyQuickUpgrade(entry.type),
        });
    }

    private void OnSpecialButtonClicked(int index)
    {
        if (specialRows == null || specialButtons == null || index < 0 || index >= specialRows.Count) return;

        ShopRowData row = specialRows[index];
        if (!IsAvailable(row) || Currency.SpendableAmount < row.getCost() || pendingUpgrade != null)
        {
            RefreshSpecialUpgrades();
            return;
        }

        if (row.maxLevel > 0)
        {
            StartUpgrade(row);
            return;
        }

        int previousCurrency = Currency.Amount;
        row.buy();
        if (Currency.Amount < previousCurrency)
            ShowPurchaseConfirmation($"¡{row.label} comprada!");

        RefreshAll();
    }

    /// <summary>En cuantos paquetes se parte un precio.
    ///
    /// ====================== DE A TRES, DE A CINCO, Y NUNCA MAS DE DIEZ ======================
    ///
    /// El pedido: "mejor hay que empaquetarlas de 3 en 3 hasta 30 o de 5 en 5
    /// despues de 30". Eso da diez viajes en los dos casos —30/3 y 50/5— y
    /// diez destellos es justo lo que se puede contar con la vista.
    ///
    /// El tope de diez es lo que hace que la regla aguante los precios de
    /// arriba. Las mejoras de stat llegan a 159 y las de habilidad pasan de
    /// 1300 (`Shop.ComputeCost`, 1.3 y 1.5 elevado a diez niveles); de a cinco
    /// serian 32 y 270 viajes, o sea mas de un minuto mirando monedas. Pasado
    /// el tope el paquete engorda en vez de multiplicarse, y la compra sigue
    /// durando lo mismo que las demas.
    ///
    /// LA DIVISION REDONDEA PARA ARRIBA y por eso el ultimo paquete puede
    /// venir mas flaco: 50 en paquetes de 5 son diez justos, pero 106 en diez
    /// paquetes de 11 serian 110. Quien cobra es `CoinsFor`, que nunca deja
    /// pasar mas de lo que costaba.</summary>
    private const int MaxCoinPackets = 10;

    private static void SplitIntoPackets(int cost, out int packets, out int coinsPerPacket)
    {
        int bundle = cost <= 30 ? 3 : 5;

        packets = Mathf.Clamp(Mathf.CeilToInt(cost / (float)bundle), 1, MaxCoinPackets);
        coinsPerPacket = Mathf.CeilToInt(cost / (float)packets);
    }

    /// <summary>Cuantas monedas representan los paquetes que ya salieron. El
    /// tope es el precio: el redondeo para arriba de `SplitIntoPackets` puede
    /// dar de mas, y el saldo en pantalla no puede bajar de lo que se paga.</summary>
    private static int CoinsFor(int packets, PendingUpgrade purchase)
    {
        return Mathf.Min(purchase.cost, packets * purchase.coinsPerPacket);
    }

    private void StartUpgrade(ShopRowData row)
    {
        if (pendingUpgrade != null || !IsAvailable(row) || !panelRoot.activeInHierarchy
            || Time.timeScale <= 0f || shop.IsAnyPanelOpen || FullScreenPanels.ContentWindowOpen) return;

        GameObject player = GameObject.FindWithTag("Player");
        Health health = player != null ? player.GetComponent<Health>() : null;
        Camera worldCamera = Camera.main;
        if (health == null || health.CurrentHealth <= 0 || worldCamera == null) return;

        var purchase = new PendingUpgrade
        {
            row = row,
            level = row.getPurchases(),
            cost = row.getCost(),
            player = health,
            feedback = player.GetComponent<HitFeedback>(),
            camera = worldCamera,
        };

        SplitIntoPackets(purchase.cost, out purchase.packets, out purchase.coinsPerPacket);

        if (!Currency.TryReserve(purchase, purchase.cost)) return;
        pendingUpgrade = purchase;

        if (coinStream == null)
        {
            GameObject streamObject = CreateUIObject("Monedas de mejora", panelRoot.transform);
            streamObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var rect = (RectTransform)streamObject.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            coinStream = streamObject.AddComponent<QuickShopCoinStream>();
            coinStream.raycastTarget = false;
        }

        coinStream.Begin(balanceCoin.sprite, purchase.packets, purchase.coinsPerPacket);
        RefreshAll();
    }

    private void LateUpdate()
    {
        PendingUpgrade purchase = pendingUpgrade;
        if (purchase == null) return;

        if (purchase.player == null || !purchase.player.isActiveAndEnabled || purchase.player.CurrentHealth <= 0
            || purchase.camera == null || !Currency.HasReservation(purchase) || !IsAvailable(purchase.row)
            || purchase.row.getPurchases() != purchase.level || purchase.row.getCost() != purchase.cost)
        {
            CancelPendingUpgrade();
            RefreshAll();
            return;
        }

        if (!panelRoot.activeInHierarchy || Time.deltaTime <= 0f) return;

        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 from = RectTransformUtility.WorldToScreenPoint(uiCamera, balanceCoin.rectTransform.position);
        Vector2 to = purchase.camera.WorldToScreenPoint(purchase.player.transform.position + Vector3.up * 0.25f);
        int previousArrivals = coinStream.PacketsArrived;
        coinStream.Advance(Time.deltaTime, from, to, uiCamera);
        RefreshCoinText();

        // UN DESTELLO POR PAQUETE. Antes era uno por moneda, y con cincuenta
        // monedas a treinta por segundo cada destello pisaba al anterior: el
        // personaje quedaba dorado fijo en vez de parpadeando.
        if (purchase.feedback != null)
        {
            for (int i = previousArrivals; i < coinStream.PacketsArrived; i++)
                purchase.feedback.PlayPurchaseFlash();
        }

        if (coinStream.PacketsArrived < purchase.packets) return;

        // Liberar y cobrar en la misma llamada mantiene el saldo reservado
        // hasta que el método habitual pueda entregar la mejora.
        pendingUpgrade = null;
        coinStream.End();
        Currency.ReleaseReservation(purchase);
        purchase.row.buy();
        int level = purchase.row.getPurchases();
        if (level > purchase.level)
        {
            EggConfetti.BurstLotus(purchase.player.transform.position);
            ShowPurchaseConfirmation($"¡{purchase.row.label} · Nv. {level} comprado!");
        }

        RefreshAll();
    }

    private void CancelPendingUpgrade()
    {
        PendingUpgrade purchase = pendingUpgrade;
        if (purchase == null) return;

        pendingUpgrade = null;
        Currency.ReleaseReservation(purchase);
        if (coinStream != null) coinStream.End();
        if (purchase.feedback != null) purchase.feedback.ClearPurchaseFlash();
    }

    private void RefreshCoinText()
    {
        if (coinText == null) return;

        int sent = pendingUpgrade != null && coinStream != null
            ? CoinsFor(coinStream.PacketsSent, pendingUpgrade)
            : 0;
        int amount = Mathf.Max(0, Currency.Amount - sent);
        if (amount == displayedCoins) return;

        displayedCoins = amount;
        coinText.text = amount.ToString();
    }

    private void ShowPurchaseConfirmation(string text)
    {
        clickRevealText = text;
        clickRevealTarget = null;
        clickRevealForce = true;
        clickRevealTimer = clickRevealDuration;
    }

    private static bool IsAvailable(ShopRowData row)
    {
        if (row == null || row.buy == null || row.IsLocked || row.getCost == null || row.getPurchases == null)
            return false;

        if (row.isVisible != null && !row.isVisible()) return false;

        return row.maxLevel == 0 || row.getPurchases() < row.maxLevel;
    }

    private RectTransform barRect;

    /// <summary>Acomoda la tira con la inclinacion que le quepa.
    ///
    /// SE REVISA CADA CUADRO Y NO SOLO AL ARMARLA, porque el ancho de la tira
    /// no es fijo: crece con cada habilidad desbloqueada (lo decide su
    /// `ContentSizeFitter`). Un corrimiento calculado al nacer, cuando la tira
    /// todavia mide cero, la sacaria de la pantalla tres habilidades despues.
    ///
    /// Solo escribe cuando el numero cambio, que es casi nunca.</summary>
    private void PlaceBar()
    {
        if (barRect == null) return;

        Vector2 home = anchoredPosition + Vector2.right * BarLean();

        if ((barRect.anchoredPosition - home).sqrMagnitude > 0.01f)
            barRect.anchoredPosition = home;
    }

    /// <summary>Lo que esta tira puede correrse a la derecha sin salirse.
    /// Ver `HudLean.CenteredFit`.</summary>
    private float BarLean()
    {
        RectTransform canvasRect = barRect.parent as RectTransform;
        float canvasWidth = canvasRect != null ? canvasRect.rect.width : Screen.width;

        return HudLean.CenteredFit(canvasWidth, barRect.rect.width, EdgeMargin);
    }

    /// <summary>Lo que se le respeta al borde derecho al inclinar la tira.</summary>
    private const float EdgeMargin = 12f;

    private void Update()
    {
        // La tira se reacomoda primero: su ancho pudo cambiar en el cuadro
        // anterior (una habilidad nueva) y el corrimiento depende del ancho.
        PlaceBar();

        // Inmovilizado por el fuego morado tampoco se compra (ver
        // `PurpleFreeze`).
        PurpleFreeze.Apply(panelRoot);

        // Se mira `buttons`, que es lo que este método de verdad recorre.
        // Antes se miraba solo `panelRoot`, que se asigna mucho antes: la
        // guarda custodiaba una cosa distinta de la que se usaba.
        if (panelRoot == null || shop == null || buttons == null) return;

        // Y SE ESCONDE TAMBIÉN CON EL LIBRO ABIERTO. Mientras dura el
        // minijuego, las teclas manejan el Centro de Energía y no al mago (ver
        // `PlayerInputLock`): dejar la barra de compra a la vista sería ofrecer
        // botones de un personaje que en ese momento no se controla.
        //
        // Va ACÁ y no escondiendo la barra desde afuera porque esta línea es
        // la que decide, cuadro a cuadro, si la barra se ve: apagarla por
        // fuera la volvería a prender en el cuadro siguiente.
        // Igual que el minimapa: la lista de ventanas de contenido es una
        // sola (`FullScreenPanels.ContentWindowOpen`). Escrita a mano aca le
        // faltaban los dados y la ruleta, y por eso la barra de abajo seguia
        // saliendo con la ruleta abierta.
        bool shouldShow = !shop.IsAnyPanelOpen && !FullScreenPanels.ContentWindowOpen;
        if (panelRoot.activeSelf != shouldShow) panelRoot.SetActive(shouldShow);

        if (clickRevealTimer > 0f)
        {
            clickRevealTimer -= Time.unscaledDeltaTime;
            if (clickRevealTimer <= 0f)
            {
                clickRevealText = null;
                clickRevealTarget = null;
                clickRevealForce = false;
            }
        }

        specialRefreshTimer -= Time.unscaledDeltaTime;
        if (specialRefreshTimer <= 0f)
        {
            specialRefreshTimer = 0.25f;
            RefreshSpecialUpgrades();
        }

        if (clickRevealForce && !string.IsNullOrEmpty(clickRevealText))
        {
            ShowNameLabel(clickRevealText, clickRevealTarget);
        }
        else if (hoveredSpecialIndex == MoreButtonIndex && moreButtonRoot != null
            && moreButtonRoot.activeInHierarchy)
        {
            ShowNameLabel("Ver más en la Tienda de Habilidades", moreButtonRect);
        }
        else if (hoveredSpecialIndex >= 0 && specialButtons != null && hoveredSpecialIndex < specialButtons.Length
            && specialButtons[hoveredSpecialIndex].root != null
            && specialButtons[hoveredSpecialIndex].root.activeInHierarchy)
        {
            ShopRowData data = specialRows[hoveredSpecialIndex];
            string label = data.maxLevel > 0
                ? $"{data.label} · Nv. {data.getPurchases() + 1}"
                : data.label;
            ShowNameLabel(label, specialButtons[hoveredSpecialIndex].rect);
        }
        else if (hoveredIndex >= 0 && buttons != null && hoveredIndex < buttons.Length)
        {
            ShowNameLabel(entries[hoveredIndex].label, buttons[hoveredIndex].root.transform as RectTransform);
        }
        else
        {
            ShowNameLabel(clickRevealText, clickRevealTarget);
        }
    }

    private void RefreshAll()
    {
        if (buttons == null || shop == null) return;

        RefreshCoinText();

        int maxLevel = shop.QuickUpgradeMaxLevel;

        for (int i = 0; i < entries.Length; i++)
        {
            Shop.QuickUpgradeType type = entries[i].type;
            int purchases = shop.GetQuickUpgradePurchases(type);
            int cost = shop.GetQuickUpgradeCost(type);
            bool maxed = purchases >= maxLevel;
            bool affordable = !maxed && Currency.SpendableAmount >= cost;

            ButtonRefs refs = buttons[i];
            refs.costText.text = maxed ? "MAX" : cost.ToString();
            refs.border.color = maxed ? maxedBorderColor : (affordable ? affordableBorderColor : lockedBorderColor);
            refs.button.interactable = affordable && pendingUpgrade == null;
        }

        RefreshSpecialUpgrades();
    }

    private void RefreshSpecialUpgrades()
    {
        if (specialButtons == null || specialRows == null || specialGrid == null || specialRowRoot == null) return;

        int availableCount = 0;
        int hiddenCount = 0;
        bool layoutChanged = false;
        for (int i = 0; i < specialButtons.Length; i++)
        {
            ShopRowData data = specialRows[i];
            bool affordable = IsAvailable(data) && Currency.SpendableAmount >= data.getCost();
            SpecialButtonRefs refs = specialButtons[i];

            // LO QUE NO ENTRA NO SE DIBUJA. Las primeras diez compras que se
            // pueden pagar ocupan el renglón; las demás se cuentan y salen por
            // el botón del final. Se recorre en el orden de siempre (primero
            // las mejoras de habilidad, después las trampas), así que el
            // renglón no se reordena solo entre un cuadro y el siguiente.
            bool shown = affordable && availableCount < MaxSpecialButtons;
            if (affordable && !shown) hiddenCount++;

            if (refs.root.activeSelf != shown)
            {
                refs.root.SetActive(shown);
                layoutChanged = true;
            }
            refs.button.interactable = shown && pendingUpgrade == null;
            if (shown)
            {
                if (data.maxLevel > 0)
                    refs.levelText.text = $"N{data.getPurchases() + 1}";
                refs.costText.text = data.getCost().ToString();
                refs.costText.color = costTextColor;
                refs.costText.fontStyle = FontStyle.Bold;
                refs.border.color = affordableBorderColor;
                availableCount++;
            }
        }

        bool showMore = hiddenCount > 0;
        if (moreButtonRoot != null && moreButtonRoot.activeSelf != showMore)
        {
            moreButtonRoot.SetActive(showMore);
            layoutChanged = true;
        }

        bool showSpecialRow = availableCount > 0;
        if (specialRowRoot.activeSelf != showSpecialRow)
        {
            specialRowRoot.SetActive(showSpecialRow);
            layoutChanged = true;
        }
        if (!showSpecialRow) return;

        int cells = availableCount + (showMore ? 1 : 0);

        RectTransform canvasRect = canvas.transform as RectTransform;
        // ====================== EL ANCHO DISPONIBLE DESCUENTA LA INCLINACION ======================
        //
        // La tira ya sabia repartirse en varias filas para caber en el ancho
        // del Canvas menos sus margenes. Ahora ademas esta corrida a la derecha
        // (ver `HudLean`), asi que lo que le queda libre son esos margenes
        // MENOS el corrimiento, y de los dos lados: lo que gana de aire a la
        // izquierda lo pierde contra el borde derecho.
        //
        // SE DESCUENTA ACA Y NO SE RECORTA DESPUES. Con el ancho ya descontado
        // la tira se parte sola en una fila mas y entra entera; recortandole la
        // posicion despues, la tira seguiria midiendo de mas y lo unico que
        // pasaria es que dejaria de estar inclinada justo en las partidas con
        // muchas habilidades.
        float sideRoom = 28f + 2f * HudLean.Pixels;
        float availableWidth = canvasRect != null
            ? Mathf.Max(buttonWidth, canvasRect.rect.width - sideRoom)
            : 900f;
        int maxColumns = Mathf.Max(1, Mathf.FloorToInt((availableWidth + buttonSpacing) / (buttonWidth + buttonSpacing)));
        int desiredColumns = Mathf.Min(cells, maxColumns);
        if (specialGrid.constraintCount != desiredColumns)
        {
            specialGrid.constraintCount = desiredColumns;
            layoutChanged = true;
        }

        if (layoutChanged) LayoutRebuilder.MarkLayoutForRebuild(specialRowRoot.transform as RectTransform);
    }
}
