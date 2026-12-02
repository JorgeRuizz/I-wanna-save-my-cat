using UnityEngine;

public class RoundHealReset : MonoBehaviour
{
    [SerializeField] private RoundManager roundManager;
    [SerializeField] private Health playerHealth;
    [SerializeField] private string energyCenterTag = "EnergyCenter";

    private void Start()
    {
        if (roundManager != null)
        {
            roundManager.OnRoundStarted.AddListener(HandleRoundStarted);
            roundManager.OnRoundResumed.AddListener(HandleRoundStarted);
        }
    }

    private void HandleRoundStarted(int round)
    {
        ReviveAndHeal(playerHealth);

        foreach (GameObject center in GameObject.FindGameObjectsWithTag(energyCenterTag))
        {
            ReviveAndHeal(center.GetComponent<Health>());
        }
    }

    private void ReviveAndHeal(Health health)
    {
        if (health == null) return;

        health.ReviveFull();

        Targetable targetable = health.GetComponent<Targetable>();
        if (targetable == null) return;

        // El respawn del jugador reanuda la ronda y llega a este reset. Un
        // Centro dentro de un libro sigue vivo, pero su Targetable debe
        // permanecer apagado junto con sus sprites y colliders hasta que el
        // jugador lo saque con la opción explícita de salir.
        EnergyCenterEffects center = health.GetComponent<EnergyCenterEffects>();
        targetable.enabled = center == null || !center.IsBookReadingAbsorbed;
    }
}
