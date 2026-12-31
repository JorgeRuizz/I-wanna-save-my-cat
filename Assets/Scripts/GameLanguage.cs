using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Idioma global de la partida. La preferencia pertenece al dispositivo,
/// no a una ranura de guardado.</summary>
public enum GameLanguageCode
{
    Spanish = 0,
    English = 1
}

public static class GameLanguage
{
    private const string PreferenceKey = "game.language";
    private static readonly Dictionary<string, string> English = BuildDictionary();
    private static readonly string[,] DynamicPrefixes = {
        { "Resultado:  ", "Result:  " }, { "Resultado: ", "Result: " },
        { "Recompensa:  ", "Reward:  " }, { "Recompensa: ", "Reward: " },
        { "Cifras encontradas:", "Digits found:" }, { "CIFRAS  ", "DIGITS  " },
        { "Intento ", "Attempt " }, { "INTENTO ", "ATTEMPT " },
        { "Pisos:  ", "Floors:  " }, { "Pisos:", "Floors:" },
        { "Al vencer en ", "On victory in " }, { "Cae en la respuesta correcta.", "Land on the correct answer." },
        { "Te faltan ", "You need " }, { "Faltan ", "Missing " },
        { "La torre vuelve en ", "The tower returns in " },
        { "El laberinto vuelve en ", "The maze returns in " },
        { "Ronda ", "Round " }, { "RONDA ", "ROUND " },
        { "Nivel ", "Level " }, { "NIVEL ", "LEVEL " },
        { "Monedas: ", "Coins: " }, { "Energía: ", "Energy: " },
        { "Vida: ", "Health: " }, { "Daño: ", "Damage: " },
        { "Pausado", "Paused" }, { "Pausa", "Pause" },
        { "Pieza ", "Piece " }, { "Incorrecta: ", "Incorrect: " },
        { "Ya tienes ", "You have " }, { "Te falta ", "You need " },
        { "APUNTA HACIA ", "AIM TOWARD " },
        { "Tienes ", "You have " },
        { "cayó en ", "landed on " },
        { "Ranura ", "Slot " },
        { "Carga: ", "Charge: " }, { "Área: ", "Area: " },
        { "Monedas disponibles: ", "Coins available: " },
        { "Energía disponible: ", "Energy available: " },
        { "A depositar: ", "Deposit amount: " },
        { "Munición: ", "Ammo: " }, { "HP: ", "HP: " },
        { "COMPRAR RONDA ", "BUY ROUND " }, { "Deuda con el gato · ", "Debt to the cat · " },
        // Lo que el codigo arma pegandole un numero: sin prefijo, el
        // diccionario no puede tener la clave porque la clave cambia.
        { "RESPAWNEAR RONDA ", "RESPAWN ROUND " },
        { "El circuito vuelve en ", "The circuit returns in " },
        { "Se queda con el ", "It keeps " },
        { "Abrir (", "Open (" },
        { "Guardado: ", "Stored: " },
        { "Capacidad: ", "Capacity: " }
    };

    public static event Action LanguageChanged;

    public static GameLanguageCode Current
    {
        get { return (GameLanguageCode)Mathf.Clamp(PlayerPrefs.GetInt(PreferenceKey, 0), 0, 1); }
    }

    public static bool IsEnglish { get { return Current == GameLanguageCode.English; } }

    public static void Select(GameLanguageCode language)
    {
        int value = language == GameLanguageCode.English ? 1 : 0;
        PlayerPrefs.SetInt(PreferenceKey, value);
        PlayerPrefs.Save();
        if (LanguageChanged != null) LanguageChanged();
    }

    public static string Translate(string source)
    {
        if (string.IsNullOrEmpty(source) || !IsEnglish) return source;

        string key = source.Trim();
        string translated;
        if (English.TryGetValue(key, out translated)) return PreserveCapitalization(source, translated);

        // ====================== LOS DOS CAMINOS SE ENCADENAN ======================
        //
        // Antes el prefijo RETORNABA, y entonces el salvavidas no llegaba a
        // correr nunca sobre lo que el prefijo dejó a medias: "Tienes 3 dones
        // más." salía "You have 3 dones más." y ahí se quedaba. Con las dos
        // listas en fila, una palabra agregada al salvavidas arregla las
        // frases de los dos caminos a la vez en vez de tener que escribirla
        // dos veces.
        //
        // Correr el salvavidas sobre texto ya inglés no hace nada: todo lo que
        // busca está en español.
        translated = Salvage(TranslateDynamic(key));

        // Y SIEMPRE CONSERVANDO LAS MAYUSCULAS. El camino del salvavidas
        // devolvía el texto crudo, así que un rótulo en mayúsculas salía
        // mezclado —"RESPAWNEAR round 5"— que es la mitad de lo que se veía
        // como "ventana a medio traducir".
        return PreserveCapitalization(source, translated);
    }

    /// <summary>El salvavidas: frases y palabras sueltas, para lo que no
    /// tiene entrada propia.
    ///
    /// Las expresiones más largas se reemplazan antes que las palabras
    /// sueltas, o "flechas de luz" se convertiría en "light arrows" a medias.
    /// </summary>
    private static string Salvage(string translated)
    {
        // ====================== LAS FRASES LARGAS, PRIMERO ======================
        //
        // Y esta antes que todas, porque CONTIENE "Centro de Energía": si el
        // reemplazo corto corriera primero —como pasaba— la frase larga ya no
        // calzaria con nada y se quedaba a medias ("Otro Energy Core espera
        // en el umbral, frío y callado...").
        //
        // Va acá y no en el diccionario porque el juego la pega a la línea de
        // "Tienes N de energía guardada...": como clave serían las dos
        // juntas, y la segunda trae un número que cambia.
        translated = ReplaceIgnoreCase(translated,
            "Otro Centro de Energía espera en el umbral, frío y callado. No late solo: late con lo que le des.",
            "Another Energy Core waits at the threshold, cold and silent. It does not beat alone: it beats with what you give it.");

        translated = ReplaceIgnoreCase(translated, "Centro de Energía", "Energy Core");
        translated = ReplaceIgnoreCase(translated, "centro de energía", "energy core");
        translated = ReplaceIgnoreCase(translated, "flechas de luz", "light arrows");
        translated = ReplaceIgnoreCase(translated, "flecha de luz", "light arrow");
        translated = ReplaceIgnoreCase(translated, "flechas de espejismo", "mirage arrows");
        translated = ReplaceIgnoreCase(translated, "flecha de espejismo", "mirage arrow");
        translated = ReplaceIgnoreCase(translated, "flechas", "arrows");
        translated = ReplaceIgnoreCase(translated, "Ganar desbloquea la clave de siete cifras del candado ", "Win to unlock the seven-digit code for the ");
        translated = ReplaceIgnoreCase(translated, " de energía guardada en tus mejoras.", " energy stored in your upgrades.");
        translated = ReplaceIgnoreCase(translated, "\nTienes ", "\nYou have ");
        translated = ReplaceIgnoreCase(translated, "del candado", "for the lock");
        translated = ReplaceIgnoreCase(translated, "del Centro", "of the Core");
        translated = ReplaceIgnoreCase(translated, "al Centro", "to the Core");
        translated = ReplaceIgnoreCase(translated, "con el Centro", "with the Core");
        translated = ReplaceIgnoreCase(translated, "de la dificultad", "of the difficulty");
        translated = ReplaceIgnoreCase(translated, "Fácil", "Easy");
        translated = ReplaceIgnoreCase(translated, "Difícil", "Hard");
        translated = ReplaceIgnoreCase(translated, "Normal", "Normal");
        translated = ReplaceIgnoreCase(translated, "Rojo", "Red");
        translated = ReplaceIgnoreCase(translated, "Azul", "Blue");
        translated = ReplaceIgnoreCase(translated, "Verde", "Green");
        translated = ReplaceIgnoreCase(translated, " — VACÍA", " — EMPTY");
        translated = ReplaceIgnoreCase(translated, "TORRE ", "TOWER ");
        translated = ReplaceWord(translated, "enemigos", "enemies");
        translated = ReplaceWord(translated, "enemigo", "enemy");
        translated = ReplaceWord(translated, "habilidades", "abilities");
        translated = ReplaceWord(translated, "habilidad", "ability");
        translated = ReplaceWord(translated, "rondas", "rounds");
        translated = ReplaceWord(translated, "ronda", "round");
        translated = ReplaceWord(translated, "dificultad", "difficulty");
        translated = ReplaceWord(translated, "monedas", "coins");
        translated = ReplaceWord(translated, "moneda", "coin");
        translated = ReplaceWord(translated, "energía", "energy");
        translated = ReplaceWord(translated, "vida", "health");
        translated = ReplaceWord(translated, "daño", "damage");
        translated = ReplaceWord(translated, "velocidad", "speed");
        translated = ReplaceWord(translated, "comprar", "buy");
        translated = ReplaceWord(translated, "mejorar", "upgrade");
        translated = ReplaceWord(translated, "mejoras", "upgrades");
        translated = ReplaceWord(translated, "mejora", "upgrade");
        translated = ReplaceWord(translated, "bloqueado", "locked");
        translated = ReplaceWord(translated, "bloqueada", "locked");
        translated = ReplaceWord(translated, "recoger", "collect");
        translated = ReplaceWord(translated, "derrota", "defeat");
        translated = ReplaceWord(translated, "destruye", "destroy");
        translated = ReplaceWord(translated, "abierto", "open");
        translated = ReplaceWord(translated, "cerrado", "closed");
        translated = ReplaceWord(translated, "pausar", "pause");
        translated = ReplaceWord(translated, "reanudar", "resume");
        translated = ReplaceWord(translated, "salir", "exit");
        translated = ReplaceWord(translated, "cancelar", "cancel");
        translated = ReplaceWord(translated, "continuar", "continue");
        translated = ReplaceWord(translated, "tienda", "shop");
        translated = ReplaceWord(translated, "libros", "books");
        translated = ReplaceWord(translated, "libro", "book");
        translated = ReplaceWord(translated, "candados", "locks");
        translated = ReplaceWord(translated, "candado", "lock");
        translated = ReplaceWord(translated, "llaves", "keys");
        translated = ReplaceWord(translated, "llave", "key");
        translated = ReplaceWord(translated, "huecos", "pits");
        translated = ReplaceWord(translated, "hueco", "pit");
        translated = ReplaceWord(translated, "sombra", "shadow");
        translated = ReplaceWord(translated, "jugador", "player");
        translated = ReplaceWord(translated, "presiona", "press");
        translated = ReplaceWord(translated, "mantén", "hold");
        translated = ReplaceWord(translated, "objetivos", "objectives");
        translated = ReplaceWord(translated, "libros", "books");
        translated = ReplaceWord(translated, "encontrados", "found");
        translated = ReplaceWord(translated, "minijuegos", "mini-games");
        translated = ReplaceWord(translated, "vencidos", "beaten");
        translated = ReplaceWord(translated, "portales", "portals");
        translated = ReplaceWord(translated, "destruidos", "destroyed");
        translated = ReplaceWord(translated, "llaves", "keys");
        translated = ReplaceWord(translated, "gatitos", "kittens");
        translated = ReplaceWord(translated, "rescatar", "rescue");
        translated = ReplaceWord(translated, "ocultar", "hide");
        translated = ReplaceWord(translated, "mostrar", "show");

        // ====================== LOS PEDAZOS DEL MEDIO ======================
        //
        // Una frase armada por partes —"Fácil · caídas: 2 · piso: 3/8"— entra
        // por el prefijo o por acá, pero el medio no lo arregla ninguna
        // entrada de diccionario: la clave cambia con cada número. Van acá
        // porque desde que los dos caminos se encadenan (ver `Translate`)
        // esta lista alcanza a las frases de los dos.
        translated = ReplaceIgnoreCase(translated, " caídas: ", " falls: ");
        translated = ReplaceIgnoreCase(translated, " cifras: ", " digits: ");
        translated = ReplaceIgnoreCase(translated, " piso: ", " floor: ");
        translated = ReplaceIgnoreCase(translated, " / Capacidad: ", " / Capacity: ");
        translated = ReplaceIgnoreCase(translated, " · Nivel ", " · Level ");
        translated = ReplaceIgnoreCase(translated, "Sin carga: el humo y el veneno están apagados.",
            "No charge: the smoke and the poison are off.");
        translated = ReplaceIgnoreCase(translated, " el loot sigue ahí, multiplicado",
            " the loot is still there, multiplied");
        translated = ReplaceIgnoreCase(translated, " objetos nuevos en el piso",
            " new items on the floor");
        translated = ReplaceIgnoreCase(translated, " dones más.", " more gifts.");
        translated = ReplaceIgnoreCase(translated, " don más.", " more gift.");
        translated = ReplaceIgnoreCase(translated, " · y ", " · and ");
        translated = ReplaceWord(translated, "piso", "floor");
        translated = ReplaceWord(translated, "al alcance", "within reach");
        translated = ReplaceWord(translated, "pisos", "floors");
        translated = ReplaceWord(translated, "caídas", "falls");
        translated = ReplaceWord(translated, "cifras", "digits");
        translated = ReplaceWord(translated, "cifra", "digit");
        translated = ReplaceWord(translated, "carga", "charge");

        return translated;
    }

