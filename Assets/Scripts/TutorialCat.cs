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
/// ACOMPAÑA AL JUGADOR CON MOVIMIENTO PROPIO. No se pega a un puesto fijo a la
/// izquierda ni lo sigue al instante: ronda distintos lugares a su alrededor
/// —izquierda, derecha y las diagonales—, se queda un rato en cada uno y vuela
/// de uno a otro. Y cuando el jugador arranca, el gato tarda un instante en
/// reaccionar y después lo alcanza, en vez de salir pegado como si estuviera
/// atornillado.
///
/// ESTO REVIERTE UNA DECISIÓN ANTERIOR, a pedido expreso. La versión previa lo
/// clavaba a un solo puesto, y el motivo escrito era bueno: está HABLANDO, y un
/// personaje que cruza la pantalla mientras te explica algo obliga a
/// perseguirlo con la vista en vez de escucharlo. Ese motivo no desapareció, así
/// que la vuelta al rondeo viene medida para no repetir el problema — los
/// lugares salen del MISMO `followOffset` de antes (nadie se va más lejos de lo
/// que ya estaba) y cada uno se mantiene varios segundos, no fracciones: es un
/// gato que se reacomoda, no uno que orbita.
///
/// Flota de frente, con un balanceo suave, alas eléctricas y su sombra.
/// </summary>
public class TutorialCat : MonoBehaviour
{
    [Header("Puesto al lado del jugador")]
    [Tooltip("Qué tan lejos del jugador se para, y a qué altura. Es la MEDIDA de la que salen todos los lugares que ronda: ninguno queda más lejos que esto.")]
    [SerializeField] private Vector2 followOffset = new Vector2(-1.35f, 0.45f);
    [Tooltip("Qué tan rápido corrige su posición. Suave: lo sigue, no lo persigue.")]
    [SerializeField] private float followLerpSpeed = 6.5f;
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
    private float hoverPhase;

    /// <summary>Cuánto tarda en reaccionar cuando el jugador arranca. Breve: es
    /// un gato que estaba distraído, no uno que se quedó atrás.</summary>
    private const float StartDelayMin = 0.14f;
    private const float StartDelayMax = 0.42f;

    /// <summary>A partir de qué velocidad del jugador cuenta como "arrancó", en
    /// unidades por segundo. Tiene que estar por encima del temblor de un
    /// jugador quieto y bien por debajo de su caminata.</summary>
    private const float MovingSpeed = 0.35f;

    /// <summary>Cuánto se queda en cada lugar antes de cambiarse. SEGUNDOS, no
    /// fracciones: ver el encabezado de la clase.</summary>
    private const float SpotHoldMin = 2.2f;
    private const float SpotHoldMax = 3.8f;

    /// <summary>Cuánto se apura cuando quedó lejos, y a partir de qué distancia
    /// cuenta como lejos. Esto es lo que hace que ALCANCE al jugador después de
    /// la espera en vez de quedarse rezagado para siempre.</summary>
    private const float CatchUpBoost = 1.7f;
    private const float CatchUpGap = 2f;

    /// <summary>Lo más rápido que puede volar, en unidades por segundo.
    ///
    /// ES EL TOPE QUE IMPIDE EL TIRÓN, y hace falta porque un lerp no tiene
    /// velocidad máxima: acercarse un tanto por ciento fijo de la distancia
    /// significa que a más distancia, más rápido, sin techo. Medido, el gato
    /// salía de la espera con 2.1 unidades de rezago y el primer cuadro se lo
    /// comía a 36 u/s — una aparición, no un vuelo.
    ///
    /// EL NÚMERO sale del jugador: camina a 3 (`PlayerController.moveSpeed`),
    /// así que el doble es lo que le alcanza para recuperar el rezago de la
    /// espera en poco más de medio segundo, y nada más que eso.</summary>
    private const float MaxFlightSpeed = 6f;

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

    /// <summary>Qué tan rápido vuela de un lugar al otro.
    ///
    /// HACE FALTA Y NO ES ADORNO. Sin esto, cambiar de lugar mueve el blanco
    /// de golpe —de un costado al otro son 2.7 unidades— y el gato sale
    /// disparado detrás: medido, un solo cuadro lo movía 1.22 unidades, o sea
    /// dieciséis veces lo que camina el jugador en ese mismo cuadro. Eso es
    /// exactamente el salto brusco que se pidió no tener. Con el planeo el
    /// blanco nunca se teletransporta: se muda caminando, y el gato lo sigue
    /// como sigue a cualquier otra cosa.
    ///
    /// EL NÚMERO tiene un techo claro: de un costado al otro hay 2.7 unidades,
    /// así que el lugar se muda a lo sumo a 2.7 × esto. Sumado a los 3 que
    /// camina el jugador, eso tiene que quedar por debajo de `MaxFlightSpeed`
    /// — un lugar que se muda más rápido de lo que el gato puede volar es un
    /// lugar al que el gato nunca llega, y el vuelo se convierte en una
    /// persecución pegada al tope.</summary>
    private const float SpotGlideSpeed = 1f;

