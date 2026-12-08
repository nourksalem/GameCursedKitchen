using System.Collections;
using UnityEngine;

public class HideoutLevel : MonoBehaviour
{
    private const int MasterPan = 3;
    private const int Pancakes = 4;
    private const float CookingSeconds = 5;

    public KitchenMina mina;
    public PlayerStats stats;
    public CameraFlow cameraFollow;
    public HideoutUI ui;
    public HideoutPip pip;
    public HideoutOven oven;
    public HideoutBoss boss;
    public SpriteRenderer[] candleLights;
    public Transform panDoor, stove, bossDoor, spawn;
    public SpriteRenderer panReveal, unlockedSeal;
    public ParticleSystem discovery, healing, doorBurst;
    public AudioSource sounds;
    public AudioClip correctSound, wrongSound, discoverySound, healSound;

    private readonly bool[] inspected = new bool[3];
    private int candleStep;
    private bool cookingDone, busy, arena, finished, failed;
    private bool HasPan => Inventory.ingredients[MasterPan];
    private bool HasPancakes => Inventory.ingredients[Pancakes];
    private bool Cleansed => candleStep == candleLights.Length;

    private IEnumerator Start()
    {
        Inventory.ingredients[MasterPan] = false;
        Inventory.ingredients[Pancakes] = false;
        cameraFollow.Target = mina.transform;
        cameraFollow.CameraSpeed = 5;
        cameraFollow.minX = -1.6f;
        cameraFollow.maxX = 52.3f;
        cameraFollow.minY = cameraFollow.maxY = cameraFollow.transform.position.y;
        Lock();
        yield return new WaitForSeconds(.46f);
        foreach (KitchenSceneHandoff banner in FindObjectsOfType<KitchenSceneHandoff>())
            if (banner.showMealArrival) banner.enabled = false;
        yield return Talk(new[] {
            "Wait, Mina! You cannot enter the boss room yet!",
            "Those creatures are far too powerful. You won't survive their attacks without something to protect yourself.",
            "You need to find the Master's Frying Pan. It's hidden somewhere in this kitchen.",
            "With that pan, you can prepare the Golden Hearth Pancakes.",
            "They have powerful healing magic that can restore your health during the final battle.",
            "But first, you must cleanse the magical fire. Look carefully around the kitchen. The candles hold the answer."
        });
        Unlock();
        ui.Notify("The shortest candle lights first. The tallest lights last.");
    }

