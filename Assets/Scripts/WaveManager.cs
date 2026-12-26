using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Tilemaps;

/// <summary>Una entrada del "roster" de tipos de enemigo que este WaveManager
/// sabe spawnear — se asigna UNA sola vez acá (no por ronda), y las rondas
/// (ver RoundManager.EnemyGroupConfig) lo referencian por "Id" para decir
/// cuántos de ESTE tipo quieren y con qué stats/intervalo. Agregar un tipo de
/// enemigo nuevo a futuro es sumar una fila acá con su Prefab — nada más hay
/// que tocar en código para que las rondas ya puedan usarlo.</summary>
[System.Serializable]
public class EnemyTypeDefinition
{
    public string id;
    public GoblinAI prefab;
}

public class WaveManager : MonoBehaviour
{
    [Tooltip("Todos los tipos de enemigo que este juego sabe spawnear, cada uno con su Id (ej. \"goblin\", \"snake\") y su Prefab — los grupos de cada ronda (ver RoundManager) referencian un tipo por Id, no por Prefab directo, así el Prefab de cada tipo se asigna una sola vez acá en vez de repetirlo en cada ronda.")]
    [SerializeField] private EnemyTypeDefinition[] enemyTypes;

    [Tooltip("Respaldo de la Tortuga, horneado SOLO. No se edita a mano. Existe porque su referencia en Enemy Types se viene revirtiendo sola a vacía (ver PLAN.md) y hasta ahora el hueco lo tapaba un AssetDatabase que NO existe en un build — o sea que en el juego compilado las Tortugas simplemente nunca aparecían, en silencio. Serializándola acá, el build la trae adentro.")]
    [SerializeField] private GoblinAI bakedTurtlePrefab;
    [Tooltip("Antes eran Transform sueltos e invisibles — ahora son Grietas físicas y rompibles (ver SpawnPointObjective) con su propia vida. SpawnOne elige al azar solo entre las que sigan vivas (IsAlive), así que a medida que el jugador las va rompiendo, los enemigos que falten por salir se concentran en las que quedan en vez de seguir saliendo de una que ya se cerró.")]
    [SerializeField] private SpawnPointObjective[] spawnPoints;

    /// <summary>Usado por `ProceduralLevelGenerator` — las Grietas de un
    /// nivel procedural no existen todavía al diseñar la escena, así que no
    /// se pueden precablear a mano en el Inspector como este array. El
    /// generador las crea en runtime y las inyecta acá apenas están listas
    /// (o pasa un array vacío mientras todavía no hay ninguna, para que
    /// SpawnOne/GetRandomAliveSpawnPoint simplemente no tengan de dónde
    /// sacar enemigos en vez de usar las Grietas viejas de un mapa
    /// anterior).</summary>
    public void SetSpawnPoints(SpawnPointObjective[] newSpawnPoints)
    {
        spawnPoints = newSpawnPoints;
    }

    public UnityEvent OnWaveCleared = new UnityEvent();

    private readonly List<Health> activeGoblins = new List<Health>();
    private readonly Dictionary<Health, int> lastKnownHealth = new Dictionary<Health, int>();
    private int spawningGroupsRemaining;
    private bool currentIsAssaultRound;
    private EnemyGroupConfig[] currentWaveGroups;

    /// <summary>Vida total de todos los enemigos que van a salir esta ronda
    /// (sumada entre TODOS los grupos/tipos configurados), calculada al
    /// arrancar la ronda y ajustada si la dificultad se elige después durante
    /// la presentación del nivel — no cambia mientras dura la ronda.</summary>
    public int RoundTotalEnemyHealth { get; private set; }

    /// <summary>Cuánta de esa vida total ya se le sacó a los enemigos de esta
    /// ronda — daño REAL aplicado (ya recortado a lo que le quedaba a cada
    /// uno, nunca cuenta de más por un golpe que remató con exceso), sumado
    /// en vivo a medida que reciben golpes, no solo cuando mueren. Llega
    /// exactamente a RoundTotalEnemyHealth cuando se limpia la ronda entera.</summary>
    public int DamageDealtThisRound { get; private set; }

