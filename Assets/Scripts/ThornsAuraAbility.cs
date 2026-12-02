using UnityEngine;

/// <summary>
/// Habilidad especial PASIVA "Aura de Espinas" — no tiene cooldown ni
/// Update() propio de verdad: se queda escuchando `Health.OnDamaged` del
/// jugador (el mismo evento que ya usa HitFeedback para el flash/knockback)
/// y, cada vez que el daño vino de un golpe cuerpo a cuerpo de CUALQUIER
/// enemigo basado en GoblinAI (Goblin, Serpiente, Rata, los que se sumen),
/// le devuelve daño automáticamente al que golpeó — sin que el jugador haga
/// nada.
///
/// El atacante se identifica por posición: `Health.OnDamaged` ya manda la
/// posición exacta de quien pegó (GoblinAI pasa su propio transform.position
/// al llamar TakeDamage), así que alcanza con buscar qué GoblinAI hay
/// parado justo ahí en ese instante — y para confirmar que el golpe fue DE
/// VERDAD un ataque cuerpo a cuerpo suyo (no, por ejemplo, un tic de veneno
/// que resulta estar cerca de otro enemigo vivo), se compara el nombre de
/// origen del golpe contra el `AttackSourceName` propio de ESE atacante, no
/// contra un string fijo — así funciona igual para cualquier tipo de
/// enemigo sin tener que acordarse de sumarlo acá cada vez.
///
/// Mejora propia en la Tienda de Habilidades — UN solo botón, 5 niveles
/// (`PlayerProgress.ThornsAuraUpgradePurchases`), sin tocar el daño (ese
/// sigue en "Daño Daga" de la tienda general, para el reflejo Y para la
/// ráfaga nueva). El reflejo al atacante de arriba NO cambia con ningún
/// nivel — lo que agrega la mejora es una mecánica nueva:
/// - Desde el nivel 1: cada vez que te golpean, ADEMÁS del reflejo, sale
///   una ráfaga de espinas en 360° (reusa `BoneProjectile`, sin rebote —
///   un solo golpe las destruye) dañando a cualquier OTRO goblin cercano.
///   Tiene su propio cooldown interno (no ligado a ninguna stat general)
///   solo para no saturar si te pegan varias veces seguidas.
/// - Nivel 2: +4 espinas. Nivel 5: +4 espinas más.
/// - Nivel 3: cooldown interno de la ráfaga -40%.
/// - Nivel 4: radio de golpe +25% y distancia +30%, juntos.
/// Ver GetBurstSpineCount/GetBurstCooldown/GetSpineHitRadius/GetSpineLifetime.
/// </summary>
public class ThornsAuraAbility : MonoBehaviour
{
    [Header("Radio para encontrar al goblin que pegó (a partir de la posición que ya manda Health.OnDamaged)")]
    [SerializeField] private float findAttackerRadius = 0.5f;

    [Header("Daño (reflejo al atacante Y ráfaga de espinas nueva usan el mismo rango/escala)")]
    [SerializeField] private int minDamage = 2;
    [SerializeField] private int maxDamage = 4;

    [Header("Pega más fuerte con cada nivel comprado de \"Daño Daga\" en la tienda (no depende de la ronda)")]
    [SerializeField] private float damagePerMeleeLevelBonus = 0.5f;

    [Header("Visual (chispazo en el goblin que te golpeó)")]
    [SerializeField] private Color particleColor = new Color(0.8f, 0.3f, 0.9f);
    [SerializeField] private int particleCount = 10;
    [SerializeField] private float particleSize = 0.12f;
    [SerializeField] private float particleLifetime = 0.25f;

    [Header("Indicador en el HUD (solo ícono, sin selección — es pasiva, siempre está activa sola)")]
    [SerializeField] private GameObject thornsHudRow;

    [Header("Mejora propia \"Aura de Espinas\" en la Tienda de Habilidades (tope 5, un solo botón — desde el nivel 1 desbloquea la ráfaga, ver resumen de la clase arriba)")]
    [SerializeField] private int burstSpineCount = 6;
    [SerializeField] private int burstSpineCountBonusAtLevel2 = 4;
    [SerializeField] private int burstSpineCountBonusAtLevel5 = 4;
    [Tooltip("Cooldown interno de la ráfaga (no depende de ninguna stat general) — solo para no saturar si te pegan varias veces seguidas en poco tiempo.")]
    [SerializeField] private float burstInternalCooldown = 1f;
    [SerializeField] [Range(0f, 1f)] private float burstCooldownReductionAtLevel3 = 0.4f;
    [SerializeField] private float burstHitRadiusBonusAtLevel4 = 0.25f;
    [SerializeField] private float burstDistanceBonusAtLevel4 = 0.3f;

