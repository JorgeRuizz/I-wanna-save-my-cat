using UnityEngine;

/// <summary>
/// Los enemigos de la Ronda de Asalto vienen ardiendo: partículas de fuego
/// encima todo el tiempo, queman al que los toca, y al morir dejan el piso en
/// llamas donde cayeron y alrededor.
///
/// NO ES UN EFECTO VISUAL, ES UNA REGLA DE POSICIONAMIENTO. Hasta ahora, contra
/// una horda que va derecho a los Centros, la mejor jugada era **taparlos con el
/// cuerpo**: pararse en el camino y comerse los golpes para que no llegaran. Era
/// la respuesta correcta y además la más aburrida, porque no requiere decidir
/// nada.
///
/// Con esto, tocarlos quema, así que hay que matarlos **de lejos**. Y como al
/// morir dejan fuego en el piso, también importa **dónde** se los mata: un rojo
/// reventado al lado de un Centro de Energía deja el Centro rodeado de llamas, y
/// `FirePatch` quema a todo lo que tenga `Health` sin lista de excepciones. O
/// sea que la horda ahora se pelea eligiendo lugar, no solo momento.
///
/// Lo agrega `GoblinAI.ApplyAssaultBuff`, así que existe exactamente en los
/// enemigos rojos y en ningún otro.
///
/// POR QUÉ NO ES UN `BurningEffect`. Ese componente le hace daño en el tiempo a
/// su propio portador, y estos enemigos no se están muriendo de su fuego: el
/// fuego es lo que SON. Acá solo se reusa para prender al que los toca, que es
/// justamente para lo que ese componente ya sirve.
/// </summary>
public class AssaultFlames : MonoBehaviour
{
    [Header("Las llamas de encima — se bajaron de intensidad (ver el comentario de la clase)")]
    [Tooltip("Cada cuánto sale una ráfaga de partículas. Más seguido que el fuego ambiente de BurningEffect, porque ahí las llamas son un estado pasajero y acá son el aspecto permanente del enemigo: tienen que leerse de un vistazo entre varios enemigos moviéndose.\nSubido de 0.07 a 0.16, y la cantidad de 6 a 2: tapaban la pantalla. El fuego que queda en el PISO no se tocó — lo que sobraba eran las chispas del cuerpo.")]
    [SerializeField] private float particleInterval = 0.16f;
    [SerializeField] private int particleCount = 2;
    [SerializeField] private float particleSize = 0.13f;
    [SerializeField] private Color flameColor = new Color(1f, 0.45f, 0.1f);

    [Header("Contagio al contacto")]
    [Tooltip("A qué distancia prende a lo que se le acerque. Corto: tiene que ser 'me le pegué', no 'pasé por el mismo cuarto'.")]
    [SerializeField] private float contactRadius = 0.75f;
    [Tooltip("Cada cuánto revisa si hay algo tocándolo. No hace falta por cuadro: el contagio prende un BurningEffect que dura varios segundos, así que revisar más seguido no cambia nada y solo cuesta.")]
    [SerializeField] private float contactCheckInterval = 0.25f;

    [Header("Quemadura que deja al contagiar")]
    [SerializeField] private int burnTickDamageMin = 1;
    [SerializeField] private int burnTickDamageMax = 3;
    [SerializeField] private float burnTickInterval = 0.9f;
    [SerializeField] private float burnDuration = 3f;
    [Tooltip("El radio con el que la quemadura contagiada se sigue propagando sola (ver BurningEffect). En 0 no se propaga más allá del que tocó al enemigo.")]
    [SerializeField] private float burnSpreadRadius = 1.4f;
    [SerializeField] private float burnSpreadCheckInterval = 1f;

    [Header("El fuego que deja al morir")]
    [Tooltip("Cuántas celdas alrededor de donde cayó se prenden, además de la suya. 1 = la suya más las 8 de alrededor (las que estén libres).")]
    [SerializeField] private int deathFireRadius = 1;
    [Tooltip("Probabilidad de que cada celda de alrededor se prenda. Por debajo de 1 el reguero sale irregular, que se ve mucho más a fuego que un cuadrado perfecto de llamas.\n\nES EL NÚMERO MÁS DELICADO DE TODO ESTO y conviene tocarlo con cuidado. Una Ronda de Asalto trae varios enemigos: a 0.7 cada muerte dejaba casi 7 celdas ardiendo, y entre todos llenaban la pantalla. `FirePatch` ya advierte en su propio comentario por qué eso está mal — con todo el piso en llamas el fuego deja de ser algo que se rodea y pasa a ser un impuesto que se paga igual. A 0.4 cada muerte deja unas 4 celdas: muy visible, y todavía esquivable.")]
    [SerializeField] [Range(0f, 1f)] private float deathFireCellChance = 0.4f;
    [SerializeField] private Vector2 deathFireLifeRange = new Vector2(3.5f, 6f);
    [SerializeField] private float deathFireTickInterval = 0.8f;
    [SerializeField] private float deathFireDamageRadius = 0.55f;
    [SerializeField] private int deathFireDamageMin = 2;
    [SerializeField] private int deathFireDamageMax = 5;

