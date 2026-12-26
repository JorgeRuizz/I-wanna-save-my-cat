using UnityEngine;

/// <summary>
/// El gato guía del tutorial: acompaña al jugador flotando a su lado mientras
/// caminan por el techo.
///
/// NO ES EL GATO DEL JUGADOR. El del jugador es el rehén que hay que rescatar,
/// encerrado en el fondo de la torre; este es el gato que logró salir de ahí y
/// volvió a buscarlo — ver `RooftopTutorial.CatName`. Es negro con el borde
/// dorado (ver
/// `CatSpriteFactory.PlayerCat`): el dorado es el color que este juego usa para
/// la energía y para lo valioso, y además recorta al gato contra el piso
/// oscuro, donde un gato negro sin contorno sería una mancha.
///
/// Acompaña al jugador con un pequeño retraso amortiguado y cambia de lugar
/// de vez en cuando. Si el jugador tensa el arco, rodea al mago hasta quedar
/// del lado opuesto al disparo.
///
/// Flota de frente, con un balanceo suave, alas eléctricas y su sombra.
/// </summary>
public class TutorialCat : MonoBehaviour
{
    [Header("Puesto al lado del jugador")]
    [Tooltip("Qué tan lejos del jugador se para, y a qué altura. Es la MEDIDA de la que salen todos los lugares que ronda: ninguno queda más lejos que esto.")]
    [SerializeField] private Vector2 followOffset = new Vector2(-1.35f, 0.45f);
    [Tooltip("Cuánto se mueve sobre su propio sitio, en unidades de mundo. Chico a propósito: es un balanceo, no un paseo.")]
    [SerializeField] private float idleSway = 0.1f;
    [SerializeField] private float idleSwaySpeed = 1.3f;

    [Header("Flotación")]
    [SerializeField] private float hoverHeight = 0.18f;
    [SerializeField] private float hoverSpeed = 2.2f;

    [Header("Sombra en el piso — lo que hace que se LEA como que vuela")]
    [SerializeField] private float shadowWidth = 0.42f;
    [SerializeField] private float shadowHeight = 0.17f;
    [Tooltip("A qué altura por debajo del gato se dibuja la sombra. Es un piso entero: cuanto más lejos esté la sombra del cuerpo, más alto se lee que vuela.")]
    [SerializeField] private float shadowDrop = 1f;
    [SerializeField] private Color shadowColor = new Color(0f, 0f, 0f, 0.42f);

    private Transform player;
    private PlayerAttack playerAttack;
    private float hoverPhase;

    private const float MinReactionTime = 0.055f;
    private const float MaxReactionTime = 0.1f;
    private const float MovingSpeed = 0.35f;
    private const float StillTimeForNewReaction = 0.24f;
    private const float MaxFollowSpeed = 5.5f;
    private const float SpotHoldMin = 2.2f;
    private const float SpotHoldMax = 3.8f;

    private const float WanderTurnTime = 0.35f;
    private const float WanderTurnSpeed = 95f;
    private const float AimTurnTime = 0.14f;
    private const float AimTurnSpeed = 360f;

