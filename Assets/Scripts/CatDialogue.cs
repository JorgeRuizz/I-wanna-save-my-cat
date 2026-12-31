using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// La charla con el gato: una barra chica abajo de la pantalla que **no pausa
/// el juego**.
///
/// POR QUÉ EXISTE, SI YA HABÍA `DialogueBox`. Porque son dos cosas distintas y
/// la primera versión del tutorial las confundió. `DialogueBox` es un cartel
/// modal: para el mundo, te planta un panel en el medio de la pantalla y espera
/// a que lo cierres. Eso está bien para una PREGUNTA —ahí el jugador tiene que
/// decidir y no debería estar esquivando nada— pero usarlo para once líneas
/// seguidas convierte el tutorial en una lista de ventanas que hay que ir
/// cerrando. Y lo que pasa con eso es exactamente lo que pasó: aburre, y el
/// jugador aprende a buscar el botón de saltar antes que a jugar.
///
/// Esto es lo contrario: el jugador **sigue caminando** mientras el gato habla,
/// explorando el techo. La charla ocurre *mientras* juega, no *en vez de*
/// jugar.
///
/// LO ÚNICO QUE SÍ SE BLOQUEA ES DISPARAR, y el arco de apuntado se esconde
/// (ver `PlayerAttack`). El motivo no es técnico: mientras conversan se supone
/// que están a salvo, así que un arco tensado mientras el gato cuenta el lore
/// se contradice con la escena. Y de paso evita que el jugador gaste flechas
/// contra nada.
/// </summary>
public class CatDialogue : MonoBehaviour, IPointerDownHandler
{
    // 112 y no 92: con dos parrafos, la segunda linea se salia por abajo del
    // recuadro. El alto de la franja de texto estaba calculado para una linea y
    // media, y cualquier frase un poco larga la desbordaba.
    /// <summary>Las tres franjas del panel, de arriba a abajo: quien habla, lo
    /// que dice, y la pista. El alto del panel es la suma, y por eso
    /// `PanelHeight` sigue dando los 112 de antes — ahora como MINIMO, porque
    /// el cuerpo crece si el texto no entra (ver `FitToScreen`).</summary>
    private const float BodyTop = 30f;
    private const float BodyMinHeight = 62f;
    private const float HintBand = 20f;
    private const float PanelHeight = BodyTop + BodyMinHeight + HintBand;

    /// <summary>Lo mas ancha que se pone la barra.
    ///
    /// ====================== MAS CHICA, Y SIN CHOCAR ======================
    ///
    /// Pedido: "hay que hacer mas chicas estas ventanas de dialogo que se usan
    /// en tutorial; se encima a la hoja de objetivos y no deberia porque son
    /// diferente cosa, no deben nunca chocar entre si".
    ///
    /// Eran 720 y van a 560. Pero el numero solo NO ALCANZA, y por eso no se
    /// cambio nada mas: la barra va centrada y la hoja de objetivos se apoya a
    /// la derecha, asi que en una ventana angosta cualquier ancho razonable se
    /// le mete debajo igual. El tope es la mitad del arreglo; la otra mitad es
    /// `FitToScreen`, que mide el hueco que queda y se acomoda ahi.</summary>
    private const float PanelMaxWidth = 560f;

    /// <summary>Lo mas angosta que se deja poner, aunque no haya hueco. Por
    /// debajo de esto el texto sale en columna y es peor el remedio.</summary>
    private const float PanelMinWidth = 300f;

    /// <summary>Lo que se deja libre contra los bordes del Canvas y contra la
    /// hoja de objetivos.</summary>
    private const float SideMargin = 24f;
    private const float SheetGap = 10f;

    private const float BottomMargin = 118f;
    private const float PortraitSize = 56f;

    /// <summary>Tiempo mínimo en pantalla antes de aceptar que lo pasen. Sin
    /// esto, un jugador que venía apretando espacio se saltea tres líneas sin
    /// llegar a verlas.</summary>
    private const float MinimumReadTime = 0.45f;

