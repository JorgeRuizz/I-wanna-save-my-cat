using System.Collections.Generic;

/// <summary>
/// Qué objetos rompibles ya se rompieron (cajas y estantes de libros, ver
/// BreakableLootObjectBase), guardado por un ID propio de cada uno — mismo
/// espíritu que ChestProgress: estático para sobrevivir la tecla R (uno ya
/// roto sigue roto), y solo se borra con "Empezar de Nuevo" (Shop.StartOver).
/// Un objeto roto NO se puede volver a romper ni vuelve a aparecer hasta ese
/// reseteo completo — a diferencia del cofre, que sí se puede volver a abrir
/// en la siguiente ronda récord.
/// </summary>
public static class CrateProgress
{
    private static readonly HashSet<string> brokenIds = new HashSet<string>();

    public static bool IsBroken(string crateId) => brokenIds.Contains(crateId);

    public static void SetBroken(string crateId) => brokenIds.Add(crateId);

    /// <summary>Usado por el castigo de "perdiste contra el jefe de la
    /// Grieta" (ver `LastStandPunishment`) — vuelve a dejar esta Grieta
    /// puntual como "no rota" sin tocar el resto. A diferencia de
    /// `ResetAll()` (que es "Empezar de Nuevo", lo borra todo), esto es
    /// quirúrgico: una sola Grieta, en medio de la misma partida.</summary>
    public static void ClearBroken(string crateId) => brokenIds.Remove(crateId);


    // ------------------------------------------------- guardado de partidas
    //
    // Este estado es privado a proposito y asi tiene que seguir: nadie de
    // afuera deberia poder manosearlo. Lo unico que se abre es una puerta
    // chica para el guardado (ver `SaveSlots`), que necesita sacarlo entero y
    // volverlo a poner entero.

    public static string[] ExportBroken()
    {
        string[] result = new string[brokenIds.Count];
        brokenIds.CopyTo(result);

        return result;
    }

    public static void ImportBroken(string[] ids)
    {
        brokenIds.Clear();
        if (ids == null) return;

        foreach (string id in ids)
        {
            if (!string.IsNullOrEmpty(id)) brokenIds.Add(id);
        }
    }

    public static void ResetAll() => brokenIds.Clear();
}
