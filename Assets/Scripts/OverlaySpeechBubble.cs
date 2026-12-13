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

    /// <summary>Cuánto por encima del dueño cuelga, en unidades de mundo, si
    /// nadie pide otra cosa.</summary>
    private const float DefaultHeight = 1.2f;

    private static readonly Color Backdrop = new Color(0.04f, 0.04f, 0.07f, 0.90f);
    private static readonly List<OverlaySpeechBubble> activeBubbles =
        new List<OverlaySpeechBubble>();
    private static bool suppressedForGameOver;

    /// <summary>El dorado del gato de reaparición.</summary>
    public static readonly Color Gold = new Color(1f, 0.86f, 0.35f);

    private RectTransform rect;
    private Transform follow;
    private Image backdrop;
    private Text label;
    private Color ink;
    private float height = DefaultHeight;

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

        GameObject obj = new GameObject("GloboEncima", typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(canvas.transform, false);

        OverlaySpeechBubble bubble = obj.AddComponent<OverlaySpeechBubble>();
        activeBubbles.Add(bubble);
        bubble.follow = follow;
        bubble.ink = ink;
        bubble.height = height;

        bubble.rect = (RectTransform)obj.transform;
        bubble.rect.anchorMin = new Vector2(0.5f, 0.5f);
        bubble.rect.anchorMax = new Vector2(0.5f, 0.5f);
        bubble.rect.pivot = new Vector2(0.5f, 0.5f);
        bubble.rect.sizeDelta = new Vector2(10f, 26f);

        bubble.backdrop = obj.GetComponent<Image>();
        bubble.backdrop.color = Backdrop;
        bubble.backdrop.raycastTarget = false;

        Outline border = obj.AddComponent<Outline>();
        border.effectColor = new Color(ink.r, ink.g, ink.b, 0.5f);
        border.effectDistance = new Vector2(1f, -1f);

        GameObject labelObject = new GameObject("Texto", typeof(RectTransform));
        labelObject.transform.SetParent(obj.transform, false);

        RectTransform labelRect = (RectTransform)labelObject.transform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(8f, 3f);
        labelRect.offsetMax = new Vector2(-8f, -3f);

        bubble.label = labelObject.AddComponent<Text>();
        bubble.label.font = UiFont.Pixel;
        bubble.label.fontSize = 13;
        bubble.label.alignment = TextAnchor.MiddleCenter;
        bubble.label.color = ink;
        bubble.label.raycastTarget = false;
        bubble.label.horizontalOverflow = HorizontalWrapMode.Overflow;
        bubble.label.text = phrase;

        Outline textOutline = labelObject.AddComponent<Outline>();
        textOutline.effectColor = new Color(0.03f, 0.02f, 0.05f, 0.95f);
        textOutline.effectDistance = new Vector2(1f, -1f);

        bubble.FitToText();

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

    /// <summary>El recuadro se estira a lo que mide el texto.
    ///
    /// `preferredWidth` ya está disponible en el mismo cuadro —a diferencia
    /// del `TextMesh` del globo del mundo, que hay que medir un cuadro
    /// después— así que acá no hace falta esperar nada.</summary>
    private void FitToText()
    {
        if (label == null || rect == null) return;

        rect.sizeDelta = new Vector2(label.preferredWidth + 18f, 26f);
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
        else
        {
            TopmostCanvas.PlaceAtWorld(rect, GetComponentInParent<Canvas>(),
                follow.position + Vector3.up * height);
        }

        if (fadeRemaining < 0f) return;

        // Sin escala de tiempo: el jugador puede estar en pausa con el
        // tablero de emergencia, y un globo que no termina de irse se queda
        // para siempre.
        fadeRemaining -= Time.unscaledDeltaTime;

        float alpha = Mathf.Clamp01(fadeRemaining / FadeSeconds);

        if (label != null) label.color = new Color(ink.r, ink.g, ink.b, alpha);
        if (backdrop != null)
            backdrop.color = new Color(Backdrop.r, Backdrop.g, Backdrop.b, Backdrop.a * alpha);

        if (fadeRemaining <= 0f) Destroy(gameObject);
    }
}
