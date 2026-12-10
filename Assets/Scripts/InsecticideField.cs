using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Un campo de insecticida por piso. Parte de 3x3 y crece una corona
/// por cada ampliación de 10 monedas. La batería se consume a 1% cada 30 s.</summary>
[DisallowMultipleComponent]
public class InsecticideField : MonoBehaviour
{
    public const int MaxLevel = 8;
    public const int PurchaseCost = 30;
    public const int ExpansionCost = 10;
    public const int InitialCapacityPercent = 30;
    private const float SecondsPerChargePercent = 30f;
    private const float ScanInterval = 0.2f;
    private const int SortingOrder = 1;
    private static InsecticideField active;
    private static readonly Collider2D[] overlapBuffer = new Collider2D[96];

    private Tilemap grid;
    private readonly List<SpriteRenderer> cloudTiles = new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> stars = new List<SpriteRenderer>();
    private readonly List<float> starPhases = new List<float>();
    private readonly HashSet<Vector2Int> activeCloudCells = new HashSet<Vector2Int>();
    private readonly Dictionary<Health, float> poisonTimers = new Dictionary<Health, float>();
    private readonly List<Health> insideScratch = new List<Health>();
    private readonly List<Health> removeScratch = new List<Health>();
    private float scanTimer;
    private float starTime;
    private int visualLevel;
    private bool panelPromptBuilt;
    private TextMesh panelPrompt;
    private Transform player;
    private bool chargeVisualsEnabled;

    public int Level => Mathf.Clamp(PlayerProgress.InsecticideLevel, 1, MaxLevel);
    public int RadiusCells => Level;
    public int CapacityPercent => CapacityForLevel(Level);
    public float ChargePercent => Mathf.Clamp(PlayerProgress.InsecticideChargePercent, 0f, CapacityPercent);
    public bool HasCharge => ChargePercent > 0f;
    public bool IsExpanding => expanding;
    public static InsecticideField Active => active;
    public static bool IsPlacedForFloor(int seed) => active != null
        && PlayerProgress.InsecticidePlaced && PlayerProgress.InsecticideFloorSeed == seed;

    public static void EnsureForFloor(int seed)
    {
        if (active != null && PlayerProgress.InsecticideFloorSeed == seed) return;
        if (active != null) Destroy(active.gameObject);
        active = null;

        if (!PlayerProgress.InsecticidePlaced) return;
        if (PlayerProgress.InsecticideFloorSeed != seed)
        {
            PlayerProgress.InsecticidePlaced = false;
            PlayerProgress.InsecticideLevel = 0;
            PlayerProgress.InsecticideChargePercent = 0f;
            PlayerProgress.InsecticideSecondsUntilDrain = 0f;
            PlayerProgress.InsecticideBatteryInitialized = false;
            return;
        }

        GameObject root = new GameObject("CampoInsecticida");
        root.transform.position = new Vector3(PlayerProgress.InsecticideWorldX,
            PlayerProgress.InsecticideWorldY, 0f);
        active = root.AddComponent<InsecticideField>();
        active.Initialize(seed, false);
    }

    public static InsecticideField Place(Vector2 position, int seed, float depth)
    {
        if (active != null) return null;
        GameObject root = new GameObject("CampoInsecticida");
        root.transform.position = new Vector3(position.x, position.y, depth);
        InsecticideField field = root.AddComponent<InsecticideField>();
        active = field;
        field.Initialize(seed, true);
        return field;
    }

