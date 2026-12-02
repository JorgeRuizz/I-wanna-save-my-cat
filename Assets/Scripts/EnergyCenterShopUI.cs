using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Panel propio de la Tienda del Centro de Energía — mismo rediseño que
/// `ShopPanelUI` (lista con scroll, `ShopRowListBuilder`), a pedido del
/// usuario ("incluyendo la tienda del centro de energía"). El campo
/// `panel` de `EnergyCenterShop` nunca se asignó en la escena (quedó en
/// None), así que este panel nuevo no depende de él en absoluto — se
/// muestra/oculta solo mirando `EnergyCenterShop.IsOpen` cada frame.
///
/// `EnergyCenterShop` vive en el mundo (colgado del Centro de Energía, con
/// un `TextMesh` 3D para el prompt) — este panel en cambio es UI de
/// pantalla normal, así que se cuelga del Canvas, no de ese mismo
/// Transform.
/// </summary>
public class EnergyCenterShopUI : MonoBehaviour
{
    [SerializeField] private EnergyCenterShop energyCenterShop;
    [SerializeField] private string canvasName = "Canvas";
    [SerializeField] private string title = "TIENDA DEL CENTRO DE ENERGÍA";
    [SerializeField] private float viewHeight = 300f;

    private readonly ShopRowListBuilder.Style style = new ShopRowListBuilder.Style();

    private GameObject panelRoot;
    private EnergyCenterEffects centerEffects;
    private Transform contentTransform;
    private bool wasOpenLastFrame;
    private List<ShopRowListBuilder.RowRefs> rowRefs = new List<ShopRowListBuilder.RowRefs>();

    private void Awake()
    {
        if (energyCenterShop == null) energyCenterShop = GetComponent<EnergyCenterShop>();
        if (energyCenterShop == null) return;

        centerEffects = GetComponent<EnergyCenterEffects>();
        if (centerEffects == null) centerEffects = GetComponentInParent<EnergyCenterEffects>();
        if (centerEffects == null) centerEffects = GetComponentInChildren<EnergyCenterEffects>(true);

        GameObject canvasObj = GameObject.Find(canvasName);
        if (canvasObj == null) return;

        BuildUI(canvasObj.transform);
        RefreshAll();
        panelRoot.SetActive(false);
    }

    private void BuildUI(Transform parent)
    {
        panelRoot = new GameObject("EnergyCenterShopPanel", typeof(RectTransform));
        panelRoot.transform.SetParent(parent, false);
        RectTransform panelRect = panelRoot.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(style.rowWidth + 60f, viewHeight + 90f);

        Image dim = panelRoot.AddComponent<Image>();
        dim.sprite = UIPanelFactory.RoundedWhite();
        dim.type = Image.Type.Sliced;
        dim.color = style.panelBackgroundColor;

        GameObject titleObj = new GameObject("Title", typeof(RectTransform));
        titleObj.transform.SetParent(panelRoot.transform, false);
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 1f);
        titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -4f);
        titleRect.sizeDelta = new Vector2(style.rowWidth, 34f);
        Text titleText = titleObj.AddComponent<Text>();
        titleText.font = UiFont.Pixel;
        titleText.fontSize = 20;
        titleText.fontStyle = FontStyle.Bold;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = style.headerColor;
        titleText.text = title;

        GameObject scrollView = ShopRowListBuilder.BuildScrollView(panelRoot.transform, style, viewHeight, out Transform content);
        RectTransform scrollRect = scrollView.GetComponent<RectTransform>();
        scrollRect.anchoredPosition = new Vector2(0f, -22f);

        foreach (ShopRowData data in energyCenterShop.GetRows())
        {
            rowRefs.Add(ShopRowListBuilder.BuildRow(content, data, style));
        }

        contentTransform = content;
        ShopRowListBuilder.ForceRebuildLayout(content);
    }

    /// <summary>La X de cerrar, arriba a la derecha del panel.
    ///
    /// Este panel se cerraba SOLO con la tecla de interaccion, y una tecla no
    /// se ve: el jugador que no adivinaba cual era se quedaba mirando una
    /// ventana sin salida. Peor en el tutorial, donde el panel se abre solo
    /// para explicarse y el jugador no fue quien lo abrio.
    ///
    /// Misma forma y mismo color que la X de la Tienda de Habilidades (ver
    /// `ShopPanelUI.BuildCloseButton`): son dos tiendas, y lo que se aprende a
    /// usar en una tiene que servir en la otra.</summary>
    private void BuildCloseButton()
    {
        if (panelRoot == null) return;

        GameObject closeObj = new GameObject("CloseButton", typeof(RectTransform));
        closeObj.transform.SetParent(panelRoot.transform, false);

        RectTransform rect = closeObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-4f, -4f);
        rect.sizeDelta = new Vector2(26f, 26f);

        Image bg = closeObj.AddComponent<Image>();
        bg.sprite = UIPanelFactory.RoundedWhite();
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.75f, 0.2f, 0.2f, 0.9f);

        Button button = closeObj.AddComponent<Button>();
        button.targetGraphic = bg;
        button.onClick.AddListener(() =>
        {
            if (energyCenterShop != null) energyCenterShop.Close();
        });

        GameObject iconObj = new GameObject("Icon", typeof(RectTransform));
        iconObj.transform.SetParent(closeObj.transform, false);

        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = new Vector2(5f, 5f);
        iconRect.offsetMax = new Vector2(-5f, -5f);

        Image icon = iconObj.AddComponent<Image>();
        icon.sprite = QuickShopIconFactory.Close(20, Color.white);
        icon.raycastTarget = false;
    }

    private bool closeButtonBuilt;

    private void Update()
    {
        if (panelRoot == null || energyCenterShop == null) return;

        if (!closeButtonBuilt)
        {
            // Se arma la primera vez que hay panel. En `Awake` no siempre lo
            // hay todavia, segun el orden en que se construyan las dos mitades.
            BuildCloseButton();
            closeButtonBuilt = true;
        }

        bool absorbed = centerEffects != null && centerEffects.IsBookReadingAbsorbed;
        if (absorbed && energyCenterShop.IsOpen) energyCenterShop.Close();

        bool shouldShow = !absorbed && energyCenterShop.IsOpen;
        if (panelRoot.activeSelf != shouldShow) panelRoot.SetActive(shouldShow);

        // Mismo resguardo que `ShopPanelUI`: si por lo que sea este panel
        // se construyó con su jerarquía inactiva en algún momento, cada
        // vez que se vuelve a abrir se repite el cálculo de layout, ya con
        // todo activo de verdad (barato de sobra como para no limitarlo a
        // una sola vez).
        if (shouldShow && !wasOpenLastFrame)
        {
            ShopRowListBuilder.ForceRebuildLayout(contentTransform);
        }

        wasOpenLastFrame = shouldShow;

        if (shouldShow) RefreshAll();
    }

    private void RefreshAll()
    {
        int currency = Currency.Amount;
        foreach (ShopRowListBuilder.RowRefs refs in rowRefs)
        {
            ShopRowListBuilder.RefreshRow(refs, style, currency);
        }
    }
}
