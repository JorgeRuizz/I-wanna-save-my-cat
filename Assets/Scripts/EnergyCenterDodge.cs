using UnityEngine;

/// <summary>
/// Habilidad de defensa comprable en `EnergyCenterShop` — "Esquiva": cuando
/// al Centro de Energía lo están moliendo a golpes, se aparta solo de un
/// saque, como un dash.
///
/// QUÉ PROBLEMA RESUELVE. El Centro era la única cosa viva del juego que se
/// quedaba quieta recibiendo. Un goblin que llegaba hasta él tenía el resto
/// de la pelea resuelta: pegar en el mismo lugar hasta que algo lo
/// interrumpiera. Las otras cinco defensas del Centro responden al golpe
/// (devuelven daño, congelan, electrocutan) pero ninguna cambia ese hecho —
/// el Centro sigue estando exactamente donde el goblin lo dejó. Ésta es la
/// única que lo saca de ahí, y por eso vale la pena aunque se tengan las
/// otras.
///
/// QUIÉN DECIDE Y QUIÉN MUEVE. Acá se decide (si está desbloqueada, si hay
/// peligro, si pasó la espera, hacia dónde); el movimiento es de
/// `EnergyCenterEffects.TryStartDodge`, que es quien tiene la posición de
/// reposo, los tilemaps y el sub-paso del vuelo. Misma división que el resto
/// de las habilidades del Centro.
///
/// NO SE PISA CON EL CONTROL MANUAL, y la regla es siempre la misma: LO QUE
/// MUEVE EL JUGADOR LE GANA A LO QUE EL CENTRO DECIDE SOLO. Son dos sistemas
/// separados y ninguno de los dos sabía del otro:
///
/// - La DAGA (`PlayerMelee` → `ApplyKnockback`) lo manda a volar hacia donde
///   apunta el cursor. Mientras el Centro viene volando de un dagazo no
///   esquiva, y un dagazo que llega a mitad de un salto lo corta. Si no, el
///   jugador apuntaría a un lugar y el Centro terminaría en otro.
/// - LAZO ELÉCTRICO (`StaticPullAbility` → `DriftToward`) lo trae detrás
///   del jugador. Se aparta mientras dura el salto y vuelve sola apenas
///   termina: esa habilidad recalcula a quién tira y hacia dónde en cada
///   cuadro, así que el Centro retoma el seguimiento en el primer cuadro
///   después de aterrizar, sin que haya nada que guardar ni restaurar.
///
/// JAMÁS ESQUIVA HACIA UN HUECO. Ver `EnergyCenterEffects.IsSafeSpot`: el
/// destino y TODO el camino tienen que ser piso de verdad, sin pared, caja,
/// barricada, agujero, pinchos, lava ni fuego. Un Centro perdido mata al
/// jugador (ver `EnergyCenterGuard`), así que una esquiva que lo tira a un
/// pozo le termina de hacer el trabajo al goblin.
/// </summary>
public class EnergyCenterDodge : MonoBehaviour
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

    [Header("Cuándo — condiciones de peligro")]
    [Tooltip("Cuántos golpes seguidos hacen falta para que se aparte. A propósito NO es uno: con el primer golpe el Centro saltaría ante cualquier roce y se volvería imposible de acorralar, que es demasiado. Con dos, el goblin llega, conecta, y el segundo lo encuentra moviéndose.")]
    [SerializeField] private int hitsToTrigger = 2;

    [Tooltip("En cuántos segundos tienen que entrar esos golpes para contar como una paliza. Pasado ese rato sin recibir nada, la cuenta vuelve a cero: dos golpes separados por medio minuto no son una situación de la que haya que escapar.")]
    [SerializeField] private float hitWindow = 2.5f;

    [Tooltip("Por debajo de esta fracción de vida se aparta con UN solo golpe, sin esperar al segundo. 0 lo desactiva. Es la diferencia entre una esquiva táctica y una de último recurso: con la barra casi vacía, el golpe que viene puede ser el último y esperar a confirmar la paliza es esperar de más.")]
    [SerializeField] [Range(0f, 1f)] private float desperateHealthFraction = 0.25f;

    [Header("Espera entre esquivas")]
    [Tooltip("Es lo que la mantiene siendo una salida y no una invulnerabilidad. Sin espera, el Centro saltaría cada dos golpes para siempre y ningún enemigo cuerpo a cuerpo podría terminar de matarlo nunca.")]
    [SerializeField] private float cooldown = 6f;

    [Tooltip("Espera corta cuando no hay NINGÚN destino bueno (un rincón, un pasillo cerrado). No gasta la espera larga —no esquivó, no hay nada que cobrar— pero tampoco se pone a buscar en cada golpe.")]
    [SerializeField] private float noRouteRetryDelay = 0.75f;

    [Header("El salto")]
    [Tooltip("Cuánto se corre, en unidades de mundo. Dos celdas y pico: lo suficiente para salirse del alcance de quien le estaba pegando, poco como para que se siga leyendo como un paso al costado y no como una huida.")]
    [SerializeField] private float dodgeDistance = 2.2f;

    [Tooltip("Hasta dónde mira para saber de quién se está escapando. Lo que hay adentro de este radio es lo que define el 'lejos' hacia el que salta.")]
    [SerializeField] private float threatScanRadius = 4f;

    [Tooltip("Si ningún salto entero entra, prueba uno corto de esta fracción antes de darse por acorralado. 0 lo desactiva.\n\nEL CENTRO ES GORDO: mide casi una celda de ancho, y el salto exige piso bueno en TODO el recorrido, no solo al final. En una sala apretada eso descarta los diez rumbos enteros con facilidad, y entonces la habilidad comprada no haría nada justo donde más hace falta. Medio salto lo saca igual de abajo del goblin que lo tenía agarrado.")]
    [SerializeField] [Range(0f, 1f)] private float shortDodgeFraction = 0.55f;

    // Mismo criterio que el resto de las habilidades del Centro: buffer
    // estático para no reservar un array nuevo en cada esquiva.
    private static readonly Collider2D[] threatBuffer = new Collider2D[32];

    /// <summary>Las direcciones que prueba, en grados respecto de "lejos de
    /// la amenaza", y EN ESTE ORDEN.
    ///
    /// La primera que dé piso bueno gana, así que el orden ES la preferencia:
    /// derecho para el lado contrario si se puede, y si no abriéndose cada vez
    /// más hasta aceptar, en el peor caso, saltar de costado o incluso hacia
    /// el lado de donde vino. Esa última opción parece absurda hasta que se
    /// piensa en un Centro contra una pared con el goblin enfrente: ahí
    /// moverse para cualquier lado es mejor que quedarse.</summary>
    private static readonly float[] CandidateAngles = { 0f, 35f, -35f, 70f, -70f, 110f, -110f, 150f, -150f, 180f };

    private Health health;
    private EnergyCenterEffects effects;

    private float cooldownTimer;
    private int hitsInWindow;
    private float windowTimer;
    private Vector2 lastHitSource;

    private void Awake()
    {
        health = GetComponent<Health>();
        effects = GetComponent<EnergyCenterEffects>();

        if (health != null) health.OnDamaged.AddListener(HandleDamaged);
    }

    private void Update()
    {
        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

        // La ventana se vacía sola. Sin esto, dos golpes a diez segundos de
        // distancia contarían igual que dos seguidos y la esquiva saldría en
        // momentos donde no estaba pasando nada.
        if (windowTimer > 0f)
        {
            windowTimer -= Time.deltaTime;
            if (windowTimer <= 0f) hitsInWindow = 0;
        }
    }

    private void HandleDamaged(int amount, Vector2 sourcePosition)
    {
        // AddListener queda enganchado para siempre, sin importar "enabled" —
        // mismo cuidado que en `EnergyCenterThornsBarrier`.
        if (!enabled) return;
        if (!(Upgrades != null && Upgrades.Dodge)) return;
        if (effects == null || !effects.IsAlive) return;

        lastHitSource = sourcePosition;

        hitsInWindow++;
        windowTimer = hitWindow;

        if (cooldownTimer > 0f) return;
        if (!IsInDanger()) return;

        // FORZANDO LOS CANDADOS NO SE MUEVE. La puerta cuenta el progreso
        // mientras el Centro esté en su lugar (ver `LevelExitDoor`), así que un
        // salto a mitad del trabajo lo pausaría y el jugador no tendría forma
        // de entender por qué se frenó. Mismo criterio que usa Energía
        // Estática para no arrastrarlo mientras trabaja.
        if (effects.IsHacking) return;

        TryDodge();
    }

    private bool IsInDanger()
    {
        if (hitsInWindow >= Mathf.Max(1, hitsToTrigger)) return true;

        if (desperateHealthFraction <= 0f || health == null || health.MaxHealth <= 0) return false;

        return health.CurrentHealth <= health.MaxHealth * desperateHealthFraction;
    }

    private void TryDodge()
    {
        Vector2 away = AwayFromThreats();

        // Primero los diez rumbos a distancia entera, y recién si NINGUNO entra
        // se baja el precio a medio salto. En ese orden y no al revés: el salto
        // corto saca de abajo del goblin pero no del todo de su alcance, así
        // que es una segunda opción, no una alternativa.
        if (TryDodgeAtDistance(away, dodgeDistance)) return;

        if (shortDodgeFraction > 0f && TryDodgeAtDistance(away, dodgeDistance * shortDodgeFraction)) return;

        // Ningún lado servía. No se cobra la espera larga: no hubo esquiva, y
        // cobrarla dejaría al Centro quieto los próximos segundos justo después
        // de descubrir que está acorralado, que es cuando más la necesita.
        cooldownTimer = noRouteRetryDelay;
    }

    private bool TryDodgeAtDistance(Vector2 away, float distance)
    {
        for (int i = 0; i < CandidateAngles.Length; i++)
        {
            Vector2 direction = Rotate(away, CandidateAngles[i]);
            if (!effects.TryStartDodge(direction, distance)) continue;

            cooldownTimer = cooldown;
            hitsInWindow = 0;
            windowTimer = 0f;
            return true;
        }

        return false;
    }

    /// <summary>Hacia dónde queda "lejos".
    ///
    /// Es la suma de alejarse de cada enemigo cercano, y cada uno pesa más
    /// cuanto más cerca está. Un promedio liso haría que, con un goblin encima
    /// y tres lejos del otro lado, el Centro saltara hacia el que lo está
    /// golpeando — el que importa es el que lo tiene agarrado.
    ///
    /// Si no encuentra a nadie (un proyectil desde fuera del radio, una trampa)
    /// usa de dónde vino el último golpe, que es el dato que siempre llega.</summary>
    private Vector2 AwayFromThreats()
    {
        Vector2 position = transform.position;
        Vector2 away = Vector2.zero;

        int count = Physics2D.OverlapCircleNonAlloc(position, threatScanRadius, threatBuffer);
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = threatBuffer[i];
            if (hit == null) continue;

            GoblinAI goblin = hit.GetComponent<GoblinAI>();
            if (goblin == null || goblin.IsConvertedAlly) continue;

            Vector2 offset = position - (Vector2)goblin.transform.position;
            float distance = offset.magnitude;
            if (distance < 0.01f) continue;

            away += offset / (distance * distance);
        }

        if (away.sqrMagnitude > 0.0001f) return away.normalized;

        Vector2 fromHit = position - lastHitSource;
        if (fromHit.sqrMagnitude > 0.0001f) return fromHit.normalized;

        return Random.insideUnitCircle.normalized;
    }

    private static Vector2 Rotate(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);

        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }
}
