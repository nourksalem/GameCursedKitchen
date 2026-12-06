# Level 2 – The Pantry (Malak Mahmoud, 248736) – group project version

Level 2 is built inside the group's project (`GameCursedKitchen`). It uses the group's shared scripts, so Mina,
the hearts, lives, respawning, the ingredients bar and the audio work the same as in the other levels.

## Where everything is

```
Assets/
  Scenes/Level-2.unity        ← the level
  Level2Pantry/
    Scripts/                  ← Level 2's own scripts
      Level2Manager, Honey, CollapsingFlourSack, ShadowGhost,
      SpoonButton, StorageDoor, EnchantedSugar, LevelExit, HintTrigger
    Sprites/                  ← pantry art + the Shadow Ghost (team design)
    Audio/                    ← pantry music + sound effects
    Animations/               ← ShadowGhostFloat, HoneyBubble
  (group's shared scripts)    ← PlayerController, PlayerStats, LevelManager, Checkpoint,
                                Inventory, AudioManager, CameraFlow, EnemyController, DialogueManager
```

Controls (the group's PlayerController): Left/Right arrows = move · Space = jump · Down = duck · E = press the spoon button.

## How Level 2 uses the group's shared scripts

| Shared script | How Level 2 uses it |
|---|---|
| `PlayerController` | Mina's movement, jump, duck and ground check, the same as in the other levels. Level 2 turns it off (`enabled = false`) while Mina is stuck in the honey and after the level is complete. |
| `PlayerStats` | `health` 6 = 3 hearts, so **1 = half a heart**. Honey → `TakeDamage(1)` (½ heart). Shadow Ghost → `TakeDamage(2)` (1 heart). At 0 it uses a life and calls `LevelManager.RespawnPlayer()`. |
| `LevelManager` + `Checkpoint` | A checkpoint at the start of the pantry, so Mina respawns at the beginning of the level (GDD). |
| `Inventory` | The sugar sets `Inventory.ingredients[1] = true`, so slot 2 of the ingredients bar lights up. Slots 1 and 2 show the Moonberry and Sugar pictures. |
| `EnemyController` | `ShadowGhost` inherits from it, so touching the ghost calls `TakeDamage(damage)`. |
| `AudioManager` | Every Level 2 sound plays with `AudioManager.Instance.PlayMusicSFX(clip)`. The pantry music is in its music slot in this scene. |
| `CameraFlow` | Follows Mina, clamped to the pantry (minX 8.9 / maxX 41.1, Y fixed at 5). |

## Level 2's own scripts

| Script | What it does |
|---|---|
| `Level2Manager` | `startOfLevel2` resets the sugar, and `testingLevel2Alone` gives the Moonberry from Level 1 for testing. It shows the hints and the "Enchanted Sugar collected!" message, and the Level Complete panel: CONTINUE → `NextLevel()` (Level-3), PLAY AGAIN → `PlayAgain()`. |
| `Honey` | Trigger. It plays the honey sound and calls `TakeDamage(1)`. If Mina didn't lose a life, a coroutine turns her PlayerController off for 0.6 s (stuck) and puts her back before the honey. This is the loop in the Level 2 flowchart. |
| `CollapsingFlourSack` | `OnCollisionEnter2D`: when Mina lands on top, a coroutine shows cracked → bursting (collider off, she falls) → empty, then the sack comes back after 3 s. |
| `ShadowGhost : EnemyController` | Patrols between Point A and Point B with `Vector3.MoveTowards`. It flies at Mina when she is between the points, and flies away while she's immune after a hit. `Mathf.Clamp` keeps it in its area, and it whispers when it's close. |
| `SpoonButton` | Trigger area. While Mina is near, **E** → the button sprite changes, the sparkle hides, a click plays and `door.Open()` runs. |
| `StorageDoor` | `Open()`: open sprite, collider off, creak. |
| `EnchantedSugar` | On touch: `Inventory.ingredients[1] = true`, clink, message, `Destroy(gameObject)`. |
| `LevelExit` | The garden archway: if the sugar is collected → `LevelComplete()`, otherwise a hint. |
| `HintTrigger` | Invisible areas that show the tips at the bottom of the screen. |

## Scene objects (Level-2 Hierarchy)

| Object | Components / settings |
|---|---|
| **Main Camera** | Orthographic size 5, `CameraFlow` (Target = Mina_0). |
| **Mina_0, Canvas, InventoryManager, LevelManager, AudioManager, EventSystem, DialogueManager** | The group's shared objects, the same as in Level-3. Canvas: hearts, ingredients bar, tools bar, plus Level 2's HintText, MessageText, LevelTitle and LevelCompletePanel. InventoryManager: `startOfLevel3` and `testingLevel3Alone` are **off**. |
| **Pantry Background** | Sorting Layer *BackGround*. |
| **Ground** | Tiles (Sorting Layer *Ground*), floor colliders on the *Ground* layer (what Mina's groundCheck looks for), walls, ceiling and the wall above the door (tag *Wall*). |
| **Checkpoint Start** | CircleCollider2D trigger + group's `Checkpoint`. |
| **HoneyRespawnPoint** | Where the honey puts Mina back. |
| **Honey Pool > Honey** | Tiled sprite + Animator (HoneyBubble) + trigger + `Honey` (damage 1). Sorting Layer *Characters*, order 10, in front of Mina's feet. |
| **Honey Pool > FlourSack** | Solid BoxCollider2D on the *Ground* layer + `CollapsingFlourSack` (4 sprites, crumbleDelay 0.5, respawnTime 3). |
| **Honey Pool > Shelf Ledge** | Solid collider on the *Ground* layer, top at y = 3.4. |
| **Shadow Ghost Area** | 2 Lanterns, Ghost PointA/PointB, and **ShadowGhost**: Animator, Rigidbody2D **Kinematic**, CircleCollider2D **trigger**, `ShadowGhost` (maxSpeed 2, chaseSpeed 3, damage 2). |
| **Storage Room** | **Storage Door** (solid collider, `StorageDoor`), **Spoon Button** (trigger + `SpoonButton`, `door` = Storage Door), **Crate** (Ground layer), **EnchantedSugar** (trigger), **Garden Archway (Exit)** (trigger + `LevelExit`). |
| **Hints** | 4 triggers with `HintTrigger`. |
| **Level2Manager** | Linked to Mina_0, HintText, MessageText and LevelCompletePanel. `nextSceneNumber` = Level-3's number in Build Settings. |

## Discussion questions and answers

**Q: How does Level 2 fit with the rest of the game?**
A: It uses the group's shared Mina, PlayerStats, LevelManager, Checkpoint, Inventory, AudioManager and CameraFlow. My scripts only add the pantry challenges and talk to the shared scripts, for example `TakeDamage`, `Inventory.ingredients[1]` and `AudioManager.Instance`.

**Q: How does Mina lose half a heart?**
A: In the group's PlayerStats, `health` is 6 for 3 hearts, so each heart is 2. The honey calls `TakeDamage(1)` (half a heart) and the ghost does `TakeDamage(2)` (one heart). The heart Images are *Filled* Images, so `fillAmount` shows half hearts.

**Q: What happens step by step when Mina touches the honey?**
A: `OnTriggerEnter2D` checks the tag is Player and plays the honey sound. It saves `PlayerStats.lives`, sets `isImmune = false` so honey always hurts, and calls `TakeDamage(1)`. If her lives didn't change, the `StuckInHoney` coroutine turns off her PlayerController (stuck), waits 0.6 s, moves her to the HoneyRespawnPoint and turns it back on. If that half heart used a life, PlayerStats has already sent her back to the checkpoint.

**Q: Why check `lives` before and after?**
A: To know whether PlayerStats already respawned her at the checkpoint. If it did, the honey must not move her again.

**Q: What is a coroutine?**
A: A function that can wait (`yield return new WaitForSeconds`) without freezing the game. I use them for the honey, the flour sack, the message and the Level Complete panel.

**Q: How does the flour sack know Mina landed on top?**
A: In `OnCollisionEnter2D`, Mina's position must be higher than the sack's position + 1.2. Mina's pivot is her centre, so that only happens when she is standing on it.

**Q: How does the sack collapse and come back?**
A: The coroutine shows the cracked sprite, waits 0.5 s, shows bursting and turns the collider off (`box.enabled = false`) so she falls. Then it shows the empty sprite, waits 3 s, and shows the full sack with the collider on again. The GDD says the player can retry with no time limit.

**Q: Collision or trigger: why `OnCollisionEnter2D` for the sack but `OnTriggerEnter2D` for the honey?**
A: The sack is solid (Mina stands on it). The honey is a trigger (she sinks into it).

**Q: Why does ShadowGhost inherit from EnemyController?**
A: EnemyController already has speed, damage and `Flip()`, and it hurts the player in `OnTriggerEnter2D`. The ghost gets all of that and only adds its movement. That's the same idea as the group's MothEnemy.

**Q: How does the ghost decide where to go?**
A: Every frame it picks a target x:
1. If Mina is immune (just hurt), it flies away from her.
2. If she's between Point A and Point B, it flies at her (`chaseSpeed` 3).
3. Otherwise it patrols to B, then back to A.

`Mathf.Clamp` keeps the target between the points, `Vector3.MoveTowards` moves it, and `flipX` makes it face the way it moves.

**Q: Why is the ghost's Rigidbody Kinematic?**
A: It floats, so no gravity. It's moved by code, but a Rigidbody2D is still needed for its trigger to detect Mina.

**Q: How does pressing E open the door?**
A: The SpoonButton trigger sets `playerNear` and shows "Press E". In `Update`, if she's near, it isn't pressed yet and E is pressed, `Press()` changes the sprite, hides the sparkle, plays the click and calls `door.Open()`. `door` is linked in the Inspector.

**Q: Can Mina jump over the door?**
A: No. There's a solid wall above it up to the ceiling.

**Q: How is the sugar added to the inventory?**
A: `Inventory.ingredients` is a static array shared by the whole game. Index 1 is the Enchanted Sugar. The Inventory script turns slot 2 on when it's true.

**Q: Why are `startOfLevel3` and `testingLevel3Alone` off in Level 2?**
A: They belong to Level 3. In Level 2 the `Level2Manager` has its own `startOfLevel2` (sugar reset) and `testingLevel2Alone` (gives the Moonberry from Level 1 while testing).

**Q: What happens when Mina loses all hearts?**
A: The group's PlayerStats takes a life and calls `LevelManager.RespawnPlayer()`, which moves her to `CurrentCheckpoint`, the start checkpoint of the pantry. With no lives left it's Game Over.

**Q: How does Level Complete work?**
A: The archway calls `LevelComplete()`, which turns Mina's PlayerController off, plays the jingle and shows the panel after 1.5 s with the first button selected. CONTINUE loads `nextSceneNumber` (Level-3). PLAY AGAIN reloads Level-2.

**Q: How do the buttons call the code?**
A: Each Button's **On Click ()** in the Inspector points to a `Level2Manager` function.

**Q: What are Sorting Layers used for here?**
A: The group's layers: the background on *BackGround*, tiles on *Ground*, objects on *Props*, the sugar on *Items*, and Mina, the ghost and the honey on *Characters*. The honey has a higher order so it covers Mina's feet.

**Q: Did you use AI?**
A: Yes, as an assisting tool, which the module leader's email allows, mainly for help with code and for making the pantry art and sounds. The Shadow Ghost is our team's design. I understand every script and object and can explain and change them.
