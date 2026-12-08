using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// Put this on the FinalCutscene panel (inside the Canvas). Keep the panel hidden at the start.
// It opens when Mina picks up the final ingredient. Press Enter for the next line.
public class FinalCutscenePart2 : MonoBehaviour
{
    public TextMeshProUGUI storyText;     // the text on the panel
    public string[] lines;                // the story, one line per Enter (type them in the Inspector)
    public string endScene = "IntroSplashScreen";   // scene to open after the last line
    public KeyCode nextKey = KeyCode.Return;        // Enter

    private int index = 0;

    void Start()
    {
        Time.timeScale = 0;               // pause the game during the cutscene
        index = 0;
        storyText.text = lines[index];
    }

    void Update()
    {
        if (Input.GetKeyDown(nextKey))
        {
            index = index + 1;
            if (index < lines.Length)
            {
                storyText.text = lines[index];
            }
            else
            {
                Time.timeScale = 1;
                SceneManager.LoadScene(endScene);
            }
        }
    }
}
