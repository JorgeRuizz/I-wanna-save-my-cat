using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tienda propia del Centro de Energía — DISTINTA a la del jugador
/// (`Shop.cs`): acá se compran habilidades de defensa PARA el Centro
/// (`EnergyCenterProgress`), con el mismo dinero de siempre (`Currency`),
/// pero cada una es un desbloqueo de una sola vez, sin niveles — una vez
/// comprada, escala sola con las mejoras generales del jugador (ver cada
/// habilidad: `EnergyCenterAutoDagger`/`EnergyCenterVampireGuard`/
/// `EnergyCenterThornsBarrier`).
///
/// Se abre/cierra caminando cerca (mismo patrón interact-range + tecla que
/// `LevelExitDoor`), no por menú — pensado para vivir en el mismo
/// GameObject que el Centro, o como hijo suyo.
/// </summary>
public class EnergyCenterShop : MonoBehaviour
{
    private static readonly List<EnergyCenterShop> ActiveShops = new List<EnergyCenterShop>();

    [Header("Interacción (caminar cerca + tecla, mismo patrón que la puerta de salida)")]
    [SerializeField] private float interactRange = 1.6f;
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private TextMesh promptLabel;
    /// <summary>Vacio a proposito desde que los carteles de proximidad son
    /// botones: el Centro YA tenia el suyo (`EnergyCenterShopButton`, uno para
    /// todos los Centros, con su bolsa dorada), asi que el texto era lo unico
    /// repetido de los dos. El campo se deja —no se borra— para que una escena
    /// que le haya puesto un texto a mano siga mandando.</summary>
    [SerializeField] private string openPrompt = "";
    [SerializeField] private string closePrompt = "Cerrar (E)";

    [Header("Panel (empieza apagado)")]
    [SerializeField] private GameObject panel;

    [Header("Insignia de \"esto es del Centro\" — un corazoncito generado por código (HeartSpriteFactory, mismo dibujo que el núcleo real del Centro) puesto en cada fila, al lado del ícono de la habilidad — así no se confunde con el ícono idéntico que tiene esa misma habilidad en la Tienda del jugador. Dejá en None cualquiera que no uses.")]
    [SerializeField] private Image autoDaggerCenterBadge;
    [SerializeField] private Image vampireGuardCenterBadge;
    [SerializeField] private Image thornsBarrierCenterBadge;
    [SerializeField] private Image freezeBurstCenterBadge;
    [SerializeField] private Image electricBurstCenterBadge;
    [SerializeField] private Image slowFieldCenterBadge;
    [SerializeField] private int centerBadgeSize = 48;
    [SerializeField] private Color centerBadgeMainColor = new Color(0.85f, 0.08f, 0.12f);
    [SerializeField] private Color centerBadgeShadeColor = new Color(0.55f, 0.03f, 0.06f);

    [Header("Daga Automática del Centro — reusa el ícono de \"Daga Automática\" del jugador")]
    [SerializeField] private int autoDaggerCost = 40;
    [SerializeField] private Image autoDaggerIcon;
    [SerializeField] private Text autoDaggerCostText;
    [SerializeField] private Button autoDaggerButton;

    [Header("Vampiro Guardia — reusa el ícono de \"Vampiro Acompañante\" del jugador")]
    [SerializeField] private int vampireGuardCost = 50;
    [SerializeField] private Image vampireGuardIcon;
    [SerializeField] private Text vampireGuardCostText;
    [SerializeField] private Button vampireGuardButton;

    [Header("Barrera de Espinas — reusa el ícono de \"Aura de Espinas\" del jugador")]
    [SerializeField] private int thornsBarrierCost = 45;
    [SerializeField] private Image thornsBarrierIcon;
    [SerializeField] private Text thornsBarrierCostText;
    [SerializeField] private Button thornsBarrierButton;

