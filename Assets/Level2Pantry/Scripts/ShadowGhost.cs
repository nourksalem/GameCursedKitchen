using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//The Shadow Ghost floats along the narrow wooden pathway of the pantry.
//It inherits from EnemyController, so touching it hurts Mina (damage 2 = one full heart).
//It patrols between point A and point B, and flies at Mina when she enters its area. Mina jumps over it.
public class ShadowGhost : EnemyController
{
    public Transform pointA; //left end of the ghost's area
    public Transform pointB; //right end of the ghost's area
    public float chaseSpeed = 3f; //speed when flying at Mina
    public float whisperDistance = 4f; //a whisper plays when the ghost comes close
    public AudioClip whisperSound;

    private float whisperTimer = 0f;
    private Transform target; //the point the ghost is moving to while patrolling
    private PlayerStats player;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        player = FindObjectOfType<PlayerStats>();
        target = pointB;
    }

    void Update()
    {
        if (player == null) //Mina was destroyed (Game Over)
        {
            return;
        }

        float targetX;
        float speed;

        if (player.isImmune == true)
        {
            //Mina was just hurt: the ghost flies away from her
            if (player.transform.position.x < transform.position.x)
            {
                targetX = pointB.position.x;
            }
            else
            {
                targetX = pointA.position.x;
            }
            speed = maxSpeed;
        }
        else if (player.transform.position.x > pointA.position.x && player.transform.position.x < pointB.position.x)
        {
            //Mina is inside the ghost's area: fly at her
            targetX = player.transform.position.x;
            speed = chaseSpeed;
        }
        else
        {
            //patrol: go to point B, then back to point A
            if (transform.position.x == pointB.position.x)
            {
                target = pointA;
            }
            if (transform.position.x == pointA.position.x)
            {
                target = pointB;
            }
            targetX = target.position.x;
            speed = maxSpeed;
        }

        //never leave the area between point A and point B
        targetX = Mathf.Clamp(targetX, pointA.position.x, pointB.position.x);

        //face the direction it is moving (the picture faces right)
        if (targetX < transform.position.x)
        {
            sr.flipX = true;
        }
        else if (targetX > transform.position.x)
        {
            sr.flipX = false;
        }

        //move towards the target at the same height as point A
        Vector3 targetPosition = new Vector3(targetX, pointA.position.y, 0);
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, speed * Time.deltaTime);

        Whisper();
    }

    void Whisper()
    {
        whisperTimer = whisperTimer - Time.deltaTime;
        if (whisperTimer <= 0 && Vector2.Distance(player.transform.position, transform.position) < whisperDistance)
        {
            AudioManager.Instance.PlayMusicSFX(whisperSound);
            whisperTimer = 4f; //wait 4 seconds before whispering again
        }
    }
}
