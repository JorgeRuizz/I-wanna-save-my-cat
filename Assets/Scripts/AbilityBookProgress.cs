using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Qué minijuegos de librero lleva ganados, qué libros ya entregó y qué
/// desafío dejó a medias.
///
/// TRES ESTADOS DISTINTOS QUE VIVEN JUNTOS, y conviene separarlos:
///
/// - **Lo ganado** (`Completed`) es permanente. Un minijuego aprobado queda
///   aprobado para siempre: ni morir, ni la tecla R, ni cerrar el juego lo
///   borran. Es lo que permite repartir los tres desafíos de un piso entre
///   varias sesiones.
/// - **Lo pausado** (`PausedSession`) es temporal. Es el desafío que el
///   jugador CONGELÓ a mitad, con todo lo necesario para retomarlo donde
///   estaba.
/// - **Lo entregado** (`Delivered`) registra el conocimiento que el Centro ya
///   llevó a su candado. Es independiente de la victoria: morir antes de
///   entregarlo conserva el libro pendiente; morir después no lo devuelve.
///
///   OJO: pausado no es lo mismo que "con el libro cerrado". Cerrar el libro
///   deja el desafío CORRIENDO y no escribe nada acá (ver `BalanceMiniGame`,
///   que explica por qué son dos cosas distintas y qué riesgo trae la
///   diferencia). Esta anotación solo existe si el jugador apretó pausa.
///
/// TODO VIAJA EN `string` Y NO EN VEINTE CAMPOS. El guardado de este juego
/// (`StaticFieldDump`) solo sabe de `int`, `bool`, `float`, `string` y enums —
/// no de listas ni de arreglos (ver su comentario, que explica por qué la
/// lista de tipos es corta a propósito). Empaquetando en texto, agregar un dato
/// nuevo al desafío pausado no obliga a tocar `SaveData` ni `SaveSlots`: entra
/// en el mismo campo.
///
/// EL MAPA NO SE GUARDA: SE GUARDA SU SEMILLA. Un recorrido de 150x100 celdas
/// serializado sería un archivo enorme y frágil; la semilla son cuatro bytes y
/// vuelve a generar EXACTAMENTE el mismo mapa (ver
/// `AbilityBookMiniMap.Create`, que siembra su propio azar). Es la misma idea
/// con la que el juego guarda sus pisos (`ProceduralLevelSeed`).
/// </summary>
public static class AbilityBookProgress
{
    /// <summary>Cuántos minijuegos hay que ganar por piso para que el Centro
    /// aprenda a forzar los candados de ese piso.</summary>
    public const int GamesPerFloor = 3;

    /// <summary>Los ganados, como "piso:juego" separados por coma. Ej:
    /// "1:0,1:2,2:0". Texto y no números sueltos porque el guardado no acepta
    /// arreglos — ver el comentario de la clase.</summary>
    public static string Completed = "";

    /// <summary>Libros de conocimiento ya entregados a su slot del bookshelf,
    /// con el mismo formato piso:juego que `Completed`. `LevelExitDoor`
    /// comprueba este estado aparte de las llaves y el generador no recrea un
    /// ejemplar que ya está representado en el estante.</summary>
    public static string Delivered = "";

    /// <summary>Qué habilidad enseña cada librero, sorteado UNA VEZ por
    /// partida: ids del enum separados por coma, en orden de hueco.
    ///
    /// POR QUÉ SE GUARDA Y NO SE SORTEA AL ABRIR EL LIBRO. Se pidió que las
    /// habilidades no cambien "sin ninguna razón aparente válida", y sortear
    /// al abrir rompe eso de la forma más fea posible: el jugador mira un
    /// librero, ve que enseña Boomerang, se va a pelear, vuelve, y ahora
    /// enseña otra cosa. Peor todavía con un desafío vencido — habría
    /// aprendido una habilidad y el cartel mostraría otra.
    ///
    /// VIAJA EN EL AUTOGUARDADO SIN TOCAR NADA, y esa es la mitad del motivo
    /// de que viva acá: `SaveSlots` ya captura y restaura los estáticos de
    /// esta clase entera (ver `SaveSlots.Capture`). Un campo nuevo acá se
    /// guarda y se carga solo. Es texto y no un arreglo porque el guardado no
    /// sabe de arreglos (ver el comentario de la clase).
    ///
    /// SE SORTEA EN UN SOLO LUGAR: `ResetAll`, o sea al empezar partida
    /// nueva. Cargar un guardado restaura el sorteo que esa partida ya tenía;
    /// reiniciar la escena con R no lo toca; volver a abrir un librero
    /// vencido tampoco. La única forma de ver habilidades nuevas es empezar
    /// de nuevo, que es justo cuando el jugador espera que todo cambie.</summary>
    public static string Assignments = "";

