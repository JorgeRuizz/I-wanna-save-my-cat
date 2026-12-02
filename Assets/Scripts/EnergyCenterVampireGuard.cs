using UnityEngine;

/// <summary>
/// Habilidad de defensa comprable en `EnergyCenterShop` — un guardián a
/// distancia que dispara un proyectil (reusa `BoneProjectile`, mismo
/// mecanismo que Hueso Rebotante/la ráfaga del Aura de Espinas) contra el
/// goblin más cercano, PERO solo si entra en `Guard Radius` alrededor del
/// Centro — a diferencia del Vampiro Acompañante del jugador (que sigue al
/// jugador y busca en un radio propio), este se queda fijo defendiendo al
/// Centro nomás.
///
/// Sin nivel propio: el daño escala con `PlayerProgress.DamagePurchases`
/// ("Daño Distancia") y el cooldown con `PlayerProgress.ChargeSpeedPurchases`
/// ("Carga Distancia") — las mismas mejoras generales que ya compra el
/// jugador para sus flechas, en vez de tener una mejora separada.
/// </summary>
public class EnergyCenterVampireGuard : MonoBehaviour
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

    [Header("Alcance y cadencia")]
    [SerializeField] private float guardRadius = 3.5f;
    [SerializeField] private float baseCooldown = 1.4f;
    [Tooltip("Cuánto se acorta el cooldown por cada nivel de \"Carga Distancia\" comprado — 0.08 = -8% por nivel.")]
    [SerializeField] [Range(0f, 0.3f)] private float cooldownReductionPerChargeLevel = 0.08f;
    [Tooltip("El cooldown nunca baja de esta fracción del base, sin importar cuántos niveles de Carga Distancia tengas.")]
    [SerializeField] [Range(0.1f, 1f)] private float minCooldownFraction = 0.35f;

    [Header("Daño")]
    [SerializeField] private int minDamage = 2;
    [SerializeField] private int maxDamage = 4;
    [Tooltip("Mismo campo que usa el Vampiro Acompañante del jugador para \"Daño Distancia\" — 1 + Damage Purchases * esto.")]
    [SerializeField] private float damagePerRangedLevelBonus = 0.28f;

    [Header("Proyectil (reusa BoneProjectile — vuelo recto, un solo impacto)")]
    [SerializeField] private float boltSpeed = 8f;
    [SerializeField] private float hitRadius = 0.35f;
    [SerializeField] private Sprite boltSprite;
    [SerializeField] private float boltScale = 0.3f;
    [SerializeField] private float spinDegreesPerSecond = 360f;
    [SerializeField] private Color boltColor = new Color(0.55f, 0.15f, 0.65f);
    [SerializeField] private LayerMask obstacleLayerMask = 1 << 8;

    private float cooldownTimer;

    private void Update()
    {
        // El piso esta limpio: no hay a quien pegarle (ver `PeacefulMode`).
        if (PeacefulMode.Active) return;

        if (!(Upgrades != null && Upgrades.VampireGuard)) return;

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer > 0f) return;

        Health target = FindNearestGoblin();
        if (target == null) return;

        Fire(target);
        cooldownTimer = GetEffectiveCooldown();
    }

    private float GetEffectiveCooldown()
    {
        float reduction = PlayerProgress.ChargeSpeedPurchases * cooldownReductionPerChargeLevel;
        return baseCooldown * Mathf.Max(minCooldownFraction, 1f - reduction);
    }

    private void Fire(Health target)
    {
        float multiplier = 1f + PlayerProgress.DamagePurchases * damagePerRangedLevelBonus;
        Vector2 dir = ((Vector2)target.transform.position - (Vector2)transform.position).normalized;

        GameObject go = new GameObject("GuardiaBolt");
        BoneProjectile bolt = go.AddComponent<BoneProjectile>();
        bolt.Launch(transform.position, dir, boltSpeed, minDamage, maxDamage, multiplier, hitRadius, 0, 3f,
            obstacleLayerMask, boltSprite, boltScale, spinDegreesPerSecond, boltColor, 0.4f, 0.08f, 0.18f,
            "Vampiro Guardia");
    }

    private Health FindNearestGoblin()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, guardRadius);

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

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.55f, 0.15f, 0.65f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, guardRadius);
    }
}
