using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Desafio de circuito del tercer libro (ID estable 2). El Centro recorre un
/// tablero 6x6 con WASD; conecta cinco piezas y valida la operacion al final.
/// La semilla y el recorrido se guardan en AbilityBookProgress.Session.
/// </summary>
public class CircuitCodeMiniGame : MonoBehaviour
{
    private const int Index = 2;
    private const int Side = 6;
    private const float BallDiameter = 0.62f;
    private const float KeyboardStepSeconds = 0.14f;
    private static readonly Vector2 BoardOrigin = AbilityBookMiniMap.Origin + new Vector2(0f, 300f);
    private static CircuitCodeMiniGame live;
    private static int exitRequestedFloor = -1;

    [Serializable]
    private sealed class SavedState
    {
        public int Version = 3;
        public int[] Values;
        public int[] SymbolCells;
        public int[] PathCells;
        public int NextSymbol;

        /// <summary>Cual de las tres operaciones se estaba resolviendo. Las
        /// sesiones de la version 2 no lo traen y quedan en cero, que es la
        /// primera — justo donde una partida vieja de una sola resta
        /// corresponde.</summary>
        public int Stage;
    }

    private static readonly Color Gold = new Color(1f, 0.72f, 0.24f);
    // Las piezas dibujadas, por pieza y por valor. Antes era un arreglo de
    // cincuenta —cinco ranuras por diez digitos— y alcanzaba porque todo valor
    // entraba en una cifra. Con multiplicaciones y divisiones los resultados
    // llegan al ochenta y uno, asi que la clave es el valor entero.
    private static readonly Dictionary<int, Sprite> symbolIcons = new Dictionary<int, Sprite>(64);
    private readonly List<int> route = new List<int>(36);
    private readonly HashSet<int> visited = new HashSet<int>();
    private readonly List<GameObject> pathLines = new List<GameObject>(35);

    private int floor;
    private int seed;
    private int nextSymbol;

    // ====================== TRES OPERACIONES, NO UNA ======================
    //
    // Pedido: "que sean 3 operaciones que aumentan de dificultad las que se
    // tienen que resolver en el tiempo del intento, si se falla se devuelve al
    // 1er intento. Agrega dificultad con multiplicaciones, divisiones, etc."
    //
    // Cual va: 0 la resta, 1 la multiplicacion, 2 la division. El reloj es UNO
    // para las tres (el del intento, que ya existia), asi que la dificultad de
    // verdad no esta en cada cuenta sino en encadenarlas sin equivocarse.
    //
    // Y equivocarse cuesta las tres: fallar vuelve a la primera. Sin eso la
    // tercera seria un tramite —fallas, reintentas la misma, y el reloj
    // alcanza igual— y lo que se pidio es que el error duela.
    private int stage;
    private int[] values;
    private int[] symbolCells;
    private Dictionary<int, int> symbolsByCell;
    private Vector2Int currentCell;
    private DifficultyLevel difficulty;
    private float elapsed;
    private float progress;
    private float refreshTimer;
    private bool finished;
    private bool ending;
    private bool resumeFrozen;
    private bool attended;
    private Coroutine keyboardStepRoutine;

    private GameObject board;
    private Transform ball;
    private AbilityBookBall ballBrain;
    private Rigidbody2D ballBody;
    private AbilityBookMiniCamera view;
    private RectTransform hostPage;
    private RectTransform viewport;
    private GameObject pageHost;
    private GameObject pauseButton;
    private Text timerText;
    private Text progressText;
    private Text feedbackText;
    private readonly Image[] slots = new Image[5];
    private Image progressFill;
    private PageLink pageLink;

    public static CircuitCodeMiniGame Live => live;
    public int Floor => floor;

    public static float ProgressFor(int floor)
    {
        if (live != null && live.floor == floor) return live.progress;
        AbilityBookProgress.Session session = AbilityBookProgress.LoadSession(floor, Index);
        return session != null && session.Progress >= 0f ? Mathf.Clamp01(session.Progress) : 0f;
    }

    public static bool ConsumeExitRequest(int floor)
    {
        if (exitRequestedFloor != floor) return false;
        exitRequestedFloor = -1;
        return true;
    }

    /// <summary>Sesiones guardadas por la torre previa siguen jugables con su
    /// runtime original. Esto evita reinterpretar el payload antiguo como un
    /// circuito al actualizar el ID estable 2.</summary>
    public static bool HasLegacyAscentSession(int floor)
    {
        AbilityBookProgress.Session session = AbilityBookProgress.LoadSession(floor, Index);
        return session != null && !string.IsNullOrEmpty(session.Payload)
            && session.Payload.IndexOf("AttemptSeed", StringComparison.Ordinal) >= 0;
    }

    public static void Show(RectTransform page, Sprite ballSprite)
    {
        if (page == null) return;
        if (BalanceMiniGame.Live != null) BalanceMiniGame.PauseLive();
        if (AshBridgeMiniGame.Live != null) AshBridgeMiniGame.Live.Pause();
        if (AscentMiniGame.Live != null) AscentMiniGame.Live.Pause();

        int floor = EnergyCenterBallLibrary.CurrentFloor;
        if (live != null && live.floor == floor)
        {
            live.Attach(page);
            return;
        }
        if (live != null) live.Pause();

        AbilityBookProgress.Session saved = AbilityBookProgress.LoadSession(floor, Index);

        // ====================== LA SESION VIEJA DE LA TORRE NO PUEDE SER UNA TRAMPA ======================
        //
        // El indice 2 fueron DOS minijuegos: las partidas viejas tenian la
        // Torre y las nuevas tienen el Circuito. El puente abria la Torre si
        // encontraba una sesion suya guardada, para no perderle el avance a
        // nadie.
        //
        // El problema es que ese puente no tenia SALIDA. Con una sesion vieja
        // en el piso, el libro abria siempre la Torre —y la Torre, en este
        // contexto, se dibuja mal: una esquina de sala sin encuadrar, que fue
        // exactamente lo reportado como "el Circuito no funciona"— y no habia
        // forma de abandonarla para jugar el Circuito. El jugador quedaba sin
        // ese candado para siempre.
        //
        // Entre conservar un avance que no se puede terminar y poder jugar el
        // minijuego, gana poder jugar: la sesion vieja se descarta y se abre
        // el Circuito desde el menu de dificultad.
        if (saved != null && HasLegacyAscentSession(floor))
        {
            AbilityBookProgress.ClearSession();
            saved = null;
        }

        if (saved != null)
        {
            ShowPauseMenu(page, ballSprite, floor, saved);
            return;
        }

        ShowDifficultyMenu(page, ballSprite, floor);
    }

    private static void ShowDifficultyMenu(RectTransform page, Sprite sprite, int floor)
    {
        AbilityBookWindow window = AbilityBookWindow.Current;
        if (window != null && window.RewardLabel != null)
            window.RewardLabel.text = "Recompensa:  elige la dificultad";
        AbilityBookPageMenu.Show(page, "EL CIRCUITO DE LA CLAVE",
            new[]
            {
                "Tres operaciones seguidas: una resta, una multiplicación y una división.",
                "Conecta las cinco piezas en orden sin cruzar tu trazo. Si fallas, vuelves a la primera.",
            },
            new[]
            {
                DifficultyOption(page, sprite, floor, DifficultyLevel.Facil,
                    new Color(0.22f, 0.42f, 0.28f, 0.92f)),
                DifficultyOption(page, sprite, floor, DifficultyLevel.Normal,
                    new Color(0.22f, 0.32f, 0.46f, 0.92f)),
                DifficultyOption(page, sprite, floor, DifficultyLevel.Dificil,
                    new Color(0.48f, 0.22f, 0.18f, 0.92f)),
            });
    }

