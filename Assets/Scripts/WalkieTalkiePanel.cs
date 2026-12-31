using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using Glyph = WalkieRadioArt.Glyph;
using Skin = WalkieRadioArt.Skin;

/// <summary>Controles de la radio, junto al HUD del cinturón.</summary>
[DefaultExecutionOrder(150)]
internal sealed class WalkieTalkiePanel : MonoBehaviour
{
    private const float DesktopWidth = 552f;
    private const float TouchWidth = 660f;
    private const float MaxHeight = 432f;
    private const float MinWidth = 360f;
    private const float MixerRowHeight = 38f;
    private const float ListTop = -196f;
    private const float EmptyHeight = 207f;
    private const float MinListHeight = 296f;
    private const float EdgeMargin = 10f;
    private const float TowerGap = 12f;
    private const float LinkWidth = 44f;
    private static readonly Color Lavender = new Color32(219, 203, 252, 255);
    private static readonly Color Ivory = new Color32(255, 239, 221, 255);
    private static readonly Color Gold = new Color32(255, 213, 134, 255);
    private static readonly Color Aqua = new Color32(97, 225, 245, 255);
    private static WalkieTalkiePanel instance;

    private sealed class TrackRow
    {
        public Button Button;
        public Text Label;
        public string FullTitle;
        public Image Badge;
        public LayoutElement Layout;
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
    private RectTransform progress, timeline, conduit, spark;
    private Text elapsed;
    private Image speaker, playIcon;
    private readonly Image[] meters = new Image[8];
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
    internal static bool IsOpen => instance != null && instance.isActiveAndEnabled;
    internal static bool BlockedByDeath => PlayerDeathHandler.AwaitingRetry || RespawnCatCinematic.IsPlaying;

    internal static bool CanOpen => !BlockedByDeath && TutorialProgress.WalkieTalkieAvailable && !LevelIntroSequence.BlocksGameplay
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
        Surface(window, Skin.Case);
        // Esta junta está fuera de la caja. Sus imágenes nunca reciben toques.
        conduit = CreateRect(window, "Alimentación del pulso", Vector2.zero, Vector2.zero);
        conduit.anchorMin = conduit.anchorMax = Vector2.one;
        conduit.pivot = new Vector2(0f, 0.5f);
        Image wire = conduit.gameObject.AddComponent<Image>();
        wire.sprite = WalkieRadioArt.Icon(Glyph.Wire);
        wire.raycastTarget = false;
        spark = Picture(conduit, Glyph.Spark, 17, 0).rectTransform;
        Picture(conduit, Glyph.Plug, 24, 0, 0);

        RectTransform header = Band(window, "Sintonizador", 12, 42, 16, 16);
        Picture(header, Glyph.Receiver, 42, 26, 0);
        RectTransform caption = CreateRect(header, "Nombre", new Vector2(168, 42), Vector2.zero);
        MakeLabel(caption, "WALKIE-TALKIE", 21, Gold);
        Image wing = Picture(header, Glyph.Wing, 34, -104);
        wing.rectTransform.sizeDelta = new Vector2(34f, 20f);
        wing = Picture(header, Glyph.Wing, 34, 104);
        wing.rectTransform.sizeDelta = new Vector2(34f, 20f);
        wing.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        Button close = MakeButton(header, "", new Vector2(38f, 38f), new Vector2(-23f, -2f),
            () => CloseIfOpen(), out _, Skin.Close);
        RectTransform closeRect = (RectTransform)close.transform;
        closeRect.anchorMin = closeRect.anchorMax = Vector2.one;
        Picture(closeRect, Glyph.Cross, 20, 0);

        RectTransform display = Band(window, "Pantalla de cristal", 55, 50, 16, 16);
        Surface(display, Skin.Well);
        nowPlaying = MakeLabel(Band(display, "Pista", 3, 24, 10, 10), "", 17, Ivory);
        SetSingleLine(nowPlaying);

        status = MakeLabel(Band(display, "Estado", 24, 22, 10, 10), "", 13, Lavender);
        timeline = Band(display, "Tiempo", 24, 22, 12, 12);
        elapsed = MakeLabel(timeline, "", 13, Lavender);
        RectTransform clock = elapsed.rectTransform;
        clock.anchorMin = clock.anchorMax = new Vector2(0f, 1f);
        clock.pivot = new Vector2(0f, 1f);
        clock.sizeDelta = new Vector2(102f, 22f);
        clock.anchoredPosition = Vector2.zero;
        elapsed.alignment = TextAnchor.MiddleLeft;
        progress = Rail(timeline, 104, 2, 7, Aqua);

