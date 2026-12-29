using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cómo murió el jugador, en las categorías que el gato sabe comentar.
///
/// ES UN ENUM Y NO UN STRING porque la causa se decide en un solo lugar (ver
/// `RespawnCatSpecialPhrases.CurrentCause`) y se consume en otro: con textos
/// sueltos, una letra cambiada rompe la categoría en silencio y el gato
/// contesta cualquier cosa.
/// </summary>
public enum DeathCause
{
    /// <summary>No se pudo identificar, o es algo sin frases propias (veneno,
    /// fuego, una trampa). Las universales se encargan.</summary>
    Desconocida,

    Hueco,
    CentroEnergia,
    EnemigoNormal,
    Jefe,
    Grieta,
}

/// <summary>
/// Las frases ocasionales del gato al reaparecer: un comentario sobre CÓMO
/// moriste, no un sistema de diálogo.
///
/// ESTO NO REEMPLAZA AL GATO DE SIEMPRE, LO INTERRUMPE DE VEZ EN CUANDO. En
/// cada reaparición el gato ya decía una frase de ánimo (ver
/// `RespawnCatPhrases`); una de cada diez veces dice en cambio una de estas,
/// que habla de lo que acaba de pasar. Nunca las dos: la cinemática pide UNA
/// frase y recibe UNA frase, así que el gato no se vuelve conversador — que es
/// exactamente lo que se pidió evitar.
///
/// ================== POR QUÉ LAS UNIVERSALES ENTRAN SIEMPRE ==================
///
/// Lo intuitivo sería "si hay frases de tu categoría, usa esas; si no, las
/// universales". Se pidió lo contrario, y con razón: así el gato sería
/// PREDECIBLE. Caerse a un agujero dispararía siempre un comentario sobre
/// agujeros, y a la tercera vez el jugador ya sabe qué va a leer antes de
/// leerlo.
///
/// Mezclando los dos conjuntos en el MISMO sorteo, caerse a un agujero puede
/// traer un comentario sobre la caída o un "Descansa un momento. Yo sigo aquí,
/// esperándote", y no hay forma de anticipar cuál. El gato se siente como
/// alguien que a veces hace un chiste sobre lo que pasó y a veces solo te
/// acompaña.
///
/// LAS ESPECÍFICAS SÍ ESTÁN ATADAS a su causa: una frase sobre el Centro de
/// Energía después de morir contra un jefe no sería variedad, sería un error.
///
/// =========================== PARA AGREGAR MÁS ===========================
///
/// Una categoría nueva son tres cosas y ninguna toca la lógica: un valor en
/// `DeathCause`, un arreglo de frases acá abajo y una fila en `Catalogue`. Las
/// frases nuevas de una categoría que ya existe son una línea en su arreglo.
/// El sorteo, el no-repetir y la probabilidad no se enteran.
/// </summary>
public static class RespawnCatSpecialPhrases
{
    /// <summary>Probabilidad de que hable de lo que pasó en una reaparición.
    ///
    /// UNA DE CADA DIEZ, y lo importante es el 90% restante: si el gato
    /// comentara SIEMPRE la causa de la muerte, dejaría de ser una compañía
    /// que a veces dice algo y pasaría a ser un cartel de "has muerto por".
    /// Lo que hace especial a una frase especial es que no se espera.</summary>
    private const float Chance = 0.1f;

    // ====================================================== las frases

    private static readonly string[] Hueco =
    {
        "Mira por dónde caminas, ¿sí? No quiero tener que recogerte del fondo de todos los agujeros del mundo.",
        "No todo lo que está debajo de tus pies merece convertirse en tu destino. Mira bien dónde das el siguiente paso.",
        "Las escaleras existen por algo. Bueno, no hay escaleras… ¡pero tampoco tenías que probar si podías volar!",
        "A veces no nos vence el enemigo, sino el suelo que dejamos de mirar.",
        "¡Arriba! Esta vez, observa el camino antes de correr. Puedes hacerlo mejor.",
        "Hasta los héroes caen de los precipicios. La diferencia está en que vuelven a levantarse.",
    };

