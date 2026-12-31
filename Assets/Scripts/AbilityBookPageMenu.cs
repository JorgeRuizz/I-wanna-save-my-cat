using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Un cartel con botones dibujado sobre la página del libro. Lo usan los tres
/// momentos en que un desafío de librero deja de jugarse y hay que decidir
/// algo: elegir dificultad, la pausa y el Game Over.
///
/// UNA CLASE Y TRES LLAMADORES, Y NO TRES CLASES. Los tres carteles comparten
/// absolutamente toda la chapa —el pergamino de fondo, la rúbrica del título,
/// la tinta, las reglas, los botones, el centrado— y se diferencian en el
/// texto y en qué pasa al apretar. Con una clase por cartel, arreglar el color
/// de un botón sería arreglarlo en tres lados y olvidarse de uno.
///
/// EL CARTEL NO SABE QUÉ ESTÁ MOSTRANDO. Recibe un título, unas líneas y una
/// lista de opciones con su acción adentro; no sabe qué es una dificultad ni
/// qué es una pausa. Es la misma idea con la que `AbilityBookGameInfo` deja
/// que la ventana del libro dibuje minijuegos que no conoce.
///
/// EL FONDO ES OPACO Y HACE FALTA. Al pausar o al perder, la película del
/// minijuego todavía se dibuja un cuadro más —`Destroy` de Unity recién se
/// cumple al final del cuadro— así que sin fondo el cartel saldría escrito
/// encima del mapa que acaba de irse.
///
/// NO PAUSA EL JUEGO, como todo el resto del libro (ver `AbilityBookWindow`,
/// que explica por qué esta ventana es la única del proyecto que no toca
/// `Time.timeScale`). Lo que está detenido es el DESAFÍO, no la partida:
/// afuera la ronda sigue y los goblins siguen pegando mientras el jugador lee.
///
/// SE DIBUJA SOBRE EL PERGAMINO, así que usa la tinta y la rúbrica del libro y
/// no los colores de los carteles del juego — ver `AbilityBookWindow.Heading`,
/// que explica por qué el dorado no se puede leer sobre papel claro.
/// </summary>
public class AbilityBookPageMenu : MonoBehaviour
{
    /// <summary>Un botón del cartel.</summary>
    public class Option
    {
        public string Label;
        public Sprite Emblem;
        public Color Color;
        public System.Action Action;

        /// <summary>Si está bloqueada: se dibuja con candado, apagada, y al
        /// apretarla NO pasa nada salvo que diga por qué.
        ///
        /// ====================== POR QUÉ HIZO FALTA ESTO ======================
        ///
        /// Antes, una opción que no se podía usar se armaba con `Action = null`
        /// — y eso era peor que no ofrecerla. `Run` descarta el cartel ANTES de
        /// ejecutar la acción (ver su comentario, y es correcto que lo haga),
        /// así que apretar una opción sin acción cerraba el menú y no pasaba
        /// nada. El jugador apretaba "ENERGÍA 450", se le cerraba el cartel, y
        /// no tenía forma de saber si había comprado algo, si se había roto, o
        /// si le faltaba plata.
        ///
        /// Bloqueada de verdad, el cartel se queda abierto y escribe el motivo.
        /// No se puede confundir con "funcionó".</summary>
        public bool Locked;

        /// <summary>Lo que se escribe al apretarla estando bloqueada. Dice qué
        /// FALTA, no "no se puede": lo segundo lo acaba de ver el jugador
        /// solo.</summary>
        public string LockedNote;
    }

    /// <summary>Verde de "seguí adelante" y marrón de "elegí otra cosa". Los
    /// mismos dos papeles en los tres carteles, para que el jugador no tenga
    /// que leer para saber cuál es la opción principal.</summary>
    public static readonly Color GoColor = new Color(0.22f, 0.42f, 0.28f, 0.92f);
    public static readonly Color SideColor = new Color(0.40f, 0.30f, 0.20f, 0.92f);

