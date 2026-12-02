using System.Collections;
using UnityEngine;

/// <summary>
/// Proyectil "Hueso" compartido por las 2 habilidades de huesos (Hueso
/// Rebotante y Ráfaga de Huesos) — vuela en línea recta y REBOTA contra
/// goblins y contra obstáculos/paredes (capa "Obstacles"). No usa física
/// real de Unity para el rebote (nada de Rigidbody2D dinámico ni
/// PhysicsMaterial2D, para no empujar a los goblins por accidente ni pelear
/// con su propio movimiento) — en vez de eso, aproxima la normal de rebote
/// con `Collider2D.ClosestPoint` y refleja la dirección a mano, mismo
/// espíritu "manual" que el resto de las trayectorias de este juego
/// (Boomerang, Hacha Voladora, etc.).
///
/// Se destruye (con un fizzle de partículas, "perdiendo fuerza") apenas
/// pasa lo que ocurra primero: se le acaban los rebotes disponibles, o se
/// le acaba el tiempo de vida.
/// </summary>
public class BoneProjectile : MonoBehaviour
{
    private float speed;
    private int minDamage;
    private int maxDamage;
    private float damageMultiplier;
    private float hitRadius;
    private int bouncesLeft;
    private float lifeRemaining;
    private LayerMask obstacleLayerMask;
    private float spinDegreesPerSecond;
    private Color trailColor;
    private float trailChancePerFrame;
    private float trailSize;
    private float trailLifetime;

    private Vector2 direction;
    private Health lastHitGoblin;
    private float lastHitGoblinCooldown;
    private string sourceLabel;

    public void Launch(Vector2 origin, Vector2 dir, float speed, int minDamage, int maxDamage, float damageMultiplier,
        float hitRadius, int maxBounces, float maxLifetime, LayerMask obstacleLayerMask, Sprite sprite, float scale,
        float spinDegreesPerSecond, Color trailColor, float trailChancePerFrame, float trailSize, float trailLifetime,
        string sourceLabel = "Hueso")
    {
        this.sourceLabel = sourceLabel;
        transform.position = origin;
        direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : Random.insideUnitCircle.normalized;
        this.speed = speed;
        this.minDamage = minDamage;
        this.maxDamage = maxDamage;
        this.damageMultiplier = damageMultiplier;
        this.hitRadius = hitRadius;
        bouncesLeft = maxBounces;
        lifeRemaining = maxLifetime;
        this.obstacleLayerMask = obstacleLayerMask;
        this.spinDegreesPerSecond = spinDegreesPerSecond;
        this.trailColor = trailColor;
        this.trailChancePerFrame = trailChancePerFrame;
        this.trailSize = trailSize;
        this.trailLifetime = trailLifetime;

        SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = sprite != null ? sprite : GetFallbackBoneSprite();
        sr.sortingOrder = 6;
        transform.localScale = Vector3.one * scale;

        StartCoroutine(FlightRoutine());
    }

    private IEnumerator FlightRoutine()
    {
        while (true)
        {
            lifeRemaining -= Time.deltaTime;
            if (lifeRemaining <= 0f)
            {
                Fizzle();
                yield break;
            }

            if (lastHitGoblinCooldown > 0f)
            {
                lastHitGoblinCooldown -= Time.deltaTime;
                if (lastHitGoblinCooldown <= 0f) lastHitGoblin = null;
            }

            Vector2 pos = (Vector2)transform.position + direction * speed * Time.deltaTime;
            transform.position = pos;
            transform.Rotate(0f, 0f, spinDegreesPerSecond * Time.deltaTime);
            SpawnTrailParticle(pos);

            Health hitGoblin = FindGoblinAt(pos);
            if (hitGoblin != null && hitGoblin != lastHitGoblin)
            {
                Collider2D goblinCollider = hitGoblin.GetComponent<Collider2D>();
                DealDamage(pos, hitGoblin);
                lastHitGoblin = hitGoblin;
                lastHitGoblinCooldown = 0.15f;

                if (!TryBounce(pos, goblinCollider))
                {
                    Fizzle();
                    yield break;
                }

                yield return null;
                continue;
            }

            Collider2D obstacleHit = Physics2D.OverlapCircle(pos, hitRadius, obstacleLayerMask);
            if (obstacleHit != null)
            {
                if (!TryBounce(pos, obstacleHit))
                {
                    Fizzle();
                    yield break;
                }

                yield return null;
                continue;
            }

            yield return null;
        }
    }

