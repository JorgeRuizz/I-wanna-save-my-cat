using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// El estómago del Slime: lo que se traga del piso al pasarle por encima, y
/// qué pasa con eso después.
///
/// ====================== POR QUÉ SE VE ADENTRO ======================
///
/// El pedido no era solo "que roben": era que el jugador pueda saber QUÉ
/// slime le está robando. Un ladrón invisible solo produce la sensación de
/// que el loot se evapora; uno con las monedas visibles en la panza convierte
/// el robo en un objetivo — ese de ahí tiene lo mío, y matándolo lo recupero.
///
/// Por eso lo tragado no se destruye ni se convierte en un número: se GUARDA
/// EL OBJETO, apagado, achicado y colgado de la panza. Eso da tres cosas de
/// una sola vez:
///
///   1. El dibujo de la panza es el pickup de verdad, no una copia que
///      alguien tendría que mantener sincronizada.
///   2. Lo devuelto es EXACTAMENTE lo que se tragó: una moneda de 362 vuelve
///      valiendo 362, sin que este archivo sepa nada de monedas ni de valores.
///   3. Se apaga el `PickupBase` (el componente, no el objeto), que es lo
///      único que hace al loot volar hacia el jugador y dejarse recoger. El
///      `SpriteRenderer` sigue vivo, y por eso se sigue viendo.
///
/// ====================== LAS TRES SALIDAS ======================
///
/// - **Lo matan**: devuelve todo, desparramado alrededor del cuerpo. Es la
///   recompensa por perseguir al que te robó.
/// - **Se va a la Grieta** (retirada): se lo lleva. El loot se pierde.
/// - **Muere en lava o en un hueco**: se pierde también — se cayó con él.
///
/// Las dos pérdidas se distinguen de la muerte normal por el NOMBRE de lo que
/// lo mató (`Health.LastDamageSourceName`), que es el dato que el proyecto ya
/// usa para contar cómo murió cada cosa.
///
/// ====================== Y LAS MITADES NO MULTIPLICAN ======================
///
/// Un Slime que se parte en dos NO le pasa el botín a sus mitades: se cae al
/// piso en el acto. Repartirlo sería duplicarlo (dos mitades, dos estómagos)
/// o tener que decidir quién se queda con qué — y lo que el jugador espera al
/// reventar al ladrón es ver caer lo suyo, que es justo lo que pasa.
/// </summary>
public class SlimeLootStomach : MonoBehaviour
{
    /// <summary>Hasta dónde alcanza su boca, en celdas. Generoso: el Slime se
    /// arrastra, y tener que pisar la moneda con precisión haría que el robo
    /// casi nunca ocurriera.</summary>
    private const float SwallowRadius = 0.55f;

    /// <summary>Cada cuánto mira si tiene algo debajo. No hace falta por
    /// cuadro: el Slime es lento y las monedas no se mueven solas.</summary>
    private const float ScanInterval = 0.18f;

    /// <summary>Cuánto se achica lo tragado. Chiquito a propósito: tiene que
    /// leerse como "hay cosas adentro", no como un slime cargando muebles.</summary>
    private const float SwallowedScale = 0.42f;

    /// <summary>Cuántas cosas puede tener a la vista. Más que esto se ve como
    /// una mancha y deja de contar nada; las siguientes se tragan igual, pero
    /// se apilan en el mismo lugar.</summary>
    private const int VisibleCapacity = 6;

    /// <summary>Tope duro de lo que puede robar. Un Slime que se come un piso
    /// entero de monedas es un castigo sin techo.</summary>
    private const int MaxSwallowed = 14;

    /// <summary>Cuánto se desparrama lo devuelto, en celdas.</summary>
    private const float SpillRadius = 0.5f;

    /// <summary>Qué tan abajo del centro del cuerpo queda el racimo.
    ///
    /// Pedido (L3-13): "los slimes que llevan loot lo llevan a la altura de
    /// los ojos; hay que bajar la posición un poco para simular que lo llevan
    /// en el estómago".
    ///
    /// El dibujo del slime mide unos 20 de los 32 píxeles del lienzo (ver
    /// `SlimeSpriteFactory` y la cuenta de `Slime.SpriteWidthInCells`), con el
    /// pivote al medio: o sea que el cuerpo va de −0.31 a +0.31 en unidades.
    /// Un cuarto del alto hacia abajo cae en la panza, debajo de la cara y
    /// todavía bien adentro del contorno.</summary>
    private const float BellyDrop = 0.16f;