    /// <summary>El cartel abierto, si hay uno. Sirve para no apilar dos.</summary>
    private static AbilityBookPageMenu current;

    /// <summary>Cierra el cartel que esté puesto. Lo usa quien va a dibujar
    /// otra cosa en la misma página.</summary>
    public static void CloseCurrent()
    {
        if (current != null) current.Dismiss();
    }

    public static AbilityBookPageMenu Show(RectTransform page, string title,
        string[] lines, Option[] options)
    {
        return Show(page, title, lines, options, null);
    }

    /// <summary>Igual, pero avisando cuando el cartel se va.
    ///
    /// EXISTE PARA LA PAUSA. Quien abre un cartel sobre el minijuego lo congela
    /// mientras dure, y tiene que descongelarlo pase lo que pase — se apriete
    /// el botón que se apriete, o lo tape otro cartel. Un aviso en el único
    /// lugar por el que salen TODOS los cierres (`Dismiss`) es la forma de que
    /// no quede ningún camino sin descongelar; una llamada a mano en cada
    /// opción sería una lista que alguien va a olvidar completar.</summary>
    public static AbilityBookPageMenu Show(RectTransform page, string title,
        string[] lines, Option[] options, System.Action onClosed)
    {
        if (page == null) return null;

        CloseCurrent();

        GameObject host = new GameObject("CartelDelLibro", typeof(RectTransform));
        host.transform.SetParent(page, false);

        AbilityBookPageMenu menu = host.AddComponent<AbilityBookPageMenu>();
        menu.onClosed = onClosed;
        menu.Build(title, lines, options);

        current = menu;

        return menu;
    }

    private System.Action onClosed;
    private bool closed;
    private Text noteLabel;
    private bool dungeonBinding;
    private bool bridge, circuit;

    private void OnDestroy()
    {
        if (current == this) current = null;

        // Y SI LA PÁGINA SE LLEVA EL CARTEL POR DELANTE, el aviso sale igual.
        // Cerrar el libro o recargar la escena destruye esta jerarquía sin
        // pasar por `Dismiss`, y sin esto el minijuego quedaría congelado para
        // siempre. La bandera de `Dismiss` evita que salga dos veces.
        if (closed) return;

        closed = true;

        System.Action callback = onClosed;
        onClosed = null;

        if (callback != null) callback();
    }

    // ================================================================ armado

    private void Build(string title, string[] lines, Option[] options)
    {
        Stretch(GetComponent<RectTransform>());

        // El mismo pergamino de la página, no un velo gris: el minijuego se
        // fue y lo que queda es la hoja del libro.
        Image sheet = gameObject.AddComponent<Image>();
        AbilityBookWindow window = GetComponentInParent<AbilityBookWindow>();
        dungeonBinding = window != null && window.HasDungeonBinding;
        bridge = window != null && window.IsAshBridge;
        circuit = window != null && window.IsCircuit;
        sheet.sprite = circuit ? BalanceBookArt.CircuitSky : bridge ? BalanceBookArt.BridgeSky :
            dungeonBinding ? BalanceBookArt.Sky : BookPageSpriteFactory.Page;
        sheet.color = Color.white;

        GameObject column = NewUI("Columna", transform);

        RectTransform rect = column.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(20f, 20f);
        rect.offsetMax = new Vector2(-20f, -20f);

        VerticalLayoutGroup layout = column.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 7f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.childAlignment = TextAnchor.MiddleCenter;

        Line(column.transform, title, dungeonBinding ? 19 : 16, FontStyle.Bold,
            dungeonBinding ? MedievalMenuArt.Gold : AbilityBookWindow.Heading);
        Rule(column.transform);

        if (lines != null)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                if (string.IsNullOrEmpty(lines[i])) continue;

                Line(column.transform, lines[i], dungeonBinding ? 13 : 12, FontStyle.Normal,
                    dungeonBinding ? MedievalMenuArt.Text : AbilityBookWindow.Ink);
            }

