using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Habilidad especial PASIVA "Hacha Voladora" — una vez desbloqueada, cada
/// cierto tiempo se lanzan SOLAS (sin que el jugador apunte ni haga nada)
/// DOS hachas desde el jugador. A qué lado sale cada una es al azar, pero
/// con más probabilidad hacia el lado que el jugador está mirando en ese
/// momento — así lo más común es que las dos salgan para ese lado, pero
/// también puede tocar una a cada lado, o (menos seguido) las dos para el
/// lado contrario. No apuntan a ningún goblin en particular.
///
/// Cada hacha sigue una trayectoria de tiro parabólico real (como lanzarla
/// hacia arriba con ángulo): sube, llega a su punto más alto, y en vez de
/// "aterrizar" cuando vuelve a bajar, sigue cayendo de largo hasta perderse
/// bien abajo de la pantalla, donde recién ahí se destruye — nunca choca
/// contra el piso ni contra paredes. Mientras vuela, gira sobre sí misma
/// (tumbo constante) y hace daño (fuerte, a propósito — son las que más
/// pegan de las habilidades a distancia) a todo goblin que se le cruce en
/// el camino (una sola vez por goblin por hacha, igual que el Boomerang).
///
/// Mejora propia en la Tienda de Habilidades — UN solo botón, 5 niveles
/// (`PlayerProgress.FlyingAxesUpgradePurchases`), sin tocar el daño (ese
/// sigue en "Daño Distancia" de la tienda general):
/// - Niveles 1, 3 y 4: cooldown y velocidad de lanzamiento (alcance/altura)
///   suben JUNTOS en el mismo nivel.
/// - Nivel 1, además: +10 puntos porcentuales de precisión de lado (más
///   chance de tirar hacia donde estás mirando).
/// - Nivel 4, además: distancia máxima +30% y radio de golpe +25%.
/// - Niveles 2 y 5: de 2 hachas base pasa a 3 en el nivel 2, y a 5 en el
///   nivel 5.
/// Ver GetEffectiveCooldown/GetVelocityMultiplier/GetPreferredSideChance/
/// GetMaxFallDistance/GetHitRadius/GetAxeCount.
/// </summary>
public class FlyingAxesAbility : MonoBehaviour
{
    [Header("Cooldown entre lanzamientos (mejora propia \"Hacha Voladora\" en la Tienda de Habilidades — ya NO depende de \"Carga Flecha\")")]
    [SerializeField] private float throwCooldown = 5f;

    [Header("A qué lado sale cada hacha (al azar, pero con más chance hacia donde mira el jugador)")]
    [Tooltip("Probabilidad de que UNA hacha salga hacia el lado que estás mirando, en vez del contrario. Se tira una vez por cada hacha por separado — con 0.72, lo más común es que salgan para ese lado, pero perfectamente puede tocar alguna para el otro lado.")]
    [SerializeField] [Range(0.5f, 1f)] private float preferredSideChance = 0.72f;

    [Header("Tiro parabólico (sube con velocidad inicial, la gravedad la va frenando y después la hace caer)")]
    [Tooltip("Cada hacha tira sus propios valores al azar dentro de este rango — así no siempre llegan igual de lejos ni igual de alto.")]
    [SerializeField] private float minLaunchHorizontalSpeed = 3.5f;
    [SerializeField] private float maxLaunchHorizontalSpeed = 6.5f;
    [SerializeField] private float minLaunchVerticalSpeed = 4.5f;
    [SerializeField] private float maxLaunchVerticalSpeed = 7.5f;
    [SerializeField] private float gravity = 14f;
    [Tooltip("En vez de \"aterrizar\", la hacha sigue cayendo de largo hasta que se aleja esto del punto de origen (hacia abajo) — recién ahí se destruye, ya perdida de pantalla.")]
    [SerializeField] private float maxFallDistance = 9f;

    [Header("Retraso entre cada hacha lanzada (al azar, no salen exactamente juntas ni siempre con el mismo ritmo)")]
    [SerializeField] private float minAxeStagger = 0.05f;
    [SerializeField] private float maxAxeStagger = 0.3f;

