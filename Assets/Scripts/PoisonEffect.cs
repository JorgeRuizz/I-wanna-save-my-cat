using UnityEngine;

/// <summary>
/// Daño en el tiempo por veneno. Se agrega dinámicamente (AddComponent) sobre
/// el goblin al que le pega una flecha de veneno — HitFeedback detecta el
/// nombre de fuente "Veneno" y hace el flash verde en vez del rojo normal.
/// </summary>
public class PoisonEffect : MonoBehaviour
{
    public const string SourceName = "Veneno";

    [SerializeField] private int tickDamage = 4;
    [SerializeField] private float tickInterval = 1f;
    [SerializeField] private float duration = 4f;
    [SerializeField] private Color particleColor = new Color(0.3f, 0.9f, 0.3f);

    [Header("Efecto visual de \"está envenenado\" (no afecta el daño, solo se ve más intenso)")]
    [SerializeField] private float ambientParticleInterval = 0.14f;
    [SerializeField] private int ambientParticleCount = 3;
    [SerializeField] private float ambientParticleSize = 0.08f;

    private Health health;
    private float elapsed;
    private float tickTimer;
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

        health = GetComponent<Health>();
    }

    /// <summary>Si ya estaba envenenado, pisar con un nuevo golpe reinicia el tiempo (no se acumulan dos venenos a la vez).</summary>
    public void Setup(int damagePerTick, float everySeconds, float totalDuration, Color? tickParticleColor = null)
    {
        tickDamage = damagePerTick;
        tickInterval = Mathf.Max(0.05f, everySeconds);
        duration = totalDuration;
        if (tickParticleColor.HasValue) particleColor = tickParticleColor.Value;
        elapsed = 0f;
        tickTimer = tickInterval;
        ambientTimer = 0f;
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
        ambientTimer -= Time.deltaTime;

        if (tickTimer <= 0f)
        {
            tickTimer += tickInterval;
            health.TakeDamage(tickDamage, transform.position, SourceName);
            ArrowFx.Burst(transform.position, 14, particleColor, 0.12f, 0.32f, 0.2f);
        }

        // Solo visual — no hace daño extra, es nada más para que se sienta que
        // el goblin sigue envenenado todo el tiempo, no solo en el instante del tick.
        if (ambientTimer <= 0f)
        {
            ambientTimer += ambientParticleInterval;
            ArrowFx.Burst(transform.position, ambientParticleCount, particleColor, ambientParticleSize, 0.35f, 0.14f);
        }

        if (elapsed >= duration)
        {
            Destroy(this);
        }
    }
}
