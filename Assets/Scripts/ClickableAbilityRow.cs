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
}
