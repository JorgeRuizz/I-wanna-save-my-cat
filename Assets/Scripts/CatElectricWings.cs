using UnityEngine;

/// <summary>Alas de mariposa formadas por arcos eléctricos y chispas.
/// Cada cuadro se dibuja sobre una textura reutilizada.</summary>
public sealed class CatElectricWings : MonoBehaviour
{
    private const int Width = 88;
    private const int Height = 72;
    private const float PixelsPerUnit = 55f;
    private const float WingTip = 30f;
    private const float DrawInterval = 1f / 36f;
    private const int SamplesPerSegment = 4;
    private const int SparkCapacity = 28;

    private static readonly Vector2[] UpperLoop = SampleLoop(new[]
    {
        new Vector2(0, 0), new Vector2(7, 7), new Vector2(15, 15),
        new Vector2(24, 18), new Vector2(29, 15), new Vector2(30, 10),
        new Vector2(26, 5), new Vector2(18, 1), new Vector2(9, -2)
    });

    private static readonly Vector2[] LowerLoop = SampleLoop(new[]
    {
        new Vector2(0, 0), new Vector2(6, -6), new Vector2(11, -15),
        new Vector2(16, -12), new Vector2(20, -14), new Vector2(24, -10),
        new Vector2(24, -5), new Vector2(17, -2), new Vector2(8, 1)
    });

