using System.Collections.Generic;
using UnityEngine;

public enum RiftCurseKind
{
    CamaraInvertida = 0,
    ControlesInvertidos = 1,
    SinMejoras = 2,
    PasoBorracho = 3,
    Empequenecido = 4,
    LavaCreciente = 5,
    FantasmasLadrones = 6,

    /// <summary>Se le suelta la lengua: dice frases de palabras tapadas y
    /// cada una le cuesta salud (ver `LooseTongueCurse`).</summary>
    LenguaDesatada = 7,

    /// <summary>Lo deja siendo su propia silueta: puede todo, pero pega menos
    /// (ver `ShadowFormCurse`).</summary>
    SombraPropia = 8,

    /// <summary>Camino condenado: deja huellas de magia oscura en las losetas
    /// que pisa, y volver sobre ellas cuesta vida (ver `OrpheusTrailCurse`).
    /// "La primera vez que miraste atras, algo aprendio el camino."</summary>
    Orfeo = 9,

    /// <summary>Oro encadenado: las monedas del piso quedan selladas en
    /// cristales y hay que romperlos a dagazos (ver `MidasSealCurse`).
    /// "Hasta la ultima migaja brillaba. Y el rey se fue a dormir con
    /// hambre."</summary>
    Midas = 10,

    /// <summary>Pulso delator: cada cuatro segundos el cuerpo lo delata con
    /// una onda que los enemigos oyen (ver `TellTaleHeartCurse`).
    /// "Lo enterraste bajo siete piedras. Ahora toda la torre escucha sus
    /// latidos."</summary>
    Delator = 11,
}

/// <summary>
/// Las maldiciones de las Grietas: el proyectil morado te marca, y la marca se
/// cobra MÁS TARDE.
///
/// LA IDEA, Y POR QUÉ NO PEGA EN EL MOMENTO. Un ataque que te castiga al
/// impactar es un ataque más; lo que hace distinta a una maldición es la
/// espera. Entre que te marcan y que se cobra pasan entre diez y veinticinco
/// segundos, así que el jugador juega ese rato sabiendo que algo le va a
/// pasar y sin saber cuándo. Esa incomodidad es el ataque.
///
/// Y SE COBRA CUANDO HAY GENTE ALREDEDOR, que es la otra mitad. Una maldición
/// que cae con el piso vacío no es nada: se espera caminando hasta que pase.
/// Por eso, llegado el momento, prefiere un instante con enemigos cerca — pero
/// con un tope (ver `MaxWaitForCompany`), porque si no un jugador prolijo que
/// limpia el piso entero no la sufriría nunca, y una amenaza que se puede
/// evitar siendo bueno no amenaza a nadie.
///
/// UNA SOLA PEGANDO A LA VEZ, PERO LAS MARCAS HACEN COLA. Apilar "controles
/// al revés" con "cámara al revés" y "paso borracho" ENCIMA no es más
/// difícil: es imposible, y lo imposible se lee como un juego roto. Así que
/// nunca hay dos maldiciones puestas al mismo tiempo.
///
/// Lo que sí se acumula es la MARCA, que es otra cosa. Pedido: "si 2 grietas
/// te marcan o 1 grieta 2 veces habrá 2 maldiciones listas para atacar al
/// player (...) está bien tener varias en espera para ser activadas".
///
/// Antes el segundo impacto no armaba nada y se perdía: con una maldición en
/// curso, las otras Grietas del piso ni siquiera disparaban. Ahora la marca
/// se forma en la cola (ver `waiting`) y se cobra cuando la anterior termina
/// y pasa el descanso. O sea que meterse entre tres Grietas sale caro un
/// buen rato, que es lo que tiene que pasar, sin que el mando se vuelva
/// ilegible en ningún momento.
///
/// NINGUNA MATA POR SÍ SOLA, y esto es una regla dura, no una intención. Lo
/// que hacen todas es cambiar cómo se juega un rato; ninguna te quita vida,
/// ninguna te deja sin salida, ninguna puede dejarte en un estado del que no
/// se vuelve. Las dos que tocan el mundo —la lava y los fantasmas— jamás
/// trabajan sobre la casilla donde estás parado (ver `LavaCurse` y
/// `GhostTileThief`), que es la única forma de garantizar que nunca te maten
/// con algo que apareció debajo tuyo.
///
/// CÓMO LA CONSULTAN LOS DEMÁS. Esta clase guarda el estado y nada más; cada
/// sistema afectado le hace UNA pregunta en el lugar donde ya hacía su
/// trabajo: `PlayerController` por el movimiento, `CameraFollow` por el
/// encuadre. Ninguno sabe que existen siete maldiciones, solo la suya.
/// </summary>
/// <summary>De dónde salió una maldición. Cambia el cartel, nada más — ver
/// `RiftCurse.Arm(RiftCurseOrigin)`.</summary>
public enum RiftCurseOrigin
{
    /// <summary>La marcó una Grieta, que es como existían al principio.</summary>
    Grieta,

    /// <summary>La soltó la tensión de haberse alejado del Centro con el
    /// Lazo Eléctrico puesto.</summary>
    LazoRoto,
}

public static class RiftCurse
{
    public enum Phase { None, Armed, Telegraph, Active }

    // ================================================================ tiempos

    /// <summary>Entre que te marca y que se cobra. El rango es amplio a
    /// propósito: si fuera fijo, a la tercera vez el jugador contaría los
    /// segundos y la espera dejaría de incomodar.</summary>
    private const float MinArmedSeconds = 10f;
    private const float MaxArmedSeconds = 25f;

    /// <summary>Cuánto más está dispuesta a esperar a que haya enemigos cerca
    /// una vez cumplido el plazo. Pasado esto se cobra igual.</summary>
    private const float MaxWaitForCompany = 12f;

    /// <summary>Radio en el que se considera que hay compañía.</summary>
    private const float CompanyRadius = 8f;

    /// <summary>El aviso visual antes de que pegue. Segundo y medio es lo que
    /// tarda en leerse un cambio alrededor del propio cuerpo sin que haya que
    /// explicarlo.</summary>
    private const float TelegraphSeconds = 1.5f;

