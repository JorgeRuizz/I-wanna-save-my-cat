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

    // UN MATERIAL POR FORMA, los dos compartidos. La textura es lo unico que
    // los distingue, pero `Material.mainTexture` es por material: con uno
    // solo, la ultima explosion le cambiaria el dibujo a las que ya estan en
    // el aire.
    private static Material sharedCatMaterial;
    private static Material sharedLotusMaterial;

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
        Spawn(at, "ConfetiDeLotos", true);
    }

    private static void Spawn(Vector2 at, string name, bool lotus)
    {
        GameObject obj = new GameObject(name);

        // APAGADO HASTA TENER LA FORMA PUESTA. `Awake` corre DENTRO de
        // `AddComponent` y es el que arma la malla y pide el material, asi
        // que una bandera escrita despues llega tarde: saldrian gatos. Sobre
        // un objeto apagado, `Awake` espera al `SetActive(true)`.
        obj.SetActive(false);
        obj.transform.position = new Vector3(at.x, at.y, 0f);

        obj.AddComponent<EggConfetti>().lotus = lotus;

        obj.SetActive(true);
    }

    /// <summary>Si estas particulas son flores en vez de caritas. Se escribe
    /// en el mismo cuadro en que se crea el objeto, antes de que `Start`
    /// pida el material.</summary>
    private bool lotus;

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
        }

        BuildMesh();
    }

    private void BuildMesh()
    {
        vertices = new Vector3[Count * 4];
        colors = new Color[Count * 4];

        int[] triangles = new int[Count * 6];
        Vector2[] uv = new Vector2[Count * 4];

        for (int i = 0; i < Count; i++)
        {
            int v = i * 4;
            int t = i * 6;

            triangles[t] = v;
            triangles[t + 1] = v + 1;
            triangles[t + 2] = v + 2;
            triangles[t + 3] = v;
            triangles[t + 4] = v + 2;
            triangles[t + 5] = v + 3;

            uv[v] = Vector2.zero;
            uv[v + 1] = Vector2.up;
            uv[v + 2] = Vector2.one;
            uv[v + 3] = Vector2.right;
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
        renderer.sharedMaterial = Material(lotus);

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

    private static Material Material(bool lotus)
    {
        if (lotus)
        {
            if (sharedLotusMaterial != null) return sharedLotusMaterial;

            sharedLotusMaterial = new Material(Shader.Find("Sprites/Default"));

            Sprite petals = LotusSpriteFactory.Flower;
            sharedLotusMaterial.mainTexture =
                petals != null ? petals.texture : WhitePixel();

            return sharedLotusMaterial;
        }

        if (sharedCatMaterial != null) return sharedCatMaterial;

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
        sharedCatMaterial = new Material(Shader.Find("Sprites/Default"));

        Sprite head = CatSpriteFactory.HeadIcon;
        sharedCatMaterial.mainTexture = head != null ? head.texture : WhitePixel();

        return sharedCatMaterial;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        bool anyAlive = false;

        for (int i = 0; i < Count; i++)
        {
            int v = i * 4;

            if (age[i] >= life[i])
            {
                // Muerta: se le clavan los cuatro vértices en el mismo punto,
                // que es la forma más barata de no dibujarla.
                vertices[v] = vertices[v + 1] = vertices[v + 2] = vertices[v + 3] = Vector3.zero;
                colors[v] = colors[v + 1] = colors[v + 2] = colors[v + 3] = Color.clear;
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
