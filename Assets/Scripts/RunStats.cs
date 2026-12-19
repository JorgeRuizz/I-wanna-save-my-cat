using UnityEngine;

/// <summary>
/// Causa de muerte para la pantalla de Game Over, y una foto de "cuántas
/// rondas se sobrevivieron EN ESE INTENTO" tomada justo al morir — eso sí
/// tiene sentido como snapshot, porque después de morir uno puede reintentar
/// desde un checkpoint distinto y el número de rondas de ese intento
/// cambiaría si se lo siguiera leyendo en vivo.
///
/// El resto de lo que se ve en esa pantalla (monedas ACTUALES, enemigos
/// eliminados, tiempo de partida, ronda máxima) ya vive en otro lado como
/// contador GLOBAL de toda la partida (`Currency`, `PlayerProgress`,
/// `LevelTimer`) y se lee en vivo directo de ahí — no hace falta sacarle
/// una foto acá, porque nunca se resetean solos con la muerte (antes esto
/// SÍ pasaba: `GoblinsKilled`/el cronómetro de acá se reseteaban en cada
/// respawn, que era justo el bug reportado de "no se acumulan").
/// </summary>
public static class RunStats
{
    // Lo llena EnergyCenterGuard justo antes de matar al jugador por la
    // destrucción de un centro, para que PlayerDeathHandler sepa que la causa
    // real fue esa (y no daño directo). Se lee y se limpia al morir.
    public static Sprite PendingDeathCauseSprite;

    /// <summary>True cuando lo que terminó la partida fue que REVENTARON UN
    /// CENTRO DE ENERGÍA, no un golpe al jugador.
    ///
    /// Hace falta como dato aparte porque el ícono no alcanza para contarlo: lo
    /// que se guarda ahí es el sprite de lo que destruyó al Centro (un goblin,
    /// pongamos), así que la pantalla de Game Over mostraba un goblin y el
    /// jugador leía "me mató ese goblin" cuando en realidad estaba en la otra
    /// punta del mapa y lo que pasó fue que le tiraron el Centro. Era la muerte
    /// más confusa del juego y la única que no se podía deducir mirando.</summary>
    public static bool LastDeathWasEnergyCenter;

    /// <summary>El sprite del CENTRO que reventaron, cuando la partida terminó
    /// por eso.
    ///
    /// Va aparte de `LastDeathCauseSprite` porque son dos papeles distintos en
    /// la misma frase: uno es quien pegó y el otro es quien cayó. El resumen de
    /// la partida los dibuja juntos, en ese orden, y de ahí sale la lectura
    /// "este goblin tiró este Centro" sin una sola palabra.</summary>
    public static Sprite LastDeathEnergyCenterSprite;

    // La marca de "murió por un Centro" se arma ANTES de matar al jugador y se
    // consume al armar el resumen. Tiene que ser pendiente-y-consumida, no un
    // booleano que se prende y queda prendido: si no, una muerte por Centro
    // dejaba marcadas como "por Centro" a todas las muertes posteriores de esa
    // partida, que después de "Comprar Ronda" son muchas.
    private static bool pendingEnergyCenterDeath;
    private static Sprite pendingEnergyCenterSprite;

    /// <summary>La llama `EnergyCenterGuard` justo antes de matar al jugador
    /// porque le tiraron un Centro.</summary>
    public static void MarkEnergyCenterDeath(Sprite centerSprite)
    {
        pendingEnergyCenterDeath = true;
        pendingEnergyCenterSprite = centerSprite;
    }

    /// <summary>Con qué nombre quedó registrado el último golpe (ver
    /// `Health.LastDamageSourceName`). Un ícono dice QUÉ te pegó; el nombre
    /// dice qué fue cuando el ícono no existe o no se entiende.</summary>
    public static string LastDeathCauseName;

    public static Sprite LastDeathCauseSprite;
    public static int RoundsSurvivedAtDeath;

    // ====================== COMO ESTABA, NO SOLO QUE LO MATO ======================
    //
    // El Gato ya comentaba QUE te mato (ver `DeathCause`). Estas dos cuentan
    // COMO estabas cuando pasó, que es de lo que salen los consejos: con la
    // lengua suelta por una maldicion, o con la tension alta por andar lejos
    // del Centro.
    //
    // SE CONGELAN EN EL MOMENTO DE LA MUERTE y no se preguntan despues. La
    // maldicion se levanta sola a los pocos segundos y para cuando el Gato
    // habla ya no esta; la tension sobrevive a la muerte (ver `LassoBond`),
    // pero igual puede haber bajado mientras corre la cinematica. Preguntar
    // tarde daria la respuesta de otro momento.

    /// <summary>Si murió con la maldicion de la Lengua Desatada encima.
    ///
    /// SE GUARDA APARTE de `LastDeathCurse` aunque sea una maldicion mas,
    /// porque tiene prioridad: con el estallido del 100% de tension pueden
    /// estar todas activas a la vez (ver `RiftCurse.ArmEverything`), y si la
    /// lengua suelta es una de ellas, es de la que el Gato habla.</summary>
    public static bool LastDeathWithLooseTongue;

    /// <summary>Si murió con alguna maldicion encima, y cual era la
    /// principal.</summary>
    public static bool LastDeathHadCurse;
    public static RiftCurseKind LastDeathCurse;

    /// <summary>Cuanta tension tenia al morir, de 0 a 1.</summary>
    public static float LastDeathTension;

    public static void CaptureDeathSnapshot(Sprite causeSprite, int roundsSurvived, string causeName = null)
    {
        LastDeathCauseSprite = causeSprite;
        LastDeathCauseName = causeName;
        RoundsSurvivedAtDeath = roundsSurvived;

        // ====================== Y LA CUENTA DE TODA LA PARTIDA ======================
        //
        // Aca y no en quien llama: esta funcion es por donde pasa toda
        // muerte del mago (es lo que congela el resumen de game over), asi
        // que una muerte que se cuente de otro modo tambien queda contada.
        //
        // Vive en `PlayerProgress` porque tiene que sobrevivir al propio
        // reinicio de `RunStats` y entrar al guardado (ver
        // `PlayerProgress.Deaths`).
        PlayerProgress.Deaths++;

        LastDeathWasEnergyCenter = pendingEnergyCenterDeath;
        LastDeathEnergyCenterSprite = pendingEnergyCenterSprite;

        LastDeathWithLooseTongue =
            RiftCurse.IsActiveKind(RiftCurseKind.LenguaDesatada);
        LastDeathHadCurse = RiftCurse.Current == RiftCurse.Phase.Active;
        LastDeathCurse = RiftCurse.Kind;
        LastDeathTension = LassoBond.Tension;

        pendingEnergyCenterDeath = false;
        pendingEnergyCenterSprite = null;
    }

    public static void ResetAll()
    {
        PendingDeathCauseSprite = null;
        LastDeathWasEnergyCenter = false;
        LastDeathEnergyCenterSprite = null;
        LastDeathCauseName = null;
        LastDeathWithLooseTongue = false;
        LastDeathHadCurse = false;
        LastDeathTension = 0f;
        LastDeathCauseSprite = null;
        pendingEnergyCenterDeath = false;
        pendingEnergyCenterSprite = null;
        RoundsSurvivedAtDeath = 0;
    }
}
