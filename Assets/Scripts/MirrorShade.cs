using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// Tu reflejo, suelto. Lo que sale de un espejo roto.
///
/// ====================== NO SE PUEDE MATAR, Y ESO ES EL PUNTO ======================
///
/// La respuesta correcta no es pelear —no hay forma— sino huir y PAGAR: el
/// reflejo vive exactamente mientras su espejo siga roto, y se va en el
/// instante en que lo reparas.
///
/// NO LLEVA `Health`, que es la forma más limpia de ser inmortal en este
/// proyecto: todo lo que daña pregunta por `Health` antes de pegar (ver
/// `EnemyTargeting`), así que sin ese componente no hay nada que golpear.
///
/// ====================== PELEA COMO VOS, NO COMO UN BICHO ======================
///
/// Rediseño pedido: el reflejo ya no es un perseguidor de contacto. ES UN
/// JUGADOR OSCURO — te tira flechazos de lejos y dagazos de cerca, con
/// cooldowns propios, como peleás vos. Dos armas y una regla de distancia:
/// cerca saca la daga, lejos tensa el arco. El flechazo viaja de verdad (un
/// proyectil que las paredes frenan), así que cubrirse detrás de un muro
/// FUNCIONA — contra tu reflejo se pelea con las mismas reglas que él usa.
///
/// ====================== Y CAMINA COMO VOS ======================
///
/// Al 42% de tu velocidad (30% menos que su ritmo anterior) y SIN ATRAVESAR
/// PAREDES: cada paso se valida contra los mismos tilemaps que frenan a todo
/// el mundo, con el deslizamiento por ejes de siempre para doblar esquinas.
/// Un fantasma que cruza muros no se lee como "tu reflejo", se lee como un
/// bug — y encima vuelve inútil la única defensa que el jugador tiene.
///
/// Se dibuja con el sprite del jugador teñido de violeta —el color de las
/// Grietas— y copia su escala cada cuadro, igual que la Sombra aliada.
/// </summary>
public class MirrorShade : MonoBehaviour
{
    /// <summary>Qué tan rápido camina, como fracción de la velocidad del
    /// jugador. 0.42 equivale a caminar un 30% más lento que el 0.6 anterior.</summary>
    private const float SpeedFactor = 0.42f;

    /// <summary>A cuántas celdas del jugador nace cuando el espejo quedó
    /// demasiado cerca. Menos que la media pantalla (la cámara ve 8 celdas de
    /// alto): lejos para no cobrar de entrada, cerca para que se VEA nacer.</summary>
    private const float SpawnDistance = 5.5f;

    /// <summary>Si el espejo ya está al menos así de lejos, el reflejo nace en
    /// el espejo mismo — que es de donde tiene sentido que salga.</summary>
    private const float FarEnough = 4f;

    // ---- las dos armas (knobs de balance) ----

    /// <summary>La daga: de cerca, seca.</summary>
    private const float DaggerRange = 1.15f;
    private const float DaggerCooldown = 1.0f;
    private const int DaggerDamage = 5;

    /// <summary>El arco: con un proyectil que viaja y que las paredes frenan.
    ///
    /// SIN DISTANCIA MINIMA (L3-09). La tenía —1.6, justo por encima del
    /// alcance de la daga— para que el reflejo no disparara a bocajarro en
    /// vez de apuñalar. Esa razón se cayó cuando las dos armas pasaron a
    /// poder salir juntas: ahora a bocajarro hace LAS DOS.
    ///
    /// Y además dejaba una banda muerta entre 1.15 y 1.6 donde el reflejo no
    /// hacía absolutamente nada: la daga ya no llegaba y el arco todavía no
    /// empezaba. Parado ahí, el jugador peleaba contra una estatua.</summary>
    private const float BowMaxRange = 8f;
    private const float BowCooldown = 1.8f;
    private const int ArrowDamage = 4;
    private const float ArrowSpeed = 9f;

    /// <summary>Llegado a esta distancia deja de acercarse: es un arquero, no
    /// un perro. Más cerca solo si el jugador se lo busca.</summary>
    private const float HoldDistance = 2.2f;

    private static readonly Color Silhouette = new Color(0.20f, 0.06f, 0.26f, 0.88f);

    private BreakableMirror owner;

    private Transform player;
    private Health playerHealth;
    private SpriteRenderer sprite;
    private SpriteRenderer playerSprite;

    private Tilemap[] obstacles;

    private float daggerTimer;
    private float bowTimer;

    // ====================== TARDA EN DARSE CUENTA ======================
    //
    // Persiguiendo la posicion del jugador cuadro a cuadro, el reflejo se
    // movia EXACTAMENTE cuando el jugador se movia: arrancaba, frenaba y
    // doblaba en el mismo instante, y eso no se lee como una criatura que te
    // sigue — se lee como un objeto atado a tus controles. El de la habilidad
    // SI debe hacer eso (es tuyo, lo manejas vos); este no, y por eso la
    // diferencia se notaba tanto.
    //
    // La solucion es memoria vieja: el reflejo camina hacia donde CREE que
    // estas, y recien cada tanto levanta la vista y se entera de donde estas
    // de verdad. Mientras tanto va al lugar equivocado, llega, se queda
    // quieto un momento y vuelve a arrancar cuando se da cuenta. Ese
    // arranque-frenada desfasado es todo el efecto.
    private Vector2 believedPlayerAt;
    private float noticeTimer;

    // ====================== CAMINA POR EL PISO, NO CONTRA LA PARED ======================
    //
    // Antes esto perseguía en línea recta y, si el paso caía en pared,
    // probaba cada eje por separado. Eso alcanza para rozar una pared de
    // frente, y NO alcanza para nada más: en cuanto hay una esquina en L, un
    // pasillo que dobla o un cuarto con la puerta del otro lado, los dos ejes
    // dan contra piedra y el reflejo se queda vibrando contra el muro
    // empujando hacia donde estás, para siempre. Era literalmente "quiere
    // atravesar la pared".
    //
    // El deslizamiento por ejes NO ES pathfinding y no se puede arreglar
    // subiéndole el ingenio: no sabe que para acercarse a veces hay que
    // ALEJARSE primero, que es lo que resuelve una esquina. Eso solo lo sabe
    // una búsqueda sobre la grilla, y el proyecto ya tiene la suya —
    // `GridPathfinder`, la misma que usan los goblins. Usarla también arregla
    // de arranque el caso del reflejo metido dentro de un muro: A* empieza
    // desde la celda caminable más cercana y el primer paso lo saca de ahí.
    private List<Vector2> path;
    private int pathIndex;
    private bool needsRepath = true;

