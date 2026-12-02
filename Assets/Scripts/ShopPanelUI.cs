using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Reemplazo visual del panel grande de la Tienda — a pedido del usuario:
/// "pulir visualmente los botones del panel grande... hay que buscar un
/// mejor acomodo porque después meteremos más centros/habilidades y ya
/// queda bien poquito espacio". La grilla vieja (3 columnas apretadas, sin
/// lugar para crecer) se reemplaza por una lista con scroll
/// (`ShopRowListBuilder`), separada en tres secciones: Mejoras Generales
/// (`Shop.GetGeneralShopRows`), Habilidades Especiales
/// (`Shop.GetAbilityShopRows`) y Centro de Energía
/// (`EnergyCenterShop.GetRows`, integrada acá también a pedido del usuario,
/// además del popup propio que ya tiene `EnergyCenterShopUI`) — entra
/// cualquier cantidad nueva sin quedarse sin espacio nunca más.
///
/// Se arma 100% por código en `Awake()`, colgado del "ShopPanel" que ya
/// existe en la escena (mismo panel que `Shop.OpenShop()` ya
/// activa/desactiva, así que no hace falta tocar esa lógica). Para
/// esconder lo viejo NO se apunta a una lista de nombres puntuales (eso
/// dejaba cosas sueltas sin tapar si algún nombre no coincidía exacto) —
/// se apaga CUALQUIER hijo directo de "ShopPanel" salvo los 2 que hay que
/// conservar (`keepNames`: el título y el texto de feedback).
///
/// "Abilities Hud" (las filas con pips viejas de cada habilidad) NO entra
/// en `keepNames` — se pensó que `Shop.abilitiesHud` ya la apagaba sola al
/// abrir la tienda, pero ese campo quedó sin asignar en la escena (mismo
/// problema que `EnergyCenterShop.panel`), así que seguía viéndose detrás
/// del panel nuevo. Este componente la apaga/prende él mismo cada frame,
/// en sync con si ShopPanel está abierto — sigue viéndose normal durante
/// el juego (es el HUD de habilidades desbloqueadas), solo se esconde
/// mientras este panel está encima.</summary>
public class ShopPanelUI : MonoBehaviour
{
    [SerializeField] private Shop shop;
    [SerializeField] private EnergyCenterShop energyCenterShop;
    [SerializeField] private string shopPanelName = "ShopPanel";
    [SerializeField] private string abilitiesHudName = "Abilities Hud";

    [Header("Posición/tamaño — anclado arriba, debajo del título viejo (TiendaText), no centrado a ciegas en todo el panel")]
    [SerializeField] private Vector2 anchoredPosition = new Vector2(0f, -78f);
    [SerializeField] private float viewHeight = 460f;

    [Header("Todo lo que sea hijo DIRECTO de ShopPanel y NO esté en esta lista se apaga — así se quita el menú viejo entero sin depender de nombres puntuales de filas")]
    [SerializeField]
    private string[] keepNames =
    {
        "TiendaText", "ShopStatusText",
    };

    private readonly ShopRowListBuilder.Style style = new ShopRowListBuilder.Style();

    private GameObject shopPanelObj;
    private GameObject uiRoot;
    private GameObject abilitiesHudObj;
    private Transform contentTransform;
    private bool wasOpenLastFrame;
    private List<ShopRowListBuilder.RowRefs> rowRefs = new List<ShopRowListBuilder.RowRefs>();

    private readonly List<GameObject> generalSection = new List<GameObject>();
    private readonly List<GameObject> energySection = new List<GameObject>();
    private bool pendingEnergyOnly;
    private bool energySectionHiddenForAbsorbedCenter;

    /// <summary>Pedido para que la PRÓXIMA apertura muestre únicamente la
    /// sección del Centro de Energía — lo llama el botón que aparece al
    /// lado del centro, justo antes de abrir la tienda, para dejar claro
    /// que lo que se abrió es la tienda de ESE centro.
    ///
    /// Es de un solo uso: se consume al abrirse. Así, abrir la tienda por
    /// cualquier otro lado (el menú, la tecla) muestra todo como siempre,
    /// sin tener que acordarse de limpiar nada.</summary>
    public void RequestEnergyCenterOnly()
    {
        pendingEnergyOnly = true;
    }

