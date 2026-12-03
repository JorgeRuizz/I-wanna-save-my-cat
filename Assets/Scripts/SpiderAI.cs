using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Lo que hace a la Araña distinta de todo lo demás que camina en este juego.
///
/// SE MONTA SOBRE `GoblinAI`, NO LO REEMPLAZA. Perseguir, pegar, congelarse,
/// morir, soltar botín: todo eso ya funciona y vale igual para ella. Acá viven
/// solo las cuatro cosas que son suyas — el ciclo de huir y curarse, las dos
/// telarañas, y el andar nervioso. Es la misma forma en que `RatAgility` le
/// agrega el zigzag a la Rata sin tocar el cerebro compartido: el día que
/// alguien ajuste la persecución, la Araña se beneficia sin que nadie la toque.
///
/// EL CICLO ES EL ENEMIGO. Una araña que solo pega fuerte es un goblin rojo.
/// Lo que la vuelve otra cosa es que, malherida, PUEDE IRSE — y si llega a su
/// agujero, vuelve entera. Eso convierte cada pelea en una cuenta regresiva: o
/// la rematás antes de que llegue, o la volvés a pelear desde cero. Y como la
/// decisión de huir es al azar, no se puede jugar de memoria: la misma araña
/// con la misma vida a veces se va y a veces se queda a morir peleando.
///
/// Lo que lo hace justo es que huir le CUESTA: mientras corre no ataca, y el
/// camino hasta el agujero es exactamente la ventana que tiene el jugador. Y lo
/// que lo hace difícil es que puede comprarse esa ventana con la bomba.
///
/// NUNCA HAY DOS A LA VEZ. No es una regla de este archivo sino de
/// `SpiderSpawner`, y el motivo es de lectura: dos telarañas grandes
/// superpuestas no se entienden como dos trampas, se ven como un error de
/// dibujo, y el jugador deja de poder leer dónde está atrapado.
/// </summary>
[DisallowMultipleComponent]
public class SpiderAI : MonoBehaviour
{
    /// <summary>Por debajo de esta fracción de vida, empieza a plantearse
    /// huir.</summary>
    private const float WoundedFraction = 0.35f;

    /// <summary>Qué tan seguido se replantea huir una vez malherida, y con qué
    /// probabilidad decide que sí.
    ///
    /// NO SE DECIDE UNA SOLA VEZ, A PROPÓSITO. Si lo tirara una vez al cruzar el
    /// umbral, media partida la araña no huiría nunca y la otra media huiría
    /// siempre. Replanteándoselo cada tanto, lo que el jugador siente es una
    /// amenaza creciente: cada segundo que la deja viva y herida es otro tiro de
    /// dados en su contra.</summary>
    private const float FleeDecisionInterval = 1.4f;
    private const float FleeChance = 0.45f;

    /// <summary>Cuánto tarda en volver a salir, por punto de vida que tenga que
    /// recuperar. Más lastimada, más tarda — que es lo que le da sentido a
    /// perseguirla hasta el agujero en vez de dejarla ir.</summary>
    private const float HealSecondsPerHealthPoint = 0.055f;
    private const float HealMinSeconds = 2.5f;

    /// <summary>Qué tan cerca del agujero cuenta como haber llegado.</summary>
    /// <summary>Qué tan cerca de su agujero cuenta como haber llegado.
    ///
    /// ES UNA CELDA Y PICO, Y TIENE QUE SERLO. Antes era 0.7 y alcanzaba porque
    /// la Araña se paraba ENCIMA del hueco: su buscador de caminos los
    /// consideraba piso. Desde que dejó de considerarlos piso —que es lo que
    /// evita que se meta caminando en la lava, ver `ObstacleTilemaps`— el
    /// camino termina en la celda de al lado, a una unidad justa del centro del
    /// hueco. Con 0.7 se quedaba parada al borde de su propio refugio sin poder
    /// entrar, hasta que se le acababa el tiempo de huida y volvía a pelear
    /// herida: la mitad de su comportamiento, perdida por un número.
    ///
    /// 1.45 cubre la celda de al lado (1.0) y también la diagonal (1.41), que
    /// es donde el rescate del buscador puede dejarla. Y no es trampa: llegar
    /// al borde de su agujero ES llegar — bajar es lo que hace después, y por
    /// eso `BeginHealing` la esconde.</summary>
    private const float HoleArriveDistance = 1.45f;

    /// <summary>Si no logra llegar en este tiempo, se da por vencida y vuelve a
    /// pelear. Sin esto, una araña con el camino cortado se queda corriendo
    /// contra una pared para siempre — invulnerable de hecho, porque nunca
    /// vuelve a atacar ni a decidir nada.</summary>
    private const float FleeTimeout = 14f;

    private const float WebShotCooldown = 3.2f;
    private const float WebShotRange = 7.5f;
    private const float WebShotSpeed = 7f;

    private const float WebBombCooldown = 9f;
    private const float WebBombTriggerRange = 2.6f;

    // ====================== LOS DOS ATAQUES NUEVOS ======================
    //
    // EL ARPON (`SpiderHarpoonWeb`) y LA PLATAFORMA (`SpiderWebPlatform`).
    // Los dos tienen cooldowns LARGOS y mas largos que los de sus telas de
    // siempre, y es a proposito: son ataques de los que el jugador se tiene
    // que acordar, no parte del transito. Una Arania que arponea cada tres
    // segundos no deja jugar.
    //
    // Y EL ARPON SOLO CONTRA EL JUGADOR O UN ALIADO, nunca contra un enemigo
    // (ver el comentario de su clase): es un ataque de caza, y cazar a un
    // goblin no significa nada.
    private const float HarpoonCooldown = 14f;
    private const float PlatformCooldown = 17f;

    /// <summary>Distancia minima para arponear. De cerca ya esta la mordida;
    /// el arpon existe para traerte DESDE lejos.</summary>
    private const float HarpoonMinRange = 2.8f;