    /// <summary>El resultado sorteado de cada minijuego, con su semilla (ver
    /// `MiniGameRewards`). Formato: `piso:juego:semilla:id,id,id` separados
    /// por punto y coma.
    ///
    /// Es un `public static string` y por eso viaja solo en el guardado —
    /// `StaticFieldDump` vuelca esta clase entera, asi que no hubo que tocar
    /// `SaveData` ni el formato del archivo.</summary>
    public static string MiniGameRewards = "";

    /// <summary>Las claves de los candados de este piso (ver `MiniGameCodes`).
    /// La longitud depende del candado: el segundo usa tres cifras y los demás
    /// conservan las siete actuales.
    ///
    /// Es un `public static string` y por eso viaja solo en el guardado, igual
    /// que `Assignments` y `MiniGameRewards`. Todo en UNA cadena porque
    /// `StaticFieldDump` no admite arreglos — es el mismo truco de siempre, no
    /// una elección de formato.</summary>
    public static string MiniGameCodes = "";

    /// <summary>Qué habilidad enseña el librero de ese piso y ese hueco.
    ///
    /// EL HUECO ES LA IDENTIDAD DEL LIBRERO. Hoy los libreros todavía no
    /// abren el libro (lo hace el botón de prueba), pero el par piso+juego ya
    /// es lo que distingue un desafío de otro en todo este sistema — es la
    /// misma llave con la que se guarda lo ganado y lo pausado. Cuando
    /// `Bookshelf` abra la ventana, hereda esto sin cambiar nada.</summary>
    public static SpecialAbilityType AbilityFor(int floor, int game)
    {
        List<SpecialAbilityType> draw = DrawList();

        if (draw.Count == 0) return SpecialAbilityType.Boomerang;

        int slot = Mathf.Max(0, (floor - 1) * GamesPerFloor + game);

        return draw[slot % draw.Count];
    }

