using System.Collections;
using UnityEngine;

/// <summary>
/// Habilidad especial PASIVA "Vampiro Acompañante" — un familiar que sigue
/// de cerquita al jugador (con un poco de retraso suave + un flotecito de
/// arriba a abajo, para que se sienta vivo aunque el sprite todavía no
/// tenga animación de vuelo propia) y cada cierto tiempo le tira solo una
/// bola mágica al goblin más cercano — el jugador no hace nada, ni siquiera
/// tiene que apuntar.
///
/// El sprite del vampirito es generado por código por ahora (silueta chica
/// de murciélago/duende: cuerpo + alas + ojitos rojos) — a propósito
/// sencillo y sin animación, para poder probar la habilidad ya mismo; el
/// plan es reemplazarlo después por un sprite con animación de vuelo real
/// (ver `Vampire Sprite` en el Inspector, dejalo en None hasta entonces).
///
/// Mejora propia en la Tienda de Habilidades — UN solo botón, 5 niveles
/// (`PlayerProgress.VampireCompanionUpgradePurchases`), sin tocar el daño
/// (ese sigue en "Daño Distancia" de la tienda general):
/// - Niveles 1, 3 y 4: cooldown y velocidad de vuelo suben JUNTOS.
/// - Nivel 4, además: distancia máxima +30% y radio de golpe +25%.
/// - Nivel 2: +1 bola por lanzamiento. Nivel 5: +2 bolas más.
/// Cuando sale más de una bola, van con un pequeño abanico y retraso entre
/// ellas, igual que el Hueso Rebotante.
/// Ver GetEffectiveCooldown/GetVelocityMultiplier/GetMaxTravelDistance/
/// GetHitRadius/GetBoltCount.
/// </summary>
public class VampireCompanionAbility : MonoBehaviour
{
    [Header("Seguimiento (qué tan cerca se queda del jugador y cómo se mueve)")]
    [SerializeField] private Vector2 followOffset = new Vector2(0.7f, 0.5f);
    [Tooltip("Que tan rapido corrige su posicion. Subido: el platillo se mueve RAPIDO, a tirones, en vez de deslizarse. Es parte de que se lea como algo con reflejos y no como un globo atado al jugador.")]
    [SerializeField] private float followLerpSpeed = 11f;
    [SerializeField] private float bobHeight = 0.12f;
    [SerializeField] private float bobSpeed = 3f;

    [Header("Ataque (mejora propia \"Vampiro Acompañante\" en la Tienda de Habilidades — ya NO depende de \"Carga Flecha\")")]
    [SerializeField] private float castCooldown = 2.5f;
    [SerializeField] private float noTargetRetryDelay = 0.3f;
    [SerializeField] private float aimSearchRadius = 7f;

    [Header("Bola mágica (vuelo recto, un solo impacto)")]
    [SerializeField] private float boltSpeed = 8f;
    [SerializeField] private float maxTravelDistance = 10f;
    [SerializeField] private float hitRadius = 0.35f;
    [SerializeField] private float spinDegreesPerSecond = 360f;

    [Header("Mejora propia \"Vampiro Acompañante\" en la Tienda de Habilidades (tope 5, un solo botón — ver resumen de la clase arriba)")]
    [Tooltip("Cooldown y velocidad de vuelo suben juntos en los niveles 1, 3 y 4 de la mejora.")]
    [SerializeField] private float cooldownReductionPerStep = 0.15f;
    [SerializeField] private float velocityBonusPerStep = 0.2f;
    [Tooltip("Se suman una sola vez al llegar al nivel 4 de la mejora.")]
    [SerializeField] private float maxTravelDistanceBonusAtLevel4 = 0.3f;
    [SerializeField] private float hitRadiusBonusAtLevel4 = 0.25f;
    [Tooltip("Bolas extra por lanzamiento: +1 en el nivel 2, +2 más en el nivel 5.")]
    [SerializeField] private int boltCountBonusAtLevel2 = 1;
    [SerializeField] private int boltCountBonusAtLevel5 = 2;
    [Tooltip("Separación en grados y retraso entre bolas cuando se lanza más de una a la vez.")]
    [SerializeField] private float multiThrowAngleSpread = 10f;
    [SerializeField] private float minMultiThrowInterval = 0.05f;
    [SerializeField] private float maxMultiThrowInterval = 0.12f;

