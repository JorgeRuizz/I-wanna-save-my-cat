using UnityEngine;

/// <summary>
/// Cronómetro del nivel actual (Item 22 del backlog) — el objetivo pasa a
/// ser también terminar el nivel en el menor tiempo posible, con un ranking
/// local por nivel (ver `LevelRanking`). Usa `Time.time` (no
/// `Time.realtimeSinceStartup`) a propósito: así se pausa solo mientras el
/// juego esté en pausa de verdad (`Time.timeScale = 0`, ej. con la Tienda
/// abierta) — el tiempo de menú no debería contar para un cronómetro de
/// "qué tan rápido jugás".
///
/// Arranca una sola vez por nivel (`RoundManager.Start()` llama a
/// `StartIfNeeded`) y sigue corriendo a través de muertes/reintentos dentro
/// del mismo intento — morir y reintentar es parte del desafío, no algo que
/// deba "pausar" el reloj. Se reinicia en los dos únicos momentos en que de
/// verdad arranca un nivel nuevo: "Empezar de Nuevo" (`Shop.StartOver`) y
/// al cruzar la puerta final hacia el próximo nivel (`LevelExitDoor.
/// Advance`, que primero guarda el tiempo de ESTE nivel y recién después
/// llama a `ResetAll`).
/// </summary>
public static class LevelTimer
{
    private static float startTime;
    private static bool running;

    public static void StartIfNeeded()
    {
        if (running) return;

        startTime = Time.time;
        running = true;
    }

    public static float ElapsedSeconds => running ? Time.time - startTime : 0f;

    // ====================== EL TOTAL DE LA PARTIDA ======================
    //
    // Pedido: "tiempo de juego real acumulado, que persista, no debe
    // perderse, pues es indicador de que tan bien te pasaste el nivel y
    // todas sus rondas y desafios".
    //
    // Este cronometro sigue siendo el del PISO —se reinicia al cruzar la
    // puerta y es el que alimenta el ranking local— y el total vive aparte,
    // en `PlayerProgress`, que es lo que entra al archivo guardado.

    /// <summary>Lo jugado en toda la partida, contando el tramo que corre
    /// ahora mismo.</summary>
    public static float TotalPlayedSeconds =>
        PlayerProgress.PlayedSeconds + ElapsedSeconds;

    /// <summary>Deposita en el total lo corrido hasta ahora y sigue
    /// contando desde cero.
    ///
    /// ====================== POR QUE DEPOSITAR Y NO SUMAR POR CUADRO ======================
    ///
    /// Sumar `Time.deltaTime` todos los cuadros daria lo mismo y costaria un
    /// dueño: esta clase es estatica y no tiene `Update`, asi que habria que
    /// colgarle el conteo a algun componente que exista siempre — y el dia
    /// que ese componente falte en una escena, el reloj deja de contar sin
    /// que nada falle.
    ///
    /// Depositando no hay dueño: el tramo vivo se calcula solo
    /// (`ElapsedSeconds`) y solo hay que guardarlo cuando el tramo termina o
    /// cuando la partida se escribe al disco.
    ///
    /// ES SEGURO LLAMARLO DE MAS: al depositar, el tramo arranca de nuevo
    /// desde ahora, asi que dos depositos seguidos no cuentan dos veces.</summary>
    public static void Bank()
    {
        if (!running) return;

        PlayerProgress.PlayedSeconds += Time.time - startTime;
        startTime = Time.time;
    }

    /// <summary>Apaga el cronometro del piso.
    ///
    /// NO DEPOSITA, y es a proposito: de sus tres llamadores, dos NO quieren
    /// que lo haga. Al empezar de nuevo, `PlayerProgress` ya se puso en cero
    /// y depositar le volveria a meter el tiempo de la partida vieja; al
    /// cargar, el total acaba de salir del archivo y depositar le sumaria lo
    /// que corria en la partida anterior. El unico que si quiere depositar
    /// —cruzar la puerta— llama a `Bank` por su cuenta, justo antes.</summary>
    public static void ResetAll()
    {
        running = false;
    }
}