    /// <summary>A qué distancia reconoce una Flecha de Luz en el aire.
    ///
    /// Generoso: tiene que alcanzar a reventar la tela ANTES de que la flecha
    /// aterrice, y la flecha viaja rápido. Corto, la red saldría tarde y el
    /// jugador vería a la Araña reaccionar después de que ya pasó todo.</summary>
    private const float LightArrowGuardRadius = 4.5f;

    /// <summary>Buffer compartido para buscar flechas cerca. Estático y reusado
    /// porque esto corre todos los cuadros: reservar un array por cuadro, para
    /// algo que casi siempre devuelve cero, era basura pura.</summary>
    private static readonly Collider2D[] guardBuffer = new Collider2D[12];

    private enum State { Fighting, Fleeing, Healing }

    private State state = State.Fighting;

    private GoblinAI ai;
    private Health health;
    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private SpiderPhrases phrases;
    private Transform player;

    private Vector2 homeHole;
    private bool hasHome;

    /// <summary>Si es la de lava. Ver `MakeLavaVariant`.</summary>
    private bool isLava;

    private RoundManager rounds;

    private float fleeDecisionTimer;
    private float fleeTimer;
    private float healTimer;
    private float webShotTimer;
    private float harpoonTimer;
    private float platformTimer;

    /// <summary>Mientras arponea se queda QUIETA: es la mitad de lo que hace
    /// al ataque justo (ver `SpiderHarpoonWeb`). El booleano recuerda que fue
    /// ESTE script el que la planto, por el mismo motivo que el Esqueleto —
    /// `SetMovementSuppressed` es un booleano compartido con las maldiciones y
    /// soltar uno que no se puso le devolveria el paso a un enemigo que otra
    /// cosa dejo quieto a proposito.</summary>
    private bool plantedForHarpoon;
    private float harpoonAimRemaining;
    private Vector2 harpoonAimPoint;
    private float webBombTimer;

    private List<Vector2> fleePath;
    private int fleeIndex;
    private float repathTimer;

    /// <summary>Se la agrega sola a cualquier Araña, igual que `RatAgility` con
    /// la Rata (ver `GoblinAI.Awake`).</summary>
    public static SpiderAI Ensure(GameObject spider)
    {
        if (spider == null) return null;

        SpiderAI existing = spider.GetComponent<SpiderAI>();
        return existing != null ? existing : spider.AddComponent<SpiderAI>();
    }

    /// <summary>De qué agujero salió: adonde vuelve a curarse.
    ///
    /// Se lo dice quien la hace aparecer (`SpiderSpawner`) en vez de deducirlo
    /// de dónde está parada al nacer, porque entre que nace y que decide huir
    /// puede haber cruzado medio mapa — y el agujero correcto es el de su
    /// entrada, no el más cercano al lugar donde la hirieron.</summary>
    /// <summary>Si esta Araña puede refugiarse en lava.
    ///
    /// EXISTE PARA LA VARIANTE DE LAVA QUE VIENE. La regla "la lava no es
    /// refugio" es de ESTA araña, no de todas las arañas: una de lava va a
    /// querer justamente lo contrario, y cuando llegue no tiene que haber que
    /// desenterrar un `if` de adentro de la navegación — se prende esto y
    /// listo.
    ///
    /// Apagado por defecto, que es la lectura segura: una variante nueva que se
    /// olvide de configurarlo sale sin poder meterse en lava, que es peor
    /// temáticamente pero no la mata.</summary>
    public bool NestsInLava { get; set; }

    /// <summary>La convierte en Araña de Lava: hija del pozo, inmune al fuego,
    /// y su tela arde.
    ///
    /// QUE LA HACE DISTINTA, Y POR QUE ESO ES MAS QUE UN COLOR. La normal te
    /// cobra TIEMPO: te frena, se escapa, vuelve curada, y lo que perdés es el
    /// control de la pelea. Ésta te cobra el mismo tiempo en VIDA — su tela te
    /// frena justo donde te quema, así que el costo de salir y el daño por
    /// quedarte son el mismo problema. Son dos lecturas distintas de la misma
    /// silueta, que es lo que hace que valga la pena que sea una variante y no
    /// otra enemiga.
    ///
    /// Y SE REFUGIA EN LA LAVA, que para la normal es una sentencia de muerte
    /// (ver `SetHomeHole`). Es la misma mecánica de huir-y-curarse leída al
    /// revés: donde la normal busca un agujero cualquiera, ésta vuelve al único
    /// lugar al que no la podés seguir.
    ///
    /// ES UN METODO Y NO UN CAMPO PUBLICO porque ser de lava son cuatro cosas a
    /// la vez —el bando del fuego, el refugio, la tela que arde y el dibujo— y
    /// que se prendan juntas o ninguna es justamente lo que evita una araña a
    /// medio convertir: inmune al fuego pero muriéndose en su propio pozo, o
    /// ardiendo sin quemar a nadie.</summary>
    public void MakeLavaVariant()
    {
        isLava = true;
        NestsInLava = true;

        // Ver `FireImmune`. Va primero: si algo le prendiera fuego en el mismo
        // cuadro en que nace, ya tiene que estar puesto.
        if (GetComponent<FireImmune>() == null) gameObject.AddComponent<FireImmune>();

        SpiderFlames.Ensure(gameObject, FireIntensityForRound());

        // Y SE SACA EL MANTO DE LA NIEBLA. Es una de las dos excepciones
        // pedidas: el fuego que la rodea ilumina lo suficiente como para que
        // su silueta se vea igual, así que esconderla sería mentir sobre su
        // propia luz.
        //
        // Va JUSTO DESPUÉS de encenderle las llamas y no antes: lo que la
        // hace visible son ellas, así que el orden de las dos líneas es el
        // orden del argumento.
        FogCloak.Reveal(gameObject);
    }

