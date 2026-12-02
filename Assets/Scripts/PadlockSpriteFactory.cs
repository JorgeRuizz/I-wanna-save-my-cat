using UnityEngine;

/// <summary>
/// Ícono de candado generado por código — lo usa `LevelExitDoor` para el HUD
/// de candados arriba de la puerta (uno por Grieta, ver `SpawnPointObjective.
/// lockColor`). A diferencia de las *SpriteFactory de enemigos, acá el color
/// lo elige quien llama (cada Grieta tiene el suyo), así que no hay nada fijo
/// para cachear en un solo Sprite estático — cada color pide su propio par
/// candado-cerrado/candado-abierto.
/// </summary>
public static class PadlockSpriteFactory
{
    private const int Size = 16;

    /// <summary>EL AGUJERO DEL ARCO ES EL DIBUJO ENTERO.
    ///
    /// La primera version de este sprite no se leia como un candado y habia que
    /// mirarla de cerca para darse cuenta de por que: las dos patas del gancho
    /// y la barra de arriba se tocaban entre si, asi que el gancho salia como un
    /// rectangulo macizo apoyado sobre otro rectangulo macizo. A 15 pixeles en
    /// el HUD eso es, literalmente, una mancha — que fue como lo describio el
    /// usuario.
    ///
    /// Un candado se reconoce por **el hueco debajo del arco**, no por su
    /// silueta. Y ese hueco tiene que sobrevivir al contorno negro, que se come
    /// un pixel de cada lado: por eso la abertura se dibuja de 5 de alto y 3 de
    /// ancho, para que queden 3 pixeles de aire de verdad despues de
    /// contornear. Lo mismo vale para la cerradura del cuerpo — un ojo de 3x3
    /// con su ranura, no un pixel de otro tono.</summary>
    private static void DrawBody(Texture2D tex, Color body, Color keyhole)
    {
        // Cuerpo: x 2..14, y 1..7.
        ProceduralSpriteUtils.DrawRect(tex, Size, 8, 4, 6, 3, body);

        // La cerradura: el ojo y la ranura que baja.
        ProceduralSpriteUtils.DrawRect(tex, Size, 8, 5, 1, 1, keyhole);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 8, 3, keyhole);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 8, 2, keyhole);
    }

    /// <summary>Candado cerrado — el arco completo, las dos patas tocando el
    /// cuerpo.
    ///
    /// `dim` oscurece el color, que es lo que quiere la puerta de salida: un
    /// candado todavia cerrado es algo pendiente y tiene que verse apagado al
    /// lado de los que ya se abrieron. El HUD de habilidades permanentes pide
    /// lo contrario (`dim: false`) y por eso existe el parametro: ahi el
    /// candado no significa "te falta", significa "esto ya es tuyo", y en oro
    /// apagado esa lectura se pierde.</summary>
    public static Sprite BuildLocked(Color color, bool dim = true)
    {
        Color body = dim ? Darken(color, 0.55f) : color;
        Color shackle = dim ? Darken(color, 0.4f) : Brighten(color, 0.25f);
        Color keyhole = dim ? Darken(color, 0.85f) : Darken(color, 0.7f);

        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        // Las dos patas (x 3..5 y x 11..13, y 7..13) y la barra de arriba
        // (y 12..14). Entre las patas queda la abertura del arco: x 6..10,
        // y 7..11, que es lo unico que hace que esto se lea como un candado.
        ProceduralSpriteUtils.DrawRect(tex, Size, 4, 10, 1, 3, shackle);
        ProceduralSpriteUtils.DrawRect(tex, Size, 12, 10, 1, 3, shackle);
        ProceduralSpriteUtils.DrawRect(tex, Size, 8, 13, 5, 1, shackle);

        DrawBody(tex, body, keyhole);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, new Color(0f, 0f, 0f, 1f));
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
    }

    /// <summary>Candado abierto — el gancho quedó colgando de un solo lado
    /// (la pata derecha ya no toca el cuerpo, hueco visible), color a todo
    /// brillo para que se note de lejos cuál ya está resuelto.</summary>
    public static Sprite BuildUnlocked(Color color)
    {
        Color body = Brighten(color, 0.35f);
        Color shackle = Brighten(color, 0.5f);
        Color keyhole = Darken(color, 0.6f);

        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        // Mismo cuerpo que el cerrado — lo que cambia es ARRIBA, y tiene que
        // ser lo unico que cambie: si cambiaran las dos mitades, el jugador
        // tendria que comparar dos dibujos en vez de mirar una sola cosa.
        //
        // La pata izquierda sigue pegada al cuerpo; la derecha se levanto y
        // quedo colgando sin llegar a tocarlo. Ese hueco entre la punta de la
        // pata derecha y el cuerpo es todo el mensaje.
        ProceduralSpriteUtils.DrawRect(tex, Size, 4, 10, 1, 3, shackle);
        ProceduralSpriteUtils.DrawRect(tex, Size, 6, 13, 3, 1, shackle);
        ProceduralSpriteUtils.DrawRect(tex, Size, 10, 11, 1, 1, shackle);

        DrawBody(tex, body, keyhole);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, new Color(0f, 0f, 0f, 1f));
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
    }

    /// <summary>Llave asentada en el ojo, pero con el arco todavía cerrado.
    /// Es un estado visual propio: la llegada de la llave no gira el candado
    /// hasta que el minijuego asociado también esté vencido.</summary>
    public static Sprite BuildKeyInserted(Color color)
    {
        Color body = Darken(color, 0.45f);
        Color shackle = Darken(color, 0.4f);
        Color insertedKey = Brighten(color, 0.45f);

        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);
        ProceduralSpriteUtils.DrawRect(tex, Size, 4, 10, 1, 3, shackle);
        ProceduralSpriteUtils.DrawRect(tex, Size, 12, 10, 1, 3, shackle);
        ProceduralSpriteUtils.DrawRect(tex, Size, 8, 13, 5, 1, shackle);
        DrawBody(tex, body, Darken(color, 0.85f));

        // La cabeza de la llave queda dentro del ojo y el vástago apunta
        // hacia abajo; el gancho permanece unido, así no se lee como abierto.
        ProceduralSpriteUtils.DrawRect(tex, Size, 8, 5, 1, 1, insertedKey);
        ProceduralSpriteUtils.DrawRect(tex, Size, 8, 3, 0, 1, insertedKey);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, new Color(0f, 0f, 0f, 1f));
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
    }

    private static Color Darken(Color c, float t) => Color.Lerp(c, Color.black, t);
    private static Color Brighten(Color c, float t) => Color.Lerp(c, Color.white, t);
}
