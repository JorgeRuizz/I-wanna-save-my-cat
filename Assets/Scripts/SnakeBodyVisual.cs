using System.Collections.Generic;
using UnityEngine;

/// <summary>La cabeza sigue al cuerpo físico. Los segmentos recorren su historial real.</summary>
[DefaultExecutionOrder(120)]
public sealed class SnakeBodyVisual : MonoBehaviour
{
    private const int Parts = 5;
    private readonly List<Vector2> trail = new List<Vector2>(160);
    private readonly SpriteRenderer[] body = new SpriteRenderer[Parts];
    private SpriteRenderer head;
    private Vector2 heading = Vector2.down;
    private float distance;
    private int palette;
    private bool active;
    private bool dead;

    internal void SetPose(SpriteRenderer renderer, string state)
    {
        head = renderer;
        palette = gameObject.GetInstanceID() & 3;
        if (!active)
        {
            active = true;
            trail.Clear();
            distance = 0f;
            heading = Vector2.down;
            Vector2 origin = transform.position;
            float unit = Mathf.Max(0.1f, Mathf.Abs(transform.lossyScale.x));
            ResetTrail(origin, unit);
            EnsureParts();
        }
        dead = state != null && state.StartsWith("Death");
        head.flipX = false;
        head.flipY = false;
    }

    private void ResetTrail(Vector2 origin, float unit)
    {
        trail.Clear();
        trail.Add(origin);
        distance = 0f;
        for (int i = 1; i <= Parts; i++)
        {
            Vector2 point = origin - heading * (i * 0.14f * unit);
            if (!LavaTerrain.IsLandable(point) || !GridRails.IsCellSafe(point)) break;
            trail.Add(point);
        }
    }

    internal void Suspend()
    {
        active = false;
        for (int i = 0; i < body.Length; i++)
            if (body[i] != null) body[i].enabled = false;
    }

    private void EnsureParts()
    {
        for (int i = 0; i < Parts; i++)
        {
            if (body[i] != null) continue;
            GameObject part = new GameObject("SegmentoSerpiente" + i);
            part.transform.SetParent(transform, false);
            body[i] = part.AddComponent<SpriteRenderer>();
        }
    }

    private void LateUpdate()
    {
        if (!active || head == null) return;
        Vector2 pos = transform.position;
        float unit = Mathf.Max(0.1f, Mathf.Abs(transform.lossyScale.x));
        float spacing = 0.14f * unit;
        if (trail.Count > 0)
        {
            Vector2 delta = pos - trail[0];
            float moved = delta.magnitude;
            // Un cambio de posición grande es una reaparición o un traslado.
            // No arrastrar los segmentos por todo el mapa hasta la posición nueva.
            if (moved > Mathf.Max(1f, spacing * (Parts + 2)))
            {
                ResetTrail(pos, unit);
                moved = 0f;
            }
            else if (moved > 0.0001f) heading = delta / moved;
            if (moved >= spacing * 0.22f)
            {
                distance += moved;
                trail.Insert(0, pos);
                float length = 0f;
                int end = trail.Count - 1;
                for (int i = 1; i < trail.Count; i++)
                {
                    length += Vector2.Distance(trail[i - 1], trail[i]);
                    if (length > spacing * (Parts + 2) || i >= 150) { end = i; break; }
                }
                if (end + 1 < trail.Count) trail.RemoveRange(end + 1, trail.Count - end - 1);
            }
        }

        head.flipX = false;
        head.flipY = false;
        head.sprite = SnakeSegmentArt.Get(palette, dead ? 4 : 0, DirectionIndex(heading));
        Vector2 previous = pos;
        for (int i = 0; i < Parts; i++)
        {
            SpriteRenderer part = body[i];
            if (part == null) continue;
            Vector2 sample = SampleTrail(spacing * (i + 1));
            Vector2 tangent = previous - sample;
            if (tangent.sqrMagnitude < 0.00001f) tangent = heading;
            tangent.Normalize();
            Vector2 side = new Vector2(-tangent.y, tangent.x);
            float wave = dead ? 0f
                : Mathf.Sin(distance / unit * 5f - i * 0.9f + palette) * 0.012f * unit;
            Vector2 drawn = sample + side * wave;
            part.transform.position = drawn;
            part.transform.rotation = Quaternion.identity;
            part.sprite = SnakeSegmentArt.Get(palette, i == Parts - 1 ? 3 : 1 + (i % 2),
                DirectionIndex(tangent));
            part.sortingLayerID = head.sortingLayerID;
            part.sortingOrder = head.sortingOrder - 1;
            part.color = head.color;
            part.enabled = head.enabled;
            previous = sample;
        }
    }

    private Vector2 SampleTrail(float wanted)
    {
        if (trail.Count == 0) return transform.position;
        Vector2 start = transform.position;
        for (int i = 0; i < trail.Count; i++)
        {
            Vector2 next = trail[i];
            float length = Vector2.Distance(start, next);
            if (length >= wanted && length > 0.00001f)
                return Vector2.Lerp(start, next, wanted / length);
            wanted -= length;
            start = next;
        }
        return start;
    }