    private void ApplySectionFilter(bool energyOnly)
    {
        // Si quedó una solicitud del botón de tienda en el mismo frame en
        // que el Centro fue absorbido, no conviertas la tienda del jugador
        // en un panel vacío: muestra sus secciones normales y oculta solo la
        // parte específica del Centro.
        if (energyOnly && IsEnergyCenterAbsorbed()) energyOnly = false;

        // Si no hay sección de Centro de Energía (no se encontró el
        // componente), filtrar dejaría la tienda vacía — mejor mostrar todo.
        if (energyOnly && energySection.Count == 0) energyOnly = false;

        foreach (GameObject obj in generalSection)
        {
            if (obj != null && obj.activeSelf == energyOnly) obj.SetActive(!energyOnly);
        }

        foreach (GameObject obj in energySection)
        {
            if (obj != null && !obj.activeSelf) obj.SetActive(true);
        }
    }

    private void Awake()
    {
        if (shop == null) shop = GetComponent<Shop>();
        if (shop == null) shop = FindObjectOfType<Shop>();
        if (shop == null) return;

        if (energyCenterShop == null) energyCenterShop = FindObjectOfType<EnergyCenterShop>();

        // GameObject.Find NO encuentra objetos inactivos — y "ShopPanel"
        // arranca apagado (recién se activa al abrir la tienda), así que
        // esa búsqueda siempre devolvía null acá y todo este componente se
        // quedaba sin hacer nada, en silencio. Por eso se busca a mano,
        // recorriendo el Canvas entero (activo siempre) sin importar el
        // estado de cada hijo.
        GameObject canvasObj = GameObject.Find("Canvas");
        shopPanelObj = canvasObj != null ? FindInactive(canvasObj.transform, shopPanelName) : null;
        if (shopPanelObj == null) return;

        HideOldContent();
        DimOldPanelBackground();
        BuildUI();
        RefreshAll();
    }

    private static GameObject FindInactive(Transform root, string name)
    {
        if (root.name == name) return root.gameObject;

        foreach (Transform child in root)
        {
            GameObject found = FindInactive(child, name);
            if (found != null) return found;
        }

        return null;
    }

    /// <summary>EL TITULO NO SE DIBUJA ACA. Lo trae la escena ("TiendaText"), y
    /// `keepNames` lo conserva vivo a proposito cuando este panel apaga todo lo
    /// demas del panel viejo (ver `HideOldContent`).
    ///
    /// Hubo un momento en que este archivo dibujaba ADEMAS uno propio, y el
    /// resultado era el titulo dos veces, uno dorado encima del blanco de la
    /// escena. El error de fondo fue arreglar dos veces el mismo problema: el
    /// problema original era que la lista de items arrancaba pegada al borde de
    /// arriba y le pasaba por encima al titulo de la escena, y para eso alcanza
    /// y sobra con dejarle el hueco de `TitleHeight` — que es justo lo que hace
    /// `BuildUI`. Dibujar otro titulo encima no arreglaba nada que el hueco no
    /// arreglara ya.
    ///
    /// O sea que `TitleHeight` no es el alto de un titulo que este archivo
    /// dibuja: es el hueco que le deja al de la escena.</summary>
    private const float TitleHeight = 34f;

    // ===================================================== la nota lateral

    private static Text sideNoteText;
    private static GameObject sideNoteObj;

    /// <summary>Un recuadro de texto a la DERECHA de la tienda.
    ///
    /// Existe por el tutorial: el gato abria la tienda "para mostrar todo lo que
    /// se puede aprender" y despues hablaba con la tienda ya cerrada, asi que el
    /// jugador veia una lista de items sin ningun contexto y despues leia una
    /// explicacion sobre algo que ya no tenia delante.
    ///
    /// Va al costado y no encima: la tienda es angosta y a los lados sobra
    /// pantalla, asi que la explicacion cabe sin tapar un solo item. Eso es lo
    /// que permite mirar las dos cosas a la vez, que es todo el punto.</summary>
    public static void ShowSideNote(string body)
    {
        if (sideNoteObj == null) BuildSideNote();
        if (sideNoteText == null) return;

        sideNoteText.text = body;
        sideNoteObj.SetActive(true);
    }

