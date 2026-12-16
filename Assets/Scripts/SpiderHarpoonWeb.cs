using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// El arpón de la Araña: una telaraña que sale con hilo, y si engancha, te
/// trae.
///
/// ====================== ES UN ATAQUE PENSADO, NO UN TIRO MÁS ======================
///
/// La Araña tiene ya dos ataques que llenan el piso de tela — uno escupido y
/// una bomba. Los dos son de ÁREA: castigan dónde estás parado. Este es lo
/// contrario y por eso vale la pena: se planta, te APUNTA (predice dónde vas
/// a estar, no dónde estás) y tira un hilo. Si acierta, no te hace daño de
/// entrada: te arrastra hasta ella y recién ahí te pega. La pregunta que le
/// hace al jugador también es otra — no es "dónde piso" sino "cómo me muevo
/// para que no me lea".
///
/// SE QUEDA QUIETA MIENTRAS DURA, y eso no es un detalle de animación: es lo
/// que lo vuelve justo. Una araña que te arrastra mientras sigue corriendo es
/// imposible de leer; una que se planta para apuntar está diciendo en voz
/// alta lo que va a hacer, y plantada es además un blanco fácil. El precio de
/// este ataque lo paga ella.
///
/// ====================== SOLO AL JUGADOR (O A UN ALIADO) ======================
///
/// Pedido explícito, y además es lo coherente: un ataque "calculado y
/// premeditado con puro focus al player" no tiene sentido contra un goblin —
/// la Araña no pelea contra ellos. El hilo nunca engancha enemigos.
///
/// ====================== NO SE PUEDE FORCEJEAR ======================
///
/// A diferencia de la telaraña grande que queda fija en el piso, de este no
/// hay escapatoria hasta que te da el primer golpe. Es
/// lo que lo hace temible, y lo que obliga a que tenga aviso, alcance
/// limitado y cooldown largo: un agarre sin salida que además fuera
/// instantáneo y sin anuncio sería injusto.
/// </summary>
public class SpiderHarpoonWeb : MonoBehaviour
{
    // ---- los knobs ----

    /// <summary>Lo que tarda en apuntar antes de tirar. Es el aviso: sin él,
    /// un agarre del que no se puede salir sería una multa.</summary>
    public const float AimSeconds = 0.75f;

    /// <summary>Velocidad del hilo al salir y al volver. Vuelve más rápido de
    /// lo que fue: lo que se lee es un tirón, no un paseo.</summary>
    // ====================== QUIEN ESTA SIENDO ARRASTRADO ======================
    //
    // Esto existe por un efecto cruzado que no se ve leyendo ninguno de los
    // dos lados por separado: mientras el arpón trae al jugador, la
    // habilidad Energía Estática (`StaticPullAbility`) seguía arrastrando
    // los Centros de Energía DETRÁS del jugador, cuadro a cuadro. O sea que
    // el Centro terminaba viajando hasta la Araña, como si la telaraña lo
    // hubiera enganchado a él.
    //
    // Ninguna tela de la Araña apunta nunca a un Centro —todas resuelven su
    // blanco con `FindWithTag("Player")` o con un `GoblinAI`—, así que el
    // arreglo no es sacar un ataque: es que el imán del jugador sepa que al
    // jugador lo están llevando a la fuerza.
    //
    // Es un contador y no un booleano por la misma razón que `PlayerInputLock`
    // lo es: el día que haya dos Arañas, la primera en soltar no tiene que
    // apagarle el estado a la otra.
    private static int dragHolds;

    /// <summary>Si algún arpón está arrastrando al jugador ahora mismo.</summary>
    public static bool DraggingPlayer => dragHolds > 0;

