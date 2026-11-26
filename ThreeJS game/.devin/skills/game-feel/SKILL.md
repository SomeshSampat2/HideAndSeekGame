---
name: game-feel
description: Design and tune the feel of Chroma Hide — camera, movement, animation, tension curve, AI fairness, audio layering, and UI feedback. Use when adding interactions, rounds, detection, or polish.
---

# Game Feel — Chroma Hide

The fantasy: you are a blank white figure in a beautiful, dangerous house. You paint yourself into the wallpaper, fold your body into a shape that does not belong, and hold your breath while a lantern sweeps past.

Everything below serves that fantasy.

## The tension curve

A round is a three-act play. Do not flatten it.

1. **Prep (calm, creative).** Warm light, waltz, long timer. The player explores, samples colors, paints. No threat. The UI should feel like a studio, not a shooter.
2. **The turn (dread).** Timer hits zero. Music cuts to a low drone. Doors open. The seeker's footsteps enter the mix. The player realizes their spot is not as good as they thought.
3. **Hunt (escalation).** The seeker patrols; the player tracks him by sound. Near-misses raise the heartbeat. Detection is telegraphed and reversible until the last moment.

The best moment in the game is not being caught. It is the seeker standing one meter away, deciding there is nothing there, and walking on.

## Movement

- Walk speed 2.6 m/s, crouch 1.3, prone 0.7. No sprint — the original genre is about careful positioning, and a constant speed keeps the AI fair.
- Acceleration ~14/s, deceleration ~18/s. Instant starts feel cheap; floaty stops feel broken.
- Rotate the body toward velocity with a damped angle (~12/s). Never snap.
- Procedural walk cycle: legs swing ±30°, arms counter-swing, hips bob 2 cm, torso leans 3° into acceleration. Scale frequency with speed.
- Crouch and prone should visibly compress the body and lower the camera, not just change a number.
- Footstep audio every half-cycle, with surface-dependent timbre (marble click, rug thud, parquet knock).

## Camera

- Follow with lag, not delay: position damped at ~12/s, look-at damped at ~18/s.
- Add 0.5–1.5° of FOV kick on a detection spike, then settle. Never shake continuously.
- Camera collision must pull in before clipping through walls. Test in every room corner.
- Paint mode: orbit at 2.2 m, 45° down, smooth drag. The character should fill ~45% of the screen height so brush detail is legible.
- Capture: a 0.6 s slow-motion beat, a quick push-in on the seeker, muzzle flash, then cut to the result card. Do not just freeze.

## Detection and fairness

The player must always be able to answer "why was I seen?"

- Build suspicion over time, never instantly. Thresholds: notice at 0.25, investigate at 0.5, identify at 0.85.
- Vision cone 100°, 14 m, line-of-sight against geometry. Peripheral vision is weaker.
- Movement is the loudest signal: multiply detection by up to 2.5× while moving, 1.6× while crouched-moving.
- Camouflage match is the core signal: compare painted color against the surface behind the character from the seeker's viewpoint. A perfect match can still fail if the player stands in a bright pool of light against a dark wall.
- Telegraphed states: the seeker slows, turns his head, raises the lantern, then walks over. Give the player 1.5–2 s to freeze or break line of sight.
- The seeker should lose interest after ~4 s without line of sight and return to patrol, not hunt perfectly forever.
- Never spawn the seeker inside the player's room at the start of the hunt.

## Audio layers

Build the mix as layers that respond to state:

- **Room tone** always: filtered brown noise + very low drone.
- **Music** in prep/menu: sparse minor waltz, synthesized piano with long reverb. Duck by 6 dB when the player enters paint mode (focus).
- **Hunt** replaces music with a sub drone and occasional low piano notes.
- **Seeker** footsteps are the primary information channel. Pan by direction, attenuate by distance, add a lantern hum that gets louder as he nears.
- **Player** footsteps are quieter than the seeker's; the player should feel like the noisy one.
- **Heartbeat** starts when the seeker is within 9 m or suspicion > 0.3; rate scales with danger. Two thumps, 55 Hz, short decay.
- **Brush** loop while painting: soft filtered noise, amplitude tied to stroke speed. Stop cleanly on mouse-up.
- **Stingers**: detection rise (dissonant pad), shot (noise burst + 55 Hz thump + reverb), win (major arpeggio), lose (low minor cluster).
- Keep master headroom: compressor/limiter on the master bus, target -14 LUFS-ish. Never clip.

## UI and feedback rules

- Every input gets a response within 100 ms: button press scale, swatch fill, brush cursor, footstep.
- The timer is the most important number on screen. Large, centered, legible at a glance. Use a serif/mono pairing, not a generic game font.
- Camouflage feedback is a gauge that fills as the player's paint matches the background from their own camera. Label it "BLEND". It should update at 4–6 Hz, smoothly interpolated, so it feels alive but not jittery.
- Detection UI: an eye that fills, plus a subtle red vignette. No screaming red screen until the shot.
- Never show raw numbers the player cannot act on. Show "BLEND 82%" and a color swatch, not delta-E.
- Paint UI should feel like a physical artist's palette: warm dark glass, cream labels, gold accents, generous spacing.
- Pose wheel: hold R, radial menu, names under icons, highlight in gold, release to commit. Show the current pose in the HUD.
- Tooltips are short and verb-first: "Sample a surface", "Hold to paint", "Release to lock pose".

## Polish checklist

- [ ] Character breathes at idle (chest scale + head sway) even when "frozen" — a completely static mesh reads as dead.
- [ ] Blink? No face, so use a subtle head tilt instead.
- [ ] Dust motes in light shafts.
- [ ] Curtains move slightly.
- [ ] Chandelier crystals catch the light.
- [ ] Footstep dust puffs on marble.
- [ ] Paint drips / brush sound.
- [ ] A one-frame white flash and camera shake on the shot.
- [ ] Results screen shows the player's painted character in a lit portrait pose.
- [ ] Buttons have hover, active, and focus states.
- [ ] Audio starts only after a user gesture.
- [ ] Pause releases pointer lock and silences the brush loop.

## Close-range silhouette rule

Colour matching alone must not let a player stand in the open at 1.5 m and survive. Add a proximity presence term that scales with pose:

```
presence = clamp(1 - distance / 4.6, 0, 1) * (stand 0.85, crouch/sit 0.5, curl/lie 0.2)
exposure = colourMismatch + shapePenalty + movementNoise + presence
```

This makes a standing figure in the lantern light get noticed in about a second, while a curled, well-painted shape can survive much closer. It also fixes the silly case of a seeker walking past a person-sized object without reacting.

Tune the suspicion accumulation against the perception tick: compute exposure at 5–8 Hz, but add `exposure * dt * rate` every frame.