    private void Update()
    {
        ui.Refresh(stats.health, stats.maxHealth, HasPan, HasPancakes);
        ui.candles.text = "Candles  " + candleStep + " / " + candleLights.Length;
        if (ui.IsTalking)
        {
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return)) ui.Continue();
            return;
        }
        if (failed)
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                PlayerStats.lives = 3;
                UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name);
            }
            return;
        }
        if (busy || finished) return;

        if (mina.transform.position.y < -7)
        {
            mina.PlaceAt(arena ? boss.EntryPoint : (Vector2)spawn.position);
            return;
        }
        if (Input.GetKeyDown(KeyCode.H)) Eat();
        if (arena)
        {
            if (Input.GetKeyDown(KeyCode.F)) boss.TryStrike();
            return;
        }
        int candle = ClosestCandle();
        ui.prompt.text = Prompt(candle);
        ui.objective.text = !Cleansed ? "Cleanse the three candles" : !HasPan ? "Find the Master's Frying Pan"
            : !cookingDone ? "Cook the Golden Hearth Pancakes" : "Speak to Pip at the boss door";
        if (Input.GetKeyDown(KeyCode.E)) Interact(candle);
    }

    private string Prompt(int candle)
    {
        if (candle >= 0) return inspected[candle] ? "E   Activate candle" : "E   Inspect candle";
        if (Near(panDoor) && !HasPan) return "E   Search behind the wooden door";
        if (Near(stove))
            return !Cleansed ? "The fire is sealed by the candles" : !HasPan ? "The Master's Frying Pan is missing"
                : cookingDone ? "The pancakes are ready" : "E   Cook";
        if (Near(bossDoor)) return cookingDone ? "E   Speak to Pip" : "The boss room is still sealed";
        return "";
    }

    private bool Near(Transform point) => Mathf.Abs(mina.transform.position.x - point.position.x) < 1.35f
        && Mathf.Abs(mina.transform.position.y - spawn.position.y) < 1.5f;

    private int ClosestCandle()
    {
        if (Cleansed || Mathf.Abs(mina.transform.position.y - spawn.position.y) > 1.5f) return -1;
        int best = -1;
        float distance = .66f;
        for (int i = 0; i < candleLights.Length; i++)
        {
            float gap = Mathf.Abs(mina.transform.position.x - candleLights[i].transform.position.x);
            if (gap >= distance) continue;
            best = i;
            distance = gap;
        }
        return best;
    }

    private void Interact(int candle)
    {
        if (candle >= 0) ActivateCandle(candle);
        else if (!HasPan && Near(panDoor)) StartCoroutine(RevealPan());
        else if (Near(stove) && Cleansed && HasPan && !cookingDone) StartCoroutine(Cook());
        else if (Near(bossDoor) && cookingDone) StartCoroutine(OpenBossRoom());
    }

    private void ActivateCandle(int candle)
    {
        SpriteRenderer light = candleLights[candle];
        if (!inspected[candle])
        {
            inspected[candle] = true;
            light.enabled = true;
            light.color = new Color(.71f, .4f, 1, .8f);
            string hint = candle == 0 ? "The shortest candle. Its mark shows one dot."
                : candle == 1 ? "The middle candle. Its mark shows two dots."
                : "The tallest candle. Its mark shows three dots.";
            ui.Notify(hint);
            return;
        }
        if (candle < candleStep)
        {
            ui.Notify("This candle is already lit.");
            return;
        }
        if (candle != candleStep)
        {
            candleStep = 0;
            foreach (SpriteRenderer flame in candleLights) flame.enabled = false;
            StartCoroutine(Flicker(light));
            sounds.PlayOneShot(wrongSound, .43f);
            ui.Notify("The flames flicker. Try the order again.");
            return;
        }

        candleStep++;
        light.enabled = true;
        StartCoroutine(Gild(light, candle));
        sounds.PlayOneShot(correctSound, .44f);
        if (Cleansed) StartCoroutine(Cleanse());
        else ui.Notify("The candle glows gold. Find the next one.");
    }

    private IEnumerator Gild(SpriteRenderer light, int order)
    {
        Color start = new Color(.66f, .30f, 1, .8f);
        Color end = new Color(1, .74f, .24f, .92f);
        for (float time = 0; time < .45f && candleStep > order; time += Time.deltaTime)
        {
            light.color = Color.Lerp(start, end, time / .45f);
            yield return null;
        }
        if (candleStep > order) light.color = end;
    }

    private IEnumerator Flicker(SpriteRenderer light)
    {
        for (int i = 0; i < 4 && candleStep == 0; i++)
        {
            light.enabled = true;
            light.color = new Color(.87f, .20f, .63f, i % 2 == 0 ? .9f : .2f);
            yield return new WaitForSeconds(.065f);
        }
        int index = System.Array.IndexOf(candleLights, light);
        if (index < candleStep) yield break;
        if (light.color.r > .8f) light.enabled = false;
    }

    private IEnumerator Cleanse()
    {
        Lock();
        oven.Set(HideoutOven.State.Cleansing);
        yield return new WaitForSeconds(.87f);
        oven.Set(HideoutOven.State.Activated);
        ui.Notify("The Magical Fire Has Been Cleansed!");
        yield return Talk(new[] {
            "Wonderful! The magical flames have been cleansed!",
            "Now the oven is ready. Find the Master's Frying Pan and prepare those pancakes!"
        });
        Unlock();
    }

    private IEnumerator RevealPan()
    {
        Lock();
        panReveal.enabled = true;
        Vector3 basePosition = panReveal.transform.position;
        discovery.Emit(34);
        sounds.PlayOneShot(discoverySound, .51f);
        for (float time = 0; time < .85f; time += Time.deltaTime)
        {
            panReveal.transform.position = basePosition + Vector3.up * Mathf.Sin(time / .85f * Mathf.PI) * .55f;
            yield return null;
        }
        panReveal.enabled = false;
        Inventory.ingredients[MasterPan] = true;
        ui.Notify("Master's Frying Pan Acquired!");
        Unlock();
    }

    private IEnumerator Cook()
    {
        Lock();
        ui.cooking.SetActive(true);
        oven.Set(HideoutOven.State.Cooking);
        for (float time = 0; time < CookingSeconds; time += Time.deltaTime)
        {
            ui.cookBar.value = time / CookingSeconds;
            yield return null;
        }
        ui.cookBar.value = 1;
        oven.Set(HideoutOven.State.Completed);
        cookingDone = true;
        Inventory.ingredients[Pancakes] = true;
        ui.Notify("Golden Hearth Pancakes ready!");
        yield return new WaitForSeconds(.55f);
        ui.cooking.SetActive(false);
        yield return Talk(new[] {
            "You've done it, Mina! The Golden Hearth Pancakes are ready.",
            "Take them with you. You'll need every bit of strength for what lies ahead."
        });
        Unlock();
    }

    public void Eat()
    {
        if (busy || failed || !HasPancakes) return;
        if (stats.health >= stats.maxHealth)
        {
            ui.Notify("Mina's hearts are already full.");
            return;
        }
        stats.health = Mathf.Min(stats.maxHealth, stats.health + 4);
        Inventory.ingredients[Pancakes] = false;
        oven.plate.enabled = false;
        healing.transform.position = mina.transform.position;
        healing.Emit(40);
        StartCoroutine(HealingFlash());
        sounds.PlayOneShot(healSound, .50f);
        ui.Notify("The pancakes restored Mina's health.");
    }

    private IEnumerator HealingFlash()
    {
        SpriteRenderer sprite = mina.Sprite;
        Color original = sprite.color;
        Color warm = new Color(1, .84f, .43f, original.a);
        for (float time = 0; time < .58f; time += Time.deltaTime)
        {
            sprite.color = Color.Lerp(original, warm, Mathf.Sin(time / .58f * Mathf.PI));
            yield return null;
        }
        sprite.color = original;
    }

    private IEnumerator OpenBossRoom()
    {
        Lock();
        yield return Talk(new[] {"The boss room awaits. Be careful, Mina... Something terrible is waiting for you."});
        unlockedSeal.enabled = true;
        doorBurst.Emit(52);
        sounds.PlayOneShot(discoverySound, .47f);
        yield return new WaitForSeconds(.45f);
        yield return ui.Fade(1, .38f);
        pip.gameObject.SetActive(false);
        mina.PlaceAt(boss.EntryPoint);
        cameraFollow.transform.position = new Vector3(52.3f, cameraFollow.transform.position.y, -10);
        boss.ShowWizard();
        ui.objective.text = "The boss room";
        yield return ui.Fade(0, .55f);
        yield return new WaitForSeconds(1.25f);
        boss.Summon();
        arena = true;
        Unlock();
    }

    public void DefeatBoss()
    {
        finished = true;
        ui.bossBar.SetActive(false);
        ui.objective.text = "The Creature's Hideout is safe";
        ui.prompt.text = "";
        ui.Notify("The creature is defeated!");
        sounds.PlayOneShot(healSound, .65f);
    }

    public void BossHit()
    {
        stats.health = Mathf.Max(0, stats.health - 2);
        sounds.PlayOneShot(wrongSound, .36f);
        if (stats.health > 0) return;
        PlayerStats.lives = Mathf.Max(0, PlayerStats.lives - 1);
        if (PlayerStats.lives == 0)
        {
            boss.gameObject.SetActive(false);
            failed = true;
            Lock();
            ui.objective.text = "Mina is out of lives";
            ui.prompt.text = "R   Try again";
            return;
        }
        stats.health = stats.maxHealth;
        mina.PlaceAt(boss.EntryPoint);
        ui.Notify("Back at the boss room entrance.");
    }

    private IEnumerator Talk(string[] pages)
    {
        float side = mina.transform.position.x > 54 ? -1 : 1;
        pip.Show(mina.transform.position + new Vector3(side * 1.23f, .69f, 0));
        pip.Speak(true);
        ui.Talk(pages);
        while (ui.IsTalking) yield return null;
        pip.Speak(false);
    }

    private void Lock()
    {
        busy = true;
        ui.prompt.text = "";
        mina.SetInputLocked(true);
        mina.GetComponent<Animator>().SetBool("Grounded", true);
    }

    private void Unlock()
    {
        busy = false;
        mina.SetInputLocked(false);
    }
}

