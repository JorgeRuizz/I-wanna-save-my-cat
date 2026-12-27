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
    private RectTransform modalViewport;
    private bool canvasSpace;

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

    // Los cuadros con botones se ajustan al espacio útil *después* de
    // reservar la barra del espejo. La fuente y el texto determinan la altura.
    internal void FitModal()
    {
        if (rect == null) return;
        modalViewport = rect.parent as RectTransform;
        if (modalViewport != null) FitBelow(BannerStack.ExtraDrop);
    }

    // ====================== MEDIR CONTRA EL CANVAS, NO CONTRA EL PADRE ======================
    //
    // `FitModal` mide contra el padre inmediato y mira el rect propio. Para un
    // cartel de la fabrica eso es exacto: cuelga del Canvas y su rect ES lo que
    // se ve. Para el menu de pausa son las dos cosas falsas, y lo averigue
    // midiendo la escena:
    //
    //   - el rect de `MenuPanel` es una TIRA DE 24 DE ANCHO (estirado 0,0→1,1
    //     con sizeDelta -776): sus botones, de 272 de ancho, se desbordan por
    //     los dos lados. Medir ese rect daba `width <= 0` y la funcion se iba
    //     sin hacer nada — el pedido no se cumplia en absoluto.
    //   - `GameOverPanel` NO cuelga del Canvas sino de `MenuPanel`, asi que su
    //     padre inmediato es esa misma tira.
    //
    // Este modo mide LO QUE SE VE —la caja que encierra a todos los hijos
    // activos, que es lo que `CalculateRelativeRectTransformBounds` devuelve—
    // contra el Canvas entero. Y como solo cuenta a los hijos ACTIVOS, el menu
    // de pausa y el de game over se miden distinto cada uno, que es lo correcto:
    // son dos cuadros de alto distinto.
    //
    // Se ajusta UNO SOLO, `MenuPanel`, y no los dos: el resumen de game over
    // cuelga de el, asi que ajustar a los dos seria una escala adentro de otra
    // escala, cada una midiendo lo que la otra acababa de mover.
    internal void FitModalToCanvas()
    {
        if (rect == null) return;

        Canvas canvas = rect.GetComponentInParent<Canvas>();
        if (canvas != null) canvas = canvas.rootCanvas;

        modalViewport = canvas != null ? canvas.transform as RectTransform : null;
        canvasSpace = modalViewport != null;

        if (modalViewport != null) FitBelow(BannerStack.ExtraDrop);
    }

    private void FitBelowInCanvas(float margin)
    {
        const float gap = 12f;

        Rect view = modalViewport.rect;
        if (view.width <= 0f || view.height <= 0f) return;

        float top = Mathf.Max(gap, margin);
        float roomH = view.height - top - gap;
        float roomW = view.width - 2f * gap;
        if (roomH <= 0f || roomW <= 0f) return;

        // ====================== LO QUE SE VE, NO EL RECT ======================
        //
        // La caja de los HIJOS, uno por uno, en las unidades del cuadro mismo.
        // Medir `rect` entero incluiria su propio rectangulo, y el de
        // `MenuPanel` esta estirado a casi toda la pantalla (1080 - 46 de alto)
        // mientras lo que se ve adentro —del titulo de AJUSTES a la fila de
        // SALIR— mide quinientos. Midiendo el rect, el menu se achicaba y se
        // bajaba por un marco invisible que no le estorba a nadie.
        //
        // No depende ni de donde esta ni de la escala que le pusimos la vuelta
        // pasada, asi que se puede recalcular cada cuadro sin realimentarse. Y
        // solo cuenta a los hijos ENCENDIDOS: en pausa y en game over se ven
        // cosas distintas, y cada uno se mide con su propio alto.
        Bounds content = default(Bounds);
        bool measured = false;

        for (int i = 0; i < rect.childCount; i++)
        {
            RectTransform child = rect.GetChild(i) as RectTransform;
            if (child == null || !child.gameObject.activeSelf) continue;

            Bounds one = RectTransformUtility.CalculateRelativeRectTransformBounds(rect, child);

            if (!measured)
            {
                content = one;
                measured = true;
            }
            else content.Encapsulate(one);
        }

        if (!measured) content = RectTransformUtility.CalculateRelativeRectTransformBounds(rect, rect);
        if (content.size.y <= 0.0001f || content.size.x <= 0.0001f) return;

        // Cuanto mide una unidad del cuadro en unidades del Canvas. Con el
        // Canvas de padre es 1; la cuenta esta igual por si algun dia cuelga
        // de algo escalado.
        float unit = 1f;
        if (rect.parent != null && modalViewport.lossyScale.y > 0.0001f)
            unit = rect.parent.lossyScale.y / modalViewport.lossyScale.y;
        if (unit <= 0.0001f) return;

        float scale = Mathf.Min(1f, Mathf.Min(roomW / (content.size.x * unit),
            roomH / (content.size.y * unit)));

        if (Mathf.Abs(rect.localScale.x - scale) > 0.0001f)
            rect.localScale = new Vector3(scale, scale, 1f);

        // ====================== LAS DOS COTAS NO PUEDEN DEPENDER DE DONDE QUEDO ======================
        //
        // Mover `anchoredPosition.y` en delta mueve el pivote en delta * unit,
        // asi que el pivote es `ancla + y * unit` con un ancla que NO depende
        // de `y`. Se la despeja de la posicion de ahora y las dos cotas salen
        // de ella.
        //
        // ASI ESTABA MAL, Y SE VEIA FEO: las cotas se calculaban como
        // `baseY + (limite - pivoteDeAhora)`, que mezcla la altura de SIEMPRE
        // con el pivote de AHORA. El primer cuadro daba bien —todavia estaba en
        // su sitio, las dos coincidian— y a partir del segundo la cuenta se
        // volvia `y siguiente = C - y actual`: el menu rebotaba entre dos
        // alturas separadas cien puntos, un cuadro cada una. Desde afuera: "el
        // menu pausa ahora no se mira, se recorrio hasta abajo casi saliendose
        // de la pantalla".
        //
        // Con el ancla despejada la cuenta es idempotente: aplicarla sobre su
        // propio resultado da el mismo numero, que es lo unico que hace que
        // algo que corre todos los cuadros se quede quieto.
        float pivotY = modalViewport.InverseTransformPoint(rect.position).y;
        float anchor = pivotY - rect.anchoredPosition.y * unit;
        float reach = scale * unit;

        float highest = ((view.yMax - top - content.max.y * reach) - anchor) / unit;
        float lowest = ((view.yMin + gap - content.min.y * reach) - anchor) / unit;

        // Y `baseY` manda mientras entre: un cuadro que no se mete en la franja
        // ni se sale por abajo se queda EXACTAMENTE donde estaba.
        float y = highest <= lowest ? highest : Mathf.Clamp(baseY, lowest, highest);

        if (Mathf.Abs(rect.anchoredPosition.y - y) > 0.01f)
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
    }

    private void FitBelow(float margin)
    {
        if (canvasSpace)
        {
            FitBelowInCanvas(margin);
            return;
        }

        const float gap = 12f;
        float top = Mathf.Max(gap, margin);
        float width = modalViewport.rect.width - 2f * gap;
        float height = modalViewport.rect.height - top - gap;
        if (width <= 0f || height <= 0f || rect.rect.width <= 0f || rect.rect.height <= 0f) return;

        float scale = Mathf.Min(1f, Mathf.Min(width / rect.rect.width, height / rect.rect.height));
        float spare = Mathf.Max(0f, height - rect.rect.height * scale);
        float y = Mathf.Clamp(baseY, -top - spare, -top);
        if (Mathf.Abs(rect.localScale.x - scale) > 0.0001f)
            rect.localScale = new Vector3(scale, scale, 1f);
        if (Mathf.Abs(rect.anchoredPosition.y - y) > 0.01f)
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
    }

    private void LateUpdate()
    {
        if (!hasBase || rect == null) return;

        // Sin margen reservado no hay nada que hacer, y es el caso normal:
        // el margen solo existe mientras haya un espejo roto.
        float margin = BannerStack.ExtraDrop;
        if (modalViewport != null)
        {
            FitBelow(margin);
            return;
        }
        if (margin <= 0f) return;

        // Quien tiene carril se maneja solo. Ver el comentario de la clase.
        if (BannerStack.Manages(rect)) return;

        float target = Mathf.Min(baseY, -margin);
        Vector2 at = rect.anchoredPosition;
        if (Mathf.Abs(at.y - target) < 0.01f) return;

        rect.anchoredPosition = new Vector2(at.x, target);
    }
}
