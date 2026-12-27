using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Selector de idioma mostrado una vez al iniciar cada ejecución del
/// juego. Las banderas se dibujan en pixel art por código, sin assets externos.</summary>
public sealed class GameLanguagePrompt : MonoBehaviour
{
    private static bool alreadyShownThisSession;
    private GameObject root;
    private bool ownsPause;
    private bool ownsInputLock;
    private static Font pixelFont;

    // ====================== EL TIRON AL ELEGIR IDIOMA ======================
    //
    // Reporte: "al pulsar el idioma, el juego parece congelarse antes de
    // mostrar la siguiente pantalla".
    //
    // Y se congela de verdad. Elegir ingles dispara, TODO EN EL MISMO CUADRO:
    //
    //   1. `PlayerPrefs.Save()`, que escribe a disco.
    //   2. `LocalizedTextRuntime.RefreshAll`, que retraduce cada texto ya
    //      registrado y ademas pone `nextFullScan` en cero.
    //   3. Ese cero obliga a un barrido COMPLETO en el `LateUpdate` siguiente:
    //      `Resources.FindObjectsOfTypeAll<Text>()` recorre todos los textos
    //      que hay en memoria —incluidos los apagados y los de los Prefabs— y
    //      traduce cada uno.
    //   4. Y detras, el flujo que esperaba (`LevelIntroSequence` y
    //      `RooftopTutorial` hacen `while (GameLanguagePrompt.IsOpen)`)
    //      construye el panel de partidas.
    //
    // Nada de eso se puede hacer fuera del hilo principal: son APIs de Unity.
    // Lo que SI se puede es que el jugador vea que su clic llego antes de que
    // empiece, y eso es todo lo que hace falta — el tiron dura lo que dura,
    // pero deja de parecer un cuelgue.
    //
    // POR ESO EL SELECTOR NO SE CIERRA AL ELEGIR. Se queda, apaga sus botones,
    // muestra "CARGANDO..." y recien despues hace el trabajo pesado. Como
    // `IsOpen` sigue en true mientras tanto, el flujo de atras sigue esperando
    // y el panel de partidas no se abre dos veces.

    /// <summary>Cuantos cuadros se le dan al indicador para aparecer antes de
    /// empezar el trabajo pesado. Con uno solo no alcanza: el objeto existe
    /// pero todavia no se dibujo.</summary>
    private const int FramesBeforeWork = 2;

    private bool choosing;
    private Text loadingLabel;
    private readonly Image[] loadingDots = new Image[4];
    private Button[] languageButtons;

    public static bool IsOpen { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        alreadyShownThisSession = false;
        IsOpen = false;
        pixelFont = null;
    }

    public static bool ShowAtRunStart()
    {
        if (alreadyShownThisSession || IsOpen) return false;

        Canvas canvas = TopmostCanvas.GetMatchingGameCanvas("SelectorIdiomaCanvas", TopmostCanvas.Order.Menu + 100);
        if (canvas == null) return false;
        ScreenBannerFactory.ScaleStartup(canvas);
        alreadyShownThisSession = true;

        GameObject host = new GameObject("SelectorIdiomaInicial", typeof(RectTransform));
        host.transform.SetParent(canvas.transform, false);
        GameLanguagePrompt prompt = host.AddComponent<GameLanguagePrompt>();
        prompt.Build();
        return true;
    }

