using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    public float maxHealth = 100f;
    float currentHealth;
    public event Action OnDeath;
    public bool destroyOnDeath = true;
    private bool isDead = false;
    public bool IsDead => isDead;

    void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(float damage)
    {
        if (isDead) return;
        currentHealth -= damage;
        Debug.Log($"{name} took damage: {damage}\nCurrent Health: {currentHealth}");


        if (currentHealth <= 0)
        {
            isDead = true;
            OnDeath?.Invoke();
            if (destroyOnDeath)
            {
                Destroy(gameObject);
            }
            else
            {
                
            }
            
        }
    }

    public void SetMaxHealth(float value)
    {
        maxHealth = value;
        currentHealth = maxHealth;
    }

    public void Revive()
    {
        isDead = false;
        currentHealth = maxHealth;
    }
}
