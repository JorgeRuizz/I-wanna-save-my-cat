using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Barricada comprable en la Tienda y colocada a mano por el jugador (ver
/// `BarricadePlacer`) — un obstáculo sólido con vida propia (la misma vida
/// máxima que tenga el jugador en el momento de colocarla, ver `Setup`) que
/// bloquea el paso de los goblins hasta que se rompe.
///
/// El feedback de "me están pegando" (flash de color + número flotante
/// "-N" + shake) reusa `HitFeedback`, igual que el resto de los objetos con
/// vida de este juego — acá solo se agrega la ráfaga de astillas de madera
/// al recibir un golpe, que no es genérica.
///
/// Mientras está entera es un obstáculo para el pathfinding de los goblins,
/// pero registrado en `BarricadeGrid` (NO en `DynamicObstacles` como
/// Cofre/Caja/Estante) — la diferencia es a propósito: el pathfinding puede
/// trazar caminos "como si la barrera no existiera" para que `GoblinAI`
/// decida si le conviene rodearla o romperla (algo que no tiene sentido para
/// un cofre/caja, que nunca se rompen para pasar). Ver
/// `GridPathfinder.FindPath(..., treatBarricadesAsWalkable, out cost)` y
/// `GoblinAI.RecomputePathTowards`.
///
/// Al romperse (`Health.OnDied`): cambia al sprite de escombros, el collider
/// se desactiva del todo (los goblins YA PUEDEN caminar por encima) y se
/// desregistra de `BarricadeGrid`.
/// </summary>
[RequireComponent(typeof(Health))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Targetable))]
public class Barricade : MonoBehaviour, IPathBlocker
{
    /// <summary>Ver `IPathBlocker`. La Barricada ya tenia su `Health`; esto solo
    /// lo expone con el nombre que el contrato pide.</summary>
    public Health BlockerHealth => GetComponent<Health>();

    /// <summary>Ver `IPathBlocker`. Ocupa una sola celda, asi que el punto mas
    /// cercano a cualquiera es siempre el mismo: donde esta.</summary>
    public Vector2 ClosestPoint(Vector2 from) => transform.position;

    [Header("Sprites (opcional — dejalos en None para usar los de relleno generados por código)")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite intactSprite;
    [SerializeField] private Sprite brokenSprite;

    [Tooltip("Tildalo en instancias puestas DIRECTO en la escena (arrastrada a mano, para nivel/pruebas) — sin esto, Setup() nunca corre (solo la llama BarricadePlacer al confirmar una compra) y la Barricada queda sin registrarse: bloquea físicamente por su Collider2D, pero el pathfinding de los goblins no se entera de que existe, así que nunca la atacan, solo quedan chocando contra ella para siempre. Dejalo destildado en el Prefab que uses para BarricadePlacer — el fantasma de vista previa NO debe activarse solo.")]
    [SerializeField] private bool activateOnAwake = false;

    [Header("Astillas de madera al recibir un golpe")]
    [SerializeField] private Color hitParticleColor = new Color(0.55f, 0.38f, 0.2f);
    [SerializeField] private int hitParticleCount = 10;
    [SerializeField] private float hitParticleSize = 0.11f;
    [SerializeField] private float hitParticleLifetime = 0.3f;

    private Health health;
    private Collider2D col;
    private Tilemap pathfindingGrid;
    private bool isRegistered;

    public bool IsBroken { get; private set; }

    /// <summary>False mientras es un "fantasma" de vista previa todavía sin
    /// confirmar (ver `BarricadePlacer`) — o, para una puesta directo en la
    /// escena, mientras `Activate On Awake` esté destildado. `GoblinAI` no
    /// debe considerarla como una Barricada bloqueando nada hasta que esto
    /// sea true.</summary>
    public bool IsPlaced => isRegistered;

    private void Awake()
    {
        health = GetComponent<Health>();
        col = GetComponent<Collider2D>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = intactSprite != null ? intactSprite : GetFallbackIntactSprite();
        }

        health.OnDamaged.AddListener(HandleDamaged);
        health.OnDied.AddListener(HandleBroken);

        // Puesta directo en la escena — no hay ningún BarricadePlacer que
        // vaya a llamar Setup() después, así que se activa sola con la vida
        // que ya tenga puesta su propio Health.
        if (activateOnAwake) Setup(health.MaxHealth);
    }

