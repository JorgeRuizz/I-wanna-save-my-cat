using System.Collections;
using UnityEngine;

/// <summary>
/// Habilidad especial PASIVA "Dagas Arrojadizas" — una vez desbloqueada, cada
/// cierto tiempo se lanzan SOLAS (sin que el jugador tenga que apretar nada)
/// de 2 a 3 dagas seguidas hacia donde apunta el mouse (no apunta a ningún
/// goblin en particular, y tampoco usa hacia dónde está mirando el sprite —
/// apuntar con el sprite se sentía raro, mismo `GetAimDirection()` que ya
/// usan el arco y la daga manual), una tras de otra con un pequeño retraso
/// al azar entre cada una (no todas exactamente juntas, ni siempre con el
/// mismo ritmo) — como un segundo golpe de la Daga Automática, pero a
/// distancia en vez de cuerpo a cuerpo.
///
/// Cada daga vuela en línea recta a alta velocidad en esa dirección fija
/// (no persigue, no se curva) y se incrusta en el primer goblin que toque —
/// un solo golpe por daga, se destruye ahí mismo. A diferencia del resto de
/// las habilidades a distancia, esta SÍ choca contra obstáculos/paredes
/// (capa `Obstacle Layer Mask`, por defecto la capa "Obstacles") y se
/// destruye ahí también, sin hacer daño. Si no choca con nada, sigue
/// derecho hasta perderse de rango.
///
/// Mejora propia en la Tienda de Habilidades — UN solo botón, 5 niveles
/// (`PlayerProgress.ThrowingDaggersUpgradePurchases`), sin tocar el daño
/// (ese sigue en "Daño Distancia" de la tienda general):
/// - Niveles 1, 3 y 4: cooldown y velocidad de vuelo suben JUNTOS.
/// - Niveles 1 y 3, además: intervalo entre dagas de un mismo lanzamiento
///   baja junto con cooldown/velocidad (no sigue bajando en el nivel 4).
/// - Nivel 4, además: distancia máxima +30% y radio de golpe +25%.
/// - Nivel 2: +1 daga por lanzamiento. Nivel 5: +2 dagas más.
/// Ver GetEffectiveCooldown/GetVelocityMultiplier/GetIntervalMultiplier/
/// GetMaxTravelDistance/GetHitDetectRadius/GetDaggerCountBonus.
/// </summary>
public class ThrowingDaggersAbility : MonoBehaviour
{
    [Header("Cooldown entre lanzamientos (mejora propia \"Dagas Arrojadizas\" en la Tienda de Habilidades — ya NO depende de \"Carga Flecha\")")]
    [SerializeField] private float throwCooldown = 2.5f;

    [Header("De 2 a 3 dagas seguidas por lanzamiento, misma dirección, con un retraso al azar entre cada una")]
    [SerializeField] private int minDaggersPerThrow = 2;
    [SerializeField] private int maxDaggersPerThrow = 3;
    [SerializeField] private float minIntervalBetweenDaggers = 0.05f;
    [SerializeField] private float maxIntervalBetweenDaggers = 0.15f;

    [Header("Vuelo (línea recta a alta velocidad — no persigue, un solo impacto la destruye)")]
    [SerializeField] private float daggerSpeed = 14f;
    [SerializeField] private float maxTravelDistance = 10f;
    [SerializeField] private float spinDegreesPerSecond = 720f;

    [Header("Impacto (un solo golpe por daga, se incrusta y se destruye en el primer goblin que toque)")]
    [SerializeField] private float hitDetectRadius = 0.3f;
    [SerializeField] private int minDamage = 2;
    [SerializeField] private int maxDamage = 4;

