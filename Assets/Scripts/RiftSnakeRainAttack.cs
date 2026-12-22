using System.Collections.Generic;
using UnityEngine;

/// <summary>Caída por tandas de serpientes pequeñas sobre casillas caminables.</summary>
internal sealed class RiftSnakeRainAttack : MonoBehaviour, IRiftAttack
{
    private const int SnakeCap = 36;
    private static readonly List<Health> snakes = new List<Health>();
    private static readonly HashSet<Vector3Int> reservedCells = new HashSet<Vector3Int>();

    private sealed class Drop
    {
        public Vector3Int Cell;
        public Vector2 Landing;
        public SpriteRenderer Marker;
        public SpriteRenderer Sprite;
        public float Time;
        public float Duration;
        public float Height;
        public float Drift;
    }

    private readonly List<Drop> drops = new List<Drop>();
    private SpawnPointObjective source;
    private GoblinAI snakePrefab;
    private Transform player;
    private RainOverlay overlay;
    private float radius;
    private float remaining;
    private float nextBatch;
    private int snakesLeft;
    public bool IsRunning { get; private set; }

    internal static RiftSnakeRainAttack Launch(SpawnPointObjective source, float tension)
    {
        if (source == null || LavaTerrain.Walls == null) return null;
        GoblinAI prefab = WaveManager.FindPrefabForType("snake");
        GameObject player = GameObject.FindWithTag("Player");
        if (prefab == null || player == null || !HasRoom()) return null;

        GameObject obj = new GameObject("LluviaDeSerpientes");
        RiftSnakeRainAttack storm = obj.AddComponent<RiftSnakeRainAttack>();
        storm.source = source;
        storm.snakePrefab = prefab;
        storm.player = player.transform;
        storm.radius = Mathf.Min(10f, 6.5f * RiftAttackController.RangeMultiplierAt(source.transform.position));
        int difficulty = (int)GameDifficulty.Current;
        storm.snakesLeft = Random.Range(12, 17) + difficulty * 4 + Mathf.RoundToInt(tension * 3f);
        storm.remaining = 7.5f + difficulty;
        storm.IsRunning = true;
        storm.overlay = RainOverlay.Ensure();
        if (storm.overlay != null) storm.overlay.StartRain(storm);
        AbilityUnlockBanner.Alert(
            GameLanguage.IsEnglish ? "SNAKE RAIN" : "LLUVIA DE SERPIENTES",
            GameLanguage.IsEnglish ? "Watch the ground. Small snakes are falling with the rain."
                : "Mira el suelo. Están cayendo serpientes pequeñas con la lluvia.");
        return storm;
    }

