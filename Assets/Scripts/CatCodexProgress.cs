/// <summary>
/// Qué entradas del Libro de Asistencia ya leyó el jugador.
///
/// ====================== LO ÚNICO QUE EL JUEGO NO SABÍA ======================
///
/// El catálogo no guarda qué está descubierto: eso se lo pregunta a los
/// sistemas que ya tienen la respuesta (ver `CatCodex`). Pero "¿ya abriste esta
/// página?" no lo sabe nadie más, y es exactamente lo que hace falta para poder
/// marcar las novedades.
///
/// Por eso este registro existe y por eso guarda tan poco: una lista de
/// identificadores leídos, y nada más.
///
/// ====================== POR QUÉ UNA SOLA CADENA ======================
///
/// `StaticFieldDump` —el mecanismo que lleva solo los `public static` al
/// guardado— no admite arreglos. Así que todo va en un `public static string`
/// separado por comas, que es el mismo truco que ya usan
/// `AbilityBookProgress.Assignments`, `MiniGameRewards` y `MiniGameCodes`.
///
/// Se eligió guardar los LEÍDOS y no los no-leídos a propósito: la lista de
/// leídos solo crece con lo que el jugador hizo, mientras que la de pendientes
/// crecería sola cada vez que alguien agregue contenido nuevo al catálogo — y
/// entonces habría que recordar inicializarla.
/// </summary>
public static class CatCodexProgress
{
    /// <summary>Los identificadores leídos, separados por comas. Es un
    /// `public static string` y por eso viaja solo en el guardado.</summary>
    public static string ReadEntries = "";

    private static readonly System.Collections.Generic.HashSet<string> read =
        new System.Collections.Generic.HashSet<string>();

    private static bool loaded;

    public static bool HasRead(string id)
    {
        if (string.IsNullOrEmpty(id)) return true;

        EnsureLoaded();

        return read.Contains(id);
    }

    /// <summary>Marca una entrada como leída. Idempotente: volver a abrir la
    /// misma página no duplica nada, que es uno de los criterios del
    /// encargo.</summary>
    public static void MarkRead(string id)
    {
        if (string.IsNullOrEmpty(id)) return;

        EnsureLoaded();

        if (!read.Add(id)) return;

        Save();
    }

    private static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;

        read.Clear();

        if (string.IsNullOrEmpty(ReadEntries)) return;

        foreach (string id in ReadEntries.Split(','))
        {
            if (string.IsNullOrEmpty(id)) continue;

            read.Add(id);
        }
    }

    private static void Save()
    {
        ReadEntries = string.Join(",", new System.Collections.Generic.List<string>(read).ToArray());
    }

    /// <summary>Todo sin leer otra vez. La llama "Empezar de Nuevo".</summary>
    public static void ResetAll()
    {
        read.Clear();
        loaded = true;
        ReadEntries = "";
    }

    /// <summary>Vuelve a leer del guardado. La llama la carga de una partida:
    /// sin esto, lo leído de la partida anterior se quedaría puesto.</summary>
    public static void Reload()
    {
        loaded = false;
        read.Clear();
    }
}
