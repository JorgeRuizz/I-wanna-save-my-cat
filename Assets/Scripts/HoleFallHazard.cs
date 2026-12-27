using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Hace que los huecos del Tilemap sean de verdad un peligro para el
/// jugador — antes su `TilemapCollider2D` era sólido (bloqueaba como una
/// pared; ahora es trigger, ver la escena) así que el jugador puede
/// pisarlos caminando hacia uno, o empujado por cualquier cosa que le
/// mueva la posición (el empujón de un golpe cualquiera via HitFeedback, el
/// de una explosión, el de la embestida del jefe Goblin — ver
/// GoblinChargeAttack — etc., ninguno de esos necesita saber nada de
/// huecos, esto solo mira dónde termina parado el jugador).
///
/// Si se queda parado sobre un hueco más de `graceDuration` segundos sin
/// volver a pisar piso firme, cae: pierde el control, gira cada vez más
/// rápido con un bamboleo errático mientras se lo atrae hacia el centro de
/// la celda y se va achicando, y al llegar casi a nada muere
/// (`Health.Kill`) — reusa TODO el pipeline de muerte/reintento existente
/// (`PlayerDeathHandler`), esto solo dispara el disparador.
///
/// Ojo con un caso particular: para el pathfinding de los goblins (ver
/// `GridPathfinder.IsWalkable`) un hueco sigue contando como "no
/// caminable", igual que una pared — a propósito no se tocó eso, así que
/// un goblin embistiendo (GoblinChargeAttack) se frena y se aturde en el
/// BORDE del hueco en vez de seguir derecho hasta adentro. El jugador sí
/// puede terminar sobre el hueco gracias al último tramo de empujón que
/// sigue aplicándose unas décimas de segundo después de que el goblin ya
/// se frenó — no es un "arrastrado bien al fondo" cinematográfico, pero
/// alcanza para que, parado ahí, el hueco lo trague igual.
/// </summary>
[RequireComponent(typeof(Health))]
public class HoleFallHazard : MonoBehaviour
{
    /// <summary>Nombre exacto que pasa `Health.Kill` — `PlayerDeathHandler`
    /// lo compara contra esto para saltarse su propio efecto de muerte
    /// genérico (rotar+desvanecer), porque la caída ya ES la animación de
    /// muerte completa.</summary>
    public const string SourceName = "Hueco";

    /// <summary>Si el jugador esta cayendo AHORA.
    ///
    /// Existe para que las habilidades largas se puedan cortar: un latigazo
    /// de cuatro tiempos (ver `WhipAbility`) seguia corriendo mientras el
    /// mago se hundia en el pozo.</summary>
    public bool IsFalling => state == State.Falling;

    [Header("Antes de caer — cuánto puede quedarse parado en el hueco antes de que sea tarde para rectificar. Corto a propósito (pensado en milisegundos, no en segundos): con 1s completo se sentía como que el jugador se quedaba flotando parado sobre el hueco un rato largo antes de que pasara algo.")]
    [SerializeField] private float graceDuration = 0.15f;

    [Header("Caída al VACÍO — gira cada vez más rápido mientras se lo atrae al fondo del pozo (con un bamboleo errático, pero siempre MENOR que la atracción real, nunca al revés) y se achica hasta desaparecer")]
    [SerializeField] private float fallDuration = 1.1f;

    [Header("Rescate del gato (PLAN 10.2) — un gato liberado no te deja caer")]
    [Tooltip("Destildalo para volver al comportamiento viejo: caer por un hueco mata siempre.")]
    [SerializeField] private bool catRescueEnabled = true;
    [Tooltip("En qué punto de la caída aparece el gato. 0.75 a pedido, y el número importa: tiene que verse que te estabas cayendo DE VERDAD. Mucho antes y el hueco deja de dar miedo porque nunca llegás a caer; mucho después y no hay rescate, hay resurrección.")]
    [SerializeField] [Range(0.3f, 0.95f)] private float catRescueFraction = 0.75f;

