using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// La parvada: una tanda de vampiros que la Grieta escupe uno atras del otro,
/// todos hacia donde estaba el jugador.
///
/// ====================== POR QUE VA POR AFUERA ======================
///
/// No entra en `RiftAttackController` —el enum de las seis tormentas— y no es
/// por comodidad: ese controlador dispara CUANDO LE PEGAN a la Grieta
/// (`HandleDamaged`), y lo que se pidio para este ataque es exactamente lo
/// contrario, que salga solo, "independientemente de si el jugador la esta
/// atacando". Meterlo ahi habria significado o torcerle el disparador al
/// controlador —cambiando de paso los otros seis ataques— o agregarle una
/// excepcion para este. Un reloj propio al lado no le toca nada a nadie.
///
/// Igual implementa `IRiftAttack`, que no cuesta nada y deja la puerta abierta
/// por si algun dia se quiere meter en la ruleta.
///
/// ====================== LAS TRES GRIETAS, SUELTAS ======================
///
/// Cada Grieta tiene su propio `RiftVampireFlockSpawner` con su propio reloj, y
/// NADIE PREGUNTA SI OTRA ESTA ATACANDO. No hay registro global, no hay
/// semaforo, no hay una lista de parvadas vivas: si las tres sortean el mismo
/// momento, salen las tres. Que se crucen es algo que puede pasar, no algo que
/// se busca ni que se impide.
///
/// ====================== LA VARIABILIDAD ======================
///
/// Se sortea todo lo que se puede sortear sin romper la lectura del ataque:
/// cuantos, que tan grandes, que tan rapido, cada cuanto sale el siguiente, y
/// con que forma. La direccion NO se sortea — es la unica cosa que el jugador
/// tiene que poder leer para esquivar, asi que la parvada entera apunta al
/// mismo lado y lo que varia es como se abre alrededor de esa linea.
///
/// Esa es la diferencia entre "dificil de esquivar" e "imposible": el ancho de
/// la formacion cambia cuanto hay que correrse, pero correrse SIEMPRE alcanza.
/// </summary>
public class RiftVampireFlock : MonoBehaviour, IRiftAttack
{
    // ------------------------------------------------------ cuantos y como

    /// <summary>Cuantos vampiros trae la parvada.</summary>
    /// <summary>Cuantos salen por parvada.
    ///
    /// x1.5 SOBRE LOS 5-12 DE ANTES, que es lo que se pidio: 8-18. Redondeado
    /// hacia arriba en los dos extremos (7.5 -> 8 y 18 justo), porque el piso
    /// es el que decide si una parvada se lee como parvada: con cinco se veian
    /// cinco bichos, con ocho ya se lee un monton.</summary>
    private static readonly Vector2Int CountRange = new Vector2Int(8, 18);

    /// <summary>El tamanio de cada uno, como multiplicador. Se sortea UNO por
    /// parvada y despues cada vampiro se corre un poquito de ahi: una bandada
    /// de bichos del mismo tamanio se lee como un patron, y una donde cada uno
    /// mide cualquier cosa se lee como un error.</summary>
    private static readonly Vector2 FlockScaleRange = new Vector2(0.7f, 1.25f);
    private static readonly Vector2 ScaleJitter = new Vector2(0.88f, 1.12f);

    /// <summary>Igual con la velocidad: una base por parvada y una variacion
    /// chica por vampiro. Lo que la hace sentir coordinada es que todos van a
    /// una velocidad PARECIDA; lo que evita que se vea mecanica es que no sea
    /// la misma.
    ///
    /// RAPIDO DESDE EL PRIMER CUADRO, sin arranque. A 3-6 la parvada se veia
    /// pasear: el jugador la miraba venir, caminaba al costado y listo, y el
    /// ataque no tenia ningun momento. A 9-15 —mas rapido que una flecha a
    /// media carga— la erupcion sale disparada del portal y hay que reaccionar.
    /// La velocidad se le pone al nacer y no se toca mas, asi que no hay
    /// aceleracion que disimule: salen ya lanzados.</summary>
    private static readonly Vector2 FlockSpeedRange = new Vector2(9f, 15f);
    private static readonly Vector2 SpeedJitter = new Vector2(0.85f, 1.15f);

    /// <summary>Cuanto tarda en salir el siguiente. Es la separacion a lo
    /// largo de la linea: con la velocidad, decide que tan estirada queda la
    /// fila.
    ///
    /// CASI JUNTOS. Con 0.08-0.3 los doce tardaban hasta tres segundos y medio
    /// en terminar de salir, asi que la parvada no se leia como una erupcion
    /// sino como una fila india saliendo de a uno. Entre 0.02 y 0.08, los doce
    /// estan afuera en menos de un segundo y lo que se ve es al portal
    /// reventar.</summary>
    private static readonly Vector2 SpacingRange = new Vector2(0.02f, 0.08f);

