using UnityEngine;

/// <summary>
/// El estado del cristal roto: en cuántos pedazos quedó, cuánto cuesta cada
/// uno y cuánto se pagó de cada uno.
///
/// ====================== ES SOLO EL MODELO ======================
///
/// Acá no hay pantalla, ni shader, ni botones: solo los números. El dibujo lo
/// hace `MirrorShatterEffect` leyendo de acá, y los clics los cobra
/// `MirrorShardBlockers`. Separado así, las reglas —que son lo que puede
/// salir mal— se pueden probar enteras sin abrir Unity (ver
/// `Tools/sim_espejo_piezas.py`).
///
/// ====================== CADA PIEZA ES UNA DEUDA APARTE ======================
///
/// El espejo ya no se repara de un pago: cada pedazo tiene su propio precio,
/// sorteado, y cada clic paga UNA moneda de ese pedazo. Eso cambia lo que la
/// trampa significa. Antes era un peaje: juntabas 45 y la pagabas de una. Ahora
/// es una obra: arreglás primero el pedazo que te tapa lo que necesitás ver, y
/// el resto espera. El jugador elige el orden, y esa elección es el juego.
///
/// ====================== Y LA INTENSIDAD SALE DEL PRECIO ======================
///
/// Un pedazo que cuesta 5 arranca cinco veces más corrido y más borroso que
/// uno que cuesta 1, y cada moneda le baja un escalón. Así el jugador LEE el
/// precio sin que ningún número se lo diga: el pedazo más feo es el más caro,
/// y se ve mejorar con cada clic. Un precio escrito en un cartel contaría lo
/// mismo y no se sentiría nada.
/// </summary>
public class MirrorShardGrid
{
    public struct Shard
    {
        /// <summary>Cuántas monedas cuesta este pedazo. Es también su nivel de
        /// desenfoque y de corrimiento al empezar: una cosa sola.</summary>
        public int Price;

        /// <summary>Cuántas lleva pagadas.</summary>
        public int Paid;

        /// <summary>Hacia dónde está corrido, normalizado. La DIRECCIÓN es al
        /// azar y no depende del precio (pedido así); lo que el precio decide
        /// es cuánto.</summary>
        public Vector2 Direction;

        public bool Repaired => Paid >= Price;

        /// <summary>De 1 a 0: cuánto le queda de roto. Es lo que multiplica el
        /// corrimiento y el desenfoque.</summary>
        public float Intensity => Price <= 0 ? 0f : (Price - Paid) / (float)Price;
    }

    public int Columns { get; private set; }
    public int Rows { get; private set; }

    public Shard[] Shards { get; private set; }

    public int Count => Shards != null ? Shards.Length : 0;

    public bool AllRepaired
    {
        get
        {
            if (Shards == null) return true;

            for (int i = 0; i < Shards.Length; i++)
            {
                if (!Shards[i].Repaired) return false;
            }

            return true;
        }
    }

    public int TotalPrice
    {
        get
        {
            int total = 0;
            for (int i = 0; i < Shards.Length; i++) total += Shards[i].Price;

            return total;
        }
    }

    public int RemainingPrice
    {
        get
        {
            int total = 0;
            for (int i = 0; i < Shards.Length; i++)
            {
                total += Mathf.Max(0, Shards[i].Price - Shards[i].Paid);
            }

            return total;
        }
    }

