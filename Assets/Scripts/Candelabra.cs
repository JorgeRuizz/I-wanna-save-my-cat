using System.Collections;
using UnityEngine;

/// <summary>
/// El candelabro de una zona oscura: apagado hasta que el jugador lo encuentra
/// y paga. Encendido, se lleva la oscuridad de la habitación entera.
///
/// NUNCA PUEDE DEJAR AL JUGADOR TRABADO, y son cuatro cosas distintas las que
/// lo garantizan — no una buena intención:
///
/// 1. **Se puede encontrar a oscuras.** Apagado no está muerto: tiene una
///    brasa que respira, con su propia luz diminuta. Alcanza para verlo de
///    lejos como un punto naranja y no alcanza para iluminar nada. Una zona
///    oscura con un candelabro invisible sería una búsqueda a ciegas.
/// 2. **El jugador siempre ve dónde pisa**, porque lleva su propia luz (ver
///    `DarkLight`). La oscuridad estorba; no ciega.
/// 3. **Si no le alcanza la energía, el cartel lo dice con el número.** No se
///    queda sin responder: decir "faltan 40" es información, y no hacer nada es
///    un botón roto.
/// 4. **La zona se puede cruzar sin encenderlo.** Encender es una comodidad
///    que se compra, no un peaje: nada bloquea el paso y el candelabro no es
///    requisito de nada. Si el jugador decide atravesar la niebla a ciegas,
///    puede.
///
/// Y NO SE PONE CERCA DE UNA GRIETA, que es la otra mitad del pedido: una
/// Grieta ya tira luz eléctrica propia, así que un candelabro a su lado sería
/// vender luz donde ya hay. El filtro está en el generador, que es quien sabe
/// en qué zonas hay Grietas (ver `ProceduralLevelGenerator.PlaceDarkZones`).
///
/// EL PRECIO SUBE CON LA DIFICULTAD porque la luz vale lo que vale la pelea
/// que te ahorra: en Fácil es casi un detalle y en Difícil es una decisión
/// sobre la que hay que pensar.
/// </summary>
public class Candelabra : MonoBehaviour
{
    private const float InteractRange = 1.6f;
    private const KeyCode InteractKey = KeyCode.E;

    private static readonly Color Ember = new Color(1f, 0.52f, 0.16f);
    private static readonly Color Flame = new Color(1f, 0.82f, 0.38f);

    /// <summary>Lo que cuesta en Normal. Fácil paga la mitad y Difícil el
    /// doble.</summary>
    private const int BaseCost = 60;

    private DarkZone zone;
    private bool lit;

    /// <summary>Si este sitio ya venia encendido de antes de la recarga.</summary>
    private bool alreadyLit;
    private int cost;

    private SpriteRenderer body;
    private SpriteRenderer glow;
    private SpriteRenderer flash;
    private DarkLight ownLight;
    private TextMesh prompt;

    private Transform player;
    private float sparkTimer;

    /// <summary>La coneja puede priorizar candelabros apagados aunque
    /// `FogCloak` tenga ocultos sus sprites.</summary>
    public bool IsLit => lit;

    private static readonly System.Collections.Generic.List<Candelabra> activeStands =
        new System.Collections.Generic.List<Candelabra>();

    private void OnEnable() => activeStands.Add(this);
    private void OnDisable() => activeStands.Remove(this);

    // Sólo el pie (filas 23 a 25 de 27) ocupa suelo. El resto ya queda
    // delante del botín por GroundDepth y puede ocultar una moneda detrás.
    internal static bool OverlapsFoot(Vector2 ground, float halfWidth, float halfHeight)
    {
        foreach (var stand in activeStands)
        {
            if (stand == null || stand.body == null) continue;
            Bounds bounds = stand.body.bounds;
            float floorY = bounds.min.y + bounds.size.y * (2.5f / 27f);
            if (Mathf.Abs(ground.x - bounds.center.x) <= bounds.size.x * (6.5f / 27f) + halfWidth
                && Mathf.Abs(ground.y - floorY) <= bounds.size.y * (1.5f / 27f) + halfHeight)
                return true;
        }
        return false;
    }

