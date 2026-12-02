using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Habilidad pasiva "Boomerang Mágico" — una vez desbloqueada, cada cierto
/// tiempo se lanza SOLA (sin que el jugador haga nada) hacia el goblin más
/// cercano: hace UNA sola ida y vuelta (sale, se abre en un gancho alargado,
/// y vuelve hacia donde estabas parado al lanzarlo), te cruza sin detenerse,
/// y sigue de largo hasta perderse afuera de la pantalla, donde se destruye.
///
/// La forma de la curva está garantizada por diseño: el barrido angular
/// total es un número FIJO ("Sweep Degrees") repartido sobre el progreso
/// normalizado del vuelo (0 a 1), NO una velocidad angular por segundo. Esa
/// diferencia es justo lo que arregló el bug de "daba dos vueltas y después
/// se iba": con grados por segundo, el ángulo se acumulaba según cuánto
/// durara el vuelo y se pasaba de rosca.
///
/// A propósito, el origen de toda la curva se fija UNA sola vez al momento
/// de lanzarlo (no en la posición del jugador en vivo) — así, si te movés
/// mientras vuela, la trayectoria no se distorsiona ni lo desvía de golpe;
/// simplemente "vuelve" hacia donde estabas parado cuando lo tiraste, no a
/// donde estás ahora.
///
/// Pega a cualquier enemigo que toque en el camino (una sola vez por
/// enemigo por lanzamiento, tanto en la ida como en la vuelta/salida).
///
/// Mejora propia en la Tienda de Habilidades — UN solo botón, 5 niveles
/// (`PlayerProgress.BoomerangUpgradePurchases`), ya NO depende de ninguna
/// stat general del jugador ("Carga Flecha" incluida):
/// - Niveles 1, 3 y 4: cooldown -15% y velocidad +25% JUNTOS en el mismo
///   nivel (no alternados) — acumulado, nivel 4 = cooldown -45% / +75% vel.
/// - Niveles 2 y 5: +1 boomerang lanzado a la vez (hasta 3 en total).
/// Ver GetEffectiveCooldown/GetVelocityMultiplier/GetBoomerangCount. El daño
/// sigue colgando de "Daño Distancia" en la tienda general, sin cambios.
/// </summary>
public class BoomerangAbility : MonoBehaviour
{
    [Header("Cooldown y velocidad (mejora propia \"Boomerang\" en la Tienda de Habilidades — suben JUNTOS en los niveles 1/3/4, ya NO dependen de ninguna stat general)")]
    [SerializeField] private float throwCooldown = 4f;
    [SerializeField] private float cooldownReductionPerStep = 0.15f;
    [SerializeField] private float velocityBonusPerStep = 0.25f;

    [Header("Cuántos boomerangs a la vez (mejora propia \"Boomerang\": niveles 2 y 5)")]
    [Tooltip("Separación en grados entre boomerangs cuando se lanza más de uno a la vez (en abanico, centrado en la dirección de siempre).")]
    [SerializeField] private float multiThrowAngleSpread = 14f;
    [Tooltip("Cuando sale más de un boomerang a la vez, cuánto se espera entre uno y el siguiente en vez de salir todos en el mismo instante.")]
    [SerializeField] private float multiThrowStaggerDelay = 0.12f;

    [Header("A qué goblin apunta al lanzarse (radio de búsqueda, no afecta el vuelo en sí)")]
    [SerializeField] private float aimSearchRadius = 6f;

    [Header("Ida y vuelta (UNA sola, garantizada — el barrido es un total fijo, no grados por segundo)")]
    [Tooltip("Qué tan lejos llega en el punto más lejano del arco, antes de empezar a volver.")]
    [SerializeField] private float maxRadius = 3.5f;
    [Tooltip("Cuánto tarda la ida + vuelta completa (de salir de tu mano a volver a cruzarte).")]
    [SerializeField] private float loopDuration = 1.1f;
    [Tooltip("Cuánto se abre el gancho EN TOTAL durante toda la ida y vuelta. Valores chicos (30-60) = un gancho alargado y angosto, como un boomerang de verdad. Valores grandes (150+) = una vuelta ancha y redonda. Nunca da más de una vuelta, sea cual sea el número.")]
    [SerializeField] private float sweepDegrees = 55f;

