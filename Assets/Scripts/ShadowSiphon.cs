using UnityEngine;

/// <summary>
/// Lo que los espejos le chupan a tu Sombra, y lo que hacen con eso.
///
/// ====================== EL ESPEJO YA NO COPIA: AHORA ROBA ======================
///
/// Antes, pararse enfrente de un espejo con la Sombra prendida hacia aparecer
/// un reflejo hostil DE GOLPE, atras tuyo. Funcionaba como castigo pero no se
/// entendia como nada: una criatura se materializaba en un cuadro y vos no
/// habias visto de donde salio.
///
/// Ahora hay una transferencia, y se ve: el espejo chupa particulas negras de
/// tu propia Sombra, cada una choca contra el cristal y REVIENTA en morado —el
/// morado de la magia oscura, el mismo de las Grietas (ver
/// `RiftSpriteFactory.RimBright`)— y recien cuando junto bastante energia la
/// convierte en el reflejo que te ataca. La criatura no aparece: se fabrica
/// delante tuyo, con material tuyo.
///
/// ====================== Y EL ROBO ES DE VERDAD, NO DECORADO ======================
///
/// La Sombra pega una fraccion de tu daño (50% de base, +10% por nivel de su
/// mejora, 100% en el nivel 5 — ver `ShadowClone.DamageMultiplier`). Eso es lo
/// que el espejo le saca, literalmente: mientras te quedes donde te refleja, la
/// Sombra pega cada vez menos Y SE VA ACHICANDO, hasta desaparecer si le sacan
/// todo. Lo que perdiste no se evapora: lo tiene el reflejo, y le pega mas
/// fuerte a el que a vos (ver `ShadeDamageFactor`).
///
/// Cuando ese reflejo se deshace, las particulas vuelven y la Sombra se
/// recupera de a poco. Nada de esto es permanente — es un prestamo forzado.
///
/// ====================== POR QUE LA CUENTA VIVE ACA ======================
///
/// Porque son DOS cosas que tienen que dar siempre el mismo numero: cuanto le
/// falta a tu Sombra y cuanto le sobra al reflejo. Con la cuenta repartida
/// —una parte en el espejo, otra en la criatura— alcanzaba con que un camino
/// de salida se olvidara de devolver para que la Sombra quedara achicada para
/// siempre, sin nada en pantalla que explicara por que.
///
/// Hay UN solo numero (`Stolen`), todos piden con `Hold` y devuelven con
/// `Return`, y el nivel nuevo lo pone en cero (ver `Reset`).
/// </summary>
public static class ShadowSiphon
{
    // ====================== CUANTO SE CHUPA, Y CADA CUANTO ======================

    /// <summary>Fraccion de la Sombra que un espejo chupa por segundo.
    ///
    /// Pedido textual: "mientras mas facil menos energia chupada por segundo
    /// roban los espejos". En tiempo de pie frente al cristal, vaciar la
    /// Sombra entera cuesta:
    ///
    ///     Facil    0.09/s -> 11.1 s
    ///     Normal   0.15/s ->  6.7 s
    ///     Dificil  0.24/s ->  4.2 s
    ///
    /// Los numeros salen de lo que el jugador HACE ahi parado: reparar un
    /// espejo roto exige quedarse justo enfrente. En Facil tiene que poder
    /// pagar la reparacion sin perder la Sombra; en Dificil no — y esa es
    /// exactamente la tension que el objeto ya buscaba (ver el comentario de
    /// `BreakableMirror.TickReflection`).</summary>
    public static float DrainPerSecond
    {
        get
        {
            switch (GameDifficulty.Current)
            {
                case DifficultyLevel.Facil: return 0.35f;
                case DifficultyLevel.Dificil: return 0.70f;
                default: return 0.50f;
            }
        }
    }

