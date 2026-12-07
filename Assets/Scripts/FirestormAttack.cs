using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// La Tormenta de Fuego: el segundo ataque de las Grietas (ver
/// `RiftAttackController`).
///
/// Estructuralmente es la hermana de la Tormenta de Nieve —nubes enojadas que
/// suben al borde de la vista y bombardean— y reusa la misma nube
/// (`AngryCloud` vía `IStormCloudOwner`), solo que teñida de brasa. Lo que
/// cambia es el PROPÓSITO, y por eso cambian todos los números:
///
/// - La NIEVE llena la pantalla porque su ataque es el control: cuanta más
///   superficie cubra, más patina el jugador. Nunca hace daño.
/// - El FUEGO cubre MUCHO menos a propósito: sí hace daño, y a todo, así que
///   si llenara la vista dejaría de ser esquivable y pasaría a ser un
///   impuesto por estar cerca de la Grieta. La nieve se sufre, el fuego se
///   rodea.
///
/// Por eso acá hay menos nubes, tiran más espaciado, el tope de llamas vivas
/// es una fracción del de nieve, y cada llama dura segundos en vez de
/// minutos.
/// </summary>
public class FirestormAttack : MonoBehaviour, IRiftAttack, IStormCloudOwner
{
    public const int FireballSortingOrder = 18;

    /// <summary>El fuego va por ENCIMA del piso y de la nieve pero por debajo
    /// de lo que camina — es una capa sobre el suelo, igual que la nieve, pero
    /// tiene que verse si cae sobre nieve todavía sin derretir.
    ///
    /// Sale de `GroundDepth` y ya no de un 2 escrito acá: era el único de los
    /// tres fuegos que empataba con el botín.</summary>
    public const int FlameSortingOrder = GroundDepth.FlameOrder;

    private static readonly Color EmberTint = new Color(1f, 0.72f, 0.55f);

    [Header("Nubes de brasas")]
    [SerializeField] private Vector2Int cloudCount = new Vector2Int(2, 4);
    [SerializeField] private Vector2 cloudSpawnInterval = new Vector2(0.5f, 1.4f);

    [Header("Bolas de fuego")]
    [Tooltip("Mucho más espaciado que la nieve: el fuego tiene que dejar huecos por donde pasar.")]
    [SerializeField] private Vector2 throwInterval = new Vector2(0.45f, 1.1f);
    [Tooltip("Tope de llamas vivas a la vez. Es un número de DISEÑO, no de rendimiento: si sube demasiado, el ataque deja de ser esquivable.")]
    [SerializeField] private int maxFlames = 45;

    [Header("Andanada coordinada — ocasional, ver `TryCoordinatedVolley`")]
    [Tooltip("Cada cuánto se replantea hacer una andanada. OCASIONAL: entre dos y una vez por tormenta, no un patrón que se espera.")]
    [SerializeField] private Vector2 volleyInterval = new Vector2(3.5f, 6.5f);
    [Tooltip("Y con qué probabilidad sale cuando le toca. Entre esto y el intervalo, una tormenta típica trae una andanada, a veces dos, a veces ninguna.")]
    [SerializeField] [Range(0f, 1f)] private float volleyChance = 0.55f;
    [Tooltip("El radio del anillo, en celdas. Chico a propósito: tiene que leerse como UN patrón de un vistazo, y tiene que caber en un pasillo.")]
    [SerializeField] private Vector2Int volleyRadius = new Vector2Int(2, 3);
    [Tooltip("Cuánto tarda en caer el anillo entero. Rápido, pero no instantáneo: es el tiempo que el jugador tiene para leerlo y salir.")]
    [SerializeField] private float volleySpread = 0.5f;

    [Header("Duración")]
    [SerializeField] private Vector2 stormDurationRange = new Vector2(9f, 14f);
    [Tooltip("Cuánto arde cada llama en el piso antes de apagarse.")]
    [SerializeField] private Vector2 flameLifeRange = new Vector2(4.5f, 8f);

