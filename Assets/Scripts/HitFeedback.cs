using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Health))]
public class HitFeedback : MonoBehaviour
{
    [SerializeField] private Color flashColor = new Color(1f, 0.35f, 0.35f);
    [SerializeField] private Color poisonFlashColor = new Color(0.35f, 1f, 0.35f);
    [SerializeField, Range(0f, 1f)] private float flashBlend = 0.6f;
    [SerializeField] private float flashDuration = 0.15f;
    [SerializeField] private float knockbackForce = 7f;
    [SerializeField] private float knockbackDuration = 0.18f;

    [Header("Screen shake")]
    [SerializeField] private bool shakeScreen = true;
    [SerializeField] private float shakeMagnitude = 0.12f;

    [Header("Numero de daño flotante")]
    [SerializeField] private DamageNumber damageNumberPrefab;
    [SerializeField] private Vector3 damageNumberSpawnOffset = new Vector3(0f, 0.3f, 0f);

    [Header("Congelamiento (Ventisca Helada) — tinte que se profundiza a medida que se congela")]
    [SerializeField] private Color frozenColor = new Color(0.6f, 0.85f, 1f);

    private SpriteRenderer spriteRenderer;
    private Health health;

    /// <summary>Si este objeto merece sacudir la camara cuando lo golpean. Se
    /// resuelve una sola vez: el tag no cambia en toda la vida del objeto.</summary>
    private bool shakeIsWarranted;
    private IKnockbackable knockbackTarget;

    /// <summary>Magnitud y duración del retroceso normal. Los efectos que
    /// devuelven al jugador desde un peligro pueden reutilizar estos valores
    /// sin duplicar una configuración distinta.</summary>
    public float KnockbackForce => knockbackForce;
    public float KnockbackDuration => knockbackDuration;
    private CameraFollow cameraFollow;

    private Color originalColor;
    private float flashTimer;
    private float purchaseFlashTimer;
    private static readonly Color PurchaseGold = new Color(1f, 0.78f, 0.23f);
    private float freezeAmount;
    private bool fireContact;

    /// <summary>El Prefab del número flotante, encontrado UNA vez y
    /// compartido. Ver `FindSharedDamageNumberPrefab`.</summary>
    private static DamageNumber sharedDamageNumberPrefab;

    /// <summary>Devuelve el Prefab del número de daño que ya tenga asignado
    /// cualquier HitFeedback vivo de la escena (las Cajas, el Centro de
    /// Energía, los enemigos — todos lo traen puesto desde su Prefab).
    ///
    /// Existe para los objetos que se arman POR CÓDIGO y por lo tanto no
    /// pueden tener nada arrastrado en el Inspector (ver `TrappedCat`, que
    /// crea la jaula entera en runtime). Sin esto, un objeto creado así
    /// recibía daño sin mostrar nunca el "-N" flotante, que es justo la
    /// única señal que tiene el jugador de cuánto le está pegando.
    ///
    /// El resultado se cachea en un estático y eso es seguro: lo que se
    /// guarda es una referencia al ASSET del Prefab, no a un objeto de la
    /// escena, así que sobrevive intacta a recargar el nivel.</summary>
    /// <summary>El verde de "te curaron". Un solo valor para todo el juego.
    ///
    /// Vivia adentro de `LightningBoltFx`, que es donde nacio: la Flecha de
    /// Rayo cura al Centro en vez de lastimarlo. Cuando aparecio el segundo
    /// caso —los Orbes Orbitales curando a la Coneja— copiar el color habria
    /// sido tener dos verdes que el dia de maniana se separan.</summary>
    public static readonly Color HealInk = new Color(0.45f, 1f, 0.6f);

    /// <summary>"+N HP" en verde, encima de ese punto.
    ///
    /// Es EL MISMO cartel que sale cuando la Flecha de Rayo carga al Centro,
    /// y eso es a proposito: las dos cosas son lo mismo desde la silla del
    /// jugador —algo tuyo recibio vida en vez de danio— y tienen que leerse
    /// igual sin que haga falta aprender dos lenguajes.</summary>
    public static void ShowHealPopup(Vector2 point, int restored)
    {
        if (restored <= 0) return;

        DamageNumber prefab = FindSharedDamageNumberPrefab();
        if (prefab == null) return;

        DamageNumber popup = Object.Instantiate(prefab,
            (Vector3)point + Vector3.up * 0.4f, Quaternion.identity);

        popup.Setup("+" + restored + " HP", HealInk, scaleOverride: 1f);
    }