    private static AbilityBookPageMenu.Option DifficultyOption(RectTransform page,
        Sprite sprite, int floor, DifficultyLevel level, Color color)
    {
        return new AbilityBookPageMenu.Option
        {
            Emblem = BookChallengeHud.Difficulty(level),
            Label = GameLanguage.Translate(DifficultyName(level)).ToUpperInvariant() + "   ·   "
                + AbilityBookRewards.LevelRangeText(level),
            Color = color,
            Action = () => Create(page, sprite, floor, level,
                UnityEngine.Random.Range(1, int.MaxValue), null),
        };
    }

    private static void ShowPauseMenu(RectTransform page, Sprite sprite, int floor,
        AbilityBookProgress.Session saved)
    {
        SavedState state = ReadState(saved.Payload);
        int reached = state != null ? Mathf.Clamp(state.NextSymbol, 0, 5) : 0;
        int atStage = state != null ? Mathf.Clamp(state.Stage, 0, Stages - 1) : 0;
        AbilityBookPageMenu.Show(page, "CIRCUITO EN PAUSA",
            new[]
            {
                (GameLanguage.IsEnglish ? "Step:  " : "Operación:  ") + (atStage + 1) + "/" + Stages,
                (GameLanguage.IsEnglish ? "Connected pieces:  " : "Símbolos conectados:  ") + reached + "/5",
                (GameLanguage.IsEnglish ? "Difficulty:  " : "Dificultad:  ") + GameLanguage.Translate(DifficultyName(saved.Difficulty)),
            },
            new[]
            {
                new AbilityBookPageMenu.Option
                {
                    Label = "REANUDAR",
                    Emblem = PauseMenuGlyphs.Play,
                    Color = AbilityBookPageMenu.GoColor,
                    Action = () => Create(page, sprite, floor, saved.Difficulty, saved.Seed, saved),
                },
            });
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

        Create(hostPage, ballSprite, floor, difficulty, seed, null);
    }

    private static CircuitCodeMiniGame Create(RectTransform page, Sprite sprite, int floor,
        DifficultyLevel level, int seed, AbilityBookProgress.Session saved)
    {
        GameObject obj = new GameObject("CircuitoDeLaClave");
        CircuitCodeMiniGame game = obj.AddComponent<CircuitCodeMiniGame>();
        game.floor = floor;
        game.difficulty = level;
        game.seed = seed;
        game.ballSprite = sprite;
        try { game.Build(page, sprite, saved); }
        catch
        {
            if (live == game) live = null;
            game.ReleaseWorld();
            if (Application.isPlaying) Destroy(obj); else DestroyImmediate(obj);
            throw;
        }
        return game;
    }

    private void Build(RectTransform page, Sprite sprite, AbilityBookProgress.Session saved)
    {
        board = new GameObject("Tablero6x6");
        board.transform.position = new Vector3(BoardOrigin.x, BoardOrigin.y, 0f);
        // La partida guardada determina tanto los dibujos como el recorrido.
        // Dibujar con la semilla y leer las piezas después podía desfasar ambos.
        SavedState savedBoard = saved != null ? ReadState(saved.Payload) : null;
        if (savedBoard != null && (savedBoard.Version == 1 || savedBoard.Version == 2)
            && savedBoard.Values != null && savedBoard.Values.Length == 5
            && savedBoard.SymbolCells != null && savedBoard.SymbolCells.Length == 5)
        {
            values = savedBoard.Values;
            symbolCells = savedBoard.SymbolCells;
        }
        else
        {
            savedBoard = null;
            GenerateSymbols();
        }
        symbolsByCell = new Dictionary<int, int>(5);
        for (int i = 0; i < symbolCells.Length; i++) symbolsByCell[symbolCells[i]] = i;
        BuildTiles();
        BuildBall(sprite);
        ball.position = CellWorld(currentCell);
        // ====================== LA CAMARA MIRABA LA ESQUINA ======================
        //
        // Reporte: "genera un mapa pero mal centrada la cam, sale enfocada a
        // la esquina derecha de arriba del mapa".
        //
        // Y la causa es un malentendido de `Rect`. Esto decia
        // `new Rect(BoardOrigin + 2.5, 9, 9)`, escrito como si los dos
        // primeros numeros fueran el CENTRO del rectangulo. No lo son: en
        // Unity `Rect(x, y, w, h)` toma la esquina MINIMA. Asi que el
        // rectangulo iba de `origen + 2.5` a `origen + 11.5` y su centro
        // caia en `origen + 7` — cuatro celdas y media arriba y a la derecha
        // del tablero, que esta entre `origen` y `origen + 5`.
        //
        // Y el desvio se veia SIEMPRE, no a veces: el rectangulo (9) es mas
        // chico que lo que la camara muestra (11 celdas), y en ese caso
        // `AbilityBookMiniCamera.Clamp` deja la camara clavada en
        // `bounds.center`. O sea que miraba fijo a ese punto de mas alla de
        // la esquina.
        //
        // Ahora los limites salen del tablero: las celdas van de `origen` a
        // `origen + Side - 1`, asi que ese es el rectangulo, y su centro es
        // el centro del tablero. Es la misma forma en que lo pasan los otros
        // tres minijuegos (`AshBridge`, `Balance` y `Ascent`): esquina minima
        // mas tamanio.
        view = AbilityBookMiniCamera.Create(ball, new Rect(
            BoardOrigin.x, BoardOrigin.y, Side - 1, Side - 1));
        if (saved != null) Restore(saved, savedBoard);
        live = this;
        RefreshProgressValue();
        Attach(page);
        AbilityBookProgress.ClearSession();
        if (saved != null) StartCoroutine(ResumeRoutine());
    }

    /// <summary>Cuantas operaciones hay que encadenar en un intento.</summary>
    private const int Stages = 3;

    /// <summary>El signo de cada etapa, en el orden en que cuestan.
    ///
    /// LA RESTA, LA MULTIPLICACION Y LA DIVISION, y ese orden no es un
    /// capricho: la resta se lee de un vistazo, la tabla hay que recordarla, y
    /// la division es la tabla al reves — que es la que todo el mundo tarda
    /// mas en contestar.</summary>
    private static int OperatorFor(int stageIndex)
    {
        return stageIndex <= 0 ? -1 : stageIndex == 1 ? -3 : -4;
    }

    /// <summary>El numero mas grande que puede aparecer, segun la dificultad
    /// elegida. Es lo unico que la dificultad le cambia a las cuentas: el
    /// orden de las tres operaciones es siempre el mismo porque ES la
    /// progresion.</summary>
    private static int Ceiling(DifficultyLevel level)
    {
        return level == DifficultyLevel.Facil ? 5
            : level == DifficultyLevel.Dificil ? 9 : 7;
    }

