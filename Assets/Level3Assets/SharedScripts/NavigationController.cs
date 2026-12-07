using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NavigationController : MonoBehaviour
{
    public GameObject controlsPanel;

    void Start()
    {
        if (controlsPanel != null)
        {
            controlsPanel.SetActive(false);
        }
    }

    void ResetGame()
    {
        PlayerStats.lives = 3;
        Inventory.ingredients = new bool[5];
        Inventory.hasBucket = false;
        Inventory.bucketFull = false;
    }

    public void onClickStart()
    {
        ResetGame();
        SceneManager.LoadScene(1);
    }

    public void onClickRetry()
    {
        ResetGame();
        SceneManager.LoadScene(1);
    }

    public void onClickControls()
    {
        controlsPanel.SetActive(!controlsPanel.activeSelf);
    }

    public void onClickQuit()
    {
        Application.Quit();
    }
}