    public static Candelabra Create(Vector2 at, DarkZone zone)
    {
        GameObject obj = new GameObject("Candelabro");
        obj.transform.position = new Vector3(at.x, at.y, 0f);

        Candelabra candelabra = obj.AddComponent<Candelabra>();
        candelabra.zone = zone;
        candelabra.Build();

        return candelabra;
    }

    private void Build()
    {
        cost = CostForDifficulty();

        // El candelabro no bloquea el paso, pero sí necesita una superficie
        // de impacto para que la flecha de Luz pueda encenderlo directamente.
        CircleCollider2D arrowTarget = gameObject.AddComponent<CircleCollider2D>();
        arrowTarget.isTrigger = true;
        arrowTarget.radius = 0.3f;

        // SI ESTE SITIO YA ESTABA ENCENDIDO, nace encendido.
        //
        // Se resuelve al final de `Build` (ver `RestoreIfAlreadyLit`) y no
        // aca: hacen falta los tres renderers ya creados para poder ponerlos en
        // su estado encendido, y encenderlo antes de tenerlos seria encenderlo
        // en el vacio.
        alreadyLit = CandelabraProgress.IsLit(transform.position);

        GameObject glowObj = new GameObject("Brillo");
        glowObj.transform.SetParent(transform, false);
        glowObj.transform.localScale = Vector3.one * UnlitHaloScale;

        glow = glowObj.AddComponent<SpriteRenderer>();
        glow.sprite = GlowSpriteFactory.Halo;
        glow.color = new Color(Ember.r, Ember.g, Ember.b, 0.55f);

        // El halo queda por encima de la malla de oscuridad (orden 7, ver
        // `DarkZone`), para que el candelabro se pueda encontrar en la niebla.
        glow.sortingOrder = 8;

        GameObject bodyObj = new GameObject("Cuerpo");
        bodyObj.transform.SetParent(transform, false);

        body = bodyObj.AddComponent<SpriteRenderer>();
        body.sprite = CandelabraSpriteFactory.Unlit;
        // El cuerpo comparte la banda de profundidad del jugador. Así la vela
        // no se dibuja siempre encima de él por tener prioridad fija.
        GroundDepth.Apply(body);

        // 0.8 DE CASILLA. El sprite mide una unidad exacta (16 pixeles a 16 de
        // densidad), asi que esto lo deja adentro de su cuadro con aire
        // alrededor. Antes estaba en 1.3 y se desbordaba de la casilla: se leia
        // como un mueble grande en vez de como un detalle de la sala.
        bodyObj.transform.localScale = Vector3.one * BodyScale;

        // EL DESTELLO, apagado hasta que se encienda. Se crea ahora y no al
        // encender para no armar un objeto en pleno momento de lucimiento.
        GameObject flashObj = new GameObject("Destello");
        flashObj.transform.SetParent(transform, false);
        flashObj.transform.localPosition = new Vector3(0f, 0.28f, 0f);

        flash = flashObj.AddComponent<SpriteRenderer>();
        flash.sprite = CandelabraSpriteFactory.Starburst;
        flash.color = new Color(1f, 1f, 1f, 0f);
        GroundDepth.Apply(flash);

        prompt = BuildPrompt();

        // La luz propia de la brasa: diminuta a propósito. Ver el punto 1 del
        // comentario de la clase — para VERLO, no para ver CON él.
        ownLight = DarkLight.Attach(gameObject, 1.1f, 0.5f);

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;
    }

    /// <summary>Cuanto de una casilla ocupa el cuerpo. Ver
    /// `CandelabraSpriteFactory`: el sprite mide una unidad exacta.</summary>
    private const float BodyScale = 0.8f;

