using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// El cartel que pregunta la dificultad al empezar la partida. Lo dispara
/// `LevelIntroSequence` justo cuando termina la presentación del nivel (la
/// cámara ya volvió al jugador y se borró el último mensaje).
///
/// PAUSA EL JUEGO (`Time.timeScale = 0`) a pedido: sin eso los enemigos
/// siguen caminando mientras el jugador lee las opciones. Todo lo de adentro
/// usa tiempo sin escalar, así que el cartel se ve bien igual con el juego
/// congelado.
///
/// Solo pregunta UNA vez por partida (`GameDifficulty.HasChosen`): la tecla R
/// recarga la escena y volvería a correr la intro, pero volver a preguntar a
/// mitad de partida no tendría sentido.
/// </summary>
public class DifficultyPrompt : MonoBehaviour
{
    private static readonly Color EasyColor = new Color(0.22f, 0.5f, 0.3f);
    private static readonly Color NormalColor = new Color(0.22f, 0.35f, 0.6f);
    private static readonly Color HardColor = new Color(0.55f, 0.2f, 0.22f);
    private static readonly Color LockedOptionColor = new Color(0.27f, 0.26f, 0.25f);
    private const string HellUnlockMessage = "Se desbloquea al vencer la dificultad Difícil.";

    private ScreenBannerFactory.Parts parts;
    private AbilityBookTestTooltip lockedDifficultyTooltip;

    /// <summary>Muestra el cartel si todavía no se eligió dificultad en esta
    /// partida. Devuelve false si no había nada que preguntar.</summary>
    public static bool ShowIfNeeded()
    {
        if (GameDifficulty.HasChosen) return false;

        ScreenBannerFactory.Parts parts = ScreenBannerFactory.Build("CartelDeDificultad",
            new Vector2(0f, -60f), ScreenBannerFactory.StoryHeadlineFontSize, ScreenBannerFactory.StorySubtitleFontSize);

        if (parts == null) return false;

        DifficultyPrompt prompt = parts.Root.AddComponent<DifficultyPrompt>();
        prompt.parts = parts;
        prompt.Build();

        return true;
    }

    private void Build()
    {
        parts.Headline.text = "¿QUÉ TAN ALTO PESA LA TORRE?";
        parts.Subtitle.text =
            "Elige con qué fuerza te va a recibir. No se puede cambiar después: solo empezando de nuevo.";

        AddOption(DifficultyLevel.Facil,
            "La torre te deja pasar",
            "Las hordas pegan y aguantan la mitad, y las grietas se cierran en 2500. Para conocer el camino sin que te cueste la vida.",
            EasyColor);

        AddOption(DifficultyLevel.Normal,
            "La torre te mide  (recomendado)",
            "El equilibrio de siempre, tal cual está afinado. Grietas de 5000. Si no sabes cuál elegir, es esta.",
            NormalColor);

        AddOption(DifficultyLevel.Dificil,
            "La torre te quiere afuera",
            "Enemigos con el doble de vida y de daño, más rápidos, y grietas de 10000. Para cuando ya conozcas el descenso.",
            HardColor);

        AddLockedOption();
        lockedDifficultyTooltip = AbilityBookTestTooltip.Create(parts.Root.transform.parent,
            HellUnlockMessage, 380f, 26f, "TooltipDificultadInfierno");

        // Las franjas rojas van arriba y abajo de TODO, botones incluidos.
        parts.TopAccent.transform.SetAsFirstSibling();
        parts.BottomAccent.transform.SetAsLastSibling();

        // ARREGLO IMPRESCINDIBLE: `ScreenBannerFactory.Build` deja el
        // CanvasGroup con blocksRaycasts e interactable en FALSE, porque un
        // cartel común es un aviso pasivo que no debe comerse los clics del
        // juego que tiene detrás. Pero ESTE cartel tiene botones: con esos
        // dos en false, el raycast atraviesa todo el panel y además Unity
        // desactiva TODOS los Selectable hijos — o sea que los botones se
        // ven bien pero no reaccionan a nada. Hay que volver a prenderlos.
        if (parts.Group != null)
        {
            parts.Group.blocksRaycasts = true;
            parts.Group.interactable = true;
        }

        parts.Root.SetActive(true);
        parts.Root.transform.SetAsLastSibling();

        GameplayTimeScale.RequestPause(this);
    }