    [Header("Golpe Congelante Propio — reusa el ícono de \"Golpe Congelante\" del jugador")]
    [SerializeField] private int freezeBurstCost = 55;
    [SerializeField] private Image freezeBurstIcon;
    [SerializeField] private Text freezeBurstCostText;
    [SerializeField] private Button freezeBurstButton;

    [Header("Contragolpe Eléctrico — reusa el ícono de \"Tormenta Eléctrica\" del jugador")]
    [SerializeField] private int electricBurstCost = 50;
    [SerializeField] private Image electricBurstIcon;
    [SerializeField] private Text electricBurstCostText;
    [SerializeField] private Button electricBurstButton;

    [Header("Esquiva del Centro — habilidad nueva, sin ícono de arte propio: usa el generado por código (un cometa, que es lo más parecido a un dash que hay en la fábrica de íconos)")]
    [SerializeField] private int dodgeCost = 45;

    [Tooltip("Levitación: el Centro deja de rodar por el piso y vuelve a flotar. CARA A PROPÓSITO — es la compra que elimina de un saque el riesgo de perderlo en un pozo, que es el peligro más grande que tiene. Las otras seis le agregan una defensa; esta le quita un problema.")]
    [SerializeField] private int levitationCost = 70;

    [Tooltip("Camuflaje: el Centro se hace pasar por enemigo y dejan de atacarlo. LA MAS CARA DE LA LISTA a proposito — las otras le dan una forma de pelear, esta hace que la pelea no ocurra.")]
    [SerializeField] private int camouflageCost = 100;

    [Header("Campo de Ralentización — reusa el ícono de \"Ventisca Helada\" del jugador")]
    [SerializeField] private int slowFieldCost = 45;

    [Tooltip("Eclipse Lunar: la gravedad del Centro lunar arrastra enemigos hacia el y los aturde al soltarlos. Solo trabaja desde el piso 2 (la Luna); comprado antes, queda esperando su piso.")]
    [SerializeField] private int eclipseCost = 55;

    [Tooltip("Eco Lunar: el Centro repite un golpe tuyo cada tanto, mas debil y con retraso. Solo trabaja desde el piso 2 (la Luna); comprado antes, queda esperando su piso.")]
    [SerializeField] private int echoCost = 60;
    [SerializeField] private Image slowFieldIcon;
    [SerializeField] private Text slowFieldCostText;
    [SerializeField] private Button slowFieldButton;

    [Header("Feedback (no alcanza / ya comprado)")]
    [SerializeField] private Text statusText;
    [SerializeField] private string notEnoughMessage = "No te alcanza";
    [SerializeField] private string boughtLabel = "Comprado";
    [SerializeField] private float statusMessageDuration = 1.5f;
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private float notEnoughShakeMagnitude = 0.15f;

    private Transform player;
    /// <summary>Las defensas de ESTE Centro — la tienda es un componente
    /// suyo, asi que "mis defensas" es literal.
    ///
    /// ====================== LA DONACION LE COMPRA A UNO SOLO ======================
    ///
    /// Antes todo esto escribia en `EnergyCenterProgress`, que era global: con
    /// dos Centros en el piso, donarle a uno le daba la defensa a los dos. Era
    /// el defecto anotado como C3 en los pendientes.
    ///
    /// Ahora compra el que cobra. Ver `EnergyCenterUpgrades`.</summary>
    private EnergyCenterUpgrades mine;

    /// <summary>Las mejoras del Centro al que pertenece esta tienda.
    ///
    /// ====================== NO PUEDE SER NULL ======================
    ///
    /// Porque si lo es, las nueve compras cobran y no aplican: todas hacen
    /// `TrySpendWithFeedback` y recien despues escriben `Mine.Algo = true`.
    /// Eso fue un defecto de verdad (ver `BuyCamouflage`), y la forma de que
    /// no vuelva a pasar no es ponerle una guarda a cada una de las nueve: es
    /// que no haya null que guardar.
    ///
    /// `Ensure` es idempotente y esta tienda vive EN el objeto del Centro
    /// (ver el comentario de la clase), asi que pedirlo aca no puede montarlo
    /// en el objeto equivocado. No es un segundo duenio: el duenio sigue
    /// siendo el Centro, que las instala al nacer — esto es la red.</summary>
    private EnergyCenterUpgrades Mine
    {
        get
        {
            if (mine != null) return mine;

            EnergyCenterUpgrades.Ensure(gameObject);
            mine = GetComponent<EnergyCenterUpgrades>();

            return mine;
        }
    }

