using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// La base de las TRAMPAS OFENSIVAS DESPLEGABLES: las que el jugador compra en
/// la Tienda, coloca y orienta a mano, y después administra caminando hasta
/// ellas. El Cañón de Meteoritos (`MeteorCannon`) es la primera; está pensado
/// para que la segunda no tenga que volver a escribir nada de esto.
///
/// ====================== QUÉ ES COMÚN Y QUÉ NO ======================
///
/// Acá vive lo que es igual en cualquier trampa de esta familia, porque es lo
/// que la define como familia:
///   - La MUNICIÓN, con su capacidad base y su excedente.
///   - La ESPERA entre disparos.
///   - La ORIENTACIÓN, y que se pueda volver a girar y a mover.
///   - El CARTEL de proximidad y el panel que abre.
///   - El SIGNO DE ADMIRACIÓN cuando se queda sin munición.
///   - La BÚSQUEDA DE BLANCO EN LÍNEA RECTA, que es lo que hace a estas trampas
///     distintas de las de contacto (un pincho no apunta).
///
/// Y lo que cambia se pregunta a la subclase: cómo se llama, cómo se dibuja,
/// cuánto aguanta, cuánto cuesta recargar, cuántos tiros salen por tanda y —lo
/// único de verdad propio— QUÉ DISPARA (`FireOne`).
///
/// ====================== POR QUÉ NO ES MÁS GRANDE QUE ESTO ======================
///
/// La tentación con una "primera de una familia" es escribir el marco para las
/// cinco que todavía no existen: tipos de munición, modificadores, estados. No
/// hay nada de eso acá a propósito. Lo que está en esta clase está porque el
/// Cañón ya lo usa — ni un gancho de más. Una trampa futura que necesite algo
/// distinto lo va a pedir cuando exista, y entonces se sabrá qué forma tiene que
/// tener; adivinarlo hoy sale peor.
///
/// ====================== LA TRAMPA APUNTA A ENEMIGOS, LA EXPLOSIÓN NO DISTINGUE ======================
///
/// Hay dos preguntas distintas y es importante no mezclarlas:
///   - "¿A QUÉ LE DISPARO?" → solo a enemigos válidos, y eso lo contesta
///     `EnemyTargeting.GetHealth`, el embudo único de todo el juego. Una trampa
///     del jugador que se pusiera a disparar a un aliado sería un error.
///   - "¿A QUIÉN ALCANZA LO QUE DISPARÉ?" → a lo que esté ahí. Esa parte la
///     decide el proyectil, y en el caso del Cañón alcanza aliados a propósito
///     (ver `CannonMeteor`).
/// Dicho de otro modo: el cañón nunca ELIGE a un amigo, pero la onda expansiva
/// tampoco lo esquiva.
/// </summary>
public abstract class DeployableTrap : MonoBehaviour
{
    private static readonly List<DeployableTrap> activeTraps = new List<DeployableTrap>();
    // ====================== LO QUE DEFINE CADA TRAMPA ======================

    public abstract string DisplayName { get; }

    /// <summary>Capacidad normal del cargador.</summary>
    public abstract int BaseAmmoCapacity { get; }

    /// <summary>Hasta cuánto se puede pasar de la capacidad normal. El tope
    /// real es `BaseAmmoCapacity + OverflowAmmoCapacity`.</summary>
    public abstract int OverflowAmmoCapacity { get; }

    /// <summary>Lo que cuesta un tiro de munición al recargar.</summary>
    public abstract int ReloadCostPerUnit { get; }

    /// <summary>Segundos de espera DESPUÉS de la tanda. Ver `Fire`.</summary>
    public abstract float Cooldown { get; }

    /// <summary>Cuántos tiros salen en una tanda. Cada uno gasta munición.</summary>
    public abstract int ShotsPerBurst { get; }

    /// <summary>Cuánto se separan entre sí los tiros de una misma tanda.</summary>
    public abstract float SecondsBetweenBurstShots { get; }

    /// <summary>Hasta dónde busca blanco, en celdas.</summary>
    public abstract float Range { get; }

