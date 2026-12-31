using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// La tira horizontal de botones de habilidades que se prenden y se apagan,
/// al lado del retrato del jugador.
///
/// POR QUE AL LADO DEL RETRATO Y NO EN LA LISTA DE HABILIDADES. En esa lista
/// todo significa lo mismo: "esto lo tengo". De estas dos lo que hay que leer es
/// otra cosa —"esto está encendido"— y dos significados distintos en el mismo
/// lugar se terminan leyendo como uno solo. Al lado del retrato pasan a ser lo
/// que de verdad son: parte de cómo está el jugador AHORA, igual que su vida o
/// sus flechas.
///
/// Y ahí es donde van a tener sentido cuando crezca: el retrato ya muestra el
/// aspecto actual, así que el día que haya más aspectos —el mago— y el retrato
/// refleje lo que lleva puesto, estos botones van a estar justo al lado de la
/// figura que están cambiando.
///
/// SE ARMA SOLO Y NO HACE FALTA TOCAR LA ESCENA. Encuentra el retrato por
/// nombre y crea a su derecha una tira horizontal con fondo oscuro. Su ancho
/// se ajusta al número de habilidades desbloqueadas, así se agrega espacio sin
/// apilar los botones en otra línea.
///
/// LO QUE DIBUJA ES EL ESTADO, NO EL ICONO. Encendida va a todo color; apagada
/// queda gris y a media luz. La diferencia tiene que notarse de reojo mientras
/// se pelea, porque es justo cuando importa.
/// </summary>
[DisallowMultipleComponent]
public class SwitchableAbilityButtons : MonoBehaviour
{
    /// <summary>De qué objeto se cuelgan los botones.
    ///
    /// ES `PortraitMask` Y NO `PortraitFrame`, y ésa era la razón por la que no
    /// aparecían en ningún lado: los dos existen en la escena, pero el que
    /// contiene el dibujo del jugador —el que se ve arriba a la izquierda— es
    /// la máscara. El "frame" está en otra posición y no se ve, así que los
    /// botones se estaban colgando correctamente... de algo invisible.
    ///
    /// Se deja el otro como respaldo por si la jerarquía cambia: mejor los
    /// botones en un lugar raro que ningún botón.</summary>
    private const string PortraitName = "PortraitMask";
    private const string PortraitFallbackName = "PortraitFrame";

    private const float ButtonSize = 30f;
    private const float Spacing = 4f;
    private const float ContainerPadding = 5f;

    /// <summary>Cuánto se separa la tira del borde del retrato.</summary>
    private const float MarginFromPortrait = 6f;

    // Los mismos tonos de siempre, ahora leidos de donde vive la placa que
    // tiñen (ver `AbilityHudArt`): el Timer y el boton de pantalla completa
    // se homologaron con estos, y dos copias del mismo tono es como se
    // desincronizan los estilos.
    private static readonly Color OnBackground = AbilityHudArt.PlateOn;
    private static readonly Color OffBackground = AbilityHudArt.PlateOff;
    private static readonly Color StripBackground = AbilityHudArt.StripBackground;
    private static readonly Color OnIcon = AbilityHudArt.PlateIcon;
    private static readonly Color OffIcon = new Color(0.72f, 0.75f, 0.82f, 0.8f);
    private static readonly Color DiceHighlightColor = new Color(1f, 0.75f, 0.22f, 1f);
    private static readonly Color StaticPullSparkColor = new Color(0.48f, 0.88f, 1f, 1f);

    private const float DiceHighlightPulsesPerSecond = 2f;
    private const float DiceHighlightScalePunch = 0.22f;
    private const float StaticPullSparkMinInterval = 0.08f;
    private const float StaticPullSparkMaxInterval = 0.17f;

    private static SwitchableAbilityButtons instance;

    private class Slot
    {
        public SwitchableAbilities.Entry entry;
        public GameObject root;
        public Image background;
        public Image icon;
        public Button button;
        public float electricSparkTimer;
        public readonly List<HudSparkParticle> electricSparks = new List<HudSparkParticle>();

        // ====================== EL ICONO BUGUEADO ======================
        //
        // Cuando el librero corrompe a la Sombra (ver `BookshelfJammer`), su
        // icono tiene que contar lo mismo que el cuerpo: estatica blanca,
        // cuadraditos, parpadeo y un baile descontrolado.
        //
        // `iconHome` ES LA CLAVE DE QUE VUELVA A SU SITIO. El baile se escribe
        // como un desplazamiento SOBRE esta posicion guardada, nunca sumando
        // sobre la anterior: asi, al dejar de temblar, basta con volver a
        // escribir `iconHome` y el icono queda exactamente donde estaba. Si se
        // acumulara, terminaria fuera de la tira y no habria forma de
        // devolverlo.
        public Vector2 iconHome;
        public bool iconHomeSaved;
        public float glitchPixelTimer;
        public readonly List<GameObject> glitchPixels = new List<GameObject>();
    }

    private readonly List<Slot> slots = new List<Slot>();

