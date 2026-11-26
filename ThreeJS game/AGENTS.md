# Chroma Hide — Project Guide

A single-player, browser-based paint-and-hide stealth demo built with Three.js. Inspired by the paint-your-body hide-and-seek genre (Meccha Chameleon). Not multiplayer yet — this is a polished vertical slice with two playable maps: the moonlit Grand Mansion and the anime-style Sakura Vale.

## Commands

```bash
npm install        # once
npm run dev        # dev server at http://localhost:5173
npm run typecheck  # tsc --noEmit
npm run build      # typecheck + production build to dist/
npm run preview    # serve the production build
```

Headless verification (Playwright + installed Chrome; dev server must be running):

```bash
npm run verify           # mansion: menu, prep, rooms, paint, hunt, results
npm run verify:gameplay  # mansion: painting, eyedropper, seeker chase/shoot, win, pause
npm run verify:hunter    # hunter role: menu, prep, hiders, shooting, win, loss, hider return
npm run verify:vale      # vale: menu, prep, vista, paint, hunt, warden, results
```

Screenshots are written to `shots/`. The scripts use `channel: 'chrome'`; the bundled headless shell is too slow for SSAO.

Current measured performance at 1440×810 in headless Chrome: **60 fps** on both maps at the default Balanced + Low poly. Mansion: **117 meshes / 96,949 triangles** as the hider, **121 / 101,203** as the hunter (High + High detail: **146 / 259,222**). Sakura Vale: **93 meshes / 267,956 triangles**; High quality is ~43 fps, and High quality + High detail is ~29 fps (98 meshes / 297,958 triangles) in headless Chrome (opt-in — the vale is much heavier than the mansion at High detail).

## Controls

| Input | Action |
| --- | --- |
| WASD | Move |
| Mouse | Look |
| Ctrl | Crouch / prone toggle |
| F | Paint mode (hider, prep phase only) |
| R (hold) | Pose wheel, release to commit (hider) |
| Left click | Fire the rifle (hunter) |
| Right mouse (hold) | Aim down the rifle (hunter) |
| R | Reload (hunter) |
| Shift | Sprint (hunter) |
| E | Eyedropper (in Paint Studio) |
| B | Brush (in Paint Studio) |
| [ / ] | Brush size down / up (in Paint Studio) |
| Mouse wheel | Camera distance / brush size (paint mode) |
| Left-drag on the body (paint mode) | Paint |
| Drag the room (paint mode) | Orbit the camera around the body |
| Click the room (paint mode) | Sample that surface's rendered colour |
| Right-drag (paint mode) | Orbit from anywhere |
| Esc | Pause / exit paint mode |

## Architecture

```
src/
  main.ts                 bootstrap, loading, window.__game debug API
  core/
    Game.ts               orchestrator, frame loop, state wiring
    Renderer.ts           renderer, composer, post FX, resize, quality
    Input.ts              keyboard/mouse/pointer lock
    Audio.ts              procedural WebAudio engine
    Assets.ts             texture loading + progress
    Collision.ts          AABB colliders, capsule movement, ray helpers
    NavGrid.ts            walkability grid + A*
    utils.ts              math, scratch objects, seeded random
  world/
    Level.ts              shared Level/LevelMeta interface and level ids
    Mansion.ts            mansion floor plan, architecture, props, lights
    Materials.ts          mansion PBR material library (Poly Haven + procedural)
    Textures.ts           mansion canvas texture generators (damask, marble, rugs, portraits)
    Props.ts              mansion furniture/prop builders
    SakuraVale.ts         outdoor glen layout, pond/waterfall, sky, instancing, petals
    NatureMaterials.ts    procedural nature material library (grass, blossom, water, sky)
    NatureTextures.ts     canvas grass/bark/rock/petal/cloud/waterfall textures
    NatureProps.ts        cherry trees, cliffs, torii, shrine, bridge, bamboo, lanterns
  player/
    Character.ts          hider rig, poses, animation, atlas material
    PaintSystem.ts        paint/roughness/metalness canvases, brush, eyedropper
    PlayerController.ts   movement, camera, paint-mode orbit
    HunterController.ts   player-controlled Curator, over-shoulder aim, rifle
  ai/
    Seeker.ts             model, patrol, vision, chase, shoot
    Hider.ts              hiding spots, auto-paint, panic/flee, hit handling
    Camouflage.ts         paint-vs-background scoring from a viewpoint
  game/
    Round.ts              phases, timers, win/lose, stats
  ui/
    UI.ts                 screens, HUD, paint panel, pose wheel
    ColorWheel.ts         HSV wheel canvas component
  styles.css
```

