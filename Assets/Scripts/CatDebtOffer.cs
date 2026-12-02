using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El Gato se ofrece a pagar el espejo roto — o explica por qué esta vez no.
///
/// ====================== CUANDO APARECE ======================
///
/// Cuando el jugador lleva varios espejos rotos sin reparar (dos en Fácil,
/// tres en el resto) y ya murió unas cuantas veces en ese estado. Ese es el
/// punto exacto en que la partida dejó de ser difícil y pasó a ser
/// imposible: cada muerte encarece la reparación, así que el pozo se cava
/// solo.
///
/// Hasta ahora el único consejo era "empezá de nuevo". El Gato ofrece algo
/// mejor, pero no gratis.
///
/// ====================== LOS DOS CAMINOS, Y POR QUE SON DISTINTOS ======================
///
/// - SIN DEUDA: te ofrece pagarlo. Aceptás y el espejo queda entero; lo que
///   gastó se te descuenta de a una moneda cada tres (ver `MirrorDebt`).
///
/// - CON DEUDA ABIERTA: ni siquiera lo ofrece. Te dice que ya le debés y
///   que no te va a prestar otra vez, y te recomienda empezar de nuevo.
///
/// Y ESO NO ES UNA LIMITACION TECNICA, es lo que el personaje tiene para
/// decir: encadenar préstamos sería exactamente la trampa de la que te está
/// sacando. Un amigo que te presta siempre no te está ayudando. Que lo diga
/// con todas las letras —"esto te hundiría más que el problema"— es la
/// diferencia entre una regla del juego y un consejo.
///
/// ====================== VA POR ENCIMA DEL CRISTAL ======================
///
/// El cartel sale en un Canvas en Overlay, como el resto de lo que tiene que
/// leerse con el espejo roto (ver `OverlaySpeechBubble`): dibujado adentro
/// del post-proceso saldría borroso y corrido, y es el texto que explica la
/// salida.
/// </summary>
public class CatDebtOffer : MonoBehaviour
{
    private static CatDebtOffer open;

    private static readonly Color Gold = new Color(1f, 0.86f, 0.35f);
    private static readonly Color Backdrop = new Color(0.05f, 0.04f, 0.08f, 0.96f);
    private static readonly Color Ink = new Color(0.93f, 0.94f, 0.97f);

    private int offeredAmount;

    /// <summary>Muestra lo que corresponda. Devuelve true si se mostró algo:
    /// el que llama usa eso para no dar además el consejo seco de reiniciar
    /// cuando ya hubo oferta.</summary>
    public static bool TryOffer()
    {
        if (open != null) return true;
        if (!MirrorShatterEffect.Active) return false;

        int price = MirrorShatterEffect.PriceToFixEverything();
        if (price <= 0) return false;

        Canvas canvas = TopmostCanvas.Get("CanvasOfertaDelGato",
            TopmostCanvas.Order.Menu, true);
        if (canvas == null) return false;

        GameObject obj = new GameObject("OfertaDelGato", typeof(RectTransform));
        obj.transform.SetParent(canvas.transform, false);

        open = obj.AddComponent<CatDebtOffer>();
        open.offeredAmount = price;
        open.Build((RectTransform)obj.transform, MirrorDebt.IsActive);

        return true;
    }

    private void Build(RectTransform root, bool alreadyOwing)
    {
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.anchoredPosition = new Vector2(0f, 40f);
        root.sizeDelta = new Vector2(420f, alreadyOwing ? 150f : 186f);

        Image panel = root.gameObject.AddComponent<Image>();
        panel.color = Backdrop;

        Outline border = root.gameObject.AddComponent<Outline>();
        border.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.75f);
        border.effectDistance = new Vector2(2f, -2f);

        Label(root, 0f, -14f, 15, FontStyle.Bold, Gold,
            alreadyOwing ? "YA ME DEBES UNA" : "DÉJAME PAGARLO");

        if (alreadyOwing)
        {
            // ---- no hay préstamo ----
            Label(root, 0f, -46f, 12, FontStyle.Normal, Ink,
                "Todavía me estás pagando el espejo anterior. No te voy a "
                + "prestar otra vez: deber sobre deber no te saca del pozo, "
                + "te hunde más hondo.\n\nEsta vez lo mejor es empezar de nuevo.");

            BuildButton(root, new Vector2(0f, 18f), "ENTIENDO",
                new Color(0.26f, 0.22f, 0.14f, 0.96f), Close);
            return;
        }

        // ---- la oferta ----
        Label(root, 0f, -46f, 12, FontStyle.Normal, Ink,
            "Yo pago tu espejo y vuelves a ver bien. Pero no te lo regalo: "
            + "me vas devolviendo una de cada tres monedas que recojas, "
            + "hasta cubrir lo que puse.");

        Label(root, 0f, -112f, 13, FontStyle.Bold, Gold,
            "Cuesta " + offeredAmount + " · me debes " + offeredAmount);

        BuildButton(root, new Vector2(-96f, 20f), "ACEPTO",
            new Color(0.18f, 0.34f, 0.20f, 0.96f), Accept);

        BuildButton(root, new Vector2(96f, 20f), "ME LAS ARREGLO",
            new Color(0.30f, 0.17f, 0.15f, 0.96f), Close);
    }

    private void Accept()
    {
        // EL ORDEN IMPORTA: primero se abre la deuda y después se arregla el
        // espejo. Al revés, `PriceToFixEverything` ya daría cero y se
        // prestaría nada.
        MirrorDebt.Lend(offeredAmount);
        MirrorDebtHud.Ensure();

        MirrorShatterEffect.FixEverythingAsGift();

        Close();
    }

    private void Close()
    {
        if (open == this) open = null;

        Destroy(gameObject);
    }

    // ================================================== piezas

    private static Text Label(RectTransform parent, float x, float y, int size,
        FontStyle style, Color color, string text)
    {
        GameObject obj = new GameObject("Texto", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(16f, 0f);
        rect.offsetMax = new Vector2(-16f, 0f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, 62f);

        Text label = obj.AddComponent<Text>();
        label.font = UiFont.Pixel;
        label.fontSize = size;
        label.fontStyle = style;
        label.color = color;
        label.alignment = TextAnchor.UpperCenter;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.text = text;

        return label;
    }

    private static void BuildButton(RectTransform parent, Vector2 position,
        string text, Color color, System.Action action)
    {
        // Reusa el constructor compartido de los minijuegos: un cuarto
        // constructor de botones seria un cuarto sitio donde arreglar el
        // mismo detalle.
        MiniGameButton.Build(parent, text, text, new Vector2(0.5f, 0f),
            position, new Vector2(170f, 28f), color, action);
    }
}
