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


    [SerializeField] private MeleeWeaponData startMelee;
    [SerializeField] private RangedWeaponData startRanged;
    [SerializeField] private ArmorData startArmor;
    [SerializeField] private ArtifactData[] startArtifacts;
    [SerializeField] private int startLevel = 1;

    private void Start()
    {
        if (startMelee != null) Equip(new ItemInstance(startMelee, startLevel));
        if (startRanged != null) Equip(new ItemInstance(startRanged, startLevel));
        if (startArmor != null) Equip(new ItemInstance(startArmor, startLevel));

        if (startArtifacts != null) for (int i = 0; i < startArtifacts.Length; i++)
        {
                if (startArtifacts[i] != null) Equip(new ItemInstance(startArtifacts[i], startLevel));
            }
    }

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