    /// <summary>A cuántas letras por segundo escribe el gato.
    ///
    /// RAPIDO, que es lo que se pidió, y además es lo correcto: la máquina de
    /// escribir acá no está para dosificar la lectura —el jugador lee más
    /// rápido que cualquier velocidad tolerable— está para que la frase LLEGUE
    /// en vez de aparecer. Una línea de ochenta letras tarda poco más de un
    /// segundo: alcanza para que el ojo la vea nacer y no para hacer esperar a
    /// nadie.
    ///
    /// Y el gato está hablando mientras el jugador camina por el techo (ver el
    /// comentario de la clase). Un texto que se escribe se lee como alguien
    /// diciéndolo ahora; uno que aparece entero, como un cartel.</summary>
    private const float CharactersPerSecond = 70f;

    /// <summary>La etiqueta que esconde lo que todavía no se escribió.
    ///
    /// ES EL TRUCO QUE EVITA EL DEFECTO CLASICO DE ESTE EFECTO. Lo obvio sería
    /// ir poniendo `texto.Substring(0, n)`, pero esta barra parte las líneas
    /// sola (`HorizontalWrapMode.Wrap`): con media frase escrita, el ancho es
    /// otro, así que las palabras SALTAN de renglón mientras se escriben. El
    /// párrafo entero tiembla hasta que termina.
    ///
    /// Poniendo igual el texto COMPLETO y pintando de transparente la parte que
    /// falta, el acomodo se calcula una sola vez con la frase final. Las letras
    /// aparecen exactamente donde van a quedarse.</summary>
    private const string HiddenTail = "<color=#00000000>";

    private static CatDialogue current;

    /// <summary>True SOLO mientras hay una línea esperando que la pasen. Lo
    /// mira `PlayerAttack` para no dejar disparar.
    ///
    /// ESTE ERA EL BUG. Antes devolvía `current != null`, o sea que estaba en
    /// true desde la primera línea hasta el final del tutorial — el panel se
    /// crea una vez y se reusa, así que "existe" todo el rato. Resultado: el
    /// jugador NO PODÍA DISPARAR NUNCA. Aparecía el primer enemigo y no había
    /// forma de atacarlo, que es exactamente lo que se reportó.
    ///
    /// Lo que corresponde bloquear es el rato en que hay algo que leer, no el
    /// tutorial entero. Entre línea y línea el jugador pelea.</summary>
    public static bool IsActive => current != null && (current.waiting || current.grace > 0f);

    // ====================== NO TODO LO QUE HABLA FRENA LA PELEA ======================
    //
    // `IsActive` lo consultan dos clases de cosas muy distintas: las que no
    // quieren apilar interfaz encima del cartel (la tienda, el panel de
    // trampas) y las que apagan el control del jugador (`PlayerAttack`,
    // `PlayerMelee`).
    //
    // Para el Gato del tutorial frenar la pelea es correcto: esta explicando
    // algo y hay que leerlo. Pero el Centro de Energia comenta cosas EN
    // MEDIO DEL COMBATE, y ahi cancelar los ataques del jugador no es una
    // pausa narrativa: es morirse mientras lees.
    //
    // De ahi la separacion. Un cartel AMBIENTAL ocupa pantalla pero no toca
    // los controles; el resto sigue comportandose igual que siempre.
    private bool ambient;

    /// <summary>Si el cartel abierto ahora mismo apaga los controles.</summary>
    public static bool BlocksGameplay =>
        IsActive && current != null && !current.ambient;

    /// <summary>Si el cartel todavia esta escribiendose.</summary>
    public static bool IsTypingNow =>
        current != null && current.IsTyping;

    private Text speakerText;
    private Text bodyText;
    private Text hintText;
    private Image portraitImage;

    private Action onAdvance;
    private Action onSkip;
    private float shownFor;
    private bool waiting;

