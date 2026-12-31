using UnityEngine;

/// <summary>
/// La Cobra ya domada: acompaña al jugador, escupe veneno a los enemigos y se
/// esconde dentro de él cuando le queda poca vida.
///
/// CÓMO SE MUEVE — REDISEÑADO: REPTA, como toda serpiente de este juego. La
/// versión anterior daba saltos relámpago con pausas largas; se veía con
/// reflejos, pero no encajaba con sus hermanas del mapa (pedido 2.8). Ahora se
/// desliza continua, a velocidad de serpiente, y lo escurridizo quedó en DOS
/// reglas que no pelean con el arrastre:
///
/// - **Nunca se para a la misma distancia.** El punto al que va se sortea en un
///   anillo ancho alrededor del jugador, así que la distancia cambia todo el
///   tiempo y no hay un "puesto" que el ojo pueda predecir.
/// - **Se aparta de los enemigos que se le acercan.** No pelea de cerca: si algo
///   entra en su burbuja, el próximo viaje sale en dirección contraria. Esto es
///   lo que la hace ver escurridiza en vez de simplemente inquieta.
///
/// POR QUÉ CASI NO SE MUERE. Al bajar del umbral se mete adentro del jugador
/// ("su refugio") y se regenera. Mientras tanto el botón de la habilidad se ve
/// cargando, igual que un cooldown. Solo muere si UN golpe le saca toda la vida
/// de una — o sea que lo único que la mata es algo que la habría matado de lleno
/// estando entera, nunca el desgaste. Es una compañera, no un recurso que se
/// administra.
/// </summary>
public class CobraCompanion : MonoBehaviour
{
    [Header("Movimiento de serpiente")]
    [Tooltip("Radio mínimo y máximo del anillo donde se para, alrededor del jugador. Ancho a propósito: pararse siempre a la misma distancia es lo que la haría ver como un objeto atado.")]
    [SerializeField] private Vector2 orbitRange = new Vector2(1.1f, 3.2f);
    [Tooltip("Velocidad del arrastre. De serpiente, no de misil: tiene que verse de la misma familia que las del mapa.")]
    [SerializeField] private float slitherSpeed = 3.4f;
    [Tooltip("Cuando el jugador se aleja de más, apura el arrastre para alcanzarlo — más rápida, pero sigue reptando.")]
    [SerializeField] private float catchUpSpeed = 6f;
    [Tooltip("Respiro corto al llegar a cada punto: una serpiente que jamás se detiene parece un pez.")]
    [SerializeField] private Vector2 pauseRange = new Vector2(0.15f, 0.55f);
    [Tooltip("Si el jugador se aleja más que esto, deja de hacer rodeos y lo persigue derecho.")]
    [SerializeField] private float catchUpDistance = 6f;

    [Header("Esquivar enemigos")]
    [Tooltip("Si un enemigo entra en este radio, el próximo salto sale para el lado contrario. No pelea de cerca: escupe de lejos.")]
    [SerializeField] private float dangerRadius = 1.8f;

    [Header("Ataque")]
    [SerializeField] private float attackRange = 5.5f;
    [SerializeField] private float attackCooldown = 1.1f;
    [SerializeField] private int venomDamage = 4;
    [SerializeField] private float venomSpeed = 9f;

    [Header("Vida y refugio")]
    [SerializeField] private int baseMaxHealth = 30;
    [Tooltip("Por debajo de esta fracción de vida se mete dentro del jugador a regenerarse.")]
    [SerializeField] [Range(0.05f, 0.9f)] private float refugeThreshold = 0.3f;
    [Tooltip("Cuánto tarda en volver con la vida llena.")]
    [SerializeField] private float refugeDuration = 9f;

    [Header("Animación")]
    [SerializeField] private float frameRate = 7f;

    private Transform player;
    private Health health;
    private SpriteRenderer spriteRenderer;

    private Vector2 target;
    private float pauseTimer;
    private float attackTimer;
    private float frameTimer;
    private int frame;

    private bool inRefuge;
    private float refugeRemaining;

