using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El contador de la deuda con el Gato, y las monedas que vuelan a pagarla.
///
/// ====================== AL LADO DEL BANCO, Y EN ROJO ======================
///
/// Pedido: "este contador de deuda deberá salir a un lado del contador de
/// monedas que hay en el banco con el mismo diseño pero en vez del sprite
/// del mundo será el sprite del gato y el número que salga debe salir en
/// negativo y color rojo".
///
/// Antes era una barra ancha abajo al medio, con su propia forma y su propio
/// color. Y eso era lo que estaba mal: un contador que no se parece a ningún
/// otro contador hay que aprenderlo. Puesto al lado del banco, con su misma
/// placa y su mismo alto, se entiende sin leer nada — ahí está lo que tienes
/// y acá lo que debes.
///
/// EL SIGNO HACE LA MITAD DEL TRABAJO. "-91" junto a un "120" se lee como una
/// resta pendiente; "91" a secas se leería como una segunda bolsa de
/// monedas. El rojo remata lo mismo, y los dos juntos son la única
/// explicación que este contador necesita.
///
/// ====================== SOLO EXISTE MIENTRAS DEBAS ======================
///
/// Aparece al aceptar el préstamo y se va al terminar de pagarlo. Un
/// contador en cero permanente sería un recordatorio de algo que ya no pasa,
/// y este rincón lo comparten tres.
///
/// Y no se va callado: estalla en confeti de gato, se pone en verde y recién
/// ahí se desvanece (ver `Celebrate`). Pedido textual — "así player se da
/// cuenta con un buen feeling que ya pagó su deuda". Es lo único que el
/// jugador se gana del préstamo, y pasa en el rincón más chico de la
/// pantalla: sin la fiesta, pagar la última moneda sería el número
/// desapareciendo.
///
/// ====================== LA MONEDA SE VE IRSE ======================
///
/// Y es lo único que explica la regla sin texto. El jugador recoge tres
/// monedas, se le suman dos, y la tercera sale volando de él hacia el
/// contador, que baja justo cuando llega. Sin ese vuelo, lo que vería es
/// que a veces una moneda no cuenta — que se lee como un bug, no como un
/// pago.
///
/// POR ESO SE DESCUENTA AL LLEGAR y no al recogerla (ver
/// `MirrorDebt.Settle`): si el número bajara al instante, la moneda volaría
/// hacia un contador que ya se movió y el vuelo sería decorado.
/// </summary>
public class MirrorDebtHud : MonoBehaviour
{
    private static MirrorDebtHud instance;

    private static readonly Color Gold = new Color(1f, 0.82f, 0.32f);

    /// <summary>El rojo de lo que se debe. El mismo de la vida perdida, que
    /// es el rojo que este juego ya usa para "esto te falta".</summary>
    private static readonly Color Due = new Color(1f, 0.38f, 0.36f);

    /// <summary>Y el verde del cero. Se ve un segundo y medio y es el único
    /// momento en que este contador da una buena noticia.</summary>
    private static readonly Color Clear = new Color(0.44f, 0.95f, 0.5f);

    private const float FlightSeconds = 0.55f;
    private const float CelebrationSeconds = 1.6f;

    private RectTransform rect;
    private RectTransform counterIcon;
    private Text label;
    private Image plate;
    private int shown = int.MinValue;
    private bool celebrating;

    /// <summary>Lo arma la primera moneda o el propio préstamo, lo que pase
    /// antes.</summary>
    public static MirrorDebtHud Ensure()
    {
        if (instance != null) return instance;

        // EL MISMO CANVAS QUE EL BANCO. Es lo que hace que "al lado" sea al
        // lado de verdad: en otro Canvas, con otra resolución de referencia,
        // los mismos números dan otra posición y otro tamaño.
        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null) return null;

        GameObject obj = new GameObject("DeudaDelGatoHud", typeof(RectTransform));
        obj.transform.SetParent(canvasObj.transform, false);

        instance = obj.AddComponent<MirrorDebtHud>();
        instance.Build(obj);

        MirrorDebt.OnChanged -= instance.Refresh;
        MirrorDebt.OnChanged += instance.Refresh;

