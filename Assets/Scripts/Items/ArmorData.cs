using UnityEngine;

[CreateAssetMenu(fileName = "ArmorData", menuName = "Rift Hunter/Items/Armor")]
public class ArmorData : ItemData
{
    public override ItemType Type => ItemType.Armor;

    [Header("Vzhled na hracovi")]
    [SerializeField]
    [Range(1, 6)]
    private int armorSet = 1;
    public int ArmorSet => armorSet;
    [SerializeField]
    [Range(1, 3)]
    private int armorColor = 1;
    public int ArmorColor => armorColor;
}
