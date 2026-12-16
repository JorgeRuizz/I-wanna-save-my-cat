using System.Collections.Generic;
using UnityEngine;

/// <summary>Captura la conexión del Lazo durante la muerte, antes de
/// que el jugador o el Centro deshagan sus enlaces.</summary>
public static class LassoDeathShield
{
    private static readonly List<EnergyCenterEffects> connected = new List<EnergyCenterEffects>();

    public static void PlayerDied(Health playerHealth)
    {
        if (playerHealth == null) return;

        RespawnImmunity.MarkPlayerDied(playerHealth);
        StaticPullAbility.CollectConnected(connected);
        for (int i = 0; i < connected.Count; i++)
        {
            EnergyCenterEffects center = connected[i];
            if (center == null) continue;

            RespawnImmunity.ShareWithCenter(playerHealth, center.GetComponent<Health>());
            center.PlayBondedDeathBurst();
        }

        connected.Clear();
    }

    public static void CenterDied(EnergyCenterEffects center, Health centerHealth)
    {
        if (centerHealth == null || !StaticPullAbility.WasConnectedAtDeath(center)) return;

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null) RespawnImmunity.ShareWithCenter(player.GetComponent<Health>(), centerHealth);
    }
}
