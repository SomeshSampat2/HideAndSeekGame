---
name: android-build-and-verify
description: Build, install and verify the Chroma Hide Android APK with Unity batch mode, adb, the Pixel 8 emulator, logcat and screenshots. Covers IL2CPP/ARM64, graphics API order, and common emulator failures.
---

# Android build and verification — Chroma Hide

## One-time prerequisites

- Unity **6000.6.3f1** with **Android Build Support**, SDK/NDK and OpenJDK modules installed under
  `/Applications/Unity/Hub/Editor/6000.6.3f1/PlaybackEngines/AndroidPlayer`.
- Android SDK at `~/Library/Android/sdk`; `adb` on PATH.
- A running arm64 emulator (Pixel 8, API 37) or a physical device.

Check:

```bash
"/Applications/Unity Hub.app/Contents/MacOS/Unity Hub" -- --headless editors -i
adb devices -l
```

## Build

```bash
UNITY="/Applications/Unity/Hub/Editor/6000.6.3f1/Unity.app/Contents/MacOS/Unity"
PROJECT="/Users/someshsampat/Documents/HideAndSeek/AndroidGame/ChromaHide"

"$UNITY" -batchmode -quit -projectPath "$PROJECT" \
  -executeMethod ChromaHide.EditorTools.ProjectSetup.BuildAndroid \
  -logFile /tmp/unity-android.log
```

`ProjectSetup.BuildAndroid` runs `SetupAll` first (URP, player settings, textures, Boot scene) then
builds `Builds/ChromaHide.apk`.

For a signed Play artifact, source `~/.chromahide-signing/release.env` and run
`ChromaHide.EditorTools.ProjectSetup.BuildAndroidBundle`; it writes `Builds/ChromaHide.aab`.

Key settings:

- Scripting backend **IL2CPP**, architecture **ARM64**. Unity 6 Mono does **not** support ARM64; a
  Mono build fails with `Target architecture not specified`.
- Min SDK 26, target SDK 37 (Android 17; compile SDK follows the target API level in this Unity version), landscape auto-rotation, Vulkan first then OpenGLES3.
- ASTC 6×6 textures, 1024 shadow map, 0.85 render scale, 60 fps target.
- `androidIsGame`, fullscreen, render outside safe area (the UI applies `Screen.safeArea` itself).

## Install and launch

```bash
adb install -r "$PROJECT/Builds/ChromaHide.apk"
adb shell am force-stop com.innovatelabs.chromahide
adb logcat -c
adb shell am start -n com.innovatelabs.chromahide/com.unity3d.player.UnityPlayerGameActivity
adb logcat -d -s Unity | tail -40
adb exec-out screencap -p > /tmp/android-menu.png
```

Unity 6 uses `UnityPlayerGameActivity` (GameActivity), not `UnityPlayerActivity`.

## Common emulator issues

- **"Your device does not match the hardware requirements"** — usually the graphics API. Tap
  CONTINUE; if the next screen says **"Unable to initialize the Unity Engine Graphics API"**, set
  Vulkan first in `PlayerSettings.SetGraphicsAPIs` and rebuild.
- **`ClassNotFoundException: com.google.android.play.core.assetpacks.AssetPackManager`** — harmless;
  Play Asset Delivery isn't installed.
- **Black screen / instant exit** — check `adb logcat -s Unity` for shader or EGL errors. Verify the
  boot scene is in Build Settings and `GameBootstrap` is present.
- **Hangs before `[ChromaHide] UI built` with the Unity main thread at 100% system CPU** — the
  emulator's Vulkan/ranchu state is broken (seen on a days-old instance). Kill the qemu process and
  start the AVD fresh with the documented flags; the game then boots normally. Also expect this on
  emulators started without `-feature Vulkan`.
- **`UnityFoldingFeaturesWrapper.init() should be called only once` crash right after install** — a
  GameActivity launch race: the first launch after `adb install` can be re-fired by SystemUI/the
  installer while the original activity is still booting, and the second activity instance in the
  same process trips Unity's folding-init guard. `adb shell am force-stop` and relaunch a few
  seconds later; subsequent launches are unaffected. Emulator/installer quirk, not a game bug.
- **Input automation at software-render frame rates** — the emulator runs the game at a few fps, so
  `input tap` needs a long-press form (`input swipe x y x y 700`) and multi-second waits. Sustained
  joystick drags arrive as a burst within one or two game frames, so joystick movement cannot be
  verified this way; use the pointer-location overlay (`settings put system pointer_location 1`) to
  confirm touch routing instead. Coordinates are the logical rotated display space.
- **First launch is slow on SwiftShader** — texture decode and shader compilation can take over a
  minute before the menu appears. Wait for `[ChromaHide] setup complete` in logcat.
- **Touch not working** — the UI must not cover the look area with a raycast target; only buttons and
  modal overlays should block. `TouchInput` ignores touches over uGUI.
- **Too-large APK** — the total build size includes symbols; check the APK itself (`ls -lh`). Disable
  `stripUnusedVariants` only while iterating; proxy materials in `Resources/Shaders` keep the needed
  URP variants.

## Verification checklist

1. APK installs and launches in landscape.
2. Menu renders: title, role buttons, map card, play/how-to/settings.
3. Start a hider round: joystick moves, right drag looks, timer counts down.
4. PAINT STUDIO opens; color wheel, brush sizes, eyedropper and DONE work; the body paints.
5. Pose wheel changes the silhouette; crouch toggles.
6. Hunt: the Curator enters, patrols, notices, chases, fires; results card appears.
7. Hunter role: three hiders auto-paint, rifle fires, hit registers, results show found count.
8. No `NullReferenceException` or missing-shader errors in logcat.
