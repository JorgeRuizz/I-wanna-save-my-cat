using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El botón de pantalla completa, y lo que hace falta para que pantalla
/// completa NO rompa el encuadre: barras negras que mantienen la relación de
/// aspecto.
///
/// POR QUÉ EL ASPECTO ES UN PROBLEMA DE VERDAD ACÁ, y no una preferencia
/// estética. El nivel se genera y la cámara se acota a los bordes del mapa
/// (ver `CameraFollow.SetBounds`), y cuánto mundo entra en pantalla depende de
/// la relación de aspecto: a pantalla completa en un monitor más ancho que
/// 16:9 entra más mundo a lo ancho del que el nivel está pensado para mostrar.
/// Eso es exactamente lo que `ScreenSetup` describe como "parece que no genera
/// el mapa, o que lo genera en otra parte".
///
/// CÓMO SE MANTIENE EL ASPECTO. Se le recorta el viewport a la cámara
/// (`Camera.rect`) hasta dejarlo en 16:9, y lo que queda afuera son barras
/// negras. La parte linda de hacerlo así: `Camera.aspect` pasa a ser el del
/// viewport recortado, así que `CameraFollow` —que calcula sus límites con
/// `cam.aspect`— se corrige solo, sin tocarle una línea.
///
/// EN UN MONITOR 16:9 NO HAY NINGUNA BARRA. El juego trabaja a 1280x720, así
/// que en la enorme mayoría de las pantallas el recorte es exactamente la
/// pantalla entera y esto no se nota: solo se gana resolución. Las barras
/// aparecen únicamente en monitores ultrapanorámicos o 16:10.
///
/// LA CÁMARA DE LAS BARRAS no es un lujo: lo que queda fuera del viewport de
/// una cámara NO se limpia, así que sin alguien que pinte el fondo, las barras
/// muestran basura de framebuffer (el último cuadro arrastrado). Se resuelve
/// con una segunda cámara detrás que no dibuja nada y solo limpia a negro.
///
/// SE APLICA TAMBIÉN EN EL EDITOR, a propósito: si la vista de Game está en
/// "Free Aspect", lo que se prueba deja de ser lo que se juega. Con esto, el
/// encuadre del Editor y el del build son el mismo.
/// </summary>
public class FullscreenToggle : MonoBehaviour
{
    /// <summary>La preferencia es DE LA MÁQUINA, no de la partida: si alguien
    /// juega en pantalla completa, la quiere en pantalla completa la próxima
    /// vez aunque empiece una partida nueva. Por eso va en `PlayerPrefs` y no
    /// en el guardado.</summary>
    private const string PrefKey = "FullscreenPreferido";

    public static bool PreferFullscreen
    {
        get { return PlayerPrefs.GetInt(PrefKey, 0) == 1; }
        private set
        {
            PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    /// <summary>La relación de aspecto que el juego quiere mostrar siempre.
    /// Sale de la resolución en ventana (ver `ScreenSetup`), que es la que
    /// está calibrada con el tamaño del nivel.</summary>
    public static float TargetAspect => ScreenSetup.Width / (float)ScreenSetup.Height;

    /// <summary>Pone o saca pantalla completa y se acuerda de la elección.
    ///
    /// `FullScreenWindow` (pantalla completa sin bordes) y no
    /// `ExclusiveFullScreen`: con exclusiva, quién decide qué hacer cuando la
    /// resolución no coincide con la del monitor es el driver de video —
    /// algunos estiran y otros ponen barras, y la elección deja de ser nuestra.
    /// Con la ventana sin bordes a la resolución nativa, el recorte del
    /// viewport es lo único que decide, y eso sí lo controlamos.</summary>
    public static void Apply(bool fullscreen)
    {
        PreferFullscreen = fullscreen;

        if (fullscreen)
        {
            Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight,
                FullScreenMode.FullScreenWindow);
        }
        else
        {
            Screen.SetResolution(ScreenSetup.Width, ScreenSetup.Height, FullScreenMode.Windowed);
        }
    }

    [Header("Atajo de teclado")]
    [Tooltip("F11, que es lo que usa todo el mundo. Va además del botón, no en su lugar.")]
    [SerializeField] private KeyCode shortcutKey = KeyCode.F11;

    [Header("Botón — arriba a la derecha, debajo del cronómetro del nivel")]
    [Tooltip("Si no encuentra el cronómetro para acomodarse debajo, usa esta posición tal cual.")]
    [SerializeField] private Vector2 fallbackPosition = new Vector2(-14f, -56f);
    [Tooltip("Cuánto aire queda entre el cronómetro y el botón.")]
    [SerializeField] private float gapUnderTimer = 8f;
    [SerializeField] private float buttonSize = 30f;
    [SerializeField] private float borderThickness = 2f;
    [SerializeField] private Color borderColor = new Color(0.75f, 0.68f, 0.35f, 0.9f);
    [SerializeField] private Color backgroundColor = new Color(0.05f, 0.05f, 0.08f, 0.82f);
    [SerializeField] private Color iconColor = new Color(0.95f, 0.85f, 0.45f);

    private RectTransform buttonRect;
    private Image iconImage;
    private Camera barsCamera;
    private bool snapped;

    private int lastWidth;
    private int lastHeight;

    private void Start()
    {
        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null)
        {
            enabled = false;
            return;
        }

        Build(canvasObj.transform);
        EnsureBarsCamera();
        ApplyLetterbox();
    }

