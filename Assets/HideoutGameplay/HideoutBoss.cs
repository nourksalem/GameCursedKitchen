using System.Collections;
using UnityEngine;

public class HideoutBoss : MonoBehaviour
{
    public HideoutLevel level;
    public SpriteRenderer wizard, creature, charge;
    public SpriteRenderer[] waves;
    public ParticleSystem summon;
    public GameObject arenaBoundary;
    public AudioSource sounds;
    public AudioClip attackSound, hitSound;
    public Vector2 EntryPoint;

    private enum State { Waiting, Circling, Windup, Attacking, Staggered, Defeated }
    private enum Attack { Charge, Wave, Slam }

    private const float Left = 46.5f, Right = 58.4f;
    private const int FullHealth = 8;
    private static readonly Color Gold = new Color(1, .77f, .41f);
    private static readonly Color Violet = new Color(.73f, .38f, 1);
    private static readonly Color Red = new Color(1, .34f, .34f);
    private int health = FullHealth;
    private int attackCount;
    private State state;
    private Attack currentAttack;
    private bool parried, hitDuringWindup;
    private float nextHit;
    private Vector3 normalScale;
    private LineRenderer outline;
    private bool Enraged => health <= FullHealth / 2;
    private float RestY => level.floorY + 1.7f;

    public void ShowWizard()
    {
        gameObject.SetActive(true);
        wizard.enabled = true;
    }

    public void Summon()
    {
        normalScale = creature.transform.localScale;
        outline = new GameObject("Wraith attack outline").AddComponent<LineRenderer>();
        outline.transform.SetParent(transform, false);
        outline.sharedMaterial = charge.sharedMaterial;
        outline.sortingLayerID = level.mina.Sprite.sortingLayerID;
        outline.sortingOrder = level.mina.Sprite.sortingOrder + 1;
        outline.useWorldSpace = true;
        outline.loop = true;
        outline.numCornerVertices = 3;
        outline.startWidth = outline.endWidth = .045f;
        outline.enabled = false;
        arenaBoundary.SetActive(true);
        StartCoroutine(FadeWizard());
        creature.enabled = true;
        summon.Emit(55);
        level.ui.bossBar.SetActive(true);
        level.ui.bossHealth.value = 1;
        StartCoroutine(AttackLoop());
    }

    public void TryStrike()
    {
        if (state == State.Waiting || state == State.Attacking || state == State.Defeated || Time.time < nextHit) return;
        Vector2 distance = creature.transform.position - level.mina.transform.position;
        if (Mathf.Abs(distance.x) > 2.1f || Mathf.Abs(distance.y) > 1.9f) return;
        if (Mathf.Abs(distance.x) > .64f && level.mina.FacingRight != (distance.x > 0)) return;

        bool staggered = state == State.Staggered;
        if (!staggered && hitDuringWindup) return;
        if (!staggered) hitDuringWindup = true;

        nextHit = Time.time + .30f;
        bool wasEnraged = Enraged;
        health = Mathf.Max(0, health - (staggered ? 2 : 1));
        level.ui.bossHealth.value = health / (float)FullHealth;
        sounds.PlayOneShot(hitSound, staggered ? .65f : .41f);
        Burst(creature.transform.position, staggered ? 20 : 8);
        if (health == 0)
        {
            StopAllCoroutines();
            StartCoroutine(Defeat());
            return;
        }

        if (!wasEnraged && Enraged)
        {
            level.ui.Notify("The Wraith is enraged. Watch for the red slam mark.");
            Burst(creature.transform.position, 28);
        }
    }

    private IEnumerator AttackLoop()
    {
        while (health > 0)
        {
            state = State.Circling;
            parried = hitDuringWindup = false;
            float playerX = level.mina.transform.position.x;
            // Keep the Wraith near enough to reach after dodging.
            float side = creature.transform.position.x > playerX ? 1 : -1;
            if (playerX + side * 3.6f > Right || playerX + side * 3.6f < Left) side = -side;
            float launch = Mathf.Clamp(playerX + side * 3.6f, Left, Right);
            level.ui.bossHint.text = "F   Swing the pan     •     H   Eat pancakes";
            yield return MoveTo(new Vector3(launch, RestY, 0), .39f, .28f);
            creature.flipX = side < 0;

            if (!Enraged) currentAttack = (attackCount % 2 == 0) ? Attack.Charge : Attack.Wave;
            else currentAttack = attackCount % 3 == 2 ? Attack.Slam : attackCount % 3 == 0 ? Attack.Charge : Attack.Wave;
            attackCount++;

            switch (currentAttack)
            {
                case Attack.Charge: yield return Dash(); break;
                case Attack.Wave: yield return GroundWave(); break;
                case Attack.Slam: yield return Slam(); break;
            }

            state = State.Staggered;
            creature.transform.localScale = normalScale * .93f;
            level.ui.bossHint.text = parried ? "Parried!   •   Get close and swing again"
                : "Wraith staggered   •   Get close and press F";
            yield return new WaitForSeconds(parried ? 1.62f : Enraged ? 1.23f : 1.43f);
            creature.transform.localScale = normalScale;
        }
    }

