using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Que gana el jugador al superar un minijuego, sorteado UNA vez y recordado
/// para siempre.
///
/// ====================== LA SEMILLA ES POR MINIJUEGO ======================
///
/// No hay una semilla del juego ni una del piso: hay una por cada minijuego,
/// guardada bajo su propia clave `piso:numero`. Eso es lo que hace que abrir
/// el librero de al lado no pise lo que ya se sorteo en este, y es tambien lo
/// que deja que el sistema sirva tal cual para los libreros que todavia no
/// existen — un minijuego nuevo es una clave nueva, no un caso nuevo.
///
/// ====================== SE SORTEA UNA SOLA VEZ ======================
///
/// La primera vez que se pregunta por un minijuego se sortea y se guarda el
/// RESULTADO, no solo la semilla. Despues de eso `Plan` devuelve siempre lo
/// mismo, pase lo que pase: reintentar, cambiar de dificultad, cerrar el
/// libro, cerrar el juego y volver a cargar.
///
/// SE GUARDA EL RESULTADO Y NO SOLO LA SEMILLA, y es a proposito. Una semilla
/// solo reproduce el mismo sorteo mientras el ALGORITMO no cambie: el dia que
/// alguien agregue una habilidad al pool, la misma semilla daria otro
/// resultado y el libro empezaria a prometer algo distinto de lo que entrega.
/// Guardando el resultado, lo prometido es lo entregado para siempre. La
/// semilla se guarda igual, porque es lo que el encargo pide y porque sirve
/// para rastrear de donde salio un sorteo.
///
/// ====================== LA DIFICULTAD, SOLO LA PRIMERA VEZ ======================
///
/// Decide cuantas unidades se sortean, pero solo en el momento del sorteo.
/// Despues la dificultad puede cambiar todas las veces que quiera: el
/// resultado ya esta escrito. Es la unica lectura que hace compatibles las
/// dos reglas del encargo —"la dificultad influye" y "cambiar la dificultad
/// no debe regenerar"— sin que se contradigan.
/// </summary>
public static class MiniGameRewards
{
    /// <summary>Cuantas unidades de mejora reparte cada dificultad. Hasta
    /// tres, que es el tope pedido.</summary>
    public static int UnitsFor(DifficultyLevel level)
    {
        switch (level)
        {
            case DifficultyLevel.Dificil: return 3;
            case DifficultyLevel.Facil: return 1;
            default: return 2;
        }
    }

    /// <summary>Probabilidad de que una unidad caiga sobre una habilidad que
    /// ya salio en este mismo sorteo.
    ///
    /// ES LO QUE PRODUCE LOS TRES REPARTOS QUE SE PIDIERON. Con esta chance,
    /// tres unidades pueden salir como tres habilidades distintas, como dos y
    /// una, o como tres de la misma — sin escribir los tres casos a mano. Un
    /// poco por debajo de la mitad para que repartir siga siendo lo mas
    /// comun: concentrar las tres en una sola es el premio raro.</summary>
    private const float RepeatChance = 0.4f;

    /// <summary>Lo que gana un minijuego: una habilidad y cuantas unidades de
    /// mejora le tocan.</summary>
    public struct Entry
    {
        public SpecialAbilityType Ability;
        public int Units;
    }

    /// <summary>El resultado guardado de un minijuego.</summary>
    private struct Plan
    {
        public int Seed;
        public List<SpecialAbilityType> Units;   // una entrada por unidad
    }

    private static readonly Dictionary<string, Plan> cache = new Dictionary<string, Plan>();
    private static bool loaded;

