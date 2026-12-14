using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El acceso al banco del Centro desde el HUD: el planeta y lo que tiene
/// guardado, abajo a la derecha.
///
/// ====================== DONDE VA Y POR QUE ======================
///
/// Pedido: "agregar icono abajo a la derecha a un lado de los huevos de
/// pascua que tenga la forma del centro de energia y un contador de cuantas
/// monedas tiene guardadas".
///
/// Se pone a la IZQUIERDA del contador de huevos y con su mismo alto, para
/// que los dos se lean como una fila. Y en una posicion FIJA, no pegada al
/// contador de huevos: ese no existe hasta que se rompe el primero (ver
/// `SecretEggCounter`, que no se crea antes a proposito), asi que colgarse
/// de el haria que el banco se moviera solo al romper un huevo.
///
/// ====================== EL CONTADOR NO LLEVA SU PROPIA CUENTA ======================
///
/// Lee `EnergyCenterBank.Balance` en cada cuadro. Es el mismo numero que
/// muestra la ventana al abrirla y el mismo que la pagina del libro, porque
/// los tres leen el banco en vez de copiarlo — asi no pueden discrepar.
///
/// Y SE ACTUALIZA EN TIEMPO SIN ESCALAR: la ventana que abre PAUSA el juego,
/// y un contador que deja de refrescarse justo cuando lo estas mirando seria
/// raro. Leer un entero por cuadro no cuesta nada.
/// </summary>
public class EnergyCenterBankHud : MonoBehaviour
{
    private static EnergyCenterBankHud current;

    /// <summary>El planeta del Centro, al tamanio de interfaz.
    ///
    /// Se cachea porque lo piden dos: este icono y la ventana. Es el MISMO
    /// dibujo que el Centro de verdad (`EarthSpriteFactory`, el que usa
    /// `EnergyCenterEffects`), que es lo que hace que no haga falta ningun
    /// texto para entender de que es este contador.</summary>
    public static Sprite PlanetIcon
    {
        get
        {
            if (planetIcon == null)
                planetIcon = EarthSpriteFactory.Build(24, Ocean, Land);

            return planetIcon;
        }
    }

    private static Sprite planetIcon;

    private static readonly Color Ocean = new Color(0.16f, 0.42f, 0.78f);
    private static readonly Color Land = new Color(0.27f, 0.62f, 0.34f);

    /// <summary>El mismo hueco que ocupa el contador de huevos, corrido a la
    /// izquierda lo que mide el de los huevos mas un respiro.</summary>
    public const float Width = 76f;
    public const float Height = 26f;

    /// <summary>El aire desde el borde de la pantalla. Lo comparte la fila
    /// entera.</summary>
    public const float BottomMargin = 14f;

    /// <summary>A que altura apoya la fila de contadores de verdad.
    ///
    /// EN EL CELULAR NO ES `BottomMargin`: la esquina de abajo a la derecha
    /// paso a ser el boton de daga, que es donde cae el pulgar derecho sin
    /// que la mano se mueva, y tres contadores debajo de un pulgar son tres
    /// contadores que no se leen. La fila entera sube por encima del boton
    /// (ver `MobileHudSpace`).</summary>
    public static float RowY => BottomMargin + MobileHudSpace.ColumnLift;
    private const float EggCounterWidth = 70f;
    private const float Margin = 14f;
    private const float Gap = 8f;

    /// <summary>Donde va el contador numero `slot` de la fila de abajo a la
    /// derecha, contando desde el de los huevos hacia la izquierda.
    ///
    /// ====================== LA FILA SE MIDE EN UN SOLO LADO ======================
    ///
    /// El cero es el banco. El uno es la deuda con el Gato, que se pidio
    /// explicitamente "a un lado del contador de monedas que hay en el banco
    /// con el mismo diseño" (ver `MirrorDebtHud`).
    ///
    /// Y la cuenta vive aca porque aca estan los numeros. Copiada alla, el
    /// dia que el contador de huevos cambie de ancho los dos se separan un
    /// pixel y nadie entiende por que.</summary>
    public static float SlotOffsetX(int slot)
    {
        return -(Margin + EggCounterWidth + Gap + slot * (Width + Gap));
    }

    private Text label;
    private Image plate;
    private Image iconImage;
    private int shown = -1;

