using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El panel que se abre al pararse junto a una trampa desplegable: recargar,
/// mejorarla, moverla.
///
/// ====================== ES LA MISMA LISTA DE LA TIENDA ======================
///
/// No es una ventana nueva: son `ShopRowData` dibujadas por
/// `ShopRowListBuilder`, exactamente las mismas filas con el mismo aspecto, el
/// mismo resaltado de "te alcanza", los mismos puntitos de nivel y el mismo
/// "MAX" que la Tienda de Habilidades y la del Centro de Energía.
///
/// Eso vale más que cualquier diseño propio: el jugador ya sabe leer esa fila.
/// Sabe que el borde amarillo significa que puede comprarla, que los puntitos
/// son el nivel y que un precio gris es un "no". Una ventana con las mismas
/// ideas dibujadas distinto lo haría aprender dos veces lo mismo.
///
/// ====================== UNA SOLA VENTANA PARA TODAS LAS TRAMPAS ======================
///
/// El panel es único y estático, y se rearma cuando cambia de trampa. Dos
/// paneles abiertos a la vez se taparían entre sí, y con varias trampas en el
/// piso eso pasaría solo con caminar — es `DeployableTrap.OpenPanelOwner` quien
/// garantiza que haya una sola dueña.
///
/// Y SE REARMA SOLO SI CAMBIÓ LA DUEÑA. Rearmarlo en cada `Show` significaría
/// destruir y reconstruir las filas cada vez que se abre, perdiendo la posición
/// del scroll y gastando una recalculada de layout por apertura.
/// </summary>
public class TrapPanelUI : MonoBehaviour
{
    private const float ViewHeight = 220f;

    private static TrapPanelUI instance;

    private readonly ShopRowListBuilder.Style style = new ShopRowListBuilder.Style
    {
        medieval = true,
        rowHeight = 42f,
        iconDisplaySize = 26,
        headerColor = MedievalMenuArt.Magic,
        lockedBorderColor = MedievalMenuArt.Muted,
        textColor = MedievalMenuArt.Text
    };

    private GameObject panelRoot;
    private Transform contentTransform;
    private Text titleText;
    private Text statusText;

    private DeployableTrap owner;
    private List<ShopRowListBuilder.RowRefs> rowRefs = new List<ShopRowListBuilder.RowRefs>();
    private bool ownsInputLock;

    public static void Show(DeployableTrap trap)
    {
        TrapPanelUI panel = Ensure();
        if (panel == null) return;

        panel.ShowFor(trap);
    }

    /// <summary>Si el panel esta a la vista. Lo pregunta `EscapeCloser` para
    /// saber si ESC le toca a este o a lo que haya debajo.</summary>
    public static bool IsOpen => instance != null && instance.panelRoot != null
        && instance.panelRoot.activeSelf;

    public static void Hide()
    {
        if (instance == null) return;

        DeployableTrap.NotifyPanelHidden(instance.owner);
        instance.owner = null;
        if (instance.panelRoot != null) instance.panelRoot.SetActive(false);
        GameplayHudHider.Show(instance);
        GameplayTimeScale.Release(instance);
        if (instance.ownsInputLock)
        {
            PlayerInputLock.Release();
            instance.ownsInputLock = false;
        }
    }

    private static TrapPanelUI Ensure()
    {
        if (instance != null) return instance;

        Canvas canvas = TrapModalArt.GetCanvas();
        if (canvas == null) return null;

        // Vive colgado del Canvas y no de la trampa: la trampa está en el
        // mundo, esto es UI de pantalla. Colgarlo de la trampa lo haría
        // desaparecer al mudarla o destruirla, con el panel abierto.
        instance = canvas.gameObject.AddComponent<TrapPanelUI>();
        instance.Build(canvas.transform);

        return instance;
    }

    private void Build(Transform parent)
    {
        panelRoot = new GameObject("TrapPanel", typeof(RectTransform));
        panelRoot.transform.SetParent(parent, false);

        RectTransform panelRect = panelRoot.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(style.rowWidth + 60f, ViewHeight + 118f);

        TrapModalArt.Decorate(panelRect, CannonSpriteFactory.Cannon, MedievalMenuArt.Magic, 32f);

        titleText = BuildLabel("Title", -15f, 34f, 20, FontStyle.Bold, style.headerColor);

        // LA LÍNEA DE ESTADO VA ARRIBA DE LAS FILAS, no abajo. Es lo que el
        // jugador vino a leer: cuántos meteoritos quedan. Debajo de una lista
        // con scroll quedaría fuera de la vista justo cuando hay muchas filas.
        statusText = BuildLabel("Status", -60f, 22f, 15, FontStyle.Normal, MedievalMenuArt.Text);

        GameObject scrollView = ShopRowListBuilder.BuildScrollView(panelRoot.transform, style, ViewHeight, out Transform content);
        RectTransform scrollRect = scrollView.GetComponent<RectTransform>();
        scrollRect.anchoredPosition = new Vector2(0f, -54f);

        contentTransform = content;

        BuildCloseButton();

        panelRoot.SetActive(false);
    }

