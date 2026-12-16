using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Una llama ardiendo en una celda del piso, dejada por una bola de fuego de
/// la Tormenta de Fuego (ver `FirestormAttack`).
///
/// La diferencia de fondo con la nieve: la nieve es un ataque de CONTROL (no
/// hace daño, te hace patinar) y el fuego es un ataque de ZONA (sí hace daño,
/// y a todo). Por eso el fuego cubre mucha menos superficie — con la pantalla
/// llena de fuego el ataque dejaría de ser esquivable y pasaría a ser un
/// impuesto. La nieve se sufre, el fuego se rodea.
///
/// QUEMA A TODO: al jugador, a los goblins, a los jefes, a las cajas
/// rompibles. No hay lista de excepciones a propósito — el daño sale por
/// `Health`, que es lo que tiene cualquier cosa golpeable del juego. Eso
/// incluye a los propios enemigos de la Grieta, que es justo la lectura
/// temática: al otro lado no le importa quemar a los suyos con tal de que no
/// cierres la herida.
///
/// El daño va por tics espaciados; la repulsión al jugador se revisa sin
/// cooldown para que caminar no permita atravesar las llamas. Un impacto
/// externo fuerte sí puede empujarlo a través mientras conserve impulso.
/// </summary>
public class FirePatch : MonoBehaviour
{
    private const float FrameTime = 0.11f;

    // Hull opaco del sprite 16x16 de StormSpriteFactory.BuildFlame (x=2..13,
    // y=1..12). El contacto del jugador usa la llama visible, no el círculo
    // de daño que se conserva para el resto de objetivos.
    private static readonly Vector2 VisibleContactSize = new Vector2(0.75f, 0.6875f);
    private static readonly Vector2 VisibleContactOffset = new Vector2(0f, -0.0625f);
    private const float PlayerFireRepelSpeed = 7f;
    private const float PlayerFireRepelDuration = 0.1f;

    /// <summary>Todas las llamas vivas ahora mismo.
    ///
    /// EXISTE PORQUE EL FUEGO NO TIENE COLLIDER. Es el propio fuego el que
    /// pregunta a quien quemo (ver `Update`), asi que para la fisica no existe
    /// y ningun `OverlapCircle` lo encuentra. Quien necesite saber si un lugar
    /// esta ardiendo —la esquiva del Centro, que no puede saltar adentro de una
    /// fogata— no tenia forma de preguntarlo. Misma solucion que ya usa
    /// `EnemyProjectile` para que la Desviada encuentre proyectiles que tampoco
    /// tienen collider.</summary>
    private static readonly List<FirePatch> live = new List<FirePatch>();
    private static readonly Collider2D[] repelBuffer = new Collider2D[32];
    private static readonly Collider2D[] visibleContactBuffer = new Collider2D[32];
    private static int playerRepelledOnFrame = -1;

    /// <summary>True si ese punto del mundo cae dentro del radio de alguna
    /// llama viva.</summary>
    public static bool BurnsAt(Vector2 world)
    {
        return BurnsWithin(world, 0f);
    }

    /// <summary>Lo mismo, pero dejando `margin` de aire alrededor del punto.
    /// Se conserva para consultas puntuales del gameplay (por ejemplo, una
    /// esquiva del Centro). El contacto del jugador usa por separado el hull
    /// visible y el collider completo, para que la zona de daño circular no
    /// actúe como una pared invisible delante de la llama.</summary>
    public static bool BurnsWithin(Vector2 world, float margin)
    {
        for (int i = 0; i < live.Count; i++)
        {
            FirePatch patch = live[i];
            if (patch == null) continue;

            float radius = patch.damageRadius + Mathf.Max(0f, margin);
            if (((Vector2)patch.transform.position - world).sqrMagnitude <= radius * radius) return true;
        }

        return false;
    }

    /// <summary>Indica si el collider del jugador aún cruza el hull visible
    /// de cualquier llama. El permiso de atravesar fuego por impacto fuerte
    /// debe durar hasta que salga el cuerpo completo, no solo hasta que su
    /// centro abandone el círculo de daño.</summary>
    public static bool PlayerOverlapsVisibleFire(PlayerController player)
    {
        if (player == null) return false;

        Collider2D body = player.GetComponent<Collider2D>();
        if (body == null) body = player.GetComponentInChildren<Collider2D>();
        if (body == null) return false;

        Bounds bodyBounds = body.bounds;
        for (int i = 0; i < live.Count; i++)
        {
            FirePatch patch = live[i];
            if (patch == null) continue;

            Vector2 center = (Vector2)patch.transform.position + VisibleContactOffset;
            Vector2 half = VisibleContactSize * 0.5f;
            if (bodyBounds.max.x >= center.x - half.x
                && bodyBounds.min.x <= center.x + half.x
                && bodyBounds.max.y >= center.y - half.y
                && bodyBounds.min.y <= center.y + half.y)
                return true;
        }

        return false;
    }

