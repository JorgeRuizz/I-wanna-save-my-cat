using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Text))]
public class CoinText : MonoBehaviour
{
    private Text label;

    private void Awake()
    {
        label = GetComponent<Text>();
    }

    private void Start()
    {
        Currency.OnChanged.AddListener(UpdateLabel);
        UpdateLabel(Currency.Amount);
    }

    private void OnDisable()
    {
        Currency.OnChanged.RemoveListener(UpdateLabel);
    }

    private void UpdateLabel(int amount)
    {
        label.text = $"{amount}";
    }
}