    /// <summary>Cuanto se abre la formacion a los costados de la linea de
    /// ataque, en unidades de mundo.
    ///
    /// Se achico junto con la llegada del anillo: entre los dos deciden cuanto
    /// hay que correrse para esquivar, y antes el ancho total lo ponia este
    /// solo. Ver `SpawnRingRange`.</summary>
    private static readonly Vector2 SpreadRange = new Vector2(0.25f, 1f);

    /// <summary>A que distancia del centro de la Grieta nacen.
    ///
    /// NACEN EN UN ANILLO, TODO ALREDEDOR DEL PORTAL, y no en un punto
    /// adelante. Saliendo todos del mismo lugar la parvada se veia brotar de
    /// un caño; repartidos alrededor del borde se ve lo que de verdad es —el
    /// portal entero vomitando bichos— y de paso cada uno arranca su linea
    /// desde un lado distinto, que es lo que le da volumen al ataque.
    ///
    /// Que nazcan DETRAS del portal respecto de la direccion de vuelo no es un
    /// problema: lo atraviesan al salir, y eso se lee todavia mas como que
    /// vienen de adentro.</summary>
    private static readonly Vector2 SpawnRingRange = new Vector2(0.45f, 1f);

    /// <summary>Las formas que puede tomar la parvada.</summary>
    private enum Formation
    {
        /// <summary>Todos en fila por la misma linea. La mas facil de leer y
        /// la mas facil de esquivar: un paso al costado.</summary>
        Fila,

        /// <summary>Se abren en abanico alrededor de la linea. Cubre mas
        /// ancho, asi que hay que correrse mas.</summary>
        Abanico,

        /// <summary>Alternando a un lado y al otro, como una trenza.</summary>
        Zigzag,

        /// <summary>Cada uno donde cae, dentro del ancho de la formacion.</summary>
        Desordenada
    }

    /// <summary>Cuanto avisa el portal antes de escupir, en segundos.
    ///
    /// ESTO ES LO QUE HACE QUE SE PUEDA ESQUIVAR, y hubo que agregarlo el dia
    /// que la parvada paso a volar a 9-15 en vez de 3-6. La cuenta esta medida
    /// en `Tools/sim_parvada.py` y no deja lugar a opinion:
    ///
    ///   esquivar cuesta 0.81 s  (0.30 de reaccion + 0.51 de correrse 2.57
    ///                            unidades a los 5 de velocidad del jugador)
    ///   a 15 u/s, la parvada cruza DOCE unidades en 0.73 s
    ///
    /// O sea que sin aviso el ataque era inevitable a cualquier distancia util
    /// —ni cruzando media pantalla daba el tiempo— y eso no es dificil, es una
    /// trampa. Las dos salidas eran bajarle la velocidad, que es justo lo que
    /// se pidio no hacer, o avisar antes. Avisando, el ataque sigue siendo tan
    /// rapido como se pidio y ademas se lee mejor: el portal se carga, el
    /// jugador ve DE DONDE va a salir, y recien ahi revienta.
    ///
    /// 0.6 le da al jugador 1.33 s a doce unidades y 0.93 a seis. De cerca
    /// sigue siendo imposible, y esta bien que lo sea: estar pegado a una
    /// Grieta ya es el lugar mas peligroso del mapa.</summary>
    private const float TelegraphSeconds = 0.6f;

    /// <summary>Cada cuanto pulsa el aviso.</summary>
    private const float TelegraphPulseInterval = 0.12f;

    private static readonly Color FlockColor = new Color(0.62f, 0.26f, 0.72f);

    private readonly List<RiftVampire> alive = new List<RiftVampire>();
    private bool spawning;
    private SpawnPointObjective sourceRift;

    /// <summary>"Corriendo" es lo mismo que para las tormentas: no es "quedan
    /// vampiros por soltar", es que todavia hay algo del ataque en el mundo.
    /// </summary>
    public bool IsRunning => spawning || AnyAlive();

    /// <summary>Suelta una parvada desde la Grieta hacia donde esta el jugador
    /// AHORA. Si no hay jugador, no hay ataque: el ataque es una linea hacia
    /// alguien.</summary>
    public static RiftVampireFlock Launch(Vector2 riftPosition, Vector2 playerPosition,
        SpawnPointObjective sourceRift = null)
    {
        GameObject obj = new GameObject("ParvadaDeVampiros");
        obj.transform.position = riftPosition;

        RiftVampireFlock flock = obj.AddComponent<RiftVampireFlock>();
        flock.sourceRift = sourceRift;
        flock.StartCoroutine(flock.Release(riftPosition, playerPosition));

        return flock;
    }

