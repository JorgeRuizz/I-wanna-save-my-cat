using UnityEngine;
using UnityEngine.UI;

/// <summary>Los siete pisos se recorren hacia abajo desde el tejado.
/// La altura y el acceso de la radio siguen anclados al minimapa.</summary>
public class TowerProgressHud : MonoBehaviour
{
    [Header("Ubicación")]
    [Tooltip("Nombre del objeto del minimapa en el Canvas — la torre se acomoda sola justo encima de él. Si no lo encuentra, usa Fallback Anchored Position.")]
    [SerializeField] private string minimapObjectName = "Minimap";
    [Tooltip("Aire entre el borde de arriba del minimapa y el zócalo de la torre.")]
    [SerializeField] private float gapAboveMinimap = 10f;
    [Tooltip("Dónde se pone el conjunto si no aparece el minimapa. La X es el CENTRO, por eso no es 10: es donde cae el centro del minimapa con su posición y tamaño por defecto (10 + 137/2 = 78.5). La Y es el borde de ABAJO DE LA LAVA — o sea el borde de arriba del minimapa (10 + 137) más el aire. La torre queda encima de la lava, no acá.")]
    [SerializeField] private Vector2 fallbackAnchoredPosition = new Vector2(78.5f, 157f);

    [Tooltip("Cuántos píxeles de pantalla mide cada píxel del sprite de la torre. La escena de 71×76 ocupa unos 135×144 puntos a escala 1.9.")]
    [SerializeField] private float pixelScale = 1.9f;

    [Tooltip("Cuántos píxeles del dibujo se hunde la torre en la lava. Un par alcanza: con 0 la torre queda APOYADA encima, y una línea perfecta entre dos sprites se lee como dos dibujos pegados. Hundida un poquito, se lee como plantada EN la lava.")]
    [SerializeField] private float towerSinkPixels = 2f;

    [Header("Ventanas")]
    [Tooltip("Color de un piso que todavía NO visitaste: morado apagado, el color de lo que sigue en manos del enemigo (misma familia que las partículas de las Grietas). Opaco a propósito — el brillo fuerte está reservado para el piso donde estás parado.")]
    [SerializeField] private Color litColor = new Color(0.78f, 0.43f, 1f);

    [Tooltip("Color del piso donde el jugador está peleando AHORA. Amarillo cálido, y no es un color cualquiera: es el mismo del halo del gatito rescatado, o sea el color del jugador. Una ventana amarilla significa literalmente \"acá estoy yo\".")]
    [SerializeField] private Color currentFloorColor = new Color(1f, 0.82f, 0.35f);
    [Tooltip("Qué tan grande es el resplandor alrededor de una ventana prendida, como múltiplo del tamaño de la ventana.")]
    [SerializeField] private float glowScale = 2.6f;
    [SerializeField] [Range(0f, 1f)] private float glowAlpha = 0.26f;

    [Tooltip("Cuánto más brilla el resplandor del piso actual respecto de los que todavía no visitaste. Es lo que lo hace saltar a la vista entre seis ventanas apagadas.")]
    [SerializeField] private float currentFloorGlowBoost = 2.4f;

    [Tooltip("El piso ACTUAL late despacio, para despegarse de los que ya quedaron atrás. 0 lo deja fijo como los demás.")]
    [SerializeField] [Range(0f, 0.6f)] private float currentFloorPulseAmount = 0.28f;
    [SerializeField] private float currentFloorPulseSpeed = 2.2f;

    private GameObject root;
    private RectTransform rootRect;

    /// <summary>El rectángulo de la torre, para quien tenga que no chocarse
    /// con ella.
    ///
    /// Lo pregunta la miniatura de la radio, que baja por la izquierda a
    /// medida que crece el selector de flechas y tiene a la torre esperándola
    /// abajo (ver `WalkieTalkieMini`). Se expone el RECTÁNGULO y no una
    /// altura: la torre se apoya sobre el minimapa, que se ancla abajo, y
    /// convertir esa altura a las coordenadas del que pregunta es cuenta
    /// suya.</summary>
    internal static RectTransform TowerRect { get; private set; }
    private TowerGround ground;
    private Image[] windowLights;
    private Image[] windowGlows;
    private Image[] windowCracks;

