using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// El circuito del librero: una bola de energía que sale del estante cada tres
/// segundos, entra al infinito que hay sobre los candados y lo va encendiendo
/// sección por sección hasta chocar con el hueco de un minijuego que falta.
///
/// ====================== QUE CUENTA, Y COMO ======================
///
/// El librero necesita tres libros de minijuego, y eso antes solo se veía como
/// tres huecos en un mueble. Acá se cuenta como un circuito:
///
///   1. Cada tres segundos el estante dispara una BOLA DE ENERGIA por el cable
///      que lo une al infinito. La bola se ve: es lo que hace que el pulso sea
///      un hecho y no un parpadeo.
///   2. Al llegar, la bola recorre el ocho encendiendo sección por sección.
///   3. Donde falta un libro hay un HUECO. La bola llega, revienta ahí, y todo
///      el recorrido se apaga. Vuelve a intentarlo.
///   4. Cuando ese minijuego se gana y el libro se entrega, EL LIBRO SE PONE
///      EN EL HUECO que lo esperaba — como un fusible. Y un fusible conduce:
///      al siguiente pulso la corriente le pasa por encima y llega más lejos,
///      hasta el próximo hueco.
///   5. Con los tres puestos, la vuelta se completa. Se acabaron los pulsos:
///      la corriente queda prendida, fija, y pasa de largo hacia la puerta.
///
/// Es la misma información que los tres huecos, pero el jugador la ve FALLAR y
/// la ve llegar un tramo más lejos con cada libro. Un circuito que se reinicia
/// solo pide que lo arreglen; tres huecos no piden nada.
///
/// ====================== POR QUE UN OCHO Y NO UN CIRCULO ======================
///
/// Porque el símbolo ES el mensaje: un infinito que no cierra. Un círculo
/// sería "una barra de progreso redonda". Y el ocho tiene la propiedad que
/// hace falta — un cruce en el medio, donde la luz pasa dos veces y donde se
/// nota que el recorrido es uno solo y largo.
///
/// ====================== LAS DOS CUERDAS SON DISTINTAS A PROPOSITO ======================
///
/// - LA DEL LIBRERO AL INFINITO está viva: zigzaguea como el Lazo del
///   jugador, porque es la que está TRABAJANDO — es la que manda la bola.
/// - LA DEL INFINITO A LOS CANDADOS es la misma electricidad pero RECTA y
///   quieta. Esa no empuja nada, es una conexión ya hecha. Solo aparece cuando
///   el circuito cerró, y eso la convierte en el premio visible de haber
///   terminado los tres.
/// </summary>
public class BookshelfInfinity : MonoBehaviour
{
    // ====================== LA FORMA ======================

    /// <summary>Cuántas luces tiene el ocho.
    ///
    /// BAJO DE 44 AL ACHICARSE EL OCHO. La cantidad no es un gusto: con el
    /// recorrido a la tercera parte, cuarenta y cuatro puntos quedaban tan
    /// pegados que se veían como una línea continua — y entonces el avance
    /// "sección por sección", que es lo único que esto cuenta, desaparecía.
    ///
    /// MULTIPLO DE 4, y eso importa dos veces: la lemniscata pasa por su
    /// propio centro en 1/4 y 3/4 del recorrido, así que con un múltiplo de
    /// cuatro hay una luz justo en el cruce (si no, los dos lóbulos se leen
    /// como dos círculos sueltos) y además las casillas del cruce salen
    /// calculadas y no a ojo — ver `CrossingA`.</summary>
    private const int Cells = 28;

    /// <summary>Las dos casillas que caen en el cruce del ocho, y la que cae
    /// en la punta lejana. Salen de la forma, no de una tabla: con las luces
    /// repartidas por distancia (ver `SpaceEvenly`), el cruce está a 1/4 y 3/4
    /// de la vuelta y las puntas a 0 y 1/2.
    ///
    /// Hacen falta para elegir dónde van los huecos: un hueco en el cruce se
    /// encima con el otro lóbulo y no se ve que falte nada.</summary>
    private const int CrossingA = Cells / 4;
    private const int CrossingB = Cells * 3 / 4;
    private const int FarTip = Cells / 2;

    /// <summary>A qué altura queda el ocho por encima de los candados, además
    /// del medio candado que hay que despejar.</summary>
    private const float LiftOverLocks = 0.22f;

    /// <summary>El punto de luz: 4.7 px en pantalla, casi lo mismo que medía
    /// en el ocho grande (6 px) aunque el ocho ahora sea dos veces y media
    /// más chico. Eso es lo que compra repartir las luces por distancia y no
    /// por ángulo — ver `SpaceEvenly`.
    ///
    /// NO es proporcional al ocho y no debe serlo: el techo se lo pone el
    /// hueco entre dos luces vecinas (6.5 px), no el tamaño de la figura. Más
    /// de 0.09 y las luces se tocan, y entonces deja de poder contarse
    /// cuántas secciones se encendieron.</summary>
    private const float DotSize = 0.085f;

    /// <summary>La bola de energía, bastante más grande que una luz: es el
    /// protagonista del pulso y tiene que leerse como una cosa que viaja, no
    /// como otra luz más que se prendió.</summary>
    private const float BallSize = DotSize * 2.6f;