    private IEnumerator Release(Vector2 origin, Vector2 playerPosition)
    {
        spawning = true;

        // LA DIRECCION SE CONGELA ACA, UNA VEZ PARA TODA LA PARVADA. No se
        // vuelve a mirar al jugador ni para el ultimo vampiro: si se midiera a
        // cada uno, la parvada se iria curvando hacia donde el jugador escapa y
        // esquivar dejaria de servir.
        Vector2 direction = playerPosition - origin;

        if (direction.sqrMagnitude < 0.0001f) direction = Vector2.right;
        direction.Normalize();

        // La perpendicular, que es sobre la que se abre la formacion.
        Vector2 side = new Vector2(-direction.y, direction.x);

        int count = Random.Range(CountRange.x, CountRange.y + 1);
        float flockScale = Random.Range(FlockScaleRange.x, FlockScaleRange.y);
        float flockSpeed = Random.Range(FlockSpeedRange.x, FlockSpeedRange.y);
        float spacing = Random.Range(SpacingRange.x, SpacingRange.y);
        float spread = Random.Range(SpreadRange.x, SpreadRange.y);
        float ring = Random.Range(SpawnRingRange.x, SpawnRingRange.y);

        // Desde donde empieza la vuelta al portal. Al azar para que dos
        // parvadas seguidas no broten por el mismo lado.
        float ringStart = Random.Range(0f, Mathf.PI * 2f);

        Formation formation = (Formation)Random.Range(0, System.Enum.GetValues(typeof(Formation)).Length);

        yield return Telegraph(origin, direction, ring);

        for (int i = 0; i < count; i++)
        {
            float offset = SideOffset(formation, i, count, spread);

            // REPARTIDOS ALREDEDOR DEL PORTAL, dando una vuelta ordenada y no
            // cayendo en angulos sueltos: repartir al azar los amontona de a
            // ratos y deja huecos, y lo que se pierde ahi es justo la
            // sensacion de que SALEN todos del mismo portal. Un paso parejo
            // mas un temblor chico da la vuelta completa y sigue viendose
            // organico.
            float ringAngle = ringStart + i * (Mathf.PI * 2f / count)
                + Random.Range(-0.25f, 0.25f);

            Vector2 ringDir = new Vector2(Mathf.Cos(ringAngle), Mathf.Sin(ringAngle));

            Vector2 position = origin + ringDir * ring + side * offset;

            float scale = flockScale * Random.Range(ScaleJitter.x, ScaleJitter.y);
            float speed = flockSpeed * Random.Range(SpeedJitter.x, SpeedJitter.y);

            RiftVampire vampire = RiftVampire.Spawn(position, direction * speed, scale,
                sourceRift);
            if (vampire != null) alive.Add(vampire);

            yield return new WaitForSeconds(spacing);
        }

        spawning = false;
    }

    /// <summary>El portal se carga antes de escupir.
    ///
    /// DIBUJA LA LINEA, NO SOLO EL PORTAL. Un aviso tiene que contestar dos
    /// preguntas, y la segunda es la que importa: "ya viene" y, sobre todo,
    /// "POR DONDE". Con un destello en el centro el jugador sabe que algo va a
    /// pasar pero no hacia que lado correrse, asi que elige al azar y la mitad
    /// de las veces se mete adentro — eso no es esquivar, es apostar.
    ///
    /// Asi que cada pulso sale sobre la recta que van a seguir los vampiros, y
    /// la recta se va dibujando hacia adelante: el reguero de chispas ES la
    /// trayectoria. Lo que el jugador tiene que hacer es salirse de esa raya, y
    /// la raya esta ahi para verla.
    ///
    /// LA DIRECCION YA ESTA CONGELADA CUANDO ESTO CORRE, y tiene que estarlo:
    /// si se apuntara despues del aviso, la linea seguiria al jugador mientras
    /// se corre y el aviso no serviria de nada. Se fija, se muestra, y despues
    /// sale.
    ///
    /// Se reusa `ArrowFx.Burst`, el polvito que ya usa todo el juego; un efecto
    /// nuevo para un aviso de medio segundo seria otra familia visual.</summary>
    private IEnumerator Telegraph(Vector2 origin, Vector2 direction, float ring)
    {
        float elapsed = 0f;

        while (elapsed < TelegraphSeconds)
        {
            // Va apretando: los pulsos del final salen mas juntos y mas
            // grandes, asi el aviso tiene cuenta regresiva propia en vez de
            // ser un parpadeo parejo.
            float t = elapsed / TelegraphSeconds;

            // El reguero crece hacia adelante a medida que se acerca el
            // momento, asi que ademas de donde, dice cuanto falta.
            float reach = Mathf.Lerp(1.2f, TelegraphLineLength, t);

            for (int i = 0; i < TelegraphDotsPerPulse; i++)
            {
                float along = ring + (i / (float)TelegraphDotsPerPulse) * reach;

                ArrowFx.Burst(origin + direction * along, 2, FlockColor,
                    0.06f, 0.2f, Mathf.Lerp(0.18f, 0.4f, t));
            }

            // Y uno en el borde del portal, que es de donde van a brotar.
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector2 at = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * ring;

            ArrowFx.Burst(at, Mathf.RoundToInt(Mathf.Lerp(2f, 5f, t)), FlockColor,
                0.07f, 0.22f, Mathf.Lerp(0.2f, 0.45f, t));

            float wait = Mathf.Lerp(TelegraphPulseInterval, TelegraphPulseInterval * 0.5f, t);

            elapsed += wait;
            yield return new WaitForSeconds(wait);
        }
    }

