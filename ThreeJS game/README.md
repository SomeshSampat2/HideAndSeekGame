# CHROMA HIDE

A single-player paint-and-hide stealth demo built with Three.js. You are a blank white figure in the dark, ornate **Grand Mansion**. Paint yourself into the wallpaper, fold your body into a shape that does not belong, and hold still while the Curator searches with a lantern and a rifle. Or choose **Hunter** on the menu and turn the house around: three hiders have painted themselves into the rooms, and you have 150 seconds and a six-round rifle to find them.

This is a vertical slice, not a multiplayer game yet. The goal is to prove the core fantasy — **sample the room, paint your body, choose a silhouette, survive the hunt** — and to let you play the other side of it.

![Menu](shots/01-menu.png)

## Run

```bash
npm install
npm run dev
```

Open the URL Vite prints (usually `http://localhost:5173`). Choose **Hider** or **Hunter** on the menu, then click the gold play button. Audio begins on that click.

Production build:

```bash
npm run build
npm run preview
```

## Controls

| Input | Action |
| --- | --- |
| `W A S D` | Move |
| Mouse | Look |
| `Ctrl` | Crouch / stand (hider) |
| `F` | Paint Studio (hider, preparation phase only) |
| Hold `R` | Pose wheel — move the mouse to choose, release to lock (hider) |
| Left click | Fire the rifle (hunter) |
| Right mouse (hold) | Aim down the rifle (hunter) |
| `R` | Reload (hunter) |
| `Shift` | Sprint (hunter) |
| `E` | Eyedropper (in Paint Studio) |
| `B` | Brush (in Paint Studio) |
| `[` / `]` | Decrease / increase brush size (in Paint Studio) |
| Left-drag | Paint (in Paint Studio) |
| Right-drag | Orbit the paint camera |
| Mouse wheel | Camera distance / paint camera zoom |
| `Esc` | Pause / leave Paint Studio |

## Graphics settings

Open **Settings** from the menu or the pause screen. Both panels expose the same controls and apply changes immediately. **The game opens in Balanced + Low-poly geometry by default** — a sensible middle ground that runs on integrated GPUs while still keeping PBR materials, soft lighting, bloom, and atmosphere.

- **Visual quality** — Low, **Balanced (default)**, Medium, High, or Custom.
- **Geometry detail** — **Low poly (default)** or High detail. Changing this reloads the scene, because the current level is rebuilt at the new polygon budget.
- **Shadows** — Off, Low (moon only), or High (moon + chandelier). Off also disables the shadow map pass entirely.
- **Render scale** — 50% to 100%. This is the first thing to lower on a high-DPI laptop.
- **Ambient occlusion**, **Bloom**, **Anti-aliasing**, **Film grain**, **Atmosphere** (dust and light shafts) — individual toggles.
- Changing any individual control switches the preset to **Custom**.

The presets:

| Preset | Shadows | SSAO | Bloom | AA | Grain | Atmosphere | Render scale |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Low | Off | Off | Off | Off | Off | Off | 65% |
| **Balanced (default)** | Low (moon) | Off | On | On | Off | On | 80% |
| Medium | Low (moon) | Off | On | On | On | On | 85% |
| High | High (moon + chandelier) | On | On | On | On | On | 100% |

The settings persist in `localStorage` (key `chroma-hide-settings-v2`). The Low preset still keeps PBR materials and the full lighting rig — it just removes the expensive passes, so it runs on integrated GPUs without turning the level into a flat grey box.

### Low-poly geometry

Low-poly mode rebuilds the mansion with a smaller polygon budget and lets the CC0 PBR textures and procedural materials carry the detail:

- Rounded furniture and cushions use 1 bevel segment instead of 3.
- Cylinders, spheres, torus rings, lathe profiles, piano curves, globes, and capsule limbs use roughly half the segments.
- **The 3D book rows are replaced by a procedural book-spines texture** on the back of each shelf — the single biggest triangle saving.
- Chandelier crystals are removed (the brass arms and candles remain).
- Fewer balloons, bunting flags, flowers, leaves, plates, and stacked books.
- The architecture, colliders, navigation, textures, lighting, and gameplay are identical.

Measured: **Low poly 110,685 triangles / 144 meshes** vs **High detail 259,222 / 146**. Both run at 60 fps here; the low-poly budget is there for weaker GPUs.

