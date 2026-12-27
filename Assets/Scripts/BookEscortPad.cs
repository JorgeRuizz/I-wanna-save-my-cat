using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// El pad de cuatro flechas que se dibuja sobre la ventanita de la pelea
/// mientras hay un minijuego abierto. Alimenta a `BookEscortInput`.
///
/// ====================== SE MANTIENE APRETADO, NO SE CLIQUEA ======================
///
/// Un `Button` normal dispara al SOLTAR, o sea que cada paso costaría un clic
/// entero. Esquivar así es imposible. Estos escuchan `OnPointerDown` /
/// `OnPointerUp` para que el mago camine mientras el dedo está abajo, que es
/// como se mueve cualquier pad.
///
/// `OnPointerExit` también suelta: arrastrando el dedo fuera del botón, el
/// "arriba" llega a otro lado y el mago se quedaría caminando solo.
/// </summary>
public class BookEscortPad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
    IPointerExitHandler
{
    private Vector2Int direction;

    /// <summary>Tamaño del lado de cada flecha, en píxeles de interfaz.
    ///
    /// A LA MITAD DE LO QUE ERA (34). La ventanita mide 200 de ancho y lo que
    /// importa mirar ahí es la pelea: el pad a 34 se comía medio cuadro y
    /// tapaba justo lo que uno quiere esquivar.</summary>
    private const float ButtonSize = 17f;
    private const float Gap = 2f;

    /// <summary>Semitransparentes a propósito: están ENCIMA de la pelea, y lo
    /// que hay debajo es más importante que ellas. Se ven lo suficiente para
    /// apuntarles y lo bastante poco para no esconder a un goblin.</summary>
    private static readonly Color Face = new Color(1f, 1f, 1f, 0.76f);
    private static Sprite tipSprite;
    private Image plate;

    /// <summary>Alto del panel de barras de la ventanita, y su margen: el pad
    /// tiene que quedar por encima. Salen de
    /// `PlayerPreviewWindow.BuildStatusOverlay` y se repiten acá porque son
    /// de ESE panel, no de este — si cambia, lo vigila
    /// `Tools/sim_preview.py`.</summary>
    private const float StatusTop = 48f;

    /// <summary>Una casilla de la vista, en píxeles de la ventanita: 300 de
    /// alto para 9 celdas.</summary>
    private const float CellPixels = 300f / 9f;

    /// <summary>Dónde apoya el pad.
    ///
    /// ====================== SE MIDE DESDE LAS BARRAS, NO DESDE DONDE ESTABA ======================
    ///
    /// Se pidió "moverlas hacia arriba una cuadrícula porque se solapan con
    /// las barras de HP". Subirlo una casilla desde donde estaba (y = 6) lo
    /// habría dejado en 39, y las barras llegan hasta 48: seguiría pisándolas.
    ///
    /// Así que la casilla se mide desde las barras: el pad apoya una casilla
    /// POR ENCIMA de donde ellas terminan. Es lo que el pedido quería
    /// conseguir, y además no se puede volver a solapar aunque el panel de
    /// barras cambie de alto.</summary>
    public static float Bottom => StatusTop + CellPixels;

    /// <summary>Arma las cuatro flechas en cruz, pegadas al costado derecho
    /// del recuadro que se le pase, por encima de las barras.</summary>
    public static void Build(Transform parent)
    {
        GameObject root = new GameObject("PadDeEscape", typeof(RectTransform));
        root.transform.SetParent(parent, false);

        RectTransform rootRect = (RectTransform)root.transform;
        rootRect.anchorMin = new Vector2(1f, 0f);
        rootRect.anchorMax = new Vector2(1f, 0f);
        rootRect.pivot = new Vector2(1f, 0f);
        rootRect.anchoredPosition = new Vector2(-6f, Bottom);
        rootRect.sizeDelta = new Vector2(ButtonSize * 3f + Gap * 2f,
            ButtonSize * 3f + Gap * 2f);

        float step = ButtonSize + Gap;

        Arrow(rootRect, new Vector2Int(0, 1), new Vector2(0f, step), 0f);
        Arrow(rootRect, new Vector2Int(0, -1), new Vector2(0f, -step), 180f);
        Arrow(rootRect, new Vector2Int(-1, 0), new Vector2(-step, 0f), 90f);
        Arrow(rootRect, new Vector2Int(1, 0), new Vector2(step, 0f), -90f);
    }

    private static void Arrow(RectTransform parent, Vector2Int direction,
        Vector2 offset, float spin)
    {
        GameObject obj = new GameObject("Flecha" + direction.x + "_" + direction.y,
            typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = offset;
        rect.sizeDelta = new Vector2(ButtonSize, ButtonSize);

        Image face = obj.GetComponent<Image>();
        face.sprite = AbilityHudArt.Plate;
        face.color = Face;

        // El triángulo adentro, girado. Reusa el dibujo que ya existe en vez
        // de dibujar cuatro flechas distintas: una sola apunta arriba y las
        // otras tres son la misma rotada.
        GameObject tip = new GameObject("Punta", typeof(RectTransform), typeof(Image));
        tip.transform.SetParent(obj.transform, false);

        RectTransform tipRect = (RectTransform)tip.transform;
        tipRect.anchorMin = new Vector2(0.5f, 0.5f);
        tipRect.anchorMax = new Vector2(0.5f, 0.5f);
        tipRect.pivot = new Vector2(0.5f, 0.5f);
        tipRect.sizeDelta = new Vector2(9f, 9f);
        tipRect.localRotation = Quaternion.Euler(0f, 0f, spin);

        Image tipImage = tip.GetComponent<Image>();
        if (tipSprite == null)
            tipSprite = AbilityHudArt.Render("FlechaDeEscolta", new[] {
                "....o....", "...oio...", "..oka9o..", ".oiaa99o.", "oka9a998o",
                "ooo9a8ooo", "...998...", "...798...", "...ooo..."
            });
        tipImage.sprite = tipSprite;
        tipImage.raycastTarget = false;

        BookEscortPad control = obj.AddComponent<BookEscortPad>();
        control.direction = direction;
        control.plate = face;
    }

    /// <summary>Avisa UNA VEZ por partida que el pad recibio un clic.
    ///
    /// SONDA, NO ARREGLO. Reporte: "al dar clic en el hud para mover al
    /// player o activar habilidades no funciona". La cadena entera esta
    /// bien leida en el codigo —el raycaster existe con bloqueo en None, el
    /// EventSystem esta vivo, el tooltip no atrapa raycasts, el pad declara
    /// las interfaces de puntero y el libro toma `PlayerInputLock`—, asi
    /// que el corte esta en algo que solo se ve corriendo.
    ///
    /// Esta linea parte la cadena en dos: si aparece, el clic SI llega al
    /// boton y el problema esta de `BookEscortInput` para abajo; si no
    /// aparece, el clic nunca llega y el problema es el raycast.</summary>
    private static bool avisoClic;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!avisoClic)
        {
            avisoClic = true;
            Debug.Log("BookEscortPad: el clic SI llega al boton (" + direction + ").", this);
        }

        if (plate != null) plate.color = Color.white;
        BookEscortInput.Set(direction, true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (plate != null) plate.color = Face;
        BookEscortInput.Set(direction, false);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (plate != null) plate.color = Face;
        BookEscortInput.Set(direction, false);
    }

    private void OnDisable()
    {
        if (plate != null) plate.color = Face;
        BookEscortInput.Set(direction, false);
    }
}
