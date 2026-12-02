using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Celdas de la grilla ocupadas por objetos sueltos que SÍ bloquean el paso
/// pero NO son parte de ningún Tilemap (Cofre, Caja Rompible, Estante de
/// Libros — ver `LootDropperBase` — y rocas procedurales, ver
/// `ProceduralLevelGenerator`)
/// — sin esto, `GridPathfinder` no tenía ninguna forma de saber que esos
/// lugares estaban ocupados (solo mira los Tilemaps de paredes/objetos/
/// huecos), así que los goblins trazaban caminos derecho A TRAVÉS de un
/// cofre o una caja y se quedaban atorados contra su collider de verdad al
/// intentar caminar por ahí.
///
/// Estático a propósito (como `CrateProgress`/`ChestProgress`): sobrevive
/// recargas de escena; cada sistema reconstruye sus registros al generar el
/// mapa o recrear sus objetos, y quita las celdas de instancias destruidas.
/// </summary>
public static class DynamicObstacles
{
    private static readonly HashSet<Vector2Int> blockedCells = new HashSet<Vector2Int>();

    public static void Register(Vector2 worldPosition, Tilemap referenceGrid)
    {
        if (referenceGrid == null) return;
        blockedCells.Add(ToCell(referenceGrid, worldPosition));
    }

    /// <summary>Registra una celda que ya está expresada en coordenadas de
    /// grilla. Lo usan objetos que ocupan varias celdas y conocen su huella
    /// exacta, como las jaulas de dos casillas.</summary>
    public static void RegisterCell(Vector2Int cell)
    {
        blockedCells.Add(cell);
    }

    public static void Unregister(Vector2 worldPosition, Tilemap referenceGrid)
    {
        if (referenceGrid == null) return;
        blockedCells.Remove(ToCell(referenceGrid, worldPosition));
    }

    /// <summary>Desregistra una celda que ya está expresada en coordenadas de
    /// grilla. Lo usa el generador para limpiar las rocas del mapa anterior,
    /// incluso después de que el Tilemap de esa escena haya sido destruido.</summary>
    public static void UnregisterCell(Vector2Int cell)
    {
        blockedCells.Remove(cell);
    }

    public static bool IsBlocked(Vector2Int cell)
    {
        return blockedCells.Contains(cell);
    }

    private static Vector2Int ToCell(Tilemap grid, Vector2 world)
    {
        Vector3Int cell = grid.WorldToCell(world);
        return new Vector2Int(cell.x, cell.y);
    }
}
