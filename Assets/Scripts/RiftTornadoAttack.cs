using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Contraataque de Grieta que lanza una pequeña bandada de
/// tornados. El ataque termina cuando todos se disipan; la Grieta puede
/// destruir este objeto y con él limpiar todos los tornados que lanzó.</summary>
public class RiftTornadoAttack : MonoBehaviour, IRiftAttack
{
    private const int MaximumTornadoes = 5;
    private const int CloudSortingOrder = 23;
    private const int DirectionCandidateCount = 32;
    private const float DirectionSampleStep = 0.18f;
    private const float MinimumDirectionSeparationDegrees = 28f;
    private readonly RiftTornado[] tornadoes = new RiftTornado[MaximumTornadoes];
    private Tilemap[] obstacles;

    public bool IsRunning { get; private set; }

    private SpriteRenderer launchCloudRenderer;
    private float lastAdvance;
    private Transform launchCloud;
    private Vector2 launchPoint;
    private float tension01;
    private float windupRemaining;
    private float cloudFadeRemaining;
    private int tornadoCount;
    private bool released;

    public static RiftTornadoAttack Launch(Vector3 riftPosition, float tension)
    {
        GameObject obj = new GameObject("AtaqueTornadosGrieta");
        obj.transform.position = riftPosition;

        RiftTornadoAttack attack = obj.AddComponent<RiftTornadoAttack>();
        attack.Begin(riftPosition, Mathf.Clamp01(tension));
        return attack;
    }

    private void Begin(Vector2 riftPosition, float tension)
    {
        obstacles = GridPathfinder.SceneObstacles();
        launchPoint = FindWalkableLaunchPoint(riftPosition, obstacles);
        tornadoCount = RollCount(GameDifficulty.Current);
        tension01 = tension;
        windupRemaining = Random.Range(0.8f, 1.25f);
        cloudFadeRemaining = 0.45f;
        IsRunning = true;

        BuildLaunchCloud();
    }

    private static Vector2 FindWalkableLaunchPoint(Vector2 position, Tilemap[] obstacles)
    {
        if (obstacles == null || obstacles.Length == 0 || obstacles[0] == null) return position;
        Tilemap grid = obstacles[0];
        Vector3Int cell = grid.WorldToCell(position);
        Vector2 centered = grid.GetCellCenterWorld(cell);
        if (GridPathfinder.IsWalkableWorld(centered, obstacles)) return centered;
        return GridPathfinder.FindNearestWalkable(position, obstacles, 2);
    }

    private void BuildLaunchCloud()
    {
        GameObject cloudObject = new GameObject("NubeEnojadaInvocaTornados");
        cloudObject.transform.SetParent(transform, false);
        cloudObject.transform.position = launchPoint + Vector2.up * 0.35f;
        launchCloud = cloudObject.transform;

        launchCloudRenderer = cloudObject.AddComponent<SpriteRenderer>();
        launchCloudRenderer.sprite = StormSpriteFactory.MonsterCloud;
        launchCloudRenderer.sortingOrder = CloudSortingOrder;
        launchCloudRenderer.color = new Color(1f, 1f, 1f, 0.15f);
        launchCloud.localScale = Vector3.one * 0.36f;
    }

    private static int RollCount(DifficultyLevel difficulty)
    {
        switch (difficulty)
        {
            case DifficultyLevel.Facil:
                return Random.Range(1, 3); // 1–2
            case DifficultyLevel.Dificil:
                return Random.Range(2, 6); // 2–5; los grupos grandes son más comunes
            default:
                return Random.Range(1, 6); // 1–5
        }
    }

