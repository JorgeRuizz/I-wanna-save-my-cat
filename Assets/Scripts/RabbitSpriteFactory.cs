using UnityEngine;

/// <summary>
/// La coneja blanca de Pascua, dibujada por código.
///
/// ====================== SE RECONOCE POR LAS OREJAS ======================
///
/// A este tamaño —16 píxeles de alto— una coneja no tiene cara, ni pelo, ni
/// patas que se distingan. Lo único que lo separa de una mancha blanca son
/// las OREJAS: dos líneas verticales más altas que el cuerpo. Todo lo demás
/// del dibujo existe para no estorbarlas.
///
/// Es la misma lección que el resto del arte de este proyecto: a tamaño
/// chico, una silueta con una marca clara se lee, y un dibujo detallado se
/// convierte en ruido gris.
///
/// ====================== Y LA COLA MARCA QUE HUYE ======================
///
/// El pompón blanco va atrás, siempre del lado contrario al que mira. Como
/// la coneja solo se ve de espaldas —está escapando— la cola termina siendo
/// lo que más se ve de él, y es lo que hace que se lea "se está yendo" en
/// vez de "está parado de costado".
/// </summary>
public static class RabbitSpriteFactory
{
    private const int Size = 16;

    private static readonly Color Fur = new Color(0.96f, 0.96f, 0.98f);
    private static readonly Color Shade = new Color(0.78f, 0.79f, 0.86f);
    private static readonly Color Tail = Color.white;
    private static readonly Color Ink = new Color(0.20f, 0.19f, 0.26f);
    private static readonly Color Pink = new Color(0.95f, 0.68f, 0.74f);

    private static Sprite idle;
    private static Sprite[] run;

    public static Sprite Idle => idle != null ? idle : (idle = Build(-1));

    /// <summary>Tres cuadros de carrera: patas arriba, extendidas y
    /// recogidas. Tres alcanzan para que se lea el galope — con dos parece un
    /// temblor y con seis nadie nota la diferencia.</summary>
    public static Sprite[] RunFrames => run != null ? run
        : (run = new[] { Build(0), Build(1), Build(2) });

    private static Sprite Build(int frame)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        // ---- el cuerpo: un óvalo chato ----
        for (int y = 4; y <= 9; y++)
        {
            for (int x = 3; x <= 11; x++)
            {
                float dx = (x - 7f) / 4.5f;
                float dy = (y - 6.5f) / 3f;
                if (dx * dx + dy * dy > 1f) continue;

                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y,
                    y <= 5 ? Shade : Fur);
            }
        }

        // ---- la cabeza ----
        for (int y = 7; y <= 11; y++)
        {
            for (int x = 8; x <= 12; x++)
            {
                float dx = (x - 10f) / 2.4f;
                float dy = (y - 9f) / 2.4f;
                if (dx * dx + dy * dy > 1f) continue;

                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y, Fur);
            }
        }

        // ---- LAS OREJAS, que son lo que la vuelven una coneja ----
        //
        // En carrera se echan hacia atrás: es lo que más dice "está
        // corriendo" sin tocar las patas.
        int lean = frame < 0 ? 0 : 1;

        for (int y = 11; y <= 15; y++)
        {
            int drop = (y - 11) * lean;

            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 9 - drop, y, Fur);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 11 - drop, y, Fur);

            if (y >= 12 && y <= 14)
            {
                ProceduralSpriteUtils.SetPixelSafe(tex, Size, 10 - drop, y, Pink);
            }
        }

        // ---- el ojo ----
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 11, 9, Ink);

        // ---- la cola, atrás ----
        //
        // UN POMPÓN REDONDO Y PEGADO AL CUERPO. La primera versión era un
        // cuadrado de 3x3 separado del cuerpo, y renderizado se leía como
        // una caja blanca colgando de la coneja, no como una cola.
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 2, 7, Tail);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 3, 7, Tail);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 2, 6, Tail);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 3, 6, Tail);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 4, 6, Tail);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 3, 5, Tail);

        // ---- las patas ----
        if (frame < 0)
        {
            // Quieto: las cuatro apoyadas.
            for (int x = 4; x <= 10; x += 3)
            {
                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, 3, Shade);
                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x + 1, 3, Shade);
            }
        }
        else
        {
            // Galope en tres tiempos: juntas, extendidas, recogidas.
            //
            // DE DOS Y TRES PÍXELES, Y SIEMPRE DEBAJO DEL CUERPO. La primera
            // versión ponía una pata de dos píxeles por lado y a tamaño real
            // desaparecían: la coneja se veía patinar en vez de correr.
            int[][] poses =
            {
                new[] { 5, 6, 7, 3, 9, 10, -1, 3 },       // juntas
                new[] { 2, 3, 4, 2, 10, 11, 12, 2 },      // extendidas
                new[] { 6, 7, -1, 4, 8, 9, 10, 3 },       // recogidas
            };

            int[] pose = poses[frame];

            for (int i = 0; i < 3; i++)
            {
                if (pose[i] >= 0)
                    ProceduralSpriteUtils.SetPixelSafe(tex, Size, pose[i], pose[3], Shade);

                if (pose[4 + i] >= 0)
                    ProceduralSpriteUtils.SetPixelSafe(tex, Size, pose[4 + i], pose[7], Shade);
            }
        }

        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size),
            new Vector2(0.5f, 0.3f), Size);
    }
}
