using System.Collections;
using UnityEngine;

/// <summary>
/// Habilidad de defensa comprable en `EnergyCenterShop` — "Golpe Congelante
/// Propio": cada vez que un goblin golpea al Centro de Energía, el Centro
/// "explota" hielo hacia sus alrededores (mismo mecanismo de congelamiento
/// que la Flecha de Hielo, ver `Arrow.ApplyIceSpread`/`GoblinAI.ApplyFreeze`,
/// pero en un área bastante más grande) y congela a TODOS los enemigos
/// dentro de "Radius" a la vez.
///
/// El cooldown NO es un número fijo simple — recién empieza a contar cuando
/// los enemigos que quedaron congelados por ESTE golpe ya se descongelaron
/// del todo (Freeze Ramp Duration + Freeze Hold Duration), y desde ahí se
/// suma "Post Freeze Cooldown" (10s por default) antes de poder activarse
/// de nuevo. En la práctica el tiempo total bloqueado entre un golpe y el
/// próximo es (rampa + tiempo congelado + cooldown) sumados — alcanza con
/// UN solo timer que arranca en esa suma completa apenas se activa, no hace
/// falta encadenar dos timers separados para lograr el mismo resultado.
/// </summary>
public class EnergyCenterFreezeBurst : MonoBehaviour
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

    [Header("Área y congelamiento")]
    [SerializeField] private float radius = 3.5f;
    [Tooltip("Qué tan rápido quedan completamente inmóviles — corto a propósito, para que se sienta como una explosión, no como la Ventisca Helada (que es gradual).")]
    [SerializeField] private float freezeRampDuration = 0.4f;
    [Tooltip("Cuánto tiempo quedan completamente inmóviles (\"X segundos\" del pedido) antes de empezar a contar el cooldown de después.")]
    [SerializeField] private float freezeHoldDuration = 3f;
    [Tooltip("Además de la rampa + el tiempo congelado, cuánto más hay que esperar antes de poder activarse de nuevo.")]
    [SerializeField] private float postFreezeCooldown = 10f;

    [Header("Visual — anillo de hielo que se expande + partículas, mismo espíritu que Arrow.ApplyIceSpread pero con más presencia porque el radio es mucho más grande")]
    [SerializeField] private Color iceColor = new Color(0.6f, 0.85f, 1f);
    [SerializeField] private int burstParticleCount = 30;
    [SerializeField] private float burstParticleSize = 0.14f;
    [SerializeField] private float burstParticleLifetime = 0.4f;
    [SerializeField] private float ringDuration = 0.35f;
    [SerializeField] private float ringWidth = 0.08f;
    [SerializeField] private int ringSegments = 24;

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
        if (!(Upgrades != null && Upgrades.FreezeBurst)) return;
        if (cooldownTimer > 0f) return;

        FreezeGoblinsInRange();
        ArrowFx.Burst(transform.position, burstParticleCount, iceColor, burstParticleSize, burstParticleLifetime, radius * 0.9f);
        StartCoroutine(RingRoutine());

        cooldownTimer = freezeRampDuration + freezeHoldDuration + postFreezeCooldown;
    }

    private void FreezeGoblinsInRange()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, radius);
        foreach (Collider2D hit in hits)
        {
            GoblinAI goblin = hit.GetComponent<GoblinAI>();
            if (goblin == null) continue;

            Health targetHealth = goblin.GetComponent<Health>();
            if (targetHealth == null || targetHealth.CurrentHealth <= 0) continue;

            goblin.ApplyFreeze(freezeRampDuration, freezeHoldDuration);
        }
    }

    /// <summary>Anillo que crece desde el Centro hasta "radius" y se
    /// desvanece — vende de un vistazo que la explosión de hielo alcanzó a
    /// TODO ese círculo, no solo al que golpeó.</summary>
    private IEnumerator RingRoutine()
    {
        GameObject go = new GameObject("CenterFreezeBurstRing");
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.loop = true;
        lr.positionCount = ringSegments;
        lr.useWorldSpace = true;
        lr.numCapVertices = 2;
        lr.material = EnergyCenterVisualUtils.GetLineMaterial();
        lr.sortingOrder = 9;

        float t = 0f;
        while (t < ringDuration)
        {
            t += Time.deltaTime;
            float progress = Mathf.Clamp01(t / ringDuration);
            float r = radius * progress;
            float width = Mathf.Lerp(ringWidth, 0f, progress);

            for (int i = 0; i < ringSegments; i++)
            {
                float angle = i / (float)ringSegments * Mathf.PI * 2f;
                Vector3 point = transform.position + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * r;
                lr.SetPosition(i, point);
            }

            lr.startWidth = width;
            lr.endWidth = width;
            Color c = iceColor;
            c.a = 1f - progress;
            lr.startColor = c;
            lr.endColor = c;

            yield return null;
        }

        Destroy(go);
    }
}
