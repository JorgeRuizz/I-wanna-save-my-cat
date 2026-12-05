using UnityEngine;

/// <summary>
/// Habilidad especial PASIVA "Orbe Orbital" — varias esferas (3 por
/// defecto) giran sin parar alrededor del jugador a un radio FIJO ("Orbit
/// Radius"), repartidas en partes iguales sobre el círculo, dañando a
/// cualquier goblin que las toque. La particularidad pedida: es una defensa
/// de "anillo", no de área completa — los orbes solo existen exactamente a
/// esa distancia del jugador, así que un goblin que ya logró meterse MÁS
/// CERCA que el radio de órbita queda automáticamente a salvo de ellos (los
/// orbes nunca viajan por adentro del anillo, solo por su borde) — hay que
/// resolverlo con otra cosa (daga, dash, etc.), no con esto.
///
/// No tiene cooldown ni se "dispara" — están siempre ahí girando mientras
/// la habilidad esté desbloqueada, pegando de a pulsos cada "Damage Tick
/// Interval" en vez de una vez por contacto (para que un goblin parado
/// justo en el borde del anillo reciba daño repetido en vez de solo una
/// vez).
///
/// La cantidad de orbes es un array, no 2 campos sueltos — así se pudo
/// armar de entrada al máximo posible (`orbCount` + los bonos de la mejora)
/// y activar/desactivar de a uno según el nivel comprado, sin recrear nada.
///
/// Mejora propia en la Tienda de Habilidades — UN solo botón, 5 niveles
/// (`PlayerProgress.OrbitalOrbsUpgradePurchases`), sin tocar el daño (ese
/// sigue en "Daño Daga" de la tienda general). Como esta habilidad no tiene
/// cooldown ni velocidad de vuelo propios, se usan sus dos equivalentes
/// más cercanos: la frecuencia de daño (qué tan seguido pulsa) hace de
/// "cooldown", y la velocidad de giro hace de "velocidad":
/// - Niveles 1, 3 y 4: frecuencia de daño y velocidad de giro suben JUNTAS.
/// - Nivel 4, además: radio de golpe +25% (cada orbe atrapa mejor de
///   refilón).
/// - Nivel 2: +1 orbe. Nivel 5: +2 orbes más.
/// Ver GetTickInterval/GetOrbitSpeed/GetHitRadius/GetEffectiveOrbCount.
/// </summary>
public class OrbitalOrbsAbility : MonoBehaviour
{
    [Header("Órbita (radio fijo alrededor del jugador — Orb Count reparte los orbes en partes iguales sobre el círculo)")]
    [SerializeField] private int orbCount = 3;
    [SerializeField] private float orbitRadius = 2.5f;
    [SerializeField] private float orbitDegreesPerSecond = 120f;
    [SerializeField] private float hitRadius = 0.55f;

    [Header("Daño (pulsos periódicos mientras un goblin toque un orbe)")]
    [SerializeField] private float damageTickInterval = 0.4f;
    [Tooltip("Subidos de 2-5 a 6-11. Los orbes giran pegados al jugador y pegan de a pulsos, asi que su dano por golpe siempre se va a ver chico al lado de un flechazo cargado — pero a 2-5 no llegaban ni a desgastar a un goblin de ronda media y la habilidad se sentia decorativa.")]
    [SerializeField] private int minDamage = 6;
    [SerializeField] private int maxDamage = 11;

    [Header("Pega más fuerte con cada nivel comprado de \"Daño Daga\" en la tienda (no depende de la ronda)")]
    [Tooltip("ESCALA CON EL DANO A DISTANCIA, no con el de la daga. Los orbes son proyectiles del jugador que orbitan, no un arma cuerpo a cuerpo: lo que uno espera al subir \"Dano de Disparo\" es que todo lo que dispara pegue mas. Atados a la daga, el jugador que subia disparo veia que sus orbes no cambiaban y no tenia forma de entender por que.")]
    [SerializeField] private float damagePerRangedLevelBonus = 0.3f;

