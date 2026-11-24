using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpawnMoth : MonoBehaviour
{
    // Start is called before the first frame update


    public Transform enemy;
    public Transform spawnPoint;

   



    void RespawnEnemy()
    {
        
          Instantiate (enemy, spawnPoint.transform.position, spawnPoint.transform.rotation);
        
    }
    void OnTriggerEnter2D(Collider2D other){

        if (other.gameObject.tag == "Player"){
            RespawnEnemy();
        }

    }


}
