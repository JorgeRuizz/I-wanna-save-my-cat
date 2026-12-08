using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Agujero negro de la Flecha de Vórtice. Atrae en línea recta a enemigos,
/// aliados convertidos, al jugador y al centro de energía. Los enemigos
/// normales mueren al llegar al núcleo; los jefes quedan contenidos allí hasta
/// que se apaga. El dibujo puede girar, pero los objetivos no orbitan ni rotan.
/// </summary>
public class VortexEffect : MonoBehaviour
{
    /// <summary>Estado de un goblin atrapado. Todo lo que hace falta para
    /// reconstruir su posición exacta en cualquier momento (sin acumular
    /// nada) más lo necesario para devolverle su aspecto original si el
    /// vórtice se apaga antes de tragárselo.</summary>
    private class CaughtGoblin
    {
        public Transform tr;
        public Health health;

        public Vector3 originalScale;
        public Quaternion originalRotation;
        public Vector2 startPosition;
        public bool isBoss;

        public float duration;  // cuánto tarda en ser tragado, en segundos
        public float elapsed;

        // Copia PROPIA de las curvas, con su variación ya aplicada (ver
        // Vortex Variation): si todos compartieran los valores del vórtice,
        // los goblins agarrados a la misma distancia recorrerían exactamente
        // la misma espiral y el grupo giraría como un plato giratorio rígido.
    }

    private class CaughtVictim
    {
        public Transform tr;
        public Health health;
        public Collider2D collider;
        public Rigidbody2D body;
        public EnergyCenterEffects energyCenter;
        public Vector3 originalScale;
        public Vector2 startPosition;
        public float duration;
        public float elapsed;
        public bool originalTrigger;
        public bool originalColliderEnabled;
        public bool originalInvulnerable;
        public bool inputLockAcquired;
    }

    /// <summary>Si al vórtice le queda menos que esto de vida, ya no agarra
    /// goblins nuevos: no alcanzaría a tragárselos y el único resultado sería
    /// encogerlos un segundo y soltarlos, que se ve a medio hacer.</summary>
    private const float MinCaptureLife = 0.45f;

    /// <summary>Colchón entre "termina de tragárselo" y "se apaga el
    /// vórtice", para que la absorción nunca quede cortada justo al final.</summary>
    private const float AbsorbLifeMargin = 0.1f;

    // ====================== DOS VORTICES QUE SE TOCAN SE FUNDEN ======================
    //
    // Pedido: al colisionar, los vortices se unen en uno 1.3 veces mas grande
    // en el punto de la colision, con la vida reiniciada y mas larga que la de
    // uno normal.
    //
    // POR QUE ES MEJOR QUE DEJARLOS SUPERPUESTOS: dos remolinos pisados uno
    // encima del otro no se leen como dos, se leen como un dibujo sucio — y
    // encima pelean por las mismas victimas, cada uno tirando para su centro.
    // Fundidos hay UN centro, UNA espiral y un objeto mas grande que explica
    // solo por que ahora traga mas lejos.
    //
    // HACE FALTA UN REGISTRO PROPIO y no sirve `Physics2D.OverlapCircle`: los
    // vortices NO tienen collider (ver `Setup`, que solo les pone un
    // SpriteRenderer) — son ellos los que preguntan a quien tocaron, no al
    // reves. Es la misma razon por la que `EnemyProjectile` lleva su lista.
    private static readonly List<VortexEffect> live = new List<VortexEffect>();

    /// <summary>Cuanto crece el fundido, y cuanto se le alarga la vida.
    ///
    /// LA VIDA NO SOLO SE REINICIA, TAMBIEN SE ESTIRA (x1.6): reiniciarla sola
    /// haria que fundir dos vortices casi viejos diera uno igual de efimero
    /// que cualquiera, y la fusion dejaria de valer la pena buscarla.</summary>
    private const float MergeScaleFactor = 1.3f;
    /// <summary>Cuanta vida tiene el vortice fusionado, en vidas enteras.
    ///
    /// UNO, o sea "como si hubiera nacido recien", que es lo pedido. Antes era
    /// 1.6 —mas que nuevo— y con fusiones encadenadas un remolino podia durar
    /// bastante mas de lo que nadie habia decidido.</summary>
    private const float MergeLifeFactor = 1f;

    // ====================== LA FUSION, CON ANIMACION ======================
    //
    // EL PEDIDO
    //
    //   "Cuando existan 2 vortices al mismo tiempo estos deben fusionarse
    //    justo en el medio: con animacion acercandose, explotando y formando
    //    un vortice con radio mayor y habiendo recuperado al 100 el tiempo de
    //    vida otra vez como si hubiera nacido un vortice nuevo pero mas
    //    grande. Cuando se genere la fusion explotar en particulas moradas
    //    violentas para que no se note la ilusion al fusionarlos en uno mas
    //    grande, sino que todo pase muy rapido (esta animacion seria la unica
    //    que no debe ser afectada por la camara lenta de los vortices)".
    //
    // ANTES ERA UN CAMBIAZO INSTANTANEO: en un cuadro habia dos remolinos y
    // al siguiente uno mas grande en el medio. Funcionaba, pero se veia el
    // truco.
    //
    // Ahora los dos viajan al punto de encuentro, y AL LLEGAR estalla. El
    // estallido no es decoracion: es lo que tapa el momento exacto en que dos
    // objetos pasan a ser uno. Por eso es violento y por eso es corto.
    //
    // ====================== Y POR QUE VA SIN CAMARA LENTA ======================
    //
    // Es la unica parte que corre con `Time.unscaledDeltaTime`. El Vortice es
    // quien puso el juego en camara lenta (ver `SlowMotion`), asi que su
    // propia fusion se veria al 60% — y un cambiazo en camara lenta es un
    // cambiazo que se ve. El pedido lo dice explicito, y la razon es esa.
    //
    // Mientras dura, los dos sueltan lo que tenian agarrado y no capturan
    // nada: mover el centro con victimas en vuelo las haria saltar, que es el
    // mismo recaudo que `Grow` ya tomaba.

    /// <summary>Lo que tarda el viaje al punto de encuentro. Muy corto: el
    /// pedido pide que "todo pase muy rapido".</summary>
    /// <summary>Como se llama esta muerte.
    ///
    /// Existe porque hay quien necesita RECONOCERLA: el estomago del Slime
    /// reparte distinto su botin segun lo haya matado el Vortice o cualquier
    /// otra cosa (ver `SlimeLootStomach`). Antes era la cadena "Vórtice"
    /// escrita en cuatro lugares, que es como se rompen estas cosas.</summary>
    public const string DeathCauseName = "Vórtice";

    private const float MergeApproachSeconds = 0.16f;

    private bool merging;
    private VortexEffect mergePartner;
    private Vector2 mergeMeeting;
    private Vector2 mergeFrom;
    private Vector2 mergePartnerFrom;
    private float mergeElapsed;

    /// <summary>Techo de crecimiento. Sin el, una lluvia de flechas de
    /// Vortice en el mismo rincon fabricaria un agujero negro del tamanio de
    /// la sala: cada fusion multiplica por 1.3 y eso se va al cielo en cinco
    /// pasos.</summary>
    private const float MaxMergedScale = 3.2f;

    private Vector2 center;
    private float endOfLife;

    /// <summary>Los numeros con los que nacio, para poder rehacer el fundido
    /// con el mismo aspecto pero mas grande.</summary>
    private float baseLifetime;
    private float currentScale;
    private Sprite spriteUsed;
    private Color tintUsed;
    private float killRadiusRatio;

    private float pullRadius;
    private float killRadius;
    private float absorbDuration;
    private float variation;
    private float spinDegreesPerSecond;
    private float minAbsorbScale;

    // ====================== `IVortexSuckable` Y NO `GoblinAI` ======================
    //
    // Lo que el remolino arrastra son cosas que se dejan tragar, no goblins.
    // Antes esto decia `GoblinAI` y el escarabajo de la Grieta quedaba inmune
    // sin que nadie lo hubiera decidido — ver `IVortexSuckable`, que cuenta
    // la historia entera.
    private readonly Dictionary<IVortexSuckable, CaughtGoblin> caught =
        new Dictionary<IVortexSuckable, CaughtGoblin>();
    private readonly List<IVortexSuckable> removeBuffer = new List<IVortexSuckable>();
    private readonly List<CaughtVictim> caughtVictims = new List<CaughtVictim>();
    private readonly Collider2D[] overlapBuffer = new Collider2D[32];

    /// <summary>Un botín del suelo que el remolino está chupando.
    ///
    /// ====================== EL REMOLINO SE LLEVA EL BOTIN ======================
    ///
    /// Pedido: "el vórtice de la flecha vórtice del player también de
    /// tragarse y desaparecer todo el loot del suelo".
    ///
    /// Es el precio de la flecha: abre un agujero que limpia la sala de
    /// enemigos, y se lleva lo que haya tirado en el piso. Antes el remolino
    /// no tocaba el botín, así que un tiro de Vórtice era todo ventaja.
    ///
    /// LA LLAVE NO, y es la única excepción. Pedido en el mismo lote: "ni el
    /// vórtice deberá tragarse la llave en caso de que boss muera durante el
    /// efecto: la llave será llevada al centro del vórtice pero sin morir".
    /// Tiene razón de ser: sin la llave no se cierra el candado y el piso no
    /// se puede terminar, así que tragársela deja la partida sin salida.</summary>
    private sealed class CaughtLoot
    {
        public PickupBase pickup;
        public Transform tr;
        public Vector2 startPosition;
        public Vector3 originalScale;
        public float duration;
        public float elapsed;

