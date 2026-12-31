/// <summary>
/// El NIVEL 0: el techo de la torre, donde pasa el tutorial.
///
/// POR QUE ES UN ESTADO Y NO UNA ESCENA APARTE. En este juego los diez niveles
/// YA son la misma escena: `LevelExitDoor.Advance` hace `LoadScene` del mismo
/// nombre y lo que cambia es el contador y la generacion (ver `ChakraProgress`).
/// El techo encaja en ese patron exacto, como el nivel anterior al primero. Una
/// escena nueva habria que mantenerla en paralelo —el Canvas, el jugador, la
/// tienda, el HUD— y el dia que las dos se separen el tutorial empieza a
/// explicar un juego que ya no existe.
///
/// Lo que hace la bandera, concretamente: mientras este prendida,
/// `ProceduralLevelGenerator` arma un techo plano en vez de un laberinto de
/// salas, y no pone nada de lo que un nivel normal pone (ni Grietas, ni cofres,
/// ni huecos, ni lava, ni enemigos por oleadas). Lo que pasa arriba del techo lo
/// guiona `RooftopTutorial`, paso por paso.
///
/// Se apaga sola cuando el jugador entra por el hueco al nivel 1, y solo vuelve
/// a prenderse con "Empezar de Nuevo".
/// </summary>
public static class TutorialLevel
{
    /// <summary>True mientras la partida este en el techo.
    ///
    /// Arranca mirando `TutorialProgress`: si el tutorial ya se vio (o se
    /// salteo) en esta partida, el nivel 0 no existe y se empieza en el 1.
    /// Importa que sea asi y no un bool suelto, porque morir recarga la escena
    /// y sin esto el jugador volveria al techo cada vez que lo matan.</summary>
    public static bool IsActive => !TutorialProgress.Done;

    /// <summary>Lo llama el final del tutorial, cuando el jugador se tira por
    /// el hueco del meteorito.</summary>
    public static void Finish()
    {
        // El agujero del meteorito se queda en el techo: en el nivel 1 esas
        // celdas son un hueco cualquiera. Ver `TutorialHoleSite.Forget`.
        TutorialHoleSite.Forget();

        TutorialProgress.MarkDone();
    }
}
