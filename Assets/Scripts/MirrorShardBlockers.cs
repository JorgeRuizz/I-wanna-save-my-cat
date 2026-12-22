using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Un rectángulo por cada pedazo roto, con su cartelito y su clic.
///
/// ====================== HACE TRES COSAS A LA VEZ ======================
///
/// 1. **Dice que se puede reparar.** En modo reparación, cada pedazo lleva un
///    cartelito con el ícono de "pagar para arreglar" y el avance de monedas.
/// 2. **Inutiliza la interfaz que tenga detrás.** Un botón de la Tienda que
///    quedó debajo de un pedazo roto no se puede apretar: el clic lo come
///    este rectángulo. Es también lo justo — si está tapado, no debería
///    poder usarse a ciegas.
/// 3. **Cobra el clic.** Clickear el cartelito paga una moneda de ese pedazo.
///
/// Que sea el mismo objeto no es ahorro, es correctitud: la zona que bloquea,
/// la que se repara y la que muestra el cartelito TIENEN que ser la misma, y
/// con objetos distintos un día se despegan un píxel.
///
/// ====================== VIVEN POR ENCIMA DEL POST-PROCESO ======================
///
/// En un Canvas en Overlay (ver `TopmostCanvas`), no en el del juego. Dos
/// motivos:
///
/// - El cartelito tiene que LEERSE. En el Canvas del juego lo agarraría el
///   efecto del espejo roto y saldría borroso y corrido junto con el pedazo
///   que explica, que es exactamente al revés de lo que sirve.
/// - Los clics siguen funcionando igual. Unity prueba los Canvas de mayor a
///   menor orden, así que estos se comen el clic antes de que llegue al HUD
///   del juego — que es lo que se busca— y a la vez quedan por debajo del
///   tablero de emergencia, cuyos botones tienen que seguir apretándose.
/// </summary>
public class MirrorShardBlockers : MonoBehaviour
{
    private static MirrorShardBlockers instance;

    // ====================== EL CARTEL, REHECHO ======================
    //
    // El primero era una tarjeta con el ícono del espejo rajado y un número.
    // Visto en pantalla con veinte pedazos, no se leía como interfaz: se leía
    // como escombros. Dos razones, y las dos se arreglan tirando cosas:
    //
    // - EL ÍCONO DEL ESPEJO ERA REDUNDANTE. La pantalla ENTERA es el espejo
    //   roto; dibujar un espejito adentro de cada pedazo no agrega nada y
    //   multiplica el ruido por veinte. Queda la moneda, que es la única
    //   mitad que informa: esto cuesta.
    // - EL NÚMERO NO MOSTRABA AVANCE. Decía "faltan 3" y al clic "faltan 2",
    //   que se lee igual de lejos. Los pips —cuadraditos que se llenan— son
    //   el lenguaje que este juego ya usa para los niveles de mejora, y un
    //   pip que se enciende es la confirmación más barata que existe de que
    //   el clic hizo algo.
    //
    // Resultado: una pastilla chata con una moneda y de uno a cinco pips.
    // Ocupa la mitad y dice más.

    /// <summary>Alto de la pastilla, en puntos de interfaz.</summary>
    private const float BadgeHeight = 18f;

    /// <summary>Lado de cada pip y aire entre ellos.</summary>
    private const float PipSize = 7f;
    private const float PipGap = 2f;

