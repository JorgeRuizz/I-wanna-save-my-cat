using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// La Reja de Hierro: una fila de barrotes que sube de pared a pared y corta el
/// paso. La sube y la baja una palanca (ver `GrateLever`).
///
/// QUÉ LA SEPARA DE LAS OTRAS TRAMPAS. Las demás se gastan: los pinchos se
/// disparan, la barricada se rompe y se acabó. Esta **se apaga y se vuelve a
/// encender**. Cuando le tiran los 300 de vida, los barrotes se esconden pero
/// NO desaparece nada más — ni las ranuras del piso, ni la palanca, ni la
/// trampa. El jugador la vuelve a levantar desde la palanca pagando, sin
/// comprarla de nuevo en la tienda.
///
/// Eso cambia qué clase de objeto es. Una barricada es munición; esto es una
/// instalación. Se compra una vez y después se administra: la subes para
/// protegerte, la bajas para salir o para que dejen de pegarle, la vuelves a
/// subir cuando haga falta.
///
/// CÓMO DECIDEN LOS ENEMIGOS: no hay nada acá sobre eso, y es a propósito. La
/// reja se anota en `BarricadeGrid` como cualquier bloqueador (ver
/// `IPathBlocker`), así que la comparación de "¿me sale más barato rodear o
/// romper?" que ya hacía `GoblinAI` la cubre entera — y de ahí salen solas las
/// tres reglas que se pidieron. Ver `IPathBlocker` para el detalle.
///
/// CÓMO ESTÁ ARMADA, Y POR QUÉ ASÍ. Toda la parte que recibe golpes — `Health`,
/// el collider, `Targetable`, `HitFeedback` — vive en ESTE objeto, y los
/// barrotes que se ven son hijos. No es una decisión de gusto: una flecha
/// resuelve a quién le pegó buscando el `Health` DEL OBJETO DEL COLLIDER que
/// toca (ver `Arrow`), así que con la vida en el padre y los colliders en los
/// hijos, las flechas atravesarían la reja sin tocarla.
///
/// Y de paso eso es lo que hace que los 300 sean UN pozo de vida compartido: le
/// pegues al barrote que le pegues, le estás pegando a la misma reja. Con una
/// vida por barrote, los enemigos abrirían un agujero de un solo barrote y
/// pasarían por ahí dejando el resto de adorno.
/// </summary>
public class IronGrateTrap : MonoBehaviour, IPathBlocker
{
    /// <summary>Hasta dónde llega una reja, en celdas de piso.
    ///
    /// Si el tramo entre paredes es más largo, la reja no llega a la pared del
    /// fondo, queda un hueco y los enemigos le sacan la vuelta: o sea que la
    /// trampa no serviría de nada. Por eso ahí no se puede colocar (ver
    /// `GratePlacer`).</summary>
    public const int MaxLength = 8;

    [SerializeField] private int maxHealth = 300;

    [Tooltip("Cuánto cuesta volver a levantarla desde la palanca después de que se la tiren. Mucho más barato que comprarla de nuevo: ya pagaste por la instalación, esto es la reparación.")]
    [SerializeField] private int raiseCost = 40;

    [Header("Chispas y parpadeo al recibir un golpe")]
    [SerializeField] private Color hitParticleColor = new Color(0.78f, 0.82f, 0.9f);
    [SerializeField] private Color hitFlashColor = new Color(1f, 0.55f, 0.45f);
    [SerializeField] private float hitFlashDuration = 0.14f;

    private readonly List<GameObject> barObjects = new List<GameObject>();
    private readonly List<SpriteRenderer> barRenderers = new List<SpriteRenderer>();
    private readonly List<Vector2> cellCenters = new List<Vector2>();

    private Health health;
    private BoxCollider2D blockCollider;
    private Tilemap pathfindingGrid;

    private bool raised;
    private bool registered;
    private float flashTimer;

    public bool IsRaised => raised;
    public int RaiseCost => raiseCost;

