---
name: procedural-art
description: Build the mansion, props, textures, and character without an art pipeline. Covers Poly Haven CC0 PBR assets, canvas-generated damask/marble/rugs/portraits, procedural furniture builders, UV atlases, and the detail passes that make a Three.js scene read as photoreal.
---

# Procedural Art — Chroma Hide

The project ships with no modeled assets. Everything is built from primitives, canvas textures, and a small set of CC0 PBR scans. The goal is a scene that reads as a photographed mansion, not a grey-box prototype.

## Asset sources

- Poly Haven textures (CC0) live in `public/assets/textures/<asset>/` with `diff.jpg`, `nor.jpg`, `rough.jpg`, `ao.jpg`.
- Current sets: `dark_wood`, `dark_paneled_wood`, `american_walnut_veneer`, `oak_wood_planks`, `herringbone_parquet`, `marble_01`, `velour_velvet`, `brown_leather`, `decrepit_wallpaper`, `dirty_carpet`, `metal_plate`.
- Load textures once in `Materials.ts` and share them. Never re-download at runtime.
- Poly Haven is CC0; keep attribution in `CREDITS.md` anyway.

## Canvas textures that punch above their weight

All of these are generated at load time with `CanvasTexture`:

- **Damask wallpaper** (1024²): dark ground, lighter ornament. Draw one motif from mirrored Bezier leaves, repeat it on a half-drop grid, then overlay a subtle weave noise. Use two colorways (emerald, sapphire). Add a procedural normal map from the same luminance so the pattern catches light.
- **Checkerboard marble** (2048²): 8×8 tiles, alternating cream and near-black, each tile filled with low-frequency marble veins (fractal noise warped by sine). Thin grout lines, slight per-tile value variation, subtle wear near the center. Generate a matching roughness map where the black tiles are slightly glossier.
- **Persian rug** (2048×1024): border bands, repeating rosettes, central medallion, dense noise for wool. Muted crimson/navy/gold. A rug is the single best camouflage surface in the game — make it detailed.
- **Portrait paintings** (512×640): dark umber background, a lit head-and-shoulders silhouette (ellipse head, trapezoid shoulders), craquelure lines, vignette. Gold frame is geometry, not texture.
- **Normal maps from luminance**: convert a grayscale canvas to a tangent-space normal map by sampling neighbors. Use for wallpaper, rugs, and wainscoting.
- **Noise**: value/fractal noise via `simplex-noise`; seed it for deterministic builds.

Canvas textures used as albedo need `colorSpace = SRGBColorSpace`. Data maps (roughness, normal) stay linear.

## Architectural detail that sells scale

- Walls are never one box. Layer: base wall, wainscot panel (0.95 m), chair rail, picture rail, crown molding, baseboard. Each molding is a thin box or extruded profile, 2–6 cm proud of the wall.
- Door openings get casing (architrave) on both sides and a header. Arches use a half-cylinder or an extruded curve.
- Ceilings get cornice and, in the ballroom, coffered beams. Beams are boxes with a slight bevel (use a small `BoxGeometry` stack, not a bevel modifier).
- Floors get a border inlay: a 30 cm strip of contrasting marble/wood around the room perimeter, 2 mm above the main floor.
- Stairs: 12–14 steps, 18 cm rise, 28 cm run, with a carpet runner and brass rods. Add a landing and a balustrade with turned balusters (lathe geometry or stacked cylinders).
- Columns: base + fluted shaft (cylinder with 24 radial segments) + capital. Fluting can be faked with a repeating normal map.

## Furniture builders

Write small functions that return a `Group` and register colliders. Keep proportions from real furniture:

- dining chair: seat 0.46 m, back 0.95 m, legs 4 cm
- round table: top 0.76 m, diameter 1.4 m, pedestal 12 cm
- sofa: seat 0.42 m, back 0.85 m, depth 0.9 m
- bookshelf: 2.2 m tall, 0.35 m deep, 5 shelves
- console: 0.85 m tall, 1.2 m wide, 0.35 m deep
- chandelier: 1.2–1.8 m tall, tiers of arms, 40–90 crystal octahedra
- grand piano: 1.5 m wide, 2.0 m long, curved rim via `Shape` + `ExtrudeGeometry`

Use `RoundedBoxGeometry` from three addons for upholstery, cushions, and table tops. A 2–4 cm bevel catches highlights and is the difference between "toy" and "furniture".

