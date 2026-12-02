using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Los checkpoints de un minijuego: cuantos hay, donde caen, cuanto cuestan y
/// como se pagan.
///
/// ====================== ESTO SOLO SABE LAS REGLAS ======================
///
/// No dibuja, no mueve la bola y no toca el mapa. Es la tabla de verdad del
/// sistema —cuantos checkpoints por dificultad, a que altura del recorrido,
/// que cuesta cada uno, cual ya se activo y con que metodo— y nada mas.
/// Quien pinta, cobra y hunde losas es `BalanceMiniGame`, que es el que tiene
/// el mapa y la bola a mano.
///
/// Esa separacion es lo que hace que las reglas se puedan comprobar sin abrir
/// Unity (ver `Tools/sim_checkpoints.py`).
///
/// ====================== EL COSTO CRECE CON LA DISTANCIA ======================
///
/// Un checkpoint que te salta medio recorrido vale mas que uno que te salta un
/// tercio: lo que se compra es el camino que uno se ahorra. Por eso el costo
/// no es una lista escrita a mano sino una cuenta sobre la fraccion del
/// recorrido — asi la regla vale igual para tres checkpoints que para cuatro,
/// y no hay forma de que dos dificultades se contradigan por un numero mal
/// copiado.
/// </summary>
public static class MiniGameCheckpoints
{
    /// <summary>Un checkpoint: donde esta y cuanto sale.</summary>
    public struct Spot
    {
        /// <summary>Que fraccion del recorrido lleva, de 0 a 1.</summary>
        public float Fraction;

        /// <summary>Cuanta energia cuesta activarlo pagando con monedas.</summary>
        public int Cost;
    }

    /// <summary>Como se pago un checkpoint. Una vez elegido no se cambia: ver
    /// `Choose`.</summary>
    public enum Method
    {
        None = 0,
        Energia = 1,
        FlechaDeLuz = 2
    }

    /// <summary>Cuantos checkpoints tiene cada dificultad.
    ///
    /// Menos en Dificil y mas en Facil, que es lo contrario de lo que uno
    /// escribiria de memoria y es lo correcto: el checkpoint es la red, y la
    /// red tiene que ser mas tupida justamente donde se pidio menos
    /// dificultad.</summary>
    private static int CountFor(DifficultyLevel level)
    {
        switch (level)
        {
            case DifficultyLevel.Dificil: return 1;
            case DifficultyLevel.Facil: return 4;
            default: return 3;
        }
    }

    /// <summary>El costo del checkpoint que esta JUSTO AL FINAL, en energia.
    /// Los de mas atras cuestan una fraccion de esto.
    ///
    /// Alto en Dificil y bajo en Facil, por lo mismo: en Dificil el unico
    /// checkpoint es una decision cara, en Facil son cuatro ayudas baratas.
    /// </summary>
    private static int TopCostFor(DifficultyLevel level)
    {
        switch (level)
        {
            case DifficultyLevel.Dificil: return 900;
            case DifficultyLevel.Facil: return 220;
            default: return 450;
        }
    }

    /// <summary>Lo minimo que puede costar cualquier checkpoint. Sin un piso,
    /// el primero de Facil saldria casi gratis y dejaria de ser una
    /// decision.</summary>
    private const int MinimumCost = 40;

    /// <summary>Los checkpoints de esa dificultad, de adelante hacia atras en
    /// el recorrido.
    ///
    /// REPARTIDOS EN PARTES IGUALES y sin llegar nunca al final: con n
    /// checkpoints, caen en 1/(n+1), 2/(n+1)... Asi el de Dificil queda en la
    /// mitad justa, los tres de Normal en los tercios y los cuatro de Facil
    /// repartidos — que es exactamente lo que se pidio, pero saliendo de una
    /// sola cuenta en vez de tres listas.</summary>
    public static Spot[] Plan(DifficultyLevel level)
    {
        int count = CountFor(level);
        int top = TopCostFor(level);

        Spot[] spots = new Spot[count];

        for (int i = 0; i < count; i++)
        {
            float fraction = (i + 1) / (float)(count + 1);

            spots[i] = new Spot
            {
                Fraction = fraction,

                // El costo sigue a la fraccion: el de la mitad del recorrido
                // vale la mitad del tope, el de tres cuartos vale tres
                // cuartos. Progresivo por construccion.
                Cost = Mathf.Max(MinimumCost, Mathf.RoundToInt(top * fraction)),
            };
        }

        return spots;
    }

