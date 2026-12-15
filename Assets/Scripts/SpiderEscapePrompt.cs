using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// El botón que sale sobre el jugador mientras la Araña lo tiene colgando:
/// la daga, y cuántos dagazos le faltan para soltarse.
///
/// ====================== ANTES NO SE DECIA CUANTOS FALTABAN ======================
///
/// Y era a propósito: "no sabés si falta uno o cinco, así que pegás todo lo
/// que podés" — pánico en vez de aritmética. Se pidió cambiarlo después de
/// jugarlo, y el motivo del cambio pesa más que el de origen: el pánico solo
/// funciona si el jugador sabe QUÉ hacer y no cuánto falta. Sin ningún aviso,
/// un jugador que no se sabía la mecánica no estaba en pánico — estaba
/// mirando cómo se lo llevan sin entender que podía pegar.
///
/// Así que el botón dice las dos cosas a la vez: el dibujo dice qué hacer y
/// el número dice cuánto falta. El apuro lo pone el que la Araña mientras
/// tanto te está llevando a una Grieta.
///
/// ====================== Y SE PUEDE TOCAR ======================
///
/// No es solo un cartel. Un clic izquierdo encima da un dagazo de verdad —
/// el mismo barrido con su mismo enfriamiento (ver `PlayerMelee.RequestSwing`),
/// no un atajo que cuente golpes por su cuenta.
///
/// Es el botón izquierdo y la daga es el derecho, a propósito: el jugador
/// atrapado ya está apretando el derecho a lo loco, y el izquierdo es el que
/// tiene libre.
/// </summary>
public class SpiderEscapePrompt : MonoBehaviour, IPointerClickHandler
{
    private static SpiderEscapePrompt current;

    private RectTransform rect;
    private Text counter;
    private Transform follow;
    private PlayerMelee melee;

    private Image icon;
    private RectTransform iconRect;
    private Image face;
    private Outline edge;
    private float sparkTimer;

    private const float ButtonWidth = 160f;
    private const float ButtonHeight = 42f;
    private const float IconWidth = 38f;

    // ====================== LA ANIMACION DE APURO ======================
    //
    // Un botón quieto es un cartel, y un cartel se mira una vez. Éste tiene
    // que pedir que lo aprieten RAPIDO y muchas veces, porque cada clic es un
    // dagazo y la Araña mientras tanto te lleva a una Grieta.
    //
    // Son cuatro cosas a la vez, y cada una hace un trabajo distinto:
    //
    //   - LATE, de golpe seco y no de respiración: un pulso suave se lee como
    //     "esperá", uno brusco como "ahora".
    //   - GIRA la daga, ida y vuelta: el movimiento es lo que el ojo agarra
    //     primero en la periferia, que es donde está el botón mientras el
    //     jugador mira al mago.
    //   - CAMBIA DE COLOR entre ámbar y rojo. El rojo solo no serviría —el
    //     calabozo ya tiene rojo por todos lados—; lo que llama es el cambio.
    //   - SUELTA CHISPAS, que es lo único de los cuatro que se mueve FUERA
    //     del botón y por lo tanto lo único que se nota sin mirarlo.
    private const float PulseHz = 3.4f;
    private const float PulseScale = 0.16f;
    private const float SpinDegrees = 14f;
    private const float SpinHz = 5.2f;
    private static readonly Color Calm = new Color(1f, 0.78f, 0.24f, 0.95f);
    private static readonly Color Urgent = new Color(1f, 0.30f, 0.22f, 1f);
    private static readonly Vector2 SparkEvery = new Vector2(0.09f, 0.18f);

    /// <summary>Cuánto por encima del jugador, en píxeles de interfaz. Arriba
    /// de la cabeza y no encima del cuerpo: tapar al mago justo cuando lo
    /// están arrastrando sería esconder lo que hay que mirar.</summary>
    private const float LiftPixels = 54f;

    /// <summary>Lo prende la Araña al enganchar. Idempotente.</summary>
    public static void Show(Transform player, int remaining)
    {
        if (player == null) return;

        // ====================== EL MINIJUEGO SE HACE A UN LADO ======================
        //
        // Pedido: "si player termina atado a un ataque de araña que lo jala,
        // el minijuego debe pausarse y volver a la pelea para dar clic al
        // botón para soltarse de la araña".
        //
        // Este botón es la única forma de soltarse, y vive en el mundo: con
        // el libro abierto encima el jugador no lo ve ni lo alcanza, así que
        // la araña se lo llevaba a la Grieta mientras él miraba otra cosa.
        //
        // VA ACA Y NO EN LA ARAÑA porque este es el momento exacto en que
        // "hay que apretar un botón" se vuelve cierto: lo que lo dispare
        // —esta araña, o lo que venga después— hereda el comportamiento sin
        // tener que acordarse.
        //
        // Si no hay ningún minijuego abierto, los dos pasos no hacen nada.
        BookMiniGameRuntime.PauseAndReturnToFight();

        if (current == null) current = Build(player);
        if (current == null) return;

        current.follow = player;
        current.SetRemaining(remaining);
    }

