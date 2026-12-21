using System.Collections;
using UnityEngine;

/// <summary>
/// Una estrella del Ninja del Sol en vuelo.
///
/// ====================== EL TRAMO SE REVISA BARRIDO, NO POR PUNTOS ======================
///
/// Vuela a 16 losetas por segundo: a 60 cuadros son 0.27 losetas por cuadro,
/// y en una caída de cuadros son el doble o el triple. Preguntando sólo
/// "¿hay algo donde caí?" —que es lo que hace el hueso rebotante— una pared
/// de media loseta de grosor se le pasa de largo entre dos cuadros.
///
/// Así que cada cuadro se barre el TRAMO entero con `CircleCast`, igual que
/// la flecha, que pide `CollisionDetectionMode2D.Continuous` justamente por
/// esto. Es también lo que hace que una puerta que se cierra después del
/// disparo la intercepte: el barrido pregunta por el estado de AHORA, no por
/// el de cuando salió.
///
/// ====================== QUÉ ES UN BLANCO Y QUÉ ES UN SÓLIDO ======================
///
/// Los dos salen del MISMO barrido, ordenados por distancia, y el primero que
/// clasifique decide — si hay una caja entre la estrella y el goblin, gana la
/// caja.
///
/// - BLANCO: lo que `SunNinjaTargets` acepta. Enemigos que se mueven.
/// - SÓLIDO: lo que corta el paso sin recibir daño. Paredes, cajas, espejos,
///   puertas. La estrella se cae ahí mismo y no le hace nada al objeto
///   (pedido explícito: "el contacto con geometría no inflige daño").
/// - NI UNO NI OTRO: se ignora y la estrella sigue. El jugador, el loot, los
///   huecos, los aliados convertidos y el Centro de Energía. Un aliado al que
///   el jugador acaba de pasarse de bando no puede además taparle el tiro.
/// </summary>
public class SunNinjaStar : MonoBehaviour
{
    /// <summary>Radio del barrido, en losetas. Chico: la estrella mide poco
    /// más de media loseta y lo que se busca es que pegue donde se ve que
    /// pega, no un imán.</summary>
    private const float SweepRadius = 0.22f;

    /// <summary>Lo que gira, en grados por segundo. Rápido a propósito: es lo
    /// que la hace leerse como una estrella arrojadiza y no como un
    /// adorno.</summary>
    private const float SpinDegreesPerSecond = 900f;

    /// <summary>Cada cuánto suelta un píxel de estela, en segundos de juego.
    /// Por TIEMPO y no por cuadro: por cuadro, la estela se espesa en las
    /// máquinas rápidas y se corta en las lentas.</summary>
    private const float TrailInterval = 0.025f;

    private const float TrailSize = 0.06f;
    private const float TrailLifetime = 0.16f;

    /// <summary>Lo que tarda en desvanecerse donde cayó.</summary>
    private const float FadeSeconds = 0.35f;

    /// <summary>Cuánto rebota al chocar contra un sólido, en losetas. Un
    /// gesto, no un rebote de verdad: la estrella no sigue viva después.</summary>
    private const float BounceDistance = 0.22f;

    private SpriteRenderer sprite;
    private Vector2 direction;
    private float speed;
    private float rangeRemaining;
    private int damage;
    private SunNinjaStarType starType;

    /// <summary>A quién ya le pegó. Un actor puede tener varios colliders
    /// —cuerpo, hurtbox de proyectiles, hijos— y sin esto el mismo barrido le
    /// cobraría dos veces el mismo golpe.</summary>
    private Health alreadyHit;

    private bool spent;
    private float trailTimer;

    /// <summary>El barrido devuelve varios; el array se reusa para no pedir
    /// memoria nueva sesenta veces por segundo por cada estrella en vuelo.</summary>
    private static readonly RaycastHit2D[] SweepBuffer = new RaycastHit2D[16];

    public static SunNinjaStar Launch(Vector2 origin, Vector2 direction, float speed,
        float range, int damage, SunNinjaStarType type)
    {
        GameObject obj = new GameObject("EstrellaNinjaDelSol");
        obj.transform.position = origin;

        SunNinjaStar star = obj.AddComponent<SunNinjaStar>();

        star.sprite = obj.AddComponent<SpriteRenderer>();
        star.sprite.sprite = SunNinjaArt.Star(type);

        // Por encima del piso y de los cuerpos, como el resto de los
        // proyectiles del jugador (ver `BoneProjectile`).
        star.sprite.sortingOrder = 6;

        star.direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        star.speed = speed;
        star.rangeRemaining = range;
        star.damage = damage;
        star.starType = type;

        star.StartCoroutine(star.FlightRoutine());

        return star;
    }

    /// <summary>El vuelo.
    ///
    /// EN TIEMPO DE JUEGO (`Time.deltaTime` y no `unscaledDeltaTime`): la
    /// pausa tiene que congelar la estrella a media trayectoria, que es lo
    /// que se pidió para toda la habilidad.</summary>
    private IEnumerator FlightRoutine()
    {
        while (!spent)
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                yield return null;
                continue;
            }

