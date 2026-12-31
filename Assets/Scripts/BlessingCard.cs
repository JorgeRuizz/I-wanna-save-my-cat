using System.Collections.Generic;
using UnityEngine;

/// <summary>Qué premia una bendición: una stat del jugador o el nivel de una
/// habilidad suya.</summary>
internal enum BlessingTargetKind
{
    Stat = 0,
    Ability = 1
}

/// <summary>
/// La carta de bendición: el premio que deja la curación del Lazo Eléctrico.
///
/// ====================== DE DÓNDE SALE ======================
///
/// Del único sitio donde el Lazo cura al jugador (ver
/// `StaticPullAbility.HealBoth`). Tener el Centro atado un minuto entero sin
/// que se corte la cuerda ya daba vida y tope de vida; ahora deja además una
/// ventaja temporal, que es lo que convierte ese minuto en una decisión y no
/// en una cuenta que corre sola.
///
/// UNA POR PULSO, no una por cosa curada: el mismo pulso cura al jugador, al
/// Centro, a la coneja y a los aliados, y una carta por cada uno serían cinco
/// cartas de un solo evento.
///
/// ====================== POR QUÉ PUEDE LLEGAR AL TOPE ======================
///
/// Pedido: "pudiendo mejorar desde 1 nivel hasta la cantidad de niveles
/// actuales por mejorar de dicha habilidad (lo que haría que durante los
/// efectos de la bendición, dicha habilidad esté mejorada hasta el tope)".
///
/// O sea que el premio NO es un número fijo: es un préstamo de lo que te
/// falta. A quien tiene una habilidad recién encontrada puede regalarle los
/// cinco niveles de golpe —y por un minuto y medio juega con ella al máximo—,
/// y a quien ya la tiene casi comprada le presta lo poco que le queda. El
/// premio vale más cuanto menos tenés, que es exactamente al revés de cómo
/// funciona el resto de la tienda.
///
/// ====================== Y CANCELA LA MALDICIÓN ======================
///
/// Comparte la carta con las maldiciones —misma ventana, mismo carril, misma
/// posición (ver `CurseStatusWindow`)— y eso no es ahorro de código: es la
/// regla. Pedido: "la última que llega es la que cancela la carta anterior,
/// así si player está maldito pero recibe bendición su maldición desaparece
/// en instantáneo". Con una sola ventana, eso pasa solo: la carta nueva pisa
/// a la vieja porque no hay lugar para dos.
///
/// Lo único que hubo que agregar es que además se apague el EFECTO de la
/// maldición, no solo su carta.
/// </summary>
internal sealed class BlessingCard : MonoBehaviour
{
    // ====================== LAS DURACIONES ======================
    //
    // Del plan (`Assets/Docs/PLAN_CARTAS_DE_BENDICION.md`): al menos tres
    // veces la maldición más larga. `RiftCurse` usa 20 s de base por 1.5, o
    // sea 30; tres veces son los 90 del piso de esta tabla.
    //
    // Y SUBEN CON LO FÁCIL que esté el juego, igual que todo lo demás: en
    // difícil la bendición dura lo mínimo.

    private static readonly Vector2 EasySeconds = new Vector2(125f, 150f);
    private static readonly Vector2 NormalSeconds = new Vector2(105f, 125f);
    private static readonly Vector2 HardSeconds = new Vector2(90f, 105f);

    /// <summary>Tope de compras de una stat del jugador. El mismo
    /// `maxUpgradeLevel` de la tienda.</summary>
    private const int StatMaxLevel = 10;

    private static BlessingCard instance;

    private float remaining;
    private BlessingTargetKind kind;

    /// <summary>Qué habilidad se prestó y en qué nivel estaba, para
    /// devolverla exactamente ahí.</summary>
    private SpecialAbilityType ability;
    private int abilityLevelBefore;

    /// <summary>Qué stat se prestó y CUÁNTO se le sumó. Se guarda el delta y
    /// no el valor final a propósito: entre que empieza y termina la
    /// bendición el jugador puede comprar esa misma stat en la tienda, y
    /// restaurar un valor absoluto le borraría la compra. Restando lo que se
    /// prestó, la compra sobrevive. Es el mismo criterio del modo gatito (ver
    /// `LuckyCatBuff.ClearStats`).</summary>
    private int stat;
    private float statDelta;
    private int meleeDelta;

    /// <summary>Si hay una bendición corriendo. Lo mira `RiftCurse` para
    /// apagarla cuando llega una maldición nueva.</summary>
    internal static float SecondsLeft => Active ? instance.remaining : 0f;
    internal static bool Active => instance != null && instance.remaining > 0f;

