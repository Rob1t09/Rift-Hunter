using UnityEngine;

[System.Serializable]
public class StatModifier
{
    [SerializeField] private StatType stat;
    public StatType Stat => stat;
    [SerializeField] private float flat;
    public float Flat => flat;
    [SerializeField] private float percent;
    public float Percent => percent;
}
