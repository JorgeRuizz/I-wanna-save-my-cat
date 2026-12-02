using UnityEngine;

/// <summary>
/// Habilidad de defensa COMPRABLE del Centro lunar — "Eclipse Lunar" (ver
/// `EnergyCenterShop`): cada cierto tiempo, si hay enemigos cerca, el Centro
/// oscurece su alrededor y su gravedad los ARRASTRA hacia él durante unos
/// segundos; al soltarlos quedan aturdidos un instante.
///
/// ====================== POR QUÉ ATRAER ES DEFENDER ======================
///
/// Parece al revés — ¿acercarse los enemigos al Centro, a propósito? — pero es
/// la jugada que completa a la Lluvia de Rocas (`EnergyCenterMoonRocks`): las
/// rocas caen CERCA del Centro, así que juntarlos ahí es servirle la tanda
/// entera a la lluvia, y de paso sacarlos de encima del jugador. Es la
/// versión lunar del mismo concepto de gravedad que las rocas: la Luna no
/// pega, la Luna ATRAE.
///
/// EL ARRASTRE REUSA `GoblinAI.ApplyKnockback` (el único canal de "mover a un
/// enemigo contra su voluntad" del proyecto) en tirones cortos hacia el
/// Centro, y el aturdido final reusa `ApplyFreeze`, igual que las rocas.
///
/// MISMAS REGLAS que las demás compras del Centro: desbloqueo único
/// (`EnergyCenterUpgrades.Eclipse`), sin mejora propia, y además SOLO
/// trabaja desde el piso de la Luna — comprarla antes la deja esperando su
/// piso, y la tienda lo dice en la fila.
/// </summary>
public class EnergyCenterEclipse : MonoBehaviour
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

    // ---- knobs de balance (conservadores; son el lugar a retocar) ----

    /// <summary>Segundos entre eclipses. Largo: es un evento, no un aura.</summary>
    private const float Cooldown = 14f;

    /// <summary>Hasta dónde alcanza la gravedad.</summary>
    private const float Radius = 4.5f;

    /// <summary>Cuánto dura el arrastre, y cada cuánto da un tirón.</summary>
    private const float PullSeconds = 2.2f;
    private const float PullTick = 0.35f;

    /// <summary>Celdas que recorre cada tirón (via `ApplyKnockback`:
    /// velocidad media x duración). Suave por tirón; lo que arrastra es la
    /// suma.</summary>
    private const float PullStep = 0.55f;

    /// <summary>El aturdido del final, cuando la gravedad los suelta.</summary>
    private const float ReleaseStun = 0.9f;

    private static readonly Color EclipseShade = new Color(0.16f, 0.10f, 0.30f, 0.30f);

    private Health health;
    private float cooldownTimer;

    private float pullRemaining;
    private float tickTimer;

    private SpriteRenderer shade;

    private static readonly Collider2D[] overlapBuffer = new Collider2D[32];
    private static readonly System.Collections.Generic.HashSet<GoblinAI> pulled =
        new System.Collections.Generic.HashSet<GoblinAI>();

    /// <summary>La engancha al Centro. Idempotente.</summary>
    public static EnergyCenterEclipse Ensure(GameObject center)
    {
        if (center == null) return null;

        EnergyCenterEclipse eclipse = center.GetComponent<EnergyCenterEclipse>();
        if (eclipse == null) eclipse = center.AddComponent<EnergyCenterEclipse>();

        return eclipse;
    }

    private void Awake()
    {
        health = GetComponent<Health>();
        cooldownTimer = Cooldown * 0.5f;
    }

    private void Update()
    {
        if (!(Upgrades != null && Upgrades.Eclipse)) return;
        if (EnergyCenterBallLibrary.CurrentFloor < EnergyCenterMoonRocks.MoonFloor) return;
        if (PeacefulMode.Active) return;
        if (health != null && health.CurrentHealth <= 0)
        {
            EndEclipse();
            return;
        }

        if (pullRemaining > 0f)
        {
            RunEclipse();
            return;
        }

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer > 0f) return;

        if (!AnyEnemyNear())
        {
            // No se gasta el evento mirando una sala vacía: se reintenta
            // enseguida y el eclipse sale apenas alguien se acerque.
            cooldownTimer = 0.5f;
            return;
        }

        StartEclipse();
    }

    private bool AnyEnemyNear()
    {
        int hitCount = Physics2D.OverlapCircleNonAlloc(transform.position, Radius,
            overlapBuffer);

        for (int i = 0; i < hitCount; i++)
        {
            Health enemy = EnemyTargeting.GetHealth(overlapBuffer[i]);
            if (enemy != null && enemy.CurrentHealth > 0) return true;
        }

        return false;
    }

    private void StartEclipse()
    {
        pullRemaining = PullSeconds;
        tickTimer = 0f;
        pulled.Clear();

        BuildShade();
        shade.gameObject.SetActive(true);

        ArrowFx.Burst(transform.position, 16, new Color(0.45f, 0.35f, 0.75f),
            0.12f, 0.6f, 0.9f);
    }

    private void RunEclipse()
    {
        pullRemaining -= Time.deltaTime;

        // La sombra respira con lo que queda del eclipse.
        if (shade != null)
        {
            float t = Mathf.Clamp01(pullRemaining / PullSeconds);
            Color c = EclipseShade;
            c.a = EclipseShade.a * (0.4f + 0.6f * t);
            shade.color = c;
        }

        tickTimer -= Time.deltaTime;
        if (tickTimer <= 0f)
        {
            tickTimer = PullTick;
            PullTickNow();
        }

        if (pullRemaining <= 0f) EndEclipse();
    }

    /// <summary>Un tirón: todos los enemigos del radio, un paso hacia el
    /// Centro. `ApplyKnockback` toma la velocidad como la MEDIA del viaje, así
    /// que distancia = velocidad x duración.</summary>
    private void PullTickNow()
    {
        int hitCount = Physics2D.OverlapCircleNonAlloc(transform.position, Radius,
            overlapBuffer);

        for (int i = 0; i < hitCount; i++)
        {
            Health enemy = EnemyTargeting.GetHealth(overlapBuffer[i]);
            if (enemy == null || enemy.CurrentHealth <= 0) continue;

            GoblinAI goblin = enemy.GetComponent<GoblinAI>();
            if (goblin == null) continue;

            Vector2 to = (Vector2)transform.position - (Vector2)goblin.transform.position;

            // Al que ya llegó no se lo sigue tironeando encima del Centro.
            if (to.magnitude < 1.1f)
            {
                pulled.Add(goblin);
                continue;
            }

            goblin.ApplyKnockback(to.normalized * (PullStep / PullTick), PullTick);
            pulled.Add(goblin);
        }
    }

    /// <summary>La gravedad suelta: aturdido corto para todo arrastrado que
    /// siga vivo, y la sombra se apaga.</summary>
    private void EndEclipse()
    {
        if (pullRemaining > 0f || pulled.Count > 0)
        {
            foreach (GoblinAI goblin in pulled)
            {
                if (goblin == null) continue;

                goblin.ApplyFreeze(0.1f, ReleaseStun);
            }

            pulled.Clear();
        }

        pullRemaining = 0f;
        cooldownTimer = Cooldown;

        if (shade != null) shade.gameObject.SetActive(false);
    }

    /// <summary>La sombra del eclipse: el halo de siempre
    /// (`GlowSpriteFactory.Halo`) teñido de violeta oscuro, detrás de los
    /// personajes. Un disco que oscurece el piso dice "acá manda otra
    /// gravedad" sin tapar la pelea.</summary>
    private void BuildShade()
    {
        if (shade != null) return;

        GameObject obj = new GameObject("SombraDelEclipse");
        obj.transform.SetParent(transform, false);
        obj.transform.localScale = Vector3.one * (Radius * 2.2f);

        shade = obj.AddComponent<SpriteRenderer>();
        shade.sprite = GlowSpriteFactory.Halo;
        shade.color = EclipseShade;
        shade.sortingOrder = 2;

        obj.SetActive(false);
    }
}