    // ====================== Y A PARTIR DE DIEZ, UN NUMERO ======================
    //
    // Pedido: "cuando el coste de reparar una seccion del espejo supere las
    // 10 monedas: el pip del boton solo debe llegar hasta 10 pero despues de
    // eso poner con texto el total (...) si la seccion cuesta 13 habra 10
    // pips y al final del boton que diga 13 (...) si player da clic los
    // mismos 10 pips permaneceran encendidos pero el numero total bajara a
    // 12, asi hasta tener menos o igual a 10 de costo".
    //
    // Un pedazo recien roto cuesta de 1 a 5 monedas (`MirrorShardGrid.
    // MaxPrice`), asi que diez pips alcanzaban de sobra. Lo que los desborda
    // es romper VARIOS espejos sin reparar: cada uno vuelve a ponerle precio
    // a todos los pedazos (ver `MirrorShatterEffect.Reshatter`), y con cinco
    // encima un pedazo puede pedir treinta monedas. Treinta cuadraditos de
    // siete pixeles son doscientos setenta: mas ancho que el pedazo que
    // explican.
    //
    // ====================== LOS PIPS SON LAS ULTIMAS DIEZ MONEDAS ======================
    //
    // Esa es la regla, y es lo que hace que el numero y los pips digan lo
    // mismo en vez de pelearse. Mientras falten mas de diez, los diez pips
    // estan apagados —todavia no entraste en la recta final— y el numero
    // lleva la cuenta de verdad. Al llegar a diez el numero se va y los pips
    // empiezan a encenderse de a uno, que es exactamente lo que hacian antes
    // y lo que sigue haciendo un pedazo barato.
    //
    // La alternativa era que los pips contaran LO PAGADO tambien en el
    // desborde: un pedazo de 13 con una moneda puesta mostraria un pip
    // encendido y el numero 12, dos cifras distintas para la misma pregunta.
    private const int MaxPips = 10;

    /// <summary>Lo que ocupa el numero al final de la pastilla. Da para dos
    /// cifras, que es todo lo que puede llegar a hacer falta: el precio mas
    /// caro posible son cinco monedas por cinco espejos apilados.</summary>
    private const float CountWidth = 18f;
    private const float CountGap = 3f;

    private const float CoinSize = 12f;
    private const float BadgePadding = 5f;

    /// <summary>El fondo del cartel, SEMITRANSPARENTE: el pedazo roto ya se
    /// oscurece por su cuenta en el shader, así que la pastilla no necesita
    /// tapar nada para leerse.</summary>
    private static readonly Color Badge = new Color(0.06f, 0.05f, 0.09f, 0.62f);
    private static readonly Color BadgeEdge = new Color(0.86f, 0.72f, 0.36f, 0.55f);
    private static readonly Color Gold = new Color(1f, 0.86f, 0.35f);

    /// <summary>Pip pagado y pip pendiente.
    ///
    /// EL PENDIENTE TIENE QUE VERSE. La primera versión lo dejaba en blanco
    /// al 18% de opacidad, razonando que lo importante era cuánto llevabas
    /// pagado y que el hueco se deducía solo. En pantalla no se deducía nada:
    /// los pips sin pagar eran invisibles y la pastilla se leía como una
    /// cajita vacía, como si fuera un espacio reservado para un precio que
    /// nunca llegó.
    ///
    /// Un pip pendiente ES información —"esto te va a costar cuatro"— y para
    /// darla tiene que estar a la vista. Ahora es un gris azulado sólido, que
    /// contrasta contra el fondo oscuro de la pastilla y a la vez no compite
    /// con el dorado de los pagados.</summary>
    private static readonly Color PipPaid = new Color(1f, 0.84f, 0.3f);
    private static readonly Color PipDue = new Color(0.46f, 0.50f, 0.62f, 0.95f);

    private class Cell
    {
        public Image Blocker;
        public GameObject BadgeRoot;
        public Image[] Pips;

        /// <summary>El numero del final, o null si el pedazo nunca paso de
        /// diez monedas y por lo tanto no lo necesita.</summary>
        public Text Count;
    }

    private readonly List<Cell> cells = new List<Cell>();

    private MirrorShardGrid grid;

    public static void Rebuild()
    {
        Clear();

        MirrorShardGrid source = MirrorShatterEffect.Grid;
        if (source == null) return;

        Canvas canvas = TopmostCanvas.Get("CanvasPedazosEspejo",
            TopmostCanvas.Order.Shards, true);
        if (canvas == null) return;

        GameObject root = new GameObject("PedazosDeEspejo", typeof(RectTransform));
        root.transform.SetParent(canvas.transform, false);

        RectTransform rootRect = (RectTransform)root.transform;
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        // EL COMPONENTE VA EN EL CANVAS Y NO EN LA RAIZ que apaga: un
        // `MonoBehaviour` apagado junto con su objeto deja de correr su
        // `Update`, asi que nunca podria volver a prenderse.
        instance = canvas.gameObject.AddComponent<MirrorShardBlockers>();
        instance.self = rootRect;
        instance.Build(rootRect, source);
    }

