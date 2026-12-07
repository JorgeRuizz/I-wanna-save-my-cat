using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Habilidad especial PASIVA "Meteoros Dirigidos" — distinta de la Lluvia de
/// Meteoros (que cae del cielo en un área alrededor tuyo): esta se dispara
/// SOLA cada cierto tiempo, apunta al goblin más cercano, y lanza una ráfaga
/// de 2 a 5 meteoritos DESDE el jugador EN LÍNEA RECTA hacia ese punto (como
/// un proyectil normal, no algo que cae de arriba).
///
/// Cada meteorito de la ráfaga sale con una pequeña dispersión angular
/// aleatoria respecto al objetivo (no los 2-5 van exactamente pegados), así
/// que no todos tienen por qué chocar con el mismo goblin — de ahí que
/// "pueden impactar a otros goblins cercanos" al objetivo original. Cada
/// meteorito es independiente: apenas choca contra UN goblin, explota ahí
/// (con daño en área chica) y se destruye; si no choca con nada, sigue de
/// largo en línea recta (no persigue, no gira) hasta salirse del rango
/// máximo, momento en el que se destruye sin más. Por eso, si de 5
/// meteoritos solo 1 le pega al objetivo, los otros 4 simplemente siguen su
/// camino hasta chocar con algo más o perderse.
///
/// Si no hay ningún goblin cerca para apuntar, la ráfaga no sale (no tiene
/// sentido "dirigir" sin objetivo) — en ese caso reintenta pronto en vez de
/// esperar el cooldown completo, para que dispare apenas aparezca un goblin.
///
/// Mejora propia en la Tienda de Habilidades — UN solo botón, 5 niveles
/// (`PlayerProgress.DirectedMeteorsUpgradePurchases`), sin tocar el daño
/// (ese sigue en "Daño Distancia" de la tienda general):
/// - Niveles 1, 3 y 4: cooldown y velocidad de vuelo suben JUNTOS.
/// - Nivel 2: +1 meteorito por ráfaga. Nivel 5: +2 meteoritos más.
/// Ver GetEffectiveCooldown/GetVelocityMultiplier/GetMeteorCountBonus.
/// </summary>
public class DirectedMeteorsAbility : MonoBehaviour
{
    [Header("Cooldown entre ráfagas (mejora propia \"Meteoros Dirigidos\" en la Tienda de Habilidades — ya NO depende de \"Carga Flecha\")")]
    [SerializeField] private float throwCooldown = 6f;
    [Tooltip("Si no hay ningún goblin cerca para apuntar, en vez de esperar el cooldown completo reintenta después de este ratito.")]
    [SerializeField] private float noTargetRetryDelay = 0.3f;

    [Header("A qué goblin apunta la ráfaga (radio de búsqueda del objetivo)")]
    [SerializeField] private float aimSearchRadius = 7f;

    [Header("Ráfaga (cuántos meteoritos por lanzamiento, separación y dispersión entre ellos)")]
    [SerializeField] private int minMeteors = 2;
    [SerializeField] private int maxMeteors = 5;
    [SerializeField] private float burstInterval = 0.12f;
    [Tooltip("Cada meteorito se desvía un ángulo al azar (entre -esto y +esto) respecto a la dirección exacta al objetivo, para que no todos peguen en el mismo punto.")]
    [SerializeField] private float spreadDegrees = 9f;

    [Header("Vuelo (línea recta a velocidad constante — no persigue al objetivo)")]
    [SerializeField] private float meteorSpeed = 9f;
    [SerializeField] private float maxTravelDistance = 13f;
    [SerializeField] private float spinDegreesPerSecond = 380f;

    [Header("Impacto (explota y se destruye en el primer goblin que toque)")]
    [SerializeField] private float hitDetectRadius = 0.35f;
    [SerializeField] private float explosionRadius = 1f;
    [SerializeField] private int minDamage = 3;
    [SerializeField] private int maxDamage = 6;
    [SerializeField] private float knockbackForce = 6f;
    [SerializeField] private float knockbackDuration = 0.2f;
    [Tooltip("0 = sin shake de cámara. Con varios meteoritos por ráfaga, conviene dejarlo bajo para que no se sienta excesivo.")]
    [SerializeField] private float cameraShakeMagnitude = 0.04f;

    [Header("Pega más fuerte con cada nivel comprado de \"Daño Distancia\" en la tienda (no depende de la ronda)")]
    [SerializeField] private float damagePerRangedLevelBonus = 0.28f;

    [Header("Mejora propia \"Meteoros Dirigidos\" en la Tienda de Habilidades (tope 5, un solo botón — ver resumen de la clase arriba)")]
    [Tooltip("Cooldown y velocidad de vuelo suben juntos en los niveles 1, 3 y 4 de la mejora.")]
    [SerializeField] private float cooldownReductionPerStep = 0.15f;
    [SerializeField] private float velocityBonusPerStep = 0.2f;
    [Tooltip("Meteoritos extra por ráfaga (a min y max): +1 en el nivel 2, +2 más en el nivel 5.")]
    [SerializeField] private int meteorCountBonusAtLevel2 = 1;
    [SerializeField] private int meteorCountBonusAtLevel5 = 2;