    private void Build()
    {
        root = gameObject;
        RectTransform full = GetComponent<RectTransform>();
        Stretch(full);

        Image shade = gameObject.AddComponent<Image>();
        shade.color = new Color(0.025f, 0.035f, 0.075f, 0.96f);
        shade.raycastTarget = true;

        GameObject panel = Rect("Panel", transform);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        Center(panelRect, new Vector2(620f, 330f));
        ScreenBannerFactory.StyleSelector(panel);

        Color gold = MedievalMenuArt.Gold;
        Color help = MedievalMenuArt.Text;
        AddText(panel.transform, "TituloES", "ELIGE TU IDIOMA",
            new Vector2(-145f, 118f), new Vector2(280f, 40f), 19, gold, FontStyle.Bold);
        AddText(panel.transform, "TituloEN", "CHOOSE YOUR LANGUAGE",
            new Vector2(145f, 118f), new Vector2(280f, 40f), 19, gold, FontStyle.Bold);
        AddText(panel.transform, "AyudaES", "Selecciona para empezar",
            new Vector2(-145f, 79f), new Vector2(270f, 30f), 15, help, FontStyle.Normal);
        AddText(panel.transform, "AyudaEN", "Select to begin",
            new Vector2(145f, 79f), new Vector2(270f, 30f), 15, help, FontStyle.Normal);

        CreateLanguageButton(panel.transform, "Espanol", "ESPAÑOL", "MÉXICO", BuildMexicoFlag(),
            new Vector2(-145f, -14f), GameLanguageCode.Spanish);
        CreateLanguageButton(panel.transform, "English", "ENGLISH", "UNITED STATES", BuildUsaFlag(),
            new Vector2(145f, -14f), GameLanguageCode.English);

        Color foot = MedievalMenuArt.Muted;
        AddText(panel.transform, "PieES", "Cambia al reiniciar",
            new Vector2(-145f, -137f), new Vector2(270f, 28f), 13, foot, FontStyle.Normal);
        AddText(panel.transform, "PieEN", "Change on next launch",
            new Vector2(145f, -137f), new Vector2(270f, 28f), 13, foot, FontStyle.Normal);

        IsOpen = true;
        MobileTouchHud.HideForStartupSelection();
        PlayerInputLock.Acquire();
        ownsInputLock = true;
        ownsPause = true;
        GameplayTimeScale.RequestPause(this);
        transform.SetAsLastSibling();
    }

