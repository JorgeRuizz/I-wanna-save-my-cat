using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using static Palette;

// Herramienta offline. Un punto de dibujo equivale a 1/16 de losa.
// Todas las siluetas se construyen en memoria sobre lienzos transparentes.
internal static class Palette
{
    public const int Clear = -1, Ink = 0x100E24, Deep = 0x201B38, Slate = 0x383659,
        Stone = 0x545780, Steel = 0x8396BE, Ice = 0xC5E5F5, Oak0 = 0x321C30,
        Oak1 = 0x613343, Oak2 = 0x9B5046, Oak3 = 0xCE7950, Oak4 = 0xF7B767,
        Brass = 0x95542D, Gold = 0xF0A637, Shine = 0xFFE69A, Teal = 0x278497,
        Cyan = 0x78F3EF, Ruby = 0xCF4057;
}

internal sealed class Pixel
{
    public readonly int W, H;
    private readonly int[] cells;
    internal static readonly Dictionary<string, Pixel> Sheets = new Dictionary<string, Pixel>();

    public Pixel(int width, int height)
    {
        W = width;
        H = height;
        cells = new int[W * H];
        for (int i = 0; i < cells.Length; i++) cells[i] = Clear;
    }

    public int At(int x, int y) { return cells[y * W + x]; }

    public void Dot(int x, int y, int rgb)
    {
        if ((uint)x < W && (uint)y < H) cells[y * W + x] = rgb;
    }

    public void Rect(int x, int y, int width, int height, int rgb)
    {
        for (int j = y; j < y + height; j++)
        for (int i = x; i < x + width; i++)
            Dot(i, j, rgb);
    }

    public void Line(int x0, int y0, int x1, int y1, int rgb)
    {
        int dx = Math.Abs(x1 - x0), dy = -Math.Abs(y1 - y0);
        int error = dx + dy;
        while (true)
        {
            Dot(x0, y0, rgb);
            if (x0 == x1 && y0 == y1) return;
            int d = error * 2;
            if (d >= dy) { error += dy; x0 += Math.Sign(x1 - x0); }
            if (d <= dx) { error += dx; y0 += Math.Sign(y1 - y0); }
        }
    }

    public void Stamp(int x, int y, string[] rows, string keys, params int[] colors)
    {
        if (keys.Length != colors.Length) throw new ArgumentException(keys);
        for (int j = 0; j < rows.Length; j++)
        for (int i = 0; i < rows[j].Length; i++)
        {
            int k = keys.IndexOf(rows[j][i]);
            if (k >= 0) Dot(x + i, y + j, colors[k]);
        }
    }

    public void Blit(Pixel src, int x, int y)
    {
        for (int j = 0; j < src.H; j++)
        for (int i = 0; i < src.W; i++)
            if (src.At(i, j) != Clear) Dot(x + i, y + j, src.At(i, j));
    }

    public void Save(string path)
    {
        Sheets.Add(path, this);
    }

    public void Write(string path, int scale = 1)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using (var image = new Bitmap(W * scale, H * scale, PixelFormat.Format32bppArgb))
        {
            for (int j = 0; j < H * scale; j++)
            for (int i = 0; i < W * scale; i++)
            {
                int c = At(i / scale, j / scale);
                if (c != Clear) image.SetPixel(i, j, Color.FromArgb(unchecked((int)0xff000000) | c));
            }
            image.Save(path, ImageFormat.Png);
        }
    }
}
