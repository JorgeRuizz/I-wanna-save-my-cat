using UnityEngine;

/// <summary>
/// Cuenta impactos de fuego realmente recibidos por el jugador y concede una
/// ventana breve para salir de las llamas. Solo filtra las rutas que llaman
/// explícitamente a TryTakeFireDamage; el daño normal y el fuego mágico/lava
/// conservan sus propias reglas.
/// </summary>
public sealed class PlayerFireDamageProtection : MonoBehaviour
{
    private const float HitStreakTimeout = 1f;
    private const float ContactParticleInterval = 0.2f;
    private static readonly Color BurnParticleColor = new Color(1f, 0.22f, 0.08f, 1f);

    private Health health;
    private PlayerController player;
    private HitFeedback hitFeedback;
    private int consecutiveFireHits;
    private float timeSinceFireHit;
    private float immunityRemaining;
    private float particleTimer;
    private bool touchingNormalFire;

    public bool IsImmuneToFire => immunityRemaining > 0f;

    public static PlayerFireDamageProtection Ensure(GameObject playerObject)
    {
        if (playerObject == null) return null;
        PlayerFireDamageProtection protection = playerObject.GetComponent<PlayerFireDamageProtection>();
        return protection != null ? protection : playerObject.AddComponent<PlayerFireDamageProtection>();
    }

    /// <summary>Única entrada para los daños clasificados como fuego. Los
    /// objetivos que no sean el jugador conservan exactamente Health.</summary>
    public static bool TryTakeFireDamage(Health target, int amount, Vector2 sourcePosition,
        string sourceName = null, Sprite sourceSprite = null, bool isCrit = false, bool playHitSound = true)
    {
        if (target == null) return false;

        PlayerController player = target.GetComponent<PlayerController>();
        if (player == null) player = target.GetComponentInParent<PlayerController>();
        if (player == null)
            return target.TryTakeDamage(amount, sourcePosition, sourceName, sourceSprite, isCrit, playHitSound);

        PlayerFireDamageProtection protection = Ensure(player.gameObject);
        if (protection != null && protection.IsImmuneToFire) return false;

        bool accepted = target.TryTakeDamage(amount, sourcePosition, sourceName, sourceSprite, isCrit, playHitSound);
        if (accepted && protection != null) protection.RegisterAcceptedFireHit();
        return accepted;
    }

    public static bool IsImmune(PlayerController target)
    {
        if (target == null) return false;
        PlayerFireDamageProtection protection = target.GetComponent<PlayerFireDamageProtection>();
        return protection != null && protection.IsImmuneToFire;
    }

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        health = GetComponent<Health>();
        hitFeedback = GetComponent<HitFeedback>();
    }

    private void OnEnable()
    {
        if (health == null) health = GetComponent<Health>();
        if (health != null && health.OnDied != null) health.OnDied.AddListener(ResetProtection);
    }

    private void OnDisable()
    {
        if (health != null && health.OnDied != null) health.OnDied.RemoveListener(ResetProtection);
        ResetProtection();
    }

    private void Update()
    {
        if (health == null || health.CurrentHealth <= 0)
        {
            ResetProtection();
            return;
        }

        // Los timers, el contacto y el efecto visual conservan su estado
        // durante pausas; no se genera feedback ni se reinicia una racha ahí.
        if (Time.timeScale <= 0.001f) return;

        float delta = Time.deltaTime;
        if (immunityRemaining > 0f)
            immunityRemaining = Mathf.Max(0f, immunityRemaining - delta);

        if (consecutiveFireHits > 0)
        {
            timeSinceFireHit += delta;
            if (timeSinceFireHit >= HitStreakTimeout)
                ResetStreak();
        }

        bool touching = FirePatch.PlayerOverlapsNormalFire(player);
        if (touchingNormalFire && !touching)
            ResetStreak();

        touchingNormalFire = touching;
        if (hitFeedback != null) hitFeedback.SetFireContact(touching);

        if (touching)
        {
            particleTimer -= delta;
            if (particleTimer <= 0f)
            {
                particleTimer = ContactParticleInterval;
                ArrowFx.Burst(transform.position + Vector3.up * 0.18f, 2,
                    BurnParticleColor, 0.07f, 0.2f, 0.12f);
            }
        }
        else
        {
            particleTimer = 0f;
        }
    }

    private void RegisterAcceptedFireHit()
    {
        if (IsImmuneToFire || health == null || health.CurrentHealth <= 0) return;

        timeSinceFireHit = 0f;
        consecutiveFireHits++;

        int requiredHits;
        float immunityDuration;
        switch (GameDifficulty.Current)
        {
            case DifficultyLevel.Facil:
                requiredHits = 3;
                immunityDuration = 3f;
                break;
            case DifficultyLevel.Dificil:
                requiredHits = 5;
                immunityDuration = 1f;
                break;
            default:
                requiredHits = 4;
                immunityDuration = 2f;
                break;
        }

        if (consecutiveFireHits < requiredHits) return;

        consecutiveFireHits = 0;
        timeSinceFireHit = 0f;
        immunityRemaining = immunityDuration;
    }

    private void ResetStreak()
    {
        consecutiveFireHits = 0;
        timeSinceFireHit = 0f;
    }

    private void ResetProtection()
    {
        ResetStreak();
        immunityRemaining = 0f;
        touchingNormalFire = false;
        particleTimer = 0f;
        if (hitFeedback == null) hitFeedback = GetComponent<HitFeedback>();
        if (hitFeedback != null) hitFeedback.SetFireContact(false);
    }
}
