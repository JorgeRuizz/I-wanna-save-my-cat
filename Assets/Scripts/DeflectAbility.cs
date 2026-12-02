using UnityEngine;

/// <summary>
/// Habilidad especial "Desvío" (PLAN 10.3): el arquero estira el brazo cuan
/// largo es y **devuelve** el proyectil que le venía de frente.
///
/// ES LA PRIMERA DEFENSIVA Y LA PRIMERA AUTOMÁTICA del juego. Todas las demás se
/// aprietan o están siempre; esta se dispara sola cuando se cumple la condición,
/// sin botón y sin cooldown.
///
/// LAS CUATRO DECISIONES QUE EL PLAN DEJABA ABIERTAS, y por qué cada una:
///
/// 1. **Qué desvía: solo proyectiles enemigos** (`EnemyProjectile`, o sea la
///    bola del Vampiro, la del Goblin de Fuego y la ráfaga de los jefes). Nada
///    de meteoritos ni avalanchas: esos son ataques de ÁREA, y desviar un área
///    no quiere decir nada — además de que devolver un meteorito volvería la
///    habilidad la más fuerte del juego de lejos.
///
/// 2. **La condición es el límite, porque no hay cooldown.** Tiene que venir de
///    FRENTE: dentro de un cono hacia donde estás mirando, y cerca. Es la más
///    justa de las condiciones posibles porque premia mirar el peligro — y es la
///    que hace que la habilidad no sea un escudo permanente: los tiros que te
///    llegan por la espalda te siguen pegando enteros.
///
/// 3. **Lo desviado vuelve, y vuelve CAMBIADO DE BANDO.** Se le da vuelta la
///    dirección (que es por donde vino, o sea hacia quien lo tiró) y se lo marca
///    como disparado por un aliado (`EnemyProjectile.MarkAsFiredByAlly`, que ya
///    existía para los enemigos convertidos por la Flecha de Luz). Así el tiro
///    devuelto le pega a los enemigos de verdad, y la habilidad pasa de "no te
///    pegan" a "convertís el ataque en tu ataque", que es muchísimo más
///    satisfactorio que verlo desvanecerse.
///
/// 4. **Cómo se ve:** el brazo estirándose es casi todo el dibujo y a esta
///    escala, solo, se leería como un error de animación. Por eso va con un
///    destello en la punta y un chispazo en el punto de contacto — el plan ya lo
///    advertía. El brazo es una línea que crece y se apaga en un cuarto de
///    segundo (ver `DeflectArmFx`).
///
/// NO TIENE MEJORA PROPIA, a propósito: lo que la haría más fuerte sería ampliar
/// el cono o el alcance, y las dos cosas la acercan al escudo permanente que la
/// condición justamente evita.
/// </summary>
public class DeflectAbility : MonoBehaviour
{
    [Header("La condición: de frente y cerca")]
    [Tooltip("Hasta dónde llega el brazo, en unidades de mundo. Corto a propósito: tiene que leerse como un manotazo en el último instante, no como un campo de fuerza. El jugador mide 0.77, así que 1.6 es poco más de dos veces su cuerpo.")]
    [SerializeField] private float reach = 1.6f;
    [Tooltip("Medio ángulo del cono, en grados. 55 da un frente generoso (110 en total) sin llegar a cubrir los costados: un tiro que te entra perpendicular NO se desvía.")]
    [SerializeField] private float coneHalfAngleDegrees = 55f;

    [Header("Lo devuelto")]
    [Tooltip("Vida mínima que se le garantiza al proyectil devuelto, en segundos. Sin esto, un tiro desviado a punto de expirar se apagaría a medio camino de vuelta y el desvío se sentiría inútil justo cuando más cerca estuvo de pegarte.")]
    [SerializeField] private float minLifetimeAfterDeflect = 1.4f;

    [Header("El golpe visual")]
    [SerializeField] private Color flashColor = new Color(0.85f, 0.95f, 1f);
    [SerializeField] private Color armColor = new Color(1f, 0.92f, 0.6f);

    private PlayerController playerController;
    private PlayerAttack playerAttack;