    private static readonly string[] CentroEnergia =
    {
        "No pudiste salvarlo esta vez… pero su luz no tiene por qué apagarse dentro de ti.",
        "Una pequeña estrella ha dejado de brillar. No dejes que su oscuridad te impida encontrar las demás.",
        "No olvides proteger tu centro. Puedes esquivar muchos golpes, pero no puedes estar en todas partes a la vez.",
        "Ser fuerte no significa soportarlo todo. A veces significa aprender qué debes proteger primero.",
        "Todavía quedan luces por despertar. No permitas que una pérdida decida el final de tu historia.",
        "¿Y quién se supone que va a cuidar de ti si dejas que tus amigos se conviertan en chispitas? ¡Concéntrate!",
    };

    private static readonly string[] EnemigoNormal =
    {
        "Ya conoces sus garras. La próxima vez, haz que conozca tu puntería.",
        "Cada herida dibuja un mapa. Aprende a leerlo y encontrarás el camino hacia la victoria.",
        "No ataques por atacar. Observa cuándo se acerca, encuentra su momento de debilidad y golpea.",
        "¡Vaya! Parece que ese monstruo sí estudió para el examen. ¿Qué tal si tú también practicas un poquito?",
        "Repetir el mismo combate esperando otro resultado no es valentía. Cambiar tu estrategia, sí.",
        "Un enemigo más no es el final del camino. Es otra sombra que tendrás que atravesar.",
    };

    private static readonly string[] Jefe =
    {
        "No tienes que vencerlo hoy. Mejora tus habilidades, fortalece tu cuerpo y vuelve cuando estés preparado.",
        "Ese monstruo no va a hacerse más pequeño. Quizá sea hora de mejorar tu daño, tu velocidad o tu resistencia antes de volver.",
        "Los gigantes parecen invencibles hasta que alguien se niega a seguir siendo pequeño.",
        "No confundas una puerta cerrada con el final del viaje. A veces necesitas forjar una llave más fuerte.",
        "¿Intentaste vencer a esa montaña con una cucharita? Te quiero mucho, pero vamos a mejorar esas estadísticas.",
        "Ahora conoce tu debilidad. Aprovecha el tiempo que te ha dado la muerte para descubrir la suya.",
        "Puedes volver a intentarlo ahora… o regresar convertido en algo que ese monstruo jamás debió despertar.",
    };

    private static readonly string[] Grieta =
    {
        "Hay cosas que no deberían cruzar de un lado al otro. La próxima vez, no te acerques tanto a lo imposible.",
        "La grieta no te odia. Ni siquiera sabe que existes. Eso es lo que debería darte miedo de su poder.",
        "¡No todo lo que brilla es energía para ti! Mantén la distancia cuando la grieta empiece a deformar el mundo.",
        "No puedes luchar contra algo que todavía no comprendes. Primero aprende a reconocer sus señales.",
        "Por un instante, dejaste de existir aquí. Espero que aquello que te devolvió no haya venido contigo.",
        "Incluso una realidad rota puede tener un camino de regreso. Encuentra el tuyo.",
    };

    /// <summary>Las que valen después de CUALQUIER muerte. Entran en el mismo
    /// sorteo que las específicas — ver el comentario de la clase.</summary>
    private static readonly string[] Universal =
    {
        "Descansa un momento. Yo sigo aquí, esperándote.",
        "Hasta la noche más larga termina cediendo ante una pequeña luz que se niega a apagarse.",
        "Vamos otra vez. Ya sabes un poco más que antes.",
        "Quizá no puedas elegir cuántas veces caerás, pero todavía puedes elegir qué hacer con cada regreso.",
        "Tienes nueve vidas, ¿no? Ah, espera… ese soy yo. Bueno, tendremos que improvisar.",
        "La torre todavía está en pie y tu destino sigue esperando. ¡Levántate!",
        "No necesito que seas invencible. Solo necesito que no olvides por qué empezaste.",
    };

