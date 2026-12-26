using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Qué puede elegir el jugador cuando toca un Centro de Energía dormido en el
/// pasillo de salida (ver `DormantEnergyCenter`).
///
/// La escala va de la generosidad a la avaricia, y el juego premia la
/// generosidad de dos formas distintas: con más poder AHORA (el Centro
/// despierta mejor equipado y te cubre un nivel que va a ser más duro) y con
/// el final de la historia DESPUÉS (ver el bad ending en PLAN.md, 7.2).
/// </summary>
public enum EnergyDonationChoice
{
    /// <summary>Todo. El Centro despierta en su mejor versión y el jugador
    /// queda desnudo. Sin merma: nada se pierde en el camino.</summary>
    Todo = 0,

    /// <summary>La mitad. El Centro despierta decente, el jugador conserva la
    /// mitad de sus niveles, y algo se pierde en el traspaso.</summary>
    Mitad = 1,

    /// <summary>Lo justo para que despierte. El Centro queda casi pelado y el
    /// traspaso desperdicia muchísimo.</summary>
    LoJusto = 2,

    /// <summary>Nada. El jugador sigue entero, el Centro se queda dormido para
    /// siempre en esta partida.</summary>
    Nada = 3
}

/// <summary>
/// La donación de energía al Centro dormido: cuánto se dona, cuánto se pierde
/// en el camino, qué se le saca al jugador y en qué lo gasta el Centro.
///
/// LA MERMA — lo que se pierde en el traspaso. Es un porcentaje de lo DONADO
/// (no de lo que el jugador se queda): son las monedas que en la animación
/// salen volando hacia el Centro, pierden fuerza y se caen de la pantalla
/// (ver `EnergyTransferAnimation`). La tasa es INVERSA a la generosidad:
/// donando todo no se pierde nada, donando lo justo se evapora entre un
/// cuarto y la mitad. Ese es el mensaje del sistema — la energía mezquina se
/// desperdicia, la energía entregada entera llega completa.
///
/// QUÉ SE LE SACA AL JUGADOR. La donación no es solo un número: los niveles de
/// mejora bajan de verdad, en la misma proporción que lo donado. Donando TODO
/// además se pierden las habilidades especiales y las flechas desbloqueadas —
/// por eso es a la vez la opción más cara y la más recomendada.
///
/// EN QUÉ LO GASTA EL CENTRO. Al azar, sin preferir nada: se sortea un
/// objetivo que se pueda pagar y se compra, hasta que no alcance para nada
/// más. Lo que sobre se pierde: un Centro no da vuelto.
/// </summary>
public static class EnergyDonation
{
    public sealed class PlannedReward
    {
        public bool IsCenterHp;
        public SpecialAbilityType Ability;
        public int Cost;
        public string Label;
    }

    /// <summary>Resultado sorteado al abrir el diálogo. Se reutiliza al
    /// confirmar para que los iconos previos sean exactamente la recompensa.</summary>
    public sealed class Plan
    {
        public EnergyDonationChoice Choice;
        public int Donated;
        public int Lost;
        public int Spent;
        public readonly List<PlannedReward> Rewards = new List<PlannedReward>();
    }

    /// <summary>Qué fracción de la energía invertida en mejoras se dona en
    /// cada opción.</summary>
    public static float GetDonationFraction(EnergyDonationChoice choice)
    {
        switch (choice)
        {
            case EnergyDonationChoice.Todo: return 1f;
            case EnergyDonationChoice.Mitad: return 0.5f;
            case EnergyDonationChoice.LoJusto: return 0.33f;
            default: return 0f;
        }
    }

    /// <summary>El rango de merma de cada opción, como fracción de lo donado.
    /// Inverso a la generosidad a propósito (ver el comentario de la
    /// clase).</summary>
    public static Vector2 GetMermaRange(EnergyDonationChoice choice)
    {
        switch (choice)
        {
            case EnergyDonationChoice.Mitad: return new Vector2(0.1f, 0.3f);
            case EnergyDonationChoice.LoJusto: return new Vector2(0.25f, 0.5f);
            default: return Vector2.zero;
        }
    }