    /// <summary>Desde dónde sale el proyectil, medido desde el centro de la
    /// trampa a lo largo de su dirección — o sea, el largo de la boca.</summary>
    public abstract float MuzzleOffset { get; }

    protected abstract void FireOne(Vector2 muzzle, Vector2 direction);

    /// <summary>Las filas de mejora propias de esta trampa, para el panel. La
    /// fila de recarga y la de mover NO van acá: son de todas, y las agrega
    /// esta clase.</summary>
    public abstract List<ShopRowData> GetUpgradeRows();

    // ====================== LO COMPARTIDO ======================

    /// <summary>Hasta dónde se puede acercar el jugador para que aparezca el
    /// cartel y se pueda abrir el panel. Mismo número que la palanca de la reja
    /// y la puerta de paga: estos carteles son un solo lenguaje.</summary>
    public const float InteractRange = 1.6f;

    public const KeyCode InteractKey = KeyCode.E;

    /// <summary>Qué tan ancho es el pasillo por el que la trampa ve. Medio
    /// radio: un carril de una celda de ancho.
    ///
    /// ESTE NÚMERO ES LA MECÁNICA ENTERA. Más ancho y la trampa empieza a
    /// acertarle a cosas que el jugador no diría que están "enfrente", y la
    /// orientación deja de importar; más angosto y un enemigo caminando
    /// exactamente por el centro del pasillo se escaparía por medio píxel. Con
    /// 0.5 el carril coincide con la celda a la que apunta el dibujo.</summary>
    private const float LaneHalfWidth = 0.5f;

    /// <summary>Cada cuánto se muestrea la línea al buscar blanco.</summary>
    private const float LaneStep = 0.5f;

    /// <summary>Cada cuánto se busca blanco. No hace falta cada cuadro: la
    /// trampa no persigue a nadie, solo mira si ya hay alguien en la línea, y
    /// hacerlo 60 veces por segundo son 60 barridos de física por trampa por
    /// nada.</summary>
    private const float ScanInterval = 0.12f;

    private int ammo;
    private float cooldownLeft;
    private float scanTimer;
    private int burstLeft;
    private float burstTimer;

    private SpriteRenderer body;
    private TextMesh prompt;
    private TextMesh emptyMark;
    private Transform player;

    public int Ammo => ammo;
    public int MaxAmmo => BaseAmmoCapacity + OverflowAmmoCapacity;
    public bool IsEmpty => ammo <= 0;
    public float CooldownLeft => cooldownLeft;

    /// <summary>Hacia dónde dispara. Sale del propio `transform`, no de un
    /// número aparte: así no hay dos verdades que puedan desincronizarse — lo
    /// que el jugador ve girar ES lo que apunta.
    ///
    /// Es `up` y no `right` porque los dibujos de esta familia se dibujan
    /// apuntando hacia +Y (ver `CannonSpriteFactory`), así que a rotación 0 la
    /// dirección es "como está dibujado".</summary>
    public Vector2 Facing => transform.up;

    /// <summary>El panel abierto ahora mismo, si hay alguno. Estático porque es
    /// una sola ventana para todas las trampas: dos paneles abiertos a la vez
    /// se taparían entre sí.</summary>
    public static DeployableTrap OpenPanelOwner { get; private set; }

    /// <summary>True cuando una trampa desplegable cercana debe ganar la
    /// pulsación E frente a interacciones de menor prioridad como la tienda
    /// del Centro. Evita depender del orden de Update de Unity.</summary>
    public static bool ReservesInteractKeyFor(Transform player)
    {
        if (player == null) return false;
        for (int i = activeTraps.Count - 1; i >= 0; i--)
        {
            DeployableTrap trap = activeTraps[i];
            if (trap == null || !trap.isActiveAndEnabled)
            {
                activeTraps.RemoveAt(i);
                continue;
            }
            if (TrapPlacer.IsPlacingThis(trap)) return true;
            if (trap == OpenPanelOwner
                || Vector2.Distance(player.position, trap.transform.position) <= InteractRange)
                return true;
        }
        return false;
    }

