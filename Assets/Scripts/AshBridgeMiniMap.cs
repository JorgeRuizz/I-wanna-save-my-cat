using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Tablero aislado del segundo desafío. Genera un laberinto conectado
/// de pasillos de piedra sobre lava, coloca tres cifras ocultas y registra las
/// losas que empiezan a ceder. No registra tilemaps ni colliders en el
/// gameplay principal.</summary>
public class AshBridgeMiniMap : MonoBehaviour
{
    [Serializable]
    public class CellAge
    {
        public int X;
        public int Y;
        public float Age;
        public bool Broken;
    }

    private const int BoardWidth = 36;
    private const int BoardHeight = 22;
    private const int MazeColumns = 8;
    private const int MazeRows = 5;
    private const int MazeCellSpacing = 4;
    private const int MazeMargin = 1;
    private const int East = 1;
    private const int North = 2;
    private const int West = 4;
    private const int South = 8;
    private static readonly Vector2Int[] CellDirections =
    {
        Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down,
    };
    private static readonly int[] DirectionBits = { East, North, West, South };
    private static readonly Vector2 BoardOrigin = AbilityBookMiniMap.Origin
        + new Vector2(0f, 100f);

    private readonly HashSet<Vector2Int> platform = new HashSet<Vector2Int>();
    private readonly HashSet<Vector2Int> protectedCells = new HashSet<Vector2Int>();
    private readonly HashSet<Vector2Int> broken = new HashSet<Vector2Int>();
    private readonly Dictionary<Vector2Int, float> ages = new Dictionary<Vector2Int, float>();
    private readonly List<Vector2Int> scratch = new List<Vector2Int>();
    private readonly List<Vector2Int> mainPath = new List<Vector2Int>();
    private readonly List<Vector2Int> platformCells = new List<Vector2Int>();
    private readonly Vector2Int[] codeNodes = new Vector2Int[3];
    private Dictionary<Vector2Int, int> distanceFromStart;
    private Dictionary<Vector2Int, int> distanceToGoal;

    private ProceduralLevelGenerator levelArt;
    internal AshBridgeLavaEffects Lava { get; private set; }
    private Tilemap platformMap;
    private Tilemap crackMap;
    private int[,] mazeConnections;
    private int roomSize;
    private Vector2Int startNode;
    private Vector2Int goalNode;
    private Vector2Int startCell;
    private Vector2Int goalCell;
    private DifficultyLevel difficulty;

    public int Seed { get; private set; }
    public Vector2 BallStart => CellCenter(startCell);
    public Vector2 Goal => CellCenter(goalCell);
    public Rect Bounds => new Rect(BoardOrigin.x, BoardOrigin.y, BoardWidth, BoardHeight);
    public int PathLength => mainPath.Count;

    public static AshBridgeMiniMap Create(int seed, DifficultyLevel difficulty)
    {
        GameObject root = new GameObject("PuenteDeCenizaRemoto");
        root.transform.position = new Vector3(BoardOrigin.x, BoardOrigin.y, 0f);
        root.AddComponent<Grid>().cellSize = new Vector3(1f, 1f, 0f);

        AshBridgeMiniMap board = root.AddComponent<AshBridgeMiniMap>();
        board.Seed = seed;
        board.difficulty = difficulty;
        board.roomSize = difficulty == DifficultyLevel.Facil ? 3 : 2;
        try
        {
            board.Build();
        }
        catch
        {
            if (Application.isPlaying) Destroy(root); else DestroyImmediate(root);
            throw;
        }
        return board;
    }

    private void Build()
    {
        levelArt = FindObjectOfType<ProceduralLevelGenerator>();
        Lava = new AshBridgeLavaEffects(this, NewTilemap("CenizaLava", 0), NewTilemap("CenizaBrasa", 1));
        platformMap = NewTilemap("CenizaPuente", 2);
        crackMap = NewTilemap("CenizaGrietas", 3);

        System.Random random = new System.Random(Seed);
        BuildMaze(random);
        BuildNavigation();
        ChooseCodeLocations(random);
        ProtectPatch(startCell);
        ProtectPatch(goalCell);

        foreach (Vector2Int cell in platformCells)
        {
            Vector3Int at = new Vector3Int(cell.x, cell.y, 0);
            PlacePlatformTile(at);
            PaintRim(cell);
        }
    }

