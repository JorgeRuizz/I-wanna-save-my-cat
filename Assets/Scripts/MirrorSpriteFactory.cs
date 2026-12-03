using UnityEngine;

/// <summary>
/// El espejo de pared y su versión rota, dibujados por código como el resto
/// del arte de este juego.
///
/// ====================== DE MUEBLE A PARED ======================
///
/// Era un espejo de pie de 1 x 1.6 casillas parado en medio del cuarto, con
/// marco de madera marrón. Dos problemas: ocupaba piso como un mueble más —y
/// un espejo suelto en el paso es un espejo que estorba— y la madera era del
/// mismo material ajeno que tenía el librero antes de su rediseño.
///
/// Ahora es un espejo COLGADO: cabe en una sola casilla de pared y se coloca
/// sobre la cara visible de un muro, mirando hacia el cuarto. Su marco y
/// cristal tienen la paleta violeta oscura de las fuerzas enemigas y pequeñas
/// descargas pixeladas; el generador lo ancla a celdas de pared con piso
/// enfrente (ver `PlaceMirrors`).
///
/// ====================== TIENE QUE LEERSE COMO ESPEJO, NO COMO VENTANA ======================
///
/// Un rectángulo claro con marco es una ventana. Lo que lo convierte en espejo
/// es el BRILLO DIAGONAL: esa franja clara cruzada que todo el mundo reconoce
/// como un reflejo, aunque no refleje nada de verdad.
///
/// Y la versión rota no es la misma con grietas encima: le FALTA vidrio. Los
/// huecos negros entre esquirlas son lo que dice "esto ya no refleja", que es
/// justo el estado en que el jugador tiene que saber que está.
/// </summary>
public static class MirrorSpriteFactory
{
    /// <summary>24 x 26 a 32 por unidad: 0.75 x 0.81 casillas. MENOS de una
    /// celda a propósito — el espejo cuelga DENTRO de un bloque de pared, y si
    /// llenara la celda completa taparía las juntas del muro y se leería como
    /// un parche y no como un objeto colgado.</summary>
    private const int W = 24;
    private const int H = 26;

    private const float PixelsPerUnit = 32f;

    private static readonly Color Outline = new Color(0.045f, 0.025f, 0.075f);

    // El espejo es una pieza de magia enemiga, no una ventana de piedra.
    private static readonly Color Frame = new Color(0.22f, 0.15f, 0.34f);
    private static readonly Color FrameDark = new Color(0.105f, 0.075f, 0.19f);
    private static readonly Color FrameLight = new Color(0.38f, 0.26f, 0.55f);

    private static readonly Color Glass = new Color(0.32f, 0.24f, 0.47f);
    private static readonly Color GlassDeep = new Color(0.13f, 0.105f, 0.25f);
    private static readonly Color Shine = new Color(0.77f, 0.67f, 0.96f);
    private static readonly Color Void = new Color(0.035f, 0.022f, 0.065f);
    private static readonly Color ElectricShade = new Color(0.32f, 0.12f, 0.57f, 0.78f);
    private static readonly Color Electric = new Color(0.63f, 0.34f, 0.91f, 0.9f);
    private static readonly Color ElectricCore = new Color(0.82f, 0.69f, 1f, 0.94f);

    private static Sprite whole;
    private static Sprite broken;
    private static Sprite wholeAlternate;
    private static Sprite brokenAlternate;

    public static Sprite Whole => whole != null ? whole : (whole = Build(false));
    public static Sprite Broken => broken != null ? broken : (broken = Build(true));
    public static Sprite WholeAlternate => wholeAlternate != null ? wholeAlternate : (wholeAlternate = Build(false, true));
    public static Sprite BrokenAlternate => brokenAlternate != null ? brokenAlternate : (brokenAlternate = Build(true, true));