    // ====================== SOLTARSE ES CUESTION DE DAGAZOS ======================
    //
    // Antes de este agarre no había escapatoria: te traía y te mordía, y lo
    // único que podías hacer era haber esquivado el hilo. Ahora se rompe a
    // golpes de daga.
    //
    // CUENTA GOLPES, NO DAÑO. Explícito en el pedido, y además es lo que lo
    // hace legible: con el daño contando, una daga mejorada soltaría en un
    // golpe y el forcejeo desaparecería justo para quien más ha jugado. Con
    // golpes, el forcejeo dura lo mismo toda la partida.
    //
    // AHORA SI HAY AVISO, y es un cambio de opinion despues de jugarlo. Antes
    // no habia ninguno a proposito —"no sabes si falta uno o cinco, asi que
    // pegas todo lo que podes"— y el problema es que eso solo funciona con
    // quien YA se sabe la mecanica. El que no, no entraba en panico: miraba
    // como se lo llevan sin entender que podia pegar.
    //
    // El boton (ver `SpiderEscapePrompt`) dice las dos cosas: el dibujo de la
    // daga dice QUE hacer y el numero dice cuanto falta. El apuro lo sigue
    // poniendo que mientras tanto te llevan a una Grieta.
    private static int daggerSwings;

    /// <summary>La ruta del tiron y por donde va. Ver donde se usan.</summary>
    private readonly System.Collections.Generic.List<Vector2> reelPath =
        new System.Collections.Generic.List<Vector2>(32);

    // La carrera de la araña al portal tiene su propia ruta: no se debe
    // confundir con la ruta que arrastra al jugador hasta la araña.
    private readonly System.Collections.Generic.List<Vector2> riftPath =
        new System.Collections.Generic.List<Vector2>(32);

    private int reelStep;
    private float reelPathTimer;
    private int riftStep;
    private float riftPathTimer;
    private Transform targetRift;
    private Tilemap[] riftObstacles;

    /// <summary>Lo llama `PlayerMelee` una vez por barrido, pegue o no pegue
    /// a algo: lo que cuenta es el intento.</summary>
    public static void RegisterDaggerSwing()
    {
        daggerSwings++;
    }

    /// <summary>Cuántos dagazos aguanta este agarre, por dificultad.</summary>
    private static int RollResistance()
    {
        switch (GameDifficulty.Current)
        {
            case DifficultyLevel.Facil: return Random.Range(2, 6);
            case DifficultyLevel.Dificil: return Random.Range(4, 9);
            default: return Random.Range(3, 8);
        }
    }

    private const float ShotSpeed = 11f;

    /// <summary>Lo rápido que te arrastra una vez enganchado.
    ///
    /// ====================== BAJO A UN TERCIO ======================
    ///
    /// De 7 a 2.33, pedido así, y el motivo se ve al mirar qué se le pide al
    /// jugador mientras tanto: soltarse cuesta varios dagazos, y cada dagazo
    /// tiene el enfriamiento de la daga. A 7 el viaje a la Araña se acababa
    /// antes de que entraran los golpes que hacían falta, así que el botón
    /// de escape era decorativo — aparecía, pedía que lo aprietes, y no
    /// alcanzaba el tiempo.
    ///
    /// A un tercio el arrastre sigue siendo una emergencia (te está llevando
    /// a una Grieta y no podés caminar), pero es una emergencia que se puede
    /// pelear. Que es lo que el botón venía prometiendo.</summary>
    private const float ReelSpeed = 7f / 3f;

    /// <summary>Hasta dónde llega. Corto comparado con sus escupitajos (7.5):
    /// si alcanzara media pantalla no habría forma de no estar en rango.</summary>
    public const float Range = 5.5f;

    /// <summary>Qué tan cerca tiene que pasar el hilo para enganchar.</summary>
    private const float CatchRadius = 0.55f;

    /// <summary>El golpe que da al tenerte encima — el que termina el agarre.</summary>
    private const int BiteDamage = 7;

    // ====================== LA MISMA SEDA QUE LA ARAÑA ======================
    //
    // Este hilo era blanco crema, y al lado de las telarañas rojas que la
    // misma araña dispara (ver `WebSpriteFactory`) se veía como si fuera de
    // otro juego. Ahora sale de los mismos dos colores que todo lo demás que
    // ella teje: el rojo del hilo y el naranja de la gota.
    //
    // El degradado entre los dos no es adorno: el hilo arranca rojo en la
    // araña y se aclara hacia la punta, que es lo que lo hace leer como seda
    // cargada en vez de como una cuerda pintada.
    private static Color Silk => WebSpriteFactory.Strand;
    private static Color SilkTip => WebSpriteFactory.Bead;