    /// <summary>Lo que se le baja al alfa de lo tragado.
    ///
    /// Pedido: "este loot debe tener algún efecto como de alpha u opacidad
    /// reducida para que parezca que lo lleva dentro y no fuera del slime".
    ///
    /// EL CUERPO YA SE TRANSPARENTA (ver `UpdateBodyTransparency`), y eso es
    /// la gelatina dejando ver adentro. Lo que faltaba es lo de adentro: una
    /// moneda con el alfa entero se lee pegada por fuera por más que el
    /// cuerpo sea translúcido.</summary>
    private const float SwallowedAlpha = 0.55f;

    private sealed class Swallowed
    {
        public PickupBase Pickup;
        public Transform Transform;
        public Vector2 BellyOffset;
        public int SortingLayerId;
        public int SortingOrder;

    }

    private readonly List<Swallowed> stomach = new List<Swallowed>();

    // ====================== SE LO LLEVAN ======================
    //
    // Antes el estómago era una mochila pasiva: el slime se tragaba lo que
    // pisaba y lo devolvía entero al morir. O sea que recuperar el botín era
    // automático y tragárselo no cambiaba nada.
    //
    // Ahora el slime está RECUPERANDO la energía que el jugador le quita, y
    // cuando junta bastante decide llevársela: vuelve a su agujero, la
    // deposita —se pierde— y sale otra vez curado y vacío. Si el jugador
    // quiere ese botín, tiene que matarlo antes de que llegue.
    //
    // ====================== CUANTO AGUANTA CADA UNO ======================
    //
    // Depende de su TAMAÑO y de la DIFICULTAD. Los grandes —los que todavía
    // no se partieron— cargan hasta 10; los más chicos, 2. En Difícil el
    // techo sube a 15.
    //
    // El tamaño se mide por la vida máxima contra la del tronco de su linaje
    // (`lineageRootHealth`), que es lo que `Slime` ya usa para saber cuántas
    // divisiones lleva encima. No hace falta un contador nuevo.
    //
    // LAS FLECHAS NO PESAN, pedido explícito: solo cuentan las monedas. Una
    // flecha tragada viaja igual, pero no acerca al slime a su tope.
    private int carryLimit = 4;
    private bool headingHome;
    private bool deposited;

    /// <summary>Cuántas monedas lleva. Las flechas no cuentan (ver arriba).</summary>
    public int CoinCount
    {
        get
        {
            int coins = 0;

            for (int i = 0; i < stomach.Count; i++)
            {
                if (stomach[i].Pickup is CoinPickup) coins++;
            }

            return coins;
        }
    }

    /// <summary>Si ya juntó bastante como para querer irse.</summary>
    public bool WantsToLeave => !deposited && CoinCount >= carryLimit;

    /// <summary>Si ya está volviendo al agujero. Lo mira `Slime` para dejar
    /// de pelear.</summary>
    public bool HeadingHome => headingHome;

    public void MarkHeadingHome()
    {
        headingHome = true;
    }

    /// <summary>Decide cuánto puede cargar este slime.
    ///
    /// `sizeFraction` va de 0 (el más chico de la cadena) a 1 (el tronco, sin
    /// dividir). Lo pasa `Slime` al vestirlo.</summary>
    public void RollCarryLimit(float sizeFraction)
    {
        int ceiling = GameDifficulty.Current == DifficultyLevel.Dificil ? 15 : 10;

        // Entre 2 y el techo, según el porte. El azar de ±1 existe para que
        // dos slimes del mismo tamaño no se retiren siempre en el mismo
        // momento: si lo hicieran, el jugador aprendería el número exacto.
        int bySize = Mathf.RoundToInt(Mathf.Lerp(2f, ceiling, Mathf.Clamp01(sizeFraction)));

        carryLimit = Mathf.Clamp(bySize + Random.Range(-1, 2), 2, ceiling);
    }

    /// <summary>Llegó al agujero: el botín se pierde y el slime queda limpio.
    ///
    /// SE DESTRUYE, no se devuelve al mundo: el sentido de toda la mecánica
    /// es que el jugador PUEDA perder lo que ya había soltado. Un depósito
    /// que reaparece en otro lado sería solo un cambio de lugar.</summary>
    public void DepositAtHome()
    {
        if (deposited) return;

        deposited = true;
        headingHome = false;

        ArrowFx.Burst(transform.position, 16, new Color(0.45f, 0.9f, 0.55f),
            0.12f, 0.5f, 0.5f);

        Discard();
    }

