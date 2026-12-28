using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Lógica de loot compartida entre el Cofre y las Cajas Rompibles — ambos
/// sueltan exactamente el mismo tipo de recompensas (monedas, flechas
/// normales, una flecha especial al azar, una habilidad especial al azar)
/// con las mismas reglas, así que viven acá una sola vez en vez de estar
/// duplicadas en los dos scripts.
/// </summary>
public abstract class LootDropperBase : MonoBehaviour
{
    private struct WeightedArrow
    {
        public readonly ArrowType Type;
        public readonly float Weight;

        public WeightedArrow(ArrowType type, float weight)
        {
            Type = type;
            Weight = weight;
        }
    }

    // Cada tipo lleva su peso para que las flechas nuevas entren al sorteo.
    private static readonly WeightedArrow[] SpecialArrows =
    {
        new WeightedArrow(ArrowType.Fuego, 1f),
        new WeightedArrow(ArrowType.Veneno, 1f),
        new WeightedArrow(ArrowType.Explosiva, 0.5f),
        new WeightedArrow(ArrowType.Rayo, 1f),
        new WeightedArrow(ArrowType.Hielo, 1f),
        new WeightedArrow(ArrowType.Perforante, 1f),
        new WeightedArrow(ArrowType.Viento, 1f),
        new WeightedArrow(ArrowType.Vortice, 0.3f),
        new WeightedArrow(ArrowType.Luz, 0.35f),
        new WeightedArrow(ArrowType.Telarana, 0.65f),
        new WeightedArrow(ArrowType.Espejismo, 0.65f)
    };

    // Los dados vienen de fábrica. CentroYoYo se conserva como alias del Lazo
    // para los guardados viejos y no ocupa una entrada en el sorteo.
    private static readonly SpecialAbilityType[] AbilityTypes =
    {
        SpecialAbilityType.DagaAutomatica,
        SpecialAbilityType.Boomerang,
        SpecialAbilityType.LluviaDeMeteoros,
        SpecialAbilityType.MeteorosDirigidos,
        SpecialAbilityType.HachaVoladora,
        SpecialAbilityType.DagasArrojadizas,
        SpecialAbilityType.DisparoTriple,
        SpecialAbilityType.CrossbowAutomatico,
        SpecialAbilityType.VentiscaHelada,
        SpecialAbilityType.Dash,
        SpecialAbilityType.HuesoRebotante,
        SpecialAbilityType.RafagaDeHuesos,
        SpecialAbilityType.TormentaElectrica,
        SpecialAbilityType.AuraDeEspinas,
        SpecialAbilityType.OrbeOrbital,
        SpecialAbilityType.VampiroAcompanante,
        SpecialAbilityType.ImanDeLoot,
        SpecialAbilityType.TrampasAlMorir,
        SpecialAbilityType.FlechasTridente,
        SpecialAbilityType.GolpeCongelante,
        SpecialAbilityType.Sombra,
        SpecialAbilityType.Cobra,
        SpecialAbilityType.Desvio,
        SpecialAbilityType.Cetro,
        SpecialAbilityType.VaritaDeCuracion,
        SpecialAbilityType.EnergiaEstatica,
        SpecialAbilityType.CentroDagaAutomatica,
        SpecialAbilityType.CentroVampiroGuardia,
        SpecialAbilityType.CentroBarreraDeEspinas,
        SpecialAbilityType.CentroGolpeCongelante,
        SpecialAbilityType.CentroContragolpeElectrico,
        SpecialAbilityType.CentroCampoDeRalentizacion,
        SpecialAbilityType.Latigo,
        SpecialAbilityType.NinjaDelSol,
        SpecialAbilityType.Escudo,
        SpecialAbilityType.Proyectada,
        SpecialAbilityType.RenacerAutomatico,
        SpecialAbilityType.CentroEsquiva,
        SpecialAbilityType.CentroEclipseLunar,
        SpecialAbilityType.CentroEcoLunar,
        SpecialAbilityType.DagaDoble,
    };

