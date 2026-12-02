using System.Collections;
using UnityEngine;

/// <summary>
/// Habilidad especial PASIVA "Hueso Rebotante" — cada cierto tiempo, si hay
/// un goblin cerca, se lanza SOLO (sin que el jugador haga nada) un hueso
/// hacia él. El hueso (`BoneProjectile.cs`, compartido con la Ráfaga de
/// Huesos) rebota contra goblins y contra paredes/obstáculos, perdiendo un
/// rebote cada vez, hasta que se le acaban los rebotes o el tiempo de vida
/// (lo que pase primero) — recién ahí se destruye.
///
/// Si no hay ningún goblin cerca para apuntar, no se lanza nada y reintenta
/// pronto en vez de esperar el cooldown completo, igual que los Meteoros
/// Dirigidos.
///
/// Mejora propia en la Tienda de Habilidades — UN solo botón, 5 niveles
/// (`PlayerProgress.BoneThrowUpgradePurchases`), sin tocar el daño (ese
/// sigue en "Daño Distancia" de la tienda general):
/// - Niveles 1, 3 y 4: cooldown y velocidad de vuelo suben JUNTOS.
/// - Nivel 4, además: +3 rebotes y radio de golpe +25%.
/// - Nivel 2: +1 hueso por lanzamiento. Nivel 5: +1 hueso más.
/// Cuando sale más de un hueso, van con un pequeño abanico y retraso entre
/// ellos (ver GetAngleOffsets), igual que las Dagas Arrojadizas.
/// Ver GetEffectiveCooldown/GetVelocityMultiplier/GetMaxBounces/
/// GetHitRadius/GetBoneCount.
/// </summary>
public class BoneThrowAbility : MonoBehaviour
{
    [Header("Cooldown entre lanzamientos (mejora propia \"Hueso Rebotante\" en la Tienda de Habilidades — ya NO depende de \"Carga Flecha\")")]
    [SerializeField] private float throwCooldown = 2.5f;
    [Tooltip("Si no hay ningún goblin cerca para apuntar, en vez de esperar el cooldown completo reintenta después de este ratito.")]
    [SerializeField] private float noTargetRetryDelay = 0.3f;

    [Header("A qué goblin apunta (radio de búsqueda del objetivo)")]
    [SerializeField] private float aimSearchRadius = 5f;

    [Header("Vuelo y rebotes")]
    [SerializeField] private float boneSpeed = 9f;
    [SerializeField] private float hitRadius = 0.35f;
    [SerializeField] private int maxBounces = 6;
    [SerializeField] private float maxLifetime = 4f;

    [Header("Daño")]
    [SerializeField] private int minDamage = 3;
    [SerializeField] private int maxDamage = 6;

    [Header("Pega más fuerte con cada nivel comprado de \"Daño Distancia\" en la tienda (no depende de la ronda)")]
    [SerializeField] private float damagePerRangedLevelBonus = 0.28f;

    [Header("Mejora propia \"Hueso Rebotante\" en la Tienda de Habilidades (tope 5, un solo botón — ver resumen de la clase arriba)")]
    [Tooltip("Cooldown y velocidad de vuelo suben juntos en los niveles 1, 3 y 4 de la mejora.")]
    [SerializeField] private float cooldownReductionPerStep = 0.15f;
    [SerializeField] private float velocityBonusPerStep = 0.2f;
    [Tooltip("Se suman una sola vez al llegar al nivel 4 de la mejora.")]
    [SerializeField] private int maxBouncesBonusAtLevel4 = 3;
    [SerializeField] private float hitRadiusBonusAtLevel4 = 0.25f;
    [Tooltip("Huesos extra por lanzamiento: +1 en el nivel 2, +1 más en el nivel 5.")]
    [SerializeField] private int boneCountBonusAtLevel2 = 1;
    [SerializeField] private int boneCountBonusAtLevel5 = 1;
    [Tooltip("Separación en grados y retraso entre huesos cuando se lanza más de uno a la vez.")]
    [SerializeField] private float multiThrowAngleSpread = 10f;
    [SerializeField] private float minMultiThrowInterval = 0.05f;
    [SerializeField] private float maxMultiThrowInterval = 0.12f;

    [Header("Visual")]
    [SerializeField] private Sprite boneSprite;
    [SerializeField] private float boneScale = 0.4f;
    [SerializeField] private float spinDegreesPerSecond = 400f;
    [SerializeField] private Color trailColor = new Color(0.9f, 0.88f, 0.8f);
    [SerializeField] [Range(0f, 1f)] private float trailChancePerFrame = 0.4f;
    [SerializeField] private float trailSize = 0.08f;
    [SerializeField] private float trailLifetime = 0.18f;

    [Header("Contra qué rebota además de los goblins (capa \"Obstacles\" por defecto)")]
    [SerializeField] private LayerMask obstacleLayerMask = 1 << 8;

    [Header("Indicador en el HUD (solo ícono, sin selección — es pasiva, siempre está activa sola)")]
    [SerializeField] private GameObject boneHudRow;

    private float cooldownTimer;

