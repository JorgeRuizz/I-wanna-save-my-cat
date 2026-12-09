using UnityEngine;

/// <summary>Despacha las operaciones que los libros hacen sobre el desafío
/// activo. El índice 0 conserva BalanceMiniGame; el índice 1 usa El puente de
/// ceniza; el índice 2 usa El circuito de la clave (y mantiene sesiones viejas
/// de la torre compatibles). La ventana y el libro físico no necesitan conocer
/// sus físicas.</summary>
public static class BookMiniGameRuntime
{
    public static bool HasLiveChallenge => BalanceMiniGame.Live != null
        || AshBridgeMiniGame.Live != null
        || AscentMiniGame.Live != null
        || CircuitCodeMiniGame.Live != null
        || MedkitRushMiniGame.Live != null;

    public static bool IsLiveFor(int floor, int game)
    {
        // El indice 3 vive FUERA de `GamesPerFloor` a proposito: es el cuarto
        // minijuego, que todavia no pertenece a ningun piso (ver
        // `MedkitRushMiniGame`). Por eso no cuenta para los objetivos, el
        // estante ni los candados, pero si se guarda y se reanuda.
        if (game == 3)
            return MedkitRushMiniGame.Live != null
                && MedkitRushMiniGame.Live.Floor == floor;

        if (game == 2)
            return (CircuitCodeMiniGame.Live != null
                    && CircuitCodeMiniGame.Live.Floor == floor)
                || (AscentMiniGame.Live != null
                    && AscentMiniGame.Live.Floor == floor);

        if (game == 1)
            return AshBridgeMiniGame.Live != null
                && AshBridgeMiniGame.Live.Floor == floor;

        return game == 0 && BalanceMiniGame.Live != null
            && BalanceMiniGame.Live.Floor == floor;
    }

    /// <summary>Guarda el minijuego y devuelve al jugador a la pelea.
    ///
    /// ====================== POR QUE ES UN EMBUDO ======================
    ///
    /// Son dos pasos que SIEMPRE van juntos —pausar lo de adentro y cerrar la
    /// ventana— y antes estaban escritos de a pares en cada lugar que los
    /// necesitaba. Dos pasos sueltos repetidos son dos pasos que un día se
    /// escriben al revés, o se escribe uno solo: pausar sin cerrar deja al
    /// jugador mirando un minijuego congelado, y cerrar sin pausar le borra
    /// el intento.
    ///
    /// Lo llaman la ventanita de la pelea (su botón de "volver") y la araña
    /// cuando engancha al mago (ver `SpiderEscapePrompt.Show`).
    ///
    /// SE PAUSA, NO SE PIERDE: el intento queda guardado y se reanuda al
    /// volver a abrir el libro.</summary>
    public static void PauseAndReturnToFight()
    {
        PauseLive();
        AbilityBookWindow.CloseCurrent();
    }

    public static void PauseLive()
    {
        if (MedkitRushMiniGame.Live != null)
            MedkitRushMiniGame.Live.Pause();
        else if (CircuitCodeMiniGame.Live != null)
            CircuitCodeMiniGame.Live.Pause();
        else if (AscentMiniGame.Live != null)
            AscentMiniGame.Live.Pause();
        else if (AshBridgeMiniGame.Live != null)
            AshBridgeMiniGame.Live.Pause();
        else if (BalanceMiniGame.Live != null)
            BalanceMiniGame.PauseLive();
    }

    /// <summary>Reinicia el desafio vivo, si hay uno. Devuelve si hizo algo.
    ///
    /// MISMA FORMA QUE `PauseLive`: un solo lugar que sabe cual de los cinco
    /// esta corriendo. Quien aprieta la tecla no tiene por que conocerlos.</summary>
    public static bool RestartLive()
    {
        if (MedkitRushMiniGame.Live != null) MedkitRushMiniGame.Live.Restart();
        else if (CircuitCodeMiniGame.Live != null) CircuitCodeMiniGame.Live.Restart();
        else if (AscentMiniGame.Live != null) AscentMiniGame.Live.Restart();
        else if (AshBridgeMiniGame.Live != null) AshBridgeMiniGame.Live.Restart();
        else if (BalanceMiniGame.Live != null) BalanceMiniGame.Live.Restart();
        else return false;

        return true;
    }

