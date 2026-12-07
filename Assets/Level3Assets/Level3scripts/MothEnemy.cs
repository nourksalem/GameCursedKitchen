using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MothEnemy : EnemyController
{
    // Start is called before the first frame update

    public float highY;
    public float lowY;
    private bool flyingHigh = true;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        sr.flipX = false;

         flyingHigh = transform.position.y > (highY + lowY)/2;
        
    }

    void FixedUpdate(){

        float targetY;

        if(flyingHigh == true)
            targetY= highY;
        else
            targetY = lowY;


            float ySpeed = (targetY - transform.position.y) * 3f;

            if (sr.flipX == true){
                GetComponent<Rigidbody2D>().velocity = new Vector2(-maxSpeed, ySpeed);
            }
            else{
                GetComponent<Rigidbody2D>().velocity = new Vector2(maxSpeed, ySpeed);
            }

    }


    void OnTriggerEnter2D(Collider2D other){

        if( other.tag == "Player"){

            FindObjectOfType<PlayerStats>().TakeDamage(damage);

        }
        else if (other.tag == "MothWall"){

            Flip();
            flyingHigh = !flyingHigh;
        }


    }

    
}
