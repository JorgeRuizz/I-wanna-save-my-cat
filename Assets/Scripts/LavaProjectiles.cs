using System.Collections;
using UnityEngine;

/// <summary>
/// Lo que escupen los pozos de lava (ver `LavaPit`): la bola de fuego de
/// todos los días y el meteorito de las erupciones.
///
/// QUÉ TIENEN EN COMÚN Y POR QUÉ IGUAL SON DOS COSAS DISTINTAS. Los dos
/// vuelan y los dos revientan contra el piso, pero la diferencia no es de
/// números, es de QUIÉN DECIDE DÓNDE CAEN:
///
/// - La BOLA DE FUEGO sale disparada del pozo y su destino es una
///   consecuencia: vuela en arco, y si en el camino se lleva por delante un
///   muro, rebota, pierde fuerza y termina cayendo en cualquier lado. Por eso
///   necesita simulación de verdad (altura, gravedad, choques). Lo que cuenta
///   es que salió de ESE pozo y voló hasta acá.
/// - El METEORITO cae DE ARRIBA. No viene del pozo por el aire, viene del
///   techo, así que no hay nada contra qué chocar en el camino: se elige a
///   dedo un recuadro de piso y se avisa con un anillo antes de que llegue.
///   Simularle choques no agregaría nada y encima rompería la lectura, porque
///   un meteorito que rebota contra una pared no se entiende.
///
/// A QUÉ LE PEGA LA LAVA. Al jugador, a los goblins, a las JAULAS de los
/// gatitos y a las CAJAS ROMPIBLES. A nada más. Es la decisión de balance
/// importante de todo el archivo, y el criterio es que un pozo de lava es un
/// peligro PERMANENTE, no un ataque que pasa y se va como los de las Grietas:
/// todo lo que tenga vida y se quede quieto al lado de un pozo se rompería
/// solo, sin que el jugador hiciera nada.
///
/// Por eso siguen afuera las Grietas (sería regalar la ronda), las barricadas y
/// los COFRES, que se compran.
///
/// EL CENTRO DE ENERGÍA SÍ ENTRA, a pedido, y cambia bastante cómo se juega
/// alrededor de un pozo. El reparo era que "el jugador lo perdería sin poder
/// hacer nada", y no se cumple: el Centro se puede MOVER (se empuja con la
/// daga), así que dejarlo al lado de un pozo de lava pasa a ser una decisión del
/// jugador y no una condena. Lo que esto agrega es exactamente eso — un lugar
/// donde el Centro no se puede dejar.
///
/// LAS CAJAS ROMPIBLES SÍ ENTRAN, a pedido del usuario, y vale la pena anotar
/// qué se eligió acá porque el comentario viejo decía lo contrario. El reparo
/// era que "el botín pasaría a depender de dónde cayó el mapa": una caja que
/// nació al lado de un pozo se abre sola y el jugador se ahorra las flechas.
/// Eso sigue siendo cierto. Lo que cambia es cómo se lee: una caja reventada
/// por un meteorito no es botín regalado, es botín tirado en el piso al lado de
/// un pozo de lava, que es el peor lugar del mapa para ir a juntar monedas. El
/// premio viene con la cuenta.
///
/// Las estanterías quedaron afuera por ahora solo porque lo pedido fueron las
/// cajas; si se quieren adentro es sumar `Bookshelf` a la lista blanca.
///
/// LAS JAULAS SON EL CASO INTERESANTE, y está resuelto en dos mitades que hay
/// que leer juntas:
///
/// - NADA CAE ENCIMA DE UNA JAULA. Las bolas de fuego rebotan en ella como en
///   una pared, y los meteoritos nunca eligen caer ahí (ver
///   `TrappedCat.BlocksProjectileAt`). O sea que la lava no puede abrir una
///   jaula de un golpe directo.
/// - PERO EL DAÑO DE ÁREA SÍ LA ALCANZA. El radio de daño de un impacto es más
///   grande que el cuerpo del proyectil, así que algo que revienta CERCA de la
///   jaula la castiga igual.
///
/// Entre las dos, la jaula se desgasta cuando el jugador pelea alrededor de un
/// pozo, pero nunca se abre sola a fuerza de impactos directos. Era inmune, y
/// eso estaba mal; abrirse gratis también lo estaría.
///
/// A los goblins les pega igual que al jugador: la lava no está de parte de
/// nadie, y verla achicharrar a un goblin es justamente lo que enseña al
/// jugador que a él también lo va a achicharrar.
/// </summary>
public static class LavaFx
{
    public const int ProjectileSortingOrder = 15;
    public const int WarningSortingOrder = 4;
    public const int ShadowSortingOrder = 3;

