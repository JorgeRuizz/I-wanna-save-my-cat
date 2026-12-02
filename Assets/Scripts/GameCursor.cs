using UnityEngine;

/// <summary>
/// La mira del juego: un cursor propio, grande y de colores que no se
/// confunden con nada del mapa.
///
/// ====================== POR QUÉ NO SIRVE EL DEL SISTEMA ======================
///
/// La flecha blanca de Windows se pierde adentro del caos: es chica, es de un
/// color que el juego usa todo el tiempo (las partículas, los números de
/// daño, los huesos del Esqueleto) y además no tiene forma propia — a 60
/// enemigos en pantalla, buscar dónde está apuntando uno es perder el medio
/// segundo que costaba el tiro.
///
/// Esta en cambio es una MIRA: cuatro brazos separados por un hueco central,
/// que es la forma universal de "acá apunto". El hueco importa tanto como los
/// brazos — un cursor macizo tapa justo el píxel al que se le quiere pegar.
///
/// ====================== LOS COLORES Y EL CONTORNO ======================
///
/// Ámbar encendido con un borde negro de un píxel, igual que todo el arte de
/// este juego. El borde es lo que la hace legible SIEMPRE: sobre el piso
/// claro, sobre una Grieta violeta o sobre una explosión blanca, el contorno
/// la recorta igual. Un cursor de un solo color brillante desaparece en
/// cuanto pasa por encima de algo brillante.
///
/// ====================== SE DIBUJA, NO SE SIGUE ======================
///
/// Es un `Cursor.SetCursor` de Unity, no un objeto que persigue al mouse en
/// `Update`. La diferencia se nota: un objeto que persigue siempre va un
/// cuadro atrás del puntero real, y con el juego a 30 fps o con el tiempo
/// detenido (la Tienda pausa) se despega visiblemente. El del sistema lo
/// dibuja el sistema operativo y es exacto, cueste lo que cueste el cuadro.
///
/// Y POR ESO EL PUNTO CALIENTE VA AL CENTRO: lo que apunta es el agujero del
/// medio de la mira, no su esquina superior izquierda.
/// </summary>
public static class GameCursor
{
    /// <summary>Lado del dibujo, en píxeles. 32 es grande para un cursor —el
    /// del sistema mide 16— y ese es el punto: tiene que encontrarse sin
    /// buscarlo.</summary>
    private const int Size = 32;

    /// <summary>Largo de cada brazo y hueco central, en píxeles.</summary>
    private const int ArmLength = 10;
    private const int Gap = 4;
    private const int Thickness = 2;

    private static readonly Color Core = new Color(1f, 0.74f, 0.16f);
    private static readonly Color Hot = new Color(1f, 0.95f, 0.55f);
    private static readonly Color Outline = new Color(0.05f, 0.03f, 0.04f);

    private static Texture2D cursorTexture;

    /// <summary>Se pone sola al arrancar la escena, y se repone en cada
    /// recarga: este juego recarga la misma escena para cambiar de nivel, y
    /// algunas cosas (abrir un menú del sistema, perder el foco) devuelven el
    /// cursor del sistema sin avisar.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        Apply();

        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene,
        UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        Apply();
    }

    public static void Apply()
    {
        if (cursorTexture == null) cursorTexture = Build();

        // El punto caliente es el CENTRO del dibujo: lo que apunta es el
        // agujero del medio de la mira.
        Cursor.SetCursor(cursorTexture, new Vector2(Size * 0.5f, Size * 0.5f),
            CursorMode.Auto);
    }

    private static Texture2D Build()
    {
        Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color clear = new Color(0f, 0f, 0f, 0f);
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++) tex.SetPixel(x, y, clear);
        }

        int center = Size / 2;

        // Los cuatro brazos, desde el borde del hueco hacia afuera.
        for (int d = Gap; d < Gap + ArmLength; d++)
        {
            // Las puntas se encienden: le dan dirección a cada brazo.
            Color tone = d >= Gap + ArmLength - 3 ? Hot : Core;

            for (int t = 0; t < Thickness; t++)
            {
                int off = t - Thickness / 2;

                Put(tex, center + off, center + d, tone);   // arriba
                Put(tex, center + off, center - d, tone);   // abajo
                Put(tex, center + d, center + off, tone);   // derecha
                Put(tex, center - d, center + off, tone);   // izquierda
            }
        }

        // Un punto en el medio del hueco: marca el píxel exacto al que se
        // apunta sin llegar a taparlo.
        Put(tex, center, center, Hot);

        // El contorno, al final, para que nada lo pise. Mismo criterio que
        // todos los sprites del juego: es lo que lo hace legible encima de
        // cualquier fondo.
        Outline1Px(tex);

        tex.Apply();
        return tex;
    }

    private static void Put(Texture2D tex, int x, int y, Color color)
    {
        if (x < 0 || y < 0 || x >= Size || y >= Size) return;

        tex.SetPixel(x, y, color);
    }

    /// <summary>Borde negro calcado a la silueta. No se usa
    /// `ProceduralSpriteUtils.ApplyOutline` porque acá el resultado es una
    /// TEXTURA de cursor, no un `Sprite`, y esa utilidad trabaja sobre el
    /// tamaño de un sprite — la cuenta es la misma, pero la firma no encaja.</summary>
    private static void Outline1Px(Texture2D tex)
    {
        Color[] original = tex.GetPixels();

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                if (original[y * Size + x].a > 0.01f) continue;

                bool touches = false;

                for (int dy = -1; dy <= 1 && !touches; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx;
                        int ny = y + dy;

                        if (nx < 0 || ny < 0 || nx >= Size || ny >= Size) continue;
                        if (original[ny * Size + nx].a <= 0.01f) continue;

                        touches = true;
                        break;
                    }
                }

                if (touches) tex.SetPixel(x, y, Outline);
            }
        }
    }
}
