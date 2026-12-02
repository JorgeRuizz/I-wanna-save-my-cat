using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// La maldición "ALGO SE LLEVA EL PISO" (ver `RiftCurse`): fantasmas morados
/// que se adelantan al jugador, se llevan una baldosa y dejan un hueco.
///
/// ES LA ÚNICA MALDICIÓN QUE PUEDE MATAR, así que es la que más defensas
/// lleva. Todas apuntan a lo mismo: que el jugador SIEMPRE vea venir el
/// agujero y siempre pueda no pisarlo.
///
/// 1. EL FANTASMA SE QUEDA QUIETO SOBRE LA BALDOSA ANTES DE ROBARLA. Un
///    segundo y medio flotando encima, latiendo, cada vez más brillante.
///    Robársela al llegar sería un agujero que aparece sin aviso, y eso es
///    exactamente la muerte arbitraria que no puede existir.
/// 2. NUNCA DEBAJO NI AL LADO DEL JUGADOR. Hay una distancia mínima y se
///    vuelve a comprobar en el momento del robo, no solo al elegir: entre que
///    el fantasma sale y llega, el jugador se movió.
/// 3. NUNCA EN UN PASILLO. Solo roba baldosas con al menos cinco vecinas
///    pisables, o sea en campo abierto. Es lo que evita que un robo parta el
///    piso en dos y deje al jugador de un lado y la salida del otro — sin
///    tener que calcular rutas, que ahí sí se cometen errores caros.
/// 4. TODO VUELVE AL TERMINAR. Cada baldosa robada se guarda con su tile
///    original y se devuelve tal cual; el agujero no sobrevive a la maldición.
///
/// Y si el piso no tiene ni un hueco, esta maldición no se sortea siquiera
/// (ver `CanRun`): sin un hueco de donde copiar el dibujo no habría con qué
/// reemplazar la baldosa, y un fantasma que se lleva algo y no deja nada es un
/// agujero invisible.
/// </summary>
public static class GhostTileThief
{
    private const int MaxGhostsAtOnce = 3;

    /// <summary>Cuántas baldosas llega a robar en toda la maldición.</summary>
    private const int MaxStolenTotal = 7;

    private const float SpawnInterval = 2.2f;

    /// <summary>A qué distancia del jugador busca su presa. Adelante suyo, en
    /// el camino, que es donde un agujero significa algo.</summary>
    private const float HuntRadiusMin = 3.5f;
    private const float HuntRadiusMax = 7f;

    /// <summary>Nunca más cerca que esto del jugador, ni al elegir ni al
    /// robar.</summary>
    private const float SafeDistance = 2.5f;

    private static readonly Color GhostPurple = new Color(0.72f, 0.38f, 1f);

    private static readonly List<Ghost> alive = new List<Ghost>();
    private static readonly Dictionary<Vector3Int, TileBase> stolen = new Dictionary<Vector3Int, TileBase>();

    private static float spawnTimer;
    private static int stolenTotal;

    public static bool CanRun()
    {
        return HoleTile() != null && FloorTilemap != null;
    }

    public static void Begin()
    {
        spawnTimer = 0f;
        stolenTotal = 0;
    }

    public static void Tick(float dt)
    {
        for (int i = alive.Count - 1; i >= 0; i--)
        {
            if (alive[i] == null) alive.RemoveAt(i);
        }

        if (stolenTotal >= MaxStolenTotal || alive.Count >= MaxGhostsAtOnce) return;

        spawnTimer -= dt;
        if (spawnTimer > 0f) return;

        spawnTimer = SpawnInterval;

        Vector3Int target;
        if (!TryPickTile(out target)) return;

        Ghost ghost = Ghost.Spawn(target);
        if (ghost != null) alive.Add(ghost);
    }

    /// <summary>Se van los fantasmas y vuelve cada baldosa a su lugar.</summary>
    public static void End()
    {
        for (int i = 0; i < alive.Count; i++)
        {
            if (alive[i] != null) Object.Destroy(alive[i].gameObject);
        }

        alive.Clear();

        Tilemap floor = FloorTilemap;
        Tilemap holes = HolesTilemap;

        foreach (KeyValuePair<Vector3Int, TileBase> entry in stolen)
        {
            if (holes != null) holes.SetTile(entry.Key, null);
            if (floor != null) floor.SetTile(entry.Key, entry.Value);
        }

        stolen.Clear();
    }

    // ======================================================== elegir la presa

    private static bool TryPickTile(out Vector3Int chosen)
    {
        chosen = default(Vector3Int);

        Transform player = PlayerTransform();
        Tilemap holes = HolesTilemap;
        if (player == null || holes == null) return false;

        Vector2 from = player.position;

        // Doce tiros al azar en el anillo de caza y se queda con el primero que
        // pase todos los filtros. Buscar "el mejor" acá no aporta nada: lo que
        // importa es que sea válido, no que sea óptimo.
        for (int attempt = 0; attempt < 12; attempt++)
        {
            float angle = Random.value * Mathf.PI * 2f;
            float radius = Random.Range(HuntRadiusMin, HuntRadiusMax);

            Vector2 point = from + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            Vector3Int cell = holes.WorldToCell(point);

            if (!IsStealable(cell, from)) continue;

            chosen = cell;
            return true;
        }

        return false;
    }

