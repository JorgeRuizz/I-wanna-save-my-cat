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

    private static readonly Color Panel = new Color(0.07f, 0.06f, 0.10f, 0.94f);
    private static readonly Color Edge = new Color(0.72f, 0.60f, 0.30f, 0.9f);
    private static readonly Color Gold = new Color(1f, 0.86f, 0.35f);

    /// <summary>Lo que falta va en un gris claro y no en dorado: el dorado es
    /// lo que tenés, y dos números dorados pegados se leen como uno solo.
    /// </summary>
    private static readonly Color Pending = new Color(0.80f, 0.84f, 0.92f);
    private static bool repairModeActive;

    private Text coinsLabel;
    private Text remainingLabel;
    private int lastCoinAmount = int.MinValue;
    private int lastRemainingAmount = int.MinValue;

    /// <summary>Los dos bloques de lectura, para prenderlos y apagarlos
    /// enteros (icono incluido) en vez de solo el texto.</summary>
    private GameObject coinsReadout;
    private GameObject remainingReadout;

    /// <summary>Cuánto late el botón de reparar mientras NO estás reparando.
    ///
    /// ====================== EL LATIDO ES LA INSTRUCCION ======================
    ///
    /// El espejo se rompe y de golpe hay pedazos corridos tapando la
    /// pantalla. Nada dice qué hacer, y el botón de reparar era un cuadrito
    /// gris igual que los otros dos. Lo que late se mira, y ahí está la
    /// salida del problema.
    ///
    /// Deja de latir en cuanto entrás al modo: ya encontraste el botón, y
    /// algo que sigue pulsando después de obedecerle se vuelve ruido.</summary>
    /// <summary>Las medidas de la barra, nombradas porque las usa tambien el
    /// margen que se les deja a los avisos. Ver donde se arma el rect.</summary>
    private const float BarWidth = 240f;
    private const float BarHeight = 30f;
    private const float BarTop = 8f;

    /// <summary>Lo que se pidio de respiro entre la barra y el primer aviso:
    /// quince pixeles.</summary>
    private const float AlertBreathingRoom = 15f;

    private const float CallPulseSpeed = 3.4f;
    private const float CallPulseAmount = 0.16f;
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
        muteIcon.sprite = QuickShopIconFactory.Speaker(20, Color.white, muted);
    }
    private Image repairModeBackground;
    private Image repairModeIcon;
    private Outline repairModeOutline;
    private GameObject repairModeButtonRoot;
    private bool paused;
    private bool lastGameplayPaused;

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
        rect.anchoredPosition = new Vector2(0f, -8f);

        // El ancho incluye los dos contadores y los tres controles; así el
        // interruptor de reparación queda separado de la lectura de coste.
        rect.sizeDelta = new Vector2(BarWidth, BarHeight);

        // ====================== LOS AVISOS SE CORREN DEBAJO ======================
        //
        // Esta barra vive pegada arriba y al centro, que es donde salen los
        // avisos y la carta de maldicion: se empalmaban. Se corre el piso de
        // todos ellos mientras este HUD exista (ver `BannerStack.ExtraDrop`).
        //
        // El margen SALE DE LA BARRA y no es un numero suelto: su posicion
        // (8), su alto (30) y quince de respiro. Si mañana la barra cambia de
        // alto, los avisos se corren solos.
        BannerStack.ExtraDrop = BarTop + BarHeight + AlertBreathingRoom;

        Image background = barObject.GetComponent<Image>();
        background.color = Panel;

        // ====================== EL PANEL NO SE COME LOS CLICS ======================
        //
        // Reporte: "no me deja reparar el espejo en la seccion que coincide
        // justo arriba en el medio con el hud del espejo roto (...) creo que
        // una parte invisible del hud de pausa esta tapando al boton".
        //
        // Era esto, y era justo esta linea la que faltaba. Un `Image` de
        // Unity recibe clics por omision, asi que este panel de 210x30 se
        // comia todo lo que cayera adentro suyo — no solo donde hay un
        // boton, tambien el tramo vacio de la izquierda, que en combate no
        // tiene NADA (las dos lecturas solo existen reparando, ver
        // `RefreshRepairModeVisual`). Y este Canvas esta deliberadamente por
        // encima del de los pedazos (ver `TopmostCanvas.Order`), asi que el
        // clic no llegaba al pedazo de abajo: la seccion de arriba al centro
        // no se podia reparar por su parte alta.
        //
        // APAGARLO NO DESARMA EL MENU: los tres controles —reparar, pausa y
        // salir— son `Image` + `Button` propios y siguen recibiendo el clic
        // cada uno en sus 26x26. Lo unico que cambia es que el panel de
        // atras deja de contar como superficie clickeable, que es lo que un
        // panel nunca tendria que haber sido.
        //
        // Y de paso arregla la otra mitad, la que no se habia reportado: con
        // el panel comiendose los clics tampoco se podia disparar hacia
        // arriba al centro mientras el espejo estuviera roto, porque el arco
        // pregunta `PointerOverUi.BlocksAttack()` antes de soltar la flecha.
        background.raycastTarget = false;

        Outline border = barObject.AddComponent<Outline>();
        border.effectColor = Edge;
        border.effectDistance = new Vector2(1f, -1f);

        // ====================== LOS DATOS SOLO EN MODO REPARACION ======================
        //
        // Antes la barra mostraba SIEMPRE las monedas y cuanto falta, incluso
        // peleando. Eran dos numeros encima de la pantalla que no servian
        // para nada mientras esquivabas: la pregunta "me alcanza?" recien
        // existe cuando ya decidiste ponerte a reparar.
        //
        // Ahora en combate la barra tiene lo minimo —reparar, pausa, salir—
        // y los numeros aparecen al entrar en el modo.
        coinsLabel = BuildReadout(rect, 10f, 46f,
            QuickShopIconFactory.Coin(16, Gold), Gold, out coinsReadout);

        // ====================== Y CUÁNTO FALTA EN TOTAL ======================
        //
        // Las monedas que tenés solas no alcanzan para decidir nada: el
        // jugador necesita saber si la obra entera le entra en el bolsillo o
        // si le conviene arreglar un pedazo y salir a juntar más. Es el dato
        // que convierte "clickeá hasta que se arregle" en una decisión.
        remainingLabel = BuildReadout(rect, 72f, 46f,
            MirrorRepairIconFactory.Build(), Pending, out remainingReadout);

        BuildRepairModeButton(rect, new Vector2(-96f, 0f));

        pauseIcon = BuildButton(rect, new Vector2(-68f, 0f),
            QuickShopIconFactory.Pause(20, Color.white), TogglePause);

        BuildButton(rect, new Vector2(-40f, 0f),
            QuickShopIconFactory.Close(20, new Color(1f, 0.6f, 0.55f)), Quit);
        muteIcon = BuildButton(rect, new Vector2(-12f, 0f),
            QuickShopIconFactory.Speaker(20, Color.white, PlayerHeadphoneMusic.RadioMuted), ToggleRadioMute);

        RefreshRepairModeVisual();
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

    private void BuildRepairModeButton(RectTransform parent, Vector2 position)
    {
        GameObject obj = new GameObject("ModoReparacion", typeof(RectTransform),
            typeof(Image), typeof(Button));
        repairModeButtonRoot = obj;
        obj.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(26f, 26f);

        repairModeBackground = obj.GetComponent<Image>();
        repairModeBackground.color = new Color(0.14f, 0.13f, 0.18f, 0.95f);

        Button button = obj.GetComponent<Button>();
        button.targetGraphic = repairModeBackground;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(ToggleRepairMode);

        repairModeOutline = obj.AddComponent<Outline>();
        repairModeOutline.effectDistance = new Vector2(1f, -1f);

        GameObject iconObject = new GameObject("Icono", typeof(RectTransform));
        iconObject.transform.SetParent(obj.transform, false);

        RectTransform iconRect = (RectTransform)iconObject.transform;
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(18f, 18f);

        repairModeIcon = iconObject.AddComponent<Image>();
        repairModeIcon.sprite = QuickShopIconFactory.Repair(20, Color.white);
        repairModeIcon.raycastTarget = false;
    }

    /// <summary>El latido que llama la atención sobre el botón de reparar.
    /// Sin escalar el tiempo: el espejo roto se puede mirar en pausa.</summary>
    private void TickCallPulse()
    {
        if (repairModeButtonRoot == null || RepairModeActive) return;

        float pulse = 1f + Mathf.Sin(Time.unscaledTime * CallPulseSpeed)
            * CallPulseAmount;

        repairModeButtonRoot.transform.localScale = Vector3.one * pulse;

        if (repairModeOutline == null) return;

        // El borde late con él: la escala sola se pierde en un botón de
        // veintiséis píxeles.
        float glow = 0.55f + Mathf.Sin(Time.unscaledTime * CallPulseSpeed) * 0.45f;
        repairModeOutline.effectColor = new Color(1f, 0.78f, 0.24f, glow);
    }

    private void RefreshRepairModeVisual()
    {
        if (repairModeBackground == null) return;

        // ====================== EL BOTON DICE QUE HACE AHORA ======================
        //
        // ====================== EL DIBUJO NO CAMBIA: PRENDE Y APAGA ======================
        //
        // Antes el icono cambiaba de llave a DAGA al entrar en modo
        // reparación, con el criterio de "el icono anuncia lo que va a pasar
        // al tocarlo". Se pidió lo contrario y tiene razón: dos dibujos
        // distintos en el mismo botón se leen como dos botones, y el jugador
        // pierde de vista cuál es.
        //
        // Ahora es siempre la herramienta de reparar, y lo que dice en cuál
        // de los dos estados está es que esté PRENDIDO o APAGADO: fondo
        // claro y borde fuerte reparando, fondo apagado en combate. Es la
        // misma regla que el botón de la tele del HUD.
        repairModeIcon.sprite = QuickShopIconFactory.Repair(20, Color.white);

        if (RepairModeActive)
        {
            repairModeBackground.color = new Color(0.34f, 0.24f, 0.12f, 1f);
            repairModeIcon.color = Gold;
            repairModeOutline.effectColor = new Color(1f, 0.78f, 0.24f, 1f);
            repairModeOutline.effectDistance = new Vector2(2f, -2f);
        }
        else
        {
            repairModeBackground.color = new Color(0.22f, 0.18f, 0.10f, 0.98f);

            // Apagado: el mismo martillo, atenuado. El color es lo que dice
            // que no está activo.
            repairModeIcon.color = new Color(Gold.r, Gold.g, Gold.b, 0.55f);
            repairModeOutline.effectColor = new Color(1f, 0.78f, 0.24f, 0.95f);
            repairModeOutline.effectDistance = new Vector2(2f, -2f);
        }

        // Y las dos lecturas solo existen reparando.
        if (coinsReadout != null && coinsReadout.activeSelf != RepairModeActive)
            coinsReadout.SetActive(RepairModeActive);

        if (remainingReadout != null && remainingReadout.activeSelf != RepairModeActive)
            remainingReadout.SetActive(RepairModeActive);

        // Y el botón deja de latir cuando ya lo encontraste.
        if (!RepairModeActive) return;

        if (repairModeButtonRoot != null)
            repairModeButtonRoot.transform.localScale = Vector3.one;
    }

    /// <summary>Un ícono con su número al lado. Los dos lecturas de la barra
    /// se arman igual, así que no hay forma de que queden desalineadas.</summary>
    /// <summary>Un bloque de lectura: icono + numero.
    ///
    /// ====================== VAN AGRUPADOS, Y HACE FALTA ======================
    ///
    /// Antes el icono y el numero se colgaban SUELTOS de la barra, uno al
    /// lado del otro. Funcionaba para mostrarlos, pero no para esconderlos:
    /// apagar su padre habria apagado la barra entera, iconos de pausa y
    /// salir incluidos.
    ///
    /// Ahora los dos cuelgan de un contenedor transparente que se devuelve
    /// en `group`, y apagar eso apaga el bloque y nada mas.</summary>
    private Text BuildReadout(RectTransform parent, float x, float width,
        Sprite icon, Color ink, out GameObject group)
    {
        GameObject container = new GameObject("Lectura", typeof(RectTransform));
        container.transform.SetParent(parent, false);
        group = container;

        RectTransform containerRect = (RectTransform)container.transform;
        containerRect.anchorMin = Vector2.zero;
        containerRect.anchorMax = Vector2.one;
        containerRect.offsetMin = Vector2.zero;
        containerRect.offsetMax = Vector2.zero;

        parent = containerRect;

        GameObject iconObject = new GameObject("Icono", typeof(RectTransform));
        iconObject.transform.SetParent(parent, false);

        RectTransform iconRect = (RectTransform)iconObject.transform;
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(x, 0f);
        iconRect.sizeDelta = new Vector2(15f, 15f);

        Image image = iconObject.AddComponent<Image>();
        image.sprite = icon;
        image.raycastTarget = false;

        GameObject labelObject = new GameObject("Numero", typeof(RectTransform));
        labelObject.transform.SetParent(parent, false);

        RectTransform labelRect = (RectTransform)labelObject.transform;
        labelRect.anchorMin = new Vector2(0f, 0.5f);
        labelRect.anchorMax = new Vector2(0f, 0.5f);
        labelRect.pivot = new Vector2(0f, 0.5f);
        labelRect.anchoredPosition = new Vector2(x + 18f, 0f);
        labelRect.sizeDelta = new Vector2(width - 18f, 20f);

        Text label = labelObject.AddComponent<Text>();
        label.font = UiFont.Pixel;
        label.fontSize = 14;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleLeft;
        label.color = ink;
        label.raycastTarget = false;

        Outline outline = labelObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.04f, 0.03f, 0.06f, 0.95f);
        outline.effectDistance = new Vector2(1f, -1f);

        return label;
    }

    private Image BuildButton(RectTransform parent, Vector2 position, Sprite icon,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject obj = new GameObject("Boton", typeof(RectTransform),
            typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(26f, 26f);

        Image background = obj.GetComponent<Image>();
        background.color = new Color(0.14f, 0.13f, 0.18f, 0.95f);

        Button button = obj.GetComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(onClick);

        GameObject iconObject = new GameObject("Icono", typeof(RectTransform));
        iconObject.transform.SetParent(obj.transform, false);

        RectTransform iconRect = (RectTransform)iconObject.transform;
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(18f, 18f);

        Image image = iconObject.AddComponent<Image>();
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
                ? QuickShopIconFactory.Play(20, Color.white)
                : QuickShopIconFactory.Pause(20, Color.white);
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
        bool quiereMartillo = MirrorShardBlockers.BlocksCombatAt(Input.mousePosition);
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
        UpdateCursor();
        RefreshMuteIcon();

        TickCallPulse();

        bool gameplayPaused = RepairSuspended;
        if (gameplayPaused != lastGameplayPaused)
        {
            lastGameplayPaused = gameplayPaused;
            MirrorShardBlockers.Refresh();
        }
        // La pausa y la reaparición suspenden los controles, conservando la
        // elección de reparación hasta que el jugador vuelva a jugar.
        if (repairModeButtonRoot != null && repairModeButtonRoot.activeSelf == gameplayPaused)
            repairModeButtonRoot.SetActive(!gameplayPaused);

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
                ? new Color(0.95f, 0.62f, 0.58f)
                : Pending;
        }

        // Este Canvas está deliberadamente por encima de todo, así que
        // también quedaría encima del menú de Game Over y de la Tienda. Es
        // el mismo bug que ya tuvieron los botones del mundo, y se contesta
        // en el mismo lugar (ver `FullScreenPanels`).
        if (bar != null) bar.gameObject.SetActive(!FullScreenPanels.AnyOpen);
    }
}
