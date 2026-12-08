using UnityEngine;

public class HealthPickupPart2 : MonoBehaviour
{
    public int healAmount = 2;   // 2 = one full heart

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            PlayerStats stats = FindObjectOfType<PlayerStats>();
            if (stats != null)
            {
                stats.health = stats.health + healAmount;
                if (stats.health > stats.maxHealth)
                {
                    stats.health = stats.maxHealth;
                }
                stats.SendMessage("UpdateHearts");   // refresh the hearts on screen
                Debug.Log("Player Health:" + stats.health.ToString());
            }
            Destroy(this.gameObject);
        }
    }
}
