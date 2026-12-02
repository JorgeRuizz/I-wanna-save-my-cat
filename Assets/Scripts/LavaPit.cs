using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Los tres tilemaps del mapa, cacheados para que la lava y sus proyectiles
/// puedan preguntar por el terreno sin que cada uno se los busque por su
/// cuenta (una bola de fuego consulta el terreno en CADA cuadro de su vuelo,
/// y son muchas bolas).
///
/// Se resuelve solo y se revalida solo: si se recarga la escena, los tilemaps
/// viejos quedan destruidos y la comparación contra null de Unity lo detecta,
/// así que la siguiente llamada los vuelve a buscar. Por eso no hace falta que
/// nadie se acuerde de reinicializarlo.
/// </summary>
public static class LavaTerrain
{
    private static Tilemap walls;
    private static Tilemap objects;
    private static Tilemap holes;


    public static Tilemap Walls { get { Ensure(); return walls; } }

    private static void Ensure()
    {
        if (walls != null) return;

        walls = Find("Tilemap");
        objects = Find("Objects");
        holes = Find("Tilemap - Holes");
    }

    private static Tilemap Find(string objectName)
    {
        GameObject obj = GameObject.Find(objectName);
        return obj != null ? obj.GetComponent<Tilemap>() : null;
    }

    /// <summary>True si ahí hay pared u objeto sólido. Los POZOS no cuentan:
    /// una bola de fuego pasa por encima de un pozo sin problema — rebota
    /// contra los muros, no contra los agujeros.</summary>
    public static bool IsBlocked(Vector2 world)
    {
        Ensure();
        if (walls == null) return false;

        Vector3Int cell = walls.WorldToCell(world);

        if (walls.GetTile(cell) != null) return true;
        if (objects != null && objects.GetTile(cell) != null) return true;

        return false;
    }

    /// <summary>True si la celda contiene un hueco normal o lava. Sirve a
    /// pickups móviles que deben desaparecer al caer al vacío, sin tratar
    /// una pared como si fuera un pozo.</summary>
    public static bool IsHole(Vector2 world)
    {
        Ensure();
        if (walls == null) return false;
        Vector3Int cell = walls.WorldToCell(world);
        return (holes != null && holes.GetTile(cell) != null)
            || LavaPit.IsLava(cell);
    }

    /// <summary>True si ahí se puede posar algo: piso de verdad, sin pared,
    /// sin objeto y sin pozo. Lo usan los meteoritos para elegir dónde caer
    /// (un meteorito cayendo adentro de un pozo no se vería) y las bolas de
    /// fuego para saber si el aterrizaje cuenta o si se las tragó un
    /// agujero.</summary>
    public static bool IsLandable(Vector2 world)
    {
        Ensure();
        if (walls == null) return true;

        Vector3Int cell = walls.WorldToCell(world);

        if (walls.GetTile(cell) != null) return false;
        if (objects != null && objects.GetTile(cell) != null) return false;
        if (holes != null && holes.GetTile(cell) != null) return false;

        // Y TIENE QUE ESTAR DENTRO DEL MAPA. Sin esto, cualquier celda de más
        // allá del borde contestaba que sí: ahí no hay pared ni hueco ni nada,
        // así que las tres preguntas de arriba pasaban y el vacío quedaba
        // declarado "apoyable".
        //
        // SE MIDE CONTRA LOS LIMITES DEL TILEMAP DE PAREDES y no contra el
        // dibujo del piso, aunque "¿hay piso?" suene más directo. El motivo es
        // que el piso es decorativo: si una escena no lo pinta —el techo del
        // tutorial, una prueba— preguntar por él daría "no se puede apoyar en
        // ningún lado" y se romperían también los meteoritos y las bolas de
        // fuego, que usan esta misma pregunta.
        //
        // Los límites de las paredes no tienen ese problema: el mapa está
        // rodeado de pared, así que su rectángulo ES el área jugable. Y los
        // recovecos sin piso de adentro ya los descarta el primer chequeo,
        // porque lo que no se excavó quedó como pared.
        return walls.cellBounds.Contains(cell);
    }