            if (lines.Length > 0) Rule(column.transform);
        }

        if (options == null) return;

        for (int i = 0; i < options.Length; i++)
        {
            BuildOption(column.transform, options[i]);
        }

        // El renglón donde se escribe por qué una opción bloqueada no se puede
        // usar. Nace vacío: un cartel que avisa de algo que todavía no pasó
        // enseña a no leerlo.
        noteLabel = Line(column.transform, "", 12, FontStyle.Bold,
            dungeonBinding ? MedievalMenuArt.Danger : new Color(0.62f, 0.24f, 0.18f));
    }

    private void BuildOption(Transform parent, Option option)
    {
        if (option == null) return;

        GameObject obj = NewUI("Opcion", parent);

        bool play = !option.Locked && (option.Label == "REANUDAR"
            || (option.Emblem != null && option.Emblem == PauseMenuGlyphs.Play));
        LayoutElement element = obj.AddComponent<LayoutElement>();
        element.minHeight = 28f;
        element.preferredHeight = (play || dungeonBinding) ? 40f : 28f;

        Image background = obj.AddComponent<Image>();

        // BLOQUEADA SE VE BLOQUEADA, y eso es la mitad del arreglo: un botón
        // apagado se lee antes de apretarlo. El aviso escrito es para quien lo
        // apretó igual.
        background.color = option.Locked
            ? LockedColor
            : (option.Color.a > 0f ? option.Color : GoColor);

        // LA ACCIÓN SE COPIA A UNA LOCAL ANTES DE ENGANCHARLA. Sin esto, el
        // cierre se quedaría con la variable del bucle y los tres botones
        // harían lo mismo — el clásico de las listas de botones armadas en un
        // `for`.
        if (play)
        {
            MedievalMenuArt.Style(background, MedievalMenuArt.ShopOffer, Color.white);
            background.pixelsPerUnitMultiplier = 1.5f;
            ScreenBannerFactory.AddEmblem(obj.transform, MedievalMenuArt.PlayRune, 24f);
        }
        else if (dungeonBinding)
        {
            ScreenBannerFactory.StyleButton(background, background.color, option.Locked);
            background.pixelsPerUnitMultiplier = 1.25f;
            if (!option.Locked)
                ScreenBannerFactory.AddEmblem(obj.transform, option.Emblem ?? (circuit ? CircuitBookArt.Amber : bridge ? BalanceBookArt.Sapphire : BalanceBookArt.Clasp), 20f);
        }

        System.Action action = option.Action;
        bool locked = option.Locked;
        string note = option.LockedNote;

        Button button = obj.AddComponent<Button>();
        button.targetGraphic = background;

        // OJO CON EL ORDEN DE ESTE `if`: va acá y no adentro de `Run`. Una
        // opción bloqueada no tiene que pasar por `Run` en absoluto, porque lo
        // primero que `Run` hace es descartar el cartel — y el cartel es
        // justamente lo que tiene que quedarse para mostrar el motivo.
        button.onClick.AddListener(() =>
        {
            if (locked) ShowNote(note);
            else Run(action);
        });

        GameObject labelObj = NewUI("Texto", obj.transform);
        Stretch(labelObj.GetComponent<RectTransform>());

        Text label = labelObj.AddComponent<Text>();
        label.font = UiFont.Pixel;
        label.fontSize = 13;
        label.fontStyle = FontStyle.Bold;
        label.color = option.Locked ? new Color(0.78f, 0.76f, 0.72f) : new Color(0.95f, 0.96f, 0.94f);
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        if (play || dungeonBinding)
        {
            label.rectTransform.offsetMin = new Vector2(39f, 3f);
            label.rectTransform.offsetMax = new Vector2(-39f, -3f);
            label.color = option.Locked ? MedievalMenuArt.Muted : MedievalMenuArt.Text;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 10;
            label.resizeTextMaxSize = label.fontSize = 14;
        }
        label.text = option.Label;

        if (!option.Locked) return;

        BuildPadlock(obj.transform);
    }

    /// <summary>Gris apagado para lo que no se puede usar. Ni verde ni marrón:
    /// los dos significan "esto es una opción".</summary>
    private static readonly Color LockedColor = new Color(0.30f, 0.29f, 0.27f, 0.92f);

    /// <summary>El candadito, pegado al borde izquierdo del botón.
    ///
    /// Se reusa `PadlockSpriteFactory`, el mismo candado de las puertas de la
    /// torre y del menú — el jugador ya sabe qué significa sin leer nada, que
    /// es exactamente lo que se quiere de un ícono.</summary>
    private void BuildPadlock(Transform parent)
    {
        GameObject obj = NewUI("Candado", parent);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(8f, 0f);
        rect.sizeDelta = new Vector2(16f, 16f);

        Image icon = obj.AddComponent<Image>();
        icon.sprite = PadlockSpriteFactory.BuildLocked(new Color(0.82f, 0.80f, 0.76f));
        icon.raycastTarget = false;
    }

    /// <summary>Escribe el motivo sin cerrar el cartel.</summary>
    private void ShowNote(string note)
    {
        if (noteLabel == null) return;

        noteLabel.text = string.IsNullOrEmpty(note) ? "Todavía no puedes usar esto." : note;
    }

    /// <summary>Aprieta un botón: primero se va el cartel, después pasa lo que
    /// tenga que pasar.
    ///
    /// EL ORDEN IMPORTA Y NO ES OBVIO. Lo que hace casi toda acción es volver a
    /// armar el minijuego colgando su vista de ESTA misma página; con el cartel
    /// todavía puesto, la película quedaría dibujada abajo y el jugador vería
    /// una hoja en blanco con botones encima de un desafío que ya arrancó.</summary>
    private void Run(System.Action action)
    {
        Dismiss();

        if (action != null) action();
    }

    private void Dismiss()
    {
        if (current == this) current = null;

        // EL AVISO SALE UNA SOLA VEZ. `Dismiss` se puede llamar dos veces —
        // apretar un botón descarta, y el `OnDestroy` del mismo cuadro podría
        // volver a pasar por acá. Descongelar dos veces un minijuego que se
        // congeló una sola dejaría la cuenta en negativo.
        if (!closed)
        {
            closed = true;

            System.Action callback = onClosed;
            onClosed = null;

            if (callback != null) callback();
        }

        // `DestroyImmediate` no: en tiempo de juego es justamente lo que Unity
        // pide no usar. Lo que se hace es desactivar el objeto ahora —así deja
        // de dibujarse y de recibir clics en este mismo cuadro— y destruirlo
        // como corresponde.
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    // ============================================================= utilería

    private static GameObject NewUI(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        return obj;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    /// <summary>Devuelve el `Text` que acaba de crear: el renglon de aviso de
    /// las opciones bloqueadas hay que poder escribirlo despues.</summary>
    private static Text Line(Transform parent, string content, int size, FontStyle style,
        Color color)
    {
        GameObject obj = NewUI("Linea", parent);

        Text text = obj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.text = content;

        ContentSizeFitter fitter = obj.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        return text;
    }

    /// <summary>Una línea fina de tinta, para separar bloques. Es lo que hace
    /// que el cartel se lea como una página y no como una lista.</summary>
    private void Rule(Transform parent)
    {
        GameObject obj = NewUI("Regla", parent);

        LayoutElement element = obj.AddComponent<LayoutElement>();
        element.minHeight = 2f;
        element.preferredHeight = 2f;

        Image image = obj.AddComponent<Image>();
        if (dungeonBinding)
        {
            element.minHeight = element.preferredHeight = 10f;
            image.sprite = BalanceBookArt.Rule;
            image.preserveAspect = true;
        }
        else image.color = new Color(AbilityBookWindow.InkSoft.r, AbilityBookWindow.InkSoft.g,
            AbilityBookWindow.InkSoft.b, 0.45f);
        image.raycastTarget = false;
    }
}
