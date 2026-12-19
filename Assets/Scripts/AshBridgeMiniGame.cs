using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Segundo minijuego del libro. Explora con el Centro un laberinto de
/// losas temporales, encuentra y memoriza tres cifras del segundo candado, y
/// vuelve al inicio si cae y recibe presión de parvadas de vampiros.
/// Comparte ventana, cámara, bola, daga, reloj y premios con el primer
/// minijuego sin reutilizar su mapa.</summary>
public class AshBridgeMiniGame : MonoBehaviour
{
    private const int Index = 1;
    private const float BallDiameter = 0.62f;
    private const float FallReturnDelay = 0.75f;
    private const float ResumeFreeze = 2.5f;
    private const float CodeDigitRadius = 0.72f;
    // Must overcome AbilityBookBall's manual ground drag while input is held;
    // the lower max speed keeps this correction gentler than a dagger hit.
    private const float SteeringAcceleration = 24f;
    private const float SteeringMaxSpeed = 5.2f;
    private const float VampireFirstFlockDelay = 5f;
    private const float VampireContactRadius = 0.58f;

    private sealed class FlyingVampire
    {
        public Transform Transform;
        public SpriteRenderer Renderer;
        public Vector2 Origin;
        public Vector2 Direction;
        public Vector2 Side;
        public float Speed;
        public float Sway;
        public float Phase;
        public float Age;
        public float FrameTimer;
        public int Frame;
        public bool HitCenter;
    }

    private static AshBridgeMiniGame live;
    private static int exitRequestedFloor = -1;

    [Serializable]
    private class SavedState
    {
        public int Version = 3;
        public int DigitMask;
        // Campo conservado solo para leer sesiones v1, donde representaba brasas.
        // Las brasas antiguas no equivalen a las nuevas cifras de la clave.
        public int EmberMask;
        public AshBridgeMiniMap.CellAge[] CrumblingCells;
    }

    public static AshBridgeMiniGame Live => live;
    public int Floor => floor;

    private AshBridgeMiniMap board;
    private AbilityBookMiniCamera view;
    private AbilityBookBall ballBrain;
    private AbilityBookDagger dagger;
    private Transform ball;
    private Sprite ballSprite;
    private RectTransform hostPage;
    private RectTransform viewport;
    private GameObject pageHost;
    private PageLink pageLink;
    private GameObject pauseButton;
    private Text timerText;
    private Text codeText;
    private Text resultText;
    private Image progressFill;
    private readonly SpriteRenderer[] codeMarkers = new SpriteRenderer[3];
    private readonly List<FlyingVampire> flyingVampires = new List<FlyingVampire>();
    private SpriteRenderer exitMarker;
    private DifficultyLevel difficulty;
    private int floor;
    private int seed;
    private int digitMask;
    private string codeDigits;
    private int falls;
    private float elapsed;
    private float progress;
    private float timerRefresh;
    private float progressRefresh;
    private float feedbackUntil;
    private float lastCollapseWarning = 1.2f;
    private float lastCollapseSink = 0.24f;
    private float vampireFlockTimer = VampireFirstFlockDelay;
    private float vampireContactCooldown;
    private Rigidbody2D ballBody;
    private Vector2 lastBallPosition;
    private bool finished;
    private bool attended;
    private bool menuOpen;
    private bool resumeFrozen;
    private bool fallRoutineRunning;
    private bool ending;
    private string feedback = "";

    public static float ProgressFor(int floor)
    {
        if (live != null && live.floor == floor) return live.progress;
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
            if (resumeSavedSessionImmediately)
                Create(page, ballSprite, saved.Difficulty, saved.Seed, saved);
            else
                ShowPauseMenu(page, ballSprite, floor, saved);
            return;
        }

