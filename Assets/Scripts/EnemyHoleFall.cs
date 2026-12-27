using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Qué le pasa a un enemigo que termina adentro de un hueco.
///
/// LLEGAR AHÍ ES SIEMPRE CULPA DE ALGUIEN. El pathfinding esquiva los huecos
/// (`GridPathfinder.IsWalkableWorld` los cuenta como intransitables), así que
/// un enemigo nunca camina adentro de uno por su cuenta. Si está ahí es porque
/// **algo lo empujó**: un flechazo, una explosión, el viento, la avalancha, un
/// dagazo, o el apretujón de sus propios compañeros contra el borde.
///
/// Y eso es justamente lo que vuelve esto una mecánica y no un accidente: los
/// huecos dejan de ser solo terreno a esquivar y pasan a ser **algo que el
/// jugador puede usar**. Empujar a un enemigo a un pozo es una jugada.
///
/// LO QUE DECIDE SI VUELVE ES SI EL HUECO TIENE ESCALERA, y esa regla la cuenta
/// el mapa a simple vista (2026-10-17, a pedido):
///
/// - **Hueco CON ESCALERA** → **no se muere**. Se cae, desaparece un momento, y a
///   los dos segundos vuelve a subir **con la vida que le quedaba**, trepando por
///   la misma escalera. Tiene todo el sentido: esos huecos ya son por donde
///   suben los refuerzos (ver `LadderSpawns`), así que ahí abajo hay un camino
///   de vuelta.
/// - **Pozo de lava** → se muere, y **el botín se quema con él**.
/// - **Cualquier otro hueco** (tablas sueltas, agujero pelado) → **se muere
///   igual, y sin soltar nada**. No hay escalera: no hay forma de volver.
///
/// POR QUÉ ESTO ESTÁ MEJOR QUE "NINGÚN HUECO MATA", que era la regla anterior.
/// Aquella existía por miedo a que empujar al vacío fuera un botón de "ganar"
/// gratis, porque los mapas están llenos de bordes. Pero el precio era que el
/// mapa MENTÍA: un agujero sin fondo devolvía al enemigo intacto, igual que una
/// escalera.
///
/// La escalera resuelve las dos cosas a la vez. El empujón sigue sin ser gratis
/// —se pierde el botín, que es el mismo trato que ya tenía la lava— y además
/// ahora hay que ELEGIR el borde: tirar a un goblin por la escalera te da dos
/// segundos, tirarlo por el agujero de al lado te lo saca de encima para
/// siempre. El mapa pasa a tener bordes mejores y bordes peores, que es
/// información que el jugador puede leer y usar.
/// </summary>
public class EnemyHoleFall : MonoBehaviour
{
    // ====================== LAS CAUSAS, COMO CONSTANTES ======================
    //
    // Estaban escritas a mano acá adentro, y eso ya costó un bug: el estomago
    // de los slimes (`SlimeLootStomach.DiedInTheVoid`) decidia si tirar el
    // loot buscando las palabras "hueco" o "lava" en el nombre de la causa.
    // "Caido al vacio" no contiene ninguna de las dos, asi que un slime
    // cargado que caia a un hueco comun NO se consideraba caido al vacio y
    // soltaba el botin — en el medio del pozo, flotando.
    //
    // Comparar contra la constante en vez de contra un pedazo de texto es lo
    // que impide que eso vuelva a pasar el dia que alguien reescriba el
    // cartel.
    public const string VoidCauseName = "Caído al vacío";
    public const string LavaCauseName = "Caído a la lava";

    /// <summary>Cuánto tarda en volver a subir. Dos segundos: lo suficiente
    /// para que el jugador sienta que se lo sacó de encima y alcance a hacer
    /// algo con ese tiempo, no tanto como para olvidarse de que va a
    /// volver.</summary>
    private const float ClimbBackDelay = 2f;
    private const float TutorialAllyLandingBeat = 0.2f;

