#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Editor-only Play Mode test. Added by Tools > Cursed Kitchen > Run automated Level One playtest.
// It drives Mina through PlayerController's scripted-input fields (the same code path as the keyboard) and checks
// the opening, locked door, crate spill, jumps, pickup, damage rules, game over, restart and the pantry hand-off.
public class LevelOneAutoTester : MonoBehaviour
{
    public static string resultFile;
    public static string screenshotFolder;
    public static int failures;
    public static bool done;

    readonly List<string> lines = new List<string>();
    int passCount, failCount, sceneLoads;
    float floorY = -4f;

    LevelManager lm; PlayerController player; PlayerStats stats; HUDController hud; CrateSpill crate; ExitDoor door; IntroCutscene intro;

    void Awake()
    {
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
        done = false;
        failures = 0;
    }

    void OnDestroy() { SceneManager.sceneLoaded -= OnSceneLoaded; }
    void OnSceneLoaded(Scene s, LoadSceneMode m) { sceneLoads++; }

    void Refresh()
    {
        lm = FindObjectOfType<LevelManager>();
        player = FindObjectOfType<PlayerController>();
        stats = FindObjectOfType<PlayerStats>();
        hud = FindObjectOfType<HUDController>();
        crate = FindObjectOfType<CrateSpill>();
        door = FindObjectOfType<ExitDoor>();
        intro = FindObjectOfType<IntroCutscene>();
    }

    void Check(string name, bool ok, string detail = "")
    {
        string line = (ok ? "PASS  " : "FAIL  ") + name + (detail.Length > 0 ? "   [" + detail + "]" : "");
        lines.Add(line);
        if (ok) passCount++; else failCount++;
        Debug.Log("PLAYTEST " + line);
    }

    void Note(string text) { lines.Add("      " + text); Debug.Log("PLAYTEST NOTE " + text); }

    IEnumerator Start()
    {
        lines.Add("Cursed Kitchen — Level One automated Play Mode test  (" + DateTime.Now + ", Unity " + Application.unityVersion + ")");
        yield return null;
        IEnumerator run = RunAll();
        while (true)
        {
            object current;
            try
            {
                if (!run.MoveNext()) break;
                current = run.Current;
            }
            catch (Exception e)
            {
                Check("Test script exception", false, e.GetType().Name + ": " + e.Message);
                break;
            }
            yield return current;
        }
        lines.Add("");
        lines.Add("RESULT: " + passCount + " passed, " + failCount + " failed");
        failures = failCount;
        if (!string.IsNullOrEmpty(resultFile)) File.WriteAllLines(resultFile, lines.ToArray());
        Debug.Log("PLAYTEST_COMPLETE passed=" + passCount + " failed=" + failCount);
        done = true;
        Time.timeScale = 1f;
        UnityEditor.EditorApplication.isPlaying = false;
    }

    // ------------------------------------------------------------------ helpers
    bool waitOk;
    IEnumerator WaitUntilOr(Func<bool> condition, float timeout)
    {
        float t = 0f;
        waitOk = false;
        while (t < timeout)
        {
            if (condition()) { waitOk = true; yield break; }
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        waitOk = condition();
    }

    IEnumerator Seconds(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }

    IEnumerator Shot(string name)
    {
        if (string.IsNullOrEmpty(screenshotFolder)) yield break;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(screenshotFolder, name + ".png"));
        yield return null;
        yield return null;
    }

    static Bounds B(string objectName) { return GameObject.Find(objectName).GetComponent<Collider2D>().bounds; }
    static Vector3 P(string objectName) { return GameObject.Find(objectName).transform.position; }
    static float Surface(float y) { return Mathf.Round(y * 10f) / 10f; }
    bool Visited(float surfaceTop) { return surfaces.Any(v => Mathf.Abs(v - surfaceTop) <= 0.07f); } //Mina stood on this surface

    void Place(float x, float y)
    {
        player.autoMove = 0f;
        player.Teleport(new Vector3(x, y, 0f));
    }

    readonly HashSet<float> surfaces = new HashSet<float>();

