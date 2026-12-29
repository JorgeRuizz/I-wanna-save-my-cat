using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// "Los pasos de Orfeo" — camino condenado.
///
/// "La primera vez que miraste atrás, algo aprendió el camino."
///
/// ====================== QUE HACE ======================
///
/// El mago deja una huella de magia oscura en cada loseta que pisa. La huella
/// tarda un segundo en volverse peligrosa, dura cuatro, y si vuelve a pisarla
/// le cuesta el 5% de su vida máxima. Se pueden romper con la daga.
///
/// ====================== POR QUE TARDA UN SEGUNDO EN MORDER ======================
///
/// Porque la huella nace DEBAJO del mago. Sin esa espera, la que acaba de
/// dejar al salir de una loseta lo alcanzaría todavía pegado a ella y la
/// maldición se cobraría sola, sin que el jugador hubiera vuelto a ningún
/// lado — que es lo contrario de lo que la carta dice.
///
/// El segundo de gracia convierte eso en una regla que se puede jugar: lo que
/// castiga es VOLVER, no caminar.
///
/// ====================== Y SE PUEDEN ROMPER ======================
///
/// El dagazo las borra (ver `Sweep`, que `PlayerMelee` llama con el mismo arco
/// del golpe). Hace falta: un pasillo sin salida con tres huellas puestas y
/// enemigos empujando sería una muerte sin jugada posible. Con la daga, el
/// jugador siempre tiene una forma de abrirse camino de vuelta — le cuesta un
/// dagazo que no le dio a nadie, que es precio suficiente.
/// </summary>
public static class OrpheusTrailCurse
{
    /// <summary>Lo que tarda una huella en volverse peligrosa.</summary>
    private const float ArmSeconds = 1f;

    /// <summary>Y lo que dura ya armada, antes de apagarse sola.</summary>
    private const float LiveSeconds = 4f;

    /// <summary>Lo que cuesta volver a pisarla, en vida máxima.</summary>
    private const float DamageFraction = 0.05f;

    /// <summary>Cuántas puede haber a la vez. Más que esto y el piso deja de
    /// ser un camino para ser un campo minado: la maldición tiene que dejar
    /// por donde pasar.</summary>
    private const int MaxAtOnce = 14;

    private static readonly Color Purple = new Color(0.62f, 0.3f, 0.95f);

    private static readonly List<Footprint> alive = new List<Footprint>(MaxAtOnce);

    private static Transform player;
    private static Health playerHealth;
    private static Vector2Int lastCell;
    private static bool hasLastCell;

    public static bool Active { get; private set; }

    public static void Begin()
    {
        Active = true;
        hasLastCell = false;
        player = null;
        playerHealth = null;
    }

    public static void End()
    {
        Active = false;

        for (int i = 0; i < alive.Count; i++)
            if (alive[i] != null) alive[i].Vanish();

        alive.Clear();
        player = null;
        playerHealth = null;
    }

    public static void Tick(float dt)
    {
        if (!Active) return;

        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found == null) return;

