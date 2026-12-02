using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Un escarabajo de tres puntos de vida. Hostil: sigue la ruta de la
/// oleada con velocidad, balanceo y cambios de rumbo propios, y golpea una vez
/// a cada aliado que alcanza. Convertido por Flecha de Luz: rompe la ruta
/// común, busca enemigos con pathfinding y los muerde.</summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Health), typeof(CircleCollider2D))]
public class RiftScarab : MonoBehaviour, IFreezable, IVortexSuckable
{
    private const int HealthPoints = 3;
    private const int ContactDamage = 1;
    private const int AllyDamage = 1;
    private const float AllyAttackRange = 0.34f;
    private const float AllyAttackCooldown = 0.82f;
    private const float TargetRefresh = 0.28f;
    private const float PathRefresh = 0.72f;
    private const float PortalSinkSeconds = 0.19f;
    private const float SpriteScaleMin = 0.46f;
    private const float SpriteScaleMax = 0.58f;
    private const float MinimumIndividualSpeedScale = 0.72f;
    private const float MaximumIndividualSpeedScale = 1.3f;
    private const string HostileSourceName = "Escarabajo de Grieta";
    private const string AllySourceName = "Escarabajo aliado";

    // ====================== EL VORTICE ======================
    //
    // Y le paso exactamente lo mismo que con el hielo, con el mismo final:
    // la Flecha de Vortice preguntaba por `GoblinAI` para decidir que tragar,
    // asi que el escarabajo le pasaba por al lado sin que nadie lo hubiera
    // decidido. Ahora lo decide `IVortexSuckable`, que es la hermana de
    // `IFreezable`.
    private bool vortexCaught;
    private bool colliderWasTriggerBeforeVortex;

    public bool IsVortexCaught => vortexCaught;

    public void EnterVortex()
    {
        if (vortexCaught) return;

        vortexCaught = true;

        // Invulnerable mientras lo arrastra: nada puede matarlo a mitad de la
        // espiral y dejarlo chiquito y quieto para siempre. Es lo mismo que
        // hace el goblin, y por el mismo motivo.
        if (health != null) health.IsInvulnerable = true;

        if (hitbox != null)
        {
            colliderWasTriggerBeforeVortex = hitbox.isTrigger;
            hitbox.isTrigger = true;
        }

        // Que no quede nada peleandole al remolino.
        if (body != null) body.velocity = Vector2.zero;
    }

    public void MoveWhileVortexCaught(Vector2 position)
    {
        if (!vortexCaught) return;

        if (body != null) body.velocity = Vector2.zero;
        transform.position = new Vector3(position.x, position.y, transform.position.z);
    }

    public void ReleaseFromVortex()
    {
        if (!vortexCaught) return;

        vortexCaught = false;
        if (health != null) health.IsInvulnerable = false;
        if (hitbox != null) hitbox.isTrigger = colliderWasTriggerBeforeVortex;
        if (body != null) body.velocity = Vector2.zero;
    }

    /// <summary>Llego al centro del remolino.
    ///
    /// El escarabajo NO SUELTA BOTIN, asi que los dos parametros de botin no
    /// tienen nada que hacer acá — y eso esta bien: la interfaz la comparte
    /// con el goblin, que si suelta. Lo que si hay que respetar es matarlo
    /// ATRAVESANDO la invulnerabilidad, porque el propio vortice se la puso
    /// en `EnterVortex` y sin eso la muerte se descarta en silencio y el
    /// bicho queda encogido y eterno.</summary>
    public void KillWithReducedLoot(float lootChanceMultiplier, string sourceName,
        bool silent, bool violentLootBurst)
    {
        if (health == null)
        {
            Die();
            return;
        }

        health.Kill(sourceName, true);
    }

    // ====================== EL HIELO ======================
    //
    // Antes el escarabajo era inmune al hielo, pero no porque alguien lo
    // hubiera decidido: todo el hielo del juego preguntaba por `GoblinAI` y
    // él no es uno (ver `IFreezable`). Atravesaba una Ventisca entera sin
    // despeinarse.
    private float frozenSeconds;
    private float freezeProcCooldown;
    private Color unfrozenTint = Color.white;
    private bool tintSaved;

    /// <summary>El celeste del hielo, el mismo que usa el resto.</summary>
    private static readonly Color FrozenTint = new Color(0.55f, 0.82f, 1f);

