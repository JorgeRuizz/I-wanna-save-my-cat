using UnityEngine;

/// <summary>
/// El reloj que saca slimes de los huecos con escalera, y la fabrica de las
/// mitades cuando uno se parte.
///
/// ====================== POR QUE ESTA SEPARADO DEL RELOJ DE REFUERZOS ======================
///
/// `LadderReinforcements` ya es un reloj que saca enemigos por las escaleras, y
/// la tentacion es colgar los slimes de ahi. No se hizo, y es a proposito:
///
///   - Ese reloj manda REFUERZOS DE LAS GRIETAS, y por eso se apaga cuando no
///     queda ninguna viva (si no, la fase final del nivel seria infinita). Los
///     slimes no son refuerzos de nadie: salen del piso, y el encargo pide que
///     puedan aparecer "durante cualquier ronda".
///   - Ese reloj da de alta a sus enemigos en la oleada. Un slime no puede
///     estar en esa cuenta — ver el comentario de `Slime`.
///   - Y su ritmo esta ajustado para "un par de enemigos por minuto". El de los
///     slimes depende de la dificultad y es mucho mas rapido en Dificil.
///
/// Tres reglas distintas en un solo reloj es un reloj con tres banderas
/// adentro. Dos relojes que comparten la LISTA DE HUECOS (`LadderSpawns`) —que
/// es lo que de verdad hay que compartir para que el jugador aprenda de donde
/// salen las cosas— son dos cosas simples.
/// </summary>
[DisallowMultipleComponent]
public class SlimeSpawner : MonoBehaviour
{
    /// <summary>Cada cuanto se intenta sacar un slime, segun la dificultad.
    ///
    /// LOS TRES RITMOS SON EL PEDIDO LITERAL. En Facil "pocos slimes y respawns
    /// poco frecuentes"; en Normal "una cantidad moderada"; en Dificil
    /// "considerablemente mas frecuente, haciendo que puedan volverse tediosos
    /// por su cantidad, pero sin llegar a ser exagerados".
    ///
    /// Y el ritmo es solo la mitad de la cuenta: en Dificil cada slime trae
    /// ademas mas divisiones (ver `Slime.TierRangeFor`), asi que la cantidad de
    /// cuerpos crece por los dos lados a la vez. Por eso el intervalo de
    /// Dificil no necesita ser extremo para que se note.</summary>
    private static Vector2 IntervalRange
    {
        get
        {
            switch (GameDifficulty.Current)
            {
                case DifficultyLevel.Dificil: return new Vector2(7f, 14f);
                case DifficultyLevel.Facil: return new Vector2(30f, 55f);
                default: return new Vector2(16f, 28f);
            }
        }
    }

    /// <summary>Cuantos salen por tanda. En Dificil de a dos de vez en cuando,
    /// que es lo que convierte "mas seguido" en "muchos".</summary>
    private static int RollCount()
    {
        if (GameDifficulty.Current != DifficultyLevel.Dificil) return 1;

        return Random.value < 0.35f ? 2 : 1;
    }

    /// <summary>Ni encima del jugador ni del otro lado del mapa: lo mismo que
    /// piden los refuerzos y la Arania, y por los mismos dos motivos (una
    /// emboscada injusta de un lado, un enemigo que nadie ve del otro).</summary>
    /// <summary>Con cuanta probabilidad un slime cargado suelta parte de lo
    /// que lleva al partirse. Ver el bloque de la division.</summary>
    private const float IndivisibleDropChance = 0.3f;

    /// <summary>Y que parte suelta: un tercio.</summary>
    private const float IndivisibleDropFraction = 1f / 3f;

    private const float MinPlayerDistance = 5f;
    private const float MaxPlayerDistance = 18f;

    /// <summary>Cuantas celdas sube antes de pararse. Una: la escalera esta en
    /// el borde de arriba del hueco, asi que el piso firme es la celda de
    /// encima. Mismo numero que `WaveManager.LadderClimbHeight`.</summary>
    private const float ClimbHeight = 1f;

