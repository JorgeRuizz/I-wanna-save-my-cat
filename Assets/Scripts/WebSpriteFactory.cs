using UnityEngine;

/// <summary>
/// Las telarañas de la Araña, dibujadas por código.
///
/// POR QUÉ SE DIBUJA UNA TELA DE ORBE Y NO UNA MANCHA. Una telaraña de verdad
/// no es una textura con ruido: son RADIOS rectos que salen del centro y, entre
/// radio y radio, CUERDAS rectas que van de uno al siguiente. Esa geometría —
/// polígonos concéntricos, no círculos— es lo que hace que se lea como telaraña
/// de un vistazo, y es barata de dibujar: dos bucles y una interpolación.
///
/// Y LAS CUERDAS VAN PUNTEADAS porque así se ven las de verdad: la seda pegajosa
/// se junta en gotitas a lo largo del hilo. Dibujarlas llenas da un alambrado;
/// punteadas dan telaraña. Es el detalle que más la vende y el más barato.
///
/// TRES TAMAÑOS, UNA SOLA FUNCIÓN. La bomba (grande, la trampa que inmoviliza),
/// la que dispara (chica, la que te frena donde cae) y el proyectil en vuelo
/// (un ovillo). Las tres salen del mismo dibujo con otros números, así que no
/// hay forma de que se vean como cosas de juegos distintos.
///
/// Se generan una vez y quedan cacheadas, igual que el resto de las fábricas
/// (`RatSpriteFactory`, `CobraSpriteFactory`): son texturas, no hay motivo para
/// rehacerlas en cada araña.
/// </summary>
public static class WebSpriteFactory
{
    /// <summary>Los dos rojos de la tela: el hilo y la gota.
    ///
    /// El hilo va más oscuro y la gota más clara a propósito — es lo que da la
    /// sensación de que la seda brilla donde se junta, sin pintar ningún
    /// degradado.</summary>
    /// PUBLICOS porque el hilo del arpon (`SpiderHarpoonWeb`) los necesita:
    /// ese no dibuja una tela sino una linea, pero tiene que ser de la MISMA
    /// seda. Con su propio color se veia una telarania blanca al lado de las
    /// rojas de la misma arania, como si fueran de dos juegos distintos.
    public static readonly Color Strand = new Color(0.85f, 0.16f, 0.08f, 0.95f);
    public static readonly Color Bead = new Color(1f, 0.55f, 0.28f, 1f);

    private const int BigSize = 192;
    private const int SmallSize = 72;
    private const int BallSize = 20;

    /// <summary>Cuántos radios y cuántos anillos tiene cada tamaño.
    ///
    /// Dejaron de estar escritos adentro de las llamadas porque ahora hay
    /// alguien afuera que necesita saberlo: para recortar la tela contra las
    /// paredes hay que medir una distancia POR RADIO, y quien mide tiene que
    /// medir exactamente los mismos que se van a dibujar (ver
    /// `WebPatch.MeasureReach`). Dos listas de radios que se desincronizan es
    /// un recorte que no coincide con el dibujo.</summary>
    public const int BigSpokes = 24;
    public const int SmallSpokes = 14;

    private const int BigRings = 20;
    private const int SmallRings = 8;

    private static Sprite big;
    private static Sprite small;
    private static Sprite ball;

    /// <summary>La telaraña bomba: la que explota debajo de la Araña y atrapa
    /// todo lo que toca.</summary>
    public static Sprite Big
    {
        get { return big != null ? big : (big = BuildWeb(BigSize, BigSpokes, BigRings, null)); }
    }

    /// <summary>La que deja el disparo donde cae.</summary>
    public static Sprite Small
    {
        get { return small != null ? small : (small = BuildWeb(SmallSize, SmallSpokes, SmallRings, null)); }
    }

