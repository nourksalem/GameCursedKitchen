using UnityEngine;

public class LockedDoorPart2 : MonoBehaviour
{
    public GameObject openDoor;       // the open door picture
    public GameObject ingredient;     // the final ingredient behind the door
    public GameObject keyIcon;        // key picture in the tools box
    public KeyCode useKey = KeyCode.E;

    public AudioClip doorSound;       // creaky door when it opens

    private bool playerNear = false;
    private bool isOpen = false;

    void Start()
    {
        KeyPart2.hasKey = false;

        if (openDoor != null)
        {
            openDoor.SetActive(false);
        }
        if (ingredient != null)
        {
            ingredient.SetActive(false);
        }
        if (keyIcon != null)
        {
            keyIcon.SetActive(false);
        }
    }

    void Update()
    {
        if (playerNear == true && isOpen == false && Input.GetKeyDown(useKey))
        {
            if (KeyPart2.hasKey == true)
            {
                isOpen = true;

                if (openDoor != null)
                {
                    openDoor.SetActive(true);
                }
                if (ingredient != null)
                {
                    ingredient.SetActive(true);
                }
                if (keyIcon != null)
                {
                    keyIcon.SetActive(false);
                }

                PlaySound(doorSound);
            }
            else
            {
                Debug.Log("The door is locked. Find the key!");
            }
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerNear = true;
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerNear = false;
        }
    }

    void PlaySound(AudioClip clip)
    {
        if (clip != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMusicSFX(clip);
        }
    }
}