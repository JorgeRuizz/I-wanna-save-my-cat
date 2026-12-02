using UnityEngine;

/// <summary>
/// El Slime: sube por los huecos con escalera en cualquier momento de la
/// partida y, al morir, se parte en dos mitades mas chicas.
///
/// ====================== LA VIDA ES SIEMPRE 10 POR UNA POTENCIA DE DOS ======================
///
/// Es la decision de la que cuelga todo lo demas. El encargo pide que cada
/// muerte parta la vida en dos "hasta alcanzar slimes pequenios". La
/// vida general de los enemigos subio al doble, asi que la cadena conserva su
/// forma y ahora termina en 10: `10 * 2^n`, 80 -> 40 -> 20 -> 10. Con cualquier
/// otro numero la cadena no aterriza en el minimo y hay
/// que inventar un redondeo — o sea, hay que inventar una regla que el encargo
/// no pidio y que el jugador no puede leer.
///
/// Asi que lo que escala con la ronda y la dificultad no es "la vida" sino el
/// EXPONENTE (`Tier`): cuantas veces se puede partir antes de llegar al minimo.
/// Un slime de nivel 3 trae 80 de vida y, contandose a el y a toda su
/// descendencia, da 15 cuerpos. Uno de nivel 4 trae 160 y da 31 — por eso el
/// nivel 4 existe SOLO en Dificil, donde el encargo pide expresamente que
/// "puedan volverse tediosos por su cantidad".
///
/// ====================== NO SON PARTE DE LAS OLEADAS ======================
///
/// No se dan de alta en `WaveManager` (ver `RegisterSpawnedEnemy`, que es lo
/// que SI hacen los refuerzos por escalera). Dos razones, y las dos son del
/// encargo:
///
///   1. "No deben formar parte de las oleadas normales ni depender de que
///      comience una ronda especifica".
///   2. Una ronda se da por limpia cuando mueren todos los enemigos dados de
///      alta. Un bicho que al morir deja DOS vivos no puede estar en esa
///      cuenta: la ronda no terminaria nunca, y en Dificil seria literalmente
///      imposible de limpiar.
///
/// Es el mismo criterio que ya usa la Arania (`SpiderSpawner`), que tampoco se
/// da de alta en la oleada.
///
/// ====================== SE CLONA DEL GOBLIN ======================
///
/// Mismo motivo que la Arania: el prefab trae ya resueltos el pathfinding, el
/// ritmo de ataque, el collider, la barra y la dificultad aplicada. Aca se le
/// cambia lo que lo hace slime y se le fija la vida y el tamanio.
/// </summary>
[DisallowMultipleComponent]
public class Slime : MonoBehaviour
{
    /// <summary>El piso: un slime de esta vida ya no se parte. Es el doble del
    /// valor anterior, como el ajuste general de vida de los enemigos.</summary>
    /// <summary>La vida del slime más chico. Todos los demás salen de
    /// correrla a la izquierda (`MinHealth << tier`), así que este número
    /// escala la vida de TODA la especie.
    ///
    /// BAJO DE 10 A 7 —un tercio menos— porque costaba demasiado matarlos: un
    /// slime no es un enemigo que pelea, es uno que se lleva tus cosas, y lo
    /// que tiene que costar es alcanzarlo, no derribarlo. El tamaño también
    /// baja, porque sale de la vida (ver `ScaleForHealth`), y eso está bien:
    /// el que aguanta menos también se ve menos imponente.</summary>
    public const int MinHealth = 7;

    /// <summary>Cuanto mide de ancho, en celdas, un slime del tamanio minimo.
    ///
    /// De aca para arriba el tamanio sale de la vida (ver `ScaleForHealth`), y
    /// este numero es el que fija toda la escala: con 0.34 el mas grande
    /// posible (160 de vida, solo en Dificil) mide 1.36 celdas, que es grande
    /// pero todavia se lee como un bicho y no como un decorado.</summary>
    private const float MinWidthInCells = 0.34f;

