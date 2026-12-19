using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Los carteles de aviso del juego, centrados arriba en pantalla. Dos modos,
/// los dos con el mismo diseño (ver `ScreenBannerFactory`):
///
/// - `Show` — aviso normal, tamaño mediano: desbloqueaste una habilidad,
///   subiste un nivel de mejora, etc.
/// - `ShowAlert` — alerta grande, bien arriba, con latido en las franjas de
///   acento y más tiempo en pantalla: algo que el jugador NO se puede perder
///   aunque esté peleando y mirando a otra parte. La usa la Ronda de Asalto.
///
/// Vive en el Canvas de la UI, no en el mundo: así siempre se ve por encima
/// de todo sin pelear con el sorting de los sprites (por eso antes se veía
/// "por debajo" de otras cosas, además de salir chico).
/// </summary>
public class AbilityUnlockBanner : MonoBehaviour
{
    [Tooltip("El Text viejo asignado a mano. Se apaga solo: el cartel ahora se arma por código con el estilo compartido (ver ScreenBannerFactory).")]
    [SerializeField] private Text label;
    [SerializeField] private float visibleDuration = 2.5f;
    [SerializeField] private float fadeDuration = 0.5f;

    [Header("Aviso normal (desbloqueos, mejoras)")]
    [SerializeField] private Vector2 bannerPosition = new Vector2(0f, -120f);
    [SerializeField] private int headlineFontSize = 42;
    [SerializeField] private int subtitleFontSize = 18;

    [Header("Alerta grande (Ronda de Asalto) — más arriba, más grande y con latido, para que no se pase por alto")]
    [Tooltip("Bien pegada al borde de arriba, igual que el cartel de la presentación del nivel.")]
    [SerializeField] private Vector2 alertBannerPosition = new Vector2(0f, -34f);
    [SerializeField] private int alertHeadlineFontSize = ScreenBannerFactory.AlertHeadlineFontSize;
    [SerializeField] private int alertSubtitleFontSize = ScreenBannerFactory.AlertSubtitleFontSize;
    [Tooltip("Más que el aviso normal: una alerta de ronda tiene que aguantar en pantalla mientras ya empezaron a salir enemigos.")]
    [SerializeField] private float alertVisibleDuration = 4f;
    [Tooltip("Latidos por segundo de las franjas rojas durante la alerta.")]
    [SerializeField] private float alertPulsesPerSecond = 1.6f;
    [SerializeField] [Range(0f, 1f)] private float alertPulseMinAlpha = 0.25f;

    [Header("Tamaño reducido mientras el juego CORRE (ver ScreenBannerFactory.LivePlayScale)")]
    [Tooltip("Destildalo para volver al comportamiento viejo: el cartel grande siempre, pausado o no.\n\nEl juego trabaja a 800x600, asi que el cartel de siempre ocupa el 77% del ancho de pantalla y su titular un sexto del alto por renglon. Eso esta bien con el juego detenido; peleando, tapa justo lo que hay que mirar. Con esto, un cartel que sale sin pausa se dibuja al 60%.")]
    [SerializeField] private bool shrinkWhilePlaying = true;

    [Header("Entrada (el cartel aparece de golpe con un rebote corto, no así nomás)")]
    [SerializeField] private float popInDuration = 0.26f;
    [SerializeField] private float popInStartScale = 0.8f;

    [Header("Colores (el estilo compartido, ver ScreenBannerFactory)")]
    [SerializeField] private Color headlineColor = new Color(1f, 0.82f, 0.25f);
    [SerializeField] private Color subtitleColor = new Color(0.9f, 0.92f, 0.96f);
    [SerializeField] private Color backgroundColor = new Color(0.05f, 0.04f, 0.07f, 0.88f);
    [SerializeField] private Color accentColor = new Color(0.85f, 0.2f, 0.18f);

    private Coroutine activeRoutine;
    private ScreenBannerFactory.Parts banner;
    private GameObject shopPanel;
    private bool allowedDuringPause;