    private static int DirectionIndex(Vector2 direction)
    {
        return Mathf.RoundToInt(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg / 45f + 8f) % 8;
    }

    private void OnDisable()
    {
        for (int i = 0; i < body.Length; i++)
            if (body[i] != null) body[i].enabled = false;
    }
}

/// <summary>Cuatro paletas y piezas pixeladas reutilizadas por todas las serpientes.</summary>
internal static class SnakeSegmentArt
{
    private static readonly Sprite[,,] Cache = new Sprite[4, 5, 8];
    private static readonly Sprite[] previews = new Sprite[4];

    internal static Sprite RainFrame(int frame)
    {
        frame &= 3;
        if (previews[frame] != null) return previews[frame];
        const int size = 16;
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size);
        Color body = Base[0];
        Color shade = Color.Lerp(body, new Color(0.12f, 0.16f, 0.12f), 0.45f);
        for (int i = 4; i >= 0; i--)
        {
            int x = 8 + Mathf.RoundToInt(Mathf.Sin(frame * Mathf.PI * 0.5f + i * 1.1f) * 1.2f);
            int y = 11 - i * 2;
            int radius = i == 0 ? 2 : i == 4 ? 1 : 2;
            ProceduralSpriteUtils.DrawSquare(tex, size, x, y, radius, i % 2 == 0 ? body : shade);
            if (i == 0)
            {
                tex.SetPixel(x - 1, y + 1, Eye);
                tex.SetPixel(x + 1, y + 1, Eye);
            }
        }
        ProceduralSpriteUtils.ApplyOutline(tex, size, Edge);
        tex.filterMode = FilterMode.Point;
        tex.Apply(false, true);
        previews[frame] = Sprite.Create(tex, new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f), size);
        return previews[frame];
    }
    private static readonly Color32[] Base =
    {
        new Color32(68, 135, 52, 255), new Color32(60, 126, 104, 255),
        new Color32(135, 93, 47, 255), new Color32(104, 77, 139, 255)
    };
    private static readonly Color32 Edge = new Color32(26, 23, 34, 255);
    private static readonly Color32 Eye = new Color32(246, 95, 65, 255);

    internal static Sprite Get(int palette, int part, int direction)
    {
        Sprite sprite = Cache[palette, part, direction];
        if (sprite != null) return sprite;
        const int logical = 16, size = 32;
        bool[,] mask = new bool[logical, logical];
        Color32[,] colors = new Color32[logical, logical];
        float angle = direction * Mathf.PI / 4f;
        float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
        Color baseColor = Base[palette];
        Color light = Color.Lerp(baseColor, new Color(0.88f, 0.84f, 0.43f), 0.42f);
        Color dark = Color.Lerp(baseColor, new Color(0.13f, 0.16f, 0.13f), 0.42f);
        for (int y = 0; y < logical; y++)
        for (int x = 0; x < logical; x++)
        {
            float dx = x - 7.5f, dy = y - 7.5f;
            float u = dx * c + dy * s, v = -dx * s + dy * c;
            bool isHead = part == 0 || part == 4;
            float rx = isHead ? 4.4f : part == 3 ? 4.0f : 3.6f;
            float ry = isHead ? 3.8f : part == 3 ? Mathf.Clamp(2.1f - u * 0.32f, 0.8f, 3f) : 2.9f;
            if (u * u / (rx * rx) + v * v / (ry * ry) > 1f) continue;
            mask[x, y] = true;
            Color col = v > 1.3f ? light : v < -1.5f ? dark : baseColor;
            if (!isHead && Mathf.Abs(u + (palette % 2 == 0 ? v : -v) * 0.65f) < 0.85f)
                col = dark;
            if (part == 0 && u > 0.1f && u < 2.4f && Mathf.Abs(v) > 1.3f && Mathf.Abs(v) < 2.7f)
                col = Eye;
            // Ojos apagados en cruz para la pose de muerte.
            if (part == 4 && u > 0f && u < 3f && Mathf.Abs(v) > 1f && Mathf.Abs(v) < 3f)
            {
                float eyeX = u - 1.5f, eyeY = Mathf.Abs(v) - 2f;
                if (Mathf.Abs(eyeX - eyeY) < 0.6f || Mathf.Abs(eyeX + eyeY) < 0.6f)
                    col = Edge;
            }
            colors[x, y] = col;
        }
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < logical; y++)
        for (int x = 0; x < logical; x++)
        {
            Color32 col = colors[x, y];
            if (!mask[x, y])
            {
                bool edge = false;
                for (int oy = -1; oy <= 1 && !edge; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    int nx = x + ox, ny = y + oy;
                    if (nx >= 0 && ny >= 0 && nx < logical && ny < logical && mask[nx, ny])
                        { edge = true; break; }
                }
                if (!edge) continue;
                col = Edge;
            }
            int px = x * 2, py = y * 2;
            pixels[py * size + px] = col;
            pixels[py * size + px + 1] = col;
            pixels[(py + 1) * size + px] = col;
            pixels[(py + 1) * size + px + 1] = col;
        }
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        Cache[palette, part, direction] = sprite;
        return sprite;
    }
}
