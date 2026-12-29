using System.Collections.Generic;
using UnityEngine;

public class PlayerEquipment : MonoBehaviour
{
    public event System.Action OnEquipmentChanged;
    private ItemInstance melee;
    private ItemInstance ranged;
    private ItemInstance armor;
    private ItemInstance[] artifacts = new ItemInstance[3];

    public ItemInstance Melee => melee;
    public ItemInstance Ranged => ranged;
    public ItemInstance Armor => armor;
    public ItemInstance[] Artifacts => artifacts;

    public bool Equip(ItemInstance item)
    {
        if (item == null || item.Data == null) return false;

        if (item.Data.Type == ItemType.Melee)
        {
            melee = item;
        }
        else if (item.Data.Type == ItemType.Ranged)
        {
            ranged = item;
        }
        else if (item.Data.Type == ItemType.Armor)
        {
            armor = item;
        }
        else if (item.Data.Type == ItemType.Artifact)
        {
            int freeSlot = -1;
            for (int i = 0; i < artifacts.Length; i++)
            {
                if (artifacts[i] == null)
                {
                    freeSlot = i;
                    break;
                }
            }

            if (freeSlot == -1) return false;
            artifacts[freeSlot] = item;
        }
        else
        {
            return false;
        }

        OnEquipmentChanged?.Invoke();
        return true;
    }

    //artefakty maji 3 sloty, proto vraci null
    public ItemInstance GetEquipped(ItemType type)
    {
        if (type == ItemType.Melee) return melee;
        if (type == ItemType.Ranged) return ranged;
        if (type == ItemType.Armor) return armor;
        return null;
    }

    public bool IsEquipped(ItemInstance item)
    {
        return GetAllEquipped().Contains(item);
    }

    public bool HasFreeArtifactSlot()
    {
        foreach (ItemInstance artifact in artifacts)
        {
            if (artifact == null) return true;
        }
        return false;
    }

    public bool Unequip(ItemInstance item)
    {
        if (item == null || !IsEquipped(item)) return false;

        if (melee == item)
        {
            melee = null;
        }
        else if (ranged == item)
        {
            ranged = null;
        }
        else if (armor == item)
        {
            armor = null;
        }
        else
        {
            for (int i = 0; i < artifacts.Length; i++)
            {
                if (artifacts[i] == item) artifacts[i] = null;
            }
        }

        OnEquipmentChanged?.Invoke();
        return true;
    }

    public List<ItemInstance> GetAllEquipped()
    {
        List<ItemInstance> result = new List<ItemInstance>();

        if (melee != null)
        {
            result.Add(melee);
        }
        if (ranged != null)
        {
            result.Add(ranged);
        }
        if (armor != null)
        {
            result.Add(armor);
        }

        for (int i = 0; i < artifacts.Length; i++)
        {
            if (artifacts[i] != null)
            {
                result.Add(artifacts[i]);
            }
        }

        return result;
    }
}
