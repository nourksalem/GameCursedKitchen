using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DeadlyDrop : MonoBehaviour
{
    // Start is called before the first frame update
    int damage = 1;
    void OnTriggerEnter2D(Collider2D other){

        if(other.tag == "Player"){

            FindObjectOfType<LevelManager>().RespawnPlayer();
            FindObjectOfType<PlayerStats>().TakeDamage(damage);

        }


    }

}
