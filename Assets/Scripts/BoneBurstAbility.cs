using System.Collections;
using UnityEngine;

/// <summary>
/// Habilidad especial PASIVA "Ráfaga de Huesos" — cada cierto tiempo se
/// dispara SOLA (sin que el jugador haga nada ni tenga que apuntar) una
/// ráfaga de huesos en las 8 direcciones de una circunferencia completa
/// (360°), uno por uno bien rápido. Cada hueso (`BoneProjectile.cs`,
/// compartido con el Hueso Rebotante) rebota contra goblins y contra
/// paredes/obstáculos de forma independiente.
///
/// A diferencia del Hueso Rebotante, esta NO apunta a nadie — no le importa
/// si hay goblins cerca o no, siempre dispara las 8 direcciones fijas
/// (rotadas al azar cada vez para que no sea siempre la misma "cruz"). Es
/// una defensa de área, pensada para cuando te tienen rodeado por todos
/// lados.
///
/// Mejora propia en la Tienda de Habilidades — UN solo botón, 5 niveles
/// (`PlayerProgress.BoneBurstUpgradePurchases`), sin tocar el daño (ese
/// sigue en "Daño Distancia" de la tienda general):
/// - Niveles 1 y 3: cooldown y densidad (intervalo entre huesos) bajan
///   JUNTOS en el mismo nivel.
/// - Nivel 4: velocidad de vuelo +25%, rebotes +2, radio de golpe +25%,
///   todos juntos, una sola vez.
/// - Nivel 2: +4 huesos (círculo más denso). Nivel 5: +4 huesos más.
/// Ver GetEffectiveCooldown/GetIntervalMultiplier/GetVelocityMultiplier/
/// GetMaxBounces/GetHitRadius/GetEffectiveBoneCount.
/// </summary>
public class BoneBurstAbility : MonoBehaviour
{
    [Header("Cooldown entre ráfagas (mejora propia \"Ráfaga de Huesos\" en la Tienda de Habilidades — ya NO depende de \"Carga Flecha\")")]
    [SerializeField] private float burstCooldown = 9f;

    [Header("8 huesos en 360°, uno por uno bien rápido")]
    [SerializeField] private int boneCount = 8;
    [SerializeField] private float intervalBetweenBones = 0.05f;

    [Header("Vuelo y rebotes (cada hueso de la ráfaga rebota menos que el Hueso Rebotante — son 8 a la vez, no 1)")]
    [SerializeField] private float boneSpeed = 9f;
    [SerializeField] private float hitRadius = 0.35f;
    [SerializeField] private int maxBounces = 3;
    [SerializeField] private float maxLifetime = 4f;

    [Header("Daño")]
    [SerializeField] private int minDamage = 3;
    [SerializeField] private int maxDamage = 6;

    [Header("Pega más fuerte con cada nivel comprado de \"Daño Distancia\" en la tienda (no depende de la ronda)")]
    [SerializeField] private float damagePerRangedLevelBonus = 0.28f;

    [Header("Mejora propia \"Ráfaga de Huesos\" en la Tienda de Habilidades (tope 5, un solo botón — ver resumen de la clase arriba)")]
    [Tooltip("Cooldown y densidad (intervalo entre huesos) bajan juntos en los niveles 1 y 3 de la mejora.")]
    [SerializeField] private float cooldownReductionPerStep = 0.15f;
    [SerializeField] private float intervalReductionPerStep = 0.4f;
    [Tooltip("Se suman una sola vez al llegar al nivel 4 de la mejora.")]
    [SerializeField] private float velocityBonusAtLevel4 = 0.25f;
    [SerializeField] private int maxBouncesBonusAtLevel4 = 2;
    [SerializeField] private float hitRadiusBonusAtLevel4 = 0.25f;
    [Tooltip("Huesos extra por ráfaga: +4 en el nivel 2, +4 más en el nivel 5.")]
    [SerializeField] private int boneCountBonusAtLevel2 = 4;
    [SerializeField] private int boneCountBonusAtLevel5 = 4;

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
    [SerializeField] private GameObject boneBurstHudRow;

    private float cooldownTimer;