    /// <summary>Qué fracción lleva de la regeneración, para que el HUD pueda
    /// dibujarla como un cooldown. 1 = lista.</summary>
    public float RefugeProgress => inRefuge ? 1f - Mathf.Clamp01(refugeRemaining / Mathf.Max(0.01f, refugeDuration)) : 1f;

    public bool InRefuge => inRefuge;

    public static CobraCompanion Current { get; private set; }

    /// <summary>Convierte una serpiente enemiga en la Cobra del jugador.
    ///
    /// REUSA EL OBJETO DE LA SERPIENTE en vez de crear uno nuevo y destruirla.
    /// No es por ahorrar: es que el jugador acaba de ver a ESA serpiente recibir
    /// las notas, y hacerla desaparecer para poner otra cosa en su lugar
    /// rompería lo único que el rito tenía que contar — que es la misma, de tu
    /// lado.</summary>
    public static CobraCompanion Convert(GoblinAI snake, Transform player)
    {
        if (snake == null) return null;

        GameObject obj = snake.gameObject;
        obj.name = "Cobra";

        // La IA de enemigo se va: de acá en más se mueve con las reglas de esta
        // clase, que no se parecen en nada a las de un goblin.
        Destroy(snake);

        IEnemyAnimator animator = obj.GetComponent<IEnemyAnimator>();
        if (animator is MonoBehaviour animatorBehaviour) Destroy(animatorBehaviour);

        // ====================== EL CUERPO FISICO DEJA DE EMPUJAR ======================
        //
        // Reporte: "cuando convierto a serpiente y la vuelvo mi aliada, se
        // queda la pura cabeza disparando pero atorada sin cuerpo sin poder
        // moverse en una pared".
        //
        // El prefab de la serpiente trae un `Rigidbody2D` DINAMICO con collider
        // solido (`m_BodyType: 0`, `m_IsTrigger: 0`), y eso era correcto
        // mientras la movia `GoblinAI`, que empuja con fisica y pregunta por
        // donde se puede pasar. La Cobra no: se mueve escribiendo
        // `transform.position` cada cuadro (ver `UpdateMovement`) y no consulta
        // paredes.
        //
        // Esas dos cosas juntas son el bug. Escribir el transform de un cuerpo
        // dinamico lo TELEPORTA adentro de la pared, y el solver de fisica lo
        // empuja para sacarlo — cada cuadro, en direcciones opuestas. La Cobra
        // queda temblando contra el muro sin avanzar, y como su animacion sale
        // de cuanto se movio (`lastStep`), tambien se congela en el primer
        // cuadro: la "pura cabeza" del reporte es la serpiente con la animacion
        // detenida.
        //
        // KINEMATICO, NO SIN COLLIDER. Asi el transform manda y ninguna pared
        // puede trabarla, pero el collider sigue solido y la Cobra se sigue
        // pudiendo dañar, que es parte de lo que la hace una compañera y no un
        // aura (ver `Awake`). Y si la conversion la agarro dentro de una pared,
        // sale caminando sola en vez de quedarse ahi para siempre.
        Rigidbody2D body = obj.GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.velocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
        }

        CobraCompanion cobra = obj.AddComponent<CobraCompanion>();
        cobra.player = player;