    /// <summary>Qué frases le tocan a cada causa. Una fila por categoría: es
    /// la tabla que hay que tocar para agregar una nueva.</summary>
    private static string[] SpecificFor(DeathCause cause)
    {
        switch (cause)
        {
            case DeathCause.Hueco: return Hueco;
            case DeathCause.CentroEnergia: return CentroEnergia;
            case DeathCause.EnemigoNormal: return EnemigoNormal;
            case DeathCause.Jefe: return Jefe;
            case DeathCause.Grieta: return Grieta;
            default: return null;
        }
    }

    // ================================================== el sorteo

    /// <summary>La última que dijo, para no repetirla dos veces seguidas.
    ///
    /// ES EL TEXTO Y NO UN ÍNDICE, y la diferencia importa: el conjunto
    /// elegible cambia con la causa de la muerte, así que el índice 3 de una
    /// reaparición no es la misma frase que el índice 3 de la siguiente.
    /// Guardando el texto, la comparación significa lo mismo siempre.</summary>
    private static string lastSpoken;

    /// <summary>Lista reutilizada para armar el conjunto elegible, para no
    /// pedirle memoria al sistema en cada muerte.</summary>
    private static readonly List<string> pool = new List<string>();

    /// <summary>¿Le toca decir algo sobre cómo moriste?
    ///
    /// DEVUELVE FALSE EL 90% DE LAS VECES, y ahí la cinemática sigue con la
    /// frase de ánimo de siempre. Nunca se dicen las dos.</summary>
    // ====================================================== cómo estabas

    // ====================== LAS FRASES DE ESTADO ======================
    //
    // Las de arriba hablan de QUÉ te mató. Éstas hablan de CÓMO estabas, que
    // es otra conversación: no explican la muerte, dan un consejo sobre algo
    // que el jugador puede cambiar ya mismo.
    //
    // ====================== EL 3% Y POR QUÉ NO ES UN 30% ======================
    //
    // Se piden "30% si murió con la maldición". Ese 30% vive DENTRO del 10%
    // de `Chance`, no al lado: primero se sortea si el gato va a comentar
    // algo especial (una de cada diez muertes, lo de siempre) y recién ahí se
    // sortea si ese comentario es de estado. Da un 3% del total.
    //
    // Al lado habría sido otra cosa: el gato pasaría a hablar en el 37% de
    // las muertes con maldición, y lo que hace que una frase especial se
    // sienta especial es justamente que casi nunca sale.
    //
    // ====================== SI SE DAN LAS DOS, GANA LA MALDICIÓN ======================
    //
    // Morir con la lengua suelta Y con la tensión alta pasa, y entonces habla
    // de la maldición. Es la condición más específica y la más urgente: la
    // tensión se arregla acercándose al Centro cuando pueda, la maldición
    // está pegando AHORA.

    /// <summary>Qué parte del 10% de `Chance` se lleva una frase de estado.
    /// Ver el comentario de arriba.</summary>
    private const float StateChance = 0.3f;

    /// <summary>Desde qué tensión el gato la comenta. Debajo de eso no hay
    /// nada que avisar: un poco de tensión es el estado normal de cualquiera
    /// que se mueva por el piso.</summary>
    private const float TensionFloor = 0.3f;