    /// <summary>Descanso obligatorio después de que una se va. Sin esto, dos
    /// Grietas vivas podrían encadenar maldiciones sin aire en el medio.</summary>
    private const float CooldownSeconds = 30f;

    private static readonly Color Purple = new Color(0.72f, 0.38f, 1f);

    // ================================================================= estado

    public static Phase Current { get; private set; }

    // ====================== Y A VECES CAEN TODAS JUNTAS ======================
    //
    // El sistema nacio para UNA maldicion a la vez: `Kind` guardaba cual, y
    // los once lugares que la consultaban comparaban contra ella. Eso
    // alcanzaba mientras la unica fuente eran las Grietas.
    //
    // La tension del Lazo necesita otra cosa: al llegar al tope, el jugador
    // revienta en TODAS a la vez (ver `LassoBond`). Es el castigo por haber
    // ignorado la barra hasta el final, y tiene que sentirse distinto de una
    // maldicion normal — no mas larga, sino todas encima.
    //
    // Los once chequeos pasan ahora por `IsActiveKind`, asi que agregar un
    // conjunto extra fue cambiar una pregunta en un solo lugar en vez de
    // once condiciones repartidas.
    private static readonly System.Collections.Generic.HashSet<RiftCurseKind> alsoActive =
        new System.Collections.Generic.HashSet<RiftCurseKind>();

    /// <summary>Si esta maldicion esta pegando ahora, sea la principal o una
    /// de las del estallido.</summary>
    public static bool IsActiveKind(RiftCurseKind kind)
    {
        if (Current != Phase.Active) return false;

        return Kind == kind || alsoActive.Contains(kind);
    }

    /// <summary>Cuantas estan pegando a la vez. Lo usa el simulador.</summary>
    public static int ActiveCount =>
        Current != Phase.Active ? 0 : 1 + alsoActive.Count;

    /// <summary>El estallido: todas las que este piso puede usar, de una.
    ///
    /// La PRINCIPAL se sortea igual que siempre y conserva todo su
    /// tratamiento (la que guarda y restaura stats necesita ser la
    /// principal); las demas se suman al conjunto. Terminan todas juntas,
    /// porque comparten la misma fase.</summary>
    public static bool ArmEverything()
    {
        // EL ESTALLIDO NO HACE COLA. Lo que lo hace distinto de una marca
        // normal es que caigan todas juntas; puesto en la fila seria una
        // maldicion mas, con la diferencia de que al llegarle el turno
        // reventaria sin que el jugador recuerde por que. Con el camino
        // ocupado, la tension del Lazo cae al `Arm` suelto (ver `LassoBond`),
        // que si hace cola.
        if (Current != Phase.None || cooldownTimer > 0f) return false;

        if (!Arm(RiftCurseOrigin.LazoRoto)) return false;

        alsoActive.Clear();

        System.Collections.Generic.List<RiftCurseKind> possible = Available();
        for (int i = 0; i < possible.Count; i++)
        {
            if (possible[i] != Kind) alsoActive.Add(possible[i]);
        }

        return true;
    }
    public static RiftCurseKind Kind { get; private set; }

    // ====================== LAS MARCAS QUE ESPERAN TURNO ======================
    //
    // Cada una guarda QUE maldicion va a ser y DE DONDE salio. Las dos cosas
    // se deciden al marcar y no al cobrar, por dos motivos distintos:
    //
    //   - la maldicion, para poder elegir una que no se repita con las que ya
    //     estan en la fila (ver `PickKind`): tres marcas seguidas de "camara
    //     invertida" se leen como un error, no como castigo;
    //   - el origen, porque el cartel de una marca del Lazo dice otra cosa que
    //     el de una marca de Grieta, y para cuando salga de la cola puede no
    //     haber ni Grietas ni tension con que adivinarlo.
    private struct PendingMark
    {
        public RiftCurseKind kind;
        public RiftCurseOrigin origin;
    }

    private static readonly List<PendingMark> waiting = new List<PendingMark>();

    /// <summary>Cuantas marcas pueden estar esperando ADEMAS de la que ya esta
    /// en curso.
    ///
    /// ====================== POR QUE HAY UN TOPE ======================
    ///
    /// Porque la cola no se vacia rapido: entre que una marca se cobra y la
    /// siguiente empieza a contar hay la maldicion entera mas el descanso de
    /// 30 segundos. Sin tope, un mal rato entre cuatro Grietas deja al
    /// jugador con una fila de maldiciones que lo acompania varios minutos
    /// —incluso despues de haber limpiado el piso—, y un castigo que sigue
    /// cobrandose cuando el error ya se corrigio deja de ser un castigo.
    ///
    /// DOS, y el numero esta medido, no elegido: ver
    /// `Tools/sim_maldiciones_en_cola.py`. La vara es cuanto tarda el jugador
    /// en quedar limpio despues de irse de la zona de Grietas, y el limite
    /// que se le puso son DOS maldiciones enteras del peor caso (25 de marca
    /// + 1.5 de aviso + 90 de duracion + 30 de descanso, o sea 293 segundos):
    /// arrastrar mas que eso cuando el error ya se corrigio deja de ser un
    /// castigo. Medido sobre tres minutos entre cuatro Grietas:
    ///
    ///     sin cola   se cobran 2.5 maldiciones, y la deuda dura 18s
    ///     con 1      3.5 maldiciones, deuda peor de 173s
    ///     con 2      4.5 maldiciones, deuda peor de 240s   &lt;-- entra
    ///     con 3      5.5 maldiciones, deuda peor de 374s   &lt;-- se pasa
    ///     sin tope   15 maldiciones, y la deuda no termina nunca
    ///
    /// Con dos esperando ya se cumple el pedido con margen: la del medio mas
    /// las dos de la cola son tres maldiciones por cobrar, y lo que se pidio
    /// eran dos.</summary>
    public const int MaxWaitingMarks = 2;

    /// <summary>Cuantas marcas hay esperando turno (sin contar la que ya esta
    /// marcada o pegando). Lo miran la carta y el simulador.</summary>
    public static int WaitingCount => waiting.Count;