    [Header("Mejora propia \"Orbe Orbital\" en la Tienda de Habilidades (tope 5, un solo botón — ver resumen de la clase arriba)")]
    [Tooltip("Frecuencia de daño y velocidad de giro suben juntas en los niveles 1, 3 y 4 de la mejora.")]
    [SerializeField] private float tickIntervalReductionPerStep = 0.2f;
    [SerializeField] private float orbitSpeedBonusPerStep = 0.25f;
    [Tooltip("Se suma una sola vez al llegar al nivel 4 de la mejora.")]
    [SerializeField] private float hitRadiusBonusAtLevel4 = 0.25f;
    [Tooltip("Orbes extra: +1 en el nivel 2, +2 más en el nivel 5.")]
    [SerializeField] private int orbCountBonusAtLevel2 = 1;
    [SerializeField] private int orbCountBonusAtLevel5 = 2;

    [Header("Visual — corazones rojos girando, envueltos en un fuego azul (solo estético)")]
    [SerializeField] private Sprite orbSprite;
    [SerializeField] private float orbScale = 0.55f;
    [SerializeField] private Color orbColor = Color.white;
    [SerializeField] private float spinDegreesPerSecond = 240f;
    [Tooltip("Ráfaga chica de partículas cada tanto en la posición de cada orbe activo — mismo truco que el fuego \"ambiente\" de BurningEffect, para que se sienta que están envueltos en llamas todo el tiempo.")]
    [SerializeField] private Color emberParticleColor = new Color(0.25f, 0.55f, 1f);
    [SerializeField] private float emberParticleInterval = 0.12f;
    [SerializeField] private int emberParticleCount = 2;
    [SerializeField] private float emberParticleSize = 0.09f;

    [Header("Indicador en el HUD (solo ícono, sin selección — es pasiva, siempre está activa sola)")]
    [SerializeField] private GameObject orbsHudRow;

    private GameObject[] orbs;
    private float angle;
    private float tickTimer;
    private float emberTimer;

    private void Awake()
    {
        int maxCount = Mathf.Max(1, orbCount) + orbCountBonusAtLevel2 + orbCountBonusAtLevel5;
        orbs = new GameObject[maxCount];
        for (int i = 0; i < orbs.Length; i++)
        {
            orbs[i] = CreateOrb();
            orbs[i].SetActive(false);
        }
    }

    private void OnDisable()
    {
        // Al morir, PlayerDeathHandler apaga este componente — que los
        // orbes desaparezcan con él en vez de quedar flotando quietos
        // alrededor de un jugador muerto.
        if (orbs == null) return;
        foreach (GameObject orb in orbs)
        {
            if (orb != null) orb.SetActive(false);
        }
    }

    /// <summary>Cuántos de los 3 niveles "de frecuencia/velocidad" (1, 3 y
    /// 4) ya están comprados — el mismo conteo alimenta tanto la frecuencia
    /// de daño como la velocidad de giro, así suben siempre JUNTAS.</summary>
    private int GetFrequencySpeedSteps()
    {
        int level = PlayerProgress.OrbitalOrbsUpgradePurchases;
        int steps = 0;
        if (level >= 1) steps++;
        if (level >= 3) steps++;
        if (level >= 4) steps++;
        return steps;
    }

    private float GetTickInterval()
    {
        return damageTickInterval / (1f + GetFrequencySpeedSteps() * tickIntervalReductionPerStep);
    }

    private float GetOrbitSpeed()
    {
        return orbitDegreesPerSecond * (1f + GetFrequencySpeedSteps() * orbitSpeedBonusPerStep);
    }

    /// <summary>+25% una sola vez, al llegar al nivel 4 de la mejora.</summary>
    private float GetHitRadius()
    {
        bool boosted = PlayerProgress.OrbitalOrbsUpgradePurchases >= 4;
        return boosted ? hitRadius * (1f + hitRadiusBonusAtLevel4) : hitRadius;
    }

