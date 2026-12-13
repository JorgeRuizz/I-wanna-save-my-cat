using UnityEngine;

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
/// sacando. Un amigo que te presta siempre no te está ayudando.
///
/// ====================== HABLA POR LA BARRA DE SIEMPRE ======================
///
/// Esto era un panel aparte: su propio fondo, su propio marco dorado, sus
/// propios botones. Dos problemas, y el segundo es el de fondo.
///
/// El primero: salía vacío. El segundo, el que importa — era OTRA ventana en
/// un juego que ya tiene una barra para que alguien te hable. Pedido:
/// "quiero que el diseño sea el mismo que las ventanas de diálogo que salen
/// al principio del nivel (...) un diálogo del centro de energía con su
/// sprite".
///
/// Así que ahora usa `CatDialogue`, la misma barra con la que el Centro
/// explica el nivel: mismo retrato, mismo nombre arriba, misma máquina de
/// escribir. Lo único que hizo falta agregarle fue la pregunta (ver
/// `CatDialogue.Ask`), y eso le sirve a cualquiera que mañana necesite
/// ofrecer algo.
/// </summary>
public static class CatDebtOffer
{
    /// <summary>Cómo se llama el que habla. El mismo gato que te revive, no
    /// uno de los gatitos del mapa: por eso "tu".</summary>
    private const string Speaker = "Tu gato";

    /// <summary>Muestra lo que corresponda. Devuelve true si se mostró algo:
    /// el que llama usa eso para no dar además el consejo seco de reiniciar
    /// cuando ya hubo oferta.</summary>
    public static bool TryOffer()
    {
        if (!MirrorShatterEffect.Active) return false;

        int price = MirrorShatterEffect.PriceToFixEverything();
        if (price <= 0) return false;

        // Y TAMPOCO SE OFRECE MIENTRAS EL GATO ESTA REPARANDO. Entre aceptar
        // y que termine el último pedazo pasa un rato en que la deuda vale
        // cero: sin esto, morir en ese hueco abriría un segundo préstamo.
        if (CatMirrorRepair.Busy) return false;

        // Ni encima de otra pregunta: la barra es una sola.
        if (CatDialogue.IsAsking) return true;

        if (MirrorDebt.IsActive)
        {
            CatDialogue.Show(Speaker, CatSpriteFactory.PlayerCat,
                "Todavía me estás pagando el espejo anterior. No te voy a "
                + "prestar otra vez: deber sobre deber no te saca del pozo, "
                + "te hunde más hondo. Esta vez lo mejor es empezar de nuevo.",
                null);

            return true;
        }

        int agreed = MirrorDebt.AgreedFor(price);

        // LOS TRES NUMEROS SEPARADOS, y no solo el total. "Me debes 41" no
        // dice de dónde sale; el trato entero en un renglón es lo que hace
        // que aceptar sea una decisión informada en vez de un botón.
        CatDialogue.Ask(Speaker, CatSpriteFactory.PlayerCat,
            "Yo pago tu espejo, pedazo por pedazo, y vuelves a ver bien. Pero "
            + "no te lo regalo: me devuelves lo que puse más un 30% por el "
            + "favor, y te lo cobro despacio — de cada 3 monedas que recojas, "
            + "1 es mía.\nEspejo " + price + " + mi parte " + (agreed - price)
            + " = me debes " + agreed + ".",
            new[] { "Acepto. Páganlo tú.", "Me las arreglo solo." },
            Chosen);

        return true;
    }

    private static void Chosen(int option)
    {
        if (option != 0) return;

        // EL ORDEN IMPORTA: primero se abre la deuda y después se repara. Al
        // revés, `PriceToFixEverything` ya daría cero y se prestaría nada.
        //
        // Y SE VUELVE A PREGUNTAR EL PRECIO, no se guarda el de la oferta: el
        // cuadro pausa el juego, pero entre que aparece y que se contesta
        // puede haber pasado un reintento entero si el jugador lo dejó
        // esperando detrás del menú.
        int price = MirrorShatterEffect.PriceToFixEverything();
        if (price <= 0) return;

        // La deuda arranca en CERO: lo pactado ya está cerrado, pero el Gato
        // todavía no puso una sola moneda. Las va a ir poniendo a la vista, y
        // el contador va a subir con cada una (ver `MirrorDebt` y
        // `CatMirrorRepair`).
        MirrorDebt.Open(MirrorDebt.AgreedFor(price));
        MirrorDebtHud.Ensure();

        CatMirrorRepair.Arm();
    }
}
