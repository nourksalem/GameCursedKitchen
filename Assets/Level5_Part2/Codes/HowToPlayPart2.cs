using UnityEngine;

// Put this on the HowToPlay panel (inside the Canvas).
// The game is paused while the panel is on screen. Press Enter to start playing.
public class HowToPlayPart2 : MonoBehaviour
{
    public KeyCode startKey = KeyCode.Return;   // Enter

    void Start()
    {
        Time.timeScale = 0;      // pause the game
    }

    void Update()
    {
        if (Input.GetKeyDown(startKey))
        {
            Time.timeScale = 1;  // play
            gameObject.SetActive(false);
        }
    }
}
