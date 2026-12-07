using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DialogueManager : MonoBehaviour
{

    public TextMeshProUGUI textDisplay;
    private string[] dialogueSentences;
    public int index = 0;
    public float typingSpeed;
    public GameObject continueButton;
    public GameObject dialogueBox;
    public Rigidbody2D playerRB;
    // Start is called before the first frame update
    void Start()
    {
        dialogueBox.SetActive(false);
        continueButton.SetActive(false);
    }

    public void SetSentences (string [] sentences){
        this.dialogueSentences= sentences;
    }

    public IEnumerator TypeDialogue(){
        
        dialogueBox.SetActive(true);
        textDisplay.text="";
        playerRB.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezePositionY;
        
        foreach(char letter in dialogueSentences[index].ToCharArray()){
            textDisplay.text+=letter;
            yield return new WaitForSeconds(typingSpeed);

            if (textDisplay.text == dialogueSentences[index]){
                continueButton.SetActive(true);
            }
        }
    }

    public void NextSentence(){

        Debug.Log("Inside NextSentence");
        continueButton.SetActive(false);

        if(index < dialogueSentences.Length -1){
            index++;
            textDisplay.text = "";
            StartCoroutine(TypeDialogue());

        }
        else{
            textDisplay.text="";
            dialogueBox.SetActive(false);
            continueButton.SetActive(false);
            this.dialogueSentences=null;
            index=0;
            playerRB.constraints=RigidbodyConstraints2D.None;
            playerRB.constraints=RigidbodyConstraints2D.FreezeRotation;
            
        }



    }

}
