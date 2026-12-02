using System.Collections;
using UnityEngine;

/// <summary>
/// Teletransporte del jefe "Goblin Espada" (Tier 3, el último y más difícil
/// de los 3 jefes de Grieta, ver SpawnPointObjective/BossTierAssignment) —
/// se agrega por código SOLO a ese jefe, igual que LastStandBoneBurst/
/// GoblinChargeAttack/BossAreaSlam.
///
/// Dos usos del mismo mecanismo (desvanecer, reposicionar, aparecer):
///
/// 1) Esquive reactivo: cuando el jugador lo está apuntando con la flecha
///    cargándose (mismo criterio de "me está apuntando" que el quite
///    lateral del Vampiro, ver GoblinAI.IsPlayerAimingAtMe — duplicado acá
///    porque es privado y este es un componente aparte), en vez de un
///    quite lateral se desvanece y reaparece lejos, en la dirección
///    contraria al jugador.
/// 2) Reposicionamiento agresivo: cada tanto, sin que lo estén apuntando,
///    se desvanece y reaparece cerca del jugador desde otro ángulo — un
///    golpe de área chico y telegrafiado (mismo anillo de aviso que el
///    resto de las habilidades de jefe) en el punto de llegada, para que se
///    sienta impredecible sin ser injusto.
/// </summary>
[RequireComponent(typeof(GoblinAI))]
[RequireComponent(typeof(Health))]
[RequireComponent(typeof(SpriteRenderer))]
public class BossTeleportDodge : MonoBehaviour
{
    [Header("Esquive reactivo (lo están apuntando)")]
    [SerializeField] private float dodgeCooldown = 3.2f;
    [Tooltip("Qué tan alineada tiene que estar la puntería del jugador para contar como \"me está apuntando\". 1 = exacto; 0.85 ≈ 32° de tolerancia.")]
    [SerializeField] [Range(0f, 1f)] private float dodgeAimDot = 0.85f;
    [SerializeField] private float dodgeMaxDistance = 9f;
    [Tooltip("Probabilidad POR SEGUNDO de arrancar el esquive mientras lo apuntan y cargan — a propósito NO es certeza, mismo criterio que el quite del Vampiro.")]
    [SerializeField] private float dodgeChancePerSecond = 2.6f;
    [SerializeField] private float dodgeTeleportMinDistance = 2.5f;
    [SerializeField] private float dodgeTeleportMaxDistance = 4.5f;

    [Header("Reposicionamiento agresivo (sin que lo apunten)")]
    [SerializeField] private float aggressiveCooldown = 8f;
    [SerializeField] private float aggressiveMinTriggerDistance = 3f;
    [SerializeField] private float aggressiveLandMinDistance = 1.3f;
    [SerializeField] private float aggressiveLandMaxDistance = 2.4f;
    [SerializeField] private float arrivalWarningDuration = 0.4f;
    [SerializeField] private float arrivalSlamRadius = 1.6f;
    [SerializeField] private int arrivalMinDamage = 4;
    [SerializeField] private int arrivalMaxDamage = 7;

    [Header("Desvanecer / aparecer")]
    [SerializeField] private float fadeOutDuration = 0.14f;
    [SerializeField] private float fadeInDuration = 0.18f;
    [SerializeField] private Color teleportParticleColor = new Color(0.55f, 0.2f, 0.85f);

    private GoblinAI goblinAI;
    private Health health;
    private SpriteRenderer spriteRenderer;
    private Transform player;
    private Health playerHealth;
    private PlayerAttack playerAttack;

    private float dodgeCooldownTimer;
    private float aggressiveCooldownTimer;
    private bool isBusy;

    private void Awake()
    {
        goblinAI = GetComponent<GoblinAI>();
        health = GetComponent<Health>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerHealth = playerObj.GetComponent<Health>();
            playerAttack = playerObj.GetComponent<PlayerAttack>();
        }

