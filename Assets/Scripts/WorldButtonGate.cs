using UnityEngine;

/// <summary>
/// Cuándo un botón colgado del mundo NO se puede ver.
///
/// ====================== EL PEDIDO ======================
///
/// "Nuevos botones de hud para accionar aparecen por encima del menú: antes
/// reemplazamos textos de interacción (cofre por ejemplo, bookshelfs, etc)
/// por botones con sprites, esos botones salen encimados al menú. Cuidar que
/// no salgan por encima del efecto espejo; a menos que esté reparada la
/// pieza."
///
/// ====================== POR QUE PASABA ======================
///
/// El menú vive en el Canvas de la escena, que dibuja abajo del todo. Estos
/// botones viven en un Canvas aparte con orden 5050 (ver
/// `TopmostCanvas.Order.Banner`), que es lo que los mantiene por encima de la
/// penumbra y del desenfoque del mundo. O sea que encimarse al menú no es un
/// descuido de uno de ellos: es lo que hacen TODOS por construcción, y la
/// única forma de que no pase es que se escondan solos.
///
/// Y la respuesta ya existía: `FullScreenPanels.AnyOpen`. Su propio
/// comentario lo dice — "es el mismo bug que ya tuvieron los botones colgados
/// del mundo; vuelve cada vez que algo se pone deliberadamente al frente".
/// Volvió porque los seis botones que cuelgan del mundo no la preguntaban:
/// ninguno.
///
/// ====================== POR QUE UN SOLO LADO ======================
///
/// Porque son seis y mañana van a ser siete. Escrita en cada uno, la
/// condición se copia mal una vez y el botón número siete nace con el mismo
/// defecto. Acá es una llamada, y el que la olvide se nota en
/// `Tools/sim_botones_del_mundo.py`.
/// </summary>
public static class WorldButtonGate
{
    /// <summary>True si ahora mismo hay una ventana grande tapando la
    /// pantalla: el Menú —que es también el Game Over—, la Tienda, la tienda
    /// del Centro o el panel de trampas.</summary>
    public static bool Hidden
    {
        get { return FullScreenPanels.AnyOpen; }
    }

    /// <summary>Lo mismo, y además si ese punto de la pantalla cae sobre un
    /// trozo de espejo todavía sin reparar.
    ///
    /// ====================== EL ESPEJO TAPA, NO SE DEJA TAPAR ======================
    ///
    /// Con el espejo roto la pantalla queda cubierta de trozos (ver
    /// `MirrorShatterEffect`) y el juego de abajo no se puede tocar: el arco
    /// ni siquiera carga ahí (ver `PlayerAttack` y
    /// `MirrorShardBlockers.BlocksCombatAt`). Un botón de acción dibujado
    /// encima de un trozo sin reparar sería un botón flotando sobre algo que
    /// no se puede ver ni alcanzar — y encima se lo come el mismo bloqueo.
    ///
    /// REPARADO EL TROZO, VUELVE. La pregunta es por trozo y no por "el
    /// espejo está roto": reparar es justamente ir despejando ventanas, y
    /// cada ventana despejada devuelve su pedazo de juego.</summary>
    public static bool HiddenAt(Vector2 screenPoint)
    {
        return Hidden || MirrorShardBlockers.BlocksCombatAt(screenPoint);
    }
}