    [Header("Mejora propia \"Hacha Voladora\" en la Tienda de Habilidades (tope 5, un solo botón — ver resumen de la clase arriba)")]
    [Tooltip("Cooldown y velocidad de lanzamiento suben juntos en los niveles 1, 3 y 4 de la mejora.")]
    [SerializeField] private float cooldownReductionPerStep = 0.15f;
    [SerializeField] private float velocityBonusPerStep = 0.2f;
    [Tooltip("Puntos porcentuales que se suman a Preferred Side Chance una sola vez, al llegar al nivel 1 de la mejora.")]
    [SerializeField] private float preferredSideBonusAtLevel1 = 0.1f;
    [Tooltip("Se suman una sola vez al llegar al nivel 4 de la mejora.")]
    [SerializeField] private float maxFallDistanceBonusAtLevel4 = 0.3f;
    [SerializeField] private float hitRadiusBonusAtLevel4 = 0.25f;
    [Tooltip("Hachas totales por lanzamiento: 2 de base, +1 en el nivel 2 (3 en total), +2 más en el nivel 5 (5 en total).")]
    [SerializeField] private int axeCountBonusAtLevel2 = 1;
    [SerializeField] private int axeCountBonusAtLevel5 = 2;

    [Header("Daño (una vez por goblin por hacha, como el Boomerang — alto a propósito, son armas pesadas)")]
    [SerializeField] private int minDamage = 9;
    [SerializeField] private int maxDamage = 15;
    [SerializeField] private float hitRadius = 0.4f;

    [Header("Pega más fuerte con cada nivel comprado de \"Daño Distancia\" en la tienda (no depende de la ronda)")]
    [SerializeField] private float damagePerRangedLevelBonus = 0.35f;

    [Header("Visual")]
    [SerializeField] private Sprite axeSprite;
    [SerializeField] private float axeScale = 0.5f;
    [SerializeField] private float spinDegreesPerSecond = 520f;
    [Tooltip("Cuánto crece de tamaño en el punto más alto del arco, para que se note la 'altura' aunque el juego sea top-down (0 = sin efecto).")]
    [SerializeField] [Range(0f, 1f)] private float heightScaleBoost = 0.25f;

    [Header("Estela de partículas (chispas metálicas)")]
    [SerializeField] private Color trailColor = new Color(0.85f, 0.87f, 0.9f);
    [SerializeField] [Range(0f, 1f)] private float trailChancePerFrame = 0.5f;
    [SerializeField] private float trailSize = 0.09f;
    [SerializeField] private float trailLifetime = 0.2f;

    [Header("Indicador en el HUD (solo ícono, sin selección — es pasiva, siempre está activa sola)")]
    [SerializeField] private GameObject axesHudRow;

    [Header("Referencias (se autocompletan solas si las dejás en None)")]
    [SerializeField] private PlayerController playerController;

    private float cooldownTimer;

    private void Awake()
    {
        if (playerController == null) playerController = GetComponent<PlayerController>();
    }

