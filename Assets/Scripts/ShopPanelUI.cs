using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Panel grande de la tienda con las filas de mejoras y habilidades.</summary>
public class ShopPanelUI : MonoBehaviour
{
    [SerializeField] private Shop shop;
    [SerializeField] private EnergyCenterShop energyCenterShop;
    [SerializeField] private string shopPanelName = "ShopPanel";
    [SerializeField] private string abilitiesHudName = "Abilities Hud";

    [SerializeField] private float viewHeight = 532f;

    [SerializeField] private string[] keepNames = { "TiendaText", "ShopStatusText" };

    private const float PanelInset = 16f;
    private const float HeaderHeight = 48f;
    private const float StatusHeight = 34f;
    private const float NavigationHeight = 46f;
    private readonly RectTransform[] sections = new RectTransform[3];
    private readonly Image[] shortcuts = new Image[3];
    private ScrollRect scroll;
    private Text balance;
    private int lastBalance = -1;
    private bool lastBadge;
    private readonly ShopRowListBuilder.Style style = new ShopRowListBuilder.Style
    {
        medieval = true,
        arcaneShop = true,
        rowWidth = 560f,
        rowHeight = 64f,
        rowSpacing = 6f,
        iconDisplaySize = 40,
        iconLeftInset = 16f,
        coinIconSize = 20f,
        costWidth = 76f,
        costRightInset = 18f,
        labelFontSize = 18,
        costFontSize = 16,
        headerFontSize = 17,
        panelBackgroundColor = new Color(0.14f, 0.14f, 0.19f),
        lockedBorderColor = new Color(0.76f, 0.77f, 0.86f),
        affordableBorderColor = new Color(0.96f, 0.89f, 0.71f),
        maxedBorderColor = new Color(0.75f, 0.91f, 1f),
        textColor = MedievalMenuArt.Text,
        headerColor = MedievalMenuArt.Gold,
        accentAffordableColor = MedievalMenuArt.Gold,
        accentMaxedColor = new Color(0.58f, 0.80f, 0.94f),
        costLockedColor = MedievalMenuArt.Muted,
        costAffordableColor = MedievalMenuArt.Gold,
        costMaxedColor = new Color(0.67f, 0.86f, 0.95f),
        pipFilledColor = MedievalMenuArt.Gold,
        pipEmptyColor = new Color(0.35f, 0.31f, 0.39f)
    };

    private RectTransform panelRect;
    private RectTransform windowRect;
    private Vector2 lastPanelSize;

    private GameObject shopPanelObj;
    private GameObject uiRoot;
    private GameObject abilitiesHudObj;
    private Transform contentTransform;
    private bool wasOpenLastFrame;
    private List<ShopRowListBuilder.RowRefs> rowRefs = new List<ShopRowListBuilder.RowRefs>();

    private readonly List<ShopRowListBuilder.RowRefs> centerRows = new List<ShopRowListBuilder.RowRefs>();
    private readonly Dictionary<EnergyCenterShop, List<ShopRowData>> centerOffers =
        new Dictionary<EnergyCenterShop, List<ShopRowData>>();
    private Transform player;

    private void Awake()
    {
        if (shop == null) shop = GetComponent<Shop>();
        if (shop == null) shop = FindObjectOfType<Shop>();
        if (shop == null) return;

        GameObject hero = GameObject.FindWithTag("Player");
        if (hero != null) player = hero.transform;

        // GameObject.Find NO encuentra objetos inactivos — y "ShopPanel"
        // arranca apagado (recién se activa al abrir la tienda), así que
        // esa búsqueda siempre devolvía null acá y todo este componente se
        // quedaba sin hacer nada, en silencio. Por eso se busca a mano,
        // recorriendo el Canvas entero (activo siempre) sin importar el
        // estado de cada hijo.
        GameObject canvasObj = GameObject.Find("Canvas");
        shopPanelObj = canvasObj != null ? FindInactive(canvasObj.transform, shopPanelName) : null;
        if (shopPanelObj == null) return;

        HideOldContent();
        panelRect = (RectTransform)shopPanelObj.transform;
        Image overlay = shopPanelObj.GetComponent<Image>();
        if (overlay != null) overlay.color = new Color(0.04f, 0.03f, 0.06f, 0.78f);
        BuildUI();
        RefreshAll();
    }

    private static GameObject FindInactive(Transform root, string name)
    {
        if (root.name == name) return root.gameObject;

        foreach (Transform child in root)
        {
            GameObject found = FindInactive(child, name);
            if (found != null) return found;
        }

        return null;
    }

