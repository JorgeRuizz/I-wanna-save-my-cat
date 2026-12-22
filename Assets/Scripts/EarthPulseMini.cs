using UnityEngine;
using UnityEngine.UI;

/// <summary>El pulso del Centro de la Tierra: el planeta subiendo y bajando
/// una montaña que corre, al lado del walkie talkie.
///
/// ====================== QUE SE PIDIO ======================
///
/// "Una pequeña animacion simulando el pulso del centro de la tierra: ira a
/// la derecha del walkie talkie justo de la misma altura (...) consiste
/// solamente en el centro de energia subiendo y bajando en intervalo de 6
/// segundos para cada subida y para cada bajada otros 6 (...) y al mismo
/// tiempo unas montañas sencillas, puede ser la pura linea pero que esten
/// nevadas en la punta, en loop recorriendose hacia la izquierda (...)
/// manteniendo la linea de la montaña todo el tiempo en contacto con el
/// centro de energia (...) y el fondo de este tono azulado como si fuera agua
/// pero al mismo tiempo el universo con estrellas".
///
/// ====================== EL CONTACTO NO SE AJUSTA: SE DEDUCE ======================
///
/// Lo unico que se anima es un numero, el corrimiento de la montaña. La
/// altura del planeta NO es una animacion aparte que haya que sincronizar con
/// ella: es la altura que tiene la montaña justo debajo del planeta, leida de
/// la misma funcion que dibuja la linea.
///
/// Por eso no puede despegarse ni hundirse —ni al cambiar los tiempos, ni al
/// cambiar el ancho del diente, ni con el juego a 20 cuadros—: no hay dos
/// animaciones que puedan desfasarse, hay una sola leida dos veces. Y "la
/// montaña se mueve en proporcion a lo que sube y baja el centro" deja de ser
/// algo que haya que calibrar, porque es la misma cuenta.
///
/// ====================== Y POR ESO EL RITMO SALE DEL ANCHO ======================
///
/// Si un diente de sierra mide `ToothWidth` y el ciclo tiene que durar doce
/// segundos (seis de subida y seis de bajada), entonces la montaña corre a
/// `ToothWidth / 12` puntos por segundo. No hay una velocidad que elegir.
public sealed class EarthPulseMini : MonoBehaviour
{
    // ====================== LOS TIEMPOS DEL PEDIDO ======================

    /// <summary>Seis segundos subiendo y seis bajando.</summary>
    private const float RiseSeconds = 6f;
    private const float CycleSeconds = RiseSeconds * 2f;

    // ====================== LA FORMA ======================

    private const float Width = 120f;

    /// <summary>Alto de la ventana.
    ///
    /// ERA EL DEL WALKIE TALKIE, cuando se colgaba de el. Ahora que vive al
    /// lado de los corazones es suyo: el panel de arriba se mide solo segun
    /// cuantas filas tenga, y atarle el alto a eso haria que el pulso cambiara
    /// de forma cada vez que al jugador le crece el HUD.</summary>
    private const float Height = 56f;

    private const float EarthRadius = 9f;

    /// <summary>Donde se queda el planeta, en fraccion del ancho. Un poco a
    /// la izquierda del centro: deja ver hacia donde va.</summary>
    private const float EarthX = 0.42f;

    // ====================== LA MONTAÑA LLENA LA VENTANA ======================
    //
    // Reportado: "sobra mucho espacio por arriba, quiero que abarque todo de
    // arriba abajo la montaña", y "se pueden hacer mas picudas, con una cuesta
    // mas empinada".
    //
    // LO QUE TIENE QUE ENTRAR ENTERO ES EL PLANETA, que ahora va CENTRADO en
    // la linea y no apoyado encima. Entonces el valle no puede estar mas abajo
    // que su radio —o el planeta se saldria por abajo en el valle— ni la cima
    // mas arriba que el alto menos su radio. Entre esas dos, toda la que haya:
    // de ahi salen estos numeros en vez de elegirse.
    //
    // Con eso el dibujo entero va de 1 a 55 sobre 56: el planeta es el que
    // toca arriba y abajo, que es lo que se pidio.