    // ====================== EL HILO ONDEA AL SALIR ======================
    //
    // Y se tensa al jalar. Es la diferencia entre las dos mitades del ataque:
    //
    // - SALIENDO va flojo, serpenteando como la seda que todavía no agarró
    //   nada. Una línea recta volando se lee como un láser, no como un hilo.
    // - JALANDO se endereza, y esa transición ES la lectura de que el hilo
    //   está soportando peso. Sin ella, el tirón no se ve: solo se ve al
    //   jugador moviéndose.
    //
    // Es el mismo recurso que la cuerda del Látigo (`WhipAbility.DrawRope`):
    // una onda cuya amplitud muere con la tensión.
    private const int ThreadPoints = 16;

    /// <summary>Cuánto ondea el hilo flojo, en unidades.</summary>
    private const float SlackAmplitude = 0.38f;

    /// <summary>Qué tan rápido corre la onda a lo largo del hilo.</summary>
    private const float WavePhaseSpeed = 14f;

    /// <summary>Cuántos lóbulos tiene la onda sobre el largo del hilo. Tres
    /// y pico: suficientes para que se lea serpenteo, pocos para que no se
    /// vea un resorte.</summary>
    private const float WaveLobes = 10f;

    /// <summary>Cuánto tarda en terminar de tensarse una vez que enganchó.
    /// Corto: la tensión es la señal de que te atrapó, y una señal que tarda
    /// llega tarde.</summary>
    private const float TightenSeconds = 0.18f;

    private float tension;

    private Transform spider;
    private Transform victim;
    private Health victimHealth;
    private PlayerController victimController;
    private bool holdingPlayer;

    /// <summary>Los colliders del jugador que se apagaron para el arrastre,
    /// para volver a prenderlos exactamente los mismos.</summary>
    private readonly System.Collections.Generic.List<Collider2D> ghosted
        = new System.Collections.Generic.List<Collider2D>();

    private LineRenderer thread;
    private SpriteRenderer head;

    /// <summary>Lanza el arpón hacia donde el blanco VA A ESTAR. Devuelve el
    /// objeto creado, o null si no había a quién.</summary>
    public static SpiderHarpoonWeb Fire(Transform spider, Transform target, Vector2 aimPoint)
    {
        if (spider == null || target == null) return null;

        GameObject obj = new GameObject("ArponDeTelarana");
        obj.transform.position = spider.position;

        SpiderHarpoonWeb harpoon = obj.AddComponent<SpiderHarpoonWeb>();
        harpoon.spider = spider;
        harpoon.StartCoroutine(harpoon.Run(aimPoint, target));

        return harpoon;
    }

    /// <summary>Interrumpe el hilo si su araña necesita una recuperación
    /// externa de pared. Destruirlo ejecuta la limpieza idempotente del agarre
    /// y libera al jugador sin tocar salud ni contar una muerte.</summary>
    public static void CancelForSpider(Transform owner)
    {
        if (owner == null) return;
        SpiderHarpoonWeb[] active = FindObjectsOfType<SpiderHarpoonWeb>();
        for (int i = 0; i < active.Length; i++)
        {
            if (active[i] != null && active[i].spider == owner)
                Destroy(active[i].gameObject);
        }
    }

