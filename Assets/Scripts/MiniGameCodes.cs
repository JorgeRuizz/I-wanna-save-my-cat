using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Las claves que desbloquean los minijuegos de librero. El segundo candado
/// usa tres cifras que se encuentran en el laberinto de ceniza; los demás
/// conservan las siete cifras existentes.
///
/// ====================== LA CLAVE NO ES LA LLAVE ======================
///
/// Son dos cosas distintas y se consiguen por caminos distintos, y eso es todo
/// el diseño:
///
///   - La LLAVE es un objeto. La suelta el guardián de una Grieta al morir y
///     se recoge del piso (ver `LockKeyPickup`). Tiene color.
///   - La CLAVE es información. La desbloquea un minijuego de librero. Tiene
///     el MISMO color que la llave a la que corresponde.
///
/// Tener una sin la otra no sirve. El candado rojo pide la llave roja CON la
/// clave roja grabada, así que el jugador tiene que haber matado a ese
/// guardián Y haber ganado ese minijuego. Juntarlas es un acto deliberado
/// suyo, no algo que pase solo.
///
/// ====================== EL COLOR ES LA RELACIÓN ======================
///
/// Minijuego 0 → clave 0 → candado 0 → llave 0, y los cuatro comparten color
/// (ver `LockColors`). No hay ninguna otra regla, ni hace falta: el jugador
/// mira la llave, mira el candado, y ya sabe.
///
/// Por eso el índice de acá es el ÍNDICE DEL CANDADO y no "el número de
/// minijuego": son el mismo número, y nombrarlo por el candado deja claro para
/// qué sirve.
///
/// ====================== SE SORTEA UNA VEZ Y SE GUARDA ======================
///
/// Mismo criterio que `MiniGameRewards`, y por el mismo motivo: una clave que
/// cambiara entre partidas sería una clave que el jugador no puede anotar en
/// un papel. Se guarda el NÚMERO y no la semilla — una semilla solo reproduce
/// el mismo sorteo mientras el algoritmo no cambie, y acá lo que no puede
/// cambiar nunca es el número que el jugador ya vio.
/// </summary>
public static class MiniGameCodes
{
    /// <summary>Largo habitual de las claves. El segundo candado tiene una
    /// longitud propia, porque su minijuego enseña tres cifras.</summary>
    public const int Digits = 7;

    private const int ThreeDigitCodeLockIndex = 1;
    private const int ThreeDigitCodeLength = 3;
    private const int SevenDigitMin = 1000000;
    private const int SevenDigitMax = 9999999;
    private const int ThreeDigitMin = 100;
    private const int ThreeDigitMax = 999;

    private static readonly Dictionary<string, int> cache = new Dictionary<string, int>();
    private static bool loaded;

    public static int DigitsForLock(int lockIndex)
    {
        return lockIndex == ThreeDigitCodeLockIndex ? ThreeDigitCodeLength : Digits;
    }

