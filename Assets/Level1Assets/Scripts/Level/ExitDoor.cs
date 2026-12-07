using UnityEngine;

// Lab 7 gated exit (EnterLevel2) adapted: the pantry door stays locked until the Moonberry is collected.
// Mina must stand at the threshold and press E. An early visit only gives feedback and keeps her in the restaurant.
public class ExitDoor : MonoBehaviour
{
    public Sprite lockedSprite;
    public Sprite openSprite;
    public SpriteRenderer doorRenderer;
    public GameObject exitArrow;   //bobbing arrow shown once the door is open
    public Transform threshold;    //where Mina walks to when she enters

    public AudioClip lockedSound;
    public AudioClip doorOpenSound;

    public Level1PlayerController player;
    public HUDController hud;
    public Level1LevelManager levelManager;

    public bool isLocked { get; private set; }
    public bool playerInRange { get; private set; }
    public int lockedAttempts { get; private set; }

    void Start()
    {
        isLocked = !GameSession.hasMoonberry;
        doorRenderer.sprite = isLocked ? lockedSprite : openSprite;
        exitArrow.SetActive(!isLocked);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag != "Player") return;
        playerInRange = true;
        if (isLocked) hud.ShowPrompt("The pantry door is locked.  Find the Moonberry first!   (E)", 3f);
        else ShowEnterPrompt();
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.tag != "Player") return;
        playerInRange = false;
        if (!levelManager.levelComplete) hud.HidePrompt();
    }

    void Update()
    {
        if (playerInRange && player.canMove && player.ConsumeInteract()) Interact();
    }

    public void Interact()
    {
        if (levelManager.levelComplete || levelManager.isGameOver) return;
        if (isLocked)
        {
            lockedAttempts++;
            Level1AudioManager.PlaySound(lockedSound);
            hud.PulseLock();
            hud.ShowPrompt("Locked!  The door won't budge without the Moonberry.", 2.5f);
        }
        else
        {
            levelManager.CompleteLevel(this);
        }
    }

    public void Unlock()
    {
        if (!isLocked) return;
        isLocked = false;
        doorRenderer.sprite = openSprite;
        exitArrow.SetActive(true);
        Level1AudioManager.PlaySound(doorOpenSound);
        hud.SetExitUnlocked(true);
        if (playerInRange) ShowEnterPrompt();
    }

    void ShowEnterPrompt()
    {
        hud.ShowPrompt("Press  E  to enter the pantry", 60f);
    }
}
