using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// El sello mágico sobre la jaula del gato: runas violetas, un velo oscuro, y las
/// "Z" del gato dormido.
///
/// QUE TIENE QUE CONTAR ESTA IMAGEN. Que el gato no sale solo. Una jaula de
/// barrotes cuenta otra cosa —"está encerrado"— y eso invita a preguntarse por
/// qué no fuerza la reja. Con el sello, la respuesta está a la vista: no es la
/// reja lo que lo retiene, es el hechizo. Y por eso el gato duerme: no está
/// esperando, está hipnotizado.
///
/// TRES CAPAS, CADA UNA CON SU RITMO, y los ritmos no coinciden:
///
///  - LAS RUNAS laten lento, cada una por su cuenta. Una inscripción que
///    parpadea toda junta es un cartel de neón; desfasadas, se leen como algo
///    que se mantiene encendido con esfuerzo.
///  - EL VELO OSCURO respira todavía más lento, y apenas se nota. Es lo que
///    hace que el aire alrededor de la jaula "pese" sin que haya nada nuevo
///    que mirar.
///  - LAS "Z" suben y se apagan, una cada tanto. Son lo único que se mueve en
///    línea recta, así que son lo primero que el ojo encuentra — y lo que
///    tiene que encontrar es el gato dormido.
///
/// LO QUE NO HACE, A PROPOSITO. No agrega más chispas: la jaula ya crepita (ver
/// `TrappedCat.AnimateCageElectricity`) y sumarle otra fuente de partículas
/// convertiría el sello en una mancha brillante. Todo lo de acá es tenue y
/// lento; lo rápido y chispeante ya estaba.
/// </summary>
[DisallowMultipleComponent]
public class CageSeal : MonoBehaviour
{
    /// <summary>Cuántas runas rodean la jaula.
    ///
    /// Cuatro, una por lado. Con más se vuelven un borde decorativo y la jaula
    /// deja de leerse como una jaula; con menos, parecen un adorno suelto en
    /// vez de un cerco.</summary>
    private const int RuneCount = 8;
    private const float RuneScale = 0.72f;

    private static readonly Color RuneColor = new Color(0.76f, 0.43f, 1f);
    private static readonly Color VeilColor = new Color(0.22f, 0.04f, 0.42f, 0.38f);
    private static readonly Color ZColor = new Color(0.72f, 0.85f, 1f);

    /// <summary>Cada cuánto sale una "Z", y cuánto tarda en subir y apagarse.
    ///
    /// Espaciadas: un gato dormido no ronca sin parar, y una "Z" cada pocos
    /// segundos se lee como respiración. Seguidas se leerían como un contador.
    /// </summary>
    private static readonly Vector2 ZInterval = new Vector2(1.5f, 2.8f);
    private const float ZLifetime = 1.9f;
    private const float ZRise = 0.75f;

    private class Rune
    {
        public SpriteRenderer renderer;
        public float cycle;
        public float phase;
    }

    private readonly List<Rune> runes = new List<Rune>();
    private readonly List<SpriteRenderer> sleepZs = new List<SpriteRenderer>();
    private readonly List<float> zAges = new List<float>();

    private SpriteRenderer veil;
    private float zTimer;
    private int baseOrder;
    private System.Random runeRandom;

    /// <summary>Lo arma sobre la jaula. `order` es el del dibujo de los
    /// barrotes: las runas van justo encima para verse grabadas EN la reja, y
    /// el velo justo debajo para verse detrás de ella.</summary>
    public static CageSeal Create(Transform cage, int order)
    {
        if (cage == null) return null;

        CageSeal seal = cage.gameObject.AddComponent<CageSeal>();
        seal.baseOrder = order;
        seal.runeRandom = new System.Random(Mathf.Abs(cage.GetInstanceID()));
        seal.Build();

        return seal;
    }

    private void Build()
    {
        BuildVeil();

        for (int i = 0; i < RuneCount; i++)
        {
            runes.Add(BuildRune(i));
        }

        zTimer = Random.Range(ZInterval.x, ZInterval.y);
    }

    private void BuildVeil()
    {
        GameObject obj = new GameObject("VeloOscuro");
        obj.transform.SetParent(transform, false);
        obj.transform.localScale = new Vector3(1.25f, 2.2f, 1f);

        veil = obj.AddComponent<SpriteRenderer>();
        veil.sprite = GlowSpriteFactory.Halo;
        veil.color = VeilColor;

        // DETRAS de los barrotes: el velo es el aire alrededor de la jaula, no
        // algo pegado encima. Delante taparía la reja y el gato.
        veil.sortingOrder = baseOrder - 1;
    }

