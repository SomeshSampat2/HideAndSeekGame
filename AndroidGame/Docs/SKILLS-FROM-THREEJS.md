# Skills carried over from the Three.js project

The original Three.js project guidance was read in full and adapted for Unity rather than copied
verbatim, because the engine, asset pipeline and input model are different. The mapping:

| Three.js skill | Unity replacement | What was carried over |
| --- | --- | --- |
| `threejs-game-dev` | `unity-mobile-game-dev` | scale/budgets, renderer conventions, material/color management, geometry merging, character controller, canvas painting, performance verification |
| `game-feel` | `chroma-hide-unity` | tension curve, movement/camera tuning, detection fairness, audio layers, UI feedback rules, polish checklist |
| `procedural-art` | `procedural-art-unity` | Poly Haven CC0 sets, generated damask/marble/rug/portrait textures, furniture proportions, character loft/atlas rules, lighting/composition |

New, Unity/Android-specific:

| Skill | Why |
| --- | --- |
| `android-build-and-verify` | IL2CPP/ARM64, GameActivity, adb/logcat, emulator graphics API failures |

Key differences that were **not** carried over as-is:

- Three.js uses counter-clockwise front faces; Unity uses the opposite. Every procedural primitive
  had to be rewound. This is documented in `unity-mobile-game-dev`.
- Three.js `MeshPhysicalMaterial` clearcoat/sheen has no direct URP Lit equivalent; the character uses
  a dedicated matte paint shader.
- Three.js `CanvasTexture` painting maps 1:1; Unity uses a CPU `Color32[]` buffer and throttled
  `Texture2D.Apply`.
- Pointer lock / mouse look became a floating joystick + right-side drag with pinch zoom.
- `three-mesh-bvh` became Unity MeshColliders for the static world and a baked-mesh triangle raycaster
  for characters.