    private void GenerateSymbols()
    {
        // La semilla se mueve con la etapa: el mismo intento no puede repetir
        // el mismo tablero tres veces, y volver a la primera despues de fallar
        // tiene que dar la cuenta de la primera otra vez (ver `stage`).
        System.Random random = new System.Random(seed * 31 + stage * 7919 + 13);
        int top = Ceiling(difficulty);
        int op = OperatorFor(stage);
        int left, right, result;

        if (op == -3)
        {
            // ====================== LOS DOS FACTORES NO PUEDEN SER IGUALES ======================
            //
            // Las dos piezas de los operandos son DORADAS las dos (ver
            // `SymbolTileColor`): el jugador las distingue por el numero y por
            // nada mas. Con 3 x 3 vería dos losetas idénticas y tendría que
            // adivinar cuál es la primera — y el trazo se valida por orden, asi
            // que elegir la otra falla aunque la cuenta sea la misma.
            //
            // Un acertijo con dos soluciones que acepta una sola no es
            // dificultad, es una trampa. La resta no lo necesita (el minuendo
            // siempre es mayor) y la division tampoco (el dividendo es el
            // producto); solo la multiplicacion puede repetir.
            left = random.Next(2, top + 1);
            do { right = random.Next(2, top + 1); } while (right == left && top > 2);
            result = left * right;
        }
        else if (op == -4)
        {
            // Se arma al reves para que la division sea exacta: el dividendo
            // sale del producto. Una cuenta con resto no tiene pieza que la
            // diga.
            right = random.Next(2, top + 1);
            result = random.Next(2, top + 1);
            left = right * result;
        }
        else
        {
            left = 0; right = 0; result = 0;
            for (int tries = 0; tries < 32; tries++)
            {
                left = random.Next(top + 1, top * 2 + 1);
                right = random.Next(1, top);
                result = left - right;
                if (result > 0 && result != right) break;
            }
        }

        values = new[] { left, op, right, -2, result };
        symbolCells = new int[5];
        HashSet<int> used = new HashSet<int>();
        symbolCells[0] = random.Next(0, Side * Side);
        used.Add(symbolCells[0]);
        for (int i = 1; i < symbolCells.Length; i++)
        {
            int cell;
            do { cell = random.Next(0, Side * Side); } while (!used.Add(cell));
            symbolCells[i] = cell;
        }
    }

    /// <summary>La cuenta que las piezas dicen, resuelta.</summary>
    private static int Apply(int left, int op, int right)
    {
        if (op == -3) return left * right;
        if (op == -4) return right == 0 ? int.MinValue : left / right;

        return left - right;
    }

    /// <summary>Lo que se avanzo del intento entero: las etapas terminadas mas
    /// las piezas de la que esta en curso.</summary>
    private void RefreshProgressValue()
    {
        progress = (stage * 5 + Mathf.Min(nextSymbol, 5)) / (Stages * 5f);
    }

    private void BuildTiles()
    {
        var surround = new GameObject("SalaDelCircuito").AddComponent<SpriteRenderer>();
        surround.transform.SetParent(board.transform, false);
        surround.transform.localPosition = new Vector3(2.5f, 2.5f, 0f);
        surround.sprite = CircuitBookArt.Board;
        surround.sortingOrder = 0;

        for (int y = 0; y < Side; y++)
        {
            for (int x = 0; x < Side; x++)
            {
                int id = ToId(x, y);
                GameObject tile = new GameObject("Loseta_" + x + "_" + y);
                tile.transform.SetParent(board.transform, false);
                tile.transform.localPosition = new Vector3(x, y, 0f);
                SpriteRenderer renderer = tile.AddComponent<SpriteRenderer>();
                renderer.sprite = AbilityBookTileFactory.Floor((x * 11 + y * 7 + seed) & 7, false).sprite;
                renderer.sortingOrder = 1;
                tiles[id] = renderer;
            }
        }

        PaintSymbolLayer();

        // Los límites se dibujan como franja de piedra y también contienen la
        // bola; no hay geometría invisible dentro de las 36 losetas.
        BuildBoundary(new Vector2(2.5f, -0.55f), new Vector2(6.25f, 0.2f), true);
        BuildBoundary(new Vector2(2.5f, 5.55f), new Vector2(6.25f, 0.2f), true);
        BuildBoundary(new Vector2(-0.55f, 2.5f), new Vector2(0.2f, 6.25f), false);
        BuildBoundary(new Vector2(5.55f, 2.5f), new Vector2(0.2f, 6.25f), false);

        // El Centro empieza en una loseta vacía para dejar visibles las cinco
        // piezas desde el comienzo y permitir elegir libremente la primera.
        currentCell = FindStartCell();
        int startId = ToId(currentCell);
        route.Add(startId);
        visited.Add(startId);
        nextSymbol = 0;
    }

    private void BuildBoundary(Vector2 localPosition, Vector2 size, bool horizontal)
    {
        GameObject edge = new GameObject(horizontal ? "BordeHorizontal" : "BordeVertical");
        edge.transform.SetParent(board.transform, false);
        edge.transform.localPosition = localPosition;
        // Las cuatro paredes están dibujadas a escala en SalaDelCircuito.
        edge.transform.localScale = size;
        BoxCollider2D collider = edge.AddComponent<BoxCollider2D>();
        collider.size = Vector2.one;
    }

    private static Color SymbolTileColor(int symbolIndex)
    {
        switch (symbolIndex)
        {
            case 1: return new Color(0.58f, 0.82f, 1f);
            case 3: return new Color(0.82f, 0.67f, 1f);
            case 4: return new Color(0.62f, 1f, 0.72f);
            default: return new Color(1f, 0.88f, 0.48f);
        }
    }

    private Vector2Int FindStartCell()
    {
        int centerX = Side / 2;
        int centerY = Side / 2;
        int bestId = -1;
        int bestDistance = int.MaxValue;
        for (int y = 0; y < Side; y++)
        {
            for (int x = 0; x < Side; x++)
            {
                int id = ToId(x, y);
                if (symbolsByCell.ContainsKey(id)) continue;
                int distance = Mathf.Abs(x - centerX) + Mathf.Abs(y - centerY);
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                bestId = id;
            }
        }

        return bestId >= 0 ? FromId(bestId) : new Vector2Int(centerX, centerY);
    }

    // Las losetas se guardan para poder repintar las piezas sin rehacer el
    // tablero: entre una operacion y la siguiente cambian los cinco simbolos y
    // nada mas — el piso, las paredes y la camara siguen siendo los mismos.
    private readonly SpriteRenderer[] tiles = new SpriteRenderer[Side * Side];
    private readonly List<GameObject> symbolArt = new List<GameObject>(5);

    /// <summary>Pinta las cinco piezas de la operacion en curso y borra las
    /// de la anterior.</summary>
    private void PaintSymbolLayer()
    {
        for (int i = 0; i < symbolArt.Count; i++)
            if (symbolArt[i] != null) Destroy(symbolArt[i]);
        symbolArt.Clear();

        for (int id = 0; id < tiles.Length; id++)
            if (tiles[id] != null) tiles[id].color = Color.white;

        for (int id = 0; id < tiles.Length; id++)
        {
            int symbolIndex;
            if (tiles[id] == null || !symbolsByCell.TryGetValue(id, out symbolIndex)) continue;

            tiles[id].color = SymbolTileColor(symbolIndex);
            symbolArt.Add(BuildSymbolIcon(tiles[id].transform, values[symbolIndex], symbolIndex));
        }
    }

    private static GameObject BuildSymbolIcon(Transform parent, int value, int symbolIndex)
    {
        GameObject icon = new GameObject("PiezaDeEcuacion");
        icon.transform.SetParent(parent, false);
        icon.transform.localPosition = new Vector3(0f, 0f, -0.08f);
        icon.transform.localScale = Vector3.one * 0.81f;
        SpriteRenderer renderer = icon.AddComponent<SpriteRenderer>();
        renderer.sprite = SymbolIcon(value, symbolIndex);
        renderer.sortingOrder = 6;

        return icon;
    }

