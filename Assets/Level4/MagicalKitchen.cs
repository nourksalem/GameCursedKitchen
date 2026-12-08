using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class MagicalKitchen : MonoBehaviour
{
    [Serializable]
    public class Vent
    {
        public BoxCollider2D area;
        public SpriteRenderer steam;
        public SpriteRenderer warningMarker;
        public int circuit;
        public float offset;
        public float cycle = 4;
        public float burst = 1.4f;
    }

    [Header("Mina and camera")]
    public KitchenMina mina;
    public Camera view;
    public Transform start, galleryCheckpoint, ironCheckpoint, practiceCheckpoint, arenaCheckpoint, hearthCheckpoint;
    public float cameraRight = 195;
    public float fallLimit = -1.6f;

    [Header("Route")]
    public Transform recipe, cupboardDoor, salt, pan, copperValve, ironValve, pepper, bell, chef, eggs, hearth, exit;
    public Transform[] copperRegulators = Array.Empty<Transform>();
    public Transform[] ironRegulators = Array.Empty<Transform>();
    public GameObject galleryGate, pepperGate, practiceGate, arenaEntrance, arenaExit;
    public Vent[] vents;

    [Header("Level 5 doorway preview")]
    public SpriteRenderer exitFrame;
    public Sprite hideoutBackdrop;

    [Header("Combat and feedback")]
    public SpriteRenderer lid, panGuard, charm, hearthGlow;
    public KitchenAtmosphere atmosphere;
    public KitchenChefAnimation chefAnimation;
    public KitchenSceneHandoff handoff;
    public KitchenCupboard cupboard;
    public GameObject goblinDialogue;
    public GameObject goblinDialogueContinue;
    public Transform butter;
    public Sprite butterIcon, closedCupboard, openCupboard;
    public KitchenCheckpoint[] checkpointMarkers = Array.Empty<KitchenCheckpoint>();
    public Sprite lidWarning, lidLeft, lidRight, heatGauge, cookingSlot, coldStove, litStove;
    public Sprite[] cookingFrames;
    public SpriteRenderer cookingPan;
    public Sprite heartIcon, bucketEmptyIcon, bucketFullIcon, saltIcon, pepperIcon, eggIcon, panIcon, dishIcon;
    public SpriteRenderer cookedPlate;
    public AudioSource audioSource;
    public AudioClip doorOpenSound, doorCloseSound;
    public KitchenMusic music;
    public float guardWindow = .27f;
    public float throwSpeed = 10;

    public static bool HasHearthEggs { get; private set; }

    internal int Health => health;
    internal int Lives => lives;
    internal bool IsPlayingRun => !complete && !failed;
    internal bool IsCupboardOpen => cupboard && cupboard.IsOpen;
    internal bool IsEnteringExit => enteringExit;
    internal bool IsGoblinDialogueOpen => goblinDialogue && goblinDialogue.activeSelf;
    private bool HasLidWarning => arenaActive && (windupUntil > 0 || (lid.enabled && !lidReturning));
    internal string HudFeedback => IsPlayingRun && !HasLidWarning && clock < messageUntil ? message : "";

    internal Sprite CollectedSalt => hasSalt ? saltIcon : null;
    internal Sprite CollectedPepper => hasPepper ? pepperIcon : null;
    internal Sprite CollectedButter => hasButter ? butterIcon : null;
    internal Sprite CollectedEggs => hasEggs ? eggIcon : null;
    internal Sprite CookedDish => prepared ? dishIcon : null;
    internal Sprite CollectedPan => hasPan ? panIcon : null;
    internal Sprite CarriedBucket => !Inventory.hasBucket ? null : Inventory.bucketFull ? bucketFullIcon : bucketEmptyIcon;

    private const int HealthPerHeart = 2;
    private const int FallDamage = HealthPerHeart / 2;
    private const int FullHealth = 3 * HealthPerHeart;
    private bool hasSalt, hasPan, copperClosed, ironClosed, hasPepper, hasButter, arenaActive;
    private bool HasIngredients => hasSalt && hasPepper && hasButter;
    private bool NeedsCupboard => !prepared && !HasIngredients;
    private bool hasEggs, prepared, cooking, complete, failed;
    private int health = FullHealth, lives = 3, cracks, stage;
    private int copperReady, ironReady, activeCheckpoint = -1;
    private float clock, invulnerableUntil, guardUntil, nextThrow, windupUntil, heatClock, heatProgress;
    private float messageUntil, shakeUntil, lidVelocity;
    private string message;
    private Transform checkpoint;
    private bool exitReady, enteringExit;
    private SpriteRenderer[] exitArrows;
    private Sprite hideoutPreview;
    private bool lidReturning, lowThrow;
    private float throwDirection;
    private int throwIndex;
    private Vector2 lidPosition;
    private Vector3 panGrip;
    private GUIStyle titleStyle, textStyle, detailStyle, centerStyle;
    private AudioClip pickupSound, returnSound, damageSound, finishSound;

    private void Start()
    {
        HasHearthEggs = false;
        int arrivalHealth = KitchenSceneHandoff.ConsumeArrivalHealth();
        if (arrivalHealth > 0)
        {
            health = Mathf.CeilToInt(Mathf.Clamp(arrivalHealth, 1, FullHealth) / (float)HealthPerHeart) * HealthPerHeart;
            lives = Mathf.Max(1, PlayerStats.lives);
        }
        checkpoint = start;
        if (cupboard)
        {
            cupboard.Accepted += CollectCupboardIngredients;
            cupboard.Closed += UnlockMina;
        }
        mina.PlaceAt(start.position);
        lid.enabled = panGuard.enabled = false;
        panGuard.sprite = panIcon;
        Bounds panBounds = panGuard.sprite.bounds;
        // The handle of the battered pan is in the lower-left of the sprite.
        panGrip = panBounds.min + Vector3.Scale(panBounds.size, new Vector3(.08f, .12f, 0));
        practiceGate.SetActive(false);
        arenaEntrance.SetActive(false);
        eggs.gameObject.SetActive(false);
        pickupSound = Tone("Pickup", 610, 940, .13f);
        returnSound = Tone("Pan clang", 1060, 410, .18f);
        damageSound = Tone("Hiss", 185, 80, .17f);
        finishSound = Tone("Hearth", 440, 880, .45f);
        UpdateCamera(true);
    }

    private void Update()
    {
        if (IsGoblinDialogueOpen)
        {
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) ||
                Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Escape))
                ContinueGoblinDialogue();
            return;
        }
        if (cupboard && cupboard.IsOpen)
        {
            cupboard.ReadKeyboard();
            return;
        }
        if (enteringExit) return;
        if (complete || failed)
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                ResetRun();
                return;
            }
            return;
        }

        clock += Time.deltaTime;
        if (mina.Hitbox.bounds.max.y < fallLimit)
        {
            bool lostLife = ApplyDamage(FallDamage);
            if (!failed)
                Respawn(lostLife ? "Back at the checkpoint. Your progress is saved."
                    : "Lost half a heart. Back at the checkpoint.");
            return;
        }
        if (Input.GetKeyDown(KeyCode.E)) Interact();
        if (complete || IsCupboardOpen || IsGoblinDialogueOpen) return;
        if (hasPan && Input.GetKeyDown(KeyCode.F))
        {
            guardUntil = clock + guardWindow;
            Play(returnSound, .18f);
        }

        UpdateVents();
        if (failed) return;
        UpdateCheckpoints();
        ClosePassedGates();
        UpdateEncounter();
        if (failed) return;
        UpdateCooking();
        UpdateEffects();
        UpdateExit();
    }

    private void LateUpdate()
    {
        if (mina.Body == null) return;
        UpdatePanSwing();
        UpdateCamera(false);
    }

    private void Interact()
    {
        if (Near(recipe))
            Say("Recipe: Melt butter in the pan, crack the eggs, then season with salt and black pepper.", 7);
        else if (cupboard && Near(cupboardDoor, 1.9f) && NeedsCupboard)
        {
            SetCupboardDoor(openCupboard);
            cupboard.Open();
            mina.SetInputLocked(true);
        }
        else if (Near(pan) && !hasPan)
        {
            Take(pan);
            hasPan = true;
        }
        else if (!copperClosed && OperateRegulator(copperRegulators, ref copperReady))
            return;
        else if (copperClosed && !ironClosed && OperateRegulator(ironRegulators, ref ironReady))
            return;
        else if (Near(copperValve) && !copperClosed)
        {
            if (copperReady < copperRegulators.Length)
            {
                Say("Open the copper pressure regulators before closing this valve.");
                return;
            }
            copperClosed = true;
            TurnValve(copperValve, "Copper line shut. Follow the upper pipe to the iron valve.");
        }
        else if (Near(ironValve) && !ironClosed)
        {
            if (!copperClosed)
            {
                Say("Shut the copper valve first.");
                return;
            }
            if (ironReady < ironRegulators.Length)
            {
                Say("Open the iron pressure regulators before closing this valve.");
                return;
            }
            ironClosed = true;
            TurnValve(ironValve, "Iron line shut. The arena passage is unlocked.");
        }
        else if (Near(chef) && cracks == 3 && !prepared && !hasEggs && !eggs.gameObject.activeSelf)
        {
            goblinDialogue.SetActive(true);
            mina.SetInputLocked(true);
            EventSystem.current.SetSelectedGameObject(goblinDialogueContinue);
        }
        else if (Near(hearth, 1.9f) && hasEggs && HasIngredients && !prepared)
        {
            if (!cooking)
            {
                cooking = true;
                heatClock = 0;
                hearth.GetComponent<SpriteRenderer>().sprite = litStove;
                cookingPan.sprite = cookingFrames[0];
                cookingPan.enabled = true;
                Say("Watch the heat and press E while the marker is in the gold zone.");
            }
            else if (Heat >= HeatZone.x && Heat <= HeatZone.y)
            {
                AdvanceCookingStep();
            }
            else Say("Wait for the marker to reach gold, then press E.");
        }
    }

    public void ContinueGoblinDialogue()
    {
        if (!IsGoblinDialogueOpen) return;

        EventSystem.current.SetSelectedGameObject(null);
        goblinDialogue.SetActive(false);
        mina.SetInputLocked(false);
        eggs.gameObject.SetActive(true);
        if (chefAnimation) chefAnimation.OfferEggs();
        Say("Take the eggs to the stove.");
    }

    private void CollectCupboardIngredients()
    {
        hasSalt = hasPepper = hasButter = true;
        SetCupboardDoor(openCupboard);
        foreach (Transform ingredient in new[] { salt, pepper, butter })
        {
            if (!ingredient) continue;
            ingredient.gameObject.SetActive(true);
            StartCoroutine(PickupMotion(ingredient));
        }
        Play(pickupSound);
        Say("Salt, black pepper, and butter packed. Take the pan from the shelf.", 4);
    }

    private void UnlockMina()
    {
        mina.SetInputLocked(false);
        SetCupboardDoor(closedCupboard);
    }

    private void SetCupboardDoor(Sprite pose)
    {
        if (pose) cupboardDoor.GetComponent<SpriteRenderer>().sprite = pose;
    }

    private void AdvanceCookingStep()
    {
        heatProgress++;
        heatClock = 0;
        Play(pickupSound);
        cookingPan.sprite = cookingFrames[Mathf.Min((int)heatProgress, cookingFrames.Length - 1)];
        if (heatProgress < 3) return;
        prepared = true;
        cooking = false;
        hasSalt = hasPepper = hasButter = hasEggs = false;
        StartCoroutine(PlateEggs());
        Play(finishSound);
        if (atmosphere) atmosphere.LightHearth(hearth.position);
        Say("Hearth Eggs ready. Follow the arrows to the open door.");
        StartCoroutine(OpenExitDoor());
    }

    private IEnumerator PlateEggs()
    {
        yield return new WaitForSeconds(.4f);
        cookingPan.enabled = false;
        cookedPlate.enabled = true;
    }

    private void Take(Transform item)
    {
        StartCoroutine(PickupMotion(item));
        Play(pickupSound);
    }

    private IEnumerator PickupMotion(Transform item)
    {
        Vector3 startPosition = item.position;
        Vector3 scale = item.localScale;
        const float duration = .46f;
        float elapsed = 0;
        if (atmosphere) atmosphere.Deflect(startPosition);
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            Vector3 target = mina.transform.position + Vector3.up * .65f;
            item.position = Vector3.Lerp(startPosition, target, t * t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * .78f);
            item.localScale = scale * Mathf.Lerp(1, .09f, t * t);
            yield return null;
        }
        item.gameObject.SetActive(false);
        item.position = startPosition;
        item.localScale = scale;
    }

    private bool OperateRegulator(Transform[] regulators, ref int ready)
    {
        for (int index = 0; index < regulators.Length; index++)
        {
            Transform handle = regulators[index];
            if (index < ready || !Near(handle)) continue;
            if (index > ready)
            {
                Say("Bleed pressure at the lower regulator first.");
                return true;
            }
            ready++;
            handle.Rotate(0, 0, -48);
            handle.GetComponent<SpriteRenderer>().color = new Color(.65f, 1, .81f);
            Play(returnSound, .42f);
            Say(ready == regulators.Length ? "Pressure balanced. Climb to the shutoff valve."
                : "Regulator opened. Follow the pipe to the next one.");
            return true;
        }
        return false;
    }

    private void TurnValve(Transform valve, string result)
    {
        valve.Rotate(0, 0, 65);
        valve.GetComponent<SpriteRenderer>().color = new Color(.48f, .95f, .78f);
        if (copperClosed && ironClosed)
        {
            OpenGate(pepperGate);
            stage = 2;
            result = "Pressure released. Head for the Goblin Chef.";
        }
        Play(returnSound, .45f);
        Say(result);
    }

    private void UpdateVents()
    {
        if (HasIngredients && hasPan && stage == 0)
        {
            OpenGate(galleryGate);
            stage = 1;
            Say("The Steam Gallery is open.");
        }
        if (eggs.gameObject.activeSelf && !prepared && !hasEggs && Near(eggs, .8f))
        {
            hasEggs = true;
            Take(eggs);
            OpenGate(arenaExit);
            stage = 4;
            Say("Bring the eggs to the stove.");
        }

        Bounds player = mina.Hitbox.bounds;
        for (int index = 0; index < vents.Length; index++)
        {
            Vent vent = vents[index];
            bool armed = vent.circuit == 0 ? !copperClosed : vent.circuit == 1 ? !ironClosed : arenaActive && cracks >= 2;
            float phase = Mathf.Repeat(clock + vent.offset, vent.cycle);
            bool blasting = armed && phase >= vent.cycle - vent.burst;
            bool warning = armed && !blasting && phase >= vent.cycle - vent.burst - .8f;
            if (vent.warningMarker) vent.warningMarker.enabled = warning;
            vent.steam.enabled = blasting || warning;
            vent.steam.color = blasting
                ? new Color(1, .66f, 1, .75f + Mathf.Sin(clock * 26) * .13f)
                : new Color(.82f, .53f, 1, .24f);
            vent.steam.transform.parent.localScale = new Vector3(1, blasting ? 1 : .36f, 1);
            if (atmosphere) atmosphere.SetVent(index, vent.steam, warning, blasting);
            if (blasting && vent.area.bounds.Intersects(player) && Damage()) return;
        }
    }

    private void UpdateCheckpoints()
    {
        for (int index = activeCheckpoint + 1; index < checkpointMarkers.Length; index++)
        {
            KitchenCheckpoint marker = checkpointMarkers[index];
            if (stage < marker.minimumStage || (marker.respawn == ironCheckpoint && !copperClosed)
                || !Near(marker.respawn, 2.15f)) continue;
            marker.Activate();
            activeCheckpoint = index;
            checkpoint = marker.respawn;
            Play(pickupSound, .5f);
            Say("Checkpoint activated", 2.5f);
            break;
        }
    }

    private void UpdateEncounter()
    {
        Vector2 player = mina.transform.position;
        if (stage == 2 && !arenaActive && cracks < 3 && player.x > arenaEntrance.transform.position.x + 2)
        {
            arenaActive = true;
            if (music) music.StartFight();
            CloseGate(arenaEntrance);
            stage = 3;
            Say("Face the incoming lid and tap F to return it.", 4);
            nextThrow = clock + 1.4f;
        }
        if (!arenaActive) return;

        if (lid.enabled)
        {
            float step = lidVelocity * Time.deltaTime;
            float previousX = lidPosition.x;
            lidPosition.x += step;
            lid.transform.position = lidPosition;
            lid.transform.Rotate(0, 0, 600 * Time.deltaTime);

            if (lidReturning)
            {
                if (Passed(previousX, lidPosition.x, chef.position.x))
                    ReturnHit();
                return;
            }

            Bounds bounds = mina.Hitbox.bounds;
            bool facing = mina.FacingRight == (lidVelocity < 0);
            float min = Mathf.Min(previousX, lidPosition.x);
            float max = Mathf.Max(previousX, lidPosition.x);
            bool level = lidPosition.y >= bounds.min.y - .1f && lidPosition.y <= bounds.max.y + .1f;
            if (level && facing && !lowThrow && clock <= guardUntil && max >= bounds.center.x - .84f && min <= bounds.center.x + .84f)
            {
                lidReturning = true;
                lidVelocity *= -1.45f;
                lid.color = new Color(1, .79f, .35f);
                shakeUntil = clock + .15f;
                Play(returnSound);
                if (atmosphere) atmosphere.Deflect(lidPosition);
                return;
            }
            if (level && max >= bounds.min.x - .22f && min <= bounds.max.x + .22f)
            {
                EndThrow();
                Damage();
            }
            else if (Mathf.Abs(lidPosition.x - chef.position.x) > 28)
                EndThrow();
            return;
        }

        if (clock < nextThrow) return;
        if (windupUntil <= 0)
        {
            lowThrow = cracks > 0 && throwIndex % 2 == 1;
            throwDirection = player.x < chef.position.x ? -1 : 1;
            windupUntil = clock + (lowThrow ? .79f : .94f);
            if (chefAnimation) chefAnimation.WindUp(throwDirection > 0);
            return;
        }
        if (clock < windupUntil) return;

        lidPosition = new Vector2(chef.position.x + throwDirection * 1.12f, lowThrow ? .36f : 1.72f);
        if (chefAnimation) chefAnimation.Throw();
        lidVelocity = throwDirection * (throwSpeed + cracks * 1.4f);
        lid.transform.position = lidPosition;
        lid.color = lowThrow ? new Color(1, .47f, .34f) : Color.white;
        lid.enabled = true;
        lidReturning = false;
        windupUntil = 0;
        throwIndex++;
    }

    private static bool Passed(float before, float after, float target)
    {
        return target >= Mathf.Min(before, after) && target <= Mathf.Max(before, after);
    }

    private void EndThrow()
    {
        lid.enabled = false;
        lidReturning = false;
        windupUntil = 0;
        nextThrow = clock + (arenaActive ? 1.25f : 1.45f);
    }

    private void ReturnHit()
    {
        EndThrow();
        cracks++;
        shakeUntil = clock + .25f;
        charm.color = new Color(1, .82f, .42f, 1 - cracks * .24f);
        if (chefAnimation) chefAnimation.Hit(cracks == 3);
        if (atmosphere) atmosphere.BreakCharm(charm.transform.position, cracks == 3);
        Say("Charm cracked  " + cracks + " / 3");
        if (cracks < 3) return;
        arenaActive = false;
        if (music) music.WinFight();
        if (checkpoint.position.x <= arenaEntrance.transform.position.x) OpenGate(arenaEntrance);
        charm.enabled = false;
        Say("The curse breaks. Press E beside the Goblin Chef.");
    }

    internal bool TryRestoreHeart(Vector2 position)
    {
        if (!IsPlayingRun || IsCupboardOpen || health >= FullHealth) return false;

        health = Mathf.Min(FullHealth, health + HealthPerHeart);
        if (atmosphere) atmosphere.Deflect(position);
        Play(pickupSound);
        Say("+1 heart", 2.5f);
        return true;
    }

    private bool Damage()
    {
        if (clock < invulnerableUntil || failed) return false;
        invulnerableUntil = clock + 1.15f;
        shakeUntil = clock + .18f;
        bool lostLife = ApplyDamage(HealthPerHeart);
        if (lostLife && !failed)
            Respawn("Back at the checkpoint. Your progress is saved.");
        return lostLife;
    }

    private bool ApplyDamage(int amount)
    {
        Play(damageSound);
        health = Mathf.Max(0, health - amount);
        if (health > 0) return false;
        lives--;
        if (lives == 0)
        {
            failed = true;
            if (music) music.FadeOut();
            mina.Sprite.enabled = true;
            mina.Freeze();
            return true;
        }

        health = FullHealth;
        return true;
    }

    private void Respawn(string feedback)
    {
        mina.PlaceAt(checkpoint.position);
        invulnerableUntil = clock + 1.1f;
        guardUntil = 0;
        shakeUntil = 0;
        EndThrow();
        UpdateCamera(true);
        Say(feedback, 3);
    }

    private void UpdateCooking()
    {
        if (cooking && Near(hearth, 1.9f))
            heatClock += Time.deltaTime;
    }

    private float Heat => Mathf.PingPong(heatClock * (.84f + heatProgress * .15f), 1);
    private Vector2 HeatZone => new Vector2(.34f + heatProgress * .025f, .66f - heatProgress * .025f);

    private void OpenGate(GameObject gate)
    {
        Play(doorOpenSound, .65f);
        Transform slab = gate.transform.Find("Ironwork");
        if (!slab || !slab.GetComponent<SpriteRenderer>().enabled)
        {
            gate.SetActive(false);
            return;
        }
        StartCoroutine(RaiseGate(gate, slab));
    }

    private IEnumerator RaiseGate(GameObject gate, Transform slab)
    {
        Vector3 closed = slab.localPosition;
        float time = 0;
        while (time < .54f)
        {
            time += Time.deltaTime;
            float motion = Mathf.SmoothStep(0, 1, time / .54f);
            slab.localPosition = closed + Vector3.up * (motion * 4.2f);
            yield return null;
        }
        gate.SetActive(false);
        slab.localPosition = closed;
    }

    private void ClosePassedGates()
    {
        CloseGateBehindCheckpoint(galleryGate);
        CloseGateBehindCheckpoint(pepperGate);
        if (!arenaActive) CloseGateBehindCheckpoint(arenaEntrance);
        CloseGateBehindCheckpoint(arenaExit);
    }

    private void CloseGateBehindCheckpoint(GameObject gate)
    {
        if (!gate || gate.activeSelf || checkpoint.position.x <= gate.transform.position.x) return;

        BoxCollider2D barrier = gate.GetComponent<BoxCollider2D>();
        float rightEdge = gate.transform.TransformPoint(barrier.offset + Vector2.right * (barrier.size.x / 2)).x;
        if (mina.Hitbox.bounds.min.x <= rightEdge) return;

        CloseGate(gate);
    }

    private void CloseGate(GameObject gate)
    {
        Play(doorCloseSound, .68f);
        Transform slab = gate.transform.Find("Ironwork");
        Vector3 closed = slab.localPosition;
        slab.localPosition = closed + Vector3.up * 4.2f;
        gate.SetActive(true);
        StartCoroutine(LowerGate(slab, closed));
    }

    private IEnumerator LowerGate(Transform slab, Vector3 closed)
    {
        Vector3 raised = slab.localPosition;
        for (float time = 0; time < .54f; time += Time.deltaTime)
        {
            slab.localPosition = Vector3.Lerp(raised, closed, Mathf.SmoothStep(0, 1, time / .54f));
            yield return null;
        }
        slab.localPosition = closed;
    }

    private IEnumerator OpenExitDoor()
    {
        SpriteRenderer leaf = exit.GetComponent<SpriteRenderer>();
        SpriteRenderer opening = Instantiate(leaf, exit.parent, true);
        opening.name = "Open passage to Level 5";
        opening.sortingOrder = leaf.sortingOrder - 1;
        opening.color = new Color(.12f, .15f, .21f);
        ShowHideoutPreview(opening);
        Vector3 closed = exit.position;
        Vector3 fullSize = exit.localScale;
        float halfWidth = leaf.bounds.extents.x;
        float floor = leaf.bounds.min.y;
        Play(doorOpenSound, .74f);

        for (float time = 0; time < .85f; time += Time.deltaTime)
        {
            float openingAmount = Mathf.SmoothStep(0, 1, time / .85f);
            exit.localScale = new Vector3(fullSize.x * (1 - .96f * openingAmount), fullSize.y, fullSize.z);
            exit.position = closed - Vector3.right * (halfWidth * .96f * openingAmount);
            yield return null;
        }
        leaf.enabled = false;
        exit.position = closed;
        exit.localScale = fullSize;
        exitReady = true;
        ShowExitPath(floor);
    }

    private void ShowHideoutPreview(SpriteRenderer opening)
    {
        if (!exitFrame || !hideoutBackdrop) return;

        // Frame the moonlit window, lantern and candles in the Level 5 backdrop.
        Rect artwork = hideoutBackdrop.rect;
        Rect crop = new Rect(
            artwork.x + artwork.width * .549f, artwork.y + artwork.height * .135f,
            artwork.width * .177f, artwork.height * .655f);
        hideoutPreview = Sprite.Create(hideoutBackdrop.texture, crop,
            new Vector2(.5f, .5f), hideoutBackdrop.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        hideoutPreview.name = "Moonlit Hideout view";
        opening.sprite = hideoutPreview;
        opening.color = new Color(.85f, .82f, .96f);

        // Tuck the image edges beneath the iron jambs and sill.
        Bounds frame = exitFrame.sprite.bounds;
        Vector3 openingSize = new Vector3(frame.size.x * .738f, frame.size.y * .871f, 1);
        opening.transform.SetParent(exitFrame.transform, false);
        opening.transform.localPosition = frame.center - Vector3.up * (frame.size.y * .007f);
        opening.transform.localRotation = Quaternion.identity;
        opening.transform.localScale = new Vector3(openingSize.x / opening.sprite.bounds.size.x,
            openingSize.y / opening.sprite.bounds.size.y, 1);
    }

    private void ShowExitPath(float floor)
    {
        exitArrows = new SpriteRenderer[4];
        for (int index = 0; index < exitArrows.Length; index++)
        {
            var marker = new GameObject("Level 5 path arrow").AddComponent<SpriteRenderer>();
            float x = Mathf.Lerp(hearth.position.x + 2f, exit.position.x - 1.5f, index / 3f);
            marker.transform.position = new Vector3(x, floor + .65f, 0);
            marker.sprite = lidRight;
            marker.sortingOrder = 12;
            marker.transform.localScale = Vector3.one * (.42f / lidRight.bounds.size.x);
            exitArrows[index] = marker;
        }
    }

    private void UpdateExit()
    {
        if (!exitReady) return;
        for (int index = 0; index < exitArrows.Length; index++)
        {
            float pulse = .72f + .28f * Mathf.Sin(Time.time * 6f - index);
            exitArrows[index].color = new Color(1, .77f, .37f, pulse);
        }

        if (Mathf.Abs(mina.transform.position.x - exit.position.x) > 1.2f || !mina.IsGrounded) return;

        enteringExit = true;
        StartCoroutine(EnterExit());
    }

    private IEnumerator EnterExit()
    {
        if (music) music.FadeOut();
        foreach (SpriteRenderer arrow in exitArrows) arrow.enabled = false;
        yield return mina.WalkIntoDoorway(exit.position.x);

        HasHearthEggs = true;
        complete = true;
        if (handoff && Application.CanStreamedLevelBeLoaded(handoff.destination))
        {
            handoff.Depart();
        }
        else
        {
            enteringExit = false;
        }
    }

    private void UpdateEffects()
    {
        mina.Sprite.enabled = clock >= invulnerableUntil || Mathf.FloorToInt(clock * 15) % 2 == 0;
        if (charm.enabled)
        {
            float pulse = 1 + Mathf.Sin(clock * (windupUntil > 0 ? 24 : 5)) * .16f;
            charm.transform.localScale = Vector3.one * pulse;
        }
        hearthGlow.color = new Color(1, .8f, .47f, prepared ? .85f : .38f);
    }

    private void UpdatePanSwing()
    {
        panGuard.enabled = hasPan && clock < guardUntil && IsPlayingRun
            && !enteringExit && !IsCupboardOpen && !IsGoblinDialogueOpen;
        if (!panGuard.enabled) return;

        float progress = 1 - (guardUntil - clock) / guardWindow;
        float side = mina.FacingRight ? 1 : -1;
        Vector3 hand = mina.Hitbox.bounds.center
            + new Vector3(side * Mathf.Lerp(.22f, .36f, progress), Mathf.Lerp(.12f, -.08f, progress));
        Vector3 grip = new Vector3(panGrip.x * side, panGrip.y);
        Transform swing = panGuard.transform;
        panGuard.flipX = side < 0;
        swing.rotation = Quaternion.Euler(0, 0, side * Mathf.SmoothStep(48, -58, progress));
        swing.position = hand - swing.TransformVector(grip);
    }

    private void UpdateCamera(bool snap)
    {
        Vector3 position = mina.transform.position;
        float half = view.orthographicSize * view.aspect;
        float right = Mathf.Max(half, cameraRight - half);
        float ahead = mina.FacingRight ? 1.6f : -1.6f;
        Vector3 target = new Vector3(Mathf.Clamp(position.x + ahead, half, right), Mathf.Max(2.45f, position.y + .8f), -10);
        if (clock < shakeUntil) target.y += Mathf.Sin(clock * 130) * .1f;
        view.transform.position = snap ? target : Vector3.Lerp(view.transform.position, target, 1 - Mathf.Exp(-6 * Time.deltaTime));
    }

    private void ResetRun()
    {
        HasHearthEggs = false;
#if UNITY_EDITOR
        if (!Application.CanStreamedLevelBeLoaded(gameObject.scene.name))
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                gameObject.scene.path, new LoadSceneParameters(LoadSceneMode.Single));
            return;
        }
