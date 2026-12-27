using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lo que el jugador le dice al Centro mientras juegan un desafío de librero.
///
/// ====================== SON COMENTARIOS, NO AVISOS ======================
///
/// El juego ya tiene dónde poner la información: los carteles del libro dicen
/// cuánto tiempo queda y cuántas veces te caíste. Esto es otra cosa — es el
/// mago hablándole a la bola que está empujando, y por eso las frases están
/// escritas en segunda persona y sin un solo número adentro.
///
/// Si una frase explica una mecánica, está mal escrita: para eso ya hay un
/// cartel, y el comentario perdería lo único que aporta.
///
/// ====================== CADA MINIJUEGO CON LO SUYO ======================
///
/// Las frases se guardan bajo una clave de dos partes: qué minijuego y qué
/// situación. Un desafío nuevo registra sus propias situaciones y no puede
/// recibir por error un comentario pensado para otro — que es exactamente lo
/// que pasaría con una bolsa única de frases y un `switch` gigante.
///
/// Hoy solo existe el minijuego 1, así que solo él tiene situaciones. No hay
/// nada escrito para los otros dos a propósito: no se sabe todavía qué pasa
/// adentro, y unas frases inventadas para mecánicas que no existen serían
/// trabajo que habría que tirar.
/// </summary>
public static class MiniGamePhrases
{
    /// <summary>Las situaciones que el minijuego 1 sabe distinguir.
    ///
    /// SON DISTINTAS A PROPÓSITO Y SE PARECEN. Caerse en un hueco y que te
    /// caiga un meteorito terminan igual —la bola revienta y vuelve al
    /// principio— pero no significan lo mismo: una es un error de puntería y
    /// la otra es mala suerte con el cielo. Comentarlas con la misma frase
    /// sería el sistema admitiendo que no las distingue.
    ///
    /// `MismoHueco` es la que más trabajo da de detectar y la que más paga:
    /// volver a caer en el AGUJERO EXACTO en el que ya te caíste es la clase
    /// de cosa que alguien que te mira comentaría.</summary>
    public enum Situation
    {
        HoleFall,
        SameHoleAgain,
        MeteorHit,
        TimeOut,

        /// <summary>El jugador acaba de llegar a una vela y todavía no la
        /// pagó: está decidiendo (ver `MiniGameCandle.Arrive`).</summary>
        CandleReached,

        /// <summary>Ya la encendió: hay red abajo, se puede seguir.</summary>
        CandleLit,

        /// <summary>Nada en particular: el mago lo dice para levantar el
        /// ánimo mientras el desafío sigue (ver `BalanceMiniGame`).
        ///
        /// ES LA ÚNICA QUE NO RESPONDE A UN HECHO, y por eso tiene su propio
        /// reloj en vez de un disparador: las demás salen cuando pasa algo
        /// —una caída, un meteorito, llegar a una vela— y ésta sale cuando NO
        /// pasa nada, que es justo cuando hace falta.</summary>
        Animo,
    }

    /// <summary>Cuántas frases recientes se recuerdan por situación. Tres:
    /// cada grupo tiene cuatro o cinco, así que recordar tres garantiza que
    /// nunca salgan dos iguales seguidas y deja margen para que el sorteo
    /// siga pareciendo un sorteo.
    ///
    /// Los dos grupos de velas tienen cinco cada uno, así que entran holgados
    /// en esa cuenta — el tope de memoria ya se limita solo a `bankSize - 2`
    /// (ver `Pick`), que fue el arreglo de cuando un grupo de cuatro con
    /// memoria tres dejaba una sola frase elegible.</summary>
    private const int MemorySize = 3;

    private static readonly Dictionary<string, string[]> banks =
        new Dictionary<string, string[]>();

    private static readonly Dictionary<string, List<string>> recent =
        new Dictionary<string, List<string>>();

    private static bool seeded;

    private static string Key(int gameIndex, Situation situation)
    {
        return gameIndex + ":" + (int)situation;
    }

