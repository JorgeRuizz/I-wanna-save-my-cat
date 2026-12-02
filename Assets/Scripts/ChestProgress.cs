using System.Collections.Generic;

/// <summary>
/// Progreso persistente de cada cofre, guardado por un ID propio de cada
/// cofre. Es estático a propósito — igual que Currency, PlayerProgress y
/// PlayerAmmo — para que sobreviva la tecla R (que solo recarga la escena y
/// te respawnea con las vidas de nuevo, pero NO debe borrar cofres ya
/// comprados ni su precio ya subido). Solo se borra con "Empezar de Nuevo"
/// (Shop.StartOver), que es el único botón pensado para tirar todo el
/// progreso a cero.
/// </summary>
public static class ChestProgress
{
    private static readonly Dictionary<string, int> purchasesById = new Dictionary<string, int>();
    private static readonly Dictionary<string, int> lastAutoOpenRoundById = new Dictionary<string, int>();

    public static int GetPurchases(string chestId)
    {
        return purchasesById.TryGetValue(chestId, out int count) ? count : 0;
    }

    public static void SetPurchases(string chestId, int count)
    {
        purchasesById[chestId] = count;
    }

    /// <summary>Última ronda para la que este cofre ya soltó su loot
    /// automático al superar un récord — un cofre no vuelve a abrirse solo
    /// hasta que el jugador supere una ronda MÁS ALTA que esta (ver
    /// Chest.HandleRoundCleared).</summary>
    public static int GetLastAutoOpenRound(string chestId)
    {
        return lastAutoOpenRoundById.TryGetValue(chestId, out int round) ? round : 0;
    }

    public static void SetLastAutoOpenRound(string chestId, int round)
    {
        lastAutoOpenRoundById[chestId] = round;
    }


    // ------------------------------------------------- guardado de partidas
    //
    // Este estado es privado a proposito y asi tiene que seguir: nadie de
    // afuera deberia poder manosearlo. Lo unico que se abre es una puerta
    // chica para el guardado (ver `SaveSlots`), que necesita sacarlo entero y
    // volverlo a poner entero.

    /// <summary>Los dos diccionarios salen en arrays PARALELOS, indexados por
    /// la misma lista de ids. JsonUtility no sabe serializar diccionarios, y
    /// armar una clase por entrada para tres numeros seria mas ceremonia que
    /// dato.</summary>
    public static void Export(out string[] ids, out int[] purchases, out int[] lastAutoOpenRound)
    {
        List<string> keys = new List<string>(purchasesById.Keys);

        foreach (string key in lastAutoOpenRoundById.Keys)
        {
            if (!keys.Contains(key)) keys.Add(key);
        }

        ids = keys.ToArray();
        purchases = new int[ids.Length];
        lastAutoOpenRound = new int[ids.Length];

        for (int i = 0; i < ids.Length; i++)
        {
            purchasesById.TryGetValue(ids[i], out purchases[i]);
            lastAutoOpenRoundById.TryGetValue(ids[i], out lastAutoOpenRound[i]);
        }
    }

    public static void Import(string[] ids, int[] purchases, int[] lastAutoOpenRound)
    {
        purchasesById.Clear();
        lastAutoOpenRoundById.Clear();

        if (ids == null) return;

        for (int i = 0; i < ids.Length; i++)
        {
            if (string.IsNullOrEmpty(ids[i])) continue;

            if (purchases != null && i < purchases.Length) purchasesById[ids[i]] = purchases[i];
            if (lastAutoOpenRound != null && i < lastAutoOpenRound.Length) lastAutoOpenRoundById[ids[i]] = lastAutoOpenRound[i];
        }
    }

    public static void ResetAll()
    {
        purchasesById.Clear();
        lastAutoOpenRoundById.Clear();
    }
}