        /// <summary>La llave: se arrastra al centro y se queda ahí, entera.
        /// </summary>
        public bool survives;
    }

    private readonly List<CaughtLoot> caughtLoot = new List<CaughtLoot>();

    /// <summary>Qué botín tiene agarrado YA algún remolino.
    ///
    /// Es estática porque pueden haber dos vórtices a la vez (la Sombra tira
    /// su copia, y las Flechas Tridente dejan uno por goblin atravesado): sin
    /// esto, los dos agarrarían la misma moneda y se la tironearían.</summary>
    private static readonly HashSet<PickupBase> lootHeld = new HashSet<PickupBase>();
    private static readonly HashSet<Transform> CapturedSpecialVictims = new HashSet<Transform>();

    public void Setup(float lifetime, float pullRadius, float killRadius, float absorbDuration,
        float variation, Sprite sprite, float scale, float spinDegreesPerSecond,
        Color tintColor, float minAbsorbScale)
    {
        center = transform.position;
        endOfLife = Time.time + lifetime;
        spawnOrder = ++spawnCounter;
        baseLifetime = lifetime;
        currentScale = scale;
        spriteUsed = sprite;
        tintUsed = tintColor;

        this.pullRadius = Mathf.Max(0.01f, pullRadius);
        this.killRadius = Mathf.Clamp(killRadius, 0.01f, this.pullRadius * 0.9f);

        // La proporcion entre los dos radios, para conservarla al crecer.
        killRadiusRatio = this.killRadius / this.pullRadius;
        this.absorbDuration = Mathf.Max(0.05f, absorbDuration);
        this.variation = Mathf.Clamp01(variation);
        this.spinDegreesPerSecond = spinDegreesPerSecond;
        this.minAbsorbScale = minAbsorbScale;

        SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = sprite != null ? sprite : GetFallbackVortexSprite();
        sr.color = tintColor;
        sr.sortingOrder = 5;
        transform.localScale = Vector3.one * scale;

        BuildRings(scale, tintColor);

        // ====================== EL APAGADO MIRA `endOfLife`, NO UN TEMPORIZADOR ======================
        //
        // Aca habia un `Destroy(gameObject, lifetime)`, y con la fusion se
        // volvio una trampa: `Destroy` con retardo NO SE PUEDE CANCELAR —
        // `CancelInvoke` no lo toca, porque no es un `Invoke`. O sea que un
        // vortice fundido, por mucho que se le reiniciara la vida, se moria
        // igual en el instante que le habian programado al nacer: la vida
        // "mas larga" del pedido no habria existido nunca.
        //
        // Mirando `endOfLife` en `Update`, alargar la vida es asignar un
        // numero — que es justo lo que `Grow` necesita hacer.
    }

    // ====================== EL REMOLINO ======================
    //
    // Pedido original: "la animación quiero que sean como círculos
    // cerrándose hacia el centro y volviendo a aparecer en el extremo del
    // vórtice, repitiendo ese movimiento". Eso se hizo con cuatro
    // `LineRenderer`, y el pedido nuevo (L3-17) lo reemplaza por partículas
    // — el porqué está abajo.
    //
    // LO QUE NO CAMBIA: el radio del dibujo SIGUE SIENDO el del tirón, y eso
    // no es decoración — el borde marca exactamente desde dónde el remolino
    // te agarra. Antes de los anillos había un sprite con su propia escala
    // que no decía nada sobre el alcance.
    //
    // ====================== POR QUE CUELGA DE UN HIJO SIN ESCALA ======================
    //
    // El objeto del vórtice está escalado (`vortexScale`, 2.2) para que su
    // sprite se vea del tamaño que se quiere. Un hijo hereda esa escala, así
    // que un radio de 2 saldría dibujado a 4.4. El hijo lleva la escala
    // inversa y entonces sus unidades locales SON unidades de mundo, que es
    // lo que hace falta para poder usar `pullRadius` tal cual.
    // ====================== PARTICULAS, NO ANILLOS ======================
    //
    // Pedido (L3-17): "en vez de círculos con borde de línea perfectamente
    // esféricos animándose hasta hacerse pequeñitos en el centro, mejor
    // reemplazar esas líneas blancas por partículas cuadradas moradas que se
    // generen también formando un círculo y con efecto de imán donde todas
    // las partículas a su tiempo viajan al centro del vórtice (…) así van a
    // parecer partículas siendo absorbidas en vez de líneas blancas que no
    // dan buen feeling".
    //
    // ====================== POR QUE A DESTIEMPO ======================
    //
    // Es la mitad del pedido y la mitad del efecto: "en el círculo de forma
    // aleatoria y muy rápida se generan estas partículas siguiendo la línea
    // del círculo pero con cierto desfase y en posición y tiempos
    // aleatorios". Cuatro anillos repartidos parejo se leen como cuatro
    // aros; un goteo irregular sobre la misma circunferencia se lee como
    // polvo cayendo adentro de un agujero.
    //
    // ====================== Y EL IMAN ======================
    //
    // No viajan a velocidad pareja: ACELERAN al acercarse, que es lo que
    // hace que el centro parezca tirar de ellas. Y giran mientras viajan,
    // cada una desde una rotación propia, así ninguna se lee como un cuadro
    // alineado con la pantalla.
    //
    // EL DIBUJO ES EL DE SIEMPRE: `ArrowFx.SquareSprite`, el mismo píxel
    // cuadrado con el que el juego dibuja todas sus partículas. Lo que no se
    // pudo reusar es el componente (`ArrowFxParticle` va en línea recta a
    // deriva constante, y acá hace falta atracción a un centro que se mueve).

    /// <summary>Cuántas partículas nacen por segundo. Alto: el pedido pide
    /// "muy rápida" y lo que tiene que verse es un flujo, no gotas.</summary>
    private const float MotesPerSecond = 55f;

    /// <summary>Cuánto se desvía del borde el punto donde nace, en fracción
    /// del radio. Sin esto todas salen de la misma circunferencia exacta y
    /// vuelve el aro.</summary>
    private const float SpawnRadiusJitter = 0.12f;

    /// <summary>Lo que tarda en llegar al centro una partícula que nace a un
    /// `pullRadius` de distancia, antes del sorteo. Cada una se aparta de esto
    /// un poco, que es el "a su tiempo" del pedido.
    ///
    /// Es un tiempo POR DISTANCIA, no un tiempo fijo: desde que las partículas
    /// nacen en toda la pantalla, una que sale del borde tiene diez veces más
    /// camino que una que sale del remolino. Con un tiempo fijo, la de lejos
    /// cruzaría la pantalla de un tirón y se leería como una raya, no como
    /// algo que cae.</summary>
    private const float MoteTravelSeconds = 0.75f;

    // ====================== LA INFLUENCIA, EN TODA LA VISTA ======================
    //
    // EL PEDIDO
    //
    //   "Efecto de flechas vórtice debe notarse en toda la view, incluidas las
    //    particulas generandose en toda la view y cayendo al vórtice, el
    //    efecto será más notorio conforme más cerca esté el objeto al vórtice:
    //    mientras más lejos más posible es salir del efecto con caminar, a más
    //    cerca será tanta la atracción que no podrán salirse intentando
    //    caminar hacia la otra dirección contraria al vórtice."
    //
    // ANTES ERA TODO O NADA. Fuera de `pullRadius` no pasaba absolutamente
    // nada, y adentro el jugador quedaba CAPTURADO —con el input bloqueado y
    // arrastrado al centro por una interpolación— sin ninguna posibilidad de
    // pelearla. No había ningún "más cerca tira más": había un borde.
    //
    // Ahora hay una zona de influencia que llega hasta el borde de la pantalla
    // y adentro de ella el tirón CRECE al acercarse. La captura de siempre
    // sigue intacta y sigue siendo el final: esto es lo que pasa ANTES.
    //
    // ====================== NO SE ESCRIBIO UN ARRASTRE NUEVO ======================
    //
    // El juego ya tiene uno: `PlayerController.ApplyCarry`, el de la avalancha
    // y el arpón de la araña. Y no es solo "empujar": parte el input en dos y
    // deja el control LATERAL casi intacto mientras anula el que va contra la
    // corriente (`carryLateralControl` 1.15 y `carryAlongControl` 0.3). O sea
    // que la mecánica de "salirse de costado sí, de frente no" ya estaba
    // escrita y medida. Acá solo se la alimenta con una velocidad que depende
    // de la distancia.
    //
    // Se refresca todos los cuadros y vence sola en `CarryTimeout`: si el
    // vórtice desaparece de cualquier manera, el arrastre se suelta solo.
    //
    // ====================== DONDE DEJA DE PODER ESCAPARSE ======================
    //
    // Caminando en contra, lo que el jugador le puede oponer a la corriente es
    // `carryAlongControl * moveSpeed` = 0.3 * 5 = **1.5 unidades por segundo**
    // (los dos valores salen de la escena, no de los defaults del script).
    // Entonces la cuenta es directa: se escapa mientras el tirón sea menor a
    // eso.
    //
    //   borde de la pantalla -> 0.45  : muy por debajo de 1.5, camina y sale
    //   en `pullRadius`      -> 5.50  : más del triple, no hay forma
    //
    // Con la curva a la quinta (ver `PullCurveExponent`), el cruce por 1.5 cae
    // a 6.2 unidades del centro, con la cámara de la escena (`baseZoom` 7.6,
    // que da una media diagonal de 17.5) y un vórtice de `pullRadius` 2. O
    // sea: desde el 73% de la zona se puede salir caminando, y del último
    // tramo no. Lo mide `Tools/sim_vortice_influencia.py`.

