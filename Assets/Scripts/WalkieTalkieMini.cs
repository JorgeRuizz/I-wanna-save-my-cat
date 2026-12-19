using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// La miniatura de la radio: un reproductor chico, centrado arriba, que al
/// tocarlo abre el aparato entero.
///
/// ====================== EL PEDIDO ======================
///
/// "Agregar una miniatura personalizada de la interfaz del walkie-talkie que
/// tenga un estilo que se asemeje al de la captura, que vaya centrada arriba
/// (...) la miniatura podra expandirse, lo que abrira la interfaz mas grande,
/// y donde va la imagen mete asi de random un sprite acomodado de forma que
/// quepa en una esquina. La interfaz sera blanca pero manteniendo siempre el
/// estilo pixel magico morado. La cantidad maxima de palabras de cada cancion
/// seran 3, hasta poner los '...' de que el nombre es mas largo, y al dar
/// clic tambien que se abra la interfaz mas grande. (...) con progress bar en
/// tiempo real de la cancion."
///
/// ====================== ARRIBA AL CENTRO NO ESTA VACIO ======================
///
/// Parece vacio, y lo esta casi siempre, pero esa franja es la de los
/// CARTELES: todo lo que arma `ScreenBannerFactory` sale anclado al centro
/// de arriba —empezo la ronda de asalto, te marco una Grieta, desbloqueaste
/// una habilidad— y son avisos que caducan y que cambian lo que hay que
/// hacer ahora.
///
/// Asi que la miniatura vive ahi pero se hace a un lado: mientras haya un
/// cartel en pantalla desaparece, y vuelve cuando el cartel se va (ver
/// `BannerStack.AnyLive`). Pedir carril como hacen los carteles entre ellos
/// no sirve: un carril es para algo que va a caducar, y esto esta siempre.
///
/// ====================== NO ES UN SEGUNDO REPRODUCTOR ======================
///
/// No toca audio. Lee y mueve lo que ya tiene `PlayerHeadphoneMusic`, igual
/// que el aparato grande (ver `WalkieTalkiePanel`): el mismo altavoz, la
/// misma lista, el mismo estado.
/// </summary>
internal sealed class WalkieTalkieMini : MonoBehaviour
{
    // ====================== LAS MEDIDAS ======================
    //
    // Pensadas contra el espacio de diseño tactil de 1280x720: la miniatura
    // ocupa un 15% del ancho y se queda muy por debajo de la tira de
    // habilidades de la izquierda y del reloj de la derecha.

    private const float Width = 190f;
    private const float Height = 56f;
    private const float TopMargin = 10f;

    /// <summary>El aire entre el borde dibujado y el contenido. El anillo
    /// morado de la placa mide dos texels, o sea 5.6 puntos (ver
    /// `MedievalMenuArt.RadioMini`): con menos de eso, la barra de avance
    /// quedaria pintada encima del marco.</summary>
    private const float Pad = 7f;

    private const float BarHeight = 4f;
    private const float ButtonSize = 20f;
    private const float SmallButton = 17f;
    private const float ThumbSize = 42f;

    /// <summary>A que altura apoya el nombre. Dos puntos por debajo de donde
    /// terminan los botones: pegados, el nombre se leia como parte de la
    /// botonera.</summary>
    private const float TitleBottom = 6f;
    private const float TitleHeight = 12f;

    /// <summary>Cuantas palabras del titulo entran antes de los puntos.</summary>
    private const int MaxWords = 3;

    private static readonly Color Ink = new Color32(0x3A, 0x22, 0x55, 255);
    private static readonly Color Purple = new Color32(0x7B, 0x4F, 0xB0, 255);
    private static readonly Color Lavender = new Color32(0xD9, 0xC7, 0xF5, 255);

    private static WalkieTalkieMini instance;

    private PlayerHeadphoneMusic music;
    private RectTransform root;
    private RectTransform progress;
    private Image thumb;
    private Text title;
    private Text playGlyph;
    private int paintedTrack = int.MinValue;
    private string paintedTitle;

    /// <summary>La arma si no existe. La llama el mismo sitio que arma el
    /// boton de radio del HUD (ver `SwitchableAbilityButtons`), asi la
    /// miniatura aparece exactamente cuando aparece el resto del HUD de la
    /// radio y no hay un segundo dueño que recordar.</summary>
    internal static void Ensure()
    {
        if (instance != null) return;

        GameObject canvasObject = GameObject.Find("Canvas");
        if (canvasObject == null) return;

        GameObject host = new GameObject("MiniaturaWalkieTalkie");
        host.transform.SetParent(canvasObject.transform, false);

        instance = host.AddComponent<WalkieTalkieMini>();
        instance.Build();
    }