    public static Vector3 CellCenter(Vector3Int cell)
    {
        Ensure();
        return walls != null ? walls.GetCellCenterWorld(cell) : new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);
    }

    /// <summary>De posicion del mundo a celda. La contraparte de `CellCenter`,
    /// para quien necesita redondear una posicion al centro de su celda —
    /// `CellCenter(ToCell(pos))`. `IsBlocked` e `IsLandable` ya hacian esta
    /// misma conversion adentro; esto solo la expone.</summary>
    public static Vector3Int ToCell(Vector2 world)
    {
        Ensure();
        return walls != null
            ? walls.WorldToCell(world)
            : new Vector3Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y), 0);
    }
}

/// <summary>
/// Un pozo con LAVA en el fondo, en vez del vacío negro de siempre. Lo arma
/// `ProceduralLevelGenerator.CarveHole` cuando a un hueco le toca ser de lava
/// (ver `lavaHoleChance`).
///
/// Para caminar es exactamente el mismo obstáculo que un pozo normal — el
/// collider es el del tile, acá no se toca nada de eso. Lo que cambia es que
/// deja de ser un adorno que se esquiva y pasa a ser algo de lo que hay que
/// CUIDARSE aunque se esté lejos.
///
/// LA INTENSIDAD es el número del que cuelga todo lo demás, y se sortea una
/// vez por pozo. De ella salen cada cuánto escupe, hasta dónde llega, qué tan
/// rápido y brillante se ve la lava, y si además tiene erupciones. Es un solo
/// número y no cinco sueltos a propósito: así dos pozos nunca se sienten
/// iguales, pero cada pozo se siente COHERENTE consigo mismo — uno que escupe
/// seguido también llega lejos y también se ve más encendido, y el jugador
/// puede aprender a leer de lejos cuál conviene rodear.
///
/// TRES CAPAS, cada una muy simple, porque el movimiento tiene que salir de
/// combinarlas y no de que cada una sea complicada (ver `LavaSpriteFactory`,
/// que explica por qué la lava es deliberadamente pobre en detalle):
///
/// 1. La roca: un fondo rojo oscuro plano con manchitas. Cada celda elige una
///    variante al azar y SE QUEDA con ella — no se anima. Es roca; una roca
///    que hierve entera se ve como estática de televisor.
/// 2. Las brasas: tres o cuatro píxeles incandescentes por celda, que sí
///    cambian de cuadro. Cada celda lleva SU PROPIO ritmo y su propio desfase,
///    y ese desorden entre celdas es todo el "está hirviendo" — una sola capa
///    de píxeles sueltos, pero sin dos celdas nunca sincronizadas.
/// 3. Burbujas sueltas que aparecen, crecen y revientan en una celda al azar.
///
/// SE APAGA FUERA DE CÁMARA. Un mapa puede tener varios pozos de lava y no
/// tiene ningún sentido animar, ni mucho menos bombardear, uno que está a
/// treinta celdas de distancia: sería trabajo invisible y encima podría matar
/// goblins que el jugador nunca vio.
/// </summary>
public class LavaPit : MonoBehaviour
{
    private const int SurfaceSortingOrder = 1;
    private const int GlowSortingOrder = 2;
    private const int BubbleSortingOrder = 3;

    /// <summary>Margen, en unidades, que se le suma a la vista de la cámara
    /// para decidir si el pozo trabaja. Generoso a propósito: una bola de
    /// fuego tarda casi un segundo en volar, así que el pozo tiene que
    /// despertarse ANTES de entrar en cuadro para que el jugador la vea venir
    /// en vez de verla aparecer de la nada.</summary>
    private const float ActiveMargin = 7f;

    /// <summary>De qué intensidad para arriba el pozo tiene erupciones. Por
    /// debajo solo escupe bolas de fuego: la erupción es el premio de haberle
    /// tocado un pozo bravo, y si la tuvieran todos dejaría de serlo.</summary>
    private const float EruptionIntensityThreshold = 0.55f;

    private class LavaCell
    {
        public SpriteRenderer Glow;

        /// <summary>Reloj propio de las brasas de ESTA celda. Que cada una
        /// tenga el suyo es lo único que desordena el pozo: con un reloj
        /// compartido, todas las celdas cambiarían de cuadro en el mismo
        /// instante y el pozo entero parpadearía como una sola lámpara.</summary>
        public float FrameTime;
        public float Timer;
        public int Frame;

        public Vector3 Center;
    }

    private readonly List<LavaCell> cells = new List<LavaCell>();

    /// <summary>Todos los pozos vivos. Hace falta porque el generador puede
    /// volver a correr sobre la misma escena (cambiar de nivel, la tecla R) y
    /// los pozos son GameObjects sueltos: limpiar el tilemap de huecos no se
    /// los lleva. Mismo problema y misma solución que `SnowField.ClearAll`.</summary>
    private static readonly List<LavaPit> livePits = new List<LavaPit>();

