using System.Collections.Generic;

/// <summary>
/// Qué candados de la puerta de salida ya están abiertos, y de qué Grietas ya
/// salió la llave. Guardado por el ID de cada Grieta.
///
/// POR QUÉ TIENE QUE SER ESTÁTICO. Antes esto vivía como un campo de instancia
/// en `SpawnPointObjective` (`IsUnlocked`), y los campos de instancia mueren
/// con la escena. Morir recarga la escena, así que todos los candados que el
/// jugador ya había abierto volvían a cerrarse — y eso es mucho peor que un
/// retroceso de progreso: la llave de una Grieta la suelta su jefe UNA sola
/// vez, y esa Grieta ya está rota. O sea que no había forma de volver a
/// conseguirla y la partida quedaba imposible de terminar.
///
/// Mismo espíritu y misma vida útil que `CrateProgress` y `ChestProgress`:
/// sobrevive a la tecla R y a morir, y solo se borra con "Empezar de Nuevo".
///
/// LAS DOS COSAS QUE GUARDA SON DISTINTAS a propósito:
///
/// - `Unlocked` — la llave ya se usó. El candado está abierto para siempre.
/// - `KeyDropped` — el jefe ya soltó la llave, pero el jugador todavía no la
///   levantó. Hace falta aparte porque si muere con la llave todavía tirada en
///   el piso, al recargar la escena esa llave desaparece: sin este registro no
///   habría manera de saber que hay que reponerla.
/// - `KeyInserted` — la llave ya llegó al candado, pero el minijuego asociado
///   puede seguir pendiente. No equivale a candado abierto.
/// </summary>
public static class LockProgress
{
    private static readonly HashSet<string> unlockedRifts = new HashSet<string>();
    private static readonly HashSet<string> droppedKeys = new HashSet<string>();
    private static readonly HashSet<string> insertedKeys = new HashSet<string>();

    public static bool IsUnlocked(string riftId)
    {
        return !string.IsNullOrEmpty(riftId) && unlockedRifts.Contains(riftId);
    }

    public static void SetUnlocked(string riftId)
    {
        if (string.IsNullOrEmpty(riftId)) return;

        unlockedRifts.Add(riftId);

        // Una vez usada, la llave deja de estar pendiente de recoger.
        droppedKeys.Remove(riftId);
        insertedKeys.Remove(riftId);
    }

    /// <summary>True si el jefe de esa Grieta ya soltó su llave y nadie la
    /// levantó todavía.</summary>
    public static bool IsKeyPending(string riftId)
    {
        return !string.IsNullOrEmpty(riftId) && droppedKeys.Contains(riftId);
    }

    public static void SetKeyDropped(string riftId)
    {
        if (string.IsNullOrEmpty(riftId)) return;
        if (unlockedRifts.Contains(riftId) || insertedKeys.Contains(riftId)) return;

        droppedKeys.Add(riftId);
    }

    /// <summary>La llave llegó a su candado, pero todavía puede faltar la
    /// victoria del minijuego asociado. Este estado es distinto de recogida
    /// (dropped) y de candado abierto (unlocked), y sobrevive al guardado.</summary>
    public static bool IsKeyInserted(string riftId)
    {
        return !string.IsNullOrEmpty(riftId) && insertedKeys.Contains(riftId);
    }

    public static bool SetKeyInserted(string riftId)
    {
        if (string.IsNullOrEmpty(riftId) || unlockedRifts.Contains(riftId)) return false;
        bool changed = insertedKeys.Add(riftId);
        changed |= droppedKeys.Remove(riftId);
        return changed;
    }

    /// <summary>Migración de ranuras guardadas antes del requisito de minijuego:
    /// una apertura antigua prueba que la llave llegó, así que se conserva como
    /// insertada mientras se espera la victoria correspondiente.</summary>
    public static bool RevertUnlockedToInserted(string riftId)
    {
        if (string.IsNullOrEmpty(riftId) || !unlockedRifts.Remove(riftId)) return false;
        droppedKeys.Remove(riftId);
        insertedKeys.Add(riftId);
        return true;
    }

    /// <summary>Vuelve a cerrar el candado de UNA Grieta. La usa el castigo de
    /// "perdiste contra el jefe" (ver `LastStandPunishment`), que revive esa
    /// Grieta entera: si vuelve a estar viva, su llave vuelve a estar por
    /// ganarse, y dejar el candado abierto regalaría un tercio de la puerta.</summary>
    public static void ClearRift(string riftId)
    {
        if (string.IsNullOrEmpty(riftId)) return;

        unlockedRifts.Remove(riftId);
        droppedKeys.Remove(riftId);
        insertedKeys.Remove(riftId);
    }


    // ------------------------------------------------- guardado de partidas
    //
    // Este estado es privado a proposito y asi tiene que seguir: nadie de
    // afuera deberia poder manosearlo. Lo unico que se abre es una puerta
    // chica para el guardado (ver `SaveSlots`), que necesita sacarlo entero y
    // volverlo a poner entero.

    public static void Export(out string[] unlocked, out string[] keysDropped)
    {
        string[] ignoredInserted;
        Export(out unlocked, out keysDropped, out ignoredInserted);
    }

    public static void Export(out string[] unlocked, out string[] keysDropped, out string[] keysInserted)
    {
        unlocked = new string[unlockedRifts.Count];
        unlockedRifts.CopyTo(unlocked);

        keysDropped = new string[droppedKeys.Count];
        droppedKeys.CopyTo(keysDropped);

        keysInserted = new string[insertedKeys.Count];
        insertedKeys.CopyTo(keysInserted);
    }

    public static void Import(string[] unlocked, string[] keysDropped)
    {
        Import(unlocked, keysDropped, null);
    }

    public static void Import(string[] unlocked, string[] keysDropped, string[] keysInserted)
    {
        unlockedRifts.Clear();
        droppedKeys.Clear();
        insertedKeys.Clear();

        if (unlocked != null)
        {
            foreach (string id in unlocked)
            {
                if (!string.IsNullOrEmpty(id)) unlockedRifts.Add(id);
            }
        }

        if (keysDropped != null)
        {
            foreach (string id in keysDropped)
            {
                if (!string.IsNullOrEmpty(id)) droppedKeys.Add(id);
            }
        }

        if (keysInserted != null)
        {
            foreach (string id in keysInserted)
            {
                if (!string.IsNullOrEmpty(id) && !unlockedRifts.Contains(id))
                {
                    insertedKeys.Add(id);
                    droppedKeys.Remove(id);
                }
            }
        }
    }

    public static void ResetAll()
    {
        unlockedRifts.Clear();
        droppedKeys.Clear();
        insertedKeys.Clear();
    }
}
