/// <summary>
/// Castigo por perder contra el jefe de una Grieta — a pedido del usuario:
/// si el jefe mata al jugador (en vez de al revés), al reintentar esa
/// Grieta tiene que volver a aparecer sana (otra vez rompible) en lugar de
/// quedar ya resuelta, obligando a romperla de nuevo y pelear otra vez
/// contra el mismo jefe (con la vida recuperada del todo).
///
/// Guarda solo el ID de la Grieta (no una referencia directa al
/// GameObject) — mismo motivo que `ChestProgress`/`CrateProgress`: si la
/// tecla R recarga la escena entera, una referencia directa quedaría
/// apuntando a un objeto ya destruido, pero el ID (`ObjectId`, el mismo que
/// ya usa `CrateProgress`) sigue siendo válido para volver a encontrar la
/// Grieta correcta con `FindObjectsOfType`.
/// </summary>
public static class LastStandPunishment
{
    public static string PendingRiftId;

    public static void ResetAll()
    {
        PendingRiftId = null;
    }
}