    [Header("Mejora propia \"Dagas Arrojadizas\" en la Tienda de Habilidades (tope 5, un solo botón — ver resumen de la clase arriba)")]
    [Tooltip("Cooldown y velocidad de vuelo suben juntos en los niveles 1, 3 y 4 de la mejora.")]
    [SerializeField] private float cooldownReductionPerStep = 0.15f;
    [SerializeField] private float velocityBonusPerStep = 0.2f;
    [Tooltip("El intervalo entre dagas de un mismo lanzamiento baja junto con cooldown/velocidad, pero solo en los niveles 1 y 3 (no sigue bajando en el 4).")]
    [SerializeField] private float intervalReductionPerStep = 0.4f;
    [Tooltip("Se suman una sola vez al llegar al nivel 4 de la mejora.")]
    [SerializeField] private float maxTravelDistanceBonusAtLevel4 = 0.3f;
    [SerializeField] private float hitDetectRadiusBonusAtLevel4 = 0.25f;
    [Tooltip("Dagas extra por lanzamiento (a min y max): +1 en el nivel 2, +2 más en el nivel 5.")]
    [SerializeField] private int daggerCountBonusAtLevel2 = 1;
    [SerializeField] private int daggerCountBonusAtLevel5 = 2;

    [Header("A diferencia del resto de las habilidades a distancia, esta SÍ choca contra obstáculos/paredes")]
    [SerializeField] private LayerMask obstacleLayerMask = 1 << 8; // capa "Obstacles" por defecto

    [Header("Pega más fuerte con cada nivel comprado de \"Daño Distancia\" en la tienda (no depende de la ronda)")]
    [SerializeField] private float damagePerRangedLevelBonus = 0.245f;

    [Header("Visual")]
    [SerializeField] private Sprite daggerSprite;
    [SerializeField] private float daggerScale = 0.4f;

    [Header("Chispazo metálico al impactar")]
    [SerializeField] private Color sparkColor = new Color(0.9f, 0.92f, 0.95f);
    [SerializeField] private int sparkCount = 6;
    [SerializeField] private float sparkSize = 0.1f;
    [SerializeField] private float sparkLifetime = 0.18f;

    [Header("Indicador en el HUD (solo ícono, sin selección — es pasiva, siempre está activa sola)")]
    [SerializeField] private GameObject daggersHudRow;

    private float cooldownTimer;

    private void Update()
    {
        if (daggersHudRow != null) daggersHudRow.SetActive(PlayerProgress.ThrowingDaggersUnlocked);

        if (!PlayerProgress.ThrowingDaggersUnlocked) return;

        // La partida todavia no empezo: ver `AbilityAutoFire`.
        if (AbilityAutoFire.Paused) return;

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer > 0f) return;

        cooldownTimer = GetEffectiveCooldown();

        Vector2 origin = transform.position;
        Vector2 dir = GetAimDirection();

        StartCoroutine(ThrowSequenceRoutine(origin, dir, false));