## Conventions

- TypeScript strict, no `any` unless interfacing with a library that forces it.
- 1 unit = 1 meter.
- Static geometry is merged by material; keep animated/transparent objects separate.
- Colliders are 3D AABBs (`minX/maxX/minY/maxY/minZ/maxZ`) so prone characters can go under furniture.
- Reuse scratch vectors/colors in hot loops.
- Do not add attribution lines to commits, files, or UI.
- No external network calls at runtime; assets are local.

## Debug API

`window.__game` exposes the following when `?debug=1`:

- `state`, `phase`, `role`, `stats`, `hunterStats`, `fps`, `sceneStats`, `info`
- `setRole('hider' | 'hunter')`
- `startRound()`, `skipToHunt()`, `win()`, `lose()`, `setTime(t)`
- `teleport(x, z)` (moves the hunter when the hunter role is active), `setPose(pose)`, `setPaintMode(bool)`, `setPaintColor(hex)`, `paintBody(hex)`
- `hiders` (index, state, alive, x, z, paint), `aimAt(x, y, z)`, `fire()` (hunter-only shot)
- `forceAlert()`, `setSuspicion(v)`
- `setPhotoCamera(px,py,pz,tx,ty,tz,fov)`, `clearPhotoCamera()`, `setUIVisible(bool)`
- `setQuality(q)`, `setGraphics(g)`, `graphics`
- `level` (current id), `setLevel('mansion' | 'vale')`
- `debug` (renderer, scene, camera, player, seeker, hunter, character, hiders, mansion, audio)

Use `setPhotoCamera` with `setUIVisible(false)` for clean room screenshots. Use `forceAlert` to test the chase/shoot path without waiting for natural detection.

## Current scope

- Two maps, chosen from the menu:
  - **The Grand Mansion** — ballroom, green hallway, blue parlor, library, dining room, foyer.
  - **Sakura Vale** — blossom meadow, koi pond, waterfall, shrine, torii, bamboo grove, moon bridge, cliff ring.
- One seeker per level: patrol → investigate → chase → aim → shoot, with vision, hearing, camouflage scoring, and a lantern. The mansion uses the Curator; the vale uses the Warden (straw kasa, green coat, dimmer lantern).
- The menu offers two roles. **Hider** is the original loop: 5 poses, 3D eyedropper, roughness/metalness painting, prep 90 s, hunt 120 s. **Hunter** hands the Curator to the player and puts three hiders in the mansion: prep 20 s, hunt 150 s.
- As the hunter: over-the-shoulder camera, aim-down-sights, six-round rifle with reload, hit marker, ammo/noise HUD, and a hunt rating. Hiders sample the wall and floor, paint themselves, curl up, breathe when you are close, and bolt if you crowd them or a shot lands nearby.
- Single-player only. Multiplayer, wall-sticking, glow paint, and further maps are future work.

## Levels

`src/world/Level.ts` defines the contract shared by `Mansion` and `SakuraVale`: `meta`, `colliders`, `query`, `nav`, `playerSpawn`, `seekerSpawn`, `waypoints`, `build`, `update`, `roomAt`, `resetBarrier`, `removeBarrier`, `setShadowQuality`, `setAtmosphere`, `updateMenuCamera`, and `dispose`.

