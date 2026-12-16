# Credits

## Textures

- Poly Haven (CC0): dark wood, dark panelled wood, American walnut veneer, oak wood planks,
  herringbone parquet, marble 01, marble tiles, brown leather, metal plate, velour velvet,
  wood floor, worn wood floor, painted plaster wall and plywood.
- Everything else is generated in code: portraits for fallback, night sky, mirror sheen,
  weave/brushed normal maps, fabric noise, dust, light shafts, UI sprites and runtime fallbacks.
- Project-authored surface textures in `Assets/Resources/Generated`: damask wallpapers,
  checkerboard and inlay marble, cellar stone and plaster (with normal maps), Persian rugs, runners
  and toy-room fallback textures.
- Portraits from The Metropolitan Museum of Art, New York, Open Access (CC0), cropped and resized
  for the gallery walls (https://www.metmuseum.org/art/collection):
  - Rembrandt (Rembrandt van Rijn), *Self-Portrait* (1660), Bequest of Benjamin Altman, 1913,
    object 437397.
  - Johannes Vermeer, *Study of a Young Woman* (ca. 1665–67), Gift of Mr. and Mrs. Charles
    Wrightsman, in memory of Theodore Rousseau Jr., 1979, object 437879.
  - John Singer Sargent, *Madame X (Virginie Amélie Avegno Gautreau)* (1883–84), Arthur Hoppock
    Hearn Fund, 1916, object 12127.
  - Elisabeth Louise Vigée Le Brun, *Comtesse de la Châtre* (1789), Gift of Jessie Woolworth
    Donahue, 1954, object 437900.
  - Jean Auguste Dominique Ingres, *Joséphine-Éléonore-Marie-Pauline de Galard de Brassac de
    Béarn, Princesse de Broglie* (1851–53), Robert Lehman Collection, 1975, object 459106.
  - Anthony van Dyck, *Portrait of a Woman, Called the Marchesa Durazzo* (probably ca. 1622–25),
    Bequest of Benjamin Altman, 1913, object 436255.
  - Bronzino (Agnolo di Cosimo di Mariano), *Portrait of a Young Man* (1530s), H. O. Havemeyer
    Collection, Bequest of Mrs. H. O. Havemeyer, 1929, object 435802.
  - Frans Hals, *Boy with a Lute* (ca. 1625), Bequest of Benjamin Altman, 1913, object 436626.

## Models

- Kenney Toy Car Kit (CC0): toy racer, speedster, truck and color atlas in
  `Assets/Resources/Models/KenneyToyCar`.
- Kenney Brick Kit (CC0): bevelled/studded toy bricks in `Assets/Resources/Models/KenneyBrick`.
- Kenney Train Kit (CC0): locomotive, carriage models and color atlas in
  `Assets/Resources/Models/KenneyTrain`.

## Fonts

- Lato — SIL Open Font License 1.1, Łukasz Dziedzic / tyPoland.
- Cinzel — SIL Open Font License 1.1, Natanael Gama.
- Luckiest Guy — Apache License 2.0, Brian J. Bonislawsky / Astigmatic (AOETI).
- Bebas Neue — SIL Open Font License 1.1, Ryoichi Tsunekawa / Dharma Type.
- Lilita One — SIL Open Font License 1.1, Juan Montoreano / TypeTogether.
- Nunito — SIL Open Font License 1.1, Vernon Adams, Cyreal, and the Nunito project authors.

## Audio

- Kenney Impact Sounds (CC0): carpet, concrete and wood footstep variants bundled in
  `Assets/Resources/Audio`.
- The Free Firearm Sound Library (CC0) by Ben Jaszczak, Brian Nelson, Kevin Heras and Matthew
  Nanney: Springfield 1917, Arisaka and Tikka T3 rifle cracks from the OpenGameArt prepared pack,
  trimmed to the muzzle crack, placed in a synthesised interior room and level-matched as
  `rifle_shot_00..02` (first person) and `rifle_shot_far_00..01` (other shooters).
- "Bolt Action Rifle Reload" by AugustSandberg on Freesound (#508747, CC0): a single hand-worked
  Mauser bolt cycle, tightened and level-matched as `rifle_reload.wav`; the hammer click from the
  same recording is `rifle_dryfire.wav`.
- Music and remaining sound effects are synthesised at runtime by `AudioEngine`: A-minor waltz,
  hunt drone, room tone, brush loop, heartbeat, detection sting, win/lose chords, breath,
  bolt, whoosh and alarm. Procedural fallback clips remain in code if a bundled file is missing.

## Code and design

- Written for this project. Inspired by the paint-and-hide genre, especially **MECCHA CHAMELEON** by
  lemorion_1224.
- The Three.js demo (`../ThreeJS game`) supplied the round design, mansion floor plan, paint system,
  camouflage scoring and AI tuning.

## Engine and packages

- Unity 6000.6.3f1, Universal Render Pipeline 17.6, uGUI 2.6.
