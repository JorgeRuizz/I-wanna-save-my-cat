using UnityEngine;

/// <summary>
/// El escupitajo de veneno de la Cobra.
///
/// Vuela en línea recta hasta donde estaba el objetivo y le pega a lo primero
/// hostil que toque. NO persigue: una cobra escupe hacia donde ve, y un proyectil
/// que corrige el rumbo convertiría a la Cobra en un arma que no falla nunca —
/// que es justamente lo que no debe ser, porque entonces el jugador dejaría de
/// pelear y la miraría trabajar.
///
/// Usa `Targetable.FindNearestHostile` como criterio de a quién puede dañar, el
/// mismo que los aliados convertidos por la Flecha de Luz: así "de qué lado está
/// cada uno" se decide en un solo lugar del juego.
/// </summary>
public class CobraVenom : MonoBehaviour
{
    private const float MaxLifetime = 2.5f;
    private const float HitRadius = 0.35f;

    private Vector2 direction;
    private float speed;
    private int damage;
    private float remaining = MaxLifetime;

    public static CobraVenom Spawn(Vector2 from, Vector2 to, float speed, int damage)
    {
        GameObject obj = new GameObject("VenenoDeCobra");
        obj.transform.position = new Vector3(from.x, from.y, 0f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = CobraSpriteFactory.Venom;
        renderer.sortingOrder = 6;

        CobraVenom venom = obj.AddComponent<CobraVenom>();

        Vector2 delta = to - from;
        venom.direction = delta.sqrMagnitude > 0.001f ? delta.normalized : Vector2.right;
        venom.speed = speed;
        venom.damage = damage;

        // Apunta hacia donde va: el sprite es una gota con la punta arriba, así
        // que se la rota para que la punta mire al blanco.
        float angle = Mathf.Atan2(venom.direction.y, venom.direction.x) * Mathf.Rad2Deg - 90f;
        obj.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        return venom;
    }

    private void Update()
    {
        remaining -= Time.deltaTime;
        if (remaining <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        transform.position += (Vector3)(direction * speed * Time.deltaTime);

        // Contra las paredes también: un escupitajo que atraviesa la piedra se
        // ve mal y además dejaría a la Cobra disparando a través del mapa.
        if (LavaTerrain.IsBlocked(transform.position))
        {
            Splash();
            return;
        }

        foreach (Collider2D hit in Physics2D.OverlapCircleAll(transform.position, HitRadius))
        {
            GoblinAI enemy = hit.GetComponent<GoblinAI>();
            SpawnPointObjective rift = hit.GetComponent<SpawnPointObjective>();

            bool hostile = (enemy != null && !enemy.IsConvertedAlly) || (rift != null && rift.IsAlive);
            if (!hostile) continue;

            Health health = hit.GetComponent<Health>();
            if (health == null || health.CurrentHealth <= 0) continue;

            health.TakeDamage(damage, transform.position, "Veneno de Cobra");

            Splash();
            return;
        }
    }

    private void Splash()
    {
        ArrowFx.Burst(transform.position, 10, new Color(0.55f, 0.95f, 0.35f), 0.12f, 0.3f, 0.3f);
        Destroy(gameObject);
    }
}
