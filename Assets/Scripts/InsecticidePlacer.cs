using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Colocación con fantasma del Insecticida. No crea ni activa el
/// campo hasta confirmar; Escape devuelve exactamente la moneda cobrada.</summary>
public class InsecticidePlacer : MonoBehaviour
{
    private const float MaxPlacementRange = 8f;
    private static readonly Collider2D[] overlapBuffer = new Collider2D[24];
    private static InsecticidePlacer instance;

    private GameObject previewRoot;
    private SpriteRenderer deviceRenderer;
    private SpriteRenderer areaRenderer;
    private TextMesh status;
    private Tilemap grid;
    private Tilemap[] obstacles;
    private Vector2 candidate;
    private bool candidateValid;
    private int refundAmount;
    private List<Vector2> occupiedFields;
    private List<Transform> protectedObjects;

    public static bool IsPlacing => instance != null && instance.previewRoot != null;

    public static InsecticidePlacer Ensure()
    {
        if (instance != null) return instance;
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null) return null;
        instance = player.GetComponent<InsecticidePlacer>();
        if (instance == null) instance = player.AddComponent<InsecticidePlacer>();
        return instance;
    }

    public void BeginPlacement(int refundOnCancel)
    {
        if (IsPlacing || PlayerProgress.InsecticidePlaced) return;
        refundAmount = Mathf.Max(0, refundOnCancel);
        grid = FindGrid();
        obstacles = GridPathfinder.SceneObstacles();
        occupiedFields = new List<Vector2>();
        protectedObjects = new List<Transform> { transform };
        GameObject[] centers = GameObject.FindGameObjectsWithTag("EnergyCenter");
        for (int i = 0; i < centers.Length; i++)
            if (centers[i] != null) protectedObjects.Add(centers[i].transform);
        foreach (LevelExitDoor door in FindObjectsOfType<LevelExitDoor>())
            if (door != null) protectedObjects.Add(door.transform);
        foreach (GrateLever lever in FindObjectsOfType<GrateLever>())
            if (lever != null) protectedObjects.Add(lever.transform);
        foreach (PaidRoomDoor door in FindObjectsOfType<PaidRoomDoor>())
            if (door != null) protectedObjects.Add(door.transform);
        foreach (ElectrifyingTrap trap in FindObjectsOfType<ElectrifyingTrap>())
            if (trap != null) occupiedFields.Add(trap.transform.position);
        foreach (InsecticideField field in FindObjectsOfType<InsecticideField>())
            if (field != null) occupiedFields.Add(field.transform.position);
        if (grid == null)
        {
            Cancel();
            return;
        }

        previewRoot = new GameObject("VistaPreviaInsecticida");
        deviceRenderer = previewRoot.AddComponent<SpriteRenderer>();
        deviceRenderer.sprite = InsecticideSpriteFactory.Device;
        deviceRenderer.sortingOrder = 8;
        GameObject area = new GameObject("ÁreaPreview");
        area.transform.SetParent(previewRoot.transform, false);
        areaRenderer = area.AddComponent<SpriteRenderer>();
        areaRenderer.sprite = InsecticideSpriteFactory.Cloud;
        areaRenderer.sortingOrder = 7;
        area.transform.localScale = new Vector3(grid.cellSize.x * 3f, grid.cellSize.y * 3f, 1f);
        GameObject label = new GameObject("Indicador");
        label.transform.SetParent(previewRoot.transform, false);
        label.transform.localPosition = new Vector3(0f, 0.72f, 0f);
        status = label.AddComponent<TextMesh>();
        status.font = UiFont.Pixel;
        status.fontSize = 44;
        status.characterSize = 0.06f;
        status.anchor = TextAnchor.MiddleCenter;
        status.alignment = TextAlignment.Center;
        MeshRenderer textRenderer = label.GetComponent<MeshRenderer>();
        if (textRenderer != null && status.font != null) textRenderer.material = status.font.material;
        UpdatePreview();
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
        PlacementControls.Offer(Confirm, null, Cancel, candidateValid);

        if (Input.GetKeyDown(KeyCode.Escape)) Cancel();
        else if (Input.GetKeyDown(KeyCode.Mouse0) && candidateValid) Confirm();
    }

    private void UpdatePreview()
    {
        Camera camera = Camera.main;
        if (camera == null || previewRoot == null) return;
        // EL PUNTERO Y NO EL MOUSE: en la computadora es el mouse de siempre,
        // en el celular el dedo que toco el mapa (ver `PlayerPointer`).
        Vector3 screen = PlayerPointer.ScreenPosition;
        screen.z = Mathf.Abs(camera.transform.position.z - transform.position.z);
        Vector2 mouseWorld = camera.ScreenToWorldPoint(screen);
        Vector2 offset = mouseWorld - (Vector2)transform.position;
        if (offset.magnitude > MaxPlacementRange) offset = offset.normalized * MaxPlacementRange;
        candidate = GridPathfinder.SnapToCellCenter((Vector2)transform.position + offset, obstacles);
        previewRoot.transform.position = new Vector3(candidate.x, candidate.y, transform.position.z);
        candidateValid = IsValid(candidate);
        Color tint = candidateValid ? new Color(0.5f, 0.88f, 1f, 0.8f) : new Color(1f, 0.32f, 0.35f, 0.82f);
        deviceRenderer.color = tint;
        areaRenderer.color = candidateValid ? new Color(0.35f, 0.74f, 1f, 0.3f) : new Color(1f, 0.2f, 0.25f, 0.3f);
        status.text = candidateValid
            ? "3×3 · CARGA 30%\nCLIC: COLOCAR   ESC: CANCELAR"
            : "UBICACIÓN BLOQUEADA";
        status.color = candidateValid ? new Color(0.65f, 0.94f, 1f) : new Color(1f, 0.55f, 0.55f);
    }

    private bool IsValid(Vector2 point)
    {
        if (grid == null || obstacles == null || obstacles.Length == 0) return false;
        Vector3Int cell3 = grid.WorldToCell(point);
        if (!grid.cellBounds.Contains(cell3) || !GridPathfinder.IsWalkableWorld(point, obstacles)
            || GridPathfinder.IsHazardousWorld(point, obstacles) || LavaTerrain.IsHole(point)) return false;
        if (protectedObjects != null)
            for (int i = 0; i < protectedObjects.Count; i++)
                if (protectedObjects[i] != null && SameCell(point, protectedObjects[i].position)) return false;

        int count = Physics2D.OverlapBoxNonAlloc(point, grid.cellSize * 0.72f, 0f, overlapBuffer);
        for (int i = 0; i < count; i++)
            if (overlapBuffer[i] != null && !overlapBuffer[i].isTrigger) return false;
        if (occupiedFields != null)
            for (int i = 0; i < occupiedFields.Count; i++)
                if (SameCell(point, occupiedFields[i])) return false;
        return true;
    }

    private bool SameCell(Vector2 a, Vector2 b)
    {
        Vector3Int ca = grid.WorldToCell(a);
        Vector3Int cb = grid.WorldToCell(b);
        return ca.x == cb.x && ca.y == cb.y;
    }

    private static Tilemap FindGrid()
    {
        GameObject obj = GameObject.Find("Tilemap");
        return obj != null ? obj.GetComponent<Tilemap>() : null;
    }

    private void Confirm()
    {
        InsecticideField field = InsecticideField.Place(candidate, ProceduralLevelSeed.Seed, transform.position.z);
        if (field == null) { Cancel(); return; }
        refundAmount = 0;
        SaveSlots.AutoSave();
        Clear();
    }

    private void Cancel()
    {
        if (refundAmount > 0) Currency.Add(refundAmount);
        refundAmount = 0;
        Clear();
    }

    private void Clear()
    {
        if (previewRoot != null) Destroy(previewRoot);
        previewRoot = null;
        deviceRenderer = null;
        areaRenderer = null;
        status = null;
        occupiedFields = null;
        protectedObjects = null;
    }

    private void OnDestroy()
    {
        if (previewRoot != null)
        {
            Destroy(previewRoot);
            if (refundAmount > 0) Currency.Add(refundAmount);
        }
        if (instance == this) instance = null;
    }
}
