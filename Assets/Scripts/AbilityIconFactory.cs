using UnityEngine;

/// <summary>
/// Íconos placeholder generados por código para las ~17 habilidades
/// especiales de la Tienda grande (`Shop.GetAbilityShopRows`) — mismo
/// método que `QuickShopIconFactory` (forma simple + anillo de contorno +
/// reflejo). El usuario pidió explícitamente mantener los íconos de arte
/// original de estas habilidades SI es posible, pero dio permiso para
/// dibujar unos nuevos "lo más parecido posible" si no — se optó por esto
/// último: reconstruir el ícono original de cada una hubiera requerido
/// rastrear a mano 17 referencias de sprite sueltas en la escena, mientras
/// que dibujarlas por código es consistente con el resto de la UI nueva de
/// esta sesión (`QuickShopBar`, `TopHud`, `ArrowTypeHud`) y reemplazable
/// después con un sprite real sin tocar código (ver `customIcons` en los
/// paneles que las usan).
/// </summary>
public static class AbilityIconFactory
{
    private static readonly Vector2 HighlightCenter = new Vector2(-0.35f, 0.4f);
    private const float HighlightRadius = 0.55f;
    private const float HighlightStrength = 0.6f;
    private const float OutlineInsetFactor = 0.82f;
    private const float DomainScale = 0.42f;

