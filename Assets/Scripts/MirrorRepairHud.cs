using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El tablero de emergencia mientras el cristal está roto: monedas, modo de
/// combate/reparación, pausa y salida.
///
/// ====================== POR QUÉ HACE FALTA UNO APARTE ======================
///
/// Porque el cristal roto se come el HUD de verdad: los pedazos lo tapan de
/// borroso y `MirrorShardBlockers` le come los clics. Eso deja al jugador sin
/// ver cuántas monedas tiene — justo cuando las monedas son lo único que
/// importa, porque son con lo que paga cada pedazo. Sin este tablero, la
/// mecánica entera se juega a ciegas.
///
/// ====================== ESTÁ EN SU PROPIO CANVAS, EN OVERLAY ======================
///
/// Y es lo que lo hace funcionar. El Canvas del juego está en **Screen Space -
/// Camera**, así que lo agarra el post-proceso y saldría borroso como todo lo
/// demás. Un Canvas en **Overlay** se compone DESPUÉS de la cámara: ni el
/// desenfoque lo toca ni los bloqueadores le comen los clics, porque su orden
/// de dibujo está por encima. Es la única parte de la pantalla que sigue
/// siendo de fiar.
///
/// ====================== PAUSA SÍ, MENÚ NO ======================
///
/// El botón de pausa detiene el juego y nada más. NO abre el menú de siempre,
/// y la diferencia es deliberada: ese menú tiene la Tienda adentro, y la
/// Tienda es justamente lo que el cristal roto te quita. Dejarla entrar por
/// la puerta de atrás de la pausa vaciaría el castigo — romper un espejo
/// dejaría de costar nada mientras exista una tecla que lo saltea.
///
/// Lo que sí hay es salir, porque de un juego siempre se tiene que poder
/// salir.
/// </summary>
public class MirrorRepairHud : MonoBehaviour
{
    private static MirrorRepairHud instance;

    private static readonly Color Gold = MedievalMenuArt.Gold;
    private static readonly Color Pending = MedievalMenuArt.Primary;
    private static bool repairModeActive;

    private Text coinsLabel;
    private Text remainingLabel;
    private int lastCoinAmount = int.MinValue;
    private int lastRemainingAmount = int.MinValue;

    /// <summary>Los dos bloques de lectura, para prenderlos y apagarlos
    /// enteros (icono incluido) en vez de solo el texto.</summary>
    private GameObject coinsReadout;
    private GameObject remainingReadout;

    private const float BarHeight = 44f;
    private const float BarTop = 8f;
    private const float BarPadding = 6f;
    private const float ButtonSize = 32f;
    private const float ButtonGap = 4f;
    private const float ReadoutWidth = 68f;
    private const float TouchScale = 1.2f;
    private const float AlertBreathingRoom = 15f;
    private const float CallPulseSpeed = 3.4f;
    private const float CallPulseAmount = 0.08f;

    private Image repairModeBackground;
    private Image repairModeIcon;
    private GameObject repairModeButtonRoot;
    private bool paused;
    private bool lastGameplayPaused;
    private Image pauseIcon;
    private Image muteIcon;
    private bool lastMuted;

    private void ToggleRadioMute()
    {
        PlayerHeadphoneMusic.ToggleRadioMute();
        RefreshMuteIcon();
    }

    private void RefreshMuteIcon()
    {
        bool muted = PlayerHeadphoneMusic.RadioMuted;
        if (muteIcon == null || muted == lastMuted) return;
        lastMuted = muted;
        muteIcon.sprite = AbilityHudArt.SystemIcon(muted ? "SpeakerMuted" : "Speaker");
    }

    /// <summary>Por defecto el jugador permanece en combate y puede reunir
    /// las monedas que necesita. Los carteles de reparación solo aparecen
    /// cuando activa explícitamente este modo.</summary>
    public static bool RepairModeActive => repairModeActive;
    public static bool GameplayPaused => GameplayTimeScale.EffectiveMultiplier <= 0.01f || Time.timeScale <= 0.01f;
    public static bool RepairSuspended => GameplayPaused || RespawnCatCinematic.IsPlaying;
    public static bool CanRepair => RepairModeActive && !RepairSuspended;

    public static void Show()
    {
        if (instance != null) return;

        // Por encima de los pedazos del cristal: si no, sus botones no se
        // podrían apretar (ver la escala en `TopmostCanvas.Order`).
        Canvas canvas = TopmostCanvas.Get("CanvasReparacion",
            TopmostCanvas.Order.RepairHud, true);
        if (canvas == null) return;

        instance = canvas.gameObject.AddComponent<MirrorRepairHud>();
        instance.Build(canvas.transform);
    }