    private IEnumerator Run(Vector2 aimPoint, Transform target)
    {
        Build();

        Vector2 origin = spider.position;
        Vector2 direction = (aimPoint - origin);
        if (direction.sqrMagnitude < 0.0001f) direction = Vector2.down;
        direction.Normalize();

        // ---- el hilo sale, flojo ----
        float traveled = 0f;
        bool caught = false;

        tension = 0f;

        while (traveled < Range && !caught)
        {
            if (spider == null) break;

            float step = ShotSpeed * Time.deltaTime;
            traveled += step;

            Vector2 tip = (Vector2)spider.position + direction * traveled;
            transform.position = tip;
            DrawThread(spider.position, tip);

            // ¿Enganchó? SOLO al jugador o a un aliado: nunca a un enemigo
            // (ver el comentario de la clase).
            if (target != null
                && Vector2.Distance(tip, target.position) <= CatchRadius)
            {
                caught = true;
                break;
            }

            yield return null;
        }

        if (!caught || spider == null)
        {
            // Falló: el hilo se afloja y cae. Que el fallo se VEA es lo que
            // hace que esquivarlo se sienta como un logro.
            yield return Slacken();
            Destroy(gameObject);
            yield break;
        }

        // ---- enganchó: lo trae ----
        victim = target;
        victimHealth = target.GetComponent<Health>();
        victimController = target.GetComponent<PlayerController>();

        // ATRAPADO DE VERDAD: no puede moverse hasta el mordisco. Se usa el
        // mismo candado que el resto del juego para quitarle el control al
        // jugador (cinemáticas, lectura de libros), así que nada se entera de
        // que esto es nuevo.
        GrabPlayer();

        bool released = false;
        bool brokeFree = false;

        // ENGANCHÓ: el hilo se tensa. No de golpe — se ve ENDEREZARSE, y ese
        // instante es el que cuenta que ahora está soportando peso.
        float tightening = 0f;

        // El reloj de los dagazos arranca ACA: los golpes que el jugador
        // dio mientras el hilo volaba no cuentan.
        int neededSwings = RollResistance();
        int swingsAtStart = daggerSwings;

        // ====================== Y LA ARAÑA CORRE A LA GRIETA ======================
        //
        // Con el jugador colgando, su única prioridad es llegar a una Grieta:
        // el rayo de la Grieta es lo más letal del juego, así que combina su
        // agarre con el ataque de otro. Deja de ser "un bicho que te muerde"
        // y pasa a ser "un bicho que te lleva a algún lado", que da bastante
        // más miedo.
        targetRift = null;
        riftPath.Clear();
        riftPathTimer = 0f;
        riftStep = 0;

        // ====================== MIENTRAS SUJETA, NO PELEA ======================
        //
        // Su unica prioridad es llegar a la Grieta, pedido asi. Se le apaga
        // su propio movimiento —este metodo le mueve el transform a mano— y
        // con eso tampoco ataca: el jugador colgando queda expuesto a TODO
        // menos a ella.
        GoblinAI carrier = spider.GetComponent<GoblinAI>();
        if (carrier != null) carrier.SetMovementSuppressed(true);

        SpiderEscapePrompt.Show(victim, neededSwings);

        while (victim != null && spider != null)
        {
            tightening += Time.deltaTime;
            tension = Mathf.Clamp01(tightening / TightenSeconds);

            // ---- ¿se soltó? ----
            if (daggerSwings - swingsAtStart >= neededSwings)
            {
                brokeFree = true;
                break;
            }

            // ---- carrera por una ruta transitable hasta una Grieta ----
            // La lista de portales puede cambiar durante el agarre (por
            // destrucción o reconstrucción del piso), así que se vuelve a
            // elegir periódicamente y si el destino deja de estar vivo.
            riftPathTimer -= Time.deltaTime;
            SpawnPointObjective riftObjective = targetRift != null
                ? targetRift.GetComponent<SpawnPointObjective>()
                : null;
            bool chooseNewRift = targetRift == null || riftObjective == null || !riftObjective.IsAlive;
            if (!chooseNewRift && riftPathTimer <= 0f)
            {
                riftPathTimer = 0.7f;
                riftObstacles = GridPathfinder.SceneObstacles();
                if (!TryBuildRiftPath(spider.position, targetRift.position, riftPath, riftObstacles))
                    chooseNewRift = true;
                else
                    riftStep = 0;
            }

            if (chooseNewRift)
            {
                riftPathTimer = 0.7f;
                riftObstacles = GridPathfinder.SceneObstacles();
                targetRift = FindNearestReachableRift(spider.position, riftPath, riftObstacles);
                riftStep = 0;
            }

            if (targetRift != null && riftPath.Count > 0)
            {
                while (riftStep < riftPath.Count
                    && Vector2.Distance(spider.position, riftPath[riftStep]) < 0.16f)
                    riftStep++;

                if (riftStep < riftPath.Count)
                {
                    // La velocidad sale de la propia Araña. Los waypoints
                    // vienen de GridPathfinder, que ya evita paredes, huecos,
                    // objetos y DynamicObstacles; la validación del siguiente
                    // paso cubre un obstáculo que haya cambiado entre dos
                    // recálculos.
                    GoblinAI brain = spider.GetComponent<GoblinAI>();
                    float sprint = brain != null ? brain.MoveSpeed * 1.6f : 6f;
                    Vector2 next = Vector2.MoveTowards(spider.position,
                        riftPath[riftStep], sprint * Time.deltaTime);

                    // ====================== PERO NUNCA FUERA DEL NIVEL ======================
                    //
                    // Reporte: "la arania se quedo trabada afuera del mapa".
                    // Esta carrera es en LINEA RECTA hacia la Grieta —a
                    // proposito, puede cruzar paredes— pero con la Grieta en
                    // otra sala esa recta puede pasar por fuera del nivel, y
                    // ahi se quedaba.
                    //
                    // Si el paso entero sale, se prueban los ejes por
                    // separado: asi se desliza por el borde y sigue
                    // acercandose en vez de frenarse en seco. Es el mismo
                    // recurso que usa el rebote de las monedas.
                    Vector2 from = spider.position;
                    Vector2 to = Vector2.MoveTowards(from, rift.position,
                        sprint * Time.deltaTime);

                    if (!GridRails.IsInsideMap(to))
                    {
                        Vector2 onlyX = new Vector2(to.x, from.y);
                        Vector2 onlyY = new Vector2(from.x, to.y);

                        to = GridRails.IsInsideMap(onlyX) ? onlyX
                            : GridRails.IsInsideMap(onlyY) ? onlyY : from;
                    }

                    spider.position = to;
                }
            }

            // Si la matan a mitad del tirón, suelta. Un hilo que sigue
            // arrastrando desde un cadáver es el clásico efecto huérfano.
            Health spiderHealth = spider.GetComponent<Health>();
            if (spiderHealth != null && spiderHealth.CurrentHealth <= 0) break;
            if (victimHealth != null && victimHealth.CurrentHealth <= 0) break;

            Vector2 toSpider = (Vector2)spider.position - (Vector2)victim.position;
            float distance = toSpider.magnitude;

            if (distance <= 0.75f)
            {
                released = true;
                break;
            }

            SpiderEscapePrompt.SetRemaining(victim,
                neededSwings - (daggerSwings - swingsAtStart));

            // ====================== EL TIRON RODEA LAS PAREDES ======================
            //
            // Era `MoveTowards` derecho hacia la Arania, en linea recta y sin
            // mirar el mapa. Con una pared en el medio el jugador era
            // empujado CONTRA ella y ahi se quedaba: el tiron seguia
            // apretandolo contra el muro y el agarre no avanzaba ni se
            // soltaba. Defecto reportado.
            //
            // Ahora el tiron sigue una ruta, igual que el regreso del yo-yo
            // del Centro (`EnergyCenterEffects.UpdateYoYo`): se pide el
            // camino cada tanto y se va hacia el siguiente punto, asi que
            // dobla en las esquinas en vez de empotrarse.
            //
            // SE RECALCULA CADA TANTO Y NO POR CUADRO: la Arania corre, asi
            // que el destino se mueve, pero `FindPath` es caro y cuatro veces
            // por segundo alcanza de sobra a la velocidad del tiron.
            reelPathTimer -= Time.deltaTime;
            if (reelPathTimer <= 0f || reelPath.Count == 0)
            {
                reelPathTimer = 0.25f;
                reelPath.Clear();
                reelStep = 0;

                System.Collections.Generic.List<Vector2> route =
                    GridPathfinder.FindPath(victim.position, spider.position,
                        GridPathfinder.SceneObstacles(), true);

                if (route != null) reelPath.AddRange(route);

                // Sin ruta segura no se tira al jugador en línea recta contra
                // la pared. Se rompe el agarre y se le devuelve el control.
                if (reelPath.Count == 0)
                {
                    brokeFree = true;
                    break;
                }
            }

            while (reelStep < reelPath.Count
                && Vector2.Distance(victim.position, reelPath[reelStep]) < 0.18f)
            {
                reelStep++;
            }

            Vector2 goal = reelStep < reelPath.Count
                ? reelPath[reelStep]
                : (Vector2)spider.position;

            Vector2 toGoal = goal - (Vector2)victim.position;
            if (victimController != null)
            {
                // PlayerController es dueño del Rigidbody y de los pasos de
                // cuadricula. Refrescar su arrastre evita que FixedUpdate
                // deshaga una escritura directa al Transform.
                Vector2 flow = toGoal.sqrMagnitude > 0.0001f
                    ? toGoal.normalized * ReelSpeed
                    : Vector2.zero;
                victimController.ApplyCarry(this, flow);
            }
            else
            {
                // Las víctimas no jugador conservan su movimiento anterior.
                Vector2 next = Vector2.MoveTowards(victim.position, goal,
                    ReelSpeed * Time.deltaTime);
                victim.position = new Vector3(next.x, next.y, victim.position.z);
            }

            transform.position = victim.position;
            DrawThread(spider.position, victim.position);

            // ============ EL HUECO Y EL VACIO GANAN AL TIRON ============
            //
            // Pedido: "si en el transcurso hay un hueco entre las rooms y
            // player cae en dicho hueco (aunque tenga pared) esto debe
            // contar como muerte para el player y respawn en lugar seguro".
            //
            // Sobre un hueco alcanza con SOLTARLO: `HoleFallHazard` ya mira
            // la celda del tilemap y se encarga. En el vacio —fuera del
            // nivel— no hay celda de hueco que pisar, asi que hay que
            // empujarlo a caer a mano.
            bool overHole = LavaTerrain.IsHole(victim.position);
            bool inVoid = !GridRails.IsInsideMap(victim.position);

            if (overHole || inVoid)
            {
                if (inVoid)
                {
                    HoleFallHazard fall = victim.GetComponent<HoleFallHazard>();
                    if (fall != null) fall.ForceFall();
                }

                brokeFree = true;
                break;
            }

            yield return null;
        }

        ReleasePlayer();
        SpiderEscapePrompt.Hide();

        if (carrier != null) carrier.SetMovementSuppressed(false);

        // ============ Y LA ARANIA VUELVE AL NIVEL ============
        //
        // "La arania debe volver al nivel fuera del vacio para poder seguir
        // peleando contra player". Terminado el agarre puede haber quedado
        // dentro de un muro o fuera del mapa, y ahi se quedaba trabada sin
        // nadie que la sacara: su movimiento normal estuvo suprimido todo el
        // tiron, asi que no tiene como volver sola.
        if (spider != null && GridRails.Ready
            && (!GridRails.IsInsideMap(spider.position)
                || !GridRails.IsCellSafe(spider.position)))
        {
            Vector2 back = GridRails.NearestSafeCellCenter(spider.position);

            if (GridRails.IsInsideMap(back) && GridRails.IsCellSafe(back))
                spider.position = new Vector3(back.x, back.y, spider.position.z);
        }

        // ---- se soltó: la tela se rompe y no hay mordisco ----
        if (brokeFree)
        {
            ArrowFx.Burst(victim != null ? victim.position : transform.position,
                22, Silk, 0.14f, 0.5f, 0.6f);

            yield return Slacken();
            Destroy(gameObject);
            yield break;
        }

        // ---- el mordisco, que es lo que deshace la tela ----
        if (released && victimHealth != null && victimHealth.CurrentHealth > 0)
        {
            ArrowFx.Burst(victim.position, 18, new Color(0.75f, 0.2f, 0.25f),
                0.13f, 0.45f, 0.5f);

            victimHealth.TakeDamage(BiteDamage, spider.position, "Arpón de la Araña",
                head != null ? head.sprite : null);
        }

        yield return Slacken();
        Destroy(gameObject);
    }