    [Header("Visual")]
    [SerializeField] private Sprite meteorSprite;
    [SerializeField] private float meteorScale = 0.4f;
    [SerializeField] private Color trailColor = new Color(1f, 0.55f, 0.1f);
    [SerializeField] [Range(0f, 1f)] private float trailChancePerFrame = 0.6f;
    [SerializeField] private float trailSize = 0.11f;
    [SerializeField] private float trailLifetime = 0.22f;

    [Header("Indicador en el HUD (solo ícono, sin selección — es pasiva, siempre está activa sola)")]
    [SerializeField] private GameObject meteorosHudRow;

    [Header("Referencias (se autocompletan solas si las dejás en None)")]
    [SerializeField] private CameraFollow cameraFollow;

    private float cooldownTimer;

    private void Awake()
    {
        if (cameraFollow == null && Camera.main != null) cameraFollow = Camera.main.GetComponent<CameraFollow>();
    }

    private void Update()
    {
        if (meteorosHudRow != null) meteorosHudRow.SetActive(PlayerProgress.DirectedMeteorsUnlocked);

        if (!PlayerProgress.DirectedMeteorsUnlocked) return;

        // La partida todavia no empezo: ver `AbilityAutoFire`.
        if (AbilityAutoFire.Paused) return;

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer > 0f) return;

        Vector2 origin = transform.position;
        Health target = FindNearestGoblin(origin);

        if (target == null)
        {
            cooldownTimer = noTargetRetryDelay;
            return;
        }

        cooldownTimer = GetEffectiveCooldown();

        Vector2 dir = ((Vector2)target.transform.position - origin);
        if (dir.sqrMagnitude < 0.0001f) dir = Random.insideUnitCircle.normalized;
        else dir.Normalize();

        StartCoroutine(BurstRoutine(origin, dir, false));

