using UnityEngine;

/// <summary>
/// El meteorito que escupe el Cañón: vuela recto y revienta contra lo primero
/// que toca.
///
/// ====================== ESTA EXPLOSIÓN SÍ LASTIMA A LOS ALIADOS ======================
///
/// Y es la única del juego que lo hace a propósito, así que conviene decir por
/// qué no pasa por donde pasa todo lo demás.
///
/// `EnemyTargeting.GetHealth` es el embudo por el que preguntan la daga
/// automática, el hielo, el rayo y las otras explosiones: "¿esto es un enemigo
/// válido?". Y contesta que NO para los aliados convertidos y para la serpiente
/// que se está encantando — deliberadamente, porque un flechazo perdido que
/// mate al aliado que acabas de ganarte se lee como un bug.
///
/// El Cañón es otra cosa. El encargo pide expresamente que pueda alcanzar
/// aliados por accidente, y esa es su mitad peligrosa: es una trampa que el
/// jugador COLOCA y ORIENTA, así que dónde apunta es decisión suya y las
/// consecuencias también. Un cañón que esquivara mágicamente a los amigos sería
/// un arma sin contraindicación, y entonces no habría nada que decidir al
/// orientarlo.
///
/// Por eso busca `Health` a secas en vez de preguntarle al embudo. No es un
/// descuido ni un atajo: es la excepción, y está acá y en ningún otro sitio.
///
/// ====================== CONTRA LA PARED TAMBIÉN REVIENTA ======================
///
/// Se le pregunta al mismo juez que todo el resto del juego
/// (`LavaTerrain.IsBlocked`), que lee las tilemaps de paredes y objetos. Un
/// proyectil que atravesara la pared y explotara del otro lado dañaría a través
/// de la piedra, y uno que se borrara sin explotar dejaría al jugador sin saber
/// si acertó.
/// </summary>
public class CannonMeteor : MonoBehaviour
{
    /// <summary>Daño de un meteorito, de mínimo y de máximo. Los dos números
    /// son del encargo.
    ///
    /// Se sortea con `Random.Range` y pasa por `CritSystem.Roll` igual que todo
    /// el daño del jugador en este juego — es el embudo único de los críticos
    /// (y no se le pregunta por el veneno ni por el fuego, que son daño con el
    /// tiempo).</summary>
    public const int MinDamage = 25;
    public const int MaxDamage = 50;

    /// <summary>Radio de la explosión, en celdas de mundo.
    ///
    /// NI 3 NI 1.5: 1.45. Los tres números salieron de la misma cuenta, y los
    /// dos primeros estaban mal.
    ///
    /// El encargo pide "aproximadamente 3 x 3 cuadrículas". 3 es el DIÁMETRO,
    /// así que escribir 3 como radio daría un 6x6 — cuatro veces el área
    /// pedida. Pero 1.5 tampoco sirve, y eso es menos evidente: un círculo de
    /// radio 1.5 centrado en el medio de una celda llega justo al BORDE de la
    /// celda que está dos más allá, así que alcanza 13 celdas en forma de cruz
    /// y no 9. Lo encontró `sim_canon.py` contando celdas.
    ///
    /// 1.45 cumple las dos cosas a la vez:
    ///   - Llega a 1.414, la distancia a los centros de las cuatro celdas
    ///     DIAGONALES, así que las 9 del 3x3 cuentan de verdad — con 1.2 un
    ///     enemigo paradito en una esquina del 3x3 se salvaba.
    ///   - Se queda por debajo de 1.5, así que no roza nada de la cuarta
    ///     celda.
    /// </summary>
    public const float BlastRadius = 1.45f;

    /// <summary>Qué tan rápido sale. Alto a propósito: el encargo pide que el
    /// disparo salga rápido para que cueste esquivarlo, pero no que sea
    /// imposible — a esta velocidad un enemigo veloz y lo bastante lejos todavía
    /// llega a salirse de la línea.</summary>
    public const float Speed = 13f;

    /// <summary>Cuánto vive antes de rendirse. Es el seguro de un proyectil que
    /// no tocó nada: sin esto, uno disparado hacia un pasillo abierto volaría
    /// para siempre.</summary>
    private const float MaxFlightSeconds = 3.5f;

    private static readonly Color BlastColor = new Color(1f, 0.55f, 0.2f);

    private Vector2 direction;
    private float flying;
    private bool exploded;

    public static CannonMeteor Fire(Vector2 from, Vector2 heading)
    {
        GameObject obj = new GameObject("MeteoritoDelCanon");
        obj.transform.position = from;
        obj.transform.localScale = Vector3.one * 0.55f;

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = MeteorVisualFactory.Rock;
        renderer.sortingOrder = 12;

        CannonMeteor meteor = obj.AddComponent<CannonMeteor>();
        meteor.direction = heading.normalized;

        return meteor;
    }

