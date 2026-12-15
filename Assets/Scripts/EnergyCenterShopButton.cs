using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Botón que aparece pegado al Centro de Energía cuando el jugador se le
/// acerca. Al clickearlo abre la tienda grande mostrando ÚNICAMENTE la
/// sección "Centro de Energía" (ver
/// `ShopPanelUI.RequestEnergyCenterOnly`), para que quede claro que lo que
/// se abrió es la tienda de ese centro y no la general. Abriéndola por
/// cualquier otro lado se siguen viendo todas las secciones.
///
/// Es UN solo botón para todos los centros, no uno por centro: se lo
/// reposiciona sobre el centro más cercano que esté en rango. Así no hay
/// que crear ni destruir nada cuando aparecen o se destruyen centros.
///
/// El botón vive en el Canvas (no en el mundo) y se posiciona convirtiendo
/// la posición del Centro a coordenadas locales de ese Canvas. La escena usa
/// Screen Space Camera y Constant Pixel Size; la conversión explícita también
/// mantiene la alineación si cambia el CanvasScaler o la relación de aspecto.
///
/// Diseño homologado a pedido del usuario con el botón "Tienda" del HUD
/// del jugador (`TopHud.BuildIconButton`, al lado de las barras de vida):
/// mismo cuadrado chico de color plano, mismo ícono de bolsa, mismo dorado
/// — sin el texto/borde celeste que tenía antes.
/// </summary>
public class EnergyCenterShopButton : MonoBehaviour
{
    [SerializeField] private float showRange = 2.6f;
    [Tooltip("Desplazamiento en píxeles desde el centro de energía hasta el botón — a la IZQUIERDA a propósito, en vez de arriba (ahí está su barra de vida, ver GoblinAI.healthBarOffset) o a la derecha (ahí van los íconos de habilidades desbloqueadas, ver EnergyCenterAbilityIcons). Layout final pedido por el usuario: barra de vida arriba, tienda a la izquierda, habilidades a la derecha.")]
    [SerializeField] private Vector2 screenOffset = new Vector2(-34f, 0f);

    [Header("Mismo diseño que el botón \"Tienda\" del HUD del jugador (TopHud.BuildIconButton) — cuadrado plano, sin borde ni texto, solo el ícono de bolsa dorado. Más chico que ese (24 contra 32) porque acá flota sobre el mundo pegado al centro, no es parte fija del HUD — así se siente menos invasivo.")]
    [SerializeField] private int buttonSize = 24;
    [SerializeField] private Color backgroundColor = new Color(0.12f, 0.12f, 0.17f, 0.95f);
    [SerializeField] private Color iconColor = new Color(0.9f, 0.72f, 0.25f);

    private Shop shop;
    private ShopPanelUI shopPanelUI;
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
        shop = FindObjectOfType<Shop>();
        shopPanelUI = FindObjectOfType<ShopPanelUI>();

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        GameObject canvasObj = GameObject.Find("Canvas");
        if (shop == null || player == null || canvasObj == null)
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

        // Con la tienda o el menú abiertos no tiene sentido — además el
        // botón quedaría flotando encima del panel.
        if (UiFind.AnyPanelOpen(menuPanel, shopPanel))
        {
            if (root.activeSelf) root.SetActive(false);
            return;
        }

        Transform nearest = FindNearestCenterInRange();
        if (nearest == null)
        {
            if (root.activeSelf) root.SetActive(false);
            return;
        }

        // NI A UNO AL QUE NO SE PUEDE LLEGAR. La cercania en linea recta no
        // alcanza para decidir esto: en el tutorial el Centro espera abajo
        // del hueco, el jugador se asoma al borde y queda a dos metros — y a
        // un piso de distancia de verdad. Ver
        // `EnergyCenterEffects.IsUnreachable`.
        EnergyCenterEffects nearestCenter = nearest.GetComponent<EnergyCenterEffects>();
        if (nearestCenter == null) nearestCenter = nearest.GetComponentInParent<EnergyCenterEffects>();