    private Rune BuildRune(int index)
    {
        GameObject obj = new GameObject("Runa" + index);
        obj.transform.SetParent(transform, false);

        // Las inscripciones recorren los barrotes de arriba abajo. Cada jaula
        // elige glifos y giros propios para que parezcan letras de un hechizo,
        // no un marco decorativo idéntico en todas las salas.
        int row = index / 2;
        float x = (index & 1) == 0 ? -0.37f : 0.37f;
        float y = -0.7f + row * 0.46f;
        float angle = runeRandom != null ? runeRandom.Next(-35, 36) : 0f;

        obj.transform.localPosition = new Vector3(x, y, 0f);
        obj.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        obj.transform.localScale = Vector3.one * RuneScale;

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();

        // Cada lado con un glifo distinto: repetir el mismo cuatro veces
        // convertiría la inscripción en un patrón.
        int glyph = runeRandom != null ? runeRandom.Next(SealSpriteFactory.RuneCount) : index;
        renderer.sprite = SealSpriteFactory.Rune(glyph);
        renderer.color = RuneColor;

        // Encima de los barrotes: las runas están grabadas EN la reja.
        renderer.sortingOrder = baseOrder + 1;

        return new Rune
        {
            renderer = renderer,

            // Ciclos que no son múltiplos entre sí, para que las cuatro nunca
            // caigan en el mismo compás.
            cycle = Random.Range(1.7f, 3.1f),
            phase = Random.Range(0f, 1f),
        };
    }

    /// <summary>Rompe el sello: apaga todo y se quita de encima.
    ///
    /// SE DESTRUYEN LOS DIBUJOS, no se esconden. El gato liberado sigue siendo
    /// este mismo objeto —vuela al lado del jugador y pelea— asi que cualquier
    /// cosa que quede colgando lo acompania el resto de la partida.
    ///
    /// Y con un estallido violeta: el hechizo no se apaga, se QUIEBRA. Que se
    /// desvaneciera de a poco contaria que se agoto solo, cuando lo que paso es
    /// que el jugador lo rompio a golpes.</summary>
    public void Dismiss()
    {
        ArrowFx.Burst(transform.position, 22, RuneColor, 0.16f, 0.55f, 0.6f);

        for (int i = 0; i < runes.Count; i++)
        {
            if (runes[i].renderer != null) Destroy(runes[i].renderer.gameObject);
        }

        runes.Clear();

        for (int i = 0; i < sleepZs.Count; i++)
        {
            if (sleepZs[i] != null) Destroy(sleepZs[i].gameObject);
        }

        sleepZs.Clear();
        zAges.Clear();

        if (veil != null) Destroy(veil.gameObject);

        Destroy(this);
    }

    private void Update()
    {
        float time = Time.time;

        for (int i = 0; i < runes.Count; i++)
        {
            Rune rune = runes[i];
            if (rune.renderer == null) continue;

            float t = Mathf.Repeat(time / rune.cycle + rune.phase, 1f);

            Color c = RuneColor;

            // Nunca se apaga del todo: una runa que desaparece se lee como que
            // el sello falla. Late entre "encendida" y "muy encendida".
            c.a = Mathf.Lerp(0.45f, 1f, Mathf.Sin(t * Mathf.PI * 2f) * 0.5f + 0.5f);
            rune.renderer.color = c;
        }

        if (veil != null)
        {
            Color v = VeilColor;
            v.a = VeilColor.a * (0.7f + Mathf.Sin(time * 0.8f) * 0.3f);
            veil.color = v;
        }

        UpdateSleepZs();
    }

    private void UpdateSleepZs()
    {
        zTimer -= Time.deltaTime;

        if (zTimer <= 0f)
        {
            zTimer = Random.Range(ZInterval.x, ZInterval.y);
            SpawnZ();
        }

        for (int i = sleepZs.Count - 1; i >= 0; i--)
        {
            SpriteRenderer z = sleepZs[i];

            if (z == null)
            {
                sleepZs.RemoveAt(i);
                zAges.RemoveAt(i);
                continue;
            }

            zAges[i] += Time.deltaTime;

            float t = zAges[i] / ZLifetime;

            if (t >= 1f)
            {
                Destroy(z.gameObject);
                sleepZs.RemoveAt(i);
                zAges.RemoveAt(i);
                continue;
            }

            // Sube frenando y se va de lado: una "Z" que sube recta se ve como
            // una barra de carga. El bamboleo la vuelve algo que flota.
            float rise = Mathf.Sqrt(t) * ZRise;
            float sway = Mathf.Sin(t * 5f) * 0.09f;

            z.transform.localPosition = new Vector3(0.18f + sway, 0.3f + rise, 0f);
            z.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.1f, t);

            Color c = ZColor;

            // Aparece rápido y se apaga lento: así se nota cuándo salió sin que
            // el final corte en seco.
            c.a = Mathf.Min(1f, (1f - t) * 1.6f) * Mathf.Min(1f, t * 6f);
            z.color = c;
        }
    }

    private void SpawnZ()
    {
        GameObject obj = new GameObject("Z");
        obj.transform.SetParent(transform, false);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = SealSpriteFactory.SleepZ;
        renderer.color = ZColor;

        // Por encima de todo lo de la jaula: es lo que el jugador tiene que
        // encontrar primero.
        renderer.sortingOrder = baseOrder + 3;

        sleepZs.Add(renderer);
        zAges.Add(0f);
    }
}