    /// <summary>Los arma si faltan. Barato: con los bloqueadores puestos no
    /// hace nada.</summary>
    public static void EnsureBuilt()
    {
        if (instance != null) return;
        if (MirrorShatterEffect.Grid == null) return;

        Rebuild();
    }

    public static void Clear()
    {
        MobileMirrorHudLayer.Restore();
        if (instance == null) return;

        // Se borra la raiz de los pedazos y el componente, pero NO el Canvas:
        // lo comparte con quien lo pida despues (ver `TopmostCanvas`).
        if (instance.self != null) Destroy(instance.self.gameObject);
        Destroy(instance);

        instance = null;
    }

    public static void Refresh()
    {
        if (instance != null) instance.Apply();
    }

    /// <summary>En modo reparación, una sección pendiente consume los clics
    /// del mundo para evitar que un intento de pagar lance una flecha o un
    /// ataque. Las secciones ya reparadas dejan volver al combate.</summary>
    public static bool IsUnrepairedUnder(RectTransform rect)
    {
        if (!MirrorShatterEffect.Active || rect == null) return false;
        Canvas canvas = rect.GetComponentInParent<Canvas>();
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera : null;
        Vector2 point = RectTransformUtility.WorldToScreenPoint(
            camera, rect.TransformPoint(rect.rect.center));
        return IsUnrepairedAt(point);
    }

    public static bool IsUnrepairedAt(Vector2 screenPosition)
    {
        MirrorShardGrid current = MirrorShatterEffect.Grid;
        if (current == null || Screen.width <= 0 || Screen.height <= 0) return false;
        int index = current.IndexAt(new Vector2(screenPosition.x / Screen.width,
            screenPosition.y / Screen.height));
        return index >= 0 && index < current.Count && !current.Shards[index].Repaired;
    }

    public static bool BlocksCombatAt(Vector2 screenPosition)
    {
        if (!MirrorRepairHud.CanRepair) return false;

        MirrorShardGrid current = MirrorShatterEffect.Grid;
        if (current == null || current.Columns <= 0 || current.Rows <= 0
            || Screen.width <= 0 || Screen.height <= 0)
            return false;

        Vector2 viewport = new Vector2(
            screenPosition.x / Screen.width,
            screenPosition.y / Screen.height);
        int index = current.IndexAt(viewport);

        return index >= 0 && index < current.Count && !current.Shards[index].Repaired;
    }

    private RectTransform self;

    /// <summary>Los carteles de aviso que hay en pantalla ahora.</summary>
    private readonly List<Rect> alerts = new List<Rect>();

    private void Update()
    {
        // ====================== CON EL MENU ABIERTO, FUERA ======================
        //
        // Los bloqueadores estan en un Canvas por encima del juego, asi que
        // con el Game Over abierto quedaban tapando sus botones: el jugador
        // veia "Continuar" y el clic se lo comia un pedazo de espejo.
        //
        // Se apagan enteros, pastillas incluidas — reparar es algo que se
        // hace jugando, no desde el menu de muerte, y veinte pastillas
        // flotando sobre el resumen de la partida serian ruido.
        MobileMirrorHudLayer.Refresh();
        if (self == null) return;

        bool hidden = FullScreenPanels.AnyOpen;
        if (self.gameObject.activeSelf == hidden) self.gameObject.SetActive(!hidden);
        if (hidden) return;

        HideBadgesUnderAlerts();
    }

