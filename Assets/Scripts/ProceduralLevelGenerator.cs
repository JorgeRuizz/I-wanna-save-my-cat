using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Generador del mapa procedural (ver plan) — reemplaza el mapa chico hecho
/// a mano por un rectángulo grande (≥6x esa área) con zonas rectangulares
/// simples (cada una un cuadrado de tamaño al azar — ver el historial de
/// esta clase: antes eran "blobs" de varios lóbulos superpuestos, pero
/// dejaban escalones de 1 celda que el tileset de la mazmorra no puede
/// representar bien, así que se simplificó) conectadas por pasillos que se
/// ramifican (árbol de expansión mínima, nunca un único pasillo en
/// secuencia — sin aristas extra sueltas: dos pasillos corriendo cerca uno
/// del otro era otra fuente de paredes angostas raras).
///
/// Las 3 Grietas ("portales de enemigos") van en 3 zonas bien separadas
/// entre sí — reubica las que YA estaban puestas a mano en la escena (con
/// todo su Prefab de jefe/llave/colores configurado) en vez de crear unas
/// nuevas desde cero, así no hace falta ningún campo nuevo que adivinar.
/// También reubica el Centro de Energía (a la misma zona donde arranca el
/// jugador) y los Cofres (repartidos entre zonas) — sin esto quedaban
/// enterrados en la pared sólida del mapa nuevo, invisibles.
///
/// (Hubo una vuelta anterior con 2 "rooms" completamente encerradas + una
/// puerta pagada por delante de cada Grieta — `PaidRoomDoor`/`DoorProgress`,
/// todavía existen como archivos — pero la geometría de esas rooms no
/// enganchaba bien con el contorno irregular de los blobs y terminaban
/// sueltas, sin conexión real al resto del mapa. Se sacó esa parte por
/// ahora a pedido del usuario; las Grietas van sueltas en zonas normales,
/// lejos entre sí, sin puerta.)
///
/// Sigue pintando sobre los mismos 3 Tilemaps que ya usan
/// `GridPathfinder`/`WaveManager`/`GoblinAI`/`Spike` ("Tilemap", "Objects",
/// "Tilemap - Holes", ubicados por nombre exacto) — un tile con collider
/// bloquea, cualquier celda sin tile (o con el tile de piso que genera esta
/// clase, pintado aparte en una capa sin física) es caminable.
///
/// Corre en Awake con un orden de ejecución muy negativo para ir SIEMPRE
/// antes que cualquier otro script de la escena.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class ProceduralLevelGenerator : MonoBehaviour
{
    [Header("Tamaño del límite (en celdas — 1 celda = 1 unidad, igual que el Grid de la escena)")]
    [Tooltip("Área del mapa viejo hecho a mano (~33x22) — el límite nuevo siempre cubre al menos \"Multiplicador De Area\" veces esta área.")]
    [SerializeField] private int referenceArea = 726;
    [SerializeField] private float areaMultiplier = 6f;
    [SerializeField] private int minShortSide = 42;
    [SerializeField] private int maxShortSide = 56;
    [Tooltip("Celdas de pared sólida que siempre quedan sin tocar en el borde — nada se talla nunca más cerca del borde que esto, para que el anillo exterior quede siempre sellado.")]
    [SerializeField] private int boundaryMargin = 3;

    [Header("Zonas abiertas (blobs irregulares) + pasillos")]
    [SerializeField] private int minZones = 6;
    [SerializeField] private int maxZones = 10;
    [SerializeField] private int minZoneSize = 7;
    [SerializeField] private int maxZoneSize = 11;
    [Tooltip("Ancho MÍNIMO de pasillo. Cada pasillo sortea el suyo entre este y Corridor Width Max, así no son todos iguales.")]
    [SerializeField] private int corridorWidth = 3;
    [SerializeField] private int corridorWidthMax = 5;
    [Tooltip("Probabilidad de que un pasillo, en vez de ir en L directa, pase por un punto intermedio al azar — le da dos quiebres en vez de uno.")]
    [SerializeField] [Range(0f, 1f)] private float corridorDoglegChance = 0.45f;

    [Header("Variedad de forma (relieves en las paredes, islas de pared, lóbulos de sala)")]
    [Tooltip("Escalón MÍNIMO del contorno, en celdas: todo rectángulo que se talla o se rellena alinea sus bordes a múltiplos de esto. Es la red de seguridad del tileset — con escalones de 1 celda las piezas de esquina no calzan y el borde se ve como una escalera con huecos (ya pasó, ver CarveRoom). 2 es lo más suelto que aguanta; subilo a 3 si ves esquinas raras.")]
    [SerializeField] private int shapeQuantum = 2;
    [Tooltip("Cuántos rectángulos EXTRA (además del principal) se superponen para formar cada sala. 0 = salas rectangulares como antes; más = contornos más recortados.")]
    [SerializeField] private int roomMinLobes = 1;
    [SerializeField] private int roomMaxLobes = 3;
    [Tooltip("Probabilidad de que una sala tenga un bloque de pared suelto en el medio — queda rodeado de piso por todos lados, así que se lee como un hueco con pared alrededor sin poder cortar el paso nunca.")]
    [SerializeField] [Range(0f, 1f)] private float wallIslandChancePerZone = 0.5f;
    [Tooltip("Tildado: las cajas rompibles se apoyan contra una pared en vez de quedar sueltas en medio del piso.\n\nEl dibujo de la caja del tileset es prácticamente el mismo que el del cofre de costado: un cajón marrón con listones horizontales. Suelta en medio de una sala se lee como un cofre apoyado contra nada, que es un defecto que salta a la vista. Destildalo si preferís las cajas repartidas por todos lados (sirven de cobertura rompible).")]
    [SerializeField] private bool cratesAgainstWalls = true;
    [Tooltip("Cuántos relieves (mordiscos de pared contra el borde de la sala) se intentan por zona.")]
    [SerializeField] private int wallBumpsPerZone = 3;
    [SerializeField] [Range(0f, 1f)] private float wallBumpChance = 0.55f;

    [Header("Huecos (pozos/chasms, bloquean el paso igual que una pared)")]
    [Tooltip("Probabilidad de que una zona (nunca la del jugador) tenga huecos — se tira una vez por zona.")]
    [SerializeField] [Range(0f, 1f)] private float holeChancePerZone = 0.8f;
    [Tooltip("Cuántos huecos se intentan en una zona que salió sorteada. Cada uno sortea su propio ancho y alto por separado, así salen 1x1, 2x3, 3x2, etc.")]
    [SerializeField] private int minHolesPerZone = 2;
    [SerializeField] private int maxHolesPerZone = 5;
    [Tooltip("Ancho/alto del hueco COMPACTO, sorteados por SEPARADO (así salen 1x1, 2x3, 3x2, 4x4...). Los huecos alargados y las cruces tienen sus propios rangos — ver BuildHoleMask.")]
    [SerializeField] private int minHoleSize = 1;
    [SerializeField] private int maxHoleSize = 3;
    [Tooltip("Largo máximo de un hueco ALARGADO (la zanja larga y angosta). Va aparte de Max Hole Size porque la gracia es justamente pasarse de largo: con el tope común quedaría igual de compacta que un rectángulo cualquiera y no se distinguiría.")]
    [SerializeField] private int maxElongatedLength = 7;
    [Tooltip("Cada cuántos huecos sale uno alargado en vez de compacto.")]
    [SerializeField] [Range(0f, 1f)] private float elongatedHoleChance = 0.2f;
    [Tooltip("Cada cuántos huecos sale una CRUZ (dos rectángulos cruzándose) en vez de un rectángulo suelto. Poco a propósito: queda muy bien de vez en cuando y cansa enseguida si se repite.")]
    [SerializeField] [Range(0f, 1f)] private float crossHoleChance = 0.18f;
    [Tooltip("Probabilidad de que un hueco lleve una escalera o unas vigas de madera asomando por su borde de arriba. Como mucho UNA por hueco, nunca dos (así es en el mapa pintado a mano de referencia). Un hueco de una sola fila no lleva: no tiene fondo donde se lea la profundidad.")]
    [SerializeField] [Range(0f, 1f)] private float holeDecorationChance = 0.5f;
    [Header("Rocas del piso (decorados sólidos — ver PlaceDecor)")]
    [Tooltip("Cuántas rocas se reparten por el mapa. Pocas a propósito: cada una es un obstáculo real que cambia por dónde se puede pelear.")]
    [SerializeField] private Vector2Int decorCountRange = new Vector2Int(4, 8);

    [Tooltip("Las rocas. Las hornea el OnValidate desde una lista fija del tileset — hay que abrir la escena en Unity y GUARDARLA una vez. Vacío = no se generan, el mapa queda como antes.")]
    [SerializeField] private DecorEntry[] bakedDecorEntries;

    /// <summary>Una roca y cuánto pesa en el sorteo.
    ///
    /// TODAS OCUPAN EXACTAMENTE UNA CELDA. La versión anterior aceptaba objetos
    /// de dos celdas (las mesas del tileset miden 29x18 o 13x32 px) y traía más
    /// problemas de los que valía: cada objeto grande era otro rectángulo que
    /// podía chocar con una pared, con un hueco o con otro objeto, y bastaba una
    /// comprobación de menos para que quedara montado encima de algo. Con todo
    /// de 1x1, esa familia entera de errores no existe.</summary>
    [System.Serializable]
    private struct DecorEntry
    {
        public Sprite sprite;
        public int weight;
    }

    [Tooltip("De los huecos que SÍ llevan decoración, cuántos llevan ESCALERA en vez de las vigas de madera. La escalera no es adorno: convierte al hueco en un spawn de refuerzos (ver LadderSpawns). Las vigas siguen siendo puro adorno.")]
    [SerializeField] [Range(0f, 1f)] private float ladderDecorChance = 0.45f;
    [Tooltip("Probabilidad de que un hueco, en vez de caer al vacío negro, tenga LAVA en el fondo (ver LavaPit). Un pozo de lava escupe bolas de fuego a los alrededores y, si le tocó mucha intensidad, además erupciona.\n\nSolo se tira para los huecos que NO son de escalera: los tres tipos de hueco son excluyentes.")]
    [SerializeField] [Range(0f, 1f)] private float lavaHoleChance = 0.3f;

    [Header("Pasillo de salida (la puerta va en la boca; el trigger de pasar de nivel, al fondo)")]
    [Tooltip("Ancho del pasillo, en celdas. 1 = lo más angosto posible, apenas para que entre la puerta y pase el jugador (su collider mide 0.77 de la celda, así que entra con poco margen a cada lado). A diferencia del resto del mapa, este pasillo NO se alinea a Shape Quantum — si se alineara nunca podría medir 1.")]
    [SerializeField] private int exitCorridorWidth = 1;
    [Tooltip("Largo del pasillo en celdas, desde la boca. CORTO A PROPOSITO: la escalera al nivel siguiente tiene que verse desde la puerta, y la camara (tamanio ortografico 8) muestra 8 celdas hacia adelante en un pasillo vertical. Con 11, el primer escalon queda a 6 celdas de la puerta: se ve entero al entrar.\n\n11 ES EL MINIMO QUE FUNCIONA, no un numero elegido. De la puerta al fondo quedan 'largo - 3' celdas, y CarveLevelExitHole exige al menos 8 de esas: 3 para el Centro dormido, 3 que ocupa el hueco y 2 de margen entre los dos. Con 10 o menos no se talla el hueco y el nivel vuelve al trigger invisible de respaldo.")]
    [SerializeField] private int exitCorridorMinLength = 11;
    [SerializeField] private int exitCorridorMaxLength = 11;
    [Tooltip("Probabilidad de que el pasillo doble a mitad de camino en vez de ser una recta.\n\nAPAGADO. El codo estaba bueno como variedad, pero mete la escalera a la vuelta de una esquina: por corto que sea el pasillo, desde la puerta no se ve nada. Si algun dia vuelve a prenderse, el hueco va a quedar escondido otra vez.")]
    [SerializeField] [Range(0f, 1f)] private float exitCorridorBendChance = 0f;
    [SerializeField] private int exitCorridorBendLength = 9;

    /// <summary>Cuántas posiciones se prueban antes de darse por vencido y
    /// dejar la zona sin hueco — ver `CarveHole`/`IsHoleSpotClear`. Subido de
    /// 12 a 24 junto con el pedido de que haya más huecos: ahora las formas
    /// son más variadas (y algunas, como las zanjas largas, bastante más
    /// difíciles de acomodar), así que con pocos intentos se perdían huecos
    /// que sí tenían lugar.</summary>
    private const int HolePlacementAttempts = 24;

    /// <summary>Lo más grande que puede llegar a medir un hueco de lado,
    /// cualquiera sea su forma. Es el tope de arriba de todo: ninguna forma
    /// puede pedir una grilla más grande que esto, ni aunque la sala dé.</summary>
    private const int MaxHoleSpan = 7;

    /// <summary>Cuántas celdas se prueban dentro de una sala buscando lugar
    /// despejado para un gatito antes de darla por perdida — ver
    /// `TryFindClearSpotInZone`. Bastante más alto que los 8 intentos de
    /// `RandomSpotInZone` porque acá cada candidato tiene que pasar DOS
    /// filtros (piso libre y despeje de props), no uno solo.</summary>
    private const int CatSpotAttempts = 24;

    /// <summary>A cuantas celdas de la puerta se deja el Centro dormido del
    /// pasillo de salida.</summary>
    private const int DormantCenterCorridorDepth = 3;

    [Header("Gatitos atrapados (ver TrappedCat) — bonus opcional del mapa")]
    [Tooltip("Cuántos gatitos enjaulados puede haber como MÁXIMO repartidos por el mapa. La cantidad real se sortea entre 1 y este número — siempre sale al menos uno. Aparte de estos, las dos primeras Grietas que el jugador rompa escupen uno cada una junto con su jefe (ver TrappedCat).")]
    [SerializeField] private int maxTrappedCats = 3;
    [Tooltip("Distancia MÍNIMA (en celdas) que tiene que haber entre dos gatitos. Si no quedan zonas lo bastante separadas, salen menos gatitos — mejor dos bien repartidos que tres amontonados en la misma esquina del mapa.")]
    [SerializeField] private float minCatSeparation = 16f;
    [Tooltip("Despeje mínimo (en celdas) entre un gatito y cualquier cofre, caja, estante, Grieta o la puerta de salida. Si no se encuentra ninguna celda así en la sala, ese gatito no sale — antes que plantarlo encima de un cofre.")]
    [SerializeField] private float minPropClearance = 2.5f;

    [Header("Cofres extra generados (ver PlaceExtraChests) — además del/los que ya están puestos a mano en la escena")]
    [Tooltip("Cuántos cofres COMPRABLES extra genera el nivel, aparte de los que ya trae la escena. Se sortea entre estos dos números (los dos incluidos).")]
    [SerializeField] private Vector2Int extraPurchasableChestCountRange = new Vector2Int(2, 4);
    [Tooltip("Rango de precio de los cofres extra. Cada uno sale con un precio DISTINTO: el rango se reparte en tantas franjas como cofres salgan (barato/medio/caro...) y dentro de cada franja se sortea un número, así nunca hay dos iguales y de paso queda una escalada prolija de precios en vez de puro azar.")]
    // ====================== A UN TERCIO ======================
    //
    // Era 40 a 220, y jugando mucho los de 100-150 se sentian caros. Pedido:
    // un tercio como maximo. 15 a 75.
    //
    // NO ALCANZA CON CAMBIARLO ACA: este campo esta puesto a mano en la
    // escena, y lo que corre es el de la escena. Se cambiaron los dos para
    // que no digan cosas distintas.
    //
    // El escalado por recompra NO se toca (`Repurchase Price Multiplier`): lo
    // que estaba caro era el precio de entrada, no lo que sube al reabrirlo.
    [SerializeField] private Vector2Int extraChestCostRange = new Vector2Int(15, 50);

    [Header("Tiles horneados — NO se editan a mano (ver BakeTilesetReferences)")]
    [Tooltip("Referencias a Assets/2 Dungeon Tileset/1 Tiles/Tileset_N.asset, en orden por índice. Se llenan SOLAS en el Editor y existen por una razón concreta: el juego cargaba estos tiles con AssetDatabase, que NO existe en un build — ahí devolvía null, todo caía al tile de relleno (que es del mismo color que el fondo de cámara) y el mapa se veía completamente vacío aunque estuviera bien generado. Serializándolos acá, el build los trae adentro.")]
    [SerializeField] private Tile[] bakedTilesetTiles;

    [Header("Tiles — si dejás esto en None, se usan tiles REALES del tileset de la mazmorra (Assets/2 Dungeon Tileset/1 Tiles), cargados solos por código — asigná algo acá solo si querés forzar un tile fijo propio en vez de eso.")]
    [SerializeField] private Tile wallTileOverride;
    [SerializeField] private Tile floorTileOverride;

    [Header("Referencias (se autocompletan solas si las dejás en None)")]
    [SerializeField] private Tilemap wallsTilemap;
    [SerializeField] private Tilemap objectsTilemap;
    [SerializeField] private Tilemap holesTilemap;
    [Tooltip("Capa SIN collider ni física (la \"Objects2\" vacía que ya estaba en la escena, sin usar) donde se pinta el piso solo por estética — a propósito NUNCA en el mismo Tilemap que las paredes (que tiene un CompositeCollider2D encima): mezclar miles de tiles de piso ahí adentro era justo lo que colgaba/crasheaba el Editor con el mapa grande.")]
    [SerializeField] private Tilemap floorVisualTilemap;
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private RoundManager roundManager;
    [SerializeField] private LevelExitDoor levelExitDoor;
    [SerializeField] private Transform playerTransform;

    private struct CellRect
    {
        public int x, y, w, h;
        public int MinX => x;
        public int MinY => y;
        public int MaxX => x + w;
        public int MaxY => y + h;
        public Vector2Int Center => new Vector2Int(x + w / 2, y + h / 2);
    }

    private struct Edge
    {
        public int a;
        public int b;
    }

    private struct KnowledgeBookBlocker
    {
        public Vector2 Position;
        public float Clearance;

        public KnowledgeBookBlocker(Vector2 position, float clearance)
        {
            Position = position;
            Clearance = clearance;
        }
    }

    private Tile wallTile;
    private Tile floorTile;
    private Tile[] wallTopTiles;
    private Tile[] wallBottomTiles;
    private Tile[] wallLeftTiles;
    private Tile[] wallRightTiles;
    private Tile wallTopLeftCorner;
    private Tile wallTopRightCorner;
    private Tile wallBottomLeftCorner;
    private Tile wallBottomRightCorner;
    private Tile[] holeTopPlainTiles;
    private Tile[] holeLadderTiles;
    private Tile[] holeBeamTiles;
    private Tile[] holeInteriorTiles;
    private Tile floorCleanTile;
    private Tile[] floorDirtyTiles;
    private Tile[] floorAccentTiles;
    private int boundaryWidth;
    private int boundaryHeight;
    private int startZoneIndex;
    private int endZoneIndex;
    private readonly List<Vector2Int> zoneCenters = new List<Vector2Int>();
    /// <summary>Caja que envuelve TODOS los lóbulos de cada sala (mismo
    /// índice que `zoneCenters`) — la usan los relieves y las islas de pared
    /// para saber hasta dónde llega la sala sin tener que re-escanear el
    /// Tilemap.</summary>
    private readonly List<CellRect> zoneBounds = new List<CellRect>();
    /// <summary>Boca del pasillo de salida (donde va la puerta) y fondo
    /// (donde va el trigger que pasa de nivel) — null si no se pudo tallar
    /// el pasillo, y en ese caso la puerta vuelve al centro de su zona y
    /// pasa de nivel al abrirla, como antes.</summary>
    private Vector3Int? exitCorridorDoor;
    private Vector3Int? exitCorridorEnd;

    /// <summary>La direccion del ULTIMO tramo del pasillo de salida.
    ///
    /// HACE FALTA GUARDARLA Y NO SE PUEDE DEDUCIR. Lo natural seria sacarla
    /// comparando la puerta con el fondo, pero el pasillo puede DOBLAR (ver
    /// `exitCorridorBendChance`): con un codo, de la puerta al fondo hay
    /// desplazamiento en los DOS ejes, asi que esa cuenta da una diagonal — y
    /// caminar en diagonal desde el fondo de un pasillo de una celda de ancho
    /// mete en la pared a la primera.</summary>
    private Vector2Int exitCorridorStep;

    /// <summary>La direccion del PRIMER tramo, la que sale de la sala.
    ///
    /// Hace falta aparte de `exitCorridorStep` (que es la del ULTIMO tramo)
    /// porque lo que esta cerca de la puerta y lo que esta en el fondo no miran
    /// para el mismo lado cuando el pasillo dobla. Deducirla restando puerta
    /// menos fondo da una diagonal, y una diagonal apunta contra la pared del
    /// codo.</summary>
    private Vector2Int exitCorridorFirstStep;
    private readonly List<int> riftZoneIndices = new List<int>();

    /// <summary>Celdas donde ya hay un objeto apoyado — cofres, estantes,
    /// cajas, la puerta de salida.
    ///
    /// Hacía falta porque cada tipo de objeto buscaba lugar por su cuenta sin
    /// enterarse de los demás, y el orden los hace pisarse: los cofres se
    /// colocan primero y los estantes después, y las dos búsquedas piden lo
    /// MISMO (una celda de piso con pared detrás), así que tarde o temprano
    /// las dos eligen la misma y queda un cofre encima de un estante.</summary>
    private readonly HashSet<Vector3Int> propCells = new HashSet<Vector3Int>();

    /// <summary>Los tramos del pasillo de salida, guardados al tallarlos.
    ///
    /// Hacen falta porque el pasillo es el ÚNICO camino del nivel que no tiene
    /// alternativa: cualquier otra sala se puede rodear, y ésta no. Ver
    /// `ReserveExitCorridor`.</summary>
    private readonly List<CellRect> exitCorridorRects = new List<CellRect>();

    /// <summary>En qué celda quedó cada cofre. Lo lleva el repaso final (ver
    /// `VerifyChestBacking`), que necesita la celda EXACTA y no puede deducirla
    /// de la posición del cofre: `MoveToCellBase` lo levanta para apoyarlo por
    /// la base, así que su transform ya no está en el centro de su celda.</summary>
    private readonly Dictionary<Chest, Vector3Int> chestCells = new Dictionary<Chest, Vector3Int>();
    private readonly List<SpawnPointObjective> existingRifts = new List<SpawnPointObjective>();
    private readonly HashSet<int> usedLootZones = new HashSet<int>();

    /// <summary>Solo las celdas de las rocas que este generador registra en
    /// DynamicObstacles. El registro es estático y las rocas no tienen un
    /// componente que las desregistre al destruir el contenedor.</summary>
    private static readonly HashSet<Vector2Int> proceduralDecorObstacleCells = new HashSet<Vector2Int>();

    private void Awake()
    {
        ProceduralLevelSeed.EnsureSeed();
        ElectrifyingTrapProgress.KeepOnlyFloor(ProceduralLevelSeed.Seed);
        InsecticideField.EnsureForFloor(ProceduralLevelSeed.Seed);
        Random.InitState(ProceduralLevelSeed.Seed);

        if (wallsTilemap == null)
        {
            GameObject wallsObj = GameObject.Find("Tilemap");
            if (wallsObj != null) wallsTilemap = wallsObj.GetComponent<Tilemap>();
        }
        if (objectsTilemap == null)
        {
            GameObject objectsObj = GameObject.Find("Objects");
            if (objectsObj != null) objectsTilemap = objectsObj.GetComponent<Tilemap>();
        }
        if (holesTilemap == null)
        {
            GameObject holesObj = GameObject.Find("Tilemap - Holes");
            if (holesObj != null) holesTilemap = holesObj.GetComponent<Tilemap>();
        }
        if (floorVisualTilemap == null)
        {
            GameObject floorObj = GameObject.Find("Objects2");
            if (floorObj != null) floorVisualTilemap = floorObj.GetComponent<Tilemap>();
        }
        if (floorVisualTilemap != null)
        {
            // "Objects2" nunca se usaba antes de esto, así que su orden de
            // dibujado no tenía por qué estar bien configurado — de hecho
            // estaba tapando Grietas, Cofres y cualquier cosa que cayera
            // encima (los pinchos del Centro, por ejemplo): seguían
            // funcionando (hacían daño) pero quedaban ocultos debajo del
            // tile de piso. Se fuerza bien atrás de todo lo demás acá, sin
            // depender de ningún valor que haya quedado puesto en el
            // Inspector.
            TilemapRenderer floorRenderer = floorVisualTilemap.GetComponent<TilemapRenderer>();
            if (floorRenderer != null) floorRenderer.sortingOrder = -10;
        }
        if (cameraFollow == null) cameraFollow = FindObjectOfType<CameraFollow>();
        if (waveManager == null) waveManager = FindObjectOfType<WaveManager>();
        if (roundManager == null) roundManager = FindObjectOfType<RoundManager>();
        if (levelExitDoor == null) levelExitDoor = FindObjectOfType<LevelExitDoor>();
        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) playerTransform = playerObj.transform;
        }

        if (wallsTilemap == null)
        {
            Debug.LogError("ProceduralLevelGenerator: no encontré el Tilemap de paredes (\"Tilemap\") — no puedo generar nada.", this);
            return;
        }

        // DynamicObstacles sobrevive a recargar la escena. Las rocas viejas
        // son GameObjects sueltos sin OnDestroy que quite su celda, así que
        // se limpian aquí antes de generar el tutorial o un nuevo nivel.
        ClearProceduralDecorObstacleCells();

        CollectExistingRifts();

        wallsTilemap.ClearAllTiles();
        if (objectsTilemap != null) objectsTilemap.ClearAllTiles();
        if (holesTilemap != null) holesTilemap.ClearAllTiles();

        // Los pozos de lava son GameObjects sueltos colgados del mundo, no
        // tiles: vaciar el tilemap de huecos no se los lleva, y sin esto
        // cambiar de nivel (o la tecla R) dejaría la lava del mapa anterior
        // escupiendo fuego sobre recuadros donde ya no hay ningún pozo.
        LavaPit.ClearAll();
        LadderSpawns.ClearAll();
        if (floorVisualTilemap != null) floorVisualTilemap.ClearAllTiles();

        EnsureTiles();
        ComputeBoundarySize();

        // EL NIVEL 0 ES EL TECHO y no pasa por nada de lo de abajo.
        //
        // No es un caso especial encajado a la fuerza: un techo no tiene salas,
        // ni pasillos, ni Grietas, ni huecos, ni pozos de lava, ni cofres. Si
        // reusara `Generate` habria que apagar una por una cada cosa que pone,
        // y cada cosa nueva que se agregue al generador habria que acordarse de
        // apagarla tambien. Un metodo aparte de treinta lineas no se rompe
        // solo.
        if (TutorialLevel.IsActive)
        {
            GenerateRooftop();
            PaintWallVisuals();
            return;
        }

        Generate();
        PaintWallVisuals();
        PlaceGameplayObjects();
    }

    /// <summary>Las Grietas ya puestas a mano en la escena (con su Prefab de
    /// jefe/llave/colores configurado) — se guardan las referencias ACÁ,
    /// antes de que `Generate()` decida dónde van, para reubicarlas después
    /// en vez de destruirlas y tener que recrearlas desde cero (lo que
    /// obligaría a adivinar qué Prefabs de jefe/llave usar).</summary>
    private void CollectExistingRifts()
    {
        existingRifts.Clear();
        SpawnPointObjective[] found = FindObjectsOfType<SpawnPointObjective>();
        foreach (SpawnPointObjective rift in found)
        {
            if (rift != null) existingRifts.Add(rift);
        }
    }

    /// <summary>El tile plano generado por código queda como respaldo (se
    /// pinta primero, en todo el relleno sólido) — encima, si no hay un
    /// override fijo puesto a mano, se cargan los tiles REALES del tileset
    /// de la mazmorra para repintar: paredes con la orientación correcta
    /// según hacia dónde mira el piso (ver `PaintWallVisuals`) y un patrón
    /// de piso de 4x3 que se repite sin cortes (ver `GetFloorTileFor`).
    /// Elegí estos índices puntuales mirando el tileset (`Tileset.png`) a
    /// mano: el bloque de la esquina superior izquierda de la imagen es,
    /// literalmente, el preview de una room completa (aro de pared + piso
    /// decorativo adentro) — de ahí salen las paredes de los 4 lados + las
    /// 4 esquinas convexas. El panel con el patrón de círculos (abajo a la
    /// derecha de la imagen) es el piso.</summary>
    private void EnsureTiles()
    {
        // Mismo azul oscuro que ya tiene puesto el fondo de la Main Camera
        // (m_BackGroundColor en la escena) — así el tile de relleno se
        // funde con el fondo en vez de notarse como "otro color" en los
        // puntos donde queda (paredes angostas, carga fallida de un tile
        // real, etc.).
        Color voidBlue = new Color(0.0736f, 0.0729f, 0.1698f);
        wallTile = wallTileOverride != null ? wallTileOverride : CreateFlatTile(voidBlue, Tile.ColliderType.Sprite);
        floorTile = floorTileOverride != null ? floorTileOverride : CreateFlatTile(voidBlue, Tile.ColliderType.None);

        if (wallTileOverride == null)
        {
            wallTopTiles = LoadTilesetTiles(1, 2, 3);
            wallBottomTiles = LoadTilesetTiles(45, 46, 47);
            wallLeftTiles = LoadTilesetTiles(11, 23, 32);
            wallRightTiles = LoadTilesetTiles(15, 27, 36);
            wallTopLeftCorner = LoadTilesetTile(0);
            wallTopRightCorner = LoadTilesetTile(4);
            wallBottomLeftCorner = LoadTilesetTile(44);
            wallBottomRightCorner = LoadTilesetTile(48);
        }

        if (floorTileOverride == null)
        {
            // De los 9 tiles del centro del bloque de pared, el usuario
            // señaló uno puntual (el de arriba a la izquierda del
            // cuadrado interior, índice 12) como el piso "limpio" que
            // tiene que dominar — los otros 8 tienen manchas/grietas
            // dibujadas y usarlos parejo se veía sucio. El panel de
            // círculos sigue como decoración rarísima (ver GetFloorTileFor).
            floorCleanTile = LoadTilesetTile(12);
            floorDirtyTiles = LoadTilesetTiles(13, 14, 24, 25, 26, 33, 34, 35);
            floorAccentTiles = LoadTilesetTiles(52, 53, 54, 61, 62, 63, 71, 72, 73, 80, 81, 82);
        }

        // Huecos — los índices salieron de leer el Tilemap "Tilemap - Holes"
        // ya pintado a mano en la escena (la referencia del diseñador) y
        // después seguir cada tile hasta su sprite real adentro de
        // Tileset.png. Qué es cada uno, mirando el dibujo:
        //   9, 21 -> CEJA lisa: ladrillo dibujado en la parte de arriba del
        //            tile y oscuro abajo. Son 2 variantes del mismo rol.
        //   10    -> CEJA con escalera asomando.
        //   22    -> CEJA con vigas de madera.
        //   20    -> INTERIOR: negro parejo, sin nada dibujado. Es el ÚNICO
        //            que va debajo de la ceja.
        //
        // El 21 estaba en el pool de INTERIOR, y como en realidad es una
        // ceja (tiene ladrillo dibujado arriba), pintaba franjas de pared
        // sueltas en medio del pozo — eso era el "paredes donde no van".
        //
        // Ojo con el numerito: estos son los índices de los ASSETS
        // (`Tileset_N.asset`) y NO coinciden con el número que lleva el
        // sprite adentro del Tileset.png — hay varios assets distintos
        // apuntando al mismo sprite (ej. `Tileset_9.asset` y
        // `Tileset_136.asset` son los dos la misma ceja). Si alguna vez hay
        // que tocar esto, no alcanza con mirar el nombre del sprite.
        holeTopPlainTiles = LoadTilesetTiles(9, 21);

        // Los dos dibujos de decoración de la ceja estaban juntos en un solo
        // pool y se sorteaba cualquiera. Ahora van SEPARADOS porque dejaron de
        // significar lo mismo: el 10 es la ESCALERA, y una escalera convierte
        // al hueco en un spawn de refuerzos (ver LadderSpawns); el 22 son las
        // vigas de madera cruzadas, que siguen siendo adorno y nada más.
        holeLadderTiles = LoadTilesetTiles(10);
        holeBeamTiles = LoadTilesetTiles(22);

        holeInteriorTiles = LoadTilesetTiles(20);
    }

    /// <summary>Carga un tile real del tileset de la mazmorra por índice —
    /// solo funciona en el Editor (`AssetDatabase` no existe en un build de
    /// verdad, mismo motivo que el fallback de la Tortuga en
    /// `WaveManager.GetPrefabForType`), pero el juego todavía está en etapa
    /// de prueba en el Editor, así que no es un problema hoy. Si en algún
    /// momento hace falta que funcione en un build real, habría que mover
    /// estas referencias a campos serializados en vez de cargarlas así.</summary>
    private Tile LoadTilesetTile(int index)
    {
        // Primero lo horneado: es lo ÚNICO que existe en un build.
        if (bakedTilesetTiles != null && index >= 0 && index < bakedTilesetTiles.Length)
        {
            Tile baked = bakedTilesetTiles[index];
            if (baked != null) return baked;
        }

#if UNITY_EDITOR
        // En el Editor se puede ir al asset directo. Sirve de red de
        // seguridad por si el horneado todavía no corrió (proyecto recién
        // abierto, escena sin guardar) — pero OJO: esta rama NO existe en un
        // build, así que si el juego depende solo de ella, el mapa sale
        // vacío. Ese era exactamente el bug.
        return UnityEditor.AssetDatabase.LoadAssetAtPath<Tile>($"Assets/2 Dungeon Tileset/1 Tiles/Tileset_{index}.asset");
#else
        return null;
#endif
    }

