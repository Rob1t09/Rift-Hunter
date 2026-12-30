using UnityEngine;

[CreateAssetMenu(fileName = "MeleeWeaponData", menuName = "Rift Hunter/Items/Melee Weapon")]
public class MeleeWeaponData : ItemData
{
    public override ItemType Type => ItemType.Melee;

    [SerializeField] private float damage;
    public float Damage => damage;
    [SerializeField] private float range;
    public float Range => range;
    [SerializeField] private float attackSpeed;
    public float AttackSpeed => attackSpeed;
    [SerializeField] private int arc;
    public int Arc => arc;
    [SerializeField] private float secondaryDamageMultipier;
    public float SecondaryDamageMultiplier => secondaryDamageMultipier;
    [SerializeField] private float attackLockTime;
    public float AttackLockTime => attackLockTime;

    [Header("Vzhled v ruce")]
    [SerializeField] private MeleeType weaponType = MeleeType.OneHandedSword;
    [SerializeField] [Range(1, 5)] private int weaponModel = 1; //5 modelu ma jen Great Sword, ostatni 3
    [SerializeField] [Range(1, 3)] private int weaponColor = 1;

    //stejne se jmenuje prefab i obrazek
    public string ModelName
    {
        get
        {
            string typeName = "ONE HANDED SWORD";
            int maxModel = 3;
            if (weaponType == MeleeType.GreatSword)
            {
                typeName = "GREAT SWORD";
                maxModel = 5;
            }
            else if (weaponType == MeleeType.Hammer)
            {
                typeName = "HAMMER";
            }
            return $"FREE {typeName} {Mathf.Min(weaponModel, maxModel)} COLOR {weaponColor}";
        }
    }
}
