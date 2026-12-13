using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

/// <summary>
/// Un huevo secreto. No avisa nada, no brilla, no suelta nada al romperse — y
/// cuando se rompe el ÚLTIMO del piso, se parte en dos y aparece la ruleta
/// (ver `EggRouletteReward`).
///
/// NO SUELTA LOOT, Y ES LA REGLA QUE SOSTIENE TODO EL SECRETO. Cualquier cosa
/// que cayera del primer huevo —una moneda, una chispa de premio— le diría al
/// jugador "esto da algo, busca más", y el easter egg pasaría de descubrimiento
/// a lista de tareas. Los primeros se rompen sin premio: solo al completar la
/// cantidad aleatoria de este piso aparece la ruleta.
///
/// ================= YA NO ES UN OBJETO ROMPIBLE =================
///
/// Antes heredaba de `BreakableLootObjectBase`: tenía seis puntos de vida, una
/// barra, números de daño y se podía moler a dagazos como una caja. Eso estaba
/// mal por dos motivos.
///
/// El primero es de diseño, y se pidió explícitamente: un huevo de Pascua no
/// es un enemigo. Se rompe de UN flechazo o no se rompe. Sin vida, sin barra,
/// sin lógica de combate.
///
/// El estado de cada huevo pertenece a `EggHuntProgress`: identidad, posición
/// y rotura se guardan por piso. Al reconstruir el nivel reaparecen solo los
/// IDs activos, sin reiniciar el contador ni duplicar el premio.
///
/// ================= SOLO LAS FLECHAS, Y NO LAS FRENA =================
///
/// El collider es un TRIGGER, y de ahí salen las tres cosas que se pidieron,
/// las tres sin escribir ninguna excepción:
///
/// - **La flecha lo atraviesa.** `Arrow.OnTriggerEnter2D` arranca con
///   `if (other.isTrigger) return;`, así que ni siquiera se entera: no se
///   detiene, no gasta perforación y sigue su camino.
/// - **La daga lo ignora.** El golpe cuerpo a cuerpo busca un `Health` entre
///   lo que toca (ver `PlayerMelee`), y un huevo ya no tiene ninguno.
/// - **Y nada más lo toca.** Cualquier otro ataque del juego daña a través de
///   `Health`. Sin `Health` no hay forma de hacerle nada.
///
/// Quien detecta el flechazo es el huevo, no la flecha: es él quien mira si lo
/// que lo atravesó era un `Arrow`. Así la mecánica de las flechas no cambia ni
/// una línea.
///
/// EL PREMIO SE PIDE UNA SOLA VEZ, y no lo decide este huevo: lo decide
/// `EggHuntProgress.NotifyBrokenAndAskForReward`, que cuenta y marca en la
/// misma operación. Si fueran dos pasos, dos huevos rotos en el mismo cuadro
/// darían dos ruletas.
/// </summary>
public class SecretEgg : MonoBehaviour
{
    /// <summary>Cuántos huevos vivos hay ahora mismo. Lo usa el generador para
    /// no repartir dos veces en el mismo piso.</summary>
    public static int LiveCount { get; private set; }
    public bool IsAvailableForRabbit => !broken && isActiveAndEnabled;

    /// <summary>El radio del disparo, no del dibujo. Un poco más chico que el
    /// huevo: rozarlo con el canto de una flecha que pasaba de largo se
    /// sentiría como un acierto regalado.</summary>
    private const float HitRadius = 0.26f;
    private const float SwayAngle = 3f;
    private const float SwayFrequency = 2.2f;
    private const float EscapeMargin = 1.25f;
    private const int EscapeAttempts = 48;
    private const float EscapeDuration = 0.24f;
    private const float RecheckDelay = 0.6f;

    private int design;
    private int floorIndex;
    private int eggIndex;
    private SpriteRenderer spriteRenderer;
    private Collider2D hitCollider;
    private bool hiddenByDarkness;
    private Quaternion baseRotation;
    private Vector3 baseScale;
    private Transform player;
    private PlayerMelee playerMelee;
    private bool escaping;
    private float nextEscapeCheck;

