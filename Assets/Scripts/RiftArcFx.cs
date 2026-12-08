using UnityEngine;

/// <summary>
/// Los arcos eléctricos que escupe una Grieta mientras está viva.
///
/// LO QUE ESTE EFECTO TIENE QUE DECIR. Acercarse a una Grieta te mata con toda
/// la vida que tengas (ver `SpawnPointObjective.hasShockField`): es lo único del
/// juego que no perdona un error de distancia. Así que esto no es decoración —
/// es la **única** advertencia que el jugador recibe antes de aprender la regla
/// muriéndose. Si el efecto no da miedo, la regla se aprende de la peor forma.
///
/// Y POR ESO LOS ARCOS LLEGAN HASTA DONDE MATA, no hasta el borde del dibujo del
/// portal. Antes salían a 0.95 mientras el campo mataba a 1.5: el jugador veía
/// chispitas terminando bien adentro de la zona en la que ya estaba muerto, o
/// sea que el efecto le estaba mintiendo sobre el único dato que importaba. Que
/// el arco más largo toque justo el radio letal convierte el adorno en
/// información: lo que ves es exactamente lo que te alcanza.
///
/// Los arcos no llegan TODOS al máximo, sino entre el 72% y el 100%. Si todos
/// terminaran a la misma distancia, el conjunto se leería como un disco pintado
/// con un borde definido; variando, el ojo ve un erizo irregular cuyo alcance
/// máximo igual se nota. Un borde de verdad se vería más prolijo y menos
/// peligroso, que es lo contrario de lo que hace falta.
///
/// CÓMO SE CONSIGUE QUE SE VEA COMO LUZ Y NO COMO UNA RAYA PINTADA. Cada camino
/// se dibuja DOS VECES: un trazo ancho y translúcido del color de la Grieta
/// (el halo) y encima uno fino casi blanco (el núcleo). Es el mismo truco de
/// capas de `HighVoltageBolt` y `LightningBoltFx`, y es lo que separa "algo que
/// ilumina" de "una línea de color": un trazo solo, por grueso que sea, nunca
/// deja de parecer dibujado.
///
/// Y SE RAMIFICAN. Un rayo recto se lee como un palo; lo que hace que la
/// electricidad parezca electricidad es que se bifurca buscando camino. Las
/// ramas salen del tercio central del arco principal —nunca del arranque, que
/// se vería como dos rayos distintos, ni de la punta, donde no llegan a
/// desarrollarse— y son más cortas y más finas que el tronco.
/// </summary>
public static class RiftArcFx
{
    /// <summary>Cuántos quiebres tiene el tronco de un arco. Pocos se ven como
    /// una línea doblada; demasiados se promedian en una curva suave y pierden
    /// la sensación de quiebre. Nueve es donde se lee cada codo.</summary>
    private const int TrunkSegments = 9;

    private const int BranchSegments = 5;

    /// <summary>Cuánto se sale de la línea recta cada quiebre, como fracción del
    /// largo del arco.</summary>
    private const float TrunkJitter = 0.17f;

    /// <summary>Qué tan ancho es el halo respecto del núcleo.</summary>
    private const float GlowWidthFactor = 3.2f;

    /// <summary>El halo va por debajo del núcleo. La capa 9 es la que ya tenían
    /// los rayos de la Grieta; el núcleo sube a 11 para quedar siempre por
    /// encima de su propio halo.
    ///
    /// 11 y no 10: en 10 ya viven los numeros de daño, las chispas de `ArrowFx`
    /// y el corte de la daga, y un empate de capa lo desempata el orden de
    /// dibujado — o sea que a veces un arco taparia un numero de daño y a veces
    /// no. 11 esta libre y sigue por debajo de las barras de vida (12).</summary>
    private const int GlowSortingOrder = 9;
    private const int CoreSortingOrder = 11;

    private static readonly Vector3[] trunkBuffer = new Vector3[TrunkSegments + 1];
    private static readonly Vector3[] branchBuffer = new Vector3[BranchSegments + 1];

