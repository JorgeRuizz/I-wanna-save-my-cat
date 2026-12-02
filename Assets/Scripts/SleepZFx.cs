using UnityEngine;

/// <summary>
/// Las "Z" moradas que suben del suelo cuando la Grieta te marca.
///
/// ====================== POR QUE UNA Z Y NO MAS CHISPAS ======================
///
/// El golpe morado de la Grieta ya suelta chispas (`ArrowFx.Burst`), y esas
/// dicen "te pegaron". Lo que no dicen es QUE te pegaron: el mismo estallido
/// sirve para un flechazo, para un meteorito y para esto.
///
/// La Z es un símbolo, no una partícula. Se lee de una y sin leer: algo te
/// durmió, te aflojó, te maldijo. Y subiendo del PISO en vez de saliendo del
/// cuerpo, cuenta que la cosa viene de abajo — que es de donde salen las
/// Grietas.
///
/// ====================== SE DIBUJAN GIRADAS Y DISTINTAS ======================
///
/// Pedido textual: "en forma de Z giradas de diferente forma y flotando hacia
/// arriba y desapareciendo en el acto". Cada una sale con su propio giro, su
/// tamaño y su deriva lateral — tres Z idénticas subiendo en paralelo se leen
/// como un icono repetido, no como humo.
///
/// ====================== VIVEN SOLAS ======================
///
/// Mismo patrón que `ArrowFxParticle` y que `HudSparkParticle`: cada una
/// anima su propio `Update` y se destruye al terminar. No hay un sistema que
/// las administre porque no hace falta — nacen, suben y se van.
/// </summary>
public class SleepZFx : MonoBehaviour
{
    private const float Lifetime = 0.9f;

    /// <summary>Cuánto sube, en unidades de mundo. Poco: la idea es que se
    /// despegue del piso y se deshaga, no que vuele.</summary>
    private const float RiseDistance = 1.1f;

    /// <summary>Cuánto se va de costado mientras sube. Sin esto, todas suben
    /// en línea recta y se ven como una columna.</summary>
    private const float DriftRange = 0.45f;

    private const float SpinDegrees = 90f;

    private static readonly Color Purple = new Color(0.68f, 0.38f, 1f, 0.95f);

    private static Sprite zSprite;

    private SpriteRenderer art;
    private Vector3 from;
    private Vector3 to;
    private float spinFrom;
    private float spinTo;
    private float size;
    private float age;

    /// <summary>Suelta unas cuantas Z alrededor de `center`, a la altura del
    /// piso.</summary>
    public static void Burst(Vector2 center, int count)
    {
        for (int i = 0; i < count; i++) One(center);
    }

    private static void One(Vector2 center)
    {
        GameObject obj = new GameObject("ZDeMaldicion");

        // ARRANCAN EN EL PISO, no en el pecho: el golpe ya pinta chispas a la
        // altura del cuerpo, y lo que esto agrega es que algo sube DESDE
        // ABAJO. Medio tile para abajo es donde se apoyan los pies.
        Vector2 ground = center + new Vector2(Random.Range(-0.5f, 0.5f), -0.5f);
        obj.transform.position = ground;

        SleepZFx z = obj.AddComponent<SleepZFx>();

        z.art = obj.AddComponent<SpriteRenderer>();
        z.art.sprite = ZSprite;
        z.art.color = Purple;

        // Por encima del suelo pero por debajo de lo que camina: es un efecto
        // que acompaña, no algo que haya que esquivar.
        z.art.sortingOrder = GroundDepth.GroundOrder + 2;

        z.from = ground;
        z.to = ground + new Vector2(Random.Range(-DriftRange, DriftRange),
            RiseDistance * Random.Range(0.75f, 1.25f));

        // Cada una con su giro, de salida y de llegada: así ninguna repite la
        // trayectoria de otra.
        z.spinFrom = Random.Range(-SpinDegrees, SpinDegrees);
        z.spinTo = z.spinFrom + Random.Range(-SpinDegrees, SpinDegrees);

        z.size = Random.Range(0.55f, 1f);
        obj.transform.localScale = Vector3.one * z.size;
    }

    private void Update()
    {
        age += Time.deltaTime;

        float t = age / Lifetime;

        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        // Sube rápido y se va frenando: ease-out. Subiendo parejo se ve como
        // un ascensor.
        float eased = 1f - (1f - t) * (1f - t);

        transform.position = Vector3.Lerp(from, to, eased);
        transform.localRotation = Quaternion.Euler(0f, 0f,
            Mathf.Lerp(spinFrom, spinTo, t));

        // "Desapareciendo en el acto": se apaga en el último tercio, no desde
        // el principio. Una Z que arranca ya transparente nunca se llega a
        // leer como una Z.
        Color tint = Purple;
        tint.a = Purple.a * (1f - Mathf.InverseLerp(0.6f, 1f, t));

        if (art != null) art.color = tint;
    }

    /// <summary>La letra, dibujada a mano en 7x7: tres trazos y listo. A este
    /// tamaño en pantalla cualquier cosa más detallada se vuelve una mancha
    /// (misma lección que el escarabajo).</summary>
    private static Sprite ZSprite
    {
        get
        {
            if (zSprite != null) return zSprite;

            const int size = 7;
            Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size);

            // La barra de arriba, la diagonal y la de abajo.
            for (int x = 1; x < size - 1; x++)
            {
                ProceduralSpriteUtils.SetPixelSafe(tex, size, x, size - 2, Color.white);
                ProceduralSpriteUtils.SetPixelSafe(tex, size, x, 1, Color.white);
            }

            for (int k = 0; k < size - 2; k++)
            {
                ProceduralSpriteUtils.SetPixelSafe(tex, size,
                    size - 2 - k, 1 + k, Color.white);
            }

            ProceduralSpriteUtils.ApplyOutline(tex, size, new Color(0.12f, 0.04f, 0.2f));
            tex.Apply();

            zSprite = Sprite.Create(tex, new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f), 16f);

            return zSprite;
        }
    }
}
