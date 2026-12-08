using UnityEngine;

public class ChefTrapPart2 : MonoBehaviour
{
    public int damage = 1;
    public float lifeTime = 5f;

    void Start()
    {
        Destroy(this.gameObject, lifeTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            PlayerStats stats = FindObjectOfType<PlayerStats>();
            if (stats != null)
            {
                stats.TakeDamage(damage);
            }
            Destroy(this.gameObject);
        }
        else if (other.gameObject.layer == LayerMask.NameToLayer("Ground"))
        {
            // hit the floor
            Destroy(this.gameObject);
        }
    }
}