    protected virtual void Awake()
    {
        if (!activeTraps.Contains(this)) activeTraps.Add(this);
        body = GetComponent<SpriteRenderer>();
        BuildPrompt();
        BuildEmptyMark();
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        // ====================== NACE ENFRIANDO, NO CARGADA ======================
        //
        // Reporte: "al colocar trampa canion debe empezar con cooldown antes
        // de su primer ataque para que no golpee a player justo al colocar el
        // canion".
        //
        // `cooldownLeft` arrancaba en cero, asi que el primer `Update` ya podia
        // disparar — y al colocarla el jugador esta literalmente pegado a la
        // boca. La trampa cobraba al que acababa de pagarla.
        //
        // Empieza con su propio enfriamiento puesto: el mismo numero que
        // separa sus tiros, asi que el jugador tiene exactamente el tiempo que
        // ya conoce para apartarse. Y la mejora de recarga rapida lo acorta
        // tambien aca, sola, porque sale de la misma propiedad.
        cooldownLeft = Cooldown;
    }

    /// <summary>Cuántos tiros tiene cargados al nacer. La llama quien la
    /// compra, según qué opción de la Tienda haya elegido.</summary>
    public void LoadAmmo(int amount)
    {
        ammo = Mathf.Clamp(amount, 0, MaxAmmo);
    }

    /// <summary>Mete munición cobrando. Devuelve cuántos tiros entraron de
    /// verdad — puede ser menos de los pedidos si no alcanzaba la energía o si
    /// ya estaba al tope.</summary>
    public int TryReload(int wanted)
    {
        int room = MaxAmmo - ammo;
        if (room <= 0) return 0;

        int affordable = ReloadCostPerUnit > 0 ? Currency.Amount / ReloadCostPerUnit : wanted;

        int amount = Mathf.Min(wanted, room, affordable);
        if (amount <= 0) return 0;

        // SE COBRA POR LO QUE ENTRÓ, no por lo que se pidió. Cobrar 20 tiros y
        // meter 3 porque no había lugar es robarle al jugador por un redondeo
        // que él no puede ver.
        if (!Currency.TrySpend(amount * ReloadCostPerUnit)) return 0;

        ammo += amount;
        RefreshStatusMarks();

        return amount;
    }

    private void Update()
    {
        if (cooldownLeft > 0f) cooldownLeft -= Time.deltaTime;

        UpdateBurst();
        UpdatePrompt();
        RefreshStatusMarks();

        // NO BUSCA BLANCO MIENTRAS SE LA ESTÁ COLOCANDO. Durante la vista
        // previa la trampa todavía no existe para el mundo: si disparara,
        // dispararía desde un fantasma que el jugador todavía puede cancelar.
        if (TrapPlacer.IsPlacingThis(this)) return;

        if (burstLeft > 0) return;
        if (cooldownLeft > 0f) return;
        if (IsEmpty) return;

        scanTimer -= Time.deltaTime;
        if (scanTimer > 0f) return;
        scanTimer = ScanInterval;

        if (HasTargetInLine()) StartBurst();
    }

    /// <summary>Arranca la tanda. OJO CON EL ORDEN: la espera NO empieza acá.
    ///
    /// El encargo lo pide explícito —"el cooldown arranca recién después de la
    /// tanda"— y la razón es que si empezara al primer tiro, el disparo triple
    /// se comería dos de sus diez segundos de espera en su propia ráfaga: la
    /// mejora que compraste para disparar más te dejaría disparando antes de lo
    /// previsto en una ronda y, peor, las tres variantes tendrían cadencias
    /// reales distintas de las anunciadas. Se arranca en `UpdateBurst`, cuando
    /// sale el último tiro.</summary>
    private void StartBurst()
    {
        burstLeft = Mathf.Max(1, ShotsPerBurst);
        burstTimer = 0f;
    }

