using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Comentarios de la comunidad cargados desde Resources/Community/Reviews.
/// El contenido conserva su idioma y enlaza al comentario de origen.</summary>
[DisallowMultipleComponent]
public sealed class ProjectReviewsMenu : MonoBehaviour
{
    [Serializable] private class Review
    {
        public string author;
        public string date;
        public string sourceUrl;
        public string body;
        public string bodyEn;
    }

    [Serializable] private class ReviewFile { public Review[] reviews; }

    private const string DataPath = "Community/Reviews";
    private const string CommentsUrl = "https://jorgeruizz.itch.io/i-wanna-save-my-cat#comments";
    private static ProjectReviewsMenu instance;
    private static int closedFrame = -1;
    private static readonly Color Ink = new Color32(55, 36, 78, 255);
    private static readonly Color Paper = new Color32(237, 222, 193, 255);

    private Review[] reviews = new Review[0];
    private GameObject overlay;
    private RectTransform panel;
    private RectTransform pageFrame;
    private RectTransform content;
    private ScrollRect scroll;
    private Text title, author, pageNumber;
    private Button previous, next, source, all;
    private TextMeshProUGUI bodyText;
    private ReviewLinkHandler linkHandler;
    private TMP_FontAsset fontAsset;
    private TMP_SpriteAsset emojiAsset;
    private readonly List<string> links = new List<string>();
    private int page;
    private int lastWidth, lastHeight;
    private bool lastEnglish;

    public bool IsOpen => overlay != null && overlay.activeSelf;
    public static bool AnyOpen => instance != null && instance.IsOpen;
    public static bool BlocksEscape => AnyOpen || closedFrame == Time.frameCount;

    private void Awake() { instance = this; }

