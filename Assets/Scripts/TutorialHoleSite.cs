using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Donde puede caer el meteorito que abre la salida del tutorial.
///
/// ====================== ANTES ERA UNA CELDA FIJA ======================
///
/// `RooftopTutorial.Closing` calculaba el sitio con una resta:
/// `roofCenter.y - 3`. Eso tenia dos problemas. El primero es que el final del
/// tutorial era identico todas las veces. El segundo es peor: nadie
/// comprobaba que ahi no hubiera NADA. Si el jugador, el gato, el Centro o un
/// goblin aliado estaban parados en esa celda —y es una celda a tres pasos de
/// donde transcurre toda la charla— el agujero se abria debajo de ellos.
///
/// ====================== SE PREGUNTA DOS VECES ======================
///
/// Elegir un sitio seguro y abrir el agujero no pasan en el mismo instante:
/// entre medio hay el viaje de camara, el aviso y la caida, que son casi dos
/// segundos en los que todos los cuerpos del techo se pueden mover. Un sitio
/// que estaba libre al elegirlo puede tener al gato encima al impactar.
///
/// Por eso `IsSafe` es publica y se llama DOS veces: una al elegir y otra
/// pegada al impacto. Y por eso es la MISMA funcion las dos veces — dos
/// comprobaciones escritas por separado son dos comprobaciones que se
/// desincronizan en cuanto alguien agregue una condicion a una sola.
///
/// ====================== EL JUEZ DEL PISO ES EL DE SIEMPRE ======================
///
/// Que una celda sea piso valido lo contesta `GridPathfinder.IsWalkableWorld`,
/// el mismo que usan el pathfinding, los rieles y los spawns. No se miran las
/// medidas del techo ni se recalcula su rectangulo: el terreno ya sabe donde
/// termina, y una segunda forma de preguntarlo es una segunda forma de
/// equivocarse. (`RooftopTutorial` recibe `boundaryWidth`/`boundaryHeight`,
/// pero son las del RECTANGULO ENTERO del nivel y no las del techo, asi que no
/// servirian para esto aunque se usaran.)
/// </summary>
public static class TutorialHoleSite
{
    /// <summary>Las celdas del agujero, una vez abierto. Vacio hasta que el
    /// meteorito cae.
    ///
    /// ====================== ESTE HUECO SIGNIFICA OTRA COSA ======================
    ///
    /// Reporte: "cuando player empuja al centro por el hueco para pasar al
    /// nivel 1 (...) detecta como si murio por caida de hueco, pero para este
    /// hueco en particular no deberia; el centro lo espera abajo vivo y con
    /// pulso animado".
    ///
    /// Es el mismo problema que ya resolvio `ExitHole` para los pisos de
    /// verdad: para el juego un hueco es un hueco —mismo tile, mismo tilemap,
    /// misma caida— y lo que cambia no esta dibujado. El del tutorial no entra
    /// en aquel registro porque no lo talla el generador de pasillos sino el
    /// meteorito, asi que lleva el suyo.
    ///
    /// LO ANOTA QUIEN LO ABRE y no quien lo pregunta: `RooftopProps.BuildHole`,
    /// en el mismo momento en que lo talla. Asi no hay forma de que exista un
    /// agujero sin anotar.</summary>
    private static readonly HashSet<Vector2Int> opened = new HashSet<Vector2Int>();

    /// <summary>Anota el agujero recien abierto. `bottomLeft` es la misma
    /// esquina que recibe `CarveTutorialExitHole`, y la huella es la de este
    /// archivo: la zona que se comprueba, la que se abre y la que se anota son
    /// la misma por construccion.</summary>
    public static void Opened(Vector2Int bottomLeft)
    {
        opened.Clear();

        for (int x = 0; x < FootprintWidth; x++)
        {
            for (int y = 0; y < FootprintHeight; y++)
            {
                opened.Add(new Vector2Int(bottomLeft.x + x, bottomLeft.y + y));
            }
        }
    }

    /// <summary>Si esa celda es la bajada al nivel 1.
    ///
    /// LAS CUATRO CELDAS CUENTAN, ceja incluida: el Centro empujado contra el
    /// borde de arriba se cae igual, y para el jugador eso fue acertar.</summary>
    public static bool IsTheWayDown(Vector3Int cell)
    {
        return opened.Count > 0 && opened.Contains(new Vector2Int(cell.x, cell.y));
    }

