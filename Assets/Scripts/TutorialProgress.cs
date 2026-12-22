/// <summary>
/// Si el tutorial ya se vio (o si el jugador lo salteó). Mismo espíritu y misma
/// vida útil que `LockProgress`/`CrateProgress`: sobrevive a morir y a la tecla
/// R, y solo se borra con "Empezar de Nuevo".
///
/// POR QUÉ ES ESTÁTICO Y NO UN CAMPO. Morir recarga la escena, y el tutorial
/// vive en la misma escena que el nivel 1 (es un estado anterior, no un lugar
/// distinto). Si la marca viviera en un componente, cada muerte volvería a
/// soltar la explicación del lore desde el principio — que es la forma más
/// rápida de que alguien odie un tutorial.
/// </summary>
public static class TutorialProgress
{
    /// <summary>True cuando ya no hay que mostrarlo más en esta partida.</summary>
    public static bool Done { get; private set; }
    private static bool walkieTalkieIntroduced;

    internal static bool WalkieTalkieAvailable => Done || walkieTalkieIntroduced;

    internal static void MarkWalkieTalkieIntroduced()
    {
        walkieTalkieIntroduced = true;
    }

    public static void MarkDone()
    {
        Done = true;
    }

    /// <summary>EL EASTER EGG DEL GOBLIN ALIADO.
    ///
    /// Se prende cuando el jugador convierte un goblin en aliado y despues lo
    /// empuja con la daga por el agujero del meteorito. Ese goblin reaparece
    /// de su lado al empezar el piso 1 (ver `AllyGoblinArrival`).
    ///
    /// POR QUE ES UNA BANDERA Y NO EL GOBLIN GUARDADO. El tutorial y el piso 1
    /// son la MISMA escena recargada (ver `TutorialLevel`), y una recarga
    /// destruye todos los GameObjects. Llevarse el cuerpo seria imposible, y
    /// marcarlo con `DontDestroyOnLoad` traeria encima su IA, su barra, su
    /// collider y su Rigidbody a un nivel que todavia no existe — ademas de
    /// dejarlo parado en las coordenadas del techo mientras el nivel nuevo se
    /// genera debajo.
    ///
    /// Un goblin aliado no tiene estado propio que valga la pena conservar: lo
    /// que lo define es que esta convertido, y eso es exactamente un bit. Con
    /// la bandera, el piso 1 construye uno nuevo y lo convierte, que da el
    /// mismo resultado y no puede dejar entidades huerfanas.
    ///
    /// NO SE APAGA AL USARLA. El jugador que se gano el aliado no deberia
    /// perderlo por morirse en el piso 1 —morir en este juego no quita nada,
    /// que es medio el lore entero— asi que la bandera sigue puesta y cada
    /// carga del piso 1 vuelve a poner UN aliado. Como la escena se recarga
    /// entera, nunca hay dos a la vez.</summary>
    public static bool AllyGoblinRescued { get; private set; }

    public static void MarkAllyGoblinRescued()
    {
        AllyGoblinRescued = true;
    }


    // ------------------------------------------------- guardado de partidas
    //
    // Este estado es privado a proposito y asi tiene que seguir: nadie de
    // afuera deberia poder manosearlo. Lo unico que se abre es una puerta
    // chica para el guardado (ver `SaveSlots`), que necesita sacarlo entero y
    // volverlo a poner entero.

    public static void Import(bool done, bool allyGoblinRescued = false)
    {
        Done = done;
        walkieTalkieIntroduced = false;
        AllyGoblinRescued = allyGoblinRescued;
    }

    public static void ResetAll()
    {
        Done = false;
        walkieTalkieIntroduced = false;
        AllyGoblinRescued = false;
    }
}
