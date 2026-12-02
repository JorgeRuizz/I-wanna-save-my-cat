using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Habilidad de defensa comprable en `EnergyCenterShop` — mientras esté
/// desbloqueada, el Centro de Energía ataca solo, cuerpo a cuerpo, con un
/// cono de `Attack Angle` grados apuntando al goblin más cercano — golpea a
/// TODOS los que entren en ese cono a la vez, exactamente igual que el
/// ataque de `PlayerMelee` (mismo algoritmo de barrido de partículas
/// incluido), solo que el "aim" no lo elige el jugador con el mouse: lo
/// calcula solo, apuntando al enemigo más cercano en cada golpe.
///
/// Sin nivel propio — escala sola con las mismas mejoras generales que ya
/// compra el jugador para su propia daga, ninguna mejora separada:
/// - Daño: `PlayerProgress.MeleeDamagePurchases` ("Daño Daga").
/// - Cooldown: `PlayerProgress.MeleeSpeedPurchases` ("Carga Daga").
/// - Alcance: `PlayerProgress.MeleeRangeBonus` ("Distancia Daga") — el radio
///   arranca chico a propósito (`Base Attack Radius`) y crece exactamente lo
///   mismo que crece el alcance de la daga del jugador por cada nivel que
///   compre, en vez de tener un número grande fijo desde que se desbloquea.
/// </summary>
public class EnergyCenterAutoDagger : MonoBehaviour
{
    /// <summary>Las defensas de ESTE Centro. Se busca una vez y se guarda:
    /// esto se consulta por cuadro.
    ///
    /// Antes se preguntaba a `EnergyCenterProgress`, que era global — y con
    /// dos Centros en el piso, comprarle esta defensa a uno se la regalaba al
    /// otro. Ver `EnergyCenterUpgrades`.</summary>
    private EnergyCenterUpgrades upgrades;

    private EnergyCenterUpgrades Upgrades =>
        upgrades != null ? upgrades : (upgrades = GetComponent<EnergyCenterUpgrades>());

    [Header("Alcance, ángulo y cadencia")]
    [Tooltip("Radio de partida, ANTES de sumarle lo que el jugador tenga comprado de \"Distancia Daga\" (PlayerProgress.MeleeRangeBonus) — a propósito chico, para que recién comprando esa mejora general el Centro alcance más lejos.")]
    [SerializeField] private float baseAttackRadius = 1f;
    [Tooltip("Ancho del cono de ataque, apuntando siempre al goblin más cercano — mismo concepto que Attack Angle de PlayerMelee, pero bastante más angosto (esto ataca solo, sin que el jugador apunte).")]
    [SerializeField] private float attackAngle = 45f;
    [SerializeField] private float baseCooldown = 1f;
    [Tooltip("Cuánto se acorta el cooldown por cada nivel de \"Carga Daga\" comprado — 0.08 = -8% por nivel.")]
    [SerializeField] [Range(0f, 0.3f)] private float cooldownReductionPerMeleeChargeLevel = 0.08f;
    [Tooltip("El cooldown nunca baja de esta fracción del base, sin importar cuántos niveles de Carga Daga tengas.")]
    [SerializeField] [Range(0.1f, 1f)] private float minCooldownFraction = 0.35f;

    [Header("Daño")]
    [SerializeField] private int minDamage = 2;
    [SerializeField] private int maxDamage = 4;
    [Tooltip("Mismo campo que usa PlayerMelee/ThornsAuraAbility para \"Daño Daga\" — 1 + Melee Damage Purchases * esto.")]
    [SerializeField] private float damagePerMeleeLevelBonus = 0.5f;

    [Header("Visual (chispazo en cada goblin golpeado)")]
    [SerializeField] private Color particleColor = new Color(0.9f, 0.85f, 0.3f);
    [SerializeField] private int particleCount = 8;
    [SerializeField] private float particleSize = 0.1f;
    [SerializeField] private float particleLifetime = 0.2f;

    [Header("Navajazo — barrido de partículas a lo largo del cono, calco de PlayerMelee.SlashEffectRoutine (mismo algoritmo y mismo tipo de partícula)")]
    [SerializeField] private Color whipColor = Color.white;
    [SerializeField] private int whipParticleCount = 8;
    [SerializeField] private float whipParticleSize = 0.18f;
    [SerializeField] private float whipSweepDuration = 0.06f;
    [SerializeField] private float whipParticleLifetimeMultiplier = 2f;

    private float WhipParticleLifetime => whipSweepDuration * whipParticleLifetimeMultiplier;

    private float cooldownTimer;

    private void Update()
    {
        // El piso esta limpio: no hay a quien pegarle (ver `PeacefulMode`).
        if (PeacefulMode.Active) return;

        if (!(Upgrades != null && Upgrades.AutoDagger)) return;

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer > 0f) return;

        Health nearest = FindNearestGoblin();
        if (nearest == null) return;

        Vector2 aim = ((Vector2)nearest.transform.position - (Vector2)transform.position).normalized;
        List<Health> targets = FindGoblinsInCone(aim);
        if (targets.Count == 0) return;

