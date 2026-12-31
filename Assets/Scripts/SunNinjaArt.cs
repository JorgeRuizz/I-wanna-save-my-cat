using System.Collections.Generic;
using UnityEngine;

/// <summary>Las cinco estrellas del Ninja del Sol.</summary>
public enum SunNinjaStarType
{
    /// <summary>Cuatro puntas anchas, núcleo blanco. Interrumpe el ataque.</summary>
    DestelloSolar = 0,

    /// <summary>Cinco puntas. Manda al enemigo a donde ESTABAS.</summary>
    RastroFalso = 1,

    /// <summary>Tres puntas curvas asimétricas. Lo saca de lado.</summary>
    BrujulaRota = 2,

    /// <summary>Ocho rayos cortos y un anillo. Lo empuja una loseta.</summary>
    CoronaSolar = 3,

    /// <summary>Seis puntas en dos tonos. Le confunde el próximo ataque.</summary>
    SenalCruzada = 4
}

/// <summary>
/// El dibujo de las cinco estrellas y del ícono, generado por código.
///
/// ====================== POR QUÉ SALEN DE UNA FÓRMULA Y NO DE CINCO GRILLAS ======================
///
/// Todo el arte de este juego se escribe como matrices de caracteres, y para
/// un látigo o un escudo eso es lo correcto: son formas que hay que dibujar a
/// mano porque no las describe ninguna cuenta.
///
/// Una estrella de N puntas SÍ la describe una cuenta —el radio en función
/// del ángulo— y acá hacen falta cinco que se distingan ENTRE SÍ. Dibujadas a
/// mano, la de seis puntas y la de cinco salen con grosores de punta
/// distintos sin querer, y entonces lo que las diferencia deja de ser la
/// silueta (que es lo que el pedido quiere que las diferencie) y pasa a ser
/// el pulso de quien las dibujó. Con una sola fórmula y cinco juegos de
/// parámetros, las cinco comparten exactamente la misma densidad de píxel y
/// lo único que cambia es la cantidad y la forma de las puntas.
///
/// El contorno de un píxel lo pone `ProceduralSpriteUtils.ApplyOutline`, que
/// es el mismo que usan los demás sprites generados del juego.
///
/// ====================== LA ESCALA ======================
///
/// 16 × 16 píxeles de arte a 16 píxeles por unidad: UNA loseta de lienzo, con
/// la figura ocupando unos 9 píxeles —poco más de media loseta—. Esos 16 por
/// loseta son la densidad del resto del juego (ver `ESTILO_PIXEL.md`: el
/// goblin mide 13×14 sobre un lienzo de 32 a 32 ppu, o sea los mismos 16 por
/// loseta). Una estrella de 9 píxeles girada 45° abarca 12.7, así que entra
/// entera en el lienzo sin que la rotación le coma las puntas.
/// </summary>
public static class SunNinjaArt
{
    /// <summary>El lienzo, en píxeles de arte.</summary>
    private const int Canvas = 16;

    /// <summary>Píxeles de arte por unidad de mundo. Ver la nota de escala.</summary>
    private const float PixelsPerUnit = 16f;

    // ====================== LA PALETA ======================
    //
    // La del pedido, tal cual. El casi blanco queda RESERVADO para núcleos y
    // chispas: es el único valor que no se repite en ningún relleno, así que
    // es lo que hace que el centro de la estrella se lea como fuego y no como
    // un agujero.

    private static readonly Color Outline = Hex(0x181425);
    private static readonly Color GoldShadow = Hex(0xA75A1C);
    private static readonly Color Gold = Hex(0xF9A92F);
    private static readonly Color Yellow = Hex(0xFFE36A);
    private static readonly Color Flash = Hex(0xFFF7C9);

    /// <summary>El color de las chispas y la estela, para que quien las tire
    /// no vuelva a elegir un amarillo parecido por su cuenta.</summary>
    public static Color TrailColor => Yellow;

    public static Color SparkColor => Flash;

