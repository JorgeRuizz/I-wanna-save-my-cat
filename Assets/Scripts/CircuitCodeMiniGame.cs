using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Desafio de circuito del tercer libro (ID estable 2). El Centro recorre un
/// tablero 6x6 con la daga; conecta cinco piezas y valida la resta al final.
/// La semilla y el recorrido se guardan en AbilityBookProgress.Session.
/// </summary>
public class CircuitCodeMiniGame : MonoBehaviour
{
    private const int Index = 2;
    private const int Side = 6;
    private const float BallDiameter = 0.62f;
    private const float KeyboardStepSeconds = 0.14f;
    private const float DaggerBacktrackAlignment = 0.55f;
    private static readonly Vector2 BoardOrigin = AbilityBookMiniMap.Origin + new Vector2(0f, 300f);
    private static CircuitCodeMiniGame live;
    private static int exitRequestedFloor = -1;

    [Serializable]
    private sealed class SavedState
    {
        public int Version = 2;
        public int[] Values;
        public int[] SymbolCells;
        public int[] PathCells;
        public int NextSymbol;
    }

    private static readonly Color Gold = new Color(1f, 0.72f, 0.24f);
    private static readonly Color Dark = new Color(0.07f, 0.09f, 0.14f, 0.9f);
    private const int SymbolIconSize = 16;
    private static readonly Sprite[] digitIcons = new Sprite[50];
    private static Sprite minusIcon;
    private static Sprite equalsIcon;
    private readonly List<int> route = new List<int>(36);
    private readonly HashSet<int> visited = new HashSet<int>();
    private readonly List<GameObject> pathLines = new List<GameObject>(35);

    private int floor;
    private int seed;
    private int nextSymbol;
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
    private bool daggerBacktrackActive;
    private Coroutine keyboardStepRoutine;

