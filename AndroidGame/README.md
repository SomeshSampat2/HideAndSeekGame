# Chroma Hide — Android (Unity)

A paint-and-hide stealth game for Android, built in Unity 6 with a fully procedural
mansion, character rig, paint studio and AI. Playable solo against the AI Curator, or online
with 2-5 friends (one hunter, up to four hiders) through Unity Multiplayer Services rooms.
This is the Unity port of the Three.js demo in `../ThreeJS game`.

You are a blank white figure in a hostile little world. Sample the room with the eyedropper, paint
your body to match the wall, fold yourself into a silhouette that does not belong, and hold still
while the seeker searches with a lantern and a rifle. Or turn the hunt around: play the seeker,
find three painted hiders, and clear the map with a six-round rifle.

The Android game currently includes two procedural environments: the candlelit Grand Mansion,
a twelve-room house with a service wing, and the cluttered Toymaker's Workshop, an attic hall
with four annex wings. Both are sized for real hiding: long sight lines are rare, and every room
has furniture worth climbing on.

![The Grand Mansion](Docs/menu.png)

## A look at the house

| | |
| --- | --- |
| ![The Grand Ballroom](Docs/ballroom.png) | ![The Green Hall](Docs/hallway.png) |
| ![The Library](Docs/library.png) | ![The Dining Room](Docs/dining.png) |
| ![The Blue Parlor](Docs/parlor.png) | ![The Entrance Hall](Docs/foyer.png) |

![The paint studio](Docs/paint-studio.png)
![Hunter aim](Docs/hunter.png)

## Project

- Unity **6000.6.3f1** (Unity 6.3), Universal Render Pipeline **17.6**, uGUI.
- Target: **Android, ARM64, IL2CPP, min SDK 26, target SDK 37 (Android 17), compile SDK 37**, landscape.
- One scene: `Assets/ChromaHide/Scenes/Boot.unity`, containing a single `GameBootstrap` object.
  Everything else (world, characters, UI, audio, lights) is generated at runtime.
- The Unity project lives in `AndroidGame/ChromaHide`; skills, research and this README live in
  `AndroidGame`.

## Build

```bash
# Unity editor path (adjust if needed)
UNITY="/Applications/Unity/Hub/Editor/6000.6.3f1/Unity.app/Contents/MacOS/Unity"

# One-time project setup: URP assets, player settings, generated textures, Boot scene
"$UNITY" -batchmode -quit -projectPath "$PWD/ChromaHide" \
  -executeMethod ChromaHide.EditorTools.ProjectSetup.SetupAll -logFile /tmp/setup.log

# Android APK (IL2CPP, ARM64)
"$UNITY" -batchmode -quit -projectPath "$PWD/ChromaHide" \
  -executeMethod ChromaHide.EditorTools.ProjectSetup.BuildAndroid -logFile /tmp/android.log

# Desktop smoke build (fast iteration)
"$UNITY" -batchmode -quit -projectPath "$PWD/ChromaHide" \
  -executeMethod ChromaHide.EditorTools.ProjectSetup.BuildDesktop -logFile /tmp/desktop.log
```

Install and launch on a connected device/emulator:

```bash
adb install -r ChromaHide/Builds/ChromaHide.apk
adb shell am start -n com.innovatelabs.chromahide/com.unity3d.player.UnityPlayerGameActivity
adb logcat -s Unity
```

The default Pixel 8 emulator only exposes GLES 3.0 and Unity 6.3 cannot initialise on it.
Start it with SwiftShader and Vulkan instead:

```bash
~/Library/Android/sdk/emulator/emulator -avd Pixel_8 -gpu swiftshader_indirect \
  -no-snapshot -no-audio -no-boot-anim -feature Vulkan -no-window
```

That reports GLES 3.1 / Vulkan 1.3 and runs the player. A physical device with Vulkan works too.

The APK is written to `ChromaHide/Builds/ChromaHide.apk`.

## Release to Google Play

The upload signing key and its environment file live outside the repository in
`~/.chromahide-signing/`; never commit the keystore or passwords. Load the signing environment and
build the signed Play artifact:

```bash
source ~/.chromahide-signing/release.env
"$UNITY" -batchmode -quit -projectPath "$PWD/ChromaHide" \
  -executeMethod ChromaHide.EditorTools.ProjectSetup.BuildAndroidBundle -logFile /tmp/android-aab.log
```

This writes `ChromaHide/Builds/ChromaHide.aab`; upload the matching `Builds/*.symbols.zip` as native
debug symbols. The first Play Console upload enrols the app in Play App Signing and this key is the
upload key: back it up securely. Increase `Android.bundleVersionCode` in `ProjectSetup.SetupPlayer`
before every upload. Store listing text and graphics live in `StoreListing/` (`listing.md`,
`data-safety.md`, `privacy-policy.md`, `icon-512.png`, `feature-graphic-1024x500.png`); launcher
icons regenerate with `python3 StoreListing/tools/make_icons.py`. The privacy policy itself is
`docs/privacy-policy.html` at the repository root, served by GitHub Pages; `privacy-policy.md` holds
its URL. Select the Game category in Play Console.

