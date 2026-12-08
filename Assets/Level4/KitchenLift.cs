using UnityEngine;

[DefaultExecutionOrder(-30)]
[RequireComponent(typeof(Rigidbody2D))]
public sealed class KitchenLift : MonoBehaviour
{
    public float travel = 4;
    public float transitSeconds = 2.5f;
    public float holdSeconds = 1.25f;
    public float initialDelay;
    public Transform chain;
    public float chainTop;
    private Rigidbody2D body;
    private Vector2 bottom;
    private float elapsed;

    public float VerticalSpeed { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bottom = body.position;
        elapsed = -initialDelay;
    }

    private void FixedUpdate()
    {
        elapsed += Time.fixedDeltaTime;
        float half = holdSeconds + transitSeconds;
        float phase = Mathf.Repeat(Mathf.Max(0, elapsed), half * 2);
        float progress = phase < half
            ? Mathf.Clamp01((phase - holdSeconds) / transitSeconds)
            : 1 - Mathf.Clamp01((phase - half - holdSeconds) / transitSeconds);
        float y = bottom.y + travel * Mathf.SmoothStep(0, 1, progress);
        VerticalSpeed = (y - body.position.y) / Time.fixedDeltaTime;
        body.MovePosition(new Vector2(bottom.x, y));
    }

    private void LateUpdate()
    {
        float bottomHook = transform.position.y + .28f;
        float length = Mathf.Max(.15f, chainTop - bottomHook);
        chain.position = new Vector3(transform.position.x, bottomHook + length / 2);
        Vector3 scale = chain.localScale;
        scale.y = length / chain.GetComponent<SpriteRenderer>().sprite.bounds.size.y;
        chain.localScale = scale;
    }
}