    // ====================== CUANDO VALE LA PENA RETIRAR ======================
    //
    // Pedido: "agregar feeling visual cuando banco ya tiene 33 monedas o mas
    // (una cifra que vale la pena retirar): el contador debera brillar con
    // particulas doradas y con animacion de movimiento para incitar al player
    // a dar clic".
    //
    // El contador siempre estuvo ahi y siempre dijo el numero, que es
    // exactamente el problema: un numero que esta siempre no se mira. Lo que
    // avisa que PASO ALGO no es el dato, es que el dato se mueva.
    private const int WorthWithdrawing = 33;

    /// <summary>Cada cuanto estalla un puniado de chispas. Un poco mas de un
    /// segundo: seguido es una fuente encendida y se vuelve parte del
    /// decorado; mas espaciado y el jugador se pierde el aviso.</summary>
    private const float SparkleInterval = 1.15f;

    private RectTransform bankRect;
    private Vector2 restPosition;
    private Color restPlate;
    private float sparkleTimer;
    private bool shining;

    private static readonly Color Gold = new Color(1f, 0.86f, 0.35f);

    /// <summary>Lo crea si no existe. Idempotente y barata: la llama
    /// `PlayerController` al arrancar, que es el momento en que hay gameplay
    /// y por lo tanto Centro al que guardarle monedas.</summary>
    public static void Ensure()
    {
        if (current != null) return;

        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null) return;

        GameObject host = new GameObject("BancoDelCentroHud", typeof(RectTransform));
        host.transform.SetParent(canvasObj.transform, false);

