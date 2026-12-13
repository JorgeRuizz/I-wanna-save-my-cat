using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Modo de colocación de la Barricada comprada en la Tienda (ver
/// `Shop.BuyBarricade`) — aparece una vista previa semitransparente (el
/// mismo Prefab de verdad, con el collider apagado mientras tanto) que sigue
/// al mouse dentro de un rango máximo desde el jugador, se puede rotar, y se
/// confirma o cancela con teclas dedicadas. Mientras dura, `PlayerAttack` y
/// `PlayerMelee` dejan de disparar/atacar (ver `IsPlacing`) para no pelear
/// por el mismo click del mouse.
/// </summary>
public class BarricadePlacer : MonoBehaviour
{
    [Header("Prefab y colocación")]
    [SerializeField] private Barricade barricadePrefab;
    [Tooltip("Qué tan lejos del jugador se puede llegar a colocar, como máximo.")]
    [SerializeField] private float maxPlacementRange = 4f;
    [SerializeField] private float rotationStepDegrees = 45f;

    [Header("Controles (mientras se está colocando)")]
    [SerializeField] private KeyCode rotateCounterClockwiseKey = KeyCode.Q;
    [SerializeField] private KeyCode rotateClockwiseKey = KeyCode.E;
    [SerializeField] private KeyCode confirmKey = KeyCode.Space;
    [SerializeField] private KeyCode cancelKey = KeyCode.Escape;

    [Header("Color de la vista previa (fantasma)")]
    [SerializeField] private Color validGhostColor = new Color(0.6f, 1f, 0.6f, 0.55f);
    [SerializeField] private Color invalidGhostColor = new Color(1f, 0.4f, 0.4f, 0.55f);

    /// <summary>True mientras hay una Barricada en modo "fantasma" esperando
    /// que el jugador la confirme o cancele — otros scripts de ataque la
    /// consultan para no disparar/atacar por arriba de la colocación.</summary>
    public static bool IsPlacing { get; private set; }

    private Barricade ghost;
    private SpriteRenderer ghostRenderer;
    private Collider2D ghostCollider;
    private float ghostRotation;
    private int pendingMaxHealth;
    private int pendingRefundIfCancelled;
    private bool pendingSpotValid;
    private Tilemap[] obstacleTilemaps;

    /// <summary>Llamado por `Shop.BuyBarricade` justo después de cobrar —
    /// "maxHealth" es la vida con la que nace la Barricada (`Shop` ya la
    /// calculó como `Barricade Health Multiplier` veces la vida máxima
    /// actual del jugador, no una copia 1:1), "refundIfCancelled" es cuánto
    /// devolver si el jugador cancela la colocación en vez de confirmarla.</summary>
    public void BeginPlacement(int maxHealth, int refundIfCancelled)
    {
        if (barricadePrefab == null || IsPlacing) return;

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

        pendingMaxHealth = maxHealth;
        pendingRefundIfCancelled = refundIfCancelled;
        ghostRotation = 0f;

        ghost = Instantiate(barricadePrefab, transform.position, Quaternion.identity);
        ghostRenderer = ghost.GetComponent<SpriteRenderer>();
        ghostCollider = ghost.GetComponent<Collider2D>();

        // Fantasma: sin collider (no debe bloquear nada ni ser golpeable
        // todavía) y semitransparente hasta confirmar.
        if (ghostCollider != null) ghostCollider.enabled = false;

        IsPlacing = true;
    }

    private void Update()
    {
        if (!IsPlacing || ghost == null) return;

        // La barrera se "pega" a la grilla del Tilemap (cae en el centro de
        // una celda) en vez de flotar libre siguiendo al mouse — así cada
        // barrera ocupa una celda exacta del pathfinding, y en un pasillo de
        // 2 de ancho las dos barreras caen prolijas en sus dos celdas, sin
        // encimarse ni quedar desalineadas.
        Vector2 desired = GetClampedMouseWorldPosition();
        Vector2 snapped = GridPathfinder.SnapToCellCenter(desired, obstacleTilemaps);

        // Ojo con esto: "snapped" es un Vector2 — asignarlo directo a
        // transform.position (Vector3) lo convierte con Z=0, PISANDO el Z
        // real con el que se instanció el fantasma (el del Player, un Z
        // normal y visible). Con Z=0 el fantasma queda funcionando bien
        // (sigue al mouse, detecta si el lugar es válido) pero renderizado
        // fuera del rango visible de la cámara — invisible, mismo bug que ya
        // pasó con las trampas de "Trampas al Morir" (ver GoblinAI.
        // TryDropDeathTrap). Por eso acá se pisan solo X/Y, nunca Z.
        Vector3 ghostPosition = ghost.transform.position;
        ghostPosition.x = snapped.x;
        ghostPosition.y = snapped.y;
        ghost.transform.position = ghostPosition;

        if (PlayerInputLock.Allows && Input.GetKeyDown(rotateCounterClockwiseKey)) ghostRotation += rotationStepDegrees;
        if (PlayerInputLock.Allows && Input.GetKeyDown(rotateClockwiseKey)) ghostRotation -= rotationStepDegrees;
        ghost.transform.rotation = Quaternion.Euler(0f, 0f, ghostRotation);

        // Válido = celda libre (caminable) Y anclada a una pared o a otra
        // barrera ya puesta. Sin el anclaje, se podrían poner barreras
        // flotando en medio de una sala, que no sellan nada — acá se obliga a
        // que toquen una pared (o se encadenen a otra barrera) para que
        // realmente puedan tapar un pasillo.
        bool walkable = GridPathfinder.IsWalkableWorld(snapped, obstacleTilemaps);
        bool anchored = GridPathfinder.IsWallOrBarricadeAdjacent(snapped, obstacleTilemaps);
        pendingSpotValid = walkable && anchored;
        if (ghostRenderer != null) ghostRenderer.color = pendingSpotValid ? validGhostColor : invalidGhostColor;


        // ====================== LOS BOTONES DEL CELULAR ======================
        //
        // Las MISMAS acciones que las teclas de abajo. La barra las dibuja
        // solo en modo celular, y el que no gira no ofrece girar (ver
        // `PlacementControls`).
        PlacementControls.Offer(ConfirmPlacement, RotateOneStep, CancelPlacement,
            pendingSpotValid);

        if (PlayerInputLock.Allows && Input.GetKeyDown(confirmKey) && pendingSpotValid)
        {
            ConfirmPlacement();
        }
        else if (PlayerInputLock.Allows && Input.GetKeyDown(cancelKey))
        {
            CancelPlacement();
        }
    }

    private Vector2 GetClampedMouseWorldPosition()
    {
        // EL PUNTERO Y NO EL MOUSE: en la computadora es el mouse de siempre,
        // en el celular el dedo que toco el mapa (ver `PlayerPointer`).
        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(PlayerPointer.ScreenPosition);
        Vector2 origin = transform.position;
        Vector2 offset = (Vector2)mouseWorld - origin;

        if (offset.magnitude > maxPlacementRange)
        {
            offset = offset.normalized * maxPlacementRange;
        }

        return origin + offset;
    }

    /// <summary>Un paso de giro, el mismo que la tecla de girar en sentido
    /// horario. Un solo boton y no dos: en una pantalla, dos botones para dos
    /// sentidos del mismo giro es un boton de mas — dando la vuelta se llega
    /// igual a cualquier angulo.</summary>
    private void RotateOneStep()
    {
        ghostRotation -= rotationStepDegrees;
    }

    private void ConfirmPlacement()
    {
        if (ghostCollider != null) ghostCollider.enabled = true;
        if (ghostRenderer != null) ghostRenderer.color = Color.white;

        ghost.Setup(pendingMaxHealth);

        ghost = null;
        ghostRenderer = null;
        ghostCollider = null;
        IsPlacing = false;
    }

    private void CancelPlacement()
    {
        if (ghost != null) Destroy(ghost.gameObject);
        if (pendingRefundIfCancelled > 0) Currency.Add(pendingRefundIfCancelled);

        ghost = null;
        ghostRenderer = null;
        ghostCollider = null;
        IsPlacing = false;
    }

    /// <summary>Llamado por `PlayerDeathHandler` si el jugador muere
    /// mientras todavía está colocando (fantasma activo, nunca confirmado)
    /// — a diferencia de `SpikeTrapPlacer` (que sí se confirma solo donde
    /// murió, porque una trampa puede ir en cualquier celda caminable), acá
    /// se cancela y se devuelve la plata: una Barricada NECESITA estar
    /// anclada a una pared (`GridPathfinder.IsWallOrBarricadeAdjacent`), y
    /// el punto exacto donde murió el jugador no tiene por qué cumplir eso
    /// — forzarla ahí podría dejarla plantada en medio de una sala, sin
    /// sellar nada. Sin esto, `IsPlacing` quedaría trabado en true para
    /// siempre, bloqueando el ataque incluso después de reaparecer.</summary>
    public void CancelIfPlacing()
    {
        if (IsPlacing) CancelPlacement();
    }
}
