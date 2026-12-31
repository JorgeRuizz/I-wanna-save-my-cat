using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Panel del jugador, el Centro, la ronda y las flechas. Las cuatro filas
/// usan los mismos iconos de la tienda y el selector. El valor numérico
/// se lee sobre metal oscuro, sin tapar la parte de la barra que se vacía.
///
/// Se arma 100% por código en `Awake()` — mismo patrón que
/// `QuickShopBar`/`LevelTimerDisplay`; `Shop.Start()` agrega este
/// componente solo si no existe. Los objetos viejos NO se destruyen, solo
/// se desactivan (`HideOldHud`) — si el día de mañana se quiere volver
/// atrás, alcanza con desactivar este componente y reactivarlos a mano.
/// </summary>
public class TopHud : MonoBehaviour
{
    internal static RectTransform ShopButtonRect { get; private set; }

    /// <summary>El recuadro del panel de arriba a la izquierda: los botones,
    /// los corazones y las flechas.
    ///
    /// Lo expone para quien tenga que ponerse al lado. Se da el RECTANGULO y
    /// no su posicion porque el panel se mide solo —tiene un
    /// `ContentSizeFitter`, asi que crece con sus filas— y quien se le cuelgue
    /// necesita saber tambien cuanto mide.</summary>
    internal static RectTransform PanelRect { get; private set; }
    [Header("Referencias (se autocompletan solas si las dejás en None)")]
    [SerializeField] private Shop shop;
    [SerializeField] private RoundManager roundManager;
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private LevelExitDoor levelExitDoor;
    [SerializeField] private PlayerAttack playerAttack;
    [SerializeField] private Health playerHealth;
    [SerializeField] private Health energyCenterHealth;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private string energyCenterTag = "EnergyCenter";

    [Header("Dónde cuelga — mismo espacio local que usaba 'Player HUD' (retrato incluido, que NO se toca)")]
    [SerializeField] private string hudParentName = "Player HUD";
    [SerializeField] private Vector2 anchoredPosition = new Vector2(10f, -58f);

    private const int IconSize = 22;

    [Header("Tamaños")]
    [Tooltip("Ancho de cada fila. El panel le suma 6 de padding por lado, así que el ancho TOTAL del HUD es esto + 12 = 137, el mismo que el del minimapa (Minimap.viewSize). Los dos están anclados en x=10, así que con el mismo total quedan alineados por los dos bordes. Si cambiás uno, cambiá el otro.")]
    [SerializeField] private float barWidth = 125f;
    [SerializeField] private float barHeight = 18f;
    [SerializeField] private float rowSpacing = 4f;
    [SerializeField] private int buttonSize = 32;

    [Tooltip("Color del tilde que aparece sobre la tele cuando el efecto está prendido.")]
    [SerializeField] private Color crtCheckColor = new Color(0.35f, 0.95f, 0.4f);
    // El mismo valor que `AbilityToggleCheck.Green`. Esta escrito y no
    // tomado de alla porque es un campo del Inspector y tiene que poder
    // tocarse desde ahi; el simulador compara los dos para que no se
    // separen.

    private struct BarParts
    {
        public Image icon;
        public Image fill;
        public Text text;
        public GameObject row;
    }

    private GameObject playerRow;
    private GameObject energyRow;
    private GameObject roundRow;
    private GameObject ammoRow;
    private bool respawnBarsHidden;
    private bool playerRowWasActiveBeforeRespawn;
    private bool ammoRowWasActiveBeforeRespawn;

    private Image playerFill, energyFill, roundFill, ammoFill, ammoIcon;
    private ArrowType displayedArrow = ArrowType.Normal;
    private Text playerText, energyText, roundText, ammoText;

    private void Awake()
    {
        AutoFindReferences();

        Transform parent = FindHudParent();
        if (parent == null) return;

        HideOldHud();
        BuildUI(parent);
    }

    private void Start()
    {
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged.AddListener(UpdatePlayerBar);
            UpdatePlayerBar(playerHealth.CurrentHealth, playerHealth.MaxHealth);
        }