        // Habilidad "Sombra" (ver ShadowCloneAbility): la misma ráfaga, pero
        // saliendo de ella y hacia el lado contrario al goblin que apuntaste
        // — con sus propias tiradas al azar de cuántos meteoritos y cuánta
        // dispersión (ver BurstRoutine).
        if (ShadowClone.Active && (!ShadowClone.DefensiveMode || (Time.timeScale > 0f && ShadowClone.HasDefensiveTarget))
            && (!ShadowClone.DefensiveMode || (!ShadowClone.DefensiveShouldPreferArrow && !ShadowClone.SpecialAttackStartedThisFrame)))
        {
            ShadowClone.NotifySpecialAttack();
            Vector2 shadowDir = ShadowClone.DefensiveMode ? ShadowClone.DefensiveAimDirection : ShadowClone.Mirror(dir);
            StartCoroutine(BurstRoutine(ShadowClone.Position, shadowDir, true));
        }
    }

    /// <summary>Cuántos de los 3 niveles "de cooldown/velocidad" (1, 3 y 4)
    /// ya están comprados — el mismo conteo alimenta cooldown y velocidad,
    /// así suben siempre JUNTOS.</summary>
    private int GetCooldownVelocitySteps()
    {
        int level = PlayerProgress.DirectedMeteorsUpgradePurchases;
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

    /// <summary>+1 en el nivel 2, +2 más en el nivel 5 (a min y max).</summary>
    private int GetMeteorCountBonus()
    {
        int level = PlayerProgress.DirectedMeteorsUpgradePurchases;
        int bonus = 0;
        if (level >= 2) bonus += meteorCountBonusAtLevel2;
        if (level >= 5) bonus += meteorCountBonusAtLevel5;
        return bonus;
    }

    private IEnumerator BurstRoutine(Vector2 origin, Vector2 baseDir, bool shadow)
    {
        int bonus = GetMeteorCountBonus();
        int count = Random.Range(minMeteors + bonus, maxMeteors + bonus + 1);
        float velocityMultiplier = GetVelocityMultiplier();

        for (int i = 0; i < count; i++)
        {
            float angleOffset = Random.Range(-spreadDegrees, spreadDegrees);
            Vector2 dir = RotateDir(baseDir, angleOffset);
            StartCoroutine(SingleMeteorRoutine(origin, dir, velocityMultiplier, shadow));

            if (i < count - 1) yield return new WaitForSeconds(burstInterval);
        }
    }

    private IEnumerator SingleMeteorRoutine(Vector2 origin, Vector2 dir, float velocityMultiplier, bool shadow)
    {
        GameObject go = CreateMeteorVisual(shadow);
        go.transform.position = origin;
        go.transform.right = dir;

        var alreadyHit = new HashSet<Health>();
        float speed = meteorSpeed * velocityMultiplier;
        float traveled = 0f;

        while (traveled < maxTravelDistance)
        {
            traveled += speed * Time.deltaTime;
            Vector2 pos = origin + dir * traveled;
            go.transform.position = pos;
            go.transform.Rotate(0f, 0f, spinDegreesPerSecond * Time.deltaTime);
            SpawnTrailParticle(pos, shadow);

            Health hitGoblin = FindGoblinAt(pos, alreadyHit);
            if (hitGoblin != null)
            {
                Destroy(go);
                Explode(pos, shadow);
                yield break;
            }

            yield return null;
        }

        // No chocó con nada: se pierde de rango sin explotar.
        Destroy(go);
    }

    private void Explode(Vector2 position, bool shadow)
    {
        Color core = new Color(1f, 0.5f, 0.05f);
        Color spark = new Color(1f, 0.85f, 0.3f);
        if (shadow)
        {
            core = ShadowClone.Darken(core);
            spark = ShadowClone.Darken(spark);
        }

        ArrowFx.Burst(position, 14, core, 0.2f, 0.35f, explosionRadius * 0.8f);
        ArrowFx.Burst(position, 6, spark, 0.12f, 0.22f, explosionRadius * 0.5f);
        if (cameraShakeMagnitude > 0f && cameraFollow != null) cameraFollow.Shake(cameraShakeMagnitude);

        DealDamage(position, shadow);
    }

    private void DealDamage(Vector2 position, bool shadow)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(position, explosionRadius);
        float multiplier = 1f + PlayerProgress.DamagePurchases * damagePerRangedLevelBonus;
        if (shadow) multiplier *= ShadowClone.DamageMultiplier;

        foreach (Collider2D hit in hits)
        {
            // Y LAS CAJAS DE BOTIN TAMBIEN, a pedido. Va solo en el golpe:
            // la punteria sigue preguntando por `GetHealth`, porque un
            // meteorito que persigue cajas en vez de enemigos no es lo
            // que se pidio.
            Health health = EnemyTargeting.GetHealthIncludingCrates(hit);
            if (health == null) continue;

            int baseDamage = Mathf.Max(1, Mathf.RoundToInt(Random.Range(minDamage, maxDamage + 1) * multiplier));
            int damage = CritSystem.Roll(baseDamage, out bool isCrit);
            health.TakeDamage(damage, position, "Meteoro Dirigido", isCrit: isCrit);
            FreezeOnHitSystem.TryApply(health);

            Vector2 dir = ((Vector2)hit.transform.position - position).normalized;
            if (dir.sqrMagnitude < 0.0001f) dir = Random.insideUnitCircle.normalized;
            EnemyTargeting.ApplyKnockbackIfPossible(hit, dir * knockbackForce, knockbackDuration);
        }
    }

    private Health FindGoblinAt(Vector2 position, HashSet<Health> alreadyHit)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(position, hitDetectRadius);
        foreach (Collider2D hit in hits)
        {
            Health health = EnemyTargeting.GetHealth(hit);
            if (health == null || alreadyHit.Contains(health)) continue;

            return health;
        }

        return null;
    }

    private Health FindNearestGoblin(Vector2 origin)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, aimSearchRadius);

        Health nearest = null;
        float nearestDist = float.MaxValue;

        foreach (Collider2D hit in hits)
        {
            Health health = EnemyTargeting.GetHealth(hit);
            if (health == null) continue;

            float dist = Vector2.Distance(origin, hit.transform.position);
            if (dist < nearestDist)
            {
                nearestDist = dist;
                nearest = health;
            }
        }

        return nearest;
    }

    private static Vector2 RotateDir(Vector2 dir, float angleDeg)
    {
        float rad = angleDeg * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        return new Vector2(dir.x * cos - dir.y * sin, dir.x * sin + dir.y * cos);
    }

    private void SpawnTrailParticle(Vector2 position, bool shadow)
    {
        if (Random.value > trailChancePerFrame) return;

        Color color = shadow ? ShadowClone.Darken(trailColor) : trailColor;
        ArrowFx.Burst(position, 1, color, trailSize, trailLifetime, 0.04f);
    }

    private GameObject CreateMeteorVisual(bool shadow)
    {
        GameObject go = new GameObject(shadow ? "MeteoroDirigidoSombra" : "MeteoroDirigido");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = meteorSprite != null ? meteorSprite : GetFallbackSprite();
        sr.sortingOrder = 6;
        go.transform.localScale = Vector3.one * meteorScale;
        if (shadow) ShadowClone.Tint(go);
        return go;
    }

    private static Sprite fallbackSprite;

    private static Sprite GetFallbackSprite()
    {
        if (fallbackSprite != null) return fallbackSprite;

        const int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float maxDist = size / 2f - 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                Color c;
                if (dist > maxDist)
                {
                    c = new Color(0f, 0f, 0f, 0f);
                }
                else
                {
                    float t = dist / maxDist;
                    float noise = Mathf.PerlinNoise(x * 0.4f, y * 0.4f) * 0.15f;
                    Color hot = new Color(1f, 0.85f, 0.35f);
                    Color cold = new Color(0.55f, 0.15f, 0.04f);
                    c = Color.Lerp(hot, cold, Mathf.Clamp01(t + noise));
                }
                tex.SetPixel(x, y, c);
            }
        }

        tex.filterMode = FilterMode.Point;
        tex.Apply();

        fallbackSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return fallbackSprite;
    }
}