    private void UpdateBurst()
    {
        if (burstLeft <= 0) return;

        burstTimer -= Time.deltaTime;
        if (burstTimer > 0f) return;

        // SI SE QUEDÓ SIN MUNICIÓN A MITAD DE LA TANDA, la tanda se corta y la
        // espera arranca igual. Un disparo triple con 2 tiros cargados saca 2 y
        // espera: no se queda trabado esperando un tercero que no existe.
        if (IsEmpty)
        {
            burstLeft = 0;
            cooldownLeft = Cooldown;
            return;
        }

        ammo--;
        FireOne((Vector2)transform.position + Facing * MuzzleOffset, Facing);

        burstLeft--;
        burstTimer = SecondsBetweenBurstShots;

        if (burstLeft <= 0) cooldownLeft = Cooldown;
    }

    /// <summary>¿Hay un enemigo válido en la línea de tiro?
    ///
    /// Se camina la línea de a pasos cortos y se para en la primera pared: un
    /// enemigo al otro lado del muro no está "enfrente", y dejar que cuente
    /// sería disparar contra la piedra una y otra vez hasta gastar los 20
    /// meteoritos.</summary>
    private bool HasTargetInLine()
    {
        Vector2 origin = (Vector2)transform.position + Facing * MuzzleOffset;

        for (float distance = 0f; distance <= Range; distance += LaneStep)
        {
            Vector2 point = origin + Facing * distance;

            if (LavaTerrain.IsBlocked(point)) return false;

            Collider2D[] hits = Physics2D.OverlapCircleAll(point, LaneHalfWidth);

            for (int i = 0; i < hits.Length; i++)
            {
                Health health = EnemyTargeting.GetHealth(hits[i]);
                if (health == null) continue;
                if (health.CurrentHealth <= 0) continue;

                // Y TIENE QUE ESTAR DE VERDAD EN EL CARRIL. El círculo de
                // muestreo es redondo, así que roza celdas de los costados: sin
                // esta cuenta, la trampa le dispararía a alguien que pasa por el
                // pasillo de al lado y el jugador no entendería por qué.
                Vector2 toTarget = (Vector2)health.transform.position - origin;
                float across = Mathf.Abs(toTarget.x * Facing.y - toTarget.y * Facing.x);
                if (across > LaneHalfWidth + 0.35f) continue;

                // Y ADELANTE, no atrás: el producto escalar negativo es algo
                // que está del lado de la culata.
                if (Vector2.Dot(toTarget, Facing) < 0f) continue;

                return true;
            }
        }

        return false;
    }

    // ====================== CARTEL Y PANEL ======================

    private void UpdatePrompt()
    {
        if (prompt == null) return;

        if (player == null || TrapPlacer.IsPlacingThis(this))
        {
            prompt.text = "";
            return;
        }

        bool near = Vector2.Distance(player.position, transform.position) <= InteractRange;

        // El panel es la única interfaz visible y no deja que el cartel del
        // mundo quede flotando encima. Tampoco se abre sobre otra ventana.
        if (OpenPanelOwner == this)
        {
            if (!near) ClosePanel();
            prompt.text = "";
            return;
        }

        if (FullScreenPanels.AnyOpen || FullScreenPanels.ContentWindowOpen)
        {
            prompt.text = "";
            return;
        }

        if (!near)
        {
            prompt.text = "";

            // Y SI SE ALEJÓ CON EL PANEL ABIERTO, se cierra. Un panel que
            // sigue abierto a diez celdas de distancia deja al jugador
            // administrando una trampa que ya no tiene delante.
            if (OpenPanelOwner == this) ClosePanel();
            return;
        }

        bool otherPriority = OpenPanelOwner != this
            && BookshelfArchive.BlocksOtherInteractKeyActions;
        prompt.text = otherPriority || OpenPanelOwner == this ? "" : DisplayName + " (E/F)";

        bool openPanelPressed = Input.GetKeyDown(InteractKey) || Input.GetKeyDown(KeyCode.F);
        if (PlayerInputLock.Allows && openPanelPressed && Time.timeScale > 0f
            && !FullScreenPanels.AnyOpen && !FullScreenPanels.ContentWindowOpen
            && !BookshelfArchive.InteractKeyConsumedThisFrame
            && !otherPriority)
        {
            if (Input.GetKeyDown(InteractKey)) BookshelfArchive.ConsumeInteractKey();
            OpenPanel();
        }
    }

