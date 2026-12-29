using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ItemDetailUI : MonoBehaviour
{
    [SerializeField] private PlayerInventory inventory;

    [SerializeField] private GameObject content;
    [SerializeField] private Image itemIcon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text infoText;

    [SerializeField] private Transform statContainer;
    [SerializeField] private StatRowUI statRowPrefab;

    [SerializeField] private Button actionButton;
    [SerializeField] private TMP_Text actionText;
    [SerializeField] private Button sellButton;

    private class StatLine
    {
        public string label;
        public float value;
        public bool isPercent;
        public bool isBonus;
    }

    private ItemInstance item;

    private void Awake()
    {
        actionButton.onClick.AddListener(OnActionButtonClicked);
        if (sellButton != null) sellButton.onClick.AddListener(OnSellButtonClicked);
    }

    public void Show(ItemInstance newItem)
    {
        item = newItem;
        content.SetActive(item != null);
        if (item == null) return;

        nameText.text = item.Data.DisplayName;
        if (string.IsNullOrEmpty(item.Data.DisplayName)) nameText.text = item.Data.name;

        levelText.text = $"Level {item.Level} - {GetTypeName(item.Data.Type)}";
        itemIcon.sprite = item.Data.Icon;
        itemIcon.enabled = item.Data.Icon != null;

        bool isEquipped = inventory.Equipment.IsEquipped(item);
        UpdateButton(isEquipped);
        BuildStats(isEquipped);
    }

    private void UpdateButton(bool isEquipped)
    {
        infoText.text = "";
        actionButton.interactable = true;
        if (sellButton != null) sellButton.interactable = !isEquipped; //nasazeny item nejde prodat

        if (isEquipped)
        {
            actionText.text = "Unequip";
            infoText.text = "Equipped";
            if (inventory.IsFull)
            {
                actionButton.interactable = false;
                infoText.text = "Inventory is full";
            }
        }
        else
        {
            actionText.text = "Equip";
            if (item.Data.Type == ItemType.Artifact && !inventory.Equipment.HasFreeArtifactSlot())
            {
                actionButton.interactable = false;
                infoText.text = "All 3 artifact slots are full";
            }
        }
    }

    //vypise staty a rozdil proti nasazenemu itemu
    private void BuildStats(bool isEquipped)
    {
        foreach (Transform child in statContainer)
        {
            Destroy(child.gameObject);
        }

        List<StatLine> lines = GetLines(item);
        List<StatLine> equippedLines = null;

        ItemInstance equippedItem = inventory.Equipment.GetEquipped(item.Data.Type);
        if (!isEquipped && equippedItem != null)
        {
            equippedLines = GetLines(equippedItem);

            //staty, ktere novy item nema, ukaze jako 0
            foreach (StatLine equippedLine in equippedLines)
            {
                if (FindLine(lines, equippedLine) == null)
                {
                    AddLine(lines, equippedLine.label, 0f, equippedLine.isPercent, equippedLine.isBonus);
                }
            }
        }

        foreach (StatLine line in lines)
        {
            float difference = 0f;
            if (equippedLines != null)
            {
                difference = line.value;
                StatLine equippedLine = FindLine(equippedLines, line);
                if (equippedLine != null) difference -= equippedLine.value;
            }

            string valueText = FormatValue(line.value, line.isPercent);
            if (line.isBonus && line.value > 0f) valueText = "+" + valueText;

            string differenceText = "";
            if (difference > 0.04f)
            {
                differenceText = "+" + FormatValue(difference, line.isPercent);
            }
            else if (difference < -0.04f)
            {
                differenceText = FormatValue(difference, line.isPercent);
            }

            StatRowUI row = Instantiate(statRowPrefab, statContainer);
            row.Setup(line.label, valueText, differenceText, difference > 0f);
        }
    }

    //da dohromady vsechny staty itemu
    private List<StatLine> GetLines(ItemInstance source)
    {
        List<StatLine> lines = new List<StatLine>();

        if (source.Data is MeleeWeaponData melee)
        {
            AddLine(lines, "Damage", Mathf.Round(melee.Damage * source.FlatMultiplier), false, false);
            AddLine(lines, "Attack Speed", melee.AttackSpeed, false, false);
        }
        else if (source.Data is RangedWeaponData ranged)
        {
            AddLine(lines, "Damage", Mathf.Round(ranged.Damage * source.FlatMultiplier), false, false);
            AddLine(lines, "Attack Speed", ranged.AttackSpeed, false, false);
            AddLine(lines, "Projectiles", ranged.NumberOfProjectiles, false, false);
        }

        if (source.Data.Modifiers == null) return lines;

        foreach (StatModifier modifier in source.Data.Modifiers)
        {
            string label = GetStatName(modifier.Stat);
            float flat = source.GetFlat(modifier);
            float percent = Mathf.Round(source.GetPercent(modifier) * 100f);

            if (modifier.Stat == StatType.MaxHealth || modifier.Stat == StatType.Damage)
            {
                flat = Mathf.Round(flat);
            }

            if (flat != 0f) AddLine(lines, label, flat, false, true);
            if (percent != 0f) AddLine(lines, label, percent, true, true);
        }

        return lines;
    }

    private void AddLine(List<StatLine> lines, string label, float value, bool isPercent, bool isBonus)
    {
        StatLine line = new StatLine();
        line.label = label;
        line.value = value;
        line.isPercent = isPercent;
        line.isBonus = isBonus;
        lines.Add(line);
    }

    private StatLine FindLine(List<StatLine> lines, StatLine wanted)
    {
        foreach (StatLine line in lines)
        {
            if (line.label == wanted.label && line.isPercent == wanted.isPercent && line.isBonus == wanted.isBonus)
            {
                return line;
            }
        }
        return null;
    }

    private string FormatValue(float value, bool isPercent)
    {
        string text = value.ToString("0.#", CultureInfo.InvariantCulture);
        if (isPercent) text += "%";
        return text;
    }

    private string GetTypeName(ItemType type)
    {
        if (type == ItemType.Melee) return "Melee weapon";
        if (type == ItemType.Ranged) return "Ranged weapon";
        return type.ToString();
    }

    private string GetStatName(StatType stat)
    {
        if (stat == StatType.MaxHealth) return "Max Health";
        if (stat == StatType.AttackSpeed) return "Attack Speed";
        if (stat == StatType.MoveSpeed) return "Move Speed";
        if (stat == StatType.DamageReduction) return "Damage Reduction";
        if (stat == StatType.ManaGain) return "Mana Gain";
        return stat.ToString();
    }

    private void OnSellButtonClicked()
    {
        inventory.SellItem(item);
    }

    private void OnActionButtonClicked()
    {
        if (inventory.Equipment.IsEquipped(item))
        {
            inventory.UnequipItem(item);
        }
        else
        {
            inventory.EquipItem(item);
        }
    }
}