    /// <summary>Registra las frases de una situación de un minijuego. La
    /// llama cada minijuego con lo suyo — ver `SeedFirstGame`.</summary>
    public static void Register(int gameIndex, Situation situation, string[] lines)
    {
        if (lines == null || lines.Length == 0) return;

        banks[Key(gameIndex, situation)] = lines;
    }

    /// <summary>Una frase al azar de esa situación, evitando las últimas que
    /// salieron. Cadena vacía si ese minijuego no tiene nada escrito para
    /// eso — y entonces quien llama simplemente no dice nada, que es mejor
    /// que decir algo que no venía al caso.</summary>
    public static string Pick(int gameIndex, Situation situation)
    {
        EnsureSeeded();

        string key = Key(gameIndex, situation);

        string[] lines;
        if (!banks.TryGetValue(key, out lines) || lines.Length == 0) return "";

        List<string> seen;
        if (!recent.TryGetValue(key, out seen))
        {
            seen = new List<string>();
            recent[key] = seen;
        }

        // LA MEMORIA ES POR SITUACIÓN Y NO GLOBAL. Con una sola lista, una
        // racha de caídas se comería el recuerdo de los meteoritos y las
        // frases de meteorito volverían a repetirse enseguida.
        //
        // SE ELIGE ENTRE LAS QUE QUEDAN, Y NO SE TIRA HASTA ACERTAR. El primer
        // intento fue sortear al azar y repetir si salía una reciente, con un
        // tope de diez vueltas. Con un grupo de cuatro frases y memoria de
        // tres queda UNA sola elegible, así que diez tiros al azar fallan el
        // 6% de las veces — y en ese 6% el respaldo soltaba cualquiera,
        // incluida la que acababa de decir. Medido: cuatro repeticiones
        // seguidas en cuatro mil frases (ver `Tools/sim_frases_minijuego.py`).
        //
        // Armando la lista de elegibles la repetición es imposible por
        // construcción, no improbable.
        eligible.Clear();

        for (int i = 0; i < lines.Length; i++)
        {
            if (seen.Contains(lines[i])) continue;

            eligible.Add(lines[i]);
        }

        // Si la memoria se comió el grupo entero, se olvida lo más viejo en
        // vez de repetir: con grupos chicos es preferible aflojar el recuerdo
        // a decir dos veces lo mismo.
        if (eligible.Count == 0)
        {
            string oldest = seen.Count > 0 ? seen[0] : null;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i] == oldest) eligible.Add(lines[i]);
            }

            if (eligible.Count == 0) eligible.Add(lines[0]);
        }

        string chosen = eligible[Random.Range(0, eligible.Count)];

        Remember(seen, chosen, lines.Length);

        return chosen;
    }

    /// <summary>Lista de trabajo para no pedirle memoria al recolector en cada
    /// frase. Es segura porque `Pick` no se reentra: se llena y se consume en
    /// la misma llamada.</summary>
    private static readonly List<string> eligible = new List<string>();

    private static void Remember(List<string> seen, string phrase, int bankSize)
    {
        seen.Add(phrase);

        // EL RECUERDO NUNCA PUEDE TAPAR EL GRUPO ENTERO. Con cuatro frases y
        // memoria de tres solo quedaba una elegible, que es como no sortear
        // nada: la secuencia se vuelve previsible. Dejando siempre al menos
        // dos candidatas, el sorteo sigue pareciendo un sorteo.
        int limit = Mathf.Clamp(MemorySize, 1, Mathf.Max(1, bankSize - 2));

        while (seen.Count > limit) seen.RemoveAt(0);
    }

    private static void EnsureSeeded()
    {
        if (seeded) return;
        seeded = true;

        SeedFirstGame();
    }

    /// <summary>Las frases del minijuego 1, "El peso del mundo".
    ///
    /// Viven acá y no adentro de `BalanceMiniGame` para que ese archivo siga
    /// siendo las reglas del desafío y no también su guion. El día que existan
    /// los otros dos, cada uno agrega su método igual que este.</summary>
    private static void SeedFirstGame()
    {
        const int Game = 0;

        Register(Game, Situation.HoleFall, new[]
        {
            "Ups. Perdón.",
            "Eso fue mío, no tuyo.",
            "Te vi irte y no llegué.",
            "Bueno... ahí no era.",
            "Un segundo, que te saco.",
        });

        Register(Game, Situation.SameHoleAgain, new[]
        {
            "Otra vez el mismo. En serio.",
            "Ya conocemos ese agujero, ¿no?",
            "Juro que esta vez lo vi venir.",
            "Dos de dos. Vamos aprendiendo.",
            "Ese hueco y yo tenemos algo pendiente.",
        });

        // ====================== EL ANIMO ======================
        //
        // Pedido: "debe mostrar mensajes motivacionales". En la misma voz que
        // el resto —el mago hablándole al Centro mientras lo empuja— porque
        // son las frases de él y ahora además llevan su cara al lado.
        //
        // NI UNA SOLA PROMETE QUE FALTA POCO. El desafío puede ser largo y una
        // frase que dice "ya casi" cuando faltan tres velas se siente como una
        // burla. Lo que hacen es acompañar: miran lo que el jugador está
        // haciendo bien, no lo que le falta.
        Register(Game, Situation.Animo, new[]
        {
            "Vamos bien. Despacio, pero bien.",
            "Ese último golpe estuvo fino.",
            "Te tengo. Seguimos.",
            "Mírame el pulso: ni tiembla.",
            "Paso a paso, igual que siempre.",
            "Esto se nos está dando.",
            "Tranquilo. El piso no se mueve solo.",
            "Un golpe más y vemos.",
            "Me gusta cómo vas quedando.",
            "No te apures. Nadie nos corre.",
        });

        Register(Game, Situation.MeteorHit, new[]
        {
            "¡Eso vino del cielo, no fui yo!",
            "Mira para arriba de vez en cuando.",
            "No me mires así, eso no lo tiré yo.",
            "El círculo estaba ahí, te lo juro.",
        });

        Register(Game, Situation.TimeOut, new[]
        {
            "Se nos fue el tiempo hablando.",
            "La próxima salimos antes.",
            "Casi. Casi llegábamos.",
            "Vamos otra vez, que ya sé el camino.",
        });

        // ====================== LAS VELAS ======================
        //
        // Dos grupos y no uno, porque son dos momentos distintos y el jugador
        // los distingue: estar PARADO frente a una vela apagada decidiendo si
        // pagarla, y haberla encendido ya. Una sola bolsa mezclada diría
        // "estás asegurado" delante de una vela que todavía no compró — que es
        // la clase de frase que enseña a no leerlas.
        //
        // Las dos primeras de cada grupo son las que se pidieron textualmente;
        // el resto acompaña el mismo tono.
        Register(Game, Situation.CandleReached, new[]
        {
            "No dejes que se apague la vela.",
            "Ahí tienes una vela. Piénsalo, pero no mucho.",
            "Una vela encendida vale más que un atajo.",
            "¿La enciendes? Yo de ti la encendería.",
            "Esa vela es la diferencia entre volver aquí y volver al principio.",
        });

        Register(Game, Situation.CandleLit, new[]
        {
            "Tranquilo, que estás asegurado, dale para adelante.",
            "Vela encendida. Si te caes, nos vemos aquí.",
            "Ya tienes dónde volver. Ahora arriésgate.",
            "Desde aquí para adelante, lo que pase pasa.",
            "Esa luz es tuya. Que no se te apague el ánimo tampoco.",
        });
    }

    /// <summary>Olvida lo recién dicho. La llama "Empezar de Nuevo": una
    /// partida nueva no arrastra qué frases vio la anterior.</summary>
    public static void ResetAll()
    {
        recent.Clear();
    }
}
