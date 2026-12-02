using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Embestida del jefe "Goblin" (Tier 2 de los 3 jefes de Grieta, ver
/// SpawnPointObjective/BossTierAssignment) — se agrega por código SOLO a
/// ese jefe en particular, igual que LastStandBoneBurst.
///
/// Cuando el jugador está a buena distancia (ni pegado, ni fuera de rango),
/// el goblin se tiñe de rojo (mismo tinte que la Ronda de Asalto) y arranca
/// una embestida rapidísima en línea recta, tomando control TOTAL del
/// movimiento (ver GoblinAI.SetMovementSuppressed) hasta que pasa una de
/// estas 3 cosas:
///
/// 1) Toca al jugador: desde ahí el jugador queda "pegado" a la embestida
///    (ApplyKnockback con la MISMA velocidad, refrescado cada frame) hasta
///    que el goblin choca contra una pared — recién ahí se tira el daño y
///    el goblin queda aturdido (no puede atacar de inmediato, evitando un
///    segundo golpe gratis sin cooldown).
/// 2) No lo toca pero sí hay pared adelante: mismo choque y aturdido que el
///    caso 1, sin tirar daño.
/// 3) No lo toca y no hay pared cerca: al detectar que ya pasó de largo la
///    posición donde estaba el jugador al arrancar, sigue derecho un tramo
///    extra al azar (como si "tardara en darse cuenta") y después frena
///    gradual hasta 0, recupera su color normal y vuelve a la IA de
///    siempre — sin aturdirse, no hubo ningún golpe.
///
/// QUÉ CUENTA COMO "PARED", Y DÓNDE SE LA MIDE. Todo lo que el pathfinding
/// considera sólido: paredes del Tilemap, huecos, Cofres/Cajas/Estantes y
/// Barricadas (ver `IsBodyClear`, que pregunta por el MISMO criterio que la
/// navegación, así que no hay dos listas de obstáculos que puedan quedar
/// desincronizadas). Y se la mide contra el CUERPO del jefe, no contra su
/// centro: un jefe mide hasta 0.72 de ancho y antes seguía de largo hasta
/// que su punto central entraba en la celda bloqueada, o sea con medio
/// cuerpo ya adentro del obstáculo.
///
/// NUNCA TERMINA TRABADO. `RecoverFromOverlap` corre al chocar y al
/// terminar la habilidad: si el cuerpo quedó pisando algo (puede pasar sin
/// que sea culpa de la embestida — una Barricada puesta encima de él
/// mientras avisaba, por ejemplo) retrocede por donde vino hasta salir, y
/// si eso no alcanza va a la celda caminable más cercana. Nunca a su
/// Grieta, nunca muerto: ver `EnemyStuckWatchdog.Resolve`.
/// </summary>
[RequireComponent(typeof(GoblinAI))]
[RequireComponent(typeof(Health))]
[RequireComponent(typeof(SpriteRenderer))]
public class GoblinChargeAttack : MonoBehaviour
{
    [Header("Disparo — a qué distancia del jugador conviene embestir")]
    [SerializeField] private float minTriggerRange = 2.2f;
    [SerializeField] private float maxTriggerRange = 6.5f;
    [SerializeField] private float chargeCooldown = 7f;
    [Tooltip("Antes de arrancar a embestir de verdad: tinte rojo + una pausa cortita, así el jugador tiene un instante para reaccionar/moverse al costado.")]
    [SerializeField] private float telegraphDuration = 0.4f;
    [SerializeField] private LayerMask obstacleLayerMask = 1 << 8;

    [Header("Embestida")]
    [Tooltip("Bajada de 11 a 6.5. A 11 el jefe cruzaba media pantalla mientras su animacion daba un paso: el movimiento y el dibujo contaban cosas distintas y el golpe se sentia falso. A 6.5 sigue siendo mas del cuadruple de su caminata (1.5), o sea que sigue leyendose como una embestida, pero ya se puede seguir con la vista.")]
    [SerializeField] private float chargeSpeed = 6.5f;
    [SerializeField] private int minChargeDamage = 6;
    [SerializeField] private int maxChargeDamage = 11;
    [SerializeField] private float hitRadius = 0.5f;
    [Tooltip("Tope de seguridad por si el jugador llega a quedar enganchado y nunca aparece ninguna pared (mapa rarísimo) — nunca sigue embistiendo más que esto desde que arrancó.")]
    [SerializeField] private float maxChargeDistance = 16f;

    [Header("Si NO conecta y no hay pared — frenada gradual (caso 3)")]
    [SerializeField] private float overshootExtraMin = 1.2f;
    [SerializeField] private float overshootExtraMax = 2.6f;
    [SerializeField] private float decelDuration = 0.35f;

    [Header("Control de que la embestida AVANCE de verdad")]
    [Tooltip("Cada cuanto se controla que la embestida este avanzando de verdad, en segundos.")]
    [SerializeField] private float progressCheckInterval = 0.2f;
    [Tooltip("Cuanto tiene que haber avanzado en ese rato, en unidades de mundo, para que cuente como que avanza.\n\nA 6.5 de velocidad un control de 0.2s deberia darle 1.3, asi que 0.3 solo salta cuando esta FRENADO DE VERDAD contra algo, no cuando va un poco mas lento. Es la red de seguridad del caso que no se pueda prever: si algo lo tiene clavado contra un obstaculo, la embestida termina en choque y aturdimiento, que es lo que se ve, en vez de dejarlo corriendo contra la pared sin moverse.")]
    [SerializeField] private float minProgressPerCheck = 0.3f;

    [Header("Choque contra pared — aturdido (casos 1 y 2)")]
    [SerializeField] private float stunDuration = 1.3f;
    [SerializeField] private Color stunParticleColor = new Color(1f, 0.92f, 0.3f);
    [SerializeField] private float stunParticleInterval = 0.18f;
    [SerializeField] private float stunParticleHeadOffset = 0.5f;
    [SerializeField] private Color wallImpactDustColor = new Color(0.55f, 0.5f, 0.48f);

    [Header("Color")]
    [SerializeField] private Color chargeColor = new Color(0.85f, 0.12f, 0.1f);

    private enum State { Idle, Telegraph, Charging, Stunned, Decelerating }

    private GoblinAI goblinAI;
    private Health health;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private HitFeedback hitFeedback;
    private Transform player;
    private Health playerHealth;
    private IKnockbackable playerKnockback;

    private State state = State.Idle;

    /// <summary>True mientras este jefe esta en medio de su embestida —
    /// avisando, cargando o frenando.
    ///
    /// Lo mira `GoblinAI.ApplyKnockback` para IGNORAR los empujones durante
    /// ese rato. Un jefe al que los flechazos arrastran de costado mientras
    /// hace su ataque se ve roto: la animacion dice una cosa y el cuerpo va
    /// para otra, y encima el ataque deja de poder esquivarse leyendo hacia
    /// donde apunta, porque va a terminar en otro lado.
    ///
    /// El dano NO se toca: al jefe se le sigue pegando igual. Lo unico que
    /// deja de pasarle es que lo muevan.</summary>
    public bool IsPerformingAbility =>
        state == State.Telegraph || state == State.Charging || state == State.Decelerating;
    private float cooldownTimer;
    private float telegraphTimer;
    private float stunTimer;
    private float decelTimer;
    private float stunParticleTimer;

    private Color cachedBaseColor;
    private Vector2 chargeDirection;
    private Vector2 chargeOrigin;
    private float targetProjectionAtLaunch;
    private float traveledDistance;
    private bool hitPlayerDuringCharge;
    private bool overshootDecided;
    private bool wallFoundAheadAfterOvershoot;
    private float overshootStopProjection;
    private Vector2 progressCheckPosition;
    private float progressCheckTimer;

    private void Awake()
    {
        goblinAI = GetComponent<GoblinAI>();
        health = GetComponent<Health>();
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        hitFeedback = GetComponent<HitFeedback>();

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerHealth = playerObj.GetComponent<Health>();
            playerKnockback = playerObj.GetComponent<IKnockbackable>();
        }

        // Arranca a mitad de cooldown, mismo criterio que LastStandBoneBurst
        // — así no tarda el tiempo completo en mostrar la habilidad apenas
        // aparece el jefe.
        cooldownTimer = chargeCooldown * 0.5f;
    }

    private void Update()
    {
        if (health.CurrentHealth <= 0)
        {
            if (state != State.Idle) EndAbility();
            return;
        }
        if (player == null) return;

        // CONGELADO NO EMBISTE, NI SIGUE EMBISTIENDO. El arranque ya lo frena
        // `IsAvailableForSpecialAttack` en UpdateIdle, pero un jefe que YA venia
        // embistiendo seguia de largo: esta habilidad le toma el control del
        // movimiento a GoblinAI, asi que el freno por hielo de alla no lo
        // alcanzaba. Se veia un jefe escarchado, celeste y aparentemente quieto
        // atropellando igual.
        //
        // Cortar aca lo devuelve a GoblinAI, que lo deja clavado mientras le
        // dure el hielo. `EndAbility` ya se encarga de todo lo demas: le
        // devuelve el color, le suelta el movimiento y le reinicia el cooldown.
        if (state != State.Idle && goblinAI.IsFrozen)
        {
            EndAbility();
            return;
        }

        switch (state)
        {
            case State.Idle: UpdateIdle(); break;
            case State.Telegraph: UpdateTelegraph(); break;
            case State.Charging: UpdateCharging(); break;
            case State.Stunned: UpdateStunned(); break;
            case State.Decelerating: UpdateDecelerating(); break;
        }
    }

    private void UpdateIdle()
    {
        // El chequeo va ANTES de descontar el reloj: congelado, el cooldown se
        // pausa en vez de seguir corriendo. Si no, la embestida saldria en el
        // frame exacto en que se termina el hielo.
        if (!goblinAI.IsAvailableForSpecialAttack) return;

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer > 0f) return;

        float distance = Vector2.Distance(transform.position, player.position);
        if (distance < minTriggerRange || distance > maxTriggerRange) return;
        if (Physics2D.Linecast(transform.position, player.position, obstacleLayerMask)) return;

        StartTelegraph();
    }

    private void StartTelegraph()
    {
        state = State.Telegraph;
        telegraphTimer = telegraphDuration;

        cachedBaseColor = hitFeedback != null ? hitFeedback.BaseColor : spriteRenderer.color;
        SetTint(chargeColor);

        goblinAI.SetMovementSuppressed(true);
    }

    private void UpdateTelegraph()
    {
        telegraphTimer -= Time.deltaTime;
        if (telegraphTimer > 0f) return;

        StartCharge();
    }

    private void StartCharge()
    {
        Vector2 dir = (Vector2)player.position - (Vector2)transform.position;
        chargeDirection = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.down;

        chargeOrigin = transform.position;
        targetProjectionAtLaunch = Vector2.Dot((Vector2)player.position - chargeOrigin, chargeDirection);
        traveledDistance = 0f;
        hitPlayerDuringCharge = false;
        overshootDecided = false;
        wallFoundAheadAfterOvershoot = false;

        spriteRenderer.flipX = chargeDirection.x > 0f;

        progressCheckPosition = chargeOrigin;
        progressCheckTimer = progressCheckInterval;

        state = State.Charging;
    }

    private void UpdateCharging()
    {
        float speed = chargeSpeed * goblinAI.ExternalSlowFactor;

        // LA ANIMACION VA AL RITMO DEL DESPLAZAMIENTO REAL. Sin esto las patas
        // se movian a velocidad de caminata mientras el cuerpo viajaba cuatro
        // veces mas rapido, que es el patinaje que se veia. El tope evita que a
        // velocidades altas la animacion se vuelva un borron.
        float walk = goblinAI.WalkSpeed;
        if (walk > 0.01f) goblinAI.OverrideAnimSpeed(Mathf.Min(speed / walk, 3.5f));
        float step = speed * Time.deltaTime;
        Vector2 currentPos = transform.position;
        Vector2 nextPos = currentPos + chargeDirection * step;

        // --- Pared adelante: frena en seco justo antes, aturdido. ---
        //
        // CONTRA EL CUERPO, NO CONTRA EL CENTRO. Esto preguntaba por un solo
        // punto, el centro del jefe. Un jefe mide hasta 0.72 de ancho, asi que
        // para cuando su centro entraba en la celda de la pared, su cuerpo ya
        // estaba media celda ADENTRO de la pared (o de la caja — ver
        // Captura_boss_caja.PNG, donde se lo ve embistiendo con medio cuerpo
        // metido en un cajon). Recien ahi frenaba, y la fisica lo escupia para
        // afuera: el jefe se veia atravesar el obstaculo y despues saltar hacia
        // atras solo. Midiendo el borde del cuerpo frena CUANDO LO TOCA.
        if (!IsBodyClear(nextPos))
        {
            HandleWallImpact(currentPos);
            return;
        }

        // --- ¿Está avanzando de verdad? (red de seguridad) ---
        progressCheckTimer -= Time.deltaTime;
        if (progressCheckTimer <= 0f)
        {
            float advanced = Vector2.Dot(currentPos - progressCheckPosition, chargeDirection);
            progressCheckPosition = currentPos;
            progressCheckTimer = progressCheckInterval;

            // El umbral acompaña a lo ralentizado que esté: embistiendo dentro
            // de un campo lento avanza menos por control y eso NO es estar
            // trabado.
            if (advanced < minProgressPerCheck * goblinAI.ExternalSlowFactor)
            {
                HandleWallImpact(currentPos);
                return;
            }
        }

        // --- Tope de seguridad: nunca sigue para siempre. ---
        traveledDistance += step;
        if (traveledDistance >= maxChargeDistance)
        {
            HandleWallImpact(nextPos);
            return;
        }

        // --- ¿Toca al jugador en este paso? Una sola vez por embestida. ---
        // El alcance nunca es MENOR que el bulto del jefe: con `hitRadius` solo,
        // un jefe de 1.3 de ancho podia pasarle el dibujo por encima al jugador
        // sin que contara como que lo atropello.
        float contactReach = Mathf.Max(hitRadius, goblinAI.HurtHalfWidth);

        if (!hitPlayerDuringCharge && Vector2.Distance(nextPos, player.position) <= contactReach)
        {
            hitPlayerDuringCharge = true;

            int damage = Random.Range(minChargeDamage, maxChargeDamage + 1);
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(damage, transform.position, goblinAI.AttackSourceName, spriteRenderer.sprite);
            }
        }

        // --- Ya conectó: el jugador queda pegado a la embestida hasta la
        // pared (ver ApplyKnockback, se refresca cada frame mientras siga
        // embistiendo — apenas se corta, el jugador recupera el control
        // solo en el tiempo que le quede de knockback, bien chico). ---
        if (hitPlayerDuringCharge && playerKnockback != null)
        {
            playerKnockback.ApplyKnockback(chargeDirection * speed, 0.12f);
        }

        // --- No conectó todavía: chequear si ya pasó de largo la posición
        // del jugador al arrancar. Recién ahí se decide, una sola vez, si
        // más adelante hay una pared de verdad (caso 2 — no hace falta hacer
        // nada especial, el chequeo de pared de arriba la va a encontrar
        // sola cuando llegue) o si de verdad no hay ninguna dentro de lo que
        // le queda de presupuesto (caso 3 — ahí sí se sortea CUÁNTO más
        // sigue antes de frenar, "como si tardara un poco en darse cuenta").
        //
        // Ojo: sin este chequeo de pared ANTES de sortear el frenado, una
        // pared que estuviera más lejos que un frenado típico pero DENTRO
        // del presupuesto total terminaba perdiendo contra el azar — el
        // goblin frenaba en el aire a mitad de una habitación que en
        // realidad sí tenía pared un poco más adelante (confirmado con
        // sim_charge.js antes de este arreglo).
        if (!hitPlayerDuringCharge && !overshootDecided)
        {
            float currentProjection = Vector2.Dot(nextPos - chargeOrigin, chargeDirection);
            if (currentProjection >= targetProjectionAtLaunch)
            {
                overshootDecided = true;
                float remainingBudget = Mathf.Max(0f, maxChargeDistance - traveledDistance);

                if (HasWallAhead(nextPos, remainingBudget)) wallFoundAheadAfterOvershoot = true;
                else overshootStopProjection = currentProjection + Random.Range(overshootExtraMin, overshootExtraMax);
            }
        }

        if (!hitPlayerDuringCharge && overshootDecided && !wallFoundAheadAfterOvershoot)
        {
            float currentProjection = Vector2.Dot(nextPos - chargeOrigin, chargeDirection);
            if (currentProjection >= overshootStopProjection)
            {
                StartDecelerate();
                return;
            }
        }

        transform.position = new Vector3(nextPos.x, nextPos.y, transform.position.z);
        if (rb != null) rb.velocity = Vector2.zero;
    }

    /// <summary>Barrido fino hacia adelante (0.25 en 0.25, bien por debajo
    /// del tamaño de una celda) para saber si hay alguna pared dentro de
    /// "maxDistance" — ver el comentario en UpdateCharging sobre por qué
    /// hace falta este chequeo explícito antes de sortear el frenado por
    /// overshoot, en vez de confiar en la suerte.</summary>
    private bool HasWallAhead(Vector2 from, float maxDistance)
    {
        const float step = 0.25f;
        int steps = Mathf.CeilToInt(maxDistance / step);

        for (int i = 1; i <= steps; i++)
        {
            Vector2 sample = from + chargeDirection * (step * i);
            if (!IsBodyClear(sample)) return true;
        }

        return false;
    }

    /// <summary>True si el CUERPO entero del jefe —no su centro— cabe parado en
    /// "center" sin pisar pared, hueco, caja ni barricada.
    ///
    /// Mide el borde del cuerpo en las 8 direcciones. Alcanza de sobra: el
    /// cuerpo es un circulo de 0.36 de radio como maximo (ver
    /// `GoblinAI.gridBodyRadiusCap`) y las celdas miden 1, asi que no existe una
    /// celda que quepa entre dos muestras consecutivas de ese contorno sin que
    /// alguna de las dos la toque.
    ///
    /// Usa el MISMO criterio de solido que el pathfinding
    /// (`GridPathfinder.IsWalkableWorld`), que ya cuenta las paredes del
    /// Tilemap, los huecos, los Cofres/Cajas/Estantes (`DynamicObstacles`) y las
    /// Barricadas puestas por el jugador — o sea que "paredes u objetos solidos"
    /// es UNA sola pregunta, y no una lista que haya que acordarse de
    /// mantener cada vez que el juego suma un obstaculo nuevo.</summary>
    private bool IsBodyClear(Vector2 position)
    {
        Tilemap[] maps = goblinAI.ObstacleTilemaps;

        // "position" es donde quedaria el PIVOTE; el cuerpo vive mas abajo.
        Vector2 center = position + goblinAI.BodyOffset;
        if (!GridPathfinder.IsWalkableWorld(center, maps)) return false;

        float r = goblinAI.BodyRadius;
        if (r <= 0.01f) return true;

        float d = r * 0.70710678f;

        return GridPathfinder.IsWalkableWorld(center + new Vector2(r, 0f), maps)
            && GridPathfinder.IsWalkableWorld(center + new Vector2(-r, 0f), maps)
            && GridPathfinder.IsWalkableWorld(center + new Vector2(0f, r), maps)
            && GridPathfinder.IsWalkableWorld(center + new Vector2(0f, -r), maps)
            && GridPathfinder.IsWalkableWorld(center + new Vector2(d, d), maps)
            && GridPathfinder.IsWalkableWorld(center + new Vector2(d, -d), maps)
            && GridPathfinder.IsWalkableWorld(center + new Vector2(-d, d), maps)
            && GridPathfinder.IsWalkableWorld(center + new Vector2(-d, -d), maps);
    }

    /// <summary>Mueve al jefe de verdad. Mover el transform SOLO no alcanza: el
    /// proyecto tiene Auto Sync Transforms apagado (ver Physics2DSettings), asi
    /// que el cuerpo fisico se queda donde estaba hasta el proximo paso de
    /// fisica y en el medio puede resolver un choque que ya no existe.</summary>
    private void MoveTo(Vector2 position)
    {
        transform.position = new Vector3(position.x, position.y, transform.position.z);

        if (rb != null)
        {
            rb.position = position;
            rb.velocity = Vector2.zero;
        }
    }

    /// <summary>LO SACA DE ADENTRO DE LO QUE HAYA QUEDADO METIDO, y lo deja
    /// listo para seguir peleando.
    ///
    /// Es la garantia de que una embestida nunca termine con el jefe clavado.
    /// Hace falta aunque el chequeo de pared sea perfecto, porque el jefe puede
    /// ARRANCAR la embestida con el cuerpo ya pisando algo (una Barricada que el
    /// jugador le puso encima mientras avisaba, una caja que cayo ahi) — ahi no
    /// hay frenada que lo salve, porque el problema no es hacia donde va.
    ///
    /// Primero intenta la salida que se LEE: retroceder por donde vino, que es
    /// como rebota cualquier cosa que se estrella. Recien si eso no alcanza va a
    /// la celda caminable mas cercana, que es un salto feo pero es la unica que
    /// no puede fallar.
    ///
    /// Nunca lo manda de vuelta a su Grieta ni lo mata, que es lo que hace el
    /// rescate generico (`EnemyStuckWatchdog.Resolve`): a mitad de la pelea
    /// final, cualquiera de esas dos le resuelve el jefe al jugador sin que haya
    /// hecho nada.</summary>
    private void RecoverFromOverlap()
    {
        // Un jefe muerto no se destraba: ya no va a pelear, y moverle el cadaver
        // mientras corre su animacion de muerte se ve como un tiron raro.
        if (health.CurrentHealth <= 0) return;

        Vector2 pos = transform.position;
        if (IsBodyClear(pos)) return;

        for (float back = 0.25f; back <= 3f; back += 0.25f)
        {
            Vector2 candidate = pos - chargeDirection * back;
            if (!IsBodyClear(candidate)) continue;

            MoveTo(candidate);
            return;
        }

        MoveTo(GridPathfinder.FindNearestWalkable(pos, goblinAI.ObstacleTilemaps, 8));
    }

    private void HandleWallImpact(Vector2 stopPosition)
    {
        MoveTo(stopPosition);

        // El aturdimiento tiene que verse DESDE AFUERA del obstaculo. Si llego
        // hasta aca con el cuerpo pisando algo, dejarlo temblando ahi adentro
        // 1.3 segundos seria justo la imagen que habia que sacar.
        RecoverFromOverlap();

        ArrowFx.Burst(transform.position, 10, wallImpactDustColor, 0.1f, 0.3f, 0.3f);

        state = State.Stunned;
        stunTimer = stunDuration;
        stunParticleTimer = 0f;
    }

    private void UpdateStunned()
    {
        stunTimer -= Time.deltaTime;

        // Aturdido es aturdido: el rebote que le pueda quedar de la fisica
        // despues del choque no lo tiene que seguir desplazando.
        if (rb != null) rb.velocity = Vector2.zero;

        stunParticleTimer -= Time.deltaTime;
        if (stunParticleTimer <= 0f)
        {
            stunParticleTimer = stunParticleInterval;
            Vector2 headPos = (Vector2)transform.position + Vector2.up * stunParticleHeadOffset;
            ArrowFx.Burst(headPos, 2, stunParticleColor, 0.06f, 0.3f, 0.12f);
        }

        if (stunTimer <= 0f) EndAbility();
    }

    private void StartDecelerate()
    {
        state = State.Decelerating;
        decelTimer = decelDuration;
    }

    private void UpdateDecelerating()
    {
        decelTimer -= Time.deltaTime;
        float t = decelDuration > 0f ? 1f - Mathf.Clamp01(decelTimer / decelDuration) : 1f;

        float speed = Mathf.Lerp(chargeSpeed, 0f, t) * goblinAI.ExternalSlowFactor;
        Vector2 nextPos = (Vector2)transform.position + chargeDirection * speed * Time.deltaTime;

        // Chequeo de seguridad — si por mala suerte la frenada lo llevara
        // contra una pared, se queda quieto ahí sin más (sin aturdirse: acá
        // nunca hubo un choque de verdad, solo frenó).
        if (IsBodyClear(nextPos))
        {
            transform.position = new Vector3(nextPos.x, nextPos.y, transform.position.z);
        }
        if (rb != null) rb.velocity = Vector2.zero;

        if (decelTimer <= 0f) EndAbility();
    }

    private void EndAbility()
    {
        // ANTES de devolverle el movimiento a la IA. Un jefe que vuelve a su IA
        // normal con el cuerpo adentro de una pared no se destraba solo: el
        // pathfinding le marca un camino correcto y la fisica lo tiene agarrado.
        // Y como el jefe NO lleva el vigilante de atascos que llevan los goblins
        // de oleada (`EnemyStuckWatchdog`, lo agrega WaveManager y el jefe no
        // nace por ahi — ver SpawnPointObjective.SpawnLastStandDefender), no hay
        // nadie mas que venga a sacarlo: se queda ahi hasta que el jugador lo
        // mate, que es el reporte original.
        //
        // Tambien cubre las salidas que no son un choque: el corte por hielo de
        // `Update` y la frenada gradual pasan por aca igual.
        RecoverFromOverlap();

        SetTint(cachedBaseColor);
        goblinAI.SetMovementSuppressed(false);
        state = State.Idle;
        cooldownTimer = chargeCooldown / Mathf.Max(0.05f, goblinAI.ExternalSlowFactor);
    }

    private void SetTint(Color color)
    {
        if (hitFeedback != null) hitFeedback.SetBaseColor(color);
        else spriteRenderer.color = color;
    }
}