    private Text BuildLabel(string name, float y, float height, int fontSize, FontStyle fontStyle, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(panelRoot.transform, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(style.rowWidth, height);

        Text text = obj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.text = "";

        return text;
    }

    /// <summary>La X de cerrar, misma forma y mismo color que la de las dos
    /// tiendas (`ShopPanelUI`/`EnergyCenterShopUI`): la tecla E también cierra,
    /// pero una tecla no se ve.</summary>
    private void BuildCloseButton()
    {
        GameObject closeObj = new GameObject("CloseButton", typeof(RectTransform));
        closeObj.transform.SetParent(panelRoot.transform, false);

        RectTransform rect = closeObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-13f, -14f);
        rect.sizeDelta = new Vector2(36f, 36f);

        Image bg = closeObj.AddComponent<Image>();
        MedievalMenuArt.Style(bg, MedievalMenuArt.Button, MedievalMenuArt.Danger);

        Button button = closeObj.AddComponent<Button>();
        button.targetGraphic = bg;
        button.onClick.AddListener(() =>
        {
            if (owner != null) owner.ClosePanel();
            else Hide();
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

    private void ShowFor(DeployableTrap trap)
    {
        if (panelRoot == null || trap == null) return;

        if (owner != trap)
        {
            owner = trap;
            titleText.text = trap.DisplayName.ToUpperInvariant();
            RebuildRows(trap);
        }

        panelRoot.SetActive(true);
        GameplayTimeScale.RequestPause(this);
        GameplayHudHider.HideForModal(panelRoot, this);
        if (!ownsInputLock)
        {
            PlayerInputLock.Acquire();
            ownsInputLock = true;
        }
        ShopRowListBuilder.ForceRebuildLayout(contentTransform);
        Refresh();
    }

    private void RebuildRows(DeployableTrap trap)
    {
        foreach (ShopRowListBuilder.RowRefs refs in rowRefs)
        {
            if (refs.button != null) Destroy(refs.button.gameObject);
        }

        rowRefs.Clear();

        foreach (ShopRowData data in trap.BuildPanelRows())
        {
            rowRefs.Add(ShopRowListBuilder.BuildRow(contentTransform, data, style));
        }
    }

    private void Update()
    {
        if (panelRoot == null) return;

        // SI LA DUEÑA DESAPARECIÓ, el panel se cierra. Una trampa puede morir
        // con el panel abierto (la destruye una explosión, cambia el piso), y
        // un panel sin dueña dejaría botones que recargan la nada.
        if (panelRoot.activeSelf && owner == null)
        {
            Hide();
            return;
        }

        if (!panelRoot.activeSelf) return;

        Refresh();
    }

    private void OnDestroy()
    {
        GameplayHudHider.Show(this);
        GameplayTimeScale.Release(this);
        if (ownsInputLock) PlayerInputLock.Release();
        ownsInputLock = false;
        if (instance == this) instance = null;
    }

    private void Refresh()
    {
        if (owner == null) return;

        statusText.text = "Munición: " + owner.Ammo + "/" + owner.MaxAmmo + StatusTail();

        int currency = Currency.Amount;
        foreach (ShopRowListBuilder.RowRefs refs in rowRefs)
        {
            ShopRowListBuilder.RefreshRow(refs, style, currency);
        }
    }

    /// <summary>Lo que va después de la munición: la espera si está esperando,
    /// o el aviso de vacía. Nunca las dos cosas — una trampa vacía no está
    /// esperando nada, y decirlo confundiría sobre qué le falta.</summary>
    private string StatusTail()
    {
        if (owner.IsEmpty) return "  ·  ¡Sin munición!";

        if (owner.CooldownLeft > 0f)
        {
            return "  ·  Recarga en " + Mathf.CeilToInt(owner.CooldownLeft) + "s";
        }

        return "  ·  Lista";
    }
}
