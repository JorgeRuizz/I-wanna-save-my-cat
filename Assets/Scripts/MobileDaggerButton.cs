using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El botón de la daga del celular: va pegado al mago, y al pulsarlo tira el
/// dagazo hacia el enemigo más cercano.
///
/// ====================== EL PEDIDO ======================
///
/// "La daga será un botón siempre persiguiendo al player con ícono de daga
/// que al presionarlo lanza dagazo apuntando hacia el enemigo más cercano al
/// player."
///
/// ====================== NO ES UN BOTON NUEVO ======================
///
/// Un botón de UI que sigue a algo del mundo ya existe tres veces en el
/// juego: `EnergyCenterShopButton`, `RabbitHealButton` y `SpiderEscapePrompt`
/// —éste último además ya llamaba a `PlayerMelee.RequestSwing()`—. La cuenta
/// de "pasar una posición del mundo a una del Canvas" sale de ahí tal cual:
/// `WorldToScreenPoint` y después `ScreenPointToLocalPointInRectangle`, que es
/// lo único que funciona igual con el Canvas en modo cámara.
///
/// ====================== PEGADO PERO NO ENCIMA ======================
///
/// Se dibuja corrido a la derecha y abajo del mago, no sobre él: un pulgar
/// apoyado justo encima del personaje tapa exactamente lo que el jugador
/// necesita mirar. Y queda del lado contrario al pad de movimiento, que vive
/// abajo a la izquierda.
/// </summary>
public class MobileDaggerButton : MonoBehaviour
{
    private const float ButtonSize = 62f;

    /// <summary>Cuánto se corre del mago, en pixeles de Canvas. A la derecha
    /// para no pelearse con el pad, y un poco abajo para no tapar la barra de
    /// vida que el mago lleva encima.</summary>
    private static readonly Vector2 ScreenOffset = new Vector2(58f, -34f);

    private Transform player;
    private Camera cam;
    private Canvas uiCanvas;
    private RectTransform canvasRect;
    private RectTransform rootRect;
    private PlayerMelee melee;

    public static GameObject Build(Transform parent, Canvas canvas)
    {
        GameObject obj = new GameObject("BotonMovilDaga",
            typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(ButtonSize, ButtonSize);

        Image face = obj.GetComponent<Image>();
        face.color = new Color(0.14f, 0.13f, 0.18f, 0.6f);

        Outline outline = obj.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(1f, -1f);

        GameObject icon = new GameObject("Daga", typeof(RectTransform), typeof(Image));
        icon.transform.SetParent(obj.transform, false);

        RectTransform iconRect = (RectTransform)icon.transform;
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(ButtonSize * 0.62f, ButtonSize * 0.62f);

        Image iconImage = icon.GetComponent<Image>();
        // La misma hoja que la fila de "Dagas Arrojadizas" de la Tienda: el
        // jugador ya asocia ese dibujo con la daga.
        iconImage.sprite = QuickShopIconFactory.Blade(36, new Color(0.78f, 0.88f, 0.95f));
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;

        MobileDaggerButton button = obj.AddComponent<MobileDaggerButton>();
        button.uiCanvas = canvas;
        button.canvasRect = canvas != null ? (RectTransform)canvas.transform : null;
        button.rootRect = rect;

        obj.GetComponent<Button>().onClick.AddListener(button.Swing);

        return obj;
    }

    /// <summary>El dagazo, con la puntería del mundo y no del cursor. Ver
    /// `PlayerMelee.RequestSwingAtNearestEnemy`.</summary>
    private void Swing()
    {
        if (melee == null) return;

        melee.RequestSwingAtNearestEnemy();
    }

    private void LateUpdate()
    {
        // SE BUSCA HASTA ENCONTRAR, en vez de una sola vez: este botón se
        // construye al empezar la partida y el mago puede morir y volver, con
        // lo que su objeto cambia.
        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found == null)
            {
                if (gameObject.activeSelf) gameObject.SetActive(false);
                return;
            }

            player = found.transform;
            melee = found.GetComponent<PlayerMelee>();
        }

        if (cam == null) cam = Camera.main;
        if (cam == null || canvasRect == null) return;

        Vector3 screen = cam.WorldToScreenPoint(player.position);

        // Fuera de cámara no se dibuja: un botón de daga suelto en una esquina,
        // lejos del mago, no se lee como suyo.
        if (screen.z < 0f || screen.x < 0f || screen.x > Screen.width
            || screen.y < 0f || screen.y > Screen.height)
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
            return;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect,
                new Vector2(screen.x, screen.y), CanvasCamera, out Vector2 localPoint))
            return;

        if (!gameObject.activeSelf) gameObject.SetActive(true);

        Vector2 anchorReference = new Vector2(canvasRect.rect.xMin, canvasRect.rect.yMin);
        float scaleFactor = Mathf.Max(0.01f, uiCanvas != null ? uiCanvas.scaleFactor : 1f);
        Vector2 anchored = localPoint - anchorReference + ScreenOffset / scaleFactor;

        // Y nunca se sale de la pantalla: pegado al mago mientras se pueda, y
        // apoyado en el borde cuando el mago camina contra una pared.
        // El tope de pantalla cuenta el area segura: apoyado contra el borde
        // de un telefono con notch, el boton quedaria medio tapado.
        Vector2 insetMin = SafeAreaInsets.BottomLeft(uiCanvas);
        Vector2 insetMax = SafeAreaInsets.TopRight(uiCanvas);

        float half = ButtonSize * 0.5f;
        anchored.x = Mathf.Clamp(anchored.x, half + insetMin.x,
            canvasRect.rect.width - half - insetMax.x);
        anchored.y = Mathf.Clamp(anchored.y, half + insetMin.y,
            canvasRect.rect.height - half - insetMax.y);

        rootRect.anchoredPosition = anchored;
    }

    private Camera CanvasCamera => uiCanvas != null
        && uiCanvas.renderMode != RenderMode.ScreenSpaceOverlay
        ? (uiCanvas.worldCamera != null ? uiCanvas.worldCamera : cam)
        : null;
}
