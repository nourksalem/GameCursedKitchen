using UnityEngine;

public class KitchenExitMagic : MonoBehaviour
{
    public SpriteRenderer door;
    public Sprite aura;
    public Sprite rune;
    public Sprite smoke;

    private Bounds frame;
    private SpriteRenderer halo;
    private SpriteRenderer seal;
    private readonly SpriteRenderer[] wisps = new SpriteRenderer[4];

    private void Start()
    {
        SpriteRenderer surround = GetComponent<SpriteRenderer>();
        frame = surround.bounds;
        surround.color = new Color(.85f, .71f, 1);

        halo = AddEffect("Violet doorway halo", aura, surround.sortingOrder + 1);
        halo.transform.position = frame.center + Vector3.up * (frame.size.y * .075f);
        SizeEffect(halo, frame.size.x * 1.21f, frame.size.y * 1.12f);

        seal = AddEffect("Glowing exit rune", rune, surround.sortingOrder + 2);
        seal.transform.position = new Vector3(frame.center.x, frame.max.y - frame.size.y * .045f, frame.center.z);
        SizeEffect(seal, frame.size.x * .25f, frame.size.x * .24f);

        for (int i = 0; i < wisps.Length; i++)
            wisps[i] = AddEffect("Rising violet smoke", smoke, surround.sortingOrder + 3);
    }

    private void Update()
    {
        bool open = !door.enabled;
        float pulse = .5f + .5f * Mathf.Sin(Time.time * 2.6f);
        halo.color = new Color(.81f, .65f, 1, (open ? .74f : .46f) + .16f * pulse);
        seal.color = new Color(.93f, .75f, 1, .72f + .26f * pulse);

        for (int i = 0; i < wisps.Length; i++)
        {
            float age = Mathf.Repeat(Time.time * .48f + (float)i / wisps.Length, 1);
            float drift = Mathf.Sin(age * Mathf.PI + i) * .09f;
            float side = i % 2 == 0 ? -1 : 1;
            float x = frame.center.x + frame.size.x * (side * .29f + drift - age * (open ? .32f : .13f));
            float y = frame.min.y + frame.size.y * (.03f + age * (open ? .91f : .62f));
            SpriteRenderer wisp = wisps[i];
            wisp.transform.position = new Vector3(x, y, frame.center.z);
            wisp.transform.rotation = Quaternion.Euler(0, 0, Mathf.Lerp(-18, 32, age) * side);
            SizeEffect(wisp, frame.size.x * (.34f + age * .42f), frame.size.y * (.09f + age * .16f));
            float fade = Mathf.Sin(age * Mathf.PI);
            wisp.color = new Color(.91f, .55f, 1, fade * (open ? .61f : .35f));
        }
    }

    private SpriteRenderer AddEffect(string objectName, Sprite art, int order)
    {
        var effect = new GameObject(objectName).AddComponent<SpriteRenderer>();
        effect.transform.SetParent(transform, false);
        effect.sprite = art;
        effect.sortingOrder = order;
        return effect;
    }

    private static void SizeEffect(SpriteRenderer effect, float width, float height)
    {
        Vector3 source = effect.sprite.bounds.size;
        Vector3 parent = effect.transform.parent.lossyScale;
        effect.transform.localScale = new Vector3(width / (source.x * parent.x), height / (source.y * parent.y), 1);
    }
}
