---
name: unity-mobile-game-dev
description: Build and debug real-time games in this Unity 6 project. Covers URP setup, procedural mesh winding, runtime material/shader stripping, mobile performance, the character rig, paint atlas uploads, and build verification.
---

# Unity 6 / URP mobile development — Chroma Hide

Use this skill whenever you touch rendering, scene construction, characters, painting, AI or the
Android build.

## Official Unity workflow skills

This project also carries a curated copy of Unity's workflow skills. Use them with this file, not
instead of it: this file wins for Chroma Hide-specific architecture and constraints.

- Editor/project automation: `unity-cli`, `unity-pipeline`, `unity-package-management`,
  `generate-editor-search-query`, `project-auditor-fixes`.
- Gameplay and polish: `craft-game-floors`, `create-ui`, `fix-3d-physics-collisions`,
  `initialize-ai-navigation`.
- Rendering, audio and performance: `urp-postprocessing`,
  `validate-urp-render-graph-renderer-feature`, `shader-graph-create-custom-node`,
  `optimize-text-mesh-pro`, `optimize-audio`, `route-audio-to-mixer-groups`.
- Future live, multiplayer and mobile services: `build-multiplayer-game`, `build-live-game`,
  `setup-vivox-voice-chat`, `instrument-game-telemetry`, `localize-unity-project`,
  `implement-in-app-purchases`, `levelplay-unity-integration`, `manage-cloud-build`.

Do not install packages, deploy cloud resources, add monetization, add multiplayer, or run other
editor-mutating workflows merely because a skill exists; use those skills only when the user asks
for that kind of work.

## Stack

| Piece | Version / choice |
| --- | --- |
| Unity | 6000.6.3f1 (Unity 6.3) |
| Render pipeline | URP 17.6, Forward, HDR, ACES |
| UI | uGUI 2.6 (runtime-built), Lato + Cinzel fonts |
| Input | Legacy Input Manager (touch + mouse/keyboard) |
| Android | IL2CPP, ARM64, min SDK 26, target 34, ASTC 6×6 |
| Desktop | macOS player for fast iteration + `-autocapture` |

Do not add a physics engine. Movement is a kinematic capsule against AABB colliders, same as the
Three.js original. Raycasts use Unity Physics against merged static MeshColliders and baked skinned
meshes for characters.

## Scale and budgets

- 1 unit = 1 m. Eye height 1.7 m, hider 1.52 m, door 2.6 m, ballroom 7.5 m.
- Target 60 fps on the Pixel 8 emulator and mid-range Android.
- Draw calls < 90; triangles < 150k; shadow-casting lights 1–2; realtime lights < 10.
- Texture memory < 120 MB; paint atlas 1024² (player) and 512² (hiders).

## Winding: the bug that costs hours

Unity front faces are the ones where `Cross(b - a, c - a)` points **along** the outward normal. The
default cube confirms this. Every procedural primitive must follow it:

- `MeshBuilder.AddQuadN` swaps the quad when `Dot(Cross(b-a, c-a), normal) < 0`.
- `BodyMesh.AddTriangle` swaps when the dot is `< 0`.
- Cylinder sides are `(a,b,c)` and `(b,d,c)`; sphere quads `(a,b,c)` and `(a,c,d)`; cone sides
  `(base+i, tip, base+i+1)`; caps are ordered so the cross matches the cap normal.
- If the world looks dark, every surface is the inside of the far wall: you are inside-out.
- If the character is dark/chrome while an Unlit material is white, check `Mesh.RecalculateNormals`
  and the winding before blaming lighting.

## URP setup that survives a player build

- `ProjectSetup.SetupPipeline` creates `UniversalRendererData` + `UniversalRenderPipelineAsset`,
  assigns `GraphicsSettings.defaultRenderPipeline` and every `QualitySettings.renderPipeline`.
- Runtime materials are created with `new Material(shader)`. URP shaders referenced only by runtime
  materials are stripped. Keep proxy materials in `Assets/Resources/Shaders` (`Lit.mat`,
  `LitTransparent.mat`, `Unlit.mat`, `UnlitTransparent.mat`, `Vertex.mat`) and use `Shaders.Lit`,
  `Shaders.Unlit`, `Shaders.Vertex`. The proxies also keep normal-map and metallic-gloss variants.
- Set `m_URPShaderStrippingSetting.m_StripUnusedVariants = 0` and `m_StripUnusedVariants = 0` in
  `Assets/UniversalRenderPipelineGlobalSettings.asset` while iterating.
- Character materials use the custom `ChromaHide/CharacterPaint` shader (matte, fixed key light,
  no shadows/reflections). URP Lit made the white hider look like polished brass because it reflected
  the dark room. Do not switch it back to Lit.

## Renderer / lighting conventions