    /// <summary>Y el techo, en celdas de ancho.
    ///
    /// Pedido (L3-07): "a veces salen unos muy grandes, demasiado difíciles de
    /// matar, con mucho HP y dividiéndose cada vez más, y se vuelven muy
    /// tediosos: reducir tamaño máximo en un −25 %".
    ///
    /// ES UN TECHO Y NO UN FACTOR, que es la diferencia entre lo pedido y
    /// encoger a todos. El más grande posible medía 1.36 celdas (160 de vida,
    /// solo en Difícil; ver `MinWidthInCells`), así que el techo es
    /// 1.36 × 0.75 = 1.02. Los chicos y los medianos no cambian ni un pixel:
    /// solo bajan los que pasaban de ahí.
    ///
    /// NO TOCA LA VIDA. Un slime recortado sigue teniendo los mismos puntos;
    /// lo que deja de crecer es el dibujo. Eso es a propósito: el pedido se
    /// queja de lo TEDIOSO de pelear contra un bulto enorme, y el bulto es lo
    /// que se ve. Cambiar la vida sería otro pedido.
    ///
    /// Y NO TOCA EL CUERPO FISICO, que tiene su propio tope aparte
    /// (`MaxColliderCells`) y por otro motivo: que entre por los pasillos.</summary>
    private const float MaxWidthInCells = 1.02f;

    /// <summary>Cuanto mide el dibujo del cuerpo a escala 1: unos 20 pixeles
    /// de los 32 del lienzo, a 32 por unidad (ver `SlimeSpriteFactory`). Esta
    /// aca para que la cuenta de arriba se pueda seguir sin abrir el otro
    /// archivo.</summary>
    private const float SpriteWidthInCells = 20f / 32f;

    /// <summary>Tope del cuerpo FISICO, en celdas de radio.
    ///
    /// MAS CHICO QUE EL DIBUJO CUANDO EL DIBUJO ES GRANDE, por el mismo motivo
    /// que la Arania tiene el collider del tamanio de su nucleo y no de sus
    /// patas: un cuerpo de mas de una celda no pasa por un pasillo de una
    /// celda y el bicho se traba contra cada esquina. Un slime grande se ve
    /// grande y se mete por donde se meten los demas, que para algo esta hecho
    /// de gelatina.</summary>
    private const float MaxColliderCells = 0.42f;

    /// <summary>Cuanto mas lento que un goblin. Pesado y sin patas: la lentitud
    /// es lo que lo hace leerse como una masa y no como un enemigo mas.</summary>
    private const float SpeedMultiplier = 0.55f;

    /// <summary>El golpe de un slime del tamanio minimo, como fraccion del
    /// golpe del goblin que se clono. Las mitades pegan menos porque pegan en
    /// proporcion a su vida — ver `ApplyStatsForHealth`.</summary>
    private const float MinDamageFactor = 0.35f;

    /// <summary>El slime mínimo tiene un cuerpo mucho más pequeño que los
    /// enemigos con los que se calibró el alcance de la cuadrícula. Acercarlo
    /// un poco compensa ese collider y deja que la daga lo alcance antes.</summary>
    private const float MinSlimeAttackRangeMultiplier = 0.96f;

    /// <summary>Cuantos slimes puede haber vivos a la vez en todo el mapa.
    ///
    /// NO ES UN LIMITE ESTETICO, es el que vuelve acotado un sistema que se
    /// duplica solo. Y NO CORTA LAS DIVISIONES: un slime que muere se parte en
    /// dos siempre, porque el encargo lo pide sin excepciones y porque una
    /// division que a veces no pasa es un bug desde la silla del jugador. Lo
    /// que el tope frena es la APARICION de nuevos — si el mapa ya esta lleno,
    /// el reloj no saca mas hasta que bajen.</summary>
    /// <summary>Cuántos puede haber vivos a la vez. Bajó de 28 a 21, otro
    /// cuarto menos: con la división de por medio el mapa se llenaba igual, y
    /// veintiocho slimes repartiéndose el botín es más persecución que
    /// pelea.</summary>
    private const int MaxAlive = 21;

