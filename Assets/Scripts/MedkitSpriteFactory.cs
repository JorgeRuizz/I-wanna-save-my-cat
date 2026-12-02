using UnityEngine;

/// <summary>
/// El botiquín del cuarto minijuego: una mochila roja con una cruz blanca.
///
/// ====================== LA CRUZ ES DE 3x3 CUADRITOS IGUALES ======================
///
/// Pedido así, y no es un capricho: una cruz griega de brazos iguales es el
/// símbolo de primeros auxilios más reconocible que existe, y lo es
/// justamente porque es simétrica. Dibujada con tres cuadrados por lado
/// —cinco de los nueve de una grilla de 3x3— se lee entera incluso a
/// dieciséis píxeles, que es lo que mide esto cayendo en el tablero.
///
/// Cada cuadrito mide lo mismo. Hacer el brazo vertical más largo la
/// convertiría en una cruz latina, que a este tamaño se confunde con
/// cualquier otra cosa.
///
/// ====================== Y ES UNA MOCHILA, NO UN METEORITO ======================
///
/// El pedido fue explícito: lo que cae en este minijuego es bueno, y tiene
/// que verse bueno. Una mochila con correas y hebilla se lee como algo que
/// alguien dejó caer para ayudarte; una roca ardiendo, por verde que sea, se
/// lee como una amenaza. La forma importa más que el color.
/// </summary>
public static class MedkitSpriteFactory
{
    private const int Size = 16;

    private static readonly Color Bag = new Color(0.82f, 0.18f, 0.20f);
    private static readonly Color BagDark = new Color(0.58f, 0.11f, 0.14f);
    private static readonly Color Strap = new Color(0.36f, 0.22f, 0.18f);
    private static readonly Color Buckle = new Color(0.86f, 0.78f, 0.42f);
    private static readonly Color Cross = Color.white;
    private static readonly Color Edge = new Color(0.20f, 0.06f, 0.08f);

    private static Sprite kit;

    public static Sprite Kit => kit != null ? kit : (kit = Build());

    private static Sprite Build()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        // ---- el cuerpo de la mochila ----
        const int left = 2;
        const int right = 13;
        const int bottom = 1;
        const int top = 12;

        for (int y = bottom; y <= top; y++)
        {
            for (int x = left; x <= right; x++)
            {
                bool rim = x == left || x == right || y == bottom || y == top;

                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y,
                    rim ? Edge : (y < 4 ? BagDark : Bag));
            }
        }

        // ---- la tapa y el asa ----
        for (int x = left + 1; x <= right - 1; x++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, top - 1, BagDark);
        }

        for (int x = 6; x <= 9; x++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, top + 1, Strap);
        }

        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 5, top, Strap);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 10, top, Strap);

        // ---- las correas y la hebilla ----
        for (int y = bottom + 1; y <= top - 1; y++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, left + 1, y, Strap);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, right - 1, y, Strap);
        }

        ProceduralSpriteUtils.SetPixelSafe(tex, Size, left + 1, 6, Buckle);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, right - 1, 6, Buckle);

        // ====================== LA CRUZ, 3x3 CUADRITOS IGUALES ======================
        //
        // Cinco de los nueve cuadros de una grilla de 3x3: el del medio y los
        // cuatro de sus lados. Cada cuadrito mide 2x2 píxeles — todos lo
        // mismo, que es lo que la vuelve una cruz griega y no una latina.
        const int cell = 2;
        const int originX = 6;
        const int originY = 4;

        for (int gy = 0; gy < 3; gy++)
        {
            for (int gx = 0; gx < 3; gx++)
            {
                // Las cuatro esquinas de la grilla quedan vacías: lo que
                // queda es la cruz.
                bool corner = (gx == 0 || gx == 2) && (gy == 0 || gy == 2);
                if (corner) continue;

                for (int py = 0; py < cell; py++)
                {
                    for (int px = 0; px < cell; px++)
                    {
                        ProceduralSpriteUtils.SetPixelSafe(tex, Size,
                            originX + gx * cell + px,
                            originY + gy * cell + py,
                            Cross);
                    }
                }
            }
        }

        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size),
            new Vector2(0.5f, 0.5f), Size);
    }
}

