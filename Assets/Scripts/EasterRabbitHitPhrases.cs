using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lo que dice el Gato cuando le pegas a la coneja.
///
/// ====================== EL PEDIDO ======================
///
/// "Agregar frases de fragilidad y de tener cuidado cuando un ataque del
/// player manual (clic izquierdo o derecho) golpea a la coneja: que salga un
/// diálogo puro texto recordándole que es la coneja, que es aliada y que
/// tenga cuidado al apuntar, atacar, etc. Todo con el toque poético,
/// artístico, humorístico y sarcástico que tiene el gato."
///
/// ====================== POR QUE HABLA EL GATO Y NO LA CONEJA ======================
///
/// El pedido dice "con el toque que tiene el gato", y eso ya decide quién
/// habla. La coneja no habla en todo el juego: hace ruidos y brinca. El Gato
/// sí, y su voz tiene un registro propio ya establecido en
/// `RespawnCatPhrases` — no te consuela, te acompaña, y a veces te clava una.
/// Pegarle a tu propia mascota es exactamente la clase de cosa que el Gato
/// comenta sin ayudarte.
///
/// Por eso el globo sale en SU dorado (`OverlaySpeechBubble.Gold`), el mismo
/// de la reaparición: en este juego el color dice de quién es la voz antes de
/// que se lea una palabra. El violeta es de las Grietas, el dorado es del
/// Gato.
///
/// ====================== EL MOLDE ES EL DE LAS OTRAS BOLSAS ======================
///
/// Misma estructura que `MirrorShadePhrases` y `MirrorReflectionPhrases`:
/// bolsa barajada sin repetir hasta agotarla, y el tiempo de lectura sale del
/// largo de la frase. Ahí está explicado por qué no es un sorteo suelto.
/// </summary>
public static class EasterRabbitHitPhrases
{
    /// <summary>Lo que dice.
    ///
    /// ====================== DE QUE HABLAN ======================
    ///
    /// Las dos cosas que el pedido nombra, repartidas: la FRAGILIDAD de la
    /// coneja —que no se defiende, que es chica, que confía— y el CUIDADO al
    /// apuntar, que es lo accionable.
    ///
    /// Y ninguna reta. El Gato no da clases: señala lo que acaba de pasar y
    /// te deja con eso. Es la diferencia entre un tutorial y un personaje.
    ///
    /// Español neutro de México, sin voseo, como todo el texto de cara al
    /// jugador.</summary>
    private static readonly string[] Lines =
    {
        // --- fragilidad ---
        "Pesa menos que tu daga. Ten eso en cuenta la próxima.",
        "Es de las pocas cosas aquí que no te quiere morder.",
        "No se defiende. Ni se le ocurre que debería.",
        "Te sigue porque confía. Es un error que comete seguido.",
        "Esa cosa cabe en tus dos manos. Pégale a algo de tu tamaño.",
        "Hay quinientos goblins en esta torre. Le pegaste a la coneja.",

        // --- cuidado al apuntar ---
        "Apuntar es la mitad del trabajo. La otra mitad es mirar.",
        "Tu puntería es excelente. Tu criterio, menos.",
        "Lo que está adelante de ti no siempre es el enemigo.",
        "Un golpe de más y te quedas sin quien te encuentre los huevos.",
        "Está de tu lado. Avísale a tu mano.",
        "La próxima, un segundo antes de atacar: mira qué hay ahí.",

        // --- las sarcásticas, que son del Gato y de nadie más ---
        "Felicidades. Acabas de ganarle a una coneja.",
        "Yo tampoco la entiendo, pero no por eso le pego.",
        "Si querías llamar su atención, funcionó.",
    };

    public static int Count => Lines.Length;

    /// <summary>Cuánto callarse entre frase y frase.
    ///
    /// ====================== POR QUE HAY SILENCIO Y NO UNA POR GOLPE ======================
    ///
    /// Un dagazo del jugador no es UN golpe: la daga tiene enfriamiento de un
    /// segundo y el arco dispara seguido. Una frase por impacto sería el Gato
    /// hablando encima de sí mismo, y además convertiría un aviso en un
    /// castigo por tartamudeo.
    ///
    /// El silencio MINIMO no se elige a ojo: tiene que ser por lo menos lo
    /// que puede durar un globo, y eso lo dice el techo de `ReadSecondsFor`
    /// (siete segundos). Con cinco —el primer valor que puse— un golpe que
    /// cayera justo ahi sacaba la frase siguiente encima de la anterior, y el
    /// simulador lo encontro: `Tools/sim_frases_coneja.py`.
    ///
    /// Sorteado y no fijo para que no se vuelva un metronomo.</summary>
    public static readonly Vector2 GapSeconds = new Vector2(7.5f, 11f);