    /// <summary>True solo si la reja esta abajo PORQUE SE LA TIRARON.
    ///
    /// Es la diferencia entre bajar la palanca y perder la reja, y hasta ahora
    /// el juego no la hacia: cobraba la reparacion las dos veces. O sea que
    /// usar la palanca para lo que la palanca es —abrirte paso y volver a
    /// cerrar— costaba 40 cada vez, y entonces nadie la usaba. Una trampa que
    /// se administra tiene que poder administrarse gratis; lo que se paga es
    /// el destrozo.</summary>
    public bool NeedsRepair => needsRepair;

    private bool needsRepair;

    /// <summary>La vida que tenia cuando se bajo la palanca.
    ///
    /// Bajarla y volver a subirla NO la repara: vuelve con los golpes que ya
    /// traia. Si la curara, bajar y subir seria una reparacion gratis y la
    /// vida de la reja dejaria de significar nada.</summary>
    private int healthWhenLowered = -1;

    /// <summary>Ver `IPathBlocker`. "Rota" para una reja significa BAJADA: con
    /// los barrotes escondidos no estorba a nadie, y da igual si fue porque se
    /// los tiraron o porque el jugador bajó la palanca.</summary>
    public bool IsBroken => !raised;

    public bool IsPlaced => registered || raised;

    public Health BlockerHealth => health;

    /// <summary>Ver `IPathBlocker`. De todo el tramo, la celda que le queda mas
    /// cerca a quien pregunta.
    ///
    /// Esto es lo que hace que un enemigo pueda pegarle al barrote que tiene
    /// enfrente en vez de tener que caminar hasta la punta donde quedo el
    /// transform de la trampa.</summary>
    public Vector2 ClosestPoint(Vector2 from)
    {
        if (cellCenters.Count == 0) return transform.position;

        Vector2 best = cellCenters[0];
        float bestDist = float.MaxValue;

        foreach (Vector2 cell in cellCenters)
        {
            float dist = (cell - from).sqrMagnitude;

            if (dist < bestDist)
            {
                bestDist = dist;
                best = cell;
            }
        }

        return best;
    }

    /// <summary>Arma la reja sobre una fila de celdas ya elegida.</summary>
    public static IronGrateTrap Create(List<Vector2> cells, Tilemap grid)
    {
        if (cells == null || cells.Count == 0) return null;

        GameObject obj = new GameObject("RejaDeHierro");
        obj.transform.position = cells[0];

        IronGrateTrap grate = obj.AddComponent<IronGrateTrap>();

        // La misma capa de paredes que usa la Barricada como referencia de
        // coordenadas. Tiene que ser LA MISMA: `BarricadeGrid` guarda celdas, y
        // dos tilemaps distintos dan dos numeraciones de celda distintas para el
        // mismo lugar del mundo.
        if (grid == null)
        {
            GameObject wallsObj = GameObject.Find("Tilemap");
            grid = wallsObj != null ? wallsObj.GetComponent<Tilemap>() : null;
        }

        grate.pathfindingGrid = grid;
        grate.cellCenters.AddRange(cells);

        grate.BuildFloorSlots();
        grate.BuildDamageable();
        grate.Raise();

        return grate;
    }

    /// <summary>Las ranuras del piso. Se dibujan UNA vez y se quedan para
    /// siempre, estén los barrotes arriba o abajo: son lo que le dice al jugador
    /// que ahí hay una reja instalada aunque en este momento no se vea.</summary>
    private void BuildFloorSlots()
    {
        foreach (Vector2 cell in cellCenters)
        {
            GameObject slot = new GameObject("Ranura");
            slot.transform.SetParent(transform, true);

            // AL BORDE DE ABAJO de la celda, no en su centro. Ahí es donde
            // apoya el pie de los barrotes (ver cómo se posicionan en `Raise`,
            // con el pivote del sprite en la base), y una ranura medio metro
            // corrida del barrote que supuestamente la usa se ve enseguida.
            slot.transform.position = new Vector3(cell.x, cell.y - 0.5f, 0f);

            SpriteRenderer renderer = slot.AddComponent<SpriteRenderer>();
            renderer.sprite = IronGrateSpriteFactory.FloorSlot;

            // Al ras del piso, por debajo de todo lo que camina.
            renderer.sortingOrder = 2;
        }
    }

