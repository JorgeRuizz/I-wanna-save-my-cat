using UnityEngine;

public enum DifficultyLevel
{
    Facil = 0,
    Normal = 1,
    Dificil = 2
}

/// <summary>
/// Qué tan dura es la partida. Se elige una sola vez, al terminar la
/// presentación del nivel (ver `DifficultyPrompt`), y de ahí en más todo el
/// juego la consulta desde acá.
///
/// NORMAL ES EL PUNTO CERO: todos sus multiplicadores son 1, así que el
/// balance que ya estaba afinado queda EXACTAMENTE igual que antes. Fácil
/// divide a la mitad y Difícil duplica — la misma escala que el usuario pidió
/// para la vida de las Grietas (2500 / 5000 / 10000), aplicada al resto.
///
/// Es estática por el mismo motivo que `PlayerProgress` y `Currency`: tiene
/// que sobrevivir a la tecla R (que recarga la escena pero no debe hacerte
/// volver a elegir dificultad a mitad de partida). Solo se borra con "Empezar
/// de Nuevo" (`Shop.StartOver`), que es justo cuando tiene sentido volver a
/// preguntar.
/// </summary>
public static class GameDifficulty
{
    /// <summary>El ajuste de vida pedido para los enemigos normales. Se
    /// combina con la dificultad y no se aplica a las Grietas ni a los jefes
    /// de Última Defensa.</summary>
    public const float EnemyHealthMultiplier = 2f;

    /// <summary>En DIFICIL, las flechas y los ataques dirigidos del jugador
    /// tambien danan al Centro de Energia.
    ///
    /// POR QUE ES UN CAMBIO DE FONDO Y NO UN CASTIGO SUELTO. Hoy el Centro es
    /// una pared amiga: conviene pelear pegado a el porque las flechas lo
    /// atraviesan y los enemigos que lo rodean son blanco facil. Con fuego
    /// amigo, esa misma posicion pasa a ser un riesgo propio — el jugador tiene
    /// que cuidar al Centro tambien de si mismo, que es la tension que esta
    /// dificultad deberia producir.
    ///
    /// Vive aca y no en cada script que dispara porque la condicion es la
    /// misma en todos: `Arrow`, `PlayerMelee` y lo que venga despues preguntan
    /// una sola cosa en un solo lugar.</summary>
    /// <summary>Si las flechas del jugador danian a su propio Centro.
    ///
    /// AHORA ES SIEMPRE, EN TODAS LAS DIFICULTADES. Antes solo en dificil, y
    /// eso le quitaba al juego su tension mas interesante: defender al Centro
    /// deberia exigir PUNTERIA, no solo volumen de disparos. Con el Centro
    /// inmune, la jugada optima en facil y normal era disparar a ciegas hacia
    /// el bulto — y el Centro, que es tu compania y tu objetivo a la vez,
    /// quedaba convertido en una pared que te cubre.
    ///
    /// Lo que la dificultad cambia sigue siendo todo lo demas (vida, cantidad,
    /// prioridad de los enemigos); esto pasa a ser una regla del juego y no un
    /// ajuste de dificultad.</summary>
    public static bool FriendlyFireOnEnergyCenter => true;

    /// <summary>Cuantos golpes aguanta un enemigo que esta atacando un Centro
    /// de Energia antes de girarse hacia el jugador.
    ///
    /// LO QUE ESTO CAMBIA DE VERDAD. Hasta ahora bastaba UN flechazo para
    /// sacarle un enemigo de encima al Centro, asi que defender se reducia a
    /// repartir flechazos: no habia nada que decidir. Con un umbral, el jugador
    /// tiene que ELEGIR entre seguir castigando al que esta rompiendo el Centro
    /// o atender lo que le viene encima a el. Esa eleccion es el contenido de la
    /// dificultad; el numero solo decide cuanto aprieta.
    ///
    /// Los rangos se sortean por enemigo, no son fijos, y eso tambien importa:
    /// con un numero exacto el jugador aprende a contar golpes y la decision se
    /// vuelve aritmetica. Con un rango tiene que leer la situacion.
    ///
    /// - **Facil**: 1 golpe. Es el comportamiento de siempre — pegale y se da
    ///   vuelta. En facil el Centro no deberia ser una fuente de tension.
    /// - **Normal**: 1 o 2.
    /// - **Dificil**: 2 o 3.</summary>
    public static int GetHitsBeforeLeavingEnergyCenter()
    {
        switch (Current)
        {
            case DifficultyLevel.Facil: return 1;
            case DifficultyLevel.Dificil: return Random.Range(2, 4);
            default: return Random.Range(1, 3);
        }
    }