    /// <summary>Una COPIA de la lista canónica de habilidades que el juego
    /// reparte por cofres, cajas y estantes.
    ///
    /// EXISTE PARA QUE NADIE LA VUELVA A ESCRIBIR. El sorteo de los libreros
    /// (ver `AbilityBookProgress.Draw`) necesita exactamente este pozo, y una
    /// segunda lista escrita a mano se desincronizaría el día que se agregue
    /// una habilidad nueva: el loot la soltaría y los libreros no la
    /// enseñarían nunca, sin que nada falle a la vista.
    ///
    /// SE DEVUELVE UNA COPIA y no el arreglo: es estático y compartido, y un
    /// `Shuffle` de quien lo pida le cambiaría el orden al repartidor de loot
    /// para toda la partida.</summary>
    public static SpecialAbilityType[] CopyAbilityPool()
    {
        return (SpecialAbilityType[])AbilityTypes.Clone();
    }

    [Header("Recompensa - Prefabs (los mismos que usan los goblins)")]
    [SerializeField] protected CoinPickup coinPickupPrefab;
    [SerializeField] protected ArrowPickup arrowPickupPrefab;

    [Header("Recompensa - monedas (rango: Coins Base Min a Coins Per Round Multiplier x ronda actual)")]
    [SerializeField] protected int coinsBaseMin = 7;
    [SerializeField] protected int coinsPerRoundMultiplier = 7;

    [Header("Recompensa - flechas normales (mismo patrón que sueltan los goblins)")]
    [SerializeField] protected int minNormalArrowDrop = 2;
    [SerializeField] protected int maxNormalArrowDrop = 4;

    [Header("Recompensa - una flecha especial al azar")]
    [SerializeField] [Range(0f, 1f)] protected float specialArrowChance = 0.7f;

    [Header("Recompensa - una habilidad especial al azar, nueva o mejorable")]
    [SerializeField] protected AbilityPickup abilityPickupPrefab;
    [SerializeField] [Range(0f, 1f)] protected float abilityDropChance = 0.21f;

    [Header("Referencias (se autocompletan solas si las dejás en None)")]
    [SerializeField] protected RoundManager roundManager;

    [Header("Hacia dónde se desparrama el loot al soltarse (monedas y flechas — las habilidades tienen su propio ángulo más abajo)")]
    [Tooltip("Dirección \"de frente\" de ESTE cofre/caja en particular — el loot solo cae dentro de un arco centrado acá, nunca hacia atrás (pensado para cuando hay una pared pegada detrás). Ajustalo por instancia según hacia dónde da el frente de cada uno (ej. (0,-1) si el frente mira hacia abajo, (1,0) si mira a la derecha). Poné (0,0) si en algún caso puntual preferís el círculo completo de siempre.")]
    [SerializeField] protected Vector2 scatterFacingDirection = Vector2.down;
    [Tooltip("Qué tan ancho es el arco permitido a cada lado de Scatter Facing Direction — 90 = medio círculo completo hacia el frente (frente + los dos lados, nunca atrás). Más chico = más angosto/concentrado hacia el frente.")]
    [SerializeField] [Range(0f, 180f)] protected float scatterConeHalfAngle = 90f;

    [Header("Ángulo de salida de las HABILIDADES en particular (separado de arriba — pensado para que salgan bien lejos del mueble, no tapadas por su propio sprite/decoración encima)")]
    [Tooltip("En grados, RELATIVO a Scatter Facing Direction (0° = derecho hacia el frente, 90° = frente girado a la izquierda, -90°/270° = frente girado a la derecha) — antes era un ángulo absoluto del mundo fijo en \"arriba\", así que en cualquier cofre que no mirara hacia arriba las habilidades salían para cualquier lado (incluso hacia atrás, contra la pared).")]
    [SerializeField] protected float abilityScatterAngle = 0f;
    [Tooltip("Cuántos grados de más o de menos se le suman al ángulo de arriba, al azar, cada vez que sale una habilidad — ej. con Angle=90 y Range=45, puede salir disparada en cualquier ángulo entre 45° y 135°.")]
    [SerializeField] [Range(0f, 180f)] protected float abilityScatterAngleRange = 45f;

