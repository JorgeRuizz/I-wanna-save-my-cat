using UnityEngine;

/// <summary>
/// El estado del vínculo del Lazo Eléctrico: cuánto falta para la próxima
/// curación y cuánta tensión acumuló el jugador por quedarse lejos.
///
/// ====================== POR QUE NO VIVE EN StaticPullAbility ======================
///
/// Porque lo leen tres cosas que no se conocen entre sí: las dos barras
/// sobre el jugador (`LassoStatusBars`), el golpe de curación, y las
/// maldiciones por tensión. Metido adentro de la habilidad habría que
/// exponerle media docena de propiedades estáticas a cada una; acá es un
/// solo lugar al que preguntarle, igual que `ShadowClone` o `WebField`.
///
/// ====================== LAS DOS CUENTAS, Y POR QUE SON OPUESTAS ======================
///
/// - EL ENFRIAMIENTO sube mientras el lazo aguanta y se REINICIA al
///   romperse. Es un premio a mantener el vínculo: si se cortara y siguiera
///   contando, romperlo no costaría nada.
///
/// - LA TENSION sube mientras el lazo está roto y baja mientras aguanta.
///   Nunca se reinicia de golpe: bajar despacio es lo que hace que volver
///   corriendo con el Centro no borre el castigo de un saque, y lo que
///   obliga a sostener la reconexión un rato.
///
/// Las dos viven acá para que no puedan desincronizarse: el mismo cuadro
/// que reinicia una empieza a subir la otra.
/// </summary>
public static class LassoBond
{
    /// <summary>Cuánto aguanta el lazo antes de soltar el golpe de curación.
    /// Un minuto, pedido así: es un premio de fondo, no un ritmo de pelea.</summary>
    public const float HealInterval = 60f;

    /// <summary>Cuánto tarda la tensión en llenarse del todo estando roto.
    ///
    /// LENTA A PROPOSITO. El pedido es que suba despacio pero que, si se
    /// deja avanzar, las maldiciones se vuelvan cada vez más molestas. Si
    /// subiera rápido, alejarse dos pasos ya sería un castigo y el jugador
    /// no podría explorar; con dos minutos para el tope, alejarse es una
    /// decisión con precio, no una multa.</summary>
    public const float TensionRiseSeconds = 120f;

    /// <summary>Y cuánto tarda en vaciarse estando conectado. Más lento que
    /// subir: reconectarse tiene que costar más que desconectarse, o el
    /// jugador aprende a entrar y salir del rango sin consecuencias.</summary>
    public const float TensionFallSeconds = 180f;

    /// <summary>De cuánto no puede bajar la tensión mientras haya un espejo
    /// roto.
    ///
    /// ====================== EL PEDIDO ======================
    ///
    /// "Agregar tensión al 1/3 como mínimo siempre hasta reparar el espejo, y
    /// hasta que se repara la tensión vuelve a ser capaz de volver a 0."
    ///
    /// Es una regla de juego y no una presentación, así que vive acá —donde
    /// la tensión sube y baja— y no en la barra. Lo que hace la barra es
    /// mostrarlo (y además intercambiar su posición, ver
    /// `LassoStatusBars`).
    ///
    /// ====================== Y SE LLEGA SUBIENDO, NO SALTANDO ======================
    ///
    /// Si el espejo se rompe con la tensión por debajo del piso, la tensión
    /// no se teletransporta: sube hasta el piso a la MISMA velocidad a la que
    /// sube siempre (`TensionRiseSeconds`). Un salto en una barra se lee como
    /// un error del juego, no como una consecuencia — y acá la consecuencia
    /// es justo lo que hay que entender.
    ///
    /// Un tercio, que es el número del pedido: alcanza para que la barra se
    /// vea tensa de verdad y queda por debajo del primer escalón que cobra
    /// maldiciones, así que romper un espejo tensa pero no maldice solo.</summary>
    public const float BrokenMirrorFloor = 1f / 3f;

