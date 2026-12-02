using UnityEngine;

/// <summary>
/// El seguimiento del descubrimiento que termina regalando **Trepar Paredes**.
///
/// LA HABILIDAD NO SE COMPRA NI SE ENCUENTRA: SE DEDUCE. Es el premio a que el
/// jugador haya atado tres cosas por su cuenta, **en orden**:
///
/// 1. Quedó adentro de la pared (lo mandó un rayo de la Grieta, o salió de una
///    avalancha en el momento justo) y vio que ahí se puede caminar.
/// 2. Bajó de la pared con una avalancha.
/// 3. Y **dedujo solo** que con esa misma avalancha podía volver a subir — o
///    sea, volvió a quedar en la pared **por avalancha**, ya sabiendo lo que
///    hacía.
///
/// El orden es lo que separa la deducción de la casualidad. Los tres pasos
/// sueltos los puede juntar cualquiera a los tropezones; juntarlos en ese orden
/// significa que entendió la regla. Por eso no alcanza con contar tres
/// banderas: hay que exigir la secuencia.
///
/// POR QUÉ ES ESTÁTICO Y NO UN CAMPO DEL JUGADOR. Mismo motivo que
/// `LockProgress`: morir recarga la escena, y un campo de instancia se va con
/// ella. Un descubrimiento que se borra porque te mataron no es un
/// descubrimiento, es una trampa — y este en particular puede llevar varias
/// partidas de entender. Sobrevive a morir y a la tecla R, y solo se borra con
/// "Empezar de Nuevo".
/// </summary>
public static class WallClimbProgress
{
    /// <summary>En qué paso de la deducción va el jugador.</summary>
    private enum Step
    {
        Nothing,
        WasInsideWall,
        CameDownWithAvalanche,
        Earned,
    }

    private static Step step;

    /// <summary>True cuando el jugador ya se ganó Trepar Paredes.</summary>
    public static bool HasWallClimb => step == Step.Earned;

    /// <summary>True si el jugador ya estuvo adentro de la pared alguna vez.
    /// Lo mira la alerta de bug para no repetirse.</summary>
    public static bool HasSeenTheBug => step != Step.Nothing;

    /// <summary>Paso 1. Lo llama `WallWalkState` al entrar al estado.</summary>
    public static void MarkDiscoveredInsideWall()
    {
        if (step == Step.Nothing) step = Step.WasInsideWall;
    }

    /// <summary>Paso 2: lo bajó una avalancha estando en la pared.
    ///
    /// Solo cuenta viniendo del paso 1. Que a alguien lo revuelque una
    /// avalancha en el piso no tiene nada que ver con esto.</summary>
    public static void MarkCameDownWithAvalanche()
    {
        if (step == Step.WasInsideWall) step = Step.CameDownWithAvalanche;
    }

    /// <summary>Paso 3: volvió a la pared POR AVALANCHA, ya habiendo bajado con
    /// una. Acá es donde se gana la habilidad.
    ///
    /// Devuelve true solo la vez que la gana, para que quien llame pueda
    /// festejarlo una sola vez.</summary>
    public static bool MarkClimbedBackWithAvalanche()
    {
        if (step != Step.CameDownWithAvalanche) return false;

        step = Step.Earned;
        return true;
    }

    // ------------------------------------------------ el rastro de la avalancha

    private static float lastAvalancheContact = -999f;

    /// <summary>Cuanto vale un contacto con la avalancha para decir que ELLA
    /// fue la que te movio.
    ///
    /// Hace falta una ventana y no un instante porque el empujon y el cambio de
    /// celda no pasan en el mismo cuadro: la avalancha arrastra al jugador un
    /// rato y recien despues queda adentro (o afuera) de la pared. Y
    /// `WallWalkState` ademas espera un tercio de segundo antes de dar el
    /// estado por bueno.</summary>
    private const float ContactWindow = 2f;

    /// <summary>Lo llama la avalancha cada cuadro que tiene al jugador
    /// encima.</summary>
    public static void NoteAvalancheContact()
    {
        lastAvalancheContact = UnityEngine.Time.time;
    }

    /// <summary>Si una avalancha movio al jugador hace poco. Es lo que separa
    /// "entre a la pared" de "la avalancha me metio en la pared", que son dos
    /// pasos distintos de la deduccion.</summary>
    public static bool MovedByAvalancheRecently =>
        UnityEngine.Time.time - lastAvalancheContact <= ContactWindow;

    /// <summary>La borra "Empezar de Nuevo", igual que el resto del progreso
    /// que sobrevive a morir.</summary>

    // ------------------------------------------------- guardado de partidas
    //
    // Este estado es privado a proposito y asi tiene que seguir: nadie de
    // afuera deberia poder manosearlo. Lo unico que se abre es una puerta
    // chica para el guardado (ver `SaveSlots`), que necesita sacarlo entero y
    // volverlo a poner entero.

    public static int ExportStep()
    {
        return (int)step;
    }

    public static void ImportStep(int value)
    {
        step = (Step)Mathf.Clamp(value, 0, (int)Step.Earned);
    }

    public static void ResetAll()
    {
        step = Step.Nothing;
        lastAvalancheContact = -999f;
    }
}
