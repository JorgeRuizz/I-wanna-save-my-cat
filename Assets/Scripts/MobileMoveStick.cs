using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// La palanca de movimiento del celular: el minimapa entero es la zona de
/// arrastre y el gato dorado es el puño.
///
/// ====================== POR QUE SE FUE LA CRUCETA ======================
///
/// Pedido: "en la version movil la cruceta hay que cambiarla a boton de
/// arrastre, usando el sprite del gato que esta en la esquina del minimapa,
/// que debera posicionarse en el centro de dicho minimapa (...) el minimapa
/// sera toda el area de arrastre para que player pueda moverse como si fuera
/// un joystick".
///
/// La cruceta eran cuatro botones de 54 con sus huecos: un cuadrado de 174
/// píxeles al lado del minimapa, que ya ocupa 137. Dos bloques grandes
/// peleando por la misma esquina, y entre los dos tapaban la torre de
/// niveles. El minimapa, además, no se tocaba nunca: era el único pedazo
/// grande de HUD que no hacía nada.
///
/// Ahora son la misma cosa. El rincón ocupa lo que ocupaba el minimapa solo,
/// el jugador ve el mapa mientras camina, y caminar dejó de ser cuatro
/// botones para ser un gesto.
///
/// ====================== EL PUÑO ES EL GATO QUE YA ESTABA ======================
///
/// El mismo dibujo y el mismo dorado del botón del Libro de Asistencia (ver
/// `CatCodexButton`), que vivía justamente en la esquina de este minimapa.
/// No se duplica una función: en modo celular ese botón se esconde y su
/// trabajo lo hereda esta palanca — DOS TOQUES sobre el gato centrado abren
/// el libro.
///
/// Y los dos gestos no se pisan porque preguntan cosas distintas: arrastrar
/// mueve, y lo que abre el libro es un toque que NO arrastró. Un dedo que
/// salió del centro ya eligió caminar.
///
/// ====================== SIGUE AL MINIMAPA, NO LO COPIA ======================
///
/// La zona se reacomoda cada cuadro sobre el rectángulo real del minimapa
/// (`Minimap.FrameRect`). Copiando sus números una vez, el día que el
/// minimapa cambie de tamaño —se amplía con una tecla, y el área segura lo
/// corre en el teléfono— la palanca se quedaría donde estaba, invisible y
/// comiéndose los toques de otra cosa.
/// </summary>
public class MobileMoveStick : MonoBehaviour, IPointerDownHandler, IDragHandler,
    IPointerUpHandler
{
    /// <summary>Lo que mide el gato. El mismo 46 del botón del libro: es el
    /// dibujo que el jugador ya conoce de esta esquina.</summary>
    private const float KnobSize = 46f;

    /// <summary>Lo menos que puede viajar el puño, por si el minimapa fuera
    /// tan chico que el gato no entrara. El alcance de verdad sale de restarle
    /// al radio del minimapa medio gato (ver `Reach`): así el dibujo queda
    /// SIEMPRE adentro del marco, que es lo que mantiene esta esquina del HUD
    /// ordenada — la torre de niveles está justo encima.</summary>
    private const float MinReachFactor = 0.35f;

    /// <summary>La zona muerta del medio, también como fracción de la mitad.
    ///
    /// NO ES UN DETALLE: sin ella, apoyar el dedo para abrir el libro mandaría
    /// al mago a caminar un paso, y el gato quedaría temblando en el centro
    /// con cualquier micro-movimiento del pulgar.</summary>
    private const float DeadFactor = 0.18f;

    /// <summary>Lo que puede tardar el segundo toque para contar como doble.
    ///
    /// Cuatro décimas es lo que usa cualquier sistema operativo, y acá
    /// conviene no ser más corto: el jugador que abre el libro lo hace con el
    /// pulgar de caminar, que no es el dedo más rápido que tiene.</summary>
    private const float DoubleTapSeconds = 0.4f;

    /// <summary>Y lo que un toque puede durar para seguir siendo un toque.
    /// Un dedo apoyado medio segundo sin moverse no es un clic: es alguien
    /// pensando a dónde ir.</summary>
    private const float TapSeconds = 0.35f;

    /// <summary>El rincón provisorio de cuando todavía no hay minimapa: su
    /// mismo tamaño y su mismo margen, para que el salto no se note.</summary>
    private const float FallbackSize = 137f;
    private const float FallbackMargin = 10f;

    private static readonly Color Gold = new Color(1f, 0.85f, 0.38f);

    /// <summary>Si la palanca está en pantalla. Lo mira `CatCodexButton` para
    /// esconder el suyo: dos gatos dorados en la misma esquina serían dos
    /// botones para lo mismo.</summary>
    public static bool Active { get; private set; }

    /// <summary>Mientras el tutorial está enseñando a caminar, el gato late.
    ///
    /// ====================== EL PEDIDO ======================
    ///
    /// "Hay que explicar en la versión móvil del tutorial (solo tutorial):
    /// cómo moverse con la palanca del gato."
    ///
    /// ====================== POR QUE ADEMAS DEL CARTEL ======================
    ///
    /// El cartel de controles (ver `ControlsHint`) está en medio del techo y
    /// la palanca está en la esquina de abajo a la izquierda: leer "arrastra
    /// al gato del minimapa" y después tener que BUSCAR cuál gato es dos
    /// lecciones, no una. Latiendo, la frase y el objeto se señalan solos.
    ///
    /// LO PRENDE `ControlsHint` Y LO APAGA EL PRIMER PASO. Quien enseña es el
    /// cartel, que ya existe y ya es solo del tutorial; quien sabe que la
    /// lección terminó es la palanca, que es la que ve salir al dedo de la
    /// zona muerta. Nadie más tiene que acordarse de apagarlo.</summary>
    public static bool Teaching { get; set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        // Los estáticos sobreviven a recargar la escena: sin esto, volver a
        // entrar al techo encontraría la lección ya dada.
        Active = false;
        Teaching = false;
    }

    private RectTransform zone;
    private RectTransform knob;
    private Image knobIcon;
    private Image glow;

    private int holdingPointer = int.MinValue;
    private float pressedAt;
    private bool draggedOut;
    private float lastTapAt = -10f;

    public static GameObject Build(Transform parent)
    {
        GameObject root = new GameObject("PalancaMovilDeMovimiento",
            typeof(RectTransform));
        root.transform.SetParent(parent, false);

        MobileMoveStick stick = root.AddComponent<MobileMoveStick>();
        stick.Compose((RectTransform)root.transform);

        return root;
    }

    private void Compose(RectTransform root)
    {
        zone = root;

        // LA ZONA SE COME EL TOQUE, y tiene que hacerlo: sin esto, un dedo
        // sobre el minimapa cargaría el arco (ver `PointerOverUi.BlocksAttack`,
        // que bloquea el ataque sobre cualquier interfaz que no esté marcada
        // como transparente al clic). Es invisible pero no transparente: un
        // alfa de cero no recibe toques en Unity, así que lleva un pelo de
        // color, el mismo truco que los pedazos del espejo roto.
        Image surface = root.gameObject.AddComponent<Image>();
        surface.color = new Color(1f, 1f, 1f, 0.004f);
        surface.raycastTarget = true;

        GameObject knobObject = new GameObject("Gato", typeof(RectTransform));
        knobObject.transform.SetParent(root, false);

        knob = (RectTransform)knobObject.transform;
        knob.anchorMin = knob.anchorMax = new Vector2(0.5f, 0.5f);
        knob.pivot = new Vector2(0.5f, 0.5f);
        knob.sizeDelta = new Vector2(KnobSize, KnobSize);
        knob.anchoredPosition = Vector2.zero;

        // El resplandor primero, para que quede detrás del gato.
        GameObject glowObject = new GameObject("Resplandor", typeof(RectTransform));
        glowObject.transform.SetParent(knob, false);

        RectTransform glowRect = (RectTransform)glowObject.transform;
        glowRect.anchorMin = Vector2.zero;
        glowRect.anchorMax = Vector2.one;
        glowRect.offsetMin = new Vector2(-6f, -6f);
        glowRect.offsetMax = new Vector2(6f, 6f);

        glow = glowObject.AddComponent<Image>();
        glow.sprite = MeteorVisualFactory.Ring;
        glow.color = new Color(1f, 0.82f, 0.3f, 0.25f);
        glow.raycastTarget = false;

        GameObject iconObject = new GameObject("Dibujo", typeof(RectTransform));
        iconObject.transform.SetParent(knob, false);

        RectTransform iconRect = (RectTransform)iconObject.transform;
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = Vector2.zero;
        iconRect.offsetMax = Vector2.zero;

        knobIcon = iconObject.AddComponent<Image>();
        knobIcon.sprite = CatSpriteFactory.PlayerCat;
        knobIcon.color = Gold;
        knobIcon.preserveAspect = true;

        // EL GATO NO RECIBE EL TOQUE, lo recibe la zona. Si el puño fuera
        // clickeable por su cuenta, arrastrar desde encima del gato se
        // comportaría distinto que arrastrar desde el borde del mapa — y es
        // el mismo gesto.
        knobIcon.raycastTarget = false;
    }

    /// <summary>Calca el rectángulo del minimapa, en coordenadas de ESTE
    /// Canvas. Devuelve false si ahora mismo no hay minimapa a la vista.
    ///
    /// Los dos Canvas comparten el `CanvasScaler` (lo copia
    /// `TopmostCanvas.GetMatchingGameCanvas`), pero no el modo de render: el
    /// del juego está en Screen Space - Camera y éste en Overlay. Por eso el
    /// puente son las esquinas en pantalla y no los `anchoredPosition`, que
    /// medirían desde orígenes distintos.
    ///
    /// ====================== SE APAGA CUANDO EL MINIMAPA SE APAGA ======================
    ///
    /// Y eso sale de que ahora son la misma cosa. El minimapa se esconde solo
    /// con el menú, la Tienda o cualquier ventana de contenido abierta, y hay
    /// UN solo lugar que lo decide (ver `Minimap`). Si la palanca no lo
    /// siguiera, quedaría dibujada encima del menú de pausa comiéndose los
    /// toques de esa esquina.</summary>
    private static readonly Vector3[] FollowCorners = new Vector3[4];

    public static bool Follow(GameObject stick, Canvas canvas)
    {
        if (stick == null || canvas == null) return false;

        // Durante la reparación la palanca puede estar en otro Canvas.
        Canvas actualCanvas = stick.GetComponentInParent<Canvas>();
        if (actualCanvas != null) canvas = actualCanvas;

        RectTransform source = Minimap.FrameRect;
        RectTransform rect = stick.transform as RectTransform;
        if (rect == null) return false;

        // SIN MINIMAPA, LA PALANCA IGUAL EXISTE. `Shop` crea el minimapa al
        // arrancar, así que esto son uno o dos cuadros — pero "no poder
        // caminar" es la peor cosa que le puede pasar a un control, y vale
        // más un rincón provisorio que un juego trabado.
        if (source == null)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.sizeDelta = new Vector2(FallbackSize, FallbackSize);
            rect.anchoredPosition = new Vector2(FallbackMargin, FallbackMargin)
                + SafeAreaInsets.BottomLeft(canvas);

            return true;
        }

        if (!source.gameObject.activeInHierarchy) return false;

        Canvas sourceCanvas = source.GetComponentInParent<Canvas>();
        if (sourceCanvas == null) return false;

        Camera sourceCamera = sourceCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : sourceCanvas.worldCamera;

        Vector3[] corners = FollowCorners;
        source.GetWorldCorners(corners);

        Vector2 bottomLeft = RectTransformUtility.WorldToScreenPoint(sourceCamera, corners[0]);
        Vector2 topRight = RectTransformUtility.WorldToScreenPoint(sourceCamera, corners[2]);

        RectTransform canvasRect = (RectTransform)canvas.transform;
        Camera targetCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : canvas.worldCamera;

        Vector2 min;
        Vector2 max;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, bottomLeft, targetCamera, out min)) return false;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, topRight, targetCamera, out max)) return false;

        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = max - min;
        rect.anchoredPosition = (min + max) * 0.5f;

        return true;
    }

    // ================================================================ el gesto

    public void OnPointerDown(PointerEventData eventData)
    {
        // UN SOLO DEDO MANDA. El otro pulgar está cargando el arco, y si los
        // dos pudieran mover, soltar el de caminar dejaría al mago andando
        // hacia donde apuntó el del arco.
        if (holdingPointer != int.MinValue) return;

        holdingPointer = eventData.pointerId;
        pressedAt = Time.unscaledTime;
        draggedOut = false;

        Aim(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != holdingPointer) return;

        Aim(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != holdingPointer) return;

        holdingPointer = int.MinValue;

        Center();

        // ====================== EL TOQUE QUE NO CAMINO ABRE EL LIBRO ======================
        //
        // Dos condiciones, y las dos hacen falta. Que no haya salido de la
        // zona muerta es lo que separa "quise abrir el libro" de "camine un
        // paso corto"; que haya sido corto descarta al dedo que se apoyó a
        // pensar y se levantó sin ir a ningún lado.
        bool wasTap = !draggedOut
            && Time.unscaledTime - pressedAt <= TapSeconds;

        if (!wasTap)
        {
            lastTapAt = -10f;
            return;
        }

        if (Time.unscaledTime - lastTapAt <= DoubleTapSeconds)
        {
            lastTapAt = -10f;
            CatCodexWindow.Toggle();
            return;
        }

        lastTapAt = Time.unscaledTime;
    }

    private void Aim(PointerEventData eventData)
    {
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                zone, eventData.position, eventData.pressEventCamera, out local))
            return;

        float half = Mathf.Min(zone.rect.width, zone.rect.height) * 0.5f;
        if (half <= 1f) return;

        float reach = Mathf.Max(half * MinReachFactor, half - KnobSize * 0.5f);
        float dead = half * DeadFactor;

        Vector2 offset = Vector2.ClampMagnitude(local, reach);
        knob.anchoredPosition = offset;

        if (offset.magnitude < dead)
        {
            MobileMoveInput.SetVector(Vector2.zero);
            return;
        }

        draggedOut = true;

        // Y CON EL PRIMER PASO SE TERMINA LA CLASE. No hace falta que el
        // jugador llegue a ningún lado: salir de la zona muerta ya es haber
        // entendido que esto se arrastra.
        Teaching = false;

        // SE MANDA LA DIRECCION, NO EL EMPUJON. Ver `MobileMoveInput.SetVector`:
        // la magnitud no haría caminar más lento y en cambio rompería el modo
        // por casillas, que compara cada eje contra 0.5.
        MobileMoveInput.SetVector(offset.normalized);
    }

    private void Center()
    {
        if (knob != null) knob.anchoredPosition = Vector2.zero;

        MobileMoveInput.SetVector(Vector2.zero);
    }

    private void Update()
    {
        // El mismo pulso que el botón del libro cuando hay entradas nuevas:
        // la palanca heredó su función, así que también hereda su aviso.
        if (glow == null) return;

        // LA CLASE MANDA SOBRE EL AVISO DE ENTRADAS NUEVAS, y late más
        // fuerte: el jugador que todavía no sabe caminar tiene un problema
        // más urgente que un libro con páginas sin leer.
        if (Teaching)
        {
            float latido = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.4f);

            glow.color = new Color(1f, 0.86f, 0.4f, Mathf.Lerp(0.3f, 0.95f, latido));

            // Y el gato mismo crece y se achica: un objeto que respira pide
            // que lo toquen, y un anillo alrededor de otro anillo no.
            if (knob != null)
                knob.localScale = Vector3.one * Mathf.Lerp(1f, 1.16f, latido);

            return;
        }

        if (knob != null && knob.localScale != Vector3.one)
            knob.localScale = Vector3.one;

        bool hasNews = CatCodex.TotalNewCount() > 0;

        float alpha = hasNews
            ? Mathf.Lerp(0.18f, 0.6f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.2f))
            : 0.12f;

        glow.color = new Color(1f, 0.82f, 0.3f, alpha);
    }

    /// <summary>`Active` sigue a lo que se VE, no a lo que existe.
    ///
    /// Lo mira `CatCodexButton` para esconder el gato de la esquina. Atado a
    /// la construcción en vez de al encendido, el minijuego del libro —que
    /// apaga esta palanca para poner la suya— dejaría la esquina sin gato y
    /// sin palanca: el botón del libro escondido por algo que no está.</summary>
    private void OnEnable()
    {
        Active = true;
    }

    private void OnDisable()
    {
        Active = false;

        // Un dedo que se levanta con la palanca ya apagada nunca manda su
        // "solté": sin esto el mago se queda caminando solo.
        holdingPointer = int.MinValue;
        Center();
    }
}
