using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Modo de colocación de la trampa de Pinchos comprada en la Tienda (ver
/// `Shop.BuySpikeTrap`) — vista previa semitransparente que se confirma o
/// cancela con teclas dedicadas, igual que `BarricadePlacer`, pero la
/// posición NO la controla el mouse: la vista previa se engancha sola a la
/// celda de la grilla inmediatamente enfrente de hacia dónde está mirando el
/// jugador (`PlayerController.FacingDirection`, la misma dirección que ya
/// usa para apuntar/atacar), y la va siguiendo sola a medida que el jugador
/// se mueve o gira, sin que haya que apuntar con el mouse. Tampoco necesita
/// rotación propia (un pincho no "mira" hacia ningún lado) ni anclarse a una
/// pared — se puede colocar en CUALQUIER celda caminable del mapa, porque a
/// diferencia de una Barricada no bloquea el paso de nadie, solo lastima.
///
/// A diferencia de las trampas que suelta la habilidad "Trampas al Morir"
/// (que "caen" desde arriba, ver `FallingTrapSpawn`), esta aparece directo,
/// ya lista, en el lugar confirmado — mismo criterio que la Barricada.
///
/// El daño y la velocidad de activación de la trampa colocada son los
/// mismos que la daga del jugador en ese momento (ver `Spike.cs`, ya
/// sincronizado con `PlayerMelee` para CUALQUIER trampa de Pinchos, sin
/// importar de dónde salga) — no hace falta nada extra acá.
///
/// Dura `Lifetime Rounds` (5 por defecto) rondas nuevas desde que se coloca
/// — reusa `DeathTrapLifetime` (el mismo componente que ya usan las trampas
/// de la habilidad), que escucha `RoundManager.OnRoundStarted`: ese evento
/// se dispara tanto al superar una ronda de verdad como al reiniciar/morir y
/// volver a un checkpoint (`RoundManager.RestartAtRound`), así que la cuenta
/// de 5 rondas avanza en cualquiera de los dos casos, tal como se pidió.
/// </summary>
public class SpikeTrapPlacer : MonoBehaviour
{
    [Header("Prefab y colocación")]
    [Tooltip("Reusá el mismo Prefab de la habilidad \"Trampas al Morir\" (Ability Spike Trap Variant) — ya tiene Only Damage Goblins tildado, así el jugador nunca se lastima solo con sus propias trampas.")]
    [SerializeField] private Spike spikeTrapPrefab;
    [Tooltip("A qué distancia del jugador, en la dirección hacia donde está mirando, se busca la celda de colocación — 1 (una celda) por defecto, para que sea siempre \"la de enfrente\".")]
    [SerializeField] private float placementDistance = 1f;
    [SerializeField] private int lifetimeRounds = 5;

    [Header("Controles (mientras se está colocando)")]
    [SerializeField] private KeyCode confirmKey = KeyCode.Space;
    [SerializeField] private KeyCode cancelKey = KeyCode.Escape;

    [Header("Color de la vista previa (fantasma)")]
    [SerializeField] private Color validGhostColor = new Color(0.6f, 1f, 0.6f, 0.55f);
    [SerializeField] private Color invalidGhostColor = new Color(1f, 0.4f, 0.4f, 0.55f);

    /// <summary>True mientras hay una trampa en modo "fantasma" esperando
    /// que el jugador la confirme o cancele — mismo uso que
    /// `BarricadePlacer.IsPlacing` (otros scripts de ataque lo consultan
    /// para no disparar/atacar por arriba de la colocación).</summary>
    public static bool IsPlacing { get; private set; }

    private Spike ghost;
    private SpriteRenderer ghostRenderer;
    private Collider2D ghostCollider;
    private int pendingRefundIfCancelled;
    private bool pendingSpotValid;
    private Tilemap[] obstacleTilemaps;
    private PlayerController playerController;

    /// <summary>Llamado por `Shop.BuySpikeTrap` justo después de cobrar —
    /// "refundIfCancelled" es cuánto devolver si el jugador cancela la
    /// colocación en vez de confirmarla.</summary>
    public void BeginPlacement(int refundIfCancelled)
    {
        if (IsPlacing) return;

        if (playerController == null) playerController = GetComponent<PlayerController>();

        if (spikeTrapPrefab == null)
        {
            // Antes esto no hacía nada, en silencio — el jugador pagaba el
            // costo (eso lo cobra Shop ANTES de llamar acá) y no pasaba
            // absolutamente nada, sin ningún aviso de por qué.
            Debug.LogWarning("SpikeTrapPlacer: falta asignar Spike Trap Prefab.", this);
            return;
        }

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

        pendingRefundIfCancelled = refundIfCancelled;

        ghost = Instantiate(spikeTrapPrefab, transform.position, Quaternion.identity);

        // La trampa que pone el jugador es SUYA: solo lastima enemigos. Que te
        // lastime una trampa que vos mismo colocaste no se lee como dificultad,
        // se lee como un error del juego.
        Spike ghostSpike = ghost.GetComponent<Spike>();
        if (ghostSpike != null) ghostSpike.SetOnlyDamageGoblins();
        ghostRenderer = ghost.GetComponent<SpriteRenderer>();
        ghostCollider = ghost.GetComponent<Collider2D>();

        // Fantasma: sin collider (no debe lastimar a nadie todavía), sin
        // animarse/activarse (el propio Update de Spike queda apagado) y
        // semitransparente hasta confirmar.
        if (ghostCollider != null) ghostCollider.enabled = false;
        ghost.enabled = false;

        IsPlacing = true;
    }

    private void Update()
    {
        if (!IsPlacing || ghost == null) return;

        Vector2 snapped = GetSnappedPositionInFrontOfPlayer();
        MoveGhostTo(snapped);

        pendingSpotValid = IsSpotValid(snapped);
        if (ghostRenderer != null) ghostRenderer.color = pendingSpotValid ? validGhostColor : invalidGhostColor;


        // ====================== LOS BOTONES DEL CELULAR ======================
        //
        // Las MISMAS acciones que las teclas de abajo. La barra las dibuja
        // solo en modo celular, y el que no gira no ofrece girar (ver
        // `PlacementControls`).
        PlacementControls.Offer(ConfirmPlacement, null, CancelPlacement, pendingSpotValid);

        if (PlayerInputLock.Allows && Input.GetKeyDown(confirmKey) && pendingSpotValid)
        {
            ConfirmPlacement();
        }
        else if (PlayerInputLock.Allows && Input.GetKeyDown(cancelKey))
        {
            CancelPlacement();
        }
    }

    /// <summary>Celda de la grilla inmediatamente enfrente de hacia dónde
    /// está mirando el jugador ahora mismo (la misma `FacingDirection` que
    /// ya usa para apuntar/atacar) — SIEMPRE una dirección cardinal (arriba/
    /// abajo/izquierda/derecha, nunca diagonal, mismo criterio que ya usan
    /// GoblinAI/PlayerController para elegir sprite de dirección) y SIEMPRE
    /// exactamente 1 celda de distancia de la celda del jugador, sin importar
    /// en qué punto exacto (no alineado a la grilla) esté parado adentro de
    /// la suya — antes se calculaba "jugador + dirección" y RECIÉN DESPUÉS se
    /// encajaba a la grilla, así que el mismo movimiento (ej. "hacia abajo")
    /// podía terminar en columnas distintas según en qué pedacito de su
    /// propia celda estuviera parado el jugador, lo que se veía como una fila
    /// desalineada.</summary>
    private Vector2 GetSnappedPositionInFrontOfPlayer()
    {
        Vector2 facing = playerController != null ? playerController.FacingDirection : Vector2.zero;
        if (facing == Vector2.zero) facing = Vector2.down;

        Vector2 cardinal = Mathf.Abs(facing.y) >= Mathf.Abs(facing.x)
            ? new Vector2(0f, Mathf.Sign(facing.y))
            : new Vector2(Mathf.Sign(facing.x), 0f);

        Vector2 playerCellCenter = GridPathfinder.SnapToCellCenter(transform.position, obstacleTilemaps);
        return GridPathfinder.SnapToCellCenter(playerCellCenter + cardinal * placementDistance, obstacleTilemaps);
    }

    /// <summary>Caminable Y sin otra trampa activa ya puesta ahí (puesta a
    /// mano, soltada por la habilidad, o comprada antes) — lo primero ya
    /// cubre paredes, huecos, Cofres/Cajas/Estantes y Barricadas
    /// (`GridPathfinder.IsWalkableWorld`); lo segundo hace falta aparte
    /// porque para el PATHFINDING una trampa es "caminable pero cara", no
    /// bloqueada (ver `HazardGrid`) — acá, para COLOCAR una trampa nueva, sí
    /// tiene que bloquear.</summary>
    private bool IsSpotValid(Vector2 point)
    {
        return GridPathfinder.IsWalkableWorld(point, obstacleTilemaps) && !GridPathfinder.IsHazardousWorld(point, obstacleTilemaps);
    }

    private void MoveGhostTo(Vector2 point)
    {
        // Ojo con esto: "point" es un Vector2 — asignarlo directo a
        // transform.position (Vector3) lo convierte con Z=0, PISANDO el Z
        // real con el que se instanció el fantasma (el del Player, un Z
        // normal y visible). Con Z=0 el fantasma queda funcionando bien
        // (sigue la posición, detecta si el lugar es válido) pero
        // renderizado fuera del rango visible de la cámara — invisible,
        // mismo bug que ya pasó con las trampas de "Trampas al Morir" (ver
        // GoblinAI.TryDropDeathTrap). Por eso acá se pisan solo X/Y, nunca Z.
        Vector3 ghostPosition = ghost.transform.position;
        ghostPosition.x = point.x;
        ghostPosition.y = point.y;
        ghost.transform.position = ghostPosition;
    }

    /// <summary>Llamado por `PlayerDeathHandler` cuando el jugador muere
    /// mientras todavía está colocando (fantasma activo, nunca confirmado)
    /// — en vez de dejarlo huérfano para siempre (con `IsPlacing` trabado en
    /// true, lo que bloquearía el ataque para siempre incluso después de
    /// reaparecer), se confirma donde murió — o, si esa celda puntual no es
    /// válida, en la caminable más cercana — tal como se pidió: "donde morí,
    /// o la posición más cerca que se pueda".</summary>
    public void ForceConfirmOnDeath()
    {
        if (!IsPlacing || ghost == null) return;

        Vector2 deathPoint = GridPathfinder.SnapToCellCenter(transform.position, obstacleTilemaps);
        if (!IsSpotValid(deathPoint))
        {
            deathPoint = GridPathfinder.FindNearestWalkable(transform.position, obstacleTilemaps, 6);
        }

        MoveGhostTo(deathPoint);
        ConfirmPlacement();
    }

    private void ConfirmPlacement()
    {
        if (ghostCollider != null) ghostCollider.enabled = true;
        if (ghostRenderer != null) ghostRenderer.color = Color.white;
        ghost.enabled = true;

        ghost.gameObject.AddComponent<DeathTrapLifetime>().Setup(lifetimeRounds);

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
}
