using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// La matemática compartida del modo cuadrícula (ver `GridMovementMode`): a qué
/// centro de celda pertenece una posición, si un paso en una dirección está
/// libre, y cómo recortar una dirección cualquiera a los rieles.
///
/// POR QUÉ UN SOLO LUGAR. El jugador y los enemigos llegan a los rieles por
/// caminos distintos —el jugador desde las teclas, los enemigos desde el
/// camino que ya les calculó el A*— pero las reglas de la cuadrícula tienen que
/// ser las MISMAS para los dos, o el jugador va a poder meterse en huecos
/// diagonales por los que un enemigo no puede seguirlo (y al revés). Esto es
/// esa regla, escrita una vez.
///
/// LO BARATO QUE SALIÓ ESTO ES PORQUE EL JUEGO YA ERA UNA GRILLA. La celda mide
/// exactamente 1 unidad de mundo, el A* ya devuelve CENTROS DE CELDA como
/// waypoints (ver `GridPathfinder`, `path.Add(CellCenter(...))`) y ya prohíbe
/// cortar esquinas en diagonal. O sea que los enemigos ya caminaban de centro a
/// centro: lo único que los sacaba del riel era la fuerza de separación, la
/// tolerancia de waypoint y el zigzag de la Rata.
///
/// LOS HUECOS NO BLOQUEAN, y es deliberado. Para el pathfinding un hueco es
/// pared (los enemigos no se tiran adentro), pero el jugador SÍ tiene que poder
/// caminar hacia uno y caerse — es una de las formas de morir del juego, y
/// encima el gato liberado te rescata justo de eso (ver `TrappedCat.
/// TryHoleRescue`). Por eso los tilemaps de acá son solo paredes y objetos.
/// </summary>
public static class GridRails
{
    /// <summary>Cuánto tiene que faltar en un eje para considerarlo "ya
    /// alineado" al recortar una dirección a los rieles.
    ///
    /// No puede ser cero: un cuerpo empujado queda a milésimas del riel y, con
    /// tolerancia cero, pasaría la vida corrigiendo ese resto en vez de
    /// avanzar. Con esto, una desviación más chica que una décima de celda se
    /// perdona y el movimiento sale limpio.</summary>
    private const float AxisTolerance = 0.08f;

    private static Tilemap[] blocking;
    private static Tilemap[] safe;

    /// <summary>Paredes y objetos; los huecos NO (ver el comentario de la
    /// clase). Se buscan por nombre una sola vez y se vuelven a buscar si la
    /// escena se recargó — un Tilemap destruido compara igual a null, que es el
    /// mismo truco que usa `PickupBase.EnsureScatterTilemaps`.</summary>
    private static Tilemap[] BlockingTilemaps
    {
        get
        {
            if (blocking != null && blocking[0] != null) return blocking;

            GameObject wallsObj = GameObject.Find("Tilemap");
            Tilemap walls = wallsObj != null ? wallsObj.GetComponent<Tilemap>() : null;
            if (walls == null) return null;

            GameObject objectsObj = GameObject.Find("Objects");
            Tilemap objects = objectsObj != null ? objectsObj.GetComponent<Tilemap>() : null;

            blocking = new[] { walls, objects };
            return blocking;
        }
    }

    /// <summary>Paredes, objetos Y HUECOS. Es el conjunto para RESCATAR a un
    /// cuerpo que quedó en un lugar imposible: ahí no alcanza con sacarlo de la
    /// pared, también hay que no dejarlo encima de un hueco — un rescate que te
    /// deposita en un pozo no es un rescate.
    ///
    /// Es a propósito distinto de `BlockingTilemaps`, que SÍ deja pisar huecos
    /// porque caerse es una forma legítima de moverse (ver el comentario de la
    /// clase).</summary>
    private static Tilemap[] SafeTilemaps
    {
        get
        {
            if (safe != null && safe[0] != null) return safe;

            Tilemap[] maps = BlockingTilemaps;
            if (maps == null) return null;

            GameObject holesObj = GameObject.Find("Tilemap - Holes");
            Tilemap holes = holesObj != null ? holesObj.GetComponent<Tilemap>() : null;

            safe = new[] { maps[0], maps[1], holes };
            return safe;
        }
    }

    /// <summary>Si en esa posición se puede estar parado (ni pared, ni objeto,
    /// ni cofre, ni barricada). Los huecos SÍ cuentan como parados: ver el
    /// comentario de la clase.</summary>
    public static bool IsCellFree(Vector2 world)
    {
        Tilemap[] maps = BlockingTilemaps;
        if (maps == null) return true;

        return GridPathfinder.IsWalkableWorld(world, maps);
    }

