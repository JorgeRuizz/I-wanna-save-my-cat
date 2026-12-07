using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Tercer minijuego del libro: LA TORRE DE LOS NÚMEROS. El Centro
/// rebota de plataforma en plataforma hacia arriba; en cada piso espera una
/// operación matemática y tres plataformas con respuestas — solo la correcta
/// es de verdad. Comparte ventana, cámara, bola y premios con los otros dos
/// minijuegos sin reutilizar sus mapas.
///
/// ====================== VISTA DE COSTADO, FÍSICA PROPIA ======================
///
/// Los otros dos minijuegos se ven desde arriba y su bola rueda
/// (`AbilityBookBall`); éste se ve DE COSTADO y su bola BOTA, con gravedad
/// hacia abajo. Por eso no reusa esa física: la bola de aquí es un integrador
/// manual de unas pocas líneas (gravedad, impulso del bote, corrección
/// horizontal), que es exactamente lo que un juego de rebotes controlables
/// necesita — un Rigidbody con material rebotador pierde altura con los
/// errores de contacto y el bote dejaría de llegar al piso siguiente.
///
/// ====================== LAS REGLAS, TAL CUAL EL ENCARGO ======================
///
/// - Plataformas en grupos IRREGULARES de tres por piso: tres carriles con
///   jitter en x e y, para que ningún piso quede alineado con otro.
/// - Al conquistar un piso aparece la operación del siguiente; sus tres
///   plataformas muestran tres respuestas y hay que CAER en la correcta.
/// - Las incorrectas parecen sólidas pero no lo son: al pisarlas se
///   deshacen y el intento se pierde.
/// - Rebotes por dificultad (3/2/1) EN LA PLATAFORMA ACTUAL: botar de más en
///   el mismo lugar la rompe. En Difícil hay un solo bote — eliges la
///   respuesta ya, o el piso te elige a ti.
/// - Sin saltos imposibles: los carriles están lo bastante juntos para que
///   cualquier plataforma del piso de arriba se alcance desde cualquiera del
///   de abajo (el margen está verificado en `Tools/sim_torre.py`).
/// </summary>
public class AscentMiniGame : MonoBehaviour
{
    private const int Index = 2;

    private const float BallRadius = 0.31f;

    // ---- la geometría de la torre (verificada en sim_torre.py) ----
    private const float BoardWidth = 10f;

    /// <summary>Lo que separa un piso del siguiente. Subio de 3.0 a 4.2: con
    /// pisos mas altos el vuelo entre uno y otro dura mas, y ESE tiempo es el
    /// que el jugador usa para resolver la cuenta. Era el reclamo —"no da
    /// tiempo para pensar"— y la altura es la mitad de la respuesta; la otra
    /// mitad es la gravedad lunar de abajo.</summary>
    private const float FloorHeight = 4.2f;
    private const float RowJitterY = 0.4f;

    // ====================== LOS NUMEROS DEL SALTO POSIBLE ======================
    //
    // Este cuarteto salio de MEDIR, no de tantear: la primera version tenia
    // los carriles en 2.3/5.0/7.7 con un bote de apex 4.3, y el simulador
    // (`sim_torre.py`, que integra el vuelo real) mostro que el peor cruce
    // pedia 6.6 unidades de avance y el vuelo solo daba 4.2 — torres
    // imposibles. Carriles mas juntos, bote mas alto (mas tiempo de aire) y
    // volante mas fuerte dejan el peor cruce en ~4.8 contra ~5.9 de alcance.
    // Si se toca cualquiera de estos numeros, correr el simulador.
    private const float SlotJitterX = 0.5f;
    private const float PlatformHalfWidth = 0.8f;
    private static readonly float[] SlotCenters = { 3.1f, 5.0f, 6.9f };

    // ====================== LA GRAVEDAD DE LA LUNA ======================
    //
    // Pedido textual: "que la gravedad sea como estar en la luna con un
    // rebote y caída más lenta". La gravedad baja de 16 a 5 — casi un tercio,
    // que es justo la proporción lunar real (1.62 contra 9.81 es un sexto; un
    // tercio se lee como luna sin volverse flotante de más).
    //
    // POR QUE ESTO DA TIEMPO A PENSAR, que es de lo que se trata: con menos
    // gravedad el mismo salto tarda MUCHO más en subir y bajar. El vuelo entre
    // piso y piso pasa de ~1.1s a ~2.7s, y ese vuelo es exactamente el rato
    // que el jugador tiene para leer la cuenta y elegir carril.
    //
    // EL APEX SUBE CON LA ALTURA DE PISO, no por gusto: tiene que seguir
    // pasando por encima del peor piso (4.2 + 2x0.4 de jitter = 5.0). Ver
    // `Tools/sim_torre.py`, que lo mide.
    //
    // Y EL VOLANTE BAJA: con tanto tiempo en el aire, la aceleracion lateral
    // de antes alcanzaba para cruzar la torre entera dos veces. Mas lento, el
    // control sigue siendo preciso sin volverse un planeador.
    private const float Gravity = 5f;

    /// <summary>La altura que alcanza un salto recto hacia arriba. Era el
    /// apex del bote automático y sigue siendo el mismo número: el salto por
    /// clic tiene que llegar exactamente a donde llegaba el bote, o la torre
    /// deja de ser cruzable (ver `Tools/sim_torre.py`).</summary>
    private const float BounceApex = 6.2f;

    // ====================== EL VUELCO ======================
    //
    // Al pisar, la plataforma deja de ser piso y empieza a girar sobre su
    // centro. Cuánto gira sale de una cuenta de torque simplificada:
    //
    //     brazo   = dónde pisaste − el centro de la plataforma
    //     torque  = brazo (normalizado contra el ancho)
    //     inercia = la de la figura (ver `AscentPlatformShapes`)
    //     giro    = torque / inercia
    //
    // Pisar el centro la deja casi quieta; pisar una punta la voltea. Una
    // figura ancha y estable aguanta más que un triángulo. Eso convierte
    // "pisé mal" en información y no en mala suerte.

    /// <summary>Grados por segundo con el peor apoyo posible, antes de
    /// repartir por inercia y dificultad.
    ///
    /// ====================== MEDIDO, Y LA PRIMERA TANDA ERA INJUGABLE ======================
    ///
    /// Con 190 de palanca, 26 de piso y un límite de 62 grados, el peor caso
    /// —pisar el borde justo de un triángulo en Difícil— daba **0.11
    /// segundos** antes de que la piedra se diera vuelta. Eso está por debajo
    /// del tiempo de reacción visual de una persona: el jugador aterrizaba y
    /// ya estaba cayendo, sin ninguna ventana para hacer nada. No es
    /// dificultad, es una trampa sin salida.
    ///
    /// Con estos números el abanico va de **0.41 s** (lo peor que te puede
    /// pasar: borde + triángulo + Difícil) a **11 s** (lo mejor: centro +
    /// hexágono + Fácil). El piso de 0.41 deja reaccionar; el techo de 11 es
    /// generoso sin ser infinito. Ver `Tools/sim_torre_v2.py`.</summary>
    private const float SpinPerLever = 76f;