    /// <summary>Comparte la fila inferior de créditos para mantener el menú dentro
    /// de sus límites en pantallas pequeñas.</summary>
    public static void AttachMenuButton(GameObject menu)
    {
        if (menu == null || menu.transform.Find("Reseñas") != null) return;
        Transform credits = menu.transform.Find("Créditos");
        RectTransform original = credits as RectTransform;
        if (original == null) return;

        Vector2 center = original.anchoredPosition;
        Vector2 size = original.sizeDelta;
        float gap = 6f;
        float halfWidth = (size.x - gap) * 0.5f;
        if (halfWidth < 50f) return;
        original.sizeDelta = new Vector2(halfWidth, size.y);
        original.anchoredPosition = center - Vector2.right * ((halfWidth + gap) * 0.5f);

        GameObject root = new GameObject("Reseñas", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rect = (RectTransform)root.transform;
        rect.SetParent(menu.transform, false);
        rect.anchorMin = original.anchorMin;
        rect.anchorMax = original.anchorMax;
        rect.pivot = original.pivot;
        rect.sizeDelta = original.sizeDelta;
        rect.anchoredPosition = center + Vector2.right * ((halfWidth + gap) * 0.5f);
        // La misma placa que el resto del panel que lo contiene (ver
        // `MenuPanelUI`): este boton vive adentro del resumen de partida.
        Image image = root.GetComponent<Image>();
        AbilityHudArt.StylePlate(image, AbilityHudArt.PlateOn);
        Button button = root.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(OpenFromMenu);
        Text label = MakeLabel("Etiqueta", rect, L("RESEÑAS", "REVIEWS"), 17,
            MedievalMenuArt.Text, TextAnchor.MiddleCenter);
        label.fontStyle = FontStyle.Bold;
        Stretch(label.rectTransform, 4f, 1f, 4f, 1f);
        root.AddComponent<ReviewMenuLabel>().Initialize(label);
    }

    private static void OpenFromMenu()
    {
        if (instance == null) instance = FindObjectOfType<ProjectReviewsMenu>();
        if (instance != null) instance.Open();
    }

    public void Open()
    {
        if (overlay == null) Build();
        if (overlay == null) return;
        overlay.SetActive(true);
        page = 0;
        RenderPage();
    }

    public bool CloseIfOpen()
    {
        if (!IsOpen) return false;
        overlay.SetActive(false);
        closedFrame = Time.frameCount;
        return true;
    }

    private void Build()
    {
        Canvas canvas = TopmostCanvas.GetMatchingGameCanvas("CanvasResenasProyecto",
            TopmostCanvas.Order.Menu + 110);
        if (canvas == null) return;

        TextAsset data = Resources.Load<TextAsset>(DataPath);
        if (data != null)
        {
            try
            {
                ReviewFile file = JsonUtility.FromJson<ReviewFile>(data.text);
                if (file != null && file.reviews != null) reviews = file.reviews;
            }
            catch (Exception e) { Debug.LogWarning("No se pudieron leer las reseñas. " + e.Message); }
        }

        try { fontAsset = TMP_FontAsset.CreateFontAsset(UiFont.Pixel); }
        catch (Exception e)
        {
            Debug.LogWarning("No se pudo crear la fuente de comentarios. " + e.Message);
        }
        try { emojiAsset = ReviewEmojiArt.Create(); }
        catch (Exception e)
        {
            Debug.LogWarning("No se pudieron cargar los emojis de reseñas. " + e.Message);
            emojiAsset = null;
        }
        overlay = NewRect("Reseñas", canvas.transform).gameObject;
        Stretch((RectTransform)overlay.transform, 0, 0, 0, 0);
        Image dim = overlay.AddComponent<Image>();
        dim.color = new Color(0.025f, 0.015f, 0.055f, 0.9f);

        panel = NewRect("Panel", overlay.transform);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
        panel.anchoredPosition = Vector2.zero;
        MedievalMenuArt.Style(panel.gameObject.AddComponent<Image>(), MedievalMenuArt.Panel, Color.white);

        RectTransform inside = NewRect("Interior", panel);
        Stretch(inside, 8, 8, 8, 8);
        RectTransform header = NewRect("Franja de título", inside);
        AnchorTop(header, 10, 8, 10, 48);
        Image headerImage = header.gameObject.AddComponent<Image>();
        MedievalMenuArt.Style(headerImage, MedievalMenuArt.Header, Color.white);
        headerImage.raycastTarget = false;

        title = MakeLabel("Título", inside, "", 25, MedievalMenuArt.Gold, TextAnchor.MiddleLeft);
        title.resizeTextForBestFit = true;
        title.resizeTextMinSize = 13;
        title.resizeTextMaxSize = 25;
        AnchorTop(title.rectTransform, 24, 14, 67, 36);
        Button close = MakeButton(inside, "X", MedievalMenuArt.Danger, () => CloseIfOpen());
        RectTransform closeRect = (RectTransform)close.transform;
        closeRect.anchorMin = closeRect.anchorMax = new Vector2(1, 1);
        closeRect.pivot = new Vector2(1, 1);
        closeRect.anchoredPosition = new Vector2(-17, -14);
        closeRect.sizeDelta = new Vector2(38, 36);

        author = MakeLabel("Autor", inside, "", 17, MedievalMenuArt.Muted, TextAnchor.MiddleLeft);
        AnchorTop(author.rectTransform, 24, 56, 24, 28);

        pageFrame = NewRect("Marco de lectura", inside);
        MedievalMenuArt.Style(pageFrame.gameObject.AddComponent<Image>(), MedievalMenuArt.Slot, MedievalMenuArt.Neutral);
        RectTransform viewport = NewRect("Página", pageFrame);
        Stretch(viewport, 9, 9, 25, 9);
        Image paper = viewport.gameObject.AddComponent<Image>();
        paper.color = Paper;
        viewport.gameObject.AddComponent<RectMask2D>();
        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 35f;
        scroll.viewport = viewport;
        scroll.verticalScrollbar = ShopRowListBuilder.BuildScrollbar(pageFrame);
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

        content = NewRect("Texto", viewport);
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        bodyText = content.gameObject.AddComponent<TextMeshProUGUI>();
        if (fontAsset != null) bodyText.font = fontAsset;
        bodyText.spriteAsset = emojiAsset;
        bodyText.fontSize = 21;
        bodyText.color = Ink;
        bodyText.alignment = TextAlignmentOptions.TopLeft;
        bodyText.margin = new Vector4(16, 14, 16, 14);
        bodyText.enableWordWrapping = true;
        bodyText.overflowMode = TextOverflowModes.Overflow;
        bodyText.maxVisibleCharacters = int.MaxValue;
        bodyText.maxVisibleLines = int.MaxValue;
        bodyText.richText = true;
        bodyText.raycastTarget = true;
        linkHandler = content.gameObject.AddComponent<ReviewLinkHandler>();
        linkHandler.Initialize(bodyText, links);
        scroll.content = content;

        previous = MakeButton(inside, "‹", MedievalMenuArt.Neutral, () => ChangePage(-1));
        next = MakeButton(inside, "›", MedievalMenuArt.Neutral, () => ChangePage(1));
        source = MakeButton(inside, "", MedievalMenuArt.Primary, OpenSource);
        all = MakeButton(inside, "itch.io", MedievalMenuArt.Neutral, () => OpenUrl(CommentsUrl));
        pageNumber = MakeLabel("Página actual", inside, "", 16, MedievalMenuArt.Muted, TextAnchor.MiddleLeft);
        overlay.SetActive(false);
    }

    private void Update()
    {
        if (!IsOpen) return;
        if (lastWidth != Screen.width || lastHeight != Screen.height ||
            lastEnglish != GameLanguage.IsEnglish)
            RenderPage();
    }

    private void RenderPage()
    {
        if (overlay == null || !IsOpen) return;
        lastWidth = Screen.width;
        lastHeight = Screen.height;
        lastEnglish = GameLanguage.IsEnglish;
        Canvas.ForceUpdateCanvases();
        RectTransform canvas = panel.parent as RectTransform;
        if (canvas == null) return;
        Vector2 available = canvas.rect.size - Vector2.one * 24f;
        Vector2 size = new Vector2(Mathf.Clamp(available.x, 300f, 800f),
            Mathf.Clamp(available.y, 320f, 540f));
        panel.sizeDelta = size;
        float scale = Mathf.Clamp01(Mathf.Min(available.x / size.x, available.y / size.y));
        panel.localScale = Vector3.one * scale;
        LayoutFooter(size.x);

        title.text = L("COMENTARIOS", "COMMUNITY COMMENTS");
        SetButtonText(source, L("Ver comentario", "View comment"));
        bool hasReview = reviews.Length > 0;
        previous.interactable = hasReview && page > 0;
        next.interactable = hasReview && page < reviews.Length - 1;
        source.interactable = hasReview;
        links.Clear();

        if (!hasReview)
        {
            author.text = "";
            pageNumber.text = "0 / 0";
            bodyText.text = L("Todavía no hay comentarios guardados.", "No saved comments yet.");
        }
        else
        {
            page = Mathf.Clamp(page, 0, reviews.Length - 1);
            Review review = reviews[page];
            author.text = (review.author ?? "") + "   ·   " + (review.date ?? "");
            pageNumber.text = (page + 1) + " / " + reviews.Length;
            bodyText.text = Format((GameLanguage.IsEnglish && !string.IsNullOrEmpty(review.bodyEn)) ? review.bodyEn : (review.body ?? ""));
        }

        // Medir el texto ya compuesto a su ancho real incluye los saltos,
        // glifos y sprites que terminan ocupando espacio en la página.
        bodyText.ComputeMarginSize();
        bodyText.ForceMeshUpdate();
        float textBottom = bodyText.textInfo.lineCount > 0 ? bodyText.textBounds.min.y : 0f;
        float height = content.rect.yMax - textBottom + bodyText.margin.w;
        content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(32f, height));
        bodyText.ForceMeshUpdate();
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 1f;
    }

