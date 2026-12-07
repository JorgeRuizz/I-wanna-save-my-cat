using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// La CARTA de la maldición activa: título, ícono, qué te hizo, y el tiempo
/// que le queda, todo en una sola pieza.
///
/// ====================== ERAN DOS COSAS SUELTAS ======================
///
/// Cuando una maldición se activaba pasaban dos cosas que no se conocían: un
/// cartel (`AbilityUnlockBanner`) con el título, que se leía cuatro segundos
/// y se iba, y esta ventana, un rectángulo con el mismo título repetido y una
/// barra. O sea que el título salía dos veces, la explicación una sola y
/// fugaz, y el tiempo restante aparte.
///
/// Ahora es UNA carta y responde las cuatro preguntas juntas: qué me cayó,
/// cómo se ve, qué me hace, y cuánto falta.
///
/// ====================== POR QUE UNA CARTA Y NO UN PANEL MAS LINDO ======================
///
/// Porque el juego ya tiene un idioma para "esto que te tocó": las cartas
/// verticales de las habilidades (`AbilityCardFactory`, la ruleta de los
/// huevos). Una maldición es exactamente eso con el signo cambiado — algo que
/// te tocó y modifica cómo jugás — así que usa el mismo marco.
///
/// Lo único que cambia es la paleta: morado oscuro en vez del color de
/// familia. Y eso basta, porque el color ES el idioma: en este juego el
/// morado es de las Grietas y de lo que sale de ellas.
///
/// ====================== LA BARRA SIGUE SIENDO UNA BARRA ======================
///
/// Pedido textual del lote anterior: "un progress bar a la inversa que diga
/// visualmente sin texto cuánto tiempo le queda". Se mantiene tal cual,
/// ahora al pie de la carta: arranca llena y se vacía, sin números. Un
/// contador invita a mirarlo; una barra se lee de reojo en medio de una
/// pelea, que es exactamente cuando hay que leerla.
///
/// ====================== Y NO SE ENCIMA CON NADA ======================
///
/// Pide carril a `BannerStack` igual que los avisos, así que si justo salta
/// una alerta al mismo tiempo, una de las dos baja un escalón en vez de
/// dibujarse encima de la otra.
/// </summary>
public class CurseStatusWindow : MonoBehaviour
{
    /// <summary>Arriba a la derecha, lejos del HUD de la izquierda y del
    /// minimapa de abajo: es información de fondo, no el centro de la
    /// atención.</summary>
    private static readonly Vector2 BasePosition = new Vector2(-14f, -108f);

    /// <summary>El morado de las Grietas. Es el mismo que ya usan la Grieta,
    /// el estallido del espejo y la tensión del Lazo: que una maldición salga
    /// de este color es lo que la ata a su causa sin explicarla.</summary>
    private static readonly Color Curse = new Color(0.52f, 0.28f, 0.78f);

    private static readonly Color BarFull = new Color(0.72f, 0.42f, 1f);
    private static readonly Color BarLow = new Color(1f, 0.52f, 0.35f);

    private static CurseStatusWindow current;
    private static bool miniGameBookSuppressed;

    private RectTransform rect;
    private AbilityCardFactory.Card card;
    private Image barFill;

    private float total;
    private bool claimed;
    private bool curseActive;

    /// <summary>La carta es parte del HUD del gameplay. Si aparece durante un
    /// minijuego o mientras otro panel oculta el HUD, se conserva su estado y
    /// se vuelve a mostrar al cerrar el panel.</summary>
    public static void SetMiniGameBookSuppressed(bool suppressed)
    {
        miniGameBookSuppressed = suppressed || AbilityBookWindow.IsOpen;
        RefreshForHudState();
    }

    public static void RefreshForHudState()
    {
        if (current != null) current.RefreshVisibility();
    }

    /// <summary>Prende (o actualiza) la carta de la maldición en curso.
    /// Idempotente: llamarla con otra maldición reemplaza el contenido en vez
    /// de abrir una segunda carta.</summary>
    public static void Show(RiftCurseKind kind, string headline, string detail,
        float seconds)
    {
        if (current == null) current = Build();
        if (current == null) return;

        current.total = Mathf.Max(0.01f, seconds);
        current.curseActive = true;
        if (AbilityBookWindow.IsOpen) miniGameBookSuppressed = true;

        AbilityCardFactory.FillPlain(current.card, "MALDICIÓN", headline, detail,
            IconOf(kind), Curse);

        current.RefreshVisibility();
    }