    private static Sprite shadowSprite;

    /// <summary>Un disco negro translúcido de 1 unidad, para la sombra de lo
    /// que está en el aire. La sombra no es adorno: es lo ÚNICO que dice a qué
    /// altura va la bola y, por lo tanto, dónde va a caer. Sin ella, una bola
    /// de fuego subiendo y una alejándose se ven igual.</summary>
    public static Sprite Shadow
    {
        get
        {
            if (shadowSprite != null) return shadowSprite;

            const int size = 16;
            Texture2D tex = new Texture2D(size, size);
            tex.filterMode = FilterMode.Point;

            float radius = size * 0.5f;
            Vector2 center = new Vector2(radius - 0.5f, radius - 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool inside = Vector2.Distance(new Vector2(x, y), center) <= radius - 0.5f;
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }

            tex.Apply();
            shadowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);

            return shadowSprite;
        }
    }

    /// <summary>Reparte daño en un radio a todo lo que pueda recibirlo, menos
    /// las cajas y los cofres (ver el comentario de la clase). Con
    /// `knockbackForce` en 0 no empuja a nadie, que es el caso de las bolas de
    /// fuego: empujar es privilegio del meteorito.</summary>
    public static void Damage(Vector2 point, float radius, int minDamage, int maxDamage,
        string source, float knockbackForce, float knockbackDuration)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(point, radius);

        foreach (Collider2D hit in hits)
        {
            if (hit.isTrigger) continue;

            // Lista blanca y no lista negra, a propósito. Enumerar lo que la
            // lava NO puede romper obliga a acordarse de venir a agregar acá
            // cada cosa rompible nueva que se invente, y lo que pasa cuando
            // alguien se olvida es un objeto destruyéndose solo sin que nadie
            // entienda por qué. Enumerando lo que SÍ, lo peor que puede pasar
            // al olvidarse es que a un enemigo nuevo la lava no lo toque.
            //
            // La jaula del gatito entra por el collider del `TrappedCat`, que
            // solo existe mientras está cerrada: el gato ya libre no tiene con
            // qué ser golpeado, así que no hace falta preguntarlo acá.
            //
            // Las cajas se preguntan por `BreakableCrate` y NO por su clase
            // base: de `BreakableLootObjectBase` también heredan las Grietas y
            // las estanterías, así que poner la base acá le abriría la puerta a
            // la lava para romper Grietas — o sea regalar la ronda.
            bool damageable = hit.CompareTag("Player")
                || hit.CompareTag("EnergyCenter")
                || hit.GetComponent<GoblinAI>() != null
                || hit.GetComponent<TrappedCat>() != null
                || hit.GetComponent<BreakableCrate>() != null;

            if (!damageable) continue;

            Health health = hit.GetComponent<Health>();
            if (health == null || health.CurrentHealth <= 0) continue;

            health.TakeDamage(Random.Range(minDamage, maxDamage + 1), point, source);

            if (knockbackForce <= 0f) continue;

            Vector2 direction = ((Vector2)hit.transform.position - point).normalized;
            if (direction.sqrMagnitude < 0.0001f) direction = Random.insideUnitCircle.normalized;

            IKnockbackable knockbackable = hit.GetComponent<IKnockbackable>();
            if (knockbackable != null) knockbackable.ApplyKnockback(direction * knockbackForce, knockbackDuration);
        }
    }
}