    // ====================== DONDE ESTA EL CARTEL, EN PANTALLA ======================
    //
    // Lo pregunta el cristal roto (ver `MirrorShardBlockers`): el cartel se
    // dibuja DEBAJO del efecto del espejo —queda bien asi— pero el cartelito
    // de pagar del pedazo que tiene detras se le encima al texto y los dos
    // se vuelven ilegibles. Escondiendo solo ese, el aviso se lee y el resto
    // de los pedazos siguen cobrables.
    //
    // VA EN COORDENADAS DE PANTALLA y no de Canvas: el cartel vive en el
    // Canvas del juego (Screen Space - Camera) y los pedazos en uno en
    // Overlay. La pantalla es el unico sistema que los dos comparten.
    private static readonly List<AbilityUnlockBanner> visibleBanners = new List<AbilityUnlockBanner>();
    private static readonly List<AbilityUnlockBanner> instances = new List<AbilityUnlockBanner>();
    private static bool suppressedForGameOver;
    private static bool suppressedForPause;

    /// <summary>Los rectangulos que ocupan los carteles visibles ahora mismo,
    /// en pixeles de pantalla. Vacio si no hay ninguno.</summary>
    public static void CollectScreenRects(List<Rect> into)
    {
        if (into == null) return;

        into.Clear();

        for (int i = 0; i < visibleBanners.Count; i++)
        {
            AbilityUnlockBanner one = visibleBanners[i];
            if (one == null || one.banner.Rect == null) continue;
            if (one.banner.Root == null || !one.banner.Root.activeSelf) continue;

            one.banner.Rect.GetWorldCorners(cornerBuffer);

            Canvas canvas = one.banner.Rect.GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? (canvas.worldCamera != null ? canvas.worldCamera : Camera.main)
                : null;

            Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, cornerBuffer[0]);
            Vector2 max = RectTransformUtility.WorldToScreenPoint(camera, cornerBuffer[2]);

            into.Add(new Rect(
                Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y),
                Mathf.Abs(max.x - min.x), Mathf.Abs(max.y - min.y)));
        }
    }

    private static readonly Vector3[] cornerBuffer = new Vector3[4];

    // ====================== CON EL CRISTAL ROTO, POR ENCIMA ======================
    //
    // Pedido: "alerta de mensaje de que rompiste un espejo: quiero que salga
    // arriba del efecto del espejo roto para entender bien el mensaje".
    //
    // El cartel vive en el Canvas del juego, que esta en Screen Space -
    // Camera: lo dibuja la camara, asi que el post-proceso del cristal roto
    // lo agarra igual que al mundo y sale partido y borroso. El comentario de
    // mas arriba decia "queda bien asi" — para un aviso cualquiera pasa, pero
    // el aviso que EXPLICA COMO REPARAR EL VIDRIO no puede salir ilegible
    // detras del vidrio. Es la peor version posible del chiste, y ya estaba
    // dicho asi en `TopmostCanvas` cuando lo mismo le paso al reflejo.
    //
    // El precedente entero esta resuelto: `MirrorShade` usa
    // `OverlaySpeechBubble`, y `TopmostCanvas.GetMatchingGameCanvas` existe
    // exactamente para MUDAR algo armado para el Canvas del juego a un Canvas
    // en Overlay sin que le cambie el tamanio ni el lugar.
    //
    // Se muda MIENTRAS EL CRISTAL ESTE ROTO y vuelve al irse. No solo el
    // aviso de rotura: cualquier aviso que salga con el vidrio partido tiene
    // el mismo problema, y eso es justo lo que pide el item del margen
    // ("aunque sean alertas de fondo se miran feas encimadas").
    private Transform homeParent;
    private static Canvas overlayCanvas;

    /// <summary>Por encima de los pedazos del cristal (4900) y por DEBAJO del
    /// tablero de reparacion (5000).
    ///
    /// El orden importa en los dos sentidos: arriba de los pedazos para que
    /// el post-proceso y los cartelitos de pagar no lo tapen, y abajo del
    /// tablero para que el tablero siga siendo clickeable — Unity prueba los
    /// Canvas de mayor a menor y el de arriba se come el clic.</summary>
    private const int MirrorAlertOrder = 4950;

    /// <summary>Deja el cartel en el Canvas que le toca para este momento.
    ///
    /// Se llama justo antes de mostrarlo, no en `Awake`: el cristal se rompe
    /// a mitad de partida.</summary>
    private void EnsureCanvasForMirror()
    {
        if (banner == null || banner.Rect == null) return;
        if (homeParent == null) homeParent = banner.Rect.parent;

        Transform wanted = homeParent;

        if (MirrorShatterEffect.Active)
        {
            if (overlayCanvas == null)
            {
                overlayCanvas = TopmostCanvas.GetMatchingGameCanvas(
                    "CanvasAvisosSobreCristal", MirrorAlertOrder);
            }

            if (overlayCanvas != null) wanted = overlayCanvas.transform;
        }

        if (wanted != null && banner.Rect.parent != wanted)
        {
            // `false` para que conserve su `anchoredPosition` y su tamanio:
            // los dos Canvas comparten la escala a proposito (ver
            // `GetMatchingGameCanvas`).
            banner.Rect.SetParent(wanted, false);
        }
    }

    private void Awake()
    {
        if (!instances.Contains(this)) instances.Add(this);
        shopPanel = UiFind.InCanvas("ShopPanel");

        // OJO: acá antes decía `label.gameObject.SetActive(false)` y eso era
        // un bug que rompía TODOS los carteles del juego. El componente está
        // puesto sobre el mismo GameObject que ese Text viejo ("Text" en la
        // escena), así que apagar `label.gameObject` era apagarse a sí mismo
        // — y Unity no arranca corrutinas de un objeto inactivo, con lo cual
        // `Show`/`ShowAlert` no hacían absolutamente nada (de ahí que la
        // alerta de Ronda de Asalto "no saliera nunca"). Se apaga solo el
        // componente Text, que es lo único que se quería ocultar.
        if (label != null) label.enabled = false;

        banner = ScreenBannerFactory.Build("ScreenBanner", bannerPosition, headlineFontSize, subtitleFontSize,
            headlineColor, subtitleColor, backgroundColor, accentColor);
    }

    private void Update()
    {
        // El minijuego sigue corriendo, así que la alerta conserva su tiempo
        // normal de vida; solo se oculta visualmente mientras el libro está
        // encima. Si expira durante la lectura, no reaparece al cerrar.
        if (FullScreenPanels.ContentWindowOpen && !allowedDuringPause)
        {
            SetHiddenForContentWindow(true);
            return;
        }

        if (hiddenForContentWindow) SetHiddenForContentWindow(false);

        // Cubre cualquier apertura de pausa/tienda que no haya pasado por el
        // botón habitual. El aviso excepcional de Game Over se conserva.
        if (FullScreenPanels.AnyOpen && !allowedDuringPause)
        {
            DismissImmediately();
            return;
        }

        if (shopPanel == null) shopPanel = UiFind.InCanvas("ShopPanel");
        if (shopPanel != null && shopPanel.activeInHierarchy) DismissImmediately();
    }

    /// <summary>Descarta avisos activos y en cola justo antes de abrir la
    /// tienda. Los siguientes avisos se aceptan de nuevo al cerrarla.</summary>
    public static void DismissForShop()
    {
        for (int i = instances.Count - 1; i >= 0; i--)
        {
            AbilityUnlockBanner one = instances[i];
            if (one == null) instances.RemoveAt(i);
            else one.DismissImmediately();
        }
    }

    /// <summary>Oculta temporalmente las alertas de gameplay al abrir una
    /// ventana de contenido. Su tiempo de vida sigue corriendo debajo del
    /// libro y no reaparecen si expiran mientras está abierto.</summary>
    public static void HideForContentWindow()
    {
        for (int i = instances.Count - 1; i >= 0; i--)
        {
            AbilityUnlockBanner one = instances[i];
            if (one == null) instances.RemoveAt(i);
            else one.SetHiddenForContentWindow(true);
        }
    }

    private void SetHiddenForContentWindow(bool hidden)
    {
        hiddenForContentWindow = hidden;
        if (banner.Root == null) return;

        bool shouldBeVisible = !hidden && showing && visibleBanners.Contains(this);
        if (banner.Root.activeSelf != shouldBeVisible)
            banner.Root.SetActive(shouldBeVisible);
    }

    /// <summary>Descarta avisos actuales y rechaza nuevos mientras el menú
    /// de pausa esté abierto. El consejo contextual de Game Over usa la ruta
    /// explícita que permite mostrarse sobre su menú.</summary>
    public static void DismissForPause()
    {
        suppressedForPause = true;
        for (int i = instances.Count - 1; i >= 0; i--)
        {
            AbilityUnlockBanner one = instances[i];
            if (one == null) instances.RemoveAt(i);
            else one.DismissImmediately();
        }
    }

    public static void ResumeAfterPause()
    {
        suppressedForPause = false;
    }

    public static void SuppressForGameOver()
    {
        suppressedForGameOver = true;
        for (int i = instances.Count - 1; i >= 0; i--)
        {
            AbilityUnlockBanner one = instances[i];
            if (one == null) instances.RemoveAt(i);
            else one.DismissImmediately();
        }
    }

    public static void ResumeAfterGameOver()
    {
        suppressedForGameOver = false;
    }

    private void DismissImmediately()
    {
        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }

        queue.Clear();
        showing = false;
        pendingExtraHold = 0f;
        visibleBanners.Remove(this);
        BannerStack.Release(this);

        if (banner.Root != null) banner.Root.SetActive(false);
        if (banner.Group != null) banner.Group.alpha = 0f;
    }

    private void OnDestroy()
    {
        instances.Remove(this);
        visibleBanners.Remove(this);
        BannerStack.Release(this);
    }

    public void Show(string message)
    {
        Show(message, null);
    }

    /// <summary>Aviso normal. El titular grande dice QUÉ pasó y la línea
    /// chica, qué significa (el subtítulo es opcional).</summary>
    public void Show(string message, string detail)
    {
        Play(message, detail, false);
    }

    /// <summary>Alerta imposible de pasar por alto: el mismo cartel pero
    /// grande, bien arriba, latiendo y más tiempo en pantalla.</summary>
    public void ShowAlert(string message, string detail)
    {
        Play(message, detail, true);
    }

    private float pendingExtraHold;

    // ====================== NINGUN AVISO SE PIERDE ======================
    //
    // `Play` hacia `StopCoroutine` y arrancaba de nuevo: el aviso que estaba
    // en pantalla se cortaba a la mitad y lo reemplazaba el nuevo. Con dos
    // cosas pasando a la vez —un cofre que suelta una habilidad mientras se
    // rompe un espejo— el jugador veia el primero medio segundo y nunca se
    // enteraba de que decia.
    //
    // Ahora se ENCOLAN. El que esta se termina de leer y el siguiente sale
    // despues, y si hay varios esperando salen en orden. Es la diferencia
    // entre "se encimaron" y "hay cola".
    //
    // CON UN TOPE, porque una cola sin fin es su propio problema: veinte
    // avisos encolados son veinte segundos en los que lo que el jugador ve no
    // tiene nada que ver con lo que esta pasando. Pasado el tope se descarta
    // el MAS VIEJO de los que esperan — nunca el que se esta mostrando, y
    // nunca el recien llegado, que es el que corresponde a lo que acaba de
    // ocurrir.
    private const int MaxQueued = 4;

    private struct Pending
    {
        public string Message;
        public string Detail;
        public bool Alert;
        public float ExtraHold;
    }

    private readonly System.Collections.Generic.List<Pending> queue =
        new System.Collections.Generic.List<Pending>();

    private bool showing;
    private bool hiddenForContentWindow;

    /// <summary>La misma alerta pero mas tiempo en pantalla.
    ///
    /// Existe para los textos que no son un aviso sino una FRASE: el gato que
    /// acabas de liberar agradeciendote, por ejemplo. Un aviso se lee de un
    /// vistazo y cuatro segundos le sobran; una frase hay que leerla entera, y
    /// con los cuatro de siempre se iba a mitad de camino.</summary>
    public void ShowAlert(string message, string detail, float extraSeconds)
    {
        pendingExtraHold = Mathf.Max(0f, extraSeconds);
        Play(message, detail, true);
    }

    /// <summary>La misma alerta, para quien no tenga la referencia a mano.
    ///
    /// La usan las habilidades que se agregan por codigo y no tienen como
    /// cablear este objeto desde el Inspector (ver `CobraAbility`). Si no hay
    /// cartel en la escena no pasa nada: el aviso se pierde, pero nada
    /// revienta.</summary>
    public static void Alert(string message, string detail)
    {
        AbilityUnlockBanner banner = FindObjectOfType<AbilityUnlockBanner>();
        if (banner != null) banner.ShowAlert(message, detail);
    }

    /// <summary>Excepción contextual para el aviso de empezar de nuevo por
    /// fractura severa. Las demás alertas siguen suprimidas durante Game Over.</summary>
    public static void AlertForGameOver(string message, string detail)
    {
        AbilityUnlockBanner banner = FindObjectOfType<AbilityUnlockBanner>();
        if (banner != null) banner.Play(message, detail, true, true);
    }

    private void Play(string message, string detail, bool alert, bool allowDuringGameOver = false)
    {
        if ((suppressedForGameOver || suppressedForPause) && !allowDuringGameOver)
            return;
        if (!allowDuringGameOver
            && (FullScreenPanels.AnyOpen || FullScreenPanels.ContentWindowOpen)) return;
        if (banner == null) return;
        allowedDuringPause = allowDuringGameOver;
        if (shopPanel == null) shopPanel = UiFind.InCanvas("ShopPanel");
        if (shopPanel != null && shopPanel.activeInHierarchy)
        {
            DismissImmediately();
            return;
        }

        Pending entry = new Pending
        {
            Message = message,
            Detail = detail,
            Alert = alert,
            ExtraHold = pendingExtraHold,
        };

        // El pedido de tiempo extra viaja CON su aviso, no como estado del
        // cartel: si se quedara suelto, el que lo pidio podria terminar
        // esperando detras de otro y el extra se lo llevaria el de adelante.
        pendingExtraHold = 0f;

        queue.Add(entry);
        while (queue.Count > MaxQueued) queue.RemoveAt(0);

        if (!showing) activeRoutine = StartCoroutine(DrainQueue());
    }

    /// <summary>Saca los avisos encolados de a uno, en orden.</summary>
    private IEnumerator DrainQueue()
    {
        showing = true;

        while (queue.Count > 0)
        {
            Pending next = queue[0];
            queue.RemoveAt(0);

            yield return ShowRoutine(next.Message, next.Detail, next.Alert, next.ExtraHold);
        }

        showing = false;
        activeRoutine = null;
    }

    private IEnumerator ShowRoutine(string message, string detail, bool alert, float extraHold)
    {
        int headline = alert ? alertHeadlineFontSize : headlineFontSize;
        int subtitle = alert ? alertSubtitleFontSize : subtitleFontSize;
        float width = ScreenBannerFactory.PanelWidth;

        // EL TAMAÑO SE DECIDE AL MOSTRARLO, no al armarlo, y eso es lo
        // importante: el mismo cartel sale grande cuando el juego esta
        // detenido (ahi ES la pantalla) y chico cuando sale encima del
        // gameplay (ahi estorba). Un aviso de habilidad desbloqueada puede
        // tocar cualquiera de los dos casos — la Tienda pausa, un cofre
        // abierto a mitad de ronda no — asi que no se puede resolver una sola
        // vez en el `Awake`.
        if (shrinkWhilePlaying && ScreenBannerFactory.IsLivePlay)
        {
            headline = ScreenBannerFactory.LivePlayFontSize(headline);
            subtitle = ScreenBannerFactory.LivePlayFontSize(subtitle);
            width = ScreenBannerFactory.LivePlayPanelWidth;
        }

        ScreenBannerFactory.ApplySize(banner, headline, subtitle, width);

        // La posicion NO cambia con el tamaño. El pivote del panel es su borde
        // de ARRIBA, asi que un cartel mas chico sigue arrancando a la misma
        // altura y simplemente termina antes: no queda ningun hueco raro
        // arriba, y la altura a la que el jugador ya aprendio a buscar los
        // avisos se mantiene.
        // ====================== EL CARRIL ======================
        //
        // La altura de siempre es la del carril 0. Si hay otra ventana de
        // aviso ocupandolo (ver `BannerStack`), este baja un escalon en vez de
        // dibujarse encima — que era el "quedan encimadas" del reporte.
        Vector2 basePosition = alert ? alertBannerPosition : bannerPosition;
        float lane = BannerStack.Claim(this);

        // Con el cristal roto el cartel se muda a un Canvas en Overlay, que
        // el post-proceso no toca. Ver `EnsureCanvasForMirror`.
        EnsureCanvasForMirror();

        banner.Rect.anchoredPosition = new Vector2(basePosition.x, basePosition.y - lane);

        // Y se le avisa a la fila en el mismo cuadro en que se coloca. No
        // mueve nada —ya esta en su lugar— pero deja la marca de "este lo
        // manejo yo", y sin eso habria un cuadro en que `TopAlertMargin`
        // tambien le escribiria la posicion y el cartel pegaria un saltito al
        // aparecer. Ver `BannerStack.Manages`.
        BannerStack.Slide(this, banner.Rect, basePosition);

        banner.Headline.text = GameLanguage.Translate(message);
        banner.Subtitle.text = GameLanguage.Translate(detail ?? "");
        banner.Subtitle.gameObject.SetActive(!string.IsNullOrEmpty(detail));

        // Último hijo del Canvas = se dibuja por encima de todo lo demás. Hace
        // falta porque hay UI que se arma más tarde por código (la barra de
        // compra rápida, la tira de habilidades, los paneles de la Tienda) y
        // esa, al ser hermana más nueva, taparía el cartel.
        banner.Root.transform.SetAsLastSibling();
        banner.Root.SetActive(!hiddenForContentWindow);

        if (!visibleBanners.Contains(this)) visibleBanners.Add(this);
        banner.Group.alpha = 1f;
        ScreenBannerFactory.SetAccentAlpha(banner, 1f);

        yield return PopIn();

        // Todo con tiempo SIN escalar: si el aviso cae justo cuando algo
        // pausa el juego (`Time.timeScale = 0`, como hace la Tienda), con
        // tiempo normal el cartel se quedaría congelado en pantalla para
        // siempre en vez de cumplir su tiempo y desaparecer.
        float hold = alert ? alertVisibleDuration : visibleDuration;

        // Un pedido puntual puede estirarlo. Se consume y se limpia: el
        // siguiente cartel vuelve a durar lo de siempre, asi que nadie hereda
        // sin querer el tiempo que pidio otro.
        hold += extraHold;
        float t = 0f;
        while (t < hold)
        {
            t += Time.unscaledDeltaTime;

            // Si el aviso que estaba encima se fue, este sube a ocupar su
            // lugar — deslizandose, no saltando.
            BannerStack.Slide(this, banner.Rect, basePosition);

            if (alert)
            {
                float pulse = Mathf.Abs(Mathf.Sin(t * Mathf.PI * alertPulsesPerSecond));
                ScreenBannerFactory.SetAccentAlpha(banner, Mathf.Lerp(alertPulseMinAlpha, 1f, pulse));
            }

            yield return null;
        }

        t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            banner.Group.alpha = 1f - Mathf.Clamp01(t / fadeDuration);
            BannerStack.Slide(this, banner.Rect, basePosition);
            yield return null;
        }

        banner.Root.SetActive(false);

        // Y si mientras tanto lo escondio el menu o un libro, que no lo
        // vuelvan a prender: ya cumplio su tiempo. Ver
        // `GameplayHudHider.Forget`, que cuenta el defecto entero.
        GameplayHudHider.Forget(banner.Root);

        visibleBanners.Remove(this);

        // SE SUELTA EL CARRIL AL IRSE, no antes: mientras se desvanece sigue
        // ocupando lugar, y otro aviso que entrara ahi en ese medio segundo se
        // le dibujaria encima — que es exactamente lo que esto vino a evitar.
        BannerStack.Release(this);

        // `activeRoutine` lo limpia `DrainQueue` al vaciarse la cola: ponerlo
        // en null aca cortaria la cadena y los avisos que esperan no saldrian
        // nunca.
    }

    /// <summary>Entra creciendo con un rebote corto (ease-out-back): pasa un
    /// poco de su tamaño final y vuelve. Un cartel que aparece así se nota
    /// con el rabillo del ojo; uno que aparece sin más, no.</summary>
    private IEnumerator PopIn()
    {
        float t = 0f;
        while (t < popInDuration)
        {
            t += Time.unscaledDeltaTime;
            float frac = Mathf.Clamp01(t / popInDuration);
            float scale = Mathf.LerpUnclamped(popInStartScale, 1f, EaseOutBack(frac));
            banner.Rect.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }

        banner.Rect.localScale = Vector3.one;
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float d = x - 1f;
        return 1f + c3 * d * d * d + c1 * d * d;
    }
}
