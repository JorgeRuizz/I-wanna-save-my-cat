using UnityEngine;

/// <summary>
/// Lo que hace que una Rata se mueva como una rata y no como un goblin rápido.
///
/// POR QUÉ ES UN COMPONENTE APARTE Y NO UN CAMBIO EN `GoblinAI`. Ese script lo
/// comparten TODOS los enemigos del juego — Goblin, Serpiente, Tortuga,
/// Vampiro y los jefes. Un zigzag metido ahí adentro se lo comen todos, y
/// ajustar la Rata pasaría a significar ajustar el juego entero. Acá el
/// pathfinding sigue siendo el mismo de siempre: lo único que cambia es que, en
/// el último instante, alguien tuerce la dirección que `GoblinAI` ya decidió.
///
/// LO QUE VUELVE INATRAPABLE A UNA RATA DE VERDAD no es la velocidad: es que
/// **no se la puede predecir**. Una rata rápida en línea recta es un blanco
/// fácil — se apunta adelante y listo. Lo que desespera de una rata metida en
/// la casa es que cada vez que creés que la tenés, sale para otro lado. De ahí
/// las tres piezas, y las tres atacan la predicción y no la velocidad:
///
/// - **Zigzag constante.** No va derecho hacia su objetivo nunca: lo rodea
///   cruzándose de lado a lado mientras se acerca.
/// - **Cortes al azar.** Cada tanto, sin motivo visible, cambia bruscamente la
///   fase del zigzag. Es lo que impide que el jugador le aprenda el ritmo: un
///   zigzag perfectamente regular se vuelve predecible en diez segundos, que es
///   exactamente el problema que esto viene a resolver.
/// - **Escapes.** Cuando el jugador se le acerca de más, se escabulle de
///   costado con un acelerón corto. Con un enfriamiento ALEATORIO: con uno
///   fijo, el jugador aprende a contar.
///
/// Y EL ZIGZAG NO LA METE EN LAS PAREDES. Cada desvío se comprueba contra el
/// mapa antes de aplicarse; si el lado al que quiere cruzar está bloqueado, va
/// derecho ese cuadro. Sin esto, una rata persiguiendo por un pasillo angosto
/// se pasaría la vida rebotando contra las paredes en vez de perseguir.
/// </summary>
public class RatAgility : MonoBehaviour
{
    // ------------------------------------------------------------- el zigzag

    /// <summary>Cuánto se sale de su línea, de 0 a 1 (fracción de un giro
    /// completo hacia el costado). 0.55 es poco menos de medio giro: cruza
    /// claramente de lado a lado sin llegar a caminar de costado, que se vería
    /// como que perdió el rumbo en vez de como que esquiva.</summary>
    private const float WeaveAmount = 0.55f;

    /// <summary>Cruces por segundo. Rápido: una rata no hace eses lentas.</summary>
    private const float WeaveHz = 2.6f;

    // ------------------------------------------------------------ los cortes

    private const float MinCutInterval = 0.7f;
    private const float MaxCutInterval = 2.2f;

    // ----------------------------------------------------------- los escapes

    /// <summary>A qué distancia del jugador se asusta y sale disparada.</summary>
    private const float ScareDistance = 2.6f;

    private const float DartDuration = 0.45f;
    private const float DartSpeedBoost = 2.1f;

    private const float MinDartCooldown = 1.1f;
    private const float MaxDartCooldown = 2.8f;

    // ------------------------------------------------------- tamaños por ronda

    /// <summary>Los tres tamaños. Las rondas altas sortean entre los grandes,
    /// las bajas entre los chicos: es la forma más barata de que un mismo
    /// enemigo siga diciendo algo nuevo en la ronda 10 sin inventar una rata
    /// nueva.</summary>
    private static readonly float[] SizeSteps = { 0.85f, 1.15f, 1.5f };

    private GoblinAI ai;
    private Transform player;

    private float weavePhase;
    private float cutTimer;

    private float dartTimer;
    private float dartCooldown;
    private Vector2 dartDirection;

    /// <summary>Cuánto multiplica la velocidad ahora mismo. Lo lee `GoblinAI`
    /// al armar su velocidad del cuadro.</summary>
    public float SpeedMultiplier => dartTimer > 0f ? DartSpeedBoost : 1f;

    public static void Ensure(GameObject enemy)
    {
        if (enemy == null || enemy.GetComponent<RatAgility>() != null) return;

        enemy.AddComponent<RatAgility>();
    }