    /// <summary>La maldición terminó: la carta se va y suelta su carril.</summary>
    public static void Hide()
    {
        if (current == null) return;

        current.curseActive = false;
        current.RefreshVisibility();

        // Lo mismo que el cartel de aviso: si el menu o un libro la
        // escondieron mientras la maldicion corria, que no la devuelvan al
        // cerrarse. Ver `GameplayHudHider.Forget`.
        GameplayHudHider.Forget(current.gameObject);
    }

    private void RefreshVisibility()
    {
        bool show = curseActive && !miniGameBookSuppressed
            && !GameplayHudHider.IsHidden;
        if (gameObject.activeSelf != show) gameObject.SetActive(show);

        if (show && !claimed)
        {
            claimed = true;
            BannerStack.Claim(this);
        }
        else if (!show && claimed)
        {
            claimed = false;
            BannerStack.Release(this);
        }
    }

    /// <summary>Cuánto le queda, de 1 (recién empezada) a 0 (terminando). Lo
    /// manda `RiftCurse`, que es el único que sabe la cuenta de verdad —
    /// tener acá un segundo reloj sería tener dos relojes que se desfasan.</summary>
    public static void SetRemaining(float seconds)
    {
        if (current == null || !current.gameObject.activeSelf) return;

        float fraction = Mathf.Clamp01(seconds / current.total);

        if (current.barFill != null)
        {
            // ====================== SE VACIA CON ANCLAS, NO CON fillAmount ======================
            //
            // `Image.Type.Filled` NO HACE NADA SIN SPRITE. Una `Image` sin
            // sprite dibuja un rectangulo liso y se saltea el tipo entero:
            // `fillAmount` se podia escribir todo lo que uno quisiera y la
            // barra se quedaba llena. Ese era el defecto reportado.
            //
            // Con anclas no hace falta ningun sprite: el relleno va pegado al
            // borde IZQUIERDO y su borde derecho se corre hacia la izquierda
            // a medida que baja el tiempo. Es la misma forma que usan las dos
            // barras del Lazo (`LassoStatusBars.SetBar`), y es lo que se pidio
            // para todas: que se vacien de derecha a izquierda contra un fondo
            // oscuro, en vez de encogerse hacia el centro.
            RectTransform fillRect = (RectTransform)current.barFill.transform;
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(fraction, 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            // El último quinto avisa con el color: el "ya casi" se lee sin
            // medir la barra con la vista.
            current.barFill.color = fraction <= 0.2f
                ? BarLow
                : Color.Lerp(BarLow, BarFull, Mathf.InverseLerp(0.2f, 0.45f, fraction));
        }

        if (current.rect != null) BannerStack.Slide(current, current.rect, BasePosition);
    }

    /// <summary>El dibujo de cada maldición.
    ///
    /// ====================== FORMAS QUE YA EXISTEN ======================
    ///
    /// Son los íconos de `QuickShopIconFactory`, los mismos de la tienda
    /// rápida. Nueve dibujos nuevos habrían sido nueve archivos que mantener
    /// para que se vean en una carta que dura treinta segundos.
    ///
    /// Lo que importa de cada elección es que la forma diga el EFECTO, no el
    /// nombre: el jugador la ve de reojo y tiene que acordarse de qué le está
    /// pasando, no leer un acertijo.</summary>
    private static Sprite IconOf(RiftCurseKind kind)
    {
        switch (kind)
        {
            // Una pantalla: lo que se dio vuelta es la vista, no el mundo.
            case RiftCurseKind.CamaraInvertida:
                return QuickShopIconFactory.RetroTv(64, Color.white);

            // Un imán: hacia dónde vas lo decide otro.
            case RiftCurseKind.ControlesInvertidos:
                return QuickShopIconFactory.Magnet(64, Color.white);

            // Un bloque macizo: lo aprendido está tapado.
            case RiftCurseKind.SinMejoras:
                return QuickShopIconFactory.Block(64, Color.white);

            // La espiral del mareo.
            case RiftCurseKind.PasoBorracho:
                return QuickShopIconFactory.Spiral(64, Color.white, 3);

            // Las flechas de tamaño.
            case RiftCurseKind.Empequenecido:
                return QuickShopIconFactory.Expand(64, Color.white);

            case RiftCurseKind.LavaCreciente:
                return QuickShopIconFactory.Flame(64, Color.white);

            // Una bolsa: lo que hacen es llevarse cosas.
            case RiftCurseKind.FantasmasLadrones:
                return QuickShopIconFactory.Bag(64, Color.white);

            // Una bomba: cada frase que se te escapa te explota encima.
            case RiftCurseKind.LenguaDesatada:
                return QuickShopIconFactory.Bomb(64, Color.white);

            // Una hoja: podés todo, pero cortás menos.
            case RiftCurseKind.SombraPropia:
                return QuickShopIconFactory.Blade(64, Color.white);

            default:
                return QuickShopIconFactory.Spiral(64, Color.white, 3);
        }
    }

    private static CurseStatusWindow Build()
    {
        // Fuera del cristal roto, igual que los carteles: este Canvas se
        // compone despues de la camara, asi que el post-proceso del espejo
        // no lo deforma. Ver `TopmostCanvas.Order.Banner`.
        Canvas canvasComp = TopmostCanvas.GetMatchingGameCanvas(
            "CanvasCarteles", TopmostCanvas.Order.Banner);
        GameObject canvasObject = canvasComp != null ? canvasComp.gameObject : null;
        if (canvasObject == null) return null;

        UiAboveWorld.Ensure();

        GameObject root = new GameObject("CartaDeMaldicion", typeof(RectTransform));
        root.transform.SetParent(canvasObject.transform, false);

        CurseStatusWindow window = root.AddComponent<CurseStatusWindow>();
        window.rect = root.GetComponent<RectTransform>();

        // Anclada arriba a la DERECHA: la izquierda es del HUD de stats.
        window.rect.anchorMin = new Vector2(1f, 1f);
        window.rect.anchorMax = new Vector2(1f, 1f);
        window.rect.pivot = new Vector2(1f, 1f);
        window.rect.anchoredPosition = BasePosition;
        window.rect.sizeDelta = new Vector2(AbilityCardFactory.CardWidth,
            AbilityCardFactory.CardHeight + BarHeight);

        // ---- la carta, la misma de las habilidades ----
        window.card = AbilityCardFactory.Build(root.transform);

        if (window.card != null && window.card.Root != null)
        {
            // Pegada arriba: lo que queda abajo es para la barra.
            window.card.Root.anchorMin = new Vector2(0.5f, 1f);
            window.card.Root.anchorMax = new Vector2(0.5f, 1f);
            window.card.Root.pivot = new Vector2(0.5f, 1f);
            window.card.Root.anchoredPosition = Vector2.zero;
        }

        window.barFill = BuildBar(root.transform);

        root.transform.SetAsLastSibling();
        root.SetActive(false);

        return window;
    }

    private const float BarHeight = 11f;

    private static Image BuildBar(Transform parent)
    {
        GameObject trackObject = new GameObject("Barra",
            typeof(RectTransform), typeof(Image));
        trackObject.transform.SetParent(parent, false);

        RectTransform trackRect = trackObject.GetComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(0f, 0f);
        trackRect.anchorMax = new Vector2(1f, 0f);
        trackRect.pivot = new Vector2(0.5f, 0f);
        trackRect.offsetMin = new Vector2(2f, 0f);
        trackRect.offsetMax = new Vector2(-2f, 0f);
        trackRect.sizeDelta = new Vector2(trackRect.sizeDelta.x, BarHeight);

        Image track = trackObject.GetComponent<Image>();
        track.color = new Color(0.05f, 0.03f, 0.09f, 1f);
        track.raycastTarget = false;

        GameObject fillObject = new GameObject("Relleno",
            typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(trackObject.transform, false);

        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        fillRect.pivot = new Vector2(0f, 0.5f);

        // Sin `Image.Type.Filled`: se estira con anclas (ver `SetRemaining`).
        // El fondo oscuro es el padre `track`, que se ve por el hueco que el
        // relleno deja al encogerse.
        Image fill = fillObject.GetComponent<Image>();
        fill.color = BarFull;
        fill.raycastTarget = false;

        return fill;
    }

    private void OnDestroy()
    {
        if (claimed) BannerStack.Release(this);
        if (current == this)
        {
            current = null;
            miniGameBookSuppressed = AbilityBookWindow.IsOpen;
        }
    }
}
