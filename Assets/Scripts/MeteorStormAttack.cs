using System.Collections;
using UnityEngine;

/// <summary>
/// La Lluvia de Meteoritos: el tercer ataque de las Grietas (ver
/// `RiftAttackController`).
///
/// Usa EXACTAMENTE el mismo arte que la habilidad del jugador —el anillo de
/// aviso y la roca ardiendo salen los dos de `MeteorVisualFactory`, que se
/// extrajo de `MeteorRainAbility` justo para esto— y es a propósito: la gracia
/// del ataque es el reconocimiento. "Esto es lo mismo que yo tiro, pero ahora
/// me lo tiran a mí".
///
/// DOS FASES, según dónde esté el jugador:
///
/// - CERCA (dentro de `directRange`): la Grieta se los tira DIRIGIDOS, como
///   la habilidad "Meteoros Dirigidos" — salen del portal y vuelan hacia el
///   jugador.
/// - LEJOS: ya no le llegan de frente, así que los tira al TECHO y caen desde
///   arriba sobre la zona del jugador, como la "Lluvia de Meteoros". Se ve
///   salir la roca hacia arriba y perderse de cuadro; un instante después
///   aparece el anillo de aviso allá y cae.
///
/// Esa transición es lo que hace que alejarse no sea una solución: cambia el
/// ataque, no lo apaga.
///
/// TIEMBLA LA PANTALLA todo el ataque, de fondo y bajito, además del golpe
/// fuerte en cada impacto. El temblor constante no hace daño: desconcentra, y
/// eso es parte del ataque.
///
/// DAÑA A TODO lo que tenga `Health`: al jugador, a las cajas rompibles y a
/// los propios enemigos de la Grieta. No hay lista de excepciones a propósito
/// — al otro lado no le importa aplastar a los suyos con tal de que no cierres
/// la herida.
/// </summary>
public class MeteorStormAttack : MonoBehaviour, IRiftAttack
{
    private const int MeteorSortingOrder = 15;
    private const int WarningSortingOrder = 4;

    [Header("Andanada")]
    [SerializeField] private Vector2Int meteorCount = new Vector2Int(10, 16);
    [SerializeField] private Vector2 gapBetweenMeteors = new Vector2(0.25f, 0.7f);

    [Header("Fase DIRIGIDA (jugador cerca)")]
    [Tooltip("Hasta esta distancia, la Grieta tira los meteoritos directo al jugador. Más lejos que esto, pasa a tirarlos al techo.")]
    [SerializeField] private float directRange = 9f;
    [SerializeField] private float directSpeed = 7.5f;
    [Tooltip("Cuánto se adelanta al movimiento del jugador al apuntar. 0 apunta a donde está; más alto apunta a donde VA a estar.")]
    [SerializeField] private float directLead = 0.35f;

    [Header("Fase del TECHO (jugador lejos)")]
    [SerializeField] private float ceilingLaunchSpeed = 16f;
    [Tooltip("Cuánto tarda en volver a caer después de salirse por arriba.")]
    [SerializeField] private Vector2 ceilingDelayRange = new Vector2(0.5f, 1.1f);
    [Tooltip("Radio alrededor del jugador donde caen los meteoritos del techo.")]
    [SerializeField] private float ceilingSpreadRadius = 4.5f;

    [Header("Caída e impacto")]
    [SerializeField] private float warningDuration = 0.65f;
    [SerializeField] private float fallHeight = 5f;
    [SerializeField] private float fallDuration = 0.3f;
    [SerializeField] private float meteorScale = 0.7f;
    [SerializeField] private float impactRadius = 1.2f;
    [SerializeField] private int minDamage = 4;
    [SerializeField] private int maxDamage = 8;
    [SerializeField] private float knockbackForce = 7f;
    [SerializeField] private float knockbackDuration = 0.2f;

    [Header("Temblor de pantalla")]
    [Tooltip("El temblor de fondo que corre durante TODO el ataque. Bajo a propósito: molesta la puntería sin marear.")]
    [SerializeField] private float ambientShake = 0.035f;
    [SerializeField] private float impactShake = 0.16f;

