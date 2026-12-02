using UnityEngine;

/// <summary>
/// El disco que, achatado por la escala de quien lo use, es la sombra
/// ovalada del piso.
///
/// ====================== POR QUE EXISTE ESTE ARCHIVO ======================
///
/// Este mismo generador estaba escrito CUATRO VECES —`GoblinAI`,
/// `CoinPickup`, `ShadowCloneAbility` y `SpawnPointObjective`— y cada copia
/// lleva un comentario diciendo que la duplicación es a propósito "porque
/// cada generador de sprite vive en su propio archivo".
///
/// Lo segundo es cierto y es la convención del proyecto (`BookshelfSpriteFactory`,
/// `RabbitSpriteFactory`, `WebSpriteFactory`...). Lo primero no se sigue de
/// lo segundo: la convención pide UN archivo propio, no cuatro copias
/// repartidas dentro de otros scripts. Al tener que darle sombra a la coneja
/// la alternativa era una quinta copia, así que se hizo el archivo que la
/// convención pedía desde el principio.
///
/// Las cuatro copias viejas siguen donde estaban: migrarlas es mecánico pero
/// toca cuatro archivos que nadie pidió tocar. Lo que importa es que de acá
/// en adelante no haya una quinta.
///
/// ====================== PIXELEADO A PROPOSITO ======================
///
/// Disco blanco SOLIDO, sin degradado ni antialiasing, textura chica y
/// `FilterMode.Point`. El borde sale en escalones queriendo: así se lee como
/// la sombra pixelada del jugador y no como una mancha difusa de render 3D.
///
/// Se tiñe al asignarlo, y quien lo use lo achata a óvalo con una escala no
/// uniforme — por eso el sprite es un círculo y no una elipse.
/// </summary>
public static class GroundShadowSpriteFactory
{
    private const int Size = 16;

    private static Sprite disc;

    public static Sprite Disc
    {
        get
        {
            if (disc != null) return disc;

            Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(Size / 2f, Size / 2f);
            float maxRadius = Size / 2f;

            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);

                    tex.SetPixel(x, y, dist <= maxRadius
                        ? Color.white
                        : new Color(1f, 1f, 1f, 0f));
                }
            }

            tex.filterMode = FilterMode.Point;
            tex.Apply();

            disc = Sprite.Create(tex, new Rect(0f, 0f, Size, Size),
                new Vector2(0.5f, 0.5f), Size);

            return disc;
        }
    }
}