    // ====================== Y A VECES PREGUNTA ======================
    //
    // Pedido: "quiero que el diseño sea el mismo que las ventanas de dialogo
    // que salen al principio del nivel, por ejemplo cuando se explica el
    // nivel y sale un dialogo del centro de energia con su sprite; quiero
    // que ese mismo diseño se mantenga para esta ventana de dialogo con
    // eleccion".
    //
    // La oferta del Gato (ver `CatDebtOffer`) se habia armado como un panel
    // aparte, con su propio fondo y sus propios botones. Era otra ventana
    // mas en un juego que ya tiene una barra para que alguien te hable, y se
    // notaba: misma funcion, otro idioma.
    //
    // Preguntar es una linea normal a la que no se le puede pasar de largo:
    // en vez del "[Espacio] para seguir" aparecen las respuestas, y hasta
    // que no se elija una no se cierra.
    private Action<int> onChosen;
    private GameObject choiceRoot;

    /// <summary>Alto de cada respuesta y el aire entre ellas.</summary>
    private const float ChoiceHeight = 30f;
    private const float ChoiceGap = 8f;

    /// <summary>Si la barra esta esperando una respuesta.</summary>
    public static bool IsAsking => current != null && current.onChosen != null;

    /// <summary>La frase entera, y cuántas de sus letras ya se escribieron. El
    /// `Text` nunca es la fuente de la verdad: siempre se arma desde acá (ver
    /// `ApplyReveal`).</summary>
    private string fullBody = string.Empty;
    private float revealedChars;

    private bool IsTyping
    {
        get { return revealedChars < fullBody.Length; }
    }

    /// <summary>Un instante despues de pasar una linea en el que el disparo
    /// sigue bloqueado.
    ///
    /// Existe por el clic: el mismo clic que pasa la linea llegaria a
    /// `PlayerAttack` en el mismo cuadro —se ejecuta despues— y el jugador
    /// soltaria un flechazo sin querer cada vez que avanza el dialogo. Con la
    /// gracia, ese clic muere aca.</summary>
    private float grace;

    private const float GraceAfterAdvance = 0.12f;

    /// <summary>Muestra una línea. Si ya había una, la reemplaza en el mismo
    /// panel en vez de apilar otro — el panel es un lugar fijo de la pantalla,
    /// no una ventana que nace y muere con cada frase.</summary>
    public static void Show(string speaker, Sprite portrait, string body,
        Action onAdvance)
    {
        Show(speaker, portrait, body, onAdvance, false);
    }

    /// <summary>`ambient` = no apaga los controles del jugador. Ver
    /// `BlocksGameplay`.</summary>
    public static void Show(string speaker, Sprite portrait, string body,
        Action onAdvance, bool ambient)
    {
        if (current == null) current = Build();

        if (current == null)
        {
            onAdvance?.Invoke();
            return;
        }

        // TRADUCE AL ESCRIBIR, no despues. La maquina de escribir reescribe
        // el cuerpo cada cuadro mientras revela (ver `ApplyReveal`), asi que
        // una traduccion aplicada por fuera no sobrevivia ni un cuadro — y
        // por eso el tutorial entero se quedaba en espaniol. Ver
        // `SelfLocalizedText`.
        SelfLocalizedText.Mark(current.speakerText);
        SelfLocalizedText.Mark(current.bodyText);

        current.speakerText.text = GameLanguage.Translate(speaker);

        // Empieza en cero: la línea nueva se escribe, no aparece.
        current.fullBody = GameLanguage.Translate(body ?? string.Empty);
        current.ambient = ambient;
        current.revealedChars = 0f;
        current.ApplyReveal();

        // Una linea nueva cancela la pregunta anterior: la barra es una sola
        // y dos juegos de respuestas encima serian dos preguntas a la vez.
        current.onChosen = null;
        current.ClearChoices();

        current.onAdvance = onAdvance;
        current.shownFor = 0f;
        current.waiting = true;

        if (current.portraitImage != null)
        {
            current.portraitImage.sprite = portrait;
            current.portraitImage.enabled = portrait != null;
        }

        current.gameObject.SetActive(true);
        current.ShowPanel();
    }

