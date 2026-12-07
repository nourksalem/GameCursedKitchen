using UnityEngine;

// Lab 5 hazard trigger (DeadlyDrop) + Lab 6 TakeDamage: the glowing purple puddle.
// Only OnTriggerEnter2D deals damage, so each distinct touch costs half a heart; standing in it does not drain hearts.
public class SpillHazard : MonoBehaviour
{
    public int damage = 1; //in half hearts (Level1PlayerStats counts health in halves)

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player")
            FindObjectOfType<Level1PlayerStats>().TakeDamage(damage);
    }
}
