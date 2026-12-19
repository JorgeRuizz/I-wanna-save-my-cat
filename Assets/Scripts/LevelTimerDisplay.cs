using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El cronómetro del nivel (`LevelTimer`) arriba a la derecha. Se arma 100%
/// por código (`RoundManager.Start()` lo agrega como componente solo, no hace
/// falta nada en el Editor ni un Prefab propio) y se cuelga del Canvas que ya
/// existe en la escena.
///
/// Antes era un `Text` suelto y pelado. Ahora sigue el mismo lenguaje visual
/// que el resto del HUD nuevo (`TopHud`/`QuickShopBar`/`MenuPanelUI`): panel
/// redondeado de `UIPanelFactory` haciendo de borde, relleno oscuro
/// translúcido adentro, un ícono a la izquierda (el reloj de
/// `QuickShopIconFactory`) y el número a la derecha. El panel se ajusta solo
/// al texto con un `ContentSizeFitter`, así que pasar de "09:59" a "109:59"
/// no lo desborda ni obliga a tocar un ancho a mano.
///
/// Los dos puntos PARPADEAN cada medio segundo. Es lo único que delata que el
/// reloj está corriendo si el jugador mira la pantalla un instante — con los
/// segundos solos hay que quedarse mirando un rato para notarlo.
/// </summary>
public class LevelTimerDisplay : MonoBehaviour
{
    [SerializeField] private Canvas canvas;
    [SerializeField] private Vector2 anchoredPosition = new Vector2(-14f, -14f);

    [Header("Panel")]
    [Tooltip("El Image de afuera hace de BORDE y el hijo de adentro, metido esta cantidad de píxeles, hace de relleno — dos rectángulos redondeados, mismo truco que usa MenuPanelUI para el contenedor del menú.")]
    [SerializeField] private float borderThickness = 2f;
    [SerializeField] private Color borderColor = new Color(0.75f, 0.68f, 0.35f, 0.9f);
    [SerializeField] private Color backgroundColor = new Color(0.05f, 0.05f, 0.08f, 0.82f);
    [SerializeField] private Vector2 padding = new Vector2(10f, 6f);
    [SerializeField] private float iconTextSpacing = 7f;

    [Header("Contenido")]
    [SerializeField] private int iconSize = 20;
    [SerializeField] private Color iconColor = new Color(0.95f, 0.85f, 0.45f);
    [SerializeField] private int fontSize = 22;
    [SerializeField] private Color textColor = Color.white;

    [Tooltip("Cada cuántos segundos se prenden/apagan los dos puntos. 0 los deja fijos.")]
    [SerializeField] private float colonBlinkInterval = 0.5f;

    private Text label;
    private Text deathLabel;

    private void Awake()
    {
        if (canvas == null)
        {
            GameObject canvasObj = GameObject.Find("Canvas");
            if (canvasObj != null) canvas = canvasObj.GetComponent<Canvas>();
        }

        if (canvas == null) return;

        Build();
    }

    private void Build()
    {
        GameObject panel = CreateUIObject("LevelTimer", canvas.transform);

        RectTransform panelRect = (RectTransform)panel.transform;
        panelRect.anchorMin = new Vector2(1f, 1f);
        panelRect.anchorMax = new Vector2(1f, 1f);
        panelRect.pivot = new Vector2(1f, 1f);
        panelRect.anchoredPosition = anchoredPosition;

        // ====================== LA PLACA DEL HUD NUEVO ======================
        //
        // Pedido: que el Timer deje de parecer heredado de la interfaz
        // anterior y se lea como parte del mismo conjunto que el container
        // de habilidades, el HUD del dado y el de la coneja.
        //
        // Los tres usan `AbilityHudArt.Plate`, asi que el Timer usa la misma
        // —en su version de nueve cortes, porque es ancho (ver
        // `AbilityHudArt.PlateStretched`)—. El rectangulo redondeado de
        // `UIPanelFactory` que tenia era el lenguaje viejo, y el relleno
        // oscuro de adentro deja de hacer falta: la placa ya trae el suyo
        // dibujado.
        Image border = panel.AddComponent<Image>();
        border.sprite = AbilityHudArt.PlateStretched;
        border.type = Image.Type.Sliced;
        border.color = AbilityHudArt.PlateOn;
        border.raycastTarget = false;

        // El panel se mide a partir de lo que tiene adentro, no al revés: con
        // un ancho fijo, un nivel que pase de la hora ("1:02:33") se saldría
        // del recuadro.
        HorizontalLayoutGroup layout = panel.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(
            Mathf.RoundToInt(padding.x), Mathf.RoundToInt(padding.x),
            Mathf.RoundToInt(padding.y), Mathf.RoundToInt(padding.y));
        layout.spacing = iconTextSpacing;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = panel.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        BuildFill(panel.transform);
        BuildIcon(panel.transform);
        BuildLabel(panel.transform);

        // ====================== Y LAS MUERTES, EN LA MISMA PLACA ======================
        //
        // Pedido: "a un lado del contador del tiempo (...) con su sprite de
        // calavera homologado al estilo y fusionado con el hud del timer".
        //
        // Fusionado de verdad: son dos hijos mas del MISMO grupo horizontal,
        // no una placa pegada al lado. El `ContentSizeFitter` que ya estaba
        // ensancha el recuadro solo, asi que no hay ningun ancho que
        // recalcular — y el dia que el contador pase de dos cifras, se
        // ensancha otra vez.
        BuildDeathIcon(panel.transform);
        BuildDeathLabel(panel.transform);
    }