    /// <summary>El sorteo, desempaquetado. Si no hay ninguno —un guardado
    /// viejo, o una partida que nunca pasó por `ResetAll`— se arma uno ahora y
    /// se deja escrito, así el siguiente que pregunte obtiene lo mismo.</summary>
    private static List<SpecialAbilityType> DrawList()
    {
        List<SpecialAbilityType> list = new List<SpecialAbilityType>();

        if (string.IsNullOrEmpty(Assignments))
        {
            Draw();
            if (string.IsNullOrEmpty(Assignments)) return list;
        }

        string[] parts = Assignments.Split(',');

        for (int i = 0; i < parts.Length; i++)
        {
            int value;
            if (!int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            {
                continue;
            }

            list.Add((SpecialAbilityType)value);
        }

        return list;
    }

    /// <summary>Reparte las habilidades entre los libreros. Partida nueva.
    ///
    /// UNA BARAJA, NO UNA TIRADA POR HUECO. Sorteando cada hueco por separado
    /// saldrían repetidas enseguida —con veinticinco habilidades y treinta
    /// huecos, la probabilidad de que algún piso enseñe dos veces lo mismo es
    /// altísima— y un piso con dos libreros que enseñan Boomerang se lee como
    /// un error. Barajando y repartiendo, no hay repetidas hasta que se
    /// acaban, y recién ahí se baraja de nuevo.
    ///
    /// SOLO HABILIDADES DEL JUGADOR. Las del Centro de Energía están en el
    /// mismo pozo de loot pero no son suyas: se compran en su tienda y
    /// prenden otro progreso (ver `EnergyDonation.IsCenterAbility`). Un
    /// librero que enseña al mago no puede enseñarle una defensa al Centro.
    ///
    /// NO SIEMBRA EL AZAR, a diferencia del mapa del minijuego (ver
    /// `AbilityBookMiniMap.Create`, que sí lo hace y por eso tiene que
    /// devolverlo como estaba). Acá alcanza con CONSUMIR números del azar
    /// global, que es lo normal: no hace falta reproducir este sorteo nunca
    /// más, porque el resultado queda escrito y guardado.</summary>
    public static void Draw()
    {
        List<SpecialAbilityType> pool = new List<SpecialAbilityType>();

        SpecialAbilityType[] all = LootDropperBase.CopyAbilityPool();

        for (int i = 0; i < all.Length; i++)
        {
            if (EnergyDonation.IsCenterAbility(all[i])) continue;

            pool.Add(all[i]);
        }

        if (pool.Count == 0)
        {
            Assignments = "";
            return;
        }

        // Huecos de sobra: la torre no tiene más pisos que los chakras, y tres
        // libreros por piso. Repartir de más no cuesta nada y evita tener que
        // volver a sortear si algún día la torre crece.
        int slots = (ChakraProgress.MaxLevel + 1) * GamesPerFloor;

        List<int> picked = new List<int>();
        List<SpecialAbilityType> bag = new List<SpecialAbilityType>();

        while (picked.Count < slots)
        {
            if (bag.Count == 0) bag.AddRange(pool);

            int index = Random.Range(0, bag.Count);
            picked.Add((int)bag[index]);
            bag.RemoveAt(index);
        }

        string[] text = new string[picked.Count];
        for (int i = 0; i < picked.Count; i++)
        {
            text[i] = picked[i].ToString(CultureInfo.InvariantCulture);
        }

        Assignments = string.Join(",", text);
    }

    /// <summary>El desafío congelado, o vacío. Un solo libro puede estar
    /// abierto a la vez, así que una sola sesión pausada alcanza.
    ///
    /// LO ESCRIBE UN SOLO MÉTODO EN TODO EL PROYECTO: `BalanceMiniGame.Pause`.
    /// De ahí sale la garantía de que un desafío no pueda estar corriendo y
    /// pausado al mismo tiempo.</summary>
    public static string PausedSession = "";

    // ========================================================== lo ganado

    public static bool IsDone(int floor, int game)
    {
        return Tokens().Contains(Key(floor, game));
    }

    public static void MarkDone(int floor, int game)
    {
        if (IsDone(floor, game)) return;

        Completed = string.IsNullOrEmpty(Completed)
            ? Key(floor, game)
            : Completed + "," + Key(floor, game);
    }

    public static bool IsDelivered(int floor, int game)
    {
        return Tokens(Delivered).Contains(Key(floor, game));
    }

    public static void MarkDelivered(int floor, int game)
    {
        if (IsDelivered(floor, game)) return;

        Delivered = string.IsNullOrEmpty(Delivered)
            ? Key(floor, game)
            : Delivered + "," + Key(floor, game);

        // La marca va al archivo antes de que termine el vuelo visual. Si una
        // escena se interrumpe durante la entrega, al cargar el libro aparece
        // directamente en su slot y no se ejecuta dos veces la llegada.
        SaveSlots.AutoSave();
    }

    public static int DoneCount(int floor)
    {
        int done = 0;
        for (int i = 0; i < GamesPerFloor; i++)
        {
            if (IsDone(floor, i)) done++;
        }

        return done;
    }

    /// <summary>True si este piso ya tiene sus tres desafíos ganados.
    ///
    /// ES LA PREGUNTA QUE ALGÚN DÍA VA A ABRIR LOS CANDADOS, y hoy NO la
    /// consulta nadie. Es deliberado y hay que dejarlo dicho: de los tres
    /// minijuegos existe uno. Conectar la puerta de salida a esta condición
    /// ahora dejaría el juego IMPOSIBLE DE TERMINAR, porque faltarían dos
    /// desafíos que no se pueden jugar.
    ///
    /// La condición se escribe igual —el resto del sistema ya cuenta bien— y
    /// se enchufa cuando los tres existan. Hasta entonces, el único lugar que
    /// tiene que cambiar es `LevelExitDoor`.</summary>
    public static bool AllDone(int floor)
    {
        return DoneCount(floor) >= GamesPerFloor;
    }

    private static string Key(int floor, int game)
    {
        return floor.ToString(CultureInfo.InvariantCulture) + ":"
             + game.ToString(CultureInfo.InvariantCulture);
    }

    private static HashSet<string> Tokens()
    {
        return Tokens(Completed);
    }

    private static HashSet<string> Tokens(string source)
    {
        HashSet<string> set = new HashSet<string>();
        if (string.IsNullOrEmpty(source)) return set;

        string[] parts = source.Split(',');
        for (int i = 0; i < parts.Length; i++)
        {
            if (!string.IsNullOrEmpty(parts[i])) set.Add(parts[i]);
        }

        return set;
    }

    // ========================================================= lo pausado

    /// <summary>El desafío a medias, desempaquetado.</summary>
    public class Session
    {
        public int Floor;
        public int Game;
        public int Seed;
        public float BallX;
        public float BallY;
        public bool HasKey;
        public float Elapsed;
        public int Falls;
        // Fracción actual del recorrido (0–1), no el máximo histórico.
        // -1 marca sesiones antiguas que todavía no guardaban este dato.
        public float Progress = -1f;

        /// <summary>Datos específicos de un desafío que no caben en los
        /// campos comunes. Se guarda en Base64 dentro de `PausedSession` para
        /// conservar el formato antiguo del minijuego 0 y permitir que otros
        /// índices serialicen sus estados versionados.</summary>
        public string Payload = "";

        /// <summary>La dificultad con la que se empezó ESTE desafío.
        ///
        /// NO ES LA DE LA PARTIDA. El minijuego pregunta la suya cada vez que
        /// se empieza o se reintenta (ver `BalanceMiniGame.Show`), así que un
        /// desafío pausado tiene que acordarse de cuál eligió: de ella salen
        /// el tamaño del mapa, cuántos peligros hay y —sobre todo— cuánto
        /// tiempo queda. Retomar con otra dificultad sería retomar otro
        /// desafío.</summary>
        public DifficultyLevel Difficulty;
    }

    public static void SaveSession(Session s)
    {
        if (s == null)
        {
            ClearSession();
            return;
        }

        PausedSession = string.Join("|", new[]
        {
            s.Floor.ToString(CultureInfo.InvariantCulture),
            s.Game.ToString(CultureInfo.InvariantCulture),
            s.Seed.ToString(CultureInfo.InvariantCulture),
            s.BallX.ToString("R", CultureInfo.InvariantCulture),
            s.BallY.ToString("R", CultureInfo.InvariantCulture),
            s.HasKey ? "1" : "0",
            s.Elapsed.ToString("R", CultureInfo.InvariantCulture),
            s.Falls.ToString(CultureInfo.InvariantCulture),
            ((int)s.Difficulty).ToString(CultureInfo.InvariantCulture),
            Mathf.Clamp01(s.Progress).ToString("R", CultureInfo.InvariantCulture),
            string.IsNullOrEmpty(s.Payload) ? ""
                : System.Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(s.Payload)),
        });
    }

