using UnityEngine;

/// <summary>
/// Marca una fila del HUD como "se activa con clic" cuando su botón se cableó
/// POR CÓDIGO.
///
/// POR QUÉ HACE FALTA. `AbilitiesHudIconStyler` decide a qué filas ponerles el
/// resplandor de "clickeame" mirando si su `Button` tiene listeners
/// PERSISTENTES — los que se arrastran en el Inspector. Es un buen criterio
/// para las filas que vienen de la escena, pero no sirve para las que se crean
/// por código (la Sombra, la Cobra): esas se conectan en tiempo de ejecución, y
/// un listener de ejecución no cuenta como persistente ni se puede contar con
/// ninguna API.
///
/// Así que estas lo dicen con un componente. Es una etiqueta de una línea, y la
/// alternativa era una lista de nombres a mano en el styler — justo lo que ese
/// archivo evita a propósito para que agregar o quitar un botón no obligue a
/// tocarlo.
/// </summary>
public class ClickableAbilityRow : MonoBehaviour
{
    // ====================== Y AVISA, PORQUE LLEGA TARDE ======================
    //
    // Reporte: la habilidad "Proyectada" no mostraba ni el brillo ni el tilde
    // verde de "ya se puede".
    //
    // El motivo no estaba en el brillo sino en el ORDEN. `AbilitiesHudIconStyler`
    // decide a que filas ponerles el resplandor UNA sola vez, al armar la tira,
    // y para decidirlo pregunta si la fila tiene este componente. Pero las
    // habilidades que se cablean por codigo —la Cobra, Proyectada— se lo ponen
    // en su primer `Update`, que corre DESPUES. Cuando el styler preguntaba,
    // la respuesta correcta todavia no existia.
    //
    // Asi que ahora la etiqueta avisa cuando se pone. Es la misma idea que ya
    // tenia el componente —"esta fila se clickea"— dicha a tiempo en vez de
    // dejada ahi para que alguien la encuentre.
    private void Awake()
    {
        AbilitiesHudIconStyler.NotifyClickable(transform);
    }
}
