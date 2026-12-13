using UnityEngine;

/// <summary>
/// Los tres botones de colocar algo: confirmar, girar y cancelar.
///
/// ====================== EL PEDIDO ======================
///
/// "Sigue con los botones para (...) los colocadores de trampas (confirmar,
/// rotar, cancelar). Solo móvil."
///
/// ====================== POR QUE UN EMBUDO OTRA VEZ ======================
///
/// Porque hay SEIS colocadores —trampas desplegables, pinchos, barricada,
/// reja, insecticida y trampa electrificante— y cada uno eligió sus teclas por
/// su cuenta: uno confirma con clic, otro con Espacio; uno gira con R, otro
/// con Q y E; todos cancelan con Escape. Seis juegos de botones propios serían
/// seis sitios donde el día de mañana falta uno.
///
/// Acá el colocador que esté activo OFRECE sus tres acciones mientras coloca,
/// y la barra —una— muestra las que ofreció. El que no gira no ofrece girar y
/// el botón no aparece: tres botones para la barricada, dos para los pinchos.
///
/// Es el mismo patrón de `InteractPrompt`, y por el mismo motivo.
///
/// ====================== SOLO CELULAR ======================
///
/// A diferencia de los botones de acción —que se pidieron para las dos
/// versiones— esto es solo del celular: en la computadora las teclas siguen
/// siendo el camino y no hay nada que reemplazar. Lo decide la barra
/// (`PlacementControlsBar`), que no se construye en modo computadora.
/// </summary>
public static class PlacementControls
{
    public struct Pending
    {
        public System.Action Confirm;
        public System.Action Rotate;
        public System.Action Cancel;

        /// <summary>Si el sitio donde está el fantasma sirve. Con sitio
        /// inválido el botón de confirmar se ve apagado, en vez de dejar al
        /// jugador apretando algo que no pasa nada.</summary>
        public bool CanConfirm;

        public bool Valid => Confirm != null || Cancel != null;
    }

    private static Pending best;
    private static int bestFrame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        best = default(Pending);
        bestFrame = -1;
    }

    /// <summary>Ofrece las acciones del colocador activo para este cuadro.
    ///
    /// Igual que `InteractPrompt`, se llama TODOS LOS CUADROS mientras se esté
    /// colocando: así nadie tiene que acordarse de retirar la oferta al
    /// confirmar, al cancelar, al morir o al cambiar de piso.</summary>
    public static void Offer(System.Action confirm, System.Action rotate,
        System.Action cancel, bool canConfirm)
    {
        bestFrame = Time.frameCount;
        best = new Pending
        {
            Confirm = confirm,
            Rotate = rotate,
            Cancel = cancel,
            CanConfirm = canConfirm,
        };
    }

    /// <summary>Lo ofrecido este cuadro o el anterior. Se acepta el anterior
    /// por el mismo motivo que en `InteractPrompt`: la barra se dibuja en
    /// `LateUpdate` y las ofertas llegan en `Update`.</summary>
    public static bool TryTake(out Pending pending)
    {
        pending = best;

        if (!best.Valid || Time.frameCount - bestFrame > 1)
        {
            pending = default(Pending);
            return false;
        }

        return true;
    }
}