    /// <summary>Cuánta energía saldría del jugador con esta opción, sin contar
    /// todavía la merma. Para poder mostrarlo en el diálogo antes de elegir.</summary>
    public static int PreviewDonated(EnergyDonationChoice choice)
    {
        return Mathf.RoundToInt(PlayerProgress.EnergyInUpgrades * GetDonationFraction(choice));
    }

    /// <summary>El resultado de una donación ya resuelta.</summary>
    public class Result
    {
        /// <summary>Lo que salió del jugador.</summary>
        public int Donated;

        /// <summary>Lo que se perdió en el camino y no llegó a ningún lado.</summary>
        public int Lost;

        /// <summary>Lo que el Centro llegó a gastar de verdad.</summary>
        public int Spent;

        /// <summary>Qué se compró el Centro, en orden.</summary>
        public readonly List<string> Purchases = new List<string>();
        public readonly List<PlannedReward> Rewards = new List<PlannedReward>();
    }

    /// <summary>Resuelve la donación entera: calcula, le saca al jugador, se
    /// come la merma y le compra cosas al Centro. Devuelve el detalle para que
    /// la animación y el cartel de cierre tengan algo que contar.</summary>
    public static Result Execute(EnergyDonationChoice choice)
    {
        int seed = unchecked((int)System.DateTime.UtcNow.Ticks);
        return Execute(CreatePlan(choice, seed));
    }

    public static Plan CreatePlan(EnergyDonationChoice choice, int seed)
    {
        Plan plan = new Plan { Choice = choice };
        float fraction = GetDonationFraction(choice);
        if (fraction <= 0f) return plan;

        plan.Donated = Mathf.RoundToInt(PlayerProgress.EnergyInUpgrades * fraction);
        System.Random random = new System.Random(seed);
        Vector2 mermaRange = GetMermaRange(choice);
        float merma = mermaRange.x + (float)random.NextDouble() * (mermaRange.y - mermaRange.x);
        plan.Lost = Mathf.RoundToInt(plan.Donated * merma);
        plan.Spent = PlanCenterPurchases(Mathf.Max(0, plan.Donated - plan.Lost), random, plan.Rewards);
        return plan;
    }

    public static Result Execute(Plan plan)
    {
        Result result = new Result();
        if (plan == null) return result;
        result.Donated = plan.Donated;
        result.Lost = plan.Lost;
        float fraction = GetDonationFraction(plan.Choice);
        if (fraction <= 0f) return result;

        StripPlayer(plan.Choice, fraction);
        result.Spent = plan.Spent;
        EnergyCenterShop centerShop = Object.FindObjectOfType<EnergyCenterShop>();
        Shop shop = Object.FindObjectOfType<Shop>();
        for (int i = 0; i < plan.Rewards.Count; i++)
        {
            PlannedReward reward = plan.Rewards[i];
            if (reward.IsCenterHp)
            {
                if (shop != null) shop.GrantEnergyCenterHpLevel();
            }
            else if (centerShop != null)
            {
                centerShop.GrantFree(reward.Ability);
            }
            result.Rewards.Add(reward);
            result.Purchases.Add(reward.Label);
        }
        return result;
    }