    /// <summary>El tirón justo en el borde de la pantalla. Se tiene que notar
    /// —el pedido pide que el efecto llegue a toda la vista— pero tiene que
    /// perder contra caminar.</summary>
    private const float EdgePull = 0.45f;

    /// <summary>El tirón al llegar al radio de captura. Muy por encima de lo
    /// que el jugador le puede oponer: acá ya no se sale.</summary>
    private const float GripPull = 5.5f;

    /// <summary>Con qué dureza sube el tirón entre esos dos.
    ///
    /// LINEAL NO SIRVE: el punto de no retorno quedaría a 13 unidades, casi
    /// toda la pantalla, y no habría ningún "mientras más lejos más posible
    /// es salir" — habría una pared. Al cubo tampoco alcanzaba: 8.3 unidades,
    /// que con esta cámara es toda la altura de la vista.
    ///
    /// A la quinta el punto de no retorno cae en 6.2 unidades y queda
    /// peleable el 73% de la zona. Vale la pena anotar que 6.2 es casi
    /// exactamente las seis cuadrículas que el pedido del respawn eligió a
    /// ojo: el número que se sentía bien y el que sale de la cuenta son el
    /// mismo. Lo mide `Tools/sim_vortice_influencia.py`.</summary>
    private const float PullCurveExponent = 5f;

    /// <summary>Cámara lenta mientras hay un vórtice vivo.
    ///
    /// El pedido la quiere "no tan lenta como la cam de preview del gameplay
    /// cuando se abre minijuego pero si que se note". Esa es
    /// `CatCodexWindow.SlowMotion` = 0.25. Esto queda bastante por encima y
    /// aún así bien lejos de 1.
    ///
    /// No se toca `Time.timeScale` a mano: va por `GameplayTimeScale`, que es
    /// el que ya arbitra entre la pausa del códice, el Centro y la cinemática
    /// del Gato. Tocarlo por fuera sería pisarle el valor a cualquiera de
    /// ellos.</summary>
    private const float SlowMotion = 0.6f;

    /// <summary>El PISO de a cuántas cuadrículas del vórtice tiene que
    /// reaparecer lo que él mató. Ver `RespawnClearance`, que puede pedir
    /// más.</summary>
    private const int RespawnClearanceCells = 6;

    /// <summary>Cuánto más allá del punto de no retorno se reaparece, cuando
    /// ese punto queda más lejos que las seis cuadrículas. Un 15%: lo justo
    /// para que al recuperar el control el jugador esté del lado en que
    /// caminar sirve, y no exactamente sobre la línea.</summary>
    private const float RespawnClearanceMargin = 1.15f;

    /// <summary>Cuantas direcciones se prueban al apartar un reaparecido.
    ///
    /// Doce son una cada 30 grados: suficiente para rodear un vortice pegado
    /// a una pared o a una esquina sin que el abanico se note caro —esto
    /// corre una vez por muerte, no por cuadro—.</summary>
    private const int RespawnPushTries = 12;

    private PlayerController influenceVictim;

    private Transform swirlHolder;
    private Color swirlTint;
    private float moteTimer;

    private void BuildRings(float scale, Color tintColor)
    {
        GameObject holder = new GameObject("RemolinoDelVortice");
        holder.transform.SetParent(transform, false);

        // La escala inversa: ver el comentario de arriba. Sigue haciendo
        // falta — las partículas también se colocan con `pullRadius`, que
        // está en unidades de mundo.
        float inverse = Mathf.Abs(scale) > 0.0001f ? 1f / scale : 1f;
        holder.transform.localScale = Vector3.one * inverse;

        swirlHolder = holder.transform;
        swirlTint = tintColor;
    }

    /// <summary>Suelta las partículas del cuadro.
    ///
    /// EL NUMERO POR CUADRO SE ACUMULA, no se redondea: a 34 por segundo y 60
    /// cuadros por segundo toca media partícula por cuadro, y redondeando
    /// saldrían 0 o 60. Guardando el resto, el ritmo es el pedido sin
    /// importar a cuántos cuadros vaya el juego.</summary>
    private void TickRings(float dt)
    {
        if (swirlHolder == null) return;

        moteTimer += dt * MotesPerSecond;

        while (moteTimer >= 1f)
        {
            moteTimer -= 1f;
            SpawnMote();
        }
    }

    private void SpawnMote()
    {
        GameObject obj = new GameObject("ParticulaDelVortice");
        obj.transform.SetParent(swirlHolder, false);

        // NACE EN CUALQUIER LADO DE LA PANTALLA, no en el borde del
        // remolino. Es el pedido: que el efecto se note en toda la vista, no
        // solo donde el vórtice ya agarra.
        //
        // El punto se sortea dentro del rectángulo que la cámara está
        // mostrando —el mismo `orthographicSize` por `aspect` que usan la
        // avalancha, la nube y las zonas oscuras— y se guarda como
        // desplazamiento desde el vórtice. `swirlHolder` lleva la escala
        // inversa justamente para que su espacio local sean unidades de
        // mundo, así que esto se puede restar directo.
        Vector3 offset = RandomPointInView() - transform.position;
        offset.z = 0f;

        // El remolino propio no se queda sin polvo: si el sorteo cayó
        // prácticamente encima del centro, se lo empuja al borde del tirón,
        // que es de donde salían todas antes.
        if (offset.sqrMagnitude < 0.0001f)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float radius = pullRadius * Random.Range(1f - SpawnRadiusJitter, 1f);
            offset = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
        }

        obj.transform.localPosition = offset;

        // Y con su propia rotación de salida: cuadrados todos alineados se
        // leen como una grilla.
        obj.transform.localRotation = Quaternion.Euler(0f, 0f,
            Random.Range(0f, 360f));

        obj.transform.localScale = Vector3.one * Random.Range(0.1f, 0.19f);

        SpriteRenderer art = obj.AddComponent<SpriteRenderer>();
        art.sprite = ArrowFx.SquareSprite;
        art.sortingOrder = 6;

        Color ink = swirlTint;
        ink.a = Random.Range(0.55f, 0.95f);
        art.color = ink;

        // EL TIEMPO SALE DE LA DISTANCIA. Una que nace en el borde de la
        // pantalla tarda proporcionalmente más que una que nace en el
        // remolino: con un tiempo fijo, la de lejos cruzaría la pantalla de un
        // tirón. Se acota por abajo para que las que nacen casi encima del
        // centro no desaparezcan en un cuadro.
        float spans = Mathf.Max(0.35f, offset.magnitude / Mathf.Max(0.01f, pullRadius));

