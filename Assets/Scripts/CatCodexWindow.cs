using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El Libro de Asistencia del gato: dos páginas, índice a la izquierda y la
/// entrada abierta a la derecha.
///
/// ====================== REUSA EL LIBRO QUE YA EXISTE ======================
///
/// La tapa, el lomo y las páginas son los mismos dibujos del libro de los
/// desafíos (`BookPageSpriteFactory`), y los colores de tinta son las mismas
/// constantes de `AbilityBookWindow`. Es deliberado: son dos libros del mismo
/// mago, así que tienen que verse hermanos. Lo único propio de este es cómo se
/// reparte el contenido adentro.
///
/// ====================== ÍNDICE A LA IZQUIERDA, TEXTO A LA DERECHA ======================
///
/// Y no una lista larga con todo desplegado. Con seis categorías y una entrada
/// por habilidad, la lista completa sería más larga que la pantalla y el
/// jugador tendría que recordar dónde estaba. Dos páginas resuelven eso igual
/// que lo resuelve un libro de verdad: el índice se queda quieto mientras uno
/// lee.
///
/// ====================== Y NO SE PUEDE PREGUNTAR NADA ======================
///
/// No hay campo de texto en ninguna parte. El jugador elige de una lista
/// cerrada y lee lo que esa entrada dice — que es exactamente lo que el encargo
/// pide cuando aclara que no es un chatbot.
/// </summary>
public class CatCodexWindow : MonoBehaviour
{
    // ====================== EL LIBRO OCUPA LA PANTALLA ======================
    //
    // Pedido (L2-13): "el libro ocupa casi todo el espacio disponible y deja
    // únicamente una preview viva del gameplay real, pequeña pero legible,
    // sin el HUD general detrás. (...) agranda la página/contenedor de
    // contenido, no los márgenes vacíos ni sprites decorativos fuera del
    // libro".
    //
    // Era una ventana fija de 760×440 en el medio de la pantalla. Ahora se
    // estira con el lienzo: no hay un ancho ni un alto escritos en ningún
    // lado, solo los márgenes, así que la página crece sola en cualquier
    // resolución y lo que crece es el papel, no el aire alrededor.

    /// <summary>El canal que se le deja libre a la vista viva, a la
    /// izquierda. Son sus 200 de ancho más su margen de 16 (ver
    /// `PlayerPreviewWindow`) y 16 de aire entre las dos cosas. Escrito acá y
    /// no adivinado: si la vista cambia de tamaño, este número se nota.</summary>
    private const float PreviewColumn = 232f;

    /// <summary>Lo que se deja de aire contra los otros tres bordes.</summary>
    private const float ScreenMargin = 20f;

    /// <summary>La cámara lenta del gameplay mientras se lee.
    ///
    /// NO ES UNA PAUSA, que es lo que hacía antes. El pedido es explícito:
    /// "este modo no pausa el juego: aplica una cámara lenta solo al gameplay
    /// real mediante el propietario/solicitud de escala vigente". Un cuarto
    /// de velocidad deja ver lo que pasa y da tiempo a reaccionar con las
    /// flechas de la vista viva, sin que la ronda quede congelada.</summary>
    private const float SlowMotion = 0.25f;

    private const float CoverPadding = 14f;
    private const float SpineWidth = 16f;
    private const float PageGap = 8f;

    /// <summary>El dorado de la energía: el color del gato y del ícono del
    /// HUD. Es el mismo que el juego ya usa para lo valioso.</summary>
    public static readonly Color Gold = new Color(1f, 0.82f, 0.3f);

    /// <summary>Y el dorado PARA LA PÁGINA, que es otro color.
    ///
    /// ESTO SALIÓ DE MIRAR LA MAQUETA. El dorado de arriba está pensado para
    /// fondo oscuro —el HUD, los carteles de pantalla completa— y sobre el
    /// papel crema de la página casi no se lee: la novedad se marcaba con un
    /// color que el jugador no alcanzaba a distinguir del texto normal, que es
    /// exactamente lo contrario de marcar una novedad.
    ///
    /// Es el mismo ámbar bajado de luminosidad, así que sigue leyéndose como
    /// "esto es de la familia del oro" sin pelearse con el papel. Dos colores
    /// y no uno porque son dos fondos distintos, no por capricho.</summary>
    public static readonly Color GoldOnPage = new Color(0.58f, 0.36f, 0.04f);

