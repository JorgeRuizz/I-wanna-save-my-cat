using UnityEngine;

/// <summary>
/// Todo el arte de la Tormenta de Nieve que invocan las Grietas (ver
/// `SnowstormAttack`): la nube enojada, la bola de nieve que cae, y los tres
/// estados de la nieve ya posada en el piso.
///
/// Mismo criterio que el resto de las fábricas del proyecto (cuadrados y
/// rectángulos sobre una textura transparente, `FilterMode.Point`), con una
/// sola excepción deliberada: los parches de nieve se generan con Pixels Per
/// Unit IGUAL al lado del lienzo, así cada parche mide exactamente 1 unidad
/// de mundo y calza clavado en una celda del Grid — que es lo que permite
/// "una bola por recuadro" sin huecos ni solapamientos.
/// </summary>
public static class StormSpriteFactory
{
    private const int CloudSize = 32;
    private const int BallSize = 12;
    private const int PatchSize = 16;

    private static readonly Color CloudBody = new Color(0.72f, 0.74f, 0.82f);
    private static readonly Color CloudShade = new Color(0.52f, 0.55f, 0.66f);
    private static readonly Color CloudAngry = new Color(0.85f, 0.33f, 0.3f);
    private static readonly Color CloudAngryDeep = new Color(0.62f, 0.17f, 0.18f);
    private static readonly Color FaceDark = new Color(0.1f, 0.08f, 0.12f);

    private static readonly Color SnowBright = new Color(0.97f, 0.99f, 1f);
    private static readonly Color SnowShade = new Color(0.78f, 0.86f, 0.96f);
    private static readonly Color SlushColor = new Color(0.58f, 0.74f, 0.9f);
    private static readonly Color WaterColor = new Color(0.45f, 0.64f, 0.85f);
    private static readonly Color OutlineColor = new Color(0f, 0f, 0f, 1f);

    private static readonly Color EmberCore = new Color(1f, 0.93f, 0.55f);
    private static readonly Color EmberMid = new Color(1f, 0.6f, 0.15f);
    private static readonly Color EmberEdge = new Color(0.85f, 0.25f, 0.08f);

    // ====================== LA MISMA LLAMA, OTRA PALETA ======================
    //
    // El fuego del Esqueleto NO es el fuego naranja con una capa morada
    // encima: es la MISMA silueta, dibujada por el MISMO método, con otros
    // tres colores.
    //
    // Teñir el renderer no podía dar morado: el tinte multiplica, y
    // (1, 0.6, 0.15) × (0.72, 0.42, 1) = (0.72, 0.25, 0.15), que es ladrillo.
    // De ahí que se leyera como una llama común bajo un filtro — porque era
    // exactamente eso.
    //
    // Los tres tonos comparten el matiz (~271°) y se separan solo en brillo y
    // saturación, que es lo que los hace una gama y no tres colores sueltos:
    // lavanda luminoso en la punta que lame, violeta eléctrico en el cuerpo y
    // morado oscuro en el borde que se apaga.
    private static readonly Color ArcaneCore = new Color(0.93f, 0.82f, 1f);
    private static readonly Color ArcaneMid = new Color(0.7f, 0.35f, 1f);
    private static readonly Color ArcaneEdge = new Color(0.34f, 0.1f, 0.55f);

    private static Sprite angryCloud;
    private static Sprite snowball;
    private static Sprite[] patchStates;
    private static Sprite fireball;
    private static Sprite[] flameFrames;
    private static Sprite purpleFireball;
    private static Sprite[] purpleFlameFrames;

    private static Sprite monsterCloud;
    private static Sprite[] snowChunks;

    public static Sprite Fireball => fireball != null ? fireball
        : (fireball = BuildFireball(EmberCore, EmberMid, EmberEdge));

    /// <summary>La bola del Esqueleto: la misma bola, con la gama morada.</summary>
    public static Sprite PurpleFireball => purpleFireball != null ? purpleFireball
        : (purpleFireball = BuildFireball(ArcaneCore, ArcaneMid, ArcaneEdge));

