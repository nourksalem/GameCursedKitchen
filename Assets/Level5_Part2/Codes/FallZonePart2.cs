using UnityEngine;

// Put this on an invisible trigger box under the fake floor.
// When Mina falls into it she loses health and goes back to the checkpoint.
public class FallZonePart2 : MonoBehaviour
{
    public int damage = 1;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            // lose health (team script)
            PlayerStats stats = FindObjectOfType<PlayerStats>();
            if (stats != null)
            {
                stats.TakeDamage(damage);
            }

            // go back to the checkpoint (team script)
            LevelManager manager = FindObjectOfType<LevelManager>();
            if (manager != null)
            {
                manager.RespawnPlayer();
            }
        }
    }
}