    private void Update()
    {
        if (boneHudRow != null) boneHudRow.SetActive(PlayerProgress.BoneThrowUnlocked);

        if (!PlayerProgress.BoneThrowUnlocked) return;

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

        Vector2 dir = (Vector2)target.transform.position - origin;
        if (dir.sqrMagnitude < 0.0001f) dir = Random.insideUnitCircle.normalized;
        else dir.Normalize();

        StartCoroutine(ThrowSequenceRoutine(origin, dir, false));

        // Habilidad "Sombra" (ver ShadowCloneAbility): los mismos huesos,
        // saliendo de ella y hacia el lado contrario al goblin que apuntaste.
        if (ShadowClone.Active && (!ShadowClone.DefensiveMode || (Time.timeScale > 0f && ShadowClone.HasDefensiveTarget))
            && (!ShadowClone.DefensiveMode || (!ShadowClone.DefensiveShouldPreferArrow && !ShadowClone.SpecialAttackStartedThisFrame)))
        {
            ShadowClone.NotifySpecialAttack();
            Vector2 shadowDir = ShadowClone.DefensiveMode ? ShadowClone.DefensiveAimDirection : ShadowClone.Mirror(dir);
            StartCoroutine(ThrowSequenceRoutine(ShadowClone.Position, shadowDir, true));
        }
    }

    /// <summary>Cuántos de los 3 niveles "de cooldown/velocidad" (1, 3 y 4)
    /// ya están comprados — el mismo conteo alimenta cooldown y velocidad,
    /// así suben siempre JUNTOS.</summary>
    private int GetCooldownVelocitySteps()
    {
        int level = PlayerProgress.BoneThrowUpgradePurchases;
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

    /// <summary>+3 rebotes una sola vez, al llegar al nivel 4 de la mejora.</summary>
    private int GetMaxBounces()
    {
        bool boosted = PlayerProgress.BoneThrowUpgradePurchases >= 4;
        return boosted ? maxBounces + maxBouncesBonusAtLevel4 : maxBounces;
    }

    /// <summary>+25% una sola vez, al llegar al nivel 4 de la mejora.</summary>
    private float GetHitRadius()
    {
        bool boosted = PlayerProgress.BoneThrowUpgradePurchases >= 4;
        return boosted ? hitRadius * (1f + hitRadiusBonusAtLevel4) : hitRadius;
    }

    /// <summary>1 hueso de base, +1 en el nivel 2, +1 más en el nivel 5 (3
    /// en total al máximo).</summary>
    private int GetBoneCount()
    {
        int level = PlayerProgress.BoneThrowUpgradePurchases;
        int count = 1;
        if (level >= 2) count += boneCountBonusAtLevel2;
        if (level >= 5) count += boneCountBonusAtLevel5;
        return count;
    }

    /// <summary>Reparte "count" huesos en abanico alrededor de la dirección
    /// al objetivo, uno tras otro con un pequeño retraso al azar entre cada
    /// uno — igual patrón que las Dagas Arrojadizas/Hacha Voladora.</summary>
    private IEnumerator ThrowSequenceRoutine(Vector2 origin, Vector2 baseDir, bool shadow)
    {
        int count = GetBoneCount();
        float velocityMultiplier = GetVelocityMultiplier();
        int effMaxBounces = GetMaxBounces();
        float effHitRadius = GetHitRadius();
        float baseAngleDeg = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;
        float[] offsets = GetAngleOffsets(count, multiThrowAngleSpread);

        for (int i = 0; i < count; i++)
        {
            float angleRad = (baseAngleDeg + offsets[i]) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));
            ThrowBone(origin, dir, velocityMultiplier, effMaxBounces, effHitRadius, shadow);

            if (i < count - 1) yield return new WaitForSeconds(Random.Range(minMultiThrowInterval, maxMultiThrowInterval));
        }
    }

    /// <summary>Reparte "count" direcciones en abanico, centrado en 0°,
    /// separadas por Multi Throw Angle Spread entre sí (1 = sin abanico, va
    /// derecho al objetivo).</summary>
    private static float[] GetAngleOffsets(int count, float spreadDegrees)
    {
        float[] offsets = new float[count];
        float start = -spreadDegrees * (count - 1) / 2f;

        for (int i = 0; i < count; i++)
        {
            offsets[i] = start + spreadDegrees * i;
        }

        return offsets;
    }

    private void ThrowBone(Vector2 origin, Vector2 dir, float velocityMultiplier, int maxBounces, float hitRadius, bool shadow)
    {
        GameObject go = new GameObject(shadow ? "HuesoRebotanteSombra" : "HuesoRebotante");
        BoneProjectile bone = go.AddComponent<BoneProjectile>();

        // El sprite del hueso lo crea BoneProjectile.Launch adentro, así que
        // el tintado se pide ACÁ y se aplica igual (ver ShadowClone.Tint, que
        // no necesita que el SpriteRenderer exista todavía).
        if (shadow) ShadowClone.Tint(go);

        float multiplier = 1f + PlayerProgress.DamagePurchases * damagePerRangedLevelBonus;
        if (shadow) multiplier *= ShadowClone.DamageMultiplier;
        Color trail = shadow ? ShadowClone.Darken(trailColor) : trailColor;

        bone.Launch(origin, dir, boneSpeed * velocityMultiplier, minDamage, maxDamage, multiplier, hitRadius, maxBounces, maxLifetime,
            obstacleLayerMask, boneSprite, boneScale, spinDegreesPerSecond, trail, trailChancePerFrame, trailSize, trailLifetime);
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
}