    /// <summary>Todas las celdas que hoy tienen lava en el fondo, de todos los
    /// pozos juntos. Existe para que cualquiera pueda preguntar "¿esta celda
    /// es de lava?" sin tener que recorrer los pozos ni saber qué es un pozo —
    /// lo necesita la caída en huecos (ver `HoleFall`), que tiene que decidir
    /// si lo que hay abajo es vacío negro o lava, y son dos caídas muy
    /// distintas.
    ///
    /// Solo las celdas INTERIORES: la ceja de ladrillo de arriba no es lava,
    /// es la pared del fondo. Esa diferencia es justamente la que deja
    /// distinguir "está parado en el borde" de "está sobre la lava".</summary>
    private static readonly HashSet<Vector3Int> lavaCells = new HashSet<Vector3Int>();

    private readonly List<Vector3Int> ownCells = new List<Vector3Int>();

    /// <summary>True si esa celda del mapa tiene lava en el fondo.</summary>
    public static bool IsLava(Vector3Int cell)
    {
        return lavaCells.Contains(cell);
    }

    /// <summary>Cuántos pozos de lava hay en este nivel. 0 significa que este
    /// mapa no da para una Araña de Lava.</summary>
    public static int PitCount
    {
        get { return livePits.Count; }
    }

    /// <summary>Una celda de lava al azar, de un pozo al azar. Es el refugio
    /// de la Araña de Lava (ver `SpiderAI.SetHomeHole`).
    ///
    /// UNA CELDA DE VERDAD Y NO EL PROMEDIO DEL POZO. Lo primero que escribí
    /// fue el centro geométrico, que suena mejor y es peor: el promedio de un
    /// pozo con forma de L puede caer FUERA de la lava, y en uno grande queda
    /// lejos de cualquier borde. Y lo que la Araña hace con este punto es
    /// caminar hasta quedar al lado (su buscador de caminos no pisa huecos, ver
    /// `SpiderAI.ObstacleTilemaps`), así que un destino que no es una celda
    /// real es un destino al que nunca termina de llegar.
    ///
    /// Con una celda concreta, el refugio de lava es exactamente la misma clase
    /// de cosa que el agujero con escalera de la Araña normal — y entonces le
    /// sirve el mismo código de llegada, sin un caso especial.</summary>
    public static bool TryPickRandomLavaCell(out Vector2 cellCenter)
    {
        cellCenter = Vector2.zero;

        if (livePits.Count == 0) return false;

        LavaPit pit = livePits[Random.Range(0, livePits.Count)];
        if (pit == null || pit.ownCells.Count == 0) return false;

        cellCenter = LavaTerrain.CellCenter(pit.ownCells[Random.Range(0, pit.ownCells.Count)]);
        return true;
    }

    private float intensity;
    private bool curseDriven;

    private Vector2 glowFrameTimeRange;

    private float fireballTimer;
    private float bubbleTimer;
    private float eruptionTimer;

    private float maxRange;
    private Camera cam;

    /// <summary>Arma un pozo de lava sobre las celdas INTERIORES de un hueco
    /// (las que estaban en negro; la ceja de ladrillo de arriba se deja como
    /// está, porque es la pared del fondo vista desde arriba y no el fondo
    /// mismo).</summary>
    public static LavaPit Create(List<Vector3Int> interiorCells, bool curseDriven = false)
    {
        if (interiorCells == null || interiorCells.Count == 0) return null;

        GameObject obj = new GameObject("PozoDeLava");

        LavaPit pit = obj.AddComponent<LavaPit>();
        pit.Build(interiorCells, curseDriven);

        return pit;
    }

    /// <summary>Se lleva todos los pozos de lava que hayan quedado de una
    /// generación anterior. La llama el generador antes de tallar los huecos
    /// nuevos.</summary>
    public static void ClearAll()
    {
        for (int i = livePits.Count - 1; i >= 0; i--)
        {
            if (livePits[i] != null) Destroy(livePits[i].gameObject);
        }

        livePits.Clear();
        lavaCells.Clear();
    }