        Attack(targets, aim);
        cooldownTimer = GetEffectiveCooldown();
    }

    private float GetEffectiveRadius()
    {
        return baseAttackRadius + PlayerProgress.MeleeRangeBonus;
    }

    private float GetEffectiveCooldown()
    {
        float reduction = PlayerProgress.MeleeSpeedPurchases * cooldownReductionPerMeleeChargeLevel;
        return baseCooldown * Mathf.Max(minCooldownFraction, 1f - reduction);
    }

    private void Attack(List<Health> targets, Vector2 aim)
    {
        float multiplier = 1f + PlayerProgress.MeleeDamagePurchases * damagePerMeleeLevelBonus;

        foreach (Health health in targets)
        {
            if (health.CurrentHealth <= 0) continue;

            int baseDamage = Mathf.Max(1, Mathf.RoundToInt(Random.Range(minDamage, maxDamage + 1) * multiplier));
            int damage = CritSystem.Roll(baseDamage, out bool isCrit);
            health.TakeDamage(damage, transform.position, "Daga del Centro", isCrit: isCrit);
            FreezeOnHitSystem.TryApply(health);

            ArrowFx.Burst(health.transform.position, particleCount, particleColor, particleSize, particleLifetime, 0.15f);
        }

        StartCoroutine(SlashEffectRoutine(aim, GetEffectiveRadius()));
    }

    /// <summary>Calco casi literal de PlayerMelee.SlashEffectRoutine —
    /// mismo barrido por tiempo transcurrido (no un WaitForSeconds por
    /// partícula, ver el comentario original ahí para el detalle de por
    /// qué), mismo cálculo de ángulos, mismo tipo de partícula.</summary>
    private IEnumerator SlashEffectRoutine(Vector2 aim, float range)
    {
        float baseAngle = Mathf.Atan2(aim.y, aim.x);
        float halfAngle = attackAngle * 0.5f * Mathf.Deg2Rad;

        Vector2 startDir = new Vector2(Mathf.Cos(baseAngle + halfAngle), Mathf.Sin(baseAngle + halfAngle));
        Vector2 endDir = new Vector2(Mathf.Cos(baseAngle - halfAngle), Mathf.Sin(baseAngle - halfAngle));
        bool flipSweep = Mathf.Abs(startDir.y - endDir.y) >= Mathf.Abs(startDir.x - endDir.x)
            ? startDir.y < endDir.y
            : startDir.x > endDir.x;

        int count = Mathf.Max(1, whipParticleCount);
        int denom = Mathf.Max(1, count - 1);

        int spawned = 0;
        float elapsed = 0f;

        while (spawned < count)
        {
            float threshold = spawned * (whipSweepDuration / denom);

            while (spawned < count && elapsed >= threshold)
            {
                float t = spawned / (float)denom;
                if (flipSweep) t = 1f - t;

                float sweepAngle = baseAngle + halfAngle - t * (halfAngle * 2f);
                Vector2 pos = (Vector2)transform.position + new Vector2(Mathf.Cos(sweepAngle), Mathf.Sin(sweepAngle)) * range;

                SpawnWhipParticle(pos);
                spawned++;
                threshold = spawned * (whipSweepDuration / denom);
            }

            if (spawned >= count) yield break;

            yield return null;
            elapsed += Time.deltaTime;
        }
    }

    private void SpawnWhipParticle(Vector2 position)
    {
        GameObject go = new GameObject("CenterDaggerWhipParticle");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * whipParticleSize;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetSquareSprite();
        sr.color = whipColor;
        sr.sortingOrder = 10;

        StartCoroutine(FadeAndDestroy(go, sr));
    }

    private IEnumerator FadeAndDestroy(GameObject go, SpriteRenderer sr)
    {
        float lifetime = WhipParticleLifetime;
        float t = 0f;
        Color startColor = sr.color;

        while (t < lifetime)
        {
            t += Time.deltaTime;
            float frac = t / lifetime;
            Color c = startColor;
            c.a = Mathf.Lerp(startColor.a, 0f, frac);
            sr.color = c;
            yield return null;
        }

        Destroy(go);
    }

    private static Sprite squareSprite;

    private static Sprite GetSquareSprite()
    {
        if (squareSprite != null) return squareSprite;

        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.filterMode = FilterMode.Point;
        tex.Apply();

        squareSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        return squareSprite;
    }

    private Health FindNearestGoblin()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, GetEffectiveRadius());

        Health nearest = null;
        float nearestDist = float.MaxValue;

        foreach (Collider2D hit in hits)
        {
            Health health = EnemyTargeting.GetHealth(hit);
            if (health == null) continue;

            float dist = ((Vector2)health.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (dist < nearestDist)
            {
                nearestDist = dist;
                nearest = health;
            }
        }

        return nearest;
    }

    /// <summary>Todos los goblins dentro de rango Y dentro del cono de
    /// Attack Angle alrededor de "aim" — mismo chequeo de ángulo que usa
    /// PlayerMelee.PerformAttack.</summary>
    private List<Health> FindGoblinsInCone(Vector2 aim)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, GetEffectiveRadius());
        List<Health> targets = new List<Health>();

        foreach (Collider2D hit in hits)
        {
            Health health = EnemyTargeting.GetHealth(hit);
            if (health == null) continue;

            Vector2 toTarget = (Vector2)health.transform.position - (Vector2)transform.position;
            if (toTarget.sqrMagnitude < 0.0001f) continue;
            if (Vector2.Angle(aim, toTarget) > attackAngle * 0.5f) continue;

            targets.Add(health);
        }

        return targets;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.9f, 0.85f, 0.3f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, GetEffectiveRadius());
    }
}