#if UNITY_EDITOR
    /// <summary>Cuántos `Tileset_N.asset` hay en la carpeta del tileset. Se
    /// hornean TODOS y no solo los que el código usa hoy: son referencias
    /// livianas (todas apuntan al mismo Tileset.png), y así el día que
    /// alguien agregue un índice nuevo en `SetupTiles` ya está disponible sin
    /// acordarse de volver a hornear.</summary>
    private const int TilesetAssetCount = 210;

    /// <summary>Llena `bakedTilesetTiles` leyendo los assets del tileset.
    ///
    /// Corre SOLO en el Editor, desde `OnValidate` — o sea que alcanza con
    /// abrir la escena y guardarla para que el build quede con las
    /// referencias adentro. No hay que arrastrar nada a mano.</summary>
    private void BakeTilesetReferences()
    {
        if (bakedTilesetTiles != null && bakedTilesetTiles.Length == TilesetAssetCount)
        {
            // Ya horneado y completo: no se vuelve a tocar, así no se ensucia
            // la escena marcándola como modificada en cada recompilación.
            bool anyMissing = false;
            for (int i = 0; i < bakedTilesetTiles.Length && !anyMissing; i++)
            {
                if (bakedTilesetTiles[i] == null) anyMissing = true;
            }
            if (!anyMissing) return;
        }

        Tile[] loaded = new Tile[TilesetAssetCount];
        int found = 0;

        for (int i = 0; i < TilesetAssetCount; i++)
        {
            loaded[i] = UnityEditor.AssetDatabase.LoadAssetAtPath<Tile>(
                $"Assets/2 Dungeon Tileset/1 Tiles/Tileset_{i}.asset");
            if (loaded[i] != null) found++;
        }

        if (found == 0) return;

        bakedTilesetTiles = loaded;
        UnityEditor.EditorUtility.SetDirty(this);
    }

    private void OnValidate()
    {
        BakeTilesetReferences();
        BakeDecorEntries();
    }

    /// <summary>Hornea la lista de rocas. ELEGIDA A MANO, no barriendo
    /// carpetas.
    ///
    /// Barrer las carpetas fue la primera versión y estaba mal por dos razones
    /// que solo se ven mirando el tileset: metía los cacharros de media celda
    /// (cuencos, botellas, velas), que como obstáculo sólido se leen como un
    /// error; y metía las ramas de "Blockage", que son la Barricada de la
    /// tienda. Las rocas salen de esa misma carpeta — Blockage 5 a 8 son masas
    /// de piedra, 1 a 4 son las ramas.
    ///
    /// Todas miden cerca de una celda, medido del dibujo: las de Blockage son
    /// de 14 a 16 px y las dos de "Other" de 11x13 y 11x14, sobre celdas de 16.
    /// No hay nada de dos celdas a propósito.
    ///
    /// Mismo patrón que `BakeTilesetReferences` y por el mismo motivo:
    /// `AssetDatabase` NO EXISTE en un build.</summary>
    private void BakeDecorEntries()
    {
        if (bakedDecorEntries != null && bakedDecorEntries.Length > 0) return;

        const string root = "Assets/2 Dungeon Tileset/2 Objects/";

        // Las cuatro de Blockage son las más grandes (casi la celda entera), así
        // que pesan el doble: son la roca típica, y las de "Other" la variante.
        string[] paths = { "Blockage/5.png", "Blockage/6.png", "Blockage/7.png", "Blockage/8.png", "Other/32.png", "Other/34.png" };
        int[] weights = { 2, 2, 2, 2, 1, 1 };

        List<DecorEntry> found = new List<DecorEntry>();

        for (int i = 0; i < paths.Length; i++)
        {
            Sprite sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(root + paths[i]);
            if (sprite == null) continue;

            // Mismo filtro que al colocar, pero acá para que la lista del
            // Inspector nazca limpia en vez de llenarse de cosas que después se
            // descartan en silencio en cada generación.
            if (wallsTilemap != null && !FitsInOneCell(sprite)) continue;

            found.Add(new DecorEntry { sprite = sprite, weight = weights[i] });
        }

        if (found.Count == 0) return;

        bakedDecorEntries = found.ToArray();
        UnityEditor.EditorUtility.SetDirty(this);
    }

