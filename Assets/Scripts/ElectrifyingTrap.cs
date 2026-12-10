using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

/// <summary>Instancia colocada del generador electrificante. En esta fase es
/// estructura sólida con estado persistente. El interruptor y el depósito se
/// operan desde el panel cercano; el campo aplica la ralentización base y la
/// mejora por batería se conectará en la Fase 6.</summary>
[DisallowMultipleComponent]
public class ElectrifyingTrap : MonoBehaviour
{
    public const float EffectRadius = 3f;
    private const float BaseSlowFactor = 0.70f;
    private const float FieldRefreshInterval = 0.15f;

    public string RecordId { get; private set; }

    private BoxCollider2D footprint;
    private SpriteRenderer deviceRenderer;
    private TextMesh leverPrompt;
    private Transform player;
    private Health playerHealth;
    private Vector2Int registeredCell;
    private bool cellRegistered;
    private readonly Collider2D[] overlapBuffer = new Collider2D[64];
    private readonly HashSet<GoblinAI> affectedEnemies = new HashSet<GoblinAI>();
    private readonly HashSet<GoblinAI> enemiesStillInside = new HashSet<GoblinAI>();
    private readonly List<GoblinAI> enemiesToRelease = new List<GoblinAI>();
    private readonly HashSet<EnergyCenterEffects> protectedCenters = new HashSet<EnergyCenterEffects>();
    private readonly HashSet<EnergyCenterEffects> centersStillInside = new HashSet<EnergyCenterEffects>();
    private readonly List<EnergyCenterEffects> centersToRemove = new List<EnergyCenterEffects>();
    private GameObject fieldVisual;
    private SpriteRenderer fieldRenderer;
    private float fieldRefreshTimer;
    private static readonly System.Collections.Generic.List<ElectrifyingTrap> activeTraps =
        new System.Collections.Generic.List<ElectrifyingTrap>();

    private const float InteractRange = 1.6f;
    private const float PanelRange = 2.2f;

    public static ElectrifyingTrap Place(Vector2 position, int floorSeed, float depth)
    {
        GameObject root = new GameObject("TrampaElectrificante");
        root.transform.position = new Vector3(position.x, position.y, depth);
        ElectrifyingTrap trap = root.AddComponent<ElectrifyingTrap>();
        trap.Initialize(position, floorSeed);
        return trap;
    }

    private void Awake()
    {
        deviceRenderer = gameObject.AddComponent<SpriteRenderer>();
        deviceRenderer.sprite = ElectrifyingTrapSpriteFactory.Device;
        deviceRenderer.sortingOrder = 1;
        deviceRenderer.color = new Color(0.72f, 0.48f, 1f);

        footprint = gameObject.AddComponent<BoxCollider2D>();
        footprint.size = new Vector2(0.8f, 0.8f);
        footprint.isTrigger = false;
    }

    private void OnEnable()
    {
        if (!activeTraps.Contains(this)) activeTraps.Add(this);
    }

    private void Initialize(Vector2 position, int floorSeed)
    {
        RecordId = ElectrifyingTrapProgress.Create(floorSeed, position);
        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject != null)
        {
            player = playerObject.transform;
            playerHealth = playerObject.GetComponent<Health>();
        }

        Tilemap grid = FindGrid();
        if (grid == null) return;

        Vector3Int cell = grid.WorldToCell(position);
        registeredCell = new Vector2Int(cell.x, cell.y);
        DynamicObstacles.RegisterCell(registeredCell);
        cellRegistered = true;

        Vector3 cellSize = grid.cellSize;
        footprint.size = new Vector2(cellSize.x * 0.8f, cellSize.y * 0.8f);