    private void OnDestroy()
    {
        if (isRegistered) BarricadeGrid.Unregister(transform.position, pathfindingGrid);
    }

    /// <summary>Llamado por `BarricadePlacer` justo al confirmarse la
    /// colocación (no en Awake — mientras es un "fantasma" de vista previa
    /// todavía no debe bloquear nada ni tener vida real puesta).</summary>
    public void Setup(int maxHealth)
    {
        health.SetMaxHealth(Mathf.Max(1, maxHealth));

        GameObject wallsObj = GameObject.Find("Tilemap");
        pathfindingGrid = wallsObj != null ? wallsObj.GetComponent<Tilemap>() : null;

        BarricadeGrid.Register(transform.position, pathfindingGrid, this);
        isRegistered = true;
    }

    private void HandleDamaged(int amount, Vector2 sourcePosition)
    {
        ArrowFx.Burst(transform.position, hitParticleCount, hitParticleColor, hitParticleSize, hitParticleLifetime, 0.22f);
    }

    private void HandleBroken()
    {
        if (IsBroken) return;
        IsBroken = true;

        if (spriteRenderer != null) spriteRenderer.sprite = brokenSprite != null ? brokenSprite : GetFallbackBrokenSprite();
        if (col != null) col.enabled = false;

        if (isRegistered)
        {
            BarricadeGrid.Unregister(transform.position, pathfindingGrid);
            isRegistered = false;
        }
    }

    private static Sprite fallbackIntactSprite;
    private static Sprite fallbackBrokenSprite;

    /// <summary>Barricada de tablones cruzados generada por código — mismo
    /// truco que el resto de los sprites placeholder de este juego, para no
    /// quedar sin arte propio mientras no se le asignen los sprites reales
    /// del tileset (la categoría "Blockage" de
    /// `2 Dungeon Tileset/2 Objects/Tiles/`).</summary>
    private static Sprite GetFallbackIntactSprite()
    {
        if (fallbackIntactSprite == null) fallbackIntactSprite = BuildBarricadeSprite(broken: false);
        return fallbackIntactSprite;
    }

    private static Sprite GetFallbackBrokenSprite()
    {
        if (fallbackBrokenSprite == null) fallbackBrokenSprite = BuildBarricadeSprite(broken: true);
        return fallbackBrokenSprite;
    }

    private static Sprite BuildBarricadeSprite(bool broken)
    {
        const int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        Color plank = new Color(0.55f, 0.38f, 0.2f);
        Color plankDark = new Color(0.35f, 0.23f, 0.12f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Color c;

                if (!broken)
                {
                    // Tablones horizontales cruzados con clavos a la vista,
                    // clásico look de barricada de emergencia.
                    int bandInRow = y % 12;
                    bool isPlankBand = bandInRow < 8;
                    bool isNail = isPlankBand && (bandInRow == 3 || bandInRow == 4) && (x % 9 < 2);
                    c = isNail ? plankDark : (isPlankBand ? plank : new Color(0f, 0f, 0f, 0f));
                }
                else
                {
                    // Tablones rotos y desparramados por el piso, más chicos
                    // y separados entre sí, ya no tapan nada.
                    bool leftChunk = x >= 2 && x < 13 && y >= 4 && y < 12;
                    bool rightChunk = x >= 18 && x < 29 && y >= 16 && y < 22;
                    bool midChunk = x >= 10 && x < 22 && y >= 22 && y < 27;
                    c = (leftChunk || rightChunk || midChunk) ? plankDark : new Color(0f, 0f, 0f, 0f);
                }

                tex.SetPixel(x, y, c);
            }
        }

        tex.filterMode = FilterMode.Point;
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
