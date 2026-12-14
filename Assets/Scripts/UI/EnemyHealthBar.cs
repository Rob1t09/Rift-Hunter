using UnityEngine;
using UnityEngine.UI;

public class EnemyHealthBar : MonoBehaviour
{
    [SerializeField] private Image fill;
    Health health;

    private void Awake()
    {
        health = GetComponentInParent<Health>();
    }
    private void OnEnable()
    {
        health.OnHealthChanged += UpdateBar;
    }
    private void OnDisable()
    {
        health.OnHealthChanged -= UpdateBar;
    }

    private void UpdateBar()
    {
        fill.fillAmount = health.CurrentHealth/health.MaxHealth;
    }
    private void Start()
    {
        UpdateBar();
    }
}