    private const float UnlitHaloScale = 0.85f;
    private const float LitHaloScale = 1.7f;

    /// <summary>LATE Y GIRA DESPACIO, las dos cosas a la vez y con ritmos
    /// distintos.
    ///
    /// Un destello que solo late se ve como una luz parpadeando; uno que solo
    /// gira, como una rueda. Juntos —y con el giro mucho mas lento que el
    /// latido— se lee como lo que es: una llama viva vista desde arriba. Los
    /// numeros no son redondos entre si a proposito, para que el ciclo no se
    /// repita a ojo.</summary>
    private void AnimateFlash()
    {
        if (flash == null) return;

        float beat = 1f + Mathf.Sin(Time.time * 5.3f) * 0.18f;

        flash.transform.localScale = Vector3.one * (FlashScale * beat);
        flash.transform.localRotation = Quaternion.Euler(0f, 0f, Time.time * 18f);
        flash.color = new Color(1f, 1f, 1f, 0.7f + Mathf.Sin(Time.time * 3.7f) * 0.18f);
    }

    private const float FlashScale = 1.15f;

    private static int CostForDifficulty()
    {
        switch (GameDifficulty.Current)
        {
            case DifficultyLevel.Facil: return BaseCost / 2;
            case DifficultyLevel.Dificil: return BaseCost * 2;
            default: return BaseCost;
        }
    }

    private TextMesh BuildPrompt()
    {
        GameObject obj = new GameObject("Cartel");
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        obj.transform.localScale = Vector3.one * 0.1f;

        TextMesh text = obj.AddComponent<TextMesh>();
        text.text = "";
        text.font = UiFont.Pixel;
        text.color = Flame;
        text.fontSize = 32;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;

        MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
        if (renderer != null && text.font != null) renderer.material = text.font.material;
        // 12 y no 9: el cartel va con los demás carteles de mundo (que están en
        // 10), no con el cuerpo del candelabro.
        if (renderer != null) renderer.sortingOrder = 12;

        return text;
    }