    /// <summary>El hilo se afloja y se apaga. Medio segundo, lo justo para
    /// que se vea que terminó en vez de desaparecer de golpe.</summary>
    private IEnumerator Slacken()
    {
        float t = 0f;

        while (t < 0.25f)
        {
            t += Time.deltaTime;

            // SE AFLOJA MIENTRAS SE APAGA: la onda vuelve. Un hilo que se
            // desvanece todavía tenso se lee como que sigue sujetando algo.
            tension = Mathf.Max(0f, tension - Time.deltaTime / 0.25f);

            if (thread != null)
            {
                float alpha = 1f - Mathf.Clamp01(t / 0.25f);

                Color body = Silk;
                body.a = alpha;

                Color tip = SilkTip;
                tip.a = alpha;

                thread.startColor = body;
                thread.endColor = tip;
            }

            if (head != null)
            {
                Color fade = head.color;
                fade.a = 1f - Mathf.Clamp01(t / 0.25f);
                head.color = fade;
            }

            yield return null;
        }
    }

    /// <summary>Encuentra el portal vivo con la ruta caminable más corta. Una
    /// grieta cercana detrás de una pared no gana por distancia geométrica;
    /// si todas son inaccesibles, devuelve null y la araña deja de empujarse
    /// contra la geometría mientras el agarre termina según su flujo normal.</summary>
    private static Transform FindNearestReachableRift(Vector2 from,
        System.Collections.Generic.List<Vector2> selectedPath, Tilemap[] obstacles)
    {
        selectedPath.Clear();
        SpawnPointObjective[] rifts = FindObjectsOfType<SpawnPointObjective>();

        Transform best = null;
        int bestLength = int.MaxValue;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < rifts.Length; i++)
        {
            if (rifts[i] == null || !rifts[i].IsAlive) continue;

            System.Collections.Generic.List<Vector2> candidatePath = GridPathfinder.FindPath(
                from, rifts[i].transform.position, obstacles);
            if (candidatePath == null || candidatePath.Count == 0) continue;

            int pathLength = candidatePath.Count;
            float distance = ((Vector2)rifts[i].transform.position - from).sqrMagnitude;
            if (pathLength > bestLength || (pathLength == bestLength && distance >= bestDistance)) continue;

            bestDistance = distance;
            bestLength = pathLength;
            best = rifts[i].transform;
            selectedPath.Clear();
            selectedPath.AddRange(candidatePath);
        }

