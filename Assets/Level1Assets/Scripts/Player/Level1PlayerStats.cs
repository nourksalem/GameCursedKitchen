using UnityEngine;

// Lab 6 Level1PlayerStats (health, lives, immunity flicker) with the Lab 8 HUD hookup.
// Updated Level One rules: 3 lives x 3 hearts. Each distinct hit costs half a heart (health is counted in half hearts,
// so 3 hearts = 6); losing the last half heart costs 1 life and refills the hearts; zero lives is game over.
public class Level1PlayerStats : MonoBehaviour
{
    public const int HalvesPerHeart = 2;
    public int maxHealth = 3 * HalvesPerHeart; //in half hearts
    public int health = 3 * HalvesPerHeart;    //in half hearts
    public float Hearts { get { return health / (float)HalvesPerHeart; } }
    public int lives = 3;

    private float flickerTime = 0f;
    public float flickerDuration = 0.1f;

    private SpriteRenderer sr;

    public bool isImmune = false;
    private float immunityTime = 0f;
    public float immunityDuration = 2f; //covers the hurt pause plus ~1.5 s of protection after the respawn

    public HUDController hud;
    public Level1LevelManager levelManager;

    public int hitsTaken { get; private set; } //distinct hits this run (useful when explaining/testing)
    public bool isDead { get; private set; }

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        health = maxHealth;
        if (hud != null) hud.UpdateHealth(health, maxHealth, lives);
    }

    void SpriteFlicker()
    {
        if (flickerTime < flickerDuration)
        {
            flickerTime = flickerTime + Time.deltaTime;
        }
        else if (flickerTime >= flickerDuration)
        {
            sr.enabled = !(sr.enabled);
            flickerTime = 0;
        }
    }

    //damage is in half hearts: 1 = half a heart
    public void TakeDamage(int damage)
    {
        if (isImmune || isDead || levelManager.levelComplete || levelManager.isGameOver) return;

        isImmune = true;
        immunityTime = 0f;
        hitsTaken++;

        health = health - damage;
        if (health < 0) health = 0;

        if (health > 0)
        {
            levelManager.PlayerHit(false);
        }
        else
        {
            lives--;
            if (lives > 0)
            {
                levelManager.PlayerHit(true); //hearts refill when Mina respawns (RefillHealth)
            }
            else
            {
                lives = 0;
                isDead = true;
                levelManager.GameOver();
            }
        }

        if (hud != null) hud.UpdateHealth(health, maxHealth, lives);
        Debug.Log("Player Hearts:" + Hearts.ToString("0.0") + "  Player Lives:" + lives.ToString());
    }

    public void RefillHealth()
    {
        health = maxHealth;
        if (hud != null) hud.UpdateHealth(health, maxHealth, lives);
    }

    void Update()
    {
        if (isImmune == true && !isDead)
        {
            SpriteFlicker();
            immunityTime = immunityTime + Time.deltaTime;
            if (immunityTime >= immunityDuration)
            {
                isImmune = false;
                sr.enabled = true;
            }
        }
        else if (!sr.enabled)
        {
            sr.enabled = true;
        }
    }
}