    public static void HideSideNote()
    {
        if (sideNoteObj != null) sideNoteObj.SetActive(false);
    }

    private static void BuildSideNote()
    {
        ShopPanelUI instance = FindObjectOfType<ShopPanelUI>();
        if (instance == null || instance.uiRoot == null) return;

        GameObject obj = instance.CreateUIObject("NotaDeLaTienda", instance.uiRoot.transform);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(24f, -TitleHeight);
        rect.sizeDelta = new Vector2(300f, 260f);

        Image background = obj.AddComponent<Image>();
        background.color = new Color(0.05f, 0.05f, 0.09f, 0.9f);
        background.raycastTarget = false;

        GameObject textObj = instance.CreateUIObject("Texto", obj.transform);

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(14f, 14f);
        textRect.offsetMax = new Vector2(-14f, -14f);

        Text text = textObj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = 15;
        text.color = new Color(0.92f, 0.93f, 0.97f);
        text.alignment = TextAnchor.UpperLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;

        sideNoteObj = obj;
        sideNoteText = text;
    }

    private void HideOldContent()
    {
        List<Transform> children = new List<Transform>();
        foreach (Transform child in shopPanelObj.transform) children.Add(child);

        foreach (Transform child in children)
        {
            if (child.name == abilitiesHudName)
            {
                // No se apaga acá (permanente) — la maneja Update() cada
                // frame, en sync con si el panel nuevo está abierto, para
                // no perder su otro trabajo (HUD de habilidades durante el
                // juego normal).
                abilitiesHudObj = child.gameObject;
                continue;
            }

            if (System.Array.IndexOf(keepNames, child.name) >= 0) continue;
            child.gameObject.SetActive(false);
        }
    }

    /// <summary>"ShopPanel" siempre tuvo su propio `Image` de fondo
    /// (blanco, {r:1,g:1,b:1,a:1}) — antes quedaba tapado por todos los
    /// botones viejos que llenaban la pantalla, así que nunca se notaba.
    /// Con esos botones ocultos (`HideOldContent`) pasó a ser lo único que
    /// se ve detrás del panel nuevo, bien blanco. Se retiñe acá a un
    /// oscuro semitransparente — un dimmer normal de pausa, no un color
    /// random — en vez de tocar el Sprite/Image en la escena a mano.</summary>
    private void DimOldPanelBackground()
    {
        Image panelBg = shopPanelObj.GetComponent<Image>();
        if (panelBg != null) panelBg.color = new Color(0.03f, 0.03f, 0.06f, 0.82f);
    }

    private void BuildUI()
    {
        uiRoot = CreateUIObject("ShopPanelUIRoot", shopPanelObj.transform);
        RectTransform rootRect = uiRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 1f);
        rootRect.anchorMax = new Vector2(0.5f, 1f);
        rootRect.pivot = new Vector2(0.5f, 1f);
        rootRect.anchoredPosition = anchoredPosition;
        rootRect.sizeDelta = new Vector2(style.rowWidth + 36f, viewHeight);

        GameObject scrollView = ShopRowListBuilder.BuildScrollView(uiRoot.transform, style, viewHeight - TitleHeight, out Transform content);
        RectTransform scrollRect = scrollView.GetComponent<RectTransform>();
        scrollRect.anchorMin = new Vector2(0.5f, 1f);
        scrollRect.anchorMax = new Vector2(0.5f, 1f);
        scrollRect.pivot = new Vector2(0.5f, 1f);

