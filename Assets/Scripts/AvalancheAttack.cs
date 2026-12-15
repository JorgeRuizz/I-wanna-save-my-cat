using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// La Avalancha: el cuarto y último ataque de las Grietas (ver
/// `RiftAttackController`).
///
/// Una nube MONSTRUO aparece arriba de la vista, se infla cargando, y suelta
/// un cúmulo de nieve del ancho de 5 celdas que baja por toda la pantalla.
///
/// Lo que lo distingue de los otros tres: no hace daño. Si te alcanza, te
/// LLEVA. Y el ataque está construido entero alrededor de una sola regla —
/// **tiene que ser escapable**. Por eso baja medio rápido y no rápido: una vez
/// atrapado, el jugador se mueve a la misma velocidad que la avalancha, así
/// que no está perdido, está ocupado. Si reacciona y se tira de costado, sale;
/// si se queda tildado o intenta pelearle de frente a la corriente, termina
/// arrastrado lejos de la Grieta (ver `PlayerController.GetCarriedVelocity`,
/// donde vive la regla de "de costado sí, de frente no").
///
/// El castigo no es perder vida, es perder POSICIÓN: te saca de encima de la
/// Grieta justo cuando la estabas rompiendo, y de paso te puede dejar servido
/// sobre un pozo. Es el mismo espíritu que la nieve, un ataque de control, pero
/// concentrado en un solo golpe grande en vez de repartido por el piso.
/// </summary>
public class AvalancheAttack : MonoBehaviour, IRiftAttack
{
    private const int MonsterCloudSortingOrder = 21;

    [Header("Nube monstruo")]
    [Tooltip("Cuánto tarda en aparecer, inflarse y soltar el cúmulo.")]
    [SerializeField] private float windUpDuration = 1.6f;
    [SerializeField] private float cloudScale = 2.6f;
    [Tooltip("Cuánto se queda la nube después de soltar, antes de desvanecerse.")]
    [SerializeField] private float cloudLinger = 1.2f;

    [Header("Cúmulo")]
    [Tooltip("Ancho del cúmulo EN CELDAS. Cinco es el pedido: ancho de sobra para que esquivarlo cueste, angosto de sobra para que salirse de costado sea posible.")]
    [SerializeField] private float massWidthCells = 5f;
    [SerializeField] private float massHeightCells = 2.6f;
    [Tooltip("Velocidad de bajada. MEDIA a propósito — si fuera rápida, el jugador atrapado no tendría tiempo de reaccionar y el ataque pasaría de exigente a injusto.")]
    [SerializeField] private float massFallSpeed = 3.6f;
    [SerializeField] private int chunkCount = 16;

    [Header("Rastro de nieve")]
    [Tooltip("La avalancha va dejando nieve por donde pasa. Es lo que la conecta con la Tormenta de Nieve: después de que pasa, esa franja del piso queda resbalosa un rato. Destildalo si preferís que sea solo el empujón.")]
    [SerializeField] private bool leavesSnowTrail = true;
    [SerializeField] private Vector2 trailSnowLifeRange = new Vector2(8f, 16f);

    public bool IsRunning { get; private set; }

    private AvalancheMass mass;
    private SpriteRenderer cloudRenderer;
    private Transform cloudTransform;

    private float windUpRemaining;
    private float lingerRemaining;
    private bool released;
    private Camera cam;
    private float tension01;
    private float rangeMultiplier = 1f;

    public static AvalancheAttack Launch(Vector3 riftPosition, float tension = 0f)
    {
        GameObject obj = new GameObject("Avalancha");
        obj.transform.position = riftPosition;

        AvalancheAttack attack = obj.AddComponent<AvalancheAttack>();
        attack.tension01 = Mathf.Clamp01(tension);
        attack.rangeMultiplier = RiftAttackController.RangeMultiplierAt(riftPosition);
        attack.Begin();

        return attack;
    }

    private void Begin()
    {
        cam = Camera.main;

        windUpRemaining = windUpDuration;
        lingerRemaining = cloudLinger;
        IsRunning = true;

        BuildCloud();
    }

    /// <summary>El desvio del temblor que se aplico el cuadro pasado, para
    /// poder deshacerlo. Ver `UpdateWindUp`.</summary>
    private Vector3 shakeOffset;

    /// <summary>Cuando avanzo el tiempo de juego por ultima vez, en reloj
    /// de pared. Ver `FrozenEffectWatchdog`.</summary>
    private float lastAdvance;

