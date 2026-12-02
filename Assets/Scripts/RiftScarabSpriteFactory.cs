using UnityEngine;

/// <summary>
/// Los escarabajos que salen en grupo de una Grieta. Dos poses alternan las
/// patas y mantienen legible cada bicho dentro de la nube compacta.
///
/// ====================== POR QUÉ SE REDIBUJÓ ======================
///
/// La primera versión se veía "más pixeleada que el resto del juego", y la
/// causa no era la resolución: el escarabajo tiene la misma densidad de
/// píxeles por unidad de mundo que la Rata o la Araña (16 téxeles sobre las
/// ~0.52 unidades que mide en pantalla ≈ 31 por unidad, contra los 32 de
/// ellas). Lo que estaba mal era el DIBUJO.
///
/// Las patas y las antenas eran tríos de píxeles sueltos en diagonal que NO
/// TOCABAN EL CUERPO: puestos a tamaño real no se leían como patas sino como
/// motas de tierra alrededor del bicho, y un píxel suelto se lee como un
/// píxel, no como una parte. Encima el caparazón se salpicaba con un
/// `(x + y) % 5` que sembraba puntitos claros sin forma, y no había contorno
/// de silueta, así que el cuerpo se fundía con el piso oscuro.
///
/// Esta versión usa el mismo idioma que el resto de las fábricas: masas
/// sólidas, un solo brillo, y `ProceduralSpriteUtils.ApplyOutline` al final
/// (ver `SpiderSpriteFactory`, que ya había decidido que "a esta escala ocho
/// puntitos son ruido"). El contorno es además lo que vuelve gruesas las
/// patas finas: rodea cada una y la convierte en un apéndice de tres
/// téxeles de ancho visual en vez de una línea de uno.
///
/// ====================== LO QUE LO HACE UN ESCARABAJO ======================
///
/// Tres rasgos, en orden de importancia, porque a ~30 píxeles de pantalla no
/// entra un cuarto:
///
/// 1. LA COSTURA CENTRAL de dos téxeles que parte los élitros en dos. Es el
///    rasgo que separa un escarabajo de cualquier otro bicho redondo visto
///    desde arriba; sin ella esto sería una tortuga.
/// 2. EL PRONOTO, el escudo entre la cabeza y los élitros, pintado un tono
///    más oscuro. El escalón de color ES la separación: no hace falta una
///    línea.
/// 3. LAS ANTENAS, cortas y abiertas. Se probaron pegadas a la cabeza y
///    quedaban como orejas; separadas una diagonal se leen como antenas.
///
/// ====================== EL TAMAÑO NO CAMBIÓ ======================
///
/// Mismo lienzo de 16 y mismos Pixels Per Unit, así que sigue midiendo una
/// unidad de mundo antes de que `RiftScarab` le aplique su escala al azar.
/// Nada de ese lado se enteró de este cambio, y el `CircleCollider2D` de allá
/// tiene su radio fijo, que no depende del sprite.
/// </summary>
public static class RiftScarabSpriteFactory
{
    private const int Size = 16;

    private static readonly Color Outline = new Color(0.04f, 0.06f, 0.05f);
    private static readonly Color Limb = new Color(0.20f, 0.15f, 0.11f);
    private static readonly Color Shell = new Color(0.26f, 0.43f, 0.20f);
    private static readonly Color ShellLight = new Color(0.52f, 0.68f, 0.29f);
    private static readonly Color ShellShade = new Color(0.13f, 0.22f, 0.13f);
    private static readonly Color Plate = new Color(0.18f, 0.29f, 0.16f);
    /// <summary>El rojo de los enemigos, de `EnemyEyeColor`.
    ///
    /// Eran ambar. Se homologo con los ojos que miran desde el agujero por
    /// donde salen los enemigos: puestos uno al lado del otro parecian
    /// bichos distintos.</summary>
    private static readonly Color Eye = EnemyEyeColor.Red;

    /// <summary>Las filas de los élitros: por cada Y, desde qué X hasta qué X.
    /// Un óvalo alargado —más largo que ancho— con el trasero redondeado.</summary>
    private static readonly int[,] ElytraRows =
    {
        { 9, 5, 10 },
        { 8, 4, 11 },
        { 7, 4, 11 },
        { 6, 4, 11 },
        { 5, 4, 11 },
        { 4, 5, 10 },
        { 3, 5, 10 },
        { 2, 6, 9 },
    };

    /// <summary>Las patas: fila del cuerpo, X del lado izquierdo, X del lado
    /// derecho, y hacia dónde se abre el paso. Las traseras baten al revés
    /// que las otras dos: es lo que hace que el bicho parezca caminar y no
    /// temblar.</summary>
    private static readonly int[,] LegRows =
    {
        { 10, 5, 10, +1 },
        { 7, 4, 11, +1 },
        { 4, 5, 10, -1 },
    };

    private static Sprite[] frames;
    private static Sprite[] horizontalFrames;

