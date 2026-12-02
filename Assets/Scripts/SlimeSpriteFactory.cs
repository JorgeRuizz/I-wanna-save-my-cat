using UnityEngine;

/// <summary>
/// El Slime, dibujado por codigo — mismo criterio que el resto de esta familia
/// (`SnakeSpriteFactory`, `RatSpriteFactory`): formas simples sobre una textura
/// transparente y un borde negro de 1px al final con `ProceduralSpriteUtils`.
///
/// ====================== UN SOLO DIBUJO PARA TODAS LAS DIRECCIONES ======================
///
/// Una gota vista desde arriba es simetrica, asi que el mismo juego de cuadros
/// sirve mire hacia donde mire — igual que la Arania y el Vampiro. Lo que
/// cuenta no es hacia donde mira: es que se bambolea.
///
/// ====================== EL TAMANIO NO SE DIBUJA ACA ======================
///
/// Todos los slimes comparten estos sprites y lo que cambia es la escala del
/// transform (ver `Slime.ApplyScaleForHealth`). Es a proposito: un slime de 5
/// de vida y uno de 80 son el MISMO bicho de distinto tamanio, y dibujar dos
/// juegos de sprites para eso seria dos lugares donde el dibujo puede quedar
/// desincronizado. Ademas un slime cambia de tamanio al dividirse, y la escala
/// se puede interpolar — una textura no.
///
/// ====================== EL BAMBOLEO ======================
///
/// Los cuadros no caminan: se aplastan y se estiran conservando mas o menos el
/// area, que es como se mueve algo sin patas. El brillo de arriba a la
/// izquierda se mueve con la deformacion para que se lea como una superficie
/// humeda y no como una mancha.
/// </summary>
public static class SlimeSpriteFactory
{
    private const int Size = 32;
    private const int FrameCount = 4;

    /// <summary>Cuanto se deforma el cuerpo en el ciclo, en pixeles. Lo
    /// suficiente para que se note a tamanio chico sin que parezca que late un
    /// corazon.</summary>
    private const float Squash = 2.2f;

    private static readonly Color BodyColor = new Color(0.33f, 0.78f, 0.45f, 0.85f);
    private static readonly Color CoreColor = new Color(0.22f, 0.6f, 0.34f, 0.9f);
    private static readonly Color ShineColor = new Color(0.78f, 0.98f, 0.82f, 0.95f);
    /// <summary>El rojo de los enemigos, de `EnemyEyeColor`.
    ///
    /// Eran casi negros sobre un cuerpo verde: no se veian. Se homologo con los ojos que miran desde el agujero por
    /// donde salen los enemigos: puestos uno al lado del otro parecian
    /// bichos distintos.</summary>
    private static readonly Color EyeColor = EnemyEyeColor.Red;
    private static readonly Color OutlineColor = new Color(0f, 0.12f, 0.05f, 1f);

    private static Sprite[] frames;
    private static Sprite deathSprite;

    public static Sprite[] Frames => frames ?? (frames = BuildFrames());

    public static Sprite DeathSprite =>
        deathSprite != null ? deathSprite : (deathSprite = BuildDeathFrame());

    private static Sprite[] BuildFrames()
    {
        Sprite[] built = new Sprite[FrameCount];
        for (int i = 0; i < FrameCount; i++) built[i] = BuildFrame(i);
        return built;
    }

    private static Sprite BuildFrame(int frameIndex)
    {
        float phase = frameIndex * (2f * Mathf.PI / FrameCount);

        // Se aplasta y se ensancha a la vez, conservando el area: es lo que
        // separa una gota de un globo que se infla.
        float squash = Squash * Mathf.Sin(phase);

        // Y UN SALTITO, EN CUADRATURA CON EL APLASTE. Sin esto el ciclo tenia
        // cuatro cuadros pero solo DOS dibujos: el seno vale lo mismo en 0 y en
        // pi, asi que el primer y el tercer cuadro salian identicos y el
        // bamboleo se leia como un parpadeo de dos posiciones. Con el coseno
        // —que es cero justo donde el seno es maximo— los cuatro cuadros son
        // distintos y el recorrido se lee como lo que es: se aplasta contra el
        // piso, se estira hacia arriba, cae.
        int bob = Mathf.RoundToInt(1.4f * Mathf.Cos(phase));

        return Build(halfW: 10f + squash, halfH: 8f - squash, awake: true, bob: bob);
    }

    /// <summary>Muerto: desparramado y sin ojos. Un charco, no un cuerpo —
    /// que es lo unico que puede quedar de algo hecho de gelatina.</summary>
    private static Sprite BuildDeathFrame()
    {
        return Build(halfW: 13f, halfH: 4f, awake: false, bob: 0);
    }

    private static Sprite Build(float halfW, float halfH, bool awake, int bob)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        const int cx = Size / 2;
        int cy = Size / 2 - 2 + bob;    // un poco abajo: la gota se apoya en el piso

        // EL CUERPO, UNA CUPULA Y NO UNA ELIPSE. Abajo recta y arriba
        // redondeada: una gota apoyada se aplana contra el suelo, y dibujarla
        // como una elipse entera la hace flotar.
        for (int y = -Mathf.CeilToInt(halfH); y <= Mathf.CeilToInt(halfH); y++)
        {
            // Mitad de abajo recta, mitad de arriba redondeada.
            float t = y <= 0 ? 1f : 1f - (y / halfH) * (y / halfH);
            if (t <= 0f) continue;

            int width = Mathf.RoundToInt(halfW * Mathf.Sqrt(t));

            for (int x = -width; x <= width; x++)
            {
                // EL NUCLEO SIGUE LA FORMA DEL CUERPO, no es un rectangulo.
                // Dibujado como una caja quedaba un bloque oscuro de bordes
                // rectos justo debajo de los ojos, y a tamanio chico eso no se
                // leia como masa interna: se leia como una boca cuadrada, o
                // directamente como un error de dibujo. Siguiendo el contorno
                // —mas angosto donde el cuerpo es mas angosto— se lee como lo
                // que es, algo denso que se ve a traves de la gelatina.
                int coreWidth = Mathf.RoundToInt(width * 0.62f);
                int coreFloor = -Mathf.RoundToInt(halfH * 0.85f);
                int coreCeil = -Mathf.RoundToInt(halfH * 0.1f);

                bool core = Mathf.Abs(x) <= coreWidth && y <= coreCeil && y >= coreFloor;

                ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx + x, cy + y,
                    core ? CoreColor : BodyColor);
            }
        }

        // EL BRILLO, arriba a la izquierda, siguiendo la deformacion del
        // cuerpo. Es lo unico que dice "mojado".
        int shineX = cx - Mathf.RoundToInt(halfW * 0.38f);
        int shineY = cy + Mathf.RoundToInt(halfH * 0.45f);

        ProceduralSpriteUtils.DrawRect(tex, Size, shineX, shineY, 2, 1, ShineColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, shineX + 3, shineY + 1, ShineColor);

        if (awake)
        {
            // Los ojos. Separados en proporcion al ancho para que no se junten
            // cuando el cuerpo se aplasta — el mismo error que ya se habia
            // cometido con los ojos de la grieta.
            int eyeGap = Mathf.Max(2, Mathf.RoundToInt(halfW * 0.33f));

            foreach (int side in new[] { -1, 1 })
            {
                ProceduralSpriteUtils.DrawRect(tex, Size,
                    cx + side * eyeGap, cy + Mathf.RoundToInt(halfH * 0.1f), 1, 1, EyeColor);
            }
        }

        ProceduralSpriteUtils.ApplyOutline(tex, Size, OutlineColor);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 32);
    }
}