        if (nearestCenter != null && nearestCenter.IsUnreachable)
        {
            if (root.activeSelf) root.SetActive(false);
            return;
        }

        // MIENTRAS FUERZA LOS CANDADOS NO SE LE COMPRA NADA. Toda su energía
        // está yendo a la puerta, y la pantalla lo dice sacando de en medio
        // todo lo demás (ver `EnergyCenterEffects.BeginDoorHack`).
        EnergyCenterEffects hacking = EnergyCenterEffects.HackingCenter;

        if (hacking != null && hacking.transform == nearest)
        {
            if (root.activeSelf) root.SetActive(false);
            return;
        }

        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        Vector3 screen = cam.WorldToScreenPoint(nearest.position);

        // Ni sobre una ventana grande ni sobre un trozo de espejo sin
        // reparar (ver `WorldButtonGate`).
        if (WorldButtonGate.HiddenAt(new Vector2(screen.x, screen.y)))
        {
            if (root.activeSelf) root.SetActive(false);
            return;
        }

        // Fuera de cámara o detrás de ella: no dejamos un botón separado del Centro.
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

    private Transform FindNearestCenterInRange()
    {
        Transform best = null;
        float bestDistance = showRange * showRange;

        foreach (EnergyCenterShop center in FindObjectsOfType<EnergyCenterShop>())
        {
            EnergyCenterEffects effects = center.GetComponent<EnergyCenterEffects>();
            if (effects == null) effects = center.GetComponentInParent<EnergyCenterEffects>();
            if (effects == null) effects = center.GetComponentInChildren<EnergyCenterEffects>(true);
            if (effects != null && effects.IsBookReadingAbsorbed) continue;

            float distance = ((Vector2)(center.transform.position - player.position)).sqrMagnitude;
            if (distance > bestDistance) continue;

            bestDistance = distance;
            best = center.transform;
        }

        return best;
    }

    /// <summary>Réplica exacta de `TopHud.BuildIconButton`: un cuadrado
    /// chico de color plano (sin sprite redondeado, sin borde) con el ícono
    /// centrado al 60% del tamaño del botón. La única diferencia es que acá
    /// el botón vive suelto en el Canvas en vez de ser parte de la fila de
    /// TopHud, porque se tiene que reposicionar en pantalla siguiendo al
    /// Centro de Energía más cercano.</summary>
    private void BuildButton(Transform canvas)
    {
        root = new GameObject("EnergyCenterShopButton", typeof(RectTransform));
        root.transform.SetParent(canvas, false);

        rootRect = root.GetComponent<RectTransform>();
        // Ancla en la esquina inferior izquierda para que anchoredPosition
        // sea directamente la coordenada de pantalla.
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.zero;
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.sizeDelta = new Vector2(buttonSize, buttonSize);

        Image bg = root.AddComponent<Image>();
        bg.color = backgroundColor;

        Button button = root.AddComponent<Button>();
        button.targetGraphic = bg;
        button.onClick.AddListener(OpenEnergyCenterShop);

        GameObject iconObj = new GameObject("Icon", typeof(RectTransform));
        iconObj.transform.SetParent(root.transform, false);
        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        float iconDisplaySize = buttonSize * 0.6f;
        iconRect.sizeDelta = new Vector2(iconDisplaySize, iconDisplaySize);

        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = QuickShopIconFactory.Bag(28, iconColor);
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
    }

    private void OpenEnergyCenterShop()
    {
        // El botón puede recibir un clic en el mismo frame en que el Centro
        // entra al libro, antes de que Update alcance a ocultarlo.
        if (FindNearestCenterInRange() == null) return;

        if (shopPanelUI != null) shopPanelUI.RequestEnergyCenterOnly();
        if (shop != null) shop.OpenShop();
    }
}
