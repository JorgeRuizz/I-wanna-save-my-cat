using System.Collections.Generic;
using UnityEngine;

/// <summary>El banco del Centro de Energía: lo que te guarda y te devuelve
/// cuando quieras.
///
/// ====================== EL PEDIDO ======================
///
/// "Implementar banco donde player puede retirar monedas: este banco es
/// propiedad del primer centro de energía, el de la tierra y debe salir en el
/// libro sección del centro y ahí saldrán la cantidad de energía acumulada que
/// player puede cobrar cuando quiera, aquí mismo player podrá decidir cuánta
/// cantidad de monedas debe ser absorbida por el centro de energía: si pone
/// 30% lo que significa es que cada moneda que colisione con el centro tendrá
/// un 30% de probabilidades de caer al banco. Un máximo del 100% incluso, ya
/// que no significa que todo va para el centro, sino las monedas que este
/// toca."
///
/// ====================== QUE ES Y QUE NO ES ======================
///
/// NO ES UN IMPUESTO. El porcentaje no se cobra sobre todo lo que el jugador
/// junta: se cobra sobre las monedas QUE EL CENTRO TOCA mientras rueda, que
/// son las que el jugador dejó en el piso y el Centro pisó de paso. Por eso
/// tiene sentido que el máximo sea 100: incluso ahí, lo que no pisa no entra.
///
/// Y NO SE PIERDE NADA. Lo que entra al banco se retira entero cuando el
/// jugador quiera. Lo que el porcentaje decide es DÓNDE está la moneda, no si
/// existe: en el bolsillo ahora, o guardada para cuando haga falta.
///
/// ====================== POR QUE ES ESTATICO ======================
///
/// El banco es "del primer Centro, el de la Tierra", y ese es uno solo por
/// partida: no hay dos bancos que puedan existir a la vez. Guardarlo adentro
/// del componente lo ataría a un objeto que se destruye en cada recarga de
/// escena —el juego recarga la misma escena para cambiar de nivel— y el saldo
/// se perdería al bajar un piso, que es exactamente lo que un banco no puede
/// hacer. Mismo criterio que `Currency`, `PlayerProgress` y
/// `WallClimbProgress`.</summary>
public static class EnergyCenterBank
{
    /// <summary>Lo guardado, en monedas.</summary>
    public static int Balance { get; private set; }

    /// <summary>Qué porcentaje de las monedas que el Centro toca se guarda.
    ///
    /// Arranca en cero: el banco es una decisión del jugador, no algo que le
    /// pase sin haberlo pedido. Un Centro que empieza quedándose con parte de
    /// lo que pisa se lee como que te está robando.</summary>
    public static int AbsorbPercent
    {
        get { return absorbPercent; }
        set { absorbPercent = Mathf.Clamp(value, 0, 100); }
    }

    private static int absorbPercent;

    /// <summary>Las monedas que ya pasaron por el sorteo de ESTE Centro.
    ///
    /// Sin esto, una moneda sobre la que el Centro se queda parado se
    /// sortearía sesenta veces por segundo y terminaría en el banco siempre,
    /// con cualquier porcentaje mayor a cero. El sorteo es por ENCUENTRO, no
    /// por cuadro.
    ///
    /// Se limpia al cambiar de nivel junto con el resto: las monedas de un
    /// piso no existen en el siguiente.</summary>
    private static readonly HashSet<int> alreadyRolled = new HashSet<int>();

    /// <summary>El Centro tocó esta moneda. Devuelve true si se la guardó.</summary>
    public static bool TryAbsorb(CoinPickup coin)
    {
        if (coin == null || absorbPercent <= 0) return false;

        int id = coin.GetInstanceID();
        if (!alreadyRolled.Add(id)) return false;

        if (Random.Range(0, 100) >= absorbPercent) return false;

        Balance += Mathf.Max(0, coin.Value);

        return true;
    }

    /// <summary>Saca todo y lo pone en el bolsillo. Devuelve cuánto salió.</summary>
    public static int WithdrawAll()
    {
        int amount = Balance;
        if (amount <= 0) return 0;

        Balance = 0;
        Currency.Add(amount);

        return amount;
    }

    /// <summary>Un nivel nuevo: el saldo y el porcentaje SIGUEN —son del
    /// jugador— pero el registro de monedas sorteadas no, porque esas monedas
    /// ya no existen.</summary>
    public static void ForgetRolledCoins()
    {
        alreadyRolled.Clear();
    }

    /// <summary>Partida nueva.</summary>
    public static void ResetAll()
    {
        Balance = 0;
        absorbPercent = 0;
        alreadyRolled.Clear();
    }

    public static void Import(int balance, int percent)
    {
        Balance = Mathf.Max(0, balance);
        AbsorbPercent = percent;
        alreadyRolled.Clear();
    }
}
