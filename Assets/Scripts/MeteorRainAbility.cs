using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Habilidad especial ACTIVA (a diferencia de la Daga Automática y el
/// Boomerang, que son pasivas y se disparan solas): el jugador la activa a
/// mano con una tecla, con cooldown pero usos infinitos. Al activarla, caen
/// varios meteoritos en puntos al azar dentro de un radio grande centrado en
/// el jugador — el centro se fija en el momento de activar (si te movés
/// después, la lluvia se queda donde estabas parado, no te sigue).
///
/// Cada meteorito telegrafía su caída con un círculo de advertencia en el
/// piso antes de golpear (así se puede leer/esquivar), después baja desde
/// "arriba" con una cola de chispas, y al tocar el piso hace una explosión
/// de partículas + shake de cámara + daño en área a los goblins cercanos.
/// Todos los sprites/partículas son generados por código (mismo truco que
/// ArrowFx/LightningBoltFx) — si le asignás un sprite propio en el
/// Inspector, usa ese en vez del generado.
///
/// Mejora propia en la Tienda de Habilidades — UN solo botón, 5 niveles
/// (`PlayerProgress.MeteorRainUpgradePurchases`), sin tocar el daño (ese
/// sigue en "Daño Distancia" de la tienda general, sin cambios):
/// - Niveles 1 y 3: cooldown y densidad (intervalo entre caídas) bajan
///   JUNTOS en el mismo nivel.
/// - Nivel 3, además: radio del área que cubre la lluvia +20%.
/// - Nivel 4: velocidad de caída +30% (menos tiempo entre la advertencia y
///   el impacto) y área de impacto por meteorito +25%, juntos.
/// - Niveles 2 y 5: +4 meteoritos por lluvia cada uno.
/// Ver GetEffectiveCooldown/GetGapMultiplier/GetAreaRadius/GetFallDuration/
/// GetImpactRadius/GetMeteorCountBonus.
/// </summary>
public class MeteorRainAbility : MonoBehaviour
{
    [Header("Activación (tecla propia, cooldown, usos infinitos)")]
    [SerializeField] private KeyCode activationKey = KeyCode.Q;
    [SerializeField] private float cooldown = 12f;

    [Header("Cantidad y radio de concentración de la lluvia")]
    [SerializeField] private int minMeteors = 8;
    [SerializeField] private int maxMeteors = 12;
    [SerializeField] private float radius = 6.5f;
    [SerializeField] private float minGapBetweenMeteors = 0.1f;
    [SerializeField] private float maxGapBetweenMeteors = 0.25f;

    [Header("Mejora propia \"Lluvia de Meteoros\" en la Tienda de Habilidades (tope 5, un solo botón — ver resumen de la clase arriba)")]
    [Tooltip("Cooldown y densidad (intervalo entre caídas) bajan juntos en los niveles 1 y 3 de la mejora.")]
    [SerializeField] private float cooldownReductionPerStep = 0.25f;
    [SerializeField] private float gapReductionPerStep = 0.4f;
    [Tooltip("Se suma una sola vez al llegar al nivel 3 de la mejora.")]
    [SerializeField] private float areaRadiusBonusAtLevel3 = 0.2f;
    [Tooltip("Se suman una sola vez al llegar al nivel 4 de la mejora.")]
    [SerializeField] private float fallSpeedBonusAtLevel4 = 0.3f;
    [SerializeField] private float impactRadiusBonusAtLevel4 = 0.25f;
    [Tooltip("Meteoritos extra por lluvia en los niveles 2 y 5 de la mejora (se suma a min y max).")]
    [SerializeField] private int meteorCountBonusPerBigLevel = 4;

    [Header("Telegrafía (círculo de advertencia antes de que caiga)")]
    [SerializeField] private float warningDuration = 0.5f;

    [Header("Caída (el meteorito bajando desde \"arriba\")")]
    [SerializeField] private float fallHeight = 4.5f;
    [SerializeField] private float fallDuration = 0.28f;
    [SerializeField] private Sprite meteorSprite;
    [SerializeField] private float meteorScale = 0.6f;

    [Header("Daño de cada meteorito (una vez por goblin por meteorito)")]
    [SerializeField] private int minDamage = 3;
    [SerializeField] private int maxDamage = 6;
    [SerializeField] private float impactRadius = 1.1f;
    [SerializeField] private float knockbackForce = 6f;
    [SerializeField] private float knockbackDuration = 0.2f;
    [SerializeField] private float cameraShakeMagnitude = 0.08f;

    [Header("Pega más fuerte con cada nivel comprado de \"Daño Distancia\" en la tienda")]
    [SerializeField] private float damagePerRangedLevelBonus = 0.21f;

    [Header("HUD (ícono siempre visible una vez desbloqueada + barra de cooldown, ambos opcionales)")]
    [SerializeField] private GameObject meteorHudRow;
    [SerializeField] private Image cooldownFillImage;

    [Header("Referencias (se autocompletan solas si las dejás en None)")]
    [SerializeField] private CameraFollow cameraFollow;

    private const int LandingAttempts = 40;
    private const float ViewportMargin = 0.025f;
    private const float SafetyMargin = 0.05f;

    private float cooldownTimer;
    private Camera worldCamera;
    private Collider2D casterCollider;

    private void Awake()
    {
        worldCamera = Camera.main;
        casterCollider = GetComponent<Collider2D>();
        if (cameraFollow == null && worldCamera != null)
            cameraFollow = worldCamera.GetComponent<CameraFollow>();
    }

    private void Update()
    {
        bool unlocked = PlayerProgress.MeteorRainUnlocked;
        if (meteorHudRow != null) meteorHudRow.SetActive(unlocked);
        if (!unlocked) return;

        // La partida todavia no empezo: ver `AbilityAutoFire`.
        if (AbilityAutoFire.Paused) return;

        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

        if (cooldownFillImage != null)
        {
            // 1 (llena) = lista para usarse, 0 (vacía) = recién usada, y se
            // va llenando de nuevo a medida que el cooldown se recupera.
            float effCooldown = GetEffectiveCooldown();
            cooldownFillImage.fillAmount = effCooldown > 0f ? Mathf.Clamp01(1f - cooldownTimer / effCooldown) : 1f;
        }

        if (PlayerInputLock.Allows && Input.GetKeyDown(activationKey))
        {
            TryActivate();
        }
    }

    /// <summary>Cuántos de los 2 niveles "de cooldown/densidad" (1 y 3) ya
    /// están comprados — el mismo conteo alimenta tanto el cooldown como la
    /// densidad, así bajan siempre JUNTOS en los mismos niveles.</summary>
    private int GetCooldownDensitySteps()
    {
        int level = PlayerProgress.MeteorRainUpgradePurchases;
        int steps = 0;
        if (level >= 1) steps++;
        if (level >= 3) steps++;
        return steps;
    }

    private float GetEffectiveCooldown()
    {
        return cooldown / (1f + GetCooldownDensitySteps() * cooldownReductionPerStep);
    }

    /// <summary>Multiplica el intervalo entre caídas — baja junto con el
    /// cooldown, en los mismos niveles (ver GetCooldownDensitySteps).</summary>
    private float GetGapMultiplier()
    {
        return 1f / (1f + GetCooldownDensitySteps() * gapReductionPerStep);
    }

    /// <summary>+20% de radio de área una sola vez, al llegar al nivel 3 de
    /// la mejora.</summary>
    private float GetAreaRadius()
    {
        bool boosted = PlayerProgress.MeteorRainUpgradePurchases >= 3;
        return boosted ? radius * (1f + areaRadiusBonusAtLevel3) : radius;
    }

    /// <summary>Cae más rápido (menos tiempo entre advertencia e impacto)
    /// una sola vez, al llegar al nivel 4 de la mejora.</summary>
    private float GetFallDuration()
    {
        bool boosted = PlayerProgress.MeteorRainUpgradePurchases >= 4;
        return boosted ? fallDuration / (1f + fallSpeedBonusAtLevel4) : fallDuration;
    }

    /// <summary>+25% de área de impacto por meteorito una sola vez, al
    /// llegar al nivel 4 de la mejora.</summary>
    private float GetImpactRadius()
    {
        bool boosted = PlayerProgress.MeteorRainUpgradePurchases >= 4;
        return boosted ? impactRadius * (1f + impactRadiusBonusAtLevel4) : impactRadius;
    }

    /// <summary>+4 meteoritos (a min y max) por cada uno de los niveles 2 y
    /// 5 de la mejora — hasta +8 en total al nivel 5.</summary>
    private int GetMeteorCountBonus()
    {
        int level = PlayerProgress.MeteorRainUpgradePurchases;
        int bigLevels = 0;
        if (level >= 2) bigLevels++;
        if (level >= 5) bigLevels++;
        return bigLevels * meteorCountBonusPerBigLevel;
    }

    /// <summary>Dispara la lluvia si no está en cooldown — llamado tanto por
    /// la tecla (Update) como por el clic en el ícono del HUD (OnClick de un
    /// Button ahí, apuntando a este método).</summary>
    public void TryActivate()
    {
        if (!isActiveAndEnabled || !PlayerProgress.MeteorRainUnlocked || cooldownTimer > 0f
            || AbilityAutoFire.Paused || Time.timeScale <= 0f || !PlayerInputLock.Allows) return;

        float effectiveImpactRadius = GetImpactRadius();
        List<Vector2> landingPoints = ChooseLandingPoints(effectiveImpactRadius);
        if (landingPoints.Count == 0) return;

        cooldownTimer = GetEffectiveCooldown();
        StartCoroutine(RainRoutine(landingPoints, effectiveImpactRadius, GetFallDuration(), GetGapMultiplier()));
    }

    private List<Vector2> ChooseLandingPoints(float effectiveImpactRadius)
    {
        Vector2 origin = transform.position;
        Vector3Int cell = LavaTerrain.ToCell(origin);
        Vector2 safeCenter = LavaTerrain.CellCenter(cell);
        Vector2 nextX = LavaTerrain.CellCenter(cell + Vector3Int.right);
        Vector2 nextY = LavaTerrain.CellCenter(cell + Vector3Int.up);
        Vector2 halfArea = new Vector2(Mathf.Abs(nextX.x - safeCenter.x),
            Mathf.Abs(nextY.y - safeCenter.y)) * 1.5f;
        if (casterCollider != null)
        {
            Bounds body = casterCollider.bounds;
            Vector2 offset = (Vector2)body.center - origin;
            halfArea += (Vector2)body.extents + new Vector2(Mathf.Abs(offset.x), Mathf.Abs(offset.y));
        }

        float safeDistance = effectiveImpactRadius + SafetyMargin;
        float safeDistanceSquared = safeDistance * safeDistance;
        float areaRadius = GetAreaRadius();
        float areaRadiusSquared = areaRadius * areaRadius;
        if (worldCamera == null) worldCamera = Camera.main;
        float depth = worldCamera != null
            ? Vector3.Dot(transform.position - worldCamera.transform.position, worldCamera.transform.forward)
            : 0f;

        int bonus = GetMeteorCountBonus();
        int count = Random.Range(minMeteors + bonus, maxMeteors + bonus + 1);
        var points = new List<Vector2>(count);

        for (int i = 0; i < count; i++)
        {
            for (int attempt = 0; attempt < LandingAttempts; attempt++)
            {
                Vector2 point = worldCamera != null && depth > 0f
                    ? (Vector2)worldCamera.ViewportToWorldPoint(new Vector3(
                        Random.Range(ViewportMargin, 1f - ViewportMargin),
                        Random.Range(ViewportMargin, 1f - ViewportMargin), depth))
                    : origin + Random.insideUnitCircle * areaRadius;

                // Se mide contra el borde de las nueve celdas, no solo contra
                // sus centros. El círculo de daño tampoco puede invadirlas.
                Vector2 delta = point - safeCenter;
                float dx = Mathf.Max(0f, Mathf.Abs(delta.x) - halfArea.x);
                float dy = Mathf.Max(0f, Mathf.Abs(delta.y) - halfArea.y);
                if (dx * dx + dy * dy <= safeDistanceSquared || !LavaTerrain.IsLandable(point)) continue;

                // Toda la vista es elegible. La mejora de área extiende la
                // zona de mayor concentración sin cortar los bordes visibles.
                if ((point - origin).sqrMagnitude > areaRadiusSquared && Random.value < 0.35f) continue;

                points.Add(point);
                break;
            }
        }

        return points;
    }

    private IEnumerator RainRoutine(List<Vector2> points, float impact, float fall, float gapMultiplier)
    {
        foreach (Vector2 landingPoint in points)
        {
            StartCoroutine(SingleMeteorRoutine(landingPoint, impact, fall));
            yield return new WaitForSeconds(Random.Range(minGapBetweenMeteors, maxGapBetweenMeteors) * gapMultiplier);
        }
    }

    private IEnumerator SingleMeteorRoutine(Vector2 landingPoint, float effImpactRadius, float effFallDuration)
    {

        GameObject warning = CreateWarningRing(effImpactRadius);
        warning.transform.position = landingPoint;

        float t = 0f;
        while (t < warningDuration)
        {
            t += Time.deltaTime;
            AnimateWarningRing(warning, Mathf.Clamp01(t / warningDuration), effImpactRadius);
            yield return null;
        }

        Destroy(warning);

        GameObject meteor = CreateMeteorVisual();
        float ft = 0f;
        while (ft < effFallDuration)
        {
            ft += Time.deltaTime;
            float frac = Mathf.Clamp01(ft / effFallDuration);

            // Acelera al caer (frac^2) y crece un poco a medida que "se acerca".
            float height = Mathf.Lerp(fallHeight, 0f, frac * frac);
            meteor.transform.position = landingPoint + Vector2.up * height;
            meteor.transform.localScale = Vector3.one * Mathf.Lerp(meteorScale * 0.5f, meteorScale, frac);
            meteor.transform.Rotate(0f, 0f, 480f * Time.deltaTime);

            if (Time.deltaTime > 0f && Random.value < 0.55f)
            {
                ArrowFx.Burst(meteor.transform.position, 1, new Color(1f, 0.55f, 0.1f), 0.1f, 0.22f, 0.04f);
            }

            yield return null;
        }

        Destroy(meteor);

        ArrowFx.Burst(landingPoint, 16, new Color(1f, 0.5f, 0.05f), 0.22f, 0.4f, effImpactRadius * 0.8f);
        ArrowFx.Burst(landingPoint, 8, new Color(1f, 0.85f, 0.3f), 0.14f, 0.25f, effImpactRadius * 0.5f);
        if (cameraFollow != null) cameraFollow.Shake(cameraShakeMagnitude);

        DealDamage(landingPoint, effImpactRadius);
    }

    private void DealDamage(Vector2 position, float impactRadius)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(position, impactRadius);
        float multiplier = 1f + PlayerProgress.DamagePurchases * damagePerRangedLevelBonus;

        foreach (Collider2D hit in hits)
        {
            if (hit.transform.IsChildOf(transform)) continue;

            // Y LAS CAJAS DE BOTIN TAMBIEN, a pedido. Va solo en el golpe:
            // la punteria sigue preguntando por `GetHealth`, porque un
            // meteorito que persigue cajas en vez de enemigos no es lo
            // que se pidio.
            Health health = EnemyTargeting.GetHealthIncludingCrates(hit);
            if (health == null) continue;

            int baseDamage = Mathf.Max(1, Mathf.RoundToInt(Random.Range(minDamage, maxDamage + 1) * multiplier));
            int damage = CritSystem.Roll(baseDamage, out bool isCrit);
            health.TakeDamage(damage, position, "Meteoro", isCrit: isCrit);
            FreezeOnHitSystem.TryApply(health);

            Vector2 dir = ((Vector2)hit.transform.position - position).normalized;
            if (dir.sqrMagnitude < 0.0001f) dir = Random.insideUnitCircle.normalized;
            EnemyTargeting.ApplyKnockbackIfPossible(hit, dir * knockbackForce, knockbackDuration);
        }
    }

    // --- Visuales (generados por código si no hay sprite propio asignado) ---

    private GameObject CreateWarningRing(float impactRadius)
    {
        GameObject go = new GameObject("MeteorWarning");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetRingSprite();
        sr.color = new Color(1f, 0.3f, 0.05f, 0.2f);
        sr.sortingOrder = 4;
        go.transform.localScale = Vector3.one * (impactRadius * 2f) * 0.35f;
        return go;
    }

    private void AnimateWarningRing(GameObject warning, float frac, float impactRadius)
    {
        if (warning == null) return;

        float scale = Mathf.Lerp(impactRadius * 0.7f, impactRadius * 2f, frac);
        warning.transform.localScale = Vector3.one * scale;

        SpriteRenderer sr = warning.GetComponent<SpriteRenderer>();
        if (sr == null) return;

        // Parpadea cada vez más rápido a medida que se acerca el impacto.
        float pulse = Mathf.PingPong(frac * Mathf.Lerp(4f, 10f, frac), 1f);
        Color c = sr.color;
        c.a = Mathf.Lerp(0.2f, 0.85f, pulse) * Mathf.Lerp(0.6f, 1f, frac);
        sr.color = c;
    }

    private GameObject CreateMeteorVisual()
    {
        GameObject go = new GameObject("Meteor");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = meteorSprite != null ? meteorSprite : GetFallbackMeteorSprite();
        sr.sortingOrder = 15;
        go.transform.localScale = Vector3.one * meteorScale * 0.5f;
        return go;
    }

    // Las dos texturas (el anillo de aviso y la roca) se movieron a
    // `MeteorVisualFactory`, que las comparte con el ataque de meteoritos de
    // las Grietas (`MeteorStormAttack`). El pedido fue que el meteorito
    // enemigo se vea EXACTAMENTE igual que este, así que tienen que salir de
    // la misma fuente y no de dos copias que puedan separarse con el tiempo.

    private static Sprite GetRingSprite()
    {
        return MeteorVisualFactory.Ring;
    }

    private static Sprite GetFallbackMeteorSprite()
    {
        return MeteorVisualFactory.Rock;
    }
}