    /// <summary>Lo que el espejo arranca DE UNA al entrar al rango.
    ///
    /// ====================== POR QUE HAY UN PISO INSTANTANEO ======================
    ///
    /// Pedido: "aunque el jugador pase rapidamente y apenas entre en el rango,
    /// aplica de inmediato un drenaje minimo del 30 % y crea el reflejo
    /// enemigo".
    ///
    /// Antes el espejo juntaba de a poco y recien fabricaba al llegar a un
    /// minimo, asi que cruzar corriendo por el borde del rango no costaba nada:
    /// el jugador salia antes de que el cristal juntara lo suyo y el reflejo no
    /// nacia nunca. Ahora el cruce se cobra en el primer cuadro — pasar
    /// enfrente de un espejo con la Sombra prendida SIEMPRE cuesta.</summary>
    public const float EntryDrain = 0.30f;

    /// <summary>Lo que tarda en vaciarla del todo desde que el jugador entra,
    /// como tope. No es un numero que se use: es la promesa que los ritmos de
    /// arriba tienen que cumplir, y lo que el simulador mide.
    ///
    /// Con el 30% de entrada, al ritmo mas lento (Facil, 0.35/s) el 70% que
    /// queda tarda exactamente 2 segundos.</summary>
    public const float FullDrainSeconds = 2f;

    /// <summary>Cuanta energia carga CADA particula negra. Es la unidad de
    /// todo el efecto: el espejo no emite "muchas particulas porque se ve
    /// lindo", emite una por cada 1% que chupa.
    ///
    /// Que la densidad del chorro SEA la velocidad del robo es lo que hace que
    /// la dificultad se lea sin decirla: en Facil gotea (9 por segundo), en
    /// Dificil es una manguera (24). Y la devolucion usa la misma unidad, asi
    /// que vuelven tantas como se fueron.</summary>
    public const float MoteEnergy = 0.01f;

    /// <summary>Energia minima para que el espejo pueda fabricar un reflejo.
    ///
    /// YA NO ES UNA PUERTA: el cruce arranca `EntryDrain` (30%) en el primer
    /// cuadro, que es mas del triple de esto, asi que todo reflejo nace con de
    /// sobra. Se conserva como piso de seguridad por si algun dia la Sombra
    /// llega al espejo ya vaciada por otro cristal — en ese caso el reflejo
    /// nace igual, pero flojo.</summary>
    public const float BirthCost = 0.08f;

    /// <summary>Lo que el chorro de particulas tarda en contarse.
    ///
    /// ====================== DEJO DE SER UNA PUERTA Y PASO A SER UN ADORNO ======================
    ///
    /// Era el tiempo que el espejo esperaba ANTES de fabricar el reflejo, para
    /// que la transferencia se viera. Lo que se vio jugando es que esa espera
    /// se comia el cruce entero: el jugador pasaba, el cristal todavia estaba
    /// cargando, y no salia nada.
    ///
    /// El pedido nuevo es explicito — "debe generarse una sola sombra por
    /// entrada al rango" y "de inmediato" —, asi que el reflejo nace en el
    /// primer cuadro y las particulas cuentan la historia MIENTRAS tanto en vez
    /// de antes. El numero se queda porque sigue siendo lo que dura el chorro
    /// de la conversion; ya no frena nada.</summary>
    public const float MinChargeSeconds = 0.75f;

    /// <summary>Lo que tarda en volver TODA la energia. Proporcional: devolver
    /// un 30% tarda un 30% de esto.
    ///
    /// Pedido: "se regenera hasta su tamaño en un intervalo controlado de la
    /// animacion para que no se mire instantaneo". Las particulas moradas
    /// vuelven volando durante este rato, asi que el tamaño de la Sombra y lo
    /// que se ve en pantalla cuentan lo mismo.</summary>
    public const float ReturnSeconds = 1.6f;

    // ====================== LO QUE EL REFLEJO HACE CON LO ROBADO ======================

