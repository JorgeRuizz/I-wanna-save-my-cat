using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// La lista de objetivos del nivel: qué falta para terminar este piso.
///
/// ====================== POR QUÉ HACÍA FALTA ======================
///
/// El juego pide cuatro cosas distintas para cerrar un piso —los tres libros,
/// los tres minijuegos, las tres Grietas y sus llaves— y ninguna estaba
/// escrita en ningún lado. El jugador las descubre de a una, chocándose con
/// ellas, y a mitad de partida no tiene forma de saber cuál le falta: ¿ya
/// gané los tres minijuegos, o eran dos? ¿Esta Grieta ya soltó su llave?
///
/// La lista responde eso de un vistazo y nada más que eso. No explica cómo se
/// hace cada cosa: dice QUÉ falta y CUÁNTO, que es la pregunta que uno se
/// hace mirando el mapa.
///
/// ====================== SE LEE DE LA VERDAD, NO SE LLEVA CUENTA ======================
///
/// Ningún objetivo guarda su propio contador acá: cada línea le pregunta al
/// sistema que de verdad sabe (`AbilityBookProgress`, `LockProgress`, las
/// Grietas vivas de la escena). Un panel con su propia contabilidad es un
/// panel que tarde o temprano miente — y un marcador que miente es peor que
/// no tener marcador.
///
/// ====================== SE ABRE CON TAB Y NO ESTORBA ======================
///
/// Plegado por defecto: una lista siempre visible en una pantalla que ya
/// tiene vida, energía, munición, habilidades y minimapa es una más que
/// tapar. Con TAB se despliega, y se vuelve a plegar con TAB.
///
/// Cuando TODO está hecho, la lista se pinta en verde y lo dice: es el único
/// momento en que vale la pena que grite.
/// </summary>
public class LevelObjectivesPanel : MonoBehaviour
{
    private sealed class TutorialObjective
    {
        public string Text;
        public bool Complete;
    }

    private static LevelObjectivesPanel instance;
    /// <summary>La tecla que muestra y esconde el panel.
    ///
    /// ERA TAB Y SE MUDO A O. Tab paso a ser el cambio de flecha, que es algo
    /// que se hace a mitad de una pelea y muchas veces por partida; esto se
    /// mira cada tanto. Entre las dos, la que tiene que quedarse con la tecla
    /// comoda es la de combate.
    ///
    /// La O es por "objetivos", y estaba libre: el juego usa A, B, C, D, E,
    /// F, J, L, M, N, Q, R, S, V, W, X, las flechas, Espacio, Escape y Enter.
    /// No hay ningun cartel en pantalla que anunciara la tecla vieja, asi que
    /// no quedo ningun texto mintiendo.</summary>
    private const KeyCode ToggleKey = KeyCode.O;

    private const float PanelWidth = 250f;
    private const float RowHeight = 19f;
    private const float Padding = 8f;

    // ====================== LA LISTA ES UNA HOJA ======================
    //
    // Pedido: "que sea una tipo hoja con rayas como si fuera hoja de cuaderno
    // viejo antiguo color caqui dando la apariencia de hoja antigua (asi como
    // las hojas de los libros de minijuegos o libro del gato). Asi logrando un
    // diseño mas homologado al estilo artistico del juego".
    //
    // Era un rectangulo azul oscuro semitransparente con un borde celeste:
    // un panel de interfaz, de cualquier juego. Y el juego ya tenia resuelto
    // como se ve un papel —el pergamino de los libros— asi que la lista se
    // dibujaba en un idioma que el resto no habla.
    //
    // LA TINTA NO SE INVENTA: son las tres de `AbilityBookWindow`, que son
    // publicas justamente para esto (lo dice su comentario: "el pergamino no
    // es solo de esta clase"). Si alguien oscurece el papel del libro, esta
    // hoja lo acompaña sola.

    /// <summary>El rojo oscuro de los titulos de manuscrito. Sobre papel
    /// claro, el dorado que usaba antes desaparece.</summary>
    private static readonly Color TitleInk = AbilityBookWindow.Heading;

    /// <summary>Lo pendiente, en tinta. Y lo hecho, en verde de bosque.
    ///
    /// EL VERDE ES OSCURO PORQUE EL PAPEL ES CLARO, y eso no es gusto: es
    /// medida. El verde de antes —claro, elegido contra el azul noche del
    /// panel viejo— da 1.4 de contraste sobre el caqui, o sea ilegible. Este
    /// da 4.8, que es lo que pide un texto corriente
    /// (`Tools/sim_objetivos_en_papel.py` lo calcula).
    ///
    /// Y sigue leyéndose como verde contra la tinta marrón de las filas
    /// pendientes, que es la otra mitad de su trabajo: el color dice "hecho"
    /// antes que la marca.</summary>
    private static readonly Color Pending = AbilityBookWindow.Ink;
    private static readonly Color Done = new Color(0.10f, 0.30f, 0.11f);

    /// <summary>Las rayas del cuaderno. La misma tinta suave de las reglas
    /// del libro (`AbilityBookWindow.Rule`), al mismo alfa.</summary>
    private static readonly Color RuleInk = new Color(
        AbilityBookWindow.InkSoft.r, AbilityBookWindow.InkSoft.g,
        AbilityBookWindow.InkSoft.b, 0.45f);

    /// <summary>El canto de la hoja. Lo lleva un `Outline` ademas del que ya
    /// trae dibujado el sprite: uno solo, a este tamaño, se come el filtrado
    /// de la interfaz.</summary>
    private static readonly Color Edge = new Color(0.33f, 0.27f, 0.17f, 0.8f);

    /// <summary>El cuero de la pestaña del ojo. Oscuro a proposito: es lo
    /// unico que NO es papel, y asi se lee como una lengueta cosida encima en
    /// vez de como un agujero.</summary>
    private static readonly Color Tab = new Color(0.24f, 0.15f, 0.09f, 0.96f);

    private RectTransform rect;

    /// <summary>El contenedor de las rayas del cuaderno, y las rayas mismas.
    /// Se reusan entre refrescos: la lista se rehace cada medio segundo y
    /// crear y destruir cinco objetos a ese ritmo es basura por cuadro.</summary>
    private GameObject rulesRoot;
    private readonly List<Image> rules = new List<Image>();

