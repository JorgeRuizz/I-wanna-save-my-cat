using System.Collections;
using UnityEngine;

/// <summary>
/// Golpe de área del jefe "Goblin de Fuego" (Tier 1 de los 3 jefes de
/// Grieta, ver SpawnPointObjective/BossTierAssignment) — se agrega por
/// código SOLO a ese jefe, igual que LastStandBoneBurst/GoblinChargeAttack.
///
/// Este jefe ya se aleja solo cuando lo pisan de cerca (Retreat Distance,
/// ver GoblinAI) para seguir disparando desde lejos — esto es el castigo
/// para cuando el jugador de todos modos logra acorralarlo: si se queda
/// pegado, el jefe se queda quieto un instante (telegraph con anillo de
/// aviso, mismo mecanismo que la Lluvia de Meteoros del jugador) y suelta
/// un golpe en área centrado en SÍ MISMO que empuja y daña a quien quede
/// adentro.
/// </summary>
[RequireComponent(typeof(GoblinAI))]
[RequireComponent(typeof(Health))]
[RequireComponent(typeof(SpriteRenderer))]
public class BossAreaSlam : MonoBehaviour
{
    [Header("Disparo — a qué distancia del jugador conviene castigarlo")]
    [SerializeField] private float triggerRange = 2.4f;
    [SerializeField] private float slamCooldown = 6f;
    [SerializeField] private float warningDuration = 0.55f;

    [Header("Golpe")]
    [SerializeField] private float slamRadius = 2.3f;
    [SerializeField] private int minDamage = 4;
    [SerializeField] private int maxDamage = 8;
    [SerializeField] private float knockbackForce = 9f;
    [SerializeField] private float knockbackDuration = 0.25f;

    [Header("Visual")]
    [SerializeField] private Color warningColor = new Color(1f, 0.4f, 0.08f, 0.22f);
    [SerializeField] private Color impactColorA = new Color(1f, 0.45f, 0.05f);
    [SerializeField] private Color impactColorB = new Color(1f, 0.82f, 0.25f);

    private GoblinAI goblinAI;
    private Health health;
    private Transform player;
    private Health playerHealth;
    private IKnockbackable playerKnockback;

    private float cooldownTimer;
    private bool isBusy;

    private void Awake()
    {
        goblinAI = GetComponent<GoblinAI>();
        health = GetComponent<Health>();

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerHealth = playerObj.GetComponent<Health>();
            playerKnockback = playerObj.GetComponent<IKnockbackable>();
        }

        cooldownTimer = slamCooldown * 0.5f;
    }

    private void Update()
    {
        if (health.CurrentHealth <= 0 || player == null || isBusy) return;

        // Antes de descontar el reloj, no despues: ver el mismo cambio en
        // `GoblinChargeAttack.UpdateIdle`.
        if (!goblinAI.IsAvailableForSpecialAttack) return;

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer > 0f) return;

        float distance = Vector2.Distance(transform.position, player.position);
        if (distance > triggerRange) return;

        StartCoroutine(SlamRoutine());
    }

    private IEnumerator SlamRoutine()
    {
        isBusy = true;
        goblinAI.SetMovementSuppressed(true);

        GameObject warning = CreateWarningRing();
        warning.transform.position = transform.position;

        float t = 0f;
        while (t < warningDuration)
        {
            // Congelado a mitad del aviso = el golpe NO sale. El circulo rojo
            // crece durante casi un segundo antes de reventar, y esa ventana es
            // exactamente el momento en que el jugador tira el hielo: si el
            // golpe saliera igual, congelar a un jefe seria puramente decorativo
            // justo cuando mas importa.
            //
            // Hay que deshacer a mano lo que puso el arranque de la corrutina
            // (el aro, el movimiento suprimido, isBusy) porque `yield break` no
            // vuelve a pasar por el final del metodo.
            if (goblinAI.IsFrozen)
            {
                Destroy(warning);
                goblinAI.SetMovementSuppressed(false);
                cooldownTimer = slamCooldown / Mathf.Max(0.05f, goblinAI.ExternalSlowFactor);
                isBusy = false;
                yield break;
            }

            t += Time.deltaTime;
            warning.transform.position = transform.position;
            AnimateWarningRing(warning, Mathf.Clamp01(t / warningDuration));
            yield return null;
        }

        Destroy(warning);

        Vector2 center = transform.position;
        ArrowFx.Burst(center, 14, impactColorA, 0.2f, 0.35f, slamRadius * 0.7f);
        ArrowFx.Burst(center, 8, impactColorB, 0.12f, 0.25f, slamRadius * 0.4f);

        if (playerHealth != null && Vector2.Distance(center, player.position) <= slamRadius)
        {
            int damage = Random.Range(minDamage, maxDamage + 1);
            playerHealth.TakeDamage(damage, center, goblinAI.AttackSourceName, null);

            if (playerKnockback != null)
            {
                Vector2 away = (Vector2)player.position - center;
                if (away.sqrMagnitude < 0.0001f) away = Vector2.down;
                playerKnockback.ApplyKnockback(away.normalized * knockbackForce, knockbackDuration);
            }
        }

        goblinAI.SetMovementSuppressed(false);
        cooldownTimer = slamCooldown / Mathf.Max(0.05f, goblinAI.ExternalSlowFactor);
        isBusy = false;
    }

    private GameObject CreateWarningRing()
    {
        GameObject go = new GameObject("BossSlamWarning");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetRingSprite();
        sr.color = warningColor;
        sr.sortingOrder = 4;
        go.transform.localScale = Vector3.one * (slamRadius * 2f) * 0.35f;
        return go;
    }

    private void AnimateWarningRing(GameObject warning, float frac)
    {
        if (warning == null) return;

        float scale = Mathf.Lerp(slamRadius * 0.7f, slamRadius * 2f, frac);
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
