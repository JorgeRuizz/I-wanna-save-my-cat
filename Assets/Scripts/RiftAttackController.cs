using System.Collections.Generic;
using UnityEngine;

/// <summary>Contrato común de los contraataques de una Grieta.</summary>
public interface IRiftAttack
{
    bool IsRunning { get; }
}

/// <summary>
/// Controla el contraataque, la tensión y la descarga de cada Grieta. El
/// medidor es independiente de la vida. Un golpe mortal nunca dispara una
/// descarga; al llegar a 100, los ataques existentes conservan sus propios
/// telegraphs y validaciones.
/// </summary>
[RequireComponent(typeof(Health))]
public class RiftAttackController : MonoBehaviour
{
    private enum RiftAttackType
    {
        Nieve, Fuego, Meteoritos, Avalancha, Lluvia, Rayos, Tornados, Escarabajos, Serpientes
    }

    private static readonly RiftAttackType[] ClassicAttacks =
    {
        RiftAttackType.Nieve, RiftAttackType.Fuego, RiftAttackType.Meteoritos,
        RiftAttackType.Avalancha, RiftAttackType.Lluvia, RiftAttackType.Rayos,
        RiftAttackType.Tornados, RiftAttackType.Serpientes,
    };
    private static readonly List<RiftAttackController> Controllers = new List<RiftAttackController>();
    private static readonly Dictionary<string, float> TensionByRift = new Dictionary<string, float>();
    private const float ScarabAttackChanceWhenMultipleRifts = 0.45f;

    [Header("Modo existente de pruebas")]
    [SerializeField] private bool testingMode = true;

    [Header("Contraataque normal")]
    [SerializeField, Range(0f, 1f)] private float dangerHealthFraction = 0.7f;
    [SerializeField] private Vector2 cooldownRange = new Vector2(18f, 34f);
    [SerializeField, Range(0f, 1f)] private float attackChanceOnHit = 0.35f;
    [SerializeField, Range(0f, 1f)] private float attackChanceOnHitAtFullTension = 0.9f;

    [Header("Tensión por daño aplicado")]
    [Tooltip("Puntos de tensión por cada 1% de vida máxima perdida, antes del factor de dificultad.")]
    [SerializeField, Min(0f)] private float tensionPerHealthPercent = 3.2f;
    [SerializeField, Min(0f)] private float minimumTensionPerHit = 1.4f;
    [SerializeField, Min(0f)] private float maximumTensionPerHit = 24f;
    [Tooltip("El daño del jugador a un enemigo generado por esta Grieta suma solo esta fracción de la tensión que daría el mismo daño directo al portal.")]
    [SerializeField, Range(0f, 1f)] private float spawnedEnemyDamageTensionMultiplier = 0.25f;
    [Header("Tensión sin daño")]
    [Tooltip("Porcentaje de la tensión actual que pierde por segundo sin recibir daño. A 0.5%, tarda unos 139 segundos en reducirse a la mitad.")]
    [SerializeField, Min(0f)] private float tensionDecayPercentPerSecond = 0.5f;
    [SerializeField] private Vector2 easyTensionMultiplier = new Vector2(0.8f, 1f);
    [SerializeField] private Vector2 normalTensionMultiplier = new Vector2(0.95f, 1.15f);
    [SerializeField] private Vector2 hardTensionMultiplier = new Vector2(1.1f, 1.35f);

    [Header("Escalada por tensión")]
    [SerializeField, Min(1f)] private float easyMaximumRangeMultiplier = 1.2f;
    [SerializeField, Min(1f)] private float normalMaximumRangeMultiplier = 1.35f;
    [SerializeField, Min(1f)] private float hardMaximumRangeMultiplier = 1.5f;
    [SerializeField, Range(0.1f, 1f)] private float cooldownAtFullTension = 0.25f;
    [Tooltip("Con 0% la regla de tensión impide apilar ataques; al aumentar, la grieta puede sostener más ataques simultáneos hasta este límite.")]
    [SerializeField, Range(1, 6)] private int maximumConcurrentAttacks = 4;

    [Header("Barra de tensión")]
    [SerializeField] private Vector2 tensionBarOffset = new Vector2(0f, 1.05f);
    [SerializeField] private Vector2 tensionBarSize = new Vector2(1f, 0.16f);
    [SerializeField] private Color tensionColor = new Color(0.72f, 0.26f, 1f, 1f);
    [SerializeField] private Color tensionBackColor = new Color(0.035f, 0.025f, 0.07f, 0.92f);

