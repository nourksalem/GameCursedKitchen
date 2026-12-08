using System.Collections;
using UnityEngine;
using TMPro;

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
    public SpriteRenderer panReveal, unlockedSeal, panClue, panSwing;
    public TMP_Text[] candleMarks;
    public HideoutEmber[] embers;
    public float floorY;
    public ParticleSystem discovery, healing, doorBurst;
    public AudioSource sounds;
    public AudioClip correctSound, wrongSound, discoverySound, healSound;

    private static readonly string[] CandleNames = { "saucer", "pillar", "spire" };
    private static readonly Color Violet = new Color(.73f, .43f, 1, .68f);
    private static readonly Color Gold = new Color(1, .73f, .28f, 1);
    private float lastHitUntil, nextSwing, swingUntil;
    private int candleRevision;
    private bool canParry;
    private Color minaColor;
    private int candleStep;
    private bool cookingDone, busy, arena, finished, failed;
    private bool HasPan => Inventory.ingredients[MasterPan];
    private bool HasPancakes => Inventory.ingredients[Pancakes];
    public bool Cleansed => candleStep == candleLights.Length;
    public bool CanExplore => Cleansed && HasPan && !arena && !busy && !failed && !finished;

    private IEnumerator Start()
    {
        minaColor = mina.Sprite.color;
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
            "The Master's Frying Pan is behind the wooden door on the far left, where you came in.",
            "With that pan, you can prepare the Golden Hearth Pancakes.",
            "They have powerful healing magic that can restore your health during the final battle.",
            "Look for the three purple marks over the candles. Light the one with one dot first, then two, then three."
        });
        Unlock();
        ui.Notify("Only the three marked candles count. Read their dots.");
    }

    private void Update()
    {
        ui.Refresh(stats.health, stats.maxHealth, HasPan, HasPancakes);
        panClue.enabled = Cleansed && !HasPan && !busy;
        UpdatePanSwing();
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
        if (Input.GetKeyDown(KeyCode.F) && HasPan) Strike();
        if (arena) return;
        int candle = ClosestCandle();
        ui.prompt.text = Prompt(candle);
        if (!Cleansed)
        {
            ui.objective.text = "Light the three marked candles";
            ui.candles.text = $"{candleStep} / {candleLights.Length} lit   ·   One dot → two dots → three dots";
        }
        else if (!HasPan)
        {
            ui.objective.text = "Find the Master’s Frying Pan";
            ui.candles.text = "Search behind the wooden door on the far left";
        }
        else
        {
            ui.objective.text = cookingDone ? "Meet Pip at the boss door" : "Find the pancake stove";
            ui.candles.text = !cookingDone ? "Head right   ·   Jump over embers or press F to scatter them"
                : "Head right   ·   Save the pancakes for healing with H";
        }
        if (Input.GetKeyDown(KeyCode.E)) Interact(candle);
    }

    private string Prompt(int candle)
    {
        if (candle >= 0) return candle < candleStep ? $"The {CandleNames[candle]} candle is lit" : $"E   Light the {CandleNames[candle]} candle";
        if (Near(panDoor) && !HasPan) return "E   Search behind the wooden door";
        if (Near(stove))
            return !Cleansed ? "The fire is sealed by the candles" : !HasPan ? "The Master's Frying Pan is missing"
                : cookingDone ? "The pancakes are ready" : "E   Cook pancakes at the stove";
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
        if (candle < candleStep) return;
        if (candle != candleStep)
        {
            int revision = ++candleRevision;
            candleStep = 0;
            for (int i = 0; i < candleLights.Length; i++)
            {
                candleLights[i].enabled = false;
                candleMarks[i].color = Violet;
            }
            StartCoroutine(Flicker(light, revision));
            sounds.PlayOneShot(wrongSound, .43f);
            ui.Notify("The flames reset. Start with the single dot.");
            return;
        }

        candleStep++;
        light.enabled = true;
        candleMarks[candle].color = Gold;
        StartCoroutine(Gild(light, candle, candleRevision));
        sounds.PlayOneShot(correctSound, .44f);
        if (Cleansed) StartCoroutine(Cleanse());
        else ui.Notify(candleStep == 1 ? "One lit. Find the two-dot mark." : "Two lit. Find the three-dot mark.");
    }

    private IEnumerator Gild(SpriteRenderer light, int order, int revision)
    {
        Color start = new Color(.66f, .30f, 1, .8f);
        Color end = new Color(1, .74f, .24f, .92f);
        for (float time = 0; time < .45f && candleRevision == revision && candleStep > order; time += Time.deltaTime)
        {
            light.color = Color.Lerp(start, end, time / .45f);
            yield return null;
        }
        if (candleRevision == revision && candleStep > order) light.color = end;
    }

    private IEnumerator Flicker(SpriteRenderer light, int revision)
    {
        for (int i = 0; i < 4 && candleRevision == revision && candleStep == 0; i++)
        {
            light.enabled = true;
            light.color = new Color(.87f, .20f, .63f, i % 2 == 0 ? .9f : .2f);
            yield return new WaitForSeconds(.065f);
        }
        int index = System.Array.IndexOf(candleLights, light);
        if (candleRevision != revision || index < candleStep) yield break;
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
            HasPan ? "Take the pan to the stove on the right. It's time to make the pancakes."
                : "Go back to the left wooden door. Search behind it for the pan, then take it to the stove on the right."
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
        ui.Notify("Master's Frying Pan acquired. Press F to swing it.");
        Unlock();
    }

    private IEnumerator Cook()
    {
        Lock();
        ui.cooking.SetActive(true);
        oven.Set(HideoutOven.State.Cooking);
        ui.toast.gameObject.SetActive(false);
        for (float time = 0; time < CookingSeconds; time += Time.deltaTime)
        {
            ui.cookBar.value = time / CookingSeconds;
            ui.cookingStep.text = time < 1.6f ? "Pouring the batter…" : time < 3.4f ? "Flipping the pancakes…" : "Finishing the stack…";
            yield return null;
        }
        ui.cookBar.value = 1;
        ui.cookingStep.text = "Ready!";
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
        Color original = minaColor;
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
        ui.objective.text = "Defeat the Hearth Wraith";
        ui.candles.text = "";
        ui.toast.rectTransform.anchoredPosition += Vector2.down * 63;
        ui.Notify("Jump or parry with F. Swing again when the Wraith turns gold.");
        ui.toast.gameObject.SetActive(false);
        yield return ui.Fade(0, .55f);
        yield return new WaitForSeconds(.72f);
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

    public void TakeHit()
    {
        if (busy || failed || finished || Time.time < lastHitUntil) return;
        lastHitUntil = Time.time + 1.0f;
        StartCoroutine(HitFlash());
        stats.health = Mathf.Max(0, stats.health - 2);
        sounds.PlayOneShot(wrongSound, .36f);
        if (stats.health > 0) return;
        PlayerStats.lives = Mathf.Max(0, PlayerStats.lives - 1);
        if (PlayerStats.lives == 0)
        {
            boss.gameObject.SetActive(false);
            ui.bossBar.SetActive(false);
            failed = true;
            Lock();
            ui.objective.text = "Mina is out of lives";
            ui.prompt.text = "R   Try again";
            return;
        }
        stats.health = stats.maxHealth;
        mina.PlaceAt(arena ? boss.EntryPoint : (Vector2)spawn.position);
        ui.Notify(arena ? "Back at the boss room entrance." : "Back at the wooden door. Your progress is saved.");
    }

    private IEnumerator HitFlash()
    {
        var sprite = mina.Sprite;
        Color original = minaColor;
        sprite.color = new Color(1, .44f, .54f, original.a);
        yield return new WaitForSeconds(.16f);
        sprite.color = original;
    }

    private void Strike()
    {
        if (Time.time < nextSwing) return;
        nextSwing = Time.time + .35f;
        swingUntil = Time.time + .23f;
        canParry = true;
        panSwing.enabled = true;
        sounds.PlayOneShot(correctSound, .17f);
        if (arena) boss.TryStrike();
        else
            foreach (HideoutEmber ember in embers)
                ember.TryDispel();
    }

    public bool TryPanParry(float attackDirection)
    {
        if (!arena || busy || !canParry || Time.time >= swingUntil ||
            mina.FacingRight != (attackDirection < 0)) return false;

        canParry = false;
        return true;
    }

    private void UpdatePanSwing()
    {
        if (!panSwing.enabled) return;
        if (Time.time >= swingUntil)
        {
            panSwing.enabled = false;
            return;
        }
        float direction = mina.FacingRight ? 1 : -1;
        float time = 1 - (swingUntil - Time.time) / .23f;
        panSwing.transform.position = mina.transform.position + new Vector3(direction * (.50f + .33f * time), .34f - .33f * time, 0);
        panSwing.flipX = direction < 0;
        panSwing.transform.rotation = Quaternion.Euler(0, 0, direction * Mathf.Lerp(55, -44, time));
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

