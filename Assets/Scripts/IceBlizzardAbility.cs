using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Habilidad especial ACTIVA "Ventisca Helada" — igual que la Lluvia de
/// Meteoros: el jugador la activa a mano con una tecla, con cooldown pero
/// usos infinitos. Al activarla, todos los goblins que estén en ese momento
/// dentro de un radio alrededor del jugador (el centro se fija al activar,
/// igual que la Lluvia de Meteoros) empiezan a congelarse.
///
/// A diferencia de un congelamiento instantáneo, es GRADUAL: durante
/// "Freeze Ramp Duration" (3s por defecto) van caminando cada vez más
/// lento, hasta quedar completamente inmóviles (no se mueven NI atacan) por
/// "Freeze Hold Duration", y después se descongelan solos y vuelven a la
/// normalidad. El progreso también se ve en el sprite: se va tiñendo de
/// celeste/blanco a medida que se congela (mismo mecanismo que el flash
/// rojo al recibir un golpe, ver HitFeedback.SetFreezeAmount).
///
/// El efecto en sí lo aplica GoblinAI.ApplyFreeze(...) — esta clase solo
/// decide A QUIÉN se lo aplica (todos los goblins vivos en el radio al
/// momento de activar) y dibuja el efecto visual (neblina helada de fondo +
/// copos de nieve a la deriva), sin volver a chequear el radio después.
///
/// Mejora propia en la Tienda de Habilidades — UN solo botón, 5 niveles
/// (`PlayerProgress.IceBlizzardUpgradePurchases`). No hace daño, así que
/// acá no aplica la regla de "el daño se queda en la stat general":
/// - Niveles 1 y 3: cooldown y rampa de congelamiento (qué tan rápido
///   quedan inmóviles) bajan JUNTOS en el mismo nivel.
/// - Nivel 4: tiempo congelado +40%.
/// - Nivel 2 y 5: +25% de radio cada uno (acum. +50% al nivel 5). El nivel
///   5, además, suma otro +10% de tiempo congelado.
/// Ver GetEffectiveCooldown/GetFreezeRampDuration/GetFreezeHoldDuration/
/// GetRadius.
/// </summary>
public class IceBlizzardAbility : MonoBehaviour
{
    [Header("Activación (tecla propia, cooldown, usos infinitos)")]
    [SerializeField] private KeyCode activationKey = KeyCode.F;
    [SerializeField] private float cooldown = 14f;

    [Header("Rango (centrado en el jugador, fijo al activar)")]
    [SerializeField] private float radius = 6f;

    [Header("Congelamiento (cuánto tardan en quedar completamente inmóviles, y cuánto se quedan así)")]
    [SerializeField] private float freezeRampDuration = 3f;
    [SerializeField] private float freezeHoldDuration = 2.5f;

    [Header("Mejora propia \"Ventisca Helada\" en la Tienda de Habilidades (tope 5, un solo botón — ver resumen de la clase arriba)")]
    [Tooltip("Cooldown y rampa de congelamiento bajan juntos en los niveles 1 y 3 de la mejora.")]
    [SerializeField] private float cooldownReductionPerStep = 0.15f;
    [SerializeField] private float rampReductionPerStep = 0.2f;
    [Tooltip("Se suma una sola vez al llegar al nivel 4 de la mejora.")]
    [SerializeField] private float holdDurationBonusAtLevel4 = 0.4f;
    [Tooltip("Se suma una sola vez más al llegar al nivel 5 de la mejora (además del bono del nivel 4).")]
    [SerializeField] private float holdDurationBonusAtLevel5 = 0.1f;
    [Tooltip("Radio extra: +25% en el nivel 2, +25% más en el nivel 5 (acum. +50%).")]
    [SerializeField] private float radiusBonusPerBigLevel = 0.25f;

    [Header("Visual: neblina helada de fondo (cubre todo el radio mientras dura la rampa)")]
    [SerializeField] private Color fogColor = new Color(0.55f, 0.8f, 1f, 0.16f);
    [SerializeField] private float fogFadeInDuration = 0.4f;
    [SerializeField] private float fogFadeOutDuration = 0.6f;