    [Header("Caída a la LAVA — mucho más corta, porque la lava llega casi hasta el borde")]
    [Tooltip("Unas décimas y nada más. No hay nada que caer: la superficie está ahí nomás, así que alargarlo sería mostrar al jugador flotando sobre la lava sin tocarla.")]
    [SerializeField] private float lavaFallDuration = 0.22f;
    [Tooltip("A cuánto se achica al hundirse en la lava. MUCHO menos que en el vacío: no se pierde en la distancia, se hunde — y algo que se hunde se tapa, no se aleja.")]
    [SerializeField] [Range(0.1f, 1f)] private float lavaMinScaleFraction = 0.55f;
    [SerializeField] private float baseSpinDegreesPerSecond = 420f;
    [SerializeField] private float spinAccelerationFactor = 2.2f;
    [Tooltip("Tope del bamboleo, en unidades de mundo — se recorta además a una fracción de la distancia real al centro (ver maxWobbleFractionOfDistance), así nunca puede \"ganarle\" a la atracción y verse como que se aleja hacia un lado en vez de caer.")]
    [SerializeField] private float wobbleRadius = 0.06f;
    [SerializeField] [Range(0f, 0.6f)] private float maxWobbleFractionOfDistance = 0.3f;
    /// <summary>Lo que tarda la caida como MINIMO, pase lo que pase en el
    /// Inspector. Ver `StartFalling`.</summary>
    private const float MinimumFallSeconds = 0.9f;

    /// <summary>En cuanto termina el cuerpo. CERO, no un 5%: el pedido dice
    /// "hasta tener tamanio de 0px", y ese cero es lo que cuenta que toco el
    /// fondo — un cuerpito del 5% colgado en el aire un cuadro antes de
    /// desaparecer se lee como que el juego lo borro, no como que cayo.</summary>
    [SerializeField] private float minScaleFraction = 0f;
    [SerializeField] private Color voidDustColor = new Color(0.1f, 0.05f, 0.15f);

    /// <summary>Cuanto se hunde de mas, pasado el fondo de la escalera. Poco:
    /// alcanza con que el ultimo tramo se vea entrando debajo del piso.</summary>
    private const float DescentExtraSink = 0.45f;

    private enum State { Idle, Falling }

    private Health health;
    private PlayerController playerController;
    private PlayerAttack playerAttack;
    private PlayerMelee playerMelee;
    private ShadowCloneAbility shadowClone;
    private bool shadowReenableReported;
    private Rigidbody2D rb;
    private Collider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private Tilemap holesTilemap;
    private Tilemap[] obstacleTilemaps;
    private Shop shop;

    private State state = State.Idle;
    private float holeTimer;
    private float fallTimer;
    private Vector3 fallStartPos;
    private Vector3 normalScale;
    private Vector3 holeCenter;
    private Color normalColor;

    /// <summary>En qué cayó: cambia la duración, cuánto se achica y de qué
    /// color es el estallido del impacto.</summary>
    private bool intoLava;

    /// <summary>Adónde camina mientras baja la escalera: el fondo del hueco de
    /// salida (ver `ExitHole.DescentEnd`). Se guarda al empezar porque el
    /// registro se limpia al generar el nivel siguiente.</summary>
    private Vector2 descentTarget;

    /// <summary>Si este hueco es LA BAJADA al piso siguiente (ver `ExitHole`) en
    /// vez de una forma de morir.
    ///
    /// CAMBIA DOS COSAS, y la segunda importa tanto como la primera. La obvia:
    /// al final no se muere, se pasa de nivel. La otra: **la caída se dibuja
    /// distinto**. La de siempre gira cada vez más rápido y se bambolea, porque
    /// cuenta que el jugador perdió el control; esta baja derecha y sin girar,
    /// porque cuenta lo contrario — que se tiró a propósito.</summary>
    private bool isExitDescent;

    private float activeFallDuration;
    private float activeMinScale;

    /// <summary>La ultima posicion en la que el jugador estuvo parado sobre piso
    /// de verdad, y si la muerte que se esta reintentando fue una caida.
    ///
    /// REAPARECER DONDE ESTABAS PARADO ES LO QUE CORTA EL BUCLE. Antes el
    /// reintento dejaba al jugador en el punto de impacto —varias celdas mas
    /// abajo, adentro del pozo— y lo sacaba de ahi buscando la celda caminable
    /// mas cercana. Con un hueco grande, esa celda puede quedar del otro lado
    /// del borde por el que se acababa de caer: el jugador reaparecia pegado al
    /// pozo y volvia a caer, una y otra vez.
    ///
    /// La posicion de antes de caer no tiene ese problema por definicion: es un
    /// lugar donde el jugador YA estaba parado sin caerse.</summary>
    private Vector2 lastSafePosition;
    private bool hasSafePosition;
    private bool diedFromFall;

