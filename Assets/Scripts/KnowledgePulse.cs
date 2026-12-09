using UnityEngine;

/// <summary>
/// Los pulsos que van del Centro al jugador mientras el Centro está adentro
/// del libro.
///
/// ====================== EL PEDIDO ======================
///
/// "Pulsos eléctricos del bookshelf también deben aparecer pero desde el
/// centro de energía hacia el player, pero solo cuando el centro de energía
/// está adentro del minijuego. Este pulso debe verse en la preview del
/// gameplay y también si player pausa el minijuego: centro sigue dentro del
/// libro enviando estos pulsos siempre que esté dentro, simbolizando que
/// player absorbe también el conocimiento del minijuego."
///
/// ====================== ES EL MISMO EFECTO DEL LIBRERO ======================
///
/// Mismo color (`BookshelfInfinity.Spark`, el celeste de la corriente), misma
/// forma —un punto sólido de un píxel estirado— y el mismo viaje: nace en un
/// lado, crece mientras cruza, y llega. Lo que cambia es de dónde a dónde.
///
/// El punto de un píxel se vuelve a fabricar acá y no se comparte, que es
/// como lo hace el resto del proyecto: `ArrowFx`, `DeployableTrap`,
/// `EasterRabbit`, `CircuitCodeMiniGame` y el propio `BookshelfInfinity`
/// tienen cada uno el suyo. Una textura de un píxel blanco no es una decisión
/// de diseño que convenga centralizar; el color y el tamaño sí, y esos salen
/// de un solo lado.
///
/// ====================== Y CORRE CON EL RELOJ SIN ESCALAR ======================
///
/// Es la mitad del pedido: "también si player pausa el minijuego". El
/// minijuego pausa el mundo (`GameplayTimeScale`), así que con tiempo normal
/// los pulsos se congelarían justo en el momento en que tienen que seguir
/// contando que el jugador sigue absorbiendo conocimiento.
///
/// Y vive en el MUNDO, no en una interfaz: por eso se ve en la vista previa
/// del gameplay, que es una cámara mirando el mundo.
/// </summary>
public static class KnowledgePulse
{
    /// <summary>Cada cuánto sale un pulso. Un ritmo de latido: lo bastante
    /// seguido para leerse como un flujo y lo bastante espaciado para que se
    /// vea viajar cada uno.</summary>
    public const float IntervalSeconds = 0.7f;

    /// <summary>Cuánto tarda en cruzar. Fijo y no por velocidad: lo que
    /// cuenta es el pulso, y un pulso que tarda más porque el jugador está
    /// lejos se lee igual de bien.</summary>
    private const float TravelSeconds = 0.45f;

    /// <summary>El tamaño del punto. El mismo que la bola del librero
    /// (`BookshelfInfinity.BallSize`), para que se lean como lo mismo.</summary>
    private const float Size = 0.14f;

    /// <summary>Suelta un pulso.</summary>
    public static void Emit(EnergyCenterEffects center, Transform player)
    {
        if (center == null || player == null) return;
        GameObject obj = new GameObject("PulsoDeConocimiento");
        obj.transform.position = center.transform.position;

        SpriteRenderer art = obj.AddComponent<SpriteRenderer>();
        art.sprite = Dot;
        art.color = BookshelfInfinity.Spark;

        // Por encima de la banda del suelo: el pulso pasa POR encima del
        // jugador y del libro, no detrás.
        art.sortingOrder = GroundDepth.GroundOrder - 1;

        KnowledgePulseDot dot = obj.AddComponent<KnowledgePulseDot>();
        dot.Setup(center, player, TravelSeconds, Size);
    }

    private static Sprite dot;

    private static Sprite Dot
    {
        get
        {
            if (dot != null) return dot;

            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white);
            tex.filterMode = FilterMode.Point;
            tex.Apply();

            dot = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f), 1f);

            return dot;
        }
    }
}

/// <summary>Un pulso viajando. Se destruye al llegar.</summary>
public class KnowledgePulseDot : MonoBehaviour
{
    private EnergyCenterEffects center;
    private Transform player;
    private float seconds;
    private float size;
    private float elapsed;

    public void Setup(EnergyCenterEffects source, Transform destination, float travelSeconds,
        float dotSize)
    {
        center = source;
        player = destination;
        seconds = Mathf.Max(0.05f, travelSeconds);
        size = dotSize;

        transform.localScale = Vector3.one * size * 0.6f;
    }

    private void Update()
    {
        // SIN ESCALAR: ver el comentario de `KnowledgePulse`. Es lo que lo
        // hace seguir andando con el minijuego pausado.
        elapsed += Time.unscaledDeltaTime;

        float t = Mathf.Clamp01(elapsed / seconds);

        if (center == null || player == null || !StaticPullAbility.IsConnectedTo(center)
            || !center.TrySampleLassoPath(t, out Vector2 position))
        {
            Destroy(gameObject);
            return;
        }

        transform.position = position;

        // Crece al acercarse: llega cargado, igual que la bola del librero.
        transform.localScale = Vector3.one * (size * (0.6f + 0.4f * t));

        if (t >= 1f) Destroy(gameObject);
    }
}
