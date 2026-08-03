using System.Collections;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] GameObject enemyPrefab;
    [SerializeField] int enemiesPerWave = 5;
    [SerializeField] float spawnInterval = 1.5f;
    [SerializeField] float timeBetweenWaves = 6f;
    [SerializeField] Transform enemiesParent;

    IEnumerator Start()
    {
        while (true)
        {
            for (int i = 0; i < enemiesPerWave; i++)
            {
                Instantiate(enemyPrefab, transform.position, transform.rotation, enemiesParent);
                yield return new WaitForSeconds(spawnInterval);
            }
            yield return new WaitForSeconds(timeBetweenWaves);
        }
    }
}
