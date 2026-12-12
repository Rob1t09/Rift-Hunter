using UnityEngine;

[CreateAssetMenu(fileName = "ArmorData", menuName = "Rift Hunter/Items/Armor")]
public class ArmorData : ItemData
{
    public override ItemType Type => ItemType.Armor;
}
