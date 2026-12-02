using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El cartel que pregunta CÓMO se va a mover esta partida. Sale justo después
/// del de dificultad (ver `DifficultyPrompt.Choose`, que lo encadena), así que
/// las dos preguntas de partida nueva quedan juntas y en el mismo lugar.
///
/// Es un clon deliberado de `DifficultyPrompt`: misma fábrica de cartel, mismos
/// botones, misma pausa con `Time.timeScale = 0`, mismo "solo una vez por
/// partida". Se duplicó en vez de compartir una clase base porque las dos son
/// cortas y lo que tienen igual es el ESTILO, no la lógica — y el estilo ya está
/// compartido donde corresponde, en `ScreenBannerFactory`.
///
/// Solo pregunta UNA vez por partida (`GridMovementMode.HasChosen`): la tecla R
/// recarga la escena y volvería a correr la intro.
/// </summary>
public class GridMovementPrompt : MonoBehaviour
{
    private static readonly Color FreeColor = new Color(0.22f, 0.35f, 0.6f);
    private static readonly Color GridColor = new Color(0.3f, 0.26f, 0.5f);

    private ScreenBannerFactory.Parts parts;

    /// <summary>Muestra el cartel si todavía no se eligió modo en esta partida.
    /// Devuelve false si no había nada que preguntar.</summary>
    public static bool ShowIfNeeded()
    {
        if (GridMovementMode.HasChosen) return false;

        ScreenBannerFactory.Parts parts = ScreenBannerFactory.Build("CartelDeMovimiento",
            new Vector2(0f, -60f), ScreenBannerFactory.StoryHeadlineFontSize, ScreenBannerFactory.StorySubtitleFontSize);

        if (parts == null) return false;

        GridMovementPrompt prompt = parts.Root.AddComponent<GridMovementPrompt>();
        prompt.parts = parts;
        prompt.Build();

        return true;
    }

    private void Build()
    {
        parts.Headline.text = "¿CÓMO PISAS LA TORRE?";
        parts.Subtitle.text =
            "Elige cómo se mueven tú y las hordas. No se puede cambiar después: solo empezando de nuevo.";

        // LA CUADRICULA VA PRIMERA Y ES LA RECOMENDADA (pedido del duenio).
        // El orden de las llamadas ES el orden en pantalla, asi que mover el
        // bloque es todo lo que hace falta; y la etiqueta "(recomendado)" se
        // muda con el, porque dos opciones recomendadas no recomiendan nada.
        AddOption(MovementMode.Cuadricula,
            "La torre tiene baldosas  (recomendado)",
            "Tú y los enemigos caminan sobre la cuadrícula del piso: solo en cruz, y en diagonal apretando dos teclas. Siempre terminas centrado en una baldosa. Girar solo se puede al llegar al centro, así que hay que anticiparse — y los enemigos, al moverse en línea, son mucho más fáciles de adelantar con una flecha.\n\nSi no sabes cuál elegir, es esta.",
            GridColor);

        AddOption(MovementMode.Libre,
            "Vas a donde apuntas",
            "El movimiento de siempre: cualquier dirección, sin rieles.",
            FreeColor);

        // Las franjas rojas van arriba y abajo de TODO, botones incluidos.
        parts.TopAccent.transform.SetAsFirstSibling();
        parts.BottomAccent.transform.SetAsLastSibling();

        // Lo mismo que en `DifficultyPrompt`: `ScreenBannerFactory.Build` deja
        // el CanvasGroup sin raycasts porque un cartel común es un aviso
        // pasivo. Este tiene botones, así que hay que volver a prenderlos — si
        // no, se ven bien y no reaccionan a nada.
        if (parts.Group != null)
        {
            parts.Group.blocksRaycasts = true;
            parts.Group.interactable = true;
        }

        parts.Root.SetActive(true);
        parts.Root.transform.SetAsLastSibling();

        GameplayTimeScale.RequestPause(this);
    }

    private void AddOption(MovementMode mode, string title, string description, Color color)
    {
        GameObject obj = new GameObject("Opcion" + mode, typeof(RectTransform));
        obj.transform.SetParent(parts.Root.transform, false);

        Image background = obj.AddComponent<Image>();
        background.color = color;

        Button button = obj.AddComponent<Button>();
        button.targetGraphic = background;

        MovementMode captured = mode;
        button.onClick.AddListener(() => Choose(captured));

        LayoutElement layout = obj.AddComponent<LayoutElement>();
        layout.minHeight = 54f;
        layout.preferredWidth = 560f;

        VerticalLayoutGroup group = obj.AddComponent<VerticalLayoutGroup>();
        group.padding = new RectOffset(14, 14, 8, 8);
        group.spacing = 1f;
        group.childControlWidth = true;
        group.childControlHeight = true;
        group.childForceExpandWidth = true;
        group.childForceExpandHeight = false;

        CreateLine(obj.transform, GridMovementMode.GetLabel(mode).ToUpper() + "  —  " + title,
            18, FontStyle.Bold, new Color(1f, 0.92f, 0.65f));
        CreateLine(obj.transform, description, 14, FontStyle.Normal, new Color(0.88f, 0.9f, 0.95f));
    }

    private static void CreateLine(Transform parent, string content, int fontSize, FontStyle style, Color color)
    {
        GameObject obj = new GameObject("Linea", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        Text text = obj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.UpperLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.text = content;
    }

    private void Choose(MovementMode mode)
    {
        GridMovementMode.Choose(mode);

        GameplayTimeScale.Release(this);
        timeScaleRestored = true;

        Destroy(parts.Root);
    }

    private bool timeScaleRestored;

    /// <summary>Si el cartel se destruye por cualquier otro camino (recargar la
    /// escena en medio de la elección) el juego NO puede quedarse pausado para
    /// siempre.</summary>
    private void OnDestroy()
    {
        if (timeScaleRestored) return;
        GameplayTimeScale.Release(this);
    }
}
