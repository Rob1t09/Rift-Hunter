using UnityEngine;
using System.Collections.Generic;

public class PlayerStats : MonoBehaviour
{
    //odkud se stat bere a kolik prida
    public class StatSource
    {
        public string name;
        public float value;
    }

    PlayerEquipment equipment;
    Health health;
    PlayerController controller;
    ManaSystem mana;

    [SerializeField] private float maxDamageReduction = 0.8f; //0.8 = 80 %

    private int baseMaxHealth;
    private float baseMoveSpeed;

    public MeleeWeaponData MeleeData { get; private set; }
    public RangedWeaponData RangedData { get; private set; }
    public PlayerEquipment Equipment => equipment;
    public float BaseMaxHealth => baseMaxHealth;
    public float BaseMoveSpeed => baseMoveSpeed;
    public float MeleeDamage { get; private set; }
    public float MeleeCooldown { get; private set; }
    public float RangedDamage { get; private set; }
    public float RangedCooldown { get; private set; }
    public float ManaGainMultiplier { get; private set; } = 1f;

    private void Awake()
    {
        equipment = GetComponent<PlayerEquipment>();
        health = GetComponent<Health>();
        controller = GetComponent<PlayerController>();
        mana = GetComponent<ManaSystem>();

        if (health != null) baseMaxHealth = Mathf.RoundToInt(health.maxHealth);
        if (controller != null) baseMoveSpeed = controller.moveSpeed;

        
    }

    private void OnEnable()
    {
        equipment.OnEquipmentChanged += Recalculate;
    }
    private void OnDisable()
    {
        equipment.OnEquipmentChanged -= Recalculate;
    }

    private void Recalculate()
    {
        float maxHealth = (baseMaxHealth + SumFlat(StatType.MaxHealth)) * (1f + SumPercent(StatType.MaxHealth));
        float moveSpeed = (baseMoveSpeed + SumFlat(StatType.MoveSpeed)) * (1f + SumPercent(StatType.MoveSpeed));
        //12 % reduction = hrac dostane 88 % damage
        float damageReduction = Mathf.Min(SumPercent(StatType.DamageReduction), maxDamageReduction);
        float damageDivisor = 1f / (1f - damageReduction);
        ManaGainMultiplier = 1f + SumPercent(StatType.ManaGain);
        if (equipment.Melee != null)
        {
            MeleeData = equipment.Melee.Data as MeleeWeaponData;
            MeleeDamage = (MeleeData.Damage * equipment.Melee.FlatMultiplier + SumFlat(StatType.Damage)) * (1f + SumPercent(StatType.Damage));
            float attacksPerSecond = (MeleeData.AttackSpeed + SumFlat(StatType.AttackSpeed)) * (1f + SumPercent(StatType.AttackSpeed));
            if (attacksPerSecond > 0) MeleeCooldown = 1f / attacksPerSecond;
            else MeleeCooldown = 9999f;
        }
        else
        {
            MeleeData = null;
            MeleeDamage = 0f;
            MeleeCooldown = 9999f;
        }

        if (equipment.Ranged != null)
        {
            RangedData = equipment.Ranged.Data as RangedWeaponData;
            RangedDamage = (RangedData.Damage * equipment.Ranged.FlatMultiplier + SumFlat(StatType.Damage)) * (1f + SumPercent(StatType.Damage));
            float attacksPerSecond = (RangedData.AttackSpeed + SumFlat(StatType.AttackSpeed)) * (1f + SumPercent(StatType.AttackSpeed));
            if (attacksPerSecond > 0) RangedCooldown = 1f / attacksPerSecond;
            else RangedCooldown = 9999f;
        }
        else
        {
            RangedData = null;
            RangedDamage = 0f;
            RangedCooldown = 9999f;
        }


        if (health != null)
        {
            health.UpdateMaxHealth(maxHealth);
            health.dmgDivisor = damageDivisor;
        }
        if (controller != null) controller.moveSpeed = moveSpeed;
        if (mana != null)  mana.gainMultiplier = ManaGainMultiplier;
        
    }

    private float SumFlat(StatType stat)
    {
        float flat = 0;
        foreach(ItemInstance item in equipment.GetAllEquipped())
        {
            List<StatModifier> modifiers = item.Data.Modifiers;
            foreach(StatModifier modifier in modifiers)
            {
                if (modifier.Stat == stat)
                {
                    flat += item.GetFlat(modifier);
                }
            }
        }
        return flat;
    }

    private float SumPercent(StatType stat)
    {
        float percent = 0;
        foreach (ItemInstance item in equipment.GetAllEquipped())
        {
            List<StatModifier> modifiers = item.Data.Modifiers;
            foreach (StatModifier modifier in modifiers)
            {
                if (modifier.Stat == stat)
                {
                    percent += item.GetPercent(modifier);
                }
            }
        }
        return percent;
    }

    //vsechny nasazene itemy, ktere pridavaji tenhle stat
    public List<StatSource> GetSources(StatType stat, bool isPercent)
    {
        List<StatSource> sources = new List<StatSource>();
        foreach (ItemInstance item in equipment.GetAllEquipped())
        {
            float value = 0f;
            foreach (StatModifier modifier in item.Data.Modifiers)
            {
                if (modifier.Stat != stat) continue;

                if (isPercent)
                {
                    value += item.GetPercent(modifier);
                }
                else
                {
                    value += item.GetFlat(modifier);
                }
            }

            if (value != 0f) AddSource(sources, GetItemName(item), value);
        }
        return sources;
    }

    public void AddSource(List<StatSource> sources, string sourceName, float value)
    {
        StatSource source = new StatSource();
        source.name = sourceName;
        source.value = value;
        sources.Add(source);
    }

    public string GetItemName(ItemInstance item)
    {
        if (string.IsNullOrEmpty(item.Data.DisplayName)) return item.Data.name;
        return item.Data.DisplayName;
    }


}
