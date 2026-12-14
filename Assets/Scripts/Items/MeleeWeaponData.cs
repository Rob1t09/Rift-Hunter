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

}