    private void Update()
    {
        if (boneBurstHudRow != null) boneBurstHudRow.SetActive(PlayerProgress.BoneBurstUnlocked);

        if (!PlayerProgress.BoneBurstUnlocked) return;

        // La partida todavia no empezo: ver `AbilityAutoFire`.
        if (AbilityAutoFire.Paused) return;

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer <= 0f)
        {
            cooldownTimer = GetEffectiveCooldown();
            StartCoroutine(BurstRoutine(transform.position, false));

            // Habilidad "Sombra" (ver ShadowCloneAbility): la misma ráfaga en
            // 360°, centrada en ella. Acá no hay "lado contrario" que
            // respetar (dispara a todos lados), pero sí tira su propio ángulo
            // inicial al azar, así las dos cruces de huesos no quedan
            // alineadas entre sí.
            if (ShadowClone.Active && (!ShadowClone.DefensiveMode || (Time.timeScale > 0f && ShadowClone.HasDefensiveTarget))
                && (!ShadowClone.DefensiveMode || (!ShadowClone.DefensiveShouldPreferArrow && !ShadowClone.SpecialAttackStartedThisFrame)))
            {
                ShadowClone.NotifySpecialAttack();
                StartCoroutine(BurstRoutine(ShadowClone.Position, true));
            }
        }
    }

    /// <summary>Cuántos de los 2 niveles "de cooldown/densidad" (1 y 3) ya
    /// están comprados — el mismo conteo alimenta tanto el cooldown como la
    /// densidad, así bajan siempre JUNTOS en los mismos niveles.</summary>
    private int GetCooldownDensitySteps()
    {
        int level = PlayerProgress.BoneBurstUpgradePurchases;
        int steps = 0;
        if (level >= 1) steps++;
        if (level >= 3) steps++;
        return steps;
    }

    private float GetEffectiveCooldown()
    {
        return burstCooldown / (1f + GetCooldownDensitySteps() * cooldownReductionPerStep);
    }

    /// <summary>Multiplica el intervalo entre huesos — baja junto con el
    /// cooldown, en los mismos niveles (ver GetCooldownDensitySteps).</summary>
    private float GetIntervalMultiplier()
    {
        return 1f / (1f + GetCooldownDensitySteps() * intervalReductionPerStep);
    }

    /// <summary>+25% una sola vez, al llegar al nivel 4 de la mejora.</summary>
    private float GetVelocityMultiplier()
    {
        bool boosted = PlayerProgress.BoneBurstUpgradePurchases >= 4;
        return boosted ? 1f + velocityBonusAtLevel4 : 1f;
    }

    /// <summary>+2 rebotes una sola vez, al llegar al nivel 4 de la mejora.</summary>
    private int GetMaxBounces()
    {
        bool boosted = PlayerProgress.BoneBurstUpgradePurchases >= 4;
        return boosted ? maxBounces + maxBouncesBonusAtLevel4 : maxBounces;
    }

    /// <summary>+25% una sola vez, al llegar al nivel 4 de la mejora.</summary>
    private float GetHitRadius()
    {
        bool boosted = PlayerProgress.BoneBurstUpgradePurchases >= 4;
        return boosted ? hitRadius * (1f + hitRadiusBonusAtLevel4) : hitRadius;
    }

    /// <summary>8 huesos de base, +4 en el nivel 2, +4 más en el nivel 5
    /// (16 en total al máximo).</summary>
    private int GetEffectiveBoneCount()
    {
        int level = PlayerProgress.BoneBurstUpgradePurchases;
        int count = boneCount;
        if (level >= 2) count += boneCountBonusAtLevel2;
        if (level >= 5) count += boneCountBonusAtLevel5;
        return count;
    }

    private IEnumerator BurstRoutine(Vector2 origin, bool shadow)
    {
        int count = Mathf.Max(1, GetEffectiveBoneCount());
        float angleStep = 360f / count;
        float intervalMultiplier = GetIntervalMultiplier();
        float velocityMultiplier = GetVelocityMultiplier();
        int effMaxBounces = GetMaxBounces();
        float effHitRadius = GetHitRadius();

        // Ángulo inicial al azar para que la "cruz" de direcciones no
        // quede siempre exactamente igual entre una ráfaga y la siguiente.
        float startAngle = Random.Range(0f, 360f);

        for (int i = 0; i < count; i++)
        {
            float angleRad = (startAngle + angleStep * i) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));
            ThrowBone(origin, dir, velocityMultiplier, effMaxBounces, effHitRadius, shadow);

            if (i < count - 1) yield return new WaitForSeconds(intervalBetweenBones * intervalMultiplier);
        }
    }

    private void ThrowBone(Vector2 origin, Vector2 dir, float velocityMultiplier, int maxBounces, float hitRadius, bool shadow)
    {
        GameObject go = new GameObject(shadow ? "HuesoRafagaSombra" : "HuesoRafaga");
        BoneProjectile bone = go.AddComponent<BoneProjectile>();

        // Igual que en el Hueso Rebotante: el sprite lo crea Launch adentro,
        // el tintado se pide acá de antemano (ver ShadowClone.Tint).
        if (shadow) ShadowClone.Tint(go);

        float multiplier = 1f + PlayerProgress.DamagePurchases * damagePerRangedLevelBonus;
        if (shadow) multiplier *= ShadowClone.DamageMultiplier;
        Color trail = shadow ? ShadowClone.Darken(trailColor) : trailColor;

        bone.Launch(origin, dir, boneSpeed * velocityMultiplier, minDamage, maxDamage, multiplier, hitRadius, maxBounces, maxLifetime,
            obstacleLayerMask, boneSprite, boneScale, spinDegreesPerSecond, trail, trailChancePerFrame, trailSize, trailLifetime);
    }
}