    private void Build()
    {
        music = PlayerHeadphoneMusic.GetOrCreate();

        root = (RectTransform)transform;
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
        root.pivot = new Vector2(0.5f, 1f);
        root.anchoredPosition = new Vector2(0f, -TopMargin);
        root.sizeDelta = new Vector2(Width, Height);

        // EL FONDO ES EL BOTON DE EXPANDIR. Pedido: "la miniatura podra
        // expandirse, lo que abrira la interfaz mas grande". Tocar cualquier
        // parte que no sea un control de transporte abre el aparato entero,
        // que es como se comporta cualquier reproductor chico.
        Image plate = gameObject.AddComponent<Image>();
        plate.sprite = MedievalMenuArt.RadioMini;
        plate.type = Image.Type.Sliced;
        plate.color = Color.white;

        Button expand = gameObject.AddComponent<Button>();
        expand.targetGraphic = plate;
        expand.onClick.AddListener(() => WalkieTalkiePanel.Toggle(root));

        BuildThumb();
        BuildProgress();
        BuildTransport();
        BuildTitle();

        Paint();
    }

    /// <summary>El cuadrito de la esquina, con un dibujo cualquiera adentro.
    ///
    /// ====================== POR QUE EL DIBUJO ES POR CANCION ======================
    ///
    /// Pedido: "donde va la imagen mete asi de random un sprite acomodado de
    /// forma que quepa en una esquina".
    ///
    /// Al azar si, pero SORTEADO UNA VEZ POR CANCION y no por cuadro: una
    /// caratula que cambia sola cuatro veces por segundo no se lee como una
    /// caratula, se lee como un error. Sale del indice de la pista, asi que
    /// cada cancion tiene siempre la suya y cambiar de cancion cambia el
    /// dibujo.</summary>
    private void BuildThumb()
    {
        GameObject obj = new GameObject("Caratula", typeof(RectTransform));
        obj.transform.SetParent(root, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-Pad, -Pad);
        rect.sizeDelta = new Vector2(ThumbSize, ThumbSize);

        Image backing = obj.AddComponent<Image>();
        backing.sprite = MedievalMenuArt.Slot;
        backing.type = Image.Type.Sliced;
        backing.color = Lavender;
        backing.raycastTarget = false;

        GameObject art = new GameObject("Dibujo", typeof(RectTransform));
        art.transform.SetParent(rect, false);

        RectTransform artRect = (RectTransform)art.transform;
        artRect.anchorMin = Vector2.zero;
        artRect.anchorMax = Vector2.one;
        artRect.offsetMin = new Vector2(5f, 5f);
        artRect.offsetMax = new Vector2(-5f, -5f);

        thumb = art.AddComponent<Image>();
        thumb.color = Purple;
        thumb.preserveAspect = true;   // que quepa en el cuadro sin deformarse
        thumb.raycastTarget = false;
    }

    /// <summary>Uno de los dibujos del juego, el que le toque a esa pista.
    ///
    /// Salen todos de `QuickShopIconFactory`, que es la familia que ya usa el
    /// HUD: asi la caratula se ve del mismo juego aunque sea un dibujo
    /// cualquiera.</summary>
    private static Sprite ThumbFor(int track)
    {
        int size = Mathf.RoundToInt(ThumbSize);
        Color ink = Color.white;

        switch (Mathf.Abs(track) % 8)
        {
            case 0: return QuickShopIconFactory.Bolt(size, ink);
            case 1: return QuickShopIconFactory.Flame(size, ink);
            case 2: return QuickShopIconFactory.Snowflake(size, ink);
            case 3: return QuickShopIconFactory.Star(size, ink);
            case 4: return QuickShopIconFactory.Droplet(size, ink);
            case 5: return QuickShopIconFactory.Shield(size, ink);
            case 6: return QuickShopIconFactory.Magnet(size, ink);
            default: return QuickShopIconFactory.Blade(size, ink);
        }
    }

