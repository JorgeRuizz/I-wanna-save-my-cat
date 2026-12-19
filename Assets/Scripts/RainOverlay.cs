using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El efecto de "cámara mojada" mientras llueve (ver `RainstormAttack`): gotas
/// cayendo por delante de todo y gotas QUIETAS pegadas al lente.
///
/// POR QUÉ NO ES UN SHADER. El plan (10.1) decía que un shader de pantalla
/// completa era lo correcto "pero hay que ver si vale". No vale: este proyecto
/// usa el pipeline built-in y no tiene ni un shader propio, así que el primero
/// traería su propio material, su propio archivo y su propio riesgo de no
/// compilar en algún equipo — todo para una distorsión que a esta escala de
/// pixel art casi no se notaría. Dos capas de Images alcanzan, y se construyen
/// con lo que el proyecto ya sabe hacer (ver `CatRainOverlay`, de donde sale el
/// reciclado y el orden en el Canvas).
///
/// LAS DOS CAPAS SON DOS COSAS DISTINTAS, y esa es toda la idea:
///
/// - **Las rayas que caen** dicen "está lloviendo". Son largas, finas, muy
///   transparentes y rápidas. Por sí solas se leerían como nieve gris.
/// - **Las gotas quietas en el lente** son las que molestan la vista, que es lo
///   que el ataque busca. No caen: aparecen, se quedan unos segundos tapando un
///   pedacito de pantalla y se desvanecen. Son lo que convierte "llueve" en
///   "estás mirando a través de algo mojado".
///
/// VA DEBAJO DEL HUD, igual que la lluvia de gatitos: como primer hijo del
/// Canvas. Tapar la vista del campo de batalla es el ataque; tapar los números
/// de vida sería un bug.
///
/// Todo con `unscaledDeltaTime`: si algo pausa el juego a mitad de la tormenta,
/// las gotas se siguen viendo bien en vez de congelarse.
/// </summary>
public class RainOverlay : MonoBehaviour
{
    [Header("Rayas que caen")]
    [SerializeField] private int maxStreaks = 110;
    [SerializeField] private Vector2 streakSpawnInterval = new Vector2(0.01f, 0.03f);
    [SerializeField] private Vector2 streakSpeedRange = new Vector2(900f, 1500f);
    [SerializeField] private Vector2 streakLengthRange = new Vector2(26f, 70f);
    [SerializeField] private float streakWidth = 2f;
    [Tooltip("Inclinación de la lluvia en grados. Un poco, no mucho: vertical pura se lee como estática y muy inclinada se lee como viento, que es otro ataque.")]
    [SerializeField] private float streakTiltDegrees = 9f;
    [SerializeField] private Vector2 streakAlphaRange = new Vector2(0.18f, 0.42f);
    [SerializeField] private Color streakColor = new Color(0.72f, 0.85f, 1f);

    [Header("Gotas quietas en el lente — las que de verdad molestan la vista")]
    [SerializeField] private int maxDroplets = 26;
    [SerializeField] private Vector2 dropletSpawnInterval = new Vector2(0.18f, 0.5f);
    [SerializeField] private Vector2 dropletSizeRange = new Vector2(18f, 54f);
    [SerializeField] private Vector2 dropletLifeRange = new Vector2(1.6f, 4.2f);
    [SerializeField] private Vector2 dropletAlphaRange = new Vector2(0.14f, 0.3f);
    [Tooltip("Cuánto se escurre hacia abajo mientras vive, en píxeles por segundo. Poco: una gota pegada al vidrio baja despacio y a los tirones, pero acá alcanza con que no esté perfectamente clavada.")]
    [SerializeField] private float dropletDrift = 7f;

    [Header("Velo general — el gris de que está lloviendo")]
    [SerializeField] private Color veilColor = new Color(0.45f, 0.6f, 0.8f, 0.12f);
    [SerializeField] private float fadeDuration = 0.8f;

    public static RainOverlay Instance { get; private set; }

    private class Drop
    {
        public RectTransform Rect;
        public Image Image;
        public float Speed;
        public float Life;
        public float MaxLife;
        public float Alpha;
        public bool Active;
    }

    private readonly List<Drop> streaks = new List<Drop>();
    private readonly List<Drop> droplets = new List<Drop>();

    private RectTransform root;
    private Image veil;

    private float streakTimer;
    private float dropletTimer;