    private static int PlanCenterPurchases(int energy, System.Random random, List<PlannedReward> rewards)
    {
        EnergyCenterShop centerShop = Object.FindObjectOfType<EnergyCenterShop>();
        Shop shop = Object.FindObjectOfType<Shop>();
        List<SpecialAbilityType> types = new List<SpecialAbilityType>();
        List<int> costs = new List<int>();
        List<int> affordable = new List<int>();
        List<SpecialAbilityType> plannedTypes = new List<SpecialAbilityType>();
        int spent = 0;
        int hpPurchases = PlayerProgress.EnergyCenterHpPurchases;

        for (int guard = 0; energy > 0 && guard < 500; guard++)
        {
            types.Clear(); costs.Clear(); affordable.Clear();
            if (centerShop != null) centerShop.CollectDonationTargets(types, costs);
            for (int i = 0; i < types.Count; i++)
            {
                if (plannedTypes.Contains(types[i])) continue;
                if (costs[i] <= energy) affordable.Add(i);
            }

            int hpCost = shop != null ? shop.GetEnergyCenterHpCostForPurchaseCount(hpPurchases) : 0;
            bool hpAvailable = shop != null && hpPurchases < shop.QuickUpgradeMaxLevel && hpCost <= energy;
            int optionCount = affordable.Count + (hpAvailable ? 1 : 0);
            if (optionCount == 0) break;

            int pick = random.Next(optionCount);
            if (hpAvailable && pick == affordable.Count)
            {
                rewards.Add(new PlannedReward { IsCenterHp = true, Cost = hpCost, Label = "Vida del Centro" });
                energy -= hpCost; spent += hpCost; hpPurchases++;
            }
            else
            {
                int index = affordable[pick];
                SpecialAbilityType type = types[index];
                int cost = costs[index];
                rewards.Add(new PlannedReward { Ability = type, Cost = cost, Label = AbilityPickup.GetLabel(type) });
                energy -= cost; spent += cost;
                // CollectDonationTargets lee el estado real, así que omitimos
                // de forma explícita las habilidades ya planeadas.
                plannedTypes.Add(type);
            }
        }
        return spent;
    }

    /// <summary>Le baja los niveles al jugador en la misma proporción que donó
    /// y le descuenta la energía de la bolsa.
    ///
    /// El orden importa: los bonus acumulados se RESTAN de los componentes
    /// antes de bajar el acumulador (mismo criterio que
    /// `LuckyCatBuff.ClearStats`), porque `Shop` los aplicó sumándolos a los
    /// valores vivos del jugador. Bajar el acumulador sin restarlo de los
    /// componentes dejaría al jugador con los stats arriba y el contador
    /// diciendo que ya no los tiene.</summary>
    private static void StripPlayer(EnergyDonationChoice choice, float fraction)
    {
        GameObject playerObj = GameObject.FindWithTag("Player");

        PlayerController controller = playerObj != null ? playerObj.GetComponent<PlayerController>() : null;
        PlayerAttack attack = playerObj != null ? playerObj.GetComponent<PlayerAttack>() : null;
        PlayerMelee melee = playerObj != null ? playerObj.GetComponent<PlayerMelee>() : null;

        float keep = 1f - fraction;

        if (controller != null) controller.IncreaseMoveSpeed(-PlayerProgress.MoveSpeedBonus * fraction);
        if (attack != null)
        {
            attack.IncreaseDamage(-PlayerProgress.DamageBonus * fraction);
            attack.IncreaseChargeSpeed(-PlayerProgress.ChargeSpeedBonus * fraction);
        }
        if (melee != null)
        {
            melee.IncreaseDamage(-Mathf.RoundToInt(PlayerProgress.MeleeDamageBonus * fraction));
            melee.IncreaseRange(-PlayerProgress.MeleeRangeBonus * fraction);
            melee.IncreaseAttackSpeed(-PlayerProgress.MeleeSpeedBonus * fraction);
        }

        PlayerProgress.MoveSpeedBonus *= keep;
        PlayerProgress.DamageBonus *= keep;
        PlayerProgress.ChargeSpeedBonus *= keep;
        PlayerProgress.MeleeDamageBonus = Mathf.RoundToInt(PlayerProgress.MeleeDamageBonus * keep);
        PlayerProgress.MeleeRangeBonus *= keep;
        PlayerProgress.MeleeSpeedBonus *= keep;
        PlayerProgress.CritChanceBonus *= keep;
        PlayerProgress.ArrowChanceBonus *= keep;
        PlayerProgress.MaxAmmoBonus = Mathf.RoundToInt(PlayerProgress.MaxAmmoBonus * keep);
        PlayerProgress.PlayerMaxHpBonus = Mathf.RoundToInt(PlayerProgress.PlayerMaxHpBonus * keep);

        ScaleStatLevels(keep);
        ScaleAbilityLevels(keep);

        if (choice == EnergyDonationChoice.Todo) ClearSpecialAbilities();

        PlayerProgress.EnergyInUpgrades = Mathf.RoundToInt(PlayerProgress.EnergyInUpgrades * keep);
    }

