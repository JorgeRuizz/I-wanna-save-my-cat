using UnityEngine;

/// <summary>Un sol acuñado en oro. El reflejo recorre el relieve y remata en un destello.</summary>
internal static class SunCoinArt
{
    internal const float PivotY = 3f / 21f;
    internal const float Lift = 0.5f - PivotY;
    private static readonly string[] Face =
    {
        "..........a..........",
        ".........oko.........",
        ".........oyo.........",
        "...ao...oayao...oa...",
        "...oako.ooooo.okao...",
        "....oaooawaaaooao....",
        "....ooiay99899oo.....",
        ".....oay8aya89fo.....",
        "...ooay89awa989foo...",
        ".ooako9aywwway8foyoo.",
        "ayayaoyiwwwwwy89oyaya",
        ".oo9ko9aywwway8fo9oo.",
        "...oo9989awa98ffoo...",
        ".....o998aya89Fo.....",
        "....oo7998889Foo.....",
        "....ofook999Foofo....",
        "...okfo.ooooo.ofko...",
        "...ao...o9y9o...oa...",
        ".........oyo.........",
        ".........o9o.........",
        "..........k.........."
    };

    // Todos los drops comparten los mismos fotogramas, también durante un estallido.
    private static readonly Sprite[] Frames = new Sprite[7];

    internal static Sprite Floating(float time, float phase)
    {
        int step = Mathf.FloorToInt(Mathf.Repeat(time * 11f + phase * 3f, 21f));
        int i = step < Frames.Length ? step : 0;
        if (Frames[i] == null)
        {
            // El pivote bajo separa el sol de la sombra sin mover el punto de recogida.
            Frames[i] = AbilityHudArt.Render("SolFlotante" + i, Glint(i), pivotY: PivotY);
        }
        return Frames[i];
    }

    internal static Sprite Icon(int size, Color tint, float pixelsPerUnit)
    {
        return AbilityHudArt.Render("MonedaSolar", Face, size,
            Color.Lerp(Color.white, tint, 0.12f), true, pixelsPerUnit: pixelsPerUnit);
    }

    private static string[] Glint(int frame)
    {
        if (frame == 0) return Face;
        string[] art = (string[])Face.Clone();
        for (int y = 3; y <= 15; ++y)
        {
            char[] line = art[y].ToCharArray();
            int x = 2 + frame * 3 - (y - 10) / 2;
            for (int dx = -1; dx <= 1; dx++)
            {
                int u = x + dx;
                if (u < 4 || u > 16 || line[u] == 'o' || line[u] == '.') continue;
                line[u] = dx == 0 || line[u] == 'w' ? 'w' : 'i';
            }
            if (frame >= 4)
            {
                int span = frame == 5 ? 2 : 1;
                int dy = Mathf.Abs(y - 5);
                if (dy <= span) line[16] = dy < span ? 'w' : 'a';
                if (dy == 0)
                    for (int j = -span; j <= span; j++) line[16 + j] = 'w';
            }
            art[y] = new string(line);
        }
        return art;
    }
}