    private static int aliveCount;

    /// <summary>Cuantos hay vivos ahora. Lo consulta el reloj antes de sacar
    /// otro.</summary>
    public static int AliveCount => aliveCount;

    /// <summary>Si ya se puede sacar otro.</summary>
    public static bool HasRoomForMore => aliveCount < MaxAlive;

    /// <summary>Pone la cuenta en cero. La llama `SlimeSpawner` en cada carga
    /// de escena — ver el comentario de alla.</summary>
    public static void ResetAliveCount()
    {
        aliveCount = 0;
    }

    /// <summary>EL CANDADO DE LA DIVISION. El encargo lo pide explicitamente:
    /// "evitar que un mismo slime se divida mas de una vez al morir, incluso si
    /// recibe varios eventos de danio o muerte".
    ///
    /// `Health` ya corta la segunda muerte por su cuenta (`TakeDamage` y `Kill`
    /// vuelven temprano con la vida en cero), asi que esto es un cinturon
    /// ademas de los tirantes. Va igual, porque el costo de equivocarse aca no
    /// es un bug cosmetico: son dos slimes de regalo por cada evento de mas, y
    /// eso se multiplica.</summary>
    private bool hasSplit;

    /// <summary>Si este cuerpo ya se esta destruyendo. Sin esto, un evento de
    /// muerte que llegara despues del `Destroy` haria nacer hijos de un padre
    /// que ya no existe — las "instancias huerfanas" del encargo.</summary>
    private bool dying;

    private Health health;

    // ====================== VOLVERSE CON LO RECUPERADO ======================
    //
    // Cuando junta su tope de monedas deja de pelear y camina a su agujero.
    // Allá las deposita —se pierden— y vuelve a salir curado y vacío.
    //
    // DEJA DE PELEAR DE VERDAD, y eso es lo que lo hace leerse como una
    // decisión y no como un bicho con otro ataque: no persigue, no muerde,
    // solo quiere llegar. El jugador que lo ve darse vuelta y correr tiene
    // que entender sin explicación que si no lo mata ahora, perdió eso.
    //
    // El destino es `GoblinAI.SpawnPoint`, que ya es el agujero por el que
    // salió (lo deja puesto `SlimeSpawner.Finish`, y encima garantizado
    // caminable). No hace falta recordar nada nuevo.
    private const float HomeReachedDistance = 0.6f;

    private SlimeLootStomach stomach;
    private GoblinAI brain;

    private void UpdateLootRetreat()
    {
        if (dying) return;

        if (stomach == null) stomach = GetComponent<SlimeLootStomach>();
        if (brain == null) brain = GetComponent<GoblinAI>();
        if (stomach == null || brain == null) return;

        if (!stomach.HeadingHome)
        {
            if (!stomach.WantsToLeave) return;

            stomach.MarkHeadingHome();

            // Se le apaga su propio cerebro: este método le lleva el cuerpo.
            brain.SetMovementSuppressed(true);
            return;
        }

        Vector2 home = brain.SpawnPoint;
        Vector2 here = transform.position;

        if (Vector2.Distance(here, home) <= HomeReachedDistance)
        {
            ArriveHome();
            return;
        }

        // Camina derecho, pero sin atravesar paredes: el mismo juez que usa
        // todo el resto del juego.
        Vector2 step = Vector2.MoveTowards(here, home,
            brain.MoveSpeed * Time.deltaTime);

        if (GridPathfinder.IsWalkableWorld(step, brain.ObstacleTilemaps))
            transform.position = new Vector3(step.x, step.y, transform.position.z);
    }