    [Header("Salida (después de cruzarte, sigue derecho hasta perderse de pantalla)")]
    [Tooltip("Conviene dejarlo parecido a Max Radius * 3.14 / Loop Duration (con los valores por defecto, ~10) para que el cruce no se note como un cambio brusco de velocidad.")]
    [SerializeField] private float exitSpeed = 10f;
    [SerializeField] private float exitDistance = 12f;

    [Header("Daño (una vez por enemigo por lanzamiento)")]
    [SerializeField] private int minDamage = 2;
    [SerializeField] private int maxDamage = 4;
    [SerializeField] private float hitRadius = 0.35f;

    [Header("Pega más fuerte con cada nivel comprado de \"Daño Distancia\" en la tienda (no depende de la ronda)")]
    [SerializeField] private float damagePerRangedLevelBonus = 0.35f;

    [Header("Visual")]
    [SerializeField] private Sprite boomerangSprite;
    [SerializeField] private float boomerangScale = 0.5f;
    [SerializeField] private float boomerangSpinDegreesPerSecond = 480f;

    [Header("Estela de partículas amarillas")]
    [SerializeField] private Color trailParticleColor = new Color(1f, 0.9f, 0.2f);
    [SerializeField] [Range(0f, 1f)] private float trailParticleChancePerFrame = 0.5f;
    [SerializeField] private float trailParticleSize = 0.1f;
    [SerializeField] private float trailParticleLifetime = 0.25f;

    [Header("Indicador en el HUD (solo ícono, sin selección — es pasiva, siempre está activa sola)")]
    [SerializeField] private GameObject boomerangHudRow;

    private float cooldownTimer;
    private int activeBoomerangs;

