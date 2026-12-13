using UnityEngine;

/// <summary>
/// Las direcciones que piden los botones del pad táctil DE UN MINIJUEGO.
///
/// ====================== POR QUE UN CANAL APARTE ======================
///
/// Hay tres pads en el juego y cada uno mueve otra cosa:
///
///   - `BookEscortInput` mueve AL MAGO mientras el libro está abierto, que es
///     lo único que lo puede mover con el teclado tomado por el minijuego.
///   - `MobileMoveInput` mueve al mago en la pelea normal, en el celular.
///   - este mueve lo que se juega ADENTRO del minijuego.
///
/// Compartirlos sería mandar el mismo gesto a dos sitios: el dedo que endereza
/// la bola del puente también haría caminar al mago hacia la Grieta, que es
/// exactamente lo que la Fase 5 del plan pide no hacer ("no enviar el mismo
/// gesto al minijuego y al mundo a la vez").
///
/// ====================== MANTENIDO Y DE A PASOS ======================
///
/// Los dos minijuegos que necesitan direcciones las piden distinto:
///
///   - El puente de ceniza lee una dirección MANTENIDA: mientras el dedo esté
///     apoyado, endereza la bola un poquito (es más suave que un golpe de
///     daga, ver `AshBridgeMiniGame`).
///   - El circuito de la clave da UN PASO por pulsación, de loseta a loseta.
///
/// Por eso el canal guarda las dos cosas: el eje mantenido y una cola de un
/// paso. Pedirle al circuito que lea el eje mantenido lo haría cruzar el
/// tablero entero con un dedo apoyado.
/// </summary>
public static class MiniGameTouchInput
{
    private static Vector2 held;
    private static Vector2Int pendingStep;
    private static bool hasStep;

    /// <summary>Si hay un pad de minijuego en pantalla. Lo prende y lo apaga
    /// `MiniGameTouchPad`.</summary>
    public static bool PadVisible { get; set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        held = Vector2.zero;
        pendingStep = Vector2Int.zero;
        hasStep = false;
        PadVisible = false;
    }

    /// <summary>La dirección mantenida, o cero. Cero también sin pad: un dedo
    /// que se levanta mientras el libro se cierra nunca manda su "arriba".</summary>
    public static Vector2 Current => PadVisible && InputMode.IsTouch ? held : Vector2.zero;

    public static void Set(Vector2Int direction, bool down)
    {
        if (direction.x != 0) held.x = down ? direction.x : 0f;
        if (direction.y != 0) held.y = down ? direction.y : 0f;

        // La pulsación —no el mantener— es la que vale como paso.
        if (!down) return;

        pendingStep = direction;
        hasStep = true;
    }

    /// <summary>Saca el paso pendiente, si hay. Se consume: una pulsación es
    /// un paso, no un paso por cuadro mientras el dedo siga apoyado.</summary>
    public static bool ConsumeStep(out Vector2Int direction)
    {
        direction = pendingStep;

        if (!hasStep || !PadVisible || !InputMode.IsTouch)
        {
            hasStep = false;
            return false;
        }

        hasStep = false;
        return true;
    }

    public static void ReleaseAll()
    {
        held = Vector2.zero;
        hasStep = false;
    }
}
