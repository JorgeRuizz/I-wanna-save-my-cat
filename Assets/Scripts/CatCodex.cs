using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// El catálogo del Libro de Asistencia: qué entradas existen, en qué categoría
/// están, y cuándo el jugador puede verlas.
///
/// ====================== NO LLEVA UN REGISTRO PROPIO DE DESCUBRIMIENTOS ======================
///
/// Y es la decisión más importante de todo el sistema. La tentación es obvia:
/// una lista de "cosas descubiertas" que se va llenando. Pero el juego YA SABE
/// todo lo que haría falta saber — `PlayerProgress` sabe qué habilidades tiene,
/// `EnergyCenterProgress` qué defensas compró, `AbilityBookProgress` qué
/// desafíos ganó, `CenterLoreProgress` qué le explicaron.
///
/// Un segundo registro en paralelo sería un segundo lugar donde las cosas se
/// marcan, y bastaría con que alguien agregue una forma nueva de conseguir una
/// habilidad y se olvide de avisarle al libro para que el libro mienta. Así que
/// cada entrada trae una PREGUNTA (`isKnown`) que le hace al sistema que ya
/// tiene la respuesta.
///
/// Lo único que se guarda aparte es qué entradas ya LEYÓ el jugador, porque eso
/// no lo sabe nadie más — ver `CatCodexProgress`.
///
/// ====================== POR QUÉ NO ES UN CHATBOT ======================
///
/// El encargo lo pide expresamente, y la estructura lo garantiza sola: no hay
/// ningún sitio donde se escriba texto. El jugador elige una categoría y una
/// entrada de una lista cerrada, y lee lo que esa entrada dice. No hay forma de
/// preguntar algo que no esté en el catálogo.
///
/// ====================== AGREGAR CONTENIDO ======================
///
/// Una entrada nueva es una línea en `Build()`. No hace falta tocar la ventana,
/// ni el índice, ni el guardado: la ventana dibuja lo que el catálogo le dé y
/// el guardado solo recuerda identificadores.
/// </summary>
public static class CatCodex
{
    public enum Category
    {
        Mecanicas,
        Flechas,
        Habilidades,
        Libreros,
        Minijuegos,
        Centros,
        Energia,
    }

    /// <summary>Una entrada del libro.
    ///
    /// `Id` ES LO QUE SE GUARDA y por eso es una cadena y no un índice: un
    /// índice se corre solo con que alguien inserte una entrada en el medio, y
    /// entonces el jugador vería marcadas como leídas unas entradas que nunca
    /// abrió. Con nombres, insertar en el medio no mueve nada.</summary>
    public class Entry
    {
        public string Id;
        public Category Category;
        public string Title;
        public string[] Body;

        /// <summary>Si el jugador ya descubrió esto. Ver el comentario de la
        /// clase: la respuesta la da siempre otro sistema.</summary>
        public System.Func<bool> IsKnown;

        /// <summary>Qué minijuego abre el botón Play, o -1 si esta entrada no
        /// es un minijuego. Ver `CatCodexWindow`.</summary>
        public int PlayableGame = -1;

        /// <summary>Contenido propio de la entrada, dibujado después del
        /// cuerpo.
        ///
        /// ====================== POR QUE HIZO FALTA ======================
        ///
        /// Casi todas las entradas son título y párrafos, y para eso alcanza
        /// `Body`. La de la coneja no: pedido textual, lleva "una card
        /// dibujada de la coneja como si fuera una habilidad con título,
        /// sprite y pequeño texto poético, y afuera del card todo ya
        /// detallado", MAS una lista de prioridades que el jugador reordena
        /// con clics.
        ///
        /// Eso no es texto, y meterlo como un caso especial dentro de
        /// `CatCodexWindow` —un `if (entry.Id == "coneja")` -- habría puesto
        /// el dibujo de UNA entrada adentro del que dibuja TODAS. Con el
        /// hueco, cada entrada que necesite algo propio lo trae.</summary>
        public System.Action<Transform> ExtraContent;

