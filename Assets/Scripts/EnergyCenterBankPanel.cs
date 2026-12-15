using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// La ventana del banco del Centro: cuánto hay guardado, qué porcentaje se
/// queda y el botón para cobrarlo.
///
/// ====================== POR QUE EXISTE SI YA ESTABA EN EL LIBRO ======================
///
/// El banco vive en `EnergyCenterBank` desde antes y ya tenía interfaz: la
/// sección del Centro del libro de habilidades (ver `CatCodexWindow`). Pero
/// llegar ahí son tres pasos —abrir el libro, buscar la página, leerla— y el
/// pedido es poder mirar el saldo de un vistazo y cobrarlo de un clic.
///
/// Así que esto NO es un segundo banco: es un atajo a los mismos tres
/// métodos (`Balance`, `AbsorbPercent`, `WithdrawAll`). Las dos interfaces
/// muestran el mismo número porque leen el mismo lugar, que es la única
/// forma de que no puedan discrepar.
///
/// ====================== ESTA SI PAUSA, Y ESO SE PIDIO ======================
///
/// "Esta interfaz si funciona con pausa, se pausa el juego para usarla". Es
/// lo correcto para lo que hace: decidir un porcentaje y cobrar es una
/// cuenta, no una acción de pelea, y hacerla con goblins pegándote
/// convertiría una decisión en un trámite apurado.
///
/// La pausa se pide por `GameplayTimeScale` y no escribiendo `Time.timeScale`
/// a mano: ese embudo lleva la cuenta de quién la pidió, así que cerrar esta
/// ventana no despausa un juego que además tenía la tienda abierta.
/// </summary>
public class EnergyCenterBankPanel : MonoBehaviour
{
    /// <summary>Lo consulta `FullScreenPanels.ContentWindowOpen` para que el
    /// minimapa, la torre y los objetivos se escondan mientras está.</summary>
    public static bool IsOpen { get; private set; }

    private static EnergyCenterBankPanel current;

    private const float BoxWidth = 300f;
    private const float BoxHeight = 214f;

    // ====================== LA MISMA HOJA QUE LOS OBJETIVOS ======================
    //
    // Pedido: "mejorar diseño y ux de interfaz del banco del mundo que se
    // abre al dar clic abajo a la derecha en el contador de monedas: no se
    // entiende muy bien el propósito ni cómo funciona o se configura,
    // meterlo en estilo de hoja vieja color caqui, algo así como la hoja de
    // los objetivos en estilo de diseño homologado".
    //
    // Así que la tinta sale de donde ya sale la del libro y la de la lista de
    // objetivos (`AbilityBookWindow`), y el fondo es la misma hoja suelta
    // (`BookPageSpriteFactory.LooseSheet`). Homologado quiere decir
    // exactamente eso: no un caqui parecido, el mismo.
    private static readonly Color Backdrop = new Color(0.03f, 0.04f, 0.08f, 0.82f);
    private static readonly Color Gold = AbilityBookWindow.Heading;
    private static readonly Color Ink = AbilityBookWindow.Ink;
    private static readonly Color InkSoft = AbilityBookWindow.InkSoft;

    private Text balanceLabel;
    private Text percentLabel;
    private GameObject withdrawButton;

    public static void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    public static void Open()
    {
        if (IsOpen) return;

        // NO SE APILA SOBRE OTRA VENTANA. Dos pantallas pausadas encima de
        // la otra es exactamente el defecto que se reporto con el game over
        // y la ruleta de huevos; no hace falta volver a crearlo acá.
        if (FullScreenPanels.AnyOpen || FullScreenPanels.ContentWindowOpen) return;

        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null) return;

        GameObject host = new GameObject("BancoDelCentro", typeof(RectTransform));
        host.transform.SetParent(canvasObj.transform, false);

        current = host.AddComponent<EnergyCenterBankPanel>();
        IsOpen = true;

        current.Build(host);

        // Por encima del mundo y delante de lo que ya estaba en el lienzo,
        // igual que el resto de la interfaz armada por código.
        UiAboveWorld.Ensure();
        host.transform.SetAsLastSibling();

