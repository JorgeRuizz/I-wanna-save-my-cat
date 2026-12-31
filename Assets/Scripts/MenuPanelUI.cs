using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Estiliza y acomoda el mismo panel de pausa y derrota en escritorio y táctil.</summary>
public class MenuPanelUI : MonoBehaviour
{
    [SerializeField] private string menuPanelName = "MenuPanel";
    [SerializeField] private string titleName = "SettingsText";
    [SerializeField] private string statsName = "GameOverPanel";
    [Tooltip("Fila de \"cómo perdiste\" dentro de los stats — se esconde sola en una pausa normal y aparece solo en el game over.")]
    [SerializeField] private string causeRowName = "ComoPerdiste";

    [Header("Botón \"Comprar ronda\"")]
    [SerializeField] private string buyRespawnButtonName = "BuyRespawnButton";
    [SerializeField] private string buyRespawnLockIconName = "Image";
    [SerializeField] private string buyRespawnCostName = "Cost Text (1)";
    [SerializeField] private Color lockColor = new Color(0.95f, 0.82f, 0.35f);
    [SerializeField] private Color checkColor = new Color(0.45f, 0.95f, 0.5f);
    [SerializeField] private float costRightInset = 8f;
    [Tooltip("Ancho reservado para el precio en el borde derecho. La etiqueta del botón se corta justo antes de acá, así que nunca puede encimarse con el número.")]
    [SerializeField] private float costReservedWidth = 54f;
    [Tooltip("Mismo tamaño que los números del resumen de partida (ver StyleStats/GameOverStats en la escena, fontSize 16) — antes era más chico (12) \"porque es el dato secundario\", pero terminó siendo tan chico que no se alcanzaba a leer la cifra. Legible primero, jerarquía después.")]
    [SerializeField] private int costFontSize = 16;
    [SerializeField] private string buyRespawnLabelName = "Texto";
    [Tooltip("Dónde empieza la etiqueta, después del candado/check (que va a 14 y mide 22).")]
    [SerializeField] private float buyRespawnLabelLeftInset = 52f;
    [Tooltip("Hasta dónde puede achicarse sola la etiqueta si el texto no entra en la franja que le queda.")]
    [SerializeField] private int buyRespawnLabelMinFontSize = 10;
    [Tooltip("Entre estos dos colores pulsa el borde del botón mientras SÍ se puede comprar — para que se note de lejos que ya está disponible, sin tener que fijarse en el candado/check.")]
    [SerializeField] private Color unlockedGlowLow = new Color(0.86f, 0.72f, 0.56f);
    [SerializeField] private Color unlockedGlowHigh = new Color(1f, 0.91f, 0.67f);
    [SerializeField] private float unlockedGlowSpeed = 3.2f;

    [Header("Etiquetas / stats del resumen de partida")]
    [SerializeField] private string coinsRowName = "Monedas en el suelo";
    [SerializeField] private string roundsRowName = "Rondas sobrevividas";
    [SerializeField] private string enemiesRowName = "GoblinsEliminados";
    [SerializeField] private string timeRowName = "TiempoSobrevivido";
    [Tooltip("\"Goblins Eliminados\" ahora es un contador de TODA la partida (antes se reseteaba en cada respawn) — el nombre viejo ya no describía bien qué es.")]
    [SerializeField] private string enemiesLabel = "Enemigos eliminados:";
    [Tooltip("\"Tiempo Sobrevivido\" ahora tampoco se resetea en cada respawn — es cuánto lleva la partida entera, no lo sobrevivido en este intento puntual.")]
    [SerializeField] private string timeLabel = "Tiempo de partida:";
    [SerializeField] private string maxRoundLabel = "Ronda máxima:";
    [SerializeField] private float statsCoinIconSize = 18f;
    [Tooltip("Separación entre filas de stats, dentro del VerticalLayoutGroup — ver SetupStatsLayout. Apretado a propósito: con la fila nueva de Ronda Máxima son 6 filas en vez de 5, y el bloque de stats NO tiene mucho margen libre por abajo antes de tocar el botón \"Continuar\" (que queda a una posición fija, sin layout).")]
    [SerializeField] private float statsRowSpacing = 2f;
    [Tooltip("Alto de cada fila de stats — todas comparten el mismo tamaño de fuente (16), así que un alto uniforme alcanza para todas.")]
    [SerializeField] private float statsRowHeight = 22f;
    [Header("Íconos de \"Cómo perdiste\" — quién pegó y, si fue por un Centro, quién cayó")]
    [Tooltip("Alto de cada ícono de la fila. Un toque más grande que el alto de fila para que un goblin de 16px se distinga, pero no tanto como para desbordarla (el valor que traía la escena, 26, se salía y empujaba la fila de abajo).")]
    [SerializeField] private float causeIconSize = 20f;
    [Tooltip("Separación entre el ícono de quien pegó y el de quien cayó.")]
    [SerializeField] private float causeIconGap = 4f;

    [SerializeField] private float coinsValueRightInset = 8f;

    [Header("Márgenes del panel")]
    [SerializeField] private float panelScreenMargin = 14f;
    [SerializeField] private Vector2 contentPadding = new Vector2(19f, 18f);
    [SerializeField] private Vector2 statsPadding = new Vector2(12f, 8f);

    private static readonly string[] ActionNames =
    {
        "Continuar", "BuyRespawnButton", "Reset", "SiguienteNivelBoton",
        "Créditos", "Reseñas", "Exit",
    };

    private readonly List<RectTransform> actions = new List<RectTransform>();
    private readonly List<RectTransform> socialTabs = new List<RectTransform>();

    private void Awake()
    {
        GameObject canvasObj = GameObject.Find("Canvas");
        GameObject menuPanelObj = canvasObj != null ? FindInactive(canvasObj.transform, menuPanelName) : null;
        if (menuPanelObj == null) return;

        menuPanel = menuPanelObj;

        // Esta escena no tiene una pantalla de inicio separada. La opción se
        // agrega al menú ya existente antes de aplicar estilos y apilar la fila.
        ProjectCreditsMenu.EnsureMenuButton(menuPanelObj);

        // Ver `ForceReadableText`: el negro de la escena no se lee sobre el gris
        // del panel, y menos todavía con el filtro de tele encima.
        ForceReadableText(menuPanelObj);

        StylePanelBackground(menuPanelObj);
        StyleTitle(menuPanelObj);
        ProjectReviewsMenu.AttachMenuButton(menuPanelObj);
        StyleButtons(menuPanelObj);
        StyleStats(menuPanelObj);

        StyleBuyRespawnButton(menuPanelObj);

        Transform cause = menuPanelObj.transform.Find(statsName + "/" + causeRowName);
        if (cause == null && statsRect != null) cause = statsRect.Find(causeRowName);
        if (cause != null)
        {
            causeRow = cause.gameObject;
            causeImage = cause.GetComponentInChildren<Image>(true);

            NormalizeCauseRow(cause);
        }

        // Va DESPUÉS de todo lo de arriba a propósito: clona "Rondas
        // sobrevividas" (StyleStats ya lo dejó con el texto en blanco) y
        // renombra dos etiquetas que cambiaron de sentido — todo esto tiene
        // que pasar con las filas ya en su estado final.
        RelabelStatRow(menuPanelObj, enemiesRowName, enemiesLabel);
        RelabelStatRow(menuPanelObj, timeRowName, timeLabel);
        AddMaxRoundRow(menuPanelObj);

        // Cada valor ("Text", el hijo de cada fila que escribe GameOverStats
        // o este mismo script) traía de la escena un offset Y propio y
        // distinto (pensado para cuando cada fila ocupaba un alto enorme,
        // antes del VerticalLayoutGroup de SetupStatsLayout) y alineación
        // ARRIBA-derecha en vez de MEDIO-derecha. Con las filas ahora
        // comprimidas a `statsRowHeight` (18px), esos offsets viejos
        // mandaban el número bien afuera de su fila — eso era el "números
        // desalineados hacia arriba, chocando con la fila de abajo" que se
        // reportó, y de paso inflaba la medición de `FitStatsBackdrop`
        // (contaba esos números fuera de lugar) lo suficiente como para
        // tapar "Continuar". Se normalizan TODAS acá, a mano, con un
        // esquema explícito — ninguna hereda nada de la escena.
        NormalizeStatValue(menuPanelObj, coinsRowName, coinsValueRightInset);
        NormalizeStatValue(menuPanelObj, roundsRowName, coinsValueRightInset);
        NormalizeStatValue(menuPanelObj, enemiesRowName, coinsValueRightInset);
        NormalizeStatValue(menuPanelObj, timeRowName, coinsValueRightInset);
        NormalizeStatValue(menuPanelObj, "RondaMaxima", coinsValueRightInset);

        AddStatIcon(coinsRowName, PauseMenuGlyphs.Coin);
        AddStatIcon(roundsRowName, PauseMenuGlyphs.Round);
        AddStatIcon(enemiesRowName, ShopStatIconFactory.Dagger);
        AddStatIcon(timeRowName, ShopStatIconFactory.Hourglass);
        AddStatIcon("RondaMaxima", PauseMenuGlyphs.Peak);
        AddStatIcon(causeRowName, AbilityHudArt.Get(SpecialAbilityType.RenacerAutomatico, 24));

        // El panel arranca INACTIVO (el menú recién se abre con pausa), y
        // todo lo de arriba se armó mientras estaba así — mismo motivo que
        // `ShopRowListBuilder.ForceRebuildLayout`: sin esto, el primer
        // frame real en que se ve el menú podía quedar con el layout a
        // medio calcular.
        if (statsRect != null)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(statsRect);
        }