    /// <summary>Falso hasta que el jugador elige. Lo mira `DifficultyPrompt`
    /// para no volver a preguntar al recargar la escena con R.</summary>
    public static bool HasChosen { get; private set; }

    public static DifficultyLevel Current { get; private set; } = DifficultyLevel.Normal;

    public static void Choose(DifficultyLevel level)
    {
        Current = level;
        HasChosen = true;
    }


    // ------------------------------------------------- guardado de partidas
    //
    // Este estado es privado a proposito y asi tiene que seguir: nadie de
    // afuera deberia poder manosearlo. Lo unico que se abre es una puerta
    // chica para el guardado (ver `SaveSlots`), que necesita sacarlo entero y
    // volverlo a poner entero.

    public static void Import(DifficultyLevel level, bool chosen)
    {
        Current = level;
        HasChosen = chosen;
    }

    public static void ResetAll()
    {
        Current = DifficultyLevel.Normal;
        HasChosen = false;
    }

    public static string GetLabel(DifficultyLevel level)
    {
        switch (level)
        {
            case DifficultyLevel.Facil: return "Fácil";
            case DifficultyLevel.Dificil: return "Difícil";
            default: return "Normal";
        }
    }

    /// <summary>El multiplicador que se le aplica a TODO lo que hace peligrosos
    /// a los enemigos: su daño, su vida, su velocidad, la vida de las Grietas y
    /// la de los jefes. 1 en Normal a propósito (ver el comentario de la
    /// clase).</summary>
    public static float EnemyScale
    {
        get
        {
            switch (Current)
            {
                case DifficultyLevel.Facil: return 0.5f;
                case DifficultyLevel.Dificil: return 2f;
                default: return 1f;
            }
        }
    }

    /// <summary>La velocidad se escala MUCHO más suave que el resto. Al doble,
    /// un goblin corre más rápido que el jugador y no hay forma de esquivarlo
    /// ni de retroceder: deja de ser difícil y pasa a ser injusto. A la mitad
    /// pasa lo contrario — se arrastran tan lento que ni llegan a alcanzarte.
    /// Con la raíz cuadrada, Fácil queda en 0.71 y Difícil en 1.41, que se
    /// notan de verdad sin romper la persecución.</summary>
    public static float EnemySpeedScale => Mathf.Sqrt(EnemyScale);

    /// <summary>Vida de cada Grieta. Son números EXACTOS pedidos por el
    /// usuario, no una multiplicación: el valor que había (10000) se sintió
    /// demasiado, así que Normal baja a 5000 y ese pasa a ser el nuevo punto
    /// de referencia.</summary>
    public static int GetRiftHealth()
    {
        switch (Current)
        {
            case DifficultyLevel.Facil: return 2500;
            case DifficultyLevel.Dificil: return 10000;
            default: return 5000;
        }
    }

    /// <summary>Escala un entero sin dejarlo nunca en 0 — un daño que se
    /// redondee a cero volvería inofensivo al enemigo en vez de solo más
    /// débil.</summary>
    public static int ScaleInt(int value)
    {
        if (value <= 0) return value;
        return Mathf.Max(1, Mathf.RoundToInt(value * EnemyScale));
    }
}
