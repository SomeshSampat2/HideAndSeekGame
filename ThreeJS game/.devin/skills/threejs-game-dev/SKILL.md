---
name: threejs-game-dev
description: Build and debug real-time games with Three.js in this project. Covers the pinned stack, renderer and post-processing setup, PBR/lighting conventions, geometry merging, BVH raycasting, character controllers, canvas-texture painting, performance budgets, and headless verification.
---

# Three.js Game Development — Chroma Hide

Use this skill whenever you touch rendering, scene construction, controls, physics, painting, or performance in this project.

## Pinned stack

| Library | Version | Role |
| --- | --- | --- |
| `three` | 0.187.0 | Renderer, scene graph, PBR materials |
| `postprocessing` | 6.39.6 | SSAO, bloom, tone mapping, SMAA, vignette, grain |
| `three-mesh-bvh` | 0.9.18 | Fast raycasts for LOS, eyedropper, camera collision |
| `simplex-noise` | 4.0.3 | Procedural texture and motion noise |
| `vite` | 6.4.1 | Dev server / build (Node 20.18 compatible) |
| `typescript` | 5.9.3 | Type checking |

Do not add a physics engine for this demo. The kinematic capsule + AABB collider approach is faster, deterministic, and easier to tune. If a future feature needs rigid-body stacking or ragdolls, evaluate `@dimforge/rapier3d-compat` first.

## Scale and budgets

- 1 unit = 1 meter. Eye height 1.6 m, hider 1.75 m, door 2.6 m, room height 4–8 m.
- Target 60 fps at 1080p on Apple Silicon. Hard budgets:
  - draw calls < 140
  - triangles < 600k
  - shadow-casting lights ≤ 2
  - real-time lights ≤ 8 total
  - texture memory < 250 MB
- Measure with `renderer.info.render` and expose it on `window.__game.debug`.

## Renderer setup that works

```ts
const renderer = new THREE.WebGLRenderer({
  canvas, antialias: false, powerPreference: 'high-performance', stencil: false,
});
renderer.setPixelRatio(Math.min(devicePixelRatio, 2) * qualityScale);
renderer.outputColorSpace = THREE.SRGBColorSpace;
renderer.toneMapping = THREE.ACESFilmicToneMapping;
renderer.toneMappingExposure = 1.0;
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.PCFSoftShadowMap;
```

- Post-processing owns tone mapping when the composer is active: disable renderer tone mapping and use `ToneMappingEffect`, or keep renderer tone mapping and skip the effect. Never both.
- Use SMAA instead of MSAA; MSAA does not work with the composer's render targets.
- Clamp pixel ratio. On Retina, 2× at 1440p is 4× the pixels; expose a quality scale setting.
- Call `renderer.setAnimationLoop` rather than a hand-rolled rAF; it handles XR and avoids duplicate loops.

## Post-processing order

```
RenderPass → SSAO → Bloom → ToneMapping → Vignette → Noise → SMAA
```

- SSAO needs a normal pass. In `postprocessing` 6.x, construct `SSAOEffect` with the camera and the normal texture from a `NormalPass`.
- Bloom is for emissive bulbs, candles, muzzle flashes. Keep `luminanceThreshold` high enough that pale walls do not glow.
- Add `NoiseEffect` at 0.02–0.035 opacity for film grain; it hides banding in dark interiors.
- Group effects into as few `EffectPass`es as possible; each pass is a fullscreen draw.
- Rebuild or resize the composer on window resize, including `composer.setSize` and `ssaoEffect` resolution.

## Materials and color management

- Albedo/emissive maps: `texture.colorSpace = THREE.SRGBColorSpace`.
- Normal, roughness, metalness, AO: leave `NoColorSpace` (linear).
- Set `anisotropy = min(8, renderer.capabilities.getMaxAnisotropy())` for floors and walls.
- Use `MeshStandardMaterial` for most surfaces; `MeshPhysicalMaterial` only where clearcoat/sheen/transmission earns its cost.
- Wood, marble, velvet, and brass all need an environment map to look real. Generate one with `RoomEnvironment` + `PMREMGenerator`, then tune `scene.environmentIntensity` (~0.25–0.5).
- Physically correct lights are the default. Point/spot intensities are in candela and need larger values than legacy projects (e.g. 30–120 for room lights).

## Geometry merging and BVH

The mansion is static. Merge by material at build time:

1. Build props with `BufferGeometry`, apply each object's world matrix to a clone.
2. Ensure every geometry has `position`, `normal`, `uv` (generate if missing).
3. Group by `material.uuid`, `mergeGeometries(list, false)`.
4. Add to scene, `computeBoundsTree()` from `three-mesh-bvh`, set `mesh.raycast = acceleratedRaycast`.

This takes the mansion from hundreds of draw calls to ~25 and makes raycasts fast enough for per-frame camouflage sampling.

Keep separate from the merged batches:
- anything animated (character, seeker, curtains with vertex sway, balloons if they bob)
- transparent/additive effects
- instanced meshes that need per-instance transforms

## Character controller

- Player is a vertical capsule: radius 0.28 m, height from pose (0.4–1.75 m).
- Colliders are 3D AABBs with `minY/maxY`, not just 2D footprints. This lets a prone player crawl under tables while standing players cannot.
- Move axis-by-axis and resolve the smallest penetration to get wall sliding for free.
- Step-up: if a horizontal move is blocked and the obstacle top is within 0.35 m, lift the capsule and retry.
- Use acceleration/deceleration (`damp`) rather than instant velocity. Rotate the mesh toward velocity with a damped angle.
- Fixed physics timestep (1/120 s accumulator) for stable collision; visuals interpolate.