    [Header("Daño")]
    [SerializeField] private int minDamage = 2;
    [SerializeField] private int maxDamage = 4;

    [Header("Pega más fuerte con cada nivel comprado de \"Daño Distancia\" en la tienda (no depende de la ronda)")]
    [SerializeField] private float damagePerRangedLevelBonus = 0.28f;

    [Header("Visual del vampirito")]
    [Tooltip("Dejalo en None: si no hay sprite propio se usa el platillo volador dibujado por codigo (ver UfoSpriteFactory). El dibujo de murcielago quedo reemplazado por un marcianito verde en su nave, a pedido — el nombre interno sigue siendo Vampiro a proposito, porque esta en el enum de habilidades, en el progreso guardado y en la tienda.")]
    [SerializeField] private Sprite vampireSprite;

    [Header("Vuelo tambaleante del platillo")]
    [Tooltip("Cuantos cuadros por segundo pasan las luces del borde del platillo.")]
    [SerializeField] private float ufoFrameRate = 11f;
    [Tooltip("Cuanto se inclina de lado mientras vuela, en grados. La nave NO se mantiene horizontal: cabecea como si le costara estabilizarse, que es justo lo pedido.")]
    [SerializeField] private float ufoTiltDegrees = 17f;
    [Tooltip("Velocidad del cabeceo. Alta y DESALINEADA del rebote vertical a proposito: si los dos ciclos coincidieran, el tambaleo se veria como un vaiven prolijo en vez de como algo inestable.")]
    [SerializeField] private float ufoTiltSpeed = 7.3f;
    [Tooltip("Temblor, en unidades de mundo, que se le suma a la posicion cada cuadro. Chico: es un tiritar, no un terremoto.")]
    [SerializeField] private float ufoJitter = 0.035f;

    [Header("Sombra en el piso — la que hace que se LEA como que vuela")]
    [SerializeField] private float ufoShadowWidth = 0.5f;
    [SerializeField] private float ufoShadowHeight = 0.2f;
    [Tooltip("A que altura por debajo del platillo se dibuja la sombra. Es FIJA respecto del piso, no del platillo: una sombra que sube y baja con el cuerpo se pega a el y deja de contar altura (mismo truco que el Centro de Energia y los goblins).")]
    [SerializeField] private float ufoShadowDrop = 0.55f;
    [SerializeField] private Color ufoShadowColor = new Color(0f, 0f, 0f, 0.4f);

    [Header("Particulas de luz del platillo")]
    [SerializeField] private float ufoSparkInterval = 0.09f;
    [SerializeField] private int ufoSparkCount = 3;
    [SerializeField] private Color ufoSparkColor = new Color(0.6f, 1f, 0.7f);
    [SerializeField] private float vampireScale = 0.5f;

    [Header("Visual de la bola mágica")]
    [SerializeField] private Sprite boltSprite;
    [SerializeField] private float boltScale = 0.3f;
    [SerializeField] private Color boltColor = new Color(0.55f, 0.15f, 0.65f);
    [SerializeField] private Color trailColor = new Color(0.7f, 0.25f, 0.85f);
    [SerializeField] [Range(0f, 1f)] private float trailChancePerFrame = 0.5f;

    [Header("Indicador en el HUD (solo ícono, sin selección — es pasiva, siempre está activa sola)")]
    [SerializeField] private GameObject vampireHudRow;

    [Header("Referencias (se autocompletan solas si las dejás en None)")]
    [SerializeField] private PlayerController playerController;

    private GameObject companion;
    private SpriteRenderer companionSr;
    private float cooldownTimer;
    private float bobTimer;
    private float ufoFrameTimer;
    private int ufoFrame;
    private float ufoSparkTimer;
    private Transform ufoShadow;
    private SpriteRenderer ufoShadowSr;