    private void PlacePlatformTile(Vector3Int at)
    {
        Tile tile = levelArt != null ? levelArt.GetMiniGameFloorTile(Seed, at.x, at.y) : null;
        platformMap.SetTile(at, tile ?? AbilityBookTileFactory.Floor(Variant(at.x, at.y), false));
        platformMap.SetTileFlags(at, TileFlags.None);
    }

    private bool Exposed(Vector2Int cell)
    {
        return !platform.Contains(cell) || broken.Contains(cell);
    }

    // Incluye el tramo mientras se encoge para que la lava de debajo se vea viva.
    internal bool ShowsLava(int x, int y)
    {
        Vector2Int here = new Vector2Int(x, y);
        return Exposed(here) || ages.ContainsKey(here);
    }

    // La misma capa que recibe las grietas dibuja el canto de la piedra en
    // reposo. Se calcula una vez y solo cambia si se rompe un vecino.
    private void PaintRim(Vector2Int cell)
    {
        if (Exposed(cell) || ages.ContainsKey(cell)) return;
        Tile rim = AshBridgeTileFactory.Rim(
            Exposed(cell + Vector2Int.right), Exposed(cell + Vector2Int.up),
            Exposed(cell + Vector2Int.left), Exposed(cell + Vector2Int.down),
            protectedCells.Contains(cell));
        Vector3Int at = new Vector3Int(cell.x, cell.y, 0);
        if (crackMap.GetTile(at) != rim) crackMap.SetTile(at, rim);
    }

    internal bool IsEruptionLanding(Vector2 point)
    {
        Vector2Int cell = CellAt(point);
        return platform.Contains(cell) && !broken.Contains(cell) && !protectedCells.Contains(cell);
    }

    internal bool IsLavaCell(Vector2 point)
    {
        return Bounds.Contains(point) && !IsSupported(point);
    }

    private void BuildMaze(System.Random random)
    {
        mazeConnections = new int[MazeColumns, MazeRows];
        bool[,] visited = new bool[MazeColumns, MazeRows];
        int corner = Mathf.Abs(Seed % 4);
        startNode = new Vector2Int(corner % 2 == 0 ? 0 : MazeColumns - 1,
            corner < 2 ? 0 : MazeRows - 1);
        goalNode = new Vector2Int(MazeColumns - 1 - startNode.x,
            MazeRows - 1 - startNode.y);

        Stack<Vector2Int> stack = new Stack<Vector2Int>();
        List<int> options = new List<int>(4);
        visited[startNode.x, startNode.y] = true;
        stack.Push(startNode);

        while (stack.Count > 0)
        {
            Vector2Int current = stack.Peek();
            options.Clear();
            for (int direction = 0; direction < CellDirections.Length; direction++)
            {
                Vector2Int next = current + CellDirections[direction];
                if (IsMazeNode(next) && !visited[next.x, next.y]) options.Add(direction);
            }

            if (options.Count == 0)
            {
                stack.Pop();
                continue;
            }

            int chosen = options[random.Next(options.Count)];
            Vector2Int neighbor = current + CellDirections[chosen];
            OpenConnection(current, chosen);
            visited[neighbor.x, neighbor.y] = true;
            stack.Push(neighbor);
        }

        // Algunas conexiones extra crean ciclos y rutas alternativas, para
        // que el espacio se lea como un laberinto y no como un árbol evidente.
        double loopChance = difficulty == DifficultyLevel.Dificil ? 0.12
            : difficulty == DifficultyLevel.Facil ? 0.20 : 0.17;
        for (int y = 0; y < MazeRows; y++)
        {
            for (int x = 0; x < MazeColumns; x++)
            {
                Vector2Int node = new Vector2Int(x, y);
                if (x + 1 < MazeColumns && (mazeConnections[x, y] & East) == 0
                    && random.NextDouble() < loopChance)
                    OpenConnection(node, 0);
                if (y + 1 < MazeRows && (mazeConnections[x, y] & North) == 0
                    && random.NextDouble() < loopChance)
                    OpenConnection(node, 1);
            }
        }

        for (int y = 0; y < MazeRows; y++)
            for (int x = 0; x < MazeColumns; x++)
                CarveRoom(new Vector2Int(x, y));

        for (int y = 0; y < MazeRows; y++)
        {
            for (int x = 0; x < MazeColumns; x++)
            {
                Vector2Int node = new Vector2Int(x, y);
                int connections = mazeConnections[x, y];
                for (int direction = 0; direction < DirectionBits.Length; direction++)
                    if ((connections & DirectionBits[direction]) != 0)
                        CarvePassage(node, direction);
            }
        }
    }

