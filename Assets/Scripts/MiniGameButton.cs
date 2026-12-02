using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Los botones PAUSAR y SALIR que lleva cada minijuego de libro, en un solo
/// lugar.
///
/// ====================== POR QUE EXISTE ======================
///
/// Había tres copias idénticas de este constructor, una adentro de cada
/// minijuego (`AscentMiniGame`, `AshBridgeMiniGame`, `CircuitCodeMiniGame`),
/// y cuando se escribió el cuarto —"La cura que cae"— no se copió ninguna:
/// se quedó sin botones.
///
/// Eso no fue solo un botón faltante. `MedkitRushMiniGame` sí tenía su
/// `ConsumeExitRequest` y su `exitRequestedFloor`, pero NADIE podía
/// asignarlo, así que el Centro no salía nunca del minijuego por más que se
/// buscara el botón — ese era el bug de "no puedo sacar al Centro ni dando
/// clic en Salir".
///
/// Es autocontenido a propósito: arma su propio `Text` en vez de pedirle un
/// `CreateLabel` al minijuego de turno, que es lo que ataba cada copia a su
/// archivo. Los otros tres todavía usan su copia privada; pasarlos a este es
/// mecánico y está anotado como pendiente, pero no se hizo en el mismo paso
/// para no tocar tres minijuegos que ya funcionan.
/// </summary>
public static class MiniGameButton
{
    /// <summary>El rojo apagado del botón de salir, y el oscuro del de
    /// pausar. Los mismos que ya usaban las tres copias.</summary>
    public static readonly Color PauseColor = new Color(0.10f, 0.12f, 0.18f, 0.9f);
    public static readonly Color ExitColor = new Color(0.35f, 0.14f, 0.12f, 0.9f);

    public static GameObject Build(Transform parent, string name, string label,
        Vector2 anchor, Vector2 position, Vector2 size, Color color, Action action)
    {
        if (parent == null) return null;

        GameObject obj = new GameObject(name,
            typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = obj.GetComponent<Image>();
        image.color = color;

        Button button = obj.GetComponent<Button>();
        button.targetGraphic = image;
        if (action != null) button.onClick.AddListener(() => action());

        GameObject textObject = new GameObject("Texto", typeof(RectTransform));
        textObject.transform.SetParent(obj.transform, false);

        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        Text text = textObject.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = 10;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;
        text.text = label;

        return obj;
    }
}
