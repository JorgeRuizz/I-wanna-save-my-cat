using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Controles de la radio, junto al HUD del cinturón.</summary>
internal sealed class WalkieTalkiePanel : MonoBehaviour
{
    private const float DesktopWidth = 552f;
    private const float TouchWidth = 660f;
    private const float MaxHeight = 432f;
    // La fila de abajo —azar, silencio y palanca de volumen— se mete entre
    // los botones de transporte y la lista, asi que el aparato crece lo que
    // ella mide.
    private const float MixerRowHeight = 36f;
    private const float MixerRowY = -158f;
    private const float ListTop = -210f;
    private const float EmptyHeight = 183f + MixerRowHeight + 6f;
    private const float MinListHeight = 254f + MixerRowHeight + 6f;
    private const float EdgeMargin = 10f;
    private const float TowerGap = 12f;
    private const float LinkWidth = 44f;
    private static readonly Color Lavender = new Color32(219, 203, 252, 255);
    private static readonly Color SoftInk = new Color32(193, 181, 219, 255);
    private static WalkieTalkiePanel instance;

    private sealed class TrackRow
    {
        public Button Button;
        public Text Label;
        public string FullTitle;
    }

    private PlayerHeadphoneMusic music;
    private RectTransform window;
    private RectTransform launcher;
    private RectTransform tower;
    private Canvas towerCanvas;
    private CanvasGroup hiddenHud;
    private float hudAlpha;
    private bool hudInteractable;
    private bool hudBlocksRaycasts;
    private RectTransform listContent;
    private Text nowPlaying;
    private Text status;
    private Text playLabel;
    private RectTransform progress;
    private Button play;
    private Button previous;
    private Button next;
    private Button shuffle;
    private Text shuffleLabel;
    private Button mute;
    private Text muteLabel;
    private Slider volume;
    private readonly List<TrackRow> trackRows = new List<TrackRow>();
    private readonly Vector3[] towerCorners = new Vector3[4];
    private string displayedTitle;
    private float refreshAt;

    /// <summary>Si el aparato grande esta abierto ahora mismo. Lo pregunta
    /// la miniatura para esconderse: las dos son la misma radio, y las dos
    /// a la vez serian dos.</summary>
    internal static bool IsOpen => instance != null;

    internal static bool CanOpen => TutorialProgress.WalkieTalkieAvailable && !LevelIntroSequence.BlocksGameplay
        && ScreenBannerFactory.IsLivePlay && PlayerInputLock.Allows
        && !FullScreenPanels.AnyOpen && !FullScreenPanels.ContentWindowOpen
        && !CatCodexWindow.IsOpen && !CatDialogue.IsActive && !DialogueBox.IsOpen;

    internal static void Toggle(RectTransform opener)
    {
        if (CloseIfOpen() || !CanOpen || opener == null) return;
        if (instance == null)
        {
            Canvas canvas = TopmostCanvas.GetMatchingGameCanvas("CanvasWalkieTalkie", TopmostCanvas.Order.Banner + 1);
            RectTransform rect = CreateRect(canvas.transform, "WalkieTalkiePanel", Vector2.zero, Vector2.zero);
            instance = rect.gameObject.AddComponent<WalkieTalkiePanel>();
            instance.window = rect;
            instance.music = PlayerHeadphoneMusic.GetOrCreate();
            instance.Build();
        }

        instance.launcher = opener;
        instance.tower = UiFind.InCanvas("TorreDeProgreso")?.GetComponent<RectTransform>();
        instance.towerCanvas = instance.tower != null ? instance.tower.GetComponentInParent<Canvas>() : null;
        instance.gameObject.SetActive(true);
        instance.HidePlayerHud();
        instance.PlaceWindow();
        instance.Refresh();
    }

    internal static bool CloseIfOpen()
    {
        if (instance == null || !instance.gameObject.activeSelf) return false;
        instance.gameObject.SetActive(false);
        return true;
    }

