using UnityEngine;

/// <summary>
/// El mago atrapado por el fuego mágico del Esqueleto: clavado en el piso,
/// echando chispas moradas y Z, pero todavía con el arco en la mano.
///
/// ====================== POR QUE EXISTE ======================
///
/// Pedido (L2-22): "cuando la energía púrpura explote cerca y atrape al
/// jugador, debe quedar inmovilizado durante el efecto en lugar de que el
/// evento parezca un congelamiento accidental o un atasco invisible. Muestra
/// muchas partículas moradas emanando del cuerpo del jugador y símbolos Z que
/// indiquen claramente que no puede moverse".
///
/// El campo ya lo dejaba quieto sin querer: el empujón del fuego lo devolvía
/// adentro una y otra vez y el jugador veía un mago trabado contra nada. Esto
/// convierte ese accidente en el ataque que era.
///
/// ====================== ES EL MISMO MOLDE QUE `ShockStun` ======================
///
/// Un componente, no uno por llama. Se ESTIRA, no se apila. Toma un bloqueo
/// contado, lo suelta en `OnDisable` pase lo que pase, y no inventa un sistema
/// de estados nuevo. Todo eso es de la electrocución de las Grietas, que
/// resolvió estos mismos problemas primero.
///
/// LO QUE CAMBIA: la electrocución toma `PlayerInputLock` entero —ahí el mago
/// no hace nada— y esto toma solo el de movimiento, porque el pedido dice "no
/// bloquear más controles que los necesarios para no moverse". Atrapado se
/// apunta y se dispara.
///
/// ====================== Y NO TOCA EL COLOR DEL CUERPO ======================
///
/// La electrocución hace parpadear el sprite del mago. Esto no, a propósito:
/// el color del jugador tiene dueños —`ShadowForm` escribe el RGB y
/// `RespawnImmunity` el alfa— y un tercero que lo pisa es el bug del arco
/// negro otra vez. Las chispas y las Z alcanzan y de sobra para que se lea, y
/// el pedido además exige "respetar esos estados sin restablecerlos".
///
/// ====================== UNA SOLA PUERTA DE ENTRADA ======================
///
/// De las tres candidatas —el impacto de la bola, la explosión al aterrizar y
/// el contacto con el campo del piso— el origen es EL CAMPO DEL PISO, y por
/// una razón concreta: es la única de las tres que dura. El pedido manda que
/// "el efecto termine cuando finalice el tiempo/instancia de fuego que lo
/// originó", y la bola y la explosión se acaban en el cuadro en que ocurren.
/// Las nueve celdas nacen encima del jugador de todos modos, así que empezar
/// por el campo cubre los otros dos casos sin duplicar la entrada.
///
/// Y por eso las nueve celdas no son nueve estados: todas llaman a `Apply`,
/// que estira el único que hay.
/// </summary>
public class PurpleFireTrap : MonoBehaviour
{
    /// <summary>Cada cuánto cobra el campo mientras lo tiene agarrado. Lo
    /// pide el enunciado con ese número: "el daño del propio campo púrpura
    /// contra Player se aplica una vez cada 3 segundos, no en cada frame ni
    /// con la cadencia del fuego rojo normal".</summary>
    private const float DamageInterval = 3f;

    /// <summary>El tope duro: cuánto puede durar un agarre, contado desde
    /// que empezó y sin que nada lo estire.
    ///
    /// ES UN SEGUNDO MAS QUE EL CAMPO MAS LARGO que el Esqueleto puede dejar
    /// (`FlameLifeRange.y` de `SkeletonPurpleFire` es 5). Así nunca corta un
    /// agarre legítimo: solo actúa si algo salió mal.
    ///
    /// Y ES UN RELOJ APARTE de `remaining` a propósito. `remaining` lo
    /// refresca el campo cada cuadro con la vida que le queda, que es lo que
    /// hace que el agarre termine junto con la llama; justamente por eso no
    /// puede ser también el tope — un campo que durara media hora lo
    /// refrescaría media hora. El tope tiene que ser algo que nadie pueda
    /// estirar.</summary>
    private const float MaxSeconds = 6f;

    private const float SparkInterval = 0.05f;

    private const float ZInterval = 0.5f;

    private float remaining;
    private float heldFor;
    private float damageTimer;
    private float sparkTimer;
    private float zTimer;
    private bool holdingLock;
    private bool finished;

    private int minDamage = 2;
    private int maxDamage = 4;

    /// <summary>Lo atrapa por esos segundos. Si ya estaba atrapado, estira el
    /// que hay — nunca arranca un segundo.</summary>
    public static void Apply(GameObject player, float seconds, int min, int max)
    {
        if (player == null || seconds <= 0f) return;

        // SOLO EL MAGO. El pedido es explícito: "el estado de atrapamiento y
        // sus ticks de daño son exclusivos de Player: no enraízan, aturden ni
        // aplican esos ticks a enemigos". El campo igual los quema con sus
        // reglas de siempre (ver L2-03).
        if (player.GetComponent<PlayerController>() == null) return;

        PurpleFireTrap trap = player.GetComponent<PurpleFireTrap>();

        // EL QUE YA SE SOLTO NO SE VUELVE A TOMAR. `Destroy` no saca el
        // componente hasta el final del cuadro, asi que una llama que corra
        // su `Update` despues todavia lo encuentra — y estirarlo ahi seria
        // pedir un bloqueo que nadie va a devolver.
        if (trap != null && trap.finished) return;

        bool nuevo = trap == null;

        if (nuevo) trap = player.AddComponent<PurpleFireTrap>();

        trap.minDamage = min;
        trap.maxDamage = max;
        trap.Extend(seconds, nuevo);
    }

