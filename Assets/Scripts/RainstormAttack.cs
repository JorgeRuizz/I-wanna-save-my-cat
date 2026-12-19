using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// La Tormenta de Lluvia y Hielo: el quinto ataque de las Grietas (ver
/// `RiftAttackController`) y el ÚNICO en dos tiempos.
///
/// Los otros cuatro son un golpe: caen, ensucian el piso y se van. Este es una
/// SITUACIÓN QUE CAMBIA MIENTRAS PASA, y eso es lo que lo hace distinto:
///
/// - **Primer tiempo, la lluvia.** Moja un área mucho más grande que cualquier
///   otro ataque y, sobre todo, molesta la vista (ver `RainOverlay`). No hace
///   daño. El piso mojado tampoco hace nada todavía: es el AVISO.
/// - **Segundo tiempo, el frío.** Cuando para de llover, parte de esa agua se
///   convierte en hielo resbaladizo, reusando el mismo `SnowField` que ya
///   maneja la nieve.
///
/// POR QUÉ LA COMBINACIÓN VALE MÁS QUE LAS DOS PARTES. El ataque castiga
/// QUEDARSE QUIETO: mientras llueve, moverse es incómodo porque no ves bien, así
/// que el instinto es esperar a que pase — y esperar es exactamente lo que te
/// deja parado sobre el hielo cuando llega. Es el primer ataque del juego que te
/// hace tomar una decisión DURANTE en vez de reaccionar después.
///
/// EL NÚMERO QUE DECIDE SI ES BRUTAL O DECORATIVO es `freezeFraction`, y el plan
/// (10.1) ya avisaba del riesgo: el área de lluvia se pidió grande, y hielo del
/// mismo tamaño dejaría el piso injugable un rato largo. Por eso **solo una
/// parte del agua se congela**, sorteada celda por celda: el resultado son
/// placas sueltas con huecos de piso seco entre medio, que es un campo que se
/// puede cruzar con cuidado en vez de una pista de patinaje. El resto del agua
/// simplemente se seca.
///
/// NO MOJA NI PAREDES NI POZOS, mismo criterio que la nieve: agua encima de un
/// muro no tiene sentido, y tapar un pozo escondería el peligro — la gracia es
/// resbalar HACIA el pozo viéndolo venir.
/// </summary>
public class RainstormAttack : MonoBehaviour, IRiftAttack
{
    [Header("Primer tiempo — la lluvia")]
    [Tooltip("Cuánto llueve. Largo a propósito: la incomodidad de no ver bien tiene que durar lo suficiente como para que esperar a que pase se sienta una opción tentadora.")]
    [SerializeField] private Vector2 rainSecondsRange = new Vector2(7f, 11f);
    [Tooltip("Radio del área mojada, en celdas, alrededor del jugador. 13 cubre la vista entera y bastante más: el ataque se pidió MUCHO más grande que los otros.")]
    [SerializeField] private int wetRadiusCells = 13;
    [Tooltip("Tope duro de celdas mojadas a la vez. Un radio de 13 son más de 500 celdas candidatas, y dibujarlas todas sería medio millar de sprites por un charco.")]
    [SerializeField] private int maxWetCells = 240;
    [Tooltip("Cuántas celdas se mojan por tanda, y cada cuánto. Progresivo a propósito: el piso se va mojando mientras llueve en vez de aparecer mojado de golpe.")]
    [SerializeField] private int wetCellsPerBatch = 6;
    [SerializeField] private float wetBatchInterval = 0.12f;

    [Header("Segundo tiempo — el hielo")]
    [Tooltip("QUÉ FRACCIÓN del agua se congela. Ver el comentario de la clase: es el número que decide si el ataque es brutal o decorativo. Con 0.55 quedan placas sueltas con piso seco entre medio.")]
    [SerializeField] [Range(0f, 1f)] private float freezeFraction = 0.55f;
    [Tooltip("Cuánto aguanta el hielo entero antes de empezar a derretirse. MÁS CORTO que una tormenta de nieve a propósito: el área es muchísimo más grande, así que la misma duración volvería el piso impracticable.")]
    [SerializeField] private Vector2 iceSecondsRange = new Vector2(9f, 15f);
    [SerializeField] private float iceJitter = 3.5f;
    [SerializeField] private Vector2 meltStepRange = new Vector2(1.1f, 2.4f);
    [Tooltip("El hielo usa el mismo dibujo que la nieve, teñido de celeste. Reusar el sprite es deliberado: lo que importa del hielo es que RESBALA, y eso el jugador ya lo aprendió con la nieve — un dibujo nuevo le enseñaría de cero algo que ya sabe.")]
    [SerializeField] private Color iceTint = new Color(0.62f, 0.86f, 1f, 0.95f);