    /// <summary>Murió con la Lengua Desatada: el enojo y las palabras que
    /// cuestan salud.</summary>
    private static readonly string[] Enojo =
    {
        "El enojo es debilidad; la paciencia, fuerza.",
        "Tu boca gritó más fuerte que tu daga, y la daga era la que sabía pelear.",
        "Cada maldición que soltaste te costó un pedacito. Al final te quedaste sin pedacitos.",
        "No es la lengua la que muerde: es lo que la suelta. Respira antes de hablar.",
        "Las palabras que escupes con rabia siempre vuelven, y vuelven con hambre.",
        "Gritarle al calabozo no lo hace más chico. Solo te deja sin aire para correr.",
        "¡Oye! Esas palabras ni yo me las sé, y he vivido nueve veces.",
        "Hay un silencio más filoso que cualquier insulto. Pruébalo la próxima vez.",
        "El que maldice se queda sin voz para pedir ayuda. Y aquí abajo, pedir ayuda salva.",
        "La rabia es un fuego que empieza en tu boca y termina en tus huesos.",
        "Te enojaste con el monstruo, y el monstruo ni se enteró. El único que salió lastimado fuiste tú.",
    };

    /// <summary>Murió con la tensión alta: respirar, y volver al Centro.
    ///
    /// TRES DE LAS DIEZ NOMBRAN EL CENTRO (la 2, la 6 y la 9). Con una sola,
    /// el jugador podría morir diez veces tensionado sin que nadie le diga de
    /// dónde sale la barra morada — y esa es justamente la información que le
    /// falta.</summary>
    private static readonly string[] Tension =
    {
        "Respira. Cuenta hasta tres mientras el aire entra, y hasta tres mientras sale. El calabozo puede esperar.",
        "Tu tensión sube porque te alejaste de tu Centro. Vuelve a enlazarte y el nudo se deshace solo.",
        "Esa barra morada no es un castigo: es tu Centro diciéndote que lo extraña.",
        "Nadie pelea bien con los hombros en las orejas. Suéltalos, toma aire, y vuelve.",
        "Hay una calma que se gana respirando, no corriendo. Búscala antes del siguiente golpe.",
        "Lejos de tu Centro todo pesa más — hasta tu propia daga. Acércate y recupera el hilo.",
        "Un respiro hondo no te quita tiempo. Te devuelve puntería.",
        "La tensión no te mató: te apuró. Y el apuro sí mata.",
        "Cierra los ojos un segundo. Yo vigilo. Cuando los abras, vuelve a enlazar tu Centro.",
        "Hasta la cuerda más fuerte se rompe si la estiras sin descanso. La tuya también.",
    };

    // ====================== UNA TANDA POR MALDICIÓN ======================
    //
    // Cada maldición le quita al jugador una cosa distinta, así que el
    // consejo tampoco puede ser el mismo. Lo que comparten es el tono: NUNCA
    // regodearse en lo que perdió. Cada frase nombra lo que la maldición hace
    // y enseguida lo que al jugador le queda para pelear contra eso.
    //
    // Es la misma regla que ya seguían las de causa de muerte, llevada un
    // paso más allá: ahí el gato comentaba lo que pasó; acá empuja a seguir.

    /// <summary>"EL MUNDO SE DIO VUELTA" — lo de arriba dejó de estar arriba.</summary>
    private static readonly string[] CamaraInvertida =
    {
        "El mundo se volteó, no tú. Sigue siendo el mismo calabozo y tú sigues sabiendo pelear.",
        "Cierra los ojos y da dos pasos. Tus pies se acuerdan del camino aunque tus ojos mientan.",
        "Ponerte el mundo al revés es lo único que se les ocurrió. Eso dice más de ellos que de ti.",
        "Arriba, abajo… el monstruo sigue enfrente. Apunta ahí.",
        "Lo que te dieron vuelta fue la vista. La puntería la tienes en otro lado.",
    };

    /// <summary>"TUS MANOS NO TE OBEDECEN" — alguien más decide hacia dónde.</summary>
    private static readonly string[] ControlesInvertidos =
    {
        "Te robaron las manos un rato, no la cabeza. Piensa al revés y vuelven a ser tuyas.",
        "Nadie maneja tus manos mejor que tú. Recupéralas paso a paso.",
        "Izquierda es derecha y derecha es izquierda. Es un idioma nuevo: apréndelo rápido.",
        "Lo hicieron porque te tienen miedo cuando te mueves bien.",
        "Despacio. El que se apura obedece a la maldición; el que mide, la vence.",
    };