    /// <summary>Lo alto que queda el libro puesto en su hueco. Del orden de
    /// tres luces: tiene que leerse como un objeto encajado ahí, no como un
    /// punto de otro color.</summary>
    private const float BookHeight = 0.26f;

    /// <summary>Medio ancho y medio alto del ocho. Se calculan de la fila de
    /// candados, no se escriben.
    ///
    /// ====================== MIDE LO MISMO QUE LOS TRES CANDADOS ======================
    ///
    /// Pedido así, y es lo que lo vuelve legible: el ocho no es un adorno
    /// flotando por ahí, es lo que les falta a ESOS tres candados. Ocupando
    /// exactamente su ancho y justo encima, la relación no hay que
    /// explicarla.
    ///
    /// Antes medía tres unidades y colgaba del librero, a varias casillas de
    /// distancia — y desde ahí no se entendía de qué hablaba.</summary>
    private float lobeWidth = 0.6f;
    private float lobeHeight = 0.25f;

    /// <summary>La proporción original del dibujo (0.62 de alto por 1.5 de
    /// ancho). Se conserva al redimensionar: un ocho estirado solo a lo ancho
    /// deja de parecer un ocho.</summary>
    private const float LobeAspect = 0.62f / 1.5f;

    // ====================== EL PULSO ======================

    /// <summary>Cada cuánto el librero manda la bola. Pedido: tres
    /// segundos.</summary>
    private const float PulseSeconds = 3f;

    /// <summary>Lo que tarda la bola en recorrer el cable, del librero al
    /// infinito. No es tiempo muerto: es la mitad del efecto — se ve de dónde
    /// sale la energía y hacia dónde va.</summary>
    private const float FeedSeconds = 0.45f;

    /// <summary>Cuánto tarda la bola en pasar de una sección a la siguiente.
    /// El recorrido entero son `Cells` pasos, así que con 0.035 la vuelta
    /// completa dura un segundo, que entra holgado entre pulso y pulso.</summary>
    private const float StepSeconds = 0.035f;

    /// <summary>Lo que dura el reventón contra un hueco antes de que todo se
    /// apague. Corto, pero no cero: sin esta pausa el corte no se ve, se ve un
    /// parpadeo.</summary>
    private const float FailSeconds = 0.22f;

    /// <summary>El punto apagado. Subió de 0.25 a 0.6 de opacidad: a 0.25,
    /// sobre el piso claro del calabozo, el ocho apagado directamente no se
    /// veía — y lo que cuenta la mecánica es verlo apagado y verlo FALLAR al
    /// encenderse.</summary>
    private static readonly Color Off = new Color(0.82f, 0.86f, 0.95f, 0.6f);
    private static readonly Color On = new Color(1f, 1f, 1f, 0.95f);
    private static readonly Color Gap = new Color(0.05f, 0.04f, 0.07f, 0.95f);
    /// <summary>El celeste de la corriente.
    ///
    /// PUBLICO porque los pulsos del libro usan el mismo (ver
    /// `KnowledgePulse`): el pedido dice que son "los pulsos electricos del
    /// bookshelf" con otro origen, asi que tienen que leerse como lo mismo. Y
    /// un color copiado a mano se separa en el primer retoque.</summary>
    public static readonly Color Spark = new Color(0.55f, 0.9f, 1f);
    private static readonly Color Fail = new Color(0.8f, 0.35f, 0.9f);

    private readonly List<SpriteRenderer> dots = new List<SpriteRenderer>(Cells);
    private readonly List<Vector2> points = new List<Vector2>(Cells);

    /// <summary>En qué casilla va el hueco de cada minijuego. Ver
    /// `LayOutSlots`.</summary>
    private readonly int[] slotCell = new int[AbilityBookProgress.GamesPerFloor];

    /// <summary>El libro puesto en cada hueco, o null mientras falte. Es el
    /// fusible: si está, la casilla conduce.</summary>
    private readonly SpriteRenderer[] slotBook =
        new SpriteRenderer[AbilityBookProgress.GamesPerFloor];

    private Transform ring;
    private LineRenderer feedBolt;
    private LineRenderer lockBolt;
    private SpriteRenderer ball;

    /// <summary>Por dónde entra la corriente al ocho: la punta que mira al
    /// librero. Decide además dónde van los huecos (ver `LayOutSlots`).</summary>
    private int entryCell;

    private enum Phase
    {
        /// <summary>Entre pulso y pulso: el ocho apagado y el librero juntando
        /// fuerzas.</summary>
        Waiting,

        /// <summary>La bola viajando por el cable, del librero al ocho.</summary>
        Feeding,

        /// <summary>La bola dando la vuelta, encendiendo sección por
        /// sección.</summary>
        Running,

        /// <summary>Reventando contra un hueco.</summary>
        Failing,

        /// <summary>Los tres libros puestos: corriente fija y nada más que
        /// hacer.</summary>
        Closed,
    }

    private Phase phase = Phase.Waiting;
    private float timer;

    /// <summary>Cuántas secciones lleva encendidas el pulso actual, contadas
    /// desde `entryCell`. -1 = ninguna.</summary>
    private int lit = -1;

