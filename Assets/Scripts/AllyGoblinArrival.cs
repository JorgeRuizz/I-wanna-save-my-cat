using UnityEngine;

/// <summary>
/// El goblin aliado que bajó por el agujero del tutorial y reaparece de tu
/// lado al empezar el piso 1.
///
/// ====================== QUE HAY QUE HACER PARA GANARLO ======================
///
/// Dos cosas, y las dos a propósito:
///
///   1. Convertir un goblin en aliado (Flecha de Luz).
///   2. Empujarlo con la daga hasta que caiga por el agujero del meteorito.
///
/// Las dos juntas y en ese orden. Un goblin que nunca fue aliado y se cae no
/// cuenta; un aliado que se cae por cualquier otra causa —una explosión, el
/// empujón de otro enemigo, el viento— tampoco. La condición la comprueba
/// `EnemyHoleFall`, que es donde se decide qué le pasa a un cuerpo que termina
/// dentro de un hueco.
///
/// Es un secreto y no una mecánica anunciada: nadie lo explica, y quien lo
/// encuentra es porque se le ocurrió que al aliado quizá también se lo podía
/// mandar abajo, igual que al Centro de Energía — que es justo la última cosa
/// que el tutorial enseña a hacer con la daga.
///
/// ====================== SE RECONSTRUYE, NO SE TRANSPORTA ======================
///
/// No viaja ningún GameObject entre el tutorial y el piso 1. No podría: son la
/// MISMA escena recargada (ver `TutorialLevel`), y una recarga destruye todo.
/// Lo que viaja es un bit (`TutorialProgress.AllyGoblinRescued`), y acá se
/// construye un goblin nuevo y se lo convierte.
///
/// ESO ES LO QUE EVITA LA ENTIDAD DUPLICADA. Con `DontDestroyOnLoad` habría
/// que arrastrar el cuerpo entero —IA, barra, collider, Rigidbody— a través de
/// una recarga, dejándolo parado en coordenadas del techo mientras el nivel
/// nuevo se talla debajo; y cualquier camino que ADEMÁS lo reconstruyera
/// dejaría dos. Reconstruyendo siempre, la cuenta no puede dar dos: este
/// componente existe una sola vez por carga de escena y pone exactamente uno.
/// </summary>
[DisallowMultipleComponent]
public class AllyGoblinArrival : MonoBehaviour
{
    /// <summary>A qué distancia del jugador aparece. Cerca, porque la gracia
    /// es que el jugador lo vea llegar y entienda que es el suyo; no encima,
    /// porque nacer dentro del cuerpo del jugador se lee como un error.</summary>
    private const float SpawnDistance = 2.2f;

    /// <summary>Hasta que distancia se considera que el Centro bajo CON el
    /// jugador. Mas lejos que esto ya no estan juntos y plantar al aliado
    /// entre los dos lo dejaria en medio de la nada.</summary>
    private const float CenterTogetherRange = 6f;

    /// <summary>Cuánto se espera antes de ponerlo. El nivel se genera en el
    /// `Start` del generador y el jugador se coloca ahí mismo: sin esperar un
    /// cuadro, este componente buscaría un jugador que todavía está en las
    /// coordenadas de la escena sin generar.</summary>
    private const float SpawnDelay = 0.6f;

    private float timer = SpawnDelay;
    private bool done;

