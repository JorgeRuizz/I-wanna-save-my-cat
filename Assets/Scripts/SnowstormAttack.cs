using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// La Tormenta de Nieve: el primer ataque propio de las Grietas (ver
/// `RiftAttackController`).
///
/// La Grieta invoca nubes enojadas DE A UNA, en fila pero con desorden, que
/// suben al borde de arriba de la vista y desde ahí bombardean con bolas de
/// nieve. Cada bola se posa a una altura al azar de la pantalla, así el campo
/// se llena parejo de arriba a abajo (ver `AngryCloud.ThrowSnowball`), una
/// bola por recuadro.
///
/// El objetivo del ataque no es el daño: es ENSUCIAR EL PISO. Sobre nieve el
/// jugador patina y le cuesta frenar o doblar (ver
/// `PlayerController.FixedUpdate`), y eso lo empuja lejos de la Grieta, lo
/// puede tirar a un pozo, y vuelve la pelea contra el jefe mucho más
/// incómoda. Es un ataque de control, no de pegada.
///
/// EL NÚMERO PRIMARIO — la decisión de diseño que da todo el carácter al
/// ataque. Al arrancar, la tormenta sortea UNA sola duración
/// (`MeltSeconds`), y todas las bolas que caigan durante ESA tormenta se
/// derriten alrededor de ese número, ±`MeltJitter` segundos. Por eso el campo
/// entero se derrite más o menos junto pero nunca parejo: si cada parche
/// sorteara su vida desde cero, la nieve se iría como una cortina uniforme y
/// se vería artificial; si todas duraran exactamente lo mismo, desaparecería
/// de golpe como si alguien apagara un interruptor.
/// </summary>
public class SnowstormAttack : MonoBehaviour, IRiftAttack, IStormCloudOwner
{
    /// <summary>Las nubes van en el cielo, por encima de la Grieta. Ver
    /// `GroundDepth.SkyOrder`: estaban en 20, debajo de los 50 de la Grieta, y
    /// por eso a veces se las veia pasar por detras.</summary>
    public const int CloudSortingOrder = GroundDepth.SkyOrder;
    public const int SnowballSortingOrder = 18;

    /// <summary>La nieve del piso va POR DEBAJO de todo lo que camina (los
    /// enemigos están en 4) pero por encima del tile del piso: es una capa
    /// sobre el suelo, no un objeto del mundo.</summary>
    /// <summary>La nieve, el hielo y el agua son PISO: van por debajo de todo
    /// lo que se para encima.
    ///
    /// ESTABAN EN 3 Y ESE ERA EL PARPADEO. En el 3 también dibujan las sombras
    /// (la del cuerpo, la de un proyectil de lava, la del Centro), las patas de
    /// la Araña, las burbujas de los pozos y las llamas. Dos cosas en el MISMO
    /// orden las desempata la cámara por su Y (ver
    /// `CameraFollow.ApplyTopDownDepthSorting`), así que el resultado dependía
    /// de quién estuviera un píxel más abajo — y como una de las dos se mueve,
    /// el desempate se daba vuelta solo al cruzar la línea del parche. Eso es
    /// literalmente el parpadeo: una sombra que entra y sale de abajo de la
    /// nieve mientras el cuerpo camina.
    ///
    /// EN 1 NO EMPATA CON NADA QUE IMPORTE. Queda por encima del dibujo del
    /// piso (-10) y de las paredes y huecos (0), y por debajo del botín (2),
    /// de todas las sombras (3) y de los cuerpos (4). El único que comparte el
    /// 1 es el tilemap "Objects", y ése son OBSTÁCULOS: ocupan celdas que no se
    /// pueden pisar, así que un parche de nieve no cae nunca encima de uno. Un
    /// empate que no puede ocurrir no es un empate.
    ///
    /// Y los dos parches comparten el número a propósito: nieve y hielo son la
    /// misma clase de cosa, y verlos uno encima del otro no significaría nada.
    /// </summary>
    public const int PatchSortingOrder = GroundDepth.FloorOverlayOrder;