    private bool IsMazeNode(Vector2Int node)
    {
        return node.x >= 0 && node.x < MazeColumns
            && node.y >= 0 && node.y < MazeRows;
    }

    private void OpenConnection(Vector2Int node, int direction)
    {
        Vector2Int neighbor = node + CellDirections[direction];
        if (!IsMazeNode(neighbor)) return;
        mazeConnections[node.x, node.y] |= DirectionBits[direction];
        mazeConnections[neighbor.x, neighbor.y] |= DirectionBits[(direction + 2) % 4];
    }

    private void CarveRoom(Vector2Int node)
    {
        Vector2Int origin = RoomOrigin(node);
        for (int y = 0; y < roomSize; y++)
            for (int x = 0; x < roomSize; x++)
                AddPlatformCell(origin + new Vector2Int(x, y));
    }

    private void CarvePassage(Vector2Int node, int direction)
    {
        Vector2Int origin = RoomOrigin(node);
        Vector2Int neighbor = node + CellDirections[direction];
        Vector2Int nextOrigin = RoomOrigin(neighbor);
        int passageWidth = Mathf.Min(2, roomSize);

        if (direction == 0 || direction == 2)
        {
            int fromX = direction == 0 ? origin.x + roomSize : nextOrigin.x + roomSize;
            int toX = direction == 0 ? nextOrigin.x : origin.x;
            int yStart = origin.y + (roomSize - passageWidth) / 2;
            for (int x = fromX; x < toX; x++)
                for (int y = yStart; y < yStart + passageWidth; y++)
                    AddPlatformCell(new Vector2Int(x, y));
            return;
        }

        int fromY = direction == 1 ? origin.y + roomSize : nextOrigin.y + roomSize;
        int toY = direction == 1 ? nextOrigin.y : origin.y;
        int xStart = origin.x + (roomSize - passageWidth) / 2;
        for (int y = fromY; y < toY; y++)
            for (int x = xStart; x < xStart + passageWidth; x++)
                AddPlatformCell(new Vector2Int(x, y));
    }

    private Vector2Int RoomOrigin(Vector2Int node)
    {
        return new Vector2Int(MazeMargin + node.x * MazeCellSpacing,
            MazeMargin + node.y * MazeCellSpacing);
    }

    private Vector2Int RoomCenter(Vector2Int node)
    {
        return RoomOrigin(node) + new Vector2Int(roomSize / 2, roomSize / 2);
    }

    private void AddPlatformCell(Vector2Int cell)
    {
        if (cell.x < 0 || cell.x >= BoardWidth || cell.y < 0 || cell.y >= BoardHeight)
            return;
        if (platform.Add(cell)) platformCells.Add(cell);
    }

    private void BuildNavigation()
    {
        startCell = RoomCenter(startNode);
        goalCell = RoomCenter(goalNode);

        Dictionary<Vector2Int, Vector2Int> cameFrom;
        distanceFromStart = BuildCellDistances(startCell, out cameFrom);
        distanceToGoal = BuildCellDistances(goalCell, out _);

        mainPath.Clear();
        Vector2Int cursor = goalCell;
        mainPath.Add(cursor);
        int safety = platformCells.Count + 1;
        while (cursor != startCell && safety-- > 0)
        {
            Vector2Int previous;
            if (!cameFrom.TryGetValue(cursor, out previous)) break;
            cursor = previous;
            mainPath.Add(cursor);
        }
        mainPath.Reverse();
    }

