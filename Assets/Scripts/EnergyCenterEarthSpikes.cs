using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Habilidad ÚNICA y por-default del Chakra 1 / Centro 1 (ver
/// `ChakraProgress`) — "Espinas de la Tierra": cada cierto tiempo, sueltan
/// pinchos cerca de los enemigos más próximos al Centro. Reusa el mismo
/// Prefab `Spike` que ya usan las trampas puestas a mano en el nivel y la
/// habilidad "Trampas al Morir" (`GoblinAI.TryDropDeathTrap`) — un pincho de
/// piso que se activa solo cada tantos segundos (sincronizado con la daga
/// del jugador, ver `Spike.cs`) y daña a cualquiera parado encima mientras
/// está activo. No es un efecto de daño inventado acá — es literalmente el
/// mismo objeto, cayendo igual (`FallingTrapSpawn`, con gravedad, encajado a
/// la celda caminable más cercana vía `GridPathfinder.FindNearestWalkable`)
/// pero con una vida corta PROPIA, contada en segundos (no en rondas, a
/// diferencia de "Trampas al Morir") — así los pinchos van desapareciendo
/// rápido y la próxima erupción puede caer en otra zona en vez de ir
/// acumulando pinchos siempre en el mismo lugar. A diferencia de las 6 habilidades
/// de defensa (`EnergyCenterShop`), esta NO se compra ni se desbloquea por
/// cofre — viene SOLA con el Centro, siempre activa, y escala en automático
/// con `ChakraProgress.Chakra1Level` (sube de nivel al superar niveles de
/// juego nuevos, nunca baja — ver esa clase). Techo en nivel 10.
/// </summary>
public class EnergyCenterEarthSpikes : MonoBehaviour
{
    [Header("El pincho — mismo Prefab que las trampas puestas a mano / \"Trampas al Morir\" (GoblinAI.deathTrapPrefabs). Usá la variante \"Only Damage Goblins\" tildada, para que no lastime al jugador.")]
    [SerializeField] private Spike spikePrefab;
    [Tooltip("El Prefab Spike trae guardado un Z roto en su Transform — ni ese ni el Z=0 que pondría por defecto este código sirven para que se vea en cámara (funciona para el daño pero queda invisible). Mismo valor que usan las trampas puestas a mano y las que suelta \"Trampas al Morir\" (GoblinAI.deathTrapSpawnZ).")]
    [SerializeField] private float spikeSpawnZ = -1f;

    [Header("Progresión por nivel 1→10 (ChakraProgress.Chakra1Level, techo en 10). Cada lista debe tener exactamente 10 valores, uno por nivel.")]
    [Tooltip("Pinchos por erupción, nivel 1 a 10.")]
    [SerializeField] private int[] spikeCountByLevel = { 2, 3, 3, 4, 4, 5, 5, 6, 7, 8 };
    [Tooltip("Segundos entre erupciones, nivel 1 a 10.")]
    [SerializeField] private float[] cooldownByLevel = { 5.0f, 4.7f, 4.4f, 4.1f, 3.8f, 3.5f, 3.2f, 2.8f, 2.4f, 2.0f };
    [Tooltip("Radio (desde el Centro) donde puede caer un pincho, nivel 1 a 10.")]
    [SerializeField] private float[] eruptRadiusByLevel = { 4.0f, 4.0f, 4.0f, 4.5f, 4.5f, 4.5f, 5.0f, 5.0f, 5.0f, 5.5f };
    [Tooltip("Escala del pincho (tamaño visual Y de su collider de daño), nivel 1 a 10 — el daño en sí lo pone Spike.cs solo (mismo daño/cadencia que la daga, ver Shop), esto solo agranda el área que cubre cada pincho.")]
    [SerializeField] private float[] spikeScaleByLevel = { 1.00f, 1.00f, 1.05f, 1.10f, 1.10f, 1.15f, 1.20f, 1.25f, 1.30f, 1.40f };
    [Tooltip("Segundos que dura parado cada pincho (desde que aterriza, no cuenta la caída) antes de desaparecer solo, nivel 1 a 10 — corto a propósito para que la próxima erupción pueda ir cayendo en otra zona en vez de ir acumulando pinchos siempre en el mismo lugar.")]
    [SerializeField] private float[] lifetimeSecondsByLevel = { 3.0f, 3.5f, 4.0f, 4.5f, 5.0f, 5.5f, 6.0f, 6.5f, 7.0f, 8.0f };

    [Header("Anticipación del movimiento del enemigo")]
    [Tooltip("Cuántas celdas por delante del enemigo se apunta el pincho, en la dirección en la que se está moviendo. 1 = el recuadro de adelante.")]
    [SerializeField] private float leadCells = 1f;
    [Tooltip("Por debajo de esta velocidad se considera que el enemigo está quieto y el pincho le cae encima, sin anticipar nada.")]
    [SerializeField] private float minLeadSpeed = 0.25f;

    [Header("Caída (mismo efecto que usan los goblins al soltar una trampa al morir — ver FallingTrapSpawn)")]
    [SerializeField] private float spikeFallHeight = 3f;
    [SerializeField] private float spikeFallDuration = 0.4f;
    [SerializeField] private Color landingDustColor = new Color(0.45f, 0.3f, 0.18f);

    private Health health;
    private float cooldownTimer;

    // Estático (mismo criterio que el resto de las habilidades del Centro,
    // ver pedido de optimización) — evita reservar un array nuevo cada vez.
    private static readonly Collider2D[] overlapBuffer = new Collider2D[32];

    private Tilemap wallsTilemap;
    private Tilemap objectsTilemap;
    private Tilemap holesTilemap;
    private Tilemap[] obstacleTilemaps;

    private void Awake()
    {
        health = GetComponent<Health>();

        if (wallsTilemap == null)
        {
            GameObject wallsObj = GameObject.Find("Tilemap");
            if (wallsObj != null) wallsTilemap = wallsObj.GetComponent<Tilemap>();
        }
        if (objectsTilemap == null)
        {
            GameObject objectsObj = GameObject.Find("Objects");
            if (objectsObj != null) objectsTilemap = objectsObj.GetComponent<Tilemap>();
        }
        if (holesTilemap == null)
        {
            GameObject holesObj = GameObject.Find("Tilemap - Holes");
            if (holesObj != null) holesTilemap = holesObj.GetComponent<Tilemap>();
        }

        obstacleTilemaps = new[] { wallsTilemap, objectsTilemap, holesTilemap };
    }

    private void Update()
    {
        // El piso esta limpio: no hay a quien pegarle (ver `PeacefulMode`).
        if (PeacefulMode.Active) return;

        if (health != null && health.CurrentHealth <= 0) return;
        if (spikePrefab == null) return;

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer > 0f) return;

        cooldownTimer = GetEffectiveCooldown();
        TriggerEruption();
    }

    private int LevelIndex()
    {
        return Mathf.Clamp(ChakraProgress.Chakra1Level, 1, ChakraProgress.MaxLevel) - 1;
    }

    private float GetFromLevel(float[] values, float fallback)
    {
        if (values == null || values.Length == 0) return fallback;
        return values[Mathf.Clamp(LevelIndex(), 0, values.Length - 1)];
    }

    private int GetFromLevel(int[] values, int fallback)
    {
        if (values == null || values.Length == 0) return fallback;
        return values[Mathf.Clamp(LevelIndex(), 0, values.Length - 1)];
    }

    private float GetEffectiveCooldown() => GetFromLevel(cooldownByLevel, 5f);
    private int GetEffectiveSpikeCount() => GetFromLevel(spikeCountByLevel, 2);
    private float GetEffectiveRadius() => GetFromLevel(eruptRadiusByLevel, 4f);
    private float GetEffectiveScale() => GetFromLevel(spikeScaleByLevel, 1f);
    private float GetEffectiveLifetimeSeconds() => GetFromLevel(lifetimeSecondsByLevel, 3f);

    private void TriggerEruption()
    {
        List<Vector2> rawTargets = PickTargetPositions(GetEffectiveSpikeCount());

        // Se junta UNA vez por erupción, no por pincho/candidata — es la
        // misma lista para los "count" pinchos de esta tanda.
        List<Bounds> lootBounds = CollectNearbyLootBounds();

        foreach (Vector2 raw in rawTargets)
        {
            Vector2 landingSpot = GridPathfinder.FindNearestWalkable(raw, obstacleTilemaps, 6);
            landingSpot = AvoidLootBounds(landingSpot, lootBounds);
            SpawnFallingSpike(landingSpot);
        }
    }

    /// <summary>Los Cofres/Cajas/Estantes (`LootDropperBase`) se registran en
    /// `DynamicObstacles` sobre UNA sola celda (la de su propio pivot) — y
    /// esa celda es la que `GridPathfinder` evita. El problema es que el
    /// Cofre en particular (ver `ProceduralLevelGenerator.MoveToCellBase`)
    /// tiene el sprite más alto que una celda y el pivot corrido hacia
    /// arriba para que la BASE calce con el piso, así que visualmente ocupa
    /// TAMBIÉN la celda de arriba — una celda que para el pathfinding sigue
    /// siendo "libre" (nunca bloqueó el paso de nadie ahí, por eso esto
    /// nunca afectó a los goblins) pero que un pincho cayendo ahí se ve
    /// metido adentro del mueble.
    ///
    /// Por eso esto NO usa el collider (que es más chico que el sprite — a
    /// propósito, para que se pueda caminar pegado al frente) ni la grilla
    /// de `DynamicObstacles`: se mide el `SpriteRenderer.bounds` de verdad,
    /// que es lo único que refleja el alto real del dibujo.</summary>
    private List<Bounds> CollectNearbyLootBounds()
    {
        List<Bounds> result = new List<Bounds>();
        float checkRadius = GetEffectiveRadius() + 2f;
        float sqrRadius = checkRadius * checkRadius;

        foreach (LootDropperBase loot in FindObjectsOfType<LootDropperBase>())
        {
            if (loot == null) continue;
            if (((Vector2)loot.transform.position - (Vector2)transform.position).sqrMagnitude > sqrRadius) continue;

            SpriteRenderer lootRenderer = loot.GetComponentInChildren<SpriteRenderer>();
            if (lootRenderer != null) result.Add(lootRenderer.bounds);
        }

        // ====================== Y LOS LIBROS DE MINIJUEGO, SOBRE TODO ======================
        //
        // Un pincho encima de un libro es peor que uno encima de un mueble:
        // el libro HAY QUE IR A BUSCARLO, y el jugador tiene que acercarse
        // con el Centro para abrirlo. Un pincho plantado ahi convierte un
        // objetivo obligatorio en una trampa — y el pincho dura segundos,
        // asi que la unica salida es esperar mirando.
        //
        // No son `LootDropperBase` (son `MonoBehaviour` sueltos, ver
        // `KnowledgeBookPickup`), por eso el barrido de arriba no los veia.
        foreach (KnowledgeBookPickup book in FindObjectsOfType<KnowledgeBookPickup>())
        {
            if (book == null) continue;
            if (((Vector2)book.transform.position - (Vector2)transform.position).sqrMagnitude > sqrRadius) continue;

            SpriteRenderer bookRenderer = book.GetComponentInChildren<SpriteRenderer>();
            if (bookRenderer == null) continue;

            // Un poco mas grande que el dibujo: el pincho tiene cuerpo, y uno
            // pegado al borde del libro tambien estorba para acercarse.
            Bounds padded = bookRenderer.bounds;
            padded.Expand(0.6f);
            result.Add(padded);
        }

        return result;
    }

    /// <summary>Si "spot" cae adentro del sprite de algún mueble, busca en
    /// anillos cada vez más grandes (mismo criterio que
    /// `GridPathfinder.FindNearestWalkable`) la celda caminable más cercana
    /// que esté despejada de verdad. Si no encuentra ninguna dentro del
    /// radio, se queda con "spot" tal cual — ya es caminable, aunque quede
    /// pegado a un mueble, mejor eso que no soltar el pincho.</summary>
    private Vector2 AvoidLootBounds(Vector2 spot, List<Bounds> lootBounds)
    {
        if (lootBounds.Count == 0 || !IsInsideAny(spot, lootBounds)) return spot;

        for (int radius = 1; radius <= 6; radius++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != radius) continue;

                    Vector2 candidate = spot + new Vector2(dx, dy);
                    if (!GridPathfinder.IsWalkableWorld(candidate, obstacleTilemaps)) continue;
                    if (IsInsideAny(candidate, lootBounds)) continue;

                    return candidate;
                }
            }
        }

        return spot;
    }

    private static bool IsInsideAny(Vector2 point, List<Bounds> boundsList)
    {
        for (int i = 0; i < boundsList.Count; i++)
        {
            Bounds b = boundsList[i];
            if (point.x >= b.min.x && point.x <= b.max.x && point.y >= b.min.y && point.y <= b.max.y) return true;
        }

        return false;
    }

    /// <summary>Prioriza soltar el pincho bajo los goblins más cercanos al
    /// Centro — si hay menos enemigos que pinchos a tirar, completa con
    /// puntos al azar dentro del radio (nunca se queda sin hacer nada). Estos
    /// son puntos CRUDOS todavía — recién se encajan a una celda caminable
    /// en `TriggerEruption`.</summary>
    private List<Vector2> PickTargetPositions(int count)
    {
        float radius = GetEffectiveRadius();
        List<Vector2> positions = new List<Vector2>();
        List<Health> targets = new List<Health>();

        int hitCount = Physics2D.OverlapCircleNonAlloc(transform.position, radius, overlapBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            // EnemyTargeting también reconoce a las Grietas (ver ese
            // archivo) — PredictLandingSpot ya sabe tratarlas bien: sin
            // Rigidbody2D (una Grieta no tiene, no se mueve) cae directo a
            // "return current", el mismo criterio que ya usaba para un
            // goblin prácticamente quieto.
            Health health = EnemyTargeting.GetHealth(overlapBuffer[i]);
            if (health == null || targets.Contains(health)) continue;

            targets.Add(health);
        }

        targets.Sort((a, b) =>
        {
            float distA = ((Vector2)a.transform.position - (Vector2)transform.position).sqrMagnitude;
            float distB = ((Vector2)b.transform.position - (Vector2)transform.position).sqrMagnitude;
            return distA.CompareTo(distB);
        });

        for (int i = 0; i < count && i < targets.Count; i++)
        {
            positions.Add(PredictLandingSpot(targets[i]));
        }

        while (positions.Count < count)
        {
            positions.Add((Vector2)transform.position + Random.insideUnitCircle * radius);
        }

        return positions;
    }

    /// <summary>Tira el pincho ADELANTE del goblin, no encima: se mira hacia
    /// dónde va y se apunta una celda en esa dirección, así cuando el pincho
    /// termina de caer el goblin le está llegando justo encima en vez de
    /// haberse corrido ya de donde estaba.
    ///
    /// Si esa celda de adelante no sirve (pared, hueco, o ya hay otra trampa
    /// ahí) se vuelve a la posición actual, que es el comportamiento de
    /// antes — mejor tirarlo donde está que desperdiciarlo contra un muro.
    /// También se vuelve a la actual si el goblin está prácticamente quieto:
    /// ahí no hay movimiento que anticipar y adivinar una dirección sería
    /// peor que no hacer nada.</summary>
    private Vector2 PredictLandingSpot(Health target)
    {
        Vector2 current = target.transform.position;

        Rigidbody2D body = target.GetComponent<Rigidbody2D>();
        if (body == null) return current;

        Vector2 velocity = body.velocity;
        if (velocity.sqrMagnitude < minLeadSpeed * minLeadSpeed) return current;

        Vector2 ahead = current + velocity.normalized * leadCells;

        if (!GridPathfinder.IsWalkableWorld(ahead, obstacleTilemaps)) return current;
        if (GridPathfinder.IsHazardousWorld(ahead, obstacleTilemaps)) return current;

        return ahead;
    }

    /// <summary>Instancia el Spike de verdad en la posición final (ya
    /// encajada a la celda) y le agrega `FallingTrapSpawn` (sube arriba y
    /// cae con gravedad hasta ahí — apaga el Collider2D y el propio `Spike`
    /// mientras cae, los reactiva solo al aterrizar). El daño, la cadencia de
    /// activación y el crítico quedan 100% a cargo de `Spike.cs` — ni se
    /// tocan ni se duplican acá. A diferencia de "Trampas al Morir" (que dura
    /// rondas completas, ver `DeathTrapLifetime`), este se autodestruye solo
    /// a los pocos segundos — el tiempo en el aire (`spikeFallDuration`) más
    /// lo que dure parado según el nivel (`GetEffectiveLifetimeSeconds`).</summary>
    private void SpawnFallingSpike(Vector2 landingSpot)
    {
        Spike spike = Instantiate(spikePrefab, landingSpot, Quaternion.identity);

        // Los pinchos del Centro son del lado del jugador: no pueden lastimarlo.
        spike.SetOnlyDamageGoblins();
        GameObject go = spike.gameObject;

        Vector3 pos = go.transform.position;
        pos.z = spikeSpawnZ;
        go.transform.position = pos;

        go.transform.localScale *= GetEffectiveScale();

        FallingTrapSpawn fall = go.AddComponent<FallingTrapSpawn>();
        fall.Setup(spikeFallHeight, spikeFallDuration, landingDustColor);

        Destroy(go, spikeFallDuration + GetEffectiveLifetimeSeconds());
    }
}