    private static string Key(int floor, int lockIndex)
    {
        return floor.ToString(CultureInfo.InvariantCulture) + ":"
            + lockIndex.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>La clave del candado `lockIndex` de este piso. Se sortea la
    /// primera vez que se pregunta y después devuelve siempre la misma.
    ///
    /// SE SORTEA AL PREGUNTAR Y NO AL GANAR, a propósito: así el libro puede
    /// mostrar de antemano que ESTE librero da la clave del candado rojo, sin
    /// revelar el número. Saber qué se está jugando es lo que convierte el
    /// desafío en una decisión.</summary>
    public static int For(int floor, int lockIndex)
    {
        EnsureLoaded();

        string key = Key(floor, lockIndex);

        int code;
        int min = lockIndex == ThreeDigitCodeLockIndex ? ThreeDigitMin : SevenDigitMin;
        int max = lockIndex == ThreeDigitCodeLockIndex ? ThreeDigitMax : SevenDigitMax;
        if (cache.TryGetValue(key, out code))
        {
            // Migra claves antiguas del candado 2, que se habían generado con
            // el largo global de siete cifras, a un valor estable de tres.
            if (code >= min && code <= max) return code;
            if (lockIndex != ThreeDigitCodeLockIndex) return code;

            int remainder = code % (ThreeDigitMax - ThreeDigitMin + 1);
            if (remainder < 0) remainder += ThreeDigitMax - ThreeDigitMin + 1;
            code = ThreeDigitMin + remainder;
            cache[key] = code;
            Save();
            return code;
        }

        // Generador propio y no el global: sembrar el global le correría la
        // secuencia al generador del mapa y a todo lo demás.
        code = Random.Range(min, max + 1);

        cache[key] = code;
        Save();

        return code;
    }

    /// <summary>Si el jugador ya se ganó esta clave, o sea si ya superó el
    /// minijuego que la entrega.
    ///
    /// NO ES LO MISMO QUE "existe". La clave existe desde que alguien la
    /// pregunta —el libro la necesita para prometerla— pero el jugador no la
    /// CONOCE hasta ganar. Confundir las dos cosas dejaría grabar una clave
    /// que nunca se jugó.</summary>
    public static bool IsKnown(int floor, int lockIndex)
    {
        return AbilityBookProgress.IsDone(floor, lockIndex);
    }

    /// <summary>La clave tal como se le muestra al jugador, o una fila de
    /// interrogantes si todavía no la ganó.</summary>
    public static string Display(int floor, int lockIndex)
    {
        if (!IsKnown(floor, lockIndex)) return new string('?', DigitsForLock(lockIndex));

        return For(floor, lockIndex).ToString("D" + DigitsForLock(lockIndex),
            CultureInfo.InvariantCulture);
    }

    /// <summary>El color del candado al que corresponde esta clave. Sale de
    /// `LockColors`, el mismo sitio del que lo sacan el candado y la llave, así
    /// que los tres no pueden decir colores distintos.</summary>
    public static Color ColorOf(int lockIndex)
    {
        return LockColors.For(lockIndex);
    }

    public static string ColorNameOf(int lockIndex)
    {
        return LockColors.NameOf(lockIndex);
    }

    // ==================================================== guardado

    /// <summary>Se lee de `AbilityBookProgress.MiniGameCodes`, que es un
    /// `public static string` y por eso viaja solo en el guardado (ver
    /// `StaticFieldDump`, que no admite arreglos — de ahí que todo vaya en una
    /// sola cadena). Mismo truco que `MiniGameRewards` y que
    /// `AbilityBookProgress.Assignments`.</summary>
    private static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;

        cache.Clear();

        string raw = AbilityBookProgress.MiniGameCodes;
        if (string.IsNullOrEmpty(raw)) return;

        foreach (string chunk in raw.Split(';'))
        {
            if (string.IsNullOrEmpty(chunk)) continue;

            // piso:candado:clave
            string[] parts = chunk.Split(':');
            if (parts.Length < 3) continue;

            int code;
            if (!int.TryParse(parts[2], NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out code))
            {
                continue;
            }

            cache[parts[0] + ":" + parts[1]] = code;
        }
    }

    private static void Save()
    {
        List<string> chunks = new List<string>();

        foreach (KeyValuePair<string, int> entry in cache)
        {
            chunks.Add(entry.Key + ":"
                + entry.Value.ToString(CultureInfo.InvariantCulture));
        }

        AbilityBookProgress.MiniGameCodes = string.Join(";", chunks);
    }

    /// <summary>Todo a cero. La llama "Empezar de Nuevo".</summary>
    public static void ResetAll()
    {
        cache.Clear();
        loaded = true;
        AbilityBookProgress.MiniGameCodes = "";
    }

    /// <summary>Vuelve a leer del guardado. La llama la carga de una partida:
    /// sin esto, el cache de la partida anterior se quedaría puesto.</summary>
    public static void Reload()
    {
        loaded = false;
        cache.Clear();
    }
}
