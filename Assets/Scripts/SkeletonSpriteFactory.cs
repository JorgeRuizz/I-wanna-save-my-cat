using UnityEngine;

/// <summary>
/// Esqueleto generado por código, sin arte propio — mismo criterio y mismas
/// herramientas que el resto de la familia (`SnakeSpriteFactory`,
/// `RatSpriteFactory`, `VampireSpriteFactory`): formas sobre una textura
/// transparente y un borde negro de 1px al final vía `ProceduralSpriteUtils`.
///
/// ====================== LA SILUETA ESTÁ EN FILAS, NO EN FÓRMULAS ======================
///
/// Cada pieza tiene su banda de filas escrita arriba (`Leg0`, `Pelvis`,
/// `Rib0`…) y se dibuja dentro de ella. La primera versión repartía el cuerpo
/// con senos y proporciones calculadas, y salió un ROBOT: el cráneo quedaba
/// del ancho del tórax y las costillas, pegadas, se leían como un peto. Con
/// las bandas escritas se puede revisar el dibujo leyendo los números — que
/// es justo como se encontró que estaba mal.
///
/// ====================== QUÉ LO HACE LEERSE COMO ESQUELETO ======================
///
/// Tres cosas, y ninguna es el color:
///
/// - **El aire entre las costillas.** Una caja torácica maciza es una
///   armadura. Las costillas van en filas alternas y entre ellas se ve el
///   fondo; lo único continuo es la columna.
/// - **Las cuencas encendidas.** Dos puntos turquesa en un cráneo hueco: es
///   lo que se ve de lejos y lo que dice que esto camina estando muerto. El
///   mismo turquesa de la magia del juego (el librero, las runas).
/// - **El jirón de tela.** Un esqueleto pelado es una lámina de anatomía; una
///   tira de tela violeta colgando de un hombro lo convierte en alguien que
///   fue algo. Violeta porque es el color de lo que sale de las Grietas.
///
/// Dos orientaciones — horizontal (para "Walk_Side", con la cara hacia la
/// IZQUIERDA sin voltear, mismo criterio que toda esta familia) y vertical
/// (para "Walk_Down"/"Walk_Up") — con 4 cuadros cada una, más un cuadro de
/// muerte: el cráneo de costado y las costillas desparramadas.
/// </summary>
public static class SkeletonSpriteFactory
{
    private const int Size = 28;

    // ====================== EL ANCLA SON LOS PIES ======================
    //
    // Estaba en el centro del dibujo (0.5, 0.5), y con un bicho de casi dos
    // losas de alto eso dejaba el `transform` a la altura del pecho: los pies
    // sobresalian hacia abajo, media losa mas alla de la celda que el juego
    // considera que esta pisando. Por eso se lo veia caminando sobre huecos
    // — el chequeo miraba su celda, que estaba bien, mientras los pies
    // dibujados estaban en el agujero de al lado.
    //
    // Con el ancla abajo, la celda del `transform` ES la celda de los pies y
    // lo que se ve coincide con lo que el juego cree. Es lo mismo que hacen
    // los sprites altos de cualquier juego cenital.
    //
    // No va en 0 exacto: el dibujo deja un par de pixeles de aire bajo las
    // botas, y anclando al borde del lienzo el bicho quedaria flotando esos
    // dos pixeles.
    private static readonly Vector2 FeetPivot = new Vector2(0.5f, 0.07f);
    private const int FrameCount = 4;

    // Las bandas de filas, de abajo hacia arriba.
    private const int Leg0 = 3;
    private const int Leg1 = 7;
    private const int Pelvis = 8;
    private const int Rib0 = 10;
    private const int Rib1 = 15;
    private const int Shoulder = 16;
    private const int Skull0 = 18;
    private const int Skull1 = 22;

    private static readonly Color Bone = new Color(0.88f, 0.87f, 0.80f);
    private static readonly Color BoneShade = new Color(0.70f, 0.69f, 0.62f);
    private static readonly Color BoneDeep = new Color(0.50f, 0.49f, 0.44f);
    private static readonly Color Socket = new Color(0.07f, 0.07f, 0.10f);
    /// <summary>El brillo de las cuencas: el rojo de `EnemyEyeColor`.
    ///
    /// Era turquesa. Lo que hace calavera al craneo es que las cuencas
    /// ESTEN ENCENDIDAS, no de que color: encendidas del rojo de los
    /// demas enemigos se lee igual de craneo y ademas se lee como de los
    /// mismos. La cuenca oscura de atras (`Socket`) no cambia, que es lo
    /// que les da el hueco.</summary>
    private static readonly Color SocketGlow = EnemyEyeColor.Red;
    private static readonly Color Cloth = new Color(0.30f, 0.20f, 0.36f);
    private static readonly Color OutlineColor = new Color(0f, 0f, 0f, 1f);

