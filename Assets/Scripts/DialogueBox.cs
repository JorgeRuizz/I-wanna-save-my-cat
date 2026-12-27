using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Un cuadro de diálogo: quién habla, su retrato, lo que dice, y un botón para
/// seguir. Opcionalmente, con respuestas para elegir.
///
/// QUÉ LO SEPARA DE UN CARTEL. Los carteles de `ScreenBannerFactory` son una voz
/// sin dueño: aparece texto y nadie lo está diciendo. Acá hay un retrato y un
/// nombre, así que cada explicación pasa a ser ALGUIEN ayudándote — que es lo
/// que el gato y el Centro de Energía son (ver `PLAN.md` 7.6).
///
/// Reusa el mismo cartel de ancho fijo que todo el resto de la interfaz, así
/// que hereda gratis el salto de línea y el tamaño parejo (ver `PLAN.md` 6.1).
/// Lo único que agrega es el retrato y los botones de respuesta.
///
/// PAUSA EL JUEGO mientras está abierto, igual que `DifficultyPrompt`: si no,
/// los goblins siguen caminando mientras el jugador lee.
/// </summary>
public class DialogueBox : MonoBehaviour
{
    /// <summary>Cuánto baja el cuadro respecto del centro de la pantalla.
    /// Negativo = hacia abajo.</summary>
    private const float BottomOffset = -170f;

    private ScreenBannerFactory.Parts parts;

    /// <summary>True mientras haya un diálogo en pantalla. Lo mira el tutorial
    /// para esperar sin tener que llevar banderas propias.</summary>
    public static bool IsOpen { get; private set; }

    /// <summary>Un diálogo normal: habla, y un botón para seguir.
    ///
    /// `skipLabel`/`onSkip` agregan un segundo botón, apagado de color, para
    /// salirse de toda la secuencia. Va en CADA cuadro y no una sola vez al
    /// principio, porque quien se quiere saltar una explicación casi nunca lo
    /// decide antes de empezar a leerla: lo decide a la mitad.</summary>
    public static DialogueBox Say(string speaker, Sprite portrait, string body, Action onContinue,
        string skipLabel = null, Action onSkip = null)
    {
        DialogueBox box = Build(speaker, portrait, body);
        if (box == null)
        {
            onContinue?.Invoke();
            return null;
        }

        box.AddButton("Continuar", new Color(0.22f, 0.35f, 0.6f), onContinue);

        if (!string.IsNullOrEmpty(skipLabel))
        {
            // Gris y sin brillo: está disponible, pero no compite con
            // "Continuar" por la mirada.
            box.AddButton(skipLabel, new Color(0.2f, 0.21f, 0.24f), onSkip);
        }

        box.Open();

        return box;
    }

    /// <summary>Un diálogo con respuestas. Devuelve el índice elegido.</summary>
    public static DialogueBox Ask(string speaker, Sprite portrait, string body, string[] options, Action<int> onChosen)
    {
        DialogueBox box = Build(speaker, portrait, body);
        if (box == null)
        {
            onChosen?.Invoke(0);
            return null;
        }

        for (int i = 0; i < options.Length; i++)
        {
            int index = i;
            box.AddButton(options[i], new Color(0.24f, 0.3f, 0.42f), () => onChosen?.Invoke(index));
        }

        box.Open();
        return box;
    }

    private static DialogueBox Build(string speaker, Sprite portrait, string body)
    {
        // Abajo en la pantalla, no al medio.
        //
        // Al medio tapaba justo lo que el diálogo estaba señalando: cuando la
        // cámara enfocaba al Centro de Energía para presentarlo, el cuadro le
        // caía encima y el jugador leía sobre algo que no podía ver. Un cuadro
        // de diálogo habla SOBRE la escena, así que no puede ocupar el lugar
        // donde está la escena.
        ScreenBannerFactory.Parts parts = ScreenBannerFactory.Build("CuadroDeDialogo",
            new Vector2(0f, BottomOffset), ScreenBannerFactory.StoryHeadlineFontSize, ScreenBannerFactory.StorySubtitleFontSize);

        if (parts == null) return null;

        DialogueBox box = parts.Root.AddComponent<DialogueBox>();
        box.parts = parts;

        parts.Headline.text = speaker;
        parts.Subtitle.text = body;

        box.AddPortrait(portrait);

        return box;
    }