    private const float FallDuration = 0.7f;
    private const float RiseDuration = 0.35f;

    private GoblinAI ai;
    private Health health;
    private Collider2D body;
    private Rigidbody2D rb;
    private SpriteRenderer[] renderers;
    private Tilemap holesTilemap;

    private bool busy;

    /// <summary>Si el hueco al que cayo tiene una escalera.
    ///
    /// Se mide contra las escaleras REGISTRADAS (`LadderSpawns`, las mismas por
    /// las que suben los refuerzos) y no contra el tile dibujado: la escalera es
    /// un dibujo dentro del hueco, asi que preguntarle al tilemap diria "hay un
    /// hueco", no "hay una escalera".
    ///
    /// La tolerancia es de poco mas de una celda porque un enemigo empujado cae
    /// en la celda del borde, no necesariamente en la celda exacta donde esta
    /// pintada la escalera.</summary>
    private bool HasLadderNear(Vector3Int cell)
    {
        if (holesTilemap == null) return false;

        Vector2 center = holesTilemap.GetCellCenterWorld(cell);

        foreach (Vector2 ladder in LadderSpawns.All)
        {
            if (Vector2.Distance(ladder, center) <= LadderReachCells) return true;
        }

        return false;
    }

    /// <summary>En celdas. 1.5 agarra la celda de la escalera y sus vecinas
    /// rectas, sin llegar a las diagonales de dos celdas de distancia.</summary>
    private const float LadderReachCells = 1.5f;

    public static void Ensure(GameObject enemy)
    {
        if (enemy == null || enemy.GetComponent<EnemyHoleFall>() != null) return;

        enemy.AddComponent<EnemyHoleFall>();
    }

    private void Awake()
    {
        ai = GetComponent<GoblinAI>();
        health = GetComponent<Health>();
        body = GetComponent<Collider2D>();
        rb = GetComponent<Rigidbody2D>();
        renderers = GetComponentsInChildren<SpriteRenderer>(true);

        GameObject holesObj = GameObject.Find("Tilemap - Holes");
        if (holesObj != null) holesTilemap = holesObj.GetComponent<Tilemap>();
    }

