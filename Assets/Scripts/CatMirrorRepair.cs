using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El Gato reparando el espejo que te prestó: camina hasta cada pedazo y lo
/// clickea, uno por uno, delante tuyo.
///
/// ====================== POR QUE NO SE ARREGLA SOLO ======================
///
/// Antes sí: aceptabas y el cristal desaparecía en el mismo cuadro, de una
/// sola llamada. Funcionaba y no contaba nada. Lo que el jugador veía era un
/// botón que borra un problema, y un botón que borra un problema se siente
/// gratis por mucho que después le cobren.
///
/// Pedido: "el gato procede a reparar el espejo, con animación del gato
/// caminando hacia cada pieza del espejo roto y posicionándose en el medio
/// donde está el botón para reparar y como si player hiciera clic el gato
/// debe hacer lo mismo: si espejo tiene 5 clics pendientes se deben ver los
/// clics de 1 en 1 llenándose; no todos de golpe".
///
/// Y ese "de 1 en 1" es toda la idea. El jugador ya sabe lo que cuesta cada
/// pedazo porque lo pagó así: un clic, un pip. Ver al Gato hacer exactamente
/// lo mismo —el mismo recorrido, los mismos pips, el mismo destello— es lo
/// que convierte el préstamo en trabajo ajeno. La deuda que sube en el
/// contador mientras tanto es la factura de ese trabajo, hecha a la vista.
///
/// ====================== POR QUE ESPERA A QUE HAYA JUEGO ======================
///
/// La oferta sale sobre el menú de Game Over, que está abierto y tapa la
/// pantalla entera: ahí el espejo roto no se ve, así que reparar en ese
/// momento sería reparar a oscuras. El Gato se queda esperando (`armed`) y
/// empieza cuando el jugador vuelve al juego, que es el primer cuadro en que
/// hay un espejo que mirar.
///
/// ====================== VA POR EL MISMO CAMINO QUE UN CLIC ======================
///
/// `MirrorShardBlockers.PayAsCat` es el clic del jugador menos el cobro.
/// Mismo destello, mismos pips, mismo final del último pedazo. Si fueran dos
/// rutinas distintas, la reparación del Gato se vería parecida a la de uno
/// —que es peor que verse distinta, porque el parecido se nota y no se
/// explica—.
/// </summary>
public class CatMirrorRepair : MonoBehaviour
{
    /// <summary>A qué velocidad camina, en píxeles de Canvas por segundo.
    ///
    /// Rápido para un paseo y lento para un salto: tiene que verse que SE
    /// MUEVE entre pedazo y pedazo —si teletransportara, los clics se leerían
    /// como que se arreglan solos— sin que arreglar veinte pedazos se vuelva
    /// una cinemática.</summary>
    private const float WalkSpeed = 520f;

    /// <summary>Lo que espera entre clic y clic.
    ///
    /// Es el único número que decide si "de a uno" se ve. Por debajo de dos
    /// décimas los pips se encienden casi juntos y vuelve a parecer que el
    /// pedazo se arregló de un saque.</summary>
    private const float ClickInterval = 0.26f;

    /// <summary>Lo que se acomoda al llegar, antes del primer clic. Un gato
    /// que llega y aprieta en el mismo cuadro no llegó: apareció.</summary>
    private const float SettleSeconds = 0.22f;

    private const float CatSize = 46f;

    private static CatMirrorRepair live;
    private static bool armed;

    /// <summary>Si el Gato está esperando para reparar o ya reparando.</summary>
    public static bool Busy => armed || (live != null && live.working);

    /// <summary>El que CAMINA. Solo se le toca la posición.</summary>
    private RectTransform cat;

    /// <summary>El dibujo, colgado del anterior. Solo se le toca la escala.
    ///
    /// SON DOS OBJETOS Y NO UNO, y hace falta: el paso le da vuelta el sprite
    /// según hacia dónde va (escala -1 en X) y el zarpazo lo achata (escala
    /// en Y). En un solo objeto, cada uno de los dos le pisaría la escala al
    /// otro — el gato quedaba mirando al revés después del primer clic.</summary>
    private RectTransform body;

    private Image art;
    private bool working;

    /// <summary>El jugador aceptó. El Gato empieza cuando haya juego.</summary>
    public static void Arm()
    {
        armed = true;

        if (live != null) return;

        GameObject obj = new GameObject("GatoReparando");
        live = obj.AddComponent<CatMirrorRepair>();
    }

    private void Update()
    {
        if (!armed || working) return;

        // EL JUEGO TIENE QUE ESTAR CORRIENDO Y A LA VISTA. Con el menú
        // abierto el espejo está tapado; en pausa, el paseo no avanzaría.
        if (Time.timeScale <= 0.01f || FullScreenPanels.AnyOpen) return;

        if (MirrorShatterEffect.Grid == null)
        {
            // Alguien lo reparó primero —o se empezó una partida nueva—. El
            // Gato no puso una sola moneda, así que no hay deuda: cerrarla
            // acá es además lo que lo deja volver a ofrecer ayuda la próxima
            // vez (ver `MirrorDebt.AccrueFee`).
            armed = false;
            MirrorDebt.AccrueFee();
            Destroy(gameObject);
            return;
        }

        armed = false;
        working = true;

        StartCoroutine(RepairRoutine());
    }

