using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Tilemaps;

/// <summary>
/// Minimapa de la esquina superior izquierda, abajo del resto del HUD del
/// jugador (`TopHud`/`ArrowTypeHud`). Se arma 100% por código, igual que el
/// resto de la UI nueva — `Shop.Start()` lo agrega solo, no hace falta nada
/// en el Editor.
///
/// Se evaluó la otra opción (una segunda cámara alejada renderizando a una
/// RenderTexture) y se descartó: el proyecto usa el pipeline built-in, así
/// que esa cámara re-renderizaría la escena ENTERA —tilemaps y todos los
/// enemigos— en cada frame, justo lo que este juego ya sufrió con muchos
/// enemigos en pantalla. Además los enemigos saldrían como sus sprites
/// reales en miniatura (ilegibles a ese tamaño) en vez de puntos de colores,
/// y haría falta crear a mano la cámara y la RenderTexture en el Editor.
///
/// Acá en cambio el mapa se hornea UNA SOLA VEZ a una textura chiquita (1
/// píxel por celda) en `Start`, aprovechando que el nivel se genera una vez
/// y no cambia más. Por frame solo se mueven unos pocos puntos, que es
/// baratísimo. La lista de qué dibujar se rearma cada `refreshInterval` (no
/// todos los frames: `FindObjectsOfType` es caro); las POSICIONES sí se
/// actualizan siempre, así nada se ve a los saltos.
/// </summary>
public class Minimap : MonoBehaviour
{
    [Header("Ubicación y tamaño (en píxeles de UI)")]
    [Tooltip("Desde la esquina inferior IZQUIERDA. Esa esquina está libre: la barra de compra rápida va abajo al centro y el resto del HUD arriba.")]
    [SerializeField] private Vector2 anchoredPosition = new Vector2(10f, 10f);
    [Tooltip("Lado del minimapa (es cuadrado). 137 es el mismo ancho TOTAL que el HUD de stats de arriba (TopHud: barWidth 125 + 12 de padding), que es el punto medio entre lo que medían antes (162 y 112). Los dos están anclados en x=10, así que con el mismo total quedan alineados por los dos bordes. Si cambiás uno, cambiá el otro.")]
    [SerializeField] private float viewSize = 137f;
    [Tooltip("Cuántos píxeles de UI mide cada celda del mapa. Más alto = más zoom y menos mapa a la vista.")]
    [SerializeField] private float cellPixels = 4f;
    [SerializeField] private float borderThickness = 3f;

    [Header("Colores del terreno")]
    [SerializeField] private Color wallColor = new Color(0.16f, 0.17f, 0.24f, 1f);
    [SerializeField] private Color floorColor = new Color(0.42f, 0.47f, 0.58f, 1f);
    [SerializeField] private Color holeColor = new Color(0.04f, 0.04f, 0.07f, 1f);
    [SerializeField] private Color frameColor = new Color(0.05f, 0.05f, 0.08f, 0.92f);
    [SerializeField] private Color borderColor = new Color(0.75f, 0.68f, 0.35f, 0.9f);

    [Header("Colores de los puntos")]
    [SerializeField] private Color playerColor = new Color(0.3f, 1f, 0.35f);
    [SerializeField] private Color enemyColor = new Color(1f, 0.22f, 0.2f);
    [Tooltip("Los convertidos por una Flecha de Luz. Verde, que es como este juego dice que algo esta de tu lado (la barra de vida de un aliado y el Centro de Energia hablan el mismo idioma). Mas apagado y mas azulado que el verde del jugador, y encima el punto es mas chico: el propio tiene que seguir siendo el unico que se encuentra de un vistazo.")]
    [SerializeField] private Color allyColor = new Color(0.2f, 0.85f, 0.5f);
    [SerializeField] private Color lootColor = new Color(1f, 0.85f, 0.25f);
    [SerializeField] private Color chestColor = new Color(0.95f, 0.6f, 0.2f);
    [SerializeField] private Color riftColor = new Color(0.72f, 0.4f, 1f);
    [SerializeField] private Color exitColor = new Color(0.35f, 0.85f, 1f);