    private void OpenPanel()
    {
        EnergyCenterShop.CloseAllForTrapPriority();
        OpenPanelOwner = this;
        TrapPanelUI.Show(this);
    }

    public void ClosePanel()
    {
        if (OpenPanelOwner == this) OpenPanelOwner = null;
        TrapPanelUI.Hide();
    }

    public static void NotifyPanelHidden(DeployableTrap trap)
    {
        if (OpenPanelOwner == trap) OpenPanelOwner = null;
    }

    private void OnDestroy()
    {
        activeTraps.Remove(this);
        if (OpenPanelOwner == this) ClosePanel();
    }

    /// <summary>Las filas del panel: las propias de la trampa, más la recarga y
    /// el mover, que son de todas.</summary>
    public List<ShopRowData> BuildPanelRows()
    {
        List<ShopRowData> rows = new List<ShopRowData>();

        // LA RECARGA VA PRIMERA porque es lo que el jugador viene a hacer nueve
        // de cada diez veces que se acerca. Las mejoras son la visita rara.
        rows.Add(new ShopRowData
        {
            label = "Recargar (" + ReloadCostPerUnit + " por tiro)",
            icon = MeteorVisualFactory.Rock,
            getCost = () => ReloadCostPerUnit * ReloadBatch(),
            getPurchases = () => 0,
            maxLevel = 0,
            isLocked = () => ammo >= MaxAmmo,
            buy = () => TryReload(ReloadBatch()),
        });

        rows.AddRange(GetUpgradeRows());

        rows.Add(new ShopRowData
        {
            label = "Mover y girar",
            icon = QuickShopIconFactory.Spiral(24, new Color(0.7f, 0.85f, 1f), 3),
            getCost = () => 0,
            getPurchases = () => 0,
            maxLevel = 0,
            buy = Reposition,
        });

        return rows;
    }

    /// <summary>Cuántos tiros intenta meter un clic de recarga: los que faltan
    /// para llenar, hasta lo que alcance la energía.
    ///
    /// NO ES "DE A UNO" ni "siempre 20". De a uno obligaría a veinte clics para
    /// llenar un cañón vacío; de a 20 fijos no dejaría al que tiene 30 de
    /// energía comprar los 15 tiros que puede pagar. Lo que falte, hasta donde
    /// llegue el bolsillo: una fila, un precio que se entiende, y el clic hace
    /// lo máximo posible.</summary>
    private int ReloadBatch()
    {
        int room = MaxAmmo - ammo;
        if (room <= 0) return 0;

        int affordable = ReloadCostPerUnit > 0 ? Currency.Amount / ReloadCostPerUnit : room;

        return Mathf.Max(1, Mathf.Min(room, affordable));
    }

    private void Reposition()
    {
        ClosePanel();

        TrapPlacer placer = TrapPlacer.Ensure();
        if (placer != null) placer.BeginReposition(this);
    }

    // ====================== DIBUJOS AUXILIARES ======================

    private void BuildPrompt()
    {
        // Mismos números que el cartel de la palanca y de la puerta de paga
        // (`GrateLever.BuildPrompt`): un solo lenguaje de carteles flotantes.
        GameObject obj = new GameObject("CartelDeLaTrampa");
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = new Vector3(0f, 0.7f, 0f);
        obj.transform.localScale = Vector3.one * 0.08f;

        prompt = obj.AddComponent<TextMesh>();
        prompt.text = "";
        prompt.color = Color.white;
        prompt.fontSize = 24;
        prompt.anchor = TextAnchor.LowerCenter;
        prompt.alignment = TextAlignment.Center;

        MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
        if (renderer != null) renderer.sortingOrder = 10;
    }