/// <summary>
/// Una bola de lava saliendo despedida del pozo: sube en arco, vuela, y cae.
///
/// NO USA FÍSICA DEL MOTOR, y no es por ahorro: es que acá la "altura" no
/// existe. El juego es de arriba hacia abajo, así que lo que un `Rigidbody2D`
/// llamaría Y es la posición en el PISO, no qué tan alto está la bola. Así que
/// se llevan las dos cosas por separado — `ground` (dónde está parada sobre el
/// mapa) y `height` (cuánto se levantó) — y el sprite se dibuja en
/// `ground + height` mientras la sombra se queda en `ground`. Esa separación
/// es exactamente lo que deja que la bola pase por ENCIMA de un pozo (vuela) y
/// rebote contra un MURO (no vuela tan alto).
///
/// EL REBOTE pierde fuerza en los dos ejes a la vez, y a propósito: el golpe
/// le corta el avance (`BounceDamping`) pero también le baja el envión hacia
/// arriba (`BounceVerticalLoss`), así que después de chocar se desploma mucho
/// más cerca en vez de seguir planeando media sala. Sin lo segundo, una bola
/// rebotada se veía más peligrosa que una directa, que es justo al revés de lo
/// que tiene que contar un choque.
/// </summary>
public class LavaFireball : MonoBehaviour
{
    private const float Gravity = 24f;
    private const float BounceDamping = 0.45f;
    private const float BounceVerticalLoss = 0.55f;

    /// <summary>Después de tantos rebotes se cae y ya. Una bola encerrada en
    /// un pasillo angosto podría rebotar de pared a pared un rato largo, y eso
    /// deja de leerse como un rebote para pasar a parecer un bicho perdido.</summary>
    private const int MaxBounces = 3;

    /// <summary>Tope duro de vuelo. Es la red de seguridad por si alguna
    /// combinación rara de rebotes dejara la bola planeando sin tocar nunca el
    /// piso: nada en este juego puede quedar vivo para siempre.</summary>
    private const float MaxLifetime = 5f;

    private const float ImpactRadius = 0.5f;
    private const int MinDamage = 1;
    private const int MaxDamage = 2;

    private Vector2 ground;
    private Vector2 horizontal;
    private float height;
    private float vertical;
    private int bounces;
    private float lifetime;

    private SpriteRenderer spriteRenderer;
    private Transform shadow;
    private SpriteRenderer shadowRenderer;
    private float trailTimer;

    /// <summary>Dispara una bola desde el pozo hacia un punto. La altura del
    /// arco se saca de la DISTANCIA: un tiro corto sale casi raso y uno largo
    /// se eleva, que es como se ve algo arrojado de verdad. Con una altura
    /// fija, los tiros cortos parecían globos y los largos, rasantes.</summary>
    public static LavaFireball Launch(Vector2 origin, Vector2 target, Transform owner = null)
    {
        GameObject obj = new GameObject("BolaDeLava");

        LavaFireball ball = obj.AddComponent<LavaFireball>();
        ball.Begin(origin, target);
        if (owner != null) obj.transform.SetParent(owner, true);

        return ball;
    }

