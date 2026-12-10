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
    private EnergyCenterShop quickShopCenter;
    private Transform playerTransform;
    private GameObject panelRoot;
    private GameObject specialRowRoot;
    private GridLayoutGroup specialGrid;
    private Text coinText;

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
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null) playerTransform = playerObject.transform;
        quickShopCenter = EnergyCenterShop.FindNearestForQuickShop(playerTransform);
        specialRows = BuildSpecialRows(quickShopCenter);
        BuildUI();
        RefreshAll();

        Currency.OnChanged.AddListener(OnCurrencyChanged);
    }

    private void OnDestroy()
    {
        Currency.OnChanged.RemoveListener(OnCurrencyChanged);
    }

    private void OnCurrencyChanged(int amount)
    {
        RefreshAll();
    }

    private List<ShopRowData> BuildSpecialRows(EnergyCenterShop center)
    {
        List<ShopRowData> rows = shop.GetAbilityShopRows();
        rows.AddRange(shop.GetQuickTrapShopRows());

        if (center != null)
        {
            List<ShopRowData> centerRows = center.GetRows();
            for (int i = 0; i < centerRows.Count; i++)
            {
                ShopRowData row = centerRows[i];
                if (row == null) continue;
                row.label = "Centro · " + row.label;
                rows.Add(row);
            }
        }

        return rows;
    }

    private void RefreshQuickShopCenter()
    {
        if (playerTransform == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null) playerTransform = playerObject.transform;
        }

        EnergyCenterShop nearest = EnergyCenterShop.FindNearestForQuickShop(playerTransform);
        if (nearest == quickShopCenter) return;

        quickShopCenter = nearest;
        specialRows = BuildSpecialRows(quickShopCenter);
        hoveredSpecialIndex = -1;
        clickRevealText = null;
        clickRevealTarget = null;
        clickRevealForce = false;
        clickRevealTimer = 0f;

        if (specialRowRoot == null) return;

        // El Centro puede aparecer/desaparecer después de crear la barra
        // (por ejemplo, al reconstruir un piso procedural). Se rehace solo
        // esta fila de botones; las compras de stats permanecen intactas.
        for (int i = specialRowRoot.transform.childCount - 1; i >= 0; i--)
        {
            Transform child = specialRowRoot.transform.GetChild(i);
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        specialButtons = new SpecialButtonRefs[specialRows.Count];
        for (int i = 0; i < specialButtons.Length; i++)
        {
            specialButtons[i] = BuildSpecialButton(specialRowRoot.transform, i);
            specialButtons[i].root.SetActive(false);
        }

        specialRowRoot.SetActive(false);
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

    private Sprite[] BuildDefaultIcons()
    {
        return new Sprite[EntryCount]
        {
            QuickShopIconFactory.Heart(iconSize, new Color(0.85f, 0.12f, 0.16f)),
            QuickShopIconFactory.Heart(iconSize, new Color(0.15f, 0.65f, 0.78f)),
            QuickShopIconFactory.ArrowUp(iconSize, new Color(0.6f, 0.42f, 0.2f)),
            QuickShopIconFactory.Bolt(iconSize, new Color(0.95f, 0.85f, 0.2f)),
            QuickShopIconFactory.Spearhead(iconSize, new Color(0.9f, 0.35f, 0.1f)),
            QuickShopIconFactory.Hourglass(iconSize, new Color(0.58f, 0.28f, 0.78f)),
            QuickShopIconFactory.Blade(iconSize, new Color(0.78f, 0.8f, 0.85f)),
            QuickShopIconFactory.Expand(iconSize, new Color(0.25f, 0.75f, 0.35f)),
            QuickShopIconFactory.Bolt(iconSize, new Color(0.95f, 0.55f, 0.15f)),
            QuickShopIconFactory.Clover(iconSize, new Color(0.22f, 0.7f, 0.32f)),
            QuickShopIconFactory.Star(iconSize, new Color(0.95f, 0.8f, 0.25f)),
        };
    }

    private void BuildUI()
    {
        panelRoot = CreateUIObject("QuickShopBar", canvas.transform);
        RectTransform panelRect = panelRoot.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0f);
        panelRect.anchorMax = new Vector2(0.5f, 0f);
        panelRect.pivot = new Vector2(0.5f, 0f);
        panelRect.anchoredPosition = anchoredPosition;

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
        coinText.text = Currency.Amount.ToString();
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

        shop.BuyQuickUpgrade(entries[index].type);
        clickRevealText = entries[index].label;
        clickRevealTarget = buttons[index].root.transform as RectTransform;
        clickRevealForce = false;
        clickRevealTimer = clickRevealDuration;
        RefreshAll();
    }

    private void OnSpecialButtonClicked(int index)
    {
        if (specialRows == null || specialButtons == null || index < 0 || index >= specialRows.Count) return;

        ShopRowData data = specialRows[index];
        if (!IsSpecialUpgradeAffordable(data))
        {
            RefreshSpecialUpgrades();
            return;
        }

        int previousLevel = data.getPurchases();
        int previousCurrency = Currency.Amount;
        data.buy?.Invoke();
        int currentLevel = data.getPurchases();
        if (currentLevel > previousLevel)
        {
            clickRevealText = $"¡{data.label} · Nv. {currentLevel} comprado!";
            clickRevealTarget = null;
            clickRevealForce = true;
            clickRevealTimer = clickRevealDuration;
        }
        else if (data.maxLevel == 0 && Currency.Amount < previousCurrency)
        {
            clickRevealText = $"¡{data.label} comprada!";
            clickRevealTarget = null;
            clickRevealForce = true;
            clickRevealTimer = clickRevealDuration;
        }

        RefreshAll();
    }

    private bool IsSpecialUpgradeAffordable(ShopRowData data)
    {
        if (data == null || data.buy == null || data.IsLocked || data.getCost == null || data.getPurchases == null)
            return false;

        if (data.isVisible != null && !data.isVisible()) return false;

        int purchases = data.getPurchases();
        bool hasStock = data.maxLevel == 0 || purchases < data.maxLevel;
        return hasStock && Currency.Amount >= data.getCost();
    }

    private void Update()
    {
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
            RefreshQuickShopCenter();
            RefreshSpecialUpgrades();
        }

        if (clickRevealForce && !string.IsNullOrEmpty(clickRevealText))
        {
            ShowNameLabel(clickRevealText, clickRevealTarget);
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

        if (coinText != null) coinText.text = Currency.Amount.ToString();

        int maxLevel = shop.QuickUpgradeMaxLevel;

        for (int i = 0; i < entries.Length; i++)
        {
            Shop.QuickUpgradeType type = entries[i].type;
            int purchases = shop.GetQuickUpgradePurchases(type);
            int cost = shop.GetQuickUpgradeCost(type);
            bool maxed = purchases >= maxLevel;
            bool affordable = !maxed && Currency.Amount >= cost;

            ButtonRefs refs = buttons[i];
            refs.costText.text = maxed ? "MAX" : cost.ToString();
            refs.border.color = maxed ? maxedBorderColor : (affordable ? affordableBorderColor : lockedBorderColor);
            refs.button.interactable = affordable;
        }

        RefreshSpecialUpgrades();
    }

    private void RefreshSpecialUpgrades()
    {
        if (specialButtons == null || specialRows == null || specialGrid == null || specialRowRoot == null) return;

        int availableCount = 0;
        bool layoutChanged = false;
        for (int i = 0; i < specialButtons.Length; i++)
        {
            ShopRowData data = specialRows[i];
            bool affordable = IsSpecialUpgradeAffordable(data);
            SpecialButtonRefs refs = specialButtons[i];

            if (refs.root.activeSelf != affordable)
            {
                refs.root.SetActive(affordable);
                layoutChanged = true;
            }
            refs.button.interactable = affordable;
            if (affordable)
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

        bool showSpecialRow = availableCount > 0;
        if (specialRowRoot.activeSelf != showSpecialRow)
        {
            specialRowRoot.SetActive(showSpecialRow);
            layoutChanged = true;
        }
        if (!showSpecialRow) return;

        RectTransform canvasRect = canvas.transform as RectTransform;
        float availableWidth = canvasRect != null ? Mathf.Max(buttonWidth, canvasRect.rect.width - 28f) : 900f;
        int maxColumns = Mathf.Max(1, Mathf.FloorToInt((availableWidth + buttonSpacing) / (buttonWidth + buttonSpacing)));
        int desiredColumns = Mathf.Min(availableCount, maxColumns);
        if (specialGrid.constraintCount != desiredColumns)
        {
            specialGrid.constraintCount = desiredColumns;
            layoutChanged = true;
        }

        if (layoutChanged) LayoutRebuilder.MarkLayoutForRebuild(specialRowRoot.transform as RectTransform);
    }
}