    /// <summary>Lee una defensa con tolerancia a que el componente no esté
    /// todavía. Las filas de la tienda se refrescan muy temprano.</summary>
    private static bool Has(EnergyCenterUpgrades of,
        System.Func<EnergyCenterUpgrades, bool> pick)
    {
        return of != null && pick(of);
    }

    private EnergyCenterEffects centerEffects;
    private float statusTimer;
    private bool isOpen;

    /// <summary>Pública de solo lectura para que `EnergyCenterShopUI` sepa
    /// cuándo mostrarse — notamos que `panel` nunca se asignó en la escena
    /// (queda en None), así que `Open()/Close()` hoy no mostraban/ocultaban
    /// nada en los hechos. El panel nuevo no depende de ese campo viejo.</summary>
    public bool IsOpen => isOpen;

    public static bool AnyOpen
    {
        get
        {
            for (int i = ActiveShops.Count - 1; i >= 0; i--)
            {
                EnergyCenterShop shop = ActiveShops[i];
                if (shop == null || !shop.isActiveAndEnabled)
                {
                    ActiveShops.RemoveAt(i);
                    continue;
                }
                if (shop.isOpen) return true;
            }
            return false;
        }
    }

    /// <summary>Devuelve la tienda del Centro activo más cercano para la
    /// barra rápida. Las filas de `GetRows()` conservan los callbacks de esa
    /// instancia, así que la compra queda asignada al Centro correcto cuando
    /// el piso tiene más de uno. Un Centro absorbido por un libro no puede
    /// recibir compras desde el HUD.</summary>
    public static EnergyCenterShop FindNearestForQuickShop(Transform target)
    {
        if (target == null) return null;

        EnergyCenterShop best = null;
        float bestDistance = float.PositiveInfinity;

        for (int i = ActiveShops.Count - 1; i >= 0; i--)
        {
            EnergyCenterShop candidate = ActiveShops[i];
            if (candidate == null || !candidate.isActiveAndEnabled)
            {
                ActiveShops.RemoveAt(i);
                continue;
            }

            EnergyCenterEffects effects = candidate.centerEffects;
            if (effects == null) effects = candidate.GetComponent<EnergyCenterEffects>();
            if (effects == null) effects = candidate.GetComponentInParent<EnergyCenterEffects>();
            if (effects == null) effects = candidate.GetComponentInChildren<EnergyCenterEffects>(true);
            if (effects != null && effects.IsBookReadingAbsorbed) continue;

            float distance = ((Vector2)(candidate.transform.position - target.position)).sqrMagnitude;
            if (distance >= bestDistance) continue;

            bestDistance = distance;
            best = candidate;
        }

        return best;
    }

    /// <summary>Un panel de trampa desplegable cercano tiene prioridad sobre
    /// la tienda contextual del Centro. Lo llama `DeployableTrap.OpenPanel`
    /// antes de abrir su propio menú.</summary>
    public static void CloseAllForTrapPriority()
    {
        for (int i = ActiveShops.Count - 1; i >= 0; i--)
        {
            EnergyCenterShop shop = ActiveShops[i];
            if (shop == null) ActiveShops.RemoveAt(i);
            else if (shop.isOpen) shop.Close();
        }
    }

    private void OnEnable()
    {
        if (!ActiveShops.Contains(this)) ActiveShops.Add(this);
    }

    private void OnDisable()
    {
        ActiveShops.Remove(this);
    }

