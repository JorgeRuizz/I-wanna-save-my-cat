using UnityEngine;

/// <summary>
/// Compatibilidad con escenas/objetos antiguos que pudieran conservar este
/// componente. El códice ya no se abre desde el mundo: el acceso vive en el
/// botón del HUD creado por SwitchableAbilityButtons.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(EasterRabbit))]
public class RabbitClickToCodex : MonoBehaviour
{
    /// <summary>Se conserva como no-op para referencias antiguas. No añade
    /// raycast, cursor, entrada ni interacción a la coneja.</summary>
    public static void Ensure(GameObject rabbit)
    {
        // La apertura se controla exclusivamente desde el HUD.
    }
}