    private bool Frozen => frozenSeconds > 0f;

    private readonly HashSet<Health> hitTargets = new HashSet<Health>();
    private Rigidbody2D body;
    private CircleCollider2D hitbox;
    private Health health;
    private SpriteRenderer sprite;
    private List<Vector2> route;
    private List<Vector2> allyPath;
    private Tilemap[] obstacleTilemaps;
    private Targetable target;
    private float speed;
    private float groupSpeed;
    private float laneOffset;
    private float attackTimer;
    private float targetRefreshTimer;
    private float pathRefreshTimer;
    private float animationTimer;
    private float weavePhase;
    private float weaveFrequency;
    private float weaveAmount;
    private float turnTimer;
    private float driftTimer;
    private Vector2 randomDrift;
    private int frame;
    private int routeIndex;
    private List<Vector2> insecticideDetourPath;
    private int insecticideDetourIndex;
    private int insecticideResumeRouteIndex;
    private bool insecticideDetourCanCrossPoison;
    private bool insecticideForcedTraversal;
    private int allyPathIndex;
    private bool converted;
    private bool dead;
    private bool enteringPortal;

    public bool IsHostile => !converted && !dead && isActiveAndEnabled;
    public bool IsConvertedAlly => converted && !dead && isActiveAndEnabled;

    public static RiftScarab Spawn(Vector2 position, List<Vector2> sharedRoute,
        Tilemap[] obstacleTilemaps, float moveSpeed, float laneOffset,
        SpawnPointObjective sourceRift = null)
    {
        GameObject obj = new GameObject("EscarabajoDeGrieta");
        obj.transform.position = position;
        obj.transform.localScale = Vector3.one * Random.Range(SpriteScaleMin, SpriteScaleMax);

        RiftScarab scarab = obj.AddComponent<RiftScarab>();
        scarab.Build(sharedRoute, obstacleTilemaps, moveSpeed, laneOffset);
        RiftSpawnedEnemyTension.Attach(obj, sourceRift);
        return scarab;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        hitbox = GetComponent<CircleCollider2D>();
        health = GetComponent<Health>();

        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        hitbox.radius = 0.42f;
        hitbox.isTrigger = true;

        sprite = gameObject.AddComponent<SpriteRenderer>();
        sprite.sprite = RiftScarabSpriteFactory.GetFrame(0);
        GroundDepth.Apply(sprite);

        health.SetMaxHealth(HealthPoints);
        health.OnDied.AddListener(Die);
    }

    private void Build(List<Vector2> sharedRoute, Tilemap[] maps,
        float moveSpeed, float sideOffset)
    {
        route = sharedRoute;
        obstacleTilemaps = maps;
        groupSpeed = moveSpeed;
        speed = moveSpeed * Random.Range(MinimumIndividualSpeedScale, MaximumIndividualSpeedScale);
        laneOffset = sideOffset;
        weavePhase = Random.Range(0f, Mathf.PI * 2f);
        weaveFrequency = Random.Range(1.7f, 3.4f);
        weaveAmount = Random.Range(0.28f, 0.72f);
        turnTimer = Random.Range(0.38f, 1.25f);
        driftTimer = Random.Range(0.16f, 0.55f);
        randomDrift = Random.insideUnitCircle.normalized;
        animationTimer = Random.Range(0f, 0.12f);
        routeIndex = route != null && route.Count > 1 ? 1 : 0;
        if (route != null && route.Count > 1)
        {
            Vector2 direction = route[1] - route[0];
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Euler(0f, 0f,
                    Vector2.SignedAngle(Vector2.up, direction));
        }
    }