    /// <summary>Esconde la pastilla de los pedazos que tengan un cartel de
    /// aviso encima.
    ///
    /// ====================== SOLO ESOS, NO TODOS ======================
    ///
    /// El aviso de "SE ROMPIÓ EL ESPEJO" se dibuja DEBAJO del efecto del
    /// cristal, y así queda bien: se lee como algo que pasa detrás del
    /// vidrio. Lo que no funcionaba era la pastilla del pedazo que le toca
    /// atrás — se le montaba justo encima del texto y las dos cosas se
    /// volvían ilegibles.
    ///
    /// Se esconde ESA sola. Apagarlas todas mientras hay un aviso dejaría
    /// tres segundos sin forma de reparar nada, y el aviso aparece
    /// justamente en el momento en que el jugador más quiere empezar.
    ///
    /// LA COMPARACIÓN ES EN PIXELES DE PANTALLA porque el cartel vive en el
    /// Canvas del juego y los pedazos en uno en Overlay: la pantalla es el
    /// único sistema de coordenadas que los dos comparten. Las celdas son
    /// fracciones exactas de la pantalla, así que su rectángulo sale de una
    /// multiplicación y no hay nada que convertir.</summary>
    private void HideBadgesUnderAlerts()
    {
        if (grid == null) return;

        // ====================== Y MIENTRAS TE REVIVEN, NINGUNA ======================
        //
        // El gato baja, te deja en el piso y te dice algo. En ese rato el
        // jugador no controla nada, así que veinticinco pastillas de "pagá
        // acá" encima de la cinemática son puro estorbo — y el globo del gato
        // se mueve con él, así que esconder solo las que choca no alcanzaría:
        // taparía unas distintas cada cuadro.
        bool reviving = RespawnCatCinematic.IsPlaying;

        AbilityUnlockBanner.CollectScreenRects(alerts);

        float cellWidth = Screen.width / (float)grid.Columns;
        float cellHeight = Screen.height / (float)grid.Rows;

        for (int i = 0; i < cells.Count && i < grid.Count; i++)
        {
            Cell cell = cells[i];
            if (cell == null || cell.BadgeRoot == null) continue;
            if (grid.Shards[i].Repaired) continue;

            if (!MirrorRepairHud.CanRepair || reviving)
            {
                if (cell.BadgeRoot.activeSelf) cell.BadgeRoot.SetActive(false);
                continue;
            }

            int column = i % grid.Columns;
            int row = i / grid.Columns;

            Rect cellRect = new Rect(column * cellWidth, row * cellHeight,
                cellWidth, cellHeight);

            bool covered = false;

            for (int a = 0; a < alerts.Count; a++)
            {
                if (!alerts[a].Overlaps(cellRect)) continue;

                covered = true;
                break;
            }

            if (cell.BadgeRoot.activeSelf == covered)
                cell.BadgeRoot.SetActive(!covered);
        }
    }

    private void Build(RectTransform parent, MirrorShardGrid source)
    {
        grid = source;

        for (int row = 0; row < grid.Rows; row++)
        {
            for (int column = 0; column < grid.Columns; column++)
            {
                cells.Add(BuildCell(parent, row, column));
            }
        }

        Apply();
    }

