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

    /// <summary>El hueco de la barra y su marco: la piedra morada de los
    /// espejos de pared (`MirrorSpriteFactory.FrameDark`/`Frame`), para que
    /// la barra se vea tallada en lo mismo que el resto de la magia oscura y
    /// no dibujada aparte.</summary>
    private static readonly Color BarSocket = new Color(0.055f, 0.035f, 0.1f);
    private static readonly Color BarFrame = new Color(0.22f, 0.15f, 0.34f);

    /// <summary>La punta encendida del relleno, por donde se consume.</summary>
    private static readonly Color BarCap = new Color(0.95f, 0.88f, 1f);

    private Image barCap;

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

        // ====================== LA VENTANA A LA GRIETA ======================
        //
        // `FillPlain` pinta la banda de la ilustración del color de la
        // familia, que para una maldición es un morado plano. Acá se le pone
        // encima el fondo en penumbra con sus chispas (ver
        // `CurseIconFactory.Backdrop`), y por eso el color vuelve a blanco:
        // un `Image` multiplica su sprite por su color, y teñido de morado el
        // fondo perdería su propia graduación.
        //
        // Va DESPUES de `FillPlain` porque esa es la que pisa el color cada
        // vez que aparece una maldición nueva.
        if (current.card != null && current.card.ArtBand != null)
        {
            current.card.ArtBand.sprite = CurseIconFactory.Backdrop;
            current.card.ArtBand.type = Image.Type.Simple;
            current.card.ArtBand.color = Color.white;
        }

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

            // La punta se esconde cuando ya no queda nada: una punta
            // encendida sobre una barra vacia se lee como que todavia pasa
            // algo.
            if (current.barCap != null)
            {
                bool visible = fraction > 0.02f;
                if (current.barCap.enabled != visible) current.barCap.enabled = visible;
            }
        }

        if (current.rect != null) BannerStack.Slide(current, current.rect, BasePosition);
    }

    /// <summary>El dibujo de cada maldición.
    ///
    /// ====================== YA NO SON ICONOS DE TIENDA ======================
    ///
    /// Acá había nueve siluetas de `QuickShopIconFactory` —una pantalla, un
    /// imán, un bloque— elegidas porque ya existían. Servían para una fila de
    /// 24 píxeles de la tienda rápida; en una carta de 150 se veían como lo
    /// que eran: señales de tránsito en un juego de magia oscura.
    ///
    /// Ahora cada maldición tiene su dibujo propio de 40x40, pintado pixel
    /// por pixel con la paleta de los espejos de pared y de las Grietas. Ver
    /// `CurseIconFactory`, que además explica por qué cada dibujo es lo que
    /// es.</summary>
    private static Sprite IconOf(RiftCurseKind kind)
    {
        return CurseIconFactory.For(kind);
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

        window.barFill = BuildBar(root.transform, out window.barCap);

        root.transform.SetAsLastSibling();
        root.SetActive(false);

        return window;
    }

    /// <summary>Alto de la barra. Trece y no once: con el marco de un píxel
    /// y la muesca del final, once dejaba el relleno en siete píxeles y la
    /// barra se leía como una rayita.</summary>
    private const float BarHeight = 13f;

    /// <summary>La barra del tiempo que queda.
    ///
    /// ====================== SIGUE SIENDO UNA BARRA ======================
    ///
    /// Pedido de hace dos lotes, que no cambia: "un progress bar a la inversa
    /// que diga visualmente sin texto cuánto tiempo le queda". Arranca llena
    /// y se vacía de derecha a izquierda, sin números. Un contador invita a
    /// mirarlo; una barra se lee de reojo en medio de una pelea.
    ///
    /// ====================== LO QUE SE LE AGREGO ======================
    ///
    /// Era un rectángulo oscuro con otro de color adentro. Ahora tiene las
    /// tres cosas que la hacen parecer parte del juego y no un control de
    /// sistema operativo:
    ///
    ///   - UN MARCO de piedra morada, el mismo de los espejos de pared.
    ///   - UNA PUNTA ENCENDIDA en el borde del relleno, que es por donde se
    ///     está consumiendo: ahí es donde el ojo mira para ver si baja.
    ///   - CUATRO MUESCAS fijas, en los cuartos. Sin ellas, una barra que se
    ///     vacía despacio parece quieta; contra una muesca se ve avanzar.</summary>
    private static Image BuildBar(Transform parent, out Image cap)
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
        track.color = BarSocket;
        track.raycastTarget = false;

        Outline frame = trackObject.AddComponent<Outline>();
        frame.effectColor = BarFrame;
        frame.effectDistance = new Vector2(1f, -1f);

        GameObject fillObject = new GameObject("Relleno",
            typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(trackObject.transform, false);

        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(1f, 1f);
        fillRect.offsetMax = new Vector2(-1f, -1f);
        fillRect.pivot = new Vector2(0f, 0.5f);

        // Sin `Image.Type.Filled`: se estira con anclas (ver `SetRemaining`).
        // El fondo oscuro es el padre `track`, que se ve por el hueco que el
        // relleno deja al encogerse.
        Image fill = fillObject.GetComponent<Image>();
        fill.color = BarFull;
        fill.raycastTarget = false;

        // la punta encendida, pegada al borde derecho del relleno: como es
        // hija suya, lo sigue sola a medida que el relleno se achica
        GameObject capObject = new GameObject("Punta",
            typeof(RectTransform), typeof(Image));
        capObject.transform.SetParent(fillObject.transform, false);

        RectTransform capRect = capObject.GetComponent<RectTransform>();
        capRect.anchorMin = new Vector2(1f, 0f);
        capRect.anchorMax = new Vector2(1f, 1f);
        capRect.pivot = new Vector2(1f, 0.5f);
        capRect.offsetMin = new Vector2(-2f, 0f);
        capRect.offsetMax = new Vector2(0f, 0f);

        cap = capObject.GetComponent<Image>();
        cap.color = BarCap;
        cap.raycastTarget = false;

        // las cuatro muescas, por encima del relleno
        for (int i = 1; i <= 4; i++)
        {
            GameObject notch = new GameObject("Muesca" + i,
                typeof(RectTransform), typeof(Image));
            notch.transform.SetParent(trackObject.transform, false);

            RectTransform notchRect = notch.GetComponent<RectTransform>();
            notchRect.anchorMin = new Vector2(i * 0.2f, 0f);
            notchRect.anchorMax = new Vector2(i * 0.2f, 1f);
            notchRect.pivot = new Vector2(0.5f, 0.5f);
            notchRect.sizeDelta = new Vector2(1f, -4f);
            notchRect.anchoredPosition = Vector2.zero;

            Image notchImage = notch.GetComponent<Image>();
            notchImage.color = BarSocket;
            notchImage.raycastTarget = false;
        }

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
