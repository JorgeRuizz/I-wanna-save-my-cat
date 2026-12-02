using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Barra de progreso de la ronda actual — arranca en 0 al inicio de cada
/// ronda y se llena hasta 100% a medida que le sacás vida a los goblins que
/// van a salir esa ronda (`WaveManager.DamageDealtThisRound` sobre
/// `WaveManager.RoundTotalEnemyHealth`, calculado una sola vez al arrancar
/// la ronda — cantidad de goblins × vida de cada uno según la ronda). No es
/// por cantidad de goblins muertos, es por vida real sacada — un golpe que
/// remata con exceso no hace que la barra se pase de la cuenta (ver
/// WaveManager.HandleGoblinHealthChanged).
///
/// Reemplaza al viejo texto fijo "Ronda N" que quedaba pegado en el centro
/// de la pantalla todo el tiempo (se sacó de RoundUI.cs) — el número de
/// ronda ahora solo aparece como mensaje transitorio al empezar/completar
/// una ronda (RoundUI.statusText), no como algo siempre visible.
/// </summary>
public class RoundProgressUI : MonoBehaviour
{
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private Image fillImage;
    [SerializeField] private Text roundNumberText;

    [SerializeField] private Color fillColor = new Color32(0xA7, 0xF9, 0xFE, 0xFF);

    [Header("Referencias (se autocompletan solas si las dejás en None)")]
    [SerializeField] private RoundManager roundManager;

    private void Awake()
    {
        if (waveManager == null) waveManager = FindObjectOfType<WaveManager>();
        if (roundManager == null) roundManager = FindObjectOfType<RoundManager>();
        if (fillImage != null) fillImage.color = fillColor;
    }

    private void Update()
    {
        if (waveManager == null) return;

        if (fillImage != null)
        {
            int total = waveManager.RoundTotalEnemyHealth;
            fillImage.fillAmount = total > 0 ? Mathf.Clamp01((float)waveManager.DamageDealtThisRound / total) : 0f;
        }

        if (roundNumberText != null && roundManager != null)
        {
            roundNumberText.text = $"Ronda {roundManager.CurrentRound}";
        }
    }
}