    private static Sprite SymbolIcon(int value, int symbolIndex)
    {
        int key = symbolIndex * 1000 + value + 8;
        Sprite cached;
        if (symbolIcons.TryGetValue(key, out cached) && cached != null) return cached;

        cached = BuildSymbolSprite(value, symbolIndex);
        symbolIcons[key] = cached;

        return cached;
    }

    private static Sprite BuildSymbolSprite(int value, int symbolIndex)
    {
        return CircuitBookArt.Symbol(value, symbolIndex, value < 0 ? null : DigitGlyphs(value));
    }

    /// <summary>Las cifras de un numero, de izquierda a derecha. Dos como
    /// mucho: ningun resultado pasa del ochenta y uno.</summary>
    private static string[][] DigitGlyphs(int value)
    {
        value = Mathf.Clamp(value, 0, 99);

        return value < 10
            ? new[] { DigitGlyph(value) }
            : new[] { DigitGlyph(value / 10), DigitGlyph(value % 10) };
    }

    private static string[] DigitGlyph(int digit)
    {
        switch (digit)
        {
            case 0: return new[] { "111", "101", "101", "101", "111" };
            case 1: return new[] { "010", "110", "010", "010", "111" };
            case 2: return new[] { "111", "001", "111", "100", "111" };
            case 3: return new[] { "111", "001", "111", "001", "111" };
            case 4: return new[] { "101", "101", "111", "001", "001" };
            case 5: return new[] { "111", "100", "111", "001", "111" };
            case 6: return new[] { "111", "100", "111", "101", "111" };
            case 7: return new[] { "111", "001", "010", "010", "010" };
            case 8: return new[] { "111", "101", "111", "101", "111" };
            default: return new[] { "111", "101", "111", "001", "111" };
        }
    }

    private void BuildBall(Sprite sprite)
    {
        GameObject obj = new GameObject("CentroDelCircuito");
        obj.transform.SetParent(board.transform, false);
        GameObject art = new GameObject("DibujoDelCentro");
        art.transform.SetParent(obj.transform, false);
        SpriteRenderer renderer = art.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 7;
        obj.transform.localScale = Vector3.one * BallDiameter;
        CircleCollider2D circle = obj.AddComponent<CircleCollider2D>();
        circle.radius = 0.5f;
        circle.sharedMaterial = new PhysicsMaterial2D("CircuitBall") { friction = 0f, bounciness = 0f };
        ballBody = obj.AddComponent<Rigidbody2D>();
        ballBody.gravityScale = 0f;
        ballBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        ballBody.interpolation = RigidbodyInterpolation2D.Interpolate;
        ballBrain = obj.AddComponent<AbilityBookBall>();
        ballBrain.Setup((Vector2 at) => at.x < BoardOrigin.x - 0.8f
                || at.x > BoardOrigin.x + Side - 0.2f
                || at.y < BoardOrigin.y - 0.8f
                || at.y > BoardOrigin.y + Side - 0.2f,
            (Vector2 at) => at, art.transform, HandleFall);
        ball = obj.transform;
        ball.position = CellWorld(currentCell);
    }

    private void Restore(AbilityBookProgress.Session saved, SavedState state)
    {
        elapsed = Mathf.Max(0f, saved.Elapsed);
        if (state != null)
        {
            // Las sesiones de antes de las tres operaciones no traen etapa y
            // quedan en la primera, que es donde su única resta corresponde.
            stage = Mathf.Clamp(state.Stage, 0, Stages - 1);
            route.Clear();
            visited.Clear();
            if (state.PathCells != null)
                for (int i = 0; i < state.PathCells.Length; i++)
                    if (state.PathCells[i] >= 0 && state.PathCells[i] < Side * Side
                        && visited.Add(state.PathCells[i])) route.Add(state.PathCells[i]);
            if (route.Count == 0)
            {
                int startId = ToId(FindStartCell());
                route.Add(startId);
                visited.Add(startId);
            }
            // En las sesiones antiguas NextSymbol era el siguiente símbolo
            // obligatorio. Ahora representa cuántas piezas se conectaron;
            // contar la ruta migra ambas versiones sin perder el recorrido.
            nextSymbol = CountConnectedSymbols();
        }
        currentCell = FromId(route[route.Count - 1]);
        RebuildLabelsAndLines();
        Vector2 restored = new Vector2(saved.BallX, saved.BallY);
        if (Vector2.Distance(restored, CellWorld(currentCell)) > 0.9f)
            restored = CellWorld(currentCell);
        ballBrain.Respawn(restored);
    }

    private void RebuildLabelsAndLines()
    {
        // La geometría se reconstruye determinísticamente desde la semilla;
        // actualizar la tabla restaurada no crea símbolos duplicados.
        for (int i = 0; i < route.Count - 1; i++) AddPathLine(FromId(route[i]), FromId(route[i + 1]));
        RefreshProgressValue();
    }

    private int CountConnectedSymbols()
    {
        int count = 0;
        for (int i = 0; i < route.Count; i++)
            if (symbolsByCell.ContainsKey(route[i])) count++;
        return Mathf.Clamp(count, 0, 5);
    }

    private void Update()
    {
        if (this != live || finished) return;
        if (Time.timeScale <= 0f) return;
        float dt = BalanceMiniGame.ChallengeDeltaTime;
        if (resumeFrozen)
        {
            RefreshHud();
            return;
        }
        elapsed += dt;
        if (elapsed >= TimeLimit(difficulty))
        {
            TimeOut();
            return;
        }
        ProcessKeyboardInput();
        if (keyboardStepRoutine == null && ballBrain != null && !ballBrain.Falling)
            ProcessBallPosition();
        refreshTimer -= Time.unscaledDeltaTime;
        if (refreshTimer <= 0f)
        {
            refreshTimer = 0.1f;
            RefreshHud();
            RefreshWindowLabels();
        }
    }

    private void ProcessBallPosition()
    {
        Vector2 local = (Vector2)ball.position - BoardOrigin;
        Vector2Int target = new Vector2Int(
            Mathf.Clamp(Mathf.FloorToInt(local.x + 0.5f), 0, Side - 1),
            Mathf.Clamp(Mathf.FloorToInt(local.y + 0.5f), 0, Side - 1));
        if (target == currentCell) return;

        // DESHACER TAMBIEN ENTRA POR ACA, por si el Centro termina en la
        // loseta anterior sin pasar por el paso de teclado (un rebote contra
        // el borde, una reanudacion). Es la misma regla que WASD: solo el
        // extremo del trazo, y solo retrocediendo exactamente un tramo.
        if (route.Count > 1 && target == FromId(route[route.Count - 2]))
        {
            UndoLastCell();
            return;
        }

        Vector2Int cursor = currentCell;
        int guard = Side * 2;
        while (cursor.x != target.x && guard-- > 0)
        {
            cursor.x += target.x > cursor.x ? 1 : -1;
            if (!TryEnterCell(cursor)) return;
        }
        while (cursor.y != target.y && guard-- > 0)
        {
            cursor.y += target.y > cursor.y ? 1 : -1;
            if (!TryEnterCell(cursor)) return;
        }
    }