    private Dictionary<Vector2Int, int> BuildCellDistances(Vector2Int from,
        out Dictionary<Vector2Int, Vector2Int> cameFrom)
    {
        Dictionary<Vector2Int, int> distances = new Dictionary<Vector2Int, int>();
        cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        distances[from] = 0;
        queue.Enqueue(from);

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            for (int i = 0; i < CellDirections.Length; i++)
            {
                Vector2Int next = current + CellDirections[i];
                if (!platform.Contains(next) || distances.ContainsKey(next)) continue;
                distances[next] = distances[current] + 1;
                cameFrom[next] = current;
                queue.Enqueue(next);
            }
        }
        return distances;
    }

    private void ChooseCodeLocations(System.Random random)
    {
        List<Vector2Int> candidates = new List<Vector2Int>();
        for (int y = 0; y < MazeRows; y++)
        {
            for (int x = 0; x < MazeColumns; x++)
            {
                Vector2Int node = new Vector2Int(x, y);
                if (node == startNode || node == goalNode) continue;
                int degree = CountBits(mazeConnections[x, y]);
                if (degree == 1) candidates.Add(node);
            }
        }

        // El DFS siempre deja ramales; esta alternativa mantiene tres lugares
        // válidos incluso si una semilla concreta abre más ciclos de lo normal.
        if (candidates.Count < 3)
        {
            for (int y = 0; y < MazeRows; y++)
                for (int x = 0; x < MazeColumns; x++)
                {
                    Vector2Int node = new Vector2Int(x, y);
                    if (node != startNode && node != goalNode && !candidates.Contains(node))
                        candidates.Add(node);
                }
        }

        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int swap = random.Next(i + 1);
            Vector2Int value = candidates[i];
            candidates[i] = candidates[swap];
            candidates[swap] = value;
        }

        candidates.Sort((a, b) =>
        {
            int da = distanceFromStart[RoomCenter(a)];
            int db = distanceFromStart[RoomCenter(b)];
            return da.CompareTo(db);
        });

        int maxDistance = 0;
        for (int i = 0; i < candidates.Count; i++)
            maxDistance = Mathf.Max(maxDistance, distanceFromStart[RoomCenter(candidates[i])]);

        HashSet<Vector2Int> selected = new HashSet<Vector2Int>();
        for (int digit = 0; digit < codeNodes.Length; digit++)
        {
            float targetDistance = maxDistance * (digit + 1) / 4f;
            Vector2Int best = candidates[digit];
            float bestDelta = float.MaxValue;
            for (int i = 0; i < candidates.Count; i++)
            {
                Vector2Int candidate = candidates[i];
                if (selected.Contains(candidate)) continue;
                int distance = distanceFromStart[RoomCenter(candidate)];
                float delta = Mathf.Abs(distance - targetDistance);
                if (delta >= bestDelta) continue;
                best = candidate;
                bestDelta = delta;
            }
            codeNodes[digit] = best;
            selected.Add(best);
        }
    }

    private static int CountBits(int value)
    {
        int count = 0;
        while (value != 0)
        {
            count += value & 1;
            value >>= 1;
        }
        return count;
    }

    private Tilemap NewTilemap(string name, int order)
    {
        GameObject tileObject = new GameObject(name);
        tileObject.transform.SetParent(transform, false);
        Tilemap map = tileObject.AddComponent<Tilemap>();
        TilemapRenderer renderer = tileObject.AddComponent<TilemapRenderer>();
        renderer.sortingOrder = order;
        return map;
    }

    private void ProtectPatch(Vector2Int center)
    {
        for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
                protectedCells.Add(center + new Vector2Int(x, y));
    }

    public SpriteRenderer CreateMarker(Sprite sprite, Vector2 world, float scale,
        Color color, string name)
    {
        GameObject marker = new GameObject(name);
        marker.transform.SetParent(transform, true);
        marker.transform.position = new Vector3(world.x, world.y, -0.1f);
        marker.transform.localScale = Vector3.one * scale;
        SpriteRenderer renderer = marker.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = 6;
        return renderer;
    }

    public Vector2 PointAt(float fraction)
    {
        int index = Mathf.Clamp(Mathf.RoundToInt((mainPath.Count - 1)
            * Mathf.Clamp01(fraction)), 0, mainPath.Count - 1);
        return CellCenter(mainPath[index]);
    }

    public float ProgressAt(Vector2 world)
    {
        Vector2Int cell = CellAt(world);
        int fromStart;
        int toGoal;
        if (distanceFromStart.TryGetValue(cell, out fromStart)
            && distanceToGoal.TryGetValue(cell, out toGoal))
            return fromStart + toGoal == 0 ? 0f
                : fromStart / (float)(fromStart + toGoal);

        int index = NearestPathIndex(world);
        return mainPath.Count <= 1 ? 0f : index / (float)(mainPath.Count - 1);
    }

    public Vector2 CodePointAt(int order)
    {
        return CellCenter(RoomCenter(codeNodes[Mathf.Clamp(order, 0, codeNodes.Length - 1)]));
    }

    public bool IsDeadly(Vector2 world)
    {
        return HoleSupport.LostSupport(world, AbilityBookBall.FootprintRadius,
            point => !IsSupported(point));
    }

    public Vector2 HoleCenter(Vector2 world)
    {
        Vector2Int cell = CellAt(world);
        return CellCenter(cell);
    }

    /// <summary>Marca como pisadas las losas por las que paso el Centro.
    ///
    /// ====================== PISA CON TODO EL CUERPO, NO CON UN PUNTO ======================
    ///
    /// Antes se miraba la celda del CENTRO de la bola y nada mas. Con el
    /// Centro a caballo de dos losas —medio cuerpo en cada una, que es la
    /// situacion normal cuando se camina por el borde o se cruza una junta—
    /// solo se agrietaba una: la otra aguantaba el peso entero sin enterarse.
    ///
    /// Se veia claramente mal. El jugador esta parado sobre dos piedras y una
    /// se parte mientras la de al lado, con medio Centro encima, sigue intacta.
    ///
    /// Ahora se prueban las cuatro esquinas de la huella ademas del centro, asi
    /// que se agrieta TODO lo que de verdad esta debajo: una losa si va por el
    /// medio, dos si va por una junta, cuatro si cae justo en el cruce de
    /// cuatro.</summary>
    public void TouchSegment(Vector2 from, Vector2 to)
    {
        float distance = Vector2.Distance(from, to);
        int steps = Mathf.Max(1, Mathf.CeilToInt(distance / 0.2f));

        for (int i = 0; i <= steps; i++)
        {
            Vector2 sample = Vector2.Lerp(from, to, i / (float)steps);

            TouchCellAt(sample);

            // Las cuatro esquinas de la huella. El radio es el mismo que usa
            // el resto del juego para el cuerpo del Centro
            // (`AbilityBookBall.FootprintRadius`): tenerlo escrito dos veces
            // seria que la bola pise con un tamanio y se caiga con otro.
            float r = AbilityBookBall.FootprintRadius;

            TouchCellAt(sample + new Vector2(r, r));
            TouchCellAt(sample + new Vector2(r, -r));
            TouchCellAt(sample + new Vector2(-r, r));
            TouchCellAt(sample + new Vector2(-r, -r));
        }
    }

    private void TouchCellAt(Vector2 world)
    {
        Vector2Int cell = CellAt(world);

        if (!platform.Contains(cell) || protectedCells.Contains(cell) || broken.Contains(cell))
            return;

        if (ages.ContainsKey(cell)) return;

        ages.Add(cell, 0f);
        crackMap.SetTile(new Vector3Int(cell.x, cell.y, 0),
            AshBridgeTileFactory.CrackOverlay(AshBridgeTileFactory.VariantFor(cell)));
    }

    public void Tick(float dt, float warningSeconds, float sinkingSeconds)
    {
        if (ages.Count == 0 || dt <= 0f) return;
        scratch.Clear();
        foreach (KeyValuePair<Vector2Int, float> entry in ages) scratch.Add(entry.Key);

        float collapseAt = warningSeconds + sinkingSeconds;
        for (int i = 0; i < scratch.Count; i++)
        {
            Vector2Int cell = scratch[i];
            float age;
            if (!ages.TryGetValue(cell, out age)) continue;
            age += dt;

            Vector3Int tile = new Vector3Int(cell.x, cell.y, 0);
            if (age >= collapseAt)
            {
                ages.Remove(cell);
                broken.Add(cell);
                ShowGap(cell, tile);
                continue;
            }

            ages[cell] = age;
            ShowFracture(cell, tile, age, warningSeconds, sinkingSeconds);
        }
    }

    private void ShowGap(Vector2Int cell, Vector3Int tile)
    {
        crackMap.SetTransformMatrix(tile, Matrix4x4.identity);
        crackMap.SetColor(tile, Color.white);
        platformMap.SetTransformMatrix(tile, Matrix4x4.identity);
        platformMap.SetColor(tile, Color.white);
        crackMap.SetTile(tile, null);
        platformMap.SetTile(tile, null);
        for (int i = 0; i < CellDirections.Length; i++) PaintRim(cell + CellDirections[i]);
    }

    // Misma imagen en vivo y al cargar una partida. El Tilemap solo cambia
    // de dibujo al pasar de etapa, sin reconstruir la malla en cada cuadro.
    private void ShowFracture(Vector2Int cell, Vector3Int tile, float age,
        float warningSeconds, float sinkingSeconds)
    {
        int variant = AshBridgeTileFactory.VariantFor(cell);
        Tile overlay = age < warningSeconds
            ? AshBridgeTileFactory.CrackOverlay(variant, age >= warningSeconds * 0.55f)
            : AshBridgeTileFactory.SinkingOverlay(variant);
        if (crackMap.GetTile(tile) != overlay) crackMap.SetTile(tile, overlay);
        if (age < warningSeconds) return;

        float t = Mathf.Clamp01((age - warningSeconds) / Mathf.Max(0.01f, sinkingSeconds));
        Matrix4x4 sinkingTransform = Matrix4x4.TRS(
            new Vector3(0f, -0.22f * t, 0f), Quaternion.identity,
            Vector3.one * (1f - 0.16f * t));
        Color fade = new Color(1f, 1f, 1f, 1f - 0.45f * t);
        crackMap.SetTransformMatrix(tile, sinkingTransform);
        crackMap.SetColor(tile, fade);
        platformMap.SetTransformMatrix(tile, sinkingTransform);
        platformMap.SetColor(tile, fade);
    }

    public void ResetCrumbling()
    {
        foreach (KeyValuePair<Vector2Int, float> entry in ages)
        {
            Vector3Int at = new Vector3Int(entry.Key.x, entry.Key.y, 0);
            crackMap.SetTransformMatrix(at, Matrix4x4.identity);
            crackMap.SetColor(at, Color.white);
            platformMap.SetTransformMatrix(at, Matrix4x4.identity);
            platformMap.SetColor(at, Color.white);
        }
        foreach (Vector2Int cell in broken)
        {
            Vector3Int at = new Vector3Int(cell.x, cell.y, 0);
            PlacePlatformTile(at);
            platformMap.SetTransformMatrix(at, Matrix4x4.identity);
            platformMap.SetColor(at, Color.white);
        }

        ages.Clear();
        broken.Clear();
        // Las losas restauradas vuelven a compartir sus bordes.
        foreach (Vector2Int cell in platformCells) PaintRim(cell);
    }

    public CellAge[] CaptureCellAges()
    {
        CellAge[] result = new CellAge[ages.Count + broken.Count];
        int i = 0;
        foreach (KeyValuePair<Vector2Int, float> entry in ages)
        {
            result[i++] = new CellAge
            {
                X = entry.Key.x,
                Y = entry.Key.y,
                Age = entry.Value,
            };
        }
        foreach (Vector2Int cell in broken)
        {
            result[i++] = new CellAge { X = cell.x, Y = cell.y, Broken = true };
        }
        return result;
    }

    public void RestoreCellAges(CellAge[] saved, float warningSeconds, float sinkingSeconds)
    {
        if (saved == null) return;
        float collapseAt = warningSeconds + sinkingSeconds;
        for (int i = 0; i < saved.Length; i++)
        {
            CellAge item = saved[i];
            if (item == null) continue;
            Vector2Int cell = new Vector2Int(item.X, item.Y);
            if (!platform.Contains(cell) || protectedCells.Contains(cell)) continue;

            Vector3Int tile = new Vector3Int(cell.x, cell.y, 0);
            if (item.Broken || item.Age >= collapseAt)
            {
                broken.Add(cell);
                ShowGap(cell, tile);
                continue;
            }

            float age = Mathf.Max(0f, item.Age);
            ages[cell] = age;
            ShowFracture(cell, tile, age, warningSeconds, sinkingSeconds);
        }
    }

    public int NearestPathIndex(Vector2 world)
    {
        int best = 0;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < mainPath.Count; i++)
        {
            float distance = (CellCenter(mainPath[i]) - world).sqrMagnitude;
            if (distance >= bestDistance) continue;
            bestDistance = distance;
            best = i;
        }
        return best;
    }

    private bool IsSupported(Vector2 world)
    {
        Vector2Int cell = CellAt(world);
        return platform.Contains(cell) && !broken.Contains(cell);
    }

    private Vector2Int CellAt(Vector2 world)
    {
        return new Vector2Int(Mathf.FloorToInt(world.x - BoardOrigin.x),
            Mathf.FloorToInt(world.y - BoardOrigin.y));
    }

    private static Vector2 CellCenter(Vector2Int cell)
    {
        return BoardOrigin + new Vector2(cell.x + 0.5f, cell.y + 0.5f);
    }

    private static int Variant(int x, int y)
    {
        return Mathf.Abs(x * 73856093 ^ y * 19349663) % AbilityBookTileFactory.Variants;
    }

}
