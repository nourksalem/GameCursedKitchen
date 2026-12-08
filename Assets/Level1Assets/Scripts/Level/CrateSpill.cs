using System.Collections;
using UnityEngine;

// The closed crate on the tall table. The first time Mina bumps it (collision) or brushes past it (trigger column)
// it tips over, plays the Spill effect and, once the liquid lands, activates the glowing purple Puddle on the next table.
public class CrateSpill : MonoBehaviour
{
    public Sprite closedSprite;
    public Sprite tippedSprite;
    public Collider2D solidCollider;    //blocks Mina until the crate tips
    public GameObject spillEffect;      //Spill animation (one-shot)
    public GameObject puddle;           //Puddle animation + SpillHazard trigger; inactive until the spill lands
    public GameObject safeCheckpoint;   //respawn point on this table, behind the spill
    public float tipAngle = -16f;
    public float puddleDelay = 0.35f;   //Spill frames 1-3 play before the puddle (and its collider) appear
    public float playerPauseTime = 1.25f; //gives the player time to see the hazard
    public AudioClip spillSound;

    public Level1PlayerController player;
    public HUDController hud;
    public Level1LevelManager levelManager;

    private SpriteRenderer sr;
    public bool isTipped { get; private set; }
    public float tippedAtTime { get; private set; }

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        sr.sprite = closedSprite;
        spillEffect.SetActive(false);
        puddle.SetActive(false);
    }

    void OnCollisionEnter2D(Collision2D other)
    {
        if (other.gameObject.tag == "Player") TipOver();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player") TipOver();
    }

    public void TipOver()
    {
        if (isTipped || levelManager.isGameOver) return; //only once per run
        isTipped = true;
        tippedAtTime = Time.time;
        StartCoroutine(SpillRoutine());
    }

    IEnumerator SpillRoutine()
    {
        sr.sprite = tippedSprite;
        sr.flipX = true; //open side faces the next table
        transform.rotation = Quaternion.Euler(0f, 0f, tipAngle);
        solidCollider.enabled = false;
        spillEffect.SetActive(true);
        Level1AudioManager.PlaySound(spillSound);

        player.SetControl(false);
        hud.ShowDialogue("MINA", "Oh no, the crate!", 2.2f);

        yield return new WaitForSeconds(puddleDelay);
        puddle.SetActive(true); //the hazard collider only exists from this moment
        levelManager.CurrentCheckpoint = safeCheckpoint;
        hud.ShowPrompt("CURSED SPILL — jump over it!   A hit costs half a heart.", 4.5f);

        yield return new WaitForSeconds(playerPauseTime - puddleDelay);
        if (!levelManager.isGameOver && !levelManager.levelComplete) player.SetControl(true);

        yield return new WaitForSeconds(0.5f);
        spillEffect.SetActive(false);
    }
}