    private void BuildDeathIcon(Transform parent)
    {
        GameObject obj = CreateUIObject("Calavera", parent);

        LayoutElement layout = obj.AddComponent<LayoutElement>();
        layout.preferredWidth = iconSize;
        layout.preferredHeight = iconSize;

        Image image = obj.AddComponent<Image>();
        image.sprite = QuickShopIconFactory.Skull(iconSize, iconColor);
        image.raycastTarget = false;
    }

    private void BuildDeathLabel(Transform parent)
    {
        GameObject obj = CreateUIObject("Muertes", parent);

        deathLabel = obj.AddComponent<Text>();
        deathLabel.font = UiFont.Pixel;
        deathLabel.fontSize = fontSize;
        deathLabel.fontStyle = FontStyle.Bold;
        deathLabel.color = textColor;
        deathLabel.alignment = TextAnchor.MiddleRight;
        deathLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        deathLabel.raycastTarget = false;
        deathLabel.text = "0";

        LayoutElement layout = obj.AddComponent<LayoutElement>();
        layout.preferredHeight = fontSize + 4f;

        // Dos cifras de ancho minimo: asi pasar de 9 a 10 no corre el reloj
        // de lugar.
        layout.minWidth = fontSize * 1.3f;
    }

    /// <summary>El relleno oscuro. Va estirado DENTRO del borde y excluido
    /// del layout (`ignoreLayout`): si no, el grupo horizontal lo trataría
    /// como una columna más y lo pondría al lado del ícono en vez de detrás
    /// de todo.</summary>
    private void BuildFill(Transform parent)
    {
        GameObject fill = CreateUIObject("Fondo", parent);

        RectTransform rect = (RectTransform)fill.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(borderThickness, borderThickness);
        rect.offsetMax = new Vector2(-borderThickness, -borderThickness);

        // El relleno queda apagado: la placa de arriba ya trae su fondo
        // dibujado, y pintarle otro encima taparia el borde.
        Image image = fill.AddComponent<Image>();
        image.sprite = AbilityHudArt.PlateStretched;
        image.type = Image.Type.Sliced;
        image.color = backgroundColor;
        image.enabled = false;
        image.raycastTarget = false;

        fill.AddComponent<LayoutElement>().ignoreLayout = true;
        fill.transform.SetAsFirstSibling();
    }

    private void BuildIcon(Transform parent)
    {
        GameObject obj = CreateUIObject("Reloj", parent);

        LayoutElement layout = obj.AddComponent<LayoutElement>();
        layout.preferredWidth = iconSize;
        layout.preferredHeight = iconSize;

        Image image = obj.AddComponent<Image>();
        image.sprite = QuickShopIconFactory.Clock(iconSize, iconColor);
        image.raycastTarget = false;
    }

    private void BuildLabel(Transform parent)
    {
        GameObject obj = CreateUIObject("Tiempo", parent);

        label = obj.AddComponent<Text>();
        label.font = UiFont.Pixel;
        label.fontSize = fontSize;
        label.fontStyle = FontStyle.Bold;
        label.color = textColor;
        label.alignment = TextAnchor.MiddleRight;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
        label.text = "00:00";

        LayoutElement layout = obj.AddComponent<LayoutElement>();
        layout.preferredHeight = fontSize + 4f;

        // Ancho mínimo fijo para que el panel no se encoja y se agrande cada
        // vez que cambia un dígito: a fuente no monoespaciada, un "1" mide
        // bastante menos que un "8", y sin esto el recuadro latiría solo.
        layout.minWidth = fontSize * 2.9f;
    }

    private void Update()
    {
        if (label == null) return;

        float elapsed = LevelTimer.ElapsedSeconds;

        int totalSeconds = Mathf.FloorToInt(elapsed);
        int hours = totalSeconds / 3600;
        int minutes = (totalSeconds % 3600) / 60;
        int seconds = totalSeconds % 60;

        bool showColon = colonBlinkInterval <= 0f
            || Mathf.FloorToInt(elapsed / colonBlinkInterval) % 2 == 0;

        // El separador se reemplaza por un espacio en vez de sacarse: si se
        // sacara, el texto se acortaría y los dígitos saltarían de lugar en
        // cada parpadeo.
        string colon = showColon ? ":" : " ";

        if (deathLabel != null)
        {
            // Se escribe solo cuando cambia: el reloj se reescribe cada
            // cuadro porque cambia cada cuadro, y las muertes no.
            string muertes = PlayerProgress.Deaths.ToString();
            if (deathLabel.text != muertes) deathLabel.text = muertes;
        }

        label.text = hours > 0
            ? $"{hours}{colon}{minutes:00}{colon}{seconds:00}"
            : $"{minutes:00}{colon}{seconds:00}";
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }
}