    /// <summary>"OLVIDASTE LO QUE SABÍAS" — todo lo aprendido se durmió.</summary>
    private static readonly string[] SinMejoras =
    {
        "Durmieron tus mejoras, no tu oficio. Lo que sabes hacer no se guarda en ningún cofre.",
        "Así empezaste, y así llegaste hasta aquí. Puedes de nuevo.",
        "Te quitaron los adornos. Debajo sigue estando el mago.",
        "Ninguna mejora te enseñó a esquivar. Eso lo aprendiste tú.",
        "Es un rato sin tus cosas, no un rato sin ti.",
    };

    /// <summary>"EL PISO SE MUEVE" — camina igual, vas a llegar distinto.</summary>
    private static readonly string[] PasoBorracho =
    {
        "El piso se mueve: muévete con él. Pelear contra el tambaleo cansa más que el tambaleo.",
        "Pasos cortos. Los largos son los que la maldición aprovecha.",
        "No corras en línea recta si el suelo no quiere. Rodea, respira, llega.",
        "Hasta un barco se navega con el mar en contra. Tú también.",
        "Te quitaron el equilibrio, no las ganas. Las ganas son las que caminan.",
    };

    /// <summary>"TE HICIERON PEQUEÑO" — más chico, más lento, más lejos.</summary>
    private static readonly string[] Empequenecido =
    {
        "Pequeño también quiere decir difícil de atrapar. Úsalo.",
        "Te hicieron chico creyendo que eso te hace menos. Demuéstrales la cuenta.",
        "El tamaño decide cuánto abarcas, no cuánto aguantas.",
        "Los rincones que antes no te servían ahora son tuyos. Mira el mapa otra vez.",
        "Ya fuiste pequeño alguna vez y creciste. Es cuestión de aguantar el rato.",
    };

    /// <summary>"LA PIEDRA SE PUSO ROJA" — los agujeros aprendieron a arder.</summary>
    private static readonly string[] LavaCreciente =
    {
        "El suelo arde, pero sigue habiendo suelo. Búscalo y písalo con calma.",
        "Nada te obliga a cruzar ahora. Espera, mira, y cruza cuando el camino exista.",
        "La piedra roja también se enfría. Tú solo tienes que seguir de pie hasta entonces.",
        "El fuego ocupa lugar, no todo el lugar. Esa diferencia es tu camino.",
        "No le ganes a la lava corriendo. Gánale eligiendo dónde pisas.",
    };

    /// <summary>"ALGO SE LLEVA EL PISO" — los fantasmas ladrones.</summary>
    private static readonly string[] FantasmasLadrones =
    {
        "Se llevan baldosas, no tu rumbo. Vuelve a mirar el piso y sigue.",
        "Lo que te roban se puede rodear. Lo que llevas dentro, no te lo alcanzan.",
        "Son ladrones, no guerreros: por eso te quitan el suelo en vez de enfrentarte.",
        "Camina como si el piso fuera prestado. Hoy lo es.",
        "Que te falte una baldosa no te quita el paso siguiente. Elígelo bien.",
    };

    /// <summary>"AHORA ERES SOLO TU SOMBRA" — puedes todo, pero pesas menos.</summary>
    private static readonly string[] SombraPropia =
    {
        "Pegas más suave, pero pegas igual. La constancia también es un filo.",
        "Una sombra pasa por donde el cuerpo no cabe. Aprovecha lo que ganaste.",
        "Te volvieron liviano para que te rindas. Hazlo al revés: muévete más.",
        "Dos golpes tuyos valen lo que uno de antes. Entonces da dos.",
        "Hasta tu sombra sabe pelear. La he visto.",
    };

