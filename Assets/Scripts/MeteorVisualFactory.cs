using UnityEngine;

/// <summary>
/// El arte de los meteoritos, compartido entre la habilidad del JUGADOR
/// (`MeteorRainAbility`) y el ataque de las GRIETAS (`MeteorStormAttack`).
///
/// Vive en su propio archivo justamente porque los dos lados tienen que verse
/// IGUAL: el pedido fue que el meteorito enemigo use el mismo efecto que el
/// del jugador, incluido el aviso de dónde va a caer. Si cada uno generara su
/// propia textura, el día que se retoque una el otro quedaría distinto sin que
/// nadie se dé cuenta — y la gracia del ataque es justamente el reconocimiento:
/// "esto es lo mismo que yo tiro, pero ahora me lo tiran a mí".
///
/// Las dos piezas estaban antes como métodos privados dentro de
/// `MeteorRainAbility`; se movieron acá tal cual, sin cambiarles un pixel.
/// </summary>
public static class MeteorVisualFactory
{
    private static Sprite ring;
    private static Sprite rock;

    /// <summary>El anillo del aviso de impacto — se dibuja en el piso y
    /// parpadea cada vez más rápido mientras el meteorito se acerca.</summary>
    public static Sprite Ring => ring != null ? ring : (ring = BuildRing());

    /// <summary>La roca ardiendo: núcleo amarillo, borde rojo oscuro, con un
    /// ruido chico para que no se vea un círculo perfecto.</summary>
    public static Sprite Rock => rock != null ? rock : (rock = BuildRock());

    /// <summary>Cuanto mide el aro, en unidades de mundo, dibujado a escala 1.
    ///
    /// EXISTE PARA QUE LA ADVERTENCIA NO MIENTA. Quien dibuja el aviso de un
    /// meteorito necesita escalarlo hasta que su borde coincida EXACTAMENTE
    /// con el radio que va a hacer daño, y para eso tiene que saber cuanto
    /// mide el dibujo. Calcularlo a ojo del otro lado fue justamente el bug
    /// (ver `AbilityBookMeteors`): el aro se cerraba a 0.61 y el golpe
    /// alcanzaba 1.1.
    ///
    /// Sale de los MISMOS numeros con los que se dibuja, un poco mas abajo,
    /// asi que no se pueden separar: el borde exterior esta a `size/2 - 2`
    /// pixeles del centro, y el sprite se crea a `size` pixeles por unidad.
    /// </summary>
    public static float RingUnitRadius => (RingSize / 2f - 2f) / RingSize;

    private const int RingSize = 64;

    private static Sprite BuildRing()
    {
        const int size = RingSize;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float outerRadius = size / 2f - 2f;
        float innerRadius = outerRadius - 6f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                float alpha = (dist <= outerRadius && dist >= innerRadius) ? 1f : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private static Sprite BuildRock()
    {
        const int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float maxDist = size / 2f - 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                Color c;
                if (dist > maxDist)
                {
                    c = new Color(0f, 0f, 0f, 0f);
                }
                else
                {
                    float t = dist / maxDist;
                    float noise = Mathf.PerlinNoise(x * 0.4f, y * 0.4f) * 0.15f;
                    Color hot = new Color(1f, 0.85f, 0.35f);
                    Color cold = new Color(0.5f, 0.12f, 0.04f);
                    c = Color.Lerp(hot, cold, Mathf.Clamp01(t + noise));
                }
                tex.SetPixel(x, y, c);
            }
        }

        tex.filterMode = FilterMode.Point;
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
