using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Lo que se ve cuando la apuesta sale mal: el loot perdido vuela hacia el
/// dado y el dado se lo traga.
///
/// ====================== EL ORDEN ES LO IMPORTANTE ======================
///
/// Los objetos de verdad se destruyen ANTES de que empiece la animación, y lo
/// que vuela son dibujos. Suena al revés y es la única forma de que el encargo
/// se cumpla: "la animación debe estar sincronizada con la eliminación real
/// para evitar que puedan recogerse durante el proceso o que se dupliquen".
///
/// Si los objetos reales siguieran en el mundo mientras vuelan, bastaría con
/// que el jugador caminara por encima de uno para recogerlo a mitad de la
/// absorción — y se lo quedaría además de haberlo perdido. Destruyéndolos
/// primero, la animación es un recuerdo de algo que ya no está, y no hay
/// ventana en la que puedan tocarse.
///
/// ====================== SON LOS SPRITES DE VERDAD ======================
///
/// Cada dibujo que vuela es el sprite del objeto que se perdió, con su tinte
/// (se copiaron al tomar la fotografía, ver `LuckyDiceStake.Item.Icon`). El
/// jugador tiene que poder reconocer QUÉ está perdiendo: una lluvia de puntos
/// genéricos contaría que perdió "cosas", y lo que perdió fueron dos
/// habilidades y una Flecha de Luz.
/// </summary>
public class LootAbsorption : MonoBehaviour
{
    private const float FlightSeconds = 1.15f;

    /// <summary>Cuánto se retrasa cada objeto respecto del anterior. Escalonados
    /// se lee como una fila entrando a un desagüe; todos juntos, como un
    /// parpadeo.</summary>
    private const float StaggerSeconds = 0.055f;

    // ====================== CON MUCHO LOOT, ESTO SE VOLVIA ETERNO ======================
    //
    // El retraso de cada uno era `indice * 0.055`, sin tope. Con una apuesta
    // chica se ve lindo —salen escalonados— y con una grande es un desastre:
    // doscientos objetos son ONCE SEGUNDOS de flechas llegando, y como el
    // panel se cierra mucho antes, lo que el jugador ve es una lluvia de
    // iconos que le persigue la camara despues de que la ruleta ya no esta.
    // Era el defecto reportado, palabra por palabra.
    //
    // Se arregla con dos topes, y hacen falta los dos:

    /// <summary>Cuantos iconos se dibujan como mucho. Pasado eso ya no se
    /// distinguen: son una mancha, y cada uno de mas cuesta un objeto de
    /// interfaz. Lo que se perdio lo dice el texto del panel, no el conteo de
    /// figuritas.</summary>
    private const int MaxFlyers = 24;

    /// <summary>Y cuanto dura el escalonado ENTERO, sin importar cuantos
    /// sean. Con esto el efecto dura lo mismo con tres objetos que con
    /// doscientos: el retraso entre uno y otro se achica, en vez de estirarse
    /// la animacion.</summary>
    private const float MaxStaggerSpan = 0.9f;

