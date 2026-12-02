using UnityEngine;

/// <summary>
/// Habilidad de defensa comprable en `EnergyCenterShop` — mientras esté
/// desbloqueada, cada vez que un goblin golpea al Centro de Energía cuerpo
/// a cuerpo, le devuelve daño automáticamente (mismo mecanismo que el Aura
/// de Espinas del jugador, ver `ThornsAuraAbility`, pero escuchando el
/// `Health.OnDamaged` del CENTRO en vez del jugador).
///
/// Sin nivel propio: el daño del reflejo escala con
/// `PlayerProgress.MeleeDamagePurchases` ("Daño Daga") — misma stat general
/// que ya usa el Aura de Espinas del jugador — en vez de tener una mejora
/// separada solo para esto. Sin cooldown propio: cada golpe recibido
/// refleja, igual que la versión del jugador.
/// </summary>
public class EnergyCenterThornsBarrier : MonoBehaviour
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

    [Header("Radio para encontrar al goblin que pegó (a partir de la posición que ya manda Health.OnDamaged)")]
    [SerializeField] private float findAttackerRadius = 0.5f;

    [Header("Daño del reflejo")]
    [SerializeField] private int minDamage = 2;
    [SerializeField] private int maxDamage = 4;
    [Tooltip("Mismo campo que usa el Aura de Espinas del jugador para \"Daño Daga\" — 1 + Melee Damage Purchases * esto.")]
    [SerializeField] private float damagePerMeleeLevelBonus = 0.5f;

    [Header("Visual (chispazo en el goblin que golpeó)")]
    [SerializeField] private Color particleColor = new Color(0.8f, 0.3f, 0.9f);
    [SerializeField] private int particleCount = 10;
    [SerializeField] private float particleSize = 0.12f;
    [SerializeField] private float particleLifetime = 0.25f;

    private Health health;

    private void Awake()
    {
        health = GetComponent<Health>();
        if (health != null) health.OnDamaged.AddListener(HandleDamaged);
    }

    private void HandleDamaged(int amount, Vector2 sourcePosition)
    {
        // AddListener queda enganchado para siempre, sin importar
        // "enabled" — desactivar el componente (ver PlayerDeathHandler, al
        // morir el jugador o el Centro) no alcanza sola para frenar esto,
        // así que se chequea acá mismo.
        if (!enabled) return;
        if (!(Upgrades != null && Upgrades.ThornsBarrier)) return;

        GoblinAI attacker = FindGoblinAt(sourcePosition);
        if (attacker == null || health.LastDamageSourceName != attacker.AttackSourceName) return;

        Health attackerHealth = attacker.GetComponent<Health>();
        if (attackerHealth == null || attackerHealth.CurrentHealth <= 0) return;

        float multiplier = 1f + PlayerProgress.MeleeDamagePurchases * damagePerMeleeLevelBonus;
        int baseDamage = Mathf.Max(1, Mathf.RoundToInt(Random.Range(minDamage, maxDamage + 1) * multiplier));
        int damage = CritSystem.Roll(baseDamage, out bool isCrit);
        attackerHealth.TakeDamage(damage, transform.position, "Barrera de Espinas", isCrit: isCrit);
        FreezeOnHitSystem.TryApply(attackerHealth);

        ArrowFx.Burst(sourcePosition, particleCount, particleColor, particleSize, particleLifetime, 0.2f);
    }

    private GoblinAI FindGoblinAt(Vector2 position)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(position, findAttackerRadius);
        foreach (Collider2D hit in hits)
        {
            GoblinAI goblin = hit.GetComponent<GoblinAI>();
            if (goblin != null) return goblin;
        }

        return null;
    }
}