    [Header("Agua")]
    [SerializeField] private Color waterTint = new Color(0.35f, 0.52f, 0.78f, 0.55f);
    [Tooltip("Cuánto tarda en secarse el agua que NO se congeló.")]
    [SerializeField] private Vector2 dryingSecondsRange = new Vector2(1.5f, 4f);

    /// <summary>La misma capa que la nieve (ver `SnowstormAttack`): por encima
    /// del piso y por debajo de todo lo que camina.</summary>
    /// <summary>Mismo número que la nieve, y por el mismo motivo: ver
    /// `SnowstormAttack.PatchSortingOrder`.</summary>
    private const int PatchSortingOrder = GroundDepth.FloorOverlayOrder;

    public bool IsRunning { get; private set; }

    private enum Stage { Raining, Freezing, Melting }

    private Stage stage;

    private Tilemap wallsTilemap;
    private Tilemap objectsTilemap;
    private Tilemap holesTilemap;
    private Transform player;

    private RainOverlay overlay;

    private float rainRemaining;
    private float batchTimer;
    private float tension01;
    private float rangeMultiplier = 1f;
    private float effectiveWetBatchInterval;

    /// <summary>Las celdas mojadas, por centro de celda, para no mojar dos veces
    /// la misma y para saber cuáles congelar después.</summary>
    private readonly Dictionary<Vector3Int, WaterPatch> wet = new Dictionary<Vector3Int, WaterPatch>();

    public static RainstormAttack Launch(Vector3 riftPosition, float tension = 0f)
    {
        GameObject obj = new GameObject("TormentaDeLluvia");
        obj.transform.position = riftPosition;

        RainstormAttack storm = obj.AddComponent<RainstormAttack>();
        storm.tension01 = Mathf.Clamp01(tension);
        storm.rangeMultiplier = RiftAttackController.RangeMultiplierAt(riftPosition);
        storm.effectiveWetBatchInterval = storm.wetBatchInterval
            * Mathf.Lerp(1f, 0.7f, storm.tension01);
        storm.Begin();

        return storm;
    }

    private void Begin()
    {
        wallsTilemap = FindTilemap("Tilemap");
        objectsTilemap = FindTilemap("Objects");
        holesTilemap = FindTilemap("Tilemap - Holes");

        // El hielo se registra en `SnowField`, así que la grilla de referencia
        // tiene que estar puesta aunque nunca haya nevado en esta partida.
        SnowField.SetReferenceGrid(wallsTilemap);

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        rainRemaining = Random.Range(rainSecondsRange.x, rainSecondsRange.y);
        stage = Stage.Raining;
        IsRunning = true;

        overlay = RainOverlay.Ensure();
        if (overlay != null) overlay.StartRain(this);
    }

    private static Tilemap FindTilemap(string objectName)
    {
        GameObject obj = GameObject.Find(objectName);
        return obj != null ? obj.GetComponent<Tilemap>() : null;
    }

    private void Update()
    {
        switch (stage)
        {
            case Stage.Raining:
                UpdateRaining();
                break;

            case Stage.Freezing:
                // Un cuadro de transición y nada más: congelar es instantáneo,
                // pero se hace fuera de `UpdateRaining` para que el cambio de
                // etapa quede explícito y no escondido en un `if`.
                Freeze();
                stage = Stage.Melting;
                break;

            case Stage.Melting:
                UpdateMelting();
                break;
        }
    }

    private void UpdateRaining()
    {
        rainRemaining -= Time.deltaTime;

        batchTimer -= Time.deltaTime;
        if (batchTimer <= 0f)
        {
            batchTimer = effectiveWetBatchInterval;
            WetSomeCells();
        }

        if (rainRemaining <= 0f)
        {
            if (overlay != null) overlay.StopRain(this);
            stage = Stage.Freezing;
        }
    }

