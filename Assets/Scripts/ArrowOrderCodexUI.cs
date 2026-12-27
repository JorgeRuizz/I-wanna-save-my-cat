using System.Collections.Generic;
using static CatManualText;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Contenido propio de la página de flechas del códice. Lee y
/// modifica el orden canónico de PlayerAmmo; el HUD se reacomoda desde ese
/// mismo dato.</summary>
public static class ArrowOrderCodexUI
{
    private static Text statusText;

    public static void Build(Transform parent)
    {
        string hint = InputMode.IsTouch
            ? L("La placa dorada marca la flecha equipada.", "The gold frame marks your equipped arrow.")
            : L("TAB sigue este orden y omite las flechas agotadas.", "TAB follows this order and skips empty slots.");
        CatCodexWindow.Line(parent, hint, 12, FontStyle.Italic, AbilityBookWindow.InkSoft);
        statusText = CatCodexWindow.Line(parent, "", 13, FontStyle.Bold, AbilityBookWindow.Heading);
        // El texto cambia durante el arrastre. La cuadrícula debe quedarse quieta.
        LayoutElement space = statusText.gameObject.AddComponent<LayoutElement>();
        space.minHeight = space.preferredHeight = 48f;
        statusText.alignment = TextAnchor.MiddleLeft;
        statusText.resizeTextForBestFit = true;
        statusText.resizeTextMinSize = 10;
        statusText.resizeTextMaxSize = 13;
        ShowEffect(PlayerAmmo.EquippedType);

        GameObject gridObject = new GameObject("OrdenFlechas", typeof(RectTransform));
        gridObject.transform.SetParent(parent, false);

        GridLayoutGroup grid = gridObject.AddComponent<GridLayoutGroup>();
        float width = ((RectTransform)parent).rect.width;
        int columns = Mathf.Clamp(Mathf.FloorToInt((width + 4f) / 72f), 1, 4);
        float side = Mathf.Clamp(Mathf.Floor((width + 4f) / columns) - 4f, 56f, 102f);
        grid.cellSize = new Vector2(side, 82f);
        grid.spacing = new Vector2(4f, 4f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment = TextAnchor.UpperLeft;

        ArrowType[] order = PlayerAmmo.GetArrowOrder();
        for (int i = 0; i < order.Length; i++)
        {
            ArrowType type = order[i];
            if (!ArrowTypeHud.IsUnlockedType(type)) continue;
            BuildCard(gridObject.transform, type);
        }
    }

    private static void BuildCard(Transform parent, ArrowType type)
    {
        GameObject card = new GameObject("Ficha_" + type, typeof(RectTransform), typeof(Image));
        card.transform.SetParent(parent, false);

        bool equipped = PlayerAmmo.EquippedType == type;
        Image background = card.GetComponent<Image>();
        MedievalMenuArt.Style(background, equipped ? MedievalMenuArt.Header : MedievalMenuArt.Slot, Color.white);
        background.pixelsPerUnitMultiplier = 1.35f;
        GameObject iconObject = new GameObject("Icono", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(card.transform, false);
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 1f);
        iconRect.pivot = new Vector2(0.5f, 1f);
        iconRect.anchoredPosition = new Vector2(0f, -7f);
        iconRect.sizeDelta = new Vector2(36f, 36f);

        Image icon = iconObject.GetComponent<Image>();
        icon.sprite = ArrowTypeHud.IconForType(type, 24);
        icon.color = PlayerAmmo.GetAmmo(type) > 0 ? Color.white : AbilityHudArt.PlateOff;
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        Text label = AddText(card.transform, "Nombre", LabelOf(type),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 23f), new Vector2(-8f, 16f), 11,
            equipped ? MedievalMenuArt.Gold : MedievalMenuArt.Text);
        Text ammo = AddText(card.transform, "Municion", PlayerAmmo.GetAmmo(type).ToString(),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 7f), new Vector2(-8f, 16f), 12,
            PlayerAmmo.GetAmmo(type) > 0 ? MedievalMenuArt.Gold : MedievalMenuArt.Danger);

