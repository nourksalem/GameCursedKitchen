using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    // Start is called before the first frame update

    public float moveSpeed;
    public float jumpHeight;
    public KeyCode Spacebar;
    public KeyCode L;
    public KeyCode R;
    public KeyCode Down;

    public Transform groundCheck;
    public float groundCheckRadius;
    public LayerMask whatIsGround;
    private bool grounded;
    private bool ducking;

    private Animator anim;
    public AudioClip jumpSound;
    public AudioSource walkSource;


    void Start()
    {
        anim= GetComponent<Animator>();
    }

    // Update is called once per frame
    void Update()
    {

        ducking = Input.GetKey(Down) && grounded;

        if (Input.GetKeyDown(Spacebar) && grounded && !ducking){

            Jump();
        }
        float currentSpeed= ducking ? moveSpeed* 0.5f : moveSpeed;

        if (Input.GetKey(L)){
            GetComponent<Rigidbody2D>().velocity = new Vector2(-moveSpeed, GetComponent<Rigidbody2D>().velocity.y);
        
        if (GetComponent<SpriteRenderer>()!=null){

            GetComponent<SpriteRenderer>().flipX = true;
        }
 
        }
        if (Input.GetKey(R)){

            GetComponent<Rigidbody2D>().velocity = new Vector2(moveSpeed, GetComponent<Rigidbody2D>().velocity.y);

            if (GetComponent<SpriteRenderer>()!=null){

                GetComponent<SpriteRenderer>().flipX = false;
            }
       
        }
        if (!Input.GetKey(L) && !Input.GetKey(R)){

            GetComponent<Rigidbody2D>().velocity = new Vector2(0, GetComponent<Rigidbody2D>().velocity.y);

        }


        anim.SetFloat("Speed", Mathf.Abs(GetComponent<Rigidbody2D>().velocity.x));
        anim.SetFloat("Height", GetComponent<Rigidbody2D>().velocity.y);
        anim.SetBool("Grounded", grounded);
        anim.SetBool("Ducking", ducking);
        if (walkSource != null)   
{
    bool walking = grounded && Mathf.Abs(GetComponent<Rigidbody2D>().velocity.x) > 0.1f;
    if (walking && !walkSource.isPlaying) walkSource.Play();
    if (!walking && walkSource.isPlaying) walkSource.Stop();
}
    
    }

    void Jump(){

        GetComponent<Rigidbody2D>().velocity = new Vector2(GetComponent<Rigidbody2D>().velocity.x, jumpHeight);
        AudioManager.Instance.PlayMusicSFX(jumpSound);
        
    }


    void FixedUpdate(){

        grounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, whatIsGround );

    }
}
