using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// En qué orden la coneja decide a dónde llevarte.
///
/// ====================== EL PEDIDO ======================
///
/// "El player podrá seleccionar el orden del tipo de ayuda que quiere
/// recibir, que por defecto debe estar en perseguir los huevos de pascua, con
/// fallback como una lista ordenable con clics."
///
/// ====================== POR QUE SALE DE `EasterRabbit` ======================
///
/// El orden estaba escrito a mano adentro de `TryPickTarget`: tres bloques,
/// uno abajo del otro, en el orden en que alguien los escribió. Eso funciona
/// mientras el orden sea una decisión del juego; deja de funcionar en el
/// momento en que pasa a ser una decisión del JUGADOR, porque un orden
/// elegible no puede vivir en la forma del código.
///
/// Acá es una lista, y la coneja la recorre. Reordenarla es mover un elemento.
///
/// ====================== Y EL DEFECTO POR DEFECTO ES EL PEDIDO ======================
///
/// "Por defecto debe estar en perseguir los huevos de pascua": los huevos
/// siguen primero y los candelabros apagados ocupan la prioridad siguiente.
/// O sea que un jugador que no toque nada no nota ningún cambio — y eso es
/// una condición, no una casualidad: un ajuste que cambia el juego sin que
/// nadie lo pida es un ajuste mal puesto.
/// </summary>
public enum RabbitHelpKind
{
    /// <summary>Los huevos de pascua escondidos.</summary>
    Huevos,

    /// <summary>Candelabros apagados, incluso cuando la niebla oculta su dibujo.</summary>
    Candelabros,

    /// <summary>Los gatitos enjaulados y los cofres abiertos, alternando
    /// entre los dos (ver `EasterRabbit.TryTierTwo`).</summary>
    GatitosYCofres,

    /// <summary>Las cajas de loot.</summary>
    Cajas,
}

public static class RabbitHelpOrder
{
    /// <summary>El orden de fábrica. Ver el comentario de la clase: es el que
    /// la coneja ya tenía escrito a mano.</summary>
    private static readonly RabbitHelpKind[] Default =
    {
        RabbitHelpKind.Huevos,
        RabbitHelpKind.Candelabros,
        RabbitHelpKind.GatitosYCofres,
        RabbitHelpKind.Cajas,
    };

    private static readonly List<RabbitHelpKind> order =
        new List<RabbitHelpKind>(Default);

    // ====================== EL ALMACEN ES `PlayerProgress` ======================
    //
    // La lista de arriba es una CACHE. El valor que manda es
    // `PlayerProgress.RabbitHelpOrder`, un `string`, y vive ahi por un motivo
    // concreto: `SaveSlots` captura los campos publicos estaticos de
    // `PlayerProgress`, asi que guardar y cargar el orden sale gratis — sin
    // campo nuevo en `SaveData` ni linea nueva en `SaveSlots`.
    //
    // Y la cache se invalida SOLA. Cargar un guardado le escribe el `string`
    // por reflexion, sin pasar por aca; comparando contra el ultimo valor
    // leido, la proxima pregunta reconstruye la lista. Sin eso, cargar una
    // partida vieja habria dejado la coneja con el orden de la partida
    // anterior, y eso no se nota hasta que molesta.
    private static string cachedFrom;
    private static bool migratedLegacyOrder;

    private static void EnsureLoaded()
    {
        if (cachedFrom == PlayerProgress.RabbitHelpOrder) return;

        cachedFrom = PlayerProgress.RabbitHelpOrder;
        Deserialize(cachedFrom);
        if (migratedLegacyOrder) Store();
    }

    private static void Store()
    {
        cachedFrom = Serialize();
        PlayerProgress.RabbitHelpOrder = cachedFrom;
    }

    public static IReadOnlyList<RabbitHelpKind> Current
    {
        get
        {
            EnsureLoaded();
            return order;
        }
    }

    public static int Count
    {
        get
        {
            EnsureLoaded();
            return order.Count;
        }
    }

