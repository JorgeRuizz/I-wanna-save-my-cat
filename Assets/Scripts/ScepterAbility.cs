using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Habilidad especial "Cetro Persuasivo" (PLAN 10.5): levantás el cetro y los
/// enemigos de alrededor **se arrepienten** y se vuelven a su Grieta por unos
/// segundos. Después se les pasa y vuelven.
///
/// QUÉ DECIDIÓ EL DISEÑO. El plan la dejaba apenas enunciada —"persuasivo puede
/// ser desde convencer a un enemigo de cambiar de bando hasta hacer que dejen de
/// atacarte un rato"— y pedía definir el efecto antes de dibujar nada. Lo que
/// cerró la decisión fue mirar qué herramienta le FALTA al juego:
///
/// - **Cambiar de bando ya existe** y es la Flecha de Luz: permanente, sobre uno
///   solo, y lo vuelve un aliado con el triple de estadísticas.
/// - **Congelar ya existe**: los deja clavados al lado tuyo, indefensos. Lo que
///   compra es una ventana para PEGAR.
/// - **Lo que no existe es sacárselos de encima.** Ninguna habilidad del juego te
///   da espacio. Congelar no te lo da (siguen ahí, y vuelven en un segundo),
///   empujar tampoco (vuelven caminando enseguida).
///
/// Así que el Cetro es el primer botón de "salí de encima mío" del juego, y eso
/// es exactamente lo que "persuasivo" quiere decir: no los matás, no los
/// convertís — los convencés de que mejor se van.
///
/// POR QUÉ SE SIENTE DISTINTO DE CONGELAR, que es su vecino más cercano:
/// congelar premia quedarse y aprovechar; el Cetro premia necesitar aire — estás
/// rodeado, con poca vida, y lo que te hace falta no es una ventana para
/// disparar sino tres segundos para respirar y reposicionarte. Son dos
/// respuestas a dos aprietos distintos.
///
/// Y PREMIA USARLO SOBRE UNA MULTITUD. Contra un enemigo suelto es casi un
/// desperdicio; contra ocho encima tuyo te salva la ronda. Eso le da a "cuándo
/// lo aprieto" una respuesta de verdad, que es lo que la Flecha de Luz —mejor
/// siempre contra el más fuerte— no tiene.
///
/// LO QUE NO HACE, Y ES A PROPÓSITO: no esquiva ataques al detectar enemigos
/// cerca. El plan lo preguntaba, y esa idea ya tiene mejor casa: es la habilidad
/// del Desvío (ver `DeflectAbility`), que es automática y defensiva de nacimiento.
/// Meterle esquive al Cetro sería dos habilidades en una y le quitaría claridad a
/// las dos.
///
/// REUSA EL MIEDO QUE YA ESTABA ESCRITO. `GoblinAI.BeginRetreat()` y
/// `CancelRetreat()` existen desde que los enemigos se vuelven a su portal cuando
/// el jugador muere (ver `WaveManager.RetreatAll`). O sea que la huida ya estaba
/// probada entera —el pathfinding de vuelta, la animación, el soltar el
/// objetivo— y esta habilidad no tuvo que tocar ni una línea de la IA, que es la
/// parte más delicada del juego.
/// </summary>
public class ScepterAbility : MonoBehaviour
{
    [Header("Activación")]
    [Tooltip("C de Cetro. Estaba libre: Q es Lluvia de Meteoros, F es Ventisca y Trepar, Espacio es Dash, E interactúa, X prende y apaga la Sombra.")]
    [SerializeField] private KeyCode activationKey = KeyCode.C;
    [Tooltip("Largo a propósito. Lo que da son segundos de aire, y si se pudiera repetir seguido dejaría de ser un recurso para volverse la forma normal de jugar: bastaría con apretarlo cada vez que alguien se te acerca.")]
    [SerializeField] private float cooldown = 22f;

    [Header("El alcance de la persuasión")]
    [Tooltip("Radio en unidades de mundo. Generoso: tiene que agarrar a TODO lo que te está encima, porque la habilidad es para cuando estás rodeado. Más chico la volvería una ruleta de a quién le toca.")]
    [SerializeField] private float radius = 5.5f;
    [Tooltip("Cuánto les dura el arrepentimiento. Tres segundos alcanzan para que se despeguen bastante y vos te reacomodes, sin que la ronda se detenga.")]
    [SerializeField] private float persuasionSeconds = 3.2f;

    [Header("Cómo se ve")]
    [Tooltip("Violeta: el color del encantamiento en este juego (las Grietas y sus partículas usan el mismo morado). Dorado sería el color de la energía y verde el de lo que está de tu lado, y esto no es ninguna de las dos cosas.")]
    [SerializeField] private Color charmColor = new Color(0.72f, 0.45f, 1f);
    [SerializeField] private float ringSeconds = 0.5f;

    /// <summary>A quiénes convenció ESTE uso, para devolverles el valor cuando se
    /// les pasa.
    ///
    /// Hace falta la lista y no alcanza con recorrer de nuevo el radio al
    /// terminar: para entonces los enemigos se movieron, así que un segundo
    /// barrido agarraría a otros —incluidos los que están huyendo por una razón
    /// distinta— y les cancelaría una huida que esta habilidad no empezó.</summary>
    private readonly List<GoblinAI> persuaded = new List<GoblinAI>();

    private float cooldownRemaining;
    private float persuasionRemaining;
    private Health playerHealth;

    /// <summary>Lo mira el HUD para dibujar el ícono listo o en espera.</summary>
    public bool IsReady => PlayerProgress.ScepterUnlocked && cooldownRemaining <= 0f;

