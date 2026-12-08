using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Animator))]
public class KitchenMina : MonoBehaviour
{
    public float walkSpeed = 4.5f;
    public float runSpeed = 6.5f;
    public float jumpSpeed = 8.4f;
    public LayerMask ground;

    private Rigidbody2D body;
    private Animator animator;
    private BoxCollider2D hitbox;
    private SpriteRenderer sprite;
    private Vector2 standingSize;
    private Vector2 standingOffset;
    private float move;
    private float jumpRequestedUntil = -1;
    private float groundedUntil = -1;
    private bool duck;
    private bool sprint;
    private bool frozen;

    public Rigidbody2D Body => body;
    public BoxCollider2D Hitbox => hitbox;
    public bool FacingRight => !sprite.flipX;
    public SpriteRenderer Sprite => sprite;
    internal bool IsGrounded => animator.GetBool("Grounded");

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        hitbox = GetComponent<BoxCollider2D>();
        sprite = GetComponent<SpriteRenderer>();
        standingSize = hitbox.size;
        standingOffset = hitbox.offset;
    }

    private void Update()
    {
        if (frozen) return;

        bool left = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
        bool right = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
        move = (right ? 1 : 0) - (left ? 1 : 0);
        sprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        duck = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
        if (Input.GetKeyDown(KeyCode.Space)) jumpRequestedUntil = Time.time + .12f;
        if (move != 0) sprite.flipX = move < 0;
    }

    private void FixedUpdate()
    {
        if (frozen) return;

        Bounds bounds = hitbox.bounds;
        Collider2D support = Physics2D.OverlapBox(
            new Vector2(bounds.center.x, bounds.min.y - .045f),
            new Vector2(bounds.size.x * .8f, .16f), 0, ground);
        KitchenLift lift = support ? support.GetComponent<KitchenLift>() : null;
        float carrierSpeed = lift ? lift.VerticalSpeed : 0;
        bool grounded = support && bounds.min.y >= support.bounds.max.y - .12f
            && body.velocity.y <= Mathf.Max(0, carrierSpeed) + .18f;
        if (grounded) groundedUntil = Time.time + .09f;

        bool crouching = duck && grounded;
        float height = crouching ? standingSize.y * .56f : standingSize.y;
        hitbox.size = new Vector2(standingSize.x, height);
        hitbox.offset = standingOffset - Vector2.up * ((standingSize.y - height) / 2);

        Vector2 velocity = body.velocity;
        if (grounded && lift) velocity.y = carrierSpeed;
        float speed = crouching ? walkSpeed * .5f : sprint ? runSpeed : walkSpeed;
        velocity.x = move * speed;
        if (!crouching && Time.time <= groundedUntil && Time.time <= jumpRequestedUntil)
        {
            velocity.y = jumpSpeed;
            grounded = false;
            groundedUntil = jumpRequestedUntil = -1;
        }

        body.velocity = velocity;
        animator.SetFloat("Speed", Mathf.Abs(velocity.x));
        animator.SetFloat("Height", velocity.y);
        animator.SetBool("Grounded", grounded);
        animator.SetBool("Ducking", crouching);
    }

    public void PlaceAt(Vector2 point)
    {
        body.position = point;
        transform.position = point;
        body.velocity = Vector2.zero;
        hitbox.size = standingSize;
        hitbox.offset = standingOffset;
        groundedUntil = jumpRequestedUntil = -1;
    }

    public void Freeze()
    {
        frozen = true;
        body.velocity = Vector2.zero;
        animator.SetFloat("Speed", 0);
        animator.SetBool("Ducking", false);
    }

    internal IEnumerator WalkIntoDoorway(float doorX)
    {
        Freeze();
        body.simulated = false;
        animator.SetBool("Grounded", true);
        animator.SetFloat("Height", 0);
        animator.SetFloat("Speed", walkSpeed * .6f);

        Vector3 start = transform.position;
        Vector3 threshold = new Vector3(doorX, start.y, start.z);
        Vector3 fullSize = transform.localScale;
        Color originalColor = sprite.color;
        sprite.flipX = doorX < start.x;

        const float seconds = .9f;
        for (float elapsed = 0; elapsed < seconds; elapsed += Time.deltaTime)
        {
            float progress = elapsed / seconds;
            float intoDoor = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.48f, 1, progress));
            transform.position = Vector3.Lerp(start, threshold, progress) + Vector3.up * (.18f * intoDoor);
            transform.localScale = fullSize * Mathf.Lerp(1, .78f, intoDoor);
            sprite.color = new Color(originalColor.r, originalColor.g, originalColor.b, originalColor.a * (1 - intoDoor));
            yield return null;
        }
        animator.SetFloat("Speed", 0);
        sprite.enabled = false;
    }

    public void SetInputLocked(bool locked)
    {
        if (locked)
        {
            jumpRequestedUntil = -1;
            Freeze();
        }
        else
        {
            frozen = false;
        }
    }
}
