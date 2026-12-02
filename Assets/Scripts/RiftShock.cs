using UnityEngine;

/// <summary>
/// La cerca eléctrica de las Grietas: acercarse demasiado a una Grieta viva
/// MATA, sin negociación.
///
/// QUÉ CAMBIA EN EL JUEGO, que es lo importante y no el efecto. Hasta ahora la
/// Grieta era un objetivo como cualquier otro: te parabas al lado y la
/// golpeabas. Con la cerca, el portal deja de ser un saco de boxeo y pasa a
/// tener un ESPACIO PROPIO que no se puede pisar, así que pelear contra una
/// Grieta se convierte en pelear a distancia alrededor de ella mientras los
/// goblins te empujan hacia adentro. El peligro no es la Grieta: son los
/// enemigos usando a la Grieta.
///
/// POR QUÉ EL JUGADOR NO MUERE EN EL ACTO. El golpe le saca EXACTAMENTE la
/// vida que tenía (así el número flotante dice "-15" si tenía 15, y se lee
/// como "me vació de un saque" en vez de como un número cualquiera), pero la
/// pantalla de Game Over no sale hasta un segundo DESPUÉS de que el cuerpo
/// terminó de caer. Si saliera al instante taparía justo la única parte que
/// vale la pena mirar. Eso lo maneja `PlayerDeathHandler`, que reconoce esta
/// muerte por su `SourceName` y se va por una rama propia — el mismo truco
/// que ya usaba `HoleFallHazard` para no pisarle la animación de caída.
///
/// Esta clase no hace el vuelo ni la animación: solo arma el rayo, deja
/// anotada hacia dónde salió despedido el cuerpo y pega. El resto es del
/// handler de muerte, que es quien sabe apagar los controles y las
/// habilidades.
/// </summary>
public static class RiftShock
{
    /// <summary>El nombre con el que queda registrado el golpe. `Health` lo
    /// guarda en `LastDamageSourceName` y `PlayerDeathHandler` lo compara para
    /// saber que tiene que hacer la muerte electrocutada en vez de la genérica
    /// — así que este texto es parte del contrato, no solo una etiqueta.</summary>
    public const string SourceName = "Cerca de la Grieta";

    private const float BoltDuration = 0.45f;

    /// <summary>Hacia dónde salió despedido el cuerpo. Se deja anotado acá
    /// porque entre el golpe y la animación hay un salto que no admite
    /// parámetros: `TakeDamage` dispara `OnDied`, y el que escucha ese evento
    /// (`PlayerDeathHandler`) recibe un evento pelado sin datos. Es el mismo
    /// camino que ya usa `RunStats.PendingDeathCauseSprite` para pasarle a la
    /// pantalla de Game Over quién lo mató.</summary>
    public static Vector2 PendingLaunchDirection { get; private set; } = Vector2.up;

    /// <summary>Fulmina al jugador. Devuelve false si no había nada que hacer
    /// (jugador ya muerto, o invulnerable) — importante porque la Grieta
    /// pregunta todos los cuadros, y sin esto seguiría tirando rayos sobre un
    /// cadáver.</summary>
    public static bool Strike(Transform rift, Sprite riftSprite, Color boltColor, Transform player, Health playerHealth)
    {
        if (rift == null || player == null || playerHealth == null) return false;
        if (playerHealth.CurrentHealth <= 0 || playerHealth.IsInvulnerable) return false;

        // Hacia donde está el jugador respecto del portal. Una cerca eléctrica
        // repele: lo escupe por donde se metió, no lo arrastra hacia adentro.
        Vector2 direction = (Vector2)(player.position - rift.position);
        PendingLaunchDirection = direction.sqrMagnitude > 0.0001f
            ? direction.normalized
            : Random.insideUnitCircle.normalized;

        HighVoltageBolt.Fire(rift, rift, player, BoltDuration, boltColor);

        ArrowFx.Burst(player.position, 18, new Color(0.7f, 0.92f, 1f), 0.16f, 0.4f, 0.5f);

        Camera cam = Camera.main;
        CameraFollow cameraFollow = cam != null ? cam.GetComponent<CameraFollow>() : null;
        if (cameraFollow != null) cameraFollow.Shake(0.45f);

        // Exactamente la vida que le quedaba: el número flotante tiene que
        // decir lo que tenía, no un número grande arbitrario.
        playerHealth.TakeDamage(playerHealth.CurrentHealth, rift.position, SourceName, riftSprite);

        return true;
    }
}