    /// <summary>Llegó: suelta el botín adentro del agujero, se cura y vuelve
    /// a la pelea sin nada encima.</summary>
    private void ArriveHome()
    {
        if (stomach != null) stomach.DepositAtHome();

        if (health != null) health.Heal(health.MaxHealth);

        if (brain != null) brain.SetMovementSuppressed(false);
    }

    private void Update()
    {
        UpdateLootRetreat();
    }

    private void Awake()
    {
        aliveCount++;

        health = GetComponent<Health>();
        if (health != null) health.OnDied.AddListener(HandleDied);
    }

    private void OnDestroy()
    {
        aliveCount = Mathf.Max(0, aliveCount - 1);
        dying = true;
    }

    /// <summary>El tope de divisiones de un slime recien aparecido, segun la
    /// ronda y la dificultad.
    ///
    /// EL PISO LO PONE LA DIFICULTAD Y EL TECHO TAMBIEN. La ronda mueve el
    /// valor dentro de esa franja, asi que en Facil un slime nunca llega a ser
    /// el bulto de 160 de vida ni en la ronda 30 — que es lo correcto: "pocos
    /// slimes" y "slimes enormes" no se contradicen en el encargo, pero juntos
    /// harian de Facil la dificultad con los slimes mas molestos.</summary>
    public static int TierRangeFor(int round, DifficultyLevel level, out int maxTier)
    {
        int minTier;

        switch (level)
        {
            case DifficultyLevel.Dificil:
                minTier = 1;
                maxTier = 4;        // 160 de vida: 31 cuerpos. Ver el comentario de la clase.
                break;

            case DifficultyLevel.Facil:
                minTier = 0;
                maxTier = 2;        // 40 de vida: 7 cuerpos
                break;

            default:
                minTier = 0;
                maxTier = 3;        // 80 de vida: 15 cuerpos
                break;
        }

        // Una division mas cada tres rondas. Es lo que hace que la vida suba
        // con la ronda sin que el primer slime de la ronda 2 ya sea el mas
        // grande posible.
        int byRound = Mathf.Max(1, round) / 3;

        maxTier = Mathf.Min(maxTier, minTier + 1 + byRound);
        return minTier;
    }

    /// <summary>La vida de un slime que recien aparece. Aleatoria dentro de la
    /// franja de su ronda y dificultad, y SIEMPRE `10 * 2^n` — ver el comentario
    /// de la clase.
    ///
    /// ====================== LA DIFICULTAD TAMBIEN INCLINA EL SORTEO ======================
    ///
    /// No alcanza con que cada dificultad tenga su franja: en las primeras
    /// rondas las franjas de Facil y Normal COINCIDEN —las dos arrancan en el
    /// tamanio minimo y el techo todavia no las separo— asi que sorteando
    /// parejo las dos daban exactamente los mismos slimes hasta la ronda 9.
    /// Medido en `Tools/sim_slimes.py`, que es donde salio: vida media 7.4 en
    /// las dos en la ronda 1.
    ///
    /// Con dos tiradas y quedandose con la que corresponde, la media queda
    /// ordenada en TODAS las rondas sin tocar las franjas ni perder el azar:
    /// Facil se queda con la menor (tira a chico), Dificil con la mayor (tira a
    /// grande), Normal con una sola tirada (parejo). Los tres pueden seguir
    /// sacando cualquier tamanio de su franja — lo que cambia es cuan seguido.
    ///
    /// Se eligio inclinar el sorteo y no mover las franjas porque un slime de 10
    /// de vida tiene que poder salir en Normal y en Dificil: es el que le
    /// ensenia al jugador que los chiquitos ya no se parten.</summary>
    public static int RollSpawnHealth(int round, DifficultyLevel level)
    {
        int maxTier;
        int minTier = TierRangeFor(round, level, out maxTier);

        int tier = Random.Range(minTier, maxTier + 1);

        if (level == DifficultyLevel.Facil)
        {
            tier = Mathf.Min(tier, Random.Range(minTier, maxTier + 1));
        }
        else if (level == DifficultyLevel.Dificil)
        {
            tier = Mathf.Max(tier, Random.Range(minTier, maxTier + 1));
        }

        return MinHealth << tier;
    }