        return best;
    }

    private static bool TryBuildRiftPath(Vector2 from, Vector2 target,
        System.Collections.Generic.List<Vector2> path, Tilemap[] obstacles)
    {
        path.Clear();
        System.Collections.Generic.List<Vector2> route = GridPathfinder.FindPath(from, target, obstacles);
        if (route == null || route.Count == 0) return false;
        path.AddRange(route);
        return true;
    }

    /// <summary>Toma al jugador: le quita el control y avisa al resto del
    /// juego de que lo están llevando a la fuerza.</summary>
    private void GrabPlayer()
    {
        if (holdingPlayer) return;

        holdingPlayer = true;
        dragHolds++;
        PlayerInputLock.Acquire();

        // ============ MIENTRAS LO ARRASTRAN, EL JUGADOR ES UN FANTASMA ============
        //
        // Pedido: "dejemos la funcionalidad que la arania pueda atravesar las
        // paredes y llevarte (...), en esos momentos desactivar colisiones de
        // otros tipos vs el player y que quede como fantasma".
        //
        // Sin esto el tiron empuja al jugador CONTRA cada muro que haya en el
        // camino y el agarre no avanza ni se suelta.
        //
        // Los huecos NO se apagan con esto: `HoleFallHazard` mira la celda
        // del tilemap, no un collider, asi que caerse sigue valiendo — que es
        // justo lo que el pedido quiere que pase.
        ghosted.Clear();
        if (victim != null)
        {
            victim.GetComponentsInChildren(true, ghosted);
            for (int i = ghosted.Count - 1; i >= 0; i--)
            {
                if (ghosted[i] == null || !ghosted[i].enabled || ghosted[i].isTrigger)
                {
                    ghosted.RemoveAt(i);
                    continue;
                }
                ghosted[i].enabled = false;
            }
        }
    }

    /// <summary>Y lo suelta. IDEMPOTENTE a propósito.
    ///
    /// Antes el candado se soltaba en el camino normal Y OTRA VEZ en
    /// `OnDestroy` (que solo miraba si había víctima, y la víctima sigue
    /// estando después de soltarla). `PlayerInputLock.Release` recorta en
    /// cero, así que a solas no se notaba; pero si otra cosa tenía el candado
    /// tomado al mismo tiempo —una cinemática, la lectura de un libro— esa
    /// segunda suelta de más le devolvía el control al jugador en medio.</summary>
    private void ReleasePlayer()
    {
        if (!holdingPlayer) return;

        holdingPlayer = false;
        if (dragHolds > 0) dragHolds--;
        if (victimController != null) victimController.ReleaseCarry(this);
        PlayerInputLock.Release();

        // Y VUELVEN LOS COLLIDERS, exactamente los que se apagaron. Esto
        // corre tambien desde `OnDestroy`, asi que un jugador no puede
        // quedarse fantasma para el resto de la partida.
        for (int i = 0; i < ghosted.Count; i++)
            if (ghosted[i] != null) ghosted[i].enabled = true;

        ghosted.Clear();
    }

    private void OnDestroy()
    {
        // Se suelta SIEMPRE. Si algo destruye este objeto a mitad del tirón
        // (cambio de escena, la Araña borrada), el jugador quedaría sin
        // control para el resto de la partida — que es muchísimo peor que el
        // ataque que esto implementa. Y el aviso de arrastre se va con él:
        // un Centro que no vuelve a seguir al jugador sería el mismo bug al
        // revés.
        ReleasePlayer();

        // Y el boton de escape por lo mismo: si esto muere a mitad del tiron,
        // el boton se quedaria flotando sobre el jugador para siempre.
        SpiderEscapePrompt.Hide();
    }

    private void Build()
    {
        thread = gameObject.AddComponent<LineRenderer>();
        thread.useWorldSpace = true;
        thread.positionCount = ThreadPoints;
        thread.widthMultiplier = 0.055f;
        thread.numCapVertices = 0;
        thread.material = new Material(Shader.Find("Sprites/Default"));
        thread.startColor = Silk;
        thread.endColor = SilkTip;
        thread.sortingOrder = 6;

        GameObject headObject = new GameObject("Punta");
        headObject.transform.SetParent(transform, false);

        head = headObject.AddComponent<SpriteRenderer>();
        // El ovillo de la punta, el mismo que dispara la araña: es la pieza
        // que más se mira durante el vuelo.
        head.sprite = WebSpriteFactory.Ball;
        head.color = Silk;
        head.sortingOrder = 6;
        headObject.transform.localScale = Vector3.one * 0.5f;
    }

    private void DrawThread(Vector2 from, Vector2 to)
    {
        if (thread == null) return;

        Vector2 along = to - from;
        float length = along.magnitude;

        if (length < 0.0001f)
        {
            for (int i = 0; i < ThreadPoints; i++)
                thread.SetPosition(i, new Vector3(from.x, from.y, 0f));

            return;
        }

        Vector2 direction = along / length;
        Vector2 side = new Vector2(-direction.y, direction.x);

        // Cuanto más tenso, más recto. Con tensión 1 la onda desaparece del
        // todo y el hilo queda como una cuerda estirada.
        float slack = 1f - Mathf.Clamp01(tension);
        float phase = Time.time * WavePhaseSpeed;

        for (int i = 0; i < ThreadPoints; i++)
        {
            float t = i / (float)(ThreadPoints - 1);

            // LA ONDA MUERE EN LOS DOS EXTREMOS. Es lo que la hace parecer un
            // hilo y no una serpiente suelta: los dos puntos están sujetos
            // —uno a la araña, el otro al ovillo— y una cuerda atada por las
            // dos puntas no puede ondear en ellas. `sin(pi*t)` vale cero en
            // los bordes y uno en el medio, que es exactamente eso.
            float envelope = Mathf.Sin(Mathf.PI * t);
            float amplitude = SlackAmplitude * slack * envelope;

            float wave = Mathf.Sin(t * WaveLobes - phase) * amplitude;

            Vector2 point = from + direction * (length * t) + side * wave;
            thread.SetPosition(i, new Vector3(point.x, point.y, 0f));
        }
    }
}
