using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Lab 8 Canvas HUD. Layout follows the GDD (p.12): hearts and lives at the top-left; 5 ingredient slots, 1 tool slot
// and 1 finished-dish slot at the top-right. Dialogue, prompts, objectives and the end panels live here too.
// All timers use unscaled time so messages still work while the game is paused at Game Over.
public class HUDController : MonoBehaviour
{
    [Header("Hearts and lives (top-left)")]
    public Image[] hearts;      //empty heart frames
    public Image[] heartFills;  //full heart on top of each frame, Filled horizontally: 1 = full, 0.5 = half, 0 = empty
    public Sprite heartFull;
    public Sprite heartEmpty;
    public Text livesText;

    [Header("Inventory (top-right)")]
    public Image[] ingredientIcons;  //icon Image inside each of the 5 ingredient slots
    public Sprite moonberrySprite;
    public Text ingredientCountText;
    public Image exitStatusIcon;
    public Sprite lockSprite;
    public Sprite exitArrowSprite;

    [Header("Messages")]
    public GameObject dialoguePanel;
    public Text dialogueSpeaker;
    public Text dialogueText;
    public GameObject promptPanel;
    public Text promptText;
    public GameObject objectivePanel;
    public Text objectiveText;

    [Header("Panels")]
    public GameObject gameOverPanel;
    public GameObject levelCompletePanel;
    public Text levelCompleteText;
    public Image fadeImage;

    private Coroutine dialogueRoutine, promptRoutine, objectiveRoutine, fadeRoutine;
    private float lockPulse;
    private float[] heartPunch = new float[3];

    public string CurrentPrompt { get { return promptPanel.activeSelf ? promptText.text : ""; } }
    public bool GameOverShown { get { return gameOverPanel.activeSelf; } }
    public bool LevelCompleteShown { get { return levelCompletePanel.activeSelf; } }
    public bool MoonberrySlotFilled { get; private set; }

    void Awake()
    {
        dialoguePanel.SetActive(false);
        promptPanel.SetActive(false);
        objectivePanel.SetActive(false);
        gameOverPanel.SetActive(false);
        levelCompletePanel.SetActive(false);
        SetMoonberryCollected(GameSession.hasMoonberry);
        SetExitUnlocked(GameSession.hasMoonberry);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < hearts.Length; i++)
        {
            heartPunch[i] = Mathf.MoveTowards(heartPunch[i], 0f, dt * 2.5f);
            hearts[i].rectTransform.localScale = Vector3.one * (1f + heartPunch[i] * 0.45f);
        }
        if (lockPulse > 0f)
        {
            lockPulse = Mathf.MoveTowards(lockPulse, 0f, dt * 2f);
            exitStatusIcon.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(lockPulse * 40f) * 18f * lockPulse);
        }
    }

    //Hearts shown on the HUD, in steps of 0.5 (e.g. 2.5)
    public float HeartsShown
    {
        get { float sum = 0f; foreach (Image fill in heartFills) sum += fill.fillAmount; return sum; }
    }

    //health and maxHealth are counted in half hearts (Level1PlayerStats.HalvesPerHeart per heart)
    public void UpdateHealth(int health, int maxHealth, int lives)
    {
        for (int i = 0; i < hearts.Length; i++)
        {
            int halvesInThisHeart = Mathf.Clamp(health - i * Level1PlayerStats.HalvesPerHeart, 0, Level1PlayerStats.HalvesPerHeart);
            float next = halvesInThisHeart / (float)Level1PlayerStats.HalvesPerHeart;
            if (next < heartFills[i].fillAmount) heartPunch[i] = 1f;
            heartFills[i].fillAmount = next;
            bool used = i * Level1PlayerStats.HalvesPerHeart < maxHealth;
            hearts[i].enabled = used;
            heartFills[i].enabled = used;
        }
        livesText.text = "LIVES: " + lives;
    }

    public void SetMoonberryCollected(bool collected)
    {
        MoonberrySlotFilled = collected;
        Image icon = ingredientIcons[0];
        icon.sprite = moonberrySprite;
        icon.color = collected ? Color.white : new Color(0f, 0f, 0f, 0.45f); //dark silhouette until found
        ingredientCountText.text = "INGREDIENTS  " + (collected ? 1 : 0) + "/1";
        for (int i = 1; i < ingredientIcons.Length; i++) ingredientIcons[i].enabled = false; //later levels
    }

    public void SetExitUnlocked(bool unlocked)
    {
        exitStatusIcon.sprite = unlocked ? exitArrowSprite : lockSprite;
    }

    public void PulseLock() { lockPulse = 1f; }

    public void ShowDialogue(string speaker, string text, float duration)
    {
        dialogueSpeaker.text = speaker;
        dialogueText.text = text;
        Restart(ref dialogueRoutine, ShowFor(dialoguePanel, duration));
    }

    public void HideDialogue() { Stop(ref dialogueRoutine); dialoguePanel.SetActive(false); }

    public void ShowPrompt(string text, float duration)
    {
        promptText.text = text;
        Restart(ref promptRoutine, ShowFor(promptPanel, duration));
    }

    public void HidePrompt() { Stop(ref promptRoutine); promptPanel.SetActive(false); }

    public void ShowObjective(string text, float duration)
    {
        objectiveText.text = text;
        Restart(ref objectiveRoutine, ShowFor(objectivePanel, duration));
    }

    public void ShowGameOver()
    {
        HideDialogue();
        HidePrompt();
        gameOverPanel.SetActive(true);
    }

    public void ShowLevelComplete(string text)
    {
        HideDialogue();
        levelCompleteText.text = text;
        levelCompletePanel.SetActive(true);
    }

    public void FadeToBlack(float duration) { Restart(ref fadeRoutine, Fade(0f, 1f, duration)); }
    public void FadeFromBlack(float duration) { Restart(ref fadeRoutine, Fade(1f, 0f, duration)); }

    IEnumerator Fade(float from, float to, float duration)
    {
        fadeImage.gameObject.SetActive(true);
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            fadeImage.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / duration));
            yield return null;
        }
        fadeImage.color = new Color(0f, 0f, 0f, to);
        if (to <= 0f) fadeImage.gameObject.SetActive(false);
    }

    IEnumerator ShowFor(GameObject panel, float duration)
    {
        panel.SetActive(true);
        yield return new WaitForSecondsRealtime(duration);
        panel.SetActive(false);
    }

    void Restart(ref Coroutine routine, IEnumerator next)
    {
        Stop(ref routine);
        routine = StartCoroutine(next);
    }

    void Stop(ref Coroutine routine)
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
    }
}
