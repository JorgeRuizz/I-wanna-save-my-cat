using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PlayerAttack : MonoBehaviour
{
    [SerializeField] private Arrow arrowPrefab;
    [SerializeField] private float maxChargeTime = 1.2f;

    [SerializeField] private float firePointHeight = 0.45f;

    [Header("Municion (flecha normal)")]
    [SerializeField] private int maxAmmo = 20;
    [SerializeField] private SimpleStatBar ammoBar;

    /// <summary>Tope actual de flechas normales (base + PlayerProgress.MaxAmmoBonus
    /// ya aplicado) — público de solo lectura para que `TopHud` pueda armar su
    /// propia barra sin duplicar el cálculo.</summary>
    public int MaxAmmo => maxAmmo;

    [Header("Selector de flecha equipada — cada fila (ícono + número) se prende sola cuando desbloqueás ese tipo. La de Normal arranca oculta también, recién aparece cuando desbloqueás la primera especial (no tiene sentido \"elegir\" si solo hay una opción).")]
    [SerializeField] private GameObject normalArrowRow;
    [SerializeField] private Text normalAmmoText;
    [SerializeField] private GameObject normalSelectedHighlight;

    [SerializeField] private GameObject fireArrowRow;
    [SerializeField] private Text fireAmmoText;
    [SerializeField] private GameObject fireSelectedHighlight;

    [SerializeField] private GameObject poisonArrowRow;
    [SerializeField] private Text poisonAmmoText;
    [SerializeField] private GameObject poisonSelectedHighlight;

    [SerializeField] private GameObject explosiveArrowRow;
    [SerializeField] private Text explosiveAmmoText;
    [SerializeField] private GameObject explosiveSelectedHighlight;

    [SerializeField] private GameObject lightningArrowRow;
    [SerializeField] private Text lightningAmmoText;
    [SerializeField] private GameObject lightningSelectedHighlight;

    [SerializeField] private GameObject iceArrowRow;
    [SerializeField] private Text iceAmmoText;
    [SerializeField] private GameObject iceSelectedHighlight;

    [SerializeField] private GameObject piercingArrowRow;
    [SerializeField] private Text piercingAmmoText;
    [SerializeField] private GameObject piercingSelectedHighlight;

    [SerializeField] private GameObject windArrowRow;
    [SerializeField] private Text windAmmoText;
    [SerializeField] private GameObject windSelectedHighlight;

    [SerializeField] private GameObject vortexArrowRow;
    [SerializeField] private Text vortexAmmoText;
    [SerializeField] private GameObject vortexSelectedHighlight;

    [Header("Velocidad de la flecha segun carga")]
    [SerializeField] private float minArrowSpeed = 4f;
    [SerializeField] private float maxArrowSpeed = 14f;

    [Header("Alcance segun carga (tiros flojos caen cerca)")]
    [SerializeField] private float minRange = 1.5f;
    [SerializeField] private float maxRange = 9f;

    [Header("Bonus de Potencia para flechas (usa los niveles existentes de Daño de Disparo)")]
    [Tooltip("Incremento porcentual por nivel de Potencia, aplicado únicamente a la velocidad base resultante de la carga.")]
    [SerializeField, Min(0f)] private float arrowSpeedBonusPerPowerLevel = 0.04f;
    [Tooltip("Incremento porcentual por nivel de Potencia, aplicado únicamente al alcance base resultante de la carga.")]
    [SerializeField, Min(0f)] private float arrowRangeBonusPerPowerLevel = 0.05f;
    private const int MaxPowerArrowBonusLevels = 10;
    private const float MaxBowArrowSpeedBonus = 0.4f;
    private const float MaxBowArrowRangeBonus = 0.5f;
    private const float CrossbowPowerBonusMultiplier = 1.5f;

    [Header("Daño segun carga (min/max al soltar rapido vs. cargado al maximo)")]
    [SerializeField] private float minDamageAtNoCharge = 1f;
    [SerializeField] private float maxDamageAtNoCharge = 2f;
    [SerializeField] private float minDamageAtFullCharge = 5f;
    [SerializeField] private float maxDamageAtFullCharge = 8f;

    [Header("Feedback visual al apuntar")]
    [SerializeField] private LineRenderer aimArc;
    [SerializeField] private float bowDistance = 0.65f;
    [SerializeField] private float bowCenterHeight = 0.25f;

    /// <summary>A que altura se dibuja el arco, en unidades locales.
    ///
    /// SALE DEL ARTE, NO DE LA ESCENA. El campo de arriba quedo en 0.133,
    /// que con la escala raiz 2 son 0.266 unidades POR ENCIMA del transform
    /// — y el transform cae en el medio del cuadro del sprite, o sea en la
    /// cara. De ahi que el arco se viera a la altura del sombrero.
    ///
    /// `ChestHeightLocal` lo baja al pecho, medido sobre la hoja. El campo
    /// serializado se conserva como ultimo recurso por si este componente
    /// terminara en algo que no sea el jugador.</summary>
    private float BowCenterHeight =>
        playerController != null ? playerController.ChestHeightLocal : bowCenterHeight;
    [SerializeField] private float bowWidth = 0.3f;
    [SerializeField] private float bowCurveAmount = 0.03f;
    [SerializeField] private int bowCurveSegments = 7;
    [SerializeField, Range(0.35f, 1f)] private float bowVisualScale = 0.7f;
    [SerializeField] private Gradient chargeColorGradient;
    [SerializeField] private float aimArcWidth = 0.05f;

    /// <summary>Ver donde se usa, en el `Awake`.</summary>
    private const int AimArcSortingOrder = 13;
    private const float BowPostShotVisibleSeconds = 1f;
    [SerializeField] private Transform powerBarFill;
    [SerializeField] private float powerBarMaxScaleX = 0.5f;

    [Header("Habilidad especial pasiva \"Disparo Triple\" — una vez desbloqueada, cada disparo (de cualquier tipo de flecha equipado) sale como varias flechas en abanico gastando una sola munición")]
    [SerializeField] private float tripleShotSpreadAngleDegrees = 12f;
    [SerializeField] private GameObject tripleShotHudRow;

    [Header("Mejora propia \"Disparo Triple\" en la Tienda de Habilidades (tope 5, un solo botón — sin cooldown propio, cada nivel suma 2 flechas más al abanico)")]
    [SerializeField] private int tripleShotBaseArrowCount = 3;
    [SerializeField] private int tripleShotArrowCountBonusPerLevel = 2;

    [Header("Habilidad especial pasiva \"Crossbow Automático\" — una vez desbloqueada, cambia el disparo de \"mantener para cargar\" a \"clic = disparo instantáneo a máxima potencia\", con una recarga después (reusa la misma barra de poder para mostrar el progreso de recarga)")]
    [SerializeField] private float crossbowReloadTime = 0.6f;
    [SerializeField] private GameObject crossbowHudRow;

    [Header("Mejora propia \"Crossbow Automático\" en la Tienda de Habilidades (tope 5, un solo botón — ya NO depende de \"Carga Flecha\")")]
    [SerializeField] private float crossbowReloadReductionPerStep = 0.15f;
    [Tooltip("Disparos que se pueden guardar en la recámara antes de tener que recargar (se recarga entera de una sola vez): +1 en el nivel 2, +1 más en el nivel 5.")]
    [SerializeField] private int crossbowMagazineBonusAtLevel2 = 1;
    [SerializeField] private int crossbowMagazineBonusAtLevel5 = 1;

    [Header("Habilidad especial pasiva \"Flechas Tridente\" — no cambia nada acá en PlayerAttack, todo el efecto (sprite más grande, más daño, penetración, crítico extra) vive en Arrow.cs; esta fila del HUD es solo un indicador opcional de que está activa")]
    [SerializeField] private GameObject tridentHudRow;

    private Collider2D ownCollider;
    private PlayerController playerController;
    private PlayerMelee playerMelee;

    private bool isCharging;
    private bool isHoldingAimClick;
    private bool nockedArrowHiddenAfterShot;
    private float chargeTimer;

    /// <summary>Lo que valía `chargeTimer` el cuadro pasado. Solo lo usa el
    /// sonido del arco, para saber si la carga está CRECIENDO (ver
    /// `LateUpdate`).</summary>
    private float lastChargeTimer;
    private float bowVisibleUntil;
    private float crossbowReloadTimer;
    private int chamberedShots = -1; // -1 = todavía sin inicializar (se llena solo la primera vez que se usa)

    private int currentAmmo;
    private int fireAmmo;
    private int poisonAmmo;
    private int explosiveAmmo;
    private int lightningAmmo;
    private int iceAmmo;
    private int piercingAmmo;
    private int windAmmo;
    private int vortexAmmo;
    private int lightAmmo;
    private int webAmmo;
    private int mirageAmmo;
    private Gradient arcFillGradient;

    public ArrowType EquippedType { get; private set; } = ArrowType.Normal;

    /// <summary>True mientras se mantiene el click acumulando potencia. Lo
    /// mira el Vampiro para esquivar (ver `GoblinAI.canDodgeArrows`): solo
    /// intenta el quite si lo están apuntando CON una flecha cargándose, no
    /// por el simple hecho de que el jugador mire hacia él.</summary>
    public bool IsCharging => isCharging;

    internal Vector2? ChargeFacing { get; private set; }

    /// <summary>Hacia dónde está apuntando ahora mismo (ya normalizado).</summary>
    public Vector2 AimDirection => GetAimDirection();

    private void Awake()
    {
        ownCollider = GetComponent<Collider2D>();
        playerController = GetComponent<PlayerController>();
        playerMelee = GetComponent<PlayerMelee>();

        maxAmmo += PlayerProgress.MaxAmmoBonus;
        currentAmmo = PlayerAmmo.CurrentAmmo >= 0 ? Mathf.Min(maxAmmo, PlayerAmmo.CurrentAmmo) : maxAmmo;

        fireAmmo = PlayerAmmo.FireAmmo;
        poisonAmmo = PlayerAmmo.PoisonAmmo;
        explosiveAmmo = PlayerAmmo.ExplosiveAmmo;
        lightningAmmo = PlayerAmmo.LightningAmmo;
        iceAmmo = PlayerAmmo.IceAmmo;
        piercingAmmo = PlayerAmmo.PiercingAmmo;
        windAmmo = PlayerAmmo.WindAmmo;
        vortexAmmo = PlayerAmmo.VortexAmmo;
        lightAmmo = PlayerAmmo.LightAmmo;
        webAmmo = PlayerAmmo.WebAmmo;
        mirageAmmo = PlayerAmmo.MirageAmmo;

        // Si nunca desbloqueaste ese tipo (o lo tenías equipado y perdiste el
        // desbloqueo por un "Empezar de Nuevo"), volvé a Normal por las dudas.
        EquippedType = IsUnlocked(PlayerAmmo.EquippedType) ? PlayerAmmo.EquippedType : ArrowType.Normal;

        arcFillGradient = new Gradient();

        if (aimArc != null)
        {
            aimArc.startWidth = aimArcWidth;
            aimArc.endWidth = aimArcWidth;
            aimArc.useWorldSpace = false;

            // EL ARCO DE APUNTAR ES HUD, aunque se dibuje en el mundo: es la
            // unica forma que tiene el jugador de ver hacia donde apunta y
            // cuanto lleva cargado. Nada del mundo tiene derecho a taparlo.
            //
            // En la escena venia en 5, y el jugador esta en 4: o sea que la
            // Sombra (`ShadowCloneAbility`) se ponia en 4+1 = 5 cuando pasaba
            // por delante y EMPATABA con el arco. Un empate de sorting order
            // lo resuelve Unity por su cuenta, asi que el arco salia tapado
            // sin motivo aparente — que fue exactamente el reporte.
            //
            // 13 lo deja por encima de todo cuerpo (jugador 4, proyectiles 6,
            // copa de arbol 7, barras de vida 12) y por debajo de los meteoros
            // (15), que son lo unico que SI deberia pasarle por delante: ahi
            // tapar la pantalla es el punto. Se pone por codigo y no en la
            // escena a proposito — asi el valor viaja con el motivo escrito al
            // lado en vez de ser un numero suelto en el Inspector.
            aimArc.sortingOrder = AimArcSortingOrder;
        }
    }

    private void Start()
    {
        UpdateAmmoUI();
        UpdateSelectedHighlight();
        UpdateArrowRowsVisibility();
        if (powerBarFill != null) powerBarFill.gameObject.SetActive(false);
    }

    /// <summary>Ver el comentario gemelo en `PlayerMelee`: si el componente se
    /// apaga, `Update` no corre y el arco se queda dibujado donde estaba.
    /// </summary>
    private void OnDisable()
    {
        ChargeFacing = null;
        isHoldingAimClick = false;
        if (aimArc != null) aimArc.enabled = false;
        if (bowVisual != null) bowVisual.Hide();
    }

    /// <summary>El tirón del arco suena mientras la carga crece.
    ///
    /// ====================== POR QUE MIRA EL RELOJ Y NO EL BOOLEANO ======================
    ///
    /// `isCharging` dice que hay una carga empezada, no que esté avanzando.
    /// Los portones del principio de `Update` se van sin cancelar nada
    /// —colocar una barricada, por ejemplo—, así que la bandera se queda
    /// prendida con el reloj congelado: el arco se oiría tensándose mientras
    /// el jugador acomoda una trampa. Y al llegar al tope el reloj también se
    /// detiene, que es exactamente cuando el tirón ya terminó de sonar.
    ///
    /// EN `LateUpdate` Y NO EN `Update` porque `Update` tiene media docena de
    /// salidas tempranas: acá se mira el resultado, sin importar por cuál se
    /// haya ido.</summary>
    private void LateUpdate()
    {
        BowDrawSound.Follow(isCharging && chargeTimer > lastChargeTimer,
            maxChargeTime);

        lastChargeTimer = isCharging ? chargeTimer : 0f;
    }

    private void Update()
    {
        ChargeFacing = null;

        // Mientras se está colocando una Barricada o una trampa de Pinchos
        // comprada, el mouse lo usa el Placer correspondiente (posición +
        // click para confirmar) — el arco no debe cargarse ni dispararse por
        // encima de eso.
        // `TrapPlacer` es el tercero de la lista: las trampas desplegables se
        // confirman con el MISMO clic izquierdo que dispara, asi que sin esto
        // colocar un canon largaba una flecha en el acto.
        if (BarricadePlacer.IsPlacing || SpikeTrapPlacer.IsPlacing || TrapPlacer.IsPlacing
            || ElectrifyingTrapPlacer.IsPlacing || InsecticidePlacer.IsPlacing)
        {
            isHoldingAimClick = false;
            HideAimVisuals();
            return;
        }

        // Esc cancela una flecha preparada sin dispararla. Se borra también
        // la flecha dibujada y se exige soltar y volver a presionar el clic
        // para iniciar otra carga.
        if (isCharging && !SaveSlotPanel.IsNamingRun && Input.GetKeyDown(KeyCode.Escape))
        {
            CancelCharge();
            isHoldingAimClick = false;
            nockedArrowHiddenAfterShot = true;
            bowVisibleUntil = 0f;
            HideAimVisuals();
            return;
        }

        // Barato de sobra (4 chequeos de bool) — así la fila aparece sola apenas
        // se desbloquea un tipo, sin que ArrowPickup tenga que avisarle a nadie.
        UpdateArrowRowsVisibility();

        if (tripleShotHudRow != null) tripleShotHudRow.SetActive(PlayerProgress.TripleShotUnlocked);
        if (crossbowHudRow != null) crossbowHudRow.SetActive(PlayerProgress.CrossbowUnlocked);
        if (tridentHudRow != null) tridentHudRow.SetActive(PlayerProgress.TridentUnlocked);

        // MIENTRAS HAYA DIALOGO NO SE DISPARA, y el arco de apuntado se
        // esconde.
        //
        // El motivo no es tecnico sino de escena: la charla del tutorial pasa
        // "mientras caminan explorando", o sea en un momento que se supone
        // seguro, y un arco tensado mientras el gato cuenta el lore se
        // contradice con eso. De paso evita que el jugador gaste flechas contra
        // nada y que el clic con el que venia avanzando texto termine en un
        // flechazo.
        //
        // Lo UNICO que se bloquea es disparar: moverse, no. Esa es toda la
        // diferencia con el cartel modal que habia antes (ver `CatDialogue`).
        //
        // SE MIRAN LOS DOS TIPOS DE DIALOGO. Antes solo se miraba
        // `CatDialogue` —la barra de abajo, que no pausa— y quedaba afuera
        // `DialogueBox`, que es el cuadro con botones de respuesta. O sea que
        // en la pregunta del gato el clic con el que el jugador elegia su
        // respuesta ADEMAS le disparaba una flecha: hacia las dos cosas.
        //
        // Que `DialogueBox` pause el juego no alcanzaba para frenarlo: `Update`
        // igual corre con `timeScale` en 0, y el clic del mouse no sabe nada de
        // pausas.
        // Y CUALQUIER PANTALLA QUE PAUSE EL JUEGO, no solo esas dos.
        //
        // La lista explicita se quedo corta, que es como se quedan cortas
        // siempre: nombraba `CatDialogue` y `DialogueBox`, y mientras tanto el
        // panel de partidas, el cartel de dificultad, el de modo de movimiento,
        // el de donar energia y el de aviso de bug hacen exactamente lo mismo
        // —parar el juego y pedir un clic— sin estar nombrados. En todos esos,
        // el arco de apuntar se quedaba dibujado encima del menu y el clic con
        // el que el jugador apretaba un boton ADEMAS le cargaba el arco.
        //
        // La regla general es la correcta: SI EL MUNDO ESTA DETENIDO, NO SE
        // APUNTA. No existe una pantalla en la que el tiempo este en cero y
        // igual haya que poder disparar, y preguntarlo asi hace que la proxima
        // pantalla que alguien agregue ya venga arreglada.
        // `RooftopArrival.IsFalling` entra en la misma lista: colgado del
        // paracaidas del tutorial se puede dar dagazos, pero no tensar un arco
        // con las dos manos en el arnes.
        if (LevelIntroSequence.BlocksGameplay || PlayerInputLock.IsLocked || CatDialogue.BlocksGameplay || DialogueBox.IsOpen || RooftopArrival.IsFalling || Time.timeScale <= 0f)
        {
            isHoldingAimClick = false;
            if (aimArc != null) aimArc.enabled = false;
            if (bowVisual != null) bowVisual.Hide();

            // Y se cancela la carga que estuviera en curso. Sin esto, un tiro
            // que el jugador ya venia cargando cuando se abrio el cuadro queda
            // esperando: sale solo en cuanto el dialogo se cierra, disparado
            // por un clic que el jugador dio para otra cosa.
            CancelCharge();

            return;
        }

        // TAB CAMBIA DE FLECHA. Va acá, después del portón de arriba, para
        // que no se pueda cambiar con el mundo detenido ni con un diálogo
        // abierto — la misma regla que el resto del combate.
        // `IsNamingRun` aparte: escribir el nombre de una partida no bloquea
        // el input del juego (ver el Escape de mas arriba, que lo pregunta
        // igual), asi que sin esto un Tab tipeado en el cuadro de texto
        // ademas le cambiaria la flecha al jugador.
        if (Input.GetKeyDown(KeyCode.Tab) && !SaveSlotPanel.IsNamingRun)
            CycleEquippedArrow();

        // En modo de reparación, un fragmento pendiente reserva el puntero:
        // cancela una carga en curso y evita que soltar el clic dispare una
        // flecha. Sobre los fragmentos ya reparados vuelve a funcionar normal.
        if (MirrorShardBlockers.BlocksCombatAt(PlayerPointer.ScreenPosition))
        {
            isHoldingAimClick = false;
            CancelCharge();
            if (aimArc != null) aimArc.enabled = false;
            if (bowVisual != null) bowVisual.Hide();
            return;
        }

        Vector2 aim = GetAimDirection();

        // `PointerOverUi` y no `IsPointerOverGameObject` a secas: los pedazos
        // del cristal roto tapan la pantalla entera y, contados como
        // interfaz, dejaban al jugador sin poder disparar (ver `PointerOverUi`).
        // ====================== EL MOUSE O EL DEDO ======================
        //
        // Las cuatro señales del arco —donde apunta, cuando baja, cuando
        // sube, y si eso empezó sobre un botón— salen de `PlayerPointer`, que
        // en la computadora es el mouse de siempre y en el celular es el dedo
        // que tocó el mapa. La mecánica del arco no cambia en nada: sigue
        // cargando mientras está apoyado y disparando al soltar.
        bool clickStartedOnUI = PlayerPointer.PressedThisFrame && PlayerPointer.StartedOnUi;
        if (PlayerPointer.PressedThisFrame)
        {
            isHoldingAimClick = !clickStartedOnUI;
            if (!clickStartedOnUI) nockedArrowHiddenAfterShot = false;
        }
        if (PlayerPointer.ReleasedThisFrame) isHoldingAimClick = false;

        float chargeT = PlayerProgress.CrossbowUnlocked
            ? UpdateCrossbowMode(aim, clickStartedOnUI)
            : UpdateBowChargeMode(aim, clickStartedOnUI);

        if (isCharging) ChargeFacing = aim;
        UpdateAimArc(aim, chargeT);
    }

    /// <summary>Suelta la carga a medio hacer sin disparar nada.</summary>
    private void CancelCharge()
    {
        if (!isCharging) return;

        isCharging = false;
        chargeTimer = 0f;

        if (powerBarFill != null) powerBarFill.gameObject.SetActive(false);
    }

    /// <summary>Mantener para cargar y soltar para disparar. La carga llega a
    /// potencia maxima y se queda ahi mientras el jugador mantenga el clic,
    /// tanto en el arco visual como en el tiro.</summary>
    private float UpdateBowChargeMode(Vector2 aim, bool clickStartedOnUI)
    {
        // Si cambió el tipo equipado mientras se cargaba, no suelta un tiro
        // vacío ni conserva una carga que ahora pertenece a otro tipo.
        if (isCharging && GetAmmo(EquippedType) <= 0) CancelCharge();

        if (PlayerPointer.PressedThisFrame && GetAmmo(EquippedType) > 0 && !clickStartedOnUI)
        {
            isCharging = true;
            chargeTimer = 0f;
        }

        float chargeT = 0f;

        if (isCharging)
        {
            chargeTimer = Mathf.Min(chargeTimer + Time.deltaTime, maxChargeTime);
            chargeT = Mathf.Clamp01(chargeTimer / maxChargeTime);

            UpdatePowerBar(chargeT);

            if (PlayerPointer.ReleasedThisFrame)
            {
                Fire(chargeT, aim);
                isCharging = false;
                chargeT = 0f;
                if (powerBarFill != null) powerBarFill.gameObject.SetActive(false);
            }
        }

        return chargeT;
    }

    /// <summary>Habilidad "Crossbow Automático": un clic dispara al instante
    /// a máxima potencia (chargeT=1, no hay que mantener nada). Con la
    /// mejora propia (ver GetMagazineSize) puede guardar más de un disparo
    /// en la recámara — podés disparar varias veces seguidas de un tirón
    /// mientras te queden, y recién cuando se vacía del todo arranca la
    /// recarga (que la rellena entera de una sola vez, no de a uno). Reusa
    /// la misma barra de poder de siempre para mostrar el progreso de esa
    /// recarga. Devuelve un "chargeT" equivalente (1 = con disparos listos,
    /// sube mientras recarga) para que el arco visual se vea coherente.</summary>
    private float UpdateCrossbowMode(Vector2 aim, bool clickStartedOnUI)
    {
        int magazineSize = GetMagazineSize();
        if (chamberedShots < 0) chamberedShots = magazineSize;

        if (crossbowReloadTimer > 0f) crossbowReloadTimer -= Time.deltaTime;

        float reloadTime = GetEffectiveCrossbowReloadTime();
        float readiness = reloadTime > 0f ? Mathf.Clamp01(1f - crossbowReloadTimer / reloadTime) : 1f;

        if (chamberedShots <= 0 && crossbowReloadTimer <= 0f)
        {
            // Recarga completa: la recámara se rellena entera de una vez,
            // no de a un disparo por vez.
            chamberedShots = magazineSize;
        }

        if (chamberedShots <= 0)
        {
            UpdatePowerBar(readiness);
        }
        else
        {
            if (powerBarFill != null) powerBarFill.gameObject.SetActive(false);

            if (PlayerPointer.PressedThisFrame && GetAmmo(EquippedType) > 0 && !clickStartedOnUI)
            {
                Fire(1f, aim);
                chamberedShots--;

                // Recién arranca la recarga cuando se vacía del todo — con
                // la recámara mejorada, los disparos de en medio son gratis.
                if (chamberedShots <= 0) crossbowReloadTimer = reloadTime;
            }
        }

        return chamberedShots > 0 ? 1f : readiness;
    }

    /// <summary>Cuántos de los 3 niveles "de recarga" (1, 3 y 4) de la
    /// mejora propia ya están comprados.</summary>
    private int GetCrossbowReloadSteps()
    {
        int level = PlayerProgress.CrossbowUpgradePurchases;
        int steps = 0;
        if (level >= 1) steps++;
        if (level >= 3) steps++;
        if (level >= 4) steps++;
        return steps;
    }

    private float GetEffectiveCrossbowReloadTime()
    {
        return crossbowReloadTime / (1f + GetCrossbowReloadSteps() * crossbowReloadReductionPerStep);
    }

    /// <summary>1 disparo de base, +1 en el nivel 2, +1 más en el nivel 5
    /// (3 en total al máximo) — cuántos tiros a máxima potencia se pueden
    /// hacer seguidos antes de que la recámara necesite recargar.</summary>
    private int GetMagazineSize()
    {
        int level = PlayerProgress.CrossbowUpgradePurchases;
        int size = 1;
        if (level >= 2) size += crossbowMagazineBonusAtLevel2;
        if (level >= 5) size += crossbowMagazineBonusAtLevel5;
        return size;
    }

    private Vector2 GetAimDirection()
    {
        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(PlayerPointer.ScreenPosition);
        Vector2 dir = (Vector2)mouseWorld - (Vector2)transform.position;
        return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.down;
    }

    /// <summary>La linea punteada que muestra adonde y hasta donde va el
    /// disparo. Ver `BowAimLine`.</summary>
    private BowAimLine aimLine;

    private BowAimLine AimLine =>
        aimLine != null ? aimLine : (aimLine = BowAimLine.Create(transform, AimArcSortingOrder));

    /// <summary>El arco de madera, la cuerda y la flecha acomodada. Se arma
    /// la primera vez que hace falta.</summary>
    private PlayerBowVisual bowVisual;

    private PlayerBowVisual BowVisual =>
        bowVisual != null ? bowVisual : (bowVisual = PlayerBowVisual.Create(
            transform, AimArcSortingOrder, GetNockedArrowSprite()));

    /// <summary>Usa para la flecha acomodada el mismo sprite que tendrá el
    /// proyectil al salir. Los tipos cambian sus partículas y su tinte, no la
    /// silueta; la mejora Tridente sí sustituye la silueta del proyectil.</summary>
    private Sprite GetNockedArrowSprite()
    {
        if (PlayerProgress.TridentUnlocked)
        {
            return TridentSpriteFactory.BuildProjectileSprite();
        }

        SpriteRenderer projectileRenderer = arrowPrefab != null
            ? arrowPrefab.GetComponent<SpriteRenderer>()
            : null;

        return projectileRenderer != null && projectileRenderer.sprite != null
            ? projectileRenderer.sprite
            : BowSpriteFactory.NockedArrow;
    }

    /// <summary>El sprite del tridente tiene 1 unidad de ancho, mientras que
    /// la flecha normal del prefab mide 0.34375. La silueta del tridente se
    /// conserva, pero la flecha acomodada ocupa el mismo ancho que la normal.</summary>
    private float GetNockedArrowScale()
    {
        if (!PlayerProgress.TridentUnlocked) return 1f;

        SpriteRenderer projectileRenderer = arrowPrefab != null
            ? arrowPrefab.GetComponent<SpriteRenderer>()
            : null;
        Sprite normalSprite = projectileRenderer != null && projectileRenderer.sprite != null
            ? projectileRenderer.sprite
            : BowSpriteFactory.NockedArrow;
        Sprite tridentSprite = TridentSpriteFactory.BuildProjectileSprite();

        if (normalSprite == null || tridentSprite == null || tridentSprite.bounds.size.x <= 0f)
        {
            return 0.35f;
        }

        return normalSprite.bounds.size.x / tridentSprite.bounds.size.x;
    }

    private void UpdateAimArc(Vector2 aim, float chargeT)
    {
        // El navajazo manual usa el mismo espacio alrededor del personaje; el
        // arco se oculta durante ese efecto y vuelve a dibujarse al terminar.
        if (playerMelee != null && playerMelee.IsManualAttackAnimating)
        {
            HideAimVisuals();
            return;
        }

        // El arco solo acompaña una carga activa y queda un segundo después
        // del disparo. Una sola fecha límite evita corrutinas o temporizadores
        // que compitan si el jugador vuelve a disparar antes de ocultarlo.
        if (!isCharging && !isHoldingAimClick && Time.time >= bowVisibleUntil)
        {
            HideAimVisuals();
            return;
        }

        // ====================== LA BARRA DE FUERZA ES AHORA UN ARCO ======================
        //
        // Lo que habia aca era la curva del apuntado rellenandose de color
        // segun la carga: una barra de progreso doblada. Funcionaba y no decia
        // nada — el jugador no esta llenando una barra, esta tensando un arco.
        //
        // Ahora se dibuja el arco de verdad (`PlayerBowVisual`): madera que
        // apunta, cuerda que se estira con la carga y la flecha del tipo que
        // tenga puesto acomodada encima. LOS NUMEROS DE LA CARGA NO CAMBIARON:
        // `chargeT` es el mismo que calculaban `UpdateBowChargeMode` y
        // `UpdateCrossbowMode`, y de el siguen saliendo el daño y el alcance.
        bool hasAmmo = GetAmmo(EquippedType) > 0;
        bool showNockedArrow = hasAmmo && !nockedArrowHiddenAfterShot;
        bool showEmptyAmmoWarning = isHoldingAimClick && !hasAmmo;
        BowVisual.UpdateAim(aim, chargeT, EquippedArrowTint(), bowVisualScale, bowDistance,
            BowCenterHeight, hasAmmo, showNockedArrow, showEmptyAmmoWarning,
            PlayerProgress.CrossbowUnlocked, GetNockedArrowSprite(), GetNockedArrowScale());

        // ====================== Y LA LINEA DE PUNTERIA ======================
        //
        // Pedido: "cuando player esta cargando el disparo, agregar una linea
        // (...) del largo estimado del disparo (...) porque en niveles
        // avanzados es confuso saber donde apunta el mouse en plena pelea".
        //
        // SOLO MIENTRAS SE APUNTA DE VERDAD, y por eso no alcanzaba con
        // colgarla del arco: el arco se queda un segundo a la vista despues de
        // disparar (`BowPostShotVisibleSeconds`), y una linea de alcance
        // apuntando a ningun lado despues del tiro es justo el tipo de adorno
        // que ensucia la pantalla que el pedido quiere despejar.
        //
        // SIN FLECHAS TAMPOCO: ahi no hay disparo que medir, y en su lugar ya
        // sale el aviso de municion vacia.
        //
        // El origen es el centro del arco y no el de la flecha acomodada: la
        // flecha se esconde sola despues de disparar y su caja de limites se
        // queda con el ultimo valor, asi que la linea habria arrancado desde
        // donde estaba el arco hace un rato. El arco, en cambio, se reubica
        // cada cuadro. La diferencia entre los dos puntos es de milesimas y
        // ademas se la come el respiro del arranque (ver `BowAimLine`).
        if ((isCharging || isHoldingAimClick) && hasAmmo)
        {
            AimLine.Show(BowVisual.transform.position, aim, ShotReach(chargeT),
                EquippedArrowTint(), chargeT);
        }
        else
        {
            AimLine.Hide();
        }

        // Y LA CURVA VIEJA SE APAGA EN VEZ DE BORRARSE. El `LineRenderer` esta
        // puesto en la escena sobre el Jugador: quitarlo seria editar la
        // escena para no ganar nada, y dejarlo prendido serian dos armas
        // dibujadas una encima de la otra.
        if (aimArc != null) aimArc.enabled = false;

        return;

#pragma warning disable 0162
        if (aimArc == null) return;

        aimArc.enabled = true;
        aimArc.positionCount = bowCurveSegments;

        Vector2 perpendicular = new Vector2(-aim.y, aim.x);
        Vector2 origin = new Vector2(0f, BowCenterHeight);
        Vector2 center = origin + aim * bowDistance;

        // Mantiene el barrido del relleno en un sentido consistente (abajo->arriba o
        // izquierda->derecha) sin importar hacia qué lado apunte "perpendicular".
        bool flipSweep = Mathf.Abs(perpendicular.y) >= Mathf.Abs(perpendicular.x)
            ? perpendicular.y < 0f
            : perpendicular.x < 0f;
        float sweepSign = flipSweep ? -1f : 1f;

        for (int i = 0; i < bowCurveSegments; i++)
        {
            float t = sweepSign * ((i / (float)(bowCurveSegments - 1)) * 2f - 1f);
            Vector2 point = center + perpendicular * (t * bowWidth * 0.5f) + aim * (bowCurveAmount * (1f - t * t));
            aimArc.SetPosition(i, point);
        }

        UpdateArcFillColor(chargeT);
#pragma warning restore 0162
    }

    /// <summary>Oculta el arco y la curva de apuntado.</summary>
    public void HideAimVisuals()
    {
        if (aimArc != null) aimArc.enabled = false;
        if (bowVisual != null) bowVisual.Hide();

        // La linea se apaga con el arco en todos los casos que lo apagan: el
        // navajazo, el dialogo, la muerte, la pausa. Ver quien llama a esto.
        if (aimLine != null) aimLine.Hide();
    }

    /// <summary>El color de la flecha que el jugador tiene puesta, para teñir
    /// la que se ve acomodada en la cuerda.
    ///
    /// Se le pregunta a `Arrow`, que es donde vive la tabla de colores de cada
    /// tipo: tenerla escrita dos veces seria tener dos flechas de fuego de
    /// distinto naranja.</summary>
    private Color EquippedArrowTint()
    {
        return ArrowTypeColors.Of(EquippedType);
    }

    private void UpdateArcFillColor(float chargeT)
    {
        Color fillColor = chargeColorGradient.Evaluate(chargeT);
        float edge = Mathf.Clamp(chargeT, 0.001f, 0.999f);

        arcFillGradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(fillColor, 0f),
                new GradientColorKey(fillColor, edge),
                new GradientColorKey(Color.white, edge),
                new GradientColorKey(Color.white, 1f)
            },
            arcFillGradient.alphaKeys);

        aimArc.colorGradient = arcFillGradient;
    }

    private void UpdatePowerBar(float chargeT)
    {
        if (powerBarFill == null) return;

        if (!powerBarFill.gameObject.activeSelf)
        {
            powerBarFill.gameObject.SetActive(true);
        }

        Vector3 scale = powerBarFill.localScale;
        scale.x = powerBarMaxScaleX * Mathf.Max(chargeT, 0.08f);
        powerBarFill.localScale = scale;
    }

    private void Fire(float chargeT, Vector2 direction)
    {
        ArrowType type = EquippedType;
        if (GetAmmo(type) <= 0) return;

        ConsumeAmmo(type);

        // LA FLECHA DE LUZ IGNORA LA CARGA: sale siempre a tope, aunque el
        // jugador suelte el clic de inmediato.
        //
        // Y NO SE EXPLICA EN NINGUN LADO, a pedido. La idea es que el jugador lo
        // INTUYA: que en algun momento note que con estas no hace falta esperar
        // a que el arco cargue, y que a partir de ahi las use distinto. Un
        // cartel que lo dijera convertiria un descubrimiento en una
        // instruccion.
        //
        // Tiene sentido ademas por lo que hace la flecha: convertir enemigos es
        // una jugada de oportunidad —hay que acertarle al que esta bien parado,
        // ahora— y obligar a cargar el arco para eso seria pelear contra el
        // unico momento en que sirve.
        if (type == ArrowType.Luz) chargeT = 1f;

        // Actualiza la flecha acomodada con el aim y la carga de ESTE cuadro.
        // El proyectil nace en su centro para que no salte, en especial al
        // apuntar horizontal cuando el desplazamiento de carga no cambia Y.
        PlayerBowVisual visual = BowVisual;
        bowVisibleUntil = Time.time + BowPostShotVisibleSeconds;
        visual.UpdateAim(direction, chargeT, EquippedArrowTint(), bowVisualScale, bowDistance,
            BowCenterHeight, true, true, false, PlayerProgress.CrossbowUnlocked,
            GetNockedArrowSprite(), GetNockedArrowScale());
        Vector3 spawnPosition = visual.NockedArrowCenter;

        // La cuerda vuelve de golpe después de tomar el punto de salida para
        // que el proyectil nazca donde estaba la flecha antes del chasquido.
        visual.Release();
        visual.SetNockedArrowVisible(false);
        nockedArrowHiddenAfterShot = true;

        // La carga decide primero los valores base. Potencia solo multiplica
        // los valores resultantes y no interviene en daño, carga ni cadencia.
        float baseSpeed = Mathf.Lerp(minArrowSpeed, maxArrowSpeed, chargeT);
        GetPowerArrowBonuses(out float speedBonus, out float _);
        float speed = baseSpeed * (1f + speedBonus);

        // El alcance sale de `ShotReach` y no de dos lineas aca: es el mismo
        // numero que dibuja la linea de punteria, y tienen que ser el mismo o
        // la linea miente.
        float range = ShotReach(chargeT);
        float minDmg = Mathf.Lerp(minDamageAtNoCharge, minDamageAtFullCharge, chargeT);
        float maxDmg = Mathf.Lerp(maxDamageAtNoCharge, maxDamageAtFullCharge, chargeT);
        int damage = Mathf.RoundToInt(Random.Range(minDmg, maxDmg));

        if (PlayerProgress.TripleShotUnlocked)
        {
            // Misma munición, mismo daño/velocidad/alcance que un disparo
            // normal — solo se reparte en varias flechas en abanico en vez
            // de 1 (3 de base, más con la mejora propia — ver
            // GetTripleShotArrowCount): la del medio va exactamente hacia
            // donde apuntabas, y el resto se reparte simétrico a los lados,
            // separadas por Tiple Shot Spread Angle Degrees entre sí — por
            // eso el abanico se ve más ancho cuantas más flechas hay.
            // Solo la flecha del medio (offset 0, la que apunta exactamente
            // donde apuntabas) se puede recoger — las de los costados
            // desaparecen solas al llegar a su alcance máximo (Arrow.
            // SetCollectible) en vez de quedar tiradas esperando. Sin esto,
            // un solo disparo (que gasta 1 munición) podía devolver hasta 13
            // flechas caminando sobre todo el abanico, munición infinita
            // disparando despacito.
            int count = GetTripleShotArrowCount();
            int centerIndex = (count - 1) / 2;
            int i = 0;
            foreach (float offset in GetAngleOffsets(count, tripleShotSpreadAngleDegrees))
            {
                SpawnArrow(spawnPosition, RotateDir(direction, offset), speed, damage, range, type, i == centerIndex, charge: chargeT);
                i++;
            }
        }
        else
        {
            SpawnArrow(spawnPosition, direction, speed, damage, range, type, charge: chargeT);
        }

        FireShadowVolley(direction, speed, damage, range, type);
    }

    /// <summary>Hasta donde llega un disparo con esta carga, en unidades de
    /// mundo. Es lo que recorre la flecha antes de apagarse sola (ver
    /// `SpawnArrow` y `Arrow`).
    ///
    /// ====================== VIVE ACA PORQUE LA MIRAN DOS ======================
    ///
    /// La usa `Shoot` para el proyectil y `BowAimLine` para dibujar hasta
    /// donde llega. Escrita dos veces, cualquier retoque al alcance —los knobs
    /// de arriba, la mejora de Potencia— arreglaria una y dejaria a la otra
    /// mintiendo; y de las dos, la que miente es la que el jugador MIRA antes
    /// de decidir el tiro.</summary>
    internal float ShotReach(float chargeT)
    {
        GetPowerArrowBonuses(out float _, out float rangeBonus);

        return Mathf.Lerp(minRange, maxRange, Mathf.Clamp01(chargeT)) * (1f + rangeBonus);
    }

    private void GetPowerArrowBonuses(out float speedBonus, out float rangeBonus)
    {
        int levels = Mathf.Clamp(PlayerProgress.DamagePurchases, 0, MaxPowerArrowBonusLevels);
        float crossbowMultiplier = PlayerProgress.CrossbowUnlocked ? CrossbowPowerBonusMultiplier : 1f;
        float bowSpeedBonus = Mathf.Min(levels * Mathf.Max(0f, arrowSpeedBonusPerPowerLevel), MaxBowArrowSpeedBonus);
        float bowRangeBonus = Mathf.Min(levels * Mathf.Max(0f, arrowRangeBonusPerPowerLevel), MaxBowArrowRangeBonus);
        speedBonus = bowSpeedBonus * crossbowMultiplier;
        rangeBonus = bowRangeBonus * crossbowMultiplier;
    }

    /// <summary>Habilidad "Sombra" (ver `ShadowCloneAbility`): la sombra
    /// dispara exactamente el mismo tiro — mismo tipo de flecha, misma
    /// potencia/alcance, mismo abanico de Disparo Triple si lo tenés — pero
    /// desde donde está ella parada y hacia el lado contrario (si apuntás a
    /// 45°, ella a 225°).
    ///
    /// Dos cosas a propósito: NO gasta munición (ya la gastó el tiro tuyo,
    /// esto es una copia, no un segundo disparo) y NINGUNA de sus flechas se
    /// puede recoger — si se pudieran, cada tiro devolvería más flechas de
    /// las que costó y sería munición infinita, exactamente el mismo problema
    /// que ya tenía el abanico del Disparo Triple (ver SpawnArrow).</summary>
    private void FireShadowVolley(Vector2 direction, float speed, int damage, float range, ArrowType type)
    {
        if (!ShadowClone.Active || ShadowClone.DefensiveMode) return;

        Vector2 shadowDirection = ShadowClone.Mirror(direction);
        Vector3 shadowSpawn = (Vector3)ShadowClone.Position + new Vector3(0f, firePointHeight, 0f);

        if (PlayerProgress.TripleShotUnlocked)
        {
            foreach (float offset in GetAngleOffsets(GetTripleShotArrowCount(), tripleShotSpreadAngleDegrees))
            {
                SpawnArrow(shadowSpawn, RotateDir(shadowDirection, offset), speed, damage, range, type, collectible: false, shadow: true);
            }
        }
        else
        {
            SpawnArrow(shadowSpawn, shadowDirection, speed, damage, range, type, collectible: false, shadow: true);
        }
    }

    /// <summary>Disparo defensivo propio de la Sombra: siempre flecha normal,
    /// carga completa y munición real del jugador. La copia no se recoge.</summary>
    public bool TryFireDefensiveShadowArrow(GoblinAI target)
    {
        if (target == null || !target.isActiveAndEnabled || target.IsConvertedAlly || target.IsBeingTamed
            || arrowPrefab == null) return false;

        Vector2 origin = ShadowClone.Position;
        Vector2 aim = (Vector2)target.transform.position - origin;
        if (aim.sqrMagnitude < 0.0001f) return false;
        aim.Normalize();
        if (!TryConsumeAmmo(ArrowType.Normal)) return false;

        GetPowerArrowBonuses(out float speedBonus, out float rangeBonus);
        float speed = maxArrowSpeed * (1f + speedBonus);
        float range = maxRange * (1f + rangeBonus);
        int damage = Mathf.RoundToInt(Random.Range(minDamageAtFullCharge, maxDamageAtFullCharge));
        Vector3 spawn = (Vector3)origin + new Vector3(0f, firePointHeight, 0f);
        SpawnArrow(spawn, aim, speed, damage, range, ArrowType.Normal, collectible: false, shadow: true);
        return true;
    }

    /// <summary>Mejora propia "Disparo Triple" en la Tienda de Habilidades
    /// — UN solo botón, 5 niveles (`PlayerProgress.TripleShotUpgradePurchases`),
    /// sin cooldown propio que mejorar (se dispara junto con el arco de
    /// siempre), así que cada nivel simplemente suma 2 flechas más al
    /// abanico: 3 de base, 5/7/9/11/13 en los niveles 1 a 5. Sin tocar el
    /// daño (se queda en "Daño Distancia").</summary>
    private int GetTripleShotArrowCount()
    {
        return tripleShotBaseArrowCount + tripleShotArrowCountBonusPerLevel * PlayerProgress.TripleShotUpgradePurchases;
    }

    private void SpawnArrow(Vector3 spawnPosition, Vector2 direction, float speed, int damage, float range,
        ArrowType type, bool collectible = true, bool shadow = false, float charge = 0f)
    {
        Arrow arrow = Instantiate(arrowPrefab, spawnPosition, Quaternion.identity);
        arrow.SetCollectible(collectible);
        if (shadow) arrow.MarkAsShadow();
        // Este método crea únicamente flechas del jugador y la copia aliada
        // (cuando `shadow` es true); las sombras enemigas no pasan por aquí.
        arrow.Launch(direction, speed, damage, ownCollider, range, this, type, allowMirrorBreak: true);

        // La copia de la Sombra y el abanico siguen disparando, pero el
        // señuelo corresponde únicamente a la flecha principal pagada.
        if (type == ArrowType.Espejismo && collectible && !shadow)
            arrow.EnableMirageDecoy(charge);
    }

    private static Vector2 RotateDir(Vector2 dir, float angleDeg)
    {
        float rad = angleDeg * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        return new Vector2(dir.x * cos - dir.y * sin, dir.x * sin + dir.y * cos);
    }

    /// <summary>Reparte "count" flechas en abanico, centrado en 0° (la del
    /// medio va derecho), separadas por Spread Degrees entre sí — mismo
    /// helper que usan el Boomerang/Hacha Voladora para sus abanicos.</summary>
    private static float[] GetAngleOffsets(int count, float spreadDegrees)
    {
        float[] offsets = new float[count];
        float start = -spreadDegrees * (count - 1) / 2f;

        for (int i = 0; i < count; i++)
        {
            offsets[i] = start + spreadDegrees * i;
        }

        return offsets;
    }

    /// <summary>Equipa un tipo desbloqueado con munición. El HUD y TAB usan
    /// este mismo punto para actualizar resaltado, barra compartida y estado
    /// persistido.</summary>
    public void SelectArrowType(int typeIndex)
    {
        ArrowType type = (ArrowType)typeIndex;
        if (!IsUnlocked(type) || AmmoOf(type) <= 0) return;

        EquippedType = type;
        PlayerAmmo.EquippedType = type;
        UpdateSelectedHighlight();
        UpdateSharedAmmoBar();
    }

    /// <summary>Pasa al siguiente tipo de flecha disponible en el mismo
    /// orden canónico que muestran el libro y el inventario.
    ///
    /// Sirve = desbloqueado y con al menos una flecha encima. Las dos
    /// condiciones son el pedido: rotar hacia un tipo vacio seria cambiarle
    /// el arma al jugador por una que no puede disparar, y en medio de una
    /// pelea eso se siente como que la tecla fallo.
    ///
    /// Si no hay ningun otro que sirva, no hace nada y no avisa: apretar Tab
    /// cuando solo tenes flechas normales tiene que ser inofensivo, no un
    /// cartel.
    ///
    /// Sale por `SelectArrowType`, que es el mismo camino que usan los
    /// botones del HUD: así el resaltado, la barra compartida y lo que se
    /// guarda en `PlayerAmmo` se actualizan igual que haciendo clic.</summary>
    private void CycleEquippedArrow()
    {
        ArrowType[] order = PlayerAmmo.GetArrowOrder();
        if (order == null || order.Length < 2) return;

        int actual = System.Array.IndexOf(order, EquippedType);

        for (int paso = 1; paso <= order.Length; paso++)
        {
            ArrowType candidato = order[(actual + paso + order.Length) % order.Length];
            if (candidato == EquippedType) continue;
            if (!IsUnlocked(candidato)) continue;
            if (AmmoOf(candidato) <= 0) continue;

            SelectArrowType((int)candidato);
            return;
        }
    }

    private void UpdateArrowRowsVisibility()
    {
        if (normalArrowRow != null) normalArrowRow.SetActive(IsRowVisible(ArrowType.Normal));
        if (fireArrowRow != null) fireArrowRow.SetActive(IsRowVisible(ArrowType.Fuego));
        if (poisonArrowRow != null) poisonArrowRow.SetActive(IsRowVisible(ArrowType.Veneno));
        if (explosiveArrowRow != null) explosiveArrowRow.SetActive(IsRowVisible(ArrowType.Explosiva));
        if (lightningArrowRow != null) lightningArrowRow.SetActive(IsRowVisible(ArrowType.Rayo));
        if (iceArrowRow != null) iceArrowRow.SetActive(IsRowVisible(ArrowType.Hielo));
        if (piercingArrowRow != null) piercingArrowRow.SetActive(IsRowVisible(ArrowType.Perforante));
        if (windArrowRow != null) windArrowRow.SetActive(IsRowVisible(ArrowType.Viento));
        if (vortexArrowRow != null) vortexArrowRow.SetActive(IsRowVisible(ArrowType.Vortice));

        // El highlight depende de las DOS cosas: que sea el tipo equipado Y que
        // su fila esté visible — si no, el highlight de Normal (equipada por
        // defecto) se veía solo, flotando, aunque su fila siguiera oculta.
        UpdateSelectedHighlight();
    }

    /// <summary>La fila de Normal solo tiene sentido mostrarla si hay algo más
    /// entre qué elegir — con una sola opción no hace falta selector.</summary>
    private static bool IsRowVisible(ArrowType type)
    {
        if (type == ArrowType.Normal)
        {
            return PlayerProgress.FireArrowUnlocked || PlayerProgress.PoisonArrowUnlocked
                || PlayerProgress.ExplosiveArrowUnlocked || PlayerProgress.LightningArrowUnlocked || PlayerProgress.IceArrowUnlocked
                || PlayerProgress.PiercingArrowUnlocked || PlayerProgress.WindArrowUnlocked || PlayerProgress.VortexArrowUnlocked;
        }

        return IsUnlocked(type);
    }

    private static bool IsUnlocked(ArrowType type)
    {
        switch (type)
        {
            case ArrowType.Fuego: return PlayerProgress.FireArrowUnlocked;
            case ArrowType.Veneno: return PlayerProgress.PoisonArrowUnlocked;
            case ArrowType.Explosiva: return PlayerProgress.ExplosiveArrowUnlocked;
            case ArrowType.Rayo: return PlayerProgress.LightningArrowUnlocked;
            case ArrowType.Hielo: return PlayerProgress.IceArrowUnlocked;
            case ArrowType.Perforante: return PlayerProgress.PiercingArrowUnlocked;
            case ArrowType.Viento: return PlayerProgress.WindArrowUnlocked;
            case ArrowType.Vortice: return PlayerProgress.VortexArrowUnlocked;
            case ArrowType.Luz: return PlayerProgress.LightArrowUnlocked;
            case ArrowType.Telarana: return PlayerProgress.WebArrowUnlocked;
            case ArrowType.Espejismo: return PlayerProgress.MirageArrowUnlocked;
            default: return true;
        }
    }

    /// <summary>Si el jugador tiene flechas de este tipo ahora mismo.
    ///
    /// Lo pregunta el drop de los goblins para darle el DOBLE de
    /// probabilidad a lo que ya tenes (ver `GoblinAI.DropSpecialArrow`). Es
    /// publico y estatico porque el goblin no tiene por que conocer el
    /// inventario: pregunta una cosa y se va.</summary>
    /// <summary>Guardado, no buscado cada vez: esto lo preguntan SEIS veces
    /// por goblin muerto (una por tipo de flecha), y un `FindObjectOfType`
    /// recorre la escena entera. En una oleada de veinte goblins eran ciento
    /// veinte barridos.</summary>
    private static PlayerAttack cachedPlayer;

    public static bool PlayerHasArrowsOf(ArrowType type)
    {
        if (cachedPlayer == null) cachedPlayer = FindObjectOfType<PlayerAttack>();

        return cachedPlayer != null && cachedPlayer.GetAmmo(type) > 0;
    }

    private int GetAmmo(ArrowType type)
    {
        switch (type)
        {
            case ArrowType.Fuego: return fireAmmo;
            case ArrowType.Veneno: return poisonAmmo;
            case ArrowType.Explosiva: return explosiveAmmo;
            case ArrowType.Rayo: return lightningAmmo;
            case ArrowType.Hielo: return iceAmmo;
            case ArrowType.Perforante: return piercingAmmo;
            case ArrowType.Viento: return windAmmo;
            case ArrowType.Vortice: return vortexAmmo;
            case ArrowType.Luz: return lightAmmo;
            case ArrowType.Telarana: return webAmmo;
            case ArrowType.Espejismo: return mirageAmmo;
            default: return currentAmmo;
        }
    }

    private void ConsumeAmmo(ArrowType type)
    {
        switch (type)
        {
            case ArrowType.Fuego: fireAmmo = Mathf.Max(0, fireAmmo - 1); break;
            case ArrowType.Veneno: poisonAmmo = Mathf.Max(0, poisonAmmo - 1); break;
            case ArrowType.Explosiva: explosiveAmmo = Mathf.Max(0, explosiveAmmo - 1); break;
            case ArrowType.Rayo: lightningAmmo = Mathf.Max(0, lightningAmmo - 1); break;
            case ArrowType.Hielo: iceAmmo = Mathf.Max(0, iceAmmo - 1); break;
            case ArrowType.Perforante: piercingAmmo = Mathf.Max(0, piercingAmmo - 1); break;
            case ArrowType.Viento: windAmmo = Mathf.Max(0, windAmmo - 1); break;
            case ArrowType.Vortice: vortexAmmo = Mathf.Max(0, vortexAmmo - 1); break;
            case ArrowType.Luz: lightAmmo = Mathf.Max(0, lightAmmo - 1); break;
            case ArrowType.Telarana: webAmmo = Mathf.Max(0, webAmmo - 1); break;
            case ArrowType.Espejismo: mirageAmmo = Mathf.Max(0, mirageAmmo - 1); break;
            default: currentAmmo = Mathf.Max(0, currentAmmo - 1); break;
        }

        UpdateAmmoUI();
    }

    /// <summary>Recuperar una flecha del tipo que sea (del piso, o al pisar una flecha clavada).</summary>
    public void ReturnAmmo(ArrowType type = ArrowType.Normal)
    {
        if (type == ArrowType.Normal) AddAmmo(1);
        else AddSpecialAmmo(type, 1);
    }

    public void AddAmmo(int amount)
    {
        currentAmmo = Mathf.Min(maxAmmo, currentAmmo + amount);
        UpdateAmmoUI();
    }

    /// <summary>Llena la munición normal al máximo actual (recompensa de cofre) sin subir la capacidad.</summary>
    public void RefillNormalAmmo()
    {
        currentAmmo = maxAmmo;
        UpdateAmmoUI();
    }

    /// <summary>Cuántas flechas de un tipo entran en el carcaj.
    ///
    /// ES EL MISMO TOPE PARA TODOS, y antes no lo era: las especiales no tenían
    /// ninguno. Eso hacía que la mejora de capacidad —la única forma de llevar
    /// más flechas— solo sirviera para las normales, justo las que menos
    /// importan. Y dejaba al jugador paseando con doscientas flechas de veneno
    /// guardadas, que no es un recurso: es un número que sube.
    ///
    /// Con un tope común, cada tipo ocupa su propio espacio y la mejora vale
    /// para todos. El carcaj pasa a ser algo que se administra.</summary>
    public int MaxAmmoPerType => maxAmmo;

    /// <summary>Cuántas de ese tipo tiene ahora.</summary>
    /// <summary>Gasta una flecha del tipo pedido si hay. Devuelve false si no
    /// quedaba ninguna.
    ///
    /// EXISTE PARA LOS CHECKPOINTS DEL MINIJUEGO (ver `MiniGameCheckpoints`),
    /// que cobran con flechas de luz del inventario REAL. Se reusa el camino
    /// de siempre —`GetAmmo`, `ConsumeAmmo` y el refresco de la interfaz— en
    /// vez de tocar `PlayerAmmo` desde afuera: el contador estatico es la copia
    /// que se guarda, pero la copia VIVA la tiene este componente, y escribir
    /// directamente en el estatico la dejaria desincronizada hasta el proximo
    /// disparo.</summary>
    public bool TryConsumeAmmo(ArrowType type)
    {
        if (GetAmmo(type) <= 0) return false;

        ConsumeAmmo(type);
        UpdateAmmoUI();

        return true;
    }

    public int AmmoOf(ArrowType type)
    {
        switch (type)
        {
            case ArrowType.Fuego: return fireAmmo;
            case ArrowType.Veneno: return poisonAmmo;
            case ArrowType.Explosiva: return explosiveAmmo;
            case ArrowType.Rayo: return lightningAmmo;
            case ArrowType.Hielo: return iceAmmo;
            case ArrowType.Perforante: return piercingAmmo;
            case ArrowType.Viento: return windAmmo;
            case ArrowType.Vortice: return vortexAmmo;
            case ArrowType.Luz: return lightAmmo;
            case ArrowType.Telarana: return webAmmo;
            case ArrowType.Espejismo: return mirageAmmo;
            default: return currentAmmo;
        }
    }

    /// <summary>Si ya no le entra ni una más de ese tipo.</summary>
    public bool IsFullOf(ArrowType type)
    {
        return AmmoOf(type) >= maxAmmo;
    }

    /// <summary>Munición especial ganada por loot. Topada igual que la normal
    /// (ver `MaxAmmoPerType`).</summary>
    public void AddSpecialAmmo(ArrowType type, int amount)
    {
        switch (type)
        {
            case ArrowType.Fuego: fireAmmo = Mathf.Min(maxAmmo, fireAmmo + amount); break;
            case ArrowType.Veneno: poisonAmmo = Mathf.Min(maxAmmo, poisonAmmo + amount); break;
            case ArrowType.Explosiva: explosiveAmmo = Mathf.Min(maxAmmo, explosiveAmmo + amount); break;
            case ArrowType.Rayo: lightningAmmo = Mathf.Min(maxAmmo, lightningAmmo + amount); break;
            case ArrowType.Hielo: iceAmmo = Mathf.Min(maxAmmo, iceAmmo + amount); break;
            case ArrowType.Perforante: piercingAmmo = Mathf.Min(maxAmmo, piercingAmmo + amount); break;
            case ArrowType.Viento: windAmmo = Mathf.Min(maxAmmo, windAmmo + amount); break;
            case ArrowType.Vortice: vortexAmmo = Mathf.Min(maxAmmo, vortexAmmo + amount); break;
            case ArrowType.Luz: lightAmmo = Mathf.Min(maxAmmo, lightAmmo + amount); break;
            case ArrowType.Telarana: webAmmo = Mathf.Min(maxAmmo, webAmmo + amount); break;
            case ArrowType.Espejismo: mirageAmmo = Mathf.Min(maxAmmo, mirageAmmo + amount); break;
            default: AddAmmo(amount); return;
        }

        UpdateAmmoUI();
    }

    private void UpdateSelectedHighlight()
    {
        if (normalSelectedHighlight != null) normalSelectedHighlight.SetActive(EquippedType == ArrowType.Normal && IsRowVisible(ArrowType.Normal));
        if (fireSelectedHighlight != null) fireSelectedHighlight.SetActive(EquippedType == ArrowType.Fuego && IsRowVisible(ArrowType.Fuego));
        if (poisonSelectedHighlight != null) poisonSelectedHighlight.SetActive(EquippedType == ArrowType.Veneno && IsRowVisible(ArrowType.Veneno));
        if (explosiveSelectedHighlight != null) explosiveSelectedHighlight.SetActive(EquippedType == ArrowType.Explosiva && IsRowVisible(ArrowType.Explosiva));
        if (lightningSelectedHighlight != null) lightningSelectedHighlight.SetActive(EquippedType == ArrowType.Rayo && IsRowVisible(ArrowType.Rayo));
        if (iceSelectedHighlight != null) iceSelectedHighlight.SetActive(EquippedType == ArrowType.Hielo && IsRowVisible(ArrowType.Hielo));
        if (piercingSelectedHighlight != null) piercingSelectedHighlight.SetActive(EquippedType == ArrowType.Perforante && IsRowVisible(ArrowType.Perforante));
        if (windSelectedHighlight != null) windSelectedHighlight.SetActive(EquippedType == ArrowType.Viento && IsRowVisible(ArrowType.Viento));
        if (vortexSelectedHighlight != null) vortexSelectedHighlight.SetActive(EquippedType == ArrowType.Vortice && IsRowVisible(ArrowType.Vortice));
    }

    /// <summary>El daño máximo de una flecha normal cargada al tope, con
    /// las mejoras ya puestas.
    ///
    /// ====================== POR QUÉ SE EXPONE ======================
    ///
    /// Lo pide el Ninja del Sol, cuyas estrellas pegan alrededor de este
    /// número (ver `SunNinjaAbility.RollDamage`). Se devuelve el campo tal
    /// cual, que es la parte importante: `IncreaseDamage` —lo que llama la
    /// tienda al comprar "Daño Distancia"— ya se lo sumó acá adentro. Quien
    /// lea esto y ADEMÁS le sume `PlayerProgress.DamagePurchases` estaría
    /// cobrando dos veces la misma mejora.
    ///
    /// Es el máximo de la flecha NORMAL: no mira críticos, ni el tipo de
    /// flecha equipado, ni el disparo triple, ni la Sombra.</summary>
    public float MaxDamageAtFullCharge => maxDamageAtFullCharge;

    public void IncreaseDamage(float amount)
    {
        minDamageAtNoCharge += amount;
        maxDamageAtNoCharge += amount;
        minDamageAtFullCharge += amount;
        maxDamageAtFullCharge += amount;
    }

    public void IncreaseChargeSpeed(float amount)
    {
        maxChargeTime = Mathf.Max(0.2f, maxChargeTime - amount);
    }

    public void IncreaseMaxAmmo(int amount)
    {
        maxAmmo += amount;
        currentAmmo = maxAmmo;
        UpdateAmmoUI();
    }

    private void UpdateAmmoUI()
    {
        PlayerAmmo.CurrentAmmo = currentAmmo;
        PlayerAmmo.FireAmmo = fireAmmo;
        PlayerAmmo.PoisonAmmo = poisonAmmo;
        PlayerAmmo.ExplosiveAmmo = explosiveAmmo;
        PlayerAmmo.LightningAmmo = lightningAmmo;
        PlayerAmmo.IceAmmo = iceAmmo;
        PlayerAmmo.PiercingAmmo = piercingAmmo;
        PlayerAmmo.WindAmmo = windAmmo;
        PlayerAmmo.VortexAmmo = vortexAmmo;
        PlayerAmmo.LightAmmo = lightAmmo;
        PlayerAmmo.WebAmmo = webAmmo;
        PlayerAmmo.MirageAmmo = mirageAmmo;

        UpdateSharedAmmoBar();

        if (normalAmmoText != null) normalAmmoText.text = currentAmmo.ToString();
        if (fireAmmoText != null) fireAmmoText.text = fireAmmo.ToString();
        if (poisonAmmoText != null) poisonAmmoText.text = poisonAmmo.ToString();
        if (explosiveAmmoText != null) explosiveAmmoText.text = explosiveAmmo.ToString();
        if (lightningAmmoText != null) lightningAmmoText.text = lightningAmmo.ToString();
        if (iceAmmoText != null) iceAmmoText.text = iceAmmo.ToString();
        if (piercingAmmoText != null) piercingAmmoText.text = piercingAmmo.ToString();
        if (windAmmoText != null) windAmmoText.text = windAmmo.ToString();
        if (vortexAmmoText != null) vortexAmmoText.text = vortexAmmo.ToString();
    }

    /// <summary>Una sola barra de munición que muestra el tipo EQUIPADO en vez de
    /// cuatro barras separadas — la normal tiene tope (Max Ammo), las especiales no.</summary>
    private void UpdateSharedAmmoBar()
    {
        if (ammoBar == null) return;

        switch (EquippedType)
        {
            case ArrowType.Fuego: ammoBar.SetUncapped(fireAmmo); break;
            case ArrowType.Veneno: ammoBar.SetUncapped(poisonAmmo); break;
            case ArrowType.Explosiva: ammoBar.SetUncapped(explosiveAmmo); break;
            case ArrowType.Rayo: ammoBar.SetUncapped(lightningAmmo); break;
            case ArrowType.Hielo: ammoBar.SetUncapped(iceAmmo); break;
            case ArrowType.Perforante: ammoBar.SetUncapped(piercingAmmo); break;
            case ArrowType.Viento: ammoBar.SetUncapped(windAmmo); break;
            case ArrowType.Vortice: ammoBar.SetUncapped(vortexAmmo); break;

            // La Luz no tenia su caso y caia al default: equipada, la barra
            // mostraba la municion NORMAL. Mismo arreglo para las dos nuevas.
            case ArrowType.Luz: ammoBar.SetUncapped(lightAmmo); break;
            case ArrowType.Telarana: ammoBar.SetUncapped(webAmmo); break;
            case ArrowType.Espejismo: ammoBar.SetUncapped(mirageAmmo); break;
            default: ammoBar.SetValue(currentAmmo, maxAmmo); break;
        }
    }
}