    // ====================== EL QUE TE HABLA ======================
    //
    // EL DEL ESPEJO ROTO, siempre (ver `MirrorShadePhrases` para el porqué
    // del tono): dura hasta que pagas la reparación y sus frases son la
    // única forma que tiene el juego de explicarte esa salida.
    //
    // Y EL DEL REFLEJO, el tres por ciento de las veces (ver
    // `MirrorReflectionPhrases`). Ese dura segundos y pueden ser varios a la
    // vez, así que si todos comentaran serían tres globos encima de la pelea
    // y el jugador aprendería a no mirarlos — que es exactamente perder el
    // canal. A tres por ciento pasa lo contrario: la frase es un hallazgo.
    //
    // Dice UNA y se calla. No hay conversación: ya está hecho, y lo único
    // accionable —no pasar frente a un espejo con la Sombra prendida— entra
    // en una sola línea.
    private OverlaySpeechBubble bubble;
    private float speakTimer;
    private float bubbleLeft;
    private bool introductionSequence;
    private int introductionIndex;

    /// <summary>La única frase de un reflejo temporal, o null si a éste no le
    /// tocó hablar (lo normal). Se vacía al decirla.</summary>
    private string reflectionLine;

    /// <summary>Hasta dónde se molesta en hablar. Más lejos el globo cae
    /// fuera de la pantalla y la frase se gasta en el vacío — y como el
    /// silencio entre frases es largo, gastar una así cuesta medio minuto.
    /// La cámara ve unas ocho celdas de alto; con diez hay margen.</summary>
    private const float TalkRange = 10f;

    // ====================== YA NO COBRA ÉL ======================
    //
    // Tuvo un botón que cobraba la reparación entera de un clic. Se fue junto
    // con el del espejo: ahora se paga tocando los pedazos del cristal roto
    // en la pantalla (ver `MirrorShardGrid`), moneda por moneda.
    //
    // Lo que el reflejo conserva es lo que siempre fue suyo: perseguirte y
    // pedirte que lo arregles (ver `MirrorShadePhrases`). Cuando terminás de
    // pagar, se va hundiéndose igual que antes.
    private bool leavingPaid;

    /// <summary>Qué tan cerca hay que estar de un punto del camino para darlo
    /// por pasado. Chico contra el tamaño de la celda: más grande hace que
    /// corte las esquinas y vuelva a rozar las paredes.</summary>
    private const float WaypointReached = 0.12f;

    /// <summary>Cuanto tarda en darse cuenta de que te moviste.
    ///
    /// SORTEADO cada vez y no fijo: con un intervalo constante el tironeo
    /// cae siempre en el mismo ritmo y el ojo lo lee como una animacion en
    /// bucle. Sorteado parece que a veces esta mas atento que otras.
    ///
    /// EL RANGO ESTA MEDIDO, no elegido (ver `Tools/sim_reflejos.py`). Lo que
    /// se midio es cuantos grados se desvia el reflejo del rumbo directo
    /// hacia el jugador, que es lo que de verdad se VE:
    ///
    ///     0.35-1.1 s -> 16 grados   (apenas se nota)
    ///     0.60-1.8 s -> 27 grados   <- este
    ///     1.00-2.6 s -> 36 grados   (ya parece que te perdio)
    ///
    /// Hizo falta medirlo porque la intuicion fallaba por mucho: el reflejo
    /// mira desde dos o tres celdas de distancia, y desde ahi un atraso que
    /// parece enorme en segundos se traduce en un desvio chico en pantalla.
    /// Con el primer rango que puse, el efecto practicamente no existia.
    private const float NoticeMin = 0.6f;
    private const float NoticeMax = 1.8f;

    // ====================== TODOS LOS REFLEJOS SALEN BUGUEADOS ======================
    //
    // La corrupcion —estatica blanca, cuadraditos, parpadeo y temblor (ver
    // `ShadowJamEffect`)— la llevan LOS DOS, venga del cristal roto o de
    // pasar enfrente con la Sombra encendida. Es la marca de la familia: lo
    // que sale de un espejo siempre vuelve mal escrito.
    //
    // LO QUE LOS SEPARA ES EL RELOJ, no el aspecto, y por eso son dos
    // banderas y no una. Confundirlas era facil y rompia las dos cosas a la
    // vez: el reflejo del espejo roto se moriria solo (cuando debe vivir
    // hasta que pagues) y el otro se quedaria para siempre.
    //
    //  - `timed`: se va solo cuando se le acaba la cuerda. Solo el del
    //    reflejo. El del cristal roto vive mientras el espejo siga roto.
    //  - La pausa de `MaterializeSeconds` la llevan los dos: el de la Sombra
    //    la necesita porque nace encima tuyo y sin ella el primer dagazo
    //    llegaria antes de que se vea que aparecio algo; al del espejo roto,
    //    que nace lejos, no le cuesta nada y le da el mismo nacimiento.
    private bool timed;
    private float lifeLeft;
    private ShadowJamEffect jamEffect;
    private float materializeLeft;
    private float glitchAmount = 1f;
    private float glitchDrift;

    /// <summary>Lo que tarda en poder atacar desde que nace.</summary>
    private const float MaterializeSeconds = 0.9f;

    // ====================== LO QUE EL ESPEJO LE ROBO A TU SOMBRA ======================
    //
    // De 0 a 1, donde 1 es "se llevo tu Sombra entera" (ver `ShadowSiphon`).
    // No es un adorno: es lo que decide cuanto pega y cuan grande es, y es lo
    // mismo que a tu Sombra le falta en este momento. Cuando este reflejo se
    // deshace, vuelve.
    //
    // SOLO LO LLEVA EL DEL REFLEJO, el `timed`. El del cristal roto no robo
    // nada —sale de romper el espejo, no de pararse enfrente— y sigue pegando
    // exactamente lo de siempre; ver `DamageFactor`.
    private float stolenEnergy;
    private bool energyReleased;