    private void Awake()
    {
        health = GetComponent<Health>();
        playerController = GetComponent<PlayerController>();
        playerAttack = GetComponent<PlayerAttack>();
        playerMelee = GetComponent<PlayerMelee>();
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        shop = FindObjectOfType<Shop>();

        GameObject wallsObj = GameObject.Find("Tilemap");
        Tilemap wallsTilemap = wallsObj != null ? wallsObj.GetComponent<Tilemap>() : null;
        GameObject objectsObj = GameObject.Find("Objects");
        Tilemap objectsTilemap = objectsObj != null ? objectsObj.GetComponent<Tilemap>() : null;
        GameObject holesObj = GameObject.Find("Tilemap - Holes");
        if (holesObj != null) holesTilemap = holesObj.GetComponent<Tilemap>();
        obstacleTilemaps = new[] { wallsTilemap, objectsTilemap, holesTilemap };

        normalScale = transform.localScale;
        if (spriteRenderer != null) normalColor = spriteRenderer.color;

        // Red de seguridad: si por lo que sea la caída quedó a mitad de
        // camino (ej. recargó la escena en pleno medio), al reintentar se
        // devuelve todo a como estaba — nunca un jugador que respawnea
        // permanentemente chiquito/girado.
        if (shop != null) shop.OnRetryConfirmed.AddListener(HandleRetryConfirmed);
    }

    private void Update()
    {
        if (holesTilemap == null || health.CurrentHealth <= 0) return;

        if (state == State.Falling)
        {
            // La gracia del gato también detiene una caída ya iniciada. El
            // jugador queda sobre el centro del hueco y vuelve a caer solo si
            // la inmunidad termina antes de que salga de esa celda.
            if (RespawnImmunity.IsActiveFor(health))
            {
                RecoverFromFall(false);
                SetGroundShadow(false);
                return;
            }

            UpdateFalling();
            return;
        }

        // Si algo más ya le sacó el control (ej. el efecto de muerte de
        // PlayerDeathHandler por otra causa), no arranca un chequeo nuevo
        // encima.
        if (playerController != null && !playerController.enabled) return;

        Vector3Int cell = holesTilemap.WorldToCell(transform.position);
        bool onHole = holesTilemap.GetTile(cell) != null;

        if (!onHole)
        {
            holeTimer = 0f;
            SetGroundShadow(true);

            // Piso firme: se anota como lugar al que volver. Se exige tambien
            // que la celda sea caminable para no guardar un punto adentro de una
            // pared (el jugador puede estar ahi, ver Trepar Paredes).
            if (GridPathfinder.IsWalkableWorld(transform.position, obstacleTilemaps))
            {
                // EL CENTRO DE LA CELDA, NO LA POSICION EXACTA. Guardar la
                // posicion cruda era lo que dejaba el bucle vivo: entre pisar el
                // hueco y caerse hay 0.15s de gracia, asi que el ultimo cuadro
                // "a salvo" es el instante justo antes de cruzar el borde — el
                // jugador reaparecia a centimetros del pozo, mirando hacia el, y
                // el primer empujon lo devolvia adentro. Desde el juego se veia
                // como reaparecer exactamente donde te caiste.
                //
                // El centro de la celda esta a media casilla del borde por
                // definicion, venga de donde venga el jugador.
                //
                // Y SE PIDE EL CENTRO A LA MISMA GRILLA QUE USAN LOS RIELES
                // (`GridRails.CellCenter`, que mide contra el tilemap de
                // paredes) y no a la de huecos. Son dos Tilemap distintos: si
                // algun dia no comparten origen, el centro de uno cae
                // descolocado para el otro, y un jugador descolocado es
                // exactamente lo que dispara el reencuadre automatico de los
                // rieles. Reaparecer en el centro segun los huecos pero fuera
                // de centro segun los rieles seria volver a empezar el bucle
                // por otra puerta.
                lastSafePosition = GridRails.Ready
                    ? GridRails.CellCenter(transform.position)
                    : (Vector2)holesTilemap.GetCellCenterWorld(cell);
                hasSafePosition = true;
            }

            return;
        }

        // Durante la inmunidad de respawn, los huecos funcionan como suelo
        // temporal: permiten cruzar, pero no inician la caída.
        if (RespawnImmunity.IsActiveFor(health))
        {
            holeTimer = 0f;
            SetGroundShadow(false);
            return;
        }

        holeTimer += Time.deltaTime;
        if (holeTimer >= graceDuration)
        {
            StartFalling(cell);
        }
    }

