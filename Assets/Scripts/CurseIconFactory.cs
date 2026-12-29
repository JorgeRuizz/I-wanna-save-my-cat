using UnityEngine;

/// <summary>
/// Los dibujos de las nueve maldiciones, pintados pixel por pixel.
///
/// ====================== EL PEDIDO ======================
///
/// "Los sprites y el diseño de las cards en general está muy básico sencillo
/// que no va de acorde al juego con estilo de 8 bits medieval con magia
/// oscura morada (...) hasta que consigas un buen feeling mágico oscuro con
/// un sprite estilo pixel grande y bien dibujado y detallado a lo que
/// representa. Puedes usar el diseño de las grietas y el de los espejos en
/// paredes como referencias."
///
/// Antes cada carta usaba un ícono de `QuickShopIconFactory` — una silueta de
/// un solo color sacada de la tienda rápida. Servían para una fila de 24
/// píxeles; en una carta de 150 se veían como lo que son, señales de tránsito.
///
/// ====================== DE DONDE SALE LA PALETA ======================
///
/// De las dos referencias que pidió el propietario, sin inventar colores:
///
///   - `MirrorSpriteFactory` (los espejos de pared) aporta la piedra morada en
///     tres tonos, el cristal, el brillo lila y el violeta eléctrico.
///   - `RiftSpriteFactory` (las Grietas) aporta el vacío casi negro y las
///     chispas.
///
/// Lo único que no es morado son tres cálidos, y solo los usan la lava y el
/// corazón de la lengua desatada: una llama que no se ve caliente no es una
/// llama, y un corazón que se pierde no dice que estás perdiendo vida.
///
/// ====================== COMO ESTAN DIBUJADOS ======================
///
/// Cuarenta por cuarenta, que es lo que entra en la banda de ilustración de
/// la carta (`AbilityCardFactory`) con píxeles bien gordos: a 40 el dibujo se
/// escala como dos y pico, que es lo que lo hace leer como pixel art de 8
/// bits en vez de como un dibujo chiquito estirado.
///
/// Las reglas que salieron de dibujarlos (y de equivocarse nueve veces):
///
///   1. LA SILUETA MANDA. A este tamaño lo que se reconoce es el contorno.
///   2. NADA DE DIAGONALES FINAS. Una punta de flecha en diagonal sale
///      dentada; las flechas van sobre los ejes.
///   3. LO QUE TIENE QUE VERSE SEPARADO SE DIBUJA DESPUES DEL CONTORNO —
///      los ojos, las chispas, los brillos. Dibujado antes, el contorno se
///      lo come.
///   4. UN SOLO FOCO ENCENDIDO por dibujo. Si brilla todo, no brilla nada.
/// </summary>
public static class CurseIconFactory
{
    private const int Size = 40;

    // ---- la paleta, con el nombre del factory del que sale cada color ----
    private static readonly Color Outline = new Color(0.045f, 0.025f, 0.075f);   // espejo
    private static readonly Color Void = new Color(0.03f, 0f, 0.06f);            // grieta
    private static readonly Color Deep = new Color(0.13f, 0.105f, 0.25f);        // espejo: GlassDeep
    private static readonly Color Frame = new Color(0.22f, 0.15f, 0.34f);        // espejo: Frame
    private static readonly Color Glass = new Color(0.32f, 0.24f, 0.47f);        // espejo: Glass
    private static readonly Color FrameLight = new Color(0.38f, 0.26f, 0.55f);   // espejo: FrameLight
    private static readonly Color RimBright = new Color(0.55f, 0.15f, 0.85f);    // grieta: RimBright
    private static readonly Color Electric = new Color(0.63f, 0.34f, 0.91f);     // espejo: Electric
    private static readonly Color Shine = new Color(0.85f, 0.7f, 1f);           // grieta: SparkColor
    // El unico color propio: un blanco lila para los dos o tres puntos de
    // luz mas fuertes (el brillo del iris, los ojos del titere). Ninguna de
    // las dos referencias tiene un tono tan claro, y sin el no hay con que
    // rematar un brillo.
    private static readonly Color Pale = new Color(0.94f, 0.9f, 1f);

    // los tres cálidos: solo la lava y el corazón
    private static readonly Color Ember = new Color(0.61f, 0.16f, 0.09f);
    private static readonly Color Fire = new Color(0.84f, 0.36f, 0.09f);
    private static readonly Color Gold = new Color(0.97f, 0.75f, 0.28f);

    // el gris morado de los cantos de las hojas: lo unico del juego de
    // colores que no es ni morado ni calido, porque el papel viejo no es
    // ninguna de las dos cosas
    private static readonly Color BoneDim = new Color(0.47f, 0.44f, 0.55f);

    private static Sprite[] cache;

    /// <summary>El dibujo de una maldición. Se construye una sola vez: son
    /// texturas, y la carta las pide cada vez que aparece.</summary>
    public static Sprite For(RiftCurseKind kind)
    {
        if (cache == null) cache = new Sprite[32];

        int index = (int)kind;
        if (index < 0 || index >= cache.Length) return BuildVortex();
        if (cache[index] != null) return cache[index];

        cache[index] = Draw(kind);
        return cache[index];
    }

