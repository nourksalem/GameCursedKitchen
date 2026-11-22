using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BreakableRock : MonoBehaviour
{
    // Start is called before the first frame update

    private SpriteRenderer sr;

    public Sprite[] crackStages;


    public float breakDelay = 0.5f;
    private Sprite originalSprite;
    private Collider2D col;
    private bool breaking = false;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        originalSprite = sr.sprite;
       

    }

    // Update is called once per frame

    void OnCollisionEnter2D(Collision2D other){

        if (!breaking && other.gameObject.tag == "Player" && other.GetContact(0).point.y > transform.position.y){

        breaking = true;

        StartCoroutine(Crumble());


        }
    }

    IEnumerator Crumble(){

        float step = breakDelay / crackStages.Length;

        foreach (Sprite stage in crackStages){
            sr.sprite = stage;
            yield return new WaitForSeconds(step);
        }

        Break();

    }
    void Break()
    {
    sr.enabled = false;
    col.enabled = false;
    }    


    public void ResetRock(){


        StopAllCoroutines();

        CancelInvoke();
        breaking = false;
        sr.sprite= originalSprite;
        sr.enabled = true;
        col.enabled = true;


    }

}
