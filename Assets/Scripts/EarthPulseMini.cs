using UnityEngine;
using UnityEngine.UI;

/// <summary>El pulso del Centro en el HUD. Cada ladera se recorre en seis segundos.</summary>
public sealed class EarthPulseMini : MonoBehaviour
{
    private const float RiseSeconds = 6f;
    private const float CycleSeconds = RiseSeconds * 2f;
    internal const int Width = 120;
    internal const int Height = 56;
    private const int EarthRadius = 9;
    private const float EarthX = 0.42f;
    // ====================== ARRIBA Y AL CENTRO ======================
    //
    // Antes esto se colgaba del panel de vida: cada cuadro leía
    // `TopHud.PanelRect` y se plantaba a su derecha. Funcionaba, pero ataba el
    // pulso a la forma y la posición de OTRO elemento — y lo dejaba lejos del
    // centro de atención, que es justo donde el jugador no mira cuando está
    // peleando.
    //
    // Ahora cuelga del borde de arriba por anclas, centrado: eso lo deja en su
    // sitio en cualquier resolución y proporción sin preguntarle nada a nadie
    // cada cuadro, y en móviles se corre lo que haga falta para no quedar
    // debajo de la muesca (ver `SafeAreaInsets`).
    private const float TopMargin = 10f;

    /// <summary>Cuanto crece el dibujo cuando lo golpean. Entra en la reserva
    /// de espacio para las alertas: si se reservara solo la altura en reposo,
    /// el empujón del golpe se metería en la franja de la alerta justo cuando
    /// las dos cosas están pasando a la vez.</summary>
    private const float HitScale = 1.12f;

    /// <summary>Lo que se corre hacia abajo al recibir el golpe, y lo que
    /// tarda en volver. Corto: es un golpe, no un rebote.</summary>
    private const float HitPunch = 7f;
    private const float HitSeconds = 0.28f;

    /// <summary>Cuanto se queda encendida la flecha desde el ULTIMO golpe.</summary>
    private const float ArrowSeconds = 3f;

    private static readonly Color HitRed = new Color(1f, 0.26f, 0.22f);

    /// <summary>En cuantos pedazos se parte el planeta al morir el Centro.</summary>
    private const int ExplosionPieces = 12;
    private const int ValleyY = EarthRadius + PulseScene.Inset;
    internal const int PeakY = Height - ValleyY;
    private const int Amplitude = PeakY - ValleyY;
    internal const int ToothWidth = 72;

    private static EarthPulseMini instance;
    private RectTransform root;
    private PulseScene scene;
    private RectTransform earth;
    private Image frameImage;
    private Color frameColor;
    private Canvas canvas;

    private RectTransform arrow;
    private Image arrowImage;
    private float arrowLeft;

    private float hitLeft;
    private Transform centerBody;

    // ====================== EL RELOJ ES PROPIO, Y SE PUEDE PARAR ======================
    //
    // Antes la animacion leia `Time.unscaledTime` directo. Alcanzaba mientras
    // el pulso solo tuviera que seguir corriendo en pausa, pero no deja hacer
    // lo que se pidio ahora: "cuando muera el centro tambien debe detenerse el
    // pulso de animarse (...) y al reaparecer el centro es que la animacion
    // sigue avanzando como de costumbre".
    //
    // "Sigue avanzando" es la palabra: con el reloj global, el Centro muerto
    // diez segundos volveria con las montañas diez segundos mas adelante —un
    // salto—. Con un reloj propio que se congela, vuelve exactamente donde
    // estaba.
    private float clock;
    private bool centerAlive = true;
    private bool explodedForDeath;

    /// <summary>Si el Centro esta vivo AHORA. Lo escribe `TopHud` cada cuadro.
    ///
    /// SE EMPUJA EN VEZ DE ESCUCHAR `OnDied`, y es a proposito: el Centro
    /// tambien REVIVE (la tienda, el gato, el respawn del nivel), y un evento
    /// de muerte no tiene su contrario. Preguntando por el estado cada cuadro,
    /// morir y volver son la misma linea.</summary>
    internal static void SetCenterAlive(bool alive)
    {
        if (instance == null) return;

        if (alive == instance.centerAlive) return;

        instance.centerAlive = alive;

        if (alive)
        {
            // Vuelve entero: el planeta se dibuja otra vez y la cuenta de la
            // explosion se rearma para la proxima.
            instance.explodedForDeath = false;
            if (instance.earth != null) instance.earth.gameObject.SetActive(true);
            return;
        }

        instance.hitLeft = 0f;
        instance.arrowLeft = 0f;
    }