## Controls

### Touch (Android)

| Input | Action |
| --- | --- |
| Left thumb (floating joystick) | Move |
| Right thumb drag | Look |
| CROUCH / STAND button | Toggle crouch |
| Push against a wall or furniture + move up | Climb it (both roles) |
| LET GO button | Drop off a climb |
| POSE button | Open the pose wheel during preparation or the hunt |
| WATCH button (hider, during the hunt) | Follow the hunter's view (online also the other hiders'); arrows switch whose view, BACK TO ME returns |
| PAINT STUDIO button | Open the paint studio (hider, prep and hunt) |
| Drag the body / drag the room | Paint / orbit in the studio |
| Pinch | Zoom the paint camera |
| EYEDROPPER, then tap the room | Sample the lit surface colour |
| FIRE / AIM / RELOAD | Hunter controls |
| II button | Pause |

### Keyboard / mouse (desktop smoke build)

`WASD` move · mouse look · `Ctrl` crouch · `F` paint studio · `R` pose wheel · `E` eyedropper ·
push into a surface and keep moving to climb, `Space` lets go · `[` `]` brush size · `Esc` pause/close · `V` watch (hider, hunt) · `Left`/`Right` switch whose view.
## The loop

- **Hider** — 90 s preparation, 210 s hunt. Explore, sample a surface, paint the body, choose a pose,
  and survive the Curator. The paint studio stays open when the hunt begins, so a late brush stroke is
  a real risk: the world keeps moving while you paint. The HUD **BLEND** gauge estimates how well the
  paint matches the surface behind you from your own camera; the Curator judges you from his eyes.
  Once the hunt starts, WATCH lets you follow the hunter's over-the-shoulder view (and, online,
  the other hiders' views) so waiting is never dull. Your body stays where it is, and a warning
  flashes if the hunter gets close. Hiders who are caught online spectate automatically.
- **Hunter** — 90 s preparation, 210 s hunt. During preparation the hunter waits in a sealed
  holding room away from the arena and cannot see the hiders at all; the doors open when the clock
  ends and the hunter enters at the arena entrance. Three hiders scatter through the active map,
  sample nearby surfaces, paint themselves, and curl up. Find all three with six rounds.
- **Climbing** — both roles can climb any wall or piece of furniture: push into it and keep moving
  upward. Climbing is fully kinematic, works on every static surface, and ends with a mantle onto
  the top or a drop with LET GO. It keeps the selected walk/crouch/curl/lie/sit posture instead of
  switching to a separate climbing pose, and the pose wheel remains available while climbing.
  Painted hiders on a bookshelf are legal prey.

## Ads

Google AdMob serves one full-screen interstitial after every 2 multiplayer rounds or every 3 solo rounds,
at the results screen. The Google Mobile Ads Unity plugin (11.7.0) is installed from OpenUPM and runs the
UMP consent flow before initialising. The app ID and ad unit ID live in `AdConfig.cs` and default to
Google's public test IDs; replace them with the live AdMob IDs before release. `SetupAll` copies the app ID
into `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset` and stamps it into the plugin's
Android manifest; `Assets/Plugins/Android/mainTemplate.gradle` and `settingsTemplate.gradle` carry the
resolved Google Mobile Ads and UMP Gradle dependencies.

## Visual language

- Deep indigo/violet UI surfaces; amber is the primary action, emerald marks the hider, coral the
  hunter, magenta and sky carry the paint accents. The rooms themselves stay muted and dark —
  plaster, panelling, marble and candlelight — so colour belongs to the props: upholstery, rugs,
  books, toys and paintings carry the accents, the way a real house does.
- Luckiest Guy sets wordmarks and screen titles, Bebas Neue sets headings and numbers, Lato carries
  body copy.
- Buttons have no outline. They use a derived drop shadow and a soft top gloss for depth.

## Architecture

