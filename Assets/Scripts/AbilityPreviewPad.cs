using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Las habilidades activables, espejadas dentro de la ventanita de la pelea
/// mientras hay un minijuego abierto.
///
/// ====================== POR QUE SOLO LAS DE CLIC CON ENFRIAMIENTO ======================
///
/// Con el libro abierto el jugador puede esquivar (ver `BookEscortPad`) pero
/// no puede usar nada. Y de todo lo que tiene, solo una clase de habilidad
/// necesita estar acá:
///
/// - LAS PASIVAS no se tocan nunca. Un ícono que no hace nada al apretarlo es
///   ruido en una ventana de doscientos píxeles.
/// - LAS DE INTERRUPTOR (la Sombra, el Imán) están prendidas o apagadas y así
///   se quedan. Apagar el Imán en medio de un minijuego no es una jugada.
/// - LAS DE CLIC CON ENFRIAMIENTO sí: son las únicas donde el MOMENTO importa,
///   y el momento es justo lo que el minijuego te está robando.
///
/// ====================== Y LA LISTA NO SE ESCRIBE A MANO ======================
///
/// Esto no conoce ninguna habilidad por su nombre. Mira la tira del HUD y se
/// queda con las filas que cumplen las dos condiciones a la vez:
///
///   1. Tienen un `Button` — o sea que se pueden apretar.
///   2. Tienen una `Image` en modo `Filled` — o sea que tienen enfriamiento.
///
/// Una pasiva no pasa la primera; un interruptor no pasa la segunda. Y una
/// habilidad nueva aparece acá sola, sin tocar este archivo, que es lo que
/// evita que el día de mañana falte una y nadie se entere.
///
/// ====================== EL CLIC SE REENVIA, NO SE REIMPLEMENTA ======================
///
/// El botón espejo no sabe qué hace la habilidad: le invoca el `onClick` al
/// botón de verdad. Así cada habilidad conserva su propia activación —con sus
/// chequeos, su costo y su enfriamiento— y acá no hay una segunda copia de
/// esa lógica que se pueda quedar vieja.
/// </summary>
public class AbilityPreviewPad : MonoBehaviour
{
    /// <summary>Lado de cada ícono espejado.</summary>
    private const float ButtonSize = 22f;
    private const float Gap = 3f;

    /// <summary>Cuántos caben. Más que esto y la fila se come la ventanita;
    /// es poco probable llegar, porque las de clic con enfriamiento son unas
    /// pocas a la vez.</summary>
    private const int MaxShown = 6;

    // A partir de la sexta placa la siguiente columna pisaría la flecha
    // izquierda del pad. Los seis objetivos táctiles conservan sus 22 puntos.
    private const int Columns = 5;

    private class Mirror
    {
        public Transform Source;
        public Image Icon;
        public Image Fill;
        public Image SourceFill;
        public Button SourceButton;
        public GameObject Root;
    }

    private readonly List<Mirror> mirrors = new List<Mirror>();
    private RectTransform row;
    private float rescanTimer;

    public static AbilityPreviewPad Build(Transform parent, float bottom)
    {
        GameObject obj = new GameObject("HabilidadesDelPreview",
            typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = new Vector2(5f, bottom);
        rect.sizeDelta = new Vector2(ButtonSize, ButtonSize);

        AbilityPreviewPad pad = obj.AddComponent<AbilityPreviewPad>();
        pad.row = rect;
        pad.Rescan();

        return pad;
    }

    private void Update()
    {
        // ====================== SE REVISA CADA TANTO, NO POR CUADRO ======================
        //
        // Buscar las filas del HUD recorre los hijos del Canvas, y lo que
        // cambia —desbloquear una habilidad, perderla— no pasa dos veces por
        // segundo. Entre revisión y revisión solo se copian los
        // enfriamientos, que sí tienen que ir al día.
        rescanTimer -= Time.unscaledDeltaTime;
        if (rescanTimer <= 0f)
        {
            rescanTimer = 0.5f;
            Rescan();
        }

        for (int i = 0; i < mirrors.Count; i++)
        {
            Mirror mirror = mirrors[i];
            if (mirror.Fill == null || mirror.SourceFill == null) continue;

            mirror.Fill.fillAmount = mirror.SourceFill.fillAmount;
            mirror.Icon.color = mirror.Fill.fillAmount >= 0.999f
                ? AbilityHudArt.PlateIcon : AbilityHudArt.PlateOff;
        }
    }

    /// <summary>Vuelve a leer qué habilidades activables hay prendidas.</summary>
    private void Rescan()
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return;

        List<Transform> wanted = new List<Transform>();

        for (int i = 0; i < canvas.transform.childCount; i++)
        {
            Transform child = canvas.transform.GetChild(i);

            if (!child.gameObject.activeSelf) continue;
            if (!child.name.EndsWith("Hud Row")) continue;

            if (child.GetComponentInChildren<Button>(true) == null) continue;
            if (FindFill(child) == null) continue;

            wanted.Add(child);
            if (wanted.Count >= MaxShown) break;
        }

        // Nada cambió: no se rearma. Reconstruir la fila cada medio segundo
        // le reiniciaría la animación a lo que ya estaba bien.
        if (SameAsNow(wanted)) return;

        Rebuild(wanted);
    }