    // ================================================== el estado de la partida

    /// <summary>Que checkpoints ya se activaron y con que metodo, por
    /// minijuego.
    ///
    /// LA CLAVE LLEVA EL PISO Y EL NUMERO DE MINIJUEGO, igual que todo lo que
    /// se recuerda en este proyecto (ver `LevelScopedId`): dos minijuegos
    /// distintos no pueden compartir sus checkpoints, y el del piso 2 no
    /// hereda los del piso 1.</summary>
    private static readonly Dictionary<string, Method> chosen = new Dictionary<string, Method>();

    // ====================== EL CAMINO YA NO SE HUNDE ======================
    //
    // Aca se guardaba `sunkUpTo`: hasta que fraccion del recorrido se habia
    // caido el piso al activar un checkpoint. Era una buena simplificacion
    // —una frontera en vez de una lista de celdas— para una mecanica que ya
    // no existe.
    //
    // Encender una vela ya no quema el puente detras: el piso queda ENTERO y
    // el jugador puede volver por donde vino. Lo que la vela compra es un
    // punto de retorno, no un camino de ida.

    private static string Key(int floor, int game)
    {
        return floor + ":" + game;
    }

    /// <summary>Que velas ya encendio el jugador llegando hasta ellas.
    ///
    /// ====================== LLEGAR Y ACTIVAR SON DOS COSAS ======================
    ///
    /// Y hacen falta las dos, en ese orden. El checkpoint era antes un boton
    /// de interfaz que se podia apretar desde cualquier lado; ahora es una
    /// VELA puesta en un punto del recorrido (ver `MiniGameCandle`), y llegar
    /// hasta ella es la mitad del precio. La otra mitad sigue siendo la de
    /// siempre: energia o flecha de luz, y el metodo se elige una sola vez.
    ///
    /// Por eso son dos registros y no uno. "Alcanzada" quiere decir que el
    /// jugador estuvo ahi; `chosen` quiere decir que ademas lo pago. Una vela
    /// alcanzada y sin pagar es el estado intermedio: desbloqueada, lista para
    /// usarse, todavia no usada.
    ///
    /// SE RECUERDA AQUI Y NO EN LA VELA porque la vela es un GameObject y el
    /// mapa se reconstruye entero en cada intento (misma semilla, mismo
    /// recorrido). Si el estado viviera en el objeto, cada caida apagaria
    /// todas las velas y obligaria a volver a caminar lo ya caminado — que es
    /// justamente lo que un checkpoint existe para evitar.</summary>
    private static readonly HashSet<string> litCandles = new HashSet<string>();

    /// <summary>True si el jugador ya camino hasta esa vela.
    ///
    /// SE LLAMA "ALCANZADA" Y NO "ENCENDIDA", y el cambio de nombre fue el
    /// arreglo de un bug: mientras esto se llamo `IsLit`, la vela se dibujaba
    /// encendida en cuanto el jugador pasaba por al lado, incluso si despues
    /// intentaba comprarla sin energia y no podia. Una vela encendida que no
    /// sirve de nada es una mentira.
    ///
    /// Ahora la llama la enciende el PAGO (`MethodOf`), y esto es solo el
    /// permiso para intentarlo.</summary>
    public static bool WasReached(int floor, int game, int index)
    {
        return litCandles.Contains(Key(floor, game) + ":" + index);
    }