    /// <summary>A que altura del recuadro queda el valle: el radio del
    /// planeta, mas un punto de aire.</summary>
    internal const float ValleyY = EarthRadius + 1f;

    /// <summary>Cuanto sube la cima sobre el valle: todo lo que queda.</summary>
    internal const float Amplitude = Height - 2f * EarthRadius - 2f;

    /// <summary>De pico a pico.
    ///
    /// SALE DE LA PENDIENTE QUE SE QUIERE, no al reves. Un diente sube
    /// `Amplitude` en media vuelta, asi que para que la ladera vaya a 45
    /// grados —la del dibujo de referencia, y lo mas picudo que se lee bien a
    /// este tamaño— el diente tiene que medir dos amplitudes.
    ///
    /// Y no toca el ritmo: la montaña corre `ToothWidth / 12` por segundo, asi
    /// que el planeta sigue subiendo `Amplitude / 6` por segundo pase lo que
    /// pase con el ancho. El diente decide lo picudo; la amplitud, la
    /// velocidad.</summary>
    internal const float ToothWidth = Amplitude * 2f;

    /// <summary>Grosor de la linea de la montaña.</summary>
    internal const float LineThickness = 2.5f;

    /// <summary>Desde que altura la punta va nevada, en fraccion de la
    /// amplitud. Con 0.72 la nieve es la punta y no media montaña.</summary>
    internal const float SnowFrom = 0.72f;

    /// <summary>Cuanto se corre el cielo respecto de la montaña. Las
    /// estrellas estan lejisimos: si corrieran igual, el fondo se leeria
    /// pegado a la montaña como un telon pintado.</summary>
    internal const float SkyParallax = 0.12f;

    internal const int StarCount = 22;

    /// <summary>Separacion con el panel de los corazones.</summary>
    private const float GapFromHud = 8f;

    internal static readonly Color LineColor = new Color(0.56f, 0.66f, 0.91f);
    internal static readonly Color SnowColor = new Color(0.97f, 0.99f, 1f);

    /// <summary>El agua de la imagen que mando el usuario, de arriba a abajo.
    /// Turquesa profundo arriba y mas claro abajo, que es como se ve el fondo
    /// del mar cuando se acerca.</summary>
    private static readonly Color WaterTop = new Color(0.07f, 0.44f, 0.50f);
    private static readonly Color WaterBottom = new Color(0.17f, 0.74f, 0.69f);

    private static EarthPulseMini instance;

    private RectTransform root;
    private PulseScene scene;
    private RectTransform earth;

    /// <summary>Lo arma si no existe.
    ///
    /// ====================== NO DEPENDE DE QUE LA RADIO YA ESTE ======================
    ///
    /// La primera version pedia el recuadro del walkie talkie ACA, para
    /// colgarse de su padre, y si todavia no existia se iba sin armar nada —
    /// y como esto se llama una sola vez, no volvia a intentarlo nunca. Un
    /// "todavia no" que se convierte en "nunca" es la peor forma de fallar:
    /// no hay error, simplemente no aparece.
    ///
    /// Ahora busca su padre por su cuenta, igual que lo hace la miniatura
    /// (`UiFind.InCanvas("Player HUD")`), que ademas es el mismo padre — asi
    /// que las dos posiciones siguen siendo comparables. Donde pararse se
    /// resuelve despues, cuadro a cuadro, en `LateUpdate`.</summary>
    internal static void Ensure()
    {
        if (instance != null) return;

        GameObject canvasObject = GameObject.Find("Canvas");
        if (canvasObject == null) return;

        Transform parent = canvasObject.transform;
        GameObject playerHud = UiFind.InCanvas("Player HUD");
        if (playerHud != null) parent = playerHud.transform;

        GameObject host = new GameObject("PulsoDeLaTierra", typeof(RectTransform));
        host.transform.SetParent(parent, false);

        instance = host.AddComponent<EarthPulseMini>();
        instance.Build();
    }