    /// <summary>La escala del transform que le corresponde a esa vida.
    ///
    /// RAIZ CUADRADA, no proporcional directo. El slime es una figura plana:
    /// "el doble de grande" para algo que se ve de frente es el doble de AREA,
    /// y el area va con el cuadrado del ancho. Con proporcion directa, partir
    /// 160 en dos mitades daria dos slimes de la mitad del ANCHO, o sea un
    /// cuarto del bulto — se leeria como que al dividirse se pierde material.
    /// Con raiz, cada mitad mide 0.707 del ancho del padre y las dos juntas
    /// ocupan exactamente lo que ocupaba el padre, que es lo que tiene que
    /// pasar cuando algo se parte.</summary>
    public static float ScaleForHealth(int maxHealth)
    {
        float units = Mathf.Max(1f, maxHealth / (float)MinHealth);
        float widthInCells = Mathf.Min(MaxWidthInCells,
            MinWidthInCells * Mathf.Sqrt(units));

        return widthInCells / SpriteWidthInCells;
    }

    /// <summary>Convierte un goblin recien clonado en slime. La llaman tanto el
    /// reloj que los saca de los huecos como la division.</summary>
    public static Slime Dress(GoblinAI body, int maxHealth, int baseMinDamage,
        int baseMaxDamage, int lineageRootHealth = 0)
    {
        if (body == null) return null;

        body.name = "Slime " + maxHealth;

        // EL DIBUJO. Mismo procedimiento que la Arania, y por los mismos
        // motivos documentados alla: el goblin trae su propio animador (un
        // `SpriteSheetAnimator`, no un `Animator` de Unity) y los dos
        // implementan `IEnemyAnimator`, asi que dejar cualquiera de los dos
        // puesto hace que `UseProceduralAnimator` siga devolviendo el del
        // goblin y el cuerpo siga dibujandose como un goblin encima del slime.
        Animator unityAnimator = body.GetComponent<Animator>();
        if (unityAnimator != null) Destroy(unityAnimator);

        SpriteSheetAnimator sheet = body.GetComponent<SpriteSheetAnimator>();
        if (sheet != null) DestroyImmediate(sheet);

        ProceduralSpriteAnimator sprites = body.GetComponent<ProceduralSpriteAnimator>();
        if (sprites == null) sprites = body.gameObject.AddComponent<ProceduralSpriteAnimator>();

        sprites.ForceKind(ProceduralEnemyKind.Slime);
        body.UseProceduralAnimator();

        // EL ESTOMAGO: se traga el loot que pisa y lo muestra en la panza
        // (ver `SlimeLootStomach`). Va aca, en el vestido, para que lo tengan
        // TODOS los slimes — los que salen de una escalera y las mitades de
        // uno partido, que pasan por este mismo metodo.
        SlimeLootStomach.Ensure(body.gameObject);

        // Y el cuerpo se cambia en el acto, sin esperar el primer cambio de
        // estado: el animador procedural solo redibuja cuando le piden un
        // estado nuevo, y esos primeros cuadros son justo los de su entrada.
        SpriteRenderer renderer = body.GetComponent<SpriteRenderer>();

        if (renderer != null && SlimeSpriteFactory.Frames.Length > 0)
        {
            renderer.sprite = SlimeSpriteFactory.Frames[0];
            renderer.flipY = false;
        }

        body.MultiplyMoveSpeed(SpeedMultiplier);

        Slime slime = body.GetComponent<Slime>();
        if (slime == null) slime = body.gameObject.AddComponent<Slime>();

        slime.baseMinDamage = Mathf.Max(1, baseMinDamage);
        slime.baseMaxDamage = Mathf.Max(slime.baseMinDamage, baseMaxDamage);

        // Sin raiz declarada, este slime ES la raiz: el que sale de un hueco.
        slime.lineageRootHealth = lineageRootHealth > 0 ? lineageRootHealth : maxHealth;

        // Cuánto botín puede cargar, según su porte dentro del linaje: el
        // tronco (sin dividir) carga el máximo, el más chico el mínimo. Ver
        // `SlimeLootStomach.RollCarryLimit`.
        SlimeLootStomach stomach = body.GetComponent<SlimeLootStomach>();
        if (stomach != null)
        {
            float fraction = slime.lineageRootHealth > 0
                ? Mathf.Clamp01(maxHealth / (float)slime.lineageRootHealth)
                : 1f;

            stomach.RollCarryLimit(fraction);
        }

        slime.ApplyStatsForHealth(maxHealth);

        return slime;
    }