    private void Update()
    {
        if (busy || holesTilemap == null) return;
        if (health == null || health.CurrentHealth <= 0) return;

        // MIENTRAS ESTA APARECIENDO, NO.
        //
        // Los refuerzos suben POR LA ESCALERA DE UN HUECO (ver `LadderSpawns`
        // y `EnemySpawnLaunch.SetupClimb`): nacen parados en la celda de la
        // escalera, que es parte del hueco. Sin este resguardo, el enemigo se
        // "caia" en el mismo cuadro en que aparecia.
        //
        // Y el danio era peor que un enemigo de menos. `EnemySpawnLaunch` lo
        // hace nacer diminuto y lo va agrandando; esta caida le guardaba la
        // escala EN ESE INSTANTE —o sea, diminuta— como su tamanio normal, y
        // se la devolvia al terminar. De ahi salieron los enemigos del
        // tutorial que apenas se veian.
        //
        // `EnemySpawnLaunch` se destruye solo al aterrizar, asi que su
        // presencia es exactamente la pregunta "todavia esta llegando".
        if (GetComponent<EnemySpawnLaunch>() != null) return;

        // Y tampoco si alguien mas lo esta manejando (el Vortice, una muerte
        // en curso): la IA apagada significa que su cuerpo no es suyo ahora.
        if (ai != null && !ai.enabled) return;

        Vector3Int cell = holesTilemap.WorldToCell(transform.position);
        if (!holesTilemap.HasTile(cell)) return;

        // `HoleFall` ya sabe leer a dónde da cada hueco y si el fondo es lava —
        // lo comparten el jugador y el Centro de Energía (ver `HoleFallHazard`
        // y `EnergyCenterEffects`). Un enemigo tiene que caer al mismo lugar
        // que ellos o el mapa diría cosas distintas según quién se cae.
        if (!HoleFall.TryResolve(holesTilemap, cell, out Vector3 impact, out bool intoLava)) return;

        // UN JEFE NO SE MUERE EN UN POZO. Siempre vuelve a subir, haya escalera
        // o no, y sea lava o vacio.
        //
        // No es piedad: es que su muerte no puede ser un accidente del terreno.
        // El jefe ES el objetivo de su Grieta, asi que empujarlo a un agujero
        // resolvia la pelea entera sin pelearla — y del otro lado, si el que lo
        // empuja es el propio tumulto de enemigos, al jugador se le evapora el
        // jefe que estaba por ganar sin que el tuviera nada que ver. Las dos
        // puntas son malas por el mismo motivo: lo que decide una pelea de jefe
        // tiene que ser la pelea.
        //
        // Va ANTES del reparto de abajo para que valga tambien sobre lava, que
        // es el unico final del que ni la escalera salvaba.
        if (GetComponent<LastStandBossIdentity>() != null)
        {
            StartCoroutine(FallAndClimbBack(impact));
            return;
        }

        // EL EASTER EGG DEL GOBLIN ALIADO. Va antes del reparto de abajo
        // porque no es una forma de morir: es una forma de IRSE. Ver
        // `AllyGoblinArrival`.
        if (IsAllyPushedByDagger())
        {
            StartCoroutine(LeaveForNextFloor(impact));
            return;
        }

        if (intoLava)
        {
            StartCoroutine(SinkAndDie(impact, true));
            return;
        }

        bool ladder = HasLadderNear(cell);

        // Sin escalera no hay vuelta: el mismo final que la lava, pero con el
        // polvo violeta del vacio en vez del chapoteo naranja, y muriendo "al
        // vacio" en vez de "a la lava".
        StartCoroutine(ladder
            ? FallAndClimbBack(impact, IsTutorialAlly())
            : SinkAndDie(impact, false));
    }

    /// <summary>Lo que cuesta una caida normal: tres de vida, una vez.</summary>
    private const int FallDamage = 3;

    /// <summary>De quien es el golpe. Hace falta un nombre propio y no el del
    /// ultimo que le pego: `LastDamageSourceName` se queda pegado, y dejarle
    /// el de la daga haria que una caida posterior pareciera un empujon del
    /// jugador (ver `IsAllyPushedByDagger`).</summary>
    public const string FallSourceName = "Caída al hueco";

    /// <summary>Si este es un aliado del tutorial, que es el unico que paga
    /// la caida.
    ///
    /// Mismas dos condiciones que el easter egg y por los mismos motivos
    /// (ver `IsAllyPushedByDagger`): fuera del techo las reglas del hueco no
    /// cambian, y un goblin que nunca se convirtio se cae y se muere como
    /// siempre.</summary>
    private bool IsTutorialAlly()
    {
        return TutorialLevel.IsActive && ai != null && ai.IsConvertedAlly;
    }

    /// <summary>Cuanto tiempo despues de un dagazo sigue contando que la
    /// caida fue POR el dagazo.
    ///
    /// Hace falta una ventana y no basta con el nombre del ultimo golpe:
    /// `Health.LastDamageSourceName` se queda pegado para siempre, asi que un
    /// aliado al que le dieron un dagazo al principio del tutorial y se cayo
    /// solo diez minutos despues contaria igual. Con la ventana, lo que cuenta
    /// es el empujon — que es lo que el encargo pide.
    ///
    /// Medio segundo: el empujon de `HitFeedback` dura menos que eso, asi que
    /// alcanza para todo el viaje y no para una caida posterior.</summary>
    private const float DaggerPushWindow = 0.5f;

