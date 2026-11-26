---
name: procedural-art-unity
description: Build the mansion, furniture, textures, character and paint surfaces in Unity without an art pipeline. Covers Poly Haven CC0 PBR, generated damask/marble/rug/portrait textures, the lofted character mesh, atlas UVs, and the material library.
---

# Procedural art in Unity — Chroma Hide

The project ships with no modelled assets. Everything is primitives, generated textures and a small
set of CC0 PBR scans.

## Asset sources

- Poly Haven CC0 textures live in `Assets/Resources/Textures/<set>/` as `diff.jpg`, `nor.jpg`,
  `rough.jpg`, `ao.jpg`. Current sets: dark wood, dark panelled wood, American walnut, oak planks,
  herringbone parquet, marble, marble tiles, brown leather, metal plate.
- Google Fonts: Lato (static) and Cinzel (variable) under `Assets/Resources/Fonts`, OFL.
- Generated textures live in `Assets/Resources/Generated` and are produced by `TextureFactory`.
- Poly Haven is CC0; keep a CREDITS entry anyway.

## Generated textures that punch above their weight

`TextureFactory` is a CPU canvas (no `Texture2D` readback in the build):

- **Damask** 512²: dark ground, mirrored palmette motif stamped on a half-drop grid, weave noise.
  Three colourways: emerald, sapphire, burgundy. Use the weave normal on top.
- **Checker marble** 1024²: 8×8 tiles, fractal veins, 2 px grout, per-tile value variation.
- **Marble inlay** 512²: cream marble with a gold compass rose for the ballroom medallion.
- **Persian rug** 1024×512: border bands, rosettes, central medallion, lattice, wool noise. The rug is
  the best camouflage surface in the game; make it detailed.
- **Portraits** 256×320: dark umber ground, lit head/shoulders, craquelure, vignette; gold frame is
  geometry.
- **Normals from height**: weave and brushed-metal tangent-space normals.
- **Soft circle**, **shaft**, **rounded rect**, **left fade**, **vignette** for UI and particles.

Generated textures are imported as sRGB (albedo) or normal maps (weave/brushed) with ASTC 6×6. The
UI sprites are generated at runtime because they need crisp 9-slice borders.

## Architecture that sells scale

- Walls are layered: base wall, wainscot (0.8 m), chair rail (0.95 m), picture rail (2.65 m), crown
  (h − 0.1 m), baseboard. Each molding is a thin box 2–6 cm proud of the wall.
- Door/window openings get casing on both sides, a header, a sill for windows, and a marble threshold
  for arches/doors.
- Ceilings: ballroom coffered beams and gold rosettes; library beams.
- Floors: checker marble, parquet, oak, cream marble, with a 22 cm dark border strip and a ballroom
  medallion + inlay ring.
- Stairs: 12 steps, 18 cm rise, 30 cm run, carpet runner, brass rods, turned balusters, newel posts.

## Furniture builders

`Props.cs` is a library of functions taking `(Builder, MaterialLibrary, x, z, yaw, ...)`. Each pushes
a transform, adds primitives, pops, and registers an AABB collider. Keep real proportions:

- dining chair seat 0.46 m, back 0.95 m; long table 0.76 m top; sofa seat 0.42 m, back 0.85 m;
- bookshelf 2.7 m tall, 0.36 m deep, 5 shelves, 30 books per shelf on high detail;
- chandelier 1.2–1.8 m tall with 6–8 arms, candles, flames, crystals on high detail;
- grand piano 1.45 × 2.0 m with a curved tail, open lid, keyboard, bench;
- fireplace with marble surround, firebox, logs, emissive flame spheres.

Props are stamped into material batches, so the whole mansion is ~30 draw calls.

## Character construction

- One skinned body mesh (~1k vertices) lofted through rings: torso neck→crotch, arms shoulder→mitten,
  legs thigh→ankle, feet heel→toe, one UV sphere head.
- Rings are skinned analytically: torso blends hips→spine→chest by height; arms blend shoulder→elbow
  across the elbow band and chest at the top; legs blend hip→knee→ankle.
- One 1024² atlas, 4×4 tiles, one tile per continuous surface (`head`, `torso`, `armL/R`, `handL/R`,
  `legL/R`, `footL/R`). Duplicate the boundary ring when the tile changes so a quad never
  interpolates between tiles.
- Torso must stay wide up to the shoulder line (half-width ≈ shoulder x) so the arm rings are buried.
- Winding: front faces have `Cross(b-a, c-a)` along the outward normal. The body and every primitive
  follow that rule; `Mesh.RecalculateNormals` is a useful check (bad normals ≈ inside-out).
- Character material is `ChromaHide/CharacterPaint`, not URP Lit. The paint colour must read exactly;
  URP Lit reflected the dark room and made the white body look like brass.

## Paint texture

- Start near-white `#E6E2D8` with 2% noise so the body reads as matte suit.
- Soft radial stamps, 0.2–0.35 alpha, layered; hard edges look like decals.
- Roughness starts at 0.42, metalness 0. Paint writes both into a half-res gloss map.
- 1024² player atlas, 512² hiders. `BodyAtlas.TileUV` scales the brush by `pxPerM`.
- Eyedropper samples the rendered pixel (5×5) and falls back to the material base colour.

## Composition rules

- Every room needs one hero object (chandelier, grand piano, fireplace, bookcase wall) and 3–5
  supporting props at different heights.
- Leave negative space for hiding: behind curtains, under consoles, beside bookcases.
- Colour anchors: emerald hall, sapphire parlor, burgundy dining, mahogany ballroom.
- White statues are thematic decoys; place one or two.
- Keep walk paths ≥ 1.2 m; the nav grid needs clearance.

## Gotchas

- Transparent glass still casts opaque shadows unless `ShadowCastingMode.Off`; merged batches check
  `material.renderQueue >= 3000`.
- Tinting a red velvet texture green/blue gives mud; generate neutral fabric noise instead.
- `ParticleSystemRenderer.maxParticleSize` stops dust motes becoming giant orbs near the camera.
- A 9-slice border of 22 px is too thick for a 58 px button; use a 10 px button sprite.
