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

    /// <summary>De pico a pico. Con 80 puntos entran diente y medio en la
    /// ventana, que es lo que hace que se lea "una montaña" y no una rampa
    /// infinita ni una sierra de juguete.</summary>
    private const float ToothWidth = 80f;

    private const float Width = 120f;

    /// <summary>Cuanto sube la cima sobre el valle.</summary>
    private const float Amplitude = 22f;

    /// <summary>A que altura del recuadro queda el valle.</summary>
    private const float ValleyY = 5f;

    /// <summary>Donde se queda el planeta, en fraccion del ancho. Un poco a
    /// la izquierda del centro: deja ver hacia donde va.</summary>
    private const float EarthX = 0.42f;

    private const float EarthRadius = 9f;

    /// <summary>Grosor de la linea de la montaña.</summary>
    private const float LineThickness = 2.5f;

    /// <summary>Desde que altura la punta va nevada, en fraccion de la
    /// amplitud. Con 0.72 la nieve es la punta y no media montaña.</summary>
    private const float SnowFrom = 0.72f;

    /// <summary>Cuanto se corre el cielo respecto de la montaña. Las
    /// estrellas estan lejisimos: si corrieran igual, el fondo se leeria
    /// pegado a la montaña como un telon pintado.</summary>
    private const float SkyParallax = 0.12f;

    private const int StarCount = 22;

    /// <summary>Separacion con el walkie talkie.</summary>
    private const float GapFromRadio = 8f;

    private static readonly Color LineColor = new Color(0.56f, 0.66f, 0.91f);
    private static readonly Color SnowColor = new Color(0.97f, 0.99f, 1f);

    /// <summary>El agua de la imagen que mando el usuario, de arriba a abajo.
    /// Turquesa profundo arriba y mas claro abajo, que es como se ve el fondo
    /// del mar cuando se acerca.</summary>
    private static readonly Color WaterTop = new Color(0.07f, 0.44f, 0.50f);
    private static readonly Color WaterBottom = new Color(0.17f, 0.74f, 0.69f);

    private static EarthPulseMini instance;

    private RectTransform root;
    private PulseScene scene;
    private RectTransform earth;

    internal static void Ensure()
    {
        if (instance != null) return;

        RectTransform radio = WalkieTalkieMini.MiniRect;
        if (radio == null) return;

        GameObject host = new GameObject("PulsoDeLaTierra", typeof(RectTransform));
        host.transform.SetParent(radio.parent, false);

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
        RectTransform radio = WalkieTalkieMini.MiniRect;
        if (radio == null) return;

        // SE PREGUNTA, NO SE CALCULA: la miniatura se mueve sola segun cuanto
        // crezca el selector de flechas y cuanto estorbe la torre (ver
        // `WalkieTalkieMini.FollowArrowHud`). Repetir esa cuenta aca seria
        // tener dos versiones de la misma medida esperando a desacomodarse.
        bool visible = radio.gameObject.activeInHierarchy;
        if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
        if (!visible) return;

        Vector2 at = radio.anchoredPosition;
        root.sizeDelta = new Vector2(Width, radio.sizeDelta.y);
        root.anchoredPosition =
            new Vector2(at.x + radio.sizeDelta.x + GapFromRadio, at.y);

        float scroll = ScrollNow();
        float x = Width * EarthX;

        // EL PLANETA SE APOYA, NO SE ANIMA. Su altura es la de la montaña
        // debajo de el, mas su radio: el punto de contacto es el dibujo.
        earth.anchoredPosition =
            new Vector2(x, SurfaceAt(x, scroll) + EarthRadius);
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

    /// <summary>La montaña y las estrellas, en una sola malla.
    ///
    /// Van juntas porque las dos dependen del mismo corrimiento y las dos son
    /// lineas y puntos sueltos: separarlas serian dos `Graphic` recorriendo el
    /// mismo numero.</summary>
    private sealed class PulseScene : MaskableGraphic
    {
        private readonly Vector2[] stars = new Vector2[StarCount];
        private readonly float[] starPhase = new float[StarCount];

        protected override void Awake()
        {
            base.Awake();

            // SEMILLA FIJA: el cielo tiene que ser el mismo cada partida. Con
            // `Random` a secas, las estrellas se reacomodan en cada nivel y la
            // ventana se lee como si parpadeara entera.
            System.Random dado = new System.Random(20261222);
            for (int i = 0; i < StarCount; i++)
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
            float scroll = ScrollNow();

            DrawStars(vertices, r, scroll);
            DrawMountain(vertices, r, scroll);
        }

        private void DrawStars(VertexHelper vertices, Rect r, float scroll)
        {
            float corrido = scroll * SkyParallax;

            for (int i = 0; i < StarCount; i++)
            {
                float x = Mathf.Repeat(stars[i].x * r.width - corrido, r.width);

                // Las estrellas viven ARRIBA de la montaña. Abajo quedarian
                // tapadas por la linea o, peor, se verian bajo tierra.
                float y = ValleyY + Amplitude * 0.55f
                    + stars[i].y * (r.height - ValleyY - Amplitude * 0.55f - 2f);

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
            float desde = -ToothWidth;
            float primero = Mathf.Floor((desde + scroll) / (ToothWidth * 0.5f))
                * (ToothWidth * 0.5f) - scroll;

            float nieve = ValleyY + Amplitude * SnowFrom;

            for (float x = primero; x < r.width + ToothWidth; x += ToothWidth * 0.5f)
            {
                float x2 = x + ToothWidth * 0.5f;
                Vector2 a = new Vector2(x, SurfaceAt(x, scroll));
                Vector2 b = new Vector2(x2, SurfaceAt(x2, scroll));

                Segment(vertices, r, a, b, LineColor);

                // LA NIEVE ES LA MISMA LINEA, repintada desde donde empieza la
                // altura de nieve hasta la punta. Cortando el tramo en ese
                // punto exacto, la union no se ve: son colineales.
                if (Mathf.Max(a.y, b.y) <= nieve) continue;

                float t = Mathf.InverseLerp(a.y, b.y, nieve);
                Vector2 corte = Vector2.Lerp(a, b, Mathf.Clamp01(t));

                Segment(vertices, r, a.y > b.y ? a : b, corte, SnowColor);
            }
        }

        private void Segment(VertexHelper vertices, Rect r, Vector2 a, Vector2 b,
            Color color)
        {
            Vector2 dir = b - a;
            float largo = dir.magnitude;
            if (largo < 0.001f) return;

            dir /= largo;
            Vector2 normal = new Vector2(-dir.y, dir.x) * (LineThickness * 0.5f);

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
}
