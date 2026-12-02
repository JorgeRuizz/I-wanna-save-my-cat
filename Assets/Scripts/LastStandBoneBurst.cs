using System.Collections;
using UnityEngine;

/// <summary>
/// Habilidad del jefe (el "último intento de defensa" que suelta una
/// Grieta al romperse, ver `SpawnPointObjective.lastStandPrefab` +
/// `GoblinAI.ApplyLastStandBuff`) — cada cierto tiempo dispara una ráfaga
/// de proyectiles en círculo a su alrededor, mismo espíritu que la Ráfaga
/// de Huesos del jugador (`BoneBurstAbility`), pero reusando
/// `EnemyProjectile` en vez de `BoneProjectile`: acá el blanco es el
/// jugador (o el Centro, en Ronda de Asalto), no otros goblins — por eso es
/// la clase que ya usan los ataques a distancia de GoblinAI (Vampiro,
/// Goblin de Fuego), no la de las habilidades del jugador.
/// </summary>
[RequireComponent(typeof(GoblinAI))]
public class LastStandBoneBurst : MonoBehaviour
{
    [Header("Cooldown y cantidad")]
    [SerializeField] private float burstCooldown = 6f;
    [SerializeField] private int projectileCount = 8;
    [SerializeField] private float intervalBetweenProjectiles = 0.05f;

    [Header("Vuelo (vuelo recto, sin rebote — igual que cualquier EnemyProjectile)")]
    [SerializeField] private float projectileSpeed = 7f;
    [SerializeField] private float hitRadius = 0.3f;
    [SerializeField] private float maxLifetime = 4f;

    [Header("Daño")]
    [SerializeField] private int minDamage = 3;
    [SerializeField] private int maxDamage = 6;

    [Header("Visual")]
    [SerializeField] private Sprite projectileSprite;
    [SerializeField] private float projectileScale = 0.35f;
    [SerializeField] private float spinDegreesPerSecond = 300f;
    [SerializeField] private Color trailColor = new Color(0.9f, 0.85f, 0.7f);
    [SerializeField] [Range(0f, 1f)] private float trailChancePerFrame = 0.4f;

    private GoblinAI goblinAI;
    private Health health;
    private SpriteRenderer spriteRenderer;
    private float cooldownTimer;

    private void Awake()
    {
        goblinAI = GetComponent<GoblinAI>();
        health = GetComponent<Health>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        // Arranca a mitad de cooldown para que no tarde el tiempo completo
        // en soltar la primera ráfaga apenas aparece el jefe.
        cooldownTimer = burstCooldown * 0.5f;
    }

    private void Update()
    {
        if (health != null && health.CurrentHealth <= 0) return;

        // CONGELADO NO DISPARA. Va ANTES de descontar el cooldown a proposito: si
        // el reloj siguiera corriendo bajo el hielo, el jefe soltaria la rafaga
        // completa en el instante en que se descongela y el congelamiento no
        // habria evitado nada — solo lo habria pospuesto.
        //
        // `IsAvailableForSpecialAttack` y no `IsFrozen` porque este es el
        // ARRANQUE, y ahi valen todos los motivos: tambien se calla mientras
        // otra habilidad del mismo jefe tiene el control del movimiento, y
        // mientras los enemigos se retiran porque el jugador murio.
        if (goblinAI != null && !goblinAI.IsAvailableForSpecialAttack) return;

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer > 0f) return;

        // Dividido por el factor de ralentización, mismo criterio que el
        // ataque normal de GoblinAI — más lento bajo el Campo de
        // Ralentización del Centro (ver GoblinAI.ExternalSlowFactor).
        float slowFactor = goblinAI != null ? goblinAI.ExternalSlowFactor : 1f;
        cooldownTimer = burstCooldown / slowFactor;
        StartCoroutine(BurstRoutine());
    }

    private IEnumerator BurstRoutine()
    {
        int count = Mathf.Max(1, projectileCount);
        float angleStep = 360f / count;
        float startAngle = Random.Range(0f, 360f);

        for (int i = 0; i < count; i++)
        {
            if (health != null && health.CurrentHealth <= 0) yield break;

            // La rafaga sale de a un proyectil cada 0.05s, asi que se la puede
            // cortar a mitad: congelarlo justo mientras dispara apaga los que
            // faltan en vez de dejar salir el circulo entero.
            if (goblinAI != null && goblinAI.IsFrozen) yield break;

            float angleRad = (startAngle + angleStep * i) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));
            FireProjectile(dir);

            if (i < count - 1) yield return new WaitForSeconds(intervalBetweenProjectiles);
        }
    }

    private void FireProjectile(Vector2 dir)
    {
        GameObject go = new GameObject("JefeRafaga");
        EnemyProjectile projectile = go.AddComponent<EnemyProjectile>();

        string source = goblinAI != null ? goblinAI.AttackSourceName : "Jefe";
        Sprite hitSprite = spriteRenderer != null ? spriteRenderer.sprite : null;
        float slowFactor = goblinAI != null ? goblinAI.ExternalSlowFactor : 1f;

        projectile.Launch(transform.position, dir, projectileSpeed * slowFactor, minDamage, maxDamage, hitRadius,
            maxLifetime, projectileSprite, projectileScale, spinDegreesPerSecond, trailColor, trailChancePerFrame,
            source, hitSprite);

        // Hoy no puede pasar —los jefes no se convierten, ver
        // `GoblinAI.ConvertToAlly`— pero la rafaga no tiene por que saber eso: si
        // algun dia algo con esta habilidad cambia de bando, sus proyectiles
        // cambian con el.
        if (goblinAI != null && goblinAI.IsConvertedAlly) projectile.MarkAsFiredByAlly();
    }
}