    // ====================== LOS ICONOS DE PROGRESO ======================
    //
    // Pedido: "en lugar de mostrar unicamente un contador (ej. 0/3), mostrar
    // desde el inicio 3 iconos miniatura que representen visualmente el
    // objeto que el jugador debe conseguir (...) los que todavia no se hayan
    // conseguido en escala de grises oscuros".
    //
    // El contador de texto se va y queda el dibujo: tres libros apagados que
    // se van encendiendo dicen lo mismo que "0/3", "1/3", "2/3" sin que haya
    // que leer nada.
    //
    // ====================== DONDE SE PONE CADA UNO ======================
    //
    // En el borde derecho del renglon al que pertenece, y la altura de ese
    // renglon se la pregunta al compositor del texto — exactamente igual que
    // las rayas del cuaderno (ver `LayRules`). Calcularla a mano seria una
    // segunda definicion de "donde empieza cada renglon", y la primera ya
    // existe.
    //
    // Para saber QUE renglon es cada fila se cuentan los caracteres VISIBLES
    // que se van escribiendo: el compositor numera por caracter dibujado, y
    // las etiquetas de color del texto enriquecido no se dibujan. Contar el
    // largo del `StringBuilder` daria otro numero.

    /// <summary>Lado de cada icono y el aire entre ellos.</summary>
    private const float PipSize = 12f;
    private const float PipGap = 2f;
    private const float PipInset = 2f;

    private struct PipRow
    {
        public ObjectiveIcon Kind;
        public int Have;
        public int Total;
        public int VisibleStart;
    }

    private readonly List<PipRow> pipRows = new List<PipRow>();
    private readonly List<Image> pips = new List<Image>();
    private GameObject pipsRoot;
    private int visibleChars;
    private Text title;
    private Text body;
    private Button toggleButton;
    private Image toggleIcon;
    private Sprite eyeOpen;
    private Sprite eyeClosed;
    private GameObject root;

    private bool expanded;
    private bool waitingForFirstLevelIntro;
    private float refreshTimer;

    private readonly StringBuilder builder = new StringBuilder(256);
    private readonly List<TutorialObjective> tutorialObjectives = new List<TutorialObjective>(7);
    private bool restoreExpansionAfterTutorial;
    private bool expandedBeforeTutorial;

    private void Awake()
    {
        instance = this;
        waitingForFirstLevelIntro = ShouldWaitForFirstLevelIntro();
    }

    private static bool ShouldWaitForFirstLevelIntro()
    {
        return !TutorialLevel.IsActive
            && LevelIntroState.IsPending
            && EnergyCenterBallLibrary.CurrentFloor == 1;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        InstallNow();

        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene,
        UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        InstallNow();
    }

    private static void InstallNow()
    {
        if (instance != null || FindObjectOfType<LevelObjectivesPanel>() != null) return;

        GameObject obj = new GameObject("ObjetivosDelNivel");
        obj.AddComponent<LevelObjectivesPanel>();
    }

    /// <summary>Inicializa de una vez todos los objetivos del tutorial en el
    /// panel existente. El jugador ve la secuencia completa desde el comienzo;
    /// cada fila cambia a verde cuando su acción queda resuelta.</summary>
    public static void BeginTutorialObjectives(params string[] objectives)
    {
        LevelObjectivesPanel panel = GetOrCreate();
        if (panel == null) return;

        panel.waitingForFirstLevelIntro = false;
        if (panel.root != null) panel.root.SetActive(true);

        if (panel.tutorialObjectives.Count == 0)
        {
            panel.expandedBeforeTutorial = panel.expanded;
            panel.restoreExpansionAfterTutorial = true;
        }

        panel.tutorialObjectives.Clear();
        if (objectives != null)
        {
            for (int i = 0; i < objectives.Length; i++)
            {
                if (string.IsNullOrEmpty(objectives[i])) continue;
                panel.tutorialObjectives.Add(new TutorialObjective { Text = objectives[i] });
            }
        }

        panel.expanded = true;
        if (panel.body != null) panel.body.gameObject.SetActive(true);
        panel.Resize();
        panel.Refresh();
    }

    /// <summary>Esconde la lista del primer piso mientras la cámara presenta
    /// sus Grietas y la puerta. La fuente de datos sigue siendo este panel; se
    /// muestra completa al terminar el recorrido, como la lista del tutorial.</summary>
    public static void HideUntilLevelIntroCompletes()
    {
        if (EnergyCenterBallLibrary.CurrentFloor != 1) return;

        LevelObjectivesPanel panel = GetOrCreate();
        if (panel == null) return;

        panel.waitingForFirstLevelIntro = true;
        if (panel.root != null) panel.root.SetActive(false);
    }

    /// <summary>Publica los objetivos cuando termina el recorrido inicial de
    /// cámara. En el primer piso despliega todas las filas desde el inicio;
    /// Refresh pinta en blanco las pendientes y en verde las ya cumplidas.</summary>
    public static void ShowAfterLevelIntro()
    {
        LevelObjectivesPanel panel = GetOrCreate();
        if (panel == null) return;

        bool revealFirstFloorList = panel.waitingForFirstLevelIntro
            && EnergyCenterBallLibrary.CurrentFloor == 1;
        panel.waitingForFirstLevelIntro = false;
        if (revealFirstFloorList) panel.expanded = true;

        if (panel.root == null) panel.Build();
        if (panel.root != null) panel.root.SetActive(true);
        if (panel.body != null) panel.body.gameObject.SetActive(panel.expanded);
        panel.Resize();
        panel.Refresh();
    }

    /// <summary>Marca la fila tutorial indicada como completada. El orden de
    /// las filas se fija en BeginTutorialObjectives.</summary>
    public static void CompleteTutorialObjective(int index)
    {
        LevelObjectivesPanel panel = GetOrCreate();
        if (panel == null || index < 0 || index >= panel.tutorialObjectives.Count) return;

        panel.tutorialObjectives[index].Complete = true;
        panel.Refresh();
    }