    /// <summary>Chispas por segundo del aviso, a pleno temblor. Antes era una
    /// tirada por cuadro, que a 60 fps daba unas treinta por segundo: este
    /// numero conserva ese ritmo pero deja de depender de los cuadros.</summary>
    private const float SparksPerSecond = 30f;

    private void BuildCloud()
    {
        GameObject obj = new GameObject("NubeMonstruo");
        obj.transform.SetParent(transform, false);

        cloudRenderer = obj.AddComponent<SpriteRenderer>();
        cloudRenderer.sprite = StormSpriteFactory.MonsterCloud;
        cloudRenderer.sortingOrder = MonsterCloudSortingOrder;
        cloudRenderer.color = new Color(1f, 1f, 1f, 0f);

        cloudTransform = obj.transform;
        cloudTransform.localScale = Vector3.one * cloudScale * 0.4f;
    }

    private void Update()
    {
        if (!IsRunning) return;

        // ====================== EN PAUSA NO PASA NADA, Y HAY QUE DECIRLO ======================
        //
        // `Update` SIGUE CORRIENDO con `Time.timeScale = 0` — lo unico que
        // vale cero es `Time.deltaTime`. Asi que todo lo que este metodo
        // hiciera POR CUADRO en vez de por tiempo seguia pasando en pausa, y
        // eso era exactamente el defecto reportado: la nube temblando en el
        // aire y soltando particulas con el juego detenido, hasta irse
        // caminando sola de la pantalla.
        //
        // Mas abajo las dos causas quedaron arregladas una por una, pero
        // este corte va igual y primero: mientras el juego este pausado,
        // este ataque no tiene nada que hacer, y depender de que nadie
        // vuelva a escribir una linea por cuadro es depender de la suerte.
        // Y SI LLEVA DEMASIADO TIEMPO REAL DETENIDA, SE LIMPIA. La guarda de
        // abajo deja a la nube sin ningun reloj mientras el juego no avance:
        // sin esto, una nube congelada a mitad de su animacion de entrada se
        // queda pequeña en pantalla para siempre. Ver `FrozenEffectWatchdog`.
        if (FrozenEffectWatchdog.IsStuck(ref lastAdvance, "La Avalancha"))
        {
            IsRunning = false;
            Destroy(gameObject);
            return;
        }

        if (Time.deltaTime <= 0f) return;

        PositionCloud();

        if (!released)
        {
            UpdateWindUp();
            return;
        }

        // El ataque sigue mientras el cúmulo esté bajando: termina cuando se
        // sale de la pantalla, no cuando se soltó.
        if (mass == null && lingerRemaining <= 0f)
        {
            IsRunning = false;
            Destroy(gameObject);
            return;
        }

        if (mass == null)
        {
            lingerRemaining -= Time.deltaTime;
            FadeCloudOut();
        }
    }

