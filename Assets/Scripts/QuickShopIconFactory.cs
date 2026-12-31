using System;
using UnityEngine;

/// <summary>
/// Íconos placeholder generados por código: una forma simple con un anillo de
/// contorno más oscuro y un reflejo arriba a la izquierda, para que se lea
/// como "ícono" y no como una silueta plana.
///
/// ====================== YA NO SON LOS DE LA TIENDA ======================
///
/// Los once botones de stats y los de las trampas se fueron a
/// `ShopStatIconFactory`, que son dibujos pixel por pixel en vez de siluetas
/// rellenas. Ahí está explicado por qué.
///
/// Lo que queda acá lo siguen usando el HUD de arriba (`TopHud`), la rueda de
/// flechas (`ArrowTypeHud`), las habilidades y el Centro. Son botones chicos
/// donde una silueta de un color alcanza, y además varios reciben el color de
/// afuera —el tipo de flecha equipado, por ejemplo—, que es justo lo que estos
/// métodos saben hacer y los dibujos fijos no.
/// </summary>
public static class QuickShopIconFactory
{
    private static readonly Vector2 HighlightCenter = new Vector2(-0.35f, 0.4f);
    private const float HighlightRadius = 0.55f;
    private const float HighlightStrength = 0.6f;
    private const float OutlineInsetFactor = 0.82f;
    private const float DomainScale = 0.42f;

    public static Sprite Heart(int size, Color color) => HeartSpriteFactory.Build(size, color, color * 0.6f);

    public static Sprite Coin(int size, Color color) => SunCoinArt.Icon(size, color, size);
    public static Sprite Coin(int size, Color color, float pixelsPerUnit) =>
        SunCoinArt.Icon(size, color, pixelsPerUnit);

    /// <summary>Triángulo para el botón Continuar.</summary>
    public static Sprite Play(int size, Color color)
    {
        return Render(size, color, (x, y) =>
            InsideTriangle(x, y, new Vector2(-0.55f, 0.85f), new Vector2(-0.55f, -0.85f), new Vector2(0.75f, 0f)));
    }

