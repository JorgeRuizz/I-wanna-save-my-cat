using UnityEngine;

/// <summary>
/// El pad de direcciones de un minijuego, abajo a la izquierda de la página.
///
/// ====================== SOLO DONDE HACE FALTA ======================
///
/// No lo llevan los tres minijuegos del piso: solo los dos que de verdad leen
/// direcciones.
///
///   - El puente de ceniza las usa MANTENIDAS, para enderezar la bola con un
///     empujón más suave que un golpe de daga.
///   - El circuito de la clave las usa DE A PASOS, de loseta a loseta.
///   - El peso del mundo no las usa: se juega entero con la daga, o sea
///     apuntando y tocando, y un pad ahí sería un control muerto tapando
///     tablero.
///
/// ====================== ES EL MISMO PAD DEL MAGO ======================
///
/// Mismo dibujo, mismos tres caminos de soltar, mismo código
/// (`MobileMovePad.Build` con otro destino): lo único distinto es el tamaño y
/// a quién le habla. Y el tamaño cambia por una razón medible — la página del
/// libro mide unos 318 de ancho, así que el pad del pulgar de 54 se comería
/// más de la mitad del tablero.
/// </summary>
public class MiniGameTouchPad : MonoBehaviour
{
    /// <summary>Lado de cada flecha. Más chico que el del mago (54) porque
    /// esto vive adentro de la página, y más grande que el de la ventanita de
    /// la pelea (17) porque acá se juega, no se esquiva de refilón.</summary>
    private const float ButtonSize = 34f;
    private const float Margin = 8f;

    /// <summary>Pone el pad en esta página si el modo es celular. Devuelve el
    /// objeto creado, o null si no hacía falta.</summary>
    public static GameObject Ensure(Transform page)
    {
        if (page == null || !InputMode.IsTouch) return null;

        GameObject pad = MobileMovePad.Build(page, MiniGameTouchInput.Set,
            new Vector2(Margin, Margin), ButtonSize, "PadTactilDelMinijuego");
        if (pad == null) return null;

        pad.AddComponent<MiniGameTouchPad>();
        MiniGameTouchInput.PadVisible = true;

        return pad;
    }

    private void OnDestroy()
    {
        // El pad muere con la página, y con un dedo encima su "arriba" nunca
        // llega: sin esto, la dirección mantenida quedaría puesta para el
        // próximo minijuego que se abra.
        MiniGameTouchInput.PadVisible = false;
        MiniGameTouchInput.ReleaseAll();
    }
}