    public static DamageNumber FindSharedDamageNumberPrefab()
    {
        if (sharedDamageNumberPrefab != null) return sharedDamageNumberPrefab;

        HitFeedback[] all = FindObjectsOfType<HitFeedback>();
        foreach (HitFeedback feedback in all)
        {
            if (feedback != null && feedback.damageNumberPrefab != null)
            {
                sharedDamageNumberPrefab = feedback.damageNumberPrefab;
                break;
            }
        }

        return sharedDamageNumberPrefab;
    }

    /// <summary>Le pasa el Prefab del número flotante a un HitFeedback que se
    /// agregó por código. No pisa nada si viene null, para que llamarla sin
    /// haber encontrado Prefab no rompa el que ya pudiera tener.</summary>
    public void Setup(DamageNumber prefab)
    {
        if (prefab != null) damageNumberPrefab = prefab;
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        health = GetComponent<Health>();
        knockbackTarget = GetComponent<IKnockbackable>();

        // El jugador y los Centros, y nadie mas. Ver donde se usa.
        shakeIsWarranted = CompareTag("Player") || CompareTag("EnergyCenter");


        originalColor = spriteRenderer.color;

        if (Camera.main != null)
        {
            cameraFollow = Camera.main.GetComponent<CameraFollow>();
        }

        health.OnDamaged.AddListener(HandleDamaged);
    }

    private void HandleDamaged(int amount, Vector2 sourcePosition)
    {
        flashTimer = flashDuration;

        // El veneno pinta verde en vez del flash rojo normal, para distinguirse
        // a simple vista de un golpe común.
        Color targetFlash = health.LastDamageSourceName == PoisonEffect.SourceName ? poisonFlashColor : flashColor;
        spriteRenderer.color = Color.Lerp(originalColor, targetFlash, flashBlend);

        Vector2 direction = (Vector2)transform.position - sourcePosition;
        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = Random.insideUnitCircle.normalized;
        }
        else
        {
            direction.Normalize();
        }

        Vector2 knockback = direction * knockbackForce;

        if (knockbackTarget != null) knockbackTarget.ApplyKnockback(knockback, knockbackDuration);

        // SOLO TIEMBLA SI LE PEGARON AL JUGADOR O A UN CENTRO.
        //
        // El campo shakeScreen viene en true en todos los prefabs, y
        // HitFeedback lo lleva TODO lo que tiene vida: cada goblin, cada caja,
        // cada barricada, cada cofre. O sea que la pantalla temblaba en cada
        // flechazo acertado — en una pelea normal, decenas de veces seguidas, y
        // por cosas que le estaban pasando al enemigo y no al jugador.
        //
        // Un sacudon de camara dice "esto te pasa A VOS". Usado para todo deja
        // de decir nada y se vuelve ruido: el jugador siente que la pantalla
        // tiembla y no sabe por que, que fue exactamente el reporte.
        if (shakeScreen && shakeIsWarranted && cameraFollow != null)
        {
            cameraFollow.Shake(shakeMagnitude);
        }

        // EL GOLPE GENERAL SUENA. Va acá porque éste es el sitio común por el
        // que pasa lo que recibe daño. Las flechas omiten este sonido desde
        // Health.TakeDamage y reproducen su clip propio en `Arrow.ApplyHit`.
        //
        // La FUERZA sale del daño contra la vida máxima del que lo recibió, que
        // es la misma proporción que ya decide si la pantalla tiembla: un
        // rasguño suena a rasguño y un mazazo suena a mazazo, sin tener que
        // sintetizar dos clips.
        float strength = health.MaxHealth > 0
            ? Mathf.Clamp01(0.45f + amount / (float)health.MaxHealth)
            : 1f;

        if (health.LastDamageShouldPlaySound) HitSound.Play(strength, gameObject);

        if (damageNumberPrefab != null)
        {
            DamageNumber number = Instantiate(damageNumberPrefab, transform.position + damageNumberSpawnOffset, Quaternion.identity);
            number.Setup(amount, health.LastHitWasCrit);
        }