    /// <summary>Moja unas pocas celdas al azar dentro del radio.
    ///
    /// Al azar y no en anillos ordenados: lo que se busca es que el charco se
    /// vea crecer disparejo, como lluvia de verdad, y no como una mancha que se
    /// expande desde un punto.</summary>
    private void WetSomeCells()
    {
        if (wallsTilemap == null || player == null) return;
        if (wet.Count >= maxWetCells) return;

        Vector3Int center = wallsTilemap.WorldToCell(player.position);

        for (int i = 0; i < wetCellsPerBatch; i++)
        {
            if (wet.Count >= maxWetCells) return;

            // Raíz cuadrada del azar para que el reparto sea parejo por ÁREA.
            // Sin eso, el centro del círculo recibe muchísimas más celdas que el
            // borde y el charco se ve como un blanco de tiro.
            float angle = Random.value * Mathf.PI * 2f;
            float effectiveRadius = wetRadiusCells * Mathf.Lerp(1f, rangeMultiplier, tension01);
            float distance = effectiveRadius * Mathf.Sqrt(Random.value);

            Vector3Int cell = new Vector3Int(
                center.x + Mathf.RoundToInt(Mathf.Cos(angle) * distance),
                center.y + Mathf.RoundToInt(Mathf.Sin(angle) * distance),
                center.z);

            TryWetCell(cell);
        }
    }

    private void TryWetCell(Vector3Int cell)
    {
        if (wet.ContainsKey(cell)) return;

        // Ni paredes, ni objetos, ni pozos. Ver el comentario de la clase.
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

        Vector3 worldCenter = wallsTilemap.GetCellCenterWorld(cell);

        // Si ya hay nieve de otra tormenta en esa celda, no se le encima agua:
        // dos parches en la misma celda se pelearían por el factor de resbalón
        // de `SnowField`, que guarda uno solo por celda.
        if (SnowField.HasSnow(worldCenter)) return;

        wet[cell] = WaterPatch.Create(worldCenter, waterTint, PatchSortingOrder, transform);
    }

    private static bool HasTile(Tilemap map, Vector3Int cell)
    {
        return map != null && map.GetTile(cell) != null;
    }

    /// <summary>El segundo tiempo: parte del agua se vuelve hielo y el resto se
    /// seca.</summary>
    private void Freeze()
    {
        float iceSeconds = Random.Range(iceSecondsRange.x, iceSecondsRange.y);

        foreach (KeyValuePair<Vector3Int, WaterPatch> entry in wet)
        {
            WaterPatch water = entry.Value;
            if (water == null) continue;

            Vector3 worldCenter = water.transform.position;

            if (Random.value > freezeFraction)
            {
                // No se congela: se seca y se va.
                water.StartDrying(Random.Range(dryingSecondsRange.x, dryingSecondsRange.y));
                continue;
            }

            Destroy(water.gameObject);

            // El mismo parche que la nieve, teñido. El resbalón entero sale de
            // ahí: `SnowPatch` se registra solo en `SnowField` y se derrite en
            // tres estados, así que el hielo hereda gratis todo eso.
            float solidSeconds = Mathf.Max(2f, iceSeconds + Random.Range(-iceJitter, iceJitter));
            float meltStep = Random.Range(meltStepRange.x, meltStepRange.y);

            SnowPatch ice = SnowPatch.Create(worldCenter, solidSeconds, meltStep, PatchSortingOrder);
            ice.transform.SetParent(transform, true);

            SpriteRenderer renderer = ice.GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.color = iceTint;
        }

        wet.Clear();
    }

    /// <summary>La tormenta sigue "corriendo" hasta que no queda ni agua ni
    /// hielo. Es el contrato de `IRiftAttack`: el siguiente ataque de la Grieta
    /// tiene que arrancar con el piso limpio.
    ///
    /// Se cuenta por hijos y no con un contador propio porque tanto `WaterPatch`
    /// como `SnowPatch` se destruyen SOLOS cuando se les acaba el tiempo; un
    /// contador habría que decrementarlo desde adentro de los dos, y uno que se
    /// olvide deja a la Grieta sin volver a atacar en toda la partida.</summary>
    private void UpdateMelting()
    {
        if (transform.childCount > 0) return;

        IsRunning = false;
        Destroy(gameObject, 0.5f);
    }

    private void OnDestroy()
    {
        if (overlay != null) overlay.StopRain(this);
    }
}

