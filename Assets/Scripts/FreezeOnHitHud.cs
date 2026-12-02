using UnityEngine;

/// <summary>
/// Solo prende/apaga el ícono del HUD de "Golpe Congelante". Igual que
/// Trampas al Morir/Imán de Loot (ver `DeathTrapsHud.cs`/`LootMagnetHud.cs`),
/// esta habilidad no tiene ningún componente propio con Update() de por sí
/// — el chequeo real vive en `FreezeOnHitSystem`, llamado desde cada
/// arma/habilidad, así que no había ningún lugar existente para colgar este
/// SetActive.
/// </summary>
public class FreezeOnHitHud : MonoBehaviour
{
    [SerializeField] private GameObject freezeOnHitHudRow;

    private void Update()
    {
        if (freezeOnHitHudRow != null) freezeOnHitHudRow.SetActive(PlayerProgress.FreezeOnHitUnlocked);
    }
}