    /// <summary>Orbes de base, +1 en el nivel 2, +2 más en el nivel 5.</summary>
    private int GetEffectiveOrbCount()
    {
        int level = PlayerProgress.OrbitalOrbsUpgradePurchases;
        int count = Mathf.Max(1, orbCount);
        if (level >= 2) count += orbCountBonusAtLevel2;
        if (level >= 5) count += orbCountBonusAtLevel5;
        return count;
    }

    private void Update()
    {
        bool unlocked = PlayerProgress.OrbitalOrbsUnlocked;
        if (orbsHudRow != null) orbsHudRow.SetActive(unlocked);

        int effectiveCount = GetEffectiveOrbCount();
        for (int i = 0; i < orbs.Length; i++)
        {
            orbs[i].SetActive(unlocked && i < effectiveCount);
        }

        if (!unlocked) return;

        angle += GetOrbitSpeed() * Time.deltaTime;
        Vector2 origin = transform.position;
        float angleStep = 360f / effectiveCount;

        for (int i = 0; i < effectiveCount; i++)
        {
            PositionOrb(orbs[i], origin, angle + angleStep * i);
        }

        emberTimer -= Time.deltaTime;
        if (emberTimer <= 0f)
        {
            emberTimer = emberParticleInterval;
            for (int i = 0; i < effectiveCount; i++)
            {
                ArrowFx.Burst(orbs[i].transform.position, emberParticleCount, emberParticleColor, emberParticleSize, 0.3f, 0.12f);
            }
        }

        // La partida todavia no empezo: ver `AbilityAutoFire`.
        if (AbilityAutoFire.Paused) return;

        tickTimer -= Time.deltaTime;
        if (tickTimer <= 0f)
        {
            tickTimer = GetTickInterval();
            float effHitRadius = GetHitRadius();
            for (int i = 0; i < effectiveCount; i++)
            {
                DamageNear(orbs[i].transform.position, effHitRadius);
            }
        }
    }

    private void PositionOrb(GameObject orb, Vector2 origin, float angleDeg)
    {
        float rad = angleDeg * Mathf.Deg2Rad;
        Vector2 pos = origin + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * orbitRadius;
        orb.transform.position = pos;
        orb.transform.Rotate(0f, 0f, spinDegreesPerSecond * Time.deltaTime);
    }

    private void DamageNear(Vector2 position, float hitRadius)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(position, hitRadius);
        float multiplier = 1f + PlayerProgress.DamagePurchases * damagePerRangedLevelBonus;

