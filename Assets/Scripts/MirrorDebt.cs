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
/// ====================== LA DEUDA SE PACTA ENTERA Y SE CARGA DE A POCO ======================
///
/// Son dos números distintos y conviene no confundirlos:
///
///   - `Total` es LO PACTADO. Se fija al aceptar y es lo que dijo el cartel:
///     lo que cuesta el espejo más el treinta por ciento del Gato.
///   - `Remaining` es LO QUE SE DEBE AHORA MISMO, y arranca en cero.
///
/// Arranca en cero porque el Gato todavía no pagó nada: va a ir pagando
/// moneda por moneda, clic por clic, delante del jugador (ver
/// `CatMirrorRepair`). Pedido: "cada clic que gato hace para reparar el
/// espejo suma 1 moneda en la deuda que deberá verse también como sube el
/// contador de deuda progresivamente".
///
/// Y es la diferencia entre un número que aparece y un número que se gana.
/// Ver el contador subir mientras el Gato trabaja es lo que hace que la
/// deuda se sienta contraída y no impuesta.
///
/// Al terminar el último pedazo se le suma de un saque su comisión sobre lo
/// que puso (ver `AccrueFee`): el trabajo se paga mientras se hace y el
/// favor se cobra al final.
///
/// ====================== SE DEVUELVE DE A UNA DE CADA TRES ======================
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

    /// <summary>Lo que el Gato se queda de más, sobre lo que costó el
    /// espejo.
    ///
    /// Pedido: "con la condición que deberá pagar lo que cuesta reparar el
    /// espejo (la suma del costo de reparar todas las piezas) + adicional un
    /// 30% fijo de ese total".
    ///
    /// FIJO Y NO POR TIEMPO: un interés que crece mientras no pagas
    /// convertiría el rescate en una trampa con reloj, que es justo lo
    /// contrario de lo que el Gato está haciendo. Un treinta por ciento
    /// cerrado se entiende de una y no cambia nunca.</summary>
    public const float Surcharge = 0.30f;

    /// <summary>Lo que se pactó: el espejo más la comisión.</summary>
    public static int Total { get; private set; }

    /// <summary>Lo que falta pagar AHORA.</summary>
    public static int Remaining => Mathf.Max(0, accrued - paid);

    /// <summary>Cuánto lleva cargado el Gato. Sube mientras repara.</summary>
    public static int Accrued => accrued;

    /// <summary>Si hay un préstamo abierto. OJO: no es lo mismo que deber
    /// algo. Mientras el Gato repara, lo pactado ya está cerrado y lo debido
    /// todavía es cero — y en ese rato tampoco se puede pedir otro.</summary>
    public static bool IsActive { get; private set; }

    private static int accrued;
    private static int paid;

    /// <summary>Cuántas monedas van recogidas desde el último cobro.</summary>
    private static int coinsSinceLastPayment;

    /// <summary>Se avisa cuando cambia, para que el contador se refresque sin
    /// preguntarlo cada cuadro.</summary>
    public static System.Action OnChanged;

    /// <summary>Y cuando se terminó de pagar. Lo escucha el contador, que es
    /// quien festeja (ver `MirrorDebtHud`).</summary>
    public static System.Action OnPaidOff;

    /// <summary>Cuánto sería la deuda por un espejo de este precio.</summary>
    public static int AgreedFor(int mirrorPrice)
    {
        if (mirrorPrice <= 0) return 0;

        // HACIA ARRIBA: el treinta por ciento de 7 son 2.1, y cobrar 2
        // dejaría al Gato poniendo la diferencia. Redondear a favor de quien
        // presta es lo que hace que el número del cartel sea el número de
        // verdad.
        return mirrorPrice + Mathf.CeilToInt(mirrorPrice * Surcharge);
    }

    /// <summary>El Gato acepta el trato. Todavía no pagó nada: abre el
    /// préstamo por lo pactado y deja la deuda en cero.
    ///
    /// Devuelve false si ya había una: no se encadenan préstamos (ver el
    /// comentario de la clase).</summary>
    public static bool Open(int agreed)
    {
        if (IsActive || agreed <= 0) return false;

        IsActive = true;
        Total = agreed;
        accrued = 0;
        paid = 0;
        coinsSinceLastPayment = 0;

        OnChanged?.Invoke();
        return true;
    }

    /// <summary>Una moneda más que puso el Gato. La llama cada clic suyo
    /// sobre un pedazo del espejo.</summary>
    public static void Accrue(int coins)
    {
        if (!IsActive || coins <= 0) return;

        accrued = Mathf.Min(Total, accrued + coins);
        OnChanged?.Invoke();
    }

    /// <summary>El Gato terminó: se le suma su comisión a lo que puso.
    ///
    /// ====================== SE COBRA SOBRE LO QUE PUSO, NO SOBRE LO PACTADO ======================
    ///
    /// En el caso normal son el mismo número: el Gato pone exactamente lo que
    /// costaba el espejo cuando hizo la oferta, así que `Total` termina en lo
    /// que decía el cartel.
    ///
    /// Pero el jugador puede pagar pedazos con sus propias monedas mientras
    /// el Gato trabaja, y también puede quedar un espejo a medio reparar si
    /// alguien lo termina primero. Cobrando sobre lo PACTADO, en esos casos
    /// el Gato cobraría comisión por monedas que no puso. Cobrando sobre lo
    /// que puso, la cuenta se corrige sola y nunca cobra de más.
    ///
    /// Y SI NO PUSO NADA, no hay deuda: el préstamo se cierra como si no
    /// hubiera existido, que además es lo que vuelve a dejarlo ofrecer ayuda
    /// la próxima vez.</summary>
    public static void AccrueFee()
    {
        if (!IsActive) return;

        if (accrued <= 0)
        {
            ResetAll();
            return;
        }

        Total = accrued + Mathf.CeilToInt(accrued * Surcharge);
        accrued = Total;

        OnChanged?.Invoke();
    }

    /// <summary>Una moneda recogida. Devuelve true si ESTA se la queda la
    /// deuda, en cuyo caso quien la recogió no tiene que sumarla.
    ///
    /// Se pregunta por moneda y no por lote para que el cobro pueda tener su
    /// animación: la moneda que se lleva la deuda es una moneda concreta que
    /// el jugador ve irse (ver `MirrorDebtHud.SendCoin`).</summary>
    public static bool ClaimCoin()
    {
        // MIENTRAS EL GATO REPARA NO SE COBRA NADA, aunque el préstamo ya
        // esté abierto: `Remaining` todavía es cero y cobrar sobre cero
        // dejaría el contador en negativo de lo debido.
        if (!IsActive || Remaining <= 0) return false;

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

        paid = Mathf.Min(accrued, paid + 1);
        OnChanged?.Invoke();

        // SALDADA: solo cuando el Gato terminó de poner lo suyo. Si no, la
        // primera moneda devuelta durante la reparación cerraría la deuda
        // antes de que exista.
        if (accrued < Total || Remaining > 0) return;

        IsActive = false;
        OnPaidOff?.Invoke();
    }

    public static void ResetAll()
    {
        IsActive = false;
        Total = 0;
        accrued = 0;
        paid = 0;
        coinsSinceLastPayment = 0;

        OnChanged?.Invoke();
    }
}