        BuildFieldVisual();
        UpdateFieldVisual(true);
    }

    private void Update()
    {
        if (string.IsNullOrEmpty(RecordId)) return;
        if (player == null)
        {
            GameObject playerObject = GameObject.FindWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.transform;
                playerHealth = playerObject.GetComponent<Health>();
            }
        }

        if (!ElectrifyingTrapProgress.TryGet(RecordId, out ElectrifyingTrapRecord record)) return;

        UpdateFieldVisual(record.powered);
        AnimateFieldVisual();
        if (!record.powered)
        {
            ReleaseFieldTargets();
        }
        else
        {
            fieldRefreshTimer -= Time.deltaTime;
            if (fieldRefreshTimer <= 0f) RefreshFieldTargets();
        }

        ElectrifyingTrap nearest = FindNearestInteractable(player);
        bool playerAlive = playerHealth == null || playerHealth.CurrentHealth > 0;
        bool near = nearest == this && playerAlive && ScreenBannerFactory.IsLivePlay
            && PlayerInputLock.Allows && !CatDialogue.IsActive && !DialogueBox.IsOpen
            && !SaveSlotPanel.IsOpen && Time.timeScale > 0f
            && !FullScreenPanels.AnyOpen && !FullScreenPanels.ContentWindowOpen;
        bool panelOwner = ElectrifyingTrapPanelUI.IsOpenFor(this);
        if (panelOwner && (player == null || Vector2.Distance(player.position, transform.position) > PanelRange))
        {
            ElectrifyingTrapPanelUI.Close();
            panelOwner = false;
        }

        if (near && leverPrompt == null) BuildLeverPrompt();
        if (leverPrompt != null)
        {
            leverPrompt.gameObject.SetActive(near);
            leverPrompt.text = record.powered
                ? "Trampa electrificante: ENCENDIDA (E)  ·  Panel (F)"
                : "Trampa electrificante: APAGADA (E)  ·  Panel (F)";
        }

        if (!near || SaveSlotPanel.IsNamingRun) return;

        // Las acciones tienen entradas distintas: E es solamente el switch;
        // F abre el panel de depósito e información. Ninguna tecla puede
        // ejecutar dos acciones de la trampa en el mismo pulso.
        if (Input.GetKeyDown(KeyCode.E)
            && !BookshelfArchive.BlocksOtherInteractKeyActions && !EnergyCenterShop.AnyOpen)
        {
            BookshelfArchive.ConsumeInteractKey();
            TogglePower(record.powered);
        }
        else if (Input.GetKeyDown(KeyCode.F)) ElectrifyingTrapPanelUI.Open(this);

        if (panelOwner) ElectrifyingTrapPanelUI.Refresh(this);
    }

    private static ElectrifyingTrap FindNearestInteractable(Transform actor)
    {
        if (actor == null) return null;
        ElectrifyingTrap nearest = null;
        float bestDistance = InteractRange;
        for (int i = activeTraps.Count - 1; i >= 0; i--)
        {
            ElectrifyingTrap trap = activeTraps[i];
            if (trap == null)
            {
                activeTraps.RemoveAt(i);
                continue;
            }

            float distance = Vector2.Distance(actor.position, trap.transform.position);
            if (distance <= bestDistance)
            {
                bestDistance = distance;
                nearest = trap;
            }
        }

        return nearest;
    }

    private void TogglePower(bool currentlyPowered)
    {
        bool nextPowered = !currentlyPowered;
        if (!ElectrifyingTrapProgress.SetPowered(RecordId, nextPowered)) return;
        if (deviceRenderer != null)
            deviceRenderer.color = nextPowered ? Color.white : new Color(0.72f, 0.48f, 1f);
        UpdateFieldVisual(nextPowered);
        if (!nextPowered) ReleaseFieldTargets();
        ElectrifyingTrapPanelUI.Refresh(this);
    }

    public bool SetPoweredFromPanel(bool powered)
    {
        if (!ElectrifyingTrapProgress.TryGet(RecordId, out ElectrifyingTrapRecord record)) return false;
        if (record.powered == powered) return true;
        TogglePower(record.powered);
        return true;
    }

    public bool TryDepositFromCurrency(int requestedAmount)
    {
        if (requestedAmount <= 0 || !ElectrifyingTrapProgress.TryGet(RecordId, out ElectrifyingTrapRecord record))
            return false;

        int room = int.MaxValue - Mathf.Max(0, record.batteryCharge);
        int amount = Mathf.Min(requestedAmount, room, Currency.Amount);
        if (amount <= 0 || !Currency.TrySpend(amount)) return false;

        int accepted = ElectrifyingTrapProgress.Deposit(RecordId, amount);
        if (accepted < amount) Currency.Add(amount - accepted);
        return accepted > 0;
    }

    public bool TryGetStatus(out ElectrifyingTrapRecord record)
    {
        return ElectrifyingTrapProgress.TryGet(RecordId, out record);
    }

    private void BuildFieldVisual()
    {
        if (fieldVisual != null) return;
        fieldVisual = new GameObject("CampoElectricoVisual");
        fieldVisual.transform.SetParent(transform, false);
        fieldVisual.transform.localPosition = new Vector3(0f, 0f, 0.02f);
        fieldVisual.transform.localScale = Vector3.one * EffectRadius;

        fieldRenderer = fieldVisual.AddComponent<SpriteRenderer>();
        fieldRenderer.sprite = ElectrifyingTrapSpriteFactory.ActiveField;
        fieldRenderer.sortingLayerID = deviceRenderer.sortingLayerID;
        fieldRenderer.sortingOrder = GroundDepth.GroundOrder - 1;
        fieldRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
        fieldRenderer.color = new Color(0.55f, 0.86f, 1f, 0.58f);
        fieldVisual.SetActive(false);
    }

    private void UpdateFieldVisual(bool powered)
    {
        if (fieldVisual != null && fieldVisual.activeSelf != powered)
            fieldVisual.SetActive(powered);
    }

    private void AnimateFieldVisual()
    {
        if (fieldRenderer == null || !fieldRenderer.enabled || fieldVisual == null || !fieldVisual.activeSelf) return;
        float pulse = 0.50f + Mathf.Sin(Time.time * 4.5f) * 0.1f;
        fieldRenderer.color = new Color(0.6f, 0.9f, 1f, pulse);
    }

    private void RefreshFieldTargets()
    {
        fieldRefreshTimer = FieldRefreshInterval;
        enemiesStillInside.Clear();
        centersStillInside.Clear();

        int hitCount = Physics2D.OverlapCircleNonAlloc(transform.position, EffectRadius, overlapBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            Collider2D hit = overlapBuffer[i];
            if (hit == null) continue;

            GoblinAI enemy = hit.GetComponentInParent<GoblinAI>();
            if (enemy != null && enemy.isActiveAndEnabled && !enemy.IsConvertedAlly)
            {
                Health enemyHealth = enemy.GetComponent<Health>();
                if (enemyHealth != null && enemyHealth.CurrentHealth > 0)
                {
                    enemy.SetSlowFactor(this, GetCurrentSlowFactor());
                    affectedEnemies.Add(enemy);
                    enemiesStillInside.Add(enemy);
                }
            }

            // La protección se identifica por el componente de mundo del
            // Centro, no por etiquetas/nombres ni por su collider concreto.
            EnergyCenterEffects center = hit.GetComponentInParent<EnergyCenterEffects>();
            if (center != null)
            {
                Health centerHealth = center.GetComponent<Health>();
                if (centerHealth == null || centerHealth.CurrentHealth > 0)
                {
                    centersStillInside.Add(center);
                    EnsureCenterShield(center);
                }
            }
        }

        enemiesToRelease.Clear();
        foreach (GoblinAI enemy in affectedEnemies)
            if (enemy == null || !enemiesStillInside.Contains(enemy)) enemiesToRelease.Add(enemy);

        for (int i = 0; i < enemiesToRelease.Count; i++)
        {
            GoblinAI enemy = enemiesToRelease[i];
            if (enemy != null) enemy.ClearSlowFactor(this);
            affectedEnemies.Remove(enemy);
        }

        foreach (GoblinAI enemy in enemiesStillInside) affectedEnemies.Add(enemy);

        centersToRemove.Clear();
        foreach (EnergyCenterEffects center in protectedCenters)
            if (center == null || !centersStillInside.Contains(center)) centersToRemove.Add(center);

        for (int i = 0; i < centersToRemove.Count; i++)
        {
            EnergyCenterEffects center = centersToRemove[i];
            protectedCenters.Remove(center);
            RemoveCenterShield(center);
        }

        foreach (EnergyCenterEffects center in centersStillInside) protectedCenters.Add(center);
    }

    private float GetCurrentSlowFactor()
    {
        // La mejora por batería y su fórmula se incorporan en Fase 6. Por
        // ahora, todo generador encendido aplica el 30% base gratuito.
        return BaseSlowFactor;
    }

    private void EnsureCenterShield(EnergyCenterEffects center)
    {
        if (center == null) return;
        ElectrifyingCenterShield.Ensure(center).AddOwner(this);
    }

    private void RemoveCenterShield(EnergyCenterEffects center)
    {
        if (center == null) return;
        ElectrifyingCenterShield shield = center.GetComponent<ElectrifyingCenterShield>();
        if (shield != null) shield.RemoveOwner(this);
    }

    private void ReleaseFieldTargets()
    {
        foreach (GoblinAI enemy in affectedEnemies)
            if (enemy != null) enemy.ClearSlowFactor(this);
        affectedEnemies.Clear();
        enemiesStillInside.Clear();
        enemiesToRelease.Clear();

        foreach (EnergyCenterEffects center in protectedCenters) RemoveCenterShield(center);
        protectedCenters.Clear();
        centersStillInside.Clear();
        centersToRemove.Clear();
    }

    private void BuildLeverPrompt()
    {
        GameObject promptObject = new GameObject("AvisoPalancaElectrificante");
        promptObject.transform.SetParent(transform, false);
        promptObject.transform.localPosition = new Vector3(0f, 0.8f, -0.1f);

        leverPrompt = promptObject.AddComponent<TextMesh>();
        leverPrompt.font = UiFont.Pixel;
        leverPrompt.fontSize = 42;
        leverPrompt.characterSize = 0.07f;
        leverPrompt.anchor = TextAnchor.MiddleCenter;
        leverPrompt.alignment = TextAlignment.Center;
        leverPrompt.color = new Color(1f, 0.88f, 0.52f);
        leverPrompt.text = "Trampa electrificante (E)";

        MeshRenderer renderer = promptObject.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.material = leverPrompt.font.material;
            renderer.sortingOrder = 12;
        }
    }

    private void OnDestroy()
    {
        // La identidad guardada se conserva durante recargas de escena. El
        // generador de una fase posterior reconstruirá el objeto desde ella.
        if (ElectrifyingTrapPanelUI.IsOpenFor(this)) ElectrifyingTrapPanelUI.Close();
        ReleaseFieldTargets();
        if (cellRegistered) DynamicObstacles.UnregisterCell(registeredCell);
    }

    private void OnDisable()
    {
        activeTraps.Remove(this);
        ReleaseFieldTargets();
        if (fieldVisual != null) fieldVisual.SetActive(false);
    }

    private static Tilemap FindGrid()
    {
        GameObject gridObject = GameObject.Find("Tilemap");
        return gridObject != null ? gridObject.GetComponent<Tilemap>() : null;
    }
}
