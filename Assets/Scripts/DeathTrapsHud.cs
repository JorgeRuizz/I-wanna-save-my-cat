using UnityEngine;

/// <summary>
/// Solo prende/apaga el ícono del HUD de "Trampas al Morir". Igual que el
/// Imán de Loot (ver `LootMagnetHud.cs`), esta habilidad no tiene ningún
/// componente propio con Update() de por sí — el chequeo real vive dentro de
/// `GoblinAI.TryDropDeathTrap`, uno por goblin, así que no había ningún lugar
/// existente para colgar este SetActive.
/// </summary>
public class DeathTrapsHud : MonoBehaviour
{
    [SerializeField] private GameObject deathTrapsHudRow;

    private void Update()
    {
        if (deathTrapsHudRow != null) deathTrapsHudRow.SetActive(PlayerProgress.DeathTrapsUnlocked);
    }
}
