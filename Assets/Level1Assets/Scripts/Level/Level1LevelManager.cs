using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Lab 5 Level1LevelManager (CurrentCheckpoint + RespawnPlayer) extended with the hurt / life-lost / game-over / level-complete flow.
public class Level1LevelManager : MonoBehaviour
{
    public GameObject CurrentCheckpoint; //updated by Level1Checkpoint triggers
    public GameObject startCheckpoint;   //safe starting point

    public Level1PlayerController player;
    public Level1PlayerStats playerStats;
    public HUDController hud;

    [Header("Timing")]
    public float hurtRespawnDelay = 0.5f; //lets the Hurt animation play before Mina is moved to safety
    public float gameOverDelay = 1.6f;    //lets the Defeat animation play
    public float nextLevelDelay = 3.2f;

    [Header("Next level")]
    public string nextSceneName = "Level2_Pantry";

    [Header("Sound")]
    public AudioClip hurtSound;
    public AudioClip lifeLostSound;
    public AudioClip successSound;

    public bool isGameOver { get; private set; }
    public bool levelComplete { get; private set; }
    public int respawnCount { get; private set; }

    void Awake()
    {
        Time.timeScale = 1f;
        GameSession.ResetLevelOne(); //Level One starts every run with no ingredients collected
    }

    void Start()
    {
        CurrentCheckpoint = startCheckpoint;
    }

    public void RespawnPlayer()
    {
        //Lab 5: move the player to the last checkpoint passed. Velocity is cleared as well.
        player.Teleport(CurrentCheckpoint.transform.position);
        respawnCount++;
    }

    public void PlayerHit(bool lifeLost)
    {
        StartCoroutine(HitRoutine(lifeLost));
    }

    IEnumerator HitRoutine(bool lifeLost)
    {
        player.SetControl(false);
        player.Freeze();
        player.PlayHurt();
        Level1AudioManager.PlaySound(hurtSound);
        if (lifeLost)
        {
            Level1AudioManager.PlaySound(lifeLostSound, 0.8f);
            hud.ShowPrompt("Mina lost a life!  Hearts refilled — try again.", 3f);
        }
        else
        {
            hud.ShowPrompt("Ouch!  The cursed spill cost half a heart.", 2.2f);
        }

        yield return new WaitForSeconds(hurtRespawnDelay);
        if (isGameOver) yield break;

        RespawnPlayer();
        player.Unfreeze();
        if (lifeLost) playerStats.RefillHealth();
        if (!levelComplete) player.SetControl(true);
    }

    public void GameOver()
    {
        if (isGameOver) return;
        isGameOver = true;
        StartCoroutine(GameOverRoutine());
    }

    IEnumerator GameOverRoutine()
    {
        player.SetControl(false);
        player.Freeze();
        player.PlayDefeat();
        Level1AudioManager.PlaySound(lifeLostSound);
        hud.HidePrompt();
        yield return new WaitForSecondsRealtime(gameOverDelay);
        hud.ShowGameOver();
        Time.timeScale = 0f; //stop gameplay; the Restart button works with unscaled UI input
    }

    public void CompleteLevel(ExitDoor door)
    {
        if (levelComplete || isGameOver) return; //the level can only complete once
        levelComplete = true;
        StartCoroutine(CompleteRoutine(door));
    }

    IEnumerator CompleteRoutine(ExitDoor door)
    {
        player.SetControl(false);
        hud.HidePrompt();

        //walk Mina into the open doorway
        float timer = 0f;
        float targetX = door.threshold.position.x;
        while (Mathf.Abs(player.transform.position.x - targetX) > 0.12f && timer < 1.5f)
        {
            player.autoMove = Mathf.Sign(targetX - player.transform.position.x);
            timer += Time.deltaTime;
            yield return null;
        }
        player.autoMove = 0f;
        player.FaceRight(true);
        player.Freeze();
        player.PlayCelebrate();
        Level1AudioManager.PlaySound(successSound);
        hud.ShowLevelComplete("Moonberry collected — ingredient 1 of " + GameSession.totalIngredients + "\nMina steps into the pantry...");

        yield return new WaitForSeconds(nextLevelDelay - 1.2f);
        hud.FadeToBlack(1.1f);
        yield return new WaitForSeconds(1.2f);
        SceneManager.LoadScene(nextSceneName);
    }
}