    // ===================================================== la nota lateral

    private static Text sideNoteText;
    private static GameObject sideNoteObj;

    /// <summary>Un recuadro de texto a la DERECHA de la tienda.
    ///
    /// Existe por el tutorial: el gato abria la tienda "para mostrar todo lo que
    /// se puede aprender" y despues hablaba con la tienda ya cerrada, asi que el
    /// jugador veia una lista de items sin ningun contexto y despues leia una
    /// explicacion sobre algo que ya no tenia delante.
    ///
    /// Va al costado y no encima: la tienda es angosta y a los lados sobra
    /// pantalla, asi que la explicacion cabe sin tapar un solo item. Eso es lo
    /// que permite mirar las dos cosas a la vez, que es todo el punto.</summary>
    public static void ShowSideNote(string body)
    {
        if (sideNoteObj == null) BuildSideNote();
        if (sideNoteText == null) return;

        sideNoteText.text = body;
        sideNoteObj.SetActive(true);
    }

    public static void HideSideNote()
    {
        if (sideNoteObj != null) sideNoteObj.SetActive(false);
    }

    private static void BuildSideNote()
    {
        ShopPanelUI instance = FindObjectOfType<ShopPanelUI>();
        if (instance == null || instance.uiRoot == null) return;

        GameObject obj = instance.CreateUIObject("NotaDeLaTienda", instance.uiRoot.transform);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(16f, -PanelInset);
        rect.sizeDelta = new Vector2(300f, 260f);

        Image background = obj.AddComponent<Image>();
        MedievalMenuArt.Style(background, MedievalMenuArt.ShopFrame, Color.white);
        background.raycastTarget = false;

        GameObject textObj = instance.CreateUIObject("Texto", obj.transform);

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(14f, 14f);
        textRect.offsetMax = new Vector2(-14f, -14f);

        Text text = textObj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = 15;
        text.color = MedievalMenuArt.Text;
        text.alignment = TextAnchor.UpperLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;

        sideNoteObj = obj;
        sideNoteText = text;
    }

    private void HideOldContent()
    {
        List<Transform> children = new List<Transform>();
        foreach (Transform child in shopPanelObj.transform) children.Add(child);

        foreach (Transform child in children)
        {
            if (child.name == abilitiesHudName)
            {
                // No se apaga acá (permanente) — la maneja Update() cada
                // frame, en sync con si el panel nuevo está abierto, para
                // no perder su otro trabajo (HUD de habilidades durante el
                // juego normal).
                abilitiesHudObj = child.gameObject;
                continue;
            }

            if (System.Array.IndexOf(keepNames, child.name) >= 0) continue;
            child.gameObject.SetActive(false);
        }
    }

    private void BuildUI()
    {
        uiRoot = CreateUIObject("ShopPanelUIRoot", shopPanelObj.transform);
        windowRect = (RectTransform)uiRoot.transform;
        windowRect.anchorMin = new Vector2(0.5f, 0.5f);
        windowRect.anchorMax = windowRect.anchorMin;
        windowRect.pivot = windowRect.anchorMin;

        Image frame = uiRoot.AddComponent<Image>();
        MedievalMenuArt.Style(frame, MedievalMenuArt.ShopFrame, Color.white);
        frame.raycastTarget = false;

        BuildHeading();
        BuildStatus();
        BuildShortcuts();

        GameObject scrollView = ShopRowListBuilder.BuildScrollView(uiRoot.transform, style, viewHeight, out Transform content);
        scroll = scrollView.GetComponent<ScrollRect>();
        RectTransform scrollRect = (RectTransform)scrollView.transform;
        scrollRect.anchorMin = Vector2.zero;
        scrollRect.anchorMax = Vector2.one;
        scrollRect.offsetMin = new Vector2(PanelInset, PanelInset + StatusHeight);
        scrollRect.offsetMax = new Vector2(-PanelInset, -PanelInset - HeaderHeight - NavigationHeight - 8f);

        contentTransform = content;
        sections[0] = Section("MEJORAS GENERALES", "UPGRADES");
        foreach (ShopRowData data in shop.GetGeneralShopRows())
            rowRefs.Add(ShopRowListBuilder.BuildRow(content, data, style));

        sections[1] = Section("HABILIDADES ESPECIALES", "SPECIAL ABILITIES");
        var abilityRows = shop.GetAbilityShopRows();
        abilityRows.Add(shop.ProjectedBeamUnlockRow());
        foreach (ShopRowData data in abilityRows)
            rowRefs.Add(ShopRowListBuilder.BuildRow(content, data, style));

        sections[2] = Section("CENTRO DE ENERGÍA", "ENERGY CENTER");

        // El botón de cerrar se arma DESPUÉS de la lista a propósito — en
        // Unity, el último hijo agregado se dibuja encima. Antes se armaba
        // primero y la lista (agregada después) lo terminaba tapando por
        // completo, sin poder ni verlo ni clickearlo.
        BuildCloseButton();
        ResizeToPanel();
        ShopRowListBuilder.ForceRebuildLayout(content);
    }

