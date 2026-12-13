using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

/// <summary>Preview y colocación por cursor del generador electrificante.
/// Reusa el snap/validación del proyecto, pero es independiente de
/// `TrapPlacer` porque este objeto no dispara ni administra munición.</summary>
public class ElectrifyingTrapPlacer : MonoBehaviour
{
    private const float PreviewRadius = ElectrifyingTrap.EffectRadius; // Debe coincidir con el campo activo.
    private const float MaxPlacementRange = 8f;
    private static readonly Collider2D[] overlapBuffer = new Collider2D[16];

    private static ElectrifyingTrapPlacer instance;

    private GameObject previewRoot;
    private SpriteRenderer previewRenderer;
    private SpriteRenderer areaRenderer;
    private TextMesh statusText;
    private Tilemap grid;
    private Tilemap[] obstacleTilemaps;
    private Transform player;
    private Transform[] protectedCenters;
    private Transform[] doorsAndLevers;
    private List<ElectrifyingTrapRecord> existingTrapRecords;
    private int refundIfCancelled;
    private Vector2 candidate;
    private bool spotValid;

    public static bool IsPlacing => instance != null && instance.previewRoot != null;

    public static ElectrifyingTrapPlacer Ensure()
    {
        if (instance != null) return instance;

        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject == null) return null;