    private void Build()
    {
        root = (RectTransform)transform;
        root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
        root.pivot = new Vector2(0f, 1f);

        // LO QUE CORRE SE RECORTA EN EL BORDE. La montaña se dibuja mas ancha
        // que la ventana a proposito —tiene que entrar y salir— y sin esto
        // asomaria por encima del walkie talkie.
        root.gameObject.AddComponent<RectMask2D>();

        GameObject water = new GameObject("Agua", typeof(RectTransform));
        water.transform.SetParent(root, false);
        var waterRect = (RectTransform)water.transform;
        waterRect.anchorMin = Vector2.zero;
        waterRect.anchorMax = Vector2.one;
        waterRect.offsetMin = waterRect.offsetMax = Vector2.zero;

        Image fondo = water.AddComponent<Image>();
        fondo.sprite = WaterSprite();
        fondo.type = Image.Type.Simple;
        fondo.raycastTarget = false;

        GameObject art = new GameObject("MontañaYEstrellas", typeof(RectTransform));
        art.transform.SetParent(root, false);
        var artRect = (RectTransform)art.transform;
        artRect.anchorMin = Vector2.zero;
        artRect.anchorMax = Vector2.one;
        artRect.offsetMin = artRect.offsetMax = Vector2.zero;

        scene = art.AddComponent<PulseScene>();
        scene.raycastTarget = false;

        GameObject planeta = new GameObject("Tierra", typeof(RectTransform));
        planeta.transform.SetParent(root, false);
        earth = (RectTransform)planeta.transform;
        earth.anchorMin = earth.anchorMax = Vector2.zero;
        earth.pivot = new Vector2(0.5f, 0.5f);
        earth.sizeDelta = Vector2.one * (EarthRadius * 2f);

        Image planetaArt = planeta.AddComponent<Image>();
        planetaArt.sprite = EarthSpriteFactory.Build(32,
            new Color(0.16f, 0.42f, 0.78f), new Color(0.27f, 0.62f, 0.34f));
        planetaArt.raycastTarget = false;
    }

    /// <summary>La altura de la montaña en un punto del recuadro.
    ///
    /// ES LA UNICA DEFINICION DE LA MONTAÑA. La dibuja `PulseScene` y la
    /// consulta el planeta para saber donde pararse — por eso el contacto es
    /// exacto siempre y no hay nada que sincronizar.</summary>
    internal static float SurfaceAt(float x, float scroll)
    {
        float t = Mathf.Repeat((x + scroll) / ToothWidth, 1f);

        // Diente de sierra: sube media vuelta y baja la otra media.
        float climb = t < 0.5f ? t * 2f : (1f - t) * 2f;

        return ValleyY + Amplitude * climb;
    }

    /// <summary>Cuanto se corrio la montaña. Sale del reloj y de los tiempos
    /// pedidos: un diente por ciclo.</summary>
    internal static float ScrollNow()
    {
        return Mathf.Repeat(Time.unscaledTime / CycleSeconds, 1f) * ToothWidth;
    }

