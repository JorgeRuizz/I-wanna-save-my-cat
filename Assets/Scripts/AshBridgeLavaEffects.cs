using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Usa el arte de LavaPit en el mundo aislado del Puente de Ceniza.</summary>
internal sealed class AshBridgeLavaEffects
{
    private const float GlowInterval = 0.15f;
    private const float BubbleInterval = 0.16f;
    private const float WarningTime = 0.85f;
    private const float FlightTime = 0.68f;
    private const float ImpactTime = 0.25f;
    private const float ImpactRadius = 0.82f;

    private sealed class EruptionPiece
    {
        public SpriteRenderer Art;
        public SpriteRenderer Warning;
        public Vector2 Landing;
        public float Height;
        public float Spin;
        public bool Landed;
    }

    private static Tile[] surfaceFrames;
    private static Tile[] glowFrames;
    private static Tile[] currents;
    private readonly AshBridgeMiniMap board;
    private readonly Tilemap glow;
    private readonly System.Random random;
    private readonly RectInt bounds;
    private readonly List<Vector2> vents = new List<Vector2>();
    private readonly List<Vector2> landings = new List<Vector2>();
    private readonly List<EruptionPiece> pieces = new List<EruptionPiece>();
    private readonly int[,] glowOffsets;
    private SpriteRenderer bubble;
    private Vector2 vent;
    private int glowTick;
    private float glowTimer;
    private float eruptionTimer;
    private float eruptionTime;
    private bool centerHit;

