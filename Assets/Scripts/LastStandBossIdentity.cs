using UnityEngine;

/// <summary>
/// Marca a un enemigo como "el jefe de esta Grieta en particular" — lo
/// agrega `SpawnPointObjective.SpawnLastStandDefender()` al instanciarlo.
/// Sirve para dos cosas: (1) `PlayerDeathHandler` lo usa para detectar si
/// el jugador murió peleando contra un jefe todavía vivo (ver
/// `LastStandPunishment`), y (2) así cualquier otro sistema puede, dado un
/// jefe, encontrar de qué Grieta salió sin tener que adivinar por posición.
/// </summary>
public class LastStandBossIdentity : MonoBehaviour
{
    public SpawnPointObjective sourceRift;
}