    /// <summary>Contacto con llamas normales. El campo mágico que atrapa al
    /// jugador tiene su propio daño y no debe activar el tinte/racha de fuego
    /// ordinario.</summary>
    public static bool PlayerOverlapsNormalFire(PlayerController player)
    {
        if (player == null) return false;

        Collider2D body = player.GetComponent<Collider2D>();
        if (body == null) body = player.GetComponentInChildren<Collider2D>();
        if (body == null) return false;

        Bounds bodyBounds = body.bounds;
        for (int i = 0; i < live.Count; i++)
        {
            FirePatch patch = live[i];
            if (patch == null || patch.DevoursLightArrows) continue;

            Vector2 center = (Vector2)patch.transform.position + VisibleContactOffset;
            Vector2 half = VisibleContactSize * 0.5f;
            if (bodyBounds.max.x >= center.x - half.x
                && bodyBounds.min.x <= center.x + half.x
                && bodyBounds.max.y >= center.y - half.y
                && bodyBounds.min.y <= center.y + half.y)
                return true;
        }

        return false;
    }

    /// <summary>Lo mismo, pero preguntando SOLO por el fuego mágico del
    /// Esqueleto.
    ///
    /// Existe para que el atrapamiento (`PurpleFireTrap`) empiece y se sostenga
    /// con LA MISMA medida con la que el campo decide que el jugador lo está
    /// tocando. Con dos medidas distintas —el hull visible para agarrarlo y el
    /// círculo de daño para soltarlo— el mago quedaría atrapado y libre en
    /// cuadros alternos justo en el borde del campo.</summary>
    public static bool MagicFireHolds(PlayerController player)
    {
        if (player == null) return false;

        Collider2D body = player.GetComponent<Collider2D>();
        if (body == null) body = player.GetComponentInChildren<Collider2D>();
        if (body == null) return false;

        Bounds bodyBounds = body.bounds;
        for (int i = 0; i < live.Count; i++)
        {
            FirePatch patch = live[i];
            if (patch == null || !patch.DevoursLightArrows) continue;

            Vector2 center = (Vector2)patch.transform.position + VisibleContactOffset;
            Vector2 half = VisibleContactSize * 0.5f;
            if (bodyBounds.max.x >= center.x - half.x
                && bodyBounds.min.x <= center.x + half.x
                && bodyBounds.max.y >= center.y - half.y
                && bodyBounds.min.y <= center.y + half.y)
                return true;
        }

        return false;
    }

    private void OnEnable() { live.Add(this); }

    private void OnDisable()
    {
        live.Remove(this);

        // La llama se puede apagar por caminos que no pasan por `Update`: un
        // efecto que la acorta, destruir a su dueño, cambiar de escena. El
        // registro se suelta igual — lo que NO se hace acá es quemar, porque
        // al cambiar de escena los pickups ya se están destruyendo y
        // carbonizar sobre eso es tocar objetos a medio morir.
        exposedArrows.Clear();
    }

    private SpriteRenderer spriteRenderer;
    private float lifeRemaining;
    private float totalLife;
    private float tickTimer;
    private float frameTimer;
    private int frameIndex;
    private float playerContactDamageTimer;

    private float tickInterval;
    private float damageRadius;
    private int minDamage;
    private int maxDamage;

    // ====================== EL FUEGO PURPURA ES EL MISMO FUEGO ======================
    //
    // Pedido (L2-02): el Esqueleto deja un campo de fuego púrpura "usa el
    // sprite, duración, animación y lógica de fuego de piso existentes con
    // una paleta morada, sin crear un segundo sistema de daño de fuego".
    //
    // Así que no hay una clase nueva: hay una PALETA y una marca. El daño, los
    // tics, la animación de llama, el apagado del final, el empujón del
    // jugador y la ignición de enemigos son exactamente los mismos — lo que
    // cambia es con qué cuadros se dibuja y que este se traga las flechas de
    // Luz y de Vórtice.
    //
    // ====================== CUADROS PROPIOS, NO UN TINTE ENCIMA ======================
    //
    // Pedido (L2-21): "no dibujar morado translúcido encima de la llama roja,
    // no dejar píxeles naranjas de la animación base".
    //
    // Antes la llama morada era la llama naranja con `renderer.color` morado,
    // y un tinte MULTIPLICA: el naranja (1, 0.6, 0.15) por el morado
    // (0.72, 0.42, 1) daba (0.72, 0.25, 0.15), ladrillo. No había forma de
    // llegar al morado por ahí — ningún tinte vuelve azul un píxel cuyo azul
    // es 0.15.
    //
    // Ahora cada llama guarda SU juego de cuadros (`StormSpriteFactory`
    // construye los dos con el mismo método y distinta paleta) y el renderer
    // se queda en blanco: lo único que escribe el apagado del final es el
    // alfa. El fuego normal no cambia porque sus cuadros son los de siempre.
    //
    // `DevoursLightArrows` es una MARCA y no una comparación de color: la
    // paleta es presentación y mañana puede cambiar; lo que decide si una
    // llama se come una flecha es quién la prendió.