    public static RabbitHelpKind At(int index)
    {
        EnsureLoaded();

        if (index < 0 || index >= order.Count) return Default[0];
        return order[index];
    }

    /// <summary>Sube un elemento un lugar. Es lo que hace el clic de la lista
    /// ordenable: un clic, un lugar.
    ///
    /// SUBIR Y NO ARRASTRAR, y es deliberado: el pedido pide "una lista
    /// ordenable con clics", y con tres elementos arrastrar es más trabajo de
    /// implementar y más difícil de usar que tocar el que quieres arriba.</summary>
    public static void MoveUp(int index)
    {
        EnsureLoaded();

        if (index <= 0 || index >= order.Count) return;

        RabbitHelpKind moved = order[index];
        order[index] = order[index - 1];
        order[index - 1] = moved;

        Store();
    }

    public static void MoveDown(int index)
    {
        EnsureLoaded();

        if (index < 0 || index >= order.Count - 1) return;

        RabbitHelpKind moved = order[index];
        order[index] = order[index + 1];
        order[index + 1] = moved;

        Store();
    }

    /// <summary>Vuelve al orden de fabrica. NO escribe el almacen: la usa
    /// `Deserialize` como punto de partida, y escribir desde ahi seria
    /// pisarle el valor que esta leyendo.</summary>
    public static void Reset()
    {
        order.Clear();
        order.AddRange(Default);
    }

    // ====================== SE GUARDA ======================
    //
    // Como una cadena de dígitos y no como una lista de enteros, por lo mismo
    // que `AbilityBookProgress` guarda sus cosas así: cabe en un `string` de
    // `SaveData` sin agregarle una estructura nueva, y se lee de un vistazo en
    // el archivo de guardado.
    //
    // Y SE VALIDA AL LEER. Un guardado de una versión anterior no tiene este
    // campo, y uno retocado a mano puede tener cualquier cosa: si lo que
    // viene no es exactamente una permutación de los tres, se vuelve al orden
    // de fábrica en vez de quedar con una lista incompleta que haría que la
    // coneja ignore un tipo de ayuda para siempre.

    public static string Serialize()
    {
        char[] digits = new char[order.Count];
        for (int i = 0; i < order.Count; i++) digits[i] = (char)('0' + (int)order[i]);

        return new string(digits);
    }

    public static void Deserialize(string stored)
    {
        Reset();
        migratedLegacyOrder = false;

        if (string.IsNullOrEmpty(stored)) return;

        // Los guardados anteriores tenían tres prioridades: huevos,
        // gatitos/cofres y cajas. Conserva ese orden personalizado e incorpora
        // candelabros al final, sin reinterpretar sus IDs.
        bool legacy = stored.Length == 3;
        if (!legacy && stored.Length != Default.Length) return;

        List<RabbitHelpKind> read = new List<RabbitHelpKind>(Default.Length);

        for (int i = 0; i < stored.Length; i++)
        {
            int value = stored[i] - '0';
            if (value < 0 || value >= (legacy ? 3 : Default.Length)) return;

            RabbitHelpKind kind = legacy
                ? (value == 0 ? RabbitHelpKind.Huevos
                    : value == 1 ? RabbitHelpKind.GatitosYCofres
                    : RabbitHelpKind.Cajas)
                : (RabbitHelpKind)value;
            if (read.Contains(kind)) return;

            read.Add(kind);
        }

        if (legacy)
        {
            read.Add(RabbitHelpKind.Candelabros);
            migratedLegacyOrder = true;
        }

        order.Clear();
        order.AddRange(read);
    }

    /// <summary>El nombre que ve el jugador.</summary>
    public static string NameOf(RabbitHelpKind kind)
    {
        switch (kind)
        {
            case RabbitHelpKind.Huevos: return "Huevos de pascua";
            case RabbitHelpKind.Candelabros: return "Candelabros apagados";
            case RabbitHelpKind.GatitosYCofres: return "Gatitos y cofres";
            case RabbitHelpKind.Cajas: return "Cajas de loot";
        }

        return "";
    }
}
