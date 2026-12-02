using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El destello de la moneda al caer sobre un pedazo.
///
/// ====================== CADA CLIC TIENE QUE ACUSAR RECIBO ======================
///
/// Un clic paga UNA moneda de un pedazo que puede costar cinco, así que el
/// cambio que produce —un escalón menos de desenfoque y de corrimiento— es
/// chico a propósito. Sin algo que confirme el golpe, el jugador que paga la
/// primera de cinco cree que no pasó nada y deja de clickear.
///
/// Por eso el destello es inmediato y claro aunque el arreglo sea gradual:
/// uno dice "te escuché", el otro dice "falta". Son dos mensajes distintos y
/// los dos hacen falta.
/// </summary>
public class MirrorShardFx : MonoBehaviour
{
    private const float Seconds = 0.3f;

    private static readonly Color Gold = new Color(1f, 0.88f, 0.4f);

    /// <summary>Un resplandor dorado sobre el pedazo que se acaba de pagar.</summary>
    public static void Spark(int index, MirrorShardGrid grid)
    {
        if (grid == null || index < 0 || index >= grid.Count) return;

        GameObject canvasObject = GameObject.Find("Canvas");
        if (canvasObject == null) return;

        int column = index % grid.Columns;
        int row = index / grid.Columns;

        GameObject obj = new GameObject("DestelloDePago",
            typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(canvasObject.transform, false);
        obj.transform.SetAsLastSibling();

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(column / (float)grid.Columns,
            row / (float)grid.Rows);
        rect.anchorMax = new Vector2((column + 1) / (float)grid.Columns,
            (row + 1) / (float)grid.Rows);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = obj.GetComponent<Image>();
        image.color = Gold;
        image.raycastTarget = false;

        obj.AddComponent<MirrorShardFx>().image = image;
    }

    private Image image;
    private float left = Seconds;

    private void Update()
    {
        // Sin escala de tiempo: el jugador puede estar reparando en pausa.
        left -= Time.unscaledDeltaTime;

        float t = Mathf.Clamp01(left / Seconds);

        if (image != null)
        {
            Color tint = Gold;

            // Arranca tenue igual: un destello a opacidad plena taparía el
            // juego de golpe, y lo que se busca es un brillo, no un flash.
            tint.a = t * t * 0.32f;
            image.color = tint;
        }

        if (left <= 0f) Destroy(gameObject);
    }
}