    /// <summary>Anota que el jugador llego. Devuelve true solo la primera
    /// vez.</summary>
    public static bool MarkReached(int floor, int game, int index)
    {
        return litCandles.Add(Key(floor, game) + ":" + index);
    }

    /// <summary>La fraccion del recorrido donde reaparece el jugador al
    /// caerse: la del checkpoint ACTIVADO mas adelantado. -1 si todavia no
    /// activo ninguno, y entonces reaparece en la largada como siempre.
    ///
    /// ====================== ESTO ES LO QUE FALTABA PARA QUE FUERA UN CHECKPOINT ======================
    ///
    /// Hasta entonces, activar un checkpoint adelantaba la bola una vez pero
    /// las caidas seguian devolviendola a la largada
    /// (`BalanceMiniGame.RespawnAfterFall` llamaba siempre a `map.BallStart`).
    /// O sea que era un atajo de un solo uso y no un punto de retorno — que es
    /// lo que su nombre prometia y lo que el jugador espera de una vela
    /// encendida en el camino.
    ///
    /// SE PREGUNTA POR EL MAS ADELANTADO y no por el ultimo que se activo: si
    /// alguien activara uno de atras despues de uno de adelante, retroceder el
    /// punto de retorno seria un castigo por usar algo que pago.</summary>
    public static float RespawnFraction(DifficultyLevel level, int floor, int game)
    {
        Spot[] plan = Plan(level);
        float best = -1f;

        for (int i = 0; i < plan.Length; i++)
        {
            if (MethodOf(floor, game, i) == Method.None) continue;
            if (plan[i].Fraction > best) best = plan[i].Fraction;
        }

        return best;
    }

    /// <summary>Con que metodo se pago ese checkpoint, o `None` si todavia no
    /// se toco.</summary>
    public static Method MethodOf(int floor, int game, int index)
    {
        Method method;
        return chosen.TryGetValue(Key(floor, game) + ":" + index, out method) ? method : Method.None;
    }

    /// <summary>Fija el metodo de un checkpoint. Devuelve false si ya tenia
    /// uno.
    ///
    /// NO SE PUEDE CAMBIAR DE METODO, y por eso esto contesta en vez de
    /// simplemente asignar. Lo pidio el encargo y ademas es lo que hace que
    /// elegir flechas sea una apuesta: si se pudiera volver a energia despues
    /// de fallar el tiro, fallar no costaria nada y la punteria seria
    /// decorativa.</summary>
    public static bool Choose(int floor, int game, int index, Method method)
    {
        string key = Key(floor, game) + ":" + index;

        if (chosen.ContainsKey(key)) return false;

        chosen[key] = method;
        return true;
    }



    /// <summary>Borra todo lo de un minijuego. La llama el minijuego cuando se
    /// gana o se abandona de verdad — no al morir, que es justamente cuando
    /// esto tiene que sobrevivir.</summary>
    public static void Clear(int floor, int game)
    {
        string prefix = Key(floor, game);

        // Las velas se apagan con el resto. Ganar el minijuego o abandonarlo
        // de verdad es empezar de cero; morir NO pasa por aca, que es
        // justamente cuando esto tiene que sobrevivir.
        List<string> coldCandles = new List<string>();
        foreach (string lit in litCandles)
        {
            if (lit.StartsWith(prefix + ":")) coldCandles.Add(lit);
        }

        for (int i = 0; i < coldCandles.Count; i++) litCandles.Remove(coldCandles[i]);

        List<string> doomed = new List<string>();
        foreach (KeyValuePair<string, Method> entry in chosen)
        {
            if (entry.Key.StartsWith(prefix + ":")) doomed.Add(entry.Key);
        }

        for (int i = 0; i < doomed.Count; i++) chosen.Remove(doomed[i]);
    }

    /// <summary>Todo a cero. La llama "Empezar de Nuevo".</summary>
    public static void ClearAll()
    {
        chosen.Clear();
        litCandles.Clear();
    }

