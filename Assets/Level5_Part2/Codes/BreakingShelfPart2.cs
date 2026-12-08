using UnityEngine;

// Put this on the shelf that breaks.
// Mina steps on it -> it shakes red -> after breakTime it disappears
// -> after comeBackTime it appears again (so she can try again).
public class BreakingShelfPart2 : MonoBehaviour
{
    public float breakTime = 1.5f;     // seconds before it breaks
    public float comeBackTime = 3f;    // seconds before it comes back
    public AudioClip breakSound;       // optional

    private SpriteRenderer sr;
    private BoxCollider2D box;
    private Vector3 startPos;

    private bool isShaking = false;
    private bool isBroken = false;
    private float timer = 0f;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        box = GetComponent<BoxCollider2D>();
        startPos = transform.position;
    }

    void Update()
    {
        if (isShaking == true)
        {
            timer += Time.deltaTime;

            // small shake + turn red as a warning
            transform.position = startPos + new Vector3(Random.Range(-0.05f, 0.05f), 0, 0);
            sr.color = new Color(1f, 0.5f, 0.5f);

            if (timer >= breakTime)
            {
                Break();
            }
        }
        else if (isBroken == true)
        {
            timer += Time.deltaTime;

            if (timer >= comeBackTime)
            {
                ComeBack();
            }
        }
    }

    void OnCollisionEnter2D(Collision2D other)
    {
        if (other.gameObject.CompareTag("Player") && isShaking == false && isBroken == false)
        {
            isShaking = true;
            timer = 0f;
        }
    }

    void Break()
    {
        isShaking = false;
        isBroken = true;
        timer = 0f;

        transform.position = startPos;
        sr.enabled = false;     // hide the picture
        box.enabled = false;    // Mina falls through

        if (breakSound != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMusicSFX(breakSound);
        }
    }

    void ComeBack()
    {
        isBroken = false;
        timer = 0f;

        sr.enabled = true;
        box.enabled = true;
        sr.color = Color.white;
    }
}
