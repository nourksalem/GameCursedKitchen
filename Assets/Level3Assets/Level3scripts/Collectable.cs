using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Collectable : MonoBehaviour
{
    public AudioClip collectSound;
    public DialogueManager dialogueManager;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            if (gameObject.tag == "Bucket")
            {
                Inventory.hasBucket = true;
            }
            else if (gameObject.tag == "Basil")
            {
                if (Inventory.hasBucket == false)
                {
                if (dialogueManager.dialogueBox.activeSelf == false)
                {
                string[] dialogue = { "Mina: I need something to carry the herb in... the bucket!" };
                dialogueManager.SetSentences(dialogue);
                dialogueManager.StartCoroutine(dialogueManager.TypeDialogue());
                }
                    return;
                }

            Inventory.ingredients[2] = true;
            Inventory.bucketFull = true;
            }

            if (collectSound != null)
            {
            AudioManager.Instance.PlayMusicSFX(collectSound);
            }

            Debug.Log("Collected: " + gameObject.tag);
            Destroy(gameObject);
        }
    }
}