    /// <summary>Si entra una marca mas.
    ///
    /// La pregunta la hace la Grieta ANTES de disparar (ver
    /// `SpawnPointObjective.UpdateCurseShot`). Antes ahi se preguntaba si
    /// habia alguna maldicion en curso, y esa era la razon de fondo de que
    /// las marcas no se acumularan: con una puesta, las demas Grietas del
    /// piso no gastaban ni el tiro.</summary>
    public static bool HasRoomForMark
    {
        get
        {
            if (TutorialLevel.IsActive) return false;
            if (Current == Phase.None && cooldownTimer <= 0f) return true;

            return waiting.Count < MaxWaitingMarks;
        }
    }

    private static float phaseTimer;
    private static float companyWaited;
    private static float cooldownTimer;

    private static Runner runner;

    /// <summary>Lo que había en `PlayerProgress` antes de borrarlo, para
    /// `SinMejoras`. Ver `SuppressStats`.</summary>
    private static StaticFieldDump statsBackup;

    // ============================================================== preguntas

    /// <summary>Lo que el jugador pidió, después de que la maldición opine.
    /// Lo llama `PlayerController` donde lee el teclado.</summary>
    public static Vector2 TransformInput(Vector2 raw)
    {
        if (Current != Phase.Active) return raw;

        if (IsActiveKind(RiftCurseKind.ControlesInvertidos)) return -raw;

        if (IsActiveKind(RiftCurseKind.PasoBorracho))
        {
            // NO ES AZAR CUADRO A CUADRO, ES UN BANDAZO LENTO. Un ruido por
            // cuadro se siente como un mando roto y además se promedia solo:
            // el jugador termina yendo derecho. Una desviación que va y viene
            // despacio (dos senos de períodos distintos, para que no se note
            // el ritmo) obliga a corregir de verdad, que es lo que hace alguien
            // mareado.
            float wobble = Mathf.Sin(Time.time * 1.7f) * 32f + Mathf.Sin(Time.time * 0.63f) * 24f;
            return Rotate(raw, wobble);
        }

        return raw;
    }

    /// <summary>True si la cámara tiene que mirar el mundo al revés.</summary>
    public static bool CameraFlipped => IsActiveKind(RiftCurseKind.CamaraInvertida);

    /// <summary>Cuánto se le multiplica la velocidad al jugador y a la
    /// Sombra.</summary>
    public static float SpeedMultiplier =>
        IsActiveKind(RiftCurseKind.Empequenecido) ? 0.62f : 1f;

    /// <summary>Cuánto se le multiplica el tamaño.</summary>
    public static float SizeMultiplier =>
        IsActiveKind(RiftCurseKind.Empequenecido) ? 0.6f : 1f;

    /// <summary>El respaldo de las mejoras mientras `SinMejoras` está activa, o
    /// null. Lo mira el GUARDADO: sin esto, salvar la partida con la maldición
    /// encima grababa las mejoras en cero y el jugador perdía para siempre todo
    /// lo que había comprado. Es el único daño permanente que una maldición
    /// podría llegar a hacer, y por eso está tapado acá y no en la buena
    /// voluntad de quien llame a guardar.</summary>
    public static StaticFieldDump StatsBackupForSave => statsBackup;

    // ================================================================= la marca

    /// <summary>La Grieta acertó: queda marcado. Devuelve false si no había
    /// lugar para una maldición nueva (ya hay una, o está el descanso), que es
    /// lo que usa el proyectil para no cantar una alerta que no va a pasar.</summary>
    public static bool Arm()
    {
        return Arm(RiftCurseOrigin.Grieta);
    }

    /// <summary>La misma maldición, contada de otra manera.
    ///
    /// ====================== UN SISTEMA, DOS CAUSAS ======================
    ///
    /// Las maldiciones las inventó la Grieta, pero ahora también las dispara
    /// la tensión del Lazo Eléctrico cuando el jugador se aleja demasiado de
    /// su Centro (ver `LassoBond`). Son EXACTAMENTE las mismas: los mismos
    /// efectos, los mismos tiempos, el mismo final.
    ///
    /// Lo único que cambia es el cartel, y tiene que cambiar: "LA GRIETA TE
    /// MARCÓ" sería mentira si el jugador está lejos de su Centro con todas
    /// las Grietas tranquilas, y lo mandaría a buscar un culpable que no
    /// existe. El cartel es lo que le dice qué dejar de hacer.
    ///
    /// Por eso es un parámetro y no una copia del sistema entero: duplicarlo
    /// habría sido mantener dos juegos de maldiciones que se tienen que
    /// comportar igual.</summary>
    public static bool Arm(RiftCurseOrigin origin)
    {
        // ====================== EN EL TUTORIAL NO HAY MALDICIONES ======================
        //
        // El tutorial ensenia a moverse, a disparar y a cuidar el Centro. Una
        // maldicion ahi no es dificultad: es un sistema entero que nadie
        // explico cayendole encima a alguien que todavia no sabe cual es el
        // boton de atacar — y encima con los controles invertidos o la camara
        // al reves, que vuelve ilegible lo poco que ya habia aprendido.
        //
        // SE CORTA EN LA UNICA PUERTA. Las maldiciones entran por aca vengan
        // de la Grieta o de la tension del Lazo (ver `RiftCurseOrigin`), asi
        // que un solo `return` las apaga a todas y no hay que acordarse de
        // repetirlo en cada fuente nueva.
        if (TutorialLevel.IsActive) return false;

        // Con el camino libre, la marca empieza a contar ya mismo.
        if (Current == Phase.None && cooldownTimer <= 0f) return BeginMark(origin);

        // Y si no, se forma en la cola en vez de perderse.
        return Enqueue(origin);
    }

    /// <summary>Esta marca empieza a contar AHORA.</summary>
    private static bool BeginMark(RiftCurseOrigin origin)
    {
        RiftCurseKind kind;
        if (!PickKind(out kind)) return false;

        return BeginMark(kind, origin, fromQueue: false);
    }