    /// <summary>Cuánto quema su tela, y cuánto se ve que quema. Las dos crecen
    /// con la ronda DESDE ACA, que es lo que hace que mirarla alcance para
    /// saber cuánto duele (ver `WebPatch.Spawn`).
    ///
    /// EL DANIO TIENE TECHO Y EL FUEGO TAMBIEN. Una trampa de la que no se sale
    /// fácil no puede además crecer sin límite: en la ronda 20 pisarla una vez
    /// sería morirse, y eso deja de ser una trampa para ser un azar. El tope
    /// vive en `WebPatch.MaxBurnTickDamage` —donde está el resto de los límites
    /// del fuego, juntos— y acá solo se respeta.
    ///
    /// Crece de a medio punto por ronda: llega al techo cerca de la ronda 16,
    /// o sea bien entrada la partida, que es cuando el jugador ya tiene con qué
    /// responder.</summary>
    private int BurnDamageForRound()
    {
        return Mathf.Clamp(1 + CurrentRound() / 2, 1, WebPatch.MaxBurnTickDamage);
    }

    private float FireIntensityForRound()
    {
        return Mathf.Clamp01(0.35f + CurrentRound() * 0.06f);
    }

    private int CurrentRound()
    {
        if (rounds == null) rounds = FindObjectOfType<RoundManager>();

        return rounds != null ? Mathf.Max(1, rounds.CurrentRound) : 1;
    }

    /// <summary>Le dice cuál es su agujero: a dónde huye y dónde se cura.
    /// Devuelve false si lo rechaza.
    ///
    /// RECHAZA LA LAVA. Hoy no debería llegarle una —el generador decide
    /// escalera O lava y nunca las dos (ver `ProceduralLevelGenerator.PaintHole`,
    /// donde el caso de la escalera hace `return` antes del sorteo de lava)—
    /// así que esto no corrige nada que esté pasando ahora mismo.
    ///
    /// ESTA IGUAL PORQUE ESA GARANTIA NO ES UNA REGLA, ES UNA CASUALIDAD DEL
    /// ORDEN DE UN METODO. Está a un `return` movido de distancia de dejar de
    /// ser cierta, y el día que eso pase no habría ningún error: habría una
    /// Araña nadando hacia la lava a curarse, y alguien tendría que mirar tres
    /// archivos para entender por qué. Escrito acá, la regla la dice quien la
    /// necesita.
    ///
    /// SIN AGUJERO NO HUYE, y está bien que sea así: `UpdateFleeDecision` pide
    /// `hasHome`, así que una Araña a la que se le rechazó el refugio pelea
    /// hasta morir. Es una Araña más fácil, no una Araña rota — y entre las dos
    /// formas de fallar, ésa es la buena.</summary>
    public bool SetHomeHole(Vector2 hole)
    {
        if (!NestsInLava && LavaPit.IsLava(LavaTerrain.ToCell(hole)))
        {
            Debug.LogWarning("ARANIA: se descarto un agujero con lava como refugio.", this);
            return false;
        }

        homeHole = hole;
        hasHome = true;

        return true;
    }

    private void Awake()
    {
        ai = GetComponent<GoblinAI>();
        health = GetComponent<Health>();
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        phrases = SpiderPhrases.Ensure(gameObject);

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        // Escalonados al azar para que dos arañas de la misma partida no
        // disparen a la vez — aunque hoy nunca haya dos, el día que cambie eso
        // no se tiene que ver sincronizado.
        webShotTimer = Random.Range(0.8f, WebShotCooldown);

        // Arrancan a mitad de camino: ni el primer segundo de la pelea ni
        // nunca. Sorteados para que dos Aranias no coincidan.
        harpoonTimer = Random.Range(HarpoonCooldown * 0.4f, HarpoonCooldown);
        platformTimer = Random.Range(PlatformCooldown * 0.4f, PlatformCooldown);
        webBombTimer = Random.Range(2f, WebBombCooldown);

        if (health != null)
        {
            health.OnDamaged.AddListener(HandleDamaged);
            health.OnDied.AddListener(HandleDiedForPhrases);
        }
    }

    private void OnDestroy()
    {
        if (health != null)
        {
            health.OnDamaged.RemoveListener(HandleDamaged);
            health.OnDied.RemoveListener(HandleDiedForPhrases);
        }

        // Si la matan mientras estaba plantada apuntando el arpon, el cuerpo
        // no puede quedarse con el movimiento suprimido: la conversion por
        // Flecha de Luz reusa el mismo objeto, y volveria sin poder caminar.
        ReleasePlant();
    }

    /// <summary>Por dónde NO puede pasar cuando busca camino a su agujero.
    ///
    /// AQUI ESTABA EL BUG DE VERDAD. Esto armaba su propia lista con dos
    /// tilemaps —paredes y objetos— y se olvidaba del tercero: el de los
    /// HUECOS. O sea que para el buscador de caminos de la Araña, un pozo era
    /// piso: huyendo, le trazaba la ruta más corta a su agujero DERECHO POR
    /// ENCIMA de cualquier otro pozo que hubiera en el medio. Y como la lava
    /// vive en el fondo de los pozos, el caso que más se nota es el peor: se
    /// metía caminando en la lava.
    ///
    /// No era un olvido raro: `GoblinAI` ya tenía las tres bien puestas (ver
    /// `GoblinAI.ObstacleTilemaps`, documentado como "paredes/objetos/huecos"),
    /// y esta lista nació como una copia que se quedó corta.
    ///
    /// POR ESO AHORA NO HAY DOS LISTAS: se usa la del cerebro compartido. Dos
    /// listas que tienen que coincidir son dos listas que tarde o temprano no
    /// coinciden — y la forma en que fallan es ésta, en silencio y recién al
    /// jugar. Con una sola, el bug no se puede volver a escribir.
    ///
    /// Se pide tarde y no en el `Awake` porque es `GoblinAI` quien la arma: si
    /// todavía no está, se contesta null y quien pregunta decide qué hacer
    /// (`UpdateFleeing` deja de huir ese rato, en vez de trazar una ruta sobre
    /// un mapa vacío donde todo es caminable).</summary>
    private Tilemap[] ObstacleTilemaps
    {
        get { return ai != null ? ai.ObstacleTilemaps : null; }
    }

