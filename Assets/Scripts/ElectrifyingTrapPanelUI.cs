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

    /// <summary>Las medidas de la ventana. Están juntas porque se miran
    /// entre ellas: el ancho del contenido sale del ancho del panel menos sus
    /// márgenes, y el alto tiene que dar para las ocho filas más el pie con la
    /// ilustración.</summary>
    private const float PanelWidth = 440f;

    private const float PanelHeight = 430f;

    private const float SideMargin = 22f;

    private const float ContentWidth = PanelWidth - SideMargin * 2f;

    private const float TopMargin = 16f;

    /// <summary>El aire entre dos filas. Un solo número: si mañana la ventana
    /// se siente apretada, se cambia acá y se mueve todo junto.</summary>
    private const float RowGap = 10f;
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
        GameplayTimeScale.RequestPause(this);
        GameplayHudHider.HideForModal(root, this);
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
        panelRect.sizeDelta = new Vector2(PanelWidth, PanelHeight);

        Image background = root.AddComponent<Image>();
        background.sprite = UIPanelFactory.RoundedWhite();
        background.type = Image.Type.Sliced;
        background.color = new Color(0.055f, 0.06f, 0.1f, 0.97f);

        // ====================== UNA FILA DEBAJO DE LA OTRA ======================
        //
        // Pedido: "la interfaz de la trampa electrificante no se entiende:
        // tiene todo amontonado en vertical botones sobre textos y viceversa".
        //
        // Y estaba mal de origen, no apretado: `BuildText` y `BuildButton`
        // anclan arriba con pivote arriba, o sea que la Y cuenta HACIA ABAJO y
        // tiene que ser negativa. El bloque de controles pasaba 0, 40, 72, 110
        // y 145 en POSITIVO, así que cada control se dibujaba por encima del
        // borde superior de su propio grupo — uno sobre otro y encima de los
        // textos de arriba. El "Saldo" tampoco entraba: empezaba en -107
        // cuando el "Estado" llegaba hasta -126.
        //
        // Ahora las filas se apilan con un solo recorrido de arriba hacia
        // abajo y una separación que no se escribe a mano: cada fila sabe
        // dónde termina la anterior (ver `Row`). Así no hay dos números que
        // puedan quedar desalineados entre sí.
        float y = -TopMargin;

        y = Row(root.transform, y, 34f, (fila, alto) =>
            BuildText(root.transform, "Título", new Vector2(0f, fila),
                new Vector2(320f, alto), "TRAMPA ELECTRIFICANTE", 19,
                new Color(1f, 0.82f, 0.32f), FontStyle.Bold, out _));

        y = Row(root.transform, y, 46f, (fila, alto) =>
            BuildText(root.transform, "Estado", new Vector2(0f, fila),
                new Vector2(ContentWidth, alto), "", 15, Color.white,
                FontStyle.Normal, out statusText));

        y = Row(root.transform, y, 24f, (fila, alto) =>
            BuildText(root.transform, "Saldo", new Vector2(0f, fila),
                new Vector2(ContentWidth, alto), "", 14,
                new Color(0.72f, 0.9f, 1f), FontStyle.Normal, out walletText));

        // Un poco mas de aire antes de los controles: separa "lo que pasa" de
        // "lo que puedo hacer".
        y -= RowGap;

        controlsRoot = new GameObject("Controles", typeof(RectTransform));
        controlsRoot.transform.SetParent(root.transform, false);
        RectTransform controlsRect = controlsRoot.GetComponent<RectTransform>();

        // El grupo cubre el panel entero y no mueve nada: existe solo para
        // poder apagar los controles de una vez (ver `Show`). Antes tenia su
        // propio tamanio y su propio pivote, y eso era la mitad del enredo.
        controlsRect.anchorMin = Vector2.zero;
        controlsRect.anchorMax = Vector2.one;
        controlsRect.offsetMin = Vector2.zero;
        controlsRect.offsetMax = Vector2.zero;

        y = Row(controlsRoot.transform, y, 22f, (fila, alto) =>
            BuildText(controlsRoot.transform, "Elige cantidad", new Vector2(0f, fila),
                new Vector2(ContentWidth, alto), "DEPÓSITO · 1 MONEDA = 1 CARGA", 13,
                new Color(0.85f, 0.82f, 0.72f), FontStyle.Normal, out _));

        // Los tres de la cantidad, en UNA fila y centrados: son la misma
        // decisión tomada tres veces, no tres decisiones.
        y = Row(controlsRoot.transform, y, 32f, (fila, alto) =>
        {
            BuildButton(controlsRoot.transform, "Depositar 1",
                new Vector2(-102f, fila), new Vector2(84f, alto),
                "1", () => SelectDeposit(1), new Color(0.2f, 0.34f, 0.36f));
            BuildButton(controlsRoot.transform, "Depositar 10",
                new Vector2(-10f, fila), new Vector2(84f, alto),
                "10", () => SelectDeposit(10), new Color(0.2f, 0.34f, 0.36f));
            BuildButton(controlsRoot.transform, "Depositar todo",
                new Vector2(92f, fila), new Vector2(104f, alto),
                "TODO", () => SelectDeposit(int.MaxValue), new Color(0.2f, 0.34f, 0.36f));
        });

        // La cuenta y el botón que la cobra, uno al lado del otro: leer
        // "A depositar: 10" y apretar "CONFIRMAR" es un solo gesto.
        y = Row(controlsRoot.transform, y, 34f, (fila, alto) =>
        {
            BuildText(controlsRoot.transform, "Cantidad", new Vector2(-114f, fila),
                new Vector2(160f, alto), "", 13, Color.white, FontStyle.Normal,
                out amountText);

            Button confirm = BuildButton(controlsRoot.transform, "Confirmar depósito",
                new Vector2(78f, fila), new Vector2(196f, alto),
                "CONFIRMAR DEPÓSITO", ConfirmDeposit, new Color(0.28f, 0.48f, 0.3f));
            confirmDepositButton = confirm;
            confirmDepositLabel = confirm.GetComponentInChildren<Text>();
        });

        y -= RowGap;

        y = Row(controlsRoot.transform, y, 38f, (fila, alto) =>
            BuildButton(controlsRoot.transform, "Interruptor", new Vector2(0f, fila),
                new Vector2(300f, alto), "ENCENDER / APAGAR", () =>
                {
                    if (owner != null && owner.TryGetStatus(out ElectrifyingTrapRecord record))
                        owner.SetPoweredFromPanel(!record.powered);
                    RefreshContents();
                }, new Color(0.28f, 0.42f, 0.58f)));

        y = Row(controlsRoot.transform, y, 32f, (fila, alto) =>
            BuildButton(controlsRoot.transform, "Libro informativo", new Vector2(0f, fila),
                new Vector2(280f, alto), "ABRIR LIBRO INFORMATIVO",
                OpenInformationalBook, new Color(0.38f, 0.28f, 0.48f)));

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
            || CatDialogue.IsActive || DialogueBox.IsOpen || SaveSlotPanel.IsOpen)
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

    /// <summary>Coloca una fila y devuelve dónde empieza la siguiente.
    ///
    /// Es lo único que sabe de separaciones: las filas no se escriben con su
    /// Y, se encadenan. Un contenido que crece de alto corre a los de abajo
    /// solo, en vez de superponerse.</summary>
    private static float Row(Transform parent, float top, float height,
        System.Action<float, float> build)
    {
        build(top, height);

        return top - height - RowGap;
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
        GameplayHudHider.Show(this);
        GameplayTimeScale.Release(this);
        owner = null;
        if (ownsInputLock)
        {
            PlayerInputLock.Release();
            ownsInputLock = false;
        }
    }

    private void OnDestroy()
    {
        GameplayHudHider.Show(this);
        GameplayTimeScale.Release(this);
        if (ownsInputLock) PlayerInputLock.Release();
        ownsInputLock = false;
        if (instance == this) instance = null;
    }
}