    /// <summary>Pasa la mitad del contenido a otro estómago.
    ///
    /// ====================== EL BOTIN SE PARTE CON EL SLIME ======================
    ///
    /// Un slime no muere: se divide. Y lo que llevaba adentro también, o
    /// matar al grande sería la forma barata de recuperar todo de un saque.
    ///
    /// Así, el único que SUELTA el botín al piso es el más chico de la
    /// cadena, que es el único que muere de verdad: para recuperar las diez
    /// monedas de un grande hay que vencer a toda su descendencia.</summary>
    public void HandOverTo(SlimeLootStomach other, int count)
    {
        if (other == null) return;

        for (int i = 0; i < count && stomach.Count > 0; i++)
        {
            Swallowed entry = stomach[stomach.Count - 1];
            stomach.RemoveAt(stomach.Count - 1);

            if (entry.Transform == null) continue;

            entry.Transform.SetParent(other.transform, false);

            // Y SE RECOLOCA EN LA PANZA DEL NUEVO DUENIO, no en cualquier
            // lado. Acá había un `Random.insideUnitCircle * 0.12f`, que es el
            // centro del cuerpo — o sea la altura de la cara, justo lo que
            // L3-13 vino a corregir. Lo tragado por el padre se veía en la
            // panza y lo heredado por el hijo en los ojos.
            entry.BellyOffset = BellySlot(other.stomach.Count);
            entry.Transform.localPosition = entry.BellyOffset;

            // LA ESCALA SE VUELVE A APLICAR PARA EL NUEVO DUENIO. El
            // encogido es LOCAL al slime que lo lleva, y el hijo es mas chico
            // que el padre: sin esto el objeto conservaba la escala local
            // calculada para el padre y en cada division salia mas chiquito
            // todavia. Con tres o cuatro divisiones era un punto.
            entry.Transform.localScale = entry.Pickup.BornScale * SwallowedScale;

            other.stomach.Add(entry);
        }

        // El hijo que recibe ya puede estar por encima de SU propio tope —es
        // más chico que el padre— y en ese caso se retira de inmediato en vez
        // de seguir peleando. Es lo que hace que partir a un slime cargado
        // sea un problema y no un alivio.
        other.deposited = false;

        // EL HIJO ARRANCA LA DIGESTION DE CERO. Lo pide el encargo, y es lo
        // que hace que partir un slime cargado sea un avance y no una cuenta
        // regresiva que sigue corriendo.
        other.ResetDigestion();
    }
    private static readonly Collider2D[] overlapBuffer = new Collider2D[24];

    private Health health;
    private SpriteRenderer bodyRenderer;
    private Color originalBodyColor;
    private float scanTimer;
    private bool spilled;

    /// <summary>Cuántas cosas lleva encima. Para quien quiera mostrarlo.</summary>
    public int Count => stomach.Count;

    // ====================== LA DIGESTION ======================
    //
    // EL PEDIDO
    //
    //   "Slimes agregarles digestión: aleatoria en rango dependiendo de la
    //    dificultad, cada slime tendrá su ratio de digestión donde cada n
    //    tiempo digerirá 1 item de los que lleva tragados. Este tiempo de
    //    digestión también aumentará de forma gradual conforme slime tenga
    //    mayor cantidad de items en su estómago y reiniciando el cooldown de
    //    digestión cuando player mata a 1 slime y este se divide en 2".
    //
    // ANTES LO TRAGADO SE RECUPERABA SIEMPRE: matabas al slime y volvía todo.
    // El robo no costaba nada, solo demoraba. Ahora hay un reloj corriendo, y
    // perseguir al que se llevó tu arco deja de ser opcional.
    //
    // ====================== POR QUE EL LLENO DIGIERE MAS LENTO ======================
    //
    // Suena al revés y es a propósito, y lo pidió así: el slime que más te
    // robó es el que más tiempo te da para alcanzarlo. Si fuera al revés, el
    // que te saco media mochila la perdería antes de que llegues, que es el
    // momento en que menos se puede hacer algo.

    /// <summary>Cada cuánto digiere uno, según la dificultad. El rango se
    /// sortea UNA VEZ por slime: cada uno tiene su ritmo y el jugador no
    /// puede cronometrar a la especie entera.</summary>
    private static Vector2 DigestSecondsFor(DifficultyLevel level)
    {
        if (level == DifficultyLevel.Facil) return new Vector2(15f, 23f);
        if (level == DifficultyLevel.Dificil) return new Vector2(7f, 11f);

        return new Vector2(10f, 16f);
    }

