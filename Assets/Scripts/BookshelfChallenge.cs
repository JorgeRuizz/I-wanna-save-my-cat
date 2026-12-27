using UnityEngine;

/// <summary>
/// Lo que convierte a un librero en la puerta de su minijuego: el rango, la
/// tecla, el cartel flotante y el bloqueo por orden.
///
/// ====================== POR QUÉ ES UN COMPONENTE APARTE ======================
///
/// `Bookshelf` hereda de `BreakableLootObjectBase` y todavía arrastra todo lo
/// de un objeto rompible — vida, botín, sprite roto — aunque hoy sea
/// indestructible. Meterle además la interacción lo dejaría siendo dos cosas
/// a la vez.
///
/// Acá viven el rango y la tecla, que es el mismo patrón de interacción que ya
/// usan los Cofres y la puerta de salida: estar cerca, un cartel que lo dice,
/// y E.
///
/// ====================== EL ORDEN ES OBLIGATORIO ======================
///
/// El librero 2 no abre hasta que el 1 esté ganado, y el 3 hasta que el 2. La
/// pregunta ya la sabía contestar `AbilityBookProgress.IsDone(piso, juego)`,
/// así que el bloqueo es una condición y no un sistema.
///
/// Y CUANDO ESTÁ BLOQUEADO LO DICE, en vez de no hacer nada. Un jugador que
/// encuentra primero el librero 3 y aprieta E sin que pase nada no aprende
/// que hay un orden: aprende que ese librero está roto.
///
/// ====================== QUÉ DA CADA UNO ======================
///
/// El librero `n` entrega la clave del candado `n`, del mismo color (ver
/// `MiniGameCodes`). Eso se muestra ANTES de jugar: saber qué se está
/// jugando es lo que convierte el desafío en una decisión.
/// </summary>
[DisallowMultipleComponent]
public class BookshelfChallenge : MonoBehaviour
{
    /// <summary>Cuántos libreros tiene un piso. Tres, uno por candado — es la
    /// misma cuenta que `LockColors.Count` y no una coincidencia: cada librero
    /// da la clave de un candado.</summary>
    public const int PerFloor = 3;

    [SerializeField] private float interactRange = 1.5f;
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    /// <summary>Cuál de los tres es. Se lo pone el generador al repartirlos.</summary>
    public int GameIndex { get; private set; }

    public void SetGameIndex(int index)
    {
        GameIndex = Mathf.Max(0, index);
    }

    private Transform player;
    private TextMesh prompt;

    private static int Floor => EnergyCenterBallLibrary.CurrentFloor;

    /// <summary>True si este librero ya se puede jugar. El primero siempre; los
    /// otros, cuando el anterior esté ganado.</summary>
    public bool IsAvailable => GameIndex <= 0
        || AbilityBookProgress.IsDone(Floor, GameIndex - 1);

    public bool IsDone => AbilityBookProgress.IsDone(Floor, GameIndex);

    public static BookshelfChallenge Ensure(GameObject host, int index)
    {
        if (host == null) return null;

        BookshelfChallenge challenge = host.GetComponent<BookshelfChallenge>();
        if (challenge == null) challenge = host.AddComponent<BookshelfChallenge>();

        challenge.SetGameIndex(index);

        return challenge;
    }

