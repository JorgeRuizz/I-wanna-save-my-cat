using UnityEngine;

/// <summary>
/// Qué se gana al vencer un minijuego de librero, y cuánto.
///
/// ESTE ARCHIVO ES LA ÚNICA FUENTE DE VERDAD, y existe exactamente por eso.
/// Se pidió que la hoja del libro NO invente rangos: lo que el jugador lee
/// antes de elegir dificultad tiene que ser lo que el juego le va a dar. La
/// forma de garantizarlo no es revisar los dos lados cada vez que se toca un
/// número — es que haya UN solo lado. La página de información y la entrega
/// de la recompensa llaman a los mismos dos métodos de acá.
///
/// DOS COSAS DISTINTAS SE GANAN AL VENCER, y conviene no mezclarlas:
///
/// 1. **El aprendizaje.** La primera victoria desbloquea la habilidad, y
///    alcanza con FÁCIL. Es el piso: nadie se queda sin aprender por no poder
///    con el reloj corto.
/// 2. **La mejora.** Cada victoria —la primera incluida— sube niveles de esa
///    habilidad, y ahí sí la dificultad cambia las cosas. De ahí sale el
///    motivo para volver a jugar un desafío ya vencido.
///
/// SE REUSA EL SISTEMA QUE YA EXISTE, entero: desbloquear es
/// `AbilityPickup.SetUnlocked` (el mismo que usa un cofre) y mejorar es
/// `AbilityUpgradeRegistry.AddLevels` (el mismo que usa una habilidad repetida
/// de loot). No hay un progreso paralelo del libro: lo que se aprende acá es
/// lo mismo que se aprende en el mapa, vive en `PlayerProgress` y se guarda
/// con todo lo demás.
///
/// HAY HABILIDADES SIN MEJORA PROPIA (Dash, Imán de Loot, Desvío, Cetro y las
/// del Centro, ver `AbilityUpgradeRegistry.HasUpgrade`). Para esas la
/// recompensa ES el desbloqueo y nada más, y la hoja lo dice con todas las
/// letras en vez de prometer niveles que no existen.
/// </summary>
public static class AbilityBookRewards
{
    /// <summary>Cuántos niveles de mejora da una victoria, por dificultad.
    ///
    /// LOS NÚMEROS SUBEN CON LA DIFICULTAD pero el piso nunca es cero: hasta
    /// Fácil deja algo, porque un desafío que se gana y no da nada se juega
    /// una vez sola. Lo que Difícil compra es velocidad — llegar al tope de 5
    /// en dos victorias en vez de cinco.
    ///
    /// Es el único lugar donde viven estos rangos. Cambiarlos acá cambia a la
    /// vez lo que dice la hoja, lo que dicen los botones de dificultad y lo
    /// que entrega la victoria.</summary>
    public static void LevelRange(DifficultyLevel level, out int min, out int max)
    {
        switch (level)
        {
            case DifficultyLevel.Facil: min = 1; max = 1; break;
            case DifficultyLevel.Dificil: min = 2; max = 3; break;
            default: min = 1; max = 2; break;
        }
    }

    /// <summary>El rango escrito para una persona: "+1 nivel", "+1 a 2
    /// niveles". Lo usan la hoja y los botones de dificultad, así que los dos
    /// dicen siempre lo mismo.</summary>
    public static string LevelRangeText(DifficultyLevel level)
    {
        int min, max;
        LevelRange(level, out min, out max);

        if (GameLanguage.IsEnglish)
            return min == max ? "+" + min + (min == 1 ? " level" : " levels")
                : "+" + min + " to " + max + " levels";
        if (min == max) return "+" + min + (min == 1 ? " nivel" : " niveles");

        return "+" + min + " a " + max + " niveles";
    }