    private static void ScaleStatLevels(float keep)
    {
        PlayerProgress.PlayerHpPurchases = Scale(PlayerProgress.PlayerHpPurchases, keep);
        PlayerProgress.MoveSpeedPurchases = Scale(PlayerProgress.MoveSpeedPurchases, keep);
        PlayerProgress.DamagePurchases = Scale(PlayerProgress.DamagePurchases, keep);
        PlayerProgress.ChargeSpeedPurchases = Scale(PlayerProgress.ChargeSpeedPurchases, keep);
        PlayerProgress.LuckPurchases = Scale(PlayerProgress.LuckPurchases, keep);
        PlayerProgress.MeleeDamagePurchases = Scale(PlayerProgress.MeleeDamagePurchases, keep);
        PlayerProgress.MeleeRangePurchases = Scale(PlayerProgress.MeleeRangePurchases, keep);
        PlayerProgress.MeleeSpeedPurchases = Scale(PlayerProgress.MeleeSpeedPurchases, keep);
        PlayerProgress.MaxAmmoPurchases = Scale(PlayerProgress.MaxAmmoPurchases, keep);
        PlayerProgress.CritChancePurchases = Scale(PlayerProgress.CritChancePurchases, keep);

        // "Vida de los Centros" NO se toca a propósito: esa mejora ya vive en
        // los Centros, no en el jugador. Donarla sería sacarle al Centro viejo
        // para darle al nuevo, que no es lo que el jugador está eligiendo.
    }

    /// <summary>Baja los niveles de mejora de cada habilidad en la misma
    /// proporción. Usa `AbilityUpgradeRegistry.SetLevel`, que es la única que
    /// puede BAJARLOS (`AddLevels` solo suma).</summary>
    private static void ScaleAbilityLevels(float keep)
    {
        foreach (SpecialAbilityType type in System.Enum.GetValues(typeof(SpecialAbilityType)))
        {
            if (!AbilityUpgradeRegistry.HasUpgrade(type)) continue;

            int level = AbilityUpgradeRegistry.GetLevel(type);
            if (level <= 0) continue;

            AbilityUpgradeRegistry.SetLevel(type, Scale(level, keep));
        }
    }

    /// <summary>Apaga TODAS las habilidades especiales y las flechas del
    /// jugador. Solo pasa donando todo. Las del Centro (`Centro*`) quedan
    /// afuera: esas no son del jugador, son justo lo que la donación va a
    /// comprar.</summary>
    private static void ClearSpecialAbilities()
    {
        foreach (SpecialAbilityType type in System.Enum.GetValues(typeof(SpecialAbilityType)))
        {
            if (IsCenterAbility(type)) continue;
            AbilityPickup.SetUnlocked(type, false);
        }

        PlayerProgress.FireArrowUnlocked = false;
        PlayerProgress.PoisonArrowUnlocked = false;
        PlayerProgress.ExplosiveArrowUnlocked = false;
        PlayerProgress.LightningArrowUnlocked = false;
        PlayerProgress.IceArrowUnlocked = false;
        PlayerProgress.PiercingArrowUnlocked = false;
        PlayerProgress.WindArrowUnlocked = false;
        PlayerProgress.VortexArrowUnlocked = false;
    }

    public static bool IsCenterAbility(SpecialAbilityType type)
    {
        return type == SpecialAbilityType.CentroDagaAutomatica
            || type == SpecialAbilityType.CentroVampiroGuardia
            || type == SpecialAbilityType.CentroBarreraDeEspinas
            || type == SpecialAbilityType.CentroGolpeCongelante
            || type == SpecialAbilityType.CentroContragolpeElectrico
            || type == SpecialAbilityType.CentroCampoDeRalentizacion
            || type == SpecialAbilityType.CentroEsquiva
            || type == SpecialAbilityType.CentroEclipseLunar
            || type == SpecialAbilityType.CentroEcoLunar;
    }

    private static int Scale(int value, float keep)
    {
        return Mathf.Max(0, Mathf.FloorToInt(value * keep));
    }

}
