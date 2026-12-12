using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;


public class Rift : MonoBehaviour
{
    public List<EnemyAI> spawnPool = new List<EnemyAI>();
    public int[] spawnValues = new int[3] { 8, 12, 16 };
    public float activationDistance = 10f;
    public GameObject[] StageModels = new GameObject[3];
    private float delayBetweenWaves = 1.5f;
    public CharacterController player;
    public Transform enemiesParent;

    private List<EnemyAI> spawnedWave = new List<EnemyAI>();
    private float spawnRadius = 5f;


    private float stateTimer;
    private float stateCooldown = 0.2f;

    private int difficulty = 1;
    public static event System.Action OnClose;

    enum State
    {
        Inactive,
        WavesActive,
        Closed
    }
    State riftState = State.Inactive;



    private void Awake()
    {
        stateTimer = Random.Range(0f, stateCooldown);

        difficulty = RunSettings.SelectedDifficulty;

        foreach (GameObject child in StageModels)
        {
            child.gameObject.SetActive(false);
        }
    }
    private void Update()
    {
        stateTimer -= Time.deltaTime;

        if (stateTimer <= 0f && riftState == State.Inactive)
        {
            stateTimer = stateCooldown;
            CheckForPlayer();
        }

        if (riftState == State.Closed)
        {
            //pozdejsi zaviraci mechanika
        }
    }

    private void CheckForPlayer()
    {
        if (Vector3.Distance(transform.position, player.transform.position) <= activationDistance)
        {
            riftState = State.WavesActive;
            StartCoroutine(WaveSystem());
        }
    }

    private IEnumerator WaveSystem()
    {
        for (int i = 0; i < spawnValues.Length; i++)
        {
            SpawnWave(spawnValues[i]);
            foreach (GameObject child in StageModels)
            {
                child.gameObject.SetActive(false);
            }
            StageModels[i].SetActive(true);
            yield return new WaitUntil(WaveCleared);
            yield return new WaitForSeconds(delayBetweenWaves);
        }
        foreach (GameObject child in StageModels)
        {
            child.gameObject.SetActive(false);
        }
        riftState = State.Closed;
        OnClose?.Invoke();
    }

    private void SpawnWave(float value)
    {
        int attempt = 0;
        while (value > 0)
        {
            attempt++;
            if (attempt > 100)
            {
                Debug.LogError("Failed to find a valid spawn position after 100 attempts.");
                break;
            }
            EnemyAI chosenEnemy = spawnPool[Random.Range(0, spawnPool.Count)];
            if (chosenEnemy.value > value) continue;
            Vector2 offset = Random.insideUnitCircle * spawnRadius;
            Vector3 candidate = transform.position + new Vector3(offset.x, 0f, offset.y);

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                EnemyAI enemy = Instantiate(chosenEnemy, hit.position, Quaternion.Euler(0, Random.Range(0f, 360f), 0), enemiesParent);
                enemy.Init(difficulty);
                Health enemyHealth = enemy.GetComponent<Health>();
                if (enemyHealth != null)
                {
                    enemyHealth.OnDeath += () => { spawnedWave.Remove(enemy); };
                }
                spawnedWave.Add(enemy);
                value -= chosenEnemy.value;
            }
            else
            {
                Debug.LogWarning("Could not find a valid spawn position for enemy.");
            }
        }
    }

    private bool WaveCleared()
    {
        if (spawnedWave.Count == 0) return true;
        else return false;
    }

    public void Init(CharacterController player, Transform enemiesParent)
    {
        this.player = player;
        this.enemiesParent = enemiesParent;
    }
}
