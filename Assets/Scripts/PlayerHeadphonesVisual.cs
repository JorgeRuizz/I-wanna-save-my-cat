using UnityEngine;

/// <summary>Comunicador independiente del dibujo del mago. Los ocho ángulos
/// comparten el pivote y la escala de las hojas del jugador; en reposo conserva
/// la última orientación. No modifica el sprite ni la colisión del cuerpo.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerController), typeof(SpriteRenderer))]
public sealed class PlayerHeadphonesVisual : MonoBehaviour
{
    private PlayerController player;
    private SpriteRenderer body;
    private SpriteRenderer headset;
    private Sprite[] views;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        body = GetComponent<SpriteRenderer>();
        Sprite reference = player.GetVisualSpriteForFacing(Vector2.down);
        if (reference == null) reference = body.sprite;
        if (reference == null) return;

        views = new Sprite[8];
        for (int i = 0; i < views.Length; i++)
            views[i] = HeadphonePixelArt.Create(reference, i);

        GameObject layer = new GameObject("HeadphonesVisual");
        layer.transform.SetParent(transform, false);
        headset = layer.AddComponent<SpriteRenderer>();
        headset.color = Color.white;
        UpdateLayer();
    }

    private void LateUpdate()
    {
        UpdateLayer();
    }

    private void UpdateLayer()
    {
        if (headset == null || body == null || views == null) return;
        Vector2 facing = player.FacingDirection;
        if (facing.sqrMagnitude < 0.01f) facing = Vector2.down;
        float angle = Mathf.Repeat(Vector2.SignedAngle(Vector2.down, facing), 360f);
        int direction = Mathf.RoundToInt(angle / 45f) % 8;
        headset.sprite = views[direction];
        headset.enabled = body.enabled;
        headset.sortingLayerID = body.sortingLayerID;
        headset.sortingOrder = body.sortingOrder + 1;
        headset.maskInteraction = body.maskInteraction;
        Color tint = Color.white;
        tint.a = body.color.a;
        headset.color = tint;
    }

    private void OnDestroy()
    {
        if (views == null) return;
        foreach (Sprite view in views)
        {
            if (view == null) continue;
            Texture2D texture = view.texture;
            Destroy(view);
            if (texture != null) Destroy(texture);
        }
    }
}
/// <summary>Pixel art ortográfico: proyecta una diadema y dos auriculares
/// alrededor de la cabeza. Los ángulos cambian la cara visible de cada pieza,
/// sin girar el casco de lado en el plano de la pantalla.</summary>
internal static class HeadphonePixelArt
{
    private static readonly Color32 Ink = new Color32(15, 15, 33, 255);
    private static readonly Color32 Shell = new Color32(91, 86, 145, 255);
    private static readonly Color32 Light = new Color32(72, 195, 241, 255);
    private static readonly Color32 Glint = new Color32(204, 240, 255, 255);

    public static Sprite Create(Sprite reference, int direction)
    {
        int width = Mathf.RoundToInt(reference.rect.width);
        int height = Mathf.RoundToInt(reference.rect.height);
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.name = "Headphones_" + direction;
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(new Color32[width * height]);

        float theta = direction * Mathf.PI / 4f;
        float sin = Mathf.Sin(theta), cos = Mathf.Cos(theta);
        Vector2 Project(float side, float up, float forward)
        {
            return new Vector2((26f + side * cos + forward * sin) * width / 52f,
                (40f + up + (side * sin - forward * cos) * 0.28f) * height / 52f);
        }

        void Cup(float side, float scale)
        {
            Vector2 p = Project(side, -0.5f, 0f);
            int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.y);
            int rx = Mathf.Max(2, Mathf.RoundToInt(3f * scale * width / 52f));
            int ry = Mathf.Max(3, Mathf.RoundToInt(4f * height / 52f));
            Oval(texture, x, y, rx, ry, Ink);
            Oval(texture, x, y + 1, Mathf.Max(1, rx - 1), ry - 1, Shell);
            Line(texture, new Vector2(x - rx + 1, y), new Vector2(x + rx - 1, y), Light, 1);
            Put(texture, x - 1, y + 2, Glint);
        }

        float nearSide = sin >= 0f ? -9f : 9f;
        float farSide = -nearSide;
        if (Mathf.Abs(cos) > 0.3f) Cup(farSide, 0.8f);

        Vector2[] band = {
            Project(-9, 0, 0), Project(-8, 4, -1), Project(-5, 7, -2),
            Project(0, 8, -3), Project(5, 7, -2), Project(8, 4, -1),
            Project(9, 0, 0)
        };
        for (int i = 1; i < band.Length; i++)
            Line(texture, band[i - 1], band[i], Ink, 2);
        for (int i = 1; i < band.Length; i++)
            Line(texture, band[i - 1], band[i], Shell, 1);
        Line(texture, band[2], band[3], Light, 1);

        Cup(nearSide, 1f);
        if (Mathf.Abs(sin) < 0.3f) Cup(farSide, 1f);

        // El micrófono se ve de frente y de perfil; desde atrás queda oculto.
        if (cos > -0.4f)
        {
            Vector2 a = Project(nearSide, -2, 0);
            Vector2 b = Project(nearSide * 0.7f, -4, 5);
            Vector2 c = Project(nearSide * 0.35f, -4, 8);
            Line(texture, a, b, Ink, 1);
            Line(texture, b, c, Ink, 1);
            Line(texture, a, b, Shell, 0);
            Line(texture, b, c, Light, 0);
            Oval(texture, Mathf.RoundToInt(c.x), Mathf.RoundToInt(c.y), 2, 1, Ink);
            Put(texture, Mathf.RoundToInt(c.x), Mathf.RoundToInt(c.y), Glint);
        }

        texture.Apply(false, false);
        Vector2 pivot = new Vector2(reference.pivot.x / width, reference.pivot.y / height);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), pivot,
            reference.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        sprite.name = "HeadphonesDirection_" + direction;
        return sprite;
    }

    private static void Put(Texture2D t, int x, int y, Color32 color)
    {
        if (x >= 0 && x < t.width && y >= 0 && y < t.height) t.SetPixel(x, y, color);
    }

    private static void Oval(Texture2D t, int x, int y, int rx, int ry, Color32 color)
    {
        for (int dy = -ry; dy <= ry; dy++)
            for (int dx = -rx; dx <= rx; dx++)
                if (dx * dx * ry * ry + dy * dy * rx * rx <= rx * rx * ry * ry)
                    Put(t, x + dx, y + dy, color);
    }

    private static void Line(Texture2D t, Vector2 a, Vector2 b, Color32 color, int radius)
    {
        int x = Mathf.RoundToInt(a.x), y = Mathf.RoundToInt(a.y);
        int endX = Mathf.RoundToInt(b.x), endY = Mathf.RoundToInt(b.y);
        int dx = Mathf.Abs(endX - x), dy = -Mathf.Abs(endY - y);
        int sx = x < endX ? 1 : -1, sy = y < endY ? 1 : -1, error = dx + dy;
        while (true)
        {
            for (int oy = -radius; oy <= radius; oy++)
                for (int ox = -radius; ox <= radius; ox++) Put(t, x + ox, y + oy, color);
            if (x == endX && y == endY) break;
            int twice = 2 * error;
            if (twice >= dy) { error += dy; x += sx; }
            if (twice <= dx) { error += dx; y += sy; }
        }
    }
}