        GameplayTimeScale.RequestPause(current);
    }

    public static void Close()
    {
        if (!IsOpen || current == null) return;

        GameplayTimeScale.Release(current);
        IsOpen = false;

        Destroy(current.gameObject);
        current = null;
    }

    /// <summary>La pausa no sobrevive a su dueño. Si algo destruye esta
    /// ventana por fuera —un cambio de nivel, la muerte del jugador—, soltar
    /// la pausa acá evita dejar el juego congelado sin nadie que lo
    /// despause.</summary>
    private void OnDestroy()
    {
        if (current != this) return;

        GameplayTimeScale.Release(this);
        IsOpen = false;
        current = null;
    }

    private void Build(GameObject host)
    {
        RectTransform rect = host.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        // EL FONDO ATRAPA LOS CLICS. Sin él, un clic al lado de la ventana
        // llegaría al gameplay de atrás: con el juego pausado no haría nada
        // visible, pero sí dispararía lo que lea el ratón sin mirar el reloj.
        Image dim = host.AddComponent<Image>();
        dim.color = Backdrop;

        GameObject box = NewUi("Recuadro", host.transform);
        RectTransform boxRect = box.GetComponent<RectTransform>();
        boxRect.anchorMin = boxRect.anchorMax = new Vector2(0.5f, 0.5f);
        boxRect.pivot = new Vector2(0.5f, 0.5f);
        boxRect.anchoredPosition = Vector2.zero;
        boxRect.sizeDelta = new Vector2(BoxWidth, BoxHeight);

        // EN NUEVE CORTES Y SIN TEÑIR, igual que la lista de objetivos: el
        // sprite ya trae su caqui, y pintarlo encima lo multiplicaria por
        // otro color y saldria otro papel.
        Image sheet = box.AddComponent<Image>();
        sheet.sprite = BookPageSpriteFactory.LooseSheet;
        sheet.type = Image.Type.Sliced;
        sheet.color = Color.white;

        // El mismo planeta que el Centro de verdad: el ícono del HUD y este
        // salen de `EarthSpriteFactory`, así que la ventana se lee como "esto
        // es del Centro" sin un título que lo explique.
        GameObject planet = NewUi("Planeta", box.transform);
        RectTransform planetRect = planet.GetComponent<RectTransform>();
        planetRect.anchorMin = planetRect.anchorMax = new Vector2(0.5f, 1f);
        planetRect.pivot = new Vector2(0.5f, 1f);
        planetRect.anchoredPosition = new Vector2(-96f, -10f);
        planetRect.sizeDelta = new Vector2(26f, 26f);

        Image planetImage = planet.AddComponent<Image>();
        planetImage.sprite = EnergyCenterBankHud.PlanetIcon;
        planetImage.raycastTarget = false;
        planetImage.preserveAspect = true;

        Label(box.transform, "LA ALCANCÍA DEL CENTRO", 14, FontStyle.Bold, Gold,
            new Vector2(0f, -14f), TextAnchor.MiddleCenter);

        // ====================== QUE DICE Y POR QUE ======================
        //
        // El reporte fue "no se entiende muy bien el propósito ni cómo
        // funciona o se configura". Y la ventana efectivamente no lo decía:
        // mostraba un saldo, un porcentaje y un botón, sin contar en ningún
        // lado de dónde sale ese saldo ni qué hace el porcentaje.
        //
        // Ahora lo dice en orden, de arriba hacia abajo: QUE ES, CUANTO HAY,
        // QUE HACER CON ESO, y recién al final el botón que lo cambia. Es el
        // orden en que alguien que abre esto por primera vez se hace las
        // preguntas.
        Label(box.transform,
            "El Centro se traga las monedas que pisa mientras rueda.\nAquí se guardan hasta que se las pidas.",
            10, FontStyle.Normal, InkSoft,
            new Vector2(0f, -32f), TextAnchor.UpperCenter);

        balanceLabel = Label(box.transform, string.Empty, 17, FontStyle.Bold, Gold,
            new Vector2(0f, -56f), TextAnchor.MiddleCenter);

        Label(box.transform, "CUÁNTO SE TRAGA", 11, FontStyle.Bold, Ink,
            new Vector2(0f, -102f), TextAnchor.MiddleCenter);

        percentLabel = Label(box.transform, string.Empty, 12, FontStyle.Bold, Ink,
            new Vector2(0f, -118f), TextAnchor.MiddleCenter);

        Label(box.transform,
            "Lo que no se traga, cae al suelo para ti.",
            10, FontStyle.Normal, InkSoft,
            new Vector2(0f, -134f), TextAnchor.MiddleCenter);

        // De a diez, igual que en el libro: un selector de uno en uno serían
        // cien clics para cruzar el rango, y entre 30 y 31 no hay diferencia.
        MiniGameButton.Build(box.transform, "Menos", "−10",
            new Vector2(0.5f, 1f), new Vector2(-74f, -156f), new Vector2(52f, 26f),
            MiniGameButton.PauseColor, () => Step(-10));

        MiniGameButton.Build(box.transform, "Mas", "+10",
            new Vector2(0.5f, 1f), new Vector2(74f, -156f), new Vector2(52f, 26f),
            MiniGameButton.PauseColor, () => Step(10));

        withdrawButton = MiniGameButton.Build(box.transform, "Cobrar", "COBRAR TODO",
            new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(148f, 26f),
            MiniGameButton.PauseColor, Withdraw);

        MiniGameButton.Build(box.transform, "Cerrar", "CERRAR",
            new Vector2(0.5f, 1f), new Vector2(0f, -180f), new Vector2(110f, 26f),
            MiniGameButton.ExitColor, Close);

        Write();
    }

    private void Step(int delta)
    {
        EnergyCenterBank.AbsorbPercent += delta;
        Write();
    }

    private void Withdraw()
    {
        if (EnergyCenterBank.Balance <= 0) return;

        EnergyCenterBank.WithdrawAll();
        Write();
    }

    /// <summary>Repinta los dos números. Se llama al abrir y después de cada
    /// botón: los dos salen de `EnergyCenterBank`, así que no hay forma de
    /// que la ventana muestre algo distinto de lo que el banco tiene.</summary>
    private void Write()
    {
        if (balanceLabel != null)
            balanceLabel.text = "Guardado: " + EnergyCenterBank.Balance;

        if (percentLabel != null)
            percentLabel.text = "Se queda con el " + EnergyCenterBank.AbsorbPercent + "%";

        // Sin nada guardado el botón no se puede apretar: un "COBRAR TODO"
        // que no cobra nada se lee como que el banco está roto.
        if (withdrawButton == null) return;

        Button button = withdrawButton.GetComponent<Button>();
        if (button != null) button.interactable = EnergyCenterBank.Balance > 0;
    }

    private static GameObject NewUi(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private static Text Label(Transform parent, string text, int size,
        FontStyle style, Color color, Vector2 position, TextAnchor anchor)
    {
        GameObject obj = NewUi("Texto", parent);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(BoxWidth - 24f, 22f);

        Text label = obj.AddComponent<Text>();
        label.font = UiFont.Pixel;
        label.fontSize = size;
        label.fontStyle = style;
        label.color = color;
        label.alignment = anchor;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;

        return label;
    }
}