    private IEnumerator Dash()
    {
        Vector3 start = creature.transform.position;
        float direction = level.mina.transform.position.x < start.x ? -1 : 1;
        float to = Mathf.Clamp(level.mina.transform.position.x + direction * 1.25f, Left, Right);
        yield return Warn(start.x, to, Enraged ? .63f : .80f, Red, "Charge   •   Jump or swing just before contact");
        state = State.Attacking;
        sounds.PlayOneShot(attackSound, .52f);
        creature.transform.localScale = Vector3.Scale(normalScale, new Vector3(1.14f, .89f, 1));

        Vector3 end = new Vector3(to, RestY - .35f, 0);
        float duration = Mathf.Clamp(Mathf.Abs(to - start.x) / 12f, .26f, .47f);
        for (float time = 0; time < duration; time += Time.deltaTime)
        {
            float previous = creature.transform.position.x;
            creature.transform.position = Vector3.Lerp(start, end, (time + Time.deltaTime) / duration);
            if (CheckHit(previous, creature.transform.position.x, .50f, .84f, direction))
            {
                creature.transform.position = new Vector3(
                    Mathf.Clamp(level.mina.transform.position.x - direction * 1.22f, Left, Right), end.y, 0);
                yield break;
            }
            yield return null;
        }
        creature.transform.position = end;
    }