    /// <summary>Ya se rompió. Es el cerrojo contra el golpe doble.
    ///
    /// NO ALCANZA CON DESTRUIR EL OBJETO: `Destroy` de Unity no se cumple
    /// hasta el final del cuadro, así que dos flechas que lleguen juntas
    /// —una ráfaga triple, un rebote— entrarían las dos a `OnTriggerEnter2D`
    /// y contarían dos huevos rotos de uno solo. Con el cerrojo, la segunda se
    /// va por el `return`.</summary>
    private bool broken;

    public static SecretEgg Spawn(Vector2 at, int design, string id, int floorIndex, int eggIndex)
    {
        GameObject obj = new GameObject("HuevoSecreto_" + id);
        obj.transform.position = new Vector3(at.x, at.y, 0f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = EggSpriteFactory.Get(design);
        renderer.sortingOrder = PickupBase.LootSortingOrder;

        // TRIGGER Y NO SÓLIDO. Antes el huevo estorbaba como una caja; ahora
        // se puede caminar por encima. Es la contrapartida de que la flecha lo
        // atraviese —son el mismo collider— y de paso es lo correcto para algo
        // escondido: un objeto secreto que te frena el paso deja de estar
        // escondido en cuanto chocás con él.
        CircleCollider2D collider = obj.AddComponent<CircleCollider2D>();
        collider.radius = HitRadius;
        collider.isTrigger = true;

        SecretEgg egg = obj.AddComponent<SecretEgg>();
        egg.design = design;
        egg.floorIndex = floorIndex;
        egg.eggIndex = eggIndex;
        egg.spriteRenderer = renderer;
        egg.hitCollider = collider;
        egg.baseScale = obj.transform.localScale;

        return egg;
    }

    private void Awake()
    {
        LiveCount++;

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (hitCollider == null) hitCollider = GetComponent<Collider2D>();
        baseRotation = transform.rotation;
        baseScale = transform.localScale;
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            player = playerObject.transform;
            playerMelee = playerObject.GetComponent<PlayerMelee>();
        }
    }

    private void Update()
    {
        // Los huevos se generan antes que DarkZone en el generador procedural,
        // por eso consultamos el registro vivo en lugar de cachear la zona en
        // Awake. Son pocos objetos y solo aplicamos cambios al entrar/salir.
        DarkZone zone = DarkZone.ZoneAt(transform.position);
        bool shouldHide = zone != null && !zone.Cleared;
        if (shouldHide == hiddenByDarkness) return;

        hiddenByDarkness = shouldHide;
        if (spriteRenderer != null) spriteRenderer.enabled = !shouldHide;
        if (hitCollider != null) hitCollider.enabled = !shouldHide && !broken;
    }

    private void LateUpdate()
    {
        if (broken || escaping) return;
        transform.rotation = baseRotation * Quaternion.Euler(0f, 0f,
            Mathf.Sin(Time.time * SwayFrequency + GetInstanceID() * 0.013f) * SwayAngle);

        if (hiddenByDarkness || player == null || playerMelee == null || Time.time < nextEscapeCheck) return;

        // ====================== NO HUYE DE UN FANTASMA ======================
        //
        // Reporte: "cuando player se acerca porque esta respawneando siendo
        // revivido por gato, esta regla no debe aplicar; no debe mandar a los
        // huevos a otra parte porque se supone que en ese respawn el player
        // aun no esta en partida, sino que esta en modo fantasma".
        //
        // Y pasaba todo el tiempo: al morir, el cuerpo sale flotando hacia
        // arriba y despues el Gato lo lleva al sitio donde revive (ver
        // `PlayerDeathHandler` y `RespawnCatCinematic`). Ese viaje cruza media
        // pantalla, y cada huevo que rozaba al pasar salia corriendo — el
        // jugador volvia a la vida y sus huevos estaban en otro lado, sin
        // ninguna explicacion.
        //
        // LA CONDICION ES UNA SOLA, y es la que el propio juego ya usa para
        // decir "ya se puede jugar": `PlayerMelee` apagado. `PlayerDeathHandler`
        // lo apaga al morir y lo vuelve a prender en la misma linea en que
        // devuelve el control y la recogida de loot, con el comentario de que
        // "poder jugar y poder levantar cosas son el mismo momento". Huir de
        // alguien que no puede pegarte es del mismo momento.
        //
        // Preguntarlo asi y no enumerar estados —muerto, en cinematica, con el
        // control bloqueado— es lo que evita tener dos relojes que algun dia
        // se desincronizan.
        if (!playerMelee.isActiveAndEnabled) return;
        float requiredDistance = playerMelee.ManualEffectiveRange + HitRadius + EscapeMargin;
        if (((Vector2)player.position - (Vector2)transform.position).sqrMagnitude >= requiredDistance * requiredDistance) return;

        nextEscapeCheck = Time.time + RecheckDelay;
        Vector3 destination;
        if (TryFindEscapeDestination(requiredDistance, out destination)) StartCoroutine(EscapeTo(destination));
    }

