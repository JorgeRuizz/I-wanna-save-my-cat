using System;
using static Palette;

// Hoja opcional de Tiled. Cada ciclo ocupa un bloque de celdas de 16 px
// según los desplazamientos de los tileid del mapa Dungeon Tileset.tmx.
internal static class TiledMechanisms
{
    public static void Draw()
    {
        var atlas = new Pixel(464, 272);
        var front = Pixel.Sheets["3 Animated objects/Chest2_D.png"];
        var side = Pixel.Sheets["3 Animated objects/Chest2_S.png"];
        var spikes = Pixel.Sheets["3 Animated objects/Spikes.png"];

        for (int frame = 0; frame < 6; frame++)
        {
            // Las dos hojas de cada puerta comparten un mismo ángulo.
            double angle = Math.PI * frame / 10;
            int dx = (int)Math.Round(15 * Math.Cos(angle));
            int dy = (int)Math.Round(18 * Math.Sin(angle));
            int y2 = (int)Math.Round(16 * Math.Cos(angle));
            int x2 = (int)Math.Round(16 * Math.Sin(angle));
            for (int sign = -1; sign <= 1; sign += 2)
            {
                int x = 64 * frame + (sign > 0 ? 16 : 47);
                Leaf(atlas, x, 29, sign * dx, -dy);
                Leaf(atlas, x, 59, sign * dx, dy);
                Leaf(atlas, 32 * frame + 8, sign > 0 ? 96 : 128, x2, sign * y2);
            }
            Leaf(atlas, 160 + 48 * frame + 31, 269, -dx, -dy);
            Hatch(atlas, 160 + frame * 32, 144, frame);
            // La hoja Unity mide 17×17. El bloque de Tiled tiene dos
            // celdas de alto. La última columna es el canto de la placa.
            for (int y = 0; y < 17; y++)
            for (int x = 0; x < 16; x++)
                atlas.Dot(368 + 16 * frame + x, 157 + y,
                    spikes.At(17 * frame + x + (x >= 8 ? 1 : 0), y));
        }

        // Dos acabados de arcón y tres vistas. El último cuadro del perfil
        // siempre se abre a la derecha, igual que el prefab de Unity.
        for (int variant = 0; variant < 2; variant++)
        for (int row = 0; row < 3; row++)
        {
            var sheet = row == 1 ? side : front;
            for (int y = 0; y < 24; y++)
            for (int x = 0; x < 64; x++)
            {
                int c = sheet.At(x, y);
                if (row == 2 && y >= 14 && y <= 20 && x >= 5 && x <= 10)
                    c = y == 14 ? Gold : y == 15 ? Ink : y == 16 ? Oak3 : y == 20 ? Oak2 : Oak1;
                if (variant == 0)
                    c = c == Shine ? Ice : c == Gold ? Steel : c == Brass ? Stone : c;
                atlas.Dot(80 * variant + x, 152 + row * 48 + y, c);
            }
        }

        for (int frame = 0; frame < 4; frame++)
        {
            int dx = new[] { 7, 6, 2, 0 }[frame];
            int dy = new[] { 0, 2, 4, 5 }[frame];
            for (int sign = -1; sign <= 1; sign += 2)
            {
                int x = 208 + 48 * frame + (sign > 0 ? 16 : 31);
                Leaf(atlas, x, 95, dx * sign, -dy);
                Leaf(atlas, x, 137, dx * sign, dy);
            }
            Leaf(atlas, 404 + 16 * frame, 110, 3 * frame, 16 - 5 * frame);
            Lever(atlas, 400 + frame * 16, frame);
            Fire(atlas, 400 + frame * 16, 192, frame);
            Fire(atlas, 400 + frame * 16, 208, frame + 4);
        }
        atlas.Save("5Tiled_files/Animated_objects.png");
    }

