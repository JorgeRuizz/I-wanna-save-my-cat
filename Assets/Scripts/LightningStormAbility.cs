using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Habilidad especial PASIVA "Tormenta Eléctrica" — cada cierto tiempo caen
/// SOLOS (sin que el jugador haga nada ni apunte a nadie) varios rayos desde
/// el cielo sobre goblins al AZAR, pero SOLO entre los que estén realmente
/// visibles en la cámara del jugador ahora mismo (no un radio fijo — un
/// radio no respeta hacia dónde está scrolleada la cámara, y goblins fuera
/// de pantalla terminaban con el rayo "naciendo" en la mitad de la vista en
/// vez de desde afuera). No le pega a todos los que se ven, solo a los que
/// le toque en el sorteo.
///
/// Reusa el mismo dibujo de rayo que ya existe para la Flecha de Rayo
/// (`LightningBoltFx`, un zigzag con halo + núcleo brillante) armando una
/// "cadena" falsa de 2 puntos por cada rayo: un punto arriba, afuera de lo
/// que se alcanza a ver (justo por encima del borde superior de la cámara,
/// no una altura fija) y el goblin de verdad — así el rayo siempre se ve
/// entrando desde afuera de la pantalla, nunca apareciendo de la nada a
/// mitad de la vista.
///
/// Cuántos rayos caen por tormenta es aleatorio entre 1 y el máximo actual
/// — el máximo empieza en 2 y sube con la mejora propia de esta habilidad
/// en la Tienda (ver abajo), no con una stat general del jugador.
///
/// Mejora propia en la Tienda de Habilidades — UN solo botón, 5 niveles
/// (`PlayerProgress.LightningStormUpgradePurchases`), sin tocar el daño
/// (ese sigue en "Daño Distancia" de la tienda general). Reemplaza por
/// completo el viejo `PlayerProgress.StormBoltPurchases` (10 niveles, solo
/// cantidad de rayos, nunca se llegó a conectar en el Editor):
/// - Niveles 1 y 3: cooldown y densidad (intervalo entre rayos) bajan
///   JUNTOS en el mismo nivel.
/// - Nivel 4: margen de borde de pantalla -60% (alcanza a golpear goblins
///   más cerca del borde de la vista).
/// - Nivel 2: +2 rayos máximos. Nivel 5: +2 rayos máximos más.
/// Ver GetEffectiveCooldown/GetGapMultiplier/GetViewportEdgeMargin/
/// GetBoltCountBonus.
/// </summary>
public class LightningStormAbility : MonoBehaviour
{
    [Header("Cooldown entre tormentas (mejora propia \"Tormenta Eléctrica\" en la Tienda de Habilidades — ya NO depende de \"Carga Flecha\")")]
    [SerializeField] private float cooldown = 15f;
    [Tooltip("Si no hay ningún goblin visible en cámara, en vez de esperar el cooldown completo reintenta después de este ratito.")]
    [SerializeField] private float noTargetRetryDelay = 0.5f;

    [Header("Solo afecta a goblins realmente visibles en la cámara del jugador (no un radio fijo)")]
    [Tooltip("Margen desde el borde de la pantalla (0 a 0.45, en fracción de la vista) que NO cuenta como \"visible\" — un goblin justo pegado al borde, medio cortado, no cuenta.")]
    [SerializeField] [Range(0f, 0.45f)] private float viewportEdgeMargin = 0.05f;

    [Header("Cantidad de rayos por tormenta (al azar entre 1 y el máximo actual)")]
    [SerializeField] private int minBolts = 1;
    [Tooltip("Máximo SIN comprar la mejora propia de esta habilidad en la Tienda.")]
    [SerializeField] private int baseMaxBolts = 2;
    [SerializeField] private float minGapBetweenBolts = 0.12f;
    [SerializeField] private float maxGapBetweenBolts = 0.3f;

