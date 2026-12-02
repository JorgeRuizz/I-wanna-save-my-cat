using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    [SerializeField] private Health target;
    [SerializeField] private Image fillImage;
    [SerializeField] private Gradient colorGradient;

    [Header("Good feeling al recibir daño (opcional)")]
    [SerializeField] private Image trailFillImage;
    [SerializeField] private float trailDelay = 0.25f;
    [SerializeField] private float trailCatchUpSpeed = 1.5f;
    [SerializeField] private float shakeMagnitude = 6f;
    [SerializeField] private float shakeDuration = 0.15f;

    private float trailPct = 1f;
    private float trailDelayTimer;
    private float shakeTimer;
    private Vector3 originalLocalPos;

    private void Awake()
    {
        originalLocalPos = transform.localPosition;
    }

    private void Start()
    {
        if (target == null || fillImage == null) return;

        target.OnHealthChanged.AddListener(UpdateBar);
        target.OnDamaged.AddListener(HandleDamaged);
        target.OnDied.AddListener(HandleDied);
        UpdateBar(target.CurrentHealth, target.MaxHealth);

        if (trailFillImage != null) trailFillImage.fillAmount = trailPct;
    }

    private void OnDisable()
    {
        if (target == null) return;

        target.OnHealthChanged.RemoveListener(UpdateBar);
        target.OnDamaged.RemoveListener(HandleDamaged);
        target.OnDied.RemoveListener(HandleDied);
    }

    private void Update()
    {
        UpdateTrail();
        UpdateShake();
    }

    private void UpdateTrail()
    {
        if (trailFillImage == null || trailPct <= fillImage.fillAmount) return;

        if (trailDelayTimer > 0f)
        {
            trailDelayTimer -= Time.deltaTime;
            return;
        }

        trailPct = Mathf.MoveTowards(trailPct, fillImage.fillAmount, trailCatchUpSpeed * Time.deltaTime);
        trailFillImage.fillAmount = trailPct;
    }

    private void UpdateShake()
    {
        if (shakeTimer <= 0f) return;

        shakeTimer -= Time.deltaTime;

        if (shakeTimer <= 0f)
        {
            transform.localPosition = originalLocalPos;
            return;
        }

        Vector2 offset = Random.insideUnitCircle * shakeMagnitude * (shakeTimer / shakeDuration);
        transform.localPosition = originalLocalPos + (Vector3)offset;
    }

    private void HandleDamaged(int amount, Vector2 sourcePosition)
    {
        trailDelayTimer = trailDelay;
        shakeTimer = shakeDuration;
    }

    private void HandleDied()
    {
        trailPct = 0f;
        trailDelayTimer = 0f;

        if (trailFillImage != null) trailFillImage.fillAmount = 0f;
    }

    private void UpdateBar(int current, int max)
    {
        float pct = max > 0 ? (float)current / max : 0f;
        fillImage.fillAmount = pct;
        fillImage.color = colorGradient.Evaluate(pct);

        if (trailFillImage != null && pct > trailPct)
        {
            trailPct = pct;
            trailFillImage.fillAmount = trailPct;
        }
    }
}