    private void Start()
    {
        centerEffects = GetComponent<EnergyCenterEffects>();
        if (centerEffects == null) centerEffects = GetComponentInParent<EnergyCenterEffects>();
        if (centerEffects == null) centerEffects = GetComponentInChildren<EnergyCenterEffects>(true);

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        if (panel != null) panel.SetActive(false);
        ApplyCenterBadges();
        RefreshAll();

        if (GetComponent<EnergyCenterShopUI>() == null) gameObject.AddComponent<EnergyCenterShopUI>();
    }

    /// <summary>Dibuja el corazoncito (HeartSpriteFactory, mismo que el
    /// núcleo real del Centro) una sola vez y lo pone en las 3 filas — así
    /// se ve a simple vista que esa habilidad es del Centro y no del
    /// jugador, aunque el ícono de al lado sea idéntico al de la Tienda de
    /// Habilidades normal.</summary>
    private void ApplyCenterBadges()
    {
        Sprite heart = HeartSpriteFactory.Build(centerBadgeSize, centerBadgeMainColor, centerBadgeShadeColor);

        if (autoDaggerCenterBadge != null) autoDaggerCenterBadge.sprite = heart;
        if (vampireGuardCenterBadge != null) vampireGuardCenterBadge.sprite = heart;
        if (thornsBarrierCenterBadge != null) thornsBarrierCenterBadge.sprite = heart;
        if (freezeBurstCenterBadge != null) freezeBurstCenterBadge.sprite = heart;
        if (electricBurstCenterBadge != null) electricBurstCenterBadge.sprite = heart;
        if (slowFieldCenterBadge != null) slowFieldCenterBadge.sprite = heart;
    }

    private void Update()
    {
        if (statusTimer > 0f)
        {
            statusTimer -= Time.deltaTime;
            if (statusTimer <= 0f && statusText != null) statusText.text = "";
        }

        if (centerEffects != null && centerEffects.IsBookReadingAbsorbed)
        {
            if (isOpen) Close();
            if (promptLabel != null) promptLabel.text = "";
            return;
        }

        if (DeployableTrap.OpenPanelOwner != null)
        {
            if (isOpen) Close();
            if (promptLabel != null) promptLabel.text = "";
            return;
        }

        // Antes esto solo se releía al abrir el panel (Open()) — si agarrás
        // una habilidad del Centro por un cofre MIENTRAS el panel ya está
        // visible (o si el Panel nunca se asignó en el Inspector y por eso
        // siempre está a la vista, sin pasar nunca por Open()), los botones
        // se quedaban con el estado de la última vez que se refrescaron,
        // dejando comprar de nuevo algo que ya tenías. Barato de sobra
        // (solo pisa texto/interactable) como para hacerlo todos los
        // frames y sacarse el problema de encima del todo.
        RefreshAll();

        if (player == null) return;

        bool inRange = Vector2.Distance(transform.position, player.position) <= interactRange;
        bool bookshelfHasPriority = !isOpen
            && BookshelfArchive.BlocksOtherInteractKeyActions;
        bool deployableHasPriority = DeployableTrap.ReservesInteractKeyFor(player);

        if (promptLabel != null)
        {
            promptLabel.text = !inRange || bookshelfHasPriority || deployableHasPriority
                ? "" : (isOpen ? closePrompt : openPrompt);
        }

        // MIENTRAS HAY DIALOGO, LA TECLA NO ES SUYA.
        //
        // El tutorial avanza con la misma tecla con la que se abre esta tienda
        // (ver `CatDialogue`), asi que al apretarla pasaban las dos cosas en el
        // mismo cuadro: el dialogo avanzaba Y la tienda se abria. Y peor al
        // reves — con la tienda abierta, cada intento de cerrarla avanzaba
        // ademas el tutorial, o lo dejaba esperando un avance que nunca
        // llegaba. El resultado era una tienda que no se podia cerrar y un
        // tutorial que no seguia.
        //
        // Con dialogo en pantalla la tecla avanza el dialogo y nada mas. La
        // tienda espera: no se va a ningun lado.
        // LA TECLA SE COMPARTE CON EL DIALOGO, PERO SOLO PARA ABRIR.
        //
        // El tutorial avanza con esta misma tecla (ver `CatDialogue`), asi que
        // sin ningun resguardo una pulsacion hacia las dos cosas a la vez.
        //
        // Pero el resguardo de antes bloqueaba la tecla ENTERA, y eso dejaba la
        // tienda trabada: abrias, aparecia una linea del gato, y ya no habia
        // forma de cerrarla. Un panel del que no se puede salir es bastante
        // peor que uno que se abre de mas.
        //
        // Asi que la regla es asimetrica a proposito: ABRIR espera a que no
        // haya dialogo, CERRAR funciona siempre. Nunca se puede quedar
        // encerrado.
        bool dialogueHasTheKey = CatDialogue.IsActive || DialogueBox.IsOpen;

        if (!SaveSlotPanel.IsNamingRun && inRange && Input.GetKeyDown(interactKey)
            && !BookshelfArchive.InteractKeyConsumedThisFrame
            && !deployableHasPriority
            && (isOpen || !BookshelfArchive.BlocksOtherInteractKeyActions))
        {
            BookshelfArchive.ConsumeInteractKey();
            if (isOpen) Close();
            else if (!dialogueHasTheKey) Open();
        }
        else if (!inRange && isOpen)
        {
            // Si el jugador se aleja mientras la tienda está abierta, se
            // cierra sola — evita comprar desde lejos o dejarla pegada en
            // pantalla al alejarse.
            Close();
        }
    }