    /// <summary>Lo mismo, pero para UNA habilidad concreta: si esa habilidad
    /// no tiene mejora propia, el rango no aplica y decirlo igual sería
    /// mentir.</summary>
    public static string RewardText(SpecialAbilityType ability, DifficultyLevel level)
    {
        if (!AbilityUpgradeRegistry.HasUpgrade(ability)) return GameLanguage.IsEnglish ? "learned, no levels" : "se aprende, sin niveles";

        if (AbilityUpgradeRegistry.GetLevel(ability) >= AbilityUpgradeRegistry.MaxLevel)
        {
            return GameLanguage.IsEnglish ? "already at maximum" : "ya está al máximo";
        }

        return LevelRangeText(level);
    }

    /// <summary>En qué anda esa habilidad ahora mismo, leído del progreso de
    /// verdad. Es lo que hace que la hoja no pueda desincronizarse: no guarda
    /// un estado propio, pregunta.</summary>
    public static string StateText(SpecialAbilityType ability)
    {
        if (!AbilityPickup.IsUnlocked(ability)) return GameLanguage.IsEnglish ? "not learned yet" : "todavía sin aprender";

        if (!AbilityUpgradeRegistry.HasUpgrade(ability)) return GameLanguage.IsEnglish ? "learned" : "aprendida";

        if (GameLanguage.IsEnglish) return "learned  ·  level " + AbilityUpgradeRegistry.GetLevel(ability)
            + " of " + AbilityUpgradeRegistry.MaxLevel;

        return "aprendida  ·  nivel " + AbilityUpgradeRegistry.GetLevel(ability)
            + " de " + AbilityUpgradeRegistry.MaxLevel;
    }

    /// <summary>Lo que ocurrió al entregar una recompensa, para poder
    /// contárselo al jugador sin que el que entrega tenga que armar el
    /// texto.</summary>
    public class Result
    {
        public bool Learned;
        public int LevelsGained;
        public int Level;
        public bool AtMax;
    }

    /// <summary>Entrega la recompensa de UNA victoria.
    ///
    /// QUIEN LLAMA A ESTO TIENE QUE GARANTIZAR QUE PASE UNA SOLA VEZ. No se
    /// protege acá a propósito: este método no sabe qué es un intento ni
    /// podría distinguir una segunda victoria legítima (volver a jugar un
    /// desafío ya vencido, que es una mecánica pedida) de una llamada
    /// repetida por error. El cerrojo vive donde está la información para
    /// ponerlo — ver `BalanceMiniGame.rewarded`.
    ///
    /// NO TOCA NADA MÁS DEL PROGRESO: desbloquea una habilidad y le suma
    /// niveles. Las monedas, las flechas, los chakras y lo comprado en la
    /// tienda quedan exactamente como estaban.</summary>
    public static Result Grant(SpecialAbilityType ability, DifficultyLevel level)
    {
        Result result = new Result();

        if (!AbilityPickup.IsUnlocked(ability))
        {
            // EL APRENDIZAJE BÁSICO, Y ALCANZA CON FÁCIL. Va antes que la
            // mejora porque una habilidad sin desbloquear con niveles encima
            // sería un estado que el resto del juego no sabe leer.
            AbilityPickup.SetUnlocked(ability);
            result.Learned = true;
        }

        if (!AbilityUpgradeRegistry.HasUpgrade(ability))
        {
            result.Level = -1;
            return result;
        }

        int before = AbilityUpgradeRegistry.GetLevel(ability);

        if (before >= AbilityUpgradeRegistry.MaxLevel)
        {
            result.Level = before;
            result.AtMax = true;
            return result;
        }

        int min, max;
        LevelRange(level, out min, out max);

        // `Random.Range` con enteros no incluye el tope, de ahí el +1.
        int after = AbilityUpgradeRegistry.AddLevels(ability, Random.Range(min, max + 1));

        result.Level = after;
        result.LevelsGained = Mathf.Max(0, after - before);
        result.AtMax = after >= AbilityUpgradeRegistry.MaxLevel;

        return result;
    }
}