    // Holds "right"; jumps when crossing any x in jumpAt, or when blocked while grounded (climbs chair/tables).
    IEnumerator AdvanceRight(float targetX, float timeout, float[] jumpAt, bool run, Func<bool> stop)
    {
        var pending = new List<float>(jumpAt ?? new float[0]);
        float t = 0f, lastX = player.transform.position.x, stuck = 0f;
        waitOk = false;
        while (t < timeout)
        {
            if (stop != null && stop()) { waitOk = true; break; }
            float x = player.transform.position.x;
            if (x >= targetX && player.Grounded) { waitOk = true; break; }
            player.autoMove = 1f;
            player.autoRun = run;
            if (player.Grounded) surfaces.Add(Mathf.Round(player.transform.position.y * 10f) / 10f);
            if (player.canMove && player.Grounded)
            {
                if (pending.Count > 0 && x >= pending[0]) { pending.RemoveAt(0); player.autoJump = true; }
                stuck = Mathf.Abs(x - lastX) < 0.004f ? stuck + Time.deltaTime : 0f;
                if (stuck > 0.15f) { player.autoJump = true; stuck = 0f; }
            }
            lastX = x;
            t += Time.deltaTime;
            yield return null;
        }
        player.autoMove = 0f;
        player.autoRun = false;
    }

    int MusicSourcesPlaying() { return FindObjectsOfType<AudioSource>().Count(a => a.isPlaying && a.loop); }

    void CheckFreshState(string when)
    {
        Check(when + ": 3 hearts (6 half hearts) and 3 lives", stats.health == 6 && stats.Hearts == 3f && stats.lives == 3, "hearts " + stats.Hearts + ", lives " + stats.lives);
        Check(when + ": HUD hearts full and lives text", hud.HeartsShown == 3f && hud.heartFills.All(f => f.fillAmount == 1f) && hud.livesText.text == "LIVES: 3", hud.HeartsShown + " / " + hud.livesText.text);
        Check(when + ": crate closed and solid", !crate.isTipped && crate.solidCollider.enabled);
        Check(when + ": puddle and its collider inactive", !crate.puddle.activeInHierarchy);
        Check(when + ": Moonberry in the world, not collected", FindObjectOfType<MoonberryPickup>() != null && !GameSession.hasMoonberry && !hud.MoonberrySlotFilled);
        Check(when + ": pantry door locked", door.isLocked && !door.exitArrow.activeSelf);
        Check(when + ": one AudioManager", FindObjectsOfType<AudioManager>().Length == 1, "count " + FindObjectsOfType<AudioManager>().Length);
        Check(when + ": exactly one music source playing", MusicSourcesPlaying() == 1, "playing " + MusicSourcesPlaying());
        Check(when + ": one EventSystem", FindObjectsOfType<EventSystem>().Length == 1);
    }

    IEnumerator HitInPuddle(int expectedHits)
    {
        yield return WaitUntilOr(() => lm.isGameOver || (!stats.isImmune && player.canMove), 6f);
        Vector3 c = crate.puddle.GetComponent<Collider2D>().bounds.center;
        Place(c.x, crate.puddle.GetComponent<Collider2D>().bounds.min.y + 0.02f);
        yield return WaitUntilOr(() => stats.hitsTaken >= expectedHits, 2f);
    }

