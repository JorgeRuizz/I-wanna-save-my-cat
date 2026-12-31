using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Cofre interactivo: el jugador se acerca, aparece un texto flotante con el
/// precio, y presionando la tecla de interactuar lo abre (si le alcanza).
/// Al abrirse tira varias recompensas al piso a la vez (monedas, flechas
/// normales, una flecha especial al azar) — igual que un goblin al morir,
/// no te las da directo, las recogés caminando encima como siempre.
///
/// Cada cofre tiene un `Chest Type` (ver `ChestType`) que decide cómo se
/// abre — son dos mecánicas mutuamente excluyentes, elegí una por instancia:
/// - `AutoFree`: se abre SOLO y GRATIS cada vez que el jugador supera una
///   ronda nueva (una ronda más alta que la mejor de esta partida — ver
///   `PlayerProgress.FurthestClearedRound`), para que siempre haya loot
///   fresco esperando al pasar de ronda. Se vuelve a cerrar (visualmente)
///   apenas el jugador se acerca a recogerlo — no hace falta ninguna tecla.
///   No se vuelve a abrir solo hasta la PRÓXIMA ronda récord — si morís y
///   volvés a limpiar una ronda que ya habías limpiado antes en esta misma
///   partida, no se vuelve a abrir (`ChestProgress.GetLastAutoOpenRound`).
///   Ese "ya lo reclamé para esta ronda" se resetea únicamente con
///   "Empezar de Nuevo" (`ChestProgress.ResetAll`, llamado desde
///   `Shop.StartOver`).
/// - `Purchasable`: no se abre solo nunca — el jugador lo abre a mano
///   acercándose y apretando `Interact Key`, pagando `Cost` (que sube cada
///   vez que se vuelve a comprar, `Cost x Repurchase Price Multiplier ^
///   compras`, hasta `Max Purchases`).
///
/// Cada cofre también tiene un `Facing Direction` — hacia qué lado "mira" el
/// frente del cofre. El tileset (`2 Dungeon Tileset/3 Animated objects/`)
/// trae, por cada variante de cofre (ChestN), 3 sprites: `_D` (Down, con la
/// animación completa de apertura de 4 cuadros), `_U` (Up, un solo sprite
/// estático) y `_S` (Side, también estático — sirve para Left Y Right, se
/// espeja solo con Flip X para Left). Por defecto la dirección en la que se
/// desparrama el loot al abrirse (`scatterFacingDirection`, heredado de
/// `LootDropperBase`) se sincroniza sola con Facing Direction (ver `Auto
/// Align Scatter To Facing`), así no hace falta configurar la misma
/// dirección dos veces. Las "variantes" de arte (ej. Chest1 vs Chest2) no
/// son un campo separado — simplemente se arrastran los sprites de la
/// variante que quieras a Frames/Frames Up/Frames Side de cada instancia.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Chest : LootDropperBase
{
    /// <summary>Los cofres comprables conservan su sprite alto del tileset y
    /// pueden quedar debajo de los overlays del piso. El cofre AutoFree usa
    /// arte procedural de exactamente una losa; debe estar en la banda del
    /// suelo para que un tile de pared con dibujo sobresaliente no le tape la
    /// tapa. Su pivote inferior sigue dando la profundidad correcta frente a
    /// jugador y enemigos.</summary>
    protected override bool SitsUnderFloorOverlays
    {
        get { return !IsAutoFree; }
    }

    public enum ChestType { AutoFree, Purchasable }
    public enum ChestFacing { Down, Up, Left, Right }

    [Header("Tipo de cofre")]
    [Tooltip("AutoFree = se abre solo y gratis al superar una ronda nueva (la mecánica \"de siempre\"). Purchasable = no se abre solo nunca, el jugador lo compra a mano cada vez (Cost, escalando con Repurchase Price Multiplier).")]
    [SerializeField] private ChestType chestType = ChestType.AutoFree;

    /// <summary>Usado por `ProceduralLevelGenerator` para ubicar ESTE cofre
    /// distinto del resto — el de loot automático va siempre en la room del
    /// jugador, pegado a una pared.</summary>
    public bool IsAutoFree => chestType == ChestType.AutoFree;
    [Tooltip("Precio de la primera compra manual — solo aplica si Chest Type = Purchasable.")]
    [SerializeField] private int cost = 20;

    [Header("Interacción (solo aplica si Chest Type = Purchasable)")]
    [SerializeField] private float interactRange = 1.2f;
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    [Header("Debug — por ahora, para probar habilidades sin esperar a pasar rondas de verdad de verdad. Apagar este toggle (o borrar esto) cuando ya no haga falta.")]
    [Tooltip("Solo aplica a cofres AutoFree — además de abrirse solo al superar una ronda récord (su comportamiento real, sin tocar), deja abrirlo TAMBIÉN con Interact Key mientras estés cerca, gratis y las veces que quieras. No toca ChestProgress/PlayerProgress.FurthestClearedRound — no cuenta como si hubiera pasado ninguna ronda de verdad.")]
    [SerializeField] private bool debugForceOpenWithKey = true;

    [Header("Orientación (hacia dónde mira el frente del cofre)")]
    [SerializeField] private ChestFacing facingDirection = ChestFacing.Down;

    /// <summary>Hacia dónde mira el frente. Lo lee
    /// `ProceduralLevelGenerator` para buscarle un lugar donde la ESPALDA
    /// del cofre dé contra una pared (un cofre mirando a la derecha con la
    /// izquierda al aire queda flotando raro en medio de la sala).</summary>
    public ChestFacing Facing => facingDirection;

    /// <summary>Cambia la orientación y vuelve a aplicar todo lo que
    /// depende de ella. Sirve llamada antes O después de `Awake`: si los
    /// componentes todavía no se resolvieron, `Awake` va a leer el valor ya
    /// cambiado; si ya corrió, esto lo re-aplica a mano.
    ///
    /// La usa el generador cuando no encuentra ninguna pared que le sirva a
    /// la orientación con la que venía el cofre del Prefab, y tiene que
    /// girarlo para poder apoyarlo contra la que sí hay.</summary>
    public void SetFacing(ChestFacing facing)
    {
        facingDirection = facing;
        activeFrames = GetVisualFrames();

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = facingDirection == ChestFacing.Left;
            if (IsAutoFree) spriteRenderer.spriteSortPoint = SpriteSortPoint.Pivot;

            // EL AURA, la misma que rodea a los bookshelfs. Es el "feedback
            // visual magico que comunique que el cofre esta activo" del
            // encargo, y se reusa en vez de inventar otro justamente para que
            // los dos objetos se lean como de la misma familia.
            if (IsAutoFree) BookshelfAura.Ensure(gameObject, spriteRenderer);

            if (activeFrames != null && activeFrames.Length > 0)
            {
                spriteRenderer.sprite = IsFullyUsed ? activeFrames[activeFrames.Length - 1] : activeFrames[0];
            }
        }

        if (autoAlignScatterToFacing) scatterFacingDirection = FacingToVector(facingDirection);
    }

    /// <summary>Precio de la PRÓXIMA compra (antes de aplicar el multiplicador
    /// por recompra) — solo tiene sentido en cofres Purchasable.
    ///
    /// La usa `ProceduralLevelGenerator` para variar el precio de los cofres
    /// que genera él mismo, además del/los que ya vienen puestos a mano en la
    /// escena.</summary>
    public void SetCost(int newCost)
    {
        cost = Mathf.Max(0, newCost);
    }

    /// <summary>Cambia la identidad de "qué cofre es este" para
    /// `ChestProgress` (cuántas veces se compró, ver el Header "Identidad"
    /// más abajo) y refresca el sprite según lo que ya se sabe de ESA
    /// identidad.
    ///
    /// Imprescindible para cofres generados por código: `Instantiate` copia
    /// el `chestId` ya resuelto del original (que a esta altura nunca está
    /// vacío — su propio Awake ya lo rellenó), así que el chequeo
    /// "`string.IsNullOrEmpty(chestId)`" del clon da falso y el clon se queda
    /// con el ID AJENO en vez de derivar uno propio de su nombre. Sin esto,
    /// todos los cofres clonados en el mismo nivel compartirían un único
    /// contador de compras — comprar uno subiría el precio de todos los
    /// demás por error, exactamente lo que el comentario de "Chest Id" ya
    /// avisa que pasa si dos cofres comparten ID.</summary>
    public void SetChestId(string id)
    {
        chestId = LevelScopedId.For(id);
        purchasesCount = ChestProgress.GetPurchases(chestId);

        if (spriteRenderer != null && activeFrames != null && activeFrames.Length > 0)
        {
            spriteRenderer.sprite = IsFullyUsed ? activeFrames[activeFrames.Length - 1] : activeFrames[0];
        }
    }

    [Tooltip("Si está prendido, la dirección de dispersión del loot (Scatter Facing Direction, ver Header más abajo) se pisa sola para coincidir con Facing Direction — apagalo si en algún cofre puntual preferís configurar la dispersión del loot a mano, distinta de hacia dónde mira el sprite.")]
    [SerializeField] private bool autoAlignScatterToFacing = true;

    [Header("Animación (cuadro 0 = cerrado, el último = abierto)")]
    [Tooltip("Para Facing Direction = Down. En el tileset (2 Dungeon Tileset/3 Animated objects/ChestN_D.png) es la única dirección con animación completa de apertura (4 cuadros) — Up y Side (ver abajo) en el tileset son un solo sprite estático de cofre cerrado, sin dibujo de apertura.")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] frames;
    [Tooltip("Opcional — para Facing Direction = Up (ChestN_U.png en el tileset). Dejalo vacío para reusar Frames (Down) tal cual si no le asignás nada.")]
    [SerializeField] private Sprite[] framesUp;
    [Tooltip("Opcional — para Facing Direction = Left o Right (ChestN_S.png en el tileset, \"Side\") — el mismo set sirve para los dos lados, se espeja solo con Flip X para Left. Dejalo vacío para reusar Frames (Down) tal cual si no le asignás nada.")]
    [SerializeField] private Sprite[] framesSide;
    [SerializeField] private float frameDuration = 0.08f;

    private Sprite[] activeFrames;

    [Header("Texto flotante (precio al acercarte / resumen de lo que dropeó al abrir)")]
    [SerializeField] private TextMesh promptLabel;
    [SerializeField] private int promptSortingOrder = 10;
    [SerializeField] private float summaryDuration = 5f;
    [SerializeField] private float summaryFadeDuration = 0.35f;

    [Header("Referencias (se autocompletan solas si las dejás en None)")]
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private float notEnoughShakeMagnitude = 0.12f;

    [Header("Recompra (solo aplica si Chest Type = Purchasable) — si morís/reiniciás la ronda y ya lo habías abierto, se puede volver a comprar")]
    [SerializeField] private int maxPurchases = 5;
    [SerializeField] private float repurchasePriceMultiplier = 1.5f;
    [Tooltip("Opcional: precio manual por compra (Element 0 = 1ra compra, Element 1 = 2da, etc). Para las compras sin número acá, se usa la fórmula (Cost x Repurchase Price Multiplier ^ compras) en su lugar.")]
    [SerializeField] private int[] manualPurchaseCosts;

    [Header("Identidad (para recordar cuántas veces se compró ESTE cofre, incluso presionando R)")]
    [Tooltip("Dejalo vacío para usar el nombre del GameObject como ID. Si algún día hay más de un cofre en la escena, cada uno necesita un ID distinto acá — si no, van a compartir el mismo contador de compras por error.")]
    [SerializeField] private string chestId = "";

    private Transform player;
    private int purchasesCount;
    private float summaryTimer;
    private bool isBusy;
    private bool pendingAutoOpenClose;
    private float autoLidTime = -1f;

    /// <summary>Si este cofre se abrió solo y el jugador todavía no fue a
    /// recoger lo que soltó.
    ///
    /// Es el mismo `pendingAutoOpenClose` que ya existía: se prende en
    /// `AutoOpen` —que solo corre al superar la ronda récord— y se apaga
    /// cuando el jugador se acerca. O sea que la condición "cuando el
    /// jugador supera la ronda máxima" ya viene adentro, sin tener que
    /// preguntarla aparte.
    ///
    /// Lo usa la coneja guía para saber a dónde llevarlo (ver
    /// `EasterRabbit.GuideAnchor`).</summary>
    public bool IsOpenAndUncollected => pendingAutoOpenClose;

    private bool IsFullyUsed => purchasesCount >= maxPurchases;

    protected override void Awake()
    {
        base.Awake();

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (cameraFollow == null && Camera.main != null) cameraFollow = Camera.main.GetComponent<CameraFollow>();

        // A diferencia de Spike (que sí es un Trigger, se puede pisar), el
        // cofre queda sólido a propósito — no se puede caminar encima. La
        // detección de "estás cerca" no usa el collider (es por distancia en
        // Update), así que este Collider2D es libre de ser sólido de verdad.

        // Cuántas veces ya se compró ESTE cofre no vive solo en esta
        // instancia — se guarda en ChestProgress (estático), así que la
        // tecla R (que recarga la escena entera pero NO debe borrar
        // progreso) no lo hace volver a costar el precio base.
        if (string.IsNullOrEmpty(chestId)) chestId = gameObject.name;

        // Con el piso adelante, por lo mismo que las Grietas: el contador de
        // compras de un cofre no tiene que seguir subido al llegar al piso
        // siguiente. Ver `LevelScopedId`.
        chestId = LevelScopedId.For(chestId);

        purchasesCount = ChestProgress.GetPurchases(chestId);

        // Resolver el arte acá también: SetFacing solo se llama cuando el
        // generador necesita corregir la orientación. Si el cofre ya cabe
        // contra la pared, no cambia Facing y antes se quedaba con el sprite
        // de madera del prefab.
        activeFrames = GetVisualFrames();
        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = facingDirection == ChestFacing.Left;
            if (IsAutoFree) spriteRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
        }
        if (autoAlignScatterToFacing) scatterFacingDirection = FacingToVector(facingDirection);

        if (IsAutoFree && spriteRenderer != null)
            BookshelfAura.Ensure(gameObject, spriteRenderer);

        if (activeFrames != null && activeFrames.Length > 0 && spriteRenderer != null)
        {
            spriteRenderer.sprite = IsFullyUsed ? activeFrames[activeFrames.Length - 1] : activeFrames[0];
        }

        if (IsAutoFree) AlignAutoFreeToCellCenter();

        if (promptLabel != null)
        {
            promptLabel.text = "";

            // El Inspector de esta versión de Unity no muestra el Sorting
            // Order del Mesh Renderer de un Text 3D, así que se fuerza acá
            // para que el texto siempre se dibuje por delante del jugador.
            MeshRenderer promptRenderer = promptLabel.GetComponent<MeshRenderer>();
            if (promptRenderer != null) promptRenderer.sortingOrder = promptSortingOrder;
        }

        if (roundManager != null) roundManager.OnRoundCleared.AddListener(HandleRoundCleared);
    }

    /// <summary>El generador puede colocar el objeto antes de que Awake
    /// reemplace el sprite alto del prefab por el sprite procedural de una
    /// losa. Vuelve a fijar este cofre en el centro de su celda y centra su
    /// collider para que dibujo, colisión e interacción compartan el mismo
    /// espacio, también en modo cuadrícula.</summary>
    private void AlignAutoFreeToCellCenter()
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box != null) box.offset = Vector2.zero;

        GameObject tilemapObject = GameObject.Find("Tilemap");
        Tilemap grid = tilemapObject != null ? tilemapObject.GetComponent<Tilemap>() : null;
        if (grid != null)
        {
            Vector3Int cell = grid.WorldToCell(transform.position);
            Vector3 center = grid.GetCellCenterWorld(cell);
            center.z = transform.position.z;
            transform.position = center;
        }

        RefreshObstacleCell();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (roundManager != null) roundManager.OnRoundCleared.RemoveListener(HandleRoundCleared);
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }
    }

    private void Update()
    {
        // Corre siempre, incluso si el cofre está "ocupado" con la animación
        // de la compra manual — así el cierre por cercanía no depende de eso.
        UpdateAutoOpenClose();

        if (IsFullyUsed)
        {
            UpdateSummaryFade();
            return;
        }

        // Mientras el cofre está abierto/mostrando el resumen del loot, no
        // se ve el precio de recompra ni se puede volver a abrir — recién
        // cuando termina de cerrarse solo, vuelve a comportarse normal.
        if (isBusy)
        {
            UpdateSummaryFade();
            return;
        }

        if (player == null) return;

        bool inRange = Vector2.Distance(transform.position, player.position) <= interactRange;

        if (promptLabel != null)
        {
            // El resumen del loot deja el texto desvanecido (alpha en 0) al
            // terminar — sin esto, el precio de recompra volvía a asignarse
            // bien pero quedaba invisible, como si ya no diera la opción.
            SetPromptAlpha(1f);

            if (inRange && IsBuriedInSnow())
            {
                // Tapado de nieve no se puede comprar: el jugador no VE el
                // cofre, asi que no puede saber que esta comprando. El cartel
                // dice por que, y al derretirse la nieve vuelve solo.
                promptLabel.text = "Cubierto de nieve";
            }
            else if (inRange)
            {
                // ====================== "ABRIR" YA NO SE ESCRIBE ======================
                //
                // Esa linea era la que decia que apretar, y eso ahora lo dice
                // el boton del cofre (ver `InteractPrompt`), con el precio al
                // pie. Lo que SI se sigue escribiendo es la pista de la
                // apertura automatica: explica algo que un dibujo no puede.
                promptLabel.text = GetAutoOpenHintText();
            }
            else
            {
                promptLabel.text = "";
            }
        }

        if (IsBuriedInSnow()) return;

        // EL BOTON DEL COFRE. Las mismas condiciones que la tecla de abajo,
        // porque es la misma accion por otro camino.
        if (inRange && chestType == ChestType.Purchasable)
        {
            InteractPrompt.Offer(transform, QuickShopIconFactory.Chest(ChestIconSize, Color.white),
                Vector2.Distance(transform.position, player.position),
                TryOpen, GetCurrentCost(), ChestButtonOffset);
        }

        if (!SaveSlotPanel.IsNamingRun && !BookshelfArchive.BlocksOtherInteractKeyActions
            && !EnergyCenterShop.AnyOpen && chestType == ChestType.Purchasable
            && inRange && Input.GetKeyDown(interactKey))
        {
            BookshelfArchive.ConsumeInteractKey();
            TryOpen();
        }
        else if (!SaveSlotPanel.IsNamingRun && !BookshelfArchive.BlocksOtherInteractKeyActions
            && !EnergyCenterShop.AnyOpen && chestType == ChestType.AutoFree
            && debugForceOpenWithKey && inRange && Input.GetKeyDown(interactKey))
        {
            BookshelfArchive.ConsumeInteractKey();
            AutoOpen();
        }
    }

    /// <summary>Si una nevada le cayo encima y todavia no se derritio.
    ///
    /// Bloquea la compra, no solo el cartel. Dejar comprar un cofre invisible
    /// es pedirle al jugador que pague por algo que no puede mirar — y el cofre
    /// tapado ya explica solo por que no se puede, asi que no hace falta ningun
    /// aviso mas alla de una linea.
    ///
    /// `SnowField` lleva la cuenta por celda y la va borrando sola a medida que
    /// la nieve se derrite (ver `SnowPatch`), asi que esto no necesita
    /// suscribirse a nada: pregunta y listo.</summary>
    private bool IsBuriedInSnow()
    {
        return SnowField.HasSnow(transform.position);
    }

    /// <summary>Ronda recién limpiada (todavía antes de que RoundManager
    /// actualice FurthestClearedRound, así que compararlo acá SÍ dice si es
    /// un récord nuevo de verdad). Si lo es, y este cofre todavía no soltó
    /// su loot automático para una ronda igual o mayor, lo suelta ahora.</summary>
    private void HandleRoundCleared(int clearedRound)
    {
        if (chestType != ChestType.AutoFree) return;
        if (clearedRound <= PlayerProgress.FurthestClearedRound) return;
        if (clearedRound <= ChestProgress.GetLastAutoOpenRound(chestId)) return;

        ChestProgress.SetLastAutoOpenRound(chestId, clearedRound);
        AutoOpen();
    }

    /// <summary>Igual que TryOpen() pero gratis y sin tocar purchasesCount/
    /// ChestProgress — es un loot aparte, no una recompra.</summary>
    private void AutoOpen()
    {
        autoLidTime = 0f;
        pendingAutoOpenClose = true;

        int coinsDropped = DropCoins();
        int arrowsDropped = DropNormalArrows();
        ArrowType? specialDropped = DropSpecialArrow();
        SpecialAbilityType? abilityDropped = DropAbility();

        ShowSummary(coinsDropped, arrowsDropped, specialDropped, abilityDropped);
    }

    /// <summary>Cierra el cofre (vuelve al cuadro 0) apenas el jugador se
    /// acerca a recoger el loot automático — no pisa el estado visual si
    /// justo en ese momento hay una compra manual en curso.</summary>
    private void UpdateAutoOpenClose()
    {
        if (autoLidTime < 0f) return;
        // La coneja deja de señalar el premio en cuanto se recoge, incluso
        // si la animación de apertura todavía no ha terminado.
        if (pendingAutoOpenClose && player != null &&
            Vector2.Distance(transform.position, player.position) <= interactRange)
            pendingAutoOpenClose = false;

        if (activeFrames == null || activeFrames.Length == 0 || spriteRenderer == null) return;
        autoLidTime += Time.deltaTime;
        int last = activeFrames.Length - 1;
        int index = Mathf.Min(last, Mathf.FloorToInt(autoLidTime / 0.075f));
        if (!pendingAutoOpenClose && autoLidTime >= 0.36f)
        {
            autoLidTime = -1f;
            if (isBusy || IsFullyUsed) return;
            index = 0;
        }
        if (spriteRenderer.sprite != activeFrames[index]) spriteRenderer.sprite = activeFrames[index];
    }

    /// <summary>Segunda línea del texto flotante, avisando en qué ronda se
    /// vuelve a abrir solo y gratis — vacío si este cofre no es del tipo
    /// `AutoFree` o si ya está esperando el resultado de un loot recién
    /// soltado.</summary>
    private string GetAutoOpenHintText()
    {
        if (chestType != ChestType.AutoFree || pendingAutoOpenClose) return "";

        int nextFreeOpenRound = Mathf.Max(ChestProgress.GetLastAutoOpenRound(chestId), PlayerProgress.FurthestClearedRound) + 1;
        return $"Se abre solo al superar la ronda {nextFreeOpenRound}";
    }

    /// <summary>Precio de la próxima compra. Si hay un número puesto a mano en
    /// "Manual Purchase Costs" para esta compra en particular, se usa ese —
    /// si no, se calcula solo con Cost x Repurchase Price Multiplier^compras.</summary>
    private const int MaxPurchaseCost = 50;

    private int GetCurrentCost()
    {
        if (manualPurchaseCosts != null && purchasesCount < manualPurchaseCosts.Length)
        {
            return Mathf.Clamp(manualPurchaseCosts[purchasesCount], 0, MaxPurchaseCost);
        }

        float price = cost * Mathf.Pow(repurchasePriceMultiplier, purchasesCount);
        return Mathf.RoundToInt(Mathf.Clamp(price, 0f, MaxPurchaseCost));
    }

    /// <summary>Tamanio del dibujo del boton, y cuanto se corre del cofre.
    /// ARRIBA y no al costado: el cofre es ancho y bajo, y a los lados queda
    /// encima de lo que suelta al abrirse.</summary>
    private const int ChestIconSize = 28;
    private static readonly Vector2 ChestButtonOffset = new Vector2(0f, 34f);

    private void TryOpen()
    {
        int currentCost = GetCurrentCost();

        if (currentCost > 0 && !Currency.TrySpend(currentCost))
        {
            // ====================== Y EL BOTON LO DICE ======================
            //
            // Pedido: "agregar feedback visual cuando player intenta comprar
            // cofre que no le alcanza: el feedback sera en el boton al hacer
            // clic".
            //
            // El temblor de camara ya estaba, y es buen aviso de que algo
            // paso — pero no dice QUE, ni DONDE. El jugador acaba de apretar
            // un boton: la respuesta tiene que salir del boton que apreto.
            InteractPromptButton.Deny();

            if (cameraFollow != null) cameraFollow.Shake(notEnoughShakeMagnitude);
            return;
        }

        purchasesCount++;
        ChestProgress.SetPurchases(chestId, purchasesCount);
        isBusy = true;
        StartCoroutine(OpenAndCloseRoutine());

        int coinsDropped = DropCoins();
        int arrowsDropped = DropNormalArrows();
        ArrowType? specialDropped = DropSpecialArrow();
        SpecialAbilityType? abilityDropped = DropAbility();

        ShowSummary(coinsDropped, arrowsDropped, specialDropped, abilityDropped);
    }

    private void ShowSummary(int coins, int arrows, ArrowType? special, SpecialAbilityType? ability)
    {
        if (promptLabel == null) return;

        var lines = new System.Collections.Generic.List<string>();
        if (arrows > 0) lines.Add($"+{arrows} flechas");
        if (coins > 0) lines.Add($"+{coins} monedas");
        if (special.HasValue) lines.Add($"+{SpecialLabel(special.Value)}");

        if (ability.HasValue)
        {
            // Si ya la tenías, DropAbility no la "repitió" sin sentido — la
            // dejó pasar porque todavía puede subir de nivel (ver
            // AbilityUpgradeRegistry.CanStillUpgrade), así que acá se avisa
            // como mejora en vez de como si fuera nueva.
            bool isUpgradeRepeat = AbilityPickup.IsOwned(ability.Value);
            lines.Add(isUpgradeRepeat ? $"Mejora de {AbilityPickup.GetLabel(ability.Value)}" : $"+{AbilityPickup.GetLabel(ability.Value)}");
        }

        promptLabel.text = string.Join("\n", lines);
        SetPromptAlpha(1f);
        summaryTimer = summaryDuration;
    }

    private void UpdateSummaryFade()
    {
        if (promptLabel == null || summaryTimer <= 0f) return;

        summaryTimer -= Time.deltaTime;

        if (summaryTimer <= summaryFadeDuration)
        {
            float t = summaryFadeDuration > 0f ? Mathf.Clamp01(summaryTimer / summaryFadeDuration) : 0f;
            SetPromptAlpha(t);
        }

        if (summaryTimer <= 0f)
        {
            promptLabel.text = "";
        }
    }

    private void SetPromptAlpha(float alpha)
    {
        Color c = promptLabel.color;
        c.a = alpha;
        promptLabel.color = c;
    }

    private IEnumerator OpenAndCloseRoutine()
    {
        if (activeFrames != null && activeFrames.Length > 0)
        {
            foreach (Sprite frame in activeFrames)
            {
                spriteRenderer.sprite = frame;
                yield return new WaitForSeconds(frameDuration);
            }
        }

        // Si todavía se puede volver a comprar, el cofre "se recompone" solo
        // (vuelve al cuadro cerrado) apenas se apaga el resumen, como si
        // hubiera un cofre nuevo esperando — si no, se queda abierto para
        // siempre (isBusy queda en true y el precio de recompra nunca vuelve
        // a mostrarse, total ya no se puede volver a comprar de todos modos).
        if (!IsFullyUsed)
        {
            yield return new WaitForSeconds(summaryDuration);

            if (activeFrames != null && activeFrames.Length > 0)
            {
                spriteRenderer.sprite = activeFrames[0];
            }

            isBusy = false;
        }
    }

    /// <summary>Qué set de sprites usar según hacia dónde mira el cofre —
    /// si no hay un set dedicado para esa dirección (el tileset no tiene esa
    /// variante, o simplemente no se asignó), se reusa `frames` (Down) tal
    /// cual en vez de dejar al cofre sin sprite.</summary>
    /// <summary>Si esta orientacion tiene SU PROPIO arte, sin caer al de
    /// frente. La respuesta importa al generador: un cofre girado a una
    /// orientacion sin arte se dibuja con el arte de otra — que es justo el
    /// bug reportado de "cofres volteando a un lado con la pared en otro".
    ///
    /// La raiz de aquel bug era ademas un override de escena que habia
    /// metido el arte DE COSTADO en el array del frente (ya corregido en la
    /// escena); esto es la defensa para que ningun dato torcido lo vuelva a
    /// producir en silencio.</summary>
    public bool HasFacingArt(ChestFacing facing)
    {
        switch (facing)
        {
            case ChestFacing.Up: return framesUp != null && framesUp.Length > 0;
            case ChestFacing.Left:
            case ChestFacing.Right: return framesSide != null && framesSide.Length > 0;
            default: return frames != null && frames.Length > 0;
        }
    }

    private Sprite[] GetActiveFrames()
    {
        switch (facingDirection)
        {
            case ChestFacing.Up: return (framesUp != null && framesUp.Length > 0) ? framesUp : frames;
            case ChestFacing.Left:
            case ChestFacing.Right:
                return (framesSide != null && framesSide.Length > 0) ? framesSide : frames;
            default: return frames;
        }
    }

    /// <summary>Los cofres que se abren al superar una ronda récord usan el
    /// diseño metálico generado por código desde el primer cuadro. Los cofres
    /// comprables conservan sus sprites asignados en el prefab.</summary>
    private Sprite[] GetVisualFrames()
    {
        if (IsAutoFree)
        {
            Sprite[] arcane = ArcaneChestSpriteFactory.Frames;
            if (arcane != null && arcane.Length > 0) return arcane;
        }

        return GetActiveFrames();
    }

    private static Vector2 FacingToVector(ChestFacing facing)
    {
        switch (facing)
        {
            case ChestFacing.Up: return Vector2.up;
            case ChestFacing.Left: return Vector2.left;
            case ChestFacing.Right: return Vector2.right;
            default: return Vector2.down;
        }
    }
}