    /// <summary>La nube se planta arriba de la vista ACTUAL, centrada en la
    /// cámara. Como el resto de las nubes de las Grietas, se engancha a la
    /// cámara y no al mapa: el ataque llega a donde esté el jugador.</summary>
    private void PositionCloud()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null || cloudTransform == null) return;

        float halfHeight = cam.orthographicSize;
        Vector3 camPos = cam.transform.position;

        Vector3 target = new Vector3(camPos.x, camPos.y + halfHeight - 1.6f, 0f);
        cloudTransform.position = Vector3.Lerp(cloudTransform.position, target, 1f - Mathf.Exp(-7f * Time.deltaTime));
    }

    /// <summary>La carga: aparece, se infla y tiembla cada vez más fuerte. El
    /// temblor creciente es el aviso — el jugador tiene que poder leer que
    /// algo grande está por caer y empezar a moverse ANTES de verlo.</summary>
    private void UpdateWindUp()
    {
        windUpRemaining -= Time.deltaTime;

        float progress = 1f - Mathf.Clamp01(windUpRemaining / Mathf.Max(0.01f, windUpDuration));

        if (cloudRenderer != null)
        {
            cloudRenderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01(progress * 2.5f));
        }

        if (cloudTransform != null)
        {
            float scale = cloudScale * Mathf.Lerp(0.4f, 1f, progress);
            float shake = Mathf.Lerp(0f, 0.12f, progress);

            cloudTransform.localScale = Vector3.one * scale;

            // ====================== EL TEMBLOR ES UN DESVIO, NO UN PASO ======================
            //
            // Era `position += aleatorio`, o sea que cada cuadro SUMABA un
            // paso al azar sobre el anterior. Eso no es temblar: es una
            // caminata aleatoria, y la nube se iba yendo sola. Lo tapaba el
            // `Lerp` de `PositionCloud`, que la traia de vuelta... mientras
            // hubiera `deltaTime`. Con el juego pausado el Lerp no corregia
            // nada y la suma seguia: la nube se iba de la pantalla.
            //
            // Guardando el desvio y restandolo antes de poner el nuevo, el
            // temblor oscila alrededor del lugar correcto y no acumula.
            cloudTransform.position -= shakeOffset;
            shakeOffset = (Vector3)(Random.insideUnitCircle * shake);
            cloudTransform.position += shakeOffset;
        }

        // ====================== Y LAS CHISPAS, POR TIEMPO ======================
        //
        // Era una tirada por CUADRO: a mas cuadros por segundo, mas
        // particulas, y con el juego pausado seguia soltandolas para
        // siempre. Multiplicando por `deltaTime` la cuenta pasa a ser
        // "tantas por segundo" y en pausa es cero.
        if (Random.value < progress * SparksPerSecond * Time.deltaTime)
        {
            ArrowFx.Burst(cloudTransform.position, 1, new Color(0.9f, 0.95f, 1f), 0.14f, 0.4f, 1.2f);
        }

        if (windUpRemaining <= 0f) Release();
    }

    private void Release()
    {
        released = true;

        Vector2 origin = cloudTransform != null ? (Vector2)cloudTransform.position : (Vector2)transform.position;

        float widthScale = Mathf.Lerp(1f, rangeMultiplier, tension01);
        mass = AvalancheMass.Create(origin, massWidthCells * widthScale, massHeightCells, massFallSpeed, chunkCount,
            leavesSnowTrail, trailSnowLifeRange);

        ArrowFx.Burst(origin, 26, new Color(0.92f, 0.96f, 1f), 0.2f, 0.5f, massWidthCells * widthScale * 0.5f);

        if (cam != null)
        {
            CameraFollow follow = cam.GetComponent<CameraFollow>();
            if (follow != null) follow.Shake(0.22f);
        }
    }

    private void FadeCloudOut()
    {
        if (cloudRenderer == null) return;

        float alpha = Mathf.Clamp01(lingerRemaining / Mathf.Max(0.01f, cloudLinger));
        cloudRenderer.color = new Color(1f, 1f, 1f, alpha);
    }

    private void OnDestroy()
    {
        if (mass != null) Destroy(mass.gameObject);
        IsRunning = false;
    }
}

/// <summary>
/// El cúmulo de nieve que baja por la pantalla. Se arma con varios bultos
/// sueltos (ver `StormSpriteFactory.SnowChunks`) acomodados al azar dentro de
/// un rectángulo: un cúmulo de 5 celdas hecho con un solo sprite estirado se
/// ve estirado, y hecho con bultos distintos girando se ve como nieve rodando.
///
/// La captura del jugador se resuelve con una comprobación de rectángulo
/// contra su posición, no con colliders ni triggers. Es más barato y, sobre
/// todo, más honesto: el jugador está atrapado exactamente mientras esté
/// adentro del cúmulo que ve en pantalla, y se libera en el cuadro en que sale
/// — sin márgenes raros ni quedarse enganchado del borde.
/// </summary>
public class AvalancheMass : MonoBehaviour
{
    private const int ChunkSortingOrder = 16;

    private float halfWidth;
    private float halfHeight;
    private float fallSpeed;
    private bool leavesSnowTrail;
    private Vector2 trailSnowLifeRange;

    private Transform player;
    private PlayerController playerController;
    private CameraFollow cameraFollow;
    private Camera cam;
    private Tilemap wallsTilemap;
    private Tilemap objectsTilemap;
    private Tilemap holesTilemap;

    private float trailTimer;
    private float caughtFxTimer;
    private bool wasCarrying;
    private float lifeRemaining = MaxLifetime;

    /// <summary>Tope duro de vida del cúmulo. NO es una red de seguridad
    /// cualquiera: sin esto el ataque no termina nunca en el peor caso.
    /// Mientras el cúmulo arrastra al jugador, los dos bajan a la MISMA
    /// velocidad, y la cámara sigue al jugador — así que el cúmulo se queda
    /// clavado en la misma posición relativa a la pantalla y `IsBelowView`
    /// jamás da true. Con el tope, además, el arrastre tiene una distancia
    /// máxima conocida, que es sano: la avalancha te saca de lugar, no te
    /// manda al otro extremo del mapa.</summary>
    private const float MaxLifetime = 7f;