    private int spot;
    private float spotRemaining;

    /// <summary>Dónde está parado el lugar AHORA MISMO, en camino al que le
    /// toca. Es el blanco de verdad; `spot` es nada más el destino.</summary>
    private Vector2 glideOffset;

    private Vector2 playerWas;
    private bool playerWasMoving;

    /// <summary>Lo que queda de la espera. Mientras corre, el gato NO sigue al
    /// jugador: se queda en `heldPoint`.</summary>
    private float startDelay;
    private Vector2 heldPoint;

    private Transform shadow;

    public static TutorialCat Spawn(Transform player, Vector2 position)
    {
        GameObject obj = new GameObject("GatoDelJugador");
        obj.transform.position = new Vector3(position.x, position.y, 0f);

        TutorialCat cat = obj.AddComponent<TutorialCat>();
        cat.player = player;

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = CatSpriteFactory.PlayerCat;
        renderer.sortingOrder = 6;
        CatElectricWings.Attach(obj.transform, renderer);

        // Empieza en el puesto de toda la vida, a la izquierda, y de ahí se
        // va mudando. Sin esto el primer cambio de lugar saldría desde el
        // centro del jugador.
        cat.glideOffset = cat.followOffset;

        cat.hoverPhase = Random.Range(0f, Mathf.PI * 2f);
        cat.BuildShadow();

        return cat;
    }

    private void Update()
    {
        if (player == null)
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found != null) player = found.transform;
            if (player == null) return;
        }

        UpdateMovement();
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

        // El balanceo se suma encima de todo lo demás, en los dos ejes y a
        // frecuencias distintas, para que no sea un sube y baja mecánico. Sigue
        // andando aunque el gato esté esperando: eso es lo que hace que la
        // espera se lea como un gato distraído y no como uno congelado.
        Vector2 sway = new Vector2(
            Mathf.Sin(hoverPhase * idleSwaySpeed) * idleSway,
            Mathf.Sin(hoverPhase) * (hoverHeight + idleSway));

        TickStartDelay(dt, sway);
        TickSpot(dt);

        // El lugar se muda despacio hacia el que le toca, y el gato persigue
        // esa mudanza en vez del destino pelado. Dos interpolaciones
        // encadenadas: la de afuera no puede dar un tirón porque la de adentro
        // no le da nunca un blanco que se haya movido de golpe.
        glideOffset = Vector2.Lerp(glideOffset, SpotOffset(spot),
            Mathf.Min(SpotGlideSpeed * dt, 1f));

        // Durante la espera el blanco es el punto donde estaba, así que el
        // jugador se le va. Pasada la espera vuelve a ser el lugar que le toca
        // al lado del jugador, recalculado contra dónde está AHORA.
        Vector2 target = startDelay > 0f
            ? heldPoint
            : (Vector2)player.position + glideOffset;

        target += sway;

        // Siempre un lerp DESDE donde está, nunca una asignación: por eso no
        // hay saltos bruscos al arrancar, al frenar ni al cambiar de lugar. Lo
        // único que cambia es qué tan rápido se acerca.
        float speed = followLerpSpeed * (1f + CatchUpBoost *
            Mathf.Clamp01(Vector2.Distance(transform.position, target) / CatchUpGap));

        Vector2 next = Vector2.Lerp(transform.position, target, Mathf.Min(speed * dt, 1f));

        // Y con el tope encima, que es lo único que le pone velocidad máxima
        // a un lerp. Ver `MaxFlightSpeed`.
        transform.position = Vector2.MoveTowards(transform.position, next,
            MaxFlightSpeed * dt);
    }

    /// <summary>Lleva la cuenta de la espera y, sobre todo, decide CUÁNDO se
    /// sortea.
    ///
    /// SE SORTEA UNA SOLA VEZ POR ARRANQUE, en el flanco: el cuadro en que el
    /// jugador pasa de quieto a moverse. Sortearlo mientras se mueve daría un
    /// número nuevo cada cuadro, y un promedio de muchos sorteos es siempre el
    /// mismo valor — la espera dejaría de sentirse aleatoria y pasaría a ser un
    /// rezago constante.</summary>
    private void TickStartDelay(float dt, Vector2 sway)
    {
        Vector2 now = player.position;
        bool moving = Vector2.Distance(now, playerWas) / dt > MovingSpeed;
        playerWas = now;

        if (moving && !playerWasMoving)
        {
            startDelay = Random.Range(StartDelayMin, StartDelayMax);

            // Lo que mira mientras espera. Se le resta el balanceo porque
            // después se vuelve a sumar: sin esto el balanceo del cuadro del
            // arranque se quedaría clavado adentro del punto, al doble.
            heldPoint = (Vector2)transform.position - sway;
        }

        playerWasMoving = moving;

        if (startDelay > 0f) startDelay -= dt;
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