- `Game` owns one `Level` at a time. Selecting a level card on the menu fades to black, disposes the current level, builds the new one, rebinds `PlayerController`/`Seeker` via `setWorld`, swaps the PMREM environment, and fades back in.
- `LevelMeta` carries all per-level copy and behaviour: name, kicker, tagline, map label, seeker name/title/yaw, play/quit labels, tips, win/lose quotes, outdoor flag, and `surfaceAt(x,z)` for footsteps.
- `Mansion` shares the Poly Haven `Materials`; `SakuraVale` builds and owns `NatureMaterials` and disposes them with the level.
- The vale's prep rope spans the full glen width (x ±20.6) so the player cannot walk around it. It is removed when the hunt starts.

## Hunter mode

- The menu role switch persists in `localStorage` under `chroma-hide-role`. `Game.role` is `'hider' | 'hunter'`; `startRound`, `resetRound`, `startHunt`, `updateRound`, `endRound`, `toMenu`, and the debug API all branch on it.
- The hunter spawns in the entrance hall at `(0, 4.6)` behind the velvet rope. Prep is 20 s; the hunt is 150 s. The barrier is removed when the hunt starts.
- Three `Hider` instances use `HIDER_PLANS`: library `(-10.5, -19.3)`, dining `(13.8, -13.4)`, parlor `(14.0, -4.3)`, all curled with their backs to a wall. `ALT_SPOTS` is the flee pool.
- Hiders use a 1024 paint atlas (`new Character(HIDER_ATLAS)`) to keep three extra characters affordable. On settling they sample the surface behind them, the wainscot, and the floor with `WorldQuery.firstHit`, read `material.userData.baseColor`, then fill the body and mottle the tiles. `PaintSystem` takes an atlas size and scales `pxPerM` accordingly.
- Hiders hold still until the hunter is within 3.3 m with line of sight and facing them; tension then builds and they bolt to a spot at least 5.5 m from the hunter. A shot landing within 1.8 m, or a hunter bump, also startles them. `beginHunt()` snaps and paints any hider that has not settled.
- `HunterController` owns movement, the over-the-shoulder camera, aim, ammo, reload, recoil, and hit resolution. Camera distance is 3.4 m (1.7 m aiming), shoulder offset 0.42 m (0.45 m aiming), pivot 1.46 m (1.44 m aiming), FOV 60/48/66. The camera pivot shoulder offset is clamped by a ray so it cannot sit inside a wall.
- The player hunter is the same blank figure as the hider, not the Curator. `Seeker.setForm('player')` swaps the body to the hider cloth material at 0.9 scale, hides the hat/coat/tails/lantern, and moves the rifle from the right elbow onto a `gunPivot` under `bodyRoot`. `gunPivot.rotation.x` follows the camera pitch (plus a fixed 0.3 rad low-ready offset while hip-firing), so the rifle tilts with the view in both states and collapses onto the exact aim axis when aiming. `Seeker.solveArm()` two-bone-IK's both arms onto the grip and forestock every frame. The NPC Curator keeps the tailcoat and lantern.
- The rig faces local +Z while the camera looks down local -Z, so the hunter's model yaw is `Math.PI - cameraYaw`. `cameraYaw + Math.PI` mirrors the body, so it turns the wrong way as you sweep the mouse.
- Six rounds, 1.35 s reload. Hip spread 0.007 rad, aim spread 0.0022 rad. The shot direction is computed **before** recoil is applied to the pitch, or every shot flies high. The ray is cast from the camera (so the crosshair is the aim point), but static occlusion is checked from the hunter's eye and the tracer starts at the rifle muzzle. Firing snaps the rifle onto the aim axis for one frame before `shotVisual`, so the flash leaves the barrel even from the carry pose.
- Hunter HUD: ammo/noise gauge, remaining hider count, ring crosshair, aim shrink, hit marker, and hunter result labels. Hiders breathe and footstep through positional audio when close.
- Results: find all three for a hunt rating based on time and accuracy; the clock or a bad aim lets them outlast you.