    private void Begin(Vector2 origin, Vector2 target)
    {
        ground = origin;

        float distance = Vector2.Distance(origin, target);
        float apex = Mathf.Lerp(1f, 3f, Mathf.Clamp01(distance / 7f));

        // Tiro vertical de toda la vida: desde qué velocidad hay que salir
        // para llegar justo a esa altura, y cuánto dura el viaje de ida y
        // vuelta. Con ese tiempo, la velocidad horizontal sale sola.
        vertical = Mathf.Sqrt(2f * Gravity * apex);
        float flightTime = 2f * vertical / Gravity;

        horizontal = (target - origin) / Mathf.Max(0.05f, flightTime);

        spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = StormSpriteFactory.Fireball;
        spriteRenderer.sortingOrder = LavaFx.ProjectileSortingOrder;

        GameObject shadowObj = new GameObject("Sombra");
        shadow = shadowObj.transform;

        shadowRenderer = shadowObj.AddComponent<SpriteRenderer>();
        shadowRenderer.sprite = LavaFx.Shadow;
        shadowRenderer.sortingOrder = LavaFx.ShadowSortingOrder;

        UpdateTransforms();
    }

    private void Update()
    {
        lifetime += Time.deltaTime;

        vertical -= Gravity * Time.deltaTime;
        height += vertical * Time.deltaTime;

        Step();
        UpdateTransforms();

        transform.Rotate(0f, 0f, 420f * Time.deltaTime);

        trailTimer -= Time.deltaTime;
        if (trailTimer <= 0f)
        {
            trailTimer = 0.045f;
            ArrowFx.Burst(transform.position, 1, new Color(1f, 0.55f, 0.1f), 0.11f, 0.25f, 0.06f);
        }

        if (height <= 0f && vertical < 0f) Land();
        else if (lifetime >= MaxLifetime) Land();
    }

    /// <summary>Avanza sobre el piso, rebotando contra lo sólido. Los dos ejes
    /// se prueban por separado para saber contra QUÉ pared chocó: así una bola
    /// que roza un muro de costado sigue de largo pegada a él en vez de
    /// devolverse por donde vino.</summary>
    private void Step()
    {
        Vector2 next = ground + horizontal * Time.deltaTime;

        // Una jaula frena la bola igual que un muro. No es un detalle de
        // física: es lo que impide que la lava abra jaulas sola a fuerza de
        // impactos directos (ver el comentario de `LavaFx`).
        if (!LavaTerrain.IsBlocked(next) && !TrappedCat.BlocksProjectileAt(next))
        {
            ground = next;
            return;
        }

        if (bounces >= MaxBounces)
        {
            // Sin rebotes de sobra: se queda donde está y se desploma.
            horizontal = Vector2.zero;
            if (vertical > 0f) vertical = 0f;
            return;
        }

        bounces++;

        Vector2 alongX = new Vector2(next.x, ground.y);
        Vector2 alongY = new Vector2(ground.x, next.y);

        bool blockedX = LavaTerrain.IsBlocked(alongX) || TrappedCat.BlocksProjectileAt(alongX);
        bool blockedY = LavaTerrain.IsBlocked(alongY) || TrappedCat.BlocksProjectileAt(alongY);

        if (blockedX) horizontal.x = -horizontal.x;
        if (blockedY) horizontal.y = -horizontal.y;

        // Ninguno de los dos ejes solo da contra algo, pero los dos juntos sí:
        // la bola entró justo por la diagonal de una esquina. Se vuelve por
        // donde vino, que es lo único que tiene sentido ahí.
        if (!blockedX && !blockedY) horizontal = -horizontal;

        horizontal *= BounceDamping;
        vertical *= BounceVerticalLoss;

        ArrowFx.Burst(transform.position, 5, new Color(1f, 0.45f, 0.08f), 0.13f, 0.3f, 0.3f);
    }

    private void UpdateTransforms()
    {
        transform.position = new Vector3(ground.x, ground.y + Mathf.Max(0f, height), 0f);

        if (shadow == null) return;

        shadow.position = new Vector3(ground.x, ground.y, 0f);

        // La sombra se achica y se aclara con la altura: es la lectura de "va
        // alto" sin tener que dibujar nada en perspectiva.
        float lift = Mathf.Clamp01(Mathf.Max(0f, height) / 3f);
        float size = Mathf.Lerp(0.42f, 0.2f, lift);

        shadow.localScale = new Vector3(size, size * 0.5f, 1f);
        shadowRenderer.color = new Color(0f, 0f, 0f, Mathf.Lerp(0.45f, 0.15f, lift));
    }

