using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El estallido de la campana: campanitas doradas saliendo del botón en todas
/// direcciones cuando se adelanta la ronda.
///
/// ====================== LA IDEA ES EL SONIDO, NO EL CONFETI ======================
///
/// Lo que se pidió no es "unas partículas": es el sonido saliendo de la
/// campana. De ahí sale cada decisión del dibujo, y por eso ninguna es
/// decorativa:
///
/// - EN LINEA RECTA Y RAPIDO, 360 grados. El sonido no cae ni se arquea: se
///   va derecho para todos lados a la vez. Sin gravedad y sin rozamiento.
/// - ONDULANDO SOBRE ESA RECTA. Una recta sola se lee como una chispa. La
///   onda perpendicular al avance es lo que la convierte en una onda de
///   sonido viajando — es el mismo dibujo con el que se representa el sonido
///   en cualquier lado.
/// - GIRANDO. Cada campanita rota mientras vuela, que es lo que hace que la
///   silueta se lea como una campana y no como una mancha.
/// - SEMITRANSPARENTES. El estallido pasa por encima del HUD y de la pelea;
///   opacas, taparían justo lo que el jugador acaba de destapar al cerrar la
///   ventana.
///
/// ====================== POR QUE NO ES `ArcaneAura.RingBurstUi` ======================
///
/// Ese era el candidato obvio —ya existía, ya estallaba en 360— y NO SIRVE,
/// aunque reciba un `tint`: su `Update` repinta cada partícula con
/// `Color.Lerp(Spark, Glow, t)`, los dos morados fijos de la magia. El color
/// que se le pasa se pisa al primer cuadro, así que una campana dorada salía
/// violeta.
///
/// Hacerle sitio al oro, al sprite propio, al giro y a la onda habría
/// convertido un aura mágica concreta en un sistema de partículas de
/// propósito general, que es precisamente el tipo de cosa que después nadie
/// entiende. Son dos efectos distintos con dos intenciones distintas.
///
/// ====================== VIVE EN TIEMPO SIN ESCALAR ======================
///
/// Igual que `ArcaneAura`: el estallido puede seguir corriendo mientras algo
/// frena el juego, y un estallido congelado sobre un panel vivo se ve roto.
/// </summary>
public class BellBurst : MonoBehaviour
{
    /// <summary>Cuántas campanitas. Suficientes para que se lea como una
    /// explosión y no como una ráfaga, sin convertir el HUD en una pared de
    /// oro.</summary>
    private const int Count = 26;

    private const float Lifetime = 0.85f;

    /// <summary>Píxeles por segundo. ALTO a propósito: el pedido dice "a mucha
    /// velocidad", y es lo que separa un sonido de un confeti.</summary>
    private const float Speed = 620f;

    /// <summary>La onda transversal: cuánto se aparta de su propia recta, y
    /// cuántas veces por segundo.</summary>
    private const float WaveAmplitude = 9f;
    private const float WaveFrequency = 13f;

    private const float SpinDegreesPerSecond = 540f;

    private static readonly Color Gold = new Color(1f, 0.84f, 0.38f, 0.72f);

    private class Chime
    {
        public RectTransform Node;
        public Image Art;
        public Vector2 Direction;
        public Vector2 Normal;
        public float Speed;
        public float Spin;
        public float WavePhase;
        public float Size;
        public float Age;
    }

    private readonly List<Chime> chimes = new List<Chime>();