    [Header("Profundidad del loot al soltarse")]
    [Tooltip("Cuánto más \"al frente\" (Z más negativo, más cerca de cámara) aparece el loot respecto al cofre/caja/estante que lo soltó — sin esto, un objeto con algo dibujado ENCIMA suyo (ej. los libros del Estante) puede terminar tapando el loot recién soltado en vez de dejarlo salir por delante.")]
    [SerializeField] protected float lootSpawnForwardOffset = 2f;

    private static Tilemap pathfindingGrid;
    protected Tilemap PathfindingGrid => pathfindingGrid;

    /// <summary>El Prefab de moneda, encontrado UNA vez y compartido — ver
    /// `FindSharedCoinPrefab`.</summary>
    private static CoinPickup sharedCoinPrefab;

    /// <summary>Devuelve el Prefab de moneda que ya tenga asignado cualquier
    /// cofre/caja/estante/Grieta vivo de la escena.
    ///
    /// Existe para lo que suelta monedas pero NO es un LootDropper ni tiene
    /// Inspector donde arrastrarle nada, porque se arma por código: hoy, la
    /// explosión de monedas del gatito rescatado (ver `TrappedCat`). Mismo
    /// patrón y mismo motivo que `HitFeedback.FindSharedDamageNumberPrefab`.
    ///
    /// Cachear en un estático es seguro: lo que se guarda es la referencia al
    /// ASSET del Prefab, no a un objeto de la escena, así que sobrevive
    /// intacta a recargar el nivel.</summary>
    public static CoinPickup FindSharedCoinPrefab()
    {
        if (sharedCoinPrefab != null) return sharedCoinPrefab;

        LootDropperBase[] all = FindObjectsOfType<LootDropperBase>();
        foreach (LootDropperBase dropper in all)
        {
            if (dropper != null && dropper.coinPickupPrefab != null)
            {
                sharedCoinPrefab = dropper.coinPickupPrefab;
                break;
            }
        }

        return sharedCoinPrefab;
    }

    // ====================== EL LOOT NO ATERRIZA ENCIMA DEL MUEBLE ======================
    //
    // Una moneda que queda debajo del Cofre que la solto no se puede
    // recoger, no se puede ver, y encima se ve mal: el Cofre tiene un
    // `SortingGroup` que se dibuja por delante del loot, asi que la moneda
    // queda "pisada" — con un pedazo asomando por arriba o por abajo y el
    // resto tapado. Eso era el reporte.
    //
    // ====================== Y VA ACA, NO EN EL COFRE ======================
    //
    // El Estante ya tenia su propia version de esto (`Bookshelf`), escrita
    // cuando se vio el mismo defecto con el. Agregarle otra copia al Cofre
    // habria dejado tres muebles con dos reglas, y las Cajas Rompibles sin
    // ninguna — que tienen exactamente el mismo collider y el mismo problema.
    //
    // Los tres heredan de aca, asi que la regla vive aca una sola vez y el
    // que aparezca maniana la hereda sin que nadie se acuerde.

    /// <summary>Todos los muebles que sueltan loot y estan vivos.</summary>
    private static readonly List<LootDropperBase> active = new List<LootDropperBase>();

    private Collider2D lootFootprint;

    /// <summary>La huella solida del mueble. Se resuelve una sola vez y se
    /// guarda: la pregunta del aterrizaje se hace por cada cosa que cae.</summary>
    protected Collider2D LootFootprint
    {
        get
        {
            if (lootFootprint == null) lootFootprint = GetComponent<Collider2D>();
            return lootFootprint;
        }
    }

    /// <summary>Cuanto despejado pide una moneda alrededor del mueble. No es
    /// cero: pegada al borde sigue quedando medio tapada por el sprite, que
    /// sobresale del collider. Un quinto de celda alcanza para que se vea
    /// entera y no tanto como para mandarla lejos.</summary>
    private const float LootClearance = 0.2f;