    private void Update()
    {
        if (axesHudRow != null) axesHudRow.SetActive(PlayerProgress.FlyingAxesUnlocked);

        if (!PlayerProgress.FlyingAxesUnlocked) return;

        // La partida todavia no empezo: ver `AbilityAutoFire`.
        if (AbilityAutoFire.Paused) return;

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer <= 0f)
        {
            cooldownTimer = GetEffectiveCooldown();
            StartCoroutine(ThrowAllRoutine(transform.position, false));

            // Habilidad "Sombra" (ver ShadowCloneAbility): las mismas hachas,
            // saliendo de ella y con la preferencia de lado invertida (ver
            // GetPreferredSign) — si las tuyas tienden a salir hacia donde
            // estás mirando, las suyas tienden a salir hacia atrás.
            if (ShadowClone.Active && (!ShadowClone.DefensiveMode || (Time.timeScale > 0f && ShadowClone.HasDefensiveTarget))
                && (!ShadowClone.DefensiveMode || (!ShadowClone.DefensiveShouldPreferArrow && !ShadowClone.SpecialAttackStartedThisFrame)))
            {
                ShadowClone.NotifySpecialAttack();
                StartCoroutine(ThrowAllRoutine(ShadowClone.Position, true));
            }
        }
    }

    /// <summary>Cuántos de los 3 niveles "de cooldown/velocidad" (1, 3 y 4)
    /// ya están comprados — el mismo conteo alimenta tanto el cooldown como
    /// la velocidad de lanzamiento, así suben siempre JUNTOS.</summary>
    private int GetCooldownVelocitySteps()
    {
        int level = PlayerProgress.FlyingAxesUpgradePurchases;
        int steps = 0;
        if (level >= 1) steps++;
        if (level >= 3) steps++;
        if (level >= 4) steps++;
        return steps;
    }

    private float GetEffectiveCooldown()
    {
        return throwCooldown / (1f + GetCooldownVelocitySteps() * cooldownReductionPerStep);
    }

    private float GetVelocityMultiplier()
    {
        return 1f + GetCooldownVelocitySteps() * velocityBonusPerStep;
    }

    /// <summary>+10 puntos porcentuales una sola vez, al llegar al nivel 1
    /// de la mejora.</summary>
    private float GetPreferredSideChance()
    {
        bool boosted = PlayerProgress.FlyingAxesUpgradePurchases >= 1;
        return boosted ? Mathf.Min(1f, preferredSideChance + preferredSideBonusAtLevel1) : preferredSideChance;
    }

    /// <summary>+30% una sola vez, al llegar al nivel 4 de la mejora.</summary>
    private float GetMaxFallDistance()
    {
        bool boosted = PlayerProgress.FlyingAxesUpgradePurchases >= 4;
        return boosted ? maxFallDistance * (1f + maxFallDistanceBonusAtLevel4) : maxFallDistance;
    }

    /// <summary>+25% una sola vez, al llegar al nivel 4 de la mejora.</summary>
    private float GetHitRadius()
    {
        bool boosted = PlayerProgress.FlyingAxesUpgradePurchases >= 4;
        return boosted ? hitRadius * (1f + hitRadiusBonusAtLevel4) : hitRadius;
    }

    /// <summary>2 hachas de base, +1 en el nivel 2 (3 en total), +2 más en
    /// el nivel 5 (5 en total).</summary>
    private int GetAxeCount()
    {
        int level = PlayerProgress.FlyingAxesUpgradePurchases;
        int count = 2;
        if (level >= 2) count += axeCountBonusAtLevel2;
        if (level >= 5) count += axeCountBonusAtLevel5;
        return count;
    }

    /// <summary>Lanza todas las hachas del nivel actual (2 a 5, según
    /// GetAxeCount) una tras otra, con un retraso al azar entre cada una —
    /// así no suenan/se ven como un solo golpe perfectamente sincronizado.
    /// A qué lado sale cada una se decide por separado (ver RollSide), por
    /// eso no todas tienen por qué ir para el mismo lado.</summary>
    private IEnumerator ThrowAllRoutine(Vector2 origin, bool shadow)
    {
        float preferredSign = GetPreferredSign() * (shadow ? -1f : 1f);
        float velocityMultiplier = GetVelocityMultiplier();
        int count = GetAxeCount();

        for (int i = 0; i < count; i++)
        {
            StartCoroutine(SingleAxeRoutine(origin, RollSide(preferredSign), velocityMultiplier, shadow));
            if (i < count - 1) yield return new WaitForSeconds(Random.Range(minAxeStagger, maxAxeStagger));
        }
    }

    /// <summary>+1 = el jugador mira hacia la derecha, -1 = hacia la
    /// izquierda. Si está mirando derecho hacia arriba/abajo (sin
    /// componente horizontal), es 50/50.</summary>
    private float GetPreferredSign()
    {
        float x = playerController != null ? playerController.FacingDirection.x : 0f;
        if (Mathf.Abs(x) < 0.01f) return Random.value < 0.5f ? -1f : 1f;
        return x > 0f ? 1f : -1f;
    }

    private float RollSide(float preferredSign)
    {
        return Random.value < GetPreferredSideChance() ? preferredSign : -preferredSign;
    }

    /// <summary>sign: -1 = hacia la izquierda, +1 = hacia la derecha.</summary>
    private IEnumerator SingleAxeRoutine(Vector2 origin, float sign, float velocityMultiplier, bool shadow)
    {
        GameObject go = CreateAxeVisual(shadow);
        go.transform.position = origin;

        var alreadyHit = new HashSet<Health>();
        float effMaxFallDistance = GetMaxFallDistance();

        // ====================== HASTA ABAJO DEL MAPA ======================
        //
        // El hacha vive hasta que cae `effMaxFallDistance`, y esa distancia se
        // estira hasta el borde inferior del mapa más un margen de cámara: así
        // un hacha ya lanzada sigue su recorrido durante la cinemática de
        // muerte —con el jugador arriba y el Centro abajo— en vez de
        // desaparecer en el aire a media pantalla.
        //
        // ====================== Y TAMBIÉN POR LOS LADOS ======================
        //
        // Estirar la caída estira también el TIEMPO de vuelo, y el hacha
        // avanza de costado todo ese tiempo. Medido con los números reales
        // (gravedad 14, velocidad horizontal hasta 6.5): con una caída de 100
        // unidades el vuelo dura 4.4 segundos y el hacha recorre 28 unidades
        // de costado — más que las 24 de margen de cámara.
        //
        // O sea que en un piso alto, un hacha lanzada desde el borde del mapa
        // hacia afuera se va de la zona jugable y sigue viva, revisando
        // impactos cada cuadro contra nada. Es un caso de borde, pero existe:
        // el límite lateral lo corta con el mismo borde y el mismo margen con
        // los que se estira la caída.
        float leftLimit = float.NegativeInfinity;
        float rightLimit = float.PositiveInfinity;

        var walls = LavaTerrain.Walls;
        if (walls != null)
        {
            BoundsInt cells = walls.cellBounds;
            Vector3 lowLeft = walls.CellToWorld(new Vector3Int(cells.xMin, cells.yMin, 0));
            Vector3 topRight = walls.CellToWorld(new Vector3Int(cells.xMax, cells.yMax, 0));

            Camera cam = Camera.main;
            float margin = cam != null && cam.orthographic ? Mathf.Max(10f, cam.orthographicSize * 3f) : 15f;

            effMaxFallDistance = Mathf.Max(effMaxFallDistance, origin.y - lowLeft.y + margin);
            leftLimit = lowLeft.x - margin;
            rightLimit = topRight.x + margin;
        }
        float effHitRadius = GetHitRadius();

        // Cada hacha tira sus propios valores de velocidad al azar dentro
        // del rango configurado — así una puede salir más lejos/alto que
        // la otra, y no siempre llegan igual de lejos entre lanzamientos.
        float horizontalSpeed = Random.Range(minLaunchHorizontalSpeed, maxLaunchHorizontalSpeed) * velocityMultiplier;
        float verticalSpeed = Random.Range(minLaunchVerticalSpeed, maxLaunchVerticalSpeed) * velocityMultiplier;

        // Punto más alto del arco, calculado analíticamente (v^2 / 2g) —
        // se usa nada más para el efecto visual de "crece un poco arriba",
        // no afecta la trayectoria en sí.
        float peakHeight = verticalSpeed * verticalSpeed / (2f * gravity);

        float t = 0f;
        while (true)
        {
            t += Time.deltaTime;

            float dx = sign * horizontalSpeed * t;
            float dy = verticalSpeed * t - 0.5f * gravity * t * t;
            Vector2 pos = origin + new Vector2(dx, dy);

            go.transform.position = pos;
            go.transform.Rotate(0f, 0f, sign * spinDegreesPerSecond * Time.deltaTime);

            float heightFrac = peakHeight > 0f ? Mathf.Clamp01(dy / peakHeight) : 0f;
            go.transform.localScale = Vector3.one * axeScale * (1f + heightScaleBoost * heightFrac);

            SpawnTrailParticle(pos, shadow);
            CheckHits(pos, alreadyHit, effHitRadius, shadow);

            if (dy <= -effMaxFallDistance || pos.x < leftLimit || pos.x > rightLimit)
            {
                Destroy(go);
                yield break;
            }

            yield return null;
        }
    }

    private void SpawnTrailParticle(Vector2 position, bool shadow)
    {
        if (Random.value > trailChancePerFrame) return;

        Color color = shadow ? ShadowClone.Darken(trailColor) : trailColor;
        ArrowFx.Burst(position, 1, color, trailSize, trailLifetime, 0.04f);
    }

    /// <summary>Igual que el Boomerang: escala con "Daño Distancia", no con
    /// la ronda.</summary>
    private float GetDamageMultiplier()
    {
        return 1f + PlayerProgress.DamagePurchases * damagePerRangedLevelBonus;
    }

    private void CheckHits(Vector2 position, HashSet<Health> alreadyHit, float hitRadius, bool shadow)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(position, hitRadius);
        float multiplier = GetDamageMultiplier();
        if (shadow) multiplier *= ShadowClone.DamageMultiplier;

        foreach (Collider2D hit in hits)
        {
            // Las hachas también pueden romper cajas de loot. Esto estaba
            // resuelto acá a mano; ahora sale del embudo
            // (`EnemyTargeting.GetHealthIncludingCrates`), que es el mismo
            // que usan los meteoritos desde que se les pidió lo mismo. No se
            // amplía el blanco a estantes ni decoración.
            Health health = EnemyTargeting.GetHealthIncludingCrates(hit);
            if (health == null || alreadyHit.Contains(health)) continue;

            alreadyHit.Add(health);
            int baseDamage = Mathf.Max(1, Mathf.RoundToInt(Random.Range(minDamage, maxDamage + 1) * multiplier));
            int damage = CritSystem.Roll(baseDamage, out bool isCrit);
            health.TakeDamage(damage, position, "Hacha Voladora", isCrit: isCrit);
            FreezeOnHitSystem.TryApply(health);
        }
    }

    private GameObject CreateAxeVisual(bool shadow)
    {
        GameObject go = new GameObject(shadow ? "HachaVoladoraSombra" : "HachaVoladora");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = axeSprite != null ? axeSprite : GetFallbackAxeSprite();
        sr.sortingOrder = 6;
        go.transform.localScale = Vector3.one * axeScale;
        if (shadow) ShadowClone.Tint(go);
        return go;
    }

    private static Sprite fallbackAxeSprite;

    /// <summary>Silueta de hachuela generada por código (mango de madera +
    /// filo en forma de media luna, con textura por ruido) — mismo truco
    /// que el meteorito/anillo de las otras habilidades, para no bloquear
    /// el desarrollo mientras no haya un sprite propio asignado.</summary>
    private static Sprite GetFallbackAxeSprite()
    {
        if (fallbackAxeSprite != null) return fallbackAxeSprite;

        const int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        Color handleColor = new Color(0.42f, 0.26f, 0.12f);
        Color handleGrain = new Color(0.3f, 0.18f, 0.08f);
        Color bladeDark = new Color(0.5f, 0.53f, 0.58f);
        Color bladeLight = new Color(0.88f, 0.9f, 0.93f);

        Vector2 bladeOuterCenter = new Vector2(14f, 22f);
        const float bladeOuterRadius = 10f;
        Vector2 bladeInnerCenter = new Vector2(21f, 21f);
        const float bladeInnerRadius = 7.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                Color c = new Color(0f, 0f, 0f, 0f);

                float outerDist = Vector2.Distance(p, bladeOuterCenter);
                float innerDist = Vector2.Distance(p, bladeInnerCenter);
                bool isBlade = p.y >= 12f && outerDist <= bladeOuterRadius && innerDist > bladeInnerRadius;
                bool isHandle = !isBlade && p.x >= 13f && p.x <= 17f && p.y >= 1f && p.y <= 21f;

                if (isBlade)
                {
                    float shade = Mathf.InverseLerp(bladeInnerRadius, bladeOuterRadius, innerDist);
                    float noise = Mathf.PerlinNoise(x * 0.5f, y * 0.5f) * 0.1f;
                    c = Color.Lerp(bladeDark, bladeLight, Mathf.Clamp01(shade + noise));
                }
                else if (isHandle)
                {
                    c = (x == 15) ? handleGrain : handleColor;
                }

                tex.SetPixel(x, y, c);
            }
        }

        tex.filterMode = FilterMode.Point;
        tex.Apply();

        fallbackAxeSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return fallbackAxeSprite;
    }
}
