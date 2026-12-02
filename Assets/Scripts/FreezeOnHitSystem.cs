using UnityEngine;

/// <summary>
/// Habilidad pasiva "Golpe Congelante" — mientras esté desbloqueada,
/// CUALQUIER golpe del jugador con un arma/habilidad que pegue con un
/// objeto físico (flechas de cualquier tipo, Daga Automática, Dagas
/// Arrojadizas, Hueso Rebotante/Ráfaga de Huesos, Boomerang, Hacha
/// Voladora, Meteoros, Rayo, Vampiro Acompañante, Aura de Espinas) tiene
/// una probabilidad de congelar al enemigo un instante — mismo mecanismo
/// que ya usaba la Ventisca Helada/flecha de Hielo (GoblinAI.ApplyFreeze),
/// pero con una rampa fija bien corta para que se sienta como un golpe que
/// congela de una, no como la ventisca.
///
/// No es un componente — es un helper estático que cada arma/habilidad
/// llama directo (mismo patrón que CritSystem.Roll, en los mismos puntos)
/// en vez de escuchar un evento central, porque cada una ya tiene a mano
/// el Health del enemigo que acaba de golpear justo ahí.
///
/// Mejora propia en la Tienda de Habilidades — un solo botón, 5 niveles
/// (`PlayerProgress.FreezeOnHitUpgradePurchases`), sube la probabilidad Y
/// cuánto dura congelado (ver GetChance/GetHoldDuration). La rampa
/// (RampDuration) y el cooldown anti-"permastun" por enemigo
/// (ProcCooldown) NO cambian con el nivel.
/// </summary>
public static class FreezeOnHitSystem
{
    private const float RampDuration = 0.05f;

    /// <summary>Cooldown interno POR ENEMIGO entre congelamientos de esta
    /// habilidad puntual (ver GoblinAI.CanReceiveFreezeOnHitProc) — sin
    /// esto, una habilidad que pega muchas veces por segundo (Disparo
    /// Triple, Orbe Orbital, Rayo en cadena) podría dejar a un mismo
    /// enemigo congelado sin cortes.</summary>
    private const float ProcCooldown = 1.2f;

    private static readonly float[] ChanceByLevel = { 0.05f, 0.08f, 0.11f, 0.14f, 0.18f, 0.22f };
    private static readonly float[] HoldDurationByLevel = { 0.3f, 0.35f, 0.4f, 0.5f, 0.6f, 0.75f };

    /// <summary>Tira el dado de congelar para "target" si la habilidad está
    /// desbloqueada — no hace nada si no está desbloqueada, si el target ya
    /// murió, si no tiene GoblinAI, o si todavía está en su cooldown
    /// anti-permastun. Llamar justo después de aplicar el daño del golpe
    /// (mismo punto donde ya se llama CritSystem.Roll).</summary>
    public static void TryApply(Health target)
    {
        if (!PlayerProgress.FreezeOnHitUnlocked || target == null || target.CurrentHealth <= 0) return;

        // `IFreezable` y no `GoblinAI`: antes esto decía "congelar = ser un
        // goblin", y cualquier otro bicho quedaba inmune de rebote.
        IFreezable goblin = target.GetComponent<IFreezable>();
        if (goblin == null || !goblin.CanReceiveFreezeOnHitProc()) return;

        int level = Mathf.Clamp(PlayerProgress.FreezeOnHitUpgradePurchases, 0, ChanceByLevel.Length - 1);
        if (Random.value > ChanceByLevel[level]) return;

        goblin.ApplyFreeze(RampDuration, HoldDurationByLevel[level]);
        goblin.StartFreezeOnHitCooldown(ProcCooldown);
    }
}