    private bool TryFindEscapeDestination(float requiredDistance, out Vector3 destination)
    {
        destination = transform.position;
        Tilemap walls = FindTilemap("Tilemap");
        Tilemap objects = FindTilemap("Objects");
        Tilemap holes = FindTilemap("Tilemap - Holes");
        if (walls == null) return false;
        Tilemap[] obstacles = { walls, objects, holes };
        BoundsInt bounds = walls.cellBounds;

        for (int i = 0; i < EscapeAttempts; i++)
        {
            Vector3Int cell = new Vector3Int(Random.Range(bounds.xMin, bounds.xMax), Random.Range(bounds.yMin, bounds.yMax), 0);
            if (walls.HasTile(cell) || (objects != null && objects.HasTile(cell)) || (holes != null && holes.HasTile(cell))) continue;
            Vector3 candidate = walls.GetCellCenterWorld(cell);
            if (Vector2.Distance(candidate, player.position) < requiredDistance || DarkZone.ZoneAt(candidate) != null) continue;

            Collider2D[] overlaps = Physics2D.OverlapCircleAll(candidate, HitRadius + 0.08f);
            bool occupied = false;
            for (int j = 0; j < overlaps.Length; j++)
            {
                Collider2D overlap = overlaps[j];
                if (overlap == null || overlap.transform == transform || overlap.isTrigger) continue;
                occupied = true;
                break;
            }
            if (occupied) continue;

            List<Vector2> path = GridPathfinder.FindPath(player.position, candidate, obstacles);
            if (path == null || path.Count == 0) continue;
            destination = candidate;
            return true;
        }
        return false;
    }

    private static Tilemap FindTilemap(string objectName)
    {
        GameObject obj = GameObject.Find(objectName);
        return obj != null ? obj.GetComponent<Tilemap>() : null;
    }

    private IEnumerator EscapeTo(Vector3 destination)
    {
        escaping = true;
        if (hitCollider != null) hitCollider.enabled = false;
        float elapsed = 0f;
        while (elapsed < EscapeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / EscapeDuration);
            float fade = t < 0.5f ? 1f - t * 2f : (t - 0.5f) * 2f;
            if (t >= 0.5f) transform.position = destination;
            if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 1f, 1f, fade);
            transform.localScale = baseScale * (1f - Mathf.Sin(t * Mathf.PI) * 0.45f);
            yield return null;
        }
        transform.position = destination;
        EggHuntProgress.SetPosition(floorIndex, eggIndex, destination);
        transform.localScale = baseScale;
        if (spriteRenderer != null) spriteRenderer.color = Color.white;
        escaping = false;
        if (hitCollider != null) hitCollider.enabled = !hiddenByDarkness && !broken;
        nextEscapeCheck = Time.time + RecheckDelay;
    }

    private void OnDestroy()
    {
        LiveCount--;
    }

    /// <summary>Lo atravesó algo. Si era una flecha, se rompe.</summary>
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (broken || other == null) return;

        // El estado lógico también se comprueba al recibir el callback: evita
        // que un impacto en el mismo paso de física que oscurece la zona rompa
        // el huevo antes de que Update desactive su collider.
        DarkZone zone = DarkZone.ZoneAt(transform.position);
        if (zone != null && !zone.Cleared) return;

        // SOLO FLECHAS, preguntado por el componente y no por una capa ni un
        // tag: `Arrow` es la clase que define lo que es una flecha en este
        // juego, así que es la pregunta que no se puede desincronizar.
        if (other.GetComponent<Arrow>() == null) return;

        Break();
    }

    private void Break()
    {
        broken = true;

        // El collider se apaga YA, sin esperar a que el objeto muera: es el
        // segundo cerrojo contra el golpe doble, y el que cubre el caso de dos
        // flechas en el mismo cuadro de física.
        Collider2D collider = GetComponent<Collider2D>();
        if (collider != null) collider.enabled = false;

        SpriteRenderer renderer = GetComponent<SpriteRenderer>();
        if (renderer != null) renderer.enabled = false;

        EggConfetti.Burst(transform.position);

        // EL CONTADOR SE DESTAPA ACÁ Y NO ANTES. Hasta este instante el
        // jugador no tenía forma de saber que los huevos se cuentan; romper el
        // primero es lo único que lo revela (ver `SecretEggCounter`).
        EggHuntProgress.CounterRevealed = true;

        bool wasLast = EggHuntProgress.NotifyBrokenAndAskForReward(floorIndex, eggIndex);

        // Después de contar, para que el número ya esté bajado.
        SecretEggCounter.Refresh();

        if (wasLast)
        {
            // ERA EL ÚLTIMO. Se parte en dos de verdad y de ahí sale la ruleta.
            //
            // El objeto que hace la animación es APARTE y no este huevo: este
            // se destruye en esta misma línea, así que una corrutina suya se
            // cortaría a mitad del espectáculo.
            EggCrackShow.Play(transform.position);
        }

        Destroy(gameObject);
    }
}