    private void Build(List<Vector3Int> interiorCells, bool curseDriven)
    {
        livePits.Add(this);

        this.curseDriven = curseDriven;
        intensity = curseDriven ? Random.Range(0.88f, 1f) : Random.value;

        // Un pozo manso escupe cada tres segundos y llega a dos celdas y
        // media; uno bravo escupe tres veces por segundo y alcanza siete.
        maxRange = Mathf.Lerp(2.5f, 7f, intensity);

        // La lava más intensa HIERVE más rápido. Es la pista visual que deja
        // leer de lejos qué tan peligroso es el pozo, antes de que escupa nada.
        float slowest = Mathf.Lerp(0.42f, 0.2f, intensity);
        glowFrameTimeRange = new Vector2(slowest * 0.55f, slowest);

        fireballTimer = NextFireballDelay();
        eruptionTimer = NextEruptionDelay();
        bubbleTimer = Random.Range(0.3f, 1.4f);

        int minX = int.MaxValue;
        int minY = int.MaxValue;
        foreach (Vector3Int cell in interiorCells)
        {
            if (cell.x < minX) minX = cell.x;
            if (cell.y < minY) minY = cell.y;
        }

        // El pozo se planta en su propia esquina. Importa para dos cosas: los
        // hijos quedan en posiciones locales chicas, y `IsNearCamera` tiene un
        // punto concreto contra el que medir si vale la pena animarlo.
        transform.position = LavaTerrain.CellCenter(new Vector3Int(minX, minY, 0));

        foreach (Vector3Int cell in interiorCells)
        {
            ownCells.Add(cell);
            lavaCells.Add(cell);

            BuildCell(cell);
        }
    }

    private void BuildCell(Vector3Int cell)
    {
        Vector3 center = LavaTerrain.CellCenter(cell);

        GameObject obj = new GameObject("Celda");
        obj.transform.SetParent(transform, false);
        obj.transform.position = center;

        LavaCell lavaCell = new LavaCell
        {
            FrameTime = Random.Range(glowFrameTimeRange.x, glowFrameTimeRange.y),
            Frame = Random.Range(0, LavaSpriteFactory.GlowFrames),
            Center = center
        };

        lavaCell.Timer = Random.Range(0f, lavaCell.FrameTime);

        SpriteRenderer surface = CreateLayer(obj.transform, "Roca", SurfaceSortingOrder);

        // El fondo se elige una vez y no se toca más. La variante sale de un
        // sorteo y no de la posición de la celda: con la posición, dos pozos
        // del mismo ancho saldrían idénticos.
        surface.sprite = LavaSpriteFactory.Surface(Random.Range(0, LavaSpriteFactory.SurfaceVariants));

        // Y encima, un cuarto de vuelta al azar. Es gratis (no cuesta ni un
        // sprite más) y es lo que termina de romper la repetición: con cuatro
        // fondos y cuatro giros, una celda tiene 16 aspectos posibles.
        surface.transform.localRotation = Quaternion.Euler(0f, 0f, 90f * Random.Range(0, 4));

        lavaCell.Glow = CreateLayer(obj.transform, "Brasas", GlowSortingOrder);
        lavaCell.Glow.sprite = LavaSpriteFactory.Glow(lavaCell.Frame);

        cells.Add(lavaCell);
    }

    private static SpriteRenderer CreateLayer(Transform parent, string name, int sortingOrder)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sortingOrder = sortingOrder;

