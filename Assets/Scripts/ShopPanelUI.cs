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
    private const float StatusHeight = 28f;
    private readonly ShopRowListBuilder.Style style = new ShopRowListBuilder.Style
    {
        medieval = true,
        rowWidth = 520f,
        rowHeight = 56f,
        rowSpacing = 6f,
        iconDisplaySize = 36,
        iconLeftInset = 16f,
        coinIconSize = 16f,
        costWidth = 76f,
        costRightInset = 16f,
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

    private readonly List<GameObject> generalSection = new List<GameObject>();
    private readonly List<GameObject> energySection = new List<GameObject>();
    private bool pendingEnergyOnly;
    private bool showingEnergyOnly;
    private bool energySectionHiddenForAbsorbedCenter;

    /// <summary>Pedido para que la PRÓXIMA apertura muestre únicamente la
    /// sección del Centro de Energía — lo llama el botón que aparece al
    /// lado del centro, justo antes de abrir la tienda, para dejar claro
    /// que lo que se abrió es la tienda de ESE centro.
    ///
    /// Es de un solo uso: se consume al abrirse. Así, abrir la tienda por
    /// cualquier otro lado (el menú, la tecla) muestra todo como siempre,
    /// sin tener que acordarse de limpiar nada.</summary>
    public void RequestEnergyCenterOnly()
    {
        pendingEnergyOnly = true;
    }

    private void ApplySectionFilter(bool energyOnly)
    {
        // Si quedó una solicitud del botón de tienda en el mismo frame en
        // que el Centro fue absorbido, no conviertas la tienda del jugador
        // en un panel vacío: muestra sus secciones normales y oculta solo la
        // parte específica del Centro.
        if (energyOnly && IsEnergyCenterAbsorbed()) energyOnly = false;

        // Si no hay sección de Centro de Energía (no se encontró el
        // componente), filtrar dejaría la tienda vacía — mejor mostrar todo.
        if (energyOnly && energySection.Count == 0) energyOnly = false;

        showingEnergyOnly = energyOnly;
        foreach (GameObject obj in generalSection)
        {
            if (obj != null && obj.activeSelf == energyOnly) obj.SetActive(!energyOnly);
        }

        foreach (GameObject obj in energySection)
        {
            if (obj != null && !obj.activeSelf) obj.SetActive(true);
        }
    }

    private void Awake()
    {
        if (shop == null) shop = GetComponent<Shop>();
        if (shop == null) shop = FindObjectOfType<Shop>();
        if (shop == null) return;

        if (energyCenterShop == null) energyCenterShop = FindObjectOfType<EnergyCenterShop>();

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
        MedievalMenuArt.Style(background, MedievalMenuArt.Panel, Color.white);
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
        MedievalMenuArt.Style(frame, MedievalMenuArt.Panel, Color.white);
        frame.raycastTarget = false;

        BuildHeading();
        BuildStatus();

        GameObject scrollView = ShopRowListBuilder.BuildScrollView(uiRoot.transform, style, viewHeight, out Transform content);
        RectTransform scrollRect = (RectTransform)scrollView.transform;
        scrollRect.anchorMin = Vector2.zero;
        scrollRect.anchorMax = Vector2.one;
        scrollRect.offsetMin = new Vector2(PanelInset, PanelInset + StatusHeight);
        scrollRect.offsetMax = new Vector2(-PanelInset, -PanelInset - HeaderHeight - 8f);

        // Se anota a qué sección pertenece cada objeto para poder mostrar
        // SOLO la del Centro de Energía cuando la tienda se abre desde el
        // botón que aparece al lado del centro (ver
        // `RequestEnergyCenterOnly`). A propósito se guardan en listas
        // planas en vez de meter cada sección adentro de un contenedor
        // propio: el `VerticalLayoutGroup` del Content saltea solo a los
        // hijos apagados, así que alcanza con prenderlos y apagarlos — y
        // así no se agrega otro layout group anidado, que en este panel ya
        // dio bastantes problemas.
        generalSection.Add(ShopRowListBuilder.BuildSectionHeader(content, "MEJORAS GENERALES", style));
        foreach (ShopRowData data in shop.GetGeneralShopRows())
        {
            ShopRowListBuilder.RowRefs refs = ShopRowListBuilder.BuildRow(content, data, style);
            rowRefs.Add(refs);
            generalSection.Add(refs.button.gameObject);
        }

        generalSection.Add(ShopRowListBuilder.BuildSectionHeader(content, "HABILIDADES ESPECIALES", style));
        var abilityRows = shop.GetAbilityShopRows();
        abilityRows.Add(shop.ProjectedBeamUnlockRow());
        foreach (ShopRowData data in abilityRows)
        {
            ShopRowListBuilder.RowRefs refs = ShopRowListBuilder.BuildRow(content, data, style);
            rowRefs.Add(refs);
            generalSection.Add(refs.button.gameObject);
        }

        if (energyCenterShop != null)
        {
            energySection.Add(ShopRowListBuilder.BuildSectionHeader(content, "CENTRO DE ENERGÍA", style));
            foreach (ShopRowData data in energyCenterShop.GetRows())
            {
                ShopRowListBuilder.RowRefs refs = ShopRowListBuilder.BuildRow(content, data, style);
                rowRefs.Add(refs);
                energySection.Add(refs.button.gameObject);
            }
        }

        // El botón de cerrar se arma DESPUÉS de la lista a propósito — en
        // Unity, el último hijo agregado se dibuja encima. Antes se armaba
        // primero y la lista (agregada después) lo terminaba tapando por
        // completo, sin poder ni verlo ni clickearlo.
        BuildCloseButton();

        contentTransform = content;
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
        MedievalMenuArt.Style(background, MedievalMenuArt.Header, Color.white);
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
        title.text = "TIENDA DE HABILIDADES";
        title.raycastTarget = false;
    }

    private void BuildStatus()
    {
        Transform original = shopPanelObj.transform.Find("ShopStatusText");
        if (original == null) return;
        Text text = original.GetComponent<Text>();
        if (text == null) return;

        RectTransform rect = text.rectTransform;
        rect.SetParent(uiRoot.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, PanelInset);
        rect.sizeDelta = new Vector2(-PanelInset * 2f, StatusHeight);
        text.font = UiFont.Pixel;
        text.fontSize = 16;
        text.color = MedievalMenuArt.Text;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
    }

    private void ResizeToPanel()
    {
        Vector2 available = panelRect.rect.size;
        if (available == lastPanelSize && windowRect.sizeDelta.x > 0f) return;

        const float minimumWindowLayoutWidth = 410f;
        const float minimumWindowLayoutHeight = 280f;
        lastPanelSize = available;
        float width = Mathf.Max(1f, available.x - 2f * PanelInset);
        float height = Mathf.Max(1f, available.y - 2f * PanelInset);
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
        MedievalMenuArt.Style(bg, MedievalMenuArt.Button, MedievalMenuArt.Danger);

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

        bool centerAbsorbed = IsEnergyCenterAbsorbed();
        if (centerAbsorbed)
        {
            SetEnergySectionVisible(false);
            energySectionHiddenForAbsorbedCenter = true;
        }
        else if (energySectionHiddenForAbsorbedCenter)
        {
            SetEnergySectionVisible(true);
            energySectionHiddenForAbsorbedCenter = false;
        }

        bool isOpen = shopPanelObj.activeInHierarchy;

        if (abilitiesHudObj != null && abilitiesHudObj.activeSelf == isOpen)
        {
            abilitiesHudObj.SetActive(!isOpen);
        }

        // Todo esto se armó en Awake(), con "ShopPanel" todavía INACTIVO
        // (recién se activa cuando el jugador abre la tienda por primera
        // vez) — Unity no corre los layout groups sobre una jerarquía
        // inactiva, así que el `ForceRebuildLayout` de BuildUI() no tenía
        // nada real para calcular todavía (de ahí que íconos/precio
        // quedaran mal: dependen de ese cálculo, a diferencia del nombre,
        // que se ve igual aunque su rect quede mal porque usa Overflow).
        // Por eso se repite cada vez que el panel pasa de cerrado a
        // abierto — ahí sí hay una jerarquía activa de la que Unity puede
        // sacar medidas de verdad (barato de sobra como para no limitarlo
        // a una sola vez).
        if (isOpen && !wasOpenLastFrame)
        {
            // El filtro se resuelve ACÁ, en la transición de cerrado a
            // abierto, para que valga sin importar por dónde se abrió la
            // tienda. Va antes del rebuild porque cambia qué filas hay.
            ApplySectionFilter(pendingEnergyOnly);
            pendingEnergyOnly = false;

            // ApplySectionFilter reactiva las filas del Centro al elegir la
            // vista general; vuelve a suprimirlas en este mismo frame si el
            // Centro está absorbido, antes de que puedan verse o recibir clic.
            if (centerAbsorbed)
            {
                SetEnergySectionVisible(false);
                energySectionHiddenForAbsorbedCenter = true;
            }

            ShopRowListBuilder.ForceRebuildLayout(contentTransform);
        }

        wasOpenLastFrame = isOpen;

        if (!isOpen) return;

        ResizeToPanel();
        RefreshAll();
    }

    private bool IsEnergyCenterAbsorbed()
    {
        if (energyCenterShop == null) return false;

        EnergyCenterEffects effects = energyCenterShop.GetComponent<EnergyCenterEffects>();
        if (effects == null) effects = energyCenterShop.GetComponentInParent<EnergyCenterEffects>();
        if (effects == null) effects = energyCenterShop.GetComponentInChildren<EnergyCenterEffects>(true);
        return effects != null && effects.IsBookReadingAbsorbed;
    }

    private void SetEnergySectionVisible(bool visible)
    {
        for (int i = 0; i < energySection.Count; i++)
        {
            GameObject row = energySection[i];
            if (row != null && row.activeSelf != visible) row.SetActive(visible);
        }
    }

    private void RefreshAll()
    {
        int currency = Currency.Amount;
        bool visibilityChanged = false;
        foreach (ShopRowListBuilder.RowRefs refs in rowRefs)
        {
            // Una fila condicional no debe reabrir la sección que ocultó el filtro.
            if (showingEnergyOnly && generalSection.Contains(refs.button.gameObject)) continue;
            if (energySectionHiddenForAbsorbedCenter && energySection.Contains(refs.button.gameObject)) continue;
            visibilityChanged |= ShopRowListBuilder.RefreshRow(refs, style, currency);
        }
        if (visibilityChanged && contentTransform != null)
            ShopRowListBuilder.ForceRebuildLayout(contentTransform);
    }
}