    /// <summary>Limpia las filas del tutorial al salir y restaura el estado de
    /// plegado que el panel tenía antes de mostrarlas.</summary>
    public static void ClearTutorialObjectives()
    {
        LevelObjectivesPanel panel = instance;
        if (panel == null) panel = FindObjectOfType<LevelObjectivesPanel>();
        if (panel == null) return;

        if (panel.root != null) panel.root.SetActive(true);

        panel.tutorialObjectives.Clear();
        if (panel.restoreExpansionAfterTutorial)
        {
            panel.expanded = panel.expandedBeforeTutorial;
            panel.restoreExpansionAfterTutorial = false;
        }

        if (panel.body != null) panel.body.gameObject.SetActive(panel.expanded);
        panel.Resize();
        panel.Refresh();
    }

    private static LevelObjectivesPanel GetOrCreate()
    {
        if (instance != null) return instance;
        instance = FindObjectOfType<LevelObjectivesPanel>();
        if (instance != null) return instance;

        GameObject obj = new GameObject("ObjetivosDelNivel");
        return obj.AddComponent<LevelObjectivesPanel>();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Start()
    {
        Build();
        Refresh();
    }

    private void Update()
    {
        // En algunas escenas el Canvas se instancia después del callback
        // AfterSceneLoad. Reintentar la construcción evita dejar un panel
        // vacío durante toda la partida.
        if (root == null)
        {
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer <= 0f)
            {
                refreshTimer = 0.25f;
                Build();
                Refresh();
            }
            return;
        }

        // La respuesta de "PC o celular" puede llegar despues de que este
        // panel se construya (ver `PanelBottomY` y `InputModePrompt`). Dos
        // floats comparados por cuadro; mover solo pasa cuando cambio.
        if (rect != null)
        {
            Vector2 home = new Vector2(-RightMargin, PanelBottomY);
            if (rect.anchoredPosition != home) rect.anchoredPosition = home;
        }

        // ====================== CON EL MENU ABIERTO, NO ESTA ======================
        //
        // La lista vive en el Canvas del juego y queda justo debajo del menú,
        // encimada. Se apaga acá y no desde `MenuScreenLayout` —que es quien
        // apaga el HUD de arriba— porque este panel YA decide su propia
        // visibilidad (la intro del nivel lo mantiene oculto hasta terminar):
        // dos dueños peleándose por el mismo `SetActive` lo harían reaparecer
        // en mitad de la intro.
        // Y TAMPOCO CON UN LIBRO ABIERTO. El libro ahora se estira sobre el
        // espacio que ocupaba esta lista (ver `AbilityBookWindow`), así que
        // dejarla encima sería taparle justo la página de la descripción.
        // NI CON LOS HUEVOS DE PASCUA ABIERTOS. Esa ventana es una decision
        // —recoger o apostar— y la lista de objetivos no tiene nada que ver
        // con habilidades ni da ninguna informacion util en ese momento: es
        // ruido al lado de lo unico que el jugador tiene que leer.
        // La lista de ventanas de contenido vive en UN solo lado
        // (`FullScreenPanels.ContentWindowOpen`): aca estaba repetida a mano
        // —el libro, la ruleta y los huevos, uno por uno— y repetirla es
        // justamente como se le escapo la torre al HUD de los pisos. Con el
        // embudo, la ventana que se agregue maniana la hereda sola.
        bool shouldShow = !waitingForFirstLevelIntro
            && !FullScreenPanels.MenuOpen
            && !FullScreenPanels.ContentWindowOpen;
        if (root.activeSelf != shouldShow) root.SetActive(shouldShow);

        if (!shouldShow) return;

        UpdateFadeUnderPlayer();

        if (Input.GetKeyDown(ToggleKey) && !SaveSlotPanel.IsNamingRun)
        {
            ToggleExpanded();
        }

        // Los objetivos no cambian todos los cuadros: medio segundo alcanza y
        // sobra, y evita barrer la escena buscando Grietas sesenta veces por
        // segundo.
        refreshTimer -= Time.unscaledDeltaTime;
        if (refreshTimer > 0f) return;

        refreshTimer = 0.5f;
        Refresh();
    }

    // ================================================== el contenido

    private void Refresh()
    {
        if (title == null) return;

        int floor = EnergyCenterBallLibrary.CurrentFloor;

        int booksFound = CountDeliveredBooks(floor);
        int gamesWon = AbilityBookProgress.DoneCount(floor);
        int riftsLeft = CountLivingRifts();
        int riftsTotal = CountAllRifts();
        int keys = CountInsertedKeys();
        int catsLeft = TrappedCat.CagedCount;

        bool allDone = booksFound >= AbilityBookProgress.GamesPerFloor
            && gamesWon >= AbilityBookProgress.GamesPerFloor
            && riftsLeft == 0
            && (riftsTotal == 0 || keys >= riftsTotal);

        // ====================== TRADUCE EL PANEL, NO EL BARRIDO ======================
        //
        // Este panel se refresca cada medio segundo y `LocalizedTextRuntime`
        // barre cada 0.4: uno escribia espaniol, el otro ingles, y lo que se
        // veia era la lista cambiando de idioma varias veces por segundo. Ver
        // `SelfLocalizedText`, que es la marca que saca al barrido de encima.
        SelfLocalizedText.Mark(title);
        if (body != null) SelfLocalizedText.Mark(body);

        bool hasTutorialObjectives = TutorialLevel.IsActive && tutorialObjectives.Count > 0;
        title.text = GameLanguage.Translate(hasTutorialObjectives
            ? "OBJETIVOS DEL TUTORIAL"
            : allDone ? "OBJETIVOS · ¡LISTO!" : "OBJETIVOS");
        title.color = allDone ? Done : TitleInk;
        if (toggleIcon != null) toggleIcon.sprite = expanded ? eyeOpen : eyeClosed;

        if (!expanded || body == null) return;

        builder.Length = 0;
        pipRows.Clear();
        visibleChars = 0;

        if (hasTutorialObjectives)
        {
            for (int i = 0; i < tutorialObjectives.Count; i++)
            {
                TutorialObjective objective = tutorialObjectives[i];
                if (objective == null) continue;
                LineRaw(objective.Text, string.Empty, objective.Complete);
            }

            body.text = builder.ToString();
            LayRules();
        LayPips();
            return;
        }

        Line("Libros encontrados", booksFound, AbilityBookProgress.GamesPerFloor,
            ObjectiveIcon.Book);
        Line("Minijuegos vencidos", gamesWon, AbilityBookProgress.GamesPerFloor,
            ObjectiveIcon.MiniGame);
        Line("Portales destruidos", riftsTotal - riftsLeft, riftsTotal,
            ObjectiveIcon.Rift);
        Line("Llaves en su candado", keys, riftsTotal, ObjectiveIcon.Key);

        // LOS GATITOS SON UN OBJETIVO MAS, y no estaba en la lista pedida:
        // se piden "otros objetivos si identifico alguno". Rescatarlos es
        // opcional —no cierra el piso— pero el juego entero se llama por
        // ellos, asi que esconderlos de la lista de objetivos seria raro.
        // Por eso va al final y con otra palabra: "sueltos", no "faltan".
        if (catsLeft > 0) LineRaw("Gatitos por rescatar", catsLeft.ToString(), false);

        body.text = builder.ToString();
        LayRules();
        LayPips();
    }

