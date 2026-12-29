using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

//radky v panelu Player Stats
public enum PlayerStatLine
{
    MeleeDamage,
    MeleeAttackSpeed,
    RangedDamage,
    RangedAttackSpeed,
    Projectiles,
    MaxHealth,
    MoveSpeed,
    DamageReduction,
    ManaGain
}

//ukaze finalni staty hrace, kdyz neni vybrany zadny item
public class PlayerStatsUI : MonoBehaviour
{
    [SerializeField] private PlayerStats stats;
    [SerializeField] private Health health;
    [SerializeField] private PlayerController controller;
    [SerializeField] private StatTooltipUI tooltip;

    [Header("Melee")]
    [SerializeField] private TMP_Text meleeDamageText;
    [SerializeField] private TMP_Text meleeSpeedText;

    [Header("Ranged")]
    [SerializeField] private TMP_Text rangedDamageText;
    [SerializeField] private TMP_Text rangedSpeedText;
    [SerializeField] private TMP_Text projectilesText;

    [Header("Player")]
    [SerializeField] private TMP_Text maxHealthText;
    [SerializeField] private TMP_Text moveSpeedText;
    [SerializeField] private TMP_Text damageReductionText;
    [SerializeField] private TMP_Text manaGainText;

    public void Show(bool isVisible)
    {
        HideSources();
        gameObject.SetActive(isVisible);
        if (isVisible) UpdateTexts();
    }

    //ukaze okenko, odkud se stat bere
    public void ShowSources(PlayerStatLine line, RectTransform row)
    {
        if (tooltip == null) return;

        List<PlayerStats.StatSource> flat = new List<PlayerStats.StatSource>();
        List<PlayerStats.StatSource> percent = new List<PlayerStats.StatSource>();
        string flatFormat = "0.#";

        ItemInstance weapon = stats.Equipment.Melee;
        if (line == PlayerStatLine.RangedDamage || line == PlayerStatLine.RangedAttackSpeed || line == PlayerStatLine.Projectiles)
        {
            weapon = stats.Equipment.Ranged;
        }

        if (line == PlayerStatLine.MeleeDamage || line == PlayerStatLine.RangedDamage)
        {
            flatFormat = "0";
            if (weapon != null)
            {
                flat = stats.GetSources(StatType.Damage, false);
                percent = stats.GetSources(StatType.Damage, true);
                stats.AddSource(flat, stats.GetItemName(weapon), GetWeaponDamage(weapon));
            }
        }
        else if (line == PlayerStatLine.MeleeAttackSpeed || line == PlayerStatLine.RangedAttackSpeed)
        {
            if (weapon != null)
            {
                flat = stats.GetSources(StatType.AttackSpeed, false);
                percent = stats.GetSources(StatType.AttackSpeed, true);
                stats.AddSource(flat, stats.GetItemName(weapon), GetWeaponSpeed(weapon));
            }
        }
        else if (line == PlayerStatLine.Projectiles)
        {
            if (weapon != null) stats.AddSource(flat, stats.GetItemName(weapon), stats.RangedData.NumberOfProjectiles);
        }
        else if (line == PlayerStatLine.MaxHealth)
        {
            flatFormat = "0";
            flat = stats.GetSources(StatType.MaxHealth, false);
            percent = stats.GetSources(StatType.MaxHealth, true);
            stats.AddSource(flat, "Default value", stats.BaseMaxHealth);
        }
        else if (line == PlayerStatLine.MoveSpeed)
        {
            flat = stats.GetSources(StatType.MoveSpeed, false);
            percent = stats.GetSources(StatType.MoveSpeed, true);
            stats.AddSource(flat, "Default value", stats.BaseMoveSpeed);
        }
        else if (line == PlayerStatLine.DamageReduction)
        {
            percent = stats.GetSources(StatType.DamageReduction, true);
        }
        else
        {
            flatFormat = "0%"; //zaklad many je 100 %
            percent = stats.GetSources(StatType.ManaGain, true);
            stats.AddSource(flat, "Default value", 1f);
        }

        tooltip.Show(flat, percent, flatFormat, row);
    }

    public void HideSources()
    {
        if (tooltip != null) tooltip.Hide();
    }

    private float GetWeaponDamage(ItemInstance weapon)
    {
        if (weapon.Data is MeleeWeaponData melee) return melee.Damage * weapon.FlatMultiplier;
        if (weapon.Data is RangedWeaponData ranged) return ranged.Damage * weapon.FlatMultiplier;
        return 0f;
    }

    private float GetWeaponSpeed(ItemInstance weapon)
    {
        if (weapon.Data is MeleeWeaponData melee) return melee.AttackSpeed;
        if (weapon.Data is RangedWeaponData ranged) return ranged.AttackSpeed;
        return 0f;
    }

    private void UpdateTexts()
    {
        //bez zbrane ukaze jen pomlcku
        meleeDamageText.text = "-";
        meleeSpeedText.text = "-";
        if (stats.MeleeData != null)
        {
            meleeDamageText.text = FormatWhole(stats.MeleeDamage);
            meleeSpeedText.text = FormatDecimal(1f / stats.MeleeCooldown);
        }

        rangedDamageText.text = "-";
        rangedSpeedText.text = "-";
        projectilesText.text = "-";
        if (stats.RangedData != null)
        {
            rangedDamageText.text = FormatWhole(stats.RangedDamage);
            rangedSpeedText.text = FormatDecimal(1f / stats.RangedCooldown);
            projectilesText.text = stats.RangedData.NumberOfProjectiles.ToString();
        }

        maxHealthText.text = FormatWhole(health.MaxHealth);
        moveSpeedText.text = FormatDecimal(controller.moveSpeed);
        manaGainText.text = FormatWhole(stats.ManaGainMultiplier * 100f) + "%";

        //prevede delitel damage zpatky na procenta
        float reduction = 0f;
        if (health.dmgDivisor > 0f) reduction = 1f - 1f / health.dmgDivisor;
        damageReductionText.text = FormatWhole(reduction * 100f) + "%";
    }

    private string FormatWhole(float value)
    {
        return Mathf.RoundToInt(value).ToString();
    }

    private string FormatDecimal(float value)
    {
        return value.ToString("0.#", CultureInfo.InvariantCulture);
    }
}
