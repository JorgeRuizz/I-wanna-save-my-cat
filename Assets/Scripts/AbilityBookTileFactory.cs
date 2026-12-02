using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Los tiles del minijuego del libro, dibujados pixel a pixel.
///
/// POR QUÉ DEJARON DE SER COLORES PLANOS. Antes cada tile era un cuadrado de
/// un color (`FlatTile`), y el resultado era exactamente lo que suena: un mapa
/// de papel cuadriculado. No se leía como un lugar construido, se leía como
/// una grilla pintada — y en un juego donde hay que calcular rebotes contra
/// las paredes, que las paredes no tengan grosor es además información que
/// falta.
///
/// EL TRUCO ES TODO 2D Y NO CAMBIA NADA DE LA FÍSICA. Los tiles siguen
/// midiendo una casilla y los colliders son los mismos; lo único que cambia es
/// lo que está dibujado adentro del cuadrado. Volumen con luz y sombra, no con
/// geometría.
///
/// =================== DE DÓNDE VIENE LA LUZ, Y POR QUÉ ===================
///
/// La sala se ilumina DESDE ADENTRO, así que cada bloque de pared recibe luz
/// en su cara de arriba y se oscurece hacia abajo. Eso da dos cosas a la vez:
///
/// - **Cada bloque se lee como un bloque.** El borde superior claro y el
///   inferior oscuro separan un bloque del de abajo sin necesidad de una
///   línea negra entre ellos.
/// - **La pared se lee como gruesa.** Una pared cuya parte baja está en
///   sombra parece tener cuerpo; una pared de un solo gris parece un dibujo.
///
/// Y LA SOMBRA CAE SOBRE EL PISO. La pieza que de verdad hace el efecto no
/// está en la pared: está en el PISO que tiene una pared justo arriba, que
/// recibe una banda oscura degradada (ver `Floor` con `shadedTop`). Sin eso,
/// la pared flota; con eso, se apoya.
///
/// LA PALETA ES LA QUE SE PIDIÓ y no se negocia: paredes grises, piso azul,
/// nieve negra, lava negra y roja. Todo el relieve se consigue con claros y
/// oscuros DEL MISMO color, nunca metiendo un color nuevo.
///
/// LAS VARIANTES EVITAN EL PATRÓN. Cada tipo de tile tiene varias versiones
/// con las manchas en otro lado; el mapa elige una según la celda (ver
/// `AbilityBookMiniMap`). Con una sola versión, un piso con textura se vuelve
/// un papel tapiz y se nota más que el color plano.
/// </summary>
public static class AbilityBookTileFactory
{
    /// <summary>Píxeles por casilla. Dieciséis es lo que ya usaba el mapa y lo
    /// que usa el resto del juego: subirlo haría tiles más detallados que los
    /// sprites que ruedan encima, que es peor que no tener detalle.</summary>
    private const int Size = 16;

    /// <summary>Cuántas versiones de cada tile se dibujan.</summary>
    public const int Variants = 4;

    // ------------------------------------------------------------- la paleta

    private static readonly Color FloorBase = new Color(0.16f, 0.22f, 0.31f);
    private static readonly Color WallBase = new Color(0.58f, 0.64f, 0.72f);

    /// <summary>La nieve, NEGRA, como se pidió. Se distingue del hueco por las
    /// esquirlas de hielo: un hueco es negro y está VACÍO, la nieve es negra y
    /// BRILLA. Es la única diferencia que hay, así que tiene que ser
    /// visible.</summary>
    private static readonly Color SnowBase = new Color(0.05f, 0.06f, 0.08f);
    private static readonly Color SnowShine = new Color(0.62f, 0.70f, 0.82f);

    /// <summary>La lava, NEGRA Y ROJA: roca apagada con las grietas
    /// encendidas. El naranja queda para el resplandor que late encima (ver
    /// `AbilityBookMiniMap.PaintLavaGlow`), así que el tile puede ser oscuro
    /// sin que la lava deje de gritar.</summary>
    private static readonly Color LavaRock = new Color(0.09f, 0.06f, 0.06f);
    private static readonly Color LavaCrack = new Color(0.78f, 0.14f, 0.07f);
    private static readonly Color LavaHot = new Color(0.95f, 0.38f, 0.10f);