    private void CreateLanguageButton(Transform parent, string objectName, string language,
        string country, Sprite flag, Vector2 position, GameLanguageCode code)
    {
        GameObject buttonObject = Rect(objectName, parent);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        Center(rect, new Vector2(245f, 165f));
        rect.anchoredPosition = position;
        Image background = buttonObject.AddComponent<Image>();
        bool selected = GameLanguage.Current == code;
        ScreenBannerFactory.StyleSelectorButton(background, selected);
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(() => Choose(code));
        RememberButton(button);
        if (selected && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(buttonObject);

        GameObject flagObject = Rect("Bandera", buttonObject.transform);
        RectTransform flagRect = flagObject.GetComponent<RectTransform>();
        Center(flagRect, new Vector2(142f, 82f));
        flagRect.anchoredPosition = new Vector2(0f, 30f);
        Image image = flagObject.AddComponent<Image>();
        image.sprite = flag;
        image.preserveAspect = true;
        image.raycastTarget = false;

        AddText(buttonObject.transform, "Idioma", language,
            new Vector2(0f, -36f), new Vector2(220f, 30f), 21, Color.white, FontStyle.Bold);
        AddText(buttonObject.transform, "Pais", country,
            new Vector2(0f, -61f), new Vector2(220f, 22f), 13, new Color(0.82f, 0.86f, 0.94f), FontStyle.Normal);
    }

    private void Choose(GameLanguageCode language)
    {
        // Una sola vez: el toque repetido en movil manda varios clics, y
        // guardar dos veces significa dos barridos completos encima.
        if (choosing) return;
        choosing = true;

        if (languageButtons != null)
        {
            for (int i = 0; i < languageButtons.Length; i++)
            {
                if (languageButtons[i] != null) languageButtons[i].interactable = false;
            }
        }

        ShowLoading(language);
        StartCoroutine(ApplyChoice(language));
    }

    /// <summary>Elegir, trabajar y recien entonces cerrar.
    ///
    /// LOS DOS `yield` DEL PRINCIPIO SON EL ARREGLO ENTERO: sin ellos el
    /// indicador se crea y el trabajo pesado arranca en el mismo cuadro, asi
    /// que nunca llega a dibujarse y el jugador ve exactamente lo mismo que
    /// antes. Con ellos, el cuadro que se congela ya tiene el cartel puesto.
    ///
    /// El tercero deja pasar el `LateUpdate` donde
    /// `LocalizedTextRuntime` hace el barrido completo, asi que el cartel
    /// tambien sobrevive a esa parte.</summary>
    private IEnumerator ApplyChoice(GameLanguageCode language)
    {
        for (int i = 0; i < FramesBeforeWork; i++) yield return null;

        GameLanguage.Select(language);

        // El barrido completo pasa en el `LateUpdate` de este cuadro.
        yield return null;
        yield return null;

        IsOpen = false;
        if (ownsInputLock)
        {
            PlayerInputLock.Release();
            ownsInputLock = false;
        }
        if (ownsPause)
        {
            ownsPause = false;
            GameplayTimeScale.Release(this);
        }
        Destroy(root);
    }

    /// <summary>El cartel de carga, en el idioma que el jugador acaba de
    /// elegir: es la primera confirmacion de que su eleccion llego.</summary>
    private void ShowLoading(GameLanguageCode language)
    {
        Transform panel = transform.Find("Panel");
        if (panel == null) panel = transform;

        GameObject box = Rect("Cargando", panel);
        RectTransform boxRect = box.GetComponent<RectTransform>();
        Center(boxRect, new Vector2(620f, 330f));

        // Una cortina encima del panel: los botones siguen ahi pero ya no son
        // lo que el jugador tiene que mirar.
        Image shade = box.AddComponent<Image>();
        shade.color = new Color(0.025f, 0.035f, 0.075f, 0.92f);
        shade.raycastTarget = true;

        string word = language == GameLanguageCode.English ? "LOADING" : "CARGANDO";
        AddText(box.transform, "Texto", word, new Vector2(0f, 18f),
            new Vector2(420f, 40f), 21, MedievalMenuArt.Gold, FontStyle.Bold);

        loadingLabel = box.transform.Find("Texto").GetComponent<Text>();

        // ====================== CUATRO CUADRADITOS, NADA MAS ======================
        //
        // Pixel art de verdad: un `Image` sin sprite es un cuadrado blanco
        // solido, asi que el indicador no necesita ninguna textura, ningun
        // atlas y ninguna fuente nueva. Se encienden en fila, uno por vez,
        // que es el dibujo mas reconocible de "esto esta trabajando" — y
        // ademas el unico que se lee igual de bien en un telefono.
        for (int i = 0; i < loadingDots.Length; i++)
        {
            GameObject dot = Rect("Punto" + i, box.transform);
            RectTransform dotRect = dot.GetComponent<RectTransform>();
            Center(dotRect, new Vector2(14f, 14f));
            dotRect.anchoredPosition = new Vector2((i - 1.5f) * 24f, -22f);

            Image image = dot.AddComponent<Image>();
            image.color = MedievalMenuArt.Muted;
            image.raycastTarget = false;

            loadingDots[i] = image;
        }
    }

    /// <summary>La animacion del indicador.
    ///
    /// CON EL RELOJ SIN ESCALAR, obligatorio: este selector PAUSA el juego
    /// (`GameplayTimeScale.RequestPause`), asi que `Time.deltaTime` vale cero
    /// mientras esta abierto y el indicador se quedaria clavado — justo el
    /// sintoma que vino a arreglar.</summary>
    private void Update()
    {
        if (!choosing || loadingDots[0] == null) return;

        int lit = Mathf.FloorToInt(Time.unscaledTime * 6f) % loadingDots.Length;

        for (int i = 0; i < loadingDots.Length; i++)
        {
            if (loadingDots[i] == null) continue;

            loadingDots[i].color = i == lit ? MedievalMenuArt.Gold : MedievalMenuArt.Muted;
        }

        if (loadingLabel != null)
        {
            // El titulo late apenas, para que el cartel no se lea como una
            // imagen congelada mientras el cuadro pesado corre.
            float pulse = 0.78f + Mathf.PingPong(Time.unscaledTime * 0.9f, 0.22f);
            Color gold = MedievalMenuArt.Gold;
            loadingLabel.color = new Color(gold.r, gold.g, gold.b, pulse);
        }
    }

    /// <summary>Guarda los botones para poder apagarlos al elegir. Son dos y
    /// se crean en orden, asi que un arreglo que crece de a uno alcanza.</summary>
    private void RememberButton(Button button)
    {
        if (languageButtons == null)
        {
            languageButtons = new[] { button };
            return;
        }

        Button[] grown = new Button[languageButtons.Length + 1];
        languageButtons.CopyTo(grown, 0);
        grown[languageButtons.Length] = button;
        languageButtons = grown;
    }

    private void OnDestroy()
    {
        if (IsOpen) IsOpen = false;
        if (ownsInputLock) PlayerInputLock.Release();
        ownsInputLock = false;
        if (ownsPause) GameplayTimeScale.Release(this);
        ownsPause = false;
    }

    private static void AddText(Transform parent, string name, string content, Vector2 position,
        Vector2 size, int fontSize, Color color, FontStyle style)
    {
        GameObject obj = Rect(name, parent);
        RectTransform rect = obj.GetComponent<RectTransform>();
        Center(rect, size);
        rect.anchoredPosition = position;
        Text text = obj.AddComponent<Text>();
        text.font = GetPixelFont();
        text.text = content;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
    }

    private static Font GetPixelFont()
    {
        if (pixelFont != null) return pixelFont;
        pixelFont = Resources.Load<Font>("PixelifySans-Regular");
        if (pixelFont == null) pixelFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return pixelFont;
    }

    private static GameObject Rect(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private static void Center(RectTransform rect, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }


    private static Sprite BuildMexicoFlag()
    {
        Texture2D tex = NewFlagTexture();
        Color green = new Color(0.0f, 0.39f, 0.24f);
        Color white = Color.white;
        Color red = new Color(0.81f, 0.07f, 0.16f);
        for (int y = 0; y < tex.height; y++)
            for (int x = 0; x < tex.width; x++)
                tex.SetPixel(x, y, x < tex.width / 3 ? green : x < tex.width * 2 / 3 ? white : red);

        // Águila simplificada pixelada al centro del escudo, sin importar una imagen externa.
        Color emblem = new Color(0.53f, 0.35f, 0.12f);
        DrawRect(tex, 45, 25, 6, 11, emblem);
        DrawRect(tex, 41, 27, 4, 4, emblem);
        DrawRect(tex, 51, 28, 5, 3, emblem);
        DrawRect(tex, 44, 22, 11, 3, new Color(0.18f, 0.48f, 0.25f));
        return MakeSprite(tex, "BanderaMexicoPixel");
    }

    private static Sprite BuildUsaFlag()
    {
        Texture2D tex = NewFlagTexture();
        Color red = new Color(0.7f, 0.08f, 0.16f);
        Color white = new Color(0.97f, 0.96f, 0.91f);
        int stripe = tex.height / 13;
        for (int y = 0; y < tex.height; y++)
            for (int x = 0; x < tex.width; x++)
            {
                int row = y / stripe;
                tex.SetPixel(x, y, y >= tex.height - 7 * stripe && x < tex.width * 0.42f ? new Color(0.1f, 0.18f, 0.39f) :
                    (row % 2 == 0 ? red : white));
            }

        // 50 estrellas claras en una matriz compacta de pixel art (5 x 10).
        Color star = new Color(1f, 0.97f, 0.83f);
        for (int row = 0; row < 5; row++)
            for (int col = 0; col < 10; col++)
            {
                int cx = 4 + col * 3;
                int cy = tex.height - 5 - row * 6;
                tex.SetPixel(cx, cy, star);
                tex.SetPixel(cx - 1, cy, star);
                tex.SetPixel(cx + 1, cy, star);
                tex.SetPixel(cx, cy - 1, star);
                tex.SetPixel(cx, cy + 1, star);
            }
        return MakeSprite(tex, "BanderaUSAPixel");
    }

    private static Texture2D NewFlagTexture()
    {
        Texture2D tex = new Texture2D(96, 64, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    private static void DrawRect(Texture2D tex, int x, int y, int width, int height, Color color)
    {
        for (int py = y; py < y + height; py++)
            for (int px = x; px < x + width; px++) tex.SetPixel(px, py, color);
    }

    private static Sprite MakeSprite(Texture2D texture, string name)
    {
        texture.Apply(false, true);
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), 100f);
        sprite.name = name;
        return sprite;
    }
}
