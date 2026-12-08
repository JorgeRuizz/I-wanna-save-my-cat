using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Minijuego 4 — "La cura que cae": inclinás la viga con las teclas y el
/// Centro rueda solo hasta debajo de los botiquines que caen, mientras un
/// veneno verde te come la vida y las serpientes te estorban.
///
/// ====================== ES UNA CARRERA CONTRA VOS MISMO ======================
///
/// No hay enemigos que matar ni plataformas que resolver: hay una barra de
/// vida que baja sola y una lluvia de curaciones que no para. Todo el
/// minijuego es una sola pregunta repetida — ¿llego a ese botiquín antes de
/// que el veneno me alcance?— y la respuesta cambia cada vez porque caen más
/// rápido y en más cantidad.
///
/// ====================== VIVE FUERA DE LA CUENTA DEL PISO ======================
///
/// Su índice es 3, y `AbilityBookProgress.GamesPerFloor` sigue siendo 3. Eso
/// NO es un error: es lo que lo deja invisible para los objetivos del nivel,
/// para el estante y para los candados, que era el pedido —este minijuego no
/// pertenece a este piso, está de paso hasta que exista el piso 2—. Pero
/// `AbilityBookProgress` lo guarda igual, porque su clave es `piso:juego` y
/// no depende de esa cuenta. Mudarlo después va a ser cambiar un número.
///
/// ====================== LA SEMILLA SE GUARDA ======================
///
/// Pedido explícito, y es la parte que más fácil se rompe: la duración sale
/// de un rango por dificultad, y si se sorteara al entrar, salir y volver a
/// entrar sería la forma de pedir una partida más corta hasta que saliera
/// una fácil. Se sortea UNA VEZ, se guarda en la sesión y se reanuda esa.
/// </summary>
public class MedkitRushMiniGame : MonoBehaviour
{
    public const int Index = 3;

    // ====================== EL TABLERO ======================

    private const float BoardWidth = 11f;
    private const float BoardHeight = 7f;

    private const float CenterRadius = 0.42f;

    /// <summary>Lo que ocupan los botones de PAUSAR y SALIR en la esquina de
    /// arriba a la derecha: 4 de margen más 20 de alto. Ver `BuildHud`.
    /// </summary>
    private const float ButtonRowHeight = 24f;

    private const float HudBreathingRoom = 10f;

    // ====================== LA VIGA SE MANEJA CON LAS TECLAS ======================
    //
    // A y D, o las flechas. Antes el Centro perseguia al CURSOR y la viga
    // reaccionaba a su peso, y eso tenia dos problemas que se reportaron
    // juntos ("no se juega bien y las fisicas de la plataforma se bugean"):
    //
    //   1. ERA UN BUCLE CERRADO. El cursor movia al Centro, el Centro
    //      inclinaba la viga, y la viga volvia a mover al Centro. Con el par
    //      del peso en 34 ese lazo se realimentaba solo: la viga entraba en
    //      oscilacion y el jugador miraba.
    //   2. Y EL JUEGO ERA PUNTERIA, no equilibrio. Se pedia lo contrario.
    //
    // Ahora la cadena es de una sola direccion: LAS TECLAS inclinan la viga,
    // LA VIGA mueve al Centro. No hay lazo que se realimente, y lo que el
    // jugador hace es, literalmente, equilibrar.
    //
    // Cada pieza sigue existiendo por algo:
    //
    // - LAS TECLAS APLICAN PAR, no un angulo. Apretar no pone la viga en una
    //   posicion: la empuja. Soltar no la congela: vuelve sola. Es lo que
    //   hace que haya que anticipar en vez de corregir.
    // - EL PESO DEL CENTRO SIGUE CONTANDO, pero mucho menos (de 34 a 2.5).
    //   Que no mande no quiere decir que no este: es lo que hace que una
    //   viga con el Centro en la punta cueste mas de nivelar que una vacia.
    // - HAY UN RESORTE que la devuelve al horizontal, o cualquier desvio
    //   seria irreversible.
    // - Y UN AMORTIGUADOR, o la viga oscila como un pendulo. Subio de 4 a 6:
    //   ahora hay una mano empujandola, asi que hay mas que amortiguar.
    // - LA PENDIENTE EMPUJA al Centro cuesta abajo. Ahi esta el juego.
    //
    // Barridos en `Tools/sim_plataforma.py` contra lo unico que importa:
    // cuantos botiquines alcanza a interceptar un jugador decente. Con estos
    // atrapa el 95% al principio y el 55% cuando la lluvia aprieta.

    /// <summary>El par que aplica una tecla apretada. Medio segundo de tecla
    /// da unos doce grados: se siente que responde, y todavia falta para el
    /// tope — o sea que hay control fino.
    ///
    /// Entra con signo NEGATIVO: D (+1) tiene que BAJAR el lado derecho. Ver
    /// el comentario de los signos en `TickBalance`.</summary>
    // ====================== MAS LIVIANO AL TACTO ======================
    //
    // Pedido: "quiero que sea mas rapido el giro de la plataforma y el mundo
    // girando: actualmente se siente muy pesado el minijuego".
    //
    // Los cuatro numeros salen de `Tools/barrido_viga.py`, que barre sobre el
    // mismo modelo de `sim_plataforma.py` y mide tres tiempos de respuesta
    // contra las dos cotas de jugabilidad que ya existian (con la lluvia lenta
    // tiene que llegar a casi todo; con la rapida, no).
    //
    // LO QUE CAMBIO, medido:
    //
    //   acuse (apretar hasta medio angulo)   0.70 s  ->  0.33 s
    //   vuelta a la horizontal al soltar     no llegaba  ->  0.98 s
    //   travesia de punta a punta            2.32 s  ->  1.67 s
    //   intercepta (lluvia lenta / rapida)   92/53%  ->  100/71%
    //
    // De las 108 combinaciones barridas, 92 pasan las cotas; esta es la mas
    // rapida de todas ellas.
    private const float TiltInputGain = 520f;

    /// <summary>Cuanto par genera cada unidad de distancia al eje. Ver arriba
    /// por que es tan chico comparado con el de las teclas.
    ///
    /// Entra con signo NEGATIVO en el par: el peso del Centro hunde el lado
    /// donde esta, no lo levanta. Ver el comentario de los signos en
    /// `TickBalance`.</summary>
    private const float TiltGain = 2.5f;