    /// <summary>"LOS PASOS DE ORFEO" — lo que dejaste atrás te muerde.</summary>
    private static readonly string[] Orfeo =
    {
        "Volviste sobre tus pasos. Yo también lo hago, y siempre me cuesta algo.",
        "El camino de ida no es el de vuelta. Esta torre lo tiene muy claro.",
        "Tus huellas te estaban esperando. Córtalas con la daga, para eso sirve.",
        "Un segundo tardan en morder. Un segundo te alcanza para elegir otra baldosa.",
        "No mires atrás. Mira dónde pisas, que es distinto.",
    };

    /// <summary>"EL HAMBRE DE MIDAS" — el oro a la vista y encadenado.</summary>
    private static readonly string[] Midas =
    {
        "Moriste rodeado de oro. Muy de rey, la verdad.",
        "El cristal se rompe de un dagazo. Las prisas, no.",
        "Estaba todo ahí, brillando. Y tú corriendo entre ellos.",
        "Las monedas te esperan: selladas no se gastan ni se pierden.",
        "Un dagazo abre varias. Júntalas primero y pégale una vez.",
    };

    /// <summary>"EL CORAZÓN DELATOR" — lo que escondes hace ruido.</summary>
    private static readonly string[] Delator =
    {
        "Te oyeron. Es difícil esconder algo que late.",
        "Cada cuatro segundos, nada más. Entre uno y otro hay toda una huida.",
        "El latido dice dónde estabas. Tú ocúpate de estar en otro lado.",
        "Si te van a encontrar igual, que te encuentren donde tú elijas.",
        "Yo te oía desde el otro cuarto. Y eso que soy un gato.",
    };

    /// <summary>Las que sirven para CUALQUIER maldición.
    ///
    /// ====================== ENTRAN SIEMPRE, NO SOLO CUANDO FALTAN ======================
    ///
    /// Lo intuitivo sería usarlas únicamente cuando la maldición no tiene
    /// tanda propia. Se hace al revés —y es la misma decisión que ya se tomó
    /// con las universales de causa de muerte, unas líneas más arriba—:
    /// entrando siempre al sorteo, morir dos veces con la misma maldición no
    /// garantiza oír lo mismo.
    ///
    /// NO ENTRAN EN LA TANDA DE TENSIÓN, y eso sí es distinto: todas hablan
    /// de estar maldito. "Te maldicen porque no pueden ganarte limpio" sobre
    /// una muerte sin ninguna maldición encima no sería motivador, sería un
    /// error.</summary>
    private static readonly string[] MaldicionGenerica =
    {
        "Las maldiciones se acaban. Tú no.",
        "Te maldicen porque no pueden ganarte limpio. Eso ya es un halago.",
        "Aguanta el rato que dura. Lo que tienes que hacer es seguir vivo, nada más.",
        "Ninguna maldición sabe pelear. Solo sabe estorbar.",
        "Es una regla nueva, no una condena. Juega con la regla nueva.",
        "Mientras te dura, tú aprendes algo que ellos no esperaban.",
    };

    /// <summary>La tanda de cada maldición, o null si no tiene propia — en
    /// ese caso se lleva solo las genéricas, que alcanzan.</summary>
    private static string[] CursePhrasesFor(RiftCurseKind kind)
    {
        switch (kind)
        {
            case RiftCurseKind.CamaraInvertida: return CamaraInvertida;
            case RiftCurseKind.ControlesInvertidos: return ControlesInvertidos;
            case RiftCurseKind.SinMejoras: return SinMejoras;
            case RiftCurseKind.PasoBorracho: return PasoBorracho;
            case RiftCurseKind.Empequenecido: return Empequenecido;
            case RiftCurseKind.LavaCreciente: return LavaCreciente;
            case RiftCurseKind.FantasmasLadrones: return FantasmasLadrones;
            case RiftCurseKind.LenguaDesatada: return Enojo;
            case RiftCurseKind.SombraPropia: return SombraPropia;
            case RiftCurseKind.Orfeo: return Orfeo;
            case RiftCurseKind.Midas: return Midas;
            case RiftCurseKind.Delator: return Delator;
            default: return null;
        }
    }