    private void Awake()
    {
        if (active == null) active = this;
        grid = FindGrid();
        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject != null) player = playerObject.transform;
    }

    private void Initialize(int seed, bool fresh)
    {
        grid = FindGrid();
        if (grid != null)
        {
            Vector2 snapped = GridPathfinder.SnapToCellCenter(transform.position, GridPathfinder.SceneObstacles());
            transform.position = new Vector3(snapped.x, snapped.y, transform.position.z);
        }

        if (fresh)
        {
            PlayerProgress.InsecticidePlaced = true;
            PlayerProgress.InsecticideFloorSeed = seed;
            PlayerProgress.InsecticideWorldX = transform.position.x;
            PlayerProgress.InsecticideWorldY = transform.position.y;
            PlayerProgress.InsecticideLevel = 1;
            PlayerProgress.InsecticideChargePercent = InitialCapacityPercent;
            PlayerProgress.InsecticideSecondsUntilDrain = SecondsPerChargePercent;
            PlayerProgress.InsecticideBatteryInitialized = true;
        }
        else if (!PlayerProgress.InsecticideBatteryInitialized)
        {
            // Migración de partidas guardadas anteriores: el campo ya
            // existente arranca con su capacidad disponible una sola vez.
            PlayerProgress.InsecticideChargePercent = CapacityForLevel(Level);
            PlayerProgress.InsecticideSecondsUntilDrain = SecondsPerChargePercent;
            PlayerProgress.InsecticideBatteryInitialized = true;
        }

        PlayerProgress.InsecticideChargePercent = Mathf.Clamp(
            PlayerProgress.InsecticideChargePercent, 0f, CapacityForLevel(Level));
        if (PlayerProgress.InsecticideSecondsUntilDrain <= 0f
            || PlayerProgress.InsecticideSecondsUntilDrain > SecondsPerChargePercent)
            PlayerProgress.InsecticideSecondsUntilDrain = SecondsPerChargePercent;
        BuildDevice();
        BuildCloudTiles(Level);
        BuildStars();
        RefreshChargeVisuals();
    }

    private static int CapacityForLevel(int level)
    {
        return Mathf.Clamp(20 + Mathf.Clamp(level, 1, MaxLevel) * 10, InitialCapacityPercent, 100);
    }

    /// <summary>Tiempo máximo de exposición continua de un escarabajo hostil.
    /// La escala de dificultad conserva el mismo límite superior de 2 s.</summary>
    public static float RollScarabPoisonSurvivalSeconds()
    {
        return Mathf.Min(2f, RandomizedPoisonTime(ProceduralEnemyKind.Scarab));
    }

    private static Tilemap FindGrid()
    {
        GameObject obj = GameObject.Find("Tilemap");
        return obj != null ? obj.GetComponent<Tilemap>() : null;
    }

    private void BuildDevice()
    {
        SpriteRenderer renderer = gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = InsecticideSpriteFactory.Device;
        renderer.sortingOrder = SortingOrder + 1;
        renderer.color = new Color(0.68f, 0.9f, 1f, 0.95f);

        CircleCollider2D interact = gameObject.AddComponent<CircleCollider2D>();
        interact.isTrigger = true;
        interact.radius = 0.35f;
        BuildPrompt();
    }

    private void BuildPrompt()
    {
        if (panelPromptBuilt) return;
        panelPromptBuilt = true;
        GameObject label = new GameObject("AvisoPanelInsecticida");
        label.transform.SetParent(transform, false);
        label.transform.localPosition = new Vector3(0f, 0.72f, 0f);
        panelPrompt = label.AddComponent<TextMesh>();
        panelPrompt.font = UiFont.Pixel;
        panelPrompt.fontSize = 42;
        panelPrompt.characterSize = 0.055f;
        panelPrompt.anchor = TextAnchor.MiddleCenter;
        panelPrompt.alignment = TextAlignment.Center;
        panelPrompt.color = new Color(0.62f, 0.9f, 1f);
        panelPrompt.text = "PANEL (F)";
        MeshRenderer mesh = label.GetComponent<MeshRenderer>();
        if (mesh != null)
        {
            mesh.sortingOrder = 8;
            if (panelPrompt.font != null) mesh.material = panelPrompt.font.material;
        }
        label.SetActive(false);
    }

    private void BuildCloudTiles(int level)
    {
        if (grid == null) return;
        Vector3Int center = grid.WorldToCell(transform.position);
        int ring = Mathf.Clamp(level, 1, MaxLevel);
        for (int x = -ring; x <= ring; x++)
        for (int y = -ring; y <= ring; y++)
        {
            AddCloudTile(center.x + x, center.y + y);
        }
        visualLevel = level;
    }

    private void AddCloudTile(int cellX, int cellY)
    {
        Vector2Int cell = new Vector2Int(cellX, cellY);
        if (!activeCloudCells.Add(cell)) return;
        Vector3 world = grid.GetCellCenterWorld(new Vector3Int(cellX, cellY, 0));
        Vector3 cellSize = grid.cellSize;
        GameObject tile = new GameObject("HumoAzul");
        tile.transform.SetParent(transform, true);
        tile.transform.position = new Vector3(world.x, world.y, transform.position.z + 0.05f);
        tile.transform.localScale = new Vector3(cellSize.x * 1.14f, cellSize.y * 1.14f, 1f);
        SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
        sr.sprite = InsecticideSpriteFactory.Cloud;
        sr.sortingOrder = SortingOrder;
        sr.color = new Color(0.42f, 0.76f, 1f, 0.66f);
        sr.enabled = HasCharge;
        cloudTiles.Add(sr);
    }

    private void BuildStars()
    {
        if (grid == null) return;
        Vector3 size = grid.cellSize;
        for (int i = 0; i < stars.Count; i++)
            if (stars[i] != null) Destroy(stars[i].gameObject);
        stars.Clear();
        starPhases.Clear();

        int count = 8 + Level * 5;
        float radius = Mathf.Max(0.75f, Level - 0.3f);
        for (int i = 0; i < count; i++)
        {
            GameObject star = new GameObject("ChispaInsecticida");
            star.transform.SetParent(transform, false);
            star.transform.localPosition = new Vector3(
                Random.Range(-radius, radius) * size.x,
                Random.Range(-radius, radius) * size.y, -0.08f);
            float scale = Random.Range(0.08f, 0.17f);
            star.transform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer sr = star.AddComponent<SpriteRenderer>();
            sr.sprite = InsecticideSpriteFactory.Sparkle;
            sr.sortingOrder = SortingOrder + 2;
            sr.enabled = HasCharge;
            stars.Add(sr);
            starPhases.Add(Random.value * Mathf.PI * 2f);
        }
    }

    private void Update()
    {
        if (grid == null)
        {
            grid = FindGrid();
            if (grid != null && activeCloudCells.Count == 0)
            {
                BuildCloudTiles(Level);
                BuildStars();
            }
        }
        DrainBattery();
        AnimateStars();
        RefreshChargeVisuals();
        UpdatePanelPrompt();
        scanTimer -= Time.deltaTime;
        if (scanTimer <= 0f)
        {
            scanTimer = ScanInterval;
            TickConvertedAllies();
        }
    }

    private void DrainBattery()
    {
        float charge = ChargePercent;
        if (charge <= 0f)
        {
            PlayerProgress.InsecticideSecondsUntilDrain = SecondsPerChargePercent;
            return;
        }

        if (Time.deltaTime <= 0f) return;
        float timer = PlayerProgress.InsecticideSecondsUntilDrain - Time.deltaTime;
        bool chargeChanged = false;
        while (timer <= 0f && charge > 0f)
        {
            charge = Mathf.Max(0f, charge - 1f);
            timer += SecondsPerChargePercent;
            chargeChanged = true;
        }

        PlayerProgress.InsecticideChargePercent = charge;
        PlayerProgress.InsecticideSecondsUntilDrain = charge > 0f
            ? timer : SecondsPerChargePercent;
        if (!chargeChanged) return;

        SaveSlots.AutoSave();
    }

    private void RefreshChargeVisuals()
    {
        bool enabled = HasCharge;
        if (chargeVisualsEnabled == enabled) return;
        chargeVisualsEnabled = enabled;
        for (int i = 0; i < cloudTiles.Count; i++)
            if (cloudTiles[i] != null) cloudTiles[i].enabled = enabled;
        for (int i = 0; i < stars.Count; i++)
            if (stars[i] != null) stars[i].enabled = enabled;
    }

    private void AnimateStars()
    {
        starTime += Time.deltaTime;
        for (int i = 0; i < stars.Count; i++)
        {
            if (stars[i] == null) continue;
            float pulse = 0.25f + 0.75f * (0.5f + 0.5f * Mathf.Sin(starTime * 4.5f + starPhases[i]));
            Color c = Color.white;
            c.a = pulse;
            stars[i].color = c;
        }
    }

    private void UpdatePanelPrompt()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }
        bool near = player != null && Vector2.Distance(player.position, transform.position) <= 1.45f
            && PlayerInputLock.Allows && Time.timeScale > 0f
            && !FullScreenPanels.AnyOpen && !FullScreenPanels.ContentWindowOpen;
        if (panelPrompt != null) panelPrompt.gameObject.SetActive(near && !InsecticidePanelUI.IsOpen);
        if (!near || SaveSlotPanel.IsNamingRun) return;
        if (Input.GetKeyDown(KeyCode.F)) InsecticidePanelUI.Open(this);
    }

    public bool TryBuyExpansion()
    {
        if (expanding || Level >= MaxLevel || Currency.Amount < ExpansionCost
            || !Currency.TrySpend(ExpansionCost)) return false;

        int nextLevel = Mathf.Min(MaxLevel, Level + 1);
        PlayerProgress.InsecticideLevel = nextLevel;
        PlayerProgress.InsecticideChargePercent = Mathf.Min(
            CapacityForLevel(nextLevel), ChargePercent + 10f);
        expansion = StartCoroutine(ExpandOneRing(nextLevel));
        SaveSlots.AutoSave();
        ArrowFx.Burst(transform.position, 12, new Color(0.36f, 0.75f, 1f), 0.08f, 0.28f, 0.35f);
        return true;
    }

    private Coroutine expansion;
    private bool expanding;

    private System.Collections.IEnumerator ExpandOneRing(int newLevel)
    {
        expanding = true;
        Vector3Int center = grid.WorldToCell(transform.position);
        int ring = newLevel;
        for (int x = -ring; x <= ring; x++)
        for (int y = -ring; y <= ring; y++)
        {
            if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) != ring) continue;
            AddCloudTile(center.x + x, center.y + y);
            yield return new WaitForSeconds(0.045f);
        }
        visualLevel = newLevel;
        BuildStars();
        expanding = false;
        expansion = null;
    }

    public static bool IsInCloud(Vector2 world)
    {
        return active != null && active.HasCharge && active.Contains(world);
    }

    public static bool SegmentCrossesCloud(Vector2 from, Vector2 to)
    {
        if (active == null || !active.HasCharge || active.grid == null) return false;
        float step = Mathf.Max(0.08f, Mathf.Min(active.grid.cellSize.x, active.grid.cellSize.y) * 0.22f);
        int samples = Mathf.CeilToInt(Vector2.Distance(from, to) / step);
        for (int i = 1; i <= samples; i++)
        {
            Vector2 sample = Vector2.Lerp(from, to, i / (float)samples);
            if (active.Contains(sample)) return true;
        }
        return false;
    }

    /// <summary>Predicado solo para el path del escarabajo hostil; el campo no
    /// se registra como obstáculo global y no desvía enemigos ni al jugador.</summary>
    public static bool BlocksHostileScarabPath(Vector2 world) => IsInCloud(world);

    private bool Contains(Vector2 world)
    {
        if (grid == null || Level <= 0) return false;
        Vector3Int center = grid.WorldToCell(transform.position);
        Vector3Int cell = grid.WorldToCell(world);
        return activeCloudCells.Contains(new Vector2Int(cell.x, cell.y));
    }

    private void TickConvertedAllies()
    {
        if (!HasCharge)
        {
            poisonTimers.Clear();
            return;
        }

        int count = Physics2D.OverlapBoxNonAlloc(transform.position,
            FieldSize(), 0f, overlapBuffer);
        insideScratch.Clear();
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = overlapBuffer[i];
            if (hit == null) continue;

            RiftScarab scarab = hit.GetComponentInParent<RiftScarab>();
            GoblinAI ai = scarab == null ? hit.GetComponentInParent<GoblinAI>() : null;
            ProceduralEnemyKind enemyKind;
            Health hp;
            if (scarab != null)
            {
                if (!scarab.IsHostile) continue;
                enemyKind = ProceduralEnemyKind.Scarab;
                hp = scarab.GetComponent<Health>();
            }
            else
            {
                if (ai == null || !ai.IsConvertedAlly) continue;
                ProceduralSpriteAnimator kind = ai.GetComponent<ProceduralSpriteAnimator>();
                if (kind == null || !IsPoisonVictim(kind.Kind)) continue;
                enemyKind = kind.Kind;
                hp = ai.GetComponent<Health>();
            }

            if (hp == null || hp.CurrentHealth <= 0 || !Contains(hp.transform.position)) continue;
            if (insideScratch.Contains(hp)) continue;
            insideScratch.Add(hp);

            if (!poisonTimers.TryGetValue(hp, out float timer))
                timer = enemyKind == ProceduralEnemyKind.Scarab
                    ? RollScarabPoisonSurvivalSeconds()
                    : RandomizedPoisonTime(enemyKind);
            timer -= ScanInterval;
            if (timer <= 0f)
            {
                hp.TakeDamage(Mathf.Max(1, hp.CurrentHealth), transform.position,
                    "Humo insecticida", InsecticideSpriteFactory.Device);
                poisonTimers.Remove(hp);
                ArrowFx.Burst(hp.transform.position, 8, new Color(0.38f, 0.82f, 1f), 0.08f, 0.24f, 0.3f);
            }
            else poisonTimers[hp] = timer;
        }

        removeScratch.Clear();
        foreach (KeyValuePair<Health, float> pair in poisonTimers)
            if (pair.Key == null || !insideScratch.Contains(pair.Key)) removeScratch.Add(pair.Key);
        for (int i = 0; i < removeScratch.Count; i++) poisonTimers.Remove(removeScratch[i]);
    }

    private Vector2 FieldSize()
    {
        Vector3 size = grid != null ? grid.cellSize : Vector3.one;
        float diameter = (Level * 2 + 1) + 0.92f;
        return new Vector2(size.x * diameter, size.y * diameter);
    }

    private static bool IsPoisonVictim(ProceduralEnemyKind kind)
    {
        return kind == ProceduralEnemyKind.Scarab
            || kind == ProceduralEnemyKind.Rat
            || kind == ProceduralEnemyKind.Snake;
    }

    private static float RandomizedPoisonTime(ProceduralEnemyKind kind)
    {
        float min;
        float max;
        if (kind == ProceduralEnemyKind.Scarab) { min = 1f; max = 2f; }
        else if (kind == ProceduralEnemyKind.Rat) { min = 3.5f; max = 5f; }
        else { min = 8f; max = 10f; }

        switch (GameDifficulty.Current)
        {
            case DifficultyLevel.Facil: min *= 1.2f; max *= 1.2f; break;
            case DifficultyLevel.Dificil: min *= 0.8f; max *= 0.8f; break;
        }
        return kind == ProceduralEnemyKind.Scarab
            ? Mathf.Min(2f, Random.Range(min, max))
            : Random.Range(min, max);
    }

    private void OnDestroy()
    {
        if (active == this) active = null;
        InsecticidePanelUI.CloseFor(this);
    }
}
