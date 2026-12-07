using UnityEngine;

// Lab 5 Level1Checkpoint: a trigger that becomes the Level1LevelManager's CurrentCheckpoint. Its position is the safe respawn point.
public class Level1Checkpoint : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player")
            FindObjectOfType<Level1LevelManager>().CurrentCheckpoint = this.gameObject;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 1f, 0.5f, 0.8f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.4f, 0.4f);
    }
}