    /// <summary>El refugio: el MISMO azul del piso, pero encendido.
    ///
    /// ERA VERDE Y EL VERDE SE FUE, porque ensuciaba la lectura del mapa. Un
    /// azul más claro dice lo mismo sin agregar un color a la paleta: ese
    /// pedazo de piso está iluminado, o sea que ahí hay techo y la luz rebota
    /// (ver `AbilityBookMiniMap.PaintShelterRoofs`, la cúpula que lo
    /// acompaña).</summary>
    private static readonly Color ShelterBase = new Color(0.30f, 0.42f, 0.58f);

    // ------------------------------------------------------------- memoria

    private static Tile[] floorPlain;
    private static Tile[] floorShaded;
    private static Tile[] shelterPlain;
    private static Tile[] shelterShaded;
    private static Tile[] snowPlain;
    private static Tile[] snowShaded;
    private static Tile[] lavaPlain;
    private static Tile[] wallPlain;
    private static Tile[] wallFace;
    private static Tile hole;

    // =========================================================== los pedidos

    /// <summary>Piso de losas. `shadedTop` lo pide la celda que tiene una
    /// pared justo arriba: es la sombra que esa pared proyecta.</summary>
    public static Tile Floor(int variant, bool shadedTop)
    {
        if (shadedTop) return Pick(ref floorShaded, variant, v => BuildSlab(v, FloorBase, true));

        return Pick(ref floorPlain, variant, v => BuildSlab(v, FloorBase, false));
    }

    public static Tile Shelter(int variant, bool shadedTop)
    {
        if (shadedTop) return Pick(ref shelterShaded, variant, v => BuildSlab(v, ShelterBase, true));

        return Pick(ref shelterPlain, variant, v => BuildSlab(v, ShelterBase, false));
    }

    public static Tile Snow(int variant, bool shadedTop)
    {
        if (shadedTop) return Pick(ref snowShaded, variant, v => BuildSnow(v, true));

        return Pick(ref snowPlain, variant, v => BuildSnow(v, false));
    }

    public static Tile Lava(int variant)
    {
        return Pick(ref lavaPlain, variant, BuildLava);
    }

    /// <summary>Pared. `facingFloor` es true cuando la casilla de ABAJO es
    /// piso, o sea cuando este bloque es el borde del corredor que el jugador
    /// está mirando de frente: ahí el grosor se marca más fuerte.</summary>
    public static Tile Wall(int variant, bool facingFloor)
    {
        if (facingFloor) return Pick(ref wallFace, variant, v => BuildWall(v, true));

        return Pick(ref wallPlain, variant, v => BuildWall(v, false));
    }

    /// <summary>El hueco: NEGRO PURO Y SIN NADA ADENTRO.
    ///
    /// Es el único tile sin textura, y es a propósito. Cualquier detalle lo
    /// acercaría a la nieve —que ahora también es negra— y la diferencia entre
    /// los dos es la diferencia entre seguir jugando y perder el intento. El
    /// hueco es el vacío: no tiene superficie que dibujar.</summary>
    public static Tile Hole()
    {
        if (hole == null) hole = Flat(Color.black);

        return hole;
    }

    /// <summary>Tira lo dibujado. Lo llama el mapa al destruirse: son texturas
    /// creadas a mano y nadie más las va a liberar.</summary>
    public static void Clear()
    {
        floorPlain = null;
        floorShaded = null;
        shelterPlain = null;
        shelterShaded = null;
        snowPlain = null;
        snowShaded = null;
        lavaPlain = null;
        wallPlain = null;
        wallFace = null;
        hole = null;
    }

    // ============================================================== dibujos

    /// <summary>Una losa: borde iluminado arriba y a la izquierda, junta
    /// oscura abajo y a la derecha, y manchas repartidas.
    ///
    /// ES EL MISMO MOLDE PARA EL PISO Y PARA EL REFUGIO porque son la misma
    /// superficie con otro brillo. Un segundo dibujo casi igual sería un
    /// segundo lugar donde arreglar la junta el día que no convenza.</summary>
    private static Tile BuildSlab(int variant, Color baseColor, bool shadedTop)
    {
        Color[] px = Fill(baseColor);
        Random.State before = Seed(variant * 31 + 7);

        // Manchas: variación de brillo en bloques de 2x2 para que se lean como
        // textura de piedra y no como ruido de televisión.
        for (int i = 0; i < 10; i++)
        {
            int bx = Random.Range(1, Size / 2 - 1) * 2;
            int by = Random.Range(1, Size / 2 - 1) * 2;
            float shift = Random.Range(-0.035f, 0.045f);

            for (int y = 0; y < 2; y++)
            {
                for (int x = 0; x < 2; x++) Shade(px, bx + x, by + y, shift);
            }
        }

        // La junta entre losas: abajo y a la derecha, oscuras.
        for (int x = 0; x < Size; x++) Shade(px, x, 0, -0.08f);
        for (int y = 0; y < Size; y++) Shade(px, Size - 1, y, -0.06f);

        // Y el canto iluminado: arriba y a la izquierda, claras. Las dos cosas
        // juntas son lo que hace que la losa parezca tener espesor.
        for (int x = 0; x < Size; x++) Shade(px, x, Size - 1, 0.07f);
        for (int y = 0; y < Size; y++) Shade(px, 0, y, 0.05f);

        if (shadedTop) DropShadow(px);

        Random.state = before;
        return FromPixels(px, Tile.ColliderType.None);
    }