    /// <summary>Le avisa que al Centro le pegaron. Lo llama `TopHud` desde
    /// `Health.OnDamaged` del Centro — y SOLO desde ahí: `OnHealthChanged`
    /// también se dispara al curarlo, y un destello rojo por recuperar vida
    /// diría exactamente lo contrario de lo que pasó.
    ///
    /// ES UN RELOJ, NO UNA CORRUTINA. Tres golpes seguidos reinician el mismo
    /// contador en vez de arrancar tres animaciones que se sumarían: el dibujo
    /// no puede quedar corrido ni con la escala acumulada, y ese es justo el
    /// defecto que se pidió evitar.</summary>
    internal static void NotifyCenterHit(Transform center)
    {
        if (instance == null) return;

        instance.hitLeft = HitSeconds;
        instance.arrowLeft = ArrowSeconds;
        instance.centerBody = center;
    }

    /// <summary>El Centro se murió o se fue: se apaga lo suyo sin dejar el
    /// dibujo corrido ni teñido.</summary>
    internal static void ForgetCenter()
    {
        if (instance == null) return;

        instance.hitLeft = 0f;
        instance.arrowLeft = 0f;
        instance.centerBody = null;
    }

    internal static bool TryGetRadioDock(out Vector2 socket, out float limitX, out float phase)
    {
        socket = Vector2.zero;
        limitX = phase = 0f;
        if (instance == null || !instance.isActiveAndEnabled || instance.root == null
            || MirrorShatterEffect.Active) return false;

        // La toma sigue al marco incluso durante el golpe. El límite de los controles
        // reserva la flecha girada y el golpe máximo, sin hacer saltar la lista.
        RectTransform rect = instance.root;
        Canvas c = instance.canvas;
        Camera camera = c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null;
        socket = RectTransformUtility.WorldToScreenPoint(camera,
            rect.TransformPoint(new Vector2(rect.rect.xMin, rect.rect.center.y)));
        Vector2 origin = RectTransformUtility.WorldToScreenPoint(camera, rect.position);
        float unit = (origin.x - socket.x) / (Width * 0.5f * rect.localScale.x);
        float arrowReach = 16f + (instance.arrow != null ? instance.arrow.sizeDelta.x * 0.71f : 0f);
        limitX = origin.x - Mathf.Max(Width * 0.5f * HitScale, Width * 0.5f + arrowReach) * unit;
        phase = Mathf.Repeat(instance.clock * 4f / RiseSeconds, 1f);
        return true;
    }

    internal static void Ensure()
    {
        if (instance != null) return;

        // ====================== POR ENCIMA DEL MENU DE PAUSA ======================
        //
        // Pedido: "al pausar o cuando sea game over hay que mover el menu o
        // reajustarlo para seguir mostrando el[pulso] durante la pausa, asi
        // player escucha canciones y mira el pulso actual de su centro de
        // energia".
        //
        // Se resuelve del lado del pulso y no moviendo los menus, que son
        // varios —la pausa, la tienda, el game over, los carteles— y cada uno
        // tendria que acordarse. Con un Canvas propio por encima del de los
        // menus (`TopmostCanvas.Order.Menu`), el pulso queda visible sobre
        // cualquiera de ellos sin que ninguno sepa que existe.
        //
        // `interactive: false` a proposito: el pulso no se toca, y un Canvas
        // que recibe clics por encima del menu le robaria los botones.
        Canvas topmost = TopmostCanvas.Get("CanvasPulsoDelCentro",
            TopmostCanvas.Order.Menu + 50, false);

        GameObject canvasObject = topmost != null
            ? topmost.gameObject
            : GameObject.Find("Canvas");

        if (canvasObject == null) return;

        // ====================== CUELGA DEL CANVAS, NO DEL PANEL DEL JUGADOR ======================
        //
        // Colgaba de "Player HUD", y eso tenia sentido mientras el pulso se
        // posicionaba leyendo `TopHud.PanelRect`: los dos vivian en el mismo
        // sistema de coordenadas y bastaba con sumar un desplazamiento.
        //
        // Con el pulso anclado al centro de arriba deja de servir, y de la peor
        // manera: las anclas son RELATIVAS AL PADRE, asi que (0.5, 1) dentro de
        // un panel chico pegado al borde izquierdo queda centrado EN ESE PANEL
        // — arriba a la izquierda de la pantalla, encima del retrato del mago,
        // de los interruptores de habilidades y de las barras de vida. Que es
        // exactamente lo que se reporto.
        //
        // El Canvas raiz SI mide la pantalla entera, asi que ahi (0.5, 1) es el
        // centro de arriba de verdad, en cualquier resolucion.
        Transform parent = canvasObject.transform;

        GameObject host = new GameObject("RelojDelPulso", typeof(RectTransform));
        host.transform.SetParent(parent, false);

        instance = host.AddComponent<EarthPulseMini>();
        instance.Build();
    }

