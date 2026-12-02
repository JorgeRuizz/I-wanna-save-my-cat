using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Oleada terrestre de escarabajos entre dos Grietas. La cuadrícula
/// define un recorrido irregular con rodeos que evita paredes, objetos y
/// huecos; cada escarabajo le agrega su propio movimiento. Dejan de contar como
/// ataque hostil si una Flecha de Luz los convierte.</summary>
public class RiftScarabSwarm : MonoBehaviour, IRiftAttack
{
    // ====================== LA OLEADA QUE SE PLANTA ======================
    //
    // De vez en cuando, unos pocos escarabajos de la fila dejan el recorrido
    // y van por el jugador: pasan a ser Ratas de esta ronda con su propia
    // barra de vida (ver `RiftScarab.BecomeRat`).
    //
    // ES ESPORADICO A PROPOSITO. Las Grietas tiran oleadas de escarabajos
    // todo el tiempo; si cada una trajera desertores, dejaría de ser un
    // ataque especial y pasaría a ser "la oleada normal, pero peor".
    //
    // ERA 0.18 —una de cada cinco o seis— y en juego salio demasiado seguido:
    // bajado a la MITAD por pedido, queda en una de cada once. El numero no
    // es el punto; el punto es que tiene que sorprender, y a 0.18 ya se
    // habia vuelto parte de la rutina de cualquier Grieta.
    private const float FocusSwarmChance = 0.09f;

    /// <summary>Qué fracción de la oleada deserta cuando toca.</summary>
    private const float FocusShareMin = 0.15f;
    private const float FocusShareMax = 0.30f;

    /// <summary>Cuánto tarda en decidirlo desde que terminó de salir. No
    /// desertan al nacer: primero se los ve formar la fila y recién después
    /// algunos se salen, que es lo que lo hace leer como una decisión y no
    /// como dos ataques distintos lanzados juntos.</summary>
    private const float FocusDelayMin = 1.4f;
    private const float FocusDelayMax = 3.2f;

    private const int MinimumCount = 30;
    private const int MaximumCount = 42;
    private const float SpawnSpacingMin = 0.018f;
    private const float SpawnSpacingMax = 0.075f;
    private const float LaneJitter = 0.78f;
    private const float MinimumSpeed = 3.5f;
    private const float MaximumSpeed = 4.1f;

    private readonly List<RiftScarab> spawned = new List<RiftScarab>();
    private readonly List<Vector2> route = new List<Vector2>();
    private Tilemap[] obstacleTilemaps;
    private SpawnPointObjective sourceRift;
    private SpawnPointObjective destinationRift;
    private Health sourceHealth;
    private bool spawning;
    private bool stopped;

    public bool IsRunning => spawning || HasHostileScarab();

    public static RiftScarabSwarm Launch(SpawnPointObjective from, SpawnPointObjective to)
    {
        if (from == null || to == null || !from.IsAlive || !to.IsAlive) return null;

        GameObject obj = new GameObject("OleadaDeEscarabajosDeGrieta");
        RiftScarabSwarm swarm = obj.AddComponent<RiftScarabSwarm>();
        swarm.sourceRift = from;
        swarm.destinationRift = to;
        swarm.sourceHealth = from.GetComponent<Health>();
        swarm.obstacleTilemaps = FindObstacleTilemaps();

        if (!swarm.BuildRoute())
        {
            Destroy(obj);
            return null;
        }

        if (swarm.sourceHealth != null)
            swarm.sourceHealth.OnDied.AddListener(swarm.StopNow);
        swarm.StartCoroutine(swarm.Release());
        return swarm;
    }

    private static Tilemap[] FindObstacleTilemaps()
    {
        GameObject wallsObject = GameObject.Find("Tilemap");
        GameObject objectsObject = GameObject.Find("Objects");
        GameObject holesObject = GameObject.Find("Tilemap - Holes");
        return new[]
        {
            wallsObject != null ? wallsObject.GetComponent<Tilemap>() : null,
            objectsObject != null ? objectsObject.GetComponent<Tilemap>() : null,
            holesObject != null ? holesObject.GetComponent<Tilemap>() : null,
        };
    }

    private bool BuildRoute()
    {
        if (sourceRift == null || destinationRift == null) return false;

        Vector2 start = sourceRift.transform.position;
        Vector2 end = destinationRift.transform.position;
        Vector2 direction = end - start;
        float distance = direction.magnitude;
        if (distance < 1f) return false;
        direction /= distance;
        Vector2 side = new Vector2(-direction.y, direction.x);

        // Cada parvada comparte un recorrido distinto: más puntos de giro,
        // separación irregular y, a veces, una vuelta lateral antes de volver
        // a avanzar hacia la Grieta de salida. El último intento conserva una
        // ruta directa segura si los rodeos aleatorios caen fuera del piso.
        for (int attempt = 0; attempt < 8; attempt++)
        {
            route.Clear();
            route.Add(start);
            Vector2 cursor = start;
            bool valid = true;
            bool fallback = attempt == 7;
            int bends = fallback ? 0 : Random.Range(7, 13);

            for (int i = 1; i <= bends; i++)
            {
                float fraction = i / (float)(bends + 1)
                    + Random.Range(-0.025f, 0.025f);
                fraction = Mathf.Clamp(fraction, (i - 1f) / (bends + 1) + 0.05f,
                    i / (float)(bends + 1) + 0.035f);
                float sign = Random.value < 0.5f ? -1f : 1f;
                float amplitude = Random.Range(1.1f, 3.9f);
                Vector2 waypoint = Vector2.Lerp(start, end, fraction)
                    + side * sign * amplitude;

                if (!AppendPath(cursor, waypoint))
                {
                    valid = false;
                    break;
                }
                cursor = route[route.Count - 1];

                // Un rodeo corto a veces cruza al lado opuesto antes de
                // retomar el avance. Así la ruta de grupo deja de repetir un
                // zigzag parejo y forma pequeñas vueltas irregulares.
                if (i < bends && Random.value < 0.42f)
                {
                    float nextFraction = (i + 1f) / (bends + 1f);
                    float loopFraction = Mathf.Min(
                        fraction + Random.Range(0.025f, 0.04f), nextFraction - 0.015f);
                    if (loopFraction > fraction + 0.01f)
                    {
                        float loopScale = Random.Range(0.62f, 1.1f);
                        Vector2 loopPoint = Vector2.Lerp(start, end, loopFraction)
                            - side * sign * amplitude * loopScale;
                        if (!AppendPath(cursor, loopPoint))
                        {
                            valid = false;
                            break;
                        }
                        cursor = route[route.Count - 1];
                    }
                }
            }

            if (valid && !AppendPath(cursor, end)) valid = false;

            if (valid && route.Count > 1) return true;
        }

        return false;
    }