    /// <summary>Nieve negra con esquirlas de hielo.</summary>
    private static Tile BuildSnow(int variant, bool shadedTop)
    {
        Color[] px = Fill(SnowBase);
        Random.State before = Seed(variant * 53 + 11);

        // Las esquirlas: pocas y chicas, pero claras. Son lo único que
        // distingue la nieve de un hueco.
        for (int i = 0; i < 14; i++)
        {
            int x = Random.Range(0, Size);
            int y = Random.Range(0, Size);

            px[y * Size + x] = Color.Lerp(SnowBase, SnowShine, Random.Range(0.35f, 0.9f));

            // Alguna esquirla se estira una celda, como una grieta de hielo.
            if (Random.value < 0.4f && x + 1 < Size)
            {
                px[y * Size + x + 1] = Color.Lerp(SnowBase, SnowShine, 0.3f);
            }
        }

        if (shadedTop) DropShadow(px);

        Random.state = before;
        return FromPixels(px, Tile.ColliderType.None);
    }

    /// <summary>Lava: roca negra con las grietas al rojo.</summary>
    private static Tile BuildLava(int variant)
    {
        Color[] px = Fill(LavaRock);
        Random.State before = Seed(variant * 67 + 3);

        // Dos o tres grietas que cruzan el tile. Se dibujan como caminos
        // torcidos para que no se vean como rayas rectas repetidas.
        int cracks = Random.Range(2, 4);

        for (int c = 0; c < cracks; c++)
        {
            int x = Random.Range(0, Size);
            int y = Random.Range(0, Size);

            for (int step = 0; step < Size; step++)
            {
                px[Mathf.Clamp(y, 0, Size - 1) * Size + Mathf.Clamp(x, 0, Size - 1)] =
                    step % 3 == 0 ? LavaHot : LavaCrack;

                x += Random.Range(0, 2);
                y += Random.Range(-1, 2);

                if (x >= Size || y < 0 || y >= Size) break;
            }
        }

        Random.state = before;
        return FromPixels(px, Tile.ColliderType.None);
    }

    /// <summary>Pared: un bloque de piedra con la cara de arriba iluminada y
    /// la de abajo en sombra.
    ///
    /// EL DEGRADADO ES LA MITAD DEL EFECTO. De arriba hacia abajo el gris se
    /// apaga, así que el bloque tiene cara superior y cara inferior sin que
    /// haya que dibujar ninguna arista. La otra mitad son las juntas: una
    /// horizontal a media altura y una vertical corrida, que es como se apilan
    /// los ladrillos de verdad y lo que convierte una pared lisa en una pared
    /// construida.
    ///
    /// CUANDO MIRA AL CORREDOR (`facingFloor`) LA SOMBRA DE ABAJO SE REFUERZA.
    /// Ese bloque es el que el jugador tiene de frente, y su parte baja es
    /// justo donde el grosor de la pared tapa la luz. Es el mismo borde que
    /// después proyecta la sombra sobre el piso.</summary>
    private static Tile BuildWall(int variant, bool facingFloor)
    {
        Color[] px = new Color[Size * Size];
        Random.State before = Seed(variant * 97 + 17);

        for (int y = 0; y < Size; y++)
        {
            // y = 0 es ABAJO en una textura de Unity. De abajo (oscuro) a
            // arriba (claro).
            float t = y / (float)(Size - 1);
            float light = Mathf.Lerp(-0.36f, 0.17f, t * t * (3f - 2f * t));

            for (int x = 0; x < Size; x++) px[y * Size + x] = Tint(WallBase, light);
        }

        // Las juntas: una horizontal al medio y una vertical corrida arriba y
        // abajo, para que se lean dos hiladas de ladrillos.
        int mid = Size / 2;
        for (int x = 0; x < Size; x++) Shade(px, x, mid, -0.14f);

        int seamTop = Random.Range(3, Size - 3);
        int seamBottom = Random.Range(3, Size - 3);

        for (int y = mid + 1; y < Size; y++) Shade(px, seamTop, y, -0.11f);
        for (int y = 0; y < mid; y++) Shade(px, seamBottom, y, -0.11f);

        // El canto encendido de cada hilada: la luz viene de adentro de la
        // sala y pega en la cara de arriba de cada bloque.
        for (int x = 0; x < Size; x++)
        {
            Shade(px, x, Size - 1, 0.16f);
            Shade(px, x, mid - 1, 0.1f);
        }

        // Manchas de piedra, suaves, para que dos paredes no sean idénticas.
        for (int i = 0; i < 12; i++)
        {
            Shade(px, Random.Range(0, Size), Random.Range(0, Size), Random.Range(-0.05f, 0.05f));
        }

        if (facingFloor)
        {
            // El grosor: las dos filas de abajo casi negras. Es el canto del
            // bloque visto desde el corredor.
            for (int x = 0; x < Size; x++)
            {
                Shade(px, x, 0, -0.62f);
                Shade(px, x, 1, -0.44f);
                Shade(px, x, 2, -0.24f);
            }
        }

        Random.state = before;
        return FromPixels(px, Tile.ColliderType.Grid);
    }