    /// <summary>El jugador está lo bastante cerca como para comprarle la luz.
    ///
    /// SE EXTRAJO PORQUE AHORA LA PREGUNTA SE HACE DOS VECES: una para mostrar
    /// el cartel de "Encender (E)" y otra para decidir si el candelabro se ve
    /// en la niebla (ver `Start`). Las dos tienen que usar EXACTAMENTE la
    /// misma distancia: un candelabro que se ve pero no se puede encender —o
    /// al revés— es peor que uno invisible.</summary>
    private bool PlayerWithinReach()
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            player = playerObj != null ? playerObj.transform : null;
        }

        return player != null
            && Vector2.Distance(player.position, transform.position) <= InteractRange;
    }

    /// <summary>En la niebla, el candelabro está escondido hasta que lo tenés
    /// al alcance de la mano.
    ///
    /// ES LA REGLA MÁS RARA DE LAS TRES Y TIENE SU MOTIVO. A los enemigos los
    /// esconde la niebla a secas; a este lo esconde hasta que el jugador entra
    /// en su área de interacción. La diferencia es que un candelabro no se
    /// mueve y no ataca: si se viera de lejos, comprar la luz sería caminar
    /// hasta un punto marcado, y lo que se quiere es que haya que PALPAR la
    /// sala a oscuras hasta tropezárselo.
    ///
    /// NO ALCANZABA CON LA LUZ DEL JUGADOR. El mago lleva su propia antorcha
    /// de cuatro casillas de radio (ver `DarkLight`), así que una regla basada
    /// en iluminación lo habría revelado desde mucho más lejos que el alcance
    /// de uso. Por eso la condición es la distancia de interacción y no la
    /// luz: son las dos cosas que se pidió que coincidan.
    ///
    /// Y UNA VEZ ENCENDIDO SE VE SIEMPRE: `lit` manda sobre todo lo demás,
    /// porque un candelabro prendido es justamente lo que apaga la niebla de
    /// la sala.</summary>
    private void Start()
    {
        FogCloak.Ensure(gameObject).RevealWhen(() => lit || PlayerWithinReach());

        // SE RESTAURA EN `Start` Y NO EN `Build`, y el motivo es la zona
        // oscura: `zone.Clear()` la levanta, y la zona tiene que existir y
        // estar armada para que levantarla signifique algo. `Build` corre
        // dentro de `Create`, antes de que nadie haya terminado de armarse.
        if (alreadyLit) RestoreAlreadyLit();
    }

    /// <summary>Deja el candelabro como si ya lo hubieran encendido, sin
    /// cobrar, sin fanfarria y sin cartel.
    ///
    /// NADA DE CELEBRACION: el jugador ya pagó esta luz en su momento, y
    /// volverle a anunciar "LA SALA RESPIRA" cada vez que muere convertiría un
    /// progreso conservado en un aviso repetido. Se enciende y ya.</summary>
    private void RestoreAlreadyLit()
    {
        lit = true;

        if (prompt != null) prompt.text = "";
        if (body != null) body.sprite = CandelabraSpriteFactory.Lit;
        if (glow != null)
        {
            glow.color = new Color(Flame.r, Flame.g, Flame.b, 0.8f);
            glow.transform.localScale = Vector3.one * LitHaloScale;
        }

        if (zone != null) zone.Clear();
    }

    private void Update()
    {
        AnimateEmber();

        if (lit) return;

        // La búsqueda del jugador vive ahora adentro de `PlayerWithinReach`,
        // que es el único lugar que la necesita. Acá había una copia que hacía
        // lo mismo y volvía temprano: sin jugador, `PlayerWithinReach` ya
        // devuelve false y el cartel se apaga igual.
        bool near = PlayerWithinReach();

        prompt.text = near ? PromptText() : "";

        if (!near) return;
        if (SaveSlotPanel.IsNamingRun || !Input.GetKeyDown(InteractKey)) return;

        // Ver el punto 3 del comentario de la clase: si no alcanza, se dice.
        if (!Currency.TrySpend(cost))
        {
            prompt.text = "Faltan " + (cost - Currency.Amount) + " de energía";
            return;
        }

        StartCoroutine(LightUp());
    }

    private string PromptText()
    {
        return "Encender (E) · " + cost + " de energía\nFlecha de luz también lo enciende";
    }

    /// <summary>La brasa respira apagada y la llama late encendida. Es la
    /// misma animación con dos tamaños: lo que cambia es cuánto.</summary>
    private void AnimateEmber()
    {
        if (glow == null) return;

        float speed = lit ? 4.5f : 2.2f;
        float amount = lit ? 0.22f : 0.12f;
        float baseScale = lit ? LitHaloScale : UnlitHaloScale;

        float pulse = 1f + Mathf.Sin(Time.time * speed) * amount;
        glow.transform.localScale = Vector3.one * (baseScale * pulse);

        if (!lit) return;

        if (body != null)
        {
            Sprite candle = CandelabraSpriteFactory.Burning(Time.time);
            if (body.sprite != candle) body.sprite = candle;
        }
        AnimateFlash();

        sparkTimer -= Time.deltaTime;
        if (sparkTimer > 0f) return;

        sparkTimer = Random.Range(0.12f, 0.3f);

        // Pavesas subiendo: el candelabro encendido tiene que seguir vivo en
        // pantalla, no quedarse como un sprite más una vez pagado.
        ArrowFx.Burst((Vector2)transform.position + Vector2.up * 0.5f, 1, Ember, 0.08f, 0.6f, 0.3f);
    }

    private IEnumerator LightUp()
    {
        lit = true;
        prompt.text = "";

        // QUEDA ANOTADO QUE ESTE SITIO YA ESTA ENCENDIDO. La tecla R recarga la
        // escena y el candelabro se reconstruye: sin esto, la sala que el
        // jugador PAGO por iluminar volvia a oscurecerse. Ver
        // `CandelabraProgress`.
        CandelabraProgress.SetLit(transform.position);

        if (body != null) body.sprite = CandelabraSpriteFactory.Lit;
        if (glow != null) glow.color = new Color(Flame.r, Flame.g, Flame.b, 0.8f);
        if (flash != null) flash.color = new Color(1f, 1f, 1f, 1f);

        ArrowFx.Burst(transform.position, 22, Flame, 0.13f, 0.7f, 1.3f);

        CameraFollow camera = FindObjectOfType<CameraFollow>();
        if (camera != null) camera.Shake(0.08f);

        AbilityUnlockBanner.Alert("LA SALA RESPIRA", "Ya se ve dónde estás pisando.");

        // La luz crece durante medio segundo ANTES de que la oscuridad se
        // levante, no después: así el barrido se lee como causado por el
        // candelabro y no como dos cosas que pasaron juntas.
        float t = 0f;
        while (t < 0.5f)
        {
            t += Time.deltaTime;

            if (ownLight != null)
            {
                ownLight.Radius = Mathf.Lerp(1.1f, 7f, t / 0.5f);
                ownLight.Strength = Mathf.Lerp(0.5f, 1f, t / 0.5f);
            }

            yield return null;
        }

        if (zone != null) zone.Clear();
    }

    /// <summary>La flecha de Luz puede prender el candelabro sin cobrar
    /// energía. Reusa el mismo encendido, destello y levantamiento de niebla
    /// que la interacción pagada.</summary>
    public void LightFromArrow()
    {
        if (lit) return;
        StartCoroutine(LightUp());
    }
}

