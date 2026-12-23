using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// La pantalla de elegir partida: lo primero que ve el jugador al abrir el
/// juego. Ver `PLAN.md` 7.9.
///
/// ES EL PRIMER MENÚ DE TODOS, ANTES DEL TUTORIAL. No es un detalle de orden:
/// si apareciera después, un jugador que viene a retomar su partida del piso 4
/// tendría que mirar entero el tutorial del techo antes de poder decir que no
/// lo quiere. Y al revés — elegir una ranura vacía SÍ arranca el tutorial,
/// porque eso es empezar de cero.
///
/// Esa decisión se toma sola y no hace falta programarla: la partida guardada
/// se acuerda de si el tutorial ya se vio (`TutorialProgress`), así que
/// cargarla trae esa respuesta puesta. Una ranura vacía no cambia nada y el
/// tutorial corre como siempre.
///
/// SALE UNA VEZ POR EJECUCIÓN, no una vez por carga de escena. Esta misma
/// escena se recarga todo el tiempo —al morir, con la tecla R, al pasar de
/// piso— y volver a preguntar "¿qué partida querés?" cada vez sería
/// insoportable.
///
/// MISMO VESTIDO QUE EL RESTO DE LOS MENÚS, y eso tampoco es decoración: un
/// panel que se ve distinto al de pausa se lee como de otro juego. Se copian
/// las tres cosas que definen a los paneles de `MenuPanelUI` — el borde claro
/// de 3px con relleno azul muy oscuro, la barra de título dorada de ancho
/// completo, y la tipografía de píxeles — y los colores de botón que el jugador
/// ya aprendió ahí: azul para la acción principal, verde para empezar, rojo
/// para borrar.
///
/// LO QUE PASA SI NO HAY NADA GUARDADO: no se muestra nada y el juego arranca
/// como siempre. Una pantalla de selección con tres ranuras vacías es un
/// trámite entre el jugador y el botón de jugar.
/// </summary>
public class SaveSlotPanel : MonoBehaviour
{
    // La paleta sale de `MenuPanelUI`, no de la nada.
    private static readonly Color PanelBorder = new Color(0.32f, 0.34f, 0.44f, 1f);
    private static readonly Color PanelFill = new Color(0.07f, 0.08f, 0.12f, 0.98f);
    private static readonly Color TitleBar = new Color(0.55f, 0.42f, 0.12f, 1f);
    private static readonly Color TitleText = new Color(1f, 0.86f, 0.35f);

    private static readonly Color SlotColor = new Color(0.22f, 0.45f, 0.78f);
    private static readonly Color EmptyColor = new Color(0.2f, 0.32f, 0.5f);
    private static readonly Color NewColor = new Color(0.18f, 0.5f, 0.28f);
    private static readonly Color DeleteColor = new Color(0.72f, 0.18f, 0.18f);

    private const float PanelWidth = 380f;
    private const float BorderThickness = 3f;
    private const float TitleBarHeight = 34f;
    private const float RowHeight = 38f;
    private const float RowSpacing = 6f;
    private const float Padding = 14f;

    /// <summary>Lo mas alto que puede ponerse la lista antes de empezar a
    /// scrollear. Sale de la pantalla de referencia (720 de alto) menos la
    /// barra de habilidades de abajo, la barra de titulo y aire para que el
    /// panel no quede pegado a ningun borde.</summary>
    private const float MaxListHeight = 300f;

    private static readonly Color ConfirmColor = new Color(0.18f, 0.6f, 0.3f);
    private static readonly Color EditColor = new Color(0.3f, 0.34f, 0.46f);

    /// <summary>Que ranura se esta renombrando ahora mismo, o -1.
    ///
    /// ES ESTATICO A PROPOSITO. Renombrar reconstruye el panel entero
    /// (`Rebuild` destruye el objeto y arma otro), asi que un campo de
    /// instancia se perderia justo al entrar en modo edicion.</summary>
    private static int editingSlot = -1;