    /// <summary>Cuánto se queda el globo en pantalla. Misma escala por largo
    /// que el resto de los diálogos del juego.</summary>
    public static float ReadSecondsFor(string phrase)
    {
        if (string.IsNullOrEmpty(phrase)) return 0f;

        return Mathf.Clamp(2.2f + phrase.Split(' ').Length * 0.34f, 3f, 7f);
    }

    // ====================== LA BOLSA ======================
    //
    // Se sortea SIN REPETIR hasta agotarla, y recién ahí se vuelve a barajar.
    // Es el mismo criterio —y por el mismo motivo— que `MirrorShadePhrases`:
    // con un sorteo suelto, una repetida seguida se lee como una grabación en
    // vez de alguien hablándote. Y acá importa más todavía, porque las frases
    // salen a cinco segundos de distancia y no a medio minuto.
    private static readonly List<int> bag = new List<int>();

    public static string Next()
    {
        if (Lines.Length == 0) return null;

        if (bag.Count == 0)
        {
            for (int i = 0; i < Lines.Length; i++) bag.Add(i);

            for (int i = bag.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int tmp = bag[i];
                bag[i] = bag[j];
                bag[j] = tmp;
            }
        }

        int index = bag[bag.Count - 1];
        bag.RemoveAt(bag.Count - 1);
        return GameLanguage.Translate(Lines[index]);
    }

    private static readonly string[,] MirrorCoinGuideLines =
    {
        { "Sé dónde duermen las monedas, cerca y lejos. Sígueme a la más próxima: con ella empezamos a reparar el espejo.", "I know where the coins sleep, near and far. Follow me to the closest one; we can start mending the mirror with it." },
        { "Hay oro más allá, pero tomemos esta moneda cercana; cada chispa ayuda a recomponer el espejo.", "There is gold farther away, but let us take this nearby coin. Every spark helps piece the mirror back together." },
        { "Conozco el camino a las monedas lejanas. Esta está más cerca y nos dará energía para reparar el cristal.", "I know the way to distant coins. This one is closer and will give us energy to mend the glass." },
        { "Cada moneda es una estrella caída. Sígueme a la más próxima y llevaremos su luz al espejo.", "Every coin is a fallen star. Follow me to the nearest one, and we will carry its light to the mirror." },
        { "Oigo monedas cerca y lejos. Ven conmigo por la más cercana; aún necesitamos energía para unir los fragmentos.", "I can hear coins near and far. Come with me to the closest one; we still need energy to join the fragments." }
    };

    private static readonly List<int> mirrorCoinGuideBag = new List<int>();

    /// <summary>Alienta al jugador a seguir a la coneja por monedas mientras
    /// el espejo roto las necesita. Las frases se barajan sin repetirse hasta
    /// agotar el grupo, como las demás voces del juego.</summary>
    public static string NextMirrorCoinGuide()
    {
        int count = MirrorCoinGuideLines.GetLength(0);
        if (count == 0) return null;

        if (mirrorCoinGuideBag.Count == 0)
        {
            for (int i = 0; i < count; i++) mirrorCoinGuideBag.Add(i);

            for (int i = mirrorCoinGuideBag.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int tmp = mirrorCoinGuideBag[i];
                mirrorCoinGuideBag[i] = mirrorCoinGuideBag[j];
                mirrorCoinGuideBag[j] = tmp;
            }
        }

        int index = mirrorCoinGuideBag[mirrorCoinGuideBag.Count - 1];
        mirrorCoinGuideBag.RemoveAt(mirrorCoinGuideBag.Count - 1);
        return GameLanguage.IsEnglish
            ? MirrorCoinGuideLines[index, 1]
            : MirrorCoinGuideLines[index, 0];
    }
}