    /// <summary>El espejo le pasa otro poco. Pedido: mientras el jugador siga
    /// parado donde se refleja, el espejo le sigue chupando A ESTE MISMO, que
    /// es lo que lo vuelve cada vez mas peligroso en vez de llenar el cuarto de
    /// reflejos flojos.</summary>
    public void Feed(float energy)
    {
        stolenEnergy = Mathf.Clamp01(stolenEnergy + energy);
    }

    /// <summary>Cuanto pega, como fraccion de lo que pegaba antes.
    ///
    /// El del cristal roto queda en 1 exacto: su daño nunca salio de ninguna
    /// Sombra, asi que atarlo a esta cuenta habria sido bajarle el daño de 5 a
    /// 3 de callado, en una criatura que ni siquiera participa de la
    /// mecanica.</summary>
    private float DamageFactor => timed
        ? ShadowSiphon.ShadeDamageFactor(stolenEnergy)
        : 1f;

    /// <summary>Devuelve lo robado. Es idempotente y lo llaman los tres
    /// finales, porque esta energia NO PUEDE QUEDAR EN EL LIMBO: lo que este
    /// reflejo tenga encima es exactamente lo que a la Sombra del jugador le
    /// falta, y un camino de salida que se olvide de devolver deja la Sombra
    /// achicada para siempre sin nada en pantalla que lo explique.
    ///
    /// `explode` separa las muertes de verdad del desarme: al cambiar de nivel
    /// los reflejos se destruyen en masa (ver `MirrorReflectionShades.Reset`) y
    /// soltar particulas ahi las dejaria volando hacia la Sombra en un cuarto
    /// que ya no es el mismo.</summary>
    private void ReleaseStolen(bool explode)
    {
        if (energyReleased) return;

        energyReleased = true;
        if (stolenEnergy <= 0f) return;

        if (explode)
        {
            // "Explota y las particulas que antes robo vuelven a la sombra":
            // el estallido morado es el reflejo deshaciendose, y lo que sale de
            // ahi es la energia volviendo a su dueño.
            ArrowFx.Blast(transform.position, 18, ShadowSiphon.VoidPurple,
                0.11f, 0.45f, 3f, false);
            ShadowSiphon.GiveBack(transform.position, stolenEnergy);
        }

        ShadowSiphon.Return(stolenEnergy);
        stolenEnergy = 0f;
    }

    public static MirrorShade Spawn(Vector2 mirrorAt, BreakableMirror mirror)
    {
        GameObject obj = new GameObject("ReflejoDelEspejo");
        obj.transform.position = ChooseSpawnPoint(mirrorAt);

        MirrorShade shade = obj.AddComponent<MirrorShade>();
        shade.owner = mirror;
        shade.introductionSequence = MirrorShadePhrases.ClaimIntroductionSequence();
        shade.materializeLeft = MaterializeSeconds;
        shade.Build();

        return shade;
    }

    /// <summary>El reflejo que devuelve el cristal cuando pasas enfrente con
    /// la Sombra prendida: bugueado, hostil y con fecha de vencimiento.
    ///
    /// Nace EXACTAMENTE donde se le diga (la posicion de tu Sombra, ver
    /// `MirrorReflectionShades.TryTrigger`) y no busca un punto propio: todo
    /// el sentido de este es que salga de tu Sombra y se vaya despegando
    /// sola, asi que moverlo "a un lugar mejor" romperia lo unico que
    /// cuenta de donde vino.</summary>
    public static MirrorShade SpawnGlitched(Vector2 at, float lifetime, float stolen)
    {
        GameObject obj = new GameObject("ReflejoBugueado");
        obj.transform.position = new Vector3(at.x, at.y, 0f);

        MirrorShade shade = obj.AddComponent<MirrorShade>();
        shade.timed = true;
        shade.stolenEnergy = Mathf.Clamp01(stolen);
        shade.lifeLeft = Mathf.Max(0.5f, lifetime);
        shade.materializeLeft = MaterializeSeconds;

        // El tres por ciento se tira ACA, al nacer, y no cada cuadro: así
        // cada reflejo es una tirada y no una lotería que se repite mientras
        // viva. La diferencia importa — sorteando por cuadro, uno que dure
        // seis segundos hablaría casi seguro.
        shade.reflectionLine = MirrorReflectionPhrases.TryClaim();

        shade.Build();

        return shade;
    }

    /// <summary>La celda caminable que mira al espejo.
    ///
    /// ====================== EL ARREGLO DEL REFLEJO ATASCADO ======================
    ///
    /// El espejo CUELGA DE UN MURO, asi que su posicion ES una celda de
    /// pared. Nacer ahi dejaba al reflejo metido dentro del muro y sin salida:
    /// cada paso se valida contra los mismos tilemaps (ver `Chase`), y desde
    /// adentro de la pared el primer paso tambien cae en pared, asi que el
    /// deslizamiento por ejes fallaba y se quedaba vibrando contra el ladrillo
    /// para siempre.
    ///
    /// La celda de ABAJO se prueba primero porque es la que el generador
    /// garantiza: los espejos se cuelgan de un muro que tiene piso abierto
    /// justo debajo (ver `ProceduralLevelGenerator.TryFindMirrorWall`), que es
    /// el lugar desde donde el jugador lo repara. Igual se prueban los cuatro
    /// costados, para que un espejo puesto a mano en la escena tampoco
    /// atasque a nadie.</summary>
    public static Vector2 FrontOf(Vector2 mirrorAt)
    {
        Tilemap[] maps = FindObstacleTilemaps();
        Tilemap grid = maps.Length > 0 ? maps[0] : null;

        if (grid == null) return mirrorAt + Vector2.down;

        Vector3Int cell = grid.WorldToCell(mirrorAt);

        Vector3Int[] around =
        {
            new Vector3Int(0, -1, 0),
            new Vector3Int(-1, 0, 0),
            new Vector3Int(1, 0, 0),
            new Vector3Int(0, 1, 0),
        };

        for (int i = 0; i < around.Length; i++)
        {
            Vector2 candidate = grid.GetCellCenterWorld(cell + around[i]);
            if (GridPathfinder.IsWalkableWorld(candidate, maps)) return candidate;
        }

        return mirrorAt + Vector2.down;
    }