            float step = Mathf.Min(speed * dt, rangeRemaining);
            Vector2 from = transform.position;

            if (step <= 0f)
            {
                // Se le acabó el alcance sin pegarle a nada: la misma salida
                // visual que contra un sólido, sin impacto (pedido).
                yield return Land(Vector2.zero);
                yield break;
            }

            if (TryResolveSweep(from, step, out Vector2 point, out Vector2 normal,
                out Health victim))
            {
                transform.position = point;

                if (victim != null) Strike(point, victim);
                else yield return Land(normal);

                if (victim == null) yield break;

                // A un enemigo se le pega UNA vez y la estrella termina ahí:
                // no atraviesa. La caída se hace desde el punto del golpe.
                yield return Land(Vector2.zero);
                yield break;
            }

            transform.position = from + direction * step;
            rangeRemaining -= step;

            transform.Rotate(0f, 0f, SpinDegreesPerSecond * dt);

            trailTimer -= dt;
            if (trailTimer <= 0f)
            {
                trailTimer = TrailInterval;
                ArrowFx.Burst(transform.position, 1, SunNinjaArt.TrailColor,
                    TrailSize, TrailLifetime, 0.03f);
            }

            yield return null;
        }
    }

    /// <summary>Barre el tramo y contesta con lo PRIMERO que se cruzó.
    ///
    /// `CircleCastAll` no garantiza orden, así que se compara distancia a
    /// mano en vez de confiar en el índice: el primero del array puede ser la
    /// pared del fondo.</summary>
    private bool TryResolveSweep(Vector2 from, float step, out Vector2 point,
        out Vector2 normal, out Health victim)
    {
        point = from;
        normal = Vector2.zero;
        victim = null;

        int count = Physics2D.CircleCastNonAlloc(from, SweepRadius, direction,
            SweepBuffer, step);

        float best = float.MaxValue;
        bool found = false;

        for (int i = 0; i < count; i++)
        {
            RaycastHit2D hit = SweepBuffer[i];
            if (hit.collider == null) continue;
            if (hit.distance > best) continue;

            Health target = SunNinjaTargets.Resolve(hit.collider);
            bool solid = target == null && SunNinjaTargets.IsSolid(hit.collider);

            if (target == null && !solid) continue;
            if (target != null && target == alreadyHit) continue;

            best = hit.distance;
            found = true;
            victim = target;

            // `hit.point` viene en cero cuando el barrido arranca YA adentro
            // del collider (pasa con una puerta que se cierra encima de la
            // estrella). Ahí el punto bueno es donde está.
            point = hit.point == Vector2.zero ? from : hit.point;
            normal = hit.normal;
        }

        return found;
    }

    /// <summary>El golpe: daño por el sistema de siempre y, recién después, el
    /// efecto de la variante.
    ///
    /// EL ORDEN IMPORTA Y ES EL DEL PEDIDO: "aplica el efecto especial después
    /// de un golpe aceptado y si la víctima sigue viva". Un enemigo al que
    /// esta misma estrella acaba de matar no tiene que salir corriendo hacia
    /// un rastro falso.</summary>
    private void Strike(Vector2 point, Health victim)
    {
        alreadyHit = victim;

        victim.TakeDamage(damage, point, SunNinjaAbility.SourceName,
            SunNinjaArt.Star(starType));

        ArrowFx.Burst(point, 10, SunNinjaArt.SparkColor, 0.1f, 0.3f, 0.45f);

        if (victim.CurrentHealth > 0) SunNinjaEffects.Apply(starType, victim, point);
    }

    /// <summary>Se cae donde está: deja de poder dañar EN EL ACTO, rebota un
    /// poco y se apaga.
    ///
    /// Lo primero es `spent`: mientras se desvanece sigue existiendo como
    /// objeto, y sin la bandera el barrido del cuadro siguiente la haría
    /// pegar de nuevo.
    ///
    /// NO QUEDA NADA PARA RECOGER, que es lo que la separa de una flecha: la
    /// flecha clavada es munición y ésta es basura luminosa. Por eso no lleva
    /// ni `PickupBase` ni collider — no hay nada que apagar, porque nunca se
    /// le puso.</summary>
    private IEnumerator Land(Vector2 normal)
    {
        spent = true;

        Vector2 away = normal.sqrMagnitude > 0.0001f
            ? normal.normalized
            : -direction;

        Vector2 start = transform.position;
        Vector2 end = start + away * BounceDistance;

        ArrowFx.Burst(start, 5, SunNinjaArt.TrailColor, TrailSize * 1.4f, 0.22f, 0.12f);

        float elapsed = 0f;
        Color baseColor = sprite != null ? sprite.color : Color.white;

        while (elapsed < FadeSeconds)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / FadeSeconds);

            transform.position = Vector2.Lerp(start, end, Mathf.Sqrt(t));
            transform.Rotate(0f, 0f, SpinDegreesPerSecond * 0.25f * Time.deltaTime);

            if (sprite != null)
            {
                baseColor.a = 1f - t;
                sprite.color = baseColor;
            }

            yield return null;
        }

        Destroy(gameObject);
    }
}