    private static Color Hex(int rgb)
    {
        return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f,
            (rgb & 0xFF) / 255f, 1f);
    }

    // ====================== LOS CINCO JUEGOS DE PARÁMETROS ======================

    /// <summary>Cómo es cada estrella. Lo único que las separa.</summary>
    private struct Recipe
    {
        /// <summary>Cuántas puntas.</summary>
        public int Points;

        /// <summary>Radio del valle entre puntas y radio de la punta, en
        /// píxeles de arte. La diferencia entre los dos es lo "picuda" que
        /// se ve; el valle grande da un anillo, el chico da una estrella
        /// flaca.</summary>
        public float Inner;
        public float Outer;

        /// <summary>Qué tan afiladas salen. 1 es una punta redonda y gorda;
        /// más alto, una aguja.</summary>
        public float Sharpness;

        /// <summary>Cuánto se tuercen las puntas (grados por píxel de radio).
        /// Cero da puntas rectas; con esto salen curvas, como una sierra
        /// circular.</summary>
        public float Twist;

        /// <summary>Cuánto se deforma el reparto de las puntas. Cero las deja
        /// repartidas parejo; con esto quedan desparejas a propósito.</summary>
        public float Skew;

        /// <summary>Si las puntas alternan dos tonos de oro.</summary>
        public bool TwoTone;
    }

    private static Recipe RecipeFor(SunNinjaStarType type)
    {
        switch (type)
        {
            // Cuatro puntas ANCHAS: el valle alto y la punta poco afilada son
            // lo que las engorda. Es la que tiene el núcleo más grande.
            case SunNinjaStarType.DestelloSolar:
                return new Recipe { Points = 4, Inner = 2.6f, Outer = 7.2f, Sharpness = 1.1f };

            // Cinco puntas finas: la estrella "clásica", la que se reconoce
            // de lejos aunque gire.
            case SunNinjaStarType.RastroFalso:
                return new Recipe { Points = 5, Inner = 2.2f, Outer = 7.2f, Sharpness = 1.9f };

            // Tres puntas curvas y desparejas. El `Skew` es el motivo por el
            // que se llama "rota": mirada quieta se nota que no está
            // centrada, y girando se nota que cojea.
            case SunNinjaStarType.BrujulaRota:
                return new Recipe { Points = 3, Inner = 2.1f, Outer = 7.2f, Sharpness = 1.5f,
                    Twist = 9f, Skew = 0.26f };

            // Ocho rayos CORTOS sobre un anillo: valle casi tan grande como
            // la punta. A ocho puntas afiladas no les quedaría píxel entre
            // medio, así que acá la forma es el anillo y las puntas son el
            // borde dentado.
            case SunNinjaStarType.CoronaSolar:
                return new Recipe { Points = 8, Inner = 4.6f, Outer = 7.2f, Sharpness = 1f };

            // Seis puntas en dos tonos: las tres de un oro y las tres de
            // otro, que es lo que la hace leerse como dos señales cruzadas.
            default:
                return new Recipe { Points = 6, Inner = 2.4f, Outer = 7.2f, Sharpness = 1.6f,
                    TwoTone = true };
        }
    }

    // ====================== LOS SPRITES, UNA SOLA VEZ ======================
    //
    // Se generan al primer pedido y se comparten. Cada disparo instancia su
    // proyectil, no su textura (pedido): una ráfaga de cinco en pantalla son
    // cinco `SpriteRenderer` apuntando a cinco texturas que ya existían.

    private static readonly Dictionary<SunNinjaStarType, Sprite> Stars =
        new Dictionary<SunNinjaStarType, Sprite>();

    /// <summary>La estrella que vuela.
    ///
    /// ====================== ES EL SOL DE LAS MONEDAS ======================
    ///
    /// Pedido: "a las estrellas ninja hay que ponerles exactamente el mismo
    /// diseno que las monedas, recientemente se actualizaron a soles que
    /// parecen estrellas ninja tambien, usemos el mismo diseno en ambos".
    ///
    /// Asi que esto ya no dibuja nada: devuelve el sol de `SunCoinArt`, el
    /// mismo pixel por pixel. No una copia parecida — el mismo arte, que es lo
    /// unico que garantiza que sigan iguales el dia que se retoque el sol.
    ///
    /// MIDE LO MISMO QUE ANTES: 21 pixeles a 21 por unidad es una unidad de
    /// mundo, igual que los 16 a 16 de la receta vieja. El tamanio en pantalla
    /// no cambia; cambia el dibujo.
    ///
    /// LO QUE SE PIERDE, Y SE PIERDE A SABIENDAS: las cinco variantes tenian
    /// cada una su silueta —cuatro puntas anchas, cinco finas, tres torcidas—
    /// y esa silueta decia que hacia cada una. Ahora las cinco se ven igual y
    /// esa lectura se va. Las recetas se dejan abajo, sin usar: el dia que se
    /// quiera volver a distinguirlas, estan.</summary>
    public static Sprite Star(SunNinjaStarType type)
    {
        if (Stars.TryGetValue(type, out Sprite cached) && cached != null) return cached;

        Sprite made = SunCoinArt.Icon(CoinCanvas, Color.white, CoinCanvas);
        Stars[type] = made;

        return made;
    }

    /// <summary>Lo que mide el sol de las monedas, de lado. Ver `SunCoinArt.Face`.</summary>
    private const int CoinCanvas = 21;

    private static readonly Dictionary<int, Sprite> Icons = new Dictionary<int, Sprite>();

    /// <summary>El ícono del pickup, el HUD y la tienda: la estrella de seis
    /// puntas en diagonal sobre un halo solar.
    ///
    /// ES LA DE SEIS Y NO UNA SEXTA FORMA: el ícono tiene que decir "Ninja
    /// del Sol", no "esta variante". La de seis puntas es la única de las
    /// cinco que se lee igual de bien chiquita (la de ocho se empasta y la de
    /// tres parece un error de dibujo), así que representa a las cinco.</summary>
    public static Sprite Icon(int size)
    {
        if (size < 8) size = 8;
        if (Icons.TryGetValue(size, out Sprite cached) && cached != null) return cached;

        Texture2D texture = ProceduralSpriteUtils.NewTransparentTexture(size);
        float center = (size - 1) * 0.5f;

        // EL HALO PRIMERO, para que la estrella lo tape donde se encima. Es un
        // anillo de un píxel en oro oscuro: insinúa el sol sin competirle a
        // la estrella, que es lo que tiene que mirarse.
        float halo = size * 0.46f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                if (distance <= halo && distance >= halo - 1f)
                    texture.SetPixel(x, y, GoldShadow);
            }
        }

        // Y la estrella encima, girada 45°: en diagonal es como se dibuja una
        // estrella ninja cuando está quieta, y además separa su silueta del
        // anillo redondo de atrás.
        Recipe recipe = RecipeFor(SunNinjaStarType.SenalCruzada);
        float scale = size / (float)Canvas;
        recipe.Inner *= scale;
        recipe.Outer *= scale * 0.82f;

        Paint(texture, size, recipe, 45f);
        ProceduralSpriteUtils.ApplyOutline(texture, size, Outline);
        texture.Apply(false, true);

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
        sprite.name = "IconoNinjaDelSol" + size;
        Icons[size] = sprite;

        return sprite;
    }

    private static Sprite Build(string name, int size, Recipe recipe, float pixelsPerUnit)
    {
        Texture2D texture = ProceduralSpriteUtils.NewTransparentTexture(size);

        Paint(texture, size, recipe, 0f);
        ProceduralSpriteUtils.ApplyOutline(texture, size, Outline);
        texture.Apply(false, true);

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
        sprite.name = name;

        return sprite;
    }

    /// <summary>Pinta el cuerpo de la estrella. El contorno lo pone después
    /// `ApplyOutline`, así que acá no se dibuja ningún borde.
    ///
    /// ====================== POR QUÉ EL RADIO SE MIDE Y NO SE RECORRE ======================
    ///
    /// Se podría recorrer el borde punto por punto y rellenar el polígono.
    /// Recorrer un borde en píxeles grandes deja huecos —dos puntos seguidos
    /// de la curva pueden caer en el mismo píxel o saltearse uno—, y taparlos
    /// pide un relleno aparte que en una punta de un píxel de ancho se
    /// desborda.
    ///
    /// Preguntándole a CADA píxel si está adentro no hay huecos que tapar: un
    /// píxel está o no está, y la figura queda cerrada por construcción. Son
    /// 256 preguntas por estrella, una sola vez en toda la partida.</summary>
    private static void Paint(Texture2D texture, int size, Recipe recipe, float rotationDegrees)
    {
        float center = (size - 1) * 0.5f;
        float rotation = rotationDegrees * Mathf.Deg2Rad;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float radius = Mathf.Sqrt(dx * dx + dy * dy);
                if (radius > recipe.Outer) continue;

                float angle = Mathf.Atan2(dy, dx) - rotation;

                // EL TWIST SE APLICA ACÁ Y NO AL BORDE: torcer el ángulo en
                // función del radio es lo que curva la punta, porque la parte
                // de afuera de la misma punta queda rotada respecto de la de
                // adentro.
                angle += radius * recipe.Twist * Mathf.Deg2Rad;

                // Y EL SKEW DEFORMA EL REPARTO: sin esto las puntas salen
                // exactamente cada 360/N grados.
                float shaped = angle + recipe.Skew * Mathf.Sin(angle * recipe.Points);

                float lobe = Mathf.Abs(Mathf.Cos(shaped * recipe.Points * 0.5f));
                float edge = recipe.Inner + (recipe.Outer - recipe.Inner)
                    * Mathf.Pow(lobe, recipe.Sharpness);

                if (radius > edge) continue;

                texture.SetPixel(x, y, Shade(recipe, radius, shaped, edge));
            }
        }
    }

    /// <summary>De qué color es este píxel de adentro de la estrella.
    ///
    /// Tres franjas y una luz: núcleo casi blanco, cuerpo de oro, sombra en
    /// la mitad de abajo y amarillo en el filo de cada punta. La luz entra
    /// SIEMPRE desde arriba, que es la convención del resto del arte del
    /// juego — una estrella que gira con la sombra pegada a un lado se lee
    /// como que gira, y una con la sombra fija se leería como un dibujo
    /// plano.</summary>
    private static Color Shade(Recipe recipe, float radius, float angle, float edge)
    {
        if (radius <= 1.35f) return Flash;

        // El filo: el último píxel de cada punta, donde pega la luz.
        if (edge - radius <= 1.05f && radius > recipe.Inner) return Yellow;

        // Las puntas alternadas de la Señal Cruzada. Se decide por el número
        // de punta, no por el ángulo crudo, para que el corte caiga en el
        // valle entre dos puntas y no por la mitad de una.
        if (recipe.TwoTone)
        {
            int lobeIndex = Mathf.FloorToInt((angle + Mathf.PI * 2f + Mathf.PI / recipe.Points)
                / (Mathf.PI * 2f / recipe.Points));
            if (lobeIndex % 2 == 0) return GoldShadow;
        }

        return Mathf.Sin(angle) < -0.35f ? GoldShadow : Gold;
    }
}
