using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Efecto de aparición de un enemigo en una Grieta — a pedido del usuario,
/// que no quería que nacieran "de la nada" parados en el piso. En vez de
/// eso: nace diminuto justo en el centro de la Grieta, sale disparado hacia
/// una dirección al azar (con un arco, como si lo escupiera el portal) y
/// aterriza a su tamaño normal en una celda caminable cercana — mismo
/// espíritu que `FallingTrapSpawn` (deja el collider/comportamiento
/// apagados durante el vuelo, un estallido de partículas al aterrizar) pero
/// con un lanzamiento LATERAL en vez de una caída recta desde arriba.
///
/// Se agrega dinámicamente desde `WaveManager.SpawnOne` justo después de
/// instanciar — ningún Prefab necesita tenerlo puesto a mano, y se destruye
/// solo al terminar.
///
/// Tiene DOS formas de aparecer, que comparten todo menos hacia dónde va el
/// viaje (ver `Setup` y `SetupClimb`): escupido por una Grieta hacia un lado
/// cualquiera, o SUBIENDO derecho por la escalera de un hueco (ver
/// `LadderSpawns`). Lo que las dos comparten es lo que en realidad importa —
/// nacer diminuto, quedarse sin collider ni IA ni vulnerabilidad durante el
/// viaje, crecer hasta el tamaño real y reventar en partículas al llegar — y
/// es justamente lo que no conviene tener duplicado en dos clases parecidas.
/// </summary>
public class EnemySpawnLaunch : MonoBehaviour
{
    [Header("Dirección y distancia del lanzamiento")]
    [SerializeField] private float minLaunchDistance = 0.9f;
    [SerializeField] private float maxLaunchDistance = 1.7f;
    [Tooltip("Anillos de celdas que se prueban alrededor del punto crudo (al azar) para encontrar dónde aterrizar de verdad — mismo criterio que `GridPathfinder.FindNearestWalkable`, así nunca cae en una pared, un hueco, un hueco con Barricada, ni encima de un Cofre/Caja/Estante (todos ya registrados en DynamicObstacles).")]
    [SerializeField] private int landingSearchRadius = 6;

    [Header("Vuelo")]
    [SerializeField] private float flightDuration = 0.38f;
    [Tooltip("Cuánto tarda la variante de ESCALERA (ver SetupClimb). Bastante más que el escupitajo del portal: trepar es un esfuerzo, y a la velocidad del portal la subida se ve como un salto y no como una trepada.")]
    [SerializeField] private float climbFlightDuration = 0.8f;
    [Tooltip("Qué tan alto \"salta\" en el camino — es un offset visual de Y nada más (no cambia a qué celda llega), para que se sienta disparado y no deslizado por el piso.")]
    [SerializeField] private float arcHeight = 0.55f;
    [Tooltip("Tamaño al nacer, como fracción de su tamaño real — 0.15 = empieza a un 15%.")]
    [SerializeField] private float startScaleFraction = 0.15f;
    [Tooltip("Curva de la caída — más alto = acelera más fuerte hacia el final, sensación de gravedad real (mismo truco que FallingTrapSpawn).")]
    [SerializeField] private float gravityExponent = 1.6f;

    [Header("Efecto al aterrizar")]
    [SerializeField] private Color landingBurstColor = new Color(0.65f, 0.35f, 0.95f);
    [SerializeField] private int landingBurstCount = 16;
    [SerializeField] private float landingBurstSize = 0.13f;
    [SerializeField] private float landingBurstLifetime = 0.3f;
    [SerializeField] private float landingBurstSpread = 0.28f;

    private Vector3 startPos;
    private Vector3 landingPos;
    private Vector3 fullScale;
    private float timer;

    private Rigidbody2D rb;
    private Collider2D col;
    private GoblinAI ai;
    private Health health;
    private bool wasInvulnerable;

    /// <summary>Hay que llamarlo apenas se instancia, ANTES de que corra
    /// ningún Update — deja al enemigo diminuto, invulnerable y sin
    /// collider/IA hasta aterrizar.</summary>
    public void Setup(Tilemap[] obstacleTilemaps)
    {
        Vector2 dir = Random.insideUnitCircle;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
        dir.Normalize();

        float distance = Random.Range(minLaunchDistance, maxLaunchDistance);

        Begin(obstacleTilemaps, (Vector2)transform.position + dir * distance);
    }

    /// <summary>La variante ESCALERA: en vez de salir despedido hacia un lado,
    /// el enemigo sube derecho hacia arriba y se para en el piso de encima del
    /// hueco (ver `LadderSpawns`).
    ///
    /// El destino se busca EN +Y Y NADA MÁS, a propósito. La versión de la
    /// Grieta sortea una dirección y después busca la celda caminable más
    /// cercana a ese punto, que puede terminar en cualquier lado; acá eso
    /// arruinaría todo, porque el único motivo por el que la escena se lee como
    /// "está subiendo una escalera" es que el bicho se mueve derecho hacia
    /// arriba mientras crece.
    ///
    /// Y sin arco: un salto parabólico diría "me escupieron", que es lo
    /// contrario de trepar. La subida es pareja y más lenta que el escupitajo
    /// del portal.</summary>
    public void SetupClimb(Tilemap[] obstacleTilemaps, float climbHeight)
    {
        arcHeight = 0f;
        flightDuration = climbFlightDuration;

        Begin(obstacleTilemaps, (Vector2)transform.position + Vector2.up * climbHeight);
    }

    /// <summary>Lo que las dos formas de aparecer tienen en común: apagar todo
    /// lo que pueda interactuar y dejar al enemigo chiquito en el punto de
    /// partida.</summary>
    private void Begin(Tilemap[] obstacleTilemaps, Vector2 rawTarget)
    {
        startPos = transform.position;
        fullScale = transform.localScale;

        landingPos = GridPathfinder.FindNearestWalkable(rawTarget, obstacleTilemaps, landingSearchRadius);
        landingPos.z = startPos.z;

        transform.position = startPos;
        transform.localScale = fullScale * startScaleFraction;

        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        ai = GetComponent<GoblinAI>();
        health = GetComponent<Health>();

        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.simulated = false;
        }

        if (col != null) col.enabled = false;
        if (ai != null) ai.enabled = false;

        if (health != null)
        {
            wasInvulnerable = health.IsInvulnerable;
            health.IsInvulnerable = true;
        }
    }

    private void Update()
    {
        timer += Time.deltaTime;
        float t = Mathf.Clamp01(timer / flightDuration);

        Vector2 flatPos = Vector2.Lerp(startPos, landingPos, t);
        // Parábola (sube y baja) para el arco del salto, aparte de la
        // aceleración tipo gravedad del avance — las dos cosas juntas dan la
        // sensación de "lo escupió el portal" en vez de solo deslizarse.
        float hop = 4f * t * (1f - t);
        transform.position = new Vector3(flatPos.x, flatPos.y + arcHeight * hop, startPos.z);

        float sizeT = Mathf.Pow(t, gravityExponent);
        transform.localScale = Vector3.LerpUnclamped(fullScale * startScaleFraction, fullScale, sizeT);

        if (t >= 1f) Land();
    }

    private void Land()
    {
        transform.position = landingPos;
        transform.localScale = fullScale;

        if (rb != null) rb.simulated = true;
        if (col != null) col.enabled = true;
        if (ai != null) ai.enabled = true;
        if (health != null) health.IsInvulnerable = wasInvulnerable;

        ArrowFx.Burst(landingPos, landingBurstCount, landingBurstColor, landingBurstSize, landingBurstLifetime, landingBurstSpread);

        Destroy(this);
    }
}
