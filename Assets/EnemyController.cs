using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyController : MonoBehaviour
{
    // Start is called before the first frame update

    public float maxSpeed = 2;
    public int damage = 1;
    public int health = 3;
    public SpriteRenderer sr;




    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
    }


    public void Flip(){

        sr.flipX = !sr.flipX;


    }
    

    void OnTriggerEnter2D(Collider2D other){

        if (other.tag == "Player"){

            FindObjectOfType<PlayerStats>().TakeDamage(damage);
            Flip();

        }
        else if (other.tag == "MothWall"){
            Flip();
        }


    }
    
    public void EnemyTakeDamage(int damage){

        Debug.Log("Enemy health before: "+ health+ "damage: "+ damage);
        health -= damage;
        
        if (health <= 0){
            health = 0;
        }
        if (health == 0){
            Debug.Log("Enemy Finished");
            Destroy(gameObject);
        }
    }
}
