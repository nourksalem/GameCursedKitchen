using UnityEngine;

public class HideoutEmber : MonoBehaviour
{
    public HideoutLevel level;
    public SpriteRenderer ember, warning;
    public AudioClip pop;

    private float elapsed;
    private int direction;
    private bool cycling, flying, spent;

    private void Update()
    {
        float delta = level.mina.transform.position.x - transform.position.x;
        if (!level.CanExplore || Mathf.Abs(delta) > 5.3f)
        {
            cycling = flying = false;
            ember.enabled = warning.enabled = false;
            return;
        }

        if (!cycling)
        {
            if (Mathf.Abs(delta) > 3.7f) return;
            direction = delta < 0 ? -1 : 1;
            cycling = true;
            spent = false;
            elapsed = 0;
        }

        elapsed += Time.deltaTime;
        warning.enabled = elapsed < .72f;
        warning.color = new Color(.85f, .52f, 1, .55f + .27f * Mathf.Sin(elapsed * 20));
        flying = elapsed >= .72f && elapsed < 1.92f && !spent;
        ember.enabled = flying;
        if (flying)
        {
            float progress = (elapsed - .72f) / 1.20f;
            var position = transform.position + new Vector3(direction * progress * 4.7f,
                .43f + .16f * Mathf.Sin(progress * Mathf.PI), 0);
            ember.transform.position = position;
            if (level.mina.Hitbox.bounds.min.y < level.floorY + .82f &&
                Mathf.Abs(level.mina.transform.position.x - position.x) < .54f)
            {
                spent = true;
                level.TakeHit();
            }
        }
        if (elapsed >= 3.15f) cycling = false;
    }

    public void TryDispel()
    {
        if (!flying || spent) return;
        float distance = ember.transform.position.x - level.mina.transform.position.x;
        if (Mathf.Abs(distance) > 1.55f ||
            (Mathf.Abs(distance) > .34f && (distance > 0) != level.mina.FacingRight)) return;
        spent = true;
        ember.enabled = false;
        flying = false;
        level.sounds.PlayOneShot(pop, .37f);
        level.ui.Notify("Ember scattered");
    }
}