    /// <summary>Se instala al arrancar y en cada carga de escena, igual que
    /// `SpiderSpawner` y `SlimeSpawner` — y por el mismo motivo documentado
    /// allá: `RuntimeInitializeOnLoadMethod` corre una sola vez por sesión y
    /// este juego recarga la escena para cambiar de nivel, para morir y para
    /// reintentar.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        InstallNow();

        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene,
        UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        InstallNow();
    }

    private static void InstallNow()
    {
        if (!ShouldArrive()) return;
        if (FindObjectOfType<AllyGoblinArrival>() != null) return;

        GameObject obj = new GameObject("LlegadaDelGoblinAliado");
        obj.AddComponent<AllyGoblinArrival>();
    }

    /// <summary>Las tres condiciones para que aparezca, juntas.
    ///
    /// EL PISO 1 Y NADA MÁS. El goblin se tiró por el agujero del techo, así
    /// que llega al piso que hay justo debajo. Ponerlo también en el 2 o en el
    /// 5 lo convertiría en un compañero permanente, que es otra cosa —y una
    /// mucho más grande— que la que se pidió.</summary>
    private static bool ShouldArrive()
    {
        if (!TutorialProgress.AllyGoblinRescued) return false;

        // Mientras el tutorial siga activo estamos en el techo, no en el piso 1.
        if (TutorialLevel.IsActive) return false;

        return ChakraProgress.FurthestLevelCleared == 0;
    }

    private void Update()
    {
        if (done) return;

        // ====================== NO SE MUEVE HASTA QUE EMPIECE LA PARTIDA ======================
        //
        // El aliado llegaba a los 0.6 segundos de caer, o sea mientras la
        // camara todavia esta acomodandose y el cartel de dificultad sigue
        // en pantalla. Se lo veia aparecer y arrancar a caminar antes de que
        // el jugador hubiera elegido nada — se leia como un bicho que se
        // colo, no como alguien que bajo CON el.
        //
        // Ahora espera a `GameDifficulty.HasChosen`. Es la senial correcta y
        // no un segundo temporizador: marca exactamente el momento en que la
        // partida empieza a correr, asi que el aliado aparece justo cuando
        // hay algo que hacer y la camara ya esta donde tiene que estar.
        if (!GameDifficulty.HasChosen) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        done = true;

        Spawn();

        // Ya cumplió: el objeto se va. Dejarlo vivo sería dejar un `Update`
        // corriendo toda la partida para no hacer nada.
        Destroy(gameObject);
    }

    private void Spawn()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null) return;

        GoblinAI prefab = WaveManager.FindPrefabForType("goblin");
        if (prefab == null) return;

        // ====================== BAJO CON LOS DOS, NO SOLO CON EL JUGADOR ======================
        //
        // Nacia en un angulo al azar alrededor del jugador, asi que la mitad
        // de las veces salia del lado contrario al Centro — y lo que hay que
        // contar es que los TRES bajaron juntos por el mismo agujero.
        //
        // Ahora nace al lado del punto medio entre los dos. Con el Centro
        // lejos o inexistente se cae al comportamiento de antes, que sigue
        // siendo correcto: junto al jugador.
        Vector2 player = playerObj.transform.position;
        Vector2 anchor = player;

        EnergyCenterEffects center = FindObjectOfType<EnergyCenterEffects>();

        if (center != null && center.IsAlive
            && Vector2.Distance(center.transform.position, player) <= CenterTogetherRange)
        {
            anchor = Vector2.Lerp(player, center.transform.position, 0.5f);
        }

        float angle = Random.Range(0f, Mathf.PI * 2f);
        Vector2 raw = anchor + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * SpawnDistance;

        GoblinAI ally = Instantiate(prefab, new Vector3(raw.x, raw.y, 0f),
            Quaternion.identity);
        if (ally == null) return;

        // UN LUGAR QUE SEA PISO DE VERDAD. Se usa el mismo juez que todo el
        // resto del juego, y se le preguntan al clon las tilemaps que mira su
        // propio pathfinding en vez de buscarlas de nuevo por nombre: asi el
        // aliado no puede aparecer dentro de una pared ni sobre un hueco, y no
        // hay una segunda forma de preguntar que es piso.
        Vector2 where = raw;

        if (ally.ObstacleTilemaps != null)
        {
            where = GridPathfinder.FindNearestWalkable(raw, ally.ObstacleTilemaps, 8);
            ally.transform.position = new Vector3(where.x, where.y, 0f);
        }

        // Su punto de retirada es donde nacio: no vino de ninguna Grieta.
        ally.SetSpawnPoint(where);

        // El vigilante de atascos, igual que cualquier otro enemigo puesto por
        // codigo (ver `WaveManager.RegisterSpawnedEnemy`).
        if (ally.GetComponent<EnemyStuckWatchdog>() == null)
        {
            ally.gameObject.AddComponent<EnemyStuckWatchdog>();
        }

        // Y LO QUE LO HACE EL: la conversion. Es la misma llamada que usa la
        // Flecha de Luz, asi que llega con exactamente las mismas
        // estadisticas, el mismo color de barra y el mismo bando que tenia
        // arriba — sin reimplementar nada de lo que significa "ser aliado".
        ally.ConvertToAlly();

        ally.name = "Goblin Aliado (del tutorial)";

        // NO SE DA DE ALTA EN LA OLEADA. No es un enemigo de la ronda, y
        // meterlo en `activeGoblins` dejaria la ronda esperando a que muera
        // alguien que pelea de tu lado. Es el mismo criterio que la Arania y
        // los slimes, que tampoco se dan de alta.
    }
}
