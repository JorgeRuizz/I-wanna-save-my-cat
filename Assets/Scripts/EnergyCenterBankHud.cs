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
    private const float Width = 76f;
    private const float Height = 26f;
    private const float EggCounterWidth = 70f;
    private const float Margin = 14f;
    private const float Gap = 8f;

    private Text label;
    private Image plate;
    private Image iconImage;
    private int shown = -1;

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
        rect.anchoredPosition = new Vector2(-(Margin + EggCounterWidth + Gap), Margin);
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
        if (tapado) return;

        Write();
    }

    private void SetVisible(bool on)
    {
        if (plate != null) plate.enabled = on;
        if (iconImage != null) iconImage.enabled = on;
        if (label != null) label.enabled = on;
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