    private float deliveryCheck;
    private FlyingKeyEffect keyInTransfer;
    private SpawnPointObjective transferRift;
    private int transferGame = -1;
    private Vector2 transferStart;
    private float transferElapsed;
    private Phase phaseBeforeTransfer;
    private float timerBeforeTransfer;
    private TransferPhase transferPhase;

    private enum TransferPhase { Absorb, RunLoop, CenterPause, FlyToLock }

    private static Sprite dotSprite;

    public static void Ensure(GameObject bookshelf)
    {
        if (bookshelf == null) return;
        if (bookshelf.GetComponent<BookshelfInfinity>() != null) return;

        bookshelf.AddComponent<BookshelfInfinity>();
    }

    /// <summary>Recibe la llave únicamente si su libro ya ocupa el fusible
    /// correspondiente. La pieza se absorbe, recorre el ocho con el color del
    /// candado y termina insertándose mediante la API normal de la puerta.</summary>
    public bool TryBeginKeyTransfer(FlyingKeyEffect key)
    {
        if (key == null || keyInTransfer != null || !EnsureRing() || door == null)
            return false;

        RefreshBooks();
        SpawnPointObjective rift = key.TargetRift;
        int game = door.GetBookIndexForRift(rift);
        if (rift == null || game < 0 || game >= slotBook.Length
            || slotBook[game] == null || rift.HasInsertedKey || rift.IsUnlocked)
            return false;

        if (!key.BeginBookshelfTransfer()) return false;

        keyInTransfer = key;
        transferRift = rift;
        transferGame = game;
        transferStart = key.transform.position;
        transferElapsed = 0f;
        transferPhase = TransferPhase.Absorb;
        phaseBeforeTransfer = phase;
        timerBeforeTransfer = timer;
        if (ball != null)
        {
            ball.enabled = true;
            ball.color = LockColors.For(game);
        }
        ArrowFx.Burst(transferStart, 12, LockColors.For(game), 0.08f, 0.28f, 0.35f);
        return true;
    }

    private void Awake()
    {
        BuildBolts();
    }

    /// <summary>La puerta de salida, que es quien dicta dónde y de qué tamaño
    /// va el ocho. Se busca hasta encontrarla: el librero puede existir antes
    /// que ella.</summary>
    private LevelExitDoor door;
    private float doorSearch;

    private bool EnsureRing()
    {
        if (ring != null) return true;

        doorSearch -= Time.deltaTime;
        if (doorSearch > 0f) return false;

        doorSearch = 0.5f;

        door = FindObjectOfType<LevelExitDoor>();

        // Y que la fila de candados ya esté armada: medirla antes devolvería
        // el ancho de uno solo. Ver `LevelExitDoor.LocksReady`.
        if (door == null || !door.LocksReady)
        {
            door = null;
            return false;
        }

        // El ocho mide lo mismo que los tres candados juntos, y conserva su
        // proporción. Ver `lobeWidth`.
        lobeWidth = door.LockRowWidth * 0.5f;
        lobeHeight = lobeWidth * LobeAspect;

        BuildRing();
        BuildBall();
        LayOutSlots();
        RefreshBooks();
        Darken();

        timer = PulseSeconds;

        return true;
    }

    /// <summary>Dónde va el centro del ocho: justo encima de los candados.</summary>
    private Vector3 RingPosition()
    {
        if (door == null) return transform.position;

        // Medio candado para despejarlos, más el medio alto del propio ocho,
        // más el respiro.
        float up = door.LockIconHeight * 0.5f + lobeHeight + LiftOverLocks;

        return door.LockRowPosition + Vector3.up * up;
    }

    // ====================== el dibujo ======================

    /// <summary>La lemniscata de Bernoulli, muestreada. La fórmula paramétrica
    /// da el ocho acostado directo, sin tener que empalmar dos círculos a
    /// mano — y empalmados a mano se nota el codo justo en el cruce, que es
    /// donde más se mira.</summary>
    private void BuildRing()
    {
        // SIN PADRE. Antes colgaba del librero y por eso aparecía a varias
        // casillas de los candados de los que habla. Ahora vive donde tiene
        // que mirarse (ver `RingPosition`), y el librero se conecta con él por
        // el cable — que es justamente lo que ese cable cuenta.
        GameObject obj = new GameObject("InfinitoDeLosCandados");
        obj.transform.position = RingPosition();

        ring = obj.transform;

        SpaceEvenly();

        for (int i = 0; i < Cells; i++)
        {
            GameObject dot = new GameObject("Luz" + i);
            dot.transform.SetParent(ring, false);
            dot.transform.localPosition = points[i];
            dot.transform.localScale = Vector3.one * DotSize;

            SpriteRenderer art = dot.AddComponent<SpriteRenderer>();
            art.sprite = DotSprite;
            art.color = Off;
            art.sortingOrder = GroundDepth.GroundOrder + 4;

            dots.Add(art);
        }

        // La punta que mira al librero. Por ahí entra la corriente, y desde
        // ahí se cuenta la vuelta.
        entryCell = transform.position.x < ring.position.x ? FarTip : 0;
    }

    private void BuildBall()
    {
        GameObject obj = new GameObject("BolaDeEnergia");
        obj.transform.SetParent(ring, false);
        obj.transform.localScale = Vector3.one * BallSize;

        ball = obj.AddComponent<SpriteRenderer>();
        ball.sprite = DotSprite;
        ball.color = Spark;

        // Por encima de las luces: la bola pasa POR el recorrido, no detrás.
        ball.sortingOrder = GroundDepth.GroundOrder + 6;
        ball.enabled = false;
    }