    private void Land()
    {
        bool onFloor = LavaTerrain.IsLandable(ground);

        if (onFloor)
        {
            ArrowFx.Burst(ground, 10, new Color(1f, 0.5f, 0.07f), 0.17f, 0.35f, ImpactRadius);
            ArrowFx.Burst(ground, 5, new Color(1f, 0.85f, 0.35f), 0.11f, 0.22f, ImpactRadius * 0.6f);

            LavaFlash.Play(ground, 0.75f);
            LavaFx.Damage(ground, ImpactRadius, MinDamage, MaxDamage, "Lava", 0f, 0f);
        }
        else
        {
            // Cayó en otro pozo (o de vuelta en el suyo): se la tragó. Solo un
            // chapoteo, sin daño — ahí abajo no hay nada a lo que pegarle.
            ArrowFx.Burst(ground, 6, new Color(0.95f, 0.4f, 0.06f), 0.13f, 0.28f, 0.25f);
        }

        if (shadow != null) Destroy(shadow.gameObject);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (shadow != null) Destroy(shadow.gameObject);
    }
}

/// <summary>
/// La llamarada corta que queda donde cayó una bola: los cuatro cuadros de
/// `StormSpriteFactory.FlameFrames` una vez y se apaga. No hace daño — el daño
/// ya lo repartió el impacto. Está solo para que el golpe deje una marca que
/// el ojo alcance a ver, porque un estallido de partículas de dos décimas se
/// pierde en medio de una pelea.
/// </summary>
public class LavaFlash : MonoBehaviour
{
    private Sprite[] frames;
    private SpriteRenderer spriteRenderer;
    private float frameTime;
    private float timer;
    private int frame;

    public static void Play(Vector2 position, float scale)
    {
        GameObject obj = new GameObject("LlamaradaDeLava");
        obj.transform.position = position;
        obj.transform.localScale = new Vector3(scale, scale, 1f);

        LavaFlash flash = obj.AddComponent<LavaFlash>();
        flash.frames = StormSpriteFactory.FlameFrames;
        flash.frameTime = 0.07f;
        flash.timer = flash.frameTime;

        flash.spriteRenderer = obj.AddComponent<SpriteRenderer>();
        flash.spriteRenderer.sprite = flash.frames[0];
        flash.spriteRenderer.sortingOrder = LavaFx.ShadowSortingOrder;
    }

    private void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;

        timer = frameTime;
        frame++;

        if (frame >= frames.Length)
        {
            Destroy(gameObject);
            return;
        }

        spriteRenderer.sprite = frames[frame];
    }
}

/// <summary>
/// El meteorito de las erupciones. Cae del techo sobre un recuadro de piso
/// elegido a dedo, avisando con un anillo en el suelo antes de llegar.
///
/// Usa EL MISMO arte que los meteoritos del jugador y los de las Grietas
/// (`MeteorVisualFactory`) a propósito: el jugador ya sabe leer ese anillo
/// como "salí de acá", y enseñarle un aviso nuevo para el mismo peligro sería
/// gastar su atención dos veces. Lo que lo distingue es el color del anillo.
///
/// Es el único golpe de la lava que EMPUJA. Ese empujón no es solo daño extra:
/// cerca de un pozo, salir volando es lo que te puede terminar metiendo
/// adentro (ver `HoleFallHazard`, que mata al jugador si queda parado sobre un
/// hueco). O sea que el meteorito no te hace daño, te hace PERDER EL LUGAR, y
/// al lado de un pozo de lava eso vale mucho más.
/// </summary>
public class LavaMeteor : MonoBehaviour
{
    private const float WarningDuration = 0.7f;
    private const float FallDuration = 0.4f;
    private const float FallHeight = 9f;

    private const float ImpactRadius = 1.1f;
    private const int MinDamage = 3;
    private const int MaxDamage = 5;

