using UnityEngine;
using UnityEngine.AI;

public class EnemyAI : MonoBehaviour
{
    enum State
    {
        Idle,
        Chase,
        Attack
    }
    State enemyState = State.Idle;

    [Header("Ranges")]
    public float agroRange = 15f;
    public float loseRange = 20f;
    public float attackRange = 2f;

    [Header("Enemy Settings")]
    public float moveSpeed = 3f;
    public float dmg = 10f;
    public float attackCooldown = 1f;
    public float manaReward = 1f;
    public float value = 1f;

    [Header("Detection")]
    [SerializeField] private LayerMask obstacleMask; 
    private float hearingRange = 10f;
    private float memoryTime = 3f; //sec
    private float detectInterval = 0.2f;
    private float seeRange;

    private float corruptionChance = 0.05f;
    protected bool isCorrupted = false;

    //Difficulty Settings - scaling podle difficulty (chci aby vsichni meli stejny)
    private float hpGrowth = 1.3f;
    private float dmgGrowth = 1.2f;
    protected float manaDrainPS = 2f;


    private float stateCooldown = 0.2f;

    private float stateTimer = 0f;
    private float attackTimer = 0f;
    private float detectTimer;
    private float timeSinceSeen;

    //radsi jsem pridal base staty kdybych pustil init vicekrat
    private float baseHealth;
    private float baseDmg;

    private bool playerDetected;
    private Health enemyHealth;

    public Transform Player;
    protected Health playerHealth;
    protected ManaSystem playerMana;
    protected NavMeshAgent agent;
    private NavMeshPath path;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        Player = GameObject.FindGameObjectWithTag("Player").transform;
        playerHealth = Player.GetComponent<Health>();
        playerMana = Player.GetComponent<ManaSystem>();
        enemyHealth = GetComponent<Health>();
        agent.speed = moveSpeed;
        path = new NavMeshPath();
        detectTimer = Random.Range(0f, detectInterval); //at se nedeje vse najednou

        baseHealth = GetComponent<Health>().maxHealth;
        baseDmg = dmg;

        if (Random.value < corruptionChance)
        {
            isCorrupted = true;
            ApplyCorruptedLook();
        }



        enemyHealth.OnDeath += GiveMana;
    }
    private void Update()
    {
        if (playerHealth.IsDead) return;
        if (!agent.isOnNavMesh)
        {
            Debug.LogWarning($"{name} is not on a NavMesh!");
            return;
        }
        //casovace
        stateTimer -= Time.deltaTime;
        attackTimer -= Time.deltaTime;


        Vector3 selfPos = new Vector3(transform.position.x, 0, transform.position.z);
        Vector3 playerPos = new Vector3(Player.position.x, 0, Player.position.z);
        float distance = Vector3.Distance(selfPos, playerPos);

        //detekovani v intervalech, aby se nevolalo kazdy frame
        detectTimer -= Time.deltaTime;
        if (detectTimer <= 0f)
        {
            detectTimer = detectInterval;

            if (enemyState == State.Idle)
            {
                seeRange = agroRange;
            }
            else
            {
                seeRange = loseRange;
            }

            playerDetected = (distance < seeRange && CanSeePlayer()) || (distance < hearingRange && CanHearPlayer());

            if (playerDetected) timeSinceSeen = 0f;
        }
        timeSinceSeen += Time.deltaTime;


        // nastaveni stavu
        if (enemyState == State.Idle)
        {
            if (playerDetected) enemyState = State.Chase;
        }
        else if (distance > loseRange || timeSinceSeen > memoryTime)
        {
            enemyState = State.Idle;
        }

        if (enemyState != State.Idle)
        {
            if (InAttackRange(distance))
            {
                enemyState = State.Attack;
            }
            else
            {
                enemyState = State.Chase;
            }
        }



        //chovani podle stavu
        if (enemyState == State.Idle)
        {
            agent.isStopped = true;
            agent.updateRotation = true;
        }

        if (enemyState == State.Chase && stateTimer <= 0)
        {
            agent.isStopped = false;
            agent.updateRotation = true;
            agent.SetDestination(Player.position);
            stateTimer = stateCooldown;
        }

        if (enemyState == State.Attack)
        {
            HandleAttack(distance);
        }

    }

    protected virtual bool InAttackRange(float distance)
    {
        return distance < attackRange;
    }

    protected virtual void HandleAttack(float distance)
    {
        agent.isStopped = true;
        FacePlayer();
        TryAttack();
    }

    protected void TryAttack()
    {
        if (attackTimer > 0f) return;

        DoAttack();
        attackTimer = attackCooldown;
    }

    protected void FacePlayer()
    {
        Vector3 dir = Player.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;
        Quaternion look = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, 10f * Time.deltaTime);
    }
    

    protected virtual void DoAttack()
    {
        playerHealth.TakeDamage(dmg);
        
        if (isCorrupted)
        {
            playerMana.DrainMana(attackCooldown * manaDrainPS);
        }
    }

    protected bool CanSeePlayer()
    {
        Vector3 eye = transform.position + Vector3.up * 1.5f;
        Vector3 target = Player.position + Vector3.up * 1f;
        bool visible = !Physics.Linecast(eye, target, obstacleMask);
        return visible;
    }

    private bool CanHearPlayer()
    {
        //najde cestu, najde v ni rohy, secte vzdalenost cesty spocitanim vzdalenosti mezi rohama
        if (!agent.CalculatePath(Player.position, path)) return false;
        if (path.status != NavMeshPathStatus.PathComplete) return false;

        Vector3[] corners = path.corners;
        float length = 0f;
        for (int i = 1; i < corners.Length; i++)
        {
            length += Vector3.Distance(corners[i - 1], corners[i]);
        }
        return length <= hearingRange;
    }

    private void GiveMana()
    {
        if (isCorrupted)
        {
            playerMana.AddMana(manaReward * 5);
        }
        else
        {
            playerMana.AddMana(manaReward);
        }
    }

    private void ApplyCorruptedLook()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        foreach (Renderer renderer in renderers)
        {
            Material[] materials = renderer.materials;
            for (int i = 0; i < materials.Length; i++)
            {
                materials[i].HasProperty("_BaseColor");
                materials[i].color *= new Color(0.4f, 0.7f, 1f); // modra/cyan
                materials[i].EnableKeyword("_EMISSION");
                materials[i].SetColor("_EmissionColor", new Color(0f, 2f, 3f)); //zariva cyan
            }
            renderer.materials = materials;
        }
    }

    public void Init(int difficulty)
    {
        if (isCorrupted)
        {
            //o jednu difficulty vic obtizny kdyz corrupted

            enemyHealth.SetMaxHealth(Mathf.RoundToInt(baseHealth * Mathf.Pow(hpGrowth, difficulty)));
            dmg = Mathf.RoundToInt(baseDmg * Mathf.Pow(dmgGrowth, difficulty));
        }
        else
        {
            //zde -1 aby prvni level mel base staty a ne hned scaling

            enemyHealth.SetMaxHealth(Mathf.RoundToInt(baseHealth * Mathf.Pow(hpGrowth, difficulty - 1)));
            dmg = Mathf.RoundToInt(baseDmg * Mathf.Pow(dmgGrowth, difficulty - 1));
        }
    }


}