    /// <summary>Si en ese punto el loot quedaria debajo de un mueble.
    ///
    /// Lo pregunta `PickupBase.IsScatterLandingBlocked` antes de dejar caer
    /// cada cosa; si da true, el desparramo se echa para atras y termina
    /// buscando el piso libre mas cercano. O sea que la moneda "cae" al piso
    /// de alrededor sin tocar el mueble, que es lo pedido — y sin codigo
    /// nuevo de busqueda, porque ese rescate ya existia.</summary>
    public static bool IsLootLandingBlocked(Vector2 position)
    {
        float clearanceSqr = LootClearance * LootClearance;

        for (int i = active.Count - 1; i >= 0; i--)
        {
            LootDropperBase dropper = active[i];

            if (dropper == null)
            {
                active.RemoveAt(i);
                continue;
            }

            if (!dropper.isActiveAndEnabled) continue;

            Collider2D footprint = dropper.LootFootprint;
            if (footprint == null || !footprint.enabled) continue;

            // `ClosestPoint` devuelve el punto MISMO cuando esta adentro, asi
            // que esta cuenta cubre los dos casos de un saque: encima del
            // mueble, y pegado a su borde.
            Vector2 closest = footprint.ClosestPoint(position);
            if ((closest - position).sqrMagnitude <= clearanceSqr) return true;
        }

        return false;
    }

    protected virtual void OnEnable()
    {
        if (!active.Contains(this)) active.Add(this);
    }

    protected virtual void OnDisable()
    {
        active.Remove(this);
    }

    protected virtual void Awake()
    {
        if (roundManager == null) roundManager = FindObjectOfType<RoundManager>();

        // Un Cofre/Caja/Estante es un obstáculo sólido de verdad (tiene su
        // propio Collider2D no-trigger) pero no es parte de ningún Tilemap,
        // así que GridPathfinder no tenía forma de saber que estaba ahí — se
        // registra solo para que los goblins lo esquiven al trazar camino en
        // vez de chocar contra su collider real (ver DynamicObstacles).
        if (pathfindingGrid == null)
        {
            GameObject wallsObj = GameObject.Find("Tilemap");
            if (wallsObj != null) pathfindingGrid = wallsObj.GetComponent<Tilemap>();
        }

        RefreshObstacleCell();
        LiftAboveTheTilemaps();
    }

    /// <summary>Que ninguna PARED pueda taparlo.
    ///
    /// EL PROBLEMA. Un Estante mide 1.5 celdas de alto y se apoya contra una
    /// pared, asi que media celda de dibujo queda PISANDO la celda de pared de
    /// arriba — por eso se ve sobresalido, y esta bien que se vea asi. Pero en
    /// la escena estos muebles venian en orden 0, que es exactamente el del
    /// tilemap de paredes: empatados.
    ///
    /// Mientras los empates los resolvio la distancia a la camara nadie lo
    /// noto. Desde que el orden lo decide el eje Y (ver
    /// `CameraFollow.ApplyTopDownDepthSorting`, que es lo que hace que un
    /// enemigo mas abajo tape al de arriba) un empate se resuelve por la
    /// posicion del renderer — y UN TILEMAP NO ORDENA POR TILE, ORDENA POR
    /// CHUNK: su punto de orden es el centro de un bloque de 32x32 celdas, que
    /// cae donde caiga. Si ese centro queda mas abajo que el mueble, la pared
    /// entera se dibuja por delante y el Estante aparece tapado.
    ///
    /// LA SOLUCION ES NO EMPATAR. 3 lo deja por encima de los tres tilemaps
    /// (paredes 0, Objects 1, Objects2 2) y por debajo del jugador y los
    /// enemigos (4), que es exactamente donde ya estaba respecto de ellos: un
    /// mueble siempre se vio por detras de los cuerpos y se sigue viendo asi.
    ///
    /// Se sube y nunca se baja, por si algun mueble tiene un orden mas alto
    /// puesto a proposito.</summary>
    private void LiftAboveTheTilemaps()
    {
        // Ver `GroundDepth`: un mueble es un cuerpo parado en el piso, igual
        // que el jugador o un goblin, así que comparte su banda y se ordena
        // contra ellos por la Y. Antes estaba en una banda propia más abajo, y
        // por eso un cofre quedaba SIEMPRE detrás del jugador aunque el
        // jugador estuviera dos celdas más arriba.
        //
        // `...KeepingOffsets` y no `Apply` porque un Estante son dos dibujos
        // —la madera y los libros— con una relación entre ellos que no se puede
        // perder.
        GroundDepth.MoveKeepingOffsets(gameObject, SitsUnderFloorOverlays
            ? GroundDepth.UnderFloorOverlayOrder
            : GroundDepth.GroundOrder);
    }