    /// <summary>Tira un arco: el tronco más sus ramas.</summary>
    /// <summary>Un latigazo eléctrico.
    ///
    /// `baseOrder` es para quien necesite sacarlo de su banda de siempre: la
    /// Grieta flota y lo suyo va por encima del gameplay (ver
    /// `GroundDepth.FloatingRiftOrder`), mientras la jaula del gato y la
    /// telaraña se quedan donde estaban. En -1 usa los de siempre.</summary>
    public static void Strike(Vector2 center, float innerRadius, float reach, Color color,
        float coreWidth, float lifetime, float forkChance, int baseOrder = -1)
    {
        if (reach <= 0f) return;

        float angle = Random.Range(0f, Mathf.PI * 2f);
        Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

        // Arranca adentro del portal y no en su centro exacto: naciendo todos
        // del mismo punto se verían como los rayos de una rueda.
        Vector2 from = center + Random.insideUnitCircle * innerRadius * 0.5f;
        Vector2 to = center + dir * reach * Random.Range(0.72f, 1f);

        BuildJagged(from, to, TrunkSegments, TrunkJitter, trunkBuffer);
        DrawPath(trunkBuffer, TrunkSegments + 1, color, coreWidth, lifetime, baseOrder);

        if (Random.value > forkChance) return;

        // La rama sale del tercio central del tronco. Del arranque se vería como
        // dos arcos sueltos; de la punta no le quedaría largo para notarse.
        int at = Random.Range(TrunkSegments / 3, (TrunkSegments * 2) / 3);
        Vector2 branchFrom = trunkBuffer[at];

        float spread = Random.Range(28f, 58f) * (Random.value < 0.5f ? -1f : 1f);
        Vector2 branchDir = Rotate(dir, spread * Mathf.Deg2Rad);

        float remaining = Vector2.Distance(branchFrom, to);
        Vector2 branchTo = branchFrom + branchDir * remaining * Random.Range(0.4f, 0.75f);

        BuildJagged(branchFrom, branchTo, BranchSegments, TrunkJitter * 1.3f, branchBuffer);
        DrawPath(branchBuffer, BranchSegments + 1, color, coreWidth * 0.6f,
            lifetime * 0.8f, baseOrder);
    }

    /// <summary>Arma el zigzag entre dos puntos.
    ///
    /// El desvío se multiplica por un seno que vale 0 en las dos puntas y 1 en
    /// el medio. Sin eso el arco nacería corrido del portal y terminaría corrido
    /// del punto al que supuestamente llega — y como el punto final es
    /// justamente el dato (hasta dónde alcanza el campo que mata), esa punta
    /// tiene que caer donde se dijo.</summary>
    private static void BuildJagged(Vector2 from, Vector2 to, int segments, float jitter, Vector3[] into)
    {
        Vector2 delta = to - from;
        float length = delta.magnitude;

        Vector2 perpendicular = length > 0.0001f
            ? new Vector2(-delta.y, delta.x) / length
            : Vector2.up;

        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            Vector2 straight = Vector2.Lerp(from, to, t);

            float taper = Mathf.Sin(t * Mathf.PI);
            float offset = Random.Range(-jitter, jitter) * length * taper;

            Vector2 point = straight + perpendicular * offset;
            into[i] = new Vector3(point.x, point.y, 0f);
        }
    }

    /// <summary>Dibuja un camino con sus dos capas.</summary>
    private static void DrawPath(Vector3[] points, int count, Color color,
        float coreWidth, float lifetime, int baseOrder = -1)
    {
        Color glow = color;
        glow.a = 0.45f;

        // Casi blanco, no del color de la Grieta: lo que hace que algo se lea
        // como incandescente es que su centro este MAS cerca del blanco que su
        // halo, sea cual sea el color del halo.
        Color core = Color.Lerp(color, Color.white, 0.8f);

        // El halo siempre un escalon debajo del nucleo, sea cual sea la banda:
        // al reves el halo taparia su propio centro.
        int glowOrder = baseOrder < 0 ? GlowSortingOrder : baseOrder;
        int coreOrder = baseOrder < 0 ? CoreSortingOrder : baseOrder + 1;

        Emit(points, count, glow, coreWidth * GlowWidthFactor, glowOrder, lifetime);
        Emit(points, count, core, coreWidth, coreOrder, lifetime);
    }

    private static void Emit(Vector3[] points, int count, Color color, float width, int sortingOrder, float lifetime)
    {
        GameObject go = new GameObject("ArcoDeGrieta");

        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.positionCount = count;

        for (int i = 0; i < count; i++) lr.SetPosition(i, points[i]);

        lr.useWorldSpace = true;
        lr.numCapVertices = 4;
        lr.material = LineMaterial();

        lr.startWidth = width;

        // La punta se afina pero NO desaparece. Terminando en cero el arco se
        // lee como que se apaga antes de llegar, que es justo la idea
        // equivocada: llega, y lo que hay ahi todavia mata.
        lr.endWidth = width * 0.45f;

        lr.startColor = color;

        Color tip = color;
        tip.a *= 0.55f;
        lr.endColor = tip;

        lr.sortingOrder = sortingOrder;

        go.AddComponent<FadingLineRenderer>().Setup(lifetime);
    }

    private static Vector2 Rotate(Vector2 v, float radians)
    {
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);
        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }

    private static Material lineMaterial;

    private static Material LineMaterial()
    {
        if (lineMaterial != null) return lineMaterial;

        Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
        lineMaterial = shader != null ? new Material(shader) : null;
        return lineMaterial;
    }
}