/// <summary>Bronce envejecido, velas de cera y un engaste de amatista.
/// La base y las copas quedan inmóviles al cambiar de fotograma.</summary>
public static class CandelabraSpriteFactory
{
    private const int Size = 27;
    private const int Ink = 0x100b19, Iron = 0x342238, Tarnish = 0x623836,
        Bronze = 0xa95929, Brass = 0xe19442, Sun = 0xffd574, White = 0xfffada;
    private static readonly Color FlameEdge = new Color(1f, 0.64f, 0.18f);
    private static readonly Sprite[] flames = new Sprite[6];
    private static Sprite unlit, burst;
    public static Sprite Unlit => unlit != null ? unlit : (unlit = Build(-1));
    public static Sprite Lit => Burning(0);
    public static Sprite Starburst => burst != null ? burst : (burst = BuildStarburst());

    internal static Sprite Burning(float time)
    {
        int frame = Mathf.FloorToInt(time * 9f) % flames.Length;
        if (flames[frame] == null) flames[frame] = Build(frame);
        return flames[frame];
    }

    private static Sprite Build(int frame)
    {
        var p = new BalanceBookArt.Canvas(Size, Size);
        bool lit = frame >= 0;
        int rim = lit ? Sun : Brass;
        int sheen = lit ? White : Sun;

        // Dos brazos forjados con volutas y dos patas abiertas bajo el fuste.
        for (int side = -1; side <= 1; side += 2)
        {
            int x = 13 + side * 9;
            p.Box(x - 1, 15, 3, 4, Ink);
            p.Box(x - 2, 17, 4, 3, Ink);
            p.Box(x - 1, 19, 2, 2, Ink);
            p.Box(x - 1, 16, 2, 3, Tarnish);
            p.Point(x, 16, rim);
            p.Point(x - 1, 18, Brass);
            p.Point(x, 19, Bronze);

            for (int t = 0; t <= 8; ++t)
            {
                int u = x - side * t;
                int v = t < 2 ? 16 : t < 4 ? 17 : t < 7 ? 18 : 17;
                p.Box(u, v - 1, 1, 4, Ink);
                p.Point(u, v, t == 2 || t == 5 ? sheen : rim);
                p.Point(u, v + 1, t < 5 ? Bronze : Tarnish);
            }
            p.Box(x - side * 5 - 1, 14, 3, 4, Ink);
            p.Point(x - side * 5, 15, rim);
            p.Point(x - side * 5, 16, Bronze);
            p.Point(x - side * 4, 16, Bronze);
            p.Point(x - side * 6, 17, rim);

            p.Box(13 + side * 5 - 1, 24, 3, 3, Ink);
            p.Point(13 + side * 5, 25, Brass);
        }

        p.Box(11, 11, 5, 13, Ink);
        p.Box(12, 12, 3, 11, Tarnish);
        p.Box(12, 12, 1, 11, Brass);
        p.Box(13, 12, 1, 11, Bronze);
        p.Box(9, 23, 9, 3, Ink);
        p.Box(7, 24, 13, 2, Ink);
        p.Box(10, 23, 7, 1, Bronze);
        p.Box(8, 24, 11, 1, Tarnish);
        p.Box(9, 24, 7, 1, Brass);
        p.Box(10, 24, 3, 1, sheen);
        p.Box(10, 21, 7, 2, Ink);
        p.Box(11, 21, 5, 1, Bronze);
        p.Box(11, 21, 2, 1, rim);

        for (int dx = -3; dx <= 3; dx++)
        for (int dy = -3; dy <= 3; dy++)
        {
            int d = Mathf.Abs(dx) + Mathf.Abs(dy);
            if (d > 3) continue;
            p.Point(13 + dx, 17 + dy, d == 3 ? Ink : d == 2 ? (dy <= 0 ? rim : Bronze)
                : dy < 0 ? 0xffe5ff : dx < 0 ? 0xe187fd : dx > 0 ? 0x662477 : 0xad41e0);
        }

        Candle(p, 4, 13, 4, frame, 0);
        Candle(p, 22, 13, 4, frame, 2);
        Candle(p, 13, 10, 5, frame, 4);
        return p.Finish(lit ? "CandelabroLlama" + frame : "CandelabroFrío", Size);
    }