        // Cada una con su propia vuelta alrededor del centro, y en su propio
        // sentido: es lo que las separa de un disco que gira entero.
        obj.AddComponent<VortexMote>().Setup(
            MoteTravelSeconds * spans * Random.Range(0.75f, 1.35f),
            Random.Range(-320f, 320f),
            Random.Range(40f, 170f) * (Random.value < 0.5f ? -1f : 1f));
    }

    /// <summary>El jugador, buscado una sola vez.
    ///
    /// Compartido por todos los vortices y por los dos caminos que lo
    /// necesitan —el arrastre y la cuenta del punto de no retorno— porque los
    /// dos corren seguido: el arrastre todos los cuadros y la cuenta una vez
    /// por celda candidata cuando el Centro busca donde reaparecer.</summary>
    private static PlayerController cachedWalker;

    private static PlayerController FindWalker()
    {
        if (cachedWalker != null) return cachedWalker;

        GameObject found = GameObject.FindWithTag("Player");
        cachedWalker = found != null ? found.GetComponent<PlayerController>() : null;

        return cachedWalker;
    }

    /// <summary>Un punto al azar de lo que la cámara está mostrando.
    ///
    /// Mismo criterio que `AvalancheAttack`, `AngryCloud` y `DarkZone`:
    /// `orthographicSize` es la media altura y por `aspect` sale la media
    /// anchura. Sin cámara —una escena de prueba— cae al borde del tirón, que
    /// es lo que se dibujaba antes.</summary>
    private Vector3 RandomPointInView()
    {
        Camera cam = Camera.main;
        if (cam == null) return transform.position;

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        Vector3 eye = cam.transform.position;

        return new Vector3(
            eye.x + Random.Range(-halfWidth, halfWidth),
            eye.y + Random.Range(-halfHeight, halfHeight),
            0f);
    }

    /// <summary>Hasta dónde llega la influencia: la media diagonal de la
    /// vista, para que alcance a cubrirla entera esté el vórtice donde
    /// esté.</summary>
    private float InfluenceReach()
    {
        Camera cam = Camera.main;
        if (cam == null) return pullRadius * 3f;

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;

        return Mathf.Max(pullRadius * 1.5f,
            Mathf.Sqrt(halfWidth * halfWidth + halfHeight * halfHeight));
    }

    /// <summary>El tirón a esta distancia del centro, en unidades por segundo.
    /// Cero fuera de la influencia y por dentro del radio de captura, que ahí
    /// manda la captura de siempre.</summary>
    private float PullSpeedAt(float distance)
    {
        float reach = InfluenceReach();
        if (distance >= reach || distance <= pullRadius) return 0f;

        float t = Mathf.InverseLerp(reach, pullRadius, distance);
        return Mathf.Lerp(EdgePull, GripPull, Mathf.Pow(t, PullCurveExponent));
    }

    /// <summary>Arrastra al jugador hacia el centro, cada vez más fuerte
    /// cuanto más cerca.
    ///
    /// NO toca a nadie que ya esté capturado ni a nadie con la inmunidad de
    /// reaparición puesta: esa inmunidad existe justamente para que el que
    /// acaba de morir pueda alejarse, y arrastrarlo de vuelta mientras dura
    /// sería volver a armar el bucle que el ajuste 3 vino a romper.</summary>
    private void TickInfluence()
    {
        influenceVictim = FindWalker();
        if (influenceVictim == null) return;

        Transform victim = influenceVictim.transform;

        Health health = influenceVictim.GetComponent<Health>();
        bool untouchable = health == null || health.CurrentHealth <= 0
            || RespawnImmunity.IsActiveFor(health)
            || CapturedSpecialVictims.Contains(victim);

        float speed = untouchable
            ? 0f
            : PullSpeedAt(Vector2.Distance(victim.position, center));

        if (speed <= 0f)
        {
            influenceVictim.ReleaseCarry(this);
            return;
        }

        Vector2 toCenter = (center - (Vector2)victim.position).normalized;
        influenceVictim.ApplyCarry(this, toCenter * speed);
    }

    // ====================== DONDE REAPARECE LO QUE MATO ======================
    //
    // EL BUG
    //
    //   "player no deja de caer al vórtice y siendo respawneado por gato en el
    //    vórtice vuelve a matar al player. Cuando player o centro mueran por
    //    vórtice, el respawn debe ser algunas 6 cuadriculas de distancia al
    //    vórtice para no ser jalado de vuelta a el, sino que con la inmunidad
    //    pueda alejarse más antes de perder la inmunidad y volver a sentir el
    //    efecto del vórtice."
    //
    // LA CAUSA es de una línea: quien revive pide "la celda segura más
    // cercana", y segura ahí quiere decir CAMINABLE. La celda donde el vórtice
    // te mató es perfectamente caminable, así que te devolvía exactamente ahí,
    // adentro del mismo vórtice, que te volvía a agarrar apenas se te acababa
    // la inmunidad. Y otra vez.
    //
    // No se arregló tocando `GridRails.IsCellSafe`, que es lo que primero
    // tienta: eso lo usan el hacinamiento de enemigos, el ladrón de losetas,
    // la posición de lectura de los libros y el tutorial, y ninguno de ellos
    // pidió nada. El empujón vive acá, que es quien sabe dónde hay vórtices, y
    // lo llaman los dos caminos que reviven.

    /// <summary>True si este punto está demasiado cerca de algún vórtice vivo
    /// como para dejar a alguien ahí.</summary>
    public static bool IsInsideRespawnClearance(Vector2 world)
    {
        for (int i = 0; i < live.Count; i++)
        {
            VortexEffect v = live[i];
            if (v == null) continue;
            if (Vector2.Distance(world, v.center) < v.RespawnClearanceFor()) return true;
        }

        return false;
    }

    /// <summary>El mismo punto, o uno apartado de los vórtices si hacía falta.
    ///
    /// Se aleja EN LÍNEA RECTA desde el vórtice más cercano y después vuelve a
    /// pedir una celda caminable, para no mandar a nadie adentro de una pared
    /// por escaparle al remolino.</summary>
    public static Vector2 PushOutOfRespawnClearance(Vector2 wanted)
    {
        if (!IsInsideRespawnClearance(wanted)) return wanted;

        // EL QUE MAS INVADE, no el más cercano: con dos vórtices solapados,
        // apartarse del que tiene el centro más próximo puede dejarte adentro
        // del otro, que es más grande. Se elige al que más adentro te tiene.
        VortexEffect closest = null;
        float worst = 0f;
        float clearance = 0f;
        for (int i = 0; i < live.Count; i++)
        {
            VortexEffect v = live[i];
            if (v == null) continue;

            float needed = v.RespawnClearanceFor();
            float invasion = needed - Vector2.Distance(wanted, v.center);
            if (invasion <= worst) continue;

            worst = invasion;
            clearance = needed;
            closest = v;
        }

        if (closest == null) return wanted;

        // Si murió justo encima del centro no hay dirección que sacar del
        // vector: se elige una al azar en vez de dividir por cero.
        Vector2 away = (Vector2)wanted - closest.center;
        away = away.sqrMagnitude < 0.0001f
            ? Random.insideUnitCircle.normalized
            : away.normalized;
        if (away.sqrMagnitude < 0.0001f) away = Vector2.right;

        float reach = clearance * 1.05f;

        if (!GridRails.Ready) return closest.center + away * reach;

        // ============ EN ABANICO, Y NUNCA FUERA DEL MAPA ============
        //
        // EL BUG: "por un bug con las flechas vortice estoy respawneando
        // afuera del mapa, me respawnea gato y vuelvo a morir sin poder
        // meterme al mapa otra vez".
        //
        // Se empujaba EN LINEA RECTA seis o siete celdas desde el vortice.
        // Con el vortice cerca de un borde, esa recta sale del mapa — y el
        // rescate no salvaba, porque `FindNearestWalkable` busca 8 celdas
        // alrededor del destino y, si no encuentra nada, DEVUELVE EL PUNTO
        // TAL CUAL. O sea que el punto de afuera volvia intacto y ahi
        // reaparecian el mago y el gato.
        //
        // Ahora la direccion ideal es solo el PRIMER intento: si cae fuera
        // del piso, se abre en abanico alrededor del vortice hasta encontrar
        // una celda que exista. Un vortice pegado al borde te aparta por el
        // costado, no hacia afuera.
        float baseDeg = Mathf.Atan2(away.y, away.x) * Mathf.Rad2Deg;

        for (int i = 0; i < RespawnPushTries; i++)
        {
            // 0, +30, -30, +60, -60... Se prueba primero lo mas parecido a
            // la direccion ideal y se va abriendo.
            float deg = baseDeg + ((i + 1) / 2) * (360f / RespawnPushTries)
                * (i % 2 == 1 ? 1f : -1f);
            Vector2 dir = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad),
                Mathf.Sin(deg * Mathf.Deg2Rad));

            Vector2 candidate = GridRails.NearestSafeCellCenter(
                closest.center + dir * reach);

            if (!GridRails.IsInsideMap(candidate)) continue;
            if (!GridRails.IsCellSafe(candidate)) continue;
            if (IsInsideRespawnClearance(candidate)) continue;

            return candidate;
        }

        // ULTIMO RECURSO: una celda que exista cerca de donde murio, aunque
        // quede adentro del alcance del vortice.
        //
        // ES EL MAL MENOR, Y NO ESTA DE MAS DECIR POR QUE. Reaparecer cerca
        // del remolino es recuperable: se reaparece con inmunidad y se puede
        // caminar hacia afuera. Reaparecer FUERA DEL MAPA no se arregla
        // jugando — es el bucle reportado. Entre los dos, siempre el piso.
        Vector2 nearDeath = GridRails.NearestSafeCellCenter(wanted);

        return GridRails.IsInsideMap(nearDeath) && GridRails.IsCellSafe(nearDeath)
            ? nearDeath
            : wanted;
    }

    /// <summary>La distancia a la que este vórtice deja de poder pelearse
    /// caminando: donde su tirón iguala a lo que el jugador le puede oponer.
    ///
    /// NO ESTA ESCRITA, SE DESPEJA. Lo que el jugador opone caminando de
    /// frente es `WalkSpeed * CarryAlongControl` (ver `PlayerController`), y
    /// el tirón a una distancia es `Lerp(EdgePull, GripPull, t^n)`. Igualar
    /// las dos y despejar `t` da el punto exacto, y como sale de los valores
    /// de verdad —los de la escena, no los defaults— sigue siendo correcto si
    /// alguien cambia la velocidad del jugador, el zoom de la cámara o el
    /// radio del vórtice.</summary>
    private float NoReturnDistance()
    {
        PlayerController walker = FindWalker();

        // El 1.5 del respaldo es el valor de la escena (5 por 0.3) escrito
        // para el caso en que todavia no haya jugador en la escena.
        float counterWalk = walker != null
            ? walker.WalkSpeed * walker.CarryAlongControl
            : 1.5f;

        // Debajo del tirón del borde no hay punto de no retorno: se puede
        // caminar contra el vórtice desde cualquier lado de la pantalla.
        if (counterWalk >= GripPull) return pullRadius;
        if (counterWalk <= EdgePull) return InfluenceReach();

        float share = (counterWalk - EdgePull) / (GripPull - EdgePull);
        float t = Mathf.Pow(share, 1f / PullCurveExponent);

        return Mathf.Lerp(InfluenceReach(), pullRadius, t);
    }

    /// <summary>A qué distancia de ESTE vórtice se puede dejar a alguien que
    /// acaba de revivir.
    ///
    /// EL PEDIDO DICE SEIS CUADRICULAS, y seis cuadrículas es el piso. Pero
    /// seis quedan JUSTO en el filo: con la cámara de la escena
    /// (`baseZoom` 7.6) el punto de no retorno de un vórtice de radio 2 queda
    /// en 6.2 unidades, apenas más lejos que las seis celdas. Reaparecer ahí cumpliría
    /// el número al pie de la letra y no cumpliría nada de lo que el pedido
    /// quiere: el jugador volvería a aparecer adentro de la zona de la que ya
    /// no se puede salir caminando, que es exactamente el bucle que esto vino
    /// a romper.
    ///
    /// Así que se reaparece en la mayor de las dos. El número del pedido se
    /// respeta como mínimo y la intención se respeta siempre.</summary>
    private float RespawnClearanceFor()
    {
        // CACHEADA POR CUADRO, y no por prolijidad: el Centro pregunta esto
        // UNA VEZ POR CELDA CANDIDATA mientras busca donde reaparecer —hasta
        // 169 celdas en su anillo de radio 6— y la cuenta de adentro busca al
        // jugador por tag y le pide componentes. Sin el cache, revivir al
        // Centro hacia cientos de busquedas en un solo cuadro.
        if (clearanceFrame == Time.frameCount) return clearanceCached;

        clearanceFrame = Time.frameCount;
        clearanceCached = Mathf.Max(RespawnClearanceCells * GridRails.CellWorldSize,
            NoReturnDistance() * RespawnClearanceMargin);

        return clearanceCached;
    }

    private int clearanceFrame = -1;
    private float clearanceCached;

    private void OnEnable()
    {
        if (!live.Contains(this)) live.Add(this);
        RefreshSlowMotion();
    }

    private void OnDisable()
    {
        // Si este conducia una fusion y se va antes de terminarla, el otro no
        // puede quedarse quieto para siempre esperando un viaje que ya nadie
        // mueve.
        if (mergePartner != null)
        {
            mergePartner.merging = false;
            mergePartner = null;
        }
        merging = false;

        live.Remove(this);
        if (influenceVictim != null) influenceVictim.ReleaseCarry(this);
        GameplayTimeScale.Release(this);
        RefreshSlowMotion();
    }

    /// <summary>Pide la cámara lenta mientras quede al menos un vórtice.
    ///
    /// LA PIDE UNO SOLO, el primero de la lista, y no cada uno la suya:
    /// `GameplayTimeScale` MULTIPLICA las peticiones, así que dos vórtices
    /// pidiendo 0.6 dejarían el juego en 0.36 —casi parado— y tres en 0.22,
    /// más lento que el códice. Y los vórtices se juntan de a varios: el
    /// efecto tiene su propia fusión.</summary>
    private static void RefreshSlowMotion()
    {
        for (int i = 1; i < live.Count; i++)
            if (live[i] != null) GameplayTimeScale.Release(live[i]);

        if (live.Count > 0 && live[0] != null)
            GameplayTimeScale.RequestMultiplier(live[0], SlowMotion);
    }

    /// <summary>Busca otro vortice encima y, si lo hay, se lo come.
    ///
    /// EL QUE SE QUEDA ES EL MAS VIEJO, y no es un detalle: el mas joven es el
    /// que acaba de aparecer, asi que fundirlo HACIA el viejo hace que el
    /// remolino que el jugador ya estaba mirando crezca, en vez de que
    /// desaparezca y aparezca otro en su lugar. Lo unico que se mueve es el
    /// centro, al punto medio — que es "el medio de la colision" del pedido.</summary>
    private void TryMerge()
    {
        for (int i = live.Count - 1; i >= 0; i--)
        {
            VortexEffect other = live[i];
            if (other == null || other == this) continue;

            // Solo el mas viejo absorbe: asi la pareja se resuelve una sola
            // vez y no se fusionan el uno al otro en el mismo cuadro.
            if (other.spawnOrder < spawnOrder) continue;

            // ====================== SIEMPRE, ESTEN DONDE ESTEN ======================
            //
            // Antes se exigia que se estuvieran tocando. El encargo nuevo pide
            // que haya UN SOLO vortice a la vez, asi que la distancia dejo de
            // importar: el segundo que aparezca viaja hasta el primero y se
            // funden, lo lejos que sea.
            //
            // No se descarta el segundo disparo ni se le niega el vortice al
            // jugador: lo que pasa es que el remolino que ya estaba CRECE y
            // vuelve a nacer entero, que es lo que la fusion ya hacia cuando
            // coincidian cerca. Disparar de nuevo sigue valiendo la pena.

            // ARRANCA EL VIAJE, no la fusion. El cambiazo pasa al final,
            // tapado por el estallido (ver el comentario de arriba).
            if (other.merging) continue;

            merging = true;
            other.merging = true;

            mergePartner = other;
            mergeMeeting = (center + other.center) * 0.5f;
            mergeFrom = center;
            mergePartnerFrom = other.center;
            mergeElapsed = 0f;

            // Las victimas se sueltan ya: los dos centros se van a mover, y
            // lo que esta en vuelo gira alrededor de ellos.
            ReleaseEveryone();
            other.ReleaseEveryone();
            return;
        }
    }

    /// <summary>Mueve el remolino sin tocar nada mas. Durante la fusion los
    /// dos centros viajan, y `center` es lo que todo el efecto consulta.</summary>
    private void MoveTo(Vector2 where)
    {
        center = where;
        transform.position = new Vector3(where.x, where.y, transform.position.z);
    }

    /// <summary>Un cuadro del viaje al punto de encuentro.
    ///
    /// Lo conduce el que absorbe, y mueve a los dos: si cada uno llevara su
    /// propio reloj podrian llegar en cuadros distintos y el estallido taparia
    /// solo a uno.</summary>
    private void AdvanceMerge()
    {
        // SIN ESCALAR: ver el comentario de la fusion.
        mergeElapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(mergeElapsed / MergeApproachSeconds);

        // Aceleran al acercarse, como si se atrajeran entre ellos. Es la
        // misma curva que usan las particulas del remolino.
        float eased = t * t;

        MoveTo(Vector2.Lerp(mergeFrom, mergeMeeting, eased));
        if (mergePartner != null)
            mergePartner.MoveTo(Vector2.Lerp(mergePartnerFrom, mergeMeeting, eased));

        if (t < 1f) return;

        // ====================== EL ESTALLIDO ======================
        //
        // Acá pasa el cambiazo, y por eso el estallido va ANTES de tocar nada:
        // lo que el jugador ve en ese cuadro es el violeta, no la sustitucion.
        ArrowFx.Blast(mergeMeeting, 54, tintUsed, 0.21f, 0.36f, 14f, true);
        ArrowFx.Blast(mergeMeeting, 22, tintUsed, 0.3f, 0.22f, 7f, true);

        if (mergePartner != null)
        {
            mergePartner.merging = false;
            mergePartner.ReleaseEveryone();
            Destroy(mergePartner.gameObject);
            mergePartner = null;
        }

        merging = false;
        Grow(mergeMeeting);
    }

    /// <summary>Crece, se muda al punto de encuentro y revive.</summary>
    private void Grow(Vector2 meeting)
    {
        // Las victimas en vuelo giran alrededor de `center`; moverlo sin
        // soltarlas las haria saltar. Se sueltan y el vortice las vuelve a
        // capturar enseguida desde su nueva posicion.
        ReleaseEveryone();

        center = meeting;
        transform.position = new Vector3(meeting.x, meeting.y, transform.position.z);

        currentScale = Mathf.Min(MaxMergedScale, currentScale * MergeScaleFactor);
        pullRadius *= MergeScaleFactor;
        killRadius = pullRadius * killRadiusRatio;

        transform.localScale = Vector3.one * currentScale;

        // Nace de nuevo: la vida vuelve al 100%. Ver `MergeLifeFactor`.
        endOfLife = Time.time + baseLifetime * MergeLifeFactor;

        // El estallido ya lo dio `AdvanceMerge`, y mucho mas fuerte. Lo que
        // queda aca es el soplido del remolino nuevo abriendose a su tamanio.
        ArrowFx.Blast(meeting, 18, tintUsed, 0.15f, 0.3f, pullRadius * 3.2f, true);
    }

    /// <summary>Cuantos vortices nacieron antes que este. Decide quien absorbe
    /// a quien (ver `TryMerge`).</summary>
    private int spawnOrder;
    private static int spawnCounter;

    private void Update()
    {
        // Solo el giro visual del remolino vive acá — puramente estético. El
        // arrastre vive en FixedUpdate para correr en el mismo reloj que la
        // física del goblin (aunque, a diferencia de antes, ahora la espiral
        // daría igual con cualquier paso de tiempo: la posición sale de una
        // fórmula cerrada, no de ir integrando).
        transform.Rotate(0f, 0f, spinDegreesPerSecond * Time.deltaTime);

        // ====================== Y EL POLVO NO LO ACOMPAÑA ======================
        //
        // `swirlHolder` es hijo del vortice, asi que la linea de arriba lo
        // arrastraba: TODAS las particulas giraban juntas, clavadas unas a
        // otras, como si fueran un dibujo pintado sobre un disco que da
        // vueltas. Es lo que se reporto —"giran como todas juntas al mismo
        // tiempo"— y era verdad: era UNA sola rotacion, no cien.
        //
        // Girandolo al reves queda quieto en el mundo, y cada particula pasa
        // a girar con la suya (ver `VortexMote`). El remolino sigue dando
        // vueltas; lo que deja de hacerlo es el polvo en bloque.
        if (swirlHolder != null)
        {
            swirlHolder.Rotate(0f, 0f, -spinDegreesPerSecond * Time.deltaTime);
        }

        // LA FUSION MANDA mientras dura: el remolino no tira de nadie ni se
        // apaga a mitad del viaje. Son 0.16 segundos.
        if (merging)
        {
            if (influenceVictim != null) influenceVictim.ReleaseCarry(this);
            if (mergePartner != null || mergeElapsed > 0f) AdvanceMerge();
            return;
        }

        TickRings(Time.deltaTime);
        TickInfluence();

        // Y el apagado, que ahora vive aca (ver el comentario en `Setup`).
        if (Time.time >= endOfLife)
        {
            ReleaseEveryone();
            Destroy(gameObject);
        }
    }

    private void FixedUpdate()
    {
        // Mientras viajan al punto de encuentro no agarran nada: los dos
        // centros se estan moviendo y lo que capturaran saltaria con ellos.
        if (merging) return;

        // VA PRIMERO: si este cuadro hay una fusion, conviene capturar ya con
        // el centro y el radio nuevos en vez de hacerlo dos veces.
        TryMerge();

        CaptureNewGoblins();
        AdvanceCaughtGoblins(Time.fixedDeltaTime);
        CapturePlayerAndEnergyCenter();
        AdvanceCaughtVictims(Time.fixedDeltaTime);
        CaptureNewLoot();
        AdvanceCaughtLoot(Time.fixedDeltaTime);
    }

    /// <summary>Busca goblins nuevos dentro del radio y los engancha a la
    /// espiral. A los que ya están atrapados ni los mira: una vez enganchado,
    /// el goblin sigue su trayectoria hasta el final aunque ésta lo lleve
    /// momentáneamente fuera del radio.</summary>
    private void CaptureNewGoblins()
    {
        float lifeLeft = endOfLife - Time.time;
        if (lifeLeft <= MinCaptureLife) return;

        int count = Physics2D.OverlapCircleNonAlloc(center, pullRadius, overlapBuffer);
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = overlapBuffer[i];
            if (hit == null) continue;

            // `GetComponentInParent` y no `GetComponent`: hay bichos que
            // llevan su collider en un hijo (el pecho del jefe), y con la
            // version de antes el remolino los dejaba pasar.
            IVortexSuckable goblin = hit.GetComponentInParent<IVortexSuckable>();
            if (goblin == null || caught.ContainsKey(goblin)) continue;

            // Otro vórtice ya lo tiene: no se lo robamos (si no, guardaríamos
            // como "original" un tamaño que ya viene encogido por el otro).
            if (goblin.IsVortexCaught) continue;

            // Y LA INMUNIDAD DE REAPARICION SE RESPETA, igual que en el
            // camino del jugador y del Centro, que ya la miraban. Acá no, y
            // por eso algo que acababa de revivir podía ser tragado otra vez
            // antes de poder moverse.

            // La vida y el transform salen DEL BICHO, no del collider que
            // lo delato: si el collider es de un hijo, su `transform` es el
            // del hijo y la espiral arrastraria una parte sola.
            Component body = goblin as Component;
            if (body == null) continue;

            Health health = body.GetComponent<Health>();
            if (health != null && RespawnImmunity.IsActiveFor(health)) continue;
            if (health == null || health.CurrentHealth <= 0
                || RespawnImmunity.IsActiveFor(health)) continue;

            Transform tr = body.transform;
            Vector2 offset = (Vector2)tr.position - center;
            float dist = offset.magnitude;
            bool isBoss = body.GetComponentInParent<LastStandBossIdentity>() != null;

            if (dist <= killRadius && !isBoss)
            {
                // Ya estaba prácticamente encima del centro: se lo traga de
                // una, no hay espiral que valga la pena dibujar. Chance de
                // loot en 1 (garantizada) — el Vórtice ya no se queda con
                // nada de lo que suelta cada goblin que absorbe.
                goblin.KillWithReducedLoot(1f, "Vórtice", true, true);
                continue;
            }

            // Un goblin que entra pegado al centro no puede tardar lo mismo
            // ni dar las mismas vueltas que uno que entra por el borde: si
            // no, el de adentro tendría que girar a una velocidad absurda
            // para meter las mismas vueltas en un círculo mucho más chico.
            // Escalando las dos cosas con qué tan lejos entró, la velocidad
            // angular se siente pareja para todos.
            float entryT = Mathf.Clamp01(dist / pullRadius);
            float reach = Mathf.Lerp(0.55f, 1f, entryT);

            // Cada goblin se lleva su propia versión de las curvas, apenas
            // corrida al azar (ver Vortex Variation). Sin esto, dos goblins
            // agarrados a la misma distancia recorren espirales IDÉNTICAS y
            // arrancan en el mismo paso de física: el grupo entero gira como
            // un plato giratorio, manteniendo la misma separación entre todos
            // de principio a fin, y se ve claramente hecho a máquina.
            //
            // Lo que más rompe ese efecto es la variación en `turns`, porque
            // es lo que les da velocidades angulares distintas: con ±12% sobre
            // 2.4 vueltas se separan unos ±100° a lo largo del recorrido, así
            // que dejan de moverse en bloque enseguida. La variación en
            // `duration` desincroniza CUÁNDO cae cada uno, y la de `dive`,
            // cuándo se zambulle cada uno hacia adentro.
            float duration = Jitter(absorbDuration * reach, 0.30f);

            // El recorte a la vida que le queda al vórtice va DESPUÉS de la
            // variación, para que la garantía de "siempre termina de caer
            // antes de que se apague" siga valiendo pase lo que pase.
            duration = Mathf.Min(duration, lifeLeft - AbsorbLifeMargin);
            if (duration < 0.05f) continue;

            goblin.EnterVortex();

            caught[goblin] = new CaughtGoblin
            {
                tr = tr,
                health = health,
                originalScale = tr.localScale,
                originalRotation = tr.rotation,
                startPosition = tr.position,
                isBoss = isBoss,
                duration = duration,
                elapsed = 0f
            };
        }
    }

    /// <summary>Corre un valor al azar hacia arriba o hacia abajo, como mucho
    /// un `spread` (fracción del valor) escalado por Vortex Variation. Con
    /// Variation en 0 devuelve el valor tal cual, así que se puede apagar toda
    /// la variación de un solo campo y volver al movimiento perfectamente
    /// determinista si alguna vez hace falta depurar algo.</summary>
    private float Jitter(float value, float spread)
    {
        if (variation <= 0f) return value;

        float amount = spread * variation;
        return value * Random.Range(1f - amount, 1f + amount);
    }

    /// <summary>Avanza un paso la espiral de cada goblin atrapado. Acá está
    /// toda la matemática del efecto, y es deliberadamente aburrida: no hay
    /// fuerzas ni velocidades, solo evaluar la trayectoria en el instante que
    /// toca.</summary>
    private void AdvanceCaughtGoblins(float dt)
    {
        if (caught.Count == 0) return;

        removeBuffer.Clear();

        foreach (KeyValuePair<IVortexSuckable, CaughtGoblin> pair in caught)
        {
            IVortexSuckable goblin = pair.Key;
            CaughtGoblin s = pair.Value;

            // Lo destruyeron, o lo mató algo que se saltea la invulnerabilidad
            // (Health.Kill directo) mientras giraba: soltamos la referencia y
            // listo, no hay nada que restaurar sobre un muerto.
            if (goblin == null || s.tr == null || s.health == null || s.health.CurrentHealth <= 0
                || RespawnImmunity.IsActiveFor(s.health))
            {
                if (goblin != null && s.health != null && s.health.CurrentHealth > 0)
                    ReleaseGoblin(goblin, s);
                removeBuffer.Add(goblin);
                continue;
            }

            s.elapsed += dt;
            float p = Mathf.Clamp01(s.elapsed / s.duration);

            float progress = p * p;
            Vector2 pos = Vector2.Lerp(s.startPosition, center, progress);
            goblin.MoveWhileVortexCaught(pos);

            // Se encoge de forma continua durante el trayecto hacia el centro.
            s.tr.localScale = s.originalScale * Mathf.Lerp(1f, minAbsorbScale, progress);

            // El vórtice inmoviliza a los jefes, pero no los mata. Al alcanzar
            // el núcleo quedan sujetos en el centro y se liberan junto con el
            // resto de atrapados cuando termina o se destruye este efecto.
            if (s.isBoss && (Vector2.Distance(pos, center) <= killRadius || p >= 1f))
            {
                goblin.MoveWhileVortexCaught(center);
                s.tr.localScale = s.originalScale * minAbsorbScale;
                continue;
            }

            // Dos condiciones de "tragado", y las dos están garantizadas: el
            // radio baja siempre y llega a 0 en p=1. Se chequea el radio
            // además del progreso para que muera apenas entra al Kill Radius
            // (y no siga girando de chiquito que está) — antes esto era un
            // muestreo que se podía saltear de largo, con pasos de 0.36
            // unidades sobre un radio de muerte de 0.35.
            if (Vector2.Distance(pos, center) <= killRadius || p >= 1f)
            {
                removeBuffer.Add(goblin);

                // Chance de loot en 1 (garantizada) — mismo motivo que en
                // CaptureNewGoblins más arriba.
                goblin.KillWithReducedLoot(1f, "Vórtice", true, true);

                // ====================== NADIE SALE DE LA LISTA SIN SOLTARSE ======================
                //
                // Esto daba por hecho que el Kill funciona siempre, y de ahi
                // salia un bicho encogido, quieto e inmatable: atrapar le
                // pone `IsInvulnerable`, achica su escala y le congela la
                // IA, y todo eso lo deshace `ReleaseGoblin` — que no se
                // llamaba nunca por este camino.
                //
                // Mientras el Kill no se descarte, el muerto no necesita que
                // le restauren nada. Pero si sobrevive —porque algo lo
                // protege, porque su tipo maneja su propia muerte— tiene que
                // volver a la normalidad en vez de quedarse en el limbo.
                if (goblin != null && s.health != null && s.health.CurrentHealth > 0)
                    ReleaseGoblin(goblin, s);
            }
        }

        foreach (IVortexSuckable g in removeBuffer) caught.Remove(g);
    }

    /// <summary>Agarra el botín que esté suelto adentro del radio.</summary>
    private void CaptureNewLoot()
    {
        float lifeLeft = endOfLife - Time.time;
        if (lifeLeft <= MinCaptureLife) return;

        int count = Physics2D.OverlapCircleNonAlloc(center, pullRadius, overlapBuffer);
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = overlapBuffer[i];
            if (hit == null) continue;

            PickupBase pickup = hit.GetComponentInParent<PickupBase>();
            if (pickup == null || lootHeld.Contains(pickup)) continue;

            // APAGADO QUIERE DECIR QUE YA NO ES DE NADIE: lo tiene una panza
            // de Slime, se lo llevó la mesa de dados, o está a mitad de ser
            // recogido. Tironearlo sería dos cosas moviendo lo mismo.
            if (!pickup.enabled || pickup.transform.parent != null) continue;

            Transform tr = pickup.transform;
            float distance = Vector2.Distance(tr.position, center);

            float reach = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(distance / pullRadius));
            float duration = Mathf.Min(Jitter(absorbDuration * reach, 0.25f),
                lifeLeft - AbsorbLifeMargin);
            if (duration < 0.05f) continue;

            // Se le corta el vuelo y se lo saca de juego mientras gira: si no,
            // el imán del botín seguiría llevándolo hacia el jugador al mismo
            // tiempo que el remolino lo trae al centro.
            pickup.CancelScatter();
            pickup.enabled = false;

            caughtLoot.Add(new CaughtLoot
            {
                pickup = pickup,
                tr = tr,
                startPosition = tr.position,
                originalScale = tr.localScale,
                duration = duration,
                elapsed = 0f,
                survives = pickup is LockKeyPickup,
            });

            lootHeld.Add(pickup);
        }
    }

    private void AdvanceCaughtLoot(float dt)
    {
        for (int i = caughtLoot.Count - 1; i >= 0; i--)
        {
            CaughtLoot loot = caughtLoot[i];

            if (loot.pickup == null || loot.tr == null)
            {
                caughtLoot.RemoveAt(i);
                continue;
            }

            loot.elapsed += dt;
            float p = Mathf.Clamp01(loot.elapsed / loot.duration);

            // El mismo tirón que los goblins: acelera hacia el centro en vez
            // de ir parejo, que es lo que lo hace ver como succión.
            float progress = p * p;
            loot.tr.position = Vector2.Lerp(loot.startPosition, center, progress);

            if (!loot.survives)
                loot.tr.localScale = loot.originalScale
                    * Mathf.Lerp(1f, minAbsorbScale, progress);

            if (p < 1f && Vector2.Distance(loot.tr.position, center) > killRadius) continue;

            if (loot.survives)
            {
                // La llave llega al centro y se queda ahí, de su tamaño y
                // recogible. Se suelta del remolino para que no la siga
                // arrastrando si el jugador la mueve.
                loot.tr.position = center;
                ReleaseLoot(loot);
                caughtLoot.RemoveAt(i);
                continue;
            }

            lootHeld.Remove(loot.pickup);
            caughtLoot.RemoveAt(i);

            ArrowFx.Burst(center, 6, tintUsed, 0.08f, 0.22f, killRadius * 0.6f);
            Destroy(loot.pickup.gameObject);
        }
    }

    /// <summary>Lo suelta entero: el tamaño y el color salen del embudo de
    /// `PickupBase`, que los sabe de antes de que nadie lo encogiera.</summary>
    private static void ReleaseLoot(CaughtLoot loot)
    {
        if (loot == null) return;

        lootHeld.Remove(loot.pickup);

        if (loot.pickup == null) return;
        loot.pickup.RestoreAppearance();
    }

    private void CapturePlayerAndEnergyCenter()
    {
        float lifeLeft = endOfLife - Time.time;
        if (lifeLeft <= MinCaptureLife) return;

        int count = Physics2D.OverlapCircleNonAlloc(center, pullRadius, overlapBuffer);
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = overlapBuffer[i];
            if (hit == null || hit.GetComponentInParent<IVortexSuckable>() != null) continue;

            EnergyCenterEffects energyCenter = hit.GetComponentInParent<EnergyCenterEffects>();
            PlayerController player = hit.GetComponentInParent<PlayerController>();
            bool isCenter = energyCenter != null && energyCenter.CompareTag("EnergyCenter");
            bool isPlayer = player != null || hit.CompareTag("Player") || hit.transform.root.CompareTag("Player");
            if (!isCenter && !isPlayer) continue;

            Transform target = isCenter
                ? energyCenter.transform
                : (player != null ? player.transform : hit.transform.root);
            if (CapturedSpecialVictims.Contains(target)) continue;

            Health health = target.GetComponent<Health>();
            if (health == null) health = hit.GetComponentInParent<Health>();
            if (health == null || health.CurrentHealth <= 0
                || RespawnImmunity.IsActiveFor(health)) continue;
            target = health.transform;

            Vector2 start = target.position;
            float distance = Vector2.Distance(start, center);
            if (distance <= killRadius)
            {
                health.Kill(DeathCauseName);
                continue;
            }

            if (isCenter && !energyCenter.BeginVortexSuction()) continue;

            float reach = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(distance / pullRadius));
            float duration = Mathf.Min(Jitter(absorbDuration * reach, 0.2f), lifeLeft - AbsorbLifeMargin);
            if (duration < 0.05f)
            {
                if (isCenter) energyCenter.EndVortexSuction();
                continue;
            }

            CaughtVictim victim = new CaughtVictim
            {
                tr = target,
                health = health,
                collider = hit,
                body = target.GetComponent<Rigidbody2D>(),
                energyCenter = isCenter ? energyCenter : null,
                originalScale = target.localScale,
                startPosition = start,
                duration = duration,
                originalTrigger = hit.isTrigger,
                originalColliderEnabled = hit.enabled,
                originalInvulnerable = health.IsInvulnerable,
            };

            if (isPlayer)
            {
                PlayerInputLock.Acquire();
                victim.inputLockAcquired = true;
            }

            health.IsInvulnerable = true;
            hit.isTrigger = true;
            if (victim.body != null) victim.body.velocity = Vector2.zero;
            CapturedSpecialVictims.Add(target);
            caughtVictims.Add(victim);
        }
    }

    private void AdvanceCaughtVictims(float dt)
    {
        for (int i = caughtVictims.Count - 1; i >= 0; i--)
        {
            CaughtVictim victim = caughtVictims[i];
            if (victim.tr == null || victim.health == null || victim.health.CurrentHealth <= 0
                || RespawnImmunity.IsActiveFor(victim.health))
            {
                ReleaseVictim(victim, restoreCollider: victim.health != null && victim.health.CurrentHealth > 0);
                caughtVictims.RemoveAt(i);
                continue;
            }

            victim.elapsed += dt;
            float p = Mathf.Clamp01(victim.elapsed / victim.duration);
            float progress = p * p;
            Vector2 position = Vector2.Lerp(victim.startPosition, center, progress);
            victim.tr.position = new Vector3(position.x, position.y, victim.tr.position.z);
            victim.tr.localScale = victim.originalScale * Mathf.Lerp(1f, minAbsorbScale, progress);
            if (victim.body != null) victim.body.velocity = Vector2.zero;
            if (victim.energyCenter != null) victim.energyCenter.MoveWhileVortexSucked(position);

            if (p < 1f && Vector2.Distance(position, center) > killRadius) continue;

            ReleaseVictim(victim, restoreCollider: true);
            victim.tr.localScale = victim.originalScale;
            victim.health.Kill(DeathCauseName);
            caughtVictims.RemoveAt(i);
        }
    }

    private static void ReleaseVictim(CaughtVictim victim, bool restoreCollider)
    {
        if (victim == null) return;

        if (victim.energyCenter != null) victim.energyCenter.EndVortexSuction();
        if (victim.tr != null) victim.tr.localScale = victim.originalScale;
        if (victim.health != null)
            victim.health.IsInvulnerable = victim.originalInvulnerable
                || RespawnImmunity.IsActiveFor(victim.health);
        if (restoreCollider && victim.collider != null)
        {
            victim.collider.enabled = victim.originalColliderEnabled;
            victim.collider.isTrigger = victim.originalTrigger;
        }
        if (victim.body != null) victim.body.velocity = Vector2.zero;
        if (victim.inputLockAcquired) PlayerInputLock.Release();
        CapturedSpecialVictims.Remove(victim.tr);
    }

    private void OnDestroy()
    {
        ReleaseEveryone();
    }

    /// <summary>Suelta a todo el que este girando adentro, devolviendole
    /// tamanio, rotacion e invulnerabilidad normales.
    ///
    /// SE USA EN DOS MOMENTOS y por eso es un metodo y no el cuerpo de
    /// `OnDestroy`: cuando el vortice se apaga (si no, los atrapados quedarian
    /// chiquitos, ladeados e invencibles para siempre) y cuando se FUNDE con
    /// otro — ahi el centro se muda al punto de encuentro, y las victimas
    /// giran alrededor del centro viejo: sin soltarlas saltarian de golpe.</summary>
    private void ReleaseEveryone()
    {
        foreach (KeyValuePair<IVortexSuckable, CaughtGoblin> pair in caught)
        {
            ReleaseGoblin(pair.Key, pair.Value);
        }
        caught.Clear();

        foreach (CaughtVictim victim in caughtVictims)
        {
            bool stillAlive = victim.health != null && victim.health.CurrentHealth > 0;
            ReleaseVictim(victim, stillAlive);
        }
        caughtVictims.Clear();

        // El botín que quedó girando cuando el remolino se fue vuelve a ser
        // botín: entero y recogible. Solo desaparece el que llegó al centro.
        for (int i = 0; i < caughtLoot.Count; i++) ReleaseLoot(caughtLoot[i]);
        caughtLoot.Clear();
    }

    private static void ReleaseGoblin(IVortexSuckable goblin, CaughtGoblin s)
    {
        if (goblin == null || s.tr == null) return;

        s.tr.localScale = s.originalScale;
        s.tr.rotation = s.originalRotation;
        goblin.ReleaseFromVortex();
    }

    private static Sprite fallbackVortexSprite;

    /// <summary>El PORTAL del Vórtice: el mismo morado y el mismo vacío que
    /// las Grietas enemigas, succionando hacia el centro.
    ///
    /// ====================== ERA UN AGUJERO NEGRO Y AHORA ES UN PORTAL ======================
    ///
    /// El dibujo anterior era un remolino: núcleo casi negro, borde violeta
    /// apagado y dos brazos en espiral. Se leía como un agujero negro —algo
    /// astronómico— y en este juego no hay nada astronómico: lo que se traga
    /// cosas son las Grietas, y son moradas.
    ///
    /// Ahora usa la paleta de `RiftSpriteFactory` (el mismo `VoidColor` y el
    /// mismo `RimBright`), así que el Vórtice se lee como "abriste una
    /// Grieta de tu lado" sin una palabra. Es el mismo truco que la Sombra
    /// aliada: el jugador entiende la habilidad porque ya conoce al enemigo.
    ///
    /// ====================== Y SUCCIONA, NO GIRA ======================
    ///
    /// Los brazos espirales se cambiaron por anillos que marchan HACIA
    /// ADENTRO (`ring`, abajo). Girar dice "doy vueltas"; anillos cerrándose
    /// dicen "esto se traga lo que toca", que es lo que la habilidad hace de
    /// verdad y lo que el jugador tiene que leer antes de acercarse.
    ///
    /// El borde queda encendido y el centro negro: el contraste es lo que
    /// convierte el degradado en una BOCA en vez de una mancha.</summary>
    private static Sprite GetFallbackVortexSprite()
    {
        if (fallbackVortexSprite != null) return fallbackVortexSprite;

        const int size = 48;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float maxRadius = size / 2f - 1f;

        // Los mismos tonos de `RiftSpriteFactory`.
        Color voidCore = new Color(0.03f, 0f, 0.06f, 1f);
        Color rimBright = new Color(0.55f, 0.15f, 0.85f, 1f);
        Color rimFade = new Color(0.38f, 0.12f, 0.58f, 0f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float dist = Vector2.Distance(p, center);

                if (dist > maxRadius)
                {
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
                    continue;
                }

                float t = dist / maxRadius;

                // ---- los anillos que se cierran ----
                //
                // Concéntricos y cada vez más juntos hacia afuera: eso es lo
                // que hace que el ojo los siga HACIA ADENTRO en vez de
                // quedarse mirando un degradado.
                float ring = Mathf.Sin(t * t * 26f) * 0.5f + 0.5f;

                // El brillo vive en el borde y se apaga hacia el centro.
                float glow = Mathf.SmoothStep(0f, 1f, t) * (0.55f + ring * 0.45f);

                Color c = Color.Lerp(voidCore, rimBright, glow);

                // Y el recorte circular: opaco adentro, desvanecido justo en
                // el canto, para que no quede un disco con borde de sierra.
                c.a = Mathf.Lerp(1f, rimFade.a, Mathf.InverseLerp(0.88f, 1f, t));

                tex.SetPixel(x, y, c);
            }
        }

        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();

        fallbackVortexSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return fallbackVortexSprite;
    }
}