    // ====================== SOLO SE APARTA SI LE APUNTAN ======================
    //
    // Pedido: "cuando esta colocado ya de espaldas al player y el player
    // activa carga de bow, que no haga el movimiento tan brusco buscando
    // moverse hacia el centro de la espalda donde ya esta; si ya esta de
    // espaldas que se mantenga ahi (...) a menos que player mueva suficiente
    // la direccion de ataque como para estar cerca de su rango de nuevo. Y si
    // si esta apuntando hacia donde el gato, que si se mueva rapido pero
    // tampoco instantaneo, para que se sienta mas natural el reflejo de un
    // gato".
    //
    // ANTES SE APARTABA SIEMPRE. Al empezar la carga, el destino pasaba a ser
    // el punto exacto opuesto a la mira, estuviera el gato donde estuviera:
    // parado tranquilo a la espalda, igual se deslizaba hasta el centro de
    // esa espalda. Moverse sin motivo es lo que se leia brusco.
    //
    // ====================== LOS DOS ANGULOS SALEN DEL GATO ======================
    //
    // Se mide cuanto se aparta la mira de la direccion en la que esta el gato
    // (0 = le apunta justo; 180 = esta a la espalda).
    //
    // El gato mide 0.42 de ancho (`shadowWidth`, que es su huella) y ronda a
    // 1.35 (`followOffset.x`). Visto desde el jugador ocupa entonces
    // atan(0.21 / 1.35) = 9 grados a cada lado.
    //
    // SE APARTA cuando la linea pasaria a menos de un ancho suyo de distancia
    // —atan((0.21 + 0.42) / 1.35) = 25 grados—, que es cuando un humano ya
    // dice "le esta apuntando".
    //
    // Y DEJA DE APARTARSE con dos anchos de aire: atan((0.21 + 0.84) / 1.35)
    // = 38. Los dos numeros distintos son a proposito: con uno solo, el gato
    // se frenaria justo en el borde y cualquier temblor de la mira lo haria
    // salir y entrar sin parar.
    //
    // De paso, terminar en 38 y no en 180 es lo que convierte el esquive en
    // un paso al costado —que es lo que hace un gato— en vez de una vuelta
    // entera hasta la espalda.
    private const float DangerAngle = 25f;
    private const float SafeAngle = 38f;

    private bool dodging;

    /// <summary>Cuanto lleva la mira encima sin que el gato haya reaccionado
    /// todavia. Lo que espera es `reactionTime`, el mismo retraso con el que
    /// sigue al jugador (0.055 a 0.1 s): un gato nota y DESPUES salta, y
    /// reusarlo hace que las dos reacciones tengan el mismo pulso en vez de
    /// dos numeros que ajustar por separado.</summary>
    private float noticeTimer;

    /// <summary>Los lugares que ronda, en múltiplos de `followOffset`: a los
    /// costados, las diagonales de arriba y las de abajo. Las diagonales van con
    /// la X recortada porque a lo ancho Y a lo alto a la vez quedaría más lejos
    /// que los costados, y la idea es que todos estén igual de cerca.</summary>
    private static readonly Vector2[] Spots =
    {
        new Vector2(-1f, 1f),
        new Vector2(1f, 1f),
        new Vector2(-0.72f, 2f),
        new Vector2(0.72f, 2f),
        new Vector2(-0.72f, 0.2f),
        new Vector2(0.72f, 0.2f),
    };

    private int spot;
    private float spotRemaining;
    private Vector2 previousPlayerPosition;
    private Vector2 followCenter;
    private Vector2 followVelocity;
    private float reactionTime;
    private float stillTime;
    private float orbitAngle;
    private float angularVelocity;
    private float orbitRadius;
    private float radialVelocity;

    private Transform shadow;

    // ====================== EL GUIA SE PRESTA A LA CINEMATICA ======================
    //
    // Cuando el jugador muere en el tutorial, el gato que ya lo acompaña es el
    // que va a buscarlo (ver `RespawnCatCinematic`). Durante ese viaje el
    // cuerpo lo maneja la cinematica, no este componente: si `UpdateMovement`
    // siguiera corriendo, cada cuadro pisaria la posicion que acaba de
    // escribir la animacion y el gato se quedaria temblando al lado del
    // jugador en vez de volar.
    //
    // LA SOMBRA SIGUE CORRIENDO a proposito: es lo unico que dice a que altura
    // esta un gato que vuela, y apagarla durante el viaje —que es justo cuando
    // mas sube y baja— seria apagarla cuando mas hace falta.

    /// <summary>Si ahora mismo lo mueve la cinematica del respawn.</summary>
    internal bool UnderCinematicControl { get; private set; }