## The loop

1. **Preparation — 90 seconds.** Explore the mansion, find a spot, press `F`, sample the surface behind you with the eyedropper, paint your body, and choose a pose. The timer keeps running while you paint.
2. **The Hunt — 120 seconds.** The doors open and the Curator enters. He patrols the house, listens for movement, and builds suspicion when your colour, silhouette, or movement gives you away. If he raises the rifle and fires while you are in his sights, the round ends.
3. **Results.** Survive the full 120 seconds to win. Your camouflage rating is based on the best blend you achieved and whether you survived. Close calls, poses used, and time survived are recorded.

The HUD **BLEND** gauge is a live estimate of how well your painted body matches the surface behind it from your own camera. The seeker evaluates you from his eyes, not yours — a disguise that looks perfect from your angle can fail from the doorway.

### As the hunter

1. **The house closes — 20 seconds.** You wait behind the velvet rope in the entrance hall while three hiders scatter into the library, dining room and parlor and paint themselves into their chosen corners.
2. **The hunt — 150 seconds.** The rope drops. Search the house with the Curator's lantern, hold right mouse to steady the rifle, and left-click to fire. Six rounds; `R` reloads. Hiders breathe and shuffle when you are close, and bolt if you crowd them or a shot lands nearby.
3. **Results.** Find all three to clear the house. The clock or a bad aim lets them outlast you. The result card shows time taken, shots fired, accuracy, and hiders found, with a hunt rating from S to D.

![Preparation](shots/02-prep.png)

## What is in the demo

### The Grand Mansion
Six connected rooms, all built procedurally and lit as a single space:

- **The Grand Ballroom** — mahogany panelling, three chandeliers, a grand staircase with a velvet rope, a grand piano, party balloons, bunting, a marble medallion floor.
- **The Green Hall** — emerald damask, checkerboard marble, a long runner, portraits, sconces, a grandfather clock, coat rack, console tables, and a library arch.
- **The Library** — floor-to-ceiling bookcases, a rolling ladder, a reading table, leather club chairs, a fireplace, and a globe.
- **The Dining Room** — burgundy damask, a long banquet table, red velvet chairs, a china cabinet, a candelabra, and a chandelier.
- **The Blue Parlor** — sapphire damask, a blue velvet suite, a fireplace, a coffee table, a gramophone, and a view into the dining room.
- **The Entrance Hall** — double mahogany doors with gold inlay, a transom, checkerboard marble, a chandelier, and the Curator's staging area during preparation.

Every room has multiple hiding surfaces at different heights: rugs, wallpaper, wainscoting, curtains, marble, wood, upholstery, books, and party decorations. The foyer is closed with a velvet rope during preparation; it opens when the hunt begins.

### Hunter mode
Choose **Hunter** on the menu and the Curator becomes your avatar:

- **Over-the-shoulder camera** — the body sits left of the crosshair; hold right mouse to pull in, narrow the FOV, and tighten the spread.
- **Six-round rifle** — left click fires, `R` reloads, recoil kicks the camera, and a hit marker confirms a hit. Ammo and a noise meter replace the blend gauge.
- **Three hiders** — each picks a corner in the library, dining room or parlor, samples the wall, wainscot and floor, paints the body to match, and curls up. Their paint uses a 1024 atlas so three extra characters stay cheap.
- **They do not sit still forever** — a hider within ~3 m with line of sight builds tension and bolts to another spot. A shot landing close, or walking into one, startles them too. Breathing and footsteps are positional audio cues.
- **Hunt rating** — clear all three for an S/A/B based on time and accuracy; run out of time and they outlast you with a C or D.

![Hunter menu](shots/hunter-02-menu-hunter.png)
![A hider painted into the library](shots/hunter-05-hidden-hider.png)

### Sakura Vale
![Sakura Vale](shots/vale-02-menu-vale.png)

A second, outdoor map built entirely from procedural geometry and canvas textures — a stylised anime natural environment rather than a photoreal interior:

- **The Blossom Gate** — a vermilion torii with a shimenawa rope and shide papers, framed by cherry trees and stone lanterns. The preparation rope spans the whole glen; it disappears when the hunt begins.
- **The Petal Meadow** — wind-swept instanced grass, wildflowers, tall grass hiding patches, mossy boulders, and a stepping-stone path.
- **The Koi Pond** — a custom water shader with depth, fresnel, sun glints, ripples, a shore band, lily pads, lotus, reeds, and drifting petals.
- **The Waterfall** — a two-layer scrolling cascade, splash pool, foam, rising mist, and a mossy cliff lip.
- **The Shrine Steps** — a cedar shrine with a broad gabled roof, chigi finials, veranda railing, dark interior, altar, hanging scroll, paper lanterns, and two fox guardians.
- **The Moon Bridge** — an arched wooden bridge over a dry stone gully, low enough to crouch beneath.
- **The Bamboo Grove** — tall stalks with node rings and leaf cards, swaying in the wind.
- A cliff ring, layered distant hills, a gradient sky dome, drifting clouds, falling cherry petals, fireflies, sun shafts, and a warm sun with 2048 px shadows.
- The Warden replaces the Curator here: a straw kasa, deep green coat, and a dimmer lantern.

The vale is a heavier scene than the mansion (more instanced foliage and a larger outdoor shadow area), so it defaults to Balanced + Low poly like the mansion and is best at 60 fps there. High quality is opt-in.

### Paint Studio
- **3D eyedropper** — hides the character for one frame, reads the rendered pixel under the cursor, and restores it. Samples the real lit colour, including shadow.
- **HSV colour wheel**, value slider, hex readout, and a 16-colour stage palette. Sampled colours are added to a recent-swatches row.
- **Brush size from 0.5 cm to 30 cm**, with 1 / 2.5 / 5 / 10 / 20 / 30 cm presets and `[` / `]` shortcuts, plus opacity, roughness, and metalness. Roughness and metalness are painted into separate maps, so a brass disguise is possible.
- **2048² UV atlas** — 16 body parts in a 4×4 grid, painted with soft stamps and smooth stroke interpolation. Texture uploads are throttled so painting stays smooth.
- **Pose-first workflow** — poses change the silhouette and the collision height; painting is stored in UV space, so the paint survives pose changes.

![Paint Studio](shots/08-paint.png)

### Poses
Five poses for the player: **Stand**, **Crouch**, **Curl**, **Lie Flat**, **Sit**. Each has its own joint targets, body height, camera target, and shadow. The prone poses let you crawl under tables and consoles. A pose that reads as an object rather than a person is often more important than a perfect colour match.

The Curator has his own **Aim** pose for the rifle.

### The Curator / The Warden
- Patrols a 34-waypoint route through the mansion (and a 24-waypoint loop through the vale) using A* on a 0.35 m navigation grid.
- ~105° vision cone, 16 m range, line-of-sight raycasts against the merged scene BVH.
- Camouflage scoring: for ~20 sample points on your body, he compares the painted colour to the surface behind you in CIE Lab space, from his own eye, and multiplies by a pose factor.
- Close-range silhouette penalty: a standing figure in the open is noticed quickly; a curled, painted shape can survive much closer.
- Hearing: movement within 9.5 m adds suspicion and updates his last-known position.
- State machine: patrol → investigate → chase → aim → fire. He telegraphs the aim with a visible pose and a lantern; breaking line of sight before the shot saves you.
- Lantern spotlight, top hat, tailcoat, rifle with paint splatters, and a muzzle flash. In the vale the same rig wears a straw kasa and a green coat, and carries a dimmer lantern.
- In Hunter mode the player controls this same rig: over-the-shoulder camera, aim pose, muzzle flash, tracer, and lantern spotlight. The three hiders use the white hider rig with their own paint atlases.

![The Curator](shots/10-lie.png)