        return cobra;
    }

    private void Awake()
    {
        Current = this;

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            // Los cuadros de ARRASTRE, no la pose erguida del ícono: en juego
            // es una serpiente más, del tamaño de sus hermanas (pedido 2.8).
            spriteRenderer.sprite = CobraSpriteFactory.HorizontalFrames[0];
            spriteRenderer.color = Color.white;
            spriteRenderer.sortingOrder = 5;
        }

        health = GetComponent<Health>();
        if (health != null)
        {
            health.SetMaxHealth(GetScaledMaxHealth());
            health.ReviveFull();
            health.OnDamaged.AddListener(HandleDamaged);
            health.OnDied.AddListener(HandleDied);
        }

        PaintHealthBarGreen();

        // El collider de la serpiente enemiga puede seguir ahí; que se quede es
        // lo correcto — la Cobra SÍ se puede dañar, es parte de lo que la
        // vuelve una compañera y no un aura.
        target = transform.position;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;

        if (health != null)
        {
            health.OnDamaged.RemoveListener(HandleDamaged);
            health.OnDied.RemoveListener(HandleDied);
        }
    }

    /// <summary>La vida sube con las mejoras compradas (5 niveles).</summary>
    private int GetScaledMaxHealth()
    {
        int level = Mathf.Clamp(PlayerProgress.CobraUpgradePurchases, 0, 5);
        return baseMaxHealth + level * 14;
    }

    private void PaintHealthBarGreen()
    {
        foreach (WorldHealthBar bar in GetComponentsInChildren<WorldHealthBar>(true))
        {
            SpriteRenderer renderer = bar.GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.color = new Color(0.35f, 0.9f, 0.4f);
        }
    }

    /// <summary>Lo único que la mata es un golpe que le saque TODA la vida de
    /// una. Cualquier otra cosa la manda al refugio en vez de matarla.
    ///
    /// Se decide acá, al recibir el daño, y no al morir: cuando `Health` avisa
    /// que murió ya es tarde para evitarlo, y lo que se quiere no es revivirla
    /// sino que nunca llegue a caer por desgaste.</summary>
    private void HandleDamaged(int amount, Vector2 from)
    {
        if (inRefuge || health == null) return;

        if (health.CurrentHealth <= 0) return;

        if (health.CurrentHealth <= health.MaxHealth * refugeThreshold) EnterRefuge();
    }

    /// <summary>Al morir se va del mapa.
    ///
    /// HACE FALTA PORQUE YA NO ES UN ENEMIGO. Quien destruia el objeto al morir
    /// era `GoblinAI`, y la conversion lo elimina — sin esto, la Cobra muerta se
    /// quedaria tirada para siempre, con su barra en cero y sin hacer nada.
    ///
    /// Llegar aca es raro a proposito: solo se muere si UN golpe le saca toda la
    /// vida de una (ver `HandleDamaged`, que la manda al refugio en cualquier
    /// otro caso). Asi que esto no es el final normal de una Cobra, es el final
    /// de una Cobra que se cruzo con algo que la habria matado igual estando
    /// entera.</summary>
    private void HandleDied()
    {
        ArrowFx.Burst(transform.position, 22, new Color(0.4f, 0.75f, 0.35f), 0.16f, 0.5f, 0.5f);

        Destroy(gameObject);
    }

    private void EnterRefuge()
    {
        inRefuge = true;
        refugeRemaining = refugeDuration;

        if (spriteRenderer != null) spriteRenderer.enabled = false;

        foreach (Collider2D collider in GetComponents<Collider2D>()) collider.enabled = false;
        foreach (WorldHealthBar bar in GetComponentsInChildren<WorldHealthBar>(true)) bar.gameObject.SetActive(false);

        if (player != null) transform.position = player.position;

        ArrowFx.Burst(transform.position, 18, new Color(0.5f, 0.95f, 0.45f), 0.14f, 0.4f, 0.4f);
    }

    private void LeaveRefuge()
    {
        inRefuge = false;

        if (health != null)
        {
            health.SetMaxHealth(GetScaledMaxHealth());
            health.ReviveFull();
        }

        if (spriteRenderer != null) spriteRenderer.enabled = true;

        foreach (Collider2D collider in GetComponents<Collider2D>()) collider.enabled = true;
        foreach (WorldHealthBar bar in GetComponentsInChildren<WorldHealthBar>(true)) bar.gameObject.SetActive(true);

        PaintHealthBarGreen();

        ArrowFx.Burst(transform.position, 24, new Color(0.6f, 1f, 0.5f), 0.16f, 0.45f, 0.5f);
    }

    private void Update()
    {
        if (player == null)
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found != null) player = found.transform;
            if (player == null) return;
        }

        if (inRefuge)
        {
            // Escondida: viaja pegada al jugador y solo cuenta el tiempo.
            transform.position = player.position;

            refugeRemaining -= Time.deltaTime;
            if (refugeRemaining <= 0f) LeaveRefuge();

            return;
        }

        UpdateAnimation();
        UpdateMovement();
        UpdateAttack();
    }

    /// <summary>Hacia dónde reptó en el último paso, para elegir cuadros
    /// horizontales o verticales — el mismo criterio que la serpiente enemiga
    /// (`ProceduralSpriteAnimator`): de costado con la cabeza a la izquierda y
    /// flipX para la derecha; vertical reusada para arriba y abajo.</summary>
    private Vector2 lastStep;

    private void UpdateAnimation()
    {
        if (spriteRenderer == null) return;

        frameTimer += Time.deltaTime;
        if (frameTimer < 1f / Mathf.Max(1f, frameRate)) return;

        frameTimer = 0f;

        bool horizontal = Mathf.Abs(lastStep.x) >= Mathf.Abs(lastStep.y);
        Sprite[] set = horizontal
            ? CobraSpriteFactory.HorizontalFrames
            : CobraSpriteFactory.VerticalFrames;

        frame = (frame + 1) % set.Length;
        spriteRenderer.sprite = set[frame];
        spriteRenderer.flipX = horizontal && lastStep.x > 0.001f;
    }

    private void UpdateMovement()
    {
        Vector2 position = transform.position;
        Vector2 playerPos = player.position;

        if (Vector2.Distance(position, playerPos) > catchUpDistance)
        {
            Vector2 chased = Vector2.MoveTowards(position, playerPos, catchUpSpeed * Time.deltaTime);
            lastStep = chased - position;
            transform.position = chased;
            target = transform.position;
            pauseTimer = 0f;
            return;
        }

        // Llegó: un respiro corto y a otro punto del anillo.
        if (Vector2.Distance(position, target) < 0.12f)
        {
            pauseTimer -= Time.deltaTime;

            if (pauseTimer <= 0f) PickNewTarget(playerPos);
            return;
        }

        Vector2 next = Vector2.MoveTowards(position, target, slitherSpeed * Time.deltaTime);
        lastStep = next - position;
        transform.position = next;
    }

    /// <summary>Elige el próximo punto: un lugar al azar del anillo alrededor
    /// del jugador, y si hay un enemigo encima, del lado contrario.</summary>
    private void PickNewTarget(Vector2 playerPos)
    {
        pauseTimer = Random.Range(pauseRange.x, pauseRange.y);

        float angle = Random.Range(0f, Mathf.PI * 2f);

        Transform threat = FindClosestThreat();
        if (threat != null)
        {
            // El ángulo opuesto al enemigo, con un poco de ruido para que no se
            // vea calculado.
            Vector2 away = (Vector2)transform.position - (Vector2)threat.position;
            if (away.sqrMagnitude > 0.001f)
            {
                angle = Mathf.Atan2(away.y, away.x) + Random.Range(-0.7f, 0.7f);
            }
        }

        float radius = Random.Range(orbitRange.x, orbitRange.y);

        // El eje Y se achata: el juego se ve desde arriba en perspectiva
        // aplastada, y un anillo redondo se leería como una pelota.
        target = playerPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.65f) * radius;
    }

    private Transform FindClosestThreat()
    {
        Transform closest = null;
        float closestDistance = dangerRadius;

        foreach (Collider2D hit in Physics2D.OverlapCircleAll(transform.position, dangerRadius))
        {
            GoblinAI enemy = hit.GetComponent<GoblinAI>();
            if (enemy == null || enemy.IsConvertedAlly) continue;

            float distance = Vector2.Distance(transform.position, hit.transform.position);
            if (distance >= closestDistance) continue;

            closestDistance = distance;
            closest = hit.transform;
        }

        return closest;
    }

    private void UpdateAttack()
    {
        attackTimer -= Time.deltaTime;
        if (attackTimer > 0f) return;

        Targetable victim = Targetable.FindNearestHostile(transform.position, transform);
        if (victim == null) return;

        if (Vector2.Distance(transform.position, victim.transform.position) > attackRange) return;

        attackTimer = GetScaledCooldown();

        CobraVenom.Spawn(transform.position, victim.transform.position, venomSpeed, GetScaledDamage());
    }

    private float GetScaledCooldown()
    {
        int level = Mathf.Clamp(PlayerProgress.CobraUpgradePurchases, 0, 5);
        return attackCooldown * Mathf.Lerp(1f, 0.55f, level / 5f);
    }

    private int GetScaledDamage()
    {
        int level = Mathf.Clamp(PlayerProgress.CobraUpgradePurchases, 0, 5);
        return venomDamage + level * 3;
    }
}
