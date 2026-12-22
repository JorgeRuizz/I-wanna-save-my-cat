using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD superior rediseñado — mismo estilo que `QuickShopBar` (ícono
/// generado por código, recuadro oscuro, borde sutil): vida del jugador,
/// vida del Centro de Energía, progreso de la ronda actual y munición, más
/// dos botones chicos (Pausa / Tienda directa) a un lado. A pedido del
/// usuario — reemplaza las barras planas de siempre (`PlayerBarBG`,
/// `EnergyBarBG`/`EnergyHealthText`, `PlayerBarSkillLevel` — que a pesar del
/// nombre es la barra de ronda, ver `RoundProgressUI`—, `AmmoBarBG`/
/// `AmmoText`) y el botón viejo "Tienda" (que en realidad abre el MENÚ, ver
/// su OnClick → `Shop.Open`), y quita el texto de monedas de arriba
/// (`CoinText`) porque `QuickShopBar` ya muestra las monedas abajo.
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

    [Header("Tamaños")]
    [SerializeField] private int iconSize = 20;
    [Tooltip("Ancho de cada fila. El panel le suma 6 de padding por lado, así que el ancho TOTAL del HUD es esto + 12 = 137, el mismo que el del minimapa (Minimap.viewSize). Los dos están anclados en x=10, así que con el mismo total quedan alineados por los dos bordes. Si cambiás uno, cambiá el otro.")]
    [SerializeField] private float barWidth = 125f;
    [SerializeField] private float barHeight = 18f;
    [SerializeField] private float rowSpacing = 4f;
    [SerializeField] private int buttonSize = 32;

    [Header("Colores")]
    [SerializeField] private Color panelBackgroundColor = new Color(0.05f, 0.05f, 0.08f, 0.55f);
    [SerializeField] private Color trackColor = new Color(0.1f, 0.1f, 0.14f, 0.9f);
    [SerializeField] private Color playerHpColor = new Color(0.85f, 0.2f, 0.25f);
    [SerializeField] private Color energyHpColor = new Color(0.2f, 0.75f, 0.85f);
    [SerializeField] private Color roundColor = new Color(0.65f, 0.55f, 0.95f);
    [SerializeField] private Color ammoColor = new Color(0.9f, 0.75f, 0.2f);
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color buttonBackgroundColor = new Color(0.12f, 0.12f, 0.17f, 0.95f);
    [SerializeField] private Color pauseIconColor = Color.white;
    [SerializeField] private Color shopIconColor = new Color(0.9f, 0.72f, 0.25f);

    [Tooltip("Color del ícono de la tele vieja (el botón que prende el efecto CRT). Gris claro a propósito: es un botón de sistema, no una habilidad, así que no compite por atención con los de colores.")]
    [SerializeField] private Color crtIconColor = new Color(0.82f, 0.84f, 0.88f);

    [Tooltip("Color del tilde que aparece sobre la tele cuando el efecto está prendido.")]
    [SerializeField] private Color crtCheckColor = new Color(0.35f, 0.95f, 0.4f);
    // El mismo valor que `AbilityToggleCheck.Green`. Esta escrito y no
    // tomado de alla porque es un campo del Inspector y tiene que poder
    // tocarse desde ahi; el simulador compara los dos para que no se
    // separen.

    private struct BarParts
    {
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

    private Image playerFill, energyFill, roundFill, ammoFill;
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
            UpdateEnergyBar(energyCenterHealth.CurrentHealth, energyCenterHealth.MaxHealth);
        }
    }

    private void OnDestroy()
    {
        if (playerHealth != null) playerHealth.OnHealthChanged.RemoveListener(UpdatePlayerBar);
        if (energyCenterHealth != null) energyCenterHealth.OnHealthChanged.RemoveListener(UpdateEnergyBar);
    }

    private void Update()
    {
        // Ver `crtCheck`: el estado puede cambiar sin pasar por el botón.
        if (crtCheck != null) crtCheck.enabled = CRTEffect.PhosphorOn;

        ResolveEnergyCenterLate();
        UpdateEnergyRowVisibility();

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
        panelRect.anchoredPosition = anchoredPosition;

        PanelRect = panelRect;

        Image background = panelRoot.AddComponent<Image>();
        background.color = panelBackgroundColor;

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

        BarParts playerBar = BuildStatBar(panelRoot.transform, QuickShopIconFactory.Heart(iconSize, playerHpColor), playerHpColor, HeartRow());
        playerRow = playerBar.row;
        playerFill = playerBar.fill;
        playerText = playerBar.text;

        BarParts energyBar = BuildStatBar(panelRoot.transform, QuickShopIconFactory.Heart(iconSize, energyHpColor), energyHpColor, HeartRow());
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
            BarParts roundBar = BuildStatBar(panelRoot.transform, QuickShopIconFactory.Hourglass(iconSize, roundColor), roundColor, RoundRow());
            roundFill = roundBar.fill;
            roundText = roundBar.text;
            roundRow = roundBar.row;
        }

        BarParts ammoBar = BuildStatBar(panelRoot.transform, QuickShopIconFactory.ArrowUp(iconSize, ammoColor), ammoColor, AmmoRow());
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
        rowGroup.spacing = 6f;
        rowGroup.childAlignment = TextAnchor.MiddleLeft;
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
        float iconDisplaySize = buttonSize * 0.6f;
        iconRect.sizeDelta = new Vector2(iconDisplaySize, iconDisplaySize);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = icon;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        return buttonObj;
    }

    /// <summary>Arma una fila del panel: ícono + barra.
    ///
    /// `rowSprite` le da forma: una fila del ícono de lo que mide, en vez de
    /// un rectángulo liso (ver `BarRowSpriteFactory`). NO cambia cómo funciona:
    /// sigue siendo un 0–100% continuo, lo único distinto es la silueta del
    /// relleno.
    ///
    /// Va como parámetro y cada barra pasa el SUYO porque la gracia es
    /// justamente que cada una se vea de lo que mide: corazones la vida,
    /// flechas la munición, bloques las rondas. Una sola forma compartida sería
    /// volver a tener tres rectángulos iguales de distinto color.</summary>
    /// <summary>Las tres filas: corazones para la vida, bloques para las
    /// rondas, flechas para la municion. Se piden a `BarRowSpriteFactory`, que
    /// estampa el icono que ya existe en vez de redibujarlo.</summary>
    private Sprite HeartRow()
    {
        return BarRowSpriteFactory.Row("corazones", HeartSpriteFactory.Build(16, Color.white, Color.white), 16);
    }

    private Sprite RoundRow()
    {
        return BarRowSpriteFactory.Row("rondas", QuickShopIconFactory.Block(9, Color.white), 9);
    }

    private Sprite AmmoRow()
    {
        return BarRowSpriteFactory.Row("flechas", QuickShopIconFactory.ArrowUp(11, Color.white), 11);
    }

    private BarParts BuildStatBar(Transform parent, Sprite icon, Color fillColor, Sprite rowSprite = null)
    {
        GameObject row = CreateUIObject("StatRow", parent);

        LayoutElement rowLayout = row.AddComponent<LayoutElement>();
        rowLayout.preferredWidth = barWidth;
        rowLayout.preferredHeight = barHeight;

        HorizontalLayoutGroup rowGroup = row.AddComponent<HorizontalLayoutGroup>();
        rowGroup.spacing = 6f;
        rowGroup.childAlignment = TextAnchor.MiddleLeft;
        // true a propósito — mismo motivo que en QuickShopBar/BuildButtonRow:
        // sin esto el grupo no aplica el preferredWidth/Height de Icon/Track.
        rowGroup.childControlWidth = true;
        rowGroup.childControlHeight = true;
        rowGroup.childForceExpandWidth = false;
        rowGroup.childForceExpandHeight = false;

        GameObject iconObj = CreateUIObject("Icon", row.transform);
        LayoutElement iconLayout = iconObj.AddComponent<LayoutElement>();
        iconLayout.preferredWidth = iconSize;
        iconLayout.preferredHeight = iconSize;
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = icon;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        GameObject trackObj = CreateUIObject("Track", row.transform);
        LayoutElement trackLayout = trackObj.AddComponent<LayoutElement>();
        trackLayout.preferredWidth = barWidth - iconSize - 6f;
        trackLayout.preferredHeight = barHeight;
        Image trackImg = trackObj.AddComponent<Image>();
        trackImg.color = trackColor;

        // EL FONDO SON LOS MISMOS CORAZONES, EN OSCURO. Es lo que hace que la
        // fila entera se vea siempre —llena o vacía— y que lo único que cambie
        // sea cuánto está pintado. Con un fondo rectangular, al bajar la vida
        // se vería un rectángulo oscuro asomando detrás de los corazones, y el
        // dibujo se rompería justo cuando más se lo mira.
        if (rowSprite != null)
        {
            trackImg.sprite = rowSprite;
            trackImg.type = Image.Type.Simple;
            trackImg.preserveAspect = false;
        }

        GameObject fillObj = CreateUIObject("Fill", trackObj.transform);
        RectTransform fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        Image fillImg = fillObj.AddComponent<Image>();
        fillImg.color = fillColor;
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImg.fillAmount = 1f;
        fillImg.raycastTarget = false;

        // Y el relleno, los mismos corazones del color de la barra. `Filled`
        // horizontal los recorta por la izquierda, así que a media vida se ve
        // media fila pintada —cortando un corazón por el medio si hace falta—,
        // que es exactamente lo pedido: no se pierden corazones, baja el área.
        if (rowSprite != null)
        {
            fillImg.sprite = rowSprite;
            fillImg.preserveAspect = false;
        }

        GameObject textObj = CreateUIObject("Text", trackObj.transform);
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        Text text = textObj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = 12;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = textColor;
        text.raycastTarget = false;
        Outline outline = textObj.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        outline.effectDistance = new Vector2(1f, -1f);

        return new BarParts { fill = fillImg, text = text, row = row };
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

        if (roundText != null) roundText.text = $"Ronda {roundManager.CurrentRound}/{roundManager.TotalRounds}";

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
        int current = GetAmmoForType(type);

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

    private static int GetAmmoForType(ArrowType type)
    {
        switch (type)
        {
            case ArrowType.Fuego: return PlayerAmmo.FireAmmo;
            case ArrowType.Veneno: return PlayerAmmo.PoisonAmmo;
            case ArrowType.Explosiva: return PlayerAmmo.ExplosiveAmmo;
            case ArrowType.Rayo: return PlayerAmmo.LightningAmmo;
            case ArrowType.Hielo: return PlayerAmmo.IceAmmo;
            case ArrowType.Perforante: return PlayerAmmo.PiercingAmmo;
            case ArrowType.Viento: return PlayerAmmo.WindAmmo;
            case ArrowType.Vortice: return PlayerAmmo.VortexAmmo;
            case ArrowType.Luz: return PlayerAmmo.LightAmmo;
            case ArrowType.Telarana: return PlayerAmmo.WebAmmo;
            case ArrowType.Espejismo: return PlayerAmmo.MirageAmmo;
            default: return PlayerAmmo.CurrentAmmo;
        }
    }
}