    /// <summary>Las tres condiciones del easter egg, juntas y en un solo
    /// lugar.
    ///
    /// SOLO EN EL TECHO. Fuera del tutorial un aliado empujado a un hueco se
    /// muere como siempre: lo que se gana aca es bajar al piso de abajo por el
    /// agujero que acaba de abrir el meteorito, y en el piso 4 no hay ningun
    /// piso de abajo al que llegar.
    ///
    /// SOLO SI ES ALIADO. Un goblin que nunca se convirtio y se cae es un
    /// goblin menos, como siempre.
    ///
    /// SOLO POR LA DAGA. Una explosion, el viento, una avalancha o el
    /// apretujon de sus propios companeros no cuentan. El nombre lo firma
    /// `PlayerMelee.SourceName`, que es una constante compartida justamente
    /// para que esto no se apague solo si alguien le cambia el nombre al
    /// arma.</summary>
    private bool IsAllyPushedByDagger()
    {
        if (!TutorialLevel.IsActive) return false;
        if (ai == null || !ai.IsConvertedAlly) return false;
        if (health == null) return false;

        return health.LastDamageSourceName == PlayerMelee.SourceName
            && Time.time - health.LastDamageTime <= DaggerPushWindow;
    }

    /// <summary>Se va al piso de abajo. NO se muere.
    ///
    /// Es la diferencia que el jugador tiene que poder leer: no hay numero de
    /// danio, ni mensaje de muerte, ni polvo violeta de caida al vacio. Hay un
    /// aliado que se tira por el agujero antes que vos, igual que el Centro de
    /// Energia, y un destello dorado que dice que eso estuvo bien.
    ///
    /// EL CUERPO SE DESTRUYE SIN MATARLO. `Health.Kill` dispararia la muerte
    /// —con su botin, su mensaje y su cadaver— y ademas se lo contaria a
    /// cualquiera que este escuchando `OnDied`. Lo que paso no es una muerte,
    /// asi que no se simula una.</summary>
    private IEnumerator LeaveForNextFloor(Vector3 impact)
    {
        busy = true;

        Disable();

        yield return Sink(impact, 0.2f, 0.5f);

        // La marca viaja; el cuerpo no. Ver `AllyGoblinArrival`.
        TutorialProgress.MarkAllyGoblinRescued();

        ArrowFx.Burst(impact, 26, new Color(1f, 0.92f, 0.5f), 0.18f, 0.6f, 0.5f);
        ArrowFx.Burst(impact, 14, new Color(0.4f, 1f, 0.5f), 0.14f, 0.5f, 0.4f);

        Destroy(gameObject);
    }

    /// <summary>La lava: se hunde y se muere, sin soltar nada.
    ///
    /// El botín se pierde a propósito. Un enemigo que cae a la lava y aun así
    /// deja sus monedas al borde convertiría el empujón en la mejor forma de
    /// matar a todo el mundo: todas las ventajas de sacárselo de encima y
    /// ninguna de las desventajas.</summary>
    /// <summary>El final sin vuelta: se hunde, se muere y no suelta nada. Lo
    /// comparten los dos huecos mortales —el pozo de lava y el hueco sin
    /// escalera— porque el final ES el mismo; lo único que cambia es el
    /// estallido y de qué se murió, y las dos cosas entran por parámetro en vez
    /// de estar fijas, que es como estaba cuando solo existía la lava.</summary>
    private IEnumerator SinkAndDie(Vector3 impact, bool intoLava)
    {
        busy = true;

        Disable();

        yield return Sink(impact, 0.25f, 0.55f);

        HoleFall.SpawnImpact(impact, intoLava);

        string cause = intoLava ? LavaCauseName : VoidCauseName;

        // `KillWithReducedLoot` con 0 es exactamente esto: muere y no suelta
        // nada. Ya existía para el Vórtice, que se lleva enemigos por un
        // motivo parecido.
        if (ai != null) ai.KillWithReducedLoot(0f, cause);
        else if (health != null) health.Kill(cause);
    }