    public static void SetRemaining(Transform player, int remaining)
    {
        if (current != null) current.SetRemaining(remaining);
    }

    public static void Hide()
    {
        if (current == null) return;

        Destroy(current.gameObject);
        current = null;
    }

    private void SetRemaining(int remaining)
    {
        if (counter == null) return;

        int hitsLeft = Mathf.Max(0, remaining);
        counter.text = hitsLeft == 1
            ? "FALTA 1 DAGAZO"
            : $"FALTAN {hitsLeft} DAGAZOS";
    }

    private static SpiderEscapePrompt Build(Transform player)
    {
        // Fuera del cristal roto, igual que los carteles: este Canvas se
        // compone despues de la camara, asi que el post-proceso del espejo
        // no lo deforma. Ver `TopmostCanvas.Order.Banner`.
        Canvas canvasComp = TopmostCanvas.GetMatchingGameCanvas(
            "CanvasCarteles", TopmostCanvas.Order.Banner);
        GameObject canvas = canvasComp != null ? canvasComp.gameObject : null;
        if (canvas == null) return null;

        UiAboveWorld.Ensure();

        GameObject obj = new GameObject("BotonDeEscape",
            typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(canvas.transform, false);
        obj.transform.SetAsLastSibling();

        SpiderEscapePrompt prompt = obj.AddComponent<SpiderEscapePrompt>();

        prompt.rect = (RectTransform)obj.transform;
        prompt.rect.anchorMin = prompt.rect.anchorMax = new Vector2(0.5f, 0.5f);
        prompt.rect.pivot = new Vector2(0.5f, 0.5f);
        prompt.rect.sizeDelta = new Vector2(ButtonWidth, ButtonHeight);

        Image face = obj.GetComponent<Image>();
        face.color = new Color(0.14f, 0.12f, 0.18f, 0.92f);

        Outline edge = obj.AddComponent<Outline>();
        edge.effectColor = new Color(1f, 0.78f, 0.24f, 0.95f);
        edge.effectDistance = new Vector2(2f, -2f);

        GameObject iconObject = new GameObject("Daga",
            typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(obj.transform, false);

        RectTransform iconRect = (RectTransform)iconObject.transform;
        iconRect.anchorMin = new Vector2(0f, 0f);
        iconRect.anchorMax = new Vector2(0f, 1f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(5f, 0f);
        iconRect.sizeDelta = new Vector2(IconWidth, -8f);

        Image icon = iconObject.GetComponent<Image>();

        // ====================== LA DAGA CON LA QUE DE VERDAD PEGA ======================
        //
        // `ThrowingDaggersAbility.DaggerSprite` es el mismo sprite que barre
        // el arco del golpe (ver `MeleeDaggerVisual.Blade`). Antes acá había
        // un `QuickShopIconFactory.Blade`, que es el dibujo de la TIENDA: un
        // ícono de catálogo, con otra silueta y otro grosor.
        //
        // No es un detalle de gusto. Este botón aparece en el peor momento de
        // la partida y tiene que decirse de un vistazo, sin leer: "esto es un
        // dagazo". Con el dibujo del catálogo el jugador ve el ícono de una
        // COMPRA justo cuando lo están arrastrando a una Grieta.
        icon.sprite = ThrowingDaggersAbility.DaggerSprite;
        icon.color = new Color(1f, 0.86f, 0.45f);
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        prompt.icon = icon;
        prompt.iconRect = iconRect;
        prompt.face = face;
        prompt.edge = edge;

        // La etiqueta pixel deja claro que el número cuenta dagazos. El botón
        // es una píldora horizontal para que texto e ícono se lean juntos sin
        // taparse ni reducir la daga a un punto.
        GameObject countObject = new GameObject("Restantes",
            typeof(RectTransform), typeof(Text));
        countObject.transform.SetParent(obj.transform, false);

        RectTransform countRect = (RectTransform)countObject.transform;
        countRect.anchorMin = Vector2.zero;
        countRect.anchorMax = Vector2.one;
        countRect.offsetMin = new Vector2(IconWidth + 10f, 2f);
        countRect.offsetMax = new Vector2(-5f, -2f);

        prompt.counter = countObject.GetComponent<Text>();
        prompt.counter.font = UiFont.Pixel;
        prompt.counter.fontSize = 10;
        prompt.counter.fontStyle = FontStyle.Bold;
        prompt.counter.alignment = TextAnchor.MiddleCenter;
        prompt.counter.color = new Color(1f, 0.95f, 0.8f);
        prompt.counter.raycastTarget = false;
        prompt.counter.horizontalOverflow = HorizontalWrapMode.Overflow;
        prompt.counter.verticalOverflow = VerticalWrapMode.Overflow;

        Outline countEdge = countObject.AddComponent<Outline>();
        countEdge.effectColor = new Color(0f, 0f, 0f, 0.9f);
        countEdge.effectDistance = new Vector2(1f, -1f);

        obj.GetComponent<Button>().onClick.AddListener(prompt.Swing);

        return prompt;
    }

    /// <summary>El latido, el giro, el color y las chispas. Ver el comentario
    /// de `PulseHz`.
    ///
    /// VA CON TIEMPO SIN ESCALAR. El tirón de la Araña no pausa el juego,
    /// pero cualquier cosa que lo pause —un cartel, el menú— dejaría el botón
    /// congelado justo cuando más tiene que llamar, y volvería a aparecer
    /// quieto. Con `unscaledTime` late siempre.</summary>
    private void Animate()
    {
        float t = Time.unscaledTime;

        // El latido: `Abs(Sin)` y no `Sin` a secas, para que el golpe sea
        // seco. Un seno limpio sube y baja parejo y se lee como respirar.
        float beat = Mathf.Abs(Mathf.Sin(t * Mathf.PI * PulseHz));

        if (rect != null)
            rect.localScale = Vector3.one * (1f + PulseScale * beat);

        if (iconRect != null)
            iconRect.localRotation = Quaternion.Euler(0f, 0f,
                Mathf.Sin(t * Mathf.PI * SpinHz) * SpinDegrees);

        Color hot = Color.Lerp(Calm, Urgent, beat);

        if (edge != null) edge.effectColor = hot;
        if (icon != null) icon.color = Color.Lerp(new Color(1f, 0.86f, 0.45f), hot, beat * 0.7f);

        if (face != null)
        {
            // El fondo acompaña apenas: si latiera igual que el borde, el
            // botón entero titilaría y la daga dejaría de leerse.
            face.color = Color.Lerp(new Color(0.14f, 0.12f, 0.18f, 0.92f),
                new Color(0.28f, 0.10f, 0.12f, 0.95f), beat);
        }

        // Las chispas salen del BORDE del botón, no del centro: desde el
        // centro las tapa la propia daga.
        sparkTimer -= Time.unscaledDeltaTime;
        if (sparkTimer > 0f) return;

        sparkTimer = Random.Range(SparkEvery.x, SparkEvery.y);
        SpawnSpark();
    }

    private void SpawnSpark()
    {
        if (rect == null) return;

        GameObject spark = new GameObject("Chispa", typeof(RectTransform), typeof(Image));
        spark.transform.SetParent(rect, false);

        RectTransform sparkRect = (RectTransform)spark.transform;
        sparkRect.anchorMin = sparkRect.anchorMax = new Vector2(0.5f, 0.5f);
        sparkRect.pivot = new Vector2(0.5f, 0.5f);

        float angle = Random.Range(0f, Mathf.PI * 2f);
        Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        float halfWidth = rect.rect.width * 0.5f;
        float halfHeight = rect.rect.height * 0.5f;
        float radius = Mathf.Min(
            halfWidth / Mathf.Max(Mathf.Abs(direction.x), 0.001f),
            halfHeight / Mathf.Max(Mathf.Abs(direction.y), 0.001f));
        Vector2 from = direction * radius;
        sparkRect.anchoredPosition = from;
        sparkRect.sizeDelta = Vector2.one * Random.Range(3f, 6f);

        Image art = spark.GetComponent<Image>();
        art.color = Color.Lerp(Calm, Urgent, Random.value);
        art.raycastTarget = false;

        // El vuelo lo hace `HudSparkParticle`, el mismo que usan las chispas
        // de "ya se puede" de la tira de habilidades: sale del borde, se
        // frena, gira y se apaga. No hace falta otro.
        Vector2 to = from.normalized * (radius + Random.Range(14f, 26f));

        spark.AddComponent<HudSparkParticle>().Setup(from, to,
            Random.Range(0.3f, 0.5f), art.color, Random.Range(-220f, 220f));
    }

    private void Swing()
    {
        if (melee == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) melee = player.GetComponent<PlayerMelee>();
        }

        if (melee != null) melee.RequestSwing();
    }

    /// <summary>Añade clic derecho al botón sin duplicar el clic izquierdo
    /// que ya procesa `Button.onClick`.</summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData != null && eventData.button == PointerEventData.InputButton.Right)
            Swing();
    }

    /// <summary>Sigue al jugador. En `LateUpdate` porque la Araña le mueve el
    /// transform a mano mientras lo arrastra: en `Update` el botón iría un
    /// cuadro atrás y se vería despegado justo cuando más se mueve.</summary>
    private void LateUpdate()
    {
        Animate();

        if (follow == null || rect == null) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        RectTransform canvasRect = rect.parent as RectTransform;
        if (canvasRect == null) return;

        Vector2 viewport = cam.WorldToViewportPoint(follow.position);

        // Ni sobre una ventana grande ni sobre un trozo de espejo sin
        // reparar (ver `WorldButtonGate`). Se apaga el dibujo y no el objeto:
        // la Araña sigue arrastrando igual, y al cerrarse la ventana el botón
        // vuelve donde estaba.
        bool tapado = WorldButtonGate.HiddenAt(new Vector2(
            viewport.x * Screen.width, viewport.y * Screen.height));
        if (rect.gameObject.activeSelf == tapado) rect.gameObject.SetActive(!tapado);
        if (tapado) return;

        rect.anchoredPosition = new Vector2(
            (viewport.x - 0.5f) * canvasRect.rect.width,
            (viewport.y - 0.5f) * canvasRect.rect.height + LiftPixels);
    }
}