    /// <summary>True mientras esta ronda todavía esté generando enemigos o
    /// mientras siga habiendo alguno vivo — usado por
    /// `RoundManager.ResumeRounds()` para decidir si hace falta arrancar una
    /// oleada nueva o si ya hay una corriendo y alcanza con destrabar la
    /// pausa (ver ahí el detalle del bug que esto evita).</summary>
    public bool IsWaveActive => spawningGroupsRemaining > 0 || activeGoblins.Count > 0;

    /// <summary>El prefab de un tipo de enemigo, para quien lo necesite desde
    /// afuera del sistema de oleadas.
    ///
    /// La usa el tutorial del techo, que pone sus tres enemigos A MANO en
    /// posiciones fijas en vez de pedirle una oleada al sistema. Es a proposito:
    /// una oleada elige cuantos, cuando y desde donde, y lo que el tutorial
    /// necesita es exactamente lo contrario — uno, despues otro, despues otro,
    /// con tiempo de sobra en el medio para que el jugador entienda que esta
    /// pasando.</summary>
    public static GoblinAI FindPrefabForType(string enemyTypeId)
    {
        WaveManager manager = FindObjectOfType<WaveManager>();
        return manager != null ? manager.GetPrefabForType(enemyTypeId) : null;
    }

    private GoblinAI GetPrefabForType(string enemyTypeId)
    {
        if (enemyTypes != null)
        {
            foreach (EnemyTypeDefinition type in enemyTypes)
            {
                if (type != null && type.id == enemyTypeId && type.prefab != null) return type.prefab;
            }
        }

        // Red de seguridad para la Tortuga: su referencia en Enemy Types se
        // viene revirtiendo sola a vacía en esta escena por una causa todavía
        // sin confirmar (ver PLAN.md). Antes esto se tapaba con un
        // AssetDatabase adentro de un #if UNITY_EDITOR — que arreglaba el
        // Editor y NO el build, donde las Tortugas no salían nunca sin que
        // nada lo avisara. Ahora sale de un campo serializado, que sí viaja
        // en el build.
        if (enemyTypeId == "turtle" && bakedTurtlePrefab != null) return bakedTurtlePrefab;

        return null;
    }

#if UNITY_EDITOR
    /// <summary>Hornea el respaldo de la Tortuga leyendo su Prefab. Corre
    /// solo en el Editor, así que alcanza con abrir la escena y guardarla
    /// para que el build quede con la referencia adentro.</summary>
    private void OnValidate()
    {
        if (bakedTurtlePrefab != null) return;

        bakedTurtlePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GoblinAI>(
            "Assets/prefabs/enemies/Turtle.prefab");

        if (bakedTurtlePrefab != null) UnityEditor.EditorUtility.SetDirty(this);
    }
#endif

    /// <summary>Llamado por RoundManager al arrancar cada ronda — un grupo
    /// por tipo de enemigo que esa ronda quiera mezclar (ej. Goblins +
    /// Serpientes), cada uno con su propia cantidad, intervalo de spawn y
    /// stats. Todos los grupos spawnean EN PARALELO (una corrutina propia
    /// cada uno) para que los tipos se vayan mezclando en el tiempo en vez de
    /// salir todos los Goblins primero y recién después las Serpientes.</summary>
    public void StartWave(EnemyGroupConfig[] groups)
    {
        // A quién viene buscando la horda de verdad. Es la mitad de la escolta,
        // y se entiende sola viendo a los goblins ignorar al jugador e ir
        // derecho al Centro.
        CenterVoice.TellHorde();

        if (spawningGroupsRemaining > 0) return;

        DamageDealtThisRound = 0;
        lastKnownHealth.Clear();

        currentWaveGroups = groups;
        RefreshRoundTotalEnemyHealth();

        if (groups == null || groups.Length == 0)
        {
            CheckWaveCleared();
            return;
        }

        spawningGroupsRemaining = groups.Length;
        foreach (EnemyGroupConfig group in groups)
        {
            StartCoroutine(SpawnGroupRoutine(group));
        }
    }

