using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// El pad de cuatro direcciones del celular, abajo a la izquierda.
///
/// ====================== POR QUE HACE FALTA UN PAD ======================
///
/// Porque el arco se queda con el toque libre del mapa: "esto se hará con
/// touch global en el mapa (...) player mantiene el dedo empieza la carga del
/// arco". Si caminar también fuera tocar el piso, cada paso sería un flechazo.
/// Entonces caminar necesita su propio control, y un control es HUD: un dedo
/// apoyado acá no carga el arco, porque `PointerOverUi` ya sabe distinguir
/// "interfaz que se aprieta" de "interfaz que solo tapa".
///
/// ====================== ES EL PAD DEL LIBRO, MAS GRANDE ======================
///
/// Mismo dibujo y mismos eventos que `BookEscortPad` —`OnPointerDown` /
/// `OnPointerUp` / `OnPointerExit`, una flecha por dirección, el triángulo de
/// `QuickShopIconFactory.ArrowUp` girado cuatro veces— porque ese pad ya está
/// probado y el jugador ya lo conoce de los minijuegos. Lo que cambia es el
/// tamaño: el del libro mide 17 px porque vive adentro de una ventanita, y un
/// pulgar necesita bastante más (ver `ButtonSize`).
///
/// `OnPointerExit` suelta la dirección: arrastrando el pulgar fuera del botón
/// el mago se para, en vez de quedarse caminando porque el "arriba" del dedo
/// llegó afuera del rectángulo.
/// </summary>
public class MobileMovePad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
    IPointerExitHandler
{
    private Vector2Int direction;

    /// <summary>A quien le avisa este boton. Por defecto al canal del mago;
    /// el pad de los minijuegos pasa el suyo (ver `MiniGameTouchInput`).
    ///
    /// SE PASA UN DESTINO EN VEZ DE COPIAR EL DIBUJO: las cuatro flechas, el
    /// triangulo girado, el contorno y los tres caminos de soltar son los
    /// mismos para los dos pads. Lo unico distinto es a quien le hablan.</summary>
    private System.Action<Vector2Int, bool> report;

    /// <summary>Lado de cada flecha, en pixeles de Canvas.
    ///
    /// El pad del libro usa 17 porque vive adentro de una ventanita de 300 px.
    /// Acá manda el pulgar: la guía de la Fase 1 del plan pide 48 dp de
    /// blanco táctil, y 54 deja ese margen incluso en una pantalla donde el
    /// Canvas escale un poco para abajo. Ver `PLAN_VERSION_MOVIL.md`.</summary>
    private const float ButtonSize = 54f;
    private const float Gap = 6f;

    /// <summary>Lo que el pad se separa del borde de la pantalla. Suficiente
    /// para que no quede debajo de la barra del sistema ni de una esquina
    /// redondeada; la Safe Area de verdad es trabajo de la Fase 6.</summary>
    private const float Margin = 26f;

    private static readonly Color Face = new Color(0.12f, 0.11f, 0.16f, 0.55f);
    private static readonly Color Ink = new Color(0.92f, 0.90f, 0.98f, 0.75f);

    public static GameObject Build(Transform parent)
    {
        return Build(parent, MobileMoveInput.Set, new Vector2(Margin, Margin),
            ButtonSize, "PadMovilDeMovimiento");
    }

    /// <summary>Corre el pad para que no quede debajo del notch, de la barra
    /// del sistema ni de una esquina redondeada.
    ///
    /// Se llama por cuadro desde `MobileTouchHud` y no una vez al construir: el
    /// area segura cambia al rotar el aparato y al aparecer la barra del
    /// sistema. En la computadora el area segura es toda la pantalla, asi que
    /// esto no mueve nada.</summary>
    public static void ApplySafeArea(GameObject pad, Canvas canvas)
    {
        if (pad == null) return;

        RectTransform rect = pad.transform as RectTransform;
        if (rect == null) return;

        Vector2 inset = SafeAreaInsets.BottomLeft(canvas);
        rect.anchoredPosition = new Vector2(Margin + inset.x, Margin + inset.y);
    }

    /// <summary>El mismo pad, para otro destino y en otro sitio.</summary>
    public static GameObject Build(Transform parent, System.Action<Vector2Int, bool> report,
        Vector2 anchoredPosition, float buttonSize, string name)
    {
        GameObject root = new GameObject(name, typeof(RectTransform));
        root.transform.SetParent(parent, false);

        RectTransform rootRect = (RectTransform)root.transform;
        rootRect.anchorMin = new Vector2(0f, 0f);
        rootRect.anchorMax = new Vector2(0f, 0f);
        rootRect.pivot = new Vector2(0f, 0f);
        rootRect.anchoredPosition = anchoredPosition;
        rootRect.sizeDelta = new Vector2(buttonSize * 3f + Gap * 2f,
            buttonSize * 3f + Gap * 2f);

        float step = buttonSize + Gap;
        Arrow(rootRect, new Vector2Int(0, 1), new Vector2(0f, step), 0f, buttonSize, report);
        Arrow(rootRect, new Vector2Int(0, -1), new Vector2(0f, -step), 180f, buttonSize, report);
        Arrow(rootRect, new Vector2Int(-1, 0), new Vector2(-step, 0f), 90f, buttonSize, report);
        Arrow(rootRect, new Vector2Int(1, 0), new Vector2(step, 0f), -90f, buttonSize, report);

        return root;
    }

    private static void Arrow(RectTransform parent, Vector2Int direction,
        Vector2 offset, float spin, float buttonSize,
        System.Action<Vector2Int, bool> report)
    {
        GameObject obj = new GameObject("Flecha" + direction.x + "_" + direction.y,
            typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = offset;
        rect.sizeDelta = new Vector2(buttonSize, buttonSize);

        Image face = obj.GetComponent<Image>();
        face.color = Face;

        Outline outline = obj.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(1f, -1f);

        GameObject tip = new GameObject("Punta", typeof(RectTransform), typeof(Image));
        tip.transform.SetParent(obj.transform, false);

        RectTransform tipRect = (RectTransform)tip.transform;
        tipRect.anchorMin = new Vector2(0.5f, 0.5f);
        tipRect.anchorMax = new Vector2(0.5f, 0.5f);
        tipRect.pivot = new Vector2(0.5f, 0.5f);
        tipRect.sizeDelta = new Vector2(buttonSize * 0.55f, buttonSize * 0.55f);
        tipRect.localRotation = Quaternion.Euler(0f, 0f, spin);

        Image tipImage = tip.GetComponent<Image>();
        tipImage.sprite = QuickShopIconFactory.ArrowUp(32, Color.white);
        tipImage.color = Ink;
        tipImage.raycastTarget = false;

        MobileMovePad pad = obj.AddComponent<MobileMovePad>();
        pad.direction = direction;
        pad.report = report;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        Report(true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Report(false);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Report(false);
    }

    private void OnDisable()
    {
        Report(false);
    }

    private void Report(bool down)
    {
        if (report != null) report(direction, down);
    }
}