    private static void Candle(BalanceBookArt.Canvas p, int x, int y, int height, int frame, int phase)
    {
        bool lit = frame >= 0;
        int top = y - height;
        p.Box(x - 2, top - 1, 5, height + 1, Ink);
        p.Box(x - 1, top, 3, height, lit ? 0xf4a452 : 0x9c807b);
        p.Box(x - 1, top, 2, height - 1, lit ? 0xffdc84 : 0xe0c7a6);
        p.Box(x - 1, top, 1, height, lit ? White : 0xffefd0);
        p.Point(x + 1, top, lit ? White : 0xf4dfbc);
        p.Point(x + 1, top + 1, lit ? Sun : 0xe0c7a6);
        p.Point(x, top - 2, Ink);
        p.Point(x, top - 1, Tarnish);
        p.Box(x - 4, y - 1, 9, 2, Ink);
        p.Box(x - 3, y + 1, 7, 2, Ink);
        p.Box(x - 3, y, 7, 1, lit ? Sun : Brass);
        p.Box(x - 2, y, 2, 1, lit ? White : Sun);
        p.Box(x - 2, y + 1, 5, 1, Tarnish);
        p.Box(x - 2, y + 1, 3, 1, Bronze);
        if (!lit) return;

        // Cada mecha tiene su propio ritmo dentro del ciclo compartido.
        int t = (frame + phase) % 6;
        int sway = t <= 1 ? -1 : t == 3 || t == 4 ? 1 : 0;
        int tip = top - (t == 2 || t == 4 ? 4 : 5);
        p.Box(x - 1, top - 3, 3, 3, 0xff7626);
        p.Box(x - 2, top - 2, 5, 1, 0xff9a1e);
        p.Box(x + sway, tip, 1, top - tip - 2, 0xff9a1e);
        p.Box(x, top - 4, 1, 3, Sun);
        p.Point(x + sway, top - 3, Sun);
        p.Box(x - 1, top - 2, 3, 1, 0xffec74);
        p.Point(x, top - 1, White);
        p.Point(x, top - 2, White);
        if (t == 5) p.Point(x + 3, top - 4, Sun);
    }