        // La lista arranca DEBAJO del titulo de la escena. Antes arrancaba en el
        // borde de arriba del panel y le pasaba por encima al "Tienda de
        // Habilidades" que la escena ya traia: el titulo estaba ahi, pero tapado
        // por la primera fila de items, asi que la tienda se abria sin decir que
        // era. Este hueco es todo lo que hacia falta.
        scrollRect.anchoredPosition = new Vector2(0f, -TitleHeight);

        // Se anota a qué sección pertenece cada objeto para poder mostrar
        // SOLO la del Centro de Energía cuando la tienda se abre desde el
        // botón que aparece al lado del centro (ver
        // `RequestEnergyCenterOnly`). A propósito se guardan en listas
        // planas en vez de meter cada sección adentro de un contenedor
        // propio: el `VerticalLayoutGroup` del Content saltea solo a los
        // hijos apagados, así que alcanza con prenderlos y apagarlos — y
        // así no se agrega otro layout group anidado, que en este panel ya
        // dio bastantes problemas.
        generalSection.Add(ShopRowListBuilder.BuildSectionHeader(content, "MEJORAS GENERALES", style));
        foreach (ShopRowData data in shop.GetGeneralShopRows())
        {
            ShopRowListBuilder.RowRefs refs = ShopRowListBuilder.BuildRow(content, data, style);
            rowRefs.Add(refs);
            generalSection.Add(refs.button.gameObject);
        }

        generalSection.Add(ShopRowListBuilder.BuildSectionHeader(content, "HABILIDADES ESPECIALES", style));
        foreach (ShopRowData data in shop.GetAbilityShopRows())
        {
            ShopRowListBuilder.RowRefs refs = ShopRowListBuilder.BuildRow(content, data, style);
            rowRefs.Add(refs);
            generalSection.Add(refs.button.gameObject);
        }

        if (energyCenterShop != null)
        {
            energySection.Add(ShopRowListBuilder.BuildSectionHeader(content, "CENTRO DE ENERGÍA", style));
            foreach (ShopRowData data in energyCenterShop.GetRows())
            {
                ShopRowListBuilder.RowRefs refs = ShopRowListBuilder.BuildRow(content, data, style);
                rowRefs.Add(refs);
                energySection.Add(refs.button.gameObject);
            }
        }

        // El botón de cerrar se arma DESPUÉS de la lista a propósito — en
        // Unity, el último hijo agregado se dibuja encima. Antes se armaba
        // primero y la lista (agregada después) lo terminaba tapando por
        // completo, sin poder ni verlo ni clickearlo.
        BuildCloseButton();