    [Header("Daño de las llamas")]
    [Tooltip("Cada cuánto quema a lo que esté encima. Por TICS y no por cuadro: cruzar corriendo cuesta un tic, quedarse parado cuesta todos.")]
    [SerializeField] private float tickInterval = 0.55f;
    [SerializeField] private float damageRadius = 0.5f;
    [SerializeField] private int minDamage = 2;
    [SerializeField] private int maxDamage = 4;

    public bool IsRunning { get; private set; }

    private readonly List<AngryCloud> clouds = new List<AngryCloud>();

    private Tilemap wallsTilemap;
    private Tilemap objectsTilemap;
    private Tilemap holesTilemap;

    private readonly HashSet<Vector2Int> burningCells = new HashSet<Vector2Int>();

    private int cloudsLeftToSpawn;
    private float cloudSpawnTimer;
    private float bombardmentRemaining;
    private float tension01;
    private float rangeMultiplier = 1f;

    public static FirestormAttack Launch(Vector3 riftPosition, float tension = 0f)
    {
        GameObject obj = new GameObject("TormentaDeFuego");
        obj.transform.position = riftPosition;

        FirestormAttack storm = obj.AddComponent<FirestormAttack>();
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

        cloudsLeftToSpawn = Random.Range(cloudCount.x, cloudCount.y + 1);
        bombardmentRemaining = Random.Range(stormDurationRange.x, stormDurationRange.y);

        // La primera no sale de entrada: primero el jugador tiene que ver la
        // tormenta normal, para que la andanada se lea como que las nubes se
        // pusieron de acuerdo y no como "asi es el ataque".
        volleyTimer = Random.Range(volleyInterval.x, volleyInterval.y)
            * Mathf.Lerp(1f, 0.72f, tension01);

        IsRunning = true;
    }

    private static Tilemap FindTilemap(string objectName)
    {
        GameObject obj = GameObject.Find(objectName);
        return obj != null ? obj.GetComponent<Tilemap>() : null;
    }

    public float NextThrowDelay()
    {
        return Random.Range(throwInterval.x, throwInterval.y)
            * Mathf.Lerp(1f, 0.68f, tension01);
    }

    public bool CanSpawnMore()
    {
        return transform.childCount < maxFlames;
    }

    public void ThrowFrom(Vector2 origin, float landingY)
    {
        Fireball.Create(origin, landingY, this);
    }

    /// <summary>Tira una bola a una celda PUNTUAL, no a una altura al azar.
    ///
    /// Es la unica pieza nueva del recorrido del fuego, y es de dos lineas:
    /// la bola cae en vertical (ver `Fireball`), asi que para que aterrice en
    /// una celda alcanza con soltarla justo encima. Todo lo demas —la caida,
    /// las chispas, la validacion al tocar el piso, el parche— es el mismo
    /// camino que ya recorre cada bola del ataque suelto.</summary>
    private void ThrowAtCell(Vector3 cellCenter, float fromY)
    {
        Fireball.Create(new Vector2(cellCenter.x, fromY), cellCenter.y, this);
    }

    /// <summary>Prende una llama en la celda donde cayó la bola. Se descartan
    /// paredes, objetos y pozos por el mismo motivo que la nieve — y además
    /// una celda que YA está ardiendo, para no apilar dos llamas en el mismo
    /// cuadro: se verían como una sola pero harían el doble de daño, que es
    /// exactamente el tipo de castigo invisible que no queremos.</summary>
    /// <summary>Si en esa celda se puede prender fuego.
    ///
    /// SALIO DE ADENTRO DE `PlaceFireAt` PARA PODER PREGUNTARLE ANTES. La
    /// variante coordinada tiene que elegir un hueco valido y armar un anillo
    /// alrededor, o sea que necesita hacer esta misma pregunta sobre celdas
    /// donde todavia no hay nada — y la unica forma de que el anillo no pueda
    /// caer en una pared es que use EXACTAMENTE el mismo juez que usa el fuego
    /// al aterrizar, no una copia parecida.
    ///
    /// Las condiciones no cambiaron ni una: pared, objeto, pozo, roca
    /// (`DynamicObstacles`, que no son tiles) y celda ya ardiendo.</summary>
    public bool IsValidFireCell(Vector3Int cell)
    {
        if (wallsTilemap == null) return false;

        if (HasTile(wallsTilemap, cell)) return false;
        if (HasTile(objectsTilemap, cell)) return false;
        if (HasTile(holesTilemap, cell)) return false;

        if (DynamicObstacles.IsBlocked(new Vector2Int(cell.x, cell.y))) return false;

        return !burningCells.Contains(new Vector2Int(cell.x, cell.y));
    }