### Presentation
- PBR materials, soft shadows, SSAO, bloom, ACES tone mapping, SMAA, vignette, and film grain.
- Procedural damask wallpaper, checkerboard marble, Persian rugs, classical portrait paintings, globe, fabric weaves, brushed metal, dust, and light shafts.
- CC0 Poly Haven texture sets for wood, marble, parquet, velvet, leather, and metal.
- Procedural nature art: meadow grass, bark, layered rock, water ripples, blossom petals, bamboo leaves, clouds, waterfall streaks, and a hand-painted sky gradient.
- Instanced wind-swept grass and flowers, instanced falling petals, drifting clouds, fireflies, waterfall mist, and a two-layer water/waterfall shader.
- Procedural WebAudio: a sparse minor waltz, room tone, footsteps, brush noise, eyedropper blips, heartbeat, detection sting, rifle shot, and win/lose chords.
- UI: title menu, how-to panel, settings, HUD, paint studio, pose wheel, pause, and results. Graphics can be set to Low, Balanced, Medium, High, or a granular Custom mix (shadows, SSAO, bloom, AA, grain, atmosphere, render scale), plus a Low-poly/High-detail geometry toggle.

![Ballroom](shots/20-ballroom-wide.png)

## Research notes

The demo is inspired by the paint-and-hide genre, especially **MECCHA CHAMELEON** (Steam, June 2026, developed by lemorion_1224). The research that shaped this prototype:

- **Teams and win conditions.** Hiders and Seekers. Seekers win by finding everyone before the timer; hiders win if at least one survives. Modes include Normal, Infection, and Double.
- **The paint is the mechanic.** Hiders start as pure white figures. They sample the stage with a 3D eyedropper, paint their bodies, and use shadows, patterns, and colour gradients. Colour alone is not enough: outline, lighting, shadow, and silhouette give players away.
- **Pose first, paint second.** Poses include crouch, curl, lie flat, wall-stick, backbend, and slanted. Wall-sticking has dedicated raise/lower/release controls. The pose changes which surfaces are visible, so painting before posing misaligns the disguise.
- **Seekers are first-person and have no flashlight.** They rely on ambient light and their eyes, then shoot a hider to eliminate them. This makes readable rooms and strong contrast essential.
- **The reference maps are photoreal interiors.** The mansion has dark wood panelling, chandeliers, checkerboard marble, damask, paintings, balloons, and party decorations. The white characters are deliberately simple against that detail. Sakura Vale trades that for a stylised anime exterior: flat blossom canopies, saturated meadow greens, a painterly sky, and a shader pond.

### What this demo keeps
- Hider-versus-seeker loop with preparation and hunt phases, playable from both sides.
- A hunter role with an over-the-shoulder rifle, three painted hiders, and a hunt rating.
- 3D eyedropper, HSV painting, roughness/metalness, swatches, brush controls.
- Pose-first hiding, including prone poses that change collision height.
- Seekers with vision, line of sight, camouflage evaluation, investigation, and shooting.
- The photoreal-ish mansion, party decorations, and white humanoid hiders.
- The "one survivor wins" condition.

### What is intentionally out of scope for now
- Multiplayer, public/private rooms, and streaming integration.
- Wall-sticking, backbend/slanted poses, glow paint, and 11-pose wheels.
- The full map list (Sewer, Backrooms, Penguin Hotel, etc.) and infection/double modes.
- A character creator or cosmetic progression.

## Tech stack

| Library | Version | Role |
| --- | --- | --- |
| `three` | 0.187.0 | Renderer, scene graph, PBR materials |
| `postprocessing` | 6.39.6 | SSAO, bloom, ACES tone mapping, SMAA, vignette, grain |
| `three-mesh-bvh` | 0.9.18 | Fast raycasts for line of sight, eyedropper, camera collision |
| `simplex-noise` | 4.0.3 | Procedural texture and motion noise |
| `vite` | 6.4.1 | Dev server and build |
| `typescript` | 5.9.3 | Type checking |

The world is merged by material into ~30 static meshes and uses a BVH for raycasts. The character and Curator stay separate because they animate. Balloons are merged into one vertex-coloured mesh per cluster to keep draw calls down.

### Performance

On the development machine at **1440×810**:

| Scene | Settings | FPS | Meshes | Triangles |
| --- | --- | --- | --- | --- |
| Grand Mansion | Balanced + Low poly (default) | 60 | 117 | 96,949 |
| Grand Mansion, Hunter mode | Balanced + Low poly | 60 | 121 | 101,203 |
| Grand Mansion | High + High detail | 60 | 146 | 259,222 |
| Sakura Vale | Balanced + Low poly (default) | 60 | 93 | 267,956 |
| Sakura Vale | High | ~43 | 93 | 267,956 |
| Sakura Vale | High + High detail | ~29 | 98 | 297,958 |