    /// <summary>La ranura que se esta nombrando viene de "PARTIDA NUEVA", y no
    /// del lapiz de renombrar.
    ///
    /// LAS DOS ESCRIBEN UN NOMBRE Y TERMINAN DISTINTO. Renombrar una ranura es
    /// una correccion: al confirmar se vuelve a la lista y el jugador sigue
    /// eligiendo. Nombrar una partida NUEVA es el primer paso de empezarla: al
    /// confirmar hay que arrancarla, que es lo que el jugador acaba de pedir
    /// apretando el check.
    ///
    /// Sin esta distincion, confirmar el nombre de una partida nueva dejaba al
    /// jugador otra vez frente a la lista, teniendo que apretar SU PROPIA
    /// ranura recien bautizada para empezar — un paso de mas que nadie pidio y
    /// que encima se lee como que el check no hizo nada.</summary>
    private static bool namingNewRun;

    /// <summary>True mientras hay un nombre escribiendose y sin confirmar.
    ///
    /// ES LA PREGUNTA QUE HAY QUE HACER ANTES DE EMPEZAR NADA. `IsOpen`
    /// responde otra cosa —"existe un panel ahora mismo"— y esas dos cosas no
    /// son la misma: el panel se destruye y se vuelve a armar entero en cada
    /// `Rebuild`, y cualquier camino que lo cierre mientras el campo de texto
    /// esta a medio escribir deja al jugador sin ventana y a la partida
    /// arrancando sola.
    ///
    /// Es estatica y sobrevive a `Rebuild` a proposito: lo que esta pendiente
    /// es la DECISION del jugador, no el objeto que la muestra.</summary>
    public static bool IsNamingRun => editingSlot >= 0;

    private static bool alreadyAskedThisSession;

    /// <summary>True mientras la pantalla está arriba. Lo miran el tutorial y
    /// la presentación del nivel para no arrancar por debajo de ella.</summary>
    /// <summary>El panel que esta vivo ahora mismo.
    ///
    /// EXISTE POR UN BUG DE ORDEN DE DESTRUCCION DE UNITY, que es el que hacia
    /// desaparecer el formulario de la cuarta ranura. `Destroy()` NO destruye
    /// en el acto: deja el objeto marcado y corre su `OnDestroy` al final del
    /// cuadro. `Rebuild()` destruye el panel viejo y arma el nuevo en la misma
    /// linea, asi que el orden real era:
    ///
    ///   1. `Destroy(panel viejo)`  — marcado, todavia vivo
    ///   2. `Build(panel nuevo)`    — pone `IsOpen = true` y pausa el juego
    ///   3. fin del cuadro: `OnDestroy` del panel VIEJO
    ///
    /// Y ese `OnDestroy` miraba `IsOpen`, lo encontraba en true —porque lo
    /// acababa de prender el panel NUEVO— y lo apagaba, despausando el juego.
    /// El panel recien nacido quedaba con su estado borrado por su antecesor:
    /// el juego seguia corriendo por detras y se llevaba puesto el formulario
    /// antes de que nadie pudiera escribir.
    ///
    /// Con esta referencia, `OnDestroy` puede preguntar lo unico que importa:
    /// "¿sigo siendo yo el panel vivo?". El viejo contesta que no y se va sin
    /// tocar nada.</summary>
    private static SaveSlotPanel current;

    public static bool IsOpen { get; private set; }

    private GameObject root;

    /// <summary>Muestra la pantalla si hay algo que ofrecer. Devuelve false si
    /// no hacía falta — ahí quien llama sigue de largo.</summary>
    public static bool ShowIfNeeded()
    {
        if (alreadyAskedThisSession) return false;

        alreadyAskedThisSession = true;

        if (!AnySlotUsed()) return false;

        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null) return false;

        GameObject host = new GameObject("PanelDePartidas");
        host.transform.SetParent(canvasObj.transform, false);

