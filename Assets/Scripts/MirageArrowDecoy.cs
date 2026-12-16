using System.Collections.Generic;
using UnityEngine;

/// <summary>Un doble fugaz que distrae a los enemigos que pueden verlo.</summary>
public sealed class MirageArrowDecoy : MonoBehaviour
{
    private const int MaxActive = 2;
    private const int MaxSteps = 2;
    private const int WallLayerMask = 1 << 8;
    private const float WalkSpeed = 3.2f;
    private const float FadeSeconds = 0.28f;

    private static readonly Color Tint = new Color(1f, 0.48f, 0.84f, 0.68f);
    private static readonly List<MirageArrowDecoy> Active = new List<MirageArrowDecoy>(MaxActive);

    private PlayerController source;
    private Health sourceHealth;
    private SpriteRenderer sprite;
    private Targetable target;
    private Vector2 facing;
    private Vector2 waypoint;
    private Vector2 previousCell;
    private Vector2Int forwardStep;
    private float radius;
    private float duration;
    private float age;
    private float animationTime;
    private int steps;
    private bool hasWaypoint;

    public static bool AnyActive => Active.Count > 0;

    public static void Spawn(Vector2 impactPoint, Vector2 shotDirection, float radius, float duration)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;
        PlayerController controller = player.GetComponent<PlayerController>();
        SpriteRenderer playerSprite = player.GetComponent<SpriteRenderer>();
        Health health = player.GetComponent<Health>();
        if (controller == null || playerSprite == null || (health != null && health.CurrentHealth <= 0))
            return;

        Vector2 direction = shotDirection.sqrMagnitude > 0.001f
            ? shotDirection.normalized
            : controller.FacingDirection;
        if (direction.sqrMagnitude <= 0.001f) direction = Vector2.down;

        if (!TryFindSpawn(impactPoint, direction, out Vector2 start)) return;

