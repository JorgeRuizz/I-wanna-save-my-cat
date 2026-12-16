using UnityEngine;

/// <summary>
/// Vigila que un enemigo no se quede trabado para siempre, y lo desatasca si
/// pasa.
///
/// EL BUG QUE ARREGLA (encontrado jugando): en la ronda 6 el último enemigo
/// nunca llegó, así que la ronda no avanzó nunca. Una oleada solo se da por
/// limpia cuando MUEREN todos (ver `WaveManager.CheckWaveCleared`), así que
/// un solo enemigo trabado en una pared, metido en un hueco, o con su IA
/// apagada deja la partida colgada sin nada que el jugador pueda hacer salvo
/// reiniciar el nivel.
///
/// CÓMO SE DETECTA. No se mira la velocidad cuadro a cuadro —un enemigo
/// empujándose contra una pared tiene velocidad y no avanza nada— sino el
/// DESPLAZAMIENTO REAL contra un punto de referencia: si en
/// `stuckSeconds` no se alejó más de `progressThreshold` del lugar donde
/// estaba, no importa qué esté haciendo: no está yendo a ningún lado. Eso
/// cubre de una sola vez los tres casos (trabado en geometría, oscilando
/// contra una esquina, y con la IA apagada), sin tener que detectar cada uno
/// por separado.
///
/// CÓMO SE EVITAN LOS FALSOS POSITIVOS. Un enemigo puede estar quieto
/// haciendo exactamente lo que debe: pegándole al Centro de Energía,
/// congelado por el jugador, o atrapado por un vórtice. Eso lo contesta
/// `GoblinAI.IsStationaryOnPurpose`, y mientras diga que sí, el reloj no
/// corre.
///
/// Este componente corre APARTE de `GoblinAI` a propósito: uno de los modos
/// de traba es justamente que `GoblinAI` quede desactivado (por ejemplo si el
/// efecto de aparición `EnemySpawnLaunch` no llega a terminar). Un vigilante
/// que viviera dentro del propio script vigilado se apagaría con él.
/// </summary>
public class EnemyStuckWatchdog : MonoBehaviour
{
    [Tooltip("Cuántos segundos sin avanzar hace falta para considerarlo trabado. Generoso a propósito: un enemigo lento rodeando una Barricada larga puede tardar varios segundos en despegarse de su punto de partida, y sacarlo de ahí sería romper algo que estaba funcionando.")]
    [SerializeField] private float stuckSeconds = 9f;

    [Tooltip("Cuánto se tiene que haber alejado del punto de referencia para que cuente como que avanzó.")]
    [SerializeField] private float progressThreshold = 0.75f;

    [Tooltip("Cuántas veces se lo intenta devolver a su Grieta antes de darlo por irrecuperable.")]
    [SerializeField] private int maxRescues = 2;

    private GoblinAI goblin;
    private Health health;

    private Vector2 referencePosition;
    private float stuckTimer;
    private int rescues;

    private void Awake()
    {
        goblin = GetComponent<GoblinAI>();
        health = GetComponent<Health>();

        referencePosition = transform.position;
    }

    /// <summary>Un rescate de otra causa ya movió y reinició al enemigo.
    /// Olvida el período anterior para que el watchdog no resuelva de nuevo
    /// el mismo atasco al regresar a su punto de aparición.</summary>
    public void NotifyExternalRecovery()
    {
        referencePosition = transform.position;
        stuckTimer = 0f;
    }

    private void Update()
    {
        if (goblin == null || health == null || health.CurrentHealth <= 0) return;

        Vector2 position = transform.position;

        if (Vector2.Distance(position, referencePosition) > progressThreshold)
        {
            referencePosition = position;
            stuckTimer = 0f;
            return;
        }

        if (goblin.IsStationaryOnPurpose)
        {
            stuckTimer = 0f;
            return;
        }

        stuckTimer += Time.deltaTime;
        if (stuckTimer < stuckSeconds) return;

        stuckTimer = 0f;
        referencePosition = position;

        // EL AVISO VA ANTES DE RESOLVER, a proposito: `Resolve` lo teletransporta
        // o lo mata, asi que despues el estado que causo el atasco ya no existe.
        // Ver `GoblinAI.DebugStateSummary` para por que hace falta tanto dato.
        Debug.LogWarning("ATASCADO " + name + " en " + position + " -> " + goblin.DebugStateSummary, this);

        Resolve();
    }

    /// <summary>Primero se intenta devolverlo a su Grieta. Si después de
    /// `maxRescues` sigue trabándose, se lo mata.
    ///
    /// Matarlo no es elegante, pero es la única garantía de verdad: devolverlo
    /// a la Grieta arregla las trabas de geometría, pero NO el caso en que su
    /// objetivo quedó inalcanzable (una sala sellada, por ejemplo) — ahí
    /// volvería a trabarse para siempre. Entre regalarle una muerte al jugador
    /// y dejarle la partida colgada sin salida, la muerte es claramente el mal
    /// menor.</summary>
    private void Resolve()
    {
        // UN JEFE NUNCA SE RESUELVE NI MANDANDOLO LEJOS NI MATANDOLO. Las dos
        // salidas de abajo estan pensadas para un goblin de oleada, uno entre
        // muchos: devolverlo a su Grieta cuesta nada y matarlo cuesta un enemigo.
        // Aplicadas al jefe de una Grieta cuestan la pelea final entera — el
        // jugador lo ve desaparecer de golpe, o lo ve morirse solo. Se lo
        // destraba donde esta y sigue peleando, que es lo unico que no le
        // cambia la partida a nadie.
        if (goblin.GetComponent<LastStandBossIdentity>() != null)
        {
            ArrowFx.Burst(transform.position, 10, new Color(0.6f, 0.35f, 0.8f), 0.14f, 0.35f, 0.4f);
            goblin.RescueInPlace();
            referencePosition = transform.position;
            return;
        }

        if (rescues < maxRescues)
        {
            rescues++;

            ArrowFx.Burst(transform.position, 10, new Color(0.6f, 0.35f, 0.8f), 0.14f, 0.35f, 0.4f);
            goblin.RescueToSpawn();
            ArrowFx.Burst(goblin.SpawnPoint, 14, new Color(0.6f, 0.35f, 0.8f), 0.16f, 0.4f, 0.5f);

            referencePosition = transform.position;
            return;
        }

        // Limpieza, no combate: un enemigo atascado se va aunque algo lo haya
        // dejado invulnerable — si no, el atasco seria permanente.
        health.Kill("Atascado", true);
    }
}