        host.AddComponent<SaveSlotPanel>().Build(host);

        return true;
    }

    /// <summary>True mientras no se pueda empezar a jugar: o hay un panel
    /// arriba, o hay un nombre a medio escribir.
    ///
    /// ES LA COMPUERTA QUE TIENE QUE CONSULTAR TODO LO QUE ARRANQUE UNA
    /// PARTIDA, y existe porque `IsOpen` sola no alcanzaba. `IsOpen` dice
    /// "existe un panel ahora mismo", que es una propiedad del OBJETO; lo que
    /// hay que saber antes de arrancar el tutorial es si el JUGADOR ya eligio
    /// con que partida juega. Mientras escribe el nombre de una partida nueva
    /// todavia no eligio, y el panel puede dejar de existir por media docena
    /// de caminos sin que eso signifique que decidio algo.
    ///
    /// Y SI EL PANEL SE FUE CON UN NOMBRE PENDIENTE, LO TRAE DE VUELTA. Es lo
    /// que se pidio —"la ventana debe permanecer abierta y permitirle seguir
    /// escribiendo"— y de paso es lo que hace que esta compuerta no pueda
    /// colgar el juego: si no hay donde dibujarla (la escena se esta yendo),
    /// suelta el estado y deja pasar en vez de esperar para siempre a una
    /// ventana que ya no puede existir.</summary>
    public static bool BlocksRunStart()
    {
        if (IsNamingRun && current == null) Reopen();

        return IsOpen || IsNamingRun;
    }

    /// <summary>Vuelve a dibujar el panel que se perdio con un nombre a medio
    /// escribir. Se llama desde una corrutina y nunca desde `OnDestroy`: Unity
    /// no permite crear objetos mientras se esta destruyendo una escena, y ese
    /// es justamente el caso en el que el panel NO tiene que volver.</summary>
    private static void Reopen()
    {
        GameObject canvasObj = GameObject.Find("Canvas");

        if (canvasObj == null)
        {
            // No hay lienzo: la escena se esta descargando. Se suelta todo
            // para que nadie quede esperando.
            editingSlot = -1;
            namingNewRun = false;
            return;
        }

        GameObject host = new GameObject("PanelDePartidas");
        host.transform.SetParent(canvasObj.transform, false);

        host.AddComponent<SaveSlotPanel>().Build(host);
    }

    /// <summary>La vuelve a habilitar "Empezar de Nuevo": el jugador acaba de
    /// decir que quiere otra partida.</summary>
    public static void AllowAgain()
    {
        alreadyAskedThisSession = false;
    }

    private static bool AnySlotUsed()
    {
        int count = SaveSlots.Count;

        for (int i = 0; i < count; i++)
        {
            if (SaveSlots.Peek(i) != null) return true;
        }

        return false;
    }

    // ===================================================================== UI

    private void Build(GameObject host)
    {
        root = host;

        // Antes de prender nada: este pasa a ser el panel vivo. Si habia otro
        // marcado para destruir, su `OnDestroy` va a ver que ya no es el y no
        // va a tocar el estado de este.
        current = this;

        IsOpen = true;
        MobileTouchHud.HideForStartupSelection();

        RectTransform fullScreen = host.AddComponent<RectTransform>();
        fullScreen.anchorMin = Vector2.zero;
        fullScreen.anchorMax = Vector2.one;
        fullScreen.offsetMin = Vector2.zero;
        fullScreen.offsetMax = Vector2.zero;

        Image dim = host.AddComponent<Image>();
        dim.color = new Color(0.02f, 0.02f, 0.05f, 0.88f);

        // --- el panel: borde claro con relleno adentro, igual que el de pausa
        // El alto que PEDIRIA la lista si no hubiera limite, y el que de verdad
        // se le da. Pasado el tope, la lista scrollea adentro del panel en vez
        // de estirarlo: sin esto, a la sexta ranura el panel llegaba hasta la
        // barra de habilidades de abajo y la tapaba.
        int rows = SaveSlots.Count + 1;
        float contentHeight = (RowHeight + RowSpacing) * rows - RowSpacing;
        float viewHeight = Mathf.Min(contentHeight, MaxListHeight);

        float panelHeight = TitleBarHeight + viewHeight + Padding * 2f;

        GameObject panel = NewUI("Panel", host.transform);

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(PanelWidth, panelHeight);

        panel.AddComponent<Image>().color = PanelBorder;

        GameObject fill = NewUI("PanelFill", panel.transform);

        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(BorderThickness, BorderThickness);
        fillRect.offsetMax = new Vector2(-BorderThickness, -BorderThickness);

        Image fillImage = fill.AddComponent<Image>();
        fillImage.color = PanelFill;
        fillImage.raycastTarget = false;

        BuildTitleBar(panel.transform);
        BuildRows(panel.transform, viewHeight, contentHeight);

        GameplayTimeScale.RequestPause(this);
    }

    private void BuildTitleBar(Transform panel)
    {
        GameObject bar = NewUI("BarraDeTitulo", panel);

        RectTransform rect = bar.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -BorderThickness);
        rect.sizeDelta = new Vector2(-BorderThickness * 2f, TitleBarHeight);

        bar.AddComponent<Image>().color = TitleBar;

        AddLabel(bar.transform, "ELIGE TU PARTIDA", 17, TitleText, TextAnchor.MiddleCenter);
    }

    /// <summary>Las filas, apiladas desde abajo del título.
    ///
    /// Se posicionan a mano en vez de con un `VerticalLayoutGroup`: el panel se
    /// dimensiona a partir de la cantidad de filas (ver `Build`), así que la
    /// altura ya está decidida antes de dibujar nada. Dejarle el reparto a un
    /// layout group fue lo que, en la primera versión, estiró los botones hasta
    /// que el último se salía del panel.</summary>
    /// <summary>La lista de ranuras, adentro de un scroll.
    ///
    /// EL SCROLL NO ES ADORNO: la lista ya no tiene tres filas fijas sino las
    /// que el jugador haya creado, asi que en algun momento no entra. Antes el
    /// panel simplemente crecia, y crecia hacia abajo hasta meterse debajo de
    /// la barra de habilidades — o sea que las ultimas ranuras y el boton de
    /// "PARTIDA NUEVA" quedaban fuera de alcance.
    ///
    /// Movimiento solo vertical y SIN INERCIA: una lista corta de botones con
    /// inercia se pasa de largo y hay que perseguir la fila, que en un menu es
    /// molesto y en este menu es peligroso — el boton de borrar esta ahi al
    /// lado.</summary>
    private void BuildRows(Transform panel, float viewHeight, float contentHeight)
    {
        GameObject viewport = NewUI("Ventana", panel);

        RectTransform viewRect = viewport.GetComponent<RectTransform>();
        viewRect.anchorMin = new Vector2(0f, 1f);
        viewRect.anchorMax = new Vector2(1f, 1f);
        viewRect.pivot = new Vector2(0.5f, 1f);
        viewRect.anchoredPosition = new Vector2(0f, -(TitleBarHeight + Padding));
        viewRect.sizeDelta = new Vector2(-Padding * 2f, viewHeight);

        // El recorte: sin una Mask, las filas de abajo se siguen dibujando por
        // fuera del panel al scrollear.
        Image mask = viewport.AddComponent<Image>();
        mask.color = new Color(0f, 0f, 0f, 0.004f);
        viewport.AddComponent<Mask>().showMaskGraphic = false;

        GameObject content = NewUI("Filas", viewport.transform);

        RectTransform rect = content.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, contentHeight);

        ScrollRect scroll = viewport.AddComponent<ScrollRect>();
        scroll.content = rect;
        scroll.viewport = viewRect;
        scroll.horizontal = false;
        scroll.vertical = contentHeight > viewHeight;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = false;
        scroll.scrollSensitivity = RowHeight;

        float y = 0f;

        // El total se pide UNA vez y se guarda. En la condicion del `for` se
        // volvia a pedir en cada vuelta, y cada pedido recorre el disco.
        int count = SaveSlots.Count;

        for (int i = 0; i < count; i++)
        {
            BuildSlotRow(content.transform, i, y);
            y -= RowHeight + RowSpacing;
        }

        GameObject newRun = AddButton(content.transform, "PARTIDA NUEVA", NewColor, 0f, 1f, y, StartNewSlot);
        newRun.name = "PartidaNueva";
    }

    /// <summary>"PARTIDA NUEVA": reserva la ranura AHORA y te deja ponerle
    /// nombre.
    ///
    /// ANTES NO RESERVABA NADA. Dejaba la ranura activa en -1 y confiaba en que
    /// el guardado automatico encontrara un hueco mas tarde; con las tres
    /// ocupadas no habia hueco, el guardado se iba en silencio y la partida
    /// nueva no se guardaba en ningun lado. Reservar de entrada hace que el
    /// problema no pueda existir: para cuando el jugador cierra este panel, su
    /// ranura ya esta escrita en el disco y ya tiene nombre.</summary>
    private void StartNewSlot()
    {
        // MIENTRAS SE ESCRIBE UN NOMBRE, ESTE BOTON NO HACE NADA. Apretarlo de
        // nuevo reservaria OTRA ranura y movria el modo edicion a ella,
        // dejando la primera bautizada "Ranura N" y abandonada en el disco.
        if (IsNamingRun) return;

        int slot = SaveSlots.CreateSlot();

        if (slot < 0)
        {
            // Se llego al techo de seguridad (`SaveSlots.MaxSlots`). No es algo
            // que el jugador vaya a ver jugando, pero un boton que no responde
            // es un boton roto.
            editingSlot = -1;
            Close();
            return;
        }

        editingSlot = slot;
        namingNewRun = true;

        Rebuild();
    }

    private void BuildSlotRow(Transform parent, int slot, float y)
    {
        const float sideWidth = 42f;

        if (editingSlot == slot)
        {
            BuildEditRow(parent, slot, y, sideWidth);
            return;
        }

        SaveData data = SaveSlots.Peek(slot);
        string name = SaveSlots.NameOf(slot).ToUpper();

        // La fila principal se encoge para dejarle lugar a los DOS botones de
        // la derecha: el lapiz y la X.
        float inset = (sideWidth + RowSpacing) * 2f;

        if (data == null)
        {
            AddButton(parent, name + " — VACÍA", EmptyColor, 0f, 1f, y, () =>
            {
                if (IsNamingRun) return;

                SaveSlots.SetActiveSlot(slot);
                Close();
            }, rightInset: inset);
        }
        else
        {
            string label = name + "   ·   TORRE " + Mathf.RoundToInt(data.TowerFraction * 100f)
                + "%   ·   " + DifficultyName(data.difficulty);

            AddButton(parent, label, SlotColor, 0f, 1f, y, () =>
            {
                if (IsNamingRun) return;

                if (SaveSlots.Load(slot)) ReloadIntoLoadedRun();
            }, rightInset: inset);
        }

        GameObject edit = AddButton(parent, "✎", EditColor, 1f, 1f, y, () =>
        {
            if (IsNamingRun) return;

            editingSlot = slot;

            // Renombrar es una correccion, no el arranque de una partida: al
            // confirmar hay que volver a la lista. Ver `namingNewRun`.
            namingNewRun = false;

            Rebuild();
        }, fixedWidth: sideWidth);

        // `AddButton` con ancho fijo lo pega al borde derecho; el lapiz va una
        // posicion mas a la izquierda, al lado de la X.
        edit.GetComponent<RectTransform>().anchoredPosition =
            new Vector2(-(sideWidth + RowSpacing), y);

        AddButton(parent, "X", DeleteColor, 1f, 1f, y, () =>
        {
            if (IsNamingRun) return;

            SaveSlots.Delete(slot);
            Rebuild();
        }, fixedWidth: sideWidth);
    }

    /// <summary>La fila en modo edicion: un campo de texto y el check verde.
    ///
    /// MIENTRAS ESTA FILA EXISTE, EL RESTO DEL PANEL ESTA INERTE. No se
    /// dibujan distinto —seguirian viendose igual— pero sus botones se van por
    /// un `return` (ver `IsNamingRun` en cada uno). Es la otra mitad del
    /// arreglo de la ventana que se cerraba sola: `Close` se niega a cerrar
    /// con un nombre pendiente, asi que sin esto un clic en otra ranura
    /// cambiaria la ranura activa y NO cerraria — dejando al jugador
    /// escribiendo el nombre de una partida que ya no es la que va a jugar.
    ///
    /// ====================== LA X DE ACA NO BORRA: CANCELA ======================
    ///
    /// Antes no habia X, y por un buen motivo: tener "borrar la partida"
    /// justo donde un segundo antes habia otra cosa es exactamente como se
    /// borran partidas sin querer.
    ///
    /// Pero faltaba la otra mitad. Escribiendo un nombre, el resto del panel
    /// queda inerte (ver mas arriba), asi que el jugador que se arrepentia
    /// —abrio la ranura equivocada, quiso elegir otra partida— no tenia
    /// SALIDA: ni podia tocar otra ranura ni podia cerrar el panel. Solo
    /// confirmar.
    ///
    /// Esta X cancela y vuelve a la lista. No toca el disco: el nombre viejo
    /// se queda como estaba y una ranura nueva sigue vacia. El motivo de no
    /// poner la de borrar sigue en pie — esa no esta.</summary>
    private void BuildEditRow(Transform parent, int slot, float y, float sideWidth)
    {
        GameObject field = NewUI("CampoNombre", parent);

        // Dos botones a la derecha ahora —la X y el check—, asi que el campo
        // se encoge el doble, igual que hace la fila normal con el lapiz y la
        // X.
        float inset = (sideWidth + RowSpacing) * 2f;

        RectTransform rect = field.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(-inset * 0.5f, y);
        rect.sizeDelta = new Vector2(-inset, RowHeight);

        Image background = field.AddComponent<Image>();
        background.color = new Color(0.1f, 0.12f, 0.18f);

        GameObject textObj = NewUI("Texto", field.transform);

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(10f, 0f);
        textRect.offsetMax = new Vector2(-10f, 0f);

        Text text = textObj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = 13;
        text.color = new Color(0.95f, 0.96f, 1f);
        text.alignment = TextAnchor.MiddleLeft;
        text.supportRichText = false;

        InputField input = field.AddComponent<InputField>();
        input.textComponent = text;
        input.text = SaveSlots.NameOf(slot);
        input.characterLimit = 24;
        input.lineType = InputField.LineType.SingleLine;

        // El foco se pone solo: el jugador acaba de pedir renombrar, pedirle
        // ademas que haga clic adentro del campo es un paso de mas.
        input.Select();
        input.ActivateInputField();

        // Enter confirma, igual que el check. Es el reflejo de cualquiera que
        // escribe un nombre en un campo. `onEndEdit` tambien salta al perder el
        // foco, y ahi NO hay que confirmar: por eso se mira la tecla.
        input.onEndEdit.AddListener(value =>
        {
            if (!Input.GetKeyDown(KeyCode.Return) && !Input.GetKeyDown(KeyCode.KeypadEnter)) return;
            Confirm(slot, value);
        });

        AddButton(parent, "✓", ConfirmColor, 1f, 1f, y, () => Confirm(slot, input.text),
            fixedWidth: sideWidth);

        // La X va a la IZQUIERDA del check, en el mismo lugar donde la fila
        // normal pone el lapiz: asi el boton de la derecha es siempre el que
        // confirma, en los dos modos.
        GameObject cancel = AddButton(parent, "X", DeleteColor, 1f, 1f, y,
            CancelNaming, fixedWidth: sideWidth);

        cancel.GetComponent<RectTransform>().anchoredPosition =
            new Vector2(-(sideWidth + RowSpacing), y);
    }

    /// <summary>Sale del modo nombre sin guardar nada.
    ///
    /// NO TOCA EL DISCO a proposito: el nombre que ya tuviera la ranura se
    /// queda como estaba, y una ranura nueva que se estaba por nombrar sigue
    /// vacia. Cancelar tiene que ser seguro o no sirve de salida.</summary>
    private void CancelNaming()
    {
        editingSlot = -1;
        namingNewRun = false;

        Rebuild();
    }

    /// <summary>Guarda el nombre y sale del modo edicion.
    ///
    /// UN NOMBRE VACIO NO SE GUARDA COMO NOMBRE: se deja el campo en blanco,
    /// que es como el disco dice "sin nombre propio", y la ranura vuelve a
    /// mostrarse como "Ranura N". Asi borrar el texto es una forma valida de
    /// volver al nombre por defecto, en vez de quedarse con una fila sin
    /// titulo.</summary>
    private void Confirm(int slot, string value)
    {
        SaveSlots.Rename(slot, (value ?? string.Empty).Trim());

        // SE BAJA LA BANDERA ANTES DE CERRAR, y el orden es obligatorio:
        // `Close` se niega a cerrar mientras haya un nombre pendiente (ver su
        // comentario), asi que dejarla puesta haria que el check no pudiera
        // arrancar la partida.
        bool wasNewRun = namingNewRun;

        editingSlot = -1;
        namingNewRun = false;

        if (!wasNewRun)
        {
            // Renombrar: se vuelve a la lista y el jugador sigue eligiendo.
            Rebuild();
            return;
        }

        // Partida nueva confirmada: recien AHORA empieza. La ranura ya existe
        // en el disco y ya tiene el nombre que el jugador escribio, asi que
        // dejarla activa y cerrar es exactamente lo mismo que hace elegir una
        // ranura vacia de la lista — el mismo camino de siempre, sin una
        // segunda forma de empezar una partida.
        SaveSlots.SetActiveSlot(slot);
        Close();
    }

    /// <summary>Cargar es poner los datos Y volver a armar el nivel con ellos.
    ///
    /// Recargar la escena no es un atajo: es la única forma honesta de que el
    /// mapa, las Grietas, los cofres y las trampas se construyan a partir del
    /// estado recién restaurado. Los generadores leen todo eso en su `Awake`,
    /// así que tienen que volver a nacer.</summary>
    private void ReloadIntoLoadedRun()
    {
        IsOpen = false;
        GameplayTimeScale.Release(this);

        LevelIntroState.Request();

        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    private void Rebuild()
    {
        Destroy(root);

        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null)
        {
            Close();
            return;
        }

        GameObject host = new GameObject("PanelDePartidas");
        host.transform.SetParent(canvasObj.transform, false);

        host.AddComponent<SaveSlotPanel>().Build(host);
    }

    /// <summary>Reafirma la pausa cada cuadro mientras el panel esta arriba.
    ///
    /// NO ES PARANOIA, ES UNA CARRERA PERDIDA — la misma que ya le paso al
    /// cuadro de dialogo del tutorial. `Shop.CloseAll()` corre en su `Start()`
    /// y ahi pone `Time.timeScale = 1f`; el orden entre ese `Start()` y el
    /// momento en que este panel aparece no esta definido. Sin esto, el juego
    /// podia quedar corriendo por detras de la pantalla de seleccion.</summary>
    private void LateUpdate()
    {
        if (IsOpen) GameplayTimeScale.RequestPause(this);
    }

    /// <summary>Si el panel se destruye por cualquier via que no sea `Close`
    /// —una recarga de escena, por ejemplo— la pausa tiene que soltarse igual.
    /// Un juego que arranca congelado para siempre es peor que uno sin
    /// pantalla de seleccion.</summary>
    private void OnDestroy()
    {
        // Ver `current`: un panel que ya fue reemplazado no apaga el estado
        // compartido, porque ese estado ya no es suyo.
        if (current != this) return;

        current = null;
        GameplayTimeScale.Release(this);

        if (!IsOpen) return;

        IsOpen = false;
    }

    private void Close()
    {
        // UN NOMBRE A MEDIO ESCRIBIR BLOQUEA EL CIERRE, y este es el arreglo
        // del bug: la ventana de "PARTIDA NUEVA" se cerraba sola y el tutorial
        // arrancaba mientras el jugador todavia estaba escribiendo.
        //
        // La causa de fondo es que el tutorial espera a `IsOpen` —"existe un
        // panel"— y eso no es la pregunta correcta. La pregunta es si el
        // jugador ya decidio con que partida juega, y mientras escribe un
        // nombre todavia no decidio. Cualquier camino que llegue a cerrar en
        // ese momento —un clic que se cuele, una ranura vacia que se elija
        // sola, una carrera entre el panel y lo que lo mando a aparecer— se
        // choca ahora con este `return`.
        //
        // No es un parche sobre el sintoma: el unico cierre legitimo con un
        // nombre pendiente es el del check, y `Confirm` baja la bandera antes
        // de llamar aca justamente por eso.
        if (IsNamingRun) return;

        // El modo edicion es estatico (sobrevive a `Rebuild`), asi que hay que
        // apagarlo a mano al cerrar: si no, la proxima vez que se abra el panel
        // arrancaria con una ranura en modo edicion sin que nadie lo pidiera.
        editingSlot = -1;
        namingNewRun = false;

        current = null;
        IsOpen = false;
        GameplayTimeScale.Release(this);

        Destroy(root);
    }

    private static string DifficultyName(int difficulty)
    {
        switch ((DifficultyLevel)difficulty)
        {
            case DifficultyLevel.Facil: return "FÁCIL";
            case DifficultyLevel.Dificil: return "DIFÍCIL";
            default: return "NORMAL";
        }
    }

    // ============================================================== utilería

    private static GameObject NewUI(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        return obj;
    }

    /// <summary>Un botón colocado a mano: anclado arriba, a `y` del tope, y
    /// estirado a lo ancho salvo que se le pida un ancho fijo.</summary>
    private static GameObject AddButton(Transform parent, string text, Color color,
        float anchorX, float pivotX, float y, Action onClick,
        float rightInset = 0f, float fixedWidth = 0f)
    {
        GameObject obj = NewUI("Boton", parent);

        RectTransform rect = obj.GetComponent<RectTransform>();

        if (fixedWidth > 0f)
        {
            rect.anchorMin = new Vector2(anchorX, 1f);
            rect.anchorMax = new Vector2(anchorX, 1f);
            rect.pivot = new Vector2(pivotX, 1f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(fixedWidth, RowHeight);
        }
        else
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(-rightInset * 0.5f, y);
            rect.sizeDelta = new Vector2(-rightInset, RowHeight);
        }

        Image background = obj.AddComponent<Image>();
        background.color = color;

        Button button = obj.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(() => onClick?.Invoke());

        AddLabel(obj.transform, text, 13, new Color(0.95f, 0.96f, 1f), TextAnchor.MiddleCenter);

        return obj;
    }

    private static void AddLabel(Transform parent, string content, int size, Color color, TextAnchor anchor)
    {
        GameObject obj = NewUI("Texto", parent);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(8f, 0f);
        rect.offsetMax = new Vector2(-8f, 0f);

        Text label = obj.AddComponent<Text>();
        label.font = UiFont.Pixel;
        label.fontSize = size;
        label.color = color;
        label.alignment = anchor;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
        label.text = content;
    }
}