    /// <summary>Hasta donde llega el reguero del aviso. Largo: tiene que
    /// cruzar la zona por la que el jugador se mueve para que se entienda que
    /// la raya lo incluye a el.</summary>
    private const float TelegraphLineLength = 7f;

    private const int TelegraphDotsPerPulse = 5;

    /// <summary>Cuanto se corre del eje el vampiro numero `i`, segun la forma.
    ///
    /// Todas devuelven cero en el medio y crecen hacia los costados, asi que
    /// la linea de ataque sigue siendo la misma en las cuatro: lo que cambia es
    /// cuanto hay que correrse para salir de ella.</summary>
    private static float SideOffset(Formation formation, int i, int count, float spread)
    {
        // De -1 a 1 segun la posicion en la tanda.
        float t = count <= 1 ? 0f : (i / (float)(count - 1)) * 2f - 1f;

        switch (formation)
        {
            case Formation.Fila:
                // Casi nada: solo lo justo para que no salgan todos del mismo
                // pixel y se vean como uno solo.
                return Random.Range(-0.12f, 0.12f) * spread;

            case Formation.Abanico:
                return t * spread;

            case Formation.Zigzag:
                // UNA TRENZA TIENE QUE CRUZAR SU PROPIO EJE. Esto era
                // `(i par ? 1 : -1) * spread * Random(0.55, 1)` y tenia un
                // agujero que encontro `Tools/sim_parvada.py`: con ese rango
                // ningun vampiro pasaba nunca a menos de 0.55 del centro, asi
                // que el jugador parado JUSTO en la linea de ataque no recibia
                // un solo golpe. Una formacion que deja libre el medio es una
                // formacion que no ataca.
                //
                // Un seno sobre el indice si cruza: alterna de lado como antes
                // pero pasa por el eje cada dos, que es lo que hace que estar
                // en la linea sea el peor lugar donde estar.
                return Mathf.Sin(i * 1.6f) * spread;

            default:
                return Random.Range(-1f, 1f) * spread;
        }
    }

    private bool AnyAlive()
    {
        for (int i = alive.Count - 1; i >= 0; i--)
        {
            if (alive[i] == null) alive.RemoveAt(i);
        }

        return alive.Count > 0;
    }

    private void Update()
    {
        // El objeto de la parvada es solo el que la suelta; cuando no queda
        // nada suyo en el mundo, se va. Los vampiros NO cuelgan de el —son
        // objetos sueltos— asi que irse no se lleva a ninguno puesto.
        if (!IsRunning) Destroy(gameObject);
    }

    /// <summary>Corta la parvada en el acto: la suelta deja de soltar y los
    /// que ya estan volando se deshacen.
    ///
    /// ====================== LA LLAMA LA GRIETA AL MORIR ======================
    ///
    /// Y por eso existe. Los vampiros NO cuelgan de la Grieta ni de este
    /// objeto: son objetos sueltos en la escena, y eso esta bien mientras la
    /// Grieta vive. Pero cuando la rompen, la Grieta se destruye y los
    /// vampiros que ya habia soltado seguian volando y picando — un ataque sin
    /// nadie que lo este haciendo.
    ///
    /// Peor todavia: `Release` es una corrutina que va soltando de a uno, asi
    /// que una Grieta rota a mitad de la salida seguia pariendo vampiros de la
    /// nada durante varios segundos.
    ///
    /// `StopAllCoroutines` corta lo que falta por salir y el bucle se lleva lo
    /// que ya salio. No queda ni generador ni ataque pendiente.</summary>
    public void StopNow()
    {
        StopAllCoroutines();

        for (int i = alive.Count - 1; i >= 0; i--)
        {
            if (alive[i] != null) alive[i].Dissolve();
        }

        alive.Clear();

        Destroy(gameObject);
    }
}