    private void BuildHeading()
    {
        GameObject header = CreateUIObject("ShopHeading", uiRoot.transform);
        RectTransform rect = (RectTransform)header.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -PanelInset);
        rect.sizeDelta = new Vector2(-PanelInset * 2f, HeaderHeight);
        Image background = header.AddComponent<Image>();
        MedievalMenuArt.Style(background, MedievalMenuArt.ShopBanner, Color.white);
        background.raycastTarget = false;

        Transform original = shopPanelObj.transform.Find("TiendaText");
        Text title = original != null ? original.GetComponent<Text>() : null;
        if (title == null)
        {
            title = CreateUIObject("TiendaText", header.transform).AddComponent<Text>();
        }

        title.transform.SetParent(header.transform, false);
        title.rectTransform.anchorMin = Vector2.zero;
        title.rectTransform.anchorMax = Vector2.one;
        title.rectTransform.offsetMin = new Vector2(16f, 1f);
        title.rectTransform.offsetMax = new Vector2(-52f, -1f);
        title.font = UiFont.Pixel;
        title.fontSize = 23;
        title.fontStyle = FontStyle.Bold;
        title.resizeTextForBestFit = true;
        title.resizeTextMinSize = 13;
        title.resizeTextMaxSize = 23;
        title.alignment = TextAnchor.MiddleCenter;
        title.color = MedievalMenuArt.Text;
        title.text = GameLanguage.IsEnglish ? "ABILITY SHOP" : "TIENDA DE HABILIDADES";
        title.rectTransform.offsetMin = new Vector2(54f, 1f);
        Emblem(header.transform, MedievalMenuArt.Satchel, 30f, 36f);
        title.raycastTarget = false;
    }

    private void BuildStatus()
    {
        GameObject purse = CreateUIObject("Saldo", uiRoot.transform);
        RectTransform pr = (RectTransform)purse.transform;
        pr.anchorMin = pr.anchorMax = pr.pivot = Vector2.zero;
        pr.anchoredPosition = new Vector2(PanelInset, PanelInset);
        pr.sizeDelta = new Vector2(126f, StatusHeight);
        Image well = purse.AddComponent<Image>();
        MedievalMenuArt.Style(well, MedievalMenuArt.ShopWell, Color.white);
        well.pixelsPerUnitMultiplier = 1.6f;
        well.raycastTarget = false;
        Emblem(pr, QuickShopIconFactory.Coin(24, Color.white), 21f, 24f);
        balance = Label(pr, 38f, 8f, 17);
        balance.color = MedievalMenuArt.Gold;

        Transform original = shopPanelObj.transform.Find("ShopStatusText");
        if (original == null) return;
        Text text = original.GetComponent<Text>();
        if (text == null) return;

        RectTransform rect = text.rectTransform;
        rect.SetParent(uiRoot.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(PanelInset + 132f, PanelInset);
        rect.offsetMax = new Vector2(-PanelInset, PanelInset + StatusHeight);
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 10;
        text.resizeTextMaxSize = 16;
        text.font = UiFont.Pixel;
        text.fontSize = 16;
        text.color = MedievalMenuArt.Text;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
    }

    private void ResizeToPanel()
    {
        Vector2 available = panelRect.rect.size;
        bool badge = shop.HasRoundBadge;
        if (available == lastPanelSize && badge == lastBadge && windowRect.sizeDelta.x > 0f) return;
        lastBadge = badge;
        float reserved = badge ? 26f : 0f;
        windowRect.anchoredPosition = new Vector2(0f, -reserved * 0.5f);

        const float minimumWindowLayoutWidth = 476f;
        const float minimumWindowLayoutHeight = 352f;
        lastPanelSize = available;
        float width = Mathf.Max(1f, available.x - 2f * PanelInset);
        float height = Mathf.Max(1f, available.y - 2f * PanelInset - reserved);
        float scale = Mathf.Min(1f, Mathf.Min(width / minimumWindowLayoutWidth, height / minimumWindowLayoutHeight));
        windowRect.localScale = new Vector3(scale, scale, 1f);
        windowRect.sizeDelta = new Vector2(
            Mathf.Min(style.rowWidth + 56f, width / scale),
            Mathf.Min(viewHeight, height / scale));
    }

    private void BuildCloseButton()
    {
        GameObject closeObj = CreateUIObject("CloseButton", uiRoot.transform);
        RectTransform closeRect = (RectTransform)closeObj.transform;
        closeRect.anchorMin = Vector2.one;
        closeRect.anchorMax = Vector2.one;
        closeRect.pivot = Vector2.one;
        closeRect.anchoredPosition = new Vector2(-PanelInset - 8f, -PanelInset - 7f);
        closeRect.sizeDelta = new Vector2(36f, 34f);

        Image bg = closeObj.AddComponent<Image>();
        MedievalMenuArt.Style(bg, MedievalMenuArt.ShopBanner, Color.white);

        Button button = closeObj.AddComponent<Button>();
        button.targetGraphic = bg;
        // UNA X CIERRA. No vuelve a ningun lado.
        //
        // Estaba cableada a `BackToMenu`, asi que cerrar la tienda abria el
        // menu y el jugador tenia que cerrar DOS ventanas para volver al juego.
        // En el tutorial, donde la tienda se abre sola para explicarse, eso era
        // especialmente molesto: el jugador nunca pidio el menu y de golpe lo
        // tenia encima.
        //
        // Volver al menu es lo que hace una flecha o un "Volver"; una X cierra.
        // Y asi coincide con lo que Escape ya hacia (ver `Shop.Update`), que es
        // la otra forma de salir de este panel: dos maneras de salir que hacen
        // cosas distintas es lo que vuelve una interfaz impredecible.
        button.onClick.AddListener(() =>
        {
            if (shop != null) shop.Continue();
        });

        GameObject iconObj = CreateUIObject("Icon", closeObj.transform);
        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = new Vector2(6f, 6f);
        iconRect.offsetMax = new Vector2(-6f, -6f);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = QuickShopIconFactory.Close(12, MedievalMenuArt.Text);
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
    }

    private GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private void Update()
    {
        if (shopPanelObj == null) return;

        bool isOpen = shopPanelObj.activeInHierarchy;

        if (abilitiesHudObj != null && abilitiesHudObj.activeSelf == isOpen)
        {
            abilitiesHudObj.SetActive(!isOpen);
        }

        if (isOpen)
        {
            ResizeToPanel();
            if (!wasOpenLastFrame) BindCenter();
            RefreshAll();
            if (!wasOpenLastFrame) JumpTo(0);
            UpdateShortcuts();
        }
        wasOpenLastFrame = isOpen;
    }

    private RectTransform Section(string es, string en)
    {
        return (RectTransform)ShopRowListBuilder.BuildSectionHeader(contentTransform,
            GameLanguage.IsEnglish ? en : es, style).transform;
    }

    // Cada Centro tiene sus propias compras. Reutilizar sus filas evita generar
    // nuevas texturas en cada apertura de la tienda.
    private void BindCenter()
    {
        EnergyCenterShop target = shop.InteractionSource;
        if (target == null) target = EnergyCenterShop.FindNearestForQuickShop(player);
        if (target == null && player == null) target = FindObjectOfType<EnergyCenterShop>();
        if (target == null)
        {
            energyCenterShop = null;
            return;
        }
        if (target == energyCenterShop && centerRows.Count > 0) return;
        energyCenterShop = target;
        if (!centerOffers.TryGetValue(target, out var offers))
        {
            offers = target.GetRows();
            centerOffers.Add(target, offers);
        }
        for (int i = 0; i < offers.Count; i++)
        {
            if (i == centerRows.Count)
                centerRows.Add(ShopRowListBuilder.BuildRow(contentTransform, offers[i], style));
            else
            {
                var row = centerRows[i];
                row.data = offers[i];
                row.icon.sprite = row.data.icon;
            }
        }
    }

    private void Emblem(Transform parent, Sprite sprite, float x, float size)
    {
        Image image = CreateUIObject("Emblema", parent).AddComponent<Image>();
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(x, 0f);
        rect.sizeDelta = new Vector2(size, size);
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    private Text Label(Transform parent, float left, float right, int size)
    {
        Text label = CreateUIObject("Texto", parent).AddComponent<Text>();
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(left, 3f);
        label.rectTransform.offsetMax = new Vector2(-right, -3f);
        label.font = UiFont.Pixel;
        label.fontSize = label.resizeTextMaxSize = size;
        label.resizeTextMinSize = 10;
        label.resizeTextForBestFit = true;
        label.color = MedievalMenuArt.Text;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        return label;
    }

    private void BuildShortcuts()
    {
        RectTransform bar = (RectTransform)CreateUIObject("Secciones", windowRect).transform;
        bar.anchorMin = new Vector2(0f, 1f);
        bar.anchorMax = Vector2.one;
        bar.offsetMin = new Vector2(PanelInset, -PanelInset - HeaderHeight - NavigationHeight);
        bar.offsetMax = new Vector2(-PanelInset, -PanelInset - 4f);
        string[] labels = GameLanguage.IsEnglish ? new[] { "Upgrades", "Abilities", "Center" }
            : new[] { "Mejoras", "Habilidades", "Centro" };
        Sprite[] icons = { CatManualArt.Compass, MedievalMenuArt.Jewel,
            ShopStatIconFactory.CenterHeart };
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            GameObject go = CreateUIObject("IrA" + i, bar);
            RectTransform r = (RectTransform)go.transform;
            r.anchorMin = new Vector2(i / 3f, 0f);
            r.anchorMax = new Vector2((i + 1) / 3f, 1f);
            r.offsetMin = new Vector2(2f, 0f);
            r.offsetMax = new Vector2(-2f, 0f);
            Image image = shortcuts[i] = go.AddComponent<Image>();
            MedievalMenuArt.Style(image, MedievalMenuArt.ShopShelf, Color.white);
            image.pixelsPerUnitMultiplier = 1.4f;
            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => JumpTo(index));
            Emblem(r, icons[i], 23f, 26f);
            Label(r, 39f, 10f, 15).text = labels[i];
        }
    }

    private void JumpTo(int index)
    {
        if (!sections[index].gameObject.activeSelf) return;
        scroll.StopMovement();
        ShopRowListBuilder.ForceRebuildLayout(contentTransform);
        float range = scroll.content.rect.height - scroll.viewport.rect.height;
        float y = scroll.content.rect.yMax - sections[index].localPosition.y - sections[index].rect.yMax;
        scroll.verticalNormalizedPosition = range > 0f ? 1f - Mathf.Clamp01((y - 4f) / range) : 1f;
    }

    private void UpdateShortcuts()
    {
        int active = 0;
        for (int i = 1; i < sections.Length; i++)
        {
            RectTransform title = sections[i];
            if (title.gameObject.activeSelf && title.localPosition.y + title.rect.yMax
                + scroll.content.anchoredPosition.y >= -5f) active = i;
        }
        for (int i = 0; i < shortcuts.Length; i++)
            shortcuts[i].sprite = active == i ? MedievalMenuArt.ShopOffer : MedievalMenuArt.ShopShelf;
    }

    private bool IsEnergyCenterAbsorbed()
    {
        if (energyCenterShop == null) return false;

        EnergyCenterEffects effects = energyCenterShop.GetComponent<EnergyCenterEffects>();
        if (effects == null) effects = energyCenterShop.GetComponentInParent<EnergyCenterEffects>();
        if (effects == null) effects = energyCenterShop.GetComponentInChildren<EnergyCenterEffects>(true);
        return effects != null && effects.IsBookReadingAbsorbed;
    }

    private void RefreshAll()
    {
        int currency = Currency.Amount;
        if (currency != lastBalance)
        {
            lastBalance = currency;
            balance.text = currency.ToString();
        }
        bool visible = centerRows.Count > 0 && energyCenterShop != null
            && energyCenterShop.isActiveAndEnabled && !IsEnergyCenterAbsorbed();
        bool changed = sections[2].gameObject.activeSelf != visible;
        if (changed)
        {
            sections[2].gameObject.SetActive(visible);
            shortcuts[2].GetComponent<Button>().interactable = visible;
            foreach (var row in centerRows) row.button.gameObject.SetActive(visible);
        }
        foreach (var row in rowRefs)
            changed |= ShopRowListBuilder.RefreshRow(row, style, currency);
        if (visible)
            foreach (var row in centerRows)
                changed |= ShopRowListBuilder.RefreshRow(row, style, currency);
        if (changed) ShopRowListBuilder.ForceRebuildLayout(contentTransform);
    }
}
