using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[System.Serializable] public class RoundEvent : UnityEvent<int> { }

/// <summary>Un grupo de enemigos DEL MISMO TIPO dentro de una ronda (ver
/// RoundConfig.enemyGroups) — "Enemy Type Id" tiene que coincidir EXACTO con
/// el Id de alguna entrada de WaveManager.EnemyTypeDefinition (ej. "goblin",
/// "snake"); el Prefab en sí se asigna UNA sola vez allá, acá solo se
/// configura cuántos de ese tipo salen esta ronda, con qué intervalo entre
/// cada uno y con qué stats (vida/daño/velocidad/cooldown). Una ronda puede
/// tener tantos grupos como tipos de enemigo se quieran mezclar.</summary>
[System.Serializable]
public class EnemyGroupConfig
{
    public string enemyTypeId = "goblin";
    public int count = 3;
    public float minSpawnInterval = 1f;
    public float maxSpawnInterval = 1.5f;
    public EnemyStatOverride stats = new EnemyStatOverride();
}

[System.Serializable]
public class RoundConfig
{
    public EnemyGroupConfig[] enemyGroups = new EnemyGroupConfig[0];
}

public class RoundManager : MonoBehaviour
{
    private const float BetweenRoundPreparationDuration = 30f;
    private const float AllyRiftAttackPreparationSeconds = 5f;
    private static RoundManager activeInstance;

    [Header("Referencias")]
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private AbilityUnlockBanner screenBanner;

    [Header("Preparación entre rondas")]
    [SerializeField] private float betweenRoundPreparationSeconds = BetweenRoundPreparationDuration;

    private GameObject preparationPanel;
    private Text preparationHeadlineText;
    private Text preparationCountdownText;
    private Sprite bellIconSprite;
    private RectTransform bellButtonRect;
    private Outline bellButtonOutline;
    private CanvasGroup bellGroup;
    private const float BellPulseSpeed = 3.4f;
    private const float BellPulseAmount = 0.1f;
    private float preparationTimeRemaining;
    private int preparationRound;
    private bool isPreparingNextRound;
    private bool playerDeathInProgress;
    private bool preparationSkippedForRespawn;
    private bool preparationAcceleratedByAllies;
    private bool waveEndedDuringDeath;
    private Health playerHealth;

    private void Awake()
    {
        activeInstance = this;
    }

    /// <summary>Llamado cuando un aliado convertido golpea una Grieta. La
    /// campana y este aviso comparten el mismo contador de preparación.</summary>
    public static void NotifyAllyAttackedRift()
    {
        if (activeInstance != null && activeInstance.enabled)
            activeInstance.AcceleratePreparationForAllyRiftAttack();
    }

    /// <summary>Le pegaron a una Grieta mientras la siguiente ronda se
    /// preparaba.
    ///
    /// ====================== ES EL MISMO GESTO QUE LA CAMPANA ======================
    ///
    /// Tocar la campana quiere decir "ya, que venga". Pegarle a una Grieta con
    /// la ventana de preparacion abierta quiere decir exactamente lo mismo, y
    /// el jugador que lo hace ya decidio: no tiene sentido que una de las dos
    /// formas adelante la ronda y la otra no.
    ///
    /// Por eso entra por `RingTheBell` y no por una copia: se lleva tambien el
    /// estallido de campanas, que es lo que hace que el jugador entienda que
    /// lo que acaba de pasar es lo mismo que apretar el boton.
    ///
    /// DISTINTO DE `NotifyAllyAttackedRift`: cuando pega un ALIADO, la ronda
    /// se acorta a cinco segundos pero no arranca — ahi el jugador no decidio
    /// nada, lo decidio su goblin.</summary>
    public static void NotifyPlayerAttackedRift()
    {
        if (activeInstance == null || !activeInstance.enabled) return;
        if (!activeInstance.isPreparingNextRound) return;

        activeInstance.RingTheBell();
    }

    [Header("Ronda de Asalto (probabilidad de que una ronda nueva sea de asalto: todos los enemigos van directo a los centros de energía, ignorando al jugador)")]
    [SerializeField] [Range(0f, 1f)] private float assaultRoundChance = 0.2f;
    [SerializeField] private string assaultRoundMessage = "¡RONDA DE ASALTO!";
    [SerializeField] private string assaultRoundDetail = "La horda te ignora: va directo por tus Centros de Energía";