    /// <summary>Suelta el estallido centrado en `from`, colgado del Canvas que
    /// esté más arriba.
    ///
    /// SE CUELGA DEL CANVAS Y NO DEL BOTON a propósito: el botón se apaga en
    /// el mismo instante en que se toca —la ventana se va— y las campanitas
    /// tienen que seguir su animación igual. Colgadas del botón se habrían
    /// apagado con él.</summary>
    public static void Play(RectTransform from)
    {
        if (from == null) return;

        Canvas canvas = from.GetComponentInParent<Canvas>();
        if (canvas == null) return;

        GameObject host = new GameObject("EstallidoDeCampana", typeof(RectTransform));
        host.transform.SetParent(canvas.transform, false);

        RectTransform hostRect = (RectTransform)host.transform;
        hostRect.anchorMin = hostRect.anchorMax = new Vector2(0.5f, 0.5f);
        hostRect.pivot = new Vector2(0.5f, 0.5f);

        // La posición del botón, llevada al espacio del Canvas: el botón vive
        // anclado a su panel y el estallido al Canvas, así que sin esto
        // saldría del lugar equivocado.
        Vector3 world = from.TransformPoint(Vector3.zero);
        hostRect.position = world;

        host.transform.SetAsLastSibling();

        host.AddComponent<BellBurst>().Emit();
    }

    private void Emit()
    {
        Sprite bell = BellSpriteFactory.Icon;

        for (int i = 0; i < Count; i++)
        {
            // Repartidas parejo con un desvío chico: perfectamente regulares
            // se leen como un engranaje, no como una explosión.
            float angle = (i / (float)Count) * Mathf.PI * 2f
                + Random.Range(-0.12f, 0.12f);

            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            Chime chime = new Chime
            {
                Direction = direction,

                // La onda va PERPENDICULAR al avance. Calculada una vez acá y
                // guardada: girar el vector cada cuadro para todas sería la
                // misma cuenta repetida mil veces por segundo.
                Normal = new Vector2(-direction.y, direction.x),

                Speed = Speed * Random.Range(0.8f, 1.2f),
                Spin = SpinDegreesPerSecond * (Random.value < 0.5f ? -1f : 1f),
                WavePhase = Random.Range(0f, Mathf.PI * 2f),
                Size = Random.Range(9f, 16f),
            };

            GameObject obj = new GameObject("Campanita",
                typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(transform, false);

            chime.Node = (RectTransform)obj.transform;
            chime.Node.anchorMin = chime.Node.anchorMax = new Vector2(0.5f, 0.5f);
            chime.Node.pivot = new Vector2(0.5f, 0.5f);
            chime.Node.sizeDelta = new Vector2(chime.Size, chime.Size);
            chime.Node.anchoredPosition = Vector2.zero;

            chime.Art = obj.GetComponent<Image>();
            chime.Art.sprite = bell;
            chime.Art.color = Gold;
            chime.Art.raycastTarget = false;

            chimes.Add(chime);
        }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        for (int i = chimes.Count - 1; i >= 0; i--)
        {
            Chime chime = chimes[i];
            chime.Age += dt;

            if (chime.Age >= Lifetime || chime.Node == null)
            {
                if (chime.Node != null) Destroy(chime.Node.gameObject);
                chimes.RemoveAt(i);
                continue;
            }

            float t = chime.Age / Lifetime;

            // ---- la recta, y la onda encima de la recta ----
            //
            // La posición se calcula desde cero cada cuadro en vez de ir
            // sumando: la onda es una función del tiempo, y acumulando
            // desplazamientos el error se iría sumando hasta deformarla.
            float travelled = chime.Speed * chime.Age;
            float wave = Mathf.Sin(chime.Age * WaveFrequency + chime.WavePhase)
                * WaveAmplitude;

            chime.Node.anchoredPosition =
                chime.Direction * travelled + chime.Normal * wave;

            chime.Node.localRotation =
                Quaternion.Euler(0f, 0f, chime.Spin * chime.Age);

            // Se apaga y se achica a la vez, como el resto de las partículas
            // del juego: solo apagándose quedaría una silueta que desaparece.
            Color tint = Gold;
            tint.a = Gold.a * (1f - t * t);

            chime.Art.color = tint;
            chime.Node.sizeDelta =
                Vector2.one * (chime.Size * Mathf.Lerp(1f, 0.45f, t));
        }

        if (chimes.Count == 0) Destroy(gameObject);
    }
}