    /// <summary>El piso de AHORA MISMO: un tercio con el cristal roto, cero
    /// con todo entero.
    ///
    /// Se pregunta a `MirrorShatterEffect.Active`, que es el embudo de "el
    /// cristal está roto" de todo el proyecto. Y vale mientras QUEDE algún
    /// pedazo sin pagar, no mientras queden espejos: el pedido dice "hasta
    /// reparar el espejo", y lo que se repara son los pedazos.</summary>
    public static float TensionFloor =>
        MirrorShatterEffect.Active ? BrokenMirrorFloor : 0f;

    /// <summary>Segundos que lleva el lazo sin romperse.</summary>
    public static float HeldSeconds { get; private set; }

    /// <summary>La tensión, de 0 a 1.</summary>
    public static float Tension { get; private set; }

    /// <summary>Si ahora mismo hay al menos un Centro enlazado.</summary>
    public static bool Connected { get; private set; }

    /// <summary>Cuánto falta para la curación, de 0 a 1. Solo tiene sentido
    /// mirarla con el lazo puesto: rota la barra ni se muestra.</summary>
    public static float HealProgress =>
        HealInterval <= 0f ? 0f : Mathf.Clamp01(HeldSeconds / HealInterval);

    /// <summary>Avanza las dos cuentas. Lo llama `StaticPullAbility` una vez
    /// por cuadro, conectado o no.
    ///
    /// Devuelve true el cuadro exacto en que toca curar.</summary>
    public static bool Tick(bool connected, float deltaTime)
    {
        Connected = connected;

        // ====================== LA TENSION EMPIEZA EN EL PISO 1 ======================
        //
        // En el tutorial el jugador se separa del Centro todo el tiempo: eso
        // ES el ejercicio — empujarlo hasta el agujero. Con la cuenta
        // corriendo, llegaba al primer piso con la barra morada ya cargada y
        // sin haber hecho nada mal.
        //
        // Asi que no corre: ni sube, ni baja, ni cobra. La barra aparece por
        // primera vez en el piso 1, que es donde el Centro la explica (ver
        // `StaticPullAbility.ExplainTensionOnce`).
        if (TutorialLevel.IsActive) return false;

        if (connected)
        {
            // CON EL CRISTAL ROTO NO BAJA DEL PISO, y si venía por debajo
            // SUBE hasta él —a la velocidad de siempre— en vez de saltar.
            // Ver `BrokenMirrorFloor`.
            float floor = TensionFloor;

            if (Tension < floor)
            {
                Tension = Mathf.Min(floor,
                    Tension + deltaTime / Mathf.Max(0.01f, TensionRiseSeconds));
            }
            else
            {
                Tension = Mathf.Max(floor,
                    Tension - deltaTime / Mathf.Max(0.01f, TensionFallSeconds));
            }

            TickCurses();

            HeldSeconds += deltaTime;

            if (HeldSeconds < HealInterval) return false;

            HeldSeconds = 0f;
            return true;
        }

        // ROTO: la cuenta de la curación vuelve a cero y la tensión sube.
        HeldSeconds = 0f;
        Tension = Mathf.Min(1f,
            Tension + deltaTime / Mathf.Max(0.01f, TensionRiseSeconds));

        TickCurses();

        return false;
    }

    // ====================== LA TENSION COBRA ======================
    //
    // Pasados ciertos escalones, la tensión suelta una maldición — las
    // mismas de la Grieta, con otro cartel (ver `RiftCurseOrigin`).
    //
    // SON ESCALONES Y NO UN GOTEO PAREJO porque el pedido es que se vuelvan
    // "cada vez más molestas". Con los escalones cada vez más juntos hacia
    // arriba, quedarse lejos un rato corto no cuesta nada y quedarse mucho
    // se vuelve insoportable, que es lo que empuja a reconectarse sin
    // necesidad de explicar ninguna regla.
    private static readonly float[] CurseThresholds = { 0.35f, 0.60f, 0.78f, 0.90f, 0.97f };

    private static int firedThresholds;

    /// <summary>Cuántos escalones de tensión ya cobraron. Lo usa el
    /// simulador; en el juego no lo mira nadie.</summary>
    public static int FiredThresholds => firedThresholds;

