using System.Collections.Generic;

/// <summary>
/// Qué candelabros ya están encendidos.
///
/// ====================== POR QUÉ HACÍA FALTA ======================
///
/// `Candelabra.lit` era un campo de instancia, y la tecla R recarga la escena:
/// el candelabro se reconstruía apagado y la sala volvía a oscurecerse. El
/// jugador había PAGADO por esa luz —cuesta energía— así que perderla al morir
/// es perder una compra, no un progreso de partida.
///
/// Mismo patrón que `CrateProgress` y `ChestProgress`: un estático que
/// sobrevive la recarga y que solo borra "Empezar de Nuevo".
///
/// ====================== EL ID ES EL SITIO, NO EL OBJETO ======================
///
/// Los candelabros los coloca `ProceduralLevelGenerator` desde la semilla del
/// nivel, así que al recargar nacen en las MISMAS celdas. No tienen nombre ni
/// identidad propia que sobreviva — el GameObject es nuevo— pero su posición sí
/// es la misma, y eso alcanza para reconocerlos.
///
/// Se redondea a celda entera a propósito: la posición exacta viene de un
/// `RandomSpotInZone` en coma flotante, y comparar flotantes entre dos
/// ejecuciones es pedir que un bit de diferencia pierda la luz.
///
/// Y VA CON EL PREFIJO DEL PISO (`LevelScopedId`), porque dos pisos distintos
/// pueden tener un candelabro en la misma celda y no son el mismo candelabro.
/// </summary>
public static class CandelabraProgress
{
    private static readonly HashSet<string> litIds = new HashSet<string>();

    private static string IdFor(UnityEngine.Vector2 position)
    {
        int x = UnityEngine.Mathf.RoundToInt(position.x);
        int y = UnityEngine.Mathf.RoundToInt(position.y);

        return LevelScopedId.For("candelabro:" + x + ":" + y);
    }

    public static bool IsLit(UnityEngine.Vector2 position)
    {
        return litIds.Contains(IdFor(position));
    }

    public static void SetLit(UnityEngine.Vector2 position)
    {
        litIds.Add(IdFor(position));
    }

    // ------------------------------------------------- guardado de partidas

    public static string[] ExportLit()
    {
        string[] result = new string[litIds.Count];
        litIds.CopyTo(result);

        return result;
    }

    public static void ImportLit(string[] ids)
    {
        litIds.Clear();
        if (ids == null) return;

        foreach (string id in ids)
        {
            if (!string.IsNullOrEmpty(id)) litIds.Add(id);
        }
    }

    public static void ResetAll() => litIds.Clear();
}