    /// <summary>Se dispara cuando NACE una llama, con su celda y su daño.
    /// Ver el porqué en `Create`.</summary>
    public static event System.Action<Vector2, int, int> Ignited;

    private Sprite[] frames;

    private Color sparkColor = EmberSpark;

    public bool DevoursLightArrows { get; private set; }

    /// <summary>La brasa naranja que salta del fuego normal.</summary>
    public static readonly Color EmberSpark = new Color(1f, 0.6f, 0.15f);

    /// <summary>El morado eléctrico del Esqueleto, para las partículas y los
    /// avisos de su fuego — la llama ya viene morada en sus cuadros, así que
    /// esto NO es un tinte. Vive acá para que el fuego y quien lo prende usen
    /// el mismo, y es el violeta de las Grietas aclarado: la familia de color
    /// de lo que no es de este lado.</summary>
    public static readonly Color PurpleGlow = new Color(0.72f, 0.42f, 1f);

    public static FirePatch Create(Vector2 cellCenter, float life, float tickInterval, float damageRadius,
        int minDamage, int maxDamage, int sortingOrder)
    {
        return Create(cellCenter, life, tickInterval, damageRadius, minDamage,
            maxDamage, sortingOrder, StormSpriteFactory.FlameFrames, EmberSpark, false);
    }

    public static FirePatch Create(Vector2 cellCenter, float life, float tickInterval, float damageRadius,
        int minDamage, int maxDamage, int sortingOrder, Sprite[] flameFrames, Color spark,
        bool devoursLightArrows)
    {
        GameObject obj = new GameObject("Fuego");
        obj.transform.position = new Vector3(cellCenter.x, cellCenter.y, 0f);

        // Si quien la prende no trae paleta, es el fuego de siempre.
        Sprite[] chosen = flameFrames != null && flameFrames.Length > 0
            ? flameFrames : StormSpriteFactory.FlameFrames;

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = chosen[0];
        renderer.sortingOrder = sortingOrder;

        FirePatch patch = obj.AddComponent<FirePatch>();
        patch.spriteRenderer = renderer;
        patch.totalLife = Mathf.Max(1f, life);
        patch.lifeRemaining = patch.totalLife;
        patch.tickInterval = Mathf.Max(0.1f, tickInterval);
        patch.damageRadius = damageRadius;
        patch.minDamage = minDamage;
        patch.maxDamage = maxDamage;

        // Arranca con el reloj de daño corrido al azar para que no todas las
        // llamas del campo golpeen en el mismo cuadro — si todas tiquearan
        // juntas, cruzar un área de fuego sería o gratis o letal según el
        // milisegundo en que entraste.
        patch.tickTimer = Random.Range(0f, patch.tickInterval);
        patch.frames = chosen;
        patch.frameIndex = Random.Range(0, chosen.Length);

        patch.sparkColor = spark;
        patch.DevoursLightArrows = devoursLightArrows;

        // ====================== UN FUEGO QUE NACE ENCIMA DE ALGUIEN ES UN IMPACTO ======================
        //
        // Pedido (L2-19): para la coneja, el fuego del piso no hace nada —"el
        // fuego normal del suelo no debe dañar a la coneja"— pero una bola
        // "que cae directamente en su posición o dentro de su hitbox" sí.
        //
        // La diferencia entre las dos cosas es ESTE INSTANTE: no hay un lugar
        // mejor para saber que el fuego apareció donde alguien ya estaba. Y
        // es un aviso y no una consulta a la coneja a propósito: `FirePatch`
        // no tiene por qué conocerla, y mañana otro cuerpo inmune al fuego
        // puede querer enterarse igual.
        if (Ignited != null) Ignited(cellCenter, minDamage, maxDamage);

        // BLANCO: el color ya está en los píxeles del cuadro. Lo único que
        // toca el renderer de acá en adelante es el alfa del apagado.
        renderer.color = Color.white;

        return patch;
    }