    /// <summary>Las cuatro stats que se pueden prestar.
    ///
    /// ====================== POR QUÉ ESTAS CUATRO Y NO TODA LA TIENDA ======================
    ///
    /// Porque son las que se saben DEVOLVER. La tienda aplica cada compra una
    /// sola vez —te llama a `IncreaseDamage` y se olvida—, así que prestar una
    /// stat cualquiera pide un camino de vuelta propio para cada una.
    ///
    /// Estas cuatro ya tienen ese camino hecho y probado: son exactamente las
    /// que el modo gatito sube y baja cada pocos segundos (ver
    /// `LuckyCatBuff.RerollStats`/`ClearStats`). Reusar su par aplicar/quitar
    /// es lo que hace que una bendición no pueda dejarte una stat inflada
    /// para siempre.</summary>
    private const int StatMoveSpeed = 0;
    private const int StatArrowDamage = 1;
    private const int StatChargeSpeed = 2;
    private const int StatMeleeDamage = 3;

    /// <summary>Entrega una bendición, si hay algo que premiar.
    ///
    /// La llama la curación del Lazo. Devuelve false cuando no quedaba nada
    /// que subir —todo al tope— y en ese caso la curación pasa igual: no se
    /// pierde el pulso, solo no deja carta.</summary>
    // El arte no determina el premio. La ruleta fija el dibujo y conserva
    // el sorteo de mejoras del lazo, incluidas las restricciones de nivel.
    internal static bool HasTarget => CandidateStats().Count != 0 || CandidateAbilities().Count != 0;

    internal static bool Grant() => Grant(-1, null);

    /// <summary>Concede una bendicion que VIENE DE UN LUGAR del mundo: la carta
    /// nace ahi y vuela hasta su sitio (ver `CurseStatusWindow`). Lo usa la
    /// curacion del Lazo, que pasa el centro de su aro rosa.</summary>
    internal static bool Grant(Vector2 from) => Grant(-1, from);

    internal static bool Grant(int chosenArt) => Grant(chosenArt, null);

    internal static bool Grant(int chosenArt, Vector2? from)
    {
        if (chosenArt < -1 || chosenArt >= BlessingFolio.Count) return false;
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null) return false;

        if (instance == null)
        {
            instance = player.GetComponent<BlessingCard>();
            if (instance == null) instance = player.AddComponent<BlessingCard>();
        }