    /// <summary>El signo de admiración de "me quedé sin munición".
    ///
    /// SE VE DE LEJOS Y SIN ACERCARSE, a diferencia del cartel de arriba. Es
    /// toda su razón de ser: una trampa vacía no hace nada y no se queja, así
    /// que sin esto el jugador descubre que estaba vacía cuando ya lo
    /// rodearon. Va en amarillo porque es un aviso, no un daño.</summary>
    private void BuildEmptyMark()
    {
        GameObject obj = new GameObject("SinMunicion");
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        obj.transform.localScale = Vector3.one * 0.1f;

        emptyMark = obj.AddComponent<TextMesh>();
        emptyMark.text = "!";
        emptyMark.color = new Color(1f, 0.85f, 0.2f);
        emptyMark.fontSize = 34;
        emptyMark.fontStyle = FontStyle.Bold;
        emptyMark.anchor = TextAnchor.LowerCenter;
        emptyMark.alignment = TextAlignment.Center;

        MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
        if (renderer != null) renderer.sortingOrder = 11;

        obj.SetActive(false);
    }

    /// <summary>Los tres avisos de estado, y en qué orden mandan.
    ///
    /// ====================== EL "!" GANA SIEMPRE ======================
    ///
    /// Son tres cosas que pueden querer el mismo sitio encima de la trampa:
    /// la barra de espera, el visto verde de "lista" y el signo de "sin
    /// munición". El encargo pide que el `!` tenga prioridad y que no se
    /// empalme con el visto, y tiene razón de sobra: una trampa vacía no está
    /// lista para nada, así que un visto verde encima de un cargador vacío
    /// sería una mentira — justo la clase de mentira que hace que el jugador
    /// deje de mirar el aviso.
    ///
    /// Por eso es excluyente y en este orden:
    ///   1. VACÍA  -> el "!", y nada más.
    ///   2. ESPERANDO -> la barra, llenándose.
    ///   3. LISTA -> el visto verde.</summary>
    private void RefreshStatusMarks()
    {
        bool placing = TrapPlacer.IsPlacingThis(this);

        bool empty = IsEmpty && !placing;
        bool waiting = !empty && !placing && CooldownLeft > 0f;
        bool ready = !empty && !placing && CooldownLeft <= 0f;

        RefreshEmptyMark(empty);
        RefreshCooldownBar(waiting);
        RefreshReadyCheck(ready);
    }

    private SpriteRenderer cooldownBack;
    private SpriteRenderer cooldownFill;
    private TextMesh readyCheck;

    private static readonly Color BarBack = new Color(0.08f, 0.08f, 0.11f, 0.85f);
    private static readonly Color BarFill = new Color(1f, 0.72f, 0.25f);
    private static readonly Color ReadyGreen = new Color(0.4f, 1f, 0.45f);

    /// <summary>Ancho de la barra, en unidades de mundo. Del ancho del cuerpo
    /// de la trampa: una barra más larga que el objeto que describe se lee
    /// como que pertenece a otra cosa.</summary>
    private const float BarWidth = 0.7f;
    private const float BarHeight = 0.1f;

    private void RefreshCooldownBar(bool show)
    {
        if (cooldownBack == null && show) BuildCooldownBar();
        if (cooldownBack == null) return;

        if (cooldownBack.enabled != show)
        {
            cooldownBack.enabled = show;
            cooldownFill.enabled = show;
        }

        if (!show) return;

        // De 0 a 1 a medida que la espera se agota: la barra se LLENA hacia
        // "listo" en vez de vaciarse. Llena = puede disparar, que es la
        // lectura que el jugador quiere de un vistazo.
        float total = Mathf.Max(0.0001f, Cooldown);
        float done = Mathf.Clamp01(1f - CooldownLeft / total);

        // Se escala desde el borde izquierdo moviendo el centro a la par, que
        // es como se hace crecer una barra sin un sprite de 9 cortes.
        cooldownFill.transform.localScale = new Vector3(BarWidth * done, BarHeight, 1f);
        cooldownFill.transform.localPosition = new Vector3(
            -BarWidth * 0.5f + BarWidth * done * 0.5f, BarY, 0f);

        // La barra no gira con la trampa: un cañón apuntando abajo tendría su
        // barra de cabeza.
        cooldownBack.transform.rotation = Quaternion.identity;
        cooldownFill.transform.rotation = Quaternion.identity;
    }

