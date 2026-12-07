using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class GridPathfinder
{
    /// <summary>Busca de camino para un agente que debe evitar una zona
    /// adicional sin convertirla en obstáculo global para el resto del juego.
    /// Se usa para los escarabajos hostiles que rodean el humo insecticida.</summary>
    public static List<Vector2> FindPathAvoiding(Vector2 startWorld, Vector2 endWorld,
        Tilemap[] obstacleTilemaps, Func<Vector2, bool> forbiddenWorld)
    {
        if (obstacleTilemaps == null || obstacleTilemaps.Length == 0 || obstacleTilemaps[0] == null)
            return new List<Vector2> { endWorld };
        Tilemap grid = obstacleTilemaps[0];
        Vector3Int start3 = grid.WorldToCell(startWorld);
        Vector3Int end3 = grid.WorldToCell(endWorld);
        Vector2Int start = new Vector2Int(start3.x, start3.y);
        Vector2Int end = new Vector2Int(end3.x, end3.y);
        if (start == end) return new List<Vector2> { endWorld };
        if (!grid.cellBounds.Contains(end3) || !IsWalkableWorld(endWorld, obstacleTilemaps)
            || (forbiddenWorld != null && forbiddenWorld(endWorld))) return null;

        Queue<Vector2Int> open = new Queue<Vector2Int>();
        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
        open.Enqueue(start);
        visited.Add(start);
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        int iterations = 0;
        const int maxVisited = 16000;

        while (open.Count > 0 && iterations++ < maxVisited)
        {
            Vector2Int current = open.Dequeue();
            if (current == end) return ReconstructAvoidingPath(grid, cameFrom, current, start, endWorld);

            for (int i = 0; i < dirs.Length; i++)
            {
                Vector2Int next = current + dirs[i];
                Vector3Int next3 = new Vector3Int(next.x, next.y, 0);
                if (!grid.cellBounds.Contains(next3) || visited.Contains(next)) continue;
                Vector3 center3 = grid.GetCellCenterWorld(next3);
                Vector2 center = new Vector2(center3.x, center3.y);
                if (!IsWalkableWorld(center, obstacleTilemaps)
                    || (forbiddenWorld != null && forbiddenWorld(center))) continue;

                visited.Add(next);
                cameFrom[next] = current;
                open.Enqueue(next);
            }
        }

        return null;
    }

    private static List<Vector2> ReconstructAvoidingPath(Tilemap grid,
        Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int current,
        Vector2Int start, Vector2 endWorld)
    {
        List<Vector2> path = new List<Vector2>();
        while (current != start && cameFrom.TryGetValue(current, out Vector2Int previous))
        {
            Vector3 center = grid.GetCellCenterWorld(new Vector3Int(current.x, current.y, 0));
            path.Add(new Vector2(center.x, center.y));
            current = previous;
        }
        path.Reverse();
        if (path.Count > 0) path[path.Count - 1] = endWorld;
        return path;
    }

    // Subido de 4000 a 16000 para los mapas procedurales (ProceduralLevelGenerator),
    // que son ≥6x más grandes que el mapa viejo hecho a mano — con el límite
    // viejo, un retiro a través de todo el mapa podía quedarse sin camino
    // encontrado antes de llegar.
    private const int MaxSearchCells = 16000;

    /// <summary>Costo EXTRA (no reemplaza el normal de 10/14, se le suma) por
    /// pisar una celda con una trampa activa (ver `HazardGrid`) — bien alto a
    /// propósito, para que un enemigo prefiera CUALQUIER rodeo razonable
    /// (aunque sea un camino largo) antes que cruzar una trampa, y solo la
    /// cruce cuando de verdad no hay otra forma de llegar al objetivo.</summary>
    private const int HazardStepPenalty = 500;

    /// <summary>Hasta qué distancia, en celdas, se busca piso cuando el que
    /// pide camino está parado adentro de algo. Corto a propósito: si hay que
    /// irse más lejos que esto, no está pellizcado contra un objeto — está
    /// metido en medio de un bloque macizo, y ahí el problema es otro.</summary>
    private const int StartRescueRadius = 4;

    private static readonly Vector2Int[] Neighbors =
    {
        new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
        new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
    };

    public static List<Vector2> FindPath(Vector2 startWorld, Vector2 endWorld, Tilemap[] obstacleTilemaps, bool avoidHazards = false, Vector2? extraBlockedWorld = null)
    {
        return FindPath(startWorld, endWorld, obstacleTilemaps, false, out _, avoidHazards, extraBlockedWorld);
    }

    /// <summary>Igual que FindPath, pero además devuelve el costo total del
    /// camino (en las mismas unidades del A*: 10 por paso recto, 14 por
    /// diagonal) y permite tratar los bloqueadores registrados como si NO
    /// estuvieran (`treatBarricadesAsWalkable`), para comparar el camino ideal
    /// con el rodeo real — así `GoblinAI` decide si le conviene rodear o
    /// romper el objeto (ver `GoblinAI` y `BarricadeGrid`). El costo es 0 cuando ya
    /// estás en la celda destino o no hay grilla.
    /// `avoidHazards` prende el rodeo de trampas de Pinchos (ver
    /// `HazardStepPenalty`) — solo la Serpiente lo pide
    /// (`GoblinAI.avoidsSpikeTraps`); el resto de los enemigos las pisa sin
    /// problema, así que por default queda apagado.</summary>
    public static List<Vector2> FindPath(Vector2 startWorld, Vector2 endWorld, Tilemap[] obstacleTilemaps, bool treatBarricadesAsWalkable, out int cost, bool avoidHazards = false, Vector2? extraBlockedWorld = null)
    {
        cost = 0;

        if (obstacleTilemaps == null || obstacleTilemaps.Length == 0 || obstacleTilemaps[0] == null)
        {
            return new List<Vector2> { endWorld };
        }

        Tilemap grid = obstacleTilemaps[0];
        Vector2Int start = ToCell(grid, startWorld);
        Vector2Int end = ToCell(grid, endWorld);
        Vector2Int? extraBlockedCell = extraBlockedWorld.HasValue
            ? ToCell(grid, extraBlockedWorld.Value)
            : (Vector2Int?)null;

        // EL QUE PIDE CAMINO PUEDE ESTAR PARADO EN UNA CELDA BLOQUEADA, y pasa
        // seguido: lo empujó un golpe encima de un cofre, le colocaron una
        // Barricada en los pies, o quedó pellizcado entre un hueco y un objeto.
        //
        // Desde ahí, A* casi nunca encuentra salida: los únicos vecinos son
        // diagonales, y las diagonales están prohibidas si sus dos lados
        // ortogonales están bloqueados (eso es lo que evita que algo se cuele
        // por la esquina de un hueco). Resultado: el camino falla, y el que
        // pedía se queda dando empujones al azar hasta zafarse de casualidad —
        // que es exactamente el goblin que se traba contra un cofre y al rato
        // "pasa en diagonal".
        //
        // Empezar la búsqueda desde la celda caminable más cercana convierte
        // ese forcejeo en una decisión: sale del pellizco por donde se puede y
        // rodea.
        if (!IsWalkable(start, obstacleTilemaps, treatBarricadesAsWalkable, extraBlockedCell))
        {
            Vector2 rescuedWorld = FindNearestWalkable(startWorld, obstacleTilemaps, StartRescueRadius, extraBlockedCell);
            Vector2Int rescued = ToCell(grid, rescuedWorld);

            if (rescued != start && IsWalkable(rescued, obstacleTilemaps, treatBarricadesAsWalkable, extraBlockedCell))
            {
                start = rescued;
            }
        }

        // Y EL DESTINO TAMBIEN PUEDE ESTAR EN UNA CELDA BLOQUEADA. Era una
        // asimetria del codigo: el origen se rescataba (ver el comentario de
        // arriba) y el destino no, aunque el destino bloqueado es MUCHO peor —
        // un origen bloqueado deja sin camino a UN enemigo, y un destino
        // bloqueado los deja sin camino a TODOS a la vez, porque A* nunca puede
        // llegar a una celda que no es caminable.
        //
        // Pasa de verdad: al jugador lo pueden empujar encima de algo (una
        // Barricada recien puesta a sus pies, una celda que quedo marcada por un
        // mueble), y al Centro de Energia se lo empuja a mano con la daga. Desde
        // afuera se ve como "los enemigos se atoran y no me buscan", sin ninguna
        // pista de por que.
        //
        // Se resuelve igual que el origen: se apunta a la celda caminable mas
        // cercana. El camino termina a un paso del objetivo en vez de encima, y
        // eso alcanza — el alcance de ataque cubre la casilla de al lado.
        if (!IsWalkable(end, obstacleTilemaps, treatBarricadesAsWalkable, extraBlockedCell))
        {
            Vector2 rescuedEnd = FindNearestWalkable(endWorld, obstacleTilemaps, StartRescueRadius, extraBlockedCell);
            Vector2Int rescuedEndCell = ToCell(grid, rescuedEnd);

            if (rescuedEndCell != end && IsWalkable(rescuedEndCell, obstacleTilemaps, treatBarricadesAsWalkable, extraBlockedCell))
            {
                end = rescuedEndCell;
                endWorld = rescuedEnd;
            }
        }

        if (start == end)
        {
            return new List<Vector2> { endWorld };
        }

        // Heap binario en vez de una lista recorrida entera cada paso (ver
        // MinHeap más abajo) — con una lista, buscar "la celda más barata" y
        // chequear "¿ya está en Open?" son O(n) cada uno, así que una
        // búsqueda que se queda sin salida (exactamente lo que pasa cuando
        // varios enemigos se retiran a la vez y no todos tienen camino de
        // vuelta, ver GoblinAI.RecomputeRetreatPath) paga hasta MaxSearchCells
        // al cuadrado en el peor caso — con muchos enemigos retirándose
        // juntos eso fue lo que trababa el juego varios segundos. El heap deja
        // ambas cosas en O(log n): se permite empujar más de una entrada para
        // la misma celda (más barato que un "decrease-key" de verdad) y se
        // descartan las obsoletas al sacarlas — válido porque el heurístico
        // (Heuristic, más abajo) es consistente, así que la primera vez que
        // una celda sale del heap ya es con su costo óptimo.
        var heap = new MinHeap();
        heap.Push(start, Heuristic(start, end));

        var closed = new HashSet<Vector2Int>();
        var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        var gCost = new Dictionary<Vector2Int, int> { [start] = 0 };

        int iterations = 0;

        while (heap.Count > 0)
        {
            Vector2Int current = heap.Pop();
            if (closed.Contains(current)) continue; // entrada obsoleta — ya se expandió con mejor costo

            iterations++;
            if (iterations > MaxSearchCells) return null;

            if (current == end)
            {
                cost = gCost[current];
                return ReconstructPath(grid, cameFrom, current, endWorld);
            }

            closed.Add(current);

            foreach (Vector2Int dir in Neighbors)
            {
                Vector2Int neighbor = current + dir;
                if (closed.Contains(neighbor)) continue;
                if (!IsWalkable(neighbor, obstacleTilemaps, treatBarricadesAsWalkable, extraBlockedCell)) continue;

                if (dir.x != 0 && dir.y != 0)
                {
                    bool sideA = IsWalkable(current + new Vector2Int(dir.x, 0), obstacleTilemaps, treatBarricadesAsWalkable, extraBlockedCell);
                    bool sideB = IsWalkable(current + new Vector2Int(0, dir.y), obstacleTilemaps, treatBarricadesAsWalkable, extraBlockedCell);
                    if (!sideA || !sideB) continue;
                }

                int moveCost = (dir.x != 0 && dir.y != 0) ? 14 : 10;
                if (avoidHazards && HazardGrid.IsHazardous(neighbor)) moveCost += HazardStepPenalty;

                int tentativeG = gCost[current] + moveCost;

                if (!gCost.ContainsKey(neighbor) || tentativeG < gCost[neighbor])
                {
                    gCost[neighbor] = tentativeG;
                    cameFrom[neighbor] = current;
                    heap.Push(neighbor, tentativeG + Heuristic(neighbor, end));
                }
            }
        }

        return null;
    }

    /// <summary>Heap binario mínimo por F-cost, mínimo indispensable para A*
    /// (Push/Pop nomás) — reemplaza la lista + recorrido lineal que tenía
    /// FindPath antes. Permite entradas repetidas para la misma celda en vez
    /// de un "decrease-key" de verdad (más simple, y válido acá porque
    /// FindPath descarta solo las obsoletas al sacarlas, ver comentario ahí).</summary>
    private sealed class MinHeap
    {
        private readonly List<Vector2Int> cells = new List<Vector2Int>();
        private readonly List<int> costs = new List<int>();

        public int Count => cells.Count;

        public void Push(Vector2Int cell, int fCost)
        {
            cells.Add(cell);
            costs.Add(fCost);

            int i = cells.Count - 1;
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (costs[parent] <= costs[i]) break;
                Swap(parent, i);
                i = parent;
            }
        }

        public Vector2Int Pop()
        {
            Vector2Int root = cells[0];
            int last = cells.Count - 1;

            cells[0] = cells[last];
            costs[0] = costs[last];
            cells.RemoveAt(last);
            costs.RemoveAt(last);

            int i = 0;
            int count = cells.Count;
            while (true)
            {
                int left = i * 2 + 1;
                int right = i * 2 + 2;
                int smallest = i;
                if (left < count && costs[left] < costs[smallest]) smallest = left;
                if (right < count && costs[right] < costs[smallest]) smallest = right;
                if (smallest == i) break;
                Swap(smallest, i);
                i = smallest;
            }

            return root;
        }

        private void Swap(int a, int b)
        {
            (cells[a], cells[b]) = (cells[b], cells[a]);
            (costs[a], costs[b]) = (costs[b], costs[a]);
        }
    }

    /// <summary>Los tres tilemaps que bloquean, buscados en la escena.
    ///
    /// ====================== POR QUE ACA ======================
    ///
    /// Habia CINCO copias de estas mismas tres lineas repartidas por el
    /// proyecto (`EasterRabbit`, `AvalancheAttack`, `BarricadePlacer`,
    /// `ElectrifyingTrapPlacer`...), cada una buscando "Tilemap", "Objects" y
    /// "Tilemap - Holes" por nombre. Todas terminan alimentando a esta misma
    /// clase, asi que la busqueda vive aca.
    ///
    /// Es para quien NO tiene los tilemaps a mano —una moneda volando, un
    /// bicho recien instanciado—. Quien ya los recibio armados que siga
    /// usando los suyos: esto hace tres `GameObject.Find`.
    ///
    /// Se guarda en cache y se tira sola al cambiar de escena: los tilemaps
    /// del piso anterior quedan destruidos, y un `Tilemap` destruido compara
    /// `== null` en Unity, asi que alcanza con mirar el primero.</summary>
    private static Tilemap[] sceneObstacles;

    public static Tilemap[] SceneObstacles()
    {
        if (sceneObstacles != null && sceneObstacles.Length > 0
            && sceneObstacles[0] != null)
            return sceneObstacles;

        GameObject walls = GameObject.Find("Tilemap");
        GameObject objects = GameObject.Find("Objects");
        GameObject holes = GameObject.Find("Tilemap - Holes");

        sceneObstacles = new[]
        {
            walls != null ? walls.GetComponent<Tilemap>() : null,
            objects != null ? objects.GetComponent<Tilemap>() : null,
            holes != null ? holes.GetComponent<Tilemap>() : null,
        };

        return sceneObstacles;
    }

    public static bool IsWalkableWorld(Vector2 world, Tilemap[] obstacleTilemaps)
    {
        if (obstacleTilemaps == null || obstacleTilemaps.Length == 0 || obstacleTilemaps[0] == null) return true;
        return IsWalkable(ToCell(obstacleTilemaps[0], world), obstacleTilemaps);
    }

    /// <summary>True si la celda que contiene "world" tiene una trampa
    /// activa (ver `HazardGrid`) — a propósito NO forma parte de
    /// `IsWalkableWorld`/`IsWalkable`: para el PATHFINDING una trampa es
    /// caminable (cara, pero cruzable si no queda otra, ver
    /// `GridPathfinder.HazardStepPenalty`), pero para COLOCAR algo nuevo
    /// encima (otra trampa, ver `SpikeTrapPlacer`) sí tiene que bloquear.</summary>
    public static bool IsHazardousWorld(Vector2 world, Tilemap[] obstacleTilemaps)
    {
        if (obstacleTilemaps == null || obstacleTilemaps.Length == 0 || obstacleTilemaps[0] == null) return false;
        return HazardGrid.IsHazardous(ToCell(obstacleTilemaps[0], world));
    }

    /// <summary>Busca la celda caminable más cercana a "world" (anillo por
    /// anillo, no en línea recta) y devuelve el centro de esa celda — pensado
    /// para "rescatar" algo que quedó parado adentro de una pared o un hueco
    /// de tileset (ej. un goblin que un Vórtice dejó fuera del piso jugable)
    /// sin tener que recalcular una ruta completa. Si no encuentra ninguna
    /// dentro de "maxRingRadius" celdas (rincón raro, o tilemaps sin asignar),
    /// devuelve "world" tal cual, sin cambios.</summary>
    public static Vector2 FindNearestWalkable(Vector2 world, Tilemap[] obstacleTilemaps, int maxRingRadius, Vector2Int? extraBlockedCell = null)
    {
        if (obstacleTilemaps == null || obstacleTilemaps.Length == 0 || obstacleTilemaps[0] == null) return world;

        Tilemap grid = obstacleTilemaps[0];
        Vector2Int origin = ToCell(grid, world);

        // ============ Y QUE LA CELDA EXISTA ============
        //
        // EL BUG: "por un bug con las flechas vortice estoy respawneando
        // afuera del mapa (...) y vuelvo a morir sin poder meterme al mapa
        // otra vez".
        //
        // `IsWalkable` solo pregunta si hay algo que BLOQUEE. Fuera del mapa
        // no hay ningun tile, asi que contesta "caminable" — y esta funcion,
        // que existe justamente para sacar a un cuerpo de un lugar imposible,
        // devolvia el punto de afuera como si fuera bueno. Ahi reaparecian el
        // mago y el gato.
        //
        // `FindPath`, en esta misma clase, SIEMPRE lo valido (ver las dos
        // llamadas a `cellBounds.Contains`). Era esta la que faltaba.
        if (InBounds(grid, origin)
            && IsWalkable(origin, obstacleTilemaps, false, extraBlockedCell))
            return CellCenter(grid, origin);

        for (int radius = 1; radius <= maxRingRadius; radius++)
        {
            Vector2Int best = default;
            float bestDist = float.MaxValue;
            bool found = false;

            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != radius) continue;

                    Vector2Int cell = origin + new Vector2Int(dx, dy);
                    if (!InBounds(grid, cell)) continue;
                    if (!IsWalkable(cell, obstacleTilemaps, false, extraBlockedCell)) continue;

                    float dist = dx * dx + dy * dy;
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        best = cell;
                        found = true;
                    }
                }
            }

            if (found) return CellCenter(grid, best);
        }

        return world;
    }

    public static Vector2 DebugCellCenter(Vector2 world, Tilemap[] obstacleTilemaps)
    {
        if (obstacleTilemaps == null || obstacleTilemaps.Length == 0 || obstacleTilemaps[0] == null) return world;
        Tilemap grid = obstacleTilemaps[0];
        return CellCenter(grid, ToCell(grid, world));
    }

    /// <summary>Si la celda existe en el mapa.
    ///
    /// "Caminable" y "existe" son preguntas distintas y hay que hacer las
    /// dos: afuera del nivel no hay tiles, asi que no hay nada que bloquee y
    /// `IsWalkable` contesta que si.</summary>
    private static bool InBounds(Tilemap grid, Vector2Int cell)
    {
        return grid != null
            && grid.cellBounds.Contains(new Vector3Int(cell.x, cell.y, 0));
    }

    private static bool IsWalkable(Vector2Int cell, Tilemap[] obstacleTilemaps)
    {
        return IsWalkable(cell, obstacleTilemaps, false);
    }

    /// <summary>Igual que la versión de 2 argumentos, pero con la opción de
    /// tratar los bloqueadores registrados como si NO estuvieran
    /// (`treatBarricadesAsWalkable`) — así `GoblinAI` puede pedir el "camino
    /// ideal" (por dónde iría si no hubiera bloqueadores atacables) y
    /// compararlo con el camino real para decidir si rodear o romper (ver
    /// `GridPathfinder.FindPath(..., treatBarricadesAsWalkable, out cost)` y
    /// `BarricadeGrid`). Las puertas, estantes y demás `DynamicObstacles`, así
    /// como las paredes del Tilemap, siempre bloquean — salvo una caja que
    /// figure como bloqueador atacable en la búsqueda ideal.</summary>
    private static bool IsWalkable(Vector2Int cell, Tilemap[] obstacleTilemaps, bool treatBarricadesAsWalkable, Vector2Int? extraBlockedCell = null)
    {
        if (extraBlockedCell.HasValue && cell == extraBlockedCell.Value) return false;

        bool isRegisteredBlocker = BarricadeGrid.HasActiveBlocker(cell);
        // En la ruta ideal, una caja registrada como IPathBlocker se trata
        // como si pudiera romperse. Los demás DynamicObstacles (puertas,
        // estantes, trampas y objetos sólidos) siguen bloqueando ambos caminos.
        if (DynamicObstacles.IsBlocked(cell) && !(treatBarricadesAsWalkable && isRegisteredBlocker))
            return false;
        if (!treatBarricadesAsWalkable && BarricadeGrid.IsBlocked(cell)) return false;

        Vector3Int pos = new Vector3Int(cell.x, cell.y, 0);

        foreach (Tilemap tilemap in obstacleTilemaps)
        {
            if (tilemap == null) continue;

            TileBase tileBase = tilemap.GetTile(pos);
            if (tileBase is Tile tile && tile.colliderType != Tile.ColliderType.None)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Centro de la celda que contiene "world" — para "pegar" algo a
    /// la grilla del Tilemap (ej. la vista previa de una Barricada, ver
    /// `BarricadePlacer`) en vez de dejarlo flotando entre dos celdas. Sin
    /// grilla, devuelve "world" tal cual.</summary>
    public static Vector2 SnapToCellCenter(Vector2 world, Tilemap[] obstacleTilemaps)
    {
        if (obstacleTilemaps == null || obstacleTilemaps.Length == 0 || obstacleTilemaps[0] == null) return world;
        Tilemap grid = obstacleTilemaps[0];
        return CellCenter(grid, ToCell(grid, world));
    }

    /// <summary>True si la celda que contiene "world" toca (en las 4
    /// direcciones rectas) una pared del Tilemap o una Barricada ya colocada
    /// — usado por `BarricadePlacer` para permitir colocar barreras SOLO
    /// ancladas a una pared (o encadenadas a otra barrera), nunca flotando en
    /// medio de una sala abierta donde no sellarían nada. En un pasillo de 1
    /// de ancho una sola barrera toca las dos paredes; en uno de 2 de ancho,
    /// cada una toca su pared; en uno más ancho, la del medio se ancla a la
    /// barrera de al lado.</summary>
    public static bool IsWallOrBarricadeAdjacent(Vector2 world, Tilemap[] obstacleTilemaps)
    {
        if (obstacleTilemaps == null || obstacleTilemaps.Length == 0 || obstacleTilemaps[0] == null) return false;

        Tilemap grid = obstacleTilemaps[0];
        Vector2Int cell = ToCell(grid, world);

        foreach (Vector2Int dir in OrthogonalNeighbors)
        {
            Vector2Int neighbor = cell + dir;
            if (IsWallCell(neighbor, obstacleTilemaps)) return true;
            if (BarricadeGrid.IsBlocked(neighbor)) return true;
        }

        return false;
    }

    private static readonly Vector2Int[] OrthogonalNeighbors =
    {
        new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1)
    };

    /// <summary>Solo mira las paredes del Tilemap (no Cofres/Cajas ni
    /// Barricadas) — una celda "de pared" de verdad, para el anclaje de
    /// colocación.</summary>
    private static bool IsWallCell(Vector2Int cell, Tilemap[] obstacleTilemaps)
    {
        Vector3Int pos = new Vector3Int(cell.x, cell.y, 0);
        foreach (Tilemap tilemap in obstacleTilemaps)
        {
            if (tilemap == null) continue;
            if (tilemap.GetTile(pos) is Tile tile && tile.colliderType != Tile.ColliderType.None) return true;
        }
        return false;
    }

    private static int Heuristic(Vector2Int a, Vector2Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);
        return 10 * Mathf.Max(dx, dy) + 4 * Mathf.Min(dx, dy);
    }

    private static Vector2Int ToCell(Tilemap grid, Vector2 world)
    {
        Vector3Int cell = grid.WorldToCell(world);
        return new Vector2Int(cell.x, cell.y);
    }

    private static Vector2 CellCenter(Tilemap grid, Vector2Int cell)
    {
        Vector3 world = grid.GetCellCenterWorld(new Vector3Int(cell.x, cell.y, 0));
        return world;
    }

    private static List<Vector2> ReconstructPath(Tilemap grid, Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int current, Vector2 endWorld)
    {
        var path = new List<Vector2>();
        while (cameFrom.ContainsKey(current))
        {
            path.Add(CellCenter(grid, current));
            current = cameFrom[current];
        }
        path.Reverse();
        if (path.Count > 0)
        {
            path[path.Count - 1] = endWorld;
        }
        return path;
    }
}
