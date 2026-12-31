using UnityEngine;

/// <summary>
/// Quién decide cuándo sale una Araña, y la regla de que nunca haya dos.
///
/// UNA SOLA A LA VEZ, Y ESO NO ES UN LÍMITE TÉCNICO. Dos telarañas bomba
/// superpuestas no se leen como dos trampas: se ven como un error de dibujo, y
/// el jugador deja de poder saber dónde está atrapado y dónde no. Una enemiga
/// cuyo ataque principal es cubrir el piso solo funciona si hay un solo piso
/// cubierto. Por partida pueden salir las que sean —y salen al azar, así que
/// dos partidas no se parecen— pero de a una.
///
/// SALEN DE LOS AGUJEROS, NO DE LAS GRIETAS. Las Grietas escupen la horda; la
/// Araña no es horda. Que venga del piso, de un agujero con escalera que el
/// jugador ya cruzó diez veces sin mirar, es lo que la hace sentir una
/// irrupción y no otro enemigo de la tanda. Y además es coherente con el resto
/// de su diseño: el agujero del que sale es el mismo al que vuelve a curarse
/// (ver `SpiderAI.SetHomeHole`), así que tiene que ser un lugar del mapa y no
/// una Grieta que el jugador puede romper.
///
/// SE CLONA DEL GOBLIN ESPADA. Es el enemigo que ya pega fuerte, así que su
/// Prefab trae el daño y el ritmo de ataque ya ajustados; acá se le cambia lo
/// que la hace araña (dibujo, velocidad, tamaño) y se le suman sus piezas. El
/// día que alguien ajuste el golpe del Goblin Espada, la Araña acompaña — que
/// es exactamente lo que se quiere de un enemigo que "pega como el de espada".
/// </summary>
[DisallowMultipleComponent]
public class SpiderSpawner : MonoBehaviour
{
    /// <summary>Cada cuánto se tira la moneda, y con qué probabilidad sale
    /// cara. Lento a propósito: la Araña tiene que ser un acontecimiento, no
    /// parte del tránsito.</summary>
    private const float CheckInterval = 12f;
    private const float SpawnChance = 0.35f;

    /// <summary>Tiempo sin Araña después de eliminarla. La curación al huir
    /// sigue usando el ciclo corto de `SpiderAI`; esto solo rige una muerte.</summary>
    private const float MinRespawnAfterDeath = 120f;
    private const float MaxRespawnAfterDeath = 180f;

    /// <summary>MODO DE PRUEBA: sacaba una Arania apenas empezaba la partida,
    /// sin esperar ronda ni tirar dados.
    ///
    /// YA ESTA APAGADO, Y ERA EL BUG. Su propio comentario decia que era
    /// temporal y que habia que apagarlo, y quedo prendido: por eso aparecia
    /// una Arania en el cuadro cero de cada partida, antes incluso de la
    /// primera ronda. Apagado manda la regla de verdad, que es la de abajo.
    ///
    /// Se deja el interruptor en vez de borrar el codigo porque sigue siendo
    /// util para probarla sin jugar media partida — pero en false, que es como
    /// tiene que viajar.</summary>
    private const bool TestSpawnAtStart = false;

    /// <summary>La primera ronda en la que puede aparecer.
    ///
    /// NO EN LA PRIMERA, a proposito. La Arania cambia como se juega —te frena
    /// el piso, se te escapa, vuelve curada— y eso solo se lee como una
    /// escalada si antes hubo una ronda normal con la que compararla. De
    /// entrada seria simplemente "asi es este juego".
    ///
    /// DOS Y NO TRES: con la ronda 1 ya jugada hay con que comparar, y es el
    /// numero pedido. Lo que no cambia es nada de lo demas — el intervalo, la
    /// probabilidad y la regla de una sola viva siguen igual, asi que
    /// desbloquearla antes no la hace mas frecuente.</summary>
    private const int FirstAllowedRound = 2;

    /// <summary>No aparece encima del jugador ni del otro lado del mapa: lo
    /// primero sería una emboscada injusta, lo segundo haría que nunca se
    /// entere de que salió.</summary>
    private const float MinDistanceFromPlayer = 6f;
    private const float MaxDistanceFromPlayer = 16f;