        ShowDifficultyMenu(page, ballSprite, floor);
    }

    private static void ShowDifficultyMenu(RectTransform page, Sprite ballSprite, int floor)
    {
        AbilityBookWindow window = AbilityBookWindow.Current;
        if (window != null && window.RewardLabel != null)
            window.RewardLabel.text = "Recompensa:  elige la dificultad";

        AbilityBookPageMenu.Show(page, "ELIGE LA DIFICULTAD",
            new[]
            {
                "Encuentra y recuerda tres cifras ocultas en el laberinto.",
                "Esquiva las parvadas: sus golpes pueden desviar al Centro.",
            },
            new[]
            {
                DifficultyOption(page, ballSprite, DifficultyLevel.Facil,
                    new Color(0.22f, 0.42f, 0.28f, 0.92f)),
                DifficultyOption(page, ballSprite, DifficultyLevel.Normal,
                    new Color(0.22f, 0.32f, 0.46f, 0.92f)),
                DifficultyOption(page, ballSprite, DifficultyLevel.Dificil,
                    new Color(0.48f, 0.22f, 0.18f, 0.92f)),
            });
    }

    private static AbilityBookPageMenu.Option DifficultyOption(RectTransform page,
        Sprite ballSprite, DifficultyLevel level, Color color)
    {
        return new AbilityBookPageMenu.Option
        {
            Label = DifficultyName(level).ToUpper()
                + "   ·   " + AbilityBookRewards.LevelRangeText(level),
            Color = color,
            Action = () => Create(page, ballSprite, level, UnityEngine.Random.Range(1, int.MaxValue), null),
        };
    }

    private static void ShowPauseMenu(RectTransform page, Sprite ballSprite, int floor,
        AbilityBookProgress.Session saved)
    {
        SavedState state = ReadState(saved.Payload);
        int digits = CountBits(state != null && state.Version >= 2
            ? state.DigitMask : 0);
        AbilityBookPageMenu.Show(page, "DESAFÍO EN PAUSA",
            new[]
            {
                "Intento:  " + (MiniGameAttempts.FailuresOf(floor, Index) + 1),
                "Cifras encontradas:  " + digits + "/3   ·   caídas:  " + saved.Falls,
                "Dificultad:  " + DifficultyName(saved.Difficulty),
            },
            new[]
            {
                new AbilityBookPageMenu.Option
                {
                    Label = "REANUDAR",
                    Color = AbilityBookPageMenu.GoColor,
                    Action = () => Create(page, ballSprite, saved.Difficulty, saved.Seed, saved),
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

        Create(hostPage, ballSprite, difficulty, seed, null);
    }

    private static AshBridgeMiniGame Create(RectTransform page, Sprite ballSprite,
        DifficultyLevel level, int seed, AbilityBookProgress.Session saved)
    {
        if (page == null) return null;

        GameObject obj = new GameObject("DesafioElPuenteDeCeniza");
        AshBridgeMiniGame game = obj.AddComponent<AshBridgeMiniGame>();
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
            game.ReleaseWorld();
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
            throw;
        }
        return game;
    }

    private void Build(RectTransform page, AbilityBookProgress.Session saved)
    {
        lastCollapseWarning = WarningSeconds(difficulty);
        lastCollapseSink = 0.24f;
        codeDigits = MiniGameCodes.For(floor, Index).ToString(
            "D" + MiniGameCodes.DigitsForLock(Index),
            System.Globalization.CultureInfo.InvariantCulture);
        board = AshBridgeMiniMap.Create(seed, difficulty);
        BuildBall();
        view = AbilityBookMiniCamera.Create(ball, board.Bounds);
        BuildCodeDigits();
        BuildExit();

        if (saved != null) RestoreFrom(saved);

        live = this;
        lastBallPosition = ball.position;
        RefreshProgress();
        Attach(page);
        AbilityBookProgress.ClearSession();

        if (saved != null) StartCoroutine(ResumeRoutine());
    }

    private void BuildBall()
    {
        GameObject obj = new GameObject("CentroDelPuente");
        obj.transform.SetParent(board.transform, true);
        obj.transform.position = board.BallStart;

        GameObject artObject = new GameObject("DibujoDelCentro");
        artObject.transform.SetParent(obj.transform, false);
        SpriteRenderer renderer = artObject.AddComponent<SpriteRenderer>();
        renderer.sprite = ballSprite;
        renderer.sortingOrder = 5;

        obj.transform.localScale = Vector3.one * BallDiameter;
        CircleCollider2D collider = obj.AddComponent<CircleCollider2D>();
        collider.radius = 0.5f;
        collider.sharedMaterial = new PhysicsMaterial2D("CentroPuente")
        {
            bounciness = 0.75f,
            friction = 0f,
        };

        Rigidbody2D body = obj.AddComponent<Rigidbody2D>();
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        ballBody = body;

        ballBrain = obj.AddComponent<AbilityBookBall>();
        ballBrain.Setup(board.IsDeadly, board.HoleCenter, artObject.transform, HandleFall);
        ball = obj.transform;
    }

    private void BuildCodeDigits()
    {
        for (int i = 0; i < codeMarkers.Length; i++)
        {
            int digit = codeDigits[i] - '0';
            codeMarkers[i] = board.CreateMarker(AshBridgeTileFactory.CodeDigit(digit, i),
                board.CodePointAt(i), 0.92f, Color.white, "CifraDeClave_" + (i + 1));
        }
        RefreshCodeDigits();
    }

    private void BuildExit()
    {
        exitMarker = board.CreateMarker(AshBridgeTileFactory.Exit, board.Goal, 0.88f,
            digitMask == 7 ? OpenExitColor : ClosedExitColor, "TerminalDelCandado");
    }

    private static readonly Color OpenExitColor = new Color(0.72f, 1f, 0.69f, 1f);
    private static readonly Color ClosedExitColor = new Color(0.60f, 0.65f, 0.72f, 0.85f);

    private void RestoreFrom(AbilityBookProgress.Session saved)
    {
        elapsed = Mathf.Max(0f, saved.Elapsed);
        falls = Mathf.Max(0, saved.Falls);
        progress = Mathf.Clamp01(saved.Progress);

        SavedState state = ReadState(saved.Payload);
        if (state != null && state.Version >= 1 && state.Version <= 3)
        {
            digitMask = state.Version >= 2 ? state.DigitMask & 7 : 0;
            if (state.Version >= 2)
                board.RestoreCellAges(state.CrumblingCells, lastCollapseWarning, lastCollapseSink);
        }
        else digitMask = 0;

        Vector2 restored = new Vector2(saved.BallX, saved.BallY);
        if ((state != null && state.Version < 2) || board.IsDeadly(restored))
        {
            board.ResetCrumbling();
            restored = board.BallStart;
        }
        ballBrain.Respawn(restored);
        RefreshCodeDigits();
        RefreshExit();
    }

    private static SavedState ReadState(string payload)
    {
        if (string.IsNullOrEmpty(payload)) return null;
        try { return JsonUtility.FromJson<SavedState>(payload); }
        catch (Exception) { return null; }
    }

    private void Update()
    {
        if (this != live) return;

        float dt = BalanceMiniGame.ChallengeDeltaTime;
        if (finished)
        {
            RefreshTimer();
            return;
        }

        if (menuOpen || resumeFrozen)
        {
            RefreshTimer();
            RefreshProgress();
            return;
        }

        // ====================== ESTE MINIJUEGO NO TIENE RELOJ ======================
        //
        // Aca habia un `if (elapsed >= TimeLimit(difficulty)) TimeOut();`, y
        // sobraba por lo que el Puente de Ceniza ES: un juego de MEMORIZAR
        // tres cifras cruzando un puente que se deshace bajo los pies.
        //
        // El puente ya es el reloj. Cada losa pisada empieza a hundirse sola
        // (`board.Tick`), asi que quedarse quieto no es una opcion y demorarse
        // se castiga solo, con el piso. Encima un cronometro habria metido una
        // segunda cuenta atras compitiendo con esa — y la que el jugador mira
        // es la del suelo, no un numero en la esquina.
        //
        // Lo que queda midiendo la pericia es la cantidad de INTENTOS
        // (`MiniGameAttempts`), que es lo que de verdad importa en un juego de
        // memoria: no cuanto tardaste, cuantas veces tuviste que volver.
        //
        // `elapsed` se sigue contando porque el resumen lo muestra como "lo
        // que llevas", y el guardado lo necesita para no reiniciarlo al cerrar
        // el libro; lo que ya no hace es matar a nadie.
        elapsed += dt;

        if (ballBrain == null) return;
        if (board.Lava.Tick(dt, ball.position, view, ballBrain.Falling ? null : ballBody))
        {
            feedback = "¡Erupción! Esquiva los círculos rojos.";
            feedbackUntil = Time.unscaledTime + 1.7f;
        }

        if (ballBrain.Falling)
        {
            timerRefresh -= Time.unscaledDeltaTime;
            if (timerRefresh <= 0f)
            {
                timerRefresh = 0.08f;
                RefreshTimer();
            }
            return;
        }

        Vector2 input = new Vector2(
            (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f),
            (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f));

        // EL PAD DEL CELULAR, por el mismo sitio y con la misma cuenta. Pisa
        // el teclado cuando hay dedo apoyado, y devuelve cero cuando no hay
        // pad: en la computadora esto no existe (ver `MiniGameTouchInput`).
        Vector2 touchSteer = MiniGameTouchInput.Current;
        if (touchSteer.sqrMagnitude > 0.01f) input = touchSteer;
        ballBrain.Steer(input, SteeringAcceleration, SteeringMaxSpeed);

        Vector2 current = ball.position;
        board.TouchSegment(lastBallPosition, current);
        board.Tick(dt, lastCollapseWarning, lastCollapseSink);
        lastBallPosition = current;

        TickVampires(dt);
        CheckCodeDigits();
        CheckExit();
        if (finished) return;

        timerRefresh -= Time.unscaledDeltaTime;
        if (timerRefresh <= 0f)
        {
            timerRefresh = 0.08f;
            RefreshTimer();
        }

        progressRefresh -= Time.unscaledDeltaTime;
        if (progressRefresh <= 0f)
        {
            progressRefresh = 0.1f;
            RefreshProgress();
            RefreshPageLabels();
        }
        RefreshFeedback();
    }

    /// <summary>Las parvadas entran desde un borde del laberinto y fijan su
    /// rumbo hacia la posición actual del Centro. Cruzan el mapa como en el
    /// gameplay y, si lo alcanzan, lo empujan para desestabilizar su recorrido.</summary>
    private void TickVampires(float dt)
    {
        if (board == null || ball == null || ballBody == null || ballBrain == null) return;

        vampireContactCooldown = Mathf.Max(0f, vampireContactCooldown - dt);
        vampireFlockTimer -= dt;
        if (vampireFlockTimer <= 0f)
        {
            SpawnVampireFlock();
            vampireFlockTimer = VampireFlockInterval();
        }

        Rect bounds = board.Bounds;
        Sprite[] frames = VampireSpriteFactory.Frames;
        Vector2 centerPosition = ball.position;

        for (int i = flyingVampires.Count - 1; i >= 0; i--)
        {
            FlyingVampire vampire = flyingVampires[i];
            if (vampire.Transform == null)
            {
                flyingVampires.RemoveAt(i);
                continue;
            }

            vampire.Age += dt;
            Vector2 at = vampire.Origin + vampire.Direction * (vampire.Speed * vampire.Age)
                + vampire.Side * (Mathf.Sin(vampire.Age * 8f + vampire.Phase) * vampire.Sway);
            vampire.Transform.position = at;

            vampire.FrameTimer -= dt;
            if (vampire.FrameTimer <= 0f && frames != null && frames.Length > 0)
            {
                vampire.FrameTimer = 0.09f;
                vampire.Frame = (vampire.Frame + 1) % frames.Length;
                vampire.Renderer.sprite = frames[vampire.Frame];
            }

            if (!vampire.HitCenter && vampireContactCooldown <= 0f
                && (centerPosition - at).sqrMagnitude <= VampireContactRadius * VampireContactRadius)
            {
                vampire.HitCenter = true;
                vampireContactCooldown = 0.55f;

                Vector2 shove = centerPosition - at;
                if (shove.sqrMagnitude < 0.0001f) shove = -vampire.Direction;
                float force = difficulty == DifficultyLevel.Facil ? 4.6f
                    : difficulty == DifficultyLevel.Dificil ? 6.2f : 5.4f;
                ballBody.AddForce(shove.normalized * force, ForceMode2D.Impulse);

                feedback = "¡Parvada de vampiros! El Centro perdió el equilibrio.";
                feedbackUntil = Time.unscaledTime + 1.7f;
            }

            if (at.x < bounds.xMin - 1.5f || at.x > bounds.xMax + 1.5f
                || at.y < bounds.yMin - 1.5f || at.y > bounds.yMax + 1.5f)
            {
                Destroy(vampire.Transform.gameObject);
                flyingVampires.RemoveAt(i);
            }
        }
    }

    private void SpawnVampireFlock()
    {
        if (board == null || ball == null) return;

        Rect bounds = board.Bounds;
        Vector2 target = ball.position;
        Vector2 edgePoint;
        switch (UnityEngine.Random.Range(0, 4))
        {
            case 0: edgePoint = new Vector2(bounds.xMin - 0.8f,
                UnityEngine.Random.Range(bounds.yMin + 1f, bounds.yMax - 1f)); break;
            case 1: edgePoint = new Vector2(bounds.xMax + 0.8f,
                UnityEngine.Random.Range(bounds.yMin + 1f, bounds.yMax - 1f)); break;
            case 2: edgePoint = new Vector2(
                UnityEngine.Random.Range(bounds.xMin + 1f, bounds.xMax - 1f), bounds.yMin - 0.8f); break;
            default: edgePoint = new Vector2(
                UnityEngine.Random.Range(bounds.xMin + 1f, bounds.xMax - 1f), bounds.yMax + 0.8f); break;
        }

        Vector2 baseDirection = target - edgePoint;
        if (baseDirection.sqrMagnitude < 0.001f) baseDirection = Vector2.right;
        baseDirection.Normalize();
        Vector2 side = new Vector2(-baseDirection.y, baseDirection.x);

        int minimum = difficulty == DifficultyLevel.Facil ? 4
            : difficulty == DifficultyLevel.Dificil ? 7 : 5;
        int maximum = difficulty == DifficultyLevel.Facil ? 5
            : difficulty == DifficultyLevel.Dificil ? 9 : 7;
        int count = UnityEngine.Random.Range(minimum, maximum + 1);
        Sprite[] frames = VampireSpriteFactory.Frames;

        for (int i = 0; i < count; i++)
        {
            float spread = (i - (count - 1) * 0.5f)
                * UnityEngine.Random.Range(0.18f, 0.3f);
            Vector2 origin = edgePoint + side * spread;
            Vector2 aim = target + side * spread * 0.2f;
            Vector2 direction = aim - origin;
            if (direction.sqrMagnitude < 0.001f) direction = baseDirection;
            direction.Normalize();

            GameObject obj = new GameObject("VampiroDelLaberinto");
            obj.transform.SetParent(board.transform, true);
            obj.transform.position = origin;
            obj.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.52f, 0.68f);

            SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = frames != null && frames.Length > 0 ? frames[0] : null;
            renderer.sortingOrder = 7;
            renderer.flipX = direction.x < 0f;

            float speed = difficulty == DifficultyLevel.Facil
                ? UnityEngine.Random.Range(7f, 9f)
                : difficulty == DifficultyLevel.Dificil
                    ? UnityEngine.Random.Range(9f, 11f)
                    : UnityEngine.Random.Range(8f, 10f);

            flyingVampires.Add(new FlyingVampire
            {
                Transform = obj.transform,
                Renderer = renderer,
                Origin = origin,
                Direction = direction,
                Side = new Vector2(-direction.y, direction.x),
                Speed = speed,
                Sway = UnityEngine.Random.Range(0.12f, 0.3f),
                Phase = UnityEngine.Random.Range(0f, Mathf.PI * 2f),
                FrameTimer = 0.09f,
            });
        }
    }

    private float VampireFlockInterval()
    {
        return difficulty == DifficultyLevel.Facil ? 11f
            : difficulty == DifficultyLevel.Dificil ? 6.5f : 8.5f;
    }

    private void CheckCodeDigits()
    {
        for (int i = 0; i < codeMarkers.Length; i++)
        {
            int bit = 1 << i;
            if ((digitMask & bit) != 0) continue;
            Vector2 at = board.CodePointAt(i);
            if (((Vector2)ball.position - at).sqrMagnitude > CodeDigitRadius * CodeDigitRadius) continue;

            digitMask |= bit;
            if (codeMarkers[i] != null) codeMarkers[i].enabled = false;
            if (exitMarker != null) exitMarker.color = digitMask == 7 ? OpenExitColor : ClosedExitColor;
            feedback = "Cifra " + (i + 1) + ": " + codeDigits[i] + " · recuérdala";
            feedbackUntil = Time.unscaledTime + 2.8f;
            ArrowFx.Burst(at, 12, new Color(1f, 0.75f, 0.28f), 0.1f, 0.45f, 0.82f);
            if (codeText != null) codeText.text = "CIFRAS  " + CountBits(digitMask) + "/3";
            RefreshPageLabels();
        }
    }

    private void CheckExit()
    {
        if (((Vector2)ball.position - board.Goal).sqrMagnitude > 0.78f * 0.78f) return;
        if (digitMask == 7)
        {
            Win();
            return;
        }

        if (Time.unscaledTime < feedbackUntil) return;
        int missing = 3 - CountBits(digitMask);
        feedback = "Faltan " + missing + (missing == 1 ? " cifra" : " cifras");
        feedbackUntil = Time.unscaledTime + 1.3f;
    }

    private void HandleFall()
    {
        if (finished || fallRoutineRunning) return;
        fallRoutineRunning = true;
        board.Lava.ResetEruption();
        falls++;

        // ====================== LA LAVA SE LLEVA LA MEMORIA ======================
        //
        // Antes las cifras encontradas se conservaban entre caidas, y eso
        // vaciaba el minijuego: con el puente rehecho en cada caida, bastaba
        // tirarse al vacio tres veces para juntar las tres cifras de a una,
        // sin presion y sin tener que recordar nada. El desafio era caminar,
        // no memorizar.
        //
        // Borrandolas, las tres hay que juntarlas en una sola pasada — y
        // memorizarlas MIENTRAS el puente se deshace, que es el juego que este
        // minijuego dice ser. Un intento, tres cifras.
        //
        // NO SE PIERDE EL INTENTO NI EL PROGRESO DEL PISO: caer sigue siendo
        // caer, el puente se rehace y el jugador vuelve a empezar el recorrido.
        // Lo unico que se va es lo que llevaba memorizado, que es exactamente
        // lo que el encargo pide arriesgar.
        int lost = CountBits(digitMask);
        digitMask = 0;

        feedback = lost > 0
            ? "Caída " + falls + " · perdiste las " + lost + " cifras: vuelve por ellas"
            : "Caída " + falls + " · el puente se rehace";

        RefreshCodeDigits();

        if (codeText != null) codeText.text = "CIFRAS  0/3";
        if (exitMarker != null) exitMarker.color = ClosedExitColor;

        // ====================== CAER GASTA UN INTENTO ======================
        //
        // Hacia falta y no estaba: al quitar el reloj, `TimeOut` —que era el
        // unico que llamaba a `RegisterFailure`— quedo sin disparador, asi que
        // el contador de intentos no se habria movido nunca. Y los intentos
        // son justamente lo que ahora mide la partida.
        //
        // Una caida ES un intento fallido en este minijuego: te llevaste las
        // cifras al fondo y hay que volver por las tres.
        //
        // Cada diez, `RegisterFailure` devuelve true y se ofrece bajar la
        // dificultad, igual que en el otro minijuego. Esa oferta es el unico
        // momento en que caer corta la partida; el resto de las veces el
        // puente se rehace y se sigue jugando, que es lo que el encargo pide.
        if (MiniGameAttempts.RegisterFailure(floor, Index))
        {
            OfferHelp();
            return;
        }

        RefreshTimer();
        feedbackUntil = Time.unscaledTime + 2f;
        RefreshPageLabels();
        StartCoroutine(RespawnAfterFall());
    }

    private IEnumerator RespawnAfterFall()
    {
        float remaining = FallReturnDelay;
        while (remaining > 0f && !finished)
        {
            remaining -= BalanceMiniGame.ChallengeDeltaTime;
            yield return null;
        }

        if (!finished && ballBrain != null && board != null)
        {
            // La caída no cobra otro intento ni borra las cifras. El laberinto
            // se recompone y el Centro vuelve a la largada.
            board.ResetCrumbling();
            Vector2 at = board.BallStart;
            ballBrain.Respawn(at);
            lastBallPosition = at;
            RefreshProgress();
        }
        fallRoutineRunning = false;
    }

    /// <summary>Corta la partida para ofrecer bajar la dificultad.
    ///
    /// ERA `TimeOut`, Y AHORA NO HAY TIEMPO QUE SE AGOTE. Quedo como el unico
    /// final de partida que tiene el Puente de Ceniza: cada diez caidas se
    /// para, se cuenta lo que paso y se ofrece una salida. El resto de las
    /// caidas no terminan nada.
    ///
    /// Se conserva el cuerpo entero —la explosion del Centro, la espera, el
    /// menu— porque lo que cambio es CUANDO se llega aca, no que pasa cuando
    /// se llega.</summary>
    private void OfferHelp()
    {
        if (finished) return;
        finished = true;
        ending = true;
        if (pauseButton != null) pauseButton.SetActive(false);
        if (ballBrain != null)
        {
            ballBrain.SetExplodeCause(AbilityBookBall.FallCause.TimeOut);
            ballBrain.Explode(AbilityBookBall.TimeOutColor);
        }
        StartCoroutine(OfferHelpRoutine());
    }

    private IEnumerator OfferHelpRoutine()
    {
        float remaining = 0.42f;
        while (remaining > 0f)
        {
            remaining -= BalanceMiniGame.ChallengeDeltaTime;
            yield return null;
        }

        RectTransform page = hostPage;
        ending = false;
        if (live == this) live = null;
        ReleaseWorld();
        if (page != null) ShowGameOver(page, ballSprite, floor, difficulty, seed);
        Destroy(gameObject);
    }

    private void Win()
    {
        if (finished) return;
        finished = true;
        if (pauseButton != null) pauseButton.SetActive(false);

        progress = 1f;
        AbilityBookProgress.MarkDone(floor, Index);
        MiniGameCodes.For(floor, Index);
        MiniGameAttempts.Clear(floor, Index);
        GrantReward();
        AbilityBookProgress.ClearSession();
        SaveSlots.AutoSave();

        AbilityBookWindow window = AbilityBookWindow.Current;
        if (window != null)
        {
            if (window.ResultLabel != null) window.ResultLabel.text = "Resultado:  ¡clave memorizada!";
            if (window.AttemptsLabel != null) window.AttemptsLabel.text = "Cifras encontradas:  3/3";
            if (window.AbilityStateLabel != null)
                window.AbilityStateLabel.text = AbilityBookRewards.StateText(
                    AbilityBookProgress.AbilityFor(floor, Index));
        }

        Vector2 burstAt = ball != null ? (Vector2)ball.position : board.Goal;
        ArrowFx.Burst(burstAt, 28, new Color(1f, 0.72f, 0.24f), 0.13f, 0.65f, 1.35f);
        RectTransform page = hostPage;
        if (live == this) live = null;
        ReleaseWorld();
        if (page != null)
        {
            AbilityBookPageMenu.Show(page, "¡CLAVE APRENDIDA!",
                RewardLines(), new AbilityBookPageMenu.Option[0]);
            AbilityBookWindow.CloseCurrentAfter(2.5f);
        }
        Destroy(gameObject);
    }

    private void GrantReward()
    {
        int abilityFloor = floor;
        MiniGameRewards.Entry[] plan = MiniGameRewards.For(abilityFloor, Index, difficulty);
        if (plan == null || plan.Length == 0) return;

        for (int i = 0; i < plan.Length; i++)
            for (int unit = 0; unit < plan[i].Units; unit++)
                AbilityBookRewards.Grant(plan[i].Ability, difficulty);
    }

    private string[] RewardLines()
    {
        MiniGameRewards.Entry[] plan = MiniGameRewards.For(floor, Index, difficulty);
        if (plan == null || plan.Length == 0) return new[] { "El segundo candado ya conoce su código." };

        string[] lines = new string[plan.Length + 1];
        lines[0] = "Código del segundo candado aprendido.";
        for (int i = 0; i < plan.Length; i++)
        {
            string label = AbilityPickup.GetLabel(plan[i].Ability);
            lines[i + 1] = label + (plan[i].Units > 1 ? "  x" + plan[i].Units : "");
        }
        return lines;
    }

    private static void ShowGameOver(RectTransform page, Sprite ballSprite, int floor,
        DifficultyLevel level, int seed)
    {
        bool help = MiniGameAttempts.RegisterFailure(floor, Index);
        System.Collections.Generic.List<AbilityBookPageMenu.Option> options =
            new System.Collections.Generic.List<AbilityBookPageMenu.Option>();

        if (help && level != DifficultyLevel.Facil)
        {
            DifficultyLevel easier = level == DifficultyLevel.Dificil
                ? DifficultyLevel.Normal : DifficultyLevel.Facil;
            options.Add(new AbilityBookPageMenu.Option
            {
                Label = "PROBAR EN " + DifficultyName(easier).ToUpper(),
                Color = AbilityBookPageMenu.GoColor,
                Action = () => Create(page, ballSprite, easier, seed, null),
            });
        }

        options.Add(new AbilityBookPageMenu.Option
        {
            Label = "VOLVER A INTENTAR",
            Color = AbilityBookPageMenu.GoColor,
            Action = () => Create(page, ballSprite, level, seed, null),
        });
        options.Add(new AbilityBookPageMenu.Option
        {
            Label = "CAMBIAR DIFICULTAD",
            Color = AbilityBookPageMenu.SideColor,
            Action = () => ShowDifficultyMenu(page, ballSprite, floor),
        });

        // Los textos hablan de CAIDAS y de cifras perdidas, que es lo que de
        // verdad pasa ahora. Los de antes anunciaban un reloj que ya no
        // existe — y un cartel que explica una regla que el juego no tiene es
        // peor que ninguno.
        string[] lines = help
            ? new[] { MiniGameAttempts.Phrase(), "Las tres cifras hay que juntarlas de una sola pasada." }
            : new[] { "El puente se te fue bajo los pies. Las cifras vuelven a su sitio." };

        AbilityBookPageMenu.Show(page, help
                ? MiniGameAttempts.FailuresOf(floor, Index) + " CAÍDAS"
                : "A LA CENIZA",
            lines, options.ToArray());
    }

    private void RefreshCodeDigits()
    {
        int count = CountBits(digitMask);
        if (codeText != null) codeText.text = "CIFRAS  " + count + "/3";
        for (int i = 0; i < codeMarkers.Length; i++)
            if (codeMarkers[i] != null) codeMarkers[i].enabled = (digitMask & (1 << i)) == 0;
    }

    private void RefreshExit()
    {
        if (exitMarker != null) exitMarker.color = digitMask == 7 ? OpenExitColor : ClosedExitColor;
    }

    private void RefreshTimer()
    {
        if (timerText == null) return;
        // EL HUECO DEL RELOJ LO OCUPAN LOS INTENTOS. Es el dato que ahora
        // mide la partida, y dejarlo vacio habria dejado un agujero en la
        // esquina donde el jugador ya aprendio a mirar.
        int attempts = MiniGameAttempts.FailuresOf(floor, Index) + 1;
        timerText.text = "INTENTO " + attempts;
        // EL COLOR SIGUE DICIENDO ALGO, pero ahora sobre los intentos y no
        // sobre un reloj: el primero en blanco, y a partir del tercero en
        // ambar y despues en rojo. Es el mismo lenguaje de antes —se pone
        // caliente cuando la cosa va mal— aplicado al dato que quedo.
        timerText.color = attempts >= 5
            ? new Color(1f, 0.38f, 0.34f)
            : attempts >= 3 ? new Color(1f, 0.78f, 0.35f)
            : new Color(0.9f, 0.92f, 0.96f);
    }

    private void RefreshProgress()
    {
        if (board != null && ball != null) progress = Mathf.Clamp01(board.ProgressAt(ball.position));
        if (progressFill != null) progressFill.fillAmount = progress;
    }

    private void RefreshFeedback()
    {
        if (resultText == null) return;
        if (Time.unscaledTime < feedbackUntil && !string.IsNullOrEmpty(feedback))
            resultText.text = feedback;
        else
            resultText.text = "Busca tres cifras en el laberinto y recuérdalas.";
    }

    private void RefreshPageLabels()
    {
        if (!attended) return;
        AbilityBookWindow window = AbilityBookWindow.Current;
        if (window == null) return;

        if (window.AttemptsLabel != null)
            window.AttemptsLabel.text = DifficultyName(difficulty) + "   ·   caídas: "
                + falls + "   ·   cifras: " + CountBits(digitMask) + "/3";
        if (window.ResultLabel != null && !finished)
            window.ResultLabel.text = "Resultado:  " + CountBits(digitMask) + "/3 cifras";
        if (window.AbilityStateLabel != null)
            window.AbilityStateLabel.text = AbilityBookRewards.StateText(
                AbilityBookProgress.AbilityFor(floor, Index));
    }

    private void Attach(RectTransform page)
    {
        if (page == null) return;
        ReleaseView();
        hostPage = page;

        pageHost = new GameObject("VistaDelPuente", typeof(RectTransform));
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
        dagger = AbilityBookDagger.Create(view, viewport, ballBrain, board.transform);

        // El pad de direcciones del celular: endereza la bola con un empujon
        // mas suave que un golpe de daga, igual que el teclado.
        MiniGameTouchPad.Ensure(pageHost.transform);
        BuildTimerHud(pageHost.transform);
        BuildCodeHud(pageHost.transform);
        BuildProgress(pageHost.transform);
        BuildPauseButton(pageHost.transform);
        BuildExitButton(pageHost.transform);

        pageLink = pageHost.AddComponent<PageLink>();
        pageLink.game = this;
        attended = true;
        RefreshProgress();
        RefreshTimer();
        RefreshCodeDigits();
        RefreshPageLabels();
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
        GameObject old = pageHost;
        pageHost = null;
        viewport = null;
        if (old != null) Destroy(old);
    }

    private void ReleaseWorld()
    {
        ReleaseView();
        if (view != null) Destroy(view.gameObject);
        view = null;
        if (board != null) Destroy(board.gameObject);
        board = null;
        flyingVampires.Clear();
        ball = null;
        ballBrain = null;
        ballBody = null;
    }

    private class PageLink : MonoBehaviour
    {
        public AshBridgeMiniGame game;
        private void OnDestroy()
        {
            if (game != null) game.OnPageLost(this);
        }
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
            if (ending)
            {
                ReleaseView();
                return;
            }
            Discard();
            return;
        }

        if (board == null || ball == null)
        {
            Discard();
            return;
        }

        bool wasFalling = ballBrain != null && ballBrain.Falling;
        Vector2 at = wasFalling ? board.BallStart : (Vector2)ball.position;
        // If the book closes during a fall animation, save the Centro at the
        // start after rebuilding the bridge rather than inside a lava gap.
        if (wasFalling) board.ResetCrumbling();
        progress = board.ProgressAt(at);
        SavedState state = new SavedState
        {
            DigitMask = digitMask,
            CrumblingCells = board.CaptureCellAges(),
        };

        AbilityBookProgress.SaveSession(new AbilityBookProgress.Session
        {
            Floor = floor,
            Game = Index,
            Seed = seed,
            BallX = at.x,
            BallY = at.y,
            // The three found digits live in the versioned payload.
            HasKey = false,
            Elapsed = elapsed,
            Falls = falls,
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
        Discard();
        AbilityBookWindow.CloseCurrent();
    }

    private void Discard()
    {
        AbilityBookProgress.ClearSession();
        if (live == this) live = null;
        ReleaseWorld();
        Destroy(gameObject);
    }

    private IEnumerator ResumeRoutine()
    {
        if (ballBrain == null) yield break;
        resumeFrozen = true;
        ballBrain.SetFrozen(true);
        float remaining = ResumeFreeze;
        while (remaining > 0f)
        {
            remaining -= BalanceMiniGame.ChallengeDeltaTime;
            if (resultText != null)
                resultText.text = "El laberinto vuelve en " + Mathf.CeilToInt(Mathf.Max(0f, remaining)) + "…";
            yield return null;
        }
        resumeFrozen = false;
        if (ballBrain != null && !finished) ballBrain.SetFrozen(false);
        RefreshFeedback();
    }

    private void BuildTimerHud(Transform parent)
    {
        GameObject obj = new GameObject("Reloj", typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(4f, -4f);
        rect.sizeDelta = new Vector2(54f, 20f);
        Image bg = obj.GetComponent<Image>();
        bg.color = new Color(0.07f, 0.09f, 0.14f, 0.84f);
        bg.raycastTarget = false;

        GameObject label = new GameObject("Texto", typeof(RectTransform));
        label.transform.SetParent(obj.transform, false);
        Stretch(label.GetComponent<RectTransform>());
        timerText = label.AddComponent<Text>();
        timerText.font = UiFont.Pixel;
        timerText.fontSize = 13;
        timerText.fontStyle = FontStyle.Bold;
        timerText.alignment = TextAnchor.MiddleCenter;
        timerText.raycastTarget = false;
    }

    private void BuildCodeHud(Transform parent)
    {
        GameObject obj = new GameObject("ContadorDeCifras", typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -4f);
        rect.sizeDelta = new Vector2(76f, 20f);
        Image bg = obj.GetComponent<Image>();
        bg.color = new Color(0.07f, 0.09f, 0.14f, 0.84f);
        bg.raycastTarget = false;

        GameObject label = new GameObject("Texto", typeof(RectTransform));
        label.transform.SetParent(obj.transform, false);
        Stretch(label.GetComponent<RectTransform>());
        codeText = label.AddComponent<Text>();
        codeText.font = UiFont.Pixel;
        codeText.fontSize = 11;
        codeText.fontStyle = FontStyle.Bold;
        codeText.alignment = TextAnchor.MiddleCenter;
        codeText.color = new Color(1f, 0.76f, 0.32f);
        codeText.raycastTarget = false;
    }

    private void BuildProgress(Transform parent)
    {
        GameObject track = new GameObject("Progreso", typeof(RectTransform), typeof(Image));
        track.transform.SetParent(parent, false);
        RectTransform rect = track.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.2f, 0f);
        rect.anchorMax = new Vector2(0.8f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 7f);
        rect.sizeDelta = new Vector2(0f, 9f);
        Image bg = track.GetComponent<Image>();
        bg.color = new Color(0.05f, 0.07f, 0.11f, 0.9f);
        bg.raycastTarget = false;

        GameObject fill = new GameObject("Relleno", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(track.transform, false);
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(1f, 1f);
        fillRect.offsetMax = new Vector2(-1f, -1f);
        progressFill = fill.GetComponent<Image>();
        progressFill.type = Image.Type.Filled;
        progressFill.fillMethod = Image.FillMethod.Horizontal;
        progressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        progressFill.color = new Color(0.94f, 0.68f, 0.24f, 1f);
        progressFill.fillAmount = progress;
        progressFill.raycastTarget = false;

        GameObject feedbackObj = new GameObject("Aviso", typeof(RectTransform));
        feedbackObj.transform.SetParent(parent, false);
        RectTransform feedbackRect = feedbackObj.GetComponent<RectTransform>();
        feedbackRect.anchorMin = new Vector2(0.5f, 0f);
        feedbackRect.anchorMax = new Vector2(0.5f, 0f);
        feedbackRect.pivot = new Vector2(0.5f, 0f);
        feedbackRect.anchoredPosition = new Vector2(0f, 20f);
        feedbackRect.sizeDelta = new Vector2(210f, 20f);
        resultText = feedbackObj.AddComponent<Text>();
        resultText.font = UiFont.Pixel;
        resultText.fontSize = 10;
        resultText.fontStyle = FontStyle.Bold;
        resultText.alignment = TextAnchor.MiddleCenter;
        resultText.color = new Color(1f, 0.83f, 0.53f);
        resultText.raycastTarget = false;
    }

    private void BuildPauseButton(Transform parent)
    {
        GameObject obj = BuildButton(parent, "Pausa", "PAUSAR",
            new Vector2(1f, 1f), new Vector2(-4f, -4f), 54f, 20f,
            new Color(0.07f, 0.09f, 0.14f, 0.86f), PauseFromButton);
        pauseButton = obj;
    }

    private void BuildExitButton(Transform parent)
    {
        BuildButton(parent, "Salir", "SALIR", new Vector2(1f, 1f),
            new Vector2(-62f, -4f), 56f, 20f,
            new Color(0.35f, 0.14f, 0.12f, 0.9f), ExitToFight);
    }

    private static GameObject BuildButton(Transform parent, string name, string text,
        Vector2 anchor, Vector2 position, float width, float height, Color color,
        Action action)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(width, height);
        Image bg = obj.GetComponent<Image>();
        bg.color = color;
        Button button = obj.GetComponent<Button>();
        button.targetGraphic = bg;
        button.onClick.AddListener(() => action());

        GameObject label = new GameObject("Texto", typeof(RectTransform));
        label.transform.SetParent(obj.transform, false);
        Stretch(label.GetComponent<RectTransform>());
        Text uiText = label.AddComponent<Text>();
        uiText.font = UiFont.Pixel;
        uiText.fontSize = 10;
        uiText.fontStyle = FontStyle.Bold;
        uiText.alignment = TextAnchor.MiddleCenter;
        uiText.color = new Color(0.92f, 0.93f, 0.96f);
        uiText.raycastTarget = false;
        uiText.text = text;
        return obj;
    }

    private void OnDestroy()
    {
        if (live == this) live = null;
        if (dagger != null) Destroy(dagger.gameObject);
        if (view != null) Destroy(view.gameObject);
        if (board != null) Destroy(board.gameObject);
    }

    private static int CountBits(int mask)
    {
        int count = 0;
        for (int i = 0; i < 3; i++) if ((mask & (1 << i)) != 0) count++;
        return count;
    }


    private static float WarningSeconds(DifficultyLevel level)
    {
        switch (level)
        {
            case DifficultyLevel.Facil: return 1.65f;
            case DifficultyLevel.Dificil: return 0.92f;
            default: return 1.28f;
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


    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