        MirrorDebt.OnPaidOff -= instance.OnPaidOff;
        MirrorDebt.OnPaidOff += instance.OnPaidOff;

        instance.Refresh();

        return instance;
    }

    private void Build(GameObject host)
    {
        rect = host.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);

        // Ranura 1: la 0 es el banco (ver `EnergyCenterBankHud.SlotOffsetX`).
        rect.anchoredPosition = new Vector2(EnergyCenterBankHud.SlotOffsetX(1),
            EnergyCenterBankHud.BottomMargin);
        rect.sizeDelta = new Vector2(EnergyCenterBankHud.Width,
            EnergyCenterBankHud.Height);

        plate = host.AddComponent<Image>();
        plate.color = new Color(0.13f, 0.06f, 0.07f, 0.72f);

        GameObject iconObj = new GameObject("Gato", typeof(RectTransform));
        iconObj.transform.SetParent(host.transform, false);

        counterIcon = iconObj.GetComponent<RectTransform>();
        counterIcon.anchorMin = new Vector2(0f, 0.5f);
        counterIcon.anchorMax = new Vector2(0f, 0.5f);
        counterIcon.pivot = new Vector2(0f, 0.5f);
        counterIcon.anchoredPosition = new Vector2(3f, 0f);
        counterIcon.sizeDelta = new Vector2(22f, 22f);

        Image icon = iconObj.AddComponent<Image>();
        icon.sprite = CatSpriteFactory.PlayerCat;
        icon.raycastTarget = false;
        icon.preserveAspect = true;

        GameObject labelObj = new GameObject("Deuda", typeof(RectTransform));
        labelObj.transform.SetParent(host.transform, false);

        RectTransform labelRect = labelObj.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(27f, 0f);
        labelRect.offsetMax = new Vector2(-4f, 0f);

        label = labelObj.AddComponent<Text>();
        label.font = UiFont.Pixel;
        label.fontSize = 15;
        label.fontStyle = FontStyle.Bold;
        label.color = Due;
        label.alignment = TextAnchor.MiddleLeft;
        label.raycastTarget = false;

        HoverTip.Attach(host,
            "Lo que le debes al gato por tu espejo. Se paga solo: de cada 3 "
            + "monedas que recojas, 1 es suya.", 280f, true);

        UiAboveWorld.Ensure();
    }

    private void Refresh()
    {
        if (label == null || celebrating) return;

        bool owing = MirrorDebt.IsActive;

        if (gameObject.activeSelf != owing) gameObject.SetActive(owing);
        if (!owing) return;

        int remaining = MirrorDebt.Remaining;
        if (remaining == shown) return;

        shown = remaining;
        label.color = Due;
        label.text = "-" + remaining;
    }

    private void OnPaidOff()
    {
        if (celebrating || !gameObject.activeInHierarchy) return;

        StartCoroutine(Celebrate());
    }

    /// <summary>La última moneda: confeti, el cero en verde y recién después
    /// desaparecer.
    ///
    /// EL CONFETI ES EL DEL GATO RESCATADO (`CatRainOverlay`), el mismo que
    /// cae al liberar al gatito atrapado. No es economía de código: es que
    /// las dos cosas son lo mismo visto de los dos lados — una vez lo
    /// ayudaste vos a él y esta vez te ayudó él a vos, y el juego lo festeja
    /// igual.</summary>
    private IEnumerator Celebrate()
    {
        celebrating = true;

        if (label != null)
        {
            label.color = Clear;
            label.text = "$0";
        }

        CatRainOverlay rain = CatRainOverlay.Ensure();
        if (rain != null) rain.StartRain();

        if (rect != null) ArcaneAura.RingBurstUi(rect, 16, Clear, 46f);

        // El brinco del cero: crece y vuelve. Sin esto, el cambio de color es
        // lo único que pasa y se pierde entre el confeti.
        for (float elapsed = 0f; elapsed < 0.35f; elapsed += Time.unscaledDeltaTime)
        {
            float t = elapsed / 0.35f;
            float pop = t < 0.5f ? Mathf.Lerp(1f, 1.35f, t * 2f)
                                 : Mathf.Lerp(1.35f, 1f, (t - 0.5f) * 2f);

            if (rect != null) rect.localScale = Vector3.one * pop;
            yield return null;
        }

        if (rect != null) rect.localScale = Vector3.one;

        yield return WaitUnscaled(CelebrationSeconds);

        // Y se desvanece. El contador se va, no se apaga: apagarse de golpe
        // dejaría al jugador preguntándose si lo vio.
        for (float elapsed = 0f; elapsed < 0.6f; elapsed += Time.unscaledDeltaTime)
        {
            float alpha = 1f - elapsed / 0.6f;

            if (plate != null) plate.color = Fade(plate.color, alpha);
            if (label != null) label.color = Fade(Clear, alpha);

            Image icon = counterIcon != null ? counterIcon.GetComponent<Image>() : null;
            if (icon != null) icon.color = Fade(Color.white, alpha);

            yield return null;
        }

        celebrating = false;
        shown = int.MinValue;

        Destroy(gameObject);
    }

    private static Color Fade(Color color, float alpha)
    {
        return new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));
    }

    private static IEnumerator WaitUnscaled(float seconds)
    {
        for (float elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
            yield return null;
    }

    /// <summary>Manda una moneda volando desde `fromWorld` al contador.
    /// Al llegar descuenta.</summary>
    public static void SendCoin(Vector3 fromWorld)
    {
        MirrorDebtHud hud = Ensure();
        if (hud == null) return;

        hud.StartCoroutine(hud.FlyRoutine(fromWorld));
    }

    private IEnumerator FlyRoutine(Vector3 fromWorld)
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null || counterIcon == null)
        {
            MirrorDebt.Settle();
            yield break;
        }

        GameObject obj = new GameObject("MonedaDeDeuda",
            typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(canvas.transform, false);

        RectTransform coinRect = (RectTransform)obj.transform;
        coinRect.anchorMin = coinRect.anchorMax = new Vector2(0.5f, 0.5f);
        coinRect.pivot = new Vector2(0.5f, 0.5f);
        coinRect.sizeDelta = new Vector2(16f, 16f);

        Image art = obj.GetComponent<Image>();
        art.sprite = QuickShopIconFactory.Coin(16, Gold);
        art.raycastTarget = false;

        Vector2 start = CanvasPoint(canvas, fromWorld);
        coinRect.anchoredPosition = start;

        float elapsed = 0f;

        while (elapsed < FlightSeconds)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / FlightSeconds);

            // ARRANCA LENTA Y SE ACELERA, como un imán: una moneda a
            // velocidad pareja se lee como que la arrastran con una cuerda,
            // y lo que se quiere contar es que la DEUDA tira de ella.
            float pull = t * t;

            Vector2 target = CanvasPoint(canvas, counterIcon.position);

            coinRect.anchoredPosition = Vector2.Lerp(start, target, pull);
            coinRect.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, pull);

            yield return null;
        }

        Destroy(obj);

        MirrorDebt.Settle();

        // Un destello en el contador al cobrar: sin eso la moneda llega y
        // desaparece sin que nada acuse recibo.
        if (!celebrating) ArcaneAura.RingBurstUi(counterIcon, 7, Gold, 34f);
    }

    /// <summary>Un punto del mundo (o de otra parte de la interfaz) en
    /// coordenadas de este Canvas.
    ///
    /// PREGUNTA EL MODO DEL CANVAS en vez de pasar `null` siempre. El Canvas
    /// del juego está en Screen Space - CAMERA, y ahí `null` como cámara
    /// devuelve una posición que no es la que se ve: la moneda salía volando
    /// desde un punto cualquiera. En Overlay, en cambio, `null` es lo que
    /// Unity pide.</summary>
    private static Vector2 CanvasPoint(Canvas canvas, Vector3 world)
    {
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : canvas.worldCamera;

        Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, world);

        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)canvas.transform, screen, camera, out local);

        return local;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;

        MirrorDebt.OnChanged -= Refresh;
        MirrorDebt.OnPaidOff -= OnPaidOff;
    }
}