    /// <summary>X — para botones de cerrar.</summary>
    public static Sprite Close(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            const float thickness = 0.22f;
            bool onDiag1 = Mathf.Abs(y - x) < thickness;
            bool onDiag2 = Mathf.Abs(y + x) < thickness;
            bool inBounds = Mathf.Abs(x) <= 0.8f && Mathf.Abs(y) <= 0.8f;
            return (onDiag1 || onDiag2) && inBounds;
        });
    }

    public static Sprite Pause(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool leftBar = x >= -0.55f && x <= -0.15f && y >= -0.8f && y <= 0.8f;
            bool rightBar = x >= 0.15f && x <= 0.55f && y >= -0.8f && y <= 0.8f;
            return leftBar || rightBar;
        });
    }

    /// <summary>Televisor viejo — el botón que prende y apaga el efecto CRT.
    ///
    /// SE DIBUJA UNA TELE Y NO UN ENGRANAJE porque el efecto no es una opción
    /// cualquiera: es "ver el juego en una tele vieja". El ícono dice qué hace
    /// sin una sola palabra, que es todo lo que un botón de 28 píxeles puede
    /// aspirar a hacer.
    ///
    /// La pantalla va CALADA (hueca) en vez de pintada: a este tamaño, un
    /// rectángulo lleno se lee como un ladrillo, y el hueco es lo que lo
    /// convierte en una tele.</summary>
    public static Sprite RetroTv(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool body = x >= -0.88f && x <= 0.88f && y >= -0.62f && y <= 0.42f;
            bool screen = x >= -0.72f && x <= 0.42f && y >= -0.46f && y <= 0.26f;

            // Las patitas, para que no quede flotando.
            bool legs = y >= -0.78f && y < -0.62f
                && ((x >= -0.62f && x <= -0.3f) || (x >= 0.3f && x <= 0.62f));

            // Y las dos antenas en V, que es lo que la vuelve ANTIGUA y no un
            // monitor cualquiera.
            bool antenna = y > 0.42f && y <= 0.95f
                && (Mathf.Abs(x + (y - 0.42f) * 0.9f) < 0.1f
                 || Mathf.Abs(x - (y - 0.42f) * 0.9f) < 0.1f);

            return (body && !screen) || legs || antenna;
        });
    }

    /// <summary>Imán de herradura — el Lazo Eléctrico.
    ///
    /// LA HERRADURA ES EL DIBUJO QUE TODO EL MUNDO LEE COMO IMAN, aunque ningún
    /// imán de verdad se vea así hace cien años. A 24 píxeles no hay lugar para
    /// nada más sutil: lo que importa es que se entienda de un vistazo, y una U
    /// con dos puntas se entiende.</summary>
    public static Sprite Magnet(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            // El arco: la corona de un círculo, y solo la mitad de ARRIBA.
            float distance = Mathf.Sqrt(x * x + y * y);
            bool ring = distance <= 0.86f && distance >= 0.46f;

            if (ring && y >= 0f) return true;

            // Y las dos patas bajando desde las puntas del arco.
            bool legs = y < 0f && y >= -0.82f
                && (Mathf.Abs(x) <= 0.86f && Mathf.Abs(x) >= 0.46f);

            return legs;
        });
    }

    /// <summary>Un bloque con las esquinas comidas — el ladrillo de la barra
    /// de rondas.
    ///
    /// NO ES UN RELOJ DE ARENA NI UNA TORRE, a propósito. Esta barra se repite
    /// diez veces en 99 píxeles, o sea menos de diez píxeles por pieza: ahí no
    /// entra ningún dibujo reconocible. Lo que sí se lee a ese tamaño es una
    /// FILA DE BLOQUES, y una fila de bloques que se va llenando es exactamente
    /// lo que una barra de progreso tiene que decir.</summary>
    public static Sprite Block(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            // Casi un cuadrado, con las puntas recortadas: el recorte es lo que
            // separa un bloque del siguiente cuando están pegados.
            if (Mathf.Abs(x) > 0.72f || Mathf.Abs(y) > 0.82f) return false;

            return Mathf.Abs(x) + Mathf.Abs(y) < 1.4f;
        });
    }

    /// <summary>Bolsa de compras — para el botón "ir a la Tienda" del HUD.</summary>
    public static Sprite Bag(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool inHandleLeft = x >= -0.5f && x <= -0.3f && y >= 0.55f && y <= 0.95f;
            bool inHandleRight = x >= 0.3f && x <= 0.5f && y >= 0.55f && y <= 0.95f;
            bool inHandleTop = y >= 0.8f && y <= 0.95f && Mathf.Abs(x) <= 0.5f;
            bool inBody = Mathf.Abs(x) <= 0.75f && y <= 0.55f && y >= -0.9f;
            return inHandleLeft || inHandleRight || inHandleTop || inBody;
        });
    }

    /// <summary>Llama — flecha de Fuego.</summary>
    public static Sprite Flame(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            float t = Mathf.InverseLerp(1f, -0.9f, y); // 0 en la punta de arriba, 1 en la base
            float width = Mathf.Lerp(0.04f, 0.62f, t) + Mathf.Sin(t * Mathf.PI) * 0.18f;
            return Mathf.Abs(x) <= width && y <= 1f && y >= -0.9f;
        });
    }

    /// <summary>Gota — flecha de Veneno.</summary>
    public static Sprite Droplet(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool inBody = InsideCircle(x, y, 0f, -0.3f, 0.55f);
            bool inPoint = InsideTriangle(x, y, new Vector2(0f, 1f), new Vector2(-0.4f, 0.1f), new Vector2(0.4f, 0.1f));
            return inBody || inPoint;
        });
    }

    /// <summary>Bomba — flecha Explosiva.</summary>
    public static Sprite Bomb(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool inBody = InsideCircle(x, y, 0f, -0.15f, 0.65f);
            bool inFuse = x >= -0.08f && x <= 0.28f && y >= 0.45f && y <= 0.92f;
            return inBody || inFuse;
        });
    }

    /// <summary>Copo de nieve — flecha de Hielo.</summary>
    public static Sprite Snowflake(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            float angle = Mathf.Atan2(y, x);
            float dist = Mathf.Sqrt(x * x + y * y);
            float wave = 0.2f + 0.85f * Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 3f)), 3f);
            return dist <= wave;
        });
    }

    /// <summary>Remolino — flechas de Viento (arms=2, suave) y Vórtice
    /// (arms=3, más apretado) comparten esta forma con distinto número de
    /// brazos y color para diferenciarse.</summary>
    public static Sprite Spiral(int size, Color color, int arms)
    {
        float segment = Mathf.PI * 2f / arms;
        return Render(size, color, (x, y) =>
        {
            float angle = Mathf.Atan2(y, x);
            float dist = Mathf.Sqrt(x * x + y * y);
            if (dist > 0.88f || dist < 0.08f) return false;

            float spiralAngle = angle + dist * arms * 3f;
            float band = Mathf.Repeat(spiralAngle, segment);
            return band < segment * 0.45f;
        });
    }

    /// <summary>Ondas concentricas — el dibujo universal de algo que vuelve.
    /// Lo usa el Eco Lunar (ver `EnergyCenterEcho`).
    ///
    /// Tres anillos y no uno: con uno solo es una rosca, y una rosca ya es el
    /// Eclipse. Lo que separa al eco es la REPETICION, asi que el icono tiene
    /// que repetir algo.</summary>
    public static Sprite Ripple(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            float dist = Mathf.Sqrt(x * x + y * y);
            if (dist > 0.92f) return false;

            // El centro lleno (el golpe) y despues los anillos (el eco), cada
            // uno mas fino que el anterior: se apaga al alejarse, como un eco.
            if (dist < 0.16f) return true;

            float band = Mathf.Repeat(dist, 0.28f);
            return band < 0.28f * (0.55f - dist * 0.25f);
        });
    }

    /// <summary>Banderin — el aviso de que una ronda nueva ya se puede
    /// comprar (ver `Shop`).
    ///
    /// UNA BANDERA Y NO UNA MONEDA, aunque lo que se avisa sea que alcanza el
    /// dinero: la moneda ya significa otra cosa en todas las pantallas de este
    /// juego —cuanto tenes—, y lo que esto dice no es "tenes plata" sino
    /// "podes plantar bandera mas adelante". Una bandera clavada es el dibujo
    /// universal de un punto de retorno conquistado, que es exactamente lo que
    /// se compra.</summary>
    public static Sprite Pennant(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            // El asta, de arriba abajo.
            if (x >= -0.62f && x <= -0.44f && y >= -0.88f && y <= 0.86f) return true;

            // Y el panio: un triangulo que sale del asta y SE AFINA HASTA UNA
            // PUNTA, que es lo que hace que se lea como banderin y no como
            // vela. El primer intento recortaba solo por arriba y dejaba el
            // borde derecho recto: un triangulo apuntando al asta, o sea al
            // reves.
            if (x < -0.44f || x > 0.78f) return false;

            float t = (x + 0.44f) / 1.22f;
            float half = 0.40f * (1f - t);

            return Mathf.Abs(y - 0.42f) <= half;
        });
    }

    /// <summary>Escudo — para el indicador de ronda del HUD.</summary>
    public static Sprite Shield(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool inTopCurve = InsideCircle(x, y, 0f, 0.25f, 0.78f) && y >= -0.05f && y <= 0.85f;
            bool inBottomPoint = InsideTriangle(x, y, new Vector2(-0.75f, 0f), new Vector2(0.75f, 0f), new Vector2(0f, -0.95f));
            return inTopCurve || inBottomPoint;
        });
    }

    public static Sprite Bolt(int size, Color color)
    {
        Vector2[] poly =
        {
            new Vector2(0.15f, 1f), new Vector2(-0.55f, 0.1f), new Vector2(-0.05f, 0.1f),
            new Vector2(-0.3f, -1f), new Vector2(0.55f, -0.05f), new Vector2(0.05f, -0.05f)
        };
        return Render(size, color, (x, y) => InsidePolygon(x, y, poly));
    }

    /// <summary>Las dos dagas de la Daga Doble: una apuntando arriba y la
    /// otra abajo, lado a lado.
    ///
    /// ====================== POR QUE NO CRUZADAS ======================
    ///
    /// Dos hojas en X es el dibujo clasico de "armas dobles", y lo probe
    /// primero. A veinticuatro pixeles no se lee: las dos hojas se tocan en el
    /// centro, el contorno automatico no alcanza a separarlas y queda una
    /// mancha con cuatro puntas.
    ///
    /// Lado a lado y en sentidos opuestos dice exactamente lo que la habilidad
    /// hace —dos golpes, uno para cada lado— y a esa escala sigue siendo dos
    /// cosas y no una.
    ///
    /// ====================== Y LA HOJA TIENE HOMBRO ======================
    ///
    /// `Blade` es un triangulo de punta a guarda, y encogido a la mitad para
    /// que entren dos se convierte en una aguja. Esta tiene cuerpo recto hasta
    /// el hombro y recien ahi afila, que es lo que la deja parecer una daga
    /// con la mitad del ancho.</summary>
    public static Sprite TwinBlades(int size, Color color)
    {
        return Render(size, color, (x, y) =>
            OneTwinBlade(x + TwinSpread, y) || OneTwinBlade(-(x - TwinSpread), -y));
    }

    /// <summary>Cuanto se aparta cada daga del centro. Con menos se tocan las
    /// guardas y con mas se van del recuadro.</summary>
    private const float TwinSpread = 0.52f;

    private static bool OneTwinBlade(float x, float y)
    {
        const float half = 0.20f;
        const float shoulder = 0.66f;

        bool inBody = Mathf.Abs(x) <= half && y >= 0.08f && y <= shoulder;
        bool inTip = InsideTriangle(x, y, new Vector2(0f, 1.04f),
            new Vector2(-half, shoulder), new Vector2(half, shoulder));
        bool inGuard = Mathf.Abs(x) <= 0.40f && y >= -0.06f && y <= 0.08f;
        bool inHandle = Mathf.Abs(x) <= 0.11f && y >= -0.56f && y < -0.06f;

        return inBody || inTip || inGuard || inHandle;
    }

    public static Sprite Blade(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool inBlade = InsideTriangle(x, y, new Vector2(0f, 1f), new Vector2(-0.22f, 0.05f), new Vector2(0.22f, 0.05f));
            bool inGuard = Mathf.Abs(x) <= 0.42f && y <= 0.05f && y >= -0.1f;
            bool inHandle = Mathf.Abs(x) <= 0.13f && y < -0.1f && y >= -0.8f;
            return inBlade || inGuard || inHandle;
        });
    }

    private static Sprite speakerOn;
    private static Sprite speakerOff;

    public static Sprite Speaker(int size, Color color, bool muted)
    {
        bool cache = size == 20 && color == Color.white;
        Sprite cached = muted ? speakerOff : speakerOn;
        if (cache && cached != null) return cached;
        Sprite result = Render(size, color, (x, y) =>
        {
            bool box = x >= -0.76f && x <= -0.28f && Mathf.Abs(y) <= 0.32f;
            bool cone = x >= -0.30f && x <= 0.16f && Mathf.Abs(y) <= 0.32f + (x + 0.30f) * 0.65f;
            bool wave = !muted && x > 0.28f && x < 0.83f
                && Mathf.Abs(Mathf.Sqrt((x - 0.12f) * (x - 0.12f) + y * y) - 0.58f) < 0.09f;
            bool slash = muted && x > -0.02f && Mathf.Abs(y - x + 0.12f) < 0.14f;
            return box || cone || wave || slash;
        });
        result.texture.filterMode = FilterMode.Point;
        if (cache)
        {
            if (muted) speakerOff = result;
            else speakerOn = result;
        }
        return result;
    }

    private static Sprite walkieOn;
    private static Sprite walkieOff;

    /// <summary>El walkie-talkie del cinturón — el botón que calla la radio.
    ///
    /// ====================== POR QUE NO ES OTRA BOCINA ======================
    ///
    /// El menú tiene ahora DOS botones de silencio, pegados uno al otro: este y
    /// el de los efectos (ver `SoundMute`). Con una bocina en los dos, el
    /// jugador tendría que apretar para enterarse de cuál es cuál — y una
    /// bocina tachada no dice si lo que se calla es la música o los golpes.
    ///
    /// Así que este dibuja el APARATO —cuerpo, rejilla, botón y antena— y el
    /// otro se queda con la bocina, que es el símbolo de "sonido" que todo el
    /// mundo lee. El objeto contra el concepto: se diferencian de un vistazo
    /// aun a 20 píxeles, que es lo que miden.
    ///
    /// ====================== EL CUERPO NO CAMBIA AL CALLARSE ======================
    ///
    /// Callado y sonando, el aparato se dibuja IGUAL: lo único que cambia es lo
    /// que le sale de la antena —el arco de señal se va y entra la tachadura—,
    /// igual que la bocina cambia sus ondas por una raya. Así el botón no pega
    /// un salto al apretarlo: se lee que es el mismo botón en el otro estado.
    ///
    /// Y por eso la tachadura arranca EN la antena y sube, en vez de cruzar el
    /// aparato: a este tamaño una diagonal sobre el cuerpo macizo hay que
    /// cavarla a lo ancho de media carcasa, y lo que queda no parece un walkie
    /// tachado sino un walkie roto.</summary>
    public static Sprite Walkie(int size, Color color, bool muted)
    {
        bool cache = size == 20 && color == Color.white;
        Sprite cached = muted ? walkieOff : walkieOn;
        if (cache && cached != null) return cached;

        Sprite result = Render(size, color, (x, y) =>
        {
            bool body = Mathf.Abs(x) <= 0.44f && y >= -0.95f && y <= 0.32f;

            // La rejilla y el botón de hablar son HUECOS en la carcasa: el
            // anillo de contorno de `Render` los bordea solo, y a 20 píxeles
            // eso alcanza para que se lean hundidos.
            bool grille = x >= -0.24f && x <= 0.18f && y >= -0.04f && y <= 0.18f;
            bool button = x >= -0.24f && x <= 0.18f && y >= -0.54f && y <= -0.40f;

            bool antenna = x >= 0.04f && x <= 0.30f && y > 0.32f && y <= 0.76f;

            bool walkie = (body && !grille && !button) || antenna;

            // El arco de señal, apoyado en la punta de la antena. Grueso a
            // propósito (0,145 son dos píxeles y medio): más fino y el anillo
            // de contorno se lo come entero y queda una línea punteada.
            float dx = x - 0.16f;
            float dy = y - 0.76f;
            bool wave = !muted && dx > -0.04f && dy > -0.04f
                && Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - 0.42f) < 0.145f;

            bool slash = muted && y > 0.32f && x > -0.05f
                && Mathf.Abs(y - x - 0.34f) < 0.13f;

            return walkie || wave || slash;
        });

        result.texture.filterMode = FilterMode.Point;

        if (cache)
        {
            if (muted) walkieOff = result;
            else walkieOn = result;
        }

        return result;
    }

    // Mazo de acero, engaste de amatista y mango envuelto en cuero.
    // Filas desde arriba. El engaste es el punto de impacto del cursor.
    private static readonly string[] HammerArt =
    {
        "......ooo.......",
        ".....o4w4o......",
        "....o4wnjao.....",
        "...o4njb9ayo....",
        "...o3jb9apq9o...",
        "....oB9apwP9jo..",
        ".....o9pPP9jnwo.",
        "......oa89jn43o.",
        ".....oa9o4j32o..",
        "....ok78oo32o...",
        "...ok76o..oo....",
        "..oa76o.........",
        ".oy9ao..........",
        ".oa98o..........",
        "..ooo...........",
        "................"
    };

    private static Sprite repair;
    public static Sprite Repair(int size, Color color)
    {
        bool hud = size == HammerArt.Length && color == Color.white;
        if (hud && repair != null) return repair;
        Sprite sprite = AbilityHudArt.Render("RepairHammer", HammerArt, size, color,
            readable: !hud);
        if (hud) repair = sprite;
        return sprite;
    }

    public static Sprite Spearhead(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool inHead = InsideTriangle(x, y, new Vector2(0f, 1f), new Vector2(-0.3f, 0.15f), new Vector2(0.3f, 0.15f));
            bool inGuard = Mathf.Abs(x) <= 0.5f && y <= 0.15f && y >= 0.02f;
            bool inShaft = Mathf.Abs(x) <= 0.08f && y < 0.02f && y >= -0.95f;
            return inHead || inGuard || inShaft;
        });
    }

    public static Sprite ArrowUp(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool inHead = InsideTriangle(x, y, new Vector2(0f, 1f), new Vector2(-0.5f, 0.25f), new Vector2(0.5f, 0.25f));
            bool inShaft = Mathf.Abs(x) <= 0.16f && y <= 0.25f && y >= -0.95f;
            return inHead || inShaft;
        });
    }

    public static Sprite Hourglass(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool inTop = InsideTriangle(x, y, new Vector2(-0.55f, 0.9f), new Vector2(0.55f, 0.9f), new Vector2(0f, 0f));
            bool inBottom = InsideTriangle(x, y, new Vector2(-0.55f, -0.9f), new Vector2(0.55f, -0.9f), new Vector2(0f, 0f));
            bool inFrameTop = Mathf.Abs(y - 0.92f) <= 0.08f && Mathf.Abs(x) <= 0.6f;
            bool inFrameBottom = Mathf.Abs(y + 0.92f) <= 0.08f && Mathf.Abs(x) <= 0.6f;
            return inTop || inBottom || inFrameTop || inFrameBottom;
        });
    }

    /// <summary>Carátula de reloj: un disco lleno con las dos agujas CALADAS
    /// (transparentes) en vez de dibujadas encima.
    ///
    /// Es la única forma de que se vean, porque `Render` pinta de un solo
    /// color todo lo que el test dé por dentro — dos agujas "sólidas" sobre
    /// un disco sólido serían del mismo color y no se distinguirían. Caladas,
    /// además, el borde automático que agrega `Render` las rodea de oscuro
    /// solo, así que quedan con contorno propio sin dibujar nada extra.</summary>
    public static Sprite Clock(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            if (!InsideCircle(x, y, 0f, 0f, 0.92f)) return false;

            Vector2 p = new Vector2(x, y);
            Vector2 center = Vector2.zero;

            // Las 10:10 de los relojes de vidriera: las dos agujas bien
            // separadas y hacia arriba, que es la pose donde más se nota que
            // son dos y no una.
            bool minuteHand = DistanceToSegment(p, center, new Vector2(-0.34f, 0.5f)) <= 0.1f;
            bool hourHand = DistanceToSegment(p, center, new Vector2(0.4f, 0.3f)) <= 0.11f;

            return !(minuteHand || hourHand);
        });
    }

    /// <summary>La calavera del contador de muertes.
    ///
    /// Se dibuja con la misma receta que el reloj de al lado —una figura
    /// recortada sobre el circulo— para que los dos se lean como el mismo
    /// juego de iconos: craneo redondo, dos cuencas y la mandibula marcada
    /// por una muesca abajo.</summary>
    public static Sprite Skull(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            Vector2 p = new Vector2(x, y);

            // El craneo, un poco mas alto que ancho, y la mandibula pegada
            // abajo: dos piezas en vez de un circulo, que leido en doce
            // pixeles seria una moneda.
            bool crown = (x * x) / 0.86f + ((y - 0.16f) * (y - 0.16f)) / 1.0f <= 1f;
            bool jaw = Mathf.Abs(x) <= 0.42f && y >= -0.95f && y <= -0.4f;
            if (!crown && !jaw) return false;

            // Las dos cuencas.
            if (InsideCircle(x, y, -0.33f, 0.22f, 0.26f)) return false;
            if (InsideCircle(x, y, 0.33f, 0.22f, 0.26f)) return false;

            // La nariz, un triangulito justo debajo y en medio.
            if (Mathf.Abs(x) <= 0.1f - (y + 0.3f) * 0.18f
                && y >= -0.32f && y <= -0.06f) return false;

            // Y la linea de los dientes.
            if (jaw && Mathf.Abs(Mathf.Repeat(x * 7.5f, 1f) - 0.5f) < 0.12f
                && y <= -0.5f) return false;

            return true;
        });
    }

    public static Sprite Star(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            float angle = Mathf.Atan2(y, x);
            float dist = Mathf.Sqrt(x * x + y * y);
            float wave = 0.45f + 0.55f * Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 4f)), 0.6f);
            return dist <= wave;
        });
    }

    /// <summary>Palomita — dos trazos (corto bajando, largo subiendo) medidos
    /// por distancia-a-segmento, no por la fórmula de diagonal infinita que
    /// usa `Close`: un cheque tiene dos pendientes DISTINTAS, así que hacía
    /// falta un trazo de verdad con sus propios extremos en vez de una línea
    /// infinita recortada por un bounding box.</summary>
    public static Sprite Check(int size, Color color)
    {
        Vector2 a = new Vector2(-0.6f, 0.05f);
        Vector2 b = new Vector2(-0.1f, -0.5f);
        Vector2 c = new Vector2(0.65f, 0.55f);
        const float thickness = 0.18f;

        return Render(size, color, (x, y) =>
        {
            Vector2 p = new Vector2(x, y);
            return DistanceToSegment(p, a, b) < thickness || DistanceToSegment(p, b, c) < thickness;
        });
    }

    private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
        return Vector2.Distance(p, a + ab * t);
    }

    /// <summary>`pixelsPerUnit` por defecto igual a `size` (0 = "usar size")
    /// — así el sprite mide siempre 1 unidad de mundo a escala 1, como
    /// hasta ahora. Pasar un valor propio (ver `CoinPickup`) sirve para que
    /// el sprite generado mida LO MISMO que el sprite de verdad al que
    /// reemplaza, sin tener que retocar la escala/el collider del Prefab.</summary>
    // ====================== LOS BOTONES DE ACCION ======================
    //
    // Los cuatro dibujos de `InteractPromptButton`, el botón que reemplaza a
    // los carteles de texto de proximidad. Van acá y no en una fábrica nueva
    // porque es la misma familia: mismo `Render`, mismo contorno, mismo
    // tamaño, y así un ícono de acción se puede reusar en el HUD o en la
    // Tienda el día que haga falta.
    //
    // LA REGLA: tienen que distinguirse por SILUETA, no por
    // detalle. A 22 píxeles el adorno interno desaparece y lo único que queda
    // es el contorno, así que un cofre ancho y bajo, un libro alto con lomo y
    // un candado con argolla no se pueden confundir ni mirándolos de reojo.
    //
    // Son TRES y no cuatro porque las dos puertas no necesitaron dibujo: la de
    // salida no tiene nada que ofrecer (la abre el Centro forzándola, y se
    // cruza caminando) y la de pago se lee mejor con un candado, que dice
    // "cerrado, pagá" sin una palabra.

    /// <summary>Cofre: cuerpo ancho y bajo con la tapa marcada y el cerrojo al
    /// medio. El hueco entre tapa y cuerpo es lo que lo hace leer como algo
    /// que se ABRE y no como una caja.</summary>
    public static Sprite Chest(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool body = Mathf.Abs(x) <= 0.82f && y >= -0.72f && y <= 0.1f;
            bool lid = Mathf.Abs(x) <= 0.82f && y >= 0.22f && y <= 0.6f
                && Mathf.Abs(x) <= 0.82f - Mathf.Max(0f, y - 0.42f) * 1.6f;

            // El cerrojo cruza el hueco: cofre cerrado con algo que abrir.
            bool latch = Mathf.Abs(x) <= 0.13f && y >= -0.02f && y <= 0.34f;

            // Y un agujero de llave en el cuerpo, que es el unico detalle que
            // sobrevive al tamanio chico porque es un HUECO, no una linea.
            bool keyhole = (x * x + (y + 0.3f) * (y + 0.3f)) <= 0.02f;

            return (body || lid || latch) && !keyhole;
        });
    }

    /// <summary>Libro: alto, con el lomo a la izquierda y dos renglones.
    /// Los renglones son huecos y no líneas por el mismo motivo que el
    /// agujero de la llave del cofre.</summary>
    public static Sprite Book(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool cover = x >= -0.62f && x <= 0.62f && y >= -0.85f && y <= 0.85f;

            // El lomo: una franja vacía que separa la tapa del canto.
            bool spineGap = x >= -0.42f && x <= -0.3f;

            bool line1 = x >= -0.18f && x <= 0.42f
                && y >= 0.18f && y <= 0.3f;
            bool line2 = x >= -0.18f && x <= 0.42f
                && y >= -0.16f && y <= -0.04f;

            return cover && !spineGap && !line1 && !line2;
        });
    }

    /// <summary>Girar: un anillo con un hueco arriba y una punta de flecha
    /// que sale del anillo, apuntando a donde sigue el giro.
    ///
    /// La punta SOBRESALE del grosor del anillo a proposito: metida adentro se
    /// confundia con el propio anillo y el icono se leia como una "o".</summary>
    public static Sprite Rotate(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            float radius = Mathf.Sqrt(x * x + y * y);
            bool ring = radius >= 0.4f && radius <= 0.68f;

            // El hueco por donde "entra" el giro, arriba a la derecha.
            bool gap = y > 0.3f && x > -0.15f;

            bool head = InsideTriangle(x, y, new Vector2(0.1f, 0.88f),
                new Vector2(0.1f, 0.18f), new Vector2(0.78f, 0.53f));

            return (ring && !gap) || head;
        });
    }

    /// <summary>Candado: cuerpo con argolla arriba. Para lo que se abre
    /// pagando — la argolla dice "cerrado" sin una sola palabra.</summary>
    public static Sprite Padlock(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool body = Mathf.Abs(x) <= 0.58f && y >= -0.78f && y <= 0.12f;

            // La argolla: mas alta y mas gruesa que el primer intento, donde
            // quedaba en dos pixeles y se leia como una cajita encima.
            float ringDistance = Mathf.Sqrt(x * x + (y - 0.12f) * (y - 0.12f));
            bool shackle = y > 0.12f && ringDistance >= 0.3f && ringDistance <= 0.5f;

            bool keyhole = (x * x + (y + 0.2f) * (y + 0.2f)) <= 0.02f;

            return (body || shackle) && !keyhole;
        });
    }

    private static Sprite Render(int size, Color mainColor, Func<float, float, bool> insideTest, float pixelsPerUnit = 0f)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color outlineColor = mainColor * 0.5f;
        outlineColor.a = 1f;

        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                float nx = (px + 0.5f - size / 2f) / (size * DomainScale);
                float ny = (py + 0.5f - size / 2f) / (size * DomainScale);

                Color c;
                if (!insideTest(nx, ny))
                {
                    c = new Color(0f, 0f, 0f, 0f);
                }
                else if (!insideTest(nx / OutlineInsetFactor, ny / OutlineInsetFactor))
                {
                    c = outlineColor;
                }
                else
                {
                    float highlightDist = Vector2.Distance(new Vector2(nx, ny), HighlightCenter);
                    float highlightT = Mathf.Clamp01(1f - highlightDist / HighlightRadius);
                    c = Color.Lerp(mainColor, Color.white, highlightT * highlightT * HighlightStrength);
                }

                tex.SetPixel(px, py, c);
            }
        }

        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), pixelsPerUnit > 0f ? pixelsPerUnit : size);
    }

    private static bool InsideCircle(float x, float y, float cx, float cy, float r) =>
        (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;

    private static bool InsideTriangle(float px, float py, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Sign(px, py, a, b);
        float d2 = Sign(px, py, b, c);
        float d3 = Sign(px, py, c, a);
        bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
        bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
        return !(hasNeg && hasPos);
    }

    private static float Sign(float px, float py, Vector2 a, Vector2 b) =>
        (px - b.x) * (a.y - b.y) - (a.x - b.x) * (py - b.y);

    private static bool InsidePolygon(float x, float y, Vector2[] poly)
    {
        bool inside = false;
        int j = poly.Length - 1;
        for (int i = 0; i < poly.Length; i++)
        {
            if ((poly[i].y > y) != (poly[j].y > y) &&
                x < (poly[j].x - poly[i].x) * (y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
            {
                inside = !inside;
            }
            j = i;
        }
        return inside;
    }
}