    private void Build()
    {
        // El espejo sólo apaga el dibujo. El reloj debe seguir recibiendo LateUpdate
        // para poder encender el pulso y reconectar la radio al terminar la maldición.
        RectTransform host = (RectTransform)transform;
        host.anchorMin = Vector2.zero;
        host.anchorMax = Vector2.one;
        host.offsetMin = host.offsetMax = Vector2.zero;
        root = (RectTransform)new GameObject("PulsoDeLaTierra", typeof(RectTransform)).transform;
        root.SetParent(host, false);
        // Centrado arriba: ancla y pivote en el medio del borde superior, asi
        // que la posicion no depende del tamanio de la pantalla.
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
        root.pivot = new Vector2(0.5f, 1f);
        root.sizeDelta = new Vector2(Width, Height);
        root.gameObject.AddComponent<RectMask2D>();

        canvas = root.GetComponentInParent<Canvas>();

        frameImage = root.gameObject.AddComponent<Image>();
        AbilityHudArt.StylePlate(frameImage, AbilityHudArt.PlateOn, 1f);
        frameImage.raycastTarget = false;
        frameColor = frameImage.color;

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
        planetaArt.sprite.texture.filterMode = FilterMode.Point;
        planetaArt.raycastTarget = false;

        BuildArrow();
    }

    /// <summary>La flecha que apunta al Centro cuando no se lo ve.
    ///
    /// VA FUERA DE LA MASCARA, colgada del mismo padre que el pulso y no de
    /// él: `root` lleva un `RectMask2D`, asi que cualquier hijo que asome del
    /// recuadro se recorta — y una flecha que apunta hacia afuera asoma
    /// siempre. Por eso es hermana y se coloca sobre el centro del pulso a
    /// mano.</summary>
    private void BuildArrow()
    {
        GameObject obj = new GameObject("FlechaAlCentro", typeof(RectTransform));
        obj.transform.SetParent(root.parent, false);

        arrow = (RectTransform)obj.transform;
        arrow.anchorMin = arrow.anchorMax = root.anchorMin;
        arrow.pivot = new Vector2(0.5f, 0.5f);
        arrow.sizeDelta = new Vector2(22f, 22f);

        arrowImage = obj.AddComponent<Image>();
        arrowImage.sprite = QuickShopIconFactory.Spearhead(24, HitRed);
        arrowImage.raycastTarget = false;
        arrowImage.enabled = false;
    }

    // Tanto el relieve de la textura como el Centro leen esta misma curva.
    internal static float SurfaceAt(float x, float scroll)
    {
        float t = Mathf.Repeat((x + scroll) / ToothWidth, 1f);
        float climb = t < 0.5f ? t * 2f : (1f - t) * 2f;
        return ValleyY + Amplitude * climb;
    }