    [Header("Visual: copos de nieve a la deriva (viento)")]
    [SerializeField] private float snowflakesPerSecond = 26f;
    [SerializeField] private Color snowflakeColor = new Color(0.85f, 0.95f, 1f);
    [SerializeField] private float snowflakeMinSize = 0.06f;
    [SerializeField] private float snowflakeMaxSize = 0.14f;
    [SerializeField] private float snowflakeLifetime = 0.9f;
    [SerializeField] private Vector2 windDirection = new Vector2(-0.4f, -1f);
    [SerializeField] private float snowflakeSpeed = 1.3f;

    [Header("HUD (ícono siempre visible una vez desbloqueada + barra de cooldown, ambos opcionales)")]
    [SerializeField] private GameObject blizzardHudRow;
    [SerializeField] private Image cooldownFillImage;

    private float cooldownTimer;

    private void Update()
    {
        bool unlocked = PlayerProgress.IceBlizzardUnlocked;
        if (blizzardHudRow != null) blizzardHudRow.SetActive(unlocked);
        if (!unlocked) return;

        // La partida todavia no empezo: ver `AbilityAutoFire`.
        if (AbilityAutoFire.Paused) return;

        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

        if (cooldownFillImage != null)
        {
            // Igual que la Lluvia de Meteoros: llena (100%) = lista, vacía (0%) = recién usada.
            float effCooldown = GetEffectiveCooldown();
            cooldownFillImage.fillAmount = effCooldown > 0f ? Mathf.Clamp01(1f - cooldownTimer / effCooldown) : 1f;
        }

        if (PlayerInputLock.Allows && Input.GetKeyDown(activationKey))
        {
            TryActivate();
        }
    }

    /// <summary>Cuántos de los 2 niveles "de cooldown/rampa" (1 y 3) ya
    /// están comprados — el mismo conteo alimenta tanto el cooldown como la
    /// rampa, así bajan siempre JUNTOS en los mismos niveles.</summary>
    private int GetCooldownRampSteps()
    {
        int level = PlayerProgress.IceBlizzardUpgradePurchases;
        int steps = 0;
        if (level >= 1) steps++;
        if (level >= 3) steps++;
        return steps;
    }

    private float GetEffectiveCooldown()
    {
        return cooldown / (1f + GetCooldownRampSteps() * cooldownReductionPerStep);
    }

    private float GetFreezeRampDuration()
    {
        return freezeRampDuration / (1f + GetCooldownRampSteps() * rampReductionPerStep);
    }

    /// <summary>+40% al llegar al nivel 4, +10% más al llegar al nivel 5
    /// (ambos se suman si ya estás en el 5).</summary>
    private float GetFreezeHoldDuration()
    {
        int level = PlayerProgress.IceBlizzardUpgradePurchases;
        float bonus = 0f;
        if (level >= 4) bonus += holdDurationBonusAtLevel4;
        if (level >= 5) bonus += holdDurationBonusAtLevel5;
        return freezeHoldDuration * (1f + bonus);
    }

    /// <summary>+25% al llegar al nivel 2, +25% más al llegar al nivel 5
    /// (acum. +50%).</summary>
    private float GetRadius()
    {
        int level = PlayerProgress.IceBlizzardUpgradePurchases;
        float bonus = 0f;
        if (level >= 2) bonus += radiusBonusPerBigLevel;
        if (level >= 5) bonus += radiusBonusPerBigLevel;
        return radius * (1f + bonus);
    }

    /// <summary>Dispara la ventisca si no está en cooldown — llamado tanto
    /// por la tecla (Update) como por un posible clic en el ícono del HUD.</summary>
    public void TryActivate()
    {
        if (!PlayerProgress.IceBlizzardUnlocked || cooldownTimer > 0f) return;

        cooldownTimer = GetEffectiveCooldown();
        Vector2 center = transform.position;
        float effRadius = GetRadius();
        float effRampDuration = GetFreezeRampDuration();
        float effHoldDuration = GetFreezeHoldDuration();

        FreezeGoblinsInRange(center, effRadius, effRampDuration, effHoldDuration);
        StartCoroutine(FogRoutine(center, effRadius, effRampDuration));
        StartCoroutine(SnowfallRoutine(center, effRadius, effRampDuration));
    }