    [Header("Vuelo de las espinas de la ráfaga (línea recta, SIN rebote — un solo golpe las destruye, a diferencia del Hueso Rebotante)")]
    [SerializeField] private float spineSpeed = 9f;
    [SerializeField] private float spineHitRadius = 0.3f;
    [SerializeField] private float spineMaxLifetime = 0.6f;
    [SerializeField] private Sprite spineSprite;
    [SerializeField] private float spineScale = 0.3f;
    [SerializeField] private float spineSpinDegreesPerSecond = 400f;
    [SerializeField] private LayerMask obstacleLayerMask = 1 << 8;

    private Health health;
    private float burstCooldownTimer;

    private void Awake()
    {
        health = GetComponent<Health>();
        if (health != null) health.OnDamaged.AddListener(HandleDamaged);
    }

    private void Update()
    {
        if (thornsHudRow != null) thornsHudRow.SetActive(PlayerProgress.ThornsAuraUnlocked);
        // La partida todavia no empezo: ver `AbilityAutoFire`.
        if (AbilityAutoFire.Paused) return;

        if (burstCooldownTimer > 0f) burstCooldownTimer -= Time.deltaTime;
    }

    private void HandleDamaged(int amount, Vector2 sourcePosition)
    {
        if (!PlayerProgress.ThornsAuraUnlocked) return;

        GoblinAI attacker = FindGoblinAt(sourcePosition);
        if (attacker == null || health.LastDamageSourceName != attacker.AttackSourceName) return;

        Health attackerHealth = attacker.GetComponent<Health>();
        if (attackerHealth != null && attackerHealth.CurrentHealth > 0)
        {
            float multiplier = 1f + PlayerProgress.MeleeDamagePurchases * damagePerMeleeLevelBonus;
            int baseDamage = Mathf.Max(1, Mathf.RoundToInt(Random.Range(minDamage, maxDamage + 1) * multiplier));
            int damage = CritSystem.Roll(baseDamage, out bool isCrit);
            attackerHealth.TakeDamage(damage, transform.position, "Aura de Espinas", isCrit: isCrit);
            FreezeOnHitSystem.TryApply(attackerHealth);

            ArrowFx.Burst(sourcePosition, particleCount, particleColor, particleSize, particleLifetime, 0.2f);
        }

        TryFireSpineBurst();
    }

    /// <summary>+4 en el nivel 2, +4 más en el nivel 5.</summary>
    private int GetBurstSpineCount()
    {
        int level = PlayerProgress.ThornsAuraUpgradePurchases;
        int count = burstSpineCount;
        if (level >= 2) count += burstSpineCountBonusAtLevel2;
        if (level >= 5) count += burstSpineCountBonusAtLevel5;
        return count;
    }

    /// <summary>-40% una sola vez, al llegar al nivel 3 de la mejora.</summary>
    private float GetBurstCooldown()
    {
        bool boosted = PlayerProgress.ThornsAuraUpgradePurchases >= 3;
        return boosted ? burstInternalCooldown * (1f - burstCooldownReductionAtLevel3) : burstInternalCooldown;
    }

    /// <summary>+25% una sola vez, al llegar al nivel 4 de la mejora.</summary>
    private float GetSpineHitRadius()
    {
        bool boosted = PlayerProgress.ThornsAuraUpgradePurchases >= 4;
        return boosted ? spineHitRadius * (1f + burstHitRadiusBonusAtLevel4) : spineHitRadius;
    }

    /// <summary>+30% una sola vez, al llegar al nivel 4 de la mejora (más
    /// tiempo de vida = llegan más lejos antes de perderse).</summary>
    private float GetSpineLifetime()
    {
        bool boosted = PlayerProgress.ThornsAuraUpgradePurchases >= 4;
        return boosted ? spineMaxLifetime * (1f + burstDistanceBonusAtLevel4) : spineMaxLifetime;
    }

    /// <summary>Ráfaga de espinas en 360° — desbloqueada desde el nivel 1
    /// de la mejora propia. Sin nivel comprado, no hace nada (el Aura se
    /// queda exactamente como antes, solo con el reflejo al atacante).</summary>
    private void TryFireSpineBurst()
    {
        if (PlayerProgress.ThornsAuraUpgradePurchases < 1) return;
        if (burstCooldownTimer > 0f) return;

        burstCooldownTimer = GetBurstCooldown();

        int count = GetBurstSpineCount();
        float angleStep = 360f / count;
        float startAngle = Random.Range(0f, 360f);
        float multiplier = 1f + PlayerProgress.MeleeDamagePurchases * damagePerMeleeLevelBonus;
        float effHitRadius = GetSpineHitRadius();
        float effLifetime = GetSpineLifetime();

        for (int i = 0; i < count; i++)
        {
            float angleRad = (startAngle + angleStep * i) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));

            GameObject go = new GameObject("EspinaRafaga");
            BoneProjectile spine = go.AddComponent<BoneProjectile>();
            spine.Launch(transform.position, dir, spineSpeed, minDamage, maxDamage, multiplier, effHitRadius, 0, effLifetime,
                obstacleLayerMask, spineSprite, spineScale, spineSpinDegreesPerSecond, particleColor, 0.4f, 0.08f, 0.18f,
                "Aura de Espinas");
        }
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