    /// <summary>Pone una raya debajo de cada renglon escrito.
    ///
    /// ====================== SE LE PREGUNTA AL TEXTO DONDE QUEDARON ======================
    ///
    /// Y no se calculan a mano. La tentacion es repartir las rayas cada
    /// `RowHeight` pixeles, que es lo que mide una fila para el panel — pero
    /// `RowHeight` es cuanto RESERVA el panel por objetivo, no cuanto mide un
    /// renglon de la fuente: con `fontSize` 11 y `lineSpacing` 1.15 el
    /// renglon de verdad mide bastante menos, asi que las rayas irian
    /// corriendose y a la quinta cruzarian el texto por la mitad.
    ///
    /// `cachedTextGenerator.lines` dice exactamente donde empezo y cuanto
    /// midio cada renglon despues de componerlo. Una raya al pie de cada uno
    /// cae siempre donde tiene que caer, con cualquier fuente y cualquier
    /// tamaño.
    ///
    /// Hay que FORZAR la composicion (`Populate`) porque el texto se acaba de
    /// escribir en esta misma linea y Unity no lo compone hasta el final del
    /// cuadro: sin eso, las rayas irian siempre un refresco atrasadas.</summary>
    private void LayRules()
    {
        if (rulesRoot == null || body == null) return;

        RectTransform bodyRect = body.rectTransform;
        RectTransform rulesRect = (RectTransform)rulesRoot.transform;

        // El contenedor calcado del texto: asi las posiciones que devuelve el
        // compositor sirven tal cual, sin convertir nada.
        rulesRect.anchorMin = bodyRect.anchorMin;
        rulesRect.anchorMax = bodyRect.anchorMax;
        rulesRect.pivot = bodyRect.pivot;
        rulesRect.offsetMin = bodyRect.offsetMin;
        rulesRect.offsetMax = bodyRect.offsetMax;
        rulesRect.sizeDelta = bodyRect.sizeDelta;
        rulesRect.anchoredPosition = bodyRect.anchoredPosition;

        bool show = expanded && body.gameObject.activeSelf;
        if (rulesRoot.activeSelf != show) rulesRoot.SetActive(show);
        if (!show) return;

        TextGenerator generator = body.cachedTextGenerator;
        generator.Populate(body.text,
            body.GetGenerationSettings(bodyRect.rect.size));

        int lines = generator.lineCount;
        if (lines <= 0) return;

        float scale = 1f / Mathf.Max(0.0001f, body.pixelsPerUnit);

        float step = 0f;
        float bottom = 0f;
        int puestas = 0;

        for (int i = 0; i < lines; i++)
        {
            UILineInfo line = generator.lines[i];

            // `topY` lo da el compositor en pixeles suyos, contando desde el
            // pivote del rectangulo —que en esta lista esta arriba—, asi que
            // el pie del renglon es `topY - height` y sale negativo.
            bottom = (line.topY - line.height) * scale;
            step = line.height * scale;

            Place(puestas++, bottom);
        }

        // ====================== Y SIGUEN HASTA EL PIE DE LA HOJA ======================
        //
        // Un cuaderno viene rayado DE FABRICA: las rayas estan antes que lo
        // escrito y siguen abajo de la ultima linea. Cortandolas donde termina
        // el texto, el hueco de abajo se lee como media hoja en blanco pegada
        // a una lista — que es lo que se veia al probarlo.
        //
        // Siguen al mismo paso que los renglones escritos, asi que si mañana
        // aparece un objetivo nuevo cae justo sobre la raya que ya estaba.
        float floorY = -rulesRect.rect.height;

        while (step > 1f && bottom - step > floorY)
        {
            bottom -= step;
            Place(puestas++, bottom);
        }

        for (int i = puestas; i < rules.Count; i++)
        {
            if (rules[i] != null && rules[i].gameObject.activeSelf)
                rules[i].gameObject.SetActive(false);
        }
    }

    private void Place(int index, float y)
    {
        Image rule = RuleAt(index);

        RectTransform ruleRect = rule.rectTransform;
        ruleRect.anchoredPosition = new Vector2(0f, y);
        ruleRect.sizeDelta = new Vector2(0f, 1f);

        if (!rule.gameObject.activeSelf) rule.gameObject.SetActive(true);
    }