    /// <summary>De 0 a 1. Sube al empezar la lluvia y baja al terminarla; todo
    /// lo que se dibuja se multiplica por esto, así la tormenta entra y sale sin
    /// un corte seco.</summary>
    private float intensity;
    private readonly HashSet<MonoBehaviour> rainOwners = new HashSet<MonoBehaviour>();

    /// <summary>Lo arma una sola vez y lo devuelve. Null si no hay Canvas —
    /// nunca revienta: una tormenta sin efecto visual sigue siendo una tormenta
    /// que moja el piso.</summary>
    public static RainOverlay Ensure()
    {
        if (Instance != null) return Instance;

        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null) return null;

        GameObject obj = new GameObject("LluviaEnPantalla", typeof(RectTransform));
        obj.transform.SetParent(canvasObj.transform, false);

        RainOverlay overlay = obj.AddComponent<RainOverlay>();
        overlay.Build();

        Instance = overlay;
        return overlay;
    }

    public void StartRain(MonoBehaviour owner)
    {
        rainOwners.Add(owner);
    }

    public void StopRain(MonoBehaviour owner)
    {
        rainOwners.Remove(owner);
    }

    private void Build()
    {
        root = (RectTransform)transform;
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;

        GameObject veilObj = new GameObject("Velo", typeof(RectTransform));
        veilObj.transform.SetParent(root, false);

        RectTransform veilRect = (RectTransform)veilObj.transform;
        veilRect.anchorMin = Vector2.zero;
        veilRect.anchorMax = Vector2.one;
        veilRect.offsetMin = Vector2.zero;
        veilRect.offsetMax = Vector2.zero;

        veil = veilObj.AddComponent<Image>();
        veil.color = new Color(veilColor.r, veilColor.g, veilColor.b, 0f);
        veil.raycastTarget = false;

        // Debajo de TODO el HUD. Ver el comentario de la clase.
        root.SetAsFirstSibling();
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        // La intensidad sube mientras llueve y baja cuando para. Cuando ya no
        // queda nada que mostrar, el objeto se queda quieto sin gastar nada.
        bool raining = rainOwners.Count > 0;
        float goal = raining ? 1f : 0f;
        intensity = Mathf.MoveTowards(intensity, goal, dt / Mathf.Max(0.05f, fadeDuration));

        Color c = veilColor;
        c.a = veilColor.a * intensity;
        veil.color = c;

        if (raining) SpawnOverTime(dt);

        MoveStreaks(dt);
        MoveDroplets(dt);
    }

    private void SpawnOverTime(float dt)
    {
        streakTimer -= dt;
        if (streakTimer <= 0f)
        {
            streakTimer = Random.Range(streakSpawnInterval.x, streakSpawnInterval.y);
            SpawnStreak();
        }

        dropletTimer -= dt;
        if (dropletTimer <= 0f)
        {
            dropletTimer = Random.Range(dropletSpawnInterval.x, dropletSpawnInterval.y);
            SpawnDroplet();
        }
    }

    private void SpawnStreak()
    {
        Drop drop = Take(streaks, maxStreaks, StreakSprite(), "Raya");
        if (drop == null) return;

        float width = root.rect.width;
        float height = root.rect.height;
        float length = Random.Range(streakLengthRange.x, streakLengthRange.y);

        drop.Rect.sizeDelta = new Vector2(streakWidth, length);
        drop.Rect.localRotation = Quaternion.Euler(0f, 0f, streakTiltDegrees);

        // Arranca por encima del borde de arriba, y a lo ancho con margen de
        // sobra a los costados: con la inclinación, una raya que naciera justo
        // en el borde entraría en diagonal y se vería aparecer de la nada.
        drop.Rect.anchoredPosition = new Vector2(
            Random.Range(-width * 0.2f, width * 1.2f),
            height + length);

        drop.Speed = Random.Range(streakSpeedRange.x, streakSpeedRange.y);
        drop.Alpha = Random.Range(streakAlphaRange.x, streakAlphaRange.y);
        drop.MaxLife = 0f;
        drop.Life = 0f;
    }

    private void SpawnDroplet()
    {
        Drop drop = Take(droplets, maxDroplets, DropletSprite(), "Gota");
        if (drop == null) return;

        float size = Random.Range(dropletSizeRange.x, dropletSizeRange.y);

        // Más alta que ancha, como una gota escurriéndose.
        drop.Rect.sizeDelta = new Vector2(size, size * Random.Range(1.1f, 1.5f));
        drop.Rect.localRotation = Quaternion.identity;
        drop.Rect.anchoredPosition = new Vector2(
            Random.Range(0f, root.rect.width),
            Random.Range(0f, root.rect.height));

        drop.MaxLife = Random.Range(dropletLifeRange.x, dropletLifeRange.y);
        drop.Life = drop.MaxLife;
        drop.Alpha = Random.Range(dropletAlphaRange.x, dropletAlphaRange.y);
        drop.Speed = dropletDrift;
    }

    private void MoveStreaks(float dt)
    {
        foreach (Drop drop in streaks)
        {
            if (!drop.Active) continue;

            Vector2 position = drop.Rect.anchoredPosition;
            position.y -= drop.Speed * dt;
            drop.Rect.anchoredPosition = position;

            SetAlpha(drop, drop.Alpha * intensity);

            if (position.y < -drop.Rect.sizeDelta.y) Release(drop);
        }
    }

    private void MoveDroplets(float dt)
    {
        foreach (Drop drop in droplets)
        {
            if (!drop.Active) continue;

            drop.Life -= dt;

            Vector2 position = drop.Rect.anchoredPosition;
            position.y -= drop.Speed * dt;
            drop.Rect.anchoredPosition = position;

            // Aparece y se va sin cortes: un cuarto de su vida entrando y un
            // cuarto saliendo. Una gota que aparece de golpe se lee como un
            // objeto, no como agua.
            float t = drop.MaxLife > 0f ? drop.Life / drop.MaxLife : 0f;
            float envelope = Mathf.Min(1f, Mathf.Min(t, 1f - t) * 4f);

            SetAlpha(drop, drop.Alpha * envelope * intensity);

            if (drop.Life <= 0f) Release(drop);
        }
    }

    private static void SetAlpha(Drop drop, float alpha)
    {
        Color color = drop.Image.color;
        color.a = alpha;
        drop.Image.color = color;
    }

    /// <summary>Saca uno apagado del pool, o crea uno nuevo si todavía no se
    /// llegó al tope. Mismo reciclado que `CatRainOverlay`: una tormenta puede
    /// durar diez segundos tirando gotas cada centésima, y crear y destruir
    /// mil Images en ese rato sería basura pura.</summary>
    private Drop Take(List<Drop> pool, int max, Sprite sprite, string name)
    {
        foreach (Drop existing in pool)
        {
            if (!existing.Active)
            {
                existing.Active = true;
                existing.Image.enabled = true;
                return existing;
            }
        }

        if (pool.Count >= max) return null;

        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(root, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 1f);

        Image image = obj.AddComponent<Image>();
        image.sprite = sprite;
        image.color = streakColor;
        image.raycastTarget = false;

        Drop drop = new Drop { Rect = rect, Image = image, Active = true };
        pool.Add(drop);

        return drop;
    }

    private static void Release(Drop drop)
    {
        drop.Active = false;
        drop.Image.enabled = false;
    }

    // ------------------------------------------------------------- los dibujos

    private static Sprite streakSprite;
    private static Sprite dropletSprite;

    /// <summary>Un píxel blanco estirado: la raya la da el `sizeDelta`, no la
    /// textura.</summary>
    private static Sprite StreakSprite()
    {
        if (streakSprite != null) return streakSprite;

        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();

        streakSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        return streakSprite;
    }

    /// <summary>La gota del lente: un disco con el borde MÁS marcado que el
    /// centro. Es lo que la hace leer como una lente de agua en vez de como una
    /// mancha — en una gota real lo que se ve es el borde, porque ahí es donde
    /// la curvatura desvía la luz.</summary>
    private static Sprite DropletSprite()
    {
        if (dropletSprite != null) return dropletSprite;

        const int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float radius = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - radius;
                float dy = y + 0.5f - radius;
                float distance = Mathf.Sqrt(dx * dx + dy * dy) / radius;

                if (distance > 1f)
                {
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0f));
                    continue;
                }

                // Centro casi transparente, borde opaco.
                float alpha = Mathf.Lerp(0.15f, 1f, Mathf.Pow(distance, 2.5f));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();

        dropletSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        return dropletSprite;
    }
}