    // ------------------------------------------------------------------ the test
    IEnumerator RunAll()
    {
        Refresh();
        Check("LevelOne scene loaded with all gameplay objects",
              lm && player && stats && hud && crate && door && intro && FindObjectOfType<MoonberryPickup>() && FindObjectOfType<CameraFollow>() && FindObjectOfType<AudioManager>(),
              SceneManager.GetActiveScene().name);
        Check("Build Settings: LevelOne and Level2_Pantry registered",
              SceneUtility.GetBuildIndexByScenePath("Assets/CursedKitchen/Scenes/LevelOne.unity") == 0 &&
              SceneUtility.GetBuildIndexByScenePath("Assets/CursedKitchen/Scenes/Level2_Pantry.unity") == 1);

        // 1. Opening sequence ------------------------------------------------------
        Check("Opening: player control locked during the sequence", !player.canMove);
        yield return WaitUntilOr(() => intro.shadowShown, 8f);
        Check("Opening: Mina walks in and the shadow appears behind her", waitOk && player.transform.position.x > -12f && intro.shadow.transform.position.x < player.transform.position.x);
        yield return Seconds(0.6f);
        yield return Shot("01_opening_shadow");
        yield return WaitUntilOr(() => intro.shadowVanished, 5f);
        Check("Opening: Mina turns and the shadow vanishes (ShadowVanish)", waitOk && !intro.shadow.activeSelf);
        yield return WaitUntilOr(() => intro.finished && player.canMove, 8f);
        Check("Opening: control handed to the player", waitOk);
        Check("Opening: objective shown", hud.objectivePanel.activeSelf && hud.objectiveText.text.Contains("Moonberry"), hud.objectiveText.text);
        Check("Opening: controls prompt shown", hud.CurrentPrompt.Contains("Jump"), hud.CurrentPrompt);
        CheckFreshState("Fresh run");
        yield return Shot("02_control_and_hud");

        // 2. Locked door before pickup -------------------------------------------
        Place(door.threshold.position.x - 0.6f, floorY + 0.02f);
        yield return Seconds(0.35f);
        Check("Locked door: entering range shows feedback", door.playerInRange && hud.CurrentPrompt.ToLower().Contains("locked"), hud.CurrentPrompt);
        player.autoInteract = true;
        yield return Seconds(0.6f);
        Check("Locked door: E gives locked feedback and stays in the restaurant",
              door.lockedAttempts == 1 && door.isLocked && !lm.levelComplete && SceneManager.GetActiveScene().name == "LevelOne",
              "attempts " + door.lockedAttempts);
        yield return Shot("03_locked_door");

        // 3. Real traversal: start -> chair -> table 1 -> tall table -> stone ledges -> counter -> table 2 -> crate ----
        Place(-11.2f, floorY + 0.02f);
        yield return Seconds(0.5f);
        bool puddleActiveAtBump = true;
        Bounds ledgeTable = B("Table B (tall, under the ledges)"), ledge1 = B("Stone Ledge 1"), ledge2 = B("Stone Ledge 2");
        surfaces.Clear();
        yield return AdvanceRight(999f, 40f, new[] { ledgeTable.max.x - 1.6f, ledge1.center.x - 0.1f }, false, () => crate.isTipped);
        puddleActiveAtBump = crate.puddle.activeInHierarchy;
        Check("Traversal: chair -> table 1 -> tall table -> ledges -> counter -> table 2, crate bumped", crate.isTipped, "surfaces y: " + string.Join(", ", surfaces.OrderBy(v => v)));
        Check("Ledges: tall table and both stone ledges reached with walking jumps",
              Visited(ledgeTable.max.y) && Visited(ledge1.max.y) && Visited(ledge2.max.y),
              "ledge top " + Surface(ledge1.max.y));
        Check("Spill: puddle collider still inactive at the moment of the bump", !puddleActiveAtBump);
        Check("Spill: player paused to see the hazard", !player.canMove);
        yield return WaitUntilOr(() => crate.puddle.activeInHierarchy, 2f);
        Check("Spill: Spill effect played, then glowing Puddle activated", waitOk && Time.time - crate.tippedAtTime >= 0.3f, "delay " + (Time.time - crate.tippedAtTime).ToString("0.00") + " s");
        yield return Seconds(0.25f);
        yield return Shot("04_spill");
        yield return WaitUntilOr(() => player.canMove, 3f);
        Check("Spill: control returns; checkpoint moved to the safe table", waitOk && lm.CurrentCheckpoint == crate.safeCheckpoint);
        Check("Spill: crossing the crate again does not spill twice", crate.isTipped && crate.puddle.activeInHierarchy);

        // 4. Jump the spill, collect the Moonberry ------------------------------------
        int hitsBefore = stats.hitsTaken;
        Bounds puddleBounds = crate.puddle.GetComponent<Collider2D>().bounds;
        yield return AdvanceRight(999f, 12f, new[] { puddleBounds.min.x - 0.75f }, false, () => GameSession.hasMoonberry);
        Check("Jump: Mina clears the spill without a hit", stats.hitsTaken == hitsBefore, "hits " + stats.hitsTaken);
        Check("Pickup: Moonberry collected on contact", GameSession.hasMoonberry && FindObjectOfType<MoonberryPickup>() == null);
        yield return null;
        Check("Pickup: CollectSparkle effect spawned", GameObject.Find("CollectSparkleOneShot(Clone)") != null);
        Check("Pickup: HUD slot filled with the Moonberry", hud.MoonberrySlotFilled && hud.ingredientIcons[0].sprite == hud.moonberrySprite && hud.ingredientIcons[0].color == Color.white);
        Check("Pickup: pantry door visibly unlocked", !door.isLocked && door.doorRenderer.sprite == door.openSprite && door.exitArrow.activeSelf && hud.exitStatusIcon.sprite == hud.exitArrowSprite);
        yield return Seconds(0.3f);
        yield return Shot("05_moonberry_collected");

        // 5. Damage after collection -----------------------------------------------
        yield return HitInPuddle(hitsBefore + 1);
        Check("Hit after pickup: exactly half a heart lost (2.5 left)", waitOk && stats.Hearts == 2.5f && stats.lives == 3, "hearts " + stats.Hearts);
        Check("HUD: third heart shown as a half heart",
              hud.HeartsShown == 2.5f && hud.heartFills[0].fillAmount == 1f && hud.heartFills[1].fillAmount == 1f && hud.heartFills[2].fillAmount == 0.5f,
              "shown " + hud.HeartsShown);
        Check("Hit: Hurt animation plays", player.CurrentMotion == PlayerController.Hurt);
        yield return Shot("05b_half_heart");
        yield return Seconds(0.7f);
        Vector3 cp = lm.CurrentCheckpoint.transform.position;
        Check("Hit: Mina returned to a safe checkpoint with zero velocity",
              Vector2.Distance(player.transform.position, cp) < 0.3f && player.Body.velocity.magnitude < 0.5f && player.canMove,
              lm.CurrentCheckpoint.name + " " + player.transform.position);
        Check("Hit: brief damage protection active", stats.isImmune);
        Check("Hit: Moonberry and unlocked door preserved", GameSession.hasMoonberry && !door.isLocked && hud.MoonberrySlotFilled);

        // 6. Holding contact with the puddle --------------------------------------
        yield return HitInPuddle(hitsBefore + 2);
        Check("Second distinct hit costs another half heart (2 left)", waitOk && stats.Hearts == 2f && hud.HeartsShown == 2f, "hearts " + stats.Hearts);
        yield return Seconds(0.65f);
        Vector3 pc = crate.puddle.GetComponent<Collider2D>().bounds.center;
        Place(pc.x, puddleBounds.min.y + 0.02f); //back into the puddle while still protected, then stand in it
        float hold = 0f;
        while (hold < 3f) { player.autoMove = 0f; hold += Time.deltaTime; yield return null; }
        Check("Holding contact for 3 s (past the protection window) costs no extra hearts",
              stats.hitsTaken == hitsBefore + 2 && stats.Hearts == 2f && player.GetComponent<Collider2D>().IsTouching(crate.puddle.GetComponent<Collider2D>()),
              "hits " + stats.hitsTaken + ", hearts " + stats.Hearts);
        yield return Shot("06_holding_contact");

        // 7. Sixth hit (the last half heart) costs one life -----------------------
        Vector3 table4Cp = P("CP_Table4 (Moonberry table)");
        Place(table4Cp.x, table4Cp.y + 0.03f);
        yield return Seconds(0.3f);
        for (int h = 3; h <= 5; h++) yield return HitInPuddle(hitsBefore + h);
        Check("Fifth hit: half a heart left, still 3 lives", waitOk && stats.Hearts == 0.5f && hud.HeartsShown == 0.5f && stats.lives == 3,
              "hearts " + stats.Hearts + ", lives " + stats.lives);
        yield return HitInPuddle(hitsBefore + 6);
        Check("Sixth hit: hearts empty and one life lost", waitOk && stats.lives == 2 && stats.health == 0, "hearts " + stats.Hearts + ", lives " + stats.lives);
        yield return Seconds(0.75f);
        Check("Life lost: hearts refilled to 3, Mina respawned safely", stats.Hearts == 3f && hud.HeartsShown == 3f && stats.lives == 2 && player.canMove && hud.livesText.text == "LIVES: 2");
        Check("Life lost: Moonberry, door and spill state preserved", GameSession.hasMoonberry && !door.isLocked && crate.isTipped);
        yield return Shot("07_life_lost");

        // 8. The curse near the pantry: the new puddles hurt too, and the route past them is jumpable ----------
        yield return WaitUntilOr(() => !stats.isImmune && player.canMove, 4f);
        Bounds floorPuddle = B("Cursed Puddle 1 (floor)"), longPuddle = B("Cursed Puddle 2 (long, under the ledge)");
        Bounds tableD = B("Table D (low)"), ledge3 = B("Stone Ledge 3 (over the long spill)");
        int hitsBeforeCurse = stats.hitsTaken;
        Place(floorPuddle.center.x, floorPuddle.min.y + 0.02f);
        yield return WaitUntilOr(() => stats.hitsTaken > hitsBeforeCurse, 2f);
        Check("Curse puddle (floor) costs half a heart like the spill", waitOk && stats.hitsTaken == hitsBeforeCurse + 1 && stats.Hearts == 2.5f, "hearts " + stats.Hearts);
        yield return WaitUntilOr(() => !stats.isImmune && player.canMove, 4f);
        Check("Curse puddle hit: back on the Moonberry table", Vector2.Distance(player.transform.position, table4Cp) < 0.3f, player.transform.position.ToString());

        int hitsBeforeRoute = stats.hitsTaken;
        surfaces.Clear();
        float routeStart = Time.time;
        yield return AdvanceRight(door.threshold.position.x - 0.3f, 40f,
                                  new[] { floorPuddle.min.x - 0.9f, tableD.max.x - 0.6f, ledge3.center.x + 0.3f }, false, null);
        player.autoMove = 0f;
        yield return Seconds(0.2f);
        Note("curse route took " + (Time.time - routeStart).ToString("0.0") + " s");
        Check("Curse route: floor puddle jumped, table D, ledge over the long puddle, down to the door, no hits",
              door.playerInRange && stats.hitsTaken == hitsBeforeRoute && Visited(ledge3.max.y) && Visited(tableD.max.y),
              "hits " + (stats.hitsTaken - hitsBeforeRoute) + ", x " + player.transform.position.x.ToString("0.0") + ", surfaces " + string.Join(", ", surfaces.OrderBy(v => v)));
        Check("Long puddle is wider than a walking jump", longPuddle.size.x > 4.2f, longPuddle.size.x.ToString("0.0"));
        player.autoMove = 0f;

        // 9. Enter the pantry with the Moonberry ----------------------------------
        yield return Seconds(0.35f);
        Check("Unlocked door: E prompt within reach", door.playerInRange && hud.CurrentPrompt.Contains("E"), hud.CurrentPrompt);
        int loadsBefore = sceneLoads;
        player.autoInteract = true;
        yield return null;
        door.Interact(); door.Interact(); //repeated presses must not complete twice
        yield return Seconds(0.1f);
        Check("Exit: level completes", lm.levelComplete);
        yield return Seconds(1.2f);
        Check("Exit: Celebrate animation and completion panel", player.CurrentMotion == PlayerController.Celebrate && hud.LevelCompleteShown);
        yield return Shot("08_level_complete");
        yield return WaitUntilOr(() => SceneManager.GetActiveScene().name == "Level2_Pantry", 8f);
        yield return Seconds(1.5f);
        Check("Exit: exactly one transition to Level2_Pantry", waitOk && sceneLoads - loadsBefore == 1, "loads " + (sceneLoads - loadsBefore));
        PantryArrival arrival = FindObjectOfType<PantryArrival>();
        Check("Pantry: arrival confirmed with the Moonberry carried forward", arrival != null && arrival.arrivedWithMoonberry && GameSession.hasMoonberry && GameSession.ingredientsCollected == 1);
        Check("Pantry: one AudioManager and one music track", FindObjectsOfType<AudioManager>().Length == 1 && MusicSourcesPlaying() == 1, "managers " + FindObjectsOfType<AudioManager>().Length + ", music " + MusicSourcesPlaying());
        yield return Shot("09_pantry");

        // 9. Replay Level 1, eighteen distinct half-heart hits -> Game Over --------
        GameObject.Find("ReplayButton").GetComponent<Button>().onClick.Invoke();
        yield return WaitUntilOr(() => SceneManager.GetActiveScene().name == "LevelOne", 5f);
        yield return null;
        Refresh();
        yield return WaitUntilOr(() => intro.isPlaying, 2f);
        intro.RequestSkip();
        yield return WaitUntilOr(() => player.canMove, 3f);
        Check("Replay from pantry: opening skippable, control returned", waitOk);
        CheckFreshState("Replay");

        Vector3 table2Cp = crate.safeCheckpoint.transform.position;
        Place(table2Cp.x + 1.1f, table2Cp.y + 0.03f);
        yield return Seconds(0.2f);
        yield return AdvanceRight(999f, 3f, null, false, () => crate.isTipped);
        yield return WaitUntilOr(() => player.canMove && crate.puddle.activeInHierarchy, 3f);
        string progress = "";
        int notOverCount = 0;
        for (int i = 1; i <= 18; i++)
        {
            yield return HitInPuddle(i);
            progress += "hit" + i + ":h" + stats.Hearts.ToString("0.0") + "/l" + stats.lives + " ";
            if (i == 5) Check("Fresh run: 5th hit -> still 3 lives", stats.lives == 3);
            if (i == 6) Check("Fresh run: 6th hit -> lives 2", stats.lives == 2);
            if (i == 12) Check("Fresh run: 12th hit -> lives 1", stats.lives == 1);
            if (i < 18 && !lm.isGameOver) notOverCount++;
        }
        Note(progress);
        Check("Fresh run: hits 1-17 are not game over", notOverCount == 17, notOverCount + " of 17");
        Check("Eighteenth distinct hit (3 lives x 3 hearts, half a heart each) ends the run", lm.isGameOver && stats.lives == 0 && stats.hitsTaken == 18);
        yield return WaitUntilOr(() => hud.GameOverShown, 4f);
        Check("Game Over panel shown and gameplay stopped", waitOk && Time.timeScale == 0f && !player.canMove);
        yield return Seconds(0.3f);
        yield return Shot("10_game_over");

        // 10. Restart -----------------------------------------------------------------
        loadsBefore = sceneLoads;
        Button restart = GameObject.Find("RestartButton").GetComponent<Button>();
        restart.onClick.Invoke();
        restart.onClick.Invoke(); //double click must not double-load
        yield return WaitUntilOr(() => sceneLoads > loadsBefore, 5f);
        yield return Seconds(1.0f);
        Refresh();
        Check("Restart: one reload, time resumed, opening skipped", sceneLoads - loadsBefore == 1 && Time.timeScale == 1f && intro.finished && player.canMove, "loads " + (sceneLoads - loadsBefore));
        CheckFreshState("After restart");
        yield return Shot("11_after_restart");

        // 11. The restarted run is fully playable to the pickup -----------------------
        Place(-11.2f, floorY + 0.02f);
        surfaces.Clear();
        yield return AdvanceRight(999f, 40f, null, true, () => crate.isTipped);
        Check("After restart: running floor route (under the ledges) reaches the crate", crate.isTipped, "x " + player.transform.position.x.ToString("0.0"));
        yield return WaitUntilOr(() => player.canMove, 3f);
        puddleBounds = crate.puddle.GetComponent<Collider2D>().bounds;
        yield return AdvanceRight(999f, 12f, new[] { puddleBounds.min.x - 0.75f }, false, () => GameSession.hasMoonberry);
        Check("After restart: full route to the Moonberry still works", GameSession.hasMoonberry && stats.hitsTaken == 0, "hits " + stats.hitsTaken);

        // 12. Screenshots of the new sections for visual review -------------------------
        CameraFollow follow = FindObjectOfType<CameraFollow>();
        Bounds l1 = B("Stone Ledge 1");
        Place(l1.center.x, l1.max.y + 0.03f);
        follow.SnapToTarget();
        yield return Seconds(0.6f);
        yield return Shot("12_stone_ledges");
        Bounds td = B("Table D (low)");
        Place(td.center.x, td.max.y + 0.03f);
        follow.SnapToTarget();
        yield return Seconds(0.6f);
        yield return Shot("13_curse_puddles_and_ledge");
    }
}
#endif