    /// <summary>Las `Cells` luces, repartidas a distancias IGUALES sobre el
    /// recorrido.
    ///
    /// ====================== POR QUE NO ALCANZA CON REPARTIR EL ANGULO ======================
    ///
    /// Lo obvio es dar a cada luz el mismo pedazo de vuelta — `t = i/Cells` —
    /// y la curva (x = cos t, y = sin t cos t) no avanza parejo: corre al
    /// doble de velocidad al pasar por su propio centro que en las puntas de
    /// los lóbulos. El resultado era un ocho con las puntas apelmazadas y un
    /// hueco del doble de ancho justo en el cruce, así que los dos lóbulos se
    /// leían como dos círculos sueltos.
    ///
    /// Y encima obligaba a achicar el punto: el tamaño de la luz lo manda el
    /// hueco MAS CHICO, y con el ángulo repartido ese hueco medía la mitad que
    /// el promedio. Repartiendo la distancia, el paso queda en 6.5 px parejos
    /// y el punto vuelve a medir casi lo que medía el ocho grande.
    ///
    /// Encima sale gratis algo que la mecánica necesita: la bola avanza a
    /// velocidad constante, y lo único que esto cuenta es cuántas secciones
    /// logró encender.</summary>
    private void SpaceEvenly()
    {
        const int Fine = 2048;

        Vector2[] fine = new Vector2[Fine + 1];
        float[] run = new float[Fine + 1];

        for (int i = 0; i <= Fine; i++)
        {
            float t = i / (float)Fine * Mathf.PI * 2f;

            // x = cos t, y = sin t cos t. El denominador clásico se omite a
            // propósito: sin él el ocho queda más ancho y más plano, que es
            // como se dibuja el símbolo.
            fine[i] = new Vector2(
                Mathf.Cos(t) * lobeWidth,
                Mathf.Sin(t) * Mathf.Cos(t) * lobeHeight * 2f);

            if (i > 0) run[i] = run[i - 1] + Vector2.Distance(fine[i - 1], fine[i]);
        }

        float step = run[Fine] / Cells;
        int at = 0;

        for (int i = 0; i < Cells; i++)
        {
            float target = i * step;

            while (at < Fine && run[at + 1] < target) at++;

            points.Add(fine[at]);
        }
    }

    /// <summary>El anillo no tiene padre (ver `BuildRing`), así que no se lo
    /// lleva nadie: hay que borrarlo cuando el librero se va.</summary>
    private void OnDestroy()
    {
        if (keyInTransfer != null) keyInTransfer.CancelBookshelfTransfer();
        if (ring != null) Destroy(ring.gameObject);
    }

    private void BuildBolts()
    {
        feedBolt = NewBolt("CuerdaDelLibrero", 9);
        lockBolt = NewBolt("CuerdaDeLosCandados", 2);

        lockBolt.enabled = false;
    }

    private LineRenderer NewBolt(string name, int points)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(transform, false);

        LineRenderer line = obj.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = points;
        line.numCapVertices = 2;
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startColor = line.endColor = Spark;
        line.startWidth = line.endWidth = 0.06f;
        line.sortingOrder = GroundDepth.GroundOrder + 3;

