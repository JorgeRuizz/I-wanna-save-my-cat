using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// La ruleta de apuestas del piso: dónde el jugador se juega todo lo que dejó
/// tirado.
///
/// ====================== POR QUÉ UNA RULETA Y NO DADOS ======================
///
/// El resultado lo siguen decidiendo DOS DADOS — eso no cambió y no debía
/// cambiar: las probabilidades reales de dos dados son lo que hace que las
/// apuestas sean honestas (ver `LuckyDiceOdds`, que las cuenta en vez de
/// inventarlas).
///
/// Lo que cambió es cómo se muestran. Dos dados dibujados no dicen nada sobre
/// la probabilidad: el jugador tenía que leer "sale 1 de cada 6" en texto y
/// creérselo. Un arco que ocupa un sexto del círculo lo dice sin palabras, y de
/// paso deja ver de un vistazo que el escalón alto es una rebanada fina y el
/// bajo es más de media rueda.
///
/// EL BOTÓN QUE ABRE ESTO SIGUE SIENDO UN DADO. Es lo que el jugador ya
/// aprendió a buscar, y además es lo correcto: la ruleta muestra la
/// probabilidad, pero quien tira es el dado.
///
/// ====================== LAS DOS COLUMNAS DE ABAJO ======================
///
/// A la izquierda lo que se arriesga; a la derecha lo mismo multiplicado. La
/// de la derecha está teñida de verde y dice "aún no es tuyo", porque el
/// encargo avisa de algo real: una previsualización que se vea igual que el
/// inventario de verdad se lee como "ya lo tienes", y entonces perder no se
/// siente como perder una apuesta sino como que el juego te quitó algo.
/// </summary>
public class LuckyDicePanel : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private const float WindowWidth = 760f;
    private const float WindowHeight = 600f;

    private const float WheelSize = 196f;
    private const float SidePanelWidth = 190f;

    // ====================== ES UN LIBRO, Y ES MORADO ======================
    //
    // Era un recuadro gris azulado como cualquier panel. Pedido: que sea un
    // LIBRO ABIERTO de dos páginas con la división apenas marcada, en morado
    // y con magia saliéndole de los bordes.
    //
    // Lo del libro no es decoración: este juego va de libros, y la apuesta es
    // la única ventana grande que no lo parecía. Y las DOS PAGINAS resuelven
    // un problema real — la interfaz es alargada y no entra en una hoja, así
    // que repartirla entre las dos hace que se lea como una sola cosa en vez
    // de como un panel con las cosas amontonadas.
    //
    // LA DIVISION APENAS SE NOTA, pedido así: un lomo marcado partiría la
    // interfaz en dos interfaces. Lo que tiene que decir es "esto es un
    // libro", no "esto son dos columnas".
    //
    // El arte sale de `BookPageSpriteFactory`, el mismo del libro de
    // habilidades: dibujar un segundo libro habría sido dibujar dos veces lo
    // mismo.
    private static readonly Color Shell = new Color(0.30f, 0.14f, 0.44f, 0.98f);
    private static readonly Color Panel = new Color(0.19f, 0.11f, 0.29f, 0.95f);
    private static readonly Color Line = new Color(0.46f, 0.26f, 0.64f);
    private static readonly Color Ink = new Color(0.84f, 0.89f, 0.93f);
    private static readonly Color Soft = new Color(0.68f, 0.58f, 0.80f);
    private static readonly Color Gold = new Color(1f, 0.77f, 0.25f);
    private static readonly Color Risked = new Color(1f, 0.55f, 0.18f);
    private static readonly Color Reward = new Color(0.43f, 0.86f, 0.55f);
    private static readonly Color Danger = new Color(0.89f, 0.37f, 0.29f);

    private GameObject root;
    private RectTransform canvasRect;

    private List<LuckyDiceStake.Item> stake;
    private int stakedEnergy;
    private int stakeValue;

    /// <summary>La apuesta elegida ahora mismo. Arranca en el escalón medio:
    /// ni la más segura ni la más brava, así que el jugador tiene que mover el
    /// selector en cualquier dirección para decidir.</summary>
    private int riskLevel = 1;
    private int betIndex;
    private LuckyDiceOdds.Bet bet;

    /// <summary>EL CANDADO DE LA RESOLUCIÓN. El encargo pide que una apuesta se
    /// procese una sola vez y que no haya dos a la vez. Es un bool y no hace
    /// falta más: la mesa es modal y el botón se apaga, pero un clic en el
    /// cuadro justo entre el apretón y el apagado entraría igual.</summary>
    private bool resolving;
    private bool resolved;

    private Image wheelArc;
    private Image pointer;
    private RectTransform pointerPivot;
    private Text wheelPercent;
    private Text wheelState;
    private Text betLabel;
    private Text payoutLabel;
    private Text rewardValueLabel;
    private Text riskedValueLabel;
    private Button rollButton;

    /// <summary>El marco de la mesa, para colgarle el estallido del tiro.</summary>
    private RectTransform shell;
    private Text rollLabel;
    private RectTransform rewardGrid;

    /// <summary>La columna de lo apostado. Se guarda porque hay que
    /// redibujarla en cada clic del selector.</summary>
    private RectTransform stakeGrid;
    private RectTransform diceIcon;
    private readonly List<Button> riskButtons = new List<Button>();


    public static bool Open(List<LuckyDiceStake.Item> stake, int stakedEnergy)
    {
        if (IsOpen) return false;

        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return false;

        GameObject obj = new GameObject("RuletaDeApuestas", typeof(RectTransform));
        obj.transform.SetParent(canvas.transform, false);

        LuckyDicePanel panel = obj.AddComponent<LuckyDicePanel>();
        panel.root = obj;
        panel.canvasRect = canvas.GetComponent<RectTransform>();
        panel.stake = stake;
        panel.stakedEnergy = stakedEnergy;
        panel.Build();

        return true;
    }

    // ==================================================== armado

    private void Build()
    {
        IsOpen = true;

        GameplayTimeScale.RequestPause(this);

        stakeValue = LuckyDiceStake.SelectedValue(stake) + stakedEnergy;

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(WindowWidth, WindowHeight);

        Image shell = root.AddComponent<Image>();
        shell.sprite = BookPageSpriteFactory.Cover;
        shell.type = Image.Type.Simple;
        shell.color = Shell;

        BuildOpenBook(rect);

        // La mesa es modal: solo quedan visibles la apuesta y el desenfoque,
        // igual que al abrir un libro.
        // ====================== EN LA RULETA NO HAY NADA MAS QUE MIRAR ======================
        //
        // `Hide` apaga los hijos del Canvas que existen AHORA, y eso dejaba
        // dos agujeros: lo que nace despues (una alerta, una frase del Gato,
        // la carta de una maldicion) salia igual, y los paneles que reafirman
        // su visibilidad por cuadro —la lista de objetivos— se volvian a
        // prender solos al cuadro siguiente.
        //
        // Los dos se tapan con lo que ya existe: el supresor que usa el Game
        // Over para callar avisos y bocadillos, y una condicion mas en la
        // lista de objetivos (ver `LevelObjectivesPanel`).
        //
        // El criterio es el del pedido: apostar es una decision, y al lado de
        // ella el resto de la informacion no aporta nada.
        GameplayHudHider.Hide(root);
        AbilityUnlockBanner.SuppressForGameOver();
        OverlaySpeechBubble.SuppressForGameOver();
        if (root != null) GameplayBlur.Show(root.transform.parent);

        Title();
        RiskedPanel();
        Wheel();
        RewardPanel();
        Controls();
        Grids();

        SelectRisk(riskLevel);
    }

    /// <summary>Las dos hojas y el lomo que las une.
    ///
    /// Van DETRAS de todo lo demás (`SetAsFirstSibling`): son el papel sobre
    /// el que está escrita la interfaz, no una capa encima de ella.</summary>
    private void BuildOpenBook(RectTransform shellRect)
    {
        const float padding = 14f;
        const float spine = 10f;
        const float gap = 6f;

        float pageWidth = (WindowWidth - padding * 2f - spine - gap * 2f) * 0.5f;
        float pageHeight = WindowHeight - padding * 2f;

        for (int side = -1; side <= 1; side += 2)
        {
            GameObject pageObject = new GameObject(
                side < 0 ? "HojaIzquierda" : "HojaDerecha",
                typeof(RectTransform), typeof(Image));
            pageObject.transform.SetParent(root.transform, false);

            RectTransform pageRect = pageObject.GetComponent<RectTransform>();
            pageRect.anchorMin = pageRect.anchorMax = new Vector2(0.5f, 0.5f);
            pageRect.pivot = new Vector2(0.5f, 0.5f);
            pageRect.sizeDelta = new Vector2(pageWidth, pageHeight);
            pageRect.anchoredPosition = new Vector2(
                side * (spine * 0.5f + gap + pageWidth * 0.5f), 0f);

            Image pageImage = pageObject.GetComponent<Image>();
            pageImage.sprite = BookPageSpriteFactory.Page;
            pageImage.color = Panel;
            pageImage.raycastTarget = false;

            pageObject.transform.SetAsFirstSibling();
        }

        GameObject spineObject = new GameObject("Lomo",
            typeof(RectTransform), typeof(Image));
        spineObject.transform.SetParent(root.transform, false);

        RectTransform spineRect = spineObject.GetComponent<RectTransform>();
        spineRect.anchorMin = new Vector2(0.5f, 0f);
        spineRect.anchorMax = new Vector2(0.5f, 1f);
        spineRect.pivot = new Vector2(0.5f, 0.5f);
        spineRect.sizeDelta = new Vector2(spine, -padding * 2f);
        spineRect.anchoredPosition = Vector2.zero;

        Image spineImage = spineObject.GetComponent<Image>();
        spineImage.sprite = BookPageSpriteFactory.Spine;

        // Apenas más oscuro que las hojas, pedido así: tiene que insinuarse,
        // no partir la interfaz en dos.
        spineImage.color = new Color(Panel.r * 0.82f, Panel.g * 0.82f,
            Panel.b * 0.82f, 0.75f);
        spineImage.raycastTarget = false;

        spineObject.transform.SetAsFirstSibling();

        // La magia saliéndole del contorno.
        ArcaneAura.AttachToUi(shellRect);

        // Se guarda para el estallido del tiro. Ver `Roll`.
        shell = shellRect;
    }

    private void Title()
    {
        Text title = Label(root.transform, "APUESTA DEL PISO", 20, FontStyle.Bold,
            Gold, TextAnchor.MiddleCenter);

        Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -28f),
            new Vector2(WindowWidth, 30f));
    }

    /// <summary>Panel izquierdo: lo que se arriesga, en energía equivalente y
    /// en objetos. Los dos números porque son dos preguntas distintas: "cuánto
    /// vale" y "qué cosas son".</summary>
    private void RiskedPanel()
    {
        RectTransform panel = Box(new Vector2(0f, 1f),
            new Vector2(SidePanelWidth * 0.5f + 20f, -168f),
            new Vector2(SidePanelWidth, 200f));

        Stack(panel, 10f);

        Label(panel, "LO QUE ARRIESGAS", 11, FontStyle.Normal, Soft, TextAnchor.UpperLeft);

        riskedValueLabel = Label(panel, stakeValue.ToString(), 30, FontStyle.Bold,
            Risked, TextAnchor.UpperLeft);

        Label(panel, "de energía equivalente", 10, FontStyle.Normal, Soft,
            TextAnchor.UpperLeft);

        Label(panel, stake.Count + " objetos del piso", 12, FontStyle.Bold, Ink,
            TextAnchor.UpperLeft);

        // El desglose por tipo. Es lo que convierte "412 de energía" en algo
        // que se puede decidir: no es lo mismo arriesgar cuatro monedas que una
        // habilidad que todavía no tienes.
        foreach (string line in Breakdown())
        {
            Label(panel, line, 10, FontStyle.Normal, Soft, TextAnchor.UpperLeft);
        }
    }

    private List<string> Breakdown()
    {
        int abilities = 0;
        int arrows = 0;
        int coins = 0;

        for (int i = 0; i < stake.Count; i++)
        {
            if (stake[i].IsAbility) abilities++;
            else if (stake[i].Pickup is ArrowPickup) arrows++;
            else coins++;
        }

        List<string> lines = new List<string>();

        if (abilities > 0) lines.Add(abilities + (abilities > 1 ? " habilidades" : " habilidad"));
        if (arrows > 0) lines.Add(arrows + (arrows > 1 ? " paquetes de flechas" : " paquete de flechas"));
        if (coins > 0) lines.Add(coins + (coins > 1 ? " de energía" : " de energía"));
        if (stakedEnergy > 0) lines.Add("+ " + stakedEnergy + " de tu bolsillo");

        return lines;
    }

    /// <summary>La ruleta: un disco oscuro, un anillo de fondo, y encima el
    /// arco de la probabilidad recortado por ángulo.</summary>
    private void Wheel()
    {
        RectTransform holder = Empty("Ruleta", new Vector2(0.5f, 1f),
            new Vector2(0f, -168f), new Vector2(WheelSize, WheelSize));

        Image disc = Add<Image>(holder, "Disco");
        disc.sprite = GambleWheelSpriteFactory.Disc;
        disc.color = new Color(0.08f, 0.10f, 0.14f);
        disc.raycastTarget = false;
        Fill(disc.rectTransform);

        Image track = Add<Image>(holder, "Pista");
        track.sprite = GambleWheelSpriteFactory.Ring;
        track.color = new Color(0.21f, 0.25f, 0.32f);
        track.raycastTarget = false;
        Fill(track.rectTransform);

        // EL ARCO. `Radial360` recorta el sprite por ángulo, así que un anillo
        // recortado da exactamente un trozo de anillo. Arranca arriba y gira en
        // sentido horario, como se lee un reloj.
        wheelArc = Add<Image>(holder, "Arco");
        wheelArc.sprite = GambleWheelSpriteFactory.Ring;
        wheelArc.color = Risked;
        wheelArc.type = Image.Type.Filled;
        wheelArc.fillMethod = Image.FillMethod.Radial360;
        wheelArc.fillOrigin = (int)Image.Origin360.Top;
        wheelArc.fillClockwise = true;
        wheelArc.raycastTarget = false;
        Fill(wheelArc.rectTransform);

        // LA PLUMA. Cuelga de un pivote en el centro de la rueda y se gira
        // ese pivote: así la pluma apunta hacia afuera sin tener que calcular
        // dónde cae su punta.
        GameObject pivotObj = new GameObject("PivoteDeLaPluma", typeof(RectTransform));
        pivotObj.transform.SetParent(holder, false);

        pointerPivot = pivotObj.GetComponent<RectTransform>();
        pointerPivot.anchorMin = new Vector2(0.5f, 0.5f);
        pointerPivot.anchorMax = new Vector2(0.5f, 0.5f);
        pointerPivot.pivot = new Vector2(0.5f, 0.5f);
        pointerPivot.anchoredPosition = Vector2.zero;
        pointerPivot.sizeDelta = Vector2.zero;

        pointer = Add<Image>(pointerPivot, "Pluma");
        pointer.sprite = GambleWheelSpriteFactory.Pointer;
        pointer.color = new Color(1f, 0.97f, 0.9f);
        pointer.raycastTarget = false;
        pointer.preserveAspect = true;

        RectTransform pointerRect = pointer.rectTransform;
        pointerRect.anchorMin = new Vector2(0.5f, 0.5f);
        pointerRect.anchorMax = new Vector2(0.5f, 0.5f);

        // Pivote abajo: la base de la pluma queda en el centro de la rueda y
        // la punta mira al borde.
        pointerRect.pivot = new Vector2(0.5f, 0f);
        pointerRect.anchoredPosition = Vector2.zero;
        pointerRect.sizeDelta = new Vector2(WheelSize * 0.16f, WheelSize * 0.44f);

        wheelPercent = Label(holder, "", 28, FontStyle.Bold, Reward, TextAnchor.MiddleCenter);
        Anchor(wheelPercent.rectTransform, new Vector2(0.5f, 0.5f),
            new Vector2(0f, 10f), new Vector2(WheelSize, 34f));

        wheelState = Label(holder, "de salir", 10, FontStyle.Normal, Soft,
            TextAnchor.MiddleCenter);
        Anchor(wheelState.rectTransform, new Vector2(0.5f, 0.5f),
            new Vector2(0f, -16f), new Vector2(WheelSize, 20f));
    }

    /// <summary>Panel derecho: el multiplicador, el premio estimado y el aviso
    /// de que perder lo pierde todo.</summary>
    private void RewardPanel()
    {
        RectTransform panel = Box(new Vector2(1f, 1f),
            new Vector2(-(SidePanelWidth * 0.5f + 20f), -168f),
            new Vector2(SidePanelWidth, 200f));

        Stack(panel, 10f);

        Label(panel, "SI SALE", 11, FontStyle.Normal, Soft, TextAnchor.UpperLeft);

        payoutLabel = Label(panel, "", 30, FontStyle.Bold, Reward, TextAnchor.UpperLeft);

        Label(panel, "multiplicador", 10, FontStyle.Normal, Soft, TextAnchor.UpperLeft);

        rewardValueLabel = Label(panel, "", 16, FontStyle.Bold, Reward, TextAnchor.UpperLeft);

        Label(panel, "de energía equivalente", 10, FontStyle.Normal, Soft,
            TextAnchor.UpperLeft);

        // LA ADVERTENCIA VA ACÁ Y NO EN UN CARTEL APARTE, pegada al número
        // bonito. Es el encargo pidiendo que el jugador vea lo que puede perder
        // en el mismo sitio donde ve lo que puede ganar: separarlas deja que se
        // lea una y no la otra.
        Label(panel, "Perder = lo pierdes TODO", 11, FontStyle.Bold, Danger,
            TextAnchor.UpperLeft);
    }

    private void Controls()
    {
        RectTransform bar = Box(new Vector2(0.5f, 1f), new Vector2(0f, -294f),
            new Vector2(WindowWidth - 40f, 48f));

        betLabel = Label(bar, "", 14, FontStyle.Bold, Ink, TextAnchor.MiddleLeft);
        Anchor(betLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(16f, 0f),
            new Vector2(320f, 40f));

        // EL SELECTOR DE RIESGO, cuatro escalones. Los nombres y las apuestas
        // salen de `LuckyDiceOdds`: acá no hay ni un umbral ni un porcentaje
        // escrito, así que ajustar el balance allá se ve acá solo.
        for (int level = 0; level < LuckyDiceOdds.TierCount; level++)
        {
            int captured = level;

            Button button = TierButton(bar, LuckyDiceOdds.TierName(level),
                -16f - (LuckyDiceOdds.TierCount - 1 - level) * 86f,
                () => SelectRisk(captured));

            riskButtons.Add(button);
        }

        // Y el botón de cambiar de predicción dentro del escalón: las cuatro
        // predicciones del mismo riesgo existen para que la mesa no sea
        // siempre igual, así que el jugador tiene que poder recorrerlas.
        RectTransform cycleRow = Box(new Vector2(0.5f, 1f), new Vector2(0f, -344f),
            new Vector2(WindowWidth - 40f, 34f));

        Button cycle = TextButton(cycleRow, "cambiar predicción", 11, Soft,
            new Vector2(0f, 0f), new Vector2(WindowWidth - 60f, 26f), CycleBet);

        cycle.name = "CambiarPrediccion";

        // El botón principal.
        RectTransform rollRow = Empty("Apostar", new Vector2(0.5f, 1f),
            new Vector2(0f, -392f), new Vector2(WindowWidth - 40f, 44f));

        Image background = Add<Image>(rollRow, "Fondo");
        background.color = new Color(0.33f, 0.22f, 0.05f, 0.95f);
        Fill(background.rectTransform);

        rollButton = rollRow.gameObject.AddComponent<Button>();
        rollButton.targetGraphic = background;
        rollButton.onClick.AddListener(Roll);

        rollLabel = Label(rollRow, "APOSTAR TODO EL LOOT", 15, FontStyle.Bold, Gold,
            TextAnchor.MiddleCenter);
        Fill(rollLabel.rectTransform);

        // EL DADO. Fue el punto al que volaba el loot al perder; ya no vuela
        // nada hacia acá (ver `LootWithdrawal`), pero el dibujo se queda:
        // sigue siendo lo que el jugador asocia con esta mecánica, y al lado
        // del botón de apostar dice de qué mesa es.
        diceIcon = Empty("Dado", new Vector2(1f, 1f), new Vector2(-34f, -392f),
            new Vector2(30f, 30f));

        Image dice = Add<Image>(diceIcon, "Icono");
        // EL MISMO DADO QUE EL ICONO DE LA HABILIDAD EN EL HUD
        // (`AbilityIconRegistry`): el jugador tiene que reconocer que lo que se
        // traga su loot es lo mismo que abrio la mesa.
        dice.sprite = AbilityIconFactory.Dice(30, Gold);
        dice.raycastTarget = false;
        Fill(dice.rectTransform);
    }

    /// <summary>Las dos columnas de abajo: lo apostado y lo que se ganaría.</summary>
    private void Grids()
    {
        float half = (WindowWidth - 52f) * 0.5f;

        RectTransform left = Box(new Vector2(0f, 0f), new Vector2(20f + half * 0.5f, 92f),
            new Vector2(half, 164f));

        Text leftTitle = Label(left, "LOOT APOSTADO", 10, FontStyle.Bold, Risked,
            TextAnchor.UpperLeft);
        Anchor(leftTitle.rectTransform, new Vector2(0f, 1f), new Vector2(14f, -12f),
            new Vector2(half - 28f, 16f));

        // EL BOTÓN DE "TODO", en la misma fila que el título.
        //
        // El selector por clic deja al jugador con el problema de volver atrás:
        // tras desmarcar ocho cosas para pensarlo, remarcarlas de a una es un
        // castigo por haber dudado. Un botón que lo devuelve todo al estado
        // inicial es la red de la que el selector no puede prescindir.
        RectTransform allBox = Empty("TodoEl", new Vector2(1f, 1f),
            new Vector2(-54f, -20f), new Vector2(76f, 18f));
        allBox.SetParent(left, false);

        Image allBg = Add<Image>(allBox, "Fondo");
        allBg.color = new Color(0.22f, 0.26f, 0.34f, 0.95f);
        Fill(allBg.rectTransform);

        Button allButton = allBg.gameObject.AddComponent<Button>();
        allButton.targetGraphic = allBg;
        allButton.transition = Selectable.Transition.None;
        allButton.onClick.AddListener(SelectAll);

        Text allLabel = Label(allBox, "APOSTAR TODO", 9, FontStyle.Bold, Ink,
            TextAnchor.MiddleCenter);
        allLabel.raycastTarget = false;
        Fill(allLabel.rectTransform);

        stakeGrid = left;
        BuildGrid(left, stake, false, 1);

        RectTransform right = Box(new Vector2(1f, 0f), new Vector2(-(20f + half * 0.5f), 92f),
            new Vector2(half, 164f));

        Text rightTitle = Label(right, "SI GANAS", 10, FontStyle.Bold, Reward,
            TextAnchor.UpperLeft);
        Anchor(rightTitle.rectTransform, new Vector2(0f, 1f), new Vector2(14f, -12f),
            new Vector2(half - 28f, 16f));

        Text note = Label(right, "aún no es tuyo", 10, FontStyle.Italic, Soft,
            TextAnchor.UpperRight);
        Anchor(note.rectTransform, new Vector2(1f, 1f), new Vector2(-14f, -12f),
            new Vector2(half - 28f, 16f));

        rewardGrid = right;

        // El cierre va abajo del todo, fuera de las columnas.
        // ====================== EL BOTON DE SALIR SE TIENE QUE VER ======================
        //
        // Era un texto gris apagado abajo del todo, del mismo tono que las
        // aclaraciones, y no se encontraba: el jugador que entraba sin querer
        // no tenía forma evidente de salirse sin apostar.
        //
        // Ahora es un botón de verdad, con marco, grande y del color de
        // peligro — el mismo rojo que ya significa "esto cancela" en el resto
        // del juego. No compite con APOSTAR porque está abajo y aparte, pero
        // tampoco hay que buscarlo.
        RectTransform closeRow = Empty("Cerrar", new Vector2(0.5f, 0f),
            new Vector2(0f, 22f), new Vector2(WindowWidth - 40f, 34f));

        MiniGameButton.Build(closeRow, "CerrarBoton", "SALIR SIN APOSTAR",
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240f, 30f),
            new Color(0.46f, 0.14f, 0.18f, 0.96f), Close);
    }

    /// <summary>Dibuja las celdas de una columna, con los sprites originales y
    /// sus cantidades.</summary>
    private void BuildGrid(RectTransform parent, List<LuckyDiceStake.Item> items,
        bool isReward, int multiplier)
    {
        // Se limpian las celdas viejas, porque la columna de la derecha se
        // redibuja cada vez que cambia el multiplicador.
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            if (parent.GetChild(i).name == "Celda") Destroy(parent.GetChild(i).gameObject);
        }

        const int PerRow = 8;
        const float Cell = 34f;
        const float Gap = 4f;

        for (int i = 0; i < items.Count && i < PerRow * 3; i++)
        {
            LuckyDiceStake.Item item = items[i];

            RectTransform cell = Empty("Celda", new Vector2(0f, 1f),
                new Vector2(16f + (i % PerRow) * (Cell + Gap) + Cell * 0.5f,
                    -36f - (i / PerRow) * (Cell + Gap) - Cell * 0.5f),
                new Vector2(Cell, Cell));

            cell.SetParent(parent, false);

            Image slot = Add<Image>(cell, "Fondo");

            // LA PREVISUALIZACIÓN SE VE DISTINTA, que es lo que el encargo
            // pide: fondo verdoso y borde, para que no se confunda con el
            // inventario de verdad.
            //
            // Y LO NO APOSTADO TAMBIÉN. Un objeto deseleccionado se dibuja
            // apagado: tiene que leerse de un vistazo cuál mitad del piso está
            // en juego y cuál se queda, porque esa es toda la decisión que el
            // selector agrega.
            slot.color = isReward
                ? new Color(0.11f, 0.18f, 0.14f, 0.95f)
                : (item.Selected
                    ? new Color(0.17f, 0.20f, 0.26f, 0.95f)
                    : new Color(0.10f, 0.10f, 0.12f, 0.95f));

            Fill(slot.rectTransform);

            // SE PUEDE MARCAR Y DESMARCAR, pero solo en la columna de lo
            // apostado: la de la derecha es una previsualización del premio, y
            // un premio no se elige a clics.
            //
            // Tampoco mientras la ruleta gira (`resolving`): cambiar la
            // apuesta a mitad del giro sería cambiarla después de que el
            // resultado ya se sorteó.
            if (!isReward)
            {
                LuckyDiceStake.Item captured = item;

                Button toggle = slot.gameObject.AddComponent<Button>();
                toggle.targetGraphic = slot;
                toggle.transition = Selectable.Transition.None;
                toggle.onClick.AddListener(() => ToggleItem(captured));
            }

            if (item.Icon != null)
            {
                Image icon = Add<Image>(cell, "Icono");
                icon.sprite = item.Icon;
                icon.color = isReward
                    ? new Color(item.IconTint.r, item.IconTint.g, item.IconTint.b, 0.75f)
                    : (item.Selected
                        ? item.IconTint
                        : new Color(item.IconTint.r * 0.45f, item.IconTint.g * 0.45f,
                            item.IconTint.b * 0.45f, 0.5f));
                icon.preserveAspect = true;
                icon.raycastTarget = false;

                Anchor(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(Cell - 10f, Cell - 10f));
            }

            if (!isReward || multiplier <= 1) continue;

            // La cantidad va en una placa dentro de la celda. Su pivote queda
            // en la esquina superior derecha para que no sobresalga por abajo.
            RectTransform badge = Empty("Cantidad", new Vector2(1f, 1f),
                new Vector2(-1f, -1f), new Vector2(27f, 14f));
            badge.SetParent(cell, false);
            badge.pivot = new Vector2(1f, 1f);

            Image badgeBackground = Add<Image>(badge, "Fondo");
            badgeBackground.color = new Color(0.035f, 0.055f, 0.065f, 0.96f);
            badgeBackground.raycastTarget = false;
            Fill(badgeBackground.rectTransform);

            Text count = Label(badge, "x" + multiplier, 9, FontStyle.Bold, Reward,
                TextAnchor.MiddleCenter);
            Fill(count.rectTransform);
        }
    }

    // ==================================================== la apuesta

    private void SelectRisk(int level)
    {
        if (resolving || resolved) return;

        riskLevel = Mathf.Clamp(level, 0, LuckyDiceOdds.TierCount - 1);
        betIndex = 0;

        for (int i = 0; i < riskButtons.Count; i++)
        {
            if (riskButtons[i] == null) continue;

            Image background = riskButtons[i].targetGraphic as Image;
            if (background == null) continue;

            background.color = i == riskLevel
                ? new Color(0.28f, 0.22f, 0.07f, 0.95f)
                : new Color(0.17f, 0.20f, 0.26f, 0.95f);
        }

        RefreshBet();
    }

    private void CycleBet()
    {
        if (resolving || resolved) return;

        List<LuckyDiceOdds.Bet> tier = LuckyDiceOdds.TierFor(riskLevel);
        if (tier.Count == 0) return;

        betIndex = (betIndex + 1) % tier.Count;

        RefreshBet();
    }

    /// <summary>Vuelve a leer la apuesta elegida y actualiza TODO lo que
    /// depende de ella: el arco, el porcentaje, el multiplicador, el premio
    /// estimado y la columna de previsualización.
    ///
    /// UN SOLO SITIO LO ACTUALIZA TODO, y eso es lo que impide que la mesa
    /// mienta. Repartido en cuatro funciones, bastaría con olvidarse de llamar
    /// a una para que el jugador viera un 33% junto a un x6 — y apostara
    /// creyendo lo que no era.</summary>
    private void RefreshBet()
    {
        List<LuckyDiceOdds.Bet> tier = LuckyDiceOdds.TierFor(riskLevel);
        if (tier.Count == 0) return;

        bet = tier[Mathf.Clamp(betIndex, 0, tier.Count - 1)];

        float probability = bet.Probability;
        int multiplier = Mathf.RoundToInt(bet.Payout);

        // EL ARCO ES LA ZONA GANADORA, puesta donde de verdad está.
        //
        // Antes solo medía la probabilidad: un arco del 30% dibujado siempre
        // arrancando arriba, sin relación con QUÉ resultados ganaban. Ahora
        // arranca donde empieza el tramo que gana (`LuckyDiceOdds.WinStart`) y
        // mide lo que ese tramo ocupa — y como las casillas están repartidas
        // por probabilidad, las dos cosas coinciden.
        //
        // La consecuencia es la que importa: la pluma cayendo adentro del arco
        // ES la victoria. El dibujo deja de ser una ilustración de la cuenta y
        // pasa a ser la cuenta.
        wheelArc.fillAmount = probability;
        wheelArc.color = Color.Lerp(Danger, Reward, probability);
        wheelArc.rectTransform.localRotation = Quaternion.Euler(
            0f, 0f, -LuckyDiceOdds.WinStart(bet) * 360f);

        wheelPercent.text = (probability * 100f).ToString("0.00") + "%";
        wheelPercent.color = Color.Lerp(Danger, Reward, probability);
        wheelState.text = "de salir";

        betLabel.text = bet.Label;

        payoutLabel.text = "x" + bet.Payout.ToString("0.##");

        rewardValueLabel.text = Mathf.RoundToInt(stakeValue * bet.Payout).ToString();

        // Solo lo MARCADO: el premio previsualizado tiene que ser el de la
        // apuesta que se va a jugar, no el de todo el piso.
        BuildGrid(rewardGrid, LuckyDiceStake.SelectedOnly(stake), true, multiplier);
    }

    private void Roll()
    {
        // LA PUERTA DE UNA SOLA ENTRADA. Dos clics en el mismo cuadro, o un
        // clic mientras ya gira, entran por acá y se van.
        if (resolving || resolved) return;

        resolving = true;

        // ====================== EL ESTALLIDO DEL TIRO ======================
        //
        // El aura de arriba es un fondo: respira siempre y es lo que hace que
        // la mesa se vea magica. Lo que faltaba era el MOMENTO — tirar es la
        // unica decision irreversible de esta pantalla y se veia igual que
        // cualquier otro clic.
        //
        // `ArcaneAura.RingBurstUi` ya existia para esto y nunca se habia
        // conectado a nada. Su limitacion conocida —repinta todo con su
        // propio morado y se come el `tint` que se le pasa, por eso no
        // sirvio para las campanas doradas— aca no es limitacion: esta mesa
        // ES morada.
        if (shell != null) ArcaneAura.RingBurstUi(shell, 22, ArcaneAura.Spark, 240f);

        if (rollButton != null) rollButton.interactable = false;

        foreach (Button button in riskButtons)
        {
            if (button != null) button.interactable = false;
        }

        StartCoroutine(RollRoutine());
    }

    /// <summary>Pone la pluma en una fracción de vuelta. Los enteros se
    /// descartan solos, así que se le puede pasar "tres vueltas y cuarto".</summary>
    private void SetPointer(float turn)
    {
        if (pointerPivot == null) return;

        // Negativo porque el arco gira en sentido horario (`fillClockwise`) y
        // la pluma tiene que acompañarlo: con el signo al revés, la pluma
        // recorrería la rueda en contra de las casillas que está señalando.
        pointerPivot.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Repeat(turn, 1f) * 360f);
    }

    /// <summary>Marca o desmarca un objeto de la apuesta y rehace las cuentas.
    ///
    /// TODO SE RECALCULA DESDE LA LISTA, no se suma y se resta a mano: el valor
    /// apostado, la ganancia posible y las dos columnas salen de volver a
    /// preguntar cuáles están marcados. Llevar un acumulador aparte sería el
    /// camino directo a que el número de arriba y los iconos de abajo digan
    /// cosas distintas.</summary>
    private void ToggleItem(LuckyDiceStake.Item item)
    {
        if (item == null || resolving || resolved) return;

        item.Selected = !item.Selected;

        RebuildStakeValue();
    }

    /// <summary>El botón de siempre: todo lo elegible entra.</summary>
    private void SelectAll()
    {
        if (resolving || resolved) return;

        for (int i = 0; i < stake.Count; i++)
        {
            if (stake[i] != null) stake[i].Selected = true;
        }

        RebuildStakeValue();
    }

    private void RebuildStakeValue()
    {
        stakeValue = LuckyDiceStake.SelectedValue(stake) + stakedEnergy;

        if (riskedValueLabel != null) riskedValueLabel.text = stakeValue.ToString();

        // Las dos columnas y el panel de la derecha, al día en el mismo cuadro
        // que el clic: el encargo pide que la ganancia se actualice al
        // instante.
        BuildGrid(stakeGrid, stake, false, 1);
        RefreshBet();
    }

    private IEnumerator RollRoutine()
    {
        rollLabel.text = "GIRANDO...";
        wheelState.text = "girando...";

        // El arco ya quedó puesto en la zona ganadora por `RefreshBet`; acá
        // solo se mueve la pluma. Que el arco NO se toque durante el giro es
        // parte de la lectura: la zona que gana no cambia mientras la rueda da
        // vueltas, y verla quieta es lo que deja seguir la pluma con la vista.

        // EL GIRO SE VE OCURRIR. El arco da vueltas sobre sí mismo antes de
        // asentarse en la probabilidad real: el azar tiene que pasar en
        // pantalla, no aparecer resuelto.
        //
        // En tiempo real, porque la mesa detiene el juego.
        // EL RESULTADO SE SORTEA ANTES DE GIRAR, y la pluma va hacia él.
        //
        // Suena al revés y es lo correcto: lo que el encargo pide es que "el
        // resultado mostrado corresponda al resultado calculado", y la única
        // forma de garantizarlo es que el giro sea una ANIMACIÓN HACIA el
        // resultado en vez de una animación al azar a la que después se le
        // pega una respuesta encima. Así no existe el cuadro en que la pluma
        // dice una cosa y el texto otra.
        int first;
        int second;
        int sum = LuckyDiceOdds.Roll(out first, out second);

        float target = LuckyDiceOdds.SlotCenter(sum);
        float startTurn = Mathf.Repeat(-pointerPivot.localEulerAngles.z / 360f, 1f);
        float turnsToTarget = 3f + Mathf.Repeat(target - startTurn, 1f);

        // Tres vueltas completas y el tramo final hasta el resultado. Antes
        // se sumaban 3.5 vueltas y luego se corregía la media vuelta sobrante:
        // la pluma quedaba al lado opuesto y saltaba al destino al parar.
        const float duration = 1.6f;

        float spun = 0f;

        while (spun < duration)
        {
            spun += Time.unscaledDeltaTime;

            // Frenando sobre el final, como una ruleta: la última vuelta se
            // arrastra. Sin esto se para en seco y parece que se trabó.
            float t = Mathf.Clamp01(spun / duration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            SetPointer(startTurn + eased * turnsToTarget);

            yield return null;
        }

        SetPointer(target);

        wheelPercent.text = first + " · " + second;
        wheelState.text = "cayó en " + sum;

        yield return new WaitForSecondsRealtime(0.7f);

        bool won = bet.Wins(sum);

        resolved = true;

        if (won) Win();
        else yield return StartCoroutine(LoseRoutine());
    }

    private void Win()
    {
        int multiplier = Mathf.RoundToInt(bet.Payout);

        // LO NO APOSTADO NI SE MULTIPLICA NI SE TOCA: se queda en el piso tal
        // como estaba, que es exactamente lo que el jugador eligió al
        // desmarcarlo.
        int placed = LuckyDiceStake.Multiply(LuckyDiceStake.SelectedOnly(stake), bet.Payout);

        // LA ENERGÍA DEL BOLSILLO SÍ SE PAGA EN ENERGÍA, porque energía era.
        // Lo del PISO se paga en loot (ver `LuckyDiceStake.Multiply`); lo que
        // el jugador puso de su bolsillo no tiene forma de objeto, así que
        // devolverlo multiplicado en monedas es lo único coherente.
        if (stakedEnergy > 0) Currency.Add(stakedEnergy * (multiplier - 1));

        wheelPercent.text = "¡SALIÓ!";
        wheelPercent.color = Reward;
        wheelState.text = placed + " objetos nuevos en el piso";

        rollLabel.text = "x" + multiplier + "  ·  el loot sigue ahí, multiplicado";

        StartCoroutine(CloseAfter(2.2f));
    }

    private IEnumerator LoseRoutine()
    {
        wheelPercent.text = "NO SALIÓ";
        wheelPercent.color = Danger;
        wheelState.text = "se lo lleva todo";

        rollLabel.text = "se lo lleva la casa...";

        // La energía del bolsillo se va acá, en la misma línea de tiempo: no
        // puede quedar un camino en el que el loot se pierda y la energía no, o
        // al revés.
        if (stakedEnergy > 0) Currency.Add(-stakedEnergy);

        List<LuckyDiceStake.Item> lost = LuckyDiceStake.SelectedOnly(stake);

        // ====================== NO SE DESTRUYE ACA, Y NO VUELA AL DADO ======================
        //
        // Antes pasaban las dos cosas: `LuckyDiceStake.Consume` destruía los
        // objetos en el acto y `LootAbsorption` hacía volar un dibujo de cada
        // uno hasta el ícono del dado, acá adentro del panel.
        //
        // Se pidió lo contrario, y el motivo es bueno: eso ocurría DENTRO de
        // la ventana, con el juego pausado, y terminaba antes de que el
        // jugador volviera al mundo — o sea que el piso cambiaba sin que
        // nadie viera el cambio. Ahora el loot sigue donde estaba, deja de
        // poder recogerse ya mismo, y se va del nivel por abajo cuando esta
        // mesa se cierra y el jugador puede mirarlo. Ver `LootWithdrawal`.
        //
        // La mesa no espera a nada de eso: la retirada ocurre después de que
        // se cierre, y el techo de tres segundos que había acá para esperar
        // el aviso de la animación se fue con ella.
        LootWithdrawal.Claim(lost);

        rollLabel.text = "se perdió todo";

        yield return new WaitForSecondsRealtime(1.1f);

        Close();
    }

    private IEnumerator CloseAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);

        Close();
    }

    private void Close()
    {
        // CERRAR SIN APOSTAR NO TOCA NADA. `Consume` y `Multiply` solo se
        // llaman al resolver, así que salir de la mesa deja el piso exactamente
        // como estaba — que es lo que el encargo pide para la cancelación.
        if (resolving && !resolved) return;

        if (root != null) Destroy(root);
    }

    /// <summary>Devolver el tiempo va acá y no en `Close`, porque `Close` no es
    /// la única forma de que esta mesa desaparezca: la tecla R recarga la
    /// escena y destruye el panel sin pasar por ningún botón. Restaurándolo en
    /// `Close`, eso dejaría el juego congelado para siempre.</summary>
    private void OnDestroy()
    {
        IsOpen = false;
        GameplayTimeScale.Release(this);
        GameplayHudHider.Show();

        // Y los iconos que estuvieran volando: cuelgan del Canvas y no de
        // esta mesa, asi que sin esto se quedan dando vueltas sobre el
        // gameplay (ver `LootAbsorption.StopCurrent`).
        LootAbsorption.StopCurrent();

        // Y se devuelve la voz. Va en `OnDestroy` y no en `Close` porque la
        // mesa se puede ir por varios caminos y todos pasan por destruirla.
        AbilityUnlockBanner.ResumeAfterGameOver();
        OverlaySpeechBubble.ResumeAfterGameOver();
        GameplayBlur.Hide();
    }

    // ==================================================== utilería

    private RectTransform Empty(string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(root.transform, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        Anchor(rect, anchor, position, size);

        return rect;
    }

    private RectTransform Box(Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = Empty("Panel", anchor, position, size);

        Image image = rect.gameObject.AddComponent<Image>();
        image.color = Panel;
        image.raycastTarget = false;

        Outline outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = Line;
        outline.effectDistance = new Vector2(1f, -1f);

        return rect;
    }

    private static void Anchor(RectTransform rect, Vector2 anchor, Vector2 position,
        Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Fill(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void Stack(RectTransform parent, float padding)
    {
        VerticalLayoutGroup layout = parent.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(14, 14, 12, 12);
        layout.spacing = 2f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.childAlignment = TextAnchor.UpperLeft;
    }

    private static T Add<T>(RectTransform parent, string name) where T : Component
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        return obj.AddComponent<T>();
    }

    private static Text Label(Transform parent, string content, int size,
        FontStyle style, Color color, TextAnchor align)
    {
        GameObject obj = new GameObject("Texto", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        Text text = obj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = align;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.text = content;

        return text;
    }

    private Button TierButton(RectTransform parent, string label, float x,
        UnityEngine.Events.UnityAction onClick)
    {
        RectTransform rect = Empty("Riesgo", new Vector2(1f, 0.5f),
            new Vector2(x - 38f, 0f), new Vector2(76f, 30f));

        rect.SetParent(parent, false);
        Anchor(rect, new Vector2(1f, 0.5f), new Vector2(x - 38f, 0f), new Vector2(76f, 30f));

        Image background = Add<Image>(rect, "Fondo");
        background.color = new Color(0.17f, 0.20f, 0.26f, 0.95f);
        Fill(background.rectTransform);

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(onClick);

        Text text = Label(rect, label, 11, FontStyle.Bold, Ink, TextAnchor.MiddleCenter);
        Fill(text.rectTransform);

        return button;
    }

    private Button TextButton(RectTransform parent, string label, int size, Color color,
        Vector2 position, Vector2 size2, UnityEngine.Events.UnityAction onClick)
    {
        Text text = Label(parent, label, size, FontStyle.Normal, color,
            TextAnchor.MiddleCenter);

        Anchor(text.rectTransform, new Vector2(0.5f, 0.5f), position, size2);

        text.raycastTarget = true;

        Button button = text.gameObject.AddComponent<Button>();
        button.targetGraphic = text;
        button.onClick.AddListener(onClick);

        return button;
    }
}