    private void Update()
    {
        if (freezeProcCooldown > 0f) freezeProcCooldown -= Time.deltaTime;

        if (TickFreeze()) return;

        AnimateWalk();
        if (dead || enteringPortal) return;

        // EL REMOLINO ES DUEÑO DE SU POSICION. Mientras lo arrastra, el
        // escarabajo no camina ni vuela a ningun lado: la espiral es una
        // trayectoria exacta y cualquier otro movimiento la deforma. Es la
        // misma regla que corta el `Update` del goblin atrapado.
        if (vortexCaught) return;

        if (!converted)
        {
            UpdateIndividualWander();
            return;
        }

        targetRefreshTimer -= Time.deltaTime;
        pathRefreshTimer -= Time.deltaTime;
        attackTimer -= Time.deltaTime;

        if (targetRefreshTimer <= 0f)
        {
            targetRefreshTimer = TargetRefresh;
            Targetable next = Targetable.FindNearestHostile(transform.position, transform);
            if (next != target)
            {
                target = next;
                pathRefreshTimer = 0f;
            }
        }

        if (target == null || !target.isActiveAndEnabled)
        {
            target = null;
            allyPath = null;
            return;
        }

        Vector2 toTarget = (Vector2)target.transform.position - body.position;
        if (toTarget.sqrMagnitude <= AllyAttackRange * AllyAttackRange)
        {
            body.velocity = Vector2.zero;
            if (attackTimer <= 0f) BiteTarget();
            return;
        }

        if (pathRefreshTimer <= 0f)
        {
            pathRefreshTimer = PathRefresh;
            allyPath = GridPathfinder.FindPath(body.position, target.transform.position, obstacleTilemaps);
            allyPathIndex = 0;
        }
    }

    private void FixedUpdate()
    {
        if (dead || enteringPortal || Frozen) return;
        if (converted) FollowAllyPath();
        else FollowSwarmRoute();
    }

    /// <summary>Cuánto lleva sin poder dar un paso contra una esquina. Ver
    /// el bloque LA ESQUINA de `FollowSwarmRoute`.</summary>
    private float cornerStuckSeconds;

