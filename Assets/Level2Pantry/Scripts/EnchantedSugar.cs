using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//The Enchanted Sugar (ingredient 2 of 5). Mina collects it automatically when she touches it.
//It is saved in the group's Inventory, so slot 2 of the ingredients bar lights up.
public class EnchantedSugar : MonoBehaviour
{
    public AudioClip collectSound;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            Inventory.ingredients[1] = true;
            AudioManager.Instance.PlayMusicSFX(collectSound);
            FindObjectOfType<Level2Manager>().SugarCollected();
            Destroy(gameObject);
        }
    }
}