    public void PlaceFireAt(Vector2 point)
    {
        if (!CanSpawnMore() || wallsTilemap == null) return;

        Vector3Int cell = wallsTilemap.WorldToCell(point);

        if (!IsValidFireCell(cell)) return;
        // (La roca no es un tile y tambien bloquea — ver `IsValidFireCell`.)

        Vector2Int key = new Vector2Int(cell.x, cell.y);

        Vector3 center = wallsTilemap.GetCellCenterWorld(cell);
        float life = Random.Range(flameLifeRange.x, flameLifeRange.y);

        FirePatch patch = FirePatch.Create(center, life, tickInterval, damageRadius, minDamage, maxDamage, FlameSortingOrder);
        patch.transform.SetParent(transform, true);

        burningCells.Add(key);

        FlameCellTracker tracker = patch.gameObject.AddComponent<FlameCellTracker>();
        tracker.Setup(this, key);
    }

    /// <summary>La llama avisa cuándo se apagó para liberar su celda (ver
    /// `FlameCellTracker`).</summary>
    public void ReleaseCell(Vector2Int cell)
    {
        burningCells.Remove(cell);
    }

    private static bool HasTile(Tilemap map, Vector3Int cell)
    {
        return map != null && map.GetTile(cell) != null;
    }

    private void Update()
    {
        if (!IsRunning) return;

        if (bombardmentRemaining > 0f)
        {
            bombardmentRemaining -= Time.deltaTime;

            TickVolley();

            if (cloudsLeftToSpawn > 0)
            {
                cloudSpawnTimer -= Time.deltaTime;
                if (cloudSpawnTimer <= 0f)
                {
                    cloudSpawnTimer = Random.Range(cloudSpawnInterval.x, cloudSpawnInterval.y)
                        * Mathf.Lerp(1f, 0.72f, tension01);
                    cloudsLeftToSpawn--;
                    SpawnCloud();
                }
            }
        }
        else
        {
            RetireClouds();
        }

        // El ataque no terminó cuando se fueron las nubes: termina cuando se
        // apagó la última llama y el piso volvió a ser piso.
        if (bombardmentRemaining <= 0f && clouds.Count == 0 && transform.childCount == 0)
        {
            IsRunning = false;
            Destroy(gameObject);
        }
    }

    /// <summary>Cada tanto, las nubes se ponen de acuerdo.
    ///
    /// NO REEMPLAZA NADA. La lluvia al azar sigue corriendo exactamente igual
    /// mientras esto pasa: las nubes no dejan de tirar lo suyo, esto es una
    /// tanda EXTRA que se suma. Por eso es un reloj aparte y no un modo.
    ///
    /// Y SALE POCO. Se replantea cada 3.5-6.5 segundos y aun entonces solo el
    /// 55% de las veces, sobre tormentas que duran 9-14: una tormenta tipica
    /// trae una andanada, a veces dos, a veces ninguna. Si saliera siempre
    /// dejaria de ser una sorpresa y pasaria a ser la forma del ataque.</summary>
    private void TickVolley()
    {
        volleyTimer -= Time.deltaTime;
        if (volleyTimer > 0f) return;

        volleyTimer = Random.Range(volleyInterval.x, volleyInterval.y)
            * Mathf.Lerp(1f, 0.72f, tension01);

        if (Random.value > volleyChance) return;

        TryCoordinatedVolley();
    }