        // Chispazo dorado extra en el impacto para que un crítico se note
        // incluso sin mirar el número flotante.
        if (health.LastHitWasCrit)
        {
            ArrowFx.Burst(transform.position, 10, new Color(0.95f, 0.15f, 0.1f), 0.12f, 0.3f, 0.25f);
        }
    }

    /// <summary>Llamado desde afuera (GoblinAI) cada frame mientras está bajo
    /// el efecto de la Ventisca Helada — 0 = normal, 1 = completamente
    /// congelado. El tinte azul/blanco es el color "de descanso" del sprite;
    /// un flash de golpe normal lo sigue tapando un instante como siempre.</summary>
    /// <summary>Cambia el color "de base" del sprite — del que salen el
    /// color de descanso, el tinte de congelado y el destello al recibir
    /// daño. Lo usa la Ronda de Asalto para dejar a los enemigos rojos sin
    /// romper ninguno de esos otros efectos: si en vez de esto se pisara
    /// `spriteRenderer.color` directo, el primer golpe o el primer tic de
    /// congelamiento lo devolvería al color original y el tinte se
    /// perdería.</summary>
    public void SetBaseColor(Color color)
    {
        originalColor = color;
        if (spriteRenderer != null) spriteRenderer.color = GetRestingColor();
    }

    /// <summary>El color "de base" actual (ver SetBaseColor) — para que una
    /// habilidad que tiñe temporalmente (ej. GoblinChargeAttack, rojo
    /// mientras embiste) pueda guardarlo ANTES de pisarlo y devolverlo tal
    /// cual al terminar, en vez de asumir blanco a mano.</summary>
    public Color BaseColor => originalColor;

    public void SetFreezeAmount(float amount)
    {
        freezeAmount = Mathf.Clamp01(amount);
    }

    /// <summary>Aplica un tinte cálido mientras el jugador toca fuego normal,
    /// compuesto con los tintes de base/congelamiento y sin pisar el flash.</summary>
    public void SetFireContact(bool active)
    {
        fireContact = active;
        if (spriteRenderer != null && flashTimer <= 0f && purchaseFlashTimer <= 0f)
            spriteRenderer.color = GetRestingColor();
    }

    private Color GetRestingColor()
    {
        Color resting = freezeAmount > 0f
            ? Color.Lerp(originalColor, frozenColor, freezeAmount)
            : originalColor;
        return fireContact
            ? Color.Lerp(resting, new Color(1f, 0.28f, 0.12f, resting.a), 0.45f)
            : resting;
    }

    /// <summary>El destello dorado de cada moneda que llega de la tienda
    /// rapida.
    ///
    /// ====================== LA SILUETA PRIMERO, EL TEÑIDO DESPUES ======================
    ///
    /// Teñir fue lo primero que hubo y resulto "casi no se nota": el color de
    /// un `SpriteRenderer` multiplica la textura, y sobre el morado del mago
    /// el dorado da morado sucio (ver `PurchaseGoldOverlay`). Asi que primero
    /// se intenta la silueta dorada encima, que si lo tapa entero.
    ///
    /// El teñido se queda igual, de reserva: si faltara el shader, un dorado
    /// flojo es mejor que ninguna señal de que la moneda llego.</summary>
    internal void PlayPurchaseFlash()
    {
        if (PurchaseGoldOverlay.Pulse(gameObject)) return;

        purchaseFlashTimer = PurchaseGoldOverlay.PulseSeconds;
        if (flashTimer <= 0f) PaintPurchaseFlash();
    }

    internal void ClearPurchaseFlash()
    {
        // La silueta se apaga aunque el teñido ni haya corrido: el que esta
        // puesto es uno u otro, y de aca no se sabe cual.
        PurchaseGoldOverlay.Stop(gameObject);

        if (purchaseFlashTimer <= 0f) return;
        purchaseFlashTimer = 0f;
        if (flashTimer <= 0f && spriteRenderer != null) spriteRenderer.color = GetRestingColor();
    }

    private void PaintPurchaseFlash()
    {
        if (spriteRenderer == null) return;
        Color resting = GetRestingColor();
        Color gold = PurchaseGold;
        gold.a = resting.a;
        float flicker = 0.43f + 0.38f * Mathf.Cos(Time.time * 58f);
        spriteRenderer.color = Color.Lerp(resting, gold, flicker);
    }

    private void Update()
    {
        bool wasGold = purchaseFlashTimer > 0f;
        bool hadDamageFlash = flashTimer > 0f;
        if (wasGold) purchaseFlashTimer -= Time.deltaTime;
        if (hadDamageFlash) flashTimer -= Time.deltaTime;
        if (flashTimer > 0f || spriteRenderer == null) return;

        if (purchaseFlashTimer > 0f)
            PaintPurchaseFlash();
        else if (hadDamageFlash || wasGold || freezeAmount > 0f)
            spriteRenderer.color = GetRestingColor();
    }
}
