using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

/// <summary>Dibuja el vuelo de las monedas en una sola malla de UI.</summary>
internal sealed class QuickShopCoinStream : MaskableGraphic
{
    private const float FlightTime = 0.36f;
    private const float MaxEmissionTime = 1.5f;
    private const int MaxVisibleCoins = 256;

    private Sprite coin;
    private Vector4 uv;
    private Vector2 origin;
    private Vector2 destination;
    private float interval;
    private float elapsed;
    private int amount;

    internal int CoinsSent => CountAt(elapsed);
    internal int CoinsArrived => CountAt(elapsed - FlightTime);

    public override Texture mainTexture => coin != null ? coin.texture : Texture2D.whiteTexture;

    internal void Begin(Sprite sprite, int count)
    {
        coin = sprite;
        uv = sprite != null ? DataUtility.GetOuterUV(sprite) : new Vector4(0f, 0f, 1f, 1f);
        amount = count;
        elapsed = 0f;
        interval = Mathf.Min(0.07f, MaxEmissionTime / Mathf.Max(1, count - 1));
        SetMaterialDirty();
        SetVerticesDirty();
    }

    internal void Advance(float deltaTime, Vector2 fromScreen, Vector2 toScreen, Camera uiCamera)
    {
        elapsed += deltaTime;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, fromScreen, uiCamera, out origin);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, toScreen, uiCamera, out destination);
        SetVerticesDirty();
    }

    internal void End()
    {
        amount = 0;
        SetVerticesDirty();
    }

    private int CountAt(float time)
    {
        if (amount == 0 || time < 0f) return 0;
        if (time >= (amount - 1) * interval) return amount;
        return Mathf.Min(amount, 1 + Mathf.FloorToInt(time / interval));
    }

    protected override void OnPopulateMesh(VertexHelper vertices)
    {
        vertices.Clear();
        int first = CoinsArrived;
        int sent = CoinsSent;
        int stride = Mathf.Max(1, Mathf.CeilToInt((sent - first) / (float)MaxVisibleCoins));

        for (int i = first; i < sent; i += stride)
        {
            float progress = Mathf.Clamp01((elapsed - i * interval) / FlightTime);
            Vector2 center = Vector2.Lerp(origin, destination, progress * progress);
            float arc = i % 2 == 0 ? 24f : -24f;
            center.x += Mathf.Sin(progress * Mathf.PI) * arc;
            float size = Mathf.Lerp(8f, 5f, progress);
            float width = size * (0.48f + 0.52f * Mathf.Abs(Mathf.Cos(progress * 8f + (i % 8) * 0.65f)));
            AddCoin(vertices, center, width, size);
        }
    }

    private void AddCoin(VertexHelper vertices, Vector2 center, float width, float height)
    {
        int index = vertices.currentVertCount;
        Color32 tint = color;
        vertices.AddVert(new Vector3(center.x - width, center.y - height), tint, new Vector2(uv.x, uv.y));
        vertices.AddVert(new Vector3(center.x - width, center.y + height), tint, new Vector2(uv.x, uv.w));
        vertices.AddVert(new Vector3(center.x + width, center.y + height), tint, new Vector2(uv.z, uv.w));
        vertices.AddVert(new Vector3(center.x + width, center.y - height), tint, new Vector2(uv.z, uv.y));
        vertices.AddTriangle(index, index + 1, index + 2);
        vertices.AddTriangle(index, index + 2, index + 3);
    }
}