    /// <summary>La barra de avance, pegada arriba y en tiempo real.</summary>
    private void BuildProgress()
    {
        GameObject track = new GameObject("Riel", typeof(RectTransform));
        track.transform.SetParent(root, false);

        RectTransform rect = (RectTransform)track.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(Pad, 0f);
        rect.offsetMax = new Vector2(-(Pad * 2f + ThumbSize), 0f);
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -Pad);
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, BarHeight);

        Image backing = track.AddComponent<Image>();
        backing.color = Lavender;
        backing.raycastTarget = false;

        GameObject fill = new GameObject("Avance", typeof(RectTransform));
        fill.transform.SetParent(rect, false);

        progress = (RectTransform)fill.transform;
        progress.anchorMin = Vector2.zero;
        progress.anchorMax = Vector2.one;
        progress.offsetMin = Vector2.zero;
        progress.offsetMax = Vector2.zero;

        Image bar = fill.AddComponent<Image>();
        bar.color = Purple;
        bar.raycastTarget = false;
    }

    private void BuildTransport()
    {
        float y = -(Pad + BarHeight + 5f);

        playGlyph = Glyph(Button(new Vector2(Pad, y), ButtonSize,
            () => { music.ToggleRadioPause(); Paint(); }), "II");

        Glyph(Button(new Vector2(Pad + ButtonSize + 5f, y), SmallButton,
            () => { music.StepTrack(-1); Paint(); }), "|<");

        Glyph(Button(new Vector2(Pad + ButtonSize + SmallButton + 10f, y), SmallButton,
            () => { music.StepTrack(1); Paint(); }), ">|");
    }

    private RectTransform Button(Vector2 position, float size,
        UnityEngine.Events.UnityAction action)
    {
        GameObject obj = new GameObject("Control", typeof(RectTransform));
        obj.transform.SetParent(root, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(size, size);

        Image face = obj.AddComponent<Image>();
        face.sprite = MedievalMenuArt.Button;
        face.type = Image.Type.Sliced;
        face.color = Lavender;

        Button button = obj.AddComponent<Button>();
        button.targetGraphic = face;
        button.onClick.AddListener(action);

        return rect;
    }

    private static Text Glyph(RectTransform parent, string text)
    {
        GameObject obj = new GameObject("Signo", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Text label = obj.AddComponent<Text>();
        label.font = UiFont.Pixel;
        label.fontSize = 11;
        label.fontStyle = FontStyle.Bold;
        label.color = Ink;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.text = text;

        return label;
    }

    private void BuildTitle()
    {
        GameObject obj = new GameObject("Titulo", typeof(RectTransform));
        obj.transform.SetParent(root, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(Pad, TitleBottom);
        rect.offsetMax = new Vector2(-(Pad * 2f + ThumbSize), 0f);
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, TitleHeight);

        title = obj.AddComponent<Text>();
        title.font = UiFont.Pixel;
        title.fontSize = 12;
        title.fontStyle = FontStyle.Bold;
        title.color = Ink;
        title.alignment = TextAnchor.MiddleLeft;
        title.horizontalOverflow = HorizontalWrapMode.Overflow;
        title.verticalOverflow = VerticalWrapMode.Truncate;

        // EL TITULO TAMBIEN ABRE EL APARATO. Lo pidio explicitamente, y es lo
        // que uno intenta cuando el nombre se corta: tocar el nombre para
        // leerlo entero.
        Button open = obj.AddComponent<Button>();
        open.targetGraphic = title;
        open.onClick.AddListener(() => WalkieTalkiePanel.Toggle(root));
    }

    /// <summary>El nombre recortado a tres palabras.
    ///
    /// Pedido: "la cantidad maxima de palabras que tendra cada cancion seran
    /// 3 hasta poner los '...' de que el nombre es mas largo".
    ///
    /// SE CUENTAN PALABRAS Y NO LETRAS a proposito: cortar por letras parte
    /// una palabra al medio y el nombre deja de poder leerse. Y los puntos
    /// solo salen si de verdad se quedo algo afuera.</summary>
    internal static string ShortTitle(string full)
    {
        if (string.IsNullOrEmpty(full)) return string.Empty;

        string[] words = full.Split(new[] { ' ' },
            System.StringSplitOptions.RemoveEmptyEntries);

        if (words.Length <= MaxWords) return string.Join(" ", words);

        return string.Join(" ", words, 0, MaxWords) + "…";
    }

    private void Update()
    {
        if (root == null) return;

        // ====================== CUANDO NO ESTA ======================
        //
        // Con un cartel arriba —que es de quien es esta franja—, con el
        // aparato grande abierto (seria la misma radio dos veces), y con
        // cualquier ventana que ocupe la pantalla.
        bool show = music.TrackCount > 0
            && !BannerStack.AnyLive
            && !WalkieTalkiePanel.IsOpen
            && !FullScreenPanels.AnyOpen
            && !FullScreenPanels.ContentWindowOpen;

        if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
        if (!show) return;

        Paint();
    }

    private void Paint()
    {
        AudioClip clip = music.CurrentTrack;

        // La barra, en tiempo real.
        float fraction = clip != null && clip.length > 0f
            ? Mathf.Clamp01(music.TrackPosition / clip.length)
            : 0f;
        progress.anchorMax = new Vector2(fraction, 1f);

        playGlyph.text = clip != null && !music.RadioPaused ? "II" : "►";

        // El nombre y la caratula solo se rehacen al cambiar de pista: son
        // una cadena y un sprite, y rehacerlos por cuadro seria basura para
        // el recolector cuatro veces por segundo.
        int track = music.CatSongActive ? -1 : music.TrackIndex;
        if (track == paintedTrack) return;

        paintedTrack = track;

        string full = music.CatSongActive
            ? "Tema del gato"
            : clip != null ? music.TrackNameAt(music.TrackIndex) : "Radio";

        paintedTitle = ShortTitle(full);
        title.text = paintedTitle;
        thumb.sprite = ThumbFor(track);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