    [Header("Nubes")]
    [SerializeField] private Vector2Int cloudCount = new Vector2Int(4, 7);
    [Tooltip("Cada cuánto aparece la siguiente nube. Salen de a una, en fila, pero con este desorden para que no se vea como un desfile.")]
    [SerializeField] private Vector2 cloudSpawnInterval = new Vector2(0.35f, 1.1f);

    [Header("Bolas de nieve")]
    [SerializeField] private Vector2 throwInterval = new Vector2(0.1f, 0.3f);
    [Tooltip("Tope de parches de nieve vivos a la vez. Es un freno de rendimiento, no de diseño: con la vista llena ya se cumplió el objetivo del ataque.")]
    [SerializeField] private int maxSnowPatches = 320;

    [Header("Duración")]
    [Tooltip("Cuánto bombardean las nubes antes de irse. El ataque NO termina acá: sigue hasta que se derrita la última nieve.")]
    [SerializeField] private Vector2 stormDurationRange = new Vector2(11f, 17f);

    [Header("Derretimiento (el número primario — ver el comentario de la clase)")]
    [SerializeField] private Vector2 meltSecondsRange = new Vector2(35f, 75f);
    [Tooltip("Cuántos segundos de más o de menos puede durar cada bola respecto al número que sorteó la tormenta.")]
    [SerializeField] private float meltJitter = 10f;
    [Tooltip("Cuánto dura cada uno de los dos pasos del derretimiento (derritiéndose y semi-líquida).")]
    [SerializeField] private Vector2 meltStepRange = new Vector2(1.6f, 3.4f);

    [Header("Enemigos sobre la nieve")]
    [Tooltip("Los goblins también se frenan sobre la nieve. 1 = sin efecto.")]
    [SerializeField] [Range(0.2f, 1f)] private float goblinSnowSlowFactor = 0.55f;
    [SerializeField] private float goblinScanInterval = 0.25f;

    /// <summary>El número primario de ESTA tormenta: cuánto dura la nieve
    /// antes de empezar a derretirse.</summary>
    public float MeltSeconds { get; private set; }

    /// <summary>True mientras siga pasando algo — nubes bombardeando o nieve
    /// todavía sin derretir. Lo mira `RiftAttackController` para no encimar
    /// un ataque con el siguiente.</summary>
    public bool IsRunning { get; private set; }

    private readonly List<AngryCloud> clouds = new List<AngryCloud>();
    private readonly HashSet<GoblinAI> slowedGoblins = new HashSet<GoblinAI>();

    private Tilemap wallsTilemap;
    private Tilemap objectsTilemap;
    private Tilemap holesTilemap;

    private int cloudsLeftToSpawn;
    private float cloudSpawnTimer;
    private float bombardmentRemaining;
    private int livePatches;
    private float goblinScanTimer;
    private float tension01;
    private float rangeMultiplier = 1f;

    /// <summary>Arranca una tormenta nueva sobre la vista del jugador. La
    /// posición de la Grieta solo decide de dónde salen las nubes; una vez
    /// arriba se enganchan a la cámara.</summary>
    public static SnowstormAttack Launch(Vector3 riftPosition, float tension = 0f)
    {
        GameObject obj = new GameObject("TormentaDeNieve");
        obj.transform.position = riftPosition;

        SnowstormAttack storm = obj.AddComponent<SnowstormAttack>();
        storm.tension01 = Mathf.Clamp01(tension);
        storm.rangeMultiplier = RiftAttackController.RangeMultiplierAt(riftPosition);
        storm.Begin();

        return storm;
    }