    public bool IsRunning { get; private set; }

    private Transform player;
    private CameraFollow cameraFollow;
    private int meteorsInFlight;
    private bool volleyFinished;
    private float tension01;
    private float rangeMultiplier = 1f;

    public static MeteorStormAttack Launch(Vector3 riftPosition, float tension = 0f)
    {
        GameObject obj = new GameObject("LluviaDeMeteoritos");
        obj.transform.position = riftPosition;

        MeteorStormAttack storm = obj.AddComponent<MeteorStormAttack>();
        storm.tension01 = Mathf.Clamp01(tension);
        storm.rangeMultiplier = RiftAttackController.RangeMultiplierAt(riftPosition);
        storm.Begin();

        return storm;
    }

    private void Begin()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        if (Camera.main != null) cameraFollow = Camera.main.GetComponent<CameraFollow>();

        IsRunning = true;
        StartCoroutine(VolleyRoutine());
    }

    private void Update()
    {
        if (!IsRunning) return;

        // Temblor de fondo mientras dure el ataque.
        if (cameraFollow != null) cameraFollow.Shake(ambientShake);

        // El ataque termina recién cuando cayó el último meteorito, no cuando
        // se lanzó el último: si terminara al lanzar, el siguiente ataque
        // podría empezar con rocas todavía en el aire.
        if (volleyFinished && meteorsInFlight <= 0)
        {
            IsRunning = false;
            Destroy(gameObject);
        }
    }

    private IEnumerator VolleyRoutine()
    {
        int count = Random.Range(meteorCount.x, meteorCount.y + 1);

        for (int i = 0; i < count; i++)
        {
            meteorsInFlight++;

            // La fase se decide POR METEORITO y no una vez al principio: si el
            // jugador corre a mitad de la andanada, los que falten cambian de
            // modo con él.
            bool playerIsClose = player != null &&
                Vector2.Distance(transform.position, player.position)
                    <= directRange * Mathf.Lerp(1f, rangeMultiplier, tension01);

            if (playerIsClose) StartCoroutine(DirectMeteorRoutine());
            else StartCoroutine(CeilingMeteorRoutine());

            yield return new WaitForSeconds(Random.Range(gapBetweenMeteors.x, gapBetweenMeteors.y)
                * Mathf.Lerp(1f, 0.72f, tension01));
        }

        volleyFinished = true;
    }

    /// <summary>Fase cercana: la roca sale del portal y vuela hacia el
    /// jugador. Apunta con una pizca de adelanto al movimiento, así caminar en
    /// línea recta no la esquiva sola — pero no es teledirigida: el destino se
    /// fija al salir, y cambiar de rumbo SÍ la esquiva. Esa es la diferencia
    /// entre un ataque exigente y uno injusto.</summary>
    private IEnumerator DirectMeteorRoutine()
    {
        if (player == null)
        {
            meteorsInFlight--;
            yield break;
        }

        Vector2 target = (Vector2)player.position;

        Rigidbody2D playerBody = player.GetComponent<Rigidbody2D>();
        if (playerBody != null) target += playerBody.velocity * directLead;

        GameObject meteor = CreateMeteorVisual();
        meteor.transform.position = transform.position;

        Vector2 origin = transform.position;
        float distance = Vector2.Distance(origin, target);
        float travel = Mathf.Max(0.1f, distance / Mathf.Max(0.1f, directSpeed));
        float t = 0f;

        while (t < travel)
        {
            t += Time.deltaTime;
            float frac = Mathf.Clamp01(t / travel);

            // Arco: sube y baja en el camino, para que se lea como algo
            // lanzado y no como un láser.
            Vector2 flat = Vector2.Lerp(origin, target, frac);
            float arc = Mathf.Sin(frac * Mathf.PI) * (distance * 0.18f);

            meteor.transform.position = flat + Vector2.up * arc;
            meteor.transform.Rotate(0f, 0f, 420f * Time.deltaTime);

            if (Random.value < 0.6f)
            {
                ArrowFx.Burst(meteor.transform.position, 1, new Color(1f, 0.55f, 0.1f), 0.1f, 0.22f, 0.04f);
            }

            yield return null;
        }

        Destroy(meteor);
        Impact(target);

        meteorsInFlight--;
    }

    /// <summary>Fase lejana: la roca sale DISPARADA HACIA ARRIBA desde el
    /// portal y se pierde de cuadro; un instante después aparece el anillo de
    /// aviso cerca del jugador y cae desde el cielo. Es la misma roca contada
    /// en dos tramos — la ilusión de que la tiró al techo y volvió a bajar.</summary>
    private IEnumerator CeilingMeteorRoutine()
    {
        GameObject rising = CreateMeteorVisual();
        rising.transform.position = transform.position;

        float riseTime = 0.45f;
        float t = 0f;
        float drift = Random.Range(-1.5f, 1.5f);

        while (t < riseTime)
        {
            t += Time.deltaTime;

            rising.transform.position += new Vector3(drift, ceilingLaunchSpeed, 0f) * Time.deltaTime;
            rising.transform.Rotate(0f, 0f, 420f * Time.deltaTime);

            // Se achica al subir: se está "yendo" en profundidad hacia el
            // techo, no solo hacia arriba en pantalla.
            float frac = Mathf.Clamp01(t / riseTime);
            rising.transform.localScale = Vector3.one * Mathf.Lerp(meteorScale, meteorScale * 0.35f, frac);

            yield return null;
        }

        Destroy(rising);

        yield return new WaitForSeconds(Random.Range(ceilingDelayRange.x, ceilingDelayRange.y));

        Vector2 landingPoint = player != null
            ? (Vector2)player.position + Random.insideUnitCircle * ceilingSpreadRadius * rangeMultiplier
            : (Vector2)transform.position + Random.insideUnitCircle * ceilingSpreadRadius * rangeMultiplier;

        yield return FallOnto(landingPoint);

        meteorsInFlight--;
    }

    /// <summary>El aviso en el piso y la caída desde arriba — el mismo
    /// mecanismo (y el mismo arte) que la Lluvia de Meteoros del jugador.</summary>
    private IEnumerator FallOnto(Vector2 landingPoint)
    {
        GameObject warning = CreateWarningRing();
        warning.transform.position = landingPoint;

        float t = 0f;
        while (t < warningDuration)
        {
            t += Time.deltaTime;
            AnimateWarningRing(warning, Mathf.Clamp01(t / warningDuration));
            yield return null;
        }

        Destroy(warning);

        GameObject meteor = CreateMeteorVisual();
        float ft = 0f;

        while (ft < fallDuration)
        {
            ft += Time.deltaTime;
            float frac = Mathf.Clamp01(ft / fallDuration);

            float height = Mathf.Lerp(fallHeight, 0f, frac * frac);
            meteor.transform.position = landingPoint + Vector2.up * height;
            meteor.transform.localScale = Vector3.one * Mathf.Lerp(meteorScale * 0.5f, meteorScale, frac);
            meteor.transform.Rotate(0f, 0f, 480f * Time.deltaTime);

            if (Random.value < 0.55f)
            {
                ArrowFx.Burst(meteor.transform.position, 1, new Color(1f, 0.55f, 0.1f), 0.1f, 0.22f, 0.04f);
            }

            yield return null;
        }

        Destroy(meteor);
        Impact(landingPoint);
    }

    private void Impact(Vector2 point)
    {
        ArrowFx.Burst(point, 16, new Color(1f, 0.5f, 0.05f), 0.22f, 0.4f, impactRadius * 0.8f);
        ArrowFx.Burst(point, 8, new Color(1f, 0.85f, 0.3f), 0.14f, 0.25f, impactRadius * 0.5f);

        if (cameraFollow != null) cameraFollow.Shake(impactShake);

        DealDamage(point);
    }

    /// <summary>Daño a TODO lo que tenga `Health` en el radio. Igual que el
    /// fuego, usa `GetComponent&lt;Health&gt;()` genérico y NO
    /// `EnemyTargeting`, que solo devuelve enemigos válidos: acá tiene que
    /// pegarle al jugador, a las cajas y a los propios goblins.</summary>
    private void DealDamage(Vector2 point)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(point, impactRadius);

        foreach (Collider2D hit in hits)
        {
            if (hit.isTrigger) continue;

            // SE BUSCA TAMBIEN HACIA ARRIBA. El Centro de Energia tiene su
            // collider en la raiz pero no todo lo golpeable del juego esta
            // armado igual, y un GetComponent a secas se perdia justamente al
            // Centro — que es el objetivo mas importante que estos meteoritos
            // deberian poder amenazar. Sin esto, la lluvia de meteoritos de la
            // Grieta era un ataque que no podia tocar lo unico que el jugador
            // esta obligado a defender.
            Health health = hit.GetComponent<Health>();
            if (health == null) health = hit.GetComponentInParent<Health>();

            if (health == null || health.CurrentHealth <= 0) continue;

            // El Centro con Levitación no está en el piso: la roca revienta
            // debajo de él. Ver `EnergyCenterEffects.FloatsOverGroundImpacts`.
            if (EnergyCenterEffects.FloatsOverGroundImpacts(health)) continue;

            int damage = Random.Range(minDamage, maxDamage + 1);
            health.TakeDamage(damage, point, "Meteorito de la Grieta");

            Vector2 direction = ((Vector2)hit.transform.position - point).normalized;
            if (direction.sqrMagnitude < 0.0001f) direction = Random.insideUnitCircle.normalized;

            IKnockbackable knockbackable = hit.GetComponent<IKnockbackable>();
            if (knockbackable != null) knockbackable.ApplyKnockback(direction * knockbackForce, knockbackDuration);
        }
    }

    private GameObject CreateMeteorVisual()
    {
        GameObject obj = new GameObject("MeteoritoDeGrieta");
        // El controlador destruye este ataque al morir el jugador. El
        // proyectil debe pertenecerle para que las coroutines canceladas no
        // dejen rocas suspendidas en escena.
        obj.transform.SetParent(transform, false);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = MeteorVisualFactory.Rock;
        renderer.sortingOrder = MeteorSortingOrder;

        obj.transform.localScale = Vector3.one * meteorScale;
        return obj;
    }

    private GameObject CreateWarningRing()
    {
        GameObject obj = new GameObject("AvisoDeMeteorito");
        obj.transform.SetParent(transform, false);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = MeteorVisualFactory.Ring;

        // Rojo más saturado que el aviso del jugador: tiene que distinguirse
        // de un vistazo de los meteoritos propios, porque este hay que
        // ESQUIVARLO y el otro no.
        renderer.color = new Color(1f, 0.15f, 0.05f, 0.25f);
        renderer.sortingOrder = WarningSortingOrder;

        obj.transform.localScale = Vector3.one * impactRadius * 0.7f;
        return obj;
    }

    private void AnimateWarningRing(GameObject warning, float frac)
    {
        if (warning == null) return;

        warning.transform.localScale = Vector3.one * Mathf.Lerp(impactRadius * 0.7f, impactRadius * 2f, frac);

        SpriteRenderer renderer = warning.GetComponent<SpriteRenderer>();
        if (renderer == null) return;

        // Parpadea cada vez más rápido a medida que se acerca el impacto.
        float pulse = Mathf.PingPong(frac * Mathf.Lerp(4f, 10f, frac), 1f);
        Color color = renderer.color;
        color.a = Mathf.Lerp(0.25f, 0.9f, pulse) * Mathf.Lerp(0.6f, 1f, frac);
        renderer.color = color;
    }

    private void OnDestroy()
    {
        IsRunning = false;
    }
}