/// <summary>
/// El quiebre del último huevo: las dos mitades del cascarón saltando, las
/// chispas, la lluvia de gatitos, y después la ruleta.
///
/// VIVE EN SU PROPIO OBJETO porque el huevo que lo dispara se destruye medio
/// segundo después de romperse. Una corrutina del huevo moriría con él justo
/// en el momento más importante del easter egg.
/// </summary>
public class EggCrackShow : MonoBehaviour
{
    private static readonly Color Gold = new Color(1f, 0.86f, 0.35f);

    public static void Play(Vector2 at)
    {
        GameObject obj = new GameObject("QuiebreDelHuevo");
        obj.transform.position = new Vector3(at.x, at.y, 0f);

        obj.AddComponent<EggCrackShow>().StartCoroutine(obj.GetComponent<EggCrackShow>().Run(at));
    }

    private IEnumerator Run(Vector2 at)
    {
        SpawnHalf(at, EggSpriteFactory.Half(0), new Vector2(-2.2f, 3.4f));
        SpawnHalf(at, EggSpriteFactory.Half(1), new Vector2(2.2f, 2.6f));

        ArrowFx.Burst(at, 30, Gold, 0.14f, 0.8f, 1.8f);

        CameraFollow camera = FindObjectOfType<CameraFollow>();
        if (camera != null) camera.Shake(0.2f);

        // La misma fiesta que cuando se libera un gato preso (ver
        // `TrappedCat`): es el momento más alegre que este juego sabe hacer, y
        // reusarlo hace que el jugador reconozca de qué tamaño es la noticia
        // antes de leer una sola palabra.
        CatRainOverlay rain = CatRainOverlay.Ensure();
        if (rain != null) rain.StartRain();

        for (int i = 0; i < 10; i++)
        {
            ArrowFx.Burst(at + Random.insideUnitCircle * 1.2f, 3, Gold, 0.11f, 0.6f, 1.2f);
            yield return new WaitForSeconds(0.08f);
        }

        yield return new WaitForSeconds(0.5f);

        EggRouletteReward.Open();

        Destroy(gameObject);
    }

    private void SpawnHalf(Vector2 at, Sprite sprite, Vector2 velocity)
    {
        GameObject obj = new GameObject("Cascaron");
        obj.transform.position = new Vector3(at.x, at.y, 0f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = PickupBase.LootSortingOrder + 1;

        obj.AddComponent<ShellPiece>().Launch(velocity);
    }

    /// <summary>Media cáscara volando: sube, gira y cae. Sin física real —un
    /// Rigidbody para dos pedazos de adorno sería pedirle al motor que resuelva
    /// algo que una parábola de cuatro líneas resuelve mejor.</summary>
    private class ShellPiece : MonoBehaviour
    {
        private Vector2 velocity;
        private float spin;
        private float life;

        public void Launch(Vector2 initial)
        {
            velocity = initial;
            spin = Random.Range(-320f, 320f);
        }

        private void Update()
        {
            life += Time.deltaTime;

            velocity.y -= 9f * Time.deltaTime;
            transform.position += (Vector3)(velocity * Time.deltaTime);
            transform.Rotate(0f, 0f, spin * Time.deltaTime);

            if (life > 1.6f) Destroy(gameObject);
        }
    }
}