    public static bool TryPick(out string phrase)
    {
        phrase = null;

        if (Random.value > Chance) return false;

        // El estado se mira ANTES que la causa: si el jugador murio maldecido
        // o tensionado, eso es mas util que comentar quien le pego.
        if (TryPickState(out phrase)) return true;

        return TryPickFor(CurrentCause(), out phrase);
    }

    /// <summary>El sorteo de las frases de estado. Devuelve false —y deja
    /// pasar a las de siempre— si no toco, o si el jugador no murio en
    /// ninguno de los dos estados.
    ///
    /// SEPARADO DE LA PROBABILIDAD para poder probarlo sin pelear contra el
    /// azar, igual que `TryPickFor`.</summary>
    private static bool TryPickState(out string phrase)
    {
        phrase = null;

        if (Random.value > StateChance) return false;

        return TryPickStateFor(RunStats.LastDeathHadCurse,
            RunStats.LastDeathCurse, RunStats.LastDeathWithLooseTongue,
            RunStats.LastDeathTension, out phrase);
    }

    /// <summary>El sorteo con el estado ya decidido.
    ///
    /// ====================== EL ORDEN ES LA REGLA ======================
    ///
    /// 1. LA LENGUA SUELTA primero, aunque sea una maldicion mas. Con el
    ///    estallido del 100% de tension pueden estar TODAS activas a la vez
    ///    (ver `RiftCurse.ArmEverything`), y si esa esta entre ellas es de la
    ///    que hay que hablar: es la unica que le cobra al jugador por algo
    ///    que hizo el.
    /// 2. CUALQUIER OTRA MALDICION, con su tanda propia mas las genericas.
    /// 3. LA TENSION, solo si no habia maldicion. Y sin genericas: todas
    ///    hablan de estar maldito y sonarian a error.</summary>
    public static bool TryPickStateFor(bool hadCurse, RiftCurseKind curse,
        bool looseTongue, float tension, out string phrase)
    {
        phrase = null;

        pool.Clear();

        if (looseTongue || hadCurse)
        {
            string[] own = CursePhrasesFor(looseTongue
                ? RiftCurseKind.LenguaDesatada
                : curse);

            if (own != null) pool.AddRange(own);

            pool.AddRange(MaldicionGenerica);
        }
        else if (tension > TensionFloor)
        {
            pool.AddRange(Tension);
        }

        if (pool.Count == 0) return false;

        // El mismo no-repetir que las otras, y con la misma memoria: que una
        // frase de enojo no se repita despues de una de tension tampoco.
        if (pool.Count > 1) pool.Remove(lastSpoken);

        phrase = pool[Random.Range(0, pool.Count)];
        lastSpoken = phrase;

        return true;
    }

    /// <summary>El sorteo en sí, con la causa ya decidida. Separado de la
    /// probabilidad para poder probarlo sin pelear contra el azar.</summary>
    public static bool TryPickFor(DeathCause cause, out string phrase)
    {
        phrase = null;

        pool.Clear();

        string[] specific = SpecificFor(cause);
        if (specific != null) pool.AddRange(specific);

        // LAS UNIVERSALES SIEMPRE, no solo cuando no hay específicas.
        pool.AddRange(Universal);

        if (pool.Count == 0) return false;

        // NO REPETIR LA ANTERIOR, salvo que no haya con qué. El `while` sería
        // infinito si el conjunto tuviera una sola frase y fuera justo esa.
        if (pool.Count > 1) pool.Remove(lastSpoken);

        phrase = pool[Random.Range(0, pool.Count)];
        lastSpoken = phrase;

        return true;
    }

    // ============================================== de qué murió

