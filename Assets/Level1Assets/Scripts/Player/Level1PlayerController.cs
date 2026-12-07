using UnityEngine;

// Lab 2 (Level1PlayerController, groundCheck, Ground layer) + Lab 3 (animation from movement, grounded state and vertical velocity).
// Buttons are read in Update(); movement and the ground check run in FixedUpdate() with the physics step.
[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer), typeof(Animator))]
public class Level1PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 4f;     //how fast Mina walks
    public float runSpeed = 6.5f;    //how fast Mina runs while Shift is held
    public float jumpHeight = 13.5f; //upward velocity given to Mina when she jumps

    [Header("Keys (Inspector dropdowns, like Lab 2)")]
    public KeyCode Spacebar = KeyCode.Space;
    public KeyCode L = KeyCode.LeftArrow;
    public KeyCode R = KeyCode.RightArrow;
    public KeyCode LeftAlt = KeyCode.A;
    public KeyCode RightAlt = KeyCode.D;
    public KeyCode Run = KeyCode.LeftShift;
    public KeyCode RunAlt = KeyCode.RightShift;
    public KeyCode Duck = KeyCode.S;
    public KeyCode DuckAlt = KeyCode.DownArrow;
    public KeyCode Interact = KeyCode.E;

    [Header("Ground check (Lab 2)")]
    public Transform groundCheck;         //invisible point at Mina's feet
    public float groundCheckRadius = 0.18f;
    public LayerMask whatIsGround;        //the Ground layer
    private bool grounded;

    [Header("Duck")]
    [Range(0.4f, 1f)] public float duckHeightScale = 0.65f;

    [Header("Animation (Animator integer parameter 'Motion')")]
    public float landAnimationTime = 0.3f;
    public float hurtAnimationTime = 0.4f;
    public float runAnimationSpeed = 1.45f;

    [Header("Sound")]
    public AudioClip footstepSound;
    public AudioClip jumpSound;
    public AudioClip landSound;
    public float footstepInterval = 0.34f;

    [Header("State")]
    public bool canMove = true; //false during the opening, hurt respawns, game over and the level exit

    [Header("Scripted input (opening sequence and automated play test)")]
    public float autoMove;
    public bool autoRun;
    public bool autoJump;
    public bool autoDuck;
    public bool autoInteract;

    // Motion values used by the supplied Mina.controller (do not change the order).
    public const int Idle = 0, Walk = 1, JumpUp = 2, Fall = 3, Land = 4, Hurt = 5, Defeat = 6, Celebrate = 7;
    private static readonly string[] StateNames = { "Idle", "Walk", "Jump", "Fall", "Land", "Hurt", "Defeat", "Celebrate" };

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Animator anim;
    private Vector3 baseScale;
    private float defaultGravity;

    private float moveInput;
    private bool running;
    private bool ducking;
    private bool jumpRequested;
    private bool canJumpAgain = true; //a new jump is only allowed after landing
    private bool wasGrounded = true;
    private float airTime;
    private bool frozen;

    private int currentMotion = -1;
    private int heldMotion = -1;
    private float heldMotionTimer;
    private float footstepTimer;
    private float interactPressedTime = -10f;

    public bool Grounded { get { return grounded; } }
    public bool FacingRight { get { return !sr.flipX; } }
    public bool IsDucking { get { return ducking; } }
    public int CurrentMotion { get { return currentMotion; } }
    public Rigidbody2D Body { get { return rb; } }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        baseScale = transform.localScale;
        defaultGravity = rb.gravityScale;
    }

    void FixedUpdate()
    {
        grounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, whatIsGround);

        if (frozen)
        {
            rb.velocity = Vector2.zero;
            return;
        }

        float speed = running ? runSpeed : moveSpeed;
        if (ducking) speed = 0f;
        rb.velocity = new Vector2(moveInput * speed, rb.velocity.y);

        if (jumpRequested)
        {
            Jump();
            jumpRequested = false;
        }

        if (!grounded) airTime += Time.fixedDeltaTime;
        if (grounded && !wasGrounded && rb.velocity.y <= 0.05f) Landed();
        wasGrounded = grounded;
    }

    void Update()
    {
        ReadInput();

        if (moveInput > 0.01f) sr.flipX = false; //face right
        else if (moveInput < -0.01f) sr.flipX = true; //face left

        transform.localScale = ducking ? new Vector3(baseScale.x, baseScale.y * duckHeightScale, baseScale.z) : baseScale;

        UpdateAnimation();
        UpdateFootsteps();
    }

    void ReadInput()
    {
        float keys = 0f;
        bool runKey = false, duckKey = false, jumpKey = false, interactKey = false;
        if (canMove && !frozen)
        {
            if (Input.GetKey(L) || Input.GetKey(LeftAlt)) keys -= 1f;
            if (Input.GetKey(R) || Input.GetKey(RightAlt)) keys += 1f;
            runKey = Input.GetKey(Run) || Input.GetKey(RunAlt) || autoRun;
            duckKey = Input.GetKey(Duck) || Input.GetKey(DuckAlt) || autoDuck;
            jumpKey = Input.GetKeyDown(Spacebar) || autoJump;
            interactKey = Input.GetKeyDown(Interact) || autoInteract;
        }
        autoJump = false;
        autoInteract = false;

        moveInput = frozen ? 0f : Mathf.Clamp(keys + autoMove, -1f, 1f); //autoMove also drives scripted walks
        running = runKey;
        ducking = grounded && duckKey;

        if (jumpKey && grounded && canJumpAgain && !ducking) jumpRequested = true;
        if (interactKey) interactPressedTime = Time.time;
    }

    void Jump()
    {
        rb.velocity = new Vector2(rb.velocity.x, jumpHeight);
        canJumpAgain = false;
        airTime = 0f;
        Level1AudioManager.PlaySound(jumpSound, 0.7f);
    }

    void Landed()
    {
        canJumpAgain = true;
        if (airTime > 0.12f)
        {
            Level1AudioManager.PlaySound(landSound, 0.8f);
            PlayMotion(Land, landAnimationTime, false);
        }
        airTime = 0f;
    }

    // Lab 3 adapted: instead of Speed/Height/Grounded floats, the supplied controller uses one integer 'Motion'.
    void UpdateAnimation()
    {
        int motion;
        if (heldMotionTimer > 0f)
        {
            heldMotionTimer -= Time.deltaTime;
            motion = heldMotion;
        }
        else if (!grounded)
        {
            motion = rb.velocity.y > 0.1f ? JumpUp : Fall;
        }
        else if (Mathf.Abs(rb.velocity.x) > 0.1f)
        {
            motion = Walk;
        }
        else
        {
            motion = Idle;
        }
        SetMotion(motion);
        anim.speed = (motion == Walk && running) ? runAnimationSpeed : 1f;
    }

    void SetMotion(int motion)
    {
        if (motion == currentMotion) return;
        currentMotion = motion;
        anim.SetInteger("Motion", motion);
    }

    void UpdateFootsteps()
    {
        if (grounded && Mathf.Abs(rb.velocity.x) > 0.5f && !frozen)
        {
            footstepTimer -= Time.deltaTime * (running ? 1.5f : 1f);
            if (footstepTimer <= 0f)
            {
                Level1AudioManager.PlaySound(footstepSound, 0.45f);
                footstepTimer = footstepInterval;
            }
        }
        else
        {
            footstepTimer = 0.05f;
        }
    }

    /// <summary>Plays a one-shot animation (Land, Hurt, Defeat, Celebrate) and holds it for 'duration' seconds.</summary>
    public void PlayMotion(int motion, float duration, bool restart)
    {
        heldMotion = motion;
        heldMotionTimer = duration;
        if (restart || currentMotion != motion)
        {
            currentMotion = motion;
            anim.SetInteger("Motion", motion);
            anim.Play(StateNames[motion], 0, 0f);
        }
    }

    public void PlayHurt() { PlayMotion(Hurt, hurtAnimationTime, true); }
    public void PlayDefeat() { PlayMotion(Defeat, float.PositiveInfinity, true); }
    public void PlayCelebrate() { PlayMotion(Celebrate, float.PositiveInfinity, true); }

    public void SetControl(bool value)
    {
        canMove = value;
        if (!value)
        {
            jumpRequested = false;
            rb.velocity = new Vector2(0f, rb.velocity.y);
        }
    }

    public void FaceRight(bool right) { sr.flipX = !right; }

    /// <summary>Holds Mina still in the air or on the ground (hurt and game over).</summary>
    public void Freeze()
    {
        frozen = true;
        jumpRequested = false;
        rb.velocity = Vector2.zero;
        rb.gravityScale = 0f;
    }

    public void Unfreeze()
    {
        frozen = false;
        rb.gravityScale = defaultGravity;
        canJumpAgain = true;
    }

    /// <summary>Moves Mina to a safe point and clears her velocity.</summary>
    public void Teleport(Vector3 position)
    {
        transform.position = position;
        rb.position = position;
        rb.velocity = Vector2.zero;
        airTime = 0f;
        wasGrounded = true;
        canJumpAgain = true;
    }

    /// <summary>True once for an E press made in the last 0.2 seconds (used by the pantry door).</summary>
    public bool ConsumeInteract()
    {
        if (Time.time - interactPressedTime > 0.2f) return false;
        interactPressedTime = -10f;
        return true;
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}