    private void Begin()
    {
        wallsTilemap = FindTilemap("Tilemap");
        objectsTilemap = FindTilemap("Objects");
        holesTilemap = FindTilemap("Tilemap - Holes");

        SnowField.SetReferenceGrid(wallsTilemap);

        MeltSeconds = Random.Range(meltSecondsRange.x, meltSecondsRange.y);

        float cloudScale = Mathf.Lerp(1f, rangeMultiplier, tension01);
        cloudsLeftToSpawn = Mathf.Clamp(Mathf.CeilToInt(
            Random.Range(cloudCount.x, cloudCount.y + 1) * cloudScale), 1, 12);
        cloudSpawnTimer = 0f;
        bombardmentRemaining = Random.Range(stormDurationRange.x, stormDurationRange.y);

        IsRunning = true;
    }

    private static Tilemap FindTilemap(string objectName)
    {
        GameObject obj = GameObject.Find(objectName);
        return obj != null ? obj.GetComponent<Tilemap>() : null;
    }

    /// <summary>Cuánto espera una nube entre bola y bola. Lo decide la
    /// tormenta y no cada nube, así subir o bajar la intensidad del ataque es
    /// un solo número.</summary>
    public float NextThrowDelay()
    {
        float cadence = Mathf.Lerp(1f, 0.68f, tension01);
        return Random.Range(throwInterval.x, throwInterval.y) * cadence;
    }

    public bool CanSpawnMore()
    {
        return livePatches < maxSnowPatches;
    }

    /// <summary>Qué suelta esta tormenta (ver `IStormCloudOwner`): bolas de
    /// nieve.</summary>
    public void ThrowFrom(Vector2 origin, float landingY)
    {
        Snowball.Create(origin, landingY, this);
    }

    /// <summary>Posa una bola en la celda donde cayó, si esa celda sirve.
    /// Se descartan paredes y objetos (nieve encima de un muro no tiene
    /// sentido) y TAMBIÉN los pozos: tapar un pozo con nieve lo escondería, y
    /// que el jugador caiga por un agujero que no podía ver no es
    /// dificultad, es una trampa injusta — la gracia es que RESBALE hacia el
    /// pozo viéndolo venir.</summary>
    public void PlaceSnowAt(Vector2 point)
    {
        if (!CanSpawnMore() || wallsTilemap == null) return;

        Vector3Int cell = wallsTilemap.WorldToCell(point);

        if (HasTile(wallsTilemap, cell)) return;
        if (HasTile(objectsTilemap, cell)) return;
        if (HasTile(holesTilemap, cell)) return;
        // Y LA ROCA, QUE NO ES UN TILE. Las rocas del piso (ver
        // `ProceduralLevelGenerator.SpawnDecor`) son sprites con collider, no
        // casillas del Tilemap: preguntar por los tilemaps las deja pasar y el
        // parche terminaba DEBAJO de la roca — dibujado en la capa del piso,
        // asomando por los bordes irregulares del dibujo.
        //
        // Quien sí las conoce es `DynamicObstacles`, donde cada roca se anota
        // al nacer para que los enemigos no caminen contra ella. Se reusa esa
        // misma lista: una celda bloqueada para el pathfinding es exactamente
        // una celda donde no se puede pisar, que es la condición que hacía
        // falta.
        if (DynamicObstacles.IsBlocked(new Vector2Int(cell.x, cell.y))) return;

        Vector3 center = wallsTilemap.GetCellCenterWorld(cell);
        if (!SnowField.IsFree(center)) return;

        float solidSeconds = Mathf.Max(2f, MeltSeconds + Random.Range(-meltJitter, meltJitter));
        float meltStep = Random.Range(meltStepRange.x, meltStepRange.y);

        SnowPatch patch = SnowPatch.Create(center, solidSeconds, meltStep, PatchSortingOrder);
        patch.transform.SetParent(transform, true);

        livePatches++;
    }

    private static bool HasTile(Tilemap map, Vector3Int cell)
    {
        return map != null && map.GetTile(cell) != null;
    }