    /// <summary>True si al mago lo tiene agarrado el fuego mágico. Lo
    /// pregunta el campo para no cobrarle además su tic normal.</summary>
    public static bool Holds(GameObject player)
    {
        return player != null && player.GetComponent<PurpleFireTrap>() != null;
    }

    /// <summary>Lo mismo, sin tener que tener al mago a mano. Lo pregunta el
    /// HUD, que no sabe de quién es cada botón (ver `PurpleFreeze`).</summary>
    public static bool Holding { get; private set; }

    private void Extend(float seconds, bool nuevo)
    {
        remaining = Mathf.Max(remaining, seconds);

        if (holdingLock) return;

        // ====================== CANDADO ENTERO, NO SOLO LAS PIERNAS ======================
        //
        // Pedido nuevo: "también a player sin poder atacar con flechas ni
        // daga ni usar el hud de cambio de flechas o el de habilidades ni el
        // de la tienda que sale durante gameplay sin pausa".
        //
        // Reemplaza al L2-22, que pedía justo lo contrario —"pero sigue
        // apuntando y disparando, que es lo único que le queda"—. Ahora no le
        // queda nada, que es de lo que se trata estar inmovilizado.
        //
        // Las flechas y la daga se caen solas con este cambio:
        // `PlayerAttack` y `PlayerMelee` ya preguntan por `PlayerInputLock`.
        // El HUD no preguntaba nada y lo apaga `PurpleFreeze`.
        PlayerInputLock.Acquire();
        holdingLock = true;
        Holding = true;

        // EL PRIMER MORDISCO ES AL TOQUE y los siguientes cada tres segundos.
        // Un campo que te agarra y tarda tres segundos en hacer algo se lee
        // como que no pasó nada; el campo muerde al agarrar, que es lo que el
        // jugador está viendo.
        if (nuevo) Bite();
    }

    private void Update()
    {
        // `Time.deltaTime` es 0 en pausa, así que el reloj no corre y las
        // chispas no salen: no hace falta preguntar por `timeScale`.
        remaining -= Time.deltaTime;
        heldFor += Time.deltaTime;

        // ====================== CUANDO SE SUELTA ======================
        //
        // La condición de verdad NO es el reloj sino "¿sigue parado en fuego
        // mágico?". Con el reloj solo, un empujón que lo saca del campo lo
        // dejaría clavado afuera, en el piso limpio, hasta que se venciera —
        // y el pedido dice que un desplazamiento legítimo lo libera.
        //
        // El reloj queda igual, de tope: si el campo desaparece por un camino
        // que nadie previó, esto se suelta solo.
        if (remaining <= 0f || heldFor >= MaxSeconds
            || !FirePatch.MagicFireHolds(GetComponent<PlayerController>()))
        {
            finished = true;
            Release();
            Destroy(this);
            return;
        }

        damageTimer -= Time.deltaTime;
        if (damageTimer <= 0f) Bite();

        Sparks();
        Zs();
    }

    private void Bite()
    {
        damageTimer = DamageInterval;

        Health health = GetComponent<Health>();
        if (health == null) return;

        // `TakeDamage` ya respeta `IsInvulnerable` desde siempre, así que la
        // inmunidad del renacer y la de las habilidades valen acá sin que
        // esto tenga que saber de ellas.
        health.TakeDamage(Random.Range(minDamage, maxDamage + 1),
            transform.position, "Fuego Mágico de la Grieta");
    }

    /// <summary>Las chispas moradas saliendo del cuerpo. Muchas y chicas, que
    /// es la receta de `ShockStun`: un estallido grande de una sola vez se
    /// lee como una explosión y no como "esto no para".</summary>
    private void Sparks()
    {
        sparkTimer -= Time.deltaTime;
        if (sparkTimer > 0f) return;

        sparkTimer = SparkInterval;

        // Nacen ADENTRO del cuerpo y se abren: eso es "emanando del cuerpo".
        // Sembradas en un anillo se verían como un aro alrededor del mago.
        ArrowFx.Burst((Vector2)transform.position + Random.insideUnitCircle * 0.22f,
            4, Random.value < 0.5f ? FirePatch.PurpleGlow : PaleGlow,
            0.1f, 0.3f, 0.55f);
    }

    /// <summary>El violeta claro, para que las chispas no sean una mancha de
    /// un solo tono. Es el mismo par que usa la electrocución.</summary>
    private static readonly Color PaleGlow = new Color(0.86f, 0.72f, 1f);

    /// <summary>Las Z: el símbolo que el juego ya usa para "este no se mueve"
    /// (`SleepZFx`, de las maldiciones de la Grieta). De a una o dos y
    /// espaciadas, porque lo que tiene que leerse es la letra — un chorro de
    /// Z se vuelve textura.</summary>
    private void Zs()
    {
        zTimer -= Time.deltaTime;
        if (zTimer > 0f) return;

        zTimer = ZInterval;

        SleepZFx.Burst(transform.position, Random.Range(1, 3));
    }

    private void Release()
    {
        if (!holdingLock) return;

        holdingLock = false;
        Holding = false;
        PlayerInputLock.Release();
    }

    /// <summary>Red de seguridad. Morir quemado, cambiar de piso o recargar la
    /// escena no pueden dejar al mago sin piernas: es el peor bug que este
    /// componente puede tener, y es el mismo que `ShockStun` ya cuida.</summary>
    private void OnDisable()
    {
        Release();
    }
}