    private void Awake()
    {
        if (playerController == null) playerController = GetComponent<PlayerController>();

        companion = new GameObject("VampiroAcompanante");
        companionSr = companion.AddComponent<SpriteRenderer>();
        companionSr.sprite = vampireSprite != null ? vampireSprite : UfoSpriteFactory.Still;
        companionSr.sortingOrder = 7;
        companion.transform.localScale = Vector3.one * vampireScale;
        companion.transform.position = transform.position;

        BuildUfoShadow();

        companion.SetActive(false);
    }

    private void OnDisable()
    {
        // Al morir, PlayerDeathHandler apaga este componente — que el
        // vampirito desaparezca con él en vez de quedar flotando quieto.
        if (companion != null) companion.SetActive(false);
    }

    private void Update()
    {
        bool unlocked = PlayerProgress.VampireCompanionUnlocked;
        if (vampireHudRow != null) vampireHudRow.SetActive(unlocked);

        companion.SetActive(unlocked);
        if (!unlocked) return;

        UpdateFollow();

        // La partida todavia no empezo: ver `AbilityAutoFire`.
        if (AbilityAutoFire.Paused) return;

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer > 0f) return;

        Health target = FindNearestGoblin(companion.transform.position);
        if (target == null)
        {
            cooldownTimer = noTargetRetryDelay;
            return;
        }

