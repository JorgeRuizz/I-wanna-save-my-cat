using UnityEngine;
using UnityEngine.UI;

public class RoundUI : MonoBehaviour
{
    [SerializeField] private RoundManager roundManager;
    [SerializeField] private Text statusText;
    [SerializeField] private float statusMessageDuration = 2f;

    private float statusTimer;

    private void Start()
    {
        if (roundManager == null) return;

        roundManager.OnRoundStarted.AddListener(HandleRoundStarted);
        roundManager.OnRoundCleared.AddListener(HandleRoundCleared);
        roundManager.OnRoomCleared.AddListener(HandleRoomCleared);

        SetStatus("");
    }

    private void Update()
    {
        if (statusTimer > 0f)
        {
            statusTimer -= Time.deltaTime;
            if (statusTimer <= 0f) SetStatus("");
        }
    }

    private void HandleRoundStarted(int round)
    {
        SetStatus($"¡Ronda {round}!", statusMessageDuration);
    }

    private void HandleRoundCleared(int round)
    {
        SetStatus($"Ronda {round} completada", statusMessageDuration);
    }

    private void HandleRoomCleared()
    {
        SetStatus("¡Sala completada!", 0f);
    }

    private void SetStatus(string message, float duration = 0f)
    {
        if (statusText == null) return;
        statusText.text = message;
        statusTimer = duration;
    }
}
