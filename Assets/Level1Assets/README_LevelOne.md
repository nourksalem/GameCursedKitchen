# The Cursed Kitchen — Level One: The Restaurant (Group 16)

Unity **2021.3.10f1**, 2D, built-in renderer, legacy Input Manager, uGUI (no extra packages).

## Open and play
1. Unity Hub → **Add** → `GamingMALAK/output/MinaLevelOne/UnityProject` → open with 2021.3.10f1.
2. Open `Assets/CursedKitchen/Scenes/LevelOne.unity` and press **Play**.
3. Build Settings already lists `LevelOne` (0) and `Level2_Pantry` (1).

If the scenes are ever missing or you change the layout code, run **Tools > Cursed Kitchen > Build Level One (scenes, HUD, build settings)**.
It first runs the pack's own **Tools > Mina Level One > Build sprites, animations and preview** if `Assets/MinaLevelOne/Generated` does not exist yet, then regenerates both scenes.
**Tools > Cursed Kitchen > Run automated Level One playtest** plays the whole level automatically and writes `Logs/PlaytestResults.txt` (next to `UnityProject`).

## Controls
| Action | Keys |
|---|---|
| Move | ← → or A / D |
| Run | hold Shift |
| Jump | Space (again only after landing) |
| Duck | S or ↓ |
| Interact (pantry door) | E at the door |
| Collect | automatic on touch |
| Skip opening | Enter / Esc |
| Restart at Game Over | Restart button (or R / Enter) |

## Level flow (about 60 units wide, two background widths, four sections)
1. **Entrance** — opening (Mina enters, a shadow rises behind her, she turns, it vanishes with *ShadowVanish*, the ingredients are gone) →
   objective "Find the missing Moonberry" → chair → table 1.
2. **Stone ledges** — tall table → two floating stone ledges → drop onto the low counter (or skip the ledges along the floor and climb the counter).
3. **The spill (GDD core beat)** — tall table 2 → bump the crate → *Spill* → glowing purple *Puddle* on table 3 → jump it →
   glowing Moonberry on table 4 (*CollectSparkle*, HUD slot fills, door unlocks).
4. **The curse spreads** — jump a cursed floor puddle → table D → a puddle too wide for a walking jump: jump to the stone ledge above it,
   then down past it (or take a running jump) → E at the pantry door at the far right → celebration → `Level2_Pantry`.

Checkpoints: start, tall table, counter, table 2 (behind the spill), Moonberry table, table D.

Damage (updated flowchart): 3 lives × 3 hearts. Each distinct puddle touch (the spill or a curse puddle) = −½ heart (the HUD shows half hearts), Hurt animation, back to the
last checkpoint with zero velocity, ~1.5 s flicker protection. Last half heart lost (6 hits) = −1 life and hearts refill.
0 lives (18 hits in total) = Defeat animation, Game Over, Restart. `Level1PlayerStats` counts health in half hearts (`maxHealth` 6).
The Moonberry and the open door are kept through respawns; Restart resets everything.

## Where things are
| Feature | Script / GameObject | Lab |
|---|---|---|
| Sorting layers Background, Default, Platforms, Props, Hazards, Player, Effects | `LevelOneSceneBuilder.EnsureLayers`, every SpriteRenderer | Lab 1 |
| Movement, run, duck, single jump, groundCheck, Ground layer | `Level1PlayerController` on **Mina** (+ `groundCheck` child) | Lab 2 |
| Animations via Animator int `Motion` 0–7, flipX | `Level1PlayerController.UpdateAnimation / PlayMotion` | Lab 3 |
| Smooth clamped camera + look-ahead | `CameraFollow` on **Main Camera** | Lab 4 |
| Table friction (Rough Material 0.6), Mina no-friction | `Assets/CursedKitchen/Physics` | Lab 4 |
| Checkpoints, respawn, hazard trigger | `Level1LevelManager`, `Level1Checkpoint` (CP_*), `SpillHazard` on **Puddle**, `FallRespawnZone` | Lab 5 |
| Hearts, lives, immunity flicker | `Level1PlayerStats` on **Mina** | Lab 6 |
| Crate spill (once per run) | `CrateSpill` on **Crate** | Lab 5/6 |
| Stone ledges, curse puddles near the pantry | `LevelOneSceneBuilder.Ledge / CursedPuddle` (`SpillHazard` on each **Cursed Puddle**) | Lab 5 |
| Moonberry pickup, carry-over, locked exit | `MoonberryPickup`, `GameSession` (static), `ExitDoor` on **Pantry Door** | Lab 7 |
| Music + SFX sources, single persistent manager | `Level1AudioManager` prefab (DontDestroyOnLoad) | Lab 7 |
| Canvas HUD, buttons, scene loading | `HUDController`, `Level1NavigationController` on **HUD Canvas**, `PantryArrival` | Lab 8 |
| Opening sequence | `IntroCutscene` on **Opening Sequence** | — |

## Verification
Automated Play Mode test (real editor, real physics; the driver only presses the virtual move/jump/E inputs): **81 passed, 0 failed** (including the full ledge route, the curse route to the door with no hits, and half-heart damage through all 18 hits to Game Over) —
results in `output/MinaLevelOne/Logs/PlaytestResults.txt`, screenshots in `Logs/PlaytestScreenshots`. Re-run from the command line:

```
"C:\Program Files\Unity\Hub\Editor\2021.3.10f1\Editor\Unity.exe" -projectPath <this UnityProject> -executeMethod CursedKitchen.EditorTools.CommandLine.BuildAndPlaytest -logFile <log>
```

(`CommandLine.Build` only regenerates scenes; `CommandLine.Playtest` only tests.) Still worth checking by hand: jump feel with a real keyboard, audio mix by ear, and overall look.

Runtime scripts: `Assets/CursedKitchen/Scripts`. Editor tools: `Assets/CursedKitchen/Editor`. Play-test driver (editor only): `Assets/CursedKitchen/Tests`.
Original extras made for this level (Moonberry sprite, glow, all audio) come from `Tools/generate_level_one_assets.py`.