    /// <summary>Al salir del techo el agujero deja de existir. Sin esto, las
    /// celdas del tutorial seguirian marcadas en el nivel 1 — y ahi son un
    /// agujero cualquiera del mapa.</summary>
    public static void Forget()
    {
        opened.Clear();
    }

    /// <summary>El agujero mide 2x2 — una fila de ceja arriba y una de hueco
    /// abajo. Sale de `ProceduralLevelGenerator.CarveTutorialExitHole`, que es
    /// quien lo talla, y esta aca para que la zona que se comprueba y la zona
    /// que se abre sean la misma por construccion.</summary>
    public const int FootprintWidth = 2;
    public const int FootprintHeight = 2;

    /// <summary>Cuantas celdas libres tiene que haber entre el agujero y un
    /// hueco de aparicion de enemigos. Una, que es lo pedido.
    ///
    /// Importa que sea una separacion y no solo "que no se toquen": dos huecos
    /// pegados se leen como un solo hueco grande, y el del tutorial tiene que
    /// distinguirse de los de escalera porque significan cosas distintas —
    /// por uno se baja, por los otros suben refuerzos.</summary>
    public const int LadderClearanceCells = 1;

    /// <summary>A que distancia de un cuerpo deja de ser seguro abrir el
    /// agujero, en unidades de mundo.
    ///
    /// Se mide del cuerpo al CENTRO del agujero y es algo mas que el radio del
    /// agujero (1 celda) para que tampoco se abra rozandolo: un gato parado en
    /// el borde exacto del pozo se lee como un gato que se esta por caer.</summary>
    private const float OccupantClearance = 2.2f;

    /// <summary>Hasta donde se busca, en celdas desde el centro del techo. El
    /// techo mide 17x13 (ver `ProceduralLevelGenerator.RooftopWidth`), asi que
    /// con 9 se barre entero y de sobra — lo que sobra lo descarta solo el
    /// juez del piso.</summary>
    private const int SearchRadius = 9;

    /// <summary>Busca un sitio seguro. False si no hay ninguno, y en ese caso
    /// NO hay que abrir el agujero: ver el comentario de quien la llama.
    ///
    /// Los candidatos se barajan en vez de recorrerse en orden. Es lo que hace
    /// que el final del tutorial no sea siempre el mismo: en orden, la primera
    /// celda valida seria siempre la misma esquina.</summary>
    public static bool TryPick(Vector2Int roofCenter, out Vector2Int bottomLeft)
    {
        List<Vector2Int> candidates = new List<Vector2Int>();

        for (int dx = -SearchRadius; dx <= SearchRadius; dx++)
        {
            for (int dy = -SearchRadius; dy <= SearchRadius; dy++)
            {
                candidates.Add(new Vector2Int(roofCenter.x + dx, roofCenter.y + dy));
            }
        }

        // Barajado de Fisher-Yates sobre la lista entera, y no "sortear uno y
        // reintentar": sorteando se puede repetir el mismo candidato malo
        // muchas veces y no hay forma de saber cuando se probaron todos.
        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);

