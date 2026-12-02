using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Lluvia de CONFETI con forma de cabecita de gato por toda la pantalla
/// mientras un gato liberado te acompaña (ver `LuckyCatBuff`) — la fiesta
/// visual de "el gato está feliz de que lo soltaste".
///
/// Las tres reglas que lo hacen leer como confeti y no como gatos cayendo:
/// muchos y chicos (`maxConcurrent` alto con `sizeRange` bajo), caída PURO
/// VERTICAL (sin deriva lateral) y SIN ROTACIÓN — a este tamaño una cabecita
/// girando deja de leerse como ícono y se ve como una mancha de color.
///
/// Se arma sola, por código, como PRIMER hijo del Canvas
/// (`SetAsFirstSibling`): así queda sobre el mundo pero DEBAJO de todo el
/// HUD, que es lo único que no se puede tapar — con la lluvia encima de los
/// números de vida y monedas la pantalla se vuelve ilegible justo cuando el
/// jugador tiene más poder y más ganas de mirarla.
///
/// Los gatitos se reciclan (`pool`): se crean una sola vez hasta
/// `maxConcurrent` y después se reusan apagándolos y prendiéndolos, en vez de
/// Instantiate/Destroy cada medio segundo durante hasta 3 minutos seguidos.
///
/// Todo corre con `Time.unscaledDeltaTime`, igual que los carteles (ver
/// `ScreenBannerFactory`): si algo pausa el juego, la lluvia sigue viéndose
/// bien en vez de congelarse a media caída.
/// </summary>
public class CatRainOverlay : MonoBehaviour
{
    [Header("Cuántas cabecitas y cada cuánto caen")]
    [Tooltip("Muchas y chiquitas: la idea es que se lea como confeti de fiesta, no como gatos cayendo del cielo. El pool se crea una sola vez hasta este número y después se recicla.")]
    [SerializeField] private int maxConcurrent = 90;
    [SerializeField] private Vector2 spawnInterval = new Vector2(0.015f, 0.05f);

    [Header("Caída — puro vertical, sin giro (ver el comentario de la clase)")]
    [SerializeField] private Vector2 fallSpeedRange = new Vector2(110f, 300f);
    [SerializeField] private Vector2 sizeRange = new Vector2(11f, 24f);
    [SerializeField] private Vector2 alphaRange = new Vector2(0.3f, 0.7f);

    [Header("Colores con los que se tiñen (encima de la paleta del sprite)")]
    [SerializeField] private Color[] tints =
    {
        new Color(1f, 0.45f, 0.65f),
        new Color(0.5f, 0.8f, 1f),
        new Color(1f, 0.85f, 0.4f),
        new Color(0.65f, 1f, 0.6f),
        new Color(0.8f, 0.6f, 1f),
        new Color(1f, 0.65f, 0.4f),
        new Color(0.4f, 1f, 0.9f),
        new Color(0.95f, 1f, 0.45f)
    };

    [Header("Pulso: el fogonazo de color cuando el gato te cambia los poderes")]
    [SerializeField] private float pulseDuration = 0.35f;
    [SerializeField] private float pulseAlpha = 0.16f;

    public static CatRainOverlay Instance { get; private set; }

    private class RainCat
    {
        public RectTransform Rect;
        public Image Image;
        public float FallSpeed;
        public float Alpha;
        public bool Falling;
    }

    private readonly List<RainCat> pool = new List<RainCat>();
    private RectTransform root;
    private Image flash;
    private float spawnTimer;
    private float pulseTimer;
    private float canvasHeight = 720f;
    private float canvasWidth = 1280f;

    /// <summary>Lo crea quien lo necesite la primera vez (ver
    /// `TrappedCat.Free`) — no hace falta ponerlo a mano en la escena.</summary>
    public static CatRainOverlay Ensure()
    {
        if (Instance != null) return Instance;

        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null) return null;

        // Con typeof(RectTransform) en el constructor, igual que
        // `ScreenBannerFactory.CreateUIObject` — un GameObject recién creado
        // trae un Transform común, y meterlo a un Canvas sin RectTransform
        // deja el objeto sin layout de UI.
        GameObject obj = new GameObject("CatRainOverlay", typeof(RectTransform));
        obj.transform.SetParent(canvasObj.transform, false);

        CatRainOverlay overlay = obj.AddComponent<CatRainOverlay>();
        overlay.Build();