    private void LateUpdate()
    {
        // ====================== AL LADO DE LOS CORAZONES ======================
        //
        // Pedido: "no me gusta donde esta, mejor que este a la derecha de los
        // hp bar".
        //
        // SE LE PREGUNTA AL PANEL, no se calcula: lo arma `TopHud` con un
        // `ContentSizeFitter`, asi que su ancho y su alto cambian con lo que
        // tenga adentro —una fila mas de flechas, un corazon mas— y repetir
        // esa cuenta aca serian dos medidas esperando a desacomodarse.
        //
        // SE ALINEA POR ABAJO. Las barras de vida son las filas de ABAJO del
        // panel (arriba estan los botones de pausa, tienda y guardado), asi
        // que pegando los dos bordes de abajo el pulso queda al lado de lo que
        // se pidio y no al lado de los botones.
        RectTransform panel = TopHud.PanelRect;
        if (panel == null) return;

        Vector2 at = panel.anchoredPosition;
        float panelHeight = panel.rect.height;

        root.sizeDelta = new Vector2(Width, Height);
        root.anchoredPosition = new Vector2(
            at.x + panel.rect.width + GapFromHud,
            at.y - panelHeight + Height);

        float scroll = ScrollNow();
        float x = Width * EarthX;

        // EL PLANETA VA CENTRADO EN LA LINEA, no apoyado encima.
        //
        // Reportado: "el centro no esta alineado con las montañas, deberia ir
        // centrado a las lineas, no por encima". Es ademas lo que muestra el
        // dibujo de referencia: la linea cruza el circulo por el medio.
        //
        // Y sigue sin animarse: su altura ES la de la montaña debajo de el,
        // leida de la misma funcion que la dibuja.
        earth.anchoredPosition = new Vector2(x, SurfaceAt(x, scroll));
    }

    // ====================== EL AGUA ======================

    private static Sprite waterSprite;

    private static Sprite WaterSprite()
    {
        if (waterSprite != null) return waterSprite;

        const int alto = 32;
        Texture2D tex = new Texture2D(1, alto, TextureFormat.RGBA32, false)
        {
            name = "AguaDelPulso",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        for (int y = 0; y < alto; y++)
        {
            tex.SetPixel(0, y, Color.Lerp(WaterBottom, WaterTop,
                y / (float)(alto - 1)));
        }

        tex.Apply();

        waterSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, alto),
            new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);

        return waterSprite;
    }
}

/// <summary>La montaña y las estrellas del pulso, en una sola malla.
///
/// ====================== AL LADO Y NO ADENTRO ======================
///
/// Vivia anidada dentro de `EarthPulseMini`. En todo el proyecto no hay un
/// solo `MonoBehaviour` anidado —el patron es el de `DashGhostFader`, que es
/// una clase mas en el mismo archivo— y un comportamiento que solo se puede
/// probar abriendo Unity no es lugar para averiguar si la excepcion funciona.
///
/// Van juntas porque las dos dependen del mismo corrimiento y las dos son
/// lineas y puntos sueltos: separarlas serian dos `Graphic` recorriendo el
/// mismo numero.</summary>
internal sealed class PulseScene : MaskableGraphic
{
    private readonly Vector2[] stars = new Vector2[EarthPulseMini.StarCount];
    private readonly float[] starPhase = new float[EarthPulseMini.StarCount];

    protected override void Awake()
    {
        base.Awake();

        // SEMILLA FIJA: el cielo tiene que ser el mismo cada partida. Con
        // `Random` a secas, las estrellas se reacomodan en cada nivel y la
        // ventana se lee como si parpadeara entera.
        System.Random dado = new System.Random(20261222);
        for (int i = 0; i < EarthPulseMini.StarCount; i++)
        {
            stars[i] = new Vector2((float)dado.NextDouble(),
                (float)dado.NextDouble());
            starPhase[i] = (float)dado.NextDouble() * Mathf.PI * 2f;
        }
    }

    private void Update()
    {
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vertices)
    {
        vertices.Clear();

        Rect r = rectTransform.rect;
        float scroll = EarthPulseMini.ScrollNow();

        DrawStars(vertices, r, scroll);
        DrawMountain(vertices, r, scroll);
    }

    private void DrawStars(VertexHelper vertices, Rect r, float scroll)
    {
        float corrido = scroll * EarthPulseMini.SkyParallax;

        for (int i = 0; i < EarthPulseMini.StarCount; i++)
        {
            float x = Mathf.Repeat(stars[i].x * r.width - corrido, r.width);

            // Las estrellas viven ARRIBA de la montaña. Abajo quedarian
            // tapadas por la linea o, peor, se verian bajo tierra.
            float y = EarthPulseMini.ValleyY + EarthPulseMini.Amplitude * 0.55f
                + stars[i].y * (r.height - EarthPulseMini.ValleyY - EarthPulseMini.Amplitude * 0.55f - 2f);

            float titila = 0.45f + 0.55f
                * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 1.3f + starPhase[i]));
            float lado = 0.7f + 0.5f * titila;