    /// <summary>La sombra que una pared proyecta sobre el piso de abajo.
    ///
    /// SE DEGRADA EN CINCO FILAS y no es una banda plana: una sombra de borde
    /// duro se lee como una mancha pintada, y una que se desvanece se lee como
    /// luz tapada.</summary>
    private static void DropShadow(Color[] px)
    {
        const int depth = 6;

        for (int d = 0; d < depth; d++)
        {
            int y = Size - 1 - d;

            // Arranca fuerte pegada a la pared y se apaga hacia adentro. El
            // primer render salio con -0.3 y la sombra no se veia: la pared
            // seguia pareciendo pegada al piso en vez de apoyada sobre el.
            float amount = -0.45f * (1f - d / (float)depth);

            for (int x = 0; x < Size; x++) Shade(px, x, y, amount);
        }
    }

    // ============================================================= utilería

    private static Color[] Fill(Color color)
    {
        Color[] px = new Color[Size * Size];
        for (int i = 0; i < px.Length; i++) px[i] = color;

        return px;
    }

    private static void Shade(Color[] px, int x, int y, float amount)
    {
        if (x < 0 || y < 0 || x >= Size || y >= Size) return;

        px[y * Size + x] = Tint(px[y * Size + x], amount);
    }

    /// <summary>Aclara u oscurece SIN cambiar de color. Es lo que mantiene la
    /// paleta: un gris sombreado sigue siendo gris, un azul iluminado sigue
    /// siendo azul.</summary>
    private static Color Tint(Color color, float amount)
    {
        if (amount >= 0f)
        {
            return new Color(
                Mathf.Clamp01(color.r + (1f - color.r) * amount),
                Mathf.Clamp01(color.g + (1f - color.g) * amount),
                Mathf.Clamp01(color.b + (1f - color.b) * amount), color.a);
        }

        float keep = 1f + amount;

        return new Color(Mathf.Clamp01(color.r * keep), Mathf.Clamp01(color.g * keep),
            Mathf.Clamp01(color.b * keep), color.a);
    }

    /// <summary>Siembra el azar para ESTA variante y devuelve el estado
    /// anterior.
    ///
    /// Mismo cuidado que el generador del mapa: `Random` es de todo Unity, y
    /// dibujar tiles no tiene por qué enganchar el resto de la partida a una
    /// semilla. Quien llama devuelve el estado al terminar.</summary>
    private static Random.State Seed(int seed)
    {
        Random.State before = Random.state;
        Random.InitState(seed);

        return before;
    }

    private static Tile Pick(ref Tile[] cache, int variant, System.Func<int, Tile> make)
    {
        if (cache == null) cache = new Tile[Variants];

        int index = ((variant % Variants) + Variants) % Variants;

        if (cache[index] == null) cache[index] = make(index);

        return cache[index];
    }

    private static Tile Flat(Color color)
    {
        return FromPixels(Fill(color), Tile.ColliderType.None);
    }

    private static Tile FromPixels(Color[] px, Tile.ColliderType colliderType)
    {
        Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);

        tex.SetPixels(px);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.Apply();

        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
        tile.color = Color.white;
        tile.colliderType = colliderType;

        return tile;
    }
}