    /// <summary>Última comprobación antes de dibujar. La sombra de suelo del
    /// jugador debe permanecer apagada durante toda la caída, aunque otro
    /// componente intente volver a mostrarla.</summary>
    private void LateUpdate()
    {
        if (state != State.Falling)
        {
            shadowReenableReported = false;
            return;
        }

        Transform shadow = transform.Find("Shadow");
        if (shadow != null && shadow.gameObject.activeSelf && !shadowReenableReported)
        {
            shadowReenableReported = true;
            Debug.LogWarning("HoleFallHazard: la sombra de suelo del jugador se "
                + "volvio a prender durante la caida; se ocultara antes de dibujar.", this);
        }

        HideBothShadows();
    }

    /// <summary>Tira al jugador desde afuera, sin que haya pisado un hueco.
    ///
    /// EXISTE POR LA ARANIA. Su telarania lo arrastra atravesando paredes, y
    /// puede dejarlo en el VACIO —fuera del nivel—, donde no hay celda de
    /// hueco que pisar y por lo tanto nada que dispare la caida sola. El
    /// pedido es explicito: "si es llevado al vacio afuera del mapa o en un
    /// hueco, en ese momento player se cae y el respawn en el ultimo piso
    /// seguro".
    ///
    /// Reusa la caida de siempre y por eso hereda su respawn: `lastSafePosition`
    /// solo se anota sobre piso caminable, asi que una pared atravesada nunca
    /// cuenta como lugar seguro.</summary>
    public void ForceFall()
    {
        if (state == State.Falling || holesTilemap == null) return;
        if (health != null && health.CurrentHealth <= 0) return;

        StartFalling(holesTilemap.WorldToCell(transform.position));
    }

    private void StartFalling(Vector3Int cell)
    {
        state = State.Falling;
        fallTimer = 0f;
        holeTimer = 0f;
        shadowReenableReported = false;

        // El punto de impacto NO es el centro de la celda pisada: es lo que
        // haya DEBAJO (ver `HoleFall`). Pisando la ceja de un pozo —el borde
        // de arriba, donde asoman la escalera y las vigas— apuntar a la propia
        // celda tiraba al jugador contra el ladrillo del fondo, y se veía como
        // que se caía hacia la pared en vez de adentro del agujero.
        if (!HoleFall.TryResolve(holesTilemap, cell, out holeCenter, out intoLava))
        {
            holeCenter = holesTilemap.GetCellCenterWorld(cell);
            intoLava = false;
        }

        isExitDescent = ExitHole.IsExit(cell);

        if (isExitDescent && ExitHole.HasDescent) descentTarget = ExitHole.DescentEnd;
        else descentTarget = holeCenter;

        // ====================== LA CAIDA TIENE QUE VERSE ======================
        //
        // Reporte: "player desaparece instantaneamente cuando cae a hueco (...)
        // deberia animarse poco a poco siendo mas chico mientras va girando
        // hasta tener tamanio de 0px".
        //
        // Y era literal: la ESCENA tiene `fallDuration` en 0.28 (el valor del
        // script es 1.1). Con el achique y el desvanecido corriendo sobre
        // `frac` al cuadrado, en 0.28 s el cuerpo pasa casi entero los
        // primeros dos tercios y se va en el ultimo suspiro — o sea, parpadea.
        //
        // El piso vive en el codigo y no en la escena a proposito: el valor
        // del Inspector sigue mandando para hacerla MAS larga, pero mas corta
        // que esto no se puede, porque por debajo no hay animacion que leer.
        // Un numero en la escena puede volver a bajarse sin querer; este no.
        activeFallDuration = intoLava
            ? lavaFallDuration
            : Mathf.Max(MinimumFallSeconds, fallDuration);
        activeMinScale = intoLava ? lavaMinScaleFraction : minScaleFraction;

        fallStartPos = transform.position;

        if (playerController != null) playerController.enabled = false;
        if (playerAttack != null) playerAttack.enabled = false;
        if (playerMelee != null) playerMelee.enabled = false;

        // La Sombra deja de perseguir y atacar en cuanto empieza la caída;
        // su silueta se desvanece en unas centésimas (ver
        // ShadowCloneAbility.BeginHoleFallFade).
        //
        // Se busca ACÁ y no en Awake a propósito: las dos las agrega
        // `PlayerDeathHandler.Awake` por código y a este componente lo agrega
        // PRIMERO, así que en nuestro Awake la Sombra todavía no existe.
        HideBothShadows();

        // ====================== Y LA SOMBRA DEL PISO TAMBIEN ======================
        //
        // Ojo que son DOS cosas distintas con el mismo nombre: arriba se apaga
        // la HABILIDAD Sombra (el clon que pelea), y esto es el ovalo que el
        // jugador proyecta en el suelo.
        //
        // Se quedaba dibujado mientras el jugador se hundia, o sea una sombra
        // flotando sobre un agujero — sin piso que la reciba. El Centro ya
        // resuelve esto cuando se cae (ver `EnergyCenterEffects.UpdateHoleFall`,
        // que la desvanece con el mismo comentario); faltaba hacerlo para el
        // jugador.
        //
        // Se apaga de golpe en vez de desvanecerse como la del Centro: la
        // caida del jugador dura entre dos y cuatro decimas, y en ese tiempo
        // un desvanecido no se llega a leer — lo unico que se nota es si la
        // sombra esta o no esta.
        if (rb != null) rb.velocity = Vector2.zero;
        if (bodyCollider != null) bodyCollider.enabled = false;

        // El polvo de ENTRADA sale de donde estaba parado, no de donde va a
        // caer: es lo que se levanta al pisar en falso.
        ArrowFx.Burst(fallStartPos, 10, intoLava ? new Color(0.5f, 0.2f, 0.06f) : voidDustColor,
            0.1f, 0.35f, 0.25f);
    }