    [Header("Configuración de cada una de las 10 rondas — un grupo por tipo de enemigo (Enemy Type Id debe coincidir con alguno de WaveManager.Enemy Types)")]
    [SerializeField]
    private RoundConfig[] rounds = new RoundConfig[]
    {
        new RoundConfig { enemyGroups = new[] {
            new EnemyGroupConfig { enemyTypeId = "goblin", count = 3,  minSpawnInterval = 1.2f, maxSpawnInterval = 1.8f, stats = new EnemyStatOverride { maxHealth = 15, minDamage = 1, maxDamage = 2, attackCooldown = 1.0f,  moveSpeed = 1.3f } },
            new EnemyGroupConfig { enemyTypeId = "snake",  count = 0,  minSpawnInterval = 1.2f, maxSpawnInterval = 1.8f, stats = new EnemyStatOverride { maxHealth = 15, minDamage = 1, maxDamage = 2, attackCooldown = 1.0f,  moveSpeed = 1.3f } },
            new EnemyGroupConfig { enemyTypeId = "rat",    count = 0,  minSpawnInterval = 1.2f, maxSpawnInterval = 1.8f, stats = new EnemyStatOverride { maxHealth = 6,  minDamage = 1, maxDamage = 1, attackCooldown = 0.85f, moveSpeed = 1.82f } },
            new EnemyGroupConfig { enemyTypeId = "vampire", count = 0, minSpawnInterval = 1.2f, maxSpawnInterval = 1.8f, stats = new EnemyStatOverride { maxHealth = 11, minDamage = 1, maxDamage = 2, attackCooldown = 1.3f,  moveSpeed = 0.65f } },
            new EnemyGroupConfig { enemyTypeId = "goblinSword",   count = 0, minSpawnInterval = 1.2f, maxSpawnInterval = 1.8f, stats = new EnemyStatOverride { maxHealth = 15, minDamage = 3, maxDamage = 6,  attackCooldown = 1.0f,  moveSpeed = 1.3f } },
            new EnemyGroupConfig { enemyTypeId = "goblinFireball", count = 0, minSpawnInterval = 1.2f, maxSpawnInterval = 1.8f, stats = new EnemyStatOverride { maxHealth = 10, minDamage = 1, maxDamage = 2, attackCooldown = 1.6f,  moveSpeed = 0.59f } },
            new EnemyGroupConfig { enemyTypeId = "turtle", count = 0, minSpawnInterval = 1.2f, maxSpawnInterval = 1.8f, stats = new EnemyStatOverride { maxHealth = 38, minDamage = 1, maxDamage = 2, attackCooldown = 1.3f,  moveSpeed = 0.46f } },
        } },
        new RoundConfig { enemyGroups = new[] {
            new EnemyGroupConfig { enemyTypeId = "goblin", count = 4,  minSpawnInterval = 1.1f, maxSpawnInterval = 1.2f, stats = new EnemyStatOverride { maxHealth = 20, minDamage = 1, maxDamage = 3, attackCooldown = 0.95f, moveSpeed = 1.6f } },
            new EnemyGroupConfig { enemyTypeId = "snake",  count = 0,  minSpawnInterval = 1.1f, maxSpawnInterval = 1.2f, stats = new EnemyStatOverride { maxHealth = 20, minDamage = 1, maxDamage = 3, attackCooldown = 0.95f, moveSpeed = 1.6f } },
            new EnemyGroupConfig { enemyTypeId = "rat",    count = 3,  minSpawnInterval = 1.1f, maxSpawnInterval = 1.2f, stats = new EnemyStatOverride { maxHealth = 8,  minDamage = 1, maxDamage = 1, attackCooldown = 0.81f, moveSpeed = 2.24f } },
            new EnemyGroupConfig { enemyTypeId = "vampire", count = 0, minSpawnInterval = 1.1f, maxSpawnInterval = 1.2f, stats = new EnemyStatOverride { maxHealth = 14, minDamage = 1, maxDamage = 3, attackCooldown = 1.24f, moveSpeed = 0.8f } },
            new EnemyGroupConfig { enemyTypeId = "goblinSword",   count = 0, minSpawnInterval = 1.1f, maxSpawnInterval = 1.2f, stats = new EnemyStatOverride { maxHealth = 20, minDamage = 3, maxDamage = 9,  attackCooldown = 0.95f, moveSpeed = 1.6f } },
            new EnemyGroupConfig { enemyTypeId = "goblinFireball", count = 0, minSpawnInterval = 1.1f, maxSpawnInterval = 1.2f, stats = new EnemyStatOverride { maxHealth = 13, minDamage = 1, maxDamage = 3, attackCooldown = 1.52f, moveSpeed = 0.72f } },
            new EnemyGroupConfig { enemyTypeId = "turtle", count = 0, minSpawnInterval = 1.1f, maxSpawnInterval = 1.2f, stats = new EnemyStatOverride { maxHealth = 50, minDamage = 1, maxDamage = 3, attackCooldown = 1.24f, moveSpeed = 0.56f } },
        } },
        new RoundConfig { enemyGroups = new[] {
            new EnemyGroupConfig { enemyTypeId = "goblin", count = 6,  minSpawnInterval = 1.0f, maxSpawnInterval = 1.5f, stats = new EnemyStatOverride { maxHealth = 30, minDamage = 1, maxDamage = 5, attackCooldown = 0.9f,  moveSpeed = 1.7f } },
            new EnemyGroupConfig { enemyTypeId = "snake",  count = 3,  minSpawnInterval = 1.0f, maxSpawnInterval = 1.5f, stats = new EnemyStatOverride { maxHealth = 30, minDamage = 1, maxDamage = 5, attackCooldown = 0.9f,  moveSpeed = 1.7f } },
            new EnemyGroupConfig { enemyTypeId = "rat",    count = 4,  minSpawnInterval = 1.0f, maxSpawnInterval = 1.5f, stats = new EnemyStatOverride { maxHealth = 12, minDamage = 1, maxDamage = 2, attackCooldown = 0.77f, moveSpeed = 2.38f } },
            new EnemyGroupConfig { enemyTypeId = "vampire", count = 0, minSpawnInterval = 1.0f, maxSpawnInterval = 1.5f, stats = new EnemyStatOverride { maxHealth = 21, minDamage = 1, maxDamage = 5, attackCooldown = 1.17f, moveSpeed = 0.85f } },
            new EnemyGroupConfig { enemyTypeId = "goblinSword",   count = 0, minSpawnInterval = 1.0f, maxSpawnInterval = 1.5f, stats = new EnemyStatOverride { maxHealth = 30, minDamage = 3, maxDamage = 15, attackCooldown = 0.9f,  moveSpeed = 1.7f } },
            new EnemyGroupConfig { enemyTypeId = "goblinFireball", count = 0, minSpawnInterval = 1.0f, maxSpawnInterval = 1.5f, stats = new EnemyStatOverride { maxHealth = 20, minDamage = 1, maxDamage = 5, attackCooldown = 1.44f, moveSpeed = 0.77f } },
            new EnemyGroupConfig { enemyTypeId = "turtle", count = 0, minSpawnInterval = 1.0f, maxSpawnInterval = 1.5f, stats = new EnemyStatOverride { maxHealth = 75, minDamage = 1, maxDamage = 5, attackCooldown = 1.17f, moveSpeed = 0.6f } },
        } },
        new RoundConfig { enemyGroups = new[] {
            new EnemyGroupConfig { enemyTypeId = "goblin", count = 8,  minSpawnInterval = 0.9f, maxSpawnInterval = 1.4f, stats = new EnemyStatOverride { maxHealth = 40, minDamage = 2, maxDamage = 7, attackCooldown = 0.85f, moveSpeed = 1.8f } },
            new EnemyGroupConfig { enemyTypeId = "snake",  count = 4,  minSpawnInterval = 0.9f, maxSpawnInterval = 1.4f, stats = new EnemyStatOverride { maxHealth = 40, minDamage = 2, maxDamage = 7, attackCooldown = 0.85f, moveSpeed = 1.8f } },
            new EnemyGroupConfig { enemyTypeId = "rat",    count = 5,  minSpawnInterval = 0.9f, maxSpawnInterval = 1.4f, stats = new EnemyStatOverride { maxHealth = 16, minDamage = 1, maxDamage = 2, attackCooldown = 0.72f, moveSpeed = 2.52f } },
            new EnemyGroupConfig { enemyTypeId = "vampire", count = 3, minSpawnInterval = 0.9f, maxSpawnInterval = 1.4f, stats = new EnemyStatOverride { maxHealth = 28, minDamage = 2, maxDamage = 7, attackCooldown = 1.11f, moveSpeed = 0.9f } },
            new EnemyGroupConfig { enemyTypeId = "goblinSword",   count = 0, minSpawnInterval = 0.9f, maxSpawnInterval = 1.4f, stats = new EnemyStatOverride { maxHealth = 40, minDamage = 6, maxDamage = 21, attackCooldown = 0.85f, moveSpeed = 1.8f } },
            new EnemyGroupConfig { enemyTypeId = "goblinFireball", count = 0, minSpawnInterval = 0.9f, maxSpawnInterval = 1.4f, stats = new EnemyStatOverride { maxHealth = 26, minDamage = 2, maxDamage = 7, attackCooldown = 1.36f, moveSpeed = 0.81f } },
            new EnemyGroupConfig { enemyTypeId = "turtle", count = 0, minSpawnInterval = 0.9f, maxSpawnInterval = 1.4f, stats = new EnemyStatOverride { maxHealth = 100, minDamage = 2, maxDamage = 7, attackCooldown = 1.11f, moveSpeed = 0.63f } },
        } },
        new RoundConfig { enemyGroups = new[] {
            new EnemyGroupConfig { enemyTypeId = "goblin", count = 10, minSpawnInterval = 0.8f, maxSpawnInterval = 1.3f, stats = new EnemyStatOverride { maxHealth = 50, minDamage = 2, maxDamage = 9, attackCooldown = 0.8f,  moveSpeed = 1.9f } },
            new EnemyGroupConfig { enemyTypeId = "snake",  count = 5,  minSpawnInterval = 0.8f, maxSpawnInterval = 1.3f, stats = new EnemyStatOverride { maxHealth = 50, minDamage = 2, maxDamage = 9, attackCooldown = 0.8f,  moveSpeed = 1.9f } },
            new EnemyGroupConfig { enemyTypeId = "rat",    count = 6,  minSpawnInterval = 0.8f, maxSpawnInterval = 1.3f, stats = new EnemyStatOverride { maxHealth = 20, minDamage = 1, maxDamage = 3, attackCooldown = 0.68f, moveSpeed = 2.66f } },
            new EnemyGroupConfig { enemyTypeId = "vampire", count = 4, minSpawnInterval = 0.8f, maxSpawnInterval = 1.3f, stats = new EnemyStatOverride { maxHealth = 35, minDamage = 2, maxDamage = 9, attackCooldown = 1.04f, moveSpeed = 0.95f } },
            new EnemyGroupConfig { enemyTypeId = "goblinSword",   count = 0, minSpawnInterval = 0.8f, maxSpawnInterval = 1.3f, stats = new EnemyStatOverride { maxHealth = 50, minDamage = 6, maxDamage = 27, attackCooldown = 0.8f,  moveSpeed = 1.9f } },
            new EnemyGroupConfig { enemyTypeId = "goblinFireball", count = 3, minSpawnInterval = 0.8f, maxSpawnInterval = 1.3f, stats = new EnemyStatOverride { maxHealth = 33, minDamage = 2, maxDamage = 9, attackCooldown = 1.28f, moveSpeed = 0.86f } },
            new EnemyGroupConfig { enemyTypeId = "turtle", count = 0, minSpawnInterval = 0.8f, maxSpawnInterval = 1.3f, stats = new EnemyStatOverride { maxHealth = 125, minDamage = 2, maxDamage = 9, attackCooldown = 1.04f, moveSpeed = 0.67f } },
        } },
        new RoundConfig { enemyGroups = new[] {
            new EnemyGroupConfig { enemyTypeId = "goblin", count = 13, minSpawnInterval = 0.7f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 55, minDamage = 2, maxDamage = 11, attackCooldown = 0.75f, moveSpeed = 2.0f } },
            new EnemyGroupConfig { enemyTypeId = "snake",  count = 6,  minSpawnInterval = 0.7f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 55, minDamage = 2, maxDamage = 11, attackCooldown = 0.75f, moveSpeed = 2.0f } },
            new EnemyGroupConfig { enemyTypeId = "rat",    count = 7,  minSpawnInterval = 0.7f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 22, minDamage = 1, maxDamage = 4, attackCooldown = 0.64f, moveSpeed = 2.8f } },
            new EnemyGroupConfig { enemyTypeId = "vampire", count = 5, minSpawnInterval = 0.7f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 39, minDamage = 2, maxDamage = 11, attackCooldown = 0.98f, moveSpeed = 1.0f } },
            new EnemyGroupConfig { enemyTypeId = "goblinSword",   count = 3, minSpawnInterval = 0.7f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 55, minDamage = 6, maxDamage = 33, attackCooldown = 0.75f, moveSpeed = 2.0f } },
            new EnemyGroupConfig { enemyTypeId = "goblinFireball", count = 4, minSpawnInterval = 0.7f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 36, minDamage = 2, maxDamage = 11, attackCooldown = 1.2f,  moveSpeed = 0.9f } },
            new EnemyGroupConfig { enemyTypeId = "turtle", count = 0, minSpawnInterval = 0.7f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 138, minDamage = 2, maxDamage = 11, attackCooldown = 0.98f, moveSpeed = 0.7f } },
        } },
        new RoundConfig { enemyGroups = new[] {
            new EnemyGroupConfig { enemyTypeId = "goblin", count = 16, minSpawnInterval = 0.6f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 60, minDamage = 3, maxDamage = 13, attackCooldown = 0.7f,  moveSpeed = 2.2f } },
            new EnemyGroupConfig { enemyTypeId = "snake",  count = 7,  minSpawnInterval = 0.6f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 60, minDamage = 3, maxDamage = 13, attackCooldown = 0.7f,  moveSpeed = 2.2f } },
            new EnemyGroupConfig { enemyTypeId = "rat",    count = 8,  minSpawnInterval = 0.6f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 24, minDamage = 2, maxDamage = 5, attackCooldown = 0.6f,  moveSpeed = 3.08f } },
            new EnemyGroupConfig { enemyTypeId = "vampire", count = 6, minSpawnInterval = 0.6f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 42, minDamage = 3, maxDamage = 13, attackCooldown = 0.91f, moveSpeed = 1.1f } },
            new EnemyGroupConfig { enemyTypeId = "goblinSword",   count = 4, minSpawnInterval = 0.6f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 60, minDamage = 9, maxDamage = 39, attackCooldown = 0.7f,  moveSpeed = 2.2f } },
            new EnemyGroupConfig { enemyTypeId = "goblinFireball", count = 5, minSpawnInterval = 0.6f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 39, minDamage = 3, maxDamage = 13, attackCooldown = 1.12f, moveSpeed = 0.99f } },
            new EnemyGroupConfig { enemyTypeId = "turtle", count = 2, minSpawnInterval = 0.6f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 150, minDamage = 3, maxDamage = 13, attackCooldown = 0.91f, moveSpeed = 0.77f } },
        } },
        new RoundConfig { enemyGroups = new[] {
            new EnemyGroupConfig { enemyTypeId = "goblin", count = 19, minSpawnInterval = 0.6f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 65, minDamage = 3, maxDamage = 15, attackCooldown = 0.65f, moveSpeed = 2.4f } },
            new EnemyGroupConfig { enemyTypeId = "snake",  count = 8,  minSpawnInterval = 0.6f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 65, minDamage = 3, maxDamage = 15, attackCooldown = 0.65f, moveSpeed = 2.4f } },
            new EnemyGroupConfig { enemyTypeId = "rat",    count = 9,  minSpawnInterval = 0.6f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 26, minDamage = 2, maxDamage = 5, attackCooldown = 0.55f, moveSpeed = 3.36f } },
            new EnemyGroupConfig { enemyTypeId = "vampire", count = 7, minSpawnInterval = 0.6f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 46, minDamage = 3, maxDamage = 15, attackCooldown = 0.85f, moveSpeed = 1.2f } },
            new EnemyGroupConfig { enemyTypeId = "goblinSword",   count = 5, minSpawnInterval = 0.6f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 65, minDamage = 9, maxDamage = 45, attackCooldown = 0.65f, moveSpeed = 2.4f } },
            new EnemyGroupConfig { enemyTypeId = "goblinFireball", count = 6, minSpawnInterval = 0.6f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 42, minDamage = 3, maxDamage = 15, attackCooldown = 1.04f, moveSpeed = 1.08f } },
            new EnemyGroupConfig { enemyTypeId = "turtle", count = 3, minSpawnInterval = 0.6f, maxSpawnInterval = 2.0f, stats = new EnemyStatOverride { maxHealth = 163, minDamage = 3, maxDamage = 15, attackCooldown = 0.85f, moveSpeed = 0.84f } },
        } },
        new RoundConfig { enemyGroups = new[] {
            new EnemyGroupConfig { enemyTypeId = "goblin", count = 22, minSpawnInterval = 0.5f, maxSpawnInterval = 0.9f, stats = new EnemyStatOverride { maxHealth = 70, minDamage = 3, maxDamage = 18, attackCooldown = 0.6f,  moveSpeed = 2.6f } },
            new EnemyGroupConfig { enemyTypeId = "snake",  count = 9,  minSpawnInterval = 0.5f, maxSpawnInterval = 0.9f, stats = new EnemyStatOverride { maxHealth = 70, minDamage = 3, maxDamage = 18, attackCooldown = 0.6f,  moveSpeed = 2.6f } },
            new EnemyGroupConfig { enemyTypeId = "rat",    count = 10,  minSpawnInterval = 0.5f, maxSpawnInterval = 0.9f, stats = new EnemyStatOverride { maxHealth = 28, minDamage = 2, maxDamage = 6, attackCooldown = 0.51f, moveSpeed = 3.64f } },
            new EnemyGroupConfig { enemyTypeId = "vampire", count = 8, minSpawnInterval = 0.5f, maxSpawnInterval = 0.9f, stats = new EnemyStatOverride { maxHealth = 49, minDamage = 3, maxDamage = 18, attackCooldown = 0.78f, moveSpeed = 1.3f } },
            new EnemyGroupConfig { enemyTypeId = "goblinSword",   count = 6, minSpawnInterval = 0.5f, maxSpawnInterval = 0.9f, stats = new EnemyStatOverride { maxHealth = 70, minDamage = 9, maxDamage = 54, attackCooldown = 0.6f,  moveSpeed = 2.6f } },
            new EnemyGroupConfig { enemyTypeId = "goblinFireball", count = 7, minSpawnInterval = 0.5f, maxSpawnInterval = 0.9f, stats = new EnemyStatOverride { maxHealth = 46, minDamage = 3, maxDamage = 18, attackCooldown = 0.96f, moveSpeed = 1.17f } },
            new EnemyGroupConfig { enemyTypeId = "turtle", count = 4, minSpawnInterval = 0.5f, maxSpawnInterval = 0.9f, stats = new EnemyStatOverride { maxHealth = 175, minDamage = 3, maxDamage = 18, attackCooldown = 0.78f, moveSpeed = 0.91f } },
        } },
        new RoundConfig { enemyGroups = new[] {
            new EnemyGroupConfig { enemyTypeId = "goblin", count = 25, minSpawnInterval = 0.5f, maxSpawnInterval = 0.8f, stats = new EnemyStatOverride { maxHealth = 77, minDamage = 4, maxDamage = 21, attackCooldown = 0.55f, moveSpeed = 2.8f } },
            new EnemyGroupConfig { enemyTypeId = "snake",  count = 10,  minSpawnInterval = 0.5f, maxSpawnInterval = 0.8f, stats = new EnemyStatOverride { maxHealth = 77, minDamage = 4, maxDamage = 21, attackCooldown = 0.55f, moveSpeed = 2.8f } },
            new EnemyGroupConfig { enemyTypeId = "rat",    count = 12,  minSpawnInterval = 0.5f, maxSpawnInterval = 0.8f, stats = new EnemyStatOverride { maxHealth = 31, minDamage = 2, maxDamage = 7, attackCooldown = 0.47f, moveSpeed = 3.92f } },
            new EnemyGroupConfig { enemyTypeId = "vampire", count = 9, minSpawnInterval = 0.5f, maxSpawnInterval = 0.8f, stats = new EnemyStatOverride { maxHealth = 54, minDamage = 4, maxDamage = 21, attackCooldown = 0.72f, moveSpeed = 1.4f } },
            new EnemyGroupConfig { enemyTypeId = "goblinSword",   count = 7, minSpawnInterval = 0.5f, maxSpawnInterval = 0.8f, stats = new EnemyStatOverride { maxHealth = 77, minDamage = 12, maxDamage = 63, attackCooldown = 0.55f, moveSpeed = 2.8f } },
            new EnemyGroupConfig { enemyTypeId = "goblinFireball", count = 8, minSpawnInterval = 0.5f, maxSpawnInterval = 0.8f, stats = new EnemyStatOverride { maxHealth = 50, minDamage = 4, maxDamage = 21, attackCooldown = 0.88f, moveSpeed = 1.26f } },
            new EnemyGroupConfig { enemyTypeId = "turtle", count = 5, minSpawnInterval = 0.5f, maxSpawnInterval = 0.8f, stats = new EnemyStatOverride { maxHealth = 193, minDamage = 4, maxDamage = 21, attackCooldown = 0.72f, moveSpeed = 0.98f } },
        } },
    };

    public RoundEvent OnRoundStarted = new RoundEvent();
    public RoundEvent OnRoundResumed = new RoundEvent();
    public RoundEvent OnRoundCleared = new RoundEvent();
    public UnityEvent OnRoomCleared = new UnityEvent();

    public int CurrentRound { get; private set; } = 1;
    public int TotalRounds => rounds.Length;

    /// <summary>Si la ronda actual salió sorteada como Ronda de Asalto — se
    /// vuelve a tirar el dado cada vez que arranca una ronda (ver
    /// StartRound), no es algo fijo por número de ronda.</summary>
    public bool IsCurrentRoundAssault { get; private set; }

    /// <summary>Usado por LevelExitController (ver SpawnPointObjective) para
    /// frenar el loop de rondas apenas se revela la cámara del jefe final —
    /// no corta la oleada que esté en curso (eso se sentiría injusto, un
    /// enemigo desapareciendo a mitad de camino), solo evita que arranque
    /// una ronda NUEVA una vez que la actual termine de limpiarse sola. Así
    /// la pelea de jefe queda sin una oleada paralela amenazando al Centro
    /// de Energía a espaldas del jugador.</summary>
    public bool RoundsPaused { get; private set; }

    private void Update()
    {
        TickBellPresence();

        if (!isPreparingNextRound) return;

        // Delta escalado: cualquier pausa que use timeScale = 0 detiene el
        // contador. La salud cubre el breve intervalo de muerte/respawn en el
        // que el juego todavía pueda tener timeScale > 0.
        if (RoundsPaused || Time.timeScale <= 0.01f) return;
        bool playerDead = IsPlayerDead();
        if (playerDead && !preparationAcceleratedByAllies) return;

        preparationTimeRemaining = Mathf.Max(0f, preparationTimeRemaining - Time.deltaTime);
        UpdatePreparationCountdown();

        if (preparationTimeRemaining <= 0f)
        {
            if (playerDead)
            {
                if (preparationPanel != null) preparationPanel.SetActive(false);
                if (preparationAcceleratedByAllies) BeginPreparedRound();
            }
            else BeginPreparedRound();
        }
    }

    public void PauseRounds()
    {
        RoundsPaused = true;
    }

    /// <summary>Llamado por LevelExitController cuando el jugador muere al
    /// jefe sin haber podido terminar la pelea, o cuando por lo que sea hay
    /// que devolverle el control al loop normal de rondas — y, desde ahora,
    /// por `SpawnPointObjective.ResetForPunishment` cuando el "castigo" por
    /// perder contra un jefe revive la Grieta que había dejado todo
    /// pausado (ver el comentario de ese método para el bug real que esto
    /// arregla).
    ///
    /// Si YA hay una oleada corriendo (el caso típico al revivir una Grieta
    /// en pleno "reiniciar a varias rondas atrás": esa ronda anterior ya
    /// había arrancado su propia oleada antes de que esto se llamara) no
    /// hace falta arrancar una ronda nueva encima — alcanza con destrabar
    /// `RoundsPaused` y dejar que esa oleada siga su curso normal; cuando
    /// termine, `HandleWaveCleared` ya la va a leer en false y va a avanzar
    /// sola. Forzar un `StartRound` igual en ese caso no duplicaría
    /// enemigos (`WaveManager.StartWave` ya se protege solo), pero SÍ volvía
    /// a tirar el dado de Ronda de Asalto a mitad de una ronda que ya había
    /// arrancado normal, y disparaba `OnRoundStarted` dos veces para la
    /// misma ronda — por eso el chequeo.</summary>
    public void ResumeRounds()
    {
        if (!RoundsPaused) return;

        RoundsPaused = false;

        // Si se pausó el ciclo durante la preparación, reanudarla en el mismo
        // punto en vez de iniciar una horda y saltarse el contador.
        if (isPreparingNextRound) return;

        if (waveManager != null && waveManager.IsWaveActive) return;

        StartRound(CurrentRound, allowAssault: true);
    }

    private IEnumerator Start()
    {
        // EN EL TECHO NO HAY RONDAS. El nivel 0 maneja sus propios enemigos a
        // mano, de a uno y en el momento que el guion del tutorial decide (ver
        // `RooftopEnemies`). Con el bucle de rondas corriendo encima, aparecia
        // la alerta de "RONDA DE ASALTO" en medio del tutorial y, peor, se
        // sumaban enemigos de oleada a un nivel pensado para tres.
        if (TutorialLevel.IsActive)
        {
            enabled = false;
            yield break;
        }

        if (waveManager == null)
        {
            Debug.LogError("RoundManager: falta asignar Wave Manager.", this);
            yield break;
        }

        if (screenBanner == null) screenBanner = FindObjectOfType<AbilityUnlockBanner>();
        playerHealth = FindObjectOfType<PlayerDeathHandler>()?.GetComponent<Health>();
        BuildPreparationPanel();

        while (LevelIntroSequence.BlocksGameplay) yield return null;

        // Arranca el cronómetro del nivel (Item 22, ranking por tiempo) —
        // no hace nada si ya estaba corriendo (un reintento después de morir
        // NO vuelve a pasar por acá, Start() corre una sola vez por carga de
        // escena, así que esto solo importa la primera vez de cada nivel).
        LevelTimer.StartIfNeeded();

        if (GetComponent<LevelTimerDisplay>() == null) gameObject.AddComponent<LevelTimerDisplay>();

        waveManager.OnWaveCleared.AddListener(HandleWaveCleared);

        // SE ARRANCA EN LA RONDA COMPRADA, no en la 1.
        //
        // `PurchasedCheckpointRound` es lo que el jugador pago en "COMPRAR
        // RONDA N" para no tener que repetir rondas que ya gano, y hasta ahora
        // solo lo leia el respawn tras morir (ver `Shop.Continue` →
        // `RestartAtRound`). Arrancar el juego lo ignoraba.
        //
        // O sea que comprar una ronda, salir del juego y volver a entrar
        // devolvia a la ronda 1: el jugador habia pagado por algo que se
        // perdia al cerrar. El dato SI estaba guardado — es un campo de
        // `PlayerProgress`, que el guardado captura entero— pero nadie lo
        // aplicaba.
        //
        // Por defecto vale 1, asi que para quien no compro nada esto no cambia
        // absolutamente nada.
        CurrentRound = Mathf.Clamp(PlayerProgress.PurchasedCheckpointRound, 1, Mathf.Max(1, rounds.Length));

        // La primera ronda que ves en cada intento (arrancar el juego,
        // presionar R, o volver después de morir) nunca es de asalto — el
        // sorteo solo entra cuando avanzás de ronda de verdad, limpiando la
        // anterior (ver HandleWaveCleared). Por eso "allowAssault: false" acá.
        StartRound(CurrentRound, allowAssault: false);
    }

    private void StartRound(int round, bool allowAssault)
    {
        HidePreparationPanel();

        if (round < 1)
        {
            Debug.LogError($"RoundManager: ronda inválida ({round}).", this);
            return;
        }

        // ====================== Y EL PISO CORRE LA TABLA ======================
        //
        // La ronda 1 del piso 2 NO es la ronda 1 de la tabla: es la 5, que es
        // la primera que trae goblins de espada (ver `FloorProgression`). El
        // piso nuevo no puede recibirte con los tres goblins flacos del
        // principio cuando bajaste con un Centro mas y media tienda comprada.
        //
        // `RoundConfigIndex` tambien hace lo que hacia el `Mathf.Min` de
        // antes: acotar el indice a lo que la tabla tenga. Esa red de seguridad
        // no se perdio, se mudo adentro — en el flujo normal nunca se llama
        // aca con un "round" mayor a rounds.Length (HandleWaveCleared corta el
        // loop justo antes de eso, ver mas abajo).
        RoundConfig config = rounds[FloorProgression.RoundConfigIndex(round, rounds.Length)];

        IsCurrentRoundAssault = allowAssault && Random.value < assaultRoundChance;
        waveManager.SetAssaultRound(IsCurrentRoundAssault);

        if (IsCurrentRoundAssault && screenBanner != null)
        {
            // ShowAlert y no Show: la de asalto es la única ronda que cambia
            // a quién atacan los enemigos, y pasaba desapercibida hasta que
            // el jugador veía a los enemigos rojos ya encima de un Centro.
            // La versión "alerta" sale el doble de grande, pegada al borde de
            // arriba y latiendo (ver AbilityUnlockBanner).
            screenBanner.ShowAlert(assaultRoundMessage, assaultRoundDetail);
        }

        waveManager.StartWave(config.enemyGroups);

        OnRoundStarted?.Invoke(round);
    }

    public void RestartAtRound(int round)
    {
        CancelPreparation();
        playerDeathInProgress = false;
        preparationSkippedForRespawn = false;
        waveEndedDuringDeath = false;
        CurrentRound = Mathf.Max(1, round);

        // Volver a un checkpoint después de morir tampoco cuenta como
        // "avanzar de ronda" — misma regla que Start(), nunca de asalto acá.
        StartRound(CurrentRound, allowAssault: false);
    }

    public void ResumeCurrentRound()
    {
        if (playerDeathInProgress)
        {
            bool acceleratedPreparationPending = isPreparingNextRound
                && preparationAcceleratedByAllies && preparationRound == CurrentRound;
            bool startImmediately = !acceleratedPreparationPending
                && (preparationSkippedForRespawn || waveEndedDuringDeath
                    || waveManager == null || !waveManager.IsWaveActive);
            playerDeathInProgress = false;
            preparationSkippedForRespawn = false;
            waveEndedDuringDeath = false;

            if (startImmediately)
            {
                if (waveManager != null && waveManager.IsWaveActive) waveManager.ClearWave();
                StartRound(CurrentRound, allowAssault: false);
                return;
            }

            if (acceleratedPreparationPending)
            {
                if (preparationTimeRemaining <= 0f) BeginPreparedRound();
                else
                {
                    if (preparationPanel != null) preparationPanel.SetActive(true);
                    UpdatePreparationCountdown();
                }
            }
        }

        OnRoundResumed?.Invoke(CurrentRound);
    }

    /// <summary>La muerte no cuenta como una ronda superada. Oculta cualquier
    /// preparación en curso y deja el reinicio inmediato para el reintento.</summary>
    public void NotifyPlayerDeath()
    {
        playerDeathInProgress = true;
        if (isPreparingNextRound)
        {
            if (preparationAcceleratedByAllies)
            {
                // Esta cuenta especial sigue corriendo mientras el jugador
                // reaparece; la horda espera como máximo esos cinco segundos.
                if (preparationPanel != null) preparationPanel.SetActive(false);
            }
            else
            {
                preparationSkippedForRespawn = true;
                CancelPreparation();
            }
        }
    }

    private void HandleWaveCleared()
    {
        // Los enemigos retirados al morir vacían la lista, pero eso no es una
        // victoria de ronda y no debe mostrar el aviso de preparación.
        if (playerDeathInProgress || IsPlayerDead())
        {
            waveEndedDuringDeath = true;
            return;
        }

        OnRoundCleared?.Invoke(CurrentRound);
        PlayerProgress.FurthestClearedRound = Mathf.Max(PlayerProgress.FurthestClearedRound, CurrentRound);

        // GUARDADO AUTOMATICO. Ronda limpia es el unico momento en que el juego
        // esta de verdad quieto: no quedan enemigos, nadie esta cayendo a un
        // hueco, ninguna animacion a medias. Guardar en plena pelea congelaria
        // un estado que al cargarlo no tendria con que seguir.
        //
        // No hace nada si el jugador no eligio ranura: ver `SaveSlots.AutoSave`.
        SaveSlots.AutoSave();

        // Tope real de rondas (a pedido del usuario — antes esto reusaba la
        // última ronda para siempre): si la que se acaba de limpiar es la
        // última configurada a mano (rounds.Length), no arranca ninguna
        // ronda nueva — se queda ahí. LevelExitController escucha el mismo
        // OnRoundCleared de arriba para arrancar la secuencia de jefes
        // justo en ese momento (sin más rondas, no hay más enemigos
        // viniendo, así que forzar la pelea final tiene sentido).
        bool wasLastRound = CurrentRound >= TotalRounds;

        CurrentRound++;

        if (RoundsPaused) return;
        if (wasLastRound) return;

        BeginRoundPreparation(CurrentRound);
    }

    private void BeginRoundPreparation(int nextRound)
    {
        if (RoundsPaused || nextRound > TotalRounds || waveManager == null || waveManager.IsWaveActive)
            return;
        if (isPreparingNextRound && preparationRound == nextRound) return;

        preparationRound = nextRound;
        preparationTimeRemaining = Mathf.Max(0f, betweenRoundPreparationSeconds);
        isPreparingNextRound = true;
        preparationAcceleratedByAllies = false;
        if (preparationHeadlineText != null)
            preparationHeadlineText.text = "LA SIGUIENTE HORDA SE PREPARA";
        if (preparationPanel != null) preparationPanel.SetActive(true);
        UpdatePreparationCountdown();

        if (preparationTimeRemaining <= 0f)
            BeginPreparedRound();
    }

    private void AcceleratePreparationForAllyRiftAttack()
    {
        if (RoundsPaused || waveManager == null || waveManager.IsWaveActive
            || CurrentRound > TotalRounds) return;

        // Si el jugador murió durante la pausa normal entre rondas, la muerte
        // había dejado la ronda lista para arrancar al respawn. Un ataque real
        // de un aliado convierte esa espera en una cuenta de cinco segundos,
        // que corre independientemente del tiempo que tarde el jugador en volver.
        bool pendingPreparationAtRespawn = playerDeathInProgress
            && preparationSkippedForRespawn;
        if (!isPreparingNextRound)
        {
            if (!pendingPreparationAtRespawn) return;
            isPreparingNextRound = true;
            preparationRound = CurrentRound;
            preparationTimeRemaining = AllyRiftAttackPreparationSeconds;
            preparationSkippedForRespawn = false;
            preparationAcceleratedByAllies = true;
        }
        else
        {
            if (preparationRound != CurrentRound) return;
            if (!preparationAcceleratedByAllies)
            {
                preparationAcceleratedByAllies = true;
                preparationTimeRemaining = Mathf.Min(preparationTimeRemaining,
                    AllyRiftAttackPreparationSeconds);
            }
        }

        if (preparationHeadlineText != null)
            preparationHeadlineText.text = "¡ALIADOS ATACAN LA GRIETA!";
        if (preparationPanel != null) preparationPanel.SetActive(true);
        UpdatePreparationCountdown();

        if (!playerDeathInProgress && preparationTimeRemaining <= 0f)
            BeginPreparedRound();
    }

    /// <summary>Entrada compartida por la campana y el vencimiento del reloj.
    /// Cambia el estado antes de iniciar la ronda para que callbacks/reentradas
    /// no puedan generar una segunda horda.</summary>
    private void BeginPreparedRound()
    {
        if (!isPreparingNextRound || preparationRound != CurrentRound || RoundsPaused ||
            waveManager == null || waveManager.IsWaveActive ||
            (IsPlayerDead() && !preparationAcceleratedByAllies))
            return;

        isPreparingNextRound = false;
        preparationTimeRemaining = 0f;
        if (preparationPanel != null) preparationPanel.SetActive(false);

        // El único sorteo de asalto sigue ocurriendo al avanzar una ronda.
        StartRound(CurrentRound, allowAssault: true);
    }

    private void CancelPreparation()
    {
        isPreparingNextRound = false;
        preparationTimeRemaining = 0f;
        preparationAcceleratedByAllies = false;
        if (preparationHeadlineText != null)
            preparationHeadlineText.text = "LA SIGUIENTE HORDA SE PREPARA";
        if (preparationPanel != null) preparationPanel.SetActive(false);
    }

    private void HidePreparationPanel()
    {
        CancelPreparation();
    }

    private bool IsPlayerDead()
    {
        if (playerHealth == null)
            playerHealth = FindObjectOfType<PlayerDeathHandler>()?.GetComponent<Health>();
        return playerHealth != null && playerHealth.CurrentHealth <= 0;
    }

    // ====================== EL AVISO DE RONDA SE CORRE ======================
    //
    // El panel de la próxima ronda va anclado arriba al centro, y los
    // carteles de alerta (`AbilityUnlockBanner`) también. Cuando no hay ronda
    // en curso pero la Grieta ataca —que pasa seguido— los dos aparecían en
    // el mismo lugar, encimados y los dos ilegibles.
    //
    // NO SE ESCONDE, SE APARTA. Las dos cosas importan al mismo tiempo: el
    // cartel dice qué te está por pasar y el panel dice cuánto falta para la
    // horda. Tapar cualquiera de los dos sería elegir por el jugador.
    //
    // Se reusa `AbilityUnlockBanner.CollectScreenRects`, que ya existía para
    // esto mismo: los pedazos del espejo roto lo usan para esconder sus
    // botones debajo de un cartel (ver `MirrorShardBlockers`). Una segunda
    // forma de preguntar "¿hay un cartel y dónde?" terminaría respondiendo
    // distinto el día que los carteles cambien de lugar.

    /// <summary>Dónde descansa el panel cuando no hay nada que esquivar.</summary>
    private const float PreparationRestY = -12f;

    /// <summary>Aire entre el borde de abajo del cartel y el de arriba del
    /// panel.</summary>
    private const float PreparationClearance = 8f;

    /// <summary>A qué velocidad se acomoda, en píxeles por segundo. Se mueve
    /// y no salta: un panel que se teletransporta cuando aparece un cartel
    /// se lee como un parpadeo.</summary>
    private const float PreparationSlideSpeed = 900f;

    private RectTransform preparationRect;
    private readonly List<Rect> alertRects = new List<Rect>();

    /// <summary>Corre el panel hacia abajo si algún cartel le cae encima.
    ///
    /// Va en `LateUpdate` para leer los carteles ya acomodados del cuadro, y
    /// con tiempo SIN escalar porque los carteles salen también con el juego
    /// frenado.</summary>
    private void LateUpdate()
    {
        if (preparationPanel == null || !preparationPanel.activeInHierarchy) return;

        if (preparationRect == null)
            preparationRect = preparationPanel.GetComponent<RectTransform>();

        if (preparationRect == null) return;

        float target = PreparationRestY;

        AbilityUnlockBanner.CollectScreenRects(alertRects);

        for (int i = 0; i < alertRects.Count; i++)
        {
            Rect alert = alertRects[i];

            // Solo estorban los que comparten franja horizontal: un cartel
            // angosto a un costado no tapa nada.
            float panelHalfWidth = preparationRect.sizeDelta.x * 0.5f;
            float panelCenterX = Screen.width * 0.5f + preparationRect.anchoredPosition.x;

            if (alert.xMax < panelCenterX - panelHalfWidth) continue;
            if (alert.xMin > panelCenterX + panelHalfWidth) continue;

            // `anchoredPosition.y` baja en negativo desde el borde de arriba.
            // El Canvas del juego está en píxeles constantes (escala 1), así
            // que una unidad de acá es un píxel de pantalla.
            float needed = -(Screen.height - alert.yMin) - PreparationClearance;

            if (needed < target) target = needed;
        }

        Vector2 position = preparationRect.anchoredPosition;

        position.y = Mathf.MoveTowards(position.y, target,
            PreparationSlideSpeed * Time.unscaledDeltaTime);

        preparationRect.anchoredPosition = position;
    }

    private void BuildPreparationPanel()
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return;

        preparationPanel = new GameObject("RoundPreparationPanel", typeof(RectTransform),
            typeof(Image), typeof(CanvasGroup));
        preparationPanel.transform.SetParent(canvas.transform, false);
        bellGroup = preparationPanel.GetComponent<CanvasGroup>();
        RectTransform panelRect = preparationPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 1f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.anchoredPosition = new Vector2(0f, PreparationRestY);
        preparationRect = panelRect;
        panelRect.sizeDelta = new Vector2(430f, 82f);

        Image panelImage = preparationPanel.GetComponent<Image>();
        panelImage.color = new Color(0.035f, 0.035f, 0.065f, 0.94f);
        panelImage.raycastTarget = false;

        GameObject topAccent = CreatePreparationRect("TopAccent", preparationPanel.transform,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero,
            new Vector2(0f, 3f), new Color(0.85f, 0.2f, 0.18f));
        topAccent.GetComponent<Image>().raycastTarget = false;

        preparationHeadlineText = CreatePreparationText("Headline", preparationPanel.transform,
            "LA SIGUIENTE HORDA SE PREPARA", 18, ScreenBannerFactory.HeadlineColor,
            new Vector2(0f, 0.48f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(8f, 7f), new Vector2(-78f, -7f));
        preparationHeadlineText.fontStyle = FontStyle.Bold;

        preparationCountdownText = CreatePreparationText("Countdown", preparationPanel.transform,
            "ATACA EN 30", 15, ScreenBannerFactory.SubtitleColor,
            new Vector2(0f, 0f), new Vector2(1f, 0.48f), new Vector2(0.5f, 0f),
            new Vector2(8f, 7f), new Vector2(-78f, -7f));

        GameObject bellButtonObject = new GameObject("StartRoundBellButton", typeof(RectTransform), typeof(Image), typeof(Button));
        bellButtonObject.transform.SetParent(preparationPanel.transform, false);
        RectTransform buttonRect = bellButtonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(1f, 0.5f);
        buttonRect.pivot = new Vector2(1f, 0.5f);
        buttonRect.anchoredPosition = new Vector2(-8f, 0f);
        buttonRect.sizeDelta = new Vector2(54f, 54f);

        Image buttonImage = bellButtonObject.GetComponent<Image>();
        buttonImage.color = new Color(0.22f, 0.19f, 0.13f, 1f);

        // ====================== NO PARECIA UN BOTON ======================
        //
        // Era un cuadrito oscuro con una campana adentro, apoyado en un panel
        // del mismo color: no tenia borde, no tenia etiqueta y no se movia.
        // Tres cosas lo arreglan, y son las mismas que ya usa el boton de
        // reparar del espejo (ver `MirrorRepairHud`), porque es el mismo
        // problema — un boton que el jugador tiene que encontrar solo en
        // medio de una pelea.
        Outline bellEdge = bellButtonObject.AddComponent<Outline>();
        bellEdge.effectColor = new Color(1f, 0.78f, 0.24f, 0.95f);
        bellEdge.effectDistance = new Vector2(2f, -2f);
        bellButtonOutline = bellEdge;
        bellButtonRect = buttonRect;

        Button button = bellButtonObject.GetComponent<Button>();
        button.targetGraphic = buttonImage;
        button.onClick.AddListener(RingTheBell);
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.28f, 0.24f, 0.15f, 1f);
        colors.highlightedColor = new Color(0.48f, 0.38f, 0.18f, 1f);
        colors.pressedColor = new Color(0.7f, 0.53f, 0.2f, 1f);
        button.colors = colors;

        bellIconSprite = BellSpriteFactory.Icon;
        GameObject iconObject = new GameObject("BellIcon", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(bellButtonObject.transform, false);
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(34f, 34f);
        Image bellIcon = iconObject.GetComponent<Image>();
        bellIcon.sprite = bellIconSprite;
        bellIcon.color = new Color(1f, 0.83f, 0.35f, 1f);
        bellIcon.raycastTarget = false;

        // La etiqueta: sin ella, una campana sola no dice que hace. Va debajo
        // del boton para no comerle lugar al dibujo.
        CreatePreparationText("BellLabel", bellButtonObject.transform, "ADELANTAR",
            9, new Color(1f, 0.86f, 0.45f, 0.95f),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f),
            new Vector2(-10f, -13f), new Vector2(10f, 0f));

        preparationPanel.SetActive(false);
    }

    private static GameObject CreatePreparationRect(string name, Transform parent,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition,
        Vector2 sizeDelta, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;
        obj.GetComponent<Image>().color = color;
        return obj;
    }

    private static Text CreatePreparationText(string name, Transform parent, string value, int size,
        Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        Text text = obj.GetComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.text = value;
        text.raycastTarget = false;
        return text;
    }

    /// <summary>El clic de la campana: estalla, y despues adelanta la ronda.
    ///
    /// EL ORDEN IMPORTA. `BeginPreparedRound` apaga el panel entero —con el
    /// boton adentro— asi que el estallido tiene que nacer ANTES, y colgado
    /// del Canvas y no del boton (ver `BellBurst.Play`). Asi la ventana
    /// desaparece en el mismo instante del clic y las campanitas se quedan
    /// terminando su animacion sobre la pelea, que es lo pedido.</summary>
    private void RingTheBell()
    {
        BellBurst.Play(bellButtonRect);

        BeginPreparedRound();
    }

    /// <summary>El latido que señala el boton, y el apagado del panel entero
    /// mientras hay un minijuego abierto.
    ///
    /// ====================== SE APAGA CON UN CanvasGroup, NO CON SetActive ======================
    ///
    /// El `activeSelf` del panel lo escriben OCHO lugares distintos de esta
    /// misma clase, cada uno por su motivo (se preparo, se cancelo, murio el
    /// jugador, arrancó la ronda). Un noveno que lo apague desde afuera
    /// perderia la pulseada contra cualquiera de los otros al cuadro
    /// siguiente.
    ///
    /// Con un `CanvasGroup` no hay pulseada: el panel sigue "activo" para
    /// todos ellos y lo unico que cambia es que no se ve ni recibe clics.
    /// Mismo criterio que `AbilitiesHudIconStyler`, que por lo mismo corre su
    /// tira fuera de pantalla en vez de desactivarla.</summary>
    private void TickBellPresence()
    {
        if (preparationPanel == null) return;

        // Recuperarlo del panel vivo evita conservar una referencia a un
        // CanvasGroup que otra rutina haya quitado o que perteneciera a una
        // instancia anterior del panel.
        bellGroup = preparationPanel.GetComponent<CanvasGroup>();
        if (bellGroup == null) bellGroup = preparationPanel.AddComponent<CanvasGroup>();

        // El aviso y la campana se apartan ante cualquier menú/panel de
        // pausa y también mientras hay un libro de contenido abierto.
        bool hidden = FullScreenPanels.AnyOpen || FullScreenPanels.ContentWindowOpen;

        bellGroup.alpha = hidden ? 0f : 1f;
        bellGroup.interactable = !hidden;
        bellGroup.blocksRaycasts = !hidden;

        if (hidden || bellButtonRect == null) return;

        // `unscaledTime` por lo mismo de siempre: el panel se puede mirar con
        // el juego frenado.
        float pulse = 1f + Mathf.Sin(Time.unscaledTime * BellPulseSpeed) * BellPulseAmount;
        bellButtonRect.localScale = Vector3.one * pulse;

        if (bellButtonOutline == null) return;

        float glow = 0.55f + Mathf.Sin(Time.unscaledTime * BellPulseSpeed) * 0.45f;
        bellButtonOutline.effectColor = new Color(1f, 0.78f, 0.24f, glow);
    }

    private void UpdatePreparationCountdown()
    {
        if (preparationCountdownText == null) return;
        int seconds = Mathf.CeilToInt(preparationTimeRemaining);
        preparationCountdownText.text = preparationAcceleratedByAllies
            ? $"RONDA ADELANTADA · {seconds} SEG."
            : $"LA HORDA ATACA EN {seconds}";
    }

    private void OnDestroy()
    {
        if (activeInstance == this) activeInstance = null;
        if (preparationPanel != null) Destroy(preparationPanel);

        // `bellIconSprite` YA NO SE DESTRUYE: ahora es el sprite compartido de
        // `BellSpriteFactory`, y las campanitas del estallido le sobreviven a
        // este componente. Destruirlo aca las dejaba dibujando cuadros
        // blancos.
    }
}