    private static string Key(int floor, int game)
    {
        return floor.ToString(CultureInfo.InvariantCulture) + ":"
            + game.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Lo que este minijuego va a dar. Lo sortea la primera vez y
    /// despues devuelve siempre lo mismo.
    ///
    /// La misma llamada sirve para mostrarlo en el libro y para entregarlo al
    /// ganar, que es lo que garantiza que lo prometido y lo entregado no
    /// puedan separarse.</summary>
    public static Entry[] For(int floor, int game, DifficultyLevel level)
    {
        EnsureLoaded();

        string key = Key(floor, game);

        Plan plan;
        if (!cache.TryGetValue(key, out plan))
        {
            plan = Roll(level, game);
            cache[key] = plan;
            Save();
        }

        return Group(plan.Units);
    }

    /// <summary>La semilla con la que se sorteo este minijuego, o 0 si
    /// todavia no se sorteo. Para diagnostico.</summary>
    public static int SeedOf(int floor, int game)
    {
        EnsureLoaded();

        Plan plan;
        return cache.TryGetValue(Key(floor, game), out plan) ? plan.Seed : 0;
    }

    /// <summary>Si este minijuego ya tiene resultado.</summary>
    public static bool HasPlan(int floor, int game)
    {
        EnsureLoaded();
        return cache.ContainsKey(Key(floor, game));
    }

    private static Plan Roll(DifficultyLevel level, int game)
    {
        int seed = Random.Range(1, int.MaxValue);

        // Se sortea con un generador PROPIO sembrado, y no con el global. El
        // global lo comparte todo el juego: sembrarlo aca le correria la
        // secuencia al generador del mapa y a todo lo demas.
        System.Random rng = new System.Random(seed);

        List<SpecialAbilityType> pool = Pool(game);

        Plan plan = new Plan { Seed = seed, Units = new List<SpecialAbilityType>() };

        if (pool.Count == 0) return plan;

        int units = UnitsFor(level);

        for (int i = 0; i < units; i++)
        {
            bool repeat = plan.Units.Count > 0 && rng.NextDouble() < RepeatChance;

            SpecialAbilityType pick = repeat
                ? plan.Units[rng.Next(plan.Units.Count)]
                : pool[rng.Next(pool.Count)];

            plan.Units.Add(pick);
        }

        return plan;
    }

    // ====================== CADA MINIJUEGO ENSENIA LO SUYO ======================
    //
    // Pedido (L3-12): "setear hasta 5 habilidades que podrán ser
    // desbloqueadas por minijuegos, que no sea completamente aleatorio entre
    // todas las habilidades, sino que dependiendo del minijuego y como se
    // juegue hay que detectar qué habilidades especiales corresponderían más
    // para cada minijuego, donde son hasta 3 desbloqueos por pasártelo y ahí
    // sí tendrá ese toque de aleatoriedad de elegir 3 entre las 5".
    //
    // Lo de "hasta 3" YA ESTABA: `UnitsFor` reparte 1, 2 o 3 unidades según
    // la dificultad. Lo único que faltaba era de dónde salen.
    //
    // ====================== EL INDICE ES LA ESPECIE ======================
    //
    // `game` no es "el enésimo librero del piso" en el sentido de que
    // cualquiera pueda tocar cualquier juego: cada índice ES un minijuego
    // (ver `BookMiniGameRuntime.IsLiveFor`, que despacha por ese mismo
    // número). Así que la tabla se puede escribir por índice sin inventar un
    // identificador nuevo.
    //
    // ====================== Y EL CRITERIO ======================
    //
    // Cada lista se eligió por la DESTREZA que el minijuego entrena, no por
    // el nombre. El porqué de cada una está escrito al lado: sin eso, la
    // tabla es imposible de mantener y el próximo que la toque la va a
    // llenar al azar otra vez.
    private static List<SpecialAbilityType> Pool(int game)
    {
        SpecialAbilityType[] curated = CuratedPool(game);

        if (curated != null)
        {
            List<SpecialAbilityType> shortlist = new List<SpecialAbilityType>();

            for (int i = 0; i < curated.Length; i++)
            {
                // La exclusión de las del Centro vale también acá: si alguna
                // se colara en una lista, saldría por la misma puerta.
                if (EnergyDonation.IsCenterAbility(curated[i])) continue;

                shortlist.Add(curated[i]);
            }

            if (shortlist.Count > 0) return shortlist;
        }

        return FullPool();
    }

    /// <summary>La lista corta de este minijuego, o null si no tiene.
    ///
    /// SIN LISTA CAE AL POOL COMPLETO, que es el comportamiento de antes: un
    /// minijuego nuevo funciona desde el primer día y se le escribe su lista
    /// cuando se sepa qué entrena.</summary>
    private static SpecialAbilityType[] CuratedPool(int game)
    {
        switch (game)
        {
            // ---------- 0: LA BALANZA ----------
            //
            // Mantener el Centro sobre una viga que se inclina. Lo que
            // entrena es AGUANTAR: leer lo que se viene y no perder el
            // equilibrio. Las cinco son de control y defensa, no de pegar
            // más fuerte.
            case 0:
                return new[]
                {
                    SpecialAbilityType.AuraDeEspinas,      // castigar al que se arrima
                    SpecialAbilityType.OrbeOrbital,        // una guardia que da vueltas sola
                    SpecialAbilityType.VentiscaHelada,     // frenar la avalancha
                    SpecialAbilityType.GolpeCongelante,    // comprar un segundo
                    SpecialAbilityType.Desvio,             // devolver lo que viene
                };

            // ---------- 1: EL PUENTE DE CENIZA ----------
            //
            // Cruzar algo que se deshace bajo los pies. Entrena MOVERSE: el
            // paso corto, el alcance y salir de donde no conviene quedarse.
            case 1:
                return new[]
                {
                    SpecialAbilityType.Dash,               // el paso que salva
                    SpecialAbilityType.Latigo,             // alcance sin acercarse
                    SpecialAbilityType.Escudo,             // aguantar mas golpes
                    SpecialAbilityType.Cobra,              // llegar lejos de un golpe
                    SpecialAbilityType.ImanDeLoot,         // no volver por lo que quedó atrás
                    SpecialAbilityType.Boomerang,          // pegar y recuperar
                };

            // ---------- 2: EL CIRCUITO DE LA CLAVE / EL ASCENSO ----------
            //
            // Orden, memoria y electricidad. Entrena LA CABEZA: recordar la
            // secuencia y no apurarse. Y el tema es eléctrico, así que la
            // familia del rayo entra por las dos puertas.
            case 2:
                return new[]
                {
                    SpecialAbilityType.TormentaElectrica,  // el tema del circuito
                    SpecialAbilityType.EnergiaEstatica,    // la otra mitad del tema
                    SpecialAbilityType.DadosDeLaSuerte,    // leer lo que va a salir
                    SpecialAbilityType.CrossbowAutomatico, // ritmo constante, sin apurarse
                    SpecialAbilityType.DagaAutomatica,     // lo mismo, de cerca
                };

            // ---------- 3: LA CURA QUE CAE ----------
            //
            // Atajar botiquines esquivando serpientes. Entrena AGUANTAR DE
            // PIE: curarse, robar vida y no cobrar el golpe que viene.
            case 3:
                return new[]
                {
                    SpecialAbilityType.VaritaDeCuracion,   // el tema del minijuego
                    SpecialAbilityType.VampiroAcompanante, // vida que vuelve sola
                    SpecialAbilityType.Dash,               // esquivar lo que cae
                    SpecialAbilityType.TrampasAlMorir,     // sacar algo de la caída
                    SpecialAbilityType.GolpeCongelante,    // parar lo que te alcanzó
                };
        }

        return null;
    }

    /// <summary>El pool de siempre: todas las del jugador menos las del
    /// Centro, que son de otra cosa.
    ///
    /// SE REUSA EL MISMO QUE EL SORTEO VIEJO (ver `AbilityBookProgress.Draw`).
    /// Y NO se filtran las que ya tiene — el encargo pide expresamente que se
    /// puedan mejorar las que ya posee.</summary>
    private static List<SpecialAbilityType> FullPool()
    {
        List<SpecialAbilityType> pool = new List<SpecialAbilityType>();

        SpecialAbilityType[] all = LootDropperBase.CopyAbilityPool();

        for (int i = 0; i < all.Length; i++)
        {
            if (EnergyDonation.IsCenterAbility(all[i])) continue;

            pool.Add(all[i]);
        }

        return pool;
    }

    /// <summary>Junta las unidades repetidas en una sola entrada.</summary>
    private static Entry[] Group(List<SpecialAbilityType> units)
    {
        List<Entry> entries = new List<Entry>();

        for (int i = 0; i < units.Count; i++)
        {
            bool found = false;

            for (int j = 0; j < entries.Count; j++)
            {
                if (entries[j].Ability != units[i]) continue;

                Entry grown = entries[j];
                grown.Units++;
                entries[j] = grown;

                found = true;
                break;
            }

            if (!found) entries.Add(new Entry { Ability = units[i], Units = 1 });
        }

        return entries.ToArray();
    }

    // ==================================================== guardado

    /// <summary>Se lee de `AbilityBookProgress.MiniGameRewards`, que es un
    /// `public static string` y por eso viaja solo en el guardado (ver
    /// `StaticFieldDump`). No hace falta tocar el formato del archivo ni
    /// agregarle campos a `SaveData`.</summary>
    private static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;

        cache.Clear();

        string raw = AbilityBookProgress.MiniGameRewards;
        if (string.IsNullOrEmpty(raw)) return;

        foreach (string chunk in raw.Split(';'))
        {
            if (string.IsNullOrEmpty(chunk)) continue;

            // piso:juego:semilla:id,id,id
            string[] parts = chunk.Split(':');
            if (parts.Length < 4) continue;

            int seed;
            if (!int.TryParse(parts[2], NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out seed))
            {
                continue;
            }

            Plan plan = new Plan { Seed = seed, Units = new List<SpecialAbilityType>() };

            foreach (string id in parts[3].Split(','))
            {
                int value;
                if (string.IsNullOrEmpty(id)) continue;
                if (!int.TryParse(id, NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out value))
                {
                    continue;
                }

                plan.Units.Add((SpecialAbilityType)value);
            }

            cache[parts[0] + ":" + parts[1]] = plan;
        }
    }

    private static void Save()
    {
        List<string> chunks = new List<string>();

        foreach (KeyValuePair<string, Plan> entry in cache)
        {
            string[] ids = new string[entry.Value.Units.Count];

            for (int i = 0; i < ids.Length; i++)
            {
                ids[i] = ((int)entry.Value.Units[i]).ToString(CultureInfo.InvariantCulture);
            }

            chunks.Add(entry.Key + ":"
                + entry.Value.Seed.ToString(CultureInfo.InvariantCulture) + ":"
                + string.Join(",", ids));
        }

        AbilityBookProgress.MiniGameRewards = string.Join(";", chunks);
    }

    /// <summary>Todo a cero. La llama "Empezar de Nuevo", igual que el resto
    /// de los registros.</summary>
    public static void ResetAll()
    {
        cache.Clear();
        loaded = true;
        AbilityBookProgress.MiniGameRewards = "";
    }

    /// <summary>Vuelve a leer del guardado. La llama la carga de una partida:
    /// sin esto, el cache de la partida anterior se quedaria puesto.</summary>
    public static void Reload()
    {
        loaded = false;
        cache.Clear();
    }
}
