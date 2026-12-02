using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// La matemática de los Dados de la Suerte: qué apuestas se pueden ofrecer,
/// qué probabilidad REAL tiene cada una y cuánto paga.
///
/// SEPARADA DEL JUEGO A PROPÓSITO. Acá no hay ni un `MonoBehaviour` ni una
/// referencia a la pantalla: son dos dados y una tabla. Así se puede leer, se
/// puede comprobar a mano y no hay manera de que un cambio de interfaz le
/// mueva un número a las probabilidades.
///
/// PAGA JUSTO, EXACTAMENTE JUSTO. El multiplicador es 36 dividido por las
/// combinaciones que ganan, sin comisión de la casa y sin margen a favor del
/// jugador. Eso hace que la ganancia esperada sea CERO en todas las apuestas,
/// y eso es la decisión de diseño, no un descuido:
///
/// - Si pagara de más, los Dados serían una máquina de fabricar energía y la
///   única jugada sensata sería quedarse tirando dados en un rincón.
/// - Si pagara de menos, serían un impuesto, y nadie los usaría dos veces.
///
/// Pagando justo son lo que tienen que ser: una herramienta para CAMBIAR DE
/// FORMA lo que tienes —convertir tres cosas tiradas en el piso en una sola
/// que sirva ahora— a cambio de poder perderlo. La decisión es cuánto riesgo
/// aguantas, no cuánto rinde.
///
/// LAS COMBINACIONES SE CUENTAN, NO SE ESTIMAN. 36 resultados posibles con dos
/// dados; el reparto (1,2,3,4,5,6,5,4,3,2,1 para las sumas 2 a 12) sale de
/// contarlos de verdad en `WaysFor`, así que no hay un número mágico escrito a
/// mano que alguien pueda copiar mal.
/// </summary>
public static class LuckyDiceOdds
{
    public enum BetKind { MayorQue, MenorQue, Entre, Exacto }

    public const int Faces = 6;
    public const int Outcomes = Faces * Faces;

    /// <summary>El resultado mas bajo y el mas alto de la ruleta. Salen de las
    /// caras y no de dos numeros escritos: con dados de seis van de 2 a 12.</summary>
    public const int MinSum = 2;
    public const int MaxSum = Faces * 2;

    public struct Bet
    {
        public BetKind Kind;
        public int Low;
        public int High;

        /// <summary>De las 36 combinaciones, cuántas ganan.</summary>
        public int WinningWays;

        public float Probability => WinningWays / (float)Outcomes;

        /// <summary>Por cuánto se multiplica lo apostado si sale. Incluye lo
        /// apostado: a x3 pones 100 y recibes 300, o sea ganas 200.</summary>
        public float Payout => WinningWays > 0 ? Outcomes / (float)WinningWays : 0f;

        public bool Wins(int sum)
        {
            switch (Kind)
            {
                case BetKind.MayorQue: return sum > Low;
                case BetKind.MenorQue: return sum < High;
                case BetKind.Entre: return sum >= Low && sum <= High;
                default: return sum == Low;
            }
        }

        public string Label
        {
            get
            {
                // EN IDIOMA DE RULETA, NO DE DADOS. "La suma pasa de 7" era
                // de cuando esto se jugaba tirando dos dados en una mesa; con
                // una ruleta en pantalla, el jugador no está sumando nada —
                // está mirando dónde cae la pluma. Los números y las
                // probabilidades son exactamente los mismos.
                switch (Kind)
                {
                    case BetKind.MayorQue: return "Cae por encima de " + Low;
                    case BetKind.MenorQue: return "Cae por debajo de " + High;
                    case BetKind.Entre: return "Cae entre " + Low + " y " + High;
                    default: return "Cae justo en " + Low;
                }
            }
        }
    }