    private void ProcessKeyboardInput()
    {
        if (!attended || resumeFrozen || keyboardStepRoutine != null
            || ballBrain == null || ballBrain.Falling || finished) return;

        Vector2Int direction;

        // EL PASO DEL PAD DEL CELULAR. Se consume: una pulsacion es UN paso,
        // no un paso por cuadro mientras el dedo siga apoyado (ver
        // `MiniGameTouchInput.ConsumeStep`).
        if (MiniGameTouchInput.ConsumeStep(out Vector2Int touchStep))
        {
            direction = touchStep;
        }
        else if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            direction = Vector2Int.up;
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
            direction = Vector2Int.down;
        else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
            direction = Vector2Int.left;
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            direction = Vector2Int.right;
        else return;

        Vector2Int next = currentCell + direction;
        if (next.x < 0 || next.x >= Side || next.y < 0 || next.y >= Side)
        {
            ShowCircuitFeedback("El borde del tablero bloquea esa dirección.", false);
            return;
        }

        // ====================== DESHACER ES VOLVER SOBRE TUS PASOS ======================
        //
        // Antes esto lo hacia la daga: un golpe dirigido hacia el tramo
        // anterior lo borraba. Sacada la daga (ver donde se arma la vista),
        // deshacer tenia que mudarse a WASD o el trazo se volvia una condena —
        // una loseta mal elegida y no quedaba mas que esperar a que se acabe
        // el tiempo.
        //
        // Y la tecla correcta es la que ya tenias en el dedo: caminar HACIA
        // ATRAS por donde viniste. No hay nada que aprender; es lo que
        // cualquiera prueba primero cuando se equivoca de casilla.
        if (route.Count > 1 && ToId(next) == route[route.Count - 2])
        {
            UndoLastCell();
            if (ballBrain != null) ballBrain.Respawn(CellWorld(currentCell));
            return;
        }

        if (visited.Contains(ToId(next)))
        {
            ShowCircuitFeedback("El circuito no puede cruzarse. Vuelve sobre tu último paso para borrarlo.", false);
            return;
        }

        // WASD cancela el impulso previo y recorre exactamente una loseta.
        // Así decide el siguiente paso sin poder borrar segmentos existentes.
        if (ballBody != null)
        {
            ballBody.velocity = Vector2.zero;
            ballBody.position = CellWorld(currentCell);
        }
        keyboardStepRoutine = StartCoroutine(KeyboardStepRoutine(next));
    }

    private IEnumerator KeyboardStepRoutine(Vector2Int targetCell)
    {
        Vector2 from = CellWorld(currentCell);
        Vector2 to = CellWorld(targetCell);
        float elapsedStep = 0f;

        while (elapsedStep < KeyboardStepSeconds && this == live && !finished)
        {
            if (Time.timeScale > 0f && ballBody != null)
            {
                elapsedStep += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsedStep / KeyboardStepSeconds);
                ballBody.position = Vector2.Lerp(from, to, t);
            }
            yield return null;
        }

        if (this == live && !finished && ballBody != null)
        {
            ballBody.position = to;
            bool entered = TryEnterCell(targetCell);
            if (entered && ballBrain != null) ballBrain.Stop();
        }

