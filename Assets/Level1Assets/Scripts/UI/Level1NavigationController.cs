using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Lab 8 Level1NavigationController: attached to the Canvas; Buttons call these methods from their On Click () lists.
public class Level1NavigationController : MonoBehaviour
{
    public string levelOneScene = "LevelOne";
    public AudioClip buttonSound;
    public GameObject gameOverPanel; //optional: R / Enter also restart while Game Over is shown

    private bool loading; //prevents a double click from loading the scene twice

    void Update()
    {
        if (gameOverPanel != null && gameOverPanel.activeInHierarchy &&
            (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Return)))
            onClickRestart();
    }

    //Game Over > Restart: fresh Level One state (crate, spill, Moonberry, door, hearts, lives) without the opening
    public void onClickRestart()
    {
        if (!BeginLoad()) return;
        GameSession.ResetLevelOne();
        GameSession.skipIntroOnce = true;
        SceneManager.LoadScene(levelOneScene);
    }

    //Pantry > Replay Level 1: play again from the opening
    public void onClickReplayLevelOne()
    {
        if (!BeginLoad()) return;
        GameSession.ResetLevelOne();
        GameSession.skipIntroOnce = false;
        SceneManager.LoadScene(levelOneScene);
    }

    public void onClickQuit()
    {
        Level1AudioManager.PlaySound(buttonSound);
        Debug.Log("Quit pressed");
        Application.Quit(); //Exit the game build.exe
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    bool BeginLoad()
    {
        if (loading) return false;
        loading = true;
        Level1AudioManager.PlaySound(buttonSound);
        foreach (Button b in GetComponentsInChildren<Button>()) b.interactable = false;
        Time.timeScale = 1f;
        return true;
    }
}
