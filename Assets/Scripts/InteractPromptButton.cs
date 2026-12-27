using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El botón que muestra la acción de lo que el jugador tiene más cerca.
///
/// Es uno solo para todo (ver `InteractPrompt`) y se reposiciona sobre el
/// dueño de la oferta ganadora, igual que `EnergyCenterShopButton` hace con
/// los Centros. De ahí también sale el dibujo: cuadrado chico de color plano,
/// sin borde y sin texto, con el ícono dorado adentro — el mismo diseño que
/// los botones del HUD del jugador (`TopHud.BuildIconButton`), que es el que
/// el usuario ya aprobó para este tipo de botón.
///
/// ====================== EN LAS DOS VERSIONES ======================
///
/// No pregunta por `InputMode`: el pedido es que los carteles de texto se
/// reemplacen por botones "también en la versión PC". En la computadora se
/// clickea y la tecla E sigue andando igual; en el celular es el único camino.
/// </summary>
public class InteractPromptButton : MonoBehaviour
{
    private const int ButtonSize = 30;
    private static readonly Color Background = new Color(0.12f, 0.12f, 0.17f, 0.95f);
    private static readonly Color IconColor = new Color(0.95f, 0.8f, 0.35f);
    private static readonly Color CostColor = new Color(1f, 0.88f, 0.4f);

    private Canvas uiCanvas;
    private RectTransform canvasRect;
    private RectTransform rootRect;
    private GameObject root;
    private Image iconImage;
    private Text costLabel;
    private Camera cam;

    private System.Action pendingRun;

    public static void Ensure(GameObject player)
    {
        if (player == null || player.GetComponent<InteractPromptButton>() != null) return;

        player.AddComponent<InteractPromptButton>();
    }

    // ====================== EL BOTON DICE QUE NO ALCANZA ======================
    //
    // Pedido: "agregar feedback visual cuando player intenta comprar cofre que
    // no le alcanza: el feedback sera en el boton al hacer clic, con animacion
    // o algo que de el feeling de no tener dinero suficiente".
    //
    // Es un reloj y no una corrutina, por el mismo motivo de siempre: apretar
    // tres veces seguidas tiene que reiniciar el mismo meneo y no encadenar
    // tres, que dejarian el boton temblando varios segundos y, peor, corrido
    // de su sitio cuando terminen.
    private const float DenySeconds = 0.4f;
    private const float DenyShake = 7f;
    private static readonly Color DenyRed = new Color(0.75f, 0.16f, 0.18f, 0.95f);

    private float denyLeft;

    /// <summary>Le avisa al boton que la compra no se pudo pagar. Estatico
    /// porque hay UN solo boton de interaccion en pantalla —el de la oferta
    /// mas cercana— y quien rechaza la compra (el cofre) no lo tiene en la
    /// mano.</summary>
    public static void Deny()
    {
        if (instance == null) return;

        instance.denyLeft = DenySeconds;
    }

    private static InteractPromptButton instance;

    private void Awake()
    {
        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    /// <summary>El meneo y el rojo. Devuelve cuanto hay que correr el boton de
    /// su sitio este cuadro.
    ///
    /// CON EL RELOJ SIN ESCALAR: el rechazo puede pasar con el mundo en camara
    /// lenta por un minijuego abierto, y un temblor al 33% se lee como que el
    /// juego se trabo en vez de como un "no".</summary>
    private float UpdateDeny()
    {
        if (denyLeft <= 0f) return 0f;

        denyLeft = Mathf.Max(0f, denyLeft - Time.unscaledDeltaTime);

        float t = denyLeft / DenySeconds;

        if (root != null)
        {
            Image background = root.GetComponent<Image>();

            // Se escribe SIEMPRE el color, tambien al terminar: asi vuelve
            // exacto al fondo de siempre en vez de quedarse rojizo.
            if (background != null)
                background.color = Color.Lerp(Background, DenyRed, t);
        }

        // Un meneo que se apaga, no un rebote: seno por lo que queda.
        return Mathf.Sin(denyLeft * 46f) * DenyShake * t;
    }

    private void LateUpdate()
    {
        // CON UNA VENTANA GRANDE ABIERTA, NO ESTA. Este botón vive en un
        // Canvas por encima de todo y el menú vive en el de la escena, así
        // que sin esta pregunta se dibuja sobre el Game Over (ver
        // `WorldButtonGate`).
        if (WorldButtonGate.Hidden)
        {
            if (root != null && root.activeSelf) root.SetActive(false);
            pendingRun = null;
            return;
        }

        InteractPrompt.Pending pending;
        if (!InteractPrompt.TryTake(out pending))
        {
            if (root != null && root.activeSelf) root.SetActive(false);
            pendingRun = null;
            return;
        }

        if (root == null && !Build()) return;

        pendingRun = pending.Run;
        if (iconImage.sprite != pending.Icon) iconImage.sprite = pending.Icon;

        string cost = pending.Cost > 0 ? pending.Cost.ToString() : "";
        if (costLabel.text != cost) costLabel.text = cost;

        if (!Place(pending)) return;

        if (!root.activeSelf) root.SetActive(true);
    }

    /// <summary>Mueve el botón sobre el dueño de la oferta. Devuelve false si
    /// ese punto no se puede dibujar (fuera de cámara), para no dejar el botón
    /// suelto en una esquina lejos de la cosa que ofrece.</summary>
    private bool Place(InteractPrompt.Pending pending)
    {
        if (cam == null) cam = Camera.main;
        if (cam == null || canvasRect == null) return false;

        Vector3 screen = cam.WorldToScreenPoint(pending.Owner.position);
        if (screen.z < 0f || screen.x < 0f || screen.x > Screen.width
            || screen.y < 0f || screen.y > Screen.height)
        {
            if (root.activeSelf) root.SetActive(false);
            return false;
        }

        // Y TAMPOCO SOBRE UN TROZO DE ESPEJO SIN REPARAR: ahí abajo no hay
        // juego que tocar hasta que se repare esa ventana.
        if (WorldButtonGate.HiddenAt(new Vector2(screen.x, screen.y)))
        {
            if (root.activeSelf) root.SetActive(false);
            return false;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect,
                new Vector2(screen.x, screen.y), CanvasCamera, out Vector2 localPoint))
            return false;

        Vector2 anchorReference = new Vector2(canvasRect.rect.xMin, canvasRect.rect.yMin);
        float scaleFactor = Mathf.Max(0.01f, uiCanvas != null ? uiCanvas.scaleFactor : 1f);
        Vector2 anchored = localPoint - anchorReference + pending.ScreenOffset / scaleFactor;

        // Igual que el boton de la daga: el tope cuenta el area segura.
        Vector2 insetMin = SafeAreaInsets.BottomLeft(uiCanvas);
        Vector2 insetMax = SafeAreaInsets.TopRight(uiCanvas);

        // El meneo del rechazo se suma DESPUES de la cuenta y ANTES del tope,
        // asi que un boton pegado al borde tiembla sin salirse de la pantalla.
        anchored.x += UpdateDeny();

        float half = ButtonSize * 0.5f;
        anchored.x = Mathf.Clamp(anchored.x, half + insetMin.x,
            canvasRect.rect.width - half - insetMax.x);
        anchored.y = Mathf.Clamp(anchored.y, half + insetMin.y,
            canvasRect.rect.height - half - insetMax.y);

        rootRect.anchoredPosition = anchored;
        return true;
    }