    private static void RollScaleAndIntensity(DifficultyLevel difficulty, float tension,
        out float size, out float intensity)
    {
        float sizeMin;
        float sizeMax;
        float powerMin;
        float powerMax;
        switch (difficulty)
        {
            case DifficultyLevel.Facil:
                sizeMin = 0.78f; sizeMax = 1.05f;
                powerMin = 0.8f; powerMax = 1.08f;
                break;
            case DifficultyLevel.Dificil:
                sizeMin = 1.05f; sizeMax = 1.55f;
                powerMin = 1.12f; powerMax = 1.7f;
                break;
            default:
                sizeMin = 0.9f; sizeMax = 1.3f;
                powerMin = 0.95f; powerMax = 1.38f;
                break;
        }

        float tensionBoost = Mathf.Lerp(1f, 1.22f, tension);
        size = Random.Range(sizeMin, sizeMax) * Mathf.Lerp(1f, 1.12f, tension);
        intensity = Random.Range(powerMin, powerMax) * tensionBoost;
    }

    private void Update()
    {
        if (!IsRunning) return;

        // Mismo motivo que en la Avalancha: detras de la guarda de abajo el
        // ataque se queda sin reloj. Ver `FrozenEffectWatchdog`.
        if (FrozenEffectWatchdog.IsStuck(ref lastAdvance, "La nube de los Tornados"))
        {
            IsRunning = false;
            Destroy(gameObject);
            return;
        }

        if (Time.deltaTime <= 0f) return;

        if (!released)
        {
            UpdateWindup();
            return;
        }

        if (launchCloud != null)
        {
            cloudFadeRemaining -= Time.deltaTime;
            Color color = launchCloudRenderer != null ? launchCloudRenderer.color : Color.clear;
            color.a = Mathf.Clamp01(cloudFadeRemaining / 0.45f);
            if (launchCloudRenderer != null) launchCloudRenderer.color = color;
            if (cloudFadeRemaining <= 0f) Destroy(launchCloud.gameObject);
        }

        for (int i = 0; i < tornadoes.Length; i++)
        {
            if (tornadoes[i] != null && tornadoes[i].IsRunning) return;
        }

        IsRunning = false;
        Destroy(gameObject);
    }

    private void UpdateWindup()
    {
        windupRemaining -= Time.deltaTime;
        float progress = 1f - Mathf.Clamp01(windupRemaining / 1.25f);
        if (launchCloud != null)
        {
            float shake = Mathf.Lerp(0.015f, 0.075f, progress);
            launchCloud.position = launchPoint + Vector2.up * 0.35f
                + Random.insideUnitCircle * shake;
            float scale = Mathf.Lerp(0.36f, 0.62f, progress);
            launchCloud.localScale = Vector3.one * scale;
        }
        if (launchCloudRenderer != null)
        {
            float alpha = Mathf.Lerp(0.15f, 1f, progress);
            launchCloudRenderer.color = new Color(1f, 1f, 1f, alpha);
        }

        if (windupRemaining <= 0f) ReleaseTornadoes();
    }

    private void ReleaseTornadoes()
    {
        released = true;
        Vector2[] selectedDirections = new Vector2[MaximumTornadoes];
        int selectedCount = 0;
        float directionOffset = Random.Range(0f, Mathf.PI * 2f);

        for (int i = 0; i < tornadoCount; i++)
        {
            float size;
            float intensity;
            RollScaleAndIntensity(GameDifficulty.Current, tension01, out size, out intensity);

            // Repartir los rumbos alrededor de la Grieta y comprobar que cada
            // uno tenga piso libre por delante. Antes cada tornado elegía una
            // dirección ciega desde casi el mismo punto; en una Grieta junto a
            // una pared varios chocaban en el primer paso y sus nubes quedaban
            // apiladas en el mismo sitio durante toda la duración del efecto.
            float preferredAngle = directionOffset + (Mathf.PI * 2f * i / Mathf.Max(1, tornadoCount));
            Vector2 direction;
            float clearDistance;
            if (!TryPickClearDirection(launchPoint, size, preferredAngle,
                selectedDirections, selectedCount, out direction, out clearDistance))
            {
                // Si el espacio no permite otro rumbo distinto, omitir ese
                // tornado evita crear otra nube inmóvil encima de las previas.
                continue;
            }

            int tornadoIndex = selectedCount;
            selectedDirections[tornadoIndex] = direction;

            Vector2 start = launchPoint + direction * Mathf.Min(0.16f, clearDistance * 0.12f);
            RiftTornado tornado = RiftTornado.Create(transform, start, direction,
                size, intensity, Random.Range(4.2f, 5.8f) * Mathf.Lerp(1f, 1.12f, tension01),
                Random.Range(0.55f, 0.9f), Random.Range(0.4f, 0.75f) / Mathf.Max(0.8f, intensity),
                Random.Range(4.5f, 6.5f));
            tornadoes[tornadoIndex] = tornado;
            selectedCount++;
        }

        ArrowFx.Burst(launchPoint, 12 + selectedCount * 3,
            new Color(0.9f, 0.97f, 1f), 0.08f, 0.25f, 0.75f);
    }