    private void Update()
    {
        if (exploded) return;

        flying += Time.deltaTime;

        if (flying >= MaxFlightSeconds)
        {
            // Se apagó sin tocar nada: desaparece sin explotar. Explotar en el
            // aire a media sala sería una explosión sin causa visible.
            Destroy(gameObject);
            return;
        }

        transform.Rotate(0f, 0f, -420f * Time.deltaTime);

        Vector2 position = transform.position;
        Vector2 step = direction * Speed * Time.deltaTime;

        // SE PRUEBA EL CAMINO EN SUB-PASOS, no de un salto, porque si no un
        // tirón de cuadros deja pasar el meteorito a través de la pared.
        //
        // Y CONVIENE DECIR CONTRA QUÉ PROTEGE DE VERDAD, porque el número no es
        // el que uno supondría. `LavaTerrain.IsBlocked` pregunta por la CELDA
        // que contiene el punto, así que una pared se detecta en todo su ancho:
        // una celda entera. A 13 unidades por segundo y 60 cuadros, el salto
        // mide 0.22 — no atraviesa nada, y el sub-paso no haría falta.
        //
        // Donde sí hace falta es por debajo de 13 cuadros por segundo: ahí el
        // salto pasa de 1 y la pared entra entera entre dos cuadros. O sea que
        // esto no arregla un bug del juego andando bien — protege de un TIRÓN
        // (una carga, un pico de basura recolectada), que es justo cuando el
        // jugador menos entendería ver un meteorito salir del otro lado de la
        // piedra. Medido en `sim_canon.py` a 10 cuadros por segundo.
        //
        // Es el mismo recaudo que ya toma el Centro de Energía al salir
        // disparado (ver `EnergyCenterEffects.UpdateKnockback`).
        int subSteps = Mathf.Clamp(Mathf.CeilToInt(step.magnitude / 0.18f), 1, 8);
        Vector2 subStep = step / subSteps;

        for (int i = 0; i < subSteps; i++)
        {
            Vector2 next = position + subStep;

            if (LavaTerrain.IsBlocked(next))
            {
                // Revienta DONDE TOCÓ, no dentro de la pared: así el centro de
                // la explosión queda del lado jugable y el área alcanza a lo
                // que estaba delante del muro.
                Explode(position);
                return;
            }

            position = next;

            if (HitSomething(position)) return;
        }

        transform.position = position;
    }

    /// <summary>Si en este punto hay algo con vida, revienta. Devuelve true si
    /// ya explotó.</summary>
    private bool HitSomething(Vector2 position)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(position, 0.3f);

        for (int i = 0; i < hits.Length; i++)
        {
            Health health = hits[i].GetComponentInParent<Health>();
            if (health == null) continue;

            // NO REVIENTA CONTRA EL CAÑÓN QUE LO DISPARÓ ni contra otro cañón:
            // nacen pegados a la boca, así que sin esto explotarían en el acto.
            if (hits[i].GetComponentInParent<MeteorCannon>() != null) continue;

            if (health.CurrentHealth <= 0) continue;

            Explode(position);
            return true;
        }

        return false;
    }

    private void Explode(Vector2 at)
    {
        if (exploded) return;
        exploded = true;

        ArrowFx.Burst(at, 26, BlastColor, 0.16f, 0.55f, BlastRadius);
        ArrowFx.Burst(at, 12, new Color(0.35f, 0.3f, 0.3f), 0.14f, 0.7f, BlastRadius * 1.1f);

        CameraFollow camera = Object.FindObjectOfType<CameraFollow>();
        if (camera != null) camera.Shake(0.25f);

        DealAreaDamage(at);

        Destroy(gameObject);
    }

    /// <summary>El daño en área. Ver el comentario de la clase: acá se busca
    /// `Health` a secas, sin pasar por el filtro de "enemigo válido", porque
    /// esta explosión SÍ tiene que poder alcanzar a los aliados.</summary>
    private void DealAreaDamage(Vector2 at)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(at, BlastRadius);

        // UN CUERPO, UN GOLPE. Un enemigo con el cuerpo y su zona de daño en
        // dos colliders distintos entraría dos veces en la lista y cobraría
        // doble — es el mismo problema que ya resolvió la flecha perforante con
        // su `alreadyDamaged`.
        System.Collections.Generic.HashSet<Health> already =
            new System.Collections.Generic.HashSet<Health>();

        for (int i = 0; i < hits.Length; i++)
        {
            Health health = hits[i].GetComponentInParent<Health>();
            if (health == null) continue;
            if (health.CurrentHealth <= 0) continue;

            // El propio cañón no se daña a sí mismo.
            if (hits[i].GetComponentInParent<MeteorCannon>() != null) continue;

            if (!already.Add(health)) continue;

            int baseDamage = Random.Range(MinDamage, MaxDamage + 1);
            int damage = CritSystem.Roll(baseDamage, out bool isCrit);

            health.TakeDamage(damage, at, "Cañón de Meteoritos", isCrit: isCrit);

            Vector2 away = (Vector2)health.transform.position - at;
            if (away.sqrMagnitude < 0.0001f) away = Random.insideUnitCircle.normalized;

            EnemyTargeting.ApplyKnockbackIfPossible(hits[i], away.normalized * 8f, 0.22f);
        }
    }
}