    /// <summary>Vuelve a calcular el total cuando se elige la dificultad.
    /// Las rondas pueden arrancar durante la presentación del nivel, antes de
    /// que el jugador confirme esa elección.</summary>
    public void RefreshRoundTotalEnemyHealth()
    {
        RoundTotalEnemyHealth = 0;
        if (currentWaveGroups != null)
        {
            foreach (EnemyGroupConfig group in currentWaveGroups)
            {
                if (group == null) continue;
                int configuredHealth = group.stats != null ? group.stats.maxHealth : 0;
                int perHealth = Mathf.RoundToInt(configuredHealth * GameDifficulty.EnemyHealthMultiplier);
                perHealth = GameDifficulty.ScaleInt(perHealth);

                // Y el peso del piso, que es el mismo que `GoblinAI` le pone a
                // cada enemigo al nacer (ver `FloorProgression`). Sin esto, en
                // el piso 2 la barra de la ronda arrancaba contando menos vida
                // de la que hay de verdad y se llenaba antes de tiempo.
                perHealth = FloorProgression.ScaleInt(perHealth);
                RoundTotalEnemyHealth += Mathf.Max(0, group.count) * Mathf.Max(0, perHealth);
            }
        }

        // `SetMaxHealth` al aplicar la dificultad llena la vida y dispara el
        // evento que normalmente cuenta daño. Rebasamos el punto de partida
        // de los enemigos vivos para que ese reajuste de balance no avance la
        // barra de progreso como si el jugador les hubiera pegado.
        foreach (Health health in activeGoblins)
        {
            if (health != null) lastKnownHealth[health] = health.CurrentHealth;
        }
    }

    /// <summary>Ronda de Asalto (ver RoundManager) — todos los enemigos que se
    /// spawneen mientras esto esté en true van a ignorar al jugador y a ir
    /// derecho a los centros de energía (ver GoblinAI.SetAssaultMode).</summary>
    public void SetAssaultRound(bool isAssault)
    {
        currentIsAssaultRound = isAssault;
    }

    public void ClearWave()
    {
        StopAllCoroutines();
        spawningGroupsRemaining = 0;

        foreach (Health health in activeGoblins)
        {
            if (health != null) Destroy(health.gameObject);
        }

        activeGoblins.Clear();
    }

    public void RetreatAll()
    {
        StopAllCoroutines();
        spawningGroupsRemaining = 0;

        foreach (Health health in activeGoblins)
        {
            if (health == null) continue;

            GoblinAI goblin = health.GetComponent<GoblinAI>();
            if (goblin != null) goblin.BeginRetreat();
        }
    }

    public void ResumeRetreat()
    {
        foreach (Health health in activeGoblins)
        {
            if (health == null) continue;

            GoblinAI goblin = health.GetComponent<GoblinAI>();
            if (goblin != null) goblin.CancelRetreat();
        }
    }

    /// <summary>
    /// Debug: corta el spawneo, elimina a todos los enemigos vivos de la ronda
    /// actual y dispara OnWaveCleared como si la hubieras limpiado de verdad,
    /// para que RoundManager avance a la siguiente ronda con su flujo normal.
    /// </summary>
    public void ForceCompleteWave()
    {
        StopAllCoroutines();
        spawningGroupsRemaining = 0;

        foreach (Health health in activeGoblins)
        {
            if (health != null) Destroy(health.gameObject);
        }

        activeGoblins.Clear();

        OnWaveCleared?.Invoke();
    }

    private IEnumerator SpawnGroupRoutine(EnemyGroupConfig group)
    {
        if (group == null)
        {
            spawningGroupsRemaining--;
            CheckWaveCleared();
            yield break;
        }

        GoblinAI prefab = GetPrefabForType(group.enemyTypeId);
        if (prefab == null)
        {
            Debug.LogWarning($"WaveManager: no encontré ningún Enemy Type con Id \"{group.enemyTypeId}\" (revisá Enemy Types acá, y que el Enemy Type Id de este grupo en RoundManager coincida exacto).", this);
        }
        else if (spawnPoints != null && spawnPoints.Length > 0)
        {
            for (int i = 0; i < group.count; i++)
            {
                SpawnOne(prefab, group.stats);
                float wait = Random.Range(group.minSpawnInterval, group.maxSpawnInterval);
                yield return new WaitForSeconds(wait);
            }
        }

        spawningGroupsRemaining--;
        CheckWaveCleared();
    }