    private void Update()
    {
        if (source == null || !source.IsAlive || player == null)
        {
            Destroy(gameObject);
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        UpdateDrops(dt);
        remaining -= dt;
        nextBatch -= dt;
        if (remaining > 0f && snakesLeft > 0 && nextBatch <= 0f)
        {
            nextBatch = Random.Range(0.62f, 0.82f);
            int count = Mathf.Min(snakesLeft, Random.Range(2, 5));
            for (int i = 0; i < count && HasRoom(); i++)
            {
                if (TryQueueDrop(player.position)) snakesLeft--;
            }
        }

        if (remaining <= 0f && drops.Count == 0)
        {
            IsRunning = false;
            Destroy(gameObject);
        }
    }

    private bool TryQueueDrop(Vector2 center)
    {
        for (int attempt = 0; attempt < 14; attempt++)
        {
            Vector2 candidate = GridRails.CellCenter(center + Random.insideUnitCircle * radius);
            if ((candidate - center).sqrMagnitude < 2.25f || !CanLand(candidate)) continue;
            Vector3Int cell = LavaTerrain.ToCell(candidate);
            if (!reservedCells.Add(cell)) continue;

            SpriteRenderer marker = CreateSprite("AvisoSerpiente", MeteorVisualFactory.Ring,
                candidate, GroundDepth.FlameOrder, 1.15f);
            marker.color = new Color32(175, 225, 126, 195);
            SpriteRenderer snake = CreateSprite("SerpienteEnCaida", SnakeSegmentArt.RainFrame(0),
                candidate, GroundDepth.FloatingRiftOrder + 1, 0.5f);
            snake.enabled = false;
            drops.Add(new Drop
            {
                Cell = cell,
                Landing = candidate,
                Marker = marker,
                Sprite = snake,
                Time = -Random.Range(0.22f, 0.42f),
                Duration = Random.Range(0.36f, 0.55f),
                Height = DropHeight(candidate),
                Drift = Random.Range(-0.85f, 0.85f)
            });
            return true;
        }
        return false;
    }

    private static float DropHeight(Vector2 landing)
    {
        Camera cam = Camera.main;
        if (cam == null) return 12f;
        Vector3 viewport = cam.WorldToViewportPoint(landing);
        Vector3 top = cam.ViewportToWorldPoint(new Vector3(viewport.x, 1.15f, viewport.z));
        float viewHeight = Mathf.Abs(cam.ViewportToWorldPoint(new Vector3(0.5f, 1f, viewport.z)).y
            - cam.ViewportToWorldPoint(new Vector3(0.5f, 0f, viewport.z)).y);
        return Mathf.Max(1f, Mathf.Max(top.y - landing.y, viewHeight));
    }

    private void UpdateDrops(float dt)
    {
        for (int i = drops.Count - 1; i >= 0; i--)
        {
            Drop drop = drops[i];
            drop.Time += dt;
            if (drop.Time < 0f) continue;

            float t = Mathf.Clamp01(drop.Time / drop.Duration);
            if (!drop.Sprite.enabled)
            {
                drop.Height = Mathf.Max(drop.Height, DropHeight(drop.Landing));
                drop.Duration = Mathf.Max(drop.Duration, drop.Height / 12f);
                t = Mathf.Clamp01(drop.Time / drop.Duration);
            }
            drop.Sprite.enabled = true;
            drop.Sprite.transform.position = drop.Landing + new Vector2(drop.Drift, drop.Height) * (1f - t * t);
            drop.Sprite.transform.rotation = Quaternion.Euler(0f, 0f, drop.Drift * 32f * (1f - t));
            drop.Sprite.sprite = SnakeSegmentArt.RainFrame((int)(drop.Time * 12f));
            if (t < 1f) continue;

            if (CanLand(drop.Landing) && ((Vector2)player.position - drop.Landing).sqrMagnitude > 0.16f)
                LandSnake(drop.Landing);

            reservedCells.Remove(drop.Cell);
            Destroy(drop.Marker.gameObject);
            Destroy(drop.Sprite.gameObject);
            drops.RemoveAt(i);
        }
    }

    private void LandSnake(Vector2 position)
    {
        GoblinAI snake = Instantiate(snakePrefab, position, Quaternion.identity);
        snake.ConfigureRainSnake();
        snake.SetSpawnPoint(position);
        snakes.Add(snake.GetComponent<Health>());
        RiftSpawnedEnemyTension.Attach(snake.gameObject, source);
        ArrowFx.Burst(position, 6, new Color(0.56f, 0.8f, 1f, 0.85f), 0.075f, 0.24f, 0.42f);
    }

    private static bool CanLand(Vector2 position)
    {
        return LavaTerrain.IsLandable(position) && !LavaTerrain.IsHole(position) && GridRails.IsCellSafe(position);
    }

    private static bool HasRoom()
    {
        for (int i = snakes.Count - 1; i >= 0; i--)
            if (snakes[i] == null || snakes[i].CurrentHealth <= 0) snakes.RemoveAt(i);

        return snakes.Count + reservedCells.Count < SnakeCap;
    }

    private SpriteRenderer CreateSprite(string label, Sprite sprite, Vector2 position, int order, float scale)
    {
        GameObject obj = new GameObject(label);
        obj.transform.SetParent(transform, false);
        obj.transform.position = position;
        obj.transform.localScale = Vector3.one * scale;
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        return renderer;
    }

    private void OnDestroy()
    {
        if (overlay != null) overlay.StopRain(this);
        foreach (Drop drop in drops) reservedCells.Remove(drop.Cell);
    }
}
