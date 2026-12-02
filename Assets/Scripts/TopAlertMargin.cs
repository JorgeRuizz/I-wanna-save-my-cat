using UnityEngine;

/// <summary>Mantiene un cartel por debajo del margen reservado arriba.
///
/// ====================== EL PEDIDO ======================
///
/// "Al estar el espejo roto, cuidar que ninguna alerta de mensaje se muestre a
/// la altura del gui para reparar; aunque sean alertas de fondo se miran feas
/// encimadas. Siempre en espejo roto reservar un margen arriba a todas las
/// alertas. Aunque esas partes del espejo ya estén reparadas, este margen debe
/// permanecer porque siempre está el gui de reparación que tapa."
///
/// ====================== QUE FALTABA ======================
///
/// El margen YA EXISTIA: `BannerStack.ExtraDrop`, que el HUD del espejo
/// escribe mientras vive. Pero solo lo respetaban los avisos que piden carril
/// en `BannerStack`, que son dos: el de habilidad desbloqueada y la carta de
/// maldición. Todos los demás —y son muchos— se colocan con el
/// `anchoredPosition` que cada uno le pasa a `ScreenBannerFactory.Build`, y
/// ese número está escrito a mano en cada archivo.
///
/// Esto se le pega a TODOS los carteles de la fábrica, así que el margen pasa
/// a valer para todos sin tocar un solo llamador.
///
/// ====================== NO EMPUJA, TOPEA ======================
///
/// No suma el margen a la posición de cada cartel: lo usa como TECHO. Un
/// cartel que ya sale a media pantalla no se mueve —no estaba encimado con
/// nada— y uno pegado arriba baja exactamente hasta el límite. Sumárselo a
/// todos movería carteles que no molestaban, que es otra forma de quedar mal
/// puesto.
///
/// ====================== Y NO PELEA CON `BannerStack` ======================
///
/// Los dos avisos que piden carril ya reciben el margen por su cuenta
/// (`OffsetForLane` lo suma). Si esto les escribiera la posición además,
/// bajarían el doble y además temblarían, porque los dos escriben el mismo
/// campo cada cuadro. Por eso se pregunta `BannerStack.Manages`: quien tiene
/// carril se maneja solo.</summary>
public class TopAlertMargin : MonoBehaviour
{
    private RectTransform rect;
    private float baseY;
    private bool hasBase;

    /// <summary>Se la pega a un cartel ya armado y colocado.
    ///
    /// DESPUES de ponerle su `anchoredPosition`, porque de ahí sale la altura
    /// de siempre.</summary>
    public static void Attach(RectTransform target)
    {
        if (target == null) return;
        if (target.GetComponent<TopAlertMargin>() != null) return;

        target.gameObject.AddComponent<TopAlertMargin>();
    }

    private void Awake()
    {
        rect = transform as RectTransform;
        if (rect == null) return;

        baseY = rect.anchoredPosition.y;
        hasBase = true;
    }

    private void LateUpdate()
    {
        if (!hasBase || rect == null) return;

        // Sin margen reservado no hay nada que hacer, y es el caso normal:
        // el margen solo existe mientras haya un espejo roto.
        float margin = BannerStack.ExtraDrop;
        if (margin <= 0f) return;

        // Quien tiene carril se maneja solo. Ver el comentario de la clase.
        if (BannerStack.Manages(rect)) return;

        float target = Mathf.Min(baseY, -margin);
        Vector2 at = rect.anchoredPosition;
        if (Mathf.Abs(at.y - target) < 0.01f) return;

        rect.anchoredPosition = new Vector2(at.x, target);
    }
}