    /// <summary>Cuánto mide el NUCLEO de la Araña, en celdas.
    ///
    /// CHICO A PROPOSITO: la Araña son las patas, no la bola. El núcleo es
    /// apenas el punto del que salen (ver `SpiderSpriteFactory`), y lo que
    /// define su tamaño en pantalla es el alcance de las patas
    /// (`SpiderLegs.LegReach`). Un núcleo grande tapa las patas, que fue
    /// exactamente el problema de la primera versión.
    ///
    /// SE FIJA UN TAMAÑO, NO SE MULTIPLICA EL DEL GOBLIN. Antes esto era un
    /// factor aplicado ENCIMA de la escala del Prefab del Goblin Espada, que ya
    /// viene en 2 — y el resultado eran más de tres celdas de bulto rojo.
    /// Partiendo de una medida en celdas, el tamaño es el que uno lee acá y no
    /// el resultado de multiplicar tres números que viven en archivos
    /// distintos.</summary>
    private const float SpiderWidthInCells = 0.55f;

    /// <summary>Cuánto mide el dibujo del cuerpo a escala 1: 40 píxeles a 32
    /// por unidad (ver `SpiderSpriteFactory`). Está acá para que la cuenta de
    /// arriba se pueda seguir sin abrir el otro archivo.</summary>
    private const float SpiderSpriteCells = 20f / 32f;

    /// <summary>Radio del collider que cubre solo el cuerpo visible de la araña.
    ///
    /// CHICO, Y MAS CHICO QUE LAS PATAS. Las patas se estiran mucho más allá
    /// del núcleo, pero son un dibujo: si el collider abarcara todo lo que se
    /// ve, la Araña se trabaría contra cada mueble y cada esquina —que es lo
    /// que pasaba— porque estaría tratando de meter dos celdas de cuerpo por
    /// huecos de una.
    ///
    /// Que el cuerpo físico sea el núcleo y nada más es además lo correcto para
    /// una araña: las patas pasan por encima de las cosas.</summary>
    private const float SpiderColliderRadiusCells = 0.30f;

    /// <summary>El lado de la ZONA DE DAÑO, que es otra cosa que el cuerpo
    /// físico de arriba: solo la usan los proyectiles y no choca con nada.
    ///
    /// Más grande que el dibujo del cuerpo (0,55) para que apuntarle al medio
    /// no sea exigente, y más chica que las patas para que no se pueda acertar
    /// al aire que hay entre ellas.</summary>
    private const float SpiderHurtboxCells = 0.78f;

    /// <summary>Y cuánto más rápida. Entre la Rata y el Goblin: se mueve como
    /// bicho, no como soldado.</summary>
    private const float SpiderSpeedMultiplier = 1.45f;

    /// <summary>Por cuánto se le multiplica la vida del Goblin Espada.
    ///
    /// DONDE QUEDA PARADA, que es la unica forma de saber si un numero asi esta
    /// bien. El Goblin Espada tiene 24, y es el enemigo comun mas duro; la
    /// Tortuga tiene 55 y es el tanque del juego sin ser jefe; un jefe de
    /// Grieta termina entre 1800 y 3000.
    ///
    /// x5 la deja en 120: mas del doble que la Tortuga, o sea claramente la
    /// enemiga mas dura que no es un jefe — y a mas de quince veces de
    /// distancia del jefe mas flojo, asi que no hay riesgo de que se confunda
    /// con uno. Y encima se cura cuando huye, asi que lo que el jugador tiene
    /// que aguantar de verdad es mas que esos 120.
    ///
    /// SE MULTIPLICA, NO SE FIJA UN NUMERO, por lo mismo que se clona del
    /// Goblin Espada en vez de copiarle los valores: el dia que alguien toque
    /// la vida del Goblin —o la dificultad, que ya se aplico cuando esto
    /// corre— la Arania acompania sola.</summary>
    private const float SpiderHealthMultiplier = 5f;

