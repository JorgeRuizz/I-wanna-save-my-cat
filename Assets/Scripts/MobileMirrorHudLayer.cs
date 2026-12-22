using UnityEngine;

/// <summary>En móvil conserva accesibles el minimapa y su palanca durante la reparación.</summary>
internal static class MobileMirrorHudLayer
{
    private sealed class Moved
    {
        internal Transform Item;
        internal Transform Parent;
        internal int Index;
    }

    private static Canvas overlay;
    private static Moved map;
    private static Moved stick;
    private static readonly Vector3[] Corners = new Vector3[4];

    internal static void Refresh()
    {
        if (!InputMode.IsTouch || !MirrorShatterEffect.Active)
        {
            Restore();
            return;
        }

        // Las referencias de una escena anterior pueden haber sido destruidas.
        if (map != null && map.Item == null) map = null;
        if (stick != null && stick.Item == null) stick = null;

        if (overlay == null)
            overlay = TopmostCanvas.GetMatchingGameCanvas(
                "CanvasMapaSobreCristal", TopmostCanvas.Order.RepairHud + 1);
        if (overlay == null) return;
        if (map == null && Minimap.FrameRect != null)
            map = Move(Minimap.FrameRect, overlay.transform);
        if (stick == null && MobileTouchHud.MirrorPad != null)
            stick = Move(MobileTouchHud.MirrorPad.transform, overlay.transform);
    }

    private static Moved Move(Transform item, Transform parent)
    {
        if (item == null || item.parent == null) return null;
        Moved saved = new Moved { Item = item, Parent = item.parent, Index = item.GetSiblingIndex() };
        ReparentOnScreen(item, parent);
        return saved;
    }

    private static void RestoreOne(Moved saved)
    {
        if (saved == null || saved.Item == null || saved.Parent == null) return;
        ReparentOnScreen(saved.Item, saved.Parent);
        saved.Item.SetSiblingIndex(saved.Index);
    }

    private static Camera CanvasCamera(Canvas canvas)
    {
        return canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera : null;
    }

    private static void ReparentOnScreen(Transform item, Transform parent)
    {
        RectTransform rect = item as RectTransform;
        RectTransform target = parent as RectTransform;
        if (rect == null || target == null)
        {
            item.SetParent(parent, false);
            return;
        }

        // Esta operación ocurre solo al abrir o cerrar el espejo.
        // Actualizar los rectángulos antes de convertir entre Canvas.
        Canvas.ForceUpdateCanvases();
        Canvas sourceCanvas = rect.GetComponentInParent<Canvas>();
        Canvas targetCanvas = target.GetComponentInParent<Canvas>();
        Camera sourceCamera = CanvasCamera(sourceCanvas);
        Camera targetCamera = CanvasCamera(targetCanvas);
        rect.GetWorldCorners(Corners);
        Vector2 bottom = RectTransformUtility.WorldToScreenPoint(sourceCamera, Corners[0]);
        Vector2 top = RectTransformUtility.WorldToScreenPoint(sourceCamera, Corners[2]);
        Vector2 min = Vector2.zero, max = Vector2.zero;
        bool converted = RectTransformUtility.ScreenPointToLocalPointInRectangle(
            target, bottom, targetCamera, out min)
            && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                target, top, targetCamera, out max);

        rect.SetParent(parent, false);
        if (!converted) return;

        // Ambos controles son rectángulos sin rotación. Conservar su área en
        // pantalla al cambiar entre Canvas de cámara y Overlay.
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        Vector2 span = rect.anchorMax - rect.anchorMin;
        Vector2 anchor = rect.anchorMin + Vector2.Scale(span, rect.pivot);
        Vector2 anchorPoint = target.rect.min + Vector2.Scale(target.rect.size, anchor);
        rect.sizeDelta = (max - min) - Vector2.Scale(target.rect.size, span);
        rect.anchoredPosition = min + Vector2.Scale(max - min, rect.pivot) - anchorPoint;
    }

    internal static void Restore()
    {
        RestoreOne(map);
        RestoreOne(stick);
        map = null;
        stick = null;
    }
}