    /// <summary>Devuelve false si ya no le quedan rebotes disponibles (hay que
    /// destruirlo). Si rebota, empuja la posición un toque hacia la nueva
    /// dirección para no quedar "pegado" rebotando en el mismo punto contra
    /// el mismo collider dos frames seguidos.</summary>
    private bool TryBounce(Vector2 pos, Collider2D hitCollider)
    {
        bouncesLeft--;
        if (bouncesLeft < 0) return false;

        Vector2 closest = hitCollider.ClosestPoint(pos);
        Vector2 normal = pos - closest;
        direction = (normal.sqrMagnitude > 0.0001f ? Vector2.Reflect(direction, normal.normalized) : -direction).normalized;

        transform.position += (Vector3)(direction * 0.12f);
        return true;
    }

    private void DealDamage(Vector2 pos, Health health)
    {
        if (health.CurrentHealth <= 0) return;

        int baseDamage = Mathf.Max(1, Mathf.RoundToInt(Random.Range(minDamage, maxDamage + 1) * damageMultiplier));
        int damage = CritSystem.Roll(baseDamage, out bool isCrit);
        health.TakeDamage(damage, pos, sourceLabel, isCrit: isCrit);
        FreezeOnHitSystem.TryApply(health);
    }

    // Estático (ver el mismo criterio en GoblinAI.separationBuffer) — esto
    // corre TODOS los frames por cada hueso en vuelo, y en una ráfaga puede
    // haber varios a la vez, así que evitar el array nuevo por llamada
    // importa bastante en rondas con mucho movimiento.
    private static readonly Collider2D[] hitBuffer = new Collider2D[8];

    private Health FindGoblinAt(Vector2 pos)
    {
        int hitCount = Physics2D.OverlapCircleNonAlloc(pos, hitRadius, hitBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            Health health = EnemyTargeting.GetHealth(hitBuffer[i]);
            if (health == null) continue;

            return health;
        }

        return null;
    }

    private void SpawnTrailParticle(Vector2 pos)
    {
        if (Random.value > trailChancePerFrame) return;
        ArrowFx.Burst(pos, 1, trailColor, trailSize, trailLifetime, 0.04f);
    }

    private void Fizzle()
    {
        ArrowFx.Burst(transform.position, 8, trailColor, trailSize * 1.6f, 0.25f, 0.15f);
        Destroy(gameObject);
    }

    private static Sprite fallbackBoneSprite;

    /// <summary>Silueta de hueso de perro generada por código (barra +
    /// 4 nudillos redondos en las puntas), mismo truco que el resto de los
    /// proyectiles de este juego.</summary>
    /// <summary>El dibujo del hueso, para quien necesite tirar uno que se
    /// vea IGUAL sin ser este proyectil.
    ///
    /// Lo usa el Esqueleto (ver `Skeleton`), cuyos huesos tienen que buscar al
    /// jugador y por eso viajan como `EnemyProjectile`. Que el dibujo salga de
    /// un solo lado es lo que hace que el jugador reconozca la rueda de huesos
    /// del enemigo como la suya — y que retocar el hueso lo retoque en los
    /// dos lugares.</summary>
    public static Sprite BoneSprite => GetFallbackBoneSprite();

    private static Sprite GetFallbackBoneSprite()
    {
        if (fallbackBoneSprite != null) return fallbackBoneSprite;

        const int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        Color boneColor = new Color(0.93f, 0.9f, 0.82f);
        Color shadeColor = new Color(0.72f, 0.69f, 0.6f);

        Vector2[] knobCenters =
        {
            new Vector2(7f, 11f), new Vector2(7f, 21f),
            new Vector2(25f, 11f), new Vector2(25f, 21f)
        };
        const float knobRadius = 5.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                bool isBar = p.x >= 7f && p.x <= 25f && p.y >= 13f && p.y <= 19f;

                bool isKnob = false;
                foreach (Vector2 knob in knobCenters)
                {
                    if (Vector2.Distance(p, knob) <= knobRadius) { isKnob = true; break; }
                }

                Color c = new Color(0f, 0f, 0f, 0f);
                if (isBar || isKnob)
                {
                    float distFromCenterY = Mathf.Abs(p.y - size / 2f);
                    c = distFromCenterY > 7f ? shadeColor : boneColor;
                }

                tex.SetPixel(x, y, c);
            }
        }

        tex.filterMode = FilterMode.Point;
        tex.Apply();

        fallbackBoneSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return fallbackBoneSprite;
    }
}