        instance = playerObject.GetComponent<ElectrifyingTrapPlacer>();
        if (instance == null) instance = playerObject.AddComponent<ElectrifyingTrapPlacer>();
        return instance;
    }

    public void BeginPlacement(int refundIfCancelled)
    {
        if (IsPlacing) return;

        this.refundIfCancelled = Mathf.Max(0, refundIfCancelled);
        player = transform;
        CacheSceneReferences();
        existingTrapRecords = ElectrifyingTrapProgress.GetForFloor(ProceduralLevelSeed.Seed);
        if (grid == null)
        {
            Currency.Add(this.refundIfCancelled);
            this.refundIfCancelled = 0;
            return;
        }

        BuildPreview();
        UpdatePreview();
    }

    private void CacheSceneReferences()
    {
        GameObject gridObject = GameObject.Find("Tilemap");
        grid = gridObject != null ? gridObject.GetComponent<Tilemap>() : null;

        GameObject objectsObject = GameObject.Find("Objects");
        GameObject holesObject = GameObject.Find("Tilemap - Holes");
        obstacleTilemaps = new[]
        {
            grid,
            objectsObject != null ? objectsObject.GetComponent<Tilemap>() : null,
            holesObject != null ? holesObject.GetComponent<Tilemap>() : null,
        };

        GameObject[] centers = GameObject.FindGameObjectsWithTag("EnergyCenter");
        protectedCenters = new Transform[centers.Length];
        for (int i = 0; i < centers.Length; i++) protectedCenters[i] = centers[i].transform;

        System.Collections.Generic.List<Transform> blocked = new System.Collections.Generic.List<Transform>();
        foreach (LevelExitDoor door in FindObjectsOfType<LevelExitDoor>())
            if (door != null) blocked.Add(door.transform);
        foreach (GrateLever lever in FindObjectsOfType<GrateLever>())
            if (lever != null) blocked.Add(lever.transform);
        foreach (PaidRoomDoor door in FindObjectsOfType<PaidRoomDoor>())
            if (door != null) blocked.Add(door.transform);
        doorsAndLevers = blocked.ToArray();
    }

    private void BuildPreview()
    {
        previewRoot = new GameObject("VistaPreviaTrampaElectrificante");
        previewRoot.transform.position = transform.position;

        previewRenderer = previewRoot.AddComponent<SpriteRenderer>();
        previewRenderer.sprite = ElectrifyingTrapSpriteFactory.Device;
        previewRenderer.sortingOrder = 8;

        GameObject area = new GameObject("Alcance");
        area.transform.SetParent(previewRoot.transform, false);
        area.transform.localScale = Vector3.one * PreviewRadius;
        areaRenderer = area.AddComponent<SpriteRenderer>();
        areaRenderer.sprite = ElectrifyingTrapSpriteFactory.AreaRing;
        areaRenderer.sortingOrder = 7;

        GameObject label = new GameObject("Validez");
        label.transform.SetParent(previewRoot.transform, false);
        label.transform.localPosition = new Vector3(0f, 0.8f, 0f);
        statusText = label.AddComponent<TextMesh>();
        statusText.font = UiFont.Pixel;
        statusText.fontSize = 48;
        statusText.characterSize = 0.075f;
        statusText.anchor = TextAnchor.MiddleCenter;
        statusText.alignment = TextAlignment.Center;
        statusText.color = Color.white;
        statusText.text = "";
        MeshRenderer textRenderer = label.GetComponent<MeshRenderer>();
        if (textRenderer != null)
        {
            textRenderer.material = statusText.font.material;
            textRenderer.sortingOrder = 10;
        }
    }

    private void Update()
    {
        if (!IsPlacing) return;

        UpdatePreview();
        if (!PlayerInputLock.Allows) return;


        // ====================== LOS BOTONES DEL CELULAR ======================
        //
        // Las MISMAS acciones que las teclas de abajo. La barra las dibuja
        // solo en modo celular, y el que no gira no ofrece girar (ver
        // `PlacementControls`).
        PlacementControls.Offer(ConfirmPlacement, null, CancelPlacement, spotValid);

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CancelPlacement();
        }
        else if (Input.GetKeyDown(KeyCode.Mouse0) && spotValid)
        {
            ConfirmPlacement();
        }
    }

    private void UpdatePreview()
    {
        Camera camera = Camera.main;
        if (camera == null) return;

        // EL PUNTERO Y NO EL MOUSE: en la computadora es el mouse de siempre,
        // en el celular el dedo que toco el mapa (ver `PlayerPointer`).
        Vector3 mouseScreen = PlayerPointer.ScreenPosition;
        mouseScreen.z = Mathf.Abs(camera.transform.position.z - transform.position.z);
        Vector2 mouseWorld = camera.ScreenToWorldPoint(mouseScreen);
        Vector2 offset = mouseWorld - (Vector2)transform.position;
        if (offset.magnitude > MaxPlacementRange) offset = offset.normalized * MaxPlacementRange;

        candidate = GridPathfinder.SnapToCellCenter((Vector2)transform.position + offset, obstacleTilemaps);
        Vector3 p = previewRoot.transform.position;
        p.x = candidate.x;
        p.y = candidate.y;
        previewRoot.transform.position = p;

        spotValid = IsSpotValid(candidate);
        Color tint = spotValid
            ? new Color(0.45f, 1f, 0.68f, 0.82f)
            : new Color(1f, 0.32f, 0.36f, 0.82f);
        previewRenderer.color = tint;
        areaRenderer.color = spotValid
            ? new Color(0.45f, 0.9f, 1f, 0.42f)
            : new Color(1f, 0.2f, 0.25f, 0.42f);
        statusText.text = spotValid ? "CLIC: COLOCAR   ESC: CANCELAR" : "UBICACIÓN BLOQUEADA";
        statusText.color = spotValid ? new Color(0.65f, 1f, 0.72f) : new Color(1f, 0.55f, 0.55f);
    }

    private bool IsSpotValid(Vector2 point)
    {
        if (grid == null || obstacleTilemaps == null) return false;

        Vector3Int cell3 = grid.WorldToCell(point);
        if (!grid.cellBounds.Contains(cell3)) return false;

        Vector3Int cell = new Vector3Int(cell3.x, cell3.y, 0);
        Tilemap holes = obstacleTilemaps.Length > 2 ? obstacleTilemaps[2] : null;
        if (holes != null && holes.GetTile(cell) != null) return false;
        if (!GridPathfinder.IsWalkableWorld(point, obstacleTilemaps)) return false;
        if (GridPathfinder.IsHazardousWorld(point, obstacleTilemaps)) return false;

        if (SameCell(point, player)) return false;
        if (protectedCenters != null)
        {
            for (int i = 0; i < protectedCenters.Length; i++)
                if (SameCell(point, protectedCenters[i])) return false;
        }
        if (doorsAndLevers != null)
        {
            for (int i = 0; i < doorsAndLevers.Length; i++)
                if (SameCell(point, doorsAndLevers[i])) return false;
        }

        // La huella de la máquina, no todo su radio de efecto, debe quedar
        // libre de colisiones sólidas y de otros generadores guardados.
        Vector2 footprintSize = new Vector2(grid.cellSize.x, grid.cellSize.y) * 0.72f;
        int overlapCount = Physics2D.OverlapBoxNonAlloc(point, footprintSize, 0f, overlapBuffer);
        for (int i = 0; i < overlapCount; i++)
        {
            Collider2D hit = overlapBuffer[i];
            if (hit != null && !hit.isTrigger) return false;
        }

        if (existingTrapRecords != null)
        {
            foreach (ElectrifyingTrapRecord record in existingTrapRecords)
            {
                if (SameCell(point, record.Position)) return false;
            }
        }

        return true;
    }

    private bool SameCell(Vector2 point, Transform other)
    {
        if (other == null || grid == null) return false;
        Vector3Int a = grid.WorldToCell(point);
        Vector3Int b = grid.WorldToCell(other.position);
        return a.x == b.x && a.y == b.y;
    }

    private bool SameCell(Vector2 point, Vector2 other)
    {
        Vector3Int a = grid.WorldToCell(point);
        Vector3Int b = grid.WorldToCell(other);
        return a.x == b.x && a.y == b.y;
    }

    private void ConfirmPlacement()
    {
        ElectrifyingTrap trap = ElectrifyingTrap.Place(candidate, ProceduralLevelSeed.Seed, transform.position.z);
        if (trap == null)
        {
            CancelPlacement();
            return;
        }

        Destroy(previewRoot);
        previewRoot = null;
        refundIfCancelled = 0;
        ClearPreviewReferences();
    }

    private void CancelPlacement()
    {
        if (previewRoot != null) Destroy(previewRoot);
        previewRoot = null;
        if (refundIfCancelled > 0) Currency.Add(refundIfCancelled);
        refundIfCancelled = 0;
        ClearPreviewReferences();
    }

    public void CancelIfPlacing()
    {
        if (IsPlacing) CancelPlacement();
    }

    private void ClearPreviewReferences()
    {
        previewRenderer = null;
        areaRenderer = null;
        statusText = null;
        existingTrapRecords = null;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        if (previewRoot != null)
        {
            Destroy(previewRoot);
        }
    }
}