    private readonly List<IRiftAttack> activeAttacks = new List<IRiftAttack>(8);
    private Health health;
    private Health playerHealth;
    private string persistentRiftId;
    private int lastObservedHealth;
    private float cooldownRemaining;
    private float tension;
    private float lastTensionDamageTime;
    private bool burstInProgress;
    private Transform tensionBarRoot;
    private Transform tensionFill;

    public float Tension => tension;
    public bool BurstInProgress => burstInProgress;
    private float Tension01 => Mathf.Clamp01(tension / 100f);

    private float CurrentRangeMultiplier
    {
        get
        {
            float max = GameDifficulty.Current == DifficultyLevel.Facil
                ? easyMaximumRangeMultiplier
                : GameDifficulty.Current == DifficultyLevel.Dificil
                    ? hardMaximumRangeMultiplier : normalMaximumRangeMultiplier;
            return Mathf.Lerp(1f, Mathf.Max(1f, max), Tension01);
        }
    }

    /// <summary>La consultan los ataques al empezar para tomar la escala de SU
    /// Grieta; una grieta cargada no modifica los ataques de otra.</summary>
    public static float RangeMultiplierAt(Vector2 riftPosition)
    {
        for (int i = Controllers.Count - 1; i >= 0; i--)
        {
            RiftAttackController controller = Controllers[i];
            if (controller == null)
            {
                Controllers.RemoveAt(i);
                continue;
            }
            if (((Vector2)controller.transform.position - riftPosition).sqrMagnitude <= 0.04f)
                return controller.CurrentRangeMultiplier;
        }
        return 1f;
    }

    private void Awake()
    {
        health = GetComponent<Health>();
        if (health != null)
        {
            lastObservedHealth = health.CurrentHealth;
            health.OnDamaged.AddListener(HandleDamaged);
            health.OnHealthChanged.AddListener(ObserveHealingOrRestore);
        }
        if (!Controllers.Contains(this)) Controllers.Add(this);
        BuildTensionBar();
        RefreshTensionBar();
    }

    private void Start()
    {
        SpawnPointObjective rift = GetComponent<SpawnPointObjective>();
        persistentRiftId = rift != null && !string.IsNullOrEmpty(rift.LockProgressId)
            ? rift.LockProgressId
            : LevelScopedId.For("rift:" + Mathf.RoundToInt(transform.position.x)
                + ":" + Mathf.RoundToInt(transform.position.y));

        float saved;
        if (TensionByRift.TryGetValue(persistentRiftId, out saved))
        {
            tension = Mathf.Clamp(saved, 0f, 100f);
            RefreshTensionBar();
        }
        lastTensionDamageTime = Time.time;

        GameObject playerObject = GameObject.FindWithTag("Player");
        playerHealth = playerObject != null ? playerObject.GetComponent<Health>() : null;
    }

    private void OnDestroy()
    {
        Controllers.Remove(this);
        if (health != null)
        {
            health.OnDamaged.RemoveListener(HandleDamaged);
            health.OnHealthChanged.RemoveListener(ObserveHealingOrRestore);
        }
        for (int i = activeAttacks.Count - 1; i >= 0; i--)
        {
            MonoBehaviour behaviour = activeAttacks[i] as MonoBehaviour;
            if (behaviour != null) Destroy(behaviour.gameObject);
        }
        activeAttacks.Clear();
        if (health != null && health.CurrentHealth <= 0)
            ClearPersistentTension();
    }

    private void ObserveHealingOrRestore(int current, int max)
    {
        // Health.OnHealthChanged corre antes de OnDamaged. En un golpe no se
        // adelanta la referencia; sí se actualiza al curar o revivir.
        if (current >= lastObservedHealth) lastObservedHealth = current;
    }

    private void Update()
    {
        if (cooldownRemaining > 0f) cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);
        PruneAttacks();

        if (health == null || health.CurrentHealth <= 0)
        {
            if (tensionBarRoot != null) tensionBarRoot.gameObject.SetActive(false);
            CancelActiveAttacks();
            return;
        }
        if (tensionBarRoot != null && !tensionBarRoot.gameObject.activeSelf)
            tensionBarRoot.gameObject.SetActive(true);