    private void LateUpdate()
    {
        // ====================== EL GOLPE, CON RELOJ SIN ESCALAR ======================
        //
        // El pedido pide que se vea "tambien si el gameplay esta ralentizado",
        // y con un minijuego abierto el mundo corre al 33%: con
        // `Time.deltaTime` el destello duraria casi un segundo en vez de un
        // cuarto. Y el pulso ya se animaba con el reloj sin escalar, asi que
        // es el mismo de siempre.
        float dt = Time.unscaledDeltaTime;
        if (hitLeft > 0f) hitLeft = Mathf.Max(0f, hitLeft - dt);
        if (arrowLeft > 0f) arrowLeft = Mathf.Max(0f, arrowLeft - dt);

        float hit = HitSeconds > 0f ? hitLeft / HitSeconds : 0f;

        // El margen de arriba, mas lo que la muesca del telefono se coma.
        float safeTop = canvas != null ? SafeAreaInsets.TopRight(canvas).y : 0f;

        // SE ESCRIBE SIEMPRE, no solo durante el golpe: asi vuelve EXACTO a su
        // sitio, a su color y a su escala cuando el golpe termina, en vez de
        // quedarse donde lo dejo la ultima animacion.
        // El pulso tambien se inclina. Vive en un Canvas de los de arriba, que
        // escala distinto al del juego, asi que el corrimiento se pide en las
        // unidades de ESTE Canvas (ver `HudLean.InCanvas`).
        root.anchoredPosition = new Vector2(
            HudLean.InCanvas(canvas),
            -(TopMargin + safeTop) - HitPunch * hit);
        root.localScale = Vector3.one * Mathf.Lerp(1f, HitScale, hit);

        if (frameImage != null)
        {
            frameImage.color = hit > 0f
                ? Color.Lerp(frameColor, HitRed, hit)
                : frameColor;
        }

        // ====================== CON EL ESPEJO ROTO, NO HAY PULSO ======================
        //
        // Pedido: "cuando se tiene un espejo roto con el efecto activo hay que
        // ocultar el pulso directamente, solo podra verse el pulso en gameplay
        // normal y minijuegos".
        //
        // Y es la decision correcta: el efecto del cristal roto se come la
        // pantalla entera con su rejilla de pedazos y su HUD de reparacion, que
        // ya reserva su propia franja de arriba. Dos cosas peleando por la
        // misma tira, una encima de la otra, no se leen ninguna.
        //
        // Se apaga el dibujo Y se suelta la franja: dejarla reservada haria
        // que las alertas siguieran bajando por un pulso que no esta.
        bool hidden = MirrorShatterEffect.Active;

        if (root.gameObject.activeSelf == hidden) root.gameObject.SetActive(!hidden);
        if (arrowImage != null && hidden && arrowImage.enabled) arrowImage.enabled = false;

        if (hidden)
        {
            BannerStack.PulseDropPixels = 0f;
            BannerStack.PulseWidthPixels = 0f;
            return;
        }

        // Y la franja que las alertas tienen que respetar: la altura del
        // recuadro CON su crecimiento, no la de reposo (ver `HitScale`), y EN
        // PIXELES — el pulso vive en otro Canvas que el de las alertas y los
        // dos escalan distinto. Ver `BannerStack.PulseDropPixels`.
        float scale = canvas != null ? canvas.scaleFactor : 1f;

        BannerStack.PulseDropPixels =
            (TopMargin + safeTop + Height * HitScale + 10f) * scale;

        // Y lo ancho que es, para que la franja solo empuje a quien le cae
        // debajo y no a los carteles de los costados. Ver `BannerStack`.
        BannerStack.PulseWidthPixels = Width * HitScale * scale;

        UpdateArrow(safeTop);

        // ====================== EL CENTRO MUERTO PARA EL PULSO ======================
        //
        // Y explota una sola vez. El reloj no avanza mientras tanto, asi que
        // las montañas y el planeta se quedan clavados donde estaban: el pulso
        // deja de latir porque el corazon que lo late no esta.
        if (!centerAlive)
        {
            if (!explodedForDeath)
            {
                explodedForDeath = true;
                Explode();
            }

            return;
        }

        clock += dt;

        float scroll = Mathf.Repeat(clock / CycleSeconds, 2f) * ToothWidth;
        float x = Width * EarthX;
        Vector2 position = new Vector2(x, SurfaceAt(x, scroll));
        earth.anchoredPosition = position;

        // ====================== Y EL PLANETA RUEDA ======================
        //
        // Pedido: que gire mientras avanza, "con sincronia y sentido en cuanto
        // a la velocidad del giro dependiendo de lo que tarda en completar los
        // pulsos (...) sincronizado todo con el avance hacia la izquierda de
        // las montañas".
        //
        // NO ES UNA VELOCIDAD DE GIRO APARTE, y ahi esta toda la sincronia: el
        // angulo sale del MISMO numero que mueve las montañas. Una rueda que
        // avanza `d` sobre el suelo gira `d / r` radianes, asi que el giro no
        // puede desfasarse del avance ni aunque se cambien los tiempos — si
        // mañana el pulso dura la mitad, el planeta gira el doble de rapido
        // solo.
        //
        // Con los numeros de hoy: el suelo corre 72 px cada 12 s (6 px/s) y el
        // planeta mide 9 de radio, asi que da una vuelta cada 9.4 s — un poco
        // mas rapido que el ciclo de subida y bajada, que es lo que hace que no
        // se lea como un dibujo pegado a la ladera.
        //
        // Se usa el recorrido SIN envolver (`clock`, no `scroll`) porque
        // `scroll` vuelve a cero cada dos dientes y eso daria un tiron en el
        // giro. El angulo es periodico de por si: no hace falta acotarlo.
        float travelled = clock / CycleSeconds * ToothWidth;
        earth.localRotation = Quaternion.Euler(0f, 0f,
            -travelled / EarthRadius * Mathf.Rad2Deg);

        scene.SetPulse(clock, scroll, position);
    }