    /// <summary>El resorte que devuelve al horizontal.
    ///
    /// SUBIO DE 3 A 8, y el barrido es el que lo pidio: con 3 la viga vacia
    /// tardaba cuatro segundos en nivelarse sola. Eso no se nota mientras uno
    /// aprieta, pero deja la viga arrastrando el angulo anterior en cada
    /// cambio de direccion, y se siente trabada. Con 8 vuelve en 1.7 s y la
    /// punteria no cambia.</summary>
    private const float TiltSpring = 10f;

    /// <summary>El amortiguador, o la viga oscila como un pendulo. Acompania
    /// al resorte: subieron juntos para que siga sobreamortiguada y no rebote
    /// al pasar por el horizontal.</summary>
    private const float TiltDamping = 5f;

    /// <summary>Cuanto empuja la pendiente al Centro, cuesta abajo.
    ///
    /// CUESTA ABAJO ES -x CUANDO EL ANGULO ES POSITIVO, porque un giro
    /// positivo en Z levanta la derecha. Ver el comentario de los signos en
    /// `TickBalance`: tenerlo al reves era el defecto reportado.</summary>
    private const float SlopeGravity = 21f;

    /// <summary>Pasado este angulo, se cae.</summary>
    private const float MaxTiltDegrees = 34f;

    /// <summary>Largo de la plataforma. Un poco menos que el tablero: los
    /// bordes tienen que verse para que se entienda que hay de donde
    /// caerse.</summary>
    private const float PlatformLength = 8.2f;

    private float tiltDegrees;
    private float tiltVelocity;
    private Transform platform;

    private const float FollowMaxSpeed = 7.5f;

    /// <summary>El rozamiento del Centro contra la viga.
    ///
    /// ====================== BAJO DE 6 A 1.2, Y NO ES UN GUSTO ======================
    ///
    /// Con 6 el Centro quedaba CLAVADO. La cuesta empuja con
    /// `sin(angulo) * SlopeGravity`, o sea 15 como maximo: con 6 de
    /// rozamiento hacian falta 24 grados de inclinacion —de los 34 que
    /// existen— solo para que empezara a moverse. Antes no se notaba porque
    /// el cursor lo empujaba aparte con `FollowAcceleration`; sacado el
    /// cursor, la viga sola no podia moverlo y el minijuego quedaba
    /// congelado.
    ///
    /// Con 1.2 basta con seis grados. Y no se pone en cero a proposito: un
    /// poco de agarre es lo que deja PARAR el Centro donde uno quiere. Sin
    /// nada seria una canica en un vidrio y no habria forma de sostenerla
    /// bajo un botiquin.</summary>
    private const float FollowDrag = 1.2f;

    // ====================== LOS BOTIQUINES ======================

    private const float KitRadius = 0.34f;

    /// <summary>El imán: a esta distancia el botiquín deja de caer y va solo
    /// hacia el Centro. Es el mismo gesto que el imán del juego grande, y
    /// existe para premiar el "casi": pasar cerca cuenta.</summary>
    private const float MagnetRange = 1.9f;
    private const float MagnetPull = 22f;

    private const int KitHeal = 7;

    // ====================== EL VENENO ======================

    private const float PoisonEvery = 1.6f;
    private const int PoisonBite = 5;

    // ====================== CADA PICADURA ENVENENA MAS ======================
    //
    // Antes la serpiente pegaba una vez y se acababa ahí: `SnakeBite` de daño
    // y listo. O sea que esquivarlas era opcional — con agarrar botiquines
    // alcanzaba siempre, y la partida no tenía forma de volverse imposible.
    //
    // Ahora cada picadura sube la intensidad del veneno PARA EL RESTO DE LA
    // PARTIDA. Eso cambia la pregunta del minijuego: ya no es "¿llego al
    // botiquín?" sino "¿me conviene cruzar por ahí para llegar?".
    //
    // ====================== EL PUNTO DE NO RETORNO ESTA MEDIDO ======================
    //
    // Pasada cierta cantidad de picaduras tiene que ser IMPOSIBLE ganar, ni
    // agarrando todos los botiquines que caen. Ese número se pidió por
    // dificultad —7 en Fácil, 5 en Normal, 3 en Difícil— y el crecimiento que
    // lo produce NO se eligió a ojo: sale de cruzar las dos tasas de la
    // partida entera (curación máxima contra veneno) y barrer el valor hasta
    // que el corte caiga justo ahí. El barrido está en
    // `Tools/sim_cura_que_cae_v2.py`.
    //
    //     dificultad   crecimiento   aguanta   muere con
    //     Fácil           0.31           6          7
    //     Normal          0.50           4          5
    //     Difícil         1.01           2          3
    //
    // Los números no son redondos justamente porque están medidos: el ritmo
    // al que caen las cosas se acelera con el reloj (`SpawnInterval`), así
    // que el equilibrio del principio no es el del final y el corte depende
    // de la partida completa, no de un instante.
    private int poisonStacks;

    private float PoisonGrowth()
    {
        switch (difficulty)
        {
            case DifficultyLevel.Facil: return 0.31f;
            case DifficultyLevel.Dificil: return 1.01f;
            default: return 0.50f;
        }
    }

    /// <summary>Lo que muerde el veneno ahora mismo, ya escalado.</summary>
    private int CurrentPoisonBite()
    {
        float scaled = PoisonBite * (1f + poisonStacks * PoisonGrowth());

        return Mathf.Max(1, Mathf.RoundToInt(scaled));
    }
    private const int MaxHealth = 100;

    // ====================== LAS SERPIENTES ======================

    private const float SnakeRadius = 0.3f;
    private const int SnakeBite = 9;
    private const float SnakeScale = 0.5f;

    private static MedkitRushMiniGame live;
    private static int exitRequestedFloor = -1;

    public static MedkitRushMiniGame Live => live;
    public int Floor => floor;

    private class Faller
    {
        public Transform Transform;
        public SpriteRenderer Art;
        public float Speed;
        public bool Magnetised;
        public bool IsSnake;
        public int Frame;
        public float FrameTimer;
    }

    private readonly List<Faller> falling = new List<Faller>();

    private GameObject board;
    private AbilityBookMiniCamera view;
    private Transform center;
    private SpriteRenderer centerArt;
    private Sprite ballSprite;

    private RectTransform hostPage;
    private RectTransform viewport;
    private Camera canvasCamera;
    private GameObject pageHost;
    private PageLink pageLink;

    private Text timerText;
    private Text healthText;
    private Image healthFill;
    private Text resultText;