    public void Open()
    {
        if (LevelIntroSequence.BlocksGameplay || FullScreenPanels.TrapOpen) return;
        if (centerEffects != null && centerEffects.IsBookReadingAbsorbed) return;

        isOpen = true;
        if (panel != null) panel.SetActive(true);
        RefreshAll();
    }

    public void Close()
    {
        isOpen = false;
        if (panel != null) panel.SetActive(false);
    }

    public void BuyAutoDagger()
    {
        if (Has(Mine, m => m.AutoDagger)) return;
        if (!TrySpendWithFeedback(autoDaggerCost)) return;

        Mine.AutoDagger = true;
        RefreshAll();
    }

    public void BuyVampireGuard()
    {
        if (Has(Mine, m => m.VampireGuard)) return;
        if (!TrySpendWithFeedback(vampireGuardCost)) return;

        Mine.VampireGuard = true;
        RefreshAll();
    }

    public void BuyThornsBarrier()
    {
        if (Has(Mine, m => m.ThornsBarrier)) return;
        if (!TrySpendWithFeedback(thornsBarrierCost)) return;

        Mine.ThornsBarrier = true;
        RefreshAll();
    }

    public void BuyFreezeBurst()
    {
        if (Has(Mine, m => m.FreezeBurst)) return;
        if (!TrySpendWithFeedback(freezeBurstCost)) return;

        Mine.FreezeBurst = true;
        RefreshAll();
    }

    public void BuyElectricBurst()
    {
        if (Has(Mine, m => m.ElectricBurst)) return;
        if (!TrySpendWithFeedback(electricBurstCost)) return;

        Mine.ElectricBurst = true;
        RefreshAll();
    }

    public void BuySlowField()
    {
        if (Has(Mine, m => m.SlowField)) return;
        if (!TrySpendWithFeedback(slowFieldCost)) return;

        Mine.SlowField = true;
        RefreshAll();
    }

    /// <summary>El Eco Lunar. Sale un poco mas caro que el Eclipse porque no
    /// tiene condicion: el Eclipse necesita enemigos juntos y cerca, el Eco
    /// contesta cualquier golpe que des dentro de su alcance.</summary>
    public void BuyEcho()
    {
        if (Has(Mine, m => m.Echo)) return;
        if (!TrySpendWithFeedback(echoCost)) return;

        Mine.Echo = true;
        EnergyCenterEcho.Ensure(gameObject);
        RefreshAll();
    }