        // La pestaña de Facebook se agrega al final para que quede por encima
        // del fondo y fuera del borde del panel, sin entrar al reflow de botones.
        ProjectCreditsMenu.EnsureFacebookButton(menuPanelObj);
        ProjectCreditsMenu.EnsureTikTokButton(menuPanelObj);
        ProjectCreditsMenu.EnsureYouTubeButton(menuPanelObj);
        CacheSocialTab("FacebookSeguir");
        CacheSocialTab("TikTokSeguir");
        CacheSocialTab("YouTubeSeguir");
        EnsureMuteButtons();
    }

    private static void ForceReadableText(GameObject menuPanelObj)
    {
        Text[] texts = menuPanelObj.GetComponentsInChildren<Text>(true);

        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] == null) continue;

            Color c = texts[i].color;

            // Rec. 601, igual que el fósforo del CRT: el ojo ve el verde mucho
            // más que el azul, así que promediar los tres por igual daría por
            // "claro" un azul que en pantalla se ve oscuro.
            float luminance = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
            if (luminance > DarkTextLuminance) continue;

            texts[i].color = new Color(1f, 1f, 1f, c.a);
        }
    }

    /// <summary>Por debajo de esto, un texto se considera demasiado oscuro para
    /// el fondo gris del panel. Ver `ForceReadableText`.</summary>
    private const float DarkTextLuminance = 0.45f;

    /// <summary>Cómo se llama, en la escena, el hijo de cada fila de stats que
    /// lleva el NÚMERO. Es el mismo nombre que ya buscan `GameOverStats` desde
    /// el Inspector y `NormalizeStatValue` acá abajo.</summary>
    private const string StatValueName = "Text";

    private void StylePanelBackground(GameObject panel)
    {
        panelRect = panel.transform as RectTransform;
        if (panelRect == null) return;

        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        Image old = panel.GetComponent<Image>();
        Image frame = AddImage(panel.transform, "PanelFrame", AbilityHudArt.PlateStretched);
        AbilityHudArt.StylePlate(frame, AbilityHudArt.PlateOn);
        frame.preserveAspect = false;
        frame.raycastTarget = old != null && old.raycastTarget;
        if (old != null) old.enabled = false;

        panelFrame = frame.rectTransform;
        panelFrame.anchorMin = panelFrame.anchorMax = panelFrame.pivot = new Vector2(0.5f, 0.5f);
        panelFrame.SetAsFirstSibling();
    }

    private void StyleBuyRespawnButton(GameObject menuPanelObj)
    {
        Transform button = menuPanelObj.transform.Find(buyRespawnButtonName);
        if (button == null) return;

        buyRespawnButton = button.GetComponent<Button>();
        buyRespawnBorder = button.GetComponent<Image>();
        // El color que `StyleButtons` le acaba de pintar es el de "bloqueado"
        // — se guarda tal cual para poder volver a él cuando se cierra la
        // ventana de "se puede comprar" (no se hardcodea de nuevo acá, así
        // nunca se puede desincronizar del array `buttons`).
        if (buyRespawnBorder != null) buyRespawnLockedBorderColor = buyRespawnBorder.color;

        Transform lockIcon = button.Find(buyRespawnLockIconName);
        if (lockIcon != null)
        {
            buyRespawnLockIcon = lockIcon.GetComponent<Image>();
            if (buyRespawnLockIcon != null)
            {
                buyRespawnLockIcon.sprite = PadlockSpriteFactory.BuildLocked(lockColor);
                buyRespawnLockIcon.color = Color.white;
                buyRespawnLockIcon.raycastTarget = false;

                // Misma posición y tamaño que los íconos generados del
                // resto de los botones (ver AddButtonIcon).
                RectTransform lockRect = lockIcon as RectTransform;
                if (lockRect != null)
                {
                    lockRect.anchorMin = new Vector2(0f, 0.5f);
                    lockRect.anchorMax = new Vector2(0f, 0.5f);
                    lockRect.pivot = new Vector2(0f, 0.5f);
                    lockRect.anchoredPosition = new Vector2(17f, 0f);
                    lockRect.sizeDelta = new Vector2(22f, 22f);
                }

                Image socket = AddImage(button, "PlacaIcono", AbilityHudArt.Plate);
                PinLeft(socket.rectTransform, 13f, 29f);
                socket.transform.SetSiblingIndex(lockIcon.GetSiblingIndex());

                // El check va en la MISMA posición/tamaño que el candado —
                // se turnan prendido/apagado en Update según
                // `buyRespawnButton.interactable`, nunca los dos a la vez.
                GameObject checkObj = new GameObject("GeneratedCheckIcon", typeof(RectTransform));
                checkObj.transform.SetParent(button, false);
                RectTransform checkRect = checkObj.GetComponent<RectTransform>();
                if (lockRect != null)
                {
                    checkRect.anchorMin = lockRect.anchorMin;
                    checkRect.anchorMax = lockRect.anchorMax;
                    checkRect.pivot = lockRect.pivot;
                    checkRect.anchoredPosition = lockRect.anchoredPosition;
                    checkRect.sizeDelta = lockRect.sizeDelta;
                }

                buyRespawnCheckIcon = checkObj.AddComponent<Image>();
                buyRespawnCheckIcon.sprite = QuickShopIconFactory.Check(22, checkColor);
                buyRespawnCheckIcon.raycastTarget = false;
                buyRespawnCheckIcon.enabled = false;
            }
        }

        Transform cost = button.Find(buyRespawnCostName);
        if (cost == null) return;

        buyRespawnCost = cost.GetComponent<Text>();
        if (buyRespawnCost == null) return;

        // A diferencia de las filas de la tienda, acá NO va monedita al lado
        // del precio: este botón ya tiene su propia etiqueta larga
        // ("COMPRAR RONDA 10") y el precio arranca donde termina ella, así
        // que cada píxel de más era un choque entre los dos. Sin moneda, el
        // número puede irse hasta el borde derecho y achicarse, que es lo
        // único que hace falta para que se entienda.
        buyRespawnCost.font = UiFont.Pixel;
        buyRespawnCost.alignment = TextAnchor.MiddleRight;
        buyRespawnCost.color = MedievalMenuArt.Gold;
        buyRespawnCost.fontStyle = FontStyle.Bold;
        buyRespawnCost.fontSize = costFontSize;
        buyRespawnCost.horizontalOverflow = HorizontalWrapMode.Overflow;
        buyRespawnCost.verticalOverflow = VerticalWrapMode.Overflow;
        buyRespawnCost.raycastTarget = false;

        RectTransform costRect = cost as RectTransform;
        if (costRect != null)
        {
            costRect.anchorMin = new Vector2(1f, 0.5f);
            costRect.anchorMax = new Vector2(1f, 0.5f);
            costRect.pivot = new Vector2(1f, 0.5f);
            costRect.anchoredPosition = new Vector2(-costRightInset, 0f);
            costRect.sizeDelta = new Vector2(costReservedWidth, 24f);
        }

        Text title = button.Find(buyRespawnLabelName)?.GetComponent<Text>();
        if (title != null)
        {
            title.font = UiFont.Pixel;
            title.color = MedievalMenuArt.Text;
        }
        FitBuyRespawnLabel(button);
    }

    /// <summary>La etiqueta del botón venía centrada sobre TODO el ancho, o
    /// sea que al crecer ("COMPRAR RONDA 10") se metía derecho abajo del
    /// precio y se leían los dos encimados. Acá se la encierra en la franja
    /// que queda libre de verdad —después del candado y antes del precio— y
    /// se la deja achicarse sola si hace falta, así no hay largo de texto ni
    /// precio que puedan volver a pisarse.</summary>
    private void FitBuyRespawnLabel(Transform button)
    {
        Transform label = button.Find(buyRespawnLabelName);
        if (label == null) return;

        RectTransform labelRect = label as RectTransform;
        if (labelRect != null)
        {
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.offsetMin = new Vector2(buyRespawnLabelLeftInset, 0f);
            labelRect.offsetMax = new Vector2(-(costRightInset + costReservedWidth), 0f);
        }

        Text labelText = label.GetComponent<Text>();
        if (labelText == null) return;

        labelText.alignment = TextAnchor.MiddleLeft;
        labelText.horizontalOverflow = HorizontalWrapMode.Wrap;
        labelText.verticalOverflow = VerticalWrapMode.Truncate;
        labelText.resizeTextForBestFit = true;
        labelText.resizeTextMinSize = buyRespawnLabelMinFontSize;
        labelText.resizeTextMaxSize = labelText.fontSize;
    }

    private const string TitleBarName = "TitleBar";
    private const string BackdropName = "StatsBackdrop";

    private RectTransform panelRect;
    private RectTransform panelFrame;
    private GameObject menuPanel;
    private RectTransform statsRect;
    private RectTransform statsBackdrop;
    private RectTransform touchViewport;
    private RectTransform touchContent;
    private ScrollRect touchScroll;
    private bool wasOpen;
    private GameObject causeRow;
    private Image causeImage;
    private Image causeVictimImage;
    private Text titleTextComponent;
    private string defaultTitle;
    private Color defaultTitleColor;
    private Text buyRespawnCost;
    private Button buyRespawnButton;
    private Image buyRespawnBorder;
    private Color buyRespawnLockedBorderColor;
    private Image buyRespawnLockIcon;
    private Image buyRespawnCheckIcon;

    private Text maxRoundValueText;

    private Vector2 ScreenInCanvasUnits()
    {
        Canvas canvas = panelRect != null
            ? panelRect.GetComponentInParent<Canvas>()
            : null;

        float scale = canvas != null ? canvas.scaleFactor : 1f;
        if (scale <= 0.0001f) scale = 1f;

        return new Vector2(Screen.width / scale, Screen.height / scale);
    }

    /// <summary>Rearma el panel para el cuadro en que se abre.
    ///
    /// ====================== LA FIRMA SE INVALIDA, Y SIN ESO ESTO NO HACÍA NADA ======================
    ///
    /// `ApplyInputLayout` se sale temprano cuando la firma no cambió, y la
    /// firma sólo mira qué botones están prendidos y si hay stats — NO mira de
    /// qué Canvas cuelga el panel. Así que al abrirse ya mudado al Canvas de
    /// encima del cristal, el único trabajo que hacía este método era resetear
    /// el scroll: el cuerpo —el reparto de los botones, el alto de las filas de
    /// stats y, en táctil, el tamaño del contenedor con su máscara— se quedaba
    /// con las medidas calculadas para el Canvas anterior.
    ///
    /// En el Game Over casi no se notaba porque ahí la firma SÍ cambia (se
    /// prende la fila de "cómo perdiste"), y eso tapaba el problema en el caso
    /// más visible. En una pausa normal abierta dos veces seguidas, no cambia
    /// nada y la firma es la misma.
    ///
    /// Poniéndola en -1 el próximo `ApplyInputLayout` no puede coincidir con
    /// ninguna firma real y rehace el cuerpo entero. Corre UNA vez por
    /// apertura, no por cuadro.</summary>
    internal void RefreshForOpen()
    {
        wasOpen = false;
        layoutSignature = -1;
        RefreshVisibleLayout();
        Canvas.ForceUpdateCanvases();
    }

    private void Update()
    {
        RefreshVisibleLayout();
    }

    private void RefreshVisibleLayout()
    {
        bool open = panelRect != null && menuPanel.activeInHierarchy;
        if (!open)
        {
            wasOpen = false;
            return;
        }

        UpdateCauseRowVisibility();
        ApplyInputLayout();
        if (touchViewport != null && touchViewport.gameObject.activeSelf)
        {
            FitTouchViewport();
            if (!wasOpen)
            {
                touchScroll.StopMovement();
                touchContent.anchoredPosition = Vector2.zero;
            }
        }
        wasOpen = true;
        UpdateBuyRespawnButtonState();

        if (maxRoundValueText != null) maxRoundValueText.text = PlayerProgress.FurthestClearedRound.ToString();
        FitToContent();
    }

    /// <summary>Solo decide candado-vs-check y el brillo del borde, leyendo
    /// `Button.interactable`, que YA es la fuente de verdad de "se puede
    /// comprar" que pone `Shop` todos los frames. (El precio se muestra
    /// siempre, y desde que se le sacó la monedita de al lado no hay nada
    /// más que prender o apagar acá.)</summary>
    private void UpdateBuyRespawnButtonState()
    {
        if (buyRespawnButton == null) return;

        bool unlocked = buyRespawnButton.interactable;

        if (buyRespawnLockIcon != null && buyRespawnLockIcon.enabled == unlocked) buyRespawnLockIcon.enabled = !unlocked;
        if (buyRespawnCheckIcon != null && buyRespawnCheckIcon.enabled != unlocked) buyRespawnCheckIcon.enabled = unlocked;

        if (buyRespawnBorder == null) return;

        if (unlocked)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * unlockedGlowSpeed);
            buyRespawnBorder.color = Color.Lerp(unlockedGlowLow, unlockedGlowHigh, pulse);
        }
        else if (buyRespawnBorder.color != buyRespawnLockedBorderColor)
        {
            buyRespawnBorder.color = buyRespawnLockedBorderColor;
        }
    }

    /// <summary>Cambia el encabezado del panel.
    ///
    /// POR QUÉ ACÁ Y NO UN CARTEL APARTE. El primer intento fue un "GAME OVER"
    /// propio, dibujado encima del panel — y quedó mal por la razón que se ve
    /// apenas aparece: el panel YA tenía un encabezado, así que había dos
    /// títulos pisándose y el de arriba tapaba las filas de abajo.
    ///
    /// Este panel es el resumen de la partida y ya sabe cuándo es un game over
    /// (es lo que decide si la fila de "Cómo perdiste" se muestra). Así que el
    /// game over no necesita interfaz nueva: necesita que la que ya existe diga
    /// otra cosa.</summary>
    public void SetHeader(string text, Color color)
    {
        if (titleTextComponent == null) return;
        if (string.IsNullOrEmpty(text))
        {
            ResetHeader();
            return;
        }

        titleTextComponent.text = GameLanguage.Translate(text);
        titleTextComponent.color = color.r > color.g + 0.15f
            ? Color.Lerp(color, MedievalMenuArt.Text, 0.42f)
            : MedievalMenuArt.Gold;
    }

    /// <summary>Devuelve el encabezado a como venía de la escena ("MENU").</summary>
    public void ResetHeader()
    {
        if (titleTextComponent == null) return;

        titleTextComponent.text = GameLanguage.Translate(defaultTitle);
        titleTextComponent.color = defaultTitleColor;
    }

    /// <summary>Los dos íconos de "Cómo perdiste": quién pegó y, cuando la
    /// partida terminó porque reventaron un Centro de Energía, también el
    /// Centro que cayó.
    ///
    /// LOS DOS JUNTOS SON LA EXPLICACIÓN. Con uno solo, la muerte por Centro
    /// mostraba un goblin y se leía "me mató ese goblin" — cuando el jugador
    /// podía estar en la otra punta del mapa sin un rasguño. Es la única muerte
    /// del juego que no se puede deducir mirando. Puestos en orden, primero el
    /// goblin y después el Centro, la fila cuenta "este goblin tiró este
    /// Centro" sin una sola palabra, que es como el resto del juego explica las
    /// cosas.</summary>
    public void SetCauseIcons(Sprite killer, Sprite victim)
    {
        if (causeImage != null)
        {
            causeImage.sprite = killer;
            causeImage.enabled = killer != null;
        }

        if (causeVictimImage != null)
        {
            causeVictimImage.sprite = victim;
            causeVictimImage.enabled = victim != null;
        }

        LayoutCauseIcons(victim != null);
    }

    /// <summary>Pone los íconos contra el borde derecho de la fila, con el
    /// mismo margen que los números de las otras filas.
    ///
    /// La fila traía de la escena una posición absoluta medida a mano, igual
    /// que los números de las otras filas antes de `NormalizeStatValue`, y con
    /// el mismo problema: se midió cuando cada fila era mucho más alta, así que
    /// el ícono quedaba fuera de su fila y empujaba a la de abajo.</summary>
    private void NormalizeCauseRow(Transform row)
    {
        Text label = row.GetComponent<Text>();
        if (label != null) label.alignment = TextAnchor.MiddleLeft;

        if (causeImage == null) return;

        causeImage.preserveAspect = true;
        causeImage.raycastTarget = false;

        causeVictimImage = BuildCauseVictimIcon(row);

        LayoutCauseIcons(false);
    }

    private Image BuildCauseVictimIcon(Transform row)
    {
        const string name = "IconoVictima";

        Transform existing = row.Find(name);
        if (existing != null) return existing.GetComponent<Image>();

        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(row, false);

        Image image = obj.AddComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.enabled = false;

        return image;
    }

    /// <summary>Acomoda uno o dos íconos pegados a la derecha.
    ///
    /// Cuando hay dos, el de quien PEGÓ va a la izquierda y el de quien CAYÓ a
    /// la derecha: se lee en el mismo orden en que se lee la frase. Cuando hay
    /// uno solo, ocupa el lugar de la derecha, así la fila se ve igual que
    /// cualquier otra del resumen.</summary>
    private void LayoutCauseIcons(bool hasVictim)
    {
        float step = causeIconSize + causeIconGap;

        if (causeImage != null)
        {
            PinCauseIcon(causeImage.rectTransform, hasVictim ? coinsValueRightInset + step : coinsValueRightInset);
        }

        if (causeVictimImage != null) PinCauseIcon(causeVictimImage.rectTransform, coinsValueRightInset);
    }

    private void PinCauseIcon(RectTransform rect, float rightInset)
    {
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.sizeDelta = new Vector2(causeIconSize, causeIconSize);
        rect.anchoredPosition = new Vector2(-rightInset, 0f);
    }

    /// <summary>"Cómo perdiste" solo tiene sentido en el game over. En una
    /// pausa normal no hay causa de muerte que mostrar, y la fila quedaba
    /// ahí ocupando lugar con la etiqueta vacía.
    ///
    /// La señal la da `GameOverStats`: en `RefreshLive` (pausa) deja el
    /// sprite de la causa en null, y en `RefreshDeathSnapshot` (game over)
    /// le pone el del enemigo que te mató. Así que no hace falta ningún
    /// estado nuevo ni tocar `GameOverStats`.</summary>
    private void UpdateCauseRowVisibility()
    {
        if (causeRow == null) return;

        bool show = (causeImage != null && causeImage.sprite != null)
            || (causeVictimImage != null && causeVictimImage.sprite != null);
        if (causeRow.activeSelf == show) return;

        causeRow.SetActive(show);

        // El VerticalLayoutGroup de `SetupStatsLayout` reapila solo todo lo
        // que quedó debajo (típicamente "Ronda Máxima") apenas esto cambia
        // — pero recién en el próximo layout pass. Se fuerza ACÁ, antes de
        // que `FitStatsBackdrop`/`FitToContent` midan este mismo frame, para
        // no medir una posición de un frame atrás.
        if (statsRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(statsRect);
    }

    /// <summary>Mide los controles interiores. Las pestañas sociales se
    /// acomodan después, ancladas por fuera del marco.</summary>
    private void FitToContent()
    {
        FitStatsBackdrop();

        bool any = false;
        float minX = 0f, maxX = 0f, minY = 0f, maxY = 0f;

        foreach (Transform child in panelRect)
        {
            if (!child.gameObject.activeSelf) continue;
            if (child.name == TitleBarName) continue;

            // Los dos botones de silencio cuelgan POR FUERA del panel, debajo
            // de las pestañas sociales: si entraran a la medida, el panel
            // crecería para taparlos.
            if (child.name == RadioMuteName || child.name == SfxMuteName) continue;

            RectTransform rect = child as RectTransform;
            if (rect == null || rect == panelFrame || socialTabs.Contains(rect)) continue;

            // Del bloque de stats se mide el fondo recién ajustado.
            if (statsRect != null && rect == statsRect)
            {
                if (statsBackdrop == null) continue;
                rect = statsBackdrop;
            }

            Accumulate(rect, ref any, ref minX, ref maxX, ref minY, ref maxY);
        }

        if (!any) return;

        Vector2 wanted = new Vector2(
            (maxX - minX) + contentPadding.x * 2f,
            (maxY - minY) + contentPadding.y * 2f);
        Vector2 available = ScreenInCanvasUnits() - Vector2.one * (panelScreenMargin * 2f);
        if (available.x <= 0f || available.y <= 0f) return;

        float socialWidth = SocialStripWidth();
        bool beside = SocialTabsFitBeside(available.x, wanted.x, socialWidth);
        float extraHeight = beside ? 0f : SocialStripHeight();

        float scale = Mathf.Min(1f, available.x / Mathf.Max(wanted.x, socialWidth),
            available.y / (wanted.y + extraHeight));
        Vector2 contentCenter = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
        Vector2 position = (-contentCenter + Vector2.up * (extraHeight * 0.5f)) * scale;
        if (beside && socialTabs.Count > 0)
        {
            float rightEdge = (wanted.x * 0.5f + socialWidth + TabMargin) * scale;
            position.x -= Mathf.Max(0f, rightEdge - available.x * 0.5f);
        }

        if ((panelRect.sizeDelta - wanted).sqrMagnitude > 0.25f) panelRect.sizeDelta = wanted;
        if ((panelRect.anchoredPosition - position).sqrMagnitude > 0.25f) panelRect.anchoredPosition = position;
        if (!Mathf.Approximately(panelRect.localScale.x, scale)) panelRect.localScale = Vector3.one * scale;

        panelFrame.anchoredPosition = contentCenter;
        panelFrame.sizeDelta = wanted;
        PlaceSocialTabs(beside, socialWidth, contentCenter, wanted);
        PlaceMuteButtons();
        RefreshRadioMute();
        RefreshSfxMute();
    }

    private void FitStatsBackdrop()
    {
        if (statsRect == null || statsBackdrop == null) return;

        bool any = false;
        float minX = 0f, maxX = 0f, minY = 0f, maxY = 0f;

        foreach (Transform child in statsRect)
        {
            if (!child.gameObject.activeSelf) continue;
            if (child.name == BackdropName) continue;

            RectTransform rect = child as RectTransform;
            if (rect == null) continue;

            AccumulateIn(statsRect, rect, ref any, ref minX, ref maxX, ref minY, ref maxY);
        }

        if (!any) return;

        statsBackdrop.sizeDelta = new Vector2(
            (maxX - minX) + statsPadding.x * 2f + StatIconGutter,
            (maxY - minY) + statsPadding.y * 2f);
        statsBackdrop.anchoredPosition = new Vector2((minX + maxX - StatIconGutter) * 0.5f, (minY + maxY) * 0.5f);
    }

    private void Accumulate(RectTransform rect, ref bool any, ref float minX, ref float maxX, ref float minY, ref float maxY)
    {
        AccumulateIn(panelRect, rect, ref any, ref minX, ref maxX, ref minY, ref maxY);
    }

    /// <summary>Suma las 4 esquinas de "rect" a la caja envolvente, medidas
    /// en el espacio local de "space". Se usan las esquinas en el mundo en
    /// vez de anchoredPosition/sizeDelta para no tener que asumir nada sobre
    /// cómo está anclado cada hijo (los de la escena son de hace rato y no
    /// todos siguen el mismo criterio).</summary>
    private static readonly Vector3[] cornerBuffer = new Vector3[4];

    private static void AccumulateIn(RectTransform space, RectTransform rect, ref bool any, ref float minX, ref float maxX, ref float minY, ref float maxY)
    {
        rect.GetWorldCorners(cornerBuffer);

        for (int i = 0; i < 4; i++)
        {
            Vector3 local = space.InverseTransformPoint(cornerBuffer[i]);

            if (!any)
            {
                minX = maxX = local.x;
                minY = maxY = local.y;
                any = true;
                continue;
            }

            if (local.x < minX) minX = local.x;
            if (local.x > maxX) maxX = local.x;
            if (local.y < minY) minY = local.y;
            if (local.y > maxY) maxY = local.y;
        }
    }

    /// <summary>"SettingsText" es solo texto (el nombre quedó de alguna
    /// versión vieja) — le pone un zócalo dorado DETRÁS, mismo lenguaje
    /// visual que las cabeceras de sección de `ShopPanelUI`.</summary>
    private void StyleTitle(GameObject menuPanelObj)
    {
        Transform title = menuPanelObj.transform.Find(titleName);
        if (title == null) return;

        RectTransform titleRect = title as RectTransform;
        if (titleRect == null) return;

        // Se guarda cómo venía para poder volver a dejarlo así: el mismo
        // encabezado dice "MENU" en una pausa y "GAME OVER" cuando perdiste
        // (ver SetHeader), y abrir el menú estando vivo tiene que devolverlo.
        titleTextComponent = title.GetComponent<Text>();
        if (titleTextComponent != null)
        {
            defaultTitle = titleTextComponent.text;
            titleTextComponent.font = UiFont.Pixel;
            titleTextComponent.alignment = TextAnchor.MiddleCenter;
            titleTextComponent.color = MedievalMenuArt.Gold;
            defaultTitleColor = titleTextComponent.color;
        }

        // Ancho completo (con un inset chico), no un cuadro fijo alrededor
        // del texto — un tamaño fijo se salía de los bordes del panel en
        // paneles angostos. Estirado así, nunca puede desbordar.
        GameObject bar = new GameObject(TitleBarName, typeof(RectTransform));
        bar.transform.SetParent(menuPanelObj.transform, false);
        RectTransform barRect = bar.GetComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0f, titleRect.anchorMin.y);
        barRect.anchorMax = new Vector2(1f, titleRect.anchorMax.y);
        barRect.pivot = new Vector2(0.5f, titleRect.pivot.y);
        barRect.anchoredPosition = new Vector2(0f, titleRect.anchoredPosition.y);
        barRect.sizeDelta = new Vector2(-16f, titleRect.sizeDelta.y + 10f);

        // LA BARRA DEL TITULO, LA MISMA PLACA. Se distingue del panel por estar
        // encima y por el dorado del texto, no por ser de otro material.
        Image barImg = bar.AddComponent<Image>();
        AbilityHudArt.StylePlate(barImg, AbilityHudArt.PlateOn);
        barImg.raycastTarget = false;

        // Justo detrás del título, pero encima del fondo del panel.
        bar.transform.SetSiblingIndex(title.GetSiblingIndex());
    }

    private void StyleButtons(GameObject panel)
    {
        foreach (string name in ActionNames)
        {
            if (!(panel.transform.Find(name) is RectTransform rect)) continue;

            Button button = rect.GetComponent<Button>();
            if (button == null || !(button.targetGraphic is Image image)) continue;

            actions.Add(rect);
            if (name == "Créditos" || name == "Reseñas") continue;

            Color tint = MedievalMenuArt.Neutral;
            Sprite icon = null;
            switch (name)
            {
                case "Continuar": tint = MedievalMenuArt.Primary; icon = PauseMenuGlyphs.Play; break;
                case "SiguienteNivelBoton": tint = MedievalMenuArt.Success; icon = PauseMenuGlyphs.Shop; break;
                case "Reset": icon = PauseMenuGlyphs.Restart; break;
                case "Exit": tint = MedievalMenuArt.Danger; icon = PauseMenuGlyphs.Exit; break;
            }

            // La placa va SIN teñir y el acento viaja con el icono.
            AbilityHudArt.StylePlate(image, AbilityHudArt.PlateOn);
            if (name == buyRespawnButtonName) continue;

            Text label = rect.Find("Texto")?.GetComponent<Text>();
            if (label != null)
            {
                label.font = UiFont.Pixel;
                label.color = MedievalMenuArt.Text;
                label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = new Vector2(52f, 0f);
                label.rectTransform.offsetMax = new Vector2(-14f, 0f);
            }

            if (icon != null) AddButtonIcon(rect, icon, tint);
        }
    }

    private static void AddButtonIcon(RectTransform button, Sprite sprite, Color tint)
    {
        Image old = button.Find("Image")?.GetComponent<Image>();
        if (old != null) old.enabled = false;

        Image socket = AddImage(button, "PlacaIcono", AbilityHudArt.Plate);
        PinLeft(socket.rectTransform, 13f, 29f);

        Image icon = AddImage(socket.transform, "Icono", sprite);
        icon.color = tint;
        icon.rectTransform.anchorMin = Vector2.zero;
        icon.rectTransform.anchorMax = Vector2.one;
        icon.rectTransform.offsetMin = new Vector2(3f, 3f);
        icon.rectTransform.offsetMax = new Vector2(-3f, -3f);
    }

    // ====================== TODO EL MENU, LA MISMA PLACA ======================
    //
    // Pedido: "homologar estilo del menu resumen de partida y game over —que
    // son los mismos— con todos sus containers dentro al mismo color y estilo
    // rustico como oxidado que se tiene en los botones pausa y tienda de
    // habilidades, ademas del timer y contador de muertes".
    //
    // Esa placa es `AbilityHudArt.PlateStretched`, y ya la comparten el
    // contenedor de habilidades, el HUD del dado, el de la coneja, el Timer y
    // el boton de pantalla completa. El menu era el ultimo que seguia con los
    // marcos `MedievalMenuArt`, que son de otro lenguaje: borde de laton con
    // remaches contra la chapa oxidada del resto.
    //
    // ====================== Y EL COLOR DEJA DE SER DEL RECUADRO ======================
    //
    // Los botones se teñian cada uno de un color —celeste "continuar", verde
    // "siguiente nivel", rojo "salir"— y eso es justo lo contrario de "todos
    // al mismo color". El acento no se pierde: se muda al ICONO y al texto,
    // que es como lo resuelve el HUD (placa sin teñir, simbolo de color).
    // Asi el menu se lee como una fila de chapas iguales, y el rojo del
    // "salir" sigue estando donde el ojo lo busca.

    private static Image AddImage(Transform parent, string name, Sprite sprite)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        Image image = obj.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    private static void PinLeft(RectTransform rect, float inset, float size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(inset, 0f);
        rect.sizeDelta = Vector2.one * size;
    }

    private void StyleStats(GameObject panel)
    {
        statsRect = panel.transform.Find(statsName) as RectTransform;
        if (statsRect == null) return;

        Image old = statsRect.GetComponent<Image>();
        if (old != null) old.enabled = false;

        Image backdrop = AddImage(statsRect, BackdropName, AbilityHudArt.PlateStretched);
        AbilityHudArt.StylePlate(backdrop, AbilityHudArt.PlateOn);
        statsBackdrop = backdrop.rectTransform;
        // Las esquinas medidas en FitStatsBackdrop son relativas al pivote de arriba.
        statsBackdrop.anchorMin = statsBackdrop.anchorMax = new Vector2(0.5f, 1f);
        statsBackdrop.transform.SetAsFirstSibling();

        foreach (Text text in statsRect.GetComponentsInChildren<Text>(true))
        {
            bool value = text.name == StatValueName && text.transform.parent != statsRect;
            if (!value) text.text = (text.text ?? string.Empty).Trim();

            text.font = UiFont.Pixel;
            text.color = value ? MedievalMenuArt.Gold : MedievalMenuArt.Muted;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.alignment = value ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
        }

        SetupStatsLayout(statsRect);
    }

    private void SetupStatsLayout(Transform stats)
    {
        // Pivot ARRIBA (no al centro, que es como venía) con el mismo
        // anchor de siempre: así, cuando el ContentSizeFitter de abajo haga
        // crecer este rect por la fila nueva, el borde de ARRIBA se queda
        // fijo (pegado al título) y TODO el crecimiento es hacia abajo —
        // nada más predecible de acomodar que "crece para los dos lados a
        // la vez". El borde de arriba se recalcula ANTES de tocar el pivot,
        // para que ese primer cambio no mueva nada todavía.
        RectTransform statsRectT = stats as RectTransform;
        if (statsRectT != null)
        {
            float originalTopEdge = statsRectT.anchoredPosition.y + statsRectT.sizeDelta.y * (1f - statsRectT.pivot.y);
            statsRectT.pivot = new Vector2(0.5f, 1f);
            statsRectT.anchoredPosition = new Vector2(statsRectT.anchoredPosition.x, originalTopEdge);
        }

        VerticalLayoutGroup layout = stats.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = statsRowSpacing;
        layout.padding = new RectOffset(0, 0, 4, 4);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = stats.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        foreach (Transform child in stats)
        {
            if (child.name == BackdropName)
            {
                LayoutElement skip = child.gameObject.GetComponent<LayoutElement>();
                if (skip == null) skip = child.gameObject.AddComponent<LayoutElement>();
                skip.ignoreLayout = true;
                continue;
            }

            LayoutElement rowLayout = child.gameObject.GetComponent<LayoutElement>();
            if (rowLayout == null) rowLayout = child.gameObject.AddComponent<LayoutElement>();
            rowLayout.preferredHeight = statsRowHeight;
            rowLayout.flexibleWidth = 1f;
        }
    }

    /// <summary>Cambia el texto de la ETIQUETA de una fila (no el valor que
    /// escribe `GameOverStats` — ese es un hijo "Text" aparte, acá se toca
    /// el Text que vive en la raíz de la fila). Solo renombra: la fila, su
    /// posición y el valor dinámico siguen intactos.</summary>
    private void RelabelStatRow(GameObject menuPanelObj, string rowName, string newLabel)
    {
        Transform row = menuPanelObj.transform.Find(statsName + "/" + rowName);
        if (row == null) return;

        Text label = row.GetComponent<Text>();
        if (label != null) label.text = GameLanguage.Translate(newLabel);
    }

    /// <summary>Cada valor ("Text", hijo de la fila) traía de la escena su
    /// propio offset Y y alineación ARRIBA-derecha, pensados para cuando
    /// cada fila ocupaba un alto enorme — antes de que `SetupStatsLayout`
    /// las comprimiera a `statsRowHeight`. Esto resetea TODO a un esquema
    /// explícito y parejo (ancla/pivot al borde derecho, Y=0 = centrado
    /// contra la fila, alineación MEDIO-derecha) para que el valor quede
    /// centrado contra su propia fila sin importar qué traía la escena.
    ///
    /// La etiqueta (el Text que vive en la raíz de la fila, no acá) también
    /// se recentra — venía ARRIBA-izquierda, que en una fila de 18px alta
    /// se notaba corrida contra un valor centrado al medio.</summary>
    private void NormalizeStatValue(GameObject menuPanelObj, string rowName, float rightInset)
    {
        Transform row = menuPanelObj.transform.Find(statsName + "/" + rowName);
        if (row == null) return;

        Text label = row.GetComponent<Text>();
        if (label != null) label.alignment = TextAnchor.MiddleLeft;

        Transform valueChild = row.Find("Text");
        if (valueChild == null) return;

        RectTransform valueRect = valueChild as RectTransform;
        if (valueRect != null)
        {
            valueRect.anchorMin = new Vector2(1f, 0.5f);
            valueRect.anchorMax = new Vector2(1f, 0.5f);
            valueRect.pivot = new Vector2(1f, 0.5f);
            valueRect.anchoredPosition = new Vector2(-rightInset, 0f);
        }

        Text valueText = valueChild.GetComponent<Text>();
        if (valueText != null)
        {
            valueText.alignment = TextAnchor.MiddleRight;
            valueText.horizontalOverflow = HorizontalWrapMode.Overflow;
            valueText.verticalOverflow = VerticalWrapMode.Overflow;
        }
    }

    private void AddStatIcon(string rowName, Sprite sprite)
    {
        Transform row = statsRect != null ? statsRect.Find(rowName) : null;
        if (row == null || sprite == null) return;

        Image glyph = AddImage(row, "IconoEstadistica", sprite);
        PinLeft(glyph.rectTransform, -(StatIconGutter - 5f), statsCoinIconSize);
    }

    /// <summary>Nueva fila "Ronda Máxima" — clonada de "Rondas sobrevividas"
    /// en vez de armada desde cero, así hereda EXACTO el mismo estilo
    /// (fuente, tamaño, blanqueado, y el `LayoutElement` que le puso
    /// `SetupStatsLayout`, que ya corrió antes que esto) sin tener que
    /// adivinarlo a mano. El valor lo escribe este mismo script en Update
    /// (`PlayerProgress.FurthestClearedRound` — a diferencia de los demás
    /// stats, `GameOverStats` no sabe nada de esta fila nueva, no hacía
    /// falta tocarlo).
    ///
    /// La POSICIÓN ya no hay que calcularla a mano: al ser la última fila
    /// agregada, queda last-sibling, y el `VerticalLayoutGroup` del padre la
    /// apila sola justo debajo de lo último que esté visible arriba —
    /// "Cómo Perdiste" en Game Over, "Tiempo de partida" si no.</summary>
    private void AddMaxRoundRow(GameObject menuPanelObj)
    {
        Transform template = menuPanelObj.transform.Find(statsName + "/" + roundsRowName);
        if (template == null) return;

        GameObject clone = Instantiate(template.gameObject, template.parent);
        clone.name = "RondaMaxima";
        clone.transform.SetAsLastSibling();

        Text label = clone.GetComponent<Text>();
        if (label != null) label.text = GameLanguage.Translate(maxRoundLabel);

        Transform valueChild = clone.transform.Find("Text");
        maxRoundValueText = valueChild != null ? valueChild.GetComponent<Text>() : null;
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

    private const float DesktopWidth = 364f;
    private const float TouchWidth = 436f;
    private const float TouchViewportWidth = TouchWidth + 44f;
    private const float StatIconGutter = 30f;
    private const float TabGap = 7f;
    private const string RadioMuteName = "RadioMuteMenu";
    private const string SfxMuteName = "SfxMuteMenu";

    /// <summary>Lo que separa a los dos botones de silencio. Seis píxeles: lo
    /// justo para que se lean como dos botones y no como una barra partida, sin
    /// que parezcan de dos filas distintas.</summary>
    private const float MuteGap = 6f;

    private Image radioMuteIcon;
    private bool lastRadioMuted;
    private Image sfxMuteIcon;
    private bool lastSfxMuted;
    private const float TabMargin = 10f;

    private int layoutSignature = -1;

    private void ApplyInputLayout()
    {
        bool touch = InputMode.IsTouch;
        bool hasStats = statsRect != null && statsRect.gameObject.activeSelf;
        int signature = (touch ? 4 : 0) | (hasStats ? 2 : 0)
            | (causeRow != null && causeRow.activeSelf ? 1 : 0);
        foreach (RectTransform action in actions)
            signature = (signature << 1) | (action.gameObject.activeSelf ? 1 : 0);
        if (signature == layoutSignature) return;

        layoutSignature = signature;
        float titleHeight = touch ? 46f : 38f;
        float contentWidth = touch ? TouchWidth : DesktopWidth;
        float contentTop = -titleHeight * 0.5f - 20f;

        RectTransform title = menuPanel.transform.Find(titleName) as RectTransform;
        if (title != null)
        {
            title.anchoredPosition = Vector2.zero;
            title.sizeDelta = new Vector2(contentWidth, titleHeight);
            SetTypeSize(titleTextComponent, touch ? 34 : 26);
        }

        RectTransform bar = menuPanel.transform.Find(TitleBarName) as RectTransform;
        if (bar != null)
        {
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = new Vector2(-20f, titleHeight + 10f);
        }

        SetBodyParent(touch);
        float top = touch ? -statsPadding.y - 2f : contentTop;
        if (hasStats)
            top -= LayoutStats(touch, contentWidth, top) + 24f;
        float bottom = LayoutActions(touch, top, contentWidth);
        if (touch)
        {
            touchViewport.anchoredPosition = new Vector2(0f, contentTop);
            touchContent.sizeDelta = new Vector2(0f, Mathf.Max(1f, -bottom + 6f));
        }
    }

    private void SetBodyParent(bool touch)
    {
        if (touch && touchViewport == null)
        {
            GameObject obj = new GameObject("Contenido táctil", typeof(RectTransform),
                typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            touchViewport = (RectTransform)obj.transform;
            touchViewport.SetParent(panelRect, false);
            touchViewport.anchorMin = touchViewport.anchorMax = new Vector2(0.5f, 0.5f);
            touchViewport.pivot = new Vector2(0.5f, 1f);
            obj.GetComponent<Image>().color = Color.clear;

            touchContent = (RectTransform)new GameObject("Resumen y botones", typeof(RectTransform)).transform;
            touchContent.SetParent(touchViewport, false);
            touchContent.anchorMin = new Vector2(0f, 1f);
            touchContent.anchorMax = Vector2.one;
            touchContent.pivot = new Vector2(0.5f, 1f);
            touchContent.anchoredPosition = Vector2.zero;

            touchScroll = obj.GetComponent<ScrollRect>();
            touchScroll.viewport = touchViewport;
            touchScroll.content = touchContent;
            touchScroll.horizontal = false;
            touchScroll.movementType = ScrollRect.MovementType.Clamped;
            touchScroll.scrollSensitivity = 35f;
            touchScroll.verticalScrollbar = ShopRowListBuilder.BuildScrollbar(touchViewport);
            touchScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }

        RectTransform parent = touch ? touchContent : panelRect;
        Vector2 anchor = new Vector2(0.5f, touch ? 1f : 0.5f);
        if (statsRect != null && statsRect.parent != parent)
        {
            statsRect.SetParent(parent, false);
            statsRect.anchorMin = statsRect.anchorMax = anchor;
        }
        foreach (RectTransform action in actions)
        {
            if (action.parent == parent) continue;
            action.SetParent(parent, false);
            action.anchorMin = action.anchorMax = anchor;
        }
        if (touchViewport != null) touchViewport.gameObject.SetActive(touch);
    }

    private void FitTouchViewport()
    {
        Vector2 available = ScreenInCanvasUnits() - Vector2.one * (panelScreenMargin * 2f);
        if (available.x <= 0f || available.y <= 0f) return;

        float frameWidth = TouchViewportWidth + 2f * contentPadding.x;
        float socialWidth = SocialStripWidth();
        bool beside = SocialTabsFitBeside(available.x, frameWidth, socialWidth);
        float widthScale = Mathf.Min(1f, available.x / Mathf.Max(frameWidth, socialWidth));
        float fixedHeight = 46f + 20f + 2f * contentPadding.y + (beside ? 0f : SocialStripHeight());
        float bodyHeight = touchContent.sizeDelta.y;
        float viewportHeight = Mathf.Min(bodyHeight, Mathf.Max(68f, available.y / widthScale - fixedHeight));

        Vector2 viewportSize = new Vector2(TouchViewportWidth, viewportHeight);
        if (touchViewport.sizeDelta != viewportSize) touchViewport.sizeDelta = viewportSize;
        touchScroll.vertical = bodyHeight > viewportHeight + 0.5f;
        if (!touchScroll.vertical && touchContent.anchoredPosition != Vector2.zero)
        {
            touchScroll.StopMovement();
            touchContent.anchoredPosition = Vector2.zero;
        }
    }

    private float LayoutStats(bool touch, float width, float top)
    {
        float height = touch ? 30f : statsRowHeight;
        float spacing = touch ? 3f : statsRowSpacing;
        float rowWidth = width - StatIconGutter - 2f * statsPadding.x;
        statsRect.sizeDelta = new Vector2(rowWidth, statsRect.sizeDelta.y);
        statsRect.anchoredPosition = new Vector2(StatIconGutter * 0.5f, top);

        VerticalLayoutGroup group = statsRect.GetComponent<VerticalLayoutGroup>();
        group.spacing = spacing;

        int visibleRows = 0;
        foreach (Transform row in statsRect)
        {
            if (row == statsBackdrop) continue;

            LayoutElement element = row.GetComponent<LayoutElement>();
            if (element != null) element.preferredHeight = height;

            if (row.gameObject.activeSelf) visibleRows++;
        }

        foreach (Text label in statsRect.GetComponentsInChildren<Text>(true))
            SetTypeSize(label, touch ? 25 : 18);

        LayoutRebuilder.ForceRebuildLayoutImmediate(statsRect);
        return visibleRows * height + Mathf.Max(0, visibleRows - 1) * spacing + group.padding.vertical;
    }

    private float LayoutActions(bool touch, float top, float width)
    {
        const float columnGap = 8f;
        float rowHeight = touch ? 62f : 42f;
        float rowGap = touch ? 10f : 8f;
        float narrowWidth = (width - columnGap) * 0.5f;

        Transform parent = touch ? touchContent : panelRect;
        Transform credits = parent.Find("Créditos");
        Transform reviews = parent.Find("Reseñas");
        bool pair = credits != null && reviews != null && credits.gameObject.activeSelf
            && reviews.gameObject.activeSelf;

        foreach (RectTransform action in actions)
        {
            if (!action.gameObject.activeSelf) continue;

            bool split = pair && (action == credits || action == reviews);
            float offset = split ? (narrowWidth + columnGap) * (action == credits ? -0.5f : 0.5f) : 0f;
            action.sizeDelta = new Vector2(split ? narrowWidth : width, rowHeight);
            action.anchoredPosition = new Vector2(offset, top - rowHeight * 0.5f);

            foreach (Text label in action.GetComponentsInChildren<Text>(true))
                SetTypeSize(label, label == buyRespawnCost ? (touch ? 21 : costFontSize) : (touch ? 26 : 20));

            if (!split || action == reviews) top -= rowHeight + rowGap;
        }

        return top;
    }

    private static void SetTypeSize(Text label, int size)
    {
        if (label == null) return;

        label.fontSize = size;
        if (label.resizeTextForBestFit) label.resizeTextMaxSize = size;
    }

    /// <summary>Los dos botones de silencio del menú: la radio y los efectos.
    ///
    /// Pedido: "en menú hay que añadir a un lado del botón silenciar walkie
    /// talkie, otro para mutear sonidos, a los 2 hay que aplicarles un hover a
    /// pocas palabras que diferencie entre los 2 botones y ponerles diferente
    /// sprite pero a un lado y siguiendo el mismo estilo homologado".
    ///
    /// SON DOS INTERRUPTORES Y NO UNO porque apagan cosas distintas: el walkie
    /// es la música de fondo y el otro son los golpes, el arco y el látigo (ver
    /// `SoundMute`). Quien baja uno casi nunca quiere bajar el otro.
    ///
    /// El walkie SE QUEDA DONDE ESTABA y el de efectos entra a su izquierda:
    /// quien ya sabía dónde apretar para callar la radio lo sigue encontrando
    /// en el mismo lugar. Y hacia la izquierda, no hacia afuera, porque de ese
    /// lado ya están las tres pestañas sociales — la pareja crece por debajo de
    /// algo que ya entra en la pantalla y no por un borde libre.</summary>
    private void EnsureMuteButtons()
    {
        if (menuPanel == null) return;

        radioMuteIcon = BuildMuteButton(RadioMuteName, "Walkie",
            () => { PlayerHeadphoneMusic.ToggleRadioMute(); RefreshRadioMute(); });
        sfxMuteIcon = BuildMuteButton(SfxMuteName, "Bocina",
            () => { SoundMute.Toggle(); RefreshSfxMute(); });

        // Al revés del estado real, para que el primer `Refresh` entre: los dos
        // salen del molde sin sprite y sin cartel.
        lastRadioMuted = !PlayerHeadphoneMusic.RadioMuted;
        lastSfxMuted = !SoundMute.Muted;

        RefreshRadioMute();
        RefreshSfxMute();
    }

    /// <summary>El molde de los dos: misma chapa, mismo tamaño, mismo ícono de
    /// 22 adentro de un botón de 32. "El mismo estilo homologado" del pedido es
    /// esto — un solo molde en vez de dos botones parecidos escritos aparte,
    /// que es como se terminan despegando.</summary>
    private Image BuildMuteButton(string name, string iconName, System.Action onClick)
    {
        GameObject root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rect = (RectTransform)root.transform;
        rect.SetParent(menuPanel.transform, false);
        rect.sizeDelta = new Vector2(32f, 32f);

        // Viven adentro del panel, asi que llevan la misma chapa que el resto.
        // Su color lo pone el simbolo.
        Image plate = root.GetComponent<Image>();
        AbilityHudArt.StylePlate(plate, AbilityHudArt.PlateOn);

        Button button = root.GetComponent<Button>();
        button.targetGraphic = plate;
        button.onClick.AddListener(() => onClick());

        GameObject icon = new GameObject(iconName, typeof(RectTransform), typeof(Image));
        RectTransform ir = (RectTransform)icon.transform;
        ir.SetParent(rect, false);
        ir.anchorMin = ir.anchorMax = ir.pivot = new Vector2(0.5f, 0.5f);
        ir.sizeDelta = new Vector2(22f, 22f);

        Image image = icon.GetComponent<Image>();
        image.raycastTarget = false;

        return image;
    }

    private void RefreshRadioMute()
    {
        bool muted = PlayerHeadphoneMusic.RadioMuted;
        if (radioMuteIcon == null || lastRadioMuted == muted) return;
        lastRadioMuted = muted;
        radioMuteIcon.sprite = QuickShopIconFactory.Walkie(20, Color.white, muted);
        Explain(radioMuteIcon, muted ? "Prender el walkie-talkie" : "Silenciar el walkie-talkie");
    }

    private void RefreshSfxMute()
    {
        bool muted = SoundMute.Muted;
        if (sfxMuteIcon == null || lastSfxMuted == muted) return;
        lastSfxMuted = muted;
        sfxMuteIcon.sprite = QuickShopIconFactory.Speaker(20, Color.white, muted);
        Explain(sfxMuteIcon, muted ? "Prender los efectos de sonido" : "Silenciar los efectos de sonido");
    }

    /// <summary>El cartelito de "pocas palabras" que distingue a los dos.
    ///
    /// Se vuelve a colgar en cada cambio de estado y no una sola vez al nacer,
    /// porque el texto DICE QUE VA A PASAR al apretar: callado, el botón ya no
    /// ofrece silenciar sino prender. Y de paso el cartel se rearma en el
    /// idioma de ahora si el jugador lo cambió.
    ///
    /// ARRIBA DEL BOTÓN: estos dos cuelgan por debajo de las pestañas
    /// sociales, que es lo último que hay antes del borde de la pantalla.
    /// Debajo de ellos no hay dónde poner un cartel.</summary>
    private static void Explain(Image icon, string message)
    {
        HoverTip.Attach(icon.transform.parent.gameObject,
            GameLanguage.Translate(message), 210f, above: true);
    }

    private void PlaceMuteButtons()
    {
        if (radioMuteIcon == null || socialTabs.Count == 0) return;

        RectTransform radio = (RectTransform)radioMuteIcon.transform.parent;
        RectTransform last = socialTabs[socialTabs.Count - 1];
        radio.anchorMin = radio.anchorMax = radio.pivot = new Vector2(0.5f, 0.5f);
        radio.anchoredPosition = last.anchoredPosition
            + new Vector2(0f, -last.sizeDelta.y * 0.5f - 5f - radio.sizeDelta.y * 0.5f);

        if (sfxMuteIcon == null) return;

        RectTransform sfx = (RectTransform)sfxMuteIcon.transform.parent;
        sfx.anchorMin = sfx.anchorMax = sfx.pivot = new Vector2(0.5f, 0.5f);
        sfx.anchoredPosition = radio.anchoredPosition
            - new Vector2(radio.sizeDelta.x * 0.5f + MuteGap + sfx.sizeDelta.x * 0.5f, 0f);
    }

    private void CacheSocialTab(string name)
    {
        if (menuPanel.transform.Find(name) is RectTransform tab) socialTabs.Add(tab);
    }

    private float SocialStripWidth()
    {
        float width = 0f;
        foreach (RectTransform tab in socialTabs) width += tab.sizeDelta.x;
        return width + Mathf.Max(0, socialTabs.Count - 1) * TabGap;
    }

    private bool SocialTabsFitBeside(float availableWidth, float frameWidth, float stripWidth)
    {
        float extraWidth = stripWidth + TabMargin;
        return availableWidth >= frameWidth + (InputMode.IsTouch ? extraWidth : extraWidth * 2f);
    }

    private float SocialStripHeight()
    {
        float height = 0f;
        foreach (RectTransform tab in socialTabs) height = Mathf.Max(height, tab.sizeDelta.y);
        return height > 0f ? height + TabMargin + 37f : 0f;
    }

    private void PlaceSocialTabs(bool beside, float stripWidth, Vector2 frameCenter, Vector2 frameSize)
    {
        float x = beside ? frameSize.x * 0.5f + TabMargin : -stripWidth * 0.5f;
        foreach (RectTransform tab in socialTabs)
        {
            Vector2 anchor = new Vector2(0.5f, 0.5f);
            tab.anchorMin = tab.anchorMax = anchor;
            tab.pivot = new Vector2(0.5f, 0.5f);
            float width = tab.sizeDelta.x;
            tab.anchoredPosition = frameCenter + new Vector2(x + width * 0.5f, beside
                ? frameSize.y * 0.5f - 83f
                : -frameSize.y * 0.5f - TabMargin - tab.sizeDelta.y * 0.5f);
            x += width + TabGap;
        }
    }
}
