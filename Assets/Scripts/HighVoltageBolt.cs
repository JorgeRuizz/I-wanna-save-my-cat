using UnityEngine;

/// <summary>
/// Un chorro de alto voltaje SOSTENIDO entre dos puntos que se siguen
/// moviendo. Lo usan dos cosas que no tienen nada que ver entre sí, y por eso
/// vive en su propio archivo en vez de adentro de cualquiera de las dos:
///
/// - El gatito rescatado, para reventar las nubes de tormenta de las Grietas
///   (ver `CatCounterStrike`).
/// - La Grieta misma, como cerca eléctrica contra el jugador que se le acerca
///   demasiado (ver `RiftShock`).
///
/// Son TRES `LineRenderer` encimados, de más ancho y tenue a más fino y
/// brillante (`OuterColor` → `MidColor` → `CoreColor`), más dos hebras
/// laterales teñidas con el color de quien lo tira. Un solo trazo, por grueso
/// que sea, se ve como una línea pintada; varios, con el fino blanco en el
/// medio, se leen como algo que ilumina. Es el mismo truco de dos capas que
/// usa `LightningBoltFx` para la Tormenta Eléctrica del jugador, con capas de
/// más y bastante más grueso: este rayo tiene que verse MÁS imponente que esa
/// habilidad.
///
/// POR QUÉ NO REUSA `LightningBoltFx`. Ese dibuja una CADENA que se revela de
/// un goblin al siguiente y reparte daño por salto a objetos con `Health`: es
/// un rayo que viaja y pega, y el daño es parte de lo que hace. Este no hace
/// daño ninguno — es puro dibujo, y quien lo tira se encarga del daño por su
/// cuenta — y es un chorro sostenido entre dos puntos MÓVILES. No queda nada
/// en común más que la idea de "línea quebrada", y forzar los dos casos en la
/// misma clase la llenaría de interruptores.
///
/// EL ZIGZAG NO SE RECALCULA TODOS LOS CUADROS, sino a `JitterHz` veces por
/// segundo. Esa es la diferencia entre "alto voltaje controlado", que es lo que
/// se buscaba, y ruido blanco: a 60 cuadros por segundo el quiebre cambia tan
/// rápido que la forma se promedia en una mancha temblorosa. A unas 18 veces
/// por segundo el ojo alcanza a ver CADA forma, y el rayo se lee como un
/// chorro firme que crepita.
/// </summary>
public class HighVoltageBolt : MonoBehaviour
{
    private static readonly Color CoreColor = new Color(1f, 1f, 1f);
    private static readonly Color MidColor = new Color(0.62f, 0.86f, 1f, 0.95f);
    private static readonly Color OuterColor = new Color(0.32f, 0.55f, 1f, 0.5f);

    /// <summary>Cuántas veces por segundo se redibuja el quiebre. Ver el
    /// comentario de la clase: subirlo lo vuelve ruido, bajarlo lo vuelve un
    /// caño rígido.</summary>
    private const float JitterHz = 18f;

    private const int Segments = 14;
    private const float Jitter = 0.3f;

    /// <summary>Cuánto se abren las dos hebras de los costados respecto de la
    /// del medio. Son las que le dan el grosor de cable trenzado.</summary>
    private const float StrandSpread = 2.1f;

    private Transform from;
    private Transform to;
    private float remaining;

    private LineRenderer outer;
    private LineRenderer mid;
    private LineRenderer core;
    private LineRenderer strandA;
    private LineRenderer strandB;

    private float jitterTimer;
    private Vector3[] buffer;

    /// <summary>Buffer propio de cada hebra lateral. Reservado una sola vez:
    /// el trazo se redibuja 18 veces por segundo y son dos hebras, así que
    /// armar el array en cada pasada sería basura para el recolector a cambio
    /// de nada.</summary>
    private Vector3[] strandBufferA;
    private Vector3[] strandBufferB;

    /// <summary>Dispara el rayo entre dos puntos.
    ///
    /// `owner` es de quién cuelga el GameObject del rayo, y no es un detalle
    /// de prolijidad: hace que el rayo se destruya solo si ese dueño
    /// desaparece en el medio (el gato se va, la Grieta se rompe, se recarga
    /// la escena). Un rayo huérfano apuntando a la nada se quedaría dibujado
    /// en pantalla para siempre.
    ///
    /// `accent` es el color de las dos hebras laterales: la pista de QUIÉN
    /// está tirando el rayo. El núcleo blanco y el halo azul son siempre los
    /// mismos, porque el alto voltaje se ve igual lo tire quien lo tire.</summary>
    public static HighVoltageBolt Fire(Transform owner, Transform from, Transform to, float duration, Color accent)
    {
        if (from == null || to == null) return null;

        GameObject obj = new GameObject("RayoDeAltoVoltaje");
        if (owner != null) obj.transform.SetParent(owner, false);

        HighVoltageBolt bolt = obj.AddComponent<HighVoltageBolt>();
        bolt.from = from;
        bolt.to = to;
        bolt.remaining = duration;
        bolt.Build(accent);

        return bolt;
    }

