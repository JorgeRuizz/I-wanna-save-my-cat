using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Habilidad especial ACTIVA "Dash" — tecla propia, cooldown corto (3s por
/// defecto) pero usos infinitos. Al activarla, el jugador avanza muy rápido
/// en la dirección hacia la que está mirando (misma
/// `PlayerController.FacingDirection` que ya usan las Dagas Arrojadizas) y
/// es completamente invencible mientras dura el impulso — se siente como
/// una teletransportación corta, no un simple empujón.
///
/// El movimiento en sí lo maneja `PlayerController.StartDash(...)` (tiene
/// más prioridad que el knockback, así que nada lo interrumpe a mitad de
/// camino), y la invencibilidad es literal: `Health.IsInvulnerable = true`
/// durante todo el impulso, así que cualquier golpe que te tocarían en ese
/// instante simplemente no pasa nada.
///
/// El "efecto de dash" es una estela de siluetas fantasma — copias
/// translúcidas del sprite actual del jugador, dejadas atrás a medida que
/// avanza, que se desvanecen solas.
/// </summary>
public class DashAbility : MonoBehaviour
{
    [Header("Activación (tecla propia, cooldown, usos infinitos)")]
    [SerializeField] private KeyCode activationKey = KeyCode.Space;
    [SerializeField] private float cooldown = 3f;

    [Header("Impulso (qué tan lejos y en cuánto tiempo)")]
    [SerializeField] private float dashDistance = 3.5f;
    [SerializeField] private float dashDuration = 0.18f;

    [Header("Estela fantasma (copias del sprite del jugador, desvaneciéndose)")]
    [SerializeField] private int ghostCount = 5;
    [SerializeField] private Color ghostColor = new Color(0.7f, 0.9f, 1f, 0.5f);
    [SerializeField] private float ghostFadeDuration = 0.25f;

    [Header("Indicador en el HUD (ícono siempre visible una vez desbloqueada + barra de cooldown, ambos opcionales)")]
    [SerializeField] private GameObject dashHudRow;
    [SerializeField] private Image cooldownFillImage;

    [Header("Referencias (se autocompletan solas si las dejás en None)")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Health health;

    private float cooldownTimer;

    private void Awake()
    {
        if (playerController == null) playerController = GetComponent<PlayerController>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (health == null) health = GetComponent<Health>();
    }

    private void Update()
    {
        bool unlocked = PlayerProgress.DashUnlocked;
        if (dashHudRow != null) dashHudRow.SetActive(unlocked);
        if (!unlocked) return;

        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

        if (cooldownFillImage != null)
        {
            // Igual que las demás activas: llena (100%) = lista, vacía (0%) = recién usada.
            cooldownFillImage.fillAmount = cooldown > 0f ? Mathf.Clamp01(1f - cooldownTimer / cooldown) : 1f;
        }

        if (PlayerInputLock.Allows && Input.GetKeyDown(activationKey))
        {
            TryActivate();
        }
    }

    /// <summary>Dispara el dash si no está en cooldown — llamado tanto por
    /// la tecla (Update) como por un posible clic en el ícono del HUD.</summary>
    public void TryActivate()
    {
        if (!PlayerProgress.DashUnlocked || cooldownTimer > 0f) return;
        if (playerController != null && playerController.IsDashing) return;

        Vector2 dir = playerController != null ? playerController.FacingDirection : Vector2.down;
        dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.down;

        cooldownTimer = cooldown;
        StartCoroutine(DashRoutine(dir));
    }

    private IEnumerator DashRoutine(Vector2 dir)
    {
        Vector2 velocity = dir * (dashDistance / dashDuration);

        if (playerController != null)
        {
            playerController.StartDash(velocity, dashDuration);
            playerController.SetFacingOverride(dir);
        }

        if (health != null) health.IsInvulnerable = true;

        float ghostInterval = ghostCount > 0 ? dashDuration / ghostCount : dashDuration;
        float t = 0f;
        float nextGhostTime = 0f;

        while (t < dashDuration)
        {
            t += Time.deltaTime;

            if (t >= nextGhostTime)
            {
                SpawnGhost();
                nextGhostTime += ghostInterval;
            }

            yield return null;
        }

        if (health != null) health.IsInvulnerable = false;
        if (playerController != null) playerController.SetFacingOverride(null);
    }

    private void SpawnGhost()
    {
        if (spriteRenderer == null || spriteRenderer.sprite == null) return;

        GameObject go = new GameObject("DashGhost");
        go.transform.position = transform.position;
        go.transform.rotation = transform.rotation;
        go.transform.localScale = transform.localScale;

        SpriteRenderer ghostSr = go.AddComponent<SpriteRenderer>();
        ghostSr.sprite = spriteRenderer.sprite;
        ghostSr.flipX = spriteRenderer.flipX;
        ghostSr.color = ghostColor;
        ghostSr.sortingLayerID = spriteRenderer.sortingLayerID;
        ghostSr.sortingOrder = spriteRenderer.sortingOrder - 1;

        go.AddComponent<DashGhostFader>().Setup(ghostFadeDuration);
    }
}

/// <summary>Se desvanece solo y se destruye — mismo truco que ArrowFxParticle,
/// para no depender de que el jugador siga con vida el tiempo suficiente
/// como para correr una coroutine.</summary>
public class DashGhostFader : MonoBehaviour
{
    private SpriteRenderer sr;
    private float lifetime;
    private float t;
    private Color startColor;

    public void Setup(float life)
    {
        sr = GetComponent<SpriteRenderer>();
        lifetime = Mathf.Max(0.01f, life);
        startColor = sr.color;
    }

    private void Update()
    {
        t += Time.deltaTime;
        float frac = Mathf.Clamp01(t / lifetime);

        Color c = startColor;
        c.a = Mathf.Lerp(startColor.a, 0f, frac);
        sr.color = c;

        if (t >= lifetime) Destroy(gameObject);
    }
}
