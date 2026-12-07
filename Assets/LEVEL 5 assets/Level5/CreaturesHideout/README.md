# The Creatures’ Hideout

Level 5 artwork for Cursed Kitchen. The pack contains two 1927 × 816 backgrounds, 62 transparent individual sprites, and 12 transparent animation sheets with matching Unity clips.

## Assemble the room

- Use **Creatures Hideout - Decorated** for the fully furnished panorama. It contains the hearth, furniture and locked door as part of the painting.
- Use **Creatures Hideout - Architecture Plate** for the interactive room. Place its SpriteRenderer behind the individual props. With its transform at the origin and scale 1, the walkable stone surface is approximately at world Y = −2.72. Suggested starting X positions are −7.9 for the entrance, −1.1 for the hearth, 3.2 and 5.2 for the prep tables, and 8.0 for the boss entrance.
- Textures are set to Sprite (2D and UI), 100 pixels per unit, Point filtering, no mipmaps, and uncompressed color. Keep the PNGs and their `.meta` files together when copying the asset pack.
- The full **Boss Entrance - Locked** sprite includes the carved skull, vines, aura and padlock. For a door with a swappable lock, assemble **Boss Door Leaf**, **Pointed Arch**, **Skull Keystone**, **Boss Briars** and **Violet Door Aura** in separate renderers. The two lock sprites share a 52 × 66 px canvas and pivot. Center the **Door Unlocking** burst on the lock.

## Assemble the puzzle

- **Saucer**, **Spire** and **Pillar** candles each have Unlit, Lit and Cleansed states. All nine use a 72 × 104 px canvas and the same bottom-center pivot. Each set preserves the candle body position, so changing `SpriteRenderer.sprite` keeps the candle anchored.
- To animate a lit candle, use its Unlit sprite and add a child SpriteRenderer with **Candle Flicker** or **Cleansed Flame Flicker**. At 100 pixels per unit, start the flame pivot approximately 0.34 units above the Saucer base, 0.57 above the Spire base and 0.44 above the Pillar base. Scale the flame child to roughly 0.45 and move the Saucer flame about 0.02 units left.
- The three **Cauldron** states share a 142 × 114 px canvas and pivot. Place **Bubbling Cauldron** above the rim when the effect should play.
- The three **Stove** states share a 150 × 131 px canvas and pivot. Use **Stove - Empty** as the base when driving the fire with a separate animation. Place the **Oven Flicker** or **Cleansed Flame Flicker** pivot inside the hearth, near the bottom of the opening.
- Each animation clip targets the SpriteRenderer on the same GameObject as its Animator. Pip’s four clips target one renderer and can be used as separate Animator states. The fire cleansing and door unlocking clips play once and finish on transparent frames.

## Animation sheets

Read frames left to right. Dimensions below are per frame.

| Sheet | Size in px | Frames | FPS | Playback |
| --- | --- | ---: | ---: | --- |
| Pip Idle | 168 × 190 | 8 | 7 | Loop |
| Pip Floating | 168 × 190 | 8 | 9 | Loop |
| Pip Talking | 168 × 190 | 8 | 9 | Loop |
| Pip Lantern Glow | 168 × 190 | 8 | 10 | Loop |
| Fireplace Flicker | 150 × 132 | 8 | 10 | Loop |
| Oven Flicker | 104 × 96 | 8 | 10 | Loop |
| Candle Flicker | 48 × 72 | 8 | 10 | Loop |
| Cleansed Flame Flicker | 52 × 80 | 8 | 10 | Loop |
| Bubbling Cauldron | 108 × 106 | 8 | 9 | Loop |
| Floating Violet Particles | 160 × 150 | 8 | 9 | Loop |
| Magical Fire Cleansing | 198 × 176 | 10 | 12 | Once |
| Door Unlocking | 190 × 190 | 10 | 12 | Once |

## Art direction

The built-in ImageGen tool used the supplied kitchen image as the primary reference across the panorama, transparent prop sources, and Pip. The prompt set followed the reference’s gothic masonry, violet moonlight, purple magic, amber fire, and side-scrolling proportions. The panorama prompts retained the layout and excluded the HUD, text, and the two playable-area characters. The prop prompts called for isolated, front-facing silhouettes. Pip’s source prompt specified a blue-cyan floating ghost with a chef’s toque, apron, expressive face, and amber lantern. The effects prompts covered violet and amber flames, boiling bubbles, motes, a cyan cleansing ring, and a gold-violet unlocking burst.