    [Header("Mejora propia \"Tormenta Eléctrica\" en la Tienda de Habilidades (tope 5, un solo botón — ver resumen de la clase arriba)")]
    [Tooltip("Cooldown y densidad (intervalo entre rayos) bajan juntos en los niveles 1 y 3 de la mejora.")]
    [SerializeField] private float cooldownReductionPerStep = 0.15f;
    [SerializeField] private float gapReductionPerStep = 0.4f;
    [Tooltip("Se resta una sola vez al llegar al nivel 4 de la mejora (fracción del margen actual, no puntos absolutos).")]
    [SerializeField] [Range(0f, 1f)] private float viewportMarginReductionAtLevel4 = 0.6f;
    [Tooltip("Rayos máximos extra: +2 en el nivel 2, +2 más en el nivel 5.")]
    [SerializeField] private int boltCountBonusAtLevel2 = 2;
    [SerializeField] private int boltCountBonusAtLevel5 = 2;

    [Header("Cada rayo cae desde justo arriba del borde superior de la cámara (solo visual, no afecta el daño)")]
    [SerializeField] private float skyMarginAboveCamera = 1.5f;
    [SerializeField] private float jitter = 0.25f;
    [SerializeField] private int segments = 6;
    [SerializeField] private float boltRevealDelay = 0.03f;

    [Header("Daño (una vez por goblin por rayo)")]
    [SerializeField] private int minDamage = 4;
    [SerializeField] private int maxDamage = 7;

    [Header("Pega más fuerte con cada nivel comprado de \"Daño Distancia\" en la tienda (no depende de la ronda)")]
    [SerializeField] private float damagePerRangedLevelBonus = 0.28f;

    [Header("Visual")]
    [SerializeField] private Color coreColor = new Color(0.85f, 0.95f, 1f);
    [SerializeField] private Color glowColor = new Color(0.3f, 0.6f, 1f, 0.6f);
    [SerializeField] private Color particleColor = new Color(0.6f, 0.85f, 1f);

    [Header("Indicador en el HUD (solo ícono, sin selección — es pasiva, siempre está activa sola)")]
    [SerializeField] private GameObject stormHudRow;

    private float cooldownTimer;

    private void Update()
    {
        if (stormHudRow != null) stormHudRow.SetActive(PlayerProgress.LightningStormUnlocked);

        if (!PlayerProgress.LightningStormUnlocked) return;

        // La partida todavia no empezo: ver `AbilityAutoFire`.
        if (AbilityAutoFire.Paused) return;

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer > 0f) return;

        List<Health> eligible = FindGoblinsInView();

        if (eligible.Count == 0)
        {
            cooldownTimer = noTargetRetryDelay;
            return;
        }

        cooldownTimer = GetEffectiveCooldown();

        int maxBolts = Mathf.Max(minBolts, baseMaxBolts + GetBoltCountBonus());
        int count = Mathf.Min(eligible.Count, Random.Range(minBolts, maxBolts + 1));