    /// <summary>La golpearon. Importa sobre todo cuando está curándose.</summary>
    private void HandleDamaged(int amount, Vector2 sourcePosition)
    {
        if (state != State.Healing) return;

        // LA SACAN DE LA CURA A LOS GOLPES Y VUELVE A PELEAR. Es la respuesta
        // que el jugador espera: si se tomó el trabajo de perseguirla hasta el
        // agujero y pegarle ahí, lo que no puede pasar es que ella siga
        // curándose tranquila. Que salga enojada a medio curar es el premio por
        // haberla seguido.
        Emerge();
    }

    private void HandleDiedForPhrases()
    {
        if (phrases == null) phrases = GetComponent<SpiderPhrases>();
        if (phrases != null) phrases.Died();
    }

    /// <summary>Restablece el ciclo propio de la araña cuando un error de
    /// geometría la devuelve a su origen. No cura ni cambia su equipo.</summary>
    public void ResetAfterWallRecovery()
    {
        ReleasePlant();
        state = State.Fighting;
        fleeTimer = 0f;
        fleePath = null;
        fleeIndex = 0;
        repathTimer = 0f;
        harpoonAimRemaining = 0f;
        if (spriteRenderer != null) spriteRenderer.enabled = true;
        SetLegsVisible(true);
        SetBodySolid(true);
        if (body != null) body.velocity = Vector2.zero;
    }

    private void Update()
    {
        UpdateGaitLiveliness();

        if (ai == null || !ai.enabled) return;
        if (health != null && health.CurrentHealth <= 0) return;

        // CONGELADA NO HACE NADA, NI SIQUIERA LO SUYO. Si siguiera disparando
        // telarañas mientras está en hielo, congelarla dejaría de ser una
        // respuesta a ella y pasaría a ser medio inútil justo contra la enemiga
        // que más lo necesita.
        if (ai.IsFrozen) return;

        switch (state)
        {
            case State.Fighting: UpdateFighting(); break;
            case State.Fleeing: UpdateFleeing(); break;
            case State.Healing: UpdateHealing(); break;
        }
    }

    /// <summary>Le dice a las patas con cuantas ganas caminar.
    ///
    /// UNA SOLA MARCHA, DOS ANIMOS (ver `SpiderLegs.Liveliness`). Entera
    /// mientras pelea: pasos cortos, altos y desordenados, que es lo que la hace
    /// ver rapida y nerviosa. Apagada cuando esta malherida o escapando: los
    /// mismos pasos, pero pesados y sin manoteo.
    ///
    /// SE MIDE POR VIDA Y NO SOLO POR ESTADO. Una arania al 40% que todavia
    /// pelea ya tiene que verse acabada: si el cambio esperara a que decida
    /// huir, el jugador no tendria como saber que esta por irse — y esa lectura
    /// es justamente la que le dice que apure el remate antes de que se escape a
    /// curarse. La marcha pasa a ser informacion, no solo adorno.
    ///
    /// Se escribe todos los cuadros y no al cambiar de estado porque la vida
    /// baja de a poco: asi la marcha se apaga junto con ella en vez de pegar un
    /// salto al cruzar un numero.
    ///
    /// Va ANTES de los `return` de `Update` a proposito: una arania congelada no
    /// decide nada, pero sus patas se siguen dibujando, y si dejaran de recibir
    /// animo se quedarian con el del ultimo cuadro en que estuvo activa.
    /// </summary>
    private void UpdateGaitLiveliness()
    {
        if (legs == null)
        {
            legs = GetComponent<SpiderLegs>();
            if (legs == null) return;
        }

        if (state != State.Fighting)
        {
            legs.Liveliness = SpentLiveliness;
            return;
        }

        float fraction = health != null && health.MaxHealth > 0
            ? health.CurrentHealth / (float)health.MaxHealth
            : 1f;

        // De entera a apagada a medida que la vida cae hacia el umbral en el que
        // empieza a plantearse huir: al llegar ahi, ya se mueve como lo que es.
        float t = Mathf.InverseLerp(WoundedFraction, 1f, fraction);

        legs.Liveliness = Mathf.Lerp(SpentLiveliness, 1f, t);
    }

    /// <summary>El brio de una arania acabada. No cero: sigue caminando, solo
    /// que le cuesta.</summary>
    private const float SpentLiveliness = 0.25f;

    private SpiderLegs legs;

    // ================================================================ peleando

    private void UpdateFighting()
    {
        GuardAgainstLightArrows();

        UpdateWebAttacks();
        UpdateFleeDecision();
    }