        contentTransform = content;
        ShopRowListBuilder.ForceRebuildLayout(content);
    }

    /// <summary>Botón propio de cerrar — el "Tienda (1)" viejo (la flecha
    /// de volver) quedó tapado por este panel nuevo, así que en vez de
    /// depender de su posición exacta se arma uno nuevo acá mismo, arriba
    /// a la derecha de la lista.</summary>
    private void BuildCloseButton()
    {
        GameObject closeObj = CreateUIObject("CloseButton", uiRoot.transform);
        RectTransform closeRect = closeObj.GetComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(1f, 1f);
        closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.pivot = new Vector2(1f, 1f);
        closeRect.anchoredPosition = new Vector2(0f, 0f);
        closeRect.sizeDelta = new Vector2(30f, 30f);

        Image bg = closeObj.AddComponent<Image>();
        bg.sprite = UIPanelFactory.RoundedWhite();
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.75f, 0.2f, 0.2f, 0.9f);

        Button button = closeObj.AddComponent<Button>();
        button.targetGraphic = bg;
        // UNA X CIERRA. No vuelve a ningun lado.
        //
        // Estaba cableada a `BackToMenu`, asi que cerrar la tienda abria el
        // menu y el jugador tenia que cerrar DOS ventanas para volver al juego.
        // En el tutorial, donde la tienda se abre sola para explicarse, eso era
        // especialmente molesto: el jugador nunca pidio el menu y de golpe lo
        // tenia encima.
        //
        // Volver al menu es lo que hace una flecha o un "Volver"; una X cierra.
        // Y asi coincide con lo que Escape ya hacia (ver `Shop.Update`), que es
        // la otra forma de salir de este panel: dos maneras de salir que hacen
        // cosas distintas es lo que vuelve una interfaz impredecible.
        button.onClick.AddListener(() =>
        {
            if (shop != null) shop.Continue();
        });

        GameObject iconObj = CreateUIObject("Icon", closeObj.transform);
        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = new Vector2(6f, 6f);
        iconRect.offsetMax = new Vector2(-6f, -6f);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = QuickShopIconFactory.Close(24, Color.white);
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
    }

    private GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private void Update()
    {
        if (shopPanelObj == null) return;

        bool centerAbsorbed = IsEnergyCenterAbsorbed();
        if (centerAbsorbed)
        {
            SetEnergySectionVisible(false);
            energySectionHiddenForAbsorbedCenter = true;
        }
        else if (energySectionHiddenForAbsorbedCenter)
        {
            SetEnergySectionVisible(true);
            energySectionHiddenForAbsorbedCenter = false;
        }

        bool isOpen = shopPanelObj.activeInHierarchy;

        if (abilitiesHudObj != null && abilitiesHudObj.activeSelf == isOpen)
        {
            abilitiesHudObj.SetActive(!isOpen);
        }

        // Todo esto se armó en Awake(), con "ShopPanel" todavía INACTIVO
        // (recién se activa cuando el jugador abre la tienda por primera
        // vez) — Unity no corre los layout groups sobre una jerarquía
        // inactiva, así que el `ForceRebuildLayout` de BuildUI() no tenía
        // nada real para calcular todavía (de ahí que íconos/precio
        // quedaran mal: dependen de ese cálculo, a diferencia del nombre,
        // que se ve igual aunque su rect quede mal porque usa Overflow).
        // Por eso se repite cada vez que el panel pasa de cerrado a
        // abierto — ahí sí hay una jerarquía activa de la que Unity puede
        // sacar medidas de verdad (barato de sobra como para no limitarlo
        // a una sola vez).
        if (isOpen && !wasOpenLastFrame)
        {
            // El filtro se resuelve ACÁ, en la transición de cerrado a
            // abierto, para que valga sin importar por dónde se abrió la
            // tienda. Va antes del rebuild porque cambia qué filas hay.
            ApplySectionFilter(pendingEnergyOnly);
            pendingEnergyOnly = false;

            // ApplySectionFilter reactiva las filas del Centro al elegir la
            // vista general; vuelve a suprimirlas en este mismo frame si el
            // Centro está absorbido, antes de que puedan verse o recibir clic.
            if (centerAbsorbed)
            {
                SetEnergySectionVisible(false);
                energySectionHiddenForAbsorbedCenter = true;
            }

            ShopRowListBuilder.ForceRebuildLayout(contentTransform);
        }

        wasOpenLastFrame = isOpen;

        if (!isOpen) return;

        RefreshAll();
    }

    private bool IsEnergyCenterAbsorbed()
    {
        if (energyCenterShop == null) return false;

        EnergyCenterEffects effects = energyCenterShop.GetComponent<EnergyCenterEffects>();
        if (effects == null) effects = energyCenterShop.GetComponentInParent<EnergyCenterEffects>();
        if (effects == null) effects = energyCenterShop.GetComponentInChildren<EnergyCenterEffects>(true);
        return effects != null && effects.IsBookReadingAbsorbed;
    }

    private void SetEnergySectionVisible(bool visible)
    {
        for (int i = 0; i < energySection.Count; i++)
        {
            GameObject row = energySection[i];
            if (row != null && row.activeSelf != visible) row.SetActive(visible);
        }
    }

    private void RefreshAll()
    {
        int currency = Currency.Amount;
        bool visibilityChanged = false;
        foreach (ShopRowListBuilder.RowRefs refs in rowRefs)
        {
            visibilityChanged |= ShopRowListBuilder.RefreshRow(refs, style, currency);
        }
        if (visibilityChanged && contentTransform != null)
            ShopRowListBuilder.ForceRebuildLayout(contentTransform);
    }
}