    private void LayoutFooter(float width)
    {
        bool compact = width < 450f;
        float pagingBottom = compact ? 52f : 10f;
        Stretch(pageFrame, 14, pagingBottom + 45f, 14, 88);
        AnchorBottom((RectTransform)previous.transform, 14, pagingBottom, 42, 36);
        AnchorBottom((RectTransform)next.transform, 62, pagingBottom, 42, 36);
        AnchorBottom(pageNumber.rectTransform, 114, pagingBottom, 72, 36);
        AnchorBottomRight((RectTransform)source.transform, 90, Mathf.Min(132f, width - 120f));
        AnchorBottomRight((RectTransform)all.transform, 14, 68);
    }

    private static void AnchorBottomRight(RectTransform rect, float right, float width)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-right, 10f);
        rect.sizeDelta = new Vector2(width, 36f);
    }

    private void ChangePage(int delta)
    {
        int target = Mathf.Clamp(page + delta, 0, Mathf.Max(0, reviews.Length - 1));
        if (target == page) return;
        page = target;
        RenderPage();
    }

    private void OpenSource()
    {
        if (page >= 0 && page < reviews.Length) OpenUrl(reviews[page].sourceUrl);
    }

    internal static void OpenUrl(string url)
    {
        Uri parsed;
        if (Uri.TryCreate(url, UriKind.Absolute, out parsed) &&
            (parsed.Scheme == Uri.UriSchemeHttps || parsed.Scheme == Uri.UriSchemeHttp))
            Application.OpenURL(parsed.AbsoluteUri);
    }

    private string Format(string html)
    {
        StringBuilder output = new StringBuilder();
        Stack<bool> anchors = new Stack<bool>();
        foreach (Match token in Regex.Matches(html, @"<[^>]*>|[^<]+"))
        {
            string value = token.Value;
            if (value[0] == '<')
            {
                string tag = value.ToLowerInvariant();
                if (tag.StartsWith("<a ") || tag == "<a>")
                {
                    Match href = Regex.Match(value, @"href\s*=\s*[""']([^""']+)[""']",
                        RegexOptions.IgnoreCase);
                    string url = href.Success ? WebUtility.HtmlDecode(href.Groups[1].Value) : "";
                    Uri uri;
                    bool valid = Uri.TryCreate(url, UriKind.Absolute, out uri) &&
                        (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
                    anchors.Push(valid);
                    if (valid)
                    {
                        int id = links.Count;
                        links.Add(uri.AbsoluteUri);
                        output.Append("<link=\"").Append(id).Append("\"><color=#A51C72><u>");
                    }
                }
                else if (tag == "</a>")
                {
                    if (anchors.Count > 0 && anchors.Pop()) output.Append("</u></color></link>");
                }
                else if (tag == "<strong>" || tag == "<b>") output.Append("<b>");
                else if (tag == "</strong>" || tag == "</b>") output.Append("</b>");
                else if (tag == "<em>" || tag == "<i>") output.Append("<i>");
                else if (tag == "</em>" || tag == "</i>") output.Append("</i>");
                else if (tag == "<del>" || tag == "<s>") output.Append("<s>");
                else if (tag == "</del>" || tag == "</s>") output.Append("</s>");
                else if (tag == "<h2>") output.Append("<size=130%><b>");
                else if (tag == "</h2>") output.Append("</b></size>\n");
                else if (tag == "</p>") output.Append("\n\n");
                else if (tag.StartsWith("<br")) output.Append('\n');
                continue;
            }

            string decoded = Regex.Replace(WebUtility.HtmlDecode(value), @"\s+", " ");
            for (int i = 0; i < decoded.Length; i++)
            {
                int code = char.ConvertToUtf32(decoded, i);
                if (char.IsHighSurrogate(decoded[i])) i++;
                if (code == 0xFE0F) continue;
                int emoji = ReviewEmojiArt.IndexOf(code);
                if (emoji >= 0 && emojiAsset != null)
                    output.Append("<sprite index=").Append(emoji).Append(">");
                else if (code == '<' || code == '>') output.Append(code == '<' ? '‹' : '›');
                else output.Append(char.ConvertFromUtf32(code));
            }
        }
        return output.ToString().Trim();
    }

    private static string L(string es, string en) => GameLanguage.IsEnglish ? en : es;

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return (RectTransform)obj.transform;
    }

    private static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static void AnchorTop(RectTransform rect, float left, float top, float right, float height)
    {
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 1);
        rect.offsetMin = new Vector2(left, -top - height);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static void AnchorBottom(RectTransform rect, float left, float bottom, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(left, bottom);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static Text MakeLabel(string name, RectTransform parent, string value, int size,
        Color color, TextAnchor alignment)
    {
        RectTransform rect = NewRect(name, parent);
        Text label = rect.gameObject.AddComponent<Text>();
        label.font = UiFont.Pixel;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.text = value;
        label.raycastTarget = false;
        return label;
    }

    private static Button MakeButton(RectTransform parent, string value, Color tint,
        UnityEngine.Events.UnityAction action)
    {
        RectTransform rect = NewRect("Botón " + value, parent);
        Image image = rect.gameObject.AddComponent<Image>();
        MedievalMenuArt.Style(image, MedievalMenuArt.Button, tint);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        Text label = MakeLabel("Texto", rect, value, 15, MedievalMenuArt.Text, TextAnchor.MiddleCenter);
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 11;
        label.resizeTextMaxSize = 15;
        Stretch(label.rectTransform, 5f, 3f, 5f, 3f);
        return button;
    }

    private static void SetButtonText(Button button, string value)
    {
        Text label = button.GetComponentInChildren<Text>();
        if (label != null) label.text = value;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        if (overlay != null) Destroy(overlay);
        if (emojiAsset != null)
        {
            Texture texture = emojiAsset.spriteSheet;
            if (emojiAsset.material != null) Destroy(emojiAsset.material);
            Destroy(emojiAsset);
            if (texture != null) Destroy(texture);
        }
        if (fontAsset != null)
        {
            if (fontAsset.material != null) Destroy(fontAsset.material);
            if (fontAsset.atlasTextures != null)
                foreach (Texture2D texture in fontAsset.atlasTextures)
                    if (texture != null) Destroy(texture);
            Destroy(fontAsset);
        }
    }
}

public sealed class ReviewMenuLabel : MonoBehaviour
{
    private Text label;

    public void Initialize(Text text)
    {
        label = text;
        Refresh();
    }

    private void OnEnable() { GameLanguage.LanguageChanged += Refresh; Refresh(); }
    private void OnDisable() { GameLanguage.LanguageChanged -= Refresh; }

    private void Refresh()
    {
        if (label != null) label.text = GameLanguage.IsEnglish ? "REVIEWS" : "RESEÑAS";
    }
}

public sealed class ReviewLinkHandler : MonoBehaviour, IPointerClickHandler
{
    private TMP_Text text;
    private List<string> links;

    public void Initialize(TMP_Text text, List<string> links)
    {
        this.text = text;
        this.links = links;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (text == null || links == null) return;
        int index = TMP_TextUtilities.FindIntersectingLink(text, eventData.position, eventData.pressEventCamera);
        if (index < 0) return;
        int id;
        if (int.TryParse(text.textInfo.linkInfo[index].GetLinkID(), out id) && id >= 0 && id < links.Count)
            ProjectReviewsMenu.OpenUrl(links[id]);
    }
}