    /// <summary>Elige al azar solo entre las Grietas que todavía sigan vivas
    /// (rotas, ya no cuentan — ver SpawnPointObjective.IsAlive) — null si en
    /// este preciso instante no queda ninguna (una vez que se rompen todas,
    /// ya no hay de dónde sacar más enemigos — ver LevelExitController, que
    /// justo por eso pausa el loop de rondas en ese momento).</summary>
    private SpawnPointObjective GetRandomAliveSpawnPoint()
    {
        if (spawnPoints == null || spawnPoints.Length == 0) return null;

        List<SpawnPointObjective> alive = new List<SpawnPointObjective>(spawnPoints.Length);
        foreach (SpawnPointObjective point in spawnPoints)
        {
            if (point != null && point.IsAlive) alive.Add(point);
        }

        return alive.Count > 0 ? alive[Random.Range(0, alive.Count)] : null;
    }

    /// <summary>Todas las posiciones de Grietas vivas ahora mismo — usado por
    /// GoblinAI cuando un enemigo retirándose no puede llegar a SU propia
    /// Grieta (sellada por Barricadas) y necesita otro spawn disponible al
    /// que volver en su lugar (ver GoblinAI.RecomputeRetreatPath).</summary>
    public List<Vector2> GetAliveSpawnPositions()
    {
        List<Vector2> positions = new List<Vector2>();
        if (spawnPoints == null) return positions;

        foreach (SpawnPointObjective point in spawnPoints)
        {
            if (point != null && point.IsAlive) positions.Add(point.transform.position);
        }

        return positions;
    }

    private Tilemap[] obstacleTilemaps;

    /// <summary>Mismos 3 Tilemaps que busca `GoblinAI` por nombre (ver ahí) —
    /// se resuelven acá también, una sola vez, para poder corregir la
    /// posición de spawn ANTES de instanciar (ver SpawnOne) en vez de dejar
    /// que el enemigo nazca encima de una pared y recién se dé cuenta después
    /// de arrancar su propio Awake/Start.</summary>
    private Tilemap[] GetObstacleTilemaps()
    {
        if (obstacleTilemaps != null) return obstacleTilemaps;

        Tilemap walls = GameObject.Find("Tilemap")?.GetComponent<Tilemap>();
        Tilemap objects = GameObject.Find("Objects")?.GetComponent<Tilemap>();
        Tilemap holes = GameObject.Find("Tilemap - Holes")?.GetComponent<Tilemap>();

        obstacleTilemaps = new[] { walls, objects, holes };
        return obstacleTilemaps;
    }

    private void SpawnOne(GoblinAI prefab, EnemyStatOverride stats)
    {
        SpawnPointObjective point = GetRandomAliveSpawnPoint();
        if (point == null) return;

        Vector2 spawnPos = point.transform.position;
        Tilemap[] tilemaps = GetObstacleTilemaps();
        if (!GridPathfinder.IsWalkableWorld(spawnPos, tilemaps))
        {
            // La Grieta quedó pegada a una pared/objeto — en vez de nacer
            // encima, se busca la celda caminable más cercana (mismo
            // mecanismo que usa GoblinAI para "rescatar" a un enemigo que un
            // Vórtice dejó fuera del piso jugable, ver GridPathfinder.
            // FindNearestWalkable).
            spawnPos = GridPathfinder.FindNearestWalkable(spawnPos, tilemaps, 8);
        }

        GoblinAI goblin = Instantiate(prefab, spawnPos, Quaternion.identity);

        // Efecto de aparición (nace diminuto, sale disparado y aterriza a
        // tamaño normal cerca de la Grieta) — a pedido del usuario, para que
        // no parezca que nace de la nada parado en el piso. Deja al
        // GoblinAI desactivado durante el vuelo, así que todo lo de abajo
        // (SetSpawnPoint, ApplyStatOverride, etc.) son simples asignaciones
        // de campos que no dependen de que esté corriendo su Update.
        goblin.gameObject.AddComponent<EnemySpawnLaunch>().Setup(tilemaps);

        // Se recuerdan para poder repetir este mismo enemigo si suben refuerzos
        // por una escalera (ver TrySpawnLadderReinforcement). Guardar el último
        // usado, y no mirar la configuración de la ronda, es lo que hace que un
        // refuerzo siempre salga con la vida y el daño de la ronda en curso sin
        // tener que entender nada de grupos ni de corrutinas.
        lastSpawnedPrefab = prefab;
        lastSpawnedStats = stats;

        RegisterSpawnedEnemy(goblin, stats, point.transform.position, point);
    }