        dodgeCooldownTimer = dodgeCooldown * 0.5f;
        aggressiveCooldownTimer = aggressiveCooldown * 0.5f;
    }

    private void Update()
    {
        if (health.CurrentHealth <= 0 || player == null || isBusy) return;

        // Antes de descontar los relojes, no despues: ver el mismo cambio en
        // `GoblinChargeAttack.UpdateIdle`. Aca pausa los dos, el esquive y el
        // salto agresivo.
        if (!goblinAI.IsAvailableForSpecialAttack) return;

        if (dodgeCooldownTimer > 0f) dodgeCooldownTimer -= Time.deltaTime;
        if (aggressiveCooldownTimer > 0f) aggressiveCooldownTimer -= Time.deltaTime;

        if (dodgeCooldownTimer <= 0f && IsPlayerAimingAtMe() && Random.value < dodgeChancePerSecond * Time.deltaTime)
        {
            StartCoroutine(DodgeTeleportRoutine());
            return;
        }

        if (aggressiveCooldownTimer <= 0f && Vector2.Distance(transform.position, player.position) >= aggressiveMinTriggerDistance)
        {
            StartCoroutine(AggressiveTeleportRoutine());
        }
    }

    private bool IsPlayerAimingAtMe()
    {
        if (playerAttack == null || !playerAttack.IsCharging) return false;

        Vector2 toMe = (Vector2)transform.position - (Vector2)playerAttack.transform.position;
        float distance = toMe.magnitude;
        if (distance > dodgeMaxDistance || distance < 0.01f) return false;

        return Vector2.Dot(toMe / distance, playerAttack.AimDirection) >= dodgeAimDot;
    }

    private IEnumerator DodgeTeleportRoutine()
    {
        isBusy = true;
        goblinAI.SetMovementSuppressed(true);

        yield return FadeAlpha(1f, 0f, fadeOutDuration);
        ArrowFx.Burst(transform.position, 10, teleportParticleColor, 0.1f, 0.3f, 0.2f);

        Vector2 away = (Vector2)transform.position - (Vector2)player.position;
        if (away.sqrMagnitude < 0.0001f) away = Random.insideUnitCircle;
        away.Normalize();

        // Un poco de variación de ángulo, para que no sea siempre un salto
        // perfectamente radial — más "escabullirse" que "rebotar".
        float angleJitter = Random.Range(-35f, 35f);
        Vector2 dir = Quaternion.Euler(0f, 0f, angleJitter) * away;

        float distance = Random.Range(dodgeTeleportMinDistance, dodgeTeleportMaxDistance);
        Vector2 candidate = (Vector2)transform.position + dir * distance;
        Vector2 landingSpot = GridPathfinder.FindNearestWalkable(candidate, goblinAI.ObstacleTilemaps, 6);

        transform.position = new Vector3(landingSpot.x, landingSpot.y, transform.position.z);
        spriteRenderer.flipX = (player.position.x - transform.position.x) > 0f;

        ArrowFx.Burst(transform.position, 10, teleportParticleColor, 0.1f, 0.3f, 0.2f);
        yield return FadeAlpha(0f, 1f, fadeInDuration);

        goblinAI.SetMovementSuppressed(false);
        dodgeCooldownTimer = dodgeCooldown / Mathf.Max(0.05f, goblinAI.ExternalSlowFactor);
        isBusy = false;
    }

    private IEnumerator AggressiveTeleportRoutine()
    {
        isBusy = true;
        goblinAI.SetMovementSuppressed(true);

        yield return FadeAlpha(1f, 0f, fadeOutDuration);
        ArrowFx.Burst(transform.position, 10, teleportParticleColor, 0.1f, 0.3f, 0.2f);

        Vector2 dir = Random.insideUnitCircle.normalized;
        float distance = Random.Range(aggressiveLandMinDistance, aggressiveLandMaxDistance);
        Vector2 candidate = (Vector2)player.position + dir * distance;
        Vector2 landingSpot = GridPathfinder.FindNearestWalkable(candidate, goblinAI.ObstacleTilemaps, 6);

        transform.position = new Vector3(landingSpot.x, landingSpot.y, transform.position.z);
        spriteRenderer.flipX = (player.position.x - transform.position.x) > 0f;

        ArrowFx.Burst(transform.position, 10, teleportParticleColor, 0.1f, 0.3f, 0.2f);
        yield return FadeAlpha(0f, 1f, fadeInDuration);

        yield return ArrivalSlamRoutine();

        goblinAI.SetMovementSuppressed(false);
        aggressiveCooldownTimer = aggressiveCooldown / Mathf.Max(0.05f, goblinAI.ExternalSlowFactor);
        isBusy = false;
    }

    private IEnumerator ArrivalSlamRoutine()
    {
        GameObject warning = CreateWarningRing();
        warning.transform.position = transform.position;

        float t = 0f;
        while (t < arrivalWarningDuration)
        {
            // Mismo criterio que `BossAreaSlam`: congelado durante el aviso, el
            // golpe de llegada no sale. Aca alcanza con cortar la corrutina del
            // golpe — el que la llamo (AggressiveTeleportRoutine) sigue justo
            // despues y se encarga de soltar el movimiento, el cooldown y
            // isBusy.
            if (goblinAI.IsFrozen)
            {
                Destroy(warning);
                yield break;
            }

            t += Time.deltaTime;
            AnimateWarningRing(warning, Mathf.Clamp01(t / arrivalWarningDuration));
            yield return null;
        }

        Destroy(warning);

        Vector2 center = transform.position;
        ArrowFx.Burst(center, 12, teleportParticleColor, 0.16f, 0.3f, arrivalSlamRadius * 0.6f);

        if (playerHealth != null && Vector2.Distance(center, player.position) <= arrivalSlamRadius)
        {
            int damage = Random.Range(arrivalMinDamage, arrivalMaxDamage + 1);
            playerHealth.TakeDamage(damage, center, goblinAI.AttackSourceName, null);
        }
    }

    private IEnumerator FadeAlpha(float from, float to, float duration)
    {
        Color c = spriteRenderer.color;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
            spriteRenderer.color = c;
            yield return null;
        }

        c.a = to;
        spriteRenderer.color = c;
    }

    private GameObject CreateWarningRing()
    {
        GameObject go = new GameObject("BossTeleportWarning");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetRingSprite();
        sr.color = new Color(0.55f, 0.2f, 0.85f, 0.22f);
        sr.sortingOrder = 4;
        go.transform.localScale = Vector3.one * (arrivalSlamRadius * 2f) * 0.35f;
        return go;
    }

    private void AnimateWarningRing(GameObject warning, float frac)
    {
        if (warning == null) return;

        float scale = Mathf.Lerp(arrivalSlamRadius * 0.7f, arrivalSlamRadius * 2f, frac);
        warning.transform.localScale = Vector3.one * scale;

        SpriteRenderer sr = warning.GetComponent<SpriteRenderer>();
        if (sr == null) return;

        float pulse = Mathf.PingPong(frac * Mathf.Lerp(4f, 11f, frac), 1f);
        Color c = sr.color;
        c.a = Mathf.Lerp(0.2f, 0.85f, pulse) * Mathf.Lerp(0.6f, 1f, frac);
        sr.color = c;
    }

    private static Sprite ringSprite;

    private static Sprite GetRingSprite()
    {
        if (ringSprite != null) return ringSprite;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float outerRadius = size / 2f - 2f;
        float innerRadius = outerRadius - 6f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                Color pixel = (dist <= outerRadius && dist >= innerRadius) ? Color.white : new Color(0, 0, 0, 0);
                tex.SetPixel(x, y, pixel);
            }
        }

        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();

        ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return ringSprite;
    }
}