    /// <summary>Los nombres con los que pega un jefe de Grieta.
    ///
    /// SE REGISTRAN AL NACER Y NO SE ADIVINAN. Un jefe es un `GoblinAI` como
    /// cualquier otro enemigo —el mismo componente, el mismo ataque— así que
    /// desde la muerte del jugador no hay forma de distinguirlos: lo único que
    /// `Health` guarda es el NOMBRE de quien pegó (ver
    /// `Health.LastDamageSourceName`).
    ///
    /// Quien sí lo sabe es la Grieta, en el instante en que lo suelta (ver
    /// `SpawnPointObjective.SpawnLastStandDefender`). Ahí anota su nombre acá,
    /// y de ahí en más una muerte con ese nombre es una muerte contra un jefe.
    ///
    /// ES UN CONJUNTO Y NO UN SOLO NOMBRE porque hay tres jefes repartidos al
    /// azar entre las Grietas de cada partida (ver `BossTierAssignment`), y en
    /// un piso pueden estar vivos más de uno a la vez.</summary>
    private static readonly HashSet<string> bossSources = new HashSet<string>();

    public static void MarkBossSource(string attackSourceName)
    {
        if (string.IsNullOrEmpty(attackSourceName)) return;

        bossSources.Add(attackSourceName);
    }

    /// <summary>De qué murió el jugador, leído de lo que el juego YA anotaba.
    ///
    /// NO HAY UN REGISTRO NUEVO DE CAUSAS DE MUERTE, y es a propósito: el
    /// juego ya guarda quién pegó último (`RunStats.LastDeathCauseName`, que
    /// sale de `Health`) y si la muerte fue por un Centro
    /// (`RunStats.LastDeathWasEnergyCenter`, que marca `EnergyCenterGuard`
    /// antes de matar al jugador). Duplicar eso para que el gato tenga su
    /// propia versión sería dos verdades que algún día no van a coincidir.
    ///
    /// EL ORDEN DE LAS PREGUNTAS ES EL ORDEN DE LO ESPECÍFICO. El Centro va
    /// primero porque es la única causa que no se puede leer del nombre: el
    /// jugador muere formalmente por "lo que haya destruido al Centro", así
    /// que preguntar por el nombre primero lo clasificaría como muerte por
    /// goblin.</summary>
    public static DeathCause CurrentCause()
    {
        if (RunStats.LastDeathWasEnergyCenter) return DeathCause.CentroEnergia;

        string name = RunStats.LastDeathCauseName;
        if (string.IsNullOrEmpty(name)) return DeathCause.Desconocida;

        if (name == HoleFallHazard.SourceName) return DeathCause.Hueco;
        if (name == RiftShock.SourceName) return DeathCause.Grieta;
        if (bossSources.Contains(name)) return DeathCause.Jefe;

        // Un enemigo común es cualquier cosa que pegue con su propio nombre y
        // no sea ninguna de las de arriba. Lo que NO entra acá —veneno, fuego,
        // una trampa— cae en `Desconocida` por no estar en esta lista... y
        // justamente por eso no está: el gato no tiene frases de veneno, así
        // que esas muertes se llevan una universal, que es lo que se pidió.
        if (IsEnemyAttack(name)) return DeathCause.EnemigoNormal;

        return DeathCause.Desconocida;
    }

    /// <summary>Si ese nombre es el golpe de un enemigo y no un efecto.
    ///
    /// SE PREGUNTA POR LO QUE NO ES, que es la lista corta y la que no crece:
    /// los efectos del juego tienen su nombre declarado en una constante
    /// (veneno, fuego, hueco, la Grieta), mientras que los enemigos traen cada
    /// uno el suyo desde su Prefab. Preguntando al revés —una lista de
    /// enemigos— habría que acordarse de agregar cada bicho nuevo, y el que
    /// se olvidara quedaría mudo sin que nada fallara.</summary>
    private static bool IsEnemyAttack(string name)
    {
        return name != PoisonEffect.SourceName
            && name != BurningEffect.SourceName
            && name != HoleFallHazard.SourceName
            && name != RiftShock.SourceName;
    }

    /// <summary>Partida nueva: el gato no se acuerda de la anterior ni de qué
    /// jefes había en ella.</summary>
    public static void ResetAll()
    {
        lastSpoken = null;
        bossSources.Clear();
    }
}