        return renderer;
    }

    private void Update()
    {
        if (cells.Count == 0) return;
        if (!IsNearCamera()) return;

        AdvanceGlow();

        bubbleTimer -= Time.deltaTime;
        if (bubbleTimer <= 0f)
        {
            bubbleTimer = Random.Range(0.4f, 1.8f);
            SpawnAmbientBubble();
        }

        fireballTimer -= Time.deltaTime;
        if (fireballTimer <= 0f)
        {
            fireballTimer = NextFireballDelay();
            LaunchFireball(maxRange);
        }

        if (intensity < EruptionIntensityThreshold) return;

        eruptionTimer -= Time.deltaTime;
        if (eruptionTimer <= 0f)
        {
            eruptionTimer = NextEruptionDelay();
            StartCoroutine(Erupt());
        }
    }

    /// <summary>Las brasas de cada celda avanzan por su cuenta, cada una con
    /// su propio reloj — ver el comentario de la clase. Es una sola capa de
    /// píxeles sueltos, pero como no hay dos celdas sincronizadas, el conjunto
    /// se lee como un lago hirviendo en desorden.</summary>
    private void AdvanceGlow()
    {
        for (int i = 0; i < cells.Count; i++)
        {
            LavaCell cell = cells[i];
            if (cell.Glow == null) continue;

            cell.Timer -= Time.deltaTime;
            if (cell.Timer > 0f) continue;

            // Se vuelve a sortear el intervalo en cada cambio: con uno fijo,
            // dos celdas que arrancaran parecidas quedarían marcando el mismo
            // compás para siempre.
            cell.Timer = Random.Range(glowFrameTimeRange.x, glowFrameTimeRange.y);
            cell.Frame = (cell.Frame + 1) % LavaSpriteFactory.GlowFrames;

            cell.Glow.sprite = LavaSpriteFactory.Glow(cell.Frame);
        }
    }

    private float NextFireballDelay()
    {
        if (curseDriven) return Random.Range(0.55f, 0.9f);
        float baseDelay = Mathf.Lerp(3.2f, 0.75f, intensity);
        return baseDelay * Random.Range(0.6f, 1.45f);
    }

    private float NextEruptionDelay()
    {
        if (curseDriven) return Random.Range(3f, 5.5f);
        // Solo cuenta la intensidad POR ENCIMA del umbral: un pozo justo en el
        // límite erupciona rarísimo y uno al tope, seguido.
        float t = Mathf.InverseLerp(EruptionIntensityThreshold, 1f, intensity);
        return Mathf.Lerp(30f, 12f, t) * Random.Range(0.7f, 1.35f);
    }

    private bool IsNearCamera()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return true;

        float halfHeight = cam.orthographicSize + ActiveMargin;
        float halfWidth = halfHeight * cam.aspect + ActiveMargin;

        Vector3 delta = transform.position - cam.transform.position;

        return Mathf.Abs(delta.x) <= halfWidth && Mathf.Abs(delta.y) <= halfHeight;
    }

    private Vector3 RandomCellCenter()
    {
        return cells[Random.Range(0, cells.Count)].Center;
    }

    /// <summary>Una burbujita de adorno: nace en una celda al azar, se infla y
    /// revienta. No hace daño ni avisa de nada — está para que la superficie
    /// nunca se quede del todo quieta.</summary>
    private void SpawnAmbientBubble()
    {
        Vector3 center = RandomCellCenter() + (Vector3)(Random.insideUnitCircle * 0.3f);

        LavaBubble.Play(center, Random.Range(0.3f, 0.5f), BubbleSortingOrder, null);
    }

    /// <summary>Escupe una bola de fuego hacia un punto al azar de los
    /// alrededores. La distancia se sortea DENTRO del alcance del pozo en vez
    /// de usar siempre el máximo: así un mismo pozo a veces apenas salpica al
    /// borde y a veces te alcanza en la otra punta, y no se puede aprender una
    /// distancia segura.</summary>
    private void LaunchFireball(float range)
    {
        Vector2 origin = RandomCellCenter();

        float angle = Random.value * Mathf.PI * 2f;
        float distance = Random.Range(1.2f, Mathf.Max(1.4f, range));

        Vector2 target = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;

        LavaFireball.Launch(origin, target, curseDriven ? transform : null);
    }

    /// <summary>La erupción de los pozos bravos: una burbuja grande que se
    /// infla en el medio del pozo —el aviso— y al reventar suelta una andanada
    /// de bolas de fuego Y un par de meteoritos.
    ///
    /// La burbuja tiene que inflarse ANTES de que salga nada. Es el único
    /// aviso que tiene el jugador de que a ese pozo le está por pasar algo
    /// grande, y sin ella la andanada llegaría de la nada.</summary>
    private System.Collections.IEnumerator Erupt()
    {
        Vector3 center = RandomCellCenter();

        bool burst = false;
        LavaBubble.Play(center, 1.5f, BubbleSortingOrder, () => burst = true);

        while (!burst) yield return null;

        if (cam == null) cam = Camera.main;

        CameraFollow cameraFollow = cam != null ? cam.GetComponent<CameraFollow>() : null;
        if (cameraFollow != null) cameraFollow.Shake(0.35f);

        ArrowFx.Burst(center, 24, new Color(1f, 0.5f, 0.08f), 0.24f, 0.55f, 1.4f);

        // Las bolas de la erupción llegan más lejos que las de siempre: es la
        // misma lava, pero empujada por la explosión.
        int fireballs = Random.Range(5, 11);
        for (int i = 0; i < fireballs; i++)
        {
            LaunchFireball(maxRange * 1.5f);
            yield return new WaitForSeconds(Random.Range(0.04f, 0.14f));
        }

        int meteors = Random.Range(2, 5);
        for (int i = 0; i < meteors; i++)
        {
            DropMeteorNearby();
            yield return new WaitForSeconds(Random.Range(0.1f, 0.3f));
        }
    }

    /// <summary>Elige a dedo un recuadro de PISO de los alrededores y le tira
    /// un meteorito. Los meteoritos caen de arriba, así que no hay que
    /// simularles ningún choque contra nada: alcanza con que el destino sea
    /// piso de verdad. Si en veinte intentos no aparece ninguno (pozo metido
    /// en un rincón cerrado), no cae y listo — mejor un meteorito de menos que
    /// uno incrustado en una pared.</summary>
    private void DropMeteorNearby()
    {
        Vector2 center = RandomCellCenter();
        float radius = Mathf.Lerp(3.5f, 7f, intensity);

        for (int attempt = 0; attempt < 20; attempt++)
        {
            Vector2 candidate = center + Random.insideUnitCircle * radius;
            if (!LavaTerrain.IsLandable(candidate)) continue;

            // Nunca justo encima de una jaula: el meteorito se desvía y cae a
            // un costado. Igual la castiga, porque su radio de daño es más
            // grande que el punto de impacto — ver el comentario de `LavaFx`,
            // que explica por qué la jaula tiene que poder recibir daño de
            // área pero no golpes directos.
            if (TrappedCat.BlocksProjectileAt(candidate)) continue;

            LavaMeteor.Drop(candidate, curseDriven ? transform : null);
            return;
        }
    }

    private void OnDestroy()
    {
        livePits.Remove(this);

        // Las celdas propias se dan de baja una por una y no vaciando el
        // conjunto entero: puede haber otros pozos vivos, y vaciarlo los
        // dejaría a todos sin registrar.
        foreach (Vector3Int cell in ownCells) lavaCells.Remove(cell);
    }
}