    /// <summary>Cuánto se estira el reloj por cada objeto de más. Ver arriba:
    /// el lleno digiere más lento.</summary>
    private const float DigestSlowdownPerItem = 0.14f;

    /// <summary>Y hasta dónde. Sin techo, un slime con veinte cosas sería
    /// inmortal para el reloj y la digestión dejaría de existir.</summary>
    private const float DigestSlowdownCap = 2.2f;

    private float digestInterval;
    private float digestTimer;

    /// <summary>Vuelve a empezar la cuenta.
    ///
    /// La llaman los dos hijos de una división: el pedido lo pide explícito
    /// —"para que no sea tan complicado para el player"— y tiene sentido, que
    /// partir un slime es el momento en que el jugador está haciendo lo
    /// correcto. Castigarlo acelerando la digestión sería al revés.</summary>
    public void ResetDigestion()
    {
        if (digestInterval <= 0f)
        {
            Vector2 rango = DigestSecondsFor(GameDifficulty.Current);
            digestInterval = Random.Range(rango.x, rango.y);
        }

        digestTimer = CurrentDigestInterval();
    }

    private float CurrentDigestInterval()
    {
        float extra = 1f + DigestSlowdownPerItem * Mathf.Max(0, stomach.Count - 1);

        return digestInterval * Mathf.Min(DigestSlowdownCap, extra);
    }

    /// <summary>Un cuadro del reloj. Se come UNO y reinicia.</summary>
    private void TickDigestion()
    {
        if (stomach.Count == 0)
        {
            // Con la panza vacía el reloj no corre: si corriera, el primer
            // objeto que trague estaría a medio digerir desde el segundo cero.
            digestTimer = 0f;
            return;
        }

        if (digestTimer <= 0f)
        {
            ResetDigestion();
            return;
        }

        digestTimer -= Time.deltaTime;
        if (digestTimer > 0f) return;

        Digest();
        ResetDigestion();
    }

    private void Digest()
    {
        if (stomach.Count == 0) return;

        // El más viejo primero: lo que lleva más tiempo adentro es lo que
        // lleva más tiempo digiriéndose.
        Swallowed entry = stomach[0];
        stomach.RemoveAt(0);

        if (entry.Transform != null) Destroy(entry.Transform.gameObject);

        // Un eructo verde, para que se vea que algo se perdió. Sin aviso, el
        // jugador llega, lo mata, y nunca se entera de por qué faltaba algo.
        ArrowFx.Burst(transform.position, 10, new Color(0.45f, 0.85f, 0.4f),
            0.1f, 0.45f, 0.3f);

        UpdateBodyTransparency();
    }

    public static SlimeLootStomach Ensure(GameObject owner)
    {
        if (owner == null) return null;

        SlimeLootStomach stomach = owner.GetComponent<SlimeLootStomach>();
        if (stomach == null) stomach = owner.AddComponent<SlimeLootStomach>();

        return stomach;
    }

    private void Awake()
    {
        health = GetComponent<Health>();
        bodyRenderer = GetComponent<SpriteRenderer>();
        if (bodyRenderer != null) originalBodyColor = bodyRenderer.color;
        if (health != null) health.OnDied.AddListener(HandleDied);
    }

    private void OnDestroy()
    {
        if (health != null) health.OnDied.RemoveListener(HandleDied);

        // SE FUE SIN MORIRSE: se retiró a la Grieta, o se descargó la escena.
        // El loot se pierde, que es lo pedido — pero los objetos tragados son
        // hijos de este cuerpo y Unity se los lleva con él, así que no hay
        // nada que limpiar. Lo único importante es NO devolverlos.
        stomach.Clear();
    }

    private void Update()
    {
        TickDigestion();

        if (spilled) return;
        if (health != null && health.CurrentHealth <= 0) return;

        scanTimer -= Time.deltaTime;
        if (scanTimer > 0f) return;

        scanTimer = ScanInterval;
        if (stomach.Count >= MaxSwallowed) return;

        Swallow();
    }

