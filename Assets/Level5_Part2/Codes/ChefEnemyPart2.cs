using UnityEngine;

public class ChefEnemyPart2 : MonoBehaviour
{
    public Transform player;
    public float maxSpeed = 2f;
    public int damage = 1;
    public int health = 30;

    public float wakeUpRange = 14f;
    public float attackRange = 3.5f;
    public float attackCooldown = 2f;
    private float attackTimer = 0f;

    public GameObject trapPrefab;
    public float trapTime = 5f;
    private float trapTimer = 0f;

    public GameObject puzzle;         // the lever puzzle, turned on when the chef dies
    public float disappearTime = 2f;

    public GameObject healthPrefab;   // healing cake, appears when Mina is on her last life
    public Transform healthSpawnPoint;
    private bool cakeSpawned = false;

    public Transform healthBarFill;   // red part of the bar above his head (pivot Left)
    public GameObject healthBar;

    public AudioClip hitSound;        // when Mina hits him
    public AudioClip attackSound;     // when he swings
    public AudioClip deathSound;      // when he dies

    public int healOnPlayerDeath = 3; // health he gets back when Mina dies
    private int lastLives;            // Mina's lives last frame

    private SpriteRenderer sr;
    private Rigidbody2D rb;
    private Animator anim;

    private int startHealth;
    private float startX;
    private bool isAngry = false;
    private bool isDead = false;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();

        startHealth = health;
        startX = transform.position.x;
        lastLives = PlayerStats.lives;

        if (healthBar != null)
        {
            healthBar.SetActive(false);
        }
    }

    void Update()
    {
        if (isDead == true || player == null)
        {
            return;
        }

        // Mina lost a life (went back to the checkpoint): the chef heals
        if (PlayerStats.lives < lastLives)
        {
            Heal(healOnPlayerDeath);
        }
        lastLives = PlayerStats.lives;

        float distance = Mathf.Abs(player.position.x - transform.position.x);

        // face Mina (his sprite faces left)
        if (player.position.x < transform.position.x)
        {
            sr.flipX = false;
        }
        else
        {
            sr.flipX = true;
        }

        if (distance < attackRange)
        {
            // close: stop and attack
            anim.SetBool("isWalking", false);
            rb.velocity = new Vector2(0, rb.velocity.y);

            attackTimer += Time.deltaTime;
            if (attackTimer >= attackCooldown)
            {
                Attack();
                attackTimer = 0f;
            }
        }
        else if (distance < wakeUpRange)
        {
            // Mina is near: chase her
            if (healthBar != null)
            {
                healthBar.SetActive(true);
            }
            anim.SetBool("isWalking", true);

            if (player.position.x < transform.position.x)
            {
                rb.velocity = new Vector2(-maxSpeed, rb.velocity.y);
            }
            else
            {
                rb.velocity = new Vector2(maxSpeed, rb.velocity.y);
            }
        }
        else
        {
            // Mina is far: go back to the door
            float distanceToDoor = Mathf.Abs(startX - transform.position.x);

            if (distanceToDoor > 0.3f)
            {
                anim.SetBool("isWalking", true);

                if (startX < transform.position.x)
                {
                    rb.velocity = new Vector2(-maxSpeed, rb.velocity.y);
                    sr.flipX = false;
                }
                else
                {
                    rb.velocity = new Vector2(maxSpeed, rb.velocity.y);
                    sr.flipX = true;
                }
            }
            else
            {
                anim.SetBool("isWalking", false);
                rb.velocity = new Vector2(0, rb.velocity.y);
            }
        }

        // cake appears when Mina has 1 life left
        if (PlayerStats.lives == 1 && cakeSpawned == false && healthPrefab != null && healthSpawnPoint != null)
        {
            Instantiate(healthPrefab, healthSpawnPoint.position, Quaternion.identity);
            cakeSpawned = true;
        }

        // angry phase: drop traps on Mina
        if (isAngry == true && trapPrefab != null)
        {
            trapTimer += Time.deltaTime;
            if (trapTimer >= trapTime)
            {
                Instantiate(trapPrefab, new Vector3(player.position.x, player.position.y + 6f, 0), Quaternion.identity);
                trapTimer = 0f;
            }
        }
    }

    void Attack()
    {
        anim.SetTrigger("Attack");
        PlaySound(attackSound);

        PlayerStats stats = FindObjectOfType<PlayerStats>();
        if (stats != null)
        {
            stats.TakeDamage(damage);
        }
    }

    public void TakeDamage(int amount)
    {
        if (isDead == true)
        {
            return;
        }

        health = health - amount;

        if (healthBarFill != null)
        {
            float percent = (float)health / startHealth;
            if (percent < 0)
            {
                percent = 0;
            }
            healthBarFill.localScale = new Vector3(percent, 1, 1);
        }

        anim.SetTrigger("Hurt");
        PlaySound(hitSound);

        // half health: he gets angry
        if (health <= startHealth / 2 && isAngry == false)
        {
            isAngry = true;
            maxSpeed = maxSpeed * 1.5f;
            attackCooldown = attackCooldown / 2f;
            damage = damage + 1;
            sr.color = new Color(1f, 0.6f, 0.6f);
        }

        if (health <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        isDead = true;
        health = 0;
        sr.color = Color.white;

        anim.SetBool("isWalking", false);
        anim.SetTrigger("Die");
        PlaySound(deathSound);

        rb.velocity = Vector2.zero;

        if (healthBarFill != null)
        {
            healthBarFill.localScale = new Vector3(0, 1, 1);
        }
        if (healthBar != null)
        {
            healthBar.SetActive(false);
        }

        Destroy(this.gameObject, disappearTime);

        if (puzzle != null)
        {
            puzzle.SetActive(true);
        }
    }

    void Heal(int amount)
    {
        health = health + amount;
        if (health > startHealth)
        {
            health = startHealth;
        }

        if (healthBarFill != null)
        {
            float percent = (float)health / startHealth;
            healthBarFill.localScale = new Vector3(percent, 1, 1);
        }
    }

    void PlaySound(AudioClip clip)
    {
        if (clip != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMusicSFX(clip);
        }
    }
}