    /// <summary>Una línea con respuestas, en la misma barra de siempre.
    ///
    /// ====================== POR QUE PAUSA EL JUEGO ======================
    ///
    /// Las líneas normales no lo hacen: el Centro comenta cosas en medio del
    /// combate y congelar la torre cada vez sería insoportable. Pero una
    /// línea normal se pasa sola apretando una tecla, y ésta NO se puede
    /// pasar: hay que contestarla. Dejar a los goblins caminando mientras el
    /// jugador decide si acepta una deuda es pedirle que elija rápido, que es
    /// lo contrario de lo que una elección necesita.</summary>
    public static void Ask(string speaker, Sprite portrait, string body,
        string[] options, Action<int> onChosen)
    {
        if (options == null || options.Length == 0)
        {
            onChosen?.Invoke(0);
            return;
        }

        Show(speaker, portrait, body, null);

        if (current == null)
        {
            onChosen?.Invoke(0);
            return;
        }

        current.onChosen = onChosen;
        current.BuildChoices(options);

        GameplayTimeScale.RequestPause(current);
    }

    /// <summary>Las respuestas, en fila ARRIBA de la barra.
    ///
    /// Arriba y no adentro: la barra ya tiene sus tres franjas medidas
    /// (retrato, nombre, cuerpo) y meterles una cuarta obligaría a reacomodar
    /// las otras tres solo para las líneas que preguntan. Encima, además,
    /// quedan a la altura donde el ojo ya está leyendo.</summary>
    private void BuildChoices(string[] options)
    {
        ClearChoices();

        choiceRoot = new GameObject("Respuestas", typeof(RectTransform));
        choiceRoot.transform.SetParent(transform, false);

        RectTransform rootRect = (RectTransform)choiceRoot.transform;
        rootRect.anchorMin = new Vector2(0f, 1f);
        rootRect.anchorMax = new Vector2(1f, 1f);
        rootRect.pivot = new Vector2(0.5f, 0f);
        rootRect.offsetMin = new Vector2(0f, 0f);
        rootRect.offsetMax = new Vector2(0f, 0f);
        rootRect.anchoredPosition = new Vector2(0f, ChoiceGap);
        rootRect.sizeDelta = new Vector2(rootRect.sizeDelta.x, ChoiceHeight);

        // ====================== SE REPARTEN EL ANCHO QUE HAYA ======================
        //
        // Antes el ancho de cada boton salia de `PanelMaxWidth`, o sea del TOPE
        // de la barra y no de lo que la barra mide. Daba igual mientras la
        // barra midiera siempre ese tope; desde que se acomoda al hueco que le
        // deja la hoja de objetivos (ver `FitToScreen`), una barra de 452 se
        // habria llenado con botones calculados para 560 — y el ultimo se sale
        // por la derecha.
        //
        // Con anclas no hay cuenta que pueda quedar vieja: cada boton se queda
        // con su franja del ancho REAL, y sigue siendo la suya si la barra
        // cambia de tamanio despues de armados.
        for (int i = 0; i < options.Length; i++)
        {
            int index = i;

            GameObject obj = new GameObject("Respuesta" + i, typeof(RectTransform));
            obj.transform.SetParent(choiceRoot.transform, false);

            RectTransform rect = (RectTransform)obj.transform;
            rect.anchorMin = new Vector2(i / (float)options.Length, 0f);
            rect.anchorMax = new Vector2((i + 1) / (float)options.Length, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(ChoiceGap * 0.5f, 0f);
            rect.offsetMax = new Vector2(-ChoiceGap * 0.5f, 0f);

            Image background = obj.AddComponent<Image>();

            // La primera en verde y las demas en gris: la respuesta que
            // acepta es la que el Gato propone, y el color dice cual es sin
            // que haya que leer las dos para encontrarla.
            background.color = index == 0
                ? new Color(0.17f, 0.33f, 0.21f, 0.95f)
                : new Color(0.2f, 0.21f, 0.25f, 0.95f);

            Button button = obj.AddComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(() => Choose(index));

            GameObject textObj = new GameObject("Texto", typeof(RectTransform));
            textObj.transform.SetParent(obj.transform, false);

            RectTransform textRect = (RectTransform)textObj.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(6f, 0f);
            textRect.offsetMax = new Vector2(-6f, 0f);

            Text text = textObj.AddComponent<Text>();
            text.font = UiFont.Pixel;
            text.fontSize = 13;
            text.color = new Color(0.95f, 0.96f, 1f);
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = options[index];

            SelfLocalizedText.Mark(text);
            text.text = GameLanguage.Translate(options[index]);
        }

        // ESCONDIDAS HASTA QUE TERMINE DE ESCRIBIRSE LA PREGUNTA. Puestas
        // desde el primer cuadro, el jugador apurado elige antes de leer —y
        // la primera respuesta es la que abre una deuda—.
        choiceRoot.SetActive(false);
    }

    private void Choose(int index)
    {
        Action<int> next = onChosen;
        onChosen = null;

        ClearChoices();

        waiting = false;
        grace = GraceAfterAdvance;
        HidePanel();

        GameplayTimeScale.Release(this);

        next?.Invoke(index);
    }

    private void ClearChoices()
    {
        if (choiceRoot == null) return;

        Destroy(choiceRoot);
        choiceRoot = null;
    }

    /// <summary>Pone el boton de saltar, una sola vez para toda la charla.
    ///
    /// VIVE EN LA BARRA Y NO EN CADA LINEA. Antes cada cuadro de dialogo traia
    /// su propio boton; ahora la barra es un lugar fijo de la pantalla, asi que
    /// el boton tambien lo es — esta siempre disponible sin repetirse once
    /// veces. Y sigue estando SIEMPRE, no solo al principio: quien se quiere
    /// saltar una explicacion rara vez lo decide antes de leerla, lo decide a la
    /// mitad.</summary>
    public static void SetSkip(string label, Action onSkip)
    {
        if (current == null) current = Build();
        if (current == null) return;

        current.onSkip = onSkip;
        current.BuildSkipButton(label);
    }

    private void BuildSkipButton(string label)
    {
        const string name = "Saltar";
        if (transform.Find(name) != null) return;

        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(transform, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-10f, -8f);
        rect.sizeDelta = new Vector2(126f, 22f);

        Image background = obj.AddComponent<Image>();
        background.color = new Color(0.18f, 0.19f, 0.23f, 0.9f);

        Button button = obj.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(() => onSkip?.Invoke());

        GameObject textObj = new GameObject("Texto", typeof(RectTransform));
        textObj.transform.SetParent(obj.transform, false);

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        Text text = textObj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = 12;
        text.color = new Color(0.78f, 0.8f, 0.86f);
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.text = label;
    }

    /// <summary>Cierra la charla. La llama el tutorial al terminar.</summary>
    public static void Close()
    {
        if (current == null) return;

        Destroy(current.gameObject);
        current = null;
    }

    /// <summary>Red de seguridad: si la barra muere con una pregunta abierta
    /// —recargar la escena en medio de una— el juego NO puede quedarse
    /// pausado para siempre. Es el mismo seguro que lleva `DialogueBox`.</summary>
    private void OnDestroy()
    {
        GameplayTimeScale.Release(this);

        if (current == this) current = null;
    }

    private static CatDialogue Build()
    {
        // Fuera del cristal roto, igual que los carteles: este Canvas se
        // compone despues de la camara, asi que el post-proceso del espejo
        // no lo deforma. Ver `TopmostCanvas.Order.Banner`.
        Canvas canvasComp = TopmostCanvas.GetMatchingGameCanvas(
            "CanvasCarteles", TopmostCanvas.Order.Banner);
        GameObject canvas = canvasComp != null ? canvasComp.gameObject : null;
        if (canvas == null) return null;

        GameObject root = new GameObject("CharlaDelGato", typeof(RectTransform));
        root.transform.SetParent(canvas.transform, false);

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, BottomMargin);
        rect.sizeDelta = new Vector2(PanelMaxWidth, PanelHeight);

        Image background = root.AddComponent<Image>();
        background.color = new Color(0.04f, 0.04f, 0.07f, 0.82f);
        background.raycastTarget = true;

        CatDialogue dialogue = root.AddComponent<CatDialogue>();

        // Las tres franjas se miden DESDE ARRIBA, con dos numeros claros: a
        // que altura empieza cada una y cuanto mide. La version anterior pasaba
        // un offsetMin y un offsetMax y los mezclaba al asignarlos, y el
        // resultado era que el cuerpo y la pista quedaban con ALTURA NEGATIVA:
        // el borde de abajo por encima del de arriba. Por eso en pantalla se
        // veia el nombre del que hablaba y debajo nada — el texto estaba, pero
        // en un rectangulo imposible de dibujar.
        dialogue.portraitImage = BuildPortrait(root.transform);

        dialogue.speakerText = BuildText(root.transform, "Quien", 15, FontStyle.Bold,
            new Color(1f, 0.86f, 0.35f), top: 8f, height: 20f);

        dialogue.bodyText = BuildText(root.transform, "Texto", 15, FontStyle.Normal,
            new Color(0.92f, 0.93f, 0.97f), top: BodyTop, height: BodyMinHeight);

        // Interlineado apretado. El de Unity (1) deja un hueco pensado para
        // parrafos de texto corrido; en una barra de dos renglones ese hueco se
        // ve como si las frases no tuvieran nada que ver entre si.
        dialogue.bodyText.lineSpacing = 0.88f;

        dialogue.hintText = BuildText(root.transform, "Pista", 12, FontStyle.Italic,
            new Color(0.65f, 0.68f, 0.75f), top: PanelHeight - HintBand, height: HintBand - 2f);

        dialogue.hintText.alignment = TextAnchor.LowerRight;
        dialogue.hintText.text = "[Espacio] para seguir";

        return dialogue;
    }