    private void AddOption(DifficultyLevel level, string title, string description, Color color)
    {
        CreateOption("Opcion" + level,
            GameDifficulty.GetLabel(level).ToUpper() + "  —  " + title,
            description, color, () => Choose(level), false);
    }

    private void AddLockedOption()
    {
        RectTransform option = CreateOption("OpcionInfierno", "INFIERNO", "Bloqueada",
            LockedOptionColor, null, true);

        DifficultyLockedOptionHover hover = option.gameObject.AddComponent<DifficultyLockedOptionHover>();
        hover.owner = this;
        hover.target = option;
    }

    private RectTransform CreateOption(string objectName, string title, string description,
        Color color, System.Action action, bool locked)
    {
        GameObject obj = new GameObject(objectName, typeof(RectTransform));
        obj.transform.SetParent(parts.Root.transform, false);

        Image background = obj.AddComponent<Image>();
        background.color = color;

        Button button = obj.AddComponent<Button>();
        // Agregado a mano porque Unity solo autoasigna targetGraphic cuando
        // el Button se agrega desde el Inspector, no por código. Las opciones
        // habilitadas reciben así su feedback de mouse; la bloqueada conserva
        // el Image para detectar hover, pero el Button no es interactuable.
        button.targetGraphic = background;
        button.interactable = !locked;
        if (action != null) button.onClick.AddListener(() => action());

        LayoutElement layout = obj.AddComponent<LayoutElement>();
        layout.minHeight = 54f;
        layout.preferredWidth = 560f;

        VerticalLayoutGroup group = obj.AddComponent<VerticalLayoutGroup>();
        group.padding = new RectOffset(locked ? 34 : 14, 14, 8, 8);
        group.spacing = 1f;
        group.childControlWidth = true;
        group.childControlHeight = true;
        group.childForceExpandWidth = true;
        group.childForceExpandHeight = false;

        Color titleColor = locked ? new Color(0.78f, 0.76f, 0.72f) : new Color(1f, 0.92f, 0.65f);
        Color descriptionColor = locked ? new Color(0.65f, 0.64f, 0.62f) : new Color(0.88f, 0.9f, 0.95f);
        CreateLine(obj.transform, title, 18, FontStyle.Bold, titleColor);
        CreateLine(obj.transform, description, 14, FontStyle.Normal, descriptionColor);

        if (locked) BuildPadlock(obj.transform);

        return obj.GetComponent<RectTransform>();
    }