    /// <summary>El Centro del dibujo revienta, igual que el del mundo.
    ///
    /// ES UI Y NO `ArrowFx`: las particulas del juego viven en el mundo y aca
    /// hace falta que vivan adentro del recuadro del pulso, que esta en un
    /// Canvas. Son `Image` cuadrados, el mismo pixel con el que esta dibujado
    /// todo lo demas de esta ventana.</summary>
    private void Explode()
    {
        if (earth == null) return;

        Vector2 from = earth.anchoredPosition;
        earth.gameObject.SetActive(false);

        for (int i = 0; i < ExplosionPieces; i++)
        {
            float angle = i * (360f / ExplosionPieces) + Random.Range(-12f, 12f);
            Vector2 direction = new Vector2(
                Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));

            GameObject piece = new GameObject("Esquirla", typeof(RectTransform));
            piece.transform.SetParent(root, false);

            var pieceRect = (RectTransform)piece.transform;
            pieceRect.anchorMin = pieceRect.anchorMax = Vector2.zero;
            pieceRect.pivot = new Vector2(0.5f, 0.5f);
            pieceRect.sizeDelta = Vector2.one * Random.Range(2f, 4f);
            pieceRect.anchoredPosition = from;

            Image art = piece.AddComponent<Image>();
            art.color = i % 3 == 0 ? HitRed : new Color(1f, 0.72f, 0.3f);
            art.raycastTarget = false;

            piece.AddComponent<PulseShard>().Launch(
                from, direction * Random.Range(14f, 30f));
        }
    }

    /// <summary>La flecha roja hacia el Centro, mientras el Centro no se vea.
    ///
    /// ====================== POR QUE SE PREGUNTA POR LA CAMARA Y NO POR LA DISTANCIA ======================
    ///
    /// "Fuera de la vista" no es "lejos": con la camara siguiendo al jugador,
    /// un Centro a seis celdas puede estar en pantalla o fuera segun hacia
    /// donde mire la camara y que tan ancha sea. Se le pregunta a la camara
    /// (`WorldToViewportPoint`), que es la unica que sabe de verdad que entra
    /// en el cuadro — y con eso la regla vale igual en cualquier resolucion.
    ///
    /// EL ANGULO SALE DEL JUGADOR, no de la camara: lo que el jugador necesita
    /// saber es hacia donde CAMINAR. Cubre los 360 grados porque es el angulo
    /// crudo del vector, sin recortes.</summary>
    private void UpdateArrow(float safeTop)
    {
        if (arrow == null || arrowImage == null) return;

        bool show = arrowLeft > 0f && centerBody != null && OffCamera(centerBody.position);

        if (!show)
        {
            if (arrowImage.enabled) arrowImage.enabled = false;
            return;
        }

        Transform player = PlayerAnchor();
        Vector2 from = player != null ? (Vector2)player.position : (Vector2)centerBody.position;
        Vector2 toCenter = (Vector2)centerBody.position - from;
        if (toCenter.sqrMagnitude < 0.0001f) return;

        float angle = Mathf.Atan2(toCenter.y, toCenter.x) * Mathf.Rad2Deg;

        // El dibujo de la punta de lanza apunta hacia ARRIBA, asi que se le
        // restan los 90 grados que separan "arriba" de "a la derecha".
        arrow.localRotation = Quaternion.Euler(0f, 0f, angle - 90f);

        // Pegada al costado del recuadro, del lado hacia el que apunta: asi no
        // tapa el dibujo del pulso y de paso refuerza la direccion.
        Vector2 dir = toCenter.normalized;
        arrow.anchoredPosition = new Vector2(
            dir.x * (Width * 0.5f + 16f),
            -(TopMargin + safeTop) - Height * 0.5f + dir.y * (Height * 0.5f + 6f));

        if (!arrowImage.enabled) arrowImage.enabled = true;
    }

    private static bool OffCamera(Vector3 worldPoint)
    {
        Camera camera = Camera.main;
        if (camera == null) return false;

        Vector3 view = camera.WorldToViewportPoint(worldPoint);

        return view.z < 0f || view.x < 0f || view.x > 1f || view.y < 0f || view.y > 1f;
    }

    private Transform cachedPlayer;

    private Transform PlayerAnchor()
    {
        if (cachedPlayer != null) return cachedPlayer;

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null) cachedPlayer = player.transform;

        return cachedPlayer;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;

        // La franja reservada se va con el: si no, las alertas seguirian
        // bajando por un pulso que ya no esta.
        BannerStack.PulseDropPixels = 0f;
        BannerStack.PulseWidthPixels = 0f;
    }
}

