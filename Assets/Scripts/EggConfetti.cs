using UnityEngine;

/// <summary>
/// El estallido de confeti al romper un huevo secreto: doscientas y pico de
/// banderitas de colores saliendo en todas direcciones.
///
/// ====================== POR QUÉ NO SE USA `ArrowFx` ======================
///
/// El juego ya tiene un sistema de partículas (`ArrowFx.Burst`) y se usa en
/// todas partes — pero crea UN GameObject con su propio `SpriteRenderer` por
/// partícula y lo destruye al terminar. Para los seis o veinte destellos de un
/// flechazo está perfecto; para las doscientas de un confeti serían doscientos
/// objetos creados y destruidos de golpe, con sus doscientos draw calls, cada
/// vez que se rompe un huevo.
///
/// Acá son doscientas y pico de banderitas en UNA SOLA MALLA: cuatro vértices
/// por partícula en un único `Mesh`, un `MeshRenderer`, un draw call. Es el
/// mismo recurso con el que la penumbra pinta media pantalla (ver
/// `DarkZone`), aplicado a otra cosa.
///
/// NO SE PIDE MEMORIA EN NINGÚN CUADRO. Los arreglos de vértices y colores se
/// reservan una vez al nacer y después solo se sobrescriben. Una partícula que
/// genera basura doscientas veces por huevo es justo la clase de cosa que no
/// se nota hasta que el juego tironea.
///
/// ================== POR QUÉ SE VE COMO CONFETI Y NO COMO FUEGO ==================
///
/// Tres decisiones, y ninguna es el color:
///
/// 1. **Son rectángulos, no puntos.** Un papelito es más largo que ancho.
/// 2. **Giran, y al girar se angostan.** El ancho de cada banderita se
///    multiplica por el coseno de su giro, así que parece dar vueltas sobre sí
///    misma y por momentos se pone de canto. Es el truco clásico para simular
///    papel en 2D y no cuesta nada.
/// 3. **Caen despacio y con rozamiento.** Una chispa sale disparada y se
///    apaga; un papel sale disparado, se frena en el aire y después baja
///    flotando. La gravedad baja y el rozamiento alto son lo que lo
///    convierten en algo frágil que se rompió, no en una explosión.
/// </summary>
public class EggConfetti : MonoBehaviour
{
    /// <summary>Cuántas banderitas. Doscientas veinte es "cientos" de verdad
    /// y sigue siendo una malla de 880 vértices, que no es nada.</summary>
    private const int Count = 150;

    private const float MinLife = 1.1f;
    private const float MaxLife = 1.9f;

    /// <summary>Qué tan fuerte salen. Repartido en un rango ancho a propósito:
    /// si todas salieran a la misma velocidad, el confeti sería un anillo que
    /// se expande y se vería mecánico.</summary>
    // ====================== SALE DISPARADO, NO SE CAE ======================
    //
    // Antes esto era confeti de verdad: salía despacio y la gravedad lo hacía
    // caer como papelitos. Leía "algo pasó", no "algo BUENO pasó".
    //
    // Romper un huevo de pascua es de las mejores cosas que te pueden pasar
    // en una partida, y el estallido tiene que decirlo: mucho, en todas
    // direcciones, rápido y SIN caerse. Las caritas se quedan flotando y se
    // apagan donde llegaron, que es lo que lo vuelve una celebración en vez
    // de una cosa que se desarma.
    private const float MinSpeed = 5.5f;
    private const float MaxSpeed = 16f;

    /// <summary>CERO, a propósito. Ver arriba: lo que cae se lee como
    /// basura; lo que se queda flotando se lee como magia.</summary>
    private const float Gravity = 0f;

    /// <summary>Cuánta velocidad pierde por segundo. Alto: es papel, no una
    /// piedra. Es lo que hace que el estallido se abra rápido y después todo
    /// quede flotando.</summary>
    private const float Drag = 2.6f;

