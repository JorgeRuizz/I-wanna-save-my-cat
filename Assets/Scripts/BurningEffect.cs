using UnityEngine;

/// <summary>
/// Daño en el tiempo por fuego, con la diferencia de PoisonEffect de que
/// además se CONTAGIA: apenas se prende, revisa una vez al toque si hay
/// goblins cerca sin fuego todavía y los prende a todos en el mismo momento
/// (como una molotov), y de ahí en más sigue revisando cada ciertos segundos
/// por si alguno se acerca después.
/// </summary>
public class BurningEffect : MonoBehaviour
{
    public const string SourceName = "Fuego";

    [SerializeField] private int tickDamageMin = 1;
    [SerializeField] private int tickDamageMax = 3;
    [SerializeField] private float tickInterval = 0.9f;
    [SerializeField] private float duration = 3f;
    [SerializeField] private float spreadRadius = 2f;
    [SerializeField] private float spreadCheckInterval = 1f;
    [SerializeField] private Color fireParticleColor = new Color(1f, 0.45f, 0.1f);

    [Header("Efecto visual de \"está en llamas\" (no afecta el daño, solo se ve más intenso)")]
    [SerializeField] private float ambientParticleInterval = 0.12f;
    [SerializeField] private int ambientParticleCount = 4;
    [SerializeField] private float ambientParticleSize = 0.1f;

    private Health health;
    private float elapsed;
    private float tickTimer;
    private float spreadTimer;
    private float ambientTimer;

    private void Awake()
    {
        // Ultima linea de defensa: si esto no es un cuerpo (una caja, un cofre,
        // una estanteria, una jaula, una Grieta), el efecto se destruye solo en
        // vez de ponerse a restar vida. Va ACA y no en cada lugar que lo aplica
        // porque los lugares que lo aplican son muchos y van a seguir
        // creciendo — ver `StatusEffectTargets`.
        if (!StatusEffectTargets.CanReceiveBodyEffects(this))
        {
            Destroy(this);
            return;
        }

        // LO QUE ES DE FUEGO NO SE QUEMA. Ver `FireImmune`: se pregunta acá, en
        // el `Awake`, porque todo el fuego del juego termina haciendo
        // `AddComponent<BurningEffect>` — la flecha, la explosión, las llamas
        // del asalto y el contagio. Un solo portero cubre las cuatro puertas.
        if (GetComponent<FireImmune>() != null)
        {
            Destroy(this);
            return;
        }

        health = GetComponent<Health>();
    }

    public void Setup(int minDamagePerTick, int maxDamagePerTick, float everySeconds, float totalDuration, float radius, float checkEvery)
    {
        tickDamageMin = Mathf.Max(1, minDamagePerTick);
        tickDamageMax = Mathf.Max(tickDamageMin, maxDamagePerTick);
        tickInterval = Mathf.Max(0.05f, everySeconds);
        duration = totalDuration;
        spreadRadius = radius;
        spreadCheckInterval = Mathf.Max(0.1f, checkEvery);
        elapsed = 0f;
        tickTimer = tickInterval;
        spreadTimer = spreadCheckInterval;
        ambientTimer = 0f;

        // Contagio instantáneo al prenderse — como una pequeña molotov, todo lo
        // que ya estaba cerca se prende en el mismo momento, no recién en el
        // próximo chequeo periódico (esto encadena solo: cada uno que se prende
        // por esto también revisa sus propios vecinos al toque).
        TrySpread();
    }

    private void Update()
    {
        if (health == null || health.CurrentHealth <= 0)
        {
            Destroy(this);
            return;
        }

        elapsed += Time.deltaTime;
        tickTimer -= Time.deltaTime;
        spreadTimer -= Time.deltaTime;
        ambientTimer -= Time.deltaTime;

        if (tickTimer <= 0f)
        {
            tickTimer += tickInterval;
            PlayerFireDamageProtection.TryTakeFireDamage(health,
                Random.Range(tickDamageMin, tickDamageMax + 1), transform.position, SourceName);
            ArrowFx.Burst(transform.position, 14, fireParticleColor, 0.13f, 0.32f, 0.22f);
        }

        // Solo visual — no hace daño extra, es nada más para que se sienta que
        // el goblin está envuelto en llamas todo el tiempo, no solo en el tick.
        if (ambientTimer <= 0f)
        {
            ambientTimer += ambientParticleInterval;
            ArrowFx.Burst(transform.position, ambientParticleCount, fireParticleColor, ambientParticleSize, 0.35f, 0.16f);
        }

        if (spreadTimer <= 0f)
        {
            spreadTimer += spreadCheckInterval;
            TrySpread();
        }

        if (elapsed >= duration)
        {
            Destroy(this);
        }
    }

    private void TrySpread()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, spreadRadius);

        foreach (Collider2D hit in hits)
        {
            if (hit.gameObject == gameObject) continue;
            if (hit.GetComponent<GoblinAI>() == null) continue;
            if (hit.GetComponent<BurningEffect>() != null) continue;

            // Se filtra acá ADEMÁS de en el `Awake`: sin esto el contagio le
            // pegaría un componente a la Araña de Lava para que se destruya
            // solo un instante después, cada vez que pasa cerca de algo
            // ardiendo. Funcionaría, pero sería basura constante en la enemiga
            // que más fuego tiene alrededor.
            if (hit.GetComponent<FireImmune>() != null) continue;

            Health otherHealth = hit.GetComponent<Health>();
            if (otherHealth == null || otherHealth.CurrentHealth <= 0) continue;
            if (otherHealth.IsInvulnerable || RespawnImmunity.IsActiveFor(otherHealth)) continue;

            BurningEffect spread = hit.gameObject.AddComponent<BurningEffect>();
            spread.Setup(tickDamageMin, tickDamageMax, tickInterval, duration, spreadRadius, spreadCheckInterval);
        }
    }
}
