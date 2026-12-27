using System.Collections.Generic;
using UnityEngine;
using static CatManualText;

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
        public SpecialAbilityType? Ability;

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

    static CatCodex() { GameLanguage.LanguageChanged += ResetAll; }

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
            case Category.Mecanicas: return L("Cómo jugar", "How to play");
            case Category.Flechas: return L("Flechas", "Arrows");
            case Category.Habilidades: return L("Habilidades", "Abilities");
            case Category.Libreros: return L("Libreros", "Bookshelves");
            case Category.Minijuegos: return L("Desafíos", "Challenges");
            case Category.Centros: return L("Centros", "Cores");
            default: return L("Energía", "Energy");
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
            Title = L("Cómo abrir la salida", "Opening the exit"),
            IsKnown = () => CenterLoreProgress.FloorToldOnce,
            Body = new[]
            {
                L("Busca las grietas que aún laten. Mientras quede una abierta, seguirán llegando enemigos.",
                    "Look for rifts that still pulse. Enemies keep coming while a rift remains open."),
                L("Consulta la hoja de objetivos para ver cuánto te falta antes de bajar.",
                    "Check the objectives sheet to see what remains before descending."),
            },
        });

        Add(new Entry
        {
            Id = "mec.grietas",
            Category = Category.Mecanicas,
            Title = L("Las grietas", "Rifts"),
            IsKnown = () => CenterLoreProgress.RiftsToldOnce,
            Body = new[]
            {
                L("Cada golpe aumenta la tensión de la grieta. Mira la barra morada y toma distancia antes de que se llene.",
                    "Each hit raises the rift’s tension. Watch the purple bar and back away before it fills."),
                L("Cuando se cierre, derrota al guardián y recoge la llave de su color.",
                    "Once it closes, defeat the guardian and take the matching key."),
            },
        });

        Add(new Entry
        {
            Id = "mec.escolta",
            Category = Category.Mecanicas,
            Title = L("Protege al Centro", "Protect the Core"),
            IsKnown = () => CenterLoreProgress.HordeToldOnce,
            Body = new[]
            {
                L("La horda también busca al Centro. Interponte entre él y los enemigos para cubrirlo.",
                    "The horde hunts the Core too. Step between it and the enemies to protect it."),
                L("Un golpe de daga puede sacarlo del peligro. Mira dónde va a aterrizar antes de empujarlo.",
                    "A dagger strike can knock it out of harm’s way. Check where it will land first."),
            },
        });

        Add(new Entry
        {
            Id = "mec.muerte",
            Category = Category.Mecanicas,
            Title = L("Volver a intentarlo", "Trying again"),
            IsKnown = () => CenterLoreProgress.ProgressToldOnce,
            Body = new[]
            {
                L("Conservas lo aprendido al caer. Antes de volver a la pelea, decide qué mejora podría ayudarte esta vez.",
                    "You keep what you learned when you fall. Before going back, decide which upgrade could help this time."),
            },
        });
    }

    private static void BuildArrows()
    {
        Add(new Entry
        {
            Id = "arma.flechas",
            Category = Category.Flechas,
            Title = L("El carcaj", "The quiver"),
            IsKnown = () => true,
            Body = new[]
            {
                L("Arrastra una ficha sobre otra para cambiar el orden de tu inventario. Toca una flecha para ver su efecto.",
                    "Drag a tile onto another to reorder your inventory. Tap an arrow to see its effect."),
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
            Entry entry = new Entry
            {
                Id = "hab." + (int)type,
                Category = Category.Habilidades,
                Ability = type,
                IsKnown = () => AbilityPickup.IsUnlocked(type),
            };
            CatManualText.Describe(entry, type);
            Add(entry);
        }
    }

    private static void BuildBookshelves()
    {
        Add(new Entry
        {
            Id = "lib.que",
            Category = Category.Libreros,
            Title = L("Llave y clave", "Key and code"),
            // Se descubre al ganar el primero, que es cuando el jugador ya
            // sabe de qué se trata. Antes de eso el libro no se lo cuenta.
            IsKnown = () => AbilityBookProgress.DoneCount(
                EnergyCenterBallLibrary.CurrentFloor) > 0,
            Body = new[]
            {
                L("Los tres libreros guardan desafíos. Al vencer uno aprendes la clave del candado del mismo color.",
                    "The three bookshelves hold challenges. Beat one to learn the code for the matching lock."),
                L("También necesitas la llave física que suelta el guardián de la grieta de ese color.",
                    "You also need the physical key dropped by the guardian of the matching rift."),
            },
        });

        Add(new Entry
        {
            Id = "lib.orden",
            Category = Category.Libreros,
            Title = L("El orden de los libros", "Book order"),
            IsKnown = () => AbilityBookProgress.DoneCount(
                EnergyCenterBallLibrary.CurrentFloor) > 0,
            Body = new[]
            {
                L("Vence el primer desafío para abrir el segundo y el segundo para abrir el tercero.",
                    "Beat the first challenge to open the second, then the second to open the third."),
                L("Si un libro sigue sellado, revisa el anterior. Puedes repetir los desafíos superados desde este manual.",
                    "If a book is still sealed, check the previous one. You can replay completed challenges here."),
            },
        });
    }

    private static void BuildMiniGames()
    {
        // Consultar el índice no debe sortear recompensas ni modificar partidas.
        // La primera ficha enseña el recorrido y las siguientes son recuerdos.
        for (int i = 0; i < AbilityBookProgress.GamesPerFloor; i++)
        {
            int game = i;
            Add(new Entry
            {
                Id = "mini." + game,
                Category = Category.Minijuegos,
                Title = L(BookshelfChallenge.TitleFor(game), game == 0 ? "The Weight of the World"
                    : game == 1 ? "The Ash Bridge" : "The Key Circuit"),
                PlayableGame = game,
                IsKnown = () => game == 0 ||
                    AbilityBookProgress.IsDone(EnergyCenterBallLibrary.CurrentFloor, game),
                Body = CatManualText.Challenge(game),
            });
        }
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
            Title = L("La Tierra", "Earth"),
            IsKnown = () => true,
            Body = new[]
            {
                L("Este Centro te acompaña desde lo alto de la torre. Acércalo al libro para entrar al desafío.",
                    "This Core has been with you since the top of the tower. Bring it close to a book to enter a challenge."),
                L("Mira su vida mientras peleas. Busca un lugar seguro antes de dejarlo solo.",
                    "Watch its health during a fight. Find a safe spot before leaving it alone."),
            },
        });

        Add(new Entry
        {
            Id = "centro.luna",
            Category = Category.Centros,
            Title = L("La Luna", "Moon"),
            IsKnown = () => DormantEnergyCenter.AlreadyDecidedThisRun,
            Body = new[]
            {
                L("La Luna espera en el pasillo de salida del primer piso. La energía que le dones al despertarla influye en sus mejoras iniciales.",
                    "The Moon waits in the exit corridor on the first floor. The energy you donate when waking it affects its starting upgrades."),
            },
        });
    }

    private static void BuildEnergy()
    {
        Add(new Entry
        {
            Id = "ene.que",
            Category = Category.Energia,
            Title = L("Monedas y energía", "Coins and energy"),
            IsKnown = () => CenterLoreProgress.FloorToldOnce,
            Body = new[]
            {
                L("Las monedas contienen energía. Recógelas para pagar mejoras o trampas desde la tienda.",
                    "Coins hold energy. Collect them to buy upgrades or traps from the shop."),
                L("Si el Centro recoge una moneda, búscala en el banco de la sección Centros.",
                    "If the Core picks up a coin, look in the bank under Cores."),
            },
        });

        Add(new Entry
        {
            Id = "ene.muerte",
            Category = Category.Energia,
            Title = L("Recuperar energía", "Recovering energy"),
            // Se descubre la primera vez que pasa, y eso lo sabe `RunStats`:
            // si ya moriste alguna vez, ya lo viste.
            IsKnown = () => PlayerProgress.FurthestClearedRound > 0,
            Body = new[]
            {
                L("Al caer, las monedas que llevabas salen volando. Vuelve al lugar de la caída para recuperar las que quedaron en el suelo.",
                    "When you fall, your coins scatter. Return to where you fell to collect any coins still on the ground."),
                L("Las que caen en un hueco se pierden. El banco guarda por separado lo que recoge el Centro.",
                    "Coins that fall into pits are lost. The bank keeps the Core’s pickups separately."),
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