    public AshBridgeLavaEffects(AshBridgeMiniMap board, Tilemap surface, Tilemap glow)
    {
        this.board = board;
        this.glow = glow;
        random = new System.Random(board.Seed ^ 0x13F2CE57);
        bounds = new RectInt(0, 0, (int)board.Bounds.width, (int)board.Bounds.height);
        glowOffsets = new int[bounds.width, bounds.height];
        if (surfaceFrames == null || surfaceFrames[0] == null)
        {
            surfaceFrames = CreateTiles(LavaSpriteFactory.SurfaceVariants, LavaSpriteFactory.Surface);
            glowFrames = CreateTiles(LavaSpriteFactory.GlowFrames, LavaSpriteFactory.Glow);
            // Solo algunos puntos del lago tienen corrientes. Las demás
            // celdas conservan el rescoldo y las chispas de la mazmorra.
            currents = CreateTiles(AbilityBookTileFactory.LavaFrames, AbilityBookTileFactory.Current);
            foreach (Tile tile in currents) tile.color = new Color(1f, 0.93f, 1f, 0.55f);
        }

        for (int y = 0; y < bounds.height; y++)
        for (int x = 0; x < bounds.width; x++)
        {
            Vector3Int cell = new Vector3Int(x, y, 0);
            glowOffsets[x, y] = random.Next(glowFrames.Length);
            surface.SetTile(cell, surfaceFrames[random.Next(surfaceFrames.Length)]);
            glow.SetTile(cell, GlowAt(x, y, 0));
            Matrix4x4 rotation = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, random.Next(4) * 90f));
            surface.SetTransformMatrix(cell, rotation);
            if (glowOffsets[x, y] != 0) glow.SetTransformMatrix(cell, rotation);
        }

        eruptionTimer = NextEruptionDelay();
    }

    private static Tile[] CreateTiles(int count, Func<int, Sprite> getSprite)
    {
        Tile[] result = new Tile[count];
        for (int i = 0; i < count; i++)
        {
            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = getSprite(i);
            tile.flags = TileFlags.None;
            tile.colliderType = Tile.ColliderType.None;
            tile.hideFlags = HideFlags.HideAndDontSave;
            result[i] = tile;
        }
        return result;
    }

    public bool Tick(float dt, Vector2 center, AbilityBookMiniCamera view, Rigidbody2D ball)
    {
        if (dt <= 0f) return false;

        glowTimer += dt;
        if (glowTimer >= GlowInterval)
        {
            glowTimer %= GlowInterval;
            glowTick = (glowTick + 1) % (currents.Length * 2);
            AnimateGlow(VisibleCells(view, 1f));
        }

        if (bubble != null)
        {
            bool releasing = eruptionTime < LavaSpriteFactory.BubbleBurstFrame * BubbleInterval;
            eruptionTime += dt;
            UpdateEruption(center, ball);
            return releasing && eruptionTime >= LavaSpriteFactory.BubbleBurstFrame * BubbleInterval;
        }

        if (ball == null) return false;

        eruptionTimer -= dt;
        if (eruptionTimer <= 0f && !TryStartEruption(center, VisibleCells(view, -0.5f)))
            eruptionTimer = 1.2f;

        return false;
    }

    private RectInt VisibleCells(AbilityBookMiniCamera view, float margin)
    {
        Vector3Int min = glow.WorldToCell(view.UvToWorld(Vector2.zero) - Vector2.one * margin);
        Vector3Int max = glow.WorldToCell(view.UvToWorld(Vector2.one) + Vector2.one * margin);
        int left = Mathf.Clamp(min.x, 0, bounds.width);
        int bottom = Mathf.Clamp(min.y, 0, bounds.height);
        return new RectInt(left, bottom,
            Mathf.Max(0, Mathf.Min(bounds.width, max.x + 1) - left),
            Mathf.Max(0, Mathf.Min(bounds.height, max.y + 1) - bottom));
    }

    private Tile GlowAt(int x, int y, int frame)
    {
        int offset = glowOffsets[x, y];
        return offset == 0 ? currents[(frame + x * 5 + y * 3) % currents.Length]
            : glowFrames[(frame + offset) % glowFrames.Length];
    }

    private void AnimateGlow(RectInt visible)
    {
        for (int y = visible.yMin; y < visible.yMax; y++)
        for (int x = visible.xMin; x < visible.xMax; x++)
        {
            if (!board.ShowsLava(x, y)) continue;
            // Dos cadencias locales para evitar que toda la lava pulse al unísono.
            int cadence = (x + y * 3) % 5 == 0 ? 2 : 1;
            Vector3Int at = new Vector3Int(x, y, 0);
            Tile next = GlowAt(x, y, glowTick / cadence);
            if (glow.GetTile(at) != next) glow.SetTile(at, next);
        }
    }

    private bool TryStartEruption(Vector2 center, RectInt visible)
    {
        vents.Clear();
        landings.Clear();
        for (int y = visible.yMin; y < visible.yMax; y++)
        for (int x = visible.xMin; x < visible.xMax; x++)
        {
            Vector2 point = glow.GetCellCenterWorld(new Vector3Int(x, y, 0));
            float distance = (point - center).sqrMagnitude;
            if (distance < 2.25f || distance > 28f) continue;
            if (board.IsLavaCell(point)) vents.Add(point);
        }
        if (vents.Count == 0) return false;

        vent = vents[random.Next(vents.Count)];
        for (int y = visible.yMin; y < visible.yMax; y++)
        for (int x = visible.xMin; x < visible.xMax; x++)
        {
            Vector2 point = glow.GetCellCenterWorld(new Vector3Int(x, y, 0));
            float distance = (point - vent).sqrMagnitude;
            if (distance >= 2.25f && distance <= 25f && board.IsEruptionLanding(point))
                landings.Add(point);
        }
        if (landings.Count == 0) return false;

        bubble = board.CreateMarker(LavaSpriteFactory.BubbleFrames[0], vent, 1.55f, Color.white, "BurbujaDeCeniza");
        bubble.sortingOrder = 4;
        eruptionTime = 0f;
        centerHit = false;

        int meteorCount = Mathf.Min(random.Next(2, 5), landings.Count);
        for (int i = 0; i < meteorCount; i++)
        {
            int index = random.Next(landings.Count);
            Vector2 landing = landings[index];
            landings.RemoveAt(index);
            AddPiece(landing, true);
        }

        float startingAngle = Range(0f, Mathf.PI * 2f);
        int bombCount = random.Next(4, 7);
        for (int i = 0; i < bombCount; i++)
        {
            float angle = startingAngle + Mathf.PI * 2f * i / bombCount + Range(-0.2f, 0.2f);
            Vector2 landing = vent + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Range(1.2f, 4.1f);
            if (board.Bounds.Contains(landing))
                AddPiece(landing, false);
        }
        return true;
    }

    private void AddPiece(Vector2 landing, bool meteor)
    {
        SpriteRenderer art = board.CreateMarker(meteor ? BalanceRelics.Meteor : StormSpriteFactory.Fireball,
            vent, meteor ? 1.12f : Range(0.55f, 0.86f), Color.white, meteor ? "MeteoritoDeCeniza" : "BombaDeLava");
        art.sortingOrder = 9;
        art.enabled = false;

        SpriteRenderer warning = null;
        if (meteor)
        {
            warning = board.CreateMarker(BalanceRelics.DangerRing, landing,
                ImpactRadius / MeteorVisualFactory.RingUnitRadius,
                new Color(1f, 1f, 1f, 0.84f), "AvisoMeteoritoDeCeniza");
            warning.sortingOrder = 4;
            warning.enabled = false;
        }

        pieces.Add(new EruptionPiece
        {
            Art = art,
            Warning = warning,
            Landing = landing,
            Height = meteor ? Range(1.6f, 2.8f) : Range(0.7f, 1.4f),
            Spin = Range(-420f, 420f)
        });
    }

    private void UpdateEruption(Vector2 center, Rigidbody2D ball)
    {
        Sprite[] bubbles = LavaSpriteFactory.BubbleFrames;
        int frame = Mathf.FloorToInt(eruptionTime / BubbleInterval);
        bubble.enabled = frame < bubbles.Length;
        if (bubble.enabled) bubble.sprite = bubbles[frame];

        float sinceBurst = eruptionTime - LavaSpriteFactory.BubbleBurstFrame * BubbleInterval;
        if (sinceBurst < 0f) return;

        foreach (EruptionPiece piece in pieces)
        {
            float time = piece.Warning != null ? sinceBurst - WarningTime : sinceBurst;
            if (piece.Warning != null)
            {
                piece.Warning.enabled = time < FlightTime;
                piece.Warning.color = new Color(1f, 1f, 1f, 0.68f + 0.25f * Mathf.Sin(sinceBurst * 14f));
            }

            piece.Art.enabled = time >= 0f && time < FlightTime + ImpactTime;
            if (!piece.Art.enabled) continue;
            if (time < FlightTime)
            {
                float t = time / FlightTime;
                Vector2 at = Vector2.Lerp(vent, piece.Landing, t);
                at.y += 4f * t * (1f - t) * piece.Height;
                piece.Art.transform.position = at;
                piece.Art.transform.rotation = Quaternion.Euler(0f, 0f, time * piece.Spin);
                continue;
            }

            if (!piece.Landed)
            {
                piece.Landed = true;
                piece.Art.transform.position = piece.Landing;
                piece.Art.transform.rotation = Quaternion.identity;
                if (!centerHit && ball != null && piece.Warning != null && board.IsEruptionLanding(piece.Landing)
                    && (center - piece.Landing).sqrMagnitude <= ImpactRadius * ImpactRadius)
                {
                    Vector2 away = center - piece.Landing;
                    if (away.sqrMagnitude <= 0.01f) away = piece.Landing - vent;
                    ball.AddForce(away.normalized * 3.5f, ForceMode2D.Impulse);
                    centerHit = true;
                }
            }

            Sprite[] flames = StormSpriteFactory.FlameFrames;
            float impact = Mathf.Clamp01((time - FlightTime) / ImpactTime);
            piece.Art.sprite = flames[Mathf.Min(flames.Length - 1, (int)(impact * flames.Length))];
            piece.Art.color = new Color(1f, 1f, 1f, 1f - impact);
        }

        if (sinceBurst >= WarningTime + FlightTime + ImpactTime)
            ResetEruption();
    }

    public void ResetEruption()
    {
        if (bubble != null) UnityEngine.Object.Destroy(bubble.gameObject);
        bubble = null;
        foreach (EruptionPiece piece in pieces)
        {
            if (piece.Warning != null) UnityEngine.Object.Destroy(piece.Warning.gameObject);
            UnityEngine.Object.Destroy(piece.Art.gameObject);
        }
        pieces.Clear();
        eruptionTimer = NextEruptionDelay();
    }

    private float NextEruptionDelay() => Range(9f, 15f);
    private float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
}
