using UnityEngine;

public class ItemInstance
{
    public const int MaxLevel = 15;
    private const float FlatGrowth = 1.15f;
    private const float PercentGrowth = 1.08f;

    public ItemData Data { get; private set; }
    public int Level { get; private set; }
    public bool IsNew { get; set; } //hrac na item jeste neklikl

    public ItemInstance(ItemData data, int level)
    {
        Data = data;
        Level = Mathf.Clamp(level, 1, MaxLevel);
    }

    public float FlatMultiplier => Mathf.Pow(FlatGrowth, Level - 1);
    public float PercentMultiplier => Mathf.Pow(PercentGrowth, Level - 1);

    public float GetFlat(StatModifier modifier)
    {
        return modifier.Flat * FlatMultiplier;
    }

    public float GetPercent(StatModifier modifier)
    {
        return modifier.Percent * PercentMultiplier;
    }
}