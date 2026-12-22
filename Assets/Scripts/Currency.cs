using UnityEngine;
using UnityEngine.Events;

[System.Serializable] public class CurrencyChangedEvent : UnityEvent<int> { }

public static class Currency
{
    public static int Amount { get; private set; }

    private static object reservationOwner;
    private static int reservedAmount;

    internal static int SpendableAmount => Amount - reservedAmount;

    internal static bool TryReserve(object owner, int amount)
    {
        if (owner == null || reservationOwner != null || amount <= 0 || amount > Amount) return false;
        reservationOwner = owner;
        reservedAmount = amount;
        return true;
    }

    internal static bool HasReservation(object owner)
    {
        return owner != null && ReferenceEquals(reservationOwner, owner);
    }

    internal static void ReleaseReservation(object owner)
    {
        if (!HasReservation(owner)) return;
        reservationOwner = null;
        reservedAmount = 0;
    }

    public static CurrencyChangedEvent OnChanged = new CurrencyChangedEvent();

    /// <summary>Suma energia. Y RESTA, si el numero viene en negativo.
    ///
    /// ====================== POR QUE ACEPTA NEGATIVOS ======================
    ///
    /// Antes decia `if (amount <= 0) return;`, o sea que `Currency.Add(-500)`
    /// compilaba, se leia perfecto, y NO HACIA ABSOLUTAMENTE NADA. En silencio,
    /// sin un warning, sin una excepcion.
    ///
    /// Tres lugares del juego cayeron en esa trampa, cada uno escrito por
    /// separado y cada uno convencido de estar cobrando:
    ///   - El ESTALLIDO DE MUERTE (`DeathEnergyBurst`): descontaba la energia
    ///     antes de escupirla en monedas. Como el descuento no ocurria, el
    ///     jugador se quedaba con su saldo intacto Y con las monedas en el
    ///     piso — el estallido era un duplicador, que es exactamente lo que el
    ///     comentario de esa clase juraba estar evitando.
    ///   - La RULETA DE APUESTAS (`LuckyDicePanel`): perder no costaba nada.
    ///   - El MINIJUEGO DE BALANCE: los puestos salian gratis.
    ///
    /// Se podria haber arreglado cada sitio llamando a `TrySpend`. Se arregla
    /// ACA en cambio, y a proposito: mientras `Add(-x)` siga siendo una linea
    /// que compila y no hace nada, el proximo que la escriba va a volver a
    /// perder el mismo dia buscando por que no se descuenta. Aceptando el
    /// negativo, los tres sitios quedan correctos de una y la trampa deja de
    /// existir.
    ///
    /// LA DIFERENCIA CON `TrySpend` SIGUE SIENDO REAL y no se toca: `TrySpend`
    /// pregunta primero y se niega entero si no alcanza (es lo que quiere una
    /// compra, que no puede cobrarse a medias). Esto resta lo que haya, hasta
    /// cero. Es lo que quiere una PERDIDA: al jugador que pierde 500 teniendo
    /// 300 se le sacan sus 300, no se le perdona la deuda.</summary>
    public static void Add(int amount)
    {
        if (amount == 0) return;

        // Nunca por debajo de cero. Un saldo negativo no significa nada en
        // este juego y se arrastraria a todas las compras siguientes.
        Amount = Mathf.Max(0, Amount + amount);
        if (Amount < reservedAmount) ReleaseReservation(reservationOwner);
        OnChanged?.Invoke(Amount);
    }

    public static bool TrySpend(int amount)
    {
        if (amount <= 0 || SpendableAmount < amount) return false;

        Amount -= amount;
        OnChanged?.Invoke(Amount);
        return true;
    }


    // ------------------------------------------------- guardado de partidas
    //
    // Este estado es privado a proposito y asi tiene que seguir: nadie de
    // afuera deberia poder manosearlo. Lo unico que se abre es una puerta
    // chica para el guardado (ver `SaveSlots`), que necesita sacarlo entero y
    // volverlo a poner entero.

    /// <summary>Pone la cantidad exacta, sin avisar que fue una ganancia. Lo
    /// usa la carga de una partida guardada.</summary>
    public static void Import(int amount)
    {
        ReleaseReservation(reservationOwner);
        Amount = Mathf.Max(0, amount);
        OnChanged?.Invoke(Amount);
    }

    public static void ResetAll()
    {
        ReleaseReservation(reservationOwner);
        Amount = 0;
        OnChanged?.Invoke(Amount);
    }
}