    /// <summary>Si en esa posición se puede estar parado SIN CAERSE.
    ///
    /// Es `IsCellFree` contando ADEMAS los huecos como ocupados, y la
    /// diferencia entre las dos no es un detalle: `IsCellFree` deja pisar
    /// huecos a proposito, porque caerse es una forma legitima de moverse (ver
    /// el comentario de la clase). Eso vale para un paso que el jugador PIDIO.
    ///
    /// No vale para un movimiento que el juego decide solo. Si algo lo dejo
    /// descolocado encima de un pozo, llevarlo al centro de esa celda no es
    /// reencuadrarlo: es tirarlo adentro. Para eso esta esta pregunta — la usa
    /// `PlayerController` antes de reencuadrar.</summary>
    public static bool IsCellSafe(Vector2 world)
    {
        Tilemap[] maps = SafeTilemaps;
        if (maps == null) return true;

        return GridPathfinder.IsWalkableWorld(world, maps);
    }

    /// <summary>Si ese punto cae DENTRO del nivel.
    ///
    /// ES OTRA PREGUNTA QUE "SE PUEDE PISAR", y hay que hacer las dos.
    /// `IsCellFree` e `IsCellSafe` solo miran si algo BLOQUEA, y afuera del
    /// mapa no hay tiles: no hay nada que bloquee, asi que las dos contestan
    /// que si. Un vortice pegado al borde empujaba el respawn para afuera y
    /// todos los filtros lo dejaban pasar.</summary>
    public static bool IsInsideMap(Vector2 world)
    {
        Tilemap[] maps = BlockingTilemaps;
        if (maps == null || maps.Length == 0 || maps[0] == null) return true;

        return maps[0].cellBounds.Contains(maps[0].WorldToCell(world));
    }

    /// <summary>El centro de la celda pisable más cercana, sin huecos. Para
    /// sacar a un cuerpo de un lugar imposible — es el mismo rescate que ya
    /// usan `GoblinAI` (para un goblin que el Vórtice dejó fuera del piso) y
    /// `HoleFallHazard` (para no reaparecer dentro del mismo pozo).</summary>
    public static Vector2 NearestSafeCellCenter(Vector2 world)
    {
        Tilemap[] maps = SafeTilemaps;
        if (maps == null) return world;

        // ============ EL RADIO ERA 8, Y 8 NO ALCANZABA ============
        //
        // `FindNearestWalkable` busca en anillos y DEVUELVE EL PUNTO TAL CUAL
        // si no encuentra nada: un fallo mudo. Con radio 8, a un cuerpo que
        // quedo a mas de ocho celdas del piso —el caso del Vortice que
        // empujaba el respawn fuera del mapa— se le devolvia la posicion
        // imposible como si fuera buena, y ahi reaparecia.
        //
        // Subirlo no cuesta nada en el caso normal: la busqueda corta en el
        // PRIMER anillo con piso, asi que un cuerpo apenas descolocado sigue
        // resolviendose en uno o dos anillos. El radio grande solo se paga
        // cuando de verdad hace falta, que es una vez por muerte rara.
        //
        // Y teletransportar lejos es el mal menor: lo contrario es dejar a
        // alguien fuera del mapa, que no se arregla jugando.
        return GridPathfinder.FindNearestWalkable(world, maps, 40);
    }

    /// <summary>Ruta segura para un movimiento automático dentro del gameplay,
    /// usando la misma grilla y las mismas reglas de obstáculos que la IA.</summary>
    public static List<Vector2> FindSafePath(Vector2 start, Vector2 target)
    {
        Tilemap[] maps = SafeTilemaps;
        return GridPathfinder.FindPath(start, target, maps, avoidHazards: true);
    }

    /// <summary>False si todavía no hay grilla con la que trabajar (una escena
    /// sin nivel generado, el techo del tutorial antes de que exista el
    /// tilemap). Quien pregunte tiene que caer en movimiento libre: un modo de
    /// juego a medias es peor que el modo de siempre.</summary>
    public static bool Ready => BlockingTilemaps != null;

    /// <summary>Cuánto mide una cuadrícula en unidades de mundo.
    ///
    /// SE LE PREGUNTA A LA GRILLA, no se escribe el número: la distancia entre
    /// los centros de dos celdas vecinas ES el tamaño de la celda, ya con la
    /// escala del tilemap aplicada. Así, cualquier distancia escrita en
    /// cuadrículas —como las seis que `VortexEffect` deja libres al revivir—
    /// sigue significando lo mismo si alguien reescala el nivel.
    ///
    /// Sin grilla devuelve 1, que es el valor con el que el juego se dibujó.</summary>
    public static float CellWorldSize
    {
        get
        {
            Tilemap[] maps = BlockingTilemaps;
            if (maps == null || maps.Length == 0 || maps[0] == null) return 1f;

            Vector3Int origin = maps[0].WorldToCell(Vector3.zero);
            float size = Vector3.Distance(
                maps[0].GetCellCenterWorld(origin),
                maps[0].GetCellCenterWorld(origin + Vector3Int.right));

            return size > 0.0001f ? size : 1f;
        }
    }

    /// <summary>El centro de la celda que contiene esta posición.</summary>
    public static Vector2 CellCenter(Vector2 world)
    {
        Tilemap[] maps = BlockingTilemaps;
        if (maps == null) return world;

        return maps[0].GetCellCenterWorld(maps[0].WorldToCell(world));
    }