    private void Update()
    {
        if (!SaveSlotPanel.IsNamingRun && Input.GetKeyDown(shortcutKey)) Toggle();

        // Pantalla completa cambia la resolución, y el recorte del viewport
        // depende de ella. Se compara contra la última vista en vez de
        // recalcular siempre porque tocar `Camera.rect` fuerza a la cámara a
        // rehacer sus matrices.
        if (Screen.width != lastWidth || Screen.height != lastHeight) ApplyLetterbox();

        // El acomodo debajo del cronómetro se hace UNA vez y no en el Build:
        // el cronómetro se mide a partir de su contenido (ver
        // `LevelTimerDisplay`), así que en el mismo cuadro en que se crea
        // todavía no tiene alto. Para el primer Update ya pasó una pasada de
        // layout y el alto es el de verdad.
        if (!snapped) SnapUnderTimer();
    }

    private void Toggle()
    {
        Apply(!Screen.fullScreen);
        UpdateIcon();
    }

    // ------------------------------------------------------------ el recorte

    private void ApplyLetterbox()
    {
        lastWidth = Screen.width;
        lastHeight = Screen.height;

        Camera cam = Camera.main;
        if (cam == null) return;

        float current = Screen.width / (float)Mathf.Max(1, Screen.height);
        float target = TargetAspect;

        // Prácticamente iguales (el caso de un monitor 16:9): viewport entero y
        // ninguna barra. Se compara con tolerancia porque la división de dos
        // enteros casi nunca da el aspecto exacto.
        if (Mathf.Abs(current - target) < 0.002f)
        {
            cam.rect = new Rect(0f, 0f, 1f, 1f);
            return;
        }

        if (current > target)
        {
            // Pantalla más ancha de lo que el juego quiere: barras a los lados.
            float width = target / current;
            cam.rect = new Rect((1f - width) * 0.5f, 0f, width, 1f);
        }
        else
        {
            // Más alta: barras arriba y abajo.
            float height = current / target;
            cam.rect = new Rect(0f, (1f - height) * 0.5f, 1f, height);
        }
    }

    /// <summary>La cámara que pinta las barras. Ver el encabezado: sin esto, lo
    /// que queda fuera del viewport no se limpia nunca y arrastra el último
    /// cuadro dibujado.</summary>
    private void EnsureBarsCamera()
    {
        Camera main = Camera.main;
        if (main == null || barsCamera != null) return;

        GameObject obj = new GameObject("CamaraDeBarras");
        obj.transform.SetParent(main.transform, false);

        barsCamera = obj.AddComponent<Camera>();
        barsCamera.clearFlags = CameraClearFlags.SolidColor;
        barsCamera.backgroundColor = Color.black;

        // No dibuja NADA: su único trabajo es limpiar el fondo.
        barsCamera.cullingMask = 0;

        // Detrás de la principal, y a pantalla completa para que llegue a las
        // barras que la principal ya no cubre.
        barsCamera.depth = main.depth - 1f;
        barsCamera.rect = new Rect(0f, 0f, 1f, 1f);
        barsCamera.orthographic = main.orthographic;
    }

    // -------------------------------------------------------------- el botón

    /// <summary>El botón, para quien necesite dejarlo a la vista mientras
    /// esconde el resto del HUD (ver `OpeningChoiceHud`). Null antes de que se
    /// arme, que es un "todavía no" y no un error.</summary>
    public static GameObject ButtonObject => instance != null && instance.buttonRect != null
        ? instance.buttonRect.gameObject
        : null;

    private static FullscreenToggle instance;

