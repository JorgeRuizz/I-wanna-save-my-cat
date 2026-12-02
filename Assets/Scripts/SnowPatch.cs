using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Qué celdas del mapa tienen nieve encima y cuánto resbalan — mismo patrón
/// que `HazardGrid` (celdas en un estático, convertidas con el Tilemap de
/// referencia del nivel) y por el mismo motivo: durante una tormenta puede
/// haber cientos de parches a la vez, y preguntarle a cada uno con un
/// collider sería carísimo. Acá el jugador resuelve "¿estoy sobre nieve?" con
/// una sola consulta de diccionario por cuadro (ver
/// `PlayerController.FixedUpdate`).
///
/// Guarda el factor de resbalón y no solo "hay nieve o no" porque los tres
/// estados de la nieve resbalan distinto (ver `SnowPatch`).
/// </summary>
public static class SnowField
{
    private static readonly Dictionary<Vector2Int, float> cells = new Dictionary<Vector2Int, float>();
    private static Tilemap referenceGrid;

    /// <summary>El Tilemap con el que se convierte mundo a celda. Lo setea la
    /// tormenta al empezar; si nunca se seteó, todas las consultas devuelven
    /// "sin nieve" en vez de arriesgar una conversión con el Grid equivocado.</summary>
    public static void SetReferenceGrid(Tilemap grid)
    {
        if (grid != null) referenceGrid = grid;
    }

    /// <summary>True si esa celda todavía no tiene nieve — lo usa la bola al
    /// caer para respetar "una bola por recuadro".</summary>
    public static bool IsFree(Vector2 worldPosition)
    {
        if (referenceGrid == null) return false;
        return !cells.ContainsKey(ToCell(worldPosition));
    }

    /// <summary>True si esa celda TIENE nieve encima.
    ///
    /// NO ES `!IsFree`, y la diferencia importa. `IsFree` existe para la bola
    /// que cae buscando donde aterrizar, y sin grilla de referencia contesta
    /// "no esta libre" porque es la respuesta prudente para ella. Negar eso da
    /// "tiene nieve", asi que en un nivel donde nunca nevo —o sea, en casi
    /// todos— el mapa entero figuraba cubierto.
    ///
    /// Ese error ya estaba cobrandose cosas: los Cofres mostraban "Cubierto de
    /// nieve" sin nieve, y la caja del tutorial quedo invulnerable y no habia
    /// forma de romperla. Sin tormenta no hay nieve, que es lo que esta
    /// contesta.</summary>
    public static bool HasSnow(Vector2 worldPosition)
    {
        if (referenceGrid == null || cells.Count == 0) return false;

        return cells.ContainsKey(ToCell(worldPosition));
    }

    public static void Register(Vector2 worldPosition, float slip)
    {
        if (referenceGrid == null) return;
        cells[ToCell(worldPosition)] = slip;
    }

    public static void Unregister(Vector2 worldPosition)
    {
        if (referenceGrid == null) return;
        cells.Remove(ToCell(worldPosition));
    }

    /// <summary>Cuánto resbala el piso en ese punto: 0 si no hay nieve, hasta
    /// 1 si es nieve bien sólida.</summary>
    public static float GetSlip(Vector2 worldPosition)
    {
        if (referenceGrid == null || cells.Count == 0) return 0f;

        return cells.TryGetValue(ToCell(worldPosition), out float slip) ? slip : 0f;
    }

    /// <summary>Borra TODA la nieve de golpe — para recargar el nivel o
    /// empezar de nuevo. Sin esto, un estático con celdas de la partida
    /// anterior dejaría al jugador resbalando sobre nieve que ya no existe.</summary>
    public static void ClearAll()
    {
        cells.Clear();
    }

    private static Vector2Int ToCell(Vector2 world)
    {
        Vector3Int cell = referenceGrid.WorldToCell(world);
        return new Vector2Int(cell.x, cell.y);
    }
}

/// <summary>
/// Un parche de nieve posado en una celda del piso, dejado por una bola que
/// cayó (ver `Snowball`). Pasa por tres estados —bien sólida, derritiéndose,
/// semi-líquida— y los TRES resbalan: el cambio de estado es para que se vea
/// que la tormenta se está yendo, no para que el piso deje de ser traicionero
/// de a poco.
///
/// Cuánto dura lo decide la TORMENTA, no el parche (ver
/// `SnowstormAttack.MeltSeconds`): la Grieta sortea un número al invocar las
/// nubes y todas las bolas de esa tormenta se derriten alrededor de ese
/// número, ±10 segundos. Eso es lo que hace que el campo entero se derrita
/// más o menos junto pero disparejo — si cada parche sorteara su vida de
/// cero, la nieve desaparecería como una cortina pareja y se vería
/// artificial.
/// </summary>
public class SnowPatch : MonoBehaviour
{
    /// <summary>Cuánto resbala cada estado. Los tres resbalan fuerte a
    /// propósito; el charco apenas menos, porque ya casi no queda nieve.</summary>
    private static readonly float[] StateSlip = { 1f, 0.9f, 0.72f };

    private SpriteRenderer spriteRenderer;
    private Vector2 cellPosition;

    private float solidRemaining;
    private float stateRemaining;
    private float meltStepDuration;
    private int state;
    private bool registered;

    /// <summary>Arma el parche. "solidSeconds" es cuánto aguanta entera antes
    /// de empezar a derretirse; "meltSeconds" es cuánto tarda cada uno de los
    /// dos pasos de derretimiento.</summary>
    public static SnowPatch Create(Vector2 cellCenter, float solidSeconds, float meltSeconds, int sortingOrder)
    {
        GameObject obj = new GameObject("Nieve");
        obj.transform.position = new Vector3(cellCenter.x, cellCenter.y, 0f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = StormSpriteFactory.PatchStates[0];
        renderer.sortingOrder = sortingOrder;

        SnowPatch patch = obj.AddComponent<SnowPatch>();
        patch.Setup(cellCenter, solidSeconds, meltSeconds);

        return patch;
    }

    private void Setup(Vector2 cellCenter, float solidSeconds, float meltSeconds)
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        cellPosition = cellCenter;

        solidRemaining = Mathf.Max(1f, solidSeconds);
        meltStepDuration = Mathf.Max(0.3f, meltSeconds);
        stateRemaining = solidRemaining;
        state = 0;

        SnowField.Register(cellPosition, StateSlip[0]);
        registered = true;
    }

    private void Update()
    {
        stateRemaining -= Time.deltaTime;
        if (stateRemaining > 0f) return;

        state++;

        if (state >= StateSlip.Length)
        {
            Destroy(gameObject);
            return;
        }

        spriteRenderer.sprite = StormSpriteFactory.PatchStates[state];
        SnowField.Register(cellPosition, StateSlip[state]);

        // Cada paso del derretimiento con su propio desvío, para que dos
        // parches vecinos nunca cambien de estado en el mismo cuadro y el
        // suelo se vea derritiéndose disparejo.
        stateRemaining = meltStepDuration * Random.Range(0.7f, 1.4f);
    }

    private void OnDestroy()
    {
        if (registered) SnowField.Unregister(cellPosition);
    }
}