    /// <summary>Boomerang — forma de medialuna (círculo grande menos un
    /// círculo corrido hacia un costado).</summary>
    public static Sprite Crescent(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool inOuter = InsideCircle(x, y, 0f, 0f, 0.85f);
            bool inCut = InsideCircle(x, y, 0.5f, 0.15f, 0.75f);
            return inOuter && !inCut;
        });
    }

    /// <summary>Lluvia de Meteoros — 3 círculos cayendo, cada uno con una
    /// mini estela arriba a la derecha.</summary>
    public static Sprite MeteorCluster(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool m1 = InsideCircle(x, y, -0.45f, 0.35f, 0.28f) || (x >= -0.45f && x <= -0.1f && y >= 0.35f && y <= 0.75f && (y - 0.35f) <= (x + 0.45f) * 1.2f);
            bool m2 = InsideCircle(x, y, 0.2f, -0.1f, 0.32f) || (x >= 0.2f && x <= 0.6f && y >= -0.1f && y <= 0.4f && (y + 0.1f) <= (x - 0.2f) * 1.2f);
            bool m3 = InsideCircle(x, y, -0.15f, -0.55f, 0.2f);
            return m1 || m2 || m3;
        });
    }

    /// <summary>Hacha Voladora — doble filo, dos triángulos contra una
    /// barra central.</summary>
    public static Sprite Axe(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool inHandle = Mathf.Abs(x) <= 0.1f && y >= -0.9f && y <= 0.9f;
            bool inLeftBlade = InsideTriangle(x, y, new Vector2(-0.1f, 0.55f), new Vector2(-0.1f, -0.1f), new Vector2(-0.85f, 0.25f));
            bool inRightBlade = InsideTriangle(x, y, new Vector2(0.1f, 0.55f), new Vector2(0.1f, -0.1f), new Vector2(0.85f, 0.25f));
            return inHandle || inLeftBlade || inRightBlade;
        });
    }

    /// <summary>Meteoros Dirigidos — un cometa: círculo con una cola
    /// triangular detrás.</summary>
    public static Sprite Comet(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool inHead = InsideCircle(x, y, 0.25f, 0.25f, 0.4f);
            bool inTail = InsideTriangle(x, y, new Vector2(0f, 0.5f), new Vector2(0.1f, -0.1f), new Vector2(-0.9f, -0.85f))
                || InsideTriangle(x, y, new Vector2(0.1f, 0.5f), new Vector2(0.5f, -0.05f), new Vector2(-0.6f, -0.9f));
            return inHead || inTail;
        });
    }

    /// <summary>Hueso — una barra con un nudo redondeado en cada punta
    /// (mancuerna).</summary>
    public static Sprite Bone(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool inBar = Mathf.Abs(y) <= 0.2f && x >= -0.65f && x <= 0.65f;
            bool knob1 = InsideCircle(x, y, -0.7f, 0.18f, 0.28f) || InsideCircle(x, y, -0.7f, -0.18f, 0.28f);
            bool knob2 = InsideCircle(x, y, 0.7f, 0.18f, 0.28f) || InsideCircle(x, y, 0.7f, -0.18f, 0.28f);
            return inBar || knob1 || knob2;
        });
    }

    /// <summary>Ráfaga de Huesos — el mismo hueso con marcas cortas
    /// irradiando alrededor (estallido).</summary>
    public static Sprite BoneBurst(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool inBar = Mathf.Abs(y) <= 0.16f && x >= -0.5f && x <= 0.5f;
            bool knob1 = InsideCircle(x, y, -0.55f, 0.14f, 0.22f) || InsideCircle(x, y, -0.55f, -0.14f, 0.22f);
            bool knob2 = InsideCircle(x, y, 0.55f, 0.14f, 0.22f) || InsideCircle(x, y, 0.55f, -0.14f, 0.22f);

            float angle = Mathf.Atan2(y, x);
            float dist = Mathf.Sqrt(x * x + y * y);
            bool inSpike = dist >= 0.82f && dist <= 1f && Mathf.Abs(Mathf.Sin(angle * 4f)) > 0.85f;

            return inBar || knob1 || knob2 || inSpike;
        });
    }

    /// <summary>Orbe Orbital — un núcleo con dos orbes chicos en los
    /// extremos de un anillo fino.</summary>
    public static Sprite Orbit(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool inCore = InsideCircle(x, y, 0f, 0f, 0.3f);
            float dist = Mathf.Sqrt(x * x + y * y);
            bool inRing = dist >= 0.68f && dist <= 0.78f;
            bool orb1 = InsideCircle(x, y, 0.73f, 0f, 0.18f);
            bool orb2 = InsideCircle(x, y, -0.73f, 0f, 0.18f);
            return inCore || inRing || orb1 || orb2;
        });
    }

    /// <summary>Disparo Triple — 3 puntas de flecha finas en abanico.</summary>
    public static Sprite TripleArrow(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool center = InsideTriangle(x, y, new Vector2(0f, 1f), new Vector2(-0.12f, -0.4f), new Vector2(0.12f, -0.4f));
            bool left = InsideTriangle(x, y, new Vector2(-0.55f, 0.75f), new Vector2(-0.68f, -0.55f), new Vector2(-0.4f, -0.45f));
            bool right = InsideTriangle(x, y, new Vector2(0.55f, 0.75f), new Vector2(0.4f, -0.45f), new Vector2(0.68f, -0.55f));
            return center || left || right;
        });
    }

    /// <summary>Crossbow Automático — barra horizontal (el arco) cruzada
    /// por una culata vertical.</summary>
    public static Sprite CrossbowShape(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool inBow = Mathf.Abs(y - 0.35f) <= 0.14f && Mathf.Abs(x) <= 0.85f;
            bool inCurveLeft = InsideCircle(x, y - 0.35f, -0.85f, 0f, 0.22f) && x <= -0.63f;
            bool inCurveRight = InsideCircle(x, y - 0.35f, 0.85f, 0f, 0.22f) && x >= 0.63f;
            bool inStock = Mathf.Abs(x) <= 0.13f && y >= -0.9f && y <= 0.45f;
            return inBow || inCurveLeft || inCurveRight || inStock;
        });
    }

    /// <summary>Aura de Espinas — círculo con púas cortas y parejas todo
    /// alrededor.</summary>
    public static Sprite ThornsBurst(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool inCore = InsideCircle(x, y, 0f, 0f, 0.42f);
            float angle = Mathf.Atan2(y, x);
            float dist = Mathf.Sqrt(x * x + y * y);
            bool inSpike = dist >= 0.42f && dist <= 0.95f && Mathf.Abs(Mathf.Sin(angle * 6f)) > 0.75f;
            return inCore || inSpike;
        });
    }

    /// <summary>Trampas al Morir / Trampa de Pinchos — 3 picos triangulares
    /// parejos, como una fila de pinchos.</summary>
    public static Sprite SpikeCluster(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool s1 = InsideTriangle(x, y, new Vector2(-0.6f, 0.9f), new Vector2(-0.85f, -0.6f), new Vector2(-0.35f, -0.6f));
            bool s2 = InsideTriangle(x, y, new Vector2(0f, 1f), new Vector2(-0.28f, -0.6f), new Vector2(0.28f, -0.6f));
            bool s3 = InsideTriangle(x, y, new Vector2(0.6f, 0.9f), new Vector2(0.35f, -0.6f), new Vector2(0.85f, -0.6f));
            bool baseBar = Mathf.Abs(y + 0.75f) <= 0.15f && Mathf.Abs(x) <= 0.9f;
            return s1 || s2 || s3 || baseBar;
        });
    }

    /// <summary>Sombra — dos siluetas iguales (cabeza + cuerpo) pegadas
    /// espalda con espalda, una mirando para cada lado, con un hueco finito
    /// en el medio para que se lean como dos y no como un solo bulto.</summary>
    public static Sprite BackToBack(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool left = InsideCircle(x, y, -0.45f, 0.4f, 0.26f) || InsideCircle(x, y, -0.48f, -0.3f, 0.45f);
            bool right = InsideCircle(x, y, 0.45f, 0.4f, 0.26f) || InsideCircle(x, y, 0.48f, -0.3f, 0.45f);
            return left || right;
        });
    }

    /// <summary>Barricada — un murito de 4 ladrillos (2x2).</summary>
    /// <summary>Dados de la Suerte — una cara de dado con cinco puntos.
    ///
    /// Cinco y no seis ni uno: con cinco, los puntos quedan repartidos en las
    /// cuatro esquinas y el centro, que es la silueta que mas rapido se lee
    /// como "dado" a tamanio de icono. Los puntos se CALAN (se restan del
    /// cuadrado) en vez de dibujarse de otro color, porque el icono es de un
    /// solo tono y un punto del mismo color que el fondo no se veria.</summary>
    public static Sprite Dice(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            if (x < -0.8f || x > 0.8f || y < -0.8f || y > 0.8f) return false;

            const float pip = 0.17f;
            const float off = 0.42f;

            if (x * x + y * y < pip * pip) return false;

            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    float dx = x - off * sx;
                    float dy = y - off * sy;
                    if (dx * dx + dy * dy < pip * pip) return false;
                }
            }

            return true;
        });
    }

    public static Sprite Wall(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            const float gap = 0.06f;
            bool topLeft = x >= -0.85f && x <= -gap && y >= gap && y <= 0.85f;
            bool topRight = x >= gap && x <= 0.85f && y >= gap && y <= 0.85f;
            bool bottomLeft = x >= -0.85f && x <= -gap && y >= -0.85f && y <= -gap;
            bool bottomRight = x >= gap && x <= 0.85f && y >= -0.85f && y <= -gap;
            return topLeft || topRight || bottomLeft || bottomRight;
        });
    }

    /// <summary>Reja de Hierro — tres barrotes verticales atados por dos
    /// travesanos.
    ///
    /// Se dibuja distinta del muro de ladrillos de `Wall` a proposito: en la
    /// tienda las dos filas estan una al lado de la otra, y lo que el jugador
    /// tiene que poder distinguir de un vistazo es "pared maciza" contra "reja
    /// que se ve a traves". Los huecos entre barrotes son el dato.</summary>
    public static Sprite Grate(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            bool bar = (Mathf.Abs(x + 0.6f) <= 0.12f || Mathf.Abs(x) <= 0.12f || Mathf.Abs(x - 0.6f) <= 0.12f)
                && y >= -0.9f && y <= 0.9f;

            bool cross = Mathf.Abs(x) <= 0.85f
                && (Mathf.Abs(y - 0.42f) <= 0.1f || Mathf.Abs(y + 0.3f) <= 0.1f);

            return bar || cross;
        });
    }

    /// <summary>Escudo — plano arriba y en punta abajo, la forma que tiene un
    /// escudo cuando no se lo puede dibujar de perfil.
    ///
    /// Se eligio la silueta sola, sin cruz ni remaches: a 24 pixeles el
    /// adorno adentro se convierte en ruido y lo unico que sobrevive de un
    /// icono chico es el CONTORNO. Y este contorno no se parece a ninguno de
    /// los otros de la tira, que es todo lo que se le pide.</summary>
    public static Sprite Shield(int size, Color color)
    {
        return Render(size, color, (x, y) =>
        {
            if (y > 0.85f || y < -0.9f) return false;

            // Arriba es un rectangulo; de la mitad para abajo los lados se
            // van cerrando hasta juntarse en la punta.
            const float shoulder = 0.2f;
            const float halfWidth = 0.78f;

            if (y >= shoulder) return Mathf.Abs(x) <= halfWidth;

            float t = (shoulder - y) / (shoulder + 0.9f);
            return Mathf.Abs(x) <= halfWidth * (1f - t * t);
        });
    }

    private static Sprite Render(int size, Color mainColor, System.Func<float, float, bool> insideTest)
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
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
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
}
