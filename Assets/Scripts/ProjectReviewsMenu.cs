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
    private static readonly Color Gold = new Color(1f, 0.8f, 0.3f);
    private static readonly Color Purple = new Color(0.38f, 0.12f, 0.62f);
    private static readonly Color Paper = new Color(0.96f, 0.92f, 1f);

    private Review[] reviews = new Review[0];
    private GameObject overlay;
    private RectTransform panel;
    private RectTransform content;
    private ScrollRect scroll;
    private Text title, author, pageNumber;
    private Button previous, next, source;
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
        Image image = root.GetComponent<Image>();
        image.sprite = UIPanelFactory.RoundedWhite();
        image.type = Image.Type.Sliced;
        image.color = new Color(0.42f, 0.24f, 0.57f);
        Button button = root.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(OpenFromMenu);
        Text label = MakeLabel("Etiqueta", rect, GameLanguage.IsEnglish ? "REVIEWS" : "RESEÑAS", 15, Color.white,
            TextAnchor.MiddleCenter);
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
        Image border = panel.gameObject.AddComponent<Image>();
        border.sprite = UIPanelFactory.RoundedWhite();
        border.type = Image.Type.Sliced;
        border.color = Gold;

        RectTransform inside = NewRect("Interior", panel);
        Stretch(inside, 3, 3, 3, 3);
        Image background = inside.gameObject.AddComponent<Image>();
        background.sprite = UIPanelFactory.RoundedWhite();
        background.type = Image.Type.Sliced;
        background.color = new Color(0.07f, 0.055f, 0.12f, 1f);

        title = MakeLabel("Título", inside, "", 25, Gold, TextAnchor.MiddleLeft);
        AnchorTop(title.rectTransform, 20, 14, 70, 36);
        Button close = MakeButton(inside, "X", () => CloseIfOpen());
        RectTransform closeRect = (RectTransform)close.transform;
        closeRect.anchorMin = closeRect.anchorMax = new Vector2(1, 1);
        closeRect.pivot = new Vector2(1, 1);
        closeRect.anchoredPosition = new Vector2(-14, -12);
        closeRect.sizeDelta = new Vector2(38, 36);

        author = MakeLabel("Autor", inside, "", 17, Gold, TextAnchor.MiddleLeft);
        AnchorTop(author.rectTransform, 20, 51, 20, 28);

        RectTransform viewport = NewRect("Página", inside);
        Stretch(viewport, 20, 62, 20, 84);
        Image paper = viewport.gameObject.AddComponent<Image>();
        paper.color = Paper;
        viewport.gameObject.AddComponent<RectMask2D>();
        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 35f;
        scroll.viewport = viewport;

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
        bodyText.color = Purple;
        bodyText.alignment = TextAlignmentOptions.TopLeft;
        bodyText.margin = new Vector4(16, 14, 16, 14);
        bodyText.enableWordWrapping = true;
        bodyText.richText = true;
        bodyText.raycastTarget = true;
        linkHandler = content.gameObject.AddComponent<ReviewLinkHandler>();
        linkHandler.Initialize(bodyText, links);
        scroll.content = content;

        previous = MakeButton(inside, "‹", () => ChangePage(-1));
        next = MakeButton(inside, "›", () => ChangePage(1));
        source = MakeButton(inside, "", OpenSource);
        Button all = MakeButton(inside, "itch.io", () => OpenUrl(CommentsUrl));
        AnchorBottom((RectTransform)previous.transform, 20, 14, 42, 34);
        AnchorBottom((RectTransform)next.transform, 68, 14, 42, 34);
        pageNumber = MakeLabel("Página actual", inside, "", 16, Color.white, TextAnchor.MiddleLeft);
        AnchorBottom(pageNumber.rectTransform, 120, 14, 85, 34);
        RectTransform srcRect = (RectTransform)source.transform;
        srcRect.anchorMin = srcRect.anchorMax = new Vector2(1, 0);
        srcRect.pivot = new Vector2(1, 0);
        srcRect.anchoredPosition = new Vector2(-100, 14);
        srcRect.sizeDelta = new Vector2(132, 34);
        RectTransform allRect = (RectTransform)all.transform;
        allRect.anchorMin = allRect.anchorMax = new Vector2(1, 0);
        allRect.pivot = new Vector2(1, 0);
        allRect.anchoredPosition = new Vector2(-20, 14);
        allRect.sizeDelta = new Vector2(72, 34);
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
        panel.sizeDelta = new Vector2(Mathf.Max(200, Mathf.Min(800, canvas.rect.width - 24)),
            Mathf.Max(180, Mathf.Min(540, canvas.rect.height - 24)));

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

        Canvas.ForceUpdateCanvases();
        float width = Mathf.Max(100f, content.rect.width);
        float height = bodyText.GetPreferredValues(bodyText.text, width, 100000f).y;
        content.sizeDelta = new Vector2(0, Mathf.Max(32f, height + 8f));
        bodyText.ForceMeshUpdate();
        scroll.verticalNormalizedPosition = 1f;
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

    private static Button MakeButton(RectTransform parent, string value, UnityEngine.Events.UnityAction action)
    {
        RectTransform rect = NewRect("Botón " + value, parent);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = UIPanelFactory.RoundedWhite();
        image.type = Image.Type.Sliced;
        image.color = new Color(0.31f, 0.2f, 0.47f);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        Text label = MakeLabel("Texto", rect, value, 15, Color.white, TextAnchor.MiddleCenter);
        Stretch(label.rectTransform, 3, 1, 3, 1);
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