## Camera feel

- Third-person spring arm: pivot at chest height, yaw/pitch from mouse, desired distance 3.2 m.
- Cast from pivot to desired camera position against the merged scene BVH; pull in on hit. Damp distance both ways (fast in, slower out).
- Pointer lock for gameplay. Release it in paint mode and menus. Re-request on the next click (browser gesture requirement).
- Sensitivity setting multiplies mouse delta. Invert-Y option is cheap to add.
- FOV 55–65 for gameplay. Narrow to 40 for the menu for a cinematic look.

## Canvas-texture painting

- Character uses one 2048² atlas, 4×4 grid of 512² tiles. Each body part's UVs are remapped into a tile with 3% padding.
- Raycast gives `intersection.uv` in atlas space. Convert to canvas pixels: `x = u * W`, `y = (1 - v) * H`.
- Stamp soft radial gradients along the stroke (spacing ≈ 0.25 × radius). Draw wrapped copies at ±tile width to cover the capsule UV seam.
- Keep roughness and metalness in separate 1024² canvases; write the same stamps with grayscale values.
- Upload throttling: set `texture.needsUpdate = true` at most every 80 ms while stroking, and once at stroke end. A 2048² RGBA upload every frame will stutter.
- Eyedropper: hide the character, render one frame, `gl.readPixels` at the cursor, restore. Sample a 3×3 or 5×5 block and average.
- Painting must be pose-independent because it lives in UV space. Do not tie paint coordinates to world position.

## Verification

- `npm run dev` then open the printed URL.
- `npm run typecheck` and `npm run build` before claiming done.
- Headless check with Playwright:
  ```bash
  npx playwright screenshot --viewport-size=1600,900 --wait-for-timeout=6000 http://localhost:5173/?debug=1 shot.png
  ```
- Expose `window.__game` with `{ state, startRound, setPhase, teleport, setQuality, screenshotMode }` so a test can drive the game without pixel-hunting the UI.
- Always inspect screenshots for: black screen, blown-out bloom, z-fighting, missing shadows, UI overflow, wrong color space.

## Common pitfalls in this codebase

- Do not use `renderer.outputColorSpace` and `ToneMappingEffect` together.
- `mergeGeometries` silently returns null when attribute sets differ. Normalize attributes first.
- Point-light shadows render 6 faces; avoid them. Use one spot light for the chandelier key.
- `CanvasTexture` needs `colorSpace = SRGBColorSpace` for albedo or everything looks washed out.
- Pointer lock cannot be requested from `keydown` in some browsers; request it from a click.
- Do not allocate vectors/colors inside the frame loop. Reuse module-level scratch objects.
- Dispose of geometries/textures when rebuilding the world, or the tab will leak GPU memory across retries.
- `three` 0.187 removed several deprecated addon paths; import from `three/addons/...`.

## Lessons from this build (do not repeat these)

- **Nav boundaries:** do not inset room rectangles when building the walk grid. A 0.05 m inset creates a dead cell band at shared boundaries, so the seeker routes around arches the long way. Use wall colliders for clearance instead.
- **Perception cadence:** if camouflage is evaluated at 6 Hz, accumulate suspicion every frame from the last exposure value. Incrementing only on evaluation frames with one frame's `dt` makes the AI ~6× too slow.
- **Balloons:** merge each cluster into one vertex-coloured mesh plus one `LineSegments`. Individual balloons + knots + strings are hundreds of draw calls.
- **Glass shadows:** set `castShadow = false` on window glass. Transparent glass still writes the shadow map and blocks moonlight.
- **Fabric tints:** the Poly Haven velvet diffuse is red. Neutralise/desaturate it before tinting green/blue/cream upholstery, or every velvet reads red-brown.
- **Paint colour space:** keep the brush colour as an sRGB hex string for the UI and canvas, and set `THREE.Color` with `setStyle(hex, THREE.SRGBColorSpace)` only for the brush ring. Round-tripping hex → linear → sRGB shifts the displayed colour.
- **Measured budget:** 146 visible meshes, 262k triangles, 60 fps at 1440×810 High. The merged static scene is ~30 draw calls; the rest is the character, Curator, balloons, dust, shafts, and the barrier.


## Granular quality settings

This project exposes a `GraphicsSettings` object (`quality`, `shadows`, `ssao`, `bloom`, `antialias`, `grain`, `atmosphere`, `renderScale`) rather than a single quality enum. `Renderer.applyGraphics` rebuilds the composer with only the enabled effects, and `Mansion.setShadowQuality` / `setAtmosphere` toggle scene-side features. Presets are low/medium/high; any individual change becomes `custom`.

When adding a new visual feature, add it to the settings object, the presets, both settings panels (menu and pause), and `Renderer.applyGraphics`. Do not hardcode an effect to a preset — low-end machines need to disable it independently.


## Low-poly build path

The mansion has a build-time `detailLevel` (`low`/`high`). In `Props.ts`, `setDetailLevel()` drives `lowDetail()` and `segCount()`; low mode uses one-segment rounded boxes, ~55% of cylinder/sphere/torus segments, no chandelier crystals, fewer decorative props, and a procedural book-spine texture instead of 3D books. The architecture, colliders, nav grid, materials, and gameplay are identical. Geometry detail changes save and reload the page; effect/quality changes apply live. Default the project to Balanced + Low poly, and keep High detail as the opt-in.
