# Free assets, libraries and mobile techniques — research notes

Research done while porting Chroma Hide from Three.js to Unity 6 / Android. The goal was to make the
mobile version look and feel better than the browser demo without adding paid dependencies.

## What the project actually uses

| Resource | Licence | Used for |
| --- | --- | --- |
| **Poly Haven** texture sets | CC0 | dark wood, panelled wood, walnut, oak, herringbone parquet, marble, marble tiles, brown leather, metal plate |
| **Lato** (Regular/Bold/Black) | SIL OFL 1.1 | HUD, buttons, body copy |
| **Cinzel** | SIL OFL 1.1 | title, timer, room names, result cards |
| **Unity URP 17.6** | Unity package | rendering, bloom, ACES, vignette, grain |
| **Unity uGUI 2.6** | Unity package | runtime-built menu, HUD, paint studio, pose wheel, results |
| **Unity Physics** | Unity package | world raycasts and MeshColliders |
| **Procedural audio** | generated in code | waltz, drone, footsteps, rifle, stingers, heartbeat |

## Free assets worth adding next

| Source | Licence | Why |
| --- | --- | --- |
| **Kenney** (kenney.nl) — UI Audio, Input Prompts, UI Pack | CC0 | better clicks, swishes and input glyphs; drop-in PNG/OGG |
| **Quaternius** (quaternius.com) — Ultimate Modular Characters / Animated Women | CC0 | a sculpted hider/hunter to replace the procedural mannequin |
| **Mixamo** | free with Adobe account | idle, walk, crouch, aim, fire, death animations for a GLTF character |
| **Freesound** (CC0 filter) | CC0 | room tone, cloth rustle, distant house creaks, rifle tails |
| **Poly Haven HDRIs** | CC0 | a night interior HDRI for softer ambient reflections |
| **Google Fonts** (Cormorant, EB Garamond, Inter, Jost) | OFL | alternate display/body pairings |
| **Unity Asset Store free packs** | Standard Unity EULA | free VFX, particle textures, mobile shaders |
| **ambientCG** | CC0 | extra PBR sets (plaster, fabric, carpet) |

## Free libraries / packages worth evaluating

| Library | Cost | Why / caveat |
| --- | --- | --- |
| **PrimeTween** | free | allocation-free tweening for UI/menu transitions; good mobile fit |
| **DOTween** | free core | mature, more examples; small per-tween GC |
| **Unity Input System** | Unity package | better touch/gamepad abstraction; the project uses legacy Input for zero setup |
| **Unity Addressables** | Unity package | move the 50 MB of textures out of the APK into asset packs |
| **Unity Android Logcat** | Unity package | filtered device logs inside the editor |
| **Unity Adaptive Performance** | Unity package | thermal throttling on long sessions |
| **Cinemachine** | Unity package | camera rigs; the project uses hand-tuned spring arms for control |
| **Unity Profiler / Memory Profiler** | Unity package | draw calls, GC, texture memory |
| **RenderDoc / Arm Mobile Studio** | free | GPU capture on Android |

## Mobile rendering techniques applied

- **URP Forward** with HDR, ACES tonemapping, bloom, vignette and film grain. Bloom/grain are disabled
  on Low. SSAO is intentionally omitted on mobile; contact shadows and lighting do the work.
- **Render scale 0.85** on Balanced, 0.70 on Low, 1.0 on High. This is the single biggest fill-rate
  lever on a phone.
- **ASTC 6×6** textures, 1024 max, normal maps marked as normal maps, mipmaps on, aniso 4.
- **One merged mesh per material** (~30 draw calls), MeshColliders on the static batches.
- **Two shadow-casting lights max** (moon + chandelier spot), 1024 map on Balanced, 2048 on High.
- **CharacterPaint shader** is matte and shadow-free: the paint colour must be authoritative for
  camouflage, and URP Lit reflected the dark room and turned the white body into brass.
- **GPU skinning**, Bone2 weights, 1024² player paint atlas and 512² hider atlases.
- **Throttled texture uploads** (10 Hz max) while painting; the CPU paint buffer is the source of
  truth, so touch strokes stay smooth.
- **Runtime shader proxies** in `Resources/Shaders` plus `Shaders.Lit/Unlit/Vertex` so URP shaders
  survive player builds and variant stripping.
- **Safe area** handling for notches/gesture bars; 1920×1080 reference canvas.
- **Legacy Input** touch with a floating joystick, right-side look, pinch zoom and UI raycast
  filtering. No Input System package required.
- **IL2CPP + ARM64**, target SDK 34, min SDK 26. Mono does not support ARM64 in Unity 6.
- **Vulkan first, GLES3 second** on Android; the Pixel 8 emulator needs Vulkan.

## Android build lessons

- Unity 6's GameActivity is `com.unity3d.player.UnityPlayerGameActivity`.
- A "device does not match hardware requirements" dialog followed by "Unable to initialize the Unity
  Engine Graphics API" means the graphics API order is wrong for the device/emulator. Put Vulkan
  first.
- `ClassNotFoundException: AssetPackManager` is harmless.
- The total build size includes symbols; the APK itself was ~63 MB for this project.
- Use `adb logcat -s Unity` for `[ChromaHide]` setup markers and exceptions.

## What would make the next version better

1. A sculpted GLTF character (Quaternius/Mixamo) with the same paint atlas UV layout.
2. Addressables for textures and audio, plus an install-time asset pack.
3. PrimeTween for menu/HUD transitions and a proper title sequence.
4. Kenney UI audio and Freesound room tone layered under the procedural score.
5. Further maps built on the shared `ILevelWorld` contract now used by the Grand Mansion and Toymaker’s Workshop.
6. Wall-sticking and the full pose wheel.
7. Multiplayer with server-authoritative hit validation.