    /// <summary>Busca un hueco valido y arma el anillo de fuego alrededor.
    ///
    /// ====================== POR QUE ALREDEDOR Y NO ENCIMA ======================
    ///
    /// El centro queda LIBRE, y no es un detalle de dibujo: es lo que vuelve
    /// al patron esquivable y, de paso, lo que lo hace reconocible. Un circulo
    /// macizo de fuego es una mancha mas grande; un anillo con el ojo vacio se
    /// lee de un vistazo —hay un adentro y un afuera— y le da al jugador dos
    /// respuestas posibles en vez de una: salir corriendo, o meterse al medio
    /// y aguantar ahi. Que exista esa segunda opcion es lo que lo convierte en
    /// una decision.
    ///
    /// ====================== EL CENTRO ES AL AZAR ======================
    ///
    /// Se sortean celdas de la vista hasta encontrar una valida; NO se apunta
    /// al jugador. Apuntandole, el anillo le nace encima y no hay reaccion
    /// posible — seria un castigo, no un ataque. Cayendo en cualquier lado,
    /// el jugador a veces lo tiene lejos, a veces lo tiene que esquivar y a
    /// veces se encuentra adentro, que son tres situaciones distintas.
    ///
    /// ====================== NINGUNA CELDA INVALIDA ======================
    ///
    /// Dos filtros, y los dos son el mismo juez. Acá se descarta cada celda
    /// del anillo con `IsValidFireCell` antes de tirarle nada, asi que no se
    /// gastan bolas contra una pared; y al aterrizar, `PlaceFireAt` vuelve a
    /// preguntar lo mismo, que es lo que cubre el caso de que algo haya
    /// cambiado en el medio segundo que tarda en caer.</summary>
    private void TryCoordinatedVolley()
    {
        if (wallsTilemap == null || clouds.Count == 0) return;

        Camera view = Camera.main;
        if (view == null) return;

        Vector3Int center;
        if (!TryPickVolleyCenter(view, out center)) return;

        int baseRadius = Random.Range(volleyRadius.x, volleyRadius.y + 1);
        int radius = Mathf.Clamp(Mathf.CeilToInt(baseRadius
            * Mathf.Lerp(1f, rangeMultiplier, tension01)), 1, 6);

        // De donde caen: la altura de las nubes. Asi la andanada se ve venir
        // desde arriba igual que todo el resto del fuego.
        float fromY = clouds[0] != null ? clouds[0].transform.position.y : view.transform.position.y + view.orthographicSize;

        StartCoroutine(DropRing(center, radius, fromY));
    }

    /// <summary>Sortea celdas de la vista hasta dar con una donde se pueda
    /// prender fuego. Si en todos los intentos no encuentra ninguna —una sala
    /// llena de paredes, o el piso ya ardiendo— no hay andanada: es preferible
    /// saltearla a forzar una posicion.</summary>
    private bool TryPickVolleyCenter(Camera view, out Vector3Int cell)
    {
        float halfHeight = view.orthographicSize;
        float halfWidth = halfHeight * view.aspect;

        Vector3 camPos = view.transform.position;

        for (int attempt = 0; attempt < VolleyCenterAttempts; attempt++)
        {
            // Con margen contra el borde: un anillo que nace medio afuera de
            // la pantalla no se puede leer, y lo que no se lee no se esquiva.
            Vector2 point = new Vector2(
                camPos.x + Random.Range(-halfWidth + VolleyEdgeMargin, halfWidth - VolleyEdgeMargin),
                camPos.y + Random.Range(-halfHeight + VolleyEdgeMargin, halfHeight - VolleyEdgeMargin));

            Vector3Int candidate = wallsTilemap.WorldToCell(point);

            if (!IsValidFireCell(candidate)) continue;

            cell = candidate;
            return true;
        }

        cell = default(Vector3Int);
        return false;
    }