    /// <summary>La red contra las Flechas de Luz.
    ///
    /// POR QUE NO ES INMUNIDAD. Hacerla simplemente inmune sería una regla
    /// invisible: el jugador dispara, no pasa nada, y no tiene forma de saber
    /// si falló, si no funciona con esta enemiga o si el juego está roto.
    /// Reventando la tela, la respuesta está en pantalla — la Araña SE DEFIENDE,
    /// y se ve cómo. Eso convierte "no se puede" en "hay que encontrarle la
    /// vuelta", que es una pelea en vez de un muro.
    ///
    /// Y DEJA LA PUERTA ABIERTA. La red tapa lo que está CERCA de ella; una
    /// flecha que igual llega —porque la Araña estaba congelada, ocupada
    /// huyendo, o porque el disparo vino de donde no miraba— la convierte como
    /// a cualquier otro enemigo. Difícil, no imposible: es la diferencia entre
    /// un desafío y una prohibición.
    ///
    /// AHORA ES UN TIRO, Y ANTES ERA UNA GARANTIA. Esto soltaba la BOMBA —la
    /// tela grande, 3.1 de radio— y de paso entelaba la flecha en el acto, sin
    /// proyectil de por medio: estar cerca de la Araña y disparar Luz
    /// simplemente no funcionaba, nunca. Una defensa que no puede fallar es la
    /// misma prohibición que el comentario de arriba dice que hay que evitar,
    /// solo que con animación.
    ///
    /// Ahora la Araña ESCUPE UNA TELA CHICA, la misma de sus ataques (ver
    /// `ShootWeb`), apuntada a donde la flecha VA A ESTAR. Si acierta, la
    /// enreda; si no, la flecha sigue de largo y la convierte. La defensa pasó
    /// de ser una regla a ser un duelo.
    ///
    /// UNA FLECHA, UN TIRO. El bug que esto tenía sigue latente y hay que
    /// seguir tapándolo: una flecha entelada no se va —la de Luz se saltea el
    /// estallido a propósito y queda en el piso para recogerla, ver
    /// `Arrow.Land`— así que el barrido la sigue encontrando todos los cuadros.
    /// Antes la memoria vivía en la flecha (`TrapInWeb` contestaba si fue ESTA
    /// llamada la que la atrapó) y eso ya no alcanza, porque ahora se dispara
    /// ANTES de saber si se va a atrapar. Así que la memoria pasó a ser de la
    /// Araña: a cada flecha se le tira una vez y nada más.
    ///
    /// Y ES DE CADA ARAÑA, no global, que es lo correcto: si hay dos cerca,
    /// las dos tienen derecho a intentarlo. Antes la segunda recibía un no.
    ///
    /// LA BOMBA NO SE TOCA. Sigue saliendo sola cuando el jugador se acerca
    /// (ver `UpdateWebAttacks`), con su espera de siempre. Lo que se fue de acá
    /// es que una Flecha de Luz la gatillara.</summary>
    private void GuardAgainstLightArrows()
    {
        // Una Araña ya convertida no tiene de qué defenderse: la Luz ya hizo lo
        // suyo.
        if (ai.IsConvertedAlly) return;

        int count = Physics2D.OverlapCircleNonAlloc(transform.position, LightArrowGuardRadius, guardBuffer);

        for (int i = 0; i < count; i++)
        {
            if (guardBuffer[i] == null) continue;

            Arrow arrow = guardBuffer[i].GetComponent<Arrow>();
            if (arrow == null || (arrow.Type != ArrowType.Luz && arrow.Type != ArrowType.Vortice)) continue;

            // Ya atrapada, ya impactada, o ya le tiramos: no hay nada que
            // hacer con esta.
            if (!answeredArrows.Add(arrow)) continue;

            PruneAnsweredArrows();

            ShootInterceptor(arrow, guardBuffer[i].attachedRigidbody);
        }
    }

    /// <summary>Le tira una tela chica a donde la flecha va a estar.
    ///
    /// ====================== EL ADELANTO ======================
    ///
    /// Apuntarle a donde ESTA la flecha es apuntarle a donde estuvo: para
    /// cuando la tela llega, la flecha ya no esta. Hay que resolver donde se
    /// cruzan, que es una cuadratica de toda la vida.
    ///
    /// Con la Araña en S, la flecha en A con velocidad V, y la tela saliendo a
    /// W, se busca el tiempo t en que las dos estan en el mismo lugar:
    ///
    ///     |A + V·t − S| = W·t
    ///
    /// que elevado al cuadrado queda
    ///
    ///     (V·V − W²)·t² + 2·(A−S)·V·t + |A−S|² = 0
    ///
    /// Se toma la raiz positiva mas chica: el primer momento en que la tela
    /// puede llegar. Si no hay ninguna —la flecha es mas rapida y se escapa—
    /// se le tira a donde esta y que sea lo que tenga que ser. Eso NO es una
    /// correccion automatica: es el tiro que falla, que es justo lo que se
    /// pidio que pueda pasar.
    ///
    /// ====================== Y EL FALLO ======================
    ///
    /// La cuadratica es exacta, asi que sin nada mas la Araña acertaria
    /// practicamente siempre y volveriamos a la prohibicion de antes, con mas
    /// pasos. Por eso cada intento sale con un error de punteria sorteado:
    /// `InterceptMissChance` de las veces se le corre el angulo lo suficiente
    /// como para errarle.
    ///
    /// SE DESVIA EL TIRO, NO SE CANCELA. Un tiro que no sale deja a la Araña
    /// mirando pasar la flecha sin hacer nada, y el jugador no tiene forma de
    /// saber si tuvo suerte o si la habilidad esta rota. Un tiro que sale y
    /// pasa de largo se lee: falló.</summary>
    private void ShootInterceptor(Arrow arrow, Rigidbody2D arrowBody)
    {
        Vector2 origin = transform.position;
        Vector2 arrowPosition = arrow.transform.position;
        Vector2 arrowVelocity = arrowBody != null ? arrowBody.velocity : Vector2.zero;

        Vector2 aim = InterceptPoint(origin, arrowPosition, arrowVelocity, WebShotSpeed);

        Vector2 direction = (aim - origin).normalized;
        if (direction.sqrMagnitude < 0.0001f) return;

        // El error de punteria. Ver el comentario de arriba.
        if (Random.value < InterceptMissChance)
        {
            float off = Random.Range(InterceptMissAngle.x, InterceptMissAngle.y);
            if (Random.value < 0.5f) off = -off;

            direction = Rotate(direction, off);
        }

        // No disparar una bola pequeña deliberadamente a través de una red
        // grande que ya está en el piso. Si una colisión ocurre por movimiento
        // o por un cambio de trayectoria, el propio proyectil se absorbe.
        float travelDistance = Vector2.Distance(origin, aim);
        if (SpiderWebPlatform.SmallWebPathCrossesAny(origin,
            origin + direction * travelDistance, SpiderWebShot.InterceptRadius)) return;

        SpiderWebShot shot = SpiderWebShot.Spawn(origin + direction * 0.5f,
            direction * WebShotSpeed, gameObject,
            isLava ? BurnDamageForRound() : 0,
            isLava ? FireIntensityForRound() : 0f);

        if (shot != null) shot.InterceptPlayerArrows();
    }