    private void HidePlayerHud()
    {
        GameObject hud = UiFind.InCanvas("Player HUD");
        if (hud == null || hiddenHud != null) return;

        hiddenHud = hud.GetComponent<CanvasGroup>();
        if (hiddenHud == null) hiddenHud = hud.AddComponent<CanvasGroup>();
        hudAlpha = hiddenHud.alpha;
        hudInteractable = hiddenHud.interactable;
        hudBlocksRaycasts = hiddenHud.blocksRaycasts;
        hiddenHud.alpha = 0f;
        hiddenHud.interactable = false;
        hiddenHud.blocksRaycasts = false;
    }

    private void OnDisable()
    {
        if (hiddenHud == null) return;
        hiddenHud.alpha = hudAlpha;
        hiddenHud.interactable = hudInteractable;
        hiddenHud.blocksRaycasts = hudBlocksRaycasts;
        hiddenHud = null;
    }

    private void Build()
    {
        MedievalMenuArt.Style(gameObject.AddComponent<Image>(), MedievalMenuArt.RadioPanel, Color.white);
        RectTransform header = CreateRect(window, "Cabecera", new Vector2(0f, 40f), new Vector2(0f, -11f));
        StretchWidth(header, 12f);
        MedievalMenuArt.Style(header.gameObject.AddComponent<Image>(), MedievalMenuArt.RadioHeader, Color.white);
        MakeLabel(header, "WALKIE-TALKIE", 21, MedievalMenuArt.Text);

        RectTransform iconRect = CreateRect(header, "Icono", new Vector2(26f, 26f), new Vector2(24f, -7f));
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 1f);
        Image radioIcon = iconRect.gameObject.AddComponent<Image>();
        radioIcon.sprite = PlayerBeltRadioVisual.HudIcon;
        radioIcon.preserveAspect = true;
        radioIcon.raycastTarget = false;

        Button close = MakeButton(window, "X", new Vector2(38f, 34f), new Vector2(-31f, -14f),
            () => CloseIfOpen(), out _);
        RectTransform closeRect = (RectTransform)close.transform;
        closeRect.anchorMin = closeRect.anchorMax = Vector2.one;

        RectTransform title = CreateRect(window, "Pista", new Vector2(0f, 26f), new Vector2(0f, -53f));
        StretchWidth(title, 18f);
        nowPlaying = MakeLabel(title, "", 18, Lavender);
        SetSingleLine(nowPlaying);

        RectTransform note = CreateRect(window, "Estado", new Vector2(0f, 22f), new Vector2(0f, -78f));
        StretchWidth(note, 18f);
        status = MakeLabel(note, "", 13, SoftInk);

        RectTransform bar = CreateRect(window, "Progreso", new Vector2(0f, 7f), new Vector2(0f, -103f));
        StretchWidth(bar, 24f);
        bar.gameObject.AddComponent<Image>().color = new Color32(53, 42, 74, 255);
        progress = CreateRect(bar, "Avance", Vector2.zero, Vector2.zero);
        progress.anchorMin = Vector2.zero;
        progress.anchorMax = Vector2.one;
        progress.gameObject.AddComponent<Image>().color = Lavender;

        previous = MakeButton(window, "<", new Vector2(54f, 40f), new Vector2(-114f, -119f),
            () => { music.StepTrack(-1); Refresh(); }, out _);
        play = MakeButton(window, "", new Vector2(152f, 40f), new Vector2(0f, -119f),
            () => { music.ToggleRadioPause(); Refresh(); }, out playLabel);
        next = MakeButton(window, ">", new Vector2(54f, 40f), new Vector2(114f, -119f),
            () => { music.StepTrack(1); Refresh(); }, out _);

        BuildMixerRow();