    private static CatCodexWindow current;

    public static bool IsOpen { get; private set; }

    private GameObject root;
    private RectTransform indexPage;
    private RectTransform readingPage;

    private CatCodex.Category openCategory = CatCodex.Category.Mecanicas;
    private string openEntryId;


    public static void Toggle()
    {
        if (IsOpen) CloseCurrent();
        else Open();
    }

    /// <summary>Vuelve a dibujar la pagina abierta, si hay una.
    ///
    /// La usa el contenido propio de una entrada cuando cambia algo que esa
    /// misma pagina esta mostrando — hoy, la lista de prioridades de la coneja
    /// (ver `RabbitCodexEntry`). Sin esto, el jugador haria clic para subir
    /// una prioridad y la lista seguiria dibujada como antes.</summary>
    public static void RefreshCurrent()
    {
        if (current != null) current.Refresh();
    }

    public static void CloseCurrent()
    {
        if (current != null) current.Close();
    }

    public static CatCodexWindow Open()
    {
        CloseCurrent();

        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return null;

        GameObject obj = new GameObject("LibroDeAsistencia", typeof(RectTransform));
        obj.transform.SetParent(canvas.transform, false);

        CatCodexWindow window = obj.AddComponent<CatCodexWindow>();
        window.root = obj;
        window.Build();

        current = window;
        IsOpen = true;

        return window;
    }