    private static Transform player;

    private float timer;

    /// <summary>Se instala al arrancar Y EN CADA CARGA DE ESCENA.
    ///
    /// Lo segundo no es un detalle: `RuntimeInitializeOnLoadMethod` corre una
    /// sola vez por sesion, y este juego tiene UNA escena que se recarga entera
    /// para cambiar de nivel, para morir y para reintentar. Sin el engache a
    /// `sceneLoaded`, el objeto creado al arrancar se destruye en la primera
    /// recarga y no lo vuelve a crear nadie — que es el bug que ya se habia
    /// cometido con `SpiderSpawner` y esta documentado alla.</summary>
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
        // Los estaticos sobreviven a la recarga; el jugador al que apuntaban, no.
        player = null;

        // Y la cuenta de slimes vivos tampoco puede arrastrarse: los cuerpos
        // del nivel anterior ya no existen. `OnDestroy` de cada uno la baja al
        // descargar la escena, pero esto es el cinturon — si alguno se fuera
        // sin pasar por ahi, el tope quedaria tapado para siempre y no saldria
        // ningun slime nunca mas.
        Slime.ResetAliveCount();

        if (FindObjectOfType<SlimeSpawner>() != null) return;

        GameObject obj = new GameObject("SlimeSpawner");
        obj.AddComponent<SlimeSpawner>();
    }

    private void Awake()
    {
        Vector2 range = IntervalRange;
        timer = Random.Range(range.x, range.y);
    }

    private void Update()
    {
        // En el tutorial no. El techo es una secuencia guionada y un slime
        // suelto no ensenia nada — mismo criterio que la Arania, y se pregunta
        // aca y no al instalar porque el techo y el nivel 1 son la misma
        // escena separadas por un flag.
        if (TutorialLevel.IsActive) return;

        if (LadderSpawns.Count == 0) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        Vector2 range = IntervalRange;
        timer = Random.Range(range.x, range.y);

        // EL TOPE FRENA LA APARICION, NO LA DIVISION. Ver el comentario de
        // `Slime.MaxAlive`.
        if (!Slime.HasRoomForMore) return;

        int count = RollCount();

        for (int i = 0; i < count; i++)
        {
            if (!Slime.HasRoomForMore) return;
            if (!TrySpawnFromLadder()) return;
        }
    }

    /// <summary>En que ronda va la partida. 1 si todavia no hay quien lleve la
    /// cuenta, igual que la Arania — asi, sin `RoundManager`, los slimes salen
    /// del tamanio mas chico en vez de no salir.</summary>
    private static int CurrentRound()
    {
        RoundManager rounds = FindObjectOfType<RoundManager>();
        return rounds != null ? rounds.CurrentRound : 1;
    }

    private bool TrySpawnFromLadder()
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj == null) return false;

            player = playerObj.transform;
        }

        Vector2 hole;
        if (!LadderSpawns.TryPickNear(player.position, MinPlayerDistance,
                MaxPlayerDistance, out hole))
        {
            return false;
        }

        GoblinAI prefab = WaveManager.FindPrefabForType("goblin");
        if (prefab == null) return false;

        int maxHealth = Slime.RollSpawnHealth(CurrentRound(), GameDifficulty.Current);

        GoblinAI body = Instantiate(prefab, new Vector3(hole.x, hole.y, 0f),
            Quaternion.identity);
        if (body == null) return false;

        // EL GOLPE BASE SE LEE DEL CLON ANTES DE TOCARLO. Es de donde sale el
        // linaje entero: las mitades escalan sobre ESTE numero y no sobre el ya
        // escalado de su padre (ver `Slime.baseMinDamage`). Y como se lee
        // despues del `Instantiate`, la dificultad ya esta aplicada.
        int baseMin = body.MinMeleeDamage;
        int baseMax = body.MaxMeleeDamage;

        Finish(body, hole, maxHealth, baseMin, baseMax);

        // Sube por la escalera, igual que un refuerzo: se reusa el mismo efecto
        // que ya usa `WaveManager.TrySpawnLadderReinforcement` para que salir de
        // un hueco se vea igual venga lo que venga.
        //
        // VA DESPUES DE VESTIRLO, Y NO ANTES. `EnemySpawnLaunch.Begin` se
        // guarda la escala del transform EN ESE MOMENTO como la escala "real" a
        // la que va a crecer durante el vuelo. Puesto antes, se guardaba la
        // escala del prefab del goblin (que viene en 2) y el slime terminaba el
        // vuelo con el tamanio del goblin en vez del que le toca por su vida —
        // o sea, todos los slimes del mismo tamanio y ninguno del suyo.
        body.gameObject.AddComponent<EnemySpawnLaunch>()
            .SetupClimb(body.ObstacleTilemaps, ClimbHeight);

        return true;
    }

    /// <summary>Las dos mitades de un slime que acaba de morir.
    ///
    /// DEVUELVE BOOL Y NO VOID a proposito: si no hay de donde clonar un
    /// cuerpo, quien llamo tiene que poder saberlo. Un `void` que falla en
    /// silencio aca se ve en el juego como un slime grande que murio y no dejo
    /// nada — y eso es indistinguible de un slime que llego al minimo, que es
    /// justo la unica cosa que el jugador tiene que poder leer sin dudar.</summary>
    public static bool TrySplit(Slime parent, int childHealth, int baseMinDamage,
        int baseMaxDamage, int lineageRootHealth)
    {
        if (parent == null) return false;

        GoblinAI prefab = WaveManager.FindPrefabForType("goblin");
        if (prefab == null) return false;

        Vector2 origin = parent.transform.position;

        // El estomago del padre, ANTES de que lo destruyan: lo que lleve
        // adentro se reparte entre las dos mitades mas abajo.
        SlimeLootStomach parentStomach = parent.GetComponent<SlimeLootStomach>();
        int carried = parentStomach != null ? parentStomach.Count : 0;

        // ====================== LO QUE NO SE PUEDE PARTIR ======================
        //
        // EL PEDIDO
        //
        //   "Agregar caso especial cuando slime solo lleva 1 item y es matado
        //    dividido en 2: actualmente la division del loot se hace
        //    equitativa, para estos casos indivisibles porque es 1 solo item,
        //    el item debe caerse con unos segundos de inmunidad contra otros
        //    slimes llevandose dicho item; adicional este caso especial
        //    aplicara tambien con mas de 3 items con el 30% de probabilidad de
        //    que el slime tire al suelo con la misma inmunidad, el 33% de los
        //    items que carga."
        //
        // UN OBJETO NO SE PARTE EN DOS. La division repartia "la mitad" sin
        // mirar cuanto habia, y con uno solo la mitad es cero: se lo llevaba
        // entero el segundo hijo y el jugador tenia que volver a cazarlo. Con
        // el tope de slimes vivos y la division en cadena, eso podia no
        // terminar nunca.
        //
        // La probabilidad del caso de muchos es lo que impide que esto sea
        // una renta: tres de cada diez veces el slime suelta un tercio, y las
        // otras siete se lo lleva todo.
        if (parentStomach != null)
        {
            int antes = parentStomach.Count;

            if (antes == 1)
            {
                parentStomach.DropIndivisible(1);
            }
            else if (antes > 3 && Random.value < IndivisibleDropChance)
            {
                parentStomach.DropIndivisible(Mathf.Max(1,
                    Mathf.RoundToInt(antes * IndivisibleDropFraction)));
            }

            carried = parentStomach.Count;
        }

        // Y se le avisa que NO derrame: lo que lleva se reparte abajo.
        if (parentStomach != null) parentStomach.SuppressSpillForSplit();

        // EL SALPICON VA UNA SOLA VEZ, antes de las dos mitades: es la muerte
        // del padre lo que se esta contando, no el nacimiento de los hijos.
        ArrowFx.Burst(origin, 14, new Color(0.4f, 0.85f, 0.5f), 0.12f, 0.45f, 0.5f);

        for (int i = 0; i < 2; i++)
        {
            Vector2 where = origin + parent.ChildOffset(i);

            // Que no nazca dentro de una pared. Se usa el mismo juez que todo
            // el resto del juego — una segunda forma de preguntar que es piso
            // seria una segunda forma de equivocarse.
            if (LavaTerrain.IsBlocked(where)) where = origin;

            GoblinAI body = Instantiate(prefab, new Vector3(where.x, where.y, 0f),
                Quaternion.identity);
            if (body == null) continue;

            Slime child = Finish(body, origin, childHealth, baseMinDamage,
                baseMaxDamage, lineageRootHealth);

            // ====================== Y EL BOTIN SE PARTE CON EL ======================
            //
            // Un slime no muere: se divide, y lo que llevaba adentro tambien.
            // Sin esto, matar al grande soltaba sus diez monedas de un saque
            // y toda la mecanica de robo no costaba nada.
            //
            // Se le pasa la MITAD a cada hijo, asi que el unico que termina
            // soltando botin al piso es el mas chico de la cadena — el unico
            // que muere de verdad. Para recuperar todo hay que vencer a toda
            // la descendencia.
            if (child != null && parentStomach != null)
            {
                SlimeLootStomach childStomach =
                    child.GetComponent<SlimeLootStomach>();

                // El PRIMER hijo se lleva la mitad y el SEGUNDO todo lo que
                // quede: con "la mitad" las dos veces, una division de 5
                // dejaria 2 y 1 y el padre se quedaria con 2 que nadie
                // recoge.
                int share = i == 0 ? carried / 2 : carried;

                if (childStomach != null) parentStomach.HandOverTo(childStomach, share);
            }

            // Un empujoncito hacia afuera: dos mitades que nacen quietas una al
            // lado de la otra se leen como un solo bicho que parpadeo.
            if (child != null) ArrowFx.Burst(where, 5,
                new Color(0.5f, 0.95f, 0.6f), 0.08f, 0.3f, 0.18f);
        }

        return true;
    }

    /// <summary>Todo lo que hay que hacerle a un cuerpo recien clonado, venga
    /// de una escalera o de una division.
    ///
    /// NO SE DA DE ALTA EN LA OLEADA, y es la unica diferencia importante con
    /// `WaveManager.RegisterSpawnedEnemy`. Ver el comentario de `Slime`.</summary>
    private static Slime Finish(GoblinAI body, Vector2 retreatPoint, int maxHealth,
        int baseMinDamage, int baseMaxDamage, int lineageRootHealth = 0)
    {
        // El punto de retirada tiene que ser CAMINABLE: la escalera es la boca
        // de un hueco, no piso. Es el mismo cuidado que se toma
        // `TrySpawnLadderReinforcement`, que por eso usa una Grieta y no la
        // escalera.
        Vector2 safe = GridPathfinder.FindNearestWalkable(retreatPoint,
            body.ObstacleTilemaps, 8);

        body.SetSpawnPoint(safe);

        // El vigilante de atascos. Va por codigo y no en el prefab por el mismo
        // motivo que en `WaveManager`: asi lo tienen todos los tipos de enemigo
        // sin que nadie tenga que acordarse.
        if (body.GetComponent<EnemyStuckWatchdog>() == null)
        {
            body.gameObject.AddComponent<EnemyStuckWatchdog>();
        }

        return Slime.Dress(body, maxHealth, baseMinDamage, baseMaxDamage,
            lineageRootHealth);
    }
}