    private void Update()
    {
        if (boomerangHudRow != null) boomerangHudRow.SetActive(PlayerProgress.BoomerangUnlocked);

        if (!PlayerProgress.BoomerangUnlocked || activeBoomerangs > 0) return;

        // La partida todavia no empezo: ver `AbilityAutoFire`.
        if (AbilityAutoFire.Paused) return;

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer <= 0f)
        {
            cooldownTimer = GetEffectiveCooldown();
            LaunchVolley();
        }
    }

    /// <summary>Cuántos de los 3 niveles "de velocidad" (1, 3 y 4) ya están
    /// comprados — es el mismo conteo que usan tanto el cooldown como la
    /// velocidad, así suben siempre JUNTOS en los mismos niveles (los
    /// niveles 2 y 5 no cuentan acá, esos son puramente +1 boomerang, ver
    /// GetBoomerangCount).</summary>
    private int GetSpeedUpgradeSteps()
    {
        int level = PlayerProgress.BoomerangUpgradePurchases;
        int steps = 0;
        if (level >= 1) steps++;
        if (level >= 3) steps++;
        if (level >= 4) steps++;
        return steps;
    }

    /// <summary>Mejora propia "Boomerang" en la Tienda de Habilidades — ya NO
    /// depende de "Carga Flecha" del jugador. Cooldown = base / (1 + steps ×
    /// Cooldown Reduction Per Step) — nunca llega a 0, solo se acerca cada
    /// vez más rápido con más niveles comprados (tope 5).</summary>
    private float GetEffectiveCooldown()
    {
        return throwCooldown / (1f + GetSpeedUpgradeSteps() * cooldownReductionPerStep);
    }

    /// <summary>Cuántos boomerangs a la vez, según el nivel comprado: 1 de
    /// base, 2 desde el nivel 2, 3 desde el nivel 5.</summary>
    private int GetBoomerangCount()
    {
        int level = PlayerProgress.BoomerangUpgradePurchases;
        if (level >= 5) return 3;
        if (level >= 2) return 2;
        return 1;
    }

    /// <summary>+25% de velocidad por cada uno de los niveles 1, 3 y 4 (los
    /// mismos que aceleran el cooldown, ver GetSpeedUpgradeSteps) — hasta
    /// +75% en el nivel 4.</summary>
    private float GetVelocityMultiplier()
    {
        return 1f + GetSpeedUpgradeSteps() * velocityBonusPerStep;
    }

    /// <summary>Reparte "count" boomerangs en abanico, centrado en 0°, separados
    /// por Multi Throw Angle Spread entre sí (1 = sin abanico, va derecho).</summary>
    private static float[] GetAngleOffsets(int count, float spreadDegrees)
    {
        float[] offsets = new float[count];
        float start = -spreadDegrees * (count - 1) / 2f;

        for (int i = 0; i < count; i++)
        {
            offsets[i] = start + spreadDegrees * i;
        }

        return offsets;
    }

    /// <summary>Se fija UNA sola vez acá, al momento de tirar, cuántos
    /// boomerangs salen y a qué velocidad — cada uno vuela de forma
    /// totalmente independiente (su propio ThrowRoutine), solo comparten el
    /// origen y el ángulo base de ese lanzamiento.</summary>
    private void LaunchVolley()
    {
        Vector2 origin = transform.position;
        Vector2 throwDir = GetThrowDirection();
        float baseAngleDeg = Mathf.Atan2(throwDir.y, throwDir.x) * Mathf.Rad2Deg;

        int count = GetBoomerangCount();
        float velocityMultiplier = GetVelocityMultiplier();

        StartCoroutine(LaunchVolleyRoutine(origin, baseAngleDeg, count, velocityMultiplier, false));

        // Habilidad "Sombra" (ver ShadowCloneAbility): la misma tirada —
        // mismos boomerangs, misma velocidad, mismo gancho — pero saliendo de
        // la sombra y abriéndose hacia el lado contrario (180° del tuyo).
        if (ShadowClone.Active && (!ShadowClone.DefensiveMode || (Time.timeScale > 0f && ShadowClone.HasDefensiveTarget))
            && (!ShadowClone.DefensiveMode || (!ShadowClone.DefensiveShouldPreferArrow && !ShadowClone.SpecialAttackStartedThisFrame)))
        {
            ShadowClone.NotifySpecialAttack();
            float shadowAngle = ShadowClone.DefensiveMode
                ? Mathf.Atan2(ShadowClone.DefensiveAimDirection.y, ShadowClone.DefensiveAimDirection.x) * Mathf.Rad2Deg
                : baseAngleDeg + 180f;
            StartCoroutine(LaunchVolleyRoutine(ShadowClone.Position, shadowAngle, count, velocityMultiplier, true));
        }
    }

    /// <summary>Lanza los "count" boomerangs de a uno, con una pequeña espera
    /// entre cada uno (Multi Throw Stagger Delay) en vez de todos en el mismo
    /// instante — se nota mucho menos "todos disparados de golpe" así.</summary>
    private IEnumerator LaunchVolleyRoutine(Vector2 origin, float baseAngleDeg, int count, float velocityMultiplier, bool shadow)
    {
        float[] offsets = GetAngleOffsets(count, multiThrowAngleSpread);

        for (int i = 0; i < offsets.Length; i++)
        {
            activeBoomerangs++;
            StartCoroutine(ThrowRoutine(origin, baseAngleDeg + offsets[i], velocityMultiplier, shadow));

            if (i < offsets.Length - 1) yield return new WaitForSeconds(multiThrowStaggerDelay);
        }
    }

    private IEnumerator ThrowRoutine(Vector2 origin, float baseAngleDeg, float velocityMultiplier, bool shadow)
    {
        GameObject go = new GameObject(shadow ? "BoomerangSombra" : "Boomerang");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = boomerangSprite;
        sr.sortingOrder = 6;
        go.transform.localScale = Vector3.one * boomerangScale;
        if (shadow) ShadowClone.Tint(go);

        var alreadyHit = new HashSet<Health>();
        go.transform.position = origin;

        // La velocidad de "Ataque" no distorsiona la forma del gancho (Max
        // Radius/Sweep Degrees no cambian) — solo hace que el mismo recorrido
        // se complete más rápido (menos tiempo) y salga más rápido al cruzar.
        float effectiveLoopDuration = loopDuration / velocityMultiplier;
        float effectiveExitSpeed = exitSpeed * velocityMultiplier;

        // --- Fase 1: la ida y la vuelta completas, en un solo tramo ---
        //
        // radio(u) = Max Radius * sin(PI * u) -> vale 0 en u=0 (sale de tu
        //   mano), llega al máximo en u=0.5 (el punto más lejano), y vuelve
        //   a 0 en u=1 (cuando te cruza). Una sola ida y una sola vuelta,
        //   siempre, sin importar los valores que le pongas.
        // ángulo(u) = base + Sweep Degrees * u -> el barrido TOTAL es un
        //   número fijo repartido sobre el progreso, NO grados por segundo.
        //   Esa es la diferencia clave con la versión anterior: antes el
        //   ángulo se acumulaba por tiempo, así que un vuelo más largo daba
        //   más y más giro hasta terminar dando dos vueltas.
        float t = 0f;
        while (t < effectiveLoopDuration)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / effectiveLoopDuration);

            float radius = maxRadius * Mathf.Sin(Mathf.PI * u);
            float angleDeg = baseAngleDeg + sweepDegrees * u;

            Vector2 pos = origin + AngleToDir(angleDeg) * radius;
            go.transform.position = pos;
            go.transform.Rotate(0f, 0f, boomerangSpinDegreesPerSecond * Time.deltaTime);
            SpawnTrailParticle(pos, shadow);
            CheckHits(pos, alreadyHit, shadow);

            yield return null;
        }

        // --- Fase 2: salida en línea recta ---
        //
        // La dirección de salida sale de la derivada exacta de la curva en
        // u=1, no de muestrear posiciones (que es lo que fallaba antes):
        // como ahí el radio vale 0, la velocidad apunta justo en contra del
        // ángulo final. Es la continuación natural del movimiento, así que
        // el cruce no se ve ni como un frenazo ni como un relanzamiento.
        Vector2 exitDir = -AngleToDir(baseAngleDeg + sweepDegrees);
        Vector2 exitOrigin = go.transform.position;

        float traveled = 0f;
        while (traveled < exitDistance)
        {
            traveled += effectiveExitSpeed * Time.deltaTime;

            Vector2 pos = exitOrigin + exitDir * traveled;
            go.transform.position = pos;
            go.transform.Rotate(0f, 0f, boomerangSpinDegreesPerSecond * Time.deltaTime);
            SpawnTrailParticle(pos, shadow);
            CheckHits(pos, alreadyHit, shadow);

            yield return null;
        }

        Destroy(go);
        activeBoomerangs--;
    }

    private static Vector2 AngleToDir(float angleDeg)
    {
        float rad = angleDeg * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
    }

    private void SpawnTrailParticle(Vector2 position, bool shadow)
    {
        if (Random.value > trailParticleChancePerFrame) return;

        Color color = shadow ? ShadowClone.Darken(trailParticleColor) : trailParticleColor;
        ArrowFx.Burst(position, 1, color, trailParticleSize, trailParticleLifetime, 0.06f);
    }

    private Vector2 GetThrowDirection()
    {
        Health nearest = FindNearestGoblin();
        if (nearest != null)
        {
            Vector2 dir = (Vector2)nearest.transform.position - (Vector2)transform.position;
            if (dir.sqrMagnitude > 0.0001f) return dir.normalized;
        }

        return Random.insideUnitCircle.normalized;
    }

    private Health FindNearestGoblin()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, aimSearchRadius);

        Health nearest = null;
        float nearestDist = float.MaxValue;

        foreach (Collider2D hit in hits)
        {
            Health health = EnemyTargeting.GetHealth(hit);
            if (health == null) continue;

            float dist = Vector2.Distance(transform.position, hit.transform.position);
            if (dist < nearestDist)
            {
                nearestDist = dist;
                nearest = health;
            }
        }

        return nearest;
    }

    /// <summary>Ya no depende de la ronda — depende de cuántas veces compraste
    /// "Daño Distancia" en la tienda (PlayerProgress.DamagePurchases). Sin
    /// ninguna compra, multiplicador x1 (no hay bonus gratis); cada nivel
    /// comprado lo sube "Damage Per Ranged Level Bonus" (0.5 por defecto).</summary>
    private float GetDamageMultiplier()
    {
        return 1f + PlayerProgress.DamagePurchases * damagePerRangedLevelBonus;
    }

    private void CheckHits(Vector2 position, HashSet<Health> alreadyHit, bool shadow)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(position, hitRadius);
        float multiplier = GetDamageMultiplier();
        if (shadow) multiplier *= ShadowClone.DamageMultiplier;

        foreach (Collider2D hit in hits)
        {
            Health health = EnemyTargeting.GetHealth(hit);
            if (health == null || alreadyHit.Contains(health)) continue;

            alreadyHit.Add(health);
            int baseDamage = Mathf.Max(1, Mathf.RoundToInt(Random.Range(minDamage, maxDamage + 1) * multiplier));
            int damage = CritSystem.Roll(baseDamage, out bool isCrit);
            health.TakeDamage(damage, position, "Boomerang", isCrit: isCrit);
            FreezeOnHitSystem.TryApply(health);
        }
    }
}
