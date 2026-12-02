using UnityEngine;

/// <summary>
/// La deuda con el Gato: lo que te prestó para pagarte el espejo roto, y
/// cómo se cobra.
///
/// ====================== POR QUE EXISTE ======================
///
/// Romper varios espejos y no poder repararlos es un pozo del que no se
/// sale: cada muerte encarece la reparación (ver `MirrorShatterEffect`), y
/// el jugador queda jugando una partida que ya no puede ganar, con media
/// pantalla borrosa, hasta que se rinde. El único consejo que había era
/// "empezá de nuevo", que es pedirle que tire una hora.
///
/// El Gato le ofrece una salida, pero NO GRATIS: paga el espejo y lo que
/// gastó queda como deuda. No es un castigo, es lo que hace que la salida
/// sea una decisión en vez de un botón de deshacer.
///
/// ====================== SE COBRA DE A UNA DE CADA TRES ======================
///
/// Y esa proporción es toda la mecánica. Cobrando todo, el jugador queda
/// sin economía y el préstamo no le sirve de nada; cobrando poco, la deuda
/// es decorativa. Una de cada tres deja que siga progresando —con dos
/// tercios de lo que junta— mientras siente que está pagando.
///
/// EL CONTADOR CUENTA MONEDAS, NO FRACCIONES. Se guarda cuántas van
/// recogidas desde el último cobro en vez de restar 0.33 por moneda: con
/// fracciones, el jugador ve descontar cantidades que no coinciden con lo
/// que recogió y la regla deja de ser legible.
///
/// ====================== Y SOLO SE PRESTA UNA VEZ ======================
///
/// Con una deuda abierta el Gato no vuelve a prestar, y lo dice con todas
/// las letras. No es una limitación técnica: encadenar préstamos sería
/// exactamente la trampa de la que lo está sacando, y un juego que te deja
/// cavar más hondo mientras te tiende la mano está mintiendo.
/// </summary>
public static class MirrorDebt
{
    /// <summary>Cada cuántas monedas recogidas se cobra una.</summary>
    public const int CoinsPerPayment = 3;

    /// <summary>Lo que falta pagar.</summary>
    public static int Remaining { get; private set; }

    /// <summary>Lo que se prestó en total, para la barra de progreso.</summary>
    public static int Total { get; private set; }

    public static bool IsActive => Remaining > 0;

    /// <summary>Cuántas monedas van recogidas desde el último cobro.</summary>
    private static int coinsSinceLastPayment;

    /// <summary>Se avisa cuando cambia, para que el contador se refresque sin
    /// preguntarlo cada cuadro.</summary>
    public static System.Action OnChanged;

    /// <summary>El Gato paga el espejo y abre la deuda.
    ///
    /// Devuelve false si ya había una: no se encadenan préstamos (ver el
    /// comentario de la clase).</summary>
    public static bool Lend(int amount)
    {
        if (IsActive || amount <= 0) return false;

        Remaining = amount;
        Total = amount;
        coinsSinceLastPayment = 0;

        OnChanged?.Invoke();
        return true;
    }

    /// <summary>Una moneda recogida. Devuelve true si ESTA se la queda la
    /// deuda, en cuyo caso quien la recogió no tiene que sumarla.
    ///
    /// Se pregunta por moneda y no por lote para que el cobro pueda tener su
    /// animación: la moneda que se lleva la deuda es una moneda concreta que
    /// el jugador ve irse (ver `DebtCoinFlight`).</summary>
    public static bool ClaimCoin()
    {
        if (!IsActive) return false;

        coinsSinceLastPayment++;

        if (coinsSinceLastPayment < CoinsPerPayment) return false;

        coinsSinceLastPayment = 0;
        return true;
    }

    /// <summary>Descuenta la moneda que ya llegó volando al contador.
    ///
    /// SE DESCUENTA AL LLEGAR, no al reclamarla: si bajara el número apenas
    /// se recoge, la moneda volaría hacia un contador que ya se movió y la
    /// animación se leería como decorado en vez de como el pago.</summary>
    public static void Settle()
    {
        if (!IsActive) return;

        Remaining = Mathf.Max(0, Remaining - 1);
        OnChanged?.Invoke();
    }

    public static void ResetAll()
    {
        Remaining = 0;
        Total = 0;
        coinsSinceLastPayment = 0;

        OnChanged?.Invoke();
    }
}
