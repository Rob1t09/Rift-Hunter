using UnityEngine;

[CreateAssetMenu(fileName = "RangedWeaponData", menuName = "Rift Hunter/Items/Ranged Weapon")]
public class RangedWeaponData : ItemData
{
    public override ItemType Type => ItemType.Ranged;

    [SerializeField] private float damage;
    public float Damage => damage;
    [SerializeField] private float attackSpeed;
    public float AttackSpeed => attackSpeed;
    [SerializeField] private Projectile projectilePrefab;
    public Projectile ProjectilePrefab => projectilePrefab;
    [SerializeField] private int numberOfProjectiles;
    public int NumberOfProjectiles => numberOfProjectiles;
    [SerializeField] private float projectileSpeed;
    public float ProjectileSpeed => projectileSpeed;
    [SerializeField] private int spreadAngle;
    public float SpreadAngle => spreadAngle;
    [SerializeField] private float attackLockTime;
    public float AttackLockTime => attackLockTime;
}
