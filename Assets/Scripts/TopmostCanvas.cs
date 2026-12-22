using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Canvas en Overlay, por encima del post-proceso.
///
/// ====================== POR QUÉ NO SIRVE EL CANVAS DEL JUEGO ======================
///
/// El Canvas de este juego está en **Screen Space - Camera** (ver
/// `UiAboveWorld`), así que todo lo que cuelga de él lo dibuja la cámara — y
/// el efecto del espejo roto, que es un post-proceso, lo agarra igual que al
/// mundo: sale borroso, corrido y partido en pedazos.
///
/// Para casi todo eso está bien. Pero hay cosas que JUSTAMENTE tienen que
/// poder leerse mientras el cristal está roto:
///
/// - El tablero de emergencia, que es el único lugar donde ver las monedas.
/// - El cartelito de cada pedazo, que explica que clickeándolo se repara.
/// - Lo que dice el reflejo, que es lo que te pide que lo repares. Que el
///   mensaje para arreglar el vidrio salga borroso DETRÁS del vidrio es la
///   peor versión posible del chiste.
///
/// Un Canvas en **Overlay** se compone después de la cámara: el post-proceso
/// no lo toca.
///
/// ====================== Y SE REPARTEN POR ORDEN ======================
///
/// Son varios y se tapan entre sí, así que cada uno pide su número y la
/// escala queda escrita en un solo lado (ver `Order`). El orden también
/// decide quién se come los clics: Unity prueba los Canvas de mayor a menor,
/// así que lo que esté más arriba gana.
/// </summary>
public static class TopmostCanvas
{
    /// <summary>Quién va arriba de quién. En un solo lado para que se pueda
    /// leer la escala entera de un vistazo.</summary>
    public static class Order
    {
        /// <summary>Los pedazos del cristal: tapan el HUD del juego y se
        /// comen sus clics, pero quedan DEBAJO de todo lo demás de acá.</summary>
        public const int Shards = 4900;

        /// <summary>El tablero de emergencia. Por encima de los pedazos, si
        /// no sus botones no se podrían apretar.</summary>
        public const int RepairHud = 5000;

        /// <summary>Lo que dicen el gato, la coneja, el reflejo y la araña:
        /// los globos de `OverlaySpeechBubble`.
        ///
        /// ====================== POR DEBAJO DE LOS CARTELES ======================
        ///
        /// Pedido: "los mensajes motivacionales ya sea de gato, coneja o
        /// sombra hay que ponerlos por debajo en profundidad de las alertas
        /// de mensaje o de la alerta de cambio de ronda".
        ///
        /// Estaba al revés, y había un motivo: lo que dice el reflejo es la
        /// instrucción para reparar el espejo, y un cartel de paso no debería
        /// taparla. Pero son dos cosas de peso distinto. Un globo sigue a
        /// alguien que camina y puede quedar en cualquier parte de la
        /// pantalla; un cartel aparece arriba, dura cuatro segundos y dice
        /// algo que CAMBIA LO QUE HAY QUE HACER AHORA —empezó la ronda de
        /// asalto, te marcó una Grieta—. Si se cruzan, el que tiene que
        /// ganar es el que caduca.
        ///
        /// Y el globo no se pierde: los carteles se van solos, y el reflejo
        /// repite su frase cada veintipico de segundos mientras el espejo
        /// siga roto (ver `MirrorShadePhrases.GapSeconds`).
        ///
        /// Sigue estando POR ENCIMA del tablero de emergencia y de los
        /// pedazos de cristal, que es lo que lo hizo mudarse acá: con el
        /// espejo roto, el globo tiene que leerse.</summary>
        public const int Speech = 5025;

        /// <summary>Los carteles del juego: todo lo que arma
        /// `ScreenBannerFactory`, que por la regla 6.1 es TODO cartel.
        ///
        /// Pedido: "todas las alertas de mensajes deben estar por encima del
        /// efecto espejo roto". Colgaban del Canvas del juego, así que el
        /// post-proceso del cristal los partía igual que al mundo — y un
        /// aviso que no se puede leer no es un aviso.</summary>
        public const int Banner = 5050;

        /// <summary>La ruleta de huevos queda por encima del efecto de espejos
        /// rotos y de los controles que podrían quedar debajo.</summary>
        public const int EggRoulette = 5200;

        public const int TrapSetup = 5175;

        /// <summary>La ventana del bug de la pared.
        ///
        /// POR ENCIMA DEL CRISTAL ROTO porque su chiste entero depende de
        /// que se LEA: es una ventana de sistema operativo fingiendo que el
        /// juego se rompió (ver `BugAlertWindow`), y salir partida en
        /// pedazos detrás del vidrio la convierte en un error de verdad en
        /// vez de uno fingido.
        ///
        /// Y por DEBAJO del menú, que la descarta al abrirse
        /// (`DismissForGameOver`): si el jugador se murió, lo que importa es
        /// el game over.</summary>
        public const int WallBug = 5250;