        foreach (Collider2D hit in hits)
        {
            // ====================== A LA CONEJA LA CURAN ======================
            //
            // EL PEDIDO
            //
            //   "La coneja tambien se cura de 1 hp en 1 hp cuando player tiene
            //    la habilidad orbes orbitales y alguno de estos orbes golpean
            //    a la coneja. En ningun lado se explica, a menos que player ya
            //    golpeo por primera vez con esta habilidad a la coneja: sale
            //    un texto +1hp verde igual al texto que sale al centro cuando
            //    player lo golpea con flecha electrificante."
            //
            // DE A UNO, Y SIN AVISO PREVIO. Es un secreto que se descubre
            // rozandola, y el unico momento en que el juego lo cuenta es
            // justo cuando pasa: ese "+1 HP" verde es toda la explicacion.
            // Por eso tiene que ser EL MISMO cartel que el del Centro
            // (`HitFeedback.ShowHealPopup`) — si fuera otro, el jugador
            // tendria que aprender dos cosas en vez de reconocer una.
            //
            // Va ANTES de buscar la vida del enemigo: la Coneja no es un
            // blanco valido para `EnemyTargeting`, asi que si no se
            // preguntara aca no pasaria nada en absoluto.
            if (TryHealRabbit(hit, position)) continue;

            Health health = EnemyTargeting.GetHealth(hit) ?? BreakableNear(hit);
            if (health == null) continue;

            int baseDamage = Mathf.Max(1, Mathf.RoundToInt(Random.Range(minDamage, maxDamage + 1) * multiplier));
            int damage = CritSystem.Roll(baseDamage, out bool isCrit);
            health.TakeDamage(damage, position, "Orbe Orbital", isCrit: isCrit);
            FreezeOnHitSystem.TryApply(health);
        }
    }

    /// <summary>Si lo que el orbe rozo es la Coneja, le devuelve un punto de
    /// vida. Devuelve true para que el orbe no siga buscando que lastimarle.
    ///
    /// SOLO LA COMPANIERA, no cualquier coneja: `EasterRabbit.Companion` ya
    /// contesta esa pregunta —y contesta null si la de este piso todavia no
    /// es tuya— asi que no hay una segunda definicion de "tu coneja".
    ///
    /// Y solo si le falta vida: con la barra llena el orbe no hace nada y no
    /// saca ningun cartel, que es lo que corresponde cuando no paso nada.</summary>
    private static bool TryHealRabbit(Collider2D hit, Vector2 point)
    {
        if (hit == null) return false;

        EasterRabbit rabbit = hit.GetComponentInParent<EasterRabbit>();
        if (rabbit == null || rabbit != EasterRabbit.Companion) return false;

        rabbit.HealFromOrb(point);

        return true;
    }

    /// <summary>Las cajas, cofres y libreros que el orbe roza.
    ///
    /// ====================== POR QUE NO VA EN EL EMBUDO DE SIEMPRE ======================
    ///
    /// `EnemyTargeting.GetHealth` contesta una pregunta concreta: "¿esto es un
    /// ENEMIGO valido?". Una caja de loot no lo es — es mobiliario con vida —
    /// y meterla ahi dentro la volveria blanco de las dieciocho cosas que
    /// pasan por ese embudo: el hielo, el rayo encadenado, la daga automatica
    /// del Centro, las explosiones. De golpe el Centro de Energia se pondria a
    /// apuñalar cofres y el rayo saltaria a las cajas en vez de al siguiente
    /// goblin.
    ///
    /// Los orbes son otra cosa: giran PEGADOS al jugador todo el rato, asi que
    /// lo que tocan es lo que el jugador decidio rozar. Que abran una caja al
    /// pasar es exactamente lo que uno espera de dos piedras girando a su
    /// alrededor — y no toca a nadie mas.
    ///
    /// SOLO `BreakableLootObjectBase`, que es la base de cajas, cofres y
    /// libreros. Los espejos (`BreakableMirror`) quedan fuera a proposito: no
    /// heredan de ahi, y romper uno sin querer por pasar cerca convertiria su
    /// castigo en un accidente imposible de evitar.</summary>
    private static Health BreakableNear(Collider2D hit)
    {
        BreakableLootObjectBase breakable = hit.GetComponentInParent<BreakableLootObjectBase>();
        if (breakable == null) return null;

        Health health = breakable.GetComponent<Health>();

        return (health != null && health.CurrentHealth > 0) ? health : null;
    }

    private GameObject CreateOrb()
    {
        GameObject go = new GameObject("OrbeOrbital");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = orbSprite != null ? orbSprite : GetFallbackOrbSprite();
        sr.color = orbColor;
        sr.sortingOrder = 6;
        go.transform.localScale = Vector3.one * orbScale;
        return go;
    }

    private static Sprite fallbackOrbSprite;

    /// <summary>Corazón rojo compartido con `EnergyCenterEffects` (ver
    /// `HeartSpriteFactory`) — mismo truco que el resto de los sprites
    /// placeholder de este juego, para no quedar sin arte propio mientras no
    /// se le asigne un Orb Sprite.</summary>
    private static Sprite GetFallbackOrbSprite()
    {
        if (fallbackOrbSprite != null) return fallbackOrbSprite;

        fallbackOrbSprite = HeartSpriteFactory.Build(32, new Color(0.85f, 0.08f, 0.12f), new Color(0.55f, 0.03f, 0.06f));
        return fallbackOrbSprite;
    }
}