    private GameObject menuPanel;
    private GameObject shopPanel;

    private RectTransform minimapRect;
    private bool snappedToMinimap;

    private Image marker;
    private int activeWindow = -2;

    // En el tejado aún no se ha entrado en la torre. Tras el séptimo
    // piso quedan las siete ventanas rotas y desaparece el medallón.
    private static int CurrentWindow => TutorialLevel.IsActive
        ? TowerSpriteFactory.FloorCount
        : Mathf.Clamp(TowerSpriteFactory.FloorCount - FloorProgression.Floor,
            -1, TowerSpriteFactory.FloorCount - 1);

    private void Start()
    {
        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null)
        {
            enabled = false;
            return;
        }

        menuPanel = UiFind.InCanvas("MenuPanel");
        shopPanel = UiFind.InCanvas("ShopPanel");

        Build(canvasObj.transform);
        ApplyFloorLights(CurrentWindow);
    }

    private void Build(Transform canvas)
    {
        // La lava se crea PRIMERO y es hermana de la torre, no hija. Las dos
        // cosas importan:
        //
        // - Primero, porque en un Canvas el orden de creación es el orden de
        //   dibujado: así la torre tapa el borde de arriba de la lava donde se
        //   hunde, en vez de al revés.
        // - Hermana y no hija, porque el Graphic de un objeto se dibuja SIEMPRE
        //   por debajo de sus hijos (es lo que hace que las ventanas se vean
        //   sobre los ladrillos). De hija, la lava habría quedado pintada
        //   encima de la torre y no hay orden de hermanos que lo arregle.
        ground = TowerGround.Create(canvas, pixelScale);

        root = CreateUIObject("TorreDeProgreso", canvas);
        rootRect = root.GetComponent<RectTransform>();
        TowerRect = rootRect;

        // Mismo anclaje que el minimapa (abajo a la izquierda) para que los
        // dos se muevan juntos al cambiar el tamaño de la ventana.
        //
        // El pivot va ABAJO AL CENTRO: abajo porque la torre crece hacia
        // arriba (el zócalo es el punto fijo, así agregar pisos nunca la
        // despegaría del minimapa) y al centro en X porque la torre es más
        // angosta que el minimapa — con el pivot en la esquina izquierda
        // quedaban alineados por el borde y la torre se veía corrida hacia
        // la izquierda. Con el pivot centrado, centrarla es directamente
        // apuntar su X al centro del minimapa, y sigue centrada sola aunque
        // cambie `pixelScale`.
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.zero;
        rootRect.pivot = new Vector2(0.5f, 0f);
        PlaceAbove(fallbackAnchoredPosition.x, fallbackAnchoredPosition.y,
            TowerGround.PixelWidth * pixelScale);

        rootRect.sizeDelta = new Vector2(
            TowerSpriteFactory.CanvasWidth * pixelScale,
            TowerSpriteFactory.CanvasHeight * pixelScale);

        Image body = root.AddComponent<Image>();
        body.sprite = TowerSpriteFactory.Tower;
        body.raycastTarget = false;

        windowLights = new Image[TowerSpriteFactory.FloorCount];
        windowGlows = new Image[TowerSpriteFactory.FloorCount];
        windowCracks = new Image[TowerSpriteFactory.FloorCount];

        for (int i = 0; i < TowerSpriteFactory.FloorCount; i++)
        {
            BuildWindow(i);
        }

        marker = CreateUIObject("PisoActual", root.transform).AddComponent<Image>();
        marker.raycastTarget = false;
        SetupWindowRect(marker.rectTransform, Vector2.zero,
            TowerSpriteFactory.MarkerWidth * pixelScale, TowerSpriteFactory.MarkerHeight * pixelScale);
    }

    /// <summary>Arma el resplandor, la vidriera y las grietas de una ventana. Se crean para TODOS los pisos, incluso
    /// los apagados — prender uno después es solo cambiarle el alfa, no
    /// instanciar nada en pleno juego.</summary>
    private void BuildWindow(int floorIndex)
    {
        Vector2 centerPixels = TowerSpriteFactory.GetWindowCenterPixels(floorIndex);
        Vector2 anchored = centerPixels * pixelScale;

        float lightWidth = TowerSpriteFactory.WindowWidth * pixelScale;
        float lightHeight = TowerSpriteFactory.WindowHeight * pixelScale;

        GameObject glowObj = CreateUIObject("Resplandor" + (floorIndex + 1), root.transform);
        RectTransform glowRect = glowObj.GetComponent<RectTransform>();
        SetupWindowRect(glowRect, anchored, lightWidth * glowScale, lightHeight * glowScale);

        Image glow = glowObj.AddComponent<Image>();
        glow.sprite = GlowSpriteFactory.Halo;
        glow.raycastTarget = false;
        windowGlows[floorIndex] = glow;

        GameObject lightObj = CreateUIObject("Ventana" + (floorIndex + 1), root.transform);
        RectTransform lightRect = lightObj.GetComponent<RectTransform>();
        SetupWindowRect(lightRect, anchored, lightWidth, lightHeight);

        Image light = lightObj.AddComponent<Image>();
        light.sprite = TowerSpriteFactory.Glass;
        light.raycastTarget = false;
        windowLights[floorIndex] = light;

        // Las grietas van ENCIMA de la luz: cuando el piso se limpia, la luz
        // se apaga y queda el vidrio reventado sobre el hueco negro.
        GameObject crackObj = CreateUIObject("VidrioRoto" + (floorIndex + 1), root.transform);
        RectTransform crackRect = crackObj.GetComponent<RectTransform>();
        SetupWindowRect(crackRect, anchored, lightWidth, lightHeight);

        Image crack = crackObj.AddComponent<Image>();
        crack.sprite = TowerSpriteFactory.BrokenGlass;
        crack.raycastTarget = false;
        windowCracks[floorIndex] = crack;
    }

    /// <summary>Las ventanas se anclan a la ESQUINA de abajo a la izquierda
    /// de la torre, no al centro: así su posición es directamente la del
    /// píxel del sprite por la escala, sin tener que restar medio alto y
    /// medio ancho del contenedor en cada cuenta.</summary>
    private static void SetupWindowRect(RectTransform rect, Vector2 anchoredPosition, float width, float height)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = new Vector2(width, height);
    }

    private void Update()
    {
        if (root == null) return;

        TrySnapAboveMinimap();

        // ====================== Y TAMBIEN CON LA RULETA ======================
        //
        // Esta lista estaba escrita a mano y solo tenia el menu y la tienda,
        // asi que apostando el botin del piso la torre y su lava se quedaban
        // dibujadas encima de la ruleta. Es el mismo descuido que el minimapa
        // ya habia tenido, y por eso la lista vive en UN solo lado
        // (`FullScreenPanels.ContentWindowOpen`): la ventana que se agregue
        // maniana la heredan los tres sin que nadie se acuerde.
        bool paused = UiFind.AnyPanelOpen(menuPanel, shopPanel)
            || FullScreenPanels.ContentWindowOpen;
        if (root.activeSelf == paused)
        {
            root.SetActive(!paused);

            // La lava se esconde con la torre. Son dos objetos sueltos del
            // Canvas, así que no se apaga sola al apagar la torre.
            if (ground != null) ground.gameObject.SetActive(!paused);
        }

        if (paused) return;

        int current = CurrentWindow;
        if (current != activeWindow) ApplyFloorLights(current);

        PulseCurrentFloor();
    }

    /// <summary>Se acomoda sola justo encima del minimapa. Se hace en Update
    /// y no en Start a propósito: el minimapa también se arma por código en
    /// SU Start (ver `Minimap.BuildUI`), y entre dos Start no hay orden
    /// garantizado — si se buscara en Start podría todavía no existir. Una
    /// vez que lo encuentra, no vuelve a buscar.</summary>
    private void TrySnapAboveMinimap()
    {
        if (snappedToMinimap) return;

        if (minimapRect == null)
        {
            GameObject minimap = UiFind.InCanvas(minimapObjectName);
            if (minimap == null) return;

            minimapRect = minimap.GetComponent<RectTransform>();
            if (minimapRect == null)
            {
                snappedToMinimap = true;
                return;
            }
        }

        // El centro y el borde de arriba del minimapa se calculan teniendo en
        // cuenta SU pivot, no asumiendo que está en una esquina: así esto
        // sigue funcionando si algún día el minimapa se re-ancla distinto.
        float minimapCenterX = minimapRect.anchoredPosition.x
            + minimapRect.sizeDelta.x * (0.5f - minimapRect.pivot.x);
        float minimapTopY = minimapRect.anchoredPosition.y
            + minimapRect.sizeDelta.y * (1f - minimapRect.pivot.y);

        PlaceAbove(minimapCenterX, minimapTopY + gapAboveMinimap, minimapRect.sizeDelta.x);

        snappedToMinimap = true;
    }

    /// <summary>Apoya el conjunto sobre una línea del HUD: la lava se planta
    /// ahí y la torre queda parada encima.
    ///
    /// La lava se estira al ancho que se le pase —el del minimapa— porque el
    /// pedido era que midieran lo mismo. Su pivot está arriba al centro, así
    /// que su posición ES la superficie donde se apoya la torre, y de ahí sale
    /// todo lo demás sin más cuentas.</summary>
    private void PlaceAbove(float centerX, float bottomY, float width)
    {
        float groundHeight = 0f;

        if (ground != null)
        {
            ground.Fit(width);
            groundHeight = ground.ScreenHeight;

            ground.Rect.anchoredPosition = new Vector2(centerX, bottomY + groundHeight);
        }

        rootRect.anchoredPosition = new Vector2(
            centerX,
            bottomY + groundHeight - towerSinkPixels * pixelScale);
    }

    private void ApplyFloorLights(int currentIndex)
    {
        activeWindow = currentIndex;
        bool hasFloor = currentIndex >= 0 && currentIndex < TowerSpriteFactory.FloorCount;
        marker.enabled = hasFloor;
        if (hasFloor)
        {
            marker.sprite = TowerSpriteFactory.Marker(TowerSpriteFactory.FloorCount - currentIndex);
            // El arco ocupa la columna 9 del marcador (su centro está en la 20).
            Vector2 center = TowerSpriteFactory.GetWindowCenterPixels(currentIndex);
            marker.rectTransform.anchoredPosition = (center + new Vector2(11f, 0f)) * pixelScale;
        }

        Color transparent = new Color(0f, 0f, 0f, 0f);

        for (int i = 0; i < windowLights.Length; i++)
        {
            bool cleared = i > currentIndex;
            bool isCurrent = i == currentIndex;

            // Apagada = totalmente transparente, NO un color oscuro: el hueco
            // negro con su marco ya está dibujado en el sprite de la torre, y
            // taparlo con otro cuadrado solo lo ensuciaría.
            if (cleared)
            {
                windowLights[i].color = transparent;
                windowGlows[i].color = transparent;
                windowCracks[i].color = Color.white;
                continue;
            }

            Color color = isCurrent ? currentFloorColor : litColor;

            windowLights[i].color = color;

            // El piso actual además brilla bastante más: el resplandor es lo
            // que lo hace saltar a la vista entre seis ventanas apagadas.
            float alpha = isCurrent ? Mathf.Clamp01(glowAlpha * currentFloorGlowBoost) : glowAlpha;
            windowGlows[i].color = new Color(color.r, color.g, color.b, alpha);

            windowCracks[i].color = transparent;
        }
    }

    /// <summary>El piso que el jugador está por enfrentar —el más alto que
    /// todavía sigue prendido— late despacio, para despegarse de los que aún
    /// no tocó. Late el RESPLANDOR y no la luz de la ventana: si latiera la
    /// ventana, su borde dejaría de calzar con el hueco dibujado en el sprite
    /// y se vería como un parpadeo mal alineado.</summary>
    private void PulseCurrentFloor()
    {
        if (currentFloorPulseAmount <= 0f) return;

        int index = activeWindow;
        if (index < 0 || index >= windowGlows.Length) return;

        float pulse = 1f + Mathf.Sin(Time.unscaledTime * currentFloorPulseSpeed) * currentFloorPulseAmount;

        Color color = windowGlows[index].color;
        color.a = Mathf.Clamp01(glowAlpha * currentFloorGlowBoost * pulse);
        windowGlows[index].color = color;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }
}