    /// <summary>Pone los iconos de cada fila al borde derecho de su renglon.
    ///
    /// Misma receta que `LayRules`: se le pregunta al compositor donde quedo
    /// cada renglon en vez de repartirlos a mano. La diferencia es que las
    /// rayas van una por renglon dibujado y los iconos van por FILA LOGICA
    /// —una fila que se parte en dos renglones sigue teniendo sus tres
    /// iconos, y van en el primero— asi que hay que encontrar el renglon al
    /// que pertenece cada fila.</summary>
    private void LayPips()
    {
        if (pipsRoot == null || body == null) return;

        RectTransform bodyRect = body.rectTransform;
        RectTransform pipsRect = (RectTransform)pipsRoot.transform;

        pipsRect.anchorMin = bodyRect.anchorMin;
        pipsRect.anchorMax = bodyRect.anchorMax;
        pipsRect.pivot = bodyRect.pivot;
        pipsRect.offsetMin = bodyRect.offsetMin;
        pipsRect.offsetMax = bodyRect.offsetMax;
        pipsRect.sizeDelta = bodyRect.sizeDelta;
        pipsRect.anchoredPosition = bodyRect.anchoredPosition;

        bool show = expanded && body.gameObject.activeSelf;
        if (pipsRoot.activeSelf != show) pipsRoot.SetActive(show);

        int puestos = 0;

        if (show)
        {
            TextGenerator generator = body.cachedTextGenerator;
            float scale = 1f / Mathf.Max(0.0001f, body.pixelsPerUnit);
            int lines = generator.lineCount;

            for (int fila = 0; fila < pipRows.Count && lines > 0; fila++)
            {
                PipRow row = pipRows[fila];

                // El renglon al que pertenece la fila: el ultimo que empieza
                // en un caracter anterior o igual al primero suyo.
                int renglon = 0;
                for (int i = 0; i < lines; i++)
                {
                    if (generator.lines[i].startCharIdx > row.VisibleStart) break;
                    renglon = i;
                }

                UILineInfo line = generator.lines[renglon];
                float middle = (line.topY - line.height * 0.5f) * scale;

                for (int i = 0; i < row.Total; i++)
                {
                    Image pip = PipAt(puestos++);

                    // El primero del grupo es el de mas a la derecha: asi la
                    // fila de iconos queda alineada con el borde pase lo que
                    // pase con el total.
                    pip.rectTransform.anchoredPosition = new Vector2(
                        -(PipInset + i * (PipSize + PipGap)), middle);

                    pip.sprite = i < row.Have
                        ? ObjectiveIconFactory.Lit(row.Kind)
                        : ObjectiveIconFactory.Dimmed(row.Kind);

                    if (!pip.gameObject.activeSelf) pip.gameObject.SetActive(true);
                }
            }
        }

        for (int i = puestos; i < pips.Count; i++)
        {
            if (pips[i] != null && pips[i].gameObject.activeSelf)
                pips[i].gameObject.SetActive(false);
        }
    }

    private Image PipAt(int index)
    {
        while (pips.Count <= index)
        {
            GameObject obj = new GameObject("Icono", typeof(RectTransform));
            obj.transform.SetParent(pipsRoot.transform, false);

            RectTransform pipRect = (RectTransform)obj.transform;

            // Colgado del borde de ARRIBA y de la DERECHA, por el mismo
            // motivo que las rayas: el compositor cuenta desde el pivote del
            // texto, que esta arriba.
            pipRect.anchorMin = new Vector2(1f, 1f);
            pipRect.anchorMax = new Vector2(1f, 1f);
            pipRect.pivot = new Vector2(1f, 0.5f);
            pipRect.sizeDelta = new Vector2(PipSize, PipSize);

            Image image = obj.AddComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;

            pips.Add(image);
        }

        return pips[index];
    }

    private Image RuleAt(int index)
    {
        while (rules.Count <= index)
        {
            GameObject obj = new GameObject("Raya", typeof(RectTransform));
            obj.transform.SetParent(rulesRoot.transform, false);

            RectTransform ruleRect = (RectTransform)obj.transform;

            // ====================== COLGADAS DEL BORDE DE ARRIBA ======================
            //
            // Y no del medio, que seria lo intuitivo. El compositor del texto
            // devuelve posiciones en el espacio local del rectangulo, y el
            // origen de ese espacio es SU PIVOTE — que para esta lista esta
            // arriba (ver el `body` en `Build`). O sea que `topY` cuenta
            // desde el borde de arriba hacia abajo, en negativo.
            //
            // Ancladas al medio, las rayas saldrian media altura mas abajo de
            // donde dice el compositor, y el error crece con el panel.
            ruleRect.anchorMin = new Vector2(0f, 1f);
            ruleRect.anchorMax = new Vector2(1f, 1f);
            ruleRect.pivot = new Vector2(0.5f, 0.5f);
            ruleRect.offsetMin = new Vector2(-2f, 0f);
            ruleRect.offsetMax = new Vector2(2f, 0f);

            Image image = obj.AddComponent<Image>();
            image.color = RuleInk;
            image.raycastTarget = false;

            rules.Add(image);
        }

        return rules[index];
    }

    /// <summary>Una fila con progreso: la etiqueta y, al borde derecho,
    /// un icono por cada unidad que haga falta conseguir.
    ///
    /// El contador de texto ya no se escribe. Lo dice el dibujo.</summary>
    private void Line(string label, int have, int total, ObjectiveIcon kind)
    {
        if (total > 0)
        {
            pipRows.Add(new PipRow
            {
                Kind = kind,
                Have = Mathf.Clamp(have, 0, total),
                Total = total,
                VisibleStart = visibleChars,
            });
        }

        LineRaw(label, string.Empty, total > 0 && have >= total);
    }

    private void LineRaw(string label, string value, bool done)
    {
        // El color por linea va con etiquetas de texto enriquecido: es un solo
        // `Text` en vez de una fila de objetos por objetivo, que para cinco
        // lineas que cambian cada medio segundo es mucho mas barato.
        // LOS DOS COLORES SALEN DE LOS MISMOS `Color` DE ARRIBA. Estaban
        // escritos a mano en hexadecimal —#73EB8C y #DBE0F0, pensados contra
        // el panel azul de antes— y eran la unica parte de la lista que no
        // se enteraba de que el fondo habia cambiado a papel.
        string color = done ? DoneHex : PendingHex;
        string mark = done ? "✔" : "·";

        // ====================== SE TRADUCE LA ETIQUETA, NO EL BLOQUE ======================
        //
        // Reporte: "objetivos del tutorial algunos siguen en español".
        //
        // Antes se armaba la lista entera y se traducía el resultado de una
        // sola vez. Un bloque de cinco renglones con sus marcas, sus
        // contadores y sus etiquetas de color NO es clave de nada: no está en
        // el diccionario, no le calza ningún prefijo, y termina en el
        // salvavidas de palabras sueltas. De ahí salía que ALGUNOS objetivos
        // se vieran en inglés —los que usaban palabras de esa lista— y el
        // resto en español.
        //
        // Traducida la etiqueta sola, la clave es exactamente la frase que el
        // diccionario tiene: "Derrota al primer enemigo", "Libros
        // encontrados". El `<color>` y el contador se pegan después, cuando
        // ya no hay nada que buscar.
        string texto = GameLanguage.Translate(label);

        builder.Append("<color=").Append(color).Append(">")
            .Append(mark).Append(' ').Append(texto);
        if (!string.IsNullOrEmpty(value)) builder.Append("   ").Append(value);
        builder.Append("</color>\n");

        // Lo que el compositor va a numerar: la marca, el espacio, la
        // etiqueta, el valor si lo hay, y el salto de linea. Las etiquetas de
        // color no cuentan porque no se dibujan.
        visibleChars += 2 + texto.Length + 1
            + (string.IsNullOrEmpty(value) ? 0 : 3 + value.Length);
    }

