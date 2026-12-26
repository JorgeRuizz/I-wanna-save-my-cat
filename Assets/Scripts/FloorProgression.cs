using UnityEngine;

/// <summary>
/// Qué hace más fuerte a un piso que al anterior.
///
/// ====================== POR QUE EXISTE UN SOLO LUGAR ======================
///
/// Hasta ahora el juego tenía un solo piso jugable y todo lo demás estaba
/// pensado para él: la tabla de rondas del `GameManager` arranca con tres
/// goblins flacos, y el único escalado que había era el de la dificultad
/// elegida (ver `GameDifficulty`). Bajar al piso 2 con esa misma tabla hacía
/// que el piso nuevo empezara igual de fácil que el primero — el jugador
/// baja con más poder, más habilidades y un Centro más, y se encuentra otra
/// vez con tres goblins de 15 de vida.
///
/// Acá está la respuesta, entera y en un lado solo: el piso mueve DOS cosas y
/// nada más.
///
///   1. **Dónde empieza la tabla de rondas.** El piso 2 no arranca en la
///      ronda 1: arranca en la 5, que es la primera que trae goblins de
///      espada. "Ya no empieza con goblins normales sino con los de espada y
///      de ahí para arriba los demás tipos" — eso es exactamente un
///      corrimiento, y la tabla ya tiene la progresión de tipos adentro.
///   2. **Cuánto aguantan y cuánto pegan.** Un factor por piso que se
///      multiplica con el de la dificultad, para que los pisos de arriba de
///      la tabla (que ya se quedó sin rondas) sigan subiendo.
///
/// ====================== POR QUE CORRER LA TABLA Y NO ESCRIBIR OTRA ======================
///
/// Porque la tabla del `GameManager` YA es una progresión de tipos de enemigo
/// pensada a mano: ronda 1 goblins, ronda 2 ratas, ronda 3 serpientes, ronda 4
/// vampiros, ronda 5 los tres pesados (espada, bola de fuego, tortuga).
/// Correrla cuatro lugares por piso reusa ese diseño en vez de duplicarlo, y
/// cada piso nuevo hereda el trabajo de balance del primero.
///
/// Es explícitamente la versión PROVISIONAL que se pidió: "por mientras
/// hagamos eso, para tener la base... después armamos ya el nivel 2 más
/// personalizado con sus propias reglas y estilos de sprites y enemigos".
/// Cuando el piso 2 tenga su propia tabla, esto se reemplaza por ella sin
/// tocar nada más — `RoundManager` y `GoblinAI` solo preguntan acá.
/// </summary>
public static class FloorProgression
{
    /// <summary>Los pisos que tiene la torre. Es el mismo número que dibuja
    /// `TowerProgressHud` (siete ventanas, una por piso) y el mismo del diseño
    /// de los siete Chakras — ver `ChakraProgress`.</summary>
    public const int TowerFloors = 7;

    /// <summary>Cuántas rondas se corre la tabla por cada piso bajado.
    ///
    /// CUATRO, Y NO ES UN NUMERO AL AZAR: con cuatro, el piso 2 arranca en la
    /// ronda 5, que es la primera de la tabla que trae goblins de espada
    /// (antes de esa hay goblins, ratas, serpientes y vampiros). Ese era el
    /// pedido textual. Cambiar este número cambia con qué te recibe cada piso,
    /// así que es EL knob de este archivo.</summary>
    public const int RoundsPerFloorStep = 4;

    /// <summary>Cuánto más duro es cada piso, además del corrimiento. Al 25%
    /// por piso, el séptimo pega y aguanta dos veces y media más que el
    /// primero — y eso se multiplica con la dificultad elegida, así que en
    /// Difícil el último piso queda en 5x el primero en Normal.
    ///
    /// Hace falta aparte del corrimiento porque la tabla tiene diez rondas y
    /// se agota: del piso 3 en adelante el corrimiento ya da siempre la última
    /// ronda, y sin esto los pisos 3 a 7 serían idénticos entre sí.</summary>
    public const float ExtraStrengthPerFloor = 0.25f;

    /// <summary>En qué piso está la partida. Sale de donde ya salía (ver
    /// `EnergyCenterBallLibrary.CurrentFloor`, que a su vez lo deriva de
    /// `ChakraProgress`): un contador propio acá serían dos cuentas que se
    /// pueden desfasar.</summary>
    public static int Floor => Mathf.Max(1, EnergyCenterBallLibrary.CurrentFloor);

    /// <summary>Si todavía queda torre para abajo.</summary>
    public static bool HasNextFloor => Floor < TowerFloors;

    /// <summary>Qué entrada de la tabla de rondas le toca a esta ronda de este
    /// piso, ya como índice (base 0) y acotada a lo que la tabla tenga.
    ///
    /// En el piso 1 devuelve exactamente lo de siempre: `RoundsPerFloorStep`
    /// se multiplica por cero. Eso importa — el primer piso ya está balanceado
    /// y este cambio no puede tocarlo.</summary>
    public static int RoundConfigIndex(int round, int configuredRounds)
    {
        if (configuredRounds <= 0) return 0;

        int shifted = round + RoundsPerFloorStep * (Floor - 1);

        return Mathf.Clamp(shifted, 1, configuredRounds) - 1;
    }

    /// <summary>El factor de fuerza del piso. 1 exacto en el piso 1.</summary>
    public static float EnemyScale => 1f + ExtraStrengthPerFloor * (Floor - 1);

    /// <summary>La velocidad escala MUCHO más suave, por el mismo motivo que
    /// en la dificultad (ver `GameDifficulty.EnemySpeedScale`): un enemigo más
    /// rápido que el jugador no es difícil, es injusto. Con la raíz, el piso 7
    /// corre un 58% más rápido en vez de un 150%.</summary>
    public static float SpeedScale => Mathf.Sqrt(EnemyScale);

    /// <summary>Escala un entero sin dejarlo nunca en 0 — mismo criterio y
    /// mismo motivo que `GameDifficulty.ScaleInt`: un daño redondeado a cero
    /// volvería inofensivo al enemigo en vez de solo más débil.</summary>
    public static int ScaleInt(int value)
    {
        if (value <= 0) return value;

        return Mathf.Max(1, Mathf.RoundToInt(value * EnemyScale));
    }
}
