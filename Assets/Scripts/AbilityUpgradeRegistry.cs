using UnityEngine;

/// <summary>
/// Punto central que sabe, para cada una de las 16 habilidades especiales,
/// si tiene una mejora propia comprable en la Tienda
/// (`PlayerProgress.XUpgradePurchases`) y permite subirle el nivel
/// directamente sin pasar por `Shop` ni cobrar monedas — usado cuando un
/// cofre/caja "repite" una habilidad que ya tenés (ver
/// `LootDropperBase.DropAbility`/`AbilityPickup.Collect`), respetando el
/// mismo tope de 5 niveles que usa la Tienda.
///
/// Dash, el Imán de Loot y Flechas Tridente son las únicas sin mejora propia
/// definida — `HasUpgrade` devuelve false para las tres, así que nunca se
/// "repiten" como mejora (si salen de nuevo estando ya desbloqueadas, el
/// cofre/caja simplemente no las ofrece — tiene sentido para el Imán, que es
/// un desbloqueo de una sola vez, sin niveles que subir; Flechas Tridente
/// queda igual por ahora, se le puede sumar una mejora propia después).
/// </summary>
public static class AbilityUpgradeRegistry
{
    public const int MaxLevel = 5;

    public static bool HasUpgrade(SpecialAbilityType type)
    {
        return type != SpecialAbilityType.Dash && type != SpecialAbilityType.ImanDeLoot
            && type != SpecialAbilityType.FlechasTridente
            && type != SpecialAbilityType.CentroDagaAutomatica && type != SpecialAbilityType.CentroVampiroGuardia
            && type != SpecialAbilityType.Desvio && type != SpecialAbilityType.Cetro
            && type != SpecialAbilityType.CentroBarreraDeEspinas && type != SpecialAbilityType.CentroGolpeCongelante
            && type != SpecialAbilityType.CentroContragolpeElectrico && type != SpecialAbilityType.CentroCampoDeRalentizacion
            && type != SpecialAbilityType.CentroEclipseLunar;
    }

    public static int GetLevel(SpecialAbilityType type)
    {
        switch (type)
        {
            case SpecialAbilityType.Boomerang: return PlayerProgress.BoomerangUpgradePurchases;
            case SpecialAbilityType.LluviaDeMeteoros: return PlayerProgress.MeteorRainUpgradePurchases;
            case SpecialAbilityType.HachaVoladora: return PlayerProgress.FlyingAxesUpgradePurchases;
            case SpecialAbilityType.DagasArrojadizas: return PlayerProgress.ThrowingDaggersUpgradePurchases;
            case SpecialAbilityType.MeteorosDirigidos: return PlayerProgress.DirectedMeteorsUpgradePurchases;
            case SpecialAbilityType.HuesoRebotante: return PlayerProgress.BoneThrowUpgradePurchases;
            case SpecialAbilityType.RafagaDeHuesos: return PlayerProgress.BoneBurstUpgradePurchases;
            case SpecialAbilityType.TormentaElectrica: return PlayerProgress.LightningStormUpgradePurchases;
            case SpecialAbilityType.OrbeOrbital: return PlayerProgress.OrbitalOrbsUpgradePurchases;
            case SpecialAbilityType.VampiroAcompanante: return PlayerProgress.VampireCompanionUpgradePurchases;
            case SpecialAbilityType.Cobra: return PlayerProgress.CobraUpgradePurchases;
            case SpecialAbilityType.Latigo: return PlayerProgress.WhipUpgradePurchases;
            case SpecialAbilityType.Escudo: return PlayerProgress.ShieldUpgradePurchases;
            case SpecialAbilityType.VaritaDeCuracion: return PlayerProgress.HealingWandUpgradePurchases;
            case SpecialAbilityType.VentiscaHelada: return PlayerProgress.IceBlizzardUpgradePurchases;
            case SpecialAbilityType.DagaAutomatica: return PlayerProgress.AutoDaggerUpgradePurchases;
            case SpecialAbilityType.DisparoTriple: return PlayerProgress.TripleShotUpgradePurchases;
            case SpecialAbilityType.CrossbowAutomatico: return PlayerProgress.CrossbowUpgradePurchases;
            case SpecialAbilityType.AuraDeEspinas: return PlayerProgress.ThornsAuraUpgradePurchases;
            case SpecialAbilityType.TrampasAlMorir: return PlayerProgress.DeathTrapsUpgradePurchases;
            case SpecialAbilityType.GolpeCongelante: return PlayerProgress.FreezeOnHitUpgradePurchases;
            case SpecialAbilityType.Sombra: return PlayerProgress.ShadowCloneUpgradePurchases;
            case SpecialAbilityType.EnergiaEstatica: return PlayerProgress.StaticPullUpgradePurchases;
            default: return 0;
        }
    }

