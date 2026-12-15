using UnityEngine;
using UnityEngine.UI;

/// <summary>Un botiquín que aparece pegado a la Coneja cuando está malherida
/// y el jugador se le acerca. Al apretarlo, la deja entera.
///
/// ====================== EL PEDIDO ======================
///
/// "Poder curar a la coneja con un botón cuando tenga menos del 33% de vida:
/// siguiendo a la coneja del mismo modo que el botón de tienda de habilidad
/// persigue al centro de energía (chico a lado del centro y que se pone
/// visible en proximidad). Este botón debe tener el mismo ícono que tienen
/// los botiquines de curación del minijuego."
///
/// ====================== ES UNA COPIA DEL DEL CENTRO ======================
///
/// Y a propósito: `EnergyCenterShopButton` ya resolvió todo lo difícil de un
/// botón que persigue a algo del mundo —la conversión a coordenadas del
/// Canvas, el recorte contra los bordes de la pantalla, esconderse con un
/// panel abierto o cuando el objetivo se sale de cámara— y resolverlo otra
/// vez a mano sería resolverlo peor. Lo que cambia es QUÉ sigue, CUÁNDO se
/// muestra y qué hace el clic.
///
/// El ícono sale de `MedkitSpriteFactory.Kit`, que es el mismo botiquín que
/// el jugador atrapa en el minijuego de la cura. No es un dibujo nuevo: el
/// jugador ya aprendió qué significa esa cruz, y reusarla es lo que hace que
/// no haya nada que explicar.
///
/// ====================== POR QUE A LA DERECHA ======================
///
/// Arriba está su barra de vida —que es justamente lo que el jugador estaba
/// mirando para decidir curarla— y a la izquierda queda el lado por donde
/// suele venir siguiéndolo. A la derecha es el único lado que no tapa nada.
/// </summary>
public class RabbitHealButton : MonoBehaviour
{
    [Tooltip("A qué distancia del jugador aparece. El mismo que el botón del Centro: si se acerca lo suficiente para hablarle, se acerca lo suficiente para curarla.")]
    [SerializeField] private float showRange = 2.6f;

    [Tooltip("Desplazamiento en píxeles desde la Coneja hasta el botiquín. A la DERECHA: arriba está su barra de vida y por la izquierda suele venir caminando detrás del jugador.")]
    [SerializeField] private Vector2 screenOffset = new Vector2(30f, 0f);

    [Header("Mismo cuadrado chico que el botón de tienda del Centro (EnergyCenterShopButton), con el botiquín del minijuego de la cura en vez de la bolsa.")]
    [SerializeField] private int buttonSize = 24;
    [SerializeField] private Color backgroundColor = new Color(0.12f, 0.12f, 0.17f, 0.95f);
    [SerializeField] private Color iconColor = Color.white;

    /// <summary>Se agrega sola, como el resto de las piezas que el jugador no
    /// tiene que acordarse de arrastrar a la escena.</summary>
    public static void Ensure()
    {
        if (FindObjectOfType<RabbitHealButton>() != null) return;

        GameObject host = new GameObject("BotiquinDeLaConeja");
        host.AddComponent<RabbitHealButton>();
    }

    private Transform player;
    private Camera cam;
    private Canvas uiCanvas;
    private RectTransform canvasRect;
    private GameObject menuPanel;
    private GameObject shopPanel;

    private GameObject root;
    private RectTransform rootRect;

    private void Start()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        GameObject canvasObj = GameObject.Find("Canvas");
        if (player == null || canvasObj == null)
        {
            enabled = false;
            return;
        }

        menuPanel = UiFind.InCanvas("MenuPanel");
        shopPanel = UiFind.InCanvas("ShopPanel");

        uiCanvas = canvasObj.GetComponent<Canvas>();
        canvasRect = canvasObj.transform as RectTransform;
        if (uiCanvas == null || canvasRect == null)
        {
            enabled = false;
            return;
        }

