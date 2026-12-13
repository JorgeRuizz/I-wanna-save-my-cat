using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El Gato se ofrece a pagar el espejo roto — o explica por qué esta vez no.
///
/// ====================== CUANDO APARECE ======================
///
/// En una muerte sorteada entre la once y la diecinueve de este cristal roto
/// (ver `MirrorShatterEffect.RegisterDeathAskingCat`). UNA SOLA VEZ por
/// cristal, pase lo que pase: romper más espejos mientras tanto no cuenta
/// como un cristal nuevo, porque la pantalla es una sola.
///
/// Ese número es alto a propósito. Diez muertes con el espejo roto no es
/// mala suerte: es un jugador que ya no puede pagar la reparación y sigue
/// intentando. Ofrecerlo antes sería resolverle una dificultad; ofrecerlo
/// ahí es sacarlo de un pozo.
///
/// Hasta ahora el único consejo era "empieza de nuevo". El Gato ofrece algo
/// mejor, pero no gratis.
///
/// ====================== LOS DOS CAMINOS, Y POR QUE SON DISTINTOS ======================
///
/// - SIN DEUDA: te ofrece pagarlo. Aceptas y el Gato se pone a reparar el
///   espejo a la vista, pedazo por pedazo (ver `CatMirrorRepair`); lo que
///   gastó más su treinta por ciento se te descuenta de a una moneda cada
///   tres (ver `MirrorDebt`).
///
/// - CON DEUDA ABIERTA: ni siquiera lo ofrece. Te dice que ya le debes y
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

    /// <summary>Lo que cuesta el espejo, sin la comisión.</summary>
    private int repairPrice;

    /// <summary>Lo pactado: el espejo más el treinta por ciento.</summary>
    private int offeredAmount;

    /// <summary>Ancho del retrato del Gato, arriba a la izquierda del cartel.
    ///
    /// ====================== POR QUE HAY UN RETRATO ======================
    ///
    /// Pedido: "en esta alerta hay que poner el sprite del gato". Y hace
    /// falta: el cartel es el único momento del juego en que alguien te
    /// ofrece dinero, y sin una cara es una ventana de sistema hablando en
    /// primera persona. Con el Gato dibujado, el "yo pago tu espejo" tiene
    /// quién lo diga — y es el mismo gato que ya te revive, así que la
    /// confianza que pide ya está construida.</summary>
    private const float PortraitSize = 56f;

    /// <summary>Lo que se corre el texto para dejarle sitio al retrato.</summary>
    private const float TextInset = 72f;

    /// <summary>Muestra lo que corresponda. Devuelve true si se mostró algo:
    /// el que llama usa eso para no dar además el consejo seco de reiniciar
    /// cuando ya hubo oferta.</summary>
    public static bool TryOffer()
    {
        if (open != null) return true;
        if (!MirrorShatterEffect.Active) return false;

        int price = MirrorShatterEffect.PriceToFixEverything();
        if (price <= 0) return false;

        // Y TAMPOCO SE OFRECE MIENTRAS EL GATO ESTA REPARANDO. Entre aceptar
        // y que termine el último pedazo pasa un rato en que la deuda vale
        // cero: sin esto, morir en ese hueco abriría un segundo préstamo.
        if (CatMirrorRepair.Busy) return false;

        Canvas canvas = TopmostCanvas.Get("CanvasOfertaDelGato",
            TopmostCanvas.Order.Menu, true);
        if (canvas == null) return false;

        GameObject obj = new GameObject("OfertaDelGato", typeof(RectTransform));
        obj.transform.SetParent(canvas.transform, false);

        open = obj.AddComponent<CatDebtOffer>();
        open.repairPrice = price;
        open.offeredAmount = MirrorDebt.AgreedFor(price);
        open.Build((RectTransform)obj.transform, MirrorDebt.IsActive);

        return true;
    }

    private void Build(RectTransform root, bool alreadyOwing)
    {
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.anchoredPosition = new Vector2(0f, 40f);
        root.sizeDelta = new Vector2(470f, alreadyOwing ? 164f : 208f);

        Image panel = root.gameObject.AddComponent<Image>();
        panel.color = Backdrop;

        Outline border = root.gameObject.AddComponent<Outline>();
        border.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.75f);
        border.effectDistance = new Vector2(2f, -2f);

        BuildPortrait(root);

        Label(root, -10f, 15, FontStyle.Bold, Gold,
            alreadyOwing ? "YA ME DEBES UNA" : "DÉJAME PAGARLO");

        if (alreadyOwing)
        {
            // ---- no hay préstamo ----
            Label(root, -40f, 12, FontStyle.Normal, Ink,
                "Todavía me estás pagando el espejo anterior. No te voy a "
                + "prestar otra vez: deber sobre deber no te saca del pozo, "
                + "te hunde más hondo.\n\nEsta vez lo mejor es empezar de nuevo.");

            BuildButton(root, new Vector2(0f, 18f), "ENTIENDO",
                new Color(0.26f, 0.22f, 0.14f, 0.96f), Close);
            return;
        }

        // ---- la oferta ----
        //
        // LOS TRES NUMEROS SEPARADOS, y no solo el total. "Me debes 91" no
        // dice de dónde sale; "70 del espejo + 21 míos = 91" es el trato
        // entero en un renglón, y es lo que hace que aceptar sea una decisión
        // informada en vez de un botón.
        Label(root, -40f, 12, FontStyle.Normal, Ink,
            "Yo pago tu espejo, pedazo por pedazo, y vuelves a ver bien. "
            + "Pero no te lo regalo: me devuelves lo que puse más un 30% "
            + "por el favor.\n\nY te lo cobro despacio: de cada 3 monedas "
            + "que recojas, 1 es mía.");

        Label(root, -132f, 13, FontStyle.Bold, Gold,
            "Espejo " + repairPrice + " + mi parte " + (offeredAmount - repairPrice)
            + " = me debes " + offeredAmount);

        BuildButton(root, new Vector2(-104f, 20f), "ACEPTO",
            new Color(0.18f, 0.34f, 0.20f, 0.96f), Accept);

        BuildButton(root, new Vector2(104f, 20f), "ME LAS ARREGLO",
            new Color(0.30f, 0.17f, 0.15f, 0.96f), Close);
    }

    private static void BuildPortrait(RectTransform parent)
    {
        GameObject obj = new GameObject("Gato", typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(10f, -10f);
        rect.sizeDelta = new Vector2(PortraitSize, PortraitSize);

        Image art = obj.AddComponent<Image>();
        art.sprite = CatSpriteFactory.PlayerCat;
        art.preserveAspect = true;
        art.raycastTarget = false;
    }

    private void Accept()
    {
        // EL ORDEN IMPORTA: primero se abre la deuda y después se repara. Al
        // revés, `PriceToFixEverything` ya daría cero y se prestaría nada.
        //
        // Y la deuda arranca en CERO: lo pactado ya está cerrado, pero el
        // Gato todavía no puso una sola moneda. Las va a ir poniendo a la
        // vista, y el contador va a subir con cada una (ver `MirrorDebt` y
        // `CatMirrorRepair`).
        MirrorDebt.Open(offeredAmount);
        MirrorDebtHud.Ensure();

        CatMirrorRepair.Arm();

        Close();
    }

    private void Close()
    {
        if (open == this) open = null;

        Destroy(gameObject);
    }

    // ================================================== piezas

    private static Text Label(RectTransform parent, float y, int size,
        FontStyle style, Color color, string text)
    {
        GameObject obj = new GameObject("Texto", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(TextInset, 0f);
        rect.offsetMax = new Vector2(-16f, 0f);
        rect.anchoredPosition = new Vector2((TextInset - 16f) * 0.5f, y);
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, 76f);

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