    /// <summary>Lo mínimo que gira aunque la pises perfecto en el centro.
    /// NO PUEDE SER CERO: con cero, un apoyo perfecto te deja parado para
    /// siempre y el minijuego pierde su reloj.</summary>
    private const float SpinFloor = 16f;

    /// <summary>Pasados estos grados la plataforma se suelta y cae.</summary>
    private const float TiltLimit = 75f;

    /// <summary>Cuánto se mece una plataforma sobre su sitio, en unidades, y
    /// a qué ritmo.
    ///
    /// CHICO CONTRA LA ALTURA DEL PISO (4.2): el vaivén tiene que verse vivo
    /// sin cambiar si un salto llega o no. Si moviera la plataforma lo
    /// suficiente como para fallar un salto bien calculado, sería azar
    /// disfrazado de física.</summary>
    private const float BobAmplitudeMax = 0.17f;
    private const float BobSpeed = 1.5f;

    /// <summary>La velocidad del salto por clic. Sale de `BounceApex` para
    /// que un salto recto llegue exactamente a donde llegaba el bote.</summary>
    private static float JumpSpeed => Mathf.Sqrt(2f * Gravity * BounceApex);

    /// <summary>Lo mínimo que sube un salto, por torcido que apuntes.
    ///
    /// SIN ESTO LA TORRE SE VUELVE IMPOSIBLE. Apuntando casi horizontal, la
    /// componente vertical se iría a nada y el salto no alcanzaría el piso de
    /// arriba — y el jugador no tendría forma de saber por qué. Con el piso,
    /// apuntar decide HACIA DÓNDE vas, nunca si llegás.
    ///
    /// EL NÚMERO ESTÁ MEDIDO, y la primera estimación estaba mal. Con 0.82 el
    /// salto más tumbado llega a 4.17 de alto contra los 4.91 que hay que
    /// superar (piso 4.2 + jitter 0.4 + la pelota): la torre quedaba
    /// ingañable apuntando de lado, sin ninguna pista de por qué.
    ///
    ///     minUp   apex   ¿llega?   alcance horizontal
    ///     0.82    4.17     no          —
    ///     0.90    5.02     sí        5.59
    ///     0.92    5.25     sí        5.61   ← este
    ///     0.95    5.60     sí        4.97
    ///
    /// 0.92 es el que deja margen por arriba (5.25 contra 4.91) y todavía
    /// cruza el peor hueco de la torre (5.61 contra 4.80, medido en
    /// `Tools/sim_torre.py`). Con 0.95 el alcance ya empieza a caerse.</summary>
    private const float MinJumpUp = 0.92f;
    private const float SteerAcceleration = 10f;
    private const float SteerMaxSpeed = 3.4f;

    private const float ResumeFreeze = 2.5f;

    /// <summary>Lejos del mapa real y de los otros dos minijuegos (el Puente
    /// vive en Origin + 100).</summary>
    private static readonly Vector2 BoardOrigin = AbilityBookMiniMap.Origin
        + new Vector2(0f, 200f);

    private static AscentMiniGame live;
    private static int exitRequestedFloor = -1;

    [Serializable]
    private class SavedState
    {
        public int Version = 1;
        public int Row;
        public int Slot;
        public int AttemptSeed;
    }

    private class Platform
    {
        public Transform Transform;
        public SpriteRenderer Renderer;
        public TextMesh Label;
        public int Row;
        public int Slot;
        public int Value;
        public bool Correct;
        public bool Broken;

        // ====================== FLOTA Y SE VUELCA ======================
        //
        // `Anchor` es dónde nació. El vaivén se escribe SOBRE ese punto, nunca
        // sumándose a la posición anterior: acumulado, la plataforma se iría
        // alejando sola y al rato la torre sería injugable. Es la misma
        // lección anotada en `ShadowJamEffect`.
        public Vector3 Anchor;
        public float BobPhase;
        public float BobAmplitude;

        public AscentPlatformShapes.Shape Shape;
        public float HalfWidth;

        /// <summary>A qué velocidad se está volcando, en grados por segundo.
        /// Cero mientras nadie la pise.</summary>
        public float Spin;

        /// <summary>Cuánto lleva volcada. Pasado el límite se suelta.</summary>
        public float Tilt;
    }

    private class Question
    {
        public string Text;
        public int CorrectSlot;
        public int[] Values = new int[3];
    }

    public static AscentMiniGame Live => live;
    public int Floor => floor;

    private readonly List<Platform> platforms = new List<Platform>();
    private readonly List<Question> questions = new List<Question>();

    private GameObject board;
    private AbilityBookMiniCamera view;
    private Transform ball;
    private SpriteRenderer ballRenderer;
    private Sprite ballSprite;

    private RectTransform hostPage;
    private RectTransform viewport;
    private Camera canvasCamera;
    private GameObject pageHost;
    private PageLink pageLink;
    private GameObject pauseButton;
    private Text attemptsText;
    private Text questionText;
    private Text resultText;
    private Image progressFill;

    private DifficultyLevel difficulty;
    private int floor;
    private int seed;
    private int attemptSeed;

    private int rowCount;
    private int bounceAllowance;

    private int currentRow;
    private Platform lastLanded;

    private Vector2 ballVelocity;

    // ====================== AHORA SE SALTA CON CLIC ======================
    //
    // Se fue el bote automático. Al aterrizar, el Centro se queda quieto
    // sobre la plataforma y espera a que vos decidas — con un clic, hacia
    // donde apuntes.
    //
    // ESO CAMBIA EL MINIJUEGO DE RAÍZ, y para bien: antes el reloj te
    // empujaba y la cuenta había que resolverla en el aire, a la carrera.
    // Ahora el tiempo lo manejás vos... salvo que la plataforma se te está
    // volcando debajo. El apuro dejó de ser del juego y pasó a ser de la
    // piedra que pisaste, que es una presión que podés administrar.
    private Platform standingOn;
    private float elapsed;
    private int falls;
    private float progress;
    private float feedbackUntil;
    private float hudRefresh;
    private string feedback = "";

    private bool finished;
    private bool attended;
    private bool resumeFrozen;
    private bool ending;
    private bool loseRoutineRunning;

