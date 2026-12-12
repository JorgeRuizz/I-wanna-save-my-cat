using UnityEngine;

/// <summary>Con qué se está jugando: teclado y mouse, o la pantalla.</summary>
public enum InputModeKind
{
    Pointer = 0,
    Touch = 1
}

/// <summary>
/// Quién manda los controles en esta ejecución.
///
/// ====================== POR QUE SE PREGUNTA ======================
///
/// Pedido: "para debug y pruebas en pc de los botones del móvil quiero que al
/// principio antes de todo me pregunte si estoy en pc o móvil (después
/// haremos varias versiones o detección automática)".
///
/// O sea que esto es, a propósito, una decisión del jugador y no una
/// detección. Los controles táctiles no se pueden probar en el teléfono cada
/// vez que se mueve un botón: hay que poder prenderlos en la máquina donde se
/// programa. `Application.isMobilePlatform` queda como el valor PREFERIDO del
/// cartel, no como la respuesta — en un teléfono la opción que viene marcada
/// es la correcta, y en la PC se puede elegir la otra para mirar el HUD móvil.
///
/// ====================== UNA SOLA PREGUNTA, UN SOLO LUGAR ======================
///
/// Todo lo táctil pregunta acá y nada más que acá. Repartir
/// `Application.isMobilePlatform` por los scripts sería tener la mitad del
/// juego en modo teléfono y la otra mitad en modo PC el día que se quiera
/// probar algo, que es exactamente lo que este cartel viene a evitar.
/// </summary>
public static class InputMode
{
    /// <summary>Dónde se recuerda la última elección. Es una preferencia de la
    /// MAQUINA, no del progreso: no entra en las ranuras de guardado ni viaja
    /// con la partida (ver la Fase 7 de `PLAN_VERSION_MOVIL.md`).</summary>
    private const string PrefKey = "wvg.inputMode";

    private static bool chosen;
    private static InputModeKind current;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        // Los estáticos sobreviven a recargar la escena, así que sin esto una
        // partida nueva arrastraría la elección de la anterior sin preguntar.
        chosen = false;
        current = Preferred;
    }

    /// <summary>Lo que viene marcado en el cartel: lo que la plataforma dice,
    /// o lo último que se eligió en esta máquina si ya hubo una elección.</summary>
    public static InputModeKind Preferred
    {
        get
        {
            if (PlayerPrefs.HasKey(PrefKey))
            {
                return PlayerPrefs.GetInt(PrefKey) == (int)InputModeKind.Touch
                    ? InputModeKind.Touch
                    : InputModeKind.Pointer;
            }

            return Application.isMobilePlatform ? InputModeKind.Touch : InputModeKind.Pointer;
        }
    }

    /// <summary>El modo de esta ejecución. Antes de que el jugador elija vale
    /// lo preferido, para que nada quede en un estado indefinido si el cartel
    /// no se llega a mostrar (una escena sin Canvas, por ejemplo).</summary>
    public static InputModeKind Current => chosen ? current : Preferred;

    /// <summary>True si los controles son de pantalla. Esta es la pregunta que
    /// hace el resto del juego.</summary>
    public static bool IsTouch => Current == InputModeKind.Touch;

    /// <summary>True si hay mouse y teclado de verdad.</summary>
    public static bool IsPointer => !IsTouch;

    /// <summary>Si el jugador ya contestó en esta ejecución.</summary>
    public static bool Chosen => chosen;

    public static void Select(InputModeKind mode)
    {
        chosen = true;
        current = mode;

        PlayerPrefs.SetInt(PrefKey, (int)mode);
        PlayerPrefs.Save();
    }
}