    private static Sprite Draw(RiftCurseKind kind)
    {
        switch (kind)
        {
            case RiftCurseKind.CamaraInvertida: return BuildMirroredEye();
            case RiftCurseKind.ControlesInvertidos: return BuildPuppet();
            case RiftCurseKind.SinMejoras: return BuildSealedTome();
            case RiftCurseKind.PasoBorracho: return BuildVortex();
            case RiftCurseKind.Empequenecido: return BuildShrunk();
            case RiftCurseKind.LavaCreciente: return BuildLava();
            case RiftCurseKind.FantasmasLadrones: return BuildGhost();
            case RiftCurseKind.LenguaDesatada: return BuildCursedWords();
            case RiftCurseKind.SombraPropia: return BuildShadowForm();

            // Las tres nuevas traen su propio sello dibujado con las cartas
            // (ver `NewDark.Seal`), asi que el icono del HUD es el mismo que
            // el de la carta en vez de uno aparte que habria que mantener.
            case RiftCurseKind.Orfeo: return NewDark.Seal(9);
            case RiftCurseKind.Midas: return NewDark.Seal(10);
            case RiftCurseKind.Delator: return NewDark.Seal(11);
            default: return BuildVortex();
        }
    }

    // ==================================================================
    // 1. CAMARA INVERTIDA — un ojo y su reflejo dado vuelta
    // ==================================================================
    //
    // Lo que se dio vuelta es la VISTA, y se dice con el idioma que el juego
    // ya tiene para la magia oscura: un espejo. El ojo de arriba es el real;
    // el de abajo, el mismo ojo del otro lado de la superficie, más apagado y
    // ondulado.
    //
    // Se probó antes un ojo con el párpado abajo (no se lee: un ojo es casi
    // simétrico) y un aro de giro con flechas (los arcos finos se leen como
    // comas y las puntas diagonales salen dentadas).
    private static Sprite BuildMirroredEye()
    {
        Texture2D tex = NewCanvas();
        const int cx = 20;
        const int surface = 20;

        int[] upper = { 11, 11, 10, 9, 7, 4, 2 };
        int[] lower = { 11, 10, 9, 7, 4, 2 };

        DrawEye(tex, cx, surface + 8, 1, Frame, Glass, RimBright, Electric, Void, Pale, Deep, 0f, upper, lower);
        DrawEye(tex, cx, surface - 9, -1, Deep, Frame, FrameLight, Glass, Void, Glass, Void, 1f, upper, lower);

        // las pestañas, por encima de los dos ojos
        int[] lashX = { cx - 8, cx - 3, cx + 3, cx + 8 };
        int[] lashDx = { -1, 0, 0, 1 };
        for (int i = 0; i < lashX.Length; i++)
        {
            Px(tex, lashX[i], surface + 14, FrameLight);
            Px(tex, lashX[i] + lashDx[i], surface + 15, FrameLight);
        }

        // la superficie del espejo: la línea que separa las dos mitades
        HLine(tex, 3, 36, surface, FrameLight);
        HLine(tex, 6, 33, surface, Electric);
        foreach (int x in new[] { 8, 14, 20, 26, 31 }) Px(tex, x, surface, Shine);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);
        Sparks(tex, new[] { 5, 35, 33, 7, 20 }, new[] { 34, 33, 6, 5, 37 });

