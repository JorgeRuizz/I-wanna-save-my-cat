using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// El ataque de rayos de la Grieta: andanadas de esferas moradas que rebotan
/// por la sala (ver `RiftBolt`).
///
/// ES EL SEXTO ATAQUE DEL PORTAL y entra como entraron los otros cinco: un
/// valor en el enum de `RiftAttackController` y un `case`. No hizo falta tocar
/// el sorteo, ni el cooldown, ni la regla de "uno por vez" — el contrato
/// `IRiftAttack` ya decía todo lo que el controlador necesita saber.
///
/// ================== POR QUÉ TRES PATRONES Y NO UNO ==================
///
/// Se pidió que los patrones varíen "para dificultar que el jugador prediga y
/// esquive todos los proyectiles de la misma manera", y eso no se consigue
/// aleatorizando ángulos: con direcciones al azar, TODAS las andanadas se
/// esquivan igual —caminando perpendicular— porque ninguna tiene forma. Lo que
/// cambia cómo se esquiva es la FORMA del conjunto:
///
/// - **El abanico** apunta al jugador y abre un cono. Se esquiva de costado,
///   nunca hacia atrás.
/// - **La corona** sale en todas las direcciones a la vez. De costado no sirve:
///   hay que buscar el hueco entre dos rayos.
/// - **El molinete** sale de a uno girando. No se esquiva: se CAMINA, siguiendo
///   el hueco que va girando.
///
/// Tres formas que piden tres reacciones distintas. Esa es la variedad que se
/// pidió; el azar solo decide cuál toca.
///
/// LAS ANDANADAS SE ESPACIAN para que la sala no se llene: entre una y otra
/// hay una pausa, así que el jugador siempre tiene un momento para
/// recolocarse. Un ataque que no deja respirar no es difícil, es imposible.
/// </summary>
public class RiftBoltAttack : MonoBehaviour, IRiftAttack
{
    private enum Pattern
    {
        Abanico,
        Corona,
        Molinete,
    }

    /// <summary>Cuántas andanadas tira el portal por ataque.</summary>
    private static readonly Vector2Int VolleyCount = new Vector2Int(2, 4);

    /// <summary>La pausa entre andanadas. Ver el comentario de la clase: es el
    /// aire que el jugador necesita para recolocarse.</summary>
    private static readonly Vector2 VolleyGap = new Vector2(1.5f, 2.4f);

    /// <summary>Cuántos rayos tiene cada forma.</summary>
    private const int FanBolts = 5;
    private const int CrownBolts = 10;
    private const int PinwheelBolts = 8;

    /// <summary>La abertura del abanico, en grados.</summary>
    private const float FanSpread = 55f;

    /// <summary>Entre rayo y rayo del molinete. Es lo que lo convierte en algo
    /// que se camina en vez de esquivarse.</summary>
    private const float PinwheelInterval = 0.11f;

    private Tilemap walls;
    private Transform player;

    private int volleysLeft;
    private float gapRemaining;
    private float tension01;
    private float rangeMultiplier = 1f;

    private readonly List<RiftBolt> live = new List<RiftBolt>();

    /// <summary>Para el controlador, el ataque sigue corriendo mientras queden
    /// andanadas por salir O rayos dando vueltas.
    ///
    /// LOS DOS, Y NO SOLO LAS ANDANADAS: un rayo puede estar rebotando varios
    /// segundos después de la última. Si el ataque se diera por terminado ahí,
    /// el portal podría lanzar otra tormenta encima y la sala quedaría
    /// impracticable por un bug de ritmo.</summary>
    public bool IsRunning => volleysLeft > 0 || LiveBolts() > 0;

    public static RiftBoltAttack Launch(Vector2 riftPosition, float tension = 0f)
    {
        GameObject obj = new GameObject("AtaqueDeRayos");
        obj.transform.position = riftPosition;

        RiftBoltAttack attack = obj.AddComponent<RiftBoltAttack>();
        attack.tension01 = Mathf.Clamp01(tension);
        attack.rangeMultiplier = RiftAttackController.RangeMultiplierAt(riftPosition);
        attack.Begin();

        return attack;
    }