## Graphics settings

`GraphicsSettings` lives in `src/core/Renderer.ts` and contains `quality`, `shadows`, `ssao`, `bloom`, `antialias`, `grain`, `atmosphere`, `renderScale`, and `geometry`. Presets are `low`, `balanced`, `medium`, `high`; changing any individual control sets `quality` to `custom`. **The default is `balanced` + `geometry: low`.**

- `Renderer.applyGraphics(settings)` sets the pixel scale, shadow-map enable, and rebuilds the composer with only the enabled effects.
- `Level.setShadowQuality(level)` toggles the level's shadow casters and map sizes. Mansion: moon + chandelier spot (1024 low, 2048 high; spot only on high). Vale: sun (1024 low, 2048 high).
- `Level.setAtmosphere(on)` toggles level atmosphere. Mansion: dust and light shafts. Vale: fireflies, waterfall mist, and sun shafts.
- `geometry` is a build-time setting: `Props.setDetailLevel()` is called by `Mansion.build()`, and `SakuraVale` uses the same flag for grass/canopy/bamboo counts. Changing it in the UI saves the setting and reloads the page. Low detail reduces mansion segments and decorative counts, and thins the vale's grass/canopy/bamboo. Colliders, nav, and gameplay are unchanged.
- The vale uses a custom sky dome, a PMREM generated from a gradient sky scene, an unlit shader pond with depth/fresnel/sun glints, instanced wind-swept grass and flowers, instanced falling petals, and a dedicated outdoor HUD shade (`body.level-outdoor`).
- The menu settings panel and pause settings modal share the same controls; both are wired through `UIHandlers.onGraphics`.

## Character rig

The hider, the Curator, and the Warden share one `createRig()` in `src/player/Character.ts`. The body is a **single `SkinnedMesh`** (~1.6k triangles, 1.52 m tall) built procedurally from lofted tubes — torso/hips/neck, arms with mitten hands, legs, feet — plus one sphere head. Rings are skinned analytically along each limb, so elbows, knees, shoulders and hips bend without a gap. `BodyBuilder` records index ranges per body part and `createRig` turns them into geometry groups, so the Curator/Warden still gets four materials (porcelain, coat, trousers, boots) from one mesh.

- Paint tiles live in `PARTS` (`PaintSystem.ts`): `head`, `torso`, `armL/R`, `handL/R`, `legL/R`, `footL/R`. Each tile covers one continuous surface, so paint never breaks at an elbow or knee. `partFromUV()` recovers the part from the hit UV because there is only one mesh.
- `pxPerM` per tile makes a brush size in centimetres paint the same physical size on every part.
- `rig.joints` are `THREE.Bone`s. The Curator hangs the hat, skirt, tails, lantern and gun off them directly; the player hunter's rifle lives on `gunPivot` under `bodyRoot` instead, so the torso pose never drags the aim off target.
- `Character.getSamplePoints()` supplies the camouflage scorer with world points inside the body.

## Paint studio

- Entering paint mode does not lock the camera. The orbit pivot sits at 62% of the pose height; yaw is unbounded and pitch runs -1.15..1.35 rad, so you can inspect the body from below, above and all the way around. Scroll zooms 0.8-4.0 m.
- A drag is latched to one intent on press: starting on the body paints for the whole drag, starting on the room orbits. That keeps a stroke that slides off the body from spinning the camera, and a camera orbit from painting.
- A click on the room (press and release without moving more than 5 px) runs the same render-based eyedropper as `E`, so any surface in the room can become the brush colour without switching tools.
- Painting spawns falling paint droplets (`PaintDrips`, one instanced draw call, 72 max) and plays a wet contact slap, a brush loop while the stroke is live, and periodic drip plips.
- `PaintDrips` hides its instances by scaling them to zero and parks them at y = -50; it is cleared on round reset.

## Lessons baked into this codebase