    public static void Hide()
    {
        SetRepairMode(false);
        if (instance == null) return;

        // Si se reparó con el juego en pausa, el mundo tiene que volver a
        // andar: nadie más va a soltar esta pausa.
        if (instance.paused) GameplayTimeScale.Release(instance);

        // Los avisos vuelven a su altura de siempre: el piso corrido era de
        // esta barra y la barra se va. Ver `BannerStack.ExtraDrop`.
        BannerStack.ExtraDrop = 0f;

        Destroy(instance.gameObject);
        instance = null;
    }

    private void Build(Transform parent)
    {
        GameObject barObject = new GameObject("Barra", typeof(RectTransform), typeof(Image));
        barObject.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)barObject.transform;
        bar = rect;
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        // Sólo los cuatro botones interceptan el puntero. En el marco y en los
        // contadores el clic sigue llegando al pedazo de cristal que está debajo.
        Image background = barObject.GetComponent<Image>();
        AbilityHudArt.StylePlate(background, AbilityHudArt.PlateOn, 1.5f);
        background.raycastTarget = false;

        coinsLabel = BuildReadout(rect, 0, PauseMenuGlyphs.Coin, Gold, out coinsReadout);
        remainingLabel = BuildReadout(rect, 1, MirrorRepairIconFactory.Build(), Pending,
            out remainingReadout);

        repairModeIcon = BuildButton(rect, 3, QuickShopIconFactory.Repair(16, Color.white),
            ToggleRepairMode);
        repairModeButtonRoot = repairModeIcon.transform.parent.gameObject;
        repairModeButtonRoot.name = "ModoReparacion";
        repairModeBackground = repairModeButtonRoot.GetComponent<Image>();
        pauseIcon = BuildButton(rect, 2, AbilityHudArt.SystemIcon("Pause"), TogglePause);
        BuildButton(rect, 1, PauseMenuGlyphs.Exit, Quit);
        lastMuted = PlayerHeadphoneMusic.RadioMuted;
        muteIcon = BuildButton(rect, 0,
            AbilityHudArt.SystemIcon(lastMuted ? "SpeakerMuted" : "Speaker"), ToggleRadioMute);