        // ====================== LA MUERTE NO BORRA LO QUE YA SALIO ======================
        //
        // Antes acá se llamaba a `CancelActiveAttacks()`, que DESTRUYE cada
        // ataque en vuelo. El resultado era que al morir el jugador la marea
        // de escarabajos y la parvada se esfumaban en el aire, sin lógica ni
        // continuidad: el nivel volvía limpio de cosas que estaban a mitad de
        // camino.
        //
        // Ahora solo se deja de LANZAR. Lo que ya está recorriendo el piso se
        // queda donde está: se congela solo con la pausa, porque todo ese
        // movimiento va por `Time.deltaTime` y el Game Over frena el reloj, y
        // al reaparecer retoma su ruta desde el mismo punto.
        //
        // Los otros `CancelActiveAttacks()` de este archivo SIGUEN
        // destruyendo, y tienen que hacerlo: ahí la que murió es la Grieta
        // que los escupió, y un ataque sin dueño sí es un huérfano.
        //
        // Solo "Empezar de nuevo" los borra, porque recarga la escena entera.
        if (playerHealth != null && playerHealth.CurrentHealth <= 0)
        {
            return;
        }

        DecayTensionWhileUndamaged();

        if (tension >= 100f && !burstInProgress)
        {
            BeginFullBurst();
            // Si no había ningún ataque válido que pudiera arrancar, espera
            // un momento antes de volver a intentar la descarga completa.
            if (tension >= 100f) cooldownRemaining = Mathf.Max(cooldownRemaining, 1f);
            return;
        }

        // La tensión también mantiene viva la ofensiva cuando nadie vuelve a
        // golpear el portal. Su nivel acorta el enfriamiento; al agotarse, la
        // Grieta deja de iniciar ataques por esta ruta.
        if (tension <= 0f || burstInProgress || cooldownRemaining > 0f
            || activeAttacks.Count >= maximumConcurrentAttacks) return;

