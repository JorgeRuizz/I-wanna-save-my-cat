using UnityEngine;
using UnityEngine.UI;

public class SimpleStatBar : MonoBehaviour
{
    [SerializeField] private Image fillImage;
    [SerializeField] private Text label;
    [SerializeField] private string labelPrefix = "Ammo";
    [SerializeField] private int current = 10;
    [SerializeField] private int max = 10;

    private void Start()
    {
        UpdateDisplay();
    }

    public void SetValue(int newCurrent, int newMax)
    {
        current = newCurrent;
        max = newMax;
        UpdateDisplay();
    }

    /// <summary>Para munición sin capacidad máxima (flechas especiales): la barra
    /// se ve llena mientras haya al menos 1, vacía en 0, y el texto no muestra
    /// "/ tope" porque no existe un tope real.</summary>
    public void SetUncapped(int newCurrent)
    {
        current = newCurrent;
        max = -1;
        UpdateDisplay();
    }

    private void UpdateDisplay()
    {
        if (max <= 0)
        {
            if (fillImage != null) fillImage.fillAmount = current > 0 ? 1f : 0f;
            if (label != null) label.text = $"{labelPrefix}: {current}";
            return;
        }

        float pct = (float)current / max;
        if (fillImage != null) fillImage.fillAmount = pct;
        if (label != null) label.text = $"{labelPrefix}: {current} / {max}";
    }
}
