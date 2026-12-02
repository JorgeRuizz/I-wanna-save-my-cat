using UnityEngine;
using UnityEngine.UI;

/// <summary>Panel contextual de la Trampa Electrificante. Agrupa el depósito
/// confirmado; el botón informativo abre el libro de solo lectura.</summary>
public class ElectrifyingTrapPanelUI : MonoBehaviour
{
    private static ElectrifyingTrapPanelUI instance;

    private ElectrifyingTrap owner;
    private Transform player;
    private Health playerHealth;
    private GameObject root;
    private Text statusText;
    private Text walletText;
    private Text amountText;
    private GameObject controlsRoot;
    private Button confirmDepositButton;
    private Text confirmDepositLabel;
    private int selectedDeposit;
    private bool ownsInputLock;

    public static bool IsOpen => instance != null && instance.root != null && instance.root.activeSelf;

    public static bool IsOpenFor(ElectrifyingTrap trap)
    {
        return IsOpen && instance.owner == trap;
    }

    public static void Open(ElectrifyingTrap trap)
    {
        if (trap == null) return;
        if (instance == null) instance = Create();
        if (instance == null) return;
        instance.Show(trap);
    }

    public static void Refresh(ElectrifyingTrap trap)
    {
        if (IsOpenFor(trap)) instance.RefreshContents();
    }

    public static void Close()
    {
        if (instance != null) instance.Hide();
    }

    public static void CloseForPlayerDeath()
    {
        Close();
    }