        return instance.Roll(chosenArt, from);
    }

    /// <summary>Termina la bendición ya, devolviendo lo prestado. La llama
    /// `RiftCurse` cuando una maldición nueva se queda con la carta.</summary>
    internal static void EndNow()
    {
        if (instance == null || instance.remaining <= 0f) return;

        instance.Restore();
        instance.remaining = 0f;
    }

    /// <summary>`from` viaja hasta aca sin usarse para nada mas que el vuelo
    /// de la carta: es el punto del mundo donde ocurrio la curacion que la
    /// gano. Ver `CurseStatusWindow.ShowBlessing`.</summary>
    private bool Roll(int chosenArt, Vector2? from)
    {
        // El grimorio sellado guarda los niveles reales. Restituirlos antes
        // de elegir la mejora evita prestar niveles ya comprados.
        if (RiftCurse.StatsBackupForSave != null)
        {
            if (!RiftCurse.CanReceiveBlessing) return false;
            RiftCurse.EndNow();
        }

        // Lo que todavía puede subir, de los dos lados.
        List<SpecialAbilityType> abilities = CandidateAbilities();
        List<int> stats = CandidateStats();

        if (abilities.Count == 0 && stats.Count == 0) return false;

        // 50 y 50 si los dos tienen con qué; si no, el que tenga (plan).
        bool pickAbility = abilities.Count > 0
            && (stats.Count == 0 || Random.value < 0.5f);

        // La anterior se devuelve ANTES de prestar la nueva. Al revés, una
        // bendición que sale sobre la misma habilidad se guardaría como nivel
        // "de antes" el que ya tenía prestado, y al terminar lo dejaría ahí
        // para siempre.
        Restore();

        float seconds = RollSeconds();

        if (pickAbility) GrantAbility(abilities[Random.Range(0, abilities.Count)]);
        else GrantStat(stats[Random.Range(0, stats.Count)]);

        remaining = seconds;

        // La maldición se va en el acto, no cuando le toque.
        RiftCurse.EndNow();

        illustration = chosenArt >= 0 ? chosenArt : illustrations.Next(BlessingFolio.Count);
        CurseStatusWindow.ShowBlessing(Title, Quote, seconds, from);
        CurseStatusWindow.SetRemaining(seconds);

        return true;
    }

    private static float RollSeconds()
    {
        Vector2 range = GameDifficulty.Current == DifficultyLevel.Facil ? EasySeconds
            : GameDifficulty.Current == DifficultyLevel.Dificil ? HardSeconds
            : NormalSeconds;

        return Random.Range(range.x, range.y);
    }

    /// <summary>Las habilidades que el jugador TIENE y que todavía pueden
    /// subir.
    ///
    /// `IsOwned` y no `IsUnlocked`: una habilidad que el gatito presta se va
    /// a apagar sola, y bendecir el nivel de algo que está por desaparecer es
    /// regalar nada.</summary>
    private static List<SpecialAbilityType> CandidateAbilities()
    {
        List<SpecialAbilityType> list = new List<SpecialAbilityType>();

        foreach (SpecialAbilityType type in System.Enum.GetValues(typeof(SpecialAbilityType)))
        {
            if (!AbilityUpgradeRegistry.HasUpgrade(type)) continue;
            if (!AbilityPickup.IsOwned(type)) continue;
            int owned = Active && instance.kind == BlessingTargetKind.Ability && instance.ability == type
                ? instance.abilityLevelBefore : AbilityUpgradeRegistry.GetLevel(type);
            if (owned >= AbilityUpgradeRegistry.MaxLevel) continue;

            list.Add(type);
        }

        return list;
    }

    private static List<int> CandidateStats()
    {
        List<int> list = new List<int>();

        if (PlayerProgress.MoveSpeedPurchases < StatMaxLevel) list.Add(StatMoveSpeed);
        if (PlayerProgress.DamagePurchases < StatMaxLevel) list.Add(StatArrowDamage);
        if (PlayerProgress.ChargeSpeedPurchases < StatMaxLevel) list.Add(StatChargeSpeed);
        if (PlayerProgress.MeleeDamagePurchases < StatMaxLevel) list.Add(StatMeleeDamage);

        return list;
    }

    private void GrantAbility(SpecialAbilityType type)
    {
        kind = BlessingTargetKind.Ability;
        ability = type;
        abilityLevelBefore = AbilityUpgradeRegistry.GetLevel(type);

        int room = AbilityUpgradeRegistry.MaxLevel - abilityLevelBefore;
        grantedLevels = Random.Range(1, room + 1);

        // `SetLevel` y no `AddLevels`: `AddLevels` es progreso ganado y avisa
        // al modo gatito para que lo conserve (ver
        // `LuckyCatBuff.PreservePermanentUpgrade`). Esto es un préstamo y no
        // tiene que quedar.
        AbilityUpgradeRegistry.SetLevel(type, abilityLevelBefore + grantedLevels);
    }

    private void GrantStat(int which)
    {
        kind = BlessingTargetKind.Stat;
        stat = which;

        int room = StatMaxLevel - PurchasesOf(which);
        grantedLevels = Random.Range(1, room + 1);

        switch (which)
        {
            case StatMoveSpeed:
            {
                PlayerController controller = GetComponent<PlayerController>();
                if (controller == null) break;

                statDelta = PlayerProgress.MoveSpeedBonus * grantedLevels;
                controller.IncreaseMoveSpeed(statDelta);
                break;
            }

            case StatArrowDamage:
            {
                PlayerAttack bow = GetComponent<PlayerAttack>();
                if (bow == null) break;

                statDelta = PlayerProgress.DamageBonus * grantedLevels;
                bow.IncreaseDamage(statDelta);
                break;
            }

            case StatChargeSpeed:
            {
                PlayerAttack bow = GetComponent<PlayerAttack>();
                if (bow == null) break;

                statDelta = PlayerProgress.ChargeSpeedBonus * grantedLevels;
                bow.IncreaseChargeSpeed(statDelta);
                break;
            }

            default:
            {
                PlayerMelee melee = GetComponent<PlayerMelee>();
                if (melee == null) break;

                meleeDelta = PlayerProgress.MeleeDamageBonus * grantedLevels;
                melee.IncreaseDamage(meleeDelta);
                break;
            }
        }
    }

    private int grantedLevels;
    // El arte se sortea aparte para no cambiar los dados de la partida.
    private static readonly System.Random illustrations = new System.Random();
    private int illustration;
    internal static string Title => BlessingFolio.Title(instance.illustration);
    internal static string Quote => BlessingFolio.Quote(instance.illustration);
    internal static Sprite Art() => instance != null ? BlessingFolio.Illustration(instance.illustration) : BlessingIconFactory.Heart;

    private static int PurchasesOf(int which)
    {
        switch (which)
        {
            case StatMoveSpeed: return PlayerProgress.MoveSpeedPurchases;
            case StatArrowDamage: return PlayerProgress.DamagePurchases;
            case StatChargeSpeed: return PlayerProgress.ChargeSpeedPurchases;
            default: return PlayerProgress.MeleeDamagePurchases;
        }
    }

    /// <summary>Devuelve lo prestado. Seguro de llamar de más.</summary>
    private void Restore()
    {
        if (kind == BlessingTargetKind.Ability && grantedLevels > 0)
        {
            AbilityUpgradeRegistry.SetLevel(ability, abilityLevelBefore);
        }
        else if (grantedLevels > 0)
        {
            if (Mathf.Abs(statDelta) > 0.0001f)
            {
                switch (stat)
                {
                    case StatMoveSpeed:
                    {
                        PlayerController controller = GetComponent<PlayerController>();
                        if (controller != null) controller.IncreaseMoveSpeed(-statDelta);
                        break;
                    }

                    case StatArrowDamage:
                    {
                        PlayerAttack bow = GetComponent<PlayerAttack>();
                        if (bow != null) bow.IncreaseDamage(-statDelta);
                        break;
                    }

                    case StatChargeSpeed:
                    {
                        PlayerAttack bow = GetComponent<PlayerAttack>();
                        if (bow != null) bow.IncreaseChargeSpeed(-statDelta);
                        break;
                    }
                }
            }

            if (meleeDelta != 0)
            {
                PlayerMelee melee = GetComponent<PlayerMelee>();
                if (melee != null) melee.IncreaseDamage(-meleeDelta);
            }
        }

        grantedLevels = 0;
        statDelta = 0f;
        meleeDelta = 0;
    }

    private void Update()
    {
        if (remaining <= 0f) return;

        // Tiempo de juego: una bendición no se gasta con el menú abierto.
        remaining -= Time.deltaTime;

        if (remaining > 0f)
        {
            CurseStatusWindow.SetRemaining(remaining);
            return;
        }

        remaining = 0f;
        Restore();
        CurseStatusWindow.HideBlessing();
    }

    /// <summary>Si el jugador muere o cambia de piso, lo prestado se devuelve.
    /// Sin esto, morir con una bendición puesta la dejaría aplicada para
    /// siempre: el componente se destruye con la escena y nadie resta el
    /// préstamo.</summary>
    private void OnDestroy()
    {
        if (remaining > 0f)
        {
            Restore();
            if (instance == this) CurseStatusWindow.HideBlessing();
        }
        if (instance == this) instance = null;
    }

    internal static string BonusName
    {
        get
        {
            if (instance.kind == BlessingTargetKind.Ability)
                return GameLanguage.Translate(AbilityPickup.GetLabel(instance.ability));
            switch (instance.stat)
            {
                case StatMoveSpeed: return GameLanguage.IsEnglish ? "Speed" : "Velocidad";
                case StatArrowDamage: return GameLanguage.IsEnglish ? "Arrow damage" : "Daño de flecha";
                case StatChargeSpeed: return GameLanguage.IsEnglish ? "Draw speed" : "Carga del arco";
                default: return GameLanguage.IsEnglish ? "Dagger damage" : "Daño de daga";
            }
        }
    }

    internal static Sprite BonusIcon
    {
        get
        {
            if (instance.kind == BlessingTargetKind.Ability)
                return CatManualArt.Ability(instance.ability);
            switch (instance.stat)
            {
                case StatMoveSpeed: return ShopStatIconFactory.WingedBoot;
                case StatArrowDamage: return ShopStatIconFactory.Broadhead;
                case StatChargeSpeed: return ShopStatIconFactory.Hourglass;
                default: return ShopStatIconFactory.Dagger;
            }
        }
    }

    internal static void Levels(out int owned, out int extra, out int max)
    {
        bool skill = instance.kind == BlessingTargetKind.Ability;
        max = skill ? AbilityUpgradeRegistry.MaxLevel : StatMaxLevel;
        owned = Mathf.Clamp(skill ? instance.abilityLevelBefore : PurchasesOf(instance.stat), 0, max);
        extra = Mathf.Min(max - owned, instance.grantedLevels);
    }

    internal static int WithoutBlessing(SpecialAbilityType type, int level)
    {
        return Active && instance.kind == BlessingTargetKind.Ability && instance.ability == type
            ? Mathf.Min(level, instance.abilityLevelBefore) : level;
    }

    internal static void PreservePermanentUpgrade(SpecialAbilityType type, int amount)
    {
        if (!Active || instance.kind != BlessingTargetKind.Ability || instance.ability != type) return;
        instance.abilityLevelBefore = Mathf.Min(AbilityUpgradeRegistry.MaxLevel,
            instance.abilityLevelBefore + amount);
    }
}