    private bool SameAsNow(List<Transform> wanted)
    {
        if (wanted.Count != mirrors.Count) return false;

        for (int i = 0; i < wanted.Count; i++)
        {
            if (mirrors[i].Source != wanted[i]) return false;
        }

        return true;
    }

    private void Rebuild(List<Transform> wanted)
    {
        for (int i = 0; i < mirrors.Count; i++)
        {
            if (mirrors[i].Root != null) Destroy(mirrors[i].Root);
        }

        mirrors.Clear();

        float step = ButtonSize + Gap;
        for (int i = 0; i < wanted.Count; i++)
        {
            Vector2 position = new Vector2((i % Columns) * step, (i / Columns) * step);
            Mirror mirror = BuildOne(wanted[i], position);
            if (mirror != null) mirrors.Add(mirror);
        }
        int cols = Mathf.Clamp(wanted.Count, 1, Columns);
        row.sizeDelta = new Vector2(cols * step - Gap, wanted.Count > Columns ? step + ButtonSize : ButtonSize);
    }

    private Mirror BuildOne(Transform source, Vector2 position)
    {
        Image sourceIcon = SourceIcon(source);
        if (sourceIcon == null) return null;

        GameObject obj = new GameObject(source.name + " (espejo)",
            typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(row, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(ButtonSize, ButtonSize);

        Image face = obj.GetComponent<Image>();
        face.sprite = AbilityHudArt.Plate;

        // El relleno del enfriamiento, debajo del dibujo: se copia del
        // original cuadro a cuadro (ver `Update`).
        GameObject fillObject = new GameObject("Enfriamiento",
            typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(obj.transform, false);

        RectTransform fillRect = (RectTransform)fillObject.transform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        Image fill = fillObject.GetComponent<Image>();
        fill.sprite = AbilityHudArt.Charge;
        Image sourceFill = FindFill(source);
        fill.fillAmount = sourceFill != null ? sourceFill.fillAmount : 0f;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.raycastTarget = false;

        GameObject iconObject = new GameObject("Dibujo",
            typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(obj.transform, false);

        RectTransform iconRect = (RectTransform)iconObject.transform;
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = new Vector2(3f, 3f);
        iconRect.offsetMax = new Vector2(-3f, -3f);

        Image icon = iconObject.GetComponent<Image>();
        icon.sprite = sourceIcon.sprite;
        icon.preserveAspect = true;
        icon.color = fill.fillAmount >= 0.999f ? AbilityHudArt.PlateIcon : AbilityHudArt.PlateOff;
        icon.raycastTarget = false;

        Button sourceButton = source.GetComponentInChildren<Button>(true);
        Button button = obj.GetComponent<Button>();
        button.targetGraphic = face;

        // El clic se reenvia al boton de verdad. Ver el comentario de la
        // clase: aca no hay una segunda copia de ninguna activacion.
        if (sourceButton != null)
            button.onClick.AddListener(() => sourceButton.onClick.Invoke());

        return new Mirror
        {
            Source = source,
            Root = obj,
            Icon = icon,
            Fill = fill,
            SourceFill = sourceFill,
            SourceButton = sourceButton,
        };
    }

    /// <summary>El relleno de enfriamiento: la `Image` en modo `Filled`. Se
    /// busca por TIPO y no por nombre, igual que hace cada habilidad con su
    /// propia fila — el nombre depende de qué fila se clonó.</summary>
    private static Image FindFill(Transform row)
    {
        Image[] images = row.GetComponentsInChildren<Image>(true);

        for (int i = 0; i < images.Length; i++)
        {
            if (images[i].type == Image.Type.Filled) return images[i];
        }

        return null;
    }

    private static Image SourceIcon(Transform row)
    {
        Image styledIcon = AbilitiesHudIconStyler.FindStyledIcon(row);
        if (styledIcon != null) return styledIcon;

        Image[] images = row.GetComponentsInChildren<Image>(true);

        for (int i = 0; i < images.Length; i++)
        {
            if (images[i].sprite != null && images[i].type != Image.Type.Filled)
                return images[i];
        }

        return null;
    }
}
