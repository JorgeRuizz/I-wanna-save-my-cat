using UnityEngine;

/// <summary>
/// Las cuatro flechas de la ventanita del minijuego: lo único que puede mover
/// al mago mientras el libro está abierto.
///
/// ====================== POR QUE HACE FALTA UN CANAL APARTE ======================
///
/// Con el libro abierto, WASD y las flechas del teclado son de la bola del
/// minijuego, no del mago — eso es `PlayerInputLock`, y está bien así. Pero
/// la ronda sigue corriendo: el mago se queda parado recibiendo golpes sin
/// poder esquivar nada.
///
/// Lo que NO se puede hacer es aflojar el bloqueo: el teclado ya está
/// ocupado. Entonces el movimiento entra por otra puerta — cuatro botones en
/// la ventanita de la pelea — y esta clase es esa puerta.
///
/// ====================== SOLO CON EL PAD A LA VISTA ======================
///
/// `PlayerInputLock` lo toman varias cosas: el aturdimiento eléctrico, el
/// arpón de la araña, el panel de trampas, la captura del nombre de una
/// ranura. Si este canal moviera al mago en cualquier bloqueo, el arpón de
/// la araña dejaría de atrapar a nadie.
///
/// Por eso `Current` se apaga sola si el pad no está en pantalla, en vez de
/// confiar en que quien la prende se acuerde de apagarla.
///
/// LA PREGUNTA ES POR EL PAD Y NO POR UNA VENTANA EN PARTICULAR. Antes decía
/// `AbilityBookWindow.IsOpen`, y eso ataba las flechas a UNA de las ventanas
/// que abren la vista viva: cualquier otra que la abriera —el libro de
/// asistencia de L2-13— mostraba el pad y no movía nada, con el mago clavado
/// mientras el mundo seguía. El dueño del pad es `PlayerPreviewWindow`, así
/// que es quien contesta.
/// </summary>
public static class BookEscortInput
{
    private static Vector2 held;

    /// <summary>La dirección que están pidiendo los botones, o cero.</summary>
    public static Vector2 Current => PlayerPreviewWindow.WalkingControlsVisible
        ? held : Vector2.zero;

    /// <summary>Prende o apaga una de las cuatro direcciones.
    ///
    /// SE GUARDA POR EJE Y NO COMO UNA LISTA DE BOTONES para que apretar
    /// arriba y derecha a la vez salga en diagonal, igual que el teclado.
    /// Soltar uno de los dos deja el otro andando, que es lo que uno espera
    /// de un pad.</summary>
    public static void Set(Vector2Int direction, bool down)
    {
        if (direction.x != 0) held.x = down ? direction.x : 0f;
        if (direction.y != 0) held.y = down ? direction.y : 0f;
    }

    /// <summary>Suelta todo. La llama la ventanita al cerrarse: un botón que
    /// se destruye mientras está apretado nunca manda su "arriba", y el mago
    /// se quedaría caminando solo para siempre.</summary>
    public static void ReleaseAll()
    {
        held = Vector2.zero;
    }
}