        // El fondo recibe el arrastre; los elementos hijos dejan pasar el
        // raycast para que la ficha completa sea un destino consistente.
        label.raycastTarget = false;
        ammo.raycastTarget = false;
        ArrowOrderCodexDragItem drag = card.AddComponent<ArrowOrderCodexDragItem>();
        drag.Configure(type, icon.sprite, background);
    }

    private static Text AddText(Transform parent, string name, string value,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPosition, Vector2 sizeDelta, int fontSize, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;

        Text text = obj.GetComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 8;
        text.resizeTextMaxSize = fontSize;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.text = GameLanguage.Translate(value);
        text.raycastTarget = false;
        return text;
    }

    /// <summary>El nombre de cada flecha. Deja de ser privado porque ahora lo
    /// necesitan DOS: esta pagina del codice y el selector del HUD, que al
    /// pasar el puntero dice de que flecha es cada dibujo. Copiada alla, la
    /// lista se desincroniza en cuanto entre una flecha nueva.</summary>
    internal static string LabelOf(ArrowType type)
    {
        switch (type)
        {
            case ArrowType.Fuego: return "Fuego";
            case ArrowType.Veneno: return "Veneno";
            case ArrowType.Explosiva: return "Bomba";
            case ArrowType.Rayo: return "Rayo";
            case ArrowType.Hielo: return "Hielo";
            case ArrowType.Perforante: return "Perforante";
            case ArrowType.Viento: return "Viento";
            case ArrowType.Vortice: return "Vórtice";
            case ArrowType.Luz: return "Luz";
            case ArrowType.Telarana: return "Telaraña";
            case ArrowType.Espejismo: return "Espejismo";
            default: return "Normal";
        }
    }

    internal static void ShowEffect(ArrowType type)
    {
        if (statusText == null || !ArrowTypeHud.IsUnlockedType(type)) return;
        string effect;
        switch (type)
        {
            case ArrowType.Fuego: effect = L("Prende fuego al objetivo.", "Sets the target on fire."); break;
            case ArrowType.Veneno: effect = L("El veneno sigue dañando tras el impacto.", "Poison keeps hurting the target after impact."); break;
            case ArrowType.Explosiva: effect = L("La explosión alcanza a los enemigos cercanos.", "The blast hits nearby enemies."); break;
            case ArrowType.Rayo: effect = L("La descarga salta a otros enemigos.", "Lightning jumps to nearby enemies."); break;
            case ArrowType.Hielo: effect = L("Congela alrededor del impacto.", "Freezes the area around impact."); break;
            case ArrowType.Perforante: effect = L("Atraviesa enemigos en línea.", "Pierces enemies in a line."); break;
            case ArrowType.Viento: effect = L("Empuja al enemigo para abrirte paso.", "Pushes enemies out of your way."); break;
            case ArrowType.Vortice: effect = L("Atrae enemigos hacia el vórtice.", "Pulls enemies into a vortex."); break;
            case ArrowType.Luz: effect = L("Convierte enemigos en aliados y enciende candelabros.", "Turns enemies into allies and lights candelabras."); break;
            case ArrowType.Telarana: effect = L("Atrapa a los enemigos con una red.", "Traps enemies in a web."); break;
            case ArrowType.Espejismo: effect = L("Crea un doble que distrae a los enemigos.", "Creates a decoy to distract enemies."); break;
            default: effect = L("Carga el arco para lanzar la flecha más lejos.", "Charge the bow to shoot farther."); break;
        }
        statusText.text = GameLanguage.Translate(LabelOf(type)) + "   ·   " + effect;
    }

    public static void ShowStatus(string message)
    {
        if (statusText != null) statusText.text = GameLanguage.Translate(message);
    }
}