    /// <summary>Los dos colores de fila, en el hexadecimal que pide la
    /// etiqueta `<color=>` del texto enriquecido. Se calculan una vez a
    /// partir de los `Color` de arriba para que no haya dos definiciones del
    /// mismo tono.</summary>
    private static readonly string PendingHex = "#" + ColorUtility.ToHtmlStringRGB(Pending);
    private static readonly string DoneHex = "#" + ColorUtility.ToHtmlStringRGB(Done);

    private static int CountDeliveredBooks(int floor)
    {
        int found = 0;

        for (int game = 0; game < AbilityBookProgress.GamesPerFloor; game++)
        {
            if (AbilityBookProgress.IsDelivered(floor, game)) found++;
        }

        return found;
    }

    private static int CountLivingRifts()
    {
        int alive = 0;

        foreach (SpawnPointObjective rift in FindObjectsOfType<SpawnPointObjective>())
        {
            if (rift != null && rift.IsAlive) alive++;
        }

        return alive;
    }

    private static int CountAllRifts()
    {
        SpawnPointObjective[] all = FindObjectsOfType<SpawnPointObjective>();
        return all != null ? all.Length : 0;
    }

    private static int CountInsertedKeys()
    {
        int inserted = 0;

        foreach (SpawnPointObjective rift in FindObjectsOfType<SpawnPointObjective>())
        {
            if (rift != null && rift.HasInsertedKey) inserted++;
        }

        return inserted;
    }

    // ================================================== el dibujo

    private void Build()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        if (canvasObject == null) return;

        UiAboveWorld.Ensure();

        root = new GameObject("PanelDeObjetivos", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(canvasObject.transform, false);
        root.SetActive(!waitingForFirstLevelIntro);

        rect = root.GetComponent<RectTransform>();

        // ====================== ABAJO A LA DERECHA, ENCIMA DE LOS HUEVOS ======================
        //
        // La esquina de arriba a la derecha ya esta ocupada: ahi viven el
        // reloj, la fila de habilidades y la carta de maldiciones, y este
        // panel les quedaba DEBAJO — tapado justo cuando se despliega, que es
        // el unico momento en que sirve. Por eso dejo de estar arriba.
        //
        // De ahi paso a media altura, y eso tambien se descarto: desplegado
        // quedaba cruzado en el medio del costado derecho, que es por donde
        // el jugador mira cuando pelea.
        //
        // Ahora vive en la esquina de abajo a la derecha, la mas tranquila
        // del HUD (la vida va arriba a la izquierda y el minimapa abajo a la
        // izquierda, ver `SecretEggCounter`, que ya razona lo mismo).
        //
        // ====================== EL PIVOTE ABAJO ES TODA LA IDEA ======================
        //
        // Con pivote (1, 0) el BORDE DE ABAJO del panel queda clavado y lo
        // que crece es el techo. O sea que agregar objetivos lo estira hacia
        // ARRIBA, hacia pantalla vacia, en vez de empujarlo hacia abajo
        // contra el contador de huevos.
        //
        // Es lo contrario del pivote centrado que tenia antes, y el cambio no
        // es estetico: centrado, cada objetivo nuevo bajaba el borde inferior
        // medio renglon y tarde o temprano se comia el contador.
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-RightMargin, PanelBottomY);

        Image background = root.GetComponent<Image>();
        background.sprite = BookPageSpriteFactory.LooseSheet;

        // EN NUEVE CORTES Y SIN TEÑIR. El sprite ya trae su color; pintarlo
        // encima multiplicaria el caqui por otro color y saldria otro papel.
        // Y en `Sliced`, estirar la hoja a 250x120 no estira sus cantos.
        background.type = Image.Type.Sliced;
        background.color = Color.white;
        background.raycastTarget = false;

        Outline border = root.AddComponent<Outline>();
        border.effectColor = Edge;
        border.effectDistance = new Vector2(1f, -1f);

        title = BuildText("Titulo", 12, FontStyle.Bold, TitleInk);
        title.rectTransform.anchorMin = new Vector2(0f, 1f);
        title.rectTransform.anchorMax = new Vector2(1f, 1f);
        title.rectTransform.pivot = new Vector2(0.5f, 1f);
        title.rectTransform.offsetMin = new Vector2(Padding, 0f);
        title.rectTransform.offsetMax = new Vector2(-38f, -4f);
        title.rectTransform.sizeDelta = new Vector2(title.rectTransform.sizeDelta.x, RowHeight);

        // La raya del encabezado: la misma que el libro pone debajo de cada
        // titulo (ver `AbilityBookWindow.Rule`). Es lo que separa el titulo
        // de la lista sin tener que dejar un hueco.
        GameObject headRule = new GameObject("RayaDelTitulo",
            typeof(RectTransform), typeof(Image));
        headRule.transform.SetParent(root.transform, false);

        RectTransform headRuleRect = (RectTransform)headRule.transform;
        headRuleRect.anchorMin = new Vector2(0f, 1f);
        headRuleRect.anchorMax = new Vector2(1f, 1f);
        headRuleRect.pivot = new Vector2(0.5f, 1f);
        headRuleRect.offsetMin = new Vector2(Padding - 2f, 0f);
        headRuleRect.offsetMax = new Vector2(-(Padding - 2f), 0f);
        headRuleRect.anchoredPosition = new Vector2(0f, -(RowHeight + 2f));
        headRuleRect.sizeDelta = new Vector2(headRuleRect.sizeDelta.x, 1f);