        lastGameplayPaused = RepairSuspended;
        RefreshRepairModeVisual();
    }

    // El ancho se adapta a las lecturas y botones visibles. Al pausar, el
    // borde derecho queda fijo para que Reanudar siga debajo del puntero.
    private void LayoutBar()
    {
        int buttonCount = RepairSuspended ? 3 : 4;
        float width = BarPadding * 2f + buttonCount * ButtonSize + (buttonCount - 1) * ButtonGap;
        if (RepairModeActive) width += 2f * (ReadoutWidth + ButtonGap);
        float scale = InputMode.IsTouch ? TouchScale : 1f;
        float center = buttonCount == 3 ? (ButtonSize + ButtonGap) * 0.5f * scale : 0f;

        bar.sizeDelta = new Vector2(width, BarHeight);
        bar.localScale = Vector3.one * scale;
        bar.anchoredPosition = new Vector2(center, -BarTop);
        BannerStack.ExtraDrop = BarTop + BarHeight * scale + AlertBreathingRoom;
        repairModeButtonRoot.SetActive(buttonCount == 4);
    }

    // Ambos canvas comparten la escala de TopmostCanvas. Los precios de
    // arriba se desplazan solo si su propio recuadro toca esta barra.
    internal static float BadgeDrop(float centerX, float badgeWidth, float badgeHeight, float rowHeight)
    {
        if (instance == null || instance.bar == null || !CanRepair) return 0f;
        RectTransform rect = instance.bar;
        float halfWidth = (rect.rect.width * rect.localScale.x + badgeWidth) * 0.5f;
        if (Mathf.Abs(centerX - rect.anchoredPosition.x) >= halfWidth) return 0f;

        float belowBar = BarTop + BarHeight * rect.localScale.y + 3f;
        float drop = belowBar + (badgeHeight - rowHeight) * 0.5f;
        return Mathf.Clamp(drop, 0f, Mathf.Max(0f, (rowHeight - badgeHeight) * 0.5f - 1f));
    }

    /// <summary>Cambia entre combate y reparación. El modo de reparación
    /// muestra los controles por fragmento y reserva los clics de los
    /// fragmentos pendientes para ellos.</summary>
    public static void SetRepairMode(bool active)
    {
        if (active && RepairSuspended) active = false;

        bool cambio = repairModeActive != active;
        repairModeActive = active;

        // El puntero no se decide acá: depende de sobre QUÉ sección esté el
        // mouse, así que se mira cuadro a cuadro en `UpdateCursor`. Lo único
        // que hace falta acá es que al apagar el modo vuelva enseguida, sin
        // esperar al cuadro siguiente.
        if (cambio && !active && instance != null) instance.RestoreCursor();

        if (instance != null) instance.RefreshRepairModeVisual();
        MirrorShardBlockers.Refresh();
    }

    private void ToggleRepairMode()
    {
        SetRepairMode(!RepairModeActive);
    }

    private void TickCallPulse()
    {
        if (repairModeIcon == null || RepairModeActive || RepairSuspended) return;

        // Late el dibujo interior. El marco y su zona de clic permanecen fijos.
        float glow = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * CallPulseSpeed);
        repairModeIcon.rectTransform.localScale = Vector3.one * (1f + CallPulseAmount * glow);
        repairModeIcon.color = Color.Lerp(AbilityHudArt.PlateOff, Color.white, glow);
    }

    private void RefreshRepairModeVisual()
    {
        if (repairModeBackground == null) return;

        // El martillo es el mismo en ambos modos. Al entrar en reparación
        // se enciende el marco dorado y cesa el pulso.
        if (RepairModeActive)
        {
            MedievalMenuArt.Style(repairModeBackground, MedievalMenuArt.RepairActive, Color.white);
            repairModeBackground.pixelsPerUnitMultiplier = 2f;
        }
        else
        {
            repairModeBackground.sprite = AbilityHudArt.Plate;
            repairModeBackground.type = Image.Type.Simple;
            repairModeBackground.color = AbilityHudArt.PlateOn;
        }
        repairModeIcon.rectTransform.localScale = Vector3.one;
        repairModeIcon.color = AbilityHudArt.PlateIcon;
        coinsReadout.SetActive(RepairModeActive);
        remainingReadout.SetActive(RepairModeActive);
        LayoutBar();
    }

    private Text BuildReadout(RectTransform parent, int slot, Sprite icon, Color ink,
        out GameObject group)
    {
        group = new GameObject("Lectura", typeof(RectTransform), typeof(Image));
        RectTransform container = (RectTransform)group.transform;
        container.SetParent(parent, false);
        container.anchorMin = container.anchorMax = container.pivot = new Vector2(0f, 0.5f);
        container.anchoredPosition = new Vector2(BarPadding + slot * (ReadoutWidth + ButtonGap), 0f);
        container.sizeDelta = new Vector2(ReadoutWidth, ButtonSize);

        Image inset = group.GetComponent<Image>();
        AbilityHudArt.StylePlate(inset, AbilityHudArt.PlateOff, 1f);
        inset.raycastTarget = false;

        Image image = new GameObject("Icono", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        RectTransform iconRect = image.rectTransform;
        iconRect.SetParent(container, false);
        iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(4f, 0f);
        iconRect.sizeDelta = new Vector2(24f, 24f);
        image.sprite = icon;
        image.raycastTarget = false;

        Text label = new GameObject("Numero", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        RectTransform labelRect = label.rectTransform;
        labelRect.SetParent(container, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(29f, 3f);
        labelRect.offsetMax = new Vector2(-4f, -3f);
        label.font = UiFont.Pixel;
        label.fontSize = 15;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = ink;
        label.raycastTarget = false;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 7;
        label.resizeTextMaxSize = 15;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;

        Outline outline = label.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.04f, 0.03f, 0.06f, 0.95f);
        outline.effectDistance = new Vector2(1f, -1f);
        return label;
    }

    private Image BuildButton(RectTransform parent, int slot, Sprite icon,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject obj = new GameObject("Boton", typeof(RectTransform),
            typeof(Image), typeof(Button));
        RectTransform rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(
            -BarPadding - ButtonSize * 0.5f - slot * (ButtonSize + ButtonGap), 0f);
        rect.sizeDelta = new Vector2(ButtonSize, ButtonSize);

        Image background = obj.GetComponent<Image>();
        background.sprite = AbilityHudArt.Plate;
        background.color = AbilityHudArt.PlateOn;
        Button button = obj.GetComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(onClick);

        Image image = new GameObject("Icono", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.rectTransform.SetParent(rect, false);
        image.rectTransform.sizeDelta = new Vector2(24f, 24f);
        image.sprite = icon;
        image.raycastTarget = false;
        return image;
    }

    private void TogglePause()
    {
        paused = !paused;

        if (paused) GameplayTimeScale.RequestPause(this);
        else GameplayTimeScale.Release(this);

        // El mismo botón cambia de cara: con dos botones separados, uno de
        // los dos está siempre de adorno.
        if (pauseIcon != null)
        {
            pauseIcon.sprite = paused
                ? PauseMenuGlyphs.Play
                : AbilityHudArt.SystemIcon("Pause");
        }
    }

    private void Quit()
    {
        // La pausa se suelta antes de irse: si el jugador cancela la salida
        // (en el editor, o si la plataforma la ignora) el mundo no puede
        // quedar congelado para siempre.
        if (paused)
        {
            paused = false;
            GameplayTimeScale.Release(this);
        }

        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private RectTransform bar;

    // ====================== EL PUNTERO, SECCION POR SECCION ======================
    //
    // EL PEDIDO
    //
    //   "Solo las secciones rotas: si player pasa el cursor en una seccion
    //    reparada, la punteria debe cambiar a la normal (crosshair)
    //    representando que en esa seccion si se puede atacar aunque se tenga
    //    el modo reparacion. Si no se tiene el modo reparacion no aparece
    //    martillo en ninguna seccion rota del espejo."
    //
    // O sea que el martillo no es del MODO, es del LUGAR. Un espejo medio
    // reparado tiene secciones donde todavia hay que pagar y secciones donde
    // ya se puede pelear, y el puntero es lo que lo dice sin tener que
    // probar.
    //
    // ====================== NO SE PREGUNTA DOS VECES ======================
    //
    // La condicion no se escribe aca: es `MirrorShardBlockers.BlocksCombatAt`,
    // la misma que usa `PlayerAttack` para decidir si ese clic dispara o no.
    // Asi el puntero y el combate no pueden decir cosas distintas — si el
    // martillo se ve, el clic repara; si se ve la mira, el clic ataca.

    /// <summary>Si ahora mismo se esta mostrando el martillo.</summary>
    private bool hammerShown;

    private void UpdateCursor()
    {
        bool quiereMartillo = !InputMode.IsTouch
            && MirrorShardBlockers.BlocksCombatAt(Input.mousePosition);
        if (quiereMartillo == hammerShown) return;

        if (quiereMartillo)
        {
            Texture2D martillo = RepairCursorFactory.Texture;
            if (martillo == null) return;

            Cursor.SetCursor(martillo, RepairCursorFactory.Hotspot, CursorMode.Auto);
            hammerShown = true;
            return;
        }

        RestoreCursor();
    }

    /// <summary>Devuelve la mira de siempre, si es que la habiamos cambiado.
    ///
    /// Preguntar por `hammerShown` antes importa: sin eso, esto pisaria el
    /// puntero de cualquier otra cosa que lo haya cambiado (el minijuego de
    /// la cura tiene el suyo) cada vez que el mouse pasa por una seccion ya
    /// reparada.</summary>
    private void RestoreCursor()
    {
        if (!hammerShown) return;

        hammerShown = false;
        GameCursor.Apply();
    }

    private void OnDisable()
    {
        RestoreCursor();
    }

    private void Update()
    {
        // El canvas del espejo vive por encima del juego. El menú y la tienda
        // deben ocultar también el cursor, que no es hijo de la barra.
        bool hidden = FullScreenPanels.AnyOpen;
        if (bar != null && bar.gameObject.activeSelf == hidden)
            bar.gameObject.SetActive(!hidden);
        if (hidden) RestoreCursor();
        else UpdateCursor();

        RefreshMuteIcon();

        TickCallPulse();

        bool gameplayPaused = RepairSuspended;
        if (gameplayPaused != lastGameplayPaused)
        {
            lastGameplayPaused = gameplayPaused;
            LayoutBar();
            MirrorShardBlockers.Refresh();
        }

        int coins = Currency.Amount;
        if (coinsLabel != null && coins != lastCoinAmount)
        {
            lastCoinAmount = coins;
            coinsLabel.text = coins.ToString();
        }

        if (remainingLabel != null)
        {
            MirrorShardGrid grid = MirrorShatterEffect.Grid;

            int remaining = grid != null ? grid.RemainingPrice : 0;
            if (remaining != lastRemainingAmount)
            {
                lastRemainingAmount = remaining;
                remainingLabel.text = remaining.ToString();
            }

            // En rojo cuando no alcanza ni para el cristal entero: es la
            // señal de "andá a juntar monedas antes de seguir".
            remainingLabel.color = grid != null && Currency.Amount < grid.RemainingPrice
                ? MedievalMenuArt.Danger
                : Pending;
        }
    }
}
