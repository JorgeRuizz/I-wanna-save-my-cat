using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Arma y mantiene los controles táctiles de gameplay: el pad de movimiento y
/// el botón de la daga.
///
/// ====================== SOLO EN MODO CELULAR ======================
///
/// Pregunta a `InputMode`, que es la respuesta del cartel de arranque, y no a
/// `Application.isMobilePlatform`: todo el sentido de ese cartel es poder
/// mirar el HUD móvil en la computadora donde se programa, sin compilar para
/// el teléfono en cada cambio.
///
/// En modo computadora esto no construye nada y no cuesta nada: ni un Canvas,
/// ni un `Update` haciendo cuentas.
///
/// ====================== UN SOLO PAD A LA VEZ ======================
///
/// Con un libro abierto, el mago ya tiene pad: las cuatro flechas de la
/// ventanita de la pelea (`BookEscortPad`), que son las únicas que lo pueden
/// mover mientras el teclado es del minijuego (ver `PlayerInputLock` y
/// `BookEscortInput`). Mostrar los dos sería dejar uno muerto en pantalla —
/// el de acá no puede mover al mago con el candado tomado— así que este se
/// esconde mientras el otro esté a la vista.
/// </summary>
public class MobileTouchHud : MonoBehaviour
{
    private GameObject pad;
    internal static GameObject MirrorPad { get; private set; }
    private GameObject daggerButton;
    private Canvas canvas;
    private GraphicRaycaster touchRaycaster;
    private bool selectionHidden;
    private bool canvasWasEnabled;
    private bool raycasterWasEnabled;
    private bool built;

    private CanvasScaler gameScaler;
    private CanvasScaler.ScaleMode savedMode;
    private Vector2 savedReference;
    private CanvasScaler.ScreenMatchMode savedMatchMode;
    private float savedMatch;
    private bool scalerChanged;

    /// <summary>La resolución con la que se diseñó el HUD a mano. No es un
    /// número elegido: todo el HUD de la escena está puesto en pixeles sobre
    /// una vista apaisada de 1280x720 (ver `PLAN_VERSION_MOVIL.md`), así que
    /// es la referencia que mantiene las proporciones que ya existen.</summary>
    internal static readonly Vector2 DesignResolution = new Vector2(1280f, 720f);

    public static void Ensure(GameObject player)
    {
        if (player == null || player.GetComponent<MobileTouchHud>() != null) return;

        player.AddComponent<MobileTouchHud>();
    }

    private void Update()
    {
        if (!InputMode.IsTouch)
        {
            if (built) Teardown();
            return;
        }

        if (!built) Build();
        if (!built) return;

        bool selecting = SaveSlotPanel.IsOpen || SaveSlotPanel.IsNamingRun
            || GameLanguagePrompt.IsOpen || InputModePrompt.IsOpen;
        SetSelectionHidden(selecting);
        if (selecting)
        {
            if (pad != null && pad.activeSelf) pad.SetActive(false);
            MobileMoveInput.PadVisible = false;
            return;
        }

        // DOS COSAS LA APAGAN, y las dos vienen de afuera: el pad del libro
        // (ver el comentario de la clase) y el propio minimapa, que se
        // esconde con el menu y con cualquier ventana de contenido. La
        // palanca ES el minimapa, asi que se va con el.
        //
        // Y se acomoda cada cuadro: el minimapa se amplia, se achica y se
        // corre solo (ver `MobileMoveStick.Follow`).
        bool bookPadUp = PlayerPreviewWindow.WalkingControlsVisible;
        bool showPad = !bookPadUp && MobileMoveStick.Follow(pad, canvas);

        if (pad != null && pad.activeSelf != showPad)
        {
            pad.SetActive(showPad);

            // Un pad que se apaga con un dedo encima nunca manda su "arriba":
            // sin esto el mago se quedaría caminando solo.
            if (!showPad) MobileMoveInput.ReleaseAll();
        }

        MobileMoveInput.PadVisible = showPad;
    }

