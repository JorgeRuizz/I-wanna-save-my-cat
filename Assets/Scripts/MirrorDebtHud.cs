using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El contador de la deuda con el Gato, y las monedas que vuelan a pagarla.
///
/// ====================== SOLO EXISTE MIENTRAS DEBAS ======================
///
/// Aparece al aceptar el préstamo y se va solo al terminar de pagarlo. Un
/// contador en cero permanente sería un recordatorio de algo que ya no pasa,
/// y este HUD compite por el mismo rincón que el resto.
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
    private static readonly Color Backdrop = new Color(0.10f, 0.07f, 0.04f, 0.92f);

    private const float FlightSeconds = 0.55f;

    private RectTransform bar;
    private RectTransform counterIcon;
    private Text label;
    private Image fill;

    /// <summary>Lo arma la primera moneda o el propio préstamo, lo que pase
    /// antes.</summary>
    public static MirrorDebtHud Ensure()
    {
        if (instance != null) return instance;

        Canvas canvas = TopmostCanvas.Get("CanvasDeudaDelGato",
            TopmostCanvas.Order.RepairHud, false);
        if (canvas == null) return null;

        GameObject obj = new GameObject("DeudaDelGato", typeof(RectTransform));
        obj.transform.SetParent(canvas.transform, false);

        instance = obj.AddComponent<MirrorDebtHud>();
        instance.Build((RectTransform)obj.transform);

        MirrorDebt.OnChanged -= instance.Refresh;
        MirrorDebt.OnChanged += instance.Refresh;

        instance.Refresh();

        return instance;
    }

    private void Build(RectTransform root)
    {
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0f);
        root.pivot = new Vector2(0.5f, 0f);
        root.anchoredPosition = new Vector2(0f, 14f);
        root.sizeDelta = new Vector2(190f, 24f);

        bar = root;

        Image background = root.gameObject.AddComponent<Image>();
        background.color = Backdrop;
        background.raycastTarget = false;

        Outline border = root.gameObject.AddComponent<Outline>();
        border.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.6f);
        border.effectDistance = new Vector2(1f, -1f);

        // La barra de lo pagado, detrás del texto: se ve avanzar aunque el
        // número todavía no haya cambiado de decena.
        GameObject fillObject = new GameObject("Pagado",
            typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(root, false);

        RectTransform fillRect = (RectTransform)fillObject.transform;
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.pivot = new Vector2(0f, 0.5f);
        fillRect.offsetMin = new Vector2(2f, 2f);
        fillRect.offsetMax = new Vector2(2f, -2f);

        fill = fillObject.GetComponent<Image>();
        fill.color = new Color(Gold.r, Gold.g, Gold.b, 0.22f);
        fill.raycastTarget = false;

        // El destino del vuelo: la moneda del contador.
        GameObject iconObject = new GameObject("Moneda",
            typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(root, false);

        counterIcon = (RectTransform)iconObject.transform;
        counterIcon.anchorMin = counterIcon.anchorMax = new Vector2(0f, 0.5f);
        counterIcon.pivot = new Vector2(0f, 0.5f);
        counterIcon.anchoredPosition = new Vector2(7f, 0f);
        counterIcon.sizeDelta = new Vector2(14f, 14f);

        Image coin = iconObject.GetComponent<Image>();
        coin.sprite = QuickShopIconFactory.Coin(16, Gold);
        coin.raycastTarget = false;

        GameObject labelObject = new GameObject("Texto", typeof(RectTransform));
        labelObject.transform.SetParent(root, false);

        RectTransform labelRect = (RectTransform)labelObject.transform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(26f, 0f);
        labelRect.offsetMax = new Vector2(-6f, 0f);

        label = labelObject.AddComponent<Text>();
        label.font = UiFont.Pixel;
        label.fontSize = 12;
        label.alignment = TextAnchor.MiddleLeft;
        label.color = Gold;
        label.raycastTarget = false;
    }

    private void Refresh()
    {
        if (label == null) return;

        bool owing = MirrorDebt.IsActive;

        if (bar != null && bar.gameObject.activeSelf != owing)
            bar.gameObject.SetActive(owing);

        if (!owing) return;

        label.text = "DEUDA CON EL GATO · " + MirrorDebt.Remaining;

        if (fill == null || MirrorDebt.Total <= 0) return;

        float paid = 1f - MirrorDebt.Remaining / (float)MirrorDebt.Total;
        fill.rectTransform.sizeDelta = new Vector2(
            (bar.sizeDelta.x - 4f) * Mathf.Clamp01(paid), 0f);
    }

    /// <summary>Manda una moneda volando desde `fromWorld` al contador.
    /// Al llegar descuenta.</summary>
    public static void SendCoin(Vector3 fromWorld)
    {
        MirrorDebtHud hud = Ensure();
        if (hud == null) return;

        hud.StartCoroutine(hud.FlyRoutine(fromWorld));
    }

    private System.Collections.IEnumerator FlyRoutine(Vector3 fromWorld)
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

        RectTransform rect = (RectTransform)obj.transform;
        rect.sizeDelta = new Vector2(16f, 16f);

        Image art = obj.GetComponent<Image>();
        art.sprite = QuickShopIconFactory.Coin(16, Gold);
        art.raycastTarget = false;

        TopmostCanvas.PlaceAtWorld(rect, canvas, fromWorld);
        Vector2 start = rect.anchoredPosition;

        float elapsed = 0f;

        while (elapsed < FlightSeconds)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / FlightSeconds);

            // ARRANCA LENTA Y SE ACELERA, como un imán: una moneda a
            // velocidad pareja se lee como que la arrastran con una cuerda,
            // y lo que se quiere contar es que la DEUDA tira de ella.
            float pull = t * t;

            Vector2 target = counterIcon.TransformPoint(Vector2.zero);
            target = canvas.transform.InverseTransformPoint(target);

            rect.anchoredPosition = Vector2.Lerp(start, target, pull);
            rect.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, pull);

            yield return null;
        }

        Destroy(obj);

        MirrorDebt.Settle();

        // Un destello en el contador al cobrar: sin eso la moneda llega y
        // desaparece sin que nada acuse recibo.
        ArcaneAura.RingBurstUi(counterIcon, 7, Gold, 34f);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;

        MirrorDebt.OnChanged -= Refresh;
    }
}
