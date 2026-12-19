using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// El globo de diálogo de algo del mundo, pero dibujado POR ENCIMA DE TODO.
///
/// ====================== POR QUÉ NO ES UN OBJETO DEL MUNDO ======================
///
/// Antes lo era: un `TextMesh` y un sprite que la cámara dibujaba junto a los
/// demás. Eso lo metía adentro del post-proceso del espejo roto, así que el
/// reflejo pedía que arreglaras el cristal... con el mensaje borroso y
/// corrido DETRÁS de ese mismo cristal. La frase que explica la salida era la
/// única que no se podía leer.
///
/// Esta versión es de interfaz, en un Canvas en Overlay (ver
/// `TopmostCanvas.Order.Speech`): el post-proceso se compone antes, así que
/// nada la toca. Sigue al dueño convirtiendo su posición a pantalla cuadro a
/// cuadro, así que se lee igual de pegada a él.
///
/// ====================== LOS DOS QUE HABLAN VIVEN ACÁ ======================
///
/// El reflejo del espejo y el gato de reaparición. Al gato lo mudé después,
/// y por la misma razón: podés morir con el espejo roto, así que el ánimo que
/// te da mientras te revive salía borroso y corrido detrás del vidrio — justo
/// en el momento en que esa frase importa.
///
/// Se perdió algo en el camino y conviene saberlo: el globo del mundo se
/// escalaba con el zoom junto a su dueño y pertenecía a la escena de una
/// forma que este no. Pero un globo que pertenece a la escena y no se puede
/// leer vale menos que uno de interfaz que sí.
/// </summary>
public class OverlaySpeechBubble : MonoBehaviour
{
    private const float FadeSeconds = 0.3f;
    private const float DefaultHeight = 1.2f;
    private const int LineCharacterLimit = 44;
    private const float MaxWindowWidth = 420f;
    private const float HorizontalPadding = 18f;
    private const float VerticalPadding = 14f;
    private const float MinimumHeight = 44f;
    private const float EdgeInset = 10f;
    private const float SpeakerEdgeAllowance = 24f;
    private static readonly List<OverlaySpeechBubble> activeBubbles =
        new List<OverlaySpeechBubble>();
    private static bool suppressedForGameOver;

    /// <summary>El dorado del gato de reaparición.</summary>
    public static readonly Color Gold = new Color(1f, 0.86f, 0.35f);

    private RectTransform rect;
    private RectTransform canvasRect;
    private Transform follow;
    private CanvasGroup group;
    private Text label;
    private float height = DefaultHeight;
    private string fittedText;
    private float fittedWidth;
    private float fittedPixelScale;
    private bool hasPosition;

    private float fadeRemaining = -1f;
    private float lingerRemaining;

    /// <summary>Cuántos segundos más se queda si su dueño desaparece.
    ///
    /// ====================== PARA QUE UNA ULTIMA FRASE SE LEA ======================
    ///
    /// Normalmente, un globo sin dueño se va: una frase flotando sola se lee
    /// como un objeto olvidado. Pero hay un caso en que el dueño desaparecer
    /// ES el motivo de la frase — la araña diciendo que volverá (ver
    /// `SpiderPhrases.Died`).
    ///
    /// Y ahí la cuenta no daba: un enemigo muerto se borra un segundo después
    /// (`GoblinAI`, `Destroy(gameObject, 1f)`), así que su despedida de
    /// sesenta caracteres se veía un segundo y se iba. Lo mismo que no
    /// mostrarla.
    ///
    /// El globo se queda quieto donde estaba el cuerpo —no hace falta nada
    /// más: `LateUpdate` solo lo mueve mientras haya a quién seguir— y recién
    /// entonces se desvanece.</summary>
    public void Linger(float seconds)
    {
        lingerRemaining = Mathf.Max(0f, seconds);
    }

    public static OverlaySpeechBubble Show(Transform follow, string phrase, Color ink)
    {
        return Show(follow, phrase, ink, DefaultHeight);
    }