        keyboardStepRoutine = null;
    }

    private void UndoLastCell()
    {
        if (route.Count < 2) return;

        int removedId = route[route.Count - 1];
        route.RemoveAt(route.Count - 1);
        visited.Remove(removedId);
        if (pathLines.Count > 0)
        {
            GameObject lastLine = pathLines[pathLines.Count - 1];
            pathLines.RemoveAt(pathLines.Count - 1);
            if (lastLine != null) Destroy(lastLine);
        }

        currentCell = FromId(route[route.Count - 1]);
        nextSymbol = CountConnectedSymbols();
        RefreshProgressValue();
        ShowCircuitFeedback("Tramo deshecho. Elige otra loseta.", true);
        RefreshHud();
        RefreshWindowLabels();
    }

    private void ShowCircuitFeedback(string message, bool positive)
    {
        if (feedbackText == null) return;
        feedbackText.color = positive
            ? new Color(0.95f, 0.9f, 0.68f)
            : new Color(1f, 0.48f, 0.42f);
        feedbackText.text = GameLanguage.Translate(message);
    }

    private bool TryEnterCell(Vector2Int cell)
    {
        int id = ToId(cell);
        if (visited.Contains(id))
        {
            RejectStep("El circuito no puede cruzarse.");
            return false;
        }
        int symbolIndex;

        AddPathLine(currentCell, cell);
        currentCell = cell;
        route.Add(id);
        visited.Add(id);
        if (symbolsByCell.TryGetValue(id, out symbolIndex))
        {
            nextSymbol++;
            RefreshProgressValue();
            if (feedbackText != null)
            {
                feedbackText.color = new Color(0.95f, 0.9f, 0.68f);
                feedbackText.text = GameLanguage.Translate("¡Pieza conectada! Sigue el circuito.");
            }
            if (nextSymbol >= 5)
            {
                int walked, wanted;
                RouteFault fault = CheckEquationRoute(out walked, out wanted);

                if (fault != RouteFault.None) ResetAfterWrongEquation(fault, walked, wanted);
                else if (stage + 1 < Stages) AdvanceStage();
                else Win();
                return false;
            }
        }
        return true;
    }

    /// <summary>Por que no valio el trazo. Son dos cosas MUY distintas y hasta
    /// ahora las dos decian lo mismo (ver `ResetAfterWrongEquation`).</summary>
    private enum RouteFault
    {
        None,

        /// <summary>Las cinco piezas, pero en otro orden.</summary>
        OutOfOrder,

        /// <summary>El orden bien y la cuenta mal. Hoy no puede pasar —el
        /// generador arma el resultado restando, multiplicando o dividiendo de
        /// verdad— pero el dia que alguien escriba las piezas a mano, este es
        /// el caso que tiene que avisar.</summary>
        BadArithmetic
    }

    /// <summary>Revisa el trazo y dice QUE estuvo mal, no solo que estuvo mal.
    /// `walked` y `wanted` salen con los indices de la pieza que rompio el
    /// orden y de la que tocaba.</summary>
    private RouteFault CheckEquationRoute(out int walked, out int wanted)
    {
        walked = -1;
        wanted = -1;

        int expectedSymbol = 0;
        for (int i = 0; i < route.Count; i++)
        {
            int symbolIndex;
            if (!symbolsByCell.TryGetValue(route[i], out symbolIndex)) continue;
            if (symbolIndex != expectedSymbol)
            {
                walked = symbolIndex;
                wanted = expectedSymbol;
                return RouteFault.OutOfOrder;
            }
            expectedSymbol++;
        }

        if (expectedSymbol != 5) return RouteFault.OutOfOrder;

        return Apply(values[0], values[1], values[2]) == values[4]
            ? RouteFault.None
            : RouteFault.BadArithmetic;
    }

    /// <summary>Que es cada pieza. Es lo que el color ya dice —dorado los dos
    /// numeros, verde el resultado (ver `SymbolTileColor`)— pero dicho con
    /// palabras, para el cartel del error.</summary>
    private static string RoleName(int symbolIndex)
    {
        switch (symbolIndex)
        {
            case 0: return GameLanguage.Translate("el primer número");
            case 1: return GameLanguage.Translate("el signo");
            case 2: return GameLanguage.Translate("el segundo número");
            case 3: return GameLanguage.Translate("el igual");
            default: return GameLanguage.Translate("el resultado");
        }
    }

    /// <summary>Las piezas que se pisaron, EN EL ORDEN EN QUE SE PISARON.
    ///
    /// Con flechas y no con espacios cuando el orden no es el bueno: separadas
    /// por espacios, un recorrido torcido se lee como una igualdad —y si los
    /// numeros se prestan, como una igualdad CIERTA— y entonces el cartel que
    /// la acompania parece un error del juego. Con flechas se lee como el
    /// camino que es. Ver `ResetAfterWrongEquation`.</summary>
    private string ConnectedEquation()
    {
        return ConnectedEquation(inOrder: true);
    }

    private string ConnectedEquation(bool inOrder)
    {
        string separator = inOrder ? " " : "  →  ";
        string expression = string.Empty;

        for (int i = 0; i < route.Count; i++)
        {
            int symbolIndex;
            if (!symbolsByCell.TryGetValue(route[i], out symbolIndex)) continue;
            if (expression.Length > 0) expression += separator;
            expression += SymbolText(symbolIndex);
        }

        return expression;
    }

    private string SymbolText(int symbolIndex)
    {
        return SignText(values[symbolIndex]);
    }

    private static string SignText(int value)
    {
        return value == -1 ? "-" : value == -2 ? "="
            : value == -3 ? "x" : value == -4 ? "÷" : value.ToString();
    }

    /// <summary>El hueco que todavia no se traza, con el signo de ESTA
    /// operacion: "? x ? = ?" dice que toca multiplicar sin tener que
    /// leerlo en ningun lado.</summary>
    private string BlankEquation()
    {
        return "? " + SignText(OperatorFor(stage)) + " ? = ?";
    }

    /// <summary>Resuelta una, se arma la siguiente SIN tocar el reloj: el
    /// tiempo del intento es uno solo para las tres.</summary>
    private void AdvanceStage()
    {
        string solved = ConnectedEquation();

        stage++;
        GenerateSymbols();
        RestartBoard();

        if (feedbackText != null)
        {
            feedbackText.color = new Color(0.95f, 0.9f, 0.68f);
            feedbackText.text = solved + "   "
                + GameLanguage.Translate("¡Correcto!") + "\n"
                + GameLanguage.Translate("Operación") + " " + (stage + 1) + "/" + Stages
                + "   " + BlankEquation();
        }

        RefreshHud();
        RefreshWindowLabels();
    }

    /// <summary>Fallar devuelve el intento entero a la primera operación.
    ///
    /// NO SOLO REINICIA EL TRAZO, como hacía antes: vuelve a la etapa uno y
    /// genera su tablero de nuevo. Es lo que se pidió —"si se falla se
    /// devuelve al 1er intento"— y es lo que hace que encadenar tres cuentas
    /// sea un desafío y no tres intentos sueltos.</summary>
    private void ResetAfterWrongEquation(RouteFault fault, int walked, int wanted)
    {
        string attempted = ConnectedEquation(inOrder: fault != RouteFault.OutOfOrder);
        bool lostGround = stage > 0;

        stage = 0;
        GenerateSymbols();
        RestartBoard();

        if (feedbackText != null)
        {
            feedbackText.color = new Color(1f, 0.48f, 0.42f);
            string why = fault == RouteFault.OutOfOrder && walked >= 0 && wanted >= 0
                ? GameLanguage.Translate("Orden equivocado: conectaste")
                    + " " + RoleName(walked) + " "
                    + GameLanguage.Translate("donde iba") + " " + RoleName(wanted) + "."
                : GameLanguage.Translate("Revisa la operación.");

            feedbackText.text = why + "  " + attempted
                + "\n" + GameLanguage.Translate(lostGround
                    ? "Vuelves a la primera."
                    : "Vuelve a intentarlo.") + "  " + BlankEquation();
        }

        RefreshHud();
        RefreshWindowLabels();
    }

    /// <summary>Borra el trazo, repinta las piezas y devuelve el Centro a una
    /// loseta vacía. Lo comparten avanzar de etapa y fallar: los dos empiezan
    /// un tablero limpio, y lo único que cambia es qué operación toca.</summary>
    private void RestartBoard()
    {
        symbolsByCell.Clear();
        for (int i = 0; i < symbolCells.Length; i++) symbolsByCell[symbolCells[i]] = i;
        PaintSymbolLayer();

        for (int i = 0; i < pathLines.Count; i++)
            if (pathLines[i] != null) Destroy(pathLines[i]);
        pathLines.Clear();
        route.Clear();
        visited.Clear();
        currentCell = FindStartCell();
        int startId = ToId(currentCell);
        route.Add(startId);
        visited.Add(startId);
        nextSymbol = 0;
        RefreshProgressValue();

        if (ballBrain != null) ballBrain.Respawn(CellWorld(currentCell));
        else if (ball != null) ball.position = CellWorld(currentCell);
    }

    private void RejectStep(string message)
    {
        if (ballBrain != null) ballBrain.Respawn(CellWorld(currentCell));
        if (feedbackText != null)
        {
            feedbackText.color = new Color(1f, 0.48f, 0.42f);
            feedbackText.text = GameLanguage.Translate(message);
        }
    }

    private void HandleFall()
    {
        if (finished) return;
        if (ballBrain != null) ballBrain.Respawn(CellWorld(currentCell));
        if (feedbackText != null)
        {
            feedbackText.color = new Color(1f, 0.48f, 0.42f);
            feedbackText.text = "Mantén el Centro dentro del tablero.";
        }
    }

    private void AddPathLine(Vector2Int from, Vector2Int to)
    {
        GameObject line = new GameObject("CircuitoDorado");
        line.transform.SetParent(board.transform, false);
        line.transform.position = (CellWorld(from) + CellWorld(to)) * 0.5f + Vector2.up * 0.04f;
        SpriteRenderer renderer = line.AddComponent<SpriteRenderer>();
        renderer.sprite = CircuitBookArt.Path;
        renderer.sortingOrder = 4;
        Vector2 delta = (Vector2)(to - from);
        line.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        // Centro a centro entre losetas: al medir una celda completa, los
        // segmentos consecutivos se tocan sin dejar huecos en las esquinas.
        pathLines.Add(line);
    }

    private void Attach(RectTransform page)
    {
        if (page == null) return;
        ReleaseView();
        hostPage = page;
        pageHost = new GameObject("VistaDelCircuito", typeof(RectTransform));
        pageHost.transform.SetParent(page, false);
        Stretch(pageHost.GetComponent<RectTransform>());
        viewport = new GameObject("Viewport", typeof(RectTransform)).GetComponent<RectTransform>();
        viewport.SetParent(pageHost.transform, false);
        Stretch(viewport);
        RawImage film = viewport.gameObject.AddComponent<RawImage>();
        film.texture = view.Texture;
        film.raycastTarget = false;
        view.SetViewport(viewport);
        view.SetRendering(true);
        // ====================== SIN DAGA: ESTE ES DE TECLADO ======================
        //
        // Pedido: "actualizar 'el circuito de la clave' y el minijuego 2 que
        // es el del puente para que no se puedan usar con la daga, estos 2 son
        // con el wasd".
        //
        // Y le venia mal de entrada: un golpe de daga manda el Centro varias
        // losetas de un saque, y este tablero se traza de a UNA. El impulso no
        // elegia camino, lo arrastraba — y cada loseta cruzada de rebote queda
        // marcada como visitada, asi que un golpe desafortunado podia cerrarte
        // el trazo sin que hubieras decidido nada.
        //
        // Lo unico que la daga hacia falta hacer era DESHACER, y eso se mudo a
        // WASD: ver `ProcessKeyboardInput`.

        // El pad de direcciones del celular: un paso de loseta por pulsacion,
        // igual que WASD.
        MiniGameTouchPad.Ensure(pageHost.transform);
        BuildHud(pageHost.GetComponent<RectTransform>());
        pageLink = pageHost.AddComponent<PageLink>();
        pageLink.game = this;
        attended = true;
        RefreshHud();
        RefreshWindowLabels();
    }

    private void ReleaseView()
    {
        attended = false;
        if (pageLink != null) pageLink.game = null;
        pageLink = null;
        if (view != null)
        {
            view.SetViewport(null);
            view.SetRendering(false);
        }
        if (pageHost != null) Destroy(pageHost);
        pageHost = null;
        viewport = null;
    }

    private void ReleaseWorld()
    {
        ReleaseView();
        if (view != null) Destroy(view.gameObject);
        view = null;
        if (board != null) Destroy(board);
        board = null;
        ball = null;
        ballBrain = null;
        ballBody = null;
        route.Clear();
        visited.Clear();
        pathLines.Clear();
    }

    private sealed class PageLink : MonoBehaviour
    {
        public CircuitCodeMiniGame game;
        private void OnDestroy() { if (game != null) game.OnPageLost(this); }
    }

    private void OnPageLost(PageLink source)
    {
        if (pageLink != source) return;
        pageLink = null;
        pageHost = null;
        viewport = null;
        attended = false;
        if (view != null)
        {
            view.SetViewport(null);
            view.SetRendering(false);
        }
        Pause();
    }

    public void Pause()
    {
        if (finished)
        {
            if (ending) ReleaseView();
            return;
        }
        if (board == null || ball == null) return;
        SavedState state = new SavedState
        {
            Values = values,
            SymbolCells = symbolCells,
            PathCells = route.ToArray(),
            NextSymbol = nextSymbol,
            Stage = stage,
        };
        Vector2 at = CellWorld(currentCell);
        AbilityBookProgress.SaveSession(new AbilityBookProgress.Session
        {
            Floor = floor,
            Game = Index,
            Seed = seed,
            BallX = at.x,
            BallY = at.y,
            Elapsed = elapsed,
            Falls = 0,
            Difficulty = difficulty,
            Progress = progress,
            Payload = JsonUtility.ToJson(state),
        });
        if (live == this) live = null;
        ReleaseWorld();
        Destroy(gameObject);
    }

    private void PauseFromButton()
    {
        if (finished) return;
        Pause();
        AbilityBookWindow.CloseCurrent();
    }

    private void ExitToFight()
    {
        if (finished) return;
        exitRequestedFloor = floor;
        AbilityBookProgress.ClearSession();
        if (live == this) live = null;
        ReleaseWorld();
        AbilityBookWindow.CloseCurrent();
        Destroy(gameObject);
    }

    private void Win()
    {
        if (finished) return;
        finished = true;
        progress = 1f;
        if (pauseButton != null) pauseButton.SetActive(false);
        AbilityBookProgress.MarkDone(floor, Index);
        MiniGameCodes.For(floor, Index);
        MiniGameAttempts.Clear(floor, Index);
        GrantReward();
        RefreshHud();
        RefreshWindowLabels();
        AbilityBookProgress.ClearSession();
        SaveSlots.AutoSave();
        Vector2 at = ball != null ? (Vector2)ball.position : BoardOrigin;
        ArrowFx.Burst(at, 28, Gold, 0.12f, 0.6f, 1.2f);
        RectTransform page = hostPage;
        ending = true;
        if (live == this) live = null;
        ReleaseWorld();
        if (page != null)
        {
            AbilityBookPageMenu.Show(page, "¡CIRCUITO COMPLETADO!",
                RewardLines(), new AbilityBookPageMenu.Option[0]);
            AbilityBookWindow.CloseCurrentAfter(2.5f);
        }
        Destroy(gameObject);
    }

    private void TimeOut()
    {
        if (finished) return;
        finished = true;
        ending = true;
        if (live == this) live = null;
        AbilityBookProgress.ClearSession();
        RectTransform page = hostPage;
        ReleaseWorld();
        ShowGameOver(page, ballSprite, floor, difficulty, seed);
        Destroy(gameObject);
    }

    private Sprite ballSprite;

    private static void ShowGameOver(RectTransform page, Sprite sprite, int floor,
        DifficultyLevel level, int seed)
    {
        bool help = MiniGameAttempts.RegisterFailure(floor, Index);
        List<AbilityBookPageMenu.Option> options = new List<AbilityBookPageMenu.Option>();
        if (help && level != DifficultyLevel.Facil)
        {
            DifficultyLevel easier = level == DifficultyLevel.Dificil
                ? DifficultyLevel.Normal : DifficultyLevel.Facil;
            options.Add(new AbilityBookPageMenu.Option
            {
                Label = "PROBAR EN " + DifficultyName(easier).ToUpper(),
                Color = AbilityBookPageMenu.GoColor,
                Action = () => Create(page, sprite, floor, easier,
                    UnityEngine.Random.Range(1, int.MaxValue), null),
            });
        }
        options.Add(new AbilityBookPageMenu.Option
        {
            Label = "VOLVER A INTENTAR",
            Color = AbilityBookPageMenu.GoColor,
            Action = () => Create(page, sprite, floor, level,
                UnityEngine.Random.Range(1, int.MaxValue), null),
        });
        options.Add(new AbilityBookPageMenu.Option
        {
            Label = "SALIR DEL MINIJUEGO",
            Color = AbilityBookPageMenu.SideColor,
            Action = () => ExitToFightAfterTimeout(floor),
        });
        AbilityBookPageMenu.Show(page, "SE AGOTÓ EL TIEMPO",
            new[] { "El circuito se apagó. El intento no quedó guardado." }, options.ToArray());
    }

    private static void ExitToFightAfterTimeout(int floor)
    {
        exitRequestedFloor = floor;
        AbilityBookProgress.ClearSession();
        AbilityBookWindow.CloseCurrent();
    }

    private void GrantReward()
    {
        MiniGameRewards.Entry[] rewards = MiniGameRewards.For(floor, Index, difficulty);
        if (rewards == null) return;
        for (int i = 0; i < rewards.Length; i++)
            for (int unit = 0; unit < rewards[i].Units; unit++)
                AbilityBookRewards.Grant(rewards[i].Ability, difficulty);
    }

    private string[] RewardLines()
    {
        MiniGameRewards.Entry[] rewards = MiniGameRewards.For(floor, Index, difficulty);
        if (rewards == null || rewards.Length == 0)
            return new[]
            {
                (GameLanguage.IsEnglish ? "Third lock code:  " : "Código del tercer candado:  ") + MiniGameCodes.Display(floor, Index),
            };
        string[] lines = new string[rewards.Length + 1];
        lines[0] = (GameLanguage.IsEnglish ? "Third lock code:  " : "Código del tercer candado:  ") + MiniGameCodes.Display(floor, Index);
        for (int i = 0; i < rewards.Length; i++)
        {
            string label = AbilityPickup.GetLabel(rewards[i].Ability);
            lines[i + 1] = label + (rewards[i].Units > 1 ? "  x" + rewards[i].Units : "");
        }
        return lines;
    }

    private IEnumerator ResumeRoutine()
    {
        resumeFrozen = true;
        if (ballBrain != null) ballBrain.SetFrozen(true);
        float remaining = 1.2f;
        while (remaining > 0f && this == live)
        {
            remaining -= BalanceMiniGame.ChallengeDeltaTime;
            if (feedbackText != null)
                feedbackText.text = (GameLanguage.IsEnglish ? "Resuming in " : "El circuito vuelve en ") + Mathf.CeilToInt(remaining) + "…";
            yield return null;
        }
        resumeFrozen = false;
        if (ballBrain != null && !finished) ballBrain.SetFrozen(false);
        if (!finished) ShowCircuitFeedback("Forma la operación sin cruzar tu trazo.", true);
    }

    private void RefreshHud()
    {
        if (timerText != null)
        {
            float left = Mathf.Max(0f, TimeLimit(difficulty) - elapsed);
            timerText.text = Mathf.FloorToInt(left / 60f).ToString("00")
                + ":" + Mathf.FloorToInt(left % 60f).ToString("00");
            timerText.color = left < 20f ? new Color(1f, 0.34f, 0.27f) : Color.white;
        }
        if (progressText != null)
            progressText.text = (GameLanguage.IsEnglish ? "OP " : "OP ") + (stage + 1) + "/" + Stages
                + (GameLanguage.IsEnglish ? "  PIECES " : "  PIEZAS ")
                + Mathf.Min(nextSymbol, 5) + "/5";
        // Solo se muestra lo recorrido, incluso después de deshacer o cargar.
        int count = 0;
        for (int i = 0; i < route.Count && count < slots.Length; i++)
        {
            if (!symbolsByCell.TryGetValue(route[i], out int index)) continue;
            if (slots[count] != null) slots[count].sprite = SymbolIcon(values[index],index);
            ++count;
        }
        for (; count < slots.Length; count++)
            if (slots[count] != null) slots[count].sprite = BalanceBookArt.EmptyGem;
        if (progressFill != null) progressFill.fillAmount = progress;
    }

    private void RefreshWindowLabels()
    {
        if (!attended) return;
        AbilityBookWindow window = AbilityBookWindow.Current;
        if (window == null) return;
        if (window.AttemptsLabel != null)
            window.AttemptsLabel.text = GameLanguage.Translate(DifficultyName(difficulty))
                + (GameLanguage.IsEnglish ? "   ·   Step  " : "   ·   Operación  ")
                + (stage + 1) + "/" + Stages
                + (GameLanguage.IsEnglish ? "   ·   Connected  " : "   ·   Piezas conectadas  ")
                + Mathf.Min(nextSymbol, 5) + "/5";
        if (window.ResultLabel != null)
            window.ResultLabel.text = (GameLanguage.IsEnglish ? "Your route   " : "Tu trazo   ")
                + (nextSymbol == 0 ? BlankEquation() : ConnectedEquation());
        window.RefreshRewards(difficulty, DifficultyName(difficulty));
    }

    private void BuildHud(RectTransform parent)
    {
        bool compact = parent.rect.width < 382f;
        float clock = compact ? 64f : 76f;
        float pauseWidth = compact ? 68f : 84f;
        timerText = BookChallengeHud.Plate(parent, "Reloj", 6f, clock,
            ShopStatIconFactory.Hourglass, Color.white, null);
        // La chapa dice las DOS cosas: que operacion de las tres y cuantas
        // piezas de esa. Con una sola operacion alcanzaba el contador de
        // piezas; con tres, saber cuantas van es la mitad de la informacion.
        progressText = BookChallengeHud.Plate(parent,"Piezas",10f+clock,compact ? 126f : 148f,
            CircuitBookArt.Amber,Color.white,null);
        progressText.color = MedievalMenuArt.Gold;
        Text pause = BookChallengeHud.Plate(parent, "Pausa", -6f, pauseWidth,
            AbilityHudArt.SystemIcon("Pause"), MedievalMenuArt.Primary, PauseFromButton);
        pause.text = GameLanguage.Translate("PAUSAR");
        pauseButton = pause.transform.parent.gameObject;
        Text exit = BookChallengeHud.Plate(parent, "Salir", -10f-pauseWidth, compact ? 62f : 76f,
            PauseMenuGlyphs.Exit, MedievalMenuArt.Danger, ExitToFight);
        exit.text = GameLanguage.Translate("SALIR");
        progressFill = BookChallengeHud.Progress(parent, progress, false, true);

        Image tray = new GameObject("Secuencia",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
        tray.transform.SetParent(parent,false);
        MedievalMenuArt.Style(tray,MedievalMenuArt.Slot,Color.white);
        tray.pixelsPerUnitMultiplier = 2f;
        tray.raycastTarget = false;
        RectTransform strip = tray.rectTransform;
        strip.anchorMin = strip.anchorMax = strip.pivot = new Vector2(.5f,1f);
        strip.anchoredPosition = new Vector2(0,-37f);
        float side = Mathf.Clamp(parent.rect.height*0.194f - 47f,16f,27f);
        strip.sizeDelta = new Vector2((side+5)*5+10,side+9);
        for(int i=0;i<slots.Length;i++)
        {
            Image piece = new GameObject("Sello"+i,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            slots[i] = piece;
            piece.transform.SetParent(strip,false);
            piece.rectTransform.sizeDelta = Vector2.one*side;
            piece.rectTransform.anchoredPosition = new Vector2((i-2)*(side+5),0f);
            piece.preserveAspect = true;
            piece.raycastTarget = false;
        }
        feedbackText = new GameObject("Aviso",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
        feedbackText.transform.SetParent(parent,false);
        RectTransform rect = feedbackText.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f,0f);
        rect.offsetMin = new Vector2(InputMode.IsTouch ? BookChallengeHud.PadReserve : 12f,23f);
        rect.offsetMax = new Vector2(-12f,Mathf.Clamp(parent.rect.height*.18f,50f,72f));
        feedbackText.font = UiFont.Pixel;
        feedbackText.fontStyle = FontStyle.Bold;
        feedbackText.alignment = TextAnchor.MiddleCenter;
        feedbackText.resizeTextForBestFit = true;
        feedbackText.resizeTextMinSize = 8;
        feedbackText.resizeTextMaxSize = feedbackText.fontSize = 12;
        feedbackText.raycastTarget = false;
        Outline edge = feedbackText.gameObject.AddComponent<Outline>();
        edge.effectColor = new Color32(15,11,29,250);
        edge.effectDistance = new Vector2(1f,-1f);
        ShowCircuitFeedback("Forma la operación sin cruzar tu trazo.", true);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void OnDestroy()
    {
        if (live == this) live = null;
        if (view != null) Destroy(view.gameObject);
        if (board != null) Destroy(board);
    }

    private static SavedState ReadState(string payload)
    {
        if (string.IsNullOrEmpty(payload)) return null;
        try { return JsonUtility.FromJson<SavedState>(payload); }
        catch (Exception) { return null; }
    }

    private static Vector2 CellWorld(Vector2Int cell) => BoardOrigin + (Vector2)cell;
    private static int ToId(Vector2Int cell) => ToId(cell.x, cell.y);
    private static int ToId(int x, int y) => y * Side + x;
    private static Vector2Int FromId(int id) => new Vector2Int(id % Side, id / Side);

    private static float TimeLimit(DifficultyLevel level)
    {
        switch (level)
        {
            case DifficultyLevel.Facil: return 300f;
            case DifficultyLevel.Dificil: return 180f;
            default: return 240f;
        }
    }

    private static string DifficultyName(DifficultyLevel level)
    {
        switch (level)
        {
            case DifficultyLevel.Facil: return "Fácil";
            case DifficultyLevel.Dificil: return "Difícil";
            default: return "Normal";
        }
    }
}