    private bool TryPickClearDirection(Vector2 start, float size, float preferredAngle,
        Vector2[] selected, int selectedCount, out Vector2 bestDirection, out float bestClearDistance)
    {
        float cellSize = 1f;
        if (obstacles != null && obstacles.Length > 0 && obstacles[0] != null)
        {
            Vector3 dimensions = obstacles[0].cellSize;
            cellSize = Mathf.Max(0.5f, Mathf.Min(Mathf.Abs(dimensions.x), Mathf.Abs(dimensions.y)));
        }

        float probeDistance = Mathf.Max(1.2f, cellSize * 1.35f);
        float minimumClearDistance = Mathf.Max(0.5f, cellSize * 0.38f);
        float minimumDot = Mathf.Cos(MinimumDirectionSeparationDegrees * Mathf.Deg2Rad);
        float bestScore = float.NegativeInfinity;
        bestDirection = Vector2.zero;
        bestClearDistance = 0f;

        for (int i = 0; i < DirectionCandidateCount; i++)
        {
            float angle = preferredAngle + Mathf.PI * 2f * i / DirectionCandidateCount;
            Vector2 candidate = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float clearDistance = MeasureClearDistance(start, candidate, size, probeDistance);
            if (clearDistance < minimumClearDistance) continue;

            bool separated = true;
            for (int j = 0; j < selectedCount; j++)
            {
                if (Vector2.Dot(candidate, selected[j]) > minimumDot)
                {
                    separated = false;
                    break;
                }
            }
            if (!separated) continue;

            // Prefiere el rumbo que le tocó en la distribución circular; si
            // ese apunta a una pared, un rumbo vecino abierto sigue siendo
            // elegible y los siguientes no se amontonan en la misma salida.
            float alignment = Vector2.Dot(candidate,
                new Vector2(Mathf.Cos(preferredAngle), Mathf.Sin(preferredAngle)));
            float score = clearDistance + alignment * cellSize * 0.35f;
            if (score <= bestScore) continue;

            bestScore = score;
            bestDirection = candidate;
            bestClearDistance = clearDistance;
        }

        return bestDirection.sqrMagnitude > 0.5f;
    }

    private float MeasureClearDistance(Vector2 start, Vector2 heading, float size, float maximumDistance)
    {
        Vector2 perpendicular = new Vector2(-heading.y, heading.x) * 0.22f * Mathf.Max(0.65f, size);
        float clearDistance = 0f;

        for (float distance = DirectionSampleStep; distance <= maximumDistance; distance += DirectionSampleStep)
        {
            Vector2 point = start + heading * distance;
            if (!IsClearAtWorld(point, obstacles)
                || !IsClearAtWorld(point + perpendicular, obstacles)
                || !IsClearAtWorld(point - perpendicular, obstacles))
                break;

            clearDistance = distance;
        }

        return clearDistance;
    }

    internal static bool IsClearAtWorld(Vector2 point, Tilemap[] obstacleTilemaps)
    {
        if (obstacleTilemaps != null && obstacleTilemaps.Length > 0 && obstacleTilemaps[0] != null)
        {
            Vector3Int cell = obstacleTilemaps[0].WorldToCell(point);
            if (!obstacleTilemaps[0].cellBounds.Contains(cell)) return false;
        }

        return GridPathfinder.IsWalkableWorld(point, obstacleTilemaps);
    }
}