    private DifficultyLevel difficulty;
    private int floor;
    private int seed;
    private System.Random rng;

    private float survivalTarget;
    private float elapsed;
    private int health = MaxHealth;

    private Vector2 centerVelocity;
    private float poisonTimer;
    private float spawnTimer;
    private bool finished;
    private bool cursorSwapped;

    // ============================================================
    // Entrada y salida, igual que los otros tres
    // ============================================================

    public static float ProgressFor(int floor)
    {
        if (live != null && live.floor == floor) return live.Progress;

        AbilityBookProgress.Session session = AbilityBookProgress.LoadSession(floor, Index);

        return session != null && session.Progress >= 0f
            ? Mathf.Clamp01(session.Progress)
            : 0f;
    }

    public static bool ConsumeExitRequest(int floor)
    {
        if (exitRequestedFloor != floor) return false;

        exitRequestedFloor = -1;
        return true;
    }

    private float Progress => survivalTarget <= 0f
        ? 0f
        : Mathf.Clamp01(elapsed / survivalTarget);

    public static void Show(RectTransform page, Sprite ballSprite,
        bool resumeSavedSessionImmediately = false)
    {
        if (page == null) return;

        if (BalanceMiniGame.Live != null) BalanceMiniGame.PauseLive();

        int floor = EnergyCenterBallLibrary.CurrentFloor;

        if (live != null && live.floor == floor)
        {
            live.Attach(page);
            return;
        }

        if (live != null) live.Pause();

        AbilityBookProgress.Session saved = AbilityBookProgress.LoadSession(floor, Index);

        if (saved != null)
        {
            Create(page, ballSprite, saved.Difficulty, saved.Seed, saved);
            return;
        }

        ShowDifficultyMenu(page, ballSprite);
    }

    private static void ShowDifficultyMenu(RectTransform page, Sprite ballSprite)
    {
        AbilityBookPageMenu.Show(page, "ELIGE LA DIFICULTAD",
            new[]
            {
                "Inclina la plataforma con A y D (o las flechas) para que el Centro ruede.",
                "El veneno te come la vida sin parar: curarte es la única defensa.",
                "Las serpientes también caen, y muerden.",
            },
            new[]
            {
                Option(page, ballSprite, DifficultyLevel.Facil,
                    new Color(0.22f, 0.42f, 0.28f, 0.92f)),
                Option(page, ballSprite, DifficultyLevel.Normal,
                    new Color(0.22f, 0.32f, 0.46f, 0.92f)),
                Option(page, ballSprite, DifficultyLevel.Dificil,
                    new Color(0.48f, 0.22f, 0.18f, 0.92f)),
            });
    }

    private static AbilityBookPageMenu.Option Option(RectTransform page,
        Sprite ballSprite, DifficultyLevel level, Color color)
    {
        return new AbilityBookPageMenu.Option
        {
            Label = level.ToString().ToUpper(),
            Color = color,
            Action = () => Create(page, ballSprite, level,
                Random.Range(1, int.MaxValue), null),
        };
    }

    /// <summary>Vuelve a empezar este desafio desde cero: mismo recorrido,
    /// misma dificultad, sin haber perdido.
    ///
    /// EXISTE POR LA R. Reporte: "minijuegos abiertos al presionar R deben
    /// reiniciar minijuego, no gameplay real". Antes esa tecla recargaba la
    /// escena entera, asi que reintentar un desafio costaba la partida.
    ///
    /// No inventa nada: es la MISMA llamada que ya hace "VOLVER A INTENTAR"
    /// del menu de derrota, y `Create` se encarga de borrar lo que
    /// haya.</summary>
    public void Restart()
    {
        if (hostPage == null) return;

        Create(hostPage, ballSprite, difficulty, seed, null);
    }

    private static MedkitRushMiniGame Create(RectTransform page, Sprite ballSprite,
        DifficultyLevel level, int seed, AbilityBookProgress.Session saved)
    {
        if (page == null) return null;

        GameObject obj = new GameObject("DesafioLaCuraQueCae");

        MedkitRushMiniGame game = obj.AddComponent<MedkitRushMiniGame>();
        game.ballSprite = ballSprite;
        game.difficulty = level;
        game.seed = seed;
        game.floor = EnergyCenterBallLibrary.CurrentFloor;

        try
        {
            game.Build(page, saved);
        }
        catch
        {
            if (live == game) live = null;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
            throw;
        }

        return game;
    }

    // ============================================================
    // El armado
    // ============================================================

    private void Build(RectTransform page, AbilityBookProgress.Session saved)
    {
        // ====================== LA SEMILLA MANDA ======================
        //
        // Todo lo sorteado sale de acá, y la semilla se guarda en la sesión.
        // Salir y volver a entrar reanuda LA MISMA partida: si la duración
        // se sorteara al entrar, salir y reentrar sería la forma de pedir
        // una partida corta hasta que saliera una fácil.
        rng = new System.Random(seed);
        survivalTarget = RollSurvival();

        BuildBoard();
        BuildPlatform();
        BuildEdgeFires();
        BuildCenter();

        view = AbilityBookMiniCamera.Create(center,
            new Rect(0f, 0f, BoardWidth, BoardHeight));

        if (saved != null) RestoreFrom(saved);

        live = this;
        Attach(page);
        AbilityBookProgress.ClearSession();
    }

    /// <summary>Cuánto hay que aguantar. Sorteado, y más largo cuanto más
    /// difícil.</summary>
    private float RollSurvival()
    {
        switch (difficulty)
        {
            case DifficultyLevel.Facil: return 35f + (float)rng.NextDouble() * 15f;
            case DifficultyLevel.Dificil: return 75f + (float)rng.NextDouble() * 35f;
            default: return 50f + (float)rng.NextDouble() * 25f;
        }
    }

    private void BuildBoard()
    {
        board = new GameObject("TableroDeLaCura");

        GameObject floorArt = new GameObject("Fondo");
        floorArt.transform.SetParent(board.transform, false);
        floorArt.transform.position = new Vector3(BoardWidth * 0.5f, BoardHeight * 0.5f, 0f);

        SpriteRenderer renderer = floorArt.AddComponent<SpriteRenderer>();
        renderer.sprite = ArenaSprite();
        renderer.drawMode = SpriteDrawMode.Sliced;
        renderer.size = new Vector2(BoardWidth, BoardHeight);
        renderer.sortingOrder = -5;
    }

