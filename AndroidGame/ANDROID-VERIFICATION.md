# Android verification status

## What was verified

| Step | Result |
| --- | --- |
| Unity 6 Android module installed | yes (SDK/NDK/OpenJDK under PlaybackEngines/AndroidPlayer) |
| Project setup (`SetupAll`) | yes |
| IL2CPP ARM64 APK build | yes — `ChromaHide/Builds/ChromaHide.apk` (~151 MiB) |
| `adb install -r` on the Pixel 8 API 37 arm64 emulator | yes — earlier pre-publishing debug APK, not the final 1.0.0/target-37 artifact |
| Activity launch (`com.unity3d.player.UnityPlayerGameActivity`) | yes, process starts for earlier pre-publishing debug APKs; the new 1.0.0/target-37 build launched once on the API 37 emulator before testing was stopped; not re-verified |
| Desktop macOS player | yes — menu → prep → paint → hunt → caught → results → hunter mode → aim → shot, screenshots in `Docs/` |
| Emulator with SwiftShader/Vulkan | yes for earlier pre-publishing debug APKs — `-gpu swiftshader_indirect -feature Vulkan` reports GLES 3.1 / Vulkan 1.3 and reaches the menu |
| Touch paint studio on the emulator | yes for earlier pre-publishing debug APKs — painted strokes on the torso, eyedropper sampled a wall colour, brush size/colour changed |
| Hunter controls on the emulator | yes for earlier pre-publishing debug APKs — crosshair visible, AIM toggles to AIMING, FIRE consumes a round, RELOAD present |
| AdMob interstitial on the emulator | yes — Google Mobile Ads 11.7.0 (play-services-ads 25.5.0) initialised after the UMP flow, the test interstitial preloaded, opened at the results break, closed back to the results screen and re-preloaded. Verified with a temporary 1-round cadence build; the shipping cadence is 2 multiplayer / 3 solo rounds |

## Publishing verification

| Check | Result |
| --- | --- |
| Application id | `com.innovatelabs.chromahide` in the generated Gradle project, APK and AAB |
| Version | versionName `1.2.0`, versionCode `120` |
| SDK levels | min SDK 26, target SDK 37, compile SDK 37 |
| Permissions | `INTERNET`, `ACCESS_NETWORK_STATE`, the Google Mobile Ads SDK permissions (`com.google.android.gms.permission.AD_ID`, `ACCESS_ADSERVICES_AD_ID`, `ACCESS_ADSERVICES_ATTRIBUTION`, `ACCESS_ADSERVICES_TOPICS`, `WAKE_LOCK`, `FOREGROUND_SERVICE`) and the app-private dynamic-receiver permission |
| AdMob manifest | `com.google.android.gms.ads.APPLICATION_ID` meta-data stamped from `AdConfig.AndroidAppId`; `mainTemplate.gradle` resolves play-services-ads 25.5.0 and user-messaging-platform 4.0.0 |
| Launcher icons | only the adaptive icon slots are populated from `Assets/ChromaHide/Icons`; Unity 6000.6.3 ignores obsolete round/legacy slots. The generated fallback `mipmap-mdpi/app_icon.png` is still Unity's default cube but is never used because minSdk is 26 and adaptive icons take over |
| Signed AAB | `Builds/ChromaHide.aab` signed with the Innovate Labs upload key, not the Android debug key |
| Symbols | `Builds/ChromaHide-1.2.0-v120-IL2CPP.symbols.zip` generated for Play native crash symbolication |
| Bundle validation | `bundletool validate` and `dump manifest` pass |
| 16 KB page alignment | every `arm64-v8a` native library has ELF LOAD alignment `0x4000` |
| Signing guard | `BuildAndroidBundle` exits before building when any `CHROMAHIDE_*` signing variable is missing |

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
adb shell am start -n com.innovatelabs.chromahide/com.unity3d.player.UnityPlayerGameActivity
adb logcat -s Unity | grep ChromaHide
adb exec-out screencap -p > android.png
```

Expected log markers: `[ChromaHide] UI built`, `materials built`, `mansion built`, `player rig built`,
`characters and AI built`, `audio built`, `setup complete`, `ads initialized`, `ads interstitial loaded`.

## What still needs a device pass

- Touch joystick/look feel on real hardware.
- Thermal/performance profiling for a full 210 s hunter round on a real GPU.
- Back key and pause behaviour on Android 17 with target SDK 37 (Back events were seen reaching the app, first/second-press semantics were not confirmed).
- Launcher icon appearance on real launchers.
- Forward+ rendering and the Low/Balanced/High quality tiers on target GPUs (lighting was only checked with desktop captures, the first-run default is Low below 4500 MB RAM).
- Installing the AAB through a Play internal-testing track.