    [Header("Tamaño de los puntos")]
    [SerializeField] private float dotSize = 5f;
    [SerializeField] private float playerDotSize = 7f;

    [Header("Vista ampliada")]
    [Tooltip("La tecla que alterna entre el minimapa de la esquina y el mapa grande centrado. En el grande se ve el nivel entero (lo explorado) de una sola mirada.")]
    [SerializeField] private KeyCode expandKey = KeyCode.M;
    [Tooltip("Lado del mapa ampliado, en píxeles de UI.")]
    [SerializeField] private float expandedViewSize = 430f;

    [Header("Niebla y zonas oscuras")]
    [Tooltip("Lo que todavía no se caminó. Mismo color que el fondo del marco: lo no visitado no es 'pared', es 'no sé'.")]
    [SerializeField] private Color unknownColor = new Color(0.05f, 0.05f, 0.08f, 1f);
    [Tooltip("Habitaciones a oscuras ya descubiertas pero sin iluminar: visitadas, pero pendientes. Violeta apagado para que no se confunda ni con pared ni con hueco.")]
    [SerializeField] private Color darkRoomColor = new Color(0.30f, 0.22f, 0.44f, 0.85f)             ;
    [Tooltip("Hasta cuántas celdas alrededor del jugador se destapa el mapa al caminar. Parecido a lo que la cámara deja ver.")]
    [SerializeField] private int revealRadius = 9;

    [Header("Rendimiento")]
    [Tooltip("Cada cuánto se vuelve a buscar qué hay en el mapa. Las posiciones se actualizan todos los frames igual; esto es solo el FindObjectsOfType, que es lo caro.")]
    [SerializeField] private float refreshInterval = 0.4f;
    [Tooltip("Tope duro de puntos dibujados a la vez — con una ronda grande y mucho loot tirado, dibujarlos todos no aporta nada y cuesta.")]
    [SerializeField] private int maxDots = 160;
    [Tooltip("Tope aparte para el loot suelto. Va primero que los enemigos en la lista, así que sin este sub-tope un piso lleno de monedas podría comerse todo el presupuesto y dejar sin dibujar a los enemigos, que es lo que de verdad importa ver.")]
    [SerializeField] private int maxLootDots = 50;

    private struct Marker
    {
        public Transform target;
        public Color color;
        public float size;
    }

    private Tilemap wallsTilemap;
    private Tilemap holesTilemap;
    private Transform player;

    private RectTransform content;
    private GameObject frameRoot;
    private GameObject menuPanel;
    private GameObject shopPanel;
    private BoundsInt mapBounds;

    private readonly List<Marker> markers = new List<Marker>();
    private readonly List<Image> dotPool = new List<Image>();
    private float refreshTimer;

    private RectTransform frameRect;
    private bool expanded;

    // ====================== EL MINIMAPA ES AHORA UN CONTROL ======================
    //
    // En el celular el recuadro del minimapa es la palanca de movimiento: el
    // dedo se apoya encima y arrastra (ver `MobileMoveStick`). El joystick
    // vive en otro Canvas —el de los controles tactiles— asi que necesita
    // saber donde esta y cuanto mide ESTE recuadro, que ademas cambia de
    // tamanio y de esquina al ampliarse.
    //
    // Se expone el rectangulo y no una copia de sus numeros: copiados, el dia
    // que el minimapa se mueva el joystick se queda donde estaba.
    private static Minimap live;

    /// <summary>El recuadro del minimapa de esta escena, o null.</summary>
    public static RectTransform FrameRect =>
        live != null ? live.frameRect : null;

    /// <summary>Si esta ampliado al centro de la pantalla.</summary>
    public static bool IsExpanded => live != null && live.expanded;

    private bool[] visited;
    private Texture2D fogTexture;
    private bool fogDirty;

