using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lo que te dice tu reflejo mientras te persigue.
///
/// ====================== ES LA ÚNICA FORMA DE ENSEÑAR LA SALIDA ======================
///
/// El espejo roto es la trampa más cruel del juego: suelta algo que no se
/// puede matar y te distorsiona la pantalla hasta que pagues. Un jugador que
/// no entiende la regla le dispara al reflejo hasta morirse, y nunca descubre
/// que la respuesta era volver al cristal y pagar la reparación.
///
/// Nada en pantalla lo dice. El aviso de "SE ROMPIÓ EL ESPEJO" sale una sola
/// vez, en mitad de la pelea, y para cuando el jugador entiende que lo están
/// cazando ya se le fue. El reflejo, en cambio, está ahí todo el tiempo — y
/// es el único que puede repetirlo sin que se sienta un tutorial.
///
/// ====================== POR QUÉ ESTE TONO Y NO AMENAZAS ======================
///
/// Es TU reflejo: no es un monstruo, es vos sacado de su lugar y con ganas de
/// volver. Así que no amenaza, negocia — y eso hace dos cosas que una amenaza
/// no haría. Primero, cada frase trae la instrucción adentro sin sonar a
/// manual. Segundo, le da la vuelta a quién es el agresor: el que rompió algo
/// fuiste vos, y el que quiere terminar con esto es él.
///
/// ====================== Y HABLA POCO ======================
///
/// El silencio entre frase y frase es lo que hace que la siguiente se lea.
/// Un perseguidor que comenta cada quince segundos deja de ser inquietante y
/// pasa a ser ruido, y el jugador aprende a no mirar los globos — que es
/// justo perder el único canal que tenía para explicarle la salida.
/// </summary>
public static class MirrorShadePhrases
{
    private static readonly string[] IntroductionLines =
    {
        "Del cristal partido salió mi sombra; repara sus grietas y volveremos a ser uno.",
        "Cada fragmento nos aleja; reúne monedas y cose de nuevo el espejo.",
        "No hay golpe que me borre: solo un cristal entero puede devolverme a casa.",
    };

    private static bool introductionClaimed;

    public static int IntroductionCount => IntroductionLines.Length;
    public static readonly Vector2 IntroductionFirstGapSeconds = new Vector2(1.2f, 2.5f);
    public static readonly Vector2 IntroductionGapSeconds = new Vector2(7f, 9f);

    /// <summary>Entrega la secuencia poética a la primera sombra que aparezca
    /// después de romper espejos. Las demás conservan las frases habituales.</summary>
    public static bool ClaimIntroductionSequence()
    {
        if (introductionClaimed) return false;
        introductionClaimed = true;
        return true;
    }

    public static string IntroductionAt(int index)
    {
        return index >= 0 && index < IntroductionLines.Length
            ? IntroductionLines[index]
            : null;
    }

    public static void ResetIntroductionSequence()
    {
        introductionClaimed = false;
    }

    /// <summary>Las siete.
    ///
    /// CADA UNA HACE UN TRABAJO DISTINTO, y por eso son estas siete y no
    /// siete variaciones de la misma: el trato, la disculpa, la regla de que
    /// no se puede matar, la queja compartida, el costo de insistir, la
    /// amenaza de que esto no se acaba solo, y la pantalla rota. Un jugador
    /// que escucha dos cualesquiera ya tiene la instrucción completa.
    ///
    /// Español neutro de México, sin voseo, como todo lo que se lee en
    /// pantalla.</summary>
    private static readonly string[] Lines =
    {
        "Repara el espejo y me voy. Es todo lo que pido.",
        "Mira el cristal. Cada grieta es un pedazo de mí tirado por ahí.",
        "No me rompiste a mí: rompiste el lugar donde yo vivía.",
        "Pega los trozos y te dejo en paz. Así de simple es.",
        "Siento cada fragmento suelto. Recógelos.",
        "Enmienda lo que hiciste y esto se termina.",
        "El espejo no se arregla solo, y yo no me voy solo.",
        "¿Ves mi reflejo partido? Así me dejaste.",
        "No es nada personal. Nada más quiero volver a donde me sacaste.",
        "No puedes matarme. Solo puedes pagar lo que rompiste.",
        "Yo tampoco quiero estar aquí afuera, créeme.",
        "Cada flecha que me lanzas es energía que no vas a gastar en el cristal.",
        "Mientras ese espejo siga roto, yo sigo detrás de ti.",
        "¿Ya viste cómo se ve el mundo con el cristal roto? Yo lo veo así siempre.",
    };

