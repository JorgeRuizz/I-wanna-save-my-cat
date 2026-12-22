using UnityEngine;

/// <summary>Walkie-talkie sujeto al cinturón. Comparte la orientación del
/// jugador y se dibuja sobre su ropa con un sprite aparte.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerController), typeof(SpriteRenderer))]
public sealed class PlayerBeltRadioVisual : MonoBehaviour
{
    private const int DirectionCount = 8;
    private const float ReferenceHeight = 52f;
    private const float BeltHeightPixels = 14f;
    private const float HipOffsetPixels = -9f;
    private const float FrontOffsetPixels = 3f;
    private const float DepthToHeight = 0.25f;

    private static Sprite hudIcon;

    internal static Sprite HudIcon => hudIcon != null ? hudIcon : (hudIcon = BuildView(0));

    private PlayerController player;
    private SpriteRenderer body;
    private SpriteRenderer radio;
    private Sprite[] views;
    private int displayedDirection = -1;
    private Vector2 clipOffset;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        body = GetComponent<SpriteRenderer>();
        views = new Sprite[DirectionCount];
        for (int direction = 0; direction < views.Length; direction++)
            views[direction] = BuildView(direction);

        GameObject layer = new GameObject("BeltRadioVisual");
        layer.transform.SetParent(transform, false);
        radio = layer.AddComponent<SpriteRenderer>();
        UpdateRadio();
    }

    private void LateUpdate()
    {
        UpdateRadio();
    }

    private void OnEnable()
    {
        if (radio != null) UpdateRadio();
    }

    private void OnDisable()
    {
        if (radio != null) radio.enabled = false;
    }

    private void UpdateRadio()
    {
        Sprite frame = body.sprite;
        radio.enabled = body.enabled && frame != null;
        if (!radio.enabled) return;

        Vector2 facing = player.FacingDirection;
        float angle = Vector2.SignedAngle(Vector2.down, facing);
        int direction = Mathf.RoundToInt(Mathf.Repeat(angle, 360f) / 45f) % DirectionCount;
        if (direction != displayedDirection)
        {
            displayedDirection = direction;
            radio.sprite = views[direction];
            float radians = GetDirectionAngle(direction);
            float sine = Mathf.Sin(radians);
            float cosine = Mathf.Cos(radians);
            // Proyecta el mismo lado del cinturón al cambiar de orientación.
            clipOffset.x = HipOffsetPixels * cosine + FrontOffsetPixels * sine;
            clipOffset.y = (HipOffsetPixels * sine - FrontOffsetPixels * cosine) * DepthToHeight;
        }

        // Los fotogramas pueden tener distintos tamaños y pivotes.
        float scale = frame.rect.height / (frame.pixelsPerUnit * ReferenceHeight);
        float centerX = (frame.rect.width * 0.5f - frame.pivot.x) / frame.pixelsPerUnit;
        if (body.flipX) centerX = -centerX;
        float beltY = BeltHeightPixels * scale - frame.pivot.y / frame.pixelsPerUnit;
        radio.transform.localPosition = new Vector3(centerX + clipOffset.x * scale,
            beltY + clipOffset.y * scale, 0f);
        radio.transform.localScale = Vector3.one * (scale * ReferenceHeight);

        radio.sortingLayerID = body.sortingLayerID;
        radio.sortingOrder = body.sortingOrder + 1;
        radio.maskInteraction = body.maskInteraction;
        radio.color = new Color(1f, 1f, 1f, body.color.a);
    }

    private void OnDestroy()
    {
        if (radio != null) Destroy(radio.gameObject);
        if (views == null) return;

        foreach (Sprite view in views)
        {
            if (view == null) continue;
            Texture2D texture = view.texture;
            Destroy(view);
            Destroy(texture);
        }
    }

    private static float GetDirectionAngle(int direction)
    {
        return direction * Mathf.PI / 4f;
    }

    private static Sprite BuildView(int direction)
    {
        const int width = 12;
        const int height = 14;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.name = "BeltRadio_" + direction;
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(new Color32[width * height]);

        Color32 ink = new Color32(19, 18, 31, 255);
        Color32 face = new Color32(72, 81, 114, 255);
        Color32 side = new Color32(44, 48, 73, 255);
        Color32 top = new Color32(145, 158, 190, 255);
        Color32 screen = new Color32(105, 225, 245, 255);
        Color32 clip = new Color32(181, 143, 92, 255);

        float angle = GetDirectionAngle(direction);
        float cosine = Mathf.Cos(angle);
        float sine = Mathf.Sin(angle);
        int faceWidth = Mathf.RoundToInt(Mathf.Abs(cosine) * 5f);
        int sideWidth = Mathf.RoundToInt(Mathf.Abs(sine) * 3f);
        int left = (width - faceWidth - sideWidth - 2) / 2;
        bool sideOnLeft = sine > 0f;
        int faceX = left + 1 + (sideOnLeft ? sideWidth : 0);
        int sideX = sideOnLeft ? left + 1 : faceX + faceWidth;
        int antennaX = cosine >= 0f ? left + 1 : left + faceWidth + sideWidth;

        // Carcasa, antena y broche que engancha el radio al cinturón.
        Fill(texture, left, 1, faceWidth + sideWidth + 2, 8, ink);
        Fill(texture, faceX, 2, faceWidth, 6, cosine > 0f ? face : side);
        Fill(texture, sideX, 2, sideWidth, 6, side);
        Fill(texture, left + 1, 7, faceWidth + sideWidth, 1, top);
        Fill(texture, antennaX, 8, 2, 5, ink);
        Fill(texture, antennaX, 9, 1, 3, top);
        Fill(texture, width / 2, 8, 1, 2, clip);

        if (faceWidth >= 3 && cosine > 0f)
        {
            // Pantalla y altavoz identifican la cara frontal.
            Fill(texture, faceX + 1, 5, faceWidth - 2, 1, screen);
            Fill(texture, faceX + 1, 3, faceWidth - 2, 1, ink);
        }
        else if (cosine < -0.5f && faceWidth >= 3)
        {
            Fill(texture, faceX + faceWidth / 2, 4, 1, 4, top);
        }

        if (sideWidth > 0)
            Fill(texture, sideX + sideWidth / 2, 5, 1, 1, screen);

        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, width, height),
            new Vector2(0.5f, 9f / height), ReferenceHeight, 0, SpriteMeshType.FullRect);
    }

    private static void Fill(Texture2D texture, int left, int bottom, int width, int height, Color32 color)
    {
        for (int y = bottom; y < bottom + height; y++)
            for (int x = left; x < left + width; x++)
                texture.SetPixel(x, y, color);
    }
}