    /// <summary>Los píxeles de UI por celda de AHORA: en la esquina manda el
    /// zoom del Inspector; ampliado, el que haga entrar el nivel entero.</summary>
    private float CurrentCellPixels => expanded
        ? (expandedViewSize - borderThickness * 2f)
            / Mathf.Max(1, Mathf.Max(mapBounds.size.x, mapBounds.size.y))
        : cellPixels;

    private void Start()
    {
        GameObject wallsObj = GameObject.Find("Tilemap");
        if (wallsObj != null) wallsTilemap = wallsObj.GetComponent<Tilemap>();

        GameObject holesObj = GameObject.Find("Tilemap - Holes");
        if (holesObj != null) holesTilemap = holesObj.GetComponent<Tilemap>();

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        GameObject canvasObj = GameObject.Find("Canvas");
        if (wallsTilemap == null || canvasObj == null)
        {
            enabled = false;
            return;
        }

        menuPanel = UiFind.InCanvas("MenuPanel");
        shopPanel = UiFind.InCanvas("ShopPanel");

        BuildUI(canvasObj.transform);

        live = this;
        RefreshMarkers();
    }

    /// <summary>Hornea el terreno a una textura de 1 píxel por celda. Corre
    /// una sola vez: el nivel se genera en el `Awake` del
    /// `ProceduralLevelGenerator` (que va con `DefaultExecutionOrder(-1000)`,
    /// o sea bien antes que este `Start`) y de ahí en más no cambia.</summary>
    private Sprite BakeTerrain()
    {
        mapBounds = wallsTilemap.cellBounds;
        int w = Mathf.Max(1, mapBounds.size.x);
        int h = Mathf.Max(1, mapBounds.size.y);

        // GetTilesBlock en vez de GetTile celda por celda — son varios miles
        // de celdas y en bloque es una sola llamada por tilemap.
        TileBase[] walls = wallsTilemap.GetTilesBlock(mapBounds);
        TileBase[] holes = holesTilemap != null ? holesTilemap.GetTilesBlock(mapBounds) : null;

        Color[] pixels = new Color[w * h];
        for (int i = 0; i < pixels.Length && i < walls.Length; i++)
        {
            if (holes != null && i < holes.Length && holes[i] != null) pixels[i] = holeColor;
            else if (walls[i] != null) pixels[i] = wallColor;
            else pixels[i] = floorColor;
        }

        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels(pixels);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 1f);
    }

    private void OnDestroy()
    {
        if (live == this) live = null;
    }

    /// <summary>Su esquina de siempre, mas la inclinacion de la composicion
    /// hacia la derecha (ver `HudLean`). En un metodo porque el minimapa se
    /// planta en DOS sitios —al armarse y al volver del mapa grande— y si uno
    /// de los dos se olvidara del corrimiento, el minimapa saltaria de lugar al
    /// cerrar el mapa.</summary>
    private Vector2 HomeCorner()
    {
        return anchoredPosition + Vector2.right * HudLean.For(this);
    }

    private void BuildUI(Transform canvas)
    {
        Sprite terrain = BakeTerrain();

        GameObject frame = CreateUIObject("Minimap", canvas);
        frameRoot = frame;
        frameRect = frame.GetComponent<RectTransform>();
        frameRect.anchorMin = Vector2.zero;
        frameRect.anchorMax = Vector2.zero;
        frameRect.pivot = Vector2.zero;
        frameRect.anchoredPosition = HomeCorner();
        frameRect.sizeDelta = new Vector2(viewSize, viewSize);

        // Sin sprite (de relleno plano) a propósito — a diferencia del
        // resto de los paneles nuevos de esta sesión (QuickShopBar/TopHud),
        // el minimapa sigue el estilo de borde CUADRADO que ya usa el resto
        // del juego (tilemap, HUD viejo), no el redondeado de UIPanelFactory.
        Image frameImg = frame.AddComponent<Image>();
        frameImg.color = borderColor;
        frameImg.raycastTarget = false;

        GameObject viewport = CreateUIObject("Viewport", frame.transform);
        RectTransform viewportRect = viewport.GetComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = new Vector2(borderThickness, borderThickness);
        viewportRect.offsetMax = new Vector2(-borderThickness, -borderThickness);

        Image viewportImg = viewport.AddComponent<Image>();
        viewportImg.color = frameColor;
        viewportImg.raycastTarget = false;

        // RectMask2D en vez de Mask: recorta un rectángulo sin necesitar un
        // graphic de máscara ni pasada de stencil — más barato, y acá el
        // recorte es rectangular de todos modos.
        viewport.AddComponent<RectMask2D>();

        GameObject contentObj = CreateUIObject("Content", viewport.transform);
        content = contentObj.GetComponent<RectTransform>();
        content.anchorMin = new Vector2(0.5f, 0.5f);
        content.anchorMax = new Vector2(0.5f, 0.5f);
        content.pivot = new Vector2(0.5f, 0.5f);
        content.sizeDelta = new Vector2(mapBounds.size.x * CurrentCellPixels, mapBounds.size.y * CurrentCellPixels);

        GameObject terrainObj = CreateUIObject("Terrain", content);
        RectTransform terrainRect = terrainObj.GetComponent<RectTransform>();
        terrainRect.anchorMin = Vector2.zero;
        terrainRect.anchorMax = Vector2.one;
        terrainRect.offsetMin = Vector2.zero;
        terrainRect.offsetMax = Vector2.zero;

        Image terrainImg = terrainObj.AddComponent<Image>();
        terrainImg.sprite = terrain;
        terrainImg.raycastTarget = false;

        // ====================== LA NIEBLA, ENCIMA DEL TERRENO ======================
        //
        // Una segunda textura de 1 pixel por celda que arranca toda en
        // `unknownColor` y se va destapando por donde el jugador CAMINA. El
        // minimapa deja de regalar el plano del nivel entero: muestra lo
        // conocido, que es lo que un mapa dibujado a mano mostraria.
        //
        // Las habitaciones a oscuras ya descubiertas se pintan con su propio
        // color en esta misma capa (ver `RepaintFog`): visitada-pero-oscura es
        // un tercer estado, no una pared ni un hueco.
        //
        // Los puntos van en objetos creados DESPUES, o sea encima de la
        // niebla — pero `DrawMarkers` apaga los que caen en celda no
        // visitada, asi que la niebla no filtra informacion por los puntos.
        GameObject fogObj = CreateUIObject("Niebla", content);
        RectTransform fogRect = fogObj.GetComponent<RectTransform>();
        fogRect.anchorMin = Vector2.zero;
        fogRect.anchorMax = Vector2.one;
        fogRect.offsetMin = Vector2.zero;
        fogRect.offsetMax = Vector2.zero;

        Image fogImg = fogObj.AddComponent<Image>();
        fogImg.sprite = BuildFogSprite();
        fogImg.raycastTarget = false;

        // Al fondo del Canvas. Este objeto se crea en `Start`, o sea que
        // queda como el último hijo y en UI el último es el que se dibuja
        // ARRIBA — sin esto el minimapa flotaría por encima del menú de
        // pausa y del panel de la Tienda cuando se abren. Mandándolo
        // primero, cualquier panel que se abra lo tapa, que es lo correcto.
        frame.transform.SetAsFirstSibling();
    }

    private void Update()
    {
        if (content == null) return;

        // Fuera de la vista mientras haya un panel abierto (pausa / game
        // over / Tienda): ahí el minimapa no aporta nada y solo ensucia.
        //
        // Y TAMBIÉN MIENTRAS EL LIBRO ESTÁ ABIERTO, que es un caso distinto:
        // ahí el juego NO está pausado, pero esta esquina se la queda la
        // ventana al gameplay real (ver `PlayerPreviewWindow`). No es que el
        // minimapa estorbe — es que lo reemplaza algo que dice más: puntos de
        // colores contra la imagen de lo que le está pasando al mago.
        //
        // Se reusa la misma regla y el mismo `SetActive` de siempre en vez de
        // que la ventana nueva vaya a apagar el minimapa por su cuenta: así
        // sigue habiendo UN solo lugar que decide si el minimapa se ve.
        // La lista de ventanas de contenido vive en UN solo lado
        // (`FullScreenPanels.ContentWindowOpen`). Aca estaba escrita a mano y
        // le faltaban los dados y la ruleta: con la ruleta abierta el
        // minimapa con la torre se quedaba dibujado encima.
        bool paused = UiFind.AnyPanelOpen(menuPanel, shopPanel)
            || FullScreenPanels.ContentWindowOpen;
        if (frameRoot.activeSelf == paused) frameRoot.SetActive(!paused);
        if (paused) return;

        if (Input.GetKeyDown(expandKey) && PlayerInputLock.Allows) SetExpanded(!expanded);

        // El revelado corre TODOS los frames (es marcar unos booleanos); el
        // repintado de la textura solo cuando algo cambio, y junto con el
        // refresco de puntos para no pagar dos pasadas.
        RevealAroundPlayer();

        refreshTimer -= Time.unscaledDeltaTime;
        if (refreshTimer <= 0f)
        {
            refreshTimer = refreshInterval;
            RefreshMarkers();
            RepaintFog();
        }

        // Centrar el contenido en el jugador: lo que se busca es que su
        // punto quede en el medio del recuadro, así que el contenido se
        // corre justo al revés de donde está él. AMPLIADO no: ahí se ve el
        // nivel entero y lo que se centra es el mapa mismo.
        if (expanded) content.anchoredPosition = Vector2.zero;
        else if (player != null) content.anchoredPosition = -CellOffset(player.position);

        DrawMarkers();
    }

    /// <summary>Alterna entre la esquina y el mapa grande del centro. El
    /// grande calza el nivel entero en el recuadro (ver `CurrentCellPixels`);
    /// la niebla y los puntos son los mismos, solo cambia el lente.</summary>
    private void SetExpanded(bool value)
    {
        expanded = value;

        if (expanded)
        {
            frameRect.anchorMin = new Vector2(0.5f, 0.5f);
            frameRect.anchorMax = new Vector2(0.5f, 0.5f);
            frameRect.pivot = new Vector2(0.5f, 0.5f);
            frameRect.anchoredPosition = Vector2.zero;
            frameRect.sizeDelta = new Vector2(expandedViewSize, expandedViewSize);
        }
        else
        {
            frameRect.anchorMin = Vector2.zero;
            frameRect.anchorMax = Vector2.zero;
            frameRect.pivot = Vector2.zero;
            frameRect.anchoredPosition = HomeCorner();
            frameRect.sizeDelta = new Vector2(viewSize, viewSize);
        }

        content.sizeDelta = new Vector2(mapBounds.size.x * CurrentCellPixels,
            mapBounds.size.y * CurrentCellPixels);
    }

    // ================================================== la niebla

    private Sprite BuildFogSprite()
    {
        int w = Mathf.Max(1, mapBounds.size.x);
        int h = Mathf.Max(1, mapBounds.size.y);

        visited = new bool[w * h];

        fogTexture = new Texture2D(w, h, TextureFormat.RGBA32, false);
        fogTexture.filterMode = FilterMode.Point;
        fogTexture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[w * h];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = unknownColor;
        fogTexture.SetPixels(pixels);
        fogTexture.Apply();

        fogDirty = false;

        return Sprite.Create(fogTexture, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 1f);
    }

    /// <summary>Marca como conocidas las celdas alrededor del jugador. Solo
    /// marca booleanos: el repintado de la textura va aparte, a intervalos.</summary>
    private void RevealAroundPlayer()
    {
        if (player == null || visited == null) return;

        Vector3Int cell = wallsTilemap.WorldToCell(player.position);
        int cx = cell.x - mapBounds.xMin;
        int cy = cell.y - mapBounds.yMin;
        int w = mapBounds.size.x;
        int h = mapBounds.size.y;
        int r2 = revealRadius * revealRadius;

        for (int dy = -revealRadius; dy <= revealRadius; dy++)
        {
            int y = cy + dy;
            if (y < 0 || y >= h) continue;

            for (int dx = -revealRadius; dx <= revealRadius; dx++)
            {
                int x = cx + dx;
                if (x < 0 || x >= w) continue;
                if (dx * dx + dy * dy > r2) continue;

                int i = y * w + x;
                if (visited[i]) continue;

                visited[i] = true;
                fogDirty = true;
            }
        }
    }

    /// <summary>Redibuja la capa de niebla entera: no visitado, visitado, o
    /// visitado-pero-a-oscuras (`DarkZone` sin iluminar). Pasada completa a
    /// proposito — una zona oscura se puede DESPEJAR en cualquier momento, y
    /// repintar todo es la unica forma simple de que tambien se des-pinte.
    /// Son unos miles de pixeles cada medio segundo: nada.</summary>
    private void RepaintFog()
    {
        if (fogTexture == null || visited == null) return;
        if (!fogDirty && DarkZone.All.Count == 0) return;

        int w = mapBounds.size.x;
        int h = mapBounds.size.y;
        Color clear = new Color(0f, 0f, 0f, 0f);

        Color[] pixels = new Color[w * h];

        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = visited[i] ? clear : unknownColor;
        }

        // Las habitaciones a oscuras, encima de lo visitado. Sobre lo NO
        // visitado no se pinta nada: avisar "aca hay un cuarto oscuro" de un
        // lugar al que nunca se llego seria regalar informacion oculta.
        for (int z = 0; z < DarkZone.All.Count; z++)
        {
            DarkZone zone = DarkZone.All[z];
            if (zone == null || zone.Cleared) continue;

            Rect area = zone.Area;
            Vector3Int min = wallsTilemap.WorldToCell(new Vector3(area.xMin, area.yMin, 0f));
            Vector3Int max = wallsTilemap.WorldToCell(new Vector3(area.xMax, area.yMax, 0f));

            for (int cy = min.y; cy <= max.y; cy++)
            {
                int y = cy - mapBounds.yMin;
                if (y < 0 || y >= h) continue;

                for (int cx = min.x; cx <= max.x; cx++)
                {
                    int x = cx - mapBounds.xMin;
                    if (x < 0 || x >= w) continue;

                    int i = y * w + x;
                    if (visited[i]) pixels[i] = darkRoomColor;
                }
            }
        }

        fogTexture.SetPixels(pixels);
        fogTexture.Apply();
        fogDirty = false;
    }

    /// <summary>True si esa posicion del mundo cae en celda ya conocida. Los
    /// puntos de lo que pasa en zona sin explorar no se dibujan: el minimapa
    /// muestra lo que el jugador sabe, no lo que el juego sabe.</summary>
    private bool IsVisitedWorld(Vector3 world)
    {
        if (visited == null) return true;

        Vector3Int cell = wallsTilemap.WorldToCell(world);
        int x = cell.x - mapBounds.xMin;
        int y = cell.y - mapBounds.yMin;

        if (x < 0 || x >= mapBounds.size.x || y < 0 || y >= mapBounds.size.y) return false;

        return visited[y * mapBounds.size.x + x];
    }

    /// <summary>Dónde cae una posición del mundo dentro del contenido del
    /// minimapa, en píxeles de UI relativos a su centro.</summary>
    private Vector2 CellOffset(Vector3 world)
    {
        Vector3Int cell = wallsTilemap.WorldToCell(world);
        float x = (cell.x - mapBounds.xMin + 0.5f - mapBounds.size.x * 0.5f) * CurrentCellPixels;
        float y = (cell.y - mapBounds.yMin + 0.5f - mapBounds.size.y * 0.5f) * CurrentCellPixels;
        return new Vector2(x, y);
    }

    private void RefreshMarkers()
    {
        markers.Clear();

        foreach (SpawnPointObjective rift in FindObjectsOfType<SpawnPointObjective>()) Add(rift.transform, riftColor, dotSize);
        foreach (Chest chest in FindObjectsOfType<Chest>()) Add(chest.transform, chestColor, dotSize);

        LevelExitDoor exit = FindObjectOfType<LevelExitDoor>();
        if (exit != null) Add(exit.transform, exitColor, dotSize);

        int loot = 0;
        foreach (PickupBase pickup in FindObjectsOfType<PickupBase>())
        {
            if (loot++ >= maxLootDots) break;
            Add(pickup.transform, lootColor, dotSize * 0.8f);
        }

        // Rojo o verde segun de que lado este cada uno AHORA. Se decide en cada
        // refresco, y no una vez al nacer el punto, porque un enemigo puede
        // cambiar de bando en cualquier momento: la Flecha de Luz lo convierte a
        // mitad de la ronda y el minimapa tiene que acompañar — que es
        // justamente para lo que uno mira el minimapa.
        foreach (GoblinAI enemy in FindObjectsOfType<GoblinAI>())
        {
            Add(enemy.transform, enemy.IsConvertedAlly ? allyColor : enemyColor, dotSize);
        }

        // El jugador último y SIN pasar por el tope, por dos motivos: su
        // punto tiene que dibujarse por encima de todo lo demás (en UI gana
        // el último hijo) y nunca puede faltar — que un piso lleno de
        // monedas llegara al tope y dejara al jugador sin punto sería el
        // peor resultado posible para un minimapa.
        if (player != null) markers.Add(new Marker { target = player, color = playerColor, size = playerDotSize });
    }

    private void Add(Transform target, Color color, float size)
    {
        // El -1 reserva el lugar del jugador, que se agrega aparte al final.
        if (target == null || markers.Count >= maxDots - 1) return;
        markers.Add(new Marker { target = target, color = color, size = size });
    }

    private void DrawMarkers()
    {
        for (int i = 0; i < markers.Count; i++)
        {
            Marker marker = markers[i];
            Image dot = GetDot(i);

            if (marker.target == null)
            {
                // Murió o lo recogieron entre dos refrescos de la lista. Hay
                // que APAGAR su punto: si solo se saltea, se queda clavado
                // con la posición y el color viejos hasta el próximo
                // refresco (un enemigo muerto siguiendo en el minimapa).
                if (dot.enabled) dot.enabled = false;
                continue;
            }

            // En celda sin explorar no hay punto (salvo el propio jugador):
            // un enemigo dibujado dentro de la niebla seria un radar, no un
            // mapa de lo conocido.
            if (marker.target != player && !IsVisitedWorld(marker.target.position))
            {
                if (dot.enabled) dot.enabled = false;
                continue;
            }

            RectTransform rect = dot.rectTransform;
            rect.sizeDelta = new Vector2(marker.size, marker.size);
            rect.anchoredPosition = CellOffset(marker.target.position);
            dot.color = marker.color;
            if (!dot.enabled) dot.enabled = true;
        }

        for (int i = markers.Count; i < dotPool.Count; i++)
        {
            if (dotPool[i].enabled) dotPool[i].enabled = false;
        }
    }

    private Image GetDot(int index)
    {
        while (dotPool.Count <= index)
        {
            GameObject obj = CreateUIObject("Dot", content);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);

            Image img = obj.AddComponent<Image>();
            img.sprite = DotSprite();
            img.raycastTarget = false;
            dotPool.Add(img);
        }

        return dotPool[index];
    }

    private static Sprite dotSprite;

    /// <summary>Un circulito blanco compartido por todos los puntos — el
    /// color de cada uno lo pone su `Image.color`.</summary>
    private static Sprite DotSprite()
    {
        if (dotSprite != null) return dotSprite;

        const int size = 8;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float r = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - r;
                float dy = y + 0.5f - r;
                bool inside = dx * dx + dy * dy <= r * r;
                tex.SetPixel(x, y, inside ? Color.white : new Color(1f, 1f, 1f, 0f));
            }
        }

        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();

        dotSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        return dotSprite;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }
}