    /// <summary>Actualiza el orden cuando un objeto cambia de condición de
    /// nieve después de Awake (por ejemplo, una caja que nace sobre un parche).</summary>
    protected void RefreshFloorOverlaySorting()
    {
        LiftAboveTheTilemaps();
    }



    /// <summary>Si la nieve y el hielo tienen que taparlo.
    ///
    /// SE ELIGE PROP POR PROP Y VIENE APAGADO, a proposito. Lo que decide es la
    /// ALTURA del dibujo: un mueble que cabe en su celda puede irse debajo de
    /// los parches del piso sin consecuencias, porque no se mete en la celda de
    /// arriba y entonces ninguna pared puede taparlo. Uno que sobresale, si.
    ///
    /// Apagado por defecto porque de esta clase tambien cuelgan cosas que NO
    /// son muebles —la Grieta es un `BreakableLootObjectBase`— y un default
    /// distinto las arrastraria a todas al piso cada vez que alguien agregue
    /// una subclase nueva. Que la excepcion haya que pedirla es lo que hace que
    /// no se escape sola.
    ///
    /// LA MEDIDA, QUE NO COINCIDE DEL TODO CON LA INTUICION (sprites medidos en
    /// los prefabs, en celdas de alto):
    ///
    ///   Caja ....... 0.94  cabe
    ///   Estante .... 1.375 sobresale
    ///   Cofre ...... 1.5   sobresale — es el MAS alto de los tres
    ///
    /// O sea que el Cofre es mas alto que el Estante. Esta igual marcado para
    /// ir debajo de la nieve porque asi se pidio; si su tapa aparece cortada
    /// por una pared, lo que hay que apagar es este flag en `Chest`.</summary>
    protected virtual bool SitsUnderFloorOverlays
    {
        get { return false; }
    }

    /// <summary>La celda que este mueble tiene anotada como bloqueada, para
    /// poder desanotar EXACTAMENTE esa y no la que se deduzca despues.</summary>
    private Vector3? registeredCell;

    /// <summary>Vuelve a anotar la celda que ocupa, y desanota la que tenia.
    ///
    /// HAY QUE LLAMARLA CADA VEZ QUE EL MUEBLE SE MUEVE, y antes no existia: el
    /// registro se hacia una sola vez en `Awake` y se quedaba ahi. Para los
    /// muebles que el generador reparte no se notaba de casualidad —el
    /// generador corre en orden -1000, o sea que los acomoda ANTES de que
    /// despierten y alcanzan a registrar su lugar definitivo— pero ese orden
    /// era el unico que lo sostenia, y no para todos:
    /// `RooftopProps.SummonShadowCrate` reusa una caja DESACTIVADA de la
    /// escena, asi que su `Awake` corre recien en el `SetActive(true)` y la caja
    /// se mueve DESPUES. Esa quedaba anotada en su rincon original y su celda
    /// real quedaba libre para el pathfinding.
    ///
    /// Y una celda mal anotada se ve de las dos formas igual de raras: los
    /// enemigos esquivan un lugar vacio, y caminan derecho contra la madera. En
    /// modo cuadricula lo segundo termina en atasco —ver
    /// `GoblinAI.SnapToFreeRail`— porque un cuerpo sobre rieles que apunta
    /// contra algo solido se queda empujandolo.
    ///
    /// SE ANOTA EL CENTRO DE LA CELDA, NO `transform.position`. `MoveToCellBase`
    /// apoya la BASE del dibujo en el piso de la celda, asi que el pivot queda
    /// corrido hacia arriba —medio sprite menos media celda— y con un dibujo lo
    /// bastante alto ese corrimiento cae en la celda de ARRIBA. Hoy el mas alto
    /// del juego (el Cofre, 1.5 celdas) no llega a cruzar el borde, pero que no
    /// pase depende de un numero que nadie recuerda; preguntando por el centro
    /// de la celda deja de depender.</summary>
    public void RefreshObstacleCell()
    {
        if (pathfindingGrid == null) return;

        if (registeredCell.HasValue)
        {
            Vector3 previous = registeredCell.Value;
            DynamicObstacles.Unregister(previous, pathfindingGrid);
            OnObstacleCellUnregistered(previous);
            registeredCell = null;
        }

        Vector3 center = pathfindingGrid.GetCellCenterWorld(pathfindingGrid.WorldToCell(transform.position));

        DynamicObstacles.Register(center, pathfindingGrid);
        registeredCell = center;
        OnObstacleCellRegistered(center);
    }

