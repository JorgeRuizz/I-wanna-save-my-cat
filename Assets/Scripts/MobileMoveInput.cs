using UnityEngine;

/// <summary>
/// La dirección que piden los botones del pad táctil de gameplay.
///
/// ====================== ES EL GEMELO DE `BookEscortInput` ======================
///
/// Mismo diseño y por los mismos motivos: se guarda POR EJE y no como una
/// lista de botones, así apretar arriba y derecha a la vez sale en diagonal
/// igual que el teclado, y soltar uno deja el otro andando. Y se apaga sola
/// si su pad no está en pantalla, en vez de confiar en que quien lo esconde
/// se acuerde de soltar las teclas.
///
/// ====================== POR QUE NO SE REUSA EL DEL LIBRO ======================
///
/// Porque contestan preguntas distintas y en momentos opuestos.
/// `BookEscortInput` es la puerta de atrás para cuando el teclado NO es del
/// mago (`PlayerInputLock` tomado, el jugador leyendo un libro), y por eso
/// PISA los ejes del teclado. Este es el teclado del celular: tiene que
/// trabajar en el juego normal, sin candado, y sumarse a lo que haya.
///
/// Compartirlos haría que el pad del libro mueva al mago en pleno gameplay, o
/// que este deje de funcionar en cuanto algo tome el candado — que es
/// justamente lo que el del libro viene a resolver.
/// </summary>
public static class MobileMoveInput
{
    private static Vector2 held;

    /// <summary>Si hay un pad en pantalla ahora mismo. Lo prende y lo apaga
    /// `MobileTouchHud` al construirlo y al destruirlo.</summary>
    public static bool PadVisible { get; set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        held = Vector2.zero;
        PadVisible = false;
    }

    /// <summary>La dirección que están pidiendo los botones, o cero.
    ///
    /// Cero también cuando no hay pad: un dedo que se levantó mientras el pad
    /// se destruía nunca manda su "arriba", y el mago se quedaría caminando
    /// solo para siempre.</summary>
    public static Vector2 Current => PadVisible && InputMode.IsTouch ? held : Vector2.zero;

    public static void Set(Vector2Int direction, bool down)
    {
        if (direction.x != 0) held.x = down ? direction.x : 0f;
        if (direction.y != 0) held.y = down ? direction.y : 0f;
    }

    /// <summary>La direccion entera de una vez, para la palanca.
    ///
    /// ====================== POR QUE NO VA POR `Set` ======================
    ///
    /// `Set` guarda eje por eje porque viene de botones: apretar arriba no
    /// tiene por que borrar lo que dijo el de la derecha. La palanca es lo
    /// contrario — un solo dedo que dice las dos cosas a la vez— y escrita
    /// por ejes dejaria el eje que vale cero con el valor anterior pegado.
    ///
    /// SE ESPERA UN VECTOR YA NORMALIZADO, y eso lo decide quien llama. El
    /// jugador no camina mas despacio por empujar poco: `PlayerController`
    /// normaliza la direccion antes de aplicarle la velocidad, asi que la
    /// magnitud solo serviria para que el modo por casillas —que compara
    /// contra 0.5— no reconociera un empujon corto. Ver `MobileMoveStick`.</summary>
    public static void SetVector(Vector2 direction)
    {
        held = direction;
    }

    public static void ReleaseAll()
    {
        held = Vector2.zero;
    }
}