    /// <summary>Un tercio del mordisco del Goblin Espada, que es de donde la
    /// Arania saca sus numeros base (3 a 6, ver `GoblinSword.prefab`): le queda
    /// 1 a 2.
    ///
    /// POR QUE SOLO LA MORDIDA. La Arania tiene tres formas de lastimar —muerde,
    /// escupe tela y, la de lava, quema— y con x5 de vida aguanta lo suficiente
    /// como para usar las tres en la misma pelea. El problema no era cuanto
    /// pega en total: era que el mordisco solo ya competia con el de un jefe,
    /// asi que acercarsele era perder media barra sin haber hecho nada mal. La
    /// tela y la quemadura quedan intactas porque esas SI se pueden ver venir y
    /// esquivar.
    ///
    /// Va multiplicado y no escrito a mano para que siga siendo un tercio DE LO
    /// QUE SEA que valga el Goblin Espada: si manianan alguien le sube el dano
    /// base o la dificultad lo escala, la proporcion se mantiene sola.</summary>
    private const float SpiderMeleeDamageMultiplier = 1f / 3f;

    /// <summary>Con qué probabilidad la que sale es la de Lava, EN LOS MAPAS
    /// QUE TIENEN LAVA. Donde no hay pozos no sale nunca — no es una tirada que
    /// falla, es que no tiene de dónde salir.
    ///
    /// Menos de la mitad a propósito. La de Lava es la versión cara de la misma
    /// idea, y lo que la hace valer es encontrarse con la normal lo bastante
    /// seguido como para notar la diferencia. Si saliera siempre que hay un
    /// pozo, "hay lava en el mapa" pasaría a significar "hay araña de fuego" y
    /// dejaría de ser una sorpresa para ser una regla.</summary>
    private const float LavaVariantChance = 0.4f;

    /// <summary>Cada cuánto cobra su quemadura al golpear, y cuánto dura. Ver
    /// `GoblinAI.EnableBurnOnHit`: el límite real es el cooldown de ataque, así
    /// que esto solo define la forma del rastro que deja.</summary>
    private const float LavaBurnTickInterval = 0.8f;
    private const float LavaBurnDuration = 2.6f;

    /// <summary>Cuanto mas grande que la normal es su barra de vida, y a que
    /// altura va.
    ///
    /// MAS GRANDE PORQUE ES MAS DURA. Una barra que se vacia despacio sin
    /// avisar nada se lee como un enemigo esponja; una barra visiblemente mas
    /// grande dice "esta aguanta" ANTES del primer flechazo, que es cuando el
    /// jugador todavia puede decidir como pelearla. Y 1.35 esta lejos del jefe,
    /// que ademas de barra tiene numero de vida y el doble de tamanio.
    ///
    /// Y MAS ALTA PORQUE LA ARANIA SON LAS PATAS. Su cuerpo es un nucleo chico,
    /// pero las patas se estiran casi una celda alrededor (ver
    /// `SpiderLegs.LegReach`): a la altura normal, la barra caeria justo encima
    /// de ellas.</summary>
    private const float SpiderHealthBarScale = 1.35f;
    private static readonly Vector2 SpiderHealthBarOffset = new Vector2(0f, 0.95f);

    /// <summary>La que está viva ahora, si hay alguna. Estático porque la regla
    /// es del juego entero, no de este componente: aunque alguien pusiera dos
    /// spawners, la araña seguiría siendo una.</summary>
    private static GoblinAI alive;
    private static bool respawnPending;
    private static float respawnAt;
    private static bool allyRespawnPending;
    private static float allyRespawnAt;

    private static Transform player;
    private float timer;

    /// <summary>True si hay una Araña en el mapa ahora mismo.</summary>
    public static bool AnyAlive
    {
        get { return alive != null; }
    }