    private static Sprite[] horizontalFrames;
    private static Sprite[] verticalFrames;
    private static Sprite deathSprite;

    public static Sprite[] HorizontalFrames =>
        horizontalFrames ?? (horizontalFrames = BuildFrameSet(false));

    public static Sprite[] VerticalFrames =>
        verticalFrames ?? (verticalFrames = BuildFrameSet(true));

    public static Sprite DeathSprite =>
        deathSprite != null ? deathSprite : (deathSprite = BuildDeathFrame());

    /// <summary>El cráneo solo, para los íconos y el aviso de la invocación.</summary>
    public static Sprite Still => VerticalFrames[0];

    private static Sprite skull;

    /// <summary>Solo el craneo, suelto y flotando.
    ///
    /// Lo usa la rafaga de calaveras (`Skeleton.SkullVolley`). Se dibuja aca
    /// y no se recorta del esqueleto entero: el craneo del cuerpo vive a 18
    /// pixeles de altura en una textura de 28 con el pivote en los pies, asi
    /// que reusar ese sprite daria una calavera con 18 pixeles de aire debajo
    /// y un pivote que no es el suyo — la onda lateral la haria girar
    /// alrededor de un punto que esta fuera del dibujo.
    ///
    /// Es el MISMO craneo: las mismas lineas, los mismos colores y las mismas
    /// dos cuencas encendidas que el frente del esqueleto, en una textura
    /// chica con el pivote en el medio.</summary>
    public static Sprite SkullSprite
    {
        get
        {
            if (skull != null) return skull;

            const int side = 9;

            Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(side);
            int cx = side / 2;

            // La boveda: cinco filas, la de arriba mas angosta. Mismo perfil
            // que `BuildFrame` dibuja sobre el cuerpo.
            for (int y = 2; y <= 6; y++)
            {
                int half = y == 6 ? 1 : 2;
                for (int x = cx - half; x <= cx + half; x++)
                    ProceduralSpriteUtils.SetPixelSafe(tex, side, x, y, Bone);
            }

            // La mandibula, mas oscura y mas angosta.
            for (int x = cx - 1; x <= cx + 1; x++)
                ProceduralSpriteUtils.SetPixelSafe(tex, side, x, 1, BoneShade);

            ProceduralSpriteUtils.SetPixelSafe(tex, side, cx, 1, BoneDeep);

            // Las dos cuencas encendidas, que es lo que la hace una calavera
            // y no una piedra.
            ProceduralSpriteUtils.SetPixelSafe(tex, side, cx - 1, 4, SocketGlow);
            ProceduralSpriteUtils.SetPixelSafe(tex, side, cx + 1, 4, SocketGlow);
            ProceduralSpriteUtils.SetPixelSafe(tex, side, cx, 3, BoneDeep);

            ProceduralSpriteUtils.ApplyOutline(tex, side, OutlineColor);
            tex.Apply();

            skull = Sprite.Create(tex, new Rect(0, 0, side, side),
                new Vector2(0.5f, 0.5f), side);

            return skull;
        }
    }

    private static Sprite[] BuildFrameSet(bool vertical)
    {
        Sprite[] frames = new Sprite[FrameCount];
        for (int i = 0; i < FrameCount; i++) frames[i] = BuildFrame(vertical, i);
        return frames;
    }

    private static Sprite BuildFrame(bool vertical, int frameIndex)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        int cx = Size / 2;

        // ====================== NO CAMINA: FLOTA ======================
        //
        // Tenía ciclo de paso: cuatro cuadros con la tibia doblándose y los
        // brazos subiendo y bajando. Y nunca tuvo sentido — la Calavera va
        // por el aire y por encima de todos los demás enemigos (es más
        // grande y flota), así que mover los pies contradecía lo único que
        // el bicho estaba contando de sí mismo.
        //
        // Ahora está en T: piernas derechas y brazos estirados. Lo que se
        // mueve es EL BICHO ENTERO, a la deriva unos píxeles alrededor de su
        // posición (ver `Skeleton.LateUpdate`), que es como se lee que algo
        // está suspendido en vez de parado.
        //
        // Los cuatro cuadros quedan idénticos. No se borran porque el resto
        // del juego pide `HorizontalFrames[i]` sin preguntar cuántos hay, y
        // porque un solo cuadro obligaría a tocar al animador — el costo de
        // dejarlos es cuatro sprites de 28x28.

