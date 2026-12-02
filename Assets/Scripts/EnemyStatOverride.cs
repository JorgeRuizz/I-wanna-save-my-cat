[System.Serializable]
public class EnemyStatOverride
{
    public int maxHealth = 10;
    public int minDamage = 1;
    public int maxDamage = 2;
    public float attackCooldown = 1f;
    public float moveSpeed = 1.5f;
}

public interface IEnemyStatOverride
{
    void ApplyStatOverride(EnemyStatOverride stats);
}
