using UnityEngine;

/// <summary>
/// Nivel de poder de cada Chakra/Centro — a diferencia de
/// `EnergyCenterProgress` (que trackea las 6 habilidades de DEFENSA
/// compradas/encontradas), esto trackea la habilidad ÚNICA y especial que
/// cada uno de los 7 Centros trae por default, sin comprarla (ver diseño
/// "7 Centros = 7 Chakras", cada uno desbloqueado progresivamente por nivel
/// de juego: Nivel 1 trae al Chakra 1, Nivel 2 trae también al 2, etc.).
///
/// La regla pedida: el chakra sube de nivel SOLO la primera vez que el
/// jugador supera un nivel de juego nuevo, y NUNCA vuelve a bajar — aunque
/// después caiga a un nivel anterior (muera y reinicie desde un checkpoint
/// más bajo, por ejemplo), el chakra se queda en el máximo que alguna vez
/// alcanzó. Por eso esto no guarda "el nivel de cada chakra" directo, sino
/// `FurthestLevelCleared` (nunca baja) y cada chakra lo deriva de ahí — así
/// generaliza solo el día que existan los Chakras 2 a 7, sin tener que
/// repetir la misma lógica de "solo la primera vez" en cada uno.
///
/// Se llama desde `LevelExitDoor.Advance()` (el único lugar donde "superar
/// un nivel" existe hoy, aunque todavía sea un placeholder que recarga la
/// misma escena) — se resetea con "Empezar de Nuevo", mismo criterio que
/// `PlayerProgress.FurthestClearedRound`.
/// </summary>
public static class ChakraProgress
{
    public const int MaxLevel = 10;

    public static int FurthestLevelCleared;

    /// <summary>1 (recién empieza el juego, Nivel 1 sin superar todavía)
    /// hasta MaxLevel. Sube +1 por cada nivel de juego nuevo superado, nunca
    /// más de una vez por el mismo nivel.</summary>
    public static int Chakra1Level => Mathf.Clamp(1 + FurthestLevelCleared, 1, MaxLevel);

    /// <summary>El chakra de la Luna (Centro del piso 2). Arranca en nivel 1
    /// recien al superar el primer nivel (que es cuando la Luna aparece) y de
    /// ahi sube igual que el 1: +1 por nivel superado, nunca baja.</summary>
    public static int Chakra2Level => Mathf.Clamp(FurthestLevelCleared, 1, MaxLevel);

    /// <summary>"clearedGameLevel" es el nivel que el jugador acaba de
    /// terminar (1, 2, 3...). Si ya se había registrado ese nivel (o uno
    /// más alto) antes, no hace nada — así recorrer el mismo nivel de
    /// nuevo no sigue subiendo el chakra sin límite.</summary>
    public static void NotifyLevelCleared(int clearedGameLevel)
    {
        if (clearedGameLevel > FurthestLevelCleared) FurthestLevelCleared = clearedGameLevel;
    }

    public static void ResetAll()
    {
        FurthestLevelCleared = 0;
    }
}
