using UnityEngine;

public class HideoutPip : MonoBehaviour
{
    public Animator spirit;
    public SpriteRenderer glow;
    private Vector3 home;

    public void Show(Vector3 position)
    {
        home = position;
        transform.position = home;
        gameObject.SetActive(true);
    }

    public void Speak(bool talking)
    {
        spirit.Play(talking ? "Talking" : "Floating");
    }

    private void Update()
    {
        transform.position = home + Vector3.up * (Mathf.Sin(Time.time * 2.1f) * .14f);
        Color tint = glow.color;
        tint.a = .36f + .12f * Mathf.Sin(Time.time * 3.3f);
        glow.color = tint;
    }
}