    public float CooldownFraction => cooldown > 0f ? Mathf.Clamp01(cooldownRemaining / cooldown) : 0f;

    public static void Ensure(GameObject player)
    {
        if (player == null || player.GetComponent<ScepterAbility>() != null) return;

        player.AddComponent<ScepterAbility>();
    }

    private void Awake()
    {
        playerHealth = GetComponent<Health>();
    }

    private void Update()
    {
        if (cooldownRemaining > 0f) cooldownRemaining -= Time.deltaTime;

        if (persuasionRemaining > 0f)
        {
            persuasionRemaining -= Time.deltaTime;
            if (persuasionRemaining <= 0f) ReleaseAll();
        }

        if (!PlayerProgress.ScepterUnlocked) return;
        if (cooldownRemaining > 0f) return;

        // Igual que el resto de las habilidades con tecla: solo con el juego
        // corriendo. Si no, se gastaría el cooldown apretando C mientras leés un
        // diálogo del gato o mirás la Tienda.
        if (!ScreenBannerFactory.IsLivePlay) return;

        if (PlayerInputLock.Allows && Input.GetKeyDown(activationKey)) Activate();
    }

    private void Activate()
    {
        cooldownRemaining = cooldown;

        // Si quedaba gente convencida de un uso anterior, se la devuelve antes:
        // sin esto, el segundo uso pisaría la lista y los del primero se
        // quedarían huyendo para siempre.
        ReleaseAll();

        Vector2 center = transform.position;
        int convinced = 0;

        foreach (GoblinAI enemy in FindObjectsOfType<GoblinAI>())
        {
            if (enemy == null || enemy.IsConvertedAlly) continue;
            if (Vector2.Distance(enemy.transform.position, center) > radius) continue;

            enemy.BeginRetreat();
            persuaded.Add(enemy);
            convinced++;

            ArrowFx.Burst(enemy.transform.position, 10, charmColor, 0.12f, 0.35f, 0.3f);
        }

        persuasionRemaining = persuasionSeconds;

        PulseRing.Play(center, radius, charmColor, ringSeconds);
        ArrowFx.Burst(center, 24, charmColor, 0.18f, 0.45f, radius * 0.4f);

        AbilityUnlockBanner.Alert("¡MEJOR VÁYANSE!",
            convinced > 0
                ? (GameLanguage.IsEnglish ? $"The scepter persuaded {convinced} to turn back"
                    : $"El cetro los convence: {convinced} dan media vuelta")
                : "Nadie cerca a quien convencer");
    }

    /// <summary>Se les pasa y vuelven.
    ///
    /// NO SE CANCELA LA HUIDA SI EL JUGADOR MURIÓ. Cuando el jugador muere,
    /// `WaveManager.RetreatAll` manda a retirarse a TODOS: devolverles el valor
    /// justo ahí los traería de vuelta a pegarle a un cadáver, y encima solo a
    /// los que esta habilidad había tocado, que es la peor mitad de un
    /// comportamiento.</summary>
    private void ReleaseAll()
    {
        bool playerAlive = playerHealth == null || playerHealth.CurrentHealth > 0;

        if (playerAlive)
        {
            foreach (GoblinAI enemy in persuaded)
            {
                if (enemy != null) enemy.CancelRetreat();
            }
        }

        persuaded.Clear();
        persuasionRemaining = 0f;
    }
}

/// <summary>
/// El anillo que se abre desde el jugador y se apaga: el dibujo de "esto pasó en
/// un radio".
///
/// Suelto y por código en vez de un prefab, por lo mismo que el resto de los
/// efectos de este juego: nada que arrastrar, nada que se pueda olvidar. Es un
/// `LineRenderer` cerrado en círculo, que a esta escala se lee mejor que un
/// sprite escalado — un círculo dibujado con una textura se ve borroso al
/// agrandarse, y una línea mantiene el grosor.
/// </summary>
public class PulseRing : MonoBehaviour
{
    private const int Segments = 44;
    private const int SortingOrder = 7;

    private LineRenderer line;
    private float timer;
    private float duration;
    private float radius;
    private Color color;

    public static void Play(Vector2 center, float radius, Color color, float seconds)
    {
        GameObject obj = new GameObject("AnilloDePulso");
        obj.transform.position = center;

        LineRenderer line = obj.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = Segments;
        line.startWidth = 0.1f;
        line.endWidth = 0.1f;
        line.sortingOrder = SortingOrder;
        line.material = new Material(Shader.Find("Sprites/Default"));

        PulseRing ring = obj.AddComponent<PulseRing>();
        ring.line = line;
        ring.radius = radius;
        ring.color = color;
        ring.duration = Mathf.Max(0.05f, seconds);
        ring.timer = ring.duration;

        ring.Apply(0f);
    }

    private void Update()
    {
        timer -= Time.deltaTime;

        if (timer <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        Apply(1f - timer / duration);
    }

    /// <summary>Crece de cero al radio completo con ease-out (rápido al
    /// principio) y se desvanece con el cuadrado: así la onda sale disparada y
    /// se diluye, en vez de inflarse despacio como un globo.</summary>
    private void Apply(float t)
    {
        float eased = 1f - (1f - t) * (1f - t);
        float current = radius * eased;

        for (int i = 0; i < Segments; i++)
        {
            float angle = i / (float)Segments * Mathf.PI * 2f;
            line.SetPosition(i, new Vector3(Mathf.Cos(angle) * current, Mathf.Sin(angle) * current, 0f));
        }

        Color c = color;
        c.a = (1f - t) * (1f - t);

        line.startColor = c;
        line.endColor = c;
    }
}