    /// <summary>Dónde empieza la casilla de esa suma en la ruleta, de 0 a 1.
    ///
    /// ====================== LAS CASILLAS NO SON IGUALES ======================
    ///
    /// Y esa es la clave de que la ruleta no mienta. Los once resultados (2 a
    /// 12) no son igual de probables: el 7 sale seis veces más que el 2. Si la
    /// rueda tuviera once casillas del mismo tamaño, el arco de la zona
    /// ganadora mediría una cosa y la probabilidad real sería otra — y el
    /// jugador estaría leyendo un dibujo que le miente sobre sus chances.
    ///
    /// Repartiendo la vuelta en proporción a las combinaciones de cada suma,
    /// el tamaño del arco ES la probabilidad, y la pluma cayendo dentro del
    /// arco ES haber ganado. No hay dos cuentas que puedan discrepar.</summary>
    public static float SlotStart(int sum)
    {
        int before = 0;

        for (int s = MinSum; s < sum; s++) before += WaysFor(s);

        return before / (float)Outcomes;
    }

    /// <summary>Cuánta vuelta ocupa esa suma, de 0 a 1.</summary>
    public static float SlotSize(int sum)
    {
        return WaysFor(sum) / (float)Outcomes;
    }

    /// <summary>El punto medio de la casilla de esa suma. Es donde se para la
    /// pluma.</summary>
    public static float SlotCenter(int sum)
    {
        return SlotStart(sum) + SlotSize(sum) * 0.5f;
    }

    /// <summary>Dónde empieza la zona ganadora de esta apuesta, de 0 a 1. Las
    /// cuatro clases de apuesta ganan con un tramo CONTIGUO de sumas, así que
    /// la zona es un arco y no varios.</summary>
    public static float WinStart(Bet bet)
    {
        for (int sum = MinSum; sum <= MaxSum; sum++)
        {
            if (bet.Wins(sum)) return SlotStart(sum);
        }

        return 0f;
    }

    /// <summary>Cuántas de las 36 combinaciones dan esa suma. Contadas.</summary>
    public static int WaysFor(int sum)
    {
        int ways = 0;

        for (int a = 1; a <= Faces; a++)
        {
            for (int b = 1; b <= Faces; b++)
            {
                if (a + b == sum) ways++;
            }
        }

        return ways;
    }

    private static int WaysInRange(int low, int high)
    {
        int ways = 0;
        for (int sum = low; sum <= high; sum++) ways += WaysFor(sum);

        return ways;
    }

    public static Bet GreaterThan(int n)
    {
        return new Bet { Kind = BetKind.MayorQue, Low = n, High = 12, WinningWays = WaysInRange(n + 1, 12) };
    }

    public static Bet LessThan(int n)
    {
        return new Bet { Kind = BetKind.MenorQue, Low = 2, High = n, WinningWays = WaysInRange(2, n - 1) };
    }

    public static Bet Between(int low, int high)
    {
        return new Bet { Kind = BetKind.Entre, Low = low, High = high, WinningWays = WaysInRange(low, high) };
    }

    public static Bet Exactly(int n)
    {
        return new Bet { Kind = BetKind.Exacto, Low = n, High = n, WinningWays = WaysFor(n) };
    }

    /// <summary>Los tres escalones de riesgo, con sus apuestas candidatas.
    ///
    /// ====================== CONFIGURABLES, Y SOLO LOS UMBRALES ======================
    ///
    /// El encargo pide que los umbrales y multiplicadores queden ajustables. Los
    /// UMBRALES estan aca y se pueden mover libremente. Los MULTIPLICADORES no
    /// se configuran, y eso no es una omision: salen de contar las 36
    /// combinaciones (`Payout` = 36 / las que ganan), asi que mover un umbral ya
    /// mueve su multiplicador — automaticamente y sin que puedan quedar
    /// desincronizados.
    ///
    /// Un multiplicador escrito a mano al lado de una probabilidad calculada es
    /// la forma mas facil de prometerle al jugador un pago que no corresponde
    /// con su riesgo. Lo que se ajusta es QUE apuestas se ofrecen; lo que pagan
    /// lo decide la aritmetica.
    ///
    /// Si algun dia hiciera falta una comision de la casa o un margen a favor
    /// del jugador, el sitio es `Bet.Payout` y seria UN numero, no una tabla.
    /// </summary>
    public static readonly int[] SafeGreaterThan = { 6 };
    public static readonly int[] SafeLessThan = { 8 };
    /// <summary>5-8 y no 5-9. CON 5-9 EL ESCALON MENTIA: esa apuesta sale el
    /// 66.7% de las veces contra el 58.3% de sus dos companeras, asi que
    /// "riesgo bajo" significaba cosas distintas segun cual tocara. Con 5-8
    /// las tres quedan entre 55.6% y 58.3%. Medido en
    /// `Tools/sim_ruleta.py`.</summary>
    public static readonly int[][] SafeBetween = { new[] { 5, 8 } };

