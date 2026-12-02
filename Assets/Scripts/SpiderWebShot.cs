using UnityEngine;

/// <summary>
/// El ovillo de telaraña que dispara la Araña: vuela, y donde pega deja un
/// parche pegajoso.
///
/// POR QUÉ NO ES UN `EnemyProjectile`. Los proyectiles enemigos de este juego
/// hacen daño y desaparecen; éste no hace NADA de daño y lo único que importa
/// es dónde cae. Meterlo en el mismo componente obligaría a que
/// `EnemyProjectile` aprendiera un modo "sin daño, deja algo al morir" que solo
/// usaría la Araña — y de paso lo volvería desviable con la habilidad del
/// Desvío, que sería raro: devolverle la telaraña a la araña no significa nada,
/// porque la araña no se pega a su propia tela.
///
/// NO SE DESTRUYE AL TOCAR AL JUGADOR SINO QUE CAE DONDE ESTÁ: el parche se
/// planta igual. Que la tela aparezca bajo los pies del jugador es justamente
/// el acierto; perseguirlo con un efecto pegado al cuerpo sería imposible de
/// esquivar y, peor, imposible de leer.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class SpiderWebShot : MonoBehaviour
{
    private const float Lifetime = 2.2f;
    private const float SpinSpeed = 420f;

    private Rigidbody2D body;
    private float life = Lifetime;
    private bool landed;
    private GameObject owner;
    private int burnTickDamage;
    private float fireIntensity;
    private Vector2 previousPosition;

    /// <summary>Si esta tela sale a cazar una Flecha de Luz o de Vórtice.
    ///
    /// APAGADO POR DEFECTO, y eso es la mitad del asunto: una telaraña de
    /// ataque normal tiene que seguir dejando pasar las flechas del jugador
    /// como siempre (ver el comentario de `OnTriggerEnter2D`). Solo la que la
    /// Araña dispara para defenderse las agarra, y solo a las de Luz.</summary>
    private bool interceptsPlayerArrows;

    private CircleCollider2D circle;

    /// <summary>El radio normal del ovillo.</summary>
    public const float NormalRadius = 0.18f;

    /// <summary>Y el de la que sale a interceptar.
    ///
    /// MAS GRANDE QUE EL OVILLO NORMAL, PERO SIGUE SIENDO LA CHICA. Con 0.18
    /// de radio dos objetos rapidos cruzandose se pasan de largo entre un paso
    /// de fisica y el siguiente, y la habilidad no fallaria "a veces" sino
    /// casi siempre. Contra eso, 1.5 veces el ovillo alcanza — y sigue siendo
    /// 121 veces menos area que la bomba, que tiene 3.1 de radio.
    ///
    /// EL NUMERO SE MIDIO, NO SE ESTIMO (ver `Tools/sim_interceptar.py`). La
    /// cuenta del adelanto es exacta, asi que contra una flecha mas lenta que
    /// la tela la Arania acierta el 100% de las veces con cualquier radio: ahi
    /// el tamanio no cambia nada. Donde SI cambia todo es contra una flecha a
    /// toda carga, que vuela al doble que la tela y no tiene solucion de
    /// intercepcion — ahi el tiro sale a donde la flecha esta y depende de la
    /// suerte:
    ///
    ///     radio 0.22 -> la frena el 59%
    ///     radio 0.28 -> la frena el 73%
    ///     radio 0.42 -> la frena el 91%
    ///
    /// Con 0.42 cargar el arco no servia de nada —la frenaba MAS seguido que a
    /// una floja— y la habilidad volvia a ser la prohibicion que se vino a
    /// sacar. Con 0.28, cargar el tiro es la respuesta del jugador: la flecha
    /// a full se escapa una de cada cuatro veces contra una de cada siete.
    /// </summary>
    public const float InterceptRadius = 0.28f;

    /// <summary>`owner` es la Araña que la disparó: viaja con el proyectil
    /// para que la tela que deje al caer tampoco la frene a ella (ver
    /// `WebField`).</summary>
    public static SpiderWebShot Spawn(Vector2 position, Vector2 velocity, GameObject owner)
    {
        return Spawn(position, velocity, owner, 0, 0f);
    }

    /// <summary>Igual, pero la tela que deje al caer va a estar ardiendo. El
    /// fuego viaja CON el proyectil en vez de decidirse al aterrizar porque
    /// quien lo tiró puede estar muerta para entonces — y una tela de lava que
    /// sale normal porque mataste a la araña a mitad del vuelo sería un premio
    /// invisible, de los que el jugador no puede entender ni repetir.</summary>
    public static SpiderWebShot Spawn(Vector2 position, Vector2 velocity, GameObject owner,
        int burnTickDamage, float fireIntensity)
    {
        GameObject obj = new GameObject("TelaranaDisparada");
        obj.transform.position = new Vector3(position.x, position.y, 0f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = WebSpriteFactory.Ball;

        // A la altura de los proyectiles (6): tiene que verse por encima de los
        // cuerpos mientras vuela, o se pierde detrás del enemigo que la tiró.
        renderer.sortingOrder = 6;

        Rigidbody2D rb = obj.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.velocity = velocity;

        CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
        col.radius = NormalRadius;
        col.isTrigger = true;

        SpiderWebShot shot = obj.AddComponent<SpiderWebShot>();
        shot.body = rb;
        shot.circle = col;
        shot.owner = owner;
        shot.burnTickDamage = burnTickDamage;
        shot.fireIntensity = fireIntensity;
        shot.previousPosition = position;

        // Una bola de tela encendida tiene que verse encendida mientras vuela:
        // es el aviso de lo que va a quedar en el piso.
        if (fireIntensity > 0f) renderer.color = new Color(1f, 0.5f, 0.18f);

        return shot;
    }

    /// <summary>La pone a cazar Flechas de Luz: se agranda un poco y pasa a
    /// enredarse con ellas en vez de dejarlas pasar.
    ///
    /// Se prende DESPUES de crearla y no con otro `Spawn`: es el mismo
    /// proyectil de siempre con una pregunta mas, no un proyectil nuevo. Un
    /// segundo sistema de telarañas disparadas serian dos lugares donde
    /// arreglar el proximo bug de telarañas disparadas.</summary>
    public void InterceptPlayerArrows()
    {
        interceptsPlayerArrows = true;

        if (circle != null) circle.radius = InterceptRadius;

        // El dibujo acompaña al collider: una tela que agarra mas grande de lo
        // que se ve es una tela que agarra donde el jugador no vio nada.
        transform.localScale = Vector3.one * (InterceptRadius / NormalRadius);

        // Y QUE NO SE CRUCEN DE LARGO. Las dos cosas van rapido y en
        // direcciones distintas; con la deteccion discreta pueden ocupar el
        // mismo lugar entre dos pasos de fisica sin que Unity lo note nunca.
        if (body != null) body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    private void Update()
    {
        Vector2 currentPosition = transform.position;
        if (SpiderWebPlatform.TryAbsorbSmallWeb(previousPosition, currentPosition,
            interceptsPlayerArrows ? InterceptRadius : NormalRadius))
        {
            landed = true;
            if (body != null) body.velocity = Vector2.zero;
            ArrowFx.Burst(currentPosition, 8, WebSpriteFactory.Strand,
                0.08f, 0.22f, 0.22f);
            Destroy(gameObject);
            return;
        }
        previousPosition = currentPosition;

        // Gira mientras viaja: un ovillo quieto en el aire se lee como una
        // piedra, girando se lee como algo blando que fue lanzado.
        transform.Rotate(0f, 0f, SpinSpeed * Time.deltaTime);

        life -= Time.deltaTime;
        if (life <= 0f) Land();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (landed) return;

        // Los callbacks de física pueden llegar antes del siguiente Update.
        // Comprobar la absorción primero evita que un impacto simultáneo deje
        // un WebPatch sobre la red grande.
        Vector2 currentPosition = transform.position;
        if (SpiderWebPlatform.TryAbsorbSmallWeb(previousPosition, currentPosition,
            interceptsPlayerArrows ? InterceptRadius : NormalRadius))
        {
            landed = true;
            if (body != null) body.velocity = Vector2.zero;
            ArrowFx.Burst(currentPosition, 8, WebSpriteFactory.Strand,
                0.08f, 0.22f, 0.22f);
            Destroy(gameObject);
            return;
        }
        previousPosition = currentPosition;

        // No se pega con quien la tiró ni con sus hermanas: una araña que se
        // dispara a sí misma sería un chiste, y dos telarañas chocándose en el
        // aire, un estorbo.
        if (other.GetComponent<SpiderAI>() != null) return;
        if (other.GetComponent<SpiderWebShot>() != null) return;

        // Los disparos del jugador la atraviesan en vez de reventarla: que una
        // flecha perdida cancele la telaraña convertiría el ataque en algo que
        // se anula sin querer, y el jugador nunca entendería por qué a veces
        // llega y a veces no.
        Arrow arrow = other.GetComponent<Arrow>();
        if (arrow != null)
        {
            // La excepcion, y SOLO para la tela que salio a cazar: la de Luz
            // es lo unico que borra a la Araña de la partida, asi que es lo
            // unico de lo que se defiende. Cualquier otra flecha —y cualquier
            // flecha contra una tela de ataque normal— sigue pasando de largo
            // como siempre.
            if (!interceptsPlayerArrows || (arrow.Type != ArrowType.Luz && arrow.Type != ArrowType.Vortice)) return;

            // Si no la pudo atrapar (ya estaba entelada, o ya habia impactado)
            // tampoco la frena: se le pasa por al lado y sigue volando.
            if (!arrow.TrapInWeb(owner)) return;

            Land();
            return;
        }


        if (other.isTrigger && other.GetComponent<Health>() == null) return;

        Land();
    }

    private void Land()
    {
        if (landed) return;
        landed = true;

        if (body != null) body.velocity = Vector2.zero;

        // SOBRE UN HUECO NO QUEDA TELA. La telaraña es algo pegado AL PISO: si
        // el ovillo termina su vuelo sobre un pozo o pasado el borde del mapa,
        // no hay dónde pegarse. Dejarla flotando ahí ademas mentiria sobre el
        // terreno —una tela sobre el vacio parece piso— y el jugador la
        // pisaria confiado.
        //
        // Se gasta igual: el ataque se uso, simplemente no encontro suelo.
        if (!LavaTerrain.IsLandable(transform.position))
        {
            ArrowFx.Burst(transform.position, 6, new Color(0.6f, 0.25f, 0.2f), 0.1f, 0.25f, 0.18f);
            Destroy(gameObject);
            return;
        }

        WebPatch.Spawn(transform.position, false, owner, burnTickDamage, fireIntensity);
        Destroy(gameObject);
    }
}
