using UnityEngine;
using UnityEngine.UI;

/// <summary>El pulso del Centro en el HUD. Cada ladera se recorre en seis segundos.</summary>
public sealed class EarthPulseMini : MonoBehaviour
{
    private const float RiseSeconds = 6f;
    private const float CycleSeconds = RiseSeconds * 2f;
    internal const int Width = 120;
    internal const int Height = 56;
    private const int EarthRadius = 9;
    private const float EarthX = 0.42f;
    private const float GapFromHud = 8f;
    private const int ValleyY = EarthRadius + PulseScene.Inset;
    internal const int PeakY = Height - ValleyY;
    private const int Amplitude = PeakY - ValleyY;
    internal const int ToothWidth = 72;

    private static EarthPulseMini instance;
    private RectTransform root;
    private PulseScene scene;
    private RectTransform earth;

    internal static void Ensure()
    {
        if (instance != null) return;

        GameObject canvasObject = GameObject.Find("Canvas");
        if (canvasObject == null) return;

        Transform parent = canvasObject.transform;
        GameObject playerHud = UiFind.InCanvas("Player HUD");
        if (playerHud != null) parent = playerHud.transform;

        GameObject host = new GameObject("PulsoDeLaTierra", typeof(RectTransform));
        host.transform.SetParent(parent, false);

        instance = host.AddComponent<EarthPulseMini>();
        instance.Build();
    }

    private void Build()
    {
        root = (RectTransform)transform;
        root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
        root.pivot = new Vector2(0f, 1f);
        root.sizeDelta = new Vector2(Width, Height);
        root.gameObject.AddComponent<RectMask2D>();

        Image frame = root.gameObject.AddComponent<Image>();
        AbilityHudArt.StylePlate(frame, AbilityHudArt.PlateOn, 1f);
        frame.raycastTarget = false;

        GameObject art = new GameObject("MontañaYEstrellas", typeof(RectTransform));
        art.transform.SetParent(root, false);
        var artRect = (RectTransform)art.transform;
        artRect.anchorMin = Vector2.zero;
        artRect.anchorMax = Vector2.one;
        artRect.offsetMin = artRect.offsetMax = Vector2.zero;

        scene = art.AddComponent<PulseScene>();
        scene.raycastTarget = false;

        GameObject planeta = new GameObject("Tierra", typeof(RectTransform));
        planeta.transform.SetParent(root, false);
        earth = (RectTransform)planeta.transform;
        earth.anchorMin = earth.anchorMax = Vector2.zero;
        earth.pivot = new Vector2(0.5f, 0.5f);
        earth.sizeDelta = Vector2.one * (EarthRadius * 2f);

        Image planetaArt = planeta.AddComponent<Image>();
        planetaArt.sprite = EarthSpriteFactory.Build(32,
            new Color(0.16f, 0.42f, 0.78f), new Color(0.27f, 0.62f, 0.34f));
        planetaArt.sprite.texture.filterMode = FilterMode.Point;
        planetaArt.raycastTarget = false;
    }

    // Tanto el relieve de la textura como el Centro leen esta misma curva.
    internal static float SurfaceAt(float x, float scroll)
    {
        float t = Mathf.Repeat((x + scroll) / ToothWidth, 1f);
        float climb = t < 0.5f ? t * 2f : (1f - t) * 2f;
        return ValleyY + Amplitude * climb;
    }

    private void LateUpdate()
    {
        RectTransform panel = TopHud.PanelRect;
        if (panel == null) return;

        Vector2 at = panel.anchoredPosition;
        root.anchoredPosition = new Vector2(
            at.x + panel.rect.width + GapFromHud,
            at.y - panel.rect.height + Height);

        float time = Time.unscaledTime;
        float scroll = Mathf.Repeat(time / CycleSeconds, 2f) * ToothWidth;
        float x = Width * EarthX;
        Vector2 position = new Vector2(x, SurfaceAt(x, scroll));
        earth.anchoredPosition = position;
        scene.SetPulse(time, scroll, position);
    }
}