        Image headRuleImage = headRule.GetComponent<Image>();
        headRuleImage.color = RuleInk;
        headRuleImage.raycastTarget = false;

        GameObject buttonObject = new GameObject("MostrarOcultarObjetivos", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(root.transform, false);
        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(1f, 1f);
        buttonRect.anchorMax = new Vector2(1f, 1f);
        buttonRect.pivot = new Vector2(1f, 1f);
        buttonRect.anchoredPosition = new Vector2(-4f, -4f);
        buttonRect.sizeDelta = new Vector2(28f, 24f);
        Image buttonBackground = buttonObject.GetComponent<Image>();
        buttonBackground.color = Tab;
        toggleButton = buttonObject.GetComponent<Button>();
        toggleButton.targetGraphic = buttonBackground;
        toggleButton.onClick.AddListener(ToggleExpanded);
        eyeOpen = BuildEyeSprite(false);
        eyeClosed = BuildEyeSprite(true);
        GameObject iconObject = new GameObject("IconoEstado", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(buttonObject.transform, false);
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = new Vector2(5f, 4f);
        iconRect.offsetMax = new Vector2(-5f, -4f);
        toggleIcon = iconObject.GetComponent<Image>();
        toggleIcon.raycastTarget = false;

        // ====================== LAS RAYAS VAN ANTES QUE EL TEXTO ======================
        //
        // En una interfaz de Unity el orden de dibujo es el orden de la
        // jerarquia: lo que se crea despues tapa a lo de antes. Las rayas
        // tienen que quedar DEBAJO de los renglones, asi que su contenedor se
        // crea aca, justo antes del texto, y no al final con el resto.
        //
        // Y es un hermano del texto, no un hijo: un hijo se dibuja encima de
        // su padre pase lo que pase, y las rayas quedarian tachando la lista.
        rulesRoot = new GameObject("Rayas", typeof(RectTransform));
        rulesRoot.transform.SetParent(root.transform, false);

        body = BuildText("Lista", 11, FontStyle.Normal, Pending);
        body.rectTransform.anchorMin = new Vector2(0f, 1f);
        body.rectTransform.anchorMax = new Vector2(1f, 1f);
        body.rectTransform.pivot = new Vector2(0.5f, 1f);
        body.rectTransform.offsetMin = new Vector2(Padding, 0f);
        body.rectTransform.offsetMax = new Vector2(-Padding, -(RowHeight + 6f));
        body.rectTransform.sizeDelta = new Vector2(body.rectTransform.sizeDelta.x, RowHeight * 5f);
        body.alignment = TextAnchor.UpperLeft;
        body.supportRichText = true;
        body.lineSpacing = 1.15f;
        // Si los objetivos del tutorial se inicializaron antes de que el Canvas
        // estuviera disponible, conserva el estado desplegado al construirlo.
        body.gameObject.SetActive(expanded);

        // Los iconos van DESPUES del texto, al reves que las rayas: tienen
        // que quedar encima, no debajo. Viven al borde derecho de cada
        // renglon, donde no hay letras, pero si algun dia una etiqueta larga
        // llegara hasta alla, es el icono el que tiene que ganar.
        pipsRoot = new GameObject("Iconos", typeof(RectTransform));
        pipsRoot.transform.SetParent(root.transform, false);

        Resize();
        root.transform.SetAsFirstSibling();
    }

    private Text BuildText(string name, int size, FontStyle style, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(root.transform, false);

        Text text = obj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;

        return text;
    }

    /// <summary>El margen derecho, el mismo que usa el contador de huevos:
    /// los dos tienen que quedar alineados por ese costado o se lee como que
    /// uno de los dos esta corrido.</summary>
    private const float RightMargin = 14f;

    /// <summary>A que altura apoya el borde de abajo del panel.
    ///
    /// Es el contador de huevos entero mas un respiro:
    /// `SecretEggCounter` se ancla en y = 14 con 26 de alto, asi que termina
    /// en 40. Con 8 de separacion, este panel arranca en 48.
    ///
    /// ====================== EL LUGAR SE RESERVA SIEMPRE ======================
    ///
    /// Aunque no haya cacería de huevos en esta partida y el contador no
    /// exista. Si el panel se apoyara mas abajo cuando no hay huevos, saltaria
    /// de lugar en el momento en que aparece uno — y eso se lee como un
    /// defecto, mientras que un hueco de 40 pixeles en una esquina no lo nota
    /// nadie.</summary>
    private const float BottomOffset = 48f;

    /// <summary>A que altura apoya de verdad.
    ///
    /// ====================== EN EL CELULAR SUBE ======================
    ///
    /// La esquina de abajo a la derecha paso a ser el boton de daga y la fila
    /// de contadores se le subio encima, asi que este panel —que se apoya
    /// justo arriba de esa fila— sube lo mismo (ver `MobileHudSpace`). Al
    /// sumarle a todos el mismo numero, los ocho pixeles que ya habia entre
    /// el panel y los contadores siguen siendo ocho sin recalcular nada.
    ///
    /// Y ARRIBA NO CHOCA CON LA CARTA DE MALDICION. Es la unica pieza del HUD
    /// que vive en esta misma columna: se cuelga del final de la tira de
    /// habilidades (ver `CurseStatusWindow.BasePosition`) y con la tira del
    /// juego termina a 320 del piso, mientras que este panel desplegado mide
    /// 128 y llega a 292. La lista del tutorial es mas larga y llegaria hasta
    /// 349, por encima de la carta, pero en el tutorial no hay Grietas que
    /// maldigan a nadie (ver `RiftCurse`), asi que las dos cosas no coinciden
    /// nunca. La cuenta entera esta en `Tools/sim_daga_esquina.py`.</summary>
    private static float PanelBottomY => BottomOffset + MobileHudSpace.ColumnLift;

    /// <summary>Plegado es una sola línea; desplegado crece para la lista.</summary>
    private void Resize()
    {
        if (rect == null) return;

        int rows = TutorialLevel.IsActive && tutorialObjectives.Count > 0
            ? tutorialObjectives.Count
            : 5;
        float contentHeight = RowHeight * rows;
        if (body != null)
            body.rectTransform.sizeDelta = new Vector2(body.rectTransform.sizeDelta.x, contentHeight);

        float height = expanded ? RowHeight + 6f + contentHeight + Padding : RowHeight + 8f;
        rect.sizeDelta = new Vector2(PanelWidth, height);
    }

    private void ToggleExpanded()
    {
        if (waitingForFirstLevelIntro || SaveSlotPanel.IsNamingRun) return;
        expanded = !expanded;
        restoreExpansionAfterTutorial = false;
        if (body != null) body.gameObject.SetActive(expanded);
        if (rulesRoot != null) rulesRoot.SetActive(expanded);
        Resize();
        Refresh();
    }

    private static Sprite BuildEyeSprite(bool closed)
    {
        const int size = 16;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        Color clear = new Color(0f, 0f, 0f, 0f);
        Color ink = new Color(0.95f, 0.88f, 0.62f, 1f);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++) texture.SetPixel(x, y, clear);
        for (int x = 2; x <= 13; x++)
        {
            int edgeY = 4 + Mathf.RoundToInt(5f * (1f - Mathf.Abs(x - 7.5f) / 6f));
            texture.SetPixel(x, edgeY, ink);
            texture.SetPixel(x, 11 - edgeY + 4, ink);
        }
        if (!closed)
        {
            for (int y = 5; y <= 10; y++)
            for (int x = 5; x <= 10; x++)
                if ((x - 7.5f) * (x - 7.5f) + (y - 7.5f) * (y - 7.5f) <= 7f) texture.SetPixel(x, y, ink);
            texture.SetPixel(7, 7, new Color(0.12f, 0.16f, 0.24f, 1f));
            texture.SetPixel(8, 7, new Color(0.12f, 0.16f, 0.24f, 1f));
        }
        else
        {
            for (int i = 3; i <= 12; i++) texture.SetPixel(i, i, new Color(1f, 0.38f, 0.34f, 1f));
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    // ================================================================
    // CUANDO EL MAGO SE METE DEBAJO
    // ================================================================
    //
    // Pedido: "cuando player choque en view con los objetivos: hacerla
    // semitransparente mientras permanece cerca el player, por si lo
    // minimizado tapa al player (...) con dejar un 15% yo creo está bien para
    // ver bien el fondo".

    /// <summary>Lo que queda de la hoja cuando el mago está debajo. Un 15%:
    /// lo justo para saber que la lista sigue ahí, y no tanto como para
    /// perder de vista al mago, que es de lo que se trata.</summary>
    private const float HiddenAlpha = 0.15f;

    /// <summary>Cuánto se agranda el rectángulo de la hoja para decidir si el
    /// mago "está cerca". Sin este margen la hoja parpadearía en el borde:
    /// un paso adentro, un paso afuera, y el jugador peleando contra un
    /// desvanecido que se prende y se apaga.
    ///
    /// Y es lo que hace que se quede translúcida "mientras permanece cerca"
    /// en vez de solo mientras lo tapa exactamente.</summary>
    private const float NearMargin = 36f;

    /// <summary>Lo que tarda en desvanecerse y en volver. Corto, pero no
    /// instantáneo: un panel que cambia de opacidad de un cuadro al otro se
    /// lee como un parpadeo roto.</summary>
    private const float FadeSeconds = 0.18f;

    private CanvasGroup fade;
    private Camera worldCamera;

    /// <summary>Desvanece la hoja mientras el mago le quede debajo.
    ///
    /// ====================== SE MIDE EN PANTALLA, NO EN EL MUNDO ======================
    ///
    /// "Chocar en view" es taparse en la PANTALLA, que no es lo mismo que
    /// estar cerca en el mundo: la hoja está clavada a una esquina y el mago
    /// se mueve con la cámara. Así que se pasa al mago a coordenadas de
    /// pantalla y se pregunta si cae dentro del rectángulo de la hoja,
    /// agrandado por `NearMargin`.
    ///
    /// `RectangleContainsScreenPoint` es lo que hace que esto valga igual con
    /// el Canvas en modo cámara y en modo overlay, y con cualquier escala:
    /// recibe el punto de pantalla y la cámara del Canvas, y resuelve el
    /// resto.
    ///
    /// ====================== Y DEJA DE COMERSE LOS TOQUES ======================
    ///
    /// Desvanecida sigue siendo un rectángulo de interfaz, y la interfaz se
    /// come los clics: en el celular, el toque del mago en esa esquina es el
    /// que dispara el arco (ver `PointerOverUi`). Una hoja casi invisible que
    /// igual se traga el disparo sería peor que una hoja opaca, así que
    /// mientras está desvanecida también deja pasar.</summary>
    private void UpdateFadeUnderPlayer()
    {
        if (root == null || rect == null) return;

        if (fade == null)
        {
            fade = root.GetComponent<CanvasGroup>();
            if (fade == null) fade = root.AddComponent<CanvasGroup>();
        }

        float target = PlayerIsUnder() ? HiddenAlpha : 1f;

        if (!Mathf.Approximately(fade.alpha, target))
        {
            float step = Time.unscaledDeltaTime / Mathf.Max(0.01f, FadeSeconds);
            fade.alpha = Mathf.MoveTowards(fade.alpha, target, step);
        }

        bool traslucida = fade.alpha < 0.9f;
        if (fade.blocksRaycasts == traslucida) fade.blocksRaycasts = !traslucida;
    }

    private bool PlayerIsUnder()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null) return false;

        if (worldCamera == null) worldCamera = Camera.main;
        if (worldCamera == null) return false;

        Vector3 screen = worldCamera.WorldToScreenPoint(player.transform.position);
        if (screen.z < 0f) return false;

        Canvas canvas = root.GetComponentInParent<Canvas>();
        Camera uiCamera = canvas != null
            && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;

        // El margen se aplica agrandando el rectángulo un momento y
        // devolviéndolo: es más barato que convertir el punto a coordenadas
        // locales a mano, y no hace falta que nadie vea la hoja agrandada
        // porque pasa dentro del mismo cuadro, antes de dibujar.
        Vector2 original = rect.sizeDelta;
        rect.sizeDelta = original + Vector2.one * (NearMargin * 2f);

        bool under = RectTransformUtility.RectangleContainsScreenPoint(
            rect, new Vector2(screen.x, screen.y), uiCamera);

        rect.sizeDelta = original;

        return under;
    }

}
