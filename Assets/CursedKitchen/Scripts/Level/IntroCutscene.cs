using System.Collections;
using UnityEngine;

// Opening sequence (GDD p.28 / storyboard shots 1-2), played in-engine:
// Mina walks into her grandfather's restaurant, a shadow rises behind her, she turns, it vanishes (ShadowVanish),
// she discovers the ingredients are gone, then control is handed to the player with the objective.
// Enter / Escape skips. After a Game Over restart the opening is skipped.
public class IntroCutscene : MonoBehaviour
{
    public PlayerController player;
    public HUDController hud;
    public CameraFollow cameraFollow;
    public GameObject shadow;          //ShadowVanish prefab instance (inactive at start)
    public float walkToX = -11.2f;     //where Mina stops after entering
    public float shadowOffsetX = -1.9f;
    public float shadowYOffset = 0.8f;   //raises the centre-pivoted shadow so its feet stand on the floor
    public AudioClip shadowSound;
    public KeyCode skipKey = KeyCode.Return;
    public KeyCode skipAltKey = KeyCode.Escape;

    public bool isPlaying { get; private set; }
    public bool shadowShown { get; private set; }
    public bool shadowVanished { get; private set; }
    public bool finished { get; private set; }

    private bool skipRequested;

    void Start()
    {
        shadow.SetActive(false);
        if (GameSession.skipIntroOnce)
        {
            GameSession.skipIntroOnce = false;
            Finish(true);
            return;
        }
        StartCoroutine(Play());
    }

    void Update()
    {
        if (isPlaying && (Input.GetKeyDown(skipKey) || Input.GetKeyDown(skipAltKey))) RequestSkip();
    }

    public void RequestSkip() { skipRequested = true; }

    IEnumerator Play()
    {
        isPlaying = true;
        player.SetControl(false);
        player.FaceRight(true);
        hud.FadeFromBlack(1.2f);

        //1. Mina walks in from the doorway
        float timer = 0f;
        while (player.transform.position.x < walkToX && timer < 4f && !skipRequested)
        {
            player.autoMove = 1f;
            timer += Time.deltaTime;
            yield return null;
        }
        player.autoMove = 0f;
        if (skipRequested) { Finish(false); yield break; }

        hud.ShowDialogue("MINA", "Strange... my kitchen has never felt this cold.", 2.8f);
        yield return Wait(1.1f);
        if (finished) yield break;

        //2. A shadow rises behind her
        shadow.transform.position = new Vector3(player.transform.position.x + shadowOffsetX, player.transform.position.y + shadowYOffset, 0f);
        shadow.SetActive(true);
        shadowShown = true;
        Animator shadowAnim = shadow.GetComponent<Animator>();
        SpriteRenderer shadowSprite = shadow.GetComponent<SpriteRenderer>();
        shadowAnim.speed = 0f; //hold the first (solid) frame
        for (float t = 0f; t < 0.6f && !skipRequested; t += Time.deltaTime)
        {
            shadowSprite.color = new Color(1f, 1f, 1f, t / 0.6f);
            yield return null;
        }
        if (skipRequested) { Finish(false); yield break; }
        shadowSprite.color = Color.white;
        AudioManager.PlaySound(shadowSound);
        yield return Wait(1.1f);
        if (finished) yield break;

        //3. She turns... and it vanishes in a flash
        player.FaceRight(false);
        hud.ShowDialogue("MINA", "Who's there?!", 1.4f);
        yield return Wait(0.35f);
        if (finished) yield break;
        shadowAnim.speed = 1f;
        shadowAnim.Play("ShadowVanish", 0, 0f);
        yield return Wait(0.5f);
        if (finished) yield break;
        shadow.SetActive(false);
        shadowVanished = true;
        yield return Wait(0.8f);
        if (finished) yield break;

        //4. The ingredients are missing
        player.FaceRight(true);
        hud.ShowDialogue("MINA", "The ingredients for my special order... gone. We are cursed!", 3.2f);
        yield return Wait(3.2f);
        if (finished) yield break;

        Finish(false);
    }

    IEnumerator Wait(float seconds)
    {
        for (float t = 0f; t < seconds && !skipRequested; t += Time.deltaTime) yield return null;
        if (skipRequested) Finish(false);
    }

    void Finish(bool afterRestart)
    {
        if (finished) return;
        finished = true;
        isPlaying = false;
        StopAllCoroutines();
        player.autoMove = 0f;
        player.FaceRight(true);
        if (shadow.activeSelf) { shadow.SetActive(false); shadowVanished = true; }
        if (!afterRestart && player.transform.position.x < walkToX) player.Teleport(new Vector3(walkToX, player.transform.position.y, 0f));
        if (afterRestart) hud.FadeFromBlack(0.5f);
        hud.HideDialogue();
        player.SetControl(true);
        hud.ShowObjective("New objective  ·  Find the missing Moonberry", 4.5f);
        hud.ShowPrompt("← → / A D  Move     SHIFT  Run     SPACE  Jump     S / ↓  Duck", 6f);
        if (cameraFollow != null) cameraFollow.enabled = true;
    }
}
