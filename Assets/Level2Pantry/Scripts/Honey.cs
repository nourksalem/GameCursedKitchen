using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//The pool of sticky spilled honey. Touching it removes half a heart (damage 1, because 6 health = 3 hearts),
//Mina gets stuck for a moment and is put back before the honey to try the flour sack again.
public class Honey : MonoBehaviour
{
    public int damage = 1; //half a heart
    public Transform respawnPoint; //where Mina starts again (before the honey)
    public float stuckTime = 0.6f;
    public AudioClip honeySound;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            AudioManager.Instance.PlayMusicSFX(honeySound);
            PlayerStats stats = other.GetComponent<PlayerStats>();
            int livesBefore = PlayerStats.lives;
            stats.isImmune = false; //honey always hurts, every time she touches it
            stats.TakeDamage(damage);

            //if that was her last half heart, PlayerStats already sent her back to the checkpoint
            if (PlayerStats.lives == livesBefore)
            {
                StartCoroutine(StuckInHoney(other.gameObject));
            }
        }
    }

    IEnumerator StuckInHoney(GameObject mina)
    {
        //stuck in the honey: Mina can't move
        mina.GetComponent<PlayerController>().enabled = false;
        mina.GetComponent<Rigidbody2D>().velocity = new Vector2(0, 0);
        yield return new WaitForSeconds(stuckTime);

        if (mina != null) //she still exists (not Game Over)
        {
            //back to the start of the honey pool
            mina.transform.position = respawnPoint.position;
            mina.GetComponent<Rigidbody2D>().velocity = new Vector2(0, 0);
            mina.GetComponent<PlayerController>().enabled = true;
        }
    }
}
