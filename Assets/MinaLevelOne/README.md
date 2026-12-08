# Mina's Cursed Restaurant — Level One Asset Pack

Target: **Unity 2021.3.10f1**. Original art generated with the built-in image generation tool from the approved Mina character and restaurant references.

## Quick start in Unity

1. Open your Unity project in an activated Unity 2021.3 editor.
2. Choose **Assets > Import Package > Custom Package**, select `MinaLevelOne.unitypackage`, and import all items.
3. Wait for scripts to compile, then choose **Tools > Mina Level One > Build sprites, animations and preview**.
4. Open `Assets/MinaLevelOne/Generated/Scenes/LevelOne_ArtPreview.unity` to inspect the assembled level art.
5. Open `Mina_AnimationGallery.unity` in the same folder and press Play to preview all eight character animations.

Alternatively, copy `UnityProject/Assets/MinaLevelOne` into your project's `Assets` folder and run the same Tools menu. The included `UnityProject` is also a minimal standalone project folder for Unity Hub; Unity creates its missing default settings and Library when first opened.

The setup tool creates a new numbered Generated folder if one already exists. It does not replace an existing scene. It updates the import settings of this pack's five images and asks you to save any modified scene before opening the preview scenes.

## Included artwork

| Sheet | Actual PNG size | Layout | Contents |
|---|---|---|---|
| Background.png | 2172 × 724 | One panorama | Restaurant architecture, fireplace, window, chandelier, hanging pans, jars, banners and cobwebs |
| Mina.png | 887 × 1774 | 4 columns × 8 rows | 32 character animation frames |
| Props.png | 1254 × 1254 | 4 columns × 4 rows | 16 isolated gameplay props |
| Effects.png | 1254 × 1254 | 4 columns × 4 rows | 16 effect frames, four sequences |
| UI.png | 1774 × 887 | 4 columns × 2 rows | 8 HUD sprites |

All four sprite atlases have genuine alpha transparency. The background is opaque. Original PNGs are in `UnityProject/Assets/MinaLevelOne/Art/`.

The generator returned dimensions different from the requested nominal dimensions. **Do not slice using 256px or 384px fixed cells.** The setup tool calculates each boundary from the actual width/height with rounding, names the sprites, trims props/UI metadata, and anchors Mina's feet using alpha bounds. Artwork pixels are preserved. Exact cells and visible bounds are recorded in `ASSET_MANIFEST.json`; the import tool also writes `IMPORT_REPORT.txt` in the Assets folder.

## Mina animations

Read each row from left to right. Each sequence contains four drawn frames. Horizontal movement uses **Walk**; set `SpriteRenderer.flipX = true` for left-facing movement.

| Row | Animator Motion value | Animation | FPS | Loops |
|---|---|---|---|---|
| 1 | 0 | Idle | 5 | Yes |
| 2 | 1 | Walk | 9 | Yes |
| 3 | 2 | Jump | 10 | No |
| 4 | 3 | Fall | 6 | Yes |
| 5 | 4 | Land | 12 | No |
| 6 | 5 | Hurt | 10 | No |
| 7 | 6 | Defeat | 7 | No |
| 8 | 7 | Celebrate | 7 | Yes |

The Tools menu builds `.anim` clips, `Mina.controller`, and `Mina.prefab`. The controller uses an integer parameter named `Motion`, with immediate transitions. Gameplay code can call `animator.SetInteger("Motion", 1)` for Walk. Set the parameter back to Idle or another state when a one-shot action finishes; non-looping states do not automatically return to Idle. For a second consecutive Hurt animation, call `animator.Play("Hurt", 0, 0f)` to restart it.

Jump and fall frames supply body poses; movement and jump height must come from your character controller. These are short, four-frame animation sequences suitable for a first playable version, not a rigged character or long hand-polished animation set.

## Props, in row order

1. Low table, tall table, cloth table, chair.
2. Closed crate, open crate, locked exit doorway, open exit doorway.
3. Middle floor module, left floor cap, right floor cap, stone step.
4. Onion ingredient, plates and jar, cooking pot, candles.

The open crate sprite is named `CrateTipped`; rotate it slightly when triggering the spill. Door open/closed states are a two-state sprite swap, not a drawn opening animation. The floor pieces are modular illustrations; inspect joins and overlap slightly when arranging them. Fixed restaurant decor is part of the background image, not separately animated lighting.

## Effects and UI

Effects rows: **Puddle** (6 fps looping), **Spill**, **CollectSparkle**, **ShadowVanish** (10 fps one-shot). Each effect receives a clip, controller and prefab. Disable/destroy one-shot effects after playback in your gameplay code.

UI row 1: full heart, empty heart, Mina portrait, blank lives panel.
UI row 2: empty ingredient slot, filled ingredient slot, lock, exit arrow.

The panels intentionally contain no numbers; add UI Text or TextMeshPro in your game so values can change. The example scene uses built-in TextMesh for a package-independent visual demonstration. UI prefabs are SpriteRenderer samples; use their sprites in Canvas Image components for a real HUD.

## Level rules to connect

- Start with **3 lives and 3 hearts per life**.
- A distinct hazard hit removes 1 heart. Add brief invulnerability to avoid draining health every physics frame.
- At zero hearts, subtract 1 life. If lives remain, refill 3 hearts and respawn safely.
- At zero lives, show game over.
- Collecting the onion changes inventory from 0/1 to 1/1 and unlocks the exit.
- Mina must enter the unlocked door to complete the level and transition to the next scene.

The art-preview scene has a static HUD and no collisions, health logic, item collection, or scene transition. This delivery is an **art and animation asset pack**, not a completed playable level. No audio, music, or next-level assets are included.

## Local previews and verification

Open `Preview.html` in a browser for an animated sprite-sheet viewer, left/right flip, and prop/UI browser. It uses the original local PNGs and works without a server.

Verified: PNG integrity, real alpha channels, all 72 sprite cells contain artwork, and all three C# files compile against the installed Unity 2021.3.10f1 assemblies. The package archive and paths are checked. **Unity editor execution and scene rendering could not be completed because the installed editor reports an inactive license.** The supplied package contains the artwork and setup scripts; the generated clips, prefabs and scenes are created when you run the Tools menu in an activated editor.

The builder uses Unity's [TextureImporter.spritesheet](https://docs.unity3d.com/2021.3/Documentation/ScriptReference/TextureImporter-spritesheet.html), [AnimationUtility.SetObjectReferenceCurve](https://docs.unity3d.com/2021.3/Documentation/ScriptReference/AnimationUtility.SetObjectReferenceCurve.html), and [AnimatorController.CreateAnimatorControllerAtPath](https://docs.unity3d.com/2021.3/Documentation/ScriptReference/Animations.AnimatorController.CreateAnimatorControllerAtPath.html) APIs. The included metadata is for Unity 2021; later versions may deprecate these APIs.

Full generation prompts are in `GENERATION_PROMPTS.md`.