        previous = MakeButton(window, "", new Vector2(50f, 40f), new Vector2(-108f, -109f),
            () => { music.StepTrack(-1); Refresh(); }, out _);
        Picture(previous.transform, Glyph.Previous, 20, 0);
        next = MakeButton(window, "", new Vector2(50f, 40f), new Vector2(108f, -109f),
            () => { music.StepTrack(1); Refresh(); }, out _);
        Picture(next.transform, Glyph.Next, 20, 0);
        play = MakeButton(window, "", new Vector2(154f, 40f), new Vector2(0f, -109f),
            () => { music.ToggleRadioPause(); Refresh(); }, out playLabel, Skin.Play);
        playIcon = Picture(play.transform, Glyph.Play, 22, 22, 0);
        InsetLabel(playLabel, 37, 9);
        for (int i = 0; i < meters.Length; i++)
        {
            int sign = i < 4 ? -1 : 1;
            RectTransform bar = CreateRect(window, "Señal", new Vector2(4, 4),
                new Vector2(sign * (142 + 6 * (i % 4)), -129));
            bar.pivot = new Vector2(0.5f, 0.5f);
            meters[i] = bar.gameObject.AddComponent<Image>();
            meters[i].raycastTarget = false;
        }

        BuildMixerRow();
        if (music.TrackCount > 0) BuildTrackList();
    }

    private void BuildMixerRow()
    {
        RectTransform mixer = Band(window, "Mezclador", 153, MixerRowHeight, 16, 16);
        shuffle = MakeButton(mixer, "", new Vector2(100, MixerRowHeight), new Vector2(50, 0),
            () => { music.Shuffle = !music.Shuffle; Refresh(); }, out shuffleLabel);
        mute = MakeButton(mixer, "", new Vector2(108, MixerRowHeight), new Vector2(159, 0),
            () => { music.Muted = !music.Muted; Refresh(); }, out muteLabel);

        foreach (Button control in new[] { shuffle, mute })
        {
            RectTransform rect = (RectTransform)control.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        }
        InsetLabel(shuffleLabel, 30, 7);
        InsetLabel(muteLabel, 30, 7);
        Picture(shuffle.transform, Glyph.Shuffle, 20, 19, 0);
        speaker = Picture(mute.transform, Glyph.Disc, 24, 19, 0);

        RectTransform slot = Band(mixer, "Volumen", 0, MixerRowHeight, 218, 0);
        Surface(slot, Skin.Well);
        volume = slot.gameObject.AddComponent<Slider>();
        volume.transition = Selectable.Transition.None;

        // El área de la barra y el recorrido del centro de la perilla coinciden.
        // El Slider estira su hijo en Y, así que la altura la da el padre.
        RectTransform fill = Rail(slot, 14, 14, 15, Gold);
        RectTransform handleArea = CreateRect(slot, "Asa", Vector2.zero, Vector2.zero);
        Stretch(handleArea, new Vector2(14f, 6f), new Vector2(-14f, -6f));
        RectTransform handle = CreateRect(handleArea, "Perilla", new Vector2(25, 0), Vector2.zero);
        handle.pivot = new Vector2(0.5f, 0.5f);
        Image dial = handle.gameObject.AddComponent<Image>();
        dial.sprite = WalkieRadioArt.Icon(Glyph.Knob);
        dial.preserveAspect = true;
        volume.fillRect = fill;
        volume.handleRect = handle;
        volume.targetGraphic = dial;
        volume.value = music.RadioVolumeDisplay;
        volume.onValueChanged.AddListener(value =>
        {
            music.Volume = value;
            if (value > 0f && music.Muted) music.Muted = false;
            Refresh();
        });
    }

    private static RectTransform Rail(RectTransform parent, int left, int right, int top, Color color)
    {
        RectTransform rail = Band(parent, "Canal", top, 8, left, right);
        rail.gameObject.AddComponent<Image>().color = new Color32(64, 48, 85, 255);
        RectTransform fill = CreateRect(rail, "Nivel", Vector2.zero, Vector2.zero);
        Stretch(fill, Vector2.zero, Vector2.zero);
        fill.gameObject.AddComponent<Image>().color = color;
        RectTransform glint = Band(fill, "Reflejo", 0, 2, 0, 0);
        Image line = glint.gameObject.AddComponent<Image>();
        line.color = new Color(1f, 1f, 1f, 0.4f);
        line.raycastTarget = false;
        return fill;
    }