    private GameObject board;
    private Transform ball;
    private AbilityBookBall ballBrain;
    private Rigidbody2D ballBody;
    private AbilityBookMiniCamera view;
    private AbilityBookDagger dagger;
    private RectTransform hostPage;
    private RectTransform viewport;
    private GameObject pageHost;
    private GameObject pauseButton;
    private Text timerText;
    private Text progressText;
    private Text feedbackText;
    private Text equationHintText;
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
                "Encuentra dos números, -, = y el resultado en el tablero 6x6.",
                "Conéctalos en cualquier orden; la resta se valida al final y el trazo no puede cruzarse.",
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
            Label = DifficultyName(level).ToUpper() + "   ·   "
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
        AbilityBookPageMenu.Show(page, "CIRCUITO EN PAUSA",
            new[]
            {
                "Símbolos conectados:  " + reached + "/5",
                "Dificultad:  " + DifficultyName(saved.Difficulty),
            },
            new[]
            {
                new AbilityBookPageMenu.Option
                {
                    Label = "REANUDAR",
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
        GenerateSymbols();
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
        if (saved != null) Restore(saved);
        live = this;
        progress = nextSymbol / 5f;
        Attach(page);
        AbilityBookProgress.ClearSession();
        if (saved != null) StartCoroutine(ResumeRoutine());
    }

    private void GenerateSymbols()
    {
        System.Random random = new System.Random(seed);
        int minuend = 0, subtrahend = 0, result = 0;
        for (int tries = 0; tries < 32; tries++)
        {
            minuend = random.Next(6, 10);
            subtrahend = random.Next(1, 5);
            result = minuend - subtrahend;
            if (result > 0 && result != subtrahend) break;
        }
        values = new[] { minuend, -1, subtrahend, -2, result };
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
        symbolsByCell = new Dictionary<int, int>(5);
        for (int i = 0; i < symbolCells.Length; i++) symbolsByCell[symbolCells[i]] = i;
    }

    private void BuildTiles()
    {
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
                int symbolIndex;
                if (symbolsByCell.TryGetValue(id, out symbolIndex))
                {
                    renderer.color = SymbolTileColor(symbolIndex);
                    BuildSymbolIcon(tile.transform, values[symbolIndex], symbolIndex);
                }
            }
        }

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
        SpriteRenderer renderer = edge.AddComponent<SpriteRenderer>();
        renderer.sprite = AbilityBookTileFactory.Wall(1, true).sprite;
        renderer.sortingOrder = 3;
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

    private static void BuildSymbolIcon(Transform parent, int value, int symbolIndex)
    {
        GameObject icon = new GameObject("PiezaDeEcuacion");
        icon.transform.SetParent(parent, false);
        icon.transform.localPosition = new Vector3(0f, 0f, -0.08f);
        icon.transform.localScale = Vector3.one * 0.66f;
        SpriteRenderer renderer = icon.AddComponent<SpriteRenderer>();
        renderer.sprite = SymbolIcon(value, symbolIndex);
        renderer.sortingOrder = 6;
    }

    private static Sprite SymbolIcon(int value, int symbolIndex)
    {
        if (value == -1)
        {
            if (minusIcon == null) minusIcon = BuildSymbolSprite(value, symbolIndex);
            return minusIcon;
        }
        if (value == -2)
        {
            if (equalsIcon == null) equalsIcon = BuildSymbolSprite(value, symbolIndex);
            return equalsIcon;
        }

        int digit = Mathf.Clamp(value, 0, 9);
        int cacheIndex = symbolIndex * 10 + digit;
        if (digitIcons[cacheIndex] == null)
            digitIcons[cacheIndex] = BuildSymbolSprite(digit, symbolIndex);
        return digitIcons[cacheIndex];
    }

    private static Sprite BuildSymbolSprite(int value, int symbolIndex)
    {
        Color[] pixels = new Color[SymbolIconSize * SymbolIconSize];
        Color plate = new Color(0.035f, 0.045f, 0.075f, 1f);
        Color border = SymbolTileColor(symbolIndex);
        Color inkShadow = new Color(0.005f, 0.008f, 0.018f, 1f);
        Color ink = new Color(1f, 0.95f, 0.72f, 1f);

        for (int y = 1; y < SymbolIconSize - 1; y++)
        {
            for (int x = 1; x < SymbolIconSize - 1; x++)
            {
                bool edge = x == 1 || x == SymbolIconSize - 2
                    || y == 1 || y == SymbolIconSize - 2;
                SetSymbolPixel(pixels, x, y, edge ? border : plate);
            }
        }

        if (value == -1 || value == -2)
        {
            int[] rows = value == -1 ? new[] { 7, 8 } : new[] { 5, 6, 9, 10 };
            for (int row = 0; row < rows.Length; row++)
                for (int x = 5; x <= 10; x++)
                    SetSymbolPixel(pixels, x + 1, rows[row] - 1, inkShadow);
            for (int row = 0; row < rows.Length; row++)
                for (int x = 5; x <= 10; x++)
                    SetSymbolPixel(pixels, x, rows[row], ink);
        }
        else
        {
            string[] glyph = DigitGlyph(value);
            for (int row = 0; row < glyph.Length; row++)
            {
                int y = 11 - row * 2;
                for (int column = 0; column < glyph[row].Length; column++)
                {
                    if (glyph[row][column] != '1') continue;
                    int x = 5 + column * 2;
                    SetSymbolPixel(pixels, x + 1, y - 1, inkShadow);
                    SetSymbolPixel(pixels, x + 2, y - 1, inkShadow);
                    SetSymbolPixel(pixels, x + 1, y, inkShadow);
                    SetSymbolPixel(pixels, x + 2, y, inkShadow);
                }
            }

            for (int row = 0; row < glyph.Length; row++)
            {
                int y = 11 - row * 2;
                for (int column = 0; column < glyph[row].Length; column++)
                {
                    if (glyph[row][column] != '1') continue;
                    int x = 5 + column * 2;
                    SetSymbolPixel(pixels, x, y, ink);
                    SetSymbolPixel(pixels, x + 1, y, ink);
                    SetSymbolPixel(pixels, x, y + 1, ink);
                    SetSymbolPixel(pixels, x + 1, y + 1, ink);
                }
            }
        }

        Texture2D texture = new Texture2D(SymbolIconSize, SymbolIconSize,
            TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "PiezaCircuito_" + value + "_" + symbolIndex,
        };
        texture.SetPixels(pixels);
        texture.Apply(false, false);
        Sprite sprite = Sprite.Create(texture,
            new Rect(0, 0, SymbolIconSize, SymbolIconSize),
            new Vector2(0.5f, 0.5f), SymbolIconSize);
        sprite.name = texture.name + "Sprite";
        return sprite;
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

    private static void SetSymbolPixel(Color[] pixels, int x, int y, Color color)
    {
        if (x < 0 || y < 0 || x >= SymbolIconSize || y >= SymbolIconSize) return;
        pixels[y * SymbolIconSize + x] = color;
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

    private void Restore(AbilityBookProgress.Session saved)
    {
        elapsed = Mathf.Max(0f, saved.Elapsed);
        SavedState state = ReadState(saved.Payload);
        if (state != null && (state.Version == 1 || state.Version == 2)
            && state.Values != null
            && state.Values.Length == 5 && state.SymbolCells != null
            && state.SymbolCells.Length == 5)
        {
            values = state.Values;
            symbolCells = state.SymbolCells;
            symbolsByCell.Clear();
            for (int i = 0; i < 5; i++) symbolsByCell[symbolCells[i]] = i;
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
        progress = nextSymbol / 5f;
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

        // La daga puede deshacer únicamente el extremo del circuito y solo
        // cuando el golpe fue dirigido hacia el tramo inmediatamente anterior.
        // WASD nunca entra por esta ruta: solo el impacto de daga la habilita.
        if (daggerBacktrackActive)
        {
            if (route.Count > 1 && target == FromId(route[route.Count - 2]))
            {
                UndoLastCell();
                return;
            }

            daggerBacktrackActive = false;
            RejectStep("Para corregir el circuito, golpea con la daga hacia el tramo anterior.");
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

        daggerBacktrackActive = false;
        Vector2Int next = currentCell + direction;
        if (next.x < 0 || next.x >= Side || next.y < 0 || next.y >= Side)
        {
            ShowCircuitFeedback("El borde del tablero bloquea esa dirección.", false);
            return;
        }

        if (visited.Contains(ToId(next)))
        {
            ShowCircuitFeedback("Esa loseta ya está conectada. WASD no deshace el trazo; usa la daga hacia atrás.", false);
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

    private void HandleDaggerHit(Vector2 direction)
    {
        if (finished || ballBrain == null || ballBrain.Falling) return;

        // Si el golpe interrumpe un paso WASD, el paso no se registra a medias;
        // la daga lanza el Centro desde la última loseta completada.
        if (keyboardStepRoutine != null)
        {
            StopCoroutine(keyboardStepRoutine);
            keyboardStepRoutine = null;
            if (ballBody != null) ballBody.position = CellWorld(currentCell);
        }
        else
        {
            ProcessBallPosition();
        }

        daggerBacktrackActive = false;
        if (finished || route.Count < 2) return;

        Vector2 previousSegment = CellWorld(FromId(route[route.Count - 2]))
            - CellWorld(currentCell);
        daggerBacktrackActive = Vector2.Dot(direction.normalized,
            previousSegment.normalized) >= DaggerBacktrackAlignment;

        if (daggerBacktrackActive)
            ShowCircuitFeedback("Golpe hacia atrás: el tramo anterior se deshará.", true);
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
        progress = nextSymbol / 5f;
        ShowCircuitFeedback("Tramo deshecho. Elige otra loseta con WASD o impulsa el Centro con la daga.", true);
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
            progress = nextSymbol / 5f;
            if (feedbackText != null)
            {
                feedbackText.color = new Color(0.95f, 0.9f, 0.68f);
                feedbackText.text = "Pieza " + nextSymbol + "/5 conectada. La secuencia se revisa al final.";
            }
            if (nextSymbol >= 5)
            {
                if (IsEquationRouteCorrect()) Win();
                else ResetAfterWrongEquation();
                return false;
            }
        }
        return true;
    }

    private bool IsEquationRouteCorrect()
    {
        int expectedSymbol = 0;
        for (int i = 0; i < route.Count; i++)
        {
            int symbolIndex;
            if (!symbolsByCell.TryGetValue(route[i], out symbolIndex)) continue;
            if (symbolIndex != expectedSymbol) return false;
            expectedSymbol++;
        }

        return expectedSymbol == 5 && values[0] - values[2] == values[4];
    }

    private string ConnectedEquation()
    {
        string expression = string.Empty;
        for (int i = 0; i < route.Count; i++)
        {
            int symbolIndex;
            if (!symbolsByCell.TryGetValue(route[i], out symbolIndex)) continue;
            if (expression.Length > 0) expression += " ";
            expression += SymbolText(symbolIndex);
        }
        return expression;
    }

    private string SymbolText(int symbolIndex)
    {
        int value = values[symbolIndex];
        return value == -1 ? "-" : value == -2 ? "=" : value.ToString();
    }

    private void ResetAfterWrongEquation()
    {
        string attempted = ConnectedEquation();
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
        progress = nextSymbol / 5f;
        if (ballBrain != null) ballBrain.Respawn(CellWorld(currentCell));
        else if (ball != null) ball.position = CellWorld(currentCell);
        if (feedbackText != null)
        {
            feedbackText.color = new Color(1f, 0.48f, 0.42f);
            feedbackText.text = "Incorrecta: " + attempted
                + "\nSe reinició el trazo. Prueba número - número = resultado.";
        }
        RefreshHud();
        RefreshWindowLabels();
    }

    private void RejectStep(string message)
    {
        if (ballBrain != null) ballBrain.Respawn(CellWorld(currentCell));
        if (feedbackText != null)
        {
            feedbackText.color = new Color(1f, 0.48f, 0.42f);
            feedbackText.text = message;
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
        renderer.sprite = PixelSprite;
        renderer.color = Gold;
        renderer.sortingOrder = 4;
        Vector2 delta = (Vector2)(to - from);
        line.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        // Centro a centro entre losetas: al medir una celda completa, los
        // segmentos consecutivos se tocan sin dejar huecos en las esquinas.
        line.transform.localScale = new Vector3(1f, 0.11f, 1f);
        pathLines.Add(line);
    }

    private static Sprite pixelSprite;
    private static Sprite PixelSprite
    {
        get
        {
            if (pixelSprite != null) return pixelSprite;
            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            pixelSprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            return pixelSprite;
        }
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
        dagger = AbilityBookDagger.Create(view, viewport, ballBrain, board.transform,
            HandleDaggerHit);

        // El pad de direcciones del celular: un paso de loseta por pulsacion,
        // igual que WASD.
        MiniGameTouchPad.Ensure(pageHost.transform);
        BuildTimer(pageHost.transform);
        BuildProgress(pageHost.transform);
        pauseButton = BuildButton(pageHost.transform, "Pausa", "PAUSAR",
            new Vector2(1f, 1f), new Vector2(-4f, -4f), new Vector2(54f, 20f),
            Dark, PauseFromButton);
        BuildButton(pageHost.transform, "Salir", "SALIR",
            new Vector2(1f, 1f), new Vector2(-62f, -4f), new Vector2(56f, 20f),
            new Color(0.35f, 0.14f, 0.12f, 0.9f), ExitToFight);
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
        if (dagger != null) Destroy(dagger.gameObject);
        dagger = null;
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
        if (dagger != null) Destroy(dagger.gameObject);
        dagger = null;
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
                "Código del tercer candado:  " + MiniGameCodes.Display(floor, Index),
            };
        string[] lines = new string[rewards.Length + 1];
        lines[0] = "Código del tercer candado:  " + MiniGameCodes.Display(floor, Index);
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
                feedbackText.text = "El circuito vuelve en " + Mathf.CeilToInt(remaining) + "…";
            yield return null;
        }
        resumeFrozen = false;
        if (ballBrain != null && !finished) ballBrain.SetFrozen(false);
    }

    private void RefreshHud()
    {
        if (timerText != null)
        {
            float left = Mathf.Max(0f, TimeLimit(difficulty) - elapsed);
            timerText.text = "T " + Mathf.FloorToInt(left / 60f).ToString("00")
                + ":" + Mathf.FloorToInt(left % 60f).ToString("00");
            timerText.color = left < 20f ? new Color(1f, 0.34f, 0.27f) : Color.white;
        }
        if (progressText != null) progressText.text = "PIEZAS  " + Mathf.Min(nextSymbol, 5) + "/5";
        if (progressFill != null) progressFill.fillAmount = progress;
    }

    private void RefreshWindowLabels()
    {
        if (!attended) return;
        AbilityBookWindow window = AbilityBookWindow.Current;
        if (window == null) return;
        if (window.AttemptsLabel != null)
            window.AttemptsLabel.text = DifficultyName(difficulty) + "   ·   conectados: "
                + Mathf.Min(nextSymbol, 5) + "/5";
        if (window.ResultLabel != null && !finished)
            window.ResultLabel.text = "Resultado:  circuito " + Mathf.Min(nextSymbol, 5) + "/5";
        if (window.AbilityStateLabel != null)
            window.AbilityStateLabel.text = AbilityBookRewards.StateText(
                AbilityBookProgress.AbilityFor(floor, Index));
    }

    private void BuildTimer(Transform parent)
    {
        GameObject plate = new GameObject("FondoReloj", typeof(RectTransform), typeof(Image));
        plate.transform.SetParent(parent, false);
        RectTransform plateRect = plate.GetComponent<RectTransform>();
        plateRect.anchorMin = plateRect.anchorMax = new Vector2(0f, 1f);
        plateRect.pivot = new Vector2(0f, 1f);
        plateRect.anchoredPosition = new Vector2(4f, -4f);
        plateRect.sizeDelta = new Vector2(64f, 20f);
        Image bg = plate.GetComponent<Image>();
        bg.color = Dark;
        bg.raycastTarget = false;

        timerText = CreateLabel(parent, "Reloj", new Vector2(0f, 1f),
            new Vector2(4f, -4f), new Vector2(64f, 20f), 12, TextAnchor.MiddleCenter);
        timerText.transform.SetAsLastSibling();
    }

    private void BuildProgress(Transform parent)
    {
        progressText = CreateLabel(parent, "Circuito", new Vector2(0.5f, 1f),
            new Vector2(0f, -4f), new Vector2(140f, 20f), 11, TextAnchor.MiddleCenter);
        progressText.color = Gold;
        equationHintText = CreateLabel(parent, "InstruccionEcuacion", new Vector2(0.5f, 1f),
            new Vector2(0f, -25f), new Vector2(310f, 32f), 9, TextAnchor.MiddleCenter);
        equationHintText.text = "META: número - número = resultado\nUne las 5 piezas en cualquier orden.";
        equationHintText.color = new Color(0.96f, 0.92f, 0.78f);
        feedbackText = CreateLabel(parent, "Aviso", new Vector2(0.5f, 0f),
            new Vector2(0f, 31f), new Vector2(330f, 30f), 9, TextAnchor.MiddleCenter);
        feedbackText.text = GameLanguage.Translate(
            "WASD: avanza una loseta. Daga hacia atrás: deshace el último tramo.");
        GameObject track = new GameObject("BarraDeProgreso", typeof(RectTransform), typeof(Image));
        track.transform.SetParent(parent, false);
        RectTransform rect = track.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.2f, 0f);
        rect.anchorMax = new Vector2(0.8f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 7f);
        rect.sizeDelta = new Vector2(0f, 9f);
        track.GetComponent<Image>().color = Dark;
        progressFill = new GameObject("Relleno", typeof(RectTransform), typeof(Image))
            .GetComponent<Image>();
        progressFill.transform.SetParent(track.transform, false);
        RectTransform fillRect = progressFill.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(1f, 1f);
        fillRect.offsetMax = new Vector2(-1f, -1f);
        progressFill.type = Image.Type.Filled;
        progressFill.fillMethod = Image.FillMethod.Horizontal;
        progressFill.color = Gold;
        progressFill.raycastTarget = false;
    }

    private static Text CreateLabel(Transform parent, string name, Vector2 anchor,
        Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Text text = obj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private static GameObject BuildButton(Transform parent, string name, string label,
        Vector2 anchor, Vector2 position, Vector2 size, Color color, Action action)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = obj.GetComponent<Image>();
        image.color = color;
        Button button = obj.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => action());
        Text text = CreateLabel(obj.transform, "Texto", new Vector2(0.5f, 0.5f),
            Vector2.zero, size, 10, TextAnchor.MiddleCenter);
        text.text = label;
        return obj;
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
        if (dagger != null) Destroy(dagger.gameObject);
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
