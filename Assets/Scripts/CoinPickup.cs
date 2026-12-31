using UnityEngine;

/// <summary>
/// Una moneda de energia tirada en el piso.
///
/// FLOTA, y eso resuelve dos cosas de una. La primera es literal: estaba
/// dibujandose en el mismo orden que la nieve y durante una tormenta
/// desaparecia debajo de los parches (eso se arreglo para TODO el botin, ver
/// `PickupBase.LootSortingOrder`). La segunda es que una moneda quieta y pegada
/// al suelo se lee como parte del piso — como una mancha del tileset — y por
/// eso cuesta verla sobre fondo claro.
///
/// EL TRUCO ES EL DE SIEMPRE EN ESTE JUEGO: sube y baja un poquito, y una
/// sombra ovalada se queda CLAVADA en el piso mientras ella se mueve. La sombra
/// quieta es la mitad que importa — si acompañara el movimiento vertical
/// delataria que las dos cosas son el mismo objeto y se leeria como un dibujo
/// temblando, no como algo flotando. Es exactamente lo que hacen la Grieta y el
/// Centro de Energia (ver `SpawnPointObjective.UpdateFloat` y su
/// `shadowFloatResponse` en 0).
///
/// Cada moneda arranca con una FASE al azar: un cofre suelta seis de golpe, y
/// seis monedas subiendo y bajando al unisono se ven como un solo objeto de seis
/// pedazos.
/// </summary>
public class CoinPickup : PickupBase
{
    private static readonly System.Collections.Generic.List<CoinPickup> ActiveCoins =
        new System.Collections.Generic.List<CoinPickup>();

    [SerializeField] private int value = 1;

    /// <summary>Cuanta energia da. Lo necesita la mesa de los Dados para poder
    /// decir en pantalla que se esta apostando (ver `LuckyDiceStake`).</summary>
    public int Value => value;

    // ====================== EL ORO ENCADENADO DE MIDAS ======================
    //
    // Mientras una moneda esta sellada no se puede recoger ni atraer, pero
    // SIGUE SIENDO LA MISMA MONEDA: conserva su valor y su sitio, y al romper
    // el cristal vuelve a ser normal. La maldicion retrasa, no roba (ver
    // `MidasSealCurse`).
    //
    // La referencia va aca y no en una lista aparte porque la pregunta que
    // hay que contestar sesenta veces por segundo es "¿esta sellada ESTA?", y
    // un campo contesta sin buscar nada.
    private MidasSealCurse.GoldSeal seal;

    public bool IsSealed => seal != null;

    internal void Seal(MidasSealCurse.GoldSeal crystal)
    {
        seal = crystal;
    }

    internal void Unseal()
    {
        seal = null;
    }

    protected override bool Held => seal != null;
    [SerializeField] private TextMesh valueLabel;

    private bool consumedForPurchase;
    private bool collected;

    /// <summary>Valor total de las monedas que siguen disponibles en el piso.</summary>
    public static int GroundLootValue
    {
        get
        {
            int total = 0;
            for (int i = ActiveCoins.Count - 1; i >= 0; i--)
            {
                CoinPickup coin = ActiveCoins[i];
                if (coin == null)
                {
                    ActiveCoins.RemoveAt(i);
                    continue;
                }

                if (!coin.consumedForPurchase) total += Mathf.Max(0, coin.value);
            }

            return total;
        }
    }

    /// <summary>Devuelve la moneda de piso más cercana para que la coneja
    /// guíe al jugador durante la maldición del espejo roto. Usa el registro
    /// vivo de monedas y omite las que vuelan, cayeron en un hueco, ya se
    /// recogieron/gastaron o siguen ocultas bajo niebla oscura.</summary>
    public static bool TryFindNearestRabbitGuideCoin(Vector2 origin, out Vector2 position)
    {
        position = origin;
        float nearestDistance = float.MaxValue;
        CoinPickup nearest = null;

        for (int i = ActiveCoins.Count - 1; i >= 0; i--)
        {
            CoinPickup coin = ActiveCoins[i];
            if (coin == null)
            {
                ActiveCoins.RemoveAt(i);
                continue;
            }

            if (!coin.isActiveAndEnabled || coin.consumedForPurchase || coin.collected
                || coin.fallingIntoHole || coin.IsScattering || coin.UnderDarkFog
                || coin.value <= 0 || coin.GetComponent<EnergyBurstCoin>() != null)
                continue;

            float distance = ((Vector2)coin.transform.position - origin).sqrMagnitude;
            if (distance >= nearestDistance) continue;

            nearestDistance = distance;
            nearest = coin;
        }

        if (nearest == null) return false;
        position = nearest.transform.position;
        return true;
    }