    private void FollowSwarmRoute()
    {
        if (route == null || route.Count == 0)
        {
            BeginPortalEntry();
            return;
        }

        Vector2 position = body.position;
        while (routeIndex < route.Count && (route[routeIndex] - position).sqrMagnitude < 0.16f)
            routeIndex++;

        // Intenta rodear el insecticida si hay una ruta despejada. Si el campo
        // se expande sobre un desvío ya calculado, vuelve a planear sin parar.
        if (insecticideDetourPath != null)
        {
            if (!insecticideDetourCanCrossPoison
                && insecticideDetourIndex < insecticideDetourPath.Count
                && InsecticideField.IsInCloud(insecticideDetourPath[insecticideDetourIndex]))
            {
                insecticideDetourPath = null;
                insecticideDetourIndex = 0;
            }
            else
            {
                AdvanceAlong(insecticideDetourPath, ref insecticideDetourIndex, speed, 0f);
                if (insecticideDetourIndex >= insecticideDetourPath.Count)
                {
                    routeIndex = Mathf.Max(routeIndex, insecticideResumeRouteIndex);
                    insecticideDetourPath = null;
                    insecticideDetourIndex = 0;
                    insecticideDetourCanCrossPoison = false;
                }
                return;
            }
        }

        bool routePointBlocked = routeIndex < route.Count
            && InsecticideField.IsInCloud(route[routeIndex]);
        bool lineCrossesCloud = routeIndex < route.Count
            && !routePointBlocked
            && InsecticideField.SegmentCrossesCloud(position, route[routeIndex]);
        bool routeTouchesCloud = routePointBlocked || lineCrossesCloud;
        if (insecticideForcedTraversal && !routeTouchesCloud)
            insecticideForcedTraversal = false;

        if (!insecticideForcedTraversal && routeIndex < route.Count && routeTouchesCloud)
        {
            int resume = routePointBlocked ? routeIndex + 1 : routeIndex;
            while (resume < route.Count && InsecticideField.IsInCloud(route[resume])) resume++;
            bool hasSafeRejoin = resume < route.Count;
            int rejoinIndex = hasSafeRejoin ? resume : route.Count - 1;

            List<Vector2> detour = hasSafeRejoin
                ? GridPathfinder.FindPathAvoiding(position, route[rejoinIndex],
                    obstacleTilemaps, InsecticideField.BlocksHostileScarabPath)
                : null;
            bool canCrossPoison = false;
            if (detour == null || detour.Count == 0)
            {
                // Si el veneno corta toda ruta segura, usar el camino normal
                // que ya conoce la geometría del mapa. Si tampoco queda camino
                // por un cambio de obstáculo, continuar el patrón original y
                // dejar que la recuperación de esquina lo resuelva.
                detour = GridPathfinder.FindPath(position, route[rejoinIndex], obstacleTilemaps);
                canCrossPoison = PathCrossesCloud(detour);
            }

            if (detour != null && detour.Count > 0)
            {
                insecticideDetourPath = detour;
                insecticideDetourIndex = 0;
                insecticideResumeRouteIndex = rejoinIndex;
                insecticideDetourCanCrossPoison = canCrossPoison;
                AdvanceAlong(insecticideDetourPath, ref insecticideDetourIndex, speed, 0f);
                return;
            }

            // Nunca quedarse esperando otro cálculo mientras el veneno cubre
            // la ruta. El avance normal prueba el siguiente paso y su lógica de
            // paredes/huecos; se vuelve a preferir un desvío al salir del área.
            insecticideForcedTraversal = true;
        }

        if (routeIndex >= route.Count)
        {
            BeginPortalEntry();
            return;
        }

        Vector2 targetPoint = route[routeIndex];
        Vector2 tangent = targetPoint - position;
        if (tangent.sqrMagnitude < 0.0001f) return;
        tangent.Normalize();

        Vector2 routeSide = new Vector2(-tangent.y, tangent.x);
        Vector2 offsetTarget = targetPoint + routeSide * laneOffset;
        if (LavaTerrain.IsLandable(offsetTarget)) targetPoint = offsetTarget;

        Vector2 toward = targetPoint - position;
        if (toward.sqrMagnitude < 0.0001f) return;
        toward.Normalize();

        Vector2 side = new Vector2(-toward.y, toward.x);
        Vector2 direction = toward + side * (Mathf.Sin(weavePhase) * weaveAmount)
            + randomDrift * 0.28f;
        if (direction.sqrMagnitude < 0.0001f) direction = toward;
        direction.Normalize();

        float step = speed * Time.fixedDeltaTime;
        Vector2 next = position + direction * step;
        if (!LavaTerrain.IsLandable(next))
        {
            // Como en las ratas, si la desviación cae en pared, va directo al
            // objetivo durante este paso. Si también está bloqueado, prueba el
            // otro costado antes de deslizarse.
            direction = toward;
            next = position + toward * step;
            if (!LavaTerrain.IsLandable(next))
            {
                direction = (toward - side * weaveAmount).normalized;
                next = position + direction * step;
                if (!LavaTerrain.IsLandable(next))
                {
                    // ====================== LA ESQUINA ======================
                    //
                    // Las tres direcciones caen en pared: es el rincón donde
                    // los escarabajos se quedaban clavados zigzagueando en el
                    // lugar. El arreglo es el deslizamiento clásico: probar
                    // cada EJE por separado — en una esquina interior siempre
                    // hay uno libre, y avanzar por él rodea el vértice.
                    Vector2 slideX = position + new Vector2(Mathf.Sign(toward.x), 0f) * step;
                    Vector2 slideY = position + new Vector2(0f, Mathf.Sign(toward.y)) * step;

                    if (Mathf.Abs(toward.x) > 0.001f && LavaTerrain.IsLandable(slideX))
                    {
                        direction = new Vector2(Mathf.Sign(toward.x), 0f);
                        next = slideX;
                    }
                    else if (Mathf.Abs(toward.y) > 0.001f && LavaTerrain.IsLandable(slideY))
                    {
                        direction = new Vector2(0f, Mathf.Sign(toward.y));
                        next = slideY;
                    }
                    else
                    {
                        // Ni los ejes: el punto de ruta quedó detrás de un
                        // vértice inalcanzable. Tras medio segundo sin poder
                        // dar un paso, se da ese punto por visto y se apunta
                        // al siguiente — mejor recortar una esquina de la
                        // ruta que quedarse a vivir en ella.
                        cornerStuckSeconds += Time.fixedDeltaTime;
                        if (cornerStuckSeconds > 0.5f)
                        {
                            cornerStuckSeconds = 0f;
                            routeIndex++;
                        }
                        return;
                    }
                }
            }
        }

        cornerStuckSeconds = 0f;
        body.MovePosition(next);
        transform.rotation = Quaternion.Euler(0f, 0f,
            Vector2.SignedAngle(Vector2.up, direction));
    }