/// <summary>Un tornado visual con partículas pixel blancas en órbita.
/// Avanza en línea recta y usa la rejilla común para detenerse ante paredes,
/// objetos, huecos y obstáculos dinámicos. Al detenerse, lanza a los seres
/// vivos que permanezcan dentro de su campo durante el tiempo de exposición.</summary>
public class RiftTornado : MonoBehaviour
{
    private const int OrbitParticleCount = 15;
    private const int ColliderBufferSize = 32;
    private const float MaximumTravelDistance = 28f;
    private const int SortingOrder = 22;

    private readonly SpriteRenderer[] orbitParticles = new SpriteRenderer[OrbitParticleCount];
    private readonly Collider2D[] overlapBuffer = new Collider2D[ColliderBufferSize];
    private readonly Transform[] trackedTargets = new Transform[ColliderBufferSize];
    private readonly float[] exposureTimes = new float[ColliderBufferSize];
    private readonly bool[] launchedTargets = new bool[ColliderBufferSize];
    private readonly bool[] seenThisFrame = new bool[ColliderBufferSize];

    private static Sprite pixelSprite;

    private Vector2 direction;
    private float travelSpeed;
    private float sizeScale;
    private float launchIntensity;
    private float effectRadius;
    private float exposureRequired;
    private float stoppedLife;
    private float travelled;
    private float orbitClock;
    private bool stopped;
    private float lastAdvance;
    private SpriteRenderer cloudRenderer;
    private Tilemap[] obstacles;

    public bool IsRunning { get; private set; } = true;

    public static RiftTornado Create(Transform parent, Vector2 position, Vector2 heading,
        float size, float intensity, float speed, float effectRadius, float exposure,
        float lifeAfterStop)
    {
        GameObject obj = new GameObject("TornadoGrieta");
        obj.transform.SetParent(parent, true);
        obj.transform.position = position;

        RiftTornado tornado = obj.AddComponent<RiftTornado>();
        tornado.Configure(heading, size, intensity, speed, effectRadius, exposure, lifeAfterStop);
        return tornado;
    }

    private void Configure(Vector2 heading, float size, float intensity, float speed,
        float radius, float exposure, float lifeAfterStop)
    {
        direction = heading.sqrMagnitude > 0.001f ? heading.normalized : Vector2.right;
        sizeScale = Mathf.Max(0.65f, size);
        launchIntensity = Mathf.Max(0.65f, intensity);
        travelSpeed = Mathf.Max(1f, speed);
        effectRadius = Mathf.Max(0.35f, radius * sizeScale);
        exposureRequired = Mathf.Max(0.18f, exposure);
        stoppedLife = Mathf.Max(1f, lifeAfterStop);
        obstacles = GridPathfinder.SceneObstacles();

        BuildVisuals();
        IsRunning = true;
    }

    private void BuildVisuals()
    {
        GameObject cloudObject = new GameObject("NubeEnojada");
        cloudObject.transform.SetParent(transform, false);
        cloudObject.transform.localPosition = new Vector3(0f, 0.38f * sizeScale, 0f);
        cloudObject.transform.localScale = Vector3.one * (0.46f * sizeScale);
        cloudRenderer = cloudObject.AddComponent<SpriteRenderer>();
        cloudRenderer.sprite = StormSpriteFactory.MonsterCloud;
        cloudRenderer.sortingOrder = SortingOrder;
        cloudRenderer.color = new Color(0.94f, 0.96f, 1f, 0.98f);

        Sprite dotSprite = PixelSprite;
        for (int i = 0; i < OrbitParticleCount; i++)
        {
            GameObject dot = new GameObject("ParticulaOrbital");
            dot.transform.SetParent(transform, false);
            dot.transform.localScale = Vector3.one * (0.12f * sizeScale);

            SpriteRenderer renderer = dot.AddComponent<SpriteRenderer>();
            renderer.sprite = dotSprite;
            renderer.sortingOrder = SortingOrder - 1 + (i / 5);
            float alpha = 0.78f + 0.22f * ((i % 3) / 2f);
            renderer.color = new Color(0.86f, 0.94f, 1f, alpha);
            orbitParticles[i] = renderer;
        }

        UpdateOrbit(0f);
    }