        if (Active.Count >= MaxActive) Active[0].Finish();
        GameObject root = new GameObject("Espejismo");
        root.transform.position = start;
        MirageArrowDecoy decoy = root.AddComponent<MirageArrowDecoy>();
        decoy.Initialize(controller, playerSprite, health, direction, radius, duration);
    }

    private void Initialize(PlayerController controller, SpriteRenderer playerSprite, Health health,
        Vector2 direction, float lureRadius, float life)
    {
        source = controller;
        sourceHealth = health;
        radius = Mathf.Clamp(lureRadius, 0.25f, 7f);
        duration = Mathf.Clamp(life, 0.3f, 5f);
        facing = direction;
        forwardStep = Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
            ? new Vector2Int(direction.x < 0f ? -1 : 1, 0)
            : new Vector2Int(0, direction.y < 0f ? -1 : 1);

        GameObject visual = new GameObject("Doble del mago");
        visual.transform.SetParent(transform, false);
        Vector3 sourceScale = playerSprite.transform.lossyScale;
        visual.transform.localScale = new Vector3(Mathf.Abs(sourceScale.x), Mathf.Abs(sourceScale.y), 1f);
        sprite = visual.AddComponent<SpriteRenderer>();
        sprite.sortingLayerID = playerSprite.sortingLayerID;
        sprite.sortingOrder = playerSprite.sortingOrder - 1;

        target = gameObject.AddComponent<Targetable>();
        Active.Add(this);

        previousCell = GridRails.CellCenter(transform.position);
        ChooseWaypoint();
        UpdateVisual();
        ArrowFx.Burst(transform.position, 12, Tint, 0.08f, 0.32f, 0.75f);
    }

    private void Update()
    {
        if (source == null || (sourceHealth != null && sourceHealth.CurrentHealth <= 0))
        {
            Finish();
            return;
        }

        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        age += delta;
        if (age >= duration || !IsSafe(transform.position))
        {
            Finish();
            return;
        }

        if (hasWaypoint)
        {
            Vector2 current = transform.position;
            Vector2 next = Vector2.MoveTowards(current, waypoint, WalkSpeed * delta);
            if (IsSafe(waypoint) && IsClearSegment(current, next))
            {
                transform.position = next;
                if ((next - waypoint).sqrMagnitude < 0.0001f)
                {
                    steps++;
                    ChooseWaypoint();
                }
            }
            else hasWaypoint = false;
        }

        animationTime += delta;
        UpdateVisual();
    }

    private void ChooseWaypoint()
    {
        hasWaypoint = false;
        if (steps >= MaxSteps || !GridRails.Ready) return;

        Vector2Int side = new Vector2Int(-forwardStep.y, forwardStep.x);
        if (TryStep(forwardStep) || TryStep(side) || TryStep(new Vector2Int(-side.x, -side.y)))
            hasWaypoint = true;
    }

    private bool TryStep(Vector2Int direction)
    {
        Vector2 current = transform.position;
        if (!GridRails.TryGetStep(current, direction, out Vector2 next)
            || (next - previousCell).sqrMagnitude < 0.0001f
            || !IsSafe(next) || !IsClearSegment(current, next)) return false;

        previousCell = GridRails.CellCenter(current);
        waypoint = next;
        facing = next - current;
        forwardStep = direction;
        return true;
    }

    private void UpdateVisual()
    {
        sprite.sprite = source.GetVisualSpriteForFacing(facing, hasWaypoint, animationTime);
        sprite.flipX = facing.x < 0f && Mathf.Abs(facing.x) > Mathf.Abs(facing.y);

        float alpha = Tint.a * Mathf.Clamp01((duration - age) / FadeSeconds);
        sprite.color = new Color(Tint.r, Tint.g, Tint.b, alpha);
    }

    private void Finish()
    {
        if (target != null) target.enabled = false;
        Active.Remove(this);
        enabled = false;
        Destroy(gameObject);
    }

    private void OnDisable()
    {
        if (target != null) target.enabled = false;
        Active.Remove(this);
    }

    internal static Targetable FindTarget(Vector2 from)
    {
        Targetable closest = null;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < Active.Count; i++)
        {
            MirageArrowDecoy decoy = Active[i];
            if (decoy == null || decoy.target == null || !decoy.target.isActiveAndEnabled)
                continue;

            Vector2 to = decoy.transform.position;
            float distance = (from - to).sqrMagnitude;
            if (distance > decoy.radius * decoy.radius || distance >= bestDistance
                || !IsClearSegment(from, to)) continue;

            closest = decoy.target;
            bestDistance = distance;
        }
        return closest;
    }

    private static bool TryFindSpawn(Vector2 impact, Vector2 direction, out Vector2 start)
    {
        // Si la punta cayó en un muro, busca hacia el lado desde donde llegó.
        float step = Mathf.Max(0.12f, GridRails.CellWorldSize * 0.2f);
        for (int i = 0; i <= 5; i++)
        {
            Vector2 candidate = impact - direction * (step * i);
            if (!IsSafe(candidate)) continue;
            start = candidate;
            return true;
        }
        start = impact;
        return false;
    }

    private static bool IsSafe(Vector2 point)
    {
        return GridRails.IsInsideMap(point) && GridRails.IsCellSafe(point)
            && !Physics2D.OverlapPoint(point, WallLayerMask);
    }

    private static bool IsClearSegment(Vector2 from, Vector2 to)
    {
        if (Physics2D.Linecast(from, to, WallLayerMask)) return false;
        int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, to)
            / Mathf.Max(0.1f, GridRails.CellWorldSize * 0.25f)));
        for (int i = 1; i <= steps; i++)
        {
            Vector2 sample = Vector2.Lerp(from, to, (float)i / steps);
            if (!GridRails.IsInsideMap(sample) || !GridRails.IsCellSafe(sample)) return false;
        }
        return true;
    }
}
