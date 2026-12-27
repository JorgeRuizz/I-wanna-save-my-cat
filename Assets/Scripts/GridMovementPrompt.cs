using UnityEngine;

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

        ScreenBannerFactory.ShowChoices(parts);
        GameplayTimeScale.RequestPause(this);

        // Y la pantalla queda para la pregunta: ver `OpeningChoiceHud`. Este
        // cartel puede salir solo —cuando la dificultad ya estaba elegida, ver
        // `LevelIntroSequence`— así que pide lo suyo igual que el otro.
        OpeningChoiceHud.Enter();
        hidHud = true;
    }

    private bool hidHud;

    private void AddOption(MovementMode mode, string title, string description, Color color)
    {
        bool grid = mode == MovementMode.Cuadricula;
        string label = GameLanguage.IsEnglish ? (grid ? "Grid" : "Free") : GridMovementMode.GetLabel(mode);
        ScreenBannerFactory.AddChoice(parts, "Opcion" + mode,
            label.ToUpperInvariant() + "  —  " + GameLanguage.Translate(title),
            description, color, grid ? BannerSymbols.Grid : BannerSymbols.Compass,
            () => Choose(mode));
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
        if (hidHud)
        {
            hidHud = false;
            OpeningChoiceHud.Leave();
        }

        if (timeScaleRestored) return;
        GameplayTimeScale.Release(this);
    }
}