        return Finish(tex);
    }

    private static void DrawEye(Texture2D tex, int cx, int cy, int sign,
        Color skin, Color glass, Color irisOuter, Color irisInner,
        Color pupil, Color glint, Color lid, float ripple,
        int[] upper, int[] lower)
    {
        for (int dy = 0; dy < upper.Length; dy++) EyeRow(tex, cx, cy, sign, dy, upper[dy], skin, 0, ripple);
        for (int dy = 0; dy < lower.Length; dy++) EyeRow(tex, cx, cy, sign, -dy, lower[dy], skin, 0, ripple);
        for (int dy = 0; dy < upper.Length; dy++) EyeRow(tex, cx, cy, sign, dy, upper[dy], glass, 2, ripple);
        for (int dy = 0; dy < lower.Length; dy++) EyeRow(tex, cx, cy, sign, -dy, lower[dy], glass, 2, ripple);

        // el iris, con PUPILA DE SERPIENTE: una rendija vertical. Es lo que
        // separa un ojo normal de uno de brujería, y a este tamaño se lee
        // mejor que una pupila redonda (que con el contorno queda rómbica).
        Disc(tex, cx, cy, 6, irisOuter);
        Disc(tex, cx, cy, 4, irisInner);
        Rect(tex, cx - 1, cy - 4, cx, cy + 4, pupil);
        Px(tex, cx - 1, cy + sign * 5, pupil);
        Px(tex, cx, cy - sign * 5, pupil);
        Rect(tex, cx - 3, cy + sign * 2, cx - 2, cy + sign * 3, glint);

        // el párpado: las filas de arriba, más oscuras, para que se lea una
        // tapa sobre el cristal y no un óvalo plano
        for (int dy = 5; dy < upper.Length; dy++) EyeRow(tex, cx, cy, sign, dy, upper[dy], lid, 0, ripple);
        HLine(tex, cx - 7, cx + 7, cy + sign * 5, lid);
    }

    private static void EyeRow(Texture2D tex, int cx, int cy, int sign, int dy,
        int halfWidth, Color color, int inset, float ripple)
    {
        int offset = ripple > 0f ? Mathf.RoundToInt(Mathf.Sin(dy * 0.9f) * ripple) : 0;
        int hw = halfWidth - inset;
        if (hw <= 0) return;

        HLine(tex, cx - hw + offset, cx + hw + offset, cy + sign * dy, color);
    }

    // ==================================================================
    // 2. CONTROLES INVERTIDOS — un títere colgando de sus hilos
    // ==================================================================
    //
    // No hace falta explicar que los controles están al revés: un títere ya
    // dice que las manos que mandan no son las tuyas.
    private static Sprite BuildPuppet()
    {
        Texture2D tex = NewCanvas();
        const int cx = 20;

        // la cruz del titiritero: dos maderos, con su luz y su sombra
        Rect(tex, 5, 33, 34, 35, Frame);
        HLine(tex, 5, 34, 35, FrameLight);
        HLine(tex, 5, 34, 33, Deep);
        Rect(tex, 18, 30, 21, 38, Frame);
        VLine(tex, 18, 30, 38, FrameLight);
        VLine(tex, 21, 30, 38, Deep);

        // las vetas de la madera
        Px(tex, 11, 34, Deep);
        Px(tex, 12, 34, Deep);
        Px(tex, 27, 34, Deep);

        // los hilos, abriéndose hacia abajo: verticales se leerían como una reja
        int[,] strings = { { 7, 33, 11, 21 }, { 16, 33, 16, 22 }, { 24, 33, 24, 22 }, { 32, 33, 28, 21 } };
        for (int i = 0; i < strings.GetLength(0); i++)
            Line(tex, strings[i, 0], strings[i, 1], strings[i, 2], strings[i, 3], Glass);

        // el títere: la túnica
        Rect(tex, 16, 10, 23, 18, Deep);
        Rect(tex, 17, 11, 22, 17, Glass);
        HLine(tex, 17, 22, 18, FrameLight);

        // el sombrero en punta
        int[] hat = { 5, 4, 3, 2, 1, 0 };
        for (int i = 0; i < hat.Length; i++) HLine(tex, cx - hat[i], cx + hat[i], 19 + i, Frame);
        HLine(tex, 14, 26, 19, FrameLight);

        // el cinto
        HLine(tex, 17, 22, 13, Deep);
        Px(tex, 19, 13, FrameLight);
        Px(tex, 20, 13, FrameLight);

        // brazos y piernas, colgando flojos: es lo que hace que se vea manejado
        Line(tex, 16, 17, 12, 13, Glass);
        Line(tex, 23, 17, 27, 13, Glass);
        Px(tex, 11, 12, Frame);
        Px(tex, 28, 12, Frame);
        Line(tex, 18, 10, 16, 5, Glass);
        Line(tex, 21, 10, 23, 5, Glass);
        Px(tex, 15, 4, Frame);
        Px(tex, 24, 4, Frame);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);

        // los nudos de los hilos y la cara, después del contorno: adentro del
        // cuerpo se los comía el contorno del sombrero
        int[,] knots = { { 11, 20 }, { 16, 21 }, { 24, 21 }, { 28, 20 } };
        for (int i = 0; i < knots.GetLength(0); i++) Px(tex, knots[i, 0], knots[i, 1], Shine);

        Rect(tex, 17, 15, 18, 16, Pale);
        Rect(tex, 22, 15, 23, 16, Pale);

        Sparks(tex, new[] { 4, 36, 6, 34 }, new[] { 27, 26, 13, 14 });
        return Finish(tex);
    }

    // ==================================================================
    // 3. SIN MEJORAS — un grimorio cerrado con candado
    // ==================================================================
    //
    // Cuatro intentos hasta que se leyó. Lo que hace que se lea LIBRO:
    // rectángulo vertical, lomo a un lado, cantos de hoja al otro. Todo lo
    // demás que se probó —esquineras, cadenas en aspa, tres cuartos de
    // perspectiva— lo convertía en un cofre o en una pared con cadenas.
    private static Sprite BuildSealedTome()
    {
        Texture2D tex = NewCanvas();
        const int left = 8, right = 27, bottom = 5, top = 35;

        Rect(tex, left, bottom, right, top, Frame);
        Rect(tex, left + 3, bottom + 2, right - 2, top - 2, Glass);
        HLine(tex, left + 3, right - 2, top - 2, FrameLight);
        VLine(tex, left + 3, bottom + 2, top - 2, FrameLight);

        // el lomo, con sus tres nervios
        Rect(tex, left, bottom, left + 2, top, Deep);
        foreach (int y in new[] { 11, 20, 29 })
        {
            HLine(tex, left, left + 2, y, FrameLight);
            HLine(tex, left, left + 2, y + 1, Frame);
        }

        // los cantos de las hojas
        Rect(tex, right + 1, bottom + 1, right + 3, top - 1, BoneDim);
        for (int y = bottom + 2; y < top - 1; y += 2) HLine(tex, right + 1, right + 3, y, Deep);

        // la runa de la tapa, APAGADA: su magia está sellada
        const int rx = 17, ry = 22;
        int[] rune = { 1, 2, 3, 4, 3, 2, 1 };
        for (int i = 0; i < rune.Length; i++) HLine(tex, rx - rune[i], rx + rune[i], ry + 3 - i, Frame);
        Rect(tex, rx - 1, ry, rx + 1, ry + 1, Deep);
        Px(tex, rx, ry + 1, FrameLight);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);

        // el candado, MONTADO sobre el canto: así cierra el libro en vez de
        // ser un dibujo pintado sobre la tapa
        const int cx = 27, cy = 17;
        HalfRing(tex, cx, cy + 5, 4, 6, Outline);
        HalfRing(tex, cx, cy + 5, 5, 6, Glass);

        Rect(tex, cx - 7, cy - 6, cx + 7, cy + 5, Outline);
        Rect(tex, cx - 6, cy - 5, cx + 6, cy + 4, Frame);
        HLine(tex, cx - 6, cx + 6, cy + 4, FrameLight);
        HLine(tex, cx - 6, cx + 6, cy + 3, FrameLight);
        VLine(tex, cx - 6, cy - 5, cy + 4, FrameLight);
        HLine(tex, cx - 6, cx + 6, cy - 5, Deep);

        Disc(tex, cx, cy + 1, 2, Void);
        int[] keyhole = { 1, 1, 2 };
        for (int i = 0; i < keyhole.Length; i++) HLine(tex, cx - keyhole[i], cx + keyhole[i], cy - 1 - i, Void);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);

        // el sello: lo único encendido del dibujo
        Disc(tex, cx, cy + 1, 1, RimBright);
        Px(tex, cx, cy + 1, Electric);
        Px(tex, cx, cy - 2, RimBright);
        Px(tex, cx, cy + 3, Shine);

        Sparks(tex, new[] { 5, 34, 4, 20, 33, 13 }, new[] { 28, 30, 12, 38, 7, 2 });
        return Finish(tex);
    }

    // ==================================================================
    // 4. PASO BORRACHO — un remolino que se traga el centro
    // ==================================================================
    //
    // POCAS VUELTAS y brazo fino: con muchas, los brazos se tocan entre sí y
    // la espiral se vuelve una dona morada con un agujero negro al medio. El
    // hueco entre brazo y brazo es lo único que hace que se lea "gira".
    private static Sprite BuildVortex()
    {
        Texture2D tex = NewCanvas();
        const int cx = 20, cy = 19;

        for (int arm = 0; arm < 2; arm++)
        {
            float spin = arm * Mathf.PI;
            const int steps = 380;

            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float angle = spin + t * 1.25f * 2f * Mathf.PI;
                float radius = 4.5f + t * 13.5f;

                Color tone = t < 0.22f ? Shine
                    : t < 0.45f ? Electric
                    : t < 0.75f ? RimBright
                    : Frame;

                for (int k = 0; k < 2; k++)
                {
                    float rr = radius + k;
                    Px(tex, Mathf.RoundToInt(cx + Mathf.Cos(angle) * rr),
                        Mathf.RoundToInt(cy + Mathf.Sin(angle) * rr), tone);
                }
            }
        }

        Disc(tex, cx, cy, 3, Void);
        Px(tex, cx, cy, Outline);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);

        // las estrellas del mareo, flotando: son las que convierten un
        // remolino en un mareo
        Star(tex, 7, 33, 2, Shine);
        Star(tex, 33, 30, 1, Electric);
        Star(tex, 34, 9, 2, Shine);
        Star(tex, 6, 11, 1, Electric);

        return Finish(tex);
    }

    // ==================================================================
    // 5. EMPEQUENECIDO — el mago adentro de la marca de lo que medía
    // ==================================================================
    //
    // El mago va con sus proporciones normales. Lo que dice que es chico no
    // es deformarlo —deformado deja de ser un mago, se probó— sino la marca
    // punteada que llega mucho más arriba que su sombrero, y las flechas.
    private static Sprite BuildShrunk()
    {
        Texture2D tex = NewCanvas();
        const int cx = 20, floor = 7, markTop = 33;

        Rect(tex, 3, floor - 3, 36, floor - 1, Deep);
        HLine(tex, 3, 36, floor - 1, Frame);

        for (int x = 8; x <= 32; x += 4) HLine(tex, x, x + 1, markTop, Frame);
        for (int y = floor; y <= markTop; y += 4)
        {
            HLine(tex, 8, 9, y, Frame);
            HLine(tex, 31, 32, y, Frame);
        }

        DrawMage(tex, cx, floor, 16, Glass, FrameLight, Frame, Pale);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);

        Arrow(tex, cx, 39, 0, -1, 2, Electric, Shine);
        Arrow(tex, 1, 20, 1, 0, 2, Electric, Shine);
        Arrow(tex, 38, 20, -1, 0, 2, Electric, Shine);

        Sparks(tex, new[] { 5, 35, 14, 26 }, new[] { 30, 31, 37, 36 });
        return Finish(tex);
    }

    /// <summary>Un mago: túnica, ala ancha y sombrero en punta DOBLADA.
    ///
    /// La punta doblada es lo que lo hace mago. Con el sombrero recto, la
    /// silueta entera —triángulo sobre trapecio— se lee como una carpa.</summary>
    private static void DrawMage(Texture2D tex, int cx, int baseY, int height,
        Color robe, Color body, Color hat, Color eyes)
    {
        int width = Mathf.Max(2, Mathf.RoundToInt(height / 2.8f));
        int steps = (int)(height * 0.5f);

        for (int i = 0; i < steps; i++)
        {
            float t = i / (float)Mathf.Max(1, steps - 1);
            int hw = Mathf.RoundToInt(width * (0.5f + 0.5f * t));
            HLine(tex, cx - hw, cx + hw, baseY + (steps - 1 - i), robe);
        }

        int brim = baseY + steps;
        HLine(tex, cx - width - 2, cx + width + 2, brim, body);
        HLine(tex, cx - width - 1, cx + width + 1, brim + 1, body);

        int cone = height - steps - 2;
        for (int i = 0; i < cone; i++)
        {
            float t = i / (float)Mathf.Max(1, cone - 1);
            int hw = Mathf.Max(0, Mathf.RoundToInt(width * 0.85f * (1f - t * 0.85f)));
            int lean = Mathf.RoundToInt(t * t * width * 1.3f);
            HLine(tex, cx - hw + lean, cx + hw + lean, brim + 2 + i, hat);
        }

        Px(tex, cx - 2, brim - 2, eyes);
        Px(tex, cx + 1, brim - 2, eyes);
    }

    // ==================================================================
    // 6. LAVA CRECIENTE — una llama saliendo de la grieta del piso
    // ==================================================================
    //
    // La única con color cálido, y adentro: la lengua es morada por fuera,
    // como todo lo que sale de las Grietas, y naranja en el corazón.
    private static Sprite BuildLava()
    {
        Texture2D tex = NewCanvas();
        const int cx = 20, floor = 9;

        // el piso de piedra, partido al medio
        Rect(tex, 0, 2, 15, floor, Deep);
        Rect(tex, 24, 2, 39, floor, Deep);
        HLine(tex, 0, 15, floor, Frame);
        HLine(tex, 24, 39, floor, Frame);
        HLine(tex, 0, 15, floor - 1, Glass);
        HLine(tex, 24, 39, floor - 1, Glass);
        foreach (int x in new[] { 6, 11, 29, 34 }) VLine(tex, x, 2, floor - 1, Void);

        // los bordes mordidos de la grieta
        int[] bite = { 0, 1, 1, 2, 2, 3, 3 };
        for (int i = 0; i < bite.Length; i++)
        {
            HLine(tex, 15 + bite[i], 16 + bite[i], floor - i, Void);
            HLine(tex, 23 - bite[i], 24 - bite[i], floor - i, Void);
        }

        Flame(tex, cx, floor - 2, 28, 9, RimBright, 0f);
        Flame(tex, cx, floor - 2, 25, 7, Electric, 0.4f);
        Flame(tex, cx, floor - 1, 20, 5, Fire, 0.8f);
        Flame(tex, cx, floor - 1, 14, 3, Gold, 1.1f);

        Rect(tex, 16, 2, 23, floor - 3, Void);
        Rect(tex, 17, 2, 22, floor - 5, Outline);

        // las brasas que suben: dicen que esto CRECE y no que es una fogata
        int[,] embers = { { 12, 26 }, { 28, 30 }, { 10, 34 }, { 30, 20 }, { 24, 36 } };
        Color[] emberTone = { Fire, Gold, Fire, Gold, Fire };
        for (int i = 0; i < embers.GetLength(0); i++)
        {
            Px(tex, embers[i, 0], embers[i, 1], emberTone[i]);
            Px(tex, embers[i, 0], embers[i, 1] + 1, Ember);
        }

        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);

        // el resplandor sobre la piedra: la lava ilumina lo que tiene al lado
        foreach (int x in new[] { 13, 14, 25, 26 })
        {
            Px(tex, x, floor, Fire);
            Px(tex, x, floor - 1, Ember);
        }

        return Finish(tex);
    }

    /// <summary>Una lengua de fuego: ancha abajo, en punta arriba y ondulada.
    /// De lados rectos se lee como un cono de helado.</summary>
    private static void Flame(Texture2D tex, int cx, int baseY, int height, int width,
        Color tone, float phase)
    {
        for (int i = 0; i < height; i++)
        {
            float t = i / (float)(height - 1);

            float profile = Mathf.Pow(Mathf.Sin(Mathf.PI * (0.18f + t * 0.82f)), 1.5f);
            int hw = Mathf.RoundToInt(width * profile * (1f - t * 0.35f));
            if (hw <= 0 && t < 0.95f) hw = 1;
            if (hw < 0) continue;

            int wobble = Mathf.RoundToInt(Mathf.Sin(t * 5f + phase) * width * 0.28f * t);
            HLine(tex, cx - hw + wobble, cx + hw + wobble, baseY + i, tone);
        }
    }

    // ==================================================================
    // 7. FANTASMAS LADRONES — un fantasma con un saco
    // ==================================================================
    //
    // El fantasma solo diría "hay fantasmas"; el saco es el que dice
    // LADRONES, y la moneda que se le escapa, que lo que roba es tuyo. Los
    // dos van separados a propósito: pegados, el saco se lee como un bulto
    // del propio fantasma.
    private static Sprite BuildGhost()
    {
        Texture2D tex = NewCanvas();
        const int cx = 16, top = 35, baseY = 12, width = 9;

        // la cúpula
        for (int y = top - 7; y <= top; y++)
        {
            float t = (top - y) / 7f;
            int hw = Mathf.RoundToInt(width * Mathf.Sin(Mathf.Acos(1f - t * 0.98f)));
            HLine(tex, cx - hw, cx + hw, y, Glass);
        }

        Rect(tex, cx - width, baseY, cx + width, top - 7, Glass);

        // las tres lengüetas de abajo
        foreach (int lobe in new[] { cx - 7, cx, cx + 7 })
            for (int dy = 0; dy < 4; dy++)
            {
                int hw = 3 - dy;
                if (hw >= 0) HLine(tex, lobe - hw, lobe + hw, baseY - 1 - dy, Glass);
            }

        // el volumen: un lado claro y el otro en sombra
        for (int y = baseY - 4; y <= top; y++)
            for (int x = cx - width; x <= cx + width; x++)
            {
                if (!Same(tex.GetPixel(x, y), Glass)) continue;
                if (x < cx - 5) Px(tex, x, y, FrameLight);
                else if (x > cx + 5) Px(tex, x, y, Frame);
            }

        // la cara: dos ojos huecos y una boca abierta
        Disc(tex, cx - 5, top - 8, 2, Void);
        Disc(tex, cx + 4, top - 8, 2, Void);
        Px(tex, cx - 5, top - 8, RimBright);
        Px(tex, cx + 4, top - 8, RimBright);
        int[] mouth = { 2, 2, 1 };
        for (int i = 0; i < mouth.Length; i++) HLine(tex, cx - mouth[i], cx + mouth[i], top - 13 + i, Void);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);

        // el saco, más claro que el fantasma
        const int bx = 32, by = 7;
        int[,] sack = { { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 6 }, { 4, 5 }, { 5, 4 }, { 6, 3 }, { 7, 2 } };
        for (int i = 0; i < sack.GetLength(0); i++)
            HLine(tex, bx - sack[i, 1], bx + sack[i, 1], by + sack[i, 0], Glass);

        Rect(tex, bx - 4, by, bx - 1, by + 4, FrameLight);
        HLine(tex, bx - 3, bx + 3, by, Deep);
        Rect(tex, bx - 2, by + 8, bx + 2, by + 9, Deep);
        HLine(tex, bx - 3, bx + 3, by + 8, FrameLight);
        Px(tex, bx - 3, by + 10, FrameLight);
        Px(tex, bx + 3, by + 10, FrameLight);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);

        // la cuerda y la moneda, encima de los dos contornos
        Line(tex, cx + 8, 17, bx - 3, by + 9, FrameLight);
        Px(tex, cx + 8, 17, Shine);

        Disc(tex, 32, 20, 2, Fire);
        Disc(tex, 32, 20, 1, Gold);
        Px(tex, 32, 20, Pale);
        Px(tex, 32, 23, Fire);
        Px(tex, 33, 25, Ember);

        Sparks(tex, new[] { 4, 36, 6, 28, 12 }, new[] { 28, 31, 14, 36, 38 });
        return Finish(tex);
    }

    // ==================================================================
    // 8. LENGUA DESATADA — un bocadillo de groserías y un corazón rajado
    // ==================================================================
    //
    // El dibujo copia la mecánica tal cual: la maldición no dice groserías de
    // verdad, arma símbolos sueltos en el momento (ver `CensorGlyphs` en
    // `LooseTongueCurse`). Así que el bocadillo lleva exactamente eso, y el
    // corazón partido es el precio.
    private static Sprite BuildCursedWords()
    {
        Texture2D tex = NewCanvas();
        const int left = 3, right = 36, bottom = 16, top = 35;

        Rect(tex, left, bottom, right, top, Glass);
        Rect(tex, left - 1, bottom + 2, right + 1, top - 2, Glass);
        Rect(tex, left + 2, bottom - 1, right - 2, top + 1, Glass);

        HLine(tex, left + 2, right - 2, top, FrameLight);
        HLine(tex, left + 2, right - 2, top + 1, FrameLight);
        HLine(tex, left + 2, right - 2, bottom, Deep);
        HLine(tex, left + 2, right - 2, bottom - 1, Deep);
        VLine(tex, left, bottom + 3, top - 3, FrameLight);
        VLine(tex, right, bottom + 3, top - 3, Frame);

        // la cola: la que dice que ALGUIEN lo dijo
        int[] tail = { 4, 3, 2, 1, 0 };
        for (int i = 0; i < tail.Length; i++)
            HLine(tex, 10 - tail[i], 10 + tail[i], bottom - 1 - i, i < 3 ? Glass : Deep);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);

        // los símbolos: después del contorno y en el tono más oscuro, porque
        // son letras sobre el bocadillo y no piezas con volumen
        GlyphHash(tex, 6, 22);
        GlyphStar(tex, 14, 22);
        GlyphAt(tex, 21, 22);
        GlyphBang(tex, 29, 22);

        // el corazón rajado que cae: el precio de cada palabra
        const int hx = 28, hy = 5;
        int[] heart = { 0, 1, 2, 3, 4, 5, 5, 4, 3 };
        for (int dy = 0; dy < heart.Length; dy++) HLine(tex, hx - heart[dy], hx + heart[dy], hy + dy, Ember);
        Px(tex, hx - 2, hy + 5, Fire);
        Px(tex, hx - 3, hy + 4, Fire);

        int[] crack = { 0, 1, 0, -1, 0, 1, 0 };
        for (int i = 0; i < crack.Length; i++) Px(tex, hx + crack[i], hy + 8 - i, Gold);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);

        Px(tex, hx - 1, hy - 3, Ember);
        Px(tex, hx + 2, hy - 5, Ember);

        return Finish(tex);
    }

    private static void GlyphHash(Texture2D tex, int x, int y)
    {
        VLine(tex, x + 1, y, y + 6, Void);
        VLine(tex, x + 4, y, y + 6, Void);
        HLine(tex, x, x + 5, y + 2, Void);
        HLine(tex, x, x + 5, y + 4, Void);
    }

    private static void GlyphStar(Texture2D tex, int x, int y)
    {
        VLine(tex, x + 2, y, y + 6, Void);
        HLine(tex, x, x + 4, y + 3, Void);
        for (int i = 0; i < 3; i++)
        {
            Px(tex, x + i, y + 1 + i, Void);
            Px(tex, x + 4 - i, y + 1 + i, Void);
        }
    }

    private static void GlyphAt(Texture2D tex, int x, int y)
    {
        HLine(tex, x, x + 4, y + 6, Void);
        HLine(tex, x, x + 4, y, Void);
        VLine(tex, x, y + 1, y + 5, Void);
        VLine(tex, x + 4, y + 1, y + 5, Void);
        VLine(tex, x + 2, y + 2, y + 4, Void);
    }

    private static void GlyphBang(Texture2D tex, int x, int y)
    {
        Rect(tex, x + 1, y + 2, x + 2, y + 6, Void);
        Rect(tex, x + 1, y, x + 2, y, Void);
    }

    // ==================================================================
    // 9. SOMBRA PROPIA — el mago hecho sombra, y su daga partida
    // ==================================================================
    //
    // Una silueta de vacío con un filo violeta alrededor: sin ese filo, una
    // figura toda negra sobre fondo oscuro es un agujero y no un personaje.
    // Es el mismo truco de las Grietas — vacío adentro, aro encendido afuera.
    private static Sprite BuildShadowForm()
    {
        Texture2D tex = NewCanvas();
        const int cx = 16, floor = 9;

        // el charco de sombra, con el mago LEVANTADO de él
        int[] puddle = { 11, 10, 8, 5 };
        for (int dy = 0; dy < puddle.Length; dy++)
            HLine(tex, cx - puddle[dy], cx + puddle[dy], floor - 4 + dy, Deep);
        HLine(tex, cx - 9, cx + 9, floor - 1, Frame);

        DrawMage(tex, cx, floor + 3, 25, Void, Void, Void, Void);
        int brim = floor + 3 + (int)(25 * 0.5f);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);

        // el filo violeta: se repinta el contorno que toca el vacío
        for (int y = 1; y < Size - 1; y++)
            for (int x = 1; x < Size - 1; x++)
            {
                if (!Same(tex.GetPixel(x, y), Outline)) continue;
                if (Neighbour(tex, x, y, Void))
                    Px(tex, x, y, (x + y) % 3 != 0 ? RimBright : Electric);
            }

        Rect(tex, cx - 3, brim - 3, cx - 2, brim - 2, Electric);
        Rect(tex, cx + 1, brim - 3, cx + 2, brim - 2, Electric);
        Px(tex, cx - 3, brim - 2, Shine);
        Px(tex, cx + 2, brim - 2, Shine);

        // la daga partida: el golpe que la maldición le saca
        const int dx = 32;
        Rect(tex, dx - 2, 10, dx + 1, 11, Glass);
        Rect(tex, dx - 1, 12, dx, 16, Frame);
        Px(tex, dx - 1, 12, FrameLight);
        Rect(tex, dx - 4, 17, dx + 3, 18, FrameLight);
        Rect(tex, dx - 3, 18, dx + 2, 18, Glass);

        for (int y = 19; y < 25; y++)
        {
            int hw = y < 23 ? 1 : 0;
            HLine(tex, dx - hw, dx + hw, y, Glass);
        }
        VLine(tex, dx - 1, 19, 23, FrameLight);

        for (int i = 0; i < 4; i++)
        {
            Px(tex, dx + 2 + i, 27 + i, Glass);
            Px(tex, dx + 2 + i, 28 + i, FrameLight);
        }

        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);

        Px(tex, dx + 1, 25, Shine);
        Px(tex, dx + 2, 26, Electric);

        Sparks(tex, new[] { 6, 33, 8, 4, 36 }, new[] { 30, 33, 18, 10, 7 });
        return Finish(tex);
    }

    // ==================================================================
    // el fondo de la ilustracion
    // ==================================================================

    private static Sprite backdrop;

    /// <summary>El fondo sobre el que se dibuja la maldición en la carta.
    ///
    /// Antes era un color plano —el morado de la familia— y el dibujo flotaba
    /// sobre un rectángulo liso. Esto es una ventana a la Grieta: oscuro en
    /// los bordes, apenas más claro en el centro, con un puñado de chispas y
    /// un marco encendido de un píxel.
    ///
    /// LA PENUMBRA HACE LA MITAD DEL TRABAJO. Con el centro un punto más
    /// claro que las esquinas, el dibujo queda apoyado sobre algo en vez de
    /// pegado encima, y el ojo va al medio sin que nada se lo indique.</summary>
    public static Sprite Backdrop
    {
        get
        {
            if (backdrop != null) return backdrop;

            const int size = 48;
            Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size);
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / 1.414f);

                    tex.SetPixel(x, y, Color.Lerp(Deep, Void, d * d));
                }

            // las chispas, siempre las mismas: un sorteo haria que la carta
            // parpadeara distinto cada vez que aparece
            int[,] stars = { { 7, 38 }, { 16, 30 }, { 33, 41 }, { 40, 25 },
                             { 11, 12 }, { 27, 7 }, { 38, 13 }, { 21, 44 },
                             { 4, 21 }, { 44, 34 } };
            for (int i = 0; i < stars.GetLength(0); i++)
                tex.SetPixel(stars[i, 0], stars[i, 1], i % 3 == 0 ? Shine : Electric);

            // el marco encendido de un pixel
            for (int i = 0; i < size; i++)
            {
                tex.SetPixel(i, 0, Frame);
                tex.SetPixel(i, size - 1, Frame);
                tex.SetPixel(0, i, Frame);
                tex.SetPixel(size - 1, i, Frame);
            }

            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply();

            backdrop = Sprite.Create(tex, new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f), size);
            return backdrop;
        }
    }

    // ==================================================================
    // las herramientas de dibujo
    // ==================================================================

    private static Texture2D NewCanvas()
    {
        return ProceduralSpriteUtils.NewTransparentTexture(Size);
    }

    private static Sprite Finish(Texture2D tex)
    {
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
    }

    private static void Px(Texture2D tex, int x, int y, Color color)
    {
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y, color);
    }

    private static void HLine(Texture2D tex, int x0, int x1, int y, Color color)
    {
        for (int x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1); x++) Px(tex, x, y, color);
    }

    private static void VLine(Texture2D tex, int x, int y0, int y1, Color color)
    {
        for (int y = Mathf.Min(y0, y1); y <= Mathf.Max(y0, y1); y++) Px(tex, x, y, color);
    }

    private static void Rect(Texture2D tex, int x0, int y0, int x1, int y1, Color color)
    {
        for (int y = Mathf.Min(y0, y1); y <= Mathf.Max(y0, y1); y++) HLine(tex, x0, x1, y, color);
    }

    private static void Disc(Texture2D tex, int cx, int cy, int r, Color color)
    {
        for (int y = cy - r; y <= cy + r; y++)
            for (int x = cx - r; x <= cx + r; x++)
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) Px(tex, x, y, color);
    }

    /// <summary>Media argolla: solo la mitad de arriba. Es la forma de la
    /// argolla de un candado.</summary>
    private static void HalfRing(Texture2D tex, int cx, int cy, int r0, int r1, Color color)
    {
        for (int y = cy; y <= cy + r1; y++)
            for (int x = cx - r1; x <= cx + r1; x++)
            {
                int d2 = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                if (d2 >= r0 * r0 && d2 <= r1 * r1) Px(tex, x, y, color);
            }
    }

    private static void Line(Texture2D tex, int x0, int y0, int x1, int y1, Color color)
    {
        int dx = Mathf.Abs(x1 - x0), dy = Mathf.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1;
        int err = dx - dy;

        while (true)
        {
            Px(tex, x0, y0, color);
            if (x0 == x1 && y0 == y1) break;

            int e2 = 2 * err;
            if (e2 > -dy) { err -= dy; x0 += sx; }
            if (e2 < dx) { err += dx; y0 += sy; }
        }
    }

    /// <summary>Flecha sobre un eje: mango y punta triangular maciza. Sobre
    /// los ejes y nunca en diagonal — una punta diagonal a este tamaño sale
    /// dentada.</summary>
    private static void Arrow(Texture2D tex, int x, int y, int dx, int dy, int length,
        Color shaft, Color head)
    {
        for (int i = 0; i < length; i++)
            for (int k = -1; k <= 0; k++)
                Px(tex, x + dx * i + (dx == 0 ? k : 0), y + dy * i + (dy == 0 ? k : 0), shaft);

        int px = x + dx * length, py = y + dy * length;
        for (int i = 0; i < 4; i++)
            for (int j = -(3 - i); j < 4 - i; j++)
                Px(tex, px + dx * i + (dx == 0 ? j : 0), py + dy * i + (dy == 0 ? j : 0), head);
    }

    private static void Star(Texture2D tex, int x, int y, int size, Color color)
    {
        VLine(tex, x, y - size, y + size, color);
        HLine(tex, x - size, x + size, y, color);
        Px(tex, x, y, Pale);
    }

    /// <summary>Puntos sueltos en el aire, como las chispas de las Grietas.
    /// Van después del contorno: son aire, no cuerpo.</summary>
    private static void Sparks(Texture2D tex, int[] xs, int[] ys)
    {
        for (int i = 0; i < xs.Length && i < ys.Length; i++) Px(tex, xs[i], ys[i], Shine);
    }

    private static bool Neighbour(Texture2D tex, int x, int y, Color color)
    {
        return Same(tex.GetPixel(x + 1, y), color) || Same(tex.GetPixel(x - 1, y), color)
            || Same(tex.GetPixel(x, y + 1), color) || Same(tex.GetPixel(x, y - 1), color);
    }

    /// <summary>Si dos colores son EL MISMO, con tolerancia.
    ///
    /// ====================== POR QUE NO ALCANZA `==` ======================
    ///
    /// Dos de estos dibujos se releen a sí mismos para pintar encima: el
    /// fantasma busca su cuerpo para sombrearle un lado, y la sombra busca su
    /// contorno para encenderlo de violeta.
    ///
    /// Y la textura guarda cada canal en OCHO BITS, así que lo que vuelve de
    /// `GetPixel` no es exactamente lo que se escribió: 0.32 vuelve como
    /// 82/255 = 0.3216. El `==` de `Color` compara como vector con una
    /// tolerancia de 1e-10, mucho más fina que ese redondeo, así que NUNCA
    /// habría dado true: el fantasma habría quedado plano y la sombra, una
    /// mancha negra sin filo sobre un fondo negro.
    ///
    /// Medio punto de 255 alcanza y sobra para distinguir esta paleta, cuyos
    /// tonos más parecidos están a 20 puntos.</summary>
    private static bool Same(Color a, Color b)
    {
        if ((a.a > 0.5f) != (b.a > 0.5f)) return false;

        return Mathf.Abs(a.r - b.r) < 0.02f
            && Mathf.Abs(a.g - b.g) < 0.02f
            && Mathf.Abs(a.b - b.b) < 0.02f;
    }
}
