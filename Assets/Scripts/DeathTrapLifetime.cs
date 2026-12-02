using UnityEngine;

/// <summary>
/// Le pone un límite de vida a una trampa — nunca a las puestas a mano en el
/// nivel (esas no llevan este componente). Dos usos, mismo componente:
/// - Las que suelta la habilidad "Trampas al Morir" al morir un goblin (se
///   agrega por código en GoblinAI.TryDropDeathTrap junto con
///   FallingTrapSpawn): 1 ronda sin mejorar la habilidad en la Tienda, hasta
///   3 en el nivel máximo (ver GoblinAI.GetEffectiveDeathTrapLifetimeRounds).
/// - Las que compra y coloca el jugador (SpikeTrapPlacer): siempre 5 rondas.
///
/// Dura como mucho "roundsToSurvive" rondas NUEVAS desde que se agrega este
/// componente — escucha RoundManager.OnRoundStarted, que se dispara tanto al
/// superar una ronda de verdad como al reiniciar/morir y volver a un
/// checkpoint (RestartAtRound), así que la cuenta avanza en cualquiera de
/// los dos casos. Sin este límite, las trampas se irían acumulando por todo
/// el mapa partida tras partida.
/// </summary>
public class DeathTrapLifetime : MonoBehaviour
{
    private RoundManager roundManager;
    private int roundsRemaining = 1;

    /// <summary>Llamado justo después de agregarse el componente — cuántas
    /// rondas NUEVAS (contadas desde ahora) tiene que aguantar antes de
    /// autodestruirse.</summary>
    public void Setup(int roundsToSurvive)
    {
        roundsRemaining = Mathf.Max(1, roundsToSurvive);
    }

    private void Awake()
    {
        roundManager = FindObjectOfType<RoundManager>();
        if (roundManager != null) roundManager.OnRoundStarted.AddListener(HandleRoundStarted);
    }

    private void OnDestroy()
    {
        if (roundManager != null) roundManager.OnRoundStarted.RemoveListener(HandleRoundStarted);
    }

    private void HandleRoundStarted(int round)
    {
        roundsRemaining--;
        if (roundsRemaining <= 0) Destroy(gameObject);
    }
}