    private void Awake()
    {
        ai = GetComponent<GoblinAI>();

        // Cada rata arranca con su propia fase, si no todas cruzan al mismo
        // tiempo y la camada entera se mueve como un banco de peces — que es
        // lo contrario de lo que esto busca.
        weavePhase = Random.Range(0f, Mathf.PI * 2f);

        cutTimer = Random.Range(MinCutInterval, MaxCutInterval);
        dartCooldown = Random.Range(MinDartCooldown, MaxDartCooldown);

        ApplyRoundSize();
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        weavePhase += WeaveHz * Mathf.PI * 2f * dt;

        cutTimer -= dt;
        if (cutTimer <= 0f)
        {
            cutTimer = Random.Range(MinCutInterval, MaxCutInterval);

            // El corte: un salto de fase cualquiera. Visto desde afuera, la
            // rata cambia de idea a mitad de camino.
            weavePhase += Random.Range(1f, 5f);
        }

        if (dartTimer > 0f)
        {
            dartTimer -= dt;
            return;
        }

        dartCooldown -= dt;
        if (dartCooldown > 0f) return;

        TryDart();
    }

    /// <summary>El escape: si el jugador está encima, sale para el costado.
    ///
    /// Se elige el costado COMPROBANDO LOS DOS, y de los dos se queda con uno
    /// que no sea pared. Una rata que se escapa contra una pared no se escapa:
    /// se queda temblando ahí, que es justo la impresión contraria a la que
    /// esto busca.</summary>
    private void TryDart()
    {
        if (player == null)
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found == null) return;

            player = found.transform;
        }

        Vector2 fromPlayer = (Vector2)transform.position - (Vector2)player.position;
        if (fromPlayer.magnitude > ScareDistance) return;

        Vector2 away = fromPlayer.normalized;
        Vector2 side = new Vector2(-away.y, away.x);

        // Mitad de costado y mitad hacia afuera: puro costado la deja a la
        // misma distancia y no se lee como huida.
        Vector2 first = (side + away).normalized;
        Vector2 second = (-side + away).normalized;

        if (Random.value < 0.5f)
        {
            Vector2 swap = first;
            first = second;
            second = swap;
        }

        dartDirection = IsClear(first) ? first : (IsClear(second) ? second : away);

        dartTimer = DartDuration;
        dartCooldown = DartDuration + Random.Range(MinDartCooldown, MaxDartCooldown);
    }

    /// <summary>Tuerce la dirección que `GoblinAI` ya decidió. Es el único
    /// punto por el que este componente toca el movimiento.</summary>
    public Vector2 Steer(Vector2 desired)
    {
        if (dartTimer > 0f) return dartDirection;

        if (desired.sqrMagnitude < 0.0001f) return desired;

        Vector2 side = new Vector2(-desired.y, desired.x);
        Vector2 woven = (desired + side * (Mathf.Sin(weavePhase) * WeaveAmount)).normalized;

        // Si el zigzag la manda contra una pared, ese cuadro va derecho. Es
        // mejor una rata que por un instante va recta que una que se traba.
        return IsClear(woven) ? woven : desired;
    }

    /// <summary>Si a un paso en esa dirección hay piso.</summary>
    private bool IsClear(Vector2 direction)
    {
        if (ai == null || ai.ObstacleTilemaps == null) return true;

        Vector2 ahead = (Vector2)transform.position + direction * 0.6f;

        return GridPathfinder.IsWalkableWorld(ahead, ai.ObstacleTilemaps);
    }

    /// <summary>El tamaño, sorteado dentro de un rango que sube con la ronda.
    ///
    /// Las grandes pegan más, y el daño sube con el MISMO número que el tamaño:
    /// así el jugador puede leer de un vistazo cuál le va a doler, sin que nadie
    /// se lo diga. Una rata grande que pegara igual que una chica sería una
    /// mentira visual.</summary>
    private void ApplyRoundSize()
    {
        if (ai == null) return;

        RoundManager rounds = FindObjectOfType<RoundManager>();
        int round = rounds != null ? rounds.CurrentRound : 1;

        // Ronda 1-3 sortea entre los dos chicos; de la 7 en adelante, entre los
        // dos grandes; en el medio, cualquiera.
        int lowest = round >= 7 ? 1 : 0;
        int highest = round <= 3 ? 1 : SizeSteps.Length - 1;

        float size = SizeSteps[Random.Range(lowest, highest + 1)];

        ai.ApplyBodyScale(size);
    }
}