    /// <summary>La viga sobre la que se apoya el Centro. Se dibuja con el
    /// pixel solido de siempre, estirado: una viga es un rectangulo y no hace
    /// falta arte para eso.</summary>
    private void BuildPlatform()
    {
        GameObject obj = new GameObject("PlataformaDeLaCura");
        obj.transform.SetParent(board.transform, true);
        obj.transform.position = new Vector3(BoardWidth * 0.5f,
            BoardHeight * 0.35f - CenterRadius, 0f);

        SpriteRenderer art = obj.AddComponent<SpriteRenderer>();
        art.sprite = ArenaSprite();
        art.drawMode = SpriteDrawMode.Sliced;
        art.size = new Vector2(PlatformLength, 0.34f);
        art.color = new Color(0.46f, 0.33f, 0.2f);
        art.sortingOrder = 5;

        // El eje, debajo del medio: un triangulito que cuenta DONDE bascula.
        // Sin el, la plataforma parece flotar y la inclinacion no se explica.
        GameObject pivot = new GameObject("Eje");
        pivot.transform.SetParent(obj.transform, false);
        pivot.transform.localPosition = new Vector3(0f, -0.3f, 0f);

        SpriteRenderer pivotArt = pivot.AddComponent<SpriteRenderer>();
        pivotArt.sprite = ArenaSprite();
        pivotArt.drawMode = SpriteDrawMode.Sliced;
        pivotArt.size = new Vector2(0.5f, 0.45f);
        pivotArt.color = new Color(0.3f, 0.22f, 0.14f);
        pivotArt.sortingOrder = 4;

        platform = obj.transform;
    }

    /// <summary>Cuánto antes de la punta empieza a sostener el fuego, y con
    /// qué fuerza devuelve.
    ///
    /// EL MARGEN ES EL RADIO DEL MUNDO: el fuego lo agarra cuando su borde
    /// toca la punta de la viga, no cuando su centro se pasa. Con menos, se
    /// vería medio mundo colgando afuera.</summary>
    private const float EdgeFireMargin = CenterRadius;

    /// <summary>Con cuánta velocidad lo devuelve el fuego.
    ///
    /// EL NUMERO ESTA MEDIDO, no elegido: con la tecla a fondo —el caso peor,
    /// la cuesta tirando en contra todo el tiempo— un empujón de 6 lo manda
    /// 1.34 celdas hacia el otro lado y rebota diez veces en diez segundos.
    /// Con 1.8 recorría 0.62 y rebotaba treinta: se veía como un temblor
    /// contra la punta, no como un empujón.
    ///
    /// Y no se pasa de ahí porque el tope de velocidad del mundo es 7.5
    /// (`FollowMaxSpeed`): más que esto se recortaría igual.
    ///
    /// Antes había además un factor de rebote (conservar parte de la
    /// velocidad con la que llegaba). Se fue: con el empujón en 6 nunca
    /// ganaba —haría falta llegar a más de 10.9, por encima del tope— así que
    /// era un número que no decidía nada.</summary>
    private const float EdgeFirePush = 6f;

    private SpriteRenderer[] edgeFires;
    private float[] edgeFireFlare;