    private static Image BuildPortrait(Transform parent)
    {
        GameObject obj = new GameObject("Retrato", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(12f, 0f);
        rect.sizeDelta = new Vector2(PortraitSize, PortraitSize);

        Image image = obj.AddComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;

        return image;
    }

    /// <summary>Una franja de texto dentro del panel.
    ///
    /// `top` es a cuantos pixeles del borde de arriba del panel empieza, y
    /// `height` cuanto mide hacia abajo. Dos numeros que se leen solos, en vez
    /// de los cuatro offsets de un RectTransform, que es donde se me fue la mano
    /// la primera vez y salieron rectangulos de altura negativa.</summary>
    private static Text BuildText(Transform parent, string name, int size, FontStyle style,
        Color color, float top, float height)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);

        // Izquierda: despues del retrato. Derecha: un margen chico.
        rect.offsetMin = new Vector2(PortraitSize + 22f, -(top + height));
        rect.offsetMax = new Vector2(-14f, -top);

        Text text = obj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.UpperLeft;
        // Explícito y no por omisión: el efecto de máquina de escribir se apoya
        // en una etiqueta de color para esconder lo que falta (ver
        // `HiddenTail`). Si esto quedara apagado, el jugador leería la etiqueta.
        text.supportRichText = true;

        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;