    private void Begin()
    {
        walls = FindTilemap("Tilemap");

        GameObject playerObj = GameObject.FindWithTag("Player");
        player = playerObj != null ? playerObj.transform : null;

        volleysLeft = Random.Range(VolleyCount.x, VolleyCount.y + 1);

        // La primera sale casi enseguida: el jugador tiene que poder atar el
        // golpe que le dio al portal con lo que le viene encima.
        gapRemaining = 0.35f * Mathf.Lerp(1f, 0.7f, tension01);
    }

    private static Tilemap FindTilemap(string name)
    {
        GameObject obj = GameObject.Find(name);
        return obj != null ? obj.GetComponent<Tilemap>() : null;
    }

    private void Update()
    {
        if (volleysLeft > 0)
        {
            gapRemaining -= Time.deltaTime;

            if (gapRemaining <= 0f)
            {
                volleysLeft--;
                gapRemaining = Random.Range(VolleyGap.x, VolleyGap.y)
                    * Mathf.Lerp(1f, 0.7f, tension01);

                FireVolley((Pattern)Random.Range(0, System.Enum.GetValues(typeof(Pattern)).Length));
            }

            return;
        }

        // Sin andanadas pendientes, el objeto se queda hasta que el último
        // rayo se apague — ver `IsRunning`.
        if (LiveBolts() == 0) Destroy(gameObject);
    }

    private int LiveBolts()
    {
        for (int i = live.Count - 1; i >= 0; i--)
        {
            if (live[i] == null) live.RemoveAt(i);
        }

        return live.Count;
    }

    private void FireVolley(Pattern pattern)
    {
        switch (pattern)
        {
            case Pattern.Abanico:
                FireFan();
                break;

            case Pattern.Corona:
                FireCrown();
                break;

            default:
                StartCoroutine(FirePinwheel());
                break;
        }
    }

    /// <summary>Un cono apuntado al jugador.</summary>
    private void FireFan()
    {
        float aim = AimAtPlayer();

        for (int i = 0; i < FanBolts; i++)
        {
            // Repartido parejo dentro del cono, con el del medio justo al
            // jugador: así el abanico tiene centro y se lee como apuntado.
            float t = FanBolts == 1 ? 0.5f : i / (float)(FanBolts - 1);
            float angle = aim + Mathf.Lerp(-FanSpread, FanSpread, t);

            Spawn(angle);
        }
    }

    /// <summary>Todas las direcciones a la vez.</summary>
    private void FireCrown()
    {
        // El arranque se corre al azar para que dos coronas seguidas no dejen
        // el hueco en el mismo lugar.
        float offset = Random.Range(0f, 360f / CrownBolts);

        for (int i = 0; i < CrownBolts; i++)
        {
            Spawn(offset + i * (360f / CrownBolts));
        }
    }

    /// <summary>De a uno, girando. Es el único que tarda en salir, y por eso
    /// es el único que es una corrutina.</summary>
    private System.Collections.IEnumerator FirePinwheel()
    {
        float angle = Random.Range(0f, 360f);
        float step = Random.value < 0.5f ? 360f / PinwheelBolts : -360f / PinwheelBolts;

        for (int i = 0; i < PinwheelBolts; i++)
        {
            Spawn(angle + i * step);

            yield return new WaitForSeconds(PinwheelInterval);
        }
    }

    private float AimAtPlayer()
    {
        if (player == null) return Random.Range(0f, 360f);

        Vector2 toPlayer = (Vector2)player.position - (Vector2)transform.position;

        if (toPlayer.sqrMagnitude < 0.0001f) return Random.Range(0f, 360f);

        return Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
    }

    private void Spawn(float angleDegrees)
    {
        float radians = angleDegrees * Mathf.Deg2Rad;
        Vector2 heading = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));

        // Nacen un poco afuera del portal: adentro estarían tocando la propia
        // Grieta y el primer cuadro ya contaría un rebote.
        Vector2 origin = (Vector2)transform.position + heading * 0.6f;

        float extendedLifetime = Mathf.Lerp(1f, rangeMultiplier, tension01);
        RiftBolt bolt = RiftBolt.Launch(origin, heading, walls, extendedLifetime);

        if (bolt != null) live.Add(bolt);
    }
}