    private static bool IsStealable(Vector3Int cell, Vector2 playerPos)
    {
        if (stolen.ContainsKey(cell)) return false;

        Tilemap holes = HolesTilemap;
        Tilemap floor = FloorTilemap;
        if (holes == null || floor == null) return false;

        if (holes.HasTile(cell)) return false;
        if (floor.GetTile(cell) == null) return false;

        Vector2 center = holes.GetCellCenterWorld(cell);

        if (Vector2.Distance(center, playerPos) < SafeDistance) return false;
        if (!GridRails.Ready || !GridRails.IsCellSafe(center)) return false;

        // CAMPO ABIERTO Y NO PASILLO: ver el punto 3 del comentario de la
        // clase. Cinco de las ocho vecinas tienen que ser pisables.
        int openNeighbours = 0;
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;

                Vector3Int side = new Vector3Int(cell.x + dx, cell.y + dy, cell.z);
                if (GridRails.IsCellSafe(holes.GetCellCenterWorld(side))) openNeighbours++;
            }
        }

        return openNeighbours >= 5;
    }

    private static void Steal(Vector3Int cell)
    {
        Tilemap floor = FloorTilemap;
        Tilemap holes = HolesTilemap;
        if (floor == null || holes == null) return;

        TileBase hole = HoleTile();
        if (hole == null) return;

        stolen[cell] = floor.GetTile(cell);

        floor.SetTile(cell, null);
        holes.SetTile(cell, hole);

        stolenTotal++;

        ArrowFx.Burst(holes.GetCellCenterWorld(cell), 14, GhostPurple, 0.12f, 0.6f, 1f);
    }

    // ============================================================ el fantasma

    private class Ghost : MonoBehaviour
    {
        /// <summary>Lo que se queda flotando encima antes de llevársela. Es la
        /// defensa número uno: el aviso.</summary>
        private const float HoverSeconds = 1.5f;

        private const float FlySpeed = 4.5f;

        private Vector3Int target;
        private SpriteRenderer body;
        private float hovered;
        private bool arrived;

        public static Ghost Spawn(Vector3Int cell)
        {
            Transform player = PlayerTransform();
            if (player == null) return null;

            GameObject obj = new GameObject("FantasmaLadron");

            // Entra desde afuera del encuadre, no se materializa sobre la
            // baldosa: así el jugador lo ve VENIR y puede seguirlo con la
            // vista hasta donde va a parar.
            Vector2 from = (Vector2)player.position + Random.insideUnitCircle.normalized * 11f;
            obj.transform.position = new Vector3(from.x, from.y, 0f);

            Ghost ghost = obj.AddComponent<Ghost>();
            ghost.target = cell;

            ghost.body = obj.AddComponent<SpriteRenderer>();
            ghost.body.sprite = CatSpriteFactory.PlayerCat;
            ghost.body.color = new Color(GhostPurple.r, GhostPurple.g, GhostPurple.b, 0.75f);
            ghost.body.sortingOrder = 40;
            obj.transform.localScale = Vector3.one * 1.1f;

            return ghost;
        }

        private void Update()
        {
            Tilemap holes = HolesTilemap;
            if (holes == null)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 center = holes.GetCellCenterWorld(target);

            if (!arrived)
            {
                transform.position = Vector3.MoveTowards(transform.position, center, FlySpeed * Time.deltaTime);
                arrived = (transform.position - center).sqrMagnitude < 0.01f;
                return;
            }

            // Flota encima latiendo, cada vez más encendido.
            hovered += Time.deltaTime;

            float t = Mathf.Clamp01(hovered / HoverSeconds);
            transform.position = center + Vector3.up * (Mathf.Sin(Time.time * 6f) * 0.12f + 0.35f);

            if (body != null)
            {
                body.color = new Color(GhostPurple.r, GhostPurple.g, GhostPurple.b, 0.55f + t * 0.45f);
            }

            if (Random.value < 0.2f + t * 0.5f)
            {
                ArrowFx.Burst(center, 1, GhostPurple, 0.09f, 0.4f, 0.6f);
            }

            if (hovered < HoverSeconds) return;

            // SEGUNDA COMPROBACIÓN, EN EL ÚLTIMO INSTANTE. El jugador pudo
            // haberse parado justo ahí mientras el fantasma esperaba; en ese
            // caso se va con las manos vacías en vez de abrirle un agujero bajo
            // los pies.
            Transform player = PlayerTransform();
            bool playerTooClose = player != null
                && Vector2.Distance(player.position, center) < SafeDistance;

            if (!playerTooClose) Steal(target);

            Destroy(gameObject);
        }
    }

    // ============================================================= los mapas

    private static Tilemap floorTilemap;
    private static Tilemap holesTilemap;

    private static Tilemap FloorTilemap
    {
        get
        {
            if (floorTilemap != null) return floorTilemap;

            GameObject obj = GameObject.Find("Tilemap - Floor");
            if (obj == null) obj = GameObject.Find("Floor");

            floorTilemap = obj != null ? obj.GetComponent<Tilemap>() : null;
            return floorTilemap;
        }
    }

    private static Tilemap HolesTilemap
    {
        get
        {
            if (holesTilemap != null) return holesTilemap;

            GameObject obj = GameObject.Find("Tilemap - Holes");
            holesTilemap = obj != null ? obj.GetComponent<Tilemap>() : null;

            return holesTilemap;
        }
    }

    /// <summary>El dibujo de hueco se COPIA de un hueco que ya exista en el
    /// piso, en vez de traer uno propio. Así el agujero que deja el fantasma se
    /// ve exactamente igual que los de siempre — y el jugador no tiene que
    /// aprender un dibujo nuevo para entender que ahí no se pisa.</summary>
    private static TileBase HoleTile()
    {
        Tilemap holes = HolesTilemap;
        if (holes == null) return null;

        foreach (Vector3Int cell in holes.cellBounds.allPositionsWithin)
        {
            TileBase tile = holes.GetTile(cell);
            if (tile != null) return tile;
        }

        return null;
    }

    private static Transform PlayerTransform()
    {
        GameObject obj = GameObject.FindWithTag("Player");
        return obj != null ? obj.transform : null;
    }
}