/// <summary>
/// El reloj de la parvada, uno por Grieta.
///
/// POR QUE UN RELOJ PROPIO Y NO EL DE `RiftAttackController`. Ese controlador
/// ataca como RESPUESTA a que le peguen a la Grieta. Este ataque tiene que
/// salir solo, le estén pegando o no, asi que necesita su propio tiempo. Son
/// dos relojes porque son dos razones distintas para atacar.
///
/// MEDIO-LARGO Y SORTEADO. Si saliera cada poco, la parvada dejaria de ser un
/// evento y pasaria a ser el clima de la sala; y con un periodo fijo el jugador
/// la cuenta y la espera parado en el lugar seguro. Entre medio minuto y poco
/// mas de uno, sorteado de nuevo cada vez.
///
/// NO SE SOLAPA CONSIGO MISMA, pero no mira a las otras Grietas: mientras la
/// parvada de ESTA siga en pantalla no sale la siguiente, y eso es todo lo que
/// se controla. Las otras dos hacen lo suyo sin enterarse.
/// </summary>
[RequireComponent(typeof(Health))]
public class RiftVampireFlockSpawner : MonoBehaviour
{
    /// <summary>Cada cuanto sale una parvada.</summary>
    private static readonly Vector2 IntervalRange = new Vector2(32f, 70f);

    /// <summary>Y cuanto espera la primera. Arranca mas tarde que el resto del
    /// intervalo para que la sala no reciba una parvada apenas entra, antes de
    /// que el jugador sepa siquiera donde estan las Grietas.</summary>
    private static readonly Vector2 FirstIntervalRange = new Vector2(18f, 45f);

    private float timer;
    private RiftVampireFlock current;
    private Transform player;
    private Health health;

    private void Awake()
    {
        timer = Random.Range(FirstIntervalRange.x, FirstIntervalRange.y);

        // LA GRIETA ROTA DEJA DE GENERAR, EN EL MISMO INSTANTE.
        //
        // Antes no se enteraba de nada. El GameObject de la Grieta se destruye
        // medio segundo despues de romperse (`BreakableLootObjectBase.OnBroken`
        // con su `destroyDelayAfterBreak`), asi que este `Update` seguia
        // corriendo durante esa ventana y podia largar una parvada entera
        // DESPUES de que el jugador vio reventar el portal. Y la que ya
        // estuviera en el aire seguia su curso para siempre, porque los
        // vampiros son objetos sueltos que no cuelgan de nadie.
        //
        // Engancharse a `OnDied` y no mirar la vida por cuadro es a proposito:
        // romperse es un evento que pasa una vez, y preguntar "¿seguis vivo?"
        // sesenta veces por segundo para que la respuesta cambie una sola vez
        // es la forma cara de enterarse tarde.
        health = GetComponent<Health>();
        if (health != null) health.OnDied.AddListener(StopEverything);
    }

    private void OnDestroy()
    {
        if (health != null) health.OnDied.RemoveListener(StopEverything);

        // Y SI LA GRIETA DESAPARECE POR CUALQUIER OTRO CAMINO —recarga de
        // escena, cambio de piso, alguien que la destruye a mano— la parvada
        // se va con ella igual. `OnDied` cubre el caso normal; esto cubre el
        // resto, que es justo donde se cuelan los objetos huerfanos.
        StopEverything();
    }

    /// <summary>Corta el generador y lo que ya estaba volando.</summary>
    private void StopEverything()
    {
        enabled = false;

        if (current == null) return;

        current.StopNow();
        current = null;
    }

    private void Update()
    {
        // Mientras la parvada anterior siga dando vueltas, el reloj no corre:
        // asi dos parvadas de la MISMA Grieta nunca se encinan.
        if (current != null && current.IsRunning) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        timer = Random.Range(IntervalRange.x, IntervalRange.y);

        if (player == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj == null) return;

            player = playerObj.transform;
        }

        current = RiftVampireFlock.Launch(transform.position, player.position,
            GetComponent<SpawnPointObjective>());
    }
}