    /// <summary>El hueco común: se cae, espera abajo, y vuelve a subir.</summary>
    private IEnumerator FallAndClimbBack(Vector3 impact, bool applyFallDamage = false)
    {
        busy = true;

        Vector3 startScale = transform.localScale;
        Vector2 climbBackTo = FindLedge(transform.position);

        Disable();

        yield return Sink(impact, 0.05f, FallDuration);

        HoleFall.SpawnImpact(impact, false);

        if (applyFallDamage && health != null)
        {
            // El número sale en el fondo, junto al impacto, mientras la caída
            // sigue siendo dueña del cuerpo. El hueco ya reproduce su sonido.
            health.TakeDamage(FallDamage, impact, FallSourceName, playHitSound: false);
            if (health.CurrentHealth <= 0)
            {
                SetVisible(false);
                yield break;
            }

            // El feedback de daño pide un empujón. Al subir no queda pendiente.
            if (ai != null) ai.ApplyKnockback(Vector2.zero, 0f);
        }

        SetVisible(false);
        yield return new WaitForSeconds(applyFallDamage ? TutorialAllyLandingBeat : ClimbBackDelay);

        SetVisible(true);

        // Vuelve en el borde del hueco y no en el fondo: sube, no reaparece.
        transform.position = new Vector3(climbBackTo.x, climbBackTo.y, transform.position.z);

        ArrowFx.Burst(climbBackTo, 12, new Color(0.55f, 0.5f, 0.45f), 0.14f, 0.4f, 0.35f);

        float elapsed = 0f;

        while (elapsed < RiseDuration)
        {
            elapsed += Time.deltaTime;
            transform.localScale = startScale * Mathf.Clamp01(elapsed / RiseDuration);

            yield return null;
        }

        transform.localScale = startScale;

        Enable();

        busy = false;
    }

    /// <summary>La bajada: se hunde girando y achicándose.
    ///
    /// Es la misma forma que la del jugador y la del Centro, y a propósito: las
    /// tres cosas se pierden por el mismo agujero, así que tienen que
    /// desaparecer igual.</summary>
    private IEnumerator Sink(Vector3 impact, float minScale, float duration)
    {
        Vector3 startPosition = transform.position;
        Vector3 startScale = transform.localScale;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float positionEased = 1f - (1f - t) * (1f - t);
            float sinkEased = t * t;

            transform.position = Vector3.Lerp(startPosition, impact, positionEased);
            transform.localScale = startScale * Mathf.Lerp(1f, minScale, sinkEased);
            transform.Rotate(0f, 0f, 260f * Time.deltaTime);

            yield return null;
        }