#endif
        SceneManager.LoadScene(gameObject.scene.name);
    }

    private bool Near(Transform target, float radius = 1.6f)
    {
        return target && (target.position - mina.transform.position).sqrMagnitude <= radius * radius;
    }

    private void Say(string line, float seconds = 4)
    {
        message = line;
        messageUntil = clock + seconds;
    }

    private void Play(AudioClip clip, float volume = .7f)
    {
        if (clip) audioSource.PlayOneShot(clip, volume);
    }

    private static AudioClip Tone(string name, float from, float to, float duration)
    {
        const int rate = 22050;
        float[] samples = new float[Mathf.CeilToInt(rate * duration)];
        float phase = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float progress = (float)i / samples.Length;
            phase += 2 * Mathf.PI * Mathf.Lerp(from, to, progress) / rate;
            float envelope = Mathf.Min(1, progress * 24) * Mathf.Pow(1 - progress, 2);
            samples[i] = (Mathf.Sin(phase) + .25f * Mathf.Sin(phase * 2.71f)) * envelope * .22f;
        }
        AudioClip clip = AudioClip.Create(name, samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnDestroy()
    {
        Destroy(pickupSound);
        Destroy(returnSound);
        Destroy(hideoutPreview);
        Destroy(damageSound);
        Destroy(finishSound);
    }

    internal string Objective()
    {
        if (prepared) return "Follow the arrows to the open door";
        if (!HasIngredients || !hasPan) return "Collect salt, pepper, butter, and the pan";

        int valves = copperReady + ironReady + (copperClosed ? 1 : 0) + (ironClosed ? 1 : 0);
        int total = copperRegulators.Length + ironRegulators.Length + 2;
        if (!copperClosed || !ironClosed) return $"Turn the valves  {valves} / {total}";
        if (stage == 2) return $"Valves turned  {valves} / {total}\nEnter the Goblin Chef’s arena";
        if (cracks < 3) return "Break the Goblin Chef's charm  " + cracks + " / 3";
        if (!hasEggs) return "Speak to the chef and take the eggs";
        return "Cook the Hearth Eggs at the stove";
    }

    internal string Prompt()
    {
        if (!IsPlayingRun) return "";
        if (Near(recipe)) return "E  Read recipe";
        if (cupboard && Near(cupboardDoor, 1.9f) && NeedsCupboard) return "E  Open prep cupboard";
        if (Near(pan) && !hasPan) return "E  Pick up pan";
        if ((!copperClosed && HasRegulatorNear(copperRegulators, copperReady))
            || (copperClosed && !ironClosed && HasRegulatorNear(ironRegulators, ironReady))) return "E  Bleed pressure";
        if ((Near(copperValve) && !copperClosed) || (Near(ironValve) && !ironClosed)) return "E  Turn valve";
        if (Near(chef) && cracks == 3 && !prepared && !hasEggs && !eggs.gameObject.activeSelf) return "E  Talk to the Goblin Chef";
        if (Near(hearth, 1.9f) && hasEggs && !prepared) return cooking ? "E  Act when the heat is gold" : "E  Start cooking";
        return "";
    }

    private bool HasRegulatorNear(Transform[] regulators, int next)
    {
        for (int index = next; index < regulators.Length; index++)
            if (Near(regulators[index])) return true;
        return false;
    }

    private void OnGUI()
    {
        if (IsCupboardOpen || IsGoblinDialogueOpen || enteringExit) return;

        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold };
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true };
            detailStyle = new GUIStyle(GUI.skin.label) { fontSize = 15 };
            centerStyle = new GUIStyle(textStyle) { alignment = TextAnchor.MiddleCenter };
            titleStyle.normal.textColor = new Color(1, .82f, .47f);
            textStyle.normal.textColor = new Color(.94f, .93f, .84f);
            detailStyle.normal.textColor = new Color(.64f, .86f, .83f);
        }

        float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        float canvasHeight = Screen.height / scale;
        Matrix4x4 original = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 960 * scale) / 2, 0), Quaternion.identity, new Vector3(scale, scale, 1));
        if (complete || failed)
        {
            float center = canvasHeight / 2;
            Panel(new Rect(240, center - 75, 480, 150));
            GUI.Label(new Rect(260, center - 61, 435, 36), complete ? "The hearth is warm again" : "Mina is out of lives", titleStyle);
            GUI.Label(new Rect(260, center - 17, 435, 65), complete
                ? "Hearth Eggs ready.\nR  Replay"
                : "R  Retry the kitchen", textStyle);
        }
        else
        {
            if (HasLidWarning)
            {
                Panel(new Rect(257, 112, 446, 54));
                DrawIcon(lidWarning, new Rect(266, 115, 46, 46), Color.white);
                GUI.Label(new Rect(315, 114, 325, 47), lowThrow ? "LOW LID INCOMING  •  JUMP" : "LID INCOMING  •  FACE IT AND TAP F", centerStyle);
                DrawIcon(throwDirection < 0 ? lidLeft : lidRight, new Rect(650, 122, 33, 31), Color.white);
            }
            if (cooking && Near(hearth, 1.9f))
            {
                Panel(new Rect(307, canvasHeight - 179, 346, 66));
                DrawIcon(cookingSlot, new Rect(315, canvasHeight - 174, 50, 50), Color.white);
                DrawIcon(cookingPan.sprite, new Rect(323, canvasHeight - 165, 34, 30), Color.white);
                string step = heatProgress < 1 ? "Melt the butter" : heatProgress < 2 ? "Crack the eggs" : "Season the eggs";
                GUI.Label(new Rect(375, canvasHeight - 176, 257, 22), step + "   /   " + ((int)heatProgress + 1) + " of 3", detailStyle);
                if (heatGauge)
                    GUI.DrawTexture(new Rect(373, canvasHeight - 156, 267, 43), heatGauge.texture, ScaleMode.StretchToFill);
                Fill(new Rect(404 + 206 * HeatZone.x, canvasHeight - 139, 206 * (HeatZone.y - HeatZone.x), 9), new Color(.91f, .62f, .26f));
                Fill(new Rect(404 + 206 * Heat - 2, canvasHeight - 141, 4, 13), Color.white);
            }
        }
        GUI.matrix = original;
    }

    private static void Panel(Rect area)
    {
        Fill(area, new Color(.045f, .08f, .12f, .94f));
        Fill(new Rect(area.x, area.y, area.width, 2), new Color(.64f, .39f, .21f));
    }

    internal static void DrawIcon(Sprite icon, Rect area, Color color, float fill = 1)
    {
        if (icon == null || fill <= 0) return;
        Rect source = icon.rect;
        float size = Mathf.Min(area.width / source.width, area.height / source.height);
        float width = source.width * size;
        float height = source.height * size;
        var target = new Rect(area.center.x - width / 2, area.center.y + height / 2 - height * fill, width, height * fill);
        var uv = new Rect(source.x / icon.texture.width, source.y / icon.texture.height,
            source.width / icon.texture.width, source.height * fill / icon.texture.height);
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTextureWithTexCoords(target, icon.texture, uv);
        GUI.color = previous;
    }

    private static void Fill(Rect area, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