    // ================================================== entrada estática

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
        if (AshBridgeMiniGame.Live != null) AshBridgeMiniGame.Live.Pause();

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
                "Sube la torre a botes y cae en la respuesta correcta.",
                "Las respuestas equivocadas parecen piso... hasta que las pisas.",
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
            Action = () => Create(page, ballSprite, level,
                UnityEngine.Random.Range(1, int.MaxValue), null),
        };
    }

    private static void ShowPauseMenu(RectTransform page, Sprite ballSprite, int floor,
        AbilityBookProgress.Session saved)
    {
        SavedState state = ReadState(saved.Payload);
        int row = state != null ? state.Row : 0;

        AbilityBookPageMenu.Show(page, "DESAFÍO EN PAUSA",
            new[]
            {
                "Intento:  " + (MiniGameAttempts.FailuresOf(floor, Index) + 1),
                "Piso alcanzado:  " + row + "/" + RowsFor(saved.Difficulty)
                    + "   ·   caídas:  " + saved.Falls,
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

    private static AscentMiniGame Create(RectTransform page, Sprite ballSprite,
        DifficultyLevel level, int seed, AbilityBookProgress.Session saved)
    {
        if (page == null) return null;

        GameObject obj = new GameObject("DesafioLaTorreDeLosNumeros");
        AscentMiniGame game = obj.AddComponent<AscentMiniGame>();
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

    // ================================================== la dificultad

    /// <summary>Cuántos pisos tiene la torre: la "distancia objetivo" que el
    /// encargo pide que dependa de la dificultad.</summary>
    private static int RowsFor(DifficultyLevel level)
    {
        switch (level)
        {
            case DifficultyLevel.Facil: return 6;
            case DifficultyLevel.Dificil: return 10;
            default: return 8;
        }
    }

    /// <summary>Rebotes disponibles en la plataforma actual: 3/2/1, tal cual
    /// el encargo. El bote que se pasa del cupo la rompe.</summary>
    private static int BouncesFor(DifficultyLevel level)
    {
        switch (level)
        {
            case DifficultyLevel.Facil: return 3;
            case DifficultyLevel.Dificil: return 1;
            default: return 2;
        }
    }

    private static string DifficultyName(DifficultyLevel level)
    {
        return GameDifficulty.GetLabel(level);
    }

    // ================================================== construcción

    private void Build(RectTransform page, AbilityBookProgress.Session saved)
    {
        rowCount = RowsFor(difficulty);
        // El cupo de rebotes murio con el bote automatico. Lo que la
        // dificultad cambia ahora es que tan rapido se vuelca la plataforma
        // bajo tus pies (ver `TiltScale`), que es la misma perilla con otra
        // cara: cuanto tiempo te deja la torre para pensar parado encima.
        bounceAllowance = BouncesFor(difficulty);

        SavedState state = saved != null ? ReadState(saved.Payload) : null;
        attemptSeed = state != null && state.AttemptSeed != 0
            ? state.AttemptSeed
            : seed;

        board = new GameObject("LaTorre");
        board.transform.position = new Vector3(BoardOrigin.x, BoardOrigin.y, 0f);

        BuildPlatforms();
        BuildQuestions();
        BuildBall();

        float height = rowCount * FloorHeight + 7f;
        view = AbilityBookMiniCamera.Create(ball,
            new Rect(BoardOrigin.x, BoardOrigin.y, BoardWidth, height));

        currentRow = 0;

        if (saved != null) RestoreFrom(saved, state);
        else PlaceBallOnStart();

        live = this;
        RefreshProgress();
        Attach(page);
        AbilityBookProgress.ClearSession();

        if (saved != null) StartCoroutine(ResumeRoutine());
    }

    /// <summary>El piso 0 es una repisa ancha de largada; de ahí para arriba,
    /// tres plataformas por piso en carriles con jitter. El sorteo sale del
    /// SEED de la partida, no del intento: la torre es la misma en cada
    /// reintento — lo que cambia con el intento son las cuentas.</summary>
    private void BuildPlatforms()
    {
        platforms.Clear();

        System.Random rng = new System.Random(seed);

        // La repisa de largada.
        Platform start = BuildPlatform(0, 1, BoardWidth * 0.5f, 0.8f, 2.2f);
        platforms.Add(start);

        for (int row = 1; row <= rowCount; row++)
        {
            float baseY = 0.8f + row * FloorHeight;

            for (int slot = 0; slot < 3; slot++)
            {
                float x = SlotCenters[slot]
                    + ((float)rng.NextDouble() * 2f - 1f) * SlotJitterX;
                float y = baseY + ((float)rng.NextDouble() * 2f - 1f) * RowJitterY;

                platforms.Add(BuildPlatform(row, slot, x, y, PlatformHalfWidth));
            }
        }
    }

    private Platform BuildPlatform(int row, int slot, float x, float y, float halfWidth)
    {
        GameObject obj = new GameObject("Plataforma_P" + row + "_C" + slot);
        obj.transform.SetParent(board.transform, false);
        obj.transform.localPosition = new Vector3(x, y, 0f);

        // La figura sale del piso y el carril, no del azar puro: así dos
        // intentos del mismo piso traen la misma forma en el mismo lugar y
        // el jugador puede aprenderla.
        AscentPlatformShapes.Shape shape = row == 0
            ? AscentPlatformShapes.Shape.Rectangle
            : (AscentPlatformShapes.Shape)(Mathf.Abs(row * 3 + slot) % AscentPlatformShapes.Count);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = AscentPlatformShapes.Get(shape);
        renderer.sortingOrder = 3;
        renderer.size = new Vector2(halfWidth * 2f, 0.32f);

        GameObject labelObj = new GameObject("Numero");
        labelObj.transform.SetParent(obj.transform, false);
        labelObj.transform.localPosition = new Vector3(0f, 0.55f, -0.1f);
        labelObj.transform.localScale = Vector3.one * 0.14f;

        TextMesh label = labelObj.AddComponent<TextMesh>();
        label.text = "";
        label.fontSize = 32;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = new Color(0.38f, 0.78f, 0.82f);

        MeshRenderer labelRenderer = labelObj.GetComponent<MeshRenderer>();
        if (labelRenderer != null) labelRenderer.sortingOrder = 6;

        return new Platform
        {
            Transform = obj.transform,
            Renderer = renderer,
            Label = label,
            Row = row,
            Slot = slot,
            Shape = shape,
            HalfWidth = halfWidth,
            Anchor = obj.transform.localPosition,

            // Fase propia por plataforma: todas meciéndose al unísono se
            // leerían como un fondo animado, no como piedras flotando.
            BobPhase = (row * 7 + slot * 3) * 0.9f,
            BobAmplitude = row == 0 ? 0f : BobAmplitudeMax * (0.55f + (slot % 3) * 0.22f),
        };
    }

    /// <summary>Las cuentas de cada piso. Salen del seed del INTENTO: caer y
    /// volver a empezar trae cuentas nuevas, así la torre no se gana de
    /// memoria — que es la trampa que tendría repetir las mismas tres
    /// respuestas en el mismo lugar.</summary>
    private void BuildQuestions()
    {
        questions.Clear();

        System.Random rng = new System.Random(attemptSeed);

        for (int row = 1; row <= rowCount; row++)
        {
            questions.Add(RollQuestion(rng, row));
        }

        ApplyQuestionValues();
    }

    /// <summary>Una operación rápida de un dígito. Suma y resta siempre; la
    /// multiplicación entra en los pisos altos (y desde el primer piso en
    /// Difícil): la torre aprieta a medida que se sube.</summary>
    /// <summary>La cuenta de un piso. Sube de nivel piso a piso.
    ///
    /// ====================== UNA ESCALERA, NO UN SORTEO PLANO ======================
    ///
    /// Antes salía cualquiera de tres operaciones en cualquier piso, así que
    /// el piso 1 podía tocarte `8 × 9` y el piso 10 un `3 + 4`. La torre no
    /// se sentía subir: se sentía barajar.
    ///
    /// Ahora cada tramo abre un escalón nuevo y conserva los anteriores —así
    /// un piso alto todavía puede tirar una suma, pero una suma de dos
    /// cifras, no la del principio.
    ///
    ///     1–2   suma y resta de una cifra          7 + 5
    ///     3–4   dos cifras, y multiplicar chico    23 + 18 · 6 × 7
    ///     5–6   multiplicar por una cifra, dividir exacto   14 × 3 · 72 ÷ 8
    ///     7–8   dos operaciones encadenadas        6 × 4 − 9
    ///     9+    paréntesis y cuadrados chicos      (5 + 3) × 2 · 9²
    ///
    /// ====================== EL TECHO ES LA CABEZA ======================
    ///
    /// Nada de raíces, decimales ni negativos, y las divisiones son siempre
    /// exactas. El límite no es "que sea difícil": es que se pueda resolver
    /// de memoria, en el aire, sin papel. Una cuenta que obliga a sacar la
    /// calculadora no sube la dificultad del minijuego — lo interrumpe.</summary>
    private Question RollQuestion(System.Random rng, int row)
    {
        int tier = TierFor(row);
        int kind = rng.Next(0, KindsInTier(tier));

        string text;
        int correct;

        switch (kind)
        {
            case 0:
                correct = RollAdd(rng, tier, out text);
                break;
            case 1:
                correct = RollSubtract(rng, tier, out text);
                break;
            case 2:
                correct = RollMultiply(rng, tier, out text);
                break;
            case 3:
                correct = RollDivide(rng, out text);
                break;
            case 4:
                correct = RollChain(rng, out text);
                break;
            default:
                correct = RollParenthesis(rng, out text);
                break;
        }

        Question question = new Question
        {
            Text = text,
            CorrectSlot = rng.Next(0, 3),
        };

        // Dos respuestas falsas, cercanas y distintas. Cercanas a propósito:
        // una falsa obvia no obliga a hacer la cuenta, y entonces la cuenta
        // sobra.
        int spread = Mathf.Max(2, Mathf.Abs(correct) / 8);

        int wrongA = correct + rng.Next(1, spread + 3);
        int wrongB = correct - rng.Next(1, spread + 3);
        if (wrongB < 0 || wrongB == wrongA) wrongB = correct + rng.Next(spread + 3, spread + 7);

        for (int slot = 0; slot < 3; slot++)
        {
            question.Values[slot] = slot == question.CorrectSlot ? correct
                : slot == (question.CorrectSlot + 1) % 3 ? wrongA
                : wrongB;
        }

        return question;
    }

    /// <summary>Qué escalón le toca a ese piso. En Difícil se adelanta uno:
    /// la dificultad no cambia la escalera, te hace empezar más arriba.</summary>
    private int TierFor(int row)
    {
        int tier = Mathf.Clamp((row - 1) / 2, 0, 4);

        if (difficulty == DifficultyLevel.Dificil) tier = Mathf.Min(4, tier + 1);
        else if (difficulty == DifficultyLevel.Facil) tier = Mathf.Max(0, tier - 1);

        return tier;
    }

    /// <summary>Cuántas clases de cuenta hay disponibles en ese escalón. Los
    /// escalones ACUMULAN: el 4 todavía puede tirar una suma, pero será una
    /// suma de dos cifras.</summary>
    private static int KindsInTier(int tier)
    {
        switch (tier)
        {
            case 0: return 2;       // + −
            case 1: return 3;       // + − ×
            case 2: return 4;       // + − × ÷
            case 3: return 5;       // + encadenadas
            default: return 6;      // + paréntesis y cuadrados
        }
    }

    private static int RollAdd(System.Random rng, int tier, out string text)
    {
        int top = tier == 0 ? 10 : (tier < 3 ? 40 : 80);

        int a = rng.Next(tier == 0 ? 1 : 10, top);
        int b = rng.Next(tier == 0 ? 1 : 10, top);

        text = a + " + " + b;
        return a + b;
    }

    private static int RollSubtract(System.Random rng, int tier, out string text)
    {
        int top = tier == 0 ? 10 : (tier < 3 ? 50 : 99);

        int a = rng.Next(tier == 0 ? 2 : 20, top);
        int b = rng.Next(1, a);

        text = a + " − " + b;
        return a - b;
    }

    private static int RollMultiply(System.Random rng, int tier, out string text)
    {
        // Hasta el escalón 1 son las tablas; de ahí en más, dos cifras por
        // una — que todavía se hace de cabeza partiéndola (14×3 = 30+12).
        int a = tier <= 1 ? rng.Next(2, 10) : rng.Next(11, 25);
        int b = rng.Next(2, 10);

        text = a + " × " + b;
        return a * b;
    }

    /// <summary>Divisiones SIEMPRE exactas: se arma al revés, multiplicando.
    /// Un resto decimal no se resuelve de cabeza y rompe la regla de la
    /// escalera.</summary>
    private static int RollDivide(System.Random rng, out string text)
    {
        int result = rng.Next(2, 13);
        int divisor = rng.Next(2, 10);

        text = (result * divisor) + " ÷ " + divisor;
        return result;
    }

    private static int RollChain(System.Random rng, out string text)
    {
        int a = rng.Next(3, 10);
        int b = rng.Next(2, 9);
        int c = rng.Next(1, a * b);

        text = a + " × " + b + " − " + c;
        return a * b - c;
    }

    private static int RollParenthesis(System.Random rng, out string text)
    {
        // Mitad paréntesis, mitad cuadrado: dos caras del mismo escalón.
        if (rng.Next(0, 2) == 0)
        {
            int a = rng.Next(2, 10);
            int b = rng.Next(2, 10);
            int c = rng.Next(2, 7);

            text = "(" + a + " + " + b + ") × " + c;
            return (a + b) * c;
        }

        int n = rng.Next(4, 14);

        text = n + "²";
        return n * n;
    }

    /// <summary>Escribe los valores en las plataformas y marca cuál es la
    /// de verdad. TODAS se dibujan idénticas: la trampa del encargo es que
    /// las falsas parezcan sólidas.</summary>
    private void ApplyQuestionValues()
    {
        foreach (Platform platform in platforms)
        {
            if (platform.Row == 0) continue;

            Question question = questions[platform.Row - 1];
            platform.Value = question.Values[platform.Slot];
            platform.Correct = platform.Slot == question.CorrectSlot;
        }

        RefreshLabels();
    }

    /// <summary>Los números solo se ven en el piso que toca elegir AHORA.
    /// Mostrar los de más arriba sería ruido y, peor, permitiría resolver
    /// pisos por adelantado con tiempo de sobra.</summary>
    private void RefreshLabels()
    {
        foreach (Platform platform in platforms)
        {
            if (platform.Label == null) continue;

            bool visible = platform.Row == currentRow + 1 && !platform.Broken;
            platform.Label.text = visible
                ? platform.Value.ToString()
                : "";
        }
    }

    private void BuildBall()
    {
        GameObject obj = new GameObject("CentroDeLaTorre");
        obj.transform.SetParent(board.transform, false);

        ballRenderer = obj.AddComponent<SpriteRenderer>();
        ballRenderer.sprite = ballSprite;
        ballRenderer.sortingOrder = 5;

        obj.transform.localScale = Vector3.one * (BallRadius * 2f);
        ball = obj.transform;
    }

    private void PlaceBallOnStart()
    {
        Platform start = platforms[0];
        ball.position = start.Transform.position + Vector3.up * (0.16f + BallRadius);
        ballVelocity = Vector2.zero;
        lastLanded = start;
    }

    private void RestoreFrom(AbilityBookProgress.Session saved, SavedState state)
    {
        elapsed = Mathf.Max(0f, saved.Elapsed);
        falls = Mathf.Max(0, saved.Falls);
        progress = Mathf.Clamp01(saved.Progress);

        currentRow = state != null ? Mathf.Clamp(state.Row, 0, rowCount) : 0;

        Platform perch = platforms[0];
        if (currentRow > 0 && state != null)
        {
            foreach (Platform platform in platforms)
            {
                if (platform.Row == currentRow && platform.Slot == state.Slot)
                {
                    perch = platform;
                    break;
                }
            }
        }

        ball.position = perch.Transform.position + Vector3.up * (0.16f + BallRadius);
        ballVelocity = Vector2.zero;
        lastLanded = perch;

        RefreshLabels();
    }

    private static SavedState ReadState(string payload)
    {
        if (string.IsNullOrEmpty(payload)) return null;
        try { return JsonUtility.FromJson<SavedState>(payload); }
        catch (Exception) { return null; }
    }

    // ================================================== el cuadro a cuadro

    private void Update()
    {
        if (this != live) return;

        float dt = BalanceMiniGame.ChallengeDeltaTime;

        if (finished || resumeFrozen || loseRoutineRunning)
        {
            RefreshHud();
            return;
        }

        elapsed += dt;

        if (dt > 0f)
        {
            StepPlatforms(dt);
            StepBall(dt);
        }

        hudRefresh -= Time.unscaledDeltaTime;
        if (hudRefresh <= 0f)
        {
            hudRefresh = 0.1f;
            RefreshHud();
            RefreshPageLabels();
        }
    }

    /// <summary>El vaivén de todas las plataformas y el vuelco de la que
    /// esté pisada.
    ///
    /// EL VAIVÉN SE ESCRIBE SOBRE EL ANCLA, nunca sumándose a la posición
    /// anterior. Acumulado, cada plataforma se iría alejando sola y en medio
    /// minuto la torre sería injugable — y el jugador no tendría forma de
    /// entender por qué sus saltos dejaron de llegar.</summary>
    private void StepPlatforms(float dt)
    {
        float time = elapsed;

        foreach (Platform platform in platforms)
        {
            if (platform.Broken || platform.Transform == null) continue;

            Vector3 at = platform.Anchor;
            at.y += Mathf.Sin(time * BobSpeed + platform.BobPhase) * platform.BobAmplitude;

            if (platform.Spin != 0f)
            {
                platform.Tilt += platform.Spin * dt;
                platform.Transform.localRotation = Quaternion.Euler(0f, 0f, platform.Tilt);

                // Pasado el límite se suelta: deja de ser piso y se va.
                if (Mathf.Abs(platform.Tilt) >= TiltLimit)
                {
                    DropPlatform(platform);
                    continue;
                }
            }

            platform.Transform.localPosition = at;
        }
    }

    /// <summary>La plataforma se volcó del todo: se cae, y si el Centro
    /// estaba encima se cae con ella.</summary>
    private void DropPlatform(Platform platform)
    {
        bool carrying = standingOn == platform;

        BreakPlatform(platform);

        if (!carrying) return;

        standingOn = null;
        ballVelocity = new Vector2(platform.Spin * 0.004f, 0f);

        feedback = "Se volcó";
        feedbackUntil = Time.unscaledTime + 1.2f;
    }

    /// <summary>Cuánto empieza a girar una plataforma recién pisada.
    ///
    /// Tres cosas deciden: DÓNDE la pisaste (el brazo de palanca, lo que más
    /// pesa), QUÉ TAN ANCHA es (una plataforma larga reparte mejor) y QUÉ
    /// FIGURA es (ver `AscentPlatformShapes.InertiaOf`).</summary>
    private float SpinFor(Platform platform, float contactX)
    {
        float lever = contactX - platform.Transform.position.x;
        float normalized = Mathf.Clamp(lever / Mathf.Max(0.01f, platform.HalfWidth), -1f, 1f);

        float inertia = AscentPlatformShapes.InertiaOf(platform.Shape)
            * Mathf.Max(0.35f, platform.HalfWidth / PlatformHalfWidth);

        float magnitude = (SpinFloor + Mathf.Abs(normalized) * SpinPerLever)
            / inertia * TiltScale();

        // El sentido: si pisaste a la derecha del centro, cae hacia la
        // derecha. Pisando justo el centro se decide por el carril, para que
        // no quede temblando sin decidirse.
        float sign = Mathf.Abs(normalized) > 0.02f
            ? Mathf.Sign(normalized)
            : (platform.Slot % 2 == 0 ? 1f : -1f);

        return -sign * magnitude;
    }

    /// <summary>Cuánto más rápido se vuelcan según la dificultad.
    ///
    /// REEMPLAZA AL CUPO DE REBOTES (3/2/1), que no tenía sentido sin bote
    /// automático. Es la misma perilla con otra cara: cuánto tiempo te deja
    /// la torre para pensar parado encima.</summary>
    private float TiltScale()
    {
        switch (difficulty)
        {
            case DifficultyLevel.Facil: return 0.62f;
            case DifficultyLevel.Dificil: return 1.5f;
            default: return 1f;
        }
    }

    /// <summary>El integrador del bote: gravedad, corrección con A/D, paredes
    /// a los costados y el barrido contra las plataformas al descender. El
    /// paso de bajada se compara contra la cara de ARRIBA de cada plataforma
    /// entre la posición vieja y la nueva: a estas velocidades el barrido no
    /// deja escapar ningún cruce.</summary>
    private void StepBall(float dt)
    {
        // ====================== PARADO, ESPERANDO ======================
        //
        // Con el Centro apoyado no hay física que integrar: se queda pegado a
        // la plataforma —que se mece y se vuelca debajo suyo— hasta que
        // clickeás.
        if (standingOn != null)
        {
            if (standingOn.Broken)
            {
                standingOn = null;
            }
            else
            {
                RidePlatform();
                if (Input.GetMouseButtonDown(0)) JumpFromPlatform();
                return;
            }
        }

        float input = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
            - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);

        ballVelocity.x = Mathf.MoveTowards(ballVelocity.x, input * SteerMaxSpeed,
            SteerAcceleration * dt);
        if (Mathf.Approximately(input, 0f))
            ballVelocity.x = Mathf.MoveTowards(ballVelocity.x, 0f, SteerAcceleration * 0.5f * dt);

        ballVelocity.y -= Gravity * dt;

        Vector2 before = ball.position;
        Vector2 after = before + ballVelocity * dt;

        // Las paredes de la torre: rebote amortiguado.
        float left = BoardOrigin.x + BallRadius;
        float right = BoardOrigin.x + BoardWidth - BallRadius;
        if (after.x < left) { after.x = left; ballVelocity.x = Mathf.Abs(ballVelocity.x) * 0.5f; }
        if (after.x > right) { after.x = right; ballVelocity.x = -Mathf.Abs(ballVelocity.x) * 0.5f; }

        if (ballVelocity.y < 0f)
        {
            Platform hit = FindLanding(before, after);
            if (hit != null)
            {
                after.y = PlatformTop(hit) + BallRadius;
                ball.position = after;
                Land(hit);
                return;
            }
        }

        ball.position = after;

        // Se fue por debajo de la torre: no tocó ninguna respuesta.
        if (after.y < BoardOrigin.y - 2f)
        {
            LoseAttempt("Te fuiste al vacío");
        }
    }

    /// <summary>El Centro se queda encima de la plataforma mientras ésta se
    /// mece y se vuelca. Al inclinarse, resbala hacia el lado bajo — que es
    /// lo que le avisa al jugador para qué lado se está yendo.</summary>
    private void RidePlatform()
    {
        Vector3 top = standingOn.Transform.position;

        float slide = Mathf.Sin(standingOn.Tilt * Mathf.Deg2Rad) * standingOn.HalfWidth;

        ball.position = new Vector3(
            top.x + slide,
            PlatformTop(standingOn) + BallRadius,
            ball.position.z);

        ballVelocity = Vector2.zero;
    }

    /// <summary>El salto por clic: hacia donde apunta el ratón, con la fuerza
    /// de siempre.</summary>
    private void JumpFromPlatform()
    {
        Vector2 from = ball.position;
        Vector2 toward = AimPoint();

        Vector2 direction = toward - from;

        // EL PISO VERTICAL. Apuntando casi horizontal la componente de
        // subida se iría a nada y el salto no alcanzaría el piso de arriba,
        // sin que el jugador pueda saber por qué. Con el piso, apuntar
        // decide HACIA DÓNDE vas, nunca si llegás.
        direction.y = Mathf.Max(direction.y, 0.01f);
        direction = direction.normalized;

        if (direction.y < MinJumpUp)
        {
            direction.y = MinJumpUp;
            direction = direction.normalized;
        }

        ballVelocity = direction * JumpSpeed;
        standingOn = null;

        ArrowFx.Burst(ball.position + Vector3.down * BallRadius, 8,
            new Color(0.72f, 0.74f, 0.80f), 0.09f, 0.32f, 0.3f);
    }

    /// <summary>Dónde apunta el ratón, en el mundo del tablero.
    ///
    /// La conversión la hace la cámara del minijuego, que es la única que
    /// sabe su encuadre (ver `AbilityBookMiniCamera.TryPointerWorld`). Con el
    /// ratón fuera de la página se salta derecho hacia arriba: es lo único
    /// que no puede dejar al jugador peor de lo que estaba.</summary>
    private Vector2 AimPoint()
    {
        if (view != null && view.TryPointerWorld(viewport, canvasCamera, out Vector2 world))
            return world;

        return (Vector2)ball.position + Vector2.up;
    }

    private float PlatformTop(Platform platform)
    {
        return platform.Transform.position.y + 0.16f;
    }

    private Platform FindLanding(Vector2 before, Vector2 after)
    {
        Platform best = null;
        float bestTop = float.MinValue;

        foreach (Platform platform in platforms)
        {
            if (platform.Broken) continue;

            float top = PlatformTop(platform);
            if (before.y - BallRadius < top || after.y - BallRadius >= top) continue;

            float half = platform.Row == 0 ? 2.2f : PlatformHalfWidth;
            if (Mathf.Abs(after.x - platform.Transform.position.x) > half + BallRadius * 0.6f)
                continue;

            if (top > bestTop)
            {
                bestTop = top;
                best = platform;
            }
        }

        return best;
    }

    private void Land(Platform platform)
    {
        // ====================== LA RESPUESTA SE EVALÚA AL PISAR ======================
        if (platform.Row == currentRow + 1)
        {
            if (!platform.Correct)
            {
                BreakPlatform(platform);
                LoseAttempt("Era " + CorrectValueOf(platform.Row) + ", no " + platform.Value);
                return;
            }

            currentRow = platform.Row;
            feedback = "¡Piso " + currentRow + "! " + (currentRow < rowCount
                ? "Siguiente cuenta arriba."
                : "");
            feedbackUntil = Time.unscaledTime + 1.4f;

            RefreshLabels();
            RefreshProgress();

            if (currentRow >= rowCount)
            {
                Win();
                return;
            }
        }
        else if (platform.Row > currentRow + 1)
        {
            // Saltarse un piso no existe: el bote no da para dos de una. Si
            // una racha rara de jitter lo permitiera, se trata como respuesta
            // sin pregunta: la plataforma no aguanta.
            BreakPlatform(platform);
            LoseAttempt("La torre no deja saltarse pisos");
            return;
        }

        // ====================== SE QUEDA, Y LA PIEDRA SE VUELCA ======================
        //
        // Ya no hay bote automático. El Centro se apoya y espera tu clic,
        // mientras la plataforma empieza a girar según dónde la pisaste.
        lastLanded = platform;
        standingOn = platform;
        ballVelocity = Vector2.zero;

        if (platform.Row > 0 && platform.Spin == 0f)
        {
            platform.Spin = SpinFor(platform, ball.position.x);
        }

        ArrowFx.Burst(ball.position + Vector3.down * BallRadius, 6,
            new Color(0.72f, 0.74f, 0.80f), 0.08f, 0.3f, 0.25f);
    }

    private int CorrectValueOf(int row)
    {
        Question question = questions[row - 1];
        return question.Values[question.CorrectSlot];
    }

    private void BreakPlatform(Platform platform)
    {
        platform.Broken = true;
        if (platform.Renderer != null) platform.Renderer.enabled = false;
        if (platform.Label != null) platform.Label.text = "";

        ArrowFx.Burst(platform.Transform.position, 14,
            new Color(0.47f, 0.49f, 0.57f), 0.11f, 0.5f, 0.6f);
    }

    // ================================================== perder y ganar

    private void LoseAttempt(string reason)
    {
        if (finished || loseRoutineRunning) return;

        falls++;
        feedback = reason;
        feedbackUntil = Time.unscaledTime + 2.2f;

        if (MiniGameAttempts.RegisterFailure(floor, Index))
        {
            OfferHelp();
            return;
        }

        loseRoutineRunning = true;
        StartCoroutine(RespawnAfterLoss());
    }

    private IEnumerator RespawnAfterLoss()
    {
        if (ballRenderer != null)
            ArrowFx.Burst(ball.position, 20, new Color(1f, 0.55f, 0.3f), 0.13f, 0.6f, 0.8f);

        float remaining = 0.8f;
        while (remaining > 0f && !finished)
        {
            remaining -= BalanceMiniGame.ChallengeDeltaTime;
            yield return null;
        }

        if (!finished)
        {
            // La torre se recompone entera y las CUENTAS cambian: el intento
            // nuevo se gana haciendo cuentas, no recordando dónde estaba la
            // buena (ver `BuildQuestions`).
            attemptSeed = attemptSeed * 31 + 17;
            if (attemptSeed == 0) attemptSeed = 1;

            foreach (Platform platform in platforms)
            {
                platform.Broken = false;
                if (platform.Renderer != null) platform.Renderer.enabled = true;
            }

            currentRow = 0;
            BuildQuestions();
            PlaceBallOnStart();
            RefreshProgress();
        }

        loseRoutineRunning = false;
    }

    private void OfferHelp()
    {
        if (finished) return;
        finished = true;
        ending = true;
        if (pauseButton != null) pauseButton.SetActive(false);

        ArrowFx.Burst(ball.position, 26, new Color(1f, 0.45f, 0.25f), 0.14f, 0.7f, 1f);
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
            if (window.ResultLabel != null) window.ResultLabel.text = "Resultado:  ¡cima alcanzada!";
            if (window.AttemptsLabel != null)
                window.AttemptsLabel.text = "Pisos:  " + rowCount + "/" + rowCount;
            if (window.AbilityStateLabel != null)
                window.AbilityStateLabel.text = AbilityBookRewards.StateText(
                    AbilityBookProgress.AbilityFor(floor, Index));
        }

        ArrowFx.Burst(ball != null ? (Vector2)ball.position : BoardOrigin, 28,
            new Color(1f, 0.72f, 0.24f), 0.13f, 0.65f, 1.35f);

        RectTransform page = hostPage;
        if (live == this) live = null;
        ReleaseWorld();
        if (page != null)
        {
            AbilityBookPageMenu.Show(page, "¡LA CIMA!",
                RewardLines(), new AbilityBookPageMenu.Option[0]);
            AbilityBookWindow.CloseCurrentAfter(2.5f);
        }
        Destroy(gameObject);
    }

    private void GrantReward()
    {
        MiniGameRewards.Entry[] plan = MiniGameRewards.For(floor, Index, difficulty);
        if (plan == null || plan.Length == 0) return;

        for (int i = 0; i < plan.Length; i++)
            for (int unit = 0; unit < plan[i].Units; unit++)
                AbilityBookRewards.Grant(plan[i].Ability, difficulty);
    }

    private string[] RewardLines()
    {
        MiniGameRewards.Entry[] plan = MiniGameRewards.For(floor, Index, difficulty);
        if (plan == null || plan.Length == 0)
            return new[] { "El tercer candado ya conoce su código." };

        string[] lines = new string[plan.Length + 1];
        lines[0] = "Código del tercer candado aprendido.";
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
        bool help = true;
        List<AbilityBookPageMenu.Option> options = new List<AbilityBookPageMenu.Option>();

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

        AbilityBookPageMenu.Show(page,
            MiniGameAttempts.FailuresOf(floor, Index) + " CAÍDAS",
            new[]
            {
                MiniGameAttempts.Phrase(),
                "Cada intento trae cuentas nuevas: la torre no se memoriza.",
            },
            options.ToArray());
    }

    // ================================================== los refrescos

    private void RefreshProgress()
    {
        progress = rowCount > 0 ? Mathf.Clamp01(currentRow / (float)rowCount) : 0f;
        if (progressFill != null) progressFill.fillAmount = progress;
    }

    private void RefreshHud()
    {
        if (attemptsText != null)
        {
            int attempts = MiniGameAttempts.FailuresOf(floor, Index) + 1;
            attemptsText.text = "INTENTO " + attempts;
            attemptsText.color = attempts >= 5
                ? new Color(1f, 0.38f, 0.34f)
                : attempts >= 3 ? new Color(1f, 0.78f, 0.35f)
                : new Color(0.9f, 0.92f, 0.96f);
        }

        if (questionText != null)
        {
            questionText.text = currentRow < rowCount
                ? questions[currentRow].Text + " = ?"
                : "";
        }

        if (resultText != null)
        {
            if (Time.unscaledTime < feedbackUntil && !string.IsNullOrEmpty(feedback))
                resultText.text = feedback;
            else
                resultText.text = "Cae en la respuesta correcta. Rebotes por piso: "
                    + bounceAllowance + ".";
        }
    }

    private void RefreshPageLabels()
    {
        if (!attended) return;
        AbilityBookWindow window = AbilityBookWindow.Current;
        if (window == null) return;

        if (window.AttemptsLabel != null)
            window.AttemptsLabel.text = DifficultyName(difficulty) + "   ·   caídas: "
                + falls + "   ·   piso: " + currentRow + "/" + rowCount;
        if (window.ResultLabel != null && !finished)
            window.ResultLabel.text = "Resultado:  piso " + currentRow + "/" + rowCount;
        if (window.AbilityStateLabel != null)
            window.AbilityStateLabel.text = AbilityBookRewards.StateText(
                AbilityBookProgress.AbilityFor(floor, Index));
    }

    // ================================================== la página

    private void Attach(RectTransform page)
    {
        if (page == null) return;
        ReleaseView();
        hostPage = page;

        pageHost = new GameObject("VistaDeLaTorre", typeof(RectTransform));
        pageHost.transform.SetParent(page, false);
        Stretch(pageHost.GetComponent<RectTransform>());

        viewport = new GameObject("Viewport", typeof(RectTransform)).GetComponent<RectTransform>();
        viewport.SetParent(pageHost.transform, false);

        // En Screen Space - Overlay la cámara del Canvas es null, y eso es lo
        // que Unity pide para ese modo: no es un descuido.
        Canvas ownerCanvas = viewport.GetComponentInParent<Canvas>();
        canvasCamera = ownerCanvas != null ? ownerCanvas.worldCamera : null;
        Stretch(viewport);
        RawImage film = viewport.gameObject.AddComponent<RawImage>();
        film.texture = view.Texture;
        film.raycastTarget = false;

        view.SetViewport(viewport);
        view.SetRendering(true);

        BuildAttemptsHud(pageHost.transform);
        BuildQuestionHud(pageHost.transform);
        BuildProgress(pageHost.transform);
        BuildPauseButton(pageHost.transform);
        BuildExitButton(pageHost.transform);

        pageLink = pageHost.AddComponent<PageLink>();
        pageLink.game = this;
        attended = true;
        RefreshProgress();
        RefreshHud();
        RefreshPageLabels();
    }

    private void BuildAttemptsHud(Transform parent)
    {
        attemptsText = BuildBadge(parent, "Intentos", new Vector2(0f, 1f),
            new Vector2(4f, -4f), 64f, 13);
    }

    private void BuildQuestionHud(Transform parent)
    {
        questionText = BuildBadge(parent, "Cuenta", new Vector2(0.5f, 1f),
            new Vector2(0f, -4f), 92f, 14);
        questionText.color = new Color(0.55f, 0.9f, 0.95f);
    }

    private Text BuildBadge(Transform parent, string name, Vector2 anchor,
        Vector2 position, float width, int fontSize)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(width, 20f);
        Image bg = obj.GetComponent<Image>();
        bg.color = new Color(0.07f, 0.09f, 0.14f, 0.84f);
        bg.raycastTarget = false;

        GameObject label = new GameObject("Texto", typeof(RectTransform));
        label.transform.SetParent(obj.transform, false);
        Stretch(label.GetComponent<RectTransform>());
        Text text = label.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        return text;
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
        progressFill.color = new Color(0.38f, 0.78f, 0.82f, 1f);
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
        pauseButton = BuildButton(parent, "Pausa", "PAUSAR",
            new Vector2(1f, 1f), new Vector2(-4f, -4f), 54f, 20f,
            new Color(0.07f, 0.09f, 0.14f, 0.86f), PauseFromButton);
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

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    // ================================================== pausa y cierre

    private class PageLink : MonoBehaviour
    {
        public AscentMiniGame game;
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
        if (view != null)
        {
            view.SetViewport(null);
            view.SetRendering(false);
        }
        Pause();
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
        platforms.Clear();
        ball = null;
        ballRenderer = null;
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

        // Se guarda el ÚLTIMO PISO CONQUISTADO, no la posición en el aire: la
        // bola en vuelo no es un estado que valga la pena congelar, y
        // retomarla a mitad de parábola sería retomar un reflejo, no una
        // partida.
        Platform perch = lastLanded != null && lastLanded.Row <= currentRow
            ? lastLanded
            : platforms[0];

        SavedState state = new SavedState
        {
            Row = currentRow,
            Slot = perch.Row == currentRow ? perch.Slot : 0,
            AttemptSeed = attemptSeed,
        };

        AbilityBookProgress.SaveSession(new AbilityBookProgress.Session
        {
            Floor = floor,
            Game = Index,
            Seed = seed,
            BallX = ball.position.x,
            BallY = ball.position.y,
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
        resumeFrozen = true;
        float remaining = ResumeFreeze;
        while (remaining > 0f)
        {
            remaining -= BalanceMiniGame.ChallengeDeltaTime;
            if (resultText != null)
                resultText.text = "La torre vuelve en "
                    + Mathf.CeilToInt(Mathf.Max(0f, remaining)) + "…";
            yield return null;
        }
        resumeFrozen = false;
    }

    private void OnDestroy()
    {
        if (live == this) live = null;
        if (view != null) Destroy(view.gameObject);
        if (board != null) Destroy(board.gameObject);
    }

    // ================================================== el dibujo

    private static Sprite platformSprite;

    /// <summary>La plataforma: una losa de la misma piedra fría del calabozo
    /// con el filo superior iluminado y una línea de runa — la familia visual
    /// del librero. En 9-slice para poder estirarla a lo ancho.</summary>
    private static Sprite PlatformSprite()
    {
        if (platformSprite != null) return platformSprite;

        const int w = 24;
        const int h = 10;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color stone = new Color(0.26f, 0.31f, 0.39f);
        Color dark = new Color(0.18f, 0.22f, 0.28f);
        Color light = new Color(0.44f, 0.52f, 0.62f);
        Color rune = new Color(0.38f, 0.78f, 0.82f);
        Color outline = new Color(0.07f, 0.05f, 0.06f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color c = stone;
                if (y <= 1) c = dark;
                if (y == h - 2) c = light;
                if (y == h - 3) c = rune;
                if (y == 0 || y == h - 1 || x == 0 || x == w - 1) c = outline;
                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();
        platformSprite = Sprite.Create(tex, new Rect(0, 0, w, h),
            new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect,
            new Vector4(3f, 3f, 3f, 3f));

        return platformSprite;
    }
}