    private static Sprite PixelSprite
    {
        get
        {
            if (pixelSprite != null) return pixelSprite;

            Texture2D texture = new Texture2D(5, 5, TextureFormat.RGBA32, false);
            texture.name = "PixelTornadoBlanco";
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 white = new Color32(255, 255, 255, 255);
            Color32[] pixels = new Color32[25];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;
            pixels[12] = white;
            pixels[7] = white;
            pixels[11] = white;
            pixels[13] = white;
            pixels[17] = white;
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            pixelSprite = Sprite.Create(texture, new Rect(0f, 0f, 5f, 5f),
                new Vector2(0.5f, 0.5f), 5f);
            pixelSprite.name = "ParticulaPixelTornado";
            return pixelSprite;
        }
    }

    private void Update()
    {
        if (!IsRunning) return;

        if (FrozenEffectWatchdog.IsStuck(ref lastAdvance, "Un tornado"))
        {
            IsRunning = false;
            Destroy(gameObject);
            return;
        }

        if (Time.deltaTime <= 0f) return;

        orbitClock += Time.deltaTime;
        if (!stopped) UpdateTravel();
        else UpdateStoppedField();

        UpdateOrbit(orbitClock);
    }

    private void UpdateTravel()
    {
        float step = travelSpeed * Time.deltaTime;
        int samples = Mathf.Max(1, Mathf.CeilToInt(step / 0.18f));
        float sampleStep = step / samples;
        Vector2 perpendicular = new Vector2(-direction.y, direction.x) * 0.22f * sizeScale;

        for (int i = 0; i < samples; i++)
        {
            Vector2 next = (Vector2)transform.position + direction * sampleStep;
            if (!IsClear(next) || !IsClear(next + perpendicular) || !IsClear(next - perpendicular))
            {
                StopAtWall();
                return;
            }

            transform.position = new Vector3(next.x, next.y, 0f);
            travelled += sampleStep;
            if (travelled >= MaximumTravelDistance)
            {
                StopAtWall();
                return;
            }
        }
    }

    private bool IsClear(Vector2 point)
    {
        if (obstacles == null || obstacles.Length == 0 || obstacles[0] == null)
            obstacles = GridPathfinder.SceneObstacles();
        return RiftTornadoAttack.IsClearAtWorld(point, obstacles);
    }

    private void StopAtWall()
    {
        stopped = true;
        if (cloudRenderer != null) cloudRenderer.color = new Color(1f, 1f, 1f, 1f);
        ArrowFx.Burst(transform.position, Mathf.RoundToInt(8f * launchIntensity),
            new Color(0.9f, 0.97f, 1f), 0.08f, 0.28f, 0.7f * sizeScale);
    }