    private void Build(Color accent)
    {
        buffer = new Vector3[Segments + 1];
        strandBufferA = new Vector3[Segments + 1];
        strandBufferB = new Vector3[Segments + 1];

        // Las hebras de los costados se tiñen con el color de quien lo tira
        // en vez del azul eléctrico: es la pista de QUIÉN está disparando. Sin
        // eso, el chorro podría ser de cualquiera.
        Color strandTint = new Color(accent.r, accent.g, accent.b, 0.45f);

        outer = CreateLine("Halo", OuterColor, 0.5f, 24);
        strandA = CreateLine("HebraA", strandTint, 0.14f, 25);
        strandB = CreateLine("HebraB", strandTint, 0.14f, 25);
        mid = CreateLine("Medio", MidColor, 0.22f, 26);
        core = CreateLine("Nucleo", CoreColor, 0.075f, 27);
    }

    private LineRenderer CreateLine(string name, Color color, float width, int sortingOrder)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(transform, false);

        LineRenderer line = obj.AddComponent<LineRenderer>();
        line.positionCount = 0;
        line.startWidth = width;
        line.endWidth = width;
        line.useWorldSpace = true;
        line.numCapVertices = 4;
        line.numCornerVertices = 2;
        line.material = GetMaterial();
        line.startColor = color;
        line.endColor = color;
        line.sortingLayerName = "Default";
        line.sortingOrder = sortingOrder;

        return line;
    }

    private static Material sharedMaterial;

    /// <summary>Mismo material compartido que `LightningBoltFx`, con el mismo
    /// respaldo por si "Sprites/Default" no estuviera incluido en un build.</summary>
    private static Material GetMaterial()
    {
        if (sharedMaterial != null) return sharedMaterial;

        Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
        sharedMaterial = shader != null ? new Material(shader) : null;

        return sharedMaterial;
    }

    private void Update()
    {
        // Si la nube dejó de existir antes de que el rayo terminara (la
        // tormenta se retiró, el ataque se cortó) no hay a qué apuntar: el
        // rayo se apaga en vez de quedarse tirando a una posición vieja.
        if (from == null || to == null)
        {
            Destroy(gameObject);
            return;
        }

        remaining -= Time.deltaTime;
        if (remaining <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        jitterTimer -= Time.deltaTime;
        if (jitterTimer <= 0f)
        {
            jitterTimer = 1f / JitterHz;
            Redraw();
        }
        else
        {
            // Entre quiebre y quiebre igual hay que reacomodar las PUNTAS,
            // porque el gato y la nube se siguen moviendo. Si no, el rayo se
            // despegaría de los dos durante esas décimas.
            Reanchor();
        }
    }

    private void Redraw()
    {
        Vector2 a = from.position;
        Vector2 b = to.position;

        Vector2 direction = b - a;
        Vector2 perpendicular = new Vector2(-direction.y, direction.x).normalized;

        for (int i = 0; i <= Segments; i++)
        {
            float t = i / (float)Segments;
            Vector2 point = Vector2.Lerp(a, b, t);

            // Las puntas van CLAVADAS al gato y a la nube, sin desvío. El
            // zigzag se abre hacia el medio del trayecto (seno de t·π) en vez
            // de ser parejo: así el rayo nace y muere prolijo en sus dos
            // extremos, que es lo que lo hace leer como una conexión entre dos
            // cosas y no como una línea rota que pasa cerca de las dos.
            if (i > 0 && i < Segments)
            {
                float envelope = Mathf.Sin(t * Mathf.PI);
                point += perpendicular * Random.Range(-Jitter, Jitter) * envelope;
            }

            buffer[i] = new Vector3(point.x, point.y, 0f);
        }

        ApplyAll();
    }

    /// <summary>Pasa el trazo recién armado a los cinco trazos.</summary>
    private void ApplyAll()
    {
        Apply(outer, buffer);
        Apply(mid, buffer);
        Apply(core, buffer);

        Apply(strandA, Spread(strandBufferA, StrandSpread));
        Apply(strandB, Spread(strandBufferB, -StrandSpread));
    }

    private static void Apply(LineRenderer line, Vector3[] points)
    {
        if (line == null || points == null) return;

        line.positionCount = points.Length;
        line.SetPositions(points);
    }

    /// <summary>Toma el quiebre del medio y lo ABRE hacia un costado,
    /// multiplicando cuánto se despega de la línea recta. Las dos hebras
    /// laterales salen del MISMO quiebre y no de uno propio: así crepitan
    /// juntas, como hebras de un mismo cable, en vez de parecer tres rayos
    /// distintos saliendo del mismo lugar.</summary>
    private Vector3[] Spread(Vector3[] target, float amount)
    {
        Vector3 a = from.position;
        Vector3 b = to.position;
        a.z = 0f;
        b.z = 0f;

        for (int i = 0; i < buffer.Length; i++)
        {
            Vector3 straight = Vector3.Lerp(a, b, i / (float)Segments);
            target[i] = straight + (buffer[i] - straight) * amount;
        }

        return target;
    }

    private void Reanchor()
    {
        if (buffer == null || buffer.Length == 0) return;

        Vector3 a = from.position;
        Vector3 b = to.position;
        a.z = 0f;
        b.z = 0f;

        Vector3 oldA = buffer[0];
        Vector3 oldB = buffer[buffer.Length - 1];

        Vector3 shiftA = a - oldA;
        Vector3 shiftB = b - oldB;

        // Cada punto se corre entre el desplazamiento de una punta y el de la
        // otra según dónde esté en el trayecto: el quiebre se estira con el
        // rayo en vez de deformarse.
        for (int i = 0; i < buffer.Length; i++)
        {
            float t = i / (float)Segments;
            buffer[i] += Vector3.Lerp(shiftA, shiftB, t);
        }

        ApplyAll();
    }
}