/// <summary>Arrastre visual de una ficha del códice. El orden solo se cambia
/// al soltarla sobre otra ficha válida; soltar fuera descarta la operación.</summary>
public sealed class ArrowOrderCodexDragItem : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    private ArrowType type;
    private Sprite iconSprite;
    private Image cardImage;
    private Color originalColor;
    private RectTransform dragLayer;
    private RectTransform ghostRect;
    private Canvas rootCanvas;

    public void Configure(ArrowType arrowType, Sprite sprite, Image background)
    {
        type = arrowType;
        iconSprite = sprite;
        cardImage = background;
        originalColor = background != null ? background.color : Color.white;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!eventData.dragging) ArrowOrderCodexUI.ShowEffect(type);
    }

    private void OnDisable()
    {
        if (ghostRect != null) Destroy(ghostRect.gameObject);
        ghostRect = null;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (EventSystem.current == null || !CatCodexWindow.IsOpen
            || !ArrowTypeHud.IsUnlockedType(type)) return;

        CatCodexWindow codex = GetComponentInParent<CatCodexWindow>();
        if (codex == null) return;

        rootCanvas = codex.GetComponentInParent<Canvas>();
        dragLayer = codex.transform as RectTransform;
        if (rootCanvas == null || dragLayer == null) return;

        eventData.eligibleForClick = false;
        GameObject ghost = new GameObject("FichaFlechaArrastrada", typeof(RectTransform), typeof(Image), typeof(Outline));
        ghost.transform.SetParent(dragLayer, false);
        ghost.transform.SetAsLastSibling();
        ghostRect = ghost.GetComponent<RectTransform>();
        ghostRect.anchorMin = ghostRect.anchorMax = new Vector2(0.5f, 0.5f);
        ghostRect.pivot = new Vector2(0.5f, 0.5f);
        ghostRect.sizeDelta = new Vector2(48f, 48f);
        Image image = ghost.GetComponent<Image>();
        image.sprite = iconSprite;
        image.color = Color.white;
        image.preserveAspect = true;
        image.raycastTarget = false;
        Outline outline = ghost.GetComponent<Outline>();
        outline.effectColor = CatCodexWindow.GoldOnPage;
        outline.effectDistance = new Vector2(2f, -2f);

        if (cardImage != null) cardImage.color = new Color(originalColor.r, originalColor.g, originalColor.b, 0.45f);
        ArrowOrderCodexUI.ShowStatus("Suelta sobre otra flecha para moverla.");
        MoveGhost(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (ghostRect != null) MoveGhost(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (ghostRect == null) return;

        ArrowOrderCodexDragItem target = FindDropTarget(eventData);
        bool changed = target != null
            && PlayerAmmo.MoveArrowTypeToPosition(type, target.type);

        if (cardImage != null) cardImage.color = originalColor;
        Destroy(ghostRect.gameObject);
        ghostRect = null;

        if (!changed)
        {
            ArrowOrderCodexUI.ShowStatus("El orden no cambió.");
            return;
        }

        ArrowTypeHud.ApplySavedOrder();
        CatCodexWindow.RefreshCurrent();
        ArrowOrderCodexUI.ShowStatus("Orden actualizado.");
    }

    private void MoveGhost(PointerEventData eventData)
    {
        if (ghostRect == null || dragLayer == null || rootCanvas == null) return;

        Camera eventCamera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : rootCanvas.worldCamera;
        Vector2 local;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            dragLayer, eventData.position, eventCamera, out local))
        {
            ghostRect.anchoredPosition = local;
        }
    }

    private ArrowOrderCodexDragItem FindDropTarget(PointerEventData eventData)
    {
        if (EventSystem.current == null) return null;

        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        if (results.Count == 0) return null;

        // Solo el elemento más alto bajo el cursor puede ser destino. Ignorar
        // overlays y seguir buscando detrás permitiría ordenar a través de
        // otra ventana que esté bloqueando el códice.
        ArrowOrderCodexDragItem item = results[0].gameObject
            .GetComponentInParent<ArrowOrderCodexDragItem>();
        return item != null && item != this && ArrowTypeHud.IsUnlockedType(item.type)
            ? item : null;
    }
}
