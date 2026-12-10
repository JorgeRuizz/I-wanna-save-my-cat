using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// El estado "estoy adentro de las paredes": qué es, cómo se detecta y qué
/// cambia mientras dura. Vive en el jugador.
///
/// POR QUÉ EL BUG ES POSIBLE, que es lo que decide cómo detectarlo. El tilemap
/// de paredes tiene un `CompositeCollider2D`, y un composite funde todos los
/// tiles vecinos en UN solo polígono: solo queda geometría en el **contorno**
/// de la masa de pared, no entre tile y tile. Adentro de esa masa no hay nada
/// con qué chocar, así que se camina libre; el piso queda del otro lado del
/// contorno y por eso frena. El bug no es un agujero en la colisión: es la
/// colisión funcionando al revés de lo que uno espera.
///
/// De ahí sale la detección, que es de una línea: **el jugador está adentro de
/// la pared si su celda tiene un tile en el tilemap de paredes**. No hace falta
/// mirar velocidades ni contactos.
///
/// SE DECIDIÓ NO ARREGLARLO. Esto es una mecánica, no un bug tolerado — ver
/// `PLAN.md` 8.3. Lo que el estado hace, y que es todo lo que lo vuelve una
/// ventaja de verdad en lugar de un escondite inútil:
///
/// - El jugador **no recibe daño** de los enemigos del piso.
/// - **Pero sí puede atacarlos.** El intercambio está completamente a su favor,
///   y está bien que lo esté: es el premio por haber llegado ahí.
/// - **Sale de la lista de objetivos.** No es que no lo alcancen: dejan de
///   tenerlo en cuenta y se van a los Centros de Energía.
///
/// Y ESA ÚLTIMA ES LA QUE EQUILIBRA TODO. El juego sigue corriendo igual
/// mientras tanto: los enemigos no se quedan tildados esperando a alguien
/// inalcanzable, siguen rompiendo Centros. O sea que el jugador puede disparar
/// desde arriba sin recibir daño, pero mientras lo hace sus Centros se comen
/// toda la presión que normalmente se reparte con él. Quedarse arriba para
/// siempre no es automáticamente lo mejor, y esa es la idea.
/// </summary>
public class WallWalkState : MonoBehaviour
{
    /// <summary>Cuánto tiene que seguir adentro de la pared para que cuente.
    ///
    /// No es paranoia: un empujón fuerte mete al jugador un instante adentro
    /// del contorno antes de que la física lo devuelva, y sin esta espera cada
    /// golpe contra una pared dispararía la alerta de bug.</summary>
    private const float ConfirmDelay = 0.35f;

    /// <summary>Lo mismo para salir. Al revés importa todavía más: un cuadro
    /// suelto fuera de la pared apagaría la invulnerabilidad justo cuando el
    /// jugador está en el aire por culpa de la avalancha.</summary>
    private const float ReleaseDelay = 0.25f;

    public static bool IsActive { get; private set; }

    /// <summary>El `Targetable` del jugador, para que quien elige objetivos
    /// pueda saltearlo sin tener que buscar al jugador por tag. Ver
    /// `Targetable.FindNearest`.</summary>
    public static Targetable PlayerTargetable { get; private set; }

    private Tilemap wallsTilemap;
    private Health health;
    private Targetable targetable;
    private RespawnImmunity respawnImmunity;

    private float insideTimer;
    private float outsideTimer;
    private bool pendingFirstDiscoveryAcceptance;

    /// <summary>Si la invulnerabilidad la prendió ESTE componente. Hace falta
    /// para no apagar la que haya puesto otra cosa — el arranque de partida
    /// protege al jugador hasta que elige dificultad (ver `DifficultyPrompt`),
    /// y pisar eso lo dejaría mortal antes de tiempo.</summary>
    private bool ownsInvulnerability;

    public static void Ensure(GameObject player)
    {
        if (player == null || player.GetComponent<WallWalkState>() != null) return;

        player.AddComponent<WallWalkState>();
    }

    private void Awake()
    {
        health = GetComponent<Health>();
        respawnImmunity = GetComponent<RespawnImmunity>();
        if (health != null) health.OnDied.AddListener(HandlePlayerDied);

        // Garantizado y no asumido: de este `Targetable` depende que los
        // enemigos puedan saltear al jugador, y si no estuviera, el estado de
        // pared se quedaria sin su mitad mas importante sin avisar.
        Targetable.Ensure(gameObject);
        targetable = GetComponent<Targetable>();

        GameObject wallsObj = GameObject.Find("Tilemap");
        if (wallsObj != null) wallsTilemap = wallsObj.GetComponent<Tilemap>();

        // Estáticos: se limpian a mano porque sobreviven a recargar la escena.
        IsActive = false;
        PlayerTargetable = targetable;
    }

    private void OnDestroy()
    {
        if (health != null) health.OnDied.RemoveListener(HandlePlayerDied);

        if (IsActive) Exit();

        IsActive = false;
        PlayerTargetable = null;
    }

    private void Update()
    {
        if (wallsTilemap == null) return;

        // El evento OnDied hace la limpieza al instante. Esta guarda también
        // cubre una muerte/restauración de Health que haya ocurrido antes de
        // que este componente pudiera suscribirse.
        if (health != null && health.CurrentHealth <= 0)
        {
            CancelWallStateForDeath();
            return;
        }

        // La detección es para cuando el jugador encuentra la pared jugando,
        // no mientras el gato lo carga a través del mapa ni durante la gracia
        // de reaparición que sigue al descenso.
        if (TutorialLevel.IsActive || RespawnCatCinematic.IsPlaying || IsRespawnImmunityActive())
        {
            insideTimer = 0f;
            outsideTimer = 0f;
            if (IsActive) Exit();
            return;
        }

        bool inside = IsInsideWall(transform.position);

        if (inside)
        {
            outsideTimer = 0f;
            insideTimer += Time.deltaTime;

            if (!IsActive && insideTimer >= ConfirmDelay) Enter();
        }
        else
        {
            insideTimer = 0f;
            outsideTimer += Time.deltaTime;

            if (IsActive && outsideTimer >= ReleaseDelay) Exit();
        }
    }