    private GoblinAI lastSpawnedPrefab;
    private EnemyStatOverride lastSpawnedStats;

    /// <summary>Un refuerzo SUBIENDO por la escalera de un hueco (ver
    /// `LadderSpawns`). Devuelve false —y no pasa nada— si no hay de dónde
    /// sacar un enemigo todavía o si ya no queda ninguna Grieta viva.
    ///
    /// LO DE LAS GRIETAS NO ES UN DETALLE: una vez rotas todas, el nivel entra
    /// en su fase final (ver `LevelExitController`, que justo ahí pausa el loop
    /// de rondas). Si las escaleras siguieran mandando gente, el jugador no
    /// podría terminar nunca de limpiar y la fase final se volvería una pelea
    /// infinita. Las escaleras son refuerzos DE las Grietas: sin Grietas, no
    /// hay quién mande a nadie.
    ///
    /// El refuerzo se cuenta como parte de la oleada igual que cualquier otro
    /// enemigo. Es a propósito: así se limpia solo con `RetreatAll`/`ClearWave`
    /// al morir o al reintentar, en vez de quedar suelto acumulándose entre
    /// rondas.</summary>
    public bool TrySpawnLadderReinforcement(Vector2 ladderPosition)
    {
        if (lastSpawnedPrefab == null) return false;

        SpawnPointObjective rift = GetRandomAliveSpawnPoint();
        if (rift == null) return false;

        Tilemap[] tilemaps = GetObstacleTilemaps();

        GoblinAI goblin = Instantiate(lastSpawnedPrefab, ladderPosition, Quaternion.identity);
        goblin.gameObject.AddComponent<EnemySpawnLaunch>().SetupClimb(tilemaps, LadderClimbHeight);

        // El punto de retirada es una Grieta y no la escalera: un enemigo
        // retirándose necesita un destino CAMINABLE, y la escalera es la boca
        // de un hueco.
        RegisterSpawnedEnemy(goblin, lastSpawnedStats, rift.transform.position, rift);

        return true;
    }

    /// <summary>Cuántas celdas sube el refuerzo antes de pararse. Una: la
    /// escalera está en el borde de arriba del hueco, así que el piso firme es
    /// la celda de encima.</summary>
    private const float LadderClimbHeight = 1f;

    /// <summary>Todo lo que hay que hacerle a un enemigo recién instanciado,
    /// venga de una Grieta o de una escalera: sus stats de la ronda, el
    /// vigilante de atascos y el alta en la oleada.</summary>
    private void RegisterSpawnedEnemy(GoblinAI goblin, EnemyStatOverride stats,
        Vector2 retreatPoint, SpawnPointObjective sourceRift)
    {
        goblin.SetSpawnPoint(retreatPoint);
        goblin.SetAssaultMode(currentIsAssaultRound);

        if (stats != null)
        {
            IEnemyStatOverride overridable = goblin.GetComponent<IEnemyStatOverride>();
            overridable?.ApplyStatOverride(stats);
        }

        RiftSpawnedEnemyTension.Attach(goblin.gameObject, sourceRift);

        // Vigilante de atascos (ver `EnemyStuckWatchdog`): una oleada solo se
        // da por limpia cuando mueren TODOS, así que un solo enemigo trabado
        // deja la ronda colgada para siempre. Va por código y no en el Prefab
        // para que lo tengan todos los tipos de enemigo sin tener que
        // acordarse de agregarlo en cada uno.
        if (goblin.GetComponent<EnemyStuckWatchdog>() == null) goblin.gameObject.AddComponent<EnemyStuckWatchdog>();

        Health health = goblin.GetComponent<Health>();
        if (health == null) return;

        activeGoblins.Add(health);

        // Se guarda DESPUÉS de ApplyStatOverride, así que ya refleja la vida de
        // este enemigo para la ronda actual, no el default del prefab.
        lastKnownHealth[health] = health.CurrentHealth;

        health.OnHealthChanged.AddListener((current, max) => HandleGoblinHealthChanged(health, current));
        health.OnDied.AddListener(() => HandleGoblinDied(health));
    }