    public static Sprite GetFrame(int index)
    {
        if (frames == null) frames = new[] { MakeFrame(false), MakeFrame(true) };
        return frames[index & 1];
    }

    /// <summary>Fotogramas laterales para el escarabajo convertido. Se rotan
    /// los píxeles del sprite, no el Transform del enemigo, así el cuerpo mira
    /// hacia el costado sin que la IA pueda dejarlo inclinado al cambiar de
    /// estado o de objetivo.</summary>
    public static Sprite GetHorizontalFrame(int index)
    {
        if (horizontalFrames == null)
        {
            horizontalFrames = new[]
            {
                RotateFrame(GetFrame(0), "EscarabajoGrieta_Lateral_A"),
                RotateFrame(GetFrame(1), "EscarabajoGrieta_Lateral_B")
            };
        }
        return horizontalFrames[index & 1];
    }

    private static Sprite RotateFrame(Sprite source, string spriteName)
    {
        Texture2D sourceTexture = source.texture;
        int width = sourceTexture.width;
        int height = sourceTexture.height;
        Color32[] sourcePixels = sourceTexture.GetPixels32();
        Color32[] rotatedPixels = new Color32[sourcePixels.Length];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int sourceIndex = y * width + x;
                int rotatedX = height - 1 - y;
                int rotatedY = x;
                rotatedPixels[rotatedY * height + rotatedX] = sourcePixels[sourceIndex];
            }
        }

        Texture2D texture = ProceduralSpriteUtils.NewTransparentTexture(height);
        texture.SetPixels32(rotatedPixels);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.Apply(false, false);

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, height, width),
            new Vector2(0.5f, 0.5f), Size);
        sprite.name = spriteName;
        return sprite;
    }

    private static Sprite MakeFrame(bool alternate)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        // ---- los élitros ----
        for (int i = 0; i < ElytraRows.GetLength(0); i++)
        {
            int y = ElytraRows[i, 0];

            for (int x = ElytraRows[i, 1]; x <= ElytraRows[i, 2]; x++)
            {
                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y, Shell);
            }

            // La costura, encima de la fila que se acaba de pintar.
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 7, y, ShellShade);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 8, y, ShellShade);
        }

        // ---- el pronoto y la cabeza, un tono más oscuros ----
        for (int y = 10; y <= 11; y++)
        {
            for (int x = 5; x <= 10; x++)
            {
                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y, Plate);
            }
        }

        for (int y = 12; y <= 13; y++)
        {
            for (int x = 6; x <= 9; x++)
            {
                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y, Plate);
            }
        }

        // ---- el volumen: un brillo arriba a la izquierda, sombra a la derecha ----
        //
        // UN SOLO BLOQUE de cada cosa, no puntitos repartidos. Es lo único
        // que separa un óvalo plano de algo con panza, y repartido se
        // convierte en la suciedad que tenía antes.
        for (int y = 6; y <= 8; y++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 5, y, ShellLight);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 6, y, ShellLight);
        }

        // El brillo llega hasta el borde, pero COMO BLOQUE: un solo téxel
        // asomando sería exactamente la mota suelta que este rediseño vino a
        // sacar (lo detecta `Tools/sim_escarabajo.py`).
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 4, 6, ShellLight);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 4, 7, ShellLight);

        for (int y = 5; y <= 7; y++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 11, y, ShellShade);
        }

        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 10, 4, ShellShade);

        // ---- los ojos ----
        //
        // Dos, y ámbar. Mismo criterio que la Araña: una mirada es lo que
        // vuelve amenazante a un bulto, y dos puntos alcanzan.
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 6, 12, Eye);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 9, 12, Eye);

        // ---- las antenas ----
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 5, 14, Limb);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 4, 15, Limb);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 10, 14, Limb);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 11, 15, Limb);

        // ---- las seis patas, PEGADAS AL CUERPO ----
        //
        // Cada una arranca en el téxel que toca el borde del cuerpo. Que
        // toquen es todo el arreglo: despegadas eran motas sueltas.
        for (int i = 0; i < LegRows.GetLength(0); i++)
        {
            int y = LegRows[i, 0];
            int left = LegRows[i, 1];
            int right = LegRows[i, 2];
            int step = alternate ? LegRows[i, 3] : -LegRows[i, 3];

            ProceduralSpriteUtils.SetPixelSafe(tex, Size, left - 1, y, Limb);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, left - 2, y + step, Limb);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, right + 1, y, Limb);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, right + 2, y + step, Limb);
        }

        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);

        tex.wrapMode = TextureWrapMode.Clamp;
        tex.name = "EscarabajoGrieta_Pixel";
        tex.Apply(false, false);

        Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, Size, Size),
            new Vector2(0.5f, 0.5f), Size);
        sprite.name = alternate ? "EscarabajoGrieta_PasoB" : "EscarabajoGrieta_PasoA";

        return sprite;
    }
}