        return line;
    }

    // ====================== los huecos y sus libros ======================

    /// <summary>Dónde va el hueco de cada minijuego.
    ///
    /// ====================== TRES REGLAS, Y NINGUNA ES UN GUSTO ======================
    ///
    /// 1. REPARTIDOS, para que la bola avance un tramo visible antes de cada
    ///    corte. Con los tres juntos moriría siempre en el mismo sitio y el
    ///    recorrido no se leería como recorrido.
    ///
    /// 2. NUNCA EN LA ENTRADA. Si el primer hueco cayera justo donde entra la
    ///    corriente, la bola reventaría sin recorrer nada y el circuito se
    ///    vería roto de arranque en vez de incompleto.
    ///
    /// 3. NUNCA EN EL CRUCE. Ahí los dos lóbulos se pisan: un hueco en el
    ///    cruce parece una luz apagada del otro lóbulo y no se lee que falte
    ///    nada. Y el reparto parejo cae JUSTO en los dos cruces —con 28 luces
    ///    y tres juegos da 7, 14 y 21, y 7 y 21 son los cruces— así que hay
    ///    que correrlo sí o sí.
    ///
    /// Se arranca del reparto parejo desde la entrada y se corre cada hueco a
    /// la casilla libre más cercana. Quedan en 8, 14 y 22, o los mismos tres
    /// rotados si el librero está del otro lado.</summary>
    private void LayOutSlots()
    {
        int games = AbilityBookProgress.GamesPerFloor;

        for (int game = 0; game < games; game++)
        {
            int baseCell = (entryCell + (game + 1) * Cells / (games + 1)) % Cells;

            slotCell[game] = baseCell;

            for (int nudge = 0; nudge <= 3; nudge++)
            {
                if (TryNudge(baseCell, nudge, game)) break;
                if (nudge > 0 && TryNudge(baseCell, -nudge, game)) break;
            }
        }
    }

    private bool TryNudge(int baseCell, int offset, int game)
    {
        int cell = ((baseCell + offset) % Cells + Cells) % Cells;

        if (cell == entryCell || cell == CrossingA || cell == CrossingB) return false;

        for (int other = 0; other < game; other++)
            if (slotCell[other] == cell) return false;

        slotCell[game] = cell;
        return true;
    }

    /// <summary>Pone o saca el libro de cada hueco según lo entregado.
    ///
    /// EL LIBRO SE PONE EN SU HUECO, que es lo que pidió el diseño: el premio
    /// de ganar el minijuego no es un número que sube, es ver la pieza que
    /// faltaba ocupando su lugar. Y del color de su candado (`LockColors.For`),
    /// que es el mismo de su llave y el de su estante: el jugador puede seguir
    /// el color de punta a punta sin que nadie se lo explique.</summary>
    private void RefreshBooks()
    {
        if (ring == null) return;

        int floor = EnergyCenterBallLibrary.CurrentFloor;

        for (int game = 0; game < slotCell.Length; game++)
        {
            bool delivered = AbilityBookProgress.IsDelivered(floor, game);

            if (!delivered)
            {
                if (slotBook[game] != null)
                {
                    Destroy(slotBook[game].gameObject);
                    slotBook[game] = null;
                }

                continue;
            }

            if (slotBook[game] != null) continue;

            GameObject obj = new GameObject("LibroFusible" + game);
            obj.transform.SetParent(ring, false);
            obj.transform.localPosition = points[slotCell[game]];

            SpriteRenderer art = obj.AddComponent<SpriteRenderer>();
            art.sprite = BookPageSpriteFactory.ClosedBook;
            art.color = LockColors.For(game);
            art.sortingOrder = GroundDepth.GroundOrder + 5;

            // El sprite del libro no mide una unidad: se lo lleva a
            // `BookHeight` de alto sin deformarlo.
            float tall = art.sprite != null ? art.sprite.bounds.size.y : 1f;
            obj.transform.localScale =
                Vector3.one * (tall > 0.001f ? BookHeight / tall : BookHeight);

            slotBook[game] = art;
        }
    }

    /// <summary>Si en esa casilla hay un hueco SIN libro, o sea si la corriente
    /// se corta ahí.</summary>
    private bool IsGap(int cell)
    {
        for (int game = 0; game < slotCell.Length; game++)
            if (slotCell[game] == cell) return slotBook[game] == null;

        return false;
    }

    private bool AnyMissing()
    {
        for (int game = 0; game < slotBook.Length; game++)
            if (slotBook[game] == null) return true;

        return false;
    }

    /// <summary>El color del libro con la corriente encima. Más claro que en
    /// reposo, pero sin perder su color: tiene que seguir siendo EL libro de
    /// ese candado.</summary>
    private static Color Conducting(int game)
    {
        return Color.Lerp(LockColors.For(game), Color.white, 0.6f);
    }

    // ====================== el pulso ======================

    private void Update()
    {
        // YA SE FUE. Y `EnsureRing` reconstruye el anillo si no lo encuentra,
        // asi que sin esta linea el simbolo volveria a aparecer apenas se
        // apague el que se fue volando.
        if (flewAway) return;

        if (!EnsureRing()) return;

        if (keyInTransfer != null)
        {
            DrawFeedBolt();
            TickKeyTransfer();
            return;
        }

        // ¿Entregaron un libro? Se revisa cada tanto y no por cuadro: un libro
        // se entrega una vez por partida.
        deliveryCheck -= Time.deltaTime;
        if (deliveryCheck <= 0f)
        {
            deliveryCheck = 1f;
            TickDelivery();
        }

        DrawFeedBolt();

        switch (phase)
        {
            case Phase.Closed:
                DrawLockBolt();
                return;

            case Phase.Waiting:
                timer -= Time.deltaTime;
                if (timer <= 0f) StartPulse();
                return;

            case Phase.Feeding:
                TickFeeding();
                return;

            case Phase.Running:
                TickRunning();
                return;

            case Phase.Failing:
                timer -= Time.deltaTime;
                if (timer <= 0f) BackToWaiting();
                return;
        }
    }

    /// <summary>Mira si entregaron un libro desde la última vez y lo pone en su
    /// hueco.
    ///
    /// EL CIERRE NO SE REGALA ACA: aunque con este libro ya estén los tres, el
    /// circuito no se da por cerrado hasta que un pulso dé la vuelta entera y
    /// lo cierre él. Cerrarlo de golpe se saltearía justo lo que el jugador se
    /// ganó: ver la corriente llegar por fin hasta el final.</summary>
    private void TickKeyTransfer()
    {
        if (keyInTransfer == null || transferRift == null || door == null)
        {
            AbortKeyTransfer();
            return;
        }

        Vector2 keyPosition = keyInTransfer.transform.position;
        float scale = 1f;
        Color color = LockColors.For(transferGame);
        switch (transferPhase)
        {
            case TransferPhase.Absorb:
            {
                const float seconds = 0.28f;
                transferElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(transferElapsed / seconds);
                keyPosition = Vector2.Lerp(transferStart, FeedOrigin(), t);
                scale = Mathf.Lerp(1f, 0.45f, t);
                if (t >= 1f)
                {
                    transferPhase = TransferPhase.RunLoop;
                    transferElapsed = 0f;
                    ArrowFx.Burst(keyPosition, 10, color, 0.07f, 0.25f, 0.3f);
                }
                break;
            }
            case TransferPhase.RunLoop:
            {
                float seconds = Cells * 0.045f;
                transferElapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(transferElapsed / seconds);
                float cellProgress = progress * Cells;
                int segment = Mathf.Min(Cells - 1, Mathf.FloorToInt(cellProgress));
                float within = cellProgress - segment;
                Vector2 a = ring.TransformPoint(points[CellAt(segment)]);
                Vector2 b = segment + 1 < Cells
                    ? (Vector2)ring.TransformPoint(points[CellAt(segment + 1)])
                    : (Vector2)ring.position;
                keyPosition = Vector2.Lerp(a, b, within);
                if (ball != null)
                {
                    ball.enabled = true;
                    ball.color = color;
                    ball.transform.position = keyPosition;
                }
                if (Mathf.FloorToInt(cellProgress) % 4 == 0 && within < 0.16f)
                    ArrowFx.Burst(keyPosition, 2, color, 0.05f, 0.18f, 0.12f);
                if (progress >= 1f)
                {
                    transferPhase = TransferPhase.CenterPause;
                    transferElapsed = 0f;
                    if (ball != null) ball.enabled = false;
                    ArrowFx.Burst(ring.position, 16, color, 0.09f, 0.36f, 0.45f);
                }
                break;
            }
            case TransferPhase.CenterPause:
                keyPosition = ring.position;
                transferElapsed += Time.deltaTime;
                if (transferElapsed >= 0.25f)
                {
                    transferPhase = TransferPhase.FlyToLock;
                    transferElapsed = 0f;
                    transferStart = ring.position;
                }
                break;
            case TransferPhase.FlyToLock:
            {
                const float seconds = 0.4f;
                transferElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(transferElapsed / seconds);
                Vector2 lockPosition = door.GetLockIconWorldPosition(transferRift);
                keyPosition = Vector2.Lerp(transferStart, lockPosition, t);
                scale = Mathf.Lerp(0.45f, 1f, t);
                if (t >= 1f)
                {
                    keyInTransfer.CompleteBookshelfTransfer(lockPosition);
                    keyInTransfer = null;
                    transferRift = null;
                    transferGame = -1;
                    phase = phaseBeforeTransfer == Phase.Closed ? Phase.Closed : Phase.Waiting;
                    timer = phase == Phase.Closed ? timerBeforeTransfer : PulseSeconds;
                    lit = -1;
                    if (ball != null) ball.enabled = false;
                    if (phase == Phase.Closed) DrawLockBolt();
                    else Darken();
                    return;
                }
                break;
            }
        }

        if (keyInTransfer != null)
        {
            keyInTransfer.SetBookshelfTransferPosition(keyPosition, scale);
            if (ball != null && transferPhase != TransferPhase.RunLoop)
            {
                ball.enabled = transferPhase == TransferPhase.Absorb;
                ball.color = color;
                ball.transform.position = keyPosition;
            }
        }
    }

    private void AbortKeyTransfer()
    {
        if (keyInTransfer != null) keyInTransfer.CancelBookshelfTransfer();
        keyInTransfer = null;
        transferRift = null;
        transferGame = -1;
        if (ball != null) ball.enabled = false;
        phase = Phase.Waiting;
        timer = PulseSeconds;
        Darken();
    }

    private void TickDelivery()
    {
        RefreshBooks();

        if (phase != Phase.Closed) return;
        if (!AnyMissing()) return;

        // Volvió a faltar alguno (otro piso, otra partida): la corriente fija
        // se corta y los pulsos vuelven.
        lockBolt.enabled = false;
        BackToWaiting();
    }

    private void StartPulse()
    {
        phase = Phase.Feeding;
        timer = 0f;
        lit = -1;

        // El chispazo sale del librero, no del ocho: es el librero el que lo
        // intenta. Y sale de la ESQUINA por la que sale el cable, no del medio
        // del mueble — ver `FeedOrigin`.
        ArrowFx.Burst(FeedOrigin(), 8, Spark, 0.08f, 0.35f, 0.4f);

        ball.enabled = true;
    }

    /// <summary>La bola viajando por el cable. Mientras dura, el ocho sigue
    /// apagado: lo que hay que mirar es de dónde sale la energía.</summary>
    private void TickFeeding()
    {
        timer += Time.deltaTime;

        float t = Mathf.Clamp01(timer / FeedSeconds);

        ball.transform.position =
            Vector3.Lerp(FeedOrigin(), ring.TransformPoint(points[entryCell]), t);

        // Crece al acercarse: llega cargada.
        ball.transform.localScale = Vector3.one * (BallSize * (0.6f + 0.4f * t));

        if (t < 1f) return;

        phase = Phase.Running;
        timer = StepSeconds;

        lit = 0;
        LightCell(entryCell);
    }

    /// <summary>La bola dando la vuelta. Un paso cada `StepSeconds`, y en cada
    /// paso se pregunta si lo que viene es un hueco.</summary>
    private void TickRunning()
    {
        ball.transform.position = ring.TransformPoint(points[CellAt(lit)]);
        ball.transform.localScale = Vector3.one * BallSize;

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        timer = StepSeconds;

        int next = lit + 1;

        // ---- dio la vuelta entera: el circuito cerró ----
        if (next >= Cells)
        {
            Close();
            return;
        }

        int cell = CellAt(next);

        // ---- choca con un hueco sin libro ----
        if (IsGap(cell))
        {
            phase = Phase.Failing;
            timer = FailSeconds;

            ball.transform.position = ring.TransformPoint(points[cell]);
            ball.color = Fail;

            ArrowFx.Burst(ring.TransformPoint(points[cell]), 10, Fail, 0.08f, 0.3f, 0.35f);
            return;
        }

        lit = next;
        LightCell(cell);
    }

    /// <summary>Enciende una sección, y el libro que haya en ella.
    ///
    /// QUE EL LIBRO SE ENCIENDA ES LO QUE LO DELATA COMO FUSIBLE: la corriente
    /// le pasa por encima y sigue. Si se quedara apagado mientras el resto se
    /// prende, parecería que la corriente lo esquiva.</summary>
    private void LightCell(int cell)
    {
        dots[cell].color = On;

        for (int game = 0; game < slotCell.Length; game++)
            if (slotCell[game] == cell && slotBook[game] != null)
                slotBook[game].color = Conducting(game);
    }

    /// <summary>Qué casilla del ocho es el paso `step` del recorrido, contando
    /// desde la entrada.</summary>
    private int CellAt(int step)
    {
        return (entryCell + step) % Cells;
    }

    private void Close()
    {
        phase = Phase.Closed;
        lit = -1;

        for (int i = 0; i < dots.Count; i++) dots[i].color = On;
        for (int game = 0; game < slotBook.Length; game++)
            if (slotBook[game] != null) slotBook[game].color = Conducting(game);

        ball.enabled = false;

        ArrowFx.Burst(ring.position, 26, Spark, 0.12f, 0.6f, 1.4f);
        lockBolt.enabled = true;

        // Y SE VA VOLANDO. Una sola vez por librero: el circuito puede volver
        // a cerrarse si alguien saca y repone un libro, y el simbolo no puede
        // despedirse dos veces.
        if (!sentOff)
        {
            sentOff = true;
            StartCoroutine(FlyAway());
        }
    }

    // ====================== EL INFINITO SE VA VOLANDO ======================
    //
    // Pedido: "cuando se complete el infinito del nivel hay que agregar a la
    // animacion justo al abrir los candados, que al infinito le salgan las
    // mismas alas que las del gato y que se vaya volando una vez ya prendido
    // en electricidad azul continua, con efecto como de movimiento (asi como
    // si fuera un infinito hecho de la habilidad lazo electrico)".
    //
    // ====================== LAS ALAS SON LAS DEL GATO, NO UNAS PARECIDAS ======================
    //
    // `CatElectricWings` ya dibuja alas de arcos electricos azules, y no sabe
    // nada de gatos: se le pasa un `SpriteRenderer` para copiarle la capa y la
    // transparencia, y un padre al que seguir. Era reusarlas o escribir unas
    // segundas que se verian igual hasta que alguien tocara una de las dos.
    //
    // Les toca de cuerpo una de las luces del ocho, asi que las alas quedan
    // una capa detras del simbolo y —esto es lo que importa— se DESVANECEN
    // con el, porque copian su alfa (ver `FollowBodyDepth`).
    //
    // ====================== EL EFECTO DE MOVIMIENTO SALE SOLO ======================
    //
    // Las alas miden cuanto se movio su transform entre cuadros y aletean mas
    // rapido cuanto mas rapido va. No hay que pedirle el efecto: alcanza con
    // que el vuelo ACELERE —que es lo que hace el despegue— para que el
    // aleteo se acelere con el.
    //
    // ====================== Y PRIMERO SE QUEDA PRENDIDO ======================
    //
    // El pedido dice "una vez ya prendido en electricidad azul continua": el
    // cable fijo a los candados (`lockBolt`) es justamente esa corriente. Se
    // respeta un respiro quieto con todo encendido antes de despegar, para
    // que se lea el orden —cerro, prendio, se fue— en vez de las tres cosas
    // encimadas.
    private const float LitBeatSeconds = 0.9f;
    private const float FlightSeconds = 1.9f;

    /// <summary>Cuanto sube, en anchos del propio simbolo. Lo suficiente para
    /// salir de la pantalla por arriba desde la altura de una puerta.</summary>
    private const float FlightRise = 7f;

    /// <summary>El ancho de las alas dibujadas es de 1.09 unidades a escala 1
    /// (60 de los 88 pixeles de la textura, a 55 por unidad). El simbolo mide
    /// `lobeWidth * 2`, asi que esto las deja alrededor de un tercio mas
    /// anchas que el ocho — como las de un bicho, que asoman del cuerpo.</summary>
    private float WingScale => lobeWidth * 2f * 1.35f / 1.09f;

    private bool sentOff;
    private bool flewAway;

    private IEnumerator FlyAway()
    {
        yield return new WaitForSeconds(LitBeatSeconds);

        if (ring == null || dots.Count == 0) yield break;

        CatElectricWings.Attach(ring, dots[0], WingScale);

        Vector3 from = ring.position;

        // Una pizca de costado, hacia afuera del librero: subir en linea recta
        // se lee como un ascensor, y lo que se va volando no va derecho.
        float drift = (ring.position.x >= transform.position.x ? 1f : -1f)
            * lobeWidth * 1.5f;

        float t = 0f;
        while (t < 1f && ring != null)
        {
            t += Time.deltaTime / FlightSeconds;
            float eased = Mathf.Clamp01(t);

            // ACELERA. Al cuadrado el arranque es lento y la salida rapida,
            // que es lo que hace que el aleteo se acelere con el vuelo.
            ring.position = from + new Vector3(
                drift * eased,
                FlightRise * lobeWidth * 2f * eased * eased,
                0f);

            // Se apaga sobre el final y no desde el principio: lo que se va
            // tiene que verse irse.
            float fade = Mathf.Clamp01(1f - (eased - 0.55f) / 0.45f);
            for (int i = 0; i < dots.Count; i++)
            {
                Color color = dots[i].color;
                color.a = fade;
                dots[i].color = color;
            }

            yield return null;
        }

        flewAway = true;

        if (lockBolt != null) lockBolt.enabled = false;
        if (ring != null) ring.gameObject.SetActive(false);
    }

    private void BackToWaiting()
    {
        phase = Phase.Waiting;
        timer = PulseSeconds;
        lit = -1;

        ball.enabled = false;
        ball.color = Spark;

        Darken();
    }

    /// <summary>Todo apagado: las luces a medio brillo, los huecos sin libro en
    /// negro, y los libros puestos en su color de reposo.
    ///
    /// SE APAGA TODO, no solo de ahí en adelante: el circuito es uno solo y uno
    /// solo es lo que falla. Apagar nada más la punta se leería como que casi
    /// lo logra.</summary>
    private void Darken()
    {
        for (int i = 0; i < dots.Count; i++)
            dots[i].color = IsGap(i) ? Gap : Off;

        for (int game = 0; game < slotBook.Length; game++)
            if (slotBook[game] != null) slotBook[game].color = LockColors.For(game);
    }

    // ====================== las dos cuerdas ======================

    /// <summary>De qué esquina del librero sale el cable.
    ///
    /// ====================== SIEMPRE DE ARRIBA, Y DEL LADO DE LA PUERTA ======================
    ///
    /// Pedido así, y las dos mitades importan. DE ARRIBA porque saliendo del
    /// centro el cable nace de la mitad del mueble, que es donde están los
    /// nichos de los libros: lo tapa, y parece que el cable sale de un libro.
    /// DEL LADO DE LA PUERTA porque desde la esquina equivocada el cable cruza
    /// el mueble entero y después todo el camino en diagonal, por encima de
    /// justo lo que hay que mirar.
    ///
    /// El borde del mueble se MIDE del sprite y no se escribe: el librero
    /// cambia de cara según contra qué pared quedó apoyado (ver
    /// `Bookshelf.SetFacing`), así que su ancho no es uno solo.</summary>
    private Vector3 FeedOrigin()
    {
        if (shelf == null) shelf = GetComponent<Bookshelf>();
        if (shelf == null) return transform.position;

        Bounds box = shelf.ShelfBounds;
        if (box.size.x <= 0.001f) return transform.position;

        bool doorToTheRight = ring == null || ring.position.x >= transform.position.x;

        return new Vector3(doorToTheRight ? box.max.x : box.min.x, box.max.y,
            transform.position.z);
    }

    private Bookshelf shelf;

    /// <summary>La del librero: viva, zigzagueando como el Lazo del
    /// jugador.</summary>
    private void DrawFeedBolt()
    {
        if (feedBolt == null || ring == null) return;

        Vector3 from = FeedOrigin();
        Vector3 to = ring.TransformPoint(points[entryCell]);

        // Quieto cuando ya cerró: una conexión hecha no tiembla. Mientras
        // falte algo, zigzaguea.
        float shake = phase == Phase.Closed ? 0f : 0.05f;

        for (int i = 0; i < feedBolt.positionCount; i++)
        {
            float t = i / (float)(feedBolt.positionCount - 1);
            Vector3 at = Vector3.Lerp(from, to, t);

            if (shake > 0f && i > 0 && i < feedBolt.positionCount - 1)
            {
                at.x += Mathf.Sin(Time.time * 41f + i * 13f) * shake;
                at.y += Mathf.Cos(Time.time * 35f + i * 9f) * shake;
            }

            feedBolt.SetPosition(i, at);
        }
    }

    /// <summary>La de los candados: la misma electricidad, pero RECTA y quieta.
    /// Dos puntos y nada que animar.</summary>
    private void DrawLockBolt()
    {
        if (lockBolt == null || ring == null) return;

        if (door == null)
        {
            lockBolt.enabled = false;
            return;
        }

        lockBolt.enabled = true;
        lockBolt.SetPosition(0, ring.position);
        lockBolt.SetPosition(1, door.LockRowPosition);
    }

    private static Sprite DotSprite
    {
        get
        {
            if (dotSprite != null) return dotSprite;

            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white);
            tex.filterMode = FilterMode.Point;
            tex.Apply();

            dotSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f), 1f);

            return dotSprite;
        }
    }
}
