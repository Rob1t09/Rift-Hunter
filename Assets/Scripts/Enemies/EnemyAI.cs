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

    private float corruptionChance = 0.05f;
    private bool isCorrupted = false;

    //Difficulty Settings - scaling podle difficulty (chci aby vsichni meli stejny)
    private float hpGrowth = 1.3f;
    private float dmgGrowth = 1.2f;
    private float manaDrainPS = 2f;


    private float stateCooldown = 0.2f;

    private float stateTimer = 0f;
    private float attackTimer = 0f;

    //radsi jsem pridal base staty kdybych pustil init vicekrat
    private float baseHealth;
    private float baseDmg;


    private Health enemyHealth;

    public Transform Player;
    private Health playerHealth;
    private ManaSystem playerMana;
    NavMeshAgent agent;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        Player = GameObject.FindGameObjectWithTag("Player").transform;
        playerHealth = Player.GetComponent<Health>();
        playerMana = Player.GetComponent<ManaSystem>();
        enemyHealth = GetComponent<Health>();
        agent.speed = moveSpeed;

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

        //nastaveni stavu
        if (distance < agroRange)
        {
            enemyState = State.Chase;
        }

        if (distance > loseRange)
        {
            enemyState = State.Idle;
        }

        if (distance < attackRange)
        {
            enemyState = State.Attack;
        }




        //chovani podle stavu
        if (enemyState == State.Idle)
        {
            agent.isStopped = true;
        }

        if (enemyState == State.Chase && stateTimer <= 0)
        {
            agent.isStopped = false;
            agent.SetDestination(Player.position);
            stateTimer = stateCooldown;
        }

        if (enemyState == State.Attack)
        {
            agent.isStopped = true;
            if (attackTimer <= 0)
            {
                playerHealth.TakeDamage(dmg);
                attackTimer = attackCooldown;
                if (isCorrupted)
                {
                    playerMana.DrainMana(attackCooldown * manaDrainPS);
                }
            }
        }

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