    private void Update()
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj == null) return;

            player = playerObj.transform;
        }

        bool near = Vector2.Distance(transform.position, player.position) <= interactRange;

        UpdatePrompt(near);

        if (!near) return;

        // Solo con el juego corriendo, igual que el resto de las
        // interacciones: si no, se abriría el libro desde adentro de la tienda
        // o de un diálogo del gato.
        if (!ScreenBannerFactory.IsLivePlay) return;
        if (!PlayerInputLock.Allows) return;

        if (Input.GetKeyDown(interactKey) && !BookshelfArchive.BlocksOtherInteractKeyActions)
        {
            BookshelfArchive.ConsumeInteractKey();
            Open();
        }
    }

    private void UpdatePrompt(bool near)
    {
        if (!near)
        {
            if (prompt != null) prompt.gameObject.SetActive(false);
            return;
        }

        if (prompt == null) prompt = BuildPrompt();
        if (prompt == null) return;

        prompt.gameObject.SetActive(true);

        if (IsDone)
        {
            prompt.text = "Superado";
            prompt.color = new Color(0.55f, 0.9f, 0.6f);
            return;
        }

        if (!IsAvailable)
        {
            prompt.text = "Sellado";
            // Dorado para que se distinga de las paredes grises incluso cuando
            // el librero queda pegado a ellas.
            prompt.color = new Color(1f, 0.84f, 0.3f);
            return;
        }

        prompt.text = "Leer (E)";
        prompt.color = MiniGameCodes.ColorOf(GameIndex);
    }

    private TextMesh BuildPrompt()
    {
        GameObject obj = new GameObject("CartelDelLibrero");
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = new Vector3(0f, 1.6f, 0f);

        // ====================== DEL MISMO TAMANIO QUE TODOS LOS DEMAS ======================
        //
        // Este cartel venia con `fontSize 48` y `characterSize 0.1`, que da
        // 4.8 de tamanio efectivo. El resto de los carteles flotantes del
        // juego —la palanca de la reja, la puerta de paga, el espejo, el canon
        // de meteoritos— usan todos la misma receta: `fontSize 24` con la
        // escala del objeto en 0.08, o sea 1.92.
        //
        // O sea que el del librero se veia DOS VECES Y MEDIA mas grande que
        // cualquier otro. No era un cartel grande: era el unico que no hablaba
        // el idioma de los demas, y por eso tapaba media sala.
        //
        // Se adopta la receta compartida tal cual, sin inventar un tamanio
        // intermedio: estos carteles son un solo lenguaje y lo que se aprende
        // a leer en uno tiene que valer en todos.
        obj.transform.localScale = Vector3.one * 0.08f;

        TextMesh text = obj.AddComponent<TextMesh>();
        text.font = UiFont.Pixel;
        text.fontSize = 24;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;

        MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.material = text.font.material;
            renderer.sortingOrder = 12;
        }

        return text;
    }

    private void Open()
    {
        if (!IsAvailable)
        {
            // BLOQUEADO SE EXPLICA, NO SE IGNORA. Y se explica EN EL LIBRO:
            // abrirlo para leer que está sellado sigue siendo abrirlo, así que
            // el jugador entiende que el librero funciona y que lo que falta es
            // otra cosa.
            AbilityBookWindow.Open(SealedInfo());
            return;
        }

        AbilityBookWindow.Open(InfoForGame(GameIndex));
    }

    /// <summary>La ficha de un librero todavía sellado: el libro se abre, pero
    /// la página dice por qué no se puede jugar.</summary>
    private AbilityBookGameInfo SealedInfo()
    {
        int missing = GameIndex;   // el anterior, que es el que falta

        return new AbilityBookGameInfo
        {
            Title = "Sellado",

            Instructions = "Este libro no se deja abrir todavía. Los tres están "
                + "encadenados: cada uno se abre cuando el anterior ya cedió.",

            Goal = "Supera primero el desafío " + missing + " de este piso.",

            Controls = "",
            Difficulty = "—",

            Notes = "Cuando lo superes, este se abre solo. No hay que volver a "
                + "buscar nada.",

            Attempts = 0,

            // Sin área de juego: la ventana dibuja la página vacía, que es
            // exactamente lo que hay que mostrar.
            BuildPlayArea = null,
        };
    }

    /// <summary>La ficha del desafío `index` de este piso.
    ///
    /// LOS TRES COMPARTEN LA MAYOR PARTE y se diferencian en lo que de verdad
    /// cambia: qué clave entregan y de qué color. Los minijuegos de índice 1 y
    /// 2 (segundo y tercero para el jugador) tienen fichas y carátulas de
    /// muestra, pero siguen con `BuildPlayArea` en null: se pueden consultar,
    /// no jugar.</summary>
    public static AbilityBookGameInfo InfoForGame(int index)
    {
        return InfoForGame(index, false);
    }

    /// <summary>La ficha del minijuego, con su `BuildPlayArea` ya puesto.
    ///
    /// ====================== ESTA ES LA UNICA TABLA ======================
    ///
    /// `KnowledgeBookPickup` —el libro suelto en el piso— tenía su PROPIA
    /// escalera de `if (index == 2) ... else if (index == 1) ... else ...`
    /// que pisaba el `BuildPlayArea` que esta función ya había puesto bien.
    /// Dos tablas de despacho para lo mismo, y pasó lo que siempre pasa:
    /// cuando se agregó el cuarto minijuego, una se enteró y la otra no.
    /// El `else` de allá se tragaba el índice 3 y abría `BalanceMiniGame`,
    /// que es el minijuego 1 — ese era el bug de "La cura que cae carga el
    /// minijuego 1".
    ///
    /// Lo único que de verdad cambiaba entre las dos era este flag, así que
    /// ahora es un parámetro y la escalera de allá desapareció. Agregar un
    /// quinto minijuego es tocar un solo lugar.
    ///
    /// `resumeImmediately` arranca la sesión guardada sin pasar por el menú
    /// de dificultad: es lo que quiere el libro del piso, que ya se abrió
    /// una vez.</summary>
    public static AbilityBookGameInfo InfoForGame(int index, bool resumeImmediately)
    {
        return InfoFor(index, true, resumeImmediately);
    }

    /// <summary>Consulta de disponibilidad sin construir la ficha. La puerta
    /// usa esto para no sortear ni fijar la recompensa del libro antes de que
    /// el jugador abra su información y elija una dificultad.</summary>
    public static bool IsGamePlayable(int index)
    {
        AbilityBookGameInfo info = InfoFor(index, false, false);
        return info != null && !info.IsProvisional && info.BuildPlayArea != null;
    }

    /// <summary>`resumeImmediately` viaja hasta acá porque es lo único que
    /// distinguía al libro del piso del estante, y es justo donde se arman
    /// los `BuildPlayArea`.</summary>
    private static AbilityBookGameInfo InfoFor(int index, bool includeRewardPreview,
        bool resumeImmediately)
    {
        EnergyCenterBallLibrary.Ball ball = EnergyCenterBallLibrary.ForCurrentFloor();
        Sprite ballSprite = ball != null ? ball.Sprite : null;

        int floor = Floor;
        string colorName = MiniGameCodes.ColorNameOf(index);

        AbilityBookGameInfo info = new AbilityBookGameInfo
        {
            GameIndex = index,
            Title = TitleFor(index),

            Cover = AbilityBookCoverFactory.ForGame(index, floor, ballSprite),

            Goal = "Ganar desbloquea la clave de siete cifras del candado "
                + colorName + ".",

            Notes = "La clave y la llave son cosas distintas: la llave la suelta "
                + "el guardián de una grieta. Hacen falta las dos, y del mismo "
                + "color.",

            Difficulty = "La eliges tú al empezar",

            Attempts = 0,

            Ball = ballSprite,
        };

        if (index == 0)
        {
            if (includeRewardPreview)
            {
                info.TaughtAbilities = MiniGameRewards.For(floor, index, GameDifficulty.Current);
                info.TaughtAbility = AbilityBookProgress.AbilityFor(floor, index);
            }

            info.Instructions = "El Centro rueda con mucha inercia. Usa la daga para "
                + "impulsarlo por el recorrido y corrige con cuidado: cada golpe puede "
                + "mandarlo más lejos de lo esperado.";

            info.Controls = InputMode.IsTouch
                ? "Toca cerca del Centro para golpearlo con la daga. Para mandarlo a la derecha, toca a su izquierda. Usa PAUSA para detener el desafío."
                : "Apunta con el ratón y golpea con CLIC DERECHO. Para "
                + "empujarlo hacia una dirección, pégale desde el lado contrario. WASD "
                + "no mueve al mago durante el desafío. El botón PAUSA congela el juego.";

            info.Goal = "Recoge la llave del recorrido y lleva el Centro hasta el "
                + "candado antes de que se acabe el tiempo. Evita los huecos, la lava "
                + "y los meteoritos.";

            info.Difficulty = "Elige Fácil, Normal o Difícil antes de empezar. Cambian "
                + "el recorrido, los peligros y el tiempo disponible.";

            info.Notes = "La clave que aprendes al ganar corresponde al candado "
                + colorName + ". La llave física la suelta el guardián de la Grieta "
                + "del mismo color. Caer no consume un intento.";

            info.BuildPlayArea = page =>
                BalanceMiniGame.Show(page, ballSprite, 0, resumeImmediately);
        }
        else if (index == 1)
        {
            if (includeRewardPreview)
                info.TaughtAbilities = MiniGameRewards.For(floor, index, GameDifficulty.Current);

            info.IsProvisional = false;
            info.Instructions = "Las losas de bronce son firmes. El resto se agrieta al pisarlo. "
                + "Cruza antes de que la roca se hunda en la lava.";

            // SIN DAGA: este desafío es de conducción, no de tiro. Ver
            // `AshBridgeMiniGame`, donde se arma la vista.
            info.Controls = InputMode.IsTouch
                ? "Usa la palanca para corregir el rumbo. Pausar o cerrar el libro guarda la partida."
                : "Corrige el rumbo con WASD. Pausar o cerrar el libro guarda la partida.";

            info.Goal = "Encuentra las tres cifras en una sola travesía. Memoriza su orden por las gemas y llega a la terminal.";

            info.Difficulty = "Elige Fácil, Normal o Difícil antes de empezar. La dificultad "
                + "cambia el tamaño de las habitaciones y "
                + "la rapidez con que se hunden las losas.";

            info.Notes = "Esquiva los círculos rojos antes del impacto. Si caes, el puente "
                + "se rehace y vuelves al inicio sin las cifras. La llave y el código son requisitos separados.";
            info.TaughtAbility = AbilityBookProgress.AbilityFor(floor, index);
            info.BuildPlayArea = page =>
                AshBridgeMiniGame.Show(page, ballSprite, resumeImmediately);
        }
        else if (index == 3)
        {
            // ====================== EL CUARTO, QUE ESTA DE PASO ======================
            //
            // No pertenece a este piso: no entra en el estante, no abre
            // ningun candado y no cuenta para los objetivos (ver
            // `MedkitRushMiniGame`, indice 3 fuera de `GamesPerFloor`). Lo
            // unico que hace es poder jugarse y desbloquear habilidades
            // hasta que exista el piso 2 y se mude alla.
            if (includeRewardPreview)
                info.TaughtAbilities = MiniGameRewards.For(floor, index, GameDifficulty.Current);

            info.IsProvisional = false;

            // SU META NO ES UN CANDADO, a diferencia de los otros tres: el
            // texto de arriba habla de la clave del candado de color, y eso
            // seria mentira acá.
            info.Goal = "Aguanta el tiempo que te pida sin que el veneno te "
                + "deje sin vida. Ganar desbloquea una habilidad.";

            info.Notes = "Este desafío no pertenece a este piso: está de paso. "
                + "No abre ningún candado ni cuenta para los objetivos del "
                + "nivel — se juega por la habilidad que enseña.";

            info.Instructions = "El Centro sigue a tu ratón. Arrástralo debajo "
                + "de los botiquines que caen para curarte: cuando pasas cerca, "
                + "el imán hace el resto. Un veneno verde te quita vida cada "
                + "pocos segundos, así que quedarse quieto es perder.";

            info.Controls = "Mueve el RATÓN y el Centro te sigue, con inercia: "
                + "no se teletransporta, hay que anticipar dónde va a caer cada "
                + "botiquín. El cursor cambia a una mano mientras juegas.";

            info.Difficulty = "Elige Fácil, Normal o Difícil antes de empezar. "
                + "Cambian cuánto hay que aguantar, qué tan rápido caen las "
                + "cosas y cuántas de ellas son serpientes.";

            info.TaughtAbility = AbilityBookProgress.AbilityFor(floor, index);
            info.BuildPlayArea = page =>
                MedkitRushMiniGame.Show(page, ballSprite, resumeImmediately);
        }
        else
        {
            if (includeRewardPreview)
                info.TaughtAbilities = MiniGameRewards.For(floor, index, GameDifficulty.Current);

            info.IsProvisional = false;
            info.Instructions = "Encuentra cinco piezas en el tablero 6×6: dos números, "
                + "el signo de la operación, el signo = y un resultado. Las cinco piezas "
                + "quedan visibles; el Centro empieza en una loseta vacía.";

            info.Controls = InputMode.IsTouch
                ? "Avanza una loseta con las flechas. Vuelve sobre tu último paso para borrarlo."
                : "Avanza una loseta con WASD o las flechas. Vuelve sobre tu último paso para borrarlo.";

            info.Goal = "Resuelve tres operaciones seguidas —una resta, una multiplicación y "
                + "una división— en el tiempo del intento para abrir el tercer candado. "
                + "Si una falla, vuelves a la primera.";

            info.Difficulty = "La dificultad cambia el tiempo disponible y el tamaño de los "
                + "números de las tres operaciones.";

            info.Notes = "Las flechas doradas indican tu recorrido. No cruces tu propio trazo. "
                + "Pausar o cerrar el libro conserva las piezas y el camino.";
            info.TaughtAbility = AbilityBookProgress.AbilityFor(floor, index);
            info.BuildPlayArea = page =>
            {
                // ====================== SIEMPRE EL CIRCUITO ======================
                //
                // Aca habia una bifurcacion: con una sesion vieja de la Torre
                // guardada en el piso, se abria la Torre. Se saco, y la
                // decision entera vive ahora en `CircuitCodeMiniGame.Show`,
                // que descarta esa sesion y abre el Circuito — ver alla el
                // porque (la Torre se dibujaba mal en este contexto y dejaba
                // al jugador sin forma de jugar el candado).
                //
                // Tener la bifurcacion en DOS lugares ya habia causado un
                // defecto antes: este abria la Torre aunque la sesion fuera
                // del Circuito. Un solo lugar que decida.
                CircuitCodeMiniGame.Show(page, ballSprite);
            };
        }

        return info;
    }

    internal static string TitleFor(int index)
    {
        switch (index)
        {
            case 0: return "El peso del mundo";
            case 1: return "El puente de ceniza";
            case 3: return "La cura que cae";
            default: return "El circuito de la clave";
        }
    }
}
