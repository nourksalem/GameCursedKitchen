using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//The unstable flour sack: it crumbles the moment Mina lands on it, so she must quickly jump to the shelf ledge.
public class CollapsingFlourSack : MonoBehaviour
{
    public Sprite fullSack;
    public Sprite crackedSack;
    public Sprite burstingSack;
    public Sprite emptySack;
    public float crumbleDelay = 0.5f; //how long Mina can stand on it
    public float respawnTime = 3f; //the sack comes back so the player can try again
    public AudioClip crumbleSound;

    private SpriteRenderer sr;
    private BoxCollider2D box;
    private bool collapsing = false;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        box = GetComponent<BoxCollider2D>();
    }

    void OnCollisionEnter2D(Collision2D other)
    {
        //only when Mina lands on top of it (she is higher than the sack)
        if (other.gameObject.tag == "Player" && collapsing == false && other.transform.position.y > transform.position.y + 1.2f)
        {
            StartCoroutine(Collapse());
        }
    }

    IEnumerator Collapse()
    {
        collapsing = true;
        sr.sprite = crackedSack; //cracks appear
        AudioManager.Instance.PlayMusicSFX(crumbleSound);
        yield return new WaitForSeconds(crumbleDelay);

        sr.sprite = burstingSack; //bursts into a cloud of flour
        box.enabled = false; //Mina falls through
        yield return new WaitForSeconds(0.3f);

        sr.sprite = emptySack;
        yield return new WaitForSeconds(respawnTime);

        //the sack comes back
        sr.sprite = fullSack;
        box.enabled = true;
        collapsing = false;
    }
}
