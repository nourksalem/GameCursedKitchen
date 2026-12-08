using System;
using UnityEngine;

[DefaultExecutionOrder(100)]
public sealed class KitchenAtmosphere : MonoBehaviour
{
    [Serializable]
    public sealed class Parallax
    {
        public Transform root;
        public Vector2 cameraFollow;
    }

    [Serializable]
    public sealed class HangingProp
    {
        public Transform pivot;
        public float sway;
        public float lift;
        public float speed;
        public float phase;
        [NonSerialized] public Vector3 home;
    }

    [Header("Camera depth")]
    public Camera view;
    public Parallax[] layers;
    public HangingProp[] hangingProps;
    public SpriteRenderer[] lanternGlows;
    public Transform ambientParticles;

    [Header("Shadows and light")]
    public KitchenMina mina;
    public SpriteRenderer contactShadow;
    public SpriteRenderer arenaGlow;
    public SpriteRenderer hearthBloom;

    [Header("Steam and event effects")]
    public Sprite steamWarning;
    public Sprite steamBurst;
    public ParticleSystem[] ventParticles;
    public ParticleSystem deflectParticles;
    public ParticleSystem charmParticles;
    public ParticleSystem hearthParticles;

    private bool[] ventActive;
    private Vector3 hearthOrigin;
    private float hearthTime = -10;

    private void Awake()
    {
        ventActive = new bool[ventParticles.Length];
        hearthOrigin = hearthBloom.transform.localScale;
        foreach (HangingProp prop in hangingProps)
            prop.home = prop.pivot.localPosition;
    }

    private void LateUpdate()
    {
        float now = Time.time;
        Vector3 cameraPosition = view.transform.position;
        foreach (Parallax layer in layers)
        {
            layer.root.localPosition = new Vector3(
                (cameraPosition.x - 9) * layer.cameraFollow.x,
                (cameraPosition.y - 3) * layer.cameraFollow.y);
        }
        ambientParticles.position = new Vector3(cameraPosition.x, cameraPosition.y + 1.1f);

        foreach (HangingProp prop in hangingProps)
        {
            float cycle = now * prop.speed + prop.phase;
            prop.pivot.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(cycle) * prop.sway);
            prop.pivot.localPosition = prop.home + Vector3.up * (Mathf.Sin(cycle) * prop.lift);
        }

        foreach (SpriteRenderer glow in lanternGlows)
        {
            Color tint = glow.color;
            float seed = glow.transform.position.x * .17f;
            tint.a = .44f + Mathf.PerlinNoise(seed, now * 4.4f) * .23f;
            glow.color = tint;
        }

        Color arena = arenaGlow.color;
        arena.a = .28f + Mathf.Sin(now * 2.5f) * .07f;
        arenaGlow.color = arena;

        float warmth = Mathf.Clamp01((now - hearthTime) / 2);
        if (hearthTime < 0) warmth = 0;
        hearthBloom.transform.localScale = hearthOrigin * (1 + warmth * .5f);
        hearthBloom.color = new Color(1, .74f, .37f, Mathf.Lerp(.18f, .72f, warmth));

        UpdateContactShadow();
    }

    private void UpdateContactShadow()
    {
        Bounds bounds = mina.Hitbox.bounds;
        Vector2 origin = new Vector2(bounds.center.x, bounds.min.y + .09f);
        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, 3, mina.ground);
        contactShadow.enabled = hit.collider != null;
        if (!contactShadow.enabled) return;

        float height = Mathf.Clamp01(hit.distance / 3);
        contactShadow.transform.position = new Vector3(origin.x + .12f, hit.point.y + .025f);
        Vector3 size = contactShadow.sprite.bounds.size;
        contactShadow.transform.localScale = new Vector3(
            (1.15f + height * .45f) / size.x, (.19f + height * .13f) / size.y, 1);
        contactShadow.color = new Color(.015f, .019f, .04f, Mathf.Lerp(.82f, .2f, height));
    }

    public void SetVent(int index, SpriteRenderer sprite, bool warning, bool blasting)
    {
        sprite.sprite = blasting ? steamBurst : steamWarning;
        var particles = ventParticles[index];
        if (blasting && !ventActive[index])
            particles.Play();
        else if (!blasting && ventActive[index])
            particles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        ventActive[index] = blasting;

        Color tint = Color.white;
        tint.a = blasting ? .74f + Mathf.Sin(Time.time * 18) * .13f : warning ? .42f : 0;
        sprite.color = tint;
    }

    public void Deflect(Vector2 point) => Burst(deflectParticles, point, 9);

    public void BreakCharm(Vector2 point, bool finalHit) => Burst(charmParticles, point, finalHit ? 19 : 8);

    public void LightHearth(Vector2 point)
    {
        hearthTime = Time.time;
        Burst(hearthParticles, point, 24);
    }

    private static void Burst(ParticleSystem particles, Vector2 point, int count)
    {
        particles.transform.position = point;
        if (!particles.isPlaying) particles.Play();
        particles.Emit(count);
    }
}
