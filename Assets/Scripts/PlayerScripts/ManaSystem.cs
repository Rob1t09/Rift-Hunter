using System;
using UnityEngine;

public class ManaSystem : MonoBehaviour
{
    public float maxMana = 100f;
    [SerializeField] private float currentMana;
    public event Action OnManaChanged;
    public float gainMultiplier = 1f;
    public float CurrentMana => currentMana;
    public float MaxMana => maxMana;


    void Awake()
    {
        currentMana = 0;
    }

    public void AddMana(float amount)
    {
        currentMana += (amount * gainMultiplier);
        if (currentMana > maxMana)
        {
            currentMana = maxMana;
        }

        OnManaChanged?.Invoke();
    }

    public bool UseMana(float amount)
    {
        if (currentMana >= amount)
        {
            currentMana -= amount;
            OnManaChanged?.Invoke();
            return true;
        }
        else
        {
            return false;
        }
    }

    public void DrainMana(float amount)
    {
        currentMana -= amount;
        if (currentMana < 0)
        {
            currentMana = 0;
        }
        OnManaChanged?.Invoke();
    }
}