        if (energyCenterHealth != null)
        {
            energyCenterHealth.OnHealthChanged.AddListener(UpdateEnergyBar);
            energyCenterHealth.OnDamaged.AddListener(PulseOnCenterDamage);
            UpdateEnergyBar(energyCenterHealth.CurrentHealth, energyCenterHealth.MaxHealth);
        }
    }

    // ====================== EL PULSO ACUSA EL GOLPE ======================
    //
    // Pedido: "el jugador debe notar el impacto aunque este lejos del Centro y
    // no pueda ver claramente el efecto de golpe sobre el objeto del mundo".
    //
    // VA EN `OnDamaged` Y NO EN `OnHealthChanged`, y es la mitad del pedido:
    // `OnHealthChanged` tambien se dispara al CURAR al Centro (la tienda, el
    // gato, el regalo de vida maxima), y un destello rojo por recuperar vida
    // diria lo contrario de lo que paso. `OnDamaged` solo sale cuando el golpe
    // entro de verdad.
    private void PulseOnCenterDamage(int amount, Vector2 from)
    {
        if (amount <= 0) return;

        EarthPulseMini.NotifyCenterHit(
            energyCenterHealth != null ? energyCenterHealth.transform : null);
    }

    /// <summary>Suelta lo del Centro anterior. Se llama al cambiar de Centro y
    /// al destruirse el HUD, porque un listener sobre un `Health` muerto
    /// seguiria avisando de golpes que ya no son de nadie.</summary>
    private void ReleaseCenterListeners()
    {
        if (energyCenterHealth == null) return;

        energyCenterHealth.OnHealthChanged.RemoveListener(UpdateEnergyBar);
        energyCenterHealth.OnDamaged.RemoveListener(PulseOnCenterDamage);
    }

    private void OnDestroy()
    {
        if (playerHealth != null) playerHealth.OnHealthChanged.RemoveListener(UpdatePlayerBar);

        ReleaseCenterListeners();
        EarthPulseMini.ForgetCenter();
    }

    private void Update()
    {
        // Ver `crtCheck`: el estado puede cambiar sin pasar por el botón.
        if (crtCheck != null) crtCheck.enabled = CRTEffect.PhosphorOn;

        ResolveEnergyCenterLate();
        UpdateEnergyRowVisibility();

        // ====================== EL PULSO SIGUE AL CENTRO ======================
        //
        // Se le EMPUJA el estado cada cuadro en vez de escuchar `OnDied`, y es
        // a proposito: el Centro tambien revive —la tienda lo cura, el gato lo
        // levanta, el nivel lo vuelve a poner— y un evento de muerte no tiene
        // su contrario. Preguntando por la vida, morir y volver son la misma
        // linea, y el pulso se congela y se reanuda solo.
        EarthPulseMini.SetCenterAlive(energyCenterHealth != null
            && energyCenterHealth.CurrentHealth > 0);

        UpdateRoundBar();
        UpdateAmmoBar();
        UpdateRespawnBarVisibility();
    }

    /// <summary>Vuelve a buscar el Centro de Energia mientras no lo haya.
    ///
    /// HACE FALTA POR EL TECHO. `FindGameObjectWithTag` NO ve objetos apagados,
    /// y en el tutorial el Centro arranca apagado — lo prende el gato a la
    /// mitad, cuando se lo regala al jugador. Con la busqueda hecha una sola vez
    /// en el arranque, el HUD se quedaba sin Centro para siempre: la barra no
    /// aparecia nunca, ni despues del regalo.
    ///
    /// Solo busca mientras no tiene uno, asi que en un nivel normal esto corre
    /// un cuadro y nunca mas.</summary>
    private void ResolveEnergyCenterLate()
    {
        if (energyCenterHealth != null) return;

        GameObject centerObj = GameObject.FindGameObjectWithTag(energyCenterTag);
        if (centerObj == null) return;

        energyCenterHealth = centerObj.GetComponent<Health>();
        if (energyCenterHealth == null) return;

        energyCenterHealth.OnHealthChanged.AddListener(UpdateEnergyBar);
        energyCenterHealth.OnDamaged.AddListener(PulseOnCenterDamage);
        UpdateEnergyBar(energyCenterHealth.CurrentHealth, energyCenterHealth.MaxHealth);
    }

    private void AutoFindReferences()
    {
        if (shop == null) shop = GetComponent<Shop>();
        if (shop == null) shop = FindObjectOfType<Shop>();
        if (roundManager == null) roundManager = FindObjectOfType<RoundManager>();
        if (waveManager == null) waveManager = FindObjectOfType<WaveManager>();
        if (levelExitDoor == null) levelExitDoor = FindObjectOfType<LevelExitDoor>();
        if (playerAttack == null) playerAttack = FindObjectOfType<PlayerAttack>();

        if (playerHealth == null)
        {
            GameObject playerObj = GameObject.FindWithTag(playerTag);
            if (playerObj != null) playerHealth = playerObj.GetComponent<Health>();
        }

        if (energyCenterHealth == null)
        {
            GameObject centerObj = GameObject.FindGameObjectWithTag(energyCenterTag);
            if (centerObj != null) energyCenterHealth = centerObj.GetComponent<Health>();
        }
    }

    private Transform FindHudParent()
    {
        GameObject parentObj = GameObject.Find(hudParentName);
        if (parentObj != null) return parentObj.transform;

        GameObject canvasObj = GameObject.Find("Canvas");
        return canvasObj != null ? canvasObj.transform : null;
    }

    /// <summary>No destruye nada — solo apaga los GameObjects viejos (por
    /// nombre, ver el resumen de la clase) para poder volver atrás fácil
    /// si hace falta.</summary>
    private void HideOldHud()
    {
        HideByName("PlayerBarBG");
        HideByName("EnergyBarBG");
        HideByName("EnergyHealthText");
        HideByName("PlayerBarSkillLevel");
        HideByName("AmmoBarBG");
        HideByName("AmmoText");
        HideByName("CoinText");
        HideByName("Tienda");
    }

    private void HideByName(string objName)
    {
        GameObject obj = GameObject.Find(objName);
        if (obj != null) obj.SetActive(false);
    }

    private void BuildUI(Transform parent)
    {
        GameObject panelRoot = CreateUIObject("TopHud", parent);
        RectTransform panelRect = panelRoot.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        // Corrido a la derecha con el resto de la composicion (ver `HudLean`).
        panelRect.anchoredPosition = anchoredPosition + Vector2.right * HudLean.For(this);

        PanelRect = panelRect;

        Image background = panelRoot.AddComponent<Image>();
        MedievalMenuArt.Style(background, MedievalMenuArt.Panel, Color.white);
        background.pixelsPerUnitMultiplier = 2f; // El bisel ocupa cinco puntos de los seis de margen.

        VerticalLayoutGroup layout = panelRoot.AddComponent<VerticalLayoutGroup>();
        layout.spacing = rowSpacing;
        layout.padding = new RectOffset(6, 6, 6, 6);
        layout.childAlignment = TextAnchor.UpperLeft;
        // true a propósito — ver el mismo comentario en QuickShopBar: sin
        // esto el grupo no aplica el preferredWidth/Height de cada fila.
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = panelRoot.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        BuildButtonRow(panelRoot.transform);

        BarParts playerBar = BuildStatBar(panelRoot.transform, ShopStatIconFactory.Heart, BarRowSpriteFactory.Stat.Health);
        playerRow = playerBar.row;
        playerFill = playerBar.fill;
        playerText = playerBar.text;

        BarParts energyBar = BuildStatBar(panelRoot.transform, ShopStatIconFactory.CenterHeart, BarRowSpriteFactory.Stat.Core);
        energyFill = energyBar.fill;
        energyText = energyBar.text;
        energyRow = energyBar.row;

        // LA BARRA DE "RONDA" SOLO SE ESCONDE EN EL TUTORIAL.
        //
        // Se habia sacado del HUD entera, y eso fue pasarse: lo que molestaba
        // era verla en el techo, donde no hay rondas y el numero era
        // informacion falsa. En un nivel de verdad la ronda es de las pocas
        // cosas que el jugador si necesita mirar mientras pelea.
        //
        // La condicion se evalua una sola vez, al armar el HUD, y alcanza: el
        // techo y el nivel 1 son cargas de escena distintas (ver
        // `TutorialLevel`), asi que esto vuelve a correr al entrar al nivel 1.
        if (!TutorialLevel.IsActive)
        {
            BarParts roundBar = BuildStatBar(panelRoot.transform, ShopStatIconFactory.Hourglass, BarRowSpriteFactory.Stat.Round);
            roundFill = roundBar.fill;
            roundText = roundBar.text;
            roundRow = roundBar.row;
        }

        BarParts ammoBar = BuildStatBar(panelRoot.transform, ArrowSelectorIconFactory.Get(ArrowType.Normal), BarRowSpriteFactory.Stat.Ammo);
        ammoIcon = ammoBar.icon;
        ammoRow = ammoBar.row;
        ammoFill = ammoBar.fill;
        ammoText = ammoBar.text;
    }

    private void BuildButtonRow(Transform parent)
    {
        GameObject row = CreateUIObject("ButtonRow", parent);
        LayoutElement rowLayout = row.AddComponent<LayoutElement>();
        rowLayout.preferredWidth = barWidth;
        rowLayout.preferredHeight = buttonSize;

        HorizontalLayoutGroup rowGroup = row.AddComponent<HorizontalLayoutGroup>();
        rowGroup.spacing = 8f;
        rowGroup.childAlignment = TextAnchor.MiddleCenter;
        rowGroup.childControlWidth = true;
        rowGroup.childControlHeight = true;
        rowGroup.childForceExpandWidth = false;
        rowGroup.childForceExpandHeight = false;

        BuildIconButton(row.transform, AbilityHudArt.SystemIcon("Pause"), () =>
        {
            if (shop != null) shop.Open();
        });

        GameObject shopButton = BuildIconButton(row.transform, AbilityHudArt.SystemIcon("Shop"), () =>
        {
            if (shop != null) shop.OpenShop();
        });
        ShopButtonRect = shopButton != null ? shopButton.GetComponent<RectTransform>() : null;

        BuildCrtButton(row.transform);
    }

    /// <summary>El botón que prende y apaga el efecto de tele vieja.
    ///
    /// VA EN EL HUD Y NO EN UNA TECLA. Una tecla hay que saberla; un botón se
    /// ve. Y como esto no es una habilidad sino una preferencia de cómo mirar
    /// el juego, su lugar natural es al lado de los otros dos botones de
    /// sistema (la pausa y la Tienda), no entre las habilidades.
    ///
    /// EL TILDE VERDE ES TODO EL ESTADO. Un botón que hace lo mismo al
    /// apretarlo dos veces tiene que decir en cuál de los dos estados está, o
    /// el jugador lo aprieta a ciegas. Con el tilde, el ícono solo significa
    /// "apagado" y el ícono con tilde "prendido" — sin texto, sin color de
    /// fondo que compita con el resto de la fila.</summary>
    private void BuildCrtButton(Transform parent)
    {
        GameObject buttonObj = BuildIconButton(parent, AbilityHudArt.SystemIcon("CRT"),
            CRTEffect.Toggle);

        if (buttonObj == null) return;

        // El tilde lo arma `AbilityToggleCheck.Mark`, que es la UNICA del
        // proyecto que lo dibuja. No es que esto reuse aquello: las
        // habilidades de interruptor piden "el mismo tilde que la tele", y la
        // forma de que siga siendo el mismo dentro de seis meses es que no
        // haya dos. Lo que era este bloque vive ahi.
        crtCheck = AbilityToggleCheck.Mark(buttonObj.transform, buttonSize, crtCheckColor);
    }

    /// <summary>El tilde del botón de la tele. Se prende y apaga en `Update`
    /// —y no solo al apretarlo— porque el efecto también puede cambiar por
    /// otro lado (el atajo de teclado si alguien lo habilita, o el valor
    /// recordado de la partida anterior al arrancar).</summary>
    private Image crtCheck;

    /// <summary>Devuelve el botón armado para que quien lo pida pueda colgarle
    /// algo encima (ver `BuildCrtButton`, que le agrega el tilde).</summary>
    private GameObject BuildIconButton(Transform parent, Sprite icon, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObj = CreateUIObject("HudButton", parent);
        LayoutElement layoutElement = buttonObj.AddComponent<LayoutElement>();
        layoutElement.preferredWidth = buttonSize;
        layoutElement.preferredHeight = buttonSize;

        Image bg = buttonObj.AddComponent<Image>();
        bg.sprite = AbilityHudArt.Plate;
        bg.color = Color.white;

        Button button = buttonObj.AddComponent<Button>();
        button.targetGraphic = bg;
        button.onClick.AddListener(onClick);

        GameObject iconObj = CreateUIObject("Icon", buttonObj.transform);
        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        float iconDisplaySize = 24f; // Dos puntos por píxel de los glifos de sistema.
        iconRect.sizeDelta = new Vector2(iconDisplaySize, iconDisplaySize);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = icon;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        return buttonObj;
    }

    private BarParts BuildStatBar(Transform parent, Sprite icon, BarRowSpriteFactory.Stat stat)
    {
        GameObject row = CreateUIObject("StatRow", parent);
        LayoutElement rowLayout = row.AddComponent<LayoutElement>();
        rowLayout.preferredWidth = barWidth;
        rowLayout.preferredHeight = barHeight;

        // Las filas conservan su altura incluso al cambiar de flecha o de idioma.
        bool isRound = stat == BarRowSpriteFactory.Stat.Round;
        Image badge = CreateUIObject("Icon", row.transform).AddComponent<Image>();
        badge.sprite = icon;
        badge.raycastTarget = false;
        badge.preserveAspect = true;
        RectTransform badgeRect = badge.rectTransform;
        badgeRect.anchorMin = badgeRect.anchorMax = new Vector2(0f, 0.5f);
        badgeRect.anchoredPosition = new Vector2(IconSize / 2f, 0f);
        badgeRect.sizeDelta = Vector2.one * (isRound ? 20f : IconSize);

        Image slot = CreateUIObject("Slot", row.transform).AddComponent<Image>();
        AbilityHudArt.StylePlate(slot, AbilityHudArt.PlateOff, 1f);
        slot.raycastTarget = false;
        Stretch(slot.rectTransform, IconSize, 0f);

        Sprite meter = BarRowSpriteFactory.Row(stat, true);
        Image track = CreateUIObject("Track", slot.transform).AddComponent<Image>();
        track.sprite = BarRowSpriteFactory.Row(stat, false);
        track.raycastTarget = false;
        RectTransform trackRect = track.rectTransform;
        trackRect.anchorMin = trackRect.anchorMax = trackRect.pivot = new Vector2(0f, 0.5f);
        trackRect.anchoredPosition = new Vector2(4f, 0f);
        trackRect.sizeDelta = meter.rect.size;

        Image fill = CreateUIObject("Fill", track.transform).AddComponent<Image>();
        Stretch(fill.rectTransform, 0f, 0f);
        fill.sprite = meter;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.raycastTarget = false;

        Text text = CreateUIObject("Text", slot.transform).AddComponent<Text>();
        Stretch(text.rectTransform, 6f + trackRect.sizeDelta.x, 4f);
        text.font = UiFont.Pixel;
        text.fontSize = isRound ? 12 : 14;
        text.resizeTextForBestFit = true;
        text.resizeTextMaxSize = text.fontSize;
        text.resizeTextMinSize = 8;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = MedievalMenuArt.Text;
        text.raycastTarget = false;

        return new BarParts { icon = badge, fill = fill, text = text, row = row };
    }

    private static void Stretch(RectTransform rect, float left, float right)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, 0f);
        rect.offsetMax = new Vector2(-right, 0f);
    }

    private GameObject CreateUIObject(string objName, Transform parent)
    {
        GameObject obj = new GameObject(objName, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private void UpdatePlayerBar(int current, int max)
    {
        if (playerFill == null) return;

        playerFill.fillAmount = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
        if (playerText != null) playerText.text = $"{current}/{max}";
    }

    /// <summary>La fila del Centro de Energia se oculta mientras NO HAYA un
    /// Centro vivo en la escena.
    ///
    /// Hace falta por el tutorial: el techo arranca sin Centro (el gato lo
    /// regala a la mitad, ver `RooftopProps.SummonEnergyCenter`), y hasta
    /// entonces el HUD mostraba una barra azul llena de algo que el jugador
    /// todavia no tenia — o sea le contaba la vida de un objeto que no existia,
    /// y le adelantaba que iba a existir.
    ///
    /// La condicion es "hay un Centro activo", no "estamos en el tutorial": asi
    /// vale tambien para cualquier momento futuro en que se pueda quedar sin
    /// Centro, y no hay que acordarse de nada.</summary>
    private void UpdateEnergyRowVisibility()
    {
        if (energyRow == null) return;

        bool hasCenter = energyCenterHealth != null
            && energyCenterHealth.gameObject.activeInHierarchy
            && energyCenterHealth.CurrentHealth > 0;

        if (energyRow.activeSelf != hasCenter) energyRow.SetActive(hasCenter);
    }

    /// <summary>Durante la reaparición con el gato y los segundos de inmunidad
    /// posteriores, oculta las filas de barras para despejar la pantalla. Los
    /// botones de pausa/tienda siguen visibles. Las filas de Centro y ronda se
    /// vuelven a calcular con sus reglas normales antes de restaurarse.</summary>
    private void UpdateRespawnBarVisibility()
    {
        bool shouldHide = RespawnCatCinematic.IsPlaying
            || RespawnImmunity.IsActiveFor(playerHealth);

        if (shouldHide)
        {
            if (!respawnBarsHidden)
            {
                playerRowWasActiveBeforeRespawn = playerRow != null && playerRow.activeSelf;
                ammoRowWasActiveBeforeRespawn = ammoRow != null && ammoRow.activeSelf;
                respawnBarsHidden = true;
            }

            SetRowActive(playerRow, false);
            SetRowActive(energyRow, false);
            SetRowActive(roundRow, false);
            SetRowActive(ammoRow, false);
            return;
        }

        if (!respawnBarsHidden) return;

        SetRowActive(playerRow, playerRowWasActiveBeforeRespawn);
        SetRowActive(ammoRow, ammoRowWasActiveBeforeRespawn);
        respawnBarsHidden = false;
    }

    private static void SetRowActive(GameObject row, bool active)
    {
        if (row != null && row.activeSelf != active) row.SetActive(active);
    }

    private void UpdateEnergyBar(int current, int max)
    {
        if (energyFill == null) return;

        energyFill.fillAmount = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
        if (energyText != null) energyText.text = $"{current}/{max}";
    }

    private void UpdateRoundBar()
    {
        if (roundRow == null) return;

        if (levelExitDoor == null) levelExitDoor = FindObjectOfType<LevelExitDoor>();
        if (levelExitDoor != null && levelExitDoor.RiftConfigurationReady)
        {
            bool shouldShow = levelExitDoor.HasRiftProgress;
            if (roundRow.activeSelf != shouldShow) roundRow.SetActive(shouldShow);
        }

        if (roundFill == null || roundManager == null) return;

        if (roundText != null)
        {
            string label = GameLanguage.IsEnglish ? "Round" : "Ronda";
            roundText.text = $"{label} {roundManager.CurrentRound}/{roundManager.TotalRounds}";
        }

        if (waveManager != null)
        {
            int total = waveManager.RoundTotalEnemyHealth;
            roundFill.fillAmount = total > 0 ? Mathf.Clamp01((float)waveManager.DamageDealtThisRound / total) : 0f;
        }
    }

    /// <summary>Mismo criterio que `PlayerAttack.UpdateSharedAmmoBar`: cuando
    /// está equipada una flecha especial muestra SU cantidad (sin tope real,
    /// la barra se ve llena con 1 o más y vacía en 0); con la normal
    /// equipada muestra actual/tope de verdad.</summary>
    private void UpdateAmmoBar()
    {
        if (ammoFill == null) return;

        ArrowType type = playerAttack != null ? playerAttack.EquippedType : PlayerAmmo.EquippedType;
        if (ammoIcon != null && displayedArrow != type)
        {
            ammoIcon.sprite = ArrowSelectorIconFactory.Get(type);
            displayedArrow = type;
        }
        int current = PlayerAmmo.GetAmmo(type);

        if (type == ArrowType.Normal)
        {
            int max = playerAttack != null ? playerAttack.MaxAmmo : 20;
            ammoFill.fillAmount = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
            if (ammoText != null) ammoText.text = $"{current}/{max}";
        }
        else
        {
            ammoFill.fillAmount = current > 0 ? 1f : 0f;
            if (ammoText != null) ammoText.text = $"{current}";
        }
    }
}
