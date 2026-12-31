using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Constructor compartido de filas de tienda — usado por `ShopPanelUI`
/// (panel grande del jugador) y `EnergyCenterShopUI` (panel del Centro de
/// Energía) para no duplicar la misma UI dos veces. Arma una lista con
/// scroll (`ScrollRect`) en vez de una grilla de ancho fijo — a pedido del
/// usuario, para que entren más filas sin quedarse sin espacio a medida que
/// se agreguen más centros/habilidades a futuro.
///
/// Mismo estilo que `QuickShopBar`: recuadro oscuro, ícono generado por
/// código, borde que se ilumina en dorado cuando ya alcanza y en celeste
/// cuando llegó al tope — pero acá el nombre de la habilidad queda SIEMPRE
/// visible (no escondido hasta el hover), porque este es el panel grande
/// donde sí hay espacio de sobra para mostrarlo.
/// </summary>
public static class ShopRowListBuilder
{
    public class Style
    {
        public bool medieval;
        public bool arcaneShop;
        public Color panelBackgroundColor = new Color(0.05f, 0.05f, 0.08f, 0.94f);
        public Color rowBackgroundColor = new Color(0.12f, 0.12f, 0.17f, 0.95f);
        public Color lockedBorderColor = new Color(1f, 1f, 1f, 0.15f);
        public Color affordableBorderColor = new Color(1f, 0.82f, 0.15f, 1f);
        public Color maxedBorderColor = new Color(0.4f, 0.78f, 1f, 0.95f);
        public Color textColor = Color.white;
        public Color headerColor = new Color(1f, 0.85f, 0.4f);
        public Color pipFilledColor = Color.white;
        public Color pipEmptyColor = new Color(1f, 1f, 1f, 0.2f);

        // --- Resaltado de "ya te alcanza" ---
        // Antes esto era SOLO el borde dorado, pero como el fondo de la fila
        // no lo estaba tapando (ver el comentario de BuildRow), el dorado se
        // comía la fila entera y con varias mejoras alcanzables la tienda
        // quedaba toda amarilla. Ahora el dorado es un borde fino de 2px, y
        // la señal fuerte la dan estas tres cosas juntas: una tira de acento
        // a la izquierda, el fondo apenas más cálido, y el precio en dorado
        // y negrita. Mucho más legible sin inundar de amarillo.
        public Color rowAffordableBackgroundColor = new Color(0.17f, 0.15f, 0.1f, 0.96f);
        public Color rowMaxedBackgroundColor = new Color(0.1f, 0.14f, 0.18f, 0.95f);
        public Color accentLockedColor = new Color(1f, 1f, 1f, 0f);
        public Color accentAffordableColor = new Color(1f, 0.82f, 0.15f, 1f);
        public Color accentMaxedColor = new Color(0.4f, 0.78f, 1f, 1f);
        public Color costLockedColor = new Color(0.72f, 0.72f, 0.78f);
        public Color costAffordableColor = new Color(1f, 0.85f, 0.25f);
        public Color costMaxedColor = new Color(0.5f, 0.82f, 1f);

        public int iconDisplaySize = 24;
        public float rowHeight = 36f;
        public float rowSpacing = 4f;
        public float rowWidth = 420f;
        /// <summary>Los tres cuerpos de letra de la tienda.
        ///
        /// SUBIDOS 2 PIXELES al pasar la interfaz a la tipografía de píxeles
        /// del juego: esa fuente dibuja las letras más chicas que la Arial que
        /// había antes para un mismo número, así que mantener el valor habría
        /// sido achicar el texto sin querer. Dos puntos lo devuelven al tamaño
        /// que se leía antes; más que eso no entra en el alto de fila.</summary>
        public int labelFontSize = 15;
        public int costFontSize = 15;
        public int headerFontSize = 17;