    /// <summary>Monta la parte que recibe golpes.
    ///
    /// El `SpriteRenderer` de acá va A PROPÓSITO sin sprite, o sea invisible: lo
    /// que se ve son los barrotes hijos. Existe nada más porque `HitFeedback` lo
    /// exige, y vale la pena tenerlo igual — de ahí salen el número de daño
    /// flotante y el sacudón de cámara que el resto de las cosas con vida del
    /// juego ya muestran. El tinte de "me pegaron" lo hace este componente sobre
    /// todos los barrotes (ver `HandleDamaged`), que además se lee mejor: la reja
    /// entera parpadea, no un barrote suelto.</summary>
    private void BuildDamageable()
    {
        gameObject.AddComponent<SpriteRenderer>();

        health = gameObject.AddComponent<Health>();
        health.SetMaxHealth(maxHealth);
        health.ReviveFull();

        health.OnDamaged.AddListener(HandleDamaged);
        health.OnDied.AddListener(HandleBarsDestroyed);

        gameObject.AddComponent<Targetable>();
        gameObject.AddComponent<HitFeedback>();
    }

    /// <summary>Un solo collider para todo el tramo, no uno por celda.
    ///
    /// Las celdas son contiguas y van en línea recta, así que una sola caja las
    /// cubre exacto — y sin las costuras entre cajas pegadas, que es donde el
    /// jugador se queda trabado al caminar al ras de la reja.
    ///
    /// La caja cubre solo la FILA DE PISO, no los tres de alto que mide el
    /// dibujo. Lo alto es dibujo: lo que ocupa de verdad en el mundo es su
    /// pisada.</summary>
    private void BuildCollider()
    {
        if (blockCollider != null) return;

        float minX = float.MaxValue, maxX = float.MinValue;
        float minY = float.MaxValue, maxY = float.MinValue;

        foreach (Vector2 cell in cellCenters)
        {
            minX = Mathf.Min(minX, cell.x);
            maxX = Mathf.Max(maxX, cell.x);
            minY = Mathf.Min(minY, cell.y);
            maxY = Mathf.Max(maxY, cell.y);
        }

        Vector2 center = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);

