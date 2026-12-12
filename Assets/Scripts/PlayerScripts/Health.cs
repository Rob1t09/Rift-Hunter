using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    public float maxHealth = 100f;
    [SerializeField] private float currentHealth;
    public event Action OnDeath;
    public bool destroyOnDeath = true;
    private bool isDead = false;
    public bool IsDead => isDead;

    public event Action OnHealthChanged;
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;

    void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(float damage)
    {
        if (isDead) return;
        currentHealth -= damage;
        //Debug.Log($"{name} took damage: {damage}\nCurrent Health: {currentHealth}");


        if (currentHealth <= 0)
        {
            isDead = true;
            OnDeath?.Invoke();
            if (destroyOnDeath)
            {
                Destroy(gameObject);
            }
        }
        OnHealthChanged?.Invoke();
    }

    public void SetMaxHealth(float value)
    {
        maxHealth = value;
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke();
    }

    public void Revive()
    {
        isDead = false;
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke();
    }
}