    private void Build(Transform canvas)
    {
        instance = this;

        GameObject panel = new GameObject("BotonPantallaCompleta", typeof(RectTransform));
        panel.transform.SetParent(canvas, false);

        buttonRect = (RectTransform)panel.transform;
        buttonRect.anchorMin = new Vector2(1f, 1f);
        buttonRect.anchorMax = new Vector2(1f, 1f);
        buttonRect.pivot = new Vector2(1f, 1f);
        buttonRect.anchoredPosition = fallbackPosition;
        buttonRect.sizeDelta = new Vector2(buttonSize, buttonSize);

        // Mismo recorte de dos rectángulos redondeados que usa el cronómetro de
        // al lado (ver `LevelTimerDisplay.Build`): el de afuera hace de borde y
        // el de adentro, metido unos píxeles, de relleno.
        // La misma placa que el container de habilidades, el dado y la
        // coneja (ver `AbilityHudArt` y el comentario de
        // `LevelTimerDisplay`): este boton vive pegado al Timer y los dos
        // tienen que leerse como la misma familia.
        Image border = panel.AddComponent<Image>();
        border.sprite = AbilityHudArt.Plate;
        border.type = Image.Type.Simple;
        border.color = AbilityHudArt.PlateOn;

        Button button = panel.AddComponent<Button>();
        button.targetGraphic = border;
        button.onClick.AddListener(Toggle);

        GameObject fill = new GameObject("Fondo", typeof(RectTransform));
        fill.transform.SetParent(panel.transform, false);

        RectTransform fillRect = (RectTransform)fill.transform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(borderThickness, borderThickness);
        fillRect.offsetMax = new Vector2(-borderThickness, -borderThickness);

        // Apagado por el mismo motivo que en el Timer: la placa ya trae su
        // fondo, y uno encima le taparia el borde.
        Image fillImage = fill.AddComponent<Image>();
        fillImage.sprite = AbilityHudArt.Plate;
        fillImage.color = backgroundColor;
        fillImage.raycastTarget = false;
        fillImage.enabled = false;

        GameObject icon = new GameObject("Icono", typeof(RectTransform));
        icon.transform.SetParent(panel.transform, false);

        RectTransform iconRect = (RectTransform)icon.transform;
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.sizeDelta = new Vector2(buttonSize - 12f, buttonSize - 12f);

        iconImage = icon.AddComponent<Image>();
        iconImage.color = iconColor;
        iconImage.raycastTarget = false;

        UpdateIcon();
    }

    private void UpdateIcon()
    {
        if (iconImage != null) iconImage.sprite = Screen.fullScreen ? CollapseSprite() : ExpandSprite();
    }

    /// <summary>Se acomoda justo debajo del cronómetro del nivel.
    ///
    /// Se lo busca por nombre en vez de cablearlo: el cronómetro también se arma
    /// por código (`LevelTimerDisplay`), así que no hay nada que arrastrar en el
    /// Inspector. Si no está (un nivel sin cronómetro), se queda donde lo dejó
    /// `fallbackPosition` y no pasa nada.</summary>
    private void SnapUnderTimer()
    {
        snapped = true;

        GameObject timer = UiFind.InCanvas("LevelTimer");
        if (timer == null) return;

        RectTransform timerRect = timer.GetComponent<RectTransform>();
        if (timerRect == null || timerRect.rect.height <= 1f) return;

        buttonRect.anchoredPosition = new Vector2(
            timerRect.anchoredPosition.x,
            timerRect.anchoredPosition.y - timerRect.rect.height - gapUnderTimer);
    }

    // ------------------------------------------------------------ los iconos
    //
    // Dibujados por codigo, como el resto de los iconos de este juego: cuatro
    // escuadras en las esquinas, que es el simbolo universal de pantalla
    // completa. Hacia afuera para entrar, hacia adentro para salir.

    private static Sprite expandSprite;
    private static Sprite collapseSprite;

    private static Sprite ExpandSprite()
    {
        return expandSprite != null ? expandSprite : (expandSprite = BuildCornerSprite(true));
    }

    private static Sprite CollapseSprite()
    {
        return collapseSprite != null ? collapseSprite : (collapseSprite = BuildCornerSprite(false));
    }

    /// <summary>Las cuatro escuadras. "outward" las pega a las esquinas del
    /// icono (entrar a pantalla completa); si no, las mete hacia el centro
    /// (salir).</summary>
    private static Sprite BuildCornerSprite(bool outward)
    {
        const int size = 16;
        const int arm = 5;
        const int thickness = 2;
        int margin = outward ? 1 : 4;

        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        Color[] pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(1f, 1f, 1f, 0f);

        for (int cornerX = 0; cornerX < 2; cornerX++)
        {
            for (int cornerY = 0; cornerY < 2; cornerY++)
            {
                int originX = cornerX == 0 ? margin : size - 1 - margin;
                int originY = cornerY == 0 ? margin : size - 1 - margin;
                int stepX = cornerX == 0 ? 1 : -1;
                int stepY = cornerY == 0 ? 1 : -1;

                for (int a = 0; a < arm; a++)
                {
                    for (int t = 0; t < thickness; t++)
                    {
                        Paint(pixels, size, originX + stepX * a, originY + stepY * t);
                        Paint(pixels, size, originX + stepX * t, originY + stepY * a);
                    }
                }
            }
        }

        tex.filterMode = FilterMode.Point;
        tex.SetPixels(pixels);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private static void Paint(Color[] pixels, int size, int x, int y)
    {
        if (x < 0 || y < 0 || x >= size || y >= size) return;

        pixels[y * size + x] = Color.white;
    }
}
