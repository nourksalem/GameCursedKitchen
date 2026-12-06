using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//The heavy storage room door. It blocks the way until the spoon-shaped button is pressed.
public class StorageDoor : MonoBehaviour
{
    public Sprite openSprite;
    public AudioClip creakSound;
    public bool isOpen = false;

    public void Open()
    {
        if (isOpen == true)
        {
            return;
        }
        isOpen = true;
        GetComponent<SpriteRenderer>().sprite = openSprite;
        GetComponent<BoxCollider2D>().enabled = false; //Mina can walk through now
        AudioManager.Instance.PlayMusicSFX(creakSound);
    }
}