    /// <summary>Igual, eligiendo a qué altura cuelga. El gato de reaparición
    /// es más alto que el reflejo y su globo tiene que despegarse más.</summary>
    public static OverlaySpeechBubble Show(Transform follow, string phrase,
        Color ink, float height)
    {
        if (suppressedForGameOver || IsBlockingPanelOpen()
            || follow == null || string.IsNullOrEmpty(phrase)) return null;

        // NO INTERACTIVO: es un cartel, no un botón. Pidiéndole raycaster se
        // comería los clics de los pedazos del cristal, que están justo
        // debajo en la escala de órdenes.
        Canvas canvas = TopmostCanvas.Get("CanvasDialogoEncima",
            TopmostCanvas.Order.Speech, false);
        if (canvas == null) return null;

        GameObject obj = new GameObject("GloboEncima", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        obj.transform.SetParent(canvas.transform, false);

        OverlaySpeechBubble bubble = obj.AddComponent<OverlaySpeechBubble>();
        activeBubbles.Add(bubble);
        bubble.follow = follow;
        bubble.canvasRect = (RectTransform)canvas.transform;
        bubble.group = obj.GetComponent<CanvasGroup>();
        bubble.group.blocksRaycasts = false;
        bubble.group.interactable = false;
        bubble.height = height;

        bubble.rect = (RectTransform)obj.transform;
        bubble.rect.anchorMin = new Vector2(0.5f, 0.5f);
        bubble.rect.anchorMax = new Vector2(0.5f, 0.5f);
        bubble.rect.pivot = new Vector2(0.5f, 0.5f);
        Image frame = obj.GetComponent<Image>();
        MedievalMenuArt.Style(frame, MedievalMenuArt.Speech, Color.Lerp(Color.white, ink, 0.8f));
        frame.raycastTarget = false;

        GameObject labelObject = new GameObject("Texto", typeof(RectTransform));
        labelObject.transform.SetParent(obj.transform, false);

        RectTransform labelRect = (RectTransform)labelObject.transform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(HorizontalPadding, VerticalPadding);
        labelRect.offsetMax = -labelRect.offsetMin;

        bubble.label = labelObject.AddComponent<Text>();
        bubble.label.font = UiFont.Pixel;
        bubble.label.fontSize = 16;
        bubble.label.lineSpacing = 1.12f;
        bubble.label.alignment = TextAnchor.MiddleCenter;
        bubble.label.color = ink;
        bubble.label.raycastTarget = false;
        bubble.label.horizontalOverflow = HorizontalWrapMode.Wrap;
        bubble.label.verticalOverflow = VerticalWrapMode.Overflow;
        bubble.label.text = phrase;

        Outline textOutline = labelObject.AddComponent<Outline>();
        textOutline.effectColor = new Color(0.03f, 0.02f, 0.05f, 0.95f);
        textOutline.effectDistance = new Vector2(1f, -1f);

        bubble.group.alpha = bubble.LayoutOnScreen() ? 1f : 0f;

        return bubble;
    }

    /// <summary>Si hay una ventana grande tapando la pantalla.
    ///
    /// ANTES SOLO MIRABA LA TIENDA, y por eso las frases del Gato salían
    /// encimadas al Menú: el globo vive en un Canvas en Overlay con orden
    /// 5100 —por encima de todo, que es lo que necesita para escaparle al
    /// cristal roto— así que nada lo tapa. Si no se aparta él, no se aparta.
    ///
    /// Se pregunta por `AnyOpen` y no solo por el Menú porque el problema es
    /// de cualquier ventana que ocupe la pantalla; la Tienda ya estaba
    /// contemplada y el panel de trampas tenía el mismo bug sin reportar.</summary>
    private static bool IsBlockingPanelOpen()
    {
        return FullScreenPanels.AnyOpen || FullScreenPanels.ContentWindowOpen;
    }

    /// <summary>Quita los globos que ya estaban visibles al abrir una
    /// ventana. No conserva frases viejas para mostrarlas después.</summary>
    public static void DismissForShop()
    {
        for (int i = activeBubbles.Count - 1; i >= 0; i--)
        {
            OverlaySpeechBubble bubble = activeBubbles[i];
            if (bubble != null) bubble.DismissImmediately();
            else activeBubbles.RemoveAt(i);
        }
    }

    /// <summary>Quita los mensajes que ya estaban visibles al abrir una
    /// ventana de contenido y evita que nuevas frases se dibujen encima.</summary>
    public static void DismissForContentWindow()
    {
        DismissForShop();
    }

    /// <summary>Quita los globos de Gato y de la Sombra antes de abrir Game
    /// Over y evita que vuelvan a salir mientras el jugador decide si reintenta.</summary>
    public static void SuppressForGameOver()
    {
        suppressedForGameOver = true;
        for (int i = activeBubbles.Count - 1; i >= 0; i--)
        {
            OverlaySpeechBubble bubble = activeBubbles[i];
            if (bubble != null) bubble.DismissImmediately();
            else activeBubbles.RemoveAt(i);
        }
    }

    public static void ResumeAfterGameOver()
    {
        suppressedForGameOver = false;
    }

    public void Dismiss()
    {
        if (fadeRemaining < 0f) fadeRemaining = FadeSeconds;
    }

    private void DismissImmediately()
    {
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        activeBubbles.Remove(this);
    }

    private void FitToText(float availableWidth)
    {
        float maxWidth = Mathf.Min(availableWidth, MaxWindowWidth);
        float pixelScale = label.pixelsPerUnit;
        if (label.text == fittedText && Mathf.Approximately(maxWidth, fittedWidth)
            && Mathf.Approximately(pixelScale, fittedPixelScale)) return;

        fittedText = label.text;
        fittedWidth = maxWidth;
        fittedPixelScale = pixelScale;

        // El límite orienta el corte; la fuente hace el ajuste por palabras y ancho real.
        int longestLine = 0;
        int lineLength = 0;
        foreach (char letter in fittedText)
        {
            lineLength = letter == '\n' ? 0 : lineLength + 1;
            longestLine = Mathf.Max(longestLine, lineLength);
        }
        float lineFraction = Mathf.Min(1f, LineCharacterLimit / (float)Mathf.Max(1, longestLine));
        float contentWidth = Mathf.Ceil(label.preferredWidth * lineFraction);
        float width = Mathf.Min(maxWidth, Mathf.Max(68f, contentWidth + HorizontalPadding * 2f));
        rect.sizeDelta = new Vector2(width, MinimumHeight);
        rect.sizeDelta = new Vector2(width,
            Mathf.Max(MinimumHeight, Mathf.Ceil(label.preferredHeight) + VerticalPadding * 2f));
    }

    private bool LayoutOnScreen()
    {
        Camera camera = Camera.main;
        if (camera == null) return false;

        Rect view = camera.pixelRect;
        Rect safe = Screen.safeArea;
        Vector2 min = ToCanvas(Vector2.Max(view.min, safe.min)) + Vector2.one * EdgeInset;
        Vector2 max = ToCanvas(Vector2.Min(view.max, safe.max)) - Vector2.one * EdgeInset;
        Vector2 size = max - min;
        if (size.x <= HorizontalPadding * 2f || size.y <= 0f) return false;

        FitToText(size.x);
        float scale = Mathf.Min(1f, size.y / rect.sizeDelta.y);
        rect.localScale = Vector3.one * scale;
        Vector2 half = rect.sizeDelta * (0.5f * scale);
        Vector2 wanted = rect.anchoredPosition;
        if (follow != null)
        {
            Vector3 worldPosition = follow.position;
            Vector3 speaker = camera.WorldToScreenPoint(worldPosition);
            Rect nearView = Rect.MinMaxRect(
                view.xMin - SpeakerEdgeAllowance, view.yMin - SpeakerEdgeAllowance,
                view.xMax + SpeakerEdgeAllowance, view.yMax + SpeakerEdgeAllowance);
            hasPosition = speaker.z > 0f && nearView.Contains(speaker);
            if (!hasPosition) return false;

            // Un globo alto crece hacia arriba. Junto al techo de la
            // vista se acomoda debajo del hablante y conserva su centro.
            float extra = Mathf.Max(0f, half.y - MinimumHeight * 0.5f);
            Vector3 offset = Vector3.up * height;
            wanted = ToCanvas(camera.WorldToScreenPoint(worldPosition + offset)) + Vector2.up * extra;
            if (wanted.y + half.y > max.y)
                wanted = ToCanvas(camera.WorldToScreenPoint(worldPosition - offset)) - Vector2.up * extra;
        }

        if (!hasPosition) return false;

        rect.anchoredPosition = new Vector2(
            Mathf.Clamp(wanted.x, min.x + half.x, max.x - half.x),
            Mathf.Clamp(wanted.y, min.y + half.y, max.y - half.y));
        return true;
    }

    private Vector2 ToCanvas(Vector2 point)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, point, null, out Vector2 local);
        return local - canvasRect.rect.center;
    }

    private void LateUpdate()
    {
        // Respaldo para cualquier flujo que abra una ventana sin avisar —
        // el Menú se abre desde media docena de lugares y ninguno llama a
        // `DismissForShop`.
        if (IsBlockingPanelOpen())
        {
            DismissImmediately();
            return;
        }

        // Si el dueño desapareció, el globo se va con él: una frase flotando
        // sola se lee como un objeto olvidado. Salvo que haya pedido quedarse
        // un rato más, que es lo que hace una última frase (ver `Linger`).
        if (follow == null)
        {
            if (lingerRemaining > 0f) lingerRemaining -= Time.unscaledDeltaTime;
            else if (fadeRemaining < 0f) Dismiss();
        }
        float alpha = 1f;
        if (fadeRemaining >= 0f)
        {
            fadeRemaining -= Time.unscaledDeltaTime;
            alpha = Mathf.Clamp01(fadeRemaining / FadeSeconds);
            if (fadeRemaining <= 0f)
            {
                Destroy(gameObject);
                return;
            }
        }

        group.alpha = LayoutOnScreen() ? alpha : 0f;
    }
}