    /// <summary>El golpe del goblin del que salio este linaje, antes de
    /// escalarlo por tamanio.
    ///
    /// SE GUARDA EL NUMERO BASE Y NO EL YA ESCALADO, y es lo que hace que las
    /// mitades "conserven las caracteristicas correspondientes a su generacion"
    /// como pide el encargo. Escalando sobre el valor ya escalado del padre, el
    /// error se compone en cada division y un slime de cuarta generacion
    /// terminaria pegando practicamente cero.</summary>
    private int baseMinDamage = 1;
    private int baseMaxDamage = 1;

    /// <summary>La vida del slime que empezo este linaje. Se hereda hacia
    /// abajo sin cambiar.
    ///
    /// ES LO QUE EVITA QUE EL BOTIN SE MULTIPLIQUE POR QUINCE. Un slime de 80
    /// de vida deja, contando a toda su descendencia, 15 cuerpos — y cada
    /// cuerpo que muere tira el botin de un enemigo. Sin tocar nada, matar un
    /// solo slime pagaria quince veces lo que paga matar un goblin, y en
    /// Dificil treinta y una.
    ///
    /// Con el botin repartido segun la fraccion del linaje que cada cuerpo
    /// representa, el linaje entero paga aproximadamente lo que pagaria UN
    /// enemigo por cada nivel de division — cinco tiradas para el linaje mas
    /// grande posible, no treinta y una. El jugador sigue cobrando mas por un
    /// slime grande (es mas trabajo), pero en proporcion a lo que costo.
    ///
    /// ESTO ES UNA DECISION DE BALANCE QUE EL ENCARGO NO ESPECIFICA. Se tomo
    /// porque la alternativa —dejarlo como esta— no es "no decidir": es decidir
    /// que un slime vale quince enemigos, que es un cambio de economia mucho
    /// mas grande y que nadie pidio. Si se quiere otra cosa, el unico numero a
    /// tocar es el de `LootShare`.</summary>
    private int lineageRootHealth = MinHealth;

    /// <summary>Que fraccion del botin de un enemigo le toca a este cuerpo.
    /// Ver `lineageRootHealth`.</summary>
    private float LootShare
    {
        get
        {
            if (health == null) return 1f;

            float root = Mathf.Max(MinHealth, lineageRootHealth);
            return Mathf.Clamp01(health.MaxHealth / root);
        }
    }