- Nav rooms must not be inset at their shared boundaries; a 0.05 m inset creates a dead cell band at arches and the seeker routes the long way around. Wall colliders already provide clearance.
- Suspicion must accumulate every frame from the last perception result. Incrementing only on the 6 Hz camouflage tick makes the seeker ~6× too slow.
- Apply recoil after computing the shot direction. Kicking the pitch first makes the bullet use the raised angle, and every shot flies over a curled hider.
- The character rig faces local +Z; the camera looks down local -Z. Model yaw is `PI - cameraYaw`. `cameraYaw + PI` mirrors the body, so the hunter turns the wrong way as you sweep the mouse.
- A rifle parented to the elbow inherits the arm's rotation: raising the arm into the aim pose swings the barrel at the ceiling. Mount the player's rifle on `bodyRoot`, drive its pitch from the camera, and IK the arms onto it. Fire must re-pose the rifle before `shotVisual`, or the flash and tracer leave the hip-fire muzzle.
- Three extra characters at a 2048 paint atlas cost ~25 MB each. The hiders use 1024; `PaintSystem` scales `pxPerM` by `atlas / ATLAS` so brush sizes stay physical.
- Hider poses should break the silhouette. `crouch` and `stand` read as people against a wall; `curl` and `lie` read as furniture or shadow. The three plans all use `curl`.
- Merge balloons per cluster into one vertex-coloured mesh; individual balloon meshes are hundreds of draw calls.
- Transparent glass planes must not cast shadows, or they block moonlight through windows.
- Tint a neutralised fabric diffuse map, not the red velvet source; otherwise green/blue upholstery reads red/brown.
- Store the paint brush colour as an sRGB hex string; do not round-trip through a linear `THREE.Color` for the UI.
- A lofted tube needs an explicit `tangent` attribute (`geometry.computeTangents()`). Without it the shader derives tangents from UV derivatives, and the duplicated seam column shades as a hard vertical line down every limb whenever a normal map is bound.
- Paint stamps should draw a cached brush-tip sprite, not build a `createRadialGradient` per stamp. `ctx.clip()` is only needed when a stamp touches a tile edge.
- A `SkinnedMesh` needs `frustumCulled = false` and a hand-set bind-space `boundingSphere`, or the paint raycast early-outs once the pose changes.
- In a cap fan the centre vertex is index `base`, so the ring vertices start at `base + 1`. Indexing them from `base` folds the cap into the ring and leaves a dark notch at the crotch and toe tips.
- Pose heights live in `POSE_DEFS`; `poseHeight()` is the single source of truth. Do not re-hardcode the height table in `PlayerController` — a stale copy lets the player stand inside furniture after a proportion change.
- A click that goes down and up between two frames never produces a `leftDown` edge. Latch drags on `leftPressed` and detect the release with `!leftDown && dragMode !== 'none'`, or the latch sticks and painting stops working after a fast click.
- Hide the paint drips and the brush ring while the eyedropper re-renders, or a droplet under the cursor can be sampled instead of the wall.
- A `DirectionalLight`/`SpotLight` shadow camera keeps its old projection after you change `left/right/top/bottom/near/far`. Call `shadow.camera.updateProjectionMatrix()` after setting bounds, or the outdoor shadows are limited to the default 10 m box and the meadow looks unlit.
- The vale's water is a shader, not a `MeshStandardMaterial`: it needs a dark deep colour, a restrained fresnel/sky mix, and a shore band. A bright `uShallow` plus a strong broad specular reads as pale plastic, not water.
- Cherry canopy blobs must stay small (0.5–1.0 m) and numerous; a single large icosahedron close to the camera reads as a flat pink polygon. Use detail 2 for playable-tree blobs and detail 1 for cliff-top trees.
- The outdoor HUD needs its own dark gradients and text shadows. Cream text on sunlit grass is unreadable.
- Level switching is in-place: dispose the old level's merged meshes, lights, particles, materials and textures, then rebuild. `debug.level` must be a getter, not a captured object, or it points at the previous level after a switch.