    public void BuyEclipse()
    {
        if (Has(Mine, m => m.Eclipse)) return;
        if (!TrySpendWithFeedback(eclipseCost)) return;

        Mine.Eclipse = true;
        RefreshAll();
    }

    // EL YOYO YA NO SE COMPRA. Se fusiono con Energia Estatica en el Lazo
    // Electrico (ver `StaticPullAbility`), que viene desbloqueado de arranque,
    // asi que su fila, su precio y su compra desaparecieron de esta tienda.

    /// <summary>Lo que el Centro puede comprarse, con su precio del
    /// Inspector — lo usa la donación del pasillo de salida (ver
    /// `EnergyDonation`) para repartir al azar la energía donada.
    ///
    /// Se pregunta acá en vez de tener la donación su propia tabla de precios
    /// a propósito: los costos viven en el Inspector y pueden cambiar, y una
    /// tabla duplicada se desincronizaría en silencio el día que se retoque
    /// uno.</summary>
    public void CollectDonationTargets(List<SpecialAbilityType> types, List<int> costs)
    {
        AddTarget(types, costs, SpecialAbilityType.CentroDagaAutomatica, autoDaggerCost);
        AddTarget(types, costs, SpecialAbilityType.CentroVampiroGuardia, vampireGuardCost);
        AddTarget(types, costs, SpecialAbilityType.CentroBarreraDeEspinas, thornsBarrierCost);
        AddTarget(types, costs, SpecialAbilityType.CentroGolpeCongelante, freezeBurstCost);
        AddTarget(types, costs, SpecialAbilityType.CentroContragolpeElectrico, electricBurstCost);
        AddTarget(types, costs, SpecialAbilityType.CentroCampoDeRalentizacion, slowFieldCost);
        AddTarget(types, costs, SpecialAbilityType.CentroEclipseLunar, eclipseCost);
        AddTarget(types, costs, SpecialAbilityType.CentroEcoLunar, echoCost);
    }

    private static void AddTarget(List<SpecialAbilityType> types, List<int> costs, SpecialAbilityType type, int cost)
    {
        if (AbilityPickup.IsUnlocked(type)) return;

        types.Add(type);
        costs.Add(cost);
    }

    /// <summary>Desbloquea una habilidad del Centro SIN cobrar. La donación ya
    /// descontó la energía por su cuenta (es energía que venía de las mejoras
    /// del jugador, no del bolsillo), así que cobrar de nuevo acá la cobraría
    /// dos veces.</summary>
    public void GrantFree(SpecialAbilityType type)
    {
        AbilityPickup.SetUnlocked(type, true);
        RefreshAll();
    }

    private void RefreshAll()
    {
        RefreshRow(autoDaggerCostText, autoDaggerButton, Has(Mine, m => m.AutoDagger), autoDaggerCost);
        RefreshRow(vampireGuardCostText, vampireGuardButton, Has(Mine, m => m.VampireGuard), vampireGuardCost);
        RefreshRow(thornsBarrierCostText, thornsBarrierButton, Has(Mine, m => m.ThornsBarrier), thornsBarrierCost);
        RefreshRow(freezeBurstCostText, freezeBurstButton, Has(Mine, m => m.FreezeBurst), freezeBurstCost);
        RefreshRow(electricBurstCostText, electricBurstButton, Has(Mine, m => m.ElectricBurst), electricBurstCost);
        RefreshRow(slowFieldCostText, slowFieldButton, Has(Mine, m => m.SlowField), slowFieldCost);
    }