    private static void BuildPadlock(Transform parent)
    {
        GameObject obj = new GameObject("Candado", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(8f, 0f);
        rect.sizeDelta = new Vector2(16f, 16f);

        Image icon = obj.AddComponent<Image>();
        icon.sprite = PadlockSpriteFactory.BuildLocked(new Color(0.82f, 0.80f, 0.76f));
        icon.raycastTarget = false;

        LayoutElement layout = obj.AddComponent<LayoutElement>();
        layout.ignoreLayout = true;
    }

    public void ShowLockedDifficultyTooltip(RectTransform target)
    {
        if (lockedDifficultyTooltip != null) lockedDifficultyTooltip.Show(target);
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

    private void Choose(DifficultyLevel level)
    {
        GameDifficulty.Choose(level);

        // Recién ACÁ existe una dificultad de verdad, así que recién acá se
        // puede aplicar a lo que ya está en el mapa.
        DifficultyApplier.ApplyToWorld();

        GameplayTimeScale.Release(this);
        timeScaleRestored = true;

        Destroy(parts.Root);

        // Y la segunda pregunta de partida nueva, encadenada acá y no en
        // `LevelIntroSequence`: las dos tienen que salir una detrás de la otra,
        // y este es el único punto que sabe cuándo terminó la primera.
        //
        // El `timeScaleRestored` de arriba es lo que hace que esto sea seguro.
        // Sin él, el `OnDestroy` de este cartel corría al final del cuadro,
        // veía `timeScale` en 0 (puesto por el cartel NUEVO) y lo "restauraba"
        // a 1 — despausando el cartel de movimiento en el instante de
        // aparecer, con los enemigos caminando detrás mientras el jugador lee.
        GridMovementPrompt.ShowIfNeeded();
    }

    private bool timeScaleRestored;

    /// <summary>Si el cartel se destruye por cualquier otro camino (recargar
    /// la escena en medio de la elección) el juego NO puede quedarse pausado
    /// para siempre.</summary>
    private void OnDestroy()
    {
        if (lockedDifficultyTooltip != null) Destroy(lockedDifficultyTooltip.gameObject);

        if (timeScaleRestored) return;
        GameplayTimeScale.Release(this);
    }
}

/// <summary>Conecta el hover de la opción bloqueada al tooltip compartido.</summary>
public class DifficultyLockedOptionHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [HideInInspector] public DifficultyPrompt owner;
    [HideInInspector] public RectTransform target;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (owner != null) owner.ShowLockedDifficultyTooltip(target);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (owner != null) owner.ShowLockedDifficultyTooltip(null);
    }
}

/// <summary>
/// Le aplica la dificultad al mundo que YA existe, y protege al jugador hasta
/// que haya elegido.
///
/// EL PROBLEMA DE FONDO ES DE ORDEN. Todo lo que depende de la dificultad —la
/// vida de las Grietas, el daño y la vida de los enemigos— se resuelve en el
/// `Awake` de cada objeto, o sea al cargar la escena. Pero la pregunta de
/// dificultad sale mucho después, al terminar la presentación de cámara. En el
/// medio ya nacieron las Grietas y los primeros enemigos, todos leyendo el
/// valor por defecto (Normal). Resultado: elegir Fácil no bajaba nada de lo que
/// ya estaba.
///
/// No se arregla moviendo el `Awake` —algo tiene que existir antes de que haya
/// a quién preguntarle— sino volviendo a aplicar la dificultad una sola vez,
/// en el instante de la elección. Y es seguro hacerlo: hasta ese momento la
/// dificultad vale Normal, cuyos multiplicadores son todos 1, así que lo que
/// corrió antes no tocó nada y esta es la primera aplicación real.
/// </summary>
public static class DifficultyApplier
{
    public static void ApplyToWorld()
    {
        foreach (SpawnPointObjective rift in Object.FindObjectsOfType<SpawnPointObjective>())
        {
            if (rift != null) rift.ReapplyDifficultyHealth();
        }

        foreach (GoblinAI goblin in Object.FindObjectsOfType<GoblinAI>())
        {
            if (goblin != null) goblin.ReapplyDifficulty();
        }

        WaveManager waves = Object.FindObjectOfType<WaveManager>();
        if (waves != null) waves.RefreshRoundTotalEnemyHealth();
    }

    // ====================== LA PROTECCION DE LA APERTURA SE MUDO ======================
    //
    // Acá vivían `ProtectPlayerUntilChosen` y `SetPlayerProtected`, que hacían
    // invulnerable al jugador hasta que contestaba el cartel de dificultad.
    // Nacieron por un caso concreto y bueno: "el jugador puede nacer encima de
    // una Trampa de Pinchos y empezar a perder vida mientras lee el cartel,
    // sin poder moverse ni esquivar nada".
    //
    // Ese caso sigue cubierto, por `OpeningImmunity` (L2-18), que además
    // protege a los Centros, agrega la gracia jugable, vale para una ranura
    // cargada —donde la dificultad ya estaba elegida y esto no se prendía
    // nunca— y sobre todo NO escribe `Health.IsInvulnerable` a ciegas:
    // `SetPlayerProtected(false)` en esta misma línea borraba la gracia de
    // reaparición o el escudo de un Dash que estuvieran puestos.
}