    private void UpdateStoppedField()
    {
        stoppedLife -= Time.deltaTime;
        for (int i = 0; i < trackedTargets.Length; i++) seenThisFrame[i] = false;

        int count = Physics2D.OverlapCircleNonAlloc(transform.position, effectRadius,
            overlapBuffer, ~0);

        for (int i = 0; i < count; i++)
        {
            Collider2D collider = overlapBuffer[i];
            overlapBuffer[i] = null;
            if (collider == null) continue;

            Health health = collider.GetComponentInParent<Health>();
            if (health == null || health.CurrentHealth <= 0 || health.IsInvulnerable
                || RespawnImmunity.IsActiveFor(health)) continue;

            PlayerController player = collider.GetComponentInParent<PlayerController>();
            EnergyCenterEffects center = collider.GetComponentInParent<EnergyCenterEffects>();
            GoblinAI goblin = collider.GetComponentInParent<GoblinAI>();
            if (player == null && center == null && goblin == null) continue;
            if (goblin != null && (goblin.IsVortexCaught || goblin.IsBeingTamed)) continue;

            int slot = FindOrAllocateTarget(health.transform);
            if (slot < 0 || seenThisFrame[slot]) continue;
            seenThisFrame[slot] = true;
            if (launchedTargets[slot]) continue;

            exposureTimes[slot] += Time.deltaTime;
            if (exposureTimes[slot] >= exposureRequired)
            {
                LaunchTarget(health, player, center, goblin);
                launchedTargets[slot] = true;
            }
        }

        for (int i = 0; i < trackedTargets.Length; i++)
        {
            if (trackedTargets[i] == null || seenThisFrame[i]) continue;
            trackedTargets[i] = null;
            exposureTimes[i] = 0f;
            launchedTargets[i] = false;
        }

        if (stoppedLife <= 0f)
        {
            IsRunning = false;
            Destroy(gameObject);
            return;
        }

        float fade = Mathf.Clamp01(stoppedLife / 0.8f);
        if (cloudRenderer != null)
            cloudRenderer.color = new Color(0.94f, 0.96f, 1f, fade);
        for (int i = 0; i < orbitParticles.Length; i++)
        {
            if (orbitParticles[i] == null) continue;
            Color color = orbitParticles[i].color;
            color.a = Mathf.Min(color.a, fade);
            orbitParticles[i].color = color;
        }
    }

    private int FindOrAllocateTarget(Transform target)
    {
        int free = -1;
        for (int i = 0; i < trackedTargets.Length; i++)
        {
            if (trackedTargets[i] == target) return i;
            if (free < 0 && trackedTargets[i] == null) free = i;
        }

        if (free < 0) return -1;
        trackedTargets[free] = target;
        exposureTimes[free] = 0f;
        launchedTargets[free] = false;
        return free;
    }

    private void LaunchTarget(Health health, PlayerController player,
        EnergyCenterEffects center, GoblinAI goblin)
    {
        if (health == null || health.CurrentHealth <= 0 || health.IsInvulnerable
            || RespawnImmunity.IsActiveFor(health)) return;

        float angle = Random.Range(0f, Mathf.PI * 2f);
        Vector2 launchDirection = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        float speed = Random.Range(11f, 16f) * launchIntensity;
        float duration = Random.Range(0.55f, 0.9f) * Mathf.Lerp(1f, 1.18f, launchIntensity - 1f);
        Vector2 velocity = launchDirection * speed;

        if (player != null) player.ApplyKnockback(velocity, duration);
        else if (center != null) center.ApplyKnockback(velocity, duration);
        else if (goblin != null) goblin.ApplyKnockback(velocity, duration);

        ArrowFx.Burst(health.transform.position, Mathf.RoundToInt(5f * launchIntensity),
            new Color(0.9f, 0.97f, 1f), 0.07f, 0.2f, 0.38f * sizeScale);
    }

    private void UpdateOrbit(float elapsed)
    {
        for (int i = 0; i < orbitParticles.Length; i++)
        {
            SpriteRenderer particle = orbitParticles[i];
            if (particle == null) continue;

            int band = i / 5;
            int indexInBand = i % 5;
            float bandPhase = band * 0.73f;
            float angle = elapsed * (3.5f + band * 0.55f) + indexInBand * (Mathf.PI * 2f / 5f) + bandPhase;
            float radius = effectRadius * Mathf.Lerp(0.78f, 0.3f, band / 2f);
            float verticalCenter = (band - 1f) * 0.28f * sizeScale;
            float x = Mathf.Cos(angle) * radius;
            float y = verticalCenter + Mathf.Sin(angle) * radius * 0.28f;
            particle.transform.position = transform.position + new Vector3(x, y, 0f);
        }
    }
}