The Low preset turns off shadows, SSAO, bloom, anti-aliasing, grain, and atmosphere, and drops render scale to 65%. Medium uses low shadows at 85% scale; High is the full pipeline. The vale's High + High detail numbers are from headless Chrome and are the reason High detail stays opt-in.

## Project layout

```
src/
  main.ts                 bootstrap
  core/
    Game.ts               orchestration, rounds, camera, debug API
    Renderer.ts           renderer, composer, post FX, quality
    Input.ts              keyboard/mouse/pointer lock
    Audio.ts              procedural WebAudio
    Assets.ts             PBR texture loading
    Collision.ts          AABB colliders, capsule movement, ray queries
    NavGrid.ts            walkability grid + A*
    utils.ts              math, seeded random, canvas helpers
  world/
    Level.ts              shared Level/LevelMeta interface
    Mansion.ts            mansion floor plan, architecture, props, lights
    Materials.ts          mansion PBR material library
    Textures.ts           damask, marble, rugs, portraits, dust, shafts
    Props.ts              furniture, chandeliers, balloons, doors, stairs
    SakuraVale.ts         glen layout, water, sky, instancing, petals, fireflies
    NatureMaterials.ts    procedural nature materials and water/sky shaders
    NatureTextures.ts     grass, bark, rock, petals, clouds, waterfall
    NatureProps.ts        cherry trees, cliffs, torii, shrine, bridge, bamboo
    Builder.ts            static merging, world UVs, colliders
  player/
    Character.ts          hider rig, poses, animation
    PaintSystem.ts        paint atlas + roughness/metalness maps (2048 player, 1024 hiders)
    PlayerController.ts   movement, third-person/paint camera
    HunterController.ts   over-shoulder camera, aim, six-round rifle, reload
  ai/
    Seeker.ts             patrol, vision, suspicion, chase, shoot
    Hider.ts              hiding spots, auto-paint, panic/flee, hit handling
    Camouflage.ts         paint-versus-background scoring
  ui/
    UI.ts                 screens, HUD, paint panel, pose wheel
    ColorWheel.ts         HSV wheel
  styles.css
```

## Verification

With the dev server running:

```bash
npm run verify          # mansion: menu, prep, paint, rooms, hunt, results
npm run verify:gameplay # mansion: painting, eyedropper, seeker chase/shoot, win, pause
npm run verify:hunter   # hunter: role menu, prep, hiders, shooting, win, loss, hider return
npm run verify:vale     # vale: menu, prep, vista, paint, hunt, warden, results
```

All scripts use Playwright with the installed Chrome. Screenshots are written to `shots/`.

## Credits

- Poly Haven texture sets (CC0): dark wood, paneled wood, walnut veneer, oak planks, herringbone parquet, marble, marble tiles, velour velvet, brown leather, decrepit wallpaper, dirty carpet, metal plate.
- Everything else is generated in code: damask, checkerboard marble, rugs, portraits, globe, fabric normal maps, dust, light shafts, paint splats, meadow grass, bark, layered rock, water ripples, blossom petals, bamboo leaves, clouds, waterfall streaks, and the vale sky gradient.
- System fonts only (Bodoni 72 / Didot / Avenir Next / SF Mono).
- Inspired by the paint-and-hide genre, especially MECCHA CHAMELEON by lemorion_1224.

## Next steps

1. **Multiplayer.** Authoritative server (Colyseus or a custom WebSocket room) with 2–10 players, lobby codes, team assignment, and server-side hit validation.
2. **Wall-sticking and the full pose wheel.** Add surface attachment, raise/lower, and release, then expand to the full pose set.
3. **More maps.** The mansion and the vale are two maps; the architecture and the `Level` interface are reusable for a sewer, backrooms, hotel, or another outdoor biome.
4. **Better character fidelity.** The current hider is a procedural blob; a GLTF character with blendshapes and a proper skinned pose rig would improve close-ups without changing the paint system.
5. **More paint tools.** Pattern stamps, symmetry, undo layers, glow paint, and per-material presets.
6. **Deeper hunter mode.** Randomized hiding plans, hider peeking and relocation, footprint trails, and a lantern sweep.
7. **Streaming and spectator tools.** Free-camera spectating, player name tags, and viewer-participation hooks.