        transform.rotation = Quaternion.identity;
    }

    /// <summary>Por dónde vuelve a subir: la celda caminable más cercana al
    /// borde del hueco por el que se cayó.
    ///
    /// Se calcula ANTES de caerse, con el enemigo todavía arriba. Después de la
    /// caída su posición es el fondo del pozo, y buscar desde ahí daría
    /// cualquier borde — incluido uno del otro lado, que se vería como una
    /// teletransportación.</summary>
    /// <summary>El borde al que sube después de caer.
    ///
    /// ====================== EL BUCLE DE LA CALAVERA ======================
    ///
    /// Reporte: "mob calavera se quedó atorado en bucle después de caer en un
    /// hueco donde alrededor había nieve, el mob aparecía instantáneamente
    /// volviendo a caer".
    ///
    /// Y era literal: subía a la MISMA celda de la que se había caído, el
    /// hueco lo volvía a tragar en el cuadro siguiente, y así para siempre.
    ///
    /// La causa es que el hueco y el camino no son la misma pregunta:
    ///
    ///   - la caída mira `holesTilemap.HasTile(cell)`: cualquier tile pintado
    ///     ahí es un hueco, tenga el collider que tenga;
    ///   - `GridPathfinder.IsWalkable` solo bloquea una celda si el tile es un
    ///     `Tile` con `colliderType != None`.
    ///
    /// Un hueco con borde de nieve está pintado con otro asset —justamente
    /// para que la nieve se vea continua— y ese no bloquea. Para el buscador
    /// de borde la celda del hueco era perfectamente caminable, así que
    /// `FindNearestWalkable` contestaba "ya estás bien donde estás" y devolvía
    /// el mismo punto. La nieve del reporte no era el defecto: era la pista de
    /// cuáles huecos tienen el tile que no bloquea.
    ///
    /// Acá se preguntan LAS DOS COSAS, y en dos pasadas: primero una celda que
    /// sea caminable Y no sea hueco, que es el borde de verdad; y si no la hay
    /// —un hueco grande, un rincón— cualquiera que no sea hueco, porque estar
    /// mal parado es un problema y volver a caerse para siempre es otro mucho
    /// peor.</summary>
    private Vector2 FindLedge(Vector2 from)
    {
        Tilemap[] obstacles = ai != null ? ai.ObstacleTilemaps : null;

        if (obstacles == null || obstacles.Length == 0 || obstacles[0] == null) return from;
        if (holesTilemap == null) return GridPathfinder.FindNearestWalkable(from, obstacles, LedgeSearchRadius);

        Vector2 firm;
        if (TryRing(from, obstacles, true, out firm)) return firm;
        if (TryRing(from, obstacles, false, out firm)) return firm;

        return from;
    }

    /// <summary>Hasta dónde se busca el borde. Seis celdas: lo que ya usaba
    /// `FindNearestWalkable`, que es más que el radio de cualquier hueco del
    /// juego.</summary>
    private const int LedgeSearchRadius = 6;

    /// <summary>Anillo por anillo desde el centro, igual que
    /// `GridPathfinder.FindNearestWalkable` — pero descartando SIEMPRE las
    /// celdas de hueco, que es lo que esa no sabe mirar.
    ///
    /// `demandWalkable` es la diferencia entre las dos pasadas: la primera
    /// quiere un borde de verdad, la segunda se conforma con cualquier cosa
    /// que no sea el pozo.</summary>
    private bool TryRing(Vector2 from, Tilemap[] obstacles, bool demandWalkable,
        out Vector2 found)
    {
        Tilemap grid = obstacles[0];
        Vector3Int origin = grid.WorldToCell(from);

        found = from;

        for (int radius = 1; radius <= LedgeSearchRadius; radius++)
        {
            bool any = false;
            float bestDistance = float.MaxValue;

            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != radius) continue;

                    Vector3Int cell = origin + new Vector3Int(dx, dy, 0);
                    Vector3 center = grid.GetCellCenterWorld(cell);

                    // Que la celda EXISTA. Fuera del mapa no hay tiles, así que
                    // no hay nada que bloquee y todo contesta "caminable": es el
                    // mismo agujero que `FindNearestWalkable` ya tapa adentro.
                    if (!grid.cellBounds.Contains(cell)) continue;

                    // Y que no sea el pozo del que viene saliendo.
                    if (holesTilemap.HasTile(holesTilemap.WorldToCell(center))) continue;

                    if (demandWalkable && !GridPathfinder.IsWalkableWorld(center, obstacles)) continue;

                    float distance = dx * dx + dy * dy;
                    if (distance >= bestDistance) continue;

                    bestDistance = distance;
                    found = center;
                    any = true;
                }
            }

            if (any) return true;
        }

        return false;
    }

    private void SetVisible(bool visible)
    {
        if (renderers == null) return;

        foreach (SpriteRenderer renderer in renderers)
        {
            if (renderer != null) renderer.enabled = visible;
        }
    }

    private void Disable()
    {
        if (ai != null) ai.enabled = false;
        if (body != null) body.enabled = false;

        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.simulated = false;
        }
    }

    private void Enable()
    {
        if (rb != null) rb.simulated = true;
        if (body != null) body.enabled = true;
        if (ai != null) ai.enabled = true;
    }
}
