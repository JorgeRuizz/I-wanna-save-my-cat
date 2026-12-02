using UnityEngine;

/// <summary>
/// Reports player damage dealt to a hostile created by a particular Rift.
/// The source label lets environmental and enemy-on-enemy damage pass without
/// feeding the Rift's tension meter.
/// </summary>
[RequireComponent(typeof(Health))]
public sealed class RiftSpawnedEnemyTension : MonoBehaviour
{
    private Health health;
    private RiftAttackController sourceController;
    private int lastObservedHealth;

    public static void Attach(GameObject spawnedEnemy, SpawnPointObjective sourceRift)
    {
        if (spawnedEnemy == null || sourceRift == null) return;

        RiftSpawnedEnemyTension reporter = spawnedEnemy.GetComponent<RiftSpawnedEnemyTension>();
        if (reporter == null) reporter = spawnedEnemy.AddComponent<RiftSpawnedEnemyTension>();
        reporter.Setup(sourceRift);
    }

    private void Awake()
    {
        CacheHealth();
    }

    public void Setup(SpawnPointObjective sourceRift)
    {
        Detach();
        CacheHealth();
        sourceController = sourceRift != null
            ? sourceRift.GetComponent<RiftAttackController>()
            : null;
        if (health == null || sourceController == null) return;

        lastObservedHealth = health.CurrentHealth;
        health.OnDamaged.AddListener(HandleDamaged);
        health.OnHealthChanged.AddListener(ObserveHealingOrRestore);
    }

    private void CacheHealth()
    {
        if (health == null) health = GetComponent<Health>();
    }

    private void ObserveHealingOrRestore(int current, int max)
    {
        // Health.OnHealthChanged precedes OnDamaged. Keep the pre-hit value
        // until HandleDamaged can measure the actual (non-overkill) damage.
        if (current >= lastObservedHealth) lastObservedHealth = current;
    }

    private void HandleDamaged(int amount, Vector2 sourcePosition)
    {
        if (health == null || sourceController == null) return;

        int current = health.CurrentHealth;
        int appliedDamage = Mathf.Min(Mathf.Max(0, amount),
            Mathf.Max(0, lastObservedHealth - current));
        lastObservedHealth = current;
        if (appliedDamage <= 0 || !IsPlayerDamageSource(health.LastDamageSourceName)) return;

        sourceController.RegisterSpawnedEnemyDamage(appliedDamage);
    }

    private static bool IsPlayerDamageSource(string sourceName)
    {
        if (string.IsNullOrEmpty(sourceName)) return false;
        if (sourceName == PlayerMelee.SourceName
            || sourceName == "Fuego"
            || sourceName == "Veneno"
            || sourceName == "Boomerang"
            || sourceName == "Cañón de Meteoritos"
            || sourceName == "Meteoro Dirigido"
            || sourceName == "Meteoro"
            || sourceName == "Orbe Orbital"
            || sourceName == "Lluvia de Rocas"
            || sourceName == "Esquirla Lunar"
            || sourceName == "Hacha Voladora"
            || sourceName == "Daga Arrojadiza"
            || sourceName == "Látigo"
            || sourceName == "Tormenta Eléctrica"
            || sourceName == "Hueso")
            return true;

        // Arrow types use a shared family of labels; arrow light does not
        // damage, so it cannot reach this event in the first place.
        return sourceName.StartsWith("Flecha ") || sourceName == "Flecha";
    }

    private void OnDestroy()
    {
        Detach();
    }

    private void Detach()
    {
        if (health == null) return;
        health.OnDamaged.RemoveListener(HandleDamaged);
        health.OnHealthChanged.RemoveListener(ObserveHealingOrRestore);
    }
}
