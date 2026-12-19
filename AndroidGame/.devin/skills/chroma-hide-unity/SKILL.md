---
name: chroma-hide-unity
description: Design and tune the feel of Chroma Hide on Android — round flow, camera, poses, camouflage scoring, seeker fairness, hunter mode, touch layout, audio layering and UI feedback.
---

# Chroma Hide — game feel (Unity)

The fantasy: you are a blank white figure in a beautiful, dangerous house. You paint yourself into the
wallpaper, fold your body into a shape that does not belong, and hold your breath while a lantern
sweeps past.

## Tension curve

1. **Preparation (calm, creative).** Warm light, waltz, 90 s. No threat. The UI is a studio.
2. **The turn (dread).** Timer zero, music cuts to a low drone, doors open, the Curator enters.
3. **Hunt (escalation).** Patrol → investigate → chase → aim → fire. Near misses raise the heartbeat.

The best moment is not being caught. It is the Curator standing one metre away, deciding there is
nothing there, and walking on.

## Movement and camera

- Walk 2.6 m/s, crouch 1.35, prone 0.6, curl 0.5, sit 0. Acceleration ~12/s. Rotate the body toward
  velocity with damped angle 12/s.
- Third-person camera: pivot at 66% height, 2.8 m arm, damp 20/s, wall pull-in to 0.8 m.
- Paint camera: pivot at 62% height, 2.05 m orbit, pitch −1.15..1.35, zoom 0.8–4.0 m, FOV 44.
- Hunter camera: shoulder 0.42 m, pivot 1.46 m, 3.6 m arm, FOV 60/48/66. **No spring-arm collision**
  in the 4 m foyer — pulling in on the doorway puts the body in the lens.
- Touch look sensitivity 0.0022 rad/px × setting; invert-Y supported.

## Poses

Stand, Crouch, Curl, Lie Flat, Sit (hider); Aim (Curator/hunter). Pose changes the collision height:
Lie can crawl under tables, Curl can fit behind a console. A pose that reads as an object is often
more important than a perfect colour match.

## Camouflage

- Score 15 sample points (head, torso ×3, arms ×2, hands ×2, legs ×2, knees ×2, feet ×2) in CIE Lab
  against the surface behind each point from the **seeker's eye**.
- `score = match × poseFactor`; pose factors 0.8 stand/aim, 0.9 crouch/sit, 0.97 curl/lie.
- HUD BLEND is the same score from the **player's camera**, 4 Hz, smoothed. Never show delta-E.
- Movement is the loudest signal: ×1.5 at walk, proximity ×1.55 inside 8 m, close-range presence
  ×0.85 standing / ×0.2 curled.

## Seeker fairness

- Vision cone dot > 0.6 (~105°), 16 m, line of sight, 2.6 s grace at spawn.
- Suspicion accumulates every frame from the last perception result: notice 0.28, investigate 0.48,
  chase 0.72, identify 0.85. Decay 0.2/s without sight.
- Hearing: movement > 0.8 m/s inside 9.5 m adds suspicion and updates last-known.
- Chase → aim at 10.5 m with sight; 0.82 s telegraph, then fire if line of sight and < 13.5 m.
- Lose interest after 5 s without sight; return to patrol.
- Hiders bolt if the hunter is within 3.3 m with LOS and looking, or within 1.15 m, or a shot lands
  near them, or the hunter bumps them. They pick an alternate spot at least 5.5 m from the hunter.

## Hunter mode

- 90 s prep in the sealed holding room, 210 s hunt, six rounds, 1.35 s reload, 0.45 s cooldown.
- Hip spread 0.007 rad, aimed 0.0022. Compute the shot direction **before** applying recoil.
- Raycast from the camera for the crosshair, check static occlusion from the eye, start the tracer at
  the muzzle. Snap the rifle to the aim axis before the muzzle flash.
- Three hiders auto-paint the wall behind them, the wainscot and the floor, then curl up.
- Hunt rating: S for all three, fast and accurate; A/B for all three; C/D if the clock wins.

## Touch layout

- Floating joystick bottom-left; right thumb looks. Hider actions bottom-right: CROUCH, POSE, PAINT.
- Hunter: FIRE (large crimson), AIM (toggle), RELOAD. Ammo pips top-right, hiders remaining below.
- Timer top-centre, room top-left, blend/detection top-left/centre, pause top-right.
- Paint studio: palette left, brush right, DONE top-right. Panels must not block the look area.
- Every button needs a 100 ms response: colour swap, click, toast.

## Audio layers

- Room tone always: filtered brown noise + low drone.
- Waltz in menu/prep (sparse A-minor, 3/4), ducked 45% in the studio.
- Hunt: sub drone, low piano notes, Curator footsteps panned by distance, lantern hum.
- Heartbeat within 9 m or suspicion > 0.3; rate/volume scale with danger.
- Brush loop while stroking; drip plips; detection sting; rifle crack; win major arpeggio; lose minor
  cluster. Keep master headroom, target −14 LUFS.

## Polish checklist

- [ ] Character breathes at idle (chest scale + head sway) even when frozen.
- [ ] Blob shadow under every character, scaled by pose.
- [ ] Dust motes in light shafts, subtle; never big bright orbs near the camera.
- [ ] Timer legible at a glance; turns crimson under 15 s.
- [ ] Detection is telegraphed; no screaming red screen until the shot.
- [ ] Results card reads at a glance: title, rating, four stats, two actions.