    private void Update()
    {
        lifeRemaining -= Time.deltaTime;
        if (lifeRemaining <= 0f)
        {
            // ANTES DE DESTRUIRSE: es el momento en que "ese fuego termina",
            // y la regla de las flechas cuelga de ahí.
            BurnLeftoverArrows();

            Destroy(gameObject);
            return;
        }

        AnimateFlame();
        DevourLightArrows();
        TrackExposedArrows();
        playerContactDamageTimer = Mathf.Max(0f, playerContactDamageTimer - Time.deltaTime);

        // El empujón no comparte el cooldown del daño: si el jugador se queda
        // caminando contra una llama, cada intento lo devuelve. Un impacto
        // externo fuerte puede habilitar el paso hasta que salga de la zona.
        RepelPlayerWhoWalksIntoFire();

        tickTimer -= Time.deltaTime;
        if (tickTimer > 0f) return;

        tickTimer = tickInterval;
        Burn();
    }

    private void AnimateFlame()
    {
        if (frames == null || frames.Length == 0) frames = StormSpriteFactory.FlameFrames;

        frameTimer -= Time.deltaTime;
        if (frameTimer <= 0f)
        {
            frameTimer = FrameTime;
            frameIndex = (frameIndex + 1) % frames.Length;
            spriteRenderer.sprite = frames[frameIndex];
        }

        // En el último tramo de vida se apaga de a poco, para que el jugador
        // vea venir que esa celda está por liberarse.
        float fade = Mathf.Clamp01(lifeRemaining / (totalLife * 0.3f));
        // SOLO EL ALFA: el color vive en el cuadro, así que acá se escribe
        // blanco y la llama morada sigue morada hasta apagarse.
        spriteRenderer.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.25f, 1f, fade));
    }

    private static readonly Collider2D[] arrowBuffer = new Collider2D[8];

    /// <summary>El fuego púrpura se traga las flechas de Luz y de Vórtice.
    ///
    /// ====================== EL PEDIDO ======================
    ///
    /// "Cuando una flecha de Luz o Vórtice atraviese un campo de fuego púrpura
    /// ya puesto en el suelo, el fuego la consume al primer contacto y
    /// reproduce una explosión púrpura contextual en vez del efecto de
    /// luz/vórtice. Esa explosión especial puede revertir a hostiles los
    /// aliados que fueron convertidos por la flecha de Luz."
    ///
    /// SOLO EL PURPURA, y por eso existe `DevoursLightArrows`: la llama normal
    /// de la Tormenta deja pasar las flechas como siempre. Se pregunta por la
    /// marca y no por el color, que es presentación.
    ///
    /// Y SE MIRA CUADRO A CUADRO y no en el tic de daño: una flecha cruza una
    /// celda en una fracción de segundo y el tic es de medio. Mirándolo en el
    /// tic, la mayoría pasaría de largo — "al primer contacto" quiere decir
    /// al primer contacto.
    ///
    /// EL CAMPO NO SE APAGA AL COMERSE UNA: el pedido lo dice ("la explosión
    /// no debe borrar el campo de fuego antes de su duración"), y además sería
    /// raro — es la llama la que gana el intercambio.</summary>
    private void DevourLightArrows()
    {
        if (!DevoursLightArrows) return;

        int count = Physics2D.OverlapCircleNonAlloc(transform.position, damageRadius, arrowBuffer);

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = arrowBuffer[i];
            arrowBuffer[i] = null;
            if (hit == null) continue;

            Arrow arrow = hit.GetComponent<Arrow>();
            if (arrow == null) continue;

            if (arrow.Type != ArrowType.Luz && arrow.Type != ArrowType.Vortice) continue;

            // `ConsumeWithoutImpact` devuelve false si otra llama del mismo
            // campo ya se la comió este cuadro: así una flecha que entra por
            // la esquina de dos celdas no revienta dos veces.
            if (!arrow.ConsumeWithoutImpact()) continue;

            PurpleBacklash(arrow.transform.position);
        }
    }

    /// <summary>El radio en que la explosión púrpura devuelve al bando
    /// hostil. Dos losas: lo que el jugador puede entender como "lo que
    /// estaba al lado de la explosión".</summary>
    private const float BacklashRadius = 2f;

    private static readonly Collider2D[] backlashBuffer = new Collider2D[24];

    /// <summary>La explosión púrpura, y lo que deshace.
    ///
    /// ====================== SOLO LOS DE LUZ ======================
    ///
    /// Se pregunta `WasConvertedByLight`, que es la procedencia que anota la
    /// propia conversión (ver `GoblinAI.ConvertToAllyByLight`). Un aliado que
    /// el jugador consiguió por otro camino no se toca — revertirlo sería
    /// quitarle algo que no vino de acá.
    ///
    /// Y no "desconvierte": le cambia el bando y limpia lo que depende del
    /// bando. Devolverle la vida o las estadísticas sería fabricar un enemigo
    /// nuevo con vida llena, que además rompería el conteo de la ronda.</summary>
    private void PurpleBacklash(Vector2 at)
    {
        ArrowFx.Burst(at, 24, sparkColor, 0.16f, 0.45f, BacklashRadius * 0.5f);

        int count = Physics2D.OverlapCircleNonAlloc(at, BacklashRadius, backlashBuffer);

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = backlashBuffer[i];
            backlashBuffer[i] = null;
            if (hit == null) continue;

            GoblinAI ally = hit.GetComponent<GoblinAI>();
            if (ally == null) ally = hit.GetComponentInParent<GoblinAI>();

            if (ally == null || !ally.RevertLightConversion()) continue;

            ArrowFx.Burst(ally.transform.position, 12, sparkColor, 0.12f, 0.35f, 0.4f);
        }
    }

    // ====================== LAS FLECHAS QUE SE QUEDARON EN EL FUEGO ======================
    //
    // Pedido (L2-03): "para cualquier flecha recogible en el piso que se
    // solape con una instancia de fuego de piso, conserva el pickup mientras
    // ese fuego siga vivo. (...) Si el jugador recoge la flecha antes de que
    // ese fuego termine, la recogida normal gana y cancela toda combustión
    // pendiente. Si el fuego termina y la flecha sigue sin recogerse en su
    // área, la flecha queda carbonizada".
    //
    // ====================== POR QUE UN REGISTRO Y NO UNA MARCA EN LA FLECHA ======================
    //
    // Porque la regla es "al terminar ESTE fuego", y los campos se solapan:
    // una flecha puede estar bajo dos llamas que se apagan en momentos
    // distintos. Con una marca en la flecha, la primera llama en apagarse la
    // quemaría aunque la segunda siguiera encendida — o peor, la quemaría una
    // llama que ya no la cubre.
    //
    // Cada llama lleva SU lista, y al morir quema lo que siga adentro de su
    // radio. Lo que ya no esté —recogido, absorbido por un slime,
    // destruido— no está en condiciones de quemarse, y eso se comprueba al
    // final y no al anotarse.

    private readonly List<ArrowPickup> exposedArrows = new List<ArrowPickup>();

    private static readonly Collider2D[] exposureBuffer = new Collider2D[16];

    /// <summary>Anota las flechas que estan debajo de esta llama.</summary>
    private void TrackExposedArrows()
    {
        int count = Physics2D.OverlapCircleNonAlloc(transform.position, damageRadius, exposureBuffer);

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = exposureBuffer[i];
            exposureBuffer[i] = null;
            if (hit == null) continue;

            ArrowPickup pickup = hit.GetComponent<ArrowPickup>();
            if (pickup == null) pickup = hit.GetComponentInParent<ArrowPickup>();

            if (pickup == null || exposedArrows.Contains(pickup)) continue;

            exposedArrows.Add(pickup);
        }
    }

    /// <summary>Al apagarse, carboniza lo que siga tirado adentro.
    ///
    /// SE VUELVE A COMPROBAR LA DISTANCIA, y no alcanza con haber estado
    /// anotada: una flecha que el desparramo movió fuera del radio ya no está
    /// en el fuego, y quemarla sería quemarla por donde estuvo.
    ///
    /// Y si otra llama viva la sigue cubriendo, tampoco: su fuego no terminó.
    /// Eso es lo que hace que dos campos solapados se comporten como uno.</summary>
    private void BurnLeftoverArrows()
    {
        // PRIMERO SE SACA DE LA LISTA DE LLAMAS VIVAS. Si no, la pregunta de
        // "¿otra llama la sigue cubriendo?" se contesta a sí misma —esta
        // llama todavía está en `live`— y no se quemaría nunca ninguna.
        live.Remove(this);

        for (int i = 0; i < exposedArrows.Count; i++)
        {
            ArrowPickup pickup = exposedArrows[i];

            // Recogida, absorbida por un slime, destruida al cambiar de
            // escena: ya no hay nada que quemar.
            if (pickup == null) continue;

            Vector2 at = pickup.transform.position;

            if (((Vector2)transform.position - at).sqrMagnitude
                > damageRadius * damageRadius) continue;

            // Otra llama todavía la cubre: su fuego no se terminó.
            if (BurnsWithin(at, 0f)) continue;

            pickup.Char();
        }

        exposedArrows.Clear();
    }

    /// <summary>Daño a todo lo que tenga `Health` encima de la llama. Se usa
    /// `GetComponent&lt;Health&gt;()` genérico y NO `EnemyTargeting`, que a
    /// propósito solo devuelve enemigos válidos: acá el fuego tiene que poder
    /// pegarle también al jugador y a los objetos rompibles.</summary>
    private void Burn()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, damageRadius);

        foreach (Collider2D hit in hits)
        {
            if (hit.isTrigger) continue;

            Health health = hit.GetComponent<Health>();
            if (health == null) health = hit.GetComponentInParent<Health>();
            if (health == null || health.CurrentHealth <= 0) continue;

            GoblinAI enemy = hit.GetComponent<GoblinAI>();
            if (enemy == null) enemy = hit.GetComponentInParent<GoblinAI>();

            // El caminante de fuego no recibe daño repetido, pero cada nuevo
            // contacto con una llama reinicia su tiempo antes de aplicar esta
            // inmunidad. Si no, quedarse sobre fuego lo dejaba ardiendo para
            // siempre sin que el contacto pudiera renovar el estado.
            if (enemy != null && enemy.IsFireWalker)
            {
                enemy.IgniteAsFireWalker();
                continue;
            }

            // ====================== EL QUE YA ARDE NO SE QUEMA ======================
            //
            // Pedido (L2-03): el enemigo que entra al fuego "recibe solo el
            // primer impacto de fuego de ese encuentro y se transforma en una
            // variante hostil de asalto con fuego. La variante transformada
            // queda inmune al fuego de piso para que no reciba hits repetidos
            // ni muera por quedarse encima".
            //
            // `FireImmune` es la marca que ya usa todo el fuego del juego
            // —`BurningEffect` la respeta desde que existe la Araña de Lava—
            // y hasta ahora la llama del piso era la única que no la miraba.
            // El enemigo que cruza se prende al final de este mismo bucle y
            // se la pone, así que el orden da justo lo pedido: cobra el
            // primer tic y ninguno más. Si ya es caminante de fuego, la
            // comprobación anterior renueva su temporizador sin volver a
            // cobrar daño.
            if (hit.GetComponentInParent<FireImmune>() != null) continue;

            PlayerController player = hit.GetComponent<PlayerController>();
            if (player == null) player = hit.GetComponentInParent<PlayerController>();
            if (player != null)
            {
                if (!TouchesVisibleFlame(hit, player)) continue;

                // El atrapamiento le cobra con SU reloj de tres segundos (ver
                // `PurpleFireTrap`): si acá se le cobrara además el tic de
                // 0.6 s del campo, el fuego mágico pegaría cinco veces más
                // que el normal estando el mago clavado y sin poder salir.
                if (PurpleFireTrap.Holds(player.gameObject)) continue;

                DamagePlayerOnFireContact(health, player);
            }
            else
            {
                int damage = Random.Range(minDamage, maxDamage + 1);
                health.TakeDamage(damage, transform.position, "Fuego de la Grieta");
            }

            if (enemy != null) enemy.IgniteAsFireWalker();
        }

        if (Random.value < 0.5f)
        {
            ArrowFx.Burst(transform.position, 1, sparkColor, 0.09f, 0.3f, 0.2f);
        }
    }

    private const float StrongImpactPassThroughThreshold = 12f;

    private void DamagePlayerOnFireContact(Health health, PlayerController player)
    {
        if (IsProtectedFromFire(health) || playerContactDamageTimer > 0f) return;

        // TakeDamage dispara HitFeedback, que aplica un empujón normal. Si el
        // jugador ya atravesaba la llama por un impacto fuerte, conserva ese
        // vector y su tiempo restante para que el daño del fuego no lo anule.
        bool preserveStrongImpact = player != null
            && (player.FirePassThroughActive
                || (player.IsKnockedBack
                    && player.KnockbackSpeed >= StrongImpactPassThroughThreshold));
        Vector2 impactVelocity = preserveStrongImpact ? player.KnockbackVelocity : Vector2.zero;
        float impactTime = preserveStrongImpact ? player.KnockbackTimeRemaining : 0f;
        if (preserveStrongImpact) player.AllowFirePassThrough();

        int damage = Random.Range(minDamage, maxDamage + 1);
        string sourceName = DevoursLightArrows ? "Fuego Mágico de la Grieta" : "Fuego de la Grieta";
        PlayerFireDamageProtection.TryTakeFireDamage(health, damage, transform.position, sourceName);
        playerContactDamageTimer = tickInterval;

        if (preserveStrongImpact && health.CurrentHealth > 0)
            player.ApplyKnockback(impactVelocity, impactTime);
    }

    private static bool IsProtectedFromFire(Health health)
    {
        // `Health.TakeDamage` ya descarta el daño por invulnerabilidad, pero el
        // retroceso de las llamas se aplica aparte. Consultar también el estado
        // de RespawnImmunity evita ambos efectos incluso si otro sistema acaba
        // de escribir `IsInvulnerable` en este mismo cuadro.
        return health != null
            && (health.IsInvulnerable || RespawnImmunity.IsActiveFor(health));
    }

    private void RepelPlayerWhoWalksIntoFire()
    {
        // Update sigue corriendo durante Time.timeScale = 0; no debe dejar
        // una orden de knockback pendiente para el primer frame al reanudar.
        if (Time.timeScale <= 0.001f) return;

        Vector2 contactCenter = (Vector2)transform.position + VisibleContactOffset;
        int count = Physics2D.OverlapBoxNonAlloc(contactCenter, VisibleContactSize,
            0f, repelBuffer);
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = repelBuffer[i];
            repelBuffer[i] = null;
            if (hit == null || hit.isTrigger) continue;

            // EL CAMPO MAGICO TAMBIEN DEJA TIESO AL CENTRO. Sin daño: lo
            // que le quita es el turno (ver
            // `EnergyCenterEffects.StunByPurpleFire`). Va antes del filtro de
            // jugador porque el Centro no es uno.
            if (DevoursLightArrows)
            {
                EnergyCenterEffects center = hit.GetComponentInParent<EnergyCenterEffects>();
                if (center != null)
                {
                    center.StunByPurpleFire(lifeRemaining);
                    continue;
                }
            }

            PlayerController player = hit.GetComponent<PlayerController>();
            if (player == null) player = hit.GetComponentInParent<PlayerController>();
            if (player == null) continue;

            Health playerHealth = hit.GetComponent<Health>();
            if (playerHealth == null) playerHealth = player.GetComponent<Health>();
            if (IsProtectedFromFire(playerHealth)) continue;

            // ====================== EL FUEGO MAGICO NO EMPUJA: AGARRA ======================
            //
            // Pedido (L2-22): atrapado por la energía púrpura el mago "no
            // puede caminar" y el daño "se aplica una vez cada 3 segundos, no
            // (...) con la cadencia del fuego rojo normal".
            //
            // Así que acá se bifurca y no se suma: el empujón y el tic de
            // contacto son del fuego rojo, y el campo mágico los reemplaza por
            // el atrapamiento, que trae su propio reloj de daño. Dejar los dos
            // sería el mago rebotando adentro de un campo del que no puede
            // salir, cobrando dos veces.
            //
            // LA VIDA RESTANTE DE ESTA LLAMA es lo que dura el agarre, y como
            // esto corre cada cuadro mientras siga adentro, el atrapamiento se
            // apaga exactamente con el campo. Las nueve celdas del 3×3 llaman
            // todas acá y `Apply` estira el único estado que hay.
            if (DevoursLightArrows)
            {
                PurpleFireTrap.Apply(player.gameObject, lifeRemaining, minDamage, maxDamage);
                continue;
            }

            // Un golpe externo fuerte puede conservar su impulso a través del
            // fuego. El daño de la propia llama no cuenta como ese impacto.
            bool strongImpact = player.IsKnockedBack
                && player.KnockbackSpeed >= StrongImpactPassThroughThreshold;
            if (strongImpact) player.AllowFirePassThrough();

            if (PlayerFireDamageProtection.IsImmune(player)) continue;

            DamagePlayerOnFireContact(playerHealth, player);
            if (player.FirePassThroughActive) continue;

            // El golpe ocurre al tocar el hull visible y el retroceso se ve.
            // Reaplicarlo mientras sigue dentro impide cruzar caminando sin
            // teletransportarlo ni devolverlo a otra llama contigua.
            RepelPlayerOnce(player);
        }
    }

    private static void RepelPlayerOnce(PlayerController player)
    {
        if (player == null || playerRepelledOnFrame == Time.frameCount) return;
        playerRepelledOnFrame = Time.frameCount;

        Collider2D body = player.GetComponent<Collider2D>();
        if (body == null) body = player.GetComponentInChildren<Collider2D>();
        if (body == null) return;

        Bounds bodyBounds = body.bounds;
        Vector2 sum = Vector2.zero;
        for (int i = 0; i < live.Count; i++)
        {
            FirePatch patch = live[i];
            if (patch == null) continue;

            Vector2 center = (Vector2)patch.transform.position + VisibleContactOffset;
            Vector2 half = VisibleContactSize * 0.5f;
            bool overlaps = bodyBounds.max.x >= center.x - half.x
                && bodyBounds.min.x <= center.x + half.x
                && bodyBounds.max.y >= center.y - half.y
                && bodyBounds.min.y <= center.y + half.y;
            if (!overlaps) continue;

            Vector2 away = (Vector2)player.transform.position - (Vector2)patch.transform.position;
            if (away.sqrMagnitude > 0.0001f) sum += away.normalized;
        }

        if (sum.sqrMagnitude < 0.0001f) sum = -player.FacingDirection;
        if (sum.sqrMagnitude < 0.0001f) sum = Vector2.up;

        HitFeedback feedback = player.GetComponent<HitFeedback>();
        float speed = feedback != null && feedback.KnockbackForce > 0f
            ? feedback.KnockbackForce
            : PlayerFireRepelSpeed;
        float duration = feedback != null && feedback.KnockbackDuration > 0f
            ? feedback.KnockbackDuration
            : PlayerFireRepelDuration;

        // ====================== Y MIRA DONDE LO VA A DEJAR ======================
        //
        // Pedido (L2-23): "campos contiguos no deben sobrescribirse entre sí
        // NI LANZARLO HACIA OTRA LLAMA".
        //
        // Combinar la dirección no alcanza para cumplirlo, y el caso donde se
        // ve es el de dos celdas EN DIAGONAL: están a 1.41 y el cuerpo no
        // llega a tocar las dos a la vez, así que la suma tiene un solo
        // término y empuja igual que si hubiera una sola llama — derecho
        // adentro de la otra. Medido en `Tools/sim_fuego_muro.py`: sin esto,
        // el jugador no sale nunca de una diagonal.
        //
        // La solución no es otro número de fuerza: es preguntar a dónde cae.
        // Se prueba la dirección combinada y, si aterriza en fuego, los giros
        // de a 90° y 45° hasta encontrar una que deje el cuerpo limpio.
        Vector2 aimed = AimClearOfFire(player, bodyBounds, sum.normalized, speed * duration);

        // SIN SALIDA NO HAY EMPUJON. Parado en el medio de un campo de nueve
        // celdas no hay ninguna dirección que lo deje limpio: tirarlo hacia
        // cualquier lado es tirarlo a otra llama, y eso es exactamente el
        // rebote. Quieto se sigue quemando —la llama no deja de doler— pero
        // puede caminar para afuera, que es lo único que de verdad lo saca.
        if (aimed.sqrMagnitude < 0.0001f) return;

        player.ApplyKnockback(aimed * speed, duration);
    }

    /// <summary>Los giros que se prueban, en orden: de frente, al revés, a los
    /// costados y las cuatro diagonales. El primero que deje el cuerpo fuera
    /// del fuego gana.</summary>
    private static readonly float[] RepelTurns = { 0f, 180f, 90f, -90f, 45f, -45f, 135f, -135f };

    private static Vector2 AimClearOfFire(PlayerController player, Bounds bodyBounds,
        Vector2 wanted, float reach)
    {
        if (wanted.sqrMagnitude < 0.0001f || reach <= 0f) return wanted;

        for (int i = 0; i < RepelTurns.Length; i++)
        {
            Vector2 candidate = Rotate(wanted, RepelTurns[i]);

            if (!LandsInFire(bodyBounds, candidate * reach)) return candidate;
        }

        return Vector2.zero;
    }

    private static Vector2 Rotate(Vector2 v, float degrees)
    {
        if (degrees == 0f) return v;

        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);

        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }

    /// <summary>Si el cuerpo, movido `offset`, seguiría tocando el hull
    /// visible de alguna llama. Es la MISMA prueba de solape que usa el
    /// empujón, corrida de lugar: dos medidas distintas darían un empujón que
    /// cree que salió y un fuego que opina lo contrario.</summary>
    private static bool LandsInFire(Bounds bodyBounds, Vector2 offset)
    {
        Bounds moved = bodyBounds;
        moved.center = moved.center + new Vector3(offset.x, offset.y, 0f);

        for (int i = 0; i < live.Count; i++)
        {
            FirePatch patch = live[i];
            if (patch == null) continue;

            Vector2 center = (Vector2)patch.transform.position + VisibleContactOffset;
            Vector2 half = VisibleContactSize * 0.5f;

            if (moved.max.x >= center.x - half.x
                && moved.min.x <= center.x + half.x
                && moved.max.y >= center.y - half.y
                && moved.min.y <= center.y + half.y)
                return true;
        }

        return false;
    }

    private bool TouchesVisibleFlame(Collider2D candidate, PlayerController player)
    {
        if (candidate == null || player == null) return false;

        Vector2 contactCenter = (Vector2)transform.position + VisibleContactOffset;
        int count = Physics2D.OverlapBoxNonAlloc(contactCenter, VisibleContactSize,
            0f, visibleContactBuffer);

        bool touches = false;
        for (int i = 0; i < count; i++)
        {
            Collider2D overlap = visibleContactBuffer[i];
            visibleContactBuffer[i] = null;
            if (overlap == null || overlap.isTrigger) continue;

            PlayerController overlapPlayer = overlap.GetComponent<PlayerController>();
            if (overlapPlayer == null)
                overlapPlayer = overlap.GetComponentInParent<PlayerController>();

            if (overlap == candidate || overlapPlayer == player)
                touches = true;
        }

        return touches;
    }

}