    /// <summary>Se agrega por código al jugador, igual que el resto de las
    /// habilidades que no estaban en la escena desde el principio (ver
    /// `PlayerDeathHandler`). Así no depende de que alguien se acuerde de
    /// arrastrar nada.</summary>
    public static void Ensure(GameObject player)
    {
        if (player == null || player.GetComponent<DeflectAbility>() != null) return;

        player.AddComponent<DeflectAbility>();
    }

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        playerAttack = GetComponent<PlayerAttack>();
    }

    private void Update()
    {
        if (!PlayerProgress.DeflectUnlocked) return;

        Vector2 facing = GetFacing();
        if (facing.sqrMagnitude < 0.0001f) return;

        // El coseno del medio ángulo, para comparar con un producto punto en vez
        // de sacar un arcocoseno por proyectil y por cuadro.
        float minDot = Mathf.Cos(coneHalfAngleDegrees * Mathf.Deg2Rad);

        EnemyProjectile target = EnemyProjectile.FindDeflectable(transform.position, facing, reach, minDot);
        if (target == null) return;

        Vector2 contactPoint = target.transform.position;

        target.Deflect(minLifetimeAfterDeflect);

        DeflectArmFx.Play(transform.position, contactPoint, armColor);
        ArrowFx.Burst(contactPoint, 16, flashColor, 0.14f, 0.3f, 0.3f);
    }

    /// <summary>Hacia dónde está mirando. Con el arco cargado manda hacia dónde
    /// APUNTA (el mouse) y no hacia dónde camina: si estás apuntando a un
    /// Vampiro, estás mirando al Vampiro — y es de ahí de donde viene el tiro
    /// que hay que devolver.</summary>
    private Vector2 GetFacing()
    {
        if (playerAttack != null) return playerAttack.AimDirection;

        return playerController != null ? playerController.FacingDirection : Vector2.down;
    }
}

/// <summary>
/// El brazo del desvío: una línea que sale del jugador hasta el punto de
/// contacto, crece de golpe y se apaga en un cuarto de segundo.
///
/// Es un `LineRenderer` suelto y no parte del sprite del jugador porque el
/// jugador tiene sprites dibujados a mano para cuatro direcciones: agregarle un
/// brazo estirado haría falta dibujar cuatro cuadros nuevos (ocho, con la
/// sombra). Una línea con un destello en la punta cuenta lo mismo —"llegué hasta
/// ahí"— y funciona en cualquier ángulo, no solo en los cuatro dibujados.
/// </summary>
public class DeflectArmFx : MonoBehaviour
{
    private const float Duration = 0.22f;
    private const float Width = 0.09f;

    /// <summary>Por encima del jugador y de los proyectiles, por debajo del arco
    /// de apuntar: es un golpe del cuerpo, no HUD.</summary>
    private const int SortingOrder = 7;

    private LineRenderer line;
    private float timer;
    private Color color;

    public static void Play(Vector2 from, Vector2 to, Color color)
    {
        GameObject obj = new GameObject("BrazoDeDesvio");

        LineRenderer line = obj.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.SetPosition(0, from);
        line.SetPosition(1, to);
        line.startWidth = Width;
        line.endWidth = Width * 0.4f;
        line.numCapVertices = 2;
        line.sortingOrder = SortingOrder;

        // Mismo material que cualquier línea de este juego (ver
        // `LightningBoltFx`): el shader de sprites por defecto, que respeta el
        // color del vértice y el alfa.
        line.material = new Material(Shader.Find("Sprites/Default"));

        DeflectArmFx fx = obj.AddComponent<DeflectArmFx>();
        fx.line = line;
        fx.color = color;
        fx.timer = Duration;

        fx.Apply(1f);
    }

    private void Update()
    {
        timer -= Time.deltaTime;

        if (timer <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        Apply(timer / Duration);
    }

    /// <summary>Se apaga con el cuadrado del tiempo que le queda: casi todo el
    /// brillo vive en el primer tercio. Un desvanecido lineal se lee como una
    /// línea que se queda, y lo que esto tiene que contar es un latigazo.</summary>
    private void Apply(float t)
    {
        Color c = color;
        c.a = t * t;

        line.startColor = c;
        line.endColor = new Color(1f, 1f, 1f, t * t);
    }
}
