using UnityEngine;
using UnityEngine.SceneManagement;

// Put this on an empty object in your scene.
// When Mina loses all her lives, the team's PlayerStats deletes her.
// This script notices she is gone and opens the GameOver scene.
public class GameOverPart2 : MonoBehaviour
{
    public GameObject player;            // drag Mina here
    public string gameOverScene = "GameOver";

    void Update()
    {
        if (player == null)
        {
            SceneManager.LoadScene(gameOverScene);
        }
    }
}