    private IEnumerator GroundWave()
    {
        float from = creature.transform.position.x;
        float direction = level.mina.transform.position.x < from ? -1 : 1;
        int count = Enraged ? 2 : 1;
        yield return Warn(from, direction > 0 ? Right : Left, .63f, Violet,
            count == 2 ? "Double wave   •   Jump over the violet waves" : "Ground wave   •   Jump or swat it with F");
        state = State.Attacking;
        sounds.PlayOneShot(attackSound, .44f);

        int deflected = 0;
        float approachX = Mathf.Clamp(level.mina.transform.position.x - direction * 1.18f, Left, Right);
        const float waveSpeed = 7.9f, delay = .32f;
        for (float t = 0; t < (count == 2 ? 1.35f : 1.05f); t += Time.deltaTime)
        {
            for (int i = 0; i < count; i++)
            {
                float age = t - i * delay;
                if (age < 0 || (deflected & (1 << i)) != 0) continue;
                SpriteRenderer wave = waves[i];
                float x = from + direction * age * waveSpeed;
                float last = from + direction * Mathf.Max(0, age - Time.deltaTime) * waveSpeed;
                wave.enabled = x >= Left - .5f && x <= Right + .5f;
                wave.transform.position = new Vector3(x, level.floorY + .33f, 0);
                if (wave.enabled && CheckHit(last, x, .26f, .59f, direction))
                {
                    deflected |= 1 << i;
                    wave.enabled = false;
                }
            }
            float progress = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - .18f) / .78f));
            creature.transform.position = new Vector3(Mathf.Lerp(from, approachX, progress), RestY - .26f * progress, 0);
            yield return null;
        }
        HideWarnings();
    }

    private IEnumerator Slam()
    {
        float x = Mathf.Clamp(level.mina.transform.position.x, Left + .4f, Right - .4f);
        yield return MoveTo(new Vector3(x, RestY + 1.4f, 0), .25f, 0);
        yield return Warn(x - 1.02f, x + 1.02f, .84f, Red, "Slam   •   Move out of the red circle");
        state = State.Attacking;
        level.ui.bossHint.text = "Clear the impact zone";
        sounds.PlayOneShot(attackSound, .69f);
        Vector3 impact = new Vector3(x, RestY - .39f, 0);
        yield return MoveTo(impact, .18f, 0);
        Burst(new Vector3(x, level.floorY + .34f, 0), 35);
        Bounds player = level.mina.Hitbox.bounds;
        if (player.max.x > x - 1.22f && player.min.x < x + 1.22f
            && player.min.y < level.floorY + 1.32f)
            level.TakeHit();
    }

    private IEnumerator Warn(float from, float to, float seconds, Color tint, string hint)
    {
        state = State.Windup;
        level.ui.bossHint.text = hint;
        charge.enabled = true;
        float height = currentAttack == Attack.Slam ? .47f : .26f;
        charge.transform.position = new Vector3((from + to) * .5f, level.floorY + height * .40f, 0);
        charge.transform.localScale = new Vector3((Mathf.Abs(from - to) + .75f) / charge.sprite.bounds.size.x,
            height / charge.sprite.bounds.size.y, 1);
        DrawOutline(from, to, tint);
        sounds.PlayOneShot(hitSound, .23f);
        for (float t = 0; t < seconds; t += Time.deltaTime)
        {
            tint.a = .74f + .25f * Mathf.Sin(t * 23);
            charge.color = tint;
            Color edge = tint;
            edge.a = .78f + .20f * Mathf.Sin(t * 23);
            outline.startColor = outline.endColor = edge;
            float pulse = Mathf.Sin(t / seconds * Mathf.PI);
            creature.transform.localScale = Vector3.Scale(normalScale, new Vector3(1 - .07f * pulse, 1 + .1f * pulse, 1));
            yield return null;
        }
        creature.transform.localScale = normalScale;
        charge.enabled = outline.enabled = false;
    }

    private void DrawOutline(float from, float to, Color tint)
    {
        float left = Mathf.Min(from, to) - .30f;
        float right = Mathf.Max(from, to) + .30f;
        float floor = level.floorY + .13f;
        if (currentAttack == Attack.Slam)
        {
            const int segments = 20;
            outline.positionCount = segments;
            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2;
                outline.SetPosition(i, new Vector3((left + right) * .5f + Mathf.Cos(angle) * (right - left) * .5f,
                    floor + Mathf.Sin(angle) * .13f, 0));
            }
        }
        else
        {
            outline.positionCount = 4;
            outline.SetPosition(0, new Vector3(left, floor - .06f, 0));
            outline.SetPosition(1, new Vector3(right, floor - .06f, 0));
            outline.SetPosition(2, new Vector3(right, floor + .12f, 0));
            outline.SetPosition(3, new Vector3(left, floor + .12f, 0));
        }
        outline.startColor = outline.endColor = tint;
        outline.enabled = true;
    }

    private IEnumerator MoveTo(Vector3 destination, float seconds, float rise)
    {
        Vector3 source = creature.transform.position;
        for (float t = 0; t < seconds; t += Time.deltaTime)
        {
            float progress = Mathf.SmoothStep(0, 1, t / seconds);
            creature.transform.position = Vector3.Lerp(source, destination, progress)
                + Vector3.up * (rise * Mathf.Sin(progress * Mathf.PI));
            yield return null;
        }
        creature.transform.position = destination;
    }

    private bool CheckHit(float previous, float x, float reach, float jumpHeight, float direction)
    {
        Bounds player = level.mina.Hitbox.bounds;
        if (player.min.y > level.floorY + jumpHeight ||
            player.max.x < Mathf.Min(previous, x) - reach || player.min.x > Mathf.Max(previous, x) + reach)
            return false;

        if (!level.TryPanParry(direction))
        {
            level.TakeHit();
            return false;
        }

        parried = true;
        Burst(player.center + Vector3.right * (-direction * .38f), 20);
        sounds.PlayOneShot(hitSound, .72f);
        level.ui.bossHint.text = "Parried!";
        return true;
    }

    private void LateUpdate()
    {
        if (state == State.Waiting || state == State.Defeated) return;
        if (Time.time < nextHit - .15f) creature.color = new Color(1, .52f, .64f);
        else if (state == State.Staggered) creature.color = Gold;
        else creature.color = Enraged ? new Color(1, .78f, .87f) : Color.white;
    }

    private IEnumerator FadeWizard()
    {
        Color tint = wizard.color;
        for (float time = 0; time < .34f; time += Time.deltaTime)
        {
            tint.a = 1 - time / .34f;
            wizard.color = tint;
            yield return null;
        }
        wizard.enabled = false;
    }

    private void HideWarnings()
    {
        charge.enabled = outline.enabled = false;
        foreach (SpriteRenderer wave in waves) wave.enabled = false;
    }

    private void Burst(Vector3 point, int amount)
    {
        summon.transform.position = point;
        summon.Emit(amount);
    }

    private IEnumerator Defeat()
    {
        state = State.Defeated;
        wizard.enabled = false;
        HideWarnings();
        Burst(creature.transform.position, 58);
        Color color = creature.color;
        Vector3 from = creature.transform.position;
        Vector3 size = creature.transform.localScale;
        level.ui.bossHint.text = "The curse is breaking";
        for (float time = 0; time < .76f; time += Time.deltaTime)
        {
            float progress = time / .76f;
            color.a = 1 - progress;
            creature.color = color;
            creature.transform.position = from + Vector3.up * (.57f * progress);
            creature.transform.localScale = size * (1 + .16f * progress);
            yield return null;
        }
        creature.enabled = false;
        arenaBoundary.SetActive(false);
        level.DefeatBoss();
    }
}
