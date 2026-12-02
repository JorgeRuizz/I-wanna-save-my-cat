using System.Collections.Generic;

/// <summary>
/// Qué puertas pagadas del mapa procedural (ver `PaidRoomDoor`) ya se
/// pagaron en esta partida — mismo molde que `ChestProgress`/`CrateProgress`:
/// un registro por ID (acá, la celda de grilla donde cae la puerta, estable
/// mientras no cambie la semilla del mapa — ver `ProceduralLevelSeed`), para
/// que la tecla R (recarga la escena pero no debe borrar progreso) no la
/// vuelva a cobrar. Se resetea solo con "Empezar de Nuevo"
/// (`Shop.StartOver`).
/// </summary>
public static class DoorProgress
{
    private static readonly HashSet<string> paidDoorIds = new HashSet<string>();

    public static bool IsPaid(string doorId)
    {
        return !string.IsNullOrEmpty(doorId) && paidDoorIds.Contains(doorId);
    }

    public static void SetPaid(string doorId)
    {
        if (string.IsNullOrEmpty(doorId)) return;
        paidDoorIds.Add(doorId);
    }


    // ------------------------------------------------- guardado de partidas
    //
    // Este estado es privado a proposito y asi tiene que seguir: nadie de
    // afuera deberia poder manosearlo. Lo unico que se abre es una puerta
    // chica para el guardado (ver `SaveSlots`), que necesita sacarlo entero y
    // volverlo a poner entero.

    public static string[] ExportPaid()
    {
        string[] result = new string[paidDoorIds.Count];
        paidDoorIds.CopyTo(result);

        return result;
    }

    public static void ImportPaid(string[] ids)
    {
        paidDoorIds.Clear();
        if (ids == null) return;

        foreach (string id in ids)
        {
            if (!string.IsNullOrEmpty(id)) paidDoorIds.Add(id);
        }
    }

    public static void ResetAll()
    {
        paidDoorIds.Clear();
    }
}
