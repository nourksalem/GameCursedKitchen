using UnityEngine;

// Lab 5 DeadlyDrop pattern used as a safety net: if Mina ever leaves the play area she returns to the last checkpoint
// without losing a heart (the restaurant has no pits).
public class FallRespawnZone : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player")
            FindObjectOfType<Level1LevelManager>().RespawnPlayer();
    }
}
