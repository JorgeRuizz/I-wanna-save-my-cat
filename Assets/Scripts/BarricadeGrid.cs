using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Registro de objetos bloqueantes que la IA puede romper para abrir una ruta:
/// Barricadas, Rejas y cajas de loot. Las cajas conservan además su entrada en
/// `DynamicObstacles`; `GridPathfinder` solo ignora esa celda en la búsqueda
/// ideal cuando este registro confirma un bloqueador activo. Así los cofres,
/// estantes, puertas y otros objetos dinámicos siguen siendo obstáculos
/// normales.
///
/// Estático como el resto de los registros de este juego — se reconstruye solo
/// (Barricadas en `Setup`, cajas al registrar su celda), sin reseteo manual.
/// </summary>
public static class BarricadeGrid
{
    private static readonly Dictionary<Vector2Int, IPathBlocker> cells = new Dictionary<Vector2Int, IPathBlocker>();

    /// <summary>Atajo para que el pathfinding se saltee TODO el trabajo extra
    /// de bloqueadores atacables cuando no hay ninguno colocado — así una
    /// partida sin ellos conserva el costo anterior.</summary>
    public static bool IsEmpty => cells.Count == 0;

    public static void Register(Vector2 worldPosition, Tilemap referenceGrid, IPathBlocker blocker)
    {
        if (referenceGrid == null || blocker == null) return;
        cells[ToCell(referenceGrid, worldPosition)] = blocker;
    }

    public static void Unregister(Vector2 worldPosition, Tilemap referenceGrid)
    {
        if (referenceGrid == null) return;
        cells.Remove(ToCell(referenceGrid, worldPosition));
    }

    public static void Unregister(Vector2 worldPosition, Tilemap referenceGrid, IPathBlocker expectedBlocker)
    {
        if (referenceGrid == null) return;
        Vector2Int cell = ToCell(referenceGrid, worldPosition);
        if (cells.TryGetValue(cell, out IPathBlocker current) && current == expectedBlocker)
            cells.Remove(cell);
    }

    public static bool IsBlocked(Vector2Int cell)
    {
        return cells.ContainsKey(cell);
    }

    /// <summary>True si la celda tiene un bloqueador vivo y efectivamente
    /// colocado. `GridPathfinder` usa esto para trazar el camino ideal a través
    /// de cajas/barricadas atacables sin ignorar otros DynamicObstacles.</summary>
    public static bool HasActiveBlocker(Vector2Int cell)
    {
        if (!cells.TryGetValue(cell, out IPathBlocker blocker) || blocker == null)
            return false;

        MonoBehaviour behaviour = blocker as MonoBehaviour;
        return behaviour != null && blocker.IsPlaced && !blocker.IsBroken;
    }

    /// <summary>El primer bloqueador (entero y colocado) que pisa un camino ya
    /// trazado — usado por `GoblinAI` para saber CUÁL barrera es la que le
    /// tapa el camino ideal, así ataca esa y no cualquiera "más cercana" que
    /// quizás ni estorba.</summary>
    public static IPathBlocker FirstOnPath(List<Vector2> path, Tilemap referenceGrid)
    {
        if (path == null || referenceGrid == null) return null;

        foreach (Vector2 point in path)
        {
            Vector2Int cell = ToCell(referenceGrid, point);

            if (HasActiveBlocker(cell) && cells.TryGetValue(cell, out IPathBlocker blocker))
            {
                return blocker;
            }
        }

        return null;
    }

    /// <summary>Corta un camino en el punto donde toca la celda del bloqueador
    /// — devuelve una copia que termina JUSTO en ese objeto (incluido), para
    /// que un goblin que va a atacarla camine hasta ella y se pare ahí, sin
    /// seguir de largo hacia waypoints que están del otro lado (a los que no
    /// puede llegar de todos modos). Si la barrera no aparece en el camino
    /// (no debería), devuelve el camino tal cual.</summary>
    public static List<Vector2> TruncateAtBarricade(List<Vector2> path, IPathBlocker blocker, Tilemap referenceGrid)
    {
        if (path == null || blocker == null || referenceGrid == null) return path;

        // SE CORTA EN LA PRIMERA CELDA QUE SEA DE ESE BLOQUEADOR, no en la celda
        // donde esta su transform. Para una Barricada da lo mismo —ocupa una
        // sola celda— pero una Reja de Hierro ocupa toda una fila con UN solo
        // componente en una punta: buscando su transform, el enemigo caminaria
        // hasta esa punta en vez de hasta el tramo de reja que de verdad le
        // tapa el paso.
        for (int i = 0; i < path.Count; i++)
        {
            Vector2Int cell = ToCell(referenceGrid, path[i]);

            if (cells.TryGetValue(cell, out IPathBlocker atCell) && atCell == blocker)
            {
                return path.GetRange(0, i + 1);
            }
        }

        return path;
    }

    private static Vector2Int ToCell(Tilemap grid, Vector2 world)
    {
        Vector3Int cell = grid.WorldToCell(world);
        return new Vector2Int(cell.x, cell.y);
    }
}