    private const float KnockbackForce = 9f;
    private const float KnockbackDuration = 0.22f;

    private const float MeteorScale = 0.85f;

    public static void Drop(Vector2 landingPoint, Transform owner = null)
    {
        GameObject obj = new GameObject("MeteoritoDeLava");
        obj.transform.position = landingPoint;
        if (owner != null) obj.transform.SetParent(owner, true);

        LavaMeteor meteor = obj.AddComponent<LavaMeteor>();
        meteor.StartCoroutine(meteor.Fall(landingPoint));
    }

    private IEnumerator Fall(Vector2 landingPoint)
    {
        GameObject warning = CreateWarningRing(landingPoint);
        warning.transform.SetParent(transform, true);

        float t = 0f;
        while (t < WarningDuration)
        {
            t += Time.deltaTime;

            float frac = Mathf.Clamp01(t / WarningDuration);
            warning.transform.localScale = Vector3.one * Mathf.Lerp(ImpactRadius * 0.7f, ImpactRadius * 2f, frac);

            SpriteRenderer ringRenderer = warning.GetComponent<SpriteRenderer>();

            // Late cada vez más rápido a medida que se acerca: el ritmo es lo
            // que dice CUÁNTO FALTA, que es lo que el jugador necesita saber.
            float blink = 0.5f + 0.5f * Mathf.Sin(frac * frac * 42f);
            ringRenderer.color = new Color(1f, 0.3f, 0.05f, Mathf.Lerp(0.18f, 0.5f, blink));

            yield return null;
        }

        Destroy(warning);

        GameObject rock = CreateRock();
        rock.transform.SetParent(transform, true);

        float ft = 0f;
        while (ft < FallDuration)
        {
            ft += Time.deltaTime;
            float frac = Mathf.Clamp01(ft / FallDuration);

            rock.transform.position = landingPoint + Vector2.up * Mathf.Lerp(FallHeight, 0f, frac * frac);
            rock.transform.Rotate(0f, 0f, 520f * Time.deltaTime);

            if (Random.value < 0.6f)
            {
                ArrowFx.Burst(rock.transform.position, 1, new Color(1f, 0.5f, 0.1f), 0.12f, 0.24f, 0.05f);
            }

            yield return null;
        }

        Destroy(rock);
        Impact(landingPoint);
    }

    private void Impact(Vector2 point)
    {
        ArrowFx.Burst(point, 18, new Color(1f, 0.45f, 0.05f), 0.24f, 0.45f, ImpactRadius * 0.85f);
        ArrowFx.Burst(point, 9, new Color(1f, 0.85f, 0.35f), 0.15f, 0.28f, ImpactRadius * 0.5f);

        LavaFlash.Play(point, 1.4f);

        Camera cam = Camera.main;
        CameraFollow cameraFollow = cam != null ? cam.GetComponent<CameraFollow>() : null;
        if (cameraFollow != null) cameraFollow.Shake(0.3f);

        LavaFx.Damage(point, ImpactRadius, MinDamage, MaxDamage, "Meteorito de lava",
            KnockbackForce, KnockbackDuration);

        Destroy(gameObject);
    }

    private static GameObject CreateWarningRing(Vector2 point)
    {
        GameObject obj = new GameObject("AvisoDeMeteoritoDeLava");
        obj.transform.position = point;

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = MeteorVisualFactory.Ring;
        renderer.color = new Color(1f, 0.3f, 0.05f, 0.3f);
        renderer.sortingOrder = LavaFx.WarningSortingOrder;

        return obj;
    }

    private static GameObject CreateRock()
    {
        GameObject obj = new GameObject("RocaDeLava");
        obj.transform.localScale = Vector3.one * MeteorScale;

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = MeteorVisualFactory.Rock;
        renderer.sortingOrder = LavaFx.ProjectileSortingOrder;

        return obj;
    }
}