    /// <summary>Arma un cristal roto nuevo, con la dificultad decidiendo
    /// cuántos pedazos y cuánto cuesta cada uno.</summary>
    public static MirrorShardGrid Roll()
    {
        MirrorShardGrid grid = new MirrorShardGrid();

        RollShape(out int columns, out int rows);

        grid.Columns = columns;
        grid.Rows = rows;
        grid.Shards = new Shard[columns * rows];

        int maxPrice = MaxPrice();

        for (int i = 0; i < grid.Shards.Length; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);

            grid.Shards[i] = new Shard
            {
                Price = Random.Range(1, maxPrice + 1),
                Paid = 0,
                Direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)),
            };
        }

        return grid;
    }

    /// <summary>En cuántos pedazos se parte, por dificultad.
    ///
    /// SE SORTEA LA FORMA, no la cantidad suelta: los pedazos son celdas de
    /// una grilla y tienen que cubrir la pantalla entera sin huecos. Eligiendo
    /// columnas y filas sale una cantidad dentro del rango pedido y además
    /// nunca queda un pedazo suelto sin vecinos.
    ///
    /// ====================== LOS DOS EJES SE SORTEAN ======================
    ///
    /// Antes uno de los dos estaba clavado —Normal era siempre 3 columnas— y
    /// el resultado era que salía 3x3 casi todas las veces. Una grilla que
    /// siempre se ve igual deja de ser un cristal roto y pasa a ser una
    /// ventana con marco: lo que hace que cada rotura se sienta distinta es
    /// que no sepas en cuántos pedazos va a quedar.
    ///
    /// Sorteando los dos ejes salen 3x4, 4x3, 4x4, 5x4, 5x5 y todo lo que hay
    /// en el medio.
    ///
    /// - **Fácil**: 2-3 x 2-3  (4 a 9 pedazos)
    /// - **Normal**: 3-4 x 3-4  (9 a 16)
    /// - **Difícil**: 4-5 x 4-5  (16 a 25)
    ///
    /// Más pedazos no es solo más caro: es más clics y más tiempo con la
    /// pantalla sucia, que es el verdadero castigo. En Difícil un cristal de
    /// 25 pedazos a 1-5 monedas cada uno puede pedir unas 75 monedas — mucho,
    /// y es a propósito: romper un espejo en Difícil tiene que doler.</summary>
    public static void RollShape(out int columns, out int rows)
    {
        switch (GameDifficulty.Current)
        {
            case DifficultyLevel.Facil:
                columns = Random.Range(2, 4);       // 2 o 3
                rows = Random.Range(2, 4);          // 2 o 3
                break;

            case DifficultyLevel.Dificil:
                columns = Random.Range(4, 6);       // 4 o 5
                rows = Random.Range(4, 6);          // 4 o 5
                break;

            default:
                columns = Random.Range(3, 5);       // 3 o 4
                rows = Random.Range(3, 5);          // 3 o 4
                break;
        }
    }

    /// <summary>El mayor número de pedazos que puede salir. Lo necesita el
    /// shader, que lleva un arreglo de tamaño fijo.</summary>
    public const int MaxShards = 25;

    /// <summary>Lo más caro que puede salir un pedazo: Fácil 3, Normal 4,
    /// Difícil 5 (pedido así). El mínimo es siempre 1 — ningún pedazo puede
    /// salir gratis, porque uno gratis se vería roto y se arreglaría sin que
    /// el jugador entienda qué hizo.</summary>
    public static int MaxPrice()
    {
        switch (GameDifficulty.Current)
        {
            case DifficultyLevel.Facil: return 3;
            case DifficultyLevel.Dificil: return 5;
            default: return 4;
        }
    }

    /// <summary>Qué pedazo cae en ese punto de la pantalla, en coordenadas de
    /// 0 a 1. Devuelve -1 fuera de la pantalla.</summary>
    public int IndexAt(Vector2 viewport)
    {
        if (viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f) return -1;

        int column = Mathf.Clamp(Mathf.FloorToInt(viewport.x * Columns), 0, Columns - 1);
        int row = Mathf.Clamp(Mathf.FloorToInt(viewport.y * Rows), 0, Rows - 1);

        return row * Columns + column;
    }

    /// <summary>Paga una moneda de ese pedazo. Devuelve true si la cobró.
    ///
    /// UNA SOLA MONEDA POR CLIC, pase lo que pase: es lo que convierte la
    /// reparación en algo que se siente avanzar. Cobrar el pedazo entero de
    /// un clic daría el mismo resultado y perdería todo el medio.</summary>
    public bool PayOne(int index)
    {
        if (Shards == null || index < 0 || index >= Shards.Length) return false;
        if (Shards[index].Repaired) return false;
        if (!Currency.TrySpend(1)) return false;

        Shards[index].Paid++;

        return true;
    }

    /// <summary>Lo mismo, pero SIN COBRARLE AL JUGADOR.
    ///
    /// Es lo que hace el Gato cuando repara el espejo que te prestó (ver
    /// `CatMirrorRepair`): el pedazo avanza igual, su pip se enciende igual y
    /// el último sigue disparando el final — lo único que cambia es de qué
    /// bolsillo sale la moneda. Por eso no es un camino nuevo de reparación
    /// sino la misma línea sin el `TrySpend`: si fueran dos rutinas, un día
    /// una de las dos se olvidaría de encender el pip.</summary>
    public bool PayOneAsGift(int index)
    {
        if (Shards == null || index < 0 || index >= Shards.Length) return false;
        if (Shards[index].Repaired) return false;

        Shards[index].Paid++;

        return true;
    }
}