    /// <summary>Cobra los escalones que la tensión haya cruzado desde la
    /// última vez.
    ///
    /// AL BAJAR SE DESARMAN, uno por uno: si no, reconectarse y volver a
    /// alejarse no volvería a cobrar nunca y la tensión dejaría de ser una
    /// amenaza después del primer viaje largo.</summary>
    private static void TickCurses()
    {
        // ====================== AL TOPE, REVIENTA ======================
        //
        // Llegar al 100% no es "una maldicion mas fuerte": es TODAS a la vez
        // (ver `RiftCurse.ArmEverything`). Y la barra vuelve a cero.
        //
        // POR QUE SE REINICIA. Si quedara clavada en el tope, el jugador que
        // ya no puede volver con su Centro estaria condenado a maldiciones
        // encadenadas sin salida. Reventar y empezar de nuevo convierte el
        // tope en un COSTO —caro, pero pagable— en vez de en un callejon.
        //
        // Es una de las dos unicas formas de bajarla; la otra es reconectar
        // el lazo.
        if (Tension >= 1f)
        {
            if (RiftCurse.ArmEverything())
            {
                // AL PISO Y NO A CERO: con el cristal roto el piso es un
                // tercio, y reventar la barra no es una forma de esquivarlo.
                // Ver `BrokenMirrorFloor`.
                Tension = TensionFloor;
                firedThresholds = 0;
                return;
            }
        }

        while (firedThresholds < CurseThresholds.Length
            && Tension >= CurseThresholds[firedThresholds])
        {
            firedThresholds++;
            RiftCurse.Arm(RiftCurseOrigin.LazoRoto);
        }

        while (firedThresholds > 0 && Tension < CurseThresholds[firedThresholds - 1])
        {
            firedThresholds--;
        }
    }

    /// <summary>Borrón y cuenta nueva. Al apagar la habilidad, al morir y al
    /// cambiar de nivel: la tensión es del vínculo, y sin vínculo no hay de
    /// qué tener tensión.</summary>
    /// <summary>Borron y cuenta nueva.
    ///
    /// ====================== MORIR NO LA BORRA ======================
    ///
    /// Esto lo llama apagar la habilidad y destruir el componente (cambio de
    /// escena). NO lo llama la muerte del jugador, y es a proposito: la
    /// tension se conserva entre muertes.
    ///
    /// Si morir la limpiara, alejarse del Centro dejaria de tener precio —
    /// bastaria con dejarse matar para resetearla, que es mas barato que
    /// volver. Las unicas dos formas de bajarla son reconectar el lazo y
    /// reventar al llegar al tope.</summary>
    public static void Reset()
    {
        HeldSeconds = 0f;
        Tension = 0f;
        Connected = false;
        firedThresholds = 0;
    }

    /// <summary>Cuánto sube la tensión cada vez que el jugador muere.
    ///
    /// Pedido (L3-15): "el morir no debe reiniciar la tensión del player:
    /// incluso debería subirla de forma un poquito considerable al nivel
    /// donde se quedó cuando murió. Indicando que player está tenso porque
    /// está muriendo y la está pasando complicada en pelea".
    ///
    /// EL NUMERO SALE DE LA MISMA ESCALA QUE TODO LO DEMAS, no de la nada:
    /// estar desconectado sube la barra entera en `TensionRiseSeconds`
    /// segundos, así que esto vale lo mismo que diez segundos lejos del
    /// Centro. Es un escalón que se ve en la barra y no un salto que la
    /// llena.
    ///
    /// Escrito así —una división y no un 0.083— para que el día que cambie
    /// el ritmo de subida, esto lo siga.</summary>
    public const float DeathTensionSeconds = 10f;

    /// <summary>"Me mataron." Sube la tensión y no toca nada más.
    ///
    /// NO ES UN RESET AL REVES: se suma a lo que había, que es justo lo que
    /// el pedido pide ("al nivel donde se quedó cuando murió"). Y se recorta
    /// al tope como cualquier otra subida.</summary>
    public static void AddDeathTension()
    {
        Tension = Mathf.Min(1f, Tension + DeathTensionSeconds / TensionRiseSeconds);
    }
}
