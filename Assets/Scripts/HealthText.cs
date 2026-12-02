using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Text))]
public class HealthText : MonoBehaviour
{
    [SerializeField] private Health target;

    private Text label;

    private void Awake()
    {
        label = GetComponent<Text>();
    }

    private void Start()
    {
        if (target == null) return;

        target.OnHealthChanged.AddListener(UpdateLabel);
        UpdateLabel(target.CurrentHealth, target.MaxHealth);
    }

    private void OnDisable()
    {
        if (target == null) return;

        target.OnHealthChanged.RemoveListener(UpdateLabel);
    }

    private void UpdateLabel(int current, int max)
    {
        label.text = $"HP: {current} / {max}";
    }
}
