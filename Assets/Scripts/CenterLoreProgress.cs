/// <summary>
/// Qué cosas ya le contó el Centro de Energía al jugador, para que no las
/// vuelva a contar.
///
/// UNA CLASE APARTE Y SOLO CON BOOLEANOS, igual que `EnergyCenterProgress`: así
/// el guardado la levanta entera con `StaticFieldDump.Capture` y agregar un tema
/// nuevo no obliga a tocar `SaveData` ni `SaveSlots`. Si estas marcas vivieran
/// dentro de `CenterVoice` —que además tiene cola y un objeto vivo— el volcado
/// se llevaría cosas que no son estado de partida.
///
/// Sobrevive a morir y a la tecla R, igual que `TutorialProgress`: un jugador
/// que muere en el piso 3 no tiene por qué volver a escuchar qué es una grieta.
/// Se borra solo con "Empezar de Nuevo".
/// </summary>
public static class CenterLoreProgress
{
    /// <summary>Qué se hace en un piso: apagar las grietas.</summary>
    public static bool FloorToldOnce;

    /// <summary>Qué es una grieta y por qué no sirve contar enemigos.</summary>
    public static bool RiftsToldOnce;

    /// <summary>A quién viene buscando la horda de verdad.</summary>
    public static bool HordeToldOnce;

    /// <summary>Que una grieta muerta deja un guardián.</summary>
    public static bool BossToldOnce;

    /// <summary>Que son tres llaves y que la puerta no acepta otra cosa.</summary>
    public static bool KeysToldOnce;

    /// <summary>Que descifrar un sello lleva tiempo y hay que quedarse cerca.</summary>
    public static bool SealsToldOnce;

    /// <summary>Que el Centro no se defiende solo.</summary>
    public static bool EscortToldOnce;

    /// <summary>Que lo aprendido baja con el jugador de piso en piso.</summary>
    public static bool ProgressToldOnce;

    public static void ResetAll()
    {
        FloorToldOnce = false;
        RiftsToldOnce = false;
        HordeToldOnce = false;
        BossToldOnce = false;
        KeysToldOnce = false;
        SealsToldOnce = false;
        EscortToldOnce = false;
        ProgressToldOnce = false;
    }
}