    private void OnEnable()
    {
        if (!ActiveCoins.Contains(this)) ActiveCoins.Add(this);
    }

    private void OnDisable()
    {
        ActiveCoins.Remove(this);
    }

    /// <summary>Cobra exactamente el valor pedido usando pilas del piso; si
    /// solo hace falta una parte, el resto de la pila se queda disponible.</summary>
    public static bool TrySpendFromGround(int amount)
    {
        if (amount <= 0 || GroundLootValue < amount) return false;

        int remaining = amount;
        // Consumir una pila completa llama a Destroy y OnDisable puede quitar
        // esa moneda de ActiveCoins de inmediato. Recorrer hacia delante
        // saltaría entonces la moneda que se desplazó a su índice y podría
        // cobrar parcialmente para después devolver false. Hacia atrás, los
        // elementos pendientes conservan sus índices.
        for (int i = ActiveCoins.Count - 1; i >= 0 && remaining > 0; i--)
        {
            CoinPickup coin = ActiveCoins[i];
            if (coin == null || coin.consumedForPurchase) continue;

            remaining -= coin.ConsumeForPurchase(remaining);
        }

        return remaining == 0;
    }

    private int ConsumeForPurchase(int wanted)
    {
        int consumed = Mathf.Min(Mathf.Max(0, value), wanted);
        if (consumed <= 0) return 0;

        SpawnPurchaseFlyVisual();

        if (consumed == value)
        {
            consumedForPurchase = true;
            Destroy(gameObject);
        }
        else
        {
            value -= consumed;
            if (valueLabel != null) valueLabel.text = value > 1 ? $"x{value}" : "";
        }

        return consumed;
    }

    private void SpawnPurchaseFlyVisual()
    {
        if (spriteRenderer == null || spriteRenderer.sprite == null) return;

        GameObject visual = new GameObject("MonedaGastadaEnRonda");
        visual.transform.position = transform.position;
        visual.transform.localScale = transform.lossyScale;

        SpriteRenderer flyingSprite = visual.AddComponent<SpriteRenderer>();
        flyingSprite.sprite = spriteRenderer.sprite;
        flyingSprite.color = spriteRenderer.color;
        flyingSprite.sortingLayerID = spriteRenderer.sortingLayerID;
        flyingSprite.sortingOrder = spriteRenderer.sortingOrder + 1;

        visual.AddComponent<CoinPurchaseFlyVisual>().Initialize();
    }

    [Header("Flote — la ilusion de que esta apenas despegada del piso")]
    [Tooltip("Cuanto sube y baja, en unidades de MUNDO. Muy poco a proposito: la moneda tiene que verse apenas despegada del piso, no volando. El dibujo mide 0.37 de ancho, asi que 0.05 es alrededor de un septimo de su propio tamaño.")]
    [SerializeField] private float bobAmplitude = 0.05f;
    [Tooltip("Ciclos completos por segundo.")]
    [SerializeField] private float bobSpeed = 1.3f;

    [Header("Sombra en el piso — en LOCAL, o sea que la escala 0.5 del Prefab la achica a la mitad en el mundo")]
    [SerializeField] private float shadowWidth = 0.34f;
    [SerializeField] private float shadowHeight = 0.15f;
    [Tooltip("A que altura queda la sombra respecto del centro de la moneda, con la moneda en su punto mas bajo.")]
    [SerializeField] private float shadowYOffset = 0.3f;
    [SerializeField] private Color shadowColor = new Color(0f, 0f, 0f, 0.42f);
    [Tooltip("Cuanto se achica la sombra cuando la moneda esta en lo mas alto. Una sombra que no responde a la altura se lee como una mancha pintada en el piso.")]
    [SerializeField] [Range(0.5f, 1f)] private float shadowShrinkAtPeak = 0.84f;

    private Transform shadow;
    private SpriteRenderer shadowRenderer;
    private float bobPhase;
    private float bobApplied;
    private bool fallingIntoHole;
    private float voidFallTimer;
    private Vector3 voidFallStartScale;
    private Vector3 voidFallStartPosition;
    private int groundSortingOrder;

    private const float VoidFallDuration = 0.32f;
    private const int AirborneSortingOrder = 8;

    // ====================== YA NO HACE FALTA EL DESCARTE PROPIO ======================
    //
    protected override bool IsValidScatterLanding(Vector2 position)
    {
        return base.IsValidScatterLanding(position) && !IsAdditionalScatterLandingBlocked(position);
    }