    /// <summary>El centro de la celda vecina en esa dirección, SI se puede dar
    /// ese paso. False si hay pared, objeto, cofre o barricada en el camino.
    ///
    /// LAS DIAGONALES NO CORTAN ESQUINAS: para cruzar en diagonal exige que las
    /// dos celdas rectas de al lado estén libres también. Es exactamente la
    /// misma regla que ya aplica el A* (`GridPathfinder`, los chequeos `sideA`
    /// y `sideB`), y tiene que ser la misma o el jugador podría atravesar el
    /// vértice entre dos paredes por donde ningún enemigo puede seguirlo.</summary>
    public static bool TryGetStep(Vector2 fromWorld, Vector2Int dir, out Vector2 targetCenter)
    {
        targetCenter = fromWorld;

        Tilemap[] maps = BlockingTilemaps;
        if (maps == null || (dir.x == 0 && dir.y == 0)) return false;

        Tilemap grid = maps[0];
        Vector3Int cell = grid.WorldToCell(fromWorld);

        Vector3Int target = new Vector3Int(cell.x + dir.x, cell.y + dir.y, cell.z);
        if (!IsFree(grid, maps, target)) return false;

        if (dir.x != 0 && dir.y != 0)
        {
            if (!IsFree(grid, maps, new Vector3Int(cell.x + dir.x, cell.y, cell.z))) return false;
            if (!IsFree(grid, maps, new Vector3Int(cell.x, cell.y + dir.y, cell.z))) return false;
        }

        targetCenter = grid.GetCellCenterWorld(target);
        return true;
    }

    private static bool IsFree(Tilemap grid, Tilemap[] maps, Vector3Int cell)
    {
        // Se delega en `GridPathfinder` y no se mira el tilemap a mano para que
        // "libre" signifique lo MISMO que para el pathfinding: ahí adentro
        // también se consultan los Cofres/Cajas/Estantes (`DynamicObstacles`) y
        // las Barricadas colocadas, que no son tiles y por lo tanto no
        // aparecerían mirando solo el tilemap.
        return GridPathfinder.IsWalkableWorld(grid.GetCellCenterWorld(cell), maps);
    }

    /// <summary>Recorta una dirección cualquiera a los rieles: un eje, o una
    /// diagonal exacta.
    ///
    /// La usan los enemigos sobre lo que les queda para llegar a su próximo
    /// waypoint. La regla es "primero el eje al que le falta más, y diagonal
    /// solo cuando le falta lo mismo a los dos", y eso hace dos cosas de una:
    /// un paso diagonal del A* (al que le falta lo mismo en los dos ejes) sale
    /// como diagonal, y un cuerpo al que un empujón sacó de la línea vuelve a
    /// ella solo, porque el eje desviado es el que menos le falta y se corrige
    /// al final.
    ///
    /// Devuelve `Vector2.zero` si ya está encima del objetivo. Eso importa:
    /// `Mathf.Sign(0)` en Unity devuelve 1, así que un signo ingenuo haría
    /// que un cuerpo ya llegado se fuera caminando hacia arriba para
    /// siempre.</summary>
    public static Vector2 RailDirection(Vector2 delta)
    {
        float ax = Mathf.Abs(delta.x);
        float ay = Mathf.Abs(delta.y);

        if (ax <= AxisTolerance && ay <= AxisTolerance) return Vector2.zero;
        if (ax <= AxisTolerance) return new Vector2(0f, Sign(delta.y));
        if (ay <= AxisTolerance) return new Vector2(Sign(delta.x), 0f);

        if (Mathf.Abs(ax - ay) <= AxisTolerance)
        {
            return new Vector2(Sign(delta.x), Sign(delta.y)).normalized;
        }

        return ax > ay ? new Vector2(Sign(delta.x), 0f) : new Vector2(0f, Sign(delta.y));
    }

    /// <summary>Redondea una dirección cualquiera a la más parecida de las
    /// OCHO de la cuadrícula (las cuatro rectas y las cuatro diagonales).
    ///
    /// Es la hermana de `RailDirection` para cuando lo que hay no es "lo que
    /// falta para llegar" sino una dirección ya decidida que viene de otro
    /// lado. Hoy la usa la separación entre enemigos (ver
    /// `GoblinAI.MoveAlongPath`): el empujón que los aparta sale en cualquier
    /// ángulo, y esto lo devuelve a los rieles sin perder hacia dónde
    /// apuntaba.
    ///
    /// Redondear al múltiplo de 45° más cercano y no elegir el eje dominante
    /// es lo que hace que las diagonales salgan: con `RailDirection`, una
    /// dirección que no fuera casi exactamente diagonal se aplastaría contra
    /// un eje, y los enemigos solo podrían esquivarse en cruz.</summary>
    public static Vector2 SnapDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.0001f) return Vector2.zero;

        float degrees = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        float snapped = Mathf.Round(degrees / 45f) * 45f * Mathf.Deg2Rad;

        return new Vector2(Mathf.Cos(snapped), Mathf.Sin(snapped));
    }

    /// <summary>Signo que SÍ devuelve cero para cero, a diferencia de
    /// `Mathf.Sign`.</summary>
    private static float Sign(float value)
    {
        if (value > 0.0001f) return 1f;
        return value < -0.0001f ? -1f : 0f;
    }
}
