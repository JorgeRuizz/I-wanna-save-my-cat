using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Recupera enemigos cuyo centro permanece dentro de una celda de
/// pared sólida por un error de movimiento. La detección usa el mismo
/// tilemap/celda que WallWalkState, pero omite estados que atraviesan geometría
/// de forma intencional, como el Vórtice y las entradas por escalera.</summary>
[DisallowMultipleComponent]
public sealed class EnemyWallRecovery : MonoBehaviour
{
    private const float ConfirmInsideSeconds = 0.4f;
    private const float DescendSeconds = 0.52f;
    private const float ParticleInterval = 0.08f;
    private const float ParticleBurstSpread = 0.45f;
    private static readonly Color VoidPurple = new Color(0.58f, 0.22f, 0.86f, 1f);

    private GoblinAI goblin;
    private Health health;
    private Rigidbody2D body;
    private Collider2D primaryCollider;
    private Tilemap wallsTilemap;
    private Vector2 spawnPoint;
    private float insideTimer;
    private bool recovering;

    public static EnemyWallRecovery Ensure(GameObject enemy)
    {
        if (enemy == null) return null;
        EnemyWallRecovery recovery = enemy.GetComponent<EnemyWallRecovery>();
        return recovery != null ? recovery : enemy.AddComponent<EnemyWallRecovery>();
    }

    public void SetSpawnPoint(Vector2 point)
    {
        spawnPoint = point;
    }

    private void Awake()
    {
        goblin = GetComponent<GoblinAI>();
        health = GetComponent<Health>();
        body = GetComponent<Rigidbody2D>();
        primaryCollider = GetComponent<Collider2D>();
        spawnPoint = transform.position;
        FindWallsTilemap();
    }

    private void Update()
    {
        if (recovering || health == null || health.CurrentHealth <= 0
            || goblin == null || !goblin.enabled || goblin.IsVortexCaught
            || goblin.IsReturningToFloor || GetComponent<EnemySpawnLaunch>() != null
            || (primaryCollider != null && (!primaryCollider.enabled || primaryCollider.isTrigger)))
        {
            insideTimer = 0f;
            return;
        }

        if (wallsTilemap == null) FindWallsTilemap();
        if (wallsTilemap == null)
        {
            insideTimer = 0f;
            return;
        }

        Vector3Int cell = wallsTilemap.WorldToCell(transform.position);
        if (!wallsTilemap.HasTile(cell))
        {
            insideTimer = 0f;
            return;
        }

        insideTimer += Time.deltaTime;
        if (insideTimer < ConfirmInsideSeconds) return;

        insideTimer = 0f;
        StartCoroutine(DescendAndReturnToSpawn());
    }

    private void FindWallsTilemap()
    {
        GameObject wallsObject = GameObject.Find("Tilemap");
        if (wallsObject != null) wallsTilemap = wallsObject.GetComponent<Tilemap>();
    }

    private IEnumerator DescendAndReturnToSpawn()
    {
        recovering = true;
        if (goblin == null || health == null || health.CurrentHealth <= 0)
        {
            recovering = false;
            yield break;
        }

        // El mismo watchdog conserva su función para bloqueos que no son una
        // penetración confirmada de pared. Reiniciar su reloj evita que ambos
        // sistemas intenten rescatar al mismo enemigo a la vez.
        EnemyStuckWatchdog watchdog = GetComponent<EnemyStuckWatchdog>();
        if (watchdog != null) watchdog.NotifyExternalRecovery();
        SpiderHarpoonWeb.CancelForSpider(transform);

        MonoBehaviour[] behaviours = GetComponentsInChildren<MonoBehaviour>(true);
        bool[] wasEnabled = new bool[behaviours.Length];
        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour behaviour = behaviours[i];
            if (behaviour == null) continue;
            wasEnabled[i] = behaviour.enabled;
            if (behaviour == this || behaviour == health) continue;
            behaviour.enabled = false;
        }

        bool wasInvulnerable = health.IsInvulnerable;
        health.IsInvulnerable = true;

        Collider2D[] colliders = GetComponentsInChildren<Collider2D>(true);
        bool[] collidersWereEnabled = new bool[colliders.Length];
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] == null) continue;
            collidersWereEnabled[i] = colliders[i].enabled;
            colliders[i].enabled = false;
        }

        if (body != null)
        {
            body.velocity = Vector2.zero;
            body.simulated = false;
        }

        Vector3 start = transform.position;
        Camera camera = Camera.main;
        float belowScreenY = camera != null && camera.orthographic
            ? camera.transform.position.y - camera.orthographicSize - 1.5f
            : start.y - 12f;
        float endY = Mathf.Min(start.y - 4f, belowScreenY);
        float elapsed = 0f;
        float particleTimer = 0f;

        while (elapsed < DescendSeconds)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / DescendSeconds);
            float eased = t * t * (3f - 2f * t);
            transform.position = new Vector3(start.x, Mathf.Lerp(start.y, endY, eased), start.z);

            particleTimer -= Time.deltaTime;
            if (particleTimer <= 0f)
            {
                particleTimer = ParticleInterval;
                ArrowFx.Burst(transform.position, 12, VoidPurple, 0.12f, 0.34f, ParticleBurstSpread);
            }

            yield return null;
        }

        ArrowFx.Burst(transform.position, 26, VoidPurple, 0.15f, 0.42f, 0.7f);

        // Mantener la coordenada de origen capturada por el spawner. El método
        // limpia estados de movimiento/collider sin llamar Kill ni alterar la
        // vida, por lo que la oleada conserva el mismo enemigo registrado.
        goblin.SetSpawnPoint(spawnPoint);
        if (body != null) body.simulated = true;
        goblin.RescueToSpawn();

        SpiderAI spider = GetComponent<SpiderAI>();
        if (spider != null) spider.ResetAfterWallRecovery();

        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null)
                colliders[i].enabled = collidersWereEnabled[i];
        }

        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] != null && wasEnabled[i])
                behaviours[i].enabled = true;
        }

        health.IsInvulnerable = wasInvulnerable;
        if (watchdog != null) watchdog.NotifyExternalRecovery();
        insideTimer = 0f;
        recovering = false;
    }
}