    public static readonly int[] MediumGreaterThan = { 8 };
    public static readonly int[] MediumLessThan = { 6 };
    /// <summary>7-8 y no 7-9, y este era el peor de los tres escalones: 7-9
    /// sale el 41.7% de las veces contra el 27.8% de sus companeras — catorce
    /// puntos de diferencia dentro del MISMO boton de riesgo. El jugador
    /// apretaba "MEDIO" y le tocaba una apuesta casi del escalon de abajo. Con
    /// 7-8 las tres quedan entre 27.8% y 30.6%.</summary>
    public static readonly int[][] MediumBetween = { new[] { 7, 8 } };

    public static readonly int[] RiskyGreaterThan = { 9 };
    public static readonly int[] RiskyLessThan = { 5 };
    public static readonly int[][] RiskyBetween = { new[] { 10, 12 } };

    /// <summary>Las candidatas de un escalon, ya resueltas a apuestas con su
    /// probabilidad contada.</summary>
    public static List<Bet> Tier(int[] greater, int[] less, int[][] between)
    {
        List<Bet> tier = new List<Bet>();

        for (int i = 0; i < greater.Length; i++) tier.Add(GreaterThan(greater[i]));
        for (int i = 0; i < less.Length; i++) tier.Add(LessThan(less[i]));
        for (int i = 0; i < between.Length; i++) tier.Add(Between(between[i][0], between[i][1]));

        return tier;
    }

    /// <summary>Las apuestas del escalon de riesgo `level` (0 prudente, 1
    /// media, 2 arriesgada, 3 una sola suma). Lo usa la ruleta para su selector
    /// de riesgo.</summary>
    public static List<Bet> TierFor(int level)
    {
        switch (level)
        {
            case 0: return Tier(SafeGreaterThan, SafeLessThan, SafeBetween);
            case 1: return Tier(MediumGreaterThan, MediumLessThan, MediumBetween);
            case 2: return Tier(RiskyGreaterThan, RiskyLessThan, RiskyBetween);

            default:
                List<Bet> exact = new List<Bet>();
                for (int sum = 2; sum <= 12; sum++) exact.Add(Exactly(sum));
                return exact;
        }
    }

    public static string TierName(int level)
    {
        switch (level)
        {
            case 0: return "BAJO";
            case 1: return "MEDIO";
            case 2: return "ALTO";
            default: return "EXACTO";
        }
    }

    public const int TierCount = 4;

    /// <summary>Las cuatro apuestas que se ofrecen esta vez.
    ///
    /// SIEMPRE UNA DE CADA ESCALÓN —prudente, media, arriesgada y de una sola
    /// suma— y dentro de cada escalón se sortea cuál. Lo primero es para que la
    /// decisión sea siempre la misma pregunta ("¿cuánto me la juego?") y no
    /// haya que leer cuatro probabilidades para descubrir si esta vez hay algo
    /// seguro. Lo segundo es para que no sea siempre la misma mesa.</summary>
    public static List<Bet> Offer()
    {
        List<Bet> offer = new List<Bet>();

        // LOS ESCALONES SALEN DE LAS LISTAS CONFIGURABLES de arriba, y ya no
        // de unos numeros escritos aca: habia dos sitios con los mismos
        // umbrales y el selector de riesgo de la ruleta habria sido un tercero.
        for (int level = 0; level < TierCount; level++)
        {
            List<Bet> tier = TierFor(level);
            if (tier.Count == 0) continue;

            offer.Add(tier[Random.Range(0, tier.Count)]);
        }

        return offer;
    }

    public static int Roll(out int first, out int second)
    {
        first = Random.Range(1, Faces + 1);
        second = Random.Range(1, Faces + 1);

        return first + second;
    }
}
