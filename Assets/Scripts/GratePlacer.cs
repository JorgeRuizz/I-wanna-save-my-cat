using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Pone la Reja de Hierro: muestra en vivo hasta dónde llegaría la fila de
/// barrotes y si se puede colocar ahí.
///
/// LA VISTA PREVIA ES UNA LÍNEA, no una celda. Las otras trampas se ponen en un
/// cuadrito; esta ocupa un tramo entero de pared a pared, así que lo que hay que
/// mostrar antes de confirmar es exactamente eso — el tramo completo. Una vista
/// previa de una sola celda dejaría al jugador adivinando dónde termina la reja,
/// que es justo lo único que necesita saber para decidir.
///
/// Y POR ESO LA VALIDACIÓN ES LO IMPORTANTE. Una reja llega hasta
/// `IronGrateTrap.MaxLength` celdas. Si el tramo entre paredes es más largo, los
/// barrotes no alcanzan la pared del fondo, queda un hueco, y los enemigos
/// simplemente le sacan la vuelta: la trampa no serviría de nada. Entonces no se
/// deja colocar — y no alcanza con pintarla de rojo, porque un rojo que igual te
/// deja confirmar enseña que el rojo no significa nada.
///
/// En rojo, además, se dice POR QUÉ en pocas palabras. Un tramo rechazado sin
/// explicación se lee como un bug del juego, no como una regla.
/// </summary>
public class GratePlacer : MonoBehaviour
{
    [SerializeField] private KeyCode confirmKey = KeyCode.Mouse0;
    [SerializeField] private KeyCode cancelKey = KeyCode.Escape;

    [SerializeField] private Color validColor = new Color(0.65f, 0.88f, 1f, 0.6f);
    [SerializeField] private Color invalidColor = new Color(1f, 0.32f, 0.28f, 0.6f);

    [Tooltip("A cuántas celdas enfrente del jugador se tiende el tramo.")]
    [SerializeField] private float placementDistance = 1f;

    private PlayerController playerController;
    private Tilemap[] obstacleTilemaps;

    private readonly List<GameObject> previewBars = new List<GameObject>();
    private readonly List<Vector2> pendingCells = new List<Vector2>();
    private readonly List<Vector2> lastDrawn = new List<Vector2>();

    private Vector2 spanDirection = Vector2.right;

    private bool placing;
    private bool pendingValid;
    private bool lastDrawnValid;
    private int refundIfCancelled;

    private ScreenBannerFactory.Parts hint;

    public bool IsPlacing => placing;

    public void BeginPlacement(int refundIfCancelled)
    {
        if (placing) return;

        if (playerController == null) playerController = GetComponent<PlayerController>();

        // Las mismas tres capas que mira el colocador de pinchos: paredes,
        // objetos y huecos. Se buscan acá y no en un campo de la escena porque
        // este componente se agrega por código.
        if (obstacleTilemaps == null)
        {
            GameObject wallsObj = GameObject.Find("Tilemap");
            GameObject objectsObj = GameObject.Find("Objects");
            GameObject holesObj = GameObject.Find("Tilemap - Holes");

            obstacleTilemaps = new[]
            {
                wallsObj != null ? wallsObj.GetComponent<Tilemap>() : null,
                objectsObj != null ? objectsObj.GetComponent<Tilemap>() : null,
                holesObj != null ? holesObj.GetComponent<Tilemap>() : null,
            };
        }

        this.refundIfCancelled = refundIfCancelled;
        placing = true;
    }

    private void Update()
    {
        if (!placing) return;

        BuildSpan();
        DrawPreviewIfChanged();
        UpdateHint();


        // ====================== LOS BOTONES DEL CELULAR ======================
        //
        // Las MISMAS acciones que las teclas de abajo. La barra las dibuja
        // solo en modo celular, y el que no gira no ofrece girar (ver
        // `PlacementControls`).
        PlacementControls.Offer(Confirm, null, Cancel, pendingValid);

        if (PlayerInputLock.Allows && Input.GetKeyDown(cancelKey))
        {
            Cancel();
            return;
        }

        if (PlayerInputLock.Allows && Input.GetKeyDown(confirmKey) && pendingValid) Confirm();
    }

    /// <summary>Calcula el tramo que ocuparía la reja desde donde mira el
    /// jugador.
    ///
    /// El tramo crece PERPENDICULAR a hacia dónde mira: mirando arriba o abajo,
    /// la reja se tiende de izquierda a derecha, y al revés. Es lo que uno
    /// espera de una reja que cierra un pasillo — se pone cruzada al paso, no a
    /// lo largo.</summary>
    private void BuildSpan()
    {
        pendingCells.Clear();

        Vector2 facing = playerController != null ? playerController.FacingDirection : Vector2.down;
        if (facing == Vector2.zero) facing = Vector2.down;

        Vector2 cardinal = Mathf.Abs(facing.y) >= Mathf.Abs(facing.x)
            ? new Vector2(0f, Mathf.Sign(facing.y))
            : new Vector2(Mathf.Sign(facing.x), 0f);

        Vector2 across = new Vector2(-cardinal.y, cardinal.x);
        spanDirection = across;

        Vector2 playerCell = GridPathfinder.SnapToCellCenter(transform.position, obstacleTilemaps);
        Vector2 start = GridPathfinder.SnapToCellCenter(playerCell + cardinal * placementDistance, obstacleTilemaps);

        // Se tiende hacia los dos lados desde el punto de partida hasta tocar
        // pared, sin pasarse del alcance.
        bool reachedBack = Sweep(start, -across, pendingCells);
        pendingCells.Reverse();

        pendingCells.Add(start);

        bool reachedFront = Sweep(start, across, pendingCells);

        bool startIsFloor = IsGrateCell(start);

        // Válido solo si TOCA LAS DOS PAREDES dentro del alcance. Que entre por
        // poco no alcanza: una reja que no llega de lado a lado deja el hueco
        // por donde pasan, y entonces no sirve para nada.
        pendingValid = startIsFloor && reachedBack && reachedFront
            && pendingCells.Count <= IronGrateTrap.MaxLength;
    }

