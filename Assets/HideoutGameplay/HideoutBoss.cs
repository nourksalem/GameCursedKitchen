using System.Collections;
using UnityEngine;

public class HideoutBoss : MonoBehaviour
{
    public HideoutLevel level;
    public SpriteRenderer wizard, creature, charge;
    public ParticleSystem summon;
    public GameObject arenaBoundary;
    public AudioSource sounds;
    public AudioClip attackSound, hitSound;
    public Vector2 EntryPoint = new Vector2(48, -3.93f);
    private Vector3 home;
    private int hearts = 4;
    private bool recovering;
    private float nextPlayerHit, nextBossHit;

    public void ShowWizard()
    {
        gameObject.SetActive(true);
        home = creature.transform.position;
        wizard.enabled = true;
    }

    public void Summon()
    {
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
        if (!recovering || hearts == 0 || Time.time < nextBossHit
            || Vector2.Distance(level.mina.transform.position, creature.transform.position) > 2.55f) return;
        nextBossHit = Time.time + .65f;
        hearts--;
        sounds.PlayOneShot(hitSound, .52f);
        level.ui.bossHealth.value = hearts / 4f;
        summon.transform.position = creature.transform.position;
        summon.Emit(15);
        if (hearts != 0) return;
        StopAllCoroutines();
        creature.enabled = charge.enabled = false;
        arenaBoundary.SetActive(false);
        level.DefeatBoss();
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

    private IEnumerator AttackLoop()
    {
        while (hearts > 0)
        {
            recovering = false;
            level.ui.bossHint.text = "Watch the charge, then jump over it";
            charge.enabled = true;
            float target = Mathf.Clamp(level.mina.transform.position.x, 47.5f, 58.4f);
            charge.transform.position = new Vector3(target, EntryPoint.y + .14f, 0);
            yield return new WaitForSeconds(.83f);
            charge.enabled = false;

            sounds.PlayOneShot(attackSound, .48f);
            Vector3 from = creature.transform.position;
            Vector3 endpoint = new Vector3(target, EntryPoint.y + .69f, 0);
            for (float time = 0; time < .63f; time += Time.deltaTime)
            {
                creature.transform.position = Vector3.Lerp(from, endpoint, time / .63f);
                if (Time.time >= nextPlayerHit && Vector2.Distance(level.mina.transform.position, creature.transform.position) < 1.42f)
                {
                    nextPlayerHit = Time.time + 1.25f;
                    level.BossHit();
                }
                yield return null;
            }

            creature.transform.position = endpoint;
            recovering = true;
            level.ui.bossHint.text = "F   Counter with the pan     H   Eat pancakes";
            yield return new WaitForSeconds(1.63f);
            recovering = false;
            for (float time = 0; time < .65f; time += Time.deltaTime)
            {
                creature.transform.position = Vector3.Lerp(endpoint, home, time / .65f);
                yield return null;
            }
            creature.transform.position = home;
        }
    }
}