```
Assets/ChromaHide/Scripts/
  Ads/
    AdConfig.cs             AdMob app ID, interstitial ad unit ID and round cadence
    AdManager.cs            UMP consent, Google Mobile Ads init, interstitial preload and cadence
  Core/
    GameBootstrap.cs        entry point, creates GameManager
    GameManager.cs          round flow, state machine, camera, settings, debug API
    GameConfig.cs           constants and enums
    MathX.cs                damping, colour/Lab helpers, deterministic RNG
    TouchInput.cs           floating joystick, look drag, paint pointer, pinch
    AudioEngine.cs          procedural waltz, drone, footsteps, rifle, stingers
    Shaders.cs              build-safe shader lookup (URP proxies)
  World/
    LevelDefinition.cs        level metadata, catalog and the shared ILevelWorld contract
    Mansion.cs              twelve-room floor plan, walls, openings, props, lights, dust
    ToymakerWorkshop.cs     attic workshop plus four annex wings, toy zones, workbenches, lights
    HoldingRoom.cs          sealed hunter waiting room, built far outside the arena
    RoomCulling.cs          portal-style room visibility (only rooms past open archways draw)
    Props.cs                procedural furniture library
    MeshBuilder.cs          boxes, cylinders, spheres, cones, tori, lofts, shared transforms
    Builder.cs              material batches, per-room chunked meshes, AABB colliders
    WorldQuery.cs           physics raycasts, nav grid + A*
    MaterialLibrary.cs      PBR materials from Poly Haven CC0 + generated damask/marble/rugs
    TextureFactory.cs       CPU canvas: damask, checker marble, rugs, portraits, normals
  Player/
    BodyMesh.cs             procedural skinned body, lofted rings, atlas UVs, bone weights
    CharacterRig.cs         skeleton, SkinnedMeshRenderer, poses, animator, sample points
    PaintSystem.cs          1024² paint atlas, brush stamps, gloss map, throttled uploads
    BodyMotor.cs            shared kinematic walking/step-up/climbing motor for both roles
    PlayerController.cs     third-person camera, paint studio, eyedropper callback
    HunterController.cs     over-the-shoulder camera, rifle, reload, hit resolution
    Spectator.cs             follows another player through the camera rig they use (hunter shoulder / hider chase)
    SkinnedRaycaster.cs     baked-mesh raycasts for painting and shots
  AI/
    Seeker.cs               patrol/investigate/chase/aim/return, vision, lantern, rifle
    Hider.cs                hiding plans, auto-paint, tension, bolt, hit handling
    Camouflage.cs           paint-vs-background scoring in CIE Lab
  UI/
    UIRoot*.cs              runtime uGUI: menu, HUD, paint studio, pose wheel, pause, results
    UITheme.cs              palette, fonts, generated sprites, widgets
    ColorWheel.cs           HSV wheel
Assets/ChromaHide/Editor/
  ProjectSetup.cs           URP assets, player settings, textures, scene, APK build
  TextureImportRules.cs     normal-map and ASTC import rules
```

### Coordinate and winding conventions

1 unit = 1 metre, Y up, models face **+Z**. Unity front faces are the ones where
`Cross(b - a, c - a)` points **along** the outward normal (the default cube confirms this). The
procedural builders follow that rule; getting it wrong renders the world inside-out and makes every
surface look dark. This was the single most expensive bug in the port.

### Rendering

- URP Forward, HDR, ACES tonemapping, bloom, vignette and film grain on high quality.
- One directional moon with soft shadows, one chandelier spot, warm point lights, a warm fill
  directional and a small camera fill for character readability.
- Static world geometry is merged into one mesh per material per room chunk, with MeshColliders for
  raycasts. A portal-style culling pass draws only the camera's room and the rooms visible through
  open archways, so a typical view stays near a hundred draws even though the house is large.
  Characters are single skinned meshes (~1k vertices) with a dedicated matte paint shader.
- Reflection probe at the ballroom centre, baked once at startup.
- Android: ASTC 6×6 textures, render scale 0.85 (balanced), 1024 shadow map, 60 fps target.

## Verification

The desktop smoke build supports `-autocapture`, which writes screenshots to `/tmp/chroma-shots` and
exercises menu → prep → paint → hunt → caught → results → hunter prep → hunter shot. Logs include
`[ChromaHide]` markers for setup steps, AI state and hider paint colours.

The APK builds, installs and renders on the Pixel 8 API 37 arm64 emulator when the emulator is
started with SwiftShader/Vulkan using the command above. The menu, map switching and active gameplay
have been smoke-tested there; full fast-iteration capture remains easier in the desktop player.

## Known limitations

- No glow paint or character creator. Multiplayer is client-hosted (the host is a player), so a
  host leaving ends the room.
- Hider auto-paint samples the wall behind the spot, the wainscot and the floor; it does not perform
  a full visibility solve.
- The body is a stylised procedural mannequin; it is not a sculpted character.
- Mono/ARM64 is not supported by Unity 6, so Android builds use IL2CPP.

## Credits

- Poly Haven texture sets (CC0): dark wood, panelled wood, walnut, oak, herringbone parquet, marble,
  marble tiles, brown leather, metal plate.
- Lato and Cinzel (SIL Open Font License), Luckiest Guy (Apache License 2.0) and Bebas Neue
  (SIL Open Font License) from Google Fonts.
- Everything else is generated in code: damask, checker marble, rugs, portraits, normals, furniture,
  the character, both maps and the audio.
- Inspired by the paint-and-hide genre, especially MECCHA CHAMELEON by lemorion_1224.