    /// <summary>La velocidad a la que este gato ya vuela cuando persigue al
    /// jugador. La cinematica la usa para que el viaje de ida dure lo que
    /// duraria si fuera el gato yendo por su cuenta — un segundo numero aca
    /// serian dos velocidades para el mismo bicho.</summary>
    internal static float FlySpeed => MaxFollowSpeed;

    internal void BeginCinematicControl()
    {
        UnderCinematicControl = true;
    }

    /// <summary>Le devuelve el cuerpo, y lo deja listo para seguir al jugador
    /// DESDE DONDE QUEDARON LOS DOS.
    ///
    /// ====================== POR QUE HAY QUE RESEMBRAR TANTO ======================
    ///
    /// El seguimiento no guarda "donde esta el gato": guarda un centro
    /// suavizado que persigue al jugador (`followCenter`), la vuelta que el
    /// gato da alrededor de ese centro (`orbitAngle`, `orbitRadius`) y donde
    /// vio al jugador por ultima vez (`previousPlayerPosition`). Todo eso
    /// quedo congelado en el instante de la muerte, a veces en la otra punta
    /// del mapa.
    ///
    /// Sin resembrarlo pasan las dos cosas que se pidio evitar: el gato pega
    /// un salto al lugar donde estaba antes de morir —porque su centro sigue
    /// ahi— y ademas se queda quieto hasta que el jugador se mueva, porque
    /// `previousPlayerPosition` dice que el jugador esta donde murio y
    /// `UpdateFollowCenter` no ve movimiento.
    ///
    /// Asi que el centro arranca en el jugador, el angulo y el radio salen de
    /// donde quedo el gato de verdad, y la cuenta del reposo se pone en cero.</summary>
    internal void EndCinematicControl(Vector2 restingPoint)
    {
        UnderCinematicControl = false;

        transform.position = new Vector3(restingPoint.x, restingPoint.y,
            transform.position.z);

        if (player == null) return;

        Vector2 playerNow = player.position;

        followCenter = playerNow;
        followVelocity = Vector2.zero;
        previousPlayerPosition = playerNow;
        stillTime = 0f;
        reactionTime = Random.Range(MinReactionTime, MaxReactionTime);

        // El angulo y el radio salen de la posicion REAL en la que quedo, asi
        // que el primer cuadro despues de soltarlo lo dibuja donde ya esta.
        Vector2 offset = restingPoint - playerNow;
        orbitRadius = Mathf.Max(0.3f, offset.magnitude);
        orbitAngle = offset.sqrMagnitude > 0.0001f
            ? Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg
            : orbitAngle;
        angularVelocity = 0f;
        radialVelocity = 0f;

        // Y no arranca creyendo que le estan apuntando.
        dodging = false;
        noticeTimer = 0f;
    }

    public static TutorialCat Spawn(Transform player, Vector2 position)
    {
        GameObject obj = new GameObject("GatoDelJugador");
        obj.transform.position = new Vector3(position.x, position.y, 0f);

        TutorialCat cat = obj.AddComponent<TutorialCat>();
        cat.hoverPhase = Random.Range(0f, Mathf.PI * 2f);
        if (player != null) cat.BindPlayer(player);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = CatSpriteFactory.PlayerCat;
        renderer.sortingOrder = 6;
        CatElectricWings.Attach(obj.transform, renderer);

        cat.BuildShadow();

        return cat;
    }

    private void BindPlayer(Transform target)
    {
        player = target;
        playerAttack = target.GetComponent<PlayerAttack>();
        followCenter = previousPlayerPosition = target.position;
        followVelocity = Vector2.zero;
        reactionTime = Random.Range(MinReactionTime, MaxReactionTime);
        stillTime = 0f;

        Vector2 startOffset = (Vector2)transform.position - followCenter - HoverOffset();
        spot = startOffset.x > 0f ? 1 : 0;
        spotRemaining = Random.Range(SpotHoldMin, SpotHoldMax);
        if (startOffset.sqrMagnitude < 0.01f) startOffset = SpotOffset(spot);
        orbitAngle = Mathf.Atan2(startOffset.y, startOffset.x) * Mathf.Rad2Deg;
        orbitRadius = startOffset.magnitude;
        angularVelocity = 0f;
        radialVelocity = 0f;
    }