    private static bool BeginMark(RiftCurseKind kind, RiftCurseOrigin origin, bool fromQueue)
    {
        Kind = kind;
        Current = Phase.Armed;

        // ====================== CON EL ESPEJO ROTO NO TE MARCA ======================
        //
        // La espera de 10 a 25 segundos entre la marca y el cobro desaparece
        // casi entera (ver `ShatteredMirrorRage`). No es solo para acelerar:
        // es lo que hace que la Grieta deje de jugar con vos y te cobre en el
        // momento, que es lo que corresponde cuando tiene una herida abierta
        // de la que alimentarse.
        phaseTimer = ShatteredMirrorRage.ArmedWait(MinArmedSeconds, MaxArmedSeconds);

        companyWaited = 0f;

        EnsureRunner();
        Announce(origin, fromQueue);

        return true;
    }

    /// <summary>Esta marca se pone al final de la fila.</summary>
    private static bool Enqueue(RiftCurseOrigin origin)
    {
        if (waiting.Count >= MaxWaitingMarks) return false;

        RiftCurseKind kind;
        if (!PickKind(out kind)) return false;

        waiting.Add(new PendingMark { kind = kind, origin = origin });

        // El reloj tiene que estar corriendo aunque no haya nada puesto: es el
        // que va a sacar esta marca de la cola cuando se libere el camino.
        EnsureRunner();

        AbilityUnlockBanner.Alert(
            "OTRA MARCA ENCIMA",
            waiting.Count == 1
                ? "Esta espera su turno. Primero se cobra la anterior."
                : GameLanguage.IsEnglish ? $"{waiting.Count} marks are waiting. They come due one at a time."
                    : $"Ya son {waiting.Count} esperando turno. Se cobran de a una.");

        CurseStatusWindow.SetWaiting(waiting.Count);

        return true;
    }

    /// <summary>Saca la primera de la fila y la pone a contar. La llama el
    /// reloj cuando no hay nada puesto y el descanso ya pasó.</summary>
    private static void PromoteWaiting()
    {
        PendingMark next = waiting[0];
        waiting.RemoveAt(0);

        BeginMark(next.kind, next.origin, fromQueue: true);
        CurseStatusWindow.SetWaiting(waiting.Count);
    }

    /// <summary>Qué maldición le toca a esta marca.
    ///
    /// NO SE REPITE CON LAS QUE YA ESTAN EN JUEGO mientras haya con qué: ni
    /// con la que está puesta ni con las que esperan turno. Dos marcas
    /// seguidas de lo mismo no se leen como "me marcaron dos veces" sino como
    /// que la primera no se fue, y encima se desperdicia la mitad del
    /// catálogo. Si ya se usaron todas las del piso, se sortea entre todas:
    /// repetir es mejor que no cobrar nada.</summary>
    private static bool PickKind(out RiftCurseKind kind)
    {
        kind = RiftCurseKind.CamaraInvertida;

        List<RiftCurseKind> possible = Available();
        if (possible.Count == 0) return false;

        List<RiftCurseKind> fresh = new List<RiftCurseKind>();
        for (int i = 0; i < possible.Count; i++)
        {
            if (Current != Phase.None && possible[i] == Kind) continue;
            if (IsWaiting(possible[i])) continue;

            fresh.Add(possible[i]);
        }

        List<RiftCurseKind> pool = fresh.Count > 0 ? fresh : possible;
        kind = pool[Random.Range(0, pool.Count)];

        return true;
    }

    private static bool IsWaiting(RiftCurseKind kind)
    {
        for (int i = 0; i < waiting.Count; i++)
        {
            if (waiting[i].kind == kind) return true;
        }

        return false;
    }

    /// <summary>El cartel de la marca.
    ///
    /// NO DICE CUÁL ES, a propósito: si dijera "se te van a invertir los
    /// controles", el jugador se prepara y la espera deja de pesar. Lo que
    /// tiene que saber es que algo quedó pendiente.</summary>
    private static void Announce(RiftCurseOrigin origin, bool fromQueue)
    {
        if (fromQueue)
        {
            AbilityUnlockBanner.Alert(
                "TE TOCA LA SIGUIENTE",
                waiting.Count > 0
                    ? (GameLanguage.IsEnglish ? $"The pending mark starts now. {waiting.Count} remain."
                        : $"Lo que dejaste pendiente empieza a contar. Faltan {waiting.Count}.")
                    : "Lo que dejaste pendiente empieza a contar. Es la última.");
            return;
        }

        if (origin == RiftCurseOrigin.LazoRoto)
        {
            AbilityUnlockBanner.Alert(
                "TU LAZO SE ESTIRÓ DEMASIADO",
                "Lejos de tu Centro, tu energía se desordena. Vuelve con él.");
            return;
        }

        AbilityUnlockBanner.Alert(
            "LA GRIETA TE MARCÓ",
            "Algo tuyo quedó del otro lado. Lo van a pedir cuando quieran.");
    }

    /// <summary>Qué maldiciones puede usar ESTE piso. Las dos que tocan el
    /// mundo no existen donde no hay con qué: sin huecos no hay nada que la
    /// lava pueda bordear ni nada en lo que un fantasma pueda convertir una
    /// baldosa. Una maldición que se anuncia y no hace nada es peor que no
    /// tenerla.</summary>
    internal static List<RiftCurseKind> Available()
    {
        List<RiftCurseKind> list = new List<RiftCurseKind>
        {
            RiftCurseKind.CamaraInvertida,
            RiftCurseKind.ControlesInvertidos,
            RiftCurseKind.SinMejoras,
            RiftCurseKind.PasoBorracho,
            RiftCurseKind.Empequenecido,
            RiftCurseKind.LenguaDesatada,
            RiftCurseKind.SombraPropia,

            // ====================== LAS TRES NUEVAS ======================
            //
            // ESTA LISTA ES LA QUE MANDA, no el enum: una maldicion que exista
            // como valor pero no figure aca no se sortea nunca, y el defecto
            // seria mudo — el dibujo estaria, la inscripcion estaria, el
            // efecto estaria, y el jugador no la veria jamas.
            //
            // Las tres andan en cualquier sala: Orfeo solo necesita suelo,
            // Midas monedas (y sin monedas no hace nada, que es un resultado
            // valido y no un error) y el Delator enemigos. Por eso entran
            // derecho y no detras de un `CanRun()` como la lava y los
            // fantasmas, que SI necesitan que el nivel tenga algo concreto.
            RiftCurseKind.Orfeo,
            RiftCurseKind.Midas,
            RiftCurseKind.Delator,
        };

        if (LavaCurse.CanRun()) list.Add(RiftCurseKind.LavaCreciente);
        if (GhostTileThief.CanRun()) list.Add(RiftCurseKind.FantasmasLadrones);

        return list;
    }