        return text;
    }

    /// <summary>Esconde el panel sin destruirlo. El panel es un lugar fijo de
    /// la pantalla que se reusa línea a línea, así que entre una y otra se
    /// apaga en vez de quedarse con la frase anterior puesta — un cartel que se
    /// queda es un cartel que el jugador deja de leer.</summary>
    /// <summary>Vuelca al `Text` la frase con la cola todavía sin escribir
    /// pintada de transparente. Ver `HiddenTail` para por qué no es un
    /// `Substring` a secas.</summary>
    private void ApplyReveal()
    {
        if (bodyText == null) return;

        int shown = Mathf.Clamp(Mathf.FloorToInt(revealedChars), 0, fullBody.Length);

        bodyText.text = shown >= fullBody.Length
            ? fullBody
            : fullBody.Substring(0, shown) + HiddenTail + fullBody.Substring(shown) + "</color>";
    }

    private void HidePanel()
    {
        fullBody = string.Empty;
        revealedChars = 0f;

        if (bodyText != null) bodyText.text = "";
        if (speakerText != null) speakerText.text = "";
        if (hintText != null) hintText.enabled = false;
        if (portraitImage != null) portraitImage.enabled = false;

        Image background = GetComponent<Image>();
        if (background != null) background.enabled = false;

        Transform skip = transform.Find("Saltar");
        if (skip != null) skip.gameObject.SetActive(false);
    }

    private GameObject menuPanel;
    private GameObject shopPanel;
    private CanvasGroup fader;
    private bool panelsResolved;

    /// <summary>Con el menu o la Tienda abiertos, la barra de charla se
    /// esconde.
    ///
    /// Los dos ocupan el centro de la pantalla y la barra vive abajo del todo,
    /// asi que se encimaban: el jugador abria la pausa y le quedaba el gato
    /// hablando por encima del menu. Dos interfaces discutiendo por el mismo
    /// pixel siempre se lee como un error, aunque las dos esten bien.
    ///
    /// Se BAJA EL ALPHA en vez de apagar el objeto. Apagarlo pararia su propio
    /// `Update`, que es el que vigila esto, y la barra no podria volver nunca
    /// — quedaria escondida para siempre despues de la primera pausa. Con el
    /// alpha el componente sigue vivo y mirando.
    ///
    /// Tampoco se toca `waiting`: la linea sigue pendiente mientras el menu
    /// esta abierto y vuelve tal cual al cerrarlo. La pausa no hace avanzar el
    /// tutorial.</summary>
    private void UpdatePauseVisibility()
    {
        if (!panelsResolved)
        {
            // Una sola vez: `UiFind` recorre el Canvas entero, y esto corre
            // todos los cuadros.
            menuPanel = UiFind.InCanvas("MenuPanel");
            shopPanel = UiFind.InCanvas("ShopPanel");
            panelsResolved = true;
        }

        if (fader == null)
        {
            fader = GetComponent<CanvasGroup>();
            if (fader == null) fader = gameObject.AddComponent<CanvasGroup>();
        }

        bool paused = UiFind.AnyPanelOpen(menuPanel, shopPanel);

        fader.alpha = paused ? 0f : 1f;
        fader.blocksRaycasts = !paused;
    }

    private void ShowPanel()
    {
        if (hintText != null) hintText.enabled = true;

        Image background = GetComponent<Image>();
        if (background != null) background.enabled = true;

        Transform skip = transform.Find("Saltar");
        if (skip != null) skip.gameObject.SetActive(true);
    }

    /// <summary>Acomoda la barra en el hueco que de verdad hay.
    ///
    /// ====================== POR QUE SE MIDE CADA CUADRO ======================
    ///
    /// Porque el hueco cambia solo: la hoja de objetivos crece y se encoge con
    /// la cantidad de objetivos, el jugador la puede plegar de un clic, y la
    /// ventana se puede redimensionar en pleno dialogo. Un ancho calculado una
    /// vez al construir seria correcto hasta el primer objetivo cumplido.
    ///
    /// Es barato: tres restas y dos comparaciones, y no se escribe nada si no
    /// cambio nada.
    ///
    /// ====================== Y POR QUE TAMBIEN CRECE DE ALTO ======================
    ///
    /// Una barra mas angosta parte el mismo texto en mas renglones. Con el alto
    /// clavado en 112, achicarla de ancho no habria hecho dialogos mas chicos:
    /// habria hecho dialogos con la ultima linea cortada. El alto sale del
    /// texto que hay que mostrar, con los 112 de siempre como piso.</summary>
    private void FitToScreen()
    {
        RectTransform canvasRect = transform.parent as RectTransform;
        if (canvasRect == null) return;

        RectTransform panel = (RectTransform)transform;

        float half = canvasRect.rect.width * 0.5f;
        if (half <= 0f) return;

        float left = -half + SideMargin;
        float right = half - SideMargin;

        // LA HOJA DE OBJETIVOS SE RESPETA, PERO SOLO SI ESTORBA. Se apoya abajo
        // a la derecha igual que esta barra, asi que casi siempre estorba — pero
        // plegada no llega ni a la altura de la barra, y ahi no hay por que
        // achicarse. Ver `LevelObjectivesPanel.WidthFromRight`.
        float sheetWidth = LevelObjectivesPanel.WidthFromRight;
        if (sheetWidth > 0f && LevelObjectivesPanel.TopFromBottom > BottomMargin)
            right = Mathf.Min(right, half - sheetWidth - SheetGap);

        float room = right - left;
        float width = Mathf.Clamp(room, PanelMinWidth, PanelMaxWidth);

        // Centrada en el hueco. El `Max` es para el caso sin salida —hueco mas
        // chico que el minimo—: ahi la barra se apoya contra el borde izquierdo
        // y se mete debajo de la hoja, que sigue siendo mejor que salirse de la
        // pantalla por la izquierda.
        float x = Mathf.Max((left + right) * 0.5f, left + width * 0.5f);

        // El ancho PRIMERO: `preferredHeight` mide sobre el ancho que el texto
        // tiene puesto en este momento, asi que preguntarle antes de aplicarlo
        // daria el alto del ancho viejo.
        if (!Mathf.Approximately(panel.sizeDelta.x, width))
            panel.sizeDelta = new Vector2(width, panel.sizeDelta.y);

        float needed = bodyText != null ? bodyText.preferredHeight : 0f;
        float height = BodyTop + Mathf.Max(BodyMinHeight, needed) + HintBand;

        Vector2 size = new Vector2(width, height);
        if (panel.sizeDelta != size) panel.sizeDelta = size;

        Vector2 home = new Vector2(x, BottomMargin);
        if (panel.anchoredPosition != home) panel.anchoredPosition = home;

        if (bodyText != null)
            SetBand(bodyText.rectTransform, BodyTop, height - BodyTop - HintBand);
        if (hintText != null)
            SetBand(hintText.rectTransform, height - HintBand, HintBand - 2f);
    }

    /// <summary>Mueve una de las franjas de texto sin tocar sus margenes
    /// laterales, que son los que dejan sitio al retrato.</summary>
    private static void SetBand(RectTransform band, float top, float height)
    {
        Vector2 min = new Vector2(band.offsetMin.x, -(top + height));
        Vector2 max = new Vector2(band.offsetMax.x, -top);

        if (band.offsetMin != min) band.offsetMin = min;
        if (band.offsetMax != max) band.offsetMax = max;
    }

    private void Update()
    {
        UpdatePauseVisibility();
        FitToScreen();

        if (grace > 0f) grace -= Time.unscaledDeltaTime;

        if (!waiting) return;

        // Tiempo SIN ESCALAR: la tienda y el cartel de la pregunta ponen
        // `Time.timeScale` en 0, y con tiempo escalado esta barra se quedaria
        // congelada sin poder avanzar nunca si alguna de las dos llegara a
        // abrirse encima.
        shownFor += Time.unscaledDeltaTime;

        if (IsTyping)
        {
            revealedChars = Mathf.Min(fullBody.Length,
                revealedChars + CharactersPerSecond * Time.unscaledDeltaTime);

            ApplyReveal();
        }

        if (SaveSlotPanel.IsNamingRun) return;

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.E))
            Advance();

        if (onChosen != null && !IsTyping && choiceRoot != null && !choiceRoot.activeSelf)
        {
            choiceRoot.SetActive(true);
            if (hintText != null) hintText.text = "Elige una respuesta";
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left ||
            !waiting || SaveSlotPanel.IsNamingRun) return;

        // El panel puede desaparecer en este mismo cuadro. El arco debe
        // clasificar el clic mientras aún está debajo del puntero.
        PlayerPointer.CaptureBeforeUiChanges();
        Advance();
    }

    private void Advance()
    {
        if (IsTyping)
        {
            revealedChars = fullBody.Length;
            ApplyReveal();
            return;
        }

        if (onChosen != null || shownFor < MinimumReadTime) return;

        Action next = onAdvance;
        onAdvance = null;

        // Deja de bloquear ANTES de llamar a lo que sigue: si el paso siguiente
        // muestra otra línea, esa la vuelve a poner en true enseguida; y si no
        // muestra nada, el jugador recupera el disparo en el mismo cuadro.
        waiting = false;
        grace = GraceAfterAdvance;
        HidePanel();

        next?.Invoke();
    }
}