/// <summary>
/// Una de las partículas que el vórtice se traga.
///
/// VIVE EN COORDENADAS LOCALES DEL REMOLINO, así que si el vórtice se mueve
/// —se funde con otro, lo arrastra algo— la partícula se mueve con él y
/// sigue cayendo hacia SU centro, no hacia donde el centro estaba.
///
/// ====================== EL IMAN ======================
///
/// El avance no es parejo: el radio cae con el cuadrado del tiempo restante,
/// o sea que empieza despacio y termina rápido. Esa aceleración ES el efecto
/// de succión; a velocidad constante se ve como algo que camina al centro.
///
/// Y GIRA MIENTRAS CAE, cada una a su ritmo y para su lado.
/// </summary>
public class VortexMote : MonoBehaviour
{
    private float life;
    private float spin;
    private float orbit;
    private float age;
    private Vector3 from;

    public void Setup(float lifetime, float spinDegreesPerSecond)
    {
        Setup(lifetime, spinDegreesPerSecond, 0f);
    }

    /// <summary>`orbitDegreesPerSecond` es cuanto gira ALREDEDOR DEL CENTRO,
    /// que no es lo mismo que `spin`, que es cuanto gira sobre si misma.
    ///
    /// Las dos cosas hacen falta y son distintas: sin la primera la particula
    /// cae al centro en linea recta, sin la segunda el cuadradito viaja
    /// siempre alineado con la pantalla. Lo que se veia mal era la primera, y
    /// encima era UNA SOLA para todas —la del vortice entero, que las
    /// arrastraba por ser hijas suyas— asi que se leia como un disco girando
    /// y no como polvo cayendo.</summary>
    public void Setup(float lifetime, float spinDegreesPerSecond,
        float orbitDegreesPerSecond)
    {
        life = Mathf.Max(0.05f, lifetime);
        spin = spinDegreesPerSecond;
        orbit = orbitDegreesPerSecond;
        from = transform.localPosition;
    }