        public bool Known => IsKnown == null || IsKnown();

        public bool IsNew => Known && !CatCodexProgress.HasRead(Id);
    }

    private static readonly List<Entry> entries = new List<Entry>();
    private static bool built;

    /// <summary>Todas las entradas del catálogo, descubiertas o no. Quien las
    /// muestre tiene que filtrar por `Known` — ver `KnownIn`.</summary>
    public static List<Entry> All
    {
        get
        {
            EnsureBuilt();
            return entries;
        }
    }

    /// <summary>Las entradas descubiertas de una categoría, en orden de
    /// catálogo.
    ///
    /// SE FILTRA ACÁ Y NO EN LA VENTANA, para que no haya ningún camino por el
    /// que una entrada no descubierta llegue a dibujarse. "No revelar
    /// mecánicas que todavía no haya descubierto" es del encargo, y una regla
    /// así conviene que viva en un solo sitio.</summary>
    public static List<Entry> KnownIn(Category category)
    {
        EnsureBuilt();

        List<Entry> found = new List<Entry>();

        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].Category != category) continue;
            if (!entries[i].Known) continue;

            found.Add(entries[i]);
        }

        return found;
    }

    /// <summary>Cuántas entradas nuevas tiene una categoría. Lo usa el índice
    /// para poner su marca.</summary>
    public static int NewCountIn(Category category)
    {
        List<Entry> known = KnownIn(category);
        int count = 0;

        for (int i = 0; i < known.Count; i++)
        {
            if (known[i].IsNew) count++;
        }

        return count;
    }

    /// <summary>Cuántas entradas nuevas hay en todo el libro. Lo mira el ícono
    /// del HUD para avisar sin que el jugador tenga que abrirlo.</summary>
    public static int TotalNewCount()
    {
        EnsureBuilt();

        int count = 0;

        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].IsNew) count++;
        }

        return count;
    }

    public static string NameOf(Category category)
    {
        switch (category)
        {
            case Category.Mecanicas: return "Cómo funciona esto";
            case Category.Flechas: return "Las flechas";
            case Category.Habilidades: return "Lo que sabes hacer";
            case Category.Libreros: return "Los libreros";
            case Category.Minijuegos: return "Los desafíos";
            case Category.Centros: return "Los centros";
            default: return "La energía";
        }
    }

    // ==================================================== el catálogo

    private static void Add(Entry entry)
    {
        // SIN DUPLICADOS, Y SE COMPRUEBA ACÁ. El encargo lo pide, y el único
        // modo de que entren dos iguales es que alguien repita un `Id` al
        // agregar contenido — así que la comprobación va donde se agrega y no
        // donde se muestra.
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].Id != entry.Id) continue;

            Debug.LogWarning("CODEX: la entrada '" + entry.Id + "' ya existía. "
                + "Se ignora la repetida.");
            return;
        }

        entries.Add(entry);
    }

    private static void EnsureBuilt()
    {
        if (built) return;
        built = true;

        Build();
    }

    /// <summary>Lo que el libro sabe. Agregar contenido es agregar acá.</summary>
    private static void Build()
    {
        BuildMechanics();
        BuildArrows();
        BuildAbilities();
        BuildBookshelves();
        BuildMiniGames();
        BuildCenters();
        BuildEnergy();
    }

    private static void BuildMechanics()
    {
        // SE CUELGAN DE `CenterLoreProgress`, que es el registro de qué le
        // explicó ya el Centro al jugador. O sea que una mecánica aparece en el
        // libro exactamente cuando el Centro terminó de contarla, ni antes ni
        // después, y no hizo falta marcar nada por separado.
        Add(new Entry
        {
            Id = "mec.piso",
            Category = Category.Mecanicas,
            Title = "Apagar un piso",
            IsKnown = () => CenterLoreProgress.FloorToldOnce,
            Body = new[]
            {
                "Un piso no se cruza: se apaga.",
                "Mientras quede una grieta latiendo, la horda no se termina y la "
                + "salida sigue sellada. No cuentes enemigos: cuenta grietas.",
            },
        });

        Add(new Entry
        {
            Id = "mec.grietas",
            Category = Category.Mecanicas,
            Title = "Las grietas",
            IsKnown = () => CenterLoreProgress.RiftsToldOnce,
            Body = new[]
            {
                "Son de donde sale todo.",
                "Cada grieta deja un guardián cuando cede, y ese guardián tiene "
                + "lo que ella guardaba.",
            },
        });

        Add(new Entry
        {
            Id = "mec.escolta",
            Category = Category.Mecanicas,
            Title = "Por qué te siguen a ti",
            IsKnown = () => CenterLoreProgress.HordeToldOnce,
            Body = new[]
            {
                "No vienen por ti: vienen por el centro.",
                "Él no sabe correr y no sabe defenderse. Eso te toca a ti.",
            },
        });

        Add(new Entry
        {
            Id = "mec.muerte",
            Category = Category.Mecanicas,
            Title = "Caer no cuesta nada",
            IsKnown = () => CenterLoreProgress.ProgressToldOnce,
            Body = new[]
            {
                "Lo que aprendes no se queda en el piso donde lo aprendiste.",
                "Los gatos usan la caída para que la misión no se pierda: por eso "
                + "morir cuesta tiempo y nada más. El fondo que hoy parece "
                + "imposible, un día no lo va a ser.",
            },
        });
    }

    private static void BuildArrows()
    {
        Add(new Entry
        {
            Id = "arma.flechas",
            Category = Category.Flechas,
            Title = "El carcaj",
            IsKnown = () => true,
            Body = new[]
            {
                "Aquí puedes ordenar las flechas que ya conoces.",
                "El orden también cambia el inventario del HUD y será el que use TAB.",
                "Las fichas vacías conservan su lugar, pero no se podrán elegir con TAB.",
            },
            ExtraContent = ArrowOrderCodexUI.Build,
        });
    }

    private static void BuildAbilities()
    {
        // UNA ENTRADA POR HABILIDAD, Y LA PREGUNTA ES LA DEL JUEGO.
        // `AbilityPickup.IsUnlocked` es la misma función que decide si el
        // ícono del HUD se ve, así que el libro y el HUD no pueden
        // contradecirse. Y recorriendo el pool en vez de escribir la lista a
        // mano, una habilidad nueva entra en el libro el día que entra en el
        // juego, sin que nadie se acuerde de esto.
        SpecialAbilityType[] pool = LootDropperBase.CopyAbilityPool();

        for (int i = 0; i < pool.Length; i++)
        {
            SpecialAbilityType type = pool[i];

            Add(new Entry
            {
                Id = "hab." + (int)type,
                Category = Category.Habilidades,
                Title = AbilityPickup.GetLabel(type),
                IsKnown = () => AbilityPickup.IsUnlocked(type),
                Body = BuildAbilityBody(type),
            });
        }
    }

    private static string[] BuildAbilityBody(SpecialAbilityType type)
    {
        List<string> lines = new List<string>();

        if (AbilityUpgradeRegistry.HasUpgrade(type))
        {
            lines.Add("Tiene cinco niveles de mejora. Los suben los cofres, los "
                + "libreros y la tienda.");
        }
        else
        {
            lines.Add("No tiene niveles: una vez que es tuya, es tuya entera.");
        }

        return lines.ToArray();
    }

    private static void BuildBookshelves()
    {
        Add(new Entry
        {
            Id = "lib.que",
            Category = Category.Libreros,
            Title = "Qué es un librero",
            // Se descubre al ganar el primero, que es cuando el jugador ya
            // sabe de qué se trata. Antes de eso el libro no se lo cuenta.
            IsKnown = () => AbilityBookProgress.DoneCount(
                EnergyCenterBallLibrary.CurrentFloor) > 0,
            Body = new[]
            {
                "Tres por piso, y cada uno guarda un desafío.",
                "Ganar uno desbloquea la clave de siete cifras de un candado de "
                + "la puerta — del mismo color que el librero.",
            },
        });

        Add(new Entry
        {
            Id = "lib.orden",
            Category = Category.Libreros,
            Title = "Están encadenados",
            IsKnown = () => AbilityBookProgress.DoneCount(
                EnergyCenterBallLibrary.CurrentFloor) > 0,
            Body = new[]
            {
                "El segundo no se abre hasta que el primero cede, y el tercero "
                + "hasta que el segundo.",
                "Si encuentras uno sellado, no está roto: le falta el anterior.",
            },
        });
    }

    private static void BuildMiniGames()
    {
        // SOLO EL PRIMERO, porque solo el primero existe. Los otros dos
        // entran acá el día que tengan reglas; inventarles una ficha ahora
        // sería prometerle al jugador algo que no puede jugar.
        Add(new Entry
        {
            Id = "mini.0",
            Category = Category.Minijuegos,
            Title = "El peso del mundo",
            IsKnown = () => true,
            PlayableGame = 0,
            Body = new[]
            {
                "El centro no se conduce: se golpea.",
                "Cada dagazo lo lanza fuerte y se apaga enseguida, como un globo. "
                + "Busca la llave y llévalo al candado.",
                "Caerse no cuesta nada más que el camino andado: los intentos son "
                + "ilimitados.",
            },
        });
    }

    private static void BuildCenters()
    {
        // SOLO LOS DESCUBIERTOS, que es el pedido. El primero se descubre al
        // empezar —lo tienes desde el tutorial— y el segundo recién cuando lo
        // despiertas.
        Add(new Entry
        {
            Id = "centro.tierra",
            Category = Category.Centros,
            Title = "La Tierra",
            IsKnown = () => true,
            Body = new[]
            {
                "El que te acompaña desde el techo.",
                "No sabe correr ni defenderse, pero abre los sellos que la fuerza "
                + "no abre. Si lo apagan, se apaga lo que te trajo hasta aquí.",
            },
        });

        Add(new Entry
        {
            Id = "centro.luna",
            Category = Category.Centros,
            Title = "La Luna",
            IsKnown = () => DormantEnergyCenter.AlreadyDecidedThisRun,
            Body = new[]
            {
                "Dormía en el pasillo de salida del primer piso.",
                "Se despierta donando energía, y cuanta más le mandes más trae "
                + "puesto. Por ahora hace lo mismo que la Tierra.",
            },
        });
    }

    private static void BuildEnergy()
    {
        Add(new Entry
        {
            Id = "ene.que",
            Category = Category.Energia,
            Title = "Qué es la energía",
            IsKnown = () => CenterLoreProgress.FloorToldOnce,
            Body = new[]
            {
                "No son monedas: es energía, y no se pierde nunca.",
                "Todo lo que se rompe allá abajo guarda algo así.",
            },
        });

        Add(new Entry
        {
            Id = "ene.muerte",
            Category = Category.Energia,
            Title = "Lo que se te escapa al caer",
            // Se descubre la primera vez que pasa, y eso lo sabe `RunStats`:
            // si ya moriste alguna vez, ya lo viste.
            IsKnown = () => PlayerProgress.FurthestClearedRound > 0,
            Body = new[]
            {
                "Al caer, la energía que no gastaste se te escapa del cuerpo.",
                "Sale volando en monedas y queda tirada donde caíste. Se puede "
                + "recoger — pero la que termine en un hueco se perdió de verdad.",
            },
        });

        // La de la coneja se arma aparte: trae una carta dibujada y una lista
        // que el jugador reordena, y eso no cabe en `Body`. Ver
        // `RabbitCodexEntry`.
        Add(RabbitCodexEntry.Build());
    }

    /// <summary>Vuelve a construir el catálogo. La llama "Empezar de Nuevo":
    /// las preguntas de descubrimiento son cierres sobre estado estático, así
    /// que se reevalúan solas, pero rearmar deja el libro limpio por si alguna
    /// entrada futura guardara algo.</summary>
    public static void ResetAll()
    {
        entries.Clear();
        built = false;
    }
}
