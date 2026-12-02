using UnityEngine;

/// <summary>
/// Habilidad de defensa comprable en `EnergyCenterShop` — "Contragolpe
/// Eléctrico": parecida a Golpe Congelante Propio (ver
/// `EnergyCenterFreezeBurst`), pero con electricidad en vez de hielo — cada
/// vez que un goblin golpea al Centro, sale un contragolpe eléctrico que
/// daña a TODOS los enemigos dentro de "Radius" a la vez.
///
/// A diferencia del de hielo, el cooldown acá es simple y fijo: 10s de
/// punta a punta, sin extenderse por nada — no hay ningún efecto que "dure"
/// después del golpe como el congelamiento, así que no hace falta sumarle
/// nada más.
/// </summary>
public class EnergyCenterElectricBurst : MonoBehaviour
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

    [Header("Área y cooldown")]
    [SerializeField] private float radius = 3.5f;
    [SerializeField] private float cooldown = 10f;

    [Header("Daño")]
    [SerializeField] private int minDamage = 3;
    [SerializeField] private int maxDamage = 6;

    [Header("Visual — rayos quebrados saliendo del Centro hacia afuera, mismo estilo que EnergyCenterEffects/SpawnPointObjective")]
    [SerializeField] private Color boltColor = new Color(0.6f, 0.9f, 1f);
    [SerializeField] private int boltCount = 10;
    [SerializeField] private float boltWidth = 0.05f;
    [Tooltip("Qué tan quebrado se ve cada rayo (0 = línea recta derecha hacia afuera).")]
    [SerializeField] private float boltJitter = 0.15f;
    [SerializeField] private float boltLifetime = 0.2f;

    private Health health;
    private float cooldownTimer;

    private void Awake()
    {
        health = GetComponent<Health>();
        if (health != null) health.OnDamaged.AddListener(HandleDamaged);
    }

    private void Update()
    {
        // El piso esta limpio: no hay a quien pegarle (ver `PeacefulMode`).
        if (PeacefulMode.Active) return;

        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;
    }

    private void HandleDamaged(int amount, Vector2 sourcePosition)
    {
        // AddListener queda enganchado para siempre, sin importar
        // "enabled" — desactivar el componente (ver PlayerDeathHandler, al
        // morir el jugador o el Centro) no alcanza sola para frenar esto,
        // así que se chequea acá mismo.
        if (!enabled) return;
        if (!(Upgrades != null && Upgrades.ElectricBurst)) return;
        if (cooldownTimer > 0f) return;

        DamageGoblinsInRange();
        SpawnBolts();

        cooldownTimer = cooldown;
    }

    private void DamageGoblinsInRange()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, radius);
        foreach (Collider2D hit in hits)
        {
            Health targetHealth = EnemyTargeting.GetHealth(hit);
            if (targetHealth == null) continue;

            int damage = CritSystem.Roll(Random.Range(minDamage, maxDamage + 1), out bool isCrit);
            targetHealth.TakeDamage(damage, transform.position, "Contragolpe Eléctrico", isCrit: isCrit);
            FreezeOnHitSystem.TryApply(targetHealth);
        }
    }

    private void SpawnBolts()
    {
        for (int i = 0; i < boltCount; i++)
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 end = (Vector2)transform.position + dir * radius;
            Vector2 perpendicular = new Vector2(-dir.y, dir.x);
            Vector2 mid = Vector2.Lerp(transform.position, end, 0.5f) + perpendicular * Random.Range(-boltJitter, boltJitter) * radius;

            GameObject go = new GameObject("CenterElectricBolt");
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 3;
            lr.SetPosition(0, transform.position);
            lr.SetPosition(1, mid);
            lr.SetPosition(2, end);
            lr.startWidth = boltWidth;
            lr.endWidth = boltWidth * 0.2f;
            lr.useWorldSpace = true;
            lr.numCapVertices = 4;
            lr.material = EnergyCenterVisualUtils.GetLineMaterial();
            lr.startColor = boltColor;
            Color endColor = boltColor;
            endColor.a = 0f;
            lr.endColor = endColor;
            lr.sortingOrder = 9;

            go.AddComponent<FadingLineRenderer>().Setup(boltLifetime);
        }
    }
}
