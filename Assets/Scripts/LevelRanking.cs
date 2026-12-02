using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ranking LOCAL de mejores tiempos por nivel (Item 22 del backlog) — vive
/// en `PlayerPrefs` (persiste entre sesiones del juego/reinicios de Unity,
/// a diferencia de un campo estático común que se perdería al cerrar). Por
/// ahora los nombres se generan solos ("Jugador N") — el usuario aclaró que
/// más adelante se cambia por un cuadro de texto real donde el jugador
/// escriba el suyo, sin tocar el resto de este sistema (`SaveTime` ya
/// recibe el nombre como parámetro, nada más hay que cambiar quién lo
/// genera).
///
/// A propósito NO se borra con "Empezar de Nuevo" (`Shop.StartOver`) — un
/// ranking de mejores tiempos tiene que sobrevivir intentos nuevos, si no
/// pierde el sentido de ser un ranking.
/// </summary>
public static class LevelRanking
{
    private const int MaxEntries = 10;

    [System.Serializable]
    public class Entry
    {
        public string playerName;
        public float seconds;
    }

    [System.Serializable]
    private class EntryList
    {
        public List<Entry> entries = new List<Entry>();
    }

    private static string Key(int levelNumber) => $"LevelRanking_{levelNumber}";

    public static List<Entry> GetTopTimes(int levelNumber)
    {
        return Load(levelNumber).entries;
    }

    /// <summary>Guarda un tiempo nuevo, ordena de menor a mayor y recorta a
    /// las mejores `MaxEntries` — devuelve en qué puesto quedó (1 = el
    /// mejor tiempo de todos, 0 = no entró en el top) para poder mostrar
    /// algo como "¡Nuevo récord!" si corresponde.</summary>
    public static int SaveTime(int levelNumber, string playerName, float seconds)
    {
        EntryList list = Load(levelNumber);
        Entry newEntry = new Entry { playerName = playerName, seconds = seconds };
        list.entries.Add(newEntry);
        list.entries.Sort((a, b) => a.seconds.CompareTo(b.seconds));
        if (list.entries.Count > MaxEntries) list.entries.RemoveRange(MaxEntries, list.entries.Count - MaxEntries);

        PlayerPrefs.SetString(Key(levelNumber), JsonUtility.ToJson(list));
        PlayerPrefs.Save();

        return list.entries.IndexOf(newEntry) + 1;
    }

    /// <summary>Nombre automático — "Jugador N", donde N es cuántos
    /// intentos de ESTE nivel ya quedaron guardados en el ranking (más 1).
    /// Reemplazar esto por un nombre tipeado a mano es el único cambio que
    /// hace falta el día que se agregue esa pantalla — `SaveTime` ya toma
    /// cualquier string.</summary>
    public static string GenerateAutoName(int levelNumber)
    {
        return $"Jugador {Load(levelNumber).entries.Count + 1}";
    }

    private static EntryList Load(int levelNumber)
    {
        string json = PlayerPrefs.GetString(Key(levelNumber), "");
        if (string.IsNullOrEmpty(json)) return new EntryList();

        EntryList list = JsonUtility.FromJson<EntryList>(json);
        return list ?? new EntryList();
    }

    /// <summary>Borra el ranking de UN nivel puntual — no la usa nada hoy
    /// (a propósito, ver el comentario de arriba), queda para el día que
    /// haga falta un botón de "borrar mi ranking" o similar.</summary>
    public static void ClearLevel(int levelNumber)
    {
        PlayerPrefs.DeleteKey(Key(levelNumber));
    }
}
