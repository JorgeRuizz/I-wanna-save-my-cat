using UnityEngine;

/// <summary>
/// La Luna del pasillo y la del segundo piso comparten el relieve.
/// Al recibir energía se encienden la plata y las incrustaciones de oro.
/// </summary>
public static class MoonSpriteFactory
{
    // Dibujo de arriba abajo. Los cráteres tienen sombra en la pared
    // superior y una cornisa clara en la inferior, al revés que el globo.
    private static readonly string[] Face =
    {
        "........000000........",
        ".....000888888000.....",
        "....08888777766660....",
        "...0887777763356550...",
        "..087788877645765540..",
        ".0876832237777665a430.",
        ".087732444576666aba30.",
        ".0878245557766655a430.",
        "0877835557776666554330",
        "0876755777666656544130",
        "0876777777666512224130",
        "0866777776666123345130",
        "08672246666a6134553130",
        "0867346666555545542130",
        ".07676665566555432130.",
        ".06566556112344a32130.",
        ".0455555134454aba1320.",
        "..0455443455432a1330..",
        "...0344443433211330...",
        "....02333211113220....",
        ".....000333333000.....",
        "........000000........",
    };

    // 0 = tinta, 1..8 = piedra violeta a plata, a/b = destello y núcleo.
    private const string Keys = "012345678ab";
    private static readonly int[] Sleeping =
    {
        0x100f20, 0x2a2444, 0x403865, 0x635987, 0x77759b, 0x9494af,
        0xb2b2c5, 0xcbcbd8, 0xf3eee3, 0x837496, 0xc9b297
    };
    private static readonly int[] Awakened =
    {
        0x100f27, 0x282250, 0x514681, 0x827ccc, 0x7e93d0, 0xa0bced,
        0xc8dfff, 0xe2f6ff, 0xfffaf4, 0xffba49, 0xfff8b2
    };

    private const float HallRadius = 0.46f;
    private static Sprite dormant;
    private static Sprite alive;

    public static Sprite Dormant => dormant != null ? dormant : (dormant = Draw(128, HallRadius, Sleeping));

    // Al despertar en el pasillo conserva el diámetro que tenía al recibir la donación.
    public static Sprite Build(int size) => Draw(size, HallRadius, Awakened);

    // Como bola de minijuego comparte el radio visible de la Tierra.
    public static Sprite Alive(int size)
    {
        if (size == 128 && alive != null) return alive;
        Sprite sprite = Draw(size, EarthSpriteFactory.VisibleRadiusFraction, Awakened);
        if (size == 128) alive = sprite;
        return sprite;
    }

    private static Sprite Draw(int size, float radius, int[] palette)
    {
        var pixels = new Color32[size * size];
        int margin = Mathf.RoundToInt(size * (0.5f - radius));
        int diameter = size - margin * 2;

        // Muestrear el centro de cada píxel mantiene los escalones simétricos
        // incluso cuando el diámetro visible no es múltiplo de 22.
        for (int y = 0; y < diameter; y++)
        {
            string row = Face[(2 * y + 1) * Face.Length / (2 * diameter)];
            int start = (size - 1 - margin - y) * size + margin;
            for (int x = 0; x < diameter; x++)
            {
                char mark = row[(2 * x + 1) * row.Length / (2 * diameter)];
                if (mark == '.') continue;
                int rgb = palette[Keys.IndexOf(mark)];
                pixels[start + x] = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            }
        }

        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
