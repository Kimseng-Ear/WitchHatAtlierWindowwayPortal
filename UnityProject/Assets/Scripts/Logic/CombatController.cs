using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class CombatController : MonoBehaviour
{
    public static CombatController Instance;

    [Header("Spawn Settings")]
    public GameObject enemyPrefab;
    public Transform[] spawnPoints;
    public float spawnInterval = 5f;
    
    [Header("Game State")]
    public int score = 0;
    public int currentWave = 1;
    public bool isCombatActive = false;

    void Awake()
    {
        Instance = this;
    }

    public void StartCombat()
    {
        isCombatActive = true;
        StartCoroutine(SpawnRoutine());
    }

    private IEnumerator SpawnRoutine()
    {
        while (isCombatActive)
        {
            SpawnEnemy();
            yield return new WaitForSeconds(spawnInterval / currentWave);
        }
    }

    void SpawnEnemy()
    {
        if (spawnPoints.Length == 0) return;
        
        int index = Random.Range(0, spawnPoints.Length);
        Instantiate(enemyPrefab, spawnPoints[index].position, Quaternion.identity);
    }

    public void OnEnemyDefeated()
    {
        score += 100 * currentWave;
        if (score > currentWave * 1000)
        {
            currentWave++;
            Debug.Log($"Wave {currentWave} Started!");
        }
    }

    public void StopCombat()
    {
        isCombatActive = false;
        StopAllCoroutines();
    }
}