    /// <summary>La misma tela, pero con cada radio cortado donde dice
    /// `reach`.
    ///
    /// POR QUE HACE FALTA UNA COPIA Y NO ALCANZA LA CACHEADA. El recorte
    /// depende de DONDE cayó la tela: contra qué pared, a qué distancia y en
    /// qué direcciones. Dos telas en dos rincones distintos se recortan
    /// distinto, así que esto no se puede cachear — es por instancia, y quien
    /// la pide se hace cargo de destruirla (ver `WebPatch.OnDestroy`).
    ///
    /// SOLO SE PIDE CUANDO DE VERDAD HAY UNA PARED CERCA. En piso abierto
    /// `WebPatch` usa la cacheada de siempre y no se genera ninguna textura,
    /// que es el caso normal.
    ///
    /// `reach` va de 0 a 1 y trae DOS muestras por radio: la del radio en sí
    /// y la del ángulo que hay entre ese radio y el siguiente. Ver
    /// `ChordFits` — con una sola muestra por radio, las cuerdas se colaban
    /// por encima de las esquinas que quedaban entre dos radios libres.</summary>
    public static Sprite BuildClipped(bool big, float[] reach)
    {
        return big
            ? BuildWeb(BigSize, BigSpokes, BigRings, reach)
            : BuildWeb(SmallSize, SmallSpokes, SmallRings, reach);
    }

    /// <summary>El ovillo que viaja por el aire.</summary>
    public static Sprite Ball
    {
        get { return ball != null ? ball : (ball = BuildBall()); }
    }

