using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//The archway to the garden. It only works once the Enchanted Sugar has been collected.
public class LevelExit : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            if (Inventory.ingredients[1] == true)
            {
                FindObjectOfType<Level2Manager>().LevelComplete();
            }
            else
            {
                FindObjectOfType<Level2Manager>().ShowHint("You still need the Enchanted Sugar!");
            }
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.tag == "Player" && Inventory.ingredients[1] == false)
        {
            FindObjectOfType<Level2Manager>().ShowHint("");
        }
    }
}