    // ====================== LAS DOS SOMBRAS, Y TODOS LOS CUADROS ======================
    //
    // Reporte (L3-01): "cuando player cae en hueco, en cuanto empieza
    // animación hay que ocultar a la sombra; actualmente player cae a hueco y
    // la sombra como que intenta seguirlo caminando alrededor del hueco".
    //
    // La caída bloquea el seguimiento desde el primer instante y mantiene
    // ocultas las dos sombras durante la animación. El clon hace un fade corto;
    // el óvalo del jugador se apaga enseguida porque queda suspendido sobre el
    // hueco.
    //
    // OJO QUE SON DOS COSAS DISTINTAS CON EL MISMO NOMBRE: la HABILIDAD
    // Sombra (el clon que pelea, y que camina — que es lo que el reporte
    // describe) y el óvalo que el cuerpo proyecta en el suelo. Se apagan las
    // dos.
    internal void HideBothShadows()
    {
        if (shadowClone == null) shadowClone = GetComponent<ShadowCloneAbility>();
        if (shadowClone != null) shadowClone.BeginHoleFallFade();

        SetGroundShadow(false);
    }

    private void UpdateFalling()
    {
        // Antes de nada: que nadie la haya vuelto a prender este cuadro.
        HideBothShadows();

        fallTimer += Time.deltaTime;
        float frac = Mathf.Clamp01(fallTimer / activeFallDuration);

        // A mitad de la caída, el gato. Va acá arriba y no en `StartFalling`
        // porque el momento ES la idea: el jugador tiene que haber visto que se
        // caía. Ver `TrappedCat.TryHoleRescue` para la regla completa (una sola
        // vez por gato, y le cuesta la escolta entera).
        //
        // En LAVA esto pasa muy rápido, porque esa caída dura dos décimas
        // (`lavaFallDuration`) y el 75% de dos décimas no se alcanza a ver. Se
        // deja igual a propósito: la regla que el jugador aprende es "el gato no
        // te deja caer", y tener que recordar que en lava sí te deja sería una
        // excepción sin ningún motivo que él pueda ver. En el pozo se lee como
        // un rescate al borde; en la lava, como que te agarró antes de tocarla.
        if (catRescueEnabled && frac >= catRescueFraction && TryCatRescue()) return;

        // La ATRACCIÓN al centro usa ease-OUT (rápida de entrada, se asienta
        // al llegar) — a propósito distinta del giro/achique de abajo (esos
        // sí aceleran, ease-in): con ease-in para la posición también, casi
        // todo el recorrido real quedaba comprimido en el último tramo de la
        // animación, y mientras tanto el bamboleo (ver más abajo) dominaba
        // el resto — se sentía como que flotaba sin caer de verdad.
        float positionEased = 1f - (1f - frac) * (1f - frac);

        // BAJANDO LA ESCALERA, NO CAYENDO. Camina derecho hasta el fondo del
        // hueco mientras se hunde un poco mas en Y — y el cuerpo se va apagando
        // en el camino (ver mas abajo). Es la diferencia entre "me cai" y "me
        // meti": la caida tira al centro del pozo y gira; esto recorre la
        // escalera de punta a punta.
        //
        // Y el avance va LINEAL, no con ease-out como la caida: bajar una
        // escalera es un ritmo parejo. El ease-out se lee como algo que se
        // desploma y despues se frena.
        Vector2 pulled = isExitDescent
            ? Vector2.Lerp(fallStartPos, descentTarget + Vector2.down * DescentExtraSink, frac)
            : Vector2.Lerp(fallStartPos, holeCenter, positionEased);

        // Bamboleo errático — dos sinusoides a distinta frecuencia (mismo
        // truco que GoblinAI.HoverInPlace), pero SIEMPRE recortado a una
        // fracción de la distancia real que queda por recorrer. Sin este
        // recorte, con una caída corta (el jugador ya estaba casi en el
        // centro de la celda) el bamboleo terminaba siendo más grande que
        // la atracción en sí — se veía como que se alejaba hacia cualquier
        // lado (a veces hacia una pared cercana) en vez de caer.
        float totalDistance = Vector2.Distance(fallStartPos, holeCenter);

        // Sin bamboleo cuando se baja a propósito: el vaivén errático es lo que
        // cuenta "me estoy cayendo", y acá el jugador decidió saltar.
        float wobbleMagnitude = isExitDescent
            ? 0f
            : Mathf.Min(wobbleRadius, totalDistance * maxWobbleFractionOfDistance);
        float wobbleFalloff = 1f - positionEased;
        float wobbleX = Mathf.Sin(fallTimer * 14f) * wobbleMagnitude * wobbleFalloff;
        float wobbleY = Mathf.Sin(fallTimer * 9f + 1.7f) * wobbleMagnitude * wobbleFalloff;

        transform.position = new Vector3(pulled.x + wobbleX, pulled.y + wobbleY, transform.position.z);

        // Giro y achique SÍ aceleran (frac^2, ease-in) — mismo criterio que
        // MeteorRainAbility, para que se sienta como que cada vez "cae" con
        // más fuerza hacia el fondo.
        float spinEased = frac * frac;

        // Y sin giro, por lo mismo. El achique SÍ se queda: es lo que cuenta la
        // profundidad, y bajar hondo pasa en los dos casos.
        if (!isExitDescent)
        {
            float spinSpeed = baseSpinDegreesPerSecond * (1f + spinEased * spinAccelerationFactor);
            transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);
        }

