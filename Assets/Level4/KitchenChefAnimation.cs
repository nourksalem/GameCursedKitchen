using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class KitchenChefAnimation : MonoBehaviour
{
    public Sprite idle, windup, release, stagger, broken, freed, offer;
    public SpriteRenderer eye;
    private SpriteRenderer body;
    private Sprite resting;
    private float returnAt;

    private void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        resting = idle;
        eye.enabled = false;
    }

    private void Update()
    {
        if (returnAt <= 0 || Time.time < returnAt) return;
        returnAt = 0;
        body.sprite = resting;
        eye.enabled = false;
    }

    public void WindUp(bool faceRight)
    {
        body.flipX = faceRight;
        Show(windup, 0);
        EyeAt(.376f, .605f);
    }

    public void Throw()
    {
        Show(release, .42f);
        EyeAt(.53f, .65f);
    }

    public void Hit(bool freedFromCurse)
    {
        if (freedFromCurse) resting = freed;
        Show(freedFromCurse ? broken : stagger, freedFromCurse ? .84f : .6f);
    }

    public void OfferEggs()
    {
        resting = freed;
        Show(offer, 1.45f);
    }

    private void Show(Sprite pose, float seconds)
    {
        body.sprite = pose;
        returnAt = seconds > 0 ? Time.time + seconds : 0;
        eye.enabled = false;
    }

    private void EyeAt(float x, float y)
    {
        Bounds bounds = body.sprite.bounds;
        float eyeX = Mathf.Lerp(bounds.min.x, bounds.max.x, x);
        eye.transform.localPosition = new Vector3(body.flipX ? -eyeX : eyeX, Mathf.Lerp(bounds.min.y, bounds.max.y, y));
        eye.enabled = true;
    }
}
