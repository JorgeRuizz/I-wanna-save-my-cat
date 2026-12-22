using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Proyectil genérico para enemigos con ataque a distancia (ver
/// `GoblinAI.isRangedAttacker`, pensado para el Vampiro y el Goblin de
/// Fuego) — vuelo recto SIN rebote ni homing, apunta a donde estaba el
/// objetivo justo al disparar (mismo criterio "sin perseguir" que el resto
/// de los proyectiles de este juego, ej. `BoneProjectile`/la bola del
/// Vampiro Acompañante). Se distingue de `BoneProjectile` en una sola cosa,
/// pero importante: daña al JUGADOR (o al Centro de Energía, en la Ronda de
/// Asalto — mismo blanco que el cuerpo a cuerpo de GoblinAI), no a los goblins — son direcciones
/// opuestas, por eso es una clase aparte en vez de generalizar esa.
///
/// SI EL QUE DISPARO CAMBIO DE BANDO, EL PROYECTIL TAMBIEN (ver
/// `MarkAsFiredByAlly`). Un Vampiro o un Goblin de Fuego convertido por una
/// Flecha de Luz seguia disparando proyectiles que buscaban al jugador: sus
/// tiros le pasaban por encima a los enemigos sin hacerles nada Y le pegaban a
/// quien lo habia convertido. El cuerpo a cuerpo nunca tuvo el problema porque
/// le pega a `currentTarget`, que ya sale del buscador que mira de que lado
/// esta cada uno; esto es lo mismo, para los que pelean de lejos.
///
/// Opcionalmente EXPLOSIVO (`ConfigureExplosion`, para el Goblin de Fuego —
/// mismo mecanismo que la Flecha Explosiva del jugador, `Arrow.
/// ApplyExplosion`, pero al revés: acá el que sale volando y ardiendo es el
/// JUGADOR, no los goblins) — usa `IKnockbackable` para el empujón, así
/// funciona igual sin importar qué tan lejos del centro haya caído (con
/// caída de daño/empujón según distancia, igual que la flecha), y
/// `BurningEffect` para el fuego, que ya es genérico sobre cualquier
/// `Health` (no hace falta nada nuevo para que prenda al jugador).
/// </summary>
public class EnemyProjectile : MonoBehaviour
{
    private float speed;
    private int minDamage;
    private int maxDamage;
    private float hitRadius;
    private float lifeRemaining;

    // ====================== SALIR DE ESCENA, NO APAGARSE EN EL MEDIO ======================
    //
    // Pedido (L3-03): "los craneos no deben desaparecer en medio de una room;
    // sino que deben de salir completamente de escena, una calavera me lanzo
    // craneos y se destruyeron antes de llegar a donde estaba player".
    //
    // El reloj de vida sigue estando, pero pasa a ser un TOPE: lo que de
    // verdad termina el vuelo es cruzar el borde de la camara. Es el mismo
    // reparto que usa el resto del proyecto —la regla manda, el reloj es la
    // red— y evita tener que calcular cuanta vida hace falta para la sala mas
    // grande, que es un numero que cambia con cada mapa.
    //
    // SOLO PARA QUIEN LO PIDA (`ConfigureFloating`): el hueso de la rueda se
    // apaga a proposito antes de cruzar la pantalla, y su comentario lo
    // explica. Esto no lo toca.
    private bool exitsTheView;

    /// <summary>El segundo morado, el claro, para las partículas que emanan
    /// del cuerpo. Lo pasa quien lo lanza, igual que el de la estela: el
    /// color es suyo, no de esta clase.</summary>
    private Color trailGlowColor = Color.white;

    private Camera viewCamera;

    /// <summary>Margen en viewport para considerarlo afuera. Un 10% de lado:
    /// con cero, un craneo se borraria con medio dibujo todavia a la vista.</summary>
    private const float OffscreenMargin = 0.1f;

    private bool IsOffscreen(Vector2 world)
    {
        if (viewCamera == null) viewCamera = Camera.main;
        if (viewCamera == null) return false;

        Vector3 viewport = viewCamera.WorldToViewportPoint(world);

        return viewport.x < -OffscreenMargin || viewport.x > 1f + OffscreenMargin
            || viewport.y < -OffscreenMargin || viewport.y > 1f + OffscreenMargin;
    }
    private string sourceLabel;
    private Sprite hitSprite;
    private Vector2 direction;

    /// <summary>Ver `MarkAsFiredByAlly`. Por defecto false, o sea el
    /// comportamiento de siempre: proyectil de enemigo, buscando al jugador o a
    /// un Centro.</summary>
    private bool firedByAlly;

    /// <summary>Si ya lo devolvio la habilidad del Desvio. Una sola vez por
    /// proyectil: sin esto, un tiro devuelto que vuelve a pasar por delante del
    /// jugador se desviaria de nuevo y quedaria rebotando en el aire para
    /// siempre.</summary>
    private bool deflected;

    /// <summary>Los proyectiles enemigos VIVOS, para que el Desvio pueda
    /// encontrarlos.
    ///
    /// Hace falta una lista propia y no sirve `Physics2D.OverlapCircle`: estos
    /// proyectiles NO tienen collider (ver `Launch`, que solo les pone un
    /// SpriteRenderer), asi que para la fisica no existen — son ellos los que
    /// preguntan a quien tocaron, no al reves. Y un `FindObjectsOfType` por
    /// cuadro seria un barrido de escena entero para buscar media docena de
    /// cosas.</summary>
    private static readonly List<EnemyProjectile> live = new List<EnemyProjectile>();

    private void OnEnable()
    {
        live.Add(this);
    }

    private void OnDisable()
    {
        live.Remove(this);
    }

    private bool isExplosive;
    private float explosionRadius;
    private float explosionMinDamageFraction;
    private float explosionKnockbackForce;
    private float explosionKnockbackDuration;
    private Color explosionParticleColor;
    private int fireTickDamageMin;
    private int fireTickDamageMax;
    private float fireTickInterval;
    private float fireDuration;
    private float fireSpreadRadius;
    private float fireSpreadCheckInterval;

    public void Launch(Vector2 origin, Vector2 dir, float speed, int minDamage, int maxDamage, float hitRadius,
        float maxLifetime, Sprite sprite, float scale, float spinDegreesPerSecond, Color trailColor,
        float trailChancePerFrame, string sourceLabel, Sprite hitSprite)
    {
        this.sourceLabel = sourceLabel;
        this.hitSprite = hitSprite;
        transform.position = origin;
        direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.down;
        this.speed = speed;
        this.minDamage = minDamage;
        this.maxDamage = maxDamage;
        this.hitRadius = hitRadius;
        lifeRemaining = maxLifetime;

        // LOS ATAQUES TAMBIÉN SE ESCONDEN. Un enemigo invisible que dispara
        // una flecha visible se delata solo, y además deja ver de dónde salió:
        // la flecha sería el indicador de posición que se pidió evitar.
        //
        // La excepción son los ataques hechos de luz o magia, que NO pasan por
        // esta clase — las maldiciones de las Grietas tienen su propio
        // proyectil (ver `RiftCurseProjectile`) y por eso siguen viéndose sin
        // que haya que exceptuarlas acá.
        FogCloak.Ensure(gameObject);

        SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = sprite != null ? sprite : GetFallbackBoltSprite();
        sr.sortingOrder = 6;
        transform.localScale = Vector3.one * scale;

        StartCoroutine(FlightRoutine(spinDegreesPerSecond, trailColor, trailChancePerFrame));
    }

    /// <summary>Llamado (opcional) justo después de `Launch` para que, en vez
    /// de un golpe directo, el impacto sea una explosión en área — con caída
    /// de daño por distancia, empujón hacia afuera (`IKnockbackable`, lo que
    /// haya en el objetivo — hoy `PlayerController`) y fuego (`BurningEffect`)
    /// a cualquiera que agarre, mismos números/criterio que `Arrow.
    /// ApplyExplosion`.</summary>
    public void ConfigureExplosion(float radius, float minDamageFraction, float knockbackForce, float knockbackDuration,
        Color particleColor, int fireMin, int fireMax, float fireInterval, float fireTotalDuration,
        float fireSpread, float fireSpreadCheck)
    {
        isExplosive = true;
        explosionRadius = radius;
        explosionMinDamageFraction = minDamageFraction;
        explosionKnockbackForce = knockbackForce;
        explosionKnockbackDuration = knockbackDuration;
        explosionParticleColor = particleColor;
        fireTickDamageMin = fireMin;
        fireTickDamageMax = fireMax;
        fireTickInterval = fireInterval;
        fireDuration = fireTotalDuration;
        fireSpreadRadius = fireSpread;
        fireSpreadCheckInterval = fireSpreadCheck;
    }

    // ====================== EL MODO FLOTANTE ======================
    //
    // Lo pide una calavera del Esqueleto (ver `Skeleton.SkullVolley`): avanza
    // despacio en línea general recta, oscila de lado en onda, y al meterse en
    // la piedra se vuelve translúcida y recupera su opacidad al salir.
    //
    // ES POR INSTANCIA Y NO UN CAMBIO GLOBAL, igual que `ConfigureExplosion`:
    // el hueso de la rueda, el tiro del Vampiro y la bola del Goblin de Fuego
    // siguen volando exactamente como antes. Un proyectil que no llamó a
    // `ConfigureFloating` no paga ni una cuenta de esto.
    private bool floating;
    private float floatingOrientationTime;
    private float waveAmplitude;
    private float waveFrequency;
    private float ghostAlpha = 1f;
    private Vector2 flightOrigin;
    private Vector2 flightPerpendicular;
    private float travelled;
    private float currentAlpha = 1f;
    private float floatingTrailTimer;

    /// <summary>Qué tan rápido se aclara y se oscurece al cruzar piedra.
    ///
    /// El mismo criterio y la misma velocidad que el vampiro de la Grieta
    /// (`RiftVampire.UpdateGhost`), que ya resuelve este efecto: no hay dos
    /// formas de volverse fantasma en este juego.</summary>
    private const float GhostFadeSpeed = 6f;

    /// <summary>Lo convierte en una cosa que flota: onda lateral y fantasma
    /// dentro de la piedra.
    ///
    /// `amplitude` en unidades de mundo y `frequency` en ciclos por segundo.
    /// La onda es VISUAL Y DE TRAYECTORIA: mueve el cuerpo, pero no persigue
    /// ni rebota — el rumbo general sigue siendo la línea recta con la que
    /// salió.</summary>
    /// <summary>Tope duro de lo que puede vivir de mas esperando salir de
    /// cuadro. Si la camara se queda quieta en un pasillo cerrado y el craneo
    /// nunca llega al borde, igual se va: un proyectil eterno es peor que uno
    /// que se apaga temprano.</summary>
    private const float MaxOvertimeSeconds = 6f;

    public void ConfigureFloating(float amplitude, float frequency,
        float ghostAlphaInStone, Color glowColor)
    {
        trailGlowColor = glowColor;

        // Los que flotan son los craneos del Esqueleto, y son los que tienen
        // que salirse de cuadro (ver `exitsTheView`).
        exitsTheView = true;

        floating = true;
        waveAmplitude = Mathf.Max(0f, amplitude);
        waveFrequency = Mathf.Max(0f, frequency);
        ghostAlpha = Mathf.Clamp01(ghostAlphaInStone);

        flightOrigin = transform.position;

        // La perpendicular a la dirección de salida: la onda va de lado, no
        // hacia adelante y atrás.
        flightPerpendicular = new Vector2(-direction.y, direction.x);
        floatingTrailTimer = Random.Range(0.015f, 0.12f);

        // El sprite de calavera tiene la coronilla hacia arriba en su eje
        // local +Y. Oriéntala hacia el rumbo sin girar el vector de viaje.
        // El cráneo sale erguido y se orienta al empezar el vuelo.
        transform.rotation = Quaternion.identity;
        floatingOrientationTime = 0f;
    }

    /// <summary>Da vuelta a quien le pega este proyectil: pasa a dañar enemigos
    /// y Grietas, y deja de poder tocar al jugador y a sus Centros.
    ///
    /// Lo llama el que dispara, justo despues de `Launch`, si el que dispara es
    /// un aliado convertido. Es una decision que se toma UNA VEZ al salir el
    /// tiro y no se vuelve a revisar: si el que lo disparo muere en pleno vuelo,
    /// el proyectil igual termina su viaje del lado que salio, igual que
    /// cualquier flecha del jugador.</summary>
    public void MarkAsFiredByAlly()
    {
        // Y DEJA DE ESCONDERSE EN LA NIEBLA. Las flechas del jugador nunca
        // llevan manto; una que acaba de cambiar de bando tampoco tiene por
        // qué. Si se quedara escondida, devolver un proyectil de un dagazo
        // bien puesto se sentiría como si se hubiera evaporado.
        FogCloak.Reveal(gameObject);

        firedByAlly = true;
    }

    /// <summary>A quien le puede pegar este proyectil.
    ///
    /// Las dos ramas son excluyentes a proposito: un proyectil de aliado NO
    /// puede tocar al jugador ni a un Centro ni a otro aliado, y uno de enemigo
    /// sigue sin poder tocar a ningun enemigo. Sin eso, un Goblin de Fuego
    /// convertido se mataria a si mismo con su primer tiro — el proyectil nace
    /// adentro de su propio collider.</summary>
    private bool IsValidTarget(Collider2D hit)
    {
        if (hit == null) return false;

        if (firedByAlly)
        {
            if (hit.CompareTag("Player") || hit.CompareTag("EnergyCenter")) return false;

            return Targetable.IsHostileToPlayer(hit.gameObject);
        }

        return hit.CompareTag("Player") || hit.CompareTag("EnergyCenter");
    }

    /// <summary>El proyectil enemigo mas cercano que se pueda devolver: dentro
    /// del alcance, que venga de FRENTE (dentro del cono) y que no haya sido
    /// devuelto ya.
    ///
    /// Es un buscador estatico del mismo estilo que los de `Targetable`: quien
    /// pregunta (ver `DeflectAbility`) no tiene por que saber como se guardan
    /// los proyectiles vivos.
    ///
    /// "De frente" se mide contra la direccion en la que mira el jugador, no
    /// contra la del proyectil: lo que la habilidad premia es MIRAR el peligro.
    /// Un tiro que te entra por la espalda te pega entero aunque pase a un
    /// centimetro de tu mano.</summary>
    public static EnemyProjectile FindDeflectable(Vector2 from, Vector2 facing, float reach, float minDot)
    {
        EnemyProjectile best = null;
        float bestDistance = float.MaxValue;

        Vector2 forward = facing.normalized;

        for (int i = 0; i < live.Count; i++)
        {
            EnemyProjectile candidate = live[i];
            if (candidate == null || candidate.deflected) continue;

            // Un proyectil que ya es de los nuestros no se desvia: seria
            // devolver un tiro propio.
            if (candidate.firedByAlly) continue;

            Vector2 offset = (Vector2)candidate.transform.position - from;
            float distance = offset.magnitude;

            if (distance > reach || distance < 0.0001f) continue;
            if (Vector2.Dot(offset / distance, forward) < minDot) continue;

            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = candidate;
            }
        }

        return best;
    }

    /// <summary>Lo devuelve por donde vino y lo pasa de bando.
    ///
    /// Darle vuelta la direccion ES mandarlo hacia quien lo tiro: vino en linea
    /// recta desde ahi (estos proyectiles no persiguen, ver el encabezado), asi
    /// que el camino de vuelta es el mismo al reves. No hace falta guardar quien
    /// disparo.
    ///
    /// Y `MarkAsFiredByAlly` es lo que convierte el desvio en un ataque: el tiro
    /// devuelto pasa a danar enemigos y Grietas, y deja de poder tocar al
    /// jugador ni a sus Centros.</summary>
    public void Deflect(float minLifetime)
    {
        if (deflected) return;

        deflected = true;
        direction = -direction;
        firedByAlly = true;

        // Un tiro a punto de expirar se apagaria a medio camino de vuelta, y el
        // desvio se sentiria inutil justo cuando mas cerca estuvo de pegarte.
        lifeRemaining = Mathf.Max(lifeRemaining, minLifetime);
    }

    private IEnumerator FlightRoutine(float spinDegreesPerSecond, Color trailColor, float trailChancePerFrame)
    {
        while (true)
        {
            lifeRemaining -= Time.deltaTime;

            // El que tiene que salir de cuadro se va APENAS cruza el borde,
            // sin esperar al reloj; y si el reloj se le acaba antes, aguanta
            // hasta cruzarlo. Ver `exitsTheView`.
            bool done = exitsTheView
                ? IsOffscreen(transform.position)
                : lifeRemaining <= 0f;

            if (done || lifeRemaining <= -MaxOvertimeSeconds)
            {
                Destroy(gameObject);
                yield break;
            }

            Vector2 pos;

            if (floating)
            {
                // ====================== LA RECTA Y LA ONDA, SEPARADAS ======================
                //
                // La posición se RECONSTRUYE desde el origen en vez de
                // acumularse cuadro a cuadro, y eso es lo que mantiene el
                // rumbo recto: sumando el desplazamiento de la onda a la
                // posición anterior, el error se acumula y la calavera termina
                // derivando en una curva — o sea persiguiendo algo, que es lo
                // que el pedido dice que no debe pasar.
                travelled += speed * Time.deltaTime;

                float swing = Mathf.Sin(travelled * waveFrequency * Mathf.PI * 2f)
                    * waveAmplitude;

                pos = flightOrigin + direction * travelled
                    + flightPerpendicular * swing;

                transform.position = pos;
                float waveSlope = waveAmplitude * waveFrequency * Mathf.PI * 2f
                    * Mathf.Cos(travelled * waveFrequency * Mathf.PI * 2f);
                Vector2 visualHeading = direction + flightPerpendicular * waveSlope;
                SetFloatingOrientation(visualHeading);
                TickGhost();
            }
            else
            {
                pos = (Vector2)transform.position + direction * speed * Time.deltaTime;
                transform.position = pos;
            }

            if (!floating)
                transform.Rotate(0f, 0f, spinDegreesPerSecond * Time.deltaTime);

            if (floating)
            {
                floatingTrailTimer -= Time.deltaTime;
                if (floatingTrailTimer <= 0f)
                {
                    // ====================== MAGIA QUE EMANA, NO HUMO QUE QUEDA ======================
                    //
                    // Pedido (L3-03): "les falta algún feeling de magia morada
                    // emanando de las calaveras".
                    //
                    // Lo que había era una estela: partículas DETRAS del
                    // cráneo, que cuentan por dónde pasó. Lo que falta es lo
                    // contrario — algo que salga DEL cuerpo. Así que cada
                    // emisión suelta las dos cosas:
                    //
                    //   - la estela de siempre, más seguido (el doble);
                    //   - una partícula que nace ENCIMA del cráneo y se abre
                    //     hacia afuera, que es lo que se lee como que el
                    //     cuerpo despide magia.
                    //
                    // Se reusa `ArrowFx.Trail`, que es como se dibuja cada
                    // partícula suelta del juego, y el mismo orden de dibujo
                    // (5) para que las dos queden por debajo del cráneo.
                    floatingTrailTimer = Random.Range(0.028f, 0.085f);

                    float sideOffset = Random.Range(-0.09f, 0.09f);
                    Vector2 emission = pos - direction * Random.Range(0.16f, 0.24f)
                        + flightPerpendicular * sideOffset;
                    Vector2 drift = -direction * Random.Range(0.08f, 0.28f)
                        + flightPerpendicular * Random.Range(-0.18f, 0.18f);

                    Color smoke = trailColor;
                    smoke.a = Random.Range(0.28f, 0.62f);
                    ArrowFx.Trail(emission, smoke,
                        Random.Range(0.045f, 0.09f), Random.Range(0.18f, 0.36f),
                        drift, 5);

                    // La que EMANA: nace pegada al cráneo y se va para
                    // cualquier lado, sin seguir el rumbo. Más clara y más
                    // chica que la estela, para que se lea como brillo y no
                    // como más humo.
                    Vector2 halo = pos + Random.insideUnitCircle * 0.12f;
                    Vector2 outward = Random.insideUnitCircle.normalized
                        * Random.Range(0.12f, 0.3f);

                    Color glow = trailGlowColor;
                    glow.a = Random.Range(0.45f, 0.85f);
                    ArrowFx.Trail(halo, glow,
                        Random.Range(0.03f, 0.065f), Random.Range(0.14f, 0.3f),
                        outward, 5);
                }
            }
            else if (Random.value < trailChancePerFrame)
            {
                ArrowFx.Burst(pos, 1, trailColor, 0.08f, 0.2f, 0.04f);
            }

            if (TryHitTarget(pos))
            {
                Destroy(gameObject);
                yield break;
            }

            yield return null;
        }
    }

    /// <summary>Translúcida adentro de la piedra, entera afuera.
    ///
    /// Se consulta `LavaTerrain.IsBlocked`, el mismo juez de "qué es pared"
    /// que usan las telarañas, las flechas y el vampiro: una segunda
    /// definición de pared sería una segunda forma de equivocarse.
    ///
    /// Y NO SE DESTRUYE AL TOCAR PIEDRA: esto es solo el alfa. Que la
    /// atraviese no es una excepción que haya que agregar — ningún
    /// `EnemyProjectile` choca con el escenario, nunca lo hizo. Lo que la
    /// calavera agrega es que se NOTE que está atravesando.</summary>
    private void TickGhost()
    {
        SpriteRenderer art = GetComponent<SpriteRenderer>();
        if (art == null) return;

        float target = LavaTerrain.IsBlocked(transform.position) ? ghostAlpha : 1f;

        currentAlpha = Mathf.MoveTowards(currentAlpha, target,
            GhostFadeSpeed * Time.deltaTime);

        Color c = art.color;
        if (!Mathf.Approximately(c.a, currentAlpha))
            art.color = new Color(c.r, c.g, c.b, currentAlpha);
    }

    private void SetFloatingOrientation(Vector2 heading)
    {
        if (heading.sqrMagnitude < 0.0001f) heading = direction;
        float angle = Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg - 90f;
        floatingOrientationTime += Time.deltaTime;
        transform.rotation = Quaternion.Slerp(Quaternion.identity,
            Quaternion.Euler(0f, 0f, angle), Mathf.Clamp01(floatingOrientationTime / 0.12f));
    }

    // Estático (ver el mismo criterio en GoblinAI.separationBuffer) — esto
    // corre TODOS los frames por cada proyectil enemigo en vuelo (Vampiro,
    // Goblin de Fuego, ráfaga del jefe...), así que evitar el array nuevo
    // por llamada importa en rondas con muchos enemigos a distancia.
    private static readonly Collider2D[] hitBuffer = new Collider2D[4];

    private bool TryHitTarget(Vector2 pos)
    {
        int hitCount = Physics2D.OverlapCircleNonAlloc(pos, hitRadius, hitBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            Collider2D hit = hitBuffer[i];
            if (!IsValidTarget(hit)) continue;

            Health health = hit.GetComponent<Health>();
            if (health == null || health.CurrentHealth <= 0) continue;
            // Los proyectiles del enemigo pueden aplicar explosión, fuego y
            // retroceso por separado; descartar el impacto entero durante una
            // inmunidad evita que el retroceso eluda TakeDamage.
            if (health.IsInvulnerable || RespawnImmunity.IsActiveFor(health)) return true;

            if (firedByAlly && hit.GetComponentInParent<SpawnPointObjective>() != null)
                RoundManager.NotifyAllyAttackedRift();

            if (isExplosive)
            {
                Explode(pos);
            }
            else
            {
                int damage = Random.Range(minDamage, maxDamage + 1);
                health.TakeDamage(damage, pos, sourceLabel, hitSprite);
                ArrowFx.Burst(pos, 10, Color.white, 0.12f, 0.25f, 0.15f);
            }

            return true;
        }

        return false;
    }

    /// <summary>Mismo criterio que `Arrow.ApplyExplosion`: el daño y el
    /// empujón caen con la distancia al centro (el 100% solo para quien
    /// recibió el golpe directo), y a quien sobreviva le queda prendido
    /// fuego. El empujón usa `IKnockbackable` en vez de un tipo concreto —
    /// hoy le puede tocar al Jugador o al Centro de Energía (el resto del
    /// OverlapCircle se descarta por tag), pero así no hace falta saber de
    /// antemano qué componente concreto lo implementa.</summary>
    private void Explode(Vector2 center)
    {
        ArrowFx.Burst(center, 26, explosionParticleColor, 0.24f, 0.4f, explosionRadius * 0.65f);

        Collider2D[] hits = Physics2D.OverlapCircleAll(center, explosionRadius);
        foreach (Collider2D hit in hits)
        {
            if (!IsValidTarget(hit)) continue;

            Health health = hit.GetComponent<Health>();
            if (health == null || health.CurrentHealth <= 0) continue;
            if (health.IsInvulnerable || RespawnImmunity.IsActiveFor(health)) continue;

            Vector2 away = (Vector2)hit.transform.position - center;
            float dist = away.magnitude;
            Vector2 dir = dist > 0.01f ? away / dist : Random.insideUnitCircle.normalized;
            float falloff = Mathf.Clamp01(1f - dist / explosionRadius);

            int baseDamage = Random.Range(minDamage, maxDamage + 1);
            int damage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * Mathf.Lerp(explosionMinDamageFraction, 1f, falloff)));
            health.TakeDamage(damage, center, sourceLabel, hitSprite);

            // Solo a cuerpos — mismo criterio que la Flecha de Fuego. Antes
            // esto no podia fallar porque los unicos blancos eran el jugador y
            // los Centros; ahora que un Goblin de Fuego convertido puede
            // reventarle una explosion a una GRIETA, sin este filtro el portal
            // se quedaria ardiendo con numeritos saliendo.
            if (health.CurrentHealth > 0 && StatusEffectTargets.CanReceiveBodyEffects(health))
            {
                BurningEffect burn = health.GetComponent<BurningEffect>();
                if (burn == null) burn = health.gameObject.AddComponent<BurningEffect>();
                burn.Setup(fireTickDamageMin, fireTickDamageMax, fireTickInterval, fireDuration, fireSpreadRadius, fireSpreadCheckInterval);
            }

            IKnockbackable knockbackable = hit.GetComponent<IKnockbackable>();
            if (knockbackable != null)
            {
                Vector2 knockback = dir * explosionKnockbackForce * Mathf.Max(0.35f, falloff);
                knockbackable.ApplyKnockback(knockback, explosionKnockbackDuration);
            }
        }
    }

    private static Sprite fallbackBoltSprite;

    /// <summary>Orbe simple con degradé (mismo truco que la bola del
    /// Vampiro Acompañante) — placeholder hasta tener arte propio.</summary>
    private static Sprite GetFallbackBoltSprite()
    {
        if (fallbackBoltSprite != null) return fallbackBoltSprite;

        const int size = 16;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float maxRadius = size / 2f - 1f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                Color c;
                if (dist > maxRadius)
                {
                    c = new Color(0f, 0f, 0f, 0f);
                }
                else
                {
                    float t = dist / maxRadius;
                    c = Color.Lerp(new Color(0.85f, 0.2f, 0.25f), new Color(0.4f, 0.05f, 0.1f), t);
                }

                tex.SetPixel(x, y, c);
            }
        }

        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();

        fallbackBoltSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return fallbackBoltSprite;
    }
}