/// <summary>
/// Una burbuja de lava que se infla y revienta. Sirve para dos cosas muy
/// distintas con el mismo dibujo: de adorno, chiquita y suelta por la
/// superficie, y de AVISO, grande y en el medio del pozo, anunciando una
/// erupción.
///
/// Avisa de su reventón con un callback en vez de que quien la lanzó tenga que
/// contar los cuadros por su cuenta: el momento exacto en que la cáscara se
/// abre es el cuadro 4, y ese número tiene que vivir en un solo lado.
///
/// Vive al lado de `LavaPit` y no en su propio archivo por el mismo criterio
/// que `CageDebris` dentro de `TrappedCat.cs`: no tiene ningún sentido fuera
/// de la lava.
/// </summary>
public class LavaBubble : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private Sprite[] frames;
    private float frameTime;
    private float timer;
    private int frame;
    private System.Action onBurst;
    private bool burstFired;

    public static LavaBubble Play(Vector3 position, float scale, int sortingOrder, System.Action onBurst)
    {
        GameObject obj = new GameObject("BurbujaDeLava");
        obj.transform.position = position;
        obj.transform.localScale = new Vector3(scale, scale, 1f);

        LavaBubble bubble = obj.AddComponent<LavaBubble>();
        bubble.frames = LavaSpriteFactory.BubbleFrames;
        bubble.onBurst = onBurst;

        // Las de aviso se inflan más despacio que las de adorno: el aviso solo
        // sirve si da tiempo a reaccionar.
        bubble.frameTime = scale > 1f ? 0.16f : 0.085f;
        bubble.timer = bubble.frameTime;

        bubble.spriteRenderer = obj.AddComponent<SpriteRenderer>();
        bubble.spriteRenderer.sprite = bubble.frames[0];
        bubble.spriteRenderer.sortingOrder = sortingOrder;

        return bubble;
    }

    private void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;

        timer = frameTime;
        frame++;

        if (frame >= frames.Length)
        {
            // Red de seguridad: si por lo que fuera la burbuja terminara sin
            // haber avisado, avisa igual. Quien la esperaba (la erupción) se
            // quedaría colgado para siempre si no.
            FireBurst();
            Destroy(gameObject);
            return;
        }

        spriteRenderer.sprite = frames[frame];

        if (frame >= LavaSpriteFactory.BubbleBurstFrame) FireBurst();
    }

    private void FireBurst()
    {
        if (burstFired) return;

        burstFired = true;

        if (onBurst != null) onBurst();
    }
}
