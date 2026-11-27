using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerStats : MonoBehaviour
{
    // Start is called before the first frame update

    public int maxHealth = 6;
    public int health = 6;
    public static int lives = 3;
    public Image heart1;
    public Image heart2;
    public Image heart3;

     public static int score = 0;
     public TextMeshProUGUI scoreUI;

    private float flickerTime = 0f;
    public float flickerDuration = 0.1f;


    private SpriteRenderer sr;
    
    public bool isImmune = false;
    private float immunityTime = 0f;
    public float immunityDuration = 1.5f;



    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        health = maxHealth;
    }

    // Update is called once per frame
    void Update(){
  
        if (isImmune == true){

            
            SpriteFlicker();
            immunityTime = immunityTime + Time.deltaTime;

            if(immunityTime >= immunityDuration){

                isImmune = false;
                sr.enabled= true;

            }

        }

        scoreUI.text = " "+ score;


    }

    void UpdateHearts(){
        heart1.fillAmount = (this.health - 4) /2f;
        heart2.fillAmount = (this.health - 2)/2f;
        heart3.fillAmount =  this.health /2f;

    }

    void SpriteFlicker(){

        if (flickerTime < flickerDuration){

            flickerTime = flickerTime + Time.deltaTime;
        }
        else if (flickerTime >= flickerDuration){

            sr.enabled = !(sr.enabled);
            flickerTime = 0;


        }


    }


     public void TakeDamage(int damage){

        if (isImmune == false){

            health = health - damage;
            UpdateHearts();
            Debug.Log("Damage: " + damage + "Health now: "+ health);

            if(health <0)
            health = 0;

        
            if ( lives > 0 && health == 0 ){

                FindObjectOfType<LevelManager>().RespawnPlayer();
                health = maxHealth;
                UpdateHearts();
                lives--;

            }

            else if (lives == 0 && health == 0 ){
                Debug.Log("GameOver");
                Destroy(this.gameObject);
            }


            Debug.Log("Player Health:" + health.ToString());
            Debug.Log("Player Lives: " + lives.ToString());

            isImmune = true;
            immunityTime = 0f;
            
            }
     }
}







    