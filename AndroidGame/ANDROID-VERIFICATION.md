# Android verification status

## What was verified

| Step | Result |
| --- | --- |
| Unity 6 Android module installed | yes (SDK/NDK/OpenJDK under PlaybackEngines/AndroidPlayer) |
| Project setup (`SetupAll`) | yes |
| IL2CPP ARM64 APK build | yes — `ChromaHide/Builds/ChromaHide.apk` (~63 MB) |
| `adb install -r` on the Pixel 8 API 37 arm64 emulator | yes |
| Activity launch (`com.unity3d.player.UnityPlayerGameActivity`) | yes, process starts |
| Desktop macOS player | yes — menu → prep → paint → hunt → caught → results → hunter mode → aim → shot, screenshots in `Docs/` |
| Emulator with SwiftShader/Vulkan | yes — `-gpu swiftshader_indirect -feature Vulkan` reports GLES 3.1 / Vulkan 1.3 and reaches the menu |
| Touch paint studio on the emulator | yes — painted strokes on the torso, eyedropper sampled a wall colour, brush size/colour changed |
| Hunter controls on the emulator | yes — crosshair visible, AIM toggles to AIMING, FIRE consumes a round, RELOAD present |

## Emulator note

The default Pixel 8 emulator (`-gpu host`) exposes GLES 3.0 only and Unity 6.3 reports
`Unable to initialize the Unity Engine Graphics API`. Starting the same AVD with SwiftShader and
the Vulkan feature gives a GLES 3.1 / Vulkan 1.3 context and the game runs:

```bash
~/Library/Android/sdk/emulator/emulator -avd Pixel_8 -gpu swiftshader_indirect \
  -no-snapshot -no-audio -no-boot-anim -feature Vulkan -no-window
```

SwiftShader is slow, so UI taps can take a second or two to register; the screenshots above were
captured with `adb shell input tap` / `input swipe`.

## Verify on a physical Android device

A phone with OpenGL ES 3.2 or Vulkan (any recent Snapdragon/Exynos/Tensor device) runs it:

```bash
adb install -r ChromaHide/Builds/ChromaHide.apk
adb logcat -c
adb shell am start -n com.chromahide.game/com.unity3d.player.UnityPlayerGameActivity
adb logcat -s Unity | grep ChromaHide
adb exec-out screencap -p > android.png
```

Expected log markers: `[ChromaHide] UI built`, `materials built`, `mansion built`, `player rig built`,
`characters and AI built`, `audio built`, `setup complete`.

## What still needs a device pass

- Touch joystick/look feel on real hardware.
- Thermal/performance profiling for a full 150 s hunter round on a real GPU.
