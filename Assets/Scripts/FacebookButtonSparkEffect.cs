using UnityEngine;
using UnityEngine.UI;

/// <summary>Chispas eléctricas alrededor de la pestaña de Facebook. Replica
/// el destello que acompaña a los botones de habilidad listos y sigue animando
/// con tiempo no escalado mientras el menú está pausando el juego.</summary>
[DisallowMultipleComponent]
public class FacebookButtonSparkEffect : MonoBehaviour
{
    private static Sprite sparkSprite;
    private RectTransform rect;
    private Outline outline;
    private float sparkTimer;

    private static readonly Color BlueSpark = new Color(0.62f, 0.91f, 1f, 1f);
    private static readonly Color VioletSpark = new Color(0.82f, 0.67f, 1f, 1f);

    private void Awake()
    {
        rect = transform as RectTransform;
        outline = GetComponent<Outline>();
        sparkTimer = Random.Range(0.07f, 0.16f);
    }

    private void Update()
    {
        if (rect == null) return;

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f);
        if (outline != null)
        {
            outline.effectColor = Color.Lerp(BlueSpark, VioletSpark, pulse);
            float outlineOffset = 1.5f + pulse;
            outline.effectDistance = new Vector2(outlineOffset, -outlineOffset);
        }

        sparkTimer -= Time.unscaledDeltaTime;
        if (sparkTimer > 0f) return;

        sparkTimer = Random.Range(0.07f, 0.16f);
        SpawnSpark();
    }

    private void SpawnSpark()
    {
        GameObject spark = new GameObject("ChispaElectricaFacebook",
            typeof(RectTransform), typeof(Image));
        spark.transform.SetParent(rect, false);
        spark.transform.SetAsLastSibling();

        RectTransform sparkRect = (RectTransform)spark.transform;
        sparkRect.anchorMin = sparkRect.anchorMax = new Vector2(0.5f, 0.5f);
        sparkRect.pivot = new Vector2(0.5f, 0.5f);

        float angle = Random.Range(0f, Mathf.PI * 2f);
        Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        float edgeRadius = Mathf.Min(rect.rect.width, rect.rect.height) * 0.48f;
        Vector2 from = direction * edgeRadius;
        Vector2 to = direction * (edgeRadius + Random.Range(9f, 16f));
        sparkRect.anchoredPosition = from;
        sparkRect.sizeDelta = Vector2.one * Random.Range(4f, 7f);

        Image image = spark.GetComponent<Image>();
        image.sprite = GetSparkSprite();
        image.color = Color.Lerp(BlueSpark, VioletSpark, Random.value);
        image.raycastTarget = false;

        spark.AddComponent<HudSparkParticle>().Setup(from, to,
            Random.Range(0.22f, 0.38f), image.color, Random.Range(-300f, 300f));
    }

    private static Sprite GetSparkSprite()
    {
        if (sparkSprite != null) return sparkSprite;

        const int size = 16;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x + 0.5f - half) / half;
                float dy = Mathf.Abs(y + 0.5f - half) / half;
                float diamond = dx + dy;
                float alpha = Mathf.Clamp01(1f - diamond);
                alpha *= alpha;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.filterMode = FilterMode.Point;
        texture.Apply();
        sparkSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f), size);
        return sparkSprite;
    }
}