    /// <summary>Corta todo y deja el mundo como estaba. La llaman la muerte del
    /// jugador y el cambio de piso: una maldición que sobrevive a cualquiera de
    /// las dos cosas es un estado imposible esperando a pasar.</summary>
    public static void EndNow()
    {
        if (Current == Phase.Active) Deactivate(false);

        Current = Phase.None;
        ClearBurst();
        phaseTimer = 0f;
        companyWaited = 0f;

        // LA FILA SE VA CON TODO LO DEMAS. Esto lo llaman la muerte y el
        // cambio de piso: una marca que sobrevive a cualquiera de las dos es
        // una deuda de otra partida cobrandose en esta.
        waiting.Clear();
        CurseStatusWindow.SetWaiting(0);
    }

    private static void ClearBurst()
    {
        alsoActive.Clear();
    }

    public static void ResetAll()
    {
        EndNow();

        // Empezar de cero SI suelta a todos: no queda ningun enemigo de la
        // partida anterior, y la lista estatica de `CursedEnemy` tiene que
        // quedar limpia para la siguiente.
        CursedEnemy.EndAll();
        cooldownTimer = 0f;
    }

    // ================================================================= el ciclo

    private static void Tick(float dt)
    {
        if (cooldownTimer > 0f) cooldownTimer -= dt;

        // El camino quedo libre y hay marcas esperando: le toca a la primera.
        // Va antes del `switch` para que el turno empiece en el mismo cuadro
        // en que se libera, y no uno despues.
        if (Current == Phase.None && cooldownTimer <= 0f && waiting.Count > 0)
        {
            PromoteWaiting();
        }

        switch (Current)
        {
            case Phase.Armed: TickArmed(dt); break;
            case Phase.Telegraph: TickTelegraph(dt); break;
            case Phase.Active: TickActive(dt); break;
        }
    }

    private static void TickArmed(float dt)
    {
        phaseTimer -= dt;
        if (phaseTimer > 0f) return;

        // Cumplido el plazo, espera compañía — pero no para siempre.
        if (!HasCompany() && companyWaited < MaxWaitForCompany)
        {
            companyWaited += dt;
            return;
        }

        // NO ARRANCA EN MEDIO DE OTRA COSA. Si hay cine, diálogo o el juego
        // está detenido, el aviso visual se perdería y la maldición caería sin
        // que nadie la haya visto venir — justo lo que no puede pasar.
        if (!IsPlayable()) return;

        Current = Phase.Telegraph;
        phaseTimer = TelegraphSeconds;
    }

    private static void TickTelegraph(float dt)
    {
        phaseTimer -= dt;

        Transform player = Player();
        if (player != null)
        {
            // Chispas moradas girando alrededor del jugador, cada vez más
            // seguido. Es el mismo morado del proyectil que lo marcó: lo que
            // vuelve es lo que te pegó.
            float urgency = 1f - Mathf.Clamp01(phaseTimer / TelegraphSeconds);
            if (!GamePaused && Random.value < 0.35f + urgency * 0.6f)
            {
                ArrowFx.Burst(player.position, 2, Purple, 0.1f, 0.4f, 0.9f);
            }
        }

        if (phaseTimer > 0f) return;

        Activate();
    }

    private static void TickActive(float dt)
    {
        phaseTimer -= dt;

        // La barra sale de ESTE reloj y no de uno propio: dos relojes para la
        // misma cuenta terminan desfasados, y el jugador veria la barra
        // vaciarse con la maldicion todavia puesta.
        CurseStatusWindow.SetRemaining(phaseTimer);

        if (IsActiveKind(RiftCurseKind.LavaCreciente)) LavaCurse.Tick(dt);
        if (IsActiveKind(RiftCurseKind.FantasmasLadrones)) GhostTileThief.Tick(dt);
        if (IsActiveKind(RiftCurseKind.LenguaDesatada)) LooseTongueCurse.Tick(dt);
        if (IsActiveKind(RiftCurseKind.Orfeo)) OrpheusTrailCurse.Tick(dt);
        if (IsActiveKind(RiftCurseKind.Midas)) MidasSealCurse.Tick(dt);
        if (IsActiveKind(RiftCurseKind.Delator)) TellTaleHeartCurse.Tick(dt);

        Transform player = Player();
        if (player != null && !GamePaused && Random.value < 0.25f)
        {
            // Mientras dura, el jugador gotea morado. Es el recordatorio de por
            // qué el mando se siente raro: sin esto, una maldición de control
            // se confunde con un bug.
            ArrowFx.Burst(player.position, 1, Purple, 0.08f, 0.35f, 0.5f);
        }

        if (phaseTimer <= 0f) Deactivate(true);
    }

    // =========================================================== prender/apagar

    // El precio compra un resultado inmediato. Una marca natural anunciada
    // conserva su turno, y la pausa de la mesa no consume duración.
    internal static float SecondsLeft => Current == Phase.Active ? phaseTimer : 0f;
    internal static bool PendingMarkExists => Current == Phase.Armed
        || Current == Phase.Telegraph || waiting.Count != 0;

    internal static bool ActivateFromWheel(RiftCurseKind drawn)
    {
        if (TutorialLevel.IsActive || PendingMarkExists || Player() == null
            || !Available().Contains(drawn)) return false;

        if (Current == Phase.Active) Deactivate(false);
        Kind = drawn;
        EnsureRunner();
        Activate();
        return true;
    }