    protected override bool IsAdditionalScatterLandingBlocked(Vector2 position)
    {
        Vector3 scale = transform.lossyScale;
        float halfWidth = Mathf.Abs(scale.x) * shadowWidth * 0.5f;
        float halfHeight = Mathf.Abs(scale.y) * shadowHeight * 0.5f;
        Vector2 ground = position + Vector2.down * (Mathf.Abs(scale.y) * shadowYOffset);
        if (Candelabra.OverlapsFoot(ground, halfWidth, halfHeight)) return true;

        var walls = GridPathfinder.SceneObstacles()[0];
        if (walls == null) return false;
        Vector2 bottom = ground + Vector2.down * (halfHeight + 0.06f);
        for (int side = -1; side <= 1; side++)
        {
            var cell = walls.WorldToCell(bottom + Vector2.right * (side * halfWidth));
            if (walls.HasTile(cell)) return true;
        }
        return false;
    }

    // Las monedas liberadas al morir cancelan la dispersión normal.
    internal void ClearBurstLanding()
    {
        Vector2 point = transform.position;
        if (!IsAdditionalScatterLandingBlocked(point)) return;
        for (int step = 1; step <= 7; step++)
        {
            for (int side = 0; side < 4; side++)
            {
                Vector2 direction = side == 0 ? Vector2.up : side == 1 ? Vector2.right :
                    side == 2 ? Vector2.left : Vector2.down;
                Vector2 candidate = point + direction * (0.08f * step);
                if (!LavaTerrain.IsLandable(candidate) || IsScatterLandingBlocked(candidate)
                    || IsAdditionalScatterLandingBlocked(candidate)) continue;
                transform.position = new Vector3(candidate.x, candidate.y, transform.position.z);
                return;
            }
        }
    }

    /// <summary>Cuanto vale una unidad de MUNDO expresada en el local de este
    /// objeto. Hace falta porque el flote se aplica en mundo (sobre
    /// `transform.position`, que es lo que mueven el desparramo y el iman) pero
    /// la compensacion de la sombra es local (es hija). Con la escala 0.5 del
    /// Prefab, subir 0.05 de mundo son 0.1 de local.</summary>
    private float worldToLocalY = 1f;

    [SerializeField] private SpriteRenderer spriteRenderer;

    protected override void Awake()
    {
        base.Awake();

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = SunCoinArt.Floating(0f, 0f);

            // Un escalon por encima del resto del botin (`LootSortingOrder`, que
            // ya la subio a 2 en el Awake de la base) para dejarle ese 2 a su
            // propia sombra: la sombra tiene que quedar por encima de la nieve
            // —si no, durante una tormenta desaparece justo cuando el fondo
            // blanco mas la necesita— y por debajo de la moneda.
            spriteRenderer.sortingOrder = PickupBase.LootSortingOrder + 1;
            groundSortingOrder = spriteRenderer.sortingOrder;
        }

        float scaleY = Mathf.Abs(transform.localScale.y);
        worldToLocalY = scaleY > 0.0001f ? 1f / scaleY : 1f;

        bobPhase = Random.value * Mathf.PI * 2f;

        // El importe acompaña al grabado, igual que el cristal de Midas.
        if (valueLabel != null && valueLabel.transform.parent == transform)
        {
            Vector3 label = valueLabel.transform.localPosition;
            label.y = Mathf.Max(label.y, 0.85f + SunCoinArt.Lift);
            valueLabel.transform.localPosition = label;
        }