    /// <summary>Lo que pega un reflejo que no robo casi nada, como fraccion
    /// del daño que pegaba antes (daga 5, flecha 4).</summary>
    public const float ShadeFloorFactor = 0.6f;

    /// <summary>Y cuanto le suma la energia robada. Con 2, un reflejo que se
    /// llevo una Sombra entera y al maximo de mejoras pega el TRIPLE de su
    /// piso: `0.6 x (1 + 2 x 1.0) = 1.8`.
    ///
    /// ====================== DE DONDE SALE EL x3 ======================
    ///
    /// Pedido: "la sombra enemiga multiplica x3 lo robado... si le roba el 40%
    /// del 100 de mi sombra la sombra robada hara un 120% de daño".
    ///
    /// Esa cuenta, tal cual, da 120% DEL DAÑO DEL JUGADOR, y el jugador tiene
    /// 10 de vida. Aplicarla como multiplicador del daño que el reflejo ya
    /// hacia lo dejaba pegando 20 de daga: no es "mas pesado", es muerte en un
    /// golpe desde el otro lado del cuarto. Asi que el x3 se conserva donde
    /// significa algo —el reflejo que te robo todo pega el triple del que no te
    /// robo nada— y el rango entero entra en una vida de 10:
    ///
    ///     robo 0%   -> x0.60 -> daga 3, flecha 2
    ///     robo 40%  -> x1.08 -> daga 5, flecha 4   <- EL DE HOY, exacto
    ///     robo 100% -> x1.80 -> daga 9, flecha 7
    ///
    /// La fila del medio es el ejemplo del pedido, y cae justo sobre los
    /// numeros que el reflejo tiene hoy. O sea: el reflejo de hoy es el que te
    /// robo el 40% de una Sombra al maximo. Robando menos es mas debil que
    /// antes (y antes nacia sin robar nada); robando todo te deja en 1 de
    /// vida de un dagazo.</summary>
    public const float ShadeGainPerShare = 2f;

    /// <summary>Y se pone mas grande, hasta un 30% mas. La Sombra se achica y
    /// el reflejo crece: la energia se fue de un lado al otro y eso tiene que
    /// poder leerse de un vistazo, sin numeros.</summary>
    public const float ShadeGrowth = 0.3f;

    // ====================== LO QUE SE LE VE A LA SOMBRA ======================

    /// <summary>Cuanto se achica la Sombra con el robo al maximo: queda en el
    /// 28% de su tamaño justo antes de desaparecer.</summary>
    public const float BodyShrink = 0.72f;

    /// <summary>Y cuanto se destiñe. No llega a cero: al 100% la Sombra se
    /// apaga del todo (ver `ShadowCloneAbility`), y que el ultimo tramo sea
    /// casi transparente es lo que hace que apagarla no se vea como un pop.</summary>
    public const float BodyFade = 0.9f;

    private static float stolen;
    private static float returning;
    private static Runner runner;

    /// <summary>Cuanta Sombra tienen los espejos ahora mismo, de 0 a 1.</summary>
    public static float Stolen => stolen;

    /// <summary>Lo que le queda de fuerza a la Sombra. Lo multiplica
    /// `ShadowClone.DamageMultiplier`, que es por donde pasan los diez ataques
    /// que la Sombra copia — asi el robo llega a todos sin que ninguno sepa que
    /// existe un espejo.</summary>
    public static float ShadowFactor => Mathf.Clamp01(1f - stolen);

    /// <summary>El tamaño y la transparencia del cuerpo de la Sombra.</summary>
    public static float BodyScaleFactor => 1f - BodyShrink * Mathf.Clamp01(stolen);
    public static float BodyAlphaFactor => 1f - BodyFade * Mathf.Clamp01(stolen);