    /// <summary>El retrato, arriba del todo. Va como una fila más del cartel y
    /// no flotando a un costado: el cartel es una columna vertical, y meterle
    /// algo al margen obligaría a reacomodar todo lo demás.</summary>
    private void AddPortrait(Sprite portrait)
    {
        if (portrait == null) return;

        GameObject obj = new GameObject("Retrato", typeof(RectTransform));
        obj.transform.SetParent(parts.Root.transform, false);
        obj.transform.SetAsFirstSibling();

        LayoutElement layout = obj.AddComponent<LayoutElement>();
        layout.preferredHeight = 64f;
        layout.preferredWidth = 64f;

        Image image = obj.AddComponent<Image>();
        image.sprite = portrait;
        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    private void AddButton(string label, Color color, Action onClick)
    {
        GameObject obj = new GameObject("Opcion", typeof(RectTransform));
        obj.transform.SetParent(parts.Root.transform, false);

        Image background = obj.AddComponent<Image>();
        ScreenBannerFactory.StyleButton(background, color);
        ScreenBannerFactory.AddEmblem(obj.transform, PauseMenuGlyphs.Play, 20f);

        Button button = obj.AddComponent<Button>();


        // Asignado a mano: Unity solo autocompleta targetGraphic cuando el
        // Button se agrega desde el Inspector. Sin esto el botón responde al
        // clic pero no se aclara al pasarle el mouse, así que no se lee como
        // clickeable (mismo arreglo que en `DifficultyPrompt`).
        button.targetGraphic = background;

        // El cuadro se cierra SIEMPRE antes de correr lo que el botón haga:
        // casi todos abren el cuadro siguiente, y si el viejo siguiera en pie
        // se apilarían dos.
        button.onClick.AddListener(() => CloseThen(onClick));

        LayoutElement layout = obj.AddComponent<LayoutElement>();
        layout.minHeight = 38f;
        layout.preferredWidth = 560f;

        VerticalLayoutGroup group = obj.AddComponent<VerticalLayoutGroup>();
        group.padding = new RectOffset(40, 14, 8, 8);
        group.childControlWidth = true;
        group.childControlHeight = true;
        group.childForceExpandWidth = true;
        group.childForceExpandHeight = false;

        GameObject textObj = new GameObject("Texto", typeof(RectTransform));
        textObj.transform.SetParent(obj.transform, false);

        Text text = textObj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = 15;
        text.color = MedievalMenuArt.Text;
        text.alignment = TextAnchor.MiddleLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.text = label;
    }

    private void Open()
    {
        // `ScreenBannerFactory` deja el CanvasGroup sin interacción porque un
        // cartel común es un aviso pasivo. Este tiene botones, así que hay que
        // volver a prenderla o se ven pero no responden.
        if (parts.Group != null)
        {
            parts.Group.blocksRaycasts = true;
            parts.Group.interactable = true;
        }

        // Y EL FONDO DEL CUADRO SE COME LOS CLICS. `ScreenBannerFactory` lo deja
        // con `raycastTarget` apagado, que para un cartel pasivo esta bien: no
        // tiene por que robarle el clic a nadie.
        //
        // Este cuadro no es pasivo — pausa el juego — asi que todo lo que caiga
        // adentro de el tiene que quedarse adentro. Con el fondo transparente al
        // clic, solo los botones tapaban, y un clic sobre el texto de una
        // respuesta (que puede sobresalir del boton, son varias lineas) se
        // colaba al juego de atras.
        Image background = parts.Root.GetComponent<Image>();
        if (background != null) background.raycastTarget = true;

        parts.TopAccent.transform.SetAsFirstSibling();
        parts.BottomAccent.transform.SetAsLastSibling();

        parts.Root.SetActive(true);
        parts.Root.transform.SetAsLastSibling();
        ScreenBannerFactory.FitModal(parts);

        IsOpen = true;

        GameplayTimeScale.RequestPause(this);
    }

    /// <summary>Vuelve a poner la pausa cada cuadro mientras el diálogo está
    /// abierto.
    ///
    /// NO ES PARANOIA, ES UNA CARRERA PERDIDA. `Shop.CloseAll()` corre en su
    /// `Start()` y ahí pone `Time.timeScale = 1f`; el orden entre ese `Start()`
    /// y el del tutorial no está definido, y resultó que ganaba la Tienda. O
    /// sea que el tutorial se abría, pausaba, e inmediatamente lo despausaban:
    /// eso eran los goblins que llegaban a pegarte mientras leías el lore.
    ///
    /// Reafirmarla acá arregla ese caso y cualquier otro parecido, sin tener
    /// que ordenar a mano los Start de media escena.</summary>
    private GameObject menuPanel;
    private GameObject shopPanel;
    private bool panelsResolved;

    /// <summary>Mismo criterio que en `CatDialogue`: con el menu de pausa o la
    /// Tienda abiertos, este cuadro se esconde en vez de encimarseles.
    ///
    /// Aca hay un detalle de mas que alla no: este cuadro TIENE botones. Bajarle
    /// el alpha sin apagarle los raycasts dejaria botones invisibles robando
    /// clics por encima del menu — el jugador apretaria "Reanudar" y estaria
    /// eligiendo una respuesta del tutorial sin verla. Por eso se apagan las
    /// tres cosas: alpha, raycasts e interaccion.</summary>
    private void UpdatePauseVisibility()
    {
        if (parts == null || parts.Group == null) return;

        if (!panelsResolved)
        {
            // Una sola vez: `UiFind` recorre el Canvas entero y esto corre
            // todos los cuadros.
            menuPanel = UiFind.InCanvas("MenuPanel");
            shopPanel = UiFind.InCanvas("ShopPanel");
            panelsResolved = true;
        }

        bool paused = UiFind.AnyPanelOpen(menuPanel, shopPanel);

        parts.Group.alpha = paused ? 0f : 1f;
        parts.Group.blocksRaycasts = !paused;
        parts.Group.interactable = !paused;
    }

    private void LateUpdate()
    {
        if (IsOpen) GameplayTimeScale.RequestPause(this);

        UpdatePauseVisibility();
    }

    /// <summary>Cierra este cuadro y recién entonces corre lo que sigue.</summary>
    private void CloseThen(Action next)
    {
        GameplayTimeScale.Release(this);
        IsOpen = false;

        Destroy(parts.Root);

        next?.Invoke();
    }

    /// <summary>Cierra el cuadro sin correr nada. La usa quien corta la
    /// secuencia desde afuera.</summary>
    public void Close()
    {
        CloseThen(null);
    }

    /// <summary>Red de seguridad: si el cuadro muere por cualquier otro camino
    /// (recargar la escena en medio de un diálogo), el juego NO puede quedarse
    /// pausado para siempre.</summary>
    private void OnDestroy()
    {
        IsOpen = false;

        GameplayTimeScale.Release(this);
    }
}
