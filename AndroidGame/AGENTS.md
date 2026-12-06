# Chroma Hide — Unity / Android project guide

This is the Unity 6 port of the Three.js paint-and-hide demo. It targets Android (ARM64, IL2CPP)
and also builds a macOS player for fast iteration.

## Commands

```bash
UNITY="/Applications/Unity/Hub/Editor/6000.6.3f1/Unity.app/Contents/MacOS/Unity"
PROJECT="$PWD/ChromaHide"

# Project setup (URP, player settings, generated textures, Boot scene)
"$UNITY" -batchmode -quit -projectPath "$PROJECT" \
  -executeMethod ChromaHide.EditorTools.ProjectSetup.SetupAll -logFile /tmp/setup.log

# Desktop smoke build
"$UNITY" -batchmode -quit -projectPath "$PROJECT" \
  -executeMethod ChromaHide.EditorTools.ProjectSetup.BuildDesktop -logFile /tmp/desktop.log

# Android APK
"$UNITY" -batchmode -quit -projectPath "$PROJECT" \
  -executeMethod ChromaHide.EditorTools.ProjectSetup.BuildAndroid -logFile /tmp/android.log

# Run the desktop capture harness
open "$PROJECT/Builds/ChromaHide.app" --args -screen-width 1920 -screen-height 1080 \
  -screen-fullscreen 0 -logFile /tmp/chroma.log -autocapture

# Short WATCH capture: Curator view, roster cycling, exit, chase and caught
open "$PROJECT/Builds/ChromaHide.app" --args -screen-width 1920 -screen-height 1080 \
  -screen-fullscreen 0 -logFile /tmp/chroma-watch.log -autocapture -watchcapture -shotdir /tmp/chroma-watch-shots

# Emulator that can actually render Unity 6.3 (GLES 3.1 + Vulkan through SwiftShader)
~/Library/Android/sdk/emulator/emulator -avd Pixel_8 -gpu swiftshader_indirect \
  -no-snapshot -no-audio -no-boot-anim -feature Vulkan -no-window
```

The default Pixel 8 emulator (`-gpu host`) reports GLES 3.0 and Unity 6.3 cannot initialise.
`swiftshader_indirect -feature Vulkan` reports GLES 3.1 / Vulkan 1.3 and runs the player.
The screenshot harness writes to `/tmp/chroma-shots`; audio samples to `/tmp/chroma-audio`.

## Rules

- **1 unit = 1 metre**, Y up, models face +Z. Unity front faces have
  `Cross(b-a, c-a)` along the outward normal. Check every new procedural primitive against the
  default cube if lighting looks wrong.
- Do not add art assets without a CC0/OFL-compatible licence and a CREDITS entry.
- Do not add attribution lines to commits, files, UI, or store metadata.
- Static world geometry goes through `Builder` (one merged mesh per material). Dynamic/animated
  objects stay separate.
- Large furniture should use `MeshBuilder.RoundedBox` through the `Props.RBox`/`SoftBox` helpers; keep wood at one smooth step and upholstery at two so bevels stay cheap on Android. Do not round tiny decorative pieces where the extra triangles are invisible.
- URP pipeline and renderer-feature changes belong in `ProjectSetup.SetupPipeline()` because `SetupAll()` rewrites those assets. This Unity build exposes the legacy SSAO renderer feature, not the modern SSAO volume override; configure its serialized `m_Settings` there.
- Runtime-created URP materials need proxy material assets in `Assets/Resources/Shaders` and the
  `Shaders` helper, or the shaders are stripped from the player build.
- Character materials use `ChromaHide/CharacterPaint`, not URP Lit: the paint colour must read as
  painted, without room reflections or shadow stripes.
- Custom opaque shaders must include `DepthOnly` and `DepthNormalsOnly` passes. The SSAO renderer
  uses depth-normals; without those passes, background edges are imprinted through the character.
  Keep SSAO `AfterOpaque` off so it remains a lighting input for URP materials instead of a
  screen-space darkening pass over the flat character paint shader.
- Keep the paint atlas upload throttled (`PaintSystem.Update`), and never call `Texture2D.Apply` every
  frame while stroking.
- The seeker must never accumulate suspicion only on the 6 Hz camouflage tick; accumulate every frame
  from the last perception result.
- Android builds are IL2CPP/ARM64. Mono does not support ARM64 in Unity 6.
- Player visual scale, collision radius, and scaled collision height are centralized in `GameConfig`;
  do not reintroduce hardcoded player radii in movement or pose headroom checks.