/// <summary>Ventana a la cordillera. El atlas se pinta una vez, después solo
/// se desplaza la zona visible de cada plano y se anima la luz.</summary>
internal sealed class PulseScene : MaskableGraphic
{
    internal const int Inset = 4;
    private const int ViewWidth = EarthPulseMini.Width - Inset * 2;
    private const int ViewHeight = EarthPulseMini.Height - Inset * 2;
    private const int FarPeriod = 64;
    private const int AtlasSize = ViewWidth + 2 * EarthPulseMini.ToothWidth;
    private const int Sky = 0;
    private const int Far = Sky + ViewHeight;
    private const int Ridge = Far + ViewHeight;
    private const int Foreground = Ridge + ViewHeight;
    private const int Halo = Foreground + ViewHeight;

    private static Texture2D atlas;
    private float time, scroll;
    private Vector2 center;

    public override Texture mainTexture
    {
        get
        {
            if (atlas == null) atlas = BuildAtlas();
            return atlas;
        }
    }

    internal void SetPulse(float time, float scroll, Vector2 position)
    {
        this.time = time;
        this.scroll = scroll;
        center = position;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vertices)
    {
        vertices.Clear();
        Rect r = rectTransform.rect;
        float left = r.xMin + Inset, bottom = r.yMin + Inset;
        Quad(vertices, left, bottom, ViewWidth, ViewHeight, 0, Sky);
        for (int i = 0; i < 7; i++)
        {
            float twinkle = Mathf.Sin(time * (2f * Mathf.PI / 3f) + i * 4.1f);
            int x = (i * 31 + 8) % 106 + 3;
            int y = (i * 11 + 12) % 17 + 28;
            Quad(vertices, left + x, bottom + y, 1, 1, 24, Halo, 0.7f + 0.3f * twinkle);
            if (twinkle > 0.6f)
                Quad(vertices, left + x - 1, bottom + y - 1, 3, 3, 26, Halo, twinkle);
        }

        // Una vuelta del fondo por cada dos cumbres, sin saltos al reiniciar.
        float farScroll = scroll * FarPeriod / (2f * EarthPulseMini.ToothWidth);
        Quad(vertices, left, bottom, ViewWidth, ViewHeight, farScroll, Far);
        Quad(vertices, left, bottom, ViewWidth, ViewHeight, scroll, Ridge);
        Quad(vertices, left, bottom, ViewWidth, ViewHeight, 0, Foreground);
        Quad(vertices, r.xMin + center.x - 10, r.yMin + center.y - 10, 20, 20, 0, Halo,
            0.89f + 0.11f * Mathf.Sin(time * Mathf.PI));
    }

    private static void Quad(VertexHelper mesh, float x, float y, int w, int h,
        float u, int v, float opacity = 1f)
    {
        float l = u / AtlasSize, b = (float)v / AtlasSize;
        float r = (u + w) / AtlasSize, t = (float)(v + h) / AtlasSize;
        int i = mesh.currentVertCount;
        Color32 tint = new Color32(255, 255, 255, (byte)(255f * opacity));
        mesh.AddVert(new Vector3(x, y), tint, new Vector2(l, b));
        mesh.AddVert(new Vector3(x, y + h), tint, new Vector2(l, t));
        mesh.AddVert(new Vector3(x + w, y + h), tint, new Vector2(r, t));
        mesh.AddVert(new Vector3(x + w, y), tint, new Vector2(r, b));
        mesh.AddTriangle(i, i + 1, i + 2);
        mesh.AddTriangle(i, i + 2, i + 3);
    }