    /// <summary>Hooks para subclases que además del bloqueo dinámico general
    /// necesitan registrar una identidad atacable en la cuadrícula de rutas.</summary>
    protected virtual void OnObstacleCellRegistered(Vector3 center) { }
    protected virtual void OnObstacleCellUnregistered(Vector3 center) { }

    /// <summary>Quita el bloqueo en cuanto el objeto deja de existir o deja de
    /// bloquear, sin esperar al Destroy diferido.</summary>
    protected void UnregisterObstacleCell()
    {
        if (!registeredCell.HasValue) return;

        Vector3 center = registeredCell.Value;
        if (pathfindingGrid != null)
            DynamicObstacles.Unregister(center, pathfindingGrid);
        OnObstacleCellUnregistered(center);
        registeredCell = null;
    }

    protected virtual void OnDestroy()
    {
        // Se desanota la celda ANOTADA, no la que corresponda a donde esta
        // parado ahora. Si no coincidieran —y pueden no coincidir, ver arriba—
        // desanotar la de ahora dejaria la otra bloqueada para siempre.
        UnregisterObstacleCell();
    }

    private Vector3 GetLootSpawnPosition()
    {
        Vector3 pos = transform.position;
        pos.z -= lootSpawnForwardOffset;
        return pos;
    }

    private void ApplyScatterDirection(PickupBase pickup)
    {
        pickup.SetScatterDirection(scatterFacingDirection, scatterConeHalfAngle);
    }

    /// <summary>El ángulo de las habilidades se suma sobre hacia dónde mira
    /// el cofre de verdad (Scatter Facing Direction), no sobre un "arriba"
    /// fijo del mundo — así, sin importar para qué lado mire el cofre, las
    /// habilidades siempre salen hacia el frente (o al costado, según el
    /// offset), nunca hacia atrás contra una pared.</summary>
    private void ApplyAbilityScatterDirection(PickupBase pickup)
    {
        Vector2 facing = scatterFacingDirection.sqrMagnitude > 0.0001f ? scatterFacingDirection : Vector2.down;
        float facingAngle = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg;
        float rad = (facingAngle + abilityScatterAngle) * Mathf.Deg2Rad;
        Vector2 direction = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        pickup.SetScatterDirection(direction, abilityScatterAngleRange);
    }

    protected int DropCoins()
    {
        if (coinPickupPrefab == null) return 0;

        int round = roundManager != null ? Mathf.Max(1, roundManager.CurrentRound) : 1;
        int max = Mathf.Max(coinsBaseMin, coinsPerRoundMultiplier * round);
        int total = Random.Range(coinsBaseMin, max + 1);

        // Mismo sistema de pilas que usan los goblins (CoinStacker) — no tira
        // una moneda por unidad, se agrupa para no llenar el piso.
        foreach (int stackValue in CoinStacker.Split(total))
        {
            CoinPickup coin = Instantiate(coinPickupPrefab, GetLootSpawnPosition(), Quaternion.identity);
            ApplyScatterDirection(coin);
            coin.Setup(stackValue);
        }

        return total;
    }

    protected int DropNormalArrows()
    {
        if (arrowPickupPrefab == null) return 0;

        int count = Random.Range(minNormalArrowDrop, maxNormalArrowDrop + 1);
        for (int i = 0; i < count; i++)
        {
            ArrowPickup pickup = Instantiate(arrowPickupPrefab, GetLootSpawnPosition(), Quaternion.identity);
            ApplyScatterDirection(pickup);
        }

        return count;
    }

    protected ArrowType? DropSpecialArrow()
    {
        if (arrowPickupPrefab == null) return null;
        if (Random.value > specialArrowChance) return null;

        ArrowType chosen = PickWeightedSpecialType();
        ArrowPickup pickup = Instantiate(arrowPickupPrefab, GetLootSpawnPosition(), Quaternion.identity);
        ApplyScatterDirection(pickup);
        pickup.Setup(chosen);
        return chosen;
    }