    private void LateUpdate()
    {
        if (player == null)
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found == null) return;
            BindPlayer(found.transform);
        }

        // Mientras lo lleva la cinematica, el cuerpo es de ella. La sombra si
        // se actualiza: es lo que cuenta la altura del vuelo.
        if (!UnderCinematicControl) UpdateMovement();

        UpdateShadow();
    }

    /// <summary>La sombra del gato, en el piso.
    ///
    /// ES LO QUE HACE QUE SE LEA COMO QUE VUELA. Sin ella, un gato dibujado a
    /// media altura es simplemente un gato parado en el aire: nada dice a qué
    /// altura está. La sombra, abajo y separada, es la única pista de altura que
    /// un juego visto desde arriba puede dar.
    ///
    /// La sombra tiene su propia posición para quedar por debajo del gato
    /// mientras el cuerpo y las alas flotan.</summary>
    private void BuildShadow()
    {
        GameObject obj = new GameObject("SombraDelGato");

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = GetShadowSprite();
        renderer.color = shadowColor;

        // Por debajo de todo lo que camina, para que un enemigo que le pase por
        // encima la pise en vez de quedar tapado por ella.
        renderer.sortingOrder = 2;

        shadow = obj.transform;
    }

    private void UpdateShadow()
    {
        if (shadow == null) return;

        // La X sigue al gato pero la Y NO: la sombra se queda a una altura fija
        // del piso mientras el cuerpo flota. Si subiera y bajara con él, los dos
        // se moverían juntos y la ilusión de altura desaparecería.
        shadow.position = new Vector3(transform.position.x, transform.position.y - shadowDrop, 0f);
        shadow.localScale = new Vector3(shadowWidth, shadowHeight, 1f);
    }

    private void OnDestroy()
    {
        if (shadow != null) Destroy(shadow.gameObject);
    }

    private static Sprite shadowSprite;

    /// <summary>Mismo óvalo sólido pixeleado que todas las sombras del juego.
    /// Se genera una vez y se comparte.</summary>
    private static Sprite GetShadowSprite()
    {
        if (shadowSprite != null) return shadowSprite;

        const int size = 16;
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size);

        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;

                if (dx * dx + dy * dy <= 1f) tex.SetPixel(x, y, Color.white);
            }
        }

        tex.Apply();
        shadowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);

        return shadowSprite;
    }

    private void UpdateMovement()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        hoverPhase += dt * hoverSpeed;

        UpdateFollowCenter(dt);

        Vector2? aim = playerAttack != null ? playerAttack.ChargeFacing : null;
        bool charging = aim.HasValue && aim.Value.sqrMagnitude > 0.001f;

        bool makingRoom = charging && ShouldDodge(aim.Value, dt);

        if (!charging) TickSpot(dt);

        Vector2 targetOffset;
        if (makingRoom)
        {
            targetOffset = -aim.Value * Mathf.Max(0.9f, Mathf.Abs(followOffset.x));
        }
        else if (charging)
        {
            // SE QUEDA DONDE ESTA. Pidiendose a si mismo como destino, los dos
            // suavizados de abajo no tienen nada que hacer — ni el angulo ni
            // el radio se mueven— y el gato se queda quieto sin que haya que
            // saltearse el codigo que los mueve.
            float holdRadians = orbitAngle * Mathf.Deg2Rad;
            targetOffset = new Vector2(Mathf.Cos(holdRadians),
                Mathf.Sin(holdRadians)) * orbitRadius;
        }
        else
        {
            targetOffset = SpotOffset(spot);
        }

        // El radio se conserva durante el giro. Así, al ir al otro lado el
        // gato rodea al jugador sin cruzar por el centro del personaje.
        float targetAngle = Mathf.Atan2(targetOffset.y, targetOffset.x) * Mathf.Rad2Deg;
        orbitAngle = Mathf.SmoothDampAngle(orbitAngle, targetAngle, ref angularVelocity,
            makingRoom ? AimTurnTime : WanderTurnTime,
            makingRoom ? AimTurnSpeed : WanderTurnSpeed, dt);
        orbitRadius = Mathf.SmoothDamp(orbitRadius, targetOffset.magnitude, ref radialVelocity,
            0.24f, 2f, dt);

        float radians = orbitAngle * Mathf.Deg2Rad;
        Vector2 offset = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * orbitRadius;
        transform.position = followCenter + offset + HoverOffset();
    }

    private Vector2 HoverOffset()
    {
        return new Vector2(
            Mathf.Sin(hoverPhase * idleSwaySpeed) * idleSway,
            Mathf.Sin(hoverPhase) * (hoverHeight + idleSway));
    }

    /// <summary>Si la mira esta lo bastante encima como para apartarse.
    ///
    /// Las dos puertas tienen angulo distinto a proposito (ver `DangerAngle`),
    /// y la de entrada ademas espera a que el gato REACCIONE: se mueve rapido,
    /// pero no en el mismo cuadro en que el jugador movio el mouse.</summary>
    private bool ShouldDodge(Vector2 aim, float dt)
    {
        float aimAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
        float offLine = Mathf.Abs(Mathf.DeltaAngle(aimAngle, orbitAngle));

        if (dodging)
        {
            if (offLine > SafeAngle) dodging = false;
            return dodging;
        }

        if (offLine >= DangerAngle)
        {
            noticeTimer = 0f;
            return false;
        }

        noticeTimer += dt;
        if (noticeTimer < reactionTime) return false;

        noticeTimer = 0f;
        dodging = true;

        return true;
    }

    private void UpdateFollowCenter(float dt)
    {
        Vector2 now = player.position;
        float threshold = MovingSpeed * dt;
        bool moving = (now - previousPlayerPosition).sqrMagnitude > threshold * threshold;
        previousPlayerPosition = now;

        // Las pausas entre pasos de cuadrícula y los cambios de dirección
        // pertenecen al mismo tramo. Solo un reposo sostenido cambia el retraso.
        if (moving)
        {
            if (stillTime >= StillTimeForNewReaction)
                reactionTime = Random.Range(MinReactionTime, MaxReactionTime);
            stillTime = 0f;
        }
        else
        {
            stillTime += dt;
        }

        followCenter = Vector2.SmoothDamp(followCenter, now, ref followVelocity,
            reactionTime, MaxFollowSpeed, dt);
    }

    /// <summary>Cambia de lugar cada tantos segundos. Nunca repite el que ya
    /// tenía: elige entre los otros y corre el índice, el mismo truco que usa la
    /// radio para no repetir canción.</summary>
    private void TickSpot(float dt)
    {
        spotRemaining -= dt;
        if (spotRemaining > 0f) return;

        spotRemaining = Random.Range(SpotHoldMin, SpotHoldMax);

        int pick = Random.Range(0, Spots.Length - 1);
        spot = pick >= spot ? pick + 1 : pick;
    }

    /// <summary>El lugar `index` en unidades de mundo, medido con el
    /// `followOffset` de siempre. La Y se parte por dos porque la tabla la
    /// cuenta en medios: así el lugar de los costados cae exactamente donde
    /// estaba el puesto fijo de antes.</summary>
    private Vector2 SpotOffset(int index)
    {
        Vector2 s = Spots[index];
        return new Vector2(s.x * Mathf.Abs(followOffset.x), s.y * followOffset.y * 0.5f);
    }

}