    /// <summary>Dibuja una tela de orbe completa.
    ///
    /// `spokes` son los radios que salen del centro; `rings` los anillos
    /// concéntricos. Más radios la hacen más densa, más anillos la hacen más
    /// profunda — la bomba lleva bastante de los dos para que se lea como una
    /// trampa enorme, y la chica va rala para que se note que es un parche.
    /// </summary>
    private static Sprite BuildWeb(int size, int spokes, int rings, float[] reach)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size);

        float center = (size - 1) * 0.5f;
        float maxRadius = center - 1f;

        // EL CENTRO ARRANCA MÁS ADENTRO QUE CERO. Los radios de una tela real no
        // se tocan en un punto: dejan un ojo libre en el medio, que es donde se
        // para la araña. Sin ese hueco todos los hilos convergen en un borrón.
        float innerRadius = maxRadius * 0.12f;

        // Los radios.
        for (int s = 0; s < spokes; s++)
        {
            float angle = s * Mathf.PI * 2f / spokes;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            // Hasta donde llega ESTE radio. Sin recorte, hasta el borde.
            float limit = SpokeLimit(reach, s, maxRadius);

            for (float r = innerRadius; r <= limit; r += 0.5f)
            {
                PlotStrand(tex, size, center + dir.x * r, center + dir.y * r, Strand);
            }
        }

        // Y las cuerdas entre radio y radio, punteadas. Van de un radio al
        // SIGUIENTE en línea recta (una cuerda, no un arco): es lo que le da el
        // contorno poligonal que tiene una tela de verdad.
        for (int ring = 1; ring <= rings; ring++)
        {
            // Los anillos se van separando hacia afuera, como en una tela real:
            // apretados cerca del centro y cada vez más abiertos. Repartidos
            // parejo se ve como un blanco de tiro.
            float t = ring / (float)rings;
            float radius = Mathf.Lerp(innerRadius + 1f, maxRadius, t * t * 0.55f + t * 0.45f);

            for (int s = 0; s < spokes; s++)
            {
                float a0 = s * Mathf.PI * 2f / spokes;
                float a1 = (s + 1) * Mathf.PI * 2f / spokes;

                // LA CUERDA SE CAE SI LE FALTA UN POSTE. Una cuerda va de un
                // radio al siguiente: si cualquiera de los dos se cortó antes
                // de este anillo, la cuerda quedaría colgada en el aire —o
                // peor, cruzando por encima de la pared que cortó al radio—.
                // Asi que se saltea entera.
                if (!ChordFits(reach, s, radius, maxRadius)) continue;

                Vector2 p0 = new Vector2(center + Mathf.Cos(a0) * radius, center + Mathf.Sin(a0) * radius);
                Vector2 p1 = new Vector2(center + Mathf.Cos(a1) * radius, center + Mathf.Sin(a1) * radius);

                // Cuantas gotas entran en la cuerda. Se calcula por LARGO y no
                // un número fijo, si no los anillos de afuera —que son mucho
                // más largos— saldrían con las gotas separadísimas y los de
                // adentro amontonadas.
                int beads = Mathf.Max(2, Mathf.RoundToInt(Vector2.Distance(p0, p1) / 3f));

                for (int b = 0; b <= beads; b++)
                {
                    Vector2 p = Vector2.Lerp(p0, p1, b / (float)beads);
                    PlotStrand(tex, size, p.x, p.y, Bead);
                }
            }
        }

        tex.Apply();

        // Pivot en el centro: la tela se planta donde cae, y lo que importa de
        // su posición es el medio, no una esquina.
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32);
    }

    /// <summary>Hasta qué radio, en píxeles, llega el radio número `s`.
    ///
    /// El índice se da la vuelta (`% spokes`) porque las cuerdas del último
    /// radio van al primero: sin eso, el anillo que cierra la vuelta se
    /// dibujaría con el límite equivocado o se saldría del arreglo.</summary>
    private static float SpokeLimit(float[] reach, int s, float maxRadius)
    {
        return SampleLimit(reach, s * 2, maxRadius);
    }

    /// <summary>Si la cuerda que va del radio `s` al `s+1` entra entera a esta
    /// altura.
    ///
    /// MIRA TRES MUESTRAS Y NO DOS, y esa tercera es la que arregla un agujero
    /// real: una cuerda es una recta entre dos radios, y entre radio y radio
    /// hay casi una celda de arco en la tela grande. Con solo los dos extremos
    /// medidos, una esquina de pared metida JUSTO en el medio quedaba tapada
    /// por la cuerda — el simulador encontraba cuatro puntos dibujados encima
    /// de la piedra. Midiendo también el ángulo del medio no queda hueco donde
    /// esconder una celda.</summary>
    private static bool ChordFits(float[] reach, int s, float radius, float maxRadius)
    {
        if (reach == null || reach.Length == 0) return true;

        return radius <= SampleLimit(reach, s * 2, maxRadius)
            && radius <= SampleLimit(reach, s * 2 + 1, maxRadius)
            && radius <= SampleLimit(reach, s * 2 + 2, maxRadius);
    }

    /// <summary>Hasta qué radio llega la muestra `index`, en píxeles. El índice
    /// da la vuelta porque el último radio cierra contra el primero.</summary>
    private static float SampleLimit(float[] reach, int index, float maxRadius)
    {
        if (reach == null || reach.Length == 0) return maxRadius;

        return maxRadius * Mathf.Clamp01(reach[index % reach.Length]);
    }

    /// <summary>El ovillo en vuelo: una pelota de seda con un par de hilos
    /// sueltos, para que se lea como telaraña y no como una piedra.</summary>
    private static Sprite BuildBall()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(BallSize);

        float center = (BallSize - 1) * 0.5f;
        float radius = center - 4f;

        for (int y = 0; y < BallSize; y++)
        {
            for (int x = 0; x < BallSize; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                if (dist > radius) continue;

                // Hueco por dentro salvo unas cuantas hebras: una bola maciza
                // se ve como un proyectil cualquiera, y lo que tiene que
                // adivinarse en el aire es que es tela.
                bool strand = dist > radius - 1.5f || ((x + y) % 4 == 0) || ((x - y + BallSize) % 5 == 0);
                if (!strand) continue;

                ProceduralSpriteUtils.SetPixelSafe(tex, BallSize, x, y, dist > radius - 1.5f ? Strand : Bead);
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, BallSize, BallSize), new Vector2(0.5f, 0.5f), 32);
    }

    /// <summary>Un punto de hilo, sin pisar lo que ya esté más brillante.
    ///
    /// La comprobación importa: los radios y las cuerdas se cruzan todo el
    /// tiempo, y sin esto el último en dibujarse borraría al otro en cada cruce
    /// — la tela quedaría con agujeritos justo en las uniones, que es donde más
    /// sólida tiene que verse.</summary>
    private static void PlotStrand(Texture2D tex, int size, float x, float y, Color color)
    {
        int px = Mathf.RoundToInt(x);
        int py = Mathf.RoundToInt(y);

        if (px < 0 || px >= size || py < 0 || py >= size) return;

        Color existing = tex.GetPixel(px, py);
        if (existing.a > 0.5f && existing.r + existing.g > color.r + color.g) return;

        tex.SetPixel(px, py, color);
    }
}