            Color32 tinte = new Color(1f, 1f, 1f, 0.35f + 0.5f * titila);
            Quad(vertices, r.xMin + x, r.yMin + y, lado, lado, tinte);
        }
    }

    private void DrawMountain(VertexHelper vertices, Rect r, float scroll)
    {
        // SE DIBUJA DE QUIEBRE A QUIEBRE, no muestreando: una sierra es
        // recta entre pico y valle, asi que cualquier muestreo intermedio
        // solo agrega vertices y redondea las puntas.
        float desde = -EarthPulseMini.ToothWidth;
        float primero = Mathf.Floor((desde + scroll) / (EarthPulseMini.ToothWidth * 0.5f))
            * (EarthPulseMini.ToothWidth * 0.5f) - scroll;

        float nieve = EarthPulseMini.ValleyY + EarthPulseMini.Amplitude * EarthPulseMini.SnowFrom;

        for (float x = primero; x < r.width + EarthPulseMini.ToothWidth; x += EarthPulseMini.ToothWidth * 0.5f)
        {
            float x2 = x + EarthPulseMini.ToothWidth * 0.5f;
            Vector2 a = new Vector2(x, EarthPulseMini.SurfaceAt(x, scroll));
            Vector2 b = new Vector2(x2, EarthPulseMini.SurfaceAt(x2, scroll));

            Segment(vertices, r, a, b, EarthPulseMini.LineColor);

            // LA NIEVE ES LA MISMA LINEA, repintada desde donde empieza la
            // altura de nieve hasta la punta. Cortando el tramo en ese
            // punto exacto, la union no se ve: son colineales.
            if (Mathf.Max(a.y, b.y) <= nieve) continue;

            float t = Mathf.InverseLerp(a.y, b.y, nieve);
            Vector2 corte = Vector2.Lerp(a, b, Mathf.Clamp01(t));

            Segment(vertices, r, a.y > b.y ? a : b, corte, EarthPulseMini.SnowColor);
        }
    }

    private void Segment(VertexHelper vertices, Rect r, Vector2 a, Vector2 b,
        Color color)
    {
        Vector2 dir = b - a;
        float largo = dir.magnitude;
        if (largo < 0.001f) return;

        dir /= largo;
        Vector2 normal = new Vector2(-dir.y, dir.x) * (EarthPulseMini.LineThickness * 0.5f);

        Vector2 origen = new Vector2(r.xMin, r.yMin);
        Vector2 p0 = origen + a - normal;
        Vector2 p1 = origen + a + normal;
        Vector2 p2 = origen + b + normal;
        Vector2 p3 = origen + b - normal;

        int i = vertices.currentVertCount;
        Color32 tinte = color;
        vertices.AddVert(p0, tinte, Vector2.zero);
        vertices.AddVert(p1, tinte, Vector2.zero);
        vertices.AddVert(p2, tinte, Vector2.zero);
        vertices.AddVert(p3, tinte, Vector2.zero);
        vertices.AddTriangle(i, i + 1, i + 2);
        vertices.AddTriangle(i, i + 2, i + 3);
    }

    private static void Quad(VertexHelper vertices, float cx, float cy,
        float halfW, float halfH, Color32 tinte)
    {
        int i = vertices.currentVertCount;
        vertices.AddVert(new Vector3(cx - halfW, cy - halfH), tinte, Vector2.zero);
        vertices.AddVert(new Vector3(cx - halfW, cy + halfH), tinte, Vector2.zero);
        vertices.AddVert(new Vector3(cx + halfW, cy + halfH), tinte, Vector2.zero);
        vertices.AddVert(new Vector3(cx + halfW, cy - halfH), tinte, Vector2.zero);
        vertices.AddTriangle(i, i + 1, i + 2);
        vertices.AddTriangle(i, i + 2, i + 3);
    }
}