    private static void Activate()
    {
        // Retira antes el préstamo para que SinMejoras no lo guarde como permanente.
        BlessingCard.EndNow();
        Current = Phase.Active;
        phaseTimer = RollDuration(Kind);

        switch (Kind)
        {
            case RiftCurseKind.SinMejoras: SuppressStats(); break;
            case RiftCurseKind.LavaCreciente: LavaCurse.Begin(); break;
            case RiftCurseKind.FantasmasLadrones: GhostTileThief.Begin(); break;
            case RiftCurseKind.LenguaDesatada: LooseTongueCurse.Begin(); break;
            case RiftCurseKind.SombraPropia: ShadowFormCurse.Begin(); break;
            case RiftCurseKind.Orfeo: OrpheusTrailCurse.Begin(); break;
            case RiftCurseKind.Midas: MidasSealCurse.Begin(); break;
            case RiftCurseKind.Delator: TellTaleHeartCurse.Begin(); break;
        }

        // ====================== LOS ENEMIGOS YA NO SE CONGELAN CON ESTO ======================
        //
        // Aca habia un `CursedEnemy.CurseEveryone(phaseTimer)`, y era el bug
        // de "los enemigos dejan de desplazarse pero siguen animados": la
        // maldicion le cae al JUGADOR, y de paso le suprimia el movimiento a
        // todos los enemigos de la sala por lo que durara. Un minuto entero,
        // en las largas.
        //
        // La idea original era que "lo que se desata en la sala le cae a todo
        // el que este adentro", y suena bien hasta que se juega: una
        // maldicion que ademas apaga a todos los enemigos no es un castigo,
        // es una tregua. Y peor, mezclaba dos cosas que tienen que ser
        // independientes — lo que te pasa a VOS, y lo que le pasa a UN enemigo
        // al que le pegaron con la bola de maldicion (ver
        // `RiftCurseProjectile`, que es quien duerme a uno solo y le pone el
        // "Zzz").
        //
        // Ahora cada enemigo maldito lleva su propio reloj y se suelta solo.
        // EL CARTEL DE ARRIBA SE FUE. Decia el mismo titulo que la carta y
        // la misma explicacion, cuatro segundos, y despues desaparecia
        // dejando la maldicion puesta medio minuto mas. Era el titulo dos
        // veces y el detalle una sola y fugaz.
        //
        // La carta dice las dos cosas y se queda mientras dure, que es lo
        // que se pidio al combinarlas.

        // Y la ventana que se queda MIENTRAS DURE, con su barra vaciandose
        // (ver `CurseStatusWindow`). El cartel de arriba se lee y se va; la
        // maldicion sigue puesta medio minuto mas, y sin nada en pantalla eso
        // se siente como que el juego se rompio.
        CurseStatusWindow.Show(Kind, phaseTimer);

        Transform player = Player();
        if (player != null) ArrowFx.Burst(player.position, 24, Purple, 0.13f, 0.6f, 1.4f);

        CameraFollow camera = Object.FindObjectOfType<CameraFollow>();
        if (camera != null) camera.Shake(0.18f);
    }

    private static void Deactivate(bool announce)
    {
        // Se va con la maldicion, pase lo que pase: tambien cuando termina
        // por cualquier camino que no sea el reloj.
        CurseStatusWindow.Hide();

        switch (Kind)
        {
            case RiftCurseKind.SinMejoras: RestoreStats(); break;
            case RiftCurseKind.LavaCreciente: LavaCurse.End(); break;
            case RiftCurseKind.FantasmasLadrones: GhostTileThief.End(); break;
            case RiftCurseKind.LenguaDesatada: LooseTongueCurse.End(); break;
            case RiftCurseKind.SombraPropia: ShadowFormCurse.End(); break;
            case RiftCurseKind.Orfeo: OrpheusTrailCurse.End(); break;
            case RiftCurseKind.Midas: MidasSealCurse.End(); break;
            case RiftCurseKind.Delator: TellTaleHeartCurse.End(); break;
        }

        // Y ACA NO SE SUELTA A NADIE, que es la otra mitad del mismo arreglo.
        //
        // Habia un `CursedEnemy.EndAll()` para devolverle la IA a los enemigos
        // que la activacion habia congelado. Como ya no congela a ninguno,
        // soltarlos aca solo podria hacer daño: despertaria de golpe al
        // enemigo que el jugador acaba de dormir con la bola, solo porque a el
        // se le termino una maldicion que no tiene nada que ver.
        //
        // Los dos efectos son independientes y cada uno lleva su reloj.
        Current = Phase.None;
        ClearBurst();
        // ====================== EL DESCANSO ES EL VERDADERO TOPE ======================
        //
        // Y por eso con el espejo roto baja a un par de segundos. Sin esto,
        // acelerar los disparos de la Grieta no habria dado casi nada: `Arm`
        // rechaza cualquier tiro que llegue mientras este descanso corre, asi
        // que el ritmo real lo marca este numero y no cada cuanto se intenta.
        // Medido, acelerar solo los disparos daba 1.1 veces mas.
        cooldownTimer = ShatteredMirrorRage.Cooldown(CooldownSeconds);

        if (!announce) return;

        AbilityUnlockBanner.Alert("LA MARCA SE APAGÓ", "Todo vuelve a su lugar.");

        Transform player = Player();
        if (player != null) ArrowFx.Burst(player.position, 16, Purple, 0.1f, 0.5f, 1f);
    }

