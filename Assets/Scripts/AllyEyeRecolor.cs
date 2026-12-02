using System.Collections.Generic;
using UnityEngine;

/// <summary>Al enemigo que pasa a pelear de tu lado se le apagan los ojos
/// rojos.
///
/// ====================== POR QUE ======================
///
/// El rojo de `EnemyEyeColor` significa "esto viene por vos" — es el mismo de
/// los ojos que miran desde el agujero por donde salen los enemigos. Un bicho
/// convertido por la Flecha de Luz ya no es eso, y dejarle los ojos rojos le
/// hace decir al dibujo lo contrario de lo que pasa.
///
/// El cambio de bando ya se avisaba con el color de la barra de vida
/// (`GoblinAI.ApplyAllyHealthBarColor`). Esto no lo reemplaza: lo acompaña,
/// en el lugar donde el jugador ya mira.
///
/// ====================== POR QUE UN CAMBIAZO DE SPRITE ======================
///
/// Los sprites son COMPARTIDOS: todas las ratas dibujan con los mismos
/// `RatSpriteFactory.Frames`, y los goblins con la misma hoja importada.
/// Repintar la textura convertiría a todas las ratas del mapa, no a la que se
/// convirtió. Y teñir el `SpriteRenderer` tiñe el cuerpo entero, que es justo
/// lo que el pedido de los ojos prohibía.
///
/// Entonces se hace una COPIA de la textura con el rojo cambiado, una sola
/// por textura y guardada, y el aliado dibuja con los sprites gemelos. Sirve
/// igual para los ocho enemigos dibujados por código y para las tres hojas
/// importadas de los goblins, que es lo que hace que no haya ocho arreglos
/// distintos.
///
/// ====================== POR QUE EN LateUpdate ======================
///
/// Quien escribe el sprite cambia según el bicho: los procedurales lo hacen
/// desde `ProceduralSpriteAnimator` y los goblins desde un Animator de Unity.
/// No hay un punto único donde interceptarlo. `LateUpdate` corre después de
/// los dos, así que acá el sprite del cuadro ya está puesto y alcanza con
/// cambiarlo por su gemelo. Cuesta una búsqueda en un diccionario por cuadro
/// y por aliado convertido, que son pocos.
public class AllyEyeRecolor : MonoBehaviour
{
    public static void Ensure(GameObject host)
    {
        if (host == null) return;
        if (host.GetComponent<AllyEyeRecolor>() != null) return;

        host.AddComponent<AllyEyeRecolor>();
    }

    private SpriteRenderer art;

    private void Awake()
    {
        art = GetComponent<SpriteRenderer>();
        if (art == null) art = GetComponentInChildren<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        if (art == null) return;

        Sprite calmado = AllyEyeSprites.For(art.sprite);
        if (calmado != null && calmado != art.sprite) art.sprite = calmado;
    }
}

/// <summary>Los sprites gemelos con los ojos apagados, hechos una sola vez.
///
/// La copia se hace por TEXTURA y no por sprite: una hoja de goblin tiene
/// cuatro cuadros recortados de la misma imagen, así que copiarla una vez
/// alcanza para los cuatro.</summary>
public static class AllyEyeSprites
{
    private static readonly Dictionary<Sprite, Sprite> gemelos =
        new Dictionary<Sprite, Sprite>();

    private static readonly Dictionary<Texture2D, Texture2D> texturas =
        new Dictionary<Texture2D, Texture2D>();

    /// <summary>El gemelo con los ojos apagados, o el mismo sprite si no hay
    /// nada que cambiar. Nunca devuelve null para un sprite válido.</summary>
    public static Sprite For(Sprite hostil)
    {
        if (hostil == null) return null;

        Sprite calmado;
        // Se guarda incluso cuando el gemelo ES el original: así un sprite sin
        // ojos rojos —o una textura que no se puede leer— no se vuelve a
        // intentar todos los cuadros.
        if (gemelos.TryGetValue(hostil, out calmado)) return calmado;

        calmado = Construir(hostil);
        gemelos[hostil] = calmado;

        return calmado;
    }

    private static Sprite Construir(Sprite hostil)
    {
        Texture2D fuente = hostil.texture;
        if (fuente == null) return hostil;

        Texture2D copia;
        if (!texturas.TryGetValue(fuente, out copia))
        {
            copia = Repintar(fuente);
            texturas[fuente] = copia;
        }

        if (copia == null) return hostil;

        Rect r = hostil.rect;

        return Sprite.Create(copia, r,
            new Vector2(hostil.pivot.x / Mathf.Max(1f, r.width),
                hostil.pivot.y / Mathf.Max(1f, r.height)),
            hostil.pixelsPerUnit, 0, SpriteMeshType.FullRect, hostil.border);
    }

    /// <summary>La textura con el rojo de los enemigos cambiado por el oscuro.
    ///
    /// Devuelve null —y quien llama se queda con el original— en los dos casos
    /// en que no hay nada que hacer: si la textura no tiene ni un pixel rojo,
    /// y si no se puede leer. Lo segundo pasa con cualquier imagen importada
    /// sin "Read/Write Enabled"; las hojas de los goblins lo tienen prendido
    /// justamente por esto, y las texturas dibujadas por código son legibles
    /// siempre.</summary>
    private static Texture2D Repintar(Texture2D fuente)
    {
        Color32[] pixeles;
        try
        {
            pixeles = fuente.GetPixels32();
        }
        catch (UnityException)
        {
            return null;
        }

        Color32 rojo = EnemyEyeColor.Red32;
        Color32 apagado = EnemyEyeColor.Tamed32;

        bool alguno = false;
        for (int i = 0; i < pixeles.Length; i++)
        {
            Color32 p = pixeles[i];
            if (p.a == 0 || p.r != rojo.r || p.g != rojo.g || p.b != rojo.b) continue;

            pixeles[i] = new Color32(apagado.r, apagado.g, apagado.b, p.a);
            alguno = true;
        }

        if (!alguno) return null;

        Texture2D copia = new Texture2D(fuente.width, fuente.height,
            TextureFormat.RGBA32, false);
        copia.filterMode = fuente.filterMode;
        copia.wrapMode = fuente.wrapMode;
        copia.SetPixels32(pixeles);
        copia.Apply();

        return copia;
    }
}
