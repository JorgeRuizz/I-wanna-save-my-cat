using System.Collections.Generic;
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
        CatCodexWindow.Line(parent, "Arrastra las fichas para ordenar", 10,
            FontStyle.Italic, AbilityBookWindow.InkSoft);
        statusText = CatCodexWindow.Line(parent, "", 10,
            FontStyle.Normal, CatCodexWindow.GoldOnPage);

        if (ArrowTypeHud.IsUnlockedType(ArrowType.Espejismo))
        {
            CatCodexWindow.Line(parent, "Espejismo crea un doble que atrae a los enemigos cercanos durante unos segundos.", 10,
                FontStyle.Normal, AbilityBookWindow.InkSoft);
        }

        GameObject gridObject = new GameObject("OrdenFlechas", typeof(RectTransform));
        gridObject.transform.SetParent(parent, false);

        GridLayoutGroup grid = gridObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(62f, 58f);
        grid.spacing = new Vector2(4f, 4f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment = TextAnchor.UpperLeft;

        ContentSizeFitter fitter = gridObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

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
        background.color = equipped
            ? new Color(0.72f, 0.52f, 0.19f, 0.34f)
            : new Color(0.25f, 0.20f, 0.15f, 0.18f);

        Outline outline = card.AddComponent<Outline>();
        outline.effectColor = equipped ? CatCodexWindow.GoldOnPage : new Color(0.32f, 0.25f, 0.17f, 0.65f);
        outline.effectDistance = new Vector2(1f, -1f);

        GameObject iconObject = new GameObject("Icono", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(card.transform, false);
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 1f);
        iconRect.pivot = new Vector2(0.5f, 1f);
        iconRect.anchoredPosition = new Vector2(0f, -3f);
        iconRect.sizeDelta = new Vector2(23f, 23f);

        Image icon = iconObject.GetComponent<Image>();
        icon.sprite = ArrowTypeHud.IconForType(type, 24);
        icon.color = ArrowTypeHud.IsUnlockedType(type) ? Color.white : new Color(1f, 1f, 1f, 0.35f);
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        Text label = AddText(card.transform, "Nombre", LabelOf(type),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 18f), new Vector2(0f, 1f), 8,
            new Color(0.23f, 0.18f, 0.12f));
        Text ammo = AddText(card.transform, "Municion", PlayerAmmo.GetAmmo(type).ToString(),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 2f), new Vector2(0f, 14f), 10,
            PlayerAmmo.GetAmmo(type) > 0 ? new Color(0.23f, 0.18f, 0.12f) : new Color(0.55f, 0.31f, 0.25f));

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
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.text = GameLanguage.Translate(value);
        text.raycastTarget = false;
        return text;
    }

    private static string LabelOf(ArrowType type)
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

    public static void ShowStatus(string message)
    {
        if (statusText != null) statusText.text = GameLanguage.Translate(message);
    }
}

/// <summary>Arrastre visual de una ficha del códice. El orden solo se cambia
/// al soltarla sobre otra ficha válida; soltar fuera descarta la operación.</summary>
public sealed class ArrowOrderCodexDragItem : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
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

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (EventSystem.current == null || !CatCodexWindow.IsOpen
            || !ArrowTypeHud.IsUnlockedType(type)) return;

        CatCodexWindow codex = GetComponentInParent<CatCodexWindow>();
        if (codex == null) return;

        rootCanvas = codex.GetComponentInParent<Canvas>();
        dragLayer = codex.transform as RectTransform;
        if (rootCanvas == null || dragLayer == null) return;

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
