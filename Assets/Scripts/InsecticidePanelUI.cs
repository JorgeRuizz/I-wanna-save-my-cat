using UnityEngine;
using UnityEngine.UI;

/// <summary>Panel de proximidad: muestra alcance y batería y permite ampliar
/// el campo por 10 monedas, sin pausar el mundo.</summary>
public class InsecticidePanelUI : MonoBehaviour
{
    private static InsecticidePanelUI instance;
    private InsecticideField owner;
    private Transform player;
    private Health playerHealth;
    private GameObject root;
    private Text status;
    private Text wallet;
    private Text chargeLabel;
    private Image chargeFill;
    private Button buyButton;
    private bool ownsLock;

    public static bool IsOpen => instance != null && instance.root != null && instance.root.activeSelf;

    public static void Open(InsecticideField field)
    {
        if (field == null) return;
        if (instance == null) instance = Create();
        if (instance != null) instance.Show(field);
    }

    public static void CloseFor(InsecticideField field)
    {
        if (instance != null && instance.owner == field) instance.Hide();
    }

    public static void CloseForPlayerDeath()
    {
        if (instance != null) instance.Hide();
    }

    private static InsecticidePanelUI Create()
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return null;
        GameObject host = new GameObject("PanelInsecticida", typeof(RectTransform));
        host.transform.SetParent(canvas.transform, false);
        InsecticidePanelUI panel = host.AddComponent<InsecticidePanelUI>();
        panel.Build(host.transform);
        panel.root.SetActive(false);
        return panel;
    }

    private void Build(Transform canvas)
    {
        root = new GameObject("Ventana", typeof(RectTransform));
        root.transform.SetParent(canvas, false);
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(410f, 320f);
        Image bg = root.AddComponent<Image>();
        bg.sprite = UIPanelFactory.RoundedWhite();
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.055f, 0.07f, 0.11f, 0.97f);
        BuildText(root.transform, "Título", new Vector2(0f, -25f), new Vector2(360f, 34f),
            "INSECTICIDA AZUL", 20, new Color(0.55f, 0.86f, 1f), FontStyle.Bold, out _);
        BuildText(root.transform, "Estado", new Vector2(0f, -65f), new Vector2(360f, 68f),
            "", 15, Color.white, FontStyle.Normal, out status);
        BuildText(root.transform, "Saldo", new Vector2(0f, -137f), new Vector2(360f, 24f),
            "", 14, new Color(0.8f, 0.9f, 1f), FontStyle.Normal, out wallet);
        BuildText(root.transform, "Carga de veneno", new Vector2(0f, -166f), new Vector2(360f, 24f),
            "", 14, new Color(0.55f, 0.86f, 1f), FontStyle.Bold, out chargeLabel);
        chargeFill = BuildChargeBar(root.transform);
        buyButton = BuildButton(root.transform, "Comprar expansión", new Vector2(0f, -246f),
            new Vector2(310f, 44f), "AMPLIAR · 10 MONEDAS", BuyExpansion);
        BuildButton(root.transform, "Cerrar", new Vector2(176f, -16f), new Vector2(34f, 32f), "X", Hide);
    }

    private static Image BuildChargeBar(Transform parent)
    {
        GameObject container = new GameObject("Contenedor de carga", typeof(RectTransform), typeof(Image));
        container.transform.SetParent(parent, false);
        RectTransform rect = container.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -194f);
        rect.sizeDelta = new Vector2(340f, 18f);
        Image background = container.GetComponent<Image>();
        background.sprite = UIPanelFactory.RoundedWhite();
        background.type = Image.Type.Sliced;
        background.color = new Color(0.025f, 0.035f, 0.06f, 1f);

        GameObject fillObject = new GameObject("Relleno", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(container.transform, false);
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(3f, 3f);
        fillRect.offsetMax = new Vector2(-3f, -3f);
        Image fill = fillObject.GetComponent<Image>();
        fill.sprite = UIPanelFactory.RoundedWhite();
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 1f;
        fill.color = new Color(0.22f, 0.72f, 0.94f, 1f);
        return fill;
    }

    private static void BuildText(Transform parent, string name, Vector2 pos, Vector2 size,
        string value, int fontSize, Color color, FontStyle style, out Text result)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
        result = obj.GetComponent<Text>();
        result.font = UiFont.Pixel;
        result.fontSize = fontSize;
        result.fontStyle = style;
        result.alignment = TextAnchor.MiddleCenter;
        result.color = color;
        result.text = value;
        result.horizontalOverflow = HorizontalWrapMode.Wrap;
        result.verticalOverflow = VerticalWrapMode.Overflow;
    }

    private static Button BuildButton(Transform parent, string name, Vector2 pos, Vector2 size,
        string label, UnityEngine.Events.UnityAction action)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
        Image image = obj.GetComponent<Image>();
        image.sprite = UIPanelFactory.RoundedWhite();
        image.type = Image.Type.Sliced;
        image.color = new Color(0.18f, 0.38f, 0.53f, 1f);
        Button button = obj.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        BuildText(obj.transform, "Texto", Vector2.zero, size, label, 14, Color.white, FontStyle.Bold, out _);
        return button;
    }

    private void Show(InsecticideField field)
    {
        owner = field;
        GameObject p = GameObject.FindWithTag("Player");
        player = p != null ? p.transform : null;
        playerHealth = p != null ? p.GetComponent<Health>() : null;
        root.SetActive(true);
        GameplayTimeScale.RequestPause(this);
        GameplayHudHider.HideForModal(root, this);
        if (!ownsLock) { PlayerInputLock.Acquire(); ownsLock = true; }
        Refresh();
    }

    private void Update()
    {
        if (!IsOpen) return;
        if (owner == null || player == null || (playerHealth != null && playerHealth.CurrentHealth <= 0)
            || Vector2.Distance(player.position, owner.transform.position) > 2.2f
            || PlayerInputLock.HoldCount > (ownsLock ? 1 : 0)
            || CatDialogue.IsActive || DialogueBox.IsOpen || SaveSlotPanel.IsOpen)
        {
            Hide();
            return;
        }
        if (!SaveSlotPanel.IsNamingRun && Input.GetKeyDown(KeyCode.Escape)) Hide();
        Refresh();
    }

    private void Refresh()
    {
        if (owner == null) return;
        status.text = "Área: " + (owner.RadiusCells * 2 + 1) + "×" + (owner.RadiusCells * 2 + 1)
            + " · Nivel " + owner.Level + "/" + InsecticideField.MaxLevel
            + (owner.HasCharge
                ? "\nEscarabajos rodean el humo o lo cruzan."
                    + "\nEnvenena aliados convertidos y escarabajos hostiles."
                : "\nSin carga: el humo y el veneno están apagados.");
        wallet.text = "Monedas disponibles: " + Currency.Amount;
        chargeLabel.text = "Carga: " + Mathf.FloorToInt(owner.ChargePercent) + "% / Capacidad: "
            + owner.CapacityPercent + "%  (1% = 30 s)";
        chargeFill.fillAmount = owner.CapacityPercent > 0
            ? Mathf.Clamp01(owner.ChargePercent / owner.CapacityPercent)
            : 0f;
        bool max = owner.Level >= InsecticideField.MaxLevel;
        buyButton.interactable = !owner.IsExpanding && !max
            && Currency.Amount >= InsecticideField.ExpansionCost;
        buyButton.GetComponentInChildren<Text>().text = owner.IsExpanding
            ? "EXPANDIENDO…" : max ? "CAPACIDAD Y ÁREA MÁXIMAS"
            : "AMPLIAR ÁREA +10% · " + InsecticideField.ExpansionCost + " MONEDAS";
    }

    private void BuyExpansion()
    {
        if (owner != null) owner.TryBuyExpansion();
        Refresh();
    }

    private void Hide()
    {
        if (root != null) root.SetActive(false);
        GameplayHudHider.Show(this);
        GameplayTimeScale.Release(this);
        owner = null;
        player = null;
        playerHealth = null;
        if (ownsLock) { PlayerInputLock.Release(); ownsLock = false; }
    }

    private void OnDestroy()
    {
        GameplayHudHider.Show(this);
        GameplayTimeScale.Release(this);
        if (ownsLock) PlayerInputLock.Release();
        ownsLock = false;
        if (instance == this) instance = null;
    }
}