    private static bool PathCrossesCloud(List<Vector2> path)
    {
        if (path == null || path.Count == 0) return false;
        for (int i = 0; i < path.Count; i++)
        {
            if (InsecticideField.IsInCloud(path[i])) return true;
            if (i > 0 && InsecticideField.SegmentCrossesCloud(path[i - 1], path[i])) return true;
        }
        return false;
    }

    private void UpdateIndividualWander()
    {
        float dt = Time.deltaTime;
        weavePhase += weaveFrequency * Mathf.PI * 2f * dt;

        turnTimer -= dt;
        if (turnTimer <= 0f)
        {
            // Cambios de rumbo asincrónicos: cada escarabajo corta su patrón
            // con otro intervalo y otra fase, sin sincronizarse con la bola.
            turnTimer = Random.Range(0.38f, 1.25f);
            weavePhase += Random.Range(1f, 5.5f);
            weaveAmount = Random.Range(0.28f, 0.72f);
        }

        driftTimer -= dt;
        if (driftTimer <= 0f)
        {
            driftTimer = Random.Range(0.16f, 0.55f);
            randomDrift = Random.insideUnitCircle.normalized;
        }
    }

    private void FollowAllyPath()
    {
        if (target == null || allyPath == null || allyPath.Count == 0)
        {
            body.velocity = Vector2.zero;
            return;
        }

        AdvanceAlong(allyPath, ref allyPathIndex, speed, 0f);
    }

    private void AdvanceAlong(List<Vector2> points, ref int index, float moveSpeed, float sideOffset)
    {
        if (index >= points.Count)
        {
            body.velocity = Vector2.zero;
            return;
        }

        float remaining = moveSpeed * Time.fixedDeltaTime;
        Vector2 position = body.position;
        int safety = 0;
        while (remaining > 0f && index < points.Count && safety++ < 8)
        {
            Vector2 targetPoint = points[index];
            if (sideOffset != 0f)
            {
                Vector2 tangent = points.Count > 1
                    ? (index + 1 < points.Count
                        ? points[index + 1] - points[index]
                        : points[index] - points[index - 1])
                    : Vector2.zero;
                if (tangent.sqrMagnitude > 0.001f)
                {
                    Vector2 side = new Vector2(-tangent.normalized.y, tangent.normalized.x);
                    Vector2 offsetPoint = targetPoint + side * sideOffset;
                    if (LavaTerrain.IsLandable(offsetPoint)) targetPoint = offsetPoint;
                }
            }

            Vector2 delta = targetPoint - position;
            float distance = delta.magnitude;
            if (distance <= Mathf.Max(remaining, 0.06f))
            {
                position = targetPoint;
                remaining -= distance;
                index++;
            }
            else
            {
                Vector2 direction = delta / Mathf.Max(distance, 0.0001f);
                position += direction * remaining;
                transform.rotation = Quaternion.Euler(0f, 0f,
                    Vector2.SignedAngle(Vector2.up, direction));
                remaining = 0f;
            }
        }

        if (!LavaTerrain.IsLandable(position))
        {
            body.velocity = Vector2.zero;
            return;
        }

        body.MovePosition(position);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null || dead || enteringPortal) return;
        // Los convertidos atacan con su búsqueda y cooldown como una rata;
        // no suman un segundo golpe accidental al entrar en el collider.
        if (converted) return;

        Health otherHealth = other.GetComponentInParent<Health>();

        // ANTES SOLO LE PEGABA AL BANDO DEL JUGADOR. Ahora lastima todo lo
        // vivo que toque, goblins incluidos: es un ataque sin objetivo, no un
        // enemigo que elige. Las excepciones viven en `RiftSwarmContact`.
        if (!RiftSwarmContact.CanHit(otherHealth, health)) return;
        if (!hitTargets.Add(otherHealth)) return;