    /// <summary>Lo abre YA EN una entrada.
    ///
    /// La usa el acceso contextual del HUD para abrir directamente una entrada
    /// conocida. Abrir el libro en el índice y pedirle al jugador que busque
    /// esa entrada sería contestar otra pregunta.</summary>
    public static CatCodexWindow OpenAt(string entryId)
    {
        CatCodexWindow window = Open();
        if (window == null) return null;

        CatCodex.Entry entry = null;
        System.Collections.Generic.List<CatCodex.Entry> all = CatCodex.All;

        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] != null && all[i].Id == entryId) entry = all[i];
        }

        // Si no se conoce todavía, se deja el libro en el índice: mostrar una
        // entrada que el jugador no descubrió rompería la regla del libro.
        if (entry == null || !entry.Known) return window;

        window.openCategory = entry.Category;
        window.openEntryId = entry.Id;
        window.Refresh();

        return window;
    }

    private void Build()
    {
        // CAMARA LENTA, NO PAUSA. Ver `SlowMotion`. Pasa por
        // `GameplayTimeScale` y no por `Time.timeScale` justamente para que
        // se componga con lo que ya hubiera pidiéndole velocidad al juego en
        // vez de pisarlo.
        GameplayTimeScale.RequestMultiplier(this, SlowMotion);

        // El teclado deja de ser del mago: pasa a la ventanita (ver
        // `BookEscortInput`, que es la puerta que `PlayerController` le deja
        // abierta a la vista viva). Así el mago puede esquivar mientras la
        // pelea sigue, despacio, detrás del libro.
        PlayerInputLock.Acquire();

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);

        // La columna de la izquierda es de la vista viva; los otros tres
        // bordes, margen parejo.
        rect.offsetMin = new Vector2(PreviewColumn, ScreenMargin);
        rect.offsetMax = new Vector2(-ScreenMargin, -ScreenMargin);

        Image cover = root.AddComponent<Image>();
        cover.sprite = BookPageSpriteFactory.Cover;

        BuildSpine();

        indexPage = BuildPage("PaginaIndice", -1);
        readingPage = BuildPage("PaginaLectura", 1);

        BuildCloseButton();

        RefreshIndex();
        RefreshReading();

        // ====================== Y EL HUD SE VA ======================
        //
        // VA DESPUES DE ARMAR EL LIBRO Y ANTES DE ABRIR LA VISTA, y el orden
        // no es casual: `GameplayHudHider` apaga lo que encuentra prendido y
        // devuelve exactamente eso. El libro se le pasa como `keep`, y la
        // vista viva nace después, así que nunca entra en la lista — es el
        // mismo orden que usa `AbilityBookWindow.Build` y por eso no hace
        // falta ninguna excepción escrita.
        GameplayHudHider.Hide(root);

        // SIN CLIC EN LA IMAGEN: el clic de la vista existe para pausar un
        // minijuego y volver a la pelea, y acá no hay ningún minijuego
        // corriendo. El pedido lo pide con todas las letras: "no debe
        // reanudar/pausar un minijuego que no se está ejecutando".
        //
        // CON EL PAD DE MOVIMIENTO, en cambio, sí: el mundo sigue andando y
        // el mago tiene que poder correrse.
        PlayerPreviewWindow.Open(null, "Tu mago sigue en la pelea, en cámara lenta.",
            true, false);
    }

    private void BuildSpine()
    {
        GameObject spine = NewUI("Lomo", root.transform);

        RectTransform rect = spine.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(SpineWidth, -CoverPadding * 2f);

        Image image = spine.AddComponent<Image>();
        image.sprite = BookPageSpriteFactory.Spine;
        image.raycastTarget = false;
    }

    /// <summary>Una página del libro.
    ///
    /// NO SE ESPEJA LA IZQUIERDA, a diferencia del libro de los desafíos. Allá
    /// el espejado hace que las dos páginas se vean simétricas, pero acá la
    /// izquierda lleva BOTONES: espejada, el texto de los botones saldría al
    /// revés. Se pierde un detalle de simetría y se gana que el índice se
    /// pueda leer.</summary>
    private RectTransform BuildPage(string name, int side)
    {
        GameObject page = NewUI(name, root.transform);

        // MEDIO LIBRO CADA UNA, estirándose con la tapa. Antes el ancho y el
        // alto se calculaban de las medidas fijas de la ventana; con el libro
        // responsivo ese número no existe más, y anclar al medio es además
        // menos cuenta que hacer.
        bool left = side < 0;
        float gutter = SpineWidth * 0.5f + PageGap;

        RectTransform rect = page.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(left ? 0f : 0.5f, 0f);
        rect.anchorMax = new Vector2(left ? 0.5f : 1f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left ? CoverPadding : gutter, CoverPadding);
        rect.offsetMax = new Vector2(left ? -gutter : -CoverPadding, -CoverPadding);

        Image image = page.AddComponent<Image>();
        image.sprite = BookPageSpriteFactory.Page;

        VerticalLayoutGroup layout = page.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(16, 16, 14, 14);
        layout.spacing = 3f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.childAlignment = TextAnchor.UpperLeft;

        return rect;
    }

    // ==================================================== el índice

    private void RefreshIndex()
    {
        ClearChildren(indexPage);

        Line(indexPage, "ASISTENCIA", 15, FontStyle.Bold, GoldOnPage);
        Line(indexPage, "Lo que vamos sabiendo.", 11, FontStyle.Italic,
            AbilityBookWindow.InkSoft);

        Rule(indexPage);

        foreach (CatCodex.Category category in
            System.Enum.GetValues(typeof(CatCodex.Category)))
        {
            List<CatCodex.Entry> known = CatCodex.KnownIn(category);

            // UNA CATEGORÍA VACÍA NO SE DIBUJA. Mostrarla en gris diría
            // "aquí hay algo que no tienes", que es justo lo que el encargo
            // pide no revelar.
            if (known.Count == 0) continue;

            int news = CatCodex.NewCountIn(category);

            string label = CatCodex.NameOf(category);
            if (news > 0) label += "  (" + news + " nuevo" + (news > 1 ? "s" : "") + ")";

            CatCodex.Category captured = category;

            Button heading = TextButton(indexPage, label, 12, FontStyle.Bold,
                news > 0 ? GoldOnPage : AbilityBookWindow.Heading,
                () => { openCategory = captured; openEntryId = null; Refresh(); });

            if (category != openCategory) continue;

            // La categoría abierta despliega sus entradas debajo.
            for (int i = 0; i < known.Count; i++)
            {
                CatCodex.Entry entry = known[i];

                string title = (entry.IsNew ? "• " : "   ") + entry.Title;

                TextButton(indexPage, title, 11, FontStyle.Normal,
                    entry.IsNew ? GoldOnPage : AbilityBookWindow.Ink,
                    () => { openEntryId = entry.Id; Refresh(); });
            }
        }
    }

    // ==================================================== la lectura

    private void RefreshReading()
    {
        ClearChildren(readingPage);

        CatCodex.Entry entry = FindOpenEntry();

        if (entry == null)
        {
            // EL BANCO VIVE EN LA SECCION DEL CENTRO. Es suyo —del primero,
            // el de la Tierra— y es lo unico de este libro con lo que se
            // puede hacer algo en vez de solo leerlo, asi que ocupa el lugar
            // del "elige algo de la izquierda" cuando esa seccion esta
            // abierta: entrar a la seccion ES entrar al banco.
            if (openCategory == CatCodex.Category.Centros)
            {
                RefreshBank();
                return;
            }

            Line(readingPage, "Elige algo de la izquierda.", 12,
                FontStyle.Italic, AbilityBookWindow.InkSoft);

            Line(readingPage, "Solo está lo que ya viste. Lo demás aparece solo, "
                + "cuando te lo encuentres.", 11, FontStyle.Normal,
                AbilityBookWindow.InkSoft);

            return;
        }

        // LEERLA LA DEJA DE MARCAR COMO NUEVA. Va acá, al dibujarla, y no al
        // hacer clic: así una entrada abierta de verdad cuenta como leída, y
        // una que el jugador rozó con el ratón no.
        CatCodexProgress.MarkRead(entry.Id);

        Line(readingPage, entry.Title, 14, FontStyle.Bold, AbilityBookWindow.Heading);
        Rule(readingPage);

        if (entry.Body != null)
        {
            for (int i = 0; i < entry.Body.Length; i++)
            {
                Line(readingPage, entry.Body[i], 12, FontStyle.Normal,
                    AbilityBookWindow.Ink);
            }
        }

        // Y lo propio de la entrada, si trae algo. Ver `Entry.ExtraContent`.
        if (entry.ExtraContent != null)
        {
            Rule(readingPage);
            entry.ExtraContent(readingPage);
        }

        // EL BOTÓN DE JUGAR, SOLO SI ESTA ENTRADA ES UN DESAFÍO. Abre el libro
        // de los desafíos de verdad —el de dos páginas con su área de juego—
        // en vez de reimplementar nada: ese ya existe y ya sabe mostrar un
        // minijuego.
        if (entry.PlayableGame < 0) return;

        int game = entry.PlayableGame;

        // El códice deja consultar la entrada, pero el primer acceso al reto
        // llega desde el libro físico. Aquí solo se puede rejugar tras vencerlo.
        if (!AbilityBookProgress.IsDone(EnergyCenterBallLibrary.CurrentFloor, game))
        {
            Rule(readingPage);
            Line(readingPage, "Vence este desafío desde su libro para poder rejugarlo.",
                11, FontStyle.Italic, AbilityBookWindow.InkSoft);
            return;
        }

        Rule(readingPage);

        TextButton(readingPage, "▶  JUGAR", 13, FontStyle.Bold, GoldOnPage,
            () => OpenMiniGame(game));
    }

    // ==================================================== el banco

    /// <summary>El banco del Centro de Energia: cuanto tiene guardado, el
    /// boton para cobrarlo, y cuanto se queda de lo que pisa.
    ///
    /// ====================== POR QUE ACA Y NO EN LA TIENDA ======================
    ///
    /// Porque el banco es del Centro, y esta es su seccion. En la tienda
    /// seria una compra mas; aca es una propiedad suya que el jugador
    /// administra, que es lo que el encargo describe.
    ///
    /// ====================== EL PORCENTAJE SE EXPLICA ======================
    ///
    /// "30%" sin contexto se lee como "te quito el 30% de tus monedas", que
    /// es alarmante y falso. El cartel dice exactamente sobre QUE se aplica:
    /// sobre las monedas que el Centro toca al rodar, no sobre lo que el
    /// jugador junta. Por eso el 100% tambien tiene sentido.</summary>
    private void RefreshBank()
    {
        Line(readingPage, "EL BANCO DEL CENTRO", 14, FontStyle.Bold,
            AbilityBookWindow.Heading);
        Rule(readingPage);

        Line(readingPage, "Guardado: " + EnergyCenterBank.Balance, 13,
            FontStyle.Bold, GoldOnPage);

        if (EnergyCenterBank.Balance > 0)
        {
            TextButton(readingPage, "▶  COBRAR TODO", 13, FontStyle.Bold, GoldOnPage,
                () => { EnergyCenterBank.WithdrawAll(); Refresh(); });
        }
        else
        {
            Line(readingPage, "Todavía no tiene nada guardado.", 11,
                FontStyle.Italic, AbilityBookWindow.InkSoft);
        }

        Rule(readingPage);

        Line(readingPage, "Se queda con el " + EnergyCenterBank.AbsorbPercent
            + "% de las monedas que toca", 12, FontStyle.Bold,
            AbilityBookWindow.Ink);

        Line(readingPage, "De las que pisa mientras rueda, no de las que juntas tú. "
            + "Lo que se queda te lo guarda aquí y lo cobras cuando quieras.",
            11, FontStyle.Normal, AbilityBookWindow.InkSoft);

        // De a diez: un selector de uno en uno serian cien clics para
        // cruzar el rango, y la diferencia entre 30 y 31 no existe.
        TextButton(readingPage, "−10", 13, FontStyle.Bold, AbilityBookWindow.Ink,
            () => { EnergyCenterBank.AbsorbPercent -= 10; Refresh(); });

        TextButton(readingPage, "+10", 13, FontStyle.Bold, AbilityBookWindow.Ink,
            () => { EnergyCenterBank.AbsorbPercent += 10; Refresh(); });
    }

    private void OpenMiniGame(int game)
    {
        AbilityBookGameInfo info = BookshelfChallenge.InfoForGame(game);
        if (info.BuildPlayArea == null
            || !AbilityBookProgress.IsDone(EnergyCenterBallLibrary.CurrentFloor, game)) return;

        Close();

        AbilityBookWindow.Open(info);
    }

    private CatCodex.Entry FindOpenEntry()
    {
        if (string.IsNullOrEmpty(openEntryId)) return null;

        List<CatCodex.Entry> all = CatCodex.All;

        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Id != openEntryId) continue;
            if (!all[i].Known) return null;

            return all[i];
        }

        return null;
    }

    private void Refresh()
    {
        RefreshIndex();
        RefreshReading();
    }

    // ==================================================== cerrar

    private void BuildCloseButton()
    {
        GameObject obj = NewUI("Cerrar", root.transform);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-6f, -6f);
        rect.sizeDelta = new Vector2(26f, 26f);

        Image image = obj.AddComponent<Image>();
        image.color = new Color(0.25f, 0.16f, 0.1f, 0.85f);

        Button button = obj.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(Close);

        GameObject labelObj = NewUI("X", obj.transform);

        RectTransform labelRect = labelObj.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        Text text = labelObj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = 14;
        text.fontStyle = FontStyle.Bold;
        text.color = Gold;
        text.alignment = TextAnchor.MiddleCenter;
        text.text = "X";
        text.raycastTarget = false;
    }

    private void Update()
    {
        if (SaveSlotPanel.IsNamingRun) return;

        // LA MISMA TECLA QUE LO ABRIO lo cierra. La lee la ventana y no el
        // botón porque el botón ya no existe mientras esto está abierto: se
        // va con el HUD (ver `Build`). La constante sigue siendo una sola,
        // la de `CatCodexButton`.
        if (Input.GetKeyDown(KeyCode.Escape)
            || Input.GetKeyDown(CatCodexButton.Shortcut)) Close();
    }

    /// <summary>Devuelve el tiempo, el control, el HUD y la vista viva.
    ///
    /// UNA SOLA VEZ, pase lo que pase: la X, Escape, recargar la escena y
    /// `OnDestroy` pasan todos por acá, y el `overlayReleased` garantiza que
    /// el segundo no haga nada. Sin eso, cerrar el libro y que además se
    /// destruyera soltaría dos veces el `PlayerInputLock` —que es un
    /// contador— y el próximo bloqueo de verdad no se sentiría.</summary>
    private void ReleaseOverlay()
    {
        if (overlayReleased) return;
        overlayReleased = true;

        GameplayTimeScale.Release(this);

        // La vista viva y el HUD se devuelven en el orden inverso al que se
        // tomaron: primero se va la que nació última.
        PlayerPreviewWindow.Close();
        GameplayHudHider.Show();

        PlayerInputLock.Release();
    }

    private bool overlayReleased;

    private void Close()
    {
        if (root == null) return;

        ReleaseOverlay();

        if (current == this) current = null;
        IsOpen = false;

        GameObject dying = root;
        root = null;

        Destroy(dying);
    }

    /// <summary>Si la ventana se destruye por cualquier otro camino —recargar
    /// la escena con el libro abierto— ni el juego puede quedarse pausado ni el
    /// control bloqueado. Mismo recaudo que `EnergyDonationDialog`.</summary>
    private void OnDestroy()
    {
        ReleaseOverlay();

        if (root == null) return;

        root = null;

        if (current == this) current = null;
        IsOpen = false;
    }

    // ==================================================== utilería

    private static GameObject NewUI(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        return obj;
    }

    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Destroy(parent.GetChild(i).gameObject);
        }
    }

    /// <summary>PUBLICAS las tres primitivas de dibujo de la pagina
    /// (`Line`, `Rule`, `TextButton`) porque ahora hay entradas que traen su
    /// propio contenido (ver `CatCodex.Entry.ExtraContent`). Si siguieran
    /// privadas, cada entrada que necesitara dibujar algo tendria que
    /// reinventar el renglon del libro — y entonces la pagina dejaria de
    /// verse como una sola cosa.</summary>
    public static Text Line(Transform parent, string content, int size,
        FontStyle style, Color color)
    {
        GameObject obj = NewUI("Linea", parent);

        Text text = obj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.UpperLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.text = content;

        ContentSizeFitter fitter = obj.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        return text;
    }

    /// <summary>Una línea que además es un botón. El índice entero está hecho
    /// de esto: sin imagen de fondo, porque un libro no tiene botones con
    /// marco — tiene renglones en los que se puede hacer clic.</summary>
    public static Button TextButton(Transform parent, string content, int size,
        FontStyle style, Color color, UnityEngine.Events.UnityAction onClick)
    {
        Text text = Line(parent, content, size, style, color);
        text.raycastTarget = true;

        Button button = text.gameObject.AddComponent<Button>();
        button.targetGraphic = text;
        button.onClick.AddListener(onClick);

        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.75f);
        button.colors = colors;

        return button;
    }

    public static void Rule(Transform parent)
    {
        GameObject obj = NewUI("Filete", parent);

        Image image = obj.AddComponent<Image>();
        image.color = new Color(0.45f, 0.35f, 0.25f, 0.45f);
        image.raycastTarget = false;

        LayoutElement size = obj.AddComponent<LayoutElement>();
        size.minHeight = 1f;
        size.preferredHeight = 1f;
    }
}