    private static Sprite Build(bool shattered, bool alternateElectricity = false)
    {
        Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color[] px = new Color[W * H];
        for (int i = 0; i < px.Length; i++) px[i] = new Color(0f, 0f, 0f, 0f);
        tex.SetPixels(px);

        // EL MARCO, de piedra, con luz arriba-izquierda y sombra abajo-derecha.
        for (int x = 0; x < W; x++)
        {
            for (int y = 0; y < H; y++)
            {
                bool border = x < 2 || x >= W - 2 || y < 2 || y >= H - 2;
                if (!border) continue;

                Color c = Frame;
                if (x < 2 || y >= H - 2) c = FrameLight;
                if (x >= W - 2 || y < 2) c = FrameDark;

                tex.SetPixel(x, y, c);
            }
        }

        // El contorno exterior, para que se recorte contra la pared en la que
        // cuelga: espejo y muro comparten paleta y sin esta línea se funden.
        for (int x = 0; x < W; x++)
        {
            tex.SetPixel(x, 0, Outline);
            tex.SetPixel(x, H - 1, Outline);
        }

        for (int y = 0; y < H; y++)
        {
            tex.SetPixel(0, y, Outline);
            tex.SetPixel(W - 1, y, Outline);
        }

        // EL CRISTAL. Más oscuro abajo: refleja el piso del cuarto en su mitad
        // inferior, y ese degradado le da profundidad sin dibujar nada dentro.
        for (int x = 2; x < W - 2; x++)
        {
            for (int y = 2; y < H - 2; y++)
            {
                float t = (y - 2) / (float)(H - 5);
                tex.SetPixel(x, y, Color.Lerp(GlassDeep, Glass, t));
            }
        }

        // EL BRILLO DIAGONAL, lo que lo vuelve un espejo.
        for (int i = 0; i < H; i++)
        {
            int x = 3 + i / 3;
            int y = H - 4 - i;

            if (y < 3) break;

            tex.SetPixel(x, y, Shine);
            if (x + 1 < W - 2) tex.SetPixel(x + 1, y, Shine);
        }

        // Relámpagos cortos, integrados al cristal para que no tapen el
        // reflejo. Dos variantes desplazadas un píxel producen un pulso
        // discreto sin partículas ni objetos adicionales en la escena.
        DrawElectricFilament(tex, alternateElectricity);

        if (!shattered)
        {
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H),
                new Vector2(0.5f, 0.5f), PixelsPerUnit);
        }

        // ROTO: fisuras que salen del punto de impacto, y vidrio que falta.
        // El hueco negro es lo que de verdad comunica "roto": unas líneas
        // encima se leerían como suciedad.
        System.Random rng = new System.Random(4211);

        int cx = W / 2;
        int cy = H / 2 + 1;

        for (int arm = 0; arm < 5; arm++)
        {
            float angle = arm * Mathf.PI * 2f / 5f + 0.4f;
            float fx = cx;
            float fy = cy;

            for (int step = 0; step < 14; step++)
            {
                fx += Mathf.Cos(angle) + (rng.Next(0, 3) - 1) * 0.35f;
                fy += Mathf.Sin(angle) + (rng.Next(0, 3) - 1) * 0.35f;

                int x = Mathf.RoundToInt(fx);
                int y = Mathf.RoundToInt(fy);

                if (x < 2 || x >= W - 2 || y < 2 || y >= H - 2) break;

                tex.SetPixel(x, y, Void);
            }
        }

        // Y tres esquirlas que faltan del todo.
        for (int n = 0; n < 3; n++)
        {
            int hx = 3 + rng.Next(0, W - 8);
            int hy = 4 + rng.Next(0, H - 10);
            int size = 2 + rng.Next(0, 3);

            for (int x = hx; x < hx + size && x < W - 2; x++)
            {
                for (int y = hy; y < hy + size && y < H - 2; y++)
                {
                    tex.SetPixel(x, y, Void);
                }
            }
        }

        // Unos pocos destellos quedan en el borde de las fisuras: el espejo
        // roto conserva el hueco oscuro y a la vez muestra que la magia sigue
        // activa hasta que se repara.
        int glowX = alternateElectricity ? cx + 5 : cx - 5;
        int glowY = cy + 4;
        tex.SetPixel(glowX, glowY, ElectricCore);
        tex.SetPixel(glowX - 1, glowY + 1, Electric);
        tex.SetPixel(glowX + 1, glowY - 1, ElectricShade);

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, W, H),
            new Vector2(0.5f, 0.5f), PixelsPerUnit);
    }

    private static void DrawElectricFilament(Texture2D tex, bool alternate)
    {
        int leftOffset = alternate ? 1 : 0;
        int rightOffset = alternate ? -1 : 0;

        SetSafePixel(tex, 4 + leftOffset, 11, ElectricShade);
        SetSafePixel(tex, 5 + leftOffset, 10, Electric);
        SetSafePixel(tex, 4 + leftOffset, 9, ElectricCore);
        SetSafePixel(tex, 6 + leftOffset, 8, Electric);

        SetSafePixel(tex, 19 + rightOffset, 10, ElectricShade);
        SetSafePixel(tex, 18 + rightOffset, 9, Electric);
        SetSafePixel(tex, 19 + rightOffset, 8, ElectricCore);
        SetSafePixel(tex, 17 + rightOffset, 7, Electric);

        // Chispas secundarias muy tenues en lados opuestos para sugerir que la
        // energía recorre el marco, sin ampliar su silueta ni cubrir el brillo.
        if (alternate)
        {
            SetSafePixel(tex, 7, 21, ElectricShade);
            SetSafePixel(tex, 16, 4, Electric);
        }
        else
        {
            SetSafePixel(tex, 6, 20, Electric);
            SetSafePixel(tex, 17, 5, ElectricShade);
        }
    }

    private static void SetSafePixel(Texture2D tex, int x, int y, Color color)
    {
        if (x >= 2 && x < W - 2 && y >= 2 && y < H - 2)
            tex.SetPixel(x, y, color);
    }
}
