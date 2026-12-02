using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Base compartida entre BreakableCrate (cajas, sueltan el combo normal de
/// loot y desaparecen del todo al romperse) y Bookshelf (estantes, sueltan
/// solo habilidades y se quedan ahí para siempre con un sprite "roto") —
/// objetos del mapa con vida propia (`Health` en este mismo GameObject). El
/// feedback de "me están pegando" (flash + número flotante "-N" + shake) y
/// la barra de vida de arriba no viven acá — se reusan tal cual los
/// componentes que ya usan los goblins (`HitFeedback` y `WorldHealthBar`),
/// solo hay que agregarlos en el Editor.
///
/// Cada subclase decide QUÉ suelta al romperse (DropLoot), qué sprite de
/// relleno usar si no le asignaron ninguno (GetFallbackSprite), cómo se ve
/// mientras está sano (InitializeVisual — por defecto el primer elemento de
/// Damage State Sprites, o el de relleno) y qué pasa una vez roto (OnBroken/
/// HandleAlreadyBroken — por defecto desaparece del todo) — todo lo demás
/// (vida, partículas al romperse, recordar para siempre que ya se rompió)
/// vive acá una sola vez.
/// </summary>
[RequireComponent(typeof(Health))]
[RequireComponent(typeof(Collider2D))]
public abstract class BreakableLootObjectBase : LootDropperBase
{
    [Header("Visual — sprite según cuánta vida le queda (Element 0 = sano, el último = a punto de romperse). No todas las subclases lo usan — ver InitializeVisual de cada una.")]
    [SerializeField] protected SpriteRenderer spriteRenderer;
    [SerializeField] protected Sprite[] damageStateSprites;
    [SerializeField] protected float destroyDelayAfterBreak = 0.5f;

    [Header("Partículas al romperse")]
    [SerializeField] protected Color breakParticleColor = new Color(0.6f, 0.45f, 0.3f);
    [SerializeField] protected int breakParticleCount = 14;
    [SerializeField] protected float breakParticleSize = 0.14f;
    [SerializeField] protected float breakParticleLifetime = 0.3f;

    [Header("Identidad (para recordar si ESTE objeto ya se rompió, incluso presionando R)")]
    [Tooltip("Dejalo vacío para usar el nombre del GameObject como ID. Si hay más de uno en la escena, cada uno necesita un ID distinto acá — si no, van a compartir el mismo estado de \"roto\" por error.")]
    [FormerlySerializedAs("crateId")]
    [SerializeField] protected string objectId = "";

    /// <summary>Usado por `ProceduralLevelGenerator` para identificar cajas
    /// puntuales por su ID a mano (ej. "la caja con Object Id 0 va siempre
    /// en la room del jugador").</summary>
    public string ObjectId => objectId;

    [Tooltip("Tildalo en el Prefab que uses para instanciar copias EN VIVO por código (ej. cajas que sueltan los goblins al morir, ver GoblinAI) — todas esas copias comparten el mismo nombre de clon (\"...(Clone)\"), así que si no se saltea la memoria de \"ya se rompió\" (CrateProgress), la primera que se rompa marcaría ESE nombre como roto para siempre y todas las copias futuras (de cualquier goblin) nacerían ya invisibles. Dejalo destildado en los objetos puestos a mano en el nivel — esos SÍ deben recordar que se rompieron, incluso después de la tecla R.")]
    [SerializeField] protected bool isEphemeralRuntimeDrop = false;

    protected Health health;

    protected override void Awake()
    {
        base.Awake();

        health = GetComponent<Health>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        InitializeVisual();

        if (string.IsNullOrEmpty(objectId)) objectId = gameObject.name;

        // EL PISO VA ADENTRO DEL ID, y va acá: antes de la primera consulta a
        // `CrateProgress`, porque esa consulta es la que decide si el objeto
        // nace roto. Sin esto, las tres Grietas de la escena —que se llaman
        // "SpawnPoint1/2/3" en TODOS los pisos— comparten una sola anotación
        // de "ya está rota": romper la del piso 1 hacía que la del piso 2
        // naciera rota, sin jefe y sin llave, y si su candado estaba cerrado
        // la partida quedaba trabada. Ver `LevelScopedId`.
        objectId = LevelScopedId.For(objectId);

        if (!isEphemeralRuntimeDrop && CrateProgress.IsBroken(objectId))
        {
            // Ya se rompió antes en esta partida — no se puede volver a
            // romper hasta "Empezar de Nuevo".
            HandleAlreadyBroken();
            return;
        }

        health.OnHealthChanged.AddListener(UpdateDamageSprite);
        health.OnDied.AddListener(HandleBroken);

        EnsureHealthNumberDisplay();
    }

    /// <summary>Número flotante "actual/máxima" sobre este objeto (ver
    /// HealthNumberDisplay) — por defecto aparece apenas el jugador se
    /// acerca (Cajas/Estantes no avisan de otra forma que se pueden
    /// romper, y de paso deja comparar cuáles tienen más vida que otras).
    /// SpawnPointObjective lo pisa para mostrarlo al recibir daño en vez de
    /// por cercanía (la Grieta ya muestra su barra todo el tiempo).</summary>
    protected virtual void EnsureHealthNumberDisplay()
    {
        HealthNumberDisplay display = gameObject.AddComponent<HealthNumberDisplay>();
        // Más grande y más arriba que el primer intento — chocaba con la
        // barra de vida que cada Caja/Estante ya trae puesta a mano en el
        // Editor (WorldHealthBar, a una altura distinta por Prefab).
        display.Setup(HealthNumberTrigger.Proximity, 2.4f, 0f,
            new Vector3(0f, 0.85f, 0f), 0.095f, 28, Color.white);
    }

    /// <summary>Sprite inicial, mientras está sano — por defecto el primer
    /// elemento de Damage State Sprites, o el de relleno si no hay nada
    /// asignado. Bookshelf lo pisa para usar su propio "Default Sprite" en
    /// vez de un array de estados.</summary>
    protected virtual void InitializeVisual()
    {
        if (spriteRenderer != null && damageStateSprites != null && damageStateSprites.Length > 0)
        {
            spriteRenderer.sprite = damageStateSprites[0];
        }
        else if (spriteRenderer != null && spriteRenderer.sprite == null)
        {
            spriteRenderer.sprite = GetFallbackSprite();
        }
    }

    /// <summary>Elige el sprite según qué fracción de vida le queda —
    /// Element 0 (sano) a Element Length-1 (a punto de romperse), repartido
    /// en partes iguales. No hace nada si el array está vacío ni si
    /// currentHealth ya es 0 (para eso está HandleBroken). Bookshelf la pisa
    /// como no-op: no tiene pasos intermedios, se ve igual (estantería +
    /// libros encima) hasta el último golpe, así que un `Damage State
    /// Sprites` viejo que haya quedado cargado por accidente (ej. copiado de
    /// una Caja al armar el Prefab) no debe poder cambiarle el sprite antes
    /// de tiempo.</summary>
    protected virtual void UpdateDamageSprite(int currentHealth, int maxHealth)
    {
        if (spriteRenderer == null || damageStateSprites == null || damageStateSprites.Length == 0) return;
        if (currentHealth <= 0) return;

        float fractionLost = maxHealth > 0 ? 1f - (float)currentHealth / maxHealth : 0f;
        int index = Mathf.Clamp(Mathf.FloorToInt(fractionLost * damageStateSprites.Length), 0, damageStateSprites.Length - 1);
        spriteRenderer.sprite = damageStateSprites[index];
    }

    private void HandleBroken()
    {
        if (!isEphemeralRuntimeDrop) CrateProgress.SetBroken(objectId);

        ArrowFx.Burst(transform.position, breakParticleCount, breakParticleColor, breakParticleSize, breakParticleLifetime, 0.25f);

        DropLoot();

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        OnBroken();
    }

    /// <summary>Qué pasa con el GameObject justo al romperse — por defecto
    /// desaparece del todo pasado Destroy Delay After Break (BreakableCrate).
    /// Bookshelf lo pisa para quedarse ahí mostrando su sprite roto en vez de
    /// desaparecer.</summary>
    protected virtual void OnBroken()
    {
        Destroy(gameObject, destroyDelayAfterBreak);
    }

    /// <summary>Qué pasa si este objeto YA estaba roto desde antes de este
    /// Awake (ej. después de apretar R) — por defecto desaparece del todo,
    /// igual que si se acabara de romper ahora. Bookshelf lo pisa para
    /// mostrarse directamente con el sprite roto en vez de desaparecer.</summary>
    protected virtual void HandleAlreadyBroken()
    {
        gameObject.SetActive(false);
    }

    /// <summary>Qué suelta esta subclase al romperse.</summary>
    protected abstract void DropLoot();

    /// <summary>Sprite de relleno si no se le asignó ninguno en el
    /// Inspector, generado por código para no quedar invisible sin arte propio.</summary>
    protected abstract Sprite GetFallbackSprite();
}