        if (music.TrackCount > 0) BuildTrackList();
    }

    /// <summary>La fila de abajo: azar, silencio y la palanca de volumen.
    ///
    /// ====================== TODO SOBRE EL MISMO REPRODUCTOR ======================
    ///
    /// Ninguno de los tres crea audio: los tres mueven propiedades del
    /// `PlayerHeadphoneMusic` que ya existe (`Shuffle`, `Muted`, `Volume`),
    /// que es el que tiene los dos `AudioSource`. Por eso cambiar el volumen
    /// no corta la cancion — el bucle de ese componente lleva el volumen
    /// real hasta el nuevo valor con el mismo movimiento de los fundidos.
    ///
    /// Y siguen funcionando con el juego en pausa por lo mismo que la musica
    /// sigue sonando: ese componente no mira el reloj del juego, y este panel
    /// se abre justamente cuando el gameplay esta detenido.</summary>
    private void BuildMixerRow()
    {
        shuffle = MakeButton(window, "", new Vector2(72f, MixerRowHeight),
            new Vector2(-(DesktopWidth * 0.5f - 52f), MixerRowY),
            () => { music.Shuffle = !music.Shuffle; Refresh(); }, out shuffleLabel);

        mute = MakeButton(window, "", new Vector2(72f, MixerRowHeight),
            new Vector2(-(DesktopWidth * 0.5f - 130f), MixerRowY),
            () => { music.Muted = !music.Muted; Refresh(); }, out muteLabel);

        RectTransform slot = CreateRect(window, "Volumen",
            new Vector2(0f, MixerRowHeight), new Vector2(42f, MixerRowY));
        StretchWidth(slot, 18f);
        slot.offsetMin = new Vector2(176f, slot.offsetMin.y);

        volume = slot.gameObject.AddComponent<Slider>();
        volume.transition = Selectable.Transition.None;
        volume.minValue = 0f;
        volume.maxValue = 1f;
        volume.wholeNumbers = false;

        // El riel, con la misma pieza que el fondo de la lista de canciones.
        RectTransform rail = CreateRect(slot, "Riel", new Vector2(0f, 10f), Vector2.zero);
        StretchWidth(rail, 10f);
        MedievalMenuArt.Style(rail.gameObject.AddComponent<Image>(),
            MedievalMenuArt.Slot, SoftInk);

        RectTransform fillArea = CreateRect(rail, "Lleno", Vector2.zero, Vector2.zero);
        Stretch(fillArea, new Vector2(2f, 2f), new Vector2(-2f, -2f));
        RectTransform fill = CreateRect(fillArea, "Barra", Vector2.zero, Vector2.zero);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        Image fillImage = fill.gameObject.AddComponent<Image>();
        fillImage.color = Lavender;

        RectTransform handleArea = CreateRect(slot, "Asa", Vector2.zero, Vector2.zero);
        Stretch(handleArea, new Vector2(10f, 0f), new Vector2(-10f, 0f));
        RectTransform handle = CreateRect(handleArea, "Perilla",
            new Vector2(14f, MixerRowHeight - 8f), Vector2.zero);
        MedievalMenuArt.Style(handle.gameObject.AddComponent<Image>(),
            MedievalMenuArt.Button, Lavender);

        volume.fillRect = fill;
        volume.handleRect = handle;
        volume.targetGraphic = handle.GetComponent<Image>();
        volume.direction = Slider.Direction.LeftToRight;
        volume.value = music.RadioVolumeDisplay;

        // SE ESCRIBE AL REPRODUCTOR Y NO AL REVES: el `Slider` es el que
        // manda mientras el dedo esta encima, y `Refresh` no le reescribe el
        // valor salvo que alguien lo haya cambiado por otro lado.
        volume.onValueChanged.AddListener(value =>
        {
            music.Volume = value;

            // Mover la palanca saca del silencio: es lo que el jugador
            // espera al subir el volumen de algo que esta mudo.
            if (value > 0f && music.Muted) music.Muted = false;
            Refresh();
        });
    }

    private void BuildTrackList()
    {
        RectTransform viewport = CreateRect(window, "Canciones", Vector2.zero, Vector2.zero);
        Stretch(viewport, new Vector2(12f, 12f), new Vector2(-12f, ListTop));
        Image backing = viewport.gameObject.AddComponent<Image>();
        MedievalMenuArt.Style(backing, MedievalMenuArt.Slot, Lavender);
        viewport.gameObject.AddComponent<RectMask2D>();
        ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;
        scroll.viewport = viewport;

        listContent = CreateRect(viewport, "Lista", Vector2.zero, Vector2.zero);
        listContent.anchorMin = new Vector2(0f, 1f);
        listContent.anchorMax = Vector2.one;
        VerticalLayoutGroup layout = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(8, 8, 7, 7);
        layout.spacing = 3f;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;
        ContentSizeFitter fitter = listContent.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = listContent;

        Dictionary<string, string> links = LoadYouTubeLinks();
        for (int i = 0; i < music.TrackCount; i++)
        {
            int index = i;
            links.TryGetValue(music.TrackFileNameAt(i), out string url);
            RectTransform row = CreateRect(listContent, "Pista", Vector2.zero, Vector2.zero);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = InputMode.IsTouch ? 40f : 34f;
            Button button = MakeButton(row, "", Vector2.zero, Vector2.zero,
                () => { music.SelectTrack(index); Refresh(); }, out Text label);
            Stretch((RectTransform)button.transform, Vector2.zero,
                new Vector2(url == null ? 0f : -LinkWidth - 4f, 0f));
            label.alignment = TextAnchor.MiddleLeft;
            label.rectTransform.offsetMin = new Vector2(10f, 0f);
            label.rectTransform.offsetMax = new Vector2(-10f, 0f);
            SetSingleLine(label);
            trackRows.Add(new TrackRow { Button = button, Label = label, FullTitle = music.TrackNameAt(i) });

            if (url != null) AddYouTubeButton(row, url);
        }
    }

    private static void AddYouTubeButton(RectTransform row, string url)
    {
        Button link = MakeButton(row, "", new Vector2(LinkWidth, 0f), Vector2.zero,
            () => Application.OpenURL(url), out _);
        link.gameObject.name = "Abrir en YouTube";
        RectTransform rect = (RectTransform)link.transform;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        RectTransform iconRect = CreateRect(rect, "YouTube", new Vector2(28f, 22f), Vector2.zero);
        iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0.5f, 0.5f);
        Image icon = iconRect.gameObject.AddComponent<Image>();
        icon.sprite = ProjectCreditsMenu.YouTubePixelSprite();
        icon.preserveAspect = true;
        icon.raycastTarget = false;
    }

    private static Dictionary<string, string> LoadYouTubeLinks()
    {
        var links = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        TextAsset manifest = Resources.Load<TextAsset>("HeadphoneMusic/YouTubeLinks");
        if (manifest == null) return links;

        foreach (string line in manifest.text.Split('\n'))
        {
            int separator = line.IndexOf('|');
            if (separator < 1 || line.TrimStart().StartsWith("#", StringComparison.Ordinal)) continue;

            string filename = line.Substring(0, separator).Trim();
            string url = line.Substring(separator + 1).Trim();
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri destination)
                || destination.Scheme != Uri.UriSchemeHttps) continue;

            string host = destination.Host;
            if (host == "www.youtube.com" || host == "youtube.com" || host == "m.youtube.com" || host == "youtu.be")
                links[filename] = destination.AbsoluteUri;
        }

        return links;
    }

    private void Update()
    {
        if (launcher == null || !CanOpen)
        {
            CloseIfOpen();
            return;
        }

        PlaceWindow();
        if (Time.unscaledTime >= refreshAt) Refresh();
    }

    private void Refresh()
    {
        refreshAt = Time.unscaledTime + 0.18f;
        AudioClip track = music.CurrentTrack;
        bool available = music.TrackCount > 0;
        bool interrupted = music.CatSongActive;
        bool controls = available && !interrupted;
        play.interactable = controls;
        previous.interactable = next.interactable = controls && music.TrackCount > 1;
        bool playing = track != null && !music.RadioPaused;
        playLabel.text = playing ? Local("PAUSA", "PAUSE") : Local("REPRODUCIR", "PLAY");

        string title = interrupted ? Local("Tema del gato rescatado", "Rescued Cat Theme")
            : track != null ? music.TrackNameAt(music.TrackIndex)
            : available ? Local("Elige una canción", "Choose a song")
                        : Local("La radio no tiene canciones", "There are no songs on the radio");
        if (displayedTitle != title)
        {
            displayedTitle = title;
            FitTitle(nowPlaying, displayedTitle);
        }

        status.text = interrupted ? Local("La radio retomará donde iba", "The radio will pick up where it left off")
            : track != null ? FormatTime(music.TrackPosition) + " / " + FormatTime(track.length)
            : !available ? Local("Sin pistas .opus", "No .opus tracks") : "";
        float fraction = track != null && track.length > 0f ? Mathf.Clamp01(music.TrackPosition / track.length) : 0f;
        progress.anchorMax = new Vector2(fraction, 1f);

        for (int i = 0; i < trackRows.Count; i++)
        {
            TrackRow row = trackRows[i];
            row.Button.interactable = controls;
            row.Button.image.color = i == music.TrackIndex ? Lavender : SoftInk;
        }

        RefreshMixerRow(available, controls);
    }

    /// <summary>Deja los tres controles de abajo contando lo que de verdad
    /// esta puesto en el reproductor.</summary>
    private void RefreshMixerRow(bool available, bool controls)
    {
        if (shuffle == null) return;

        shuffle.interactable = controls && music.TrackCount > 1;
        shuffleLabel.text = music.Shuffle ? Local("AZAR ON", "SHUFFLE ON")
                                          : Local("AZAR", "SHUFFLE");
        shuffle.image.color = music.Shuffle ? Lavender : SoftInk;

        mute.interactable = available;
        muteLabel.text = music.Muted ? Local("SIN SON.", "MUTED")
                                     : Local("SONIDO", "SOUND");
        mute.image.color = music.Muted ? SoftInk : Lavender;

        // El valor solo se reescribe si de verdad cambio por otro lado: si
        // no, cada refresco pisaria la palanca mientras el jugador la
        // arrastra.
        if (!Mathf.Approximately(volume.value, music.RadioVolumeDisplay))
            volume.SetValueWithoutNotify(music.RadioVolumeDisplay);
    }

    private void PlaceWindow()
    {
        RectTransform parent = (RectTransform)window.parent;
        Rect safe = Screen.safeArea;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safe.min, null, out Vector2 min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safe.max, null, out Vector2 max);
        float left = min.x + EdgeMargin;
        float right = max.x - EdgeMargin;
        float top = max.y - EdgeMargin;
        float bottom = min.y + EdgeMargin;
        float preferredWidth = InputMode.IsTouch ? TouchWidth : DesktopWidth;
        float minHeight = music.TrackCount > 0 ? MinListHeight : EmptyHeight;
        if (TryGetTowerBounds(parent, out Vector2 towerLeft, out Vector2 towerRight)
            && left < towerRight.x + TowerGap && left + preferredWidth > towerLeft.x - TowerGap)
        {
            float aboveTower = Mathf.Max(bottom, towerRight.y + TowerGap);
            if (top - aboveTower < minHeight && right - towerRight.x - TowerGap >= 310f)
                left = Mathf.Max(left, towerRight.x + TowerGap);
            else
                bottom = aboveTower;
        }

        if (right <= left || top <= bottom) return;
        float roomHeight = top - bottom;
        float scale = Mathf.Min(1f, roomHeight / minHeight);
        float width = Mathf.Min(right - left, preferredWidth) / scale;
        float height = Mathf.Min(music.TrackCount > 0 ? MaxHeight : EmptyHeight, roomHeight / scale);
        bool sizeChanged = !Mathf.Approximately(window.sizeDelta.x, width)
            || !Mathf.Approximately(window.sizeDelta.y, height);

        window.localScale = Vector3.one * scale;
        window.sizeDelta = new Vector2(width, height);
        window.anchoredPosition = new Vector2(left + width * scale * 0.5f - parent.rect.center.x,
            top - parent.rect.yMax);

        if (!sizeChanged) return;
        if (listContent != null) LayoutRebuilder.ForceRebuildLayoutImmediate(listContent);
        foreach (TrackRow row in trackRows)
            FitTitle(row.Label, row.FullTitle);
        FitTitle(nowPlaying, displayedTitle ?? "");
    }

    private bool TryGetTowerBounds(RectTransform parent, out Vector2 left, out Vector2 right)
    {
        left = right = Vector2.zero;
        if (tower == null || !tower.gameObject.activeInHierarchy) return false;

        tower.GetWorldCorners(towerCorners);
        Camera uiCamera = towerCanvas != null && towerCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? towerCanvas.worldCamera : null;
        Vector2 topLeft = RectTransformUtility.WorldToScreenPoint(uiCamera, towerCorners[1]);
        Vector2 topRight = RectTransformUtility.WorldToScreenPoint(uiCamera, towerCorners[2]);
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, topLeft, null, out left)
            && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, topRight, null, out right);
    }

    private static void SetSingleLine(Text label)
    {
        label.resizeTextForBestFit = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
    }

    private static void FitTitle(Text label, string title)
    {
        const string ellipsis = "...";
        float width = label.GetPixelAdjustedRect().width * label.pixelsPerUnit;
        if (string.IsNullOrEmpty(title) || width <= 0f)
        {
            label.text = "";
            return;
        }
        TextGenerationSettings settings = label.GetGenerationSettings(Vector2.zero);
        TextGenerator measurement = label.cachedTextGeneratorForLayout;
        if (measurement.GetPreferredWidth(title, settings) <= width)
        {
            label.text = title;
            return;
        }

        if (measurement.GetPreferredWidth(ellipsis, settings) > width)
        {
            label.text = "";
            return;
        }

        int[] characters = StringInfo.ParseCombiningCharacters(title);
        int low = 0;
        int high = characters.Length - 1;
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            string prefix = title.Substring(0, characters[middle]).TrimEnd();
            if (measurement.GetPreferredWidth(prefix + ellipsis, settings) <= width) low = middle;
            else high = middle - 1;
        }

        label.text = title.Substring(0, characters[low]).TrimEnd() + ellipsis;
    }

    private static string FormatTime(float seconds)
    {
        int total = Mathf.FloorToInt(seconds);
        return (total / 60) + ":" + (total % 60).ToString("00");
    }

    private static string Local(string spanish, string english) => GameLanguage.IsEnglish ? english : spanish;

    private static RectTransform CreateRect(Transform parent, string name, Vector2 size, Vector2 position)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    private static void StretchWidth(RectTransform rect, float inset)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = new Vector2(-inset * 2f, rect.sizeDelta.y);
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = min;
        rect.offsetMax = max;
    }

    private static Text MakeLabel(RectTransform parent, string value, int fontSize, Color ink)
    {
        RectTransform rect = CreateRect(parent, "Texto", Vector2.zero, Vector2.zero);
        Stretch(rect, Vector2.zero, Vector2.zero);

        Text label = rect.gameObject.AddComponent<Text>();
        label.font = UiFont.Pixel;
        label.fontSize = fontSize;
        label.color = ink;
        label.alignment = TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 10;
        label.resizeTextMaxSize = fontSize;
        label.supportRichText = false;
        label.raycastTarget = false;
        label.text = value;
        SelfLocalizedText.Mark(label);
        return label;
    }

    private static Button MakeButton(Transform parent, string text, Vector2 size, Vector2 position,
        UnityEngine.Events.UnityAction callback, out Text label)
    {
        RectTransform rect = CreateRect(parent, "Control", size, position);
        Image image = rect.gameObject.AddComponent<Image>();
        MedievalMenuArt.Style(image, MedievalMenuArt.Button, Lavender);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(callback);
        label = MakeLabel(rect, text, 16, MedievalMenuArt.Text);
        return button;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
