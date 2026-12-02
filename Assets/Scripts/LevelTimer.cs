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

    public static void ResetAll()
    {
        running = false;
    }
}