    private void Swallow()
    {
        int count = Physics2D.OverlapCircleNonAlloc(transform.position, SwallowRadius,
            overlapBuffer);

        for (int i = 0; i < count && stomach.Count < MaxSwallowed; i++)
        {
            if (overlapBuffer[i] == null) continue;

            TrySwallow(overlapBuffer[i]);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Una moneda que sale despedida puede cruzar el radio entre dos
        // barridos; el contacto físico la captura en ese mismo instante.
        if (other != null && other.GetComponentInParent<CoinPickup>() != null)
            TrySwallow(other);
    }

    private void TrySwallow(Collider2D other)
    {
        if (other == null || stomach.Count >= MaxSwallowed) return;
        PickupBase pickup = other.GetComponentInParent<PickupBase>();
        if (pickup == null || !pickup.enabled || pickup.transform.parent != null) return;

        // Lo que acaba de salir de una division indivisible esta protegido un
        // rato: ver `PickupBase.MakeSlimeProof`.
        if (!pickup.CanBeSwallowedBySlime) return;

        // ====================== UN SLIME ALIADO NO TE ROBA ======================
        //
        // Tragarse el botin es lo que hace al Slime un problema: te quita
        // cosas y hay que perseguirlo. Un Slime que la Flecha de Luz paso a
        // tu bando ya no es un problema —pelea con vos— asi que seguir
        // levantandote las flechas del piso convierte tu propio aliado en un
        // ladron, y encima uno al que no podes matar para recuperarlas.
        //
        // Lo que ya llevaba tragado NO se le saca: se lo trago cuando era
        // enemigo, y lo suelta al morir como cualquier otro. Lo que para es
        // que siga recogiendo.
        if (IsConvertedAlly()) return;
        if (pickup.IsScattering && !(pickup is CoinPickup)) return;
        Take(pickup);
    }

    /// <summary>Si este Slime cambio de bando.
    ///
    /// Se le pregunta a `GoblinAI`, que es quien lleva la cuenta del bando
    /// para todos los enemigos: una segunda forma de saberlo seria una
    /// segunda forma de equivocarse.</summary>
    private bool IsConvertedAlly()
    {
        if (brainForAlly == null) brainForAlly = GetComponent<GoblinAI>();

        return brainForAlly != null && brainForAlly.IsConvertedAlly;
    }

    private GoblinAI brainForAlly;

    private void Take(PickupBase pickup)
    {
        Transform tr = pickup.transform;

        EnergyBurstCoin burst = pickup.GetComponent<EnergyBurstCoin>();
        if (burst != null) burst.CancelForCarry();

        // PRIMERO SE LE CORTA EL VUELO. Un pickup recién soltado sale
        // despedido (`isScattering`), y ese estado sobrevive al apagado: al
        // devolverlo, retomaría el vuelo desde la panza del Slime y saldría
        // disparado hacia un punto que ya no significa nada.
        pickup.CancelScatter();

        // SE APAGA EL COMPONENTE, NO EL OBJETO. El `PickupBase` es lo único
        // que hace que el loot vuele hacia el jugador y se deje recoger; el
        // `SpriteRenderer` no depende de él, así que el dibujo sigue vivo y
        // por eso se ve adentro de la panza.
        pickup.enabled = false;

        Swallowed entry = new Swallowed
        {
            Pickup = pickup,
            Transform = tr,
            BellyOffset = BellySlot(stomach.Count),
        };

        SpriteRenderer renderer = pickup.GetComponentInChildren<SpriteRenderer>();
        if (renderer != null)
        {
            entry.SortingLayerId = renderer.sortingLayerID;
            entry.SortingOrder = renderer.sortingOrder;

            // Y SE LE BAJA EL ALFA, anotando el que tenía. Ver
            // `SwallowedAlpha`: es lo que lo hace parecer de adentro.
            Color tint = renderer.color;

            tint.a *= SwallowedAlpha;
            renderer.color = tint;
        }

        tr.SetParent(transform, false);
        // DEL TAMANIO DE ORIGEN y no del que tiene puesto: si entro ya
        // encogido por otro camino, multiplicar lo encontrado lo deja al 42%
        // del 42%.
        tr.localScale = pickup.BornScale * SwallowedScale;
        tr.localPosition = entry.BellyOffset;

        SpriteRenderer body = GetComponent<SpriteRenderer>();
        if (renderer != null && body != null)
        {
            // El loot queda en la panza, por debajo de la gelatina, pero en
            // la misma capa y todavía sobre el piso.
            renderer.sortingLayerID = body.sortingLayerID;
            renderer.sortingOrder = Mathf.Max(GroundDepth.GroundOrder + 1,
                body.sortingOrder - 1);
        }

        stomach.Add(entry);
        UpdateBodyTransparency();

        ArrowFx.Burst(tr.position, 6, new Color(0.45f, 0.9f, 0.55f), 0.07f, 0.25f, 0.2f);
    }

    /// <summary>Dónde se dibuja cada cosa dentro de la panza: amontonadas en
    /// un racimo apretado y no en fila, que es lo que se lee como "tragado".
    /// Las que pasan del cupo visible se apilan en el centro.</summary>
    private static Vector2 BellySlot(int index)
    {
        if (index >= VisibleCapacity) return Vector2.zero;

        // Un caracol corto: cada una un poco más afuera y girada, así el
        // racimo crece sin que dos queden exactamente encima.
        float angle = index * 2.4f;
        float radius = 0.015f + index * 0.012f;

        // Y todo el racimo, abajo: ver `BellyDrop`.
        return new Vector2(Mathf.Cos(angle) * radius,
            Mathf.Sin(angle) * radius * 0.7f - BellyDrop);
    }

    private void UpdateBodyTransparency()
    {
        if (bodyRenderer == null) return;
        Color color = originalBodyColor;
        color.a *= stomach.Count > 0 ? 0.68f : 1f;
        bodyRenderer.color = color;
    }

    private void HandleDied()
    {
        if (spilled) return;
        spilled = true;

        // ¿Se lo tragó el piso? Entonces el loot también.
        if (DiedInTheVoid())
        {
            Discard();
            return;
        }

        // ¿Se lo tragó un Vórtice? Entonces el remolino cobra su parte.
        if (DiedInVortex())
        {
            SpillFromVortex();
            return;
        }

        Spill();
    }

    /// <summary>True si lo mató un Vórtice. Mismo criterio que
    /// `DiedInTheVoid`: el nombre de la causa, que es el dato que el proyecto
    /// ya usa para contar cómo murió cada cosa.</summary>
    private bool DiedInVortex()
    {
        return health != null
            && health.LastDamageSourceName == VortexEffect.DeathCauseName;
    }

    /// <summary>La mitad se la come el remolino y la otra mitad sale
    /// disparada.
    ///
    /// ====================== EL PEDIDO ======================
    ///
    /// "Ataque vórtice cuando mate a un slime cargando con loot de player
    /// recogido: este debe comerse el 50% del loot y el otro 50% lanzarlo
    /// expulsado pero de forma fuerte alrededor del vórtice: con la
    /// posibilidad de perder más loot si dicho loot cae en huecos."
    ///
    /// ====================== POR QUE SE SORTEA CUAL ======================
    ///
    /// Se baraja antes de partir por la mitad. Sin barajar, el remolino se
    /// comería siempre los primeros que el Slime tragó —o sea los que el
    /// jugador perdió primero— y la mitad devuelta sería siempre la misma
    /// clase de cosa. Barajado, lo que vuelve es una muestra del estómago.
    ///
    /// Con un solo objeto se lo come: la mitad de uno es cero, y redondear
    /// para arriba sería regalar el caso más común de todos.
    ///
    /// Lo que sale usa el mismo `SetViolentScatter` con el que la Flecha de
    /// Vórtice ya escupía el botín de un goblin (ver
    /// `GoblinAI.ApplyVortexLootBurst`), pero con `AllowHoleLoss`: acá el pozo
    /// sí se lo puede llevar, que es la otra mitad del pedido.</summary>
    private void SpillFromVortex()
    {
        for (int i = stomach.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Swallowed tmp = stomach[i];
            stomach[i] = stomach[j];
            stomach[j] = tmp;
        }

        int comidos = stomach.Count / 2;

        for (int i = 0; i < comidos; i++)
        {
            Swallowed entry = stomach[i];
            if (entry.Transform != null) Destroy(entry.Transform.gameObject);
        }

        stomach.RemoveRange(0, comidos);

        if (stomach.Count > 0)
        {
            ArrowFx.Blast(transform.position, 26, new Color(0.72f, 0.45f, 1f),
                0.16f, 0.32f, 9f, false);
        }

        Spill(violento: true);
    }

    /// <summary>True si lo que lo mató fue la lava o un hueco. Se mira el
    /// NOMBRE de la fuente, que es el dato que el proyecto ya usa para contar
    /// cómo murió cada cosa (`Health.LastDamageSourceName`).</summary>
    private bool DiedInTheVoid()
    {
        if (health == null) return false;

        string cause = health.LastDamageSourceName;
        if (string.IsNullOrEmpty(cause)) return false;

        // CONTRA LAS CONSTANTES, no contra pedazos de texto. Esto buscaba las
        // palabras "hueco" y "lava" adentro del nombre, y la causa real de un
        // pozo comun es "Caido al vacio": no contiene ninguna de las dos, asi
        // que el slime cargado que caia a un hueco se consideraba muerto
        // normal y SOLTABA el botin — flotando en el medio del agujero, que
        // es justo lo que se reporto.
        return cause == HoleFallHazard.SourceName
            || cause == EnemyHoleFall.VoidCauseName
            || cause == EnemyHoleFall.LavaCauseName;
    }

    /// <summary>Devuelve todo al piso, desparramado alrededor del cuerpo.</summary>
    /// <summary>Cuanto dura la inmunidad de lo que cae de una division.
    ///
    /// Quince segundos. Es mucho a proposito: el jugador esta en el medio de
    /// una pelea contra algo que se multiplica, y el objeto cae donde murio
    /// el slime, que no es donde el esta. Con cinco segundos la proteccion
    /// existia en el codigo y no en la partida.</summary>
    public const float IndivisibleImmunitySeconds = 15f;

    /// <summary>Suelta `count` objetos al piso, protegidos de los slimes.
    ///
    /// Van a celdas propias, como cualquier derrame (ver `FreeCellAround`), y
    /// con un destello distinto del derrame normal: lo que esta protegido
    /// tiene que poder distinguirse de lo que no.</summary>
    public void DropIndivisible(int count)
    {
        count = Mathf.Clamp(count, 0, stomach.Count);
        if (count <= 0) return;

        HashSet<Vector2Int> usadas = new HashSet<Vector2Int>();

        for (int i = 0; i < count; i++)
        {
            Swallowed entry = stomach[0];
            stomach.RemoveAt(0);

            if (entry.Pickup == null || entry.Transform == null) continue;

            Vector2 donde = FreeCellAround(transform.position, usadas);
            Release(entry, donde);
            entry.Pickup.MakeSlimeProof(IndivisibleImmunitySeconds);
        }

        ArrowFx.Burst(transform.position, 14, new Color(0.6f, 0.95f, 1f),
            0.13f, 0.6f, 0.7f);

        UpdateBodyTransparency();
    }

    /// <summary>Lo pone `Slime.HandleDied` antes de partirse: el contenido
    /// ya se reparte entre las dos mitades, asi que el padre no tiene nada
    /// que soltar.
    ///
    /// HACE FALTA UN AVISO EXPLICITO y no alcanza con mirar si el estomago
    /// quedo vacio: los dos escuchan el mismo `OnDied` y el orden entre
    /// ellos no esta garantizado. Si el derrame corriera primero, soltaria
    /// todo al piso y los hijos nacerian vacios.</summary>
    public void SuppressSpillForSplit()
    {
        spilled = true;
    }

    private void Spill()
    {
        Spill(violento: false);
    }

    /// <summary>Devuelve todo al piso.
    ///
    /// ====================== UNA CELDA POR OBJETO ======================
    ///
    /// Antes todos caían dentro de medio metro del cuerpo
    /// (`Random.insideUnitCircle * SpillRadius`), y como una cuadrícula mide
    /// una unidad entera, un Slime con ocho flechas las dejaba LAS OCHO en la
    /// misma celda: un puño de flechas superpuestas, cada una girada distinto,
    /// imposible de leer y que se levantaba de a una sin que se notara que
    /// bajaba el montón. Es lo que se reportó.
    ///
    /// Ahora cada objeto se queda con una celda PROPIA, buscada en espiral
    /// desde el cuerpo, y se corre un poco dentro de ella para que no quede
    /// todo alineado como un tablero. Los primeros caen pegados al Slime, que
    /// es donde el jugador los busca.</summary>
    private void Spill(bool violento)
    {
        HashSet<Vector2Int> usadas = new HashSet<Vector2Int>();

        for (int i = 0; i < stomach.Count; i++)
        {
            Swallowed entry = stomach[i];
            if (entry.Pickup == null || entry.Transform == null) continue;

            Release(entry, FreeCellAround(transform.position, usadas));

            // Lo que escupe el Vórtice sale fuerte, y se puede perder.
            if (violento)
            {
                entry.Pickup.SetViolentScatter(3.6f, 0.8f, 0.62f, 1.25f);
                entry.Pickup.AllowHoleLoss();
            }
        }

        if (stomach.Count > 0)
        {
            ArrowFx.Burst(transform.position, 16, new Color(1f, 0.85f, 0.35f),
                0.12f, 0.5f, SpillRadius);
        }

        stomach.Clear();
        UpdateBodyTransparency();
    }

    /// <summary>Devuelve UN objeto al mundo, en ese punto.
    ///
    /// Estaba escrito adentro de `Spill` y se saco aparte cuando aparecio el
    /// segundo camino que suelta cosas (`DropIndivisible`): duplicarlo habria
    /// sido duplicar tambien la lista de lo que hay que devolver, que es
    /// justo donde este codigo ya se habia equivocado una vez.</summary>
    private void Release(Swallowed entry, Vector2 where)
    {
        if (entry.Pickup == null || entry.Transform == null) return;

        entry.Transform.SetParent(null, true);
        entry.Transform.position = new Vector3(where.x, where.y,
            entry.Transform.position.z);

        // ====================== EL TAMANIO Y EL COLOR, POR EL EMBUDO ======================
        //
        // Antes se devolvían los que esta panza se había anotado al tragar.
        // Eso se rompe en cadena: si el objeto venía ya encogido por otro
        // camino (otra panza, la retirada de la mesa de dados, el Vórtice),
        // lo que esta panza anotó como "original" ya era el encogido, y al
        // soltarlo lo dejaba chiquito y apagado para siempre — con un
        // collider diminuto que casi no se puede tocar, que es lo reportado.
        //
        // `RestoreAppearance` vuelve a lo que el objeto medía en su `Awake`,
        // antes de que lo tocara nadie.
        entry.Pickup.RestoreAppearance();

        SpriteRenderer renderer = entry.Pickup.GetComponentInChildren<SpriteRenderer>();
        if (renderer != null)
        {
            renderer.sortingLayerID = entry.SortingLayerId;
            renderer.sortingOrder = entry.SortingOrder;
        }

        // ====================== Y VUELVE A SER LOOT, ENTERO ======================
        //
        // Apagar el `PickupBase` era "lo unico que lo tenia fuera de juego"
        // mientras el objeto solo se tragaba y se soltaba. Con las divisiones
        // de por medio el objeto pasa de panza en panza, y basta con que un
        // camino deje algo a medias para que quede loot en el piso que no se
        // puede levantar — que es lo reportado.
        //
        // No pude reproducir cual de los caminos lo deja asi, asi que la
        // salida devuelve TODO lo que el tragado toca, aunque en algun caso
        // sea redundante: el componente, el collider y el padre.
        // El componente y los colliders los prende `RestoreAppearance`, por
        // el mismo motivo: un solo lugar que sepa devolver un botín entero.
    }

    /// <summary>La celda libre más cercana al cuerpo, en espiral, sin repetir.
    ///
    /// Devuelve un punto DENTRO de esa celda, corrido al azar: el centro
    /// exacto de cada celda dejaría el botín alineado en cuadrícula, que se
    /// lee como un inventario y no como algo que se cayó.
    ///
    /// Si la grilla no está lista —una escena sin nivel generado— vuelve al
    /// desparramo de siempre, que es mejor que no soltar nada.</summary>
    private static Vector2 FreeCellAround(Vector2 origin, HashSet<Vector2Int> usadas)
    {
        if (!GridRails.Ready)
            return origin + Random.insideUnitCircle * SpillRadius;

        float celda = GridRails.CellWorldSize;

        for (int radio = 0; radio <= 4; radio++)
        {
            for (int dx = -radio; dx <= radio; dx++)
            {
                for (int dy = -radio; dy <= radio; dy++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != radio) continue;

                    Vector2Int paso = new Vector2Int(dx, dy);
                    if (usadas.Contains(paso)) continue;

                    Vector2 centro = origin + new Vector2(dx * celda, dy * celda);
                    if (!GridRails.IsCellSafe(centro)) continue;

                    usadas.Add(paso);

                    return GridRails.CellCenter(centro)
                        + Random.insideUnitCircle * (celda * 0.28f);
                }
            }
        }

        return origin + Random.insideUnitCircle * SpillRadius;
    }

    /// <summary>Se pierde con él. Los objetos son hijos suyos, así que morirá
    /// con ellos puestos; esto solo se asegura de que no queden sueltos en el
    /// mundo si algo los desprendió antes.</summary>
    private void Discard()
    {
        for (int i = 0; i < stomach.Count; i++)
        {
            Swallowed entry = stomach[i];
            if (entry.Transform == null) continue;

            // SE DESTRUYE SIEMPRE, sea hijo o no. Antes solo se borraban los
            // que ya estaban sueltos, confiando en que a los hijos se los
            // llevaria el slime al ser destruido — pero `Spill` los
            // desemparenta antes, y cualquier camino que los suelte deja
            // objetos vivos adentro del pozo.
            Destroy(entry.Transform.gameObject);
        }

        stomach.Clear();
    }
}
