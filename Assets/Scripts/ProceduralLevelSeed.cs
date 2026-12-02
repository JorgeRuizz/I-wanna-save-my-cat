/// <summary>
/// Semilla fija para el mapa procedural del intento actual (ver
/// `ProceduralLevelGenerator`) — mismo motivo que `ChestProgress`/
/// `ChakraProgress`: morir y reintentar (tecla R) puede recargar la escena,
/// lo que volvería a correr el generador. Si cada recarga tirara una
/// semilla nueva, el mapa cambiaría de forma por completo a mitad de
/// partida y todo lo que ya se pagó/rompió (puertas, Grietas) quedaría
/// referido a un mapa que ya no existe. Por eso la semilla se elige UNA
/// sola vez por intento (la primera vez que se pide, ver `EnsureSeed`) y se
/// mantiene igual en cada recarga de esta misma partida — solo se resetea
/// con "Empezar de Nuevo" (`Shop.StartOver`).
/// </summary>
public static class ProceduralLevelSeed
{
    private static bool hasSeed;
    private static int seed;

    public static int Seed
    {
        get
        {
            EnsureSeed();
            return seed;
        }
    }

    public static void EnsureSeed()
    {
        if (hasSeed) return;

        seed = System.Guid.NewGuid().GetHashCode();
        hasSeed = true;
    }


    // ------------------------------------------------- guardado de partidas
    //
    // Este estado es privado a proposito y asi tiene que seguir: nadie de
    // afuera deberia poder manosearlo. Lo unico que se abre es una puerta
    // chica para el guardado (ver `SaveSlots`), que necesita sacarlo entero y
    // volverlo a poner entero.

    /// <summary>Si ya hay semilla sorteada. El guardado necesita distinguir
    /// "todavia no se sorteo" de "la semilla es 0", que es un valor legitimo.</summary>
    public static bool HasSeed => hasSeed;

    public static void Import(int value, bool has)
    {
        seed = value;
        hasSeed = has;
    }

    public static void ResetAll()
    {
        hasSeed = false;
    }
}