        /// <summary>A cuánto del borde izquierdo de la fila arranca el ícono
        /// — a pedido del usuario ("mover los items un poco a la derecha
        /// para hacer que los íconos aparezcan visibles"). Con el layout
        /// manual de ahora esto es literal: el ícono queda exactamente a
        /// esta distancia, no depende de ninguna cuenta de ancho.</summary>
        public float iconLeftInset = 12f;
        public float costWidth = 56f;
        public float costRightInset = 10f;
        public float coinIconSize = 14f;
    }

    public class RowRefs
    {
        public ShopRowData data;
        public Button button;
        public Image border;
        public Image background;
        public Image accent;
        public Image coinIcon;
        public Image icon;
        public Text label;
        public Text costText;
        public Image[] pips;
    }

    private static Sprite coinSprite;

    /// <summary>Moneda chiquita al lado del precio — una sola instancia
    /// compartida por TODAS las filas (son ~37 entre los dos paneles;
    /// generar una textura por fila para el mismo dibujo no tenía sentido).
    /// El tinte por fila, si hiciera falta, va por `Image.color`.</summary>
    private static Sprite CoinSprite()
    {
        if (coinSprite == null) coinSprite = QuickShopIconFactory.Coin(16, new Color(1f, 0.85f, 0.2f));
        return coinSprite;
    }

    public static GameObject BuildScrollView(Transform parent, Style style, float viewHeight, out Transform content)
    {
        GameObject root = CreateUIObject("ScrollView", parent);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.sizeDelta = new Vector2(style.rowWidth + 36f, viewHeight);
        rootRect.anchoredPosition = Vector2.zero;

        Image bg = root.AddComponent<Image>();
        Paint(bg, style.arcaneShop ? MedievalMenuArt.ShopWell : style.medieval ? MedievalMenuArt.Panel : null,
            style.medieval ? Color.white : style.panelBackgroundColor);

        GameObject viewportObj = CreateUIObject("Viewport", root.transform);
        RectTransform viewportRect = viewportObj.GetComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = new Vector2(8f, 8f);
        viewportRect.offsetMax = new Vector2(style.medieval ? -24f : -8f, -8f);
        Image viewportImg = viewportObj.AddComponent<Image>();
        viewportImg.color = new Color(0f, 0f, 0f, 0.01f);
        Mask mask = viewportObj.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        GameObject contentObj = CreateUIObject("Content", viewportObj.transform);
        RectTransform contentRect = contentObj.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = Vector2.zero;

        VerticalLayoutGroup layout = contentObj.AddComponent<VerticalLayoutGroup>();
        layout.spacing = style.rowSpacing;
        layout.padding = new RectOffset(4, 4, 4, 4);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = style.medieval;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = contentObj.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scrollRect = root.AddComponent<ScrollRect>();
        scrollRect.content = contentRect;
        scrollRect.viewport = viewportRect;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = style.medieval ? 42f : 26f;
        if (style.medieval)
        {
            scrollRect.verticalScrollbar = BuildScrollbar(root.transform);
            scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }

        content = contentObj.transform;
        return root;
    }

    /// <summary>Lo que mide la barra de siempre, y cuanto se separa del borde
    /// derecho. Son los numeros que ya estaban (-20 y -8 de offset); ahora
    /// tienen nombre porque hay un sitio que pide una mas flaca.</summary>
    internal const float BarWidth = 12f;
    internal const float BarInset = 8f;

