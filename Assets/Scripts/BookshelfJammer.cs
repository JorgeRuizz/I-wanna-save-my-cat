using UnityEngine;

/// <summary>
/// La interferencia del librero sobre la Sombra: cuánto la está "bugueando"
/// en este momento.
///
/// ====================== UN BUG DE MENTIRA, A PROPÓSITO ======================
///
/// Esto NO es un error: es una mecánica que IMITA un error. El archivo de los
/// minijuegos está hecho de magia escrita, y la Sombra es una copia del mago
/// —algo que el librero no sabe leer—. Acercarla al mueble lo hace
/// cortocircuitar: la copia se llena de estática, se corrompe y se apaga.
///
/// QUE TIENE QUE LEERSE COMO BUG Y NO COMO DAÑO es toda la gracia, y de ahí
/// salen las dos decisiones de color:
///
/// - **La estática es BLANCA**, no violeta ni azul. Todo el daño de este
///   juego tiene color; lo blanco sin color es lo que se lee como "el juego
///   se rompió" en vez de "me están pegando".
/// - **Las partículas son CUADRADAS.** Un pixel suelto es la imagen universal
///   de un render corrupto. Las chispas redondas del resto del juego se leen
///   como energía; un cuadradito se lee como un error de dibujo.
///
/// Y SE DESHACE SOLO. Alejarse devuelve todo a la normalidad sin costo, sin
/// cooldown y sin aviso: el jugador tiene que entender que no perdió nada, y
/// la forma de entenderlo es que vuelva exactamente a como estaba.
///
/// ====================== POR QUÉ VIVE EN UN SOLO LADO ======================
///
/// Lo preguntan DOS cosas que no se conocen entre sí: la Sombra (para saber
/// si debe apagarse) y el ícono del HUD (para saber si debe glitchear). Con
/// una cuenta en cada lado, el día que alguien mueva un radio el ícono y el
/// cuerpo dirían cosas distintas — el ícono apagado con la Sombra todavía
/// pegando, o al revés.
/// </summary>
public static class BookshelfJammer
{
    /// <summary>Dónde empieza la interferencia, en celdas. Dentro de este
    /// radio la Sombra deja de atacar y de copiar habilidades.</summary>
    public const float JamRadius = 5f;

    /// <summary>Dónde la interferencia es total: la Sombra desaparece y el
    /// ícono del HUD se corrompe.</summary>
    public const float KillRadius = 3f;

    /// <summary>El blanco de la estática. Ver el comentario de la clase: sin
    /// color a propósito.</summary>
    public static readonly Color Static = new Color(1f, 1f, 1f, 0.95f);

    /// <summary>Cuánta interferencia hay en ese punto: 0 limpio, 1 del todo
    /// corrompido.
    ///
    /// La curva es lineal entre los dos radios y se queda en 1 más adentro.
    /// Lineal y no suavizada porque lo que tiene que comunicar es
    /// "empeora según te acercás", y una curva suave esconde justo el tramo
    /// en que el jugador todavía puede reaccionar.</summary>
    public static float AmountAt(Vector2 position)
    {
        return AmountForDistance(DistanceToNearest(position));
    }

    /// <summary>La curva sola, para un librero concreto.
    ///
    /// Existe aparte porque CADA MUEBLE CHISPEA POR SU PROPIA CERCANIA. Con
    /// `AmountAt` todos usarian la del mas cercano, y un librero al otro lado
    /// del piso se pondria a zumbar porque el jugador se acerco a otro — el
    /// aviso dejaria de senialar cual es el que estorba, que es justo para lo
    /// que esta.</summary>
    public static float AmountForDistance(float distance)
    {
        if (distance >= JamRadius) return 0f;
        if (distance <= KillRadius) return 1f;

        return Mathf.InverseLerp(JamRadius, KillRadius, distance);
    }

    /// <summary>True si en ese punto la Sombra no puede ni existir.</summary>
    public static bool IsFullyJammed(Vector2 position)
    {
        return AmountAt(position) >= 1f;
    }

    /// <summary>A qué distancia está el librero más cercano. Devuelve algo
    /// enorme si no hay ninguno — en un piso sin librero no hay
    /// interferencia, que es lo correcto.</summary>
    public static float DistanceToNearest(Vector2 position)
    {
        float best = float.MaxValue;

        // Se usa la lista que el propio `Bookshelf` ya mantiene en vez de un
        // `FindObjectsOfType` por cuadro: esto lo pregunta la Sombra y el HUD
        // todos los frames.
        System.Collections.Generic.IReadOnlyList<Bookshelf> all = Bookshelf.Active;

        for (int i = 0; i < all.Count; i++)
        {
            Bookshelf shelf = all[i];
            if (shelf == null || !shelf.isActiveAndEnabled) continue;

            float distance = Vector2.Distance(position, shelf.transform.position);
            if (distance < best) best = distance;
        }

        return best;
    }

    /// <summary>Un cuadradito blanco: la partícula de "esto está roto". Se
    /// dibuja una sola vez y la comparten el mundo y el HUD, para que la
    /// corrupción del cuerpo y la del ícono se vean de la misma familia.</summary>
    public static Sprite GlitchPixel()
    {
        if (glitchPixel != null) return glitchPixel;

        const int size = 4;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++) tex.SetPixel(x, y, Color.white);
        }

        tex.Apply();
        glitchPixel = Sprite.Create(tex, new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f), size);

        return glitchPixel;
    }

    private static Sprite glitchPixel;
}