    /// <summary>Mismo orden que las llamas de la Tormenta de Fuego: encima del
    /// piso y de la nieve, debajo de lo que camina.
    ///
    /// Ahora lo dice el embudo y no este comentario: decía "mismo orden que
    /// la Tormenta" y no lo era — esto estaba en 3 y la Tormenta en 2.</summary>
    private const int FlameSortingOrder = GroundDepth.FlameOrder;

    private Health health;
    private float particleTimer;
    private float contactTimer;
    private bool deathFireSpawned;

    private void Awake()
    {
        health = GetComponent<Health>();

        // El fuego de la muerte se engancha acá y no en el Update para que
        // salga aunque al enemigo lo maten de un golpe que lo destruya en el
        // mismo cuadro.
        if (health != null) health.OnDied.AddListener(SpawnDeathFire);
    }

    private void OnDestroy()
    {
        if (health != null) health.OnDied.RemoveListener(SpawnDeathFire);
    }

    private void Update()
    {
        if (health != null && health.CurrentHealth <= 0) return;

        particleTimer -= Time.deltaTime;
        contactTimer -= Time.deltaTime;

        if (particleTimer <= 0f)
        {
            particleTimer += particleInterval;
            ArrowFx.Burst(transform.position, particleCount, flameColor, particleSize, 0.4f, 0.2f);
        }

        if (contactTimer <= 0f)
        {
            contactTimer += contactCheckInterval;
            BurnWhatTouchesMe();
        }
    }

    /// <summary>Prende a lo que se le haya pegado.
    ///
    /// Daña al jugador y a los Centros, no a cualquier cosa con `Health`. Es una
    /// decisión y no un olvido: lo que se busca es que el jugador no pueda
    /// usarse de tapón, y que tenga que cuidar dónde los mata por sus Centros.
    /// Contagiar también a los enemigos de al lado convertiría la Ronda de
    /// Asalto en una horda que se suicida sola, que es exactamente lo contrario
    /// de lo que la ronda tiene que sentirse.</summary>
    private void BurnWhatTouchesMe()
    {
        GoblinAI sourceEnemy = GetComponent<GoblinAI>();

        foreach (Collider2D hit in Physics2D.OverlapCircleAll(transform.position, contactRadius))
        {
            if (hit == null) continue;

            GoblinAI touchingEnemy = hit.GetComponent<GoblinAI>();
            if (touchingEnemy == null) touchingEnemy = hit.GetComponentInParent<GoblinAI>();

            // El contagio entre enemigos solo refresca a quien ya es caminante
            // de fuego. Así el contacto renueva su duración sin convertir la
            // Ronda de Asalto en una cadena que encienda a toda la horda.
            if (sourceEnemy != null && touchingEnemy != null && touchingEnemy != sourceEnemy
                && touchingEnemy.IsFireWalker)
            {
                touchingEnemy.IgniteAsFireWalker();
                continue;
            }

            bool burnable = hit.CompareTag("Player") || hit.CompareTag("EnergyCenter");
            if (!burnable) continue;

            Health target = hit.GetComponent<Health>();
            if (target == null || target.CurrentHealth <= 0
                || target.IsInvulnerable || RespawnImmunity.IsActiveFor(target)) continue;

            BurningEffect burn = target.GetComponent<BurningEffect>();
            if (burn == null) burn = target.gameObject.AddComponent<BurningEffect>();

            burn.Setup(burnTickDamageMin, burnTickDamageMax, burnTickInterval, burnDuration,
                burnSpreadRadius, burnSpreadCheckInterval);
        }
    }

    /// <summary>Deja el piso en llamas donde cayó y alrededor.
    ///
    /// Se apoya en `LavaTerrain` para no prender celdas que no son piso: una
    /// llama dibujada dentro de una pared se ve mal, y una dentro de un hueco se
    /// vería flotando sobre el vacío.
    ///
    /// Las llamas quedan sueltas en la escena a propósito, sin colgar del
    /// enemigo: el enemigo se destruye al morir, y si el fuego fuera hijo suyo
    /// se iría con él — justo cuando tiene que empezar a existir.</summary>
    private void SpawnDeathFire()
    {
        if (deathFireSpawned) return;
        deathFireSpawned = true;

        Vector2 center = transform.position;

        for (int dx = -deathFireRadius; dx <= deathFireRadius; dx++)
        {
            for (int dy = -deathFireRadius; dy <= deathFireRadius; dy++)
            {
                bool isCenterCell = dx == 0 && dy == 0;

                // La celda donde cayó se prende siempre; las de alrededor, a
                // suerte, para que el reguero salga irregular.
                if (!isCenterCell && Random.value > deathFireCellChance) continue;

                Vector2 cell = center + new Vector2(dx, dy);
                if (!LavaTerrain.IsLandable(cell)) continue;

                FirePatch.Create(LavaTerrain.CellCenter(LavaTerrain.ToCell(cell)),
                    Random.Range(deathFireLifeRange.x, deathFireLifeRange.y),
                    deathFireTickInterval, deathFireDamageRadius,
                    deathFireDamageMin, deathFireDamageMax, FlameSortingOrder);
            }
        }

        ArrowFx.Burst(center, 26, flameColor, 0.18f, 0.9f, 0.45f);
    }
}