            player = found.transform;
            playerHealth = found.GetComponent<Health>();
        }

        for (int i = alive.Count - 1; i >= 0; i--)
            if (alive[i] == null) alive.RemoveAt(i);

        Vector2Int cell = CellOf(player.position);

        if (!hasLastCell)
        {
            hasLastCell = true;
            lastCell = cell;
            return;
        }

        if (cell == lastCell)
        {
            // Quieto no deja huellas nuevas, pero SI puede pisar una vieja:
            // lo empujan encima, o la dejó antes de dar la vuelta.
            Bite(cell);
            return;
        }

        // Al cambiar de loseta, la huella queda en la que DEJA, no en la que
        // pisa: una huella bajo los pies no se puede evitar, y evitar es toda
        // la jugada de esta maldición.
        Drop(lastCell);
        lastCell = cell;
        Bite(cell);
    }

    /// <summary>El dagazo borra las huellas que entren en su arco. Lo llama
    /// `PlayerMelee.PerformAttack` con el mismo origen, dirección y alcance
    /// del golpe, así que lo que se ve tapando una huella la rompe.</summary>
    public static void Sweep(Vector2 origin, Vector2 aim, float range, float angle)
    {
        if (!Active || alive.Count == 0) return;

        for (int i = alive.Count - 1; i >= 0; i--)
        {
            Footprint print = alive[i];
            if (print == null) { alive.RemoveAt(i); continue; }

            Vector2 toPrint = (Vector2)print.transform.position - origin;

            if (toPrint.sqrMagnitude > range * range) continue;
            if (toPrint.sqrMagnitude > 0.0001f && angle < 359f
                && Vector2.Angle(aim, toPrint) > angle * 0.5f) continue;

            print.Vanish();
            alive.RemoveAt(i);
        }
    }

    private static void Bite(Vector2Int cell)
    {
        for (int i = alive.Count - 1; i >= 0; i--)
        {
            Footprint print = alive[i];
            if (print == null || print.Cell != cell || !print.Armed) continue;

            if (playerHealth != null && playerHealth.CurrentHealth > 0)
            {
                int damage = Mathf.Max(1,
                    Mathf.RoundToInt(playerHealth.MaxHealth * DamageFraction));

                playerHealth.TryTakeDamage(damage, print.transform.position,
                    CauseName, isCrit: false);
            }

            print.Vanish();
            alive.RemoveAt(i);
            return;
        }
    }

    /// <summary>De quién es el golpe, para el gato de reaparición y las
    /// estadísticas. Un nombre propio y no "Grieta": lo que mató al jugador
    /// fue volver sobre sus pasos, y eso se puede aprender.</summary>
    public const string CauseName = "Camino condenado";

    private static void Drop(Vector2Int cell)
    {
        for (int i = 0; i < alive.Count; i++)
            if (alive[i] != null && alive[i].Cell == cell) return;

        if (alive.Count >= MaxAtOnce)
        {
            // La más vieja se va: sin tope, una partida larga llena el piso.
            if (alive[0] != null) alive[0].Vanish();
            alive.RemoveAt(0);
        }

        alive.Add(Footprint.Spawn(cell, CellCenter(cell)));
    }

    // ------------------------------------------------------------ la grilla

    private static Tilemap floor;

    private static Tilemap Floor
    {
        get
        {
            if (floor != null) return floor;

            GameObject obj = GameObject.Find("Tilemap - Floor");
            if (obj == null) obj = GameObject.Find("Floor");

            floor = obj != null ? obj.GetComponent<Tilemap>() : null;
            return floor;
        }
    }

    private static Vector2Int CellOf(Vector2 world)
    {
        Tilemap map = Floor;

        if (map == null)
            return new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));

        Vector3Int cell = map.WorldToCell(world);
        return new Vector2Int(cell.x, cell.y);
    }

    private static Vector2 CellCenter(Vector2Int cell)
    {
        Tilemap map = Floor;

        if (map == null) return new Vector2(cell.x + 0.5f, cell.y + 0.5f);

        return map.GetCellCenterWorld(new Vector3Int(cell.x, cell.y, 0));
    }

    // ------------------------------------------------------------ la huella

    private sealed class Footprint : MonoBehaviour
    {
        public Vector2Int Cell;
        public bool Armed { get; private set; }

        private SpriteRenderer art;
        private float age;

        public static Footprint Spawn(Vector2Int cell, Vector2 at)
        {
            GameObject obj = new GameObject("HuellaDeOrfeo");
            obj.transform.position = at;

            Footprint print = obj.AddComponent<Footprint>();
            print.Cell = cell;

            print.art = obj.AddComponent<SpriteRenderer>();
            print.art.sprite = Art;

            // Por debajo de todo lo que camina y por encima del piso: es una
            // mancha EN la loseta, no un objeto parado sobre ella.
            print.art.sortingOrder = GroundDepth.FloorOverlayOrder;

            return print;
        }

        public void Vanish()
        {
            ArrowFx.Burst(transform.position, 8, Purple, 0.1f, 0.35f, 0.5f);
            Destroy(gameObject);
        }

        private void Update()
        {
            age += Time.deltaTime;

            if (!Armed && age >= ArmSeconds)
            {
                Armed = true;
                ArrowFx.Burst(transform.position, 5, Purple, 0.08f, 0.3f, 0.3f);
            }

            if (age >= ArmSeconds + LiveSeconds)
            {
                Vanish();
                return;
            }

            // Mientras se arma va apagada y translúcida; ya armada late. El
            // latido no es adorno: es la única forma de distinguir de un
            // vistazo la que muerde de la que todavía no.
            float alpha;
            Color tint;

            if (!Armed)
            {
                alpha = Mathf.Lerp(0.15f, 0.45f, age / ArmSeconds);
                tint = new Color(0.45f, 0.3f, 0.6f, alpha);
            }
            else
            {
                float left = (ArmSeconds + LiveSeconds - age) / LiveSeconds;
                float beat = 0.72f + 0.28f * Mathf.Abs(Mathf.Sin(age * 6f));
                tint = new Color(Purple.r, Purple.g, Purple.b,
                    beat * Mathf.Clamp01(left * 2.5f));
            }

            if (art != null) art.color = tint;
        }

        // ------------------------------------------------------- el dibujo

        private static Sprite shared;

        private static Sprite Art
        {
            get { return shared != null ? shared : (shared = Draw()); }
        }

        /// <summary>Dos almohadillas, como las de un gato, pero del tamaño de
        /// una bota. Son las huellas del mago, pero el juego entero está
        /// contado alrededor de un gato: que su rastro maldito tenga esa forma
        /// es lo que ata la maldición a lo que el jugador vino a buscar.</summary>
        private static Sprite Draw()
        {
            const int size = 16;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;

            Color clear = new Color(0f, 0f, 0f, 0f);

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool ink = Pad(x, y, 4.5f, 9.5f, 2.6f, 3.4f)
                    || Pad(x, y, 11f, 8f, 2.4f, 3.1f)
                    || Toe(x, y, 2.5f, 13.5f) || Toe(x, y, 6f, 14f)
                    || Toe(x, y, 9.5f, 12.5f) || Toe(x, y, 13f, 11.5f);

                tex.SetPixel(x, y, ink ? Color.white : clear);
            }

            tex.Apply();

            return Sprite.Create(tex, new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f), size);
        }

        private static bool Pad(int x, int y, float cx, float cy, float rx, float ry)
        {
            float dx = (x + 0.5f - cx) / rx;
            float dy = (y + 0.5f - cy) / ry;
            return dx * dx + dy * dy <= 1f;
        }

        private static bool Toe(int x, int y, float cx, float cy)
        {
            return Pad(x, y, cx, cy, 1.1f, 1.1f);
        }
    }
}