    /// <summary>Suelta una cantidad fija de UN tipo de flecha decidido de
    /// antemano, sin sorteo ni tirada de probabilidad.
    ///
    /// La usa la caja del tutorial, que tiene que dar Flechas de Luz si o si:
    /// el dialogo que viene despues explica esa flecha en concreto, asi que no
    /// puede depender de los dados.</summary>
    protected void DropSpecificArrows(ArrowType type, int count)
    {
        if (arrowPickupPrefab == null) return;

        for (int i = 0; i < count; i++)
        {
            ArrowPickup pickup = Instantiate(arrowPickupPrefab, GetLootSpawnPosition(), Quaternion.identity);
            ApplyScatterDirection(pickup);
            pickup.Setup(type);
        }
    }

    /// <summary>El Prefab de flecha que ya tenga asignado cualquier
    /// cofre/caja/estante vivo de la escena.
    ///
    /// Mismo patrón y mismo motivo que `FindSharedCoinPrefab`: existe para lo
    /// que suelta flechas pero NO es un LootDropper ni tiene Inspector donde
    /// arrastrarle nada. Hoy, el murciélago de la Grieta que muere congelado
    /// en el piso (ver `RiftVampire`).</summary>
    public static ArrowPickup FindSharedArrowPrefab()
    {
        if (sharedArrowPrefab != null) return sharedArrowPrefab;

        LootDropperBase[] all = FindObjectsOfType<LootDropperBase>();
        foreach (LootDropperBase dropper in all)
        {
            if (dropper != null && dropper.arrowPickupPrefab != null)
            {
                sharedArrowPrefab = dropper.arrowPickupPrefab;
                break;
            }
        }

        return sharedArrowPrefab;
    }

    private static ArrowPickup sharedArrowPrefab;

    /// <summary>Qué fracción de las flechas que suelta un cofre son
    /// ESPECIALES.
    ///
    /// ====================== POR QUE SE CALCULA Y NO SE ESCRIBE ======================
    ///
    /// El murciélago congelado tiene que dar "el doble de probabilidad que
    /// tiene por ejemplo las flechas especiales de cofre" (pedido textual), y
    /// esa probabilidad no es un número que esté escrito en ningún lado: sale
    /// de dos campos del cofre. Un cofre suelta entre `minNormalArrowDrop` y
    /// `maxNormalArrowDrop` flechas comunes y, con probabilidad
    /// `specialArrowChance`, UNA especial. Así que la fracción es
    ///
    ///     chance / (promedio de comunes + chance)
    ///
    /// Copiando el resultado a mano, retocar el cofre dejaría al murciélago
    /// con la proporción vieja y nadie se enteraría. Leyéndolo del cofre que
    /// hay en la escena, el "doble" sigue siendo el doble.</summary>
    public static float ChestSpecialArrowShare()
    {
        LootDropperBase[] all = FindObjectsOfType<LootDropperBase>();

        foreach (LootDropperBase dropper in all)
        {
            // El cofre es la referencia que el pedido nombra. Si no hay
            // ninguno en la escena sirve cualquier otro, que usan los mismos
            // campos.
            if (dropper == null || dropper.arrowPickupPrefab == null) continue;
            if (!(dropper is Chest)) continue;

            return ShareOf(dropper);
        }

        foreach (LootDropperBase dropper in all)
        {
            if (dropper == null || dropper.arrowPickupPrefab == null) continue;
            return ShareOf(dropper);
        }

        return 0f;
    }

    private static float ShareOf(LootDropperBase dropper)
    {
        float normals = (dropper.minNormalArrowDrop + dropper.maxNormalArrowDrop) * 0.5f;
        float chance = Mathf.Clamp01(dropper.specialArrowChance);
        float total = normals + chance;

        return total <= 0.0001f ? 0f : chance / total;
    }

    /// <summary>Un tipo de flecha especial, con los mismos pesos que usa el
    /// cofre. Público para que lo que suelta flechas sin ser un LootDropper
    /// no tenga que inventarse otro sorteo.</summary>
    public static ArrowType PickSpecialArrowType()
    {
        return PickWeightedSpecialType();
    }

