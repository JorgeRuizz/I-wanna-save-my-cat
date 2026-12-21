using UnityEngine;

/// <summary>
/// El corazón de las bendiciones, dibujado por código.
///
/// ====================== POR QUÉ UN CORAZÓN Y NO OTRA COSA ======================
///
/// Pedido: "en las cartas de bendición quiero que el color predominante sea el
/// rosa o colores de amor".
///
/// La carta ya dice de qué habilidad se trata cuando premia una habilidad —usa
/// su propio dibujo, el mismo de la tienda y el HUD—, así que este corazón
/// sale sólo cuando lo premiado es una stat, que no tiene dibujo propio. Es el
/// único símbolo que no necesita leerse: a 24 píxeles y en rosa ya dijo todo.
///
/// Y ES EL MISMO ROSA DE LA CURACIÓN del Centro (ver `HealingAreaRing`): la
/// bendición nace de una curación, así que comparte su color en vez de
/// estrenar uno.
/// </summary>
internal static class BlessingIconFactory
{
    /// <summary>El rosa que manda en la carta. Es el de la magia que cura.</summary>
    internal static readonly Color Pink = new Color(0.98f, 0.45f, 0.72f);

    /// <summary>El rosa claro del brillo, y el oscuro del contorno.</summary>
    internal static readonly Color Light = new Color(1f, 0.78f, 0.90f);
    internal static readonly Color Deep = new Color(0.45f, 0.11f, 0.28f);

    private static Sprite heart;

    internal static Sprite Heart => heart ?? (heart = Build());

    /// <summary>12 × 12, la misma rejilla que el resto de los íconos chicos
    /// del juego (ver `ObjectiveIconFactory`).</summary>
    private const int Size = 12;

    private static readonly string[] Art =
    {
        "............",
        "..oo....oo..",
        ".oLLo..oLLo.",
        "oLLppoopppLo",
        "oLppppppppLo",
        "oppppppppppo",
        ".opppppppppo",
        "..oppppppppo",
        "...oppppppo.",
        "....opppo...",
        ".....opo....",
        "......o.....",
    };

    private static Sprite Build()
    {
        Texture2D texture = ProceduralSpriteUtils.NewTransparentTexture(Size);

        for (int y = 0; y < Size; y++)
        {
            string row = Art[Size - 1 - y];

            for (int x = 0; x < Size; x++)
            {
                char pixel = row[x];
                if (pixel == '.') continue;

                texture.SetPixel(x, y, pixel == 'o' ? Deep : pixel == 'L' ? Light : Pink);
            }
        }

        texture.Apply(false, true);

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size),
            new Vector2(0.5f, 0.5f), Size, 0, SpriteMeshType.FullRect);
        sprite.name = "CorazonDeBendicion";

        return sprite;
    }
}