    private const float BarY = 0.52f;

    private void BuildCooldownBar()
    {
        GameObject backObj = new GameObject("EsperaFondo");
        backObj.transform.SetParent(transform, false);
        backObj.transform.localPosition = new Vector3(0f, BarY, 0f);
        backObj.transform.localScale = new Vector3(BarWidth, BarHeight, 1f);

        cooldownBack = backObj.AddComponent<SpriteRenderer>();
        cooldownBack.sprite = FlatSprite();
        cooldownBack.color = BarBack;
        cooldownBack.sortingOrder = 10;

        GameObject fillObj = new GameObject("EsperaRelleno");
        fillObj.transform.SetParent(transform, false);

        cooldownFill = fillObj.AddComponent<SpriteRenderer>();
        cooldownFill.sprite = FlatSprite();
        cooldownFill.color = BarFill;
        cooldownFill.sortingOrder = 11;
    }

    private void RefreshReadyCheck(bool show)
    {
        if (readyCheck == null && show) BuildReadyCheck();
        if (readyCheck == null) return;

        if (readyCheck.gameObject.activeSelf != show) readyCheck.gameObject.SetActive(show);
        if (!show) return;

        readyCheck.transform.rotation = Quaternion.identity;
    }

    private void BuildReadyCheck()
    {
        GameObject obj = new GameObject("Lista");
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        obj.transform.localScale = Vector3.one * 0.085f;

        readyCheck = obj.AddComponent<TextMesh>();

        // Una palomita de texto y no un sprite: el resto de los avisos de esta
        // clase ya son `TextMesh` (el "!"), y mezclar los dos caminos para
        // dibujar dos marcas del mismo tamaño en el mismo sitio sería tener
        // dos formas de centrar lo mismo.
        readyCheck.text = "\u2713";
        readyCheck.color = ReadyGreen;
        readyCheck.fontSize = 34;
        readyCheck.fontStyle = FontStyle.Bold;
        readyCheck.anchor = TextAnchor.LowerCenter;
        readyCheck.alignment = TextAlignment.Center;

        MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
        if (renderer != null) renderer.sortingOrder = 11;
    }

    private static Sprite flatSprite;

    /// <summary>Un cuadrado blanco de un píxel, para las barras. Mismo truco
    /// que `PaidRoomDoor.GetFlatSprite`.</summary>
    private static Sprite FlatSprite()
    {
        if (flatSprite != null) return flatSprite;

        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.filterMode = FilterMode.Point;
        tex.Apply();

        flatSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1);
        return flatSprite;
    }

    private void RefreshEmptyMark(bool show)
    {
        if (emptyMark == null) return;

        if (emptyMark.gameObject.activeSelf != show) emptyMark.gameObject.SetActive(show);

        if (!show) return;

        // Latiendo despacio, para que se note sin gritar. El cartel fijo se
        // vuelve parte del decorado a los diez segundos.
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f);
        emptyMark.color = new Color(1f, 0.85f, 0.2f, pulse);

        // EL SIGNO NO GIRA CON LA TRAMPA. Es hijo del transform, así que al
        // rotar el cañón 180 grados el "!" quedaba de cabeza — un cartel al
        // revés se lee peor que ninguno.
        emptyMark.transform.rotation = Quaternion.identity;
    }

    /// <summary>Lo que la vista previa necesita cambiar de la trampa de verdad
    /// para pasar a ser un fantasma, y para volver. Lo decide la trampa porque
    /// cada una sabe qué partes suyas hay que apagar.</summary>
    public virtual void SetGhost(bool ghost, Color ghostTint)
    {
        if (body == null) body = GetComponent<SpriteRenderer>();
        if (body != null) body.color = ghost ? ghostTint : Color.white;

        Collider2D[] colliders = GetComponentsInChildren<Collider2D>();
        for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = !ghost;

        if (prompt != null) prompt.text = "";
    }
}