    /// <summary>Si ya no queda nada que chupar. Lo pregunta
    /// `ShadowCloneAbility` para apagar el cuerpo por la MISMA puerta por la
    /// que lo apaga el librero (ver `shouldShow`): sin Sombra visible,
    /// `IsActive` ya da false y ninguna habilidad la copia. Una condicion
    /// nueva en cada ataque habria sido el mismo efecto escrito diez
    /// veces.</summary>
    public static bool ShadowDrained => stolen >= 0.999f;

    /// <summary>Un espejo pide chupar. Devuelve lo que DE VERDAD pudo: si a la
    /// Sombra ya no le queda, devuelve menos de lo pedido (o cero).
    ///
    /// Que devuelva lo logrado y no lo pedido es lo que mantiene la cuenta
    /// cuadrada con dos espejos chupando a la vez: entre los dos no pueden
    /// sacar mas de una Sombra, y cada uno se lleva lo que alcanzo a
    /// agarrar.</summary>
    public static float Hold(float amount)
    {
        if (amount <= 0f) return 0f;

        EnsureRunner();

        float taken = Mathf.Min(amount, 1f - stolen);
        if (taken <= 0f) return 0f;

        stolen += taken;
        return taken;
    }

    /// <summary>Devolver lo robado, DE A POCO. No baja `stolen` de una: lo
    /// mete en la cola que `Runner` va soltando a lo largo de
    /// `ReturnSeconds`, que es lo que hace que la Sombra se vuelva a inflar en
    /// vez de aparecer entera de golpe.</summary>
    public static void Return(float amount)
    {
        if (amount <= 0f) return;

        EnsureRunner();
        returning = Mathf.Min(stolen, returning + amount);
    }

    /// <summary>Nivel nuevo: la cuenta arranca limpia y SIN animacion. La
    /// devolucion de a poco cuenta algo —"te lo estan devolviendo"— y en un
    /// cuarto nuevo, donde no hay ningun reflejo que lo este devolviendo, eso
    /// seria mentir.</summary>
    public static void Reset()
    {
        stolen = 0f;
        returning = 0f;
        cachedPlayer = null;

        if (runner != null)
        {
            Object.Destroy(runner.gameObject);
            runner = null;
        }
    }

    /// <summary>Cuanto pega un reflejo que lleva `held` de energia encima, como
    /// fraccion de lo que pegaba antes. Ver `ShadeGainPerShare` para la cuenta
    /// y de donde sale el x3.
    ///
    /// Se mide contra `ShadowClone.FullDamageMultiplier` —la fuerza de la
    /// Sombra SIN el robo— y no contra la que le queda, porque si no la cuenta
    /// se muerde la cola: robarle la mitad bajaria el rasero a la mitad y el
    /// mismo robo valdria el doble.</summary>
    public static float ShadeDamageFactor(float held)
    {
        float share = Mathf.Clamp01(held) * ShadowClone.FullDamageMultiplier;
        return ShadeFloorFactor * (1f + ShadeGainPerShare * share);
    }

    public static float ShadeScaleFactor(float held)
    {
        return 1f + ShadeGrowth * Mathf.Clamp01(held) * ShadowClone.FullDamageMultiplier;
    }

    // ====================== LO QUE SE VE ======================

    /// <summary>El negro de la Sombra (el mismo de
    /// `ShadowCloneAbility.silhouetteColor`): lo que el espejo arranca.</summary>
    public static readonly Color ShadowColor = new Color(0.03f, 0.03f, 0.06f, 0.92f);

    /// <summary>Y el morado en el que se convierte al chocar: el de las
    /// Grietas, que es el morado de la magia oscura en todo el juego (ver
    /// `RiftSpriteFactory`, `CurseIconFactory`, `SpawnPointObjective`). Que sea
    /// EXACTAMENTE ese importa: el jugador ya aprendio que ese tono es "algo
    /// del otro lado", y usar un morado parecido pero propio diria que esto es
    /// otra cosa.</summary>
    public static readonly Color VoidPurple = new Color(0.55f, 0.15f, 0.85f);