        return overlay;
    }

    private void Awake()
    {
        Instance = this;
    }

    private void Build()
    {
        root = transform as RectTransform;
        if (root == null) return;

        // Estirado a toda la pantalla, sin bloquear clics de nada (el jugador
        // tiene que poder seguir usando la Tienda y el HUD con la lluvia
        // encima).
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;

        CanvasGroup group = gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        GameObject flashObj = new GameObject("CatFlash", typeof(RectTransform));
        flashObj.transform.SetParent(transform, false);
        RectTransform flashRect = (RectTransform)flashObj.transform;
        flashRect.anchorMin = Vector2.zero;
        flashRect.anchorMax = Vector2.one;
        flashRect.offsetMin = Vector2.zero;
        flashRect.offsetMax = Vector2.zero;
        flash = flashObj.AddComponent<Image>();
        flash.raycastTarget = false;
        flash.color = new Color(1f, 0.6f, 0.8f, 0f);

        transform.SetAsFirstSibling();

        RefreshCanvasSize();
        gameObject.SetActive(false);
    }

    private void RefreshCanvasSize()
    {
        RectTransform parentRect = transform.parent as RectTransform;
        if (parentRect == null) return;

        Rect r = parentRect.rect;
        if (r.width > 1f) canvasWidth = r.width;
        if (r.height > 1f) canvasHeight = r.height;
    }

    /// <summary>Prende la lluvia. Idempotente — llamarla con la lluvia ya
    /// prendida no hace nada raro, solo refresca el tamaño del Canvas (que
    /// puede haber cambiado si el jugador cambió la resolución).</summary>
    public void StartRain()
    {
        gameObject.SetActive(true);
        RefreshCanvasSize();
    }

    /// <summary>Fogonazo corto de color — lo dispara `LuckyCatBuff` cada vez
    /// que te cambia los stats o las habilidades, para que el cambio se VEA y
    /// no solo se sienta en los números.</summary>
    public void Pulse()
    {
        if (!gameObject.activeSelf) return;

        pulseTimer = pulseDuration;

        if (flash != null && tints.Length > 0)
        {
            Color tint = tints[Random.Range(0, tints.Length)];
            flash.color = new Color(tint.r, tint.g, tint.b, pulseAlpha);
        }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        // La lluvia se apaga sola cuando se termina el modo gatito, pero no
        // de golpe: deja de spawnear y espera a que los que están en el aire
        // terminen de caer, así no desaparecen 26 gatitos a la vez.
        bool raining = LuckyCatBuff.Active;

        if (raining)
        {
            spawnTimer -= dt;
            if (spawnTimer <= 0f)
            {
                SpawnOne();
                spawnTimer = Random.Range(spawnInterval.x, spawnInterval.y);
            }
        }

        bool anyFalling = false;
        for (int i = 0; i < pool.Count; i++)
        {
            RainCat cat = pool[i];
            if (!cat.Falling) continue;

            anyFalling = true;

            // Solo Y: la caída es puro vertical, como confeti soltado desde
            // arriba. Ni deriva lateral ni rotación — con las cabecitas
            // girando no se leían como íconos de gato, se leían como manchas.
            Vector2 pos = cat.Rect.anchoredPosition;
            pos.y -= cat.FallSpeed * dt;
            cat.Rect.anchoredPosition = pos;

            // Se desvanecen en el último tramo de la caída, así no se cortan
            // de golpe al llegar al borde de abajo.
            float fade = Mathf.Clamp01((pos.y + canvasHeight * 0.5f) / (canvasHeight * 0.35f));
            Color c = cat.Image.color;
            cat.Image.color = new Color(c.r, c.g, c.b, cat.Alpha * fade);

            if (pos.y < -canvasHeight * 0.5f - 80f) Recycle(cat);
        }

        if (pulseTimer > 0f)
        {
            pulseTimer -= dt;
            if (flash != null)
            {
                Color c = flash.color;
                float t = Mathf.Clamp01(pulseTimer / pulseDuration);
                flash.color = new Color(c.r, c.g, c.b, pulseAlpha * t);
            }
        }
        else if (flash != null && flash.color.a > 0f)
        {
            Color c = flash.color;
            flash.color = new Color(c.r, c.g, c.b, 0f);
        }

        if (!raining && !anyFalling) gameObject.SetActive(false);
    }

    private void SpawnOne()
    {
        RainCat cat = GetFree();
        if (cat == null) return;

        float size = Random.Range(sizeRange.x, sizeRange.y);
        cat.Rect.sizeDelta = new Vector2(size, size);

        // Arranca justo arriba del borde visible, en cualquier X.
        cat.Rect.anchoredPosition = new Vector2(
            Random.Range(-canvasWidth * 0.5f, canvasWidth * 0.5f),
            canvasHeight * 0.5f + size);

        // La cabecita es blanca a propósito (ver `CatSpriteFactory.HeadIcon`),
        // así el tinte le da el color del confeti sin generar un sprite por
        // color.
        cat.Image.sprite = CatSpriteFactory.HeadIcon;

        Color tint = tints.Length > 0 ? tints[Random.Range(0, tints.Length)] : Color.white;
        cat.Alpha = Random.Range(alphaRange.x, alphaRange.y);
        cat.Image.color = new Color(tint.r, tint.g, tint.b, cat.Alpha);

        cat.FallSpeed = Random.Range(fallSpeedRange.x, fallSpeedRange.y);

        cat.Falling = true;
        cat.Rect.gameObject.SetActive(true);
    }

    private RainCat GetFree()
    {
        for (int i = 0; i < pool.Count; i++)
        {
            if (!pool[i].Falling) return pool[i];
        }

        if (pool.Count >= maxConcurrent) return null;

        GameObject obj = new GameObject("RainCat", typeof(RectTransform));
        obj.transform.SetParent(transform, false);

        RainCat cat = new RainCat();
        cat.Rect = (RectTransform)obj.transform;
        cat.Rect.anchorMin = new Vector2(0.5f, 0.5f);
        cat.Rect.anchorMax = new Vector2(0.5f, 0.5f);
        cat.Rect.pivot = new Vector2(0.5f, 0.5f);

        cat.Image = obj.AddComponent<Image>();
        cat.Image.raycastTarget = false;
        cat.Image.preserveAspect = true;

        pool.Add(cat);
        return cat;
    }

    private void Recycle(RainCat cat)
    {
        cat.Falling = false;
        cat.Rect.gameObject.SetActive(false);
    }
}
