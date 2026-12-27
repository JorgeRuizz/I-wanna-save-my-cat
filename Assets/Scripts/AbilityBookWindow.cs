using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El libro antiguo abierto donde se juegan los minijuegos de los libreros:
/// página izquierda para jugar, página derecha para leer.
///
/// NO PAUSA EL JUEGO, y es la decisión que manda sobre todo lo demás. El
/// minijuego ocurre MIENTRAS la ronda sigue corriendo, así que esta ventana no
/// toca `Time.timeScale` ni una vez. Eso la separa de los otros paneles del
/// proyecto —el de pausa, el de partidas, el de dificultad, la mesa de los
/// Dados— que son todos modales y congelan el mundo. De ahí salen tres reglas
/// que hay que respetar al sumarle cosas:
///
/// 1. **No hay velo que tape la pantalla.** Un panel modal oscurece todo
///    detrás suyo para decir "esto es lo único que importa ahora". Acá lo de
///    atrás sí importa: te pueden estar mordiendo.
/// 2. **Ocupa poco y queda centrada.** 760x440 sobre un lienzo de 1280x720 es
///    poco más de la mitad, así que queda juego visible alrededor.
/// 3. **Cerrar no restaura nada.** Como no apagó ni pausó nada, cerrar es
///    destruir el objeto y listo. No puede dejar un estado trabado porque
///    nunca tomó ninguno.
///
/// EL ESTILO SALE DEL JUEGO, NO DE LA NADA. La tipografía es `UiFont.Pixel`
/// (la misma del resto de la interfaz armada por código), los íconos de las
/// habilidades salen de `AbilityIconRegistry` —los mismos que el jugador ya ve
/// en la tienda y en el HUD— y el dorado de los títulos es el mismo
/// `ScreenBannerFactory.HeadlineColor` de los carteles. Lo único nuevo es el
/// pergamino y la tapa de cuero, que no existían (ver
/// `BookPageSpriteFactory`).
///
/// LA MISMA VENTANA PARA LOS TRES MINIJUEGOS DEL PISO 1 Y PARA LOS QUE VENGAN.
/// La ventana no sabe qué minijuego está mostrando: recibe una ficha
/// (`AbilityBookGameInfo`) y la dibuja. Cuando un minijuego quiera armar lo
/// suyo, llena `BuildPlayArea` y recibe el rectángulo de la página izquierda
/// ya medido. En esta etapa esa ficha viene sin minijuego y el área se dibuja
/// vacía — que es exactamente lo que permite aprobar la ventana antes de que
/// exista uno.
/// </summary>
public class AbilityBookWindow : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    internal bool IsAshBridge => info != null && info.GameIndex == 1;
    internal bool IsCircuit => info != null && info.GameIndex == 2;
    internal bool HasDungeonBinding => info != null && (info.GameIndex == 0 || IsAshBridge || IsCircuit);
    public bool IsInformationalOnly => info != null && info.IsInformationalOnly;
    public bool HasPlayableChallenge => info != null && !info.IsProvisional
        && info.BuildPlayArea != null;

    /// <summary>El libro abierto, para que el minijuego pueda escribir en sus
    /// huecos (intentos, resultado, recompensa) sin tener que recibir una
    /// referencia por parámetro y arrastrarla por media jerarquía.</summary>
    public static AbilityBookWindow Current => current;

    /// <summary>Los intentos con los que vino la ficha. Los lee el minijuego
    /// al arrancar.</summary>
    public int Attempts => info != null ? info.Attempts : 0;

    /// <summary>La ventana viva, si hay una. Abrir dos libros a la vez no
    /// tiene sentido y además dejaría dos minijuegos peleándose el mouse.</summary>
    private static AbilityBookWindow current;

    // ------------------------------------------------------------- medidas

    // ====================== EL LIBRO SE ESTIRA A LO QUE HAYA ======================
    //
    // Medía 760x440 fijos y centrado, y sobraba pantalla por todos lados: a
    // la derecha el hueco de la lista de objetivos —que ahora se esconde
    // mientras el libro está abierto— y arriba y abajo márgenes grandes. El
    // minijuego y su descripción jugaban apretados adentro de un recuadro
    // que no necesitaba ser chico.
    //
    // Ahora se calcula del Canvas real, así que en la ventana NO fullscreen
    // —que es de tamaño fijo— queda usando todo lo que se puede, que es la
    // medida contra la que se pidió calibrarlo.
    //
    // Y TIENE TOPE. Sin `MaxWindowWidth`, en una pantalla ancha saldría un
    // librote de dos metros con las páginas vacías en el medio: más grande
    // no es mejor pasado cierto punto, es solo más lejos de leer.

    /// <summary>Nunca más chico que el de siempre, nunca más ancho que esto.</summary>
    private const float MinWindowWidth = 760f;
    private const float MaxWindowWidth = 1180f;

    /// <summary>La proporción original (760/440). Se conserva al crecer: un
    /// libro que se estira solo a lo ancho deja de parecer un libro.</summary>
    private const float WindowAspect = 760f / 440f;

    /// <summary>Franja de la izquierda que NO se ocupa: ahí vive la
    /// miniatura de la partida (`PlayerPreviewWindow`, 200 de ancho más su
    /// margen). El libro se corre a la derecha para no taparla.</summary>
    private const float LeftReserve = 215f;

    private const float SideMargin = 16f;
    private const float VerticalMargin = 14f;

    private float windowWidth = MinWindowWidth;
    private float windowHeight = MinWindowWidth / WindowAspect;

    /// <summary>Elige el tamaño mirando el Canvas, respetando la proporción,
    /// el tope y la franja de la miniatura.</summary>
    private void MeasureWindow()
    {
        RectTransform canvasRect = root != null
            ? root.transform.parent as RectTransform
            : null;

        float canvasWidth = canvasRect != null ? canvasRect.rect.width : 800f;
        float canvasHeight = canvasRect != null ? canvasRect.rect.height : 600f;

        float available = canvasWidth - LeftReserve - SideMargin * 2f;

        windowWidth = Mathf.Clamp(available, MinWindowWidth, MaxWindowWidth);
        windowHeight = windowWidth / WindowAspect;

        // ====================== LA FRANJA DE ARRIBA ES DEL PULSO ======================
        //
        // Pedido: "en libros de minijuegos que no choquen arriba" — el espacio
        // de arriba queda para la animación del pulso del Centro, que durante
        // los minijuegos se sigue viendo.
        //
        // Y chocaba de verdad: medido en 16:9, el libro de 422 de alto centrado
        // dejaba 14 puntos libres arriba contra una franja de casi 70, o sea que
        // se metía 55 adentro. El libro vive en el mismo Canvas que las alertas,
        // así que `ExtraDrop` ya viene en sus unidades.
        //
        // La franja se descuenta del alto disponible, y el libro baja LO QUE SE
        // METE EN ELLA y nada más (ver `bandPush`, donde se escribe su
        // `anchoredPosition`). Bajarlo siempre media franja lo habría corrido
        // también en las pantallas donde nunca chocó.
        float band = BannerStack.ExtraDrop;

        // Si el alto no entra, manda el alto y el ancho lo acompaña: la
        // proporción no se rompe en ningún caso.
        float maxHeight = canvasHeight - VerticalMargin * 2f - band;
        if (windowHeight > maxHeight)
        {
            windowHeight = maxHeight;
            windowWidth = Mathf.Max(MinWindowWidth, windowHeight * WindowAspect);
        }

        // Cuánto de la tapa queda por encima del techo útil. Negativo —el caso
        // normal, sin pulso o con pantalla de sobra— es cero: no se mueve.
        bandPush = Mathf.Max(0f,
            windowHeight * 0.5f - (canvasHeight * 0.5f - band));
    }

    /// <summary>Lo que hay que bajar el libro para no meterse en la franja del
    /// pulso. Cero cuando no choca, que es casi siempre.</summary>
    private float bandPush;
    private const float CoverPadding = 14f;
    private const float SpineWidth = 16f;
    private const float PageGap = 8f;

    // ------------------------------------------------------------- colores

    /// <summary>EL DORADO DE LOS CARTELES NO SIRVE ACA, y vale explicarlo
    /// porque la tentacion de reusarlo es fuerte.
    ///
    /// `ScreenBannerFactory.HeadlineColor` es un amarillo claro pensado para
    /// un panel casi negro: ahi resalta. Sobre pergamino —que es claro— queda
    /// casi del mismo valor que el papel y los titulos se vuelven ilegibles.
    /// Se comprobo maquetando la pagina antes de escribirla.
    ///
    /// El equivalente correcto en un libro antiguo es la RUBRICA: los titulos
    /// en rojo oscuro, que es justamente lo que se hacia en los manuscritos
    /// para destacar sobre papel claro. Cumple la misma funcion que el dorado
    /// —decir "esto es un titulo"— con el contraste dado vuelta, que es lo que
    /// el fondo pide.</summary>
    public static readonly Color Heading = new Color(0.48f, 0.19f, 0.10f);

    /// PÚBLICOS PORQUE EL PERGAMINO NO ES SOLO DE ESTA CLASE. El menú de pausa
    /// de los desafíos (ver `AbilityBookPageMenu`) se dibuja sobre la misma
    /// hoja y necesita la misma tinta. Copiar los tres valores allá habría
    /// dejado dos definiciones del mismo color, y el día que alguien oscurezca
    /// el papel se arreglaría la mitad del libro.
    public static readonly Color Ink = new Color(0.20f, 0.15f, 0.10f);
    public static readonly Color InkSoft = new Color(0.38f, 0.30f, 0.21f);
    private static readonly Color CloseRed = new Color(0.72f, 0.18f, 0.18f);

    private GameObject root;
    private AbilityBookGameInfo info;
    private System.Action closedCallback;
    private System.Action previewClickAction;
    private string previewTooltipText;
    private bool closeCallbackSent;

    /// <summary>Los huecos que la etapa siguiente va a llenar. Se guardan como
    /// campos para que el sistema de intentos y recompensas pueda escribirles
    /// sin tener que salir a buscarlos por nombre.</summary>
    public Text AttemptsLabel { get; private set; }
    public Text ResultLabel { get; private set; }
    public Text RewardLabel { get; private set; }

    /// <summary>En qué anda la habilidad que enseña este librero: sin
    /// aprender, o aprendida y en qué nivel. Lo reescribe el minijuego cada
    /// vez que algo cambia, porque es lo único de la hoja que puede cambiar
    /// mientras el libro está abierto — al ganar.</summary>
    public Text AbilityStateLabel { get; private set; }

    /// <summary>La página izquierda, ya medida. Es lo que recibe
    /// `AbilityBookGameInfo.BuildPlayArea`.</summary>
    public RectTransform PlayArea { get; private set; }

    // ================================================================ abrir

    /// <summary>Cierra el libro que este abierto, si hay alguno. Lo usa quien
    /// quiera un interruptor sin tener que guardarse la referencia.</summary>
    public static void CloseCurrent()
    {
        if (current != null) current.Close();
    }

    public static AbilityBookWindow Open(AbilityBookGameInfo info, System.Action onClosed = null)
    {
        return Open(info, onClosed, null, null);
    }

    public static AbilityBookWindow Open(AbilityBookGameInfo info, System.Action onClosed,
        System.Action onPreviewClick, string previewTooltip)
    {
        if (info == null) return null;

        // Si ya había un libro abierto se cierra: dos minijuegos a la vez
        // serían dos cosas peleándose el mismo clic.
        if (current != null) current.Close();

        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null) return null;

        GameObject host = new GameObject("LibroDeHabilidades", typeof(RectTransform));
        host.transform.SetParent(canvasObj.transform, false);

        AbilityBookWindow window = host.AddComponent<AbilityBookWindow>();
        window.root = host;
        window.info = info;
        window.closedCallback = onClosed;
        window.previewClickAction = onPreviewClick;
        window.previewTooltipText = previewTooltip;
        window.Build();

        return window;
    }

    public void Close()
    {
        // NADA QUE RESTAURAR. Ver el punto 3 del comentario de la clase: esta
        // ventana nunca pausó, nunca apagó un control y nunca se adueñó del
        // mouse, así que cerrar es irse.
        if (current == this) current = null;
        IsOpen = current != null;

        ReleaseInput();
        PlayerPreviewWindow.Close();
        GameplayHudHider.Show();
        CurseStatusWindow.SetMiniGameBookSuppressed(false);
        GameplayBlur.Hide();

        NotifyClosed();

        if (root != null) Destroy(root);
        else Destroy(gameObject);
    }

    /// <summary>Cierra el resultado después de dejarlo visible un momento.</summary>
    public static void CloseCurrentAfter(float seconds)
    {
        if (current != null) current.StartCoroutine(current.CloseAfter(seconds));
    }

    private System.Collections.IEnumerator CloseAfter(float seconds)
    {
        yield return new WaitForSeconds(Mathf.Max(0f, seconds));
        if (current == this) Close();
    }

    private void NotifyClosed()
    {
        if (closeCallbackSent) return;
        closeCallbackSent = true;
        System.Action callback = closedCallback;
        closedCallback = null;
        if (callback != null) callback();
    }

    /// <summary>El bloqueo se suelta UNA SOLA VEZ, pase lo que pase.
    ///
    /// Hay dos caminos que destruyen esta ventana —el botón de cerrar y una
    /// recarga de escena— y los dos tienen que devolver el control. Soltarlo
    /// dos veces sería igual de malo que no soltarlo: el contador de
    /// `PlayerInputLock` quedaría en negativo y el próximo bloqueo no
    /// agarraría.</summary>
    private bool releasedInput;

    private void ReleaseInput()
    {
        if (releasedInput) return;

        releasedInput = true;
        PlayerInputLock.ReleaseForBook();
    }

    private void OnDestroy()
    {
        // Va ANTES del chequeo de `current`: una ventana reemplazada por otra
        // igual tiene que devolver SU bloqueo, o quedarían dos tomados y uno
        // solo se soltaría.
        ReleaseInput();
        NotifyClosed();

        if (current != this) return;

        current = null;
        IsOpen = false;

        // Solo por este camino —una recarga de escena, una ventana destruida
        // sin pasar por `Close`—. La guarda de arriba es la que evita el
        // clásico: una ventana reemplazada por otra se destruye DESPUÉS de que
        // la nueva ya abrió su vista, y sin ese `return` se la cerraría.
        PlayerPreviewWindow.Close();

        // Y el HUD vuelve. Por el mismo camino y por la misma razon: una
        // ventana que se destruye sin pasar por `Close` no puede dejar al
        // jugador sin interfaz. El desenfoque va con el, y por el mismo
        // motivo: una pantalla que se queda borrosa para siempre es peor que
        // una sin HUD.
        GameplayHudHider.Show();
        CurseStatusWindow.SetMiniGameBookSuppressed(false);
        GameplayBlur.Hide();
    }

    private void Update()
    {
        // Escape cierra, como en cualquier ventana del juego.
        if (!SaveSlotPanel.IsNamingRun && Input.GetKeyDown(KeyCode.Escape)) Close();

        // ====================== LA PAUSA DE VERDAD SE LLEVA EL LIBRO ======================
        //
        // El libro NO pausa a proposito: la ronda sigue corriendo mientras se
        // juega (de eso trata toda esta ventana). Pero si el jugador abre el
        // MENU, eso si es una pausa, y entonces habia dos pausas distintas
        // encimadas: el mundo detenido y un minijuego en camara lenta encima.
        //
        // Se guarda el minijuego y se vuelve al modo normal. Al cerrar el
        // menu, queda pausado y el minijuego esperando para reanudarse.
        if (!FullScreenPanels.MenuOpen) return;

        BookMiniGameRuntime.PauseLive();
        Close();
    }

    // ================================================================ armado

    private void Build()
    {
        current = this;
        IsOpen = true;

        // Los avisos del gameplay viven en un Canvas de superposición propio,
        // así que el ocultador del HUD no los alcanza. Descártalos al abrir el
        // libro para que ninguna alerta de la ronda quede encima del minijuego.
        AbilityUnlockBanner.HideForContentWindow();
        OverlaySpeechBubble.DismissForContentWindow();

        // EL MAGO DEJA DE RESPONDER A LAS TECLAS, pero sigue vivo y sigue
        // recibiendo golpes (ver `PlayerInputLock`, que explica por qué es un
        // interruptor y no apagar sus componentes). WASD pasa a ser de la
        // bola; los goblins siguen pegando.
        // DEL LIBRO, y por eso no es `Acquire` a secas: las cuatro flechas de
        // la ventanita tienen que poder mover al mago mientras dura (ver
        // `PlayerInputLock.AllowsEscortMovement`).
        PlayerInputLock.AcquireForBook();

        // EL HUD DEL JUEGO SE VA DE LA PANTALLA mientras dura el minijuego
        // (ver `GameplayHudHider`): barras, menu, tienda y lo demas estorban
        // cuando lo que hay que mirar es el libro.
        //
        // VA ANTES DE ABRIR LA VISTA PREVIA, y el orden es lo que hace que la
        // vista previa no se esconda a si misma: el ocultador solo anota lo
        // que existe cuando corre, asi que lo que nace despues queda afuera
        // sin necesidad de ninguna excepcion.
        //
        // Se le pasa `root` —la ventana del libro, que ya existe— para que no
        // se apague la ventana que acaba de abrirse.
        GameplayHudHider.Hide(root);
        CurseStatusWindow.SetMiniGameBookSuppressed(true);

        // Y EL GAMEPLAY DE ATRAS SE DESENFOCA (ver `GameplayBlur`). Va junto
        // con el escondido del HUD porque son la misma idea —quitarle
        // protagonismo a lo de atras para que la ventana se lea— y porque asi
        // los dos se encienden y se apagan en el mismo par de lineas.
        //
        // NO ES UN VELO. El punto 1 del comentario de esta clase dice que
        // nada puede TAPAR la pantalla, porque atras te pueden estar
        // mordiendo, y eso sigue valiendo: desenfocado se sigue viendo todo
        // —el jugador, los goblins, lo que se acerca— solo que sin robarle la
        // atencion al libro. Lo que no se puede es oscurecerlo.
        if (root != null) GameplayBlur.Show(root.transform.parent);

        // La interfaz por encima del mundo. Es idempotente y hace falta por lo
        // mismo que en las zonas oscuras: el Canvas de esta escena se ordena
        // junto con los sprites (ver `UiAboveWorld`).
        UiAboveWorld.Ensure();

        // LA VENTANA AL GAMEPLAY REAL, en la esquina del minimapa. En una
        // ficha jugable es solo una vista: la pausa se controla con el botón
        // azul del minijuego, no haciendo clic sobre toda esta imagen.
        bool previewForChallenge = info != null && !info.IsInformationalOnly
            && info.BuildPlayArea != null;
        if (previewForChallenge)
        {
            // ====================== SIN CARTEL ENCIMA ======================
            //
            // Reporte: "hay un label que sale encimado al mouse cuando estoy
            // encima de la preview (...) ese label hay que quitarlo para que
            // me deje usar el hud de la preview cam".
            //
            // Decía "usá el botón azul para pausar", que es justo lo que NO
            // se quiere hacer estando encima de la ventanita: ahí lo que se
            // quiere es mover al mago con las flechas. Y encima aparecía
            // pegado al cursor, tapando el pad que uno está tratando de
            // apretar.
            PlayerPreviewWindow.Open(null, null, true, false);
        }
        else if (previewClickAction != null || !string.IsNullOrEmpty(previewTooltipText))
            PlayerPreviewWindow.Open(previewClickAction, previewTooltipText);
        else
            PlayerPreviewWindow.Open();

        MeasureWindow();

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        // Corrido a la derecha la mitad de la franja reservada: así queda
        // centrado en el espacio que de verdad le toca, con la miniatura a su
        // izquierda en vez de debajo. Y bajado lo que su tapa se metía en la
        // franja del pulso, que casi siempre es cero. Ver `MeasureWindow`.
        rect.anchoredPosition = new Vector2((LeftReserve - SideMargin) * 0.5f,
            -bandPush);
        rect.sizeDelta = new Vector2(windowWidth, windowHeight);

        // La tapa de cuero, que es el fondo de todo.
        Image cover = root.AddComponent<Image>();
        cover.sprite = HasDungeonBinding ? BalanceBookArt.Cover : BookPageSpriteFactory.Cover;
        cover.type = Image.Type.Simple;
        cover.color = Color.white;

        // ====================== TAPA, PERO NO SE APRIETA ======================
        //
        // El libro tiene que seguir frenando los clics del mundo que caigan
        // detras —para eso es un fondo— pero no puede CONTAR como "el jugador
        // apreto un boton": en el celular, golpear la bola es tocar la pagina,
        // y `PointerOverUi` descartaria ese dedo. La marca separa esas dos
        // cosas; los botones de verdad del libro siguen frenando, porque el
        // que manda es el objetivo mas alto bajo el dedo.
        root.AddComponent<ClickThroughMarker>();

        BuildSpine();

        float pageWidth = (windowWidth - CoverPadding * 2f - SpineWidth - PageGap * 2f) * 0.5f;
        float pageHeight = windowHeight - CoverPadding * 2f;

        RectTransform left = BuildPage("PaginaIzquierda", -1, pageWidth, pageHeight);
        RectTransform right = BuildPage("PaginaDerecha", 1, pageWidth, pageHeight);

        // Al reanudar, Attach escribe el progreso en la otra hoja de inmediato.
        if (HasDungeonBinding) BuildInfoPage(right);
        BuildPlayPage(left);
        if (!HasDungeonBinding) BuildInfoPage(right);

        BuildCloseButton();
    }

    private void BuildSpine()
    {
        GameObject spine = NewUI("Lomo", root.transform);

        RectTransform rect = spine.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(HasDungeonBinding ? SpineWidth + 2f * PageGap : SpineWidth,
            -CoverPadding * 2f);

        Image image = spine.AddComponent<Image>();
        image.sprite = HasDungeonBinding ? BalanceBookArt.Spine : BookPageSpriteFactory.Spine;
        image.raycastTarget = false;
    }

    private RectTransform BuildPage(string name, int side, float width, float height)
    {
        GameObject page = NewUI(name, root.transform);

        RectTransform rect = page.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(side * (SpineWidth * 0.5f + PageGap + width * 0.5f), 0f);

        Image image = page.AddComponent<Image>();
        image.sprite = HasDungeonBinding
            ? (side < 0 ? BalanceBookArt.Inlet : BalanceBookArt.Folio)
            : BookPageSpriteFactory.Page;

        // Igual que la tapa: tapa el mundo, pero tocarla no es apretar un
        // boton. Ver el comentario de `root.AddComponent<ClickThroughMarker>`.
        page.AddComponent<ClickThroughMarker>();

        // La izquierda se espeja para que la sombra del lomo caiga hacia
        // adentro en las dos páginas. Es el detalle que hace que se lea como un
        // libro y no como dos hojas sueltas.
        if (side < 0) rect.localScale = new Vector3(-1f, 1f, 1f);

        return rect;
    }

    // ============================================================ izquierda

    private void BuildPlayPage(RectTransform page)
    {
        // El contenido va en un hijo SIN espejar: la página izquierda tiene
        // escala -1 en X para la sombra, y sin este hijo el texto saldría al
        // revés.
        GameObject holder = NewUI("Contenido", page);

        RectTransform rect = holder.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(16f, 16f);
        rect.offsetMax = new Vector2(-16f, -16f);
        rect.localScale = new Vector3(page.localScale.x, 1f, 1f);

        PlayArea = rect;

        if (info.BuildPlayArea != null)
        {
            info.BuildPlayArea(rect);
            return;
        }

        // TODAVIA NO HAY MINIJUEGO: se dibuja el área con su marca y la bola
        // que le va a tocar. Sirve para ver de qué tamaño es el tablero y qué
        // Centro de Energía va a rodar ahí adentro antes de programar nada.
        GameObject frame = NewUI("AreaDeJuego", rect);

        RectTransform frameRect = frame.GetComponent<RectTransform>();
        frameRect.anchorMin = Vector2.zero;
        frameRect.anchorMax = Vector2.one;
        frameRect.offsetMin = Vector2.zero;
        frameRect.offsetMax = Vector2.zero;

        Image box = frame.AddComponent<Image>();
        box.sprite = BookPageSpriteFactory.PlayFrame;
        box.color = new Color(1f, 1f, 1f, 0.85f);
        box.raycastTarget = false;

        if (info.Ball != null)
        {
            GameObject ball = NewUI("Bola", frame.transform);

            RectTransform ballRect = ball.GetComponent<RectTransform>();
            ballRect.anchorMin = new Vector2(0.5f, 0.5f);
            ballRect.anchorMax = new Vector2(0.5f, 0.5f);
            ballRect.pivot = new Vector2(0.5f, 0.5f);
            ballRect.anchoredPosition = new Vector2(0f, 14f);
            ballRect.sizeDelta = new Vector2(64f, 64f);

            Image ballImage = ball.AddComponent<Image>();
            ballImage.sprite = info.Ball;
            ballImage.raycastTarget = false;
        }

        string status = info.IsProvisional
            ? "FICHA PROVISIONAL · NO JUGABLE"
            : "MINIJUEGO AÚN NO DISPONIBLE";
        Label(frame.transform, status, 11, FontStyle.Bold, InkSoft,
            TextAnchor.LowerCenter, new Vector2(0f, 10f), new Vector2(-20f, 30f));
    }

    // ============================================================== derecha

    // El título y el resultado siguen a la vista aunque haya varias recompensas
    // o se necesiten más líneas al traducir. Sólo se desplaza el texto central.
    internal static ScrollRect BuildReader(RectTransform page, RectTransform column,
        Vector2 bottomLeft, Vector2 topRight)
    {
        RectTransform reader = NewUI("Lectura", page).GetComponent<RectTransform>();
        reader.anchorMin = Vector2.zero;
        reader.anchorMax = Vector2.one;
        reader.offsetMin = bottomLeft;
        reader.offsetMax = topRight;
        ScrollRect scroll = reader.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 32f;

        RectTransform view = NewUI("TextoVisible", reader).GetComponent<RectTransform>();
        view.anchorMin = Vector2.zero;
        view.anchorMax = Vector2.one;
        view.offsetMin = Vector2.zero;
        view.offsetMax = new Vector2(-14f, 0f);
        view.gameObject.AddComponent<RectMask2D>();
        view.gameObject.AddComponent<Image>().color = Color.clear;
        column.SetParent(view, false);
        column.anchorMin = new Vector2(0f, 1f);
        column.anchorMax = Vector2.one;
        column.pivot = new Vector2(0.5f, 1f);
        column.anchoredPosition = Vector2.zero;
        column.sizeDelta = Vector2.zero;
        column.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = view;
        scroll.content = column;
        Scrollbar bar = ShopRowListBuilder.BuildScrollbar(reader);
        RectTransform rail = bar.GetComponent<RectTransform>();
        rail.offsetMin = new Vector2(-11f, 1f);
        rail.offsetMax = new Vector2(0f, -1f);
        scroll.verticalScrollbar = bar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return scroll;
    }

    private void BuildStatus(RectTransform page)
    {
        Image panel = NewUI("RegistroDelDesafío", page).AddComponent<Image>();
        MedievalMenuArt.Style(panel, MedievalMenuArt.Header, Color.white);
        panel.pixelsPerUnitMultiplier = 1.5f;
        panel.raycastTarget = false;
        RectTransform rect = panel.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.offsetMin = new Vector2(18f, 16f);
        rect.offsetMax = new Vector2(-16f, 85f);
        AttemptsLabel = StatusLine(rect, 0, info.Attempts > 0
            ? "Intentos restantes:  " + info.Attempts : "Intentos:  ilimitados");
        ResultLabel = StatusLine(rect, 1, "Resultado:  —");
        RewardLabel = StatusLine(rect, 2, "Recompensa:  elige la dificultad");
    }

    private static Text StatusLine(RectTransform parent, int index, string initial)
    {
        Text text = NewUI("Registro" + index, parent).AddComponent<Text>();
        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0, 1);
        rect.offsetMin = new Vector2(13f, -26f - index * 18f);
        rect.offsetMax = new Vector2(-12f, -8f - index * 18f);
        text.font = UiFont.Pixel;
        text.fontStyle = index == 0 ? FontStyle.Bold : FontStyle.Normal;
        text.fontSize = 12;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 8;
        text.resizeTextMaxSize = 12;
        text.color = index == 0 ? MedievalMenuArt.Gold : MedievalMenuArt.Text;
        text.alignment = TextAnchor.MiddleLeft;
        text.raycastTarget = false;
        text.text = initial;
        return text;
    }

    private void BuildInfoPage(RectTransform page)
    {
        GameObject column = NewUI("Columna", page);
        RectTransform rect = column.GetComponent<RectTransform>();
        if (HasDungeonBinding)
        {
            BuildCoverHeader(page);
            BuildReader(page, rect, new Vector2(24f, 92f), new Vector2(-16f, -85f));
        }
        else
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(18f, 14f);
            rect.offsetMax = new Vector2(-18f, -14f);
        }

        VerticalLayoutGroup layout = column.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 3f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        if (!HasDungeonBinding)
        {
            BuildCoverHeader(column.transform);
            Rule(column.transform);
        }

        if (info.IsInformationalOnly)
        {
            Section(column.transform, "FUNCIONAMIENTO", info.Instructions);
            Section(column.transform, "CONTROLES", info.Controls);
            Section(column.transform, "ENERGÍA", info.Goal);
            if (!string.IsNullOrEmpty(info.Notes)) Section(column.transform, "PROTECCIÓN", info.Notes);
        }
        else
        {
            Section(column.transform, "CÓMO SE JUEGA", info.Instructions);
            Section(column.transform, "CONTROLES", info.Controls);
            Section(column.transform, "OBJETIVO", info.Goal);
            Section(column.transform, "DIFICULTAD", info.Difficulty);

            if (!string.IsNullOrEmpty(info.Notes)) Section(column.transform, "TEN EN CUENTA", info.Notes);

            BuildTaughtAbility(column.transform);

            if (HasDungeonBinding)
            {
                BuildStatus(page);
                LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
                return;
            }
            Rule(column.transform);

        // LOS TRES HUECOS DE LA ETAPA SIGUIENTE. Se dibujan ya, con su valor de
        // reposo, por dos motivos: se ve desde ahora que la página entra en la
        // hoja con todo puesto, y el sistema de intentos no va a tener que
        // reacomodar nada cuando llegue — solo escribir texto.
        // CERO INTENTOS SIGNIFICA ILIMITADOS, no "te quedaste sin". El minijuego
        // los escribe de nuevo apenas arranca, pero antes de eso hay un rato
        // real —el cartel de elegir dificultad— en el que esta linea es lo
        // unico que el jugador lee, y "Intentos restantes: 0" sobre un desafio
        // que no empezo se lee como que ya perdio.
            AttemptsLabel = Line(column.transform,
                info.Attempts > 0 ? "Intentos restantes:  " + info.Attempts : "Intentos:  ilimitados",
                12, FontStyle.Bold, Ink);
            ResultLabel = Line(column.transform, "Resultado:  —", 12, FontStyle.Normal, InkSoft);

            // SIN DIFICULTAD ELEGIDA NO HAY RANGO QUE MOSTRAR, y decir uno
            // cualquiera sería justo lo que se pidió evitar. Los tres rangos se
            // ven igual, en los botones del cartel de elegir dificultad, que es
            // donde el jugador los necesita para comparar.
            RewardLabel = Line(column.transform, "Recompensa:  elige la dificultad",
                12, FontStyle.Normal, InkSoft);
        }
    }

    /// <summary>Carátula e identificación del desafío en un encabezado
    /// compacto. Las fichas de muestra quedan marcadas aquí para que no se
    /// confundan con minijuegos que ya se pueden jugar.</summary>
    private void BuildCoverHeader(Transform parent)
    {
        GameObject header = NewUI("CabeceraDeCaratula", parent);
        LayoutElement headerLayout = header.AddComponent<LayoutElement>();
        headerLayout.minHeight = 62f;
        headerLayout.preferredHeight = 62f;

        HorizontalLayoutGroup row = header.AddComponent<HorizontalLayoutGroup>();
        if (HasDungeonBinding)
        {
            RectTransform strip = header.GetComponent<RectTransform>();
            strip.anchorMin = new Vector2(0f, 1f);
            strip.anchorMax = Vector2.one;
            strip.offsetMin = new Vector2(18f, -78f);
            strip.offsetMax = new Vector2(-19f, -16f);
            Image plate = header.AddComponent<Image>();
            plate.sprite = IsCircuit ? BalanceBookArt.CircuitHeading : IsAshBridge ? BalanceBookArt.BridgeHeading : BalanceBookArt.Heading;
            plate.raycastTarget = false;
            row.padding = new RectOffset(10, 34, 0, 0);
        }
        row.spacing = 9f;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
        row.childAlignment = TextAnchor.MiddleLeft;

        GameObject coverObject = NewUI("Caratula", header.transform);
        LayoutElement coverLayout = coverObject.AddComponent<LayoutElement>();
        coverLayout.minWidth = 46f;
        coverLayout.preferredWidth = 46f;
        coverLayout.minHeight = 60f;
        coverLayout.preferredHeight = 60f;

        Image cover = coverObject.AddComponent<Image>();
        cover.sprite = info.Cover != null ? info.Cover : BookPageSpriteFactory.ClosedBook;
        cover.preserveAspect = true;
        cover.raycastTarget = false;

        GameObject titleColumn = NewUI("TituloYEstado", header.transform);
        LayoutElement titleLayout = titleColumn.AddComponent<LayoutElement>();
        titleLayout.flexibleWidth = 1f;

        VerticalLayoutGroup titleStack = titleColumn.AddComponent<VerticalLayoutGroup>();
        titleStack.spacing = 3f;
        titleStack.childControlWidth = true;
        titleStack.childControlHeight = true;
        titleStack.childForceExpandWidth = true;
        titleStack.childForceExpandHeight = false;
        titleStack.childAlignment = TextAnchor.MiddleLeft;

        Line(titleColumn.transform, info.Title.ToUpper(), HasDungeonBinding ? 17 : 15,
            FontStyle.Bold, HasDungeonBinding ? MedievalMenuArt.Gold : Heading);
        if (info.IsProvisional)
            Line(titleColumn.transform, "FICHA PROVISIONAL · AÚN NO JUGABLE",
                9, FontStyle.Bold, new Color(0.55f, 0.25f, 0.12f));
    }

    /// <summary>La habilidad que enseña este librero: ícono, nombre, en qué
    /// anda y qué deja al vencerlo.
    ///
    /// ES LA PARTE DE LA HOJA QUE JUSTIFICA JUGAR. El resto —objetivo,
    /// controles— se lee una vez y nunca más; esto es lo que el jugador viene
    /// a consultar cada vez que se para frente a un librero.
    ///
    /// LOS TEXTOS SALEN DEL PROGRESO DE VERDAD, no de una copia (ver
    /// `AbilityBookRewards`). La hoja no guarda ningún estado propio: le
    /// pregunta al mismo sitio que entrega la recompensa, así que no se puede
    /// desincronizar de lo que el juego hace.</summary>
    private void BuildTaughtAbility(Transform parent)
    {
        SectionHeading(parent, "APRENDES");

        // LA LISTA MANDA SI VIENE. Un desafio puede repartir hasta tres
        // unidades de mejora entre una, dos o tres habilidades (ver
        // `MiniGameRewards`); `TaughtAbility`, que era una sola, queda para
        // las fichas que todavia no usan el sistema nuevo.
        if (info.TaughtAbilities != null && info.TaughtAbilities.Length > 0)
        {
            for (int i = 0; i < info.TaughtAbilities.Length; i++)
            {
                BuildTaughtRow(parent, info.TaughtAbilities[i].Ability,
                    info.TaughtAbilities[i].Units);
            }

            return;
        }

        if (info.TaughtAbility == null)
        {
            Line(parent, "Este desafío no enseña ninguna habilidad.", 12, FontStyle.Normal, InkSoft);
            return;
        }

        BuildTaughtRow(parent, info.TaughtAbility.Value, 0);
    }

    /// <summary>Una linea de "aprendes": el icono, el nombre y, si trae mas
    /// de una unidad, cuantas.</summary>
    private void BuildTaughtRow(Transform parent, SpecialAbilityType type, int units)
    {
        GameObject row = NewUI("Habilidad", parent);

        LayoutElement element = row.AddComponent<LayoutElement>();
        element.minHeight = 20f;

        HorizontalLayoutGroup group = row.AddComponent<HorizontalLayoutGroup>();
        group.spacing = 6f;
        group.childControlWidth = true;
        group.childControlHeight = true;
        group.childForceExpandWidth = false;
        group.childForceExpandHeight = false;
        group.childAlignment = TextAnchor.MiddleLeft;

        GameObject iconObj = NewUI("Icono", row.transform);

        LayoutElement iconLayout = iconObj.AddComponent<LayoutElement>();
        iconLayout.preferredWidth = 18f;
        iconLayout.preferredHeight = 18f;

        Image icon = iconObj.AddComponent<Image>();
        icon.sprite = HasDungeonBinding ? CatManualArt.Ability(type) : AbilityIconRegistry.Get(type, 24);
        icon.raycastTarget = false;
        icon.preserveAspect = true;

        GameObject nameObj = NewUI("Nombre", row.transform);

        LayoutElement nameLayout = nameObj.AddComponent<LayoutElement>();
        nameLayout.flexibleWidth = 1f;

        Text label = nameObj.AddComponent<Text>();
        label.font = UiFont.Pixel;
        label.fontSize = 12;
        label.fontStyle = FontStyle.Bold;
        label.color = Ink;
        label.alignment = TextAnchor.MiddleLeft;
        label.raycastTarget = false;
        // "x2" / "x3" solo cuando hay mas de una unidad: escribir "x1" en
        // cada linea es ruido en el caso mas comun.
        label.text = units > 1
            ? AbilityPickup.GetLabel(type) + "   x" + units
            : AbilityPickup.GetLabel(type);

        AbilityStateLabel = Line(parent, AbilityBookRewards.StateText(type),
            12, FontStyle.Normal, InkSoft);
        if (HasDungeonBinding) rewardRows[type] = AbilityStateLabel;
    }

    // Cada fila pertenece al sorteo guardado del libro. La habilidad única
    // de los libros antiguos puede ser distinta a cualquiera de estas filas.
    private readonly System.Collections.Generic.Dictionary<SpecialAbilityType, Text> rewardRows =
        new System.Collections.Generic.Dictionary<SpecialAbilityType, Text>();

    internal void RefreshRewards(DifficultyLevel difficulty, string difficultyName)
    {
        if (!HasDungeonBinding) return;
        string benefit = null;
        foreach (var row in rewardRows)
        {
            row.Value.text = AbilityBookRewards.StateText(row.Key);
            if (rewardRows.Count == 1)
                benefit = AbilityBookRewards.RewardText(row.Key, difficulty);
        }
        if (RewardLabel == null) return;
        if (benefit == null)
            benefit = GameLanguage.IsEnglish ? "see rewards above" : "ver premios de la página";
        RewardLabel.text = (GameLanguage.IsEnglish ? "Win on " : "Al vencer en ")
            + GameLanguage.Translate(difficultyName) + ":  " + benefit;
    }

    // =============================================================== cerrar

    private void BuildCloseButton()
    {
        GameObject obj = NewUI("Cerrar", root.transform);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-6f, -6f);
        rect.sizeDelta = new Vector2(30f, 26f);

        Image background = obj.AddComponent<Image>();
        if (HasDungeonBinding)
        {
            rect.anchoredPosition = new Vector2(-2f, -2f);
            rect.sizeDelta = Vector2.one * 32f;
            MedievalMenuArt.Style(background, MedievalMenuArt.Button, MedievalMenuArt.Danger);
            background.pixelsPerUnitMultiplier = 1.6f;
        }
        else background.color = CloseRed;

        Button button = obj.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(Close);

        Label(obj.transform, "X", 14, FontStyle.Bold, new Color(0.96f, 0.94f, 0.92f),
            TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero);

        // Y el recordatorio de que Escape también sirve: un botón solo se
        // encuentra mirando, una tecla hay que decirla.
        //
        // VA SOBRE LA TAPA DE CUERO, en la franja de abajo, y no sobre el
        // pergamino: ahi el texto claro si contrasta. Puesto sobre la hoja
        // quedaba de un gris que no se leia ni de cerca.
        GameObject hint = NewUI("PistaDeCierre", root.transform);

        RectTransform hintRect = hint.GetComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(0.5f, 0f);
        hintRect.anchorMax = new Vector2(0.5f, 0f);
        hintRect.pivot = new Vector2(0.5f, 0f);
        hintRect.anchoredPosition = new Vector2(0f, -16f);
        hintRect.sizeDelta = new Vector2(360f, 18f);

        Text text = hint.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = 11;
        text.color = new Color(0.82f, 0.74f, 0.58f);
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.text = "ESC o X para cerrar · el juego sigue";
    }

    // ============================================================= utilería

    private static GameObject NewUI(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        return obj;
    }

    private void SectionHeading(Transform parent, string title)
    {
        if (!HasDungeonBinding)
        {
            Line(parent, title, 12, FontStyle.Bold, Heading);
            return;
        }

        GameObject row = NewUI("Sección", parent);
        HorizontalLayoutGroup group = row.AddComponent<HorizontalLayoutGroup>();
        group.childAlignment = TextAnchor.MiddleLeft;
        group.childControlWidth = group.childControlHeight = true;
        group.childForceExpandWidth = group.childForceExpandHeight = false;
        group.spacing = 5f;
        Image seal = NewUI("Sello", row.transform).AddComponent<Image>();
        seal.sprite = IsCircuit ? CircuitBookArt.Amber : IsAshBridge ? BalanceBookArt.Sapphire : BalanceBookArt.Clasp;
        seal.raycastTarget = false;
        LayoutElement size = seal.gameObject.AddComponent<LayoutElement>();
        size.preferredWidth = size.preferredHeight = 13f;
        Line(row.transform, title, 13, FontStyle.Bold, Heading);
    }

    private void Section(Transform parent, string heading, string body)
    {
        if (string.IsNullOrEmpty(body)) return;

        SectionHeading(parent, heading);
        Line(parent, body, 12, FontStyle.Normal, Ink);
    }

    private static Text Line(Transform parent, string content, int size, FontStyle style, Color color)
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

    /// <summary>Una línea fina de tinta, para separar bloques. Es lo que hace
    /// que la página se lea como una página y no como una lista.</summary>
    private static void Rule(Transform parent)
    {
        GameObject obj = NewUI("Regla", parent);

        LayoutElement element = obj.AddComponent<LayoutElement>();
        element.minHeight = 2f;
        element.preferredHeight = 2f;

        Image image = obj.AddComponent<Image>();
        image.color = new Color(InkSoft.r, InkSoft.g, InkSoft.b, 0.45f);
        image.raycastTarget = false;
    }

    private static void Label(Transform parent, string content, int size, FontStyle style, Color color,
        TextAnchor anchor, Vector2 offset, Vector2 sizeDelta)
    {
        GameObject obj = NewUI("Texto", parent);

        RectTransform rect = obj.GetComponent<RectTransform>();

        if (sizeDelta == Vector2.zero)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
        else
        {
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = offset;
            rect.sizeDelta = sizeDelta;
        }

        Text text = obj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = anchor;
        text.raycastTarget = false;
        text.text = content;
    }
}
