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
/// SE QUEDA EN SU LUGAR, al lado del jugador, y se mueve POCO sobre sí mismo.
///
/// La primera versión lo hacía orbitar: elegía puntos al azar alrededor del
/// jugador y volaba de uno a otro. Se veía mal por una razón concreta — está
/// HABLANDO. Un personaje que te explica algo mientras cruza la pantalla de un
/// lado al otro obliga a perseguirlo con la vista en vez de escucharlo, y en un
/// juego donde lo que se mueve suele ser una amenaza, encima distrae.
///
/// Ahora mantiene una posición fija RESPECTO DEL JUGADOR: lo sigue, pero no se
/// va a ningún lado. Lo único que se mueve es él sobre su propio eje — el giro
/// de moneda que muestra sus dos caras y una flotación chica. Eso alcanza para
/// que se lea vivo sin que haya que mirarlo.
/// </summary>
public class TutorialCat : MonoBehaviour
{
    [Header("Puesto al lado del jugador")]
    [Tooltip("Dónde se para respecto del jugador. A la izquierda y un poco arriba: del lado contrario al que suele quedar el cursor, para no taparse con lo que el jugador está apuntando.")]
    [SerializeField] private Vector2 followOffset = new Vector2(-1.35f, 0.45f);
    [Tooltip("Qué tan rápido corrige su posición. Suave: lo sigue, no lo persigue.")]
    [SerializeField] private float followLerpSpeed = 6.5f;
    [Tooltip("Cuánto se mueve sobre su propio sitio, en unidades de mundo. Chico a propósito: es un balanceo, no un paseo.")]
    [SerializeField] private float idleSway = 0.1f;
    [SerializeField] private float idleSwaySpeed = 1.3f;

    [Header("Giro de moneda — el mismo que el gato rescatado, más lento")]
    [SerializeField] private Vector2 spinSpeedRange = new Vector2(150f, 260f);
    [SerializeField] private Vector2 spinFlipInterval = new Vector2(2.5f, 5f);
    [Tooltip("Ancho mínimo al que se achica el sprite en el canto del giro. En 0 desaparecería del todo un instante.")]
    [SerializeField] private float minSpinWidth = 0.14f;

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
    private SpriteRenderer spriteRenderer;

    private float spinAngle;
    private float spinSpeed;
    private float spinFlipTimer;
    private bool showingBack;

    private float hoverPhase;

    private Transform shadow;

    public static TutorialCat Spawn(Transform player, Vector2 position)
    {
        GameObject obj = new GameObject("GatoDelJugador");
        obj.transform.position = new Vector3(position.x, position.y, 0f);

        TutorialCat cat = obj.AddComponent<TutorialCat>();
        cat.player = player;

        cat.spriteRenderer = obj.AddComponent<SpriteRenderer>();
        cat.spriteRenderer.sprite = CatSpriteFactory.PlayerCat;

        // Por encima del jugador: está volando, no caminando a su lado.
        cat.spriteRenderer.sortingOrder = 6;

        cat.spinSpeed = Random.Range(cat.spinSpeedRange.x, cat.spinSpeedRange.y);
        cat.spinFlipTimer = Random.Range(cat.spinFlipInterval.x, cat.spinFlipInterval.y);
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
        UpdateSpin();
        UpdateShadow();
    }

    /// <summary>La sombra del gato, en el piso.
    ///
    /// ES LO QUE HACE QUE SE LEA COMO QUE VUELA. Sin ella, un gato dibujado a
    /// media altura es simplemente un gato parado en el aire: nada dice a qué
    /// altura está. La sombra, abajo y separada, es la única pista de altura que
    /// un juego visto desde arriba puede dar.
    ///
    /// NO ES HIJA DEL GATO, y eso es lo importante. El gato se achata en X para
    /// el giro de moneda y sube y baja con la flotación; una sombra que heredara
    /// las dos cosas giraría con él y lo acompañaría arriba y abajo — o sea que
    /// estaría pegada al cuerpo y dejaría de contar altura, que es su único
    /// trabajo. Queda suelta y se la coloca a mano, horizontal y quieta.</summary>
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
        hoverPhase += Time.deltaTime * hoverSpeed;

        // El puesto se recalcula respecto de dónde está el jugador AHORA, así
        // que caminar lo arrastra consigo sin que el gato tenga que "decidir"
        // nada. El balanceo se suma encima, en los dos ejes y a frecuencias
        // distintas, para que no sea un sube y baja mecánico.
        Vector2 anchor = (Vector2)player.position + followOffset;

        Vector2 sway = new Vector2(
            Mathf.Sin(hoverPhase * idleSwaySpeed) * idleSway,
            Mathf.Sin(hoverPhase) * (hoverHeight + idleSway));

        transform.position = Vector2.Lerp(transform.position, anchor + sway, followLerpSpeed * Time.deltaTime);
    }

    /// <summary>El giro de moneda: achica el ancho con la escala y cambia a la
    /// cara de atrás cuando pasa de perfil.
    ///
    /// Es el mismo truco que el gato rescatado y por el mismo motivo: un giro en
    /// Z se ve como una calcomanía dando vueltas, mientras que achicar el ancho
    /// y mostrar el lomo se lee como volumen.</summary>
    private void UpdateSpin()
    {
        spinFlipTimer -= Time.deltaTime;
        if (spinFlipTimer <= 0f)
        {
            spinFlipTimer = Random.Range(spinFlipInterval.x, spinFlipInterval.y);
            spinSpeed = Random.Range(spinSpeedRange.x, spinSpeedRange.y) * (spinSpeed > 0f ? -1f : 1f);
        }

        spinAngle = Mathf.Repeat(spinAngle + spinSpeed * Time.deltaTime, 360f);

        float cos = Mathf.Cos(spinAngle * Mathf.Deg2Rad);
        float width = Mathf.Max(minSpinWidth, Mathf.Abs(cos));

        transform.localScale = new Vector3(width, 1f, 1f);

        bool back = cos < 0f;
        if (back == showingBack) return;

        showingBack = back;
        spriteRenderer.sprite = back ? CatSpriteFactory.PlayerCatBack : CatSpriteFactory.PlayerCat;
    }
}
