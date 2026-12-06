using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//An invisible area that shows a short tip on the screen while Mina is inside it.
public class HintTrigger : MonoBehaviour
{
    public string message;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            FindObjectOfType<Level2Manager>().ShowHint(message);
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            FindObjectOfType<Level2Manager>().ShowHint("");
        }
    }
}