    /// <summary>Cuánto dura cada una. No son todas iguales porque no todas
    /// pesan igual: la cámara al revés es brutal a los diez segundos y los
    /// fantasmas apenas se notan en menos de veinte.</summary>
    /// <summary>Cuánto dura ESTA activación: la duración base de la marca,
    /// estirada por un sorteo.
    ///
    /// ANTES NO HABIA NINGUNA VARIABILIDAD. Cada marca duraba su número fijo —
    /// la cámara invertida siempre 10 segundos, la lava siempre 18— así que a
    /// la segunda vez el jugador ya sabía exactamente cuánto faltaba y la
    /// maldición dejaba de ser una incógnita para pasar a ser un trámite
    /// cronometrado. Lo que se juega en una marca es "cuánto va a durar
    /// esto", y esa pregunta no existía.
    ///
    /// EL SORTEO VA SESGADO HACIA ABAJO, no es parejo. Con un sorteo plano
    /// entre 0.6 y 3 veces la base, la mediana sale en 1.8x: casi todas las
    /// marcas durarían bastante más que hoy y "largo" dejaría de ser la
    /// excepción que lo hace memorable. Elevando el sorteo al cuadrado la
    /// mediana queda en 1.2x y la cola larga se vuelve rara, que es como tiene
    /// que sentirse (medido en `Tools/sim_maldiciones.py`):
    ///
    ///     el 41% sale MAS CORTA que la duración de hoy
    ///     el 24% pasa del doble
    ///     el máximo es exactamente 3x, y nunca más
    ///
    /// Que siga habiendo marcas cortas es parte del pedido y además es lo que
    /// hace que la larga se note: si todas duraran mucho, ninguna duraría
    /// mucho.
    ///
    /// Y HAY UN TECHO DURO ADEMAS DEL MULTIPLICADOR: `MaxSeconds`, que es el
    /// sorteo más alto sobre la marca más larga que existe hoy. El
    /// multiplicador por sí solo ya respeta ese número; el tope está igual
    /// para que el día que alguien suba una duración base, la cuenta no se
    /// escape sin que nadie lo note. Se calcula en vez de escribirse a mano
    /// justamente porque ya pasó una vez: estaba clavado en 60 y al estirar
    /// las marcas habría recortado los sorteos largos en silencio.</summary>
    private static float RollDuration(RiftCurseKind kind)
    {
        float roll = Random.value;

        float multiplier = Mathf.Lerp(MinDurationMultiplier, MaxDurationMultiplier,
            roll * roll);

        float seconds = Mathf.Min(DurationOf(kind) * multiplier, MaxSeconds);

        // LA MEJORA DE LA SOMBRA ACORTA SU PROPIA MALDICION. Es el segundo
        // premio de subir esa habilidad (el primero es pegar mas fuerte
        // mientras dura, ver `ShadowFormCurse`), y se aplica sobre la duracion
        // YA sorteada: la mejora no cambia la variabilidad, la recorta. Para
        // cualquier otra marca devuelve 1 y no hace nada.
        if (kind == RiftCurseKind.SombraPropia) seconds *= ShadowFormCurse.DurationScale;

        return seconds;
    }

    /// <summary>Lo más corta que puede salir una marca, como fracción de su
    /// duración base. No es 1 a propósito: una marca que se apaga antes de lo
    /// que el jugador esperaba es tan parte de la sorpresa como una que no se
    /// apaga nunca.</summary>
    private const float MinDurationMultiplier = 0.6f;

    /// <summary>Y lo más larga. Tres veces, que es el tope que se pidió.
    /// </summary>
    private const float MaxDurationMultiplier = 3f;

    /// <summary>Cuánto se estiran TODAS las marcas respecto de lo que duraban.
    ///
    /// Pedido: "las maldiciones hay que hacerlas más largas en duración a
    /// 1.5x del actual en todas las dificultades".
    ///
    /// ====================== EN TODAS LAS DIFICULTADES ======================
    ///
    /// Y eso sale gratis, porque la dificultad nunca tocó la duración: este
    /// archivo no mira `GameDifficulty` por ningún lado. Lo que hace que dos
    /// marcas iguales duren distinto es el sorteo de `RollDuration` (entre
    /// 0.6 y 3 veces la base), que es el mismo en Fácil y en Difícil.
    ///
    /// ====================== UN SOLO NUMERO Y NO NUEVE ======================
    ///
    /// Multiplicar acá y no reescribir las nueve bases de `DurationOf`: así
    /// la relación entre ellas —que la Lengua Desatada sea la más corta
    /// porque es la única que hace daño— se mantiene sola, y el día que haya
    /// que volver atrás se cambia un número.</summary>
    private const float DurationScale = 1.5f;

    // OJO CON LAS TRES NUEVAS: sus bases (25, 30 y 24) son las que se pidieron
    // como "duracion base propuesta", y como todo pasa por este multiplicador
    // en la partida salen por 1.5. Si algun dia hay que respetar el numero
    // pedido al pie de la letra, lo que hay que tocar es esto y no las bases.


    /// <summary>La base más larga de `DurationOf` (la del `default`). Vive
    /// acá porque de ella sale el techo de abajo.</summary>
    private const float LongestBaseSeconds = 20f;

    /// <summary>El techo absoluto, en segundos: el sorteo más alto sobre la
    /// marca más larga. Se CALCULA en vez de escribirse, porque es la cuenta
    /// que antes estaba escrita a mano (60 = 3 x 20) y que al estirar las
    /// marcas habría quedado recortando justo los sorteos más largos — o sea
    /// que el 1.5x no se habría aplicado del todo.</summary>
    private const float MaxSeconds =
        LongestBaseSeconds * DurationScale * MaxDurationMultiplier;

    /// <summary>La duración BASE de cada marca — lo que dura un sorteo
    /// promedio. La de verdad la decide `RollDuration`.
    ///
    /// Lo que devuelve ya viene estirado por `DurationScale`: las bases de
    /// abajo son las originales, y la relación entre ellas es lo que
    /// importa.</summary>
    private static float DurationOf(RiftCurseKind kind)
    {
        return BaseDurationOf(kind) * DurationScale;
    }