    /// <summary>Si ya está yéndose. Lo mira el espejo para no despedirlo dos
    /// veces cuando el pago vino del propio reflejo.</summary>
    public bool IsLeaving => leaving;

    private bool leaving;

    /// <summary>Se desvanece y se hunde fuera de la pantalla, y recién
    /// entonces el espejo se repara.
    ///
    /// ====================== HACIA ABAJO, NO HACIA ARRIBA ======================
    ///
    /// Pedido así, y la diferencia cuenta algo. Lo que sube se lee como algo
    /// que asciende o se libera —es la salida del gato de reaparición—; esto
    /// es un reflejo volviendo adentro del cristal, y hacia abajo se lee como
    /// hundirse, retirarse, dejar de estar. Es lo mismo que separa a alguien
    /// que se va de alguien que desaparece.
    ///
    /// Y EL ESPEJO SE ARREGLA AL FINAL, no al pagar: el orden es la
    /// recompensa. Primero se va el que te estaba cazando, y el cristal
    /// entero es la confirmación de que se acabó.</summary>
    private void SinkAway(BreakableMirror toRepair)
    {
        if (leaving) return;

        leaving = true;

        if (bubble != null) bubble.Dismiss();

        // El efecto de corrupción se apaga: el reflejo se está yendo en paz,
        // no rompiéndose.
        if (jamEffect != null)
        {
            jamEffect.SetAmount(0f);
            jamEffect.enabled = false;
        }

        StartCoroutine(SinkRoutine(toRepair));
    }

    private System.Collections.IEnumerator SinkRoutine(BreakableMirror toRepair)
    {
        const float seconds = 1.1f;
        const float drop = 2.6f;

        Vector3 from = transform.position;
        Color tint = sprite != null ? sprite.color : Silhouette;
        float elapsed = 0f;

        while (elapsed < seconds)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / seconds);

            // Acelerando: al principio apenas se nota que baja y al final se
            // va de golpe. Bajar a velocidad constante se lee como un
            // ascensor.
            transform.position = from + Vector3.down * (drop * t * t);

            if (sprite != null)
            {
                sprite.color = new Color(tint.r, tint.g, tint.b, tint.a * (1f - t));
            }

