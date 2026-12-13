using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Si el clic del jugador cae sobre interfaz DE VERDAD, o sobre algo que solo
/// está ahí para tapar.
///
/// ====================== EL BUG QUE ESTO ARREGLA ======================
///
/// El arco y la daga preguntan `EventSystem.IsPointerOverGameObject()` antes
/// de disparar, para que apretar un botón de la Tienda no tire una flecha de
/// paso. Correcto — hasta que el cristal roto puso un rectángulo invisible
/// sobre CADA pedazo de la pantalla (ver `MirrorShardBlockers`): de golpe
/// todo el mundo era "interfaz", y con el espejo roto no se podía ni
/// disparar ni dar un dagazo. El juego quedaba sin ataques.
///
/// ====================== Y POR QUÉ NO SE ARREGLA SACANDO EL BLOQUEADOR ======================
///
/// Porque ese rectángulo tiene un trabajo real: inutilizar el HUD que quedó
/// detrás de un pedazo sin pagar. Si deja de ser blanco de clics, vuelven a
/// poder apretarse botones que el jugador no puede ni ver.
///
/// Lo que hay que separar son dos preguntas que `IsPointerOverGameObject`
/// mezcla en una:
///
/// - "¿Hay interfaz debajo del puntero?" → sí, y por eso el HUD de atrás no
///   recibe el clic.
/// - "¿Esa interfaz era para clickear?" → no: un bloqueador de cristal está
///   para TAPAR, no para que le aprieten. El ataque tiene que pasar.
///
/// El cartelito de pagar sí es para clickear, y ése sí frena el ataque — que
/// es exactamente lo pedido: si no es el botón, que se pueda usar el arco y
/// la daga.
/// </summary>
public static class PointerOverUi
{
    private static readonly List<RaycastResult> results = new List<RaycastResult>();

    /// <summary>True si el puntero está sobre interfaz que el jugador quiso
    /// apretar. Lo preguntan `PlayerAttack` y `PlayerMelee` antes de atacar.</summary>
    public static bool BlocksAttack()
    {
        // -1 es el id que Unity le da al mouse (boton izquierdo) en el
        // EventSystem. Ver la sobrecarga de abajo.
        return BlocksAttack(MousePointerId, Input.mousePosition);
    }

    /// <summary>El id que Unity le da al mouse en el EventSystem.</summary>
    public const int MousePointerId = -1;

    /// <summary>La misma pregunta, pero por UN dedo en particular.
    ///
    /// ====================== POR QUE HACIA FALTA UN DEDO ======================
    ///
    /// Con mouse hay un solo puntero y no hay nada que distinguir. Con la
    /// pantalla hay varios a la vez, y eso rompe las dos preguntas de arriba:
    ///
    ///   - `Input.mousePosition` en un teléfono es el PRIMER toque, no el que
    ///     pregunta. El dedo apoyado en el pad de movimiento le contestaba al
    ///     dedo que quería disparar.
    ///   - `IsPointerOverGameObject()` sin argumento contesta por el último
    ///     puntero que el EventSystem procesó, que tampoco es el que pregunta.
    ///
    /// Las dos APIs tienen su versión con `pointerId`, y en touch ese id es el
    /// `fingerId` del toque (así lo numera el módulo de input de Unity). Un
    /// `pointerId` negativo es el mouse, que es lo que usa la sobrecarga sin
    /// argumentos de arriba.
    ///
    /// Ver `PlayerPointer`, que es quien sabe qué dedo está preguntando.</summary>
    public static bool BlocksAttack(int pointerId, Vector2 screenPosition)
    {
        // Durante la reparación, los fragmentos pendientes reservan el clic
        // para sus controles aunque Unity no tenga EventSystem activo. Sobre
        // un fragmento ya reparado el combate sí vuelve a estar disponible.
        if (MirrorShardBlockers.BlocksCombatAt(screenPosition)) return true;

        if (EventSystem.current == null) return false;
        if (!EventSystem.current.IsPointerOverGameObject(pointerId)) return false;

        PointerEventData data = new PointerEventData(EventSystem.current)
        {
            position = screenPosition,
            pointerId = pointerId,
        };

        results.Clear();
        EventSystem.current.RaycastAll(data, results);

        // Sin nada concreto debajo, se confía en la respuesta corta.
        if (results.Count == 0) return true;

        // Solo manda el objetivo más alto. Los raycasts también devuelven
        // controles ocultos debajo del cristal; contarlos bloquearía ataques
        // sobre HUD que el jugador ni siquiera puede pulsar.
        for (int i = 0; i < results.Count; i++)
        {
            GameObject hit = results[i].gameObject;
            if (hit == null) continue;

            return hit.GetComponent<ClickThroughMarker>() == null;
        }

        return false;
    }
}

/// <summary>Marca un rectángulo de interfaz como "esto tapa, no se aprieta".
/// Lo lleva cada pedazo del cristal roto.</summary>
public class ClickThroughMarker : MonoBehaviour
{
}