    private void BuildTrackList()
    {
        RectTransform tray = CreateRect(window, "Canciones", Vector2.zero, Vector2.zero);
        Stretch(tray, new Vector2(12f, 12f), new Vector2(-12f, ListTop));
        Surface(tray, Skin.Well);
        RectTransform viewport = CreateRect(tray, "Área de lectura", Vector2.zero, Vector2.zero);
        Stretch(viewport, new Vector2(6f, 5f), new Vector2(-6f, -5f));
        viewport.gameObject.AddComponent<RectMask2D>();
        ScrollRect scroll = tray.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;
        scroll.viewport = viewport;

        listContent = CreateRect(viewport, "Lista", Vector2.zero, Vector2.zero);
        listContent.anchorMin = new Vector2(0f, 1f);
        listContent.anchorMax = Vector2.one;
        VerticalLayoutGroup layout = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 2f;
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
            LayoutElement rowLayout = row.gameObject.AddComponent<LayoutElement>();
            Button button = MakeButton(row, "", Vector2.zero, Vector2.zero,
                () => { music.SelectTrack(index); Refresh(); }, out Text label);
            Stretch((RectTransform)button.transform, Vector2.zero,
                new Vector2(url == null ? 0f : -LinkWidth - 4f, 0f));
            label.alignment = TextAnchor.MiddleLeft;
            label.rectTransform.offsetMin = new Vector2(36f, 0f);
            label.rectTransform.offsetMax = new Vector2(-10f, 0f);
            SetSingleLine(label);
            trackRows.Add(new TrackRow
            {
                Button = button, Label = label, FullTitle = music.TrackNameAt(i), Layout = rowLayout,
                Badge = Picture(button.transform, Glyph.Disc, 22, 19, 0)
            });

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
        playIcon.sprite = WalkieRadioArt.Icon(playing ? Glyph.Pause : Glyph.Play);
        bool lit = (playing || interrupted) && (!music.Muted || interrupted) && music.Volume > 0f;
        for (int i = 0; i < meters.Length; i++)
        {
            int level = lit ? 1 + Mathf.RoundToInt(3f * (1f + Mathf.Sin(Time.unscaledTime * 9f + i * 2.3f))) : 1;
            meters[i].rectTransform.sizeDelta = new Vector2(4f, level * 4f);
            meters[i].color = !lit ? Lavender : level >= 6 ? Gold : Aqua;
        }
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

        bool hasClock = track != null && !interrupted;
        if (timeline.gameObject.activeSelf != hasClock) timeline.gameObject.SetActive(hasClock);
        status.enabled = !hasClock;
        if (hasClock)
            elapsed.text = FormatTime(music.TrackPosition) + " / " + FormatTime(track.length);
        else
            status.text = interrupted ? Local("La radio retomará donde iba", "The radio will pick up where it left off")
                : !available ? Local("Sin pistas .opus", "No .opus tracks") : "";
        float fraction = track != null && track.length > 0f ? Mathf.Clamp01(music.TrackPosition / track.length) : 0f;
        progress.anchorMax = new Vector2(fraction, 1f);

        for (int i = 0; i < trackRows.Count; i++)
        {
            TrackRow row = trackRows[i];
            row.Button.interactable = controls;
            bool selected = i == music.TrackIndex;
            row.Button.image.sprite = WalkieRadioArt.Plate(selected ? Skin.Active : Skin.Key);
            row.Label.color = selected ? Gold : Lavender;
            row.Badge.sprite = WalkieRadioArt.Icon(selected ? Glyph.Live : Glyph.Disc);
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
        shuffle.image.sprite = WalkieRadioArt.Plate(music.Shuffle ? Skin.Active : Skin.Key);

        mute.interactable = available;
        muteLabel.text = music.Muted ? Local("SIN SON.", "MUTED")
                                     : Local("SONIDO", "SOUND");
        speaker.sprite = AbilityHudArt.SystemIcon(music.Muted ? "SpeakerMuted" : "Speaker");
        mute.image.sprite = WalkieRadioArt.Plate(music.Muted ? Skin.Active : Skin.Key);
        volume.interactable = available;

        // El valor solo se reescribe si de verdad cambio por otro lado: si
        // no, cada refresco pisaria la palanca mientras el jugador la
        // arrastra.
        if (!Mathf.Approximately(volume.value, music.RadioVolumeDisplay))
            volume.SetValueWithoutNotify(music.RadioVolumeDisplay);
    }

    // El pulso acaba de animar su marco en LateUpdate. Sólo la toma sigue el golpe.
    private void LateUpdate()
    {
        PlaceWindow();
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

        // El HUD del pulso y el juego tienen CanvasScaler distintos. Conservar el
        // límite en reposo evita que un golpe vuelva a medir todos los títulos.
        Vector2 socket = Vector2.zero;
        bool connected = EarthPulseMini.TryGetRadioDock(out Vector2 pixels, out float limitX, out float phase);
        if (connected)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, pixels, null, out socket);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,
                new Vector2(limitX, pixels.y), null, out Vector2 limit);
            right = Mathf.Min(right, Mathf.Min(limit.x - 4f, socket.x - 26f));
        }

        RectTransform currentTower = TowerProgressHud.TowerRect;
        if (tower != currentTower)
        {
            tower = currentTower;
            towerCanvas = tower != null ? tower.GetComponentInParent<Canvas>() : null;
        }
        if (TryGetTowerBounds(parent, out Vector2 towerLeft, out Vector2 towerRight)
            && left < towerRight.x + TowerGap && left + preferredWidth > towerLeft.x - TowerGap)
        {
            float aboveTower = Mathf.Max(bottom, towerRight.y + TowerGap);
            if (top - aboveTower < minHeight && right - towerRight.x - TowerGap >= MinWidth)
                left = Mathf.Max(left, towerRight.x + TowerGap);
            else
                bottom = aboveTower;
        }

        if (right <= left || top <= bottom)
        {
            CloseIfOpen();
            return;
        }
        float roomHeight = top - bottom;
        float roomWidth = Mathf.Min(right - left, preferredWidth);
        float scale = Mathf.Min(1f, Mathf.Min(roomHeight / minHeight, roomWidth / MinWidth));
        float width = roomWidth / scale;
        float height = music.TrackCount == 0 ? EmptyHeight : Mathf.Min(MaxHeight, roomHeight) / scale;
        bool resize = Mathf.Abs(window.sizeDelta.x - width) > 0.1f
            || Mathf.Abs(window.sizeDelta.y - height) > 0.1f;
        bool scaleChanged = !Mathf.Approximately(window.localScale.x, scale);
        if (scaleChanged) window.localScale = Vector3.one * scale;
        if (resize) window.sizeDelta = new Vector2(width, height);
        window.anchoredPosition = new Vector2(left + roomWidth * 0.5f - parent.rect.center.x,
            top - parent.rect.yMax);

        if (conduit.gameObject.activeSelf != connected) conduit.gameObject.SetActive(connected);
        if (connected)
        {
            float length = (socket.x - left - roomWidth) / scale + 1f;
            float y = Mathf.Clamp((top - socket.y) / scale, 24f, height - 24f);
            conduit.anchoredPosition = new Vector2(0, -y);
            conduit.sizeDelta = new Vector2(length, 18f);
            spark.anchoredPosition = new Vector2(Mathf.Round((0.5f - phase) * (length - 10)), 0);
        }

        if (!resize && !scaleChanged) return;
        if (listContent != null)
        {
            // La lista abre con filas enteras incluso si la torre limita el alto.
            VerticalLayoutGroup layout = listContent.GetComponent<VerticalLayoutGroup>();
            float available = ((RectTransform)listContent.parent).rect.height + layout.spacing;
            float target = InputMode.IsTouch ? 38f : 31f;
            int rows = Mathf.Max(1, Mathf.FloorToInt(available / (target + layout.spacing)));
            float rowHeight = available / rows - layout.spacing;
            foreach (TrackRow row in trackRows) row.Layout.preferredHeight = rowHeight;
            LayoutRebuilder.ForceRebuildLayoutImmediate(listContent);
        }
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

    private static RectTransform Band(RectTransform parent, string name, int top, float height, int left, int right)
    {
        RectTransform rect = CreateRect(parent, name, new Vector2(-left - right, height), new Vector2(left, -top));
        rect.anchorMin = rect.pivot = new Vector2(0f, 1f);
        rect.anchorMax = Vector2.one;
        return rect;
    }

    private static Image Picture(Transform parent, Glyph glyph, int size, int x, float anchor = 0.5f)
    {
        RectTransform rect = CreateRect(parent, glyph.ToString(), Vector2.one * size, new Vector2(x, 0f));
        rect.anchorMin = rect.anchorMax = new Vector2(anchor, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = WalkieRadioArt.Icon(glyph);
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    private static Image Surface(RectTransform rect, Skin skin)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        MedievalMenuArt.Style(image, WalkieRadioArt.Plate(skin), Color.white);
        return image;
    }

    private static void InsetLabel(Text label, int left, int right)
    {
        label.rectTransform.offsetMin = new Vector2(left, 0);
        label.rectTransform.offsetMax = new Vector2(-right, 0);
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
        UnityEngine.Events.UnityAction callback, out Text label, Skin skin = Skin.Key)
    {
        RectTransform rect = CreateRect(parent, "Control", size, position);
        Image image = Surface(rect, skin);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(callback);
        label = MakeLabel(rect, text, 16, Ivory);
        return button;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