    /// <summary>Suma solo la diferencia REAL desde el último valor visto
    /// (no el "amount" crudo del golpe) — así un golpe que remata con mucho
    /// exceso de daño no hace que la barra de progreso se pase de la vida
    /// real que tenía ese enemigo.</summary>
    private void HandleGoblinHealthChanged(Health health, int currentHealth)
    {
        if (!lastKnownHealth.TryGetValue(health, out int previous)) previous = currentHealth;

        int delta = previous - currentHealth;
        if (delta > 0) DamageDealtThisRound += delta;

        lastKnownHealth[health] = currentHealth;
    }

    private void HandleGoblinDied(Health health)
    {
        activeGoblins.Remove(health);
        lastKnownHealth.Remove(health);
        CheckWaveCleared();
    }

    /// <summary>Saca de la lista a los enemigos cuyo GameObject ya no existe.
    ///
    /// Es la segunda forma —independiente de la de los enemigos trabados— por
    /// la que una ronda se puede colgar: `activeGoblins` solo se limpia en
    /// `HandleGoblinDied`, que cuelga del evento OnDied del Health. Si un
    /// enemigo desaparece SIN morir (lo destruye otro sistema, se descarga
    /// con algo, lo que sea), ese evento nunca llega y la lista se queda para
    /// siempre con una referencia a un objeto destruido. `Count` nunca baja a
    /// cero y la oleada no termina jamás.
    ///
    /// La comparación con null es contra `Health`, que deriva de
    /// UnityEngine.Object, así que la sobrecarga de == de Unity detecta bien
    /// los objetos ya destruidos.</summary>
    private void PurgeMissingGoblins()
    {
        for (int i = activeGoblins.Count - 1; i >= 0; i--)
        {
            Health entry = activeGoblins[i];

            // UN ALIADO CONVERTIDO TAMPOCO CUENTA, y esta es la tercera forma
            // por la que una ronda se colgaba. Un enemigo tocado por una Flecha
            // de Luz cambia de bando y se pone a pelear del lado del jugador:
            // no se muere, asi que su `OnDied` nunca llega, asi que seguia
            // contando como enemigo vivo de la oleada y la ronda no terminaba
            // nunca. Para la cuenta de la oleada, convertirlo vale lo mismo que
            // matarlo — en los dos casos deja de haber un enemigo.
            if (entry != null && !IsConvertedAlly(entry)) continue;

            lastKnownHealth.Remove(entry);
            activeGoblins.RemoveAt(i);
        }
    }

    private static bool IsConvertedAlly(Health health)
    {
        GoblinAI goblin = health.GetComponent<GoblinAI>();
        return goblin != null && goblin.IsConvertedAlly;
    }

    private void Update()
    {
        if (!IsWaveActive) return;

        purgeTimer -= Time.deltaTime;
        if (purgeTimer > 0f) return;

        purgeTimer = PurgeInterval;

        int before = activeGoblins.Count;
        PurgeMissingGoblins();

        // Solo se vuelve a chequear si de verdad se limpió algo: si no,
        // `CheckWaveCleared` dispararía su evento cada vez que la lista esté
        // vacía por motivos normales.
        if (activeGoblins.Count != before) CheckWaveCleared();
    }

    /// <summary>Cada cuánto se barre la lista buscando referencias muertas. No
    /// hace falta que sea rápido: es una red de seguridad, no un mecanismo de
    /// juego.</summary>
    private const float PurgeInterval = 1.5f;

    private float purgeTimer = PurgeInterval;

    private void CheckWaveCleared()
    {
        PurgeMissingGoblins();

        if (spawningGroupsRemaining <= 0 && activeGoblins.Count == 0)
        {
            OnWaveCleared?.Invoke();
            Debug.Log("Oleada eliminada.");
        }
    }
}