    private static ElectrifyingTrapPanelUI Create()
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return null;
        GameObject host = new GameObject("PanelTrampaElectrificante", typeof(RectTransform));
        host.transform.SetParent(canvas.transform, false);
        ElectrifyingTrapPanelUI panel = host.AddComponent<ElectrifyingTrapPanelUI>();
        panel.Build(host.transform);
        panel.root.SetActive(false);
        return panel;
    }

    private void Show(ElectrifyingTrap trap)
    {
        if (owner != trap) selectedDeposit = 0;
        owner = trap;
        GameObject playerObject = GameObject.FindWithTag("Player");
        player = playerObject != null ? playerObject.transform : null;
        playerHealth = playerObject != null ? playerObject.GetComponent<Health>() : null;
        root.SetActive(true);
        controlsRoot.SetActive(true);
        if (!ownsInputLock)
        {
            PlayerInputLock.Acquire();
            ownsInputLock = true;
        }
        RefreshContents();
    }

    private void Build(Transform canvas)
    {
        root = new GameObject("Ventana", typeof(RectTransform));
        root.transform.SetParent(canvas, false);
        RectTransform panelRect = root.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(440f, 320f);

        Image background = root.AddComponent<Image>();
        background.sprite = UIPanelFactory.RoundedWhite();
        background.type = Image.Type.Sliced;
        background.color = new Color(0.055f, 0.06f, 0.1f, 0.97f);

        BuildText(root.transform, "Título", new Vector2(0f, -26f), new Vector2(390f, 36f),
            "TRAMPA ELECTRIFICANTE", 19, new Color(1f, 0.82f, 0.32f), FontStyle.Bold, out _);
        BuildText(root.transform, "Estado", new Vector2(0f, -72f), new Vector2(398f, 54f),
            "", 15, Color.white, FontStyle.Normal, out statusText);
        BuildText(root.transform, "Saldo", new Vector2(0f, -107f), new Vector2(398f, 26f),
            "", 14, new Color(0.72f, 0.9f, 1f), FontStyle.Normal, out walletText);

        controlsRoot = new GameObject("Controles", typeof(RectTransform));
        controlsRoot.transform.SetParent(root.transform, false);
        RectTransform controlsRect = controlsRoot.GetComponent<RectTransform>();
        controlsRect.anchorMin = new Vector2(0.5f, 0f);
        controlsRect.anchorMax = new Vector2(0.5f, 0f);
        controlsRect.pivot = new Vector2(0.5f, 0f);
        controlsRect.anchoredPosition = new Vector2(0f, 18f);
        controlsRect.sizeDelta = new Vector2(410f, 175f);

        BuildButton(controlsRoot.transform, "Interruptor", new Vector2(0f, 0f), new Vector2(280f, 38f),
            "ENCENDER / APAGAR", () =>
            {
                if (owner != null && owner.TryGetStatus(out ElectrifyingTrapRecord record))
                    owner.SetPoweredFromPanel(!record.powered);
                RefreshContents();
            }, new Color(0.28f, 0.42f, 0.58f));

        BuildText(controlsRoot.transform, "Elige cantidad", new Vector2(0f, 40f), new Vector2(390f, 24f),
            "DEPÓSITO · 1 MONEDA = 1 CARGA", 13, new Color(0.85f, 0.82f, 0.72f), FontStyle.Normal, out _);
        BuildButton(controlsRoot.transform, "Depositar 1", new Vector2(-125f, 72f), new Vector2(72f, 32f),
            "1", () => SelectDeposit(1), new Color(0.2f, 0.34f, 0.36f));
        BuildButton(controlsRoot.transform, "Depositar 10", new Vector2(-42f, 72f), new Vector2(72f, 32f),
            "10", () => SelectDeposit(10), new Color(0.2f, 0.34f, 0.36f));
        BuildButton(controlsRoot.transform, "Depositar todo", new Vector2(41f, 72f), new Vector2(88f, 32f),
            "TODO", () => SelectDeposit(int.MaxValue), new Color(0.2f, 0.34f, 0.36f));
        BuildText(controlsRoot.transform, "Cantidad", new Vector2(-137f, 110f), new Vector2(100f, 24f),
            "", 13, Color.white, FontStyle.Normal, out amountText);
        Button confirm = BuildButton(controlsRoot.transform, "Confirmar depósito", new Vector2(43f, 110f), new Vector2(205f, 32f),
            "CONFIRMAR DEPÓSITO", ConfirmDeposit, new Color(0.28f, 0.48f, 0.3f));
        confirmDepositButton = confirm;
        confirmDepositLabel = confirm.GetComponentInChildren<Text>();

        BuildButton(controlsRoot.transform, "Libro informativo", new Vector2(0f, 145f), new Vector2(260f, 32f),
            "ABRIR LIBRO INFORMATIVO", OpenInformationalBook, new Color(0.38f, 0.28f, 0.48f));

        BuildButton(root.transform, "Cerrar", new Vector2(190f, -18f), new Vector2(34f, 32f),
            "X", Hide, new Color(0.62f, 0.18f, 0.2f));
        root.SetActive(false);
    }

    private void Update()
    {
        if (!IsOpen) return;
        if (owner == null || player == null || (playerHealth != null && playerHealth.CurrentHealth <= 0)
            || Vector2.Distance(player.position, owner.transform.position) > 2.2f
            || PlayerInputLock.HoldCount > (ownsInputLock ? 1 : 0)
            || Time.timeScale <= 0f || CatDialogue.IsActive || DialogueBox.IsOpen || SaveSlotPanel.IsOpen)
        {
            Hide();
            return;
        }

        if (!SaveSlotPanel.IsNamingRun && Input.GetKeyDown(KeyCode.Escape)) Hide();
        RefreshContents();
    }

    private void RefreshContents()
    {
        if (owner == null || !owner.TryGetStatus(out ElectrifyingTrapRecord record)) return;
        statusText.text = (record.powered ? "ESTADO: ENCENDIDA" : "ESTADO: APAGADA")
            + "\nBatería: " + record.batteryCharge + "   ·   Mejora: " + record.upgradeLevel
            + "/" + ElectrifyingTrapProgress.MaxUpgradeLevel;
        walletText.text = "Energía disponible: " + Currency.Amount;

        int available = Currency.Amount;
        if (selectedDeposit == int.MaxValue) selectedDeposit = available;
        selectedDeposit = Mathf.Clamp(selectedDeposit, 0, available);
        amountText.text = "A depositar: " + selectedDeposit;
        if (confirmDepositLabel != null) confirmDepositLabel.text = "CONFIRMAR (" + selectedDeposit + ")";
        if (confirmDepositButton != null) confirmDepositButton.interactable = selectedDeposit > 0;
    }

    private void SelectDeposit(int amount)
    {
        selectedDeposit = amount == int.MaxValue ? Currency.Amount : Mathf.Min(amount, Currency.Amount);
        RefreshContents();
    }

    private void ConfirmDeposit()
    {
        if (owner == null || selectedDeposit <= 0) return;
        int amount = Mathf.Min(selectedDeposit, Currency.Amount);
        if (owner.TryDepositFromCurrency(amount)) selectedDeposit = 0;
        RefreshContents();
    }

    private void OpenInformationalBook()
    {
        AbilityBookGameInfo info = new AbilityBookGameInfo
        {
            Title = "Trampa electrificante",
            Cover = ElectrifyingTrapSpriteFactory.Device,
            IsInformationalOnly = true,
            Instructions = "Al encenderla, crea un campo que ralentiza a los enemigos hostiles dentro del área. El borde azul muestra su alcance activo.",
            Controls = "E: encender o apagar junto al generador. F: abrir este panel. En el panel puedes transferir energía y confirmar el depósito.",
            Goal = "La base gratuita ralentiza 30% y no consume carga. Las mejoras podrán elevar el límite hasta 90%; la curva exacta de intensidad y duración depende de la batería.",
            Notes = "1 moneda transferida equivale a 1 carga y queda en esta trampa. La carga sostiene la mejora mientras esté encendida. El jugador y los Centros no reciben daño ni ralentización; apagar conserva la batería.",
            Difficulty = "Instalación defensiva",
            BuildPlayArea = BuildTrapIllustration,
        };

        // El panel entrega su bloqueo antes de abrir el libro; así solo queda
        // un dueño de entrada. El clic en la cámara cierra el libro sin llamar
        // a PauseLive, que es exclusivo de los desafíos de los libreros.
        Hide();
        AbilityBookWindow.Open(info, null, AbilityBookWindow.CloseCurrent,
            "Cerrar el libro y volver al juego");
    }

    private static void BuildTrapIllustration(RectTransform area)
    {
        GameObject frame = new GameObject("IlustracionCampoElectrico", typeof(RectTransform));
        frame.transform.SetParent(area, false);
        RectTransform frameRect = frame.GetComponent<RectTransform>();
        frameRect.anchorMin = Vector2.zero;
        frameRect.anchorMax = Vector2.one;
        frameRect.offsetMin = Vector2.zero;
        frameRect.offsetMax = Vector2.zero;

        Image background = frame.AddComponent<Image>();
        background.sprite = BookPageSpriteFactory.PlayFrame;
        background.color = new Color(1f, 1f, 1f, 0.72f);
        background.raycastTarget = false;

        GameObject ring = new GameObject("Alcance", typeof(RectTransform));
        ring.transform.SetParent(frame.transform, false);
        RectTransform ringRect = ring.GetComponent<RectTransform>();
        ringRect.anchorMin = ringRect.anchorMax = new Vector2(0.5f, 0.55f);
        ringRect.pivot = new Vector2(0.5f, 0.5f);
        ringRect.anchoredPosition = Vector2.zero;
        ringRect.sizeDelta = new Vector2(240f, 240f);
        Image ringImage = ring.AddComponent<Image>();
        ringImage.sprite = ElectrifyingTrapSpriteFactory.ActiveField;
        ringImage.color = new Color(0.34f, 0.7f, 0.9f, 0.76f);
        ringImage.raycastTarget = false;

        GameObject device = new GameObject("Generador", typeof(RectTransform));
        device.transform.SetParent(frame.transform, false);
        RectTransform deviceRect = device.GetComponent<RectTransform>();
        deviceRect.anchorMin = deviceRect.anchorMax = new Vector2(0.5f, 0.55f);
        deviceRect.pivot = new Vector2(0.5f, 0.5f);
        deviceRect.anchoredPosition = Vector2.zero;
        deviceRect.sizeDelta = new Vector2(78f, 78f);
        Image deviceImage = device.AddComponent<Image>();
        deviceImage.sprite = ElectrifyingTrapSpriteFactory.Device;
        deviceImage.preserveAspect = true;
        deviceImage.raycastTarget = false;

        GameObject caption = new GameObject("Leyenda", typeof(RectTransform));
        caption.transform.SetParent(frame.transform, false);
        RectTransform captionRect = caption.GetComponent<RectTransform>();
        captionRect.anchorMin = new Vector2(0.5f, 0f);
        captionRect.anchorMax = new Vector2(0.5f, 0f);
        captionRect.pivot = new Vector2(0.5f, 0f);
        captionRect.anchoredPosition = new Vector2(0f, 24f);
        captionRect.sizeDelta = new Vector2(250f, 28f);
        Text captionText = caption.AddComponent<Text>();
        captionText.font = UiFont.Pixel;
        captionText.fontSize = 13;
        captionText.fontStyle = FontStyle.Bold;
        captionText.alignment = TextAnchor.MiddleCenter;
        captionText.color = AbilityBookWindow.Ink;
        captionText.text = "CAMPO ELÉCTRICO · RADIO 3 CELDAS";
        captionText.raycastTarget = false;
    }

    private Button BuildButton(Transform parent, string name, Vector2 position, Vector2 size,
        string label, UnityEngine.Events.UnityAction action, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = obj.AddComponent<Image>();
        image.sprite = UIPanelFactory.RoundedWhite();
        image.type = Image.Type.Sliced;
        image.color = color;
        Button button = obj.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);

        GameObject textObj = new GameObject("Texto", typeof(RectTransform));
        textObj.transform.SetParent(obj.transform, false);
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(3f, 2f);
        textRect.offsetMax = new Vector2(-3f, -2f);
        Text text = textObj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = 13;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = label;
        text.raycastTarget = false;
        return button;
    }

    private void BuildText(Transform parent, string name, Vector2 position, Vector2 size,
        string value, int fontSize, Color color, FontStyle fontStyle, out Text text)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        text = obj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.text = value;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
    }

    private void Hide()
    {
        if (root != null) root.SetActive(false);
        owner = null;
        if (ownsInputLock)
        {
            PlayerInputLock.Release();
            ownsInputLock = false;
        }
    }

    private void OnDestroy()
    {
        if (ownsInputLock) PlayerInputLock.Release();
        ownsInputLock = false;
        if (instance == this) instance = null;
    }
}