    private static ArrowType PickWeightedSpecialType()
    {
        float total = 0f;
        foreach (WeightedArrow arrow in SpecialArrows) total += arrow.Weight;

        float roll = Random.value * total;
        float cumulative = 0f;
        foreach (WeightedArrow arrow in SpecialArrows)
        {
            cumulative += arrow.Weight;
            if (roll <= cumulative) return arrow.Type;
        }

        return SpecialArrows[SpecialArrows.Length - 1].Type;
    }

    protected SpecialAbilityType? DropAbility()
    {
        if (abilityPickupPrefab == null) return null;
        if (Random.value > abilityDropChance) return null;

        return DropAbilityGuaranteed();
    }

    /// <summary>Intenta repartir una habilidad elegible sin una tirada
    /// previa de probabilidad de drop.</summary>
    protected SpecialAbilityType? DropAbilityGuaranteed()
    {
        if (abilityPickupPrefab == null) return null;

        SpecialAbilityType? chosen = PickAbilityDrop();
        if (!chosen.HasValue) return null;

        AbilityPickup pickup = Instantiate(abilityPickupPrefab, GetLootSpawnPosition(), Quaternion.identity);
        ApplyAbilityScatterDirection(pickup);
        pickup.Setup(chosen.Value);
        return chosen;
    }

    /// <summary>Da prioridad a las habilidades pendientes de descubrir.</summary>
    private static SpecialAbilityType? PickAbilityDrop()
    {
        List<SpecialAbilityType> discoveries = new List<SpecialAbilityType>();
        List<SpecialAbilityType> upgrades = new List<SpecialAbilityType>();

        foreach (SpecialAbilityType type in AbilityTypes)
        {
            if (!AbilityPickup.IsOwned(type)) discoveries.Add(type);
            else if (AbilityUpgradeRegistry.CanStillUpgrade(type)) upgrades.Add(type);
        }

        int count = discoveries.Count + upgrades.Count;
        if (count == 0) return null;

        int index = Random.Range(0, count);
        if (index < discoveries.Count) return discoveries[index];

        // Si salió una mejora, normalmente se abre otra oportunidad de
        // descubrir. Con pocas habilidades aprendidas, la tirada inicial ya
        // favorece las nuevas y conserva esa ventaja.
        const float discoveryRerollChance = 0.75f;
        if (discoveries.Count > 0 && Random.value < discoveryRerollChance)
            return discoveries[Random.Range(0, discoveries.Count)];

        return upgrades[index - discoveries.Count];
    }

    /// <summary>Suelta UNA habilidad decidida de antemano, sin sorteo.
    ///
    /// La usa la caja del tutorial, que siempre tiene que dar la Sombra: el
    /// primer minuto de juego no puede depender de una tirada de dados, porque
    /// el dialogo que viene despues habla de esa habilidad en concreto.
    ///
    /// A diferencia de `DropAbilityGuaranteed`, esta no consulta que la
    /// habilidad siga teniendo mejoras disponibles. Si el jugador ya la tiene,
    /// recogerla la mejora, y si no puede mejorarse no pasa nada — en el
    /// tutorial nunca la tiene, y en cualquier otro uso dar lo prometido es mas
    /// importante que optimizar el premio.</summary>
    protected AbilityPickup DropSpecificAbility(SpecialAbilityType type)
    {
        if (abilityPickupPrefab == null) return null;

        AbilityPickup pickup = Instantiate(abilityPickupPrefab, GetLootSpawnPosition(), Quaternion.identity);
        ApplyAbilityScatterDirection(pickup);
        pickup.Setup(type);

        return pickup;
    }

    protected static string SpecialLabel(ArrowType type)
    {
        switch (type)
        {
            case ArrowType.Fuego: return "flecha de fuego";
            case ArrowType.Veneno: return "flecha de veneno";
            case ArrowType.Explosiva: return "flecha explosiva";
            case ArrowType.Vortice: return "flecha de vórtice";
            case ArrowType.Telarana: return "flecha de telaraña";
            case ArrowType.Espejismo: return "flecha de espejismo";
            default: return "flecha";
        }
    }
}