            Vector2Int swap = candidates[i];
            candidates[i] = candidates[j];
            candidates[j] = swap;
        }

        for (int i = 0; i < candidates.Count; i++)
        {
            if (!IsSafe(candidates[i])) continue;

            bottomLeft = candidates[i];
            return true;
        }

        bottomLeft = roofCenter;
        return false;
    }

    /// <summary>Si en este momento se puede abrir el agujero ahi.
    ///
    /// Se llama al elegir Y pegada al impacto. Ver el comentario de la clase.
    /// </summary>
    public static bool IsSafe(Vector2Int bottomLeft)
    {
        return IsGroundClear(bottomLeft)
            && IsAwayFromLadders(bottomLeft)
            && IsAwayFromOccupants(bottomLeft);
    }

    /// <summary>El centro del agujero en coordenadas de mundo. Lo necesitan el
    /// aviso y el meteorito, y tambien las cuentas de distancia de aca
    /// abajo.</summary>
    public static Vector2 CenterOf(Vector2Int bottomLeft)
    {
        Vector2 corner = LavaTerrain.CellCenter(
            new Vector3Int(bottomLeft.x, bottomLeft.y, 0));

        return corner + new Vector2(0.5f, 0.5f);
    }

    /// <summary>Las cuatro celdas del agujero tienen que ser piso de verdad.
    ///
    /// Se pregunta por TODAS y no solo por la de abajo a la izquierda: el
    /// agujero ocupa 2x2, asi que una esquina contra una pared dejaria medio
    /// agujero dibujado encima de la pared.</summary>
    private static bool IsGroundClear(Vector2Int bottomLeft)
    {
        // SIN GRILLA NO SE APRUEBA NADA. `GridRails.IsCellSafe` devuelve true
        // cuando todavia no hay tilemaps con los que trabajar, y para su uso
        // normal eso es lo correcto (quien pregunta cae en movimiento libre).
        // Aca seria lo contrario de lo que hace falta: aprobaria el techo
        // entero, paredes incluidas. Preguntar por `Ready` primero hace que la
        // falta de datos se lea como "no se" y no como "si".
        if (!GridRails.Ready) return false;

        for (int x = 0; x < FootprintWidth; x++)
        {
            for (int y = 0; y < FootprintHeight; y++)
            {
                Vector2 world = LavaTerrain.CellCenter(
                    new Vector3Int(bottomLeft.x + x, bottomLeft.y + y, 0));

                if (!GridRails.IsCellSafe(world)) return false;
            }
        }

        return true;
    }

    /// <summary>Separacion con los huecos por los que aparecen enemigos.
    ///
    /// Se miden contra `LadderSpawns`, que es la lista de los huecos que de
    /// verdad escupen enemigos, y no contra el tilemap de huecos: el tilemap
    /// contestaria "hay un hueco" y la pregunta es "hay un hueco DE
    /// APARICION". Son dos cosas distintas y el tutorial tiene las dos.</summary>
    private static bool IsAwayFromLadders(Vector2Int bottomLeft)
    {
        List<Vector2> ladders = LadderSpawns.All;
        if (ladders == null) return true;

        for (int i = 0; i < ladders.Count; i++)
        {
            Vector3Int ladder = LavaTerrain.ToCell(ladders[i]);

            // Chebyshev contra CADA celda del agujero: basta con que una sola
            // quede pegada para que los dos huecos se lean como uno.
            for (int x = 0; x < FootprintWidth; x++)
            {
                for (int y = 0; y < FootprintHeight; y++)
                {
                    int dx = Mathf.Abs(ladder.x - (bottomLeft.x + x));
                    int dy = Mathf.Abs(ladder.y - (bottomLeft.y + y));

                    if (Mathf.Max(dx, dy) <= LadderClearanceCells) return false;
                }
            }
        }

        return true;
    }

    /// <summary>Que no haya nadie encima: ni el jugador, ni el Centro de
    /// Energia, ni ningun gato, ni el goblin aliado.
    ///
    /// EL ALIADO CUENTA Y LOS DEMAS GOBLINS NO, y es deliberado. Un enemigo
    /// debajo del meteorito es un enemigo con mala suerte; un aliado debajo del
    /// meteorito es el juego castigando al jugador por haberlo convertido. Y
    /// desde que existe el easter egg del goblin aliado (ver
    /// `TutorialProgress.AllyGoblinRescued`) seria ademas borrarle un secreto
    /// sin que el tuviera nada que ver.</summary>
    private static bool IsAwayFromOccupants(Vector2Int bottomLeft)
    {
        Vector2 center = CenterOf(bottomLeft);

        GameObject player = GameObject.FindWithTag("Player");
        if (IsTooClose(center, player)) return false;

        foreach (GameObject energyCenter in GameObject.FindGameObjectsWithTag("EnergyCenter"))
        {
            if (IsTooClose(center, energyCenter)) return false;
        }

        // Los dos tipos de gato que pueden existir: el guia del techo y los
        // gatos presos de los niveles. En el techo solo hay del primero, pero
        // preguntar por los dos cuesta lo mismo y no se rompe el dia que
        // alguien ponga un gato preso arriba.
        foreach (TutorialCat cat in Object.FindObjectsOfType<TutorialCat>())
        {
            if (IsTooClose(center, cat.gameObject)) return false;
        }

        foreach (TrappedCat cat in Object.FindObjectsOfType<TrappedCat>())
        {
            if (IsTooClose(center, cat.gameObject)) return false;
        }

        foreach (GoblinAI goblin in Object.FindObjectsOfType<GoblinAI>())
        {
            if (!goblin.IsConvertedAlly) continue;
            if (IsTooClose(center, goblin.gameObject)) return false;
        }

        return true;
    }

    private static bool IsTooClose(Vector2 center, GameObject who)
    {
        if (who == null || !who.activeInHierarchy) return false;

        return ((Vector2)who.transform.position - center).sqrMagnitude
            < OccupantClearance * OccupantClearance;
    }
}
