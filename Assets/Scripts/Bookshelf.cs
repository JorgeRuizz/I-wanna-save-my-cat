using UnityEngine;

/// <summary>
/// Mueble sólido del archivo de minijuegos. No tiene vida ni produce loot.
/// Hereda de LootDropperBase únicamente para conservar el registro de
/// obstáculos dinámicos y la profundidad que usa el generador.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Bookshelf : LootDropperBase
{
    /// <summary>Los libreros vivos de la sala. Lo lee `BookshelfJammer`, que
    /// pregunta todos los cuadros qué tan cerca está la Sombra del mueble: un
    /// `FindObjectsOfType` por frame sería barrer la escena entera para
    /// encontrar uno o dos objetos que ya están anotados acá.</summary>
    public static System.Collections.Generic.IReadOnlyList<Bookshelf> Active => ActiveBookshelves;

    private static readonly System.Collections.Generic.List<Bookshelf> ActiveBookshelves =
        new System.Collections.Generic.List<Bookshelf>();

    // Se conserva el nombre serializado para mantener la referencia existente
    // del renderer en la escena.
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Libros dibujados sobre el mueble")]
    [SerializeField] private SpriteRenderer booksRenderer;
    [SerializeField] private float bookDeliveryRange = 1.8f;

    private SpriteRenderer[] deliveredBooks;
    private int displayFloor;

    /// <summary>Contra que pared esta apoyado. Down = pared arriba (se ve el
    /// frente); Up = pared abajo (se ve la espalda); Left/Right = pared al
    /// costado (se ve el canto). Lo decide el generador al colocarlo.</summary>
    private Chest.ChestFacing facing = Chest.ChestFacing.Down;

    private bool ShowsFront => facing == Chest.ChestFacing.Down;
    private bool exitDisplayMode;
    private bool exitOpening;
    private Vector2 exitOpenDirection = Vector2.up;

    public float BookDeliveryRange => bookDeliveryRange;

    /// <summary>El estante ocupa el umbral del pasillo y hace de puerta. La
    /// colisión lógica queda a cargo de LevelExitDoor para conservar sus
    /// requisitos y registros de pathfinding sin duplicar la misma celda.</summary>
    public void SetAsExitDisplay(Vector2 openingDirection)
    {
        exitDisplayMode = true;
        exitOpenDirection = openingDirection.sqrMagnitude > 0.001f
            ? openingDirection.normalized : Vector2.up;

        Collider2D[] colliders = GetComponents<Collider2D>();
        for (int i = 0; i < colliders.Length; i++)
            if (colliders[i] != null && !colliders[i].isTrigger) colliders[i].enabled = false;

        UnregisterObstacleCell();
    }

    public void OpenAsExit()
    {
        if (!exitDisplayMode || exitOpening) return;
        exitOpening = true;
        StartCoroutine(OpenExitRoutine());
    }

    private System.Collections.IEnumerator OpenExitRoutine()
    {
        Vector3 start = transform.position;
        Vector3 end = start + (Vector3)(exitOpenDirection * 1.5f);
        float elapsed = 0f;
        const float duration = 0.65f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t);
            transform.position = Vector3.Lerp(start, end, eased);
            yield return null;
        }
        transform.position = end;
        if (spriteRenderer != null) spriteRenderer.enabled = false;
        if (booksRenderer != null) booksRenderer.enabled = false;
        if (deliveredBooks != null)
            for (int i = 0; i < deliveredBooks.Length; i++)
                if (deliveredBooks[i] != null) deliveredBooks[i].enabled = false;
    }

    /// <summary>El rectángulo que ocupa el mueble en el mundo.
    ///
    /// Lo pide `BookshelfInfinity`, que engancha su cable en una ESQUINA DE
    /// ARRIBA y necesita saber dónde están. Se expone en vez de dejar que lo
    /// busque por su cuenta porque el mueble tiene varios `SpriteRenderer`
    /// encima —los libros dibujados, los entregados— y cuál devuelve un
    /// `GetComponentInChildren` depende del orden de la jerarquía. Acá se
    /// devuelve el del mueble, que es el único que importa.
    ///
    /// Y cambia solo: el sprite depende de contra qué pared quedó apoyado
    /// (ver `SetFacing`), así que el ancho no es uno solo.</summary>
    public Bounds ShelfBounds
    {
        get
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null || spriteRenderer.sprite == null)
                return new Bounds(transform.position, Vector3.zero);

            return spriteRenderer.bounds;
        }
    }

    protected override void Awake()
    {
        base.Awake();

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        InitializeVisual();

        BookshelfChallenge directChallenge = GetComponent<BookshelfChallenge>();
        if (directChallenge != null)
        {
            directChallenge.enabled = false;
            Destroy(directChallenge);
        }

        // La Fase 2 convierte el único mueble del generador en el acceso al
        // archivo. Se agrega por código para no depender de referencias de
        // escena y queda idempotente si ya está en el objeto.
        if (GetComponent<BookshelfArchive>() == null)
            gameObject.AddComponent<BookshelfArchive>();

        // ====================== EL ORDEN DE BORRADO IMPORTA ======================
        //
        // Quitar los componentes que quedaron de la versión rompible del
        // estante. Sin `Health` no puede recibir daño; la barra y el feedback
        // tampoco aplican.
        //
        // PERO `HitFeedback` Y `HealthNumberDisplay` LLEVAN
        // `[RequireComponent(typeof(Health))]`, así que Unity se niega a
        // sacar `Health` mientras ellos sigan puestos: "Can't remove Health
        // (Script) because HitFeedback (Script) depends on it". El borrado
        // fallaba en silencio salvo por esa línea en la consola, y el estante
        // se quedaba CON vida — o sea, se le podía seguir pegando a un mueble
        // que ya no era rompible.
        //
        // Van primero los dependientes, y `Health` un cuadro después: el
        // `Destroy` de Unity es diferido, así que en este mismo cuadro los
        // dependientes todavía están puestos y la negativa se repetiría.
        HealthNumberDisplay oldNumber = GetComponent<HealthNumberDisplay>();
        if (oldNumber != null) Destroy(oldNumber);

        HitFeedback oldHitFeedback = GetComponent<HitFeedback>();
        if (oldHitFeedback != null) Destroy(oldHitFeedback);

        Health oldHealth = GetComponent<Health>();
        if (oldHealth != null)
        {
            // `StartCoroutine` revienta si el objeto esta apagado. No deberia
            // pasar —el generador los coloca prendidos— pero un borrado que
            // tira una excepcion dejaria el Awake a medias.
            if (isActiveAndEnabled) StartCoroutine(DropHealthNextFrame(oldHealth));
            else Destroy(oldHealth);
        }

        WorldHealthBar bar = GetComponentInChildren<WorldHealthBar>(true);
        if (bar != null) bar.gameObject.SetActive(false);
    }

    /// <summary>Saca la vida recién el cuadro siguiente, cuando los
    /// componentes que dependían de ella ya se fueron de verdad.</summary>
    private System.Collections.IEnumerator DropHealthNextFrame(Health old)
    {
        yield return null;

        if (old != null) Destroy(old);
    }

    // ====================== PROTECTED OVERRIDE, Y NO PRIVATE ======================
    //
    // Estaban declarados `private void`, que en C# no sobrescribe: TAPA el
    // del padre. Y Unity llama al mas derivado nada mas, asi que el
    // `OnEnable` de `LootDropperBase` no corria para el Estante — con lo
    // cual el Estante no se anotaba en la lista de muebles y el loot podia
    // volver a caerle encima. El defecto no se veia hasta que la base tuvo
    // algo que hacer ahi, que es exactamente ahora.
    protected override void OnEnable()
    {
        base.OnEnable();

        if (!ActiveBookshelves.Contains(this)) ActiveBookshelves.Add(this);
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        ActiveBookshelves.Remove(this);
    }

    // ====================== LA REGLA DEL LOOT SE FUE A LA BASE ======================
    //
    // Aca vivia `IsLootLandingPointBlocked`, que impedia que las monedas
    // aterrizaran debajo del Estante. El Cofre tenia el mismo problema y las
    // Cajas tambien, asi que la regla se mudo a `LootDropperBase`, de donde
    // heredan los tres. Esta copia se fue: dos copias de una regla son dos
    // reglas en cuanto alguien toca una.

    private void InitializeVisual()
    {
        if (spriteRenderer != null) spriteRenderer.sprite = BookshelfSpriteFactory.Frame;

        UnityEngine.Rendering.SortingGroup depthGroup =
            GetComponent<UnityEngine.Rendering.SortingGroup>();
        if (depthGroup == null) depthGroup = gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();

        if (spriteRenderer != null)
        {
            depthGroup.sortingLayerID = spriteRenderer.sortingLayerID;
            depthGroup.sortingOrder = spriteRenderer.sortingOrder;
        }
        else
        {
            depthGroup.sortingOrder = GroundDepth.GroundOrder;
        }

        if (booksRenderer == null) booksRenderer = BuildBooksRenderer();
        if (booksRenderer != null)
        {
            booksRenderer.sprite = BookshelfSpriteFactory.Books;
            booksRenderer.enabled = true;
            if (spriteRenderer != null)
                booksRenderer.sortingOrder = spriteRenderer.sortingOrder + 1;
        }

        displayFloor = EnergyCenterBallLibrary.CurrentFloor;
        deliveredBooks = new SpriteRenderer[AbilityBookProgress.GamesPerFloor];
        Sprite centerSprite = EnergyCenterBallLibrary.ForCurrentFloor()?.Sprite;
        for (int game = 0; game < deliveredBooks.Length; game++)
        {
            if (!AbilityBookProgress.IsDelivered(displayFloor, game)) continue;
            Sprite cover = AbilityBookCoverFactory.ForGame(game, displayFloor, centerSprite);
            PlaceDeliveredBook(game, cover);
        }

        BookshelfAura.Ensure(gameObject, booksRenderer);

        // El ocho de luces que el librero intenta cerrar cada tres segundos
        // y que se corta en los libros que faltan. Ver `BookshelfInfinity`.
        BookshelfInfinity.Ensure(gameObject);
    }

    /// <summary>Gira el mueble hacia la pared que le toco.
    ///
    /// ====================== EL DIBUJO SIGUE A LA PARED ======================
    ///
    /// El generador apoya el librero contra cualquier pared de la sala, pero
    /// el dibujo era siempre el frente — que solo tiene sentido con la pared
    /// ARRIBA. Con la pared abajo, el frente encima del muro se leia como un
    /// mueble parado SOBRE la pared (defecto reportado con captura); con pared
    /// al costado, la cornisa sobresalia metida dentro del muro.
    ///
    /// Los nichos y las caratulas entregadas solo existen en la vista frontal:
    /// un mueble visto por detras o de canto no ensenia su contenido. La
    /// entrega de libros sigue funcionando igual (el vuelo termina y el
    /// progreso se guarda); lo unico que cambia es que la portada no queda a
    /// la vista.</summary>
    public void SetFacing(Chest.ChestFacing against)
    {
        facing = against;

        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = ShowsFront ? BookshelfSpriteFactory.Frame
                : facing == Chest.ChestFacing.Up ? BookshelfSpriteFactory.BackPanel
                : BookshelfSpriteFactory.SidePanel;

            // El canto es un solo dibujo; el otro lado es su espejo.
            spriteRenderer.flipX = facing == Chest.ChestFacing.Right;
        }

        if (booksRenderer != null) booksRenderer.enabled = ShowsFront;

        if (deliveredBooks != null)
        {
            for (int i = 0; i < deliveredBooks.Length; i++)
            {
                if (deliveredBooks[i] != null)
                    deliveredBooks[i].enabled = ShowsFront;
            }
        }
    }

    // ====================== LA ESTATICA DEL MUEBLE ======================
    //
    // El librero no hace nada hasta que la Sombra se le acerca; ahi empieza a
    // chisporrotear, y mas fuerte cuanto mas cerca este (ver
    // `BookshelfJammer`). Es la mitad del aviso: sin esto, la Sombra se
    // apagaria sin que nada en pantalla explicara por que.
    //
    // SOLO CHISPEA SI HAY SOMBRA ENCENDIDA. Un mueble que zumba solo todo el
    // tiempo es decorado; uno que reacciona a lo que el jugador hizo es una
    // regla que se puede aprender.
    private float staticTimer;

    private void Update()
    {
        if (!ShadowCloneAbility.IsSwitchedOn) return;

        // SU PROPIA distancia, no la del mueble mas cercano: el que chispea
        // tiene que ser el que estorba. Y desde el mismo punto que usa la
        // habilidad (`JamProbe`), para que el zumbido y el apagon empiecen y
        // terminen juntos.
        float amount = BookshelfJammer.AmountForDistance(
            Vector2.Distance(transform.position, ShadowClone.JamProbe));
        if (amount <= 0f) return;

        staticTimer -= Time.deltaTime;
        if (staticTimer > 0f) return;

        // Mas seguido cuanto peor esta la interferencia: el ritmo ES la
        // intensidad, igual que en el cuerpo de la Sombra.
        staticTimer = Mathf.Lerp(0.3f, 0.05f, amount);

        Vector2 from = (Vector2)transform.position
            + Random.insideUnitCircle * 0.45f;

        ArrowFx.Burst(from, 2, BookshelfJammer.Static, 0.08f, 0.3f, 0.2f);
    }

    public bool TryGetBookSlotWorldPosition(int floor, int gameIndex, out Vector2 position)
    {
        position = transform.position;
        if (floor != displayFloor || gameIndex < 0 || gameIndex >= AbilityBookProgress.GamesPerFloor)
            return false;

        position = transform.TransformPoint(BookshelfSpriteFactory.BookSlotLocalPosition(gameIndex));
        return true;
    }

    /// <summary>Entrega del libro por distancia al volumen del estante. No
    /// depende de que Centro y mueble choquen: la colisión de la huella solo
    /// sirve para bloquear paso.</summary>
    public bool IsCenterWithinDeliveryRange(Vector2 centerPosition)
    {
        Collider2D footprint = LootFootprint;
        Vector2 nearest = footprint != null && footprint.enabled
            ? footprint.ClosestPoint(centerPosition)
            : (Vector2)transform.position;
        return Vector2.Distance(nearest, centerPosition) <= bookDeliveryRange;
    }

    /// <summary>Deja la carátula persistida en el slot fijo. La marca de
    /// Delivered se escribe antes de iniciar el vuelo; por eso repetir este
    /// método al cargar o al terminar la animación nunca crea otra copia.</summary>
    public void ShowDeliveredBook(int floor, int gameIndex, Sprite cover)
    {
        if (floor != displayFloor || gameIndex < 0 || gameIndex >= AbilityBookProgress.GamesPerFloor)
            return;
        if (!AbilityBookProgress.IsDelivered(floor, gameIndex)) return;

        if (cover == null)
        {
            EnergyCenterBallLibrary.Ball ball = EnergyCenterBallLibrary.ForCurrentFloor();
            cover = AbilityBookCoverFactory.ForGame(gameIndex, floor, ball != null ? ball.Sprite : null);
        }
        PlaceDeliveredBook(gameIndex, cover);
    }

    private void PlaceDeliveredBook(int gameIndex, Sprite cover)
    {
        if (cover == null) return;
        if (deliveredBooks == null || gameIndex >= deliveredBooks.Length) return;

        SpriteRenderer renderer = deliveredBooks[gameIndex];
        if (renderer == null)
        {
            GameObject obj = new GameObject("LibroEntregado_P" + displayFloor + "_J" + gameIndex);
            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = BookshelfSpriteFactory.BookSlotLocalPosition(gameIndex);
            renderer = obj.AddComponent<SpriteRenderer>();
            renderer.spriteSortPoint = SpriteSortPoint.Pivot;
            renderer.sortingLayerID = booksRenderer != null
                ? booksRenderer.sortingLayerID
                : (spriteRenderer != null ? spriteRenderer.sortingLayerID : SortingLayer.NameToID("Default"));
            renderer.sortingOrder = booksRenderer != null
                ? booksRenderer.sortingOrder + 2
                : (spriteRenderer != null ? spriteRenderer.sortingOrder + 3 : GroundDepth.GroundOrder + 3);
            deliveredBooks[gameIndex] = renderer;
        }

        renderer.sprite = cover;
        renderer.transform.localScale = Vector3.one * CoverScale(cover);

        // De espaldas o de canto no se ve el interior del mueble.
        renderer.enabled = ShowsFront;
    }

    /// <summary>Cuanto hay que achicar la caratula para que llene su nicho.
    ///
    /// ====================== SE CALCULA, NO SE ESCRIBE ======================
    ///
    /// Era un `0.04f` suelto. Funcionaba, y dejo de funcionar en cuanto el
    /// mueble cambio de tamanio: el librero crecio a 1.5 casillas de alto y la
    /// caratula se quedo donde estaba, flotando en un hueco que ahora le queda
    /// grande.
    ///
    /// La cuenta sale de las dos unicas cosas que importan —el alto libre del
    /// nicho y el alto real de la caratula— y las dos se preguntan. Asi el
    /// libro vuelve a entrar solo la proxima vez que alguien redibuje
    /// cualquiera de los dos.
    ///
    /// SE AJUSTA POR EL ALTO Y NO POR EL ANCHO porque la caratula es mas alta
    /// que ancha: encajandola por el ancho se saldria del entrepanio de
    /// arriba, que es el unico borde que no perdona.</summary>
    private static float CoverScale(Sprite cover)
    {
        const float fallback = 0.04f;

        if (cover == null) return fallback;

        float coverHeight = cover.bounds.size.y;
        if (coverHeight <= 0.0001f) return fallback;

        return BookshelfSpriteFactory.SlotHeightWorld / coverHeight;
    }

    private SpriteRenderer BuildBooksRenderer()
    {
        GameObject obj = new GameObject("Libros");
        obj.transform.SetParent(transform, false);
        return obj.AddComponent<SpriteRenderer>();
    }
}