- URP uses Forward+. `Light.shadowCustomResolution` is ignored; key spots use the high
  `UniversalAdditionalLightData` shadow tier and room shadow spots use the medium tier.
- Mansion lighting: soft-shadow moon, warm fill at low intensity, chandelier key spot, room shadow
  spots, and ceiling/chandelier fill as downward spots rather than points close to the ceiling.
  Ballroom fill and fire lights remain points. The holding room uses a downward spot plus a faint
  low fill so its ceiling does not blow out.
- Toymaker lighting: shadowless daylight, warm fill, one key pendant spot and warm point accents.
  Ceiling materials use a darker warm grey than the wall plaster.
- Quality budget: Low disables shadows, SSAO and bloom; Balanced keeps moon/key spot shadows,
  medium SSAO and low-cost bloom; High enables all room shadow spots, high-quality bloom and grain.
- `RenderSettings` trilight ambient and exponential-squared fog are configured per map. Post volume:
  Bloom, ACES Tonemapping, Vignette, FilmGrain, ColorAdjustments, WhiteBalance, LiftGammaGain and
  SplitToning. SSAO uses medium samples/blur/normals with downsample enabled.
- Dust uses a ParticleSystem with a soft circle texture and `renderer.maxParticleSize = 0.035`.

## Character rig

- `BodyMesh` lofts tubes through rings (torso, arms, legs, feet) and one UV sphere head; ~1k verts,
  2 bone weights, 4×4 atlas tiles. Bones: hips→spine→chest→head, shoulders→elbows, hips→knees→ankles.
- Bindposes: `bone.worldToLocalMatrix * bodyGo.localToWorldMatrix`, computed after the hierarchy is
  built and bodyRoot is at its bind pose. `SkinnedMeshRenderer.quality = Bone2`.
- Poses are joint Euler targets in radians (Stand, Crouch, Curl, Lie, Sit, Aim) damped at 12/s.
  Pose height changes collision height; `PlayerController.SetPose` refuses to stand under furniture.
- Character shadow: a soft blob quad at y=0.012, scaled by pose. Do not rely on real-time shadows for
  grounding.

## Paint system

- 1024² `Color32[]` atlas, 4×4 tiles, 14 px padding. `BodyAtlas.TileUV` maps each part into its tile.
- Brush stamps write the colour array and a half-res smoothness/metallic pair. Upload at most every
  100 ms (`PaintSystem.Update`), and only when settled.
- `BakedBody` bakes the SkinnedMeshRenderer once on entering the studio and raycasts triangles
  analytically (Möller–Trumbore) to get UV + part. Re-bake after a pose change.
- Eyedropper: `WaitForEndOfFrame` + `Texture2D.ReadPixels` 5×5, fallback to a world raycast colour.
  The eyedropper is a tap, not a drag.
- CharacterPaint shader samples only the paint atlas; roughness/metalness are stored but currently
  not shaded. Keep the paint colour authoritative for camouflage.

## Mobile input and UI

- `TouchInput` owns a floating left joystick (bottom-left 44% × 62%), a right-side look drag, a
  primary pointer for the studio, and pinch. It ignores touches over uGUI
  (`EventSystem.IsPointerOverGameObject(fingerId)`).
- Buttons are runtime uGUI with `ButtonSprite` (10 px radius, 3 px border). Do not fill buttons with
  gold: the dynamic font atlas renders an opaque quad behind text, visible on light fills. Use dark
  fills, gold borders and gold/cream text.
- Reference resolution 1920×1080, match 0.5, `SafeAreaFitter` on the content root.
- The studio panels must set `raycastTarget = true`; HUD/decoration must not block the look area.

## Build and verify

```bash
UNITY="/Applications/Unity/Hub/Editor/6000.6.3f1/Unity.app/Contents/MacOS/Unity"
"$UNITY" -batchmode -quit -projectPath "$PWD/ChromaHide" \
  -executeMethod ChromaHide.EditorTools.ProjectSetup.BuildAndroid -logFile /tmp/android.log
```

- Android targets min SDK 26 and target/compile SDK 37. For a signed Play bundle, source `~/.chromahide-signing/release.env` and use `ProjectSetup.BuildAndroidBundle`.
- Check `/tmp/android.log` for `error CS`, `BuildFailed`, `Target architecture not specified`.
- Mono does **not** support ARM64 in Unity 6; Android must be IL2CPP.
- Install with `adb install -r ChromaHide/Builds/ChromaHide.apk`; launch
  `com.innovatelabs.chromahide/com.unity3d.player.UnityPlayerGameActivity`; `adb logcat -s Unity`.
- The desktop player accepts `-autocapture` and writes `/tmp/chroma-shots/*.png`.
- Before claiming done: build desktop, run the capture harness, inspect menu/prep/paint/hunt/results,
  build the APK, install and screenshot on the emulator.
