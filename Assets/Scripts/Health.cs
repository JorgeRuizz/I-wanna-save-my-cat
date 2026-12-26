using UnityEngine;
using UnityEngine.Events;

[System.Serializable] public class HealthChangedEvent : UnityEvent<int, int> { }
[System.Serializable] public class DamagedEvent : UnityEvent<int, Vector2> { }

public class Health : MonoBehaviour
{
    [SerializeField] private int maxHealth = 10;
    [SerializeField] private int currentHealth;

    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;
    public string LastDamageSourceName { get; private set; } = "Desconocido";

    /// <summary>Cuanto pego el ultimo golpe recibido.
    ///
    /// Se guarda junto a quien lo dio y con que sprite, que es donde
    /// corresponde: los tres son datos del MISMO golpe. Lo pide el estallido
    /// de energia al morir (ver `DeathEnergyBurst`), que mide la violencia
    /// del final comparando el golpe mortal con la vida maxima — y para eso
    /// necesita el numero, no solo el nombre.</summary>
    public int LastDamageAmount { get; private set; }

    /// <summary>Cuando llego el ultimo golpe (`Time.time`).
    ///
    /// Hermana de `LastDamageSourceName`: esa dice QUIEN pego y esta dice
    /// CUANDO. Hacen falta las dos juntas para poder preguntar "lo acaba de
    /// empujar la daga" — el nombre solo se queda pegado para siempre, asi que
    /// sin la hora un goblin al que le dieron un dagazo hace dos minutos
    /// seguiria contando como recien empujado.
    ///
    /// Arranca en el pasado lejano para que un cuerpo que nunca recibio un
    /// golpe no parezca recien golpeado en el primer cuadro.</summary>
    public float LastDamageTime { get; private set; } = -999f;
    public Sprite LastDamageSourceSprite { get; private set; }
    public bool LastHitWasCrit { get; private set; }
    public bool LastDamageShouldPlaySound { get; private set; } = true;

    private bool invulnerable;
    internal RespawnImmunity RespawnProtection { get; set; }

    // Los dueños que guardan y restauran el valor local deben dejar fuera el
    // escudo de reaparición, que tiene su propio ciclo de vida.
    internal bool LocalInvulnerability => invulnerable;

    /// <summary>Combina la protección local y la protección de reaparición.</summary>
    public bool IsInvulnerable
    {
        get => invulnerable || RespawnImmunity.IsActiveFor(this);
        set => invulnerable = value;
    }

    public HealthChangedEvent OnHealthChanged = new HealthChangedEvent();
    public DamagedEvent OnDamaged = new DamagedEvent();
    public UnityEvent OnDied = new UnityEvent();

    private void Awake()
    {
        currentHealth = maxHealth;

        if (OnHealthChanged == null) OnHealthChanged = new HealthChangedEvent();
        if (OnDamaged == null) OnDamaged = new DamagedEvent();
        if (OnDied == null) OnDied = new UnityEvent();
    }

    public void TakeDamage(int amount)
    {
        TakeDamage(amount, transform.position);
    }

    public void TakeDamage(int amount, Vector2 sourcePosition, string sourceName = null, Sprite sourceSprite = null, bool isCrit = false, bool playHitSound = true)
    {
        TryTakeDamage(amount, sourcePosition, sourceName, sourceSprite, isCrit, playHitSound);
    }

    /// <summary>Aplica daño y devuelve true únicamente si el golpe fue
    /// aceptado y cambió la vida. La ruta void existente conserva su API;
    /// esta variante permite que efectos acumulativos cuenten impactos reales
    /// sin inferirlos comparando eventos o intentos rechazados.</summary>
    public bool TryTakeDamage(int amount, Vector2 sourcePosition, string sourceName = null, Sprite sourceSprite = null, bool isCrit = false, bool playHitSound = true)
    {
        if (currentHealth <= 0 || amount <= 0 || IsInvulnerable) return false;

        // ====================== EL GATO HACE FALLAR GOLPES ======================
        //
        // Va acá, después de la invulnerabilidad y antes de todo lo demás,
        // porque este es el único sitio por el que entra el daño del juego:
        // el fuego, el veneno, el contacto, los proyectiles y las trampas
        // quedan cubiertos sin tocar ninguno. Ver `LuckyCatDodge`.
        //
        // Un golpe esquivado NO OCURRIO: no baja la vida, no dispara
        // `OnDamaged` —o sea que no hay empujón, ni sonido, ni animación de
        // golpe— y no deja anotado un último daño que no hubo.
        if (LuckyCatDodge.Absorbs(this, sourcePosition)) return false;

        // ====================== Y EL ESCUDO ======================
        //
        // Las dos mitades de la habilidad, en el mismo sitio y en este orden:
        // primero si el golpe llega, y después cuánto. Ver `ShieldAbility`.
        //
        // La rebaja va ANTES de `LastDamageAmount` a propósito: lo que se
        // anota tiene que ser el daño que de verdad se recibió. Más abajo, el
        // número flotante, el sonido y la fuerza del empujón salen de ese
        // valor, así que anotar el daño sin rebajar dibujaría un "-12" y
        // bajaría 8 de vida.
        if (ShieldAbility.Dodges(this, sourcePosition)) return false;

        amount = ShieldAbility.Reduce(this, amount);

        LastDamageAmount = amount;
        LastDamageTime = Time.time;

        if (!string.IsNullOrEmpty(sourceName)) LastDamageSourceName = sourceName;
        if (sourceSprite != null) LastDamageSourceSprite = sourceSprite;
        LastHitWasCrit = isCrit;
        LastDamageShouldPlaySound = playHitSound;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        OnDamaged?.Invoke(amount, sourcePosition);

        // ====================== Y EL CENTRO LUNAR LO REPITE ======================
        //
        // Va acá por el mismo motivo que el gato y el escudo de arriba: este es
        // el único sitio por el que el daño del juego entra de verdad. Con esta
        // línea, el Eco funciona con la daga, las flechas, los meteoros, las
        // hachas y lo que se agregue mañana, sin tocar ninguna habilidad.
        //
        // Va DESPUÉS de aplicar el daño, no antes: lo que se repite es un golpe
        // que ya ocurrió. Y `amount` es el daño ya rebajado por el escudo, que
        // es el que de verdad se recibió. Ver `EnergyCenterEcho`.
        EnergyCenterEcho.NotifyDamaged(this, amount, LastDamageSourceName);

        if (currentHealth == 0)
        {
            OnDied?.Invoke();
        }

        return true;
    }