    /// <summary>Suelta el anillo, celda por celda y dando la vuelta.
    ///
    /// SE DIBUJA EN ORDEN Y NO DE GOLPE. Todas las bolas a la vez serian un
    /// destello que se entiende recien cuando ya quemo; dando la vuelta, el
    /// anillo se cierra delante del jugador y se ve venir. Medio segundo
    /// repartido entre todas las celdas: rapido, pero con tiempo de leerlo y
    /// salir — que es la diferencia entre un ataque y una emboscada.</summary>
    private System.Collections.IEnumerator DropRing(Vector3Int center, int radius, float fromY)
    {
        List<Vector3Int> ring = new List<Vector3Int>();

        for (int dx = -radius; dx <= radius; dx++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                // Solo el borde: el centro queda libre a proposito.
                if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != radius) continue;

                Vector3Int cell = new Vector3Int(center.x + dx, center.y + dy, 0);

                // Las que no sirven se descartan ACA, antes de gastarles una
                // bola. El anillo contra una pared sale mordido, que es lo
                // correcto: la pared ya es la pared.
                if (!IsValidFireCell(cell)) continue;

                ring.Add(cell);
            }
        }

        if (ring.Count == 0) yield break;

        // En orden alrededor del centro, para que se vea cerrarse.
        ring.Sort((a, b) => AngleAround(center, a).CompareTo(AngleAround(center, b)));

        float gap = volleySpread / ring.Count;

        for (int i = 0; i < ring.Count; i++)
        {
            ThrowAtCell(wallsTilemap.GetCellCenterWorld(ring[i]), fromY);
            yield return new WaitForSeconds(gap);
        }
    }

    private static float AngleAround(Vector3Int center, Vector3Int cell)
    {
        return Mathf.Atan2(cell.y - center.y, cell.x - center.x);
    }

    /// <summary>Cuantas celdas se prueban antes de darse por vencido buscando
    /// un centro. Generoso: la mayoria de las salas son casi todo piso, asi
    /// que una sola suele alcanzar, y el costo de probar es una consulta al
    /// tilemap.</summary>
    private const int VolleyCenterAttempts = 24;

    /// <summary>Margen contra el borde de la pantalla al elegir el centro, en
    /// unidades.</summary>
    private const float VolleyEdgeMargin = 3.5f;

    private float volleyTimer;

    private void SpawnCloud()
    {
        Vector2 origin = (Vector2)transform.position + new Vector2(
            Random.Range(-1.2f, 1.2f) * rangeMultiplier,
            Random.Range(0f, 0.8f) * rangeMultiplier);

        clouds.Add(AngryCloud.Create(origin, this, SnowstormAttack.CloudSortingOrder, EmberTint));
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

    private void OnDestroy()
    {
        RetireClouds();
        IsRunning = false;
    }
}

/// <summary>
/// Le avisa a la tormenta que esta llama se apagó, para que su celda vuelva a
/// estar disponible. Es un componente aparte y no lógica dentro de `FirePatch`
/// porque el parche no tiene por qué saber que existe una tormenta: lo mismo
/// podría encenderlo otra cosa el día de mañana.
/// </summary>
public class FlameCellTracker : MonoBehaviour
{
    private FirestormAttack storm;
    private Vector2Int cell;

    public void Setup(FirestormAttack owner, Vector2Int occupiedCell)
    {
        storm = owner;
        cell = occupiedCell;
    }

    private void OnDestroy()
    {
        if (storm != null) storm.ReleaseCell(cell);
    }
}

/// <summary>
/// Una bola de fuego cayendo. Igual que la bola de nieve: baja hasta la
/// altura que le tocó y ahí prende una llama en esa celda.
/// </summary>
public class Fireball : MonoBehaviour
{
    private float landingY;
    private float fallSpeed;
    private float spin;
    private FirestormAttack storm;

    public static Fireball Create(Vector2 origin, float landingY, FirestormAttack storm)
    {
        GameObject obj = new GameObject("BolaDeFuego");
        obj.transform.position = new Vector3(origin.x, origin.y, 0f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = StormSpriteFactory.Fireball;
        renderer.sortingOrder = FirestormAttack.FireballSortingOrder;

        Fireball ball = obj.AddComponent<Fireball>();
        ball.landingY = landingY;
        ball.storm = storm;

        return ball;
    }

    private void Awake()
    {
        fallSpeed = Random.Range(8f, 14f);
        spin = Random.Range(-160f, 160f);
    }

    private void Update()
    {
        Vector3 position = transform.position;
        position.y -= fallSpeed * Time.deltaTime;
        transform.position = position;
        transform.Rotate(0f, 0f, spin * Time.deltaTime);

        if (Random.value < 0.4f)
        {
            ArrowFx.Burst(position, 1, new Color(1f, 0.55f, 0.1f), 0.08f, 0.2f, 0.05f);
        }

        if (position.y > landingY) return;

        if (storm != null) storm.PlaceFireAt(new Vector2(position.x, landingY));
        Destroy(gameObject);
    }
}