    /// <summary>Le fija vida, tamanio, cuerpo fisico y golpe a este slime.
    ///
    /// LOS CUATRO SALEN DEL MISMO NUMERO. Es la invariante del encargo ("mas
    /// vida significa mayor tamanio") y tambien la forma de que no se puedan
    /// desincronizar: no hay un camino por el que un slime quede grande y
    /// debil, o chico y duro.</summary>
    private void ApplyStatsForHealth(int maxHealth)
    {
        maxHealth = Mathf.Max(MinHealth, maxHealth);

        GoblinAI body = GetComponent<GoblinAI>();

        if (health == null) health = GetComponent<Health>();
        if (health != null) health.SetMaxHealth(maxHealth);

        float scale = ScaleForHealth(maxHealth);

        // ESCALA ABSOLUTA: se descarta la del prefab del goblin en vez de
        // multiplicarla. Ver el mismo razonamiento en `SpiderSpawner`: el
        // prefab ya viene en escala 2, asi que multiplicar daria un bulto del
        // doble de lo que dice la cuenta de arriba.
        transform.localScale = new Vector3(scale, scale, 1f);

        // El cuerpo fisico, con tope. Se mide en unidades LOCALES porque el
        // radio se escala con el transform, asi que se divide por la escala
        // para pedir el radio en celdas de verdad.
        CircleCollider2D shape = GetComponent<CircleCollider2D>();

        if (shape != null && scale > 0.001f)
        {
            float wanted = Mathf.Min(MaxColliderCells, SpriteWidthInCells * scale * 0.5f);
            shape.radius = wanted / scale;
            shape.offset = Vector2.zero;
        }

        // EL GOLPE, EN PROPORCION A LA VIDA. Un slime de 160 pega como un
        // enemigo de verdad y uno de 10 es un estorbo — que es lo que tiene que
        // pasar para que partirlos se sienta un avance y no un castigo.
        if (body != null)
        {
            float damageFactor = MinDamageFactor * Mathf.Sqrt(maxHealth / (float)MinHealth);

            body.SetMeleeAttackRangeMultiplier(maxHealth <= MinHealth
                ? MinSlimeAttackRangeMultiplier
                : 1f);

            body.SetMeleeDamage(
                Mathf.Max(1, Mathf.RoundToInt(baseMinDamage * damageFactor)),
                Mathf.Max(1, Mathf.RoundToInt(baseMaxDamage * damageFactor)));

            // La barra, AL FINAL de todo: se arma midiendo el cuerpo, y el
            // cuerpo recien ahora mide lo que va a medir. Ver
            // `GoblinAI.RebuildHealthBar` — ese orden es justo el que estaba
            // roto cuando la Arania parecia no tener barra.
            body.RebuildHealthBar(1f / Mathf.Max(0.2f, scale), new Vector2(0f, 0.45f));

            // El botin, en proporcion a lo que este cuerpo representa de su
            // linaje. Ver `lineageRootHealth`.
            body.SetLootChanceMultiplier(LootShare);
        }
    }

    /// <summary>Murio: se parte en dos, cada mitad con la mitad de su vida.
    ///
    /// LA MITAD DE SU VIDA MAXIMA Y NO DE LA QUE LE QUEDABA, que al morir es
    /// cero. Parece obvio escrito asi, pero es el error facil de cometer aca y
    /// el resultado serian dos slimes de 0 de vida.</summary>
    private void HandleDied()
    {
        if (hasSplit || dying) return;
        hasSplit = true;

        if (health == null) return;

        int childHealth = health.MaxHealth / 2;

        // El minimo no se parte. Es la condicion de corte de toda la cadena.
        if (childHealth < MinHealth) return;

        SlimeSpawner.TrySplit(this, childHealth, baseMinDamage, baseMaxDamage,
            lineageRootHealth);
    }

    /// <summary>Donde nacen las dos mitades: a los costados del padre, lo justo
    /// para que no aparezcan encimadas una sobre la otra. El eje se elige al
    /// azar para que dos divisiones seguidas no se vean calcadas.</summary>
    public Vector2 ChildOffset(int index)
    {
        float spread = Mathf.Max(0.25f, transform.localScale.x * SpriteWidthInCells * 0.5f);

        return childAxis * (index == 0 ? -spread : spread);
    }

    private Vector2 childAxis = Vector2.right;

    private void Start()
    {
        float angle = Random.Range(0f, Mathf.PI);
        childAxis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }
}