        BuildShadow();
        groundSortingOrder = spriteRenderer != null
            ? spriteRenderer.sortingOrder
            : PickupBase.LootSortingOrder + 1;
    }

    private void BuildShadow()
    {
        GameObject obj = new GameObject("Sombra");
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = new Vector3(0f, -shadowYOffset, 0f);
        obj.transform.localScale = new Vector3(shadowWidth, shadowHeight, 1f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = GetGroundShadowSprite();
        renderer.color = shadowColor;
        renderer.sortingOrder = PickupBase.LootSortingOrder;

        shadow = obj.transform;
        shadowRenderer = renderer;
    }

    /// <summary>El mismo disco blanco solido y pixeleado que usan los goblins, la
    /// Grieta y el Centro de Energia — duplicado aca a proposito, igual que en
    /// esos tres (ver el comentario de `GoblinAI.GetGroundShadowSprite`): sin
    /// degradado ni antialiasing, textura chica y `FilterMode.Point`, para que el
    /// borde salga en escalones y se lea pixeleado en vez de como una mancha
    /// difusa. Se tiñe al asignarlo y la escala no uniforme del objeto lo achata
    /// a ovalo.</summary>
    private static Sprite groundShadowSprite;

    private static Sprite GetGroundShadowSprite()
    {
        if (groundShadowSprite != null) return groundShadowSprite;

        const int size = 16;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float maxRadius = size / 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                tex.SetPixel(x, y, dist <= maxRadius ? Color.white : new Color(1f, 1f, 1f, 0f));
            }
        }

        tex.filterMode = FilterMode.Point;
        tex.Apply();

        groundShadowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return groundShadowSprite;
    }

    /// <summary>El flote se SACA antes de que corra la logica de la base y se
    /// vuelve a poner despues.
    ///
    /// Es la unica forma de que no se pelee con nada. El desparramo y el iman de
    /// `PickupBase` trabajan sobre `transform.position`: el iman lo mueve en
    /// pasos relativos y mide la distancia al jugador, el desparramo lo escribe
    /// entero. Si el flote quedara sumado mientras ellos corren, se iria
    /// acumulando cuadro a cuadro (la moneda saldria volando hacia arriba) y la
    /// distancia de recogida estaria siempre un poquito mal.
    ///
    /// Asi, la base siempre ve la posicion REAL en el piso y el flote es
    /// puramente visual, como corresponde.</summary>
    protected override void Update()
    {
        if (consumedForPurchase) return;

        if (bobApplied != 0f)
        {
            transform.position -= new Vector3(0f, bobApplied, 0f);
            bobApplied = 0f;
        }

        if (fallingIntoHole)
        {
            UpdateVoidFall();
            return;
        }

        Vector2 groundBeforeUpdate = GroundPlanarPosition;
        Vector2 holePosition;
        if (TryFindHoleAlongSegment(groundBeforeUpdate, groundBeforeUpdate, out holePosition))
        {
            transform.position = holePosition;
            BeginVoidFall();
            UpdateVoidFall();
            return;
        }

        base.Update();

        if (consumedForPurchase || !gameObject.activeInHierarchy) return;

        Vector2 groundAfterUpdate = GroundPlanarPosition;
        if (TryFindHoleAlongSegment(groundBeforeUpdate, groundAfterUpdate, out holePosition))
        {
            transform.position = holePosition;
            BeginVoidFall();
            UpdateVoidFall();
            return;
        }

        if (collected) return;

        bool airborne = IsScattering || GetComponent<EnergyBurstCoin>() != null;
        SetAirborneDepth(airborne);

        // De 0 (apoyada) a 1 (en lo mas alto). `Time.time` y no
        // `unscaledTime`: con el juego en pausa la moneda se queda quieta, como
        // todo lo demas.
        float t = 0.5f + 0.5f * Mathf.Sin(bobPhase + Time.time * bobSpeed * Mathf.PI * 2f);
        float bob = bobAmplitude * t;
        if (spriteRenderer != null)
        {
            Sprite sun = SunCoinArt.Floating(Time.time, bobPhase);
            if (spriteRenderer.sprite != sun) spriteRenderer.sprite = sun;
        }

        transform.position += new Vector3(0f, bob, 0f);
        bobApplied = bob;

        if (shadow == null) return;

        // La sombra se queda en el piso: a la altura local le resto lo que la
        // moneda subio (pasado a local, ver `worldToLocalY`), asi su posicion en
        // el mundo no se mueve ni un pixel.
        shadow.localPosition = new Vector3(0f, -(shadowYOffset + bob * worldToLocalY), 0f);

        float shrink = Mathf.Lerp(1f, shadowShrinkAtPeak, t);
        shadow.localScale = new Vector3(shadowWidth * shrink, shadowHeight * shrink, 1f);
    }

    private bool TryFindHoleAlongSegment(Vector2 from, Vector2 to, out Vector2 holePosition)
    {
        holePosition = to;
        // El estallido de muerte lleva su propia física y verifica el trayecto
        // en EnergyBurstCoin.Step; no debe competir con la caída normal.
        if (GetComponent<EnergyBurstCoin>() != null) return false;

        float distance = Vector2.Distance(from, to);
        int steps = Mathf.Max(1, Mathf.CeilToInt(distance / 0.15f));
        for (int i = 0; i <= steps; i++)
        {
            Vector2 sample = Vector2.Lerp(from, to, i / (float)steps);
            if (!LavaTerrain.IsHole(sample)) continue;
            holePosition = sample;
            return true;
        }

        return false;
    }

    private void BeginVoidFall()
    {
        if (fallingIntoHole || collected || consumedForPurchase) return;
        CancelScatter();
        fallingIntoHole = true;
        voidFallTimer = 0f;
        voidFallStartScale = transform.localScale;
        voidFallStartPosition = transform.position;

        Collider2D collider = GetComponent<Collider2D>();
        if (collider != null) collider.enabled = false;
        if (shadowRenderer != null) shadowRenderer.enabled = false;
        if (valueLabel != null) valueLabel.gameObject.SetActive(false);
    }

    /// <summary>La caida al hueco, EN TIEMPO SIN ESCALAR.
    ///
    /// EL BUG: "dejo monedas y flechas muy pequenias en el suelo sin poderlas
    /// agarrar".
    ///
    /// `BeginVoidFall` apaga el collider y empieza a encoger la moneda hacia
    /// cero. Con `Time.deltaTime`, una pausa a mitad de esa animacion —morir,
    /// la ruleta, la tienda— congelaba el reloj y la moneda se quedaba para
    /// siempre: diminuta, sin collider y sin destruirse. Un fantasma en el
    /// piso que no se puede levantar.
    ///
    /// EL RESULTADO YA ESTA DECIDIDO cuando esto empieza: la moneda se cayo
    /// al hueco y se va a perder. Lo que queda es dibujo, y el dibujo no
    /// tiene por que esperar a que el mundo corra. Es el mismo criterio que
    /// usa el rayo del Centro con el libro abierto.</summary>
    private void UpdateVoidFall()
    {
        voidFallTimer += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(voidFallTimer / VoidFallDuration);
        float eased = t * t;
        transform.position = voidFallStartPosition + Vector3.down * (0.42f * eased);
        transform.localScale = Vector3.Lerp(voidFallStartScale, Vector3.zero, eased);

        if (spriteRenderer != null)
        {
            Color color = spriteRenderer.color;
            color.a = 1f - t;
            spriteRenderer.color = color;
        }

        if (t >= 1f) Destroy(gameObject);
    }

    /// <summary>El loot en vuelo sube sobre los personajes; al aterrizar
    /// vuelve a su profundidad normal de piso.</summary>
    public void SetAirborneDepth(bool airborne)
    {
        if (spriteRenderer != null)
            spriteRenderer.sortingOrder = airborne
                ? AirborneSortingOrder
                : groundSortingOrder;
    }

    public void Setup(int coinValue)
    {
        value = coinValue;

        // El tag "xN" solo tiene sentido cuando la moneda representa un grupo
        // (ver CoinStacker) — una moneda suelta de valor 1 no necesita etiqueta.
        if (valueLabel != null)
        {
            valueLabel.text = value > 1 ? $"x{value}" : "";
        }
    }

    protected override void Collect()
    {
        collected = true;

        // ====================== UNA DE CADA TRES SE LA LLEVA LA DEUDA ======================
        //
        // Si hay un prestamo abierto con el Gato (ver `MirrorDebt`), cada
        // tercera moneda no entra al bolsillo: sale volando al contador de la
        // deuda y la paga.
        //
        // Se pregunta por moneda y no se descuenta un tercio del total al
        // final del nivel a proposito: el jugador tiene que VER irse la
        // moneda. Un descuento silencioso al cerrar se lee como que el juego
        // le robo, aunque el numero sea el mismo.
        if (MirrorDebt.ClaimCoin())
        {
            MirrorDebtHud.SendCoin(transform.position);
            return;
        }

        Currency.Add(value);
    }
}

/// <summary>Animación de las monedas pagadas. Usa tiempo real para que siga
/// viéndose con el menú de reintento abierto.</summary>
public class CoinPurchaseFlyVisual : MonoBehaviour
{
    private const float Duration = 0.42f;
    private const float Rise = 0.8f;

    private SpriteRenderer spriteRenderer;
    private Vector3 startPosition;
    private Vector3 startScale;
    private Color startColor;
    private float elapsed;

    public void Initialize()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        startPosition = transform.position;
        startScale = transform.localScale;
        if (spriteRenderer != null) startColor = spriteRenderer.color;
    }

    private void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(elapsed / Duration);
        transform.position = startPosition + Vector3.up * (Rise * t);
        transform.localScale = startScale * Mathf.Lerp(1f, 0.65f, t);

        if (spriteRenderer != null)
        {
            Color color = startColor;
            color.a *= 1f - t;
            spriteRenderer.color = color;
        }

        if (t >= 1f) Destroy(gameObject);
    }
}
