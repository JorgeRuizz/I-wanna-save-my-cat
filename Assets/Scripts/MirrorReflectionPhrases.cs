using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lo que te dice —muy de vez en cuando— el reflejo que el cristal te
/// devuelve al pasar enfrente con la Sombra prendida.
///
/// ====================== NO ES EL DEL ESPEJO ROTO ======================
///
/// Son dos cosas distintas y conviene no confundirlas:
///
/// - `MirrorShadePhrases` es del reflejo que sale al ROMPER un espejo. Ese
///   dura hasta que pagas la reparación, te persigue minutos, y sus frases
///   son instrucciones disfrazadas: existen porque son el único lugar donde
///   el juego puede explicarte que la salida es reparar el cristal.
///
/// - Estas son de los reflejos TEMPORALES, los que nacen de tu propia Sombra
///   al pasar frente a un espejo entero (ver
///   `MirrorReflectionShades.TryTrigger`). Esos duran segundos y no tienen
///   nada que pedirte: ya está hecho, ya te va a durar lo que dure.
///
/// ====================== POR QUE HABLAN TAN POCO ======================
///
/// Tres por ciento, pedido así, y el número es el que hace que funcionen.
/// Estos reflejos aparecen seguido y pueden ser varios a la vez: si cada uno
/// comentara, serían tres globos encima de la pelea y el jugador aprendería
/// a no mirarlos. A tres por ciento la frase es un hallazgo — algo que te
/// dijo una vez una copia tuya y que te quedas pensando.
///
/// Y por eso cada reflejo dice UNA sola. No hay conversación: dice lo suyo,
/// te persigue un rato y se disuelve.
///
/// ====================== LOS TRES TONOS ======================
///
/// Pedidos los tres, y cada uno hace un trabajo:
///
/// - EL CONSEJO, en tono poético: camina cuidando de no pasar cerca de los
///   espejos con la Sombra encendida. Es lo único de todo esto que el
///   jugador puede accionar.
/// - LA CULPA: esa copia salió de una decisión tuya, y ahora te la aguantas.
///   Sin reproche de sistema — el que lo dice es quien lo sufre.
/// - LA BURLA PESADA: el espejo no te hizo nada, el espejo solo refleja. Es
///   la que le quita al jugador la idea de que lo trampearon.
///
/// Español neutro de México, sin voseo, como todo lo que se lee en pantalla.
/// </summary>
public static class MirrorReflectionPhrases
{
    /// <summary>Qué tan seguido habla uno. Pedido: tres por ciento.</summary>
    public const float Chance = 0.03f;

    private static readonly string[] Lines =
    {
        // ---- el consejo ----
        "El cristal no inventa nada: solo devuelve lo que pasa frente a él.",
        "Camina lejos del vidrio mientras tu sombra siga encendida.",
        "No toda oscuridad merece una copia. Guarda la tuya.",
        "Hay espejos que conviene rodear. Este era uno de ésos.",
        "Apaga tu sombra antes del cristal y no habrá nada que copiar.",

        // ---- la culpa ----
        "Nadie me llamó. Tú me trajiste, y ahora me aguantas.",
        "No soy una trampa: soy una decisión tuya, caminando a tu lado.",
        "Me hiciste sin querer. Deshacerme te va a costar más.",
        "No reclames el reflejo si tú te paraste enfrente.",

        // ---- la burla pesada ----
        "El espejo no tiene la culpa. El espejo nada más refleja.",
        "¿Qué esperabas del vidrio? ¿Buenos modales?",
        "Yo no soy el problema. Soy la copia del problema.",
        "Bonito, ¿no? Así te ves desde afuera.",
    };

    public static int Count => Lines.Length;

    /// <summary>Lo que tarda en soltarla desde que nace.
    ///
    /// CORTO, y tiene que serlo: este reflejo vive segundos. Una frase que
    /// llega cuando ya se está disolviendo se lee a medias o no se lee. Lo
    /// justo para que el jugador alcance a ver de dónde salió — nace encima
    /// de su propia Sombra y recién se despega al caminar.</summary>
    public static readonly Vector2 GapSeconds = new Vector2(0.4f, 1.1f);

    /// <summary>Cuánto se queda el globo en pantalla. Misma regla que el
    /// resto de los diálogos: escala con el largo, porque leer mientras te
    /// persiguen cuesta más que leer parado.</summary>
    public static float ReadSecondsFor(string phrase)
    {
        if (string.IsNullOrEmpty(phrase)) return 0f;

        return Mathf.Clamp(2.2f + phrase.Split(' ').Length * 0.34f, 3f, 7f);
    }

    // ====================== LA BOLSA ======================
    //
    // Se sortea SIN REPETIR hasta agotar las trece, igual que las del espejo
    // roto. Acá importa todavía más: a tres por ciento, oír una repetida es
    // casi la única forma de darse cuenta de que son frases de una lista. Con
    // la bolsa, el jugador oye las trece antes de volver a oír ninguna — y
    // trece hallazgos espaciados así son muchas horas de partida.
    private static readonly List<string> bag = new List<string>();
    private static string lastSpoken;

    /// <summary>Tira el tres por ciento y, si sale, entrega una frase. null
    /// si a este reflejo no le tocó hablar — que es lo normal.</summary>
    public static string TryClaim()
    {
        if (Random.value >= Chance) return null;

        return Next();
    }

    /// <summary>La que sigue, sin repetir dentro de una vuelta.</summary>
    public static string Next()
    {
        if (bag.Count == 0) bag.AddRange(Lines);
        if (bag.Count == 0) return null;

        int index = Random.Range(0, bag.Count);

        // La costura entre vuelta y vuelta: la única forma de que dos iguales
        // queden pegadas es que la última de una salga primera de la
        // siguiente. Se corre un lugar. (El mismo arreglo, y por el mismo
        // motivo, que explica `MirrorShadePhrases.Next`.)
        if (bag.Count > 1 && bag[index] == lastSpoken)
        {
            index = (index + 1) % bag.Count;
        }

        string phrase = bag[index];
        bag.RemoveAt(index);
        lastSpoken = phrase;

        return phrase;
    }

    public static void Reset()
    {
        bag.Clear();
        lastSpoken = null;
    }
}