    // ====================== Y TAMPOCO HAY "SIN SALIDA" ======================
    //
    // `IsStranded` contestaba si el jugador se habia quedado sin flechas de
    // luz Y con el camino de atras convertido en huecos: entonces no podia ni
    // pagar el checkpoint ni volver, y habia que ofrecerle empezar de nuevo.
    //
    // Sin hundido, esa situacion no existe. El camino sigue entero siempre,
    // asi que sin flechas uno simplemente camina. Un aviso de "sin salida"
    // sobre una salida que esta ahi seria el peor cartel posible.
}

/// <summary>
/// Cuenta los intentos fallidos de cada minijuego y, cada diez, ofrece bajar
/// la dificultad.
///
/// ====================== UN INTENTO, UN FALLO ======================
///
/// El proyecto ya contaba CAIDAS (`AbilityBookProgress.Session.Falls`), que es
/// otra cosa: una caida es un tropiezo dentro de un intento y la bola
/// reaparece. Lo que se pidio contar son los INTENTOS perdidos — el Centro
/// reventado o el reloj agotado— que es el momento en que sale el menu de
/// Game Over.
///
/// Por eso se cuenta en un solo lugar, justo donde ese menu se muestra. Contar
/// en cada camino de derrota (caer, reventar, quedarse sin tiempo) habria dado
/// el conteo doble que el encargo pide evitar: la muerte por reloj pasa por
/// dos de esos caminos.
/// </summary>
public static class MiniGameAttempts
{
    /// <summary>Cada cuantos fallos se ofrece la ayuda.</summary>
    public const int HelpEvery = 10;

    private static readonly Dictionary<string, int> failures = new Dictionary<string, int>();

    /// <summary>Las frases que acompañan la oferta. Tres, como se pidio.
    ///
    /// NO DICEN "SOS MALO" NI "RENDITE". El momento en que salen es el peor
    /// posible —diez derrotas seguidas— asi que tienen que sonar a que el
    /// juego esta de su lado. Y tampoco prometen que bajar la dificultad sea
    /// lo correcto: ofrecen, no empujan.</summary>
    private static readonly string[] Phrases =
    {
        "Diez veces. El Centro ya conoce el camino de memoria.",
        "Nadie mira. Puedes bajarle un punto y nadie se entera.",
        "La torre no lleva la cuenta. Tú tampoco deberías.",
    };

    private static string Key(int floor, int game)
    {
        return floor + ":" + game;
    }

    public static int FailuresOf(int floor, int game)
    {
        int value;
        return failures.TryGetValue(Key(floor, game), out value) ? value : 0;
    }

    /// <summary>Anota un intento perdido. Devuelve true cuando toca ofrecer la
    /// ayuda — o sea en el decimo, el vigesimo, y asi.
    ///
    /// SIGUE OFRECIENDO cada diez y no solo una vez: alguien que rechazo la
    /// ayuda en el intento diez y llego al veinte merece que se la vuelvan a
    /// ofrecer. Rechazar no es "no me la muestres nunca mas".</summary>
    public static bool RegisterFailure(int floor, int game)
    {
        string key = Key(floor, game);

        int value;
        failures.TryGetValue(key, out value);

        value++;
        failures[key] = value;

        return value % HelpEvery == 0;
    }

    /// <summary>Una frase al azar, distinta de la ultima que salio.</summary>
    public static string Phrase()
    {
        if (Phrases.Length <= 1) return Phrases[0];

        int index = Random.Range(0, Phrases.Length);
        if (index == lastPhrase) index = (index + 1) % Phrases.Length;

        lastPhrase = index;
            return Phrases[index];
    }

    private static int lastPhrase = -1;

    /// <summary>Al ganar el minijuego se olvida la cuenta: la ayuda es para el
    /// que esta atascado, y ganar es dejar de estarlo.</summary>
    public static void Clear(int floor, int game)
    {
        failures.Remove(Key(floor, game));
    }

    public static void ClearAll()
    {
        failures.Clear();
    }
}