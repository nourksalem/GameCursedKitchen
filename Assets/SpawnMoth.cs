using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpawnMoth : MonoBehaviour
{
    public Transform enemy;
    public Transform spawnPoint;
    public int maxMoths = 3;
    public float timeBetweenMoths = 3f;

    private int spawnedCount = 0;
    private bool spawning = false;

    IEnumerator SpawnMoths()
    {
        spawning = true;

        while (spawnedCount < maxMoths)
        {
            Instantiate(enemy, spawnPoint.transform.position, spawnPoint.transform.rotation);
            spawnedCount++;
            yield return new WaitForSeconds(timeBetweenMoths);
        }

        spawning = false;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.tag == "Player" && spawning == false && spawnedCount < maxMoths)
        {
            StartCoroutine(SpawnMoths());
        }
    }
}