    /// <summary>Cuantas particulas le tocan a una cantidad de energia, con
    /// tope. Sin el tope, devolver una Sombra entera serian 100 cuadraditos
    /// saliendo juntos: deja de leerse como "esto vuelve" y pasa a tapar la
    /// pantalla justo cuando el jugador necesita ver.</summary>
    public static int MotesFor(float energy, int cap)
    {
        return Mathf.Clamp(Mathf.RoundToInt(energy / MoteEnergy), 1, cap);
    }

    /// <summary>1. EL ROBO. Particulas negras que salen del cuerpo de la
    /// Sombra y chocan contra el cristal, donde revientan en morado.</summary>
    public static void Pull(Vector2 fromShadow, Vector2 toMirror, int motes)
    {
        for (int i = 0; i < motes; i++)
        {
            SiphonMote.Launch(fromShadow + Random.insideUnitCircle * 0.22f,
                toMirror + Random.insideUnitCircle * 0.12f, ShadowColor, VoidPurple,
                false, 0f);
        }
    }

    /// <summary>2. LA CONVERSION, que es el instante que el pedido pide ver:
    /// "justo cuando se transfiera la energia chupada es cuando se genera la
    /// nueva sombra".
    ///
    /// El espejo revienta con todo lo que venia juntando y lo devuelve HECHO
    /// OTRA COSA: lo que sale de vuelta hacia tu Sombra ya es morado, y de ese
    /// morado se arma el reflejo.
    ///
    /// ====================== POR QUE LAS DEVUELVE EN VEZ DE QUEDARSELAS ======================
    ///
    /// Porque el reflejo nace sobre TU Sombra, no en el cristal (ver
    /// `MirrorReflectionShades.TryTrigger`: es una copia de ella, y el cristal
    /// cuelga de un muro donde nada puede caminar). Con el estallido quedandose
    /// en el espejo, la cadena se cortaba a la mitad: la energia entraba, algo
    /// brillaba ahi, y la criatura aparecia tres celdas mas alla sin nada que
    /// la uniera a eso.
    ///
    /// El viaje de vuelta es el eslabon que faltaba. Entra negro, sale morado,
    /// y el morado es lo que se para atras tuyo.</summary>
    public static void Convert(Vector2 atMirror, Vector2 toShadow, float energy)
    {
        ArrowFx.Blast(atMirror, 22, VoidPurple, 0.1f, 0.5f, 3.4f, false);
        ArrowFx.Burst(atMirror, 8, Color.white, 0.07f, 0.22f, 0.3f);

        int motes = MotesFor(energy, 26);
        for (int i = 0; i < motes; i++)
        {
            SiphonMote.Launch(atMirror + Random.insideUnitCircle * 0.18f,
                toShadow, VoidPurple, VoidPurple, false, i * 0.012f);
        }
    }

    /// <summary>3. Y LA VUELTA, cuando el reflejo se deshace: lo robado
    /// regresa a la Sombra, morado al salir y negro al llegar. Es la misma
    /// transferencia al reves y se lee asi sin que nadie la explique.
    ///
    /// LAS ESCALONA EN EL TIEMPO porque la Sombra tarda en volver a crecer
    /// (ver `ReturnSeconds`): soltandolas todas juntas, las particulas
    /// llegaban en un cuarto de segundo y despues la Sombra seguia inflandose
    /// sola durante mas de un segundo, sin nada que lo contara. Escalonadas,
    /// el chorro dura exactamente lo que dura el crecimiento.</summary>
    public static void GiveBack(Vector2 fromShade, float energy)
    {
        int motes = MotesFor(energy, 40);
        float spread = ReturnSeconds * Mathf.Clamp01(energy);

        for (int i = 0; i < motes; i++)
        {
            SiphonMote.Launch(fromShade + Random.insideUnitCircle * 0.3f,
                Vector2.zero, VoidPurple, ShadowColor, true,
                motes > 1 ? spread * i / (motes - 1f) : 0f);
        }
    }