    // ====================== TIENEN QUE MEDIR LO SUFICIENTE PARA LEERSE ======================
    //
    // Median 0.075 unidades, que a la escala de este juego son unos cuatro
    // pixeles de pantalla. Cambiar la textura por la carita de gato no
    // alcanzo para nada: una cara de 16x16 dibujada en cuatro pixeles es un
    // punto de color, o sea exactamente el confeti de antes.
    //
    // Con 0.26 la carita cae en unos quince pixeles, que es donde empieza a
    // reconocerse. Y como cada una ocupa doce veces mas superficie, hay que
    // tirar MENOS: 360 caritas de este tamanio taparian la pantalla entera y
    // el huevo dejaria de verse.
    private const float Size = 0.26f;

    /// <summary>Colores alegres y bien separados entre sí. No es la paleta del
    /// juego a propósito: el confeti es el único momento en que el huevo deja
    /// de esconderse.</summary>
    private static readonly Color[] Palette =
    {
        new Color(1f, 0.30f, 0.38f),
        new Color(1f, 0.74f, 0.22f),
        new Color(1f, 0.95f, 0.38f),
        new Color(0.38f, 0.88f, 0.52f),
        new Color(0.30f, 0.78f, 1f),
        new Color(0.56f, 0.44f, 1f),
        new Color(1f, 0.52f, 0.86f),
        new Color(1f, 1f, 1f),
    };

    private Vector2[] position;
    private Vector2[] velocity;
    private float[] spin;
    private float[] spinSpeed;

    /// <summary>El tamanio de CADA carita, como fraccion de `Size`.
    ///
    /// LA LLUVIA DE GATOS LAS VARIA y por eso se ve viva: su `sizeRange` va
    /// de 11 a 24 pixeles. Todas iguales se leen como una cuadricula de
    /// puntos, que es lo que delata que son particulas; mezcladas, se leen
    /// como un monton de gatos.
    private float[] sizeScale;
    private float[] life;
    private float[] age;
    private Color[] tint;

    private Mesh mesh;
    private Vector3[] vertices;
    private Color[] colors;

    // ====================== UN SOLO MATERIAL, CON LAS CUATRO FORMAS ======================
    //
    // Hubo un momento con un material por forma, y no escala: desde que una
    // misma explosion mezcla tres dibujos, eso serian tres mallas o tres
    // objetos para una sola celebracion.
    //
    // Con las cuatro piezas en una textura, lo que elige la forma de cada
    // particula son sus UV — un dato por vertice, que es justo lo que una
    // malla sabe hacer. Y siguen siendo blancas, asi que el color se lo sigue
    // poniendo cada particula desde sus vertices.
    private static Material sharedMaterial;

    /// <summary>Lado de cada casilla del atlas, en pixeles.</summary>
    private const int Cell = 16;

    /// <summary>Revienta el confeti en ese punto. Se limpia solo.</summary>
    public static void Burst(Vector2 at)
    {
        Spawn(at, "ConfetiDeHuevo", false);
    }

    /// <summary>Lo mismo, pero de flores de loto.
    ///
    /// ====================== POR QUE DOS FORMAS Y NO DOS CONFETIS ======================
    ///
    /// Pedido: "cuando player libera una habilidad y explota en confetti de
    /// gatos de colores: cambiar mejor esos gatitos a flores de loto de
    /// colores, asi como los gatos, estilo sencillo dibujado por codigo".
    ///
    /// Lo que cambia es el DIBUJO, nada mas: la misma fisica, los mismos
    /// colores, la misma cantidad, la misma vida. Copiar el sistema entero
    /// para cambiarle la textura habria dejado dos confetis que se separan en
    /// cuanto alguien toque uno.
    ///
    /// Y los gatos se quedan donde son a proposito: el huevo secreto y la
    /// despedida del Gato del tutorial estallan en gatos PORQUE son del gato.
    /// La compra de una habilidad no, y ahi el gato no decia nada.</summary>
    public static void BurstLotus(Vector2 at)
    {
        Spawn(at, "ConfetiDeCelebracion", true);
    }

