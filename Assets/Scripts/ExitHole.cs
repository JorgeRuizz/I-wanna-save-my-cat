using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Qué celdas del hueco al fondo del pasillo de salida son LA BAJADA al piso
/// siguiente, y no una forma de morir.
///
/// POR QUÉ HACE FALTA UN REGISTRO Y NO ALCANZA CON MIRAR EL TILEMAP. Para el
/// juego, un hueco es un hueco: el mismo tile, el mismo tilemap, la misma caída.
/// Lo que cambia no está dibujado — está en QUÉ hueco es. Así que alguien tiene
/// que anotarlo, y ese alguien es el generador cuando lo talla (ver
/// `ProceduralLevelGenerator.CarveLevelExitHole`).
///
/// Es el mismo patrón que `SnowField` y `HazardGrid`: celdas en un estático, con
/// el Tilemap de referencia para convertir mundo a celda. Y por el mismo motivo
/// que esos dos — quien pregunta lo hace cada cuadro y desde varios lados, así
/// que tiene que costar una consulta de diccionario y no un barrido de escena.
///
/// SOLO EL JUGADOR SE BENEFICIA. Un enemigo empujado a este hueco se muere igual
/// que en cualquier otro sin escalera (ver `EnemyHoleFall`), y está bien que así
/// sea: la bajada es del jugador, no una puerta que las hordas puedan usar.
/// </summary>
public static class ExitHole
{
    private static readonly HashSet<Vector2Int> cells = new HashSet<Vector2Int>();

    /// <summary>El centro de la ULTIMA celda de la escalera: adonde camina el
    /// jugador mientras baja (ver `HoleFallHazard`).
    ///
    /// Lo guarda el generador al tallar, porque es el unico que sabe hacia donde
    /// corre el pasillo. Deducirlo despues seria adivinar: desde una celda
    /// cualquiera del hueco no hay forma de saber cual de sus vecinas es "mas
    /// adentro".</summary>
    public static Vector2 DescentEnd { get; private set; }

    public static bool HasDescent { get; private set; }

    public static void Register(Vector3Int cell)
    {
        cells.Add(new Vector2Int(cell.x, cell.y));
    }

    public static void SetDescentEnd(Vector2 worldPosition)
    {
        DescentEnd = worldPosition;
        HasDescent = true;
    }

    /// <summary>Se limpia al generar cada nivel. Si no, las celdas del piso
    /// anterior seguirían marcadas como salida en el piso nuevo — y como los
    /// pasillos se tallan en lugares distintos cada vez, eso sería un agujero
    /// cualquiera del mapa convertido en pasaje al nivel siguiente.</summary>
    public static void ClearAll()
    {
        cells.Clear();
        HasDescent = false;
    }

    /// <summary>Se pregunta por CELDA y no por posición de mundo porque el
    /// único que consulta —`HoleFallHazard`— ya resolvió la celda para saber que
    /// estaba sobre un hueco. Pedirle la posición y volver a convertirla sería
    /// hacer dos veces el mismo trabajo, y encima con la posibilidad de que las
    /// dos conversiones no coincidan.</summary>
    public static bool IsExit(Vector3Int cell)
    {
        return cells.Count > 0 && cells.Contains(new Vector2Int(cell.x, cell.y));
    }

    /// <summary>Cuántas celdas tiene la bajada. Lo mira el generador para
    /// decidir si hace falta el trigger de respaldo al fondo del pasillo (ver
    /// `SpawnExitTrigger`): con hueco tallado, la bajada ES el hueco; sin él,
    /// el pasillo necesita su trigger invisible de siempre o el nivel se queda
    /// sin salida.</summary>
    public static int Count { get { return cells.Count; } }
}