    /// <summary>Donde cruzarse con la flecha, o su posicion actual si no hay
    /// cruce posible. Ver la cuadratica en `ShootInterceptor`.</summary>
    private static Vector2 InterceptPoint(Vector2 origin, Vector2 target, Vector2 targetVelocity, float speed)
    {
        Vector2 toTarget = target - origin;

        float a = Vector2.Dot(targetVelocity, targetVelocity) - speed * speed;
        float b = 2f * Vector2.Dot(toTarget, targetVelocity);
        float c = Vector2.Dot(toTarget, toTarget);

        float t = -1f;

        // Si la flecha va exactamente a la velocidad de la tela, el termino
        // cuadratico se va y queda una recta. Es un caso de borde, pero es el
        // que divide por cero si se lo ignora.
        if (Mathf.Abs(a) < 0.0001f)
        {
            if (Mathf.Abs(b) > 0.0001f) t = -c / b;
        }
        else
        {
            float disc = b * b - 4f * a * c;

            if (disc >= 0f)
            {
                float root = Mathf.Sqrt(disc);
                float t1 = (-b + root) / (2f * a);
                float t2 = (-b - root) / (2f * a);

                // La mas chica de las positivas: el primer momento en que la
                // tela llega.
                t = Mathf.Min(t1 > 0f ? t1 : float.MaxValue,
                              t2 > 0f ? t2 : float.MaxValue);

                if (t >= float.MaxValue) t = -1f;
            }
        }

        if (t <= 0f) return target;

        return target + targetVelocity * t;
    }