    /// <summary>Compra la Levitación. Ver `Has(Mine, m => m.Levitation)`.
    ///
    /// NO HACE FALTA AVISARLE AL CENTRO. `EnergyCenterEffects` pregunta por la
    /// bandera cada cuadro (`RollsOnTheFloor`), así que el cambio de modo pasa
    /// solo y en el acto, sin eventos ni referencias entre los dos.</summary>
    /// <summary>Compra el camuflaje. Mismo camino que las otras siete: cobra
    /// con el feedback de siempre, marca el desbloqueo, y el componente se
    /// monta solo.</summary>
    public void BuyCamouflage()
    {
        if (Has(Mine, m => m.Camouflage)) return;
        if (!TrySpendWithFeedback(camouflageCost)) return;

        Mine.Camouflage = true;

        // SE MONTA EN EL CENTRO AL COMPRARLO. Esta tienda vive COLGADA del
        // Centro (ver el comentario de la clase), asi que `gameObject` ya es el
        // Centro: no hace falta buscarlo ni adivinar cual es si hubiera varios.
        //
        // ====================== LO QUE SE FUE DE ACA ======================
        //
        // Las flechas de rescate y las mejoras del Centro se instalaban
        // ADENTRO de esta llave, por una llave mal puesta. Y las dos dicen en
        // su propio comentario que se instalan SIEMPRE, que es exactamente lo
        // que no pasaba: hasta que el jugador comprara el camuflaje —una de
        // las nueve defensas, y ni la primera— este Centro no tenia
        // `EnergyCenterUpgrades`.
        //
        // Ese era el defecto reportado: "no funciona comprar habilidades del
        // centro desde la tienda sin pausa: me descuenta las monedas pero" (no
        // se aplica). `Mine` era null, las nueve compras cobran ANTES de
        // escribir la mejora, y la escritura reventaba. Monedas cobradas,
        // mejora sin aplicar.
        //
        // Ahora las instala el Centro al nacer (ver `EnergyCenterEffects`),
        // que es de quien son.
        if (GetComponent<EnergyCenterCamouflage>() == null)
        {
            gameObject.AddComponent<EnergyCenterCamouflage>();
        }

        RefreshAll();
    }

    public void BuyLevitation()
    {
        if (Has(Mine, m => m.Levitation)) return;
        if (!TrySpendWithFeedback(levitationCost)) return;

        Mine.Levitation = true;
        RefreshAll();
    }

    public void BuyDodge()
    {
        if (Has(Mine, m => m.Dodge)) return;
        if (!TrySpendWithFeedback(dodgeCost)) return;

        Mine.Dodge = true;
        RefreshAll();
    }

    private void RefreshRow(Text costText, Button button, bool unlocked, int cost)
    {
        if (costText != null) costText.text = unlocked ? boughtLabel : cost.ToString();
        if (button != null) button.interactable = !unlocked;
    }

    private const int ShopRowIconSize = 40;

