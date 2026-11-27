using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EmilyDialogue : MonoBehaviour
{
    // Start is called before the first frame update

    public DialogueManager dialogueManager;
    void OnTriggerEnter2D(Collider2D other){
        if(other.tag == "Player"){

            string[] dialogue = { "hello friend",
                                  "how are you?"

            };

        dialogueManager.SetSentences(dialogue);
        dialogueManager.StartCoroutine(dialogueManager.TypeDialogue());

        Destroy(GetComponent<BoxCollider>(), 5f);
        }


    }

}