    public static bool HasPausedSessionFor(int floor, int game)
    {
        return !IsLiveFor(floor, game)
            && AbilityBookProgress.LoadSession(floor, game) != null;
    }

    public static float ProgressFor(int floor, int game)
    {
        if (game == 3) return MedkitRushMiniGame.ProgressFor(floor);
        if (game == 2)
            return CircuitCodeMiniGame.Live != null
                ? CircuitCodeMiniGame.ProgressFor(floor)
                : AscentMiniGame.ProgressFor(floor);
        if (game == 1) return AshBridgeMiniGame.ProgressFor(floor);
        return BalanceMiniGame.ProgressFor(floor, game);
    }

    /// <summary>Cierra lo que haya abierto porque el jugador murió afuera.
    ///
    /// ====================== POR QUE NO ALCANZABA CON LO DE ANTES ======================
    ///
    /// La muerte llamaba a `KnowledgeBookPickup.PauseAbsorbedMinigameForPlayerDeath`,
    /// que recorre los libros SUELTOS DEL PISO. Un minijuego abierto desde el
    /// estante no tiene ningún `KnowledgeBookPickup`, así que ese barrido no
    /// encontraba nada, devolvía false y no cerraba nada — por eso el
    /// minijuego quedaba encima del menú de Game Over.
    ///
    /// Acá no se pregunta quién lo abrió: si hay una partida viva o una
    /// ventana abierta, se cierran. El Centro vuelve a la pelea porque el
    /// jugador murió en la pelea, y la cámara queda libre para la muerte.
    ///
    /// LA SESION SE GUARDA, no se tira. `Pause()` guarda y destruye, que es
    /// justo lo que hace falta: la ventana se va, el Centro sale, y el
    /// progreso del minijuego sigue ahí para retomarlo. Morir afuera no
    /// tiene por qué borrar lo que se llevaba resuelto adentro.</summary>
    /// <summary>El Centro que esta adentro de un libro ahora mismo, o null.
    ///
    /// Se expone porque ya habia dos lugares buscandolo con el mismo
    /// `FindObjectsOfType` + `IsBookReadingAbsorbed`, y con la ventanita de
    /// la pelea iban a ser tres.</summary>
    public static EnergyCenterEffects AbsorbedCenter()
    {
        EnergyCenterEffects[] centers = Object.FindObjectsOfType<EnergyCenterEffects>();
        for (int i = 0; i < centers.Length; i++)
        {
            if (centers[i] == null) continue;
            if (centers[i].IsBookReadingAbsorbed) return centers[i];
        }

        return null;
    }

    public static void CloseForPlayerDeath()
    {
        if (HasLiveChallenge) PauseLive();

        // El Centro sale del libro esté donde esté: la absorción es suya, no
        // del libro que la pidió (ver `EnergyCenterEffects.EndBookReading`).
        EnergyCenterEffects[] centers = Object.FindObjectsOfType<EnergyCenterEffects>();
        for (int i = 0; i < centers.Length; i++)
        {
            if (centers[i] == null) continue;
            if (!centers[i].IsBookReadingAbsorbed) continue;

            centers[i].EndBookReading();
        }

        if (AbilityBookWindow.Current != null) AbilityBookWindow.CloseCurrent();
    }

    public static bool ConsumeExitRequest(int floor, int game)
    {
        if (game == 3) return MedkitRushMiniGame.ConsumeExitRequest(floor);
        if (game == 2)
            return CircuitCodeMiniGame.ConsumeExitRequest(floor)
                || AscentMiniGame.ConsumeExitRequest(floor);
        if (game == 1) return AshBridgeMiniGame.ConsumeExitRequest(floor);
        return BalanceMiniGame.ConsumeExitRequest(floor, game);
    }
}