## Lighting for realism

- One warm key (chandelier spot) with shadows, one cool directional (moon through windows) with shadows, and 3–5 small fill points with no shadows.
- Emissive meshes for every bulb and candle; let bloom do the rest.
- Contact shadows: add a soft dark radial decal under large furniture. SSAO helps, but a baked blob guarantees grounding.
- Add a subtle warm-to-cool color contrast: interiors 2700–3200 K, moonlight 6500 K.
- Fog: `FogExp2` at 0.006–0.012 in a warm near-black. It hides the far wall and adds depth.
- Dust motes and light shafts are additive, depth-write off, and should be barely visible until you look for them.

## Character construction

- The hider is a smooth white figure with no face: one skinned body mesh, not a pile of primitives. A body made of separate capsules reads as a mechanical mannequin — the gaps at the shoulders and the radius steps at elbows/knees are what the eye catches first.
- Build it by lofting tubes through rings (`BodyBuilder` + `addLoft` in `Character.ts`): torso→hips→neck as one surface, each arm as one surface running shoulder→deltoid→elbow→wrist→mitten hand, each leg as thigh→knee→shin→ankle, each foot as a heel→toe loft. One low-poly sphere for the head, seated into the neck.
- The torso must stay wide up to the shoulder line (half-width ≈ the shoulder joint x) so the arm's top rings are buried inside it. A torso that narrows before the shoulders leaves the arms visibly floating.
- Skin weights are analytic, not painted: blend hips→spine→chest by height, shoulder→elbow across a band around the elbow, hip→knee→ankle likewise. Blend the top arm rings toward the chest and the top leg rings toward the hips so the buried rings stay put.
- Rings must run so the winding faces outward (top→bottom for a Y loft, heel→toe for a Z loft). Compute normals from the profile tangents and flip them against the radial direction.
- One 2048² UV atlas, 4×4 tiles, one tile per continuous surface (`head`, `torso`, `armL/R`, `handL/R`, `legL/R`, `footL/R`). Duplicate the boundary ring when the tile changes so a quad never interpolates between two tiles.
- Call `geometry.computeTangents()` — a normal-mapped lofted tube otherwise shows a hard seam down the duplicated UV column.
- In a cap fan the centre vertex is index `base`, so ring vertices start at `base + 1`. Indexing them from `base` folds the cap into the ring and leaves a dark notch at the crotch and toe tips.
- Poses are joint-rotation targets plus a root offset/rotation, interpolated with damping. Poses: Stand, Crouch, Curl, Lie, Sit.
- Proportions: 1.52 m tall, ~4.3 heads. Short legs and a short torso; the head stays large so the silhouette still reads at a distance.
- Collision height changes with pose. A prone character is 0.34 m tall and can slide under tables.
- Budget: the whole body is ~1.6k triangles. Keep it there — it is raycast every frame in paint mode.

## Paint texture

- Start with a near-white (#f2f0ea) canvas plus 2% noise so the body reads as matte suit, not untextured plastic.
- Soft radial brush stamps, 0.2–0.35 alpha per stamp, layered. Hard edges look like decals.
- Roughness starts at 0.55; metalness at 0. Paint writes both channels.
- A faint weave normal map over the whole body keeps close-ups from looking flat.

## Composition rules

- Every room needs one hero object (chandelier, grand piano, fireplace, bookcase wall) and 3–5 supporting props at different heights.
- Leave deliberate negative space for hiding: a gap behind a curtain, the shadow under a console, the alcove beside a bookshelf.
- Color anchors: emerald hallway, sapphire parlor, burgundy dining room, mahogany ballroom. Balloons and bunting add saturated accents.
- Place a white statue or two. They are thematic, they break up silhouettes, and they give the player a decoy to stand beside.
- Keep walk paths at least 1.2 m wide. The seeker's nav grid needs clearance.

## Two texture gotchas that cost real time

- **Tinting a red fabric.** `velour_velvet` is a red diffuse map. Multiplying it by green/blue colours gives muddy red-brown. Draw the image to a canvas, replace each pixel with a neutral luminance value (e.g. `0.72 + lum * 0.3`), and use that as the map for every velvet colourway. Keep the original normal map.
- **Transparent glass blocks moonlight.** A transparent window pane still casts an opaque shadow unless `castShadow = false`. Set it on window glass, cabinet glass, and transom panes; keep shadows on the frames, mullions, and drapes so the light is split into shafts.