/// <summary>
/// El cursor de manita que señala, mientras el cuarto minijuego está
/// abierto.
///
/// ====================== POR QUÉ NO SIRVE LA CRUZ DE PUNTERÍA ======================
///
/// El resto del juego usa una mira (ver `GameCursor`), y tiene sentido: ahí
/// el ratón apunta para disparar. Acá el ratón no dispara nada — ARRASTRA.
/// El Centro va detrás del cursor, y lo que hay que comunicar es "esto es un
/// agarre", no "esto es un blanco".
///
/// Una manita señalando con el dedo es el gesto universal de arrastrar. El
/// punto activo va en la punta del dedo, no en el medio de la mano, porque
/// es ahí donde el jugador cree que está apuntando.
/// </summary>
public static class HandCursorFactory
{
    private const int Size = 24;

    private static readonly Color Skin = new Color(0.98f, 0.84f, 0.68f);
    private static readonly Color SkinDark = new Color(0.82f, 0.64f, 0.48f);
    private static readonly Color Ink = new Color(0.12f, 0.10f, 0.16f);

    private static Texture2D texture;

    /// <summary>El punto activo: la PUNTA DEL DEDO, no el centro de la mano.
    /// Es donde el jugador cree que está apuntando.</summary>
    public static readonly Vector2 Hotspot = new Vector2(8f, 2f);

    public static Texture2D Texture => texture != null ? texture : (texture = Build());

    private static Texture2D Build()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        // La mano se dibuja con la Y hacia abajo —como la quiere
        // `Cursor.SetCursor`— así que el dedo apunta hacia arriba del cuadro
        // y el puño queda abajo.
        //
        // ====================== REHECHA DESPUES DE VERLA ======================
        //
        // La primera versión tenía un dedo de UN píxel de piel y un puño
        // rectangular: renderizada, no se leía como una mano sino como un
        // mitón sosteniendo un palo. Tres arreglos, todos de bulto y
        // ninguno de detalle:
        //
        // - El dedo pasó a tres píxeles de piel y se acortó. A este tamaño,
        //   un dedo de un píxel es una línea, no un dedo.
        // - Al puño se le comieron las esquinas, que es lo que lo separa de
        //   un ladrillo.
        // - El pulgar se engrosó y se le marcó el contorno: antes asomaba
        //   tan poco que no se leía.

        // ---- el puño ----
        for (int y = 9; y <= 18; y++)
        {
            for (int x = 5; x <= 15; x++)
            {
                bool corner = (x == 5 || x == 15) && (y == 9 || y == 18);
                if (corner) continue;

                bool rim = x == 5 || x == 15 || y == 9 || y == 18;

                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, Size - 1 - y,
                    rim ? Ink : (x > 11 ? SkinDark : Skin));
            }
        }

        // ---- los nudillos ----
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 8, Size - 1 - 10, SkinDark);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 11, Size - 1 - 10, SkinDark);

        // ---- el índice, corto y grueso ----
        for (int y = 3; y <= 9; y++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 6, Size - 1 - y, Ink);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 7, Size - 1 - y, Skin);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 8, Size - 1 - y, Skin);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 9, Size - 1 - y, Skin);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 10, Size - 1 - y, Ink);
        }

        for (int x = 7; x <= 9; x++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, Size - 1 - 2, Ink);
        }

        // ---- el pulgar ----
        for (int y = 12; y <= 16; y++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 3, Size - 1 - y, Ink);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 4, Size - 1 - y, Skin);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 5, Size - 1 - y, Skin);
        }

        for (int x = 3; x <= 5; x++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, Size - 1 - 11, Ink);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, Size - 1 - 17, Ink);
        }

        tex.Apply();

        return tex;
    }
}