    private IEnumerator RepairRoutine()
    {
        // Los carteles de cada pedazo solo se ven en modo reparación, y son
        // los pips: sin esto el Gato clickearía pedazos que no muestran lo
        // que va llenando.
        MirrorRepairHud.SetRepairMode(true);
        MirrorShardBlockers.EnsureBuilt();

        if (!BuildCat()) yield break;

        while (true)
        {
            int index = MirrorShardBlockers.NearestPending(cat.position);
            if (index < 0) break;

            RectTransform target = MirrorShardBlockers.BadgeAt(index);
            if (target == null) break;

            yield return WalkTo(target.position);
            yield return Wait(SettleSeconds);

            // SE VUELVE A PREGUNTAR CUAL FALTA EN CADA CLIC. El jugador puede
            // estar pagando pedazos con sus propias monedas mientras el Gato
            // trabaja, así que el que estaba roto al llegar puede no estarlo
            // al apretar.
            while (MirrorShardBlockers.PayAsCat(index))
            {
                MirrorDebt.Accrue(1);
                yield return Tap();
                yield return Wait(ClickInterval);

                if (MirrorShatterEffect.Grid == null) break;
            }

            if (MirrorShatterEffect.Grid == null) break;
        }

        // La comisión, de un saque y al final: el trabajo se paga mientras se
        // hace y el favor se cobra cuando ya está hecho.
        MirrorDebt.AccrueFee();

        yield return Farewell();

        working = false;
        live = null;
        Destroy(gameObject);
    }

    // ================================================================= el gato

    private bool BuildCat()
    {
        // En el MISMO Canvas que los pedazos, y creado después: adentro de un
        // Canvas manda el orden de hermanos, así que el Gato queda por encima
        // del cristal sin necesitar un Canvas propio — y sobre todo comparte
        // sistema de coordenadas con los pedazos, que es lo que hace que
        // caminar hacia uno sea una resta y no una conversión.
        Canvas canvas = TopmostCanvas.Get("CanvasPedazosEspejo",
            TopmostCanvas.Order.Shards, true);
        if (canvas == null) return false;

        GameObject obj = new GameObject("GatoDelEspejo", typeof(RectTransform));
        obj.transform.SetParent(canvas.transform, false);
        obj.transform.SetAsLastSibling();

        cat = (RectTransform)obj.transform;
        cat.anchorMin = cat.anchorMax = new Vector2(0.5f, 0.5f);
        cat.pivot = new Vector2(0.5f, 0.5f);
        cat.sizeDelta = new Vector2(CatSize, CatSize);

        GameObject bodyObject = new GameObject("Cuerpo",
            typeof(RectTransform), typeof(Image));
        bodyObject.transform.SetParent(cat, false);

        body = (RectTransform)bodyObject.transform;
        body.anchorMin = Vector2.zero;
        body.anchorMax = Vector2.one;
        body.offsetMin = Vector2.zero;
        body.offsetMax = Vector2.zero;

        art = bodyObject.GetComponent<Image>();
        art.sprite = CatSpriteFactory.PlayerCat;
        art.preserveAspect = true;
        art.raycastTarget = false;

        // Entra por el costado, a la altura del medio: aparecer en el centro
        // de la pantalla sería aparecer, y lo que se quiere contar es que
        // vino.
        RectTransform canvasRect = (RectTransform)canvas.transform;
        cat.anchoredPosition = new Vector2(-canvasRect.rect.width * 0.5f - CatSize, 0f);

        return true;
    }

    private IEnumerator WalkTo(Vector3 destination)
    {
        Vector3 origin = cat.position;
        float distance = Vector3.Distance(origin, destination);
        if (distance < 1f) yield break;

        // Mira hacia donde camina. En el cuerpo y no en la raíz: la raíz la
        // achata el zarpazo.
        if (body != null)
            body.localScale = new Vector3(destination.x < origin.x ? -1f : 1f, 1f, 1f);

        float duration = distance / WalkSpeed;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            cat.position = Vector3.Lerp(origin, destination, t);

            // El trotecito: sin esto se desliza, y un gato que se desliza se
            // lee como un sprite arrastrado por el ratón.
            float hop = Mathf.Abs(Mathf.Sin(elapsed * 11f)) * 5f;
            cat.anchoredPosition += new Vector2(0f, hop);

            yield return null;
        }

        cat.position = destination;
    }

    /// <summary>El zarpazo: se agacha y vuelve. Es lo que hace que el pip que
    /// se enciende tenga una causa visible.</summary>
    private IEnumerator Tap()
    {
        const float Half = 0.07f;

        for (float elapsed = 0f; elapsed < Half * 2f; elapsed += Time.deltaTime)
        {
            float t = elapsed / Half;
            float squash = t <= 1f ? Mathf.Lerp(1f, 0.78f, t) : Mathf.Lerp(0.78f, 1f, t - 1f);

            cat.localScale = new Vector3(1f, squash, 1f);
            yield return null;
        }

        cat.localScale = Vector3.one;
        MirrorShardFxTap();
    }

    /// <summary>Un destello dorado en la pata al apretar: es lo que ata el
    /// zarpazo al pip que se acaba de encender.</summary>
    private void MirrorShardFxTap()
    {
        if (cat != null) ArcaneAura.RingBurstUi(cat, 4, new Color(1f, 0.86f, 0.35f), 22f);
    }

    /// <summary>Se va: un saltito y se desvanece. Que no desaparezca de golpe
    /// es lo que le pone punto final al trabajo.</summary>
    private IEnumerator Farewell()
    {
        const float Seconds = 0.8f;

        Vector3 origin = cat.position;

        for (float elapsed = 0f; elapsed < Seconds; elapsed += Time.deltaTime)
        {
            float t = Mathf.Clamp01(elapsed / Seconds);

            cat.position = origin + Vector3.up * (t * 46f);

            if (art != null)
            {
                Color color = art.color;
                color.a = 1f - t;
                art.color = color;
            }

            yield return null;
        }

        if (cat != null) Destroy(cat.gameObject);
    }

    private IEnumerator Wait(float seconds)
    {
        for (float elapsed = 0f; elapsed < seconds; elapsed += Time.deltaTime)
            yield return null;
    }
}