    /// <summary>Se crea sola al cargar la escena, como `UiDrawsOnTop`: no hace
    /// falta que nadie se acuerde de ponerla, y así vale también cuando el
    /// nivel se recarga.</summary>
    /// <summary>Se instala al arrancar Y EN CADA CARGA DE ESCENA.
    ///
    /// LO SEGUNDO ES LO QUE FALTABA, y era la razón por la que la Araña no
    /// aparecía nunca. `RuntimeInitializeOnLoadMethod` corre UNA SOLA VEZ en
    /// toda la sesión, no una por escena — y este juego tiene una sola escena
    /// que se recarga entera para cambiar de nivel, para morir y para
    /// reintentar. O sea que el objeto que se creaba al arrancar se destruía en
    /// la primera recarga y no lo volvía a crear nadie.
    ///
    /// Con el tutorial de por medio era todavía peor: el instalador corría en
    /// el techo, veía que el tutorial estaba activo, se iba — y no volvía a
    /// correr nunca, así que el nivel 1 arrancaba sin spawner.
    ///
    /// Enganchándose a `sceneLoaded` se instala en cada nivel, con el estado
    /// fresco que corresponde a ese nivel.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        InstallNow();

        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene,
        UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        InstallNow();
    }

    private static void InstallNow()
    {
        // Los estáticos sobreviven a la recarga de escena, pero la Araña que
        // apuntaban no: sin esto, un nivel nuevo empezaría creyendo que ya hay
        // una viva y no saldría ninguna nunca más.
        alive = null;
        player = null;
        allyRespawnPending = false;

        if (FindObjectOfType<SpiderSpawner>() != null) return;

        GameObject obj = new GameObject("SpiderSpawner");
        obj.AddComponent<SpiderSpawner>();
    }

    private void Start()
    {
        // Ver `TestSpawnAtStart`: esto se va cuando termine la prueba.
        if (TestSpawnAtStart && !TutorialLevel.IsActive) testSpawnDone = TrySpawn();
    }

    private void Update()
    {
        // EN EL TUTORIAL NO, NUNCA. El techo es una secuencia guionada: cada
        // cosa que aparece ahí está puesta para enseñar algo, en un orden
        // pensado. Una Araña suelta no enseña nada —todavía no hay con qué
        // pelearla— y rompe lo único que el tutorial tiene que hacer bien, que
        // es ir de a una cosa por vez.
        //
        // SE PREGUNTA ACA Y NO AL INSTALAR porque el techo y el nivel 1 son LA
        // MISMA ESCENA, separados por un flag (ver `TutorialLevel.IsActive`).
        // Decidido una sola vez al instalar, la respuesta quedaba congelada en
        // la del techo.
        if (TutorialLevel.IsActive) return;

        // Una retirada aliada usa exactamente el tiempo de curación normal,
        // sin esperar al siguiente intento aleatorio de 12 segundos. La
        // siguiente instancia vuelve hostil mediante TrySpawn/Dress.
        if (allyRespawnPending)
        {
            if (alive != null)
            {
                allyRespawnPending = false;
                return;
            }
            if (Time.time < allyRespawnAt) return;

            allyRespawnPending = false;
            if (CurrentRound() >= FirstAllowedRound && TrySpawn()) return;

            // Si el piso no tiene un punto válido ahora, volver a buscar en
            // el ciclo normal del spawner en vez de insistir cada frame.
            timer = 0f;
            return;
        }

        // LA DE PRUEBA SE REINTENTA HASTA QUE SALE. En `Start` puede fallar sin
        // que sea culpa de nadie: las escaleras las registra el generador
        // mientras arma el nivel, y si todavia no hay ninguna anotada el sorteo
        // de agujero no devuelve nada. Sin reintento, probar la Arania
        // dependeria de ganarle una carrera al generador.
        //
        // Sale UNA sola: en cuanto una aparece, esto no vuelve a correr.
        if (TestSpawnAtStart && !testSpawnDone)
        {
            testRetryTimer -= Time.deltaTime;

            if (testRetryTimer <= 0f)
            {
                testRetryTimer = 1f;
                testSpawnDone = TrySpawn();

                if (!testSpawnDone) ReportFailureOnce();
            }

            return;
        }

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        timer = CheckInterval;

        if (alive != null) return;

        // Una muerte real deja 2–3 minutos de descanso. Si una Araña aliada
        // alcanzó su refugio, usa el tiempo de curación normal calculado por
        // SpiderAI. En ambos casos el regreso está garantizado si el mapa
        // ofrece un sitio válido; los intentos habituales siguen siendo aleatorios.
        if (respawnPending)
        {
            if (Time.time < respawnAt) return;

            respawnPending = false;
            if (CurrentRound() >= FirstAllowedRound && TrySpawn()) return;

            // Si ese mapa no permite colocarla justo ahora, el generador vuelve
            // a sus intentos habituales en el siguiente ciclo.
            timer = 0f;
        }

        if (CurrentRound() < FirstAllowedRound) return;
        if (Random.value > SpawnChance) return;

        TrySpawn();
    }

    private bool testSpawnDone;
    private float testRetryTimer;
    private int failedAttempts;

    /// <summary>Si despues de varios intentos la Arania no sale, LO DICE Y DICE
    /// POR QUE.
    ///
    /// Sin esto, "no aparece" es una espera sin respuesta: el jugador no tiene
    /// forma de distinguir entre mala suerte, un mapa sin escaleras, un prefab
    /// que no se encontro o un bug — y desde afuera las cuatro se ven igual.
    /// Un aviso que nombra la causa convierte eso en algo que se arregla.
    ///
    /// UNA SOLA VEZ: esto corre cada segundo, y un aviso por segundo en la
    /// consola tapa todo lo demas.</summary>
    private void ReportFailureOnce()
    {
        failedAttempts++;
        if (failedAttempts != 5) return;

        string reason;

        if (GameObject.FindWithTag("Player") == null) reason = "no hay jugador en la escena";
        else if (LadderSpawns.Count == 0) reason = "el mapa no registro ningun agujero con escalera";
        else if (WaveManager.FindPrefabForType("goblinSword") == null) reason = "no se encontro el prefab 'goblinSword' en WaveManager";
        else reason = "hay agujeros y prefab, pero el spawn fallo igual";

        Debug.LogWarning("ARANIA: no pudo salir despues de 5 intentos -> " + reason, this);
    }

    /// <summary>En que ronda va la partida. 1 si todavia no hay quien lleve la
    /// cuenta — asi, sin `RoundManager`, la Arania simplemente no sale en vez
    /// de salir siempre.</summary>
    private static int CurrentRound()
    {
        RoundManager rounds = FindObjectOfType<RoundManager>();
        return rounds != null ? rounds.CurrentRound : 1;
    }

    private bool TrySpawn()
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj == null) return false;

            player = playerObj.transform;
        }

        // DE DONDE SALE DECIDE CUAL SALE. No se sortea la variante y después
        // se le busca lugar: se mira qué tiene el mapa. Una Araña de Lava sin
        // pozo al que volver sería una Araña a la que le falta la mitad de su
        // comportamiento.
        bool lava = LavaPit.PitCount > 0 && Random.value < LavaVariantChance;

        Vector2 hole = Vector2.zero;

        if (lava && !LavaPit.TryPickRandomLavaCell(out hole)) lava = false;

        // `LadderSpawns` ya sabe elegir un agujero con escalera a una distancia
        // razonable del jugador — es el mismo que usan los refuerzos, así que
        // la Araña aparece por donde el jugador ya aprendió que aparecen cosas.
        if (!lava && !TryPickHole(out hole)) return false;

        GoblinAI prefab = WaveManager.FindPrefabForType("goblinSword");
        if (prefab == null) return false;

        GoblinAI spider = Instantiate(prefab, new Vector3(hole.x, hole.y, 0f), Quaternion.identity);
        if (spider == null) return false;

        Dress(spider, hole, lava);

        alive = spider;
        allyRespawnPending = false;
        return true;
    }

    /// <summary>El agujero por el que sale, y al que vuelve a curarse.
    ///
    /// Primero el sorteo normal (ni encima del jugador ni del otro lado del
    /// mapa). Si ninguno entra en esa franja —mapa chico, o el jugador parado
    /// justo al lado del unico agujero— se toma cualquiera antes que no sacar
    /// ninguna: que la Arania aparezca un poco lejos es peor que una Arania que
    /// nunca aparece.
    ///
    /// Y NINGUNO CON LAVA. La Arania normal no se refugia en lava (ver
    /// `SpiderAI.SetHomeHole`, que ademas lo rechaza por su cuenta). Se filtra
    /// tambien ACA, y no solo alla, porque son dos preguntas distintas: alla es
    /// "acepto este agujero?" y aca es "cual le doy?". Si solo rechazara el
    /// cerebro, el sorteo seguiria pudiendo entregarle el unico malo del mapa y
    /// la Arania saldria sin refugio por mala suerte.</summary>
    private static bool TryPickHole(out Vector2 hole)
    {
        if (LadderSpawns.TryPickNear(player.position, MinDistanceFromPlayer, MaxDistanceFromPlayer, out hole)
            && !IsLavaHole(hole))
        {
            return true;
        }

        // El respaldo recorre TODOS en orden al azar en vez de sortear uno solo:
        // sorteando, un mapa con un agujero de lava podria devolver justo ese y
        // dejar a la Arania sin salir, teniendo otros buenos al lado.
        if (LadderSpawns.Count > 0)
        {
            int start = Random.Range(0, LadderSpawns.Count);

            for (int i = 0; i < LadderSpawns.Count; i++)
            {
                Vector2 candidate = LadderSpawns.All[(start + i) % LadderSpawns.Count];
                if (IsLavaHole(candidate)) continue;

                hole = candidate;
                return true;
            }
        }

        hole = Vector2.zero;
        return false;
    }

    private static bool IsLavaHole(Vector2 worldPosition)
    {
        return LavaPit.IsLava(LavaTerrain.ToCell(worldPosition));
    }

    /// <summary>Convierte un Goblin Espada recién clonado en Araña.</summary>
    private static void Dress(GoblinAI spider, Vector2 hole, bool lava)
    {
        spider.name = lava ? "Arana de Lava" : "Arana";

        // ESCALA ABSOLUTA: se descarta la del Prefab en vez de multiplicarla.
        // Ver `SpiderWidthInCells`.
        float scale = SpiderWidthInCells / SpiderSpriteCells;
        spider.transform.localScale = new Vector3(scale, scale, 1f);

        // Y EL CUERPO FISICO SE AJUSTA AL DIBUJO.
        //
        // El collider viene del Goblin Espada y esta medido para la escala 2 de
        // SU Prefab. Al fijarle a la Arania su propia escala, ese collider se
        // encoge con ella y queda mucho mas chico que el bulto que se ve: las
        // flechas le pasarian por encima del cuerpo sin tocarla, y el jugador
        // no tendria forma de entender por que falla si le apunta al medio.
        //
        // El Prefab usa BoxCollider2D, no CircleCollider2D: el ajuste anterior
        // no encontraba ningún collider y dejaba el área de impacto en 0.32,
        // mucho más estrecha que el cuerpo. El nuevo diámetro mundial es 0.60,
        // ligeramente mayor que el cuerpo (~0.55) y todavía sin abarcar patas.
        Collider2D bodyCollider = spider.GetComponent<Collider2D>();
        if (bodyCollider != null && scale > 0.001f)
        {
            float localDiameter = SpiderColliderRadiusCells * 2f / scale;

            CircleCollider2D circle = bodyCollider as CircleCollider2D;
            if (circle != null)
            {
                circle.radius = SpiderColliderRadiusCells / scale;
                circle.offset = Vector2.zero;
            }
            else
            {
                BoxCollider2D box = bodyCollider as BoxCollider2D;
                if (box != null)
                {
                    box.size = new Vector2(localDiameter, localDiameter);
                    box.offset = Vector2.zero;
                }
                else
                {
                    CapsuleCollider2D capsule = bodyCollider as CapsuleCollider2D;
                    if (capsule != null)
                    {
                        capsule.size = new Vector2(localDiameter, localDiameter);
                        capsule.offset = Vector2.zero;
                    }
                }
            }
        }

        // ====================== Y LAS FLECHAS LE PEGAN A LO QUE SE VE ======================
        //
        // Reporte: "la araña evade demasiadas flechas y es difícil golpearla".
        //
        // AGRANDAR EL COLLIDER DE ARRIBA HABRIA SIDO EL ERROR. Ese es el cuerpo
        // FISICO, y el comentario de `SpiderColliderRadiusCells` explica por qué
        // es chico a propósito: con un cuerpo más ancho que el núcleo la Araña
        // se traba contra cada mueble y cada esquina, que es un defecto que ya
        // se arregló una vez. Además empujaría al jugador desde más lejos de lo
        // que el dibujo justifica.
        //
        // Se hace como en la Calavera, que tenía exactamente este problema (ver
        // `SkeletonSpawner`): una ZONA DE DAÑO aparte, que es un trigger y no
        // choca con nada, y que `Arrow` resuelve hacia el `Health` del padre.
        // Así el disparo se vuelve más generoso sin tocar ni la navegación, ni
        // el empuje, ni la vida, ni las patas.
        //
        // LA MEDIDA. El cuerpo visible mide `SpiderWidthInCells` (0,55) y el
        // collider físico 0,60 de diámetro. La zona de daño va a 0,78: un 42%
        // más que el dibujo del cuerpo, y todavía muy por dentro de las patas,
        // que se estiran bastante más allá. "Modestamente", como pedía el plan.
        //
        // Se divide por `scale` porque `ConfigureProjectileHurtbox` habla en
        // unidades del sprite y el hijo hereda la escala del cuerpo.
        if (scale > 0.001f)
            spider.ConfigureProjectileHurtbox(
                Vector2.one * (SpiderHurtboxCells / scale), Vector2.zero);

        // EL DIBUJO. Se le fuerza el animador procedural a `Spider` y se le
        // saca el Animator real, si traía uno: el del Goblin Espada reproduce
        // clips de un goblin, y dejarlo prendido pondría a la araña a hacer la
        // animación de espadazo con un cuerpo que no tiene brazos.
        // EL ANIMATOR DEL GOBLIN SE DESTRUYE, NO SE APAGA.
        //
        // Apagado seguía ahí, y bastaba con que cualquier cosa lo volviera a
        // prender —un reinicio de estado, un componente que lo busque por
        // GetComponent— para que el cuerpo volviera a ser un goblin. Y eso es
        // exactamente lo que se veía: patas de araña moviéndose debajo de un
        // goblin con espada, que leído de afuera parece que spawnearon dos
        // bichos encimados.
        //
        // Una Araña no vuelve a ser un Goblin Espada nunca, así que el Animator
        // no tiene para qué seguir existiendo. Destruirlo cierra la puerta.
        // EL GOBLIN NO USA EL `Animator` DE UNITY: usa un `SpriteSheetAnimator`
        // propio. Esa era la pieza que faltaba — yo estaba destruyendo un
        // componente que el Prefab del Goblin Espada ni siquiera tiene, así que
        // el dibujo del goblin seguía pintándose cuadro a cuadro por encima de
        // la Araña.
        //
        // Y ADEMAS LOS DOS IMPLEMENTAN `IEnemyAnimator`, que es lo que hacía
        // que ni cambiar de animador alcanzara: `UseProceduralAnimator` pide
        // `GetComponent<IEnemyAnimator>()`, y con los dos puestos devolvía el
        // del goblin. Sacándolo, queda uno solo y no hay con qué confundirse.
        //
        // Se destruyen los dos tipos porque un Prefab futuro podría traer
        // cualquiera de los dos, y ninguno tiene sentido sobre una Araña.
        Animator unityAnimator = spider.GetComponent<Animator>();
        if (unityAnimator != null) Destroy(unityAnimator);

        SpriteSheetAnimator sheetAnimator = spider.GetComponent<SpriteSheetAnimator>();
        if (sheetAnimator != null) DestroyImmediate(sheetAnimator);

        // GoblinReactionSheets también reemplaza el SpriteRenderer al recibir
        // daño o atacar. La araña hereda esa referencia durante Awake; quitar el
        // componente y su caché impide que vuelva a dibujar un goblin sobre ella.
        spider.SuppressGoblinReactionSheets();

        ProceduralSpriteAnimator sprites = spider.GetComponent<ProceduralSpriteAnimator>();
        if (sprites == null) sprites = spider.gameObject.AddComponent<ProceduralSpriteAnimator>();

        sprites.ForceKind(ProceduralEnemyKind.Spider);

        // Y recien ahora se le dice que mire ahi. El orden importa: primero la
        // fabrica correcta, despues el cambio de animador — al reves, el
        // animador procedural arrancaria dibujando una serpiente.
        spider.UseProceduralAnimator();

        // Y EL CUERPO SE CAMBIA EN EL ACTO, sin esperar al primer cambio de
        // animación. El animador procedural solo redibuja cuando le piden un
        // estado NUEVO, así que entre que la Araña nace y que da su primer paso
        // podían pasar varios cuadros mostrando el sprite del goblin. Son pocos
        // cuadros, pero son justo los de su entrada.
        SpriteRenderer body = spider.GetComponent<SpriteRenderer>();

        if (body != null && SpiderSpriteFactory.Frames.Length > 0)
        {
            body.sprite = SpiderSpriteFactory.Frames[0];
            body.flipY = false;
        }

        // Las ocho patas y el cerebro propio. `GoblinAI.Awake` ya corrió (el
        // Instantiate lo dispara), así que se agregan acá en vez de esperar que
        // él las agregue — es el mismo motivo por el que la Tortuga tiene su
        // respaldo horneado: lo que depende del orden de Awake, falla callado.
        SpiderLegs.Ensure(spider.gameObject);

        SpiderAI brain = SpiderAI.Ensure(spider.gameObject);

        if (brain != null)
        {
            // EL ORDEN NO ES NEGOCIABLE: primero se la hace de lava y después
            // se le da el refugio. Al revés, `SetHomeHole` todavía la ve como
            // una Araña normal y le rechaza el pozo por tener lava (ver
            // `SpiderAI.SetHomeHole`) — saldría sin refugio, o sea sin huida ni
            // curación, que es justo la mitad de lo que la hace una Araña.
            if (lava) brain.MakeLavaVariant();

            brain.SetHomeHole(hole);
        }

        if (lava)
        {
            // SE PARA AL BORDE, NO ADENTRO. Nace en el centro del pozo porque
            // ahí es donde vive, pero el centro es lava: dejarla ahí sería
            // dejarla sobre una celda por la que su propio buscador de caminos
            // no pasa (ver 3.4), y no tendría cómo salir. Sale al piso más
            // cercano, que además se lee como lo que es — acaba de treparse.
            //
            // Se usa la lista de obstáculos del cerebro compartido, la misma
            // que usa para todo lo demás: una segunda forma de preguntar qué es
            // caminable sería una segunda forma de equivocarse.
            Vector2 ledge = GridPathfinder.FindNearestWalkable(hole, spider.ObstacleTilemaps, 8);
            spider.transform.position = new Vector3(ledge.x, ledge.y, 0f);

            spider.EnableBurnOnHit(LavaBurnTickInterval, LavaBurnDuration);

            ArrowFx.Burst(ledge, 30, new Color(1f, 0.5f, 0.12f), 0.16f, 0.6f, 0.7f);
        }

        spider.MultiplyMoveSpeed(SpiderSpeedMultiplier);

        // LA VIDA, SOBRE LO QUE YA TIENE. Acá la dificultad y cualquier ajuste
        // del Prefab ya están aplicados —esto corre después del `Awake` del
        // clon— así que multiplicar deja a la Araña a x5 del Goblin Espada de
        // ESTA partida, y no de uno teórico.
        Health health = spider.GetComponent<Health>();

        if (health != null)
        {
            health.SetMaxHealth(Mathf.RoundToInt(health.MaxHealth * SpiderHealthMultiplier));
        }

        // Y LA BARRA, AL FINAL DE TODO. Tiene que ir después del cambio de
        // escala: se arma midiendo el cuerpo, y el cuerpo recién ahora mide lo
        // que va a medir. Ver `GoblinAI.RebuildHealthBar` — ese orden es
        // justamente el que estaba roto y por el que la Araña parecía no tener
        // barra.
        spider.RebuildHealthBar(SpiderHealthBarScale, SpiderHealthBarOffset);

        // El zigzag de la Rata, pero más marcado: es la mitad "rata" de sus
        // stats. Sin esto caminaría en línea recta como un goblin y se vería
        // como un goblin rojo y gordo.
        RatAgility.Ensure(spider.gameObject);

        // EL MORDISCO, AL FINAL DE TODO. Va despues de `RatAgility` porque esa
        // tambien toca el dano al sortearle el tamanio del cuerpo (ver
        // `GoblinAI.ApplyBodyScale`): aplicando el tercio al final, lo que
        // queda es un tercio del numero definitivo y no de uno intermedio.
        spider.MultiplyMeleeDamage(SpiderMeleeDamageMultiplier);
    }

    /// <summary>La Araña murió: se libera el lugar para que pueda salir otra
    /// más adelante. Lo llama `GoblinAI` al morir.</summary>
    public static void NotifyDied(GoblinAI spider)
    {
        if (alive != spider) return;

        alive = null;
        respawnPending = true;
        respawnAt = Time.time + Random.Range(MinRespawnAfterDeath, MaxRespawnAfterDeath);
        allyRespawnPending = false;
    }

    /// <summary>La Araña aliada alcanzó su refugio para curarse. No es una
    /// muerte: libera el cupo sin pasar por Health/loot y agenda el regreso de
    /// una Araña hostil tras el mismo tiempo de recuperación que tenía antes
    /// de retirarse.</summary>
    public static bool NotifyAllyRetreated(GoblinAI spider, float recoverySeconds)
    {
        if (spider == null || !spider.IsConvertedAlly || alive != spider) return false;

        alive = null;
        allyRespawnPending = true;
        allyRespawnAt = Time.time + Mathf.Max(0f, recoverySeconds);
        return true;
    }
}