    private static string TranslateDynamic(string value)
    {
        for (int i = 0; i < DynamicPrefixes.GetLength(0); i++)
        {
            string prefix = DynamicPrefixes[i, 0];
            if (value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return TranslateDynamicSuffix(DynamicPrefixes[i, 1] + value.Substring(prefix.Length));
        }
        return value;
    }

    private static string TranslateDynamicSuffix(string value)
    {
        value = ReplaceIgnoreCase(value, " de energía disponible", " energy available");
        value = ReplaceIgnoreCase(value, " circuito ", " circuit ");
        value = ReplaceIgnoreCase(value, " cifras", " digits");
        value = ReplaceIgnoreCase(value, " cifra", " digit");
        value = ReplaceIgnoreCase(value, " piso ", " floor ");
        value = ReplaceIgnoreCase(value, " de energía guardada en tus mejoras.", " energy stored in your upgrades.");
        value = ReplaceIgnoreCase(value, " de energía", " more energy");
        value = ReplaceIgnoreCase(value, " ¡cima alcanzada!", " Summit reached!");
        value = ReplaceIgnoreCase(value, " ¡clave memorizada!", " Code memorized!");
        value = ReplaceIgnoreCase(value, " ¡candado abierto!", " Lock opened!");
        value = ReplaceIgnoreCase(value, " tienes la llave — al candado", " you have the key — go to the lock");
        value = ReplaceIgnoreCase(value, " busca la llave", " find the key");
        value = ReplaceIgnoreCase(value, " conectada. La secuencia se revisa al final.", " connected. The sequence is checked at the end.");
        value = ReplaceIgnoreCase(value, " de las llaves.", " of the keys.");
        value = ReplaceIgnoreCase(value, " Rebotes por piso: ", " Bounces per floor: ");
        value = ReplaceIgnoreCase(value, " Vence a los jefes que faltan y los sellos cederán", " Defeat the remaining bosses and the seals will open");
        value = ReplaceIgnoreCase(value, " Vence al jefe de la grieta que queda y el último sello cederá", " Defeat the last rift boss and the final seal will open");
        return value;
    }

    private static string PreserveCapitalization(string source, string translated)
    {
        string trimmed = source.Trim();
        if (trimmed.Length > 1 && trimmed == trimmed.ToUpperInvariant())
            return translated.ToUpperInvariant();
        return translated;
    }

    private static string ReplaceIgnoreCase(string source, string oldValue, string newValue)
    {
        int start = 0;
        while (true)
        {
            int index = source.IndexOf(oldValue, start, StringComparison.OrdinalIgnoreCase);
            if (index < 0) return source;
            source = source.Substring(0, index) + newValue + source.Substring(index + oldValue.Length);
            start = index + newValue.Length;
        }
    }

    private static string ReplaceWord(string source, string oldValue, string newValue)
    {
        int start = 0;
        while (true)
        {
            int index = source.IndexOf(oldValue, start, StringComparison.OrdinalIgnoreCase);
            if (index < 0) return source;
            int end = index + oldValue.Length;
            bool leftBoundary = index == 0 || !char.IsLetterOrDigit(source[index - 1]);
            bool rightBoundary = end >= source.Length || !char.IsLetterOrDigit(source[end]);
            if (leftBoundary && rightBoundary)
            {
                source = source.Substring(0, index) + newValue + source.Substring(end);
                start = index + newValue.Length;
            }
            else start = end;
        }
    }

    private static Dictionary<string, string> BuildDictionary()
    {
        Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        Add(map,
            "Fácil", "Easy", "Normal", "Normal", "Difícil", "Hard", "Infierno", "Hell",
            "Bloqueado", "Locked", "Superado", "Completed", "Sellado", "Sealed",
            "Jugar", "Play", "Volver", "Back", "Cerrar", "Close", "Salir", "Exit",
            "Pausa", "Pause", "Pausar", "Pause", "Reanudar", "Resume", "Continuar", "Continue",
            "Aceptar", "Accept", "Cancelar", "Cancel", "Confirmar", "Confirm", "Comprar", "Buy",
            "Mejorar", "Upgrade", "Tienda", "Shop", "Habilidades", "Abilities", "Estadísticas", "Stats",
            "Vida", "Health", "Daño", "Damage", "Potencia", "Power", "Velocidad", "Speed",
            "Suerte", "Luck", "Alcance", "Range", "Monedas", "Coins", "Energía", "Energy",
            "Flechas", "Arrows", "Flechas de luz", "Light arrows", "Sombra", "Shadow",
            "Centro de energía", "Energy Core", "Centro de Energía", "Energy Core",
            "Ronda", "Round", "Rondas", "Rounds", "Enemigo", "Enemy", "Enemigos", "Enemies",
            "Grieta", "Rift", "Grietas", "Rifts", "Llave", "Key", "Llaves", "Keys",
            "Candado", "Lock", "Candados", "Locks", "Hueco", "Pit", "Libro", "Book",
            "Libros", "Books", "Estante", "Bookshelf", "Objetivos", "Objectives",
            "Recompensa", "Reward", "Resultado", "Result", "Intento", "Attempt", "Nivel", "Level",
            "Cifras", "Digits", "Código", "Code", "Cargar", "Load", "Guardar", "Save",
            "Partida nueva", "New game", "Nueva partida", "New game", "Elegir partida", "Choose a save",
            "Ranura", "Slot", "Borrar", "Delete", "Renombrar", "Rename", "Nombre", "Name",
            "CRÉDITOS", "CREDITS", "REPOSITORIO", "REPOSITORY", "ITCH.IO", "ITCH.IO",
            "EL PISO ESTÁ LIMPIO",
                "THE FLOOR IS CLEAR",
            "Los dados necesitan algo tirado alrededor. Rompe algo y vuelve.",
                "The dice need loot on the ground nearby. Break something and try again.",
            "NO HAY NADA QUE JUGARSE",
                "NOTHING TO GAMBLE",
            "Tu imán ya se llevó todo. Apágalo con M y deja que las cosas se queden en el piso.",
                "Your magnet picked up everything. Turn it off with M to leave loot on the ground.",
            "TODAVÍA NO TIENES IMÁN",
                "YOU DON'T HAVE THE MAGNET YET",
            "Cuando lo encuentres, esta tecla lo apaga y lo prende.",
                "Once you find it, press this key to toggle it.",
            "EL IMÁN VUELVE A TIRAR",
                "MAGNET BACK ON",
            "Todo lo que caiga se te viene encima.",
                "Dropped loot will fly toward you.",
            "EL IMÁN SE DUERME",
                "MAGNET OFF",
            "Lo que caiga se queda en el piso. Ahí es donde se apuesta.",
                "Drops stay on the floor, ready for the dice.",
            "EL IMAN ESTA TIRANDO",
                "THE MAGNET IS ON",
            "Mientras recoja cosas no hay nada que apostar. Apagalo con M y deja que el loot se quede en el piso.",
                "The magnet is picking up all the loot. Turn it off with M to leave something for the dice.",
            "¡CANDADO ABIERTO!",
                "LOCK OPENED!",
            "EL DESAFÍO SE PERDIÓ",
                "CHALLENGE LOST",
            "El Centro siguió rodando sin ti.",
                "The Core kept rolling without you.",
            "SE ACABÓ EL TIEMPO",
                "TIME'S UP",
            "El Centro se apagó dentro del libro.",
                "The Core went dark inside the book.",
            "SE ROMPIÓ EL ESPEJO",
                "THE MIRROR SHATTERED",
            "Toca cada pedazo para pegarlo. Cada toque cuesta una moneda.",
                "Tap each shard to put it back. Each tap costs one coin.",
            "LA SALA RESPIRA",
                "THE ROOM BREATHES AGAIN",
            "Ya se ve dónde estás pisando.",
                "Now you can see where you're stepping.",
            "YA TIENES UNA COBRA",
                "YOU ALREADY HAVE A COBRA",
            "Solo puedes tener una a la vez",
                "You can only have one at a time",
            "NO HAY NINGUNA SERPIENTE CERCA",
                "NO SNAKES NEARBY",
            "Esta habilidad encanta serpientes: acércate a una y vuelve a usarla",
                "Move near a snake and use this ability again to charm it",
            "AHORA SOY TU ENEMIGO",
                "NOW I'M YOUR ENEMY",
            "Tranqui, estoy camuflado. No me miren.",
                "Relax, I'm in disguise. Nobody look.",
            "SE CAYÓ EL DISFRAZ",
                "THE DISGUISE WORE OFF",
            "Me volvieron a ver.",
                "They can see me again.",
            "NO TE ALCANZA",
                "NOT ENOUGH COINS",
            "ESTE PISO YA ES TUYO",
                "THIS FLOOR IS YOURS",
            "Lleva el libro pendiente al estante y después acerca el Centro de Energía a la puerta.",
                "Bring the remaining book to the bookshelf, then bring the Energy Core to the door.",
            "Lleva el Centro de Energía hasta la puerta para abrirla y bajar.",
                "Bring the Energy Core to the door to open it and head down.",
            "OTRA MARCA ENCIMA",
                "ANOTHER MARK",
            "Esta espera su turno. Primero se cobra la anterior.",
                "This one waits its turn. The previous mark comes due first.",
            "TE TOCA LA SIGUIENTE",
                "THE NEXT MARK IS DUE",
            "Lo que dejaste pendiente empieza a contar. Es la última.",
                "The pending mark starts now. It's the last one.",
            "TU LAZO SE ESTIRÓ DEMASIADO",
                "YOUR TETHER STRETCHED TOO FAR",
            "Lejos de tu Centro, tu energía se desordena. Vuelve con él.",
                "Your energy grows unstable away from the Core. Go back to it.",
            "LA GRIETA TE MARCÓ",
                "THE RIFT MARKED YOU",
            "Algo tuyo quedó del otro lado. Lo van a pedir cuando quieran.",
                "Something of yours stayed on the other side. They'll claim it when they want.",
            "LA MARCA SE APAGÓ",
                "THE MARK FADED",
            "Todo vuelve a su lugar.",
                "Everything returns to its place.",
            "¡MEJOR VÁYANSE!",
                "YOU'D BETTER RUN!",
            "Nadie cerca a quien convencer",
                "Nobody nearby to convince",
            "SOMBRA ENCENDIDA",
                "SHADOW ON",
            "Copia cada ataque hacia el lado contrario",
                "Copies each attack in the opposite direction",
            "SOMBRA APAGADA",
                "SHADOW OFF",
            // Ninja del Sol. El nombre en ingles es el del plan.
            "Proyectada",
                "Projected Beam",
            "Desbloquear Proyectada",
                "Unlock Projected Beam",
            "Ninja del Sol",
                "Sun Ninja",
            "RÁFAGA DE ESTRELLAS",
                "STAR VOLLEY",
            "El Ninja del Sol ya tira más de una estrella por tanda.",
                "Sun Ninja now throws more than one star per volley.",
            "LÁTIGO COMPLETO",
                "WHIP FULLY UPGRADED",
            "Ahora los latigazos también salen en diagonal.",
                "Whip strikes now reach diagonally too.",
            "LAZO ELÉCTRICO ENCENDIDO",
                "ELECTRIC TETHER ON",
            "El Centro va atado: te sigue, y un dagazo lo lanza sin soltarlo",
                "The Core follows you on the tether. A dagger strike launches it while it stays attached.",
            "LAZO ELÉCTRICO APAGADO",
                "ELECTRIC TETHER OFF",
            "Los Centros se quedan donde están",
                "The Cores stay where they are",
            "LA BARRA MORADA ES TU TENSIÓN",
                "THE PURPLE BAR SHOWS YOUR TENSION",
            "Sube mientras estás lejos de tu Centro, y con ella te alcanzan las maldiciones. Mantén el lazo puesto y baja sola.",
                "Tension rises away from your Core and exposes you to curses. Keep the tether connected to lower it.",
            "LA GRIETA DE LA TORRE",
                "THE TOWER'S CRACK",
            "Lo dedujiste solo: la avalancha te mete en la pared y la pared te lleva arriba.",
                "You figured it out: the avalanche pushes you into the wall, and the wall takes you up.",
            "Encuentra tres cifras ocultas en distintos pasillos, recuérdalas en el orden marcado y llega al terminal.",
                "Find three hidden digits in different corridors, remember them in the marked order, and reach the terminal.",
            "Elige Fácil, Normal o Difícil antes de empezar. La dificultad cambia el tamaño de las habitaciones y la rapidez con que se hunden las losas.",
                "Choose Easy, Normal, or Hard before starting. Difficulty changes room size and how quickly tiles sink.",
            "Esquiva los círculos rojos antes del impacto. Si caes, el puente se rehace y vuelves al inicio sin las cifras. La llave y el código son requisitos separados.",
                "Move out of the red rings before impact. If you fall, the bridge rebuilds and you return to the start without the digits. The key and the code are separate requirements.",
            "¡Erupción! Esquiva los círculos rojos.",
                "Eruption! Stay clear of the red rings.",
            "LA REALIDAD SE FRACTURÓ",
                "REALITY HAS FRACTURED",
            "Con tantos espejos rotos, empezar de nuevo puede ser más fácil que repararlos.",
                "With so many broken mirrors, starting over may be easier than repairing them.",
            "¡RONDA DE ASALTO!",
                "ASSAULT ROUND!",
            "La horda te ignora: va directo por tus Centros de Energía",
                "The horde is heading straight for your Energy Cores",
            "SIGUES SOLO",
                "YOU CONTINUE ALONE",
            "El corazón dormido se queda en el umbral. Subes entero, y lo que venga lo enfrentas con tus propias manos.",
                "The sleeping heart stays at the threshold. You climb at full strength, ready to face whatever comes with your own hands.",
            "¡GRACIAS, HÉROE!",
                "THANK YOU, HERO!",
            "El gatito rescatado te adopta. Mientras flote a tu lado, la torre juega de tu lado: la suerte, el filo y los poderes se vuelven locos a tu favor.",
                "The rescued kitten adopts you. While it floats by your side, the tower is on your side too. Your luck, your blade, and your powers get a wild boost.",
            "¡SALVÉ AL CENTRO!",
                "I SAVED THE CORE!",
            "¡TE TENGO!",
                "I'VE GOT YOU!",
            "El lazo sigue unido. No dejaré caer su energía.",
                "The tether is still connected. I won't let its energy fall.",
            "Yo me encargo. Para eso me sacaste de esa jaula.",
                "I've got this. That's why you got me out of that cage.",
            "EL GATITO SE DESPIDE",
                "THE KITTEN SAYS GOODBYE",
            "Se va contento, cargado de luz. Lo que te deja al irse te lo ganaste tú.",
                "It leaves happy and full of light. You earned what it leaves behind.",
            "APUESTA DEL PISO",
                "FLOOR WAGER",
            "ESC o X para cerrar · el juego sigue", "Press ESC or X to close · the game keeps running",
            "Leer (E)", "Read (E)", "Se necesita del Centro de Energía", "The Energy Core is required",
            "No hay flechas", "No arrows", "0 flechas", "0 arrows",
            "La torre vuelve en ", "The tower returns in ", "El laberinto vuelve en ", "The maze returns in ",
            "Recompensa:  elige la dificultad", "Reward: choose the difficulty",
            "Resultado:  ¡cima alcanzada!", "Result: Summit reached!",
            "Resultado:  ¡clave memorizada!", "Result: Code memorized!",
            "Cifras encontradas:  3/3", "Digits found: 3/3",
            "Busca tres cifras en el laberinto y recuérdalas.", "Find three digits in the maze and remember them.",
            "MODO DE DISPARO\nApunta con el ratón y haz clic", "SHOOTING MODE\nAim with the mouse and click",
            "PAUSAR", "PAUSE", "SALIR", "EXIT", "PARTIDA NUEVA", "NEW GAME", "INICIAR", "START",
            "¿QUÉ TAN ALTO PESA LA TORRE?", "HOW HIGH DOES THE TOWER WEIGH?",
            "Elige con qué fuerza te va a recibir. No se puede cambiar después: solo empezando de nuevo.",
                "Choose how hard the tower will challenge you. This cannot be changed later without starting a new game.",
            "La torre te deja pasar", "The tower lets you pass",
            "Las hordas pegan y aguantan la mitad, y las grietas se cierran en 2500. Para conocer el camino sin que te cueste la vida.",
                "Enemies deal and take half damage, and rifts close at 2,500 HP. Learn the way without risking your life.",
            "La torre te mide  (recomendado)", "The tower tests you (recommended)",
            "El equilibrio de siempre, tal cual está afinado. Grietas de 5000. Si no sabes cuál elegir, es esta.",
                "The intended balance. Rifts have 5,000 HP. If you are unsure, choose this.",
            "La torre te quiere afuera", "The tower wants you gone",
            "Enemigos con el doble de vida y de daño, más rápidos, y grietas de 10000. Para cuando ya conozcas el descenso.",
                "Enemies have twice the health and damage and move faster; rifts have 10,000 HP. For players who know the descent.",
            "Se desbloquea al vencer la dificultad Difícil.", "Unlocked by beating Hard difficulty.",
            "Por ellas brota la horda que defiende este piso de la torre", "The horde defending this floor pours through them.",
            "EL CAMINO HACIA ABAJO", "THE PATH DOWN", "DESTRUYE LAS GRIETAS", "DESTROY THE RIFTS",
            "LA PUERTA TE ESPERA", "THE DOOR AWAITS", "Los sellos ya cedieron. Lleva el Centro de Energía hasta la puerta y desciende un piso más",
                "The seals are open. Bring the Energy Core to the door and descend to the next floor.",
            "Derrota al primer enemigo", "Defeat the first enemy",
            "Rompe la caja de suministros", "Break the supply crate",
            "Recoge las flechas de luz", "Collect the light arrows",
            "Recoge la habilidad Sombra", "Collect the Shadow ability",
            "Acércate al Centro de Energía", "Approach the Energy Core",
            "Empuja el Centro al hueco de salida", "Push the Core into the exit pit",
            "Baja al primer nivel con el Centro", "Descend to the first floor with the Core",
            "Una cosa más, que no sale de ninguna caja: los dados…", "One more thing, something you won't find in a crate: the dice…",
            "Se necesita del Centro", "The Energy Core is required",
            "Interactuar", "Interact", "Abrir", "Open", "Archivo de desafíos", "Challenge archive",
            "Poderes", "Powers", "Mejoras", "Upgrades", "Compra", "Purchase", "Costo", "Cost",
            "Tiempo", "Time", "Puntuación", "Score", "Vida restante", "Health remaining",
            "¿Estás seguro?", "Are you sure?", "Game Over", "Game Over", "Victoria", "Victory",
            "Maldición", "Curse", "Maldiciones", "Curses", "Dificultad", "Difficulty",
            "Próxima ronda", "Next round", "Llamar ronda", "Start next round", "Esperar", "Wait",
            "La siguiente horda se prepara para atacar", "The next horde is preparing to attack",
            "¡Ronda adelantada!", "Round advanced!", "Sin flechas", "Out of arrows",
            "Se guarda la sesión", "Session saved", "El juego sigue", "The game continues",
            "Clic para continuar", "Click to continue", "Presiona E para interactuar", "Press E to interact",
            "Empuja el Centro al hueco", "Push the Core into the pit", "Baja cuando estés listo", "Descend when you are ready",
            "LA ALCANCÍA DEL CENTRO", "THE CORE'S PIGGY BANK",
            "El Centro se traga las monedas que pisa mientras rueda.\nAquí se guardan hasta que se las pidas.",
                "The Core swallows the coins it rolls over.\nThey stay here until you ask for them.",
            "CUÁNTO SE TRAGA", "HOW MUCH IT SWALLOWS",
            "Lo que no se traga, cae al suelo para ti.",
                "Whatever it doesn't swallow drops to the floor for you.",
            "COBRAR TODO", "WITHDRAW ALL",
            "WASD para moverte", "WASD to move", "Mueve al jugador", "Move the player",
            "Arco", "Bow", "Daga", "Dagger", "Disparo", "Shoot", "Cargar", "Charge",
            "Piso", "Floor", "Torre", "Tower", "Libro de habilidades", "Ability book",
            "Minijuego", "Mini-game", "Volver al combate", "Return to combat",
            "Elige una opción", "Choose an option", "Elige una dificultad", "Choose a difficulty",
            "Desbloqueado", "Unlocked", "Bloqueada", "Locked", "Reintentar", "Retry",
            "Empezar", "Start", "Aceptar", "Accept", "Sí", "Yes", "No", "No");

        Add(map,
            "HASTA AQUÍ LLEGA EL VIAJE", "THE JOURNEY ENDS HERE FOR NOW",
            "Despertaste a la Luna. Eso es todo lo que hay construido por ahora.", "You awakened the Moon. That is all that is built so far.",
            "SEGUIR EXPLORANDO", "KEEP EXPLORING", "¡LOS HUEVOS GUARDABAN PREMIOS!", "THE EGGS HELD REWARDS!",
            "Tres habilidades o mejoras · descubre qué te tocó", "Three abilities or upgrades · see what you got",
            "Tres premios · recógelos o apuéstalos enteros", "Three prizes · collect them or bet them all",
            "CIFRAS  0/3", "DIGITS  0/3", "PIEZAS  ", "PIECES  ",
            "Pieza ", "Piece ", "Pieza conectada. La secuencia se revisa al final.", "Piece connected. The sequence is checked at the end.",
            "La secuencia se revisa al final.", "The sequence is checked at the end.",
            "Mantén el Centro dentro del tablero.", "Keep the Core inside the board.",
            "META: número - número = resultado\nUne las 5 piezas en cualquier orden.",
                "GOAL: number - number = result\nConnect all 5 pieces in any order.",
            "El orden se revisa al final; no repitas ni cruces losetas.",
                "The order is checked at the end; do not repeat or cross tiles.",
            "Faltan de energía", "Energy missing", "Cubierto de nieve", "Covered in snow",
            "[Espacio] para seguir", "[Space] to continue", "Bajar reja", "Lower the gate",
            "AQUÍ NO", "NOT HERE", "Trampa electrificante (E)", "Electric trap (E)",
            "CAMPO ELÉCTRICO · RADIO 3 CELDAS", "ELECTRIC FIELD · 3-CELL RADIUS",
            "CONFIRMAR (", "CONFIRM (", "PANEL (F)", "PANEL (F)",
            "DESPIERTA", "AWAKEN", "Tu energía entra en él y el corazón vuelve a latir.",
                "Your energy flows into it, and its heart begins to beat again.",
            "UN CORAZÓN DORMIDO", "A SLEEPING HEART",
            "¡AGUANTASTE!", "YOU SURVIVED!", "EL VENENO TE GANÓ", "THE POISON GOT YOU",
            "Aguanta  ", "Survive  ", "Fuego", "Fire", "La siguiente horda se prepara", "The next horde is preparing",
            "LA SIGUIENTE HORDA SE PREPARA", "THE NEXT HORDE IS PREPARING",
            "¡ALIADOS ATACAN LA GRIETA!", "ALLIES ARE ATTACKING THE RIFT!",
            "¡SALIÓ!", "YOU WON!", "NO SALIÓ", "YOU LOST", "GIRANDO...", "SPINNING...",
            "girando...", "spinning...", "cayó en ", "landed on ", "se lo lleva todo", "the house takes it all",
            "se lo lleva la casa...", "the house takes it...", "se perdió todo", "everything was lost",
            "el loot sigue ahí, multiplicado", "the loot is still there, multiplied",
            "Flechas de luz", "Light arrows", "Flechas normales", "Normal arrows",
            "No se puede cambiar después: solo empezando de nuevo.", "This cannot be changed later without starting a new game.",
            "Los jefes de las grietas guardan sus llaves: abre los sellos y desciende un piso más",
                "Rift bosses guard the keys. Open the seals and descend to the next floor.",
            "Por ellas brota la horda que defiende este piso de la torre", "The horde defending this floor pours through them.",
            "Ya tienes ", "You have ", "de las llaves.", "of the keys.",
            "Vence a los jefes que faltan y los sellos cederán", "Defeat the remaining bosses and the seals will open.",
            "Te falta una sola llave.", "You are missing just one key.",
            "Vence al jefe de la grieta que queda y el último sello cederá", "Defeat the last rift boss and the final seal will open.",
            "Los sellos ya cedieron.", "The seals are open.", "hasta la puerta", "to the door",
            "Mantén presionado", "Hold", "clic izquierdo", "left click", "clic derecho", "right click",
            "ratón", "mouse", "teclado", "keyboard", "mover", "move", "apunta", "aim",
            "estés listo", "you are ready", "vuelve en", "returns in", "cifras", "digits",
            "en cualquier orden", "in any order", "al final", "at the end", "en el tablero", "on the board",
            "disponible", "available", "Capacidad", "Capacity", "Radio", "Radius",
            "CONFIRMAR", "CONFIRM", "CANCELAR", "CANCEL", "ABRIR", "OPEN", "CERRAR", "CLOSE",
            "COMPRAR", "BUY", "MEJORAR", "UPGRADE", "Tienda de habilidades", "Ability shop",
            "Habilidad automática", "Automatic ability", "Objetivos", "Objectives", "Ocultar", "Hide", "Mostrar", "Show",
            "NUEVA PARTIDA", "NEW GAME", "CARGAR PARTIDA", "LOAD GAME", "ELEGIR PARTIDA", "CHOOSE SAVE",
            "¿QUÉ TAN ALTO PESA LA TORRE?", "HOW HIGH DOES THE TOWER WEIGH?");

        Add(map,
            "CONTROLES", "CONTROLS", "OBJETIVO", "GOAL", "DIFICULTAD", "DIFFICULTY",
            "TEN EN CUENTA", "KEEP IN MIND", "APRENDES", "YOU WILL LEARN", "CÓMO SE JUEGA", "HOW TO PLAY",
            "La eliges tú al empezar", "Choose before starting",
            "Este libro no se deja abrir todavía. Los tres están encadenados: cada uno se abre cuando el anterior ya cedió.",
                "This book is still sealed. The three are linked: each one opens after the previous challenge is completed.",
            "Cuando lo superes, este se abre solo. No hay que volver a buscar nada.",
                "Complete the previous challenge and this book will unlock. There is nothing else to find.",
            "La clave y la llave son cosas distintas: la llave la suelta el guardián de una grieta. Hacen falta las dos, y del mismo color.",
                "The code and the key are different things: a rift guardian drops the key. You need both, and they must match in color.",
            "El Centro rueda con mucha inercia. Usa la daga para impulsarlo por el recorrido y corrige con cuidado: cada golpe puede mandarlo más lejos de lo esperado.",
                "The Core rolls with strong momentum. Use your dagger to push it along the route and aim carefully: each hit can send it farther than expected.",
            "Apunta con el ratón y golpea con CLIC DERECHO. Para empujarlo hacia una dirección, pégale desde el lado contrario. WASD no mueve al mago durante el desafío. El botón PAUSA congela el juego.",
                "Aim with the mouse and strike with RIGHT CLICK. To push the Core in a direction, hit it from the opposite side. WASD does not move the mage during this challenge. PAUSE freezes the game.",
            "Recoge la llave del recorrido y lleva el Centro hasta el candado antes de que se acabe el tiempo. Evita los huecos, la lava y los meteoritos.",
                "Collect the key along the route and bring the Core to the lock before time runs out. Avoid pits, lava, and meteors.",
            "Elige Fácil, Normal o Difícil antes de empezar. Cambian el recorrido, los peligros y el tiempo disponible.",
                "Choose Easy, Normal, or Hard before starting. The route, hazards, and time limit change with difficulty.",
            "La clave que aprendes al ganar corresponde al candado ", "The code you learn by winning belongs to the ",
            "La llave física la suelta el guardián de la Grieta del mismo color. Caer no consume un intento.",
                "The matching Rift guardian drops the physical key. Falling does not use an attempt.",
            "Explora un laberinto de pasillos de piedra sobre lava, sin una ruta marcada. Las losas se desmoronan tras pisarlas, así que busca ramales con cuidado y evita romper suelo que luego puedas necesitar.",
                "Explore a maze of stone corridors over lava with no marked route. Tiles crumble after you step on them, so search side paths carefully and avoid breaking floor you may need later.",
            "WASD corrige suavemente el movimiento. Apunta con el ratón y golpea con CLIC DERECHO para impulsar con la daga. PAUSA congela el desafío; cerrar el libro también guarda la sesión.",
                "Use WASD to adjust movement. Aim with the mouse and strike with RIGHT CLICK to push with the dagger. PAUSE freezes the challenge; closing the book also saves the session.",
            "Encuentra tres cifras ocultas en distintos pasillos, recuérdalas en el orden marcado y llega al terminal antes de que se agote el tiempo.",
                "Find three hidden digits in different corridors, remember them in the marked order, and reach the terminal before time runs out.",
            "El reloj es igual al del primer minijuego; cambia el tamaño de las habitaciones y la rapidez con que se hunden las losas.",
                "The timer works like the first mini-game; room size and how quickly tiles sink change with difficulty.",
            "Caer te devuelve al inicio o al último checkpoint pagado con monedas y conserva las cifras que ya encontraste. Si se agota el reloj, el intento se reinicia desde cero. La llave física y el código del segundo candado son requisitos separados.",
                "Falling returns you to the start or the last checkpoint bought with coins, while keeping digits you already found. If time runs out, the attempt resets. The physical key and the second lock's code are separate requirements.",
            "Aguanta el tiempo que te pida sin que el veneno te deje sin vida. Ganar desbloquea una habilidad.",
                "Survive for the required time without letting poison drain all your health. Winning unlocks an ability.",
            "Este desafío no pertenece a este piso: está de paso. No abre ningún candado ni cuenta para los objetivos del nivel — se juega por la habilidad que enseña.",
                "This challenge is temporary and does not belong to this floor. It does not open a lock or count toward level objectives; play it to earn the ability it teaches.",
            "El Centro sigue a tu ratón. Arrástralo debajo de los botiquines que caen para curarte: cuando pasas cerca, el imán hace el resto. Un veneno verde te quita vida cada pocos segundos, así que quedarse quieto es perder.",
                "The Core follows your mouse. Move it under falling medkits to heal: when it gets close, the magnet does the rest. Green poison drains health every few seconds, so standing still means losing.",
            "Mueve el RATÓN y el Centro te sigue, con inercia: no se teletransporta, hay que anticipar dónde va a caer cada botiquín. El cursor cambia a una mano mientras juegas.",
                "Move the MOUSE and the Core follows with momentum: it does not teleport, so anticipate where each medkit will land. The cursor changes to a hand while you play.",
            "Cambian cuánto hay que aguantar, qué tan rápido caen las cosas y cuántas de ellas son serpientes.",
                "Difficulty changes how long you must survive, how quickly objects fall, and how many of them are snakes.",
            "Encuentra cinco piezas en el tablero 6×6: dos números, el signo -, el signo = y un resultado. Las cinco piezas quedan visibles; el Centro empieza en una loseta vacía.",
                "Find five pieces on the 6×6 board: two numbers, a minus sign, an equals sign, and a result. All five pieces stay visible; the Core starts on an empty tile.",
            "Usa WASD o las flechas para avanzar una loseta y elegir el siguiente tramo. Para deshacer, vuelve sobre tu último paso. PAUSA guarda la sesión.",
                "Use WASD or the arrow keys to move one tile and choose the next segment. To undo, step back onto your last tile. PAUSE saves the session.",
            "Conecta las cinco piezas en orden. Al final se comprueba si forman número signo número = resultado; si la operación no sirve, vuelves a la primera de las tres. Completar las tres enseña la clave del tercer candado.",
                "Connect the five pieces in order. At the end, the game checks whether they form number sign number = result. If the operation is wrong, you go back to the first of the three. Completing all three reveals the third lock's code.",
            "La dificultad cambia el tiempo disponible y el tamaño de los números de las tres operaciones.",
                "Difficulty changes the time available and how large the numbers in the three operations get.",
            "Cada loseta recorrida queda unida por un trazo dorado. WASD avanza una loseta; para deshacer el último tramo, vuelve sobre él. No cruces el circuito. Las piezas y el recorrido se conservan al pausar.",
                "Every tile you cross is joined by a golden line. WASD advances one tile; to undo the last segment, step back onto it. Do not cross the circuit. The pieces and route are saved when you pause.");

        Add(map,
            "El borde del tablero bloquea esa dirección.", "The board edge blocks that direction.",
            "Tramo deshecho. Elige otra loseta.", "Segment undone. Choose another tile.",
            "WASD: avanza una loseta. Daga hacia atrás: deshace el último tramo.",
                "WASD: move one tile. Dagger backward: undo the last segment.");

        Add(map,
            "Daga automática", "Auto dagger", "Hacha voladora", "Flying axe", "Dagas arrojadizas", "Throwing daggers",
            "Disparo triple", "Triple shot", "Crossbow Automático", "Automatic crossbow", "Crossbow automático", "Automatic crossbow",
            "Lluvia de meteoros", "Meteor shower", "Meteoros dirigidos", "Directed meteors",
            "Hueso rebotante", "Bouncing bone", "Ráfaga de huesos", "Bone burst", "Tormenta eléctrica", "Lightning storm",
            "Aura de espinas", "Thorns aura", "Orbe orbital", "Orbital orb", "Ventisca helada", "Ice blizzard",
            "Vampiro acompañante", "Vampire companion", "Golpe congelante", "Freezing strike", "Trampas al morir", "Death traps",
            "Maldición activa", "Curse active", "Sin objetivo", "No target", "Sin ruta", "No path",
            "Reiniciar", "Restart", "Siguiente", "Next", "Anterior", "Previous", "Volver al menú", "Return to menu",
            "Volver a jugar", "Play again", "Empezar de nuevo", "Start over", "Piso actual", "Current floor",
            "Ronda máxima", "Highest round", "Enemigos restantes", "Enemies remaining", "Rift destruido", "Rift destroyed",
            "Grieta destruida", "Rift destroyed", "Grietas restantes", "Rifts remaining", "Jefe", "Boss",
            "Boss derrotado", "Boss defeated", "Centro dormido", "Sleeping Core", "Despierta", "Awaken",
            "Libro abierto", "Book open", "Minijuego pausado", "Mini-game paused", "Progreso", "Progress",
            "Código memorizado", "Code memorized", "Clave desbloqueada", "Code unlocked", "Llave encontrada", "Key found",
            "Lleva el Centro de Energía hasta la puerta", "Bring the Energy Core to the door",
            "Una cosa más, que no sale de ninguna caja: los dados...", "One more thing, something you won't find in a crate: the dice...",
            "Una cosa más, que no sale de ninguna caja: los dados…", "One more thing, something you won't find in a crate: the dice…",
            "Apuesta del piso", "Floor bet", "Apostar", "Bet", "Ruleta", "Wheel", "Dados", "Dice",
            "Libro de desafíos", "Challenge book", "Archivo de desafíos", "Challenge archive",
            "Ronda adelantada", "Round advanced", "La siguiente horda se prepara para atacar", "The next horde is preparing to attack",
            "Empuja el Centro al hueco\n(clic derecho)", "Push the Core into the pit\n(right click)",
            "Baja cuando\nestés listo", "Descend when\nyou are ready",
            "WASD para moverte\nClic izquierdo para disparar", "WASD to move\nLeft click to shoot",
            "Arrastra al gato del minimapa\npara caminar\nMantén el dedo en el mapa\ny suelta para disparar",
                "Drag the cat on the minimap\nto walk\nHold your finger on the map\nand release to shoot",
            "Llegamos. Yo salí de esta torre; tu gato sigue adentro, encerrado hasta el fondo.\nHay que bajar limpiando, piso por piso, hasta que no les quede base. Y si caes, vuelves — sabiendo todo lo que ya sabías. Aquí morir solo cuesta tiempo.",
                "We made it. I escaped this tower; your cat is still inside, imprisoned at the very bottom.\nWe have to fight our way down, floor by floor, until they have nowhere left to hide. If you fall, you come back knowing everything you learned. Death only costs time here.",
            "Una cosa más, que no sale de ninguna caja: los dados. Al cerrar este mensaje, ábrelos con un clic en el botón que ves brillar; ahí te juegas lo que haya tirado en el piso.\nNo regalan nada: cambian lo que tienes por lo que te falta, y a veces te dejan sin las dos cosas.",
                "One more thing, something you won't find in a crate: the dice. Close this message, then click the glowing button to open them; you can wager the loot scattered on the floor.\nThey give nothing away: trade what you have for what you need, but sometimes you lose both.",
            "¿Ves lo que soltó? No son monedas: es energía, y la energía no se pierde nunca.\nAllá abajo todo lo que se rompe guarda algo así. Te dejo una caja de muestra.",
                "See what it dropped? Those aren't coins; they're energy, and energy is never lost.\nEverything you break below holds something like this. Here's a sample crate.",
            "La Sombra es un segundo tú, espalda con espalda: cuida lo que no estás mirando, y ya es tuya para siempre.\nLas flechas doradas no matan: cambian de bando al que tocan. Llegan contadas.",
                "The Shadow is another you, back to back: it watches what you can't, and it is yours forever.\nGolden arrows don't kill; they turn whoever they hit to your side. You only get a few.",
            "Abajo hay sellos que no ceden a la fuerza. Ceden a la paciencia, y la paciencia soy yo.\nDesde ahora vamos atados: si uno cae, cae el otro.",
                "Below are seals that won't yield to force. They yield to patience, and I am patience.\nFrom now on, we're bound together: if one of us falls, so does the other.",
            "El electroimán junto a tu retrato está encendido: cuando te acerques, vendré contigo. Puedes apagarlo o encenderlo desde ese botón o con N.\nNo sé seguirte. Empújame con tu daga —clic derecho— y bájame piso por piso.",
                "The electromagnet by your portrait is on: when you get close, I'll come with you. Toggle it with that button or the N key.\nI can't follow you on my own. Push me with your dagger—right click—and take me down one floor at a time.",
            "Ahí está tu entrada. Ahí abajo toman gatos de rehén — el tuyo está hasta el fondo, y si ves a otro preso en el camino, suéltalo.",
                "There's your way in. They take cats hostage down there—yours is at the very bottom. Free any other prisoner you find along the way.",
            "Yo no bajo: ahí abajo se llevan gatos, y no les voy a regalar otro. Pero no vas sin compañía.",
                "I'm not going down there: they steal cats, and I'm not handing them another one. But you won't be alone.",
            "Ella es mi coneja. Cuando la veas irse para algún lado, síguela: va a donde hay algo que vale la pena, aquí y en todos los pisos que sigan.\nEl Centro baja primero. Empújalo tú.",
                "That's my rabbit. Follow her when she heads somewhere: she leads you to something worthwhile, here and on every floor below.\nThe Core goes down first. Push it yourself.",
            "Déjame a mí.\nYa está abajo esperándote. Ahora sí: bájate tú.", "Leave it to me.\nIt's already waiting below. Now it's your turn to go down.",
            "Eso es. Ya está abajo esperándote.\nAhora sí: bájate tú.", "That's it. It's waiting for you below.\nNow you can go down.",
            "¡Espera! Se te olvidó lo que te dije de no ir solo.\nEl Centro baja contigo o no bajas: es tu compañero de viaje, no un mueble que dejas atrás.",
                "Wait! You forgot what I said about not going alone.\nThe Core comes with you or you don't go down: it's your travel companion, not furniture you leave behind.",
            "A ese hueco no.\nEse da a cualquier parte; el que abrió el meteorito es el que lleva al primer piso.",
                "Not that pit.\nThat one leads anywhere; the one opened by the meteor is the way to the first floor.",
            "Con la daga: clic derecho, y se mueve.\nPruébalo otra vez.", "Use the dagger: right click to move it.\nTry again.",
            "Faltan ", "Missing ", "de energía", "energy", "ELIGE UNA DIFICULTAD", "CHOOSE A DIFFICULTY",
            "ELIGE TU IDIOMA", "CHOOSE YOUR LANGUAGE", "MÉXICO", "MEXICO", "DIFICULTAD NORMAL", "NORMAL DIFFICULTY",
            "El juego sigue", "The game continues", "Ventana cerrada", "Window closed");

        Add(map,
            "¿CÓMO PISAS LA TORRE?", "HOW WILL YOU MOVE THROUGH THE TOWER?",
            "Elige cómo se mueven tú y las hordas. No se puede cambiar después: solo empezando de nuevo.",
                "Choose how you and the hordes move. This cannot be changed later without starting a new game.",
            "La torre tiene baldosas  (recomendado)", "The tower has tiles (recommended)",
            "Tú y los enemigos caminan sobre la cuadrícula del piso: solo en cruz, y en diagonal apretando dos teclas. Siempre terminas centrado en una baldosa. Girar solo se puede al llegar al centro, así que hay que anticiparse — y los enemigos, al moverse en línea, son mucho más fáciles de adelantar con una flecha.\n\nSi no sabes cuál elegir, es esta.",
                "You and the enemies move along the floor grid: in the four cardinal directions, or diagonally by pressing two keys. You always stop at the center of a tile. You can turn only when you reach its center, so plan ahead. Enemies move in straight lines, making them easier to outrun with an arrow.\n\nIf you are unsure, choose this.",
            "Vas a donde apuntas", "Move wherever you aim",
            "El movimiento de siempre: cualquier dirección, sin rieles.", "Classic movement: any direction, no grid.",
            "El tramo es muy ancho: la reja no llegaría a la otra pared", "The gap is too wide: the grate cannot reach the other wall.",
            "La reja necesita piso parejo de pared a pared", "The grate needs level floor from wall to wall.",
            "El pasillo de salida tiene que quedar libre", "The exit corridor must stay clear.",
            "Hace falta piso libre, sin huecos ni otra trampa", "There must be clear floor, with no pits or other traps.",
            "Clic: colocar · R: girar · Esc: cancelar", "Click: place · R: rotate · Esc: cancel",
            "Otro Centro de Energía espera en el umbral, frío y callado. No late solo: late con lo que le des.\nTienes ",
                "Another Energy Core waits at the threshold, cold and silent. It cannot beat on its own; it beats with what you give it.\nYou have ",
            "Darlo todo  (recomendado)", "Give everything (recommended)",
            "Le entregas hasta la última chispa y subes desnudo. Él despierta rugiendo, y arriba te cubre la espalda mientras tú vuelves a crecer. Nada se pierde en el camino.",
                "Give it your last spark and ascend with nothing. It awakens roaring and watches your back while you grow stronger again. Nothing is lost along the way.",
            "Partir la mitad", "Split it in half",
            "Media chispa para cada uno. Él abre los ojos, tú conservas tu filo — pero el camino se queda con algo de lo que mandes.",
                "Half a spark for each of you. It opens its eyes and you keep your edge, but the journey takes a little of what you send.",
            "Lo justo para que abra los ojos", "Just enough to wake it",
            "Apenas lo suficiente para despertarlo. Lo que mandes mezquino, mezquino llega: gran parte se derrama antes de tocarlo.",
                "Just enough to wake it. Give too little and little will arrive: much of it spills before reaching the Core.",
            "Seguir solo", "Go alone",
            "Subes entero y poderoso, y los primeros pisos caerán rápido. Él se queda aquí, apagado, y ya no vuelves por él en este viaje.",
                "Ascend at full strength, and the first floors will fall quickly. The Core stays here, dormant, and you cannot return for it on this journey.",
            "de energía guardada en tus mejoras.", "energy stored in your upgrades.",
            "Recompensa:  elige la dificultad", "Reward: choose the difficulty",
            "CAMPO ELÉCTRICO · RADIO 3 CELDAS", "ELECTRIC FIELD · 3-CELL RADIUS",
            "Energía disponible:", "Energy available:", "A depositar:", "Deposit amount:",
            "Clic: colocar · R: girar · Esc: cancelar", "Click: place · R: rotate · Esc: cancel",
            "Faltan ", "Missing ", "de energía", "more energy",
            "Aguanta  ", "Survive  ", "Vida  ", "Health  ",
            "¡AGUANTASTE!", "YOU SURVIVED!", "EL VENENO TE GANÓ", "THE POISON GOT YOU",
            "La Torre vuelve en ", "The tower returns in ", "El laberinto vuelve en ", "The maze returns in ",
            "ELIGE TU PARTIDA", "CHOOSE YOUR GAME", "PARTIDA NUEVA", "NEW GAME",
            "OBJETIVOS", "OBJECTIVES", "OBJETIVOS DEL TUTORIAL", "TUTORIAL OBJECTIVES",
            "OBJETIVOS · ¡LISTO!", "OBJECTIVES · COMPLETE",
            "Las flechas", "Arrows", "El carcaj", "The quiver",
            "Aquí puedes ordenar las flechas que ya conoces.", "Here you can organize the arrows you have learned.",
            "El orden también cambia el inventario del HUD y será el que use TAB.", "This order also changes the HUD inventory and the order used by TAB.",
            "Las fichas vacías conservan su lugar, pero no se podrán elegir con TAB.", "Empty slots keep their place, but TAB will skip them.",
            "Arrastra las fichas para ordenar", "Drag the tiles to reorder them",
            "Suelta sobre otra flecha para moverla.", "Drop onto another arrow to move it.",
            "El orden no cambió.", "The order did not change.", "Orden actualizado.", "Order updated.",
            "Veneno", "Poison", "Bomba", "Bomb", "Rayo", "Lightning",
            "Hielo", "Ice", "Perforante", "Piercing", "Viento", "Wind", "Vórtice", "Vortex",
            "Telaraña", "Web", "Espejismo", "Mirage",
            "Flecha de Espejismo", "Mirage Arrow", "Flechas de Espejismo", "Mirage Arrows",
            "Espejismo crea un doble que atrae a los enemigos cercanos durante unos segundos.",
                "Mirage creates a double that draws in nearby enemies for a few seconds.",
            "Libros encontrados", "Books found", "Minijuegos vencidos", "Mini-games beaten",
            "Portales destruidos", "Portals destroyed", "Llaves en su candado", "Keys in their locks",
            "Gatitos por rescatar", "Kittens to rescue", "OBJETIVOS · OCULTAR", "OBJECTIVES · HIDE",
            "OBJETIVOS · MOSTRAR", "OBJECTIVES · SHOW", "OBJETIVOS: OCULTAR", "OBJECTIVES: HIDE",
            "OBJETIVOS: MOSTRAR", "OBJECTIVES: SHOW", "Baja reja", "Lower the grate",
            "FÁCIL", "EASY", "DIFÍCIL", "HARD", "NORMAL", "NORMAL",
            "Clic: colocar", "Click: place", "Esc: cancelar", "Esc: cancel");

        // ====================== LO QUE EL INFORME DIO POR FALTANTE ======================
        //
        // Salen de `Tools/idioma_cobertura.py`, que junta todo lo que el
        // jugador puede leer —los `Text` de la escena y los literales que el
        // codigo escribe— y lista lo que sigue sonando a espaniol. Estos son
        // los que quedaban: los rotulos de la tienda y del resumen de la
        // partida, que viven en la escena, y un puniado de frases sueltas.
        Add(map,
            // El resumen de la partida.
            "RESUMEN DE LA PARTIDA", "RUN SUMMARY",
            "Rondas sobrevividas:", "Rounds survived:",
            "Enemigos eliminados:", "Enemies defeated:",
            "Tiempo de partida:", "Run time:",
            "Ronda máxima:", "Highest round:",
            "Como perdiste:", "How you died:",
            "Cómo perdiste:", "How you died:",
            "Tiempo sobrevivido:", "Time survived:",
            "Goblins eliminados:", "Goblins killed:",
            "Monedas en el suelo:", "Coins on the floor:",

            // Voz del Centro: frases completas para que no se traduzcan por
            // palabras sueltas y terminen mezclando idiomas.
            "Este piso no se cruza: se apaga.\nCierra sus grietas y la salida deja de estar sellada.",
                "This floor is not crossed; it is silenced.\nSeal its rifts and the exit will open.",
            "Eso que late es una grieta. Mientras lata, la horda no se termina.\nNo cuentes enemigos: cuenta grietas.",
                "That thing beating is a rift. While it beats, the horde never ends.\nDo not count enemies; count rifts.",
            "Fíjate bien: ahora vienen por los dos.\nVan por ti y por mí.",
                "Look closely: now they are coming for both of us.\nThey are after you and me.",
            "Una grieta no muere sin más: deja parado a su guardián, con todo lo que le quedaba adentro.\nLo que guardaba, ahora lo guarda él.",
                "A rift does not simply die: it leaves its guardian standing, with everything it had left inside.\nWhat it kept, the guardian keeps now.",
            "Tres guardianes, tres llaves.\nLa puerta de abajo pide las tres y no se conforma con dos.",
                "Three guardians, three keys.\nThe door below requires all three; two will not be enough.",
            "Un sello no se rompe: se escucha hasta que cede.\nQuédate cerca y no me muevas. Yo pongo la paciencia; tú, el tiempo.",
                "A seal is not broken; you listen until it gives way.\nStay close and do not move me. I bring the patience; you bring the time.",
            "Yo no sé defenderme. Eso te toca a ti.\nY si me apagan, se apaga también lo que te trajo hasta aquí.",
                "I cannot defend myself. That is your job.\nAnd if they snuff me out, the thing that brought you here goes dark too.",
            "Eso que acabas de aprender no se queda en este piso.\nBaja contigo. Por eso el fondo, que hoy parece imposible, un día no lo va a ser.",
                "What you just learned will not stay on this floor.\nIt comes down with you. That is why the depths, impossible today, will not always be.",

            // Frases motivacionales que aparecen alrededor de la coneja.
            "Pesa menos que tu daga. Ten eso en cuenta la próxima.", "She weighs less than your dagger. Keep that in mind next time.",
            "Es de las pocas cosas aquí que no te quiere morder.", "She is one of the few things here that does not want to bite you.",
            "No se defiende. Ni se le ocurre que debería.", "She cannot defend herself. It has not even occurred to her that she should.",
            "Te sigue porque confía. Es un error que comete seguido.", "She follows you because she trusts you. It is a mistake she keeps making.",
            "Esa cosa cabe en tus dos manos. Pégale a algo de tu tamaño.", "That little thing fits in both your hands. Pick on something your own size.",
            "Hay quinientos goblins en esta torre. Le pegaste a la coneja.", "There are five hundred goblins in this tower. And you hit the rabbit.",
            "Apuntar es la mitad del trabajo. La otra mitad es mirar.", "Aiming is half the job. The other half is looking.",
            "Tu puntería es excelente. Tu criterio, menos.", "Your aim is excellent. Your judgment, less so.",
            "Lo que está adelante de ti no siempre es el enemigo.", "What is in front of you is not always the enemy.",
            "Un golpe de más y te quedas sin quien te encuentre los huevos.", "One more hit and you will lose the one who finds your eggs.",
            "Está de tu lado. Avísale a tu mano.", "She is on your side. Tell your hand.",
            "La próxima, un segundo antes de atacar: mira qué hay ahí.", "Next time, before you attack, take a second to see what is there.",
            "Felicidades. Acabas de ganarle a una coneja.", "Congratulations. You just beat up a rabbit.",
            "Yo tampoco la entiendo, pero no por eso le pego.", "I do not understand her either, but I do not hit her for it.",
            "Si querías llamar su atención, funcionó.", "If you wanted her attention, you got it.",

            // La tienda de mejoras.
            "Daño daga (+)", "Dagger damage (+)",
            "Distancia daga (+)", "Dagger reach (+)",
            "Cooldown daga (+)", "Dagger cooldown (+)",
            "Daño distancia (+)", "Ranged damage (+)",
            "carga distancia (+)", "Ranged charge (+)",
            "Carga distancia (+)", "Ranged charge (+)",
            "Criticos (+)", "Crits (+)",
            "Críticos (+)", "Crits (+)",
            "Velocidad (+)", "Speed (+)",
            "Suerte (+)", "Luck (+)",
            "Vida Centros (+)", "Core health (+)",
            "+5 flechas y llenar", "+5 arrows and refill",
            "+10 Flechas", "+10 arrows",
            "TIENDA dE HABILIDADES", "ABILITY SHOP",
            "Empezar de nuevo", "Start over",

            // Trampas y paneles.
            "Cerrar (E)", "Close (E)",
            "Trampa electrificante", "Electrified trap",
            "Trampa electrificante (E)", "Electrified trap (E)",
            "Trampa electrificante: ENCENDIDA (E)  ·  Panel (F)",
                "Electrified trap: ON (E)  ·  Panel (F)",
            "Trampa electrificante: APAGADA (E)  ·  Panel (F)",
                "Electrified trap: OFF (E)  ·  Panel (F)",
            "UBICACIÓN BLOQUEADA", "PLACEMENT BLOCKED",
            "3×3 · CARGA 30%\nCLIC: COLOCAR   ESC: CANCELAR",
                "3×3 · CHARGE 30%\nCLICK: PLACE   ESC: CANCEL",

            // El libro y el Centro dormido.
            "Todavía no puedes usar esto.", "You cannot use this yet.",
            "No alcanzó para ningún don. Late, y eso ya es algo.",
                "Not enough for a single gift. It beats, and that already counts.");

        Add(map,
            "Con el walkie-talkie de tu cinturón podré guiarte aunque no me veas. Al cerrar este mensaje verás el botón de la radio y empezará a sonar música tranquila. Puedes probarlo aquí antes de bajar.",
            "I can guide you through the walkie-talkie on your belt, even when you can't see me. Close this message to reveal the radio button and start some relaxing music. You can try it here before heading down.");
        Add(map,
            "Tu mago sigue en la pelea, en cámara lenta.", "Your wizard is still fighting in slow motion.",
            "Pausar minijuego y volver a la pelea", "Pause minigame and return to battle",
            "Usa el botón azul de arriba a la derecha para pausar el minijuego.", "Use the blue button at the top right to pause the minigame.",
            "El peso del mundo", "The Weight of the World", "El puente de ceniza", "The Ash Bridge",
            "ELIGE LA DIFICULTAD", "CHOOSE DIFFICULTY", "DESAFÍO EN PAUSA", "CHALLENGE PAUSED",
            "Intentos:  ilimitados", "Unlimited attempts",
            "Reloj que tendrás y niveles que deja vencerlo.", "Time limit and levels gained for winning.",
            "Encuentra y recuerda tres cifras ocultas en el laberinto.", "Find and remember three digits hidden in the maze.",
            "Esquiva las parvadas: sus golpes pueden desviar al Centro.", "Dodge the flocks. They can knock the Core off course.",
            "Toca cerca del Centro para golpearlo con la daga. Para mandarlo a la derecha, toca a su izquierda. Usa PAUSA para detener el desafío.",
                "Tap near the Core to strike it with the dagger. Tap on its left to send it right. Use PAUSE to stop the challenge.",
            "Las losas de bronce son firmes. El resto se agrieta al pisarlo. Cruza antes de que la roca se hunda en la lava.",
                "Bronze tiles are safe. Other tiles crack under your weight. Cross before the stone sinks into the lava.",
            "Usa la palanca para corregir el rumbo. Toca cerca del Centro para impulsarlo desde el lado contrario. Pausar o cerrar el libro guarda la partida.",
                "Steer with the stick. Tap close to the Core on the opposite side of the direction you want it to go. Pausing or closing the book saves your run.",
            "Corrige el rumbo con WASD. Pausar o cerrar el libro guarda la partida.",
                "Steer with WASD. Pausing or closing the book saves your run.",
            "Usa la palanca para corregir el rumbo. Pausar o cerrar el libro guarda la partida.",
                "Steer with the stick. Pausing or closing the book saves your run.",
            "Encuentra las tres cifras en una sola travesía. Memoriza su orden por las gemas y llega a la terminal.",
                "Find all three digits in one crossing. The gems tell you their order. Remember the code and reach the terminal.",
            "¡CLAVE APRENDIDA!", "CODE LEARNED!", "Código del segundo candado aprendido.", "You learned the code for the second lock.",
            "¡Parvada de vampiros! El Centro perdió el equilibrio.", "Vampire flock! The Core was knocked off course.",
            "Resultado:  ¡candado abierto!", "Result: Lock opened!", "Resultado:  busca la llave", "Result: Find the key",
            "Resultado:  tienes la llave — al candado", "Result: Key collected. Head for the lock.",
            "Llave:  en tu poder", "Key collected", "Llave:  sin encontrar", "Key not found");

        Add(map, "La radio retomará donde iba", "The radio will pick up where it left off",
            "SIN SON.", "MUTED", "Sin pistas .opus", "No .opus tracks", "MÁS", "MORE",
            "Todavía no hay comentarios guardados.", "No saved comments yet.");
        Add(map,
            "El circuito de la clave", "The Key Circuit",
            "Tres operaciones seguidas: una resta, una multiplicación y una división.",
                "Three operations in a row: a subtraction, a multiplication and a division.",
            "Conecta las cinco piezas en orden sin cruzar tu trazo. Si fallas, vuelves a la primera.",
                "Connect the five pieces in order without crossing your path. Fail and you go back to the first one.",
            "Avanza una loseta con las flechas. Vuelve sobre tu último paso para borrarlo.",
                "Use the arrows to move one tile. Step back onto your last tile to undo it.",
            "Avanza una loseta con WASD o las flechas. Vuelve sobre tu último paso para borrarlo.",
                "Use WASD or the arrow keys to move one tile. Step back onto your last tile to undo it.",
            "Las flechas doradas indican tu recorrido. No cruces tu propio trazo. Pausar o cerrar el libro conserva las piezas y el camino.",
                "Gold arrows show your path. Do not cross it. Pausing or closing the book saves the pieces and your path.",
            "Forma la operación sin cruzar tu trazo.", "Solve the operation without crossing your path.",
            "¡Correcto!", "Correct!", "Operación", "Step",
            "Vuelves a la primera.", "Back to the first one.",
            "Tramo deshecho. Elige otra loseta.", "Step undone. Choose another tile.",
            "El circuito no puede cruzarse.", "You cannot cross your path.",
            "El circuito no puede cruzarse. Vuelve sobre tu último paso para borrarlo.",
                "You cannot cross your path. Step back onto your last tile to undo it.",
            "Mantén el Centro dentro del tablero.", "Keep the Core on the board.",
            "¡CIRCUITO COMPLETADO!", "CIRCUIT COMPLETE!");
        Add(map, "¡Pieza conectada! Sigue el circuito.", "Piece linked! Keep going.",
            "Revisa la operación.", "Check the operation.", "Vuelve a intentarlo.", "Try again.");
        Add(map, "CIRCUITO EN PAUSA", "CIRCUIT PAUSED");

        // El cartel del trazo torcido (ver `CircuitCodeMiniGame`).
        Add(map,
            "Orden equivocado: conectaste", "Wrong order: you connected",
            "donde iba", "where you needed",
            "el primer número", "the first number",
            "el signo", "the sign",
            "el segundo número", "the second number",
            "el igual", "the equals sign",
            "el resultado", "the result");

        // Los dos botones de silencio del menú (ver `MenuPanelUI.Explain`).
        Add(map,
            "Silenciar el walkie-talkie", "Mute the walkie-talkie",
            "Prender el walkie-talkie", "Unmute the walkie-talkie",
            "Silenciar los efectos de sonido", "Mute the sound effects",
            "Prender los efectos de sonido", "Unmute the sound effects");

        return map;
    }

    private static void Add(Dictionary<string, string> map, params string[] pairs)
    {
        for (int i = 0; i + 1 < pairs.Length; i += 2)
            map[pairs[i]] = pairs[i + 1];
    }
}