    private const int BurstSize = 32;

    /// <summary>La estrella: dos rayos largos en cruz, cuatro cortos en
    /// diagonal, y un nucleo claro.
    ///
    /// LOS RAYOS SE AFINAN HACIA LA PUNTA en vez de ser barras parejas. Es la
    /// diferencia entre "una cruz" y "un destello": una barra de grosor
    /// constante se lee como un objeto, y una que se afina se lee como luz.</summary>
    private static Sprite BuildStarburst()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(BurstSize);

        float center = (BurstSize - 1) * 0.5f;

        // Rayos largos y FINOS. Con rayos gordos la estrella se lee como una
        // cruz dibujada; afinandolos se lee como luz.
        const float longRay = 15f;
        const float shortRay = 6f;
        const float halfWidth = 2f;

        for (int y = 0; y < BurstSize; y++)
        {
            for (int x = 0; x < BurstSize; x++)
            {
                float dx = x - center;
                float dy = y - center;

                float value = Mathf.Max(
                    Ray(dx, dy, longRay, halfWidth),
                    Ray(dy, dx, longRay, halfWidth));

                float diagonal = (dx + dy) * 0.70710678f;
                float antiDiagonal = (dx - dy) * 0.70710678f;

                value = Mathf.Max(value, Ray(diagonal, antiDiagonal, shortRay, halfWidth * 0.55f));
                value = Mathf.Max(value, Ray(antiDiagonal, diagonal, shortRay, halfWidth * 0.55f));

                float distance = Mathf.Sqrt(dx * dx + dy * dy);

                // El nucleo, que es lo que impide que las cuatro puntas se vean
                // como cuatro cosas separadas.
                value = Mathf.Max(value, 1f - distance / 3.2f);

                if (value <= 0.02f) continue;

                value = Mathf.Clamp01(value);

                // EL COLOR SALE DE LA DISTANCIA AL CENTRO, NO DEL BRILLO.
                // Mezclando por brillo, los rayos —que son brillantes a lo
                // largo de todo su recorrido— salian blancos hasta la punta y
                // la estrella se veia de metal. Mezclando por distancia hay
                // blanco caliente en el nucleo y dorado hacia afuera, que es
                // como se ve una llama y como se ve la referencia.
                float toWhite = Mathf.Clamp01(1f - distance / 5.5f);
                toWhite *= toWhite;

                Color color = Color.Lerp(FlameEdge, new Color(1f, 0.98f, 0.886f), toWhite);

                // La opacidad sube mas rapido que el brillo para que las puntas
                // no se deshagan en nada antes de terminar.
                color.a = Mathf.Pow(value, 0.8f);

                tex.SetPixel(x, y, color);
            }
        }

        tex.filterMode = FilterMode.Point;
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, BurstSize, BurstSize), new Vector2(0.5f, 0.5f), BurstSize);
    }

    /// <summary>Cuanto brilla un pixel dentro de un rayo que apunta a lo largo
    /// de "along" y tiene espesor sobre "across".</summary>
    private static float Ray(float along, float across, float length, float halfWidth)
    {
        float distance = Mathf.Abs(along);
        if (distance > length) return 0f;

        float taper = 1f - distance / length;
        float allowed = halfWidth * taper;
        if (allowed <= 0.01f) return 0f;

        float edge = 1f - Mathf.Abs(across) / allowed;
        if (edge <= 0f) return 0f;

        return edge * taper;
    }
}