        // Bajando no se achica: se APAGA. Achicarse cuenta que algo se aleja
        // hacia el fondo de un pozo; lo que esto tiene que contar es un cuerpo
        // que se mete debajo del piso, y eso se ve como taparse, no como
        // alejarse.
        if (!isExitDescent)
        {
            transform.localScale = Vector3.Lerp(normalScale, normalScale * activeMinScale, spinEased);
        }

        if (spriteRenderer != null)
        {
            Color c = normalColor;

            // Al bajar, el desvanecido va LINEAL y arranca enseguida: el cuerpo
            // se va tapando pareja y progresivamente, escalon por escalon. Con
            // la curva de la caida (frac al cuadrado) se queda entero casi todo
            // el recorrido y desaparece de golpe al final.
            c.a = Mathf.Lerp(normalColor.a, 0f, isExitDescent ? frac : spinEased);
            spriteRenderer.color = c;
        }

        if (fallTimer >= activeFallDuration)
        {
            HoleFall.SpawnImpact(holeCenter, intoLava);


            // A propósito NO se devuelve nada a la normal acá (escala,
            // rotación, color quedan como terminó la caída, invisible) — la
            // caída YA ES la animación de muerte completa, así que
            // PlayerDeathHandler se salta su rotar+desvanecer genérico para
            // esta causa puntual (ver el chequeo contra HoleFallHazard.
            // SourceName ahí) en vez de "revivir" al jugador un instante
            // para volver a animarlo muriendo. HandleRetryConfirmed de acá
            // abajo es quien de verdad devuelve todo a la normal, recién en
            // el próximo reintento.
            // LA BAJADA AL PISO SIGUIENTE, que es lo contrario de morirse.
            //
            // Si por lo que sea no hay puerta de salida en la escena, se deja
            // caer el `if` y el hueco se comporta como cualquier otro: mejor una
            // muerte que un jugador invisible y encogido parado para siempre en
            // el fondo de un pozo.
            if (isExitDescent)
            {
                LevelExitDoor exit = FindObjectOfType<LevelExitDoor>();
                if (exit != null)
                {
                    exit.Advance();
                    return;
                }
            }

            diedFromFall = true;

            // `ignoreInvulnerability`: caerse al pozo es una regla, no un
            // golpe (ver el mismo arreglo en `EnergyCenterEffects` y el
            // comentario de `Health.Kill`). Sin esto, un jugador invulnerable
            // —la gracia de reaparecer, la apertura de partida, un Dash— se
            // queda en el fondo del pozo invisible y encogido para siempre,
            // que es justo lo que el comentario de doce líneas más arriba dice
            // que hay que evitar.
            health.Kill(SourceName, true);
        }
    }

    /// <summary>¿Hay un gato suelto que pueda gastarse en sacarme de acá?</summary>
    private bool TryCatRescue()
    {
        // SE PREGUNTA A TODOS LOS GATOS, NO SOLO AL DE LA ESCOLTA.
        //
        // `ActiveEscort` es UN estatico: con dos gatos sueltos apunta al ultimo
        // que se libero, y el otro —igual de presente, igual de flotando al
        // lado del jugador— no se le preguntaba nunca. O sea que tener dos
        // gatos podia salvarte MENOS que tener uno, que es exactamente al reves
        // de lo que el jugador espera de haber rescatado a dos.
        //
        // Se prueba primero el de la escolta porque es el que el jugador
        // identifica como "su" gato, y recien despues los demas.
        TrappedCat escort = TrappedCat.ActiveEscort;

        if (escort != null && escort.TryHoleRescue(transform.position))
        {
            RecoverFromFall();
            return true;
        }

        TrappedCat[] all = FindObjectsOfType<TrappedCat>();

        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null || all[i] == escort) continue;
            if (!all[i].TryHoleRescue(transform.position)) continue;

            RecoverFromFall();
            return true;
        }

        return false;
    }

    /// <summary>Deshace la caída. El rescate y reintento van a piso firme;
    /// la inmunidad lo devuelve al centro del hueco y lo mantiene flotando.
    ///
    /// Es casi lo mismo que hace `HandleRetryConfirmed` (el reintento después de
    /// morir) y eso no es casualidad: las dos tienen que desarmar exactamente el
    /// mismo estado que armó `StartFalling`. La diferencia es que acá además hay
    /// que devolver lo que esa otra NO devuelve —el collider y los tres
    /// componentes de control— porque ahí el jugador reaparece de cero y de eso
    /// se encarga `PlayerDeathHandler`, mientras que acá nunca llegó a morir y
    /// nadie más va a venir a prenderle nada.</summary>
    private void RecoverFromFall(bool placeOnSafeGround = true)
    {
        state = State.Idle;
        fallTimer = 0f;

        SetGroundShadow(true);

        // El cronómetro de gracia también: sin esto el jugador vuelve al piso
        // con el reloj del hueco ya casi cumplido y el primer paso en falso lo
        // mata sin darle los 0.15s de siempre.
        holeTimer = 0f;

        transform.localScale = normalScale;
        transform.rotation = Quaternion.identity;
        if (spriteRenderer != null) spriteRenderer.color = normalColor;

        // Los rescates van a piso firme para evitar el bucle de caída. La
        // inmunidad conserva el centro del hueco para que pueda salir por sus
        // propios medios mientras el escudo siga activo.
        if (placeOnSafeGround)
        {
            PlaceOnSafeGround();
        }
        else
        {
            transform.position = new Vector3(holeCenter.x, holeCenter.y,
                transform.position.z);
        }

        if (rb != null) rb.velocity = Vector2.zero;
        if (bodyCollider != null) bodyCollider.enabled = true;
        if (playerController != null) playerController.enabled = true;
        if (playerAttack != null) playerAttack.enabled = true;
        if (playerMelee != null) playerMelee.enabled = true;
        if (shadowClone != null)
        {
            shadowClone.RestoreAfterHoleFall();
            shadowClone.enabled = true;
        }

        // El polvo de la llegada sale de donde quedó parado: es lo que levanta
        // al ser depositado de vuelta en el borde.
        if (placeOnSafeGround)
            ArrowFx.Burst(transform.position, 12, voidDustColor, 0.1f, 0.3f, 0.3f);
    }

    /// <summary>Deja al jugador parado en piso del que no se va a caer solo.
    ///
    /// LAS DOS FORMAS DE VOLVER DE UN HUECO PASAN POR ACA —el reintento despues
    /// de morir y el rescate del gato— y antes no: el rescate del gato buscaba
    /// "la celda caminable mas cercana" DESDE EL FONDO DEL POZO, que es
    /// justamente lo que el comentario de `lastSafePosition` explica que no
    /// funciona. Con un hueco grande, la mas cercana al centro del pozo puede
    /// quedar del otro lado del borde por el que te caiste.
    ///
    /// El orden es: primero el lugar donde el jugador YA estaba parado sin
    /// caerse, y recien si ese dejo de servir —otro nivel, una Barricada nueva
    /// encima— se busca el mas cercano.</summary>
    private void PlaceOnSafeGround()
    {
        if (hasSafePosition && IsSafeGround(lastSafePosition))
        {
            transform.position = new Vector3(lastSafePosition.x, lastSafePosition.y, transform.position.z);
            return;
        }

        // La red de siempre. Devuelve centros de celda, asi que tampoco deja a
        // nadie apoyado en el borde.
        Vector2 rescued = GridPathfinder.FindNearestWalkable(transform.position, obstacleTilemaps, 8);
        transform.position = new Vector3(rescued.x, rescued.y, transform.position.z);
    }

    /// <summary>Si en esa posicion se puede estar parado sin caerse. Se mira el
    /// hueco APARTE aunque `obstacleTilemaps` ya lo incluya, porque el que
    /// decide si se cae es el mismo chequeo que usa `Update` — y los dos tienen
    /// que estar de acuerdo o el jugador aterriza en un lugar que una funcion
    /// llama seguro y la otra llama pozo.</summary>
    private bool IsSafeGround(Vector2 world)
    {
        if (holesTilemap != null && holesTilemap.GetTile(holesTilemap.WorldToCell(world)) != null)
        {
            return false;
        }

        return GridPathfinder.IsWalkableWorld(world, obstacleTilemaps);
    }

    /// <summary>Prende o apaga el ovalo de sombra del jugador.
    ///
    /// Se busca por nombre cada vez y no se guarda en un campo: es el mismo
    /// hijo "Shadow" que ya busca asi `PlayerDeathHandler`, y hacerlo igual
    /// evita que una de las dos clases tenga una referencia vieja si alguien
    /// rearma la jerarquia.</summary>
    private void SetGroundShadow(bool on)
    {
        Transform shadow = transform.Find("Shadow");
        if (shadow != null) shadow.gameObject.SetActive(on);
    }

    private void HandleRetryConfirmed(int round)
    {
        state = State.Idle;
        holeTimer = 0f;
        fallTimer = 0f;

        SetGroundShadow(true);

        transform.localScale = normalScale;
        transform.rotation = Quaternion.identity;
        if (spriteRenderer != null) spriteRenderer.color = normalColor;

        // La Sombra vuelve con el jugador. `PlayerDeathHandler` también la
        // prende en su propio reintento, pero se hace igual acá: lo que la
        // apagó fue la caída, así que es la caída la que tiene que
        // devolverla, sin depender de quién más esté escuchando.
        if (shadowClone != null)
        {
            shadowClone.RestoreAfterHoleFall();
            shadowClone.enabled = true;
        }

        // DE VUELTA A DONDE ESTABA PARADO ANTES DE CAER. Ver el comentario de
        // `lastSafePosition`: es lo que corta el bucle de reaparecer al lado del
        // pozo y volver a caerse.
        //
        // Se hace tambien cuando NO murio en un hueco: la caida es lo unico que
        // mueve al jugador al morir, pero reaparecer encima de un pozo por
        // cualquier otro motivo termina igual de mal, y `PlaceOnSafeGround` ya
        // sabe no tocar nada si donde esta parado esta bien.
        if (diedFromFall) PlaceOnSafeGround();
        else if (!IsSafeGround(transform.position)) PlaceOnSafeGround();

        diedFromFall = false;
    }
}