        BuildButton(canvasObj.transform);
        root.SetActive(false);
    }

    private void Update()
    {
        if (root == null) return;

        EasterRabbit rabbit = TargetRabbit();
        if (rabbit == null)
        {
            if (root.activeSelf) root.SetActive(false);
            return;
        }

        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        Vector3 screen = cam.WorldToScreenPoint(rabbit.transform.position);

        // Ni sobre una ventana grande ni sobre un trozo de espejo sin
        // reparar (ver `WorldButtonGate`).
        if (WorldButtonGate.HiddenAt(new Vector2(screen.x, screen.y)))
        {
            if (root.activeSelf) root.SetActive(false);
            return;
        }

        // Fuera de cámara o detrás de ella: no dejamos un botón separado de
        // la Coneja flotando en un borde.
        if (screen.z < 0f || screen.x < 0f || screen.x > Screen.width
            || screen.y < 0f || screen.y > Screen.height)
        {
            if (root.activeSelf) root.SetActive(false);
            return;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect,
                new Vector2(screen.x, screen.y), CanvasCamera, out Vector2 localPoint))
            return;

        if (!root.activeSelf) root.SetActive(true);

        Vector2 anchorReference = new Vector2(canvasRect.rect.xMin, canvasRect.rect.yMin);
        float scaleFactor = Mathf.Max(0.01f, uiCanvas.scaleFactor);
        Vector2 anchored = localPoint - anchorReference + screenOffset / scaleFactor;

        float half = rootRect.sizeDelta.x * 0.5f;
        anchored.x = Mathf.Clamp(anchored.x, half, canvasRect.rect.width - half);
        anchored.y = Mathf.Clamp(anchored.y, half, canvasRect.rect.height - half);
        rootRect.anchoredPosition = anchored;
    }

    private Camera CanvasCamera => uiCanvas != null
        && uiCanvas.renderMode != RenderMode.ScreenSpaceOverlay
        ? (uiCanvas.worldCamera != null ? uiCanvas.worldCamera : cam)
        : null;

    /// <summary>La Coneja a la que hay que ofrecerle el botiquín ahora, o null
    /// si no corresponde ofrecerlo.
    ///
    /// Las cuatro condiciones juntas, y cada una por su motivo: que sea TU
    /// compañera, que esté malherida (`NeedsFirstAid`, que es quien sabe cuál
    /// es el umbral), que estés cerca, y que no haya un panel abierto — con
    /// la tienda o el menú encima, el botón quedaría flotando sobre ellos.</summary>
    private EasterRabbit TargetRabbit()
    {
        if (UiFind.AnyPanelOpen(menuPanel, shopPanel)) return null;

        EasterRabbit rabbit = EasterRabbit.Companion;
        if (rabbit == null || !rabbit.NeedsFirstAid) return null;

        float distance = ((Vector2)(rabbit.transform.position - player.position)).sqrMagnitude;
        if (distance > showRange * showRange) return null;

        return rabbit;
    }

    /// <summary>Réplica del botón del Centro: cuadrado chico de color plano,
    /// sin borde ni texto, con el ícono centrado al 60%.</summary>
    private void BuildButton(Transform canvasParent)
    {
        root = new GameObject("BotonCurarConeja",
            typeof(RectTransform), typeof(Image), typeof(Button));
        root.transform.SetParent(canvasParent, false);

        rootRect = (RectTransform)root.transform;
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.zero;
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.sizeDelta = new Vector2(buttonSize, buttonSize);

        Image background = root.GetComponent<Image>();
        background.color = backgroundColor;

        GameObject iconObj = new GameObject("Icono", typeof(RectTransform), typeof(Image));
        iconObj.transform.SetParent(root.transform, false);

        RectTransform iconRect = (RectTransform)iconObj.transform;
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(buttonSize * 0.6f, buttonSize * 0.6f);

        Image icon = iconObj.GetComponent<Image>();
        icon.sprite = MedkitSpriteFactory.Kit;
        icon.color = iconColor;
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        Button button = root.GetComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(Heal);
    }

    private void Heal()
    {
        EasterRabbit rabbit = TargetRabbit();
        if (rabbit == null) return;

        if (rabbit.HealFromFirstAid() <= 0) return;

        // El botón se esconde solo en el próximo cuadro, porque ya no cumple
        // `NeedsFirstAid`. No hace falta apagarlo acá.
    }
}