- `MeshBuilder` UV scales are **metres per texture tile** (the Three.js convention), not repeats
  per metre. Floor checker is 6.4 m per 8×8 tile, damask is 1.35 m per motif, wood 2.2 m.
- The paint atlas is bottom-up: tile row 0 occupies the bottom quarter of the texture, and
  `Texture2D.SetPixels32` / the CPU stamp buffers / `BodyAtlas.TileUV` must all agree. The baked
  hit body must be refreshed while the paint studio is open; a pose bake is not a static snapshot.
- `TouchInput` must clear latched finger ids when `Input.touchCount` reaches zero; a finger that
  lifts between frames never delivers `TouchPhase.Ended`, which leaves the paint pointer stuck
  after the first stroke.
- Movement for both roles is the shared kinematic `BodyMotor` (walk, step-up, climb, mantle);
  do not add Rigidbody-based movement. Climbing reads blocker info from `Builder` collision,
  so new climbable geometry must register colliders through `Builder.AddCollider`.
- Static geometry is chunked per room (`Builder.Chunk`) and drawn through `RoomCulling` portal
  visibility; when adding a room, wire its archway links into the culling link list or it will
  pop. Colliders stay active regardless of visibility — do not cull by deactivating GameObjects.
- `Builder.ReportOverlaps` runs in development builds and logs `[ChromaHide] overlap` warnings;
  run a capture after moving furniture and keep the report clean. Wall decor additionally
  reserves wall patches (`Mansion.Reserve`) so mouldings and pilasters are cut around it.
- The hunter waits in `HoldingRoom` (far outside the arena) during preparation in every mode;
  remote hider visuals are hidden from hunter clients during networked prep as a second layer.
- UI canvases are screen-space overlay; only panels and buttons may be raycast targets, or touch
  painting and look drags are swallowed. Sliders are an exception: their transparent hit zone, track,
  fill and handle must remain touchable.
- Spectating (`Spectator`) rebuilds another player's own camera: `FollowHunter` mirrors
  `HunterController.UpdateCamera` and `FollowHider` mirrors `PlayerController.UpdateCamera`. If you
  change either controller's camera, mirror it there. A watching hider's body stays standing in the
  world through `PlayerController.Suspended` (input ignored, camera left to the spectator); never
  freeze it by skipping `PlayerController.Update`.
- UI theme lives in `UITheme`: deep navy/teal surfaces, cyan primary actions, emerald for the hider,
  coral for the hunter, magenta/violet paint accents. Menus use Luckiest Guy for wordmarks and Bebas
  Neue for headings and numbers; body copy stays Lato. Buttons have no border — they use a derived
  drop shadow and a top gloss instead. Paint-studio controls are the deliberate exception: they use
  the flatter `UITheme.NewFlatButton` treatment.

## Current scope

Two selectable maps (the Grand Mansion and Toymaker's Workshop), two roles, full round loop,
paint studio, pose wheel, seeker AI, three auto-painting hiders, procedural audio, mobile UI,
settings and results. Map selection is menu-driven and reloads the generated scene with the chosen
level id. Shared level data goes through `ILevelWorld`/`LevelCatalog`; do not hardcode spawns,
waypoints, hider plans, footstep surfaces or zone labels in `GameManager`. See `README.md` for details.

The paint studio is available to the hider in both preparation and hunt: the studio does not close
when the doors open, and the hunt clock keeps running while the player paints. Poses are also available
in both phases and while climbing; climbing must reuse the selected posture and locomotion blend rather
than a dedicated climbing pose. Hiders can WATCH during the hunt (the Curator in solo; the hunter
and other hiders online), and caught online hiders spectate automatically.

## Verification checklist

1. `SetupAll` completes and `Assets/ChromaHide/Scenes/Boot.unity` is in Build Settings.
2. Desktop build starts, logs `[ChromaHide] setup complete`, and reaches the menu.
3. `-autocapture` produces menu, prep, paint, hunt and results screenshots without exceptions.
4. Android APK installs on the arm64 emulator and launches in landscape.
5. Touch joystick moves, right drag looks, paint studio opens, eyedropper samples, pose wheel works.
6. Paint studio: a finger stroke paints on any body part (head, torso, arms, hands, legs, feet), and
   a second stroke after lifting the finger still paints. The studio opens in the hunt as well, and
   an open studio stays open when the hunt begins.
7. Hunter mode: three hiders auto-paint; the crosshair is visible; the rifle is held in both hands;
   a shot kills a hider; results show found count and accuracy.
8. Hider hunt: WATCH follows the Curator (solo) or the hunter and other hiders (online); BACK TO ME
   restores the own camera; caught hiders spectate; no exceptions in the log.
