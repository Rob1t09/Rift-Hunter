using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIHealth : MonoBehaviour
{
    [SerializeField] private Health health;
    [SerializeField] private Image healthBar;
    [SerializeField] TMP_Text text;

    private void Start() { UpdateUI(); }
    private void OnEnable() { health.OnHealthChanged += UpdateUI; }
    private void OnDisable() { health.OnHealthChanged -= UpdateUI; }

    private void UpdateUI()
    {
        float fillAmount = health.CurrentHealth / health.MaxHealth;
        healthBar.fillAmount = fillAmount;
        text.text = $"{Mathf.CeilToInt(health.CurrentHealth)}/{Mathf.CeilToInt(health.MaxHealth)}";
    }

}