    /// <summary>El cartel del hover. Uno solo para toda la tira: dos carteles
    /// a la vez no pueden pasar —el mouse esta en un solo lugar— y crear uno
    /// por boton seria cuatro objetos de interfaz esperando sin hacer
    /// nada.</summary>
    private AbilityBookTestTooltip hoverTip;
    private GameObject hoveredSlot;
    private Button radioButton;

    /// <summary>Lo llama `SwitchHoverRelay` al entrar y salir de un botón.
    ///
    /// Con `over` en null esconde el cartel, que es lo que hace el relay al
    /// salir — y también lo que pasa solo si el botón desaparece mientras el
    /// mouse está encima, porque el objeto se destruye con él.</summary>
    public void ShowSwitchHint(GameObject over)
    {
        if (over == null)
        {
            hoveredSlot = null;
            if (hoverTip != null) hoverTip.Show(null);
            return;
        }

        Slot slot = null;
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null && slots[i].root == over) { slot = slots[i]; break; }
        }

        bool isRadio = radioButton != null && over == radioButton.gameObject;
        if (!isRadio && (slot == null || slot.entry == null)) return;

        if (hoverTip == null)
        {
            // El controlador de la tira vive fuera del Canvas. El cartel debe
            // colgar del Canvas que realmente dibuja los botones.
            Canvas canvas = over.GetComponentInParent<Canvas>();
            if (canvas == null) return;
            hoverTip = AbilityBookTestTooltip.Create(canvas.rootCanvas.transform, "",
                200f, 22f, "TooltipInterruptor");
        }

        hoveredSlot = over;
        hoverTip.SetMessage(isRadio ? "Walkie-talkie" : slot.entry.Hint);
        hoverTip.Show((RectTransform)over.transform);
    }

    public void HideSwitchHint(GameObject over)
    {
        if (hoveredSlot == over) ShowSwitchHint(null);
    }
    private RectTransform stripRect;
    private RectTransform diceButtonRect;
    private Button diceButton;
    private Image diceButtonBackground;
    private Image diceButtonIcon;
    private Outline diceButtonGlow;
    private GameObject rabbitCodexButtonRoot;
    private Button rabbitCodexButton;
    private Image rabbitCodexButtonBackground;
    private Image rabbitCodexButtonIcon;

    private float diceHighlightRemaining;
    private float pendingDiceHighlightSeconds;
    private Vector3 diceHighlightBaseScale = Vector3.one;
    private Slot highlightedSlot;
    private Outline abilityGlow;
    private float abilityHighlightRemaining;
    private Vector3 abilityHighlightBaseScale = Vector3.one;

    /// <summary>El retrato que fija la posición de la tira. Se guarda para
    /// recolocarla cuando cambia la resolución.</summary>
    private RectTransform portrait;

    private void Awake()
    {
        instance = this;
    }

    private void OnDestroy()
    {
        ClearDiceHighlight();
        ClearAbilityHighlight();
        if (hoverTip != null) Destroy(hoverTip.gameObject);
        if (instance == this) instance = null;
    }

    /// <summary>Hace latir y brillar el botón de dados durante una explicación
    /// del tutorial. Usa tiempo sin escalar porque el diálogo pausa el mundo.</summary>
    public static void HighlightDiceButton(float seconds)
    {
        if (instance == null) return;
        instance.RequestDiceHighlight(seconds);
    }

    public static void ClearDiceButtonHighlight()
    {
        if (instance != null) instance.ClearDiceHighlight();
    }

    /// <summary>Hace latir el botón de una habilidad conmutable cuando el
    /// tutorial confirma que se obtuvo. No modifica su estado encendido.</summary>
    public static void HighlightAbilityButton(SpecialAbilityType type, float seconds)
    {
        if (instance == null) return;
        instance.BeginAbilityHighlight(type, seconds);
    }

    public static void ClearAbilityButtonHighlight()
    {
        if (instance != null) instance.ClearAbilityHighlight();
    }

    private void RequestDiceHighlight(float seconds)
    {
        pendingDiceHighlightSeconds = Mathf.Max(pendingDiceHighlightSeconds, seconds);

        if (diceButtonRect == null || pendingDiceHighlightSeconds <= 0f) return;

        float requested = pendingDiceHighlightSeconds;
        pendingDiceHighlightSeconds = 0f;
        BeginDiceHighlight(requested);
    }

    /// <summary>Se instala al arrancar Y EN CADA CARGA DE ESCENA.
    ///
    /// LO SEGUNDO ES LO QUE FALTABA. `RuntimeInitializeOnLoadMethod` corre UNA
    /// SOLA VEZ en toda la sesión, no una por escena — y este juego tiene una
    /// sola escena que se recarga entera para cambiar de nivel, para morir y
    /// para reintentar. O sea que el objeto que se creaba al arrancar se
    /// destruía en la primera recarga y no lo volvía a crear nadie: los botones
    /// aparecían en el techo y nunca más.
    ///
    /// Es el mismo agujero que tenía `SpiderSpawner`, y por el mismo motivo —
    /// conviene recordarlo antes de escribir el próximo instalador.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        InstallNow();

        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene,
        UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        InstallNow();
    }

    private static void InstallNow()
    {
        if (FindObjectOfType<SwitchableAbilityButtons>() != null) return;

        GameObject obj = new GameObject("SwitchableAbilityButtons");
        obj.AddComponent<SwitchableAbilityButtons>();
    }

    private void Update()
    {
        // Inmovilizado por el fuego morado no se prenden ni se apagan
        // habilidades (ver `PurpleFreeze`).
        PurpleFreeze.Apply(stripRect != null ? stripRect.gameObject : null);

        if (slots.Count == 0)
        {
            if (!TryBuild())
            {
                ReportFailureOnce();
                return;
            }
        }

        Refresh();

        if (pendingDiceHighlightSeconds > 0f && diceButtonRect != null)
        {
            float requested = pendingDiceHighlightSeconds;
            pendingDiceHighlightSeconds = 0f;
            BeginDiceHighlight(requested);
        }

        UpdateDiceHighlight();
        UpdateAbilityHighlight();
    }

    private int failedFrames;

    /// <summary>Si los botones no se arman, LO DICE Y DICE POR QUE.
    ///
    /// Sin esto, "no aparecen" es una pantalla vacía sin ninguna pista: el
    /// jugador no puede distinguir entre un retrato que no se encontró, una
    /// habilidad que no está desbloqueada, o un bug. Un aviso que nombra la
    /// causa convierte eso en algo que se arregla.
    ///
    /// Una sola vez, pasado un segundo largo: esto corre todos los cuadros, y
    /// al arrancar es NORMAL que el HUD todavía no exista.</summary>
    private void ReportFailureOnce()
    {
        failedFrames++;
        if (failedFrames != 180) return;

        Debug.LogWarning("HABILIDADES CONMUTABLES: no se encontro el objeto \"" + PortraitName
            + "\" en la escena, asi que no hay donde colgar los botones.", this);
    }

    private bool TryBuild()
    {
        portrait = FindPortrait();
        if (portrait == null) return false;

        BuildStrip(portrait);

        List<SwitchableAbilities.Entry> all = SwitchableAbilities.All;

        for (int i = 0; i < all.Count; i++)
        {
            slots.Add(BuildSlot(stripRect, all[i]));
        }

        BuildDiceButton();
        BuildRabbitCodexButton();
        BuildRadioButton();

        return slots.Count > 0;
    }

    private void BuildStrip(RectTransform anchorPortrait)
    {
        GameObject obj = new GameObject("SwitchableAbilitiesHud", typeof(RectTransform));
        obj.transform.SetParent(anchorPortrait.parent, false);

        stripRect = obj.GetComponent<RectTransform>();
        stripRect.anchorMin = anchorPortrait.anchorMin;
        stripRect.anchorMax = anchorPortrait.anchorMax;
        stripRect.pivot = new Vector2(0f, 1f);

        Image background = obj.AddComponent<Image>();
        background.color = StripBackground;
        background.raycastTarget = false;

        HorizontalLayoutGroup layout = obj.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = Spacing;
        layout.padding = new RectOffset(
            Mathf.RoundToInt(ContainerPadding), Mathf.RoundToInt(ContainerPadding),
            Mathf.RoundToInt(ContainerPadding), Mathf.RoundToInt(ContainerPadding));
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = obj.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    /// <summary>Acceso directo a Dados de la Suerte, junto a los interruptores
    /// del HUD. La apuesta sigue entrando por `LuckyDiceAbility` y su panel.</summary>
    private void BuildDiceButton()
    {
        GameObject obj = new GameObject("DadosDeLaSuerteButton", typeof(RectTransform));
        obj.transform.SetParent(stripRect, false);

        diceButtonRect = obj.GetComponent<RectTransform>();
        LayoutElement layout = obj.AddComponent<LayoutElement>();
        layout.preferredWidth = ButtonSize;
        layout.preferredHeight = ButtonSize;

        Image background = obj.AddComponent<Image>();
        background.sprite = AbilityHudArt.Plate;
        background.color = OnBackground;

        Button button = obj.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(OpenDiceFromHud);

        diceButton = button;
        diceButtonBackground = background;

        diceButtonGlow = obj.AddComponent<Outline>();
        diceButtonGlow.effectColor = new Color(DiceHighlightColor.r, DiceHighlightColor.g,
            DiceHighlightColor.b, 0f);
        diceButtonGlow.effectDistance = new Vector2(2f, 2f);
        diceButtonGlow.enabled = false;

        GameObject iconObj = new GameObject("Icon", typeof(RectTransform));
        iconObj.transform.SetParent(obj.transform, false);

        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(ButtonSize * 0.66f, ButtonSize * 0.66f);

        Image icon = iconObj.AddComponent<Image>();
        icon.sprite = AbilityHudArt.Get(SpecialAbilityType.DadosDeLaSuerte, 24);
        icon.preserveAspect = true;
        icon.color = OnIcon;
        icon.raycastTarget = false;
        diceButtonIcon = icon;
    }

    private static void OpenDiceFromHud()
    {
        LuckyDiceAbility diceAbility = FindObjectOfType<LuckyDiceAbility>();
        if (diceAbility != null) diceAbility.OpenFromHud();
    }

    /// <summary>Abre la entrada ya existente de la coneja desde el HUD, junto
    /// al dado. El contenido y el progreso siguen perteneciendo a CatCodex.</summary>
    private void BuildRabbitCodexButton()
    {
        GameObject obj = new GameObject("RabbitCodexHudButton", typeof(RectTransform));
        obj.transform.SetParent(stripRect, false);
        rabbitCodexButtonRoot = obj;

        LayoutElement layout = obj.AddComponent<LayoutElement>();
        layout.preferredWidth = ButtonSize;
        layout.preferredHeight = ButtonSize;

        rabbitCodexButtonBackground = obj.AddComponent<Image>();
        rabbitCodexButtonBackground.sprite = AbilityHudArt.Plate;
        rabbitCodexButtonBackground.color = OnBackground;

        rabbitCodexButton = obj.AddComponent<Button>();
        rabbitCodexButton.targetGraphic = rabbitCodexButtonBackground;
        rabbitCodexButton.onClick.AddListener(OpenRabbitCodexFromHud);

        GameObject iconObj = new GameObject("Icon", typeof(RectTransform));
        iconObj.transform.SetParent(obj.transform, false);

        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(ButtonSize * 0.72f, ButtonSize * 0.72f);

        rabbitCodexButtonIcon = iconObj.AddComponent<Image>();
        rabbitCodexButtonIcon.sprite = RabbitSpriteFactory.Idle;
        rabbitCodexButtonIcon.preserveAspect = true;
        rabbitCodexButtonIcon.color = OnIcon;
        rabbitCodexButtonIcon.raycastTarget = false;
        obj.SetActive(PlayerProgress.RabbitGuideUnlocked);
    }

    private void BuildRadioButton()
    {
        // La miniatura del reproductor vive arriba al centro, y se arma aca
        // para que aparezca y desaparezca con el resto del HUD de la radio:
        // un solo dueño en vez de dos (ver `WalkieTalkieMini`).
        WalkieTalkieMini.Ensure();

        // Y el pulso de la Tierra, que se cuelga a su derecha. Se arma desde
        // el mismo sitio por el mismo motivo: un solo dueño que recordar.
        EarthPulseMini.Ensure();

        GameObject obj = new GameObject("WalkieTalkieHudButton", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rect = (RectTransform)obj.transform;
        rect.SetParent(stripRect, false);
        LayoutElement layout = obj.AddComponent<LayoutElement>();
        layout.preferredWidth = layout.preferredHeight = ButtonSize;

        Image frame = obj.GetComponent<Image>();
        frame.sprite = AbilityHudArt.Plate;
        frame.color = new Color32(224, 210, 254, 255);
        radioButton = obj.GetComponent<Button>();
        radioButton.targetGraphic = frame;
        radioButton.onClick.AddListener(() =>
        {
            HideSwitchHint(obj);
            WalkieTalkiePanel.Toggle(rect);
        });

        GameObject icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        RectTransform iconRect = (RectTransform)icon.transform;
        iconRect.SetParent(rect, false);
        iconRect.sizeDelta = Vector2.one * (ButtonSize * 0.8f);
        Image art = icon.GetComponent<Image>();
        art.sprite = WalkieRadioArt.Icon(WalkieRadioArt.Glyph.Receiver);
        art.preserveAspect = true;
        art.raycastTarget = false;

        SwitchHoverRelay relay = obj.AddComponent<SwitchHoverRelay>();
        relay.panel = this;
        relay.slotRoot = obj;
        obj.SetActive(TutorialProgress.WalkieTalkieAvailable);
    }

    private static void OpenRabbitCodexFromHud()
    {
        if (!PlayerProgress.RabbitGuideUnlocked
            || !ScreenBannerFactory.IsLivePlay
            || !PlayerInputLock.Allows
            || FullScreenPanels.AnyOpen
            || FullScreenPanels.ContentWindowOpen
            || CatCodexWindow.IsOpen)
            return;

        CatCodexWindow.OpenAt(RabbitCodexEntry.Id);
    }

    /// <summary>Encuentra el retrato recorriendo la escena entera.
    ///
    /// NO SE USA `GameObject.Find`, y el motivo importa: esa función SOLO
    /// encuentra objetos activos, y buena parte del HUD arranca apagado y se
    /// prende cuando corresponde. Buscar así dependía de llegar en el momento
    /// justo — y si se llegaba antes, no se encontraba nada y los botones no se
    /// armaban nunca.
    ///
    /// Recorriendo las raíces de la escena y bajando por los hijos (incluidos
    /// los apagados) no hay momento malo para preguntar.</summary>
    private static RectTransform FindPortrait()
    {
        GameObject[] roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();

        RectTransform found = FindByName(roots, PortraitName);
        return found != null ? found : FindByName(roots, PortraitFallbackName);
    }

    private static RectTransform FindByName(GameObject[] roots, string name)
    {
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i] == null) continue;

            Transform found = FindDeep(roots[i].transform, name);
            if (found != null) return found as RectTransform;
        }

        return null;
    }

    /// <summary>Busca por nombre en todo el árbol y no solo entre los hijos
    /// directos: el retrato cuelga de donde cuelgue, y este archivo no tiene
    /// por qué saber la forma exacta de ese pedazo de jerarquía.</summary>
    private static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindDeep(root.GetChild(i), name);
            if (found != null) return found;
        }

        return null;
    }

    private Slot BuildSlot(RectTransform parent, SwitchableAbilities.Entry entry)
    {
        GameObject obj = new GameObject("Switch_" + entry.type, typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        LayoutElement layout = obj.AddComponent<LayoutElement>();
        layout.preferredWidth = ButtonSize;
        layout.preferredHeight = ButtonSize;

        Image background = obj.AddComponent<Image>();
        background.sprite = AbilityHudArt.Plate;
        background.color = OffBackground;

        Button button = obj.AddComponent<Button>();
        button.targetGraphic = background;
        ColorBlock colors = button.colors;
        // El modo bloqueado debe impedir nuevos clics sin pintar como apagada
        // una habilidad que ya estaba encendida.
        colors.disabledColor = Color.white;
        button.colors = colors;
        button.onClick.AddListener(() =>
        {
            RectTransform rect = (RectTransform)obj.transform;
            Canvas canvas = obj.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera : null;
            Vector2 point = RectTransformUtility.WorldToScreenPoint(cam, rect.TransformPoint(rect.rect.center));
            if (MirrorShardBlockers.IsUnrepairedAt(point)) return;
            if (entry.toggle != null) entry.toggle();
            if (hoveredSlot == obj) ShowSwitchHint(obj);
        });

        GameObject iconObj = new GameObject("Icon", typeof(RectTransform));
        iconObj.transform.SetParent(obj.transform, false);

        RectTransform iconRect = (RectTransform)iconObj.transform;
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(ButtonSize * 0.66f, ButtonSize * 0.66f);

        Image icon = iconObj.AddComponent<Image>();
        icon.sprite = AbilityHudArt.Get(entry.type, 24);
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        Slot slot = new Slot
        {
            entry = entry,
            root = obj,
            background = background,
            icon = icon,
            button = button,
        };

        // ====================== EL CARTEL AL PASAR EL MOUSE ======================
        //
        // El icono dice COMO ESTA la habilidad (el tilde), pero no que va a
        // pasar si lo aprietas. Con cuatro interruptores iguales en una tira
        // de treinta pixeles, el jugador tenia que acordarse de cual era
        // cual y adivinar si el clic iba a prender o a apagar.
        //
        // El texto lo arma la propia habilidad (`Entry.Hint`), no este panel:
        // asi un interruptor nuevo trae su cartel puesto en vez de depender
        // de que alguien se acuerde de agregarlo aca.
        SwitchHoverRelay relay = obj.AddComponent<SwitchHoverRelay>();
        relay.panel = this;
        relay.slotRoot = obj;
        if (entry.type == SpecialAbilityType.EnergiaEstatica)
        {
            slot.electricSparkTimer = Random.Range(StaticPullSparkMinInterval, StaticPullSparkMaxInterval);
        }

        return slot;
    }


    /// <summary>Ubica el borde superior izquierdo de la tira junto al borde
    /// derecho visible del retrato. Se usan las esquinas reales porque el
    /// retrato está espejado y su pivote vive en una esquina.</summary>
    private void PlaceStrip()
    {
        RectTransform parent = portrait != null ? portrait.parent as RectTransform : null;
        if (parent == null) return;

        Vector3[] corners = new Vector3[4];
        portrait.GetWorldCorners(corners);

        float right = float.MinValue;
        float top = float.MinValue;

        for (int i = 0; i < 4; i++)
        {
            Vector2 local = parent.InverseTransformPoint(corners[i]);

            if (local.x > right) right = local.x;
            if (local.y > top) top = local.y;
        }

        // El anclaje, en coordenadas locales del padre: `anchoredPosition` se
        // mide desde ahí, no desde el origen del padre.
        Rect parentRect = parent.rect;

        Vector2 anchor = new Vector2(
            parentRect.xMin + parentRect.width * stripRect.anchorMin.x,
            parentRect.yMin + parentRect.height * stripRect.anchorMin.y);

        stripRect.anchoredPosition = new Vector2(
            right + MarginFromPortrait - anchor.x,
            top - anchor.y);
    }

    private void Refresh()
    {
        // La tira se recoloca sola si cambia la resolución y su ancho crece
        // con los botones desbloqueados gracias al HorizontalLayoutGroup.
        PlaceStrip();

        if (radioButton != null)
        {
            bool available = TutorialProgress.WalkieTalkieAvailable;
            if (radioButton.gameObject.activeSelf != available)
                radioButton.gameObject.SetActive(available);
            radioButton.interactable = WalkieTalkiePanel.CanOpen
                && !MirrorShardBlockers.IsUnrepairedUnder(radioButton.transform as RectTransform);
        }

        if (diceButton != null)
        {
            bool canOpen = LuckyDiceAbility.CanOpenTable
                && !MirrorShardBlockers.IsUnrepairedUnder(diceButtonRect);
            diceButton.interactable = canOpen;
            if (diceButtonBackground != null)
                diceButtonBackground.color = canOpen ? OnBackground : OffBackground;
            if (diceButtonIcon != null)
                diceButtonIcon.color = canOpen ? OnIcon : OffIcon;
        }

        if (rabbitCodexButtonRoot != null)
        {
            bool available = PlayerProgress.RabbitGuideUnlocked;
            if (rabbitCodexButtonRoot.activeSelf != available)
            {
                rabbitCodexButtonRoot.SetActive(available);
                if (stripRect != null)
                    LayoutRebuilder.MarkLayoutForRebuild(stripRect);
            }

            bool canOpen = available
                && ScreenBannerFactory.IsLivePlay
                && PlayerInputLock.Allows
                && !FullScreenPanels.AnyOpen
                && !FullScreenPanels.ContentWindowOpen
                && !CatCodexWindow.IsOpen
                && !MirrorShardBlockers.IsUnrepairedUnder(rabbitCodexButtonRoot.transform as RectTransform);

            if (rabbitCodexButton != null) rabbitCodexButton.interactable = canOpen;
            if (rabbitCodexButtonBackground != null)
                rabbitCodexButtonBackground.color = canOpen ? OnBackground : OffBackground;
            if (rabbitCodexButtonIcon != null)
                rabbitCodexButtonIcon.color = canOpen ? OnIcon : OffIcon;
        }

        bool layoutChanged = false;
        for (int i = 0; i < slots.Count; i++)
        {
            Slot slot = slots[i];
            if (slot.root == null) continue;

            if (slot.button != null)
            {
                RectTransform rect = slot.root.transform as RectTransform;
                slot.button.interactable = !MirrorShardBlockers.IsUnrepairedUnder(rect);
            }

            // Sin desbloquear no se muestra: un botón apagado que NUNCA se
            // puede prender no informa, estorba.
            bool unlocked = slot.entry.unlocked != null && slot.entry.unlocked();

            if (slot.root.activeSelf != unlocked)
            {
                slot.root.SetActive(unlocked);
                layoutChanged = true;
            }
            if (!unlocked)
            {
                UpdateElectricSparks(slot, false);
                UpdateIconGlitch(slot, false);
                continue;
            }

            bool on = slot.entry.isOn != null && slot.entry.isOn();

            slot.background.color = on ? OnBackground : OffBackground;
            slot.icon.color = on ? OnIcon : OffIcon;

            // ====================== Y LA PALOMITA VERDE ======================
            //
            // El color ya decia prendida o apagada, y no alcanzaba: "a todo
            // color" contra "apagado" es una diferencia que solo se lee
            // teniendo los dos botones al lado para comparar. Con uno solo
            // desbloqueado no hay con que comparar, y el jugador no sabe en
            // cual de los dos estados esta.
            //
            // El tilde no se compara con nada: esta o no esta. Es el MISMO
            // del boton de la tele y del Iman (ver `AbilityToggleCheck`), asi
            // que el jugador ya sabe leerlo antes de ver el primero.
            // Se le PASA el lado del boton. Antes lo media solo, leyendo el
            // `sizeDelta` de la fila — que todavia no habia pasado por el
            // `HorizontalLayoutGroup` y por lo tanto no era el ancho de nada.
            AbilityToggleCheck.Attach(slot.root, slot.entry.isOn, ButtonSize);

            // ---- la corrupcion del librero sobre el icono de la Sombra ----
            //
            // Solo cuando la interferencia es TOTAL (las 3 casillas en las que
            // la Sombra desaparece): entre 5 y 3 la habilidad ya no pega, pero
            // sigue estando, y un icono roto ahi mentiria sobre lo que pasa.
            float jam = slot.entry.type == SpecialAbilityType.Sombra && on
                ? ShadowClone.JamAmount
                : 0f;

            bool glitching = jam >= 1f;
            UpdateIconGlitch(slot, glitching);

            UpdateElectricSparks(slot,
                (slot.entry.type == SpecialAbilityType.EnergiaEstatica && on) || glitching,
                glitching ? BookshelfJammer.Static : StaticPullSparkColor);
        }

        if (layoutChanged && stripRect != null)
            LayoutRebuilder.MarkLayoutForRebuild(stripRect);
    }

    private void UpdateElectricSparks(Slot slot, bool active)
    {
        UpdateElectricSparks(slot, active, StaticPullSparkColor);
    }

    /// <summary>Igual, pero eligiendo el color. El azul es el de la Energia
    /// Estatica; el BLANCO es el de la corrupcion del librero, y esa
    /// diferencia es a proposito: el blanco sin color es lo que se lee como
    /// "el juego se rompio" en vez de "esto esta encendido".</summary>
    private void UpdateElectricSparks(Slot slot, bool active, Color color)
    {
        for (int i = slot.electricSparks.Count - 1; i >= 0; i--)
        {
            if (slot.electricSparks[i] == null)
            {
                slot.electricSparks.RemoveAt(i);
            }
        }

        if (!active)
        {
            for (int i = 0; i < slot.electricSparks.Count; i++)
            {
                HudSparkParticle spark = slot.electricSparks[i];
                if (spark == null) continue;

                spark.gameObject.SetActive(false);
                Destroy(spark.gameObject);
            }

            slot.electricSparks.Clear();
            return;
        }

        slot.electricSparkTimer -= Time.unscaledDeltaTime;
        if (slot.electricSparkTimer > 0f) return;

        slot.electricSparkTimer = Random.Range(StaticPullSparkMinInterval, StaticPullSparkMaxInterval);
        SpawnElectricSpark(slot, color);
    }

    // ====================== EL BAILE DEL ICONO ======================

    /// <summary>Cuanto se corre el icono de su sitio, en pixeles de UI.
    ///
    /// MEDIDO, no elegido: el boton mide 30 y el icono 19.8, asi que de cada
    /// lado sobran 5.1 pixeles dentro del propio boton. Con 5 el baile ocupa
    /// todo ese hueco (un cuarto del ancho del icono, bien visible) y NUNCA
    /// llega a pisar el icono de al lado, que esta quieto a 14.2 pixeles. Un
    /// valor mas grande se veria mas roto pero empezaria a confundir cual de
    /// las habilidades es la que falla.</summary>
    private const float GlitchJitter = 5f;

    private void UpdateIconGlitch(Slot slot, bool glitching)
    {
        if (slot == null || slot.icon == null) return;

        RectTransform rect = slot.icon.rectTransform;

        if (!slot.iconHomeSaved)
        {
            slot.iconHome = rect.anchoredPosition;
            slot.iconHomeSaved = true;
        }

        if (!glitching)
        {
            // VUELVE A SU SITIO EXACTO, no "cerca": se reescribe la posicion
            // guardada, asi que por mucho que haya bailado queda donde estaba.
            rect.anchoredPosition = slot.iconHome;
            rect.localRotation = Quaternion.identity;

            ClearGlitchPixels(slot);
            return;
        }

        // Baile caotico: sorteado por cuadro y SIEMPRE medido desde `iconHome`.
        rect.anchoredPosition = slot.iconHome + new Vector2(
            Random.Range(-1f, 1f) * GlitchJitter,
            Random.Range(-1f, 1f) * GlitchJitter);

        // Un ladeo ocasional: un icono torcido se lee como un sprite mal
        // dibujado, que es justo la sensacion que se busca.
        rect.localRotation = Random.value < 0.3f
            ? Quaternion.Euler(0f, 0f, Random.Range(-18f, 18f))
            : Quaternion.identity;

        // Parpadeo irregular (ver el comentario del mismo efecto en
        // `ShadowCloneAbility`: sorteado y no senoidal, porque lo prolijo no
        // se lee como roto).
        Color tint = BookshelfJammer.Static;
        tint.a = Random.value < 0.3f ? 0.15f : 1f;
        slot.icon.color = tint;

        slot.glitchPixelTimer -= Time.unscaledDeltaTime;
        if (slot.glitchPixelTimer > 0f) return;

        slot.glitchPixelTimer = Random.Range(0.03f, 0.1f);
        SpawnGlitchPixel(slot);
    }

    /// <summary>Un cuadradito blanco encima del boton: la misma senial de
    /// "dibujo corrupto" que suelta el cuerpo de la Sombra, para que el icono
    /// y ella se lean como la misma falla.</summary>
    private void SpawnGlitchPixel(Slot slot)
    {
        if (slot.root == null) return;

        GameObject obj = new GameObject("IconGlitchPixel", typeof(RectTransform));
        obj.transform.SetParent(slot.root.transform, false);
        obj.transform.SetAsLastSibling();

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = Vector2.one * Random.Range(3f, 7f);
        rect.anchoredPosition = new Vector2(
            Random.Range(-1f, 1f) * ButtonSize * 0.5f,
            Random.Range(-1f, 1f) * ButtonSize * 0.5f);

        Image image = obj.AddComponent<Image>();
        image.sprite = BookshelfJammer.GlitchPixel();
        image.color = BookshelfJammer.Static;
        image.raycastTarget = false;

        slot.glitchPixels.Add(obj);
        Destroy(obj, Random.Range(0.04f, 0.14f));

        // La lista se poda sola: los destruidos dejan huecos nulos y sin esto
        // creceria para siempre mientras el jugador se quede cerca del mueble.
        for (int i = slot.glitchPixels.Count - 1; i >= 0; i--)
        {
            if (slot.glitchPixels[i] == null) slot.glitchPixels.RemoveAt(i);
        }
    }

    private void ClearGlitchPixels(Slot slot)
    {
        for (int i = 0; i < slot.glitchPixels.Count; i++)
        {
            if (slot.glitchPixels[i] != null) Destroy(slot.glitchPixels[i]);
        }

        slot.glitchPixels.Clear();
    }

    private static Sprite electricSparkSprite;

    private static void SpawnElectricSpark(Slot slot, Color sparkColor)
    {
        if (slot == null || slot.root == null) return;

        const float iconSize = ButtonSize * 0.66f;
        float angle = Random.Range(0f, Mathf.PI * 2f);
        Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        float edgeRadius = iconSize * 0.5f;
        Vector2 from = direction * edgeRadius;
        Vector2 to = direction * (edgeRadius + Random.Range(7f, 13f));
        Color color = sparkColor;

        GameObject sparkObject = new GameObject("StaticPullElectricSpark", typeof(RectTransform));
        sparkObject.transform.SetParent(slot.root.transform, false);
        sparkObject.transform.SetAsLastSibling();

        RectTransform rect = sparkObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = Vector2.one * Random.Range(7f, 10f);
        rect.anchoredPosition = from;

        Image image = sparkObject.AddComponent<Image>();
        if (electricSparkSprite == null)
        {
            electricSparkSprite = QuickShopIconFactory.Bolt(16, Color.white);
        }
        image.sprite = electricSparkSprite;
        image.color = color;
        image.raycastTarget = false;

        HudSparkParticle spark = sparkObject.AddComponent<HudSparkParticle>();
        spark.Setup(from, to, Random.Range(0.24f, 0.4f), color, Random.Range(-220f, 220f));
        slot.electricSparks.Add(spark);
    }

    private void BeginDiceHighlight(float seconds)
    {
        ClearDiceHighlight();

        if (diceButtonRect == null || diceButton == null || !LuckyDiceAbility.CanOpenTable) return;

        diceHighlightBaseScale = diceButtonRect.localScale;
        diceHighlightRemaining = Mathf.Max(0f, seconds);
        if (diceHighlightRemaining > 0f && diceButtonGlow != null)
            diceButtonGlow.enabled = true;
    }

    private void BeginAbilityHighlight(SpecialAbilityType type, float seconds)
    {
        ClearAbilityHighlight();
        for (int i = 0; i < slots.Count; i++)
        {
            Slot slot = slots[i];
            if (slot == null || slot.entry.type != type || slot.root == null) continue;
            if (!slot.root.activeInHierarchy) return;

            highlightedSlot = slot;
            RectTransform rect = slot.root.GetComponent<RectTransform>();
            if (rect == null) return;
            abilityHighlightBaseScale = rect.localScale;
            abilityGlow = slot.root.GetComponent<Outline>();
            if (abilityGlow == null) abilityGlow = slot.root.AddComponent<Outline>();
            abilityGlow.effectColor = DiceHighlightColor;
            abilityGlow.effectDistance = new Vector2(2f, 2f);
            abilityGlow.enabled = true;
            abilityHighlightRemaining = Mathf.Max(0f, seconds);
            return;
        }
    }

    private void UpdateAbilityHighlight()
    {
        if (abilityHighlightRemaining <= 0f || highlightedSlot == null
            || highlightedSlot.root == null) return;

        abilityHighlightRemaining -= Time.unscaledDeltaTime;
        if (abilityHighlightRemaining <= 0f)
        {
            ClearAbilityHighlight();
            return;
        }

        float wave = Mathf.Sin(Time.unscaledTime * DiceHighlightPulsesPerSecond
            * Mathf.PI * 2f) * 0.5f + 0.5f;
        RectTransform rect = highlightedSlot.root.GetComponent<RectTransform>();
        if (rect != null) rect.localScale = abilityHighlightBaseScale
            * (1f + DiceHighlightScalePunch * wave);
        highlightedSlot.background.color = Color.Lerp(OnBackground, DiceHighlightColor, wave);
        highlightedSlot.icon.color = Color.Lerp(OnIcon, DiceHighlightColor, wave);
        if (abilityGlow != null)
        {
            Color glow = DiceHighlightColor;
            glow.a = 0.25f + 0.65f * wave;
            abilityGlow.effectColor = glow;
        }
    }

    private void ClearAbilityHighlight()
    {
        if (highlightedSlot != null && highlightedSlot.root != null)
        {
            RectTransform rect = highlightedSlot.root.GetComponent<RectTransform>();
            if (rect != null) rect.localScale = abilityHighlightBaseScale;
            if (abilityGlow != null) abilityGlow.enabled = false;
        }

        highlightedSlot = null;
        abilityGlow = null;
        abilityHighlightRemaining = 0f;
    }

    private void UpdateDiceHighlight()
    {
        if (diceHighlightRemaining <= 0f || diceButtonRect == null) return;

        if (!LuckyDiceAbility.CanOpenTable || diceButton == null || !diceButton.interactable)
        {
            ClearDiceHighlight();
            return;
        }

        diceHighlightRemaining -= Time.unscaledDeltaTime;
        if (diceHighlightRemaining <= 0f)
        {
            ClearDiceHighlight();
            return;
        }

        float wave = Mathf.Sin(Time.unscaledTime * DiceHighlightPulsesPerSecond * Mathf.PI * 2f) * 0.5f + 0.5f;
        diceButtonRect.localScale = diceHighlightBaseScale * (1f + DiceHighlightScalePunch * wave);

        if (diceButtonBackground != null)
            diceButtonBackground.color = Color.Lerp(OnBackground, DiceHighlightColor, wave);
        if (diceButtonIcon != null)
            diceButtonIcon.color = Color.Lerp(OnIcon, DiceHighlightColor, wave);
        if (diceButtonGlow != null)
        {
            Color glow = DiceHighlightColor;
            glow.a = 0.25f + 0.65f * wave;
            diceButtonGlow.effectColor = glow;
        }
    }

    private void ClearDiceHighlight()
    {
        if (diceButtonRect != null) diceButtonRect.localScale = diceHighlightBaseScale;
        if (diceButtonGlow != null) diceButtonGlow.enabled = false;
        diceHighlightRemaining = 0f;
    }
}