    public static AvalancheMass Create(Vector2 origin, float widthCells, float heightCells, float fallSpeed,
        int chunkCount, bool leavesSnowTrail, Vector2 trailSnowLifeRange)
    {
        GameObject obj = new GameObject("CumuloDeNieve");
        obj.transform.position = new Vector3(origin.x, origin.y, 0f);

        AvalancheMass mass = obj.AddComponent<AvalancheMass>();
        mass.halfWidth = widthCells * 0.5f;
        mass.halfHeight = heightCells * 0.5f;
        mass.fallSpeed = fallSpeed;
        mass.leavesSnowTrail = leavesSnowTrail;
        mass.trailSnowLifeRange = trailSnowLifeRange;
        mass.BuildChunks(chunkCount);

        return mass;
    }

    private void BuildChunks(int chunkCount)
    {
        Sprite[] sprites = StormSpriteFactory.SnowChunks;

        for (int i = 0; i < chunkCount; i++)
        {
            GameObject chunk = new GameObject("Bulto");
            chunk.transform.SetParent(transform, false);

            // Repartidos dentro del rectángulo con un poco de desborde, para
            // que el borde del cúmulo quede irregular y no una pared recta.
            chunk.transform.localPosition = new Vector3(
                Random.Range(-halfWidth, halfWidth),
                Random.Range(-halfHeight, halfHeight),
                0f);
            chunk.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            float scale = Random.Range(0.9f, 1.7f);
            chunk.transform.localScale = Vector3.one * scale;

            SpriteRenderer renderer = chunk.AddComponent<SpriteRenderer>();
            renderer.sprite = sprites[Random.Range(0, sprites.Length)];
            renderer.sortingOrder = ChunkSortingOrder + Random.Range(0, 3);

            AvalancheChunk spin = chunk.AddComponent<AvalancheChunk>();
            spin.Setup(Random.Range(-90f, 90f));
        }
    }