/// <summary>Qué celdas tienen agua encima ahora mismo.
///
/// ====================== POR QUE HACIA FALTA UN REGISTRO ======================
///
/// El hielo de la tormenta ya se anotaba en `SnowField` (ver
/// `RainstormAttack`), así que preguntar por nieve también respondía por
/// hielo. El AGUA no se anotaba en ningún lado: existía solo como un sprite
/// suelto, y no había forma de preguntar "¿hay un charco acá?" sin barrer la
/// escena entera cuadro a cuadro.
///
/// Es el mismo patrón que `SnowField` y vive al lado de su dueño por el
/// mismo motivo que aquel vive al lado de `SnowPatch`: quien crea el charco
/// es quien sabe cuándo deja de existir.
///
/// NO SE MEZCLA CON `SnowField` aunque sería más corto: ese registro
/// significa "esto resbala", y `RainstormAttack` lo consulta justamente para
/// no poner hielo donde ya hay. Un charco anotado ahí haría que la tormenta
/// se saltee celdas mojadas que todavía puede congelar.</summary>
public static class WaterField
{
    private static readonly HashSet<Vector2Int> cells = new HashSet<Vector2Int>();

    private static Vector2Int CellOf(Vector2 world)
    {
        return new Vector2Int(Mathf.RoundToInt(world.x), Mathf.RoundToInt(world.y));
    }

    public static bool HasWater(Vector2 world)
    {
        return cells.Contains(CellOf(world));
    }

    public static void Register(Vector2 world)
    {
        cells.Add(CellOf(world));
    }

    public static void Unregister(Vector2 world)
    {
        cells.Remove(CellOf(world));
    }

    public static void ClearAll()
    {
        cells.Clear();
    }
}

/// <summary>
/// Una celda mojada. No hace NADA mecánicamente, y eso es a propósito: el agua
/// es el aviso de lo que viene, no el castigo (ver `RainstormAttack`). Si el
/// agua también resbalara, el segundo tiempo del ataque dejaría de ser una
/// sorpresa y pasaría a ser "más de lo mismo".
///
/// Reusa el dibujo del último estado de la nieve —el charco semi-líquido de
/// `StormSpriteFactory`— teñido de azul. Ya es un charco: dibujar otro sería
/// dibujar dos veces lo mismo.
/// </summary>
public class WaterPatch : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private Color baseColor;

    private float dryingRemaining;
    private float dryingDuration;

    private Vector2 registeredCell;

    /// <summary>Se borra del registro al secarse o al limpiarse el nivel. Sin
    /// esto, una celda quedaria "mojada" para siempre y el libro de ahi no se
    /// volveria a abrir nunca.</summary>
    private void OnDestroy()
    {
        WaterField.Unregister(registeredCell);
    }

    public static WaterPatch Create(Vector3 cellCenter, Color tint, int sortingOrder, Transform parent)
    {
        GameObject obj = new GameObject("Agua");
        obj.transform.position = new Vector3(cellCenter.x, cellCenter.y, 0f);
        obj.transform.SetParent(parent, true);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();

        // El estado 2 es el charco. Si algún día la nieve tuviera menos
        // estados, esto se cae con un índice fuera de rango en vez de en
        // silencio, que es lo correcto.
        Sprite[] states = StormSpriteFactory.PatchStates;
        renderer.sprite = states[states.Length - 1];
        renderer.color = tint;
        renderer.sortingOrder = sortingOrder;

        WaterPatch patch = obj.AddComponent<WaterPatch>();
        patch.registeredCell = cellCenter;
        WaterField.Register(cellCenter);
        patch.spriteRenderer = renderer;
        patch.baseColor = tint;

        return patch;
    }

    /// <summary>El agua que no se congeló: se desvanece y se destruye sola.</summary>
    public void StartDrying(float seconds)
    {
        dryingDuration = Mathf.Max(0.2f, seconds);
        dryingRemaining = dryingDuration;
    }

    private void Update()
    {
        if (dryingRemaining <= 0f) return;

        dryingRemaining -= Time.deltaTime;

        Color color = baseColor;
        color.a = baseColor.a * Mathf.Clamp01(dryingRemaining / dryingDuration);
        spriteRenderer.color = color;

        if (dryingRemaining <= 0f) Destroy(gameObject);
    }
}