        StartCoroutine(StormRoutine(PickRandomDistinct(eligible, count)));
    }

    /// <summary>Cuántos de los 2 niveles "de cooldown/densidad" (1 y 3) ya
    /// están comprados — el mismo conteo alimenta tanto el cooldown como la
    /// densidad, así bajan siempre JUNTOS en los mismos niveles.</summary>
    private int GetCooldownDensitySteps()
    {
        int level = PlayerProgress.LightningStormUpgradePurchases;
        int steps = 0;
        if (level >= 1) steps++;
        if (level >= 3) steps++;
        return steps;
    }

    private float GetEffectiveCooldown()
    {
        return cooldown / (1f + GetCooldownDensitySteps() * cooldownReductionPerStep);
    }

    /// <summary>Multiplica el intervalo entre rayos — baja junto con el
    /// cooldown, en los mismos niveles (ver GetCooldownDensitySteps).</summary>
    private float GetGapMultiplier()
    {
        return 1f / (1f + GetCooldownDensitySteps() * gapReductionPerStep);
    }

    /// <summary>Achica el margen de borde (más área "visible" cuenta) una
    /// sola vez, al llegar al nivel 4 de la mejora.</summary>
    private float GetViewportEdgeMargin()
    {
        bool boosted = PlayerProgress.LightningStormUpgradePurchases >= 4;
        return boosted ? viewportEdgeMargin * (1f - viewportMarginReductionAtLevel4) : viewportEdgeMargin;
    }

    /// <summary>+2 en el nivel 2, +2 más en el nivel 5.</summary>
    private int GetBoltCountBonus()
    {
        int level = PlayerProgress.LightningStormUpgradePurchases;
        int bonus = 0;
        if (level >= 2) bonus += boltCountBonusAtLevel2;
        if (level >= 5) bonus += boltCountBonusAtLevel5;
        return bonus;
    }

    private IEnumerator StormRoutine(List<Health> targets)
    {
        float multiplier = 1f + PlayerProgress.DamagePurchases * damagePerRangedLevelBonus;
        float gapMultiplier = GetGapMultiplier();

        for (int i = 0; i < targets.Count; i++)
        {
            StrikeBolt(targets[i], multiplier);

            if (i < targets.Count - 1)
            {
                yield return new WaitForSeconds(Random.Range(minGapBetweenBolts, maxGapBetweenBolts) * gapMultiplier);
            }
        }
    }

    private void StrikeBolt(Health health, float multiplier)
    {
        if (health == null || health.CurrentHealth <= 0) return;

        Vector2 targetPos = health.transform.position;
        Vector2 skyPoint = GetSkyPoint(targetPos);

        int baseDamage = Mathf.Max(1, Mathf.RoundToInt(Random.Range(minDamage, maxDamage + 1) * multiplier));

        var hops = new List<LightningHop>
        {
            new LightningHop(null, skyPoint, 0),
            new LightningHop(health, targetPos, baseDamage)
        };

        LightningBoltFx.PlayChain(hops, coreColor, glowColor, jitter, segments, boltRevealDelay, particleColor, "Tormenta Eléctrica");
    }

    /// <summary>Barrido de escena (no por radio): solo entran los goblins
    /// que la cámara del jugador esté mostrando de verdad ahora mismo. Se
    /// llama nada más una vez por tormenta (cada ~15s), así que un
    /// FindObjectsOfType acá no pesa nada.</summary>
    private List<Health> FindGoblinsInView()
    {
        Camera cam = Camera.main;
        float margin = GetViewportEdgeMargin();
        List<Health> result = new List<Health>();

        foreach (GoblinAI goblin in FindObjectsOfType<GoblinAI>())
        {
            Health health = goblin.GetComponent<Health>();
            if (health == null || health.CurrentHealth <= 0) continue;
            if (!IsInView(cam, goblin.transform.position, margin)) continue;

            result.Add(health);
        }

        // Las Grietas también cuentan como blanco válido (ver
        // EnemyTargeting) — acá no se puede reusar ese helper tal cual
        // (necesita un Collider2D/Component de un OverlapCircle, esto es
        // un barrido de escena entero) así que se repite el mismo criterio
        // a mano: viva y con Health.
        foreach (SpawnPointObjective rift in FindObjectsOfType<SpawnPointObjective>())
        {
            if (!rift.IsAlive) continue;

            Health health = rift.GetComponent<Health>();
            if (health == null) continue;
            if (!IsInView(cam, rift.transform.position, margin)) continue;

            result.Add(health);
        }

        return result;
    }

    private bool IsInView(Camera cam, Vector2 worldPos, float margin)
    {
        if (cam == null) return true;

        Vector3 viewportPos = cam.WorldToViewportPoint(worldPos);
        return viewportPos.z > 0f
            && viewportPos.x >= margin && viewportPos.x <= 1f - margin
            && viewportPos.y >= margin && viewportPos.y <= 1f - margin;
    }

    /// <summary>Punto de partida del rayo: justo por encima del borde
    /// superior de lo que la cámara alcanza a mostrar en este momento (no
    /// una altura fija sobre el goblin) — así siempre entra desde afuera de
    /// la vista, sin importar dónde esté parado el goblin dentro de ella.</summary>
    private Vector2 GetSkyPoint(Vector2 targetPos)
    {
        Camera cam = Camera.main;
        if (cam != null && cam.orthographic)
        {
            float topY = cam.transform.position.y + cam.orthographicSize;
            return new Vector2(targetPos.x, topY + skyMarginAboveCamera);
        }

        return targetPos + Vector2.up * (skyMarginAboveCamera + 5f);
    }

    private static List<Health> PickRandomDistinct(List<Health> source, int count)
    {
        List<Health> pool = new List<Health>(source);
        List<Health> picked = new List<Health>();

        for (int i = 0; i < count && pool.Count > 0; i++)
        {
            int idx = Random.Range(0, pool.Count);
            picked.Add(pool[idx]);
            pool.RemoveAt(idx);
        }

        return picked;
    }
}