    // Batiente de roble reforzado. Las bisagras son fijas y solo se mueve
    // el extremo libre, tanto en las puertas simples como en las dobles.
    private static void Leaf(Pixel p, int x, int y, int dx, int dy)
    {
        int n = Math.Max(Math.Abs(dx), Math.Abs(dy));
        for (int pass = 0; pass <= 1; pass++)
        for (int j = 0; j <= n; j++)
        {
            int k = dy < 0 ? n - j : j;
            int a = x + (int)Math.Round((double)dx * k / n);
            int b = y + (int)Math.Round((double)dy * k / n);
            int width = Math.Abs(dx) < Math.Abs(dy) ? 5 : 3;
            int left = a - width / 2;
            bool end = k == 0 || k == n;
            if (pass == 0)
            {
                p.Rect(left, b - 9, width, 10, Ink);
                continue;
            }
            p.Rect(left + 1, b - 8, width - 2, 8, k % 4 == 0 ? Oak1 : Oak2);
            p.Rect(left + 1, b - 8, width - 2, 1, end ? Gold : Oak3);
            p.Rect(left + 1, b - 6, width - 2, 1, Deep);
            p.Rect(left + 1, b - 2, width - 2, 1, Deep);
            if (end)
            {
                p.Line(a, b - 7, a, b - 1, Brass);
                p.Dot(a, b - 6, Shine);
                p.Dot(a, b - 2, Gold);
            }
            else if (k == n - 2) p.Dot(a, b - 4, Gold);
            else if (width == 5) p.Dot(left + 1, b - 8, Gold);
        }
    }

    private static void Hatch(Pixel p, int x, int y, int frame)
    {
        // Dos trampillas contrarias. El aro de cada una acompaña la tapa.
        for (int sign = -1; sign <= 1; sign += 2)
        {
            int a = x + 2, b = y + (sign < 0 ? 15 : 52);
            p.Rect(a, b, 14, 13, Ink);
            p.Rect(a + 1, b + 1, 12, 11, Stone);
            p.Rect(a + 2, b + 2, 10, 9, Ink);
            for (int j = 2; j <= 9; j += 3)
                p.Line(a + 4, b + j, a + 9, b + j, Oak1);
            int edge = b + (sign < 0 ? 0 : 12);
            int extent = 12 - frame * 4;
            int end = edge - sign * extent;
            int top = Math.Min(edge, end), height = Math.Abs(extent) + 1;
            p.Rect(a, top, 14, height, Ink);
            p.Rect(a + 1, top + 1, 12, height - 2, Oak2);
            for (int j = 3; j < 13; j += 3)
                p.Rect(a + j, top + 1, 1, height - 2, Oak1);
            p.Rect(a + 1, edge, 12, 1, Brass);
            p.Rect(a + 5, end - 1, 4, 3, Ink);
            p.Rect(a + 6, end, 2, 1, Shine);
        }
    }

    private static void Lever(Pixel p, int x, int frame)
    {
        int t = frame * 3;
        p.Rect(x + 5, 7, 6, 10, Ink);
        p.Rect(x + 6, 8, 4, 8, Stone);
        p.Line(x + 7, 13, x + 7, 12 - t, Brass);
        p.Rect(x + 6, 10 - t, 4, 4, Ink);
        p.Rect(x + 7, 11 - t, 2, 2, frame == 3 ? Cyan : Ruby);
        p.Dot(x + 7, 11 - t, Shine);
        p.Rect(x + 2, 39, 12, 7, Ink);
        p.Rect(x + 3, 40, 10, 5, Stone);
        p.Rect(x + 4, 41, 8, 3, Deep);
        p.Line(x + 7, 42, x + 3 + t, 35, Brass);
        p.Rect(x + 1 + t, 32, 5, 4, Ink);
        p.Rect(x + 2 + t, 33, 3, 2, frame == 3 ? Cyan : Ruby);
        p.Dot(x + 2 + t, 33, Shine);
    }

    private static void Fire(Pixel p, int x, int y, int frame)
    {
        int sway = new[] { 0, 1, 2, 1, -1, -2, -1, 0 }[frame];
        p.Rect(x + 6, y + 10, 4, 6, Ink);
        p.Rect(x + 7, y + 11, 2, 4, Oak2);
        p.Rect(x + 4, y + 9, 8, 3, Ink);
        p.Rect(x + 5, y + 10, 6, 1, Brass);
        p.Dot(x + 6, y + 10, Shine);
        for (int j = 0; j < 7; j++)
        {
            int a = x + 7 + (j * sway / 6);
            int r = 3 - Math.Abs(j - 2) * 2 / 3;
            int b = y + 8 - j;
            p.Line(a - r, b, a + r, b, 0xe84431);
            if (r > 0) p.Line(a - r + 1, b, a + r - 1, b, Gold);
            if (j < 3) p.Line(a, b, a + 1, b, Shine);
        }
        p.Dot(x + 7 + sway * 2, y + 1, Gold);
        p.Dot(x + 4 - sway, y + 4, Shine);
    }
}