        blockCollider = gameObject.AddComponent<BoxCollider2D>();
        blockCollider.size = new Vector2(maxX - minX + 1f, maxY - minY + 1f);
        blockCollider.offset = center - (Vector2)transform.position;
    }

    /// <summary>Levanta los barrotes.</summary>
    public void Raise()
    {
        if (raised) return;

        raised = true;

        if (health != null)
        {
            health.SetMaxHealth(maxHealth);

            // Si solo estaba bajada, vuelve con los golpes que ya traia. Si la
            // habian destruido, vuelve entera — eso es lo que se acaba de
            // pagar en la palanca.
            if (!needsRepair && healthWhenLowered > 0)
            {
                health.SetCurrentHealthSilently(healthWhenLowered);
            }
            else
            {
                health.ReviveFull();
            }
        }

        needsRepair = false;
        healthWhenLowered = -1;

        Targetable targetable = GetComponent<Targetable>();
        if (targetable != null) targetable.enabled = true;

        BuildCollider();

        foreach (Vector2 cell in cellCenters)
        {
            GameObject bar = new GameObject("Barrote");
            bar.transform.SetParent(transform, true);

            // La Z inclina el empate de dibujado dentro de la misma capa (la
            // cámara ortográfica ordena por distancia en Z). Hace falta cuando
            // la reja corre de arriba abajo: ahí cada barrote de tres de alto
            // tapa al de atrás, y el que está MÁS ABAJO —más cerca de la
            // cámara— tiene que quedar por delante. En una reja horizontal esto
            // no cambia nada, los barrotes no se pisan entre ellos.
            bar.transform.position = new Vector3(cell.x, cell.y - 0.5f, cell.y * 0.01f);

            SpriteRenderer renderer = bar.AddComponent<SpriteRenderer>();
            renderer.sprite = IronGrateSpriteFactory.Bars;

            // Por ENCIMA de lo que camina: es una pared alta, y lo que está
            // detrás tiene que verse detrás. Ese solapamiento es la mitad de lo
            // que hace que se lea como algo levantado.
            renderer.sortingOrder = 6;

            barObjects.Add(bar);
            barRenderers.Add(renderer);

            ArrowFx.Burst(cell, 6, hitParticleColor, 0.12f, 0.3f, 0.2f);
        }

        Register();
    }

    /// <summary>Esconde los barrotes. Lo llama la palanca y también el golpe que
    /// le tira los 300 de vida — para el mundo es lo mismo: deja de haber reja.
    /// Lo que NO se va es la instalación.</summary>
    public void Lower()
    {
        if (!raised) return;

        // Se guarda la vida ANTES de bajarla, para devolverla igual al subir.
        if (health != null) healthWhenLowered = health.CurrentHealth;

        raised = false;

        foreach (GameObject bar in barObjects)
        {
            if (bar != null) Destroy(bar);
        }

        barObjects.Clear();
        barRenderers.Clear();

        // El collider se va con los barrotes: con la reja baja se pasa
        // caminando, que es justo para lo que el jugador la baja.
        if (blockCollider != null)
        {
            Destroy(blockCollider);
            blockCollider = null;
        }

        // Y deja de ser un blanco. Si no, las habilidades que buscan objetivos
        // seguirían apuntándole a una reja que no está.
        Targetable targetable = GetComponent<Targetable>();
        if (targetable != null) targetable.enabled = false;

        Unregister();
    }

    /// <summary>Chispas de metal y un parpadeo de TODA la reja.
    ///
    /// El parpadeo se hace acá en vez de dejárselo a `HitFeedback` porque lo que
    /// tiene que parpadear son los barrotes hijos, y `HitFeedback` solo sabe
    /// tintar el renderer de su propio objeto — que en esta trampa es el
    /// invisible. Ver `BuildDamageable`.</summary>
    private void HandleDamaged(int amount, Vector2 sourcePosition)
    {
        ArrowFx.Burst(sourcePosition, 8, hitParticleColor, 0.1f, 0.25f, 0.2f);

        flashTimer = hitFlashDuration;
    }

    private void Update()
    {
        if (flashTimer <= 0f) return;

        flashTimer -= Time.deltaTime;

        Color color = flashTimer > 0f ? hitFlashColor : Color.white;

        foreach (SpriteRenderer renderer in barRenderers)
        {
            if (renderer != null) renderer.color = color;
        }
    }

    private void HandleBarsDestroyed()
    {
        // Esta es la UNICA forma de que la reja quede debiendo reparacion.
        needsRepair = true;

        foreach (Vector2 cell in cellCenters)
        {
            ArrowFx.Burst(cell, 10, new Color(0.6f, 0.63f, 0.7f), 0.16f, 0.5f, 0.6f);
        }

        Lower();
    }

    /// <summary>Anota TODAS sus celdas en el registro de bloqueadores, apuntando
    /// a este mismo componente.
    ///
    /// Que las celdas compartan un único dueño es lo que le da sentido a los 300
    /// de vida: le pegues al barrote que le pegues, le estás pegando a la misma
    /// reja. Con una vida por celda, los enemigos harían un agujero por donde
    /// pasar y el resto quedaría de adorno.</summary>
    private void Register()
    {
        if (registered || pathfindingGrid == null) return;

        foreach (Vector2 cell in cellCenters)
        {
            BarricadeGrid.Register(cell, pathfindingGrid, this);
        }

        registered = true;
    }

    private void Unregister()
    {
        if (!registered || pathfindingGrid == null) return;

        foreach (Vector2 cell in cellCenters)
        {
            BarricadeGrid.Unregister(cell, pathfindingGrid);
        }

        registered = false;
    }

    private void OnDestroy()
    {
        Unregister();
    }
}