    /// <summary>La nube monstruo de la Avalancha (ver `AvalancheAttack`): el
    /// mismo gesto de enojo que la nube común pero en un lienzo mucho más
    /// grande, con más cúmulo y colmillos. Se dibuja aparte en vez de escalar
    /// la chica porque escalar un sprite de 32px a tamaño de jefe deja los
    /// pixeles cuatro veces más grandes que los del resto del juego, y se
    /// nota muchísimo al lado del jugador.</summary>
    public static Sprite MonsterCloud => monsterCloud != null ? monsterCloud : (monsterCloud = BuildMonsterCloud());

    /// <summary>Pedazos de nieve con los que se arma el cúmulo de la
    /// Avalancha. Son varios a propósito: un cúmulo de 5 celdas hecho con UN
    /// sprite estirado se ve estirado, y hecho con muchos bultos distintos se
    /// ve como nieve rodando.</summary>
    public static Sprite[] SnowChunks => snowChunks ?? (snowChunks = new[] { BuildSnowChunk(0), BuildSnowChunk(1), BuildSnowChunk(2) });

    /// <summary>Los cuadros de la llama en el piso. Se animan en bucle (ver
    /// `FirePatch`), a diferencia de la nieve, que cambia de estado una sola
    /// vez por paso: el fuego tiene que verse VIVO todo el tiempo, porque a
    /// diferencia de la nieve está haciendo daño en cada instante y el
    /// jugador necesita leerlo como peligro activo y no como decorado.</summary>
    public static Sprite[] FlameFrames => flameFrames ?? (flameFrames = new[] {
        BuildFlame(0, EmberCore, EmberMid, EmberEdge),
        BuildFlame(1, EmberCore, EmberMid, EmberEdge),
        BuildFlame(2, EmberCore, EmberMid, EmberEdge),
        BuildFlame(3, EmberCore, EmberMid, EmberEdge) });

    /// <summary>Los mismos cuatro cuadros del fuego, con la gama morada.
    ///
    /// SALEN DEL MISMO `BuildFlame`, y eso no es ahorro de líneas: es la
    /// garantía de que la silueta, las tres lenguas, el desfase entre ellas y
    /// las alturas por cuadro son idénticas a las del fuego normal. Si la
    /// animación se copiara, mañana una de las dos cambiaría sola.</summary>
    public static Sprite[] PurpleFlameFrames => purpleFlameFrames ?? (purpleFlameFrames = new[] {
        BuildFlame(0, ArcaneCore, ArcaneMid, ArcaneEdge),
        BuildFlame(1, ArcaneCore, ArcaneMid, ArcaneEdge),
        BuildFlame(2, ArcaneCore, ArcaneMid, ArcaneEdge),
        BuildFlame(3, ArcaneCore, ArcaneMid, ArcaneEdge) });

    public static Sprite AngryCloud => angryCloud != null ? angryCloud : (angryCloud = BuildCloud());

    public static Sprite Snowball => snowball != null ? snowball : (snowball = BuildSnowball());

    /// <summary>Los tres estados de la nieve en el piso, en orden: 0 bien
    /// sólida, 1 derritiéndose, 2 semi-líquida. Los tres resbalan — el cambio
    /// es para que se VEA que se está derritiendo (ver `SnowPatch`).</summary>
    public static Sprite[] PatchStates => patchStates ?? (patchStates = new[] { BuildPatch(0), BuildPatch(1), BuildPatch(2) });

    /// <summary>Nube con cara de enojada: cuerpo de nubarrón oscuro, mitad de
    /// abajo roja de la bronca, cejas caídas hacia adentro y boca torcida. Las
    /// cejas son lo único que de verdad comunica el enojo a 32px — sin ellas,
    /// dos ojos y una boca se leen como una nube cualquiera.</summary>
    private static Sprite BuildCloud()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(CloudSize);

        // Cúmulo: varios bultos redondos pegados, más alto en el medio.
        DrawBlob(tex, 9, 15, 5, CloudBody);
        DrawBlob(tex, 16, 18, 6, CloudBody);
        DrawBlob(tex, 23, 15, 5, CloudBody);
        ProceduralSpriteUtils.DrawRect(tex, CloudSize, 16, 12, 9, 3, CloudBody);

