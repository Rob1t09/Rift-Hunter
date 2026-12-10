using UnityEngine;
using UnityEngine.AI;

public class RangedEnemyAI : EnemyAI
{
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float projectileSpeed = 12f;

    [Header("Kiting Settings")]
    public float kiteRange = 4f;
    public float retreatDistance = 4f;

    private float retreatTimer;
    private float retreatInterval = 0.2f;



    //replacuju casti enemy ai kodu abych vymenil melee attack za ranged attack
    //protoze vetsina kodu by byla stejna
    protected override bool InAttackRange(float distance)
    {
        return base.InAttackRange(distance) && CanSeePlayer();
    }

    protected override void HandleAttack(float distance)
    {
        retreatTimer -= Time.deltaTime;

        if (distance >= kiteRange)
        {
            agent.updateRotation = true;
            base.HandleAttack(distance);
            return;
        }

        if (TryGetRetreatPoint(out Vector3 point))
        {
            agent.updateRotation = false;
            agent.isStopped = false;

            if (retreatTimer <= 0f)
            {
                agent.SetDestination(point);
                retreatTimer = retreatInterval;
            }

            FacePlayer();
            TryAttack();
        }
        else
        {
            agent.updateRotation = true;
            base.HandleAttack(distance);
        }
    }

    private bool TryGetRetreatPoint(out Vector3 point)
    {
        Vector3 direction = transform.position - Player.position;
        direction.y = 0f;
        Vector3 candidate = transform.position + direction.normalized * retreatDistance;
        bool wasHit = NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas);
        bool isFurther = Vector3.Distance(hit.position, Player.position) > Vector3.Distance(transform.position, Player.position);
        point = hit.position;
        return wasHit && isFurther;
    }

    protected override void DoAttack()
    {
        Vector3 direction = (Player.position + Vector3.up) - firePoint.position;
        float drain = 0f;
        if (isCorrupted)
        {
            drain = attackCooldown * manaDrainPS;
        }
        Instantiate(projectilePrefab, firePoint.position, Quaternion.LookRotation(direction)).GetComponent<Projectile>().Init(dmg, projectileSpeed, drain);
    }
}