    private void Build()
    {
        // EL CANVAS TIENE QUE ESCALAR, o los controles no se pueden tocar.
        //
        // La escena trae un solo `CanvasScaler` y está en `ConstantPixelSize`:
        // un botón de 54 px mide 54 pixeles de pantalla, pase lo que pase con
        // la resolución y la densidad. En un teléfono de 1080 de ancho y ~400
        // dpi eso son tres milímetros y medio — menos de la mitad de los 48 dp
        // que pide el principio 6 del plan.
        //
        // Se cambia SOLO EN MODO CELULAR y se deja como estaba al volver a
        // computadora (ver `RestoreScaling`): el principio 1 del plan es que
        // la versión de escritorio no cambie, y pasar su HUD a escalado le
        // movería el tamaño a todo lo que hay en pantalla.
        //
        // Y va ANTES de pedir el Canvas de los controles a propósito:
        // `TopmostCanvas.GetMatchingGameCanvas` COPIA estos valores del Canvas
        // del juego a cada Canvas que crea, así que tocar uno alcanza para
        // toda la familia.
        ApplyTouchScaling();

        // El mismo Canvas de los carteles: por encima del mundo y por debajo
        // de los menús.
        canvas = TopmostCanvas.GetMatchingGameCanvas("CanvasControlesTactiles",
            TopmostCanvas.Order.Banner);
        if (canvas == null) return;

        touchRaycaster = canvas.GetComponent<GraphicRaycaster>();
        pad = MobileMoveStick.Build(canvas.transform);
        MirrorPad = pad;
        daggerButton = MobileDaggerButton.Build(canvas.transform, canvas);

        MobileMoveInput.PadVisible = true;
        built = true;
    }

    private void ApplyTouchScaling()
    {
        if (scalerChanged) return;

        GameObject gameCanvas = GameObject.Find("Canvas");
        if (gameCanvas == null) return;

        gameScaler = gameCanvas.GetComponent<CanvasScaler>();
        if (gameScaler == null) return;

        savedMode = gameScaler.uiScaleMode;
        savedReference = gameScaler.referenceResolution;
        savedMatchMode = gameScaler.screenMatchMode;
        savedMatch = gameScaler.matchWidthOrHeight;
        scalerChanged = true;

        gameScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        gameScaler.referenceResolution = DesignResolution;

        // EXPAND y no "match": con `MatchWidthOrHeight` en un teléfono
        // alargado (20:9) el HUD se agranda tanto que se sale por los lados.
        // `Expand` garantiza que nada quede recortado, que es lo que importa
        // cuando lo que está en los bordes son los controles.
        gameScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
    }

    private void RestoreScaling()
    {
        if (!scalerChanged || gameScaler == null)
        {
            scalerChanged = false;
            return;
        }

        gameScaler.uiScaleMode = savedMode;
        gameScaler.referenceResolution = savedReference;
        gameScaler.screenMatchMode = savedMatchMode;
        gameScaler.matchWidthOrHeight = savedMatch;
        scalerChanged = false;
    }

    internal static void HideForStartupSelection()
    {
        MobileTouchHud hud = FindObjectOfType<MobileTouchHud>();
        if (hud == null || !hud.built) return;
        hud.SetSelectionHidden(true);
        if (hud.pad != null) hud.pad.SetActive(false);
        MobileMoveInput.PadVisible = false;
    }

    private void SetSelectionHidden(bool hide)
    {
        if (selectionHidden == hide || canvas == null) return;
        selectionHidden = hide;
        if (hide)
        {
            canvasWasEnabled = canvas.enabled;
            raycasterWasEnabled = touchRaycaster != null && touchRaycaster.enabled;
            canvas.enabled = false;
            if (touchRaycaster != null) touchRaycaster.enabled = false;
            MobileMoveInput.ReleaseAll();
        }
        else
        {
            canvas.enabled = canvasWasEnabled;
            if (touchRaycaster != null) touchRaycaster.enabled = raycasterWasEnabled;
        }
    }

    private void Teardown()
    {
        SetSelectionHidden(false);
        if (pad != null) Destroy(pad);
        if (daggerButton != null) Destroy(daggerButton);

        if (MirrorPad == pad) MirrorPad = null;
        pad = null;
        daggerButton = null;
        built = false;

        MobileMoveInput.PadVisible = false;
        MobileMoveInput.ReleaseAll();

        RestoreScaling();
    }

    private void OnDisable()
    {
        SetSelectionHidden(false);
        MobileMoveInput.PadVisible = false;
        MobileMoveInput.ReleaseAll();
    }
}