    private bool Build()
    {
        uiCanvas = TopmostCanvas.GetMatchingGameCanvas("CanvasBotonesDeAccion",
            TopmostCanvas.Order.Banner);
        if (uiCanvas == null) return false;

        canvasRect = (RectTransform)uiCanvas.transform;

        root = new GameObject("BotonDeAccion",
            typeof(RectTransform), typeof(Image), typeof(Button));
        root.transform.SetParent(uiCanvas.transform, false);

        rootRect = (RectTransform)root.transform;
        rootRect.anchorMin = new Vector2(0f, 0f);
        rootRect.anchorMax = new Vector2(0f, 0f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.sizeDelta = new Vector2(ButtonSize, ButtonSize);

        root.GetComponent<Image>().color = Background;
        root.GetComponent<Button>().onClick.AddListener(Run);

        GameObject iconObj = new GameObject("Icono", typeof(RectTransform), typeof(Image));
        iconObj.transform.SetParent(root.transform, false);

        RectTransform iconRect = (RectTransform)iconObj.transform;
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(ButtonSize * 0.72f, ButtonSize * 0.72f);

        iconImage = iconObj.GetComponent<Image>();
        iconImage.color = IconColor;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;

        // EL PRECIO, SOLO SI HAY. Es lo único que queda escrito en el botón, y
        // por un motivo: un dibujo puede decir "esto se abre", pero no puede
        // decir "cuesta 40". El texto de antes sí lo decía, así que sacarlo
        // sin más le escondería al jugador cuánto va a pagar.
        GameObject costObj = new GameObject("Precio", typeof(RectTransform));
        costObj.transform.SetParent(root.transform, false);

        RectTransform costRect = (RectTransform)costObj.transform;
        costRect.anchorMin = new Vector2(0.5f, 0f);
        costRect.anchorMax = new Vector2(0.5f, 0f);
        costRect.pivot = new Vector2(0.5f, 1f);
        costRect.sizeDelta = new Vector2(ButtonSize * 1.8f, 14f);
        costRect.anchoredPosition = new Vector2(0f, -1f);

        costLabel = costObj.AddComponent<Text>();
        costLabel.font = Resources.Load<Font>("PixelifySans-Regular")
            ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
        costLabel.fontSize = 13;
        costLabel.fontStyle = FontStyle.Bold;
        costLabel.color = CostColor;
        costLabel.alignment = TextAnchor.UpperCenter;
        costLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        costLabel.verticalOverflow = VerticalWrapMode.Overflow;
        costLabel.raycastTarget = false;

        Outline costOutline = costObj.AddComponent<Outline>();
        costOutline.effectColor = new Color(0f, 0f, 0f, 0.95f);
        costOutline.effectDistance = new Vector2(1f, -1f);

        root.SetActive(false);
        return true;
    }

    private void Run()
    {
        System.Action run = pendingRun;
        if (run == null) return;

        // SE SUELTA ANTES DE CORRER. La acción puede abrir un panel que cambie
        // lo que hay en rango —o destruir al dueño de la oferta— y un segundo
        // clic en el mismo cuadro no puede volver a disparar lo de antes.
        pendingRun = null;
        run();
    }

    private Camera CanvasCamera => uiCanvas != null
        && uiCanvas.renderMode != RenderMode.ScreenSpaceOverlay
        ? (uiCanvas.worldCamera != null ? uiCanvas.worldCamera : cam)
        : null;
}