    /// <summary>Filas para el panel rediseñado (`EnergyCenterShopUI`) — a
    /// diferencia de las de `Shop.GetAbilityShopRows`, acá SÍ se puede
    /// preservar el ícono de arte original tal cual (los campos
    /// `XIcon.sprite` ya existen y están cableados a mano en el Editor) en
    /// vez de dibujar uno nuevo — solo cae al ícono generado por código si
    /// alguno quedó sin asignar. `maxLevel = 1` porque son desbloqueos de
    /// una sola vez, no niveles (`getPurchases` devuelve 0/1).</summary>
    public List<ShopRowData> GetRows()
    {
        return new List<ShopRowData>
        {
            new ShopRowData { label = "Daga Automática del Centro", icon = ResolveIcon(autoDaggerIcon, QuickShopIconFactory.Blade(ShopRowIconSize, new Color(0.85f, 0.7f, 0.3f))), getCost = () => autoDaggerCost, getPurchases = () => Has(Mine, m => m.AutoDagger) ? 1 : 0, maxLevel = 1, buy = BuyAutoDagger },
            new ShopRowData { label = "Vampiro Guardia", icon = ResolveIcon(vampireGuardIcon, QuickShopIconFactory.Droplet(ShopRowIconSize, new Color(0.6f, 0.1f, 0.2f))), getCost = () => vampireGuardCost, getPurchases = () => Has(Mine, m => m.VampireGuard) ? 1 : 0, maxLevel = 1, buy = BuyVampireGuard },
            new ShopRowData { label = "Barrera de Espinas", icon = ResolveIcon(thornsBarrierIcon, AbilityIconFactory.ThornsBurst(ShopRowIconSize, new Color(0.3f, 0.55f, 0.25f))), getCost = () => thornsBarrierCost, getPurchases = () => Has(Mine, m => m.ThornsBarrier) ? 1 : 0, maxLevel = 1, buy = BuyThornsBarrier },
            new ShopRowData { label = "Golpe Congelante Propio", icon = ResolveIcon(freezeBurstIcon, QuickShopIconFactory.Snowflake(ShopRowIconSize, new Color(0.7f, 0.9f, 0.95f))), getCost = () => freezeBurstCost, getPurchases = () => Has(Mine, m => m.FreezeBurst) ? 1 : 0, maxLevel = 1, buy = BuyFreezeBurst },
            new ShopRowData { label = "Contragolpe Eléctrico", icon = ResolveIcon(electricBurstIcon, QuickShopIconFactory.Bolt(ShopRowIconSize, new Color(0.65f, 0.45f, 0.95f))), getCost = () => electricBurstCost, getPurchases = () => Has(Mine, m => m.ElectricBurst) ? 1 : 0, maxLevel = 1, buy = BuyElectricBurst },
            new ShopRowData { label = "Campo de Ralentización", icon = ResolveIcon(slowFieldIcon, QuickShopIconFactory.Snowflake(ShopRowIconSize, new Color(0.5f, 0.6f, 0.75f))), getCost = () => slowFieldCost, getPurchases = () => Has(Mine, m => m.SlowField) ? 1 : 0, maxLevel = 1, buy = BuySlowField },
            new ShopRowData { label = "Esquiva del Centro", icon = AbilityIconFactory.Comet(ShopRowIconSize, new Color(0.55f, 0.95f, 1f)), getCost = () => dodgeCost, getPurchases = () => Has(Mine, m => m.Dodge) ? 1 : 0, maxLevel = 1, buy = BuyDodge },
            new ShopRowData { label = "Eclipse Lunar (desde el piso 2)", icon = QuickShopIconFactory.Spiral(ShopRowIconSize, new Color(0.72f, 0.74f, 0.86f), 3), getCost = () => eclipseCost, getPurchases = () => Has(Mine, m => m.Eclipse) ? 1 : 0, maxLevel = 1, buy = BuyEclipse },
            new ShopRowData { label = "Eco Lunar (desde el piso 2)", icon = AbilityIconRegistry.Get(SpecialAbilityType.CentroEcoLunar, ShopRowIconSize), getCost = () => echoCost, getPurchases = () => Has(Mine, m => m.Echo) ? 1 : 0, maxLevel = 1, buy = BuyEcho },
            new ShopRowData { label = "Ahora soy tu enemigo", icon = QuickShopIconFactory.Shield(ShopRowIconSize, new Color(0.85f, 0.2f, 0.25f)), getCost = () => camouflageCost, getPurchases = () => Has(Mine, m => m.Camouflage) ? 1 : 0, maxLevel = 1, buy = BuyCamouflage },
            new ShopRowData { label = "Levitación", icon = QuickShopIconFactory.Spiral(ShopRowIconSize, new Color(0.62f, 0.88f, 1f), 3), getCost = () => levitationCost, getPurchases = () => Has(Mine, m => m.Levitation) ? 1 : 0, maxLevel = 1, buy = BuyLevitation },
        };
    }

    private static Sprite ResolveIcon(Image existing, Sprite fallback)
    {
        return existing != null && existing.sprite != null ? existing.sprite : fallback;
    }

    private bool TrySpendWithFeedback(int cost)
    {
        if (Currency.TrySpend(cost)) return true;

        SetStatus(notEnoughMessage);
        if (cameraFollow != null) cameraFollow.Shake(notEnoughShakeMagnitude);
        return false;
    }

    private void SetStatus(string message)
    {
        if (statusText != null) statusText.text = message;
        statusTimer = statusMessageDuration;
    }
}