        SpawnPointObjective destination;
        RiftAttackType type = PickAttack(out destination);
        bool started = LaunchAttack(type, destination);
        if (!started) started = LaunchAttack(PickClassicAttack(), null);
        if (started) SetNextCooldown();
        else cooldownRemaining = 1f;
    }

    private void HandleDamaged(int amount, Vector2 sourcePosition)
    {
        if (health == null) return;
        int current = health.CurrentHealth;
        int appliedDamage = Mathf.Min(Mathf.Max(0, amount), Mathf.Max(0, lastObservedHealth - current));
        lastObservedHealth = current;

        // El golpe mortal resuelve la destrucción; no descarga sobre una
        // Grieta que ya llegó a cero.
        if (current <= 0)
        {
            ClearPersistentTension();
            tension = 0f;
            CancelActiveAttacks();
            return;
        }
        if (appliedDamage <= 0) return;

        PruneAttacks();
        if (!burstInProgress)
        {
            AddTension(appliedDamage);
            if (tension >= 100f)
            {
                BeginFullBurst();
                return;
            }
        }

        if (burstInProgress || activeAttacks.Count >= maximumConcurrentAttacks) return;
        if (activeAttacks.Count > 0 && Random.value > Tension01) return;

        if (!testingMode)
        {
            if (cooldownRemaining > 0f || !IsInDanger()) return;
            float tensionAttackChance = Mathf.Lerp(attackChanceOnHit,
                attackChanceOnHitAtFullTension, Tension01);
            if (Random.value > tensionAttackChance) return;
        }

        SpawnPointObjective destination;
        RiftAttackType type = PickAttack(out destination);
        bool started = LaunchAttack(type, destination);
        if (!started)
            started = LaunchAttack(PickClassicAttack(), null);
        if (started) SetNextCooldown();
    }

    private void AddTension(int appliedDamage, float contributionMultiplier = 1f)
    {
        if (health == null || health.MaxHealth <= 0) return;
        float lostPercent = appliedDamage * 100f / health.MaxHealth;
        Vector2 range = GameDifficulty.Current == DifficultyLevel.Facil
            ? easyTensionMultiplier
            : GameDifficulty.Current == DifficultyLevel.Dificil
                ? hardTensionMultiplier : normalTensionMultiplier;
        // Una sola tirada por impacto, compartida por toda la ganancia.
        float difficultyRoll = Random.Range(range.x, range.y);
        float gain = Mathf.Clamp(lostPercent * tensionPerHealthPercent * difficultyRoll,
            minimumTensionPerHit, maximumTensionPerHit)
            * Mathf.Clamp01(contributionMultiplier);
        if (gain <= 0f) return;
        tension = Mathf.Clamp(tension + gain, 0f, 100f);
        lastTensionDamageTime = Time.time;
        SavePersistentTension();
        RefreshTensionBar();
    }

    private void DecayTensionWhileUndamaged()
    {
        if (tension <= 0f || tensionDecayPercentPerSecond <= 0f
            || Time.time <= lastTensionDamageTime) return;

        float decayFraction = Mathf.Clamp01(tensionDecayPercentPerSecond * 0.01f * Time.deltaTime);
        float next = tension * (1f - decayFraction);
        if (next <= 0.05f) next = 0f;
        if (Mathf.Approximately(next, tension)) return;

        tension = next;
        SavePersistentTension();
        RefreshTensionBar();
    }

    /// <summary>El jugador también puede cargar esta Grieta dañando a un
    /// enemigo que ella generó. Ese aporte es menor que golpear el portal y no
    /// dispara los contraataques normales por cada golpe; solo puede iniciar
    /// la descarga completa al llenar el medidor.</summary>
    public void RegisterSpawnedEnemyDamage(int appliedDamage)
    {
        if (appliedDamage <= 0 || health == null || health.CurrentHealth <= 0
            || burstInProgress || spawnedEnemyDamageTensionMultiplier <= 0f) return;

        AddTension(appliedDamage, spawnedEnemyDamageTensionMultiplier);
        if (tension >= 100f) BeginFullBurst();
    }

    private void BeginFullBurst()
    {
        if (burstInProgress || health == null || health.CurrentHealth <= 0) return;
        burstInProgress = true;
        PruneAttacks();

        int accepted = 0;
        for (int i = 0; i < ClassicAttacks.Length; i++)
            if (LaunchAttack(ClassicAttacks[i], null)) accepted++;

        SpawnPointObjective source;
        SpawnPointObjective destination;
        if (TryPickScarabPair(out source, out destination)
            && LaunchAttack(RiftAttackType.Escarabajos, destination, source))
            accepted++;

        // La política por defecto del plan: volver a cero tras aceptar la
        // descarga completa. Si ningún ataque pudo arrancar, se conserva al
        // máximo para reintentar con el próximo evento válido.
        if (accepted > 0)
        {
            tension = 0f;
            SavePersistentTension();
            RefreshTensionBar();
            cooldownRemaining = Random.Range(cooldownRange.x, cooldownRange.y)
                * cooldownAtFullTension;
        }
        else burstInProgress = false;
    }

    private void SavePersistentTension()
    {
        if (!string.IsNullOrEmpty(persistentRiftId))
            TensionByRift[persistentRiftId] = Mathf.Clamp(tension, 0f, 100f);
    }

    private void ClearPersistentTension()
    {
        if (!string.IsNullOrEmpty(persistentRiftId))
            TensionByRift.Remove(persistentRiftId);
    }

    public static void ExportTensionState(out string[] ids, out float[] values)
    {
        ids = new string[TensionByRift.Count];
        values = new float[TensionByRift.Count];
        int index = 0;
        foreach (KeyValuePair<string, float> entry in TensionByRift)
        {
            ids[index] = entry.Key;
            values[index] = Mathf.Clamp(entry.Value, 0f, 100f);
            index++;
        }
    }

    public static void ImportTensionState(string[] ids, float[] values)
    {
        TensionByRift.Clear();
        if (ids != null && values != null)
        {
            int count = Mathf.Min(ids.Length, values.Length);
            for (int i = 0; i < count; i++)
            {
                if (string.IsNullOrEmpty(ids[i])) continue;
                TensionByRift[ids[i]] = Mathf.Clamp(values[i], 0f, 100f);
            }
        }

        // Normalmente Restore ocurre antes de recargar la escena, pero si una
        // herramienta carga datos sin reconstruirla, sincroniza también los
        // controladores que ya existen.
        for (int i = 0; i < Controllers.Count; i++)
        {
            RiftAttackController controller = Controllers[i];
            if (controller == null || string.IsNullOrEmpty(controller.persistentRiftId)) continue;
            float saved;
            controller.tension = TensionByRift.TryGetValue(controller.persistentRiftId, out saved)
                ? Mathf.Clamp(saved, 0f, 100f) : 0f;
            controller.RefreshTensionBar();
        }
    }

    public static void ResetTensionState()
    {
        TensionByRift.Clear();
        for (int i = 0; i < Controllers.Count; i++)
        {
            RiftAttackController controller = Controllers[i];
            if (controller == null) continue;
            controller.tension = 0f;
            controller.CancelActiveAttacks();
            controller.RefreshTensionBar();
        }
    }

    private void SetNextCooldown()
    {
        float baseCooldown = Random.Range(cooldownRange.x, cooldownRange.y);
        cooldownRemaining = baseCooldown * Mathf.Lerp(1f, cooldownAtFullTension, Tension01);
    }

    private void PruneAttacks()
    {
        for (int i = activeAttacks.Count - 1; i >= 0; i--)
        {
            MonoBehaviour behaviour = activeAttacks[i] as MonoBehaviour;
            if (behaviour == null || !activeAttacks[i].IsRunning)
                activeAttacks.RemoveAt(i);
        }
        if (activeAttacks.Count == 0) burstInProgress = false;
    }

    private void CancelActiveAttacks()
    {
        for (int i = activeAttacks.Count - 1; i >= 0; i--)
        {
            MonoBehaviour behaviour = activeAttacks[i] as MonoBehaviour;
            if (behaviour != null) Destroy(behaviour.gameObject);
        }
        activeAttacks.Clear();
        burstInProgress = false;
    }

    private bool IsInDanger()
    {
        return health != null && health.MaxHealth > 0
            && (float)health.CurrentHealth / health.MaxHealth <= dangerHealthFraction;
    }

    private RiftAttackType PickAttack(out SpawnPointObjective destination)
    {
        destination = null;
        if (Random.value < ScarabAttackChanceWhenMultipleRifts)
        {
            SpawnPointObjective source;
            if (TryPickScarabPair(out source, out destination))
                return RiftAttackType.Escarabajos;
        }
        return PickClassicAttack();
    }

    private bool TryPickScarabPair(out SpawnPointObjective source, out SpawnPointObjective destination)
    {
        source = GetComponent<SpawnPointObjective>();
        destination = null;
        SpawnPointObjective[] rifts = FindObjectsOfType<SpawnPointObjective>();
        int aliveCount = 0;
        int eligibleCount = 0;
        for (int i = 0; i < rifts.Length; i++)
        {
            SpawnPointObjective rift = rifts[i];
            if (rift == null || !rift.IsAlive) continue;
            aliveCount++;
            if (rift != source) eligibleCount++;
        }
        if ((aliveCount != 2 && aliveCount != 3) || eligibleCount == 0) return false;

        int choice = Random.Range(0, eligibleCount);
        for (int i = 0; i < rifts.Length; i++)
        {
            SpawnPointObjective rift = rifts[i];
            if (rift == null || rift == source || !rift.IsAlive) continue;
            if (choice-- == 0)
            {
                destination = rift;
                return true;
            }
        }
        return false;
    }

    private static RiftAttackType PickClassicAttack()
    {
        return ClassicAttacks[Random.Range(0, ClassicAttacks.Length)];
    }

    private bool LaunchAttack(RiftAttackType type, SpawnPointObjective destination,
        SpawnPointObjective explicitSource = null)
    {
        IRiftAttack attack = null;
        Vector3 origin = transform.position;
        float tension01 = Tension01;
        switch (type)
        {
            case RiftAttackType.Nieve: attack = SnowstormAttack.Launch(origin, tension01); break;
            case RiftAttackType.Fuego: attack = FirestormAttack.Launch(origin, tension01); break;
            case RiftAttackType.Meteoritos: attack = MeteorStormAttack.Launch(origin, tension01); break;
            case RiftAttackType.Avalancha: attack = AvalancheAttack.Launch(origin, tension01); break;
            case RiftAttackType.Lluvia: attack = RainstormAttack.Launch(origin, tension01); break;
            case RiftAttackType.Rayos: attack = RiftBoltAttack.Launch(origin, tension01); break;
            case RiftAttackType.Tornados: attack = RiftTornadoAttack.Launch(origin, tension01); break;
            case RiftAttackType.Serpientes:
                attack = RiftSnakeRainAttack.Launch(GetComponent<SpawnPointObjective>(), tension01);
                break;
            case RiftAttackType.Escarabajos:
                SpawnPointObjective source = explicitSource != null
                    ? explicitSource : GetComponent<SpawnPointObjective>();
                if (source != null && destination != null)
                    attack = RiftScarabSwarm.Launch(source, destination);
                break;
        }

        MonoBehaviour behaviour = attack as MonoBehaviour;
        if (behaviour == null) return false;
        activeAttacks.Add(attack);
        return true;
    }

    /// <summary>El primer ataque de toda partida: la Avalancha, lanzada
    /// mientras la camara presenta el nivel.
    ///
    /// ====================== POR QUE FORZADA Y NO SORTEADA ======================
    ///
    /// Esto ya pasaba, pero de casualidad y casi nunca. Para que la Grieta
    /// ataque sola hace falta tension —o sea, una partida reanudada, nunca
    /// una nueva— y ademas el ataque sale de un sorteo: 45% de que sean
    /// Escarabajos y, si no, uno entre siete clasicos. La Avalancha caia
    /// bastante abajo de una vez cada veinte arranques.
    ///
    /// Y es la unica que vale la pena ahi. La nube se pega al borde de arriba
    /// de la camara (ver `AvalancheAttack.PositionCloud`), asi que mientras
    /// el recorrido viaja de Grieta en Grieta la nube lo PERSIGUE. Las otras
    /// seis caen en un punto fijo y la camara las deja atras en un segundo.
    ///
    /// Por eso se fuerza, y por eso se fuerza ESTA.
    ///
    /// ====================== Y POR QUE PASA POR ACA ======================
    ///
    /// Podria llamarse `AvalancheAttack.Launch` directo desde la
    /// presentacion, pero entonces el ataque no quedaria anotado en
    /// `activeAttacks` ni dejaria enfriamiento: la Grieta lo ignoraria para
    /// su tope de ataques simultaneos y, en una partida reanudada con
    /// tension, podria largar otro encima en el mismo segundo.</summary>
    public bool LaunchIntroAvalanche()
    {
        if (health != null && health.CurrentHealth <= 0) return false;
        if (!LaunchAttack(RiftAttackType.Avalancha, null)) return false;

        SetNextCooldown();
        return true;
    }

    private void BuildTensionBar()
    {
        Vector3 lossy = transform.lossyScale;
        float sx = Mathf.Abs(lossy.x) > 0.0001f ? lossy.x : 1f;
        float sy = Mathf.Abs(lossy.y) > 0.0001f ? lossy.y : 1f;

        GameObject root = new GameObject("BarraDeTension");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = new Vector3(tensionBarOffset.x / sx,
            tensionBarOffset.y / sy, -2.1f);
        root.transform.localScale = new Vector3(1f / sx, 1f / sy, 1f);
        tensionBarRoot = root.transform;

        GameObject back = new GameObject("FondoTension");
        back.transform.SetParent(root.transform, false);
        back.transform.localScale = new Vector3(tensionBarSize.x, tensionBarSize.y, 1f);
        SpriteRenderer backRenderer = back.AddComponent<SpriteRenderer>();
        backRenderer.sprite = PixelSprite;
        backRenderer.color = tensionBackColor;
        backRenderer.sortingOrder = 12;

        GameObject fill = new GameObject("RellenoTension");
        fill.transform.SetParent(root.transform, false);
        SpriteRenderer fillRenderer = fill.AddComponent<SpriteRenderer>();
        fillRenderer.sprite = PixelSprite;
        fillRenderer.color = tensionColor;
        fillRenderer.sortingOrder = 13;
        tensionFill = fill.transform;

        // El demonio morado, el mismo que marca la tensión del jugador
        // cuando se le rompe el Lazo: dos barras apiladas que solo se
        // distinguen por el color no dicen qué miden.
        //
        // Cuelga de la RAIZ y no del relleno — el relleno se reescala cuadro
        // a cuadro y se llevaría el ícono estirado con él.
        BarIcon.Attach(root.transform, MoodIconFactory.Demon, tensionBarSize, 14);
    }

    private void RefreshTensionBar()
    {
        if (tensionFill == null) return;
        float fraction = Mathf.Clamp01(tension / 100f);
        tensionFill.localScale = new Vector3(tensionBarSize.x * fraction,
            tensionBarSize.y, 1f);
        tensionFill.localPosition = new Vector3(
            -tensionBarSize.x * 0.5f + tensionBarSize.x * fraction * 0.5f,
            0f, -0.01f);
    }

    private static Sprite pixelSprite;
    private static Sprite PixelSprite
    {
        get
        {
            if (pixelSprite != null) return pixelSprite;
            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            pixelSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f), 1f);
            return pixelSprite;
        }
    }
}