    public static int Count => Lines.Length;

    /// <summary>Cuánto callarse entre frase y frase.
    ///
    /// LARGO A PROPÓSITO (pedido así). Medio minuto de silencio es lo que
    /// hace que la siguiente frase se lea en vez de ignorarse, y el reflejo
    /// vive hasta que repares el espejo — puede estar minutos detrás tuyo.
    /// Sorteado y no fijo para que no se vuelva un metrónomo.</summary>
    public static readonly Vector2 GapSeconds = new Vector2(22f, 40f);

    /// <summary>Lo que tarda en decir la PRIMERA.
    ///
    /// Mucho más corto que el resto, y es el único momento en que conviene:
    /// el jugador acaba de romper el espejo, le apareció algo encima y está
    /// preguntándose qué pasó. Esa pregunta dura unos segundos; contestarla
    /// medio minuto después es contestarla cuando ya dejó de importarle y ya
    /// decidió que la respuesta es dispararle.</summary>
    public static readonly Vector2 FirstGapSeconds = new Vector2(5f, 9f);

    // ====================== EL TURNO, PARA QUE HABLEN DE A UNO ======================
    //
    // Pedido: "cuando se tengan mas de 1 espejo roto, cuidar que las frases de
    // las sombras que persiguen al player las digan 1 a la vez, no varias
    // sombras al mismo tiempo".
    //
    // Pasaba porque cada reflejo lleva su propio reloj y lo sortea entre 22 y
    // 40 segundos (`GapSeconds`). Con dos reflejos nada impedia que los dos
    // vencieran juntos, y entonces salian dos globos a la vez.
    //
    // El turno vive ACA y no en `MirrorShade` porque aca es donde los dos
    // reflejos ya se cruzan: este archivo es el que les reparte las frases
    // sin repetir.
    //
    // ====================== SE SUELTA POR RELOJ, NO POR CORTESIA ======================
    //
    // El que habla anota hasta cuando esta ocupado. No hace falta que suelte
    // el turno al terminar, y es a proposito: un reflejo se va de la partida
    // en cualquier momento —el jugador repara su espejo, o lo hunde la frase
    // de despedida— y si el turno dependiera de que lo suelte, un reflejo que
    // desaparece a mitad de frase dejaria callado al otro para siempre.
    //
    // Igual se mira si el duenio sigue existiendo: un `MonoBehaviour`
    // destruido compara `== null` en Unity, asi que eso libera el turno antes
    // todavia.
    private static Object speaker;
    private static int speakerPriority;
    private static System.Action silenceSpeaker;
    private static float turnBusyUntil;

    /// <summary>Si `who` puede hablar ahora.
    ///
    /// Libre tambien para el que YA tiene el turno: eso es lo que deja pasar
    /// la secuencia de introduccion entera sin que el otro reflejo se le meta
    /// en el medio.</summary>
    public static bool TurnIsFree(Object who)
    {
        return TurnIsFree(who, 0);
    }