    /// <summary>Suma "amount" niveles (clamp al tope de 5) directo, gratis
    /// — devuelve el nivel resultante, o -1 si esta habilidad no tiene
    /// mejora propia (no cambia nada en ese caso).</summary>
    public static int AddLevels(SpecialAbilityType type, int amount)
    {
        if (!HasUpgrade(type)) return -1;

        int levelsToAdd = Mathf.Max(0, amount);
        int result = SetLevel(type, GetLevel(type) + levelsToAdd);
        if (levelsToAdd > 0) LuckyCatBuff.PreservePermanentUpgrade(type, levelsToAdd);
        return result;
    }

    /// <summary>Deja el nivel EXACTO que se le pida (clamp a 0..5) — a
    /// diferencia de `AddLevels`, esta sí puede BAJARLO. Existe para el
    /// "modo gatito" (ver `LuckyCatBuff`), que le reparte niveles al azar
    /// cada tantos segundos y después tiene que devolver todo a como estaba;
    /// sin poder bajar, los niveles regalados quedarían para siempre. No la
    /// uses para progreso normal — para eso está `AddLevels`, que nunca
    /// quita nada de lo que el jugador se ganó.</summary>
    public static int SetLevel(SpecialAbilityType type, int level)
    {
        if (!HasUpgrade(type)) return -1;

        int next = Mathf.Clamp(level, 0, MaxLevel);

        switch (type)
        {
            case SpecialAbilityType.Latigo: PlayerProgress.WhipUpgradePurchases = next; break;
            case SpecialAbilityType.Escudo: PlayerProgress.ShieldUpgradePurchases = next; break;
            case SpecialAbilityType.Boomerang: PlayerProgress.BoomerangUpgradePurchases = next; break;
            case SpecialAbilityType.LluviaDeMeteoros: PlayerProgress.MeteorRainUpgradePurchases = next; break;
            case SpecialAbilityType.HachaVoladora: PlayerProgress.FlyingAxesUpgradePurchases = next; break;
            case SpecialAbilityType.DagasArrojadizas: PlayerProgress.ThrowingDaggersUpgradePurchases = next; break;
            case SpecialAbilityType.MeteorosDirigidos: PlayerProgress.DirectedMeteorsUpgradePurchases = next; break;
            case SpecialAbilityType.HuesoRebotante: PlayerProgress.BoneThrowUpgradePurchases = next; break;
            case SpecialAbilityType.RafagaDeHuesos: PlayerProgress.BoneBurstUpgradePurchases = next; break;
            case SpecialAbilityType.TormentaElectrica: PlayerProgress.LightningStormUpgradePurchases = next; break;
            case SpecialAbilityType.OrbeOrbital: PlayerProgress.OrbitalOrbsUpgradePurchases = next; break;
            case SpecialAbilityType.VampiroAcompanante: PlayerProgress.VampireCompanionUpgradePurchases = next; break;
            case SpecialAbilityType.Cobra: PlayerProgress.CobraUpgradePurchases = next; break;
            case SpecialAbilityType.VaritaDeCuracion: PlayerProgress.HealingWandUpgradePurchases = next; break;
            case SpecialAbilityType.VentiscaHelada: PlayerProgress.IceBlizzardUpgradePurchases = next; break;
            case SpecialAbilityType.DagaAutomatica: PlayerProgress.AutoDaggerUpgradePurchases = next; break;
            case SpecialAbilityType.DisparoTriple: PlayerProgress.TripleShotUpgradePurchases = next; break;
            case SpecialAbilityType.CrossbowAutomatico: PlayerProgress.CrossbowUpgradePurchases = next; break;
            case SpecialAbilityType.AuraDeEspinas: PlayerProgress.ThornsAuraUpgradePurchases = next; break;
            case SpecialAbilityType.TrampasAlMorir: PlayerProgress.DeathTrapsUpgradePurchases = next; break;
            case SpecialAbilityType.GolpeCongelante: PlayerProgress.FreezeOnHitUpgradePurchases = next; break;
            case SpecialAbilityType.Sombra: PlayerProgress.ShadowCloneUpgradePurchases = next; break;
            case SpecialAbilityType.EnergiaEstatica: PlayerProgress.StaticPullUpgradePurchases = next; break;
        }

        return next;
    }

    /// <summary>True si esta habilidad tiene mejora propia Y todavía no
    /// llegó al tope — usado para decidir si vale la pena que un cofre/caja
    /// la "repita" como mejora en vez de excluirla del sorteo.</summary>
    public static bool CanStillUpgrade(SpecialAbilityType type)
    {
        return HasUpgrade(type) && GetLevel(type) < MaxLevel;
    }
}
