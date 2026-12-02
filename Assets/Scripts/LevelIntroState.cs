/// <summary>
/// Decide si al cargar la escena corresponde o no la presentación de cámara
/// del nivel (ver `LevelIntroSequence`).
///
/// El truco es que esto es ESTÁTICO: sobrevive a recargar la escena (igual
/// que `PlayerProgress`, `ChestProgress`, etc.) pero se reinicia al entrar
/// a Play. Eso es justo lo que hace falta para la regla que pidió el
/// usuario, porque la tecla R, el respawn en una ronda y "Empezar de Nuevo"
/// recargan TODOS la misma escena y desde adentro no se pueden distinguir:
///
/// - Arranca en `true`, así que la primerísima entrada a la partida la
///   reproduce.
/// - `ConsumeIfPending` la apaga apenas se reproduce una vez, así que
///   cualquier recarga posterior de la misma escena (R, respawn) NO la
///   repite.
/// - `Request` la vuelve a prender solo cuando de verdad se empieza un
///   nivel nuevo: al pasar de nivel (`LevelExitDoor.Advance`) y al empezar
///   una partida de cero (`Shop.StartOver`, que resetea todo el progreso).
/// </summary>
public static class LevelIntroState
{
    private static bool pending = true;

    public static bool IsPending => pending;

    public static bool ConsumeIfPending()
    {
        if (!pending) return false;

        pending = false;
        return true;
    }

    public static void Request()
    {
        pending = true;
    }
}