    /// <summary>La barra de scroll. `width` e `inset` solo se pasan cuando hay
    /// un motivo —hoy, la rejilla de tipos de flecha, que es chica y no tiene
    /// doce puntos de margen que regalar (ver `ArrowTypeHud`)—; los cuatro
    /// usos de siempre la piden sin argumentos y les sale igual que antes.</summary>
    internal static Scrollbar BuildScrollbar(Transform parent,
        float width = BarWidth, float inset = BarInset)
    {
        GameObject track = CreateUIObject("ScrollTrack", parent);
        RectTransform trackRect = (RectTransform)track.transform;
        trackRect.anchorMin = new Vector2(1f, 0f);
        trackRect.anchorMax = Vector2.one;
        trackRect.pivot = new Vector2(1f, 0.5f);
        trackRect.offsetMin = new Vector2(-(inset + width), 10f);
        trackRect.offsetMax = new Vector2(-inset, -10f);
        Image trackImage = track.AddComponent<Image>();
        MedievalMenuArt.Style(trackImage, MedievalMenuArt.Slot, Color.white);

        GameObject area = CreateUIObject("SlidingArea", track.transform);
        RectTransform areaRect = (RectTransform)area.transform;
        areaRect.anchorMin = Vector2.zero;
        areaRect.anchorMax = Vector2.one;
        // EL MARGEN DEL AGARRE ES PROPORCIONAL, no fijo en 2. Con la barra
        // flaca, dos puntos de cada lado se comian los cuatro de ancho y el
        // agarre quedaba de ancho CERO: una barra que no se puede arrastrar
        // porque su parte arrastrable no existe.
        float gripMargin = Mathf.Min(2f, width * 0.25f);
        areaRect.offsetMin = new Vector2(gripMargin, 3f);
        areaRect.offsetMax = new Vector2(-gripMargin, -3f);

        GameObject grip = CreateUIObject("ScrollGrip", area.transform);
        RectTransform gripRect = (RectTransform)grip.transform;
        gripRect.offsetMin = Vector2.zero;
        gripRect.offsetMax = Vector2.zero;
        Image gripImage = grip.AddComponent<Image>();
        gripImage.color = MedievalMenuArt.Gold;
        gripImage.raycastTarget = false;

        Scrollbar scrollbar = track.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.targetGraphic = gripImage;
        scrollbar.handleRect = gripRect;
        return scrollbar;
    }

    /// <summary>Hay que llamar esto UNA VEZ después de agregar todas las
    /// filas — fuerza al `VerticalLayoutGroup` del Content (el que apila las
    /// filas) y a su `ContentSizeFitter` a terminar de acomodarse ANTES del
    /// primer frame renderizado, que si no la lista arranca con el alto mal
    /// medido y el scroll no sabe cuánto puede bajar.
    ///
    /// OJO: esto se agregó originalmente creyendo que era lo que arreglaba
    /// los íconos recortados — NO era eso (la causa real era el Background
    /// metido adentro del layout group de la fila, ver `BuildRow`). Se deja
    /// porque el recálculo del alto del Content sí hace falta de verdad,
    /// pero no es ninguna red de seguridad para el contenido de las filas:
    /// eso ahora va todo anclado a mano y no depende de ninguna pasada de
    /// layout.</summary>
    public static void ForceRebuildLayout(Transform content)
    {
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(content as RectTransform);
    }