    private bool IsRespawnImmunityActive()
    {
        // La inmunidad se agrega al morir; volver a buscarla permite cubrir
        // también el caso en que este componente se creó antes que ella.
        if (respawnImmunity == null) respawnImmunity = GetComponent<RespawnImmunity>();

        return respawnImmunity != null && respawnImmunity.Active;
    }

    /// <summary>La detección entera. Ver el resumen de la clase: alcanza con
    /// preguntar si la celda donde está parado es pared.</summary>
    private bool IsInsideWall(Vector2 world)
    {
        Vector3Int cell = wallsTilemap.WorldToCell(world);
        return wallsTilemap.HasTile(cell);
    }

    private void Enter()
    {
        IsActive = true;

        if (health != null && !health.IsInvulnerable)
        {
            health.IsInvulnerable = true;
            ownsInvulnerability = true;
        }

        // La primera vez, el hallazgo todavía no cuenta hasta que el jugador
        // acepta el aviso. Si muere con la ventana abierta, se cancela y el
        // progreso sigue intacto. En entradas posteriores ya no hay diálogo y
        // se procesa la progresión normalmente.
        if (!WallClimbProgress.HasSeenTheBug)
        {
            pendingFirstDiscoveryAcceptance = true;
            BugAlertWindow.ShowWallDiscovery(ConfirmFirstDiscovery);
            return;
        }

        CommitWallEntry();
        // La represalia arranca al cerrar el aviso cuando lo haya; después del
        // primer hallazgo el aviso no se repite y este callback se ejecuta al
        // instante.
        BugAlertWindow.ShowWallDiscovery(WallRetaliation.Begin);
    }

    private void ConfirmFirstDiscovery()
    {
        if (!pendingFirstDiscoveryAcceptance || health == null || health.CurrentHealth <= 0)
            return;

        pendingFirstDiscoveryAcceptance = false;
        CommitWallEntry();
        WallRetaliation.Begin();
    }

    private void CommitWallEntry()
    {
        // Lo que decide si esto es el premio es haber vuelto POR AVALANCHA
        // después de bajar con una. Se evalúa antes de registrar el hallazgo.
        bool earned = WallClimbProgress.MovedByAvalancheRecently
            && WallClimbProgress.MarkClimbedBackWithAvalanche();

        WallClimbProgress.MarkDiscoveredInsideWall();
        if (earned) AwardWallClimb();
    }

    private void HandlePlayerDied()
    {
        CancelWallStateForDeath();
    }

    private void CancelWallStateForDeath()
    {
        pendingFirstDiscoveryAcceptance = false;
        insideTimer = 0f;
        outsideTimer = 0f;

        // La muerte no equivale a salir de la pared por una avalancha: no se
        // llama Exit(), porque eso podría avanzar el paso de deducción.
        IsActive = false;
        ownsInvulnerability = false;
        WallRetaliation.End();
    }

    /// <summary>El momento en que el juego reconoce el hallazgo.
    ///
    /// ====================== YA NO REGALA UNA TECLA ======================
    ///
    /// Aca se agregaba `WallClimbAbility`, que ponia un cartel "[F] para
    /// trepar" y metia al jugador adentro de la pared cuando quisiera. Se
    /// quito a pedido: a las paredes se sube con el bug, que es de donde
    /// salio todo esto.
    ///
    /// El reconocimiento se queda, porque lo que se celebra es haberlo
    /// deducido y eso sigue siendo cierto. Lo que cambio es el texto: antes
    /// prometia un atajo que ahora no existe, y un cartel que promete algo
    /// que el juego no hace es peor que no tener cartel.
    ///
    /// `WallClimbProgress` tampoco se toco: sigue anotando el paso, sigue
    /// guardandose en la partida y sigue decidiendo que esto pase una sola
    /// vez.</summary>
    private void AwardWallClimb()
    {
        AbilityUnlockBanner.Alert("LA GRIETA DE LA TORRE",
            "Lo dedujiste solo: la avalancha te mete en la pared y la pared te lleva arriba.");

        ArrowFx.Burst(transform.position, 40, new Color(1f, 0.84f, 0.3f), 0.2f, 0.9f, 1.2f);
    }

    private void Exit()
    {
        IsActive = false;

        // PASO 2: si lo que lo bajo fue una avalancha, queda anotado. Es la
        // mitad de la deduccion — la otra mitad es darse cuenta de que lo
        // mismo sirve para subir.
        if (WallClimbProgress.MovedByAvalancheRecently)
        {
            WallClimbProgress.MarkCameDownWithAvalanche();
        }

        if (ownsInvulnerability && health != null)
        {
            health.IsInvulnerable = false;
            ownsInvulnerability = false;
        }

        WallRetaliation.End();
    }

    /// <summary>Si ese `Targetable` es el del jugador mientras está en la
    /// pared. Lo pregunta `Targetable.FindNearest` para saltearlo.</summary>
    public static bool ShouldIgnoreAsTarget(Targetable candidate)
    {
        if (!IsActive || candidate == null) return false;

        MonoBehaviour player = PlayerTargetable;
        return player != null && candidate == PlayerTargetable;
    }
}