            yield return null;
        }

        if (toRepair != null) toRepair.RepairPaid();

        Destroy(gameObject);
    }

    /// <summary>El espejo se reparó: el reflejo vuelve a su cristal.</summary>
    public void Dismiss()
    {
        ArrowFx.Burst(transform.position, 14, Silhouette, 0.11f, 0.5f, 0.7f);
        ReleaseStolen(true);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        // El globo es un objeto SUELTO, no un hijo: destruir al reflejo no se
        // lo lleva. Sin esto, pagar la reparación justo mientras habla dejaba
        // la frase flotando en el aire sin nadie que la dijera.
        //
        // (`OverlaySpeechBubble` también se cierra solo al quedarse sin
        // dueño, pero eso es su red de seguridad; lo correcto es que quien lo
        // abrió lo cierre.)
        if (bubble != null) bubble.Dismiss();

        // La red de seguridad de la energia: los finales de verdad ya la
        // devolvieron con su estallido, y esto cubre los caminos mudos (el
        // nivel que se lleva el espejo, la escena que se recarga). Sin
        // particulas, porque en esos casos no hay nada que contar.
        ReleaseStolen(false);
    }

    /// <summary>Dónde nace: en el espejo si queda lejos del jugador; si no, en
    /// un punto caminable a `SpawnDistance` celdas del jugador. Se prueban
    /// varios ángulos empezando por el lado del espejo, para que aun movido
    /// se lea que salió de ahí.</summary>
    private static Vector3 ChooseSpawnPoint(Vector2 mirrorAt)
    {
        // NUNCA el espejo mismo: esa es la celda del muro. Ver `FrontOf`.
        Vector2 front = FrontOf(mirrorAt);

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null) return front;

        Vector2 at = playerObj.transform.position;
        if (Vector2.Distance(front, at) >= FarEnough) return front;

        Tilemap[] maps = FindObstacleTilemaps();
        float baseAngle = Mathf.Atan2(front.y - at.y, front.x - at.x);

        for (int i = 0; i < 12; i++)
        {
            float swing = Mathf.Deg2Rad * 30f * ((i + 1) / 2) * (i % 2 == 0 ? 1f : -1f);
            float angle = baseAngle + swing;

            Vector2 candidate = at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * SpawnDistance;

            if (GridPathfinder.IsWalkableWorld(candidate, maps)) return candidate;
        }

        return front;
    }

    /// <summary>Los mismos tres estorbos que mira todo el que valida piso
    /// (el patrón de `EnergyCenterEarthSpikes`).</summary>
    private static Tilemap[] FindObstacleTilemaps()
    {
        GameObject walls = GameObject.Find("Tilemap");
        GameObject objects = GameObject.Find("Objects");
        GameObject holes = GameObject.Find("Tilemap - Holes");

        return new[]
        {
            walls != null ? walls.GetComponent<Tilemap>() : null,
            objects != null ? objects.GetComponent<Tilemap>() : null,
            holes != null ? holes.GetComponent<Tilemap>() : null,
        };
    }

    private void Build()
    {
        sprite = gameObject.AddComponent<SpriteRenderer>();
        sprite.color = Silhouette;

        // La corrupción, para los dos. Se engancha acá y no en cada `Spawn`
        // para que no haya forma de crear un reflejo sin ella.
        jamEffect = ShadowJamEffect.Ensure(gameObject);

        // Y se anuncia en blanco: la estática es su marca, la misma que
        // sueltan el librero y la Sombra corrompida.
        ArrowFx.Burst(transform.position, 18, BookshelfJammer.Static,
            0.1f, 0.5f, 0.7f);

        // Un escalón por encima del jugador: es un reflejo, va "delante".
        sprite.sortingOrder = 5;

        obstacles = FindObstacleTilemaps();

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null) return;

        player = playerObj.transform;
        playerHealth = playerObj.GetComponent<Health>();
        playerSprite = playerObj.GetComponent<SpriteRenderer>();

        // Arranca con el arco a medio tensar: que el primer flechazo no sea
        // instantáneo, pero tampoco regale cinco segundos de paseo.
        bowTimer = BowCooldown * 0.6f;
        daggerTimer = DaggerCooldown * 0.5f;

        // Nace sabiendo dónde estás: el atraso tiene que empezar a correr
        // desde ahí, no desde una posición inventada.
        believedPlayerAt = player.position;
        noticeTimer = Random.Range(NoticeMin, NoticeMax);

        Vector2 firstGap = reflectionLine != null
            ? MirrorReflectionPhrases.GapSeconds
            : (introductionSequence
                ? MirrorShadePhrases.IntroductionFirstGapSeconds
                : MirrorShadePhrases.FirstGapSeconds);
        speakTimer = Random.Range(firstGap.x, firstGap.y);

        ArrowFx.Burst(transform.position, 20, Silhouette, 0.13f, 0.6f, 0.9f);
    }

    private void Update()
    {
        // Sin espejo no hay reflejo: si el nivel se regeneró y se llevó el
        // espejo (o algo lo destruyó), esto no puede quedarse huérfano.
        //
        // El del reflejo NO tiene dueño a propósito: el suyo es un reloj, no
        // un cristal. Por eso se lo exime de esta regla y no de las otras dos.
        // Hundiéndose no hace nada más: la corrutina le escribe la posición
        // y el color, y cualquier otra cosa que corra se los pisaría. En
        // particular la regla de abajo lo destruiría de una, porque el espejo
        // ya soltó su referencia al pagarle.
        if (leaving) return;

        if ((!timed && owner == null) || player == null || playerSprite == null)
        {
            Destroy(gameObject);
            return;
        }

        // LA ESCALA SIEMPRE: el jugador vive escalado en la escena y un
        // reflejo con escala propia salía a la mitad (el bug del "aparece
        // diminuto").
        //
        // Y ENCIMA CRECE CON LO QUE ROBO, hasta un 30% mas. Tu Sombra se achica
        // y este se agranda: es la misma energia cambiando de dueño, dicha sin
        // numeros. Va multiplicado sobre la escala del jugador y no escrito
        // aparte, por lo mismo de siempre — el jugador vive escalado.
        //
        // Al del cristal roto esto no le hace nada: su `stolenEnergy` es cero y
        // el factor da 1 exacto.
        transform.localScale = player.localScale
            * ShadowSiphon.ShadeScaleFactor(stolenEnergy);

        // ====================== LA POSE SE CONGELA SI NO CAMINA ======================
        //
        // El otro delator del "lo estás manejando vos". Copiando tu cuadro de
        // animación TODOS los frames, el reflejo movía las piernas en el
        // mismo instante que vos — incluso parado en el lugar, mientras
        // esperaba darse cuenta de que te habías movido. El atraso de
        // `TickAwareness` no se notaba porque la animación lo desmentía.
        //
        // Copiando la pose solo mientras CAMINA, el reflejo se queda quieto
        // de verdad entre tirón y tirón. Que quede clavado a mitad de una
        // zancada es parte de lo que se busca: una copia mal hecha que se
        // traba, no un muñeco que te imita.
        //
        // VA ANTES QUE LA CORRUPCIÓN, y no es cosmético: mientras se
        // materializa, `TickCorruption` corta el cuadro. Si la copia quedara
        // después de ese corte, el reflejo sería INVISIBLE durante esos 0.9
        // segundos — justo al revés de lo que la pausa busca.
        if (sprite.sprite == null || walkedLastFrame)
        {
            sprite.sprite = playerSprite.sprite;
            sprite.flipX = !playerSprite.flipX;
        }

        if (!TickCorruption()) return;

        if (playerHealth != null && playerHealth.CurrentHealth <= 0) return;

        TickAwareness();

        // El del espejo roto siempre; el temporal solo si le tocó frase.
        if (!timed || reflectionLine != null)
        {
            TickSpeech();
        }

        Chase();
        Attack();
    }

    /// <summary>El reloj de las frases.</summary>
    private void TickSpeech()
    {
        // Las frases automáticas no deben tapar un minijuego ni el archivo
        // abierto. Se descarta el globo vigente y se conserva el reloj de la
        // siguiente frase para retomarlo al cerrar la interfaz.
        if (AbilityBookWindow.IsOpen || BookshelfArchiveWindow.IsOpen)
        {
            if (bubble != null) bubble.Dismiss();
            bubble = null;
            bubbleLeft = 0f;
            return;
        }

        // El globo se cierra solo pasado el tiempo de lectura. Se cierra con
        // su propio reloj y no con el de la siguiente frase para que el
        // silencio entre frases sea silencio DE VERDAD y no "un globo abierto
        // esperando a que lo reemplacen".
        if (bubbleLeft > 0f)
        {
            bubbleLeft -= Time.deltaTime;

            if (bubbleLeft <= 0f && bubble != null)
            {
                bubble.Dismiss();
                bubble = null;
            }
        }

        speakTimer -= Time.deltaTime;
        if (speakTimer > 0f) return;

        // SI ESTÁ LEJOS NO GASTA LA FRASE: se reintenta enseguida en vez de
        // esperar otra tanda completa. Sin esto, una frase que cae mientras
        // el jugador está al otro lado del piso se pierde y el siguiente
        // intento llega medio minuto después.
        if (Vector2.Distance(player.position, transform.position) > TalkRange)
        {
            speakTimer = 1.5f;
            return;
        }

        // Y TAMPOCO LA GASTA SI OTRO REFLEJO ESTA HABLANDO. Mismo criterio y
        // mismo reintento corto que estar lejos: la frase no se pierde, sale
        // un rato despues. Con dos espejos rotos hay dos reflejos y sus
        // relojes pueden vencer juntos (ver `MirrorShadePhrases.TurnIsFree`).
        if (!MirrorShadePhrases.TurnIsFree(this))
        {
            speakTimer = 1.5f;
            return;
        }

        Speak();
    }

    /// <summary>El espejo quedó entero: el reflejo se va en paz.</summary>
    public void LeaveInPeace()
    {
        if (leavingPaid) return;

        leavingPaid = true;
        SinkAway(null);
    }

    private void Speak()
    {
        string phrase;

        // ---- el reflejo temporal: una y nada más ----
        //
        // Se vacía ANTES de mostrarla, y eso es lo que lo calla: con la
        // frase en null, el `Update` deja de llamar a `TickSpeech` y no hay
        // ningún contador que pueda volver a dispararse.
        if (reflectionLine != null)
        {
            // SI OTRO ESTA HABLANDO, ESTE ESPERA. No se borra la frase: se
            // vuelve a intentar en el proximo tick, asi que el reflejo no se
            // queda mudo por haber coincidido una vez.
            if (!MirrorShadePhrases.TurnIsFree(this, SpeechPriority)) return;

            phrase = reflectionLine;
            reflectionLine = null;

            if (bubble != null) bubble.Dismiss();

            bubble = OverlaySpeechBubble.Show(transform, phrase, SpeechInk);
            bubbleLeft = MirrorReflectionPhrases.ReadSecondsFor(phrase);
            MirrorShadePhrases.TakeTurn(this, bubbleLeft, SpeechPriority, SilenceBubble);
            return;
        }

        if (!MirrorShadePhrases.TurnIsFree(this, SpeechPriority)) return;

        // El turno que se pide ademas del tiempo de lectura. En la
        // introduccion es el silencio hasta su frase siguiente, para que la
        // secuencia no se parta al medio; en una frase sola, nada.
        float keepTurnFor = 0f;

        if (introductionSequence && introductionIndex < MirrorShadePhrases.IntroductionCount)
        {
            phrase = MirrorShadePhrases.IntroductionAt(introductionIndex++);
            if (introductionIndex < MirrorShadePhrases.IntroductionCount)
            {
                speakTimer = Random.Range(MirrorShadePhrases.IntroductionGapSeconds.x,
                    MirrorShadePhrases.IntroductionGapSeconds.y);
                keepTurnFor = speakTimer;
            }
            else
            {
                introductionSequence = false;
                speakTimer = Random.Range(MirrorShadePhrases.GapSeconds.x,
                    MirrorShadePhrases.GapSeconds.y);
            }
        }
        else
        {
            speakTimer = Random.Range(MirrorShadePhrases.GapSeconds.x,
                MirrorShadePhrases.GapSeconds.y);
            phrase = MirrorShadePhrases.Next();
        }

        if (string.IsNullOrEmpty(phrase)) return;

        if (bubble != null) bubble.Dismiss();

        // ====================== POR ENCIMA DEL CRISTAL ROTO ======================
        //
        // Va en el globo de interfaz (`OverlaySpeechBubble`) y no en el del
        // mundo, y es la única forma de que se lea. El del mundo lo dibuja la
        // cámara, así que el efecto del espejo roto lo agarraba igual que a
        // todo lo demás: el reflejo pedía que arreglaras el cristal con el
        // mensaje borroso y corrido DETRÁS de ese mismo cristal. La frase que
        // explica la salida era la única que no se podía leer.
        //
        // En el violeta de las Grietas, no en el dorado del gato: el color
        // dice de quién es la voz antes de que se lea una sola palabra.
        bubble = OverlaySpeechBubble.Show(transform, phrase, SpeechInk);
        bubbleLeft = MirrorShadePhrases.ReadSecondsFor(phrase);
        MirrorShadePhrases.TakeTurn(this, bubbleLeft + keepTurnFor, SpeechPriority,
            SilenceBubble);
    }

    /// <summary>Quien manda cuando los dos quieren hablar.
    ///
    /// El del ESPEJO ROTO gana. Su frase es la que explica como arreglar el
    /// cristal —la unica salida de ese estado— y la del reflejo temporal es
    /// de color. Si hay que tapar una, que sea la que no hace falta leer.
    ///
    /// `timed` es lo que separa a los dos: lo pone `SpawnGlitched`, que es
    /// como nace el reflejo que sale al pasar frente a un cristal.</summary>
    private int SpeechPriority => timed ? 0 : 1;

    /// <summary>Cierra el globo porque otro reflejo con mas prioridad se
    /// quedo con el turno. Se la pasa a `MirrorShadePhrases.TakeTurn`.</summary>
    private void SilenceBubble()
    {
        if (bubble != null)
        {
            bubble.Dismiss();
            bubble = null;
        }

        bubbleLeft = 0f;
    }

    /// <summary>El violeta claro de la voz del reflejo: la familia de color
    /// de las Grietas, legible sobre el fondo oscuro del globo.</summary>
    private static readonly Color SpeechInk = new Color(0.82f, 0.66f, 1f);

    /// <summary>Levanta la vista cada tanto y se entera de dónde estás.</summary>
    private void TickAwareness()
    {
        noticeTimer -= Time.deltaTime;
        if (noticeTimer > 0f) return;

        noticeTimer = Random.Range(NoticeMin, NoticeMax);
        believedPlayerAt = player.position;

        // Darse cuenta Y recalcular el camino son EL MISMO EVENTO: lo que
        // cambia cuando se entera de dónde estás es, justamente, por dónde
        // tiene que ir. De paso, el sorteo del atraso termina siendo el
        // freno de cuántas búsquedas por segundo se piden — una cada 0.6 a
        // 1.8 segundos por reflejo, no una por cuadro.
        needsRepath = true;
    }

    /// <summary>El reloj y la animación de corrupción. Devuelve false cuando
    /// ya no debe hacer nada más este cuadro.</summary>
    private bool TickCorruption()
    {
        // El reloj, SOLO para el que lo tiene. El del espejo roto se va
        // cuando pagás la reparación, no cuando se cansa.
        if (timed)
        {
            lifeLeft -= Time.deltaTime;

            if (lifeLeft <= 0f)
            {
                // Se va como vino: deshecho, no muerto. Nadie lo mató — el
                // cristal simplemente dejó de sostener la copia.
                ArrowFx.Burst(transform.position, 16, BookshelfJammer.Static,
                    0.1f, 0.45f, 0.6f);
                ReleaseStolen(true);
                Destroy(gameObject);
                return false;
            }
        }

        // ====================== LA CORRUPCIÓN VA Y VIENE ======================
        //
        // La intensidad pasea entre media y máxima en vez de quedarse clavada
        // arriba, y es por las dos razones a la vez: una estática constante se
        // vuelve ruido de fondo que el ojo deja de registrar, y tres de estos
        // chispeando al máximo a la vez llenarían la pantalla de partículas
        // justo cuando el jugador necesita ver por dónde escapar.
        glitchDrift += Time.deltaTime * 2.7f;
        glitchAmount = 0.72f + Mathf.Sin(glitchDrift) * 0.28f;

        if (jamEffect != null) jamEffect.SetAmount(glitchAmount);

        // EL PARPADEO SE ESCRIBE ACÁ, donde ya se escribe el color — la misma
        // razón que en `ShadowCloneAbility`: hacerlo desde `ShadowJamEffect`
        // sería una carrera entre dos `LateUpdate` cuyo orden Unity no
        // garantiza, y el parpadeo se vería o no según quién escribiera
        // último.
        if (sprite != null)
        {
            Color tint = Silhouette;
            if (Random.value < glitchAmount * 0.25f) tint.a *= 0.2f;

            sprite.color = Color.Lerp(tint, BookshelfJammer.Static, glitchAmount * 0.3f);
        }

        if (materializeLeft > 0f)
        {
            materializeLeft -= Time.deltaTime;

            // Todavía armándose: se deja ver, no pega ni camina. Es el
            // instante en el que el jugador entiende que salió algo de su
            // propia Sombra.
            return false;
        }

        return true;
    }

    /// <summary>Si dio un paso el cuadro pasado. Lo mira la copia de la pose
    /// para no animarlo mientras está parado.</summary>
    private bool walkedLastFrame;

    private void Chase()
    {
        walkedLastFrame = false;

        // ====================== HACIA DÓNDE, Y HASTA DÓNDE ======================
        //
        // Son dos preguntas distintas y se contestan con datos distintos:
        //
        // - HACIA DÓNDE camina: hacia donde CREE que estás. Ahí vive el
        //   atraso, y que a veces vaya a un lugar donde ya no estás —o te
        //   pase de largo— es exactamente lo que lo hace parecer algo que te
        //   busca en vez de algo que te copia.
        //
        // - HASTA DÓNDE se acerca: hasta su distancia de tiro DE VOS. Es un
        //   arquero, y lo que un arquero mantiene es la distancia a su
        //   blanco, no a un recuerdo.
        //
        // Al principio puse las dos contra la memoria, razonando que medir el
        // plante contra el jugador real volvería a delatar que te lee en
        // vivo. Medido, es al revés: con el plante contra la memoria el
        // reflejo se queda PARADO el 40% del tiempo (plantado a dos celdas de
        // un recuerdo que suele estar detrás suyo), y parado no se le ve el
        // atraso. Contra el jugador real camina más, y caminar hacia el lado
        // equivocado es justamente lo que se nota: el desvío medio pasa de 16
        // a 27 grados con el mismo atraso.
        float distance = Vector2.Distance(player.position, transform.position);

        // Es un arquero: a distancia de tiro se planta y dispara.
        if (distance <= HoldDistance) return;

        if (needsRepath) Repath();

        // Sin camino no se mueve, y SE QUEDA ASÍ HASTA EL PRÓXIMO VISTAZO.
        //
        // Reintentar acá sería pedir un A* por cuadro: es la misma trampa que
        // ya está documentada en `GoblinAI.RecomputePathTowards` ("un goblin
        // cuyo mapa quedó sellado reintentaría la búsqueda cara CADA FRAME").
        // El atraso de `TickAwareness` sirve de reintento natural, y como
        // mucho son 1.8 segundos.
        //
        // Y queda bien además: un reflejo que no encuentra cómo llegar se
        // queda parado mirando, como si te hubiera perdido.
        if (path == null || pathIndex >= path.Count) return;

        Vector2 position = transform.position;
        Vector2 waypoint = path[pathIndex];

        // Los puntos ya pasados se consumen en el mismo cuadro: con pasos
        // grandes (el jugador compra velocidad) uno solo puede cruzar varios.
        while ((waypoint - position).sqrMagnitude <= WaypointReached * WaypointReached)
        {
            pathIndex++;
            if (pathIndex >= path.Count) return;

            waypoint = path[pathIndex];
        }

        Vector2 to = waypoint - position;
        float remaining = to.magnitude;
        if (remaining < 0.0001f) return;

        float step = Mathf.Min(PlayerSpeed() * SpeedFactor * Time.deltaTime, remaining);
        Vector2 next = position + to / remaining * step;

        walkedLastFrame = step > 0.0000001f;
        transform.position = next;
    }

    /// <summary>Pide el camino hasta donde cree que estás.</summary>
    private void Repath()
    {
        needsRepath = false;
        pathIndex = 0;

        path = GridPathfinder.FindPath(transform.position, believedPlayerAt, obstacles);
    }

    /// <summary>La velocidad del jugador AHORA, mejoras incluidas. Se le
    /// pregunta a `PlayerController` en vez de copiar un número: el jugador
    /// compra velocidad durante la partida.</summary>
    private float PlayerSpeed()
    {
        PlayerController controller = player != null ? player.GetComponent<PlayerController>() : null;

        return controller != null ? controller.WalkSpeed : 3f;
    }

    /// <summary>Las dos armas del reflejo, por distancia: daga pegado, arco
    /// lejos. Cada una con su propio cooldown, como las tuyas.</summary>
    private void Attack()
    {
        if (daggerTimer > 0f) daggerTimer -= Time.deltaTime;
        if (bowTimer > 0f) bowTimer -= Time.deltaTime;
        if (playerHealth == null) return;

        // No iniciar ataques mientras está vigente la inmunidad de respawn.
        // Se consulta también el componente dueño de la gracia para cubrir el
        // cuadro anterior a que Health.IsInvulnerable sea actualizado.
        if (playerHealth.IsInvulnerable || RespawnImmunity.IsActiveFor(playerHealth))
            return;

        float distance = Vector2.Distance(player.position, transform.position);

        // ====================== LAS DOS ARMAS, SIN TURNARSE ======================
        //
        // Pedido (L3-09): "cada ataque es independiente y puede perfectamente
        // la sombra lanzar flecha y seguido de eso un dagazo al mismo tiempo
        // porque player está cerca".
        //
        // Acá había un `return` después del dagazo, y eso convertía dos armas
        // con relojes propios en una sola que se turnaba: pegado al reflejo
        // nunca salía una flecha. Encima los rangos no se tocaban —la daga
        // llegaba a 1.15 y el arco empezaba en 1.6— así que entre esas dos
        // distancias no pasaba nada y de cerca el arco estaba apagado. De ahí
        // la impresión de que el reflejo no tenía daga: de lejos no apuñala y
        // de cerca casi no dispara.
        //
        // Los dos `if` corren ahora en el mismo cuadro. Los relojes ya eran
        // independientes y no se tocan.
        if (distance <= DaggerRange && daggerTimer <= 0f)
        {
            daggerTimer = DaggerCooldown;

            ArrowFx.Burst(Vector2.Lerp(transform.position, player.position, 0.6f),
                10, Silhouette, 0.11f, 0.3f, 0.3f);

            // EL DAÑO ES LA ENERGIA QUE TE ROBO. Ver `ShadowSiphon.ShadeDamageFactor`:
            // de 3 (te robo migajas) a 9 (se llevo tu Sombra entera). Nunca
            // cero — un enemigo que no hace daño no es un enemigo.
            int dagger = Mathf.Max(1, Mathf.RoundToInt(DaggerDamage * DamageFactor));

            playerHealth.TakeDamage(dagger, transform.position,
                "La daga de tu reflejo", sprite != null ? sprite.sprite : null);
        }

        // El arco llega desde cero: ver `BowMaxRange`.
        if (distance <= BowMaxRange && bowTimer <= 0f)
        {
            bowTimer = BowCooldown;

            // El flechazo se lleva el daño CALCULADO AL SALIR, no una
            // referencia al reflejo: la flecha viaja sola y puede llegar cuando
            // el que la tiro ya se deshizo (y devolvio su energia). Con el daño
            // resuelto al disparar, el flechazo pega lo que valia cuando se
            // disparo, que es lo que el jugador vio.
            ShadeArrow.Spawn(transform.position, player.position, obstacles,
                Mathf.Max(1, Mathf.RoundToInt(ArrowDamage * DamageFactor)));
        }
    }

    // ================================================== la flecha oscura

    /// <summary>El flechazo del reflejo: un dardo violeta que viaja recto
    /// hacia donde ESTABAS al disparar (como una flecha de verdad, se
    /// esquiva moviéndose) y que las paredes frenan — cubrirse funciona.</summary>
    private class ShadeArrow : MonoBehaviour
    {
        private Vector2 direction;
        private Tilemap[] obstacles;
        private Health playerHealth;
        private Transform playerTransform;
        private float traveled;

        private int damage = ArrowDamage;

        public static void Spawn(Vector2 from, Vector2 toward, Tilemap[] maps, int damage)
        {
            GameObject obj = new GameObject("FlechaDelReflejo");
            obj.transform.position = from;

            SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = ArrowSprite();
            renderer.sortingOrder = 6;

            Vector2 dir = (toward - from).normalized;
            obj.transform.rotation = Quaternion.Euler(0f, 0f,
                Vector2.SignedAngle(Vector2.up, dir));

            ShadeArrow arrow = obj.AddComponent<ShadeArrow>();
            arrow.direction = dir;
            arrow.obstacles = maps;
            arrow.damage = Mathf.Max(1, damage);

            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null)
            {
                arrow.playerTransform = playerObj.transform;
                arrow.playerHealth = playerObj.GetComponent<Health>();
            }
        }

        private void Update()
        {
            float step = ArrowSpeed * Time.deltaTime;
            Vector2 next = (Vector2)transform.position + direction * step;

            // La pared frena el flechazo: la defensa del jugador es real.
            if (!GridPathfinder.IsWalkableWorld(next, obstacles))
            {
                ArrowFx.Burst(transform.position, 6, Silhouette, 0.09f, 0.3f, 0.2f);
                Destroy(gameObject);
                return;
            }

            transform.position = next;
            traveled += step;

            if (traveled > BowMaxRange + 2f)
            {
                Destroy(gameObject);
                return;
            }

            if (playerTransform == null || playerHealth == null) return;
            if (playerHealth.CurrentHealth <= 0) return;

            if (((Vector2)playerTransform.position - next).sqrMagnitude > 0.25f) return;

            if (playerHealth.IsInvulnerable || RespawnImmunity.IsActiveFor(playerHealth))
            {
                ArrowFx.Burst(transform.position, 5, Silhouette, 0.08f, 0.25f, 0.15f);
                Destroy(gameObject);
                return;
            }

            playerHealth.TakeDamage(damage, transform.position,
                "La flecha de tu reflejo", null);
            Destroy(gameObject);
        }

        private static Sprite arrowSprite;

        /// <summary>Un dardo de 3x9 apuntando hacia arriba (la rotación hace
        /// el resto): asta violeta y punta clara, legible aun chiquito.</summary>
        private static Sprite ArrowSprite()
        {
            if (arrowSprite != null) return arrowSprite;

            const int w = 3;
            const int h = 9;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color shaft = new Color(0.36f, 0.16f, 0.46f);
            Color tip = new Color(0.78f, 0.6f, 0.95f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = clear;
                    if (x == 1) c = y >= h - 3 ? tip : shaft;
                    if (y == h - 1 && x != 1) c = clear;
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            arrowSprite = Sprite.Create(tex, new Rect(0, 0, w, h),
                new Vector2(0.5f, 0.5f), 18f);

            return arrowSprite;
        }
    }
}
