using System.Collections.Generic;

/// <summary>
/// Agrupa una cantidad total de monedas en pocas "pilas" (denominaciones) en vez
/// de una moneda individual por unidad, para que un loot grande no llene la
/// pantalla de monedas sueltas.
///
/// Reglas:
/// - 5 o menos: sin agrupar, una pila de valor 1 por moneda (no hace falta agrupar algo tan chico).
/// - Entre 6 y 10: se reparte en pilas de 5 y 1.
/// - Más de 10: se reparte en pilas de 10, 5 y 1 — y a diferencia de las otras
///   denominaciones, TODOS los dieces que hagan falta se fusionan en una sola
///   pila (por ejemplo 95 monedas dan una sola pila de "x90" + una de "x5", no
///   nueve pilas de "x10" sueltas).
/// </summary>
public static class CoinStacker
{
    private static readonly int[] MidDenominations = { 5, 1 };
    private static readonly int[] HighDenominations = { 10, 5, 1 };

    public static List<int> Split(int total)
    {
        List<int> stacks = new List<int>();
        if (total <= 0) return stacks;

        if (total <= 5)
        {
            for (int i = 0; i < total; i++) stacks.Add(1);
            return stacks;
        }

        int[] denominations = total <= 10 ? MidDenominations : HighDenominations;
        int remaining = total;

        foreach (int denom in denominations)
        {
            int count = remaining / denom;
            if (count <= 0) continue;

            // Fusiona todas las monedas de esta denominación en una sola pila
            // (2 dieces => una pila de "x20", no dos pilas de "x10").
            stacks.Add(count * denom);
            remaining -= count * denom;
        }

        return stacks;
    }
}