        // Panza del nubarrón, más oscura — da volumen y separa la cara del
        // cuerpo.
        ProceduralSpriteUtils.DrawRect(tex, CloudSize, 16, 10, 8, 1, CloudShade);

        // El rojo de la bronca, concentrado en la cara y degradando hacia
        // afuera.
        ProceduralSpriteUtils.DrawRect(tex, CloudSize, 16, 14, 6, 2, CloudAngry);
        ProceduralSpriteUtils.DrawRect(tex, CloudSize, 16, 13, 4, 1, CloudAngryDeep);

        // Cejas caídas hacia el centro: el gesto de enojo.
        for (int i = 0; i < 4; i++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, CloudSize, 11 + i, 18 - i, FaceDark);
            ProceduralSpriteUtils.SetPixelSafe(tex, CloudSize, 21 - i, 18 - i, FaceDark);
        }

        // Ojos justo debajo de las cejas.
        ProceduralSpriteUtils.DrawSquare(tex, CloudSize, 13, 14, 0, FaceDark);
        ProceduralSpriteUtils.DrawSquare(tex, CloudSize, 19, 14, 0, FaceDark);

        // Boca torcida hacia abajo.
        for (int x = 14; x <= 18; x++)
        {
            int y = (x == 14 || x == 18) ? 11 : 10;
            ProceduralSpriteUtils.SetPixelSafe(tex, CloudSize, x, y, FaceDark);
        }

        ProceduralSpriteUtils.ApplyOutline(tex, CloudSize, OutlineColor);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, CloudSize, CloudSize), new Vector2(0.5f, 0.5f), 20);
    }

    private static Sprite BuildSnowball()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(BallSize);

        DrawBlob(tex, 6, 6, 4, SnowBright);
        DrawBlob(tex, 7, 7, 2, Color.white);
        ProceduralSpriteUtils.SetPixelSafe(tex, BallSize, 4, 4, SnowShade);
        ProceduralSpriteUtils.SetPixelSafe(tex, BallSize, 5, 3, SnowShade);

        ProceduralSpriteUtils.ApplyOutline(tex, BallSize, OutlineColor);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, BallSize, BallSize), new Vector2(0.5f, 0.5f), 24);
    }

    /// <summary>Un parche de nieve de exactamente una celda. El estado no
    /// cambia solo el color: cambia cuánta superficie queda cubierta. Sólida
    /// llena casi todo el cuadro; derritiéndose se le abren huecos y se le
    /// comen las esquinas; semi-líquida ya es un charco bajo en el medio. Esa
    /// pérdida de cobertura es lo que hace leer el derretimiento de lejos,
    /// mucho más que el cambio de tono.</summary>
    private static Sprite BuildPatch(int state)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(PatchSize);

        if (state == 0)
        {
            // Sólida: cuadro casi lleno con las esquinas redondeadas y
            // brillitos de escarcha.
            for (int y = 1; y < PatchSize - 1; y++)
            {
                for (int x = 1; x < PatchSize - 1; x++)
                {
                    bool corner = (x <= 2 || x >= PatchSize - 3) && (y <= 2 || y >= PatchSize - 3);
                    if (corner) continue;

                    tex.SetPixel(x, y, (x + y) % 7 == 0 ? Color.white : SnowBright);
                }
            }

            ProceduralSpriteUtils.DrawRect(tex, PatchSize, 8, 2, 4, 0, SnowShade);
        }
        else if (state == 1)
        {
            // Derritiéndose: misma mancha pero agujereada y con el borde
            // comido, más azulada.
            for (int y = 2; y < PatchSize - 2; y++)
            {
                for (int x = 2; x < PatchSize - 2; x++)
                {
                    // Patrón fijo (no Random) a propósito: el sprite se genera
                    // UNA vez y lo comparten todos los parches, así que un
                    // sorteo acá daría la misma textura repetida igual, pero
                    // sin control sobre cómo queda.
                    bool hole = ((x * 3 + y * 5) % 11) < 3;
                    if (hole) continue;

                    tex.SetPixel(x, y, (x + y) % 5 == 0 ? SlushColor : SnowShade);
                }
            }
        }
        else
        {
            // Semi-líquida: charco bajo y ancho, nada en los bordes.
            for (int y = 4; y < PatchSize - 5; y++)
            {
                for (int x = 3; x < PatchSize - 3; x++)
                {
                    bool edge = (x == 3 || x == PatchSize - 4) && (y == 4 || y == PatchSize - 6);
                    if (edge) continue;

                    tex.SetPixel(x, y, (x + y) % 4 == 0 ? SlushColor : WaterColor);
                }
            }
        }

        tex.Apply();

        // Pixels Per Unit = lado del lienzo: el parche mide exactamente 1
        // unidad de mundo y calza clavado en una celda del Grid.
        return Sprite.Create(tex, new Rect(0, 0, PatchSize, PatchSize), new Vector2(0.5f, 0.5f), PatchSize);
    }

    private static Sprite BuildMonsterCloud()
    {
        const int size = 48;
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size);

        // Cúmulo mucho más ancho y con más bultos que la nube común.
        DrawBlob(tex, 11, 24, 8, CloudBody);
        DrawBlob(tex, 24, 29, 10, CloudBody);
        DrawBlob(tex, 37, 24, 8, CloudBody);
        DrawBlob(tex, 17, 27, 7, CloudBody);
        DrawBlob(tex, 31, 27, 7, CloudBody);
        ProceduralSpriteUtils.DrawRect(tex, size, 24, 19, 15, 5, CloudBody);

        // Panza oscura: separa la cara del cuerpo y le da peso.
        ProceduralSpriteUtils.DrawRect(tex, size, 24, 15, 14, 2, CloudShade);

        // La bronca, más extendida que en la nube chica.
        ProceduralSpriteUtils.DrawRect(tex, size, 24, 22, 10, 4, CloudAngry);
        ProceduralSpriteUtils.DrawRect(tex, size, 24, 20, 7, 2, CloudAngryDeep);

        // Cejas: el doble de largas, para que el gesto se lea desde lejos.
        for (int i = 0; i < 8; i++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, size, 14 + i, 29 - i, FaceDark);
            ProceduralSpriteUtils.SetPixelSafe(tex, size, 15 + i, 29 - i, FaceDark);
            ProceduralSpriteUtils.SetPixelSafe(tex, size, 34 - i, 29 - i, FaceDark);
            ProceduralSpriteUtils.SetPixelSafe(tex, size, 33 - i, 29 - i, FaceDark);
        }

        ProceduralSpriteUtils.DrawSquare(tex, size, 19, 22, 1, FaceDark);
        ProceduralSpriteUtils.DrawSquare(tex, size, 29, 22, 1, FaceDark);

        // Boca abierta con colmillos — lo que la separa de "nube enojada" y la
        // vuelve "nube monstruo".
        ProceduralSpriteUtils.DrawRect(tex, size, 24, 15, 5, 2, FaceDark);
        for (int i = 0; i < 3; i++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, size, 20 + i * 4, 16, SnowBright);
            ProceduralSpriteUtils.SetPixelSafe(tex, size, 20 + i * 4, 15, SnowBright);
        }

        ProceduralSpriteUtils.ApplyOutline(tex, size, OutlineColor);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16);
    }

    /// <summary>Un bulto de nieve del cúmulo. Las tres variantes cambian la
    /// silueta y dónde cae el brillo, para que el cúmulo no se vea como un
    /// mismo bulto repetido.</summary>
    private static Sprite BuildSnowChunk(int variant)
    {
        const int size = 20;
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size);

        int cx = 10 + (variant == 1 ? -1 : variant == 2 ? 1 : 0);
        int cy = 10 + (variant == 2 ? -1 : 0);

        DrawBlob(tex, cx, cy, 7, SnowShade);
        DrawBlob(tex, cx, cy + 1, 6, SnowBright);

        // Bultos extra según la variante: rompen el círculo perfecto.
        if (variant == 0) DrawBlob(tex, cx + 5, cy - 3, 3, SnowShade);
        else if (variant == 1) DrawBlob(tex, cx - 5, cy + 2, 3, SnowBright);
        else DrawBlob(tex, cx + 4, cy + 4, 3, SnowBright);

        DrawBlob(tex, cx - 2, cy + 3, 2, Color.white);

        ProceduralSpriteUtils.ApplyOutline(tex, size, OutlineColor);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 20);
    }

    private static Sprite BuildFireball(Color core, Color mid, Color edge)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(BallSize);

        DrawBlob(tex, 6, 6, 4, edge);
        DrawBlob(tex, 6, 6, 3, mid);
        DrawBlob(tex, 6, 7, 1, core);

        // Cola de brasas hacia arriba: la bola cae, así que la estela va
        // quedando atrás.
        ProceduralSpriteUtils.SetPixelSafe(tex, BallSize, 5, 10, mid);
        ProceduralSpriteUtils.SetPixelSafe(tex, BallSize, 7, 11, edge);

        ProceduralSpriteUtils.ApplyOutline(tex, BallSize, OutlineColor);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, BallSize, BallSize), new Vector2(0.5f, 0.5f), 24);
    }

    /// <summary>Una lengua de fuego de exactamente una celda. Los cuatro
    /// cuadros son la MISMA llama con las puntas lamiendo a distintas alturas:
    /// la base casi no cambia (el fuego está anclado al piso) y lo que se
    /// mueve es el borde de arriba. Animar la base entera haría que la llama
    /// pareciera saltar de un lado a otro en vez de arder en su lugar.</summary>
    private static Sprite BuildFlame(int frameIndex, Color core, Color mid, Color edge)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(PatchSize);

        // Base ancha y fija, lo más caliente abajo.
        for (int y = 1; y <= 4; y++)
        {
            int inset = y - 1;
            for (int x = 2 + inset; x < PatchSize - 2 - inset; x++)
            {
                tex.SetPixel(x, y, y <= 2 ? core : mid);
            }
        }

        // Tres lenguas que suben a alturas distintas por cuadro.
        int[] baseHeights = { 7, 10, 8 };
        int[] columns = { 4, 8, 11 };

        for (int i = 0; i < columns.Length; i++)
        {
            // Desfasadas entre sí (el +i) para que las tres no latan juntas:
            // tres lenguas sincronizadas se leen como un bloque que crece, no
            // como fuego.
            int wobble = Mathf.RoundToInt(Mathf.Sin((frameIndex + i) * Mathf.PI * 0.5f) * 2f);
            int height = Mathf.Clamp(baseHeights[i] + wobble, 5, PatchSize - 2);

            for (int y = 3; y <= height; y++)
            {
                float t = (y - 3f) / Mathf.Max(1f, height - 3f);
                Color color = t < 0.4f ? mid : edge;

                ProceduralSpriteUtils.SetPixelSafe(tex, PatchSize, columns[i], y, color);
                ProceduralSpriteUtils.SetPixelSafe(tex, PatchSize, columns[i] + 1, y, color);
            }

            // Punta más clara, la parte que "lame".
            ProceduralSpriteUtils.SetPixelSafe(tex, PatchSize, columns[i], height, core);
        }

        tex.Apply();

        // Igual que los parches de nieve: PPU = lado del lienzo, así la llama
        // mide exactamente una celda.
        return Sprite.Create(tex, new Rect(0, 0, PatchSize, PatchSize), new Vector2(0.5f, 0.5f), PatchSize);
    }

    /// <summary>Bulto redondo relleno — la pieza con la que se arma el cúmulo
    /// de la nube y la bola de nieve.</summary>
    private static void DrawBlob(Texture2D tex, int cx, int cy, int radius, Color color)
    {
        int size = tex.width;

        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                if (dx * dx + dy * dy > radius * radius) continue;
                ProceduralSpriteUtils.SetPixelSafe(tex, size, cx + dx, cy + dy, color);
            }
        }
    }
}