    /// <summary>El desafío guardado, si es ESTE. Devuelve null si no hay
    /// ninguno o si el guardado es de otro piso u otro minijuego — retomar un
    /// desafío que no es el que se abrió sería peor que empezarlo de nuevo.</summary>
    public static Session LoadSession(int floor, int game)
    {
        if (string.IsNullOrEmpty(PausedSession)) return null;

        string[] p = PausedSession.Split('|');

        // OCHO CAMPOS SON EL MÍNIMO HISTÓRICO. La dificultad se agregó como
        // noveno y el progreso como décimo, ambos opcionales para aceptar
        // sesiones antiguas sin borrar su checkpoint.
        if (p.Length < 8) return null;

        Session s = new Session();

        if (!int.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out s.Floor)) return null;
        if (!int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out s.Game)) return null;
        if (s.Floor != floor || s.Game != game) return null;

        int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out s.Seed);
        float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out s.BallX);
        float.TryParse(p[4], NumberStyles.Float, CultureInfo.InvariantCulture, out s.BallY);
        s.HasKey = p[5] == "1";
        float.TryParse(p[6], NumberStyles.Float, CultureInfo.InvariantCulture, out s.Elapsed);
        int.TryParse(p[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out s.Falls);

        // Un guardado viejo no la trae: queda en Normal, que es el punto cero
        // de este juego (ver `GameDifficulty`).
        s.Difficulty = DifficultyLevel.Normal;

        int level;
        if (p.Length > 8 && int.TryParse(p[8], NumberStyles.Integer,
                CultureInfo.InvariantCulture, out level))
        {
            s.Difficulty = (DifficultyLevel)Mathf.Clamp(level, 0, 2);
        }

        float progress;
        if (p.Length > 9 && float.TryParse(p[9], NumberStyles.Float,
                CultureInfo.InvariantCulture, out progress))
        {
            s.Progress = Mathf.Clamp01(progress);
        }

        if (p.Length > 10 && !string.IsNullOrEmpty(p[10]))
        {
            try
            {
                s.Payload = System.Text.Encoding.UTF8.GetString(
                    System.Convert.FromBase64String(p[10]));
            }
            catch (System.FormatException)
            {
                // Los campos comunes siguen siendo recuperables; el proveedor
                // del índice inicia su estado específico de forma segura.
                s.Payload = "";
            }
        }

        return s;
    }

    public static void ClearSession()
    {
        PausedSession = "";
    }

    /// <summary>Partida nueva: se borra lo ganado, lo pausado, y se reparten
    /// habilidades nuevas entre los libreros.
    ///
    /// ES EL ÚNICO LUGAR DEL PROYECTO QUE SORTEA, y de ahí sale toda la
    /// garantía que se pidió. Lo llama `Shop.StartOver` y nadie más (ver su
    /// lista de `ResetAll`), así que las habilidades de los libreros cambian
    /// exactamente cuando cambia todo lo demás: al empezar de nuevo. Cargar un
    /// guardado restaura el sorteo guardado; la tecla R recarga la escena sin
    /// tocar estáticos; reabrir un librero vencido solo lee.</summary>
    public static void ResetAll()
    {
        Completed = "";
        Delivered = "";
        PausedSession = "";

        Draw();
    }
}
