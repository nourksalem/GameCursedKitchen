using UnityEngine;

// Gentle float and glow pulse for the Moonberry, its glow and the exit arrow ("a sparkling item marks something useful").
public class Bobbing : MonoBehaviour
{
    public float amplitude = 0.1f;
    public float speed = 2.2f;
    public float pulse = 0.08f;       //scale pulse (0 = none)
    public SpriteRenderer glow;       //optional sprite whose alpha breathes
    public float glowMinAlpha = 0.45f;
    public float glowMaxAlpha = 0.9f;

    private Vector3 startPosition;
    private Vector3 startScale;

    void Start()
    {
        startPosition = transform.localPosition;
        startScale = transform.localScale;
    }

    void Update()
    {
        float s = Mathf.Sin(Time.time * speed);
        transform.localPosition = startPosition + Vector3.up * s * amplitude;
        transform.localScale = startScale * (1f + s * pulse);
        if (glow != null)
        {
            Color c = glow.color;
            c.a = Mathf.Lerp(glowMinAlpha, glowMaxAlpha, (s + 1f) * 0.5f);
            glow.color = c;
        }
    }
}
