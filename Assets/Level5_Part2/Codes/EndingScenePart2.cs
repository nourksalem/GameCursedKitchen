using UnityEngine;
using UnityEngine.SceneManagement;

// Put this on the Canvas of the ending scene.
// The credits text moves up slowly. After endTime seconds
// (or when the player presses Enter) it goes back to the start screen.
public class EndingScenePart2 : MonoBehaviour
{
    public RectTransform credits;          // the credits text
    public float scrollSpeed = 40f;        // how fast the credits move up
    public float endTime = 20f;            // seconds before going back
    public string menuScene = "IntroSplashScreen";
    public KeyCode skipKey = KeyCode.Return;

    private float timer = 0f;

    void Start()
    {
        Time.timeScale = 1;   // in case the cutscene paused the game
    }

    void Update()
    {
        // move the credits up
        if (credits != null)
        {
            credits.anchoredPosition = credits.anchoredPosition + new Vector2(0, scrollSpeed * Time.deltaTime);
        }

        timer += Time.deltaTime;

        if (timer >= endTime || Input.GetKeyDown(skipKey))
        {
            SceneManager.LoadScene(menuScene);
        }
    }
}
