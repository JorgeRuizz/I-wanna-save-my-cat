/// <summary>
/// El interruptor que dice si el jugador puede enviar entradas al gameplay.
///
/// EXISTE POR EL MINIJUEGO DEL LIBRO, que es el primer estado del juego en el
/// que el jugador sigue jugando pero NO está manejando al mago. Hasta ahora,
/// todo lo que le sacaba el control también paraba el mundo: el panel de
/// pausa, la pantalla de partidas, el cartel de dificultad, la mesa de los
/// Dados. Por eso los lectores de teclas del juego preguntaban
/// `Time.timeScale <= 0f` y con eso alcanzaba.
///
/// El libro rompe esa suposición: no pausa a propósito —la ronda sigue, los
/// goblins siguen pegando— y aun así WASD tiene que mover la bola y NO al
/// mago. Sin un interruptor aparte, las dos cosas se movían juntas.
///
/// ES UN BOOLEANO Y NO UNA LISTA DE COMPONENTES APAGADOS, y la diferencia
/// importa. Apagar los `MonoBehaviour` del jugador parece más directo y rompe
/// cosas que no se ven: un componente apagado no puede arrancar corrutinas, y
/// la muerte del jugador arranca una (ver
/// `PlayerDeathHandler.ShockDeathRoutine`). Un jugador "bloqueado" al que
/// matan mientras tanto tiene que poder morirse bien.
///
/// También se activa mientras `SaveSlotPanel` captura el nombre de una ranura,
/// para reservar todas las teclas al campo de texto.
///
/// POR ESO BLOQUEA LA ENTRADA Y NADA MÁS. La vida, el daño, el veneno, las
/// quemaduras, la muerte, los enemigos y las rondas siguen corriendo
/// exactamente igual. El jugador queda quieto y expuesto — que es justo el
/// precio de ponerse a jugar con un libro en medio de una pelea.
///
/// CÓMO SE USA, para quien agregue una habilidad nueva: cualquier lectura de
/// tecla o de clic que SEA UNA ACCIÓN DEL MAGO se envuelve en
/// `PlayerInputLock.Allows`. Lo que no es del mago —cerrar una ventana, el
/// menú de pausa, la bola del minijuego— no lo consulta.
/// </summary>
public static class PlayerInputLock
{
    /// <summary>Cuántas cosas pidieron el bloqueo. Se cuenta en vez de
    /// guardar un bool porque mañana puede haber dos: si el libro bloquea y
    /// algo más también, el primero que suelte no puede devolverle el control
    /// al jugador mientras el otro todavía lo tenga tomado.</summary>
    private static int holds;

    /// <summary>True si el jugador no puede enviar entradas al gameplay.</summary>
    public static bool IsLocked => holds > 0 || SaveSlotPanel.IsNamingRun;

    /// <summary>Bloqueos activos de interfaces. Un panel contextual puede
    /// cerrar su propia vista si otra interfaz toma el control después.</summary>
    public static int HoldCount => holds;

    /// <summary>True si el mago sí acepta entradas. Es la forma en que se lee
    /// desde un `if`, que queda más claro que negar. También es falso mientras
    /// se escribe el nombre de una ranura.</summary>
    public static bool Allows => holds <= 0 && !SaveSlotPanel.IsNamingRun;

    public static void Acquire()
    {
        holds++;
    }

    public static void Release()
    {
        holds--;
        if (holds < 0) holds = 0;
    }

    // ====================== Y UN BLOQUEO QUE SOLO QUITA LAS PIERNAS ======================
    //
    // Pedido (L2-22): el fuego mágico del Esqueleto deja al mago clavado en el
    // piso, y "no bloquear más controles que los necesarios para no moverse.
    // Si el diseño existente permite apuntar/atacar mientras está
    // inmovilizado, conservarlo".
    //
    // `holds` no servía para eso: bloquea TODO, que es lo correcto para la
    // electrocución y para el libro —ahí el mago directamente no es de quien
    // lo juega— pero acá el mago sigue siendo suyo, solo que atrapado. Tiene
    // que poder apuntar y disparar; es lo único que le queda.
    //
    // ES UN SEGUNDO CONTADOR Y NO UN BOOLEANO, por la misma razón que el
    // primero: si mañana hay dos cosas que lo clavan a la vez, la primera en
    // soltar no puede devolverle las piernas mientras la otra lo tenga.
    //
    // VIVE ACA Y NO EN EL JUGADOR para que haya UN solo lugar donde se
    // pregunta "¿puede hacer esto?". Un permiso de movimiento colgando del
    // `PlayerController` sería un segundo dueño de lo mismo, y el primero que
    // se olvide de consultarlo deja un bug que no se ve hasta que pasa.
    private static int movementHolds;

    /// <summary>True si el mago puede caminar. Es más estricto que `Allows`:
    /// lo que bloquea TODO también bloquea las piernas.</summary>
    public static bool AllowsMovement => Allows && movementHolds <= 0;

    public static void AcquireMovement()
    {
        movementHolds++;
    }

    public static void ReleaseMovement()
    {
        movementHolds--;
        if (movementHolds < 0) movementHolds = 0;
    }

    /// <summary>Suelta todos los bloqueos de golpe. Red de seguridad para un
    /// cambio de escena: un bloqueo que sobrevive a una recarga deja al
    /// jugador sin poder moverse para siempre, y eso no se arregla solo.</summary>
    public static void ReleaseAll()
    {
        holds = 0;
        movementHolds = 0;
    }
}
