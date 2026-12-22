using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Celdas donde hay una trampa de Pinchos activa — puesta a mano en el
/// nivel, soltada por la habilidad "Trampas al Morir", o comprada y
/// colocada por el jugador (`SpikeTrapPlacer`). Se registra CUALQUIER
/// `Spike`, sin importar si "Only Damage Goblins" está tildado o no —
/// en los dos casos puede llegar a lastimar a un enemigo que camine encima.
///
/// A diferencia de una Barricada (`BarricadeGrid`, bloqueo duro — hay que
/// romperla para pasar), una trampa NO bloquea el paso físicamente:
/// `GridPathfinder` la sigue tratando como caminable, pero le suma un costo
/// extra bien alto a esa celda (`GridPathfinder.HazardStepPenalty`) — así el
/// A* prefiere cualquier rodeo razonable antes que cruzarla, y solo la cruza
/// cuando de verdad es el único camino posible hacia el objetivo (mismo
/// espíritu que "romper una Barricada solo si no hay ninguna otra forma",
/// pero acá el enemigo SÍ puede terminar caminando encima si no le queda
/// otra, a diferencia de una barrera que primero hay que destruir).
/// </summary>
public static class HazardGrid
{
    private static readonly Dictionary<Vector2Int, int> cells = new Dictionary<Vector2Int, int>();

    public static void Register(Vector2Int cell)
    {
        cells.TryGetValue(cell, out int count);
        cells[cell] = count + 1;
    }

    public static void Unregister(Vector2Int cell)
    {
        if (!cells.TryGetValue(cell, out int count)) return;
        if (count == 1) cells.Remove(cell);
        else cells[cell] = count - 1;
    }

    public static bool IsHazardous(Vector2Int cell) => cells.ContainsKey(cell);
}
