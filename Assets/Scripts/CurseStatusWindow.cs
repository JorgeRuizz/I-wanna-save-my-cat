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
    /// atención.
    ///
    /// ====================== SIEMPRE DEBAJO DE LAS HABILIDADES ======================
    ///
    /// Pedido: "quiero que siempre estén por debajo del container de
    /// habilidades hud: actualmente a veces queda encimado a las
    /// habilidades".
    ///
    /// Y ese "a veces" era la pista. La altura estaba clavada en -108, que
    /// deja la carta justo debajo del RECTANGULO de las filas de
    /// habilidades... pero lo que la tapaba no era el rectángulo: era el
    /// RESPLANDOR de las habilidades listas, que mide dos veces y media el
    /// ícono y cuelga bastante más abajo (ver
    /// `AbilitiesHudIconStyler.StripBottomY`). Por eso solo se encimaba
    /// cuando había habilidades cargadas — o sea, a veces.
    ///
    /// Ahora se le pregunta a la tira dónde termina de verdad y la carta se
    /// cuelga de ahí; con la tira vacía queda en `DefaultY`, que es donde
    /// estuvo siempre.
    ///
    /// Recibe el recuadro porque necesita el alto del Canvas donde cuelga —lo
    /// usa para medirse contra la hoja de objetivos, más abajo— y porque esto
    /// es estático: también lo llama el armado, antes de que haya
    /// instancia.</summary>
    private static Vector2 BasePositionFor(RectTransform card)
    {
        float y = Mathf.Min(DefaultY,
            AbilitiesHudIconStyler.StripBottomY - GapUnderStrip);

        // ====================== Y TAMPOCO ENCIMA DE LA HOJA DE OBJETIVOS ======================
        //
        // Reporte: "las cards de bendiciones quedan encimadas a la hoja de
        // objetivos, hay que moverlo hacia arriba cuidando que no se
        // encime con el hud de habilidades, debe quedar entre medio de los
        // 2".
        //
        // Las dos se anclan al mismo costado derecho y crecen una hacia la
        // otra: la tira baja desde arriba, la hoja sube desde abajo, y la
        // carta queda justo en el medio — que es el lugar correcto, pero
        // solo si se entera de donde termina cada una.
        //
        // De la tira ya se enteraba (el `Min` de arriba la baja). De la
        // hoja no, y por eso le caia encima. Esto la SUBE lo justo para
        // que su borde de abajo quede por arriba del techo de la hoja.
        float sheetTop = LevelObjectivesPanel.TopFromBottom;

        if (sheetTop > 0f && card != null)
        {
            RectTransform canvas = card.parent as RectTransform;

            if (canvas != null && canvas.rect.height > 1f)
            {
                // El techo de la hoja, pasado a "cuanto hay desde arriba",
                // que es como se mide la carta.
                float sheetTopFromTop = -(canvas.rect.height - sheetTop);

                // Y lo que tiene que valer el borde de ARRIBA de la carta
                // para que el de abajo le quede por encima a la hoja.
                float needed = sheetTopFromTop + GapOverSheet + CardTotalHeight;

                // EL TOPE DE LA TIRA SIGUE MANDANDO: si subir lo necesario
                // la metiera adentro de las habilidades, se queda pegada a
                // ellas. Entre tapar la hoja de objetivos y tapar los
                // botones que se aprietan, lo segundo es peor.
                y = Mathf.Min(AbilitiesHudIconStyler.StripBottomY - GapUnderStrip,
                    Mathf.Max(y, needed));
            }
        }

        return new Vector2(-14f, y);
    }

    /// <summary>El aire entre el pie de la carta y el techo de la hoja de
    /// objetivos. El mismo ocho que ya separa la carta de la tira de
    /// habilidades: los dos bordes son del mismo tipo y tienen que leerse
    /// igual de separados.</summary>
    private const float GapOverSheet = 8f;

    /// <summary>Lo que ocupa la carta de punta a punta: el naipe y la barrita
    /// de tiempo que le cuelga debajo (ver donde se arma la pista, que se
    /// ancla en `-CardHeight`).</summary>
    private static float CardTotalHeight => AbilityCardFactory.CardHeight + BarHeight;

    /// <summary>Lo más arriba que puede quedar: lo de siempre.</summary>
    private const float DefaultY = -108f;

    /// <summary>El aire entre lo último que dibuja la tira y el techo de la
    /// carta. Ocho píxeles: menos y los dos bordes se tocan y se leen como
    /// una sola pieza.</summary>
    private const float GapUnderStrip = 8f;

    /// <summary>El morado de las Grietas. Es el mismo que ya usan la Grieta,
    /// el estallido del espejo y la tensión del Lazo: que una maldición salga
    /// de este color es lo que la ata a su causa sin explicarla.</summary>
    private static readonly Color Curse = new Color(0.52f, 0.28f, 0.78f);

    /// <summary>El rosa de las bendiciones. Sale de la magia que cura (ver
    /// `BlessingIconFactory.Pink`), que es de donde nacen.</summary>
    private static readonly Color Blessing = BlessingIconFactory.Pink;

    /// <summary>La barra de una bendición, de llena a por terminarse. El
    /// mismo par que la maldición, en rosa: el naranja del final avisa igual
    /// de bien que se está acabando algo bueno.</summary>
    private static readonly Color BlessingFull = Color.Lerp(Blessing, Color.white, 0.2f);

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
    private Image[] waitingPips;

    /// <summary>Cuántas marcas esperan turno. Vive acá y no en la instancia
    /// porque `RiftCurse` lo avisa también cuando no hay ninguna maldición
    /// puesta — y entonces esta ventana ni existe todavía.</summary>
    private static int waitingCount;

    private static CurseStatusWindow current;
    private static bool miniGameBookSuppressed;

    private RectTransform rect;
    private AbilityCardFactory.Card card;
    private BlessingFace blessingFace;

    private void SwitchFace(bool blessing)
    {
        if (blessing && blessingFace == null) blessingFace = new BlessingFace(rect);
        card.Root.gameObject.SetActive(!blessing);
        if (blessingFace != null) blessingFace.SetVisible(blessing);
        RectTransform track = (RectTransform)barFill.transform.parent;
        track.offsetMax = new Vector2(blessing ? -44f : -2f, track.offsetMax.y);
        track.GetComponent<Outline>().effectColor = blessing ? BlessingIconFactory.Deep : BarFrame;
        barCap.color = blessing ? MedievalMenuArt.Gold : BarCap;
        barFill.sprite = blessing ? BlessingFolio.TimeBar : null;
        barFill.type = blessing ? Image.Type.Filled : Image.Type.Simple;
        barFill.fillMethod = Image.FillMethod.Horizontal;
        barFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        barFill.fillAmount = 1f;
        barCap.rectTransform.anchorMin = new Vector2(1f,0f);
        barCap.rectTransform.anchorMax = Vector2.one;
    }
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
    /// <summary>Si lo que hay en pantalla ahora es una bendición y no una
    /// maldición. Las dos comparten carta, carril y posición: la que llega
    /// pisa a la que estaba.</summary>
    private static bool showingBlessing;

    /// <summary>Pone una bendición en la carta.
    ///
    /// ====================== LA MISMA VENTANA, A PROPÓSITO ======================
    ///
    /// Pedido: "debe salir esta carta en la misma posición que la maldición,
    /// donde la última que llega es la que cancela la carta anterior".
    ///
    /// Con una sola ventana eso no hay que programarlo: no hay lugar para
    /// dos. Dos ventanas habrían necesitado un acuerdo sobre quién se corre,
    /// y ese acuerdo es exactamente el bug que el pedido quiere evitar.
    ///
    /// Lo único que hace falta escribir es apagar el EFECTO de la otra, y eso
    /// vive donde vive cada efecto (ver `BlessingCard.Roll` y
    /// `RiftCurse.Begin`).</summary>
    public static void ShowBlessing(string headline, string detail, float seconds)
    {
        if (current == null) current = Build();
        if (current == null) return;

        current.total = Mathf.Max(0.01f, seconds);
        current.curseActive = true;
        showingBlessing = true;
        if (AbilityBookWindow.IsOpen) miniGameBookSuppressed = true;

        current.SwitchFace(true);
        current.blessingFace.Show(headline, detail, BlessingCard.Art());
        current.blessingFace.Tick(seconds);
        current.card.ArtBand.sprite = null;

        current.RefreshVisibility();
        current.ApplyPosition();

        // Los rombos de la cola son de las maldiciones que esperan turno: una
        // bendición no hace cola con nada.
        waitingCount = 0;
        current.RefreshWaitingPips();
    }

    /// <summary>La bendición terminó sola. No toca nada si lo que hay en
    /// pantalla ya es otra cosa — eso pasa cuando una maldición llegó en el
    /// medio y se quedó con la carta.</summary>
    public static void HideBlessing()
    {
        if (!showingBlessing) return;

        showingBlessing = false;
        Hide();
    }

    public static void Show(RiftCurseKind kind, string headline, string detail,
        float seconds)
    {
        showingBlessing = false;
        if (current == null) current = Build();
        if (current == null) return;

        current.total = Mathf.Max(0.01f, seconds);
        current.curseActive = true;
        if (AbilityBookWindow.IsOpen) miniGameBookSuppressed = true;

        current.SwitchFace(false);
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
        current.ApplyPosition();
        current.RefreshWaitingPips();
    }

    /// <summary>Cuántas marcas hay haciendo cola detrás de esta.
    ///
    /// ====================== POR QUE SE VEN ======================
    ///
    /// Porque si no, apilarlas no existe. Pedido: "si 2 grietas te marcan o 1
    /// grieta 2 veces habrá 2 maldiciones listas para atacar al player". Esa
    /// segunda marca, sin nada en pantalla, es una sorpresa que llega medio
    /// minuto más tarde y se lee como que la maldición "no se fue".
    ///
    /// Un rombo por marca, del morado de las Grietas, debajo de la barra: el
    /// mismo idioma que el resto de la carta y sin una sola palabra. La
    /// cuenta es chica a propósito —el tope son tres (ver
    /// `RiftCurse.MaxWaitingMarks`)—, así que no hace falta un número.</summary>
    public static void SetWaiting(int count)
    {
        waitingCount = Mathf.Max(0, count);

        if (current != null) current.RefreshWaitingPips();
    }

    private void RefreshWaitingPips()
    {
        if (waitingPips == null) return;

        for (int i = 0; i < waitingPips.Length; i++)
        {
            if (waitingPips[i] == null) continue;

            bool lit = i < waitingCount;
            if (waitingPips[i].enabled != lit) waitingPips[i].enabled = lit;
        }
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

        if (showingBlessing && BlessingCard.Active && current.blessingFace != null)
            current.blessingFace.Tick(seconds);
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
            if (showingBlessing)
            {
                fillRect.anchorMax = Vector2.one;
                current.barFill.fillAmount = fraction;
                current.barCap.rectTransform.anchorMin = new Vector2(fraction,0f);
                current.barCap.rectTransform.anchorMax = new Vector2(fraction,1f);
            }
            else fillRect.anchorMax = new Vector2(fraction, 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            // El último quinto avisa con el color: el "ya casi" se lee sin
            // medir la barra con la vista.
            current.barFill.color = showingBlessing
                ? Color.Lerp(BlessingFull, Color.white, Mathf.Clamp01(fraction * 5f))
                : fraction <= 0.2f
                ? BarLow
                : Color.Lerp(BarLow, BarFull,
                    Mathf.InverseLerp(0.2f, 0.45f, fraction));

            // La punta se esconde cuando ya no queda nada: una punta
            // encendida sobre una barra vacia se lee como que todavia pasa
            // algo.
            if (current.barCap != null)
            {
                bool visible = fraction > 0.02f;
                if (current.barCap.enabled != visible) current.barCap.enabled = visible;
            }
        }

        current.ApplyPosition();
    }

    /// <summary>La deja donde va: debajo de la tira de habilidades y, si justo
    /// hay un cartel, un carril más abajo todavía (ver `BannerStack`).</summary>
    private void ApplyPosition()
    {
        if (rect != null) BannerStack.Slide(this, rect, BasePositionFor(rect));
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
        window.rect.anchoredPosition = BasePositionFor(window.rect);
        window.rect.sizeDelta = new Vector2(AbilityCardFactory.CardWidth,
            AbilityCardFactory.CardHeight + BarHeight + PipRowHeight);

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
        window.waitingPips = BuildWaitingPips(root.transform);
        window.RefreshWaitingPips();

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

        // COLGADA DE ARRIBA, no apoyada abajo. Antes iba pegada al borde
        // inferior del conjunto, y eso alcanzaba mientras la barra FUERA el
        // borde inferior. Con los rombos de las marcas en espera debajo, una
        // barra anclada al piso se iría con ellos y dejaría un hueco entre la
        // carta y la barra. Colgada del alto de la carta queda donde va,
        // crezca lo que crezca por debajo.
        RectTransform trackRect = trackObject.GetComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(0f, 1f);
        trackRect.anchorMax = new Vector2(1f, 1f);
        trackRect.pivot = new Vector2(0.5f, 1f);
        trackRect.offsetMin = new Vector2(2f, 0f);
        trackRect.offsetMax = new Vector2(-2f, 0f);
        trackRect.anchoredPosition = new Vector2(0f, -AbilityCardFactory.CardHeight);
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

    /// <summary>Alto del renglón de los rombos. Doce: el rombo mide nueve en
    /// diagonal y necesita un píxel de aire arriba y abajo para que no se
    /// toque ni con la barra ni con el borde.</summary>
    private const float PipRowHeight = 12f;

    /// <summary>Lo que mide un rombo de lado. Nueve rotado cuarenta y cinco
    /// grados entra justo en el renglón.</summary>
    private const float PipSize = 9f;

    /// <summary>Un rombo por marca en espera.
    ///
    /// SON CUADRADOS GIRADOS, no un dibujo nuevo. A nueve píxeles, un sprite
    /// pintado a mano no se distingue de una figura geométrica — y un rombo
    /// ya es la forma que el juego usa para "algo pendiente de la Grieta".
    /// Se crean los tres de una vez y se prenden y apagan: construirlos y
    /// destruirlos cada vez que cambia la cuenta sería basura por cuadro.
    ///
    /// Se arman tantos como marcas puedan esperar, y ese número lo dice
    /// `RiftCurse`: dos listas que se tienen que mantener iguales a mano
    /// terminan distintas.</summary>
    private static Image[] BuildWaitingPips(Transform parent)
    {
        Image[] pips = new Image[RiftCurse.MaxWaitingMarks];

        for (int i = 0; i < pips.Length; i++)
        {
            GameObject pipObject = new GameObject("MarcaEnEspera" + (i + 1),
                typeof(RectTransform), typeof(Image));
            pipObject.transform.SetParent(parent, false);

            // Pegados a la DERECHA y creciendo hacia la izquierda, igual que
            // la carta: la carta cuelga del borde derecho de la pantalla, así
            // que el primer rombo tiene que caer siempre en el mismo lugar
            // aunque aparezcan o desaparezcan los otros.
            RectTransform pipRect = pipObject.GetComponent<RectTransform>();
            pipRect.anchorMin = new Vector2(1f, 0f);
            pipRect.anchorMax = new Vector2(1f, 0f);
            pipRect.pivot = new Vector2(0.5f, 0.5f);
            pipRect.sizeDelta = new Vector2(PipSize, PipSize);
            pipRect.anchoredPosition = new Vector2(-8f - i * (PipSize + 5f),
                PipRowHeight * 0.5f);
            pipRect.localEulerAngles = new Vector3(0f, 0f, 45f);

            Image pip = pipObject.GetComponent<Image>();
            pip.color = BarFull;
            pip.raycastTarget = false;

            Outline edge = pipObject.AddComponent<Outline>();
            edge.effectColor = BarSocket;
            edge.effectDistance = new Vector2(1f, -1f);

            pip.enabled = false;
            pips[i] = pip;
        }

        return pips;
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
