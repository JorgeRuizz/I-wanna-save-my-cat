using UnityEngine;

/// <summary>
/// Un vampiro de los que escupe una Grieta: vuela derecho y no corrige nunca.
///
/// NO PERSIGUE, Y ESO ES LA MECANICA ENTERA. La direccion se fija UNA vez, al
/// nacer, apuntando a donde estaba el jugador en ese instante — y despues no se
/// vuelve a mirar al jugador para nada. Un enemigo que corrige su rumbo es un
/// enemigo del que no se puede escapar moviendose, y entonces el ataque dejaria
/// de ser esquivable: lo unico que quedaria por hacer es aguantar el golpe.
/// Aca el jugador ve de donde sale la parvada, ve hacia donde va, y sale de la
/// linea. Esa decision es el ataque.
///
/// Por eso tampoco usa `GoblinAI`: ese cerebro persigue, busca camino y esquiva
/// obstaculos, que es exactamente lo contrario de lo que esto tiene que hacer.
/// Reusar ahi habria significado pelearle a todo lo que ese componente hace
/// bien.
///
/// ====================== ATRAVIESA LAS PAREDES ======================
///
/// Nunca choca con nada del escenario, y no porque se le apague ninguna
/// colision al mundo: SU cuerpo es cinematico y SU collider es un trigger, asi
/// que no empuja ni es empujado por nada. No toca las capas de fisica, no
/// modifica tilemaps y no deja nada prendido al morir — un enemigo que
/// atraviesa paredes apagando colisiones ajenas se las dejaria apagadas a
/// alguien.
///
/// Mientras esta adentro de la piedra se vuelve translucido. Se consulta
/// `LavaTerrain.IsBlocked`, el mismo juez que ya usan las telaranias y las
/// flechas para saber que es pared: una segunda definicion de "pared" seria
/// una segunda forma de equivocarse.
///
/// ====================== DOS GOLPES ======================
///
/// Dos puntos de vida, el doble del valor anterior como el resto de enemigos.
/// Mantiene una resistencia breve sin agregar barra de vida a una parvada de
/// muchos cuerpos.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class RiftVampire : MonoBehaviour, IFreezable, IVortexSuckable
{
    // ====================== EL TRUCO DEL HIELO ======================
    //
    // Pedido: "si congelas a un bat de ataque directo de grieta, este detiene
    // su vuelo unos segundos después y volteados en posición aleatoria
    // simbolizando que cayeron al piso. Si los matas así te lotean el 100% de
    // las veces flechas; este truco será influido también por la suerte, y
    // este tipo de flechas tienen el doble de probabilidad de salir flecha
    // especial (el doble de probabilidad que tiene por ejemplo las flechas
    // especiales de cofre)".
    //
    // Antes el murciélago era inmune al hielo, y no porque alguien lo hubiera
    // decidido: no declaraba `IFreezable`. Es la tercera vez que pasa lo
    // mismo —el escarabajo con el hielo, el escarabajo con el vórtice— y la
    // respuesta es siempre la misma: declarar la interfaz.
    //
    // ====================== Y ES UN TRUCO, O SEA UN PREMIO ======================
    //
    // El 100% de botín es generoso a propósito: el precio es descubrirlo y
    // acertarle con hielo a algo que vuela en línea recta y atraviesa
    // paredes. Lo que sí se mide es la proporción de flechas ESPECIALES, que
    // es lo que podría romper la economía — ver `Tools/sim_bat_congelado.py`.

    /// <summary>Lo que sigue planeando después de congelarse, antes de caer.
    ///
    /// "Detiene su vuelo unos segundos después" — no en el acto. Un segundo:
    /// alcanza para que se lea que el hielo le ganó de a poco (iba volando y
    /// se fue apagando) y es corto como para que el jugador relacione su
    /// flechazo con la caída.</summary>
    private const float FrozenFallDelay = 1f;

    /// <summary>Cuántas flechas suelta el que muere en el piso.
    ///
    /// Menos que un cofre (2 a 4) a propósito: el truco paga por ser
    /// GARANTIZADO y por la proporción de especiales, no por cantidad. Un
    /// murciélago que diera más flechas que un cofre convertiría la parvada
    /// en la fuente principal de munición.</summary>
    private const int GroundedArrowMin = 1;
    private const int GroundedArrowMax = 2;

    /// <summary>El "doble" del pedido. Multiplica la proporción de especiales
    /// del cofre, que se lee del cofre mismo (ver
    /// `LootDropperBase.ChestSpecialArrowShare`).</summary>
    private const float GroundedSpecialMultiplier = 2f;

    private float frozenSeconds;
    private float freezeProcCooldown;
    private float glideLeft;
    private bool grounded;
    private bool groundedRotationSet;

    /// <summary>El celeste del hielo, el mismo que usa el resto del juego.</summary>
    private static readonly Color FrozenTint = new Color(0.55f, 0.82f, 1f);

    private bool Frozen => frozenSeconds > 0f;

    public void ApplyFreeze(float rampDuration, float holdDuration)
    {
        // El `ramp` del hielo no se usa acá, y es a propósito: este bicho no
        // frena de a poco, sigue su línea recta y DESPUES se cae. Esa demora
        // es `FrozenFallDelay`, que es lo que el pedido describe.
        if (!Frozen) glideLeft = FrozenFallDelay;

        frozenSeconds = Mathf.Max(frozenSeconds, holdDuration + rampDuration);
    }

    public bool CanReceiveFreezeOnHitProc()
    {
        return freezeProcCooldown <= 0f;
    }

    public void StartFreezeOnHitCooldown(float duration)
    {
        freezeProcCooldown = Mathf.Max(freezeProcCooldown, duration);
    }

    /// <summary>Si está tirado en el piso. Es lo que decide el botín.</summary>
    public bool IsGrounded => grounded;

    /// <summary>Un cuadro del hielo. Devuelve true si el murciélago no tiene
    /// que hacer nada más este cuadro.</summary>
    private bool TickFreeze()
    {
        if (freezeProcCooldown > 0f) freezeProcCooldown -= Time.deltaTime;

        if (!Frozen)
        {
            if (grounded) TakeOffAgain();
            return false;
        }

        frozenSeconds -= Time.deltaTime;

        if (sprite != null)
        {
            sprite.color = new Color(FrozenTint.r, FrozenTint.g, FrozenTint.b,
                sprite.color.a);
        }

        if (glideLeft > 0f)
        {
            glideLeft -= Time.deltaTime;
            return false;        // todavía planea
        }

        if (!grounded) FallToTheFloor();

        // Tirado no vuela, no aletea y no lastima a nadie: es un bicho en el
        // piso. Lo único que puede pasarle es que lo remates.
        return true;
    }

    private void FallToTheFloor()
    {
        grounded = true;

        if (body != null) body.velocity = Vector2.zero;

        if (!groundedRotationSet)
        {
            groundedRotationSet = true;

            // "Volteados en posición aleatoria": el ángulo se sortea UNA vez
            // y se queda. Sorteándolo cada cuadro temblaría, que es lo
            // contrario de estar tirado.
            transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        }
    }

    private void TakeOffAgain()
    {
        grounded = false;
        groundedRotationSet = false;
        transform.rotation = Quaternion.identity;

        if (sprite != null)
        {
            sprite.color = new Color(1f, 1f, 1f, sprite.color.a);
        }
    }

    /// <summary>Las flechas del que muere tirado en el piso.</summary>
    private void DropGroundedArrows()
    {
        ArrowPickup prefab = LootDropperBase.FindSharedArrowPrefab();
        if (prefab == null) return;

        int count = Random.Range(GroundedArrowMin, GroundedArrowMax + 1);

        // LA SUERTE INFLUYE, y entra por donde ya influye en todo el botín de
        // flechas del juego (`PlayerProgress.ArrowChanceBonus`). Acá no puede
        // subir la PROBABILIDAD —ya es el 100%, es lo que el pedido pide— así
        // que sube la cantidad: una flecha más con esa probabilidad.
        if (Random.value <= PlayerProgress.ArrowChanceBonus) count++;

        float specialShare = Mathf.Clamp01(
            LootDropperBase.ChestSpecialArrowShare() * GroundedSpecialMultiplier);

        for (int i = 0; i < count; i++)
        {
            ArrowPickup pickup = Instantiate(prefab, transform.position,
                Quaternion.identity);

            if (Random.value <= specialShare)
                pickup.Setup(LootDropperBase.PickSpecialArrowType());
        }
    }

    /// <summary>Lo que le saca al jugador si lo toca.
    ///
    /// SUBIO DE 1 A 3. Lo caro de una parvada sigue siendo que vienen muchos,
    /// no cada uno — pero con 1 de daño y medio segundo de espera entre golpes,
    /// atravesar la parvada entera costaba menos que un flechazo de goblin, y
    /// lo que el jugador aprendia era a caminarles por encima. Con 3, cruzarla
    /// de frente duele lo suficiente como para preferir rodearla.</summary>
    private const int ContactDamage = 3;

    /// <summary>Y cada cuanto puede volver a pegar. Sin esto, uno que atraviesa
    /// al jugador le cobraria una vez por cuadro.</summary>
    private const float ContactCooldown = 0.6f;

    private const string SourceName = "Parvada de la Grieta";
    private const int HealthPoints = 2;

    /// <summary>Cuanto se transparenta adentro de una pared. No es cero: un
    /// vampiro invisible es un vampiro que aparece de la nada del otro lado, y
    /// la gracia es justo ver por donde viene.</summary>
    private const float GhostAlpha = 0.3f;

    /// <summary>Que tan rapido se desvanece y vuelve. Rapido, pero no de golpe:
    /// el corte seco se lee como un parpadeo de error.</summary>
    private const float GhostFadeSpeed = 7f;

    /// <summary>Cuanto tiene que pasarse del borde de la pantalla antes de
    /// desaparecer. Un margen, para que no se evapore justo en el filo donde el
    /// jugador todavia lo esta mirando.</summary>
    private const float OffScreenMargin = 0.12f;

    /// <summary>Probabilidad de soltar energia. MUY baja a proposito: son
    /// muchos por parvada y varias parvadas por partida, asi que lo que en un
    /// enemigo suelto es "poco" aca se multiplica por veinte.</summary>
    private const float EnergyDropChance = 0.04f;

    /// <summary>Cada cuanto bate las alas.</summary>
    private const float FlapInterval = 0.09f;

    private Rigidbody2D body;
    private Collider2D hitbox;

    // ====================== EL VORTICE ======================
    //
    // Es la MISMA historia que el hielo, con el mismo bicho y por tercera
    // vez: el Vortice preguntaba por `GoblinAI`, el Vampiro no lo es, y
    // quedaba inmune sin que nadie lo hubiera decidido. Declarar
    // `IVortexSuckable` es la forma que el proyecto eligio de que eso no
    // pueda volver a pasar en silencio (ver el comentario de la interfaz).
    //
    // Lo destapo `Tools/sim_vortice.py` apenas volvio a correr: su regla es
    // que todo lo congelable se deje tragar, y el Vampiro era el unico que
    // no.
    private bool vortexCaught;
    private bool colliderWasTriggerBeforeVortex;
    private SpriteRenderer sprite;
    private Health health;

    private Sprite[] frames;
    private int frame;
    private float flapTimer;

    private float alpha = 1f;
    private float contactTimer;

    private Transform player;
    private Health playerHealth;

    private Camera view;

    /// <summary>Crea uno y lo manda a volar. `velocity` ya viene con la
    /// direccion Y la velocidad: este objeto no decide ninguna de las dos, solo
    /// las obedece.</summary>
    public static RiftVampire Spawn(Vector2 position, Vector2 velocity, float scale,
        SpawnPointObjective sourceRift = null)
    {
        GameObject obj = new GameObject("VampiroDeGrieta");
        obj.transform.position = new Vector3(position.x, position.y, 0f);
        obj.transform.localScale = Vector3.one * scale;

        RiftVampire vampire = obj.AddComponent<RiftVampire>();
        vampire.Build(velocity);
        RiftSpawnedEnemyTension.Attach(obj, sourceRift);

        return vampire;
    }

    private void Build(Vector2 velocity)
    {
        frames = VampireSpriteFactory.Frames;

        sprite = gameObject.AddComponent<SpriteRenderer>();
        sprite.sprite = frames != null && frames.Length > 0 ? frames[0] : null;

        // A la altura de los cuerpos: vuela por encima del piso y de los
        // muebles, por debajo de la interfaz.
        sprite.sortingOrder = 4;

        // MIRA HACIA DONDE VUELA. El dibujo del vampiro esta hecho de frente,
        // asi que alcanza con darlo vuelta en horizontal.
        if (velocity.x < 0f) sprite.flipX = true;

        body = GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;

        // CINEMATICO: lo mueve su velocidad y nada mas. Nada lo empuja, no
        // empuja a nadie, y ninguna pared lo frena — que es justo lo que se
        // pidio, conseguido sin tocarle las colisiones a nadie.
        body.bodyType = RigidbodyType2D.Kinematic;
        body.velocity = velocity;

        CircleCollider2D col = gameObject.AddComponent<CircleCollider2D>();
        col.radius = 0.22f;
        hitbox = col;

        // TRIGGER, por lo mismo: existe para que le PEGUEN —una flecha busca
        // algo con `Health`, ver `Arrow.OnTriggerEnter2D`— no para chocar.
        col.isTrigger = true;

        health = gameObject.AddComponent<Health>();
        health.SetMaxHealth(HealthPoints);
        health.OnDied.AddListener(Die);

        // NO SE REGISTRA EN `Targetable`, Y ES A PROPOSITO. Para morir no le
        // hace falta: todo lo que le pega al jugador busca `Health` sobre los
        // colliders que toca —la flecha (`Arrow.OnTriggerEnter2D`), la daga
        // (`PlayerMelee`), las habilidades de area (`IceBlizzardAbility`)— y
        // con un punto de vida cualquiera de esos lo mata de un golpe.
        //
        // Lo que SI traeria registrarse son problemas ajenos: `Targetable` es
        // la lista de la que salen los objetivos de TODO el juego, incluidos
        // los de los otros enemigos. Veinte vampiros cruzando una sala
        // apareceria en las busquedas de cosas que no tienen nada que ver con
        // este ataque, que es justo lo que se pidio evitar.

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerHealth = playerObj.GetComponent<Health>();
        }

        view = Camera.main;
    }

    private void Update()
    {
        // Congelado y caído no hace NADA: ni aletea, ni lastima, ni se
        // destruye por salir de pantalla — está tirado esperando el remate.
        if (TickFreeze()) return;

        Flap();
        UpdateGhost();
        CheckPlayer();
        CheckEnergyCenter();
        CheckOffScreen();
    }

    private void Flap()
    {
        if (frames == null || frames.Length == 0 || sprite == null) return;

        flapTimer -= Time.deltaTime;
        if (flapTimer > 0f) return;

        flapTimer = FlapInterval;
        frame = (frame + 1) % frames.Length;
        sprite.sprite = frames[frame];
    }

    /// <summary>Translucido adentro de la piedra, entero afuera.</summary>
    private void UpdateGhost()
    {
        if (sprite == null) return;

        float target = LavaTerrain.IsBlocked(transform.position) ? GhostAlpha : 1f;

        alpha = Mathf.MoveTowards(alpha, target, GhostFadeSpeed * Time.deltaTime);

        Color c = sprite.color;
        if (!Mathf.Approximately(c.a, alpha)) sprite.color = new Color(c.r, c.g, c.b, alpha);
    }

    /// <summary>Lastima lo que toque, con su espera. Se mide por barrido y
    /// no por trigger, igual que `RiftBolt.CheckPlayer`: el collider de este
    /// bicho existe para recibir, no para chocar.
    ///
    /// ANTES MIRABA SOLO AL JUGADOR, y por eso la parvada atravesaba un
    /// goblin sin despeinarlo. Vuela en línea recta y lastima lo que haya en
    /// esa línea; las excepciones están en `RiftSwarmContact`.</summary>
    private void CheckPlayer()
    {
        if (contactTimer > 0f) contactTimer -= Time.deltaTime;

        if (contactTimer > 0f) return;

        float reach = 0.3f * transform.localScale.x;

        int hits = RiftSwarmContact.HitEverything(transform.position, reach,
            ContactDamage, SourceName, sprite != null ? sprite.sprite : null,
            GetComponent<Health>());

        if (hits > 0) contactTimer = ContactCooldown;
    }

    /// <summary>Cuanto empuja al Centro cada vampiro que lo alcanza, en
    /// unidades de recorrido.
    ///
    /// ====================== ANTES NO LO EMPUJABAN, SOLO LO ROZABAN ======================
    ///
    /// Y por eso "lo movian muy poquito": no habia ningun empujon. Lo unico
    /// que pasaba era que el collider del vampiro chocaba contra el del
    /// Centro, y el Centro no se mueve por fisica — se mueve por su posicion
    /// de reposo (ver `EnergyCenterEffects.ApplyKnockback`). Un choque le
    /// corria el cuerpo un pelo y la posicion de reposo lo devolvia enseguida.
    ///
    /// Ahora se usa el mismo canal que la daga del jugador, los goblins y las
    /// explosiones: `IKnockbackable`, que mueve la posicion de reposo PARA
    /// SIEMPRE. El empujon es de verdad y ademas se afina con un numero.
    ///
    /// 0.85 DE UNA CELDA POR VAMPIRO. Uno solo apenas lo corre, que es lo
    /// correcto: es un bicho chico. Pero una parvada son entre 8 y 18 (ver
    /// `RiftVampireFlock`), asi que atravesando al Centro en grupo lo arrastran
    /// varias celdas — y ESA es la amenaza de la parvada, que te lo saquen de
    /// sitio y te lo acerquen a un pozo mientras tu estas en otra parte.
    ///
    /// NO LE HACEN DANIO, y es a proposito: no se pidio. Lo que cambia es que
    /// ahora mueven, no que lastimen.</summary>
    private const float CenterPushDistance = 0.85f;

    /// <summary>En cuanto tiempo recorre ese empujon. Corto: un golpe de ala,
    /// no un arrastre.</summary>
    private const float CenterPushSeconds = 0.3f;

    /// <summary>Si toca un Centro de Energia, lo empuja.
    ///
    /// Se mide por distancia igual que `CheckPlayer`, y se comparte la misma
    /// espera de contacto: un vampiro que atraviesa el Centro no puede cobrar
    /// un empujon por cuadro.</summary>
    private void CheckEnergyCenter()
    {
        if (contactTimer > 0f) return;

        foreach (Collider2D hit in Physics2D.OverlapCircleAll(
            transform.position, 0.35f * transform.localScale.x))
        {
            IKnockbackable center = hit.GetComponentInParent<IKnockbackable>();
            if (center == null) continue;

            // Solo el Centro: `IKnockbackable` tambien lo implementan otras
            // cosas, y una parvada empujando goblins seria un efecto que nadie
            // pidio y que ademas los sacaria de sus carriles.
            if (!hit.CompareTag("EnergyCenter")
                && hit.GetComponentInParent<EnergyCenterEffects>() == null)
            {
                continue;
            }

            Vector2 push = (Vector2)hit.transform.position - (Vector2)transform.position;
            // Si el vampiro esta justo encima del centro, el vector de
            // separacion es cero: se empuja hacia donde volaba.
            if (push.sqrMagnitude < 0.0001f && body != null) push = body.velocity;
            if (push.sqrMagnitude < 0.0001f) continue;

            contactTimer = ContactCooldown;

            // `ApplyKnockback` espera la velocidad MEDIA del viaje: la
            // distancia sale de velocidad x duracion (ver su comentario), asi
            // que se despeja para pedir la distancia que se quiere.
            center.ApplyKnockback(
                push.normalized * (CenterPushDistance / CenterPushSeconds),
                CenterPushSeconds);

            ArrowFx.Burst(hit.transform.position, 5,
                new Color(0.62f, 0.26f, 0.72f), 0.1f, 0.3f, 0.35f);

            return;
        }
    }

    /// <summary>Se va solo al salir de cuadro.
    ///
    /// No hay tope de tiempo ademas de esto a proposito: la parvada atraviesa
    /// el escenario y se va, y cuanto tarde depende de su velocidad y de donde
    /// nacio. Un temporizador los haria desaparecer en el aire a mitad de
    /// camino en los mapas grandes.</summary>
    private void CheckOffScreen()
    {
        if (view == null)
        {
            view = Camera.main;
            if (view == null) return;
        }

        Vector3 v = view.WorldToViewportPoint(transform.position);

        if (v.x < -OffScreenMargin || v.x > 1f + OffScreenMargin
            || v.y < -OffScreenMargin || v.y > 1f + OffScreenMargin)
        {
            Destroy(gameObject);
        }
    }

    /// <summary>Se deshace sin soltar nada y sin contar como muerte.
    ///
    /// La llama `RiftVampireFlock.StopNow` cuando rompen la Grieta que lo
    /// solto. NO pasa por `Die` a proposito: `Die` suelta energia y cuenta
    /// como una baja, y esto no es una baja — es un ataque que dejo de
    /// existir porque su dueña dejo de existir. Premiar al jugador con las
    /// monedas de veinte vampiros por romper el portal seria pagarle dos veces
    /// lo mismo.</summary>
    public void Dissolve()
    {
        ArrowFx.Burst(transform.position, 3, new Color(0.62f, 0.26f, 0.72f, 0.7f),
            0.08f, 0.35f, 0.25f);

        Destroy(gameObject);
    }

    /// <summary>Al morir: un poco de polvo y, muy de vez en cuando, energia.
    ///
    /// SOLO ENERGIA. Un enemigo normal puede soltar tambien flechas (ver
    /// `GoblinAI`); estos no. Son demasiados como para que la municion salga de
    /// ahi: una parvada se convertiria en la forma barata de recargar el
    /// carcaj.</summary>
    public bool IsVortexCaught => vortexCaught;

    public void EnterVortex()
    {
        if (vortexCaught) return;

        vortexCaught = true;

        // Invulnerable mientras lo arrastra: nada puede matarlo a mitad de la
        // espiral y dejarlo chiquito y quieto para siempre.
        if (health != null) health.IsInvulnerable = true;

        if (hitbox != null)
        {
            colliderWasTriggerBeforeVortex = hitbox.isTrigger;
            hitbox.isTrigger = true;
        }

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
    /// ATRAVESANDO LA INVULNERABILIDAD, porque se la puso el propio Vortice
    /// en `EnterVortex`: sin el permiso, la muerte se descarta en silencio y
    /// el bicho queda encogido y eterno. Mismo recaudo que el escarabajo.</summary>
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

    private void Die()
    {
        ArrowFx.Burst(transform.position, 6, new Color(0.62f, 0.26f, 0.72f), 0.1f, 0.3f, 0.3f);

        // El truco del hielo: morir TIRADO paga flechas. Ver el comentario de
        // arriba.
        if (grounded) DropGroundedArrows();

        if (Random.value <= EnergyDropChance)
        {
            CoinPickup prefab = LootDropperBase.FindSharedCoinPrefab();
            if (prefab != null) Instantiate(prefab, transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }
}