    private static Vector2 Rotate(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);

        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }

    /// <summary>Cada cuanto el tiro sale torcido a proposito. Ver
    /// `ShootInterceptor`: sin esto la cuadratica no falla casi nunca.</summary>
    private const float InterceptMissChance = 0.15f;

    /// <summary>Cuanto se le corre el angulo cuando falla. El minimo esta
    /// elegido para que falle de verdad: menos que esto y el ovillo —que para
    /// interceptar se agranda a 0.42 de radio— igual le pega de raspada, y el
    /// "fallo" no fallaria.</summary>
    private static readonly Vector2 InterceptMissAngle = new Vector2(14f, 32f);

    /// <summary>A que flechas ya les tiro. Ver `GuardAgainstLightArrows`: una
    /// flecha entelada se queda en el mapa, asi que sin esto le seguiria
    /// disparando sesenta veces por segundo.</summary>
    private readonly HashSet<Arrow> answeredArrows = new HashSet<Arrow>();

    /// <summary>Saca del registro las flechas que ya no existen.
    ///
    /// Sin esto el conjunto crece toda la partida: una flecha destruida deja su
    /// referencia adentro —Unity la marca como nula pero la clave sigue siendo
    /// valida— y en un nivel largo son cientos de entradas muertas. Se limpia
    /// solo al pasar un tope, no en cada disparo, porque recorrerlo entero cada
    /// vez costaria mas que el leak que evita.</summary>
    private void PruneAnsweredArrows()
    {
        if (answeredArrows.Count < AnsweredArrowsPruneAt) return;

        answeredArrows.RemoveWhere(a => a == null);
    }

    private const int AnsweredArrowsPruneAt = 32;

    private void UpdateWebAttacks()
    {
        // A QUIEN LE TIRA LA TELA DEPENDE DE DE QUE LADO ESTA.
        //
        // Convertida por una Flecha de Luz, la Araña pelea para el jugador —
        // pero seguía disparándole telarañas A EL, porque su objetivo estaba
        // escrito como "el jugador" y no como "el enemigo". Una aliada que te
        // frena el piso es peor que no tener aliada.
        Transform target = ai.IsConvertedAlly ? NearestEnemy() : player;
        if (target == null) return;

        webTarget = target;

        float distance = Vector2.Distance(transform.position, target.position);

        webShotTimer -= Time.deltaTime;
        webBombTimer -= Time.deltaTime;
        harpoonTimer -= Time.deltaTime;
        platformTimer -= Time.deltaTime;

        // ---- EL ARPON, que manda sobre todo lo demas mientras apunta ----
        if (harpoonAimRemaining > 0f)
        {
            TickHarpoonAim(target);
            return;
        }

        if (harpoonTimer <= 0f && !ai.IsConvertedAlly
            && distance <= SpiderHarpoonWeb.Range && distance >= HarpoonMinRange)
        {
            BeginHarpoon(target);
            return;
        }

        // ---- LA PLATAFORMA: se tira ENTRE la Arania y el blanco ----
        //
        // En el camino y no encima del jugador: lo que hace es cambiar por
        // donde se puede caminar, y para eso tiene que estar donde el jugador
        // VA a pasar. Tirada encima seria una bomba mas.
        if (platformTimer <= 0f && !SpiderWebPlatform.HasActiveFor(gameObject)
            && distance <= WebShotRange && distance > WebBombTriggerRange)
        {
            platformTimer = PlatformCooldown;

            Vector2 between = Vector2.Lerp(transform.position, target.position, 0.6f);
            SpiderWebPlatform.Spawn(between, gameObject);
            return;
        }

        // LA BOMBA ES DEFENSA, NO ALCANCE: se tira cuando el jugador YA está
        // encima. Tirarla de lejos sería gratis y la volvería otro proyectil
        // más; tirarla de cerca es lo que la convierte en "me sacaste la
        // distancia, ahora pagás por volver a sacármela".
        if (webBombTimer <= 0f && distance <= WebBombTriggerRange)
        {
            DropWebBomb();
            return;
        }

        // Y el disparo es lo contrario: de lejos, para que el jugador no pueda
        // quedarse cómodo a distancia. Pero no a quemarropa — de cerca ya está
        // la mordida, y sumarle la tela sería quitarle al jugador toda
        // respuesta.
        if (webShotTimer <= 0f && distance <= WebShotRange && distance > WebBombTriggerRange)
        {
            ShootWeb();
        }
    }

    /// <summary>Se planta y empieza a apuntar. El punto al que va a tirar se
    /// calcula AHORA y no al soltar: es lo que lo hace una prediccion —
    /// apunta a donde el jugador VA A ESTAR si sigue como viene, y por eso
    /// cambiar de rumbo durante el aviso lo hace fallar.</summary>
    private void BeginHarpoon(Transform target)
    {
        harpoonTimer = HarpoonCooldown;
        if (phrases != null) phrases.HarpoonAttack();
        harpoonAimRemaining = SpiderHarpoonWeb.AimSeconds;

        // Se usa el mismo predictor que ya usa contra las flechas de Luz: una
        // segunda forma de adivinar seria una segunda forma de errar.
        Vector2 targetVelocity = Vector2.zero;
        Rigidbody2D targetBody = target.GetComponent<Rigidbody2D>();
        if (targetBody != null) targetVelocity = targetBody.velocity;

        harpoonAimPoint = InterceptPoint(transform.position, target.position,
            targetVelocity, 11f);

        if (ai != null)
        {
            ai.SetMovementSuppressed(true);
            plantedForHarpoon = true;
        }

        // El aviso: un destello de seda en la direccion a la que apunta.
        ArrowFx.Burst(Vector2.Lerp(transform.position, harpoonAimPoint, 0.35f),
            10, new Color(0.92f, 0.94f, 0.88f), 0.1f, 0.4f, 0.3f);
    }

    /// <summary>Cuenta el aviso y suelta el arpon al terminar.</summary>
    private void TickHarpoonAim(Transform target)
    {
        harpoonAimRemaining -= Time.deltaTime;
        if (harpoonAimRemaining > 0f) return;

        harpoonAimRemaining = 0f;

        SpiderHarpoonWeb.Fire(transform, target, harpoonAimPoint);

        ReleasePlant();
    }

    /// <summary>Le devuelve el paso, solo si fue esta quien se lo quito.</summary>
    private void ReleasePlant()
    {
        if (!plantedForHarpoon) return;

        plantedForHarpoon = false;
        if (ai != null) ai.SetMovementSuppressed(false);
    }

    /// <summary>El enemigo vivo más cercano, para cuando pelea del lado del
    /// jugador. Null si no queda ninguno — y entonces no tira nada, que es lo
    /// correcto: una aliada sin enemigos no tiene a quién enredar.</summary>
    private Transform NearestEnemy()
    {
        GoblinAI[] all = FindObjectsOfType<GoblinAI>();

        Transform best = null;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null || all[i] == ai || all[i].IsConvertedAlly) continue;

            Health health = all[i].GetComponent<Health>();
            if (health != null && health.CurrentHealth <= 0) continue;

            float distance = Vector2.Distance(transform.position, all[i].transform.position);
            if (distance >= bestDistance) continue;

            best = all[i].transform;
            bestDistance = distance;
        }

        return best;
    }

    /// <summary>A quién le apunta la próxima telaraña. Lo decide
    /// `UpdateWebAttacks` y lo lee `ShootWeb`, para que los dos no tengan que
    /// repetir la misma pregunta.</summary>
    private Transform webTarget;

    private void UpdateFleeDecision()
    {
        if (!hasHome || health == null) return;

        // ====================== CON EL JUGADOR COLGANDO, NO SE VA ======================
        //
        // Pedido (L3-16): "por ningún motivo la araña debe activar su modo
        // retirada mientras tiene al player atrapado con la telaraña que lo
        // jala; el tenerlo atrapado debe ser prioridad porque es algo más
        // complicado de lograrse".
        //
        // Y es cierto: el arpón es lo más difícil que le sale —tiene que
        // predecir hacia dónde va el jugador, aguantar el aviso sin que la
        // interrumpan y acertar— así que soltarlo para ir a curarse tira a la
        // basura el único ataque que de verdad le funcionó.
        //
        // `DraggingPlayer` es un CONTADOR y no un booleano (ver
        // `SpiderHarpoonWeb`), así que esto vale igual con dos arañas.
        //
        // EL APUNTADO TAMBIEN CUENTA: `harpoonAimRemaining > 0` es la araña
        // plantada mostrando a dónde va a tirar. Cortarlo a mitad no se lee
        // como "se retira", se lee como que se arrepintió — y además
        // `BeginFlee` lo primero que hace es poner ese reloj en cero, o sea
        // que la retirada ya sabía que las dos cosas son incompatibles.
        if (SpiderHarpoonWeb.DraggingPlayer || harpoonAimRemaining > 0f) return;

        if (health.CurrentHealth > health.MaxHealth * WoundedFraction) return;

        fleeDecisionTimer -= Time.deltaTime;
        if (fleeDecisionTimer > 0f) return;

        fleeDecisionTimer = FleeDecisionInterval;

        if (Random.value > FleeChance) return;

        BeginFlee();
    }

    // ================================================================ huyendo

    private void BeginFlee()
    {
        // Deja de apuntar: huir y arponear son cosas opuestas, y plantada no
        // podria huir.
        harpoonAimRemaining = 0f;
        ReleasePlant();

        state = State.Fleeing;
        if (phrases != null) phrases.BeginFlee();
        fleeTimer = FleeTimeout;
        fleePath = null;
        repathTimer = 0f;

        // SE VA TAPANDO LA RETIRADA. Es lo que hace que huir no sea un regalo
        // para el jugador: justo cuando más quiere perseguirla, el piso se le
        // llena de tela. Y tiene su propia espera, así que no puede encadenar
        // bomba de huida con bomba de pelea.
        if (webBombTimer <= 1f)
        {
            DropWebBomb();
        }

        // El cerebro compartido deja de manejar el cuerpo: de acá hasta el
        // agujero, lo maneja este archivo.
        ai.SetMovementSuppressed(true);
    }

    private void UpdateFleeing()
    {
        fleeTimer -= Time.deltaTime;

        if (fleeTimer <= 0f)
        {
            // No llegó. Vuelve a pelear en vez de quedarse corriendo contra una
            // pared para siempre (ver `FleeTimeout`).
            ResumeFighting();
            return;
        }

        Vector2 position = transform.position;

        if (Vector2.Distance(position, homeHole) <= HoleArriveDistance)
        {
            BeginHealing();
            return;
        }

        repathTimer -= Time.deltaTime;

        if (fleePath == null || fleeIndex >= fleePath.Count || repathTimer <= 0f)
        {
            Tilemap[] obstacles = ObstacleTilemaps;

            // Sin mapa no se traza nada: una ruta calculada sobre una lista
            // vacía diría que TODO es caminable, que es exactamente el error
            // que esto viene a arreglar.
            if (obstacles == null)
            {
                ResumeFighting();
                return;
            }

            fleePath = GridPathfinder.FindPath(position, homeHole, obstacles);
            fleeIndex = 0;
            repathTimer = 0.5f;
        }

        if (fleePath == null || fleePath.Count == 0)
        {
            ResumeFighting();
            return;
        }

        Vector2 waypoint = fleePath[Mathf.Min(fleeIndex, fleePath.Count - 1)];

        if (Vector2.Distance(position, waypoint) < 0.15f)
        {
            fleeIndex++;
            if (fleeIndex >= fleePath.Count) return;

            waypoint = fleePath[fleeIndex];
        }

        Vector2 direction = (waypoint - position).normalized;

        // HUYE MÁS RÁPIDO DE LO QUE PERSIGUE. Una araña que escapa al mismo
        // ritmo al que te perseguía no genera ninguna urgencia: la alcanzás
        // caminando. El apuro es el punto.
        if (body != null) body.velocity = direction * (ai.MoveSpeed * 1.25f);
    }

    private void ResumeFighting()
    {
        state = State.Fighting;
        fleePath = null;

        ai.SetMovementSuppressed(false);
        if (body != null) body.velocity = Vector2.zero;
    }

    // ================================================================ curando

    private void BeginHealing()
    {
        state = State.Healing;

        int missing = health != null ? health.MaxHealth - health.CurrentHealth : 0;
        healTimer = Mathf.Max(HealMinSeconds, missing * HealSecondsPerHealthPoint);

        // La Araña aliada ya terminó una retirada válida: la que regresa será
        // una instancia hostil nueva, vestida por SpiderSpawner con todos sus
        // componentes/colores normales. Se destruye sin Health.Kill para que
        // entrar al refugio no cuente como muerte ni genere botín.
        if (ai != null && ai.IsConvertedAlly
            && SpiderSpawner.NotifyAllyRetreated(ai, healTimer))
        {
            ArrowFx.Burst(homeHole, 16, new Color(0.7f, 0.1f, 0.08f),
                0.14f, 0.45f, 0.5f);
            Destroy(gameObject);
            return;
        }

        if (body != null) body.velocity = Vector2.zero;

        // SE METE EN EL AGUJERO: deja de verse y deja de poder ser golpeada por
        // accidente, pero NO deja de estar. Se la puede seguir atacando a
        // propósito (ver `HandleDamaged`) — lo que no puede es comerse una
        // flecha perdida mientras no está en pantalla.
        if (spriteRenderer != null) spriteRenderer.enabled = false;
        SetLegsVisible(false);

        // Y DEJA DE SER UN MURO INVISIBLE.
        //
        // Al esconderse solo se apagaba el dibujo: el cuerpo seguía siendo
        // sólido, así que quedaba una celda del mapa bloqueada sin nada a la
        // vista que explicara por qué. Un obstáculo que no se ve es de los
        // peores bugs posibles — el jugador no tiene forma de saber si es el
        // mapa, un objeto o el juego roto.
        //
        // SE PASA A DISPARADOR, NO SE APAGA. Apagado dejaría de recibir flechas,
        // y eso rompería su regla principal: pegarle mientras se cura la saca
        // enojada del agujero (ver `HandleDamaged`). Un collider en modo
        // disparador deja de empujar pero sigue avisando cuando algo lo toca —
        // que es exactamente la combinación que hace falta.
        SetBodySolid(false);

        if (health != null) health.IsInvulnerable = false;

        transform.position = new Vector3(homeHole.x, homeHole.y, transform.position.z);

        ArrowFx.Burst(homeHole, 16, new Color(0.7f, 0.1f, 0.08f), 0.14f, 0.45f, 0.5f);
    }

    private void UpdateHealing()
    {
        healTimer -= Time.deltaTime;

        if (healTimer > 0f) return;

        // Curada del todo. El tiempo YA fue proporcional al daño (ver
        // `HealSecondsPerHealthPoint`), así que lo que se paga no es cuánta
        // vida recupera sino cuánto tarda en volver.
        if (health != null) health.Heal(health.MaxHealth);

        Emerge();
    }

    /// <summary>Sale del agujero: se vuelve a ver y vuelve a pelear.</summary>
    private void Emerge()
    {
        state = State.Fighting;
        fleeDecisionTimer = FleeDecisionInterval;

        if (spriteRenderer != null) spriteRenderer.enabled = true;
        SetLegsVisible(true);

        // Vuelve a ocupar lugar (ver `BeginHealing`).
        SetBodySolid(true);

        ai.SetMovementSuppressed(false);

        ArrowFx.Burst(transform.position, 20, new Color(1f, 0.4f, 0.2f), 0.15f, 0.5f, 0.55f);
    }

    /// <summary>Si su cuerpo empuja o no. Ver `BeginHealing` para por qué es
    /// disparador y no apagado.</summary>
    private void SetBodySolid(bool solid)
    {
        Collider2D[] colliders = GetComponents<Collider2D>();

        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null) colliders[i].isTrigger = !solid;
        }
    }

    private void SetLegsVisible(bool visible)
    {
        LineRenderer[] lines = GetComponentsInChildren<LineRenderer>(true);

        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i] != null) lines[i].enabled = visible;
        }
    }

    // ================================================================ telarañas

    private void ShootWeb()
    {
        webShotTimer = WebShotCooldown;

        Transform target = webTarget != null ? webTarget : player;
        if (target == null) return;

        Vector2 origin = transform.position;
        Vector2 aim = target.position;
        if (SpiderWebPlatform.SmallWebPathCrossesAny(origin, aim, SpiderWebShot.NormalRadius)) return;
        if (phrases != null) phrases.CombatAttack();
        Vector2 direction = (aim - origin).normalized;

        SpiderWebShot.Spawn(origin + direction * 0.5f, direction * WebShotSpeed, gameObject,
            isLava ? BurnDamageForRound() : 0,
            isLava ? FireIntensityForRound() : 0f);
    }

    private void DropWebBomb()
    {
        webBombTimer = WebBombCooldown;
        if (phrases != null) phrases.CombatAttack();

        WebPatch.Spawn(transform.position, true, gameObject,
            isLava ? BurnDamageForRound() : 0,
            isLava ? FireIntensityForRound() : 0f);
    }
}