    private Cell BuildCell(RectTransform parent, int row, int column)
    {
        int index = row * grid.Columns + column;

        GameObject obj = new GameObject("Pedazo" + index,
            typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(column / (float)grid.Columns, row / (float)grid.Rows);
        rect.anchorMax = new Vector2((column + 1) / (float)grid.Columns,
            (row + 1) / (float)grid.Rows);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image blocker = obj.GetComponent<Image>();

        // INVISIBLE PERO PRESENTE. Un alfa de cero no recibe clics en Unity,
        // así que se le deja un pelo de color: es lo que lo mantiene
        // clickeable sin que se vea un recuadro encima del juego.
        blocker.color = new Color(1f, 1f, 1f, 0.004f);
        blocker.raycastTarget = true;

        // ====================== Y TODA LA SECCION REPARA ======================
        //
        // Este rectangulo ya cubria la seccion entera y ya se comia el clic
        // para que no saliera una flecha. Lo unico que hacia falta era que,
        // ademas de comerselo, HICIERA ALGO con el.
        //
        // Antes habia que acertarle a la pastilla —un circulito en el medio
        // del pedazo— con el espejo roto encima, que es justo cuando peor se
        // ve. La pastilla se queda igual: ahora dice CUANTO falta pagar, no
        // es el unico lugar donde se puede hacer clic.
        //
        // Sale por el MISMO `Pay` que la pastilla, asi que el cobro, el
        // destello y el final del ultimo pedazo son exactamente los mismos.
        int paraElClic = index;
        Button repararTodo = obj.AddComponent<Button>();
        repararTodo.transition = Selectable.Transition.None;
        repararTodo.targetGraphic = blocker;
        repararTodo.onClick.AddListener(() => Pay(paraElClic));

        // ====================== TAPA, PERO NO SE APRIETA ======================
        //
        // El pedazo entero sigue comiéndose los clics para inutilizar el HUD
        // que tenga detrás, pero YA NO ES EL BOTÓN DE PAGAR: el botón es la
        // pastilla, y nada más.
        //
        // Antes el pedazo entero cobraba, y eso rompía el juego de dos
        // maneras a la vez: un clic en cualquier parte de la pantalla pagaba
        // una moneda sin querer, y —peor— el arco y la daga preguntan
        // `IsPointerOverGameObject` antes de atacar, así que con la pantalla
        // cubierta de bloqueadores no se podía ni disparar ni dar un dagazo.
        // El juego se quedaba sin ataques mientras el espejo estuviera roto.
        //
        // La marca es lo que le dice al ataque que esto no cuenta como
        // interfaz (ver `PointerOverUi`).
        obj.AddComponent<ClickThroughMarker>();

        Cell cell = new Cell { Blocker = blocker };
        BuildBadge(rect, cell, grid.Shards[index].Price, index);

        return cell;
    }

    /// <summary>La pastilla: una moneda, hasta diez pips y —si el pedazo
    /// cuesta más que eso— el número de lo que falta. Es el control de pago y
    /// solo aparece durante el modo reparación.</summary>
    private void BuildBadge(RectTransform parent, Cell cell, int price, int index)
    {
        int pips = Mathf.Min(price, MaxPips);
        bool overflows = price > MaxPips;

        float width = BadgeWidth(pips, overflows);

        GameObject badge = new GameObject("Cartel", typeof(RectTransform), typeof(Image));
        badge.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)badge.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(width, BadgeHeight);
        // El minimapa y la palanca ocupan la esquina inferior izquierda en móvil.
        if (InputMode.IsTouch && index == 0)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-4f, 0f);
        }

        // LA PASTILLA ES EL BOTÓN, y la única parte que paga. Su fondo recibe
        // el clic; el ícono y los pips no, así toda la pastilla se comporta
        // como una sola pieza.
        Image background = badge.GetComponent<Image>();
        background.color = Badge;
        background.raycastTarget = true;

        int captured = index;

        Button button = badge.AddComponent<Button>();
        button.targetGraphic = background;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => Pay(captured));

        Outline border = badge.AddComponent<Outline>();
        border.effectColor = BadgeEdge;
        border.effectDistance = new Vector2(1f, -1f);

        GameObject coinObject = new GameObject("Moneda", typeof(RectTransform));
        coinObject.transform.SetParent(badge.transform, false);

        RectTransform coinRect = (RectTransform)coinObject.transform;
        coinRect.anchorMin = new Vector2(0f, 0.5f);
        coinRect.anchorMax = new Vector2(0f, 0.5f);
        coinRect.pivot = new Vector2(0f, 0.5f);
        coinRect.anchoredPosition = new Vector2(BadgePadding, 0f);
        coinRect.sizeDelta = new Vector2(CoinSize, CoinSize);

        Image coin = coinObject.AddComponent<Image>();
        coin.sprite = QuickShopIconFactory.Coin(16, Gold);
        coin.raycastTarget = false;

        cell.Pips = new Image[pips];

        for (int i = 0; i < pips; i++)
        {
            GameObject pip = new GameObject("Pip" + i, typeof(RectTransform));
            pip.transform.SetParent(badge.transform, false);

            RectTransform pipRect = (RectTransform)pip.transform;
            pipRect.anchorMin = new Vector2(0f, 0.5f);
            pipRect.anchorMax = new Vector2(0f, 0.5f);
            pipRect.pivot = new Vector2(0f, 0.5f);
            pipRect.anchoredPosition = new Vector2(
                BadgePadding + CoinSize + 4f + i * (PipSize + PipGap), 0f);
            pipRect.sizeDelta = new Vector2(PipSize, PipSize);

            Image image = pip.AddComponent<Image>();
            image.color = PipDue;
            image.raycastTarget = false;

            cell.Pips[i] = image;
        }

        if (overflows) cell.Count = BuildCount(badge.transform, pips);

        cell.BadgeRoot = badge;
    }

    /// <summary>Lo que mide la pastilla con esos pips, con número o sin él.
    ///
    /// Se calcula en un solo lado porque se pide en dos momentos distintos:
    /// al armarla y cada vez que el número se va (ver `Apply`). Dos cuentas
    /// iguales escritas aparte terminan distintas.</summary>
    private static float BadgeWidth(int pips, bool withCount)
    {
        float pipsWidth = pips * PipSize + Mathf.Max(0, pips - 1) * PipGap;
        float extra = withCount ? CountGap + CountWidth : 0f;

        return BadgePadding * 2f + CoinSize + 4f + pipsWidth + extra;
    }

    /// <summary>El número del final: cuántas monedas faltan de verdad.
    ///
    /// EN DORADO Y NO EN BLANCO, el mismo oro de la moneda y de los pips
    /// pagados. El número no es un dato aparte de los pips: es su
    /// continuación — lo que no entró en la fila.</summary>
    private static Text BuildCount(Transform parent, int pips)
    {
        GameObject obj = new GameObject("Cuenta", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(
            BadgePadding + CoinSize + 4f + pips * (PipSize + PipGap) + CountGap - PipGap,
            0f);
        rect.sizeDelta = new Vector2(CountWidth, BadgeHeight);

        Text count = obj.AddComponent<Text>();
        count.font = UiFont.Pixel;
        count.fontSize = 12;
        count.fontStyle = FontStyle.Bold;
        count.color = PipPaid;
        count.alignment = TextAnchor.MiddleCenter;
        count.raycastTarget = false;
        count.horizontalOverflow = HorizontalWrapMode.Overflow;

        return count;
    }

    private void Pay(int index)
    {
        if (grid == null || !MirrorRepairHud.CanRepair) return;
        if (!grid.PayOne(index)) return;

        AfterPaying(index);
    }

    /// <summary>Lo que pasa DESPUES de que una moneda entró, venga de quien
    /// venga: el destello, los pips al día y, si fue la última, el final.
    ///
    /// Separado del cobro para que el Gato pueda reparar por el mismo camino
    /// (ver `PayAsCat`). Lo único que lo diferencia del clic del jugador es
    /// de qué bolsillo sale la moneda; todo lo demás tiene que ser idéntico o
    /// su reparación se vería distinta de la de uno.</summary>
    private void AfterPaying(int index)
    {
        MirrorShardFx.Spark(index, grid);

        Apply();

        // El último pedazo: arranca el pegamento desvaneciéndose y, cuando
        // termine, el espejo vuelve a estar entero.
        if (grid.AllRepaired) MirrorGlueFade.Begin(grid);
    }

    // ====================== LO QUE EL GATO NECESITA SABER ======================
    //
    // Tres preguntas, y ninguna le pertenece a el: cual pedazo sigue roto,
    // donde esta en la pantalla, y como se paga sin cobrarle al jugador. Las
    // tres las contesta esta clase porque es la que tiene la grilla y los
    // rectangulos; el Gato solo camina y aprieta (ver `CatMirrorRepair`).

    /// <summary>El pedazo roto MAS CERCA de ese punto de pantalla, o -1 si
    /// ya no queda ninguno.
    ///
    /// El mas cercano y no el primero de la lista: recorriendolos por indice,
    /// el Gato cruzaria la pantalla entera entre un pedazo y el siguiente. Un
    /// gato que repara va al que tiene al lado.</summary>
    public static int NearestPending(Vector2 screenPoint)
    {
        if (instance == null || instance.grid == null) return -1;

        int best = -1;
        float bestDistance = float.PositiveInfinity;

        for (int i = 0; i < instance.cells.Count && i < instance.grid.Count; i++)
        {
            if (instance.grid.Shards[i].Repaired) continue;

            RectTransform rect = BadgeAt(i);
            if (rect == null) continue;

            float distance = ((Vector2)rect.position - screenPoint).sqrMagnitude;
            if (distance >= bestDistance) continue;

            bestDistance = distance;
            best = i;
        }

        return best;
    }

    /// <summary>El rectángulo del pedazo. Su centro es donde está el botón de
    /// reparar, así que es a donde el Gato camina.
    ///
    /// SE DEVUELVE EL BLOQUEADOR Y NO LA PASTILLA, aunque el botón sea la
    /// pastilla: la pastilla se apaga fuera del modo reparación y un objeto
    /// apagado no tiene posición útil. El bloqueador cubre la sección entera
    /// y está siempre, y los dos comparten centro.</summary>
    public static RectTransform BadgeAt(int index)
    {
        if (instance == null || index < 0 || index >= instance.cells.Count) return null;

        Cell cell = instance.cells[index];
        if (cell == null || cell.Blocker == null) return null;

        return (RectTransform)cell.Blocker.transform;
    }

    /// <summary>Un clic del Gato: paga sin tocar la cartera del jugador y
    /// sigue exactamente el mismo camino que un clic suyo.</summary>
    public static bool PayAsCat(int index)
    {
        if (instance == null || instance.grid == null) return false;
        if (!instance.grid.PayOneAsGift(index)) return false;

        instance.AfterPaying(index);
        return true;
    }

    /// <summary>Apaga los pedazos ya pagados —dejan de tapar los clics y
    /// pierden el cartelito— y pone al día lo que falta en los demás.</summary>
    private void Apply()
    {
        if (grid == null) return;

        for (int i = 0; i < cells.Count && i < grid.Count; i++)
        {
            Cell cell = cells[i];
            if (cell == null) continue;

            MirrorShardGrid.Shard shard = grid.Shards[i];
            bool pending = !shard.Repaired;

            if (cell.Blocker != null)
            {
                cell.Blocker.raycastTarget = pending;
                cell.Blocker.enabled = pending;
            }

            bool showRepairButton = pending && MirrorRepairHud.CanRepair;
            if (cell.BadgeRoot != null && cell.BadgeRoot.activeSelf != showRepairButton)
                cell.BadgeRoot.SetActive(showRepairButton);

            if (!pending || cell.Pips == null) continue;

            // ====================== LOS PIPS SON LAS ULTIMAS DIEZ ======================
            //
            // `lit` sale de lo que FALTA y no de lo pagado, y para un pedazo
            // de diez o menos da exactamente lo mismo que antes —faltan tres
            // de cinco es lo mismo que pagaste dos—. Lo que cambia es el
            // pedazo caro: con trece pendientes, `Min(13, 10)` tapa los diez
            // pips y ninguno se enciende hasta que la cuenta baje a diez.
            int remaining = Mathf.Max(0, shard.Price - shard.Paid);
            int lit = cell.Pips.Length - Mathf.Min(remaining, cell.Pips.Length);

            for (int pip = 0; pip < cell.Pips.Length; pip++)
            {
                if (cell.Pips[pip] == null) continue;

                cell.Pips[pip].color = pip < lit ? PipPaid : PipDue;
            }

            if (cell.Count == null) continue;

            // EL NUMERO SE VA AL ENTRAR EN LOS DIEZ, y la pastilla se aprieta
            // con él: dejar el hueco sería dejar un sitio reservado para algo
            // que ya no vuelve. Y que se angoste es además el aviso de que
            // este pedazo ya entra en el botón.
            bool showCount = remaining > cell.Pips.Length;
            string text = showCount ? remaining.ToString() : string.Empty;

            if (cell.Count.text == text) continue;

            cell.Count.text = text;

            RectTransform badgeRect = (RectTransform)cell.BadgeRoot.transform;
            badgeRect.sizeDelta = new Vector2(
                BadgeWidth(cell.Pips.Length, showCount), BadgeHeight);
        }
    }
}