    private bool AppendPath(Vector2 from, Vector2 to)
    {
        List<Vector2> segment = GridPathfinder.FindPath(from, to, obstacleTilemaps);
        if (segment == null || segment.Count == 0) return false;

        for (int i = 0; i < segment.Count; i++)
        {
            Vector2 point = segment[i];
            if (!LavaTerrain.IsLandable(point)) return false;
            if (route.Count == 0 || (route[route.Count - 1] - point).sqrMagnitude > 0.0025f)
                route.Add(point);
        }

        return true;
    }

    private IEnumerator Release()
    {
        spawning = true;
        int count = Random.Range(MinimumCount, MaximumCount + 1);
        Vector2 origin = sourceRift.transform.position;
        float groupSpeed = Random.Range(MinimumSpeed, MaximumSpeed);

        for (int i = 0; i < count && !stopped; i++)
        {
            Vector2 spawn = FindSpawnPosition(origin);
            RiftScarab scarab = RiftScarab.Spawn(spawn, route, obstacleTilemaps,
                groupSpeed,
                Random.Range(-LaneJitter, LaneJitter), sourceRift);
            if (scarab != null) spawned.Add(scarab);

            yield return new WaitForSeconds(Random.Range(SpawnSpacingMin, SpawnSpacingMax));
        }

        spawning = false;

        if (Random.value < FocusSwarmChance) StartCoroutine(SendDeserters());
    }

    /// <summary>Saca a unos cuantos de la fila y los manda por el jugador.
    ///
    /// LOS ELIGE SALTEADOS, no un bloque seguido. Un pedazo contiguo de la
    /// fila saliéndose junto se lee como un segundo ataque lanzado aparte;
    /// repartidos por toda la fila se lee como que a algunos se les ocurrió,
    /// que es lo que se buscaba. Por eso se barajan los índices en vez de
    /// cortar un tramo.</summary>
    private IEnumerator SendDeserters()
    {
        yield return new WaitForSeconds(Random.Range(FocusDelayMin, FocusDelayMax));

        if (stopped) yield break;

        List<RiftScarab> candidates = new List<RiftScarab>();
        for (int i = 0; i < spawned.Count; i++)
        {
            RiftScarab scarab = spawned[i];
            if (scarab != null && scarab.IsHostile) candidates.Add(scarab);
        }

        if (candidates.Count == 0) yield break;

        int wanted = Mathf.Max(1, Mathf.RoundToInt(
            candidates.Count * Random.Range(FocusShareMin, FocusShareMax)));

        // Barajado parcial de Fisher-Yates: alcanza con revolver los
        // primeros `wanted`, no hace falta ordenar la lista entera.
        for (int i = 0; i < wanted && i < candidates.Count; i++)
        {
            int pick = Random.Range(i, candidates.Count);
            RiftScarab swap = candidates[i];
            candidates[i] = candidates[pick];
            candidates[pick] = swap;

            if (candidates[i] != null) candidates[i].BecomeRat(false);
        }
    }

    private Vector2 FindSpawnPosition(Vector2 origin)
    {
        for (int i = 0; i < 8; i++)
        {
            Vector2 candidate = origin
                + Random.insideUnitCircle * Random.Range(0.08f, 0.5f);
            if (LavaTerrain.IsLandable(candidate)
                && GridPathfinder.IsWalkableWorld(candidate, obstacleTilemaps))
                return candidate;
        }

        return origin;
    }

    private bool HasHostileScarab()
    {
        for (int i = 0; i < spawned.Count; i++)
        {
            RiftScarab scarab = spawned[i];
            if (scarab != null && scarab.IsHostile) return true;
        }
        return false;
    }

    private void Update()
    {
        if (!spawning && !HasHostileScarab()) Destroy(gameObject);
    }

    public void StopNow()
    {
        if (stopped) return;
        stopped = true;
        spawning = false;
        StopAllCoroutines();

        for (int i = 0; i < spawned.Count; i++)
        {
            RiftScarab scarab = spawned[i];
            if (scarab != null && scarab.IsHostile) scarab.Dissolve();
        }
    }

    private void OnDestroy()
    {
        if (sourceHealth != null) sourceHealth.OnDied.RemoveListener(StopNow);
        StopNow();
    }
}