    private void FreezeGoblinsInRange(Vector2 center, float radius, float rampDuration, float holdDuration)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius);
        foreach (Collider2D hit in hits)
        {
            GoblinAI goblin = hit.GetComponent<GoblinAI>();
            if (goblin == null) continue;

            Health health = hit.GetComponent<Health>();
            if (health == null || health.CurrentHealth <= 0) continue;

            goblin.ApplyFreeze(rampDuration, holdDuration);
        }
    }

    private IEnumerator FogRoutine(Vector2 center, float radius, float rampDuration)
    {
        GameObject fog = new GameObject("VentiscaNeblina");
        fog.transform.position = center;
        SpriteRenderer sr = fog.AddComponent<SpriteRenderer>();
        sr.sprite = GetFilledCircleSprite();
        sr.sortingOrder = 3;
        fog.transform.localScale = Vector3.one * (radius * 2f);

        float holdDuration = Mathf.Max(0f, rampDuration - fogFadeInDuration - fogFadeOutDuration);

        float t = 0f;
        while (t < fogFadeInDuration)
        {
            t += Time.deltaTime;
            float a = Mathf.Lerp(0f, fogColor.a, Mathf.Clamp01(t / fogFadeInDuration));
            sr.color = new Color(fogColor.r, fogColor.g, fogColor.b, a);
            yield return null;
        }

        sr.color = fogColor;
        yield return new WaitForSeconds(holdDuration);

        t = 0f;
        while (t < fogFadeOutDuration)
        {
            t += Time.deltaTime;
            float a = Mathf.Lerp(fogColor.a, 0f, Mathf.Clamp01(t / fogFadeOutDuration));
            sr.color = new Color(fogColor.r, fogColor.g, fogColor.b, a);
            yield return null;
        }

        Destroy(fog);
    }

    private IEnumerator SnowfallRoutine(Vector2 center, float radius, float rampDuration)
    {
        Vector2 wind = windDirection.sqrMagnitude > 0.0001f ? windDirection.normalized : Vector2.down;
        float t = 0f;
        float spawnAccumulator = 0f;

        while (t < rampDuration)
        {
            t += Time.deltaTime;
            spawnAccumulator += snowflakesPerSecond * Time.deltaTime;

            while (spawnAccumulator >= 1f)
            {
                spawnAccumulator -= 1f;
                Vector2 spawnPos = center + Random.insideUnitCircle * radius;
                StartCoroutine(SnowflakeRoutine(spawnPos, wind));
            }

            yield return null;
        }
    }

    private IEnumerator SnowflakeRoutine(Vector2 spawnPos, Vector2 wind)
    {
        GameObject go = new GameObject("Snowflake");
        go.transform.position = spawnPos;
        float size = Random.Range(snowflakeMinSize, snowflakeMaxSize);
        go.transform.localScale = Vector3.one * size;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetSnowflakeSprite();
        sr.color = snowflakeColor;
        sr.sortingOrder = 11;

        float lifetime = snowflakeLifetime * Random.Range(0.8f, 1.2f);
        float speed = snowflakeSpeed * Random.Range(0.7f, 1.3f);

        float t = 0f;
        while (t < lifetime)
        {
            t += Time.deltaTime;
            float frac = t / lifetime;

            go.transform.position += (Vector3)(wind * speed * Time.deltaTime);

            Color c = snowflakeColor;
            c.a = Mathf.Lerp(snowflakeColor.a, 0f, Mathf.Clamp01((frac - 0.6f) / 0.4f));
            sr.color = c;

            yield return null;
        }

        Destroy(go);
    }

    // --- Visuales (generados por código, mismo truco que las otras habilidades) ---

    private static Sprite filledCircleSprite;

    private static Sprite GetFilledCircleSprite()
    {
        if (filledCircleSprite != null) return filledCircleSprite;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float maxRadius = size / 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                float alpha = Mathf.Clamp01(1f - dist / maxRadius);
                alpha *= alpha; // se apaga más rápido cerca del borde, look de neblina difusa
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();

        filledCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return filledCircleSprite;
    }

    private static Sprite snowflakeSprite;

    private static Sprite GetSnowflakeSprite()
    {
        if (snowflakeSprite != null) return snowflakeSprite;

        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.filterMode = FilterMode.Point;
        tex.Apply();

        snowflakeSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        return snowflakeSprite;
    }
}