    private static Color32 Ink(int rgb, byte alpha = 255)
    {
        return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, alpha);
    }

    private static Texture2D BuildAtlas()
    {
        var pixels = new Color32[AtlasSize * AtlasSize];
        for (int i = 0; i < AtlasSize; i++)
        {
            int x = i + Inset;
            // Se repite una franja al final para cruzar el límite sin costura.
            int ridge = Mathf.RoundToInt(EarthPulseMini.SurfaceAt(x, 0f));
            for (int row = 0; row < ViewHeight; row++)
            {
                int y = row + Inset;
                int index = row * AtlasSize + i;
                if (i < ViewWidth) pixels[index] = Night(x, y);
                pixels[index + Far * AtlasSize] = Horizon(x % FarPeriod, y);
                if (y <= ridge)
                    pixels[index + Ridge * AtlasSize] = Mountain(x, y, ridge);
            }
        }

        PaintForeground(pixels);
        PaintLights(pixels);
        var texture = new Texture2D(AtlasSize, AtlasSize, TextureFormat.RGBA32, false)
        {
            name = "PulsoCordillera",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private static Color32 Night(int x, int y)
    {
        int dx = x - 98, dy = y - 44;
        int d = dx * dx + dy * dy;
        if (d <= 22 && (dx - 2) * (dx - 2) + (dy - 2) * (dy - 2) > 17)
            return Ink(d > 16 ? 0xffc374 : 0xfff1be);
        if (d < 65) return Ink(0x37315d);

        // Bandas de luz y estrellas fijas, sin tocar el azar del juego.
        int star = (x * 239 + y * 317 + x * y * 13) % 197;
        if (star < 3) return Ink(star == 0 ? 0xd1e5ff : 0x747eb9);
        if (y >= 46) return Ink(0x100f27);
        if (y >= 40) return Ink(0x181738);
        if (y >= 35) return Ink(0x242250);
        if (y >= 29) return Ink(0x383268);
        if (y >= 24) return Ink(0x584478);
        return Ink(0x916082);
    }

    private static Color32 Horizon(int x, int y)
    {
        int west = 34 - Mathf.Abs(x - 17);
        int east = 29 - Mathf.Min(Mathf.Abs(x - 47), x + FarPeriod - 47) * 2 / 3;
        int height = Mathf.Max(west, east);
        if (y > height) return default(Color32);
        bool lit = west > east ? x < 17 : x >= 17 && x < 47;
        if (y >= height - 1 && y > 23) return Ink(0x9996c8);
        if (y >= 26 + (x / 3) % 4) return Ink(lit ? 0x8381b7 : 0x61659c);
        if (y >= 18) return Ink(lit ? 0x494580 : 0x323568);
        return Ink(0x282854);
    }

    private static Color32 Mountain(int x, int y, int top)
    {
        int period = EarthPulseMini.ToothWidth;
        int side = x % period - period / 2;
        int depth = top - y;
        int down = EarthPulseMini.PeakY - y;
        bool secondPeak = (x / period & 1) != 0;
        int fold = (secondPeak ? 1 : -1) * (down / 4 + (down / 7) % 2);
        bool lit = side < fold;
        // La línea de pulso recorre el filo. La nieve baja en lenguas
        // irregulares por las dos caras de cada cumbre.
        if (depth == 0) return Ink(y >= 34 ? 0xfffaf4 : 0x83e3ff);
        if (depth == 1) return Ink(y >= 34 ? 0xc7eeff : 0x4487bf);
        int tooth = Mathf.Abs((side + 40 + (secondPeak ? 3 : 0)) % 10 - 5);
        int snow = 29 + tooth + (side > 0 ? 2 : 0);
        if (y >= snow || (depth < 4 && y >= 28))
            return Ink(lit ? 0xe0f6ff : 0x87b5e8);
        if (y >= snow - 2) return Ink(lit ? 0x79a6da : 0x50669e);

        int seam = Mathf.Abs(side - fold);
        bool facet = seam < down / 6 || (seam > down / 3 && seam < down / 2);
        if (y < 11 + seam / 4) return Ink(0x181830);
        if (y < 19 + seam / 5) return Ink(lit && facet ? 0x343665 : 0x202040);
        if (lit) return Ink(facet ? 0x5269a3 : 0x3d508a);
        return Ink(facet ? 0x22244d : 0x303766);
    }

    // Siluetas cercanas en las orillas. El valle queda libre bajo el Centro.
    private static void PaintForeground(Color32[] pixels)
    {
        for (int x = Inset; x < EarthPulseMini.Width - Inset; x++)
        {
            int bank = Mathf.Max(0, 26 - Mathf.Min(x, EarthPulseMini.Width - x));
            int top = 5 + bank / 3 + (x / 3) % 2;
            for (int y = Inset; y <= top; y++)
                Front(pixels, x, y, y == top ? 0x28274b : 0x0d0c20);
        }
        Pine(pixels, 25, 8, 9);
        Pine(pixels, 90, 7, 7);
        Pine(pixels, 99, 9, 12);
        Pine(pixels, 110, 10, 19);

        string[] tower =
        {
            "......a......",
            "......tTTT...",
            "......tRRRTT.",
            "......tRr....",
            "......s......",
            "......s......",
            "iii..iii..iii",
            "ssm..ssm..ssm",
            "ssm..ssm..ssm",
            "sssssssssssss",
            ".mmmmmmeeeem.",
            "..sssmsssem..",
            "..mssmasssm..",
            "..sssRaRsmm..",
            "..sssRaRssm..",
            "..smsrrrssm..",
            "..ssssssmem..",
            ".sssssssssss.",
            ".smmssmsssme.",
            ".ssssmsmsssm.",
            ".ssmsmsmsssm.",
            ".ssssmsmsmsm.",
            ".sssssssssss."
        };
        for (int row = 0; row < tower.Length; row++)
        for (int col = 0; col < tower[row].Length; col++)
        {
            int rgb;
            switch (tower[row][col])
            {
                case 's': rgb = 0x100e24; break;
                case 'm': rgb = 0x4c4868; break;
                case 'e': rgb = 0x70658a; break;
                case 'T': rgb = 0xfa775d; break;
                case 'i': rgb = 0x8495c3; break;
                case 'a': rgb = 0xffde81; break;
                case 't': rgb = 0xc28452; break;
                case 'R': rgb = 0xc34a51; break;
                case 'r': rgb = 0x773349; break;
                default: continue;
            }
            Front(pixels, 7 + col, 31 - row, rgb);
        }
    }

    private static void Front(Color32[] pixels, int x, int y, int rgb)
    {
        if (x < Inset || x >= EarthPulseMini.Width - Inset) return;
        pixels[(Foreground + y - Inset) * AtlasSize + x - Inset] = Ink(rgb);
    }

    private static void Pine(Color32[] pixels, int x, int y, int height)
    {
        for (int i = 0; i < height; i++)
        {
            int half = i / 5 + (i % 5 + 1) / 2;
            for (int j = -half; j <= half; j++)
            {
                bool snow = i == 0 || (i % 5 == 3 && j < 0 && j < 2 - half);
                int rgb = snow ? 0x7c95bf : j == -half ? 0x404878 : 0x0c0a1c;
                Front(pixels, x + j, y + height - i, rgb);
            }
        }
    }

    private static void PaintLights(Color32[] pixels)
    {
        int start = Halo * AtlasSize;
        // Corona de contraste para que el planeta se distinga sobre nieve y roca.
        for (int y = 0; y < 20; y++)
        for (int x = 0; x < 20; x++)
        {
            int dx = x * 2 - 19, dy = y * 2 - 19;
            int d = dx * dx + dy * dy;
            if (d <= 244) pixels[start + y * AtlasSize + x] = Ink(0x0c122c);
            else if (d <= 299) pixels[start + y * AtlasSize + x] = Ink(0x8af7ff);
            else if (d <= 326) pixels[start + y * AtlasSize + x] = Ink(0x28bcff, 90);
        }
        pixels[start + 24] = Ink(0xfff5d8);
        for (int i = 0; i < 3; i++)
        {
            pixels[start + 26 + AtlasSize + i] = Ink(0x99d6ff);
            pixels[start + 27 + AtlasSize * i] = Ink(0x99d6ff);
        }
    }
}