    private static float BaseDurationOf(RiftCurseKind kind)
    {
        switch (kind)
        {
            case RiftCurseKind.CamaraInvertida: return 10f;
            case RiftCurseKind.ControlesInvertidos: return 12f;
            case RiftCurseKind.SinMejoras: return 15f;
            case RiftCurseKind.PasoBorracho: return 14f;
            case RiftCurseKind.Empequenecido: return 16f;
            case RiftCurseKind.LavaCreciente: return 18f;

            // La mas corta de todas, y a proposito: es la unica que hace
            // DANIO mientras dura. Las demas te estorban; esta te gasta la
            // vida, asi que su castigo tiene que caber en menos tiempo. El
            // tope de palabras de `LooseTongueCurse` pone el otro freno.
            case RiftCurseKind.LenguaDesatada: return 12f;

            // Las tres nuevas duran mas que la media a proposito, y cada una
            // por su motivo:
            //
            //   Orfeo (25) es la unica que el jugador puede DESARMAR —a
            //   dagazos—, asi que necesita durar lo suficiente para que
            //   desarmarla sea una decision y no un tramite.
            //
            //   Midas (30) no hace danio: lo unico que cuesta es el tiempo de
            //   ir a romper cristales, asi que su duracion ES su dificultad.
            //
            //   Delator (24) late cada cuatro segundos; mas corta y solo
            //   alcanzaria a latir tres veces, que no da para aprender a
            //   usarla a favor.
            case RiftCurseKind.Orfeo: return 25f;
            case RiftCurseKind.Midas: return 30f;
            case RiftCurseKind.Delator: return 24f;
            case RiftCurseKind.SombraPropia: return 16f;
            default: return 20f;
        }
    }

    // ===================================================== las mejoras dormidas

    /// <summary>Duerme TODO lo comprado de un saque.
    ///
    /// SE GUARDA Y SE BORRA EL BLOQUE ENTERO en vez de ir apagando mejora por
    /// mejora, y es la única forma sensata: `PlayerProgress` lo leen cincuenta
    /// archivos distintos, cada uno a su manera, así que cualquier intento de
    /// interceptar las lecturas se olvidaría de alguna. Poniendo los contadores
    /// en cero, los cincuenta devuelven el valor base solos y sin enterarse.
    ///
    /// `StaticFieldDump` es la misma herramienta con la que el juego guarda la
    /// partida: si sabe llevarse `PlayerProgress` a un archivo y traerlo de
    /// vuelta intacto, sabe hacer esto.</summary>
    private static bool hadBlessingTarget;
    internal static bool CanReceiveBlessing => statsBackup != null
        ? hadBlessingTarget : BlessingCard.HasTarget;

    private static void SuppressStats()
    {
        hadBlessingTarget = BlessingCard.HasTarget;
        // SIN LO QUE EL GATO PRESTA. Si la maldicion cae durante el modo
        // gatito, una foto cruda guardaria los poderes prestados como
        // propios — el mismo bug que `LuckyCatBuff.CleanProgressForSave`
        // cierra del otro lado. Y sin gato activo devuelve exactamente la
        // foto cruda de siempre.
        statsBackup = LuckyCatBuff.CleanProgressForSave();

        System.Reflection.FieldInfo[] fields = typeof(PlayerProgress).GetFields(
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);

        for (int i = 0; i < fields.Length; i++)
        {
            if (fields[i].IsLiteral || fields[i].IsInitOnly) continue;
            if (fields[i].FieldType == typeof(int)) fields[i].SetValue(null, 0);
            else if (fields[i].FieldType == typeof(float)) fields[i].SetValue(null, 0f);
            else if (fields[i].FieldType == typeof(bool)) fields[i].SetValue(null, false);
        }
    }

    private static void RestoreStats()
    {
        if (statsBackup == null) return;

        statsBackup.Restore(typeof(PlayerProgress));
        statsBackup = null;
    }

    // ============================================================== auxiliares

    private static bool HasCompany()
    {
        Transform player = Player();
        if (player == null) return false;

        Collider2D[] around = Physics2D.OverlapCircleAll(player.position, CompanyRadius);
        for (int i = 0; i < around.Length; i++)
        {
            if (around[i] == null) continue;

            GoblinAI goblin = around[i].GetComponent<GoblinAI>();
            if (goblin != null && !goblin.IsConvertedAlly) return true;
        }

        return false;
    }

    private static bool IsPlayable()
    {
        if (Time.timeScale <= 0.01f) return false;
        if (CatDialogue.IsActive || DialogueBox.IsOpen) return false;
        if (RespawnCatCinematic.IsPlaying) return false;
        if (LevelIntroSequence.IsPlaying) return false;

        return Player() != null;
    }

    private static Transform Player()
    {
        GameObject obj = GameObject.FindWithTag("Player");
        return obj != null ? obj.transform : null;
    }

    private static Vector2 Rotate(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);

        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }

    private static void EnsureRunner()
    {
        if (runner != null) return;

        GameObject obj = new GameObject("MaldicionDeGrieta");
        runner = obj.AddComponent<Runner>();
    }

    // ============================================================ los carteles

    /// <summary>Si el juego esta detenido de verdad.
    ///
    /// ====================== POR QUE HACE FALTA PREGUNTARLO ======================
    ///
    /// Las chispas moradas se sortean POR CUADRO (`Random.value < ...`), sin
    /// mirar el reloj. Y `Time.deltaTime` vale cero en pausa pero `Update`
    /// SIGUE CORRIENDO: con el juego pausado seguian naciendo chispas
    /// alrededor del jugador hasta llenarle el circulo, que es el defecto
    /// reportado.
    ///
    /// La trampa es de este proyecto y ya mordio varias veces: cualquier
    /// efecto que no dependa del tiempo tiene que preguntar esto. Lo que SI
    /// depende del tiempo se frena solo.
    ///
    /// Se mira `Time.timeScale` y no una lista de paneles, por lo mismo que
    /// `AbilityBookBall` y `AbilityBookDagger`: es la pausa de VERDAD, la
    /// pongan el menu, un libro o la mesa de apuestas.</summary>
    private static bool GamePaused => Time.timeScale <= 0f;

    /// <summary>El objeto que hace correr el reloj. Igual que en `CenterVoice`:
    /// el estado es estático y hace falta algo vivo que le dé cuerda.</summary>
    private class Runner : MonoBehaviour
    {
        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Si la escena se va con una maldición encima —tecla R,
        /// cambio de piso, muerte— se deshace antes de desaparecer. Sin esto,
        /// `SinMejoras` se llevaría las mejoras del jugador a la tumba.</summary>
        private void OnDestroy()
        {
            runner = null;
            EndNow();
        }
    }
}