    public void IncreaseMaxHealth(int amount)
    {
        if (amount <= 0) return;

        maxHealth += amount;
        currentHealth += amount;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    /// <summary>Baja la vida máxima cuidando de no matar a nadie — la actual
    /// se recorta al nuevo tope, pero nunca por debajo de 1, así que quitar
    /// un bonus temporal NO puede disparar OnDied. Es la contraparte exacta
    /// de IncreaseMaxHealth y existe para los bonus con vencimiento (ver
    /// `LuckyCatBuff`): sin esto, la única forma de bajar el tope era
    /// SetMaxHealth, que además CURA al full y regalaría vida gratis cada
    /// vez que se vence un bonus.</summary>
    public void DecreaseMaxHealth(int amount)
    {
        if (amount <= 0) return;

        maxHealth = Mathf.Max(1, maxHealth - amount);
        currentHealth = Mathf.Clamp(currentHealth, 1, maxHealth);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void SetMaxHealth(int amount)
    {
        maxHealth = Mathf.Max(1, amount);
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void Heal(int amount)
    {
        if (currentHealth <= 0 || amount <= 0) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    /// <summary>Deja la vida en un valor exacto SIN avisar que hubo un golpe.
    ///
    /// Hace falta para restaurar un estado guardado — hoy la Reja de Hierro,
    /// que al bajar la palanca se acuerda de cuanta vida traia y vuelve con la
    /// misma. Hacerlo con TakeDamage funcionaria pero dispararia OnDamaged, y
    /// entonces la reja parpadearia en rojo, soltaria chispas y mostraria un
    /// numero de dano flotante al LEVANTARSE, que es exactamente al reves de lo
    /// que paso.</summary>
    public void SetCurrentHealthSilently(int amount)
    {
        currentHealth = Mathf.Clamp(amount, 0, maxHealth);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void ReviveFull()
    {
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    /// <summary>Mata de una, sin pasar por el daño.
    ///
    /// ====================== TAMBIÉN RESPETA LA INVULNERABILIDAD ======================
    ///
    /// Y no lo hacía, y ESO era medio bug de "la inmunidad al reaparecer no
    /// sirve". `TakeDamage` consultaba `IsInvulnerable` desde siempre, pero
    /// este camino no — así que todo lo que mata de golpe en vez de restar
    /// vida (la electrocución de la Grieta, el hueco, el Vórtice, el guardia
    /// del Centro) atravesaba la gracia como si no existiera. El jugador veía
    /// su parpadeo de inmune y se moría igual.
    ///
    /// Una invulnerabilidad que para los golpes chicos y no los grandes no es
    /// una invulnerabilidad: es un filtro. Si algo tiene que matar SÍ o SÍ
    /// —el final de la partida, un guion— ese algo ya puede apagar el flag
    /// antes de llamar acá, que es explícito y se lee.</summary>
    public void Kill(string sourceName = null)
    {
        Kill(sourceName, false);
    }

    /// <param name="ignoreInvulnerability">Para las muertes que son una REGLA
    /// del juego y no un golpe: el Game Over porque murio el Centro, el
    /// barrido de la Ronda de Jefes, la limpieza de un enemigo atascado. Esas
    /// tienen que pasar aunque el cuerpo este invulnerable — pero se piden
    /// una por una y a la vista, en vez de que TODO atraviese la gracia en
    /// silencio como pasaba antes.</param>
    public void Kill(string sourceName, bool ignoreInvulnerability)
    {
        if (currentHealth <= 0) return;
        if (IsInvulnerable && !ignoreInvulnerability) return;

        if (!string.IsNullOrEmpty(sourceName)) LastDamageSourceName = sourceName;

        currentHealth = 0;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        OnDied?.Invoke();
    }

    [ContextMenu("Test: Recibir 5 de daño")]
    private void DebugTakeDamage()
    {
        TakeDamage(5);
    }
}