    /// <summary>Lo mismo, pero pudiendo ganarle al que esta hablando.
    ///
    /// ====================== POR QUE HACE FALTA UNA PRIORIDAD ======================
    ///
    /// Hay DOS clases de reflejo y los dos hablan: el del espejo roto, que es
    /// quien explica como arreglarlo, y el reflejo temporal que sale al pasar
    /// enfrente de un cristal, que solo tira una frase de color. Cuando
    /// coincidian, los dos globos se dibujaban en el mismo lugar y uno tapaba
    /// al otro — y el tapado era, la mitad de las veces, el unico que decia
    /// algo util.
    ///
    /// El turno ya existia para que dos reflejos no hablaran encima. Lo que
    /// faltaba era que alguien lo preguntara, y que entre los dos hubiera un
    /// desempate. Gana el del espejo roto.</summary>
    public static bool TurnIsFree(Object who, int priority)
    {
        if (speaker == null) return true;
        if (ReferenceEquals(speaker, who)) return true;
        if (Time.time >= turnBusyUntil) return true;

        return priority > speakerPriority;
    }

    /// <summary>Toma el turno por `seconds`.
    ///
    /// Quien encadena frases —la introduccion— pide el tiempo de lectura MAS
    /// el silencio hasta la siguiente, para que el hueco entre sus frases
    /// siga siendo suyo.</summary>
    public static void TakeTurn(Object who, float seconds)
    {
        TakeTurn(who, seconds, 0, null);
    }

    /// <summary>Toma el turno con prioridad, y CALLA al que estaba hablando
    /// si le gano.
    ///
    /// Sin el `silence`, el globo del que perdio se quedaria en pantalla sus
    /// segundos de lectura igual: habria dos globos otra vez, que es
    /// exactamente lo que esto viene a evitar.</summary>
    public static void TakeTurn(Object who, float seconds, int priority,
        System.Action silence)
    {
        if (silenceSpeaker != null && !ReferenceEquals(speaker, who))
        {
            System.Action callar = silenceSpeaker;
            silenceSpeaker = null;
            callar();
        }

        speaker = who;
        speakerPriority = priority;
        silenceSpeaker = silence;
        turnBusyUntil = Time.time + Mathf.Max(0f, seconds);
    }

    /// <summary>Cuánto se queda el globo en pantalla. Escala con el largo de
    /// la frase, igual que el resto de los diálogos del juego: leer mientras
    /// te persiguen cuesta más que leer parado.</summary>
    public static float ReadSecondsFor(string phrase)
    {
        if (string.IsNullOrEmpty(phrase)) return 0f;

        return Mathf.Clamp(2.2f + phrase.Split(' ').Length * 0.34f, 3f, 7f);
    }

    // ====================== LA BOLSA ======================
    //
    // Se sortea SIN REPETIR hasta agotar las siete, y recién ahí se vuelve a
    // barajar. Con un sorteo suelto, siete frases dan repetida una de cada
    // siete veces — y como salen cada medio minuto, una repetida seguida se
    // nota muchísimo: es la diferencia entre "me está hablando" y "es una
    // grabación". Barajando, el jugador oye las siete antes de escuchar
    // ninguna dos veces.
    private static readonly List<string> bag = new List<string>();

    /// <summary>La que sigue.</summary>
    public static string Next()
    {
        if (bag.Count == 0) bag.AddRange(Lines);
        if (bag.Count == 0) return null;

        int index = Random.Range(0, bag.Count);

        // ====================== LA COSTURA ENTRE VUELTAS ======================
        //
        // Dentro de una vuelta no hay repetidas: cada frase se SACA de la
        // bolsa al decirse. El único punto donde dos iguales pueden quedar
        // pegadas es el salto de una vuelta a la siguiente — si la última de
        // la anterior sale primera de la nueva. Se corre un lugar y listo.
        //
        // EL ARREGLO TIENE QUE ESTAR ACÁ Y NO AL REBARAJAR. El primer intento
        // acomodaba la bolsa recién llenada para que su posición 0 no fuera
        // la repetida, y no servía de nada: esto sortea un índice CUALQUIERA,
        // así que la posición 0 no tiene nada de especial. El simulador lo
        // cazó — repetía seguida 8 veces en 280 frases.
        if (bag.Count > 1 && bag[index] == lastSpoken)
        {
            index = (index + 1) % bag.Count;
        }

        string phrase = bag[index];
        bag.RemoveAt(index);
        lastSpoken = phrase;

        return phrase;
    }

    private static string lastSpoken;
}