        otherHealth.TakeDamage(ContactDamage, transform.position, HostileSourceName,
            sprite != null ? sprite.sprite : null);
    }

    private void BiteTarget()
    {
        if (target == null) return;
        Health targetHealth = target.GetComponent<Health>();
        if (targetHealth == null) return;

        attackTimer = AllyAttackCooldown;
        targetHealth.TakeDamage(AllyDamage, transform.position, AllySourceName,
            sprite != null ? sprite.sprite : null);
        ArrowFx.Burst(transform.position, 4, new Color(0.78f, 0.9f, 0.38f),
            0.08f, 0.2f, 0.22f);
    }

    // ================================================== congelado

    public void ApplyFreeze(float rampDuration, float holdDuration)
    {
        if (dead || enteringPortal) return;

        if (!tintSaved && sprite != null)
        {
            unfrozenTint = sprite.color;
            tintSaved = true;
        }

        // El tramo de frenada y el de quieto se suman: este bicho no tiene
        // inercia que bajar de a poco —se mueve por posición, no por
        // física— así que un `ramp` propio sería una animación que no se
        // apoya en nada. Lo que sí respeta es el TOTAL, que es lo que el
        // jugador mide cuando compara el hielo entre enemigos.
        frozenSeconds = Mathf.Max(frozenSeconds, rampDuration + holdDuration);

        if (sprite != null) sprite.color = FrozenTint;
        ArrowFx.Burst(transform.position, 6, FrozenTint, 0.1f, 0.3f, 0.25f);
    }

    public bool CanReceiveFreezeOnHitProc()
    {
        return !dead && !enteringPortal && freezeProcCooldown <= 0f;
    }

    public void StartFreezeOnHitCooldown(float duration)
    {
        freezeProcCooldown = duration;
    }

    /// <summary>Descuenta el hielo. Devuelve true mientras siga tieso.
    ///
    /// AL DESCONGELAR VUELVE A ENGANCHARSE A LA RUTA, y por eso no alcanza
    /// con dejar de frenarlo: mientras estuvo quieto la fila siguió
    /// caminando, así que su `routeIndex` apunta a un punto que quedó muy
    /// atrás y saldría caminando para el lado contrario. Se vuelve a
    /// enganchar en el waypoint MAS CERCANO, que es donde habría estado si
    /// hubiera podido seguir.</summary>
    private bool TickFreeze()
    {
        if (!Frozen) return false;

        frozenSeconds -= Time.deltaTime;
        if (Frozen) return true;

        if (sprite != null && tintSaved) sprite.color = unfrozenTint;
        SnapToNearestWaypoint();

        return false;
    }

    private void SnapToNearestWaypoint()
    {
        if (converted || route == null || route.Count == 0) return;

        Vector2 position = transform.position;
        int best = routeIndex;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < route.Count; i++)
        {
            float distance = (route[i] - position).sqrMagnitude;
            if (distance >= bestDistance) continue;

            bestDistance = distance;
            best = i;
        }

        // El más cercano YA ESTA PISADO: se apunta al siguiente, o se queda
        // en el último si era el final del recorrido.
        routeIndex = Mathf.Min(best + 1, route.Count - 1);
    }

    // ====================== CUANDO DEJA DE SER UN ATAQUE ======================
    //
    // Un escarabajo de la fila no es un enemigo: es un proyectil con patas.
    // No tiene barra de vida propia ni elige a quién pegarle, solo recorre.
    // Hay dos momentos en que eso cambia y pasa a ser alguien:
    //
    // - LE DA FOCO AL JUGADOR (ver `RiftScarabSwarm`): de vez en cuando unos
    //   pocos abandonan la ruta y van por él.
    // - UNA FLECHA DE LUZ LO CONVIERTE: cambia de bando.
    //
    // En los dos casos pasa a ser UNA RATA por dentro. No una imitación: se
    // clona el Prefab de Rata de verdad (`WaveManager.FindPrefabForType`),
    // con la vida y el daño que tenga una rata en esta ronda, su agilidad y
    // su cerebro. Lo único que se le cambia es de dónde saca los dibujos
    // (`ForceKind`), así que se sigue viendo escarabajo.
    //
    // Es exactamente el truco con el que ya nace la Araña —clonada del
    // Goblin Espada y revestida (`SpiderSpawner.Dress`)— y existe por el
    // mismo motivo: mantener un segundo cerebro en paralelo es como las dos
    // cosas terminan distintas sin que nadie se dé cuenta.
    public GoblinAI BecomeRat(bool ally)
    {
        if (dead || enteringPortal) return null;

        GoblinAI prefab = WaveManager.FindPrefabForType("rat");
        if (prefab == null) return null;

        // ====================== AL PISO, NO DONDE ESTABA VOLANDO ======================
        //
        // El escarabajo VUELA: puede estar perfectamente sobre una pared o
        // fuera del piso jugable cuando lo alcanza una flecha de luz. La rata
        // en la que se convierte camina, y nacia exactamente en esa posicion.
        //
        // De ahi salia el defecto reportado: escarabajos convertidos del otro
        // lado de la pared, y los enemigos tratando de alcanzarlos se
        // quedaban empujando contra el muro para siempre. No hizo falta
        // arreglar lo segundo: un aliado que siempre esta en una celda
        // pisable nunca es inalcanzable.
        Vector2 landing = GridPathfinder.FindNearestWalkable(transform.position,
            obstacleTilemaps != null && obstacleTilemaps.Length > 0
                ? obstacleTilemaps
                : GridPathfinder.SceneObstacles(),
            8);

        GoblinAI rat = Instantiate(prefab, landing, Quaternion.identity);
        if (rat == null) return null;

        ProceduralSpriteAnimator animator = rat.GetComponent<ProceduralSpriteAnimator>();
        if (animator != null) animator.ForceKind(ProceduralEnemyKind.Scarab);

        // El tamaño del escarabajo, no el de la rata: si saliera del porte de
        // una rata se leería como que apareció otro bicho, no como que ESTE
        // se plantó.
        rat.transform.localScale = transform.localScale;

        if (ally) rat.ConvertToAlly();

        ArrowFx.Burst(transform.position, 10,
            ally ? new Color(0.64f, 1f, 0.48f) : new Color(0.9f, 0.3f, 0.2f),
            0.12f, 0.35f, 0.3f);

        // El escarabajo original se va sin soltar nada: no murió, se
        // transformó.
        dead = true;
        Destroy(gameObject);

        return rat;
    }

    public void ConvertToAlly()
    {
        if (dead || converted) return;

        converted = true;
        // Al cambiar de bando abandona el rodeo de grupo y recupera la
        // velocidad pareja del pathfinding aliado.
        speed = groupSpeed * Random.Range(0.99f, 1.01f);
        route = null;
        routeIndex = 0;
        target = null;
        allyPath = null;
        allyPathIndex = 0;
        targetRefreshTimer = 0f;
        pathRefreshTimer = 0f;
        attackTimer = 0f;
        hitTargets.Clear();

        if (sprite != null) sprite.color = new Color(0.58f, 1f, 0.48f, 1f);
        Targetable.Ensure(gameObject);
        ArrowFx.Burst(transform.position, 12, new Color(0.64f, 1f, 0.48f),
            0.12f, 0.35f, 0.42f);
    }

    private void AnimateWalk()
    {
        if (sprite == null || dead || enteringPortal) return;
        animationTimer -= Time.deltaTime;
        if (animationTimer > 0f) return;
        animationTimer = Random.Range(0.07f, 0.17f);
        frame ^= 1;
        sprite.sprite = RiftScarabSpriteFactory.GetFrame(frame);
    }

    private void BeginPortalEntry()
    {
        if (enteringPortal || dead) return;
        enteringPortal = true;
        hitbox.enabled = false;
        body.velocity = Vector2.zero;
        StartCoroutine(EnterPortalRoutine());
    }

    private IEnumerator EnterPortalRoutine()
    {
        Vector3 startScale = transform.localScale;
        Color startColor = sprite != null ? sprite.color : Color.white;
        float elapsed = 0f;
        while (elapsed < PortalSinkSeconds)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / PortalSinkSeconds);
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
            if (sprite != null)
            {
                Color color = startColor;
                color.a = 1f - t;
                sprite.color = color;
            }
            yield return null;
        }

        Vector2 at = transform.position;
        ArrowFx.Burst(at, 3, new Color(0.48f, 0.2f, 0.62f), 0.08f, 0.22f, 0.2f);
        dead = true;
        Destroy(gameObject);
    }

    public void Dissolve()
    {
        if (dead || converted) return;
        dead = true;
        if (health != null) health.OnDied.RemoveListener(Die);
        ArrowFx.Burst(transform.position, 3, new Color(0.42f, 0.24f, 0.48f, 0.8f),
            0.08f, 0.2f, 0.18f);
        Destroy(gameObject);
    }

    private void Die()
    {
        if (dead) return;
        dead = true;
        ArrowFx.Burst(transform.position, 5, new Color(0.35f, 0.28f, 0.16f),
            0.08f, 0.24f, 0.24f);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (health != null) health.OnDied.RemoveListener(Die);
    }
}
