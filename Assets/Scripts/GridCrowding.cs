using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Quién va a pararse en qué casilla, SOLO en modo cuadrícula (ver
/// `GridMovementMode`). En modo libre no existe: ahí la separación por
/// steering de siempre (`GoblinAI.ApplySeparation`) alcanza, y no hay nada
/// roto que arreglar.
///
/// EL PROBLEMA. Sobre rieles, todos los que persiguen al jugador reciben el
/// MISMO camino del A* —misma celda de destino, mismo recorrido— y encima
/// frenan apenas entran en alcance, que es una caja de una casilla alrededor
/// del objetivo. El resultado es que llegan por la misma fila y frenan uno
/// atrás del otro, superpuestos: una turba de seis se ve como un bicho con
/// seis cabezas. La separación por steering no lo arregla porque sobre rieles
/// se redondea a ocho direcciones y casi siempre pierde contra la dirección
/// del camino, y los colliders tampoco, porque los enemigos no chocan entre
/// sí a propósito (ver `GoblinAI.Awake`, `IgnoreLayerCollision(9, 9)`).
///
/// LA IDEA. Que no compartan DESTINO. Cada perseguidor cuerpo a cuerpo
/// reserva una de las ocho casillas alrededor de su objetivo y camina a ÉSA,
/// no al objetivo. Ocho destinos distintos dan ocho caminos distintos, y la
/// turba se abre sola alrededor del jugador sin que nadie tenga que empujar a
/// nadie.
///
/// SE PUEDE COMPARTIR, HASTA TRES. No es una casilla por enemigo: eso los
/// volvería una formación militar, y un grupo que se amontona un poco es
/// parte de cómo se lee una turba. Tres caben, y se les reparte un lugar
/// distinto DENTRO de la casilla (ver `OffsetFor`) para que se vean tres
/// cuerpos y no uno. El cuarto se va a la casilla de al lado.
///
/// NUNCA BLOQUEA A NADIE, y esto es una regla dura. El amontonamiento decide
/// A DÓNDE va un enemigo, jamás si puede dar un paso: `GridRails.TryGetStep`
/// —lo único que puede devolver "no te muevas"— no sabe que esto existe y no
/// tiene que saberlo. Un enemigo sin casilla libre no se queda quieto: se va
/// al Centro de Energía (ver `GoblinAI`), que es el otro objetivo que el
/// juego siempre tiene a mano.
/// </summary>
public static class GridCrowding
{
    /// <summary>Cuántos enemigos pueden compartir una casilla. Tres es el
    /// pedido, y también lo que entra: el cuerpo de un goblin ocupa 0.64 de
    /// celda, así que tres repartidos en triángulo todavía se distinguen como
    /// tres siluetas. Con cuatro ya es una mancha.</summary>
    public const int CellCapacity = 3;

    /// <summary>Cuánto se corre del centro de la casilla cada uno cuando la
    /// comparten. Un tercio de celda: suficiente para que se vean separados,
    /// poco como para que los cuerpos sigan leyéndose adentro de su
    /// casilla.</summary>
    private const float SpreadRadius = 0.36f;

    /// <summary>Cuanto se retrasa hacia el objetivo el tercero de una casilla
    /// compartida. Sale de medirlo: con 0.36 y 0.5, el par de puntos MAS
    /// CERCANO de las 24 posiciones posibles (ocho casillas llenas) queda a
    /// 0.36, que es mas que medio cuerpo de goblin (0.32) y alcanza para que se
    /// lean tres siluetas. Ver `sim_crowd.py`.</summary>
    private const float BackStep = 0.5f;

    /// <summary>Margen que se le descuenta al alcance al acomodar a alguien
    /// dentro de su casilla — ver `ClampToReach`.</summary>
    private const float ReachMargin = 0.05f;

    private static readonly Dictionary<GoblinAI, Vector2Int> claimedCell =
        new Dictionary<GoblinAI, Vector2Int>();

    private static readonly Dictionary<Vector2Int, List<GoblinAI>> occupants =
        new Dictionary<Vector2Int, List<GoblinAI>>();

    /// <summary>Las ocho vecinas, rectas primero. El orden acá no decide nada
    /// —los candidatos se ordenan por distancia a quien pregunta— pero deja
    /// las rectas antes que las diagonales cuando dos empatan, que es el
    /// desempate que mejor se ve.</summary>
    private static readonly Vector2Int[] Neighbours =
    {
        new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
        new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1),
    };

    /// <summary>Suelta la casilla que tuviera reservada. La llaman `OnDisable`
    /// y la muerte de `GoblinAI`: una reserva que sobrevive a su dueño le
    /// tapa el lugar a los vivos para siempre.</summary>
    public static void Release(GoblinAI who)
    {
        if (who == null) return;

        Vector2Int cell;
        if (!claimedCell.TryGetValue(who, out cell)) return;

        claimedCell.Remove(who);

        List<GoblinAI> list;
        if (occupants.TryGetValue(cell, out list)) list.Remove(who);
    }

    public static void ResetAll()
    {
        claimedCell.Clear();
        occupants.Clear();
    }

    /// <summary>Reserva (o conserva) una casilla desde la que atacar a
    /// "targetPos", y devuelve en "standPosition" el punto EXACTO donde
    /// pararse — el centro de esa casilla más el lugar que le toque adentro si
    /// la está compartiendo.
    ///
    /// Devuelve false cuando las ocho vecinas del objetivo están llenas o no
    /// se puede estar parado en ellas. Eso NO es un error: es el dato que
    /// `GoblinAI` necesita para mandar a este enemigo al Centro de Energía en
    /// vez de dejarlo empujando una fila que no lo va a dejar entrar.</summary>
    public static bool TryClaimSlot(GoblinAI who, Vector2 fromPos, Vector2 targetPos,
        float reachPerAxis, out Vector2 standPosition)
    {
        standPosition = targetPos;
        if (who == null || !GridRails.Ready) return false;

        Vector2 targetCenter = GridRails.CellCenter(targetPos);
        Vector2Int targetCell = ToKey(targetCenter);

        Vector2Int chosen;
        if (!TryPickCell(who, fromPos, targetCenter, targetCell, out chosen)) return false;

        Claim(who, chosen);

        standPosition = ClampToReach(StandPointFor(who, chosen, targetPos), targetPos, reachPerAxis);
        return true;
    }

    /// <summary>La casilla que ya tenía, si todavía sirve; y si no, la vecina
    /// libre más cercana a donde está parado.
    ///
    /// CONSERVAR LA QUE YA TENÍA ES LO QUE EVITA EL BAILE. El camino se
    /// recalcula varias veces por segundo, y "la vecina más cercana" cambia en
    /// cuanto el enemigo se mueve un poco: sin esta preferencia, cada
    /// recálculo lo mandaría a otra casilla y se pasaría la pelea cambiando de
    /// idea en vez de llegar a alguna.</summary>
    private static bool TryPickCell(GoblinAI who, Vector2 fromPos, Vector2 targetCenter,
        Vector2Int targetCell, out Vector2Int chosen)
    {
        chosen = default(Vector2Int);

        Vector2Int current;
        if (claimedCell.TryGetValue(who, out current)
            && IsNeighbourOf(current, targetCell)
            && IsUsable(current, who))
        {
            chosen = current;
            return true;
        }

        float bestDistance = float.MaxValue;
        bool found = false;

        for (int i = 0; i < Neighbours.Length; i++)
        {
            Vector2 center = targetCenter + new Vector2(Neighbours[i].x, Neighbours[i].y);
            Vector2Int cell = ToKey(center);

            if (!IsUsable(cell, who)) continue;

            float distance = (center - fromPos).sqrMagnitude;
            if (distance >= bestDistance) continue;

            bestDistance = distance;
            chosen = cell;
            found = true;
        }

        return found;
    }

    /// <summary>Se puede estar parado ahí y todavía queda lugar.
    ///
    /// `IsCellSafe` y no `IsCellFree`: la diferencia entre las dos es el
    /// tilemap de HUECOS, y acá sí importa. `IsCellFree` deja pisar huecos
    /// porque para el jugador caerse es una forma legítima de moverse; mandar
    /// a un enemigo a pararse en uno sería elegirle la caída.</summary>
    private static bool IsUsable(Vector2Int cell, GoblinAI who)
    {
        if (!GridRails.IsCellSafe(KeyToCenter(cell))) return false;

        List<GoblinAI> list;
        if (!occupants.TryGetValue(cell, out list)) return true;

        Prune(list);

        return list.Count < CellCapacity || list.Contains(who);
    }

    private static void Claim(GoblinAI who, Vector2Int cell)
    {
        Vector2Int previous;
        if (claimedCell.TryGetValue(who, out previous))
        {
            if (previous == cell) return;

            List<GoblinAI> old;
            if (occupants.TryGetValue(previous, out old)) old.Remove(who);
        }

        claimedCell[who] = cell;

        List<GoblinAI> list;
        if (!occupants.TryGetValue(cell, out list))
        {
            list = new List<GoblinAI>(CellCapacity);
            occupants[cell] = list;
        }

        if (!list.Contains(who)) list.Add(who);
    }

    /// <summary>Saca de la lista a los que ya no existen. Hace falta aunque
    /// `Release` esté bien llamado: un enemigo destruido con la escena entera
    /// (la tecla R, pasar de nivel) deja una referencia que compara igual a
    /// null sin haber pasado por ningún `OnDisable` nuestro.</summary>
    private static void Prune(List<GoblinAI> list)
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (list[i] == null) list.RemoveAt(i);
        }
    }

    /// <summary>Dónde se para exactamente, contando con quién comparte la
    /// casilla.</summary>
    private static Vector2 StandPointFor(GoblinAI who, Vector2Int cell, Vector2 targetPos)
    {
        Vector2 center = KeyToCenter(cell);

        List<GoblinAI> list;
        if (!occupants.TryGetValue(cell, out list) || list.Count <= 1) return center;

        int index = list.IndexOf(who);
        if (index < 0) return center;

        return center + OffsetFor(index, list.Count, center - targetPos);
    }

    /// <summary>El lugar que le toca adentro de la casilla compartida.
    ///
    /// SE MIDE RESPECTO DEL OBJETIVO, no en ejes de pantalla, y ese fue el
    /// arreglo. Con desplazamientos fijos (dos a los costados en X, uno abajo
    /// en Y) la cuenta cerraba en las casillas rectas y se DERRUMBABA en las
    /// diagonales: ahi el centro de la casilla ya esta al limite del alcance en
    /// los DOS ejes, asi que cualquier corrimiento hacia afuera lo recortaba el
    /// alcance y los tres terminaban apilados en el mismo rincon — medido,
    /// quedaban a 0.05 unos de otros, que es "encima" con otro nombre.
    ///
    /// Puestos DE COSTADO respecto del objetivo (dos a los lados, el tercero un
    /// paso mas atras), el corrimiento nunca pelea contra el alcance: a lo
    /// ancho el alcance no se gasta. El peor par de las 24 posiciones posibles
    /// pasa de 0.05 a 0.36.</summary>
    private static Vector2 OffsetFor(int index, int count, Vector2 fromTarget)
    {
        if (count <= 1) return Vector2.zero;

        Vector2 outward = fromTarget.sqrMagnitude > 0.0001f ? fromTarget.normalized : Vector2.right;
        Vector2 sideways = new Vector2(-outward.y, outward.x);

        if (count == 2) return sideways * (index == 0 ? -SpreadRadius : SpreadRadius);

        switch (index)
        {
            case 0: return sideways * -SpreadRadius;
            case 1: return sideways * SpreadRadius;
            default: return outward * -BackStep;
        }
    }

    /// <summary>Mete el punto adentro de la caja de alcance, EJE POR EJE.
    ///
    /// ES LA PARTE QUE NO SE PUEDE OLVIDAR. El alcance cuerpo a cuerpo sobre
    /// rieles es la casilla de al lado y nada mas —Chebyshev 1.05, ver
    /// `GridMovementMode.MeleeReachPerAxisOnRails`, donde esta explicado por
    /// que la holgura es tan chica— y el centro de una vecina esta a
    /// exactamente 1.0. O sea que un corrimiento mal puesto deja a un enemigo
    /// repartido lindo y sin poder pegar, que es peor que amontonado.
    ///
    /// POR EJE Y NO ESCALANDO EL VECTOR. Escalarlo hacia el objetivo tambien
    /// mete el punto en la caja, pero arrastra con el los dos ejes a la vez, y
    /// eso empuja a los vecinos de una casilla diagonal al MISMO rincon: era el
    /// otro lado del derrumbe que arregla `OffsetFor`. Recortando cada eje por
    /// separado, el corrimiento que si entraba se conserva entero.</summary>
    private static Vector2 ClampToReach(Vector2 point, Vector2 targetPos, float reachPerAxis)
    {
        if (reachPerAxis <= 0f) return point;

        float limit = Mathf.Max(0.01f, reachPerAxis - ReachMargin);
        Vector2 delta = point - targetPos;

        delta.x = Mathf.Clamp(delta.x, -limit, limit);
        delta.y = Mathf.Clamp(delta.y, -limit, limit);

        return targetPos + delta;
    }

    private static bool IsNeighbourOf(Vector2Int cell, Vector2Int targetCell)
    {
        int dx = Mathf.Abs(cell.x - targetCell.x);
        int dy = Mathf.Abs(cell.y - targetCell.y);

        return dx <= 1 && dy <= 1 && (dx + dy) > 0;
    }

    /// <summary>La celda mide exactamente 1 unidad (ver `GridRails`), así que
    /// redondear el centro para abajo da una clave entera única por casilla
    /// sin tener que pedirle nada al Tilemap.</summary>
    private static Vector2Int ToKey(Vector2 cellCenter)
    {
        return new Vector2Int(Mathf.FloorToInt(cellCenter.x), Mathf.FloorToInt(cellCenter.y));
    }

    /// <summary>Se le vuelve a preguntar a la grilla en vez de confiar en el
    /// "+0.5": hoy el Grid esta en el origen y las dos cuentas dan lo mismo,
    /// pero moverlo un dia no tiene por que romper esto.</summary>
    private static Vector2 KeyToCenter(Vector2Int key)
    {
        return GridRails.CellCenter(new Vector2(key.x + 0.5f, key.y + 0.5f));
    }
}
