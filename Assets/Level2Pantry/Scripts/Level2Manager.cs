using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using TMPro;

//Level2Manager handles what is special about Level 2 (The Pantry): the hints on the screen,
//the "Enchanted Sugar collected!" message and the Level Complete screen.
//Lives, hearts, respawning and the inventory use the group's shared scripts (PlayerStats, LevelManager, Inventory).
public class Level2Manager : MonoBehaviour
{
    public GameObject player;
    public bool startOfLevel2 = true; //the sugar is not collected yet
    public bool testingLevel2Alone = true; //Mina already has the Moonberry from Level 1

    public TextMeshProUGUI hintText;
    public TextMeshProUGUI messageText;

    public GameObject levelCompletePanel;
    public GameObject levelCompleteFirstButton;
    public TextMeshProUGUI levelCompleteText;
    public int nextSceneNumber = 4; //Level 3's number in Build Settings
    public AudioClip levelCompleteSound;

    private bool levelOver = false;

    void Start()
    {
        if (startOfLevel2 == true)
        {
            Inventory.ingredients[1] = false; //Enchanted Sugar
        }
        if (testingLevel2Alone == true)
        {
            Inventory.ingredients[0] = true; //Moonberry from Level 1
        }
        hintText.text = "";
        messageText.text = "";
        levelCompletePanel.SetActive(false);
    }

    public void ShowHint(string message)
    {
        hintText.text = message;
    }

    public void SugarCollected()
    {
        StartCoroutine(ShowMessage("Enchanted Sugar collected!"));
    }

    IEnumerator ShowMessage(string message)
    {
        messageText.text = message;
        yield return new WaitForSeconds(2.5f);
        messageText.text = "";
    }

    public void LevelComplete()
    {
        if (levelOver == true)
        {
            return;
        }
        levelOver = true;

        //Mina stops
        player.GetComponent<PlayerController>().enabled = false;
        player.GetComponent<Rigidbody2D>().velocity = new Vector2(0, 0);

        AudioManager.Instance.PlayMusicSFX(levelCompleteSound);
        hintText.text = "";
        levelCompleteText.text = "Mina retrieved the Enchanted Sugar!\nNext: the Enchanted Garden";
        StartCoroutine(ShowPanel());
    }

    IEnumerator ShowPanel()
    {
        yield return new WaitForSeconds(1.5f);
        levelCompletePanel.SetActive(true);
        EventSystem.current.SetSelectedGameObject(levelCompleteFirstButton);
    }

    //buttons on the Level Complete panel (linked with onClick() in the Inspector)
    public void NextLevel()
    {
        SceneManager.LoadScene(nextSceneNumber);
    }

    public void PlayAgain()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