        current = host.AddComponent<EnergyCenterBankHud>();
        current.Build(host);
    }

    private void Build(GameObject host)
    {
        RectTransform rect = host.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(SlotOffsetX(0), RowY);
        rect.sizeDelta = new Vector2(Width, Height);

        // EL FONDO ES EL BOTON. Un icono suelto no se lee como algo que se
        // pueda apretar; una placa si, y ademas le da al clic un area
        // comoda en vez de obligar a acertarle al planeta.
        plate = host.AddComponent<Image>();
        plate.color = new Color(0.06f, 0.08f, 0.13f, 0.72f);

        Button button = host.AddComponent<Button>();
        button.targetGraphic = plate;
        button.onClick.AddListener(EnergyCenterBankPanel.Toggle);

        GameObject iconObj = new GameObject("Planeta", typeof(RectTransform));
        iconObj.transform.SetParent(host.transform, false);

        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(3f, 0f);
        iconRect.sizeDelta = new Vector2(22f, 22f);

        iconImage = iconObj.AddComponent<Image>();
        iconImage.sprite = PlanetIcon;
        iconImage.raycastTarget = false;
        iconImage.preserveAspect = true;

        GameObject labelObj = new GameObject("Monedas", typeof(RectTransform));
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
        label.color = new Color(0.98f, 0.84f, 0.42f);
        label.alignment = TextAnchor.MiddleLeft;
        label.raycastTarget = false;

        // Por encima del mundo, como el resto de la interfaz armada por
        // codigo: si no, en una zona oscura la penumbra lo tapa.
        UiAboveWorld.Ensure();

        bankRect = rect;
        restPosition = rect.anchoredPosition;
        restPlate = plate.color;

        // ARRIBA Y NO ABAJO: este contador vive pegado al borde inferior de
        // la pantalla, y el cartel sale debajo del boton por defecto.
        HoverTip.Attach(host,
            "Tu banco en el Centro. Haz clic para abrirlo y retirar lo que "
            + "tienes guardado.", 260f, true);

        Write();
    }

    private void Update()
    {
        // SE ESCONDE CON LAS DEMAS, y por el mismo embudo que el minimapa
        // (`FullScreenPanels.ContentWindowOpen`): con el libro o la ruleta
        // abiertos, un contador del HUD dibujado encima se lee como un
        // parche. Su propia ventana NO lo esconde —queda debajo de ella y
        // asi se ve de donde salio—.
        bool tapado = FullScreenPanels.AnyOpen
            || (FullScreenPanels.ContentWindowOpen && !EnergyCenterBankPanel.IsOpen);

        if (plate != null && plate.enabled == tapado) SetVisible(!tapado);
        if (tapado)
        {
            // Escondido no late: la animacion seguiria corriendo contra un
            // contador que no se ve y volveria a aparecer a mitad de latido.
            Shine(false);
            return;
        }

        Write();
        Repin();
        Shine(EnergyCenterBank.Balance >= WorthWithdrawing);
    }

    /// <summary>El contador pidiendo que lo aprieten.
    ///
    /// ====================== TRES COSAS A LA VEZ, Y NINGUNA SOLA ALCANZA ======================
    ///
    /// - EL LATIDO. Un cambio de tamanio es lo unico que se ve con el ojo de
    ///   costado, que es como se mira un rincon de la pantalla mientras se
    ///   pelea en el medio.
    /// - EL BALANCEO. Sin el, en el pico del latido el contador queda quieto
    ///   un instante y se lee como un parpadeo de la pantalla. Va en otro
    ///   ritmo a proposito —2.1 contra 3.2— para que los dos no coincidan
    ///   nunca y el movimiento no se vuelva un metronomo.
    /// - LAS CHISPAS DORADAS, que son las que dicen que esto es DINERO y no
    ///   una alerta. Salen del mismo sitio que las del resto del juego
    ///   (`ArcaneAura.RingBurstUi`), tenidas de oro en vez del morado de la
    ///   magia.
    ///
    /// Y SE APAGA ENTERO AL BAJAR DE LA CIFRA, devolviendo escala, posicion y
    /// color: si no, retirar las monedas dejaria el contador torcido en
    /// cualquier punto del balanceo.</summary>
    private void Shine(bool on)
    {
        RectTransform rect = (RectTransform)transform;

        if (!on)
        {
            if (!shining) return;

            shining = false;
            rect.localScale = Vector3.one;
            rect.anchoredPosition = restPosition;
            if (plate != null) plate.color = restPlate;
            return;
        }

        shining = true;

        // Sin escalar el tiempo: con la ventana del banco abierta el juego
        // esta en pausa, y el contador que la abrio no puede congelarse.
        float t = Time.unscaledTime;

        float beat = 0.5f + 0.5f * Mathf.Sin(t * 3.2f);
        rect.localScale = Vector3.one * (1f + 0.07f * beat);
        rect.anchoredPosition = restPosition + new Vector2(0f, Mathf.Sin(t * 2.1f) * 2.5f);

        if (plate != null)
            plate.color = Color.Lerp(restPlate, new Color(0.22f, 0.17f, 0.05f, 0.85f), beat);

        sparkleTimer -= Time.unscaledDeltaTime;
        if (sparkleTimer > 0f) return;

        sparkleTimer = SparkleInterval;
        ArcaneAura.RingBurstUi(rect, 7, Gold, 30f);
    }

    private void SetVisible(bool on)
    {
        if (plate != null) plate.enabled = on;
        if (iconImage != null) iconImage.enabled = on;
        if (label != null) label.enabled = on;
    }

    /// <summary>Vuelve a dejar el contador en su ranura.
    ///
    /// ====================== POR QUE SE REVISA Y NO SE PONE Y YA ======================
    ///
    /// Este contador nace con el nivel y la pregunta de "PC o celular" se
    /// hace al arrancar la partida (ver `InputModePrompt.ShowAtRunStart`), o
    /// sea que puede nacer ANTES de que haya respuesta. Puesto una sola vez
    /// al nacer, probando desde la PC el contador se quedaba en la esquina,
    /// debajo del boton de daga.
    ///
    /// Y hay que escribirle tambien a `restPosition` y no solo al rectangulo:
    /// es la altura a la que vuelve el latido de las 33 monedas, asi que
    /// moverlo sin avisarle lo bajaria de un tiron en el cuadro siguiente.
    ///
    /// Cuesta comparar dos numeros; mover algo solo pasa el cuadro en que la
    /// respuesta cambio.</summary>
    private void Repin()
    {
        if (bankRect == null) return;

        Vector2 home = new Vector2(SlotOffsetX(0), RowY);
        if (restPosition == home) return;

        restPosition = home;

        // Si esta latiendo, el latido lo reacomoda solo en el cuadro
        // siguiente; si no, hay que moverlo aca.
        if (!shining) bankRect.anchoredPosition = home;
    }

    private void Write()
    {
        if (label == null) return;

        int balance = EnergyCenterBank.Balance;
        if (balance == shown) return;

        shown = balance;
        label.text = balance.ToString();
    }
}