/// <summary>Ventana a la cordillera. El atlas se pinta una vez, después solo
/// se desplaza la zona visible de cada plano y se anima la luz.</summary>
internal sealed class PulseScene : MaskableGraphic
{
    internal const int Inset = 4;
    private const int ViewWidth = EarthPulseMini.Width - Inset * 2;
    private const int ViewHeight = EarthPulseMini.Height - Inset * 2;
    private const int FarPeriod = 64;
    private const int AtlasSize = ViewWidth + 2 * EarthPulseMini.ToothWidth;
    private const int Sky = 0;
    private const int Far = Sky + ViewHeight;
    private const int Ridge = Far + ViewHeight;
    private const int Foreground = Ridge + ViewHeight;
    private const int Halo = Foreground + ViewHeight;

    private static Texture2D atlas;
    private float time, scroll;
    private Vector2 center;

    public override Texture mainTexture
    {
        get
        {
            if (atlas == null) atlas = BuildAtlas();
            return atlas;
        }
    }

    internal void SetPulse(float time, float scroll, Vector2 position)
    {
        this.time = time;
        this.scroll = scroll;
        center = position;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vertices)
    {
        vertices.Clear();
        Rect r = rectTransform.rect;
        float left = r.xMin + Inset, bottom = r.yMin + Inset;
        Quad(vertices, left, bottom, ViewWidth, ViewHeight, 0, Sky);
        for (int i = 0; i < 7; i++)
        {
            float twinkle = Mathf.Sin(time * (2f * Mathf.PI / 3f) + i * 4.1f);
            int x = (i * 31 + 8) % 106 + 3;
            int y = (i * 11 + 12) % 17 + 28;
            Quad(vertices, left + x, bottom + y, 1, 1, 24, Halo, 0.7f + 0.3f * twinkle);
            if (twinkle > 0.6f)
                Quad(vertices, left + x - 1, bottom + y - 1, 3, 3, 26, Halo, twinkle);
        }

        // Una vuelta del fondo por cada dos cumbres, sin saltos al reiniciar.
        float farScroll = scroll * FarPeriod / (2f * EarthPulseMini.ToothWidth);
        Quad(vertices, left, bottom, ViewWidth, ViewHeight, farScroll, Far);
        Quad(vertices, left, bottom, ViewWidth, ViewHeight, scroll, Ridge);
        Quad(vertices, left, bottom, ViewWidth, ViewHeight, 0, Foreground);
        Quad(vertices, r.xMin + center.x - 10, r.yMin + center.y - 10, 20, 20, 0, Halo,
            0.89f + 0.11f * Mathf.Sin(time * Mathf.PI));
    }

    private static void Quad(VertexHelper mesh, float x, float y, int w, int h,
        float u, int v, float opacity = 1f)
    {
        float l = u / AtlasSize, b = (float)v / AtlasSize;
        float r = (u + w) / AtlasSize, t = (float)(v + h) / AtlasSize;
        int i = mesh.currentVertCount;
        Color32 tint = new Color32(255, 255, 255, (byte)(255f * opacity));
        mesh.AddVert(new Vector3(x, y), tint, new Vector2(l, b));
        mesh.AddVert(new Vector3(x, y + h), tint, new Vector2(l, t));
        mesh.AddVert(new Vector3(x + w, y + h), tint, new Vector2(r, t));
        mesh.AddVert(new Vector3(x + w, y), tint, new Vector2(r, b));
        mesh.AddTriangle(i, i + 1, i + 2);
        mesh.AddTriangle(i, i + 2, i + 3);
    }