    private static void Spawn(Vector2 at, string name, bool mixed)
    {
        GameObject obj = new GameObject(name);

        // APAGADO HASTA TENER LA FORMA PUESTA. `Awake` corre DENTRO de
        // `AddComponent` y es el que arma la malla y pide el material, asi
        // que una bandera escrita despues llega tarde: saldrian gatos. Sobre
        // un objeto apagado, `Awake` espera al `SetActive(true)`.
        obj.SetActive(false);
        obj.transform.position = new Vector3(at.x, at.y, 0f);

        obj.AddComponent<EggConfetti>().mixed = mixed;

        obj.SetActive(true);
    }

    /// <summary>Si esta explosion mezcla los tres dibujos o es solo de
    /// gatos. Se escribe en el mismo cuadro en que se crea el objeto, antes
    /// de que `Awake` reparta las formas.</summary>
    private bool mixed;

    /// <summary>Que dibuja cada particula. Ver `Kind`.</summary>
    private int[] kind;

    private const int KindCat = 0;
    private const int KindLotus = 1;
    private const int KindHeart = 2;

    private void Awake()
    {
        position = new Vector2[Count];
        velocity = new Vector2[Count];
        spin = new float[Count];
        spinSpeed = new float[Count];
        sizeScale = new float[Count];
        life = new float[Count];
        age = new float[Count];
        tint = new Color[Count];
        kind = new int[Count];

        for (int i = 0; i < Count; i++)
        {
            // EN TODAS DIRECCIONES, de verdad: un ángulo al azar en la
            // circunferencia entera. `insideUnitCircle` habría concentrado las
            // lentas en el medio y dejado un bulto.
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float speed = Random.Range(MinSpeed, MaxSpeed);

            position[i] = Random.insideUnitCircle * 0.08f;
            velocity[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;

            spin[i] = Random.Range(0f, Mathf.PI * 2f);
            spinSpeed[i] = Random.Range(-14f, 14f);

            // El mismo reparto que la lluvia (11 a 24 px sobre una base de
            // 15), traducido a fraccion.
            sizeScale[i] = Random.Range(0.73f, 1.6f);

            life[i] = Random.Range(MinLife, MaxLife);
            tint[i] = Palette[Random.Range(0, Palette.Length)];

            // ====================== UN TERCIO DE CADA UNO ======================
            //
            // Pedido: "que el 33% de los confettis sean flores de loto, otro
            // 33% los gatos confettis que ya tenemos y un 3er tipo de icono".
            //
            // POR TURNOS Y NO AL AZAR. Sorteando la forma de cada una, un
            // tercio es solo el promedio: una explosion concreta puede salir
            // con el doble de gatos que de flores y se ve desparejo. Por
            // turnos son exactamente cincuenta de cada una, siempre — y como
            // la posicion, la velocidad y el giro si son al azar, no se nota
            // ningun orden.
            kind[i] = mixed ? i % 3 : KindCat;
        }

        BuildMesh();
    }

    // ====================== DOS CUADROS POR PARTICULA ======================
    //
    // El corazon con ala necesita DOS tintes sobre el mismo dibujo (ver
    // `HeartWingSpriteFactory`), y un cuadro de malla lleva un color por
    // vertice: con uno solo no hay forma de que el ala quede blanca mientras
    // el corazon cambia de color.
    //
    // Asi que cada particula reserva dos. Las que son gato o flor usan el
    // primero y dejan el segundo con sus cuatro vertices en el mismo punto —
    // sin area, sin pixeles, sin costo—; las de corazon dibujan el ala en el
    // segundo, en la misma posicion y con el mismo giro, y la unica
    // diferencia entre los dos son sus UV y su color.
    private const int VertsPerParticle = 8;

    private void BuildMesh()
    {
        vertices = new Vector3[Count * VertsPerParticle];
        colors = new Color[Count * VertsPerParticle];

        int[] triangles = new int[Count * 12];
        Vector2[] uv = new Vector2[Count * VertsPerParticle];

        for (int i = 0; i < Count; i++)
        {
            int v = i * VertsPerParticle;
            int t = i * 12;

            for (int quad = 0; quad < 2; quad++)
            {
                int qv = v + quad * 4;
                int qt = t + quad * 6;

                triangles[qt] = qv;
                triangles[qt + 1] = qv + 1;
                triangles[qt + 2] = qv + 2;
                triangles[qt + 3] = qv;
                triangles[qt + 4] = qv + 2;
                triangles[qt + 5] = qv + 3;

                Vector2 origin = quad == 0 ? CellOrigin(kind[i]) : WingOrigin;

                uv[qv] = origin;
                uv[qv + 1] = origin + new Vector2(0f, 0.5f);
                uv[qv + 2] = origin + new Vector2(0.5f, 0.5f);
                uv[qv + 3] = origin + new Vector2(0.5f, 0f);
            }
        }

        mesh = new Mesh { name = "Confeti" };

        // SIN RECALCULAR LÍMITES EN CADA CUADRO. La malla se mueve entera y
        // Unity querría recalcular su caja para saber si entra en pantalla;
        // dándosela a mano y bien grande, se salta ese trabajo y además no
        // desaparece sola cuando el centro se sale del encuadre.
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uv;
        mesh.colors = colors;
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 24f);

        MeshFilter filter = gameObject.AddComponent<MeshFilter>();
        filter.mesh = mesh;

        MeshRenderer renderer = gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = Material();

        // Por encima del piso y por debajo de lo que camina: el confeti es
        // celebración, no tiene que taparle la cara a nadie.
        renderer.sortingOrder = 6;
    }

