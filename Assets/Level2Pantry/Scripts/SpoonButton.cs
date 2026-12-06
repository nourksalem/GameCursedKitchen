using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//The spoon-shaped button on the wooden panel. Stand next to it and press E to open the storage door.
public class SpoonButton : MonoBehaviour
{
    public StorageDoor door;
    public Sprite pressedSprite;
    public SpriteRenderer buttonRenderer;
    public GameObject sparkle; //glowing = something useful
    public KeyCode InteractKey = KeyCode.E;
    public AudioClip clickSound;

    private bool playerNear = false;
    private bool pressed = false;
    private Level2Manager levelManager;

    void Start()
    {
        levelManager = FindObjectOfType<Level2Manager>();
    }

    void Update()
    {
        if (playerNear == true && pressed == false && Input.GetKeyDown(InteractKey))
        {
            Press();
        }
    }

    void Press()
    {
        pressed = true;
        buttonRenderer.sprite = pressedSprite;
        sparkle.SetActive(false);
        AudioManager.Instance.PlayMusicSFX(clickSound);
        levelManager.ShowHint("");
        door.Open();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            playerNear = true;
            if (pressed == false)
            {
                levelManager.ShowHint("Press E to press the spoon button");
            }
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            playerNear = false;
            if (pressed == false)
            {
                levelManager.ShowHint("");
            }
        }
    }
}
