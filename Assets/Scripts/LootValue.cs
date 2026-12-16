using UnityEngine;

/// <summary>
/// Cuánto vale cada cosa tirada en el piso, medido en energía.
///
/// ====================== NO CONVIERTE NADA EN ENERGÍA ======================
///
/// Es una vara de medir y nada más. Una habilidad "vale 150" para poder decir
/// que apostar dos habilidades y una moneda arriesga tanto como apostar otra
/// cosa — pero la habilidad sigue siendo una habilidad y la apuesta se paga en
/// habilidades, no en monedas (ver `LuckyDiceStake.Multiply`).
///
/// ====================== UNA SOLA TABLA ======================
///
/// Antes estos números vivían dentro de `LuckyDiceStake`, mezclados con la
/// recolección. Están acá para que haya UN lugar donde se valora el loot: el
/// día que alguien agregue un tipo de objeto, lo agrega una vez y lo ven todos
/// los que pregunten.
///
/// ====================== Y LOS VALORES SALEN DE DATOS QUE YA EXISTEN ======================
///
/// Ninguno es un número inventado sobre el balance:
///
/// - La ENERGÍA vale lo que dice la propia moneda (`CoinPickup.Value`).
/// - Una HABILIDAD vale distinto según lo que de verdad pase al recogerla, y
///   eso ya lo decide el juego: si no la tienes, te la desbloquea; si ya la
///   tienes, te la MEJORA (ver `AbilityPickup.Collect`). Son dos cosas de
///   valor muy distinto, y hasta ahora las dos valían lo mismo.
/// - Y vale CERO si está al tope de mejora, porque recogerla no hace nada
///   (`AbilityUpgradeRegistry.CanStillUpgrade`). Apostar algo que no sirve no
///   debería contar como riesgo.
/// - Las FLECHAS valen según su tipo, que es lo que las diferencia.
/// </summary>
public static class LootValue
{
    /// <summary>Lo que vale una habilidad que el jugador TODAVÍA NO TIENE.
    ///
    /// Alto a propósito: es lo más valioso que puede haber tirado en el piso.
    /// Una habilidad nueva cambia cómo se juega el resto de la partida, y no
    /// hay cantidad de energía que compre eso.</summary>
    public const int NewAbilityValue = 150;

    /// <summary>Y lo que vale una que YA TIENE, o sea un nivel de mejora.
    ///
    /// Bastante menos que la habilidad entera, porque es bastante menos: la
    /// mejora sube un escalón de cinco, la habilidad abre una puerta que no
    /// estaba.</summary>
    public const int UpgradeValue = 55;

    /// <summary>Flechas corrientes. Baratas: se recogen todo el tiempo.</summary>
    public const int NormalArrowPackValue = 12;

    /// <summary>Flechas especiales (fuego, explosivas, perforantes…).</summary>
    public const int SpecialArrowPackValue = 30;

    /// <summary>Y las de LUZ, que son las que cambian de bando a un enemigo.
    ///
    /// Las más caras de las tres porque son las únicas que resuelven un
    /// problema que ninguna otra resuelve: convertir al que te está pegando en
    /// alguien que pelea por ti. Llegan contadas en todo el juego.</summary>
    public const int LightArrowPackValue = 60;

    /// <summary>Lo que vale un objeto, o 0 si no se puede apostar.
    ///
    /// CERO SIGNIFICA "NO ENTRA". Y no hay una lista de excepciones: lo que no
    /// se reconoce no vale, así que un tipo de pickup nuevo queda fuera de las
    /// apuestas hasta que alguien decida a mano cuánto vale. Es la falla
    /// segura: un objeto sin valorar que se colara en una apuesta se apostaría
    /// gratis y se perdería de verdad.</summary>
    public static int Of(PickupBase pickup)
    {
        if (pickup == null) return 0;

        // LAS LLAVES NUNCA, Y SE PREGUNTA POR EL TIPO. No por su nombre ni por
        // su sprite: los dos se pueden cambiar sin querer, y el día que alguien
        // renombre la llave el jugador podría apostarse la salida del piso.
        if (pickup is LockKeyPickup) return 0;

        CoinPickup coin = pickup as CoinPickup;
        if (coin != null) return Mathf.Max(1, coin.Value);

        AbilityPickup ability = pickup as AbilityPickup;
        if (ability != null) return OfAbility(ability.Type);

        ArrowPickup arrows = pickup as ArrowPickup;
        if (arrows != null) return OfArrows(arrows.Type);

        return 0;
    }

    /// <summary>Cuánto vale encontrarse ESTA habilidad, dado lo que el jugador
    /// ya tiene. Ver el comentario de la clase.</summary>
    public static int OfAbility(SpecialAbilityType type)
    {
        if (!AbilityPickup.IsOwned(type)) return NewAbilityValue;

        // Ya la tiene: lo que recogerla haría es mejorarla. Si no se puede
        // mejorar más, no haría nada.
        if (!AbilityUpgradeRegistry.CanStillUpgrade(type)) return 0;

        return UpgradeValue;
    }

    public static int OfArrows(ArrowType type)
    {
        if (type == ArrowType.Luz) return LightArrowPackValue;
        if (type == ArrowType.Normal) return NormalArrowPackValue;

        return SpecialArrowPackValue;
    }

    /// <summary>Cómo se llama en la mesa de apuestas. Vive acá, junto al
    /// valor, para que el nombre y el número no puedan contradecirse.</summary>
    public static string NameOf(PickupBase pickup)
    {
        if (pickup == null) return "";

        CoinPickup coin = pickup as CoinPickup;
        if (coin != null) return coin.Value > 1 ? "Energía x" + coin.Value : "Energía";

        AbilityPickup ability = pickup as AbilityPickup;

        if (ability != null)
        {
            string label = AbilityPickup.GetLabel(ability.Type);

            // SE DICE SI ES MEJORA, porque es lo que el jugador necesita saber
            // para decidir: arriesgar una habilidad que no tiene no es lo mismo
            // que arriesgar un nivel de una que ya domina.
            return AbilityPickup.IsOwned(ability.Type)
                ? label + " (mejora)"
                : label;
        }

        ArrowPickup arrows = pickup as ArrowPickup;

        if (arrows != null)
        {
            if (arrows.Type == ArrowType.Luz) return "Flechas de Luz";
            if (arrows.Type == ArrowType.Espejismo) return "Flechas de Espejismo";
            if (arrows.Type == ArrowType.Normal) return "Flechas";

            return "Flechas " + arrows.Type;
        }

        return "";
    }
}
