using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

public class SpawnPoint : MonoBehaviour
{
    public float value = 10f;
    public float spawnRadius = 2f;
    public List<EnemyAI> spawnableEnemies = new List<EnemyAI>();


    public void Spawn(Transform enemiesParent, int difficulty)
    {
        List<EnemyAI> possibleEnemies = spawnableEnemies.OrderBy(r => Random.value).Where(e => e.value <= value).ToList();
        EnemyAI chosenEnemy = possibleEnemies.FirstOrDefault();

        if (chosenEnemy == null )
        {
            Debug.LogWarning("chosen enemy je null");
            return;
        }
        int amount = Mathf.FloorToInt(value / chosenEnemy.value);
        for(int i = 0; i < amount; i++)
        {
            for (int j = 0; j < 10; j++)
            {
                Vector2 offset = Random.insideUnitCircle * spawnRadius;
                Vector3 candidate = transform.position + new Vector3(offset.x, 0f, offset.y);

                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1f, NavMesh.AllAreas))
                {
                    EnemyAI enemy = Instantiate(chosenEnemy, hit.position, Quaternion.Euler(0, Random.Range(0f, 360f), 0), enemiesParent);
                    enemy.Init(difficulty);
                    break;
                }
            }
            
        }

    }
}