    /// <summary>Devuelve la cabecera para que quien la pida pueda
    /// prenderla/apagarla — lo usa `ShopPanelUI` para mostrar una sola
    /// sección.</summary>
    public static GameObject BuildSectionHeader(Transform parent, string title, Style style)
    {
        GameObject obj = CreateUIObject("SectionHeader", parent);
        LayoutElement layoutEl = obj.AddComponent<LayoutElement>();
        layoutEl.preferredWidth = style.medieval ? -1f : style.rowWidth;
        layoutEl.preferredHeight = style.arcaneShop ? 38f : style.medieval ? 34f : 26f;

        Image bg = obj.AddComponent<Image>();
        Paint(bg, style.arcaneShop ? MedievalMenuArt.ShopBanner : style.medieval ? MedievalMenuArt.Header : null,
            style.medieval ? Color.white : new Color(style.headerColor.r, style.headerColor.g, style.headerColor.b, 0.16f));
        bg.raycastTarget = false;

        GameObject accentObj = CreateUIObject("Accent", obj.transform);
        RectTransform accentRect = accentObj.GetComponent<RectTransform>();
        accentRect.anchorMin = new Vector2(0f, 0f);
        accentRect.anchorMax = new Vector2(0f, 1f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.anchoredPosition = Vector2.zero;
        accentRect.sizeDelta = new Vector2(4f, 0f);
        Image accentImg = accentObj.AddComponent<Image>();
        accentImg.color = style.headerColor;
        accentImg.enabled = !style.medieval;
        accentImg.raycastTarget = false;

        GameObject textObj = CreateUIObject("Text", obj.transform);
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(style.medieval ? 16f : 12f, 0f);
        textRect.offsetMax = Vector2.zero;
        Text text = textObj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = style.headerFontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleLeft;
        text.color = style.headerColor;
        if (style.arcaneShop)
        {
            bg.pixelsPerUnitMultiplier = 1.6f;
            textRect.offsetMax = new Vector2(-16f, 0f);
            text.alignment = TextAnchor.MiddleCenter;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 11;
            text.resizeTextMaxSize = style.headerFontSize;
        }
        text.text = title;
        text.raycastTarget = false;

        return obj;
    }

    /// <summary>
    /// Arma una fila. TODO el contenido va anclado a mano (sin ningún
    /// `HorizontalLayoutGroup` adentro de la fila) — y eso es a propósito,
    /// es el arreglo de un bug que costó varias vueltas:
    ///
    /// Antes la fila tenía un `HorizontalLayoutGroup` y el "Background"
    /// (el recuadro oscuro, anclado en stretch para tapar al `border` y
    /// dejar ver solo 2px de borde) colgaba como HIJO de esa fila — o sea,
    /// el grupo también lo manejaba a él. `LayoutGroup.SetChildAlongAxis`
    /// le pisa `anchorMin`/`anchorMax` a cada hijo que maneja, así que ese
    /// stretch se destruía y el Background pasaba a ser una casilla más de
    /// la fila, reclamando ~48px (el tamaño nativo del sprite de
    /// `UIPanelFactory`). De ahí salían los TRES síntomas de una:
    /// - La fila entera se veía dorada al poder comprarla (el Background ya
    ///   no tapaba al `border`, que es el que se tiñe de dorado).
    /// - El ícono salía cortado/aplastado: esos 48px fantasma empujaban el
    ///   total por encima del ancho de la fila y Unity comprime
    ///   proporcionalmente hacia `minWidth` (que acá era 0).
    /// - El precio no se veía: se comprimía igual, hasta casi 0 de ancho.
    ///
    /// Anclando a mano no hay ninguna cuenta de ancho que pueda desbordar
    /// ni ninguna pasada de layout que pueda pisar nada, así que las
    /// posiciones son exactamente las que dicen estas líneas. El
    /// `VerticalLayoutGroup` del Content (el que apila las filas) se queda
    /// como estaba — ese nunca tuvo problema.
    /// </summary>
    public static RowRefs BuildRow(Transform parent, ShopRowData data, Style style)
    {
        GameObject rowObj = CreateUIObject($"Row_{data.label}", parent);
        LayoutElement rowLayout = rowObj.AddComponent<LayoutElement>();
        rowLayout.preferredWidth = style.medieval ? -1f : style.rowWidth;
        rowLayout.preferredHeight = style.rowHeight;
        rowLayout.flexibleWidth = 0f;

        Image border = rowObj.AddComponent<Image>();
        if (style.arcaneShop)
        {
            MedievalMenuArt.Style(border, MedievalMenuArt.ShopShelf, Color.white);
            border.pixelsPerUnitMultiplier = 1.5f;
        }
        else Paint(border, style.medieval ? MedievalMenuArt.Button : null, style.lockedBorderColor);

        Button button = rowObj.AddComponent<Button>();
        button.targetGraphic = border;
        // Sin transición automática: el tinte de "disabled" que le aplica
        // Unity al targetGraphic se multiplicaría contra los colores que
        // RefreshRow calcula a mano, y terminaría peleándole al resaltado.
        button.transition = Selectable.Transition.None;
        if (style.arcaneShop)
        {
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock feedback = button.colors;
            feedback.highlightedColor = new Color32(255, 228, 242, 255);
            feedback.pressedColor = new Color32(189, 147, 207, 255);
            feedback.disabledColor = Color.white;
            feedback.fadeDuration = 0.07f;
            button.colors = feedback;
        }

        Image bgImg = null;
        if (!style.medieval)
        {
            GameObject bgObj = CreateUIObject("Background", rowObj.transform);
            RectTransform bgRect = (RectTransform)bgObj.transform;
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = new Vector2(2f, 2f);
            bgRect.offsetMax = new Vector2(-2f, -2f);
            bgImg = bgObj.AddComponent<Image>();
            Paint(bgImg, null, style.rowBackgroundColor);
            bgImg.raycastTarget = false;
        }

        // Tira de acento pegada al borde izquierdo — invisible (alpha 0)
        // mientras no alcance, dorada al alcanzar, celeste al estar al tope.
        // Mismo lenguaje visual que el acento de BuildSectionHeader.
        GameObject accentObj = CreateUIObject("Accent", rowObj.transform);
        RectTransform accentRect = accentObj.GetComponent<RectTransform>();
        accentRect.anchorMin = new Vector2(0f, 0f);
        accentRect.anchorMax = new Vector2(0f, 1f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.anchoredPosition = new Vector2(4f, 0f);
        accentRect.sizeDelta = new Vector2(3f, -10f);
        Image accentImg = accentObj.AddComponent<Image>();
        accentImg.color = style.accentLockedColor;
        accentImg.raycastTarget = false;
        accentImg.enabled = !style.arcaneShop;

        if (style.medieval)
        {
            int plate = style.iconDisplaySize + 8;
            BuildBadge(rowObj.transform, "IconPlate", 0f, style.iconLeftInset - 4f,
                new Vector2(plate, plate), style.arcaneShop ? MedievalMenuArt.ShopWell : AbilityHudArt.Plate);
        }

        GameObject iconObj = CreateUIObject("Icon", rowObj.transform);
        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(style.iconLeftInset, 0f);
        iconRect.sizeDelta = new Vector2(style.iconDisplaySize, style.iconDisplaySize);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = data.icon;
        if (style.medieval) iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        // Todo lo de la derecha se mide desde el borde derecho hacia
        // adentro, en este orden: moneda, precio, pips. El label ocupa lo
        // que sobre en el medio.
        float coinRight = style.costRightInset;
        float costRight = coinRight + style.coinIconSize + 4f;
        float pipStep = style.arcaneShop ? 14f : style.medieval ? 9f : 6f;
        float pipsWidth = data.maxLevel > 1 ? data.maxLevel * pipStep : 0f;
        float pipsRight = costRight + style.costWidth + 12f;
        float labelLeft = style.iconLeftInset + style.iconDisplaySize + (style.medieval ? 14f : 8f);
        float labelRightReserve = (data.maxLevel > 1 && !style.medieval
            ? pipsRight + pipsWidth : costRight + style.costWidth) + 10f;

        if (style.medieval)
        {
            BuildBadge(rowObj.transform, "PricePlate", 1f, -9f,
                new Vector2(costRight + style.costWidth - 2f, style.arcaneShop ? 40f : 34f),
                style.arcaneShop ? MedievalMenuArt.ShopWell : MedievalMenuArt.Slot);
        }

        GameObject labelObj = CreateUIObject("Label", rowObj.transform);
        RectTransform labelRect = labelObj.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        bool pipsBelowLabel = style.medieval && data.maxLevel > 1;
        labelRect.offsetMin = new Vector2(labelLeft, pipsBelowLabel ? 18f : 0f);
        labelRect.offsetMax = new Vector2(-labelRightReserve, pipsBelowLabel ? -3f : 0f);
        Text labelText = labelObj.AddComponent<Text>();
        labelText.font = UiFont.Pixel;
        labelText.fontSize = style.labelFontSize;
        labelText.alignment = TextAnchor.MiddleLeft;
        labelText.color = style.textColor;
        labelText.text = data.label;
        labelText.raycastTarget = false;
        // Overflow, no Wrap: con Wrap el primer layout pass calculaba el
        // ancho del rect como 0/chico, el generador de texto cortaba la
        // línea después de la primera letra, y esa caché no se refrescaba
        // aunque el rect creciera después — por eso la "V"/"D" quedaban
        // comidas. Con Overflow no depende del ancho del rect para decidir
        // dónde cortar, así que no hay nada que quede mal cacheado.
        // EL NOMBRE SE ACOMODA ADENTRO DE SU FILA, NO SE DESBORDA.
        //
        // Estaba en `Overflow` horizontal, que literalmente significa "dejá que
        // se salga de la caja". Mientras los nombres fueron cortos no se notó;
        // los largos se iban por el costado y terminaban por debajo del borde
        // del panel, cortados a la mitad de una palabra.
        //
        // La respuesta no es agrandar la fila —las filas tienen que medir todas
        // lo mismo o la lista deja de leerse como lista— sino que el texto se
        // acomode: primero parte en dos renglones, y si aun así no entra, se
        // achica un par de píxeles. Ese orden importa: achicar es lo último,
        // porque un nombre dos puntos más chico que los demás se nota.
        labelText.horizontalOverflow = HorizontalWrapMode.Wrap;
        labelText.verticalOverflow = VerticalWrapMode.Truncate;

        labelText.resizeTextForBestFit = true;
        labelText.resizeTextMaxSize = style.labelFontSize;
        labelText.resizeTextMinSize = Mathf.Max(8, style.labelFontSize - 3);

        Image[] pips = null;
        if (data.maxLevel > 1)
        {
            GameObject pipsObj = CreateUIObject("Pips", rowObj.transform);
            RectTransform pipsRect = pipsObj.GetComponent<RectTransform>();
            pipsRect.anchorMin = pipsBelowLabel ? Vector2.zero : new Vector2(1f, 0.5f);
            pipsRect.anchorMax = pipsRect.anchorMin;
            pipsRect.pivot = pipsBelowLabel ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
            pipsRect.anchoredPosition = pipsBelowLabel ? new Vector2(labelLeft, style.arcaneShop ? 14f : 11f) : new Vector2(-pipsRight, 0f);
            pipsRect.sizeDelta = new Vector2(pipsWidth, 10f);

            pips = new Image[data.maxLevel];
            for (int i = 0; i < data.maxLevel; i++)
            {
                GameObject pipObj = CreateUIObject($"Pip_{i}", pipsObj.transform);
                RectTransform pipRect = pipObj.GetComponent<RectTransform>();
                pipRect.anchorMin = new Vector2(0f, 0.5f);
                pipRect.anchorMax = new Vector2(0f, 0.5f);
                pipRect.pivot = new Vector2(0f, 0.5f);
                pipRect.anchoredPosition = new Vector2(i * pipStep, 0f);
                pipRect.sizeDelta = style.arcaneShop ? new Vector2(12f, 12f) : style.medieval ? new Vector2(7f, 5f) : new Vector2(4f, 10f);
                Image pipImg = pipObj.AddComponent<Image>();
                pipImg.color = style.pipEmptyColor;
                pipImg.raycastTarget = false;
                pips[i] = pipImg;
            }
        }

        GameObject costObj = CreateUIObject("Cost", rowObj.transform);
        RectTransform costRect = costObj.GetComponent<RectTransform>();
        costRect.anchorMin = new Vector2(1f, 0.5f);
        costRect.anchorMax = new Vector2(1f, 0.5f);
        costRect.pivot = new Vector2(1f, 0.5f);
        costRect.anchoredPosition = new Vector2(-costRight, 0f);
        costRect.sizeDelta = new Vector2(style.costWidth, style.rowHeight);
        Text costText = costObj.AddComponent<Text>();
        costText.font = UiFont.Pixel;
        costText.fontSize = style.costFontSize;
        costText.alignment = TextAnchor.MiddleRight;
        costText.color = style.costLockedColor;
        costText.raycastTarget = false;
        // Alineado a la derecha + Overflow: un texto más largo que la
        // casilla ("Comprado") se desborda hacia la IZQUIERDA, donde hay
        // lugar de sobra, en vez de recortarse.
        costText.horizontalOverflow = style.medieval ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
        costText.verticalOverflow = VerticalWrapMode.Truncate;
        if (style.medieval)
        {
            costText.resizeTextForBestFit = true;
            costText.resizeTextMinSize = 11;
            costText.resizeTextMaxSize = style.costFontSize;
        }

        // Moneda pegada a la derecha del número, para que se lea como un
        // precio y no como un número suelto. Se apaga al llegar al tope
        // (ahí el texto dice "MAX"/"Comprado", no un precio).
        GameObject coinObj = CreateUIObject("CoinIcon", rowObj.transform);
        RectTransform coinRect = coinObj.GetComponent<RectTransform>();
        coinRect.anchorMin = new Vector2(1f, 0.5f);
        coinRect.anchorMax = new Vector2(1f, 0.5f);
        coinRect.pivot = new Vector2(1f, 0.5f);
        coinRect.anchoredPosition = new Vector2(-coinRight, 0f);
        coinRect.sizeDelta = new Vector2(style.coinIconSize, style.coinIconSize);
        Image coinImg = coinObj.AddComponent<Image>();
        coinImg.sprite = CoinSprite();
        coinImg.preserveAspect = true;
        coinImg.raycastTarget = false;

        var row = new RowRefs
        {
            data = data,
            button = button,
            border = border,
            background = bgImg,
            accent = accentImg,
            coinIcon = coinImg,
            icon = iconImg,
            label = labelText,
            costText = costText,
            pips = pips,
        };
        // Las filas del Centro pueden representar otro núcleo en la próxima apertura.
        button.onClick.AddListener(() => row.data.buy?.Invoke());
        return row;
    }

    public static bool RefreshRow(RowRefs refs, Style style, int currency)
    {
        ShopRowData data = refs.data;
        bool visible = data.isVisible == null || data.isVisible();
        bool visibilityChanged = refs.button.gameObject.activeSelf != visible;
        if (visibilityChanged) refs.button.gameObject.SetActive(visible);

        int purchases = data.maxLevel > 0 ? data.getPurchases() : 0;
        bool maxed = data.maxLevel > 0 && purchases >= data.maxLevel;
        int cost = data.getCost();

        // BLOQUEADA gana sobre todo lo demás: una habilidad que todavía no te
        // salió por suerte no se puede comprar por más energía que tengas (ver
        // `ShopRowData.isLocked`). Se evalúa ANTES que "alcanza" a propósito —
        // si no, la fila se pintaría en verde de "comprable" y el botón
        // quedaría apagado, que es la peor combinación posible: parece que te
        // alcanza y no responde.
        bool locked = data.IsLocked;
        bool affordable = !locked && !maxed && currency >= cost;

        if (locked)
        {
            refs.costText.text = GameLanguage.IsEnglish ? "Locked" : "Bloqueada";
            refs.costText.color = style.costLockedColor;
        }
        else if (maxed)
        {
            refs.costText.text = data.maxLevel == 1 ? (GameLanguage.IsEnglish ? "Owned" : "Comprado") : "MAX";
            refs.costText.color = style.costMaxedColor;
        }
        else
        {
            refs.costText.text = cost.ToString();
            refs.costText.color = affordable ? style.costAffordableColor : style.costLockedColor;
        }

        // Los setters de Text/Graphic ya cortan solos si el valor no cambió,
        // así que no pasa nada con llamar esto todos los frames (RefreshAll
        // corre mientras el panel está abierto).
        refs.costText.fontStyle = affordable ? FontStyle.Bold : FontStyle.Normal;

        // Sin monedita cuando está bloqueada: no hay precio que pagar todavía,
        // y dejar el ícono sugiere que es cuestión de juntar energía.
        if (style.arcaneShop)
        {
            refs.coinIcon.sprite = locked ? MedievalMenuArt.Ward : maxed ? MedievalMenuArt.Crown : CoinSprite();
            refs.border.sprite = locked ? MedievalMenuArt.ShopShelf : maxed ? MedievalMenuArt.ShopMastered
                : affordable ? MedievalMenuArt.ShopOffer : MedievalMenuArt.ShopShelf;
        }
        else if (refs.coinIcon != null) refs.coinIcon.enabled = !maxed && !locked;
        if (style.medieval)
        {
            refs.icon.color = locked ? new Color(0.68f, 0.68f, 0.77f) : Color.white;
            refs.label.color = locked ? MedievalMenuArt.Muted : style.textColor;
        }

        refs.border.color = style.arcaneShop ? Color.white : maxed ? style.maxedBorderColor : (affordable ? style.affordableBorderColor : style.lockedBorderColor);

        if (refs.background != null)
        {
            refs.background.color = maxed
                ? style.rowMaxedBackgroundColor
                : (affordable ? style.rowAffordableBackgroundColor : style.rowBackgroundColor);
        }

        if (refs.accent != null)
        {
            refs.accent.color = maxed
                ? style.accentMaxedColor
                : (affordable ? style.accentAffordableColor : style.accentLockedColor);
        }

        refs.button.interactable = affordable;

        if (refs.pips != null)
        {
            // Una habilidad bloqueada no muestra pips.
            //
            // Confundian: unos casilleros de nivel al lado de la palabra
            // "Bloqueada" se leen como "tiene niveles que podes comprar",
            // cuando la habilidad todavia ni existe para este jugador. Lo unico
            // que esa fila tiene para decir es que esta bloqueada.
            //
            // Se apagan los Image en vez de desactivar el contenedor porque el
            // ancho de la fila ya se reservo contando los pips (ver
            // `pipsWidth`): sacarlos del layout correria el precio y la
            // etiqueta cada vez que una habilidad se desbloquea.
            int filled = Mathf.Min(purchases, data.maxLevel);
            for (int i = 0; i < refs.pips.Length; i++)
            {
                refs.pips[i].enabled = !locked;
                if (style.arcaneShop)
                {
                    refs.pips[i].sprite = i < filled ? MedievalMenuArt.LevelGem : MedievalMenuArt.Socket;
                    refs.pips[i].color = Color.white;
                }
                else refs.pips[i].color = i < filled ? style.pipFilledColor : style.pipEmptyColor;
            }
        }

        return visibilityChanged;
    }

    private static void BuildBadge(Transform parent, string name, float edge, float x, Vector2 size, Sprite sprite)
    {
        GameObject badge = CreateUIObject(name, parent);
        RectTransform rect = (RectTransform)badge.transform;
        rect.anchorMin = new Vector2(edge, 0.5f);
        rect.anchorMax = rect.anchorMin;
        rect.pivot = rect.anchorMin;
        rect.anchoredPosition = new Vector2(x, 0f);
        rect.sizeDelta = size;
        Image image = badge.AddComponent<Image>();
        if (sprite == MedievalMenuArt.ShopWell)
        {
            MedievalMenuArt.Style(image, sprite, Color.white);
            image.pixelsPerUnitMultiplier = 1.8f;
        }
        else if (sprite == AbilityHudArt.Plate) image.sprite = sprite;
        else MedievalMenuArt.Style(image, sprite, Color.white);
        image.raycastTarget = false;
    }

    private static void Paint(Image image, Sprite medievalSprite, Color color)
    {
        if (medievalSprite != null)
        {
            MedievalMenuArt.Style(image, medievalSprite, color);
            return;
        }

        image.sprite = UIPanelFactory.RoundedWhite();
        image.type = Image.Type.Sliced;
        image.color = color;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }
}