    private struct Spark
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Age;
        public float Lifetime;
    }

    private readonly Spark[] sparks = new Spark[SparkCapacity];
    private readonly Color32[] pixels = new Color32[Width * Height];
    private System.Random random;
    private SpriteRenderer body;
    private SpriteRenderer wingRenderer;
    private Texture2D texture;
    private Sprite sprite;
    private Vector3 lastPosition;
    private int nextSpark;
    private float drawTimer;
    private float sparkTimer;
    private float electricTime;
    private float flapCycle;
    private float motion;
    private float span = 1f;
    private float lift = -8f;

    public static void Attach(Transform parent, SpriteRenderer catRenderer, float scale = 1f)
    {
        if (parent == null || catRenderer == null) return;
        GameObject wings = new GameObject("AlasElectricas");
        wings.transform.SetParent(parent, false);
        wings.transform.localScale = Vector3.one * scale;
        wings.AddComponent<CatElectricWings>().Initialize(catRenderer);
    }

    private void Initialize(SpriteRenderer catRenderer)
    {
        body = catRenderer;
        random = new System.Random(GetInstanceID());
        lastPosition = transform.position;

        texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
        {
            name = "ParticulasDeAlas",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        sprite = Sprite.Create(texture, new Rect(0, 0, Width, Height), new Vector2(0.5f, 0.5f),
            PixelsPerUnit, 0, SpriteMeshType.FullRect);
        wingRenderer = gameObject.AddComponent<SpriteRenderer>();
        wingRenderer.sprite = sprite;
        FollowBodyDepth();
        DrawWings();
    }

    private void OnEnable()
    {
        lastPosition = transform.position;
        motion = 0f;
    }

    private void LateUpdate()
    {
        if (body == null || wingRenderer == null) return;
        FollowBodyDepth();

        Vector3 position = transform.position;
        float dt = Time.deltaTime;
        float speed = dt > 0f ? Vector2.Distance(position, lastPosition) / dt : 0f;
        lastPosition = position;
        if (dt <= 0f || !wingRenderer.enabled) return;

        motion = Mathf.MoveTowards(motion, Mathf.InverseLerp(0.3f, 5f, speed), 6f * dt);
        float cadence = Mathf.Lerp(2.25f, 4.2f, motion);
        flapCycle = Mathf.Repeat(flapCycle + cadence * dt, 1f);
        float folded = 0.5f - 0.5f * Mathf.Cos(flapCycle * Mathf.PI * 2f);
        span = Mathf.Lerp(1f, 0.65f, folded);
        lift = Mathf.Lerp(-8f, 9f, folded);
        electricTime += dt;

        UpdateSparks(dt);
        drawTimer += dt;
        if (drawTimer < DrawInterval) return;
        drawTimer %= DrawInterval;
        DrawWings();
    }

    private void FollowBodyDepth()
    {
        wingRenderer.enabled = body.enabled;
        wingRenderer.sortingLayerID = body.sortingLayerID;
        wingRenderer.sortingOrder = body.sortingOrder - 1;
        wingRenderer.maskInteraction = body.maskInteraction;
        wingRenderer.color = new Color(1f, 1f, 1f, body.color.a);
    }

    private void UpdateSparks(float dt)
    {
        for (int i = 0; i < sparks.Length; i++)
        {
            Spark spark = sparks[i];
            if (spark.Age >= spark.Lifetime) continue;
            spark.Age += dt;
            spark.Position += spark.Velocity * dt;
            spark.Velocity *= Mathf.Max(0f, 1f - 3f * dt);
            sparks[i] = spark;
        }

        sparkTimer += dt;
        float interval = Mathf.Lerp(0.024f, 0.014f, motion);
        // Limita la emisión cuando hay un salto de tiempo.
        int count = Mathf.Min(6, Mathf.FloorToInt(sparkTimer / interval));
        if (count == 0) return;
        sparkTimer %= interval;
        for (int i = 0; i < count; i++) EmitSpark();
    }

    private void EmitSpark()
    {
        int side = nextSpark % 2 == 0 ? -1 : 1;
        Vector2[] loop = random.Next(2) == 0 ? UpperLoop : LowerLoop;
        Vector2 point = loop[random.Next(1, loop.Length)];
        Vector2 origin = Project(point, side);
        Vector2 direction = new Vector2(side * Range(0.35f, 1f), Range(-0.35f, 0.9f)).normalized;
        sparks[nextSpark] = new Spark
        {
            Position = origin,
            Velocity = direction * Range(18f, 48f),
            Lifetime = Range(0.16f, 0.32f)
        };
        nextSpark = (nextSpark + 1) % sparks.Length;
    }

    private float Range(float min, float max)
    {
        return Mathf.Lerp(min, max, (float)random.NextDouble());
    }

    private void DrawWings()
    {
        System.Array.Clear(pixels, 0, pixels.Length);
        for (int side = -1; side <= 1; side += 2)
        {
            float sideOffset = side < 0 ? 0f : 0.18f;
            // El pulso cambia de sentido entre lóbulos y pasa por el centro.
            DrawLoop(UpperLoop, side, electricTime * 2.2f + sideOffset, 0f);
            DrawLoop(LowerLoop, side, electricTime * 2.2f + sideOffset + 0.5f, 1.7f);
            DrawFork(UpperLoop, side, sideOffset);
            DrawFork(LowerLoop, side, sideOffset + 0.4f);
        }

        for (int i = 0; i < sparks.Length; i++)
        {
            Spark spark = sparks[i];
            if (spark.Age >= spark.Lifetime) continue;
            float fade = 1f - spark.Age / spark.Lifetime;
            Vector2Int head = ToPixel(spark.Position);
            Vector2Int tail = ToPixel(spark.Position - spark.Velocity * 0.042f);
            Color32 streak = new Color32(46, 161, 255, (byte)(155f * fade));
            Line(tail, head, streak);
            Plot(head.x, head.y, new Color32(154, 239, 255, (byte)(245f * fade)));
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, false);
    }

    private void DrawLoop(Vector2[] loop, int side, float pulse, float offset)
    {
        Vector2Int previous = BoltPoint(loop[0], side, 0, offset);
        for (int i = 1; i <= loop.Length; i++)
        {
            int index = i % loop.Length;
            Vector2Int current = BoltPoint(loop[index], side, index, offset);
            float phase = i / (float)loop.Length - pulse;
            float distance = Mathf.Abs(Mathf.Repeat(phase + 0.5f, 1f) - 0.5f);
            float strength = Mathf.Clamp01(1f - distance / 0.26f);
            if (strength > 0.7f)
            {
                Line(previous + Vector2Int.up, current + Vector2Int.up, new Color32(64, 189, 255, 195));
                Line(previous + Vector2Int.down, current + Vector2Int.down, new Color32(35, 117, 238, 115));
                Line(previous, current, new Color32(209, 253, 255, 255));
            }
            else if (strength > 0.16f)
            {
                Line(previous, current, new Color32(83, 214, 255, 240));
            }
            else
            {
                float flicker = Mathf.Sin(index * 1.65f + offset + electricTime * 32f);
                if (flicker > -0.8f)
                    Line(previous, current, new Color32(42, 131, 253, (byte)(172f + 42f * flicker)));
            }

            previous = current;
        }
    }

    private void DrawFork(Vector2[] loop, int side, float offset)
    {
        float flash = Mathf.Repeat(electricTime * 7f + offset, 1f);
        if (flash > 0.55f) return;
        int marker = Mathf.FloorToInt(Mathf.Repeat(electricTime * 4f + offset, 1f) * loop.Length);
        Vector2 root = loop[marker];
        if (root.x < 5f) return;

        Vector2 joint = Vector2.Lerp(root, new Vector2(4f, 0f), 0.36f);
        joint.y += root.y >= 0f ? -2f : 2f;
        Vector2 tip = Vector2.Lerp(root, new Vector2(3f, 0f), 0.75f);
        Color32 branch = new Color32(96, 218, 255, (byte)Mathf.Lerp(220f, 40f, flash / 0.55f));
        Vector2Int bend = ToPixel(Project(joint, side));
        Line(ToPixel(Project(root, side)), bend, branch);
        Line(bend, ToPixel(Project(tip, side)), branch);
    }

    private Vector2Int BoltPoint(Vector2 point, int side, int index, float offset)
    {
        Vector2 placed = Project(point, side);
        float spread = Mathf.Clamp01(point.x / 9f);
        placed.x += side * Mathf.Sin(index * 2.1f + electricTime * 38f + offset) * spread;
        placed.y += Mathf.Sin(index * 1.7f - electricTime * 31f + offset) * spread * 1.5f;
        return ToPixel(placed);
    }

    private Vector2 Project(Vector2 point, int side)
    {
        return new Vector2(side * point.x * span, point.y + lift * point.x / WingTip);
    }

    private static Vector2Int ToPixel(Vector2 point)
    {
        return new Vector2Int(Mathf.RoundToInt(point.x + (Width - 1) * 0.5f),
            Mathf.RoundToInt(point.y + (Height - 1) * 0.5f));
    }

    private void Plot(int x, int y, Color32 color)
    {
        if ((uint)x >= Width || (uint)y >= Height) return;
        int index = y * Width + x;
        if (pixels[index].a <= color.a) pixels[index] = color;
    }

    private void Line(Vector2Int from, Vector2Int to, Color32 color)
    {
        int x = from.x;
        int y = from.y;
        int dx = Mathf.Abs(to.x - x);
        int dy = -Mathf.Abs(to.y - y);
        int stepX = x < to.x ? 1 : -1;
        int stepY = y < to.y ? 1 : -1;
        int error = dx + dy;
        while (true)
        {
            Plot(x, y, color);
            if (x == to.x && y == to.y) return;
            int doubledError = 2 * error;
            if (doubledError >= dy) { error += dy; x += stepX; }
            if (doubledError <= dx) { error += dx; y += stepY; }
        }
    }

    private static Vector2[] SampleLoop(Vector2[] knots)
    {
        Vector2[] points = new Vector2[knots.Length * SamplesPerSegment];
        for (int i = 0; i < knots.Length; i++)
        {
            Vector2 start = knots[i];
            Vector2 end = knots[(i + 1) % knots.Length];
            for (int j = 0; j < SamplesPerSegment; j++)
                points[i * SamplesPerSegment + j] = Vector2.Lerp(start, end, j / (float)SamplesPerSegment);
        }
        return points;
    }

    private void OnDestroy()
    {
        if (sprite != null) Destroy(sprite);
        if (texture != null) Destroy(texture);
    }
}