    private void Update()
    {
        age += Time.deltaTime;

        float t = Mathf.Clamp01(age / life);

        // 1 - t^2: el radio casi no se mueve al principio y se desploma al
        // final. Es lo que se lee como IMAN.
        //
        // La inversa —(1 - t)^2— parece lo mismo escrita y hace lo contrario:
        // la particula sale disparada al centro y se queda ahi amontonada
        // casi toda su vida, asi que el circulo no se ve. Se noto en el
        // render antes de que llegara al juego.
        float remaining = 1f - t * t;

        // Gira alrededor del centro mientras cae. El angulo sale de la EDAD y
        // no se acumula cuadro a cuadro: asi la espiral es la misma vaya el
        // juego a los cuadros que vaya, incluso con la camara lenta que el
        // propio vortice enciende.
        float vuelta = orbit * age * Mathf.Deg2Rad;
        float cos = Mathf.Cos(vuelta);
        float sin = Mathf.Sin(vuelta);

        Vector3 girado = new Vector3(
            from.x * cos - from.y * sin,
            from.x * sin + from.y * cos,
            from.z);

        transform.localPosition = girado * remaining;
        transform.Rotate(0f, 0f, spin * Time.deltaTime);

        if (t >= 1f) Destroy(gameObject);
    }
}

