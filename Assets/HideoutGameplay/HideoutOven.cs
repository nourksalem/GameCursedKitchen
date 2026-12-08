using System.Collections;
using UnityEngine;

public class HideoutOven : MonoBehaviour
{
    public enum State { Idle, Locked, Cleansing, Activated, Cooking, Completed }
    public Animator violetFlame, goldFlame, cleanseBurst;
    public ParticleSystem steam, sparks;
    public SpriteRenderer glow, plate;
    public AudioSource fire;
    public AudioClip cleansingSound, cookingSound, completeSound;
    public State Current { get; private set; }

    private void Start()
    {
        Set(State.Idle);
        StartCoroutine(Seal());
    }

    private IEnumerator Seal()
    {
        yield return new WaitForSeconds(.4f);
        if (Current == State.Idle) Set(State.Locked);
    }

    public void Set(State state)
    {
        Current = state;
        bool cursed = state == State.Idle || state == State.Locked;
        bool warm = state == State.Activated || state == State.Cooking || state == State.Completed;
        violetFlame.gameObject.SetActive(cursed);
        goldFlame.gameObject.SetActive(warm);
        cleanseBurst.gameObject.SetActive(state == State.Cleansing);
        if (state == State.Cleansing)
        {
            cleanseBurst.Play("Effect", 0, 0);
            fire.PlayOneShot(cleansingSound, .55f);
            sparks.Emit(34);
        }
        if (state == State.Cooking)
        {
            steam.Play();
            fire.PlayOneShot(cookingSound, .45f);
        }
        if (state == State.Completed)
        {
            steam.Stop();
            plate.enabled = true;
            sparks.Emit(27);
            fire.PlayOneShot(completeSound, .5f);
        }
    }

    private void Update()
    {
        Color desired = Current == State.Locked || Current == State.Idle
            ? new Color(.61f, .24f, 1, .53f)
            : new Color(1, .54f, .17f, .61f);
        desired.a *= .89f + .11f * Mathf.Sin(Time.time * 9);
        glow.color = Color.Lerp(glow.color, desired, Time.deltaTime * 5);
    }
}