#endif

    private Tile[] LoadTilesetTiles(params int[] indices)
    {
        List<Tile> result = new List<Tile>(indices.Length);
        foreach (int index in indices)
        {
            Tile tile = LoadTilesetTile(index);
            if (tile != null) result.Add(tile);
        }
        return result.ToArray();
    }

    private static Tile PickRandomTile(Tile[] options)
    {
        if (options == null || options.Length == 0) return null;
        return options[Random.Range(0, options.Length)];
    }

    private static Tile CreateFlatTile(Color color, Tile.ColliderType colliderType)
    {
        const int size = 16; // mismo Pixels Per Unit que el resto del tileset de la escena
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
        tex.SetPixels(pixels);
        tex.filterMode = FilterMode.Point;
        tex.Apply();

        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);

        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        tile.color = Color.white;
        tile.colliderType = colliderType;
        return tile;
    }

    private void ComputeBoundarySize()
    {
        int shortSide = Random.Range(minShortSide, maxShortSide + 1);
        int longSide = Mathf.Max(shortSide * 2, Mathf.CeilToInt(areaMultiplier * referenceArea / shortSide));

        bool horizontal = Random.value < 0.5f;
        boundaryWidth = horizontal ? longSide : shortSide;
        boundaryHeight = horizontal ? shortSide : longSide;
    }

    /// <summary>El techo de la torre: el nivel 0, donde pasa el tutorial.
    ///
    /// Es un solo recuadro de piso abierto, sin nada. Lo que ocurre arriba lo
    /// guiona `RooftopTutorial`: los paracaidas, los tres enemigos, la caja de
    /// la Sombra, el Centro que regala el gato y el meteorito del final.
    ///
    /// LO QUE NO PONE, Y POR QUE. Ni Grietas (el tutorial no se gana peleando),
    /// ni puerta con candados (la salida es el hueco del meteorito), ni huecos
    /// ni lava (nadie se cae de un techo por accidente en su primer minuto de
    /// juego), ni cofres ni cajas del generador — la unica caja del techo la
    /// pone el tutorial, y siempre suelta lo mismo.
    ///
    /// Las Grietas y la puerta de la escena se APAGAN en vez de destruirse: son
    /// objetos puestos a mano con sus Prefabs de jefe y de llave configurados, y
    /// recrearlos despues obligaria a adivinar cual era cual.</summary>
    private void GenerateRooftop()
    {
        zoneCenters.Clear();
        zoneBounds.Clear();
        riftZoneIndices.Clear();
        usedLootZones.Clear();

        FillRect(0, 0, boundaryWidth, boundaryHeight, wallTile);

        // EL TECHO ES CHICO, Y ESO NO ES UN AJUSTE DE COMODIDAD.
        //
        // La primera version lo sacaba del tamano del nivel (todo el rectangulo
        // menos un margen), y quedaba casi tan grande como un piso de la torre.
        // Eso rompia dos cosas a la vez:
        //
        // - La torre deja de leerse como una torre. Un edificio que termina en
        //   una azotea del tamano de sus pisos no tiene forma de torre; una que
        //   termina en punta, si. El techo es lo ULTIMO que el jugador ve antes
        //   de bajar, asi que es donde esa silueta se decide.
        // - El tutorial deja de funcionar. Con el techo grande, los huecos con
        //   escalera quedaban en esquinas opuestas a quince celdas del jugador
        //   — o sea fuera de la pantalla— y el gato hablaba de unos agujeros que
        //   nadie habia visto. El tamano no era un detalle estetico: era la
        //   razon por la que el jugador no encontraba lo que se le explicaba.
        //
        // Un tamano FIJO y no derivado del nivel: el techo no deberia crecer
        // porque el nivel 1 haya salido grande, son dos cosas sin relacion.
        CellRect roof = SnapRect(new CellRect
        {
            x = Mathf.Max(1, (boundaryWidth - RooftopWidth) / 2),
            y = Mathf.Max(1, (boundaryHeight - RooftopHeight) / 2),
            w = RooftopWidth,
            h = RooftopHeight,
        });

        CarveRectFloor(roof);

        zoneCenters.Add(roof.Center);
        zoneBounds.Add(roof);

        CarveRooftopLadderHoles(roof);

        Vector3 center = wallsTilemap.GetCellCenterWorld(new Vector3Int(roof.Center.x, roof.Center.y, 0));

        if (playerTransform != null)
        {
            playerTransform.position = new Vector3(center.x, center.y, playerTransform.position.z);
        }

        if (cameraFollow != null)
        {
            // Los limites son los del TECHO y no los del rectangulo entero: si
            // fueran los del rectangulo, la camara dejaria ver metros de pared
            // vacia alrededor de la azotea y el techo chico se perderia en el
            // medio de una pantalla enorme.
            cameraFollow.SetBounds(
                wallsTilemap.CellToWorld(new Vector3Int(roof.MinX - 1, roof.MinY - 1, 0)),
                wallsTilemap.CellToWorld(new Vector3Int(roof.MaxX + 1, roof.MaxY + 1, 0)));
        }

        HideSceneFurnitureForRooftop();

        RooftopTutorial.Begin(roof.Center, boundaryWidth, boundaryHeight);
    }

    /// <summary>Apaga todo lo que la escena trae puesto a mano, porque en el
    /// techo no va nada de eso.
    ///
    /// HACE FALTA PORQUE EL TECHO NO PASA POR `PlaceGameplayObjects`, que es
    /// quien normalmente reubica estas cosas. Sin esto se quedarian donde las
    /// dejo el Editor: cofres, cajas y estanterias flotando sobre el techo o
    /// enterrados en la pared del borde, y la jaula del gatito en un tutorial
    /// donde el gato todavia esta libre y hablando.
    ///
    /// Se APAGAN y no se destruyen: son objetos configurados a mano (prefabs de
    /// jefe, de llave, de loot) y recrearlos despues obligaria a adivinar cual
    /// era cual. El tutorial vuelve a prender lo poco que necesita — una caja y
    /// el Centro — y el nivel 1 arranca con la escena recargada de cero.</summary>
    private void HideSceneFurnitureForRooftop()
    {
        foreach (SpawnPointObjective rift in existingRifts)
        {
            if (rift != null) rift.gameObject.SetActive(false);
        }

        if (levelExitDoor != null) levelExitDoor.gameObject.SetActive(false);

        foreach (BreakableCrate crate in FindObjectsOfType<BreakableCrate>())
        {
            if (crate != null) crate.gameObject.SetActive(false);
        }

        foreach (Chest chest in FindObjectsOfType<Chest>())
        {
            if (chest != null) chest.gameObject.SetActive(false);
        }

        foreach (Bookshelf shelf in FindObjectsOfType<Bookshelf>())
        {
            if (shelf != null) shelf.gameObject.SetActive(false);
        }

        foreach (TrappedCat cage in FindObjectsOfType<TrappedCat>())
        {
            if (cage != null) cage.gameObject.SetActive(false);
        }

        // El Centro arranca apagado y lo vuelve a prender el tutorial cuando el
        // gato lo regala (ver `RooftopProps.SummonEnergyCenter`). Es el mismo
        // objeto de siempre, no una copia: tiene que serlo, porque es el que el
        // jugador va a cuidar en el nivel 1.
        foreach (EnergyCenterEffects center in FindObjectsOfType<EnergyCenterEffects>())
        {
            if (center != null) center.gameObject.SetActive(false);
        }
    }

    /// <summary>Los dos huecos CON ESCALERA del techo: por ahi suben los
    /// enemigos del tutorial.
    ///
    /// POR QUE NO SE LOS SACA DE LA NADA. Los enemigos podrian aparecer en
    /// cualquier lado con un destello y listo, pero entonces el tutorial no
    /// enseñaria nada sobre el mapa. Saliendo por una escalera, el jugador
    /// aprende de una las dos mitades de lo que una escalera significa: que por
    /// ahi suben refuerzos (ver `LadderSpawns`) y que ese agujero NO es por
    /// donde se baja. Las dos cosas le van a servir los diez niveles
    /// siguientes.
    ///
    /// Van en lados opuestos y lejos del centro para que el jugador tenga que
    /// girarse: con los dos juntos, pelear mirando a un solo lado alcanzaria.</summary>
    /// <summary>El hueco por el que el jugador baja al terminar el tutorial,
    /// abierto por el meteorito (ver `RooftopProps.DropSmilingMeteor`).
    ///
    /// SE PINTA CON LOS TILES DE VERDAD, no con un sprite dibujado aparte. Antes
    /// era un ovalo marron dibujado por codigo encima del piso, y al lado de los
    /// dos huecos con escalera que el techo ya tiene —esos si hechos con el
    /// tileset— se veia como una calcomania pegada: otro color, otra forma, otro
    /// estilo. El jugador tiene esos dos huecos a la vista todo el tutorial, asi
    /// que el tercero tenia que ser de la misma familia.
    ///
    /// NO PASA POR `PaintHole` a proposito, aunque la receta sea la misma (ceja
    /// arriba, interior abajo). `PaintHole` sortea decoracion, y las dos que
    /// puede poner dicen cosas que aca estarian mal: la escalera significa "por
    /// aca suben refuerzos" y las vigas cruzadas se leen como "tapado". Este
    /// hueco significa "por aca se baja", asi que va liso.</summary>
    public Vector2 CarveTutorialExitHole(Vector2Int bottomLeft)
    {
        if (holesTilemap == null) return Vector2.zero;

        // Dos de ancho por dos de alto: el minimo que deja ceja arriba y
        // agujero abajo, igual que los huecos con escalera.
        Vector3Int[] rim =
        {
            new Vector3Int(bottomLeft.x, bottomLeft.y + 1, 0),
            new Vector3Int(bottomLeft.x + 1, bottomLeft.y + 1, 0),
        };

        Vector3Int[] interior =
        {
            new Vector3Int(bottomLeft.x, bottomLeft.y, 0),
            new Vector3Int(bottomLeft.x + 1, bottomLeft.y, 0),
        };

        holesTilemap.SetTiles(rim, new TileBase[] { PickRandomTile(holeTopPlainTiles), PickRandomTile(holeTopPlainTiles) });
        holesTilemap.SetTiles(interior, new TileBase[] { PickRandomTile(holeInteriorTiles), PickRandomTile(holeInteriorTiles) });

        // Y se borra el piso de abajo. Sin esto el agujero queda dibujado
        // ENCIMA del piso en vez de ser un agujero EN el piso, que es la
        // diferencia entre un pozo y una mancha.
        if (floorVisualTilemap != null)
        {
            floorVisualTilemap.SetTiles(rim, new TileBase[rim.Length]);
            floorVisualTilemap.SetTiles(interior, new TileBase[interior.Length]);
        }

        // El centro del INTERIOR, no el del hueco entero: es el agujero de
        // verdad, y es adonde tiene que caer el jugador. Apuntar al medio
        // incluiria la ceja, que es pared.
        Vector3 a = holesTilemap.GetCellCenterWorld(interior[0]);
        Vector3 b = holesTilemap.GetCellCenterWorld(interior[1]);

        return new Vector2((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f);
    }

    private void CarveRooftopLadderHoles(CellRect roof)
    {
        if (holesTilemap == null) return;

        // 2x2 es el minimo que deja ceja arriba y agujero abajo, que es lo que
        // `PaintHole` necesita para poder apoyar la escalera en el borde.
        bool[,] mask = new bool[2, 2];
        mask[0, 0] = mask[1, 0] = mask[0, 1] = mask[1, 1] = true;

        // CERCA DEL CENTRO, o sea cerca de donde aparece el jugador.
        //
        // Antes iban pegados a las esquinas del techo, y con el techo grande eso
        // los dejaba fuera de la pantalla: el gato explicaba unos agujeros que
        // el jugador no tenia delante. Ahora caen a tres celdas del centro, uno
        // a cada lado, asi que estan a la vista desde el primer cuadro y el
        // dialogo habla de algo que se esta mirando.
        //
        // A los lados y no arriba y abajo: el techo es mas ancho que alto, asi
        // que en horizontal entran los dos sin pegarse al borde.
        Vector2Int center = roof.Center;

        PaintHole(mask, center.x - HoleDistanceFromCenter - 1, center.y + 1, forceLadder: true);
        PaintHole(mask, center.x + HoleDistanceFromCenter, center.y - 2, forceLadder: true);
    }

    /// <summary>Medidas del techo, en celdas. Chico a proposito — ver el
    /// comentario de `GenerateRooftop`.</summary>
    private const int RooftopWidth = 17;
    private const int RooftopHeight = 13;

    /// <summary>A cuantas celdas del centro caen los huecos con escalera. Lo
    /// bastante cerca para verse de entrada, lo bastante lejos para que el
    /// jugador no aparezca encima de uno.</summary>
    private const int HoleDistanceFromCenter = 3;

    private void Generate()
    {
        zoneCenters.Clear();
        zoneBounds.Clear();
        riftZoneIndices.Clear();
        usedLootZones.Clear();

        // 1) Todo sólido — a partir de acá solo se "talla" piso, nunca se
        // agrega pared de nuevo, así que cualquier celda que no se toque
        // queda sellada por default (incluido el borde completo).
        FillRect(0, 0, boundaryWidth, boundaryHeight, wallTile);

        // 2) Zonas esparcidas por todo el rectángulo — muestreo con rechazo
        // (cada centro nuevo tiene que quedar razonablemente lejos de los
        // que ya existen), no una fila/columna recta. Cada una se talla
        // como un "blob" irregular, no un rectángulo limpio.
        int numZones = Random.Range(minZones, maxZones + 1);
        int minSeparation = Mathf.Max(minZoneSize, maxZoneSize) + corridorWidth;
        int minX = boundaryMargin + maxZoneSize;
        int maxX = Mathf.Max(minX + 1, boundaryWidth - boundaryMargin - maxZoneSize);
        int minY = boundaryMargin + maxZoneSize;
        int maxY = Mathf.Max(minY + 1, boundaryHeight - boundaryMargin - maxZoneSize);

        for (int i = 0; i < numZones; i++)
        {
            Vector2Int candidate = new Vector2Int(Random.Range(minX, maxX), Random.Range(minY, maxY));

            for (int attempt = 0; attempt < 30; attempt++)
            {
                bool farEnough = true;
                foreach (Vector2Int existing in zoneCenters)
                {
                    if (((Vector2)(candidate - existing)).magnitude < minSeparation)
                    {
                        farEnough = false;
                        break;
                    }
                }
                if (farEnough) break;

                candidate = new Vector2Int(Random.Range(minX, maxX), Random.Range(minY, maxY));
            }

            zoneCenters.Add(candidate);
            zoneBounds.Add(CarveRoom(candidate, Random.Range(minZoneSize, maxZoneSize + 1)));
        }

        // 2b) Relieves e islas de pared, ANTES de los pasillos a propósito:
        // así, si un relieve llegara a morder justo por donde después entra
        // un pasillo, el pasillo lo vuelve a tallar y la conectividad del
        // árbol de expansión queda garantizada igual.
        for (int i = 0; i < zoneCenters.Count; i++)
        {
            AddWallBumps(zoneBounds[i], zoneCenters[i]);
            if (Random.value < wallIslandChancePerZone) AddWallIsland(zoneBounds[i], zoneCenters[i]);
        }

        // 3) Conectividad: árbol de expansión mínima — nunca queda nada
        // aislado, y a diferencia de una cadena en secuencia se ramifica
        // (cada zona se conecta a la más cercana YA conectada, no
        // necesariamente a "la anterior"). Sin aristas extra de más: dos
        // pasillos corriendo cerca uno del otro dejaban paredes angostas
        // entre sí que el tileset no puede representar bien.
        List<Edge> edges = BuildConnectivity(zoneCenters);
        foreach (Edge edge in edges)
        {
            CarveCorridor(zoneCenters[edge.a], zoneCenters[edge.b]);
        }

        // 4) Elegimos hasta 5 zonas bien separadas entre sí (muestreo
        // greedy del punto más alejado de todos los ya elegidos): la
        // primera para el inicio del jugador, las 3 del medio para las
        // Grietas, la última para la puerta final del nivel.
        List<int> spread = PickSpreadOutZones(Mathf.Min(5, zoneCenters.Count));

        startZoneIndex = spread.Count > 0 ? spread[0] : 0;
        endZoneIndex = spread.Count > 1 ? spread[spread.Count - 1] : startZoneIndex;

        for (int i = 1; i < spread.Count - 1; i++) riftZoneIndices.Add(spread[i]);

        int guard = 0;
        while (riftZoneIndices.Count < 3 && zoneCenters.Count > 0 && guard < 200)
        {
            guard++;
            int candidate = Random.Range(0, zoneCenters.Count);
            if (!riftZoneIndices.Contains(candidate)) riftZoneIndices.Add(candidate);
        }

        // 5) Pasillo de salida — sale de la zona de la puerta hacia afuera,
        // a un pedazo del mapa que todavía era pared maciza. Va ANTES de los
        // huecos a propósito: así el anillo de piso que exige
        // `IsHoleSpotClear` también lo protege de que un hueco lo tape.
        exitCorridorEnd = null;
        ExitHole.ClearAll();
        CarveExitCorridor();

        // 6) Huecos — nunca en la zona del jugador ni en las de las
        // Grietas/puerta final (no queremos arriesgar bloquear el único
        // acceso a algo importante), al azar en el resto.
        if (holesTilemap != null && holeTopPlainTiles.Length > 0 && holeInteriorTiles.Length > 0)
        {
            for (int i = 0; i < zoneCenters.Count; i++)
            {
                if (i == startZoneIndex || i == endZoneIndex || riftZoneIndices.Contains(i)) continue;
                if (Random.value >= holeChancePerZone) continue;

                int holes = Random.Range(minHolesPerZone, Mathf.Max(minHolesPerZone, maxHolesPerZone) + 1);
                for (int k = 0; k < holes; k++) CarveHole(zoneBounds[i]);
            }
        }
    }

    /// <summary>Elige "count" zonas tratando de maximizar qué tan lejos
    /// están entre sí (en cada paso, agrega la zona cuya distancia MÍNIMA a
    /// todas las ya elegidas sea la más grande posible) — para repartir el
    /// inicio del jugador, las Grietas y la puerta final lo más separados
    /// posible entre ellos.</summary>
    private List<int> PickSpreadOutZones(int count)
    {
        List<int> picked = new List<int>();
        if (zoneCenters.Count == 0 || count <= 0) return picked;

        picked.Add(Random.Range(0, zoneCenters.Count));

        while (picked.Count < count && picked.Count < zoneCenters.Count)
        {
            int bestIndex = -1;
            float bestMinDist = -1f;

            for (int i = 0; i < zoneCenters.Count; i++)
            {
                if (picked.Contains(i)) continue;

                float minDist = float.MaxValue;
                foreach (int p in picked)
                {
                    float d = ((Vector2)(zoneCenters[i] - zoneCenters[p])).sqrMagnitude;
                    if (d < minDist) minDist = d;
                }

                if (minDist > bestMinDist)
                {
                    bestMinDist = minDist;
                    bestIndex = i;
                }
            }

            if (bestIndex < 0) break;
            picked.Add(bestIndex);
        }

        return picked;
    }

    /// <summary>Árbol de expansión mínima por el algoritmo de Prim
    /// (distancia entre centros) sobre las zonas — conecta cada una a la
    /// más cercana YA conectada, así el mapa se ramifica en vez de ser un
    /// único pasillo en secuencia, pero SIN loops/aristas extra (eso dejaba
    /// pasillos corriendo cerca uno del otro, con paredes angostas raras
    /// entre sí).</summary>
    private List<Edge> BuildConnectivity(List<Vector2Int> centers)
    {
        List<Edge> edges = new List<Edge>();
        int n = centers.Count;
        if (n <= 1) return edges;

        List<int> connected = new List<int> { 0 };
        List<int> remaining = new List<int>();
        for (int i = 1; i < n; i++) remaining.Add(i);

        while (remaining.Count > 0)
        {
            float bestDist = float.MaxValue;
            int bestFrom = -1;
            int bestRemainingIndex = -1;

            for (int ci = 0; ci < connected.Count; ci++)
            {
                for (int ri = 0; ri < remaining.Count; ri++)
                {
                    float d = ((Vector2)(centers[connected[ci]] - centers[remaining[ri]])).sqrMagnitude;
                    if (d < bestDist)
                    {
                        bestDist = d;
                        bestFrom = connected[ci];
                        bestRemainingIndex = ri;
                    }
                }
            }

            int bestTo = remaining[bestRemainingIndex];
            edges.Add(new Edge { a = bestFrom, b = bestTo });
            connected.Add(bestTo);
            remaining.RemoveAt(bestRemainingIndex);
        }

        // Antes acá se agregaba una arista extra por zona hacia su vecino
        // más cercano (para meter loops/bifurcaciones) — la saqué: con eso
        // activado, una zona podía terminar con 2 pasillos saliendo hacia
        // direcciones parecidas pero no exactamente iguales, y la pared
        // angosta que quedaba entre esos dos pasillos casi pegados era
        // candidata directa a la "escalera con huecos" que se reportó. El
        // árbol de expansión mínima solo (sin esta arista extra) garantiza
        // que entre dos zonas cualquiera hay ALGO como mucho un camino de
        // pasillos — nunca dos corriendo cerca uno del otro.
        return edges;
    }

    /// <summary>Alinea los bordes de un rectángulo (hacia afuera) a
    /// múltiplos de `shapeQuantum`. Es LA red de seguridad de todo el
    /// generador: si absolutamente todo lo que se talla y lo que se rellena
    /// pasa por acá, entonces cualquier escalón del contorno mide como
    /// mínimo un cuanto, y nunca aparece el escalón de 1 celda que el
    /// tileset no sabe dibujar (sus piezas de esquina necesitan una corrida
    /// de 2-3 celdas entre un giro y el siguiente). Ese fue justo el motivo
    /// por el que una versión anterior tuvo que dejar las salas como
    /// rectángulos pelados y los pasillos en L fija; con el alineado se
    /// pueden tener formas recortadas SIN volver a aquel bug.</summary>
    private CellRect SnapRect(CellRect r)
    {
        int q = Mathf.Max(1, shapeQuantum);
        int minX = Mathf.FloorToInt(r.MinX / (float)q) * q;
        int minY = Mathf.FloorToInt(r.MinY / (float)q) * q;
        int maxX = Mathf.CeilToInt(r.MaxX / (float)q) * q;
        int maxY = Mathf.CeilToInt(r.MaxY / (float)q) * q;
        return new CellRect { x = minX, y = minY, w = maxX - minX, h = maxY - minY };
    }

    /// <summary>Sala = varios rectángulos alineados superpuestos, así el
    /// contorno sale recortado en vez de ser un cuadrado pelado. Cada lóbulo
    /// se sortea con el centro a lo sumo a medio tamaño del centro de la
    /// sala y midiendo como mínimo medio tamaño, así que SIEMPRE pisa el
    /// rectángulo principal — no puede quedar un pedazo de piso suelto.
    /// Devuelve la caja que envuelve todo lo tallado.</summary>
    private CellRect CarveRoom(Vector2Int center, int baseSize)
    {
        CellRect main = SnapRect(new CellRect
        {
            x = center.x - baseSize / 2,
            y = center.y - baseSize / 2,
            w = baseSize,
            h = baseSize,
        });
        CarveRectFloor(main);

        int minX = main.MinX, minY = main.MinY, maxX = main.MaxX, maxY = main.MaxY;

        int lobes = Random.Range(Mathf.Max(0, roomMinLobes), Mathf.Max(roomMinLobes, roomMaxLobes) + 1);
        int halfSize = Mathf.Max(1, baseSize / 2);

        for (int i = 0; i < lobes; i++)
        {
            int lw = Random.Range(halfSize, baseSize + 1);
            int lh = Random.Range(halfSize, baseSize + 1);
            int ox = Random.Range(-halfSize, halfSize + 1);
            int oy = Random.Range(-halfSize, halfSize + 1);

            CellRect lobe = SnapRect(new CellRect
            {
                x = center.x + ox - lw / 2,
                y = center.y + oy - lh / 2,
                w = lw,
                h = lh,
            });
            CarveRectFloor(lobe);

            minX = Mathf.Min(minX, lobe.MinX);
            minY = Mathf.Min(minY, lobe.MinY);
            maxX = Mathf.Max(maxX, lobe.MaxX);
            maxY = Mathf.Max(maxY, lobe.MaxY);
        }

        return new CellRect { x = minX, y = minY, w = maxX - minX, h = maxY - minY };
    }

    /// <summary>Pasillo entre dos puntos: ancho al azar (alineado) y, a
    /// veces, un punto intermedio que le mete dos quiebres en vez de uno.
    /// Como cada tramo pasa por `SnapRect`, dos tramos paralelos del mismo
    /// pasillo nunca pueden dejar entre sí una pared de 1 celda — como
    /// mucho quedan pegados (se fusionan) o separados por un cuanto entero,
    /// que el tileset sí sabe dibujar por las dos caras.</summary>
    private void CarveCorridor(Vector2Int from, Vector2Int to)
    {
        int q = Mathf.Max(1, shapeQuantum);
        int rawWidth = Random.Range(corridorWidth, Mathf.Max(corridorWidth, corridorWidthMax) + 1);
        int width = Mathf.Max(q, Mathf.RoundToInt(rawWidth / (float)q) * q);

        if (Random.value < corridorDoglegChance)
        {
            // Un punto cualquiera de la caja que envuelve a los dos extremos
            // (no una de sus esquinas, que daría la misma L de siempre) —
            // cortar el recorrido ahí lo deja con dos o tres quiebres.
            Vector2Int mid = new Vector2Int(
                Random.Range(Mathf.Min(from.x, to.x), Mathf.Max(from.x, to.x) + 1),
                Random.Range(Mathf.Min(from.y, to.y), Mathf.Max(from.y, to.y) + 1));

            if (mid != from && mid != to)
            {
                CarveCorridorLeg(from, mid, width);
                CarveCorridorLeg(mid, to, width);
                return;
            }
        }

        CarveCorridorLeg(from, to, width);
    }

    /// <summary>Un tramo en L (horizontal y después vertical, o al revés —
    /// se sortea, antes era siempre el mismo orden).</summary>
    private void CarveCorridorLeg(Vector2Int from, Vector2Int to, int width)
    {
        int half = Mathf.Max(1, width / 2);
        bool horizontalFirst = Random.value < 0.5f;

        int xMin = Mathf.Min(from.x, to.x);
        int xMax = Mathf.Max(from.x, to.x);
        int yMin = Mathf.Min(from.y, to.y);
        int yMax = Mathf.Max(from.y, to.y);

        // El codo va en la punta que corresponda según el orden sorteado,
        // para que los dos tramos siempre se toquen.
        int horizontalY = horizontalFirst ? from.y : to.y;
        int verticalX = horizontalFirst ? to.x : from.x;

        CarveRectFloor(SnapRect(new CellRect { x = xMin, y = horizontalY - half, w = (xMax - xMin) + 1, h = width }));
        CarveRectFloor(SnapRect(new CellRect { x = verticalX - half, y = yMin, w = width, h = (yMax - yMin) + 1 }));
    }

    /// <summary>Un bloque de pared suelto en el medio de la sala. Se exige
    /// que TODO su contorno (el bloque agrandado un cuanto por cada lado)
    /// sea piso antes de rellenarlo — con ese anillo de piso alrededor
    /// garantizado, cualquier camino que antes lo cruzaba ahora lo puede
    /// rodear, así que es imposible que corte el paso. Eso es lo que pidió
    /// el usuario: se ve como un hueco en medio del mapa pero rodeado de
    /// pared, sin arriesgar nada.</summary>
    /// <summary>True si el rectángulo tiene pared pegada en alguno de sus
    /// cuatro lados. Es lo que distingue un mordisco en el borde de la sala
    /// (sale de la pared, se lee como parte de ella) de un bloque suelto en
    /// medio del piso.
    ///
    /// Solo mira los lados, no las esquinas: una pared que toca únicamente por
    /// la diagonal no sostiene nada, y el bloque se seguiría viendo suelto.</summary>
    private bool TouchesExistingWall(CellRect rect)
    {
        for (int x = rect.MinX; x < rect.MaxX; x++)
        {
            if (HasWallAt(x, rect.MinY - 1)) return true;
            if (HasWallAt(x, rect.MaxY)) return true;
        }

        for (int y = rect.MinY; y < rect.MaxY; y++)
        {
            if (HasWallAt(rect.MinX - 1, y)) return true;
            if (HasWallAt(rect.MaxX, y)) return true;
        }

        return false;
    }

    private bool HasWallAt(int x, int y)
    {
        if (x < 0 || x >= boundaryWidth || y < 0 || y >= boundaryHeight) return false;

        return wallsTilemap.GetTile(new Vector3Int(x, y, 0)) != null;
    }

    private void AddWallIsland(CellRect roomBounds, Vector2Int keepClear)
    {
        int q = Mathf.Max(1, shapeQuantum);

        for (int attempt = 0; attempt < 10; attempt++)
        {
            int iw = Random.Range(1, 3) * q;
            int ih = Random.Range(1, 3) * q;

            int spanX = roomBounds.w - iw - q * 2;
            int spanY = roomBounds.h - ih - q * 2;
            if (spanX <= 0 || spanY <= 0) return; // sala demasiado chica

            CellRect island = SnapRect(new CellRect
            {
                x = roomBounds.MinX + q + Random.Range(0, spanX + 1),
                y = roomBounds.MinY + q + Random.Range(0, spanY + 1),
                w = iw,
                h = ih,
            });

            if (RectCovers(island, keepClear, q)) continue;
            if (!IsAreaAllFloor(island.MinX - q, island.MinY - q, island.w + q * 2, island.h + q * 2)) continue;

            FillWallRect(island);
            return;
        }
    }

    /// <summary>True si el rectángulo (agrandado `margin` por lado) tapa ese
    /// punto. Se usa para no poner nunca pared encima del centro de una
    /// zona: ahí se spawnean el jugador, la puerta de salida, el Centro de
    /// Energía y las Grietas (ver `PlaceGameplayObjects`).</summary>
    private static bool RectCovers(CellRect r, Vector2Int p, int margin)
    {
        return p.x >= r.MinX - margin && p.x < r.MaxX + margin
            && p.y >= r.MinY - margin && p.y < r.MaxY + margin;
    }

    private bool CoversAnyZoneCenter(CellRect r, int margin)
    {
        foreach (Vector2Int center in zoneCenters)
        {
            if (RectCovers(r, center, margin)) return true;
        }

        return false;
    }

    /// <summary>Relieves: mordiscos de pared pegados al borde de la sala,
    /// para que el contorno no sea una línea limpia. Se limitan a un tercio
    /// del fondo y a la mitad del largo del lado, así siempre queda la mayor
    /// parte de la sala libre de un tirón y el mordisco no puede aislar
    /// nada; además los pasillos se tallan DESPUÉS (ver `Generate`), así que
    /// si uno entra justo por ahí, se vuelve a abrir solo.</summary>
    private void AddWallBumps(CellRect roomBounds, Vector2Int keepClear)
    {
        int q = Mathf.Max(1, shapeQuantum);
        if (roomBounds.w < q * 4 || roomBounds.h < q * 4) return;

        for (int i = 0; i < wallBumpsPerZone; i++)
        {
            if (Random.value >= wallBumpChance) continue;

            bool vertical = Random.value < 0.5f;
            int depth = Random.Range(1, Mathf.Max(2, (vertical ? roomBounds.h : roomBounds.w) / (q * 3) + 1)) * q;
            int length = Random.Range(1, Mathf.Max(2, (vertical ? roomBounds.w : roomBounds.h) / (q * 2) + 1)) * q;

            CellRect bump;
            if (vertical)
            {
                bool fromTop = Random.value < 0.5f;
                bump = new CellRect
                {
                    x = roomBounds.MinX + Random.Range(0, Mathf.Max(1, roomBounds.w - length + 1)),
                    y = fromTop ? roomBounds.MaxY - depth : roomBounds.MinY,
                    w = length,
                    h = depth,
                };
            }
            else
            {
                bool fromLeft = Random.value < 0.5f;
                bump = new CellRect
                {
                    x = fromLeft ? roomBounds.MinX : roomBounds.MaxX - depth,
                    y = roomBounds.MinY + Random.Range(0, Mathf.Max(1, roomBounds.h - length + 1)),
                    w = depth,
                    h = length,
                };
            }

            CellRect snapped = SnapRect(bump);
            if (RectCovers(snapped, keepClear, q)) continue;

            // UN RELIEVE TIENE QUE SALIR DE UNA PARED. Si no toca ninguna, no
            // es un relieve: es una losa de pared flotando en medio del piso.
            //
            // Pasaba seguido y no era un caso raro. Las cajas de las zonas se
            // SOLAPAN, así que un relieve anclado al borde de la zona A cae
            // tranquilamente en medio del piso que ya talló la zona B. Y como
            // acá no se miraba nada del terreno, se rellenaba igual: salían
            // barras sueltas de dos celdas de alto, a veces pegadas entre sí,
            // que encima el autotileado dibuja con las piezas de "arriba de
            // una pared" porque no hay pieza para una pared de dos celdas
            // suelta — de ahí que se vieran como repisas y no como muros.
            if (!TouchesExistingWall(snapped)) continue;

            FillWallRect(snapped);
        }
    }

    /// <summary>Talla el pasillo de salida: sale de la zona de la puerta
    /// hacia afuera, hacia un pedazo del mapa que todavía era pared maciza,
    /// y termina en un callejón sin salida. La puerta va en la boca y el
    /// trigger de pasar de nivel al fondo, así el jugador la abre y después
    /// tiene que recorrerlo entero.
    ///
    /// Se prueban las 4 direcciones en orden al azar (puede salir para
    /// arriba, abajo, izquierda o derecha) y a veces con un quiebre a mitad
    /// de camino. Se exige que TODO el tramo nuevo —más un margen de 2
    /// celdas alrededor— sea pared sin tocar: así nunca desemboca en otra
    /// sala ni queda corriendo pegado a un pasillo que ya existía.</summary>
    private void CarveExitCorridor()
    {
        exitCorridorDoor = null;
        if (zoneCenters.Count == 0) return;

        // A propósito SIN alinear a `shapeQuantum`: este pasillo es un túnel
        // recto tallado en pared virgen (se exige un margen de 2 celdas de
        // pared alrededor, ver IsAreaAllWall), y en un túnel recto el
        // autotileado de los costados son dos corridas largas rectas, que el
        // tileset dibuja perfecto aunque midan 1 de ancho. El alineado hace
        // falta para los contornos recortados de las salas, no acá — y si se
        // aplicara, el pasillo nunca podría medir menos de 2.
        int width = Mathf.Max(1, exitCorridorWidth);

        // La zona "del final" la elige `PickSpreadOutZones` por estar lo más
        // lejos posible de todo, y eso la deja casi siempre pegada al borde
        // del mapa — justo donde no hay lugar para tallar un pasillo largo
        // hacia afuera. Si no entra ahí, se prueba en las demás, de más
        // lejos a más cerca del arranque, para que la salida igual quede
        // lejos. Sin este respaldo el pasillo salía en apenas 1 de cada 3
        // mapas y el resto caía al comportamiento viejo sin avisar.
        foreach (int zone in ExitZoneCandidates())
        {
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            for (int i = dirs.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                Vector2Int tmp = dirs[i];
                dirs[i] = dirs[j];
                dirs[j] = tmp;
            }

            foreach (Vector2Int dir in dirs)
            {
                if (!TryCarveExitCorridor(zone, dir, width)) continue;

                endZoneIndex = zone;
                return;
            }
        }
    }

    private List<int> ExitZoneCandidates()
    {
        List<int> candidates = new List<int> { endZoneIndex };

        List<int> rest = new List<int>();
        for (int i = 0; i < zoneCenters.Count; i++)
        {
            if (i == endZoneIndex || i == startZoneIndex) continue;
            rest.Add(i);
        }

        Vector2Int start = zoneCenters[startZoneIndex];
        rest.Sort((a, b) => (zoneCenters[b] - start).sqrMagnitude.CompareTo((zoneCenters[a] - start).sqrMagnitude));

        candidates.AddRange(rest);
        return candidates;
    }

    private bool TryCarveExitCorridor(int zoneIndex, Vector2Int dir, int width)
    {
        Vector2Int center = zoneCenters[zoneIndex];
        // División entera pelada, SIN Mathf.Max(1, ...): con ancho 1 el
        // "medio" tiene que ser 0, si no el pasillo queda corrido una celda
        // respecto del centro de la sala.
        int half = width / 2;

        // La boca es la primera celda de PARED saliendo del centro de la
        // sala — o sea, donde el piso de verdad se termina. Antes se usaba
        // el borde de la caja que envuelve la sala y hacía falta un tramo
        // "conector" para llegar hasta ahí; ese conector cortaba por adentro
        // de la caja y a veces dejaba una tirita de pared de 1 celda al
        // costado, que el tileset no sabe dibujar. Sondeando el piso real no
        // hace falta ningún conector: el túnel ya arranca pegado a la sala.
        Vector2Int probe = center;
        for (int step = 0; step < 200 && IsOpenFloorCell(probe + dir); step++) probe += dir;
        Vector2Int mouth = probe + dir;

        // Se prueba del más largo al más corto y se usa el primero que
        // entre, en vez de sortear UN largo y descartar la dirección entera
        // si justo ese no daba. Sorteando, el pasillo salía en apenas 1 de
        // cada 4 mapas; así entra en casi todos, y además queda siempre lo
        // más largo que el lugar permita, que es lo que se busca.
        int length = 0;
        CellRect legA = default;
        int maxLength = Mathf.Max(exitCorridorMinLength, exitCorridorMaxLength);
        for (int candidate = maxLength; candidate >= exitCorridorMinLength; candidate--)
        {
            CellRect rect = CorridorRect(mouth, dir, candidate, half, width);
            if (!IsAreaAllWall(rect, 2, dir)) continue;

            length = candidate;
            legA = rect;
            break;
        }

        if (length == 0) return false;

        CellRect legB = default;
        // UN CODO DE LARGO CERO NO ES UN CODO, Y ANTES ROMPIA EL NIVEL ENTERO.
        //
        // Sin el chequeo de largo, un Bend Length en 0 pasaba igual por todo lo
        // de abajo: el rectangulo vacio daba "toda pared" por bueno, el pasillo
        // no se movia ni una celda... pero `lastDir` quedaba apuntando al GIRO.
        // Y `lastDir` es lo que define donde esta el fondo del pasillo, asi que
        // el fondo terminaba calculado una celda de costado, DENTRO de la pared.
        //
        // Desde ahi se caia todo lo que mira ese fondo: `CarveLevelExitHole` no
        // encontraba piso y se iba sin tallar nada (sin hueco y sin escalera al
        // nivel siguiente), y `PlaceDormantEnergyCenter` sacaba una diagonal
        // contra la pared y tampoco creaba nada. Dos cosas desaparecidas y
        // ningun aviso, por un campo en cero que se lee como inofensivo.
        //
        // Apagar el codo se hace con Bend Chance en 0; el largo en 0 ahora
        // significa lo mismo en vez de romper.
        bool bend = exitCorridorBendLength >= 1 && Random.value < exitCorridorBendChance;
        Vector2Int tip = mouth + dir * length;
        // Con qué dirección terminó el pasillo — después del quiebre ya no es
        // la original, y es la que hay que restarle a "tip" (que queda una
        // celda PASADO el final) para dar con la última celda tallada.
        Vector2Int lastDir = dir;

        if (bend)
        {
            Vector2Int turn = Random.value < 0.5f
                ? new Vector2Int(-dir.y, dir.x)
                : new Vector2Int(dir.y, -dir.x);

            legB = CorridorRect(tip, turn, exitCorridorBendLength, half, width);
            if (IsAreaAllWall(legB, 2, turn))
            {
                tip += turn * exitCorridorBendLength;
                lastDir = turn;
            }
            else
            {
                bend = false;
            }
        }

        // Recién acá se toca el mapa: todo lo de arriba fue verificación, así
        // que si algo no daba no quedó nada a medio tallar.
        CarveRectFloor(legA);
        if (bend) CarveRectFloor(legB);

        // Se anotan para poder prohibirlos después (ver `ReserveExitCorridor`).
        // Va acá y no al calcularlos porque arriba todo era verificación: hasta
        // esta línea el pasillo podía no existir.
        exitCorridorRects.Clear();
        exitCorridorRects.Add(legA);
        if (bend) exitCorridorRects.Add(legB);

        // Y LA CELDA DE ACCESO, la de la sala pegada a la boca.
        //
        // No es una exageracion por las dudas: es el otro lugar donde una roca
        // sella el pasillo igual de bien. Adentro del tunel no puede caer
        // ninguna —`HasRoomToWalkAround` exige piso por los cuatro lados y ahi
        // dos son pared— pero en la celda de acceso los cuatro vecinos SI son
        // piso, asi que pasa el filtro sin problema. Y por esa celda hay que
        // pasar si o si para entrar.
        //
        // Es, de hecho, el unico lugar donde la roca podia caer: por eso el
        // nivel salio sellado aunque ya hubiera una regla para evitarlo.
        exitCorridorRects.Add(CorridorRect(mouth - dir, dir, 1, half, width));

        // La puerta un par de celdas adentro del túnel, para que se vea
        // claramente parada EN el pasillo y no en el borde de la sala.
        exitCorridorDoor = new Vector3Int(mouth.x + dir.x * 2, mouth.y + dir.y * 2, 0);
        exitCorridorEnd = new Vector3Int(tip.x - lastDir.x, tip.y - lastDir.y, 0);
        exitCorridorStep = lastDir;
        exitCorridorFirstStep = dir;
        return true;
    }

    /// <summary>El rectángulo de un tramo de pasillo que arranca en "from" y
    /// avanza "length" celdas en "dir", centrado a lo ancho.</summary>
    private static CellRect CorridorRect(Vector2Int from, Vector2Int dir, int length, int half, int width)
    {
        if (dir.y > 0) return new CellRect { x = from.x - half, y = from.y, w = width, h = length };
        if (dir.y < 0) return new CellRect { x = from.x - half, y = from.y - length + 1, w = width, h = length };
        if (dir.x > 0) return new CellRect { x = from.x, y = from.y - half, w = length, h = width };
        return new CellRect { x = from.x - length + 1, y = from.y - half, w = length, h = width };
    }

    /// <summary>True si todo el rectángulo sigue siendo pared sin tocar y
    /// está bien adentro del límite. El margen extra alrededor sirve para
    /// que el pasillo nuevo no quede corriendo pegado a una sala o a un
    /// pasillo que ya existía (eso dejaría una pared finita entre los dos).
    ///
    /// Clave: el margen NO se aplica del lado por donde el pasillo ENTRA,
    /// porque justo ahí está la sala de la que sale — que obviamente es
    /// piso. Aplicándolo a los cuatro lados por igual, la comprobación
    /// fallaba siempre y el pasillo de salida no se tallaba nunca.</summary>
    private bool IsAreaAllWall(CellRect r, int margin, Vector2Int entryDir)
    {
        int fromX = r.MinX - (entryDir.x > 0 ? 0 : margin);
        int toX = r.MaxX + (entryDir.x < 0 ? 0 : margin);
        int fromY = r.MinY - (entryDir.y > 0 ? 0 : margin);
        int toY = r.MaxY + (entryDir.y < 0 ? 0 : margin);

        for (int x = fromX; x < toX; x++)
        {
            for (int y = fromY; y < toY; y++)
            {
                if (x < boundaryMargin || x >= boundaryWidth - boundaryMargin) return false;
                if (y < boundaryMargin || y >= boundaryHeight - boundaryMargin) return false;
                if (wallsTilemap.GetTile(new Vector3Int(x, y, 0)) == null) return false;
            }
        }

        return true;
    }

    /// <summary>True si TODAS las celdas del área son piso. Sin recortar
    /// contra el borde a propósito: una celda fuera del mapa cuenta como no
    /// piso, que es lo correcto para los chequeos de contorno.</summary>
    private bool IsAreaAllFloor(int x0, int y0, int w, int h)
    {
        for (int x = x0; x < x0 + w; x++)
        {
            for (int y = y0; y < y0 + h; y++)
            {
                if (x < 0 || x >= boundaryWidth || y < 0 || y >= boundaryHeight) return false;
                if (wallsTilemap.GetTile(new Vector3Int(x, y, 0)) != null) return false;
            }
        }

        return true;
    }

    /// <summary>Vuelve a poner pared en un rectángulo (lo contrario de
    /// `CarveRectFloor`) y de paso le saca el tile de piso visual, que si no
    /// quedaría dibujado abajo de la pared.</summary>
    private void FillWallRect(CellRect r)
    {
        int minX = Mathf.Max(boundaryMargin, r.MinX);
        int minY = Mathf.Max(boundaryMargin, r.MinY);
        int maxX = Mathf.Min(boundaryWidth - boundaryMargin, r.MaxX);
        int maxY = Mathf.Min(boundaryHeight - boundaryMargin, r.MaxY);

        int w = maxX - minX;
        int h = maxY - minY;
        if (w <= 0 || h <= 0) return;

        Vector3Int[] positions = new Vector3Int[w * h];
        TileBase[] walls = new TileBase[positions.Length];
        int index = 0;
        for (int x = minX; x < maxX; x++)
        {
            for (int y = minY; y < maxY; y++)
            {
                positions[index] = new Vector3Int(x, y, 0);
                walls[index] = wallTile;
                index++;
            }
        }

        wallsTilemap.SetTiles(positions, walls);
        if (floorVisualTilemap != null) floorVisualTilemap.SetTiles(positions, new TileBase[positions.Length]);
    }

    /// <summary>Talla UN hueco adentro de una zona.
    ///
    /// Trabaja con una MÁSCARA (`bool[,]`) y no con un rectángulo. Antes un
    /// hueco era ancho x alto y nada más, así que todos los huecos del mapa
    /// eran el mismo rectángulo en nueve tamaños y el mapa se veía repetido
    /// por más que cada uno cayera en otro lado. Con la máscara, la FORMA es
    /// un sorteo más (ver `BuildHoleMask`): salen rectángulos, zanjas largas,
    /// eles, cruces y manchas orgánicas, y además todo lo que viene después
    /// —la ceja, la decoración, la revisión de que entre, la lava— funciona
    /// igual para cualquier forma sin saber cuál es.
    ///
    /// Bloquea el paso igual que una pared (todas las piezas tienen collider)
    /// — por eso nunca se mete en la zona del jugador ni en las de
    /// Grietas/puerta final (ver `Generate`).</summary>
    private void CarveHole(CellRect roomBounds)
    {
        bool[,] mask = BuildHoleMask(roomBounds);
        if (mask == null) return;

        int w = mask.GetLength(0);
        int h = mask.GetLength(1);

        int spanX = roomBounds.w - w;
        int spanY = roomBounds.h - h;

        // `BuildHoleMask` ya recorta a lo que entra en la sala, así que esto
        // es una red de seguridad, no el caso normal.
        if (spanX < 0 || spanY < 0) return;

        // Se prueban varias posiciones por toda la sala y se usa la primera
        // que caiga entera sobre piso, sin pegarse a otro hueco (ver
        // `IsHoleSpotClear`). Si ninguna entra limpia, este hueco no va: es
        // decoración, no hace falta forzarla.
        int x0 = 0;
        int y0 = 0;
        bool placed = false;

        for (int attempt = 0; attempt < HolePlacementAttempts; attempt++)
        {
            x0 = roomBounds.MinX + Random.Range(0, spanX + 1);
            y0 = roomBounds.MinY + Random.Range(0, spanY + 1);

            // Nunca encima del centro de NINGUNA zona. No alcanza con saltear
            // las zonas "importantes" en el bucle que llama acá: las cajas de
            // dos salas vecinas se solapan, así que un hueco sorteado dentro
            // de esta sala puede caer igual sobre el centro de la de al lado —
            // y ahí es donde aparecen el jugador, la puerta de salida, el
            // Centro de Energía y las Grietas.
            if (CoversAnyZoneCenter(new CellRect { x = x0, y = y0, w = w, h = h }, 1)) continue;

            if (IsHoleSpotClear(mask, x0, y0))
            {
                placed = true;
                break;
            }
        }

        if (!placed) return;

        PaintHole(mask, x0, y0);
    }

    /// <summary>Sortea la forma del hueco.
    ///
    /// SOLO HAY DOS FORMAS, y es a propósito. Esto llegó a tener zanjas con
    /// ensanches, eles y manchas orgánicas: daba muchísima variedad y quedaba
    /// MAL. Los contornos irregulares no se llevan con un tileset de bordes
    /// rectos — la ceja de ladrillo se corta en escalones raros y el pozo deja
    /// de leerse como un agujero del calabozo para parecer una mancha pegada
    /// encima. Así que quedaron las dos que sí funcionan:
    ///
    /// - El RECTÁNGULO, en todos los tamaños y las dos orientaciones, desde
    ///   1x1 hasta alargados de varias celdas.
    /// - La CRUZ, que son dos rectángulos (uno horizontal y uno vertical)
    ///   cruzándose. Sigue siendo todo bordes rectos, así que la ceja calza
    ///   igual de bien, pero rompe la silueta.
    ///
    /// SE RECORTA A LA SALA en vez de descartar el hueco cuando no entra. Es
    /// el cambio que hace que las salas chicas también tengan huecos: antes la
    /// forma se sorteaba a ciegas y, si era más grande que la sala, el hueco
    /// simplemente no iba — o sea que las salas chicas quedaban casi siempre
    /// peladas, y encima las pocas veces que les tocaba algo era siempre el
    /// hueco más chico posible. Ahora la forma se sortea DENTRO de lo que la
    /// sala aguanta.
    ///
    /// No hace falta revisar que la forma no encierre piso adentro (una "C"
    /// que casi se cierra dejaría una celda inalcanzable para siempre): ni un
    /// rectángulo ni una cruz pueden encerrar nada. Si alguna vez se agrega
    /// una forma cóncava, hay que traer esa revisión de vuelta.</summary>
    private bool[,] BuildHoleMask(CellRect roomBounds)
    {
        int maxW = Mathf.Min(MaxHoleSpan, roomBounds.w);
        int maxH = Mathf.Min(MaxHoleSpan, roomBounds.h);

        if (maxW < 1 || maxH < 1) return null;

        return Random.value < crossHoleChance ? CrossMask(maxW, maxH) : RectMask(maxW, maxH);
    }

    /// <summary>El rectángulo de toda la vida, en dos sabores.
    ///
    /// La mayoría son COMPACTOS: ancho y alto sorteados por separado entre
    /// `minHoleSize` y `maxHoleSize`, así salen 1x1, 2x3, 3x2, 4x4…
    ///
    /// Y uno de cada tantos sale ALARGADO: una zanja de varias celdas de largo
    /// y una o dos de ancho, horizontal o vertical. Va por una rama aparte y
    /// no subiendo el tope general porque son dos cosas distintas — con un
    /// solo rango que llegara hasta 7, la mayoría de los huecos saldrían
    /// grandotes y el mapa quedaría más agujero que piso. Separados, el tamaño
    /// habitual se mantiene chico y lo alargado sigue siendo una excepción que
    /// cambia cómo se rodea el pozo.</summary>
    private bool[,] RectMask(int maxW, int maxH)
    {
        int w;
        int h;

        if (Random.value < elongatedHoleChance)
        {
            bool horizontal = Random.value < 0.5f;

            int longSide = Random.Range(maxHoleSize + 1, maxElongatedLength + 1);
            int shortSide = Random.Range(1, 3);

            w = horizontal ? longSide : shortSide;
            h = horizontal ? shortSide : longSide;
        }
        else
        {
            w = Random.Range(minHoleSize, maxHoleSize + 1);
            h = Random.Range(minHoleSize, maxHoleSize + 1);
        }

        return FilledMask(Mathf.Clamp(w, 1, maxW), Mathf.Clamp(h, 1, maxH));
    }

    private static bool[,] FilledMask(int w, int h)
    {
        bool[,] mask = new bool[w, h];

        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++) mask[x, y] = true;
        }

        return mask;
    }

    /// <summary>Dos rectángulos cruzándose: uno horizontal de punta a punta y
    /// uno vertical de arriba abajo.
    ///
    /// Los dos brazos sortean su GROSOR por separado y además DÓNDE se cruzan,
    /// así que de la misma forma salen cruces finitas, cruces anchas y cruces
    /// descentradas que parecen una T — todas siguen siendo dos rectángulos,
    /// que es lo que hace que la ceja de ladrillo calce bien.
    ///
    /// EL GROSOR LLEGA HASTA LA MITAD DEL LARGO Y NO MÁS. Sin ese tope, un
    /// brazo de 5 sobre un lado de 7 dejaba una sola fila libre arriba y abajo:
    /// eso ya no es una cruz, es un rectángulo con las esquinas mordidas, y no
    /// se distingue de la otra forma. Dejando al menos un cuarto del lado libre
    /// de cada lado, los brazos siempre asoman lo suficiente.</summary>
    private bool[,] CrossMask(int maxW, int maxH)
    {
        int w = Mathf.Clamp(Random.Range(3, maxHoleSize + 3), 3, maxW);
        int h = Mathf.Clamp(Random.Range(3, maxHoleSize + 3), 3, maxH);

        // Una cruz necesita 3 de lado como mínimo: brazo más una celda de
        // margen a cada lado. Si la sala no da, sale un rectángulo.
        if (w < 3 || h < 3) return RectMask(maxW, maxH);

        int armHeight = Random.Range(1, Mathf.Max(1, (h - 1) / 2) + 1);
        int armWidth = Random.Range(1, Mathf.Max(1, (w - 1) / 2) + 1);

        int armY = Random.Range(1, h - armHeight);
        int armX = Random.Range(1, w - armWidth);

        bool[,] mask = new bool[w, h];

        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                bool inHorizontalBar = y >= armY && y < armY + armHeight;
                bool inVerticalBar = x >= armX && x < armX + armWidth;

                mask[x, y] = inHorizontalBar || inVerticalBar;
            }
        }

        return mask;
    }

    /// <summary>Lee la máscara sin reventar fuera de rango: todo lo que cae
    /// afuera cuenta como "no es hueco". Lo usan el inundado y la ceja, que
    /// los dos necesitan mirar vecinos del borde.</summary>
    private static bool IsMaskCell(bool[,] mask, int x, int y)
    {
        if (x < 0 || x >= mask.GetLength(0)) return false;
        if (y < 0 || y >= mask.GetLength(1)) return false;

        return mask[x, y];
    }

    /// <summary>Pinta el hueco ya ubicado, y si le toca, le pone lava.
    ///
    /// LA CEJA (el tile con el ladrillo dibujado arriba, o sea la cara interna
    /// de la pared del fondo vista desde arriba) va en toda celda que no tenga
    /// hueco ENCIMA pero sí DEBAJO. Antes era "la fila de más arriba del
    /// rectángulo", que con formas cualquiera dejaría sin ceja a los escalones
    /// de una ele y se la pondría a celdas que tienen pozo arriba. Dicho así
    /// —hay pared atrás, hay fondo abajo— la regla sale sola para cualquier
    /// forma, y de paso sigue dando exactamente lo mismo que antes para un
    /// rectángulo.
    ///
    /// Y de paso resuelve solo el caso de los huecos de una sola fila: no
    /// tienen nada debajo, así que no llevan ceja ni decoración, que es
    /// justamente lo que se quería (un hueco de 1 de alto no tiene lugar para
    /// que se lea la profundidad).
    ///
    /// La escalera/las vigas van SIEMPRE sobre una ceja y UNA SOLA VEZ por
    /// hueco — eso es lo que da la impresión de que la escalera sale del pozo
    /// hacia la superficie, y es como está en el mapa pintado a mano de
    /// referencia.</summary>
    private void PaintHole(bool[,] mask, int x0, int y0, bool forceLadder = false)
    {
        int w = mask.GetLength(0);
        int h = mask.GetLength(1);

        List<Vector3Int> positions = new List<Vector3Int>();
        List<TileBase> tiles = new List<TileBase>();
        List<Vector3Int> interior = new List<Vector3Int>();
        List<Vector3Int> rim = new List<Vector3Int>();

        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                if (!mask[x, y]) continue;

                Vector3Int cell = new Vector3Int(x0 + x, y0 + y, 0);

                if (!IsMaskCell(mask, x, y + 1) && IsMaskCell(mask, x, y - 1)) rim.Add(cell);
                else interior.Add(cell);
            }
        }

        // QUÉ TIPO DE HUECO ES, y los tres son excluyentes:
        //
        // - CON ESCALERA: por ahí suben refuerzos (ver LadderSpawns).
        // - CON LAVA: el fondo arde y escupe fuego (ver LavaPit).
        // - NORMAL: un agujero y ya, con o sin vigas de adorno.
        //
        // La escalera se decide PRIMERO y bloquea la lava. Si pudieran
        // combinarse, un mismo hueco estaría contando dos cosas a la vez
        // ("por acá suben" y "acá te quemás") y el jugador no podría aprender
        // a leer ninguna de las dos de un vistazo, que es el único motivo por
        // el que vale la pena que los huecos se distingan entre sí.
        // `forceLadder` saltea los dos sorteos: lo usa el techo del tutorial,
        // donde las escaleras no son un adorno que a veces toca sino la pieza
        // que el tutorial esta por explicar — de ahi salen sus enemigos.
        bool decorate = rim.Count > 0 && (forceLadder || Random.value < holeDecorationChance);
        bool hasLadder = decorate && holeLadderTiles.Length > 0 && (forceLadder || Random.value < ladderDecorChance);
        bool hasBeams = decorate && !hasLadder && holeBeamTiles.Length > 0;

        Vector3Int? decorated = hasLadder || hasBeams
            ? rim[Random.Range(0, rim.Count)]
            : (Vector3Int?)null;

        foreach (Vector3Int cell in interior)
        {
            positions.Add(cell);
            tiles.Add(PickRandomTile(holeInteriorTiles));
        }

        foreach (Vector3Int cell in rim)
        {
            positions.Add(cell);

            bool isDecorated = decorated.HasValue && decorated.Value == cell;

            tiles.Add(isDecorated
                ? PickRandomTile(hasLadder ? holeLadderTiles : holeBeamTiles)
                : PickRandomTile(holeTopPlainTiles));
        }

        if (positions.Count == 0) return;

        holesTilemap.SetTiles(positions.ToArray(), tiles.ToArray());

        if (floorVisualTilemap != null)
        {
            floorVisualTilemap.SetTiles(positions.ToArray(), new TileBase[positions.Count]);
        }

        if (hasLadder)
        {
            // La escalera se anota en la celda donde quedó DIBUJADA. Es la
            // ceja del hueco, o sea su borde de arriba, así que el refuerzo
            // sube desde ahí y se para en el piso de la celda de encima.
            // Y se le pasan las celdas OSCURAS para que los ojos ocupen el
            // hueco entero. Es la misma lista que recibe `LavaPit.Create` unas
            // lineas mas abajo, y por el mismo motivo: `interior` es el fondo
            // negro y `rim` es la ceja opaca.
            List<Vector2> darkCenters = new List<Vector2>(interior.Count);
            for (int i = 0; i < interior.Count; i++)
                darkCenters.Add(wallsTilemap.GetCellCenterWorld(interior[i]));

            LadderSpawns.Register(wallsTilemap.GetCellCenterWorld(decorated.Value),
                darkCenters);
            return;
        }

        // La lava va SOLO en el interior: la ceja tiene el ladrillo dibujado y
        // es opaca, así que taparla con lava sería pintar debajo de una pared.
        // Lo que se ve es, justamente, pared de fondo arriba y lava abajo.
        if (interior.Count > 0 && Random.value < lavaHoleChance) LavaPit.Create(interior);
    }

    /// <summary>True si la forma entera, MÁS un anillo de una celda alrededor,
    /// cae sobre piso limpio. El anillo son tres cosas de una:
    ///
    /// - CONECTIVIDAD. Un hueco bloquea el paso igual que una pared. Con el
    ///   anillo garantizado, cualquier camino que antes cruzaba por ahí ahora
    ///   lo puede rodear, así que es imposible que un hueco corte el mapa.
    ///   Hace falta de verdad: desde que los huecos se reparten por TODA la
    ///   sala (antes iban pegaditos al centro) uno puede caer justo en la boca
    ///   de un pasillo y sellarlo — simulando la generación sin este anillo,
    ///   daba ~0.7 zonas incomunicadas por mapa.
    /// - LA CEJA. La fila de arriba es la que lleva la escalera; si da contra
    ///   un muro en vez de contra el piso, la escalera se lee como colgada de
    ///   la pared en vez de saliendo del pozo.
    /// - HUECOS PEGADOS. Si dos se tocan, sus cejas se mezclan y el conjunto
    ///   deja de leerse como dos pozos separados.
    ///
    /// Se mira el anillo de CADA celda de la forma en vez del contorno de su
    /// caja: en una ele o en una mancha, la caja incluye celdas que no son
    /// parte del hueco, y exigirlas libres rechazaría lugares perfectamente
    /// buenos.</summary>
    private bool IsHoleSpotClear(bool[,] mask, int x0, int y0)
    {
        int w = mask.GetLength(0);
        int h = mask.GetLength(1);

        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                if (!mask[x, y]) continue;

                for (int nx = x - 1; nx <= x + 1; nx++)
                {
                    for (int ny = y - 1; ny <= y + 1; ny++)
                    {
                        int cellX = x0 + nx;
                        int cellY = y0 + ny;

                        if (cellX < 0 || cellX >= boundaryWidth) return false;
                        if (cellY < 0 || cellY >= boundaryHeight) return false;

                        Vector3Int cell = new Vector3Int(cellX, cellY, 0);

                        if (wallsTilemap.GetTile(cell) != null) return false;
                        if (holesTilemap.GetTile(cell) != null) return false;
                    }
                }
            }
        }

        return true;
    }

    /// <summary>Pinta un rectángulo entero de un solo saque con
    /// `Tilemap.SetTiles` (API en lote) en vez de `SetTile` celda por celda
    /// — el Tilemap de paredes tiene un `CompositeCollider2D` encima, que
    /// Unity recalcula en cada `SetTile` individual. Con el algoritmo de
    /// blobs/pasillos de esta etapa eso eran varios miles de llamadas
    /// sueltas en un solo `Awake()` — suficiente para colgar el Editor
    /// varios segundos (se siente como un crash). En lote, es una sola
    /// actualización de colisión por región.</summary>
    private void FillRect(int x0, int y0, int w, int h, TileBase tile)
    {
        if (w <= 0 || h <= 0) return;

        Vector3Int[] positions = new Vector3Int[w * h];
        TileBase[] tiles = new TileBase[positions.Length];
        int index = 0;
        for (int x = x0; x < x0 + w; x++)
        {
            for (int y = y0; y < y0 + h; y++)
            {
                positions[index] = new Vector3Int(x, y, 0);
                tiles[index] = tile;
                index++;
            }
        }

        wallsTilemap.SetTiles(positions, tiles);
    }

    /// <summary>Talla piso dentro del límite — recortado siempre contra
    /// "boundaryMargin" celdas desde cada borde exterior, así ningún pasillo
    /// ni blob puede llegar a abrir un hueco en el anillo sellado del
    /// límite. A propósito NO pinta un tile de piso en `wallsTilemap`: ahí
    /// solo se SACA la pared (vuelve a quedar sin tile, caminable, igual
    /// que el mapa viejo hecho a mano, que nunca pintó nada en sus celdas de
    /// piso) — el tile de piso visual se pinta aparte en
    /// `floorVisualTilemap`, una capa sin collider ni física.</summary>
    private void CarveRectFloor(CellRect r)
    {
        int minX = Mathf.Max(boundaryMargin, r.MinX);
        int minY = Mathf.Max(boundaryMargin, r.MinY);
        int maxX = Mathf.Min(boundaryWidth - boundaryMargin, r.MaxX);
        int maxY = Mathf.Min(boundaryHeight - boundaryMargin, r.MaxY);

        int w = maxX - minX;
        int h = maxY - minY;
        if (w <= 0 || h <= 0) return;

        Vector3Int[] positions = new Vector3Int[w * h];
        int index = 0;
        for (int x = minX; x < maxX; x++)
        {
            for (int y = minY; y < maxY; y++)
            {
                positions[index] = new Vector3Int(x, y, 0);
                index++;
            }
        }

        // Saca la pared (vuelve el Tilemap con collider a "sin tile" en esas
        // celdas — null en todo el array).
        wallsTilemap.SetTiles(positions, new TileBase[positions.Length]);

        if (floorVisualTilemap != null)
        {
            TileBase[] floorTiles = new TileBase[positions.Length];
            for (int i = 0; i < floorTiles.Length; i++) floorTiles[i] = GetFloorTileFor(positions[i].x, positions[i].y);
            floorVisualTilemap.SetTiles(positions, floorTiles);
        }
    }

    /// <summary>Comparte las losetas que usa el piso de la mazmorra.
    /// La semilla visual del minijuego no consume el azar del gameplay ni el del laberinto.</summary>
    internal Tile GetMiniGameFloorTile(int seed, int x, int y)
    {
        if (floorCleanTile == null) return floorTileOverride;

        uint hash;
        unchecked
        {
            hash = (uint)seed ^ ((uint)x * 73856093u) ^ ((uint)y * 19349663u);
            hash = (hash ^ (hash >> 16)) * 0x7feb352du;
            hash = (hash ^ (hash >> 15)) * 0x846ca68bu;
            hash ^= hash >> 16;
        }

        Tile[] variants = FloorVariants((hash & 0xffffu) / 65536f);
        if (variants == null) return floorCleanTile;

        Tile chosen = variants[(int)((hash >> 16) % (uint)variants.Length)];
        return chosen != null ? chosen : floorCleanTile;
    }

    private TileBase GetFloorTileFor(int x, int y)
    {
        if (floorCleanTile == null) return floorTile;

        Tile chosen = PickRandomTile(FloorVariants(Random.value));
        return chosen != null ? chosen : floorCleanTile;
    }

    /// <summary>El piso limpio predomina. Las variantes del mismo tileset
    /// añaden marcas, grietas y acentos con distintos pesos.</summary>
    private Tile[] FloorVariants(float roll)
    {
        if (roll < 0.05f && floorAccentTiles != null && floorAccentTiles.Length > 0)
            return floorAccentTiles;

        if (roll < 0.17f && floorDirtyTiles != null && floorDirtyTiles.Length > 0)
            return floorDirtyTiles;

        return null;
    }

    /// <summary>Repasa TODAS las celdas de pared ya generadas y les asigna
    /// el tile real que corresponde según qué lado tiene piso al lado
    /// (arriba/abajo/izquierda/derecha caminable = pared con ese borde,
    /// combinación de dos lados = esquina convexa) — recién después de que
    /// `Generate()` terminó de tallar todo, para tener el mapa final
    /// completo antes de decidir. Una pared "profunda" (sin piso pegado en
    /// ningún lado ortogonal — el interior grueso del margen del borde, por
    /// ejemplo) se queda con el tile plano de siempre, nunca la ve el
    /// jugador igual. Pintado en UN solo `SetTiles` en lote al final, mismo
    /// motivo de siempre (el CompositeCollider2D no se recalcula por
    /// celda).</summary>
    private void PaintWallVisuals()
    {
        if (wallTileOverride != null || wallTopTiles == null || wallTopTiles.Length == 0) return;

        List<Vector3Int> positions = new List<Vector3Int>();
        List<TileBase> tiles = new List<TileBase>();

        for (int x = 0; x < boundaryWidth; x++)
        {
            for (int y = 0; y < boundaryHeight; y++)
            {
                Vector3Int cell = new Vector3Int(x, y, 0);
                if (wallsTilemap.GetTile(cell) == null) continue;

                Tile picked = PickWallTile(x, y);
                if (picked == null) continue;

                positions.Add(cell);
                tiles.Add(picked);
            }
        }

        if (positions.Count > 0) wallsTilemap.SetTiles(positions.ToArray(), tiles.ToArray());
    }

    private bool IsFloorForAutotile(int x, int y)
    {
        if (x < 0 || x >= boundaryWidth || y < 0 || y >= boundaryHeight) return false;
        return wallsTilemap.GetTile(new Vector3Int(x, y, 0)) == null;
    }

    /// <summary>Clave para entender esto (me costó varias vueltas darme
    /// cuenta): en el bloque de "room" del tileset, la pieza de ESQUINA no
    /// va donde el piso toca en dos lados ortogonales — va donde el piso
    /// NO toca ningún lado ortogonal y solo le llega en DIAGONAL. Mirá el
    /// bloque de 5x5 de la imagen: el tile 0 (esquina arriba-izquierda)
    /// tiene pared al sur (tile 11) y pared al este (tile 1); el piso más
    /// cercano es el 12, en diagonal sureste. Por eso antes esas celdas no
    /// recibían ningún tile y quedaban como un hueco justo en la esquina —
    /// el "falta 1 bloque para conectar las paredes" que se reportó.
    ///
    /// Entonces: piso en UN lado ortogonal → borde recto de ese lado; piso
    /// SOLO en diagonal → la esquina que corresponda a esa diagonal; piso
    /// en dos o más lados ortogonales (junta en L entre dos áreas, esquina
    /// cóncava) → el borde recto del lado dominante, que es lo mejor que
    /// se puede hacer con las piezas de este bloque.</summary>
    private Tile PickWallTile(int x, int y)
    {
        bool floorN = IsFloorForAutotile(x, y + 1);
        bool floorS = IsFloorForAutotile(x, y - 1);
        bool floorE = IsFloorForAutotile(x + 1, y);
        bool floorW = IsFloorForAutotile(x - 1, y);

        if (floorS) return PickRandomTile(wallTopTiles);
        if (floorN) return PickRandomTile(wallBottomTiles);
        if (floorE) return PickRandomTile(wallLeftTiles);
        if (floorW) return PickRandomTile(wallRightTiles);

        if (IsFloorForAutotile(x + 1, y - 1)) return wallTopLeftCorner;
        if (IsFloorForAutotile(x - 1, y - 1)) return wallTopRightCorner;
        if (IsFloorForAutotile(x + 1, y + 1)) return wallBottomLeftCorner;
        if (IsFloorForAutotile(x - 1, y + 1)) return wallBottomRightCorner;

        return null;
    }

    private Vector3 ZoneWorldCenter(int zoneIndex)
    {
        Vector2Int cell = zoneCenters[zoneIndex];
        return wallsTilemap.GetCellCenterWorld(new Vector3Int(cell.x, cell.y, 0));
    }

    private void PlaceGameplayObjects()
    {
        // La nieve que dejan las Tormentas de las Grietas vive en un estático
        // (ver `SnowField`), y los estáticos sobreviven a recargar la escena.
        // Sin limpiarla acá, entrar a un nivel nuevo (o apretar R) dejaría al
        // jugador resbalando sobre nieve de la partida anterior, en celdas
        // donde ya no se ve nada.
        SnowField.ClearAll();

        // Y las telaranias, por el mismo motivo: un estatico con los parches
        // del nivel anterior dejaria al jugador caminando lento sobre tela que
        // ya no existe (ver `WebField.ClearAll`).
        WebField.ClearAll();

        propCells.Clear();
        chestCells.Clear();

        ReserveExitCorridor();

        Vector3 minWorld = wallsTilemap.CellToWorld(new Vector3Int(0, 0, 0));
        Vector3 maxWorld = wallsTilemap.CellToWorld(new Vector3Int(boundaryWidth, boundaryHeight, 0));
        if (cameraFollow != null) cameraFollow.SetBounds(minWorld, maxWorld);

        if (zoneCenters.Count == 0) return;

        Vector3 startWorld = ZoneWorldCenter(startZoneIndex);
        Vector3 endWorld = ZoneWorldCenter(endZoneIndex);

        if (playerTransform != null)
        {
            playerTransform.position = new Vector3(startWorld.x, startWorld.y, playerTransform.position.z);
        }

        if (levelExitDoor != null)
        {
            levelExitDoor.SetWalkThroughEnabled(exitCorridorDoor.HasValue);

            // Con pasillo de salida la puerta va en su boca y el cambio de
            // nivel pasa a dispararlo el trigger del fondo; sin pasillo
            // (no se pudo tallar) vuelve al centro de la zona y pasa de
            // nivel al abrirla, igual que antes.
            if (exitCorridorDoor.HasValue)
            {
                // Misma alineación que los cofres: centrada a lo ancho de la
                // celda y apoyada en su borde de abajo, para que en un
                // pasillo de 1 celda la puerta quede calzada justo y no
                // medio metida en la pared.
                MoveToCellBase(levelExitDoor.transform, exitCorridorDoor.Value);

                // El fondo del pasillo es un HUECO por el que se baja al piso
                // siguiente. Si se pudo tallar, el hueco ES la salida; si no
                // (pasillo demasiado corto, o sin tilemap de huecos), queda el
                // trigger invisible de siempre para que el nivel nunca se
                // quede sin forma de pasar.
                CarveLevelExitHole();

                if (ExitHole.Count == 0) SpawnExitTrigger();
            }
            else
            {
                levelExitDoor.transform.position = new Vector3(endWorld.x, endWorld.y, levelExitDoor.transform.position.z);
            }
        }

        PlaceEnergyCenter(startWorld);
        PlaceRifts();
        PlaceChests();
        PlaceExtraChests();
        PlaceCrates();
        PlaceSecretEggs();
        PlaceDarkZones();
        PlaceBookshelves();
        PlaceKnowledgeBooks();
        PlaceTrappedCats();

        PlaceDecor();
        PlaceMirrors();

        // Los reflejos del nivel anterior ya no existen: sin esto el tope de
        // tres se quedaria lleno de fantasmas destruidos y no saldria ninguno
        // mas en toda la partida.
        MirrorReflectionShades.Reset();

        // Las monedas del piso anterior ya no existen, asi que el registro de
        // cuales paso por el sorteo del banco tampoco tiene sentido.
        EnergyCenterBank.ForgetRolledCoins();

        // Las ventanas del nivel anterior ya no existen: las referencias
        // guardadas apuntan a objetos destruidos.
        FullScreenPanels.Forget();

        // Y el cristal roto se va con sus espejos. Dejarlo seria lo peor de
        // los dos mundos: la pantalla sucia en un piso donde ya no hay
        // ningun espejo que explique por que, y los bloqueadores comiendose
        // los clics del HUD nuevo.
        MirrorShatterEffect.Clear();

        VerifyChestBacking();
        PlaceDormantEnergyCenter();
    }

    /// <summary>Deja un Centro de Energia dormido unas celdas DETRAS de la
    /// puerta de salida, dentro del pasillo (ver `DormantEnergyCenter`).
    ///
    /// La idea del pasillo es esa: limpiaste el piso, se abrio la puerta, y lo
    /// que te espera del otro lado no es la escalera sino un companero
    /// apagado. Por eso va en el pasillo y no en la sala — el jugador tiene
    /// que encontrarselo cuando ya decidio irse.
    ///
    /// Si este nivel no pudo tallar pasillo de salida, no sale ninguno: sin
    /// pasillo la puerta queda en medio de una sala y un Centro dormido ahi
    /// se confundiria con el que el jugador ya tiene.</summary>
    private void PlaceDormantEnergyCenter()
    {
        if (!exitCorridorDoor.HasValue || !exitCorridorEnd.HasValue) return;
        if (DormantEnergyCenter.AlreadyDecidedThisRun) return;

        Vector3Int door = exitCorridorDoor.Value;

        // LA DIRECCION DEL PRIMER TRAMO, NO LA DE PUERTA A FONDO. Esto restaba
        // fondo menos puerta, y con un codo esa resta da una DIAGONAL: el bucle
        // de abajo salia en diagonal desde la puerta, chocaba contra la pared en
        // el primer paso, y se iba sin crear nada. O sea que en los mapas con
        // pasillo doblado no habia Centro dormido, sin ningun aviso.
        //
        // Es el mismo error que `CarveLevelExitHole` ya tuvo y que se arreglo
        // guardando la direccion en vez de deducirla; aca se habia pasado por
        // alto. Ahora cada una pregunta por la que le toca: el Centro esta cerca
        // de la puerta, asi que le corresponde la del tramo que sale de la sala.
        Vector2Int first = exitCorridorFirstStep;
        if (first.x == 0 && first.y == 0) return;

        Vector3Int step = new Vector3Int(first.x, first.y, 0);

        // Tres celdas pasillo adentro. Si el pasillo dobla antes de la
        // tercera, se usa la ultima celda caminable que haya: mejor un poco
        // mas cerca de la puerta que metido en la pared del codo.
        Vector3Int spot = door;
        for (int i = 1; i <= DormantCenterCorridorDepth; i++)
        {
            Vector3Int candidate = new Vector3Int(door.x + step.x * i, door.y + step.y * i, 0);
            if (!IsOpenFloorCell(new Vector2Int(candidate.x, candidate.y))) break;

            spot = candidate;
        }

        if (spot == door) return;

        DormantEnergyCenter.Create(wallsTilemap.GetCellCenterWorld(spot));
    }

    /// <summary>Reparte de 0 a `maxTrappedCats` gatitos enjaulados por el
    /// mapa (ver `TrappedCat`). A diferencia de los cofres, cajas y estantes
    /// —que son objetos de la escena que acá solo se REUBICAN— los gatitos se
    /// crean enteros por código, con arte procedural y todo: así la cantidad
    /// puede cambiar de partida en partida sin tener que dejar tres apagados
    /// en la escena esperando su turno.
    ///
    /// Nunca caen en la sala del jugador ni en una con Grieta — un gato
    /// enjaulado en medio de la pelea de un portal sería imposible de romper
    /// sin que te coman.
    ///
    /// La separación se resuelve acá y NO con `RandomZoneSpot` como el resto
    /// del loot. `PickLootZone` evita repetir zona, pero cuando los cofres,
    /// cajas y estantes ya se comieron todas las zonas libres, afloja la
    /// restricción y empieza a repetir — y ahí dos gatitos pueden terminar
    /// pegados uno al lado del otro, que es exactamente lo que pasó jugando.
    /// Acá se eligen primero las ZONAS, comprobando contra los centros ya
    /// elegidos que ninguna quede a menos de `minCatSeparation`, y si no
    /// alcanzan las zonas separadas salen menos gatitos: dos bien repartidos
    /// valen más que tres amontonados.</summary>
    private void PlaceTrappedCats()
    {
        if (zoneCenters.Count == 0 || maxTrappedCats <= 0) return;

        // Vuelve a habilitar el cupo de gatitos que escupen las Grietas junto
        // con sus jefes (ver `TrappedCat.TrySpawnBossRescue`) — es por nivel,
        // así que cada piso de la torre tiene los suyos.
        TrappedCat.ResetBossRescueCount();


        // De 1 a 3: SIEMPRE sale al menos uno. Antes podía ser cero, pero con
        // la jaula tan dura y el premio tan grande, una partida sin ningún
        // gatito es una partida sin acceso al bonus más fuerte del juego.
        int count = Random.Range(1, maxTrappedCats + 1);

        // Dos tandas: primero las zonas que NO recibieron cofre/caja/estante
        // (`usedLootZones`), después el resto. Como los gatitos se colocan al
        // final de todo, para este momento esa lista ya está completa, así que
        // esto manda a los gatitos a las salas limpias siempre que haya.
        List<int> clean = new List<int>();
        List<int> shared = new List<int>();
        for (int i = 0; i < zoneCenters.Count; i++)
        {
            if (i == startZoneIndex || riftZoneIndices.Contains(i)) continue;
            if (usedLootZones.Contains(i)) shared.Add(i); else clean.Add(i);
        }

        Shuffle(clean);
        Shuffle(shared);
        clean.AddRange(shared);

        List<Vector3> occupied = CollectPlacedObjectPositions();
        List<Vector3> placed = new List<Vector3>();

        foreach (int zoneIndex in clean)
        {
            if (placed.Count >= count) break;

            Vector3 center = ZoneWorldCenter(zoneIndex);

            bool tooClose = false;
            foreach (Vector3 other in placed)
            {
                if (Vector3.Distance(center, other) < minCatSeparation)
                {
                    tooClose = true;
                    break;
                }
            }
            if (tooClose) continue;

            // Aun en una sala limpia hay que mirar celda por celda: una zona
            // "sin loot" puede tener igual una Grieta de otra zona pegada al
            // borde, o la propia puerta de salida.
            if (!TryFindClearSpotInZone(zoneIndex, occupied, out Vector3 spot)) continue;

            TrappedCat.Create(spot, placed.Count);
            placed.Add(center);
            occupied.Add(spot);
        }
    }

    /// <summary>Dónde quedó TODO lo que ya se colocó en el nivel y con lo que
    /// un gatito no se tiene que superponer. Se arma recién cuando se llama
    /// (al final de `PlaceGameplayObjects`), así que a esta altura todas estas
    /// cosas ya están en su posición final y no en la que traían de la
    /// escena.</summary>
    private List<Vector3> CollectPlacedObjectPositions()
    {
        List<Vector3> positions = new List<Vector3>();

        foreach (Chest chest in FindObjectsOfType<Chest>())
        {
            if (chest != null) positions.Add(chest.transform.position);
        }
        foreach (BreakableCrate crate in FindObjectsOfType<BreakableCrate>())
        {
            if (crate != null) positions.Add(crate.transform.position);
        }
        foreach (Bookshelf bookshelf in FindObjectsOfType<Bookshelf>())
        {
            if (bookshelf != null) positions.Add(bookshelf.transform.position);
        }
        foreach (KnowledgeBookPickup book in FindObjectsOfType<KnowledgeBookPickup>())
        {
            if (book != null) positions.Add(book.transform.position);
        }
        foreach (SpawnPointObjective rift in existingRifts)
        {
            if (rift != null && rift.gameObject.activeSelf) positions.Add(rift.transform.position);
        }

        if (levelExitDoor != null) positions.Add(levelExitDoor.transform.position);

        return positions;
    }

    /// <summary>Busca una celda de piso libre dentro de la zona que además
    /// esté a más de `minPropClearance` de todo lo ya colocado. Devuelve
    /// false si en todos los intentos no encontró ninguna — y ahí el que
    /// llama prefiere saltear ese gatito antes que plantarlo encima de un
    /// cofre, que es justo el bug que esto arregla.</summary>
    private bool TryFindClearSpotInZone(int zoneIndex, List<Vector3> occupied, out Vector3 world)
    {
        Vector2Int center = zoneCenters[zoneIndex];

        for (int attempt = 0; attempt < CatSpotAttempts; attempt++)
        {
            Vector2Int offset = new Vector2Int(Random.Range(-3, 4), Random.Range(-3, 4));
            if (offset == Vector2Int.zero) offset = Vector2Int.right;

            Vector2Int cell = center + offset;
            if (!IsOpenFloorCell(cell)) continue;

            // La prisión ocupa una columna de dos celdas. La inferior es la
            // posición candidata y TrappedCat centra el objeto media celda
            // más arriba para que el sprite y el collider cubran ambas.
            Vector2Int upperCell = cell + Vector2Int.up;
            if (!IsOpenFloorCell(upperCell)) continue;

            // Los gatitos eran el único objeto que no miraba el registro de
            // celdas ocupadas: se conformaban con estar lejos de los OTROS
            // gatitos (`occupied`) y con que la celda fuera piso. Por eso
            // podían caer justo encima de un cofre o de un estante.
            Vector3Int cell3 = new Vector3Int(cell.x, cell.y, 0);
            Vector3Int upperCell3 = new Vector3Int(upperCell.x, upperCell.y, 0);
            if (propCells.Contains(cell3) || propCells.Contains(upperCell3)) continue;

            Vector3 candidate = wallsTilemap.GetCellCenterWorld(cell3);

            bool blocked = false;
            foreach (Vector3 taken in occupied)
            {
                if (Vector3.Distance(candidate, taken) < minPropClearance)
                {
                    blocked = true;
                    break;
                }
            }
            if (blocked) continue;

            propCells.Add(cell3);
            propCells.Add(upperCell3);

            world = candidate;
            return true;
        }

        world = Vector3.zero;
        return false;
    }

    private void Shuffle(List<int> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int swap = list[i];
            list[i] = list[j];
            list[j] = swap;
        }
    }

    /// <summary>El Centro de Energía (lo que defiende el jugador) va a la
    /// misma zona donde arranca el jugador — tiene sentido que la "base"
    /// esté cerca de donde empieza la partida.
    ///
    /// ====================== Y NO DEBAJO DE UNA ROCA ======================
    ///
    /// El síntoma era "el Centro nace trabado y no puede salir", y la causa
    /// no estaba acá sino en el ORDEN: este método corre antes que
    /// `PlaceDecor`, que es quien reparte las rocas. `TryFindDecorCell` evita
    /// el piso cerrado y los props (`propCells`) pero no sabía nada del
    /// Centro, así que podía dejarle una roca encima — y las rocas se
    /// registran en `DynamicObstacles`, o sea que son pared de verdad.
    ///
    /// Se arreglan las dos mitades:
    ///
    /// 1. La celda donde cae se valida con `IsOpenFloorCell`, el mismo
    ///    criterio que usa el resto del generador, y si no sirve se busca en
    ///    espiral la más cercana que sí.
    /// 2. Esa celda y su anillo quedan RESERVADOS en `propCells`, que es el
    ///    set de exclusión que `PlaceDecor` ya respeta. El anillo también:
    ///    un Centro con rocas en los cuatro costados está igual de atrapado
    ///    que uno con una encima.</summary>
    private void PlaceEnergyCenter(Vector3 startWorld)
    {
        GameObject energyCenter = GameObject.Find("EnergyCenter");
        if (energyCenter == null) energyCenter = GameObject.Find("Energy Center");
        if (energyCenter == null) return;

        Vector3 spot = FindFreeCenterSpot(startWorld);

        energyCenter.transform.position = new Vector3(spot.x, spot.y, energyCenter.transform.position.z);

        ReserveCenterCells(spot);
    }

    /// <summary>La celda libre más cercana a donde se lo quería poner.
    ///
    /// EN ESPIRAL Y NO AL AZAR: la primera que encuentra es la más cercana,
    /// así que el Centro termina lo más pegado posible al arranque del
    /// jugador, que es de donde salió la intención de ponerlo ahí.
    ///
    /// Se le pide además `HasRoomToWalkAround`, igual que a las rocas: el
    /// Centro rueda y lo empujan, y una celda suelta entre paredes es casi
    /// tan mala como estar debajo de la roca.</summary>
    private Vector3 FindFreeCenterSpot(Vector3 preferred)
    {
        if (wallsTilemap == null) return preferred;

        Vector3Int origin = wallsTilemap.WorldToCell(preferred);

        if (IsCenterSpotFree(new Vector2Int(origin.x, origin.y))) return preferred;

        for (int radius = 1; radius <= 8; radius++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    // Solo el borde del anillo: el interior ya se recorrió en
                    // la vuelta anterior.
                    if (Mathf.Abs(dx) != radius && Mathf.Abs(dy) != radius) continue;

                    Vector2Int candidate = new Vector2Int(origin.x + dx, origin.y + dy);
                    if (!IsCenterSpotFree(candidate)) continue;

                    return wallsTilemap.GetCellCenterWorld(
                        new Vector3Int(candidate.x, candidate.y, 0));
                }
            }
        }

        return preferred;
    }

    private bool IsCenterSpotFree(Vector2Int cell)
    {
        if (!IsOpenFloorCell(cell)) return false;
        if (propCells.Contains(new Vector3Int(cell.x, cell.y, 0))) return false;

        return HasRoomToWalkAround(cell);
    }

    /// <summary>Reserva la celda del Centro y su anillo para que `PlaceDecor`
    /// no le tire una roca encima ni lo encierre.</summary>
    private void ReserveCenterCells(Vector3 world)
    {
        if (wallsTilemap == null) return;

        Vector3Int cell = wallsTilemap.WorldToCell(world);

        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                propCells.Add(new Vector3Int(cell.x + dx, cell.y + dy, 0));
            }
        }
    }

    /// <summary>Reubica las Grietas que ya estaban en la escena (ver
    /// `CollectExistingRifts`) en las zonas elegidas para portales — no se
    /// crean desde cero, así conservan todo lo que ya tenían configurado a
    /// mano (Prefab de jefe, Prefab de llave, Lock Color, multiplicadores).
    /// Si sobran Grietas (más de 3), las de más se desactivan sin borrar;
    /// si faltan, sencillamente salen menos portales.</summary>
    private void PlaceRifts()
    {
        List<SpawnPointObjective> placed = new List<SpawnPointObjective>();

        for (int i = 0; i < riftZoneIndices.Count && i < existingRifts.Count; i++)
        {
            SpawnPointObjective rift = existingRifts[i];
            if (rift == null) continue;

            Vector3 world = ZoneWorldCenter(riftZoneIndices[i]);
            rift.transform.position = new Vector3(world.x, world.y, rift.transform.position.z);
            placed.Add(rift);
        }

        for (int i = placed.Count; i < existingRifts.Count; i++)
        {
            if (existingRifts[i] != null) existingRifts[i].gameObject.SetActive(false);
        }

        SpawnPointObjective[] array = placed.ToArray();

        // TRES CANDADOS, TRES COLORES, REPARTIDOS ACA. El color es lo que
        // relaciona una llave con su candado (llave roja abre candado rojo),
        // asi que no puede depender de como quedaron puestos a mano en la
        // escena — ahi habia dos colores para tres Grietas. Ver `LockColors`.
        for (int i = 0; i < array.Length; i++)
        {
            if (array[i] == null) continue;

            array[i].SetLockIndex(i);
            array[i].SetLockColor(LockColors.For(i));
        }

        if (waveManager != null) waveManager.SetSpawnPoints(array);
        if (levelExitDoor != null) levelExitDoor.SetRifts(array);

        // Si por lo que sea no quedó ninguna Grieta de verdad, pausamos el
        // loop de rondas (mismo motivo de siempre: sin nada de dónde
        // spawnear, RoundManager corre cientos de rondas en un instante y
        // dispara de golpe cualquier mecánica atada a "cada tantas rondas")
        // en vez de arriesgarnos a esa montaña de pickups de nuevo.
        if (array.Length == 0 && roundManager != null) roundManager.PauseRounds();
    }

    /// <summary>Talla el hueco del fondo del pasillo de salida: **1 de ancho
    /// por 3 de largo**, que es el pase al piso siguiente.
    ///
    /// ES EL ÚLTIMO PASO DE UNA SECUENCIA DE TRES, y el orden lo da el propio
    /// pasillo: la puerta en la boca (celda 2), el Centro de Energía dormido
    /// tres celdas adentro (ver `PlaceDormantEnergyCenter`) y el hueco en las
    /// tres últimas. Así el jugador abre la puerta, decide si despierta el
    /// Centro nuevo, y recién entonces se tira. Con el pasillo de 12 a 20
    /// celdas, entre el Centro y el hueco siempre quedan varias celdas de
    /// camino.
    ///
    /// VA LISO, SIN ESCALERA NI VIGAS, igual que el hueco del tutorial (ver
    /// `CarveTutorialExitHole`, que explica el mismo criterio): la escalera
    /// significa "por acá suben refuerzos" —y desde 2026-10-17 además deja que
    /// un enemigo caído vuelva a subir, ver `EnemyHoleFall`— y las vigas se leen
    /// como "tapado". Este hueco significa "por acá se baja", y nada más.
    ///
    /// LA CEJA SE DECIDE POR CELDA, mirando si arriba hay pared. En un pasillo
    /// VERTICAL la celda de más arriba tiene piso encima, así que lleva la ceja
    /// de ladrillo y las otras dos el interior oscuro — el pozo se ve hondo. En
    /// uno HORIZONTAL las tres tienen pared arriba y abajo (el pasillo mide una
    /// celda de ancho), así que van las tres de interior: el oscuro enmarcado
    /// por las dos paredes ya se lee como pozo, y una ceja ahí se vería como un
    /// escalón de ladrillo en medio del piso.</summary>
    private void CarveLevelExitHole()
    {
        if (holesTilemap == null || holeTopPlainTiles.Length == 0 || holeInteriorTiles.Length == 0) return;
        if (!exitCorridorDoor.HasValue || !exitCorridorEnd.HasValue) return;

        Vector3Int door = exitCorridorDoor.Value;
        Vector3Int end = exitCorridorEnd.Value;

        // La direccion del ULTIMO tramo, no la de puerta a fondo: ver
        // `exitCorridorStep`, que explica por que con un codo esa cuenta da una
        // diagonal y mete el hueco en la pared.
        Vector2Int step = exitCorridorStep;
        if (step.x == 0 && step.y == 0) return;

        // Tiene que quedar camino entre el Centro dormido (celda 3) y el hueco.
        // Sin este margen, un pasillo corto podría tallar el hueco encima del
        // Centro y el jugador se caería antes de poder decidir.
        int corridorCells = Mathf.Abs(end.x - door.x) + Mathf.Abs(end.y - door.y);
        if (corridorCells < ExitHoleLength + DormantCenterCorridorDepth + 2) return;

        // Hacia atras desde el fondo, y solo sobre piso de verdad. El chequeo
        // celda por celda es la red de seguridad: si el codo cae justo ahi, se
        // tallan las celdas que haya antes del quiebre en vez de pintar un
        // agujero adentro de la pared.
        List<Vector3Int> holeCells = new List<Vector3Int>();
        for (int i = 0; i < ExitHoleLength; i++)
        {
            Vector3Int candidate = new Vector3Int(end.x - step.x * i, end.y - step.y * i, 0);
            if (!IsOpenFloorCell(new Vector2Int(candidate.x, candidate.y))) break;

            holeCells.Add(candidate);
        }

        // Con una sola celda el pozo no se lee como pozo. Mejor ningun hueco y
        // que quede el trigger invisible de respaldo.
        if (holeCells.Count < 2) return;

        // La escalera baja ENTRANDO al hueco, o sea desde la celda mas cercana a
        // la puerta hacia el fondo. `holeCells` se armo al reves (del fondo hacia
        // la puerta), asi que el indice de profundidad se cuenta invertido.
        bool stairsAlongY = step.y != 0;

        for (int i = 0; i < holeCells.Count; i++)
        {
            Vector3Int cell = holeCells[i];

            // Ceja solo si arriba se puede estar parado. Ver el comentario de
            // arriba: es lo que hace que el pasillo vertical muestre el pozo y
            // el horizontal no muestre un escalón suelto.
            Vector3Int above = new Vector3Int(cell.x, cell.y + 1, 0);
            bool wallAbove = wallsTilemap != null && wallsTilemap.GetTile(above) != null;

            Tile tile = wallAbove ? PickRandomTile(holeInteriorTiles) : PickRandomTile(holeTopPlainTiles);
            holesTilemap.SetTile(cell, tile);

            // Y se borra el piso de abajo, si no el agujero queda dibujado
            // ENCIMA del piso en vez de ser un agujero EN el piso — la
            // diferencia entre un pozo y una mancha (mismo criterio que
            // `CarveTutorialExitHole`).
            if (floorVisualTilemap != null) floorVisualTilemap.SetTile(cell, null);

            ExitHole.Register(cell);

            // Los escalones, encima del negro del hueco. Cuanto mas adentro, mas
            // oscuros (ver `StairsSpriteFactory.DepthTint`): a esta escala la
            // profundidad la da la luz, no la perspectiva.
            int depthIndex = holeCells.Count - 1 - i;

            SpawnExitStairStep(wallsTilemap.GetCellCenterWorld(cell), stairsAlongY,
                depthIndex, holeCells.Count);
        }

        // Adonde camina el jugador al bajar: el fondo de la escalera, que es la
        // PRIMERA de `holeCells` porque la lista se armo desde el fondo.
        ExitHole.SetDescentEnd(wallsTilemap.GetCellCenterWorld(holeCells[0]));
    }

    /// <summary>Un escalon del hueco de salida.</summary>
    private void SpawnExitStairStep(Vector3 cellCenter, bool alongY, int depthIndex, int total)
    {
        GameObject obj = new GameObject("EscalonDeSalida");
        obj.transform.position = new Vector3(cellCenter.x, cellCenter.y, 0f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = StairsSpriteFactory.Get(alongY);
        renderer.color = StairsSpriteFactory.DepthTint(depthIndex, total);

        // Encima del tilemap de huecos (que va en 0) y por debajo de cualquier
        // cuerpo: los escalones son parte del piso, no un objeto.
        renderer.sortingOrder = 1;
    }

    /// <summary>Tres celdas de largo, a pedido. El ancho no se elige: es el del
    /// pasillo, que mide una.</summary>
    private const int ExitHoleLength = 3;

    /// <summary>Arma por código el trigger del fondo del pasillo de salida
    /// (ver `LevelExitTrigger`) — no hace falta ningún Prefab ni nada puesto
    /// a mano en el Editor, igual que el resto de lo que agrega el nivel
    /// procedural.</summary>
    private void SpawnExitTrigger()
    {
        if (!exitCorridorEnd.HasValue || levelExitDoor == null) return;

        Vector3 world = wallsTilemap.GetCellCenterWorld(exitCorridorEnd.Value);

        GameObject obj = new GameObject("LevelExitTrigger");
        obj.transform.position = new Vector3(world.x, world.y, 0f);

        // Un pelín más chico que el pasillo para que no se meta en la pared
        // de los costados, pero de sobra para que el jugador lo pise al
        // llegar al fondo.
        float size = Mathf.Max(1, exitCorridorWidth) * 0.9f;

        LevelExitTrigger trigger = obj.AddComponent<LevelExitTrigger>();
        trigger.Setup(levelExitDoor, new Vector2(size, size));
    }

    /// <summary>El cofre de loot automático (`Chest.IsAutoFree`) va siempre
    /// en la MISMA zona donde arranca el jugador, y pegado contra una pared
    /// que quede arriba suyo (celda caminable con un tile de pared justo en
    /// y+1 y piso libre en y-1 para poder acercarse) — como mira hacia abajo,
    /// así queda apoyado contra el fondo en vez de "flotando" en medio de la
    /// zona. El resto de los cofres (si hay más, comprables) se reparten
    /// entre las demás zonas como antes.</summary>
    private void PlaceChests()
    {
        Chest[] chests = FindObjectsOfType<Chest>();
        if (chests.Length == 0 || zoneCenters.Count == 0) return;

        foreach (Chest chest in chests)
        {
            if (chest == null) continue;

            int zoneIndex = chest.IsAutoFree ? startZoneIndex : PickLootZone();
            if (PlaceChestAgainstWall(chest, zoneIndex)) continue;

            // No hay pared servible en NINGUNA sala del mapa. En la práctica
            // no puede pasar —cada sala está tallada dentro de roca maciza—
            // pero si pasara, estos cofres no se pueden descartar como los
            // generados de más: son objetos puestos a mano en la escena, y uno
            // de ellos es el cofre gratis con el que arranca el jugador.
            //
            // Se los deja en el centro de la sala, que al menos es piso
            // seguro, y mirando hacia ABAJO: es la única orientación con sus 4
            // cuadros dibujados, así que es la que menos mal se ve sin pared
            // detrás (ver FacingFallbackOrder).
            chest.SetFacing(Chest.ChestFacing.Down);
            MoveToCellBase(chest.transform, new Vector3Int(zoneCenters[zoneIndex].x, zoneCenters[zoneIndex].y, 0));
        }
    }

    /// <summary>Genera cofres COMPRABLES de más, aparte del/los que ya están
    /// a mano en la escena — a pedido del usuario, para que el mapa tenga
    /// variedad de precios y, de paso, para que el jugador de verdad LLEGUE
    /// a ver cofres mirando hacia Arriba y hacia la Izquierda.
    ///
    /// Esto último era el bug real: `PlaceChestAgainstWall` ya sabía ubicar
    /// las 4 orientaciones desde hace rato (ver `FacingFallbackOrder` y
    /// `BackOffset`, que cubren las 4 sin favorecer ninguna), pero esa
    /// lógica solo ENTRA EN JUEGO si no hay pared para la orientación que el
    /// cofre ya trae — y en la escena solo había dos cofres, uno Down y uno
    /// Right, así que esas dos eran las únicas que el jugador podía llegar a
    /// ver (salvo una sala rarísima sin pared arriba ni a la izquierda del
    /// cofre, donde recién ahí el reintento probaba otra cosa). El problema
    /// no era de geometría, era que nunca se le pedía nada distinto.
    ///
    /// Por eso acá se CLONA el cofre comprable que ya esté en la escena
    /// (conserva sus sprites y el resto de su configuración tal cual) en vez
    /// de armar uno de código: un Chest tiene demasiados campos ajustados a
    /// mano (sprites por dirección, dispersión de loot, probabilidad de
    /// habilidad...) como para replicarlos sueltos sin arriesgar que alguno
    /// quede con el valor de fábrica en vez del que el usuario ya afinó.</summary>
    private void PlaceExtraChests()
    {
        if (zoneCenters.Count == 0) return;

        Chest template = null;
        foreach (Chest existing in FindObjectsOfType<Chest>())
        {
            if (existing != null && !existing.IsAutoFree) { template = existing; break; }
        }
        if (template == null) return;

        int count = Random.Range(extraPurchasableChestCountRange.x, extraPurchasableChestCountRange.y + 1);
        if (count <= 0) return;

        int[] costs = BuildTieredCosts(count);

        // Arranca en una orientación al azar del ciclo de 4 y va rotando, así
        // entre varios cofres generados en el mismo nivel terminan pasando
        // las 4 — Arriba e Izquierda incluidas — y no siempre en el mismo
        // orden partida tras partida.
        int facingStart = Random.Range(0, FacingFallbackOrder.Length);

        for (int i = 0; i < count; i++)
        {
            Chest.ChestFacing facing = FacingFallbackOrder[(facingStart + i) % FacingFallbackOrder.Length];

            // Sin arte propio para ese lado no se genera un cofre mirando
            // hacia ahi: se dibujaria con el arte de otra orientacion y
            // quedaria "volteado" contra una pared que no es la suya. Hoy
            // esto descarta Arriba (Chest2_U esta sin rebanar en el
            // tileset); el dia que se rebane, vuelve sola.
            if (!template.HasFacingArt(facing)) facing = Chest.ChestFacing.Down;

            Chest clone = Instantiate(template, template.transform.position, template.transform.rotation);
            clone.gameObject.name = "CofreGenerado" + i;

            // Antes de tocar nada más: sin esto, Instantiate copia el ID YA
            // RESUELTO del original (nunca está vacío a esta altura, porque
            // el Awake del original ya lo rellenó) y todos los clones
            // terminarían compartiendo el mismo contador de compras — ver el
            // comentario de `Chest.SetChestId`.
            clone.SetChestId(clone.gameObject.name);
            clone.SetCost(costs[i]);
            clone.SetFacing(facing);

            // Si no hay pared para él en NINGUNA sala del mapa, el cofre no
            // va. Es un cofre de más, generado: perder uno no le quita nada
            // al nivel, y dejarlo flotando sin respaldo sí le quitaría.
            if (!PlaceChestAgainstWall(clone, PickLootZone())) Destroy(clone.gameObject);
        }
    }

    /// <summary>Reparte Cost Range en "count" franjas iguales y sortea un
    /// precio dentro de cada una — así ningún cofre generado repite precio
    /// con otro de la misma tanda, y de paso queda una escalada prolija
    /// (barato → caro) en vez de puro azar que a veces da dos casi iguales.</summary>
    private int[] BuildTieredCosts(int count)
    {
        int[] costs = new int[count];
        float bandSize = (extraChestCostRange.y - extraChestCostRange.x) / (float)count;

        for (int i = 0; i < count; i++)
        {
            float bandMin = extraChestCostRange.x + bandSize * i;
            float bandMax = extraChestCostRange.x + bandSize * (i + 1);
            costs[i] = Mathf.RoundToInt(Random.Range(bandMin, bandMax));
        }

        return costs;
    }

    /// <summary>Orden en el que se prueban orientaciones alternativas cuando
    /// en la sala no hay ninguna pared que le sirva a la que traía el cofre.
    /// "Down" primero porque es la única que SIEMPRE tiene sus 4 cuadros de
    /// animación dibujados en el tileset; las otras tres pueden caer de
    /// vuelta a los de Down (ver `Chest.GetActiveFrames`).</summary>
    private static readonly Chest.ChestFacing[] FacingFallbackOrder =
    {
        Chest.ChestFacing.Down,
        Chest.ChestFacing.Right,
        Chest.ChestFacing.Left,
        Chest.ChestFacing.Up,
    };

    /// <summary>Deja el cofre con la ESPALDA contra una pared. Antes solo el
    /// cofre automático buscaba pared (y siempre arriba, asumiendo que
    /// miraba hacia abajo); el resto caían en un punto al azar de la sala,
    /// así que uno mirando a la derecha podía quedar sin nada a su izquierda,
    /// flotando en el medio.
    ///
    /// Primero se respeta la orientación con la que venía el cofre del
    /// Prefab. Solo si en esa sala no hay ninguna pared que le sirva se lo
    /// gira, porque girarlo puede dejarlo con los cuadros de Down si no le
    /// dibujaron los de ese lado.</summary>
    private bool PlaceChestAgainstWall(Chest chest, int zoneIndex)
    {
        if (TryPlaceInZone(chest, zoneIndex)) return true;

        // No había pared servible en SU sala. Antes acá se lo dejaba en el
        // centro de esa sala conservando su orientación, y ese era el bug:
        // un cofre mirando a la derecha quedaba plantado en el medio del piso
        // sin nada a su izquierda. La orientación de un cofre no es un
        // adorno — dice contra qué está apoyado — así que un cofre sin la
        // pared que le corresponde se lee directamente como un objeto
        // flotando.
        //
        // Ahora se prueban TODAS las demás salas antes de rendirse. Es barato
        // (solo corre en el caso raro) y en la práctica siempre encuentra:
        // cada sala está tallada dentro de roca maciza, así que paredes hay
        // en todas.
        for (int i = 0; i < zoneCenters.Count; i++)
        {
            if (i == zoneIndex) continue;
            if (TryPlaceInZone(chest, i)) return true;
        }

        return false;
    }

    /// <summary>Intenta apoyar el cofre contra una pared dentro de UNA sala.
    /// Primero con la orientación que ya traía, y solo si esa sala no tiene
    /// ninguna pared que le sirva se lo gira — girarlo puede dejarlo con los
    /// cuadros de Down si no le dibujaron los de ese lado.</summary>
    private bool TryPlaceInZone(Chest chest, int zoneIndex)
    {
        Vector2Int center = zoneCenters[zoneIndex];
        int radius = Mathf.Max(minZoneSize, maxZoneSize) + 2;

        if (TryFindWallBackedCell(center, radius, chest.Facing, out Vector3Int cell))
        {
            PlaceChestAt(chest, cell);
            return true;
        }

        foreach (Chest.ChestFacing facing in FacingFallbackOrder)
        {
            if (facing == chest.Facing) continue;
            if (!chest.HasFacingArt(facing)) continue;
            if (!TryFindWallBackedCell(center, radius, facing, out cell)) continue;

            chest.SetFacing(facing);
            PlaceChestAt(chest, cell);
            return true;
        }

        return false;
    }

    private void PlaceChestAt(Chest chest, Vector3Int cell)
    {
        MoveToCellBase(chest.transform, cell);
        chestCells[chest] = cell;

        // El cofre OCUPA su celda y la de arriba (su sprite mide una celda y
        // media y sobresale hacia alla). Sin esto, el decorado y sobre todo
        // los espejos de pared —que cuelgan en un muro con piso enfrente—
        // podian caer justo encima de un cofre ya colocado.
        propCells.Add(cell);
        propCells.Add(new Vector3Int(cell.x, cell.y + 1, 0));
    }

    /// <summary>Reparte rocas por el piso del mapa.
    ///
    /// SON OBSTÁCULOS DE VERDAD: tienen collider y se registran en
    /// `DynamicObstacles`, así que ni el jugador ni los enemigos les pasan por
    /// encima — hay que sacarles la vuelta. Es un cambio de criterio respecto
    /// de la primera versión, que las hacía atravesables: un adorno que se pisa
    /// es un dibujo en el piso, no una piedra.
    ///
    /// La lista está curada a mano (ver `BakeDecorEntries`) y son todas rocas
    /// de UNA celda. Quedan afuera los cacharros chiquitos del tileset, porque
    /// un obstáculo de media celda se lee como algo que se debería poder pisar;
    /// las ramas de la categoría "Blockage", porque ésas son la Barricada que
    /// se compra en la tienda (ver `Barricade`) y repetirlas de adorno
    /// enseñaría que una barricada es paisaje; y todo lo que ocupe más de una
    /// celda, que es de donde venían los objetos montados sobre la pared.
    ///
    /// Cada roca se planta solo donde se le pueda dar la vuelta por los cuatro
    /// lados (ver `HasRoomToWalkAround`): un obstáculo sorteado al azar no
    /// puede ser el que tapa el único corredor.</summary>
    private void PlaceDecor()
    {
        // También cubre una regeneración en la misma escena: no dejar celdas
        // de las rocas anteriores bloqueadas cuando se reemplace el contenedor.
        ClearProceduralDecorObstacleCells();

        if (bakedDecorEntries == null || bakedDecorEntries.Length == 0) return;
        if (zoneCenters.Count == 0) return;

        // Todas cuelgan de un contenedor que se destruye y se vuelve a crear en
        // cada generación. Sin esto se acumularían entre niveles: son
        // GameObjects sueltos, y cambiar de nivel no se los lleva.
        GameObject previous = GameObject.Find(DecorContainerName);
        if (previous != null) Destroy(previous);

        GameObject container = new GameObject(DecorContainerName);

        int count = Random.Range(decorCountRange.x, decorCountRange.y + 1);

        for (int i = 0; i < count; i++)
        {
            Sprite sprite = PickDecorSprite();
            if (sprite == null) continue;

            // La regla dura: si no entra en una celda, no se pone. Punto.
            if (!FitsInOneCell(sprite)) continue;

            Vector2Int zoneCenter = zoneCenters[Random.Range(0, zoneCenters.Count)];

            if (!TryFindDecorCell(zoneCenter, out Vector3Int cell)) continue;

            SpawnDecor(container.transform, sprite, cell, i);
        }
    }

    /// <summary>Sorteo con peso: las rocas más grandes del tileset pesan más
    /// que las chicas, así que son las que más se ven.</summary>
    private Sprite PickDecorSprite()
    {
        int total = 0;
        foreach (DecorEntry entry in bakedDecorEntries) total += Mathf.Max(1, entry.weight);

        int roll = Random.Range(0, total);

        foreach (DecorEntry entry in bakedDecorEntries)
        {
            roll -= Mathf.Max(1, entry.weight);
            if (roll < 0) return entry.sprite;
        }

        return bakedDecorEntries[bakedDecorEntries.Length - 1].sprite;
    }

    /// <summary>Si el dibujo entra entero en una celda del piso.
    ///
    /// ES UNA RED DE SEGURIDAD, Y HACE FALTA PORQUE YA FALLÓ UNA VEZ. La lista
    /// de rocas está elegida a mano y medida, pero eso vale hasta que alguien
    /// (yo, la próxima) agregue un sprite sin medirlo. En el tileset casi todo
    /// se ve de un cuadrito cuando lo mirás en la carpeta, y sin embargo las
    /// mesas miden 29x18 o 13x32 píxeles sobre celdas de 16: puestas como si
    /// fueran de una celda, quedan montadas sobre la pared o sobre el objeto de
    /// al lado. Fue exactamente el bug que se reportó con una captura.
    ///
    /// Así que el tamaño no se promete en una lista, se comprueba acá. Lo que
    /// no entra en una celda no entra al mapa, venga de donde venga.
    ///
    /// `sprite.bounds` ya viene en unidades de mundo (el alto en píxeles
    /// dividido por los Pixels Per Unit del sprite, 16 en todo este tileset),
    /// así que se compara directo contra el tamaño de celda sin convertir
    /// nada. El margen es solo para el ruido de coma flotante: una roca de
    /// 16x16 da 1.0 exacto en teoría y 0.99999994 en la práctica.</summary>
    private bool FitsInOneCell(Sprite sprite)
    {
        const float tolerance = 0.02f;

        Vector3 size = sprite.bounds.size;

        return size.x <= wallsTilemap.cellSize.x + tolerance
            && size.y <= wallsTilemap.cellSize.y + tolerance;
    }

    /// <summary>Cuantos espejos salen por nivel, en Facil.
    ///
    /// ====================== POCOS, SORTEADOS, Y MAS EN DIFICIL ======================
    ///
    /// Pocos porque el espejo no es decorado: cada uno es una trampa con
    /// consecuencia, y una sala sembrada de trampas iguales deja de tener
    /// sorpresas y pasa a tener un impuesto. Sorteados porque lo que hace
    /// interesante al espejo es encontrarlo donde no lo esperabas — con una
    /// cantidad fija el jugador los cuenta y los busca.
    ///
    /// EL RANGO SE DUPLICA POR CADA ESCALON DE DIFICULTAD: Facil 4-8, Normal
    /// 8-16, Dificil 16-32. Es la misma escala x2 que usa el resto del balance
    /// de `GameDifficulty`.
    ///
    /// Y LA BASE YA VA DOBLADA (pedido: "100% mas espejos de los que se
    /// generan actualmente, en todas las dificultades"). Se dobla el rango
    /// BASE y no el multiplicador, que es lo que hace que el aumento valga
    /// para las tres dificultades por igual en vez de solo para la mas
    /// alta.</summary>
    private static readonly Vector2Int MirrorCountRange = new Vector2Int(4, 8);

    private static int MirrorCount()
    {
        // 1 en Facil, 2 en Normal, 4 en Dificil.
        int doubling = 1 << (int)GameDifficulty.Current;

        return Random.Range(MirrorCountRange.x * doubling,
            MirrorCountRange.y * doubling + 1);
    }

    /// <summary>Reparte los espejos por las paredes de las salas.
    ///
    /// ====================== CUELGAN DE LA PARED ======================
    ///
    /// El espejo ya no es un mueble de pie en medio del cuarto: es un objeto
    /// de UNA celda colgado en un muro, como en la vida real. Se busca una
    /// celda de PARED cuya celda de abajo sea piso abierto: esa es una cara de
    /// muro que mira al cuarto, y el jugador puede pararse enfrente para
    /// repararlo. De paso desaparece el problema del espejo que estorba en un
    /// pasillo: la pared ya estaba bloqueando ese paso.
    ///
    /// Y VAN EN SU PROPIO CONTENEDOR que se destruye y se rehace en cada
    /// generacion, igual que el decorado: son GameObjects sueltos y cambiar de
    /// nivel no se los llevaria.</summary>
    private void PlaceMirrors()
    {
        if (zoneCenters.Count == 0) return;

        const string containerName = "Espejos";

        GameObject previous = GameObject.Find(containerName);
        if (previous != null) Destroy(previous);

        GameObject container = new GameObject(containerName);

        int count = MirrorCount();

        for (int i = 0; i < count; i++)
        {
            Vector2Int zoneCenter = zoneCenters[Random.Range(0, zoneCenters.Count)];

            if (!TryFindMirrorWall(zoneCenter, out Vector3Int wallCell)) continue;

            BreakableMirror mirror = BreakableMirror.Create(
                wallsTilemap.GetCellCenterWorld(wallCell));

            mirror.transform.SetParent(container.transform, true);

            // SE OCUPAN LA PARED Y EL PISO DE ENFRENTE: la pared para que no
            // caigan dos espejos en el mismo muro, y el piso para que el
            // decorado no tape el unico lugar desde donde se repara.
            propCells.Add(wallCell);
            propCells.Add(new Vector3Int(wallCell.x, wallCell.y - 1, 0));
            propCells.Add(new Vector3Int(wallCell.x, wallCell.y - 2, 0));
        }
    }

    /// <summary>Una celda de pared con piso abierto justo debajo: una cara de
    /// muro que mira al cuarto. Mismo espiritu que `TryFindDecorCell`, pero
    /// buscando el borde de la sala en vez de su interior.</summary>
    private bool TryFindMirrorWall(Vector2Int zoneCenter, out Vector3Int cell)
    {
        int radius = Mathf.Max(minZoneSize, maxZoneSize);

        for (int attempt = 0; attempt < 32; attempt++)
        {
            Vector2Int floor = zoneCenter + new Vector2Int(
                Random.Range(-radius, radius + 1), Random.Range(-radius, radius + 1));
            Vector2Int wall = new Vector2Int(floor.x, floor.y + 1);

            // El piso de enfrente tiene que ser transitable de verdad...
            if (!IsOpenFloorCell(floor)) continue;
            Vector2Int secondFront = new Vector2Int(floor.x, floor.y - 1);
            if (!IsOpenFloorCell(secondFront)) continue;

            // ...y la celda de arriba, un muro real del nivel.
            if (wall.x < 0 || wall.x >= boundaryWidth || wall.y < 0 || wall.y >= boundaryHeight) continue;
            if (wallsTilemap.GetTile(new Vector3Int(wall.x, wall.y, 0)) == null) continue;

            Vector3Int wallCell = new Vector3Int(wall.x, wall.y, 0);
            Vector3Int floorCell = new Vector3Int(floor.x, floor.y, 0);
            Vector3Int secondFrontCell = new Vector3Int(secondFront.x, secondFront.y, 0);

            if (propCells.Contains(wallCell) || propCells.Contains(floorCell)
                || propCells.Contains(secondFrontCell)) continue;

            cell = wallCell;
            return true;
        }

        cell = default;
        return false;
    }

    private bool TryFindDecorCell(Vector2Int zoneCenter, out Vector3Int cell)
    {
        int radius = Mathf.Max(minZoneSize, maxZoneSize);

        for (int attempt = 0; attempt < 24; attempt++)
        {
            Vector2Int candidate = zoneCenter + new Vector2Int(Random.Range(-radius, radius + 1), Random.Range(-radius, radius + 1));

            if (!IsOpenFloorCell(candidate)) continue;
            if (propCells.Contains(new Vector3Int(candidate.x, candidate.y, 0))) continue;
            if (!HasRoomToWalkAround(candidate)) continue;

            cell = new Vector3Int(candidate.x, candidate.y, 0);
            return true;
        }

        cell = default;
        return false;
    }

    /// <summary>Que haya piso libre en los cuatro costados de la celda.
    ///
    /// Es la condición que permite sortear estas cosas sin romper el nivel. Un
    /// obstáculo sólido puesto al azar en un corredor de una celda lo sella, y
    /// no hay forma de que el jugador lo rodee ni de que el pathfinding
    /// encuentre otro camino. Exigiendo paso por los cuatro lados, la roca
    /// siempre es algo a lo que se le da la vuelta y nunca algo que corta.</summary>
    private bool HasRoomToWalkAround(Vector2Int cell)
    {
        return IsOpenFloorCell(new Vector2Int(cell.x - 1, cell.y))
            && IsOpenFloorCell(new Vector2Int(cell.x + 1, cell.y))
            && IsOpenFloorCell(new Vector2Int(cell.x, cell.y - 1))
            && IsOpenFloorCell(new Vector2Int(cell.x, cell.y + 1));
    }

    private void SpawnDecor(Transform parent, Sprite sprite, Vector3Int cell, int index)
    {
        GameObject obj = new GameObject("Roca" + index);
        obj.transform.SetParent(parent, true);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = DecorSortingOrder;

        // El collider cubre la CELDA, no el dibujo: el dibujo tiene
        // transparencias y bordes irregulares, y lo que el jugador tiene que
        // sentir sólido es el cuadrado que el mapa ya dio por ocupado.
        BoxCollider2D collider = obj.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(wallsTilemap.cellSize.x, wallsTilemap.cellSize.y);

        // MoveToCellBase apoya la base del dibujo en el piso de la celda, así
        // que el collider queda corrido hacia arriba respecto del centro de la
        // celda — se compensa acá, después de posicionar.
        MoveToCellBase(obj.transform, cell);
        collider.offset = new Vector2(0f, wallsTilemap.GetCellCenterWorld(cell).y - obj.transform.position.y);

        // También para el pathfinding, no solo para la física: sin esto los
        // enemigos caminarían directo contra la roca y se quedarían
        // empujándola para siempre, que es justo el atasco que ya se arregló
        // una vez.
        DynamicObstacles.Register(wallsTilemap.GetCellCenterWorld(cell), wallsTilemap);
        proceduralDecorObstacleCells.Add(new Vector2Int(cell.x, cell.y));
    }

    private static void ClearProceduralDecorObstacleCells()
    {
        foreach (Vector2Int cell in proceduralDecorObstacleCells)
        {
            DynamicObstacles.UnregisterCell(cell);
        }

        proceduralDecorObstacleCells.Clear();
    }

    /// <summary>Por DEBAJO de todo lo que se mueve.
    ///
    /// No es 3 sino 2 justamente para no EMPATAR con nada: los bichos que se
    /// arrastran (rata, serpiente, tortuga) se dibujan en 3 y los que caminan
    /// en 4 (ver `GoblinAI.ApplyCreatureSortingOrder`). Un empate no se ve como
    /// "están a la misma altura", se ve como un parpadeo: entre dos cosas del
    /// mismo orden el azar del orden de dibujo decide distinto cada vez.
    ///
    /// Empatar con la capa "Objects2" (que también va en 2) sí es inofensivo:
    /// una roca solo se planta donde no haya ningún otro objeto, ni en su celda
    /// ni en las cuatro de al lado.</summary>
    private const int DecorSortingOrder = 2;

    private const string DecorContainerName = "Decorados";

    /// <summary>EL REPASO FINAL: ningún cofre puede terminar sin la pared que
    /// su orientación promete.
    ///
    /// POR QUÉ EXISTE ESTO Y NO ALCANZA CON COLOCARLOS BIEN. La regla —un
    /// cofre que mira a la derecha tiene pared a su izquierda— es de las que
    /// el jugador NOTA al instante cuando se rompe: un cofre sin respaldo se
    /// ve flotando en el medio del piso. Se reportó dos veces, y leyendo el
    /// código no encontré el camino que la viola: todos los que conozco pasan
    /// por `IsWallBackedFloor`, que la chequea bien.
    ///
    /// Así que en vez de seguir adivinando, acá se comprueba al final, cuando
    /// ya nadie va a mover nada más. Si algún camino que se me escapó dejó un
    /// cofre mal, esto lo endereza igual. Primero probando GIRARLO en la celda
    /// donde ya está (si tiene pared en otro lado, girarlo es lo más barato y
    /// lo menos brusco) y recién si eso no sirve, mudándolo.</summary>
    private void VerifyChestBacking()
    {
        foreach (Chest chest in FindObjectsOfType<Chest>())
        {
            if (chest == null) continue;

            // Un cofre que nunca pasó por la colocación no tiene celda
            // anotada: se lo trata como mal puesto y se lo coloca de cero.
            if (chestCells.TryGetValue(chest, out Vector3Int cell)
                && IsWallBackedFloor(new Vector2Int(cell.x, cell.y), chest.Facing))
            {
                continue;
            }

            if (TryReFaceInPlace(chest, cell)) continue;

            PlaceChestAgainstWall(chest, PickLootZone());
        }
    }

    private bool TryReFaceInPlace(Chest chest, Vector3Int cell)
    {
        Vector2Int cell2 = new Vector2Int(cell.x, cell.y);

        foreach (Chest.ChestFacing facing in FacingFallbackOrder)
        {
            if (facing == chest.Facing) continue;
            if (!chest.HasFacingArt(facing)) continue;
            if (!IsWallBackedFloor(cell2, facing)) continue;

            chest.SetFacing(facing);
            return true;
        }

        return false;
    }

    /// <summary>Hacia dónde queda la ESPALDA de algo que mira para "facing".</summary>
    private static Vector2Int BackOffset(Chest.ChestFacing facing)
    {
        switch (facing)
        {
            case Chest.ChestFacing.Up: return Vector2Int.down;
            case Chest.ChestFacing.Left: return Vector2Int.right;
            case Chest.ChestFacing.Right: return Vector2Int.left;
            default: return Vector2Int.up; // Down
        }
    }

    /// <summary>Apoya el objeto en una celda: centrado a lo ancho y con la
    /// BASE del sprite calzada en el borde de abajo de la celda.
    ///
    /// El desplazamiento se calcula desde el pivote real del sprite: uno
    /// centrado se sube medio alto, uno anclado abajo no se desplaza. Esto
    /// importa para los sprites generados por código, como el cofre moderno,
    /// cuyo pivote inferior no puede tratarse como si estuviera centrado.</summary>
    /// <summary>Marca el pasillo de salida como ocupado para que NADA se
    /// ponga ahí.
    ///
    /// EL BUG QUE ARREGLA: salía una roca plantada en el medio del pasillo y el
    /// nivel quedaba imposible de terminar. No era mala suerte de una vez — el
    /// reparto de objetos miraba el piso y el pasillo ES piso, así que podía
    /// pasar en cualquier partida.
    ///
    /// POR QUE EL PASILLO Y NO TODO EL MAPA. Una roca en medio de una sala es
    /// un obstáculo: se rodea, y hasta está bueno que estorbe. El pasillo de
    /// salida no se puede rodear — mide una celda de ancho y es el único camino
    /// al piso siguiente. Ahí un obstáculo no es dificultad, es un callejón sin
    /// salida.
    ///
    /// SE REUSA `propCells` EN VEZ DE AGREGAR OTRA LISTA. Ese conjunto es el
    /// que TODOS los repartos ya consultan antes de poner algo —rocas, cofres,
    /// cajas, estantes— así que marcando el pasillo ahí quedan cubiertos todos
    /// de una, incluidos los que se agreguen mañana sin acordarse de esto.
    ///
    /// Y VA DESPUES DEL `Clear`, que es lo que lo hace funcionar: el pasillo se
    /// talla mucho antes de que se repartan los objetos, y en el medio
    /// `propCells` se vacía. Anotarlo al tallar habría sido anotarlo para que
    /// lo borren.
    ///
    /// Lo que SI se pone en el pasillo —la puerta, el Centro dormido, el
    /// hueco— no pasa por este conjunto: cada uno elige su celda por su cuenta
    /// (ver `CarveLevelExitHole` y `PlaceDormantEnergyCenter`, que preguntan
    /// por el piso y no por la ocupación). Así que reservarlo no les estorba.
    /// </summary>
    private void ReserveExitCorridor()
    {
        for (int i = 0; i < exitCorridorRects.Count; i++)
        {
            CellRect rect = exitCorridorRects[i];

            for (int y = rect.MinY; y < rect.MaxY; y++)
            {
                for (int x = rect.MinX; x < rect.MaxX; x++)
                {
                    propCells.Add(new Vector3Int(x, y, 0));
                }
            }
        }
    }

    private void MoveToCellBase(Transform target, Vector3Int cell)
    {
        // Queda marcada como ocupada apenas se apoya algo acá, así que lo
        // siguiente que busque lugar ya la descarta. Es el único lugar por el
        // que pasan todos los objetos que se apoyan contra una pared, así que
        // es el único donde hay que acordarse de anotarlo.
        propCells.Add(cell);

        Vector3 center = wallsTilemap.GetCellCenterWorld(cell);
        float y = center.y;

        SpriteRenderer renderer = target.GetComponentInChildren<SpriteRenderer>();
        if (renderer != null && renderer.sprite != null)
        {
            float halfCell = wallsTilemap.cellSize.y * 0.5f;
            float spriteHeight = renderer.sprite.bounds.size.y * Mathf.Abs(target.lossyScale.y);
            float pivotFromBottom = renderer.sprite.rect.height > 0f
                ? renderer.sprite.pivot.y / renderer.sprite.rect.height
                : 0.5f;
            float pivotOffset = spriteHeight * pivotFromBottom;
            y = center.y - halfCell + pivotOffset;
        }

        target.position = new Vector3(center.x, y, target.position.z);

        // Y la celda bloqueada se muda con el. Es el unico lugar por el que
        // pasan todos los muebles que se apoyan contra una pared, asi que es el
        // unico donde hay que acordarse (ver `LootDropperBase.RefreshObstacleCell`).
        //
        // Lo que no sea un mueble —la puerta de salida, por ejemplo— no tiene
        // el componente y no anota nada: justamente no queremos bloquearle la
        // celda al pasillo de salida.
        LootDropperBase prop = target.GetComponent<LootDropperBase>();
        if (prop != null) prop.RefreshObstacleCell();
    }

    /// <summary>Las cajas rompibles se reparten al azar por todo el mapa —
    /// salvo la de Object Id "0" (identidad puesta a mano en el Inspector),
    /// que va siempre en la misma zona donde arranca el jugador, igual que
    /// el cofre automático.</summary>
    /// <summary>Reparte de 3 a 13 huevos aleatorios por todo el mapa. El
    /// número se sortea una vez por piso y se conserva al regenerar ese piso.
    ///
    /// EL ID LLEVA EL NUMERO DE PISO, y eso no es decoracion. Los huevos
    /// recuerdan haber sido rotos a traves de la tecla R (`CrateProgress`, por
    /// `objectId`): sin el piso adentro del id, el "huevo_0" del piso 2 nacia
    /// YA ROTO porque el del piso 1 se habia roto con ese mismo nombre, y la
    /// caceria del piso 2 era imposible de completar.</summary>
    /// <summary>Apaga la luz de una o dos habitaciones y le pone a cada una su
    /// candelabro.
    ///
    /// QUE ZONAS QUEDAN FUERA, Y POR QUE CADA UNA:
    ///
    /// - **La de entrada** (`startZoneIndex`): aparecer a oscuras en una sala
    ///   que no se conoce es la peor primera impresion posible de un piso.
    /// - **La de salida** (`endZoneIndex`): ahi esta la puerta y los sellos, o
    ///   sea el trabajo mas delicado del piso. A oscuras seria castigar el
    ///   final, no la exploracion.
    /// - **Las que tienen Grieta** (`riftZoneIndices`): una Grieta YA tira luz
    ///   electrica propia. Poner un candelabro al lado seria venderle luz a
    ///   alguien que ya la tiene, que es el caso que se pidio evitar — y
    ///   oscurecer una sala que de todos modos brilla se veria mal.
    ///
    /// Es la misma lista de exclusiones que ya usa este generador unas lineas
    /// mas arriba para otra cosa, y no es casualidad: son las tres zonas con
    /// trabajo adentro.
    ///
    /// DOS COMO MAXIMO, aunque haya ocho zonas libres. Es lo que mantiene la
    /// oscuridad como un lugar que te encontras y no como el clima del piso; y
    /// de paso acota el costo de dibujo a dos mallas (ver `DarkZone`).</summary>
    private void PlaceDarkZones()
    {
        DarkZone.ClearAll();

        if (wallsTilemap == null || zoneBounds.Count == 0) return;

        List<int> candidates = new List<int>();
        for (int i = 0; i < zoneBounds.Count; i++)
        {
            if (i == startZoneIndex || i == endZoneIndex || riftZoneIndices.Contains(i)) continue;
            candidates.Add(i);
        }

        if (candidates.Count == 0) return;

        int wanted = Mathf.Min(candidates.Count, Random.Range(1, 3));

        for (int made = 0; made < wanted; made++)
        {
            int pick = Random.Range(0, candidates.Count);
            int zoneIndex = candidates[pick];
            candidates.RemoveAt(pick);

            CellRect bounds = zoneBounds[zoneIndex];

            // El rectangulo en mundo, con media celda de sobra por lado: sin
            // ese margen la malla termina exactamente en el centro de la celda
            // del borde y queda media casilla iluminada contra la pared.
            Vector3 min = wallsTilemap.GetCellCenterWorld(new Vector3Int(bounds.MinX, bounds.MinY, 0));
            Vector3 max = wallsTilemap.GetCellCenterWorld(new Vector3Int(bounds.MaxX, bounds.MaxY, 0));

            Rect area = new Rect(min.x - 0.5f, min.y - 0.5f,
                (max.x - min.x) + 1f, (max.y - min.y) + 1f);

            // Mantener una sola intensidad visual en todas las zonas de tinieblas.
            // La variante clara conserva el humo gris blanquecino y más transparente.
            DarkZone zone = DarkZone.Create(area, true);
            if (zone == null) continue;

            Vector3 spot = RandomSpotInZone(zoneIndex);
            Candelabra.Create(spot, zone);
        }
    }

    private void PlaceSecretEggs()
    {
        EggHuntProgress.DecideOnce();

        if (!EggHuntProgress.IsEggRun || zoneCenters.Count == 0)
        {
            EasterRabbit.ClearAll();

            // Sin huevos igual puede haber coneja: es la mascota que el Gato
            // presta al final del tutorial, y acompania en todos los pisos
            // (ver `EasterRabbit.SpawnForFloor`).
            EasterRabbit.SpawnForFloor();
            return;
        }

        // Cada huevo con su dibujo, y todos distintos: es lo unico que le
        // sugiere al jugador que son un conjunto (ver `EggSpriteFactory`).
        int designs = EggSpriteFactory.DesignCount;
        int floor = ChakraProgress.FurthestLevelCleared;
        int wanted = EggHuntProgress.LoadFloor(floor);
        List<Vector2> positions = new List<Vector2>(wanted);

        if (EggHuntProgress.HasLayout(floor))
        {
            for (int i = 0; i < wanted; i++) positions.Add(EggHuntProgress.PositionAt(floor, i));

            // ============ UN LAYOUT VIEJO AMONTONADO SE VUELVE A SORTEAR ============
            //
            // El layout se guarda por piso para que los huevos no se muevan
            // entre visitas, y eso incluye los que se sortearon ANTES de que
            // existiera el tope por sala. Sin esto, la partida en curso se
            // quedaria para siempre con los huevos amontonados y el arreglo
            // solo se veria empezando de cero.
            //
            // Se vuelve a sortear el layout entero y no solo los amontonados:
            // mover unos pocos deja el resto donde estaba y el reparto queda
            // a medias igual.
            if (EggsAreTooClustered(positions))
            {
                positions.Clear();
                SpreadEggs(wanted, positions);
                EggHuntProgress.StoreLayout(floor, positions);
            }
        }
        else
        {
            // El primer layout se sortea una sola vez y se guarda por piso.
            SpreadEggs(wanted, positions);
            EggHuntProgress.StoreLayout(floor, positions);
        }

        EggHuntProgress.BeginFloor(floor);
        for (int i = 0; i < wanted; i++)
        {
            if (EggHuntProgress.IsBroken(floor, i)) continue;
            Vector3 world = positions[i];
            Vector3Int cell = wallsTilemap.WorldToCell(world);
            propCells.Add(cell);

            string id = "p" + floor + "_" + i;
            SecretEgg.Spawn(world, i % designs, id, floor, i);
        }

        // Una sola coneja recorre todos los huevos activos del piso — y si el
        // jugador ya tiene su mascota, ESA hace el recorrido: los huevos son
        // uno de los destinos a los que guia. Ver `SpawnForFloor`.
        if (EasterRabbit.SpawnForFloor() == null)
            EasterRabbit.SpawnForEggs(floor * 1000 + wanted);
    }

    /// <summary>Cuantos huevos como mucho en la misma sala.
    ///
    /// Pedido: "NUNCA deben salir todos en la misma habitacion, esta bien que
    /// salgan 2 o 3 a lo mucho pero mas NO (...) el chiste de los huevos es
    /// buscarlos por todo el mapa".</summary>
    private const int MaxEggsPerZone = 3;

    /// <summary>Reparte los huevos del piso entre las salas, y anota cada
    /// posicion.
    ///
    /// ====================== POR QUE NO ALCANZABA CON `RandomZoneSpot` ======================
    ///
    /// Eso es lo que hacia antes, una vez por huevo. `RandomZoneSpot` pide la
    /// sala a `PickLootZone`, que PREFIERE las salas que todavia no tienen
    /// nada... pero cuando se le acaban —y se le acaban siempre, porque los
    /// cofres y las cajas se colocan ANTES que los huevos (ver el orden en
    /// `PlaceProps`)— se cae a un sorteo uniforme entre TODAS las salas, sin
    /// memoria. Con hasta 13 huevos (ver `EggHuntProgress.MaxEggsPerFloor`) y
    /// un puñado de salas, ese sorteo amontona: cuatro o cinco en la misma
    /// sala es un resultado comun, y todos en una es posible.
    ///
    /// ====================== SE REPARTEN POR VUELTAS ======================
    ///
    /// Una sala al azar por huevo no es lo mismo que un huevo por sala: lo
    /// primero amontona por azar y lo segundo reparte por construccion. Asi
    /// que las salas se barajan y se reparte de a UNA VUELTA — un huevo a cada
    /// sala— antes de empezar la segunda. Una sala recibe su segundo huevo
    /// solo cuando todas tienen el primero, que es exactamente lo que el
    /// pedido describe: buscarlos por todo el mapa, de a uno.
    ///
    /// EL TOPE PUEDE SUBIR SI NO ALCANZAN LAS SALAS, y tiene que poder: con 13
    /// huevos y 4 salas, un tope rigido de 3 dejaria un huevo sin lugar. En
    /// ese caso el tope sube lo justo para que entren todos, que es preferible
    /// a perder un huevo del conteo del piso.</summary>
    private void SpreadEggs(int wanted, List<Vector2> positions)
    {
        List<int> usable = new List<int>();
        for (int i = 0; i < zoneCenters.Count; i++)
        {
            if (i == startZoneIndex || riftZoneIndices.Contains(i)) continue;
            usable.Add(i);
        }

        // Sin salas libres, valen todas: es mejor un huevo en la sala de
        // inicio que un huevo sin lugar.
        if (usable.Count == 0)
            for (int i = 0; i < zoneCenters.Count; i++) usable.Add(i);

        if (usable.Count == 0) return;

        for (int i = usable.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int swap = usable[i];
            usable[i] = usable[j];
            usable[j] = swap;
        }

        int cap = Mathf.Max(MaxEggsPerZone,
            Mathf.CeilToInt(wanted / (float)usable.Count));

        for (int round = 0; round < cap && positions.Count < wanted; round++)
        {
            for (int i = 0; i < usable.Count && positions.Count < wanted; i++)
            {
                // `RandomSpotInZone` ya reserva la celda en `propCells`.
                positions.Add(RandomSpotInZone(usable[i]));

                // La sala queda marcada igual que antes, para que los
                // estantes que se colocan despues no se le encimen.
                usedLootZones.Add(usable[i]);
            }
        }
    }

    /// <summary>Si un layout ya guardado tiene mas huevos de la cuenta en
    /// alguna sala.
    ///
    /// Cuenta por la sala que CONTIENE cada posicion (`zoneBounds`), no por la
    /// mas cercana: dos salas vecinas pueden tener sus centros a la misma
    /// distancia de un punto del pasillo, y lo que se esta contando es en que
    /// habitacion esta parado el jugador cuando lo encuentra.</summary>
    private bool EggsAreTooClustered(List<Vector2> positions)
    {
        if (positions == null || positions.Count <= MaxEggsPerZone) return false;

        int zones = Mathf.Min(zoneBounds.Count, zoneCenters.Count);
        if (zones == 0) return false;

        int[] perZone = new int[zones];
        int loose = 0;

        for (int i = 0; i < positions.Count; i++)
        {
            Vector3Int cell = wallsTilemap.WorldToCell(positions[i]);
            int found = -1;

            for (int z = 0; z < zones; z++)
            {
                CellRect r = zoneBounds[z];
                if (cell.x < r.MinX || cell.x > r.MaxX) continue;
                if (cell.y < r.MinY || cell.y > r.MaxY) continue;

                found = z;
                break;
            }

            if (found >= 0) perZone[found]++;
            else loose++;
        }

        for (int z = 0; z < zones; z++)
        {
            if (perZone[z] > MaxEggsPerZone) return true;
        }

        // Los que no cayeron en ninguna sala (pasillos) no cuentan como
        // amontonados: no hay sala que puedan llenar.
        return loose > 0 && loose == positions.Count;
    }

    private void PlaceCrates()
    {
        BreakableCrate[] crates = FindObjectsOfType<BreakableCrate>();
        if (crates.Length == 0 || zoneCenters.Count == 0) return;

        foreach (BreakableCrate crate in crates)
        {
            if (crate == null) continue;

            // La caja "0" va siempre en la zona donde arranca el jugador
            // (identidad puesta a mano en el Inspector); el resto, repartidas.
            int zoneIndex = crate.ObjectId == "0" ? startZoneIndex : PickLootZone();

            if (cratesAgainstWalls && TryPlaceCrateAgainstWall(crate, zoneIndex))
            {
                crate.SetSnowSurfacePlacement(SnowField.HasSnow(crate.transform.position));
                continue;
            }

            Vector3 world = RandomSpotInZone(zoneIndex);
            crate.transform.position = new Vector3(world.x, world.y, crate.transform.position.z);
            crate.SetSnowSurfacePlacement(SnowField.HasSnow(crate.transform.position));

            // Esta no pasa por `MoveToCellBase` (no va apoyada contra ninguna
            // pared), asi que le toca avisar a mano.
            crate.RefreshObstacleCell();
        }
    }

    /// <summary>Conserva un solo bookshelf en el acceso al pasillo de salida.
    /// Los objetos extra de una escena vieja se eliminan, y el estante queda
    /// apoyado contra una pared fuera de la ruta hacia la puerta. Si no se pudo
    /// tallar el pasillo, se coloca en la zona de salida, junto a la puerta.</summary>
    private void PlaceBookshelves()
    {
        List<Bookshelf> all = new List<Bookshelf>(FindObjectsOfType<Bookshelf>());
        if (all.Count == 0) return;

        // El orden de FindObjectsOfType no es estable. El nombre da siempre el
        // mismo objeto como archivo principal si una escena contiene más de uno.
        all.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        Bookshelf archive = all[0];

        for (int i = 1; i < all.Count; i++)
        {
            if (all[i] != null) Destroy(all[i].gameObject);
        }

        // Desconectar la interacción antigua, que abría un desafío concreto
        // desde cada estante. La interfaz de archivo se conecta en la Fase 2.
        BookshelfChallenge oldChallenge = archive.GetComponent<BookshelfChallenge>();
        if (oldChallenge != null)
        {
            oldChallenge.enabled = false;
            Destroy(oldChallenge);
        }

        Vector3Int cell;
        Chest.ChestFacing facing;
        if (exitCorridorDoor.HasValue)
        {
            // El archivo ocupa el umbral: sus tres candados y el infinito
            // forman la propia salida. La puerta lógica conserva su progreso,
            // pero el sprite antiguo queda sustituido por el estante.
            cell = exitCorridorDoor.Value;
            facing = Chest.ChestFacing.Down;
        }
        else if (!TryFindBookshelfExitCell(out cell, out facing))
        {
            Destroy(archive.gameObject);
            return;
        }

        archive.gameObject.SetActive(true);
        MoveToCellBase(archive.transform, cell);

        // El dibujo gira hacia su pared: frente, espalda o canto segun donde
        // quedo el muro de apoyo (ver `Bookshelf.SetFacing`).
        archive.SetFacing(facing);

        if (levelExitDoor != null)
        {
            Vector2 openingDirection = exitCorridorDoor.HasValue
                ? exitCorridorFirstStep
                : (Vector2)levelExitDoor.transform.position - (Vector2)archive.transform.position;
            if (openingDirection.sqrMagnitude < 0.001f)
                openingDirection = Vector2.up;
            levelExitDoor.SetBookshelfExit(archive, openingDirection);
        }
        else archive.RefreshObstacleCell();

        if (endZoneIndex >= 0) usedLootZones.Add(endZoneIndex);
    }

    /// <summary>Encuentra un apoyo contra pared cerca de la boca del pasillo.
    /// Si no existe pasillo, busca en la zona de salida sin ocupar la celda de
    /// la puerta. La franja recta entre puerta y sala se deja libre.</summary>
    private bool TryFindBookshelfExitCell(out Vector3Int result, out Chest.ChestFacing resultFacing)
    {
        result = default(Vector3Int);
        resultFacing = Chest.ChestFacing.Down;
        if (wallsTilemap == null || zoneCenters.Count == 0) return false;

        bool hasExitCorridor = exitCorridorDoor.HasValue;
        if (endZoneIndex < 0 || endZoneIndex >= zoneCenters.Count
            || endZoneIndex >= zoneBounds.Count) return false;

        Vector2Int doorCell = hasExitCorridor
            ? (Vector2Int)exitCorridorDoor.Value
            : zoneCenters[endZoneIndex];

        Vector2Int searchCenter = hasExitCorridor
            ? doorCell - exitCorridorFirstStep * 3
            : zoneCenters[endZoneIndex];

        CellRect bounds = zoneBounds[endZoneIndex];

        // ====================== NO MAS LEJOS QUE MEDIA SALA ======================
        //
        // Eran `maxZoneSize + 2` = trece celdas, y una sala mide entre siete y
        // once. O sea que el anillo podia salirse de la parte de la sala donde
        // esta la puerta y meterse en otro lobulo —las salas tienen de uno a
        // tres (`roomMinLobes`/`roomMaxLobes`)— que a la vista ES otra sala.
        // Ese era el reporte: el estante aparecia lejos de la puerta de salida,
        // incluso en otra habitacion.
        //
        // El error no era el numero suelto: era el ORDEN DE PREFERENCIA que ese
        // numero dejaba pasar. El anillo crece desde la puerta y se queda con
        // el primer radio que tenga una celda apoyada contra pared, asi que con
        // trece de margen una pared a trece celdas le ganaba a un piso libre a
        // tres. Apoyarlo contra un muro importa menos que tenerlo a la vista de
        // la puerta de la que habla.
        //
        // Con medio `maxZoneSize` no hay radio que alcance para irse de la
        // sala. Y casi nunca hace falta tanto: el pasillo atraviesa un muro, asi
        // que las celdas de ESE mismo muro, a uno o dos pasos de la boca, ya
        // estan apoyadas. Si aun asi no hubiera ninguna, abajo esta el respaldo,
        // que se queda con el piso libre MAS CERCANO a la puerta.
        int maxRadius = Mathf.Max(2, maxZoneSize / 2);

        for (int radius = 0; radius <= maxRadius; radius++)
        {
            List<Vector3Int> candidates = new List<Vector3Int>();
            List<Chest.ChestFacing> candidateFacings = new List<Chest.ChestFacing>();

            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    if (radius > 0 && Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != radius) continue;

                    Vector2Int candidate = searchCenter + new Vector2Int(dx, dy);
                    if (candidate.x < bounds.MinX || candidate.x >= bounds.MaxX
                        || candidate.y < bounds.MinY || candidate.y >= bounds.MaxY) continue;

                    int doorDistance = Mathf.Max(Mathf.Abs(candidate.x - doorCell.x),
                        Mathf.Abs(candidate.y - doorCell.y));
                    if (doorDistance < 2) continue;

                    if (hasExitCorridor)
                    {
                        Vector2Int offset = candidate - doorCell;
                        int along = (offset.x * exitCorridorFirstStep.x + offset.y * exitCorridorFirstStep.y);
                        int lateral = Mathf.Abs(offset.x * exitCorridorFirstStep.y
                            - offset.y * exitCorridorFirstStep.x);
                        if (along <= 0 && along >= -4 && lateral == 0) continue;
                    }

                    if (propCells.Contains(new Vector3Int(candidate.x, candidate.y, 0))) continue;

                    // La primera orientacion servida se queda con el lugar
                    // Y SE RECUERDA: es la que decide con que cara se dibuja
                    // el mueble. `FacingFallbackOrder` arranca por Down (pared
                    // arriba), que es la unica vista con los nichos visibles,
                    // asi que el frente gana siempre que la sala lo permita.
                    bool backed = false;
                    Chest.ChestFacing backedFacing = Chest.ChestFacing.Down;
                    for (int i = 0; i < FacingFallbackOrder.Length; i++)
                    {
                        if (IsWallBackedFloor(candidate, FacingFallbackOrder[i]))
                        {
                            backed = true;
                            backedFacing = FacingFallbackOrder[i];
                            break;
                        }
                    }
                    if (!backed) continue;

                    candidates.Add(new Vector3Int(candidate.x, candidate.y, 0));
                    candidateFacings.Add(backedFacing);
                }
            }

            if (candidates.Count > 0)
            {
                int pick = Random.Range(0, candidates.Count);
                result = candidates[pick];
                resultFacing = candidateFacings[pick];
                return true;
            }
        }

        // Respaldo para una zona de salida angosta o sin una pared utilizable:
        // un piso libre cercano a la puerta es preferible a esconder el archivo.
        Vector3Int fallback = default(Vector3Int);
        int fallbackDistance = int.MaxValue;
        for (int y = bounds.MinY; y < bounds.MaxY; y++)
        {
            for (int x = bounds.MinX; x < bounds.MaxX; x++)
            {
                Vector2Int candidate = new Vector2Int(x, y);
                int doorDistance = Mathf.Max(Mathf.Abs(x - doorCell.x), Mathf.Abs(y - doorCell.y));
                if (doorDistance < 2 || !IsOpenFloorCell(candidate)) continue;

                // ESTE RESPALDO NO LLEVA TOPE, a proposito. Se queda con el
                // piso libre MAS CERCANO a la puerta, asi que ya devuelve lo
                // mejor que hay; ponerle un limite solo agrega una forma de
                // fallar, y fallar aca significa que `PlaceBookshelves`
                // destruye el estante y el piso se queda sin archivo —o sea
                // sin los tres minijuegos— que es mucho peor que un estante
                // un poco lejos.
                if (propCells.Contains(new Vector3Int(x, y, 0))) continue;

                if (hasExitCorridor)
                {
                    Vector2Int offset = candidate - doorCell;
                    int along = (offset.x * exitCorridorFirstStep.x + offset.y * exitCorridorFirstStep.y);
                    int lateral = Mathf.Abs(offset.x * exitCorridorFirstStep.y
                        - offset.y * exitCorridorFirstStep.x);
                    if (along <= 0 && along >= -4 && lateral == 0) continue;
                }

                if (doorDistance >= fallbackDistance) continue;
                fallbackDistance = doorDistance;
                fallback = new Vector3Int(x, y, 0);
            }
        }

        if (fallbackDistance != int.MaxValue)
        {
            result = fallback;
            return true;
        }

        return false;
    }

    /// <summary>Reparte un libro de cada desafío, con identidades fijas y
    /// posiciones reproducibles para esta semilla y piso. No consume el azar
    /// global del generador: recargar el mismo mapa no cambia el resto de sus
    /// objetos por haber añadido estos libros.</summary>
    private void PlaceKnowledgeBooks()
    {
        KnowledgeBookPickup[] oldBooks = FindObjectsOfType<KnowledgeBookPickup>();
        for (int i = 0; i < oldBooks.Length; i++)
        {
            if (oldBooks[i] == null) continue;
            // Sacarlos de inmediato del mundo antes de buscar nuevos sitios.
            // Destroy se completa al final del cuadro; dejarlos activos hacía
            // que sus posiciones anteriores contaminaran la lista de bloqueos
            // durante una regeneración de la misma escena.
            oldBooks[i].gameObject.SetActive(false);
            Destroy(oldBooks[i].gameObject);
        }

        if (wallsTilemap == null || zoneCenters.Count == 0) return;

        int floor = EnergyCenterBallLibrary.CurrentFloor;
        int seed;
        unchecked
        {
            seed = ProceduralLevelSeed.Seed ^ (floor * 486187739) ^ 0x4B4E4F57;
        }
        System.Random rng = new System.Random(seed);

        List<KnowledgeBookBlocker> blockers = CollectKnowledgeBookBlockers();
        List<int> zoneOrder = KnowledgeBookZoneOrder(rng);
        List<int> usedZones = new List<int>();
        List<Vector2> placedPositions = new List<Vector2>();

        EnergyCenterBallLibrary.Ball centerBall = EnergyCenterBallLibrary.ForCurrentFloor();
        Sprite centerSprite = centerBall != null ? centerBall.Sprite : null;

        // ====================== SOLO LOS DEL PISO ======================
        //
        // Pedido: "hay que quitar los minijuegos que no corresponden al nivel
        // 1, los del nivel 1 son 3 solamente, esos 3 solo deben quedar pero
        // sin borrar los otros: pues los usaremos después en siguientes
        // niveles".
        //
        // Acá había un `+ 1`: se colocaba un libro MAS de los que el piso
        // cuenta, para que el cuarto desafío —"La cura que cae", el de los
        // botiquines— se pudiera jugar "de paso" hasta que existiera el piso
        // 2. Eso era lo que se había pedido entonces, y ya no.
        //
        // NO SE BORRO NADA. `MedkitRushMiniGame` sigue entero, su rama del
        // despacho sigue en `BookshelfChallenge.InfoFor` (índice 3), sus
        // recompensas siguen en `MiniGameRewards` y su portada sigue en
        // `AbilityBookCoverFactory`. Lo único que cambia es que este piso no
        // le pone libro, así que no hay por dónde abrirlo: el día que exista
        // el piso 2, lo que hay que escribir es qué índices le tocan a cada
        // piso, no el minijuego.
        //
        // La Torre (`AscentMiniGame`) ya estaba así desde antes: nadie llama a
        // su `Show`, solo se consulta su `Live` por si quedó una sesión vieja
        // abierta. Guardada y sin puerta, igual que ésta ahora.
        //
        // `GamesPerFloor` es la cuenta buena y la miran todos los demás —el
        // estante, el archivo, la puerta de salida, los objetivos y los tres
        // candados (`LockColors.Count`)—, así que pedirle la cuenta a él es lo
        // que deja a los cinco lugares diciendo lo mismo.
        int books = AbilityBookProgress.GamesPerFloor;

        for (int game = 0; game < books; game++)
        {
            Vector3Int cell = default(Vector3Int);
            Vector2 world = Vector2.zero;
            int selectedZone = -1;

            // Preferir una zona distinta para cada desafío; compartir una sala
            // solo es el último recurso si el espacio del piso lo exige.
            for (int pass = 0; pass < 2 && selectedZone < 0; pass++)
            {
                for (int i = 0; i < zoneOrder.Count; i++)
                {
                    int zone = zoneOrder[i];
                    if (pass == 0 && usedZones.Contains(zone)) continue;

                    if (!TryFindKnowledgeBookCell(zone, blockers, placedPositions,
                        rng, out cell, out world)) continue;

                    selectedZone = zone;
                    break;
                }
            }

            if (selectedZone < 0) continue;

            usedZones.Add(selectedZone);
            placedPositions.Add(world);

            // Se calcula también la posición reservada de un libro entregado:
            // así completar/entregar un índice no mueve las ubicaciones de los
            // otros en una recarga posterior de esta misma semilla.
            if (AbilityBookProgress.IsDelivered(floor, game)) continue;

            propCells.Add(cell);

            GameObject obj = new GameObject("LibroConocimiento_P" + floor + "_J" + game);
            obj.transform.position = new Vector3(world.x, world.y, 0f);

            KnowledgeBookPickup pickup = obj.AddComponent<KnowledgeBookPickup>();
            bool alreadyWon = AbilityBookProgress.IsDone(floor, game);
            Sprite cover = AbilityBookCoverFactory.ForGame(game, floor, centerSprite);
            pickup.Initialize(floor, game, alreadyWon, cover);
        }
    }

    /// <summary>Ordena zonas por seguridad primero y las baraja de forma
    /// estable dentro de cada grupo. Se evita inicio/salida/Grietas cuando
    /// exista otra opción, y los libros no caen en la misma sala hasta agotar
    /// ubicaciones separadas.</summary>
    private List<int> KnowledgeBookZoneOrder(System.Random rng)
    {
        List<int> result = new List<int>();
        List<int> clean = new List<int>();
        List<int> usedLoot = new List<int>();
        List<int> important = new List<int>();

        for (int i = 0; i < zoneCenters.Count; i++)
        {
            if (i == startZoneIndex) continue;

            bool importantZone = i == endZoneIndex || riftZoneIndices.Contains(i);
            if (importantZone) important.Add(i);
            else if (usedLootZones.Contains(i)) usedLoot.Add(i);
            else clean.Add(i);
        }

        Shuffle(clean, rng);
        Shuffle(usedLoot, rng);
        Shuffle(important, rng);
        result.AddRange(clean);
        result.AddRange(usedLoot);
        result.AddRange(important);

        // En mapas diminutos, la sala inicial también es un último recurso;
        // las distancias al jugador y al Centro siguen protegiendo el spawn.
        if (result.Count < AbilityBookProgress.GamesPerFloor)
        {
            List<int> startFallback = new List<int> { startZoneIndex };
            Shuffle(startFallback, rng);
            for (int i = 0; i < startFallback.Count; i++)
                if (!result.Contains(startFallback[i])) result.Add(startFallback[i]);
        }

        return result;
    }

    private bool TryFindKnowledgeBookCell(int zoneIndex,
        List<KnowledgeBookBlocker> blockers, List<Vector2> placedBooks,
        System.Random rng, out Vector3Int cell, out Vector2 world)
    {
        cell = default(Vector3Int);
        world = Vector2.zero;
        if (zoneIndex < 0 || zoneIndex >= zoneBounds.Count) return false;

        CellRect bounds = zoneBounds[zoneIndex];
        List<Vector3Int> candidates = new List<Vector3Int>();
        for (int y = bounds.MinY; y < bounds.MaxY; y++)
        {
            for (int x = bounds.MinX; x < bounds.MaxX; x++)
                candidates.Add(new Vector3Int(x, y, 0));
        }
        Shuffle(candidates, rng);

        for (int i = 0; i < candidates.Count; i++)
        {
            Vector3Int candidate = candidates[i];
            Vector2Int cell2 = new Vector2Int(candidate.x, candidate.y);
            if (!IsOpenFloorCell(cell2)) continue;
            if (propCells.Contains(candidate)) continue;
            if (objectsTilemap != null && objectsTilemap.GetTile(candidate) != null) continue;

            Vector3 center = wallsTilemap.GetCellCenterWorld(candidate);
            Vector2 point = new Vector2(center.x, center.y);

            bool blocked = false;
            for (int b = 0; b < blockers.Count; b++)
            {
                if ((point - blockers[b].Position).sqrMagnitude
                    < blockers[b].Clearance * blockers[b].Clearance)
                {
                    blocked = true;
                    break;
                }
            }
            if (blocked) continue;

            const float bookSpacing = 5f;
            for (int b = 0; b < placedBooks.Count; b++)
            {
                if ((point - placedBooks[b]).sqrMagnitude < bookSpacing * bookSpacing)
                {
                    blocked = true;
                    break;
                }
            }
            if (blocked) continue;

            cell = candidate;
            world = point;
            return true;
        }

        return false;
    }

    private List<KnowledgeBookBlocker> CollectKnowledgeBookBlockers()
    {
        List<KnowledgeBookBlocker> blockers = new List<KnowledgeBookBlocker>();
        AddKnowledgeBlocker(blockers, playerTransform, 5f);

        EnergyCenterEffects center = FindObjectOfType<EnergyCenterEffects>();
        if (center != null) AddKnowledgeBlocker(blockers, center.transform, 5f);

        foreach (SpawnPointObjective rift in existingRifts)
            if (rift != null && rift.gameObject.activeSelf)
                AddKnowledgeBlocker(blockers, rift.transform, minPropClearance);

        foreach (Chest item in FindObjectsOfType<Chest>())
            if (item != null) AddKnowledgeBlocker(blockers, item.transform, 1.2f);
        foreach (BreakableCrate item in FindObjectsOfType<BreakableCrate>())
            if (item != null) AddKnowledgeBlocker(blockers, item.transform, 1.2f);
        foreach (Bookshelf item in FindObjectsOfType<Bookshelf>())
            if (item != null) AddKnowledgeBlocker(blockers, item.transform, 1.4f);
        foreach (CoinPickup item in FindObjectsOfType<CoinPickup>())
            if (item != null) AddKnowledgeBlocker(blockers, item.transform, 0.8f);
        foreach (ArrowPickup item in FindObjectsOfType<ArrowPickup>())
            if (item != null) AddKnowledgeBlocker(blockers, item.transform, 0.8f);
        foreach (AbilityPickup item in FindObjectsOfType<AbilityPickup>())
            if (item != null) AddKnowledgeBlocker(blockers, item.transform, 0.8f);
        foreach (LockKeyPickup item in FindObjectsOfType<LockKeyPickup>())
            if (item != null) AddKnowledgeBlocker(blockers, item.transform, 0.8f);
        foreach (Candelabra item in FindObjectsOfType<Candelabra>())
            if (item != null) AddKnowledgeBlocker(blockers, item.transform, 1.2f);
        foreach (LavaPit item in FindObjectsOfType<LavaPit>())
            if (item != null) AddKnowledgeBlocker(blockers, item.transform, 1.2f);
        foreach (TrappedCat item in FindObjectsOfType<TrappedCat>())
            if (item != null) AddKnowledgeBlocker(blockers, item.transform, 1.2f);

        if (levelExitDoor != null)
            AddKnowledgeBlocker(blockers, levelExitDoor.transform, 2.5f);

        return blockers;
    }

    private static void AddKnowledgeBlocker(List<KnowledgeBookBlocker> blockers,
        Transform target, float clearance)
    {
        if (target == null) return;
        blockers.Add(new KnowledgeBookBlocker(target.position, Mathf.Max(0.1f, clearance)));
    }

    private static void Shuffle<T>(List<T> list, System.Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            T temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }

    /// <summary>Apoya una caja contra la primera pared que encuentre.
    ///
    /// Prueba las cuatro orientaciones porque a una caja le da igual: no tiene
    /// frente ni espalda, su dibujo es el mismo mire para donde mire. Lo único
    /// que se le pide a la celda es tener pared de un lado y piso del otro — o
    /// sea exactamente lo que ya sabe buscar `TryFindWallBackedCell`, que de
    /// paso respeta las celdas ya ocupadas por otros objetos.</summary>
    private bool TryPlaceCrateAgainstWall(BreakableCrate crate, int zoneIndex)
    {
        Vector2Int center = zoneCenters[zoneIndex];
        int radius = Mathf.Max(minZoneSize, maxZoneSize) + 2;

        foreach (Chest.ChestFacing facing in FacingFallbackOrder)
        {
            if (!TryFindWallBackedCell(center, radius, facing, out Vector3Int cell)) continue;

            MoveToCellBase(crate.transform, cell);
            return true;
        }

        return false;
    }

    /// <summary>Un punto dentro de una zona del mapa que todavía no tenga
    /// otro cofre/caja "al azar" encima (ver `usedLootZones`) y que no sea
    /// la zona del jugador (esa ya tiene bastante: Centro de Energía, caja
    /// "0", cofre automático) — así nunca caen dos de estos en la misma
    /// room, que es justo lo que no gustó. Si ya se usaron todas las zonas
    /// disponibles (más cofres/cajas que zonas), mejor repetir una que
    /// dejar algo sin ubicar.</summary>
    /// <summary>Elige una zona para un cofre/caja/estante "al azar" —
    /// nunca la del jugador (ya tiene bastante encima) y nunca una que ya
    /// tenga una Grieta (`riftZoneIndices`) o otro cofre/caja/estante
    /// puesto ahí (`usedLootZones`), para que no terminen superpuestos. Si
    /// ya no quedan zonas totalmente libres, afloja primero la restricción
    /// de "ya usada" (mejor repetir zona con otro objeto que con una
    /// Grieta) y como último recurso cualquier zona sirve.</summary>
    private Vector3 RandomZoneSpot()
    {
        return RandomSpotInZone(PickLootZone());
    }

    /// <summary>Solo elige la ZONA (la parte compartida entre los cofres,
    /// que necesitan buscarse un lugar contra una pared dentro de ella, y
    /// las cajas/estantes, que se conforman con un punto al azar).</summary>
    private int PickLootZone()
    {
        List<int> available = new List<int>();
        for (int i = 0; i < zoneCenters.Count; i++)
        {
            if (i == startZoneIndex || riftZoneIndices.Contains(i) || usedLootZones.Contains(i)) continue;
            available.Add(i);
        }

        if (available.Count == 0)
        {
            for (int i = 0; i < zoneCenters.Count; i++)
            {
                if (i != startZoneIndex && !riftZoneIndices.Contains(i)) available.Add(i);
            }
        }

        if (available.Count == 0)
        {
            for (int i = 0; i < zoneCenters.Count; i++) available.Add(i);
        }

        int zoneIndex = available.Count > 0 ? available[Random.Range(0, available.Count)] : startZoneIndex;
        usedLootZones.Add(zoneIndex);

        return zoneIndex;
    }

    /// <summary>Un punto con offset respecto al centro de una zona
    /// puntual (no el centro exacto — ahí ya puede haber otra cosa, como
    /// el Centro de Energía) — cae de vuelta en el centro si ese offset
    /// resultó ser pared (el centro de la zona siempre es piso caminable,
    /// ver `CarveRoom`).</summary>
    /// <summary>Punto al azar dentro de una zona, para objetos que no
    /// necesitan pared de espalda (cajas rompibles y, vía `RandomZoneSpot`,
    /// cualquier cofre/estante que ya haya agotado las zonas disponibles).
    ///
    /// Antes solo chequeaba que la celda NO fuera pared — nunca huecos. Con
    /// la revisión de huecos de esta sesión (ahora hay varios por zona, de
    /// hasta 3x3, repartidos por toda la sala en vez de pegados al centro)
    /// una caja tenía bastante chance de terminar cayendo adentro de uno.
    /// Ahora prueba varias celdas y usa `IsOpenFloorCell` (la misma que ya
    /// usan los cofres/estantes para buscar pared — ahí sí revisa huecos),
    /// así que es piso de verdad o nada. Si las 8 pruebas fallan (zona chica
    /// y muy agujereada), cae al centro, que `CarveRoom` garantiza que
    /// siempre es piso caminable.</summary>
    private Vector3 RandomSpotInZone(int zoneIndex)
    {
        Vector2Int center = zoneCenters[zoneIndex];

        for (int attempt = 0; attempt < 8; attempt++)
        {
            Vector2Int offset = new Vector2Int(Random.Range(-3, 4), Random.Range(-3, 4));
            if (offset == Vector2Int.zero) offset = Vector2Int.right;

            Vector2Int cell = center + offset;
            if (!IsOpenFloorCell(cell)) continue;

            Vector3Int cell3 = new Vector3Int(cell.x, cell.y, 0);
            if (propCells.Contains(cell3)) continue;

            // Una caja también ocupa su celda: si no se anotara, el estante
            // que se coloca después podría elegir esa misma.
            propCells.Add(cell3);

            return wallsTilemap.GetCellCenterWorld(cell3);
        }

        // ============ EL ULTIMO RECURSO NO PUEDE SER A CIEGAS ============
        //
        // Aca se devolvia el centro de la zona TAL CUAL: sin mirar si era
        // piso abierto y sin mirar `propCells`. Con las ocho tiradas
        // fallidas —una zona apretada, o ya llena de props— la caja
        // aterrizaba encima de lo que hubiera ahi.
        //
        // Y lo que suele haber ahi es el Centro de Energia: se coloca ANTES
        // que las cajas (ver el orden en `Generate`) y `FindFreeCenterSpot`
        // lo deja justo en esa clase de sitio despejado.
        //
        // EL DEFECTO REPORTADO SALIA DE AHI: "la caja spawneara en la misma
        // cuadricula del piso que el centro de energia y quedo atorado (...)
        // le pego dagazos y solo rota en si mismo". La caja se anota como
        // obstaculo (`RefreshObstacleCell`), asi que la celda del Centro
        // deja de ser caminable, el YoYo no encuentra camino y el dagazo no
        // tiene a donde lanzarlo.
        //
        // Ahora se busca en anillos desde el centro de la zona —el mismo
        // recorrido que `FindFreeCenterSpot`— y se devuelve la primera celda
        // libre de verdad, anotandola como ocupada.
        for (int radius = 1; radius <= 8; radius++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    // Solo el borde del anillo: el interior ya se recorrio.
                    if (Mathf.Abs(dx) != radius && Mathf.Abs(dy) != radius) continue;

                    Vector2Int candidate = new Vector2Int(center.x + dx, center.y + dy);
                    if (!IsOpenFloorCell(candidate)) continue;

                    Vector3Int candidate3 = new Vector3Int(candidate.x, candidate.y, 0);
                    if (propCells.Contains(candidate3)) continue;

                    propCells.Add(candidate3);

                    return wallsTilemap.GetCellCenterWorld(candidate3);
                }
            }
        }

        // Ni una celda libre en diecisiete por diecisiete: la zona esta
        // tapada de verdad. Se devuelve el centro como antes, que es lo
        // unico que queda, pero ya no es el camino normal sino el imposible.
        return wallsTilemap.GetCellCenterWorld(new Vector3Int(center.x, center.y, 0));
    }

    /// <summary>Busca, en anillos cada vez más grandes alrededor de
    /// "center" (mismo criterio que `GridPathfinder.FindNearestWalkable`),
    /// una celda donde algo que mira hacia "facing" quede apoyado contra una
    /// pared: la celda en sí libre, pared justo en su ESPALDA, y piso libre
    /// justo en su FRENTE para poder acercarse a abrirlo.</summary>
    private bool TryFindWallBackedCell(Vector2Int center, int maxRadius, Chest.ChestFacing facing, out Vector3Int result)
    {
        if (IsFreeWallBackedFloor(center, facing))
        {
            result = new Vector3Int(center.x, center.y, 0);
            return true;
        }

        for (int radius = 1; radius <= maxRadius; radius++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != radius) continue;

                    Vector2Int candidate = center + new Vector2Int(dx, dy);
                    if (IsFreeWallBackedFloor(candidate, facing))
                    {
                        result = new Vector3Int(candidate.x, candidate.y, 0);
                        return true;
                    }
                }
            }
        }

        result = new Vector3Int(center.x, center.y, 0);
        return false;
    }

    /// <summary>Como `IsWallBackedFloor` pero además exige que la celda esté
    /// LIBRE. Va aparte y no metido adentro de la otra porque el repaso final
    /// (`VerifyChestBacking`) necesita preguntar por la celda donde el cofre YA
    /// está parado: ahí la ocupación la puso el propio cofre, y mirarla haría
    /// que se descalificara a sí mismo.</summary>
    [Tooltip("Distancia minima, en celdas, entre dos cofres. Dos cofres pegados contra la misma pared se ven como un error de generacion aunque cada uno este bien puesto — y ademas desperdician la sorpresa: el jugador abre los dos de una sin moverse.")]
    [SerializeField] private int minChestSpacing = 3;

    private bool IsFreeWallBackedFloor(Vector2Int cell, Chest.ChestFacing facing)
    {
        if (propCells.Contains(new Vector3Int(cell.x, cell.y, 0))) return false;
        if (IsTooCloseToAnotherChest(cell)) return false;

        return IsWallBackedFloor(cell, facing);
    }

    /// <summary>Si ya hay un cofre demasiado cerca.
    ///
    /// EL BUG QUE ARREGLA: salian dos cofres pegados uno encima del otro contra
    /// la misma pared. Cada uno estaba BIEN puesto por separado —piso libre,
    /// pared detras, celda no ocupada— y por eso ninguna de las comprobaciones
    /// que ya existian los rechazaba: `propCells` solo impide compartir LA MISMA
    /// celda, y dos celdas vecinas son dos celdas distintas.
    ///
    /// Lo que faltaba era una regla sobre la relacion entre cofres, no sobre
    /// cada cofre. Se mide en distancia de Chebyshev (el mayor de los dos ejes)
    /// porque lo que molesta es que se toquen EN PANTALLA, y en diagonal se
    /// tocan igual que en linea recta.</summary>
    private bool IsTooCloseToAnotherChest(Vector2Int cell)
    {
        if (minChestSpacing <= 0) return false;

        foreach (Vector3Int taken in chestCells.Values)
        {
            int distance = Mathf.Max(Mathf.Abs(taken.x - cell.x), Mathf.Abs(taken.y - cell.y));
            if (distance < minChestSpacing) return true;
        }

        return false;
    }

    private bool IsWallBackedFloor(Vector2Int cell, Chest.ChestFacing facing)
    {
        Vector2Int back = BackOffset(facing);

        if (!IsOpenFloorCell(cell)) return false;
        if (!IsOpenFloorCell(cell - back)) return false; // el frente, libre para acercarse

        // La espalda tiene que ser PARED de verdad. Un hueco atrás no sirve:
        // visualmente es un pozo, no un muro donde apoyarse.
        Vector3Int backCell = new Vector3Int(cell.x + back.x, cell.y + back.y, 0);
        if (wallsTilemap.GetTile(backCell) == null) return false;

        // Y para los cofres de COSTADO, esa pared tiene que medir al menos dos
        // bloques de alto.
        //
        // El motivo es que el cofre no mide una celda: su sprite es de 16x24
        // píxeles, o sea UNA CELDA Y MEDIA, y `MoveToCellBase` lo apoya por la
        // base — así que el cuerpo le sobresale media celda hacia arriba. Con
        // una pared de un solo bloque detrás, esa mitad de arriba queda contra
        // el aire y el cofre se ve despegado del muro, que es exactamente el
        // defecto reportado.
        //
        // No aplica a los cofres que miran hacia ARRIBA o hacia ABAJO: ahí la
        // espalda está arriba o abajo del cofre, no a un costado, así que el
        // alto del muro no cambia nada.
        bool sideways = facing == Chest.ChestFacing.Left || facing == Chest.ChestFacing.Right;
        if (!sideways) return true;

        return wallsTilemap.GetTile(new Vector3Int(backCell.x, backCell.y + 1, 0)) != null;
    }

    /// <summary>Celda de piso realmente libre: ni pared, ni hueco, ni fuera
    /// del mapa. Los huecos importan — un cofre parado en un pozo (o con el
    /// frente dando a uno, sin poder acercarse) no sirve.</summary>
    private bool IsOpenFloorCell(Vector2Int cell)
    {
        if (cell.x < 0 || cell.x >= boundaryWidth || cell.y < 0 || cell.y >= boundaryHeight) return false;

        Vector3Int c = new Vector3Int(cell.x, cell.y, 0);
        if (wallsTilemap.GetTile(c) != null) return false;
        if (holesTilemap != null && holesTilemap.GetTile(c) != null) return false;

        return true;
    }
}
