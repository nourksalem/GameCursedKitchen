using UnityEngine;

// Put this on the Key. Mina stands next to it and presses E to pick it up.
// The key then shows in the tools box at the top of the screen.
public class KeyPart2 : MonoBehaviour
{
    public static bool hasKey = false;   // static = other scripts can read it (like PlayerStats.lives)

    public GameObject keyIcon;           // the key picture in the tools box (hidden at the start)
    public KeyCode useKey = KeyCode.E;
    private bool playerNear = false;

    void Update()
    {
        if (playerNear == true && Input.GetKeyDown(useKey))
        {
            hasKey = true;
            if (keyIcon != null)
            {
                keyIcon.SetActive(true);
            }
            Debug.Log("Mina got the key!");
            Destroy(this.gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            playerNear = true;
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            playerNear = false;
        }
    }
}