        // ---- las piernas, derechas ----
        for (int s = 0; s < 2; s++)
        {
            int sign = s == 0 ? -1 : 1;
            int legX = cx + sign * 2;

            for (int y = Leg0; y <= Leg1; y++)
            {
                ProceduralSpriteUtils.SetPixelSafe(tex, Size, legX, y,
                    y == Leg0 ? Bone : BoneShade);
            }
        }

        // ---- la pelvis ----
        HLine(tex, cx, Pelvis, 2, BoneShade);
        HLine(tex, cx, Pelvis + 1, 1, BoneDeep);

        // ---- la caja torácica, con AIRE entre costilla y costilla ----
        for (int y = Rib0; y <= Rib1; y++)
        {
            // La columna es lo único continuo.
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx, y, BoneDeep);

            if ((y - Rib0) % 2 != 0) continue;

            int half = y < Rib1 - 1 ? 3 : 2;
            for (int x = cx - half; x <= cx + half; x++)
            {
                if (x == cx) continue;

                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y,
                    Mathf.Abs(x - cx) == 1 ? Bone : BoneShade);
            }
        }

        // ---- el jirón de tela, colgando de un hombro ----
        for (int y = Rib0 - 1; y < Shoulder; y++)
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx - 4, y, Cloth);

        // ---- clavícula y brazos EN CRUZ ----
        //
        // Antes bajaban en diagonal un píxel por segmento y subían con el
        // paso. Rectos y a la misma altura del hombro, la silueta se lee de
        // una: una T es reconocible aunque el bicho mida veintiocho píxeles y
        // esté pasando por detrás de otra cosa.
        HLine(tex, cx, Shoulder, 3, Bone);
        for (int k = 0; k < 3; k++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx - 4 - k, Shoulder, BoneShade);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx + 4 + k, Shoulder, BoneShade);
        }

        // Las manos, un pixel más abajo en la punta: sin ellas los brazos
        // terminan en nada y parecen dos rayas, no dos brazos.
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx - 6, Shoulder - 1, Bone);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx + 6, Shoulder - 1, Bone);

        // ---- el cráneo ----
        for (int y = Skull0; y <= Skull1; y++)
            HLine(tex, cx, y, y < Skull1 ? 2 : 1, Bone);

        HLine(tex, cx, Skull0 - 1, 1, BoneShade);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx, Skull0 - 1, BoneDeep);

        if (vertical)
        {
            // De frente: las dos cuencas.
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx - 1, Skull0 + 2, SocketGlow);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx + 1, Skull0 + 2, SocketGlow);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx, Skull0 + 1, BoneDeep);
        }
        else
        {
            // De perfil se ve UNA sola cuenca, y la nariz se corre al lado
            // hacia el que mira.
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx - 1, Skull0 + 2, SocketGlow);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx - 2, Skull0 + 1, BoneDeep);
        }

        ProceduralSpriteUtils.ApplyOutline(tex, Size, OutlineColor);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size), FeetPivot, Size);
    }

    /// <summary>La muerte: el cráneo de costado y las costillas desparramadas.
    /// A 28 píxeles una pila "realista" es confeti, así que el montón se
    /// cuenta con DOS formas reconocibles y nada más.</summary>
    private static Sprite BuildDeathFrame()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        int cx = Size / 2;

        for (int y = 4; y < 8; y++)
            HLine(tex, cx - 3, y, y < 7 ? 2 : 1, Bone);

        ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx - 4, 6, Socket);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx - 2, 6, Socket);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx - 3, 4, BoneDeep);

        for (int k = 0; k < 3; k++)
            HLine(tex, cx + 2 + k, 4 + (k % 2), 1, BoneShade);

        HLine(tex, cx + 3, 3, 3, BoneDeep);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, OutlineColor);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size), FeetPivot, Size);
    }

    private static void HLine(Texture2D tex, int cx, int y, int half, Color color)
    {
        for (int x = cx - half; x <= cx + half; x++)
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y, color);
    }
}