    private void Update()
    {
        if (!IsRunning) return;

        UpdateBombardment();
        UpdateGoblinsOnSnow();

        // La tormenta sigue "corriendo" mientras quede nieve: el ataque no
        // terminó cuando se fueron las nubes, terminó cuando el piso volvió a
        // ser piso.
        livePatches = transform.childCount;

        if (bombardmentRemaining <= 0f && clouds.Count == 0 && livePatches == 0)
        {
            Finish();
        }
    }

    private void UpdateBombardment()
    {
        if (bombardmentRemaining <= 0f)
        {
            RetireClouds();
            return;
        }

        bombardmentRemaining -= Time.deltaTime;

        if (cloudsLeftToSpawn <= 0) return;

        cloudSpawnTimer -= Time.deltaTime;
        if (cloudSpawnTimer > 0f) return;

        cloudSpawnTimer = Random.Range(cloudSpawnInterval.x, cloudSpawnInterval.y)
            * Mathf.Lerp(1f, 0.72f, tension01);
        cloudsLeftToSpawn--;

        SpawnCloud();
    }

    /// <summary>Las nubes nacen en la Grieta y suben desde ahí: tiene que
    /// leerse que el portal las escupió, no que aparecieron solas en el
    /// cielo.</summary>
    private void SpawnCloud()
    {
        Vector2 origin = (Vector2)transform.position + new Vector2(
            Random.Range(-1.2f, 1.2f) * rangeMultiplier,
            Random.Range(0f, 0.8f) * rangeMultiplier);

        AngryCloud cloud = AngryCloud.Create(origin, this, CloudSortingOrder, Color.white);
        clouds.Add(cloud);
    }

    private void RetireClouds()
    {
        for (int i = clouds.Count - 1; i >= 0; i--)
        {
            // No se destruyen: se vuelven al portal encogiendo (ver
            // `AngryCloud.Retreat`). Se las saca de la lista igual, para que el
            // ataque pueda darse por terminado mientras ellas viajan.
            if (clouds[i] != null) clouds[i].Retreat(transform.position);
            clouds.RemoveAt(i);
        }
    }

    /// <summary>Los goblins parados sobre nieve también se frenan. Se escanea
    /// cada tanto y no todos los cuadros porque el efecto no necesita
    /// precisión de milisegundo y recorrer todos los enemigos 60 veces por
    /// segundo durante una tormenta larga no vale la pena.
    ///
    /// Registra una fuente propia en `GoblinAI`: si hay varias ralentizaciones
    /// simultáneas prevalece la más fuerte, y al salir de la nieve solo se
    /// elimina este registro.</summary>
    private void UpdateGoblinsOnSnow()
    {
        goblinScanTimer -= Time.deltaTime;
        if (goblinScanTimer > 0f) return;

        goblinScanTimer = goblinScanInterval;

        slowedGoblins.RemoveWhere(goblin => goblin == null);

        GoblinAI[] goblins = FindObjectsOfType<GoblinAI>();
        HashSet<GoblinAI> stillOnSnow = new HashSet<GoblinAI>();

        foreach (GoblinAI goblin in goblins)
        {
            if (goblin == null) continue;

            if (SnowField.GetSlip(goblin.transform.position) > 0f)
            {
                goblin.SetSlowFactor(this, goblinSnowSlowFactor);
                stillOnSnow.Add(goblin);
            }
        }

        foreach (GoblinAI goblin in slowedGoblins)
        {
            if (goblin != null && !stillOnSnow.Contains(goblin)) goblin.ClearSlowFactor(this);
        }

        slowedGoblins.Clear();
        foreach (GoblinAI goblin in stillOnSnow) slowedGoblins.Add(goblin);
    }

    private void Finish()
    {
        IsRunning = false;
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        RetireClouds();

        foreach (GoblinAI goblin in slowedGoblins)
        {
            if (goblin != null) goblin.ClearSlowFactor(this);
        }

        IsRunning = false;
    }
}