    /// <summary>Avanza celda a celda hasta la pared. Devuelve true si LLEGÓ a
    /// una pared dentro del alcance, y false si se le acabó el alcance antes —
    /// que es exactamente el caso que hay que rechazar.</summary>
    private bool Sweep(Vector2 from, Vector2 direction, List<Vector2> into)
    {
        for (int step = 1; step <= IronGrateTrap.MaxLength; step++)
        {
            Vector2 cell = from + direction * step;

            if (!IsGrateCell(cell)) return true;

            into.Add(cell);
        }

        return false;
    }

    /// <summary>Si en esa celda se pueden clavar barrotes: piso libre, ni pared
    /// ni hueco ni lava. Misma prueba que usa el colocador de pinchos, y por la
    /// misma razón — lo que no es piso para el jugador tampoco lo es para una
    /// trampa.</summary>
    private bool IsGrateCell(Vector2 point)
    {
        return GridPathfinder.IsWalkableWorld(point, obstacleTilemaps)
            && !GridPathfinder.IsHazardousWorld(point, obstacleTilemaps);
    }

    /// <summary>Redibuja los barrotes fantasma solo cuando el tramo cambió.
    ///
    /// Esto no es un detalle de rendimiento nada más: rearmar hasta ocho objetos
    /// por cuadro hace que la vista previa titile mientras el jugador no se
    /// mueve, y un fantasma que titila se lee como que el juego no se decide.</summary>
    private void DrawPreviewIfChanged()
    {
        if (pendingValid == lastDrawnValid && SameCells(pendingCells, lastDrawn)) return;

        ClearPreview();

        Color color = pendingValid ? validColor : invalidColor;

        foreach (Vector2 cell in pendingCells)
        {
            GameObject obj = new GameObject("PreviaDeReja");
            obj.transform.position = new Vector3(cell.x, cell.y - 0.5f, 0f);

            SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = IronGrateSpriteFactory.Bars;
            renderer.color = color;
            renderer.sortingOrder = 6;

            previewBars.Add(obj);
        }

        lastDrawn.Clear();
        lastDrawn.AddRange(pendingCells);
        lastDrawnValid = pendingValid;
    }

    private static bool SameCells(List<Vector2> a, List<Vector2> b)
    {
        if (a.Count != b.Count) return false;

        for (int i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i]) return false;
        }

        return true;
    }

    /// <summary>El cartel que dice por qué no se puede. Solo aparece cuando hay
    /// algo que explicar: en verde no estorba la pantalla.</summary>
    private void UpdateHint()
    {
        if (pendingValid)
        {
            if (hint != null) hint.Root.SetActive(false);
            return;
        }

        if (hint == null)
        {
            // Chico de entrada: este cartel SOLO existe mientras estas
            // colocando una reja, o sea siempre con el juego corriendo. No
            // tiene un caso "pausado" que atender.
            hint = ScreenBannerFactory.BuildForLivePlay("AvisoDeReja", new Vector2(0f, -120f),
                ScreenBannerFactory.StoryHeadlineFontSize, ScreenBannerFactory.StorySubtitleFontSize);

            if (hint == null) return;
        }

        hint.Headline.text = "AQUÍ NO";
        hint.Subtitle.text = pendingCells.Count > IronGrateTrap.MaxLength
            ? "El tramo es muy ancho: la reja no llegaría a la otra pared"
            : "La reja necesita piso parejo de pared a pared";

        hint.Root.SetActive(true);
    }

    private void Confirm()
    {
        Tilemap grid = obstacleTilemaps != null && obstacleTilemaps.Length > 0
            ? obstacleTilemaps[0]
            : null;

        List<Vector2> cells = new List<Vector2>(pendingCells);

        IronGrateTrap grate = IronGrateTrap.Create(cells, grid);

        if (grate != null && cells.Count > 0) GrateLever.Create(LeverSpot(cells), grate);

        Finish();
    }

    /// <summary>Dónde va la palanca: EN LA PARED, no en el piso.
    ///
    /// Es la celda que sigue justo después de la última del tramo — y esa celda
    /// es pared por definición, porque es exactamente donde el barrido se tuvo
    /// que detener. Eso resuelve dos cosas de una: la palanca queda donde uno
    /// espera encontrar una palanca, y no ocupa ninguna celda de piso, así que
    /// no estorba el paso por el hueco que la reja protege.
    ///
    /// Se alcanza igual desde el piso: de centro de pared a centro de la celda
    /// de piso vecina hay 1, y la palanca llega a 1.6.</summary>
    private Vector2 LeverSpot(List<Vector2> cells)
    {
        Vector2 last = cells[cells.Count - 1];

        // Con dos celdas o más, la dirección sale del tramo mismo; con una
        // sola, del lado hacia el que se estaba tendiendo.
        Vector2 direction = cells.Count > 1 ? (last - cells[cells.Count - 2]).normalized : spanDirection;

        return last + direction;
    }

    private void Cancel()
    {
        if (refundIfCancelled > 0) Currency.Add(refundIfCancelled);

        Finish();
    }

    private void Finish()
    {
        placing = false;

        ClearPreview();
        pendingCells.Clear();
        lastDrawn.Clear();

        if (hint != null) hint.Root.SetActive(false);
    }

    private void ClearPreview()
    {
        foreach (GameObject bar in previewBars)
        {
            if (bar != null) Destroy(bar);
        }

        previewBars.Clear();
    }
}