    /// <summary>Respaldo por si la fábrica no devolviera dibujo: mejor
    /// confeti liso que ninguna celebración.</summary>
    private static Texture2D WhitePixel()
    {
        Texture2D white = new Texture2D(2, 2);
        white.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        white.Apply();

        return white;
    }

    private static Material Material()
    {
        if (sharedMaterial != null) return sharedMaterial;

        // ====================== SON CARITAS DE GATO ======================
        //
        // Las mismas que llueven cuando se rescata un gatito (ver
        // `CatRainOverlay`, que usa este mismo `CatSpriteFactory.HeadIcon`).
        // El dibujo ya existía: antes esto pintaba cuadraditos de colores
        // sobre una textura blanca y era confeti genérico.
        //
        // LA CABECITA ES BLANCA a propósito en su fábrica, y por eso el truco
        // de siempre sigue funcionando: el color sale de los vértices y la
        // textura solo aporta la forma, así que salen caritas de TODOS los
        // colores de la paleta sin generar una textura por color.
        //
        // Los UV de cada cuadrito ya iban de 0 a 1, así que cambiar la
        // textura alcanzó: no hubo que tocar la malla.
        sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        sharedMaterial.mainTexture = Atlas();

        return sharedMaterial;
    }

    /// <summary>Las cuatro piezas en una textura de dos por dos casillas.
    ///
    /// Se COPIAN de las fabricas que ya las dibujan —la cabecita de gato que
    /// tambien llueve en pantalla, el loto, y el corazon con su ala—, asi que
    /// no hay una segunda version de ningun dibujo esperando a quedar
    /// desactualizada.
    ///
    /// EN PUNTO Y SIN MIPMAPS: con filtrado suave, los bordes de una casilla
    /// se mezclarian con los de la de al lado y cada particula saldria con un
    /// fantasma de la forma vecina.</summary>
    private static Texture2D Atlas()
    {
        Texture2D atlas = new Texture2D(Cell * 2, Cell * 2,
            TextureFormat.RGBA32, false)
        {
            name = "AtlasDeConfeti",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        Color[] vacio = new Color[Cell * Cell * 4];
        for (int i = 0; i < vacio.Length; i++) vacio[i] = Color.clear;
        atlas.SetPixels(vacio);

        Stamp(atlas, CatSpriteFactory.HeadIcon, 0, 0);
        Stamp(atlas, LotusSpriteFactory.Flower, Cell, 0);
        Stamp(atlas, HeartWingSpriteFactory.Heart, 0, Cell);
        Stamp(atlas, HeartWingSpriteFactory.Wing, Cell, Cell);

        atlas.Apply();

        return atlas;
    }

    private static void Stamp(Texture2D atlas, Sprite piece, int x, int y)
    {
        if (piece == null || piece.texture == null) return;

        Rect r = piece.rect;
        int w = Mathf.Min(Cell, (int)r.width);
        int h = Mathf.Min(Cell, (int)r.height);

        try
        {
            atlas.SetPixels(x, y, w, h,
                piece.texture.GetPixels((int)r.x, (int)r.y, w, h));
        }
        catch (UnityException)
        {
            // Una textura que no se puede leer deja su casilla vacia: esa
            // forma no sale, el resto del confeti si.
        }
    }

    /// <summary>La esquina de abajo a la izquierda de la casilla de cada
    /// forma, en coordenadas de textura.</summary>
    private static Vector2 CellOrigin(int kindIndex)
    {
        switch (kindIndex)
        {
            case KindLotus: return new Vector2(0.5f, 0f);
            case KindHeart: return new Vector2(0f, 0.5f);
            default: return Vector2.zero;
        }
    }

    private static readonly Vector2 WingOrigin = new Vector2(0.5f, 0.5f);

    private void Update()
    {
        float dt = Time.deltaTime;
        bool anyAlive = false;

        for (int i = 0; i < Count; i++)
        {
            int v = i * VertsPerParticle;

            if (age[i] >= life[i])
            {
                // Muerta: se le clavan los vértices en el mismo punto, que es
                // la forma más barata de no dibujarla. Los ocho, porque el ala
                // del corazón vive en los cuatro de atrás.
                for (int k = 0; k < VertsPerParticle; k++)
                {
                    vertices[v + k] = Vector3.zero;
                    colors[v + k] = Color.clear;
                }

                continue;
            }

            anyAlive = true;
            age[i] += dt;

            velocity[i] += Vector2.down * Gravity * dt;
            velocity[i] *= 1f - Mathf.Min(1f, Drag * dt);

            position[i] += velocity[i] * dt;
            spin[i] += spinSpeed[i] * dt;

            float t = Mathf.Clamp01(age[i] / life[i]);

            // Se apaga sobre el final y no desde el principio: durante la
            // primera mitad el confeti tiene que verse entero.
            float alpha = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;

            // ====================== CUADRADAS, Y SIN ACHATARSE ======================
            //
            // El cuadro era una BANDERITA: alto 2.1 veces el ancho, y el
            // ancho se angostaba con el coseno del giro para simular un papel
            // poniendose de canto. Perfecto para confeti, imposible para una
            // cara — estirada al cuadruple de alto y achatandose sola, no se
            // reconoce ni quieta.
            //
            // Ahora es un cuadrado que GIRA de verdad en vez de achatarse: la
            // carita da vueltas entera y se sigue leyendo en cada cuadro.
            float half = Size * sizeScale[i] * 0.5f;

            float cos = Mathf.Cos(spin[i]);
            float sin = Mathf.Sin(spin[i]);

            Vector2 right = new Vector2(cos, sin) * half;
            Vector2 up = new Vector2(-sin, cos) * half;
            Vector2 at = position[i];

            vertices[v] = at - right - up;
            vertices[v + 1] = at - right + up;
            vertices[v + 2] = at + right + up;
            vertices[v + 3] = at + right - up;

            Color c = tint[i];
            c.a = alpha;

            colors[v] = colors[v + 1] = colors[v + 2] = colors[v + 3] = c;

            if (kind[i] != KindHeart) continue;

            // EL ALA, ENCIMA Y SIEMPRE BLANCA. Mismos cuatro puntos que el
            // corazón —misma posición, mismo tamaño, mismo giro— así que no
            // hay nada que alinear acá: las dos piezas ya vienen alineadas
            // desde su fábrica. Lo único que cambia es el color, que es
            // exactamente lo que se pidió.
            //
            // Se dibuja DESPUÉS porque sus triángulos vienen después en la
            // malla, y con el material transparente de siempre eso es lo que
            // decide quién tapa a quién.
            vertices[v + 4] = vertices[v];
            vertices[v + 5] = vertices[v + 1];
            vertices[v + 6] = vertices[v + 2];
            vertices[v + 7] = vertices[v + 3];

            Color white = Color.white;
            white.a = alpha;

            colors[v + 4] = colors[v + 5] = colors[v + 6] = colors[v + 7] = white;
        }

        mesh.vertices = vertices;
        mesh.colors = colors;

        if (!anyAlive) Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
    }
}