    /// <summary>Adonde vuelve lo robado: la Sombra si esta, y si no el
    /// jugador.
    ///
    /// ====================== POR QUE NO ALCANZA CON `ShadowClone.Position` ======================
    ///
    /// Porque el caso en el que mas importa es justo aquel en el que la Sombra
    /// NO EXISTE. Un reflejo que se llevo el 100% deja al jugador sin Sombra
    /// (ver `ShadowDrained`), y es ese reflejo el que al deshacerse tiene mas
    /// que devolver. Con la Sombra apagada, `ShadowClone.Position` devuelve el
    /// punto donde su cuerpo quedo clavado al apagarse —o Vector2.zero si ni
    /// siquiera hay habilidad registrada—, asi que las particulas volaban al
    /// lugar donde el jugador estaba hace diez segundos, o directamente a la
    /// esquina del mapa.
    ///
    /// El jugador es el destino correcto: la Sombra vive pegada a el y ahi es
    /// donde va a reaparecer cuando termine de devolverse (ver
    /// `ShadowCloneAbility.ResolveShadowPosition`). Las particulas llegan
    /// mientras el cuerpo se vuelve a armar en ese mismo punto.</summary>
    public static Vector2 HomePoint
    {
        get
        {
            if (ShadowClone.Active) return ShadowClone.Position;

            if (cachedPlayer == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null) cachedPlayer = player.transform;
            }

            if (cachedPlayer != null) return cachedPlayer.position;

            return ShadowClone.Position;
        }
    }

    private static Transform cachedPlayer;

    private static void EnsureRunner()
    {
        if (runner != null) return;

        GameObject obj = new GameObject("RoboDeSombra");
        runner = obj.AddComponent<Runner>();
    }

    /// <summary>El reloj de la devolucion. Es un objeto suelto y no vive en la
    /// Sombra a proposito: lo robado tiene que poder volver aunque la Sombra
    /// este apagada en ese momento —que es justamente el caso del robo total,
    /// donde no hay cuerpo que corra ningun Update.</summary>
    private class Runner : MonoBehaviour
    {
        private void Update()
        {
            if (returning <= 0f) return;

            // Proporcional: `ReturnSeconds` es lo que tarda una Sombra ENTERA.
            // Con un tiempo fijo por devolucion, recuperar un 5% tardaria lo
            // mismo que recuperarlo todo y se veria como que no pasa nada.
            float step = Mathf.Min(returning, Time.deltaTime / ReturnSeconds);

            returning -= step;
            stolen = Mathf.Max(0f, stolen - step);
        }
    }
}

/// <summary>
/// Una particula que VIAJA y revienta al llegar.
///
/// ====================== POR QUE NO ALCANZABA `ArrowFx` ======================
///
/// Las de `ArrowFx` nacen donde se les dice y se apagan ahi mismo, con una
/// deriva que se va frenando (ver `ArrowFxParticle`): sirven para un impacto,
/// que es algo que YA paso. Acá hace falta lo contrario — algo que esta
/// pasando, que sale de un lado y llega a otro. Una particula que se apaga a
/// mitad de camino no cuenta ninguna transferencia.
///
/// Usa el MISMO cuadradito que todas las demas (`ArrowFx.SquareSprite`, que es
/// publico justamente para esto) asi que no hay un segundo estilo de particula
/// en el juego: es la de siempre, con otro recorrido.
///
/// ACELERA en vez de ir pareja. Una chispa a velocidad constante se lee como
/// un proyectil, o sea como algo que ALGUIEN TIRO; lo que tiene que leerse es
/// succion, y lo que diferencia a una cosa chupada es que se va mas rapido
/// cuanto mas cerca esta del agujero.
/// </summary>
public class SiphonMote : MonoBehaviour
{
    /// <summary>Cuanto tarda en recorrer el camino, antes de acelerar. Corto a
    /// proposito: el chorro tiene que verse continuo, y una particula que tarda
    /// medio segundo en cruzar dos celdas deja huecos.</summary>
    private const float TravelSeconds = 0.28f;