    private void Awake()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerController = playerObj.GetComponent<PlayerController>();
        }

        cam = Camera.main;
        if (cam != null) cameraFollow = cam.GetComponent<CameraFollow>();

        wallsTilemap = FindTilemap("Tilemap");
        objectsTilemap = FindTilemap("Objects");
        holesTilemap = FindTilemap("Tilemap - Holes");

        SnowField.SetReferenceGrid(wallsTilemap);
    }

    private static Tilemap FindTilemap(string objectName)
    {
        GameObject obj = GameObject.Find(objectName);
        return obj != null ? obj.GetComponent<Tilemap>() : null;
    }

    private void Update()
    {
        Vector3 position = transform.position;
        position.y -= fallSpeed * Time.deltaTime;
        transform.position = position;

        UpdateCapture();
        UpdateSnowTrail();

        lifeRemaining -= Time.deltaTime;
        if (lifeRemaining <= 0f || IsBelowView()) Destroy(gameObject);
    }

    /// <summary>¿El jugador está adentro del cúmulo? Si sí, lo arrastra a la
    /// misma velocidad a la que baja. `ApplyCarry` se refresca todos los
    /// cuadros a propósito: en el cuadro en que el jugador sale del
    /// rectángulo deja de llamarse y el arrastre se vence solo (ver
    /// `PlayerController.ApplyCarry`).</summary>
    private void UpdateCapture()
    {
        DragCentersInside();

        if (player == null || playerController == null) return;

        Vector2 offset = (Vector2)player.position - (Vector2)transform.position;
        bool caught = Mathf.Abs(offset.x) <= halfWidth && Mathf.Abs(offset.y) <= halfHeight;

        if (!caught)
        {
            wasCarrying = false;
            return;
        }

        playerController.ApplyCarry(Vector2.down * fallSpeed);

        // Queda anotado que fue LA AVALANCHA la que lo movio. De eso depende
        // todo el seguimiento de Trepar Paredes: ver `WallClimbProgress`.
        WallClimbProgress.NoteAvalancheContact();

        if (!wasCarrying)
        {
            wasCarrying = true;
            ArrowFx.Burst(player.position, 18, new Color(0.95f, 0.98f, 1f), 0.16f, 0.4f, 0.7f);
        }

        // Nieve volando alrededor y la cámara sacudida: el feedback de "te
        // está llevando". Sin esto, ser arrastrado se siente como un bug de
        // control en vez de como un ataque.
        caughtFxTimer -= Time.deltaTime;
        if (caughtFxTimer <= 0f)
        {
            caughtFxTimer = 0.06f;
            ArrowFx.Burst(player.position, 2, new Color(0.9f, 0.95f, 1f), 0.12f, 0.3f, 0.6f);

            // SIN SACUDON ACA. Esto corria cada 0.06 segundos mientras la
            // avalancha arrastra al jugador, o sea un temblor continuo de
            // varios segundos por algo que no le hace dano. Las chispas ya
            // cuentan que lo tiene agarrado, y el sacudon del impacto (ver
            // Release) ya conto que algo grande cayo.
        }
    }

    /// <summary>Los Centros de Energia que queden adentro del cumulo bajan
    /// con el, igual que el jugador.
    ///
    /// Pedido: "Centro de energia debe poder ser arrastrado tambien por la
    /// avalancha". Quien decide si de verdad se lo puede llevar es el propio
    /// Centro (ver `EnergyCenterEffects.DragByAvalanche`): levitando no, con
    /// el Lazo puesto a media fuerza, y recien golpeado por una daga tampoco.
    ///
    /// SE BUSCAN POR CUADRO Y NO UNA VEZ: en un piso puede haber mas de un
    /// Centro, uno puede despertarse en mitad del ataque (ver
    /// `DormantEnergyCenter`) y otro puede morirse. La busqueda cuesta porque
    /// son dos o tres objetos, no cientos.</summary>
    private void DragCentersInside()
    {
        EnergyCenterEffects[] centers = FindObjectsOfType<EnergyCenterEffects>();
        if (centers == null) return;

        foreach (EnergyCenterEffects center in centers)
        {
            if (center == null) continue;

            Vector2 offset = (Vector2)center.transform.position - (Vector2)transform.position;
            if (Mathf.Abs(offset.x) > halfWidth || Mathf.Abs(offset.y) > halfHeight) continue;

            if (!center.DragByAvalanche(Vector2.down * fallSpeed)) continue;

            centerFxTimer -= Time.deltaTime;
            if (centerFxTimer <= 0f)
            {
                centerFxTimer = 0.08f;
                ArrowFx.Burst(center.transform.position, 3,
                    new Color(0.9f, 0.95f, 1f), 0.12f, 0.3f, 0.5f);
            }
        }
    }

    private float centerFxTimer;

    /// <summary>Va dejando nieve por donde pasa, reusando los mismos parches
    /// de la Tormenta de Nieve. Solo el ancho del cúmulo, y con vida más corta
    /// que una tormenta entera: es el rastro de algo que pasó, no una nevada.</summary>
    private void UpdateSnowTrail()
    {
        if (!leavesSnowTrail || wallsTilemap == null) return;

        trailTimer -= Time.deltaTime;
        if (trailTimer > 0f) return;

        trailTimer = 0.1f;

        for (int i = 0; i < 3; i++)
        {
            Vector2 point = (Vector2)transform.position + new Vector2(
                Random.Range(-halfWidth, halfWidth),
                Random.Range(-halfHeight, 0f));

            Vector3Int cell = wallsTilemap.WorldToCell(point);

            if (HasTile(wallsTilemap, cell) || HasTile(objectsTilemap, cell) || HasTile(holesTilemap, cell)) continue;

            // Y la roca, que no es un tile sino un sprite con collider (ver
            // el mismo chequeo en `SnowstormAttack.PlaceSnowAt`): sin esto el
            // rastro de la avalancha pasaba por debajo de las rocas.
            if (DynamicObstacles.IsBlocked(new Vector2Int(cell.x, cell.y))) continue;

            Vector3 center = wallsTilemap.GetCellCenterWorld(cell);
            if (!SnowField.IsFree(center)) continue;

            float life = Random.Range(trailSnowLifeRange.x, trailSnowLifeRange.y);
            SnowPatch.Create(center, life, Random.Range(1.2f, 2.6f), SnowstormAttack.PatchSortingOrder);
        }
    }

    private static bool HasTile(Tilemap map, Vector3Int cell)
    {
        return map != null && map.GetTile(cell) != null;
    }

    private bool IsBelowView()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return transform.position.y < -500f;

        float bottom = cam.transform.position.y - cam.orthographicSize;
        return transform.position.y + halfHeight < bottom - 1.5f;
    }
}

/// <summary>
/// Un bulto del cúmulo girando sobre sí mismo. Vive al lado de quien lo usa
/// por el mismo criterio que `CageDebris`: no tiene sentido en ningún otro
/// lado.
/// </summary>
public class AvalancheChunk : MonoBehaviour
{
    private float spin;

    public void Setup(float spinSpeed)
    {
        spin = spinSpeed;
    }

    private void Update()
    {
        transform.Rotate(0f, 0f, spin * Time.deltaTime);
    }
}