        cooldownTimer = GetEffectiveCooldown();
        StartCoroutine(CastSequenceRoutine(target));
    }

    private void UpdateFollow()
    {
        bobTimer += Time.deltaTime * bobSpeed;

        Vector2 facing = playerController != null ? playerController.FacingDirection : Vector2.down;
        float sideSign = facing.x >= 0f ? 1f : -1f;

        // EL PUNTO AL QUE VA SE MUEVE SOLO. Antes era un offset fijo respecto
        // del jugador, asi que el acompanante quedaba clavado en el mismo lugar
        // relativo — se leia como un objeto atado con un palo. Ahora el destino
        // deriva en circulos lentos y desfasados entre X e Y, de modo que el
        // platillo nunca termina de llegar y siempre esta corrigiendo.
        //
        // Las frecuencias (0.8 y 1.31) no son multiplos entre si a proposito: si
        // lo fueran, el recorrido se cerraria en una figura repetida y el ojo la
        // reconoceria enseguida.
        Vector2 wander = new Vector2(
            Mathf.Sin(bobTimer * 0.8f) * followOffset.x * 0.55f,
            Mathf.Sin(bobTimer * 1.31f) * followOffset.y * 0.7f);

        Vector2 desired = (Vector2)transform.position
            + new Vector2(followOffset.x * sideSign, followOffset.y)
            + wander;

        desired.y += Mathf.Sin(bobTimer) * bobHeight;

        companion.transform.position = Vector2.Lerp(companion.transform.position, desired, followLerpSpeed * Time.deltaTime);

        if (companionSr != null) companionSr.flipX = sideSign < 0f;

        UpdateUfoFlight();
    }

    /// <summary>Cuántos de los 3 niveles "de cooldown/velocidad" (1, 3 y 4)
    /// ya están comprados — el mismo conteo alimenta cooldown y velocidad,
    /// así suben siempre JUNTOS.</summary>
    private int GetCooldownVelocitySteps()
    {
        int level = PlayerProgress.VampireCompanionUpgradePurchases;
        int steps = 0;
        if (level >= 1) steps++;
        if (level >= 3) steps++;
        if (level >= 4) steps++;
        return steps;
    }

    private float GetEffectiveCooldown()
    {
        return castCooldown / (1f + GetCooldownVelocitySteps() * cooldownReductionPerStep);
    }

    private float GetVelocityMultiplier()
    {
        return 1f + GetCooldownVelocitySteps() * velocityBonusPerStep;
    }

    /// <summary>+30% una sola vez, al llegar al nivel 4 de la mejora.</summary>
    private float GetMaxTravelDistance()
    {
        bool boosted = PlayerProgress.VampireCompanionUpgradePurchases >= 4;
        return boosted ? maxTravelDistance * (1f + maxTravelDistanceBonusAtLevel4) : maxTravelDistance;
    }

    /// <summary>+25% una sola vez, al llegar al nivel 4 de la mejora.</summary>
    private float GetHitRadius()
    {
        bool boosted = PlayerProgress.VampireCompanionUpgradePurchases >= 4;
        return boosted ? hitRadius * (1f + hitRadiusBonusAtLevel4) : hitRadius;
    }

    /// <summary>1 bola de base, +1 en el nivel 2, +2 más en el nivel 5 (4
    /// en total al máximo).</summary>
    private int GetBoltCount()
    {
        int level = PlayerProgress.VampireCompanionUpgradePurchases;
        int count = 1;
        if (level >= 2) count += boltCountBonusAtLevel2;
        if (level >= 5) count += boltCountBonusAtLevel5;
        return count;
    }

    /// <summary>Reparte "count" bolas en abanico alrededor de la dirección
    /// al objetivo, una tras otra con un pequeño retraso al azar entre cada
    /// una — igual patrón que el Hueso Rebotante.</summary>
    private IEnumerator CastSequenceRoutine(Health target)
    {
        Vector2 origin = companion.transform.position;
        Vector2 baseDir = (Vector2)target.transform.position - origin;
        baseDir = baseDir.sqrMagnitude > 0.0001f ? baseDir.normalized : Random.insideUnitCircle.normalized;

        int count = GetBoltCount();
        float velocityMultiplier = GetVelocityMultiplier();
        float effMaxTravelDistance = GetMaxTravelDistance();
        float effHitRadius = GetHitRadius();
        float baseAngleDeg = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;
        float[] offsets = GetAngleOffsets(count, multiThrowAngleSpread);

        for (int i = 0; i < count; i++)
        {
            float angleRad = (baseAngleDeg + offsets[i]) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));
            CastBolt(origin, dir, velocityMultiplier, effMaxTravelDistance, effHitRadius);

            if (i < count - 1) yield return new WaitForSeconds(Random.Range(minMultiThrowInterval, maxMultiThrowInterval));
        }
    }

    /// <summary>Reparte "count" direcciones en abanico, centrado en 0°,
    /// separadas por Multi Throw Angle Spread entre sí (1 = sin abanico, va
    /// derecho al objetivo).</summary>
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

    private void CastBolt(Vector2 origin, Vector2 dir, float velocityMultiplier, float maxTravelDistance, float hitRadius)
    {
        GameObject go = new GameObject("BolaVampirica");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = boltSprite != null ? boltSprite : GetFallbackBoltSprite();
        sr.color = boltColor;
        sr.sortingOrder = 6;
        go.transform.position = origin;
        go.transform.localScale = Vector3.one * boltScale;

        StartCoroutine(BoltRoutine(go, origin, dir, velocityMultiplier, maxTravelDistance, hitRadius));
    }

    private IEnumerator BoltRoutine(GameObject go, Vector2 origin, Vector2 dir, float velocityMultiplier, float maxTravelDistance, float hitRadius)
    {
        float multiplier = 1f + PlayerProgress.DamagePurchases * damagePerRangedLevelBonus;
        float speed = boltSpeed * velocityMultiplier;
        float traveled = 0f;

        while (traveled < maxTravelDistance)
        {
            traveled += speed * Time.deltaTime;
            Vector2 pos = origin + dir * traveled;
            go.transform.position = pos;
            go.transform.Rotate(0f, 0f, spinDegreesPerSecond * Time.deltaTime);

            if (Random.value < trailChancePerFrame)
            {
                ArrowFx.Burst(pos, 1, trailColor, 0.08f, 0.2f, 0.04f);
            }

            Health hitGoblin = FindGoblinAt(pos, hitRadius);
            if (hitGoblin != null)
            {
                if (hitGoblin.CurrentHealth > 0)
                {
                    int baseDamage = Mathf.Max(1, Mathf.RoundToInt(Random.Range(minDamage, maxDamage + 1) * multiplier));
                    int damage = CritSystem.Roll(baseDamage, out bool isCrit);
                    hitGoblin.TakeDamage(damage, pos, "Vampiro", isCrit: isCrit);
                    FreezeOnHitSystem.TryApply(hitGoblin);
                }

                ArrowFx.Burst(pos, 14, boltColor, 0.16f, 0.3f, 0.2f);
                Destroy(go);
                yield break;
            }

            yield return null;
        }

        Destroy(go);
    }

    private Health FindGoblinAt(Vector2 position, float hitRadius)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(position, hitRadius);
        foreach (Collider2D hit in hits)
        {
            Health health = EnemyTargeting.GetHealth(hit);
            if (health == null) continue;

            return health;
        }

        return null;
    }

    private Health FindNearestGoblin(Vector2 origin)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, aimSearchRadius);

        Health nearest = null;
        float nearestDist = float.MaxValue;

        foreach (Collider2D hit in hits)
        {
            Health health = EnemyTargeting.GetHealth(hit);
            if (health == null) continue;

            float dist = Vector2.Distance(origin, hit.transform.position);
            if (dist < nearestDist)
            {
                nearestDist = dist;
                nearest = health;
            }
        }

        return nearest;
    }

    // --- Visuales generados por código (placeholders hasta tener arte propio) ---

    /// <summary>El tambaleo, el temblor, las luces y las chispas.
    ///
    /// NO ES UN ADORNO: es la diferencia entre una nave y un sticker. Un
    /// platillo que se desplaza perfectamente horizontal se lee como una imagen
    /// pegada a la pantalla; uno que cabecea y tirita se lee como una maquina
    /// que apenas se sostiene en el aire, que es exactamente lo pedido.
    ///
    /// Las tres piezas, y por que cada una:
    ///
    /// - **El cabeceo** (`ufoTiltDegrees`) va a una velocidad DISTINTA de la del
    ///   rebote vertical que ya hacia el acompanante. Esa desalineacion es el
    ///   truco entero: si los dos ciclos coincidieran, el resultado seria un
    ///   vaiven prolijo y repetitivo. Desfasados, el movimiento nunca se repite
    ///   igual y se lee como inestable de verdad.
    /// - **El temblor** (`ufoJitter`) se suma DESPUES del seguimiento suave, asi
    ///   que no pelea con el: el platillo sigue yendo adonde tiene que ir, pero
    ///   vibrando por el camino.
    /// - **Las chispas** salen del platillo hacia abajo, como si perdiera luz
    ///   por los bordes.</summary>
    private void UpdateUfoFlight()
    {
        if (companionSr == null) return;

        // Las luces del borde corriendo.
        ufoFrameTimer += Time.deltaTime;
        if (ufoFrameTimer >= 1f / Mathf.Max(1f, ufoFrameRate))
        {
            ufoFrameTimer = 0f;
            ufoFrame = (ufoFrame + 1) % UfoSpriteFactory.Frames.Length;
            companionSr.sprite = UfoSpriteFactory.Frames[ufoFrame];
        }

        // El cabeceo: dos senos de frecuencias que no son multiplos entre si,
        // para que el angulo no vuelva a pasar dos veces por lo mismo.
        float tilt = Mathf.Sin(Time.time * ufoTiltSpeed) * 0.65f
            + Mathf.Sin(Time.time * ufoTiltSpeed * 1.77f) * 0.35f;

        companion.transform.rotation = Quaternion.Euler(0f, 0f, tilt * ufoTiltDegrees);

        // El tiritar.
        if (ufoJitter > 0f)
        {
            companion.transform.position += (Vector3)(Random.insideUnitCircle * ufoJitter);
        }

        UpdateUfoShadow();

        ufoSparkTimer -= Time.deltaTime;
        if (ufoSparkTimer <= 0f)
        {
            ufoSparkTimer = ufoSparkInterval;
            ArrowFx.Burst(companion.transform.position, ufoSparkCount, ufoSparkColor, 0.1f, 0.35f, 0.25f);
        }
    }

    /// <summary>La sombra del platillo, en el piso.
    ///
    /// Cuelga del acompanante pero se la reposiciona a mano cada cuadro para
    /// que NO herede ni su rotacion ni su rebote vertical: una sombra que
    /// cabecea con la nave esta pegada a la nave, y entonces no cuenta altura.
    /// Lo unico que la hace leerse como sombra es quedarse abajo, quieta y
    /// horizontal mientras el cuerpo se mueve — mismo criterio que la del
    /// Centro de Energia y la de los goblins.</summary>
    private void BuildUfoShadow()
    {
        GameObject obj = new GameObject("SombraDelPlatillo");
        obj.transform.SetParent(companion.transform, false);

        ufoShadowSr = obj.AddComponent<SpriteRenderer>();
        ufoShadowSr.sprite = GetUfoShadowSprite();
        ufoShadowSr.color = ufoShadowColor;
        ufoShadowSr.sortingOrder = companionSr != null ? companionSr.sortingOrder - 2 : 5;

        ufoShadow = obj.transform;
    }

    private void UpdateUfoShadow()
    {
        if (ufoShadow == null) return;

        ufoShadow.position = new Vector3(companion.transform.position.x,
            companion.transform.position.y - ufoShadowDrop, 0f);

        ufoShadow.rotation = Quaternion.identity;

        // Dividido por la escala del padre: la sombra cuelga del platillo, que
        // esta escalado a `vampireScale`, asi que una escala local cruda saldria
        // multiplicada por ese valor y la sombra terminaria a la mitad del
        // tamano pedido. Mismo ajuste que hace `GoblinAI.EnsureHealthBar`.
        float parentScale = Mathf.Abs(companion.transform.localScale.x) > 0.0001f
            ? companion.transform.localScale.x
            : 1f;

        ufoShadow.localScale = new Vector3(ufoShadowWidth / parentScale, ufoShadowHeight / parentScale, 1f);
    }

    private static Sprite ufoShadowSprite;

    /// <summary>Mismo ovalo solido pixeleado que usan todas las sombras del
    /// juego. Se genera una sola vez y se comparte.</summary>
    private static Sprite GetUfoShadowSprite()
    {
        if (ufoShadowSprite != null) return ufoShadowSprite;

        const int size = 16;
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size);

        Vector2 center = new Vector2(size / 2f, size / 2f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - center.x) / (size * 0.5f);
                float dy = (y + 0.5f - center.y) / (size * 0.5f);
                if (dx * dx + dy * dy <= 1f) tex.SetPixel(x, y, Color.white);
            }
        }

        tex.Apply();
        ufoShadowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);

        return ufoShadowSprite;
    }

    // Aca vivia el dibujo del murcielago (`GetFallbackVampireSprite`). Se
    // elimino al reemplazarlo por el platillo volador: ya no lo llamaba nadie, y
    // dejar cincuenta lineas de pixeles muertos solo invita a que alguien las
    // reviva por error mas adelante. Si hiciera falta volver, esta en el
    // historial — ver `UfoSpriteFactory` para el dibujo actual.

    private static Sprite fallbackBoltSprite;

    private static Sprite GetFallbackBoltSprite()
    {
        if (fallbackBoltSprite != null) return fallbackBoltSprite;

        const int size = 16;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float maxRadius = size / 2f - 1f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                Color c;
                if (dist > maxRadius)
                {
                    c = new Color(0f, 0f, 0f, 0f);
                }
                else
                {
                    float t = dist / maxRadius;
                    c = Color.Lerp(Color.white, new Color(0.6f, 0.6f, 0.6f), t);
                }

                tex.SetPixel(x, y, c);
            }
        }

        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();

        fallbackBoltSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return fallbackBoltSprite;
    }
}
