using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EmilyDialogue : MonoBehaviour
{
    public DialogueManager dialogueManager;
    public int pointingLine = 2;

    private Animator anim;
    private bool talking = false;
    private bool hasTalked = false;

    void Start()
    {
        anim = GetComponent<Animator>();
    }

    void Update()
    {
        if (talking == true)
        {
            if (dialogueManager.dialogueBox.activeSelf == false)
            {
                talking = false;
                anim.SetBool("Pointing", false);
            }
            else if (dialogueManager.index == pointingLine)
            {
                anim.SetBool("Pointing", true);
            }
            else
            {
                anim.SetBool("Pointing", false);
            }
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player" && hasTalked == false)
        {
            hasTalked = true;

            string[] dialogue = {
                "Oh! You must be Mina. Your grandpa grew the best herbs in this garden.",
                "The enchanted basil is trapped inside that thorn bush. The curse won't let it go.",
                "Those three stones open the thorns. Press the flower first, then the moon, and the leaf last.",
                "The thorns will let go of the herb. Don't forget to carry it in your bucket!"
            };

            dialogueManager.SetSentences(dialogue);
            dialogueManager.StartCoroutine(dialogueManager.TypeDialogue());

            talking = true;
            Destroy(GetComponent<BoxCollider2D>());
        }
    }
}