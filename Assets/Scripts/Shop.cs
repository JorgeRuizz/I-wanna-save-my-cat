using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Shop : MonoBehaviour
{
    /// <summary>Mejoras "default" del jugador (no las de habilidades
    /// desbloqueadas por cofre) — son las que muestra `QuickShopBar`, la
    /// barra siempre visible. Mismo orden en el que aparecen ahí.</summary>
    public enum QuickUpgradeType
    {
        PlayerHp, EnergyCenterHp, MaxAmmo, MoveSpeed, Damage, ChargeSpeed,
        MeleeDamage, MeleeRange, MeleeSpeed, Luck, CritChance
    }

    [Header("Referencias")]
    [SerializeField] private PlayerAttack playerAttack;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerMelee playerMelee;
    [SerializeField] private Health playerHealth;
    [SerializeField] private BarricadePlacer barricadePlacer;
    [SerializeField] private SpikeTrapPlacer spikeTrapPlacer;
    [SerializeField] private GameObject shopPanel;
    [SerializeField] private GameObject menuPanel;
    [Tooltip("Contenedor único con todas las filas de ícono de habilidades del HUD (Auto Dagger Hud Row, Boomerang Hud Row, etc.) — se oculta mientras el menú o la tienda estén abiertos, para que no se vean detrás.")]
    [SerializeField] private GameObject abilitiesHud;
    [SerializeField] private string energyCenterTag = "EnergyCenter";
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private GameOverStats gameOverStats;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private RoundManager roundManager;
    [SerializeField] private LevelExitDoor levelExitDoor;

    [Header("Niveles (todas las mejoras comparten el mismo tope)")]
    [SerializeField] private int maxUpgradeLevel = 10;
    [SerializeField] private float notEnoughShakeMagnitude = 0.12f;

    [Header("Vida del jugador")]
    [Tooltip("Cuánta vida máxima suma cada compra. El tope sale de Max Upgrade Level (10 niveles): con 49 y la vida base de 10, el jugador llega a 500 de vida. Antes sumaba 10 por nivel y el techo quedaba en 110, que a la altura del nivel 7 de la torre es nada.")]
    [SerializeField] private int playerHpIncrease = 49;
    [SerializeField] private int playerHpBaseCost = 10;
    [SerializeField] private float playerHpCostGrowth = 1.3f;
    [SerializeField] private Text playerHpCostText;
    [SerializeField] private Text playerHpLevelText;
    [SerializeField] private LevelPipBar playerHpPipBar;

    [Header("Vida de los centros de energía (todos los activos a la vez)")]
    [Tooltip("Lo mismo que Player Hp Increase y por el mismo motivo: con 49 y la vida base de 10, un Centro llega a 500.")]
    [SerializeField] private int energyCenterHpIncrease = 49;
    [SerializeField] private int energyCenterHpBaseCost = 10;
    [SerializeField] private float energyCenterHpCostGrowth = 1.3f;
    [SerializeField] private Text energyCenterHpCostText;
    [SerializeField] private Text energyCenterHpLevelText;
    [SerializeField] private LevelPipBar energyCenterHpPipBar;

    [Header("Flechas (precio fijo, no sube, no tiene nivel)")]
    [SerializeField] private int arrowBatchSize = 5;
    [SerializeField] private int arrowBatchCost = 8;
    [SerializeField] private Text arrowCostText;

    [Header("Barricada (precio fijo — comprarla abre el modo colocación en vez de darte algo directo, ver BarricadePlacer)")]
    [SerializeField] private int barricadeCost = 40;
    [SerializeField] private Text barricadeCostText;
    [Tooltip("La Barricada siempre nace con esta cantidad de VECES la vida máxima ACTUAL del jugador (no una copia 1:1) — así aguanta bastante más que un golpe cualquiera del jugador, pensada para tapar caminos un buen rato.")]
    [SerializeField] private float barricadeHealthMultiplier = 3f;

    [Header("Trampa de Pinchos comprable (precio fijo — comprarla abre el modo colocación, ver SpikeTrapPlacer; dura 5 rondas, se coloca en cualquier celda caminable)")]
    [SerializeField] private int spikeTrapCost = 25;
    [SerializeField] private Text spikeTrapCostText;

    [Header("Trampa electrificante (precio inicial provisional; ver ElectrifyingTrapPlacer)")]
    [SerializeField] private int electrifyingTrapCost = 50;

    [Header("Reja de Hierro (precio fijo — comprarla abre el modo colocación, ver GratePlacer; se instala de pared a pared y después se sube/baja gratis desde su palanca)")]
    [SerializeField] private int ironGrateCost = 70;
    [SerializeField] private Text ironGrateCostText;

    [Header("Capacidad máxima de flechas")]
    [SerializeField] private int maxAmmoIncrease = 5;
    [SerializeField] private int maxAmmoBaseCost = 15;
    [SerializeField] private float maxAmmoCostGrowth = 1.3f;
    [SerializeField] private Text maxAmmoCostText;
    [SerializeField] private Text maxAmmoLevelText;
    [SerializeField] private LevelPipBar maxAmmoPipBar;

    [Header("Velocidad de movimiento")]
    [SerializeField] private float moveSpeedIncrease = 0.3f;
    [SerializeField] private int moveSpeedBaseCost = 10;
    [SerializeField] private float moveSpeedCostGrowth = 1.3f;
    [SerializeField] private Text moveSpeedCostText;
    [SerializeField] private Text moveSpeedLevelText;
    [SerializeField] private LevelPipBar moveSpeedPipBar;

    [Header("Daño de disparo")]
    [SerializeField] private float damageIncrease = 0.7f;
    [SerializeField] private int damageBaseCost = 15;
    [SerializeField] private float damageCostGrowth = 1.3f;
    [SerializeField] private Text damageCostText;
    [SerializeField] private Text damageLevelText;
    [SerializeField] private LevelPipBar damagePipBar;

    [Header("Velocidad de carga (baja el tiempo de carga máximo)")]
    [SerializeField] private float chargeSpeedIncrease = 0.1f;
    [SerializeField] private int chargeSpeedBaseCost = 15;
    [SerializeField] private float chargeSpeedCostGrowth = 1.3f;
    [SerializeField] private Text chargeSpeedCostText;
    [SerializeField] private Text chargeSpeedLevelText;
    [SerializeField] private LevelPipBar chargeSpeedPipBar;

    [Header("Daga - Daño")]
    [SerializeField] private int meleeDamageIncrease = 1;
    [SerializeField] private int meleeDamageBaseCost = 10;
    [SerializeField] private float meleeDamageCostGrowth = 1.3f;
    [SerializeField] private Text meleeDamageCostText;
    [SerializeField] private Text meleeDamageLevelText;
    [SerializeField] private LevelPipBar meleeDamagePipBar;

    [Header("Daga - Alcance")]
    [SerializeField] private float meleeRangeIncrease = 0.3f;
    [SerializeField] private int meleeRangeBaseCost = 10;
    [SerializeField] private float meleeRangeCostGrowth = 1.3f;
    [SerializeField] private Text meleeRangeCostText;
    [SerializeField] private Text meleeRangeLevelText;
    [SerializeField] private LevelPipBar meleeRangePipBar;

    [Header("Daga - Velocidad de ataque (baja el cooldown)")]
    [SerializeField] private float meleeSpeedIncrease = 0.1f;
    [SerializeField] private int meleeSpeedBaseCost = 10;
    [SerializeField] private float meleeSpeedCostGrowth = 1.3f;
    [SerializeField] private Text meleeSpeedCostText;
    [SerializeField] private Text meleeSpeedLevelText;
    [SerializeField] private LevelPipBar meleeSpeedPipBar;

    [Header("Suerte (cada nivel aplica la mitad de estos valores al loot de monedas y flechas)")]
    [SerializeField] private int luckCoinIncrease = 2;
    [SerializeField] private float luckArrowChanceIncrease = 0.15f;
    [SerializeField] private int luckBaseCost = 5;
    [SerializeField] private float luckCostGrowth = 1.3f;
    [SerializeField] private Text luckCostText;
    [SerializeField] private Text luckLevelText;
    [SerializeField] private LevelPipBar luckPipBar;

    [Header("Probabilidad de Crítico (aplica a CUALQUIER ataque: flechas, daga, boomerang, meteoros, etc.)")]
    [SerializeField] private float critChanceIncrease = 0.05f;
    [SerializeField] private int critChanceBaseCost = 15;
    [SerializeField] private float critChanceCostGrowth = 1.3f;
    [Tooltip("Cuánto multiplica el daño un golpe crítico (se sortea un valor al azar entre estos dos cada vez que critica). No sube con las compras — las compras solo suben la PROBABILIDAD de que pase.")]
    [SerializeField] private float critMultiplierMin = 1.5f;
    [SerializeField] private float critMultiplierMax = 2.5f;
    [SerializeField] private Text critChanceCostText;
    [SerializeField] private Text critChanceLevelText;
    [SerializeField] private LevelPipBar critChancePipBar;

    [Header("Mejoras POR HABILIDAD (tope propio de 5 niveles, no 10 — más caras, y cada nivel se nota mucho)")]
    [SerializeField] private int abilityMaxUpgradeLevel = 5;

    [Header("Boomerang (un solo botón, 5 niveles — cooldown y velocidad suben juntos en los niveles 1/3/4, +1 boomerang en los niveles 2/5 — ya NO depende de \"Carga Flecha\" ni ninguna stat general)")]
    [SerializeField] private int boomerangUpgradeBaseCost = 35;
    [SerializeField] private float boomerangUpgradeCostGrowth = 1.5f;
    [SerializeField] private Text boomerangUpgradeCostText;
    [SerializeField] private Text boomerangUpgradeLevelText;
    [SerializeField] private LevelPipBar boomerangUpgradePipBar;

    [Header("Lluvia de Meteoros (un solo botón, 5 niveles — cooldown y densidad juntos en 1/3, área en 3, velocidad de caída + área de impacto en 4, +4 meteoritos en 2/5 — ver MeteorRainAbility para el detalle)")]
    [SerializeField] private int meteorRainUpgradeBaseCost = 35;
    [SerializeField] private float meteorRainUpgradeCostGrowth = 1.5f;
    [SerializeField] private Text meteorRainUpgradeCostText;
    [SerializeField] private Text meteorRainUpgradeLevelText;
    [SerializeField] private LevelPipBar meteorRainUpgradePipBar;

    [Header("Hacha Voladora (un solo botón, 5 niveles — cooldown y velocidad juntos en 1/3/4, precisión de lado en 1, distancia + radio de golpe en 4, de 2 a 3 hachas en el nivel 2 y a 5 en el nivel 5 — ver FlyingAxesAbility para el detalle)")]
    [SerializeField] private int flyingAxesUpgradeBaseCost = 35;
    [SerializeField] private float flyingAxesUpgradeCostGrowth = 1.5f;
    [SerializeField] private Text flyingAxesUpgradeCostText;
    [SerializeField] private Text flyingAxesUpgradeLevelText;
    [SerializeField] private LevelPipBar flyingAxesUpgradePipBar;

    [Header("Dagas Arrojadizas (un solo botón, 5 niveles — cooldown/velocidad/intervalo juntos en 1/3, cooldown/velocidad + distancia + radio en 4, +1 daga en el nivel 2 y +2 más en el nivel 5 — ver ThrowingDaggersAbility para el detalle)")]
    [SerializeField] private int throwingDaggersUpgradeBaseCost = 35;
    [SerializeField] private float throwingDaggersUpgradeCostGrowth = 1.5f;
    [SerializeField] private Text throwingDaggersUpgradeCostText;
    [SerializeField] private Text throwingDaggersUpgradeLevelText;
    [SerializeField] private LevelPipBar throwingDaggersUpgradePipBar;

    [Header("Meteoros Dirigidos (un solo botón, 5 niveles — cooldown y velocidad juntos en 1/3/4, +1 meteorito en el nivel 2 y +2 más en el nivel 5 — ver DirectedMeteorsAbility para el detalle)")]
    [SerializeField] private int directedMeteorsUpgradeBaseCost = 35;
    [SerializeField] private float directedMeteorsUpgradeCostGrowth = 1.5f;
    [SerializeField] private Text directedMeteorsUpgradeCostText;
    [SerializeField] private Text directedMeteorsUpgradeLevelText;
    [SerializeField] private LevelPipBar directedMeteorsUpgradePipBar;

    [Header("Hueso Rebotante (un solo botón, 5 niveles — cooldown y velocidad juntos en 1/3/4, rebotes + radio en 4, +1 hueso en el nivel 2 y +1 más en el nivel 5 — ver BoneThrowAbility para el detalle)")]
    [SerializeField] private int boneThrowUpgradeBaseCost = 35;
    [SerializeField] private float boneThrowUpgradeCostGrowth = 1.5f;
    [SerializeField] private Text boneThrowUpgradeCostText;
    [SerializeField] private Text boneThrowUpgradeLevelText;
    [SerializeField] private LevelPipBar boneThrowUpgradePipBar;

    [Header("Ráfaga de Huesos (un solo botón, 5 niveles — cooldown/densidad juntos en 1/3, velocidad + rebotes + radio en 4, +4 huesos en el nivel 2 y +4 más en el nivel 5 — ver BoneBurstAbility para el detalle)")]
    [SerializeField] private int boneBurstUpgradeBaseCost = 35;
    [SerializeField] private float boneBurstUpgradeCostGrowth = 1.5f;
    [SerializeField] private Text boneBurstUpgradeCostText;
    [SerializeField] private Text boneBurstUpgradeLevelText;
    [SerializeField] private LevelPipBar boneBurstUpgradePipBar;

    [Header("Tormenta Eléctrica (un solo botón, 5 niveles — cooldown/densidad juntos en 1/3, margen de borde en 4, +2 rayos en el nivel 2 y +2 más en el nivel 5 — reemplaza el viejo StormBoltPurchases — ver LightningStormAbility para el detalle)")]
    [SerializeField] private int lightningStormUpgradeBaseCost = 35;
    [SerializeField] private float lightningStormUpgradeCostGrowth = 1.5f;
    [SerializeField] private Text lightningStormUpgradeCostText;
    [SerializeField] private Text lightningStormUpgradeLevelText;
    [SerializeField] private LevelPipBar lightningStormUpgradePipBar;

    [Header("Orbe Orbital (un solo botón, 5 niveles — frecuencia/velocidad de giro juntas en 1/3/4, radio de golpe en 4, +1 orbe en el nivel 2 y +2 más en el nivel 5 — ver OrbitalOrbsAbility para el detalle)")]
    [SerializeField] private int orbitalOrbsUpgradeBaseCost = 35;
    [SerializeField] private float orbitalOrbsUpgradeCostGrowth = 1.5f;
    [SerializeField] private Text orbitalOrbsUpgradeCostText;
    [SerializeField] private Text orbitalOrbsUpgradeLevelText;
    [SerializeField] private LevelPipBar orbitalOrbsUpgradePipBar;

    [Header("Vampiro Acompañante (un solo botón, 5 niveles — cooldown y velocidad juntos en 1/3/4, distancia + radio en 4, +1 bola en el nivel 2 y +2 más en el nivel 5 — ver VampireCompanionAbility para el detalle)")]
    [SerializeField] private int vampireCompanionUpgradeBaseCost = 35;
    [SerializeField] private float vampireCompanionUpgradeCostGrowth = 1.5f;
    [SerializeField] private Text vampireCompanionUpgradeCostText;
    [SerializeField] private Text vampireCompanionUpgradeLevelText;
    [SerializeField] private LevelPipBar vampireCompanionUpgradePipBar;

    [Header("Cobra (un solo botón, 5 niveles — sube vida, daño del veneno y cadencia a la vez; ver CobraCompanion)")]
    [Tooltip("50 el primer nivel, a pedido. Es mas caro que las otras companeras porque la Cobra no se invoca: cuando la conseguis ya pasaste por el trabajo de encontrar una serpiente y acercarte, asi que cada nivel vale mas.")]
    [SerializeField] private int cobraUpgradeBaseCost = 50;
    [SerializeField] private float cobraUpgradeCostGrowth = 1.5f;
    [SerializeField] private Text cobraUpgradeCostText;
    [SerializeField] private Text cobraUpgradeLevelText;
    [SerializeField] private LevelPipBar cobraUpgradePipBar;

    [Header("Látigo (un solo botón, 5 niveles — velocidad, alcance y cooldown mejoran en CADA nivel; el 5 suma las diagonales. Ver WhipAbility)")]
    [Tooltip("Barato: el Látigo pega el triple que la daga pero tarda el triple en volver (mismo daño por segundo), y su gracia es la cobertura. Cada nivel se nota igual porque los tres números suben juntos.")]
    [SerializeField] private int whipUpgradeBaseCost = 30;
    [SerializeField] private float whipUpgradeCostGrowth = 1.5f;
    [SerializeField] private Text whipUpgradeCostText;
    [SerializeField] private Text whipUpgradeLevelText;
    [SerializeField] private LevelPipBar whipUpgradePipBar;

    [Header("Ninja del Sol (un solo botón, 5 niveles — la 1ª baja el enfriamiento; de la 2ª a la 5ª suman una estrella por ráfaga y lo siguen bajando. Ver SunNinjaAbility)")]
    [Tooltip("Las 35 de las demás automáticas. No es más cara aunque llegue a tirar cinco estrellas: el daño por estrella ronda el de una flecha cargada, así que lo que multiplica son EFECTOS de control, no una ráfaga que limpie la sala.")]
    [SerializeField] private int sunNinjaUpgradeBaseCost = 35;
    [SerializeField] private float sunNinjaUpgradeCostGrowth = 1.5f;
    [SerializeField] private Text sunNinjaUpgradeCostText;
    [SerializeField] private Text sunNinjaUpgradeLevelText;
    [SerializeField] private LevelPipBar sunNinjaUpgradePipBar;

    [Header("Escudo (un solo botón, 5 niveles — la rebaja de daño y la esquiva suben juntas en cada nivel. Ver ShieldAbility)")]
    [Tooltip("Más caro que las 35 de las demás y más barato que las 50 de la Cobra. Es defensa PERMANENTE: no se gasta, no tiene cooldown y no hay que apuntarla, así que se paga una vez y trabaja toda la partida. Pero tampoco mata nada, que es lo que la deja por debajo de la Cobra.")]
    [SerializeField] private int shieldUpgradeBaseCost = 45;
    [SerializeField] private float shieldUpgradeCostGrowth = 1.5f;

    [Header("Ventisca Helada (un solo botón, 5 niveles — cooldown/rampa juntos en 1/3, tiempo congelado en 4/5, +25% radio en 2/5 — ver IceBlizzardAbility para el detalle)")]
    [SerializeField] private int iceBlizzardUpgradeBaseCost = 35;
    [SerializeField] private float iceBlizzardUpgradeCostGrowth = 1.5f;
    [SerializeField] private Text iceBlizzardUpgradeCostText;
    [SerializeField] private Text iceBlizzardUpgradeLevelText;
    [SerializeField] private LevelPipBar iceBlizzardUpgradePipBar;

    [Header("Daga Automática (un solo botón, 5 niveles — cooldown/rango juntos en 1/3/4, ángulo del cono +65° en 2, giro completo 360° en 5 — desligado por completo de \"Daño Daga\"/\"Velocidad Daga\"/\"Rango Daga\" — ver PlayerMelee para el detalle)")]
    [SerializeField] private int autoDaggerUpgradeBaseCost = 35;
    [SerializeField] private float autoDaggerUpgradeCostGrowth = 1.5f;
    [SerializeField] private Text autoDaggerUpgradeCostText;
    [SerializeField] private Text autoDaggerUpgradeLevelText;
    [SerializeField] private LevelPipBar autoDaggerUpgradePipBar;

    [Header("Disparo Triple (un solo botón, 5 niveles — sin cooldown propio, cada nivel suma 2 flechas más al abanico: 3 base, 5/7/9/11/13 — ver PlayerAttack para el detalle)")]
    [SerializeField] private int tripleShotUpgradeBaseCost = 35;
    [SerializeField] private float tripleShotUpgradeCostGrowth = 1.5f;
    [SerializeField] private Text tripleShotUpgradeCostText;
    [SerializeField] private Text tripleShotUpgradeLevelText;
    [SerializeField] private LevelPipBar tripleShotUpgradePipBar;

    [Header("Crossbow Automático (un solo botón, 5 niveles — recarga en 1/3/4, recámara +1 en 2 y +1 más en 5 — ver PlayerAttack para el detalle)")]
    [SerializeField] private int crossbowUpgradeBaseCost = 35;
    [SerializeField] private float crossbowUpgradeCostGrowth = 1.5f;
    [SerializeField] private Text crossbowUpgradeCostText;
    [SerializeField] private Text crossbowUpgradeLevelText;
    [SerializeField] private LevelPipBar crossbowUpgradePipBar;

    [Header("Aura de Espinas (un solo botón, 5 niveles — desde el nivel 1 desbloquea una ráfaga de espinas en 360° al recibir golpes, +4 espinas en 2/5, cooldown interno en 3, radio+distancia en 4 — ver ThornsAuraAbility para el detalle)")]
    [SerializeField] private int thornsAuraUpgradeBaseCost = 35;
    [SerializeField] private float thornsAuraUpgradeCostGrowth = 1.5f;
    [SerializeField] private Text thornsAuraUpgradeCostText;
    [SerializeField] private Text thornsAuraUpgradeLevelText;
    [SerializeField] private LevelPipBar thornsAuraUpgradePipBar;

    [Header("Trampas al Morir (un solo botón, 5 niveles — sube Drop Chance y Duración en rondas, nivel 5 suelta 2 trampas por vez — ver GoblinAI para el detalle)")]
    [SerializeField] private int deathTrapsUpgradeBaseCost = 30;
    [SerializeField] private float deathTrapsUpgradeCostGrowth = 1.4f;
    [SerializeField] private Text deathTrapsUpgradeCostText;
    [SerializeField] private Text deathTrapsUpgradeLevelText;
    [SerializeField] private LevelPipBar deathTrapsUpgradePipBar;

    [Header("Golpe Congelante (un solo botón, 5 niveles — sube probabilidad de congelar por golpe y cuánto dura congelado — ver FreezeOnHitSystem para el detalle)")]
    [SerializeField] private int freezeOnHitUpgradeBaseCost = 35;
    [SerializeField] private float freezeOnHitUpgradeCostGrowth = 1.5f;
    [SerializeField] private Text freezeOnHitUpgradeCostText;
    [SerializeField] private Text freezeOnHitUpgradeLevelText;
    [SerializeField] private LevelPipBar freezeOnHitUpgradePipBar;

    [Header("Sombra (un solo botón, 5 niveles — sube cuánto pega la copia de la sombra, del 50% de tu daño sin mejoras al 100% en el nivel 5; no hay nada más que mejorar, lo demás lo decide lo que hagas vos — ver ShadowClone/ShadowCloneAbility)")]
    [SerializeField] private int shadowCloneUpgradeBaseCost = 35;
    [SerializeField] private float shadowCloneUpgradeCostGrowth = 1.5f;

    [Header("Feedback")]
    [SerializeField] private Text statusText;
    [SerializeField] private string notEnoughMessage = "No te alcanza";
    [SerializeField] private float statusMessageDuration = 1.5f;

    [Header("Pantalla de muerte / reintentar ronda")]
    [SerializeField] private Text continueButtonText;
    [SerializeField] private string normalContinueLabel = "CONTINUAR";
    [SerializeField] private Button buyRespawnButton;
    [SerializeField] private GameObject buyRespawnLockIcon;
    [SerializeField] private Text buyRespawnLabelText;
    [SerializeField] private Text buyRespawnCostText;
    [SerializeField] private int respawnSkipBaseCost = 15;
    [SerializeField] private float respawnSkipCostGrowth = 1.3f;

    public RoundEvent OnRetryConfirmed = new RoundEvent();

    private float statusTimer;
    private bool isRetryPending;

    private int CurrentRespawnSkipCost => ComputeCost(respawnSkipBaseCost, respawnSkipCostGrowth, PlayerProgress.RespawnSkipPurchases);

    private int CurrentPlayerHpCost => ComputeCost(playerHpBaseCost, playerHpCostGrowth, PlayerProgress.PlayerHpPurchases);
    private int CurrentEnergyCenterHpCost => ComputeCost(energyCenterHpBaseCost, energyCenterHpCostGrowth, PlayerProgress.EnergyCenterHpPurchases);
    private int CurrentMoveSpeedCost => ComputeCost(moveSpeedBaseCost, moveSpeedCostGrowth, PlayerProgress.MoveSpeedPurchases);
    private int CurrentDamageCost => ComputeCost(damageBaseCost, damageCostGrowth, PlayerProgress.DamagePurchases);
    private int CurrentChargeSpeedCost => ComputeCost(chargeSpeedBaseCost, chargeSpeedCostGrowth, PlayerProgress.ChargeSpeedPurchases);
    private int CurrentLuckCost => ComputeCost(luckBaseCost, luckCostGrowth, PlayerProgress.LuckPurchases);
    private int CurrentMeleeDamageCost => ComputeCost(meleeDamageBaseCost, meleeDamageCostGrowth, PlayerProgress.MeleeDamagePurchases);
    private int CurrentMeleeRangeCost => ComputeCost(meleeRangeBaseCost, meleeRangeCostGrowth, PlayerProgress.MeleeRangePurchases);
    private int CurrentMeleeSpeedCost => ComputeCost(meleeSpeedBaseCost, meleeSpeedCostGrowth, PlayerProgress.MeleeSpeedPurchases);
    private int CurrentMaxAmmoCost => ComputeCost(maxAmmoBaseCost, maxAmmoCostGrowth, PlayerProgress.MaxAmmoPurchases);
    private int CurrentCritChanceCost => ComputeCost(critChanceBaseCost, critChanceCostGrowth, PlayerProgress.CritChancePurchases);
    private int CurrentBoomerangUpgradeCost => ComputeCost(boomerangUpgradeBaseCost, boomerangUpgradeCostGrowth, PlayerProgress.BoomerangUpgradePurchases);
    private int CurrentMeteorRainUpgradeCost => ComputeCost(meteorRainUpgradeBaseCost, meteorRainUpgradeCostGrowth, PlayerProgress.MeteorRainUpgradePurchases);
    private int CurrentFlyingAxesUpgradeCost => ComputeCost(flyingAxesUpgradeBaseCost, flyingAxesUpgradeCostGrowth, PlayerProgress.FlyingAxesUpgradePurchases);
    private int CurrentThrowingDaggersUpgradeCost => ComputeCost(throwingDaggersUpgradeBaseCost, throwingDaggersUpgradeCostGrowth, PlayerProgress.ThrowingDaggersUpgradePurchases);
    private int CurrentDirectedMeteorsUpgradeCost => ComputeCost(directedMeteorsUpgradeBaseCost, directedMeteorsUpgradeCostGrowth, PlayerProgress.DirectedMeteorsUpgradePurchases);
    private int CurrentBoneThrowUpgradeCost => ComputeCost(boneThrowUpgradeBaseCost, boneThrowUpgradeCostGrowth, PlayerProgress.BoneThrowUpgradePurchases);
    private int CurrentBoneBurstUpgradeCost => ComputeCost(boneBurstUpgradeBaseCost, boneBurstUpgradeCostGrowth, PlayerProgress.BoneBurstUpgradePurchases);
    private int CurrentLightningStormUpgradeCost => ComputeCost(lightningStormUpgradeBaseCost, lightningStormUpgradeCostGrowth, PlayerProgress.LightningStormUpgradePurchases);
    private int CurrentOrbitalOrbsUpgradeCost => ComputeCost(orbitalOrbsUpgradeBaseCost, orbitalOrbsUpgradeCostGrowth, PlayerProgress.OrbitalOrbsUpgradePurchases);
    private int CurrentVampireCompanionUpgradeCost => ComputeCost(vampireCompanionUpgradeBaseCost, vampireCompanionUpgradeCostGrowth, PlayerProgress.VampireCompanionUpgradePurchases);
    private int CurrentCobraUpgradeCost => ComputeCost(cobraUpgradeBaseCost, cobraUpgradeCostGrowth, PlayerProgress.CobraUpgradePurchases);
    private int CurrentWhipUpgradeCost => ComputeCost(whipUpgradeBaseCost, whipUpgradeCostGrowth, PlayerProgress.WhipUpgradePurchases);
    [SerializeField] private int projectedBeamBaseCost = 35;
    [SerializeField] private float projectedBeamGrowth = 1.5f;
    private int BeamPurchases => BlessingCard.WithoutBlessing(SpecialAbilityType.Proyectada,
        LuckyCatBuff.OwnedUpgradeLevel(SpecialAbilityType.Proyectada));
    private int BeamUpgradeCost => ComputeCost(projectedBeamBaseCost, projectedBeamGrowth, BeamPurchases);
    private int CurrentSunNinjaUpgradeCost => ComputeCost(sunNinjaUpgradeBaseCost, sunNinjaUpgradeCostGrowth, PlayerProgress.SunNinjaUpgradePurchases);
    private int CurrentShieldUpgradeCost => ComputeCost(shieldUpgradeBaseCost, shieldUpgradeCostGrowth, PlayerProgress.ShieldUpgradePurchases);
    private int CurrentIceBlizzardUpgradeCost => ComputeCost(iceBlizzardUpgradeBaseCost, iceBlizzardUpgradeCostGrowth, PlayerProgress.IceBlizzardUpgradePurchases);
    private int CurrentAutoDaggerUpgradeCost => ComputeCost(autoDaggerUpgradeBaseCost, autoDaggerUpgradeCostGrowth, PlayerProgress.AutoDaggerUpgradePurchases);
    private int CurrentTripleShotUpgradeCost => ComputeCost(tripleShotUpgradeBaseCost, tripleShotUpgradeCostGrowth, PlayerProgress.TripleShotUpgradePurchases);
    private int CurrentCrossbowUpgradeCost => ComputeCost(crossbowUpgradeBaseCost, crossbowUpgradeCostGrowth, PlayerProgress.CrossbowUpgradePurchases);
    private int CurrentThornsAuraUpgradeCost => ComputeCost(thornsAuraUpgradeBaseCost, thornsAuraUpgradeCostGrowth, PlayerProgress.ThornsAuraUpgradePurchases);
    private int CurrentDeathTrapsUpgradeCost => ComputeCost(deathTrapsUpgradeBaseCost, deathTrapsUpgradeCostGrowth, PlayerProgress.DeathTrapsUpgradePurchases);
    private int CurrentFreezeOnHitUpgradeCost => ComputeCost(freezeOnHitUpgradeBaseCost, freezeOnHitUpgradeCostGrowth, PlayerProgress.FreezeOnHitUpgradePurchases);
    private int CurrentShadowCloneUpgradeCost => ComputeCost(shadowCloneUpgradeBaseCost, shadowCloneUpgradeCostGrowth, PlayerProgress.ShadowCloneUpgradePurchases);

    private void Start()
    {
        // No es "progreso comprado" como los demás — son solo los topes del
        // multiplicador configurados acá en el Inspector, así que se sincronizan
        // siempre (no achica el problema de reintentar 4.73 "campo se reinicia
        // con R" porque CritSystem los lee frescos de PlayerProgress cada vez).
        PlayerProgress.CritMultiplierMin = critMultiplierMin;
        PlayerProgress.CritMultiplierMax = critMultiplierMax;

        ReapplyStoredProgress();
        CloseAll();
        UpdateAllCostTexts();

        if (GetComponent<QuickShopBar>() == null) gameObject.AddComponent<QuickShopBar>();
        if (GetComponent<TopHud>() == null) gameObject.AddComponent<TopHud>();
        if (GetComponent<ArrowTypeHud>() == null) gameObject.AddComponent<ArrowTypeHud>();
        if (GetComponent<ShopPanelUI>() == null) gameObject.AddComponent<ShopPanelUI>();
        if (GetComponent<MenuPanelUI>() == null) gameObject.AddComponent<MenuPanelUI>();
        if (GetComponent<ProjectCreditsMenu>() == null) gameObject.AddComponent<ProjectCreditsMenu>();
        if (GetComponent<ProjectReviewsMenu>() == null) gameObject.AddComponent<ProjectReviewsMenu>();
        if (GetComponent<AbilitiesHudIconStyler>() == null) gameObject.AddComponent<AbilitiesHudIconStyler>();
        if (GetComponent<Minimap>() == null) gameObject.AddComponent<Minimap>();
        if (GetComponent<FullscreenToggle>() == null) gameObject.AddComponent<FullscreenToggle>();
        // Va pegado al minimapa y se acomoda solo encima de él (ver
        // TowerProgressHud.TrySnapAboveMinimap), así que conviene que se
        // agreguen juntos y en este orden.
        if (GetComponent<TowerProgressHud>() == null) gameObject.AddComponent<TowerProgressHud>();
        if (GetComponent<LevelIntroSequence>() == null) gameObject.AddComponent<LevelIntroSequence>();
        if (GetComponent<EnergyCenterShopButton>() == null) gameObject.AddComponent<EnergyCenterShopButton>();
        if (GetComponent<EnergyCenterAbilityIcons>() == null) gameObject.AddComponent<EnergyCenterAbilityIcons>();
    }

    private static int ComputeCost(int baseCost, float growth, int purchases)
    {
        return Mathf.RoundToInt(baseCost * Mathf.Pow(growth, purchases));
    }

    /// <summary>True si el panel grande de Tienda o el de Menú están
    /// abiertos — `QuickShopBar` se oculta mientras tanto, para no mostrar
    /// dos tiendas superpuestas en pantalla.</summary>
    public bool IsAnyPanelOpen => (shopPanel != null && shopPanel.activeSelf) || (menuPanel != null && menuPanel.activeSelf);

    public int QuickUpgradeMaxLevel => maxUpgradeLevel;

    /// <summary>Despacha a cada `CurrentXCost` ya existente — `QuickShopBar`
    /// usa esto en vez de leer el costo de cada mejora a mano, así el
    /// cálculo de precio sigue viviendo en un solo lugar.</summary>
    public int GetQuickUpgradeCost(QuickUpgradeType type)
    {
        switch (type)
        {
            case QuickUpgradeType.PlayerHp: return CurrentPlayerHpCost;
            case QuickUpgradeType.EnergyCenterHp: return CurrentEnergyCenterHpCost;
            case QuickUpgradeType.MaxAmmo: return CurrentMaxAmmoCost;
            case QuickUpgradeType.MoveSpeed: return CurrentMoveSpeedCost;
            case QuickUpgradeType.Damage: return CurrentDamageCost;
            case QuickUpgradeType.ChargeSpeed: return CurrentChargeSpeedCost;
            case QuickUpgradeType.MeleeDamage: return CurrentMeleeDamageCost;
            case QuickUpgradeType.MeleeRange: return CurrentMeleeRangeCost;
            case QuickUpgradeType.MeleeSpeed: return CurrentMeleeSpeedCost;
            case QuickUpgradeType.Luck: return CurrentLuckCost;
            case QuickUpgradeType.CritChance: return CurrentCritChanceCost;
            default: return 0;
        }
    }

    public int GetQuickUpgradePurchases(QuickUpgradeType type)
    {
        switch (type)
        {
            case QuickUpgradeType.PlayerHp: return PlayerProgress.PlayerHpPurchases;
            case QuickUpgradeType.EnergyCenterHp: return PlayerProgress.EnergyCenterHpPurchases;
            case QuickUpgradeType.MaxAmmo: return PlayerProgress.MaxAmmoPurchases;
            case QuickUpgradeType.MoveSpeed: return PlayerProgress.MoveSpeedPurchases;
            case QuickUpgradeType.Damage: return PlayerProgress.DamagePurchases;
            case QuickUpgradeType.ChargeSpeed: return PlayerProgress.ChargeSpeedPurchases;
            case QuickUpgradeType.MeleeDamage: return PlayerProgress.MeleeDamagePurchases;
            case QuickUpgradeType.MeleeRange: return PlayerProgress.MeleeRangePurchases;
            case QuickUpgradeType.MeleeSpeed: return PlayerProgress.MeleeSpeedPurchases;
            case QuickUpgradeType.Luck: return PlayerProgress.LuckPurchases;
            case QuickUpgradeType.CritChance: return PlayerProgress.CritChancePurchases;
            default: return 0;
        }
    }

    /// <summary>Despacha al `BuyX()` público ya existente — reusa EXACTAMENTE
    /// la misma lógica de compra (gasto, aplicar efecto, refrescar textos
    /// del panel grande) que usa el botón de siempre dentro de la Tienda.</summary>
    public void BuyQuickUpgrade(QuickUpgradeType type)
    {
        switch (type)
        {
            case QuickUpgradeType.PlayerHp: BuyPlayerMaxHp(); break;
            case QuickUpgradeType.EnergyCenterHp: BuyEnergyCenterMaxHp(); break;
            case QuickUpgradeType.MaxAmmo: BuyMaxAmmo(); break;
            case QuickUpgradeType.MoveSpeed: BuyMoveSpeed(); break;
            case QuickUpgradeType.Damage: BuyDamage(); break;
            case QuickUpgradeType.ChargeSpeed: BuyChargeSpeed(); break;
            case QuickUpgradeType.MeleeDamage: BuyMeleeDamage(); break;
            case QuickUpgradeType.MeleeRange: BuyMeleeRange(); break;
            case QuickUpgradeType.MeleeSpeed: BuyMeleeSpeed(); break;
            case QuickUpgradeType.Luck: BuyLuck(); break;
            case QuickUpgradeType.CritChance: BuyCritChance(); break;
        }
    }

    private const int ShopRowIconSize = 40;
    private const int RabbitRebuyCost = 5000;

    /// <summary>Filas de las 11 mejoras niveladas de siempre + las compras
    /// planas de flechas, barricada y trampas para el panel grande rediseñado
    /// (`ShopPanelUI`) — vive acá adentro (no en un helper aparte) para
    /// poder cerrar directo sobre los `CurrentXCost`/campos privados de
    /// siempre sin tener que exponer un getter público por cada uno.</summary>
    public List<ShopRowData> GetGeneralShopRows()
    {
        return new List<ShopRowData>
        {
            new ShopRowData { label = "Vida", icon = ShopStatIconFactory.Heart, getCost = () => CurrentPlayerHpCost, getPurchases = () => PlayerProgress.PlayerHpPurchases, maxLevel = maxUpgradeLevel, buy = BuyPlayerMaxHp },
            new ShopRowData { label = "Vida de los Centros", icon = ShopStatIconFactory.CenterHeart, getCost = () => CurrentEnergyCenterHpCost, getPurchases = () => PlayerProgress.EnergyCenterHpPurchases, maxLevel = maxUpgradeLevel, buy = BuyEnergyCenterMaxHp },
            new ShopRowData { label = $"Flechas (+{arrowBatchSize})", icon = ShopStatIconFactory.Arrow, getCost = () => arrowBatchCost, getPurchases = () => 0, maxLevel = 0, buy = BuyArrows },
            new ShopRowData { label = "Capacidad de Flechas", icon = ShopStatIconFactory.Quiver, getCost = () => CurrentMaxAmmoCost, getPurchases = () => PlayerProgress.MaxAmmoPurchases, maxLevel = maxUpgradeLevel, buy = BuyMaxAmmo },
            new ShopRowData { label = "Velocidad de Movimiento", icon = ShopStatIconFactory.WingedBoot, getCost = () => CurrentMoveSpeedCost, getPurchases = () => PlayerProgress.MoveSpeedPurchases, maxLevel = maxUpgradeLevel, buy = BuyMoveSpeed },
            new ShopRowData { label = "Daño de Disparo", icon = ShopStatIconFactory.Broadhead, getCost = () => CurrentDamageCost, getPurchases = () => PlayerProgress.DamagePurchases, maxLevel = maxUpgradeLevel, buy = BuyDamage },
            new ShopRowData { label = "Velocidad de Carga", icon = ShopStatIconFactory.Hourglass, getCost = () => CurrentChargeSpeedCost, getPurchases = () => PlayerProgress.ChargeSpeedPurchases, maxLevel = maxUpgradeLevel, buy = BuyChargeSpeed },
            new ShopRowData { label = "Daño de Daga", icon = ShopStatIconFactory.Dagger, getCost = () => CurrentMeleeDamageCost, getPurchases = () => PlayerProgress.MeleeDamagePurchases, maxLevel = maxUpgradeLevel, buy = BuyMeleeDamage },
            new ShopRowData { label = "Alcance de Daga", icon = ShopStatIconFactory.DaggerReach, getCost = () => CurrentMeleeRangeCost, getPurchases = () => PlayerProgress.MeleeRangePurchases, maxLevel = maxUpgradeLevel, buy = BuyMeleeRange },
            new ShopRowData { label = "Velocidad de Daga", icon = ShopStatIconFactory.DaggerSpeed, getCost = () => CurrentMeleeSpeedCost, getPurchases = () => PlayerProgress.MeleeSpeedPurchases, maxLevel = maxUpgradeLevel, buy = BuyMeleeSpeed },
            new ShopRowData { label = "Suerte", icon = ShopStatIconFactory.Clover, getCost = () => CurrentLuckCost, getPurchases = () => PlayerProgress.LuckPurchases, maxLevel = maxUpgradeLevel, buy = BuyLuck },
            new ShopRowData { label = "Probabilidad Crítica", icon = ShopStatIconFactory.CritStar, getCost = () => CurrentCritChanceCost, getPurchases = () => PlayerProgress.CritChancePurchases, maxLevel = maxUpgradeLevel, buy = BuyCritChance },
            new ShopRowData { label = "Barricada", icon = ShopStatIconFactory.Barricade, getCost = () => barricadeCost, getPurchases = () => 0, maxLevel = 0, buy = BuyBarricade },
            new ShopRowData { label = "Trampa de Pinchos", icon = ShopStatIconFactory.SpikeTrap, getCost = () => spikeTrapCost, getPurchases = () => 0, maxLevel = 0, buy = BuySpikeTrap },
            new ShopRowData { label = "Trampa electrificante", icon = ShopStatIconFactory.ElectricTrap, getCost = () => electrifyingTrapCost, getPurchases = () => 0, maxLevel = 0, buy = BuyElectrifyingTrap },
            new ShopRowData { label = "Reja de Hierro", icon = ShopStatIconFactory.IronGrate, getCost = () => ironGrateCost, getPurchases = () => 0, maxLevel = 0, buy = BuyIronGrate },
            new ShopRowData { isVisible = () => !InsecticideField.IsPlacedForFloor(ProceduralLevelSeed.Seed), label = "Insecticida azul · 3×3", icon = ShopStatIconFactory.Insecticide, getCost = () => InsecticideField.PurchaseCost, getPurchases = () => 0, maxLevel = 0, buy = BuyInsecticideField },
            new ShopRowData { isVisible = () => PlayerProgress.RabbitRebuyAvailable, label = "Recuperar a la coneja", icon = RabbitSpriteFactory.Idle, getCost = () => RabbitRebuyCost, getPurchases = () => PlayerProgress.RabbitGuideUnlocked ? 1 : 0, maxLevel = 1, buy = BuyRabbitCompanion },

            // LAS DOS OPCIONES DEL CANON VAN JUNTAS Y EN ESTE ORDEN: primero la
            // cargada. La barata es la que le sirve a quien ya tiene un canon
            // puesto y solo quiere otro, o a quien anda corto y prefiere
            // cargarlo de a poco a 2 por meteorito; ofrecerla primero haria que
            // el jugador que recien conoce la trampa comprara un canon vacio sin
            // entender por que no dispara.
            new ShopRowData { label = $"Canon de Meteoritos (+{MeteorCannon.FullAmmo})", icon = CannonSpriteFactory.Cannon, getCost = () => MeteorCannon.FullCost, getPurchases = () => 0, maxLevel = 0, buy = BuyMeteorCannonLoaded },
            new ShopRowData { label = "Canon de Meteoritos (vacio)", icon = CannonSpriteFactory.Cannon, getCost = () => MeteorCannon.EmptyCost, getPurchases = () => 0, maxLevel = 0, buy = BuyMeteorCannonEmpty },
        };
    }

    /// <summary>Trampas y objetos colocables que también se muestran en la
    /// barra rápida del HUD. Comparten costes y callbacks con la tienda
    /// completa, incluidos los dos estados de compra del cañón.</summary>
    public List<ShopRowData> GetQuickTrapShopRows()
    {
        return new List<ShopRowData>
        {
            new ShopRowData { isVisible = () => !AlreadyPlacingSomething(), label = "Barricada", icon = ShopStatIconFactory.Barricade, getCost = () => barricadeCost, getPurchases = () => 0, maxLevel = 0, buy = BuyBarricade },
            new ShopRowData { isVisible = () => !AlreadyPlacingSomething(), label = "Trampa de Pinchos", icon = ShopStatIconFactory.SpikeTrap, getCost = () => spikeTrapCost, getPurchases = () => 0, maxLevel = 0, buy = BuySpikeTrap },
            new ShopRowData { isVisible = () => !AlreadyPlacingSomething(), label = "Trampa electrificante", icon = ShopStatIconFactory.ElectricTrap, getCost = () => electrifyingTrapCost, getPurchases = () => 0, maxLevel = 0, buy = BuyElectrifyingTrap },
            new ShopRowData { isVisible = () => !AlreadyPlacingSomething(), label = $"Cañón de Meteoritos (+{MeteorCannon.FullAmmo})", icon = CannonSpriteFactory.Cannon, getCost = () => MeteorCannon.FullCost, getPurchases = () => 0, maxLevel = 0, buy = BuyMeteorCannonLoaded },
            new ShopRowData { isVisible = () => !AlreadyPlacingSomething(), label = "Cañón de Meteoritos (vacío)", icon = CannonSpriteFactory.Cannon, getCost = () => MeteorCannon.EmptyCost, getPurchases = () => 0, maxLevel = 0, buy = BuyMeteorCannonEmpty },
            new ShopRowData { isVisible = () => !AlreadyPlacingSomething(), label = "Reja de Hierro", icon = ShopStatIconFactory.IronGrate, getCost = () => ironGrateCost, getPurchases = () => 0, maxLevel = 0, buy = BuyIronGrate },
            new ShopRowData { isVisible = () => !AlreadyPlacingSomething() && !InsecticideField.IsPlacedForFloor(ProceduralLevelSeed.Seed), label = "Insecticida azul · 3×3", icon = ShopStatIconFactory.Insecticide, getCost = () => InsecticideField.PurchaseCost, getPurchases = () => 0, maxLevel = 0, buy = BuyInsecticideField },
        };
    }

    /// <summary>Filas de las habilidades especiales para el panel grande
    /// rediseñado — mismo motivo que `GetGeneralShopRows` para vivir acá
    /// adentro.
    ///
    /// CADA FILA ESTÁ BLOQUEADA HASTA QUE LA HABILIDAD TE SALGA POR SUERTE
    /// (cofre, estantería o baúl de ronda máxima). En la tienda solo se compran
    /// MEJORAS, nunca el powerup: la energía sirve para profundizar lo que la
    /// suerte te dio, no para elegir de un catálogo. Antes se podían pagar las
    /// 5 mejoras de una habilidad que el jugador ni tenía — energía tirada que
    /// no se nota hasta mucho después.</summary>
    public List<ShopRowData> GetAbilityShopRows()
    {
        return new List<ShopRowData>
        {
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.Boomerang), label = "Boomerang Mágico", icon = AbilityHudArt.Get(SpecialAbilityType.Boomerang, ShopRowIconSize), getCost = () => CurrentBoomerangUpgradeCost, getPurchases = () => PlayerProgress.BoomerangUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyBoomerangUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.LluviaDeMeteoros), label = "Lluvia de Meteoros", icon = AbilityHudArt.Get(SpecialAbilityType.LluviaDeMeteoros, ShopRowIconSize), getCost = () => CurrentMeteorRainUpgradeCost, getPurchases = () => PlayerProgress.MeteorRainUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyMeteorRainUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.HachaVoladora), label = "Hacha Voladora", icon = AbilityHudArt.Get(SpecialAbilityType.HachaVoladora, ShopRowIconSize), getCost = () => CurrentFlyingAxesUpgradeCost, getPurchases = () => PlayerProgress.FlyingAxesUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyFlyingAxesUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.DagasArrojadizas), label = "Dagas Arrojadizas", icon = AbilityHudArt.Get(SpecialAbilityType.DagasArrojadizas, ShopRowIconSize), getCost = () => CurrentThrowingDaggersUpgradeCost, getPurchases = () => PlayerProgress.ThrowingDaggersUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyThrowingDaggersUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.MeteorosDirigidos), label = "Meteoros Dirigidos", icon = AbilityHudArt.Get(SpecialAbilityType.MeteorosDirigidos, ShopRowIconSize), getCost = () => CurrentDirectedMeteorsUpgradeCost, getPurchases = () => PlayerProgress.DirectedMeteorsUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyDirectedMeteorsUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.HuesoRebotante), label = "Hueso Rebotante", icon = AbilityHudArt.Get(SpecialAbilityType.HuesoRebotante, ShopRowIconSize), getCost = () => CurrentBoneThrowUpgradeCost, getPurchases = () => PlayerProgress.BoneThrowUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyBoneThrowUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.RafagaDeHuesos), label = "Ráfaga de Huesos", icon = AbilityHudArt.Get(SpecialAbilityType.RafagaDeHuesos, ShopRowIconSize), getCost = () => CurrentBoneBurstUpgradeCost, getPurchases = () => PlayerProgress.BoneBurstUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyBoneBurstUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.TormentaElectrica), label = "Tormenta Eléctrica", icon = AbilityHudArt.Get(SpecialAbilityType.TormentaElectrica, ShopRowIconSize), getCost = () => CurrentLightningStormUpgradeCost, getPurchases = () => PlayerProgress.LightningStormUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyLightningStormUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.OrbeOrbital), label = "Orbe Orbital", icon = AbilityHudArt.Get(SpecialAbilityType.OrbeOrbital, ShopRowIconSize), getCost = () => CurrentOrbitalOrbsUpgradeCost, getPurchases = () => PlayerProgress.OrbitalOrbsUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyOrbitalOrbsUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.Cobra), label = "Cobra", icon = AbilityHudArt.Get(SpecialAbilityType.Cobra, ShopRowIconSize), getCost = () => CurrentCobraUpgradeCost, getPurchases = () => PlayerProgress.CobraUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyCobraUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.Proyectada), label = "Proyectada", icon = AbilityHudArt.Get(SpecialAbilityType.Proyectada, ShopRowIconSize), isVisible = () => AbilityPickup.IsOwned(SpecialAbilityType.Proyectada), getCost = () => BeamUpgradeCost, getPurchases = () => BeamPurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyProjectedBeamUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.NinjaDelSol), label = "Ninja del Sol", icon = AbilityHudArt.Get(SpecialAbilityType.NinjaDelSol, ShopRowIconSize), getCost = () => CurrentSunNinjaUpgradeCost, getPurchases = () => PlayerProgress.SunNinjaUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuySunNinjaUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.Latigo), label = "Látigo", icon = AbilityHudArt.Get(SpecialAbilityType.Latigo, ShopRowIconSize), getCost = () => CurrentWhipUpgradeCost, getPurchases = () => PlayerProgress.WhipUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyWhipUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.Escudo), label = "Escudo", icon = AbilityHudArt.Get(SpecialAbilityType.Escudo, ShopRowIconSize), getCost = () => CurrentShieldUpgradeCost, getPurchases = () => PlayerProgress.ShieldUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyShieldUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.VampiroAcompanante), label = "Vampiro Acompañante", icon = AbilityHudArt.Get(SpecialAbilityType.VampiroAcompanante, ShopRowIconSize), getCost = () => CurrentVampireCompanionUpgradeCost, getPurchases = () => PlayerProgress.VampireCompanionUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyVampireCompanionUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.VentiscaHelada), label = "Ventisca Helada", icon = AbilityHudArt.Get(SpecialAbilityType.VentiscaHelada, ShopRowIconSize), getCost = () => CurrentIceBlizzardUpgradeCost, getPurchases = () => PlayerProgress.IceBlizzardUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyIceBlizzardUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.DagaAutomatica), label = "Daga Automática", icon = AbilityHudArt.Get(SpecialAbilityType.DagaAutomatica, ShopRowIconSize), getCost = () => CurrentAutoDaggerUpgradeCost, getPurchases = () => PlayerProgress.AutoDaggerUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyAutoDaggerUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.DisparoTriple), label = "Disparo Triple", icon = AbilityHudArt.Get(SpecialAbilityType.DisparoTriple, ShopRowIconSize), getCost = () => CurrentTripleShotUpgradeCost, getPurchases = () => PlayerProgress.TripleShotUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyTripleShotUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.CrossbowAutomatico), label = "Crossbow Automático", icon = AbilityHudArt.Get(SpecialAbilityType.CrossbowAutomatico, ShopRowIconSize), getCost = () => CurrentCrossbowUpgradeCost, getPurchases = () => PlayerProgress.CrossbowUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyCrossbowUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.AuraDeEspinas), label = "Aura de Espinas", icon = AbilityHudArt.Get(SpecialAbilityType.AuraDeEspinas, ShopRowIconSize), getCost = () => CurrentThornsAuraUpgradeCost, getPurchases = () => PlayerProgress.ThornsAuraUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyThornsAuraUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.TrampasAlMorir), label = "Trampas al Morir", icon = AbilityHudArt.Get(SpecialAbilityType.TrampasAlMorir, ShopRowIconSize), getCost = () => CurrentDeathTrapsUpgradeCost, getPurchases = () => PlayerProgress.DeathTrapsUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyDeathTrapsUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.GolpeCongelante), label = "Golpe Congelante", icon = AbilityHudArt.Get(SpecialAbilityType.GolpeCongelante, ShopRowIconSize), getCost = () => CurrentFreezeOnHitUpgradeCost, getPurchases = () => PlayerProgress.FreezeOnHitUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyFreezeOnHitUpgrade },
            new ShopRowData { isLocked = () => !AbilityPickup.IsOwned(SpecialAbilityType.Sombra), label = "Sombra", icon = AbilityHudArt.Get(SpecialAbilityType.Sombra, ShopRowIconSize), getCost = () => CurrentShadowCloneUpgradeCost, getPurchases = () => PlayerProgress.ShadowCloneUpgradePurchases, maxLevel = abilityMaxUpgradeLevel, buy = BuyShadowCloneUpgrade },
        };
    }

    private void ReapplyStoredProgress()
    {
        if (playerHealth != null && PlayerProgress.PlayerMaxHpBonus > 0)
        {
            playerHealth.IncreaseMaxHealth(PlayerProgress.PlayerMaxHpBonus);
        }

        if (PlayerProgress.EnergyCenterMaxHpBonus > 0)
        {
            foreach (GameObject center in GameObject.FindGameObjectsWithTag(energyCenterTag))
            {
                Health health = center.GetComponent<Health>();
                if (health != null) health.IncreaseMaxHealth(PlayerProgress.EnergyCenterMaxHpBonus);
            }
        }

        if (playerController != null && PlayerProgress.MoveSpeedBonus > 0f)
        {
            playerController.IncreaseMoveSpeed(PlayerProgress.MoveSpeedBonus);
        }

        if (playerAttack != null)
        {
            if (PlayerProgress.DamageBonus > 0f) playerAttack.IncreaseDamage(PlayerProgress.DamageBonus);
            if (PlayerProgress.ChargeSpeedBonus > 0f) playerAttack.IncreaseChargeSpeed(PlayerProgress.ChargeSpeedBonus);
        }

        if (playerMelee != null)
        {
            if (PlayerProgress.MeleeDamageBonus > 0) playerMelee.IncreaseDamage(PlayerProgress.MeleeDamageBonus);
            if (PlayerProgress.MeleeRangeBonus > 0f) playerMelee.IncreaseRange(PlayerProgress.MeleeRangeBonus);
            if (PlayerProgress.MeleeSpeedBonus > 0f) playerMelee.IncreaseAttackSpeed(PlayerProgress.MeleeSpeedBonus);
        }
    }

    private void Update()
    {
        if (statusTimer > 0f)
        {
            // Unscaled: este timer tiene que seguir corriendo con fluidez
            // mientras el menú/tienda está abierto, aunque esté en pausa
            // real (Time.timeScale = 0, ver Open/OpenShop más abajo).
            statusTimer -= Time.unscaledDeltaTime;
            if (statusTimer <= 0f) SetStatus("");
        }

        if (!ProjectReviewsMenu.BlocksEscape && !ProjectCreditsMenu.AnyOpen && !SaveSlotPanel.IsNamingRun
            && Input.GetKeyDown(KeyCode.Escape) && AnyPanelOpen)
        {
            Continue();
        }

        // El botón de comprar ronda depende de la energía ACTUAL, y la energía
        // cambia con cualquier otra compra del mismo menú. Refrescarlo solo al
        // abrir dejaba el botón mintiendo hasta que algo más lo actualizara.
        if (menuPanel != null && menuPanel.activeSelf) UpdateRetryButtons();
    }

    /// <summary>Si el menu (que es tambien el resumen y el Game Over) o la
    /// tienda de habilidades estan a la vista. Lo usan la tecla ESC de este
    /// mismo script y el cierre unificado (`EscapeCloser`).</summary>
    // Solo la apertura contextual conserva el atajo de cierre con E.
    internal EnergyCenterShop InteractionSource { get; private set; }

    internal void OpenAtCenter(EnergyCenterShop source)
    {
        if (AnyPanelOpen || source == null) return;
        OpenShop();
        if (shopPanel != null && shopPanel.activeSelf) InteractionSource = source;
    }

    public bool AnyPanelOpen => (shopPanel != null && shopPanel.activeSelf)
        || (menuPanel != null && menuPanel.activeSelf);

    /// <summary>Abre el MENÚ (Continuar/Empezar de Nuevo/Salir + las
    /// estadísticas de Game Over) — separado de la tienda de compras a
    /// propósito, para que la tienda pueda ser un panel grande aparte en
    /// vez de competir por espacio acá. Para abrir la tienda, ver
    /// `OpenShop()` (pensado para un botón nuevo "Tienda de Habilidades"
    /// dentro de este menú).</summary>
    public void Open()
    {
        // `BlocksMenu` y no `BlocksGameplay`: durante el paseo de cámara del
        // principio el jugador no maneja al mago, pero SI puede pausar. Ver
        // `LevelIntroSequence.BlocksMenu`.
        if (LevelIntroSequence.BlocksMenu || FullScreenPanels.TrapOpen) return;
        Open(pauseNow: true);
    }

    // ====================== LA FRANJA DE ARRIBA ES DEL PULSO ======================
    //
    // Pedido: "hay que reajustar todo el hud para dejar el espacio de arriba
    // exclusivamente para la animacion de pulso del centro de energia (...) 1-
    // Menu resumen de partida y game over".
    //
    // SE ESCALA Y NO SE BAJA, y la diferencia importa: medido en la escena, el
    // contenido del menu va desde el titulo de AJUSTES (arriba de todo) hasta
    // la fila de SALIR, que en 16:9 queda a dos puntos y medio del borde de
    // abajo. Correrlo los ochenta de la franja hacia abajo le sacaria el ultimo
    // boton de la pantalla: achicarlo lo justo para que entre DEBAJO es
    // "reajustarlo", bajarlo es "esconderlo un poco".
    //
    // Y SE AJUSTA `menuPanel`, NUNCA `gameOverPanel`: el resumen de game over
    // cuelga de `menuPanel`, asi que ajustar a los dos seria una escala adentro
    // de otra, cada una midiendo lo que la otra acababa de mover. Ajustando al
    // padre, el resumen viaja con el — y como la medicion solo cuenta a los
    // hijos ACTIVOS, pausa y game over se miden cada uno con su propio alto.
    //
    // Y no hace nada cuando no hay franja: sin pulso —o con un espejo roto,
    // que lo apaga— el margen es cero y el menu se ve exactamente como antes.
    private void FitBelowPulse()
    {
        if (menuPanel == null) return;

        RectTransform rect = menuPanel.transform as RectTransform;
        if (rect == null) return;

        TopAlertMargin.Attach(rect);

        TopAlertMargin margin = menuPanel.GetComponent<TopAlertMargin>();
        if (margin != null) margin.FitModalToCanvas();
    }

    private void Open(bool pauseNow)
    {
        if (pauseNow) GameplayTimeScale.RequestPause(this);

        MenuScreenLayout.RestoreShop(shopPanel);
        MenuScreenLayout.PrepareToOpen(menuPanel);
        if (menuPanel != null) menuPanel.SetActive(true);

        FitBelowPulse();
        InteractionSource = null;
        if (shopPanel != null) shopPanel.SetActive(false);
        if (abilitiesHud != null) abilitiesHud.SetActive(false);
        SetStatus("");
        UpdateRetryButtons();

        // El panel de estadísticas ahora se ve siempre que abrís el menú,
        // no solo al morir — muestra los números "en vivo" si seguís jugando,
        // o la foto congelada del momento de tu muerte si llegaste por ahí.
        if (gameOverPanel != null) gameOverPanel.SetActive(true);

        // El resumen acaba de encenderse: el cuadro mide mas que en pausa y
        // hay que volver a medirlo. Ajusta al padre, que es quien se mueve.
        FitBelowPulse();

        if (gameOverStats != null)
        {
            if (isRetryPending) gameOverStats.RefreshDeathSnapshot();
            else gameOverStats.RefreshLive(roundManager != null ? roundManager.CurrentRound : 0);
        }

        // El menú queda como la única capa de interfaz visible. Se conservan
        // el propio menú y, si es un panel hermano, sus estadísticas; el HUD
        // se restaura al cerrar mediante `CloseAll`.
        if (pauseNow) AbilityUnlockBanner.DismissForPause();
        OverlaySpeechBubble.DismissForShop();
        RisingPhrase.DismissForShop();
        if (menuPanel != null)
        {
            GameplayHudHider.HideForMenu(menuPanel, this, gameOverPanel);
            MenuPanelUI layout = GetComponent<MenuPanelUI>();
            if (layout != null) layout.RefreshForOpen();
        }
    }

    /// <summary>Cuanto sigue andando el mundo con el menu de Game Over ya
    /// puesto.
    ///
    /// Es la ventana que necesita el estallido de monedas para terminar: con
    /// los numeros nuevos, la moneda mas rapida tarda 1.2 segundos en frenar
    /// (ver `DeathEnergyBurst.Friction`). 2.5 le deja margen y todavia se
    /// siente como "un momento" y no como una espera.</summary>
    private const float GameOverPauseDelay = 2.5f;

    private Coroutine pendingGameOverPause;

    /// <summary>Game Over: el menu sale YA, pero el mundo sigue andando unos
    /// segundos.
    ///
    /// ====================== POR QUE NO SE PAUSA EN EL ACTO ======================
    ///
    /// Porque pausar es congelar `Time.timeScale`, y eso congela TODO: las
    /// monedas que el jugador acaba de escupir se quedan clavadas en el aire a
    /// media parabola, y lo ultimo que se ve de la partida es un fotograma
    /// roto. El encargo pide ver el estallido terminar, con los enemigos y el
    /// resto del mundo todavia andando detras del menu.
    ///
    /// NO SE PUEDE RECOGER NADA MIENTRAS TANTO, y eso no hizo falta agregarlo:
    /// `PlayerDeathHandler` toma la pausa del loot al morir y no la suelta
    /// hasta que el jugador confirma el reintento (ver `PauseLootForDeath`), o
    /// sea que cubre esta ventana entera. Y la energia ya se descuenta una sola
    /// vez en `DeathEnergyBurst.Spill`, con su propia guarda.</summary>
    public void OpenForRetry()
    {
        if (FullScreenPanels.TrapOpen)
        {
            TrapPanelUI.Hide();
            ElectrifyingTrapPanelUI.CloseForPlayerDeath();
            InsecticidePanelUI.CloseForPlayerDeath();
        }
        isRetryPending = true;

        Open(pauseNow: false);

        if (pendingGameOverPause != null) StopCoroutine(pendingGameOverPause);
        pendingGameOverPause = StartCoroutine(PauseAfterBurst());
    }

    /// <summary>Consejo persistente dentro del menú de Game Over. Es un
    /// mensaje contextual de reinicio; el resto de alertas siguen ocultas.</summary>
    public void ShowMirrorFractureRestartAdvice()
    {
        if (!isRetryPending || menuPanel == null || !menuPanel.activeSelf) return;

        AbilityUnlockBanner.AlertForGameOver("LA REALIDAD SE FRACTURÓ",
            "Con tantos espejos rotos, empezar de nuevo puede ser más fácil que repararlos.");
    }

    private System.Collections.IEnumerator PauseAfterBurst()
    {
        // EN TIEMPO REAL Y NO EN TIEMPO DE JUEGO. Durante la espera el mundo
        // corre a escala 1, asi que hoy da lo mismo — pero si algo mas llegara
        // a pausar en el medio (un dialogo, la ventana de error),
        // `WaitForSeconds` se quedaria esperando para siempre y el juego no se
        // pausaria nunca.
        yield return new WaitForSecondsRealtime(GameOverPauseDelay);

        pendingGameOverPause = null;

        // Y SOLO SE PAUSA SI EL MENU SIGUE SIENDO EL DE LA MUERTE.
        //
        // En esos 2.5 segundos el jugador puede apretar "Continuar", "Empezar
        // de Nuevo" o cerrar el menu — todo eso funciona, porque la interfaz
        // anda con el juego corriendo. Sin esta comprobacion, la corrutina
        // llegaria tarde y congelaria un juego que ya habia vuelto a empezar,
        // sin ningun menu a la vista y sin forma de destrabarlo.
        if (!isRetryPending) yield break;
        if (menuPanel == null || !menuPanel.activeSelf) yield break;

        GameplayTimeScale.RequestPause(this);
    }

    /// <summary>Botón nuevo "Tienda de Habilidades" (adentro del menú) —
    /// muestra el panel de compras y oculta el menú mientras tanto.</summary>
    public void OpenShop()
    {
        // Lo mismo que `Open`: el botón de la Tienda tampoco puede tragarse el
        // clic en silencio mientras la cámara pasea.
        if (LevelIntroSequence.BlocksMenu || FullScreenPanels.TrapOpen) return;

        AbilityUnlockBanner.DismissForShop();
        OverlaySpeechBubble.DismissForShop();
        RisingPhrase.DismissForShop();

        GameplayTimeScale.RequestPause(this);

        GameplayHudHider.Show(this);
        InteractionSource = null;
        MenuScreenLayout.PrepareShop(shopPanel);
        if (shopPanel != null) shopPanel.SetActive(true);

        RefreshRoundBadge();
        if (menuPanel != null) menuPanel.SetActive(false);
        MenuScreenLayout.RestoreAfterClose(menuPanel);
        if (abilitiesHud != null) abilitiesHud.SetActive(false);
        SetStatus("");
        UpdateAllCostTexts();
    }

    /// <summary>Botón "Volver" adentro de la tienda, para regresar al menú
    /// sin cerrar todo (por ejemplo, para tocar Continuar o Empezar de
    /// Nuevo después de comprar).</summary>
    public void BackToMenu()
    {
        Open();
    }

    private void UpdateRetryButtons()
    {
        bool showRoundPurchase = HasRiftProgressForRoundPurchase();
        if (buyRespawnButton != null && buyRespawnButton.gameObject.activeSelf != showRoundPurchase)
        {
            // El botón completo contiene su superficie de clic y cualquier
            // indicador/tooltip hijo, así que ocultarlo evita que quede una
            // interacción residual cuando ya no hay Grietas por resolver.
            buyRespawnButton.gameObject.SetActive(showRoundPurchase);
        }

        int checkpoint = PlayerProgress.PurchasedCheckpointRound;

        if (continueButtonText != null)
        {
            continueButtonText.text = isRetryPending ? $"RESPAWNEAR RONDA {checkpoint}" : normalContinueLabel;
        }

        int nextBuyableRound = checkpoint + 1;

        // DOS CONDICIONES DISTINTAS, y antes solo se miraba la primera:
        //
        // - `roundAvailable`: esa ronda ya la superaste alguna vez, así que
        //   existe como destino. Esto es lo que abre o cierra el CANDADO.
        // - `affordable`: además hay suficientes monedas tiradas en el piso.
        //   Eso es lo que habilita el BOTÓN.
        //
        // Mezclarlas en una sola, o peor, ignorar la segunda —que es lo que
        // pasaba— dejaba el botón encendido, sin candado y con el borde
        // brillante de "comprable" aunque no alcanzaran las monedas del piso.
        // Al hacer clic no pasaba nada, que es la peor forma de decir que no:
        // el juego ya te había dicho que sí.
        bool roundAvailable = isRetryPending && nextBuyableRound <= PlayerProgress.FurthestClearedRound;
        bool affordable = CoinPickup.GroundLootValue >= CurrentRespawnSkipCost;

        if (buyRespawnLabelText != null)
        {
            buyRespawnLabelText.text = $"COMPRAR RONDA {nextBuyableRound}";
        }

        if (buyRespawnButton != null) buyRespawnButton.interactable = showRoundPurchase && roundAvailable && affordable;

        // El aviso de la tienda mira lo mismo pero sin pedir que estes muerto.
        // Se refresca aca ademas de al abrir porque comprar una ronda cambia
        // cual es la siguiente.
        RefreshRoundBadge();
        if (buyRespawnLockIcon != null) buyRespawnLockIcon.SetActive(!roundAvailable);

        // El precio se muestra SIEMPRE, bloqueado o no — antes se vaciaba
        // cuando no se podía comprar, pero el usuario lo quiere visible todo
        // el tiempo (para saber de antemano cuánto cuesta). El candado y el
        // brillo del borde (ver MenuPanelUI.StyleBuyRespawnButton, que lee
        // `buyRespawnButton.interactable` todos los frames) ya dejan claro
        // si por ahora se puede comprar o no.
        UpdateCostText(buyRespawnCostText, CurrentRespawnSkipCost);
    }

    // ====================== EL AVISO DE LA RONDA QUE YA ALCANZA ======================
    //
    // Pedido: "agregar en tienda de habilidades cuando player pueda 'comprar'
    // la nueva ronda maxima superada y que le alcance (...) esto porque con
    // respawn automatico player podria pasar desapercibido cuando le alcanza
    // comprar la ronda respawn".
    //
    // Y tiene razon, y el motivo es preciso: la compra SOLO se puede hacer
    // desde el menu de muerte (`roundAvailable` exige `isRetryPending`), y con
    // Renacer Automatico el jugador no ve ese menu nunca. Puede pasarse la
    // partida entera con monedas de sobra en el piso sin enterarse de que
    // tenia un punto de retorno comprado a mano.
    //
    // La tienda SI la abre. Asi que el aviso va aca, donde el jugador mira: no
    // es un boton —comprar sigue siendo cosa del menu de muerte— es un
    // recordatorio de que la proxima vez que muera le alcanza.

    private GameObject roundBadge;
    private Text roundBadgeText;

    /// <summary>Si ahora mismo hay una ronda nueva al alcance de la mano.
    ///
    /// NO PREGUNTA SI ESTAS MUERTO, a diferencia de `UpdateRetryButtons`: esto
    /// no habilita la compra, la anuncia. "Si murieras ahora, te alcanza para
    /// la ronda que sigue" es justamente lo que el jugador con Renacer
    /// Automatico no llega a ver.</summary>
    internal bool HasRoundBadge => roundBadge != null && roundBadge.activeSelf;

    private bool RoundWithinReach
    {
        get
        {
            int next = PlayerProgress.PurchasedCheckpointRound + 1;

            return next <= PlayerProgress.FurthestClearedRound
                && CoinPickup.GroundLootValue >= CurrentRespawnSkipCost;
        }
    }

    private void RefreshRoundBadge()
    {
        if (shopPanel == null) return;

        bool show = RoundWithinReach;

        if (roundBadge == null)
        {
            if (!show) return;
            BuildRoundBadge();
        }

        if (roundBadge == null) return;

        if (roundBadge.activeSelf != show) roundBadge.SetActive(show);

        if (show && roundBadgeText != null)
        {
            roundBadgeText.text = "RONDA " + (PlayerProgress.PurchasedCheckpointRound + 1)
                + " AL ALCANCE";
        }
    }

    private void BuildRoundBadge()
    {
        roundBadge = new GameObject("AvisoDeRonda", typeof(RectTransform));
        roundBadge.transform.SetParent(shopPanel.transform, false);

        RectTransform rect = (RectTransform)roundBadge.transform;

        // Arriba del todo y centrado: es lo primero que se mira al abrir la
        // tienda, y no le roba el sitio a ninguna fila de compra.
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -6f);
        rect.sizeDelta = new Vector2(240f, 30f);

        Image plate = roundBadge.AddComponent<Image>();
        MedievalMenuArt.Style(plate, MedievalMenuArt.ShopBanner, Color.white);
        plate.pixelsPerUnitMultiplier = 3f;
        plate.raycastTarget = false;

        GameObject iconObj = new GameObject("Banderin", typeof(RectTransform));
        iconObj.transform.SetParent(roundBadge.transform, false);

        RectTransform iconRect = (RectTransform)iconObj.transform;
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(7f, 0f);
        iconRect.sizeDelta = new Vector2(20f, 20f);

        Image icon = iconObj.AddComponent<Image>();
        icon.sprite = QuickShopIconFactory.Pennant(24, MedievalMenuArt.Gold);
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        GameObject textObj = new GameObject("Texto", typeof(RectTransform));
        textObj.transform.SetParent(roundBadge.transform, false);

        RectTransform textRect = (RectTransform)textObj.transform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(32f, 3f);
        textRect.offsetMax = new Vector2(-8f, -3f);

        roundBadgeText = textObj.AddComponent<Text>();
        roundBadgeText.font = UiFont.Pixel;
        roundBadgeText.fontSize = 13;
        roundBadgeText.fontStyle = FontStyle.Bold;
        roundBadgeText.alignment = TextAnchor.MiddleLeft;
        roundBadgeText.color = MedievalMenuArt.Gold;
        roundBadgeText.raycastTarget = false;
    }

    public void BuyRespawnSkip()
    {
        if (!HasRiftProgressForRoundPurchase())
        {
            UpdateRetryButtons();
            return;
        }

        if (!isRetryPending)
        {
            SetStatus("Solo puedes comprar una ronda después de morir");
            UpdateRetryButtons();
            return;
        }

        int nextRound = PlayerProgress.PurchasedCheckpointRound + 1;
        if (nextRound > PlayerProgress.FurthestClearedRound)
        {
            SetStatus("Aún no has superado esa ronda");
            UpdateRetryButtons();
            return;
        }

        int cost = CurrentRespawnSkipCost;
        if (!CoinPickup.TrySpendFromGround(cost))
        {
            int missing = Mathf.Max(0, cost - CoinPickup.GroundLootValue);
            SetStatus("Faltan " + missing + " monedas en el suelo");
            if (cameraFollow != null) cameraFollow.Shake(notEnoughShakeMagnitude);
            UpdateRetryButtons();
            return;
        }

        PlayerProgress.PurchasedCheckpointRound = nextRound;
        PlayerProgress.RespawnSkipPurchases++;

        if (gameOverStats != null) gameOverStats.RefreshDeathSnapshot();
        UpdateRetryButtons();
    }

    private bool HasRiftProgressForRoundPurchase()
    {
        if (levelExitDoor == null) levelExitDoor = FindObjectOfType<LevelExitDoor>();
        // Escenas sin puerta o pisos cuya lista aún no fue armada conservan
        // el comportamiento existente; se oculta solo con estado confirmado.
        return levelExitDoor == null || !levelExitDoor.RiftConfigurationReady || levelExitDoor.HasRiftProgress;
    }

    private void CloseAll()
    {
        // También corre en Start() (al cargar la escena) — por eso el reset
        // de timeScale acá cubre de regalo el caso de "Empezar de Nuevo"
        // con el menú pausado (StartOver recarga la escena, y acá se
        // despausa sola apenas arranca), sin necesitar un reset aparte ahí.
        GameplayTimeScale.Release(this);

        InteractionSource = null;
        if (shopPanel != null) shopPanel.SetActive(false);
        MenuScreenLayout.RestoreShop(shopPanel);
        if (menuPanel != null) menuPanel.SetActive(false);
        MenuScreenLayout.RestoreAfterClose(menuPanel);
        if (abilitiesHud != null) abilitiesHud.SetActive(true);
        GameplayHudHider.Show(this);
        AbilityUnlockBanner.ResumeAfterPause();
    }

    public void BuyPlayerMaxHp()
    {
        if (playerHealth == null || !TryLevelUp(PlayerProgress.PlayerHpPurchases) || !TrySpendOnUpgrade(CurrentPlayerHpCost)) return;

        playerHealth.IncreaseMaxHealth(playerHpIncrease);
        PlayerProgress.PlayerMaxHpBonus += playerHpIncrease;
        PlayerProgress.PlayerHpPurchases++;
        UpdateCostText(playerHpCostText, CurrentPlayerHpCost, PlayerProgress.PlayerHpPurchases);
        UpdateLevelText(playerHpLevelText, playerHpPipBar, PlayerProgress.PlayerHpPurchases);
    }

    public void BuyEnergyCenterMaxHp()
    {
        if (!TryLevelUp(PlayerProgress.EnergyCenterHpPurchases) || !TrySpendOnUpgrade(CurrentEnergyCenterHpCost)) return;

        GameObject[] centers = GameObject.FindGameObjectsWithTag(energyCenterTag);
        foreach (GameObject center in centers)
        {
            Health health = center.GetComponent<Health>();
            if (health != null) health.IncreaseMaxHealth(energyCenterHpIncrease);
        }

        PlayerProgress.EnergyCenterMaxHpBonus += energyCenterHpIncrease;
        PlayerProgress.EnergyCenterHpPurchases++;
        UpdateCostText(energyCenterHpCostText, CurrentEnergyCenterHpCost, PlayerProgress.EnergyCenterHpPurchases);
        UpdateLevelText(energyCenterHpLevelText, energyCenterHpPipBar, PlayerProgress.EnergyCenterHpPurchases);
    }

    private void BuyRabbitCompanion()
    {
        GameObject playerObject = GameObject.FindWithTag("Player");
        if (!PlayerProgress.RabbitRebuyAvailable || playerObject == null
            || !TrySpendWithFeedback(RabbitRebuyCost)) return;

        PlayerProgress.RabbitRebuyAvailable = false;
        PlayerProgress.RabbitGuideUnlocked = true;
        EasterRabbit.SpawnForFloor();
        OverlaySpeechBubble.Show(playerObject.transform,
            "Volvió contigo. No sabes cuánto la extrañé.", OverlaySpeechBubble.Gold);
        SaveSlots.AutoSave();
    }

    public void BuyArrows()
    {
        if (playerAttack == null || !TrySpendWithFeedback(arrowBatchCost)) return;

        playerAttack.AddAmmo(arrowBatchSize);
    }

    /// <summary>No aplica un efecto directo como el resto de las compras —
    /// abre el modo colocación (`BarricadePlacer`), con `Barricade Health
    /// Multiplier` (3x por defecto) veces la vida máxima ACTUAL del jugador
    /// — no una copia 1:1. Si el jugador cancela la colocación en vez de
    /// confirmarla, `BarricadePlacer` devuelve `Barricade Cost` solo — no se
    /// cobra por algo que nunca se llegó a plantar.</summary>
    public void BuyBarricade()
    {
        if (barricadePlacer == null || playerHealth == null || AlreadyPlacingSomething()) return;
        if (!TrySpendWithFeedback(barricadeCost)) return;

        int barricadeHealth = Mathf.Max(1, Mathf.RoundToInt(playerHealth.MaxHealth * barricadeHealthMultiplier));
        barricadePlacer.BeginPlacement(barricadeHealth, barricadeCost);

        // Se cierra sola — el jugador necesita ver el mapa/mover el mouse
        // libremente para acomodar la Barricada, no tiene sentido dejar la
        // Tienda tapando la pantalla mientras tanto.
        CloseAll();
    }

    /// <summary>No aplica un efecto directo como el resto de las compras —
    /// abre el modo colocación (`SpikeTrapPlacer`), igual que la Barricada.
    /// Se puede plantar en cualquier celda caminable del mapa (no necesita
    /// anclarse a nada, a diferencia de la Barricada) y dura 5 rondas nuevas
    /// desde que se coloca. Si el jugador cancela la colocación en vez de
    /// confirmarla, se devuelve `Spike Trap Cost` — no se cobra por algo que
    /// nunca se llegó a plantar.</summary>
    public void BuySpikeTrap()
    {
        if (spikeTrapPlacer == null || AlreadyPlacingSomething()) return;
        if (!TrySpendWithFeedback(spikeTrapCost)) return;

        spikeTrapPlacer.BeginPlacement(spikeTrapCost);
        CloseAll();
    }

    /// <summary>Compra el generador electrificante e inicia su vista previa.
    /// El coste se devuelve si el jugador cancela la colocación.</summary>
    public void BuyElectrifyingTrap()
    {
        ElectrifyingTrapPlacer placer = ElectrifyingTrapPlacer.Ensure();
        if (placer == null || AlreadyPlacingSomething()) return;
        if (!TrySpendWithFeedback(electrifyingTrapCost)) return;

        placer.BeginPlacement(electrifyingTrapCost);
        CloseAll();
    }

    /// <summary>Compra el generador de insecticida por 30 monedas e inicia la
    /// vista previa. Las ampliaciones posteriores cuestan 10 monedas en el
    /// panel contextual y aumentan el área y la batería.</summary>
    public void BuyInsecticideField()
    {
        if (AlreadyPlacingSomething() || PlayerProgress.InsecticidePlaced) return;
        InsecticidePlacer placer = InsecticidePlacer.Ensure();
        if (placer == null || !TrySpendWithFeedback(InsecticideField.PurchaseCost)) return;
        placer.BeginPlacement(InsecticideField.PurchaseCost);
        CloseAll();
    }

    /// <summary>Abre el modo colocación de la Reja de Hierro (`GratePlacer`),
    /// igual que la Barricada y los Pinchos. Si el jugador cancela en vez de
    /// confirmar, se devuelve `Iron Grate Cost` — no se cobra por algo que nunca
    /// se llegó a instalar.
    ///
    /// Es la compra más cara de las tres y tiene que serlo: las otras dos se
    /// gastan —la barricada se rompe, los pinchos se disparan y vencen— y esta
    /// NO. Queda instalada, y volver a levantarla después de que se la tiren
    /// cuesta una fracción desde su propia palanca. Lo que se paga acá es la
    /// instalación, una sola vez.</summary>
    public void BuyIronGrate()
    {
        GratePlacer placer = ResolveGratePlacer();
        if (placer == null || placer.IsPlacing || AlreadyPlacingSomething()) return;

        if (!TrySpendWithFeedback(ironGrateCost)) return;

        placer.BeginPlacement(ironGrateCost);

        // Igual que las otras dos: el jugador necesita ver el mapa y caminar
        // para acomodar el tramo, no tiene sentido dejar la Tienda tapando la
        // pantalla mientras elige dónde.
        CloseAll();
    }

    /// <summary>True si ya hay ALGO esperando que el jugador lo coloque.
    ///
    /// LAS CUATRO COMPRAS DE COLOCACION SE MIRAN ENTRE SI, no cada una a si
    /// misma. Antes cada una preguntaba solo por su propio colocador, asi que
    /// nada impedia comprar una Barricada con un Canon a medio poner: quedaban
    /// dos fantasmas pegados al jugador, los dos siguiendo la celda de enfrente,
    /// y como los cuatro se confirman con el mismo clic izquierdo, ese clic
    /// colocaba los dos de una. La Reja ya se preguntaba por la suya, pero
    /// tampoco por las otras tres.
    ///
    /// No lo cubrio ninguna prueba porque hace falta abrir la Tienda MIENTRAS se
    /// esta colocando algo, que es raro pero se puede.</summary>
    private static bool AlreadyPlacingSomething()
    {
        return BarricadePlacer.IsPlacing || SpikeTrapPlacer.IsPlacing
            || TrapPlacer.IsPlacing || ElectrifyingTrapPlacer.IsPlacing
            || InsecticidePlacer.IsPlacing;
    }

    /// <summary>Canon de Meteoritos cargado: cuesta mas y viene con sus 20
    /// meteoritos puestos.
    ///
    /// LAS DOS OPCIONES NO SON LA MISMA COMPRA CON DESCUENTO. Son 50 de
    /// diferencia por 20 meteoritos, y recargarlos a mano sale 40 (2 cada uno):
    /// la opcion cargada cuesta 10 de energia MAS que comprar el canon vacio y
    /// llenarlo. Eso es deliberado — lo que se paga de mas es no tener que
    /// caminar hasta el canon y no tener que acordarse. Y al reves: quien tiene
    /// paciencia ahorra, que es lo que se espera de un juego donde la energia es
    /// la unica moneda.
    /// </summary>
    public void BuyMeteorCannonLoaded()
    {
        BuyMeteorCannon(MeteorCannon.FullCost, MeteorCannon.FullAmmo);
    }

    /// <summary>Canon de Meteoritos vacio: la mitad del precio, sin un solo
    /// meteorito. Avisa con el signo de admiracion desde el momento en que se
    /// coloca (ver `DeployableTrap`), asi que nadie puede creer que esta
    /// disparando.</summary>
    public void BuyMeteorCannonEmpty()
    {
        BuyMeteorCannon(MeteorCannon.EmptyCost, 0);
    }

    /// <summary>El camino comun de las dos compras. Mismo orden que las otras
    /// tres trampas: se cobra, se crea, se abre la colocacion y se cierra la
    /// Tienda — cancelar devuelve lo cobrado (lo hace `TrapPlacer`).
    ///
    /// SE RESUELVE EL COLOCADOR ANTES DE COBRAR. Si no hay Jugador en la escena
    /// no hay donde montarlo, y cobrar primero le sacaria 100 de energia al
    /// jugador para no colocar nada — es exactamente el accidente que
    /// `SpikeTrapPlacer` documenta en su propio `BeginPlacement`, donde el
    /// prefab sin asignar se comia el costo en silencio.</summary>
    private void BuyMeteorCannon(int cost, int ammo)
    {
        TrapPlacer placer = TrapPlacer.Ensure();
        if (placer == null || AlreadyPlacingSomething()) return;

        if (!TrySpendWithFeedback(cost)) return;

        MeteorCannon cannon = MeteorCannon.Create(placer.transform.position);
        cannon.LoadAmmo(ammo);

        placer.BeginPlacement(cannon, cost);

        CloseAll();
    }

    /// <summary>Encuentra —o agrega— el `GratePlacer` del jugador.
    ///
    /// No es un campo de la escena como los otros dos colocadores a propósito:
    /// así la Reja funciona sin que haya que abrir el editor y acomodar
    /// referencias a mano. Vive en el mismo objeto que el jugador porque todo lo
    /// que hace —mirar hacia dónde apunta, tender el tramo enfrente— se mide
    /// desde ahí.</summary>
    private GratePlacer ResolveGratePlacer()
    {
        if (gratePlacer != null) return gratePlacer;

        GameObject player = playerAttack != null ? playerAttack.gameObject
            : (playerHealth != null ? playerHealth.gameObject : GameObject.FindWithTag("Player"));

        if (player == null) return null;

        gratePlacer = player.GetComponent<GratePlacer>();
        if (gratePlacer == null) gratePlacer = player.AddComponent<GratePlacer>();

        return gratePlacer;
    }

    private GratePlacer gratePlacer;

    public void BuyMaxAmmo()
    {
        if (playerAttack == null || !TryLevelUp(PlayerProgress.MaxAmmoPurchases) || !TrySpendOnUpgrade(CurrentMaxAmmoCost)) return;

        playerAttack.IncreaseMaxAmmo(maxAmmoIncrease);
        PlayerProgress.MaxAmmoBonus += maxAmmoIncrease;
        PlayerProgress.MaxAmmoPurchases++;
        UpdateCostText(maxAmmoCostText, CurrentMaxAmmoCost, PlayerProgress.MaxAmmoPurchases);
        UpdateLevelText(maxAmmoLevelText, maxAmmoPipBar, PlayerProgress.MaxAmmoPurchases);
    }

    public void BuyMoveSpeed()
    {
        if (playerController == null || !TryLevelUp(PlayerProgress.MoveSpeedPurchases) || !TrySpendOnUpgrade(CurrentMoveSpeedCost)) return;

        playerController.IncreaseMoveSpeed(moveSpeedIncrease);
        PlayerProgress.MoveSpeedBonus += moveSpeedIncrease;
        PlayerProgress.MoveSpeedPurchases++;
        UpdateCostText(moveSpeedCostText, CurrentMoveSpeedCost, PlayerProgress.MoveSpeedPurchases);
        UpdateLevelText(moveSpeedLevelText, moveSpeedPipBar, PlayerProgress.MoveSpeedPurchases);
    }

    public void BuyDamage()
    {
        if (playerAttack == null || !TryLevelUp(PlayerProgress.DamagePurchases) || !TrySpendOnUpgrade(CurrentDamageCost)) return;

        playerAttack.IncreaseDamage(damageIncrease);
        PlayerProgress.DamageBonus += damageIncrease;
        PlayerProgress.DamagePurchases++;
        UpdateCostText(damageCostText, CurrentDamageCost, PlayerProgress.DamagePurchases);
        UpdateLevelText(damageLevelText, damagePipBar, PlayerProgress.DamagePurchases);
    }

    public void BuyChargeSpeed()
    {
        if (playerAttack == null || !TryLevelUp(PlayerProgress.ChargeSpeedPurchases) || !TrySpendOnUpgrade(CurrentChargeSpeedCost)) return;

        playerAttack.IncreaseChargeSpeed(chargeSpeedIncrease);
        PlayerProgress.ChargeSpeedBonus += chargeSpeedIncrease;
        PlayerProgress.ChargeSpeedPurchases++;
        UpdateCostText(chargeSpeedCostText, CurrentChargeSpeedCost, PlayerProgress.ChargeSpeedPurchases);
        UpdateLevelText(chargeSpeedLevelText, chargeSpeedPipBar, PlayerProgress.ChargeSpeedPurchases);
    }

    public void BuyMeleeDamage()
    {
        if (playerMelee == null || !TryLevelUp(PlayerProgress.MeleeDamagePurchases) || !TrySpendOnUpgrade(CurrentMeleeDamageCost)) return;

        playerMelee.IncreaseDamage(meleeDamageIncrease);
        PlayerProgress.MeleeDamageBonus += meleeDamageIncrease;
        PlayerProgress.MeleeDamagePurchases++;
        UpdateCostText(meleeDamageCostText, CurrentMeleeDamageCost, PlayerProgress.MeleeDamagePurchases);
        UpdateLevelText(meleeDamageLevelText, meleeDamagePipBar, PlayerProgress.MeleeDamagePurchases);
    }

    public void BuyMeleeRange()
    {
        if (playerMelee == null || !TryLevelUp(PlayerProgress.MeleeRangePurchases) || !TrySpendOnUpgrade(CurrentMeleeRangeCost)) return;

        playerMelee.IncreaseRange(meleeRangeIncrease);
        PlayerProgress.MeleeRangeBonus += meleeRangeIncrease;
        PlayerProgress.MeleeRangePurchases++;
        UpdateCostText(meleeRangeCostText, CurrentMeleeRangeCost, PlayerProgress.MeleeRangePurchases);
        UpdateLevelText(meleeRangeLevelText, meleeRangePipBar, PlayerProgress.MeleeRangePurchases);
    }

    public void BuyMeleeSpeed()
    {
        if (playerMelee == null || !TryLevelUp(PlayerProgress.MeleeSpeedPurchases) || !TrySpendOnUpgrade(CurrentMeleeSpeedCost)) return;

        playerMelee.IncreaseAttackSpeed(meleeSpeedIncrease);
        PlayerProgress.MeleeSpeedBonus += meleeSpeedIncrease;
        PlayerProgress.MeleeSpeedPurchases++;
        UpdateCostText(meleeSpeedCostText, CurrentMeleeSpeedCost, PlayerProgress.MeleeSpeedPurchases);
        UpdateLevelText(meleeSpeedLevelText, meleeSpeedPipBar, PlayerProgress.MeleeSpeedPurchases);
    }

    public void BuyLuck()
    {
        if (!TryLevelUp(PlayerProgress.LuckPurchases) || !TrySpendOnUpgrade(CurrentLuckCost)) return;

        // Cada nivel concede la mitad de los bonos configurados hasta ahora.
        // La moneda es entera, por eso su mitad se redondea hacia abajo.
        PlayerProgress.CoinDropBonus += Mathf.FloorToInt(luckCoinIncrease * 0.5f);
        PlayerProgress.ArrowChanceBonus += luckArrowChanceIncrease * 0.5f;
        PlayerProgress.LuckPurchases++;
        UpdateCostText(luckCostText, CurrentLuckCost, PlayerProgress.LuckPurchases);
        UpdateLevelText(luckLevelText, luckPipBar, PlayerProgress.LuckPurchases);
    }

    public void BuyCritChance()
    {
        if (!TryLevelUp(PlayerProgress.CritChancePurchases) || !TrySpendOnUpgrade(CurrentCritChanceCost)) return;

        PlayerProgress.CritChanceBonus += critChanceIncrease;
        PlayerProgress.CritChancePurchases++;
        UpdateCostText(critChanceCostText, CurrentCritChanceCost, PlayerProgress.CritChancePurchases);
        UpdateLevelText(critChanceLevelText, critChancePipBar, PlayerProgress.CritChancePurchases);
    }

    /// <summary>Un solo botón para las 5 mejoras del Boomerang — cooldown y
    /// velocidad suben juntos en los niveles 1/3/4, +1 boomerang en los
    /// niveles 2/5 (ver BoomerangAbility para el detalle exacto). Ya no
    /// depende de ninguna stat general del jugador. Tope de 5, no 10.</summary>
    public void BuyBoomerangUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.BoomerangUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentBoomerangUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.Boomerang, 1);
        UpdateCostText(boomerangUpgradeCostText, CurrentBoomerangUpgradeCost, PlayerProgress.BoomerangUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(boomerangUpgradeLevelText, boomerangUpgradePipBar, PlayerProgress.BoomerangUpgradePurchases, abilityMaxUpgradeLevel);
    }

    /// <summary>Un solo botón para las 5 mejoras de la Lluvia de Meteoros —
    /// cooldown y densidad juntos en 1/3, radio de área en 3, velocidad de
    /// caída + área de impacto en 4, +4 meteoritos en 2/5 (ver
    /// MeteorRainAbility para el detalle exacto). No toca el daño. Tope de
    /// 5, no 10.</summary>
    public void BuyMeteorRainUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.MeteorRainUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentMeteorRainUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.LluviaDeMeteoros, 1);
        UpdateCostText(meteorRainUpgradeCostText, CurrentMeteorRainUpgradeCost, PlayerProgress.MeteorRainUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(meteorRainUpgradeLevelText, meteorRainUpgradePipBar, PlayerProgress.MeteorRainUpgradePurchases, abilityMaxUpgradeLevel);
    }

    /// <summary>Un solo botón para las 5 mejoras de la Hacha Voladora —
    /// cooldown y velocidad juntos en 1/3/4, precisión de lado en 1,
    /// distancia máxima + radio de golpe en 4, de 2 a 3 hachas en el nivel
    /// 2 y a 5 en el nivel 5 (ver FlyingAxesAbility para el detalle
    /// exacto). No toca el daño. Tope de 5, no 10.</summary>
    public void BuyFlyingAxesUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.FlyingAxesUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentFlyingAxesUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.HachaVoladora, 1);
        UpdateCostText(flyingAxesUpgradeCostText, CurrentFlyingAxesUpgradeCost, PlayerProgress.FlyingAxesUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(flyingAxesUpgradeLevelText, flyingAxesUpgradePipBar, PlayerProgress.FlyingAxesUpgradePurchases, abilityMaxUpgradeLevel);
    }

    /// <summary>Un solo botón para las 5 mejoras de las Dagas Arrojadizas —
    /// cooldown/velocidad/intervalo juntos en 1/3, cooldown/velocidad +
    /// distancia + radio en 4, +1 daga en el nivel 2 y +2 más en el nivel 5
    /// (ver ThrowingDaggersAbility para el detalle exacto). No toca el
    /// daño. Tope de 5, no 10.</summary>
    public void BuyThrowingDaggersUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.ThrowingDaggersUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentThrowingDaggersUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.DagasArrojadizas, 1);
        UpdateCostText(throwingDaggersUpgradeCostText, CurrentThrowingDaggersUpgradeCost, PlayerProgress.ThrowingDaggersUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(throwingDaggersUpgradeLevelText, throwingDaggersUpgradePipBar, PlayerProgress.ThrowingDaggersUpgradePurchases, abilityMaxUpgradeLevel);
    }

    /// <summary>Un solo botón para las 5 mejoras de los Meteoros Dirigidos —
    /// cooldown y velocidad juntos en 1/3/4, +1 meteorito en el nivel 2 y
    /// +2 más en el nivel 5 (ver DirectedMeteorsAbility para el detalle
    /// exacto). No toca el daño. Tope de 5, no 10.</summary>
    public void BuyDirectedMeteorsUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.DirectedMeteorsUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentDirectedMeteorsUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.MeteorosDirigidos, 1);
        UpdateCostText(directedMeteorsUpgradeCostText, CurrentDirectedMeteorsUpgradeCost, PlayerProgress.DirectedMeteorsUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(directedMeteorsUpgradeLevelText, directedMeteorsUpgradePipBar, PlayerProgress.DirectedMeteorsUpgradePurchases, abilityMaxUpgradeLevel);
    }

    /// <summary>Un solo botón para las 5 mejoras del Hueso Rebotante —
    /// cooldown y velocidad juntos en 1/3/4, rebotes + radio de golpe en
    /// 4, +1 hueso en el nivel 2 y +1 más en el nivel 5 (ver
    /// BoneThrowAbility para el detalle exacto). No toca el daño. Tope de
    /// 5, no 10.</summary>
    public void BuyBoneThrowUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.BoneThrowUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentBoneThrowUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.HuesoRebotante, 1);
        UpdateCostText(boneThrowUpgradeCostText, CurrentBoneThrowUpgradeCost, PlayerProgress.BoneThrowUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(boneThrowUpgradeLevelText, boneThrowUpgradePipBar, PlayerProgress.BoneThrowUpgradePurchases, abilityMaxUpgradeLevel);
    }

    /// <summary>Un solo botón para las 5 mejoras de la Ráfaga de Huesos —
    /// cooldown/densidad juntos en 1/3, velocidad + rebotes + radio de
    /// golpe en 4, +4 huesos en el nivel 2 y +4 más en el nivel 5 (ver
    /// BoneBurstAbility para el detalle exacto). No toca el daño. Tope de
    /// 5, no 10.</summary>
    public void BuyBoneBurstUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.BoneBurstUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentBoneBurstUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.RafagaDeHuesos, 1);
        UpdateCostText(boneBurstUpgradeCostText, CurrentBoneBurstUpgradeCost, PlayerProgress.BoneBurstUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(boneBurstUpgradeLevelText, boneBurstUpgradePipBar, PlayerProgress.BoneBurstUpgradePurchases, abilityMaxUpgradeLevel);
    }

    /// <summary>Un solo botón para las 5 mejoras de la Tormenta Eléctrica —
    /// cooldown/densidad juntos en 1/3, margen de borde en 4, +2 rayos en
    /// el nivel 2 y +2 más en el nivel 5 (ver LightningStormAbility para el
    /// detalle exacto). Reemplaza el viejo BuyStormBolt/StormBoltPurchases.
    /// No toca el daño. Tope de 5, no 10.</summary>
    public void BuyLightningStormUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.LightningStormUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentLightningStormUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.TormentaElectrica, 1);
        UpdateCostText(lightningStormUpgradeCostText, CurrentLightningStormUpgradeCost, PlayerProgress.LightningStormUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(lightningStormUpgradeLevelText, lightningStormUpgradePipBar, PlayerProgress.LightningStormUpgradePurchases, abilityMaxUpgradeLevel);
    }

    /// <summary>Un solo botón para las 5 mejoras del Orbe Orbital —
    /// frecuencia de daño y velocidad de giro juntas en 1/3/4, radio de
    /// golpe en 4, +1 orbe en el nivel 2 y +2 más en el nivel 5 (ver
    /// OrbitalOrbsAbility para el detalle exacto). No toca el daño. Tope de
    /// 5, no 10.</summary>
    public void BuyOrbitalOrbsUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.OrbitalOrbsUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentOrbitalOrbsUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.OrbeOrbital, 1);
        UpdateCostText(orbitalOrbsUpgradeCostText, CurrentOrbitalOrbsUpgradeCost, PlayerProgress.OrbitalOrbsUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(orbitalOrbsUpgradeLevelText, orbitalOrbsUpgradePipBar, PlayerProgress.OrbitalOrbsUpgradePurchases, abilityMaxUpgradeLevel);
    }

    /// <summary>Un solo botón para las 5 mejoras del Vampiro Acompañante —
    /// cooldown y velocidad juntos en 1/3/4, distancia + radio de golpe en
    /// 4, +1 bola en el nivel 2 y +2 más en el nivel 5 (ver
    /// VampireCompanionAbility para el detalle exacto). No toca el daño.
    /// Tope de 5, no 10.</summary>
    /// <summary>Las 5 mejoras de la Cobra en un solo boton: cada nivel le sube
    /// vida, dano del veneno y cadencia a la vez (ver `CobraCompanion`). Van
    /// juntas a proposito — tres barritas separadas para una companera que el
    /// jugador casi no controla serian tres decisiones que no puede tomar con
    /// informacion.</summary>
    public void BuyCobraUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.CobraUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentCobraUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.Cobra, 1);
        UpdateCostText(cobraUpgradeCostText, CurrentCobraUpgradeCost, PlayerProgress.CobraUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(cobraUpgradeLevelText, cobraUpgradePipBar, PlayerProgress.CobraUpgradePurchases, abilityMaxUpgradeLevel);
    }

    /// <summary>Un solo boton para los tres numeros del Latigo, y el quinto
    /// nivel abre las diagonales.
    ///
    /// POR QUE NO SON TRES BOTONES: velocidad, alcance y cooldown son la
    /// misma idea —"el latigo sale mas seguido y llega mas lejos"— y
    /// separarlos obligaria al jugador a elegir entre cosas que no compiten.
    /// Lo que SI es una decision es el nivel 5: ahi la tanda pasa de cuatro
    /// latigazos a ocho, y eso se siente.</summary>
    /// <summary>Sube el Escudo un nivel: las dos mitades a la vez.
    ///
    /// Un solo botón para los dos porcentajes y no uno por mitad, igual que
    /// el Látigo: separarlos obligaría al jugador a elegir entre "aguantar
    /// más" y "que fallen más", que es la misma decisión dos veces. Lo que se
    /// compra es "más escudo".</summary>
    public void BuyShieldUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.ShieldUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentShieldUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.Escudo, 1);
    }

    /// <summary>Sube el Ninja del Sol un nivel.
    ///
    /// UN SOLO BOTÓN PARA LAS DOS COSAS que sube (estrellas y enfriamiento),
    /// igual que el Látigo y el Escudo: no son una decisión. "Más estrellas" y
    /// "más seguido" son la misma idea —más control— y separarlas obligaría al
    /// jugador a elegir entre dos cosas que no compiten.
    ///
    /// SE PREGUNTA POR `IsOwned` Y NO POR `IsUnlocked` en la fila de la
    /// tienda: el modo gatito puede PRESTAR la habilidad por un rato, y una
    /// mejora es permanente. Venderle una mejora a quien la tiene prestada
    /// sería venderle algo que se le va a apagar solo (ver
    /// `AbilityPickup.IsOwned`).</summary>
    public void BuySunNinjaUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.SunNinjaUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentSunNinjaUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.NinjaDelSol, 1);
        UpdateCostText(sunNinjaUpgradeCostText, CurrentSunNinjaUpgradeCost, PlayerProgress.SunNinjaUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(sunNinjaUpgradeLevelText, sunNinjaUpgradePipBar, PlayerProgress.SunNinjaUpgradePurchases, abilityMaxUpgradeLevel);

        // La segunda compra es la que cambia la FORMA del ataque: pasa de una
        // estrella a dos, o sea de un efecto a dos por ráfaga. Es el mismo
        // criterio con el que el Látigo avisa su nivel 5 — se avisa lo que
        // cambia el ataque, no lo que sólo mueve un número.
        if (PlayerProgress.SunNinjaUpgradePurchases == 2)
        {
            AbilityUnlockBanner.Alert("RÁFAGA DE ESTRELLAS",
                "El Ninja del Sol ya tira más de una estrella por tanda.");
        }
    }

    // La tienda rápida comparte la fila de mejoras. Sólo la tienda completa
    // ofrece adquirir la habilidad cuando todavía no salió en el botín.
    internal ShopRowData ProjectedBeamUnlockRow()
    {
        return new ShopRowData
        {
            label = "Desbloquear Proyectada", icon = AbilityHudArt.Get(SpecialAbilityType.Proyectada, ShopRowIconSize),
            isVisible = () => !AbilityPickup.IsOwned(SpecialAbilityType.Proyectada),
            getCost = () => projectedBeamBaseCost, getPurchases = () => 0,
            buy = () =>
            {
                const SpecialAbilityType beam = SpecialAbilityType.Proyectada;
                if (AbilityPickup.IsOwned(beam) || !TrySpendOnUpgrade(projectedBeamBaseCost)) return;
                AbilityPickup.SetUnlocked(beam);
                LuckyCatBuff.PreservePermanentUnlock(beam);
            }
        };
    }

    public void BuyProjectedBeamUpgrade()
    {
        if (!AbilityPickup.IsOwned(SpecialAbilityType.Proyectada)
            || !TryLevelUp(BeamPurchases, abilityMaxUpgradeLevel)
            || !TrySpendOnUpgrade(BeamUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.Proyectada, 1);
    }

    public void BuyWhipUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.WhipUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentWhipUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.Latigo, 1);
        UpdateCostText(whipUpgradeCostText, CurrentWhipUpgradeCost, PlayerProgress.WhipUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(whipUpgradeLevelText, whipUpgradePipBar, PlayerProgress.WhipUpgradePurchases, abilityMaxUpgradeLevel);

        // El salto a las diagonales se avisa: es el unico nivel que cambia la
        // FORMA del ataque y no solo sus numeros, y sin aviso el jugador lo
        // descubriria de casualidad.
        if (PlayerProgress.WhipUpgradePurchases >= WhipAbility.DiagonalLevel)
        {
            AbilityUnlockBanner.Alert("LÁTIGO COMPLETO",
                "Ahora los latigazos también salen en diagonal.");
        }
    }

    public void BuyVampireCompanionUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.VampireCompanionUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentVampireCompanionUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.VampiroAcompanante, 1);
        UpdateCostText(vampireCompanionUpgradeCostText, CurrentVampireCompanionUpgradeCost, PlayerProgress.VampireCompanionUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(vampireCompanionUpgradeLevelText, vampireCompanionUpgradePipBar, PlayerProgress.VampireCompanionUpgradePurchases, abilityMaxUpgradeLevel);
    }

    /// <summary>Un solo botón para las 5 mejoras de la Ventisca Helada —
    /// cooldown/rampa juntos en 1/3, tiempo congelado en 4 (y otra vez en
    /// 5), +25% de radio en 2 y otro +25% en 5 (ver IceBlizzardAbility para
    /// el detalle exacto). No hace daño. Tope de 5, no 10.</summary>
    public void BuyIceBlizzardUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.IceBlizzardUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentIceBlizzardUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.VentiscaHelada, 1);
        UpdateCostText(iceBlizzardUpgradeCostText, CurrentIceBlizzardUpgradeCost, PlayerProgress.IceBlizzardUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(iceBlizzardUpgradeLevelText, iceBlizzardUpgradePipBar, PlayerProgress.IceBlizzardUpgradePurchases, abilityMaxUpgradeLevel);
    }

    /// <summary>Un solo botón para las 5 mejoras de la Daga Automática —
    /// cooldown/rango juntos en 1/3/4, ángulo del cono +65° en el nivel 2,
    /// y giro completo de 360° en el nivel 5 (ver PlayerMelee para el
    /// detalle exacto). Desligado 100% de "Daño Daga"/"Velocidad Daga"/
    /// "Rango Daga" — no toca el daño. Tope de 5, no 10.</summary>
    public void BuyAutoDaggerUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.AutoDaggerUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentAutoDaggerUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.DagaAutomatica, 1);
        UpdateCostText(autoDaggerUpgradeCostText, CurrentAutoDaggerUpgradeCost, PlayerProgress.AutoDaggerUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(autoDaggerUpgradeLevelText, autoDaggerUpgradePipBar, PlayerProgress.AutoDaggerUpgradePurchases, abilityMaxUpgradeLevel);
    }

    /// <summary>Un solo botón para las 5 mejoras del Disparo Triple — sin
    /// cooldown propio, cada nivel suma 2 flechas más al abanico (3 de
    /// base, hasta 13 en el nivel 5, ver PlayerAttack.GetTripleShotArrowCount).
    /// No toca el daño. Tope de 5, no 10.</summary>
    public void BuyTripleShotUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.TripleShotUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentTripleShotUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.DisparoTriple, 1);
        UpdateCostText(tripleShotUpgradeCostText, CurrentTripleShotUpgradeCost, PlayerProgress.TripleShotUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(tripleShotUpgradeLevelText, tripleShotUpgradePipBar, PlayerProgress.TripleShotUpgradePurchases, abilityMaxUpgradeLevel);
    }

    /// <summary>Un solo botón para las 5 mejoras del Crossbow Automático —
    /// recarga desligada de "Carga Flecha" en 1/3/4, recámara +1 en el
    /// nivel 2 y +1 más en el nivel 5 (ver PlayerAttack.GetMagazineSize
    /// para el detalle exacto). No toca el daño. Tope de 5, no 10.</summary>
    public void BuyCrossbowUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.CrossbowUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentCrossbowUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.CrossbowAutomatico, 1);
        UpdateCostText(crossbowUpgradeCostText, CurrentCrossbowUpgradeCost, PlayerProgress.CrossbowUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(crossbowUpgradeLevelText, crossbowUpgradePipBar, PlayerProgress.CrossbowUpgradePurchases, abilityMaxUpgradeLevel);
    }

    /// <summary>Un solo botón para las 5 mejoras del Aura de Espinas —
    /// desde el nivel 1 desbloquea la ráfaga de espinas en 360°, +4 espinas
    /// en 2/5, cooldown interno de la ráfaga en 3, radio+distancia en 4
    /// (ver ThornsAuraAbility para el detalle exacto). No toca el daño.
    /// Tope de 5, no 10.</summary>
    public void BuyThornsAuraUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.ThornsAuraUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentThornsAuraUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.AuraDeEspinas, 1);
        UpdateCostText(thornsAuraUpgradeCostText, CurrentThornsAuraUpgradeCost, PlayerProgress.ThornsAuraUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(thornsAuraUpgradeLevelText, thornsAuraUpgradePipBar, PlayerProgress.ThornsAuraUpgradePurchases, abilityMaxUpgradeLevel);
    }

    /// <summary>Un solo botón para las 5 mejoras de Trampas al Morir — sube
    /// Drop Chance parejo cada nivel (12% sin comprar, hasta 60% en el
    /// nivel 5) y la duración máxima en rondas de a pares de niveles (1,
    /// 1, 2, 2, 3, 3 — ver GoblinAI.deathTrapLifetimeRoundsByLevel). En el
    /// nivel 5 además suelta 2 trampas por vez en lugar de una sola,
    /// separadas para no encimarse (ver GoblinAI.TryDropDeathTrap). No toca
    /// el daño — eso sigue atado 1:1 a "Daño Daga"/"Velocidad Daga". Tope
    /// de 5, no 10.</summary>
    public void BuyDeathTrapsUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.DeathTrapsUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentDeathTrapsUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.TrampasAlMorir, 1);
        UpdateCostText(deathTrapsUpgradeCostText, CurrentDeathTrapsUpgradeCost, PlayerProgress.DeathTrapsUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(deathTrapsUpgradeLevelText, deathTrapsUpgradePipBar, PlayerProgress.DeathTrapsUpgradePurchases, abilityMaxUpgradeLevel);
    }

    /// <summary>Un solo botón para las 5 mejoras de Golpe Congelante — sube
    /// la probabilidad de congelar por golpe (5% base hasta 22% en el nivel
    /// 5) y cuánto tiempo queda congelado (0.3s base hasta 0.75s en el
    /// nivel 5), ver FreezeOnHitSystem para el detalle exacto. Tope de 5,
    /// no 10.</summary>
    public void BuyFreezeOnHitUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.FreezeOnHitUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentFreezeOnHitUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.GolpeCongelante, 1);
        UpdateCostText(freezeOnHitUpgradeCostText, CurrentFreezeOnHitUpgradeCost, PlayerProgress.FreezeOnHitUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(freezeOnHitUpgradeLevelText, freezeOnHitUpgradePipBar, PlayerProgress.FreezeOnHitUpgradePurchases, abilityMaxUpgradeLevel);
    }

    /// <summary>Un solo botón para las 5 mejoras de la Sombra — sube cuánto
    /// pega su copia de cada ataque tuyo, del 50% de tu daño sin mejoras al
    /// 100% (golpe por golpe igual que vos) en el nivel 5, ver
    /// `ShadowClone.DamageMultiplier`. Es el único eje a propósito: qué hace
    /// la sombra, cuándo y hacia dónde ya lo decide lo que hagas vos. Tope de
    /// 5, no 10. A diferencia del resto, esta fila no tiene Text/PipBar
    /// propios en el Inspector — la Tienda nueva arma la fila sola desde
    /// GetAbilityShopRows, los de arriba son del panel viejo.</summary>
    public void BuyShadowCloneUpgrade()
    {
        if (!TryLevelUp(PlayerProgress.ShadowCloneUpgradePurchases, abilityMaxUpgradeLevel) || !TrySpendOnUpgrade(CurrentShadowCloneUpgradeCost)) return;

        AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.Sombra, 1);
    }

    public void StartOver()
    {
        // ANTES de cualquier ResetAll: cortar el "modo gatito" (ver
        // `LuckyCatBuff`). Tiene que ser acá arriba porque ese buff se
        // devuelve solo en su OnDestroy, que corre cuando se descarga la
        // escena — o sea DESPUÉS de todos estos ResetAll. Si se dejara para
        // entonces, volvería a escribir encima el snapshot de habilidades y
        // mejoras que había antes del gato, deshaciendo justo el "Empezar de
        // Nuevo" que el jugador acaba de pedir.
        LuckyCatBuff.CancelAll();

        // La eleccion del Centro dormido es de la PARTIDA, no del nivel: una
        // vez tomada no se puede deshacer, y lo unico que la devuelve es
        // empezar de cero. Por eso se reinicia aca y no al generar cada piso.
        DormantEnergyCenter.ResetRunState();
        // La dificultad es de la PARTIDA: la tecla R no debe hacer volver a
        // preguntarla, solo empezar de cero (ver GameDifficulty).
        GameDifficulty.ResetAll();
        // Y el modo de movimiento, por lo mismo (ver GridMovementMode).
        GridMovementMode.ResetAll();

        Currency.ResetAll();

        // Y la deuda con el Gato se perdona al empezar de nuevo: es deuda de
        // ESTA partida. Arrastrarla a la siguiente seria castigar dos veces
        // lo mismo, y encima bloquearia el prestamo justo cuando vuelve a
        // hacer falta (ver `MirrorDebt`).
        MirrorDebt.ResetAll();
        PlayerProgress.ResetAll();
        PlayerAmmo.ResetAll();
        RunStats.ResetAll();
        ChestProgress.ResetAll();
        CrateProgress.ResetAll();
        LockProgress.ResetAll();

        // El descubrimiento de la pared y la ventana de error, que si no
        // sobrevivirian a empezar de cero: una partida nueva tiene que poder
        // volver a encontrarlo.
        WallClimbProgress.ResetAll();
        EnergyCenterBank.ResetAll();
        CandelabraProgress.ResetAll();
        BugAlertWindow.ResetForNewRun();
        OverlaySpeechBubble.ResumeAfterGameOver();
        AbilityUnlockBanner.ResumeAfterGameOver();
        MirrorShatterEffect.ResetRunWarnings();
        TutorialProgress.ResetAll();
        CenterLoreProgress.ResetAll();
        RiftCurse.ResetAll();
        RiftAttackController.ResetTensionState();

        // Y LA TENSION DEL LAZO, que desde L3-15 ya no la borra ninguna otra
        // cosa: ni morir ni apagar el Lazo. "Empezar de Nuevo" es la unica
        // puerta que queda, y tiene que estar escrita acá o la tensión
        // sobreviviría a una partida nueva.
        LassoBond.Reset();
        EggHuntProgress.ResetAll();
        AbilityBookProgress.ResetAll();

        // Y con ellos, lo que cada minijuego recordaba de sus atajos y de
        // cuantas veces se perdio (ver `MiniGameCheckpoints`). Una partida
        // nueva no hereda caminos hundidos ni una cuenta de fracasos ajena.
        MiniGameCheckpoints.ClearAll();
        MiniGameAttempts.ClearAll();

        // Y el sorteo de recompensas de cada minijuego (ver
        // `MiniGameRewards`): una partida nueva sortea de nuevo.
        MiniGameRewards.ResetAll();
        MiniGameCodes.ResetAll();
        MiniGamePhrases.ResetAll();
        CatCodexProgress.ResetAll();
        CatCodex.ResetAll();
        PickupBase.ResumeAllCollection();
        DeathEnergyBurst.ResetForNewLife();
        HealingWandPhrases.ResetAll();
        EnergyCenterProgress.ResetAll();
        ChakraProgress.ResetAll();
        ElectrifyingTrapProgress.ResetAll();
        ProceduralLevelSeed.ResetAll();
        DoorProgress.ResetAll();
        LastStandPunishment.ResetAll();
        LevelTimer.ResetAll();
        BossTierAssignment.ResetAll();
        RespawnCatSpecialPhrases.ResetAll();
        // Empezar de cero es entrar a una partida nueva, así que la
        // presentación del nivel vuelve a corresponder. Ojo que esto SOLO va
        // acá: la tecla R y el respawn en una ronda recargan esta misma
        // escena y NO tienen que repetirla (ver LevelIntroState).
        // Empezar de cero es abandonar la partida en curso, asi que la
        // pregunta "cual queres jugar" vuelve a tener sentido. Y se suelta la
        // ranura activa: lo que venga despues no debe sobrescribir sin que el
        // jugador lo pida.
        SaveSlots.SetActiveSlot(-1);
        SaveSlotPanel.AllowAgain();

        LevelIntroState.Request();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    /// <summary>Botón rojo: salir del juego. Application.Quit() no hace nada dentro
    /// del Editor, así que ahí se usa el atajo de parar el modo Play en su lugar.</summary>
    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>Cobra una MEJORA: lo mismo que `TrySpendWithFeedback` pero
    /// además acumula lo gastado en `PlayerProgress.EnergyInUpgrades`, que es
    /// la bolsa de la que sale la donación al Centro dormido (ver
    /// `EnergyDonation`).
    ///
    /// Lo que la separa de `TrySpendWithFeedback` no es técnico, es de
    /// significado: por acá pasa solo lo que queda GUARDADO en el jugador
    /// (stats y niveles de habilidad). Los consumibles —flechas, barricadas,
    /// trampas, revivir una ronda— siguen yendo por el método de siempre,
    /// porque esa energía ya se quemó y no hay nada que donar.</summary>
    /// <summary>Precio del siguiente nivel de Vida de los Centros, y si
    /// todavía queda margen para subirlo. Lo consulta la donación al Centro
    /// dormido (ver `EnergyDonation`): las 6 habilidades del Centro suman
    /// unos 285 de energía entre todas, así que sin un sumidero repetible
    /// una donación grande se quedaría sin dónde ir.</summary>
    public bool CanGrantEnergyCenterHp(out int cost)
    {
        cost = CurrentEnergyCenterHpCost;
        return PlayerProgress.EnergyCenterHpPurchases < maxUpgradeLevel;
    }

    /// <summary>Coste del nivel de vida de Centro indicado (base cero). Se
    /// usa para previsualizar la misma secuencia de compras que luego entrega
    /// una donación.</summary>
    public int GetEnergyCenterHpCostForPurchaseCount(int purchases)
    {
        return ComputeCost(energyCenterHpBaseCost, energyCenterHpCostGrowth, Mathf.Max(0, purchases));
    }

    /// <summary>Sube un nivel de Vida de los Centros SIN cobrar — ver
    /// `EnergyCenterShop.GrantFree` para el porqué de que no cobre.</summary>
    public void GrantEnergyCenterHpLevel()
    {
        foreach (GameObject center in GameObject.FindGameObjectsWithTag(energyCenterTag))
        {
            Health health = center.GetComponent<Health>();
            if (health != null) health.IncreaseMaxHealth(energyCenterHpIncrease);
        }

        PlayerProgress.EnergyCenterMaxHpBonus += energyCenterHpIncrease;
        PlayerProgress.EnergyCenterHpPurchases++;

        UpdateCostText(energyCenterHpCostText, CurrentEnergyCenterHpCost, PlayerProgress.EnergyCenterHpPurchases);
        UpdateLevelText(energyCenterHpLevelText, energyCenterHpPipBar, PlayerProgress.EnergyCenterHpPurchases);
    }

    private bool TrySpendOnUpgrade(int cost)
    {
        if (!TrySpendWithFeedback(cost)) return false;

        PlayerProgress.EnergyInUpgrades += cost;
        return true;
    }

    private bool TrySpendWithFeedback(int cost)
    {
        if (Currency.TrySpend(cost)) return true;

        SetStatus(notEnoughMessage);
        if (cameraFollow != null) cameraFollow.Shake(notEnoughShakeMagnitude);
        return false;
    }

    private bool TryLevelUp(int purchases)
    {
        return TryLevelUp(purchases, maxUpgradeLevel);
    }

    private bool TryLevelUp(int purchases, int maxLevel)
    {
        if (purchases < maxLevel) return true;

        SetStatus("Nivel máximo");
        if (cameraFollow != null) cameraFollow.Shake(notEnoughShakeMagnitude);
        return false;
    }

    private void SetStatus(string message)
    {
        if (statusText == null) return;

        statusText.text = message;
        statusTimer = string.IsNullOrEmpty(message) ? 0f : statusMessageDuration;
    }

    /// <summary>Confirma el reintento SIN abrir el menú de Game Over.
    ///
    /// Lo usa el renacer automático (L3-05). Dispara EL MISMO evento que el
    /// botón —`OnRetryConfirmed`, que es lo que todo el juego escucha para
    /// rearmar la ronda— así que el reintento es exactamente el de siempre;
    /// lo único que se saltea es la pantalla.
    ///
    /// NO toca `isRetryPending` ni el texto del botón: los dos existen para
    /// el menú, y acá el menú nunca se abrió.</summary>
    public void ConfirmRetryWithoutMenu()
    {
        OnRetryConfirmed?.Invoke(PlayerProgress.PurchasedCheckpointRound);
    }

    public void Continue()
    {
        if (isRetryPending)
        {
            isRetryPending = false;
            if (continueButtonText != null) continueButtonText.text = normalContinueLabel;
            OnRetryConfirmed?.Invoke(PlayerProgress.PurchasedCheckpointRound);
        }

        CloseAll();
    }

    private void UpdateAllCostTexts()
    {
        UpdateCostText(playerHpCostText, CurrentPlayerHpCost, PlayerProgress.PlayerHpPurchases);
        UpdateLevelText(playerHpLevelText, playerHpPipBar, PlayerProgress.PlayerHpPurchases);

        UpdateCostText(energyCenterHpCostText, CurrentEnergyCenterHpCost, PlayerProgress.EnergyCenterHpPurchases);
        UpdateLevelText(energyCenterHpLevelText, energyCenterHpPipBar, PlayerProgress.EnergyCenterHpPurchases);

        UpdateCostText(arrowCostText, arrowBatchCost);
        UpdateCostText(barricadeCostText, barricadeCost);
        UpdateCostText(spikeTrapCostText, spikeTrapCost);
        UpdateCostText(ironGrateCostText, ironGrateCost);

        UpdateCostText(maxAmmoCostText, CurrentMaxAmmoCost, PlayerProgress.MaxAmmoPurchases);
        UpdateLevelText(maxAmmoLevelText, maxAmmoPipBar, PlayerProgress.MaxAmmoPurchases);

        UpdateCostText(moveSpeedCostText, CurrentMoveSpeedCost, PlayerProgress.MoveSpeedPurchases);
        UpdateLevelText(moveSpeedLevelText, moveSpeedPipBar, PlayerProgress.MoveSpeedPurchases);

        UpdateCostText(damageCostText, CurrentDamageCost, PlayerProgress.DamagePurchases);
        UpdateLevelText(damageLevelText, damagePipBar, PlayerProgress.DamagePurchases);

        UpdateCostText(chargeSpeedCostText, CurrentChargeSpeedCost, PlayerProgress.ChargeSpeedPurchases);
        UpdateLevelText(chargeSpeedLevelText, chargeSpeedPipBar, PlayerProgress.ChargeSpeedPurchases);

        UpdateCostText(luckCostText, CurrentLuckCost, PlayerProgress.LuckPurchases);
        UpdateLevelText(luckLevelText, luckPipBar, PlayerProgress.LuckPurchases);

        UpdateCostText(critChanceCostText, CurrentCritChanceCost, PlayerProgress.CritChancePurchases);
        UpdateLevelText(critChanceLevelText, critChancePipBar, PlayerProgress.CritChancePurchases);

        UpdateCostText(meleeDamageCostText, CurrentMeleeDamageCost, PlayerProgress.MeleeDamagePurchases);
        UpdateLevelText(meleeDamageLevelText, meleeDamagePipBar, PlayerProgress.MeleeDamagePurchases);

        UpdateCostText(meleeRangeCostText, CurrentMeleeRangeCost, PlayerProgress.MeleeRangePurchases);
        UpdateLevelText(meleeRangeLevelText, meleeRangePipBar, PlayerProgress.MeleeRangePurchases);

        UpdateCostText(meleeSpeedCostText, CurrentMeleeSpeedCost, PlayerProgress.MeleeSpeedPurchases);
        UpdateLevelText(meleeSpeedLevelText, meleeSpeedPipBar, PlayerProgress.MeleeSpeedPurchases);

        UpdateCostText(boomerangUpgradeCostText, CurrentBoomerangUpgradeCost, PlayerProgress.BoomerangUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(boomerangUpgradeLevelText, boomerangUpgradePipBar, PlayerProgress.BoomerangUpgradePurchases, abilityMaxUpgradeLevel);

        UpdateCostText(meteorRainUpgradeCostText, CurrentMeteorRainUpgradeCost, PlayerProgress.MeteorRainUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(meteorRainUpgradeLevelText, meteorRainUpgradePipBar, PlayerProgress.MeteorRainUpgradePurchases, abilityMaxUpgradeLevel);

        UpdateCostText(flyingAxesUpgradeCostText, CurrentFlyingAxesUpgradeCost, PlayerProgress.FlyingAxesUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(flyingAxesUpgradeLevelText, flyingAxesUpgradePipBar, PlayerProgress.FlyingAxesUpgradePurchases, abilityMaxUpgradeLevel);

        UpdateCostText(throwingDaggersUpgradeCostText, CurrentThrowingDaggersUpgradeCost, PlayerProgress.ThrowingDaggersUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(throwingDaggersUpgradeLevelText, throwingDaggersUpgradePipBar, PlayerProgress.ThrowingDaggersUpgradePurchases, abilityMaxUpgradeLevel);

        UpdateCostText(directedMeteorsUpgradeCostText, CurrentDirectedMeteorsUpgradeCost, PlayerProgress.DirectedMeteorsUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(directedMeteorsUpgradeLevelText, directedMeteorsUpgradePipBar, PlayerProgress.DirectedMeteorsUpgradePurchases, abilityMaxUpgradeLevel);

        UpdateCostText(boneThrowUpgradeCostText, CurrentBoneThrowUpgradeCost, PlayerProgress.BoneThrowUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(boneThrowUpgradeLevelText, boneThrowUpgradePipBar, PlayerProgress.BoneThrowUpgradePurchases, abilityMaxUpgradeLevel);

        UpdateCostText(boneBurstUpgradeCostText, CurrentBoneBurstUpgradeCost, PlayerProgress.BoneBurstUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(boneBurstUpgradeLevelText, boneBurstUpgradePipBar, PlayerProgress.BoneBurstUpgradePurchases, abilityMaxUpgradeLevel);

        UpdateCostText(lightningStormUpgradeCostText, CurrentLightningStormUpgradeCost, PlayerProgress.LightningStormUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(lightningStormUpgradeLevelText, lightningStormUpgradePipBar, PlayerProgress.LightningStormUpgradePurchases, abilityMaxUpgradeLevel);

        UpdateCostText(orbitalOrbsUpgradeCostText, CurrentOrbitalOrbsUpgradeCost, PlayerProgress.OrbitalOrbsUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(orbitalOrbsUpgradeLevelText, orbitalOrbsUpgradePipBar, PlayerProgress.OrbitalOrbsUpgradePurchases, abilityMaxUpgradeLevel);

        UpdateCostText(vampireCompanionUpgradeCostText, CurrentVampireCompanionUpgradeCost, PlayerProgress.VampireCompanionUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(vampireCompanionUpgradeLevelText, vampireCompanionUpgradePipBar, PlayerProgress.VampireCompanionUpgradePurchases, abilityMaxUpgradeLevel);

        UpdateCostText(iceBlizzardUpgradeCostText, CurrentIceBlizzardUpgradeCost, PlayerProgress.IceBlizzardUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(iceBlizzardUpgradeLevelText, iceBlizzardUpgradePipBar, PlayerProgress.IceBlizzardUpgradePurchases, abilityMaxUpgradeLevel);

        UpdateCostText(autoDaggerUpgradeCostText, CurrentAutoDaggerUpgradeCost, PlayerProgress.AutoDaggerUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(autoDaggerUpgradeLevelText, autoDaggerUpgradePipBar, PlayerProgress.AutoDaggerUpgradePurchases, abilityMaxUpgradeLevel);

        UpdateCostText(tripleShotUpgradeCostText, CurrentTripleShotUpgradeCost, PlayerProgress.TripleShotUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(tripleShotUpgradeLevelText, tripleShotUpgradePipBar, PlayerProgress.TripleShotUpgradePurchases, abilityMaxUpgradeLevel);

        UpdateCostText(crossbowUpgradeCostText, CurrentCrossbowUpgradeCost, PlayerProgress.CrossbowUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(crossbowUpgradeLevelText, crossbowUpgradePipBar, PlayerProgress.CrossbowUpgradePurchases, abilityMaxUpgradeLevel);

        UpdateCostText(thornsAuraUpgradeCostText, CurrentThornsAuraUpgradeCost, PlayerProgress.ThornsAuraUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(thornsAuraUpgradeLevelText, thornsAuraUpgradePipBar, PlayerProgress.ThornsAuraUpgradePurchases, abilityMaxUpgradeLevel);

        UpdateCostText(deathTrapsUpgradeCostText, CurrentDeathTrapsUpgradeCost, PlayerProgress.DeathTrapsUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(deathTrapsUpgradeLevelText, deathTrapsUpgradePipBar, PlayerProgress.DeathTrapsUpgradePurchases, abilityMaxUpgradeLevel);

        UpdateCostText(freezeOnHitUpgradeCostText, CurrentFreezeOnHitUpgradeCost, PlayerProgress.FreezeOnHitUpgradePurchases, abilityMaxUpgradeLevel);
        UpdateLevelText(freezeOnHitUpgradeLevelText, freezeOnHitUpgradePipBar, PlayerProgress.FreezeOnHitUpgradePurchases, abilityMaxUpgradeLevel);
    }

    private void UpdateCostText(Text text, int cost)
    {
        if (text != null) text.text = cost.ToString();
    }

    private void UpdateCostText(Text text, int cost, int purchases)
    {
        UpdateCostText(text, cost, purchases, maxUpgradeLevel);
    }

    private void UpdateCostText(Text text, int cost, int purchases, int maxLevel)
    {
        if (text == null) return;

        text.text = purchases >= maxLevel ? "MAX" : cost.ToString();
    }

    private void UpdateLevelText(Text text, LevelPipBar pipBar, int purchases)
    {
        UpdateLevelText(text, pipBar, purchases, maxUpgradeLevel);
    }

    private void UpdateLevelText(Text text, LevelPipBar pipBar, int purchases, int maxLevel)
    {
        if (text != null) text.text = $"{Mathf.Min(purchases, maxLevel)}/{maxLevel}";
        if (pipBar != null) pipBar.SetLevel(Mathf.Min(purchases, maxLevel), maxLevel);
    }
}