        // Habilidad "Sombra" (ver ShadowCloneAbility): la misma tanda de
        // dagas, saliendo de ella y hacia el lado contrario al que apuntás.
        // Tira sus PROPIAS cuentas al azar (cuántas dagas y con qué retrasos,
        // ver ThrowSequenceRoutine), así que no es un calco exacto de la tuya.
        if (ShadowClone.Active && (!ShadowClone.DefensiveMode || (Time.timeScale > 0f && ShadowClone.HasDefensiveTarget))
            && (!ShadowClone.DefensiveMode || (!ShadowClone.DefensiveShouldPreferArrow && !ShadowClone.SpecialAttackStartedThisFrame)))
        {
            ShadowClone.NotifySpecialAttack();
            Vector2 shadowDir = ShadowClone.DefensiveMode ? ShadowClone.DefensiveAimDirection : ShadowClone.Mirror(dir);
            StartCoroutine(ThrowSequenceRoutine(ShadowClone.Position, shadowDir, true));
        }
    }

    /// <summary>Mismo criterio que el arco y la daga manual: apunta hacia
    /// donde está el mouse en el mundo, no hacia donde "mira" el sprite —
    /// apuntar con la dirección del sprite se sentía raro/impreciso.</summary>
    private Vector2 GetAimDirection()
    {
        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 dir = (Vector2)mouseWorld - (Vector2)transform.position;
        return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.down;
    }

    /// <summary>Cuántos de los 3 niveles "de cooldown/velocidad" (1, 3 y 4)
    /// ya están comprados — el mismo conteo alimenta cooldown y velocidad,
    /// así suben siempre JUNTOS.</summary>
    private int GetCooldownVelocitySteps()
    {
        int level = PlayerProgress.ThrowingDaggersUpgradePurchases;
        int steps = 0;
        if (level >= 1) steps++;
        if (level >= 3) steps++;
        if (level >= 4) steps++;
        return steps;
    }

    private float GetEffectiveCooldown()
    {
        return throwCooldown / (1f + GetCooldownVelocitySteps() * cooldownReductionPerStep);
    }

    private float GetVelocityMultiplier()
    {
        return 1f + GetCooldownVelocitySteps() * velocityBonusPerStep;
    }

    /// <summary>Solo cuenta los niveles 1 y 3 (a diferencia de cooldown/
    /// velocidad, el intervalo no sigue bajando en el nivel 4 — ahí entran
    /// distancia/radio en su lugar).</summary>
    private float GetIntervalMultiplier()
    {
        int level = PlayerProgress.ThrowingDaggersUpgradePurchases;
        int steps = 0;
        if (level >= 1) steps++;
        if (level >= 3) steps++;
        return 1f / (1f + steps * intervalReductionPerStep);
    }

    /// <summary>+30% una sola vez, al llegar al nivel 4 de la mejora.</summary>
    private float GetMaxTravelDistance()
    {
        bool boosted = PlayerProgress.ThrowingDaggersUpgradePurchases >= 4;
        return boosted ? maxTravelDistance * (1f + maxTravelDistanceBonusAtLevel4) : maxTravelDistance;
    }

    /// <summary>+25% una sola vez, al llegar al nivel 4 de la mejora.</summary>
    private float GetHitDetectRadius()
    {
        bool boosted = PlayerProgress.ThrowingDaggersUpgradePurchases >= 4;
        return boosted ? hitDetectRadius * (1f + hitDetectRadiusBonusAtLevel4) : hitDetectRadius;
    }

    /// <summary>+1 en el nivel 2, +2 más en el nivel 5 (a min y max).</summary>
    private int GetDaggerCountBonus()
    {
        int level = PlayerProgress.ThrowingDaggersUpgradePurchases;
        int bonus = 0;
        if (level >= 2) bonus += daggerCountBonusAtLevel2;
        if (level >= 5) bonus += daggerCountBonusAtLevel5;
        return bonus;
    }

    private IEnumerator ThrowSequenceRoutine(Vector2 origin, Vector2 dir, bool shadow)
    {
        int bonus = GetDaggerCountBonus();
        int count = Random.Range(minDaggersPerThrow + bonus, maxDaggersPerThrow + bonus + 1);
        float velocityMultiplier = GetVelocityMultiplier();
        float intervalMultiplier = GetIntervalMultiplier();
        float effMaxTravelDistance = GetMaxTravelDistance();
        float effHitDetectRadius = GetHitDetectRadius();

        for (int i = 0; i < count; i++)
        {
            StartCoroutine(SingleDaggerRoutine(origin, dir, velocityMultiplier, effMaxTravelDistance, effHitDetectRadius, shadow));

            if (i < count - 1)
            {
                yield return new WaitForSeconds(Random.Range(minIntervalBetweenDaggers, maxIntervalBetweenDaggers) * intervalMultiplier);
            }
        }
    }

    private IEnumerator SingleDaggerRoutine(Vector2 origin, Vector2 dir, float velocityMultiplier, float maxTravelDistance, float hitDetectRadius, bool shadow)
    {
        GameObject go = CreateDaggerVisual(shadow);
        go.transform.position = origin;
        go.transform.right = dir;

        Color spark = shadow ? ShadowClone.Darken(sparkColor) : sparkColor;
        float speed = daggerSpeed * velocityMultiplier;
        float traveled = 0f;
        while (traveled < maxTravelDistance)
        {
            traveled += speed * Time.deltaTime;
            Vector2 pos = origin + dir * traveled;
            go.transform.position = pos;
            go.transform.Rotate(0f, 0f, spinDegreesPerSecond * Time.deltaTime);

            Health hitGoblin = FindGoblinAt(pos, hitDetectRadius);
            if (hitGoblin != null)
            {
                Destroy(go);
                DealDamage(pos, hitGoblin, spark, shadow);
                yield break;
            }

            if (Physics2D.OverlapCircle(pos, hitDetectRadius, obstacleLayerMask) != null)
            {
                Destroy(go);
                ArrowFx.Burst(pos, Mathf.Max(1, sparkCount / 2), spark, sparkSize * 0.7f, sparkLifetime * 0.7f, 0.03f);
                yield break;
            }

            yield return null;
        }

        // No chocó con nada: se pierde de rango sin impactar.
        Destroy(go);
    }

    private void DealDamage(Vector2 position, Health health, Color spark, bool shadow)
    {
        if (health.CurrentHealth <= 0) return;

        float multiplier = 1f + PlayerProgress.DamagePurchases * damagePerRangedLevelBonus;
        if (shadow) multiplier *= ShadowClone.DamageMultiplier;
        int baseDamage = Mathf.Max(1, Mathf.RoundToInt(Random.Range(minDamage, maxDamage + 1) * multiplier));
        int damage = CritSystem.Roll(baseDamage, out bool isCrit);
        health.TakeDamage(damage, position, "Daga Arrojadiza", isCrit: isCrit);
        FreezeOnHitSystem.TryApply(health);

        ArrowFx.Burst(position, sparkCount, spark, sparkSize, sparkLifetime, 0.05f);
    }

    private Health FindGoblinAt(Vector2 position, float hitDetectRadius)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(position, hitDetectRadius);
        foreach (Collider2D hit in hits)
        {
            Health health = EnemyTargeting.GetHealth(hit);
            if (health == null) continue;

            return health;
        }

        return null;
    }

    private GameObject CreateDaggerVisual(bool shadow)
    {
        GameObject go = new GameObject(shadow ? "DagaArrojadizaSombra" : "DagaArrojadiza");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = daggerSprite != null ? daggerSprite : GetFallbackDaggerSprite();
        sr.sortingOrder = 6;
        go.transform.localScale = Vector3.one * daggerScale;
        if (shadow) ShadowClone.Tint(go);
        return go;
    }

    private static Sprite fallbackDaggerSprite;

    /// <summary>Silueta de daga generada por código (hoja tipo "hoja de
    /// planta" apuntada arriba + guarda + mango envuelto), mismo truco que
    /// el meteorito/hacha de las otras habilidades, para no bloquear el
    /// desarrollo mientras no haya un sprite propio asignado.</summary>
    /// <summary>El dibujo de la daga, para quien lo necesite sin tener este
    /// componente a mano. Lo usa la daga de apuntado del minijuego del libro
    /// (ver `AbilityBookDagger`): dibujar una segunda daga habría sido tener
    /// dos que se desincronizan el día que alguien retoque una.</summary>
    public static Sprite DaggerSprite => GetFallbackDaggerSprite();

    private static Sprite GetFallbackDaggerSprite()
    {
        if (fallbackDaggerSprite != null) return fallbackDaggerSprite;

        const int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        Color clear = new Color(0f, 0f, 0f, 0f);
        Color bladeLight = new Color(0.95f, 0.96f, 0.99f);
        Color bladeMid = new Color(0.74f, 0.77f, 0.83f);
        Color bladeDark = new Color(0.48f, 0.51f, 0.57f);
        Color groove = new Color(0.38f, 0.41f, 0.47f);
        Color guard = new Color(0.72f, 0.60f, 0.28f);
        Color guardDark = new Color(0.47f, 0.38f, 0.17f);
        Color hilt = new Color(0.34f, 0.17f, 0.12f);
        Color wrap = new Color(0.21f, 0.10f, 0.08f);
        Color outline = new Color(0.04f, 0.03f, 0.04f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++) tex.SetPixel(x, y, clear);
        }

        int cx = size / 2;

        // ====================== LA HOJA ES LARGA Y RECTA ======================
        //
        // Antes el ancho salía de `maxHalfWidth * sin(PI * frac)`: una curva
        // que es MÁS ANCHA EN EL MEDIO y termina en punta por los dos lados.
        // Eso dibuja una hoja de planta, y a 9 píxeles de ancho se leía como
        // una "C" — que es exactamente el reporte.
        //
        // Una daga es al revés: ancho CONSTANTE y angosto casi todo el largo,
        // y el afilado solo en los últimos píxeles. Por eso el ancho acá es un
        // número fijo y el seno desapareció.
        const int bladeBottom = 12;
        const int bladeTop = 30;
        const int tipLength = 6;
        const int bladeHalf = 2;

        for (int y = bladeBottom; y <= bladeTop; y++)
        {
            int half = bladeHalf;

            if (y > bladeTop - tipLength)
            {
                float t = (y - (bladeTop - tipLength)) / (float)tipLength;
                half = Mathf.Max(0, Mathf.RoundToInt(bladeHalf * (1f - t)));
            }

            for (int x = cx - half; x <= cx + half; x++)
            {
                int d = Mathf.Abs(x - cx);

                Color c;
                if (half > 0 && d == 0 && y < bladeTop - 2) c = groove;
                else if (half > 0 && d >= half) c = x > cx ? bladeDark : bladeLight;
                else c = bladeMid;

                tex.SetPixel(x, y, c);
            }
        }

        // La guarda: ancha y corta. Es el contraste que separa la hoja del
        // mango, y sin ella una hoja angosta se lee como un clavo.
        for (int x = cx - 5; x <= cx + 5; x++)
        {
            tex.SetPixel(x, 11, guard);
            tex.SetPixel(x, 10, guardDark);
        }

        // El mango, con vendaje.
        for (int y = 4; y < 10; y++)
        {
            for (int x = cx - 1; x <= cx + 1; x++)
            {
                tex.SetPixel(x, y, y % 2 == 0 ? wrap : hilt);
            }
        }

        // El pomo.
        for (int x = cx - 2; x <= cx + 2; x++) tex.SetPixel(x, 3, guard);
        tex.SetPixel(cx - 2, 3, guardDark);
        tex.SetPixel(cx + 2, 3, guardDark);

        // El contorno, al final: es lo que la hace legible girando sobre
        // cualquier fondo.
        Outline(tex, size, outline);

        tex.filterMode = FilterMode.Point;
        tex.Apply();

        fallbackDaggerSprite = Sprite.Create(tex, new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f), size);
        return fallbackDaggerSprite;
    }

    /// <summary>Borde negro de 1px calcado a la silueta. Se escribe acá y no
    /// se reusa `ProceduralSpriteUtils.ApplyOutline` porque esa trabaja sobre
    /// texturas cuadradas de sprite de enemigo y toma el tamaño de otra forma;
    /// la cuenta es la misma.</summary>
    private static void Outline(Texture2D tex, int size, Color outlineColor)
    {
        Color[] original = tex.GetPixels();

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (original[y * size + x].a > 0.01f) continue;

                bool touches = false;

                for (int dy = -1; dy <= 1 && !touches; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx;
                        int ny = y + dy;

                        if (nx < 0 || ny < 0 || nx >= size || ny >= size) continue;
                        if (original[ny * size + nx].a <= 0.01f) continue;

                        touches = true;
                        break;
                    }
                }

                if (touches) tex.SetPixel(x, y, outlineColor);
            }
        }
    }
}
