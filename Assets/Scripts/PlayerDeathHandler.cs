using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class PlayerDeathHandler : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private RoundManager roundManager;
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private Shop shop;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerAttack playerAttack;
    [SerializeField] private PlayerMelee playerMelee;
    [SerializeField] private BoomerangAbility boomerangAbility;
    [SerializeField] private MeteorRainAbility meteorRainAbility;
    [SerializeField] private DirectedMeteorsAbility directedMeteorsAbility;
    [SerializeField] private FlyingAxesAbility flyingAxesAbility;
    [SerializeField] private ThrowingDaggersAbility throwingDaggersAbility;
    [SerializeField] private IceBlizzardAbility iceBlizzardAbility;
    [SerializeField] private DashAbility dashAbility;
    [SerializeField] private BoneThrowAbility boneThrowAbility;
    [SerializeField] private BoneBurstAbility boneBurstAbility;
    [SerializeField] private LightningStormAbility lightningStormAbility;
    [SerializeField] private OrbitalOrbsAbility orbitalOrbsAbility;
    [SerializeField] private VampireCompanionAbility vampireCompanionAbility;
    [SerializeField] private ShadowCloneAbility shadowCloneAbility;
    [SerializeField] private BarricadePlacer barricadePlacer;
    [SerializeField] private SpikeTrapPlacer spikeTrapPlacer;
    [Header("Habilidades del Centro de Energía (viven en OTRO GameObject, no en el del jugador — se autocompletan por FindObjectOfType, no hace falta arrastrarlas)")]
    [SerializeField] private EnergyCenterAutoDagger energyCenterAutoDagger;
    [SerializeField] private EnergyCenterVampireGuard energyCenterVampireGuard;
    [SerializeField] private EnergyCenterThornsBarrier energyCenterThornsBarrier;
    [SerializeField] private EnergyCenterFreezeBurst energyCenterFreezeBurst;
    [SerializeField] private EnergyCenterElectricBurst energyCenterElectricBurst;
    [SerializeField] private EnergyCenterSlowField energyCenterSlowField;
    [SerializeField] private EnergyCenterEarthSpikes energyCenterEarthSpikes;
    [SerializeField] private EnergyCenterDodge energyCenterDodge;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator animator;
    [SerializeField] private Collider2D bodyCollider;
    [SerializeField] private Rigidbody2D rb;

    [Header("Efecto de muerte (placeholder hasta tener animación propia)")]
    [SerializeField] private float deathEffectDuration = 0.8f;
    [Tooltip("Cuánto dura cada cuadro de la hoja de muerte. Con las 8 del pack, 0.1 da 0.8 s — lo mismo que duraba el giro por código al que reemplaza, así que el resto de la secuencia (el Gato levantando el cuerpo) entra exactamente cuando entraba antes.")]
    [SerializeField, Min(0.01f)] private float deathFrameDuration = 0.1f;
    [SerializeField] private float deathRotationDegrees = 90f;
    [SerializeField] private float deathFadeAlpha = 0.4f;

    [Header("Muerte por cerca eléctrica de una Grieta (ver RiftShock) — sale volando y recién después aparece el Game Over")]
    [Tooltip("A qué velocidad sale despedido el cuerpo, en unidades por segundo.")]
    [SerializeField] private float shockLaunchSpeed = 15f;
    [Tooltip("Tope de cuánto dura el vuelo. Casi siempre termina antes, cuando el cuerpo ya se frenó (ver Shock Stop Speed) — esto es el corte duro por si rebota contra algo y no termina de pararse nunca.")]
    [SerializeField] private float shockFlightDuration = 1.1f;
    [Tooltip("Por debajo de esta velocidad el cuerpo se da por caído. Sin esto, el vuelo siempre duraría lo mismo y un cuerpo que chocó contra una pared a los dos pasos seguiría \"volando\" quieto hasta que se cumpliera el tiempo.")]
    [SerializeField] private float shockStopSpeed = 1.2f;
    [Tooltip("Cuánto frena por segundo, como fracción. 2.6 lo deja caer en algo menos de un segundo.")]
    [SerializeField] private float shockDrag = 2.6f;
    [Tooltip("Cuánto se bambolea de costado mientras vuela. Es lo que lo hace ver despedido CAÓTICAMENTE en vez de deslizándose en línea recta.")]
    [SerializeField] private float shockWobble = 3.5f;
    [Tooltip("Grados por segundo del giro del cuerpo mientras vuela (se sortea el sentido). Frena a la MITAD de rápido que el avance, a propósito: con los dos frenando igual el cuerpo alcanzaba a dar poco más de una vuelta en todo el vuelo y no llegaba a leerse como que va dando tumbos. Con estos números da unas dos vueltas y media.")]
    [SerializeField] private Vector2 shockSpinRange = new Vector2(1100f, 1900f);
    [Tooltip("Cuánto se queda el cadáver tirado en el piso antes de que salte el Game Over. Es el motivo entero de que esta muerte tenga rama propia: con la pantalla saliendo al instante, toda la animación quedaba tapada.")]
    [SerializeField] private float shockCorpsePause = 1f;

    [Tooltip("Castigo por perder contra el jefe de una Grieta (ver LastStandPunishment) — si al morir hay un jefe TODAVÍA VIVO dentro de este radio, se asume que fue ese el que lo mató y esa Grieta vuelve a aparecer sana al reintentar.")]
    [SerializeField] private float lastStandPunishmentRadius = 10f;

    // Una muerte y la confirmación de reintento pueden estar separadas por varias escenas
    // de cámara. La referencia también deja de bloquear al descargar al jugador.
    private static PlayerDeathHandler waitingForRetry;
    internal static bool AwaitingRetry => waitingForRetry != null;

    private Health health;
    private Quaternion originalRotation;
    private Color originalSpriteColor;
    private int diedRound;
    private bool showMirrorFractureRestartAdvice;

    /// <summary>Si ESTA muerte es la que le toca al Gato (ver
    /// `MirrorShatterEffect.RegisterDeathAskingCat`). Va aparte del consejo
    /// de reiniciar porque son dos avisos con dos ritmos distintos.</summary>
    private bool catOffersHelp;

    private void Awake()
    {
        OverlaySpeechBubble.ResumeAfterGameOver();
        AbilityUnlockBanner.ResumeAfterGameOver();
        EggRouletteReward.ForgetPending();

        // ====================== Y LA RECOGIDA, QUE FALTABA ======================
        //
        // Las dos lineas de arriba sueltan supresiones GLOBALES que pudieron
        // quedar tomadas por la vida anterior. La de la recogida de loot es
        // exactamente la misma clase de cosa y estaba afuera de la lista —
        // ese era el bug.
        //
        // COMO SE COLGABA. Al morir se toma `PickupBase.SuspendCollection`, y
        // se suelta en `HandleRetryConfirmed`, o sea SOLO si el jugador
        // confirma reintentar. El contador es estatico y la bandera que lo
        // cuida (`lootPausedByDeath`) es de instancia: si el jugador se
        // destruye y se vuelve a crear mientras esta suspendido —recargar la
        // escena, cambiar de piso— la instancia nueva arranca creyendo que no
        // debe nada y el contador se queda en uno.
        //
        // Y queda en uno PARA SIEMPRE. El sintoma es el reportado: de repente
        // no se recoge nada, ni del piso ni de un cofre, y el loot se queda
        // ahi aunque se le pase por encima.
        PickupBase.ResumeAllCollection();
        health = GetComponent<Health>();
        health.OnDied.AddListener(HandleDied);
        if (roundManager == null) roundManager = FindObjectOfType<RoundManager>();

        // LA POSE DE PIE, GUARDADA AL NACER. Es a lo que vuelve el cuerpo al
        // reaparecer, y tiene que tomarse ACA —cuando el jugador está derecho y
        // nadie lo tocó todavía— y no en el momento de morir.
        //
        // EL BUG QUE ARREGLA, que era de los peores de encontrar porque salía
        // una vez cada tantas. Esto se guardaba al ARRANCAR cada rutina de
        // muerte, y morir en un hueco NO EJECUTA NINGUNA de las dos (ver
        // `HandleDied`: esa causa va directo a la pantalla de reintento). O sea
        // que un jugador cuya primera muerte era por un hueco llegaba al
        // reintento con este campo sin asignar nunca — y un `Quaternion` sin
        // asignar en C# es (0,0,0,0), que NO es "sin rotación": es una rotación
        // inválida. Devolverle eso al cuerpo lo dejaba en cualquier postura,
        // tirado de costado por ejemplo. La Sombra se veía bien porque es otro
        // objeto y no se restaura desde acá, que es justo la pista que delató
        // de dónde venía.
        //
        // Y si antes ya se había muerto por otra causa, el campo tenía un valor
        // razonable y todo se veía normal. Por eso era intermitente: dependía
        // de cómo hubieras muerto ANTES.
        //
        // La segunda mitad del problema era igual de real: tomarlo al morir
        // significaba tomarlo mientras la caída todavía hacía girar el cuerpo
        // (ver `HoleFallHazard.UpdateFalling`), así que lo que se guardaba como
        // "su pose normal" era un fotograma al azar de ese giro.
        originalRotation = transform.rotation;

        if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
        if (rb == null) rb = GetComponent<Rigidbody2D>();

        // Estas se autocompletan solas (viven en el mismo GameObject del
        // Player) para no depender de que las hayan arrastrado a mano en el
        // Inspector — así ninguna habilidad pasiva/activa nueva que se
        // agregue después queda "atacando" durante la animación de muerte
        // por olvido.
        if (playerMelee == null) playerMelee = GetComponent<PlayerMelee>();
        if (boomerangAbility == null) boomerangAbility = GetComponent<BoomerangAbility>();
        if (meteorRainAbility == null) meteorRainAbility = GetComponent<MeteorRainAbility>();
        if (directedMeteorsAbility == null) directedMeteorsAbility = GetComponent<DirectedMeteorsAbility>();
        if (flyingAxesAbility == null) flyingAxesAbility = GetComponent<FlyingAxesAbility>();
        if (throwingDaggersAbility == null) throwingDaggersAbility = GetComponent<ThrowingDaggersAbility>();
        if (iceBlizzardAbility == null) iceBlizzardAbility = GetComponent<IceBlizzardAbility>();
        if (dashAbility == null) dashAbility = GetComponent<DashAbility>();
        if (boneThrowAbility == null) boneThrowAbility = GetComponent<BoneThrowAbility>();
        if (boneBurstAbility == null) boneBurstAbility = GetComponent<BoneBurstAbility>();
        if (lightningStormAbility == null) lightningStormAbility = GetComponent<LightningStormAbility>();
        if (orbitalOrbsAbility == null) orbitalOrbsAbility = GetComponent<OrbitalOrbsAbility>();
        if (vampireCompanionAbility == null) vampireCompanionAbility = GetComponent<VampireCompanionAbility>();
        if (barricadePlacer == null) barricadePlacer = GetComponent<BarricadePlacer>();
        if (spikeTrapPlacer == null) spikeTrapPlacer = GetComponent<SpikeTrapPlacer>();

        // Huecos funcionales (ver HoleFallHazard) — se agrega por código,
        // no hace falta cablearlo a mano en el Editor.
        if (GetComponent<HoleFallHazard>() == null) gameObject.AddComponent<HoleFallHazard>();

        // Habilidad "Sombra" (ver ShadowCloneAbility) — igual que el Hueco,
        // se agrega por código para no tener que cablearla a mano. Ojo con el
        // orden: primero se agrega y recién después se busca, así el
        // GetComponent de abajo la encuentra siempre (es la que se apaga al
        // morir y se vuelve a prender al reintentar, más abajo).
        if (shadowCloneAbility == null) shadowCloneAbility = GetComponent<ShadowCloneAbility>();
        if (shadowCloneAbility == null) shadowCloneAbility = gameObject.AddComponent<ShadowCloneAbility>();

        // La Cobra se agrega igual que la Sombra: por codigo, para no depender
        // de que alguien se acuerde de arrastrarla al Player en el Inspector.
        // Mientras no este desbloqueada no hace absolutamente nada.
        if (GetComponent<CobraAbility>() == null) gameObject.AddComponent<CobraAbility>();

        // LOS DADOS VIENEN DE FABRICA. Se agregan por codigo igual que la
        // Cobra, y por el mismo motivo: asi no dependen de que alguien se
        // acuerde de arrastrarlos al Player en el Inspector. A diferencia de la
        // Cobra, esta no espera a desbloquearse — esta disponible desde el
        // primer piso, que es lo que se pidio.
        if (GetComponent<LuckyDiceAbility>() == null) gameObject.AddComponent<LuckyDiceAbility>();

        // El Latigo, igual que la Cobra y la Sombra: por codigo, para no
        // depender de que alguien lo arrastre al Player en el Inspector.
        // Mientras no este desbloqueado no hace absolutamente nada.
        if (GetComponent<WhipAbility>() == null) gameObject.AddComponent<WhipAbility>();

        // El Ninja del Sol, por lo mismo que el Latigo y la Cobra: por codigo,
        // para no depender de que alguien lo arrastre al Player en el
        // Inspector. Mientras no este desbloqueado no hace nada.
        if (GetComponent<SunNinjaAbility>() == null) gameObject.AddComponent<SunNinjaAbility>();

        // El icono del Escudo. La habilidad en si no necesita componente —es
        // una tabla que `Health` consulta— pero su fila del HUD si necesita
        // alguien que la prenda. Ver `ShieldHud`.
        ShieldHud.Ensure(gameObject);

        // Los controles tactiles. En modo computadora no construye nada (ver
        // `MobileTouchHud`), asi que agregarlo siempre no cuesta nada.
        MobileTouchHud.Ensure(gameObject);

        // El boton de accion de proximidad, el que reemplaza a los carteles de
        // texto. Va en las dos versiones (ver `InteractPromptButton`).
        InteractPromptButton.Ensure(gameObject);

        // La barra de confirmar/girar/cancelar de los colocadores. Solo se
        // construye en modo celular (ver `PlacementControlsBar`).
        PlacementControlsBar.Ensure(gameObject);

        // LA LUZ DEL JUGADOR. No esta para ver: esta para poder ORIENTARSE en
        // una zona oscura (ver `DarkLight`). Cuatro casillas de radio y a plena
        // intensidad, asi que alrededor suyo se ve normal y dos pasos mas alla
        // no se ve nada — que es exactamente lo que una sala a oscuras tiene
        // que sentirse. Sin esto, una zona oscura seria una pantalla negra.
        DarkLight.Attach(gameObject, 4f, 1f);

        // Y el menu, los dialogos y las alertas por encima del mundo. Es el
        // arreglo del menu de muerte que salia tapado por la penumbra; va en
        // ESTE componente a proposito, porque es el duenio del flujo de morir.
        UiAboveWorld.Ensure();

        // Un bloqueo de entrada que sobreviva a una recarga de escena dejaría
        // al mago sin poder moverse para siempre. Al nacer el jugador, nadie
        // puede tener su control tomado todavía.
        PlayerInputLock.ReleaseAll();

        // Estas SÍ necesitan FindObjectOfType en vez de GetComponent — viven
        // en el GameObject del Centro de Energía, no en el del jugador.
        if (energyCenterAutoDagger == null) energyCenterAutoDagger = FindObjectOfType<EnergyCenterAutoDagger>();
        if (energyCenterVampireGuard == null) energyCenterVampireGuard = FindObjectOfType<EnergyCenterVampireGuard>();
        if (energyCenterThornsBarrier == null) energyCenterThornsBarrier = FindObjectOfType<EnergyCenterThornsBarrier>();
        if (energyCenterFreezeBurst == null) energyCenterFreezeBurst = FindObjectOfType<EnergyCenterFreezeBurst>();
        if (energyCenterElectricBurst == null) energyCenterElectricBurst = FindObjectOfType<EnergyCenterElectricBurst>();
        if (energyCenterSlowField == null) energyCenterSlowField = FindObjectOfType<EnergyCenterSlowField>();
        if (energyCenterEarthSpikes == null) energyCenterEarthSpikes = FindObjectOfType<EnergyCenterEarthSpikes>();
        if (energyCenterDodge == null) energyCenterDodge = FindObjectOfType<EnergyCenterDodge>();

        if (spriteRenderer != null)
        {
            originalSpriteColor = spriteRenderer.color;
        }

        if (shop != null)
        {
            shop.OnRetryConfirmed.AddListener(HandleRetryConfirmed);
        }
    }

    private void HandleDied()
    {
        waitingForRetry = this;
        WalkieTalkiePanel.CloseIfOpen();

        // ====================== EL CHORRO ROJO SE APAGA PRIMERO ======================
        //
        // Pedido: "si el jugador muere durante la habilidad, corta de
        // inmediato el chorro, el dano, el retroceso y su cancion".
        //
        // VA LO PRIMERO porque las tres cosas que corta siguen vivas mientras
        // la muerte hace lo suyo: el dano sigue cobrando, el retroceso sigue
        // empujando el cadaver y la cancion sigue sonando encima de la musica
        // de la muerte. `Cancel` es idempotente y no toca el enfriamiento —
        // ese arranco al activar y sigue corriendo solo, asi que al reaparecer
        // el jugador tiene que esperar lo que le quedaba.
        ProjectedBeamAbility.CancelForDeath();

        // Captura la conexión antes de que la muerte cierre ventanas o suelte el Lazo.
        RespawnCatCinematic.StopForDeath();
        LassoDeathShield.PlayerDied(health);

        // ====================== Y LA TENSION SUBE ======================
        //
        // Pedido (L3-15): morir no la reinicia — la sube. El mago está tenso
        // porque se está muriendo. Ver `LassoBond.AddDeathTension`.
        //
        // Va acá, en el único evento de muerte del jugador, así que vale
        // igual para los pinchos, el fuego, un goblin o el hueco.
        LassoBond.AddDeathTension();

        // La sombra está anclada al root del jugador. Ocultarla antes de
        // rotarlo evita que el óvalo gire junto al cuerpo durante la muerte.
        Transform playerShadow = transform.Find("Shadow");
        if (playerShadow != null) playerShadow.gameObject.SetActive(false);

        showMirrorFractureRestartAdvice = MirrorShatterEffect.RegisterPlayerDeath();
        catOffersHelp = MirrorShatterEffect.RegisterDeathAskingCat();
        OverlaySpeechBubble.SuppressForGameOver();
        AbilityUnlockBanner.SuppressForGameOver();

        // Y LA RULETA DE LOS HUEVOS. Si el ultimo huevo se rompio justo al
        // morir, su premio llega medio segundo tarde y se encimaria con el
        // game over. Queda debiendose hasta que el jugador vuelva.
        EggRouletteReward.SuppressForGameOver();
        BugAlertWindow.DismissForGameOver();

        // ====================== EL MINIJUEGO SE CIERRA, NO SE DEJA PAUSADO ======================
        //
        // Antes se guardaba y se dejaba la ventana ahí, y encima el barrido
        // solo miraba los libros sueltos del piso: abierto desde el estante
        // no cerraba nada y el minijuego quedaba encima del menú de Game
        // Over. Y aunque cerrara, el Centro se quedaba absorbido.
        //
        // Ahora se cierra entero y el Centro vuelve a la pelea, como si se
        // hubiera pulsado SALIR. El jugador murió en la pelea de verdad: lo
        // que tiene que verse es su muerte, con la cámara libre, y después
        // el Game Over. La partida del minijuego SI se guarda — morir afuera
        // no tiene por qué borrar lo de adentro.
        BookMiniGameRuntime.CloseForPlayerDeath();

        // Cierra los paneles y entrega sus bloqueos de pausa y entrada.
        TrapPanelUI.Hide();
        ElectrifyingTrapPanelUI.CloseForPlayerDeath();
        InsecticidePanelUI.CloseForPlayerDeath();

        // Y LA VENTANA DEL ESTANTE, que faltaba en esta lista: se quedaba
        // abierta encima de la muerte y habia que cerrarla a mano para ver
        // la animacion y el Game Over. Ver
        // `BookshelfArchiveWindow.CloseForPlayerDeath`.
        BookshelfArchiveWindow.CloseForPlayerDeath();

        // La maldicion que estuviera encima se corta y el mundo vuelve a la
        // normalidad. Revivir con los controles invertidos de la vida anterior
        // seria el peor estado imposible de todos: el jugador no tendria forma
        // de relacionarlo con nada.
        // Los tres segundos de gracia no se dan acá —todavía falta toda la
        // cinemática del gato— sino cuando termine de reaparecer. La marca ya
        // quedó hecha arriba para que el Centro comparta esa misma ventana.
        MirrorReflectionShades.ClearOnPlayerDeath();

        RiftCurse.EndNow();

        // Antes que nada: devolver los stats que el gatito tenía prestados
        // (ver `LuckyCatBuff`) y llevarse al gato. Tiene que ser la PRIMERA
        // línea, antes de `CaptureDeathSnapshot` — si no, la pantalla de
        // Game Over mostraría los números hackeados como si fueran los stats
        // reales con los que murió el jugador.
        // Con fade: el mago tarda en caerse y el menu en aparecer, asi que
        // cortar la cancion en seco deja un silencio brusco justo en el peor
        // momento. Ver `LuckyCatBuff.FreeCatSongDeathFadeSeconds`.
        LuckyCatBuff.CancelAll(true);
        TrappedCat.RemoveFreedCats();

        diedRound = roundManager != null ? roundManager.CurrentRound : 1;
        if (roundManager != null) roundManager.NotifyPlayerDeath();

        // Si EnergyCenterGuard nos mató por la destrucción de un centro, ya dejó
        // el sprite de lo que destruyó a ESE centro en PendingDeathCauseSprite.
        // Si no, morimos por daño directo (Goblin, Trampa de Pinchos, etc.) — se
        // usa el sprite de lo último que le pegó a esta Health directamente.
        Sprite causeSprite = RunStats.PendingDeathCauseSprite != null
            ? RunStats.PendingDeathCauseSprite
            : health.LastDamageSourceSprite;
        RunStats.PendingDeathCauseSprite = null;
        RunStats.CaptureDeathSnapshot(causeSprite, Mathf.Max(0, diedRound - 1), health.LastDamageSourceName);

        // LA ENERGIA NO GASTADA SE LE ESCAPA DEL CUERPO (ver
        // `DeathEnergyBurst`). Va DESPUES de `CaptureDeathSnapshot` a
        // proposito: el resumen de la partida tiene que mostrar con cuanta
        // energia murio, no con cero.
        //
        // Y usa el golpe mortal que `Health` acaba de registrar, que es el
        // mismo dato del que sale el icono de "como perdiste": una sola
        // fuente para las dos cosas.
        // EL LOOT SE CONGELA ANTES DE ESCUPIR LA ENERGIA, no despues: las
        // monedas nacen a los pies del jugador y el iman las levantaria en el
        // mismo cuadro en que aparecen. Se destraba cuando el jugador vuelve a
        // estar jugable (ver `HandleRetryConfirmed`).
        PauseLootForDeath();

        DeathEnergyBurst.Spill(transform.position, health.LastDamageAmount, health.MaxHealth);

        if (rb != null) rb.velocity = Vector2.zero;
        if (playerController != null) playerController.enabled = false;
        if (playerAttack != null) playerAttack.enabled = false;
        if (playerMelee != null) playerMelee.enabled = false;
        if (boomerangAbility != null) boomerangAbility.enabled = false;
        if (meteorRainAbility != null) meteorRainAbility.enabled = false;
        if (directedMeteorsAbility != null) directedMeteorsAbility.enabled = false;
        if (flyingAxesAbility != null) flyingAxesAbility.enabled = false;
        if (throwingDaggersAbility != null) throwingDaggersAbility.enabled = false;
        if (iceBlizzardAbility != null) iceBlizzardAbility.enabled = false;
        if (dashAbility != null) dashAbility.enabled = false;
        if (boneThrowAbility != null) boneThrowAbility.enabled = false;
        if (boneBurstAbility != null) boneBurstAbility.enabled = false;
        if (lightningStormAbility != null) lightningStormAbility.enabled = false;
        if (orbitalOrbsAbility != null) orbitalOrbsAbility.enabled = false;
        if (vampireCompanionAbility != null) vampireCompanionAbility.enabled = false;
        if (shadowCloneAbility != null) shadowCloneAbility.enabled = false;
        if (energyCenterAutoDagger != null) energyCenterAutoDagger.enabled = false;
        if (energyCenterVampireGuard != null) energyCenterVampireGuard.enabled = false;
        if (energyCenterThornsBarrier != null) energyCenterThornsBarrier.enabled = false;
        if (energyCenterFreezeBurst != null) energyCenterFreezeBurst.enabled = false;
        if (energyCenterElectricBurst != null) energyCenterElectricBurst.enabled = false;
        if (energyCenterSlowField != null) energyCenterSlowField.enabled = false;
        if (energyCenterEarthSpikes != null) energyCenterEarthSpikes.enabled = false;
        if (energyCenterDodge != null) energyCenterDodge.enabled = false;

        // Si murió con una Trampa de Pinchos o una Barricada a medio colocar
        // (fantasma activo, nunca confirmada), hay que resolverlo ACÁ mismo —
        // si no, IsPlacing queda trabado en true para siempre y PlayerAttack/
        // PlayerMelee dejan de funcionar incluso después de reaparecer.
        if (spikeTrapPlacer != null) spikeTrapPlacer.ForceConfirmOnDeath();
        if (barricadePlacer != null) barricadePlacer.CancelIfPlacing();

        // Y lo mismo con una trampa desplegable (el Canon de Meteoritos) a
        // medio colocar. Se busca por componente y no por un campo de la
        // escena porque `TrapPlacer` se monta por codigo (ver
        // `TrapPlacer.Ensure`): un campo nuevo naceria en None en la escena ya
        // guardada, y entonces este resguardo —que existe justo para que el
        // ataque no quede trabado— seria el que no funciona.
        TrapPlacer trapPlacer = GetComponent<TrapPlacer>();
        if (trapPlacer != null) trapPlacer.ForceConfirmOnDeath();

        // La trampa electrificante usa una preview con el mouse; si muere el
        // jugador se cancela y se devuelve el coste para no dejar el colocador
        // activo durante el respawn.
        ElectrifyingTrapPlacer electrifyingTrapPlacer = GetComponent<ElectrifyingTrapPlacer>();
        if (electrifyingTrapPlacer != null) electrifyingTrapPlacer.CancelIfPlacing();
        if (bodyCollider != null) bodyCollider.enabled = false;
        if (waveManager != null) waveManager.RetreatAll();

        CheckLastStandPunishment();

        // La caída en un Hueco (ver HoleFallHazard) ya hizo SU PROPIA
        // animación de muerte completa (gira, se achica, desaparece) antes
        // de llamar a Health.Kill — el rotar+desvanecer genérico de acá
        // abajo asume que el jugador todavía se ve normal al morir, así
        // que aplicado encima se veía como que "revivía" un instante (volvía
        // a tamaño/rotación normal) para morir de nuevo. Para esta causa
        // puntual se salta directo a abrir la pantalla de reintento.
        if (health.LastDamageSourceName == HoleFallHazard.SourceName)
        {
            StartCoroutine(OpenRetryAfterCenterDeathPresentation());
        }
        else if (health.LastDamageSourceName == RiftShock.SourceName)
        {
            StartCoroutine(ShockDeathRoutine(RiftShock.PendingLaunchDirection));
        }
        else
        {
            StartCoroutine(DeathEffectRoutine());
        }
    }

    /// <summary>Si el jugador murió con el jefe de alguna Grieta TODAVÍA
    /// vivo y cerca (ver `lastStandPunishmentRadius`), asumimos que fue ese
    /// jefe el que lo mató — se guarda cuál Grieta fue para que
    /// `HandleRetryConfirmed` la haga aparecer sana de nuevo. No hay un
    /// registro directo de "quién dio el golpe final" en el sistema de daño
    /// actual, así que esto es la mejor aproximación sin tener que meterle
    /// una referencia de atacante a todo el pipeline de daño — en la
    /// práctica, si un jefe de Último Intento sigue vivo y cerca cuando
    /// morís, es casi siempre porque estabas peleando contra él.</summary>
    private void CheckLastStandPunishment()
    {
        LastStandBossIdentity[] bosses = FindObjectsOfType<LastStandBossIdentity>();
        if (bosses.Length == 0) return;

        LastStandBossIdentity closest = null;
        float closestDist = float.MaxValue;

        foreach (LastStandBossIdentity boss in bosses)
        {
            if (boss == null || boss.sourceRift == null) continue;

            Health bossHealth = boss.GetComponent<Health>();
            if (bossHealth == null || bossHealth.CurrentHealth <= 0) continue;

            float dist = Vector2.Distance(boss.transform.position, transform.position);
            if (dist < closestDist)
            {
                closestDist = dist;
                closest = boss;
            }
        }

        if (closest != null && closestDist <= lastStandPunishmentRadius)
        {
            LastStandPunishment.PendingRiftId = closest.sourceRift.ObjectId;
        }
    }

    /// <summary>La muerte por cerca eléctrica: el cuerpo sale disparado dando
    /// vueltas, cae, y recién un segundo después aparece el Game Over.
    ///
    /// EL VUELO NO USA FÍSICA. El collider del jugador ya quedó apagado en
    /// `HandleDied` (es lo que evita que un cadáver siga empujando goblins),
    /// así que no hay nada que lo frene contra una pared: el choque se resuelve
    /// a mano consultando los tilemaps, con el mismo helper que usan las bolas
    /// de lava (`LavaTerrain.IsBlocked`). Volver a prender el collider solo
    /// para esto traería de vuelta el problema que resolvía apagarlo.
    ///
    /// EL BAMBOLEO es lo que hace la diferencia entre "despedido" y
    /// "deslizándose": sin él, un cuerpo que sale en línea recta frenando
    /// parejo se ve como una caja empujada por el piso. Con una oscilación
    /// perpendicular encima de la dirección, la trayectoria se curva sola y se
    /// lee como un cuerpo sin control.</summary>
    private IEnumerator ShockDeathRoutine(Vector2 direction)
    {
        if (animator != null) animator.enabled = false;

        // Sin sombra: el cuerpo ya no está parado, está tirado. Una sombra
        // ovalada debajo de un cadáver lo devuelve a parecer de pie.
        Transform shadow = transform.Find("Shadow");
        if (shadow != null) shadow.gameObject.SetActive(false);

        if (direction.sqrMagnitude < 0.0001f) direction = Vector2.up;

        Vector2 velocity = direction.normalized * shockLaunchSpeed;
        float spin = Random.Range(shockSpinRange.x, shockSpinRange.y) * (Random.value < 0.5f ? -1f : 1f);
        float wobblePhase = Random.Range(0f, 10f);
        float angle = 0f;
        float t = 0f;

        while (t < shockFlightDuration && velocity.magnitude > shockStopSpeed)
        {
            t += Time.deltaTime;

            // El bamboleo se achica junto con la velocidad. Si fuera fijo, al
            // final del vuelo —cuando el avance ya casi se apagó— pasaría a ser
            // lo más grande del movimiento y el cuerpo terminaría culebreando de
            // costado en vez de posándose.
            Vector2 perpendicular = new Vector2(-velocity.y, velocity.x).normalized;
            float wobble = shockWobble * Mathf.Clamp01(velocity.magnitude / Mathf.Max(0.01f, shockLaunchSpeed));
            Vector2 step = (velocity + perpendicular * Mathf.Sin((t + wobblePhase) * 24f) * wobble) * Time.deltaTime;

            Vector2 position = transform.position;
            Vector2 next = position + step;

            if (LavaTerrain.IsBlocked(next))
            {
                // Rebota contra el muro y pierde casi todo el envión: un
                // cadáver no pica como una pelota.
                bool blockedX = LavaTerrain.IsBlocked(new Vector2(next.x, position.y));
                bool blockedY = LavaTerrain.IsBlocked(new Vector2(position.x, next.y));

                if (blockedX) velocity.x = -velocity.x;
                if (blockedY) velocity.y = -velocity.y;
                if (!blockedX && !blockedY) velocity = -velocity;

                velocity *= 0.35f;

                ArrowFx.Burst(position, 6, new Color(0.75f, 0.9f, 1f), 0.12f, 0.25f, 0.3f);
            }
            else
            {
                transform.position = new Vector3(next.x, next.y, transform.position.z);
            }

            angle += spin * Time.deltaTime;
            transform.rotation = originalRotation * Quaternion.Euler(0f, 0f, angle);

            // Chispazos sueltos mientras el cuerpo todavía está cargado.
            if (Random.value < 0.4f)
            {
                ArrowFx.Burst(transform.position, 1, new Color(0.8f, 0.95f, 1f), 0.1f, 0.22f, 0.12f);
            }

            velocity *= 1f - Mathf.Min(0.95f, shockDrag * Time.deltaTime);
            spin *= 1f - Mathf.Min(0.95f, shockDrag * 0.5f * Time.deltaTime);

            yield return null;
        }

        LayCorpseDown();

        // El segundo entero de cuerpo quieto ANTES del Game Over. Es a pedido
        // y es el punto de toda esta rutina: el menú tapa la pantalla, así que
        // si saliera al caer no se vería nada de lo que acaba de pasar.
        yield return new WaitForSeconds(shockCorpsePause);
        yield return OpenRetryAfterCenterDeathPresentation();
    }

    /// <summary>Deja el cuerpo quieto y TIRADO en el piso.
    ///
    /// SIEMPRE lo acuesta girándolo 90 grados, tenga o no el sprite de muerte.
    /// Al principio el giro se aplicaba solo cuando faltaba el sprite, dando
    /// por hecho que el dibujo de muerte ya venía acostado — y no: la hoja de
    /// este personaje lo mata de pie y lo DISUELVE, así que no hay ningún
    /// cuadro acostado que usar. El giro es lo único que de verdad comunica
    /// "está tirado" y no "está parado y congelado".
    ///
    /// Y no se desvanece: el cuerpo tiene que quedarse visible el segundo que
    /// falta hasta el Game Over, que es justamente el motivo de que esta
    /// muerte tenga rama propia.</summary>
    private void LayCorpseDown()
    {
        transform.rotation = originalRotation * Quaternion.Euler(0f, 0f, 90f);

        ArrowFx.Burst(transform.position, 8, new Color(0.7f, 0.9f, 1f), 0.13f, 0.3f, 0.35f);
    }

    /// <summary>La muerte NORMAL: la de un golpe de enemigo y la de cualquier
    /// causa que no traiga su propia animación.
    ///
    /// ====================== AHORA LA DIBUJA LA HOJA, NO EL CÓDIGO ======================
    ///
    /// Esto giraba el sprite 90 grados y le bajaba el alpha. Era lo único que
    /// había —el personaje no tenía hoja de muerte importada— y se notaba: un
    /// mago de pie rotando como una tabla no es una muerte, es un sprite al
    /// que le pasó algo.
    ///
    /// Con la hoja puesta, la rotación y el desvanecido se van ENTEROS: los
    /// dos existían para fingir lo que el dibujo ahora hace de verdad, y
    /// dejarlos encima sería girar y despintar una animación de muerte que ya
    /// está dibujada acostándose.
    ///
    /// LO QUE SIGUE NO CAMBIA. Esta rutina termina igual que antes, llamando a
    /// `OpenRetryAfterCenterDeathPresentation`, así que el Gato levanta el
    /// cuerpo, se lo lleva fuera de la pantalla y lo devuelve vivo exactamente
    /// como hasta ahora (ver `FloatCorpseAway`). Lo único reemplazado es el
    /// principio.
    ///
    /// Y SIN HOJA SIGUE GIRANDO, que es lo que ve cualquier otro personaje
    /// que no tenga hojas de muerte asignadas.
    ///
    /// LAS DOS HOJAS DE ESTE MAGO, medidas: las dos terminan con el cuerpo
    /// desplomado en el tercio de abajo del cuadro (de 52 pixeles de alto pasa
    /// a ocupar 30 o 33) y conservando el 87-89% de sus pixeles. O sea que SI
    /// hay cuadro acostado y el cuerpo NO desaparece — que es lo que esta
    /// rutina necesita, porque despues de esto el cadaver tiene que seguir en
    /// pantalla hasta que el Gato lo levante.</summary>
    private IEnumerator DeathEffectRoutine()
    {
        if (animator != null) animator.enabled = false;

        Sprite[] frames = playerController != null
            ? playerController.DeathFramesForFacing(DeathFacing())
            : null;

        if (frames != null && spriteRenderer != null)
        {
            yield return PlayDeathFrames(frames);
            yield return OpenRetryAfterCenterDeathPresentation();
            yield break;
        }

        float t = 0f;

        while (t < deathEffectDuration)
        {
            t += Time.deltaTime;
            float frac = Mathf.Clamp01(t / deathEffectDuration);

            transform.rotation = originalRotation * Quaternion.Euler(0f, 0f, deathRotationDegrees * frac);

            if (spriteRenderer != null)
            {
                Color c = originalSpriteColor;
                c.a = Mathf.Lerp(1f, deathFadeAlpha, frac);
                spriteRenderer.color = c;
            }

            yield return null;
        }

        yield return OpenRetryAfterCenterDeathPresentation();
    }

    /// <summary>Hacia dónde mira el cuerpo al morir.
    ///
    /// Es la dirección que el jugador tenía, no la del golpe: la hoja dibuja
    /// al mago cayéndose, y un mago que cae se cae hacia donde estaba mirando.
    /// Con la del golpe, recibir un flechazo por la espalda lo haría morir de
    /// frente, girándose en el cuadro de la muerte.</summary>
    private Vector2 DeathFacing()
    {
        Vector2 facing = playerController != null
            ? playerController.FacingDirection
            : Vector2.down;

        return facing.sqrMagnitude > 0.0001f ? facing : Vector2.down;
    }

    /// <summary>Pasa la hoja una sola vez y se queda en el último cuadro.
    ///
    /// SE QUEDA, no se repite ni se desvanece: después de esto el cuerpo
    /// todavía tiene que estar en pantalla —el Gato lo levanta, o lo tapa el
    /// menú de Game Over— y un cadáver que vuelve al primer cuadro se lee como
    /// que revivió.
    ///
    /// EL ESPEJADO lo pone esta rutina y no el controlador: el controlador
    /// está desactivado desde `HandleDied`, así que nadie más va a tocar el
    /// `flipX` hasta que el jugador vuelva a estar jugable. De perfil hacia la
    /// izquierda, la hoja se espeja igual que al caminar.</summary>
    private IEnumerator PlayDeathFrames(Sprite[] frames)
    {
        Vector2 facing = DeathFacing();
        if (Mathf.Abs(facing.y) < Mathf.Abs(facing.x))
            spriteRenderer.flipX = facing.x < 0f;

        for (int i = 0; i < frames.Length; i++)
        {
            if (frames[i] != null) spriteRenderer.sprite = frames[i];

            yield return new WaitForSeconds(deathFrameDuration);
        }
    }

    /// <summary>Si la muerte del jugador fue consecuencia de perder el Centro,
    /// espera a que termine el foco ralentizado del Centro antes de cubrirlo
    /// con Game Over. En muertes normales no agrega demora.</summary>
    private IEnumerator OpenRetryAfterCenterDeathPresentation()
    {
        while (EnergyCenterEffects.IsDeathPresentationActive)
            yield return null;

        // ====================== EL RENACER AUTOMATICO ======================
        //
        // Pedido (L3-05): "si se tiene encendida la habilidad, en cuanto
        // muera player terminando su animación, sin poner menú game over, el
        // gato inicia animación de respawn: con la diferencia de que primero
        // el sprite muerto de player debe flotar hacia arriba hasta salir de
        // la pantalla, para seguido de eso rápido entrar ya revivido siendo
        // cargado por el gato".
        //
        // El cuerpo se va para arriba y después se confirma EL MISMO
        // reintento que confirma el botón del menú (ver
        // `Shop.ConfirmRetryWithoutMenu`): lo que se saltea es la pantalla,
        // no el reintento. Todo lo que el reintento limpia —los paneles, las
        // maldiciones, el minijuego abierto, el loot— sigue pasando igual,
        // porque es exactamente el mismo evento.
        if (shop != null && PlayerProgress.AutoRespawnUnlocked
            && PlayerProgress.AutoRespawnEnabled)
        {
            // ====================== DEL HUECO NO SE SUBE ======================
            //
            // Pedido: "cuando player muere por caer en hueco, player no debe
            // ascender hacia arriba con el gato (...) porque no da buen
            // feeling".
            //
            // Y el motivo se ve solo: el cuerpo YA se fue por el agujero —la
            // caida tiene su propia animacion completa, gira, se achica y
            // desaparece (ver `HoleFallHazard`)—. Flotarlo hacia arriba
            // despues es sacar de abajo del piso un cuerpo que el jugador vio
            // desaparecer, y eso deshace el golpe de la caida.
            //
            // Sin el vuelo, el Gato aparece y lo revive igual: lo unico que se
            // saltea son los segundos de ascenso.
            if (health.LastDamageSourceName != HoleFallHazard.SourceName)
                yield return FloatCorpseAway();

            shop.ConfirmRetryWithoutMenu();
            yield break;
        }

        if (shop != null)
        {
            shop.OpenForRetry();

            // ====================== EL GATO SE OFRECE A PAGARLO ======================
            //
            // Tiene su propio momento —una muerte sorteada entre la once y la
            // diecinueve de este cristal— y por eso ya no cuelga del consejo
            // de reiniciar. Antes salia en la misma muerte que el consejo, o
            // sea cada cinco, y eso convertia un rescate en un cartel
            // recurrente.
            //
            // Si el Gato dijo algo, el consejo seco de "empeza de nuevo" se
            // calla esta vez: dos paneles encima del mismo game over es uno
            // de mas, y el del Gato ya recomienda reiniciar cuando no puede
            // ayudar (ver `CatDebtOffer`).
            bool catSpoke = catOffersHelp && CatDebtOffer.TryOffer();
            catOffersHelp = false;

            if (showMirrorFractureRestartAdvice)
            {
                if (!catSpoke) shop.ShowMirrorFractureRestartAdvice();

                showMirrorFractureRestartAdvice = false;
            }
        }
    }

    /// <summary>Qué tan rápido sube el cuerpo al irse de pantalla.
    ///
    /// RAPIDO A PROPOSITO: el jugador ya sabe que murió y está esperando
    /// volver. El pedido lo dice — "para seguido de eso RÁPIDO entrar ya
    /// revivido" — así que esto es un gesto, no una cinemática.</summary>
    private const float CorpseFloatSpeed = 11f;

    /// <summary>Tope de lo que puede durar la subida. Sin cámara, o con una
    /// que no lo pierda de vista nunca, el cuerpo igual se va.</summary>
    private const float CorpseFloatMaxSeconds = 1.6f;

    /// <summary>El cuerpo muerto se va flotando hacia arriba hasta salir de
    /// cuadro.
    ///
    /// EN TIEMPO SIN ESCALAR, igual que la retirada del espejo y por el
    /// mismo motivo: la muerte pausa, y una animación de cierre que espera a
    /// que el mundo corra no termina nunca.
    ///
    /// SE MUEVE EL TRANSFORM Y NO EL RIGIDBODY: el cuerpo ya está muerto y
    /// su física apagada; lo que queda es un dibujo que se va.</summary>
    private IEnumerator FloatCorpseAway()
    {
        Camera view = Camera.main;
        float elapsed = 0f;

        // ====================== LA CAMARA SE QUEDA DONDE MURIO ======================
        //
        // EL DEFECTO: el cuerpo sube y la camara lo sigue, porque el jugador
        // ES su objetivo. Se veia mal —la pantalla se iba al techo mientras
        // el cadaver se perdia de vista— y encima rompia el respawn: el Gato
        // aparecia arriba, en el punto al que el cuerpo habia llegado, en vez
        // de donde el jugador habia muerto. Las dos cosas son el mismo bug.
        //
        // Se clava la camara en un ancla puesta en el punto de la muerte. Es
        // el mismo `FocusOn` con el que la presentacion del nivel pasea por
        // las Grietas, nada nuevo.
        Vector3 murioEn = transform.position;

        GameObject ancla = new GameObject("AnclaDeMuerte");
        ancla.transform.position = murioEn;

        CameraFollow camara = view != null ? view.GetComponent<CameraFollow>() : null;
        if (camara != null) camara.FocusOn(ancla.transform, 0.25f, false);

        try
        {
            while (elapsed < CorpseFloatMaxSeconds)
            {
                float step = CorpseFloatSpeed * Time.unscaledDeltaTime;
                transform.position += Vector3.up * step;
                elapsed += Time.unscaledDeltaTime;

                // Un respiro por encima del borde para que no se vea el
                // ultimo pixel apoyado arriba. Se mide contra el ancla y no
                // contra la camara: la camara ya no se mueve, pero si se
                // midiera contra ella daria lo mismo — lo que importa es que
                // el calculo no dependa de donde termine el cuerpo.
                if (view != null
                    && view.WorldToViewportPoint(transform.position).y > 1.15f)
                    yield break;

                yield return null;
            }
        }
        finally
        {
            // ====================== Y EL CUERPO VUELVE ======================
            //
            // El vuelo era SOLO UN DIBUJO. Dejando el transform alla arriba,
            // cualquier cosa que despues pregunte "donde estaba el jugador"
            // —empezando por el punto donde el Gato lo trae de vuelta— lee
            // una posicion que el jugador nunca ocupo.
            //
            // Va en un `finally` porque la corrutina sale por dos lados: el
            // `yield break` de cuando el cuerpo cruza el borde, que es el
            // caso normal, y el agotarse del tiempo.
            transform.position = murioEn;

            if (camara != null) camara.ReleaseFocus();
            if (ancla != null) Destroy(ancla);
        }
    }

    /// <summary>Si esta muerte ya tiene tomada la pausa del loot.
    ///
    /// ====================== EL PAR TIENE QUE SER IMPOSIBLE DE DESEMPAREJAR ======================
    ///
    /// `PickupBase` cuenta las pausas en vez de guardar un bool, justamente
    /// para que dos sistemas puedan pedirla a la vez sin pisarse. Pero esa
    /// cuenta es un arma de doble filo para UN sistema que la pide y la suelta:
    /// si alguna vez llega a pedirla dos veces y soltarla una, la cuenta queda
    /// en uno para siempre y el jugador NO PUEDE LEVANTAR NADA durante el resto
    /// de la partida. Sin error, sin aviso, sin nada en pantalla que lo
    /// explique — se ve como un juego roto.
    ///
    /// Y al reves tampoco: soltarla sin haberla pedido le restaria la pausa a
    /// otro sistema que si la este usando.
    ///
    /// Con este bool el par es idempotente, asi que ninguna de las dos cosas
    /// puede pasar por mas vueltas que de el flujo de muerte. Es el mismo
    /// criterio que `DeathEnergyBurst.spilledThisDeath` usa para el estallido, y
    /// por el mismo motivo: el costo de equivocarse no es cosmetico.</summary>
    private bool lootPausedByDeath;

    private void PauseLootForDeath()
    {
        if (lootPausedByDeath) return;

        lootPausedByDeath = true;
        PickupBase.SuspendCollection();

        // Y LAS FLECHAS QUE VOLVIAN, A LA ALJABA. Son el proyectil mismo, no
        // un `PickupBase`, asi que la suspension de arriba no las toca: las
        // deja clavadas a un paso del cadaver, apiladas en su casilla. Ver
        // `Arrow.AbsorbAllCollectible`.
        Arrow.AbsorbAllCollectible();
    }

    private void ResumeLootAfterDeath()
    {
        if (!lootPausedByDeath) return;

        lootPausedByDeath = false;
        PickupBase.ResumeCollection();
    }

    /// <summary>La pausa de la recogida no sobrevive a su dueño.
    ///
    /// `Awake` ya limpia lo que haya quedado colgado de una vida anterior,
    /// pero eso recién pasa cuando nace el jugador siguiente. Esto cierra el
    /// otro lado: si este objeto se va con la pausa tomada, la suelta al
    /// irse en vez de dejarla esperando a que alguien nazca.
    ///
    /// Es idempotente por `lootPausedByDeath`, así que una muerte que SI paso
    /// por `HandleRetryConfirmed` no suelta dos veces.</summary>
    private void OnDestroy()
    {
        ResumeLootAfterDeath();
    }

    private void HandleRetryConfirmed(int round)
    {
        if (waitingForRetry == this) waitingForRetry = null;
        OverlaySpeechBubble.ResumeAfterGameOver();
        AbilityUnlockBanner.ResumeAfterGameOver();
        EggRouletteReward.ResumeAfterGameOver();
        transform.rotation = originalRotation;

        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalSpriteColor;

            // ====================== REVIVIR VISIBLE, SIN EXCUSAS ======================
            //
            // Se reporto una vez revivir INVISIBLE, y el sprite volvio al
            // pausar. No pude reproducir el camino exacto con un solo caso, y
            // por eso esto no es "el arreglo de ese bug": es cerrarle la
            // puerta a toda la familia.
            //
            // Que volviera AL PAUSAR es el dato que importa. Significa que el
            // jugador no estaba destruido ni mal posicionado: estaba ahi,
            // simplemente sin dibujarse — y algo del menu lo volvio a pintar.
            // O sea un renderer apagado, o un alfa que quedo en casi cero.
            //
            // Las dos cosas pueden pasar, y las dos tienen duenios que
            // apagan por su cuenta: la animacion de muerte desvanece hasta
            // `deathFadeAlpha`, la muerte por cerca electrica apaga piezas, y
            // la gracia de reaparicion (`RespawnImmunity`) escribe alfas
            // todos los cuadros y SALTEA los renderers apagados — si uno se
            // apaga mientras parpadea y se prende despues, vuelve con el
            // ultimo alfa escrito.
            //
            // Revivir es el momento exacto en que todo eso tiene que quedar
            // en cero. Se fuerza visible el renderer propio y todos sus
            // hijos, en vez de confiar en que cada duenio se acuerde de
            // deshacer lo suyo.
            // NO SE PISAN LOS ALFAS DE LOS HIJOS A MANO. El primer intento
            // recorria todos los `SpriteRenderer` hijos y los ponia en alfa 1
            // — y eso habria vuelto OPACA la sombra, que es semitransparente
            // a proposito. Nadie de afuera sabe cual era el alfa bueno de
            // cada pieza.
            //
            // Quien si lo sabe es la gracia de reaparicion, que los guarda
            // antes de tocarlos. Se le pide a ella.
            spriteRenderer.enabled = true;
            RespawnImmunity.ClearGhost(gameObject);
        }

        // La sombra vuelve: la apaga la muerte por cerca eléctrica (ver
        // ShockDeathRoutine) y, sin esto, el jugador reviviría sin ella para
        // el resto de la partida.
        Transform shadow = transform.Find("Shadow");
        if (shadow != null) shadow.gameObject.SetActive(true);

        // YA SE PUEDE VOLVER A RECOGER, y va junto con el resto de lo que se
        // le devuelve al jugador: "poder jugar" y "poder levantar cosas" son
        // el mismo momento, asi que conviene que sean la misma linea de codigo
        // y no dos relojes que se puedan desincronizar.
        ResumeLootAfterDeath();
        DeathEnergyBurst.ResetForNewLife();

        if (animator != null) animator.enabled = true;
        if (playerController != null) playerController.enabled = true;
        if (playerAttack != null) playerAttack.enabled = true;
        if (playerMelee != null) playerMelee.enabled = true;
        if (boomerangAbility != null) boomerangAbility.enabled = true;
        if (meteorRainAbility != null) meteorRainAbility.enabled = true;
        if (directedMeteorsAbility != null) directedMeteorsAbility.enabled = true;
        if (flyingAxesAbility != null) flyingAxesAbility.enabled = true;
        if (throwingDaggersAbility != null) throwingDaggersAbility.enabled = true;
        if (iceBlizzardAbility != null) iceBlizzardAbility.enabled = true;
        if (dashAbility != null) dashAbility.enabled = true;
        if (boneThrowAbility != null) boneThrowAbility.enabled = true;
        if (boneBurstAbility != null) boneBurstAbility.enabled = true;
        if (lightningStormAbility != null) lightningStormAbility.enabled = true;
        if (orbitalOrbsAbility != null) orbitalOrbsAbility.enabled = true;
        if (vampireCompanionAbility != null) vampireCompanionAbility.enabled = true;
        if (shadowCloneAbility != null) shadowCloneAbility.enabled = true;
        if (energyCenterAutoDagger != null) energyCenterAutoDagger.enabled = true;
        if (energyCenterVampireGuard != null) energyCenterVampireGuard.enabled = true;
        if (energyCenterThornsBarrier != null) energyCenterThornsBarrier.enabled = true;
        if (energyCenterFreezeBurst != null) energyCenterFreezeBurst.enabled = true;
        if (energyCenterElectricBurst != null) energyCenterElectricBurst.enabled = true;
        if (energyCenterSlowField != null) energyCenterSlowField.enabled = true;
        if (energyCenterEarthSpikes != null) energyCenterEarthSpikes.enabled = true;
        if (energyCenterDodge != null) energyCenterDodge.enabled = true;
        if (bodyCollider != null) bodyCollider.enabled = true;

        if (round == diedRound)
        {
            if (waveManager != null) waveManager.ResumeRetreat();
            if (roundManager != null) roundManager.ResumeCurrentRound();
        }
        else
        {
            if (waveManager != null) waveManager.ClearWave();
            if (roundManager != null) roundManager.RestartAtRound(round);
        }

        ApplyPendingLastStandPunishment();

        // --- Y RECIEN AHORA, EL GATO. ---
        //
        // VA AL FINAL A PROPOSITO: todo lo de arriba es revivir de verdad
        // (devolver el collider, la sombra, las veintitantas habilidades,
        // reanudar la ronda), y la cinematica no reimplementa nada de eso — se
        // monta encima de un jugador que YA revivio. Si manana cambia como se
        // revive, esto no se entera.
        //
        // Y ESTE ES EL UNICO LUGAR DEL QUE PUEDE COLGAR. `HandleRetryConfirmed`
        // responde a `Shop.OnRetryConfirmed`, que significa exactamente "el
        // jugador murio y eligio volver". Bajar un piso no pasa por aca ni
        // puede: eso va por `LevelExitDoor` y `LevelExitTrigger`. Por eso no
        // hace falta ninguna bandera de "esto fue una muerte" que alguien
        // pueda olvidarse de poner.
        RespawnCatCinematic.Play(transform, rb, health, bodyCollider,
            playerController, playerAttack, playerMelee, dashAbility);
    }

    /// <summary>Si `CheckLastStandPunishment` (ver HandleDied) dejó marcada
    /// una Grieta, acá es donde se aplica de verdad — se busca por ID (no
    /// una referencia directa guardada) porque si en el medio hubo una
    /// recarga completa de escena (tecla R), una referencia directa ya
    /// apuntaría a un objeto destruido.</summary>
    private void ApplyPendingLastStandPunishment()
    {
        // EL CASTIGO DE REVIVIR LA GRIETA ESTA APAGADO.
        //
        // La idea era: si te matan justo cuando estabas rompiendo una Grieta,
        // vuelve. Suena a castigo justo, y en la practica no lo era — se muere
        // casi siempre peleando contra el jefe de esa misma Grieta, o sea
        // exactamente cuando ya la habias ganado. Perder el trabajo hecho por
        // morirte en el ultimo golpe no ensenia nada: solo obliga a repetir una
        // pelea que ya sabias ganar.
        //
        // La regla pasa a ser la simple: UNA GRIETA ROTA SE QUEDA ROTA. Es
        // ademas la que el jugador ya creia vigente, porque el resto del
        // progreso (cofres, cajas, candados) funciona asi.
        //
        // Se sigue limpiando la marca pendiente para que no quede dando vueltas
        // entre partidas. Y ResetForPunishment queda en pie sin que nadie la
        // llame: es la unica forma correcta de revivir una Grieta, y el dia que
        // haga falta otra vez va a estar ahi y funcionando.
        LastStandPunishment.PendingRiftId = null;
    }
}
