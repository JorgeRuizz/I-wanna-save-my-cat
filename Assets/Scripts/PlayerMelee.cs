using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class PlayerMelee : MonoBehaviour
{
    /// <summary>Con que nombre firma sus golpes la daga.
    ///
    /// ERA UN LITERAL SUELTO y ahora es una constante porque hay un segundo
    /// lugar que lo lee: `EnemyHoleFall` pregunta si al goblin que se cae lo
    /// acaba de empujar la daga, para el easter egg del aliado (ver
    /// `TutorialProgress.AllyGoblinRescued`). Dos literales iguales en dos
    /// archivos distintos es un easter egg que se apaga solo el dia que
    /// alguien le cambie el nombre al arma.</summary>
    public const string SourceName = "Daga";

    /// <summary>Si ese daño salió de un ataque que el jugador APUNTO y
    /// disparó él: el dagazo (clic derecho) o una flecha (clic izquierdo).
    ///
    /// ====================== PARA QUE SIRVE ======================
    ///
    /// Lo pregunta la coneja, para saber si el golpe que acaba de recibir fue
    /// culpa del jugador o del ambiente (ver `EasterRabbit.HandleDamaged`).
    /// La diferencia importa: avisarle "cuidado al apuntar" cuando lo que le
    /// pegó fue una bola de fuego de un goblin es echarle la culpa de algo
    /// que no hizo.
    ///
    /// ====================== POR QUE POR NOMBRE ======================
    ///
    /// `Health` ya guarda `LastDamageSourceName`, que existe para los
    /// carteles de muerte y está en TODOS los caminos de daño del juego. La
    /// alternativa era agregarle una bandera más a `TakeDamage`, que tiene
    /// decenas de llamadores.
    ///
    /// Y los nombres alcanzan porque el espacio es chico y no se solapa:
    ///
    ///   - el dagazo manual es exactamente `SourceName` ("Daga"), y los dos
    ///     que se le parecen NO entran: "Daga del Centro" es la daga
    ///     automática y "Daga Arrojadiza" es una habilidad — ninguna de las
    ///     dos la apunta el jugador, así que ninguna de las dos merece el
    ///     aviso. De ahí que se compare IGUAL y no "empieza con";
    ///   - el arco es toda la familia `Arrow.SourceNamePrefix`, y nada que no
    ///     salga del arco empieza con "Flecha".</summary>
    public static bool IsManualPlayerAttack(string sourceName)
    {
        if (string.IsNullOrEmpty(sourceName)) return false;

        return sourceName == SourceName
            || sourceName.StartsWith(Arrow.SourceNamePrefix);
    }

    [Header("Rango y ángulo (cono hacia donde apuntás)")]
    [SerializeField] private float attackRange = 1.7f;
    [SerializeField] private float attackAngle = 55f;

    /// <summary>El alcance y la apertura DE VERDAD, que en modo cuadrícula no
    /// son los del Inspector.
    ///
    /// Ver `GridMovementMode.PlayerMeleeReachOnRails`, que tiene la cuenta
    /// completa: la daga tiene que cubrir las MISMAS ocho casillas desde las que
    /// un enemigo puede pegarle al jugador, y con los valores de la escena (1.1
    /// de alcance, 55° de cono) no llegaba ni en distancia ni en ángulo a la
    /// casilla diagonal.
    ///
    /// Son MÍNIMOS: las mejoras compradas de "Alcance de Daga" siguen sumando
    /// encima (ver `IncreaseRange`), y en modo libre devuelven el valor del
    /// Inspector sin tocar nada.</summary>
    private float EffectiveRange => GridMovementMode.OnRails
        ? Mathf.Max(attackRange, GridMovementMode.PlayerMeleeReachOnRails)
        : attackRange;

    private float EffectiveAngle => GridMovementMode.OnRails
        ? Mathf.Max(attackAngle, GridMovementMode.PlayerMeleeAngleOnRails)
        : attackAngle;

    /// <summary>Alcance efectivo del ataque manual, incluidas mejoras y modo
    /// cuadrícula. Lo usan los objetos que deben reaccionar antes del golpe.</summary>
    public float ManualEffectiveRange => EffectiveRange;

    [Header("Daño")]
    [SerializeField] private int minDamage = 1;
    [SerializeField] private int maxDamage = 4;

    [Header("Cooldown (mejorable en la tienda más adelante)")]
    [SerializeField] private float attackCooldown = 0.5f;

    [Header("Indicador de rango (arco alrededor del jugador)")]
    [SerializeField] private LineRenderer rangeArc;
    [SerializeField] private int rangeArcSegments = 10;
    [SerializeField] private float rangeArcWidth = 0.04f;
    [SerializeField] private Color rangeArcColor = new Color(1f, 1f, 1f, 0.35f);

    [Header("Efecto de navajazo (partículas cuadradas generadas por código)")]
    [SerializeField] private int slashParticleCount = 8;
    [SerializeField] private float slashParticleSize = 0.18f;
    [SerializeField] private float slashSweepDuration = 0.06f;
    [SerializeField] private float slashParticleLifetimeMultiplier = 2f;
    [Tooltip("ROJO, y no por gusto: el blanco de antes se confundía con el brillo del filo y con media docena de efectos más del juego, así que el dagazo no tenía color propio. El rojo es el único que en este juego significa \"esto pegó\" (ver el número de daño y el parpadeo del golpeado).")]
    [SerializeField] private Color slashColor = new Color(0.88f, 0.18f, 0.16f);

    [Header("Las chispas salen DISPARADAS hacia donde va el dagazo")]
    [Tooltip("A qué velocidad salen, en unidades por segundo. Con la vida que tienen (0.1 s), a 6 recorren poco más de media loseta: lo justo para que se lea el tirón sin que parezcan proyectiles.")]
    [SerializeField] private float slashParticleSpeed = 6f;
    [Tooltip("Cuánto se abren alrededor de la dirección del dagazo, en grados. Abierto del todo serían un estallido (eso ya lo tienen las explosiones); cerrado del todo serían una línea recta. Esto es un abanico corto, como el agua que salta de un manotazo.")]
    [SerializeField] private float slashParticleConeDegrees = 38f;

    private float SlashParticleLifetime => slashSweepDuration * slashParticleLifetimeMultiplier;

    [Header("Flash del arco al golpear")]
    [SerializeField] private Color slashFlashColor = Color.white;
    [SerializeField] private float slashFlashWidth = 0.14f;
    [SerializeField] private float slashFlashDuration = 0.1f;

    [Header("Golpe de impacto en el personaje (pop de escala)")]
    [SerializeField] private float punchScale = 1.25f;
    [SerializeField] private float punchDuration = 0.1f;

    [Header("Empujar el Centro de Energía (la daga NO le hace daño — solo sirve para empujarlo y acomodarlo de lugar)")]
    [Tooltip("Fuerza × Duración = cuántas unidades de mundo viaja el Centro por dagazo (acá, 9.1). Sin Levitación rueda como una canica: sale con inercia, conserva impulso y el rozamiento del piso lo frena; con Levitación se mantiene la trayectoria flotante. Si choca con una pared, rebota sin atravesarla. Esa física vive en EnergyCenterEffects; acá se define la distancia del golpe.")]
    [SerializeField] private float energyCenterPushForce = 14f;
    [SerializeField] private float energyCenterPushDuration = 0.65f;
    public float EnergyCenterPushForce => energyCenterPushForce;
    public float EnergyCenterPushDuration => energyCenterPushDuration;

    [Header("Indicador en el HUD de la Daga Automática (solo ícono, sin selección — es pasiva, siempre está activa sola)")]
    [SerializeField] private GameObject autoDaggerHudRow;

    [Header("Daga Automática — rango/ángulo PROPIOS, desligados del ataque manual de arriba")]
    [Tooltip("Prendido, la Daga Automática arranca con EXACTAMENTE la misma cadencia que el ataque manual del jugador (Attack Cooldown de arriba) y de ahí se acelera con los niveles de su mejora. Apagado, usa Auto Attack Cooldown como base.\n\nVenía apagado de hecho y en la escena el manual está en 1s contra 0.5s del automático, o sea que la pasiva tiraba al DOBLE de velocidad que el propio jugador desde el momento de desbloquearla — eso era lo que se sentía como que no tenía cooldown.")]
    [SerializeField] private bool autoCooldownMatchesManual = true;
    [Tooltip("Solo se usa si Auto Cooldown Matches Manual está apagado.")]
    [SerializeField] private float autoAttackCooldown = 0.5f;
    [SerializeField] private float autoAttackRange = 1.7f;
    [SerializeField] private float autoAttackAngle = 55f;

    [Header("Mejora propia \"Daga Automática\" en la Tienda de Habilidades (tope 5, un solo botón)")]
    [Tooltip("Cooldown y rango suben juntos en los niveles 1, 3 y 4 de la mejora.")]
    [SerializeField] private float autoCooldownReductionPerStep = 0.15f;
    [SerializeField] private float autoRangeBonusPerStep = 0.2f;
    [Tooltip("Grados que se suman al ángulo del cono al llegar al nivel 2 de la mejora.")]
    [SerializeField] private float autoAngleBonusAtLevel2 = 65f;
    [Tooltip("Al llegar al nivel 5, el ángulo pasa a ser un giro completo (360°) sin importar el valor base — deja de ser un cono.")]
    [SerializeField] private float autoAngleAtLevel5 = 360f;

    // ====================== UN SOLO RELOJ PARA LAS DOS DAGAS ======================
    //
    // Reporte: "los ataques manual y automatico tienen temporizadores
    // independientes. Esto permite que la daga automatica ataque y que el
    // jugador lance inmediatamente otro dagazo con clic derecho".
    //
    // Eran `cooldownTimer` y `autoCooldownTimer`, cada uno con su cuenta y su
    // propio reinicio, asi que el jugador podia encadenar el doble de dagazos
    // desbloqueando la pasiva. Ahora hay UNO, y los dos caminos lo consultan y
    // lo reinician por los mismos dos metodos (`DaggerReady` y
    // `StartDaggerCooldown`): mientras corra, ninguno de los dos ataca.
    private float cooldownTimer;

    /// <summary>El cooldown que vale AHORA para los dos ataques.
    ///
    /// Con la Daga Automatica desbloqueada es el MENOR de los dos efectivos,
    /// como se pidio: la pasiva acelera la daga y esa aceleracion tambien se
    /// la gana el clic derecho. Sin la pasiva es el manual de siempre, sin
    /// cambios.</summary>
    private float SharedCooldown
    {
        get
        {
            if (!PlayerProgress.AutoDaggerUnlocked) return attackCooldown;

            return Mathf.Min(attackCooldown, GetEffectiveAutoCooldown());
        }
    }

    /// <summary>La unica pregunta de "¿puedo dagear?". Que sea una sola es lo
    /// que evita que manana una ruta nueva se olvide de mirar el reloj.</summary>
    private bool DaggerReady => cooldownTimer <= 0f;

    /// <summary>Y el unico reinicio. Se llama DESPUES de validar: un intento
    /// rechazado —el Centro bloqueado por lectura, un clic sin blanco para la
    /// pasiva— no gasta nada.</summary>
    private void StartDaggerCooldown()
    {
        cooldownTimer = SharedCooldown;
    }
    private float flashTimer;
    private float manualAttackVisualUntil;
    private PlayerAttack playerAttack;

    /// <summary>El dueño del dibujo del mago: es quien sabe reproducir el
    /// dagazo (ver `PlayerController.PlayAttackVisual`).</summary>
    private PlayerController controller;
    private Vector3 baseScale;

    /// <summary>True mientras dura el efecto visible del ataque manual con
    /// daga. PlayerAttack lo usa para ocultar el arco durante el navajazo.</summary>
    public bool IsManualAttackAnimating => Time.time < manualAttackVisualUntil;

    /// <summary>Daño/cooldown actuales de la daga (ya con todas las mejoras
    /// de la Tienda aplicadas) — expuestos para que otras cosas puedan
    /// "copiar" el mismo golpe sin duplicar la fórmula acá (ver Spike.cs,
    /// las trampas de pinchos ahora pegan igual que la daga).</summary>
    public int MinDamage => minDamage;
    public int MaxDamage => maxDamage;
    public float AttackCooldown => attackCooldown;

    private void Awake()
    {
        baseScale = transform.localScale;
        playerAttack = GetComponent<PlayerAttack>();
        controller = GetComponent<PlayerController>();

        if (rangeArc != null)
        {
            rangeArc.positionCount = rangeArcSegments;
            rangeArc.useWorldSpace = true;
            // Indicador de HUD dentro del gameplay: siempre por delante de
            // cuerpos y objetos del piso, pero bajo las capas de menús.
            rangeArc.sortingOrder = 26;
        }
    }

    /// <summary>Un dagazo pedido desde la interfaz, no desde el raton. Lo
    /// usa el boton de escape del arpon de la Arania. Ver donde se consume.</summary>
    private bool swingRequested;

    public void RequestSwing()
    {
        swingRequested = true;
    }

    /// <summary>Pide un dagazo hacia el enemigo más cercano, sin mirar el
    /// cursor.
    ///
    /// ====================== PARA EL BOTON DEL CELULAR ======================
    ///
    /// Pedido: "la daga será un botón siempre persiguiendo al player con ícono
    /// de daga que al presionarlo lanza dagazo apuntando hacia el enemigo más
    /// cercano al player".
    ///
    /// En el celular no hay cursor: el dedo que apunta está ocupado cargando
    /// el arco, y el que aprieta este botón está sobre el botón. Así que la
    /// dirección no puede salir de "donde señala el jugador" — tiene que
    /// salir del mundo.
    ///
    /// Y NO ES PUNTERIA NUEVA. `FindNearestGoblinInRange` es la misma que usa
    /// la Daga Automática (ver `TryAutoAttack`), con el mismo alcance y el
    /// mismo filtro de `EnemyTargeting`: lo único que faltaba era poder pedir
    /// un dagazo a mano con esa puntería en vez de con la del mouse.
    ///
    /// SIN NADIE CERCA IGUAL PEGA, hacia donde el mago está mirando. Un botón
    /// que a veces no hace nada se lee como un botón roto, y el barrido tiene
    /// alcance propio: puede alcanzar algo que `FindNearest` descartó por
    /// estar fuera del radio de autoataque.</summary>
    public void RequestSwingAtNearestEnemy()
    {
        swingRequested = true;
        swingDirectionOverride = Vector2.zero;

        Health target = FindNearestGoblinInRange(Mathf.Max(EffectiveRange, GetAutoRange()));
        if (target == null) return;

        Vector2 toTarget = (Vector2)target.transform.position - (Vector2)transform.position;
        if (toTarget.sqrMagnitude < 0.0001f) return;

        swingDirectionOverride = toTarget.normalized;
    }

    /// <summary>La dirección pedida para el próximo dagazo a mano, o cero si
    /// manda el cursor. Se consume en el mismo cuadro: un botón apretado una
    /// vez no puede dejar la daga apuntada para siempre.</summary>
    private Vector2 swingDirectionOverride;

    public void IncreaseAttackSpeed(float amount)
    {
        attackCooldown = Mathf.Max(0.1f, attackCooldown - amount);
    }

    public void IncreaseDamage(int amount)
    {
        minDamage += amount;
        maxDamage += amount;
    }

    public void IncreaseRange(float amount)
    {
        attackRange += amount;
    }


    /// <summary>Al apagarse el componente, el arco se va con él.
    ///
    /// ESTE ERA EL ARCO QUE QUEDABA ENCIMA DE LOS MENUS, y el guardia de la
    /// pausa no podia agarrarlo: cuando el jugador muere, `PlayerDeathHandler`
    /// APAGA este componente entero. `Update` deja de correr, asi que no hay
    /// ningun cuadro en el que el guardia pueda esconder nada — el arco se
    /// queda dibujado exactamente como estaba en el ultimo cuadro vivo, y ahi
    /// se queda mientras el jugador lee el Game Over.
    ///
    /// `OnDisable` es el unico lugar que cubre TODAS las formas de dejar de
    /// correr: morir, caerse a un hueco, una secuencia de camara, o cualquier
    /// cosa que alguien agregue manana. Por eso va aca y no sumando otro caso
    /// mas a la lista de pantallas.</summary>
    private void OnDisable()
    {
        if (rangeArc != null) rangeArc.enabled = false;
    }

    private void Update()
    {
        // Mientras se está colocando una Barricada o una trampa de Pinchos
        // comprada, la daga (manual o automática) se queda quieta — no tiene
        // sentido que se dispare por encima de la colocación, y menos que le
        // pegue a la vista previa.
        // `TrapPlacer` es el tercero de la lista: las trampas desplegables se
        // confirman con el MISMO clic izquierdo que dispara, asi que sin esto
        // colocar un canon largaba una flecha en el acto.
        if (BarricadePlacer.IsPlacing || SpikeTrapPlacer.IsPlacing || TrapPlacer.IsPlacing
            || ElectrifyingTrapPlacer.IsPlacing || InsecticidePlacer.IsPlacing) return;

        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;
        if (flashTimer > 0f) flashTimer -= Time.deltaTime;

        // Barato (un solo bool) — así la fila del HUD aparece sola apenas se
        // desbloquea, sin que AbilityPickup tenga que avisarle a nadie.
        if (autoDaggerHudRow != null) autoDaggerHudRow.SetActive(PlayerProgress.AutoDaggerUnlocked);

        // SI EL MUNDO ESTA DETENIDO, NO SE PELEA NI SE APUNTA. Ver el
        // comentario largo en `PlayerAttack` para por que la regla es esa y no
        // una lista de dialogos.
        //
        // Y VA ANTES DE DIBUJAR EL ARCO, que era el bug que quedaba. El
        // guardia estaba unas lineas MAS ABAJO, asi que frenaba el ataque pero
        // no el dibujo: durante cada pantalla que pausa el juego —el cartel de
        // dificultad, el panel de partidas, la tienda— el arco de alcance de la
        // daga se seguia dibujando y actualizando encima del menu. Apagarlo
        // ademas de no dibujarlo hace falta porque si no se queda el ultimo
        // trazo congelado en pantalla.
        // ====================== EL ARPON ES LA EXCEPCION ======================
        //
        // El candado de entrada apaga TODO, daga incluida, y para una
        // cinemática o un libro eso está bien. Pero el agarre de la Araña
        // ahora se rompe a dagazos (ver `SpiderHarpoonWeb`): con el candado
        // bloqueando la daga, el jugador quedaría atrapado mirando cómo lo
        // arrastran a la Grieta sin poder hacer absolutamente nada.
        //
        // Es la ÚNICA excepción, y se nombra explícitamente en vez de
        // aflojar el candado: el jugador agarrado sigue sin poder moverse
        // —eso es el agarre— y lo único que recupera es el brazo.
        bool harpooned = SpiderHarpoonWeb.DraggingPlayer;

        if (LevelIntroSequence.BlocksGameplay || (PlayerInputLock.IsLocked && !harpooned)
            || CatDialogue.BlocksGameplay || DialogueBox.IsOpen || Time.timeScale <= 0f)
        {
            if (rangeArc != null) rangeArc.enabled = false;
            return;
        }

        // El modo de reparación desactiva también la daga automática mientras
        // el puntero esté sobre un fragmento pendiente. Apuntar a uno ya
        // reparado permite volver al combate sin cambiar de modo.
        if (MirrorShardBlockers.BlocksCombatAt(PlayerPointer.ScreenPosition))
        {
            if (rangeArc != null) rangeArc.enabled = false;
            return;
        }

        Vector2 aim = GetAimDirection();
        UpdateRangeArc(aim);

        // Ver `PointerOverUi`: los pedazos del cristal roto tapan la pantalla
        // entera y, contados como interfaz, dejaban a la daga sin poder
        // usarse mientras el espejo estuviera roto.
        bool clickedOnUI = PointerOverUi.BlocksAttack(PlayerPointer.PointerId,
            PlayerPointer.ScreenPosition);

        // ====================== EL BOTON DEL ARPON TAMBIEN DISPARA ======================
        //
        // Atrapado por la Arania sale un boton con la daga y los dagazos que
        // faltan (ver `SpiderEscapePrompt`), y tocarlo tiene que dar un
        // dagazo DE VERDAD: el mismo barrido, el mismo cooldown, la misma
        // cuenta para soltarse. Por eso entra por aca y no llama a
        // `RegisterDaggerSwing` por su cuenta — eso seria un segundo camino
        // que el dia de maniana se olvida de algo.
        //
        // Se consume al leerlo, asi que un clic da un dagazo y no mas.
        bool promptSwing = swingRequested;
        swingRequested = false;

        // La dirección que pidió el botón del celular le gana al cursor, y
        // solo para ESTE dagazo (ver `RequestSwingAtNearestEnemy`).
        if (promptSwing && swingDirectionOverride.sqrMagnitude > 0.0001f)
        {
            aim = swingDirectionOverride;
        }
        swingDirectionOverride = Vector2.zero;

        // `clickedOnUI` NO lo frena cuando viene del boton: el boton ES
        // interfaz, y preguntarse si el puntero esta sobre interfaz lo
        // anularia siempre.
        // El mismo reloj para el clic derecho y para los dagazos que piden otros
        // controles (el boton de escape del arpon entra por `promptSwing`): un
        // toque no puede disparar dos ataques ni reiniciar el reloj dos veces.
        if ((promptSwing || (Input.GetMouseButtonDown(1) && !clickedOnUI))
            && DaggerReady)
        {
            // Durante la aproximación al libro, el Centro todavía conserva
            // su collider del mundo. Si ese fuera el único blanco del golpe,
            // no hay acción que ejecutar: no ocultes el arco ni gastes el
            // cooldown por un impacto que el estado de lectura rechaza.
            if (WouldOnlyHitBookLockedCenter(aim)) return;

            StartDaggerCooldown();

            // Cuenta para soltarse del arpon de la Arania. Se registra ACA, en
            // el barrido y no en el impacto, porque lo que suelta la tela es
            // la CANTIDAD de dagazos y no a quien le peguen (ver
            // `SpiderHarpoonWeb.RegisterDaggerSwing`): atrapado no hay nada
            // cerca a lo que pegarle salvo la propia Arania.
            SpiderHarpoonWeb.RegisterDaggerSwing();

            float visualDuration = Mathf.Max(
                Mathf.Max(punchDuration, slashFlashDuration),
                Mathf.Max(slashSweepDuration, SlashParticleLifetime));
            manualAttackVisualUntil = Time.time + visualDuration;
            if (playerAttack != null) playerAttack.HideAimVisuals();

            // ====================== Y EL MAGO SE MUEVE ======================
            //
            // Hasta ahora el dagazo eran solo los efectos (el destello, el
            // barrido, las particulas): el cuerpo del mago seguia con el ciclo
            // de caminar o quieto mientras pegaba. Ver
            // `PlayerController.PlayAttackVisual`.
            //
            // Va SOLO en el dagazo manual y no en la Daga Automatica: esa
            // dispara sola cada pocos segundos, y animar al mago por algo que
            // no hizo el jugador se lee como que el juego lo mueve a el.
            // El control de orientación y el primer frame del dagazo se
            // aplican antes de resolver el golpe, en el mismo frame del clic.
            if (controller != null) controller.PlayAttackVisual(aim);

            PerformAttack(transform.position, aim, EffectiveRange, EffectiveAngle,
                manualAttack: !promptSwing);
            PerformShadowAttack(aim, EffectiveRange, EffectiveAngle);
            PerformTwinAttack(aim, EffectiveRange, !promptSwing);
        }
        else if (PlayerProgress.AutoDaggerUnlocked && DaggerReady)
        {
            TryAutoAttack();
        }
    }

    /// <summary>Cuántos de los 3 niveles "de cooldown/rango" (1, 3 y 4) de
    /// la mejora propia ya están comprados — el mismo conteo alimenta
    /// cooldown y rango, así suben siempre JUNTOS.</summary>
    private int GetAutoCooldownRangeSteps()
    {
        int level = PlayerProgress.AutoDaggerUpgradePurchases;
        int steps = 0;
        if (level >= 1) steps++;
        if (level >= 3) steps++;
        if (level >= 4) steps++;
        return steps;
    }

    /// <summary>Con `autoCooldownMatchesManual` la base es el cooldown del
    /// ataque MANUAL, así que recién desbloqueada la pasiva pega al mismo
    /// ritmo que el jugador y de ahí se acelera con su mejora. Tomar el
    /// cooldown manual (y no una copia) tiene un efecto secundario buscado:
    /// las mejoras de "Velocidad de Daga" ahora también aceleran la
    /// automática, que es lo que uno esperaría de "la misma daga".</summary>
    private float GetEffectiveAutoCooldown()
    {
        float baseCooldown = autoCooldownMatchesManual ? attackCooldown : autoAttackCooldown;
        return baseCooldown / (1f + GetAutoCooldownRangeSteps() * autoCooldownReductionPerStep);
    }

    private float GetAutoRange()
    {
        return autoAttackRange * (1f + GetAutoCooldownRangeSteps() * autoRangeBonusPerStep);
    }

    /// <summary>+65° una sola vez al nivel 2. Al nivel 5, deja de ser un
    /// cono: pasa a 360° (golpea en cualquier dirección alrededor).</summary>
    private float GetAutoAngle()
    {
        int level = PlayerProgress.AutoDaggerUpgradePurchases;
        if (level >= 5) return autoAngleAtLevel5;
        if (level >= 2) return autoAttackAngle + autoAngleBonusAtLevel2;
        return autoAttackAngle;
    }

    /// <summary>Habilidad pasiva "Daga Automática" — una vez desbloqueada, ataca
    /// sola apenas hay un goblin en rango, sin que el jugador tenga que hacer
    /// nada (ni clic derecho, ni cambiar de arma). Apunta directo al goblin
    /// vivo más cercano en vez de hacia el mouse. Cooldown/rango/ángulo son
    /// 100% propios (mejora dedicada en la Tienda), no dependen en nada del
    /// ataque manual de arriba.</summary>
    private void TryAutoAttack()
    {
        float range = GetAutoRange();
        Health target = FindNearestGoblinInRange(range);
        if (target == null) return;

        Vector2 aimAtTarget = (Vector2)target.transform.position - (Vector2)transform.position;
        if (aimAtTarget.sqrMagnitude < 0.0001f) return;

        // Recien aca, con blanco valido y el ataque a punto de salir: un
        // barrido automatico que no encontro a nadie no gasta el cooldown
        // compartido, porque si lo gastara le robaria el dagazo al jugador sin
        // haber hecho nada.
        StartDaggerCooldown();

        PerformAttack(transform.position, aimAtTarget.normalized, range, GetAutoAngle());
        PerformShadowAttack(aimAtTarget.normalized, range, GetAutoAngle());

        // LA DAGA DOBLE VALE TAMBIEN ACA, y es parte del pedido: "esto podra
        // combinarse con la habilidad de daga automatica y convivir dando
        // dagazos dobles automaticos". Sale del mismo lugar que el manual —
        // las dos puntas del dagazo pasan por estas dos lineas— asi que no
        // hay una segunda regla que mantener.
        PerformTwinAttack(aimAtTarget.normalized, range, manual: false);
    }

    // ====================== LA DAGA DOBLE ======================
    //
    // Pedido: "la 'daga doble' donde player y su sombra pegan un dagazo en las
    // 2 direcciones uno tras de otro rapido, asi sin esperarse uno tras de
    // otro literal, osea que cada dagazo golpeara hasta 2 veces a un solo
    // enemigo".
    //
    // ====================== EL SEGUNDO GOLPE DA LA VUELTA ENTERA ======================
    //
    // El pedido dice dos cosas que no entran juntas si las dos son conos: "en
    // las 2 direcciones" y "golpeara hasta 2 veces a un solo enemigo". Dos
    // conos opuestos NO SE TOCAN — lo medi, repartiendo cuatro mil enemigos
    // dentro del alcance:
    //
    //    segundo golpe          tocados   con los dos
    //    cono opuesto (55)       1222        0
    //    cono opuesto (180)      2600        0
    //    vuelta entera (360)     4000       612   <- todos los de adelante
    //
    // Con el cono opuesto, la habilidad cubre la espalda pero NUNCA pega dos
    // veces: lo segundo que pide el pedido no pasaria nunca. Con la vuelta
    // entera pasan las dos cosas — los de adelante se comen el del mago y el
    // de la sombra, y los de atras se comen el de la sombra. De ahi el
    // "hasta": dos adelante, uno alrededor.
    //
    // Y la ficcion aguanta: la sombra gira una vez con la hoja. El primer
    // golpe sigue siendo un navajazo apuntado; el segundo es el molinete que
    // le cubre todo lo demas.
    //
    // ====================== ES UN GOLPE DEL JUGADOR, NO DE LA SOMBRA ======================
    //
    // Se dibuja oscuro —la sombra es quien lo da— pero para todo lo demas es
    // el jugador: pega el dano entero y no el fraccionado de `ShadowClone`,
    // empuja el Centro por el camino del jugador y cuenta como dagazo suyo.
    //
    // No depende de tener la Sombra desbloqueada. Si ADEMAS la tienes, su clon
    // sigue dando su propio golpe como siempre: son dos habilidades distintas
    // que se suman, y ninguna se dobla a si misma.
    private void PerformTwinAttack(Vector2 aim, float range, bool manual)
    {
        if (!PlayerProgress.DoubleDaggerUnlocked || !PlayerProgress.DoubleDaggerEnabled) return;
        if (aim.sqrMagnitude < 0.0001f) return;

        StartCoroutine(TwinAttackRoutine(-aim.normalized, range, TwinSweepAngle, manual));
    }

    /// <summary>La vuelta entera del segundo golpe. Ver arriba: con un cono
    /// opuesto, "hasta dos veces a un solo enemigo" no ocurriria nunca.</summary>
    private const float TwinSweepAngle = 360f;

    /// <summary>Lo que tarda el segundo golpe en salir.
    ///
    /// SIETE CENTESIMAS, y el numero importa en las dos direcciones. En cero
    /// los dos golpes son el mismo cuadro: se ve UN destello y el jugador no
    /// entiende de donde salio el dano doble. Pasadas las dos decimas dejan de
    /// leerse como un movimiento y pasan a ser dos ataques, que es justo lo
    /// que el pedido descarta ("sin esperarse uno tras de otro literal").</summary>
    private const float TwinDaggerDelay = 0.07f;

    private IEnumerator TwinAttackRoutine(Vector2 aim, float range, float angle, bool manual)
    {
        // CON EL RELOJ DEL JUEGO, no el de afuera: en camara lenta el segundo
        // golpe tiene que arrastrarse igual que el primero, o la pareja se
        // desarma justo cuando mas se la mira.
        float left = TwinDaggerDelay;

        while (left > 0f)
        {
            left -= Time.deltaTime;
            yield return null;
        }

        // Pudo morirse, caerse a un hueco o guardarse el arma en el medio.
        if (this == null || !isActiveAndEnabled) yield break;
        if (!PlayerProgress.DoubleDaggerUnlocked || !PlayerProgress.DoubleDaggerEnabled) yield break;

        PerformAttack(transform.position, aim, range, angle, twin: true, manualAttack: manual);
    }

    /// <summary>Habilidad "Sombra" (ver `ShadowCloneAbility`): el mismo
    /// navajazo, con el mismo rango y ángulo, pero saliendo de donde está
    /// parada la sombra y barriendo hacia el lado contrario — o sea que
    /// mientras vos pegás adelante, ella te cubre las espaldas. Sirve igual
    /// para el ataque manual y para la Daga Automática: los dos pasan por
    /// acá.</summary>
    private void PerformShadowAttack(Vector2 aim, float range, float angle)
    {
        if (!ShadowClone.Active || ShadowClone.DefensiveMode) return;

        // El golpe se DIBUJA donde está parada la sombra, pero se MIDE desde
        // el jugador.
        //
        // Es el arreglo de un defecto concreto: la sombra está parada a cierta
        // distancia detrás, así que un enemigo pegado al cuerpo del jugador le
        // quedaba fuera del cono —a veces incluso fuera del radio— y el dagazo
        // de la sombra no lo tocaba. Justo el caso en que más hace falta: un
        // enemigo que ya llegó lo más cerca que puede.
        //
        // Midiendo desde el jugador y apuntando al revés, la sombra siempre le
        // cubre la espalda de verdad, que es lo que la habilidad promete.
        // LLEGA A LO QUE TOCA EL DIBUJO, Y TAMBIEN A LO PEGADO AL JUGADOR.
        //
        // Antes el golpe se dibujaba donde esta la sombra pero se MEDIA desde
        // el jugador. Eso arreglaba un defecto —un enemigo pegado al cuerpo del
        // jugador le quedaba fuera del cono de la sombra— pero creaba otro
        // peor, y es el que se reporto: un enemigo parado DETRAS DE LA SOMBRA
        // veia la animacion del navajazo atravesarlo y no recibia nada, porque
        // medido desde el jugador estaba a (distancia a la sombra + lo suyo) y
        // eso se pasaba del alcance.
        //
        // Un golpe que se ve acertar y no hace dano es de los peores errores
        // que puede tener un juego: el jugador deja de confiar en lo que ve.
        //
        // Ahora vale CUALQUIERA DE LOS DOS: lo que entra en el cono de la
        // sombra, medido desde la sombra, mas lo que entra en el cono medido
        // desde el jugador. La union arregla los dos casos sin elegir cual
        // sacrificar.
        PerformAttack(ShadowClone.Position, ShadowClone.Mirror(aim), range, angle,
            shadow: true, secondOrigin: transform.position);
    }

    /// <summary>Golpe autónomo de la Sombra defensora. Solo puede afectar
    /// enemigos vivos, nunca objetos neutrales ni el Centro.</summary>
    public bool TryDefensiveShadowAttack(GoblinAI target)
    {
        if (target == null || !target.isActiveAndEnabled || target.IsConvertedAlly || target.IsBeingTamed) return false;
        Vector2 origin = ShadowClone.Position;
        Vector2 direction = (Vector2)target.transform.position - origin;
        if (direction.sqrMagnitude < 0.0001f) direction = Vector2.down;
        PerformAttack(origin, direction.normalized, EffectiveRange, 360f, shadow: true, enemyTargetsOnly: true);
        return true;
    }

    private Health FindNearestGoblinInRange(float range)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, range);

        Health nearest = null;
        float nearestDist = float.MaxValue;

        foreach (Collider2D hit in hits)
        {
            Health health = EnemyTargeting.GetHealth(hit);
            if (health == null) continue;

            float dist = Vector2.Distance(transform.position, hit.transform.position);
            if (dist < nearestDist)
            {
                nearestDist = dist;
                nearest = health;
            }
        }

        return nearest;
    }

    private Vector2 GetAimDirection()
    {
        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(PlayerPointer.ScreenPosition);
        Vector2 dir = (Vector2)mouseWorld - (Vector2)transform.position;
        return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.down;
    }

    /// <summary>Núcleo compartido del golpe (efectos + daño) — usado por el
    /// ataque manual, por la Daga Automática y por la copia de la Sombra,
    /// cada uno pasando su propio origen/rango/ángulo (ver Update/
    /// TryAutoAttack/PerformShadowAttack). Un ángulo de 360° hace que el
    /// chequeo de cono nunca descarte a nadie (Vector2.Angle nunca da más de
    /// 180°), así que golpea en cualquier dirección sin necesitar un caso
    /// especial.
    ///
    /// El origen entra por parámetro (y no es siempre `transform.position`)
    /// justo por la Sombra: su navajazo sale de donde está ella parada, no de
    /// donde está el jugador.</summary>
    /// <param name="secondOrigin">Un segundo punto desde el que el mismo
    /// golpe tambien alcanza. Solo lo usa el dagazo de la Sombra, para llegar
    /// a la vez a lo que tiene delante ella y a lo que tiene pegado el
    /// jugador — ver `PerformShadowAttack`.</param>
    private void PerformAttack(Vector2 origin, Vector2 aim, float range, float angle,
        bool shadow = false, Vector2? secondOrigin = null, bool enemyTargetsOnly = false,
        bool manualAttack = false, bool twin = false)
    {
        // `twin` es el segundo golpe de la Daga Doble (ver `PerformTwinAttack`).
        // Cambia DOS cosas y ninguna mas: no repite el destello del arco —ya lo
        // hizo el primero— y se dibuja oscuro, porque lo da la sombra. El dano,
        // el empujon y la autoria siguen siendo del jugador, que es por lo que
        // no entra por `shadow`.
        bool quiet = shadow || twin;
        bool dark = shadow || twin;
        // El golpe sale de `origin`, que es tambien de donde se dibuja. Si
        // viene un `secondOrigin`, el golpe ademas alcanza lo que ESE punto
        // alcanzaria — ver `PerformShadowAttack`, el unico que lo usa.
        Vector2 damageOrigin = origin;

        // El arco indicador y el "pop" de escala son del cuerpo del jugador,
        // así que el golpe de la sombra no los toca: su propio pop ya lo copia
        // sola (ShadowCloneAbility le pasa la escala del jugador cuadro a
        // cuadro), y un flash del arco por cada golpe de la sombra haría
        // parpadear el indicador del jugador al doble de velocidad.
        if (!quiet)
        {
            flashTimer = slashFlashDuration;
            StartCoroutine(PunchRoutine());
        }

        StartCoroutine(SlashEffectRoutine(origin, aim, range, angle, dark));

        // Cualquier cosa con Health cuenta como blanco válido (goblins Y
        // cajas rompibles) — antes acá se exigía además un GoblinAI, así
        // que una caja sin esa IA nunca podía recibir el golpe.
        // El circulo de busqueda cubre los dos origenes cuando hay dos: se
        // centra en el medio y se agranda lo que haga falta. Despues cada
        // candidato se filtra contra los conos de verdad, asi que agrandar aca
        // no ensancha el golpe — solo evita perderse candidatos.
        Vector2 searchCenter = secondOrigin.HasValue
            ? (damageOrigin + secondOrigin.Value) * 0.5f
            : damageOrigin;

        float searchRange = secondOrigin.HasValue
            ? range + Vector2.Distance(damageOrigin, secondOrigin.Value) * 0.5f
            : range;

        Collider2D[] hits = Physics2D.OverlapCircleAll(searchCenter, searchRange);
        foreach (Collider2D hit in hits)
        {
            // EL JUGADOR NUNCA ES BLANCO DE SU PROPIA DAGA, y esto va
            // explicito y no por casualidad.
            //
            // Antes se salvaba solo: el circulo de busqueda salia del propio
            // jugador, asi que su collider entraba en la lista, pero la
            // direccion hacia si mismo daba cero y habia un `continue` para
            // vectores nulos. Ese `continue` era la unica cosa que impedia que
            // el jugador se apunalara a si mismo — un accidente feliz, no una
            // regla.
            //
            // Al reescribir el alcance para la Sombra, "pegado encima" paso a
            // contar como acierto (hace falta: un enemigo encima del jugador
            // tiene que recibir el golpe), y con eso el accidente feliz se
            // termino: cada dagazo se lo cobraba el propio jugador. Ahora la
            // regla esta dicha.
            if (hit.CompareTag("Player")) continue;

            // Algunos colliders visuales viven en hijos y no heredan el tag
            // EnergyCenter. Resolver la identidad por el componente raíz
            // evita tratarlos como objetivos con vida.
            EnergyCenterEffects energyCenter = hit.GetComponent<EnergyCenterEffects>();
            if (energyCenter == null) energyCenter = hit.GetComponentInParent<EnergyCenterEffects>();
            Health health = hit.GetComponent<Health>();
            if (health == null && energyCenter == null) continue;

            if (enemyTargetsOnly)
            {
                GoblinAI enemy = hit.GetComponent<GoblinAI>();
                if (enemy == null) enemy = hit.GetComponentInParent<GoblinAI>();
                if (enemy == null || enemy.IsConvertedAlly || enemy.IsBeingTamed || energyCenter != null) continue;
            }

            // EL PUNTO MAS CERCANO DEL COLLIDER, NO SU CENTRO. Esto era un bug
            // de verdad: `hit.transform.position` es el CENTRO del objeto, asi
            // que una Caja al lado del jugador —con medio cuerpo bien adentro
            // del arco dibujado— no recibia el golpe porque su centro quedaba
            // unos centimetros fuera del alcance. El arco se veia tapando la
            // caja y la caja no se rompia.
            //
            // Con el punto mas cercano, "esta en los alrededores" pasa a
            // significar lo que parece: si alguna parte del objeto esta adentro
            // del arco, el golpe cuenta. Y se calcula por ORIGEN, porque el
            // punto mas cercano al jugador no es el mismo que el mas cercano a
            // la Sombra parada atras suyo.
            Vector2 target = hit.ClosestPoint(damageOrigin);

            bool inPrimary = IsInsideSwing(damageOrigin, aim, range, angle, target);
            bool inSecondary = secondOrigin.HasValue
                && IsInsideSwing(secondOrigin.Value, aim, range, angle, hit.ClosestPoint(secondOrigin.Value));

            if (!inPrimary && !inSecondary) continue;

            Vector2 toTarget = target - damageOrigin;
            if (toTarget.sqrMagnitude < 0.0001f) toTarget = aim;

            if (energyCenter != null)
            {
                // El Centro no recibe daño de ninguna daga: ambas sirven para
                // empujarlo. La Sombra usa su multiplicador de mejora (50% de
                // base, subiendo 10% por nivel hasta igualar al jugador).
                if (energyCenter.IsBookReadingLocked || energyCenter.IsBookReadingAbsorbed) continue;

                // ====================== CON EL LAZO, LA SOMBRA PEGA IGUAL QUE EL MAGO ======================
                //
                // Fuera del lazo la Sombra empuja menos a proposito: usa su
                // multiplicador de mejora, que arranca en el 50% y sube con
                // los niveles hasta igualar al jugador. Eso esta bien para el
                // DANIO, que es lo que ese multiplicador mide.
                //
                // Pero con el Lazo puesto, pegarle al Centro dejo de ser
                // danio: es el lanzamiento del yo-yo, o sea una MANIOBRA. Y
                // una maniobra a medias no es media maniobra — es un tiron
                // corto que se lee como que el golpe no agarro bien. Encima
                // la Sombra entraba por `ApplyKnockback` a secas, que ni
                // siquiera dispara el yo-yo (ver
                // `EnergyCenterEffects.ApplyPlayerDaggerKnockback`): el mismo
                // golpe hacia dos cosas distintas segun quien lo diera.
                //
                // Con el lazo activo, las dos dagas hacen lo mismo.
                // `Active`: con el Lazo suspendido el dagazo no puede lanzar
                // el yo-yo, porque el yo-yo es la cuerda.
                bool lasso = PlayerProgress.StaticPullUnlocked && StaticPullAbility.Active;
                bool asPlayer = !shadow || lasso;

                float pushMultiplier = asPlayer ? 1f : ShadowClone.DamageMultiplier;
                Vector2 centerImpulse = toTarget.normalized * energyCenterPushForce * pushMultiplier;

                Vector2? assistedAimPoint = null;
                const float YoYoAimAssistHalfAngle = 35f;
                if (manualAttack && !shadow && lasso && aim.sqrMagnitude > 0.0001f
                    && Vector2.Angle(aim, toTarget) <= YoYoAimAssistHalfAngle)
                {
                    // Usa el punto real del cursor en mundo para que la
                    // corrección apunte hacia donde el jugador señaló, no a
                    // una aproximación construida desde la posición del Centro.
                    Camera aimCamera = Camera.main;
                    if (aimCamera != null)
                    {
                        Vector2 cursorWorld = aimCamera.ScreenToWorldPoint(PlayerPointer.ScreenPosition);
                        if ((cursorWorld - (Vector2)energyCenter.transform.position).sqrMagnitude > 0.0001f)
                            assistedAimPoint = cursorWorld;
                    }
                }

                if (asPlayer) energyCenter.ApplyPlayerDaggerKnockback(
                    centerImpulse, energyCenterPushDuration, assistedAimPoint);
                else energyCenter.ApplyKnockback(centerImpulse, energyCenterPushDuration);

                continue;
            }

            if (health == null) continue;

            int damage = RollDamage(shadow, out bool isCrit);
            bool hasDaggerImpact = HitSound.HasDaggerImpact(health.gameObject);
            bool damaged = health.TryTakeDamage(damage, damageOrigin, SourceName,
                isCrit: isCrit, playHitSound: !hasDaggerImpact);
            if (damaged && hasDaggerImpact)
            {
                float strength = Mathf.Clamp01(0.45f + health.LastDamageAmount / (float)Mathf.Max(1, health.MaxHealth));
                HitSound.PlayDaggerHit(strength, health.gameObject);
            }
            FreezeOnHitSystem.TryApply(health);
        }

        // ====================== Y EL DAGAZO TAMBIEN ROMPE LO QUE NO TIENE VIDA ======================
        //
        // Las huellas de Orfeo y los cristales de Midas no son enemigos: no
        // tienen `Health`, asi que el barrido de arriba nunca los ve. Pero las
        // dos maldiciones prometen que la daga los rompe, y ese es el unico
        // recurso que el jugador tiene contra ellas.
        //
        // Se les pasa el MISMO arco que acaba de resolverse —origen, direccion,
        // alcance y angulo— asi que lo que se ve tapando una huella la rompe.
        // Calcularles un alcance propio seria la forma segura de que el dibujo
        // y el efecto dejen de coincidir.
        OrpheusTrailCurse.Sweep(damageOrigin, aim, range, angle);
        MidasSealCurse.Sweep(damageOrigin, aim, range, angle);
    }

    /// <summary>El impacto rodante del Centro usa el mismo rango aleatorio y
    /// crítico que una daga normal del jugador.</summary>
    public int RollImpactDamage(out bool isCrit) => RollDamage(false, out isCrit);

    private int RollDamage(bool shadow, out bool isCrit)
    {
        float multiplier = shadow ? ShadowClone.DamageMultiplier : 1f;
        int baseDamage = Mathf.Max(1, Mathf.RoundToInt(Random.Range(minDamage, maxDamage + 1) * multiplier));
        return CritSystem.Roll(baseDamage, out isCrit);
    }

    /// <summary>Un ataque que solo alcanzaría al Centro mientras está entrando
    /// o sigue absorbido en el libro se rechaza sin animación ni cooldown. Los
    /// blancos válidos cercanos siguen permitiendo el golpe. Incluye el arco
    /// de la Sombra cuando está activa para no cancelar un dagazo que sí pueda
    /// afectar a otro objetivo.</summary>
    private bool WouldOnlyHitBookLockedCenter(Vector2 aim)
    {
        bool foundLockedCenter = false;
        bool foundOtherTarget = false;

        AccumulateSwingTargets(transform.position, aim, EffectiveRange, EffectiveAngle,
            ref foundLockedCenter, ref foundOtherTarget);

        if (ShadowClone.Active)
        {
            Vector2 shadowAim = ShadowClone.Mirror(aim);
            Vector2 shadowPosition = ShadowClone.Position;
            AccumulateSwingTargets(shadowPosition, shadowAim, EffectiveRange, EffectiveAngle,
                ref foundLockedCenter, ref foundOtherTarget);
            AccumulateSwingTargets(transform.position, shadowAim, EffectiveRange, EffectiveAngle,
                ref foundLockedCenter, ref foundOtherTarget);
        }

        return foundLockedCenter && !foundOtherTarget;
    }

    private static void AccumulateSwingTargets(
        Vector2 origin, Vector2 aim, float range, float angle,
        ref bool foundLockedCenter, ref bool foundOtherTarget)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, range);
        foreach (Collider2D hit in hits)
        {
            if (hit == null || hit.CompareTag("Player")) continue;

            Vector2 target = hit.ClosestPoint(origin);
            if (!IsInsideSwing(origin, aim, range, angle, target)) continue;

            EnergyCenterEffects energyCenter = hit.GetComponent<EnergyCenterEffects>();
            if (energyCenter == null) energyCenter = hit.GetComponentInParent<EnergyCenterEffects>();
            if (energyCenter != null)
            {
                if (energyCenter.IsBookReadingLocked || energyCenter.IsBookReadingAbsorbed)
                    foundLockedCenter = true;
                else
                    foundOtherTarget = true;
                continue;
            }

            if (hit.GetComponent<Health>() != null) foundOtherTarget = true;
        }
    }

    /// <summary>Si un punto entra en el navajazo: dentro del radio Y dentro
    /// del cono, medidos los dos desde el mismo origen.</summary>
    private static bool IsInsideSwing(Vector2 origin, Vector2 aim, float range, float angle, Vector2 target)
    {
        Vector2 toTarget = target - origin;

        if (toTarget.sqrMagnitude > range * range) return false;

        // Pegado encima cuenta siempre: no hay direccion que medir.
        if (toTarget.sqrMagnitude < 0.0001f) return true;

        return Vector2.Angle(aim, toTarget) <= angle * 0.5f;
    }

    private void UpdateRangeArc(Vector2 aim)
    {
        if (rangeArc == null) return;

        float baseAngle = Mathf.Atan2(aim.y, aim.x);

        // Con los valores EFECTIVOS, no los del Inspector: el arco que se dibuja
        // tiene que ser el que de verdad pega. Dibujarlo con los otros es
        // exactamente el bug que el jugador reporta como "la animación lo tapa y
        // no le hace daño".
        float halfAngle = EffectiveAngle * 0.5f * Mathf.Deg2Rad;
        Vector2 origin = transform.position;

        for (int i = 0; i < rangeArcSegments; i++)
        {
            float t = i / (float)(rangeArcSegments - 1);
            float angle = baseAngle - halfAngle + t * (halfAngle * 2f);
            Vector2 point = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * EffectiveRange;
            rangeArc.SetPosition(i, point);
        }

        bool flashing = flashTimer > 0f;
        rangeArc.startColor = flashing ? slashFlashColor : rangeArcColor;
        rangeArc.endColor = flashing ? slashFlashColor : rangeArcColor;
        rangeArc.startWidth = flashing ? slashFlashWidth : rangeArcWidth;
        rangeArc.endWidth = flashing ? slashFlashWidth : rangeArcWidth;
    }

    private IEnumerator SlashEffectRoutine(Vector2 origin, Vector2 aim, float range, float angle, bool shadow)
    {
        Color particleColor = shadow ? ShadowClone.Darken(slashColor) : slashColor;
        float baseAngle = Mathf.Atan2(aim.y, aim.x);
        float halfAngle = angle * 0.5f * Mathf.Deg2Rad;

        // ====================== Y AHORA SE VE LA DAGA ======================
        //
        // El tajo era solo partículas barriendo un arco: se leía como un
        // destello, no como un arma. Ahora la daga de verdad —el mismo dibujo
        // que ya usan el minijuego del libro y las dagas arrojadizas— barre
        // ese arco, y las partículas pasan a ser el brillo del filo en vez de
        // ser todo lo que hay (ver `MeleeDaggerVisual`).
        MeleeDaggerVisual.Slash(origin, aim, range, angle, slashSweepDuration, shadow);

        // Mantiene el barrido siempre en el mismo sentido absoluto (arriba->abajo
        // o izquierda->derecha) sin importar hacia qué lado apunte "aim".
        Vector2 startDir = new Vector2(Mathf.Cos(baseAngle + halfAngle), Mathf.Sin(baseAngle + halfAngle));
        Vector2 endDir = new Vector2(Mathf.Cos(baseAngle - halfAngle), Mathf.Sin(baseAngle - halfAngle));
        bool flipSweep = Mathf.Abs(startDir.y - endDir.y) >= Mathf.Abs(startDir.x - endDir.x)
            ? startDir.y < endDir.y
            : startDir.x > endDir.x;

        int count = Mathf.Max(1, slashParticleCount);
        int denom = Mathf.Max(1, count - 1);

        // Reparte las partículas por TIEMPO TRANSCURRIDO en vez de un WaitForSeconds
        // por partícula. Un coroutine solo puede reanudar una vez por frame renderizado,
        // así que con muchas partículas y un stepDelay chiquito (menor a un frame), el
        // "for" de antes terminaba tardando 1 frame completo por partícula sin importar
        // qué tan chico fuera el delay pedido — con particle count alto el barrido entero
        // se sentía en cámara lenta aunque "Slash Sweep Duration" siguiera siendo chico.
        // Así, sin importar cuántas partículas pidas, el barrido nunca dura más que
        // "Slash Sweep Duration" (más, como mucho, un frame de margen).
        int spawned = 0;
        float elapsed = 0f;

        while (spawned < count)
        {
            float threshold = spawned * (slashSweepDuration / denom);

            while (spawned < count && elapsed >= threshold)
            {
                float t = spawned / (float)denom;
                if (flipSweep) t = 1f - t;

                float sweepAngle = baseAngle + halfAngle - t * (halfAngle * 2f);
                Vector2 pos = origin + new Vector2(Mathf.Cos(sweepAngle), Mathf.Sin(sweepAngle)) * range;

                SpawnSlashParticle(pos, particleColor, aim);
                spawned++;
                threshold = spawned * (slashSweepDuration / denom);
            }

            if (spawned >= count) yield break;

            yield return null;
            elapsed += Time.deltaTime;
        }
    }

    private IEnumerator PunchRoutine()
    {
        float t = 0f;

        while (t < punchDuration)
        {
            t += Time.deltaTime;
            float frac = t / punchDuration;
            float scale = Mathf.Lerp(1f, punchScale, 1f - Mathf.Abs(frac * 2f - 1f));
            transform.localScale = baseScale * scale;
            yield return null;
        }

        transform.localScale = baseScale;
    }

    /// <summary>Una chispa del dagazo: sale DISPARADA hacia donde apunta el
    /// golpe y se apaga enseguida.
    ///
    /// ====================== POR QUÉ SALEN DISPARADAS ======================
    ///
    /// Antes nacían sobre el arco y se quedaban quietas apagándose. Quietas,
    /// lo único que comunicaban era DÓNDE pasó algo — y lo que hay que
    /// comunicar en un dagazo es qué tan RÁPIDO fue. Una chispa inmóvil que se
    /// desvanece se lee igual de lenta dure 0.1 s o dure medio segundo; una
    /// que cruza media loseta en ese mismo tiempo se lee rápida, porque el ojo
    /// mide velocidad por distancia recorrida, no por duración.
    ///
    /// EL ABANICO sale de la dirección del golpe y no de la posición de cada
    /// chispa sobre el arco. Si cada una saliera radialmente desde el mago,
    /// las de las puntas del arco se irían para los costados y el conjunto se
    /// leería como una explosión centrada en él. Todas hacia donde va el
    /// dagazo, en cambio, se leen como una sola cosa que pasó de largo.
    ///
    /// ====================== Y LAS DIBUJA `ArrowFx` ======================
    ///
    /// Acá vivían un `SpawnSlashParticle`, un `FadeAndDestroy` y un
    /// `GetSquareSprite` propios — los mismos tres que `ArrowFx` ya tenía
    /// (su encabezado todavía dice "mismo truco que el navajazo de
    /// PlayerMelee", porque este fue primero).
    ///
    /// No es solo quitar una copia: la de acá se apagaba con una corrutina de
    /// ESTE componente, y `PlayerDeathHandler` lo DESACTIVA al morir el
    /// jugador (ver `HandleDied`). Un dagazo dado en el mismo instante en que
    /// te matan dejaba sus chispas congeladas en pantalla para siempre, con la
    /// corrutina muerta a mitad del desvanecido. La partícula de `ArrowFx` se
    /// anima sola, así que no depende de que su dueño siga vivo.</summary>
    private void SpawnSlashParticle(Vector2 position, Color color, Vector2 aim)
    {
        float baseAngle = Mathf.Atan2(aim.y, aim.x);
        float half = slashParticleConeDegrees * 0.5f * Mathf.Deg2Rad;
        float angle = baseAngle + Random.Range(-half, half);

        Vector2 drift = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))
            * slashParticleSpeed * Random.Range(0.7f, 1.15f);

        ArrowFx.Trail(position, color, slashParticleSize, SlashParticleLifetime,
            drift, 10);
    }
}