        /// <summary>El menú (que es también el Game Over) cuando el cristal
        /// está roto. Lo más alto de todo: mientras está abierto, es la
        /// pantalla.</summary>
        public const int Menu = 5300;
    }

    /// <summary>Un Canvas en Overlay con la escala del Canvas del juego.
    ///
    /// HACE FALTA PARA MUDAR COSAS. El Canvas del juego está en
    /// `ConstantPixelSize` con factor 1 —o sea, píxeles de pantalla
    /// directos— y estos de acá en `ScaleWithScreenSize` sobre 960x540. Un
    /// panel armado para el primero y colgado del segundo sale de otro
    /// tamaño y en otro lugar. Copiando la escala, mudarlo no le cambia
    /// nada.</summary>
    public static Canvas GetMatchingGameCanvas(string name, int sortingOrder)
    {
        Canvas canvas = Get(name, sortingOrder, true);
        if (canvas == null) return null;

        GameObject gameCanvasObject = GameObject.Find("Canvas");
        CanvasScaler source = gameCanvasObject != null
            ? gameCanvasObject.GetComponent<CanvasScaler>()
            : null;

        CanvasScaler mine = canvas.GetComponent<CanvasScaler>();
        if (source == null || mine == null) return canvas;

        // CanvasScaler aplicará su cálculo en Update. Igualar también la
        // escala actual evita un salto al reubicar un panel en este mismo frame.
        Canvas sourceCanvas = gameCanvasObject.GetComponent<Canvas>();
        if (sourceCanvas != null) canvas.scaleFactor = sourceCanvas.scaleFactor;

        mine.uiScaleMode = source.uiScaleMode;
        mine.scaleFactor = source.scaleFactor;
        mine.referencePixelsPerUnit = source.referencePixelsPerUnit;
        mine.referenceResolution = source.referenceResolution;
        mine.screenMatchMode = source.screenMatchMode;
        mine.matchWidthOrHeight = source.matchWidthOrHeight;

        return canvas;
    }

    /// <summary>Un Canvas en Overlay con ese nombre y ese orden. Si ya
    /// existe, lo devuelve.</summary>
    public static Canvas Get(string name, int sortingOrder, bool interactive)
    {
        GameObject existing = GameObject.Find(name);

        if (existing != null)
        {
            Canvas found = existing.GetComponent<Canvas>();
            if (found != null) return found;
        }

        GameObject obj = new GameObject(name, typeof(Canvas), typeof(CanvasScaler));

        Canvas canvas = obj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        // ESCALA CON LA PANTALLA, y la referencia es la misma que usa el
        // resto del juego: sin esto, un cartelito de 16 puntos se ve enorme
        // en una ventana chica y diminuto en una grande.
        CanvasScaler scaler = obj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960f, 540f);
        scaler.matchWidthOrHeight = 0.5f;

        if (!interactive) return canvas;

        obj.AddComponent<GraphicRaycaster>();

        // Sin EventSystem el botón se dibuja perfecto y no responde al mouse,
        // que es de los fallos más difíciles de leer en Unity.
        if (EventSystem.current == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
        else if (EventSystem.current.GetComponent<BaseInputModule>() == null)
        {
            EventSystem.current.gameObject.AddComponent<StandaloneInputModule>();
        }

        return canvas;
    }

    /// <summary>Pone un rectángulo de interfaz sobre un punto del mundo.
    /// Devuelve false si todavía no hay cámara.</summary>
    public static bool PlaceAtWorld(RectTransform rect, Canvas canvas, Vector3 worldPoint)
    {
        if (rect == null || canvas == null) return false;

        Camera worldCamera = Camera.main;
        if (worldCamera == null) return false;

        RectTransform canvasRect = canvas.transform as RectTransform;
        if (canvasRect == null) return false;

        Vector3 screenPoint = worldCamera.WorldToScreenPoint(worldPoint);

        // En Overlay la cámara del Canvas es null: eso no es un descuido, es
        // lo que Unity pide para este modo.
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, screenPoint, null, out Vector2 local)) return false;

        Vector2 anchorReference = new Vector2(
            Mathf.Lerp(canvasRect.rect.xMin, canvasRect.rect.xMax, rect.anchorMin.x),
            Mathf.Lerp(canvasRect.rect.yMin, canvasRect.rect.yMax, rect.anchorMin.y));

        rect.anchoredPosition = local - anchorReference;

        return true;
    }
}