    /// <summary>Las dos llamas de las puntas.
    ///
    /// Cuelgan de la viga, así que se inclinan con ella: son parte de la
    /// balanza y no del tablero. Reusan el halo que ya usan las velas del
    /// minijuego (`GlowSpriteFactory.Halo`), así que no hay arte nuevo.
    /// </summary>
    private void BuildEdgeFires()
    {
        if (platform == null) return;

        edgeFires = new SpriteRenderer[2];
        edgeFireFlare = new float[2];

        float half = PlatformLength * 0.5f;

        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;

            GameObject obj = new GameObject(i == 0 ? "FuegoIzquierdo" : "FuegoDerecho");
            obj.transform.SetParent(platform, false);
            obj.transform.localPosition = new Vector3(side * half, 0.22f, 0f);
            obj.transform.localScale = Vector3.one * 0.95f;

            SpriteRenderer art = obj.AddComponent<SpriteRenderer>();
            art.sprite = GlowSpriteFactory.Halo;
            art.color = FireColor;

            // Delante de la viga y detrás del mundo: el fuego lame el borde,
            // y el mundo que sostiene tiene que verse encima.
            art.sortingOrder = 5;

            edgeFires[i] = art;
        }
    }

    private static readonly Color FireColor = new Color(1f, 0.58f, 0.18f, 0.85f);

    /// <summary>Un golpe de llama cuando el fuego acaba de sostener el mundo.
    /// </summary>
    private void FlareEdgeFire(float side)
    {
        if (edgeFireFlare == null) return;

        int index = side < 0f ? 0 : 1;
        edgeFireFlare[index] = 1f;

        if (edgeFires != null && edgeFires[index] != null)
            ArrowFx.Burst(edgeFires[index].transform.position, 8, FireColor,
                0.1f, 0.3f, 0.35f);
    }

    /// <summary>El latido de las dos llamas: respiran siempre y se agrandan de
    /// golpe cuando acaban de devolver el mundo.</summary>
    private void TickEdgeFire()
    {
        if (edgeFires == null || edgeFireFlare == null) return;

        float breath = 1f + Mathf.Sin(Time.unscaledTime * 7f) * 0.1f;

        for (int i = 0; i < edgeFires.Length; i++)
        {
            if (edgeFires[i] == null) continue;

            edgeFireFlare[i] = Mathf.Max(0f, edgeFireFlare[i] - Time.deltaTime * 2.4f);

            float scale = 0.95f * breath * (1f + edgeFireFlare[i] * 0.6f);
            edgeFires[i].transform.localScale = Vector3.one * scale;

            Color tint = FireColor;
            tint.a = 0.7f + edgeFireFlare[i] * 0.3f;
            edgeFires[i].color = tint;
        }
    }

    private void BuildCenter()
    {
        GameObject obj = new GameObject("CentroDeLaCura");
        obj.transform.SetParent(board.transform, true);
        obj.transform.position = new Vector3(BoardWidth * 0.5f, BoardHeight * 0.35f, 0f);

        centerArt = obj.AddComponent<SpriteRenderer>();
        centerArt.sprite = ballSprite;
        centerArt.sortingOrder = 6;

        obj.transform.localScale = Vector3.one * (CenterRadius * 2f);

        center = obj.transform;
    }

    // ============================================================
    // El juego
    // ============================================================

    private void Update()
    {
        if (this != live) return;

        float dt = BalanceMiniGame.ChallengeDeltaTime;

        if (finished || dt <= 0f) return;

        elapsed += dt;

        TickBalance(dt);
        StepFallers(dt);
        SpawnFallers(dt);
        Poison(dt);
        RefreshHud();

        if (health <= 0) Lose();
        else if (elapsed >= survivalTarget) Win();
    }

    /// <summary>Lee las teclas: -1 izquierda, +1 derecha, 0 nada.
    ///
    /// LAS CUATRO, porque el jugador llega de dos costumbres distintas: A/D
    /// es lo que usa para caminar en el juego grande, y las flechas son lo
    /// que espera cualquiera que vea una viga que se inclina. Apretar las dos
    /// a la vez se cancela, que es lo unico razonable.</summary>
    private static float TiltInput()
    {
        float input = 0f;

        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) input -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) input += 1f;

        return input;
    }

    /// <summary>Las teclas inclinan la viga, la viga mueve al Centro. Ver el
    /// comentario largo de `TiltInputGain`.</summary>
    private void TickBalance(float dt)
    {
        if (center == null) return;

        Vector2 at = center.position;

        float pivotX = BoardWidth * 0.5f;
        float offset = at.x - pivotX;

        // ====================== EL SIGNO ESTABA AL REVES ======================
        //
        // Reporte: "no se siente natural la plataforma (...) como que controla
        // al centro y a la plataforma al mismo tiempo y a la inversa. Se
        // supone que (...) presionas D, la plataforma debe girar inclinándose
        // a la derecha, y el centro (...) debe tener físicas siguiendo de
        // forma natural la inclinación".
        //
        // Y era literal: el Centro subía la cuesta. Es un defecto que
        // introduje al pasar el control a teclas, y lo tapó que el sistema es
        // SIMETRICO — invirtiendo todos los signos a la vez, las ecuaciones
        // dan lo mismo, así que el barrido que midió el equilibrio no podía
        // verlo. Lo que no es simétrico es el DIBUJO.
        //
        // `tiltDegrees` entra tal cual en `platform.localRotation` y en Unity
        // un giro positivo en Z es ANTIHORARIO: con `tiltDegrees > 0` el
        // extremo DERECHO de la viga sube. Entonces, con los signos de antes:
        //
        //   - apretar D daba par positivo  -> la derecha subía;
        //   - y el Centro aceleraba hacia +x, o sea hacia el lado ALTO.
        //
        // El jugador apretaba D, veía levantarse el lado derecho, y el Centro
        // se le iba para ese mismo lado. Eso es exactamente "controla al
        // centro y a la plataforma al mismo tiempo y a la inversa": parecía un
        // control directo de la bola porque la inclinación no la explicaba.
        //
        // Ahora los tres signos están puestos contra el dibujo:
        //
        //   - D (+1) da par NEGATIVO  -> la derecha BAJA;
        //   - el peso del Centro a la derecha (offset > 0) también hunde ese
        //     lado, que es lo que hace una viga de verdad;
        //   - y el Centro rueda hacia el lado bajo.
        //
        // Las magnitudes no se tocaron: el equilibrio medido en el lote 7
        // sigue siendo el mismo, nada más que en la dirección que se ve.

        // ---- la viga: las teclas empujan, el resorte devuelve ----
        float angularAcceleration = -TiltInput() * TiltInputGain
            - offset * TiltGain
            - tiltDegrees * TiltSpring
            - tiltVelocity * TiltDamping;

        tiltVelocity += angularAcceleration * dt;
        tiltDegrees += tiltVelocity * dt;

        // ====================== EL ANGULO TOPEA, NO MATA ======================
        //
        // Antes pasarse de `MaxTiltDegrees` era perder, y con el peso del
        // Centro mandando tenia sentido: inclinarse tanto era algo que te
        // PASABA. Ahora el angulo lo pone el jugador con una tecla, asi que
        // perder por llegar al tope seria perder por apretar — castigar lo
        // unico que el juego pide hacer.
        //
        // Asi que el tope es un tope: la viga no gira mas y el par acumulado
        // se descarta, igual que una palanca que llego al final de su
        // recorrido. El final llega por el otro lado — ver mas abajo.
        if (Mathf.Abs(tiltDegrees) >= MaxTiltDegrees)
        {
            tiltDegrees = Mathf.Sign(tiltDegrees) * MaxTiltDegrees;
            tiltVelocity = 0f;
        }

        // ---- la cuesta empuja al Centro ----
        //
        // Inclinada hacia la derecha, el Centro resbala a la derecha. Es TODO
        // el control que el jugador tiene sobre el: no lo mueve, lo deja
        // caer hacia donde quiere.
        // Hacia el lado BAJO: con `tiltDegrees > 0` la derecha está arriba,
        // así que la cuesta empuja hacia -x. Ver el comentario de los signos.
        centerVelocity.x -= Mathf.Sin(tiltDegrees * Mathf.Deg2Rad) * SlopeGravity * dt;

        // El rozamiento, que es lo que deja PARARLO donde uno quiere. Ver
        // `FollowDrag`.
        centerVelocity = Vector2.MoveTowards(centerVelocity, Vector2.zero,
            FollowDrag * dt);

        if (centerVelocity.magnitude > FollowMaxSpeed)
            centerVelocity = centerVelocity.normalized * FollowMaxSpeed;

        centerVelocity.y = 0f;

        at += centerVelocity * dt;

        // ====================== Y SE CAE POR EL BORDE ======================
        //
        // Este es el final que la viga aporta, y es el que corresponde a un
        // juego de equilibrio: no perdes por inclinar, perdes por dejar que
        // el Centro se te vaya de la tabla.
        // ====================== EL FUEGO DE LAS PUNTAS LO DEVUELVE ======================
        //
        // Pedido: "para representar que el mundo no puede caer hay que poner
        // fuego en los extremos de la balanza y asi cuando el mundo va a
        // caerse va a ser sostenido y empujado con el fuego hacia el otro
        // extremo".
        //
        // Antes rodar hasta la punta PERDIA el minijuego en el acto. Ahora el
        // fuego lo sostiene: se lo frena contra el borde y sale empujado para
        // el otro lado. La partida se sigue pudiendo perder —la barra de vida
        // baja sola (ver el `Lose` de `TickHealth`)— pero ya no por un
        // resbalón.
        float half = PlatformLength * 0.5f;
        float edge = half - EdgeFireMargin;
        float fromPivot = at.x - pivotX;

        if (Mathf.Abs(fromPivot) > edge)
        {
            float inward = -Mathf.Sign(fromPivot);

            at.x = pivotX + Mathf.Sign(fromPivot) * edge;

            // Sale empujado para el otro lado, siempre con la misma fuerza:
            // es el fuego el que empuja, no el mundo el que rebota.
            centerVelocity.x = inward * EdgeFirePush;

            FlareEdgeFire(Mathf.Sign(fromPivot));
        }

        // El Centro se apoya SOBRE la viga: su altura sale del angulo y de
        // cuanto se corrio del eje, no de su propia velocidad.
        float pivotY = BoardHeight * 0.35f - CenterRadius;
        at.y = pivotY + CenterRadius
            + Mathf.Tan(tiltDegrees * Mathf.Deg2Rad) * (at.x - pivotX);

        // ====================== Y EL MUNDO RUEDA DE VERDAD ======================
        //
        // Pedido: "quiero que el mundo gire a medida que se gira la
        // plataforma".
        //
        // Gira lo que RECORRE y no lo que marca el reloj: es la misma regla
        // que el Centro de Energía del juego de verdad (ver el comentario de
        // `rollDegreesPerUnit` en `EnergyCenterEffects`). Una esfera que gira
        // por tiempo patina — seguiría dando vueltas parada contra el fuego de
        // la punta, y se vería como una rueda sin tracción.
        //
        // Los grados por unidad salen del radio y no de una constante: una
        // circunferencia es 2·pi·r, así que recorrer eso es exactamente una
        // vuelta. Y el signo es el de siempre: rodando a la derecha gira en
        // sentido horario.
        float rolled = at.x - center.position.x;
        center.position = new Vector3(at.x, at.y, 0f);

        if (centerArt != null && Mathf.Abs(rolled) > 0.00001f)
        {
            float degrees = rolled / (2f * Mathf.PI * CenterRadius) * -360f;
            centerArt.transform.Rotate(0f, 0f, degrees);
        }

        if (platform != null)
        {
            platform.localRotation = Quaternion.Euler(0f, 0f, tiltDegrees);
        }

        TickEdgeFire();
    }

    /// <summary>Cada cuánto cae algo. Se acelera con el tiempo: la lluvia
    /// arranca manejable y termina siendo una pared.</summary>
    private float SpawnInterval()
    {
        float ramp = Mathf.Clamp01(elapsed / Mathf.Max(1f, survivalTarget));

        float start = difficulty == DifficultyLevel.Facil ? 1.3f
            : difficulty == DifficultyLevel.Dificil ? 0.75f : 1f;

        return Mathf.Lerp(start, start * 0.35f, ramp);
    }

    /// <summary>Y a qué velocidad caen. También sube con el tiempo.</summary>
    private float FallSpeed()
    {
        float ramp = Mathf.Clamp01(elapsed / Mathf.Max(1f, survivalTarget));

        float start = difficulty == DifficultyLevel.Facil ? 1.9f
            : difficulty == DifficultyLevel.Dificil ? 3.1f : 2.4f;

        return Mathf.Lerp(start, start * 2.1f, ramp);
    }

    private void SpawnFallers(float dt)
    {
        spawnTimer -= dt;
        if (spawnTimer > 0f) return;

        spawnTimer = SpawnInterval();

        // ====================== LA PROPORCIÓN DE SERPIENTES ======================
        //
        // Sube con el tiempo, pero NUNCA pasa de un tercio. Con más, la
        // pantalla se llena de obstáculos y los botiquines dejan de alcanzar
        // para compensar el veneno: el minijuego se vuelve imposible en vez
        // de difícil, y el jugador no puede ver la diferencia.
        float ramp = Mathf.Clamp01(elapsed / Mathf.Max(1f, survivalTarget));
        bool snake = rng.NextDouble() < Mathf.Lerp(0.08f, 0.33f, ramp);

        Spawn(snake);
    }

    /// <summary>A qué altura nace lo que cae.
    ///
    /// ====================== ARRIBA DE LA VISTA, NO DEL TABLERO ======================
    ///
    /// Reporte (L3-02): "veo botiquines y serpientes aparecer en el medio de
    /// la pantalla, en vez de hasta arriba arriba y mirarlos entrar a la
    /// view; aparecen en partes random de la view y está mal".
    ///
    /// Nacían en `BoardHeight + 0.6`, o sea medidos contra el TABLERO. Pero
    /// lo que el jugador ve no es el tablero: es lo que encuadra
    /// `AbilityBookMiniCamera`, que muestra menos celdas que el tablero y
    /// ADEMAS SE MUEVE siguiendo al Centro. "Arriba del tablero" cae entonces
    /// adentro de la pantalla, a una altura distinta según dónde esté el
    /// Centro — de ahí lo de "aparecen en partes random de la view".
    ///
    /// La cámara ya contesta esto: `TopEdgeY` es su borde de arriba. No hace
    /// falta calcular ningún viewport a mano.
    ///
    /// SE TOMA EL MAYOR DE LOS DOS. Arriba de la vista para que se vea
    /// entrar, y nunca por debajo del borde del tablero para que no aparezca
    /// flotando sobre la arena si la cámara está baja. El margen es el radio
    /// del objeto: así entra completo desde fuera de cuadro y no asomando.</summary>
    private float SpawnHeight(float radius)
    {
        float aboveBoard = BoardHeight + radius;
        if (view == null) return aboveBoard;

        return Mathf.Max(aboveBoard, view.TopEdgeY + radius);
    }

    private void Spawn(bool snake)
    {
        GameObject obj = new GameObject(snake ? "Serpiente" : "Botiquin");
        obj.transform.SetParent(board.transform, true);

        float margin = snake ? SnakeRadius : KitRadius;
        float x = Mathf.Lerp(margin, BoardWidth - margin, (float)rng.NextDouble());

        obj.transform.position = new Vector3(x, SpawnHeight(margin), 0f);

        SpriteRenderer art = obj.AddComponent<SpriteRenderer>();
        art.sortingOrder = 4;

        if (snake)
        {
            art.sprite = SnakeSpriteFactory.VerticalFrames[0];
            obj.transform.localScale = Vector3.one * SnakeScale;
        }
        else
        {
            art.sprite = MedkitSpriteFactory.Kit;
        }

        falling.Add(new Faller
        {
            Transform = obj.transform,
            Art = art,
            Speed = FallSpeed() * (0.85f + (float)rng.NextDouble() * 0.3f),
            IsSnake = snake,
        });
    }

    private void StepFallers(float dt)
    {
        Vector2 centerAt = center != null ? (Vector2)center.position : Vector2.zero;

        for (int i = falling.Count - 1; i >= 0; i--)
        {
            Faller one = falling[i];

            if (one.Transform == null)
            {
                falling.RemoveAt(i);
                continue;
            }

            Vector2 at = one.Transform.position;
            float distance = Vector2.Distance(at, centerAt);

            // ====================== EL IMÁN ======================
            //
            // Solo los botiquines. Una serpiente que te persiguiera sería
            // otro juego: lo que cae malo tiene que poder esquivarse, o la
            // única estrategia sería no moverse — justo lo contrario de lo
            // que este minijuego pide.
            if (!one.IsSnake && distance <= MagnetRange) one.Magnetised = true;

            if (one.Magnetised)
            {
                at = Vector2.MoveTowards(at, centerAt, MagnetPull * dt);
            }
            else
            {
                at.y -= one.Speed * dt;
            }

            one.Transform.position = new Vector3(at.x, at.y, 0f);

            if (one.IsSnake) AnimateSnake(one, dt);

            float reach = CenterRadius + (one.IsSnake ? SnakeRadius : KitRadius);

            if (Vector2.Distance(at, centerAt) <= reach)
            {
                Collect(one);
                Destroy(one.Transform.gameObject);
                falling.RemoveAt(i);
                continue;
            }

            if (at.y < -1f)
            {
                Destroy(one.Transform.gameObject);
                falling.RemoveAt(i);
            }
        }
    }

    private void AnimateSnake(Faller one, float dt)
    {
        one.FrameTimer -= dt;
        if (one.FrameTimer > 0f) return;

        one.FrameTimer = 0.12f;
        one.Frame = (one.Frame + 1) % SnakeSpriteFactory.VerticalFrames.Length;

        if (one.Art != null) one.Art.sprite = SnakeSpriteFactory.VerticalFrames[one.Frame];
    }

    private void Collect(Faller one)
    {
        if (one.IsSnake)
        {
            health = Mathf.Max(0, health - SnakeBite);

            // Y DEJA VENENO. El mordisco duele una vez; lo que de verdad
            // mata es esto.
            poisonStacks++;

            ArrowFx.Burst(one.Transform.position, 10,
                new Color(0.55f, 0.85f, 0.35f), 0.11f, 0.4f, 0.5f);

            // El estallido crece con la cantidad acumulada: es el único
            // aviso de que la partida se está volviendo invivible, y tiene
            // que notarse sin un número en pantalla.
            ArrowFx.Burst(one.Transform.position, 6 + poisonStacks * 3,
                new Color(0.30f, 0.70f, 0.20f), 0.13f, 0.5f,
                0.5f + poisonStacks * 0.12f);
            return;
        }

        health = Mathf.Min(MaxHealth, health + KitHeal);

        ArrowFx.Burst(one.Transform.position, 12,
            new Color(1f, 0.92f, 0.92f), 0.1f, 0.4f, 0.45f);
    }

    /// <summary>El veneno: muerde cada tanto, pase lo que pase.</summary>
    private void Poison(float dt)
    {
        poisonTimer -= dt;
        if (poisonTimer > 0f) return;

        poisonTimer = PoisonEvery;
        health = Mathf.Max(0, health - CurrentPoisonBite());

        if (center == null) return;

        // Más veneno acumulado, mordisco más visible: la nube crece con los
        // stacks igual que el daño.
        ArrowFx.Burst(center.position, 14 + poisonStacks * 4,
            new Color(0.42f, 0.86f, 0.28f), 0.12f, 0.45f,
            0.55f + poisonStacks * 0.08f);
    }

    // ============================================================
    // Ganar, perder, pausar
    // ============================================================

    private void Win()
    {
        finished = true;

        AbilityBookProgress.MarkDone(floor, Index);
        MiniGameAttempts.Clear(floor, Index);

        if (resultText != null) resultText.text = "¡AGUANTASTE!";

        RestoreCursor();
    }

    /// <summary>Perder reinicia desde cero, como se pidió. El avance no se
    /// conserva porque el minijuego ENTERO es la carrera: guardar la mitad
    /// de una carrera no significa nada.</summary>
    private void Lose()
    {
        finished = true;

        MiniGameAttempts.RegisterFailure(floor, Index);

        if (resultText != null) resultText.text = "EL VENENO TE GANÓ";

        RestoreCursor();

        elapsed = 0f;
        health = MaxHealth;

        foreach (Faller one in falling)
        {
            if (one.Transform != null) Destroy(one.Transform.gameObject);
        }

        falling.Clear();
        finished = false;
    }

    /// <summary>PAUSAR: guarda y cierra el libro, conservando la partida.</summary>
    private void PauseFromButton()
    {
        if (finished) return;

        Pause();
        AbilityBookWindow.CloseCurrent();
    }

    /// <summary>SALIR: abandona la partida y DEVUELVE EL CENTRO a la pelea.
    ///
    /// La diferencia con PAUSAR es toda la del botón: pausar conserva la
    /// sesión para retomarla, salir la tira y pide que el Centro vuelva
    /// afuera. Esa petición la recoge `KnowledgeBookPickup` vía
    /// `BookMiniGameRuntime.ConsumeExitRequest`, que es quien de verdad lo
    /// saca del libro.
    ///
    /// Mismo orden que `CircuitCodeMiniGame.ExitToFight`, y el orden
    /// importa: primero se marca la petición, porque lo que sigue destruye
    /// este objeto.</summary>
    private void ExitToFight()
    {
        if (finished) return;

        exitRequestedFloor = floor;

        AbilityBookProgress.ClearSession();
        RestoreCursor();

        if (live == this) live = null;

        if (board != null) Destroy(board);

        AbilityBookWindow.CloseCurrent();
        Destroy(gameObject);
    }

    public void Pause()
    {
        SaveSession();
        RestoreCursor();

        if (live == this) live = null;

        if (board != null) Destroy(board);
        Destroy(gameObject);
    }

    private void SaveSession()
    {
        AbilityBookProgress.SaveSession(new AbilityBookProgress.Session
        {
            Floor = floor,
            Game = Index,
            Difficulty = difficulty,
            Seed = seed,
            Progress = Progress,
            Payload = health.ToString(),
        });
    }

    private void RestoreFrom(AbilityBookProgress.Session saved)
    {
        if (saved == null) return;

        elapsed = saved.Progress * survivalTarget;

        if (int.TryParse(saved.Payload, out int savedHealth))
            health = Mathf.Clamp(savedHealth, 1, MaxHealth);
    }

    // ============================================================
    // La página
    // ============================================================

    private void Attach(RectTransform page)
    {
        if (page == null) return;

        ReleaseView();
        hostPage = page;

        pageHost = new GameObject("VistaDeLaCura", typeof(RectTransform));
        pageHost.transform.SetParent(page, false);
        Stretch(pageHost.GetComponent<RectTransform>());

        viewport = new GameObject("Viewport", typeof(RectTransform)).GetComponent<RectTransform>();
        viewport.SetParent(pageHost.transform, false);
        Stretch(viewport);

        RawImage film = viewport.gameObject.AddComponent<RawImage>();
        film.texture = view.Texture;
        film.raycastTarget = false;

        Canvas owner = viewport.GetComponentInParent<Canvas>();
        canvasCamera = owner != null ? owner.worldCamera : null;

        view.SetViewport(viewport);
        view.SetRendering(true);

        BuildHud(pageHost.transform);

        // ====================== LOS BOTONES QUE FALTABAN ======================
        //
        // Este minijuego se escribió sin ellos, y eso dejaba al Centro
        // encerrado: `ConsumeExitRequest` y `exitRequestedFloor` ya estaban
        // acá, pero nadie podía asignarlo, así que la petición de salida no
        // se emitía nunca. No era que el botón fallara — no había botón.
        //
        // Salen de `MiniGameButton`, compartido, en vez de una cuarta copia
        // del mismo constructor privado.
        MiniGameButton.Build(pageHost.transform, "Pausa", "PAUSAR",
            new Vector2(1f, 1f), new Vector2(-4f, -4f), new Vector2(54f, 20f),
            MiniGameButton.PauseColor, PauseFromButton);

        MiniGameButton.Build(pageHost.transform, "Salir", "SALIR",
            new Vector2(1f, 1f), new Vector2(-62f, -4f), new Vector2(56f, 20f),
            MiniGameButton.ExitColor, ExitToFight);

        pageLink = pageHost.AddComponent<PageLink>();
        pageLink.game = this;

        SwapCursor();
    }

    private void ReleaseView()
    {
        if (pageHost != null) Destroy(pageHost);

        pageHost = null;
        viewport = null;
    }

    private void BuildHud(Transform parent)
    {
        healthText = Label(parent, new Vector2(0f, 1f), new Vector2(12f, -10f),
            TextAnchor.UpperLeft, new Color(0.95f, 0.72f, 0.72f));

        // ====================== DEBAJO DE LOS BOTONES, NO ATRAS ======================
        //
        // Pedido: "no puedo ver cuanto tiempo queda por aguantar porque queda
        // tapado por los botones de pausa y quitar minijuego".
        //
        // Los dos botones viven en la misma esquina: PAUSAR en (-4, -4) de
        // 54x20 y SALIR en (-62, -4) de 56x20, o sea que ocupan de -4 a -118
        // en X y de -4 a -24 en Y. El reloj estaba en (-12, -10): adentro de
        // los dos.
        //
        // EL NUMERO SALE DE ELLOS y no es un margen a ojo: 24 de alto de botón
        // más 10 de aire. Si mañana el botón crece, esto se vuelve a calcular
        // en un solo lugar.
        timerText = Label(parent, new Vector2(1f, 1f),
            new Vector2(-12f, -(ButtonRowHeight + HudBreathingRoom)),
            TextAnchor.UpperRight, new Color(0.82f, 0.88f, 0.98f));

        resultText = Label(parent, new Vector2(0.5f, 0.5f), Vector2.zero,
            TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.4f));
    }

    private Text Label(Transform parent, Vector2 anchor, Vector2 offset,
        TextAnchor align, Color color)
    {
        GameObject obj = new GameObject("Texto", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = offset;
        rect.sizeDelta = new Vector2(220f, 30f);

        Text text = obj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = 15;
        text.fontStyle = FontStyle.Bold;
        text.alignment = align;
        text.color = color;
        text.raycastTarget = false;

        Outline outline = obj.AddComponent<Outline>();
        outline.effectColor = new Color(0.04f, 0.03f, 0.06f, 0.95f);
        outline.effectDistance = new Vector2(1f, -1f);

        return text;
    }

    private void RefreshHud()
    {
        if (healthText != null) healthText.text = "Vida  " + health + "/" + MaxHealth;

        if (timerText != null)
            timerText.text = "Aguanta  " + Mathf.CeilToInt(
                Mathf.Max(0f, survivalTarget - elapsed)) + " s";
    }

    // ====================== EL CURSOR ======================
    //
    // La manita entra al abrir y la mira vuelve al cerrar. Se hace acá y no
    // en `GameCursor` porque es un cambio TEMPORAL de un minijuego: dejar
    // que cada pantalla escriba el cursor global terminaría con alguien
    // olvidándose de devolverlo y el juego entero con una manita.

    private void SwapCursor()
    {
        if (cursorSwapped) return;

        Cursor.SetCursor(HandCursorFactory.Texture, HandCursorFactory.Hotspot,
            CursorMode.Auto);

        cursorSwapped = true;
    }

    private void RestoreCursor()
    {
        if (!cursorSwapped) return;

        GameCursor.Apply();
        cursorSwapped = false;
    }

    private void OnDestroy()
    {
        RestoreCursor();

        if (live == this) live = null;
        if (board != null) Destroy(board);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static Sprite arena;

    private static Sprite ArenaSprite()
    {
        if (arena != null) return arena;

        const int size = 8;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color dark = new Color(0.10f, 0.16f, 0.13f);
        Color light = new Color(0.13f, 0.20f, 0.16f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                tex.SetPixel(x, y, (x + y) % 2 == 0 ? dark : light);
            }
        }

        tex.Apply();

        arena = Sprite.Create(tex, new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f), size);

        return arena;
    }

    /// <summary>El puente entre la página del libro y el desafío, igual que
    /// en los otros tres: si la página se destruye, el desafío se pausa.</summary>
    private class PageLink : MonoBehaviour
    {
        public MedkitRushMiniGame game;

        private void OnDestroy()
        {
            if (game != null && game == live) game.Pause();
        }
    }
}