    /// <summary>Hace volar los dibujos del loot perdido hacia `target` y avisa
    /// al terminar.
    ///
    /// `target` es el ícono del dado dentro de la interfaz — el encargo pide
    /// que ese ícono sea el punto de absorción, así que el destino se pasa como
    /// parámetro en vez de buscarlo: quien abre la mesa sabe dónde lo puso.</summary>
    public static LootAbsorption Play(RectTransform canvas, RectTransform target,
        List<LuckyDiceStake.Item> items, System.Action onFinished)
    {
        if (canvas == null || target == null || items == null || items.Count == 0)
        {
            if (onFinished != null) onFinished();
            return null;
        }

        GameObject obj = new GameObject("AbsorcionDeLoot", typeof(RectTransform));
        obj.transform.SetParent(canvas, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        LootAbsorption absorption = obj.AddComponent<LootAbsorption>();
        absorption.Setup(canvas, target, items, onFinished);

        current = absorption;

        return absorption;
    }

    /// <summary>La que esta corriendo, para poder cortarla.
    ///
    /// ====================== CUELGA DEL CANVAS, NO DEL PANEL ======================
    ///
    /// Y tiene que ser asi: los iconos salen desde donde estaban los objetos
    /// en el mundo y vuelan hasta el dado, o sea que necesitan la pantalla
    /// entera, no el rectangulo del panel.
    ///
    /// El precio es que cerrar la mesa no se los lleva. Por eso hace falta
    /// este cabo: `LuckyDicePanel` lo corta al irse, y asi no quedan iconos
    /// volando sobre una ruleta que ya no existe.</summary>
    private static LootAbsorption current;

    public static void StopCurrent()
    {
        if (current == null) return;

        Destroy(current.gameObject);
        current = null;
    }

    private class Flyer
    {
        public RectTransform Rect;
        public Image Image;
        public Vector2 From;
        public float Delay;
        public float Elapsed;
        public float Spin;
    }

    private readonly List<Flyer> flyers = new List<Flyer>();

    private RectTransform canvasRect;
    private RectTransform target;
    private System.Action onFinished;
    private bool finished;

    private void Setup(RectTransform canvas, RectTransform destination,
        List<LuckyDiceStake.Item> items, System.Action finishedCallback)
    {
        canvasRect = canvas;
        target = destination;
        onFinished = finishedCallback;

        Camera cam = Camera.main;

        // El escalonado se reparte dentro de un tiempo fijo. Ver los dos
        // topes de arriba.
        int shown = Mathf.Min(items.Count, MaxFlyers);
        float stagger = shown > 1
            ? Mathf.Min(StaggerSeconds, MaxStaggerSpan / (shown - 1))
            : 0f;

        for (int i = 0; i < shown; i++)
        {
            LuckyDiceStake.Item item = items[i];
            if (item.Icon == null) continue;

            GameObject obj = new GameObject("Perdido", typeof(RectTransform));
            obj.transform.SetParent(transform, false);

            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(26f, 26f);

            Image image = obj.AddComponent<Image>();
            image.sprite = item.Icon;
            image.color = item.IconTint;
            image.preserveAspect = true;
            image.raycastTarget = false;

            // SALE DESDE DONDE ESTABA EL OBJETO EN EL MUNDO, convertido a la
            // pantalla. Arrancar todos desde el borde del panel sería más
            // simple y contaría otra cosa: lo que se está perdiendo estaba
            // tirado en el piso, en sitios concretos que el jugador vio.
            Vector2 from = WorldToCanvas(item.Position, cam);

            rect.anchoredPosition = from;

            flyers.Add(new Flyer
            {
                Rect = rect,
                Image = image,
                From = from,
                Delay = i * stagger,
                Spin = Random.Range(-220f, 220f),
            });
        }

        if (flyers.Count == 0) Finish();
    }

    private Vector2 WorldToCanvas(Vector2 world, Camera cam)
    {
        if (cam == null || canvasRect == null) return Vector2.zero;

        Vector2 viewport = cam.WorldToViewportPoint(world);

        return new Vector2(
            (viewport.x - 0.5f) * canvasRect.rect.width,
            (viewport.y - 0.5f) * canvasRect.rect.height);
    }

    private void Update()
    {
        if (finished) return;

        // TIEMPO REAL, porque la mesa de apuestas detiene el juego. Con
        // `Time.deltaTime` la animación se quedaría congelada esperando a que
        // alguien reanude algo que nadie va a reanudar.
        float dt = Time.unscaledDeltaTime;

        Vector2 destination = target != null
            ? CanvasPositionOf(target)
            : Vector2.zero;

        bool anyAlive = false;

        for (int i = 0; i < flyers.Count; i++)
        {
            Flyer flyer = flyers[i];
            if (flyer.Rect == null) continue;

            if (flyer.Delay > 0f)
            {
                flyer.Delay -= dt;
                anyAlive = true;
                continue;
            }

            flyer.Elapsed += dt;

            float t = Mathf.Clamp01(flyer.Elapsed / FlightSeconds);

            if (t < 1f) anyAlive = true;

            // ACELERA HACIA EL FINAL. Un imán no tira parejo: tira más cuanto
            // más cerca estás, y eso es lo que hace que se lea como absorción y
            // no como un desfile ordenado hacia una esquina.
            float eased = t * t;

            flyer.Rect.anchoredPosition = Vector2.Lerp(flyer.From, destination, eased);
            flyer.Rect.localRotation = Quaternion.Euler(0f, 0f, flyer.Spin * flyer.Elapsed);

            // Se encoge al entrar: lo que entra en el dado tiene que caber.
            float scale = Mathf.Lerp(1f, 0.15f, eased);
            flyer.Rect.localScale = new Vector3(scale, scale, 1f);

            Color color = flyer.Image.color;
            flyer.Image.color = new Color(color.r, color.g, color.b,
                Mathf.Lerp(1f, 0.35f, eased));
        }

        if (!anyAlive) Finish();
    }

    private Vector2 CanvasPositionOf(RectTransform rect)
    {
        if (canvasRect == null) return Vector2.zero;

        Vector3 world = rect.TransformPoint(rect.rect.center);

        return canvasRect.InverseTransformPoint(world);
    }

    private void Finish()
    {
        if (finished) return;
        finished = true;

        System.Action callback = onFinished;
        onFinished = null;

        Destroy(gameObject);

        if (callback != null) callback();
    }

    /// <summary>Si esto se destruye por cualquier otro camino —recargar la
    /// escena a mitad de la absorción— el aviso tiene que salir igual. Quien
    /// esperaba el final no puede quedarse esperando para siempre.</summary>
    private void OnDestroy()
    {
        if (finished) return;

        finished = true;

        System.Action callback = onFinished;
        onFinished = null;

        if (callback != null) callback();
    }
}