    /// <summary>Cuanto se arquea el recorrido, en celdas. Un chorro de lineas
    /// perfectamente rectas se lee como un laser; el arco —cada particula con
    /// el suyo, a un lado o al otro— es lo que lo vuelve un remolino.</summary>
    private const float MaxArc = 0.45f;

    private SpriteRenderer sr;
    private Vector2 from;
    private Vector2 to;
    private float arc;
    private float t;
    private Color burstColor;

    /// <summary>Si el destino es la Sombra del jugador, que SE MUEVE. La
    /// vuelta tiene que perseguirla: con un punto fijo, las particulas
    /// aterrizarian donde la Sombra estaba cuando el reflejo murio y el jugador
    /// ya no esta ahi — se veria la energia volviendo a ningun lado.</summary>
    private bool chaseShadow;

    /// <summary>Lo que espera antes de arrancar, invisible. Es lo que permite
    /// soltar un chorro con una sola llamada en vez de una corrutina que lo
    /// vaya goteando — y una corrutina haria falta en alguien que siga vivo, que
    /// es justo lo que el reflejo que acaba de morir no es.</summary>
    private float delay;

    public static void Launch(Vector2 from, Vector2 to, Color body, Color burst,
        bool chaseShadow, float delay)
    {
        GameObject go = new GameObject("ParticulaDeRobo");
        go.transform.position = from;
        go.transform.localScale = Vector3.one * Random.Range(0.075f, 0.13f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ArrowFx.SquareSprite;
        sr.color = body;
        sr.sortingOrder = 12;
        sr.enabled = delay <= 0f;

        SiphonMote mote = go.AddComponent<SiphonMote>();
        mote.sr = sr;
        mote.from = from;
        mote.to = to;
        mote.burstColor = burst;
        mote.chaseShadow = chaseShadow;
        mote.delay = delay;
        mote.arc = Random.Range(-MaxArc, MaxArc);
    }

    private void Update()
    {
        if (delay > 0f)
        {
            delay -= Time.deltaTime;
            if (delay > 0f) return;

            sr.enabled = true;
        }

        // El destino se vuelve a preguntar cada cuadro: la Sombra camina con
        // el jugador, y una vuelta apuntada al punto donde estaba cuando el
        // reflejo murio aterrizaria en el piso vacio que el jugador ya dejo.
        if (chaseShadow) to = ShadowSiphon.HomePoint;

        t += Time.deltaTime / TravelSeconds;

        if (t >= 1f)
        {
            // REVIENTA AL CHOCAR, que es el pedido entero: la particula negra
            // llega al cristal y se abre en moradas. `Blast` y no `Burst`
            // porque las de `Burst` se quedan donde nacieron apagandose, y eso
            // se lee como un golpe recibido, no como algo que se parte.
            ArrowFx.Blast(transform.position, 4, burstColor, 0.07f, 0.26f, 2.6f, false);
            Destroy(gameObject);
            return;
        }

        // Acelerando sobre el final: ver el comentario de la clase.
        float eased = t * t;

        Vector2 straight = Vector2.Lerp(from, to, eased);
        Vector2 side = Vector2.Perpendicular((to - from).normalized);

        // El arco es maximo a mitad de camino y cero en las dos puntas: la
        // particula sale del cuerpo y llega al cristal, no a un costado.
        transform.position = straight + side * (arc * Mathf.Sin(eased * Mathf.PI));

        // Se va encendiendo: lo que llega al espejo tiene que ser lo mas
        // brillante del recorrido, porque es el instante que importa.
        Color c = sr.color;
        c.a = Mathf.Lerp(0.55f, 1f, t);
        sr.color = c;
    }
}