    private static Color32 Ink(int rgb, byte alpha = 255)
    {
        return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, alpha);
    }

    private static Texture2D BuildAtlas()
    {
        var pixels = new Color32[AtlasSize * AtlasSize];
        for (int i = 0; i < AtlasSize; i++)
        {
            int x = i + Inset;
            // Se repite una franja al final para cruzar el límite sin costura.
            int ridge = Mathf.RoundToInt(EarthPulseMini.SurfaceAt(x, 0f));
            for (int row = 0; row < ViewHeight; row++)
            {
                int y = row + Inset;
                int index = row * AtlasSize + i;
                if (i < ViewWidth) pixels[index] = Night(x, y);
                pixels[index + Far * AtlasSize] = Horizon(x % FarPeriod, y);
                if (y <= ridge)
                    pixels[index + Ridge * AtlasSize] = Mountain(x, y, ridge);
            }
        }

        PaintForeground(pixels);
        PaintLights(pixels);
        var texture = new Texture2D(AtlasSize, AtlasSize, TextureFormat.RGBA32, false)
        {
            name = "PulsoCordillera",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private static Color32 Night(int x, int y)
    {
        int dx = x - 98, dy = y - 44;
        int d = dx * dx + dy * dy;
        if (d <= 22 && (dx - 2) * (dx - 2) + (dy - 2) * (dy - 2) > 17)
            return Ink(d > 16 ? 0xffc374 : 0xfff1be);
        if (d < 65) return Ink(0x37315d);

        // Bandas de luz y estrellas fijas, sin tocar el azar del juego.
        int star = (x * 239 + y * 317 + x * y * 13) % 197;
        if (star < 3) return Ink(star == 0 ? 0xd1e5ff : 0x747eb9);
        if (y >= 46) return Ink(0x100f27);
        if (y >= 40) return Ink(0x181738);
        if (y >= 35) return Ink(0x242250);
        if (y >= 29) return Ink(0x383268);
        if (y >= 24) return Ink(0x584478);
        return Ink(0x916082);
    }

    private static Color32 Horizon(int x, int y)
    {
        int west = 34 - Mathf.Abs(x - 17);
        int east = 29 - Mathf.Min(Mathf.Abs(x - 47), x + FarPeriod - 47) * 2 / 3;
        int height = Mathf.Max(west, east);
        if (y > height) return default(Color32);
        bool lit = west > east ? x < 17 : x >= 17 && x < 47;
        if (y >= height - 1 && y > 23) return Ink(0x9996c8);
        if (y >= 26 + (x / 3) % 4) return Ink(lit ? 0x8381b7 : 0x61659c);
        if (y >= 18) return Ink(lit ? 0x494580 : 0x323568);
        return Ink(0x282854);
    }

    private static Color32 Mountain(int x, int y, int top)
    {
        int period = EarthPulseMini.ToothWidth;
        int side = x % period - period / 2;
        int depth = top - y;
        int down = EarthPulseMini.PeakY - y;
        bool secondPeak = (x / period & 1) != 0;
        int fold = (secondPeak ? 1 : -1) * (down / 4 + (down / 7) % 2);
        bool lit = side < fold;
        // La línea de pulso recorre el filo. La nieve baja en lenguas
        // irregulares por las dos caras de cada cumbre.
        if (depth == 0) return Ink(y >= 34 ? 0xfffaf4 : 0x83e3ff);
        if (depth == 1) return Ink(y >= 34 ? 0xc7eeff : 0x4487bf);
        int tooth = Mathf.Abs((side + 40 + (secondPeak ? 3 : 0)) % 10 - 5);
        int snow = 29 + tooth + (side > 0 ? 2 : 0);
        if (y >= snow || (depth < 4 && y >= 28))
            return Ink(lit ? 0xe0f6ff : 0x87b5e8);
        if (y >= snow - 2) return Ink(lit ? 0x79a6da : 0x50669e);

        int seam = Mathf.Abs(side - fold);
        bool facet = seam < down / 6 || (seam > down / 3 && seam < down / 2);
        if (y < 11 + seam / 4) return Ink(0x181830);
        if (y < 19 + seam / 5) return Ink(lit && facet ? 0x343665 : 0x202040);
        if (lit) return Ink(facet ? 0x5269a3 : 0x3d508a);
        return Ink(facet ? 0x22244d : 0x303766);
    }

    // Siluetas cercanas en las orillas. El valle queda libre bajo el Centro.
    private static void PaintForeground(Color32[] pixels)
    {
        for (int x = Inset; x < EarthPulseMini.Width - Inset; x++)
        {
            int bank = Mathf.Max(0, 26 - Mathf.Min(x, EarthPulseMini.Width - x));
            int top = 5 + bank / 3 + (x / 3) % 2;
            for (int y = Inset; y <= top; y++)
                Front(pixels, x, y, y == top ? 0x28274b : 0x0d0c20);
        }
        Pine(pixels, 25, 8, 9);
        Pine(pixels, 90, 7, 7);
        Pine(pixels, 99, 9, 12);
        Pine(pixels, 110, 10, 19);

        string[] tower =
        {
            "......a......",
            "......tTTT...",
            "......tRRRTT.",
            "......tRr....",
            "......s......",
            "......s......",
            "iii..iii..iii",
            "ssm..ssm..ssm",
            "ssm..ssm..ssm",
            "sssssssssssss",
            ".mmmmmmeeeem.",
            "..sssmsssem..",
            "..mssmasssm..",
            "..sssRaRsmm..",
            "..sssRaRssm..",
            "..smsrrrssm..",
            "..ssssssmem..",
            ".sssssssssss.",
            ".smmssmsssme.",
            ".ssssmsmsssm.",
            ".ssmsmsmsssm.",
            ".ssssmsmsmsm.",
            ".sssssssssss."
        };
        for (int row = 0; row < tower.Length; row++)
        for (int col = 0; col < tower[row].Length; col++)
        {
            int rgb;
            switch (tower[row][col])
            {
                case 's': rgb = 0x100e24; break;
                case 'm': rgb = 0x4c4868; break;
                case 'e': rgb = 0x70658a; break;
                case 'T': rgb = 0xfa775d; break;
                case 'i': rgb = 0x8495c3; break;
                case 'a': rgb = 0xffde81; break;
                case 't': rgb = 0xc28452; break;
                case 'R': rgb = 0xc34a51; break;
                case 'r': rgb = 0x773349; break;
                default: continue;
            }
            Front(pixels, 7 + col, 31 - row, rgb);
        }
    }

    private static void Front(Color32[] pixels, int x, int y, int rgb)
    {
        if (x < Inset || x >= EarthPulseMini.Width - Inset) return;
        pixels[(Foreground + y - Inset) * AtlasSize + x - Inset] = Ink(rgb);
    }

    private static void Pine(Color32[] pixels, int x, int y, int height)
    {
        for (int i = 0; i < height; i++)
        {
            int half = i / 5 + (i % 5 + 1) / 2;
            for (int j = -half; j <= half; j++)
            {
                bool snow = i == 0 || (i % 5 == 3 && j < 0 && j < 2 - half);
                int rgb = snow ? 0x7c95bf : j == -half ? 0x404878 : 0x0c0a1c;
                Front(pixels, x + j, y + height - i, rgb);
            }
        }
    }

    private static void PaintLights(Color32[] pixels)
    {
        int start = Halo * AtlasSize;
        // Corona de contraste para que el planeta se distinga sobre nieve y roca.
        for (int y = 0; y < 20; y++)
        for (int x = 0; x < 20; x++)
        {
            int dx = x * 2 - 19, dy = y * 2 - 19;
            int d = dx * dx + dy * dy;
            if (d <= 244) pixels[start + y * AtlasSize + x] = Ink(0x0c122c);
            else if (d <= 299) pixels[start + y * AtlasSize + x] = Ink(0x8af7ff);
            else if (d <= 326) pixels[start + y * AtlasSize + x] = Ink(0x28bcff, 90);
        }
        pixels[start + 24] = Ink(0xfff5d8);
        for (int i = 0; i < 3; i++)
        {
            pixels[start + 26 + AtlasSize + i] = Ink(0x99d6ff);
            pixels[start + 27 + AtlasSize * i] = Ink(0x99d6ff);
        }
    }
}

/// <summary>
/// Una esquirla del planeta reventado, en coordenadas de interfaz.
///
/// VIVE SOLA, igual que las particulas del mundo (`ArrowFxParticle`): el
/// recuadro del pulso no tiene por que acordarse de cada pedazo, y el dia que
/// el Centro reviva mientras alguno sigue volando, ese pedazo termina su vuelo
/// y se va solo.
///
/// CON EL RELOJ SIN ESCALAR, porque esto puede pasar con el juego pausado —el
/// Centro puede morir y el jugador abrir el menu— y una explosion congelada a
/// medio camino se lee como que el juego se trabo.
/// </summary>
internal sealed class PulseShard : MonoBehaviour
{
    private const float Seconds = 0.55f;

    private RectTransform rect;
    private Image art;
    private Vector2 from;
    private Vector2 velocity;
    private float elapsed;

    internal void Launch(Vector2 origin, Vector2 initialVelocity)
    {
        rect = (RectTransform)transform;
        art = GetComponent<Image>();
        from = origin;
        velocity = initialVelocity;
    }

    private void Update()
    {
        if (rect == null) return;

        elapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(elapsed / Seconds);

        // Sale disparada y cae: la gravedad es lo que separa una explosion de
        // un destello.
        Vector2 at = from + velocity * (t * Seconds);
        at.y -= 40f * t * t;

        rect.anchoredPosition = at;

        if (art != null)
        {
            Color c = art.color;
            c.a = 1f - t;
            art.color = c;
        }

        if (t >= 1f) Destroy(gameObject);
    }
}
