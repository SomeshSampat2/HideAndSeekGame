# Chroma Hide — Multiplayer decision record

## Requirements (confirmed with the user)

- Rooms: create/join by code. 2–5 players per room: exactly 1 hunter, 1–4 hiders.
- Trusted friends only; no ranked or cheat-sensitive play. (User confirmed twice.)
- Host leaving ends the room. No host migration in v1.
- Hiding phase 90 s with the hunter blind/waiting; hunt phase 150 s.
- Hunter rifle: 6-round magazine in multiplayer as in solo. The server owns the
  magazine and reload clock: emptying the magazine starts a 2.1 s reload automatically,
  the reload button or R asks for one early, and shots are rejected while reloading.
- Caught hiders become spectators.
- Roles: first-come preference, host can override before start.
- Rooms lock when the match starts; no mid-match join. Mid-match rejoin is a
  documented deferral for v1 (a dropped hider is eliminated; a dropped hunter or
  host ends the round/room).

## Budgets

- Players: 5 max. Replicated objects: 5 avatars + 1 round-state object.
- Avatar state send rate: 12 Hz owner-written NetworkVariables. Paint op batches
  at 8 Hz while painting. RPCs for shots.
- Target sustained bandwidth well under 64 kbps per client, excluding rare
  bursts.

## Stack choice

- **NGO (com.unity.netcode.gameobjects 2.14.0)**, because: trusted party game,
  no prediction/rollback/lag-compensation requirement, low-end mobile CPU
  budget, existing plain-GameObject code with no Rigidbody/ECS content.
  NGO 3.x requires Unity 6000.7 — this project is 6000.6.3f1, so NGO 2.x is the
  newest compatible line. NGO 2.x does not pull in com.unity.netcode, so no
  automatic-bootstrap conflict exists.
- **Unity Multiplayer Services sessions (com.unity.services.multiplayer 2.5.0)**
  for room create/join-by-code, lobby roster and metadata, and Relay network
  startup. Relay keeps player IP addresses private and handles NAT.
- Topology: client-hosted listen server. The host is authoritative for phase,
  timer, roles, ammo, hits, eliminations and results. Owners are authoritative
  for their own movement/pose/paint input (trusted players), host-validated
  leniently.

## Replication table

| State | Writer | Transport | Notes |
|---|---|---|---|
| avatar position/yaw/pitch/pose/speed/climbing/paint-mode | owner | NetworkVariable, owner-write, 12 Hz | remote clients interpolate 100 ms |
| look yaw (camera heading) | owner | NetworkVariable, owner-write, 12 Hz | lets spectators rebuild a player's camera |
| display name | owner | NetworkVariable once at spawn | cosmetic |
| role, alive/caught, slot | host | NetworkVariable | authority-assigned |
| phase, phase end server-time, level, winner, alive count, hunter ammo/shots/hits | host | RoundState NetworkVariables | single writer |
| fire request | hunter owner | ServerRpc | validated server-side: phase, cooldown, reload state, range, occlusion, baked-body hit |
| shot tracer/muzzle/result | host | ClientRpc | cause replicated; audio/VFX derived locally |
| paint operations | owner | ServerRpc -> host relay -> ClientRpc batches | deterministic ops replayed on remote PaintSystems |
| paint brush state | owner | embedded in op stream before first dependent op | ordering preserved |

## Why not the alternatives

- Dedicated server + Unity Netcode prediction/rewind: correct answer for
  competitive/cheat-sensitive play, explicitly ruled out by the user.
- NGO distributed authority: designed for matches that must survive host loss;
  user accepted host-ends-room, so listen server is simpler.
- Texture streaming for paint: 1024x1024 RGBA atlases are megabytes; paint ops
  are deterministic (Reset noise is seeded Rng(19)), so op replay reproduces
  the same atlas. Joint-bleed stamps ( StampAdjacentParts ) are capture-muted
  and not replicated in v1: thin seam differences at body joints on remote
  views only, invisible at gameplay distance.

## Hunter isolation during preparation

The "hunter must not see the hiders" requirement is enforced physically, not visually:

- During the hiding phase the hunter avatar (solo and multiplayer) is placed in a sealed holding
  room (`HoldingRoom.cs`) built far outside the arena at x=240 — no openings, no windows, its own
  furniture and candle light. The room is a separate culling chunk, so while the camera is inside
  it the arena is not even drawn.
- Remote hider visuals are additionally disabled on hunter clients while `Phase == PhasePrep`
  (`MultiplayerGameMode.BindRemoteVisuals`), so even a camera glitch cannot reveal a hider.
- When the hunt starts the hunter is moved to the arena entrance spawn. Remote clients snap rather
  than interpolate large teleports (>20 m), so the hunter does not slide across the map.

## Spectating

- Hiders can watch during the hunt: a living hider taps WATCH to follow the hunter or another
  living hider; a caught hider is put into the same view automatically (hunter first) and cannot
  return to their body.
- Spectator cameras are rebuilt locally from replicated avatar state (position, look yaw, pitch,
  aiming, climbing) with the same rig the watched player uses on their own screen, so no video or
  extra camera data is sent; the arena-centre orbit is only a fallback when nobody is available.
- While a living hider watches, their own avatar stays in place and keeps replicating, and the view
  warns when the hunter comes within 6.5 m of that body.

## Deferred for later versions

- Mid-match rejoin with paint op-log replay.
- Reconnect grace handling beyond transport timeout defaults.
- Exact server-time hit rewind.

## Verified implementation evidence

### Versions and API sources

- Unity: `ProjectSettings/ProjectVersion.txt` -> `m_EditorVersion: 6000.6.3f1`.
- `Packages/manifest.json` requests `com.unity.netcode.gameobjects` 2.14.0,
  `com.unity.services.multiplayer` 2.5.0 and `com.unity.multiplayer.playmode` 2.0.2.
- `Packages/packages-lock.json` resolves NGO 2.14.0, Multiplayer Services 2.5.0,
  Authentication 3.9.0, Services Core 1.19.0, Transport 6.6.0, and Multiplayer
  Play Mode 3.0.0 as a built-in package.
- Relay start is on the host network module, not `ISession`:
  `session.AsHost().Network.StartRelayNetworkAsync(RelayNetworkOptions.Default)`.
  Package source: `IHostSessionNetwork.StartRelayNetworkAsync(RelayNetworkOptions options)`.
- The NGO network handler requires an already-active `NetworkManager` and a
  `UnityTransport`: `GameObjectsNetcodeNetworkHandler.StartAsync` throws
  `NetworkManagerNotInitialized` when no singleton exists and
  `TransportComponentMissing` when the configured transport is absent.
- `NetworkManager.NetworkConfig` is a serialized field and is null after runtime
  `AddComponent<NetworkManager>()`; `MultiplayerSessionManager.EnsureNetworkManager`
  therefore creates `new NetworkConfig()` explicitly before assigning the transport.
- Runtime-created network prefab shells are not valid NGO prefab assets because their
  `GlobalObjectIdHash` remains zero. The project now generates editor prefab assets in
  `Assets/Resources/NetworkPrefabs/` through `ProjectSetup.CreateNetworkPrefabs()`.

### Compile and prefab validation

- Latest compile after the multiplayer source changes: `unity recompile` ->
  `status: completed`, `errors: []`; after marking runtime-only multiplayer
  references `NonSerialized`, the final recompile reported zero errors and only
  the two pre-existing Android obsolete-setting warnings.
- Generated prefab evidence after `ProjectSetup.SetupAll`:
  - `Assets/Resources/NetworkPrefabs/PlayerAvatar.prefab` -> `GlobalObjectIdHash: 3303293834`
  - `Assets/Resources/NetworkPrefabs/RoundState.prefab` -> `GlobalObjectIdHash: 2846830100`
- `ProjectSetup.SetupPlayer` now sets Android `forceInternetPermission = true`;
  `ProjectSettings.asset` currently contains `ForceInternetPermission: 1`.
- Unity Cloud is linked: `cloudProjectId: 65c97c93-87cc-46a7-8e68-a78386b0c64b`,
  project `ChromaHide`, organization `2869f302-ea8c-4b5f-0000-0c403932048a`.
  The cloud project was created with the CLI default COPPA setting; review that
  product/compliance setting in Unity Cloud before release.

### Multiplayer Play Mode runtime probe

Initial probe run in scenario `Assets/Settings/PlayMode/NetTest.asset` after the prefab and runtime-network-config fixes:
main Editor as host, MPPM virtual player `mppmf47ff280` as a separate-process client.
The session was driven through the game's real public entry points with `script eval`
(`CreateRoom`, `JoinRoom`, `SetPreference`, `SetReady`, `StartMatch`).

Evidence captured from the two processes:

```text
host lobby:   InLobby|WMKBF7|2|host,client
role host:    host:HUNTER+want,client:hider|empty=False
role clone:   host:HUNTER+want,client:hider

after StartMatch:
host:  Playing|connected|nm=True|host=True|round=True|avatars=2
clone: Playing|connected|nm=True|host=False|round=True|avatars=2

RoundState NetworkVariables:
host:  phase=1 alive=1 ammo=4 roles=0:H:YJU4,1:h:9VVd
clone: phase=1 alive=1 ammo=4 roles=0:H:YJU4,1:h:9VVd

client hider teleport replicated:
before clone local position: (0.77, 0.00, 5.23)
host sees:  0:(0.00, 0.00, 5.70),1:(2.28, 0.00, 5.98)
clone sees: 0:(0.00, 0.00, 5.70),1:(2.28, 0.00, 5.98)
```

This satisfies the NGO minimal probe: session start, cross-process client connect,
registered `NetworkObject` prefab spawn, replicated `NetworkVariable` reads on both
peers, and a gameplay state change observed identically on both peers.

A second MPPM session then verified paint and hit resolution:

```text
paint replication:
client local torso sample after FillPart(#FF3355):  RGBA(1.000, 0.200, 0.333, 1.000)
host remote torso sample for the same hider:       RGBA(1.000, 0.200, 0.333, 1.000)

hunt transition and host-validated shot:
host phase after shortened prep:  2
clone phase after shortened prep: 2
host result:  shots=1 hits=1 alive=0 ammo=3 phase=3 winner=2
clone result: shots=1 hits=1 alive=0 ammo=3 phase=3 winner=2 caught=True
```

The shortened clock was written only on the host/server for verification. The hit was
sent through the real `PlayerAvatar.FireServerRpc` path and resolved by
`RoundState.ServerResolveShot`; the ammo decrement, hit count, elimination,
winner and caught state matched on both processes.


A final MPPM run after the last multiplayer source change exercised queued lobby
property writes and host departure:

```text
room Q7CGGH roster: host:H:-,client:h:R
before host leave:
host:   Playing|round=True|avatars=2
client: Playing|round=True|avatars=2
after host leave:
host:   Offline|round=False|avatars=0
client: Offline|round=False|avatars=0
```

The roster line came from immediately queued player-property updates
(`SetPreference`/`OverrideHunter` on the host and `SetPreference`/`SetReady` on the
client). `MultiplayerSessionManager` now serializes those writes through a small
pending-property queue rather than dropping an update while a cloud save is in
flight. Host departure deleted the session and both peers tore down the round
state and avatars, matching the v1 "host leaving ends the room" requirement.

Solo regression after the multiplayer integration: normal single-process Editor
Play Mode reached `Menu`, `OnRole(Hider)` + `OnPlay` entered `Prep` with
`MultiplayerActive=False`, and the current console ground truth reported zero
errors.

Failed/incomplete probe attempts recorded:

- First create attempt reached the lobby but reported `Object reference not set...`;
  live state showed `NetworkManager.Singleton.NetworkConfig == null`. Fixed by explicit
  runtime `NetworkConfig` construction.
- First hunter-preference attempt left role reconciliation stuck because session-property
  saving never completed. Role assignment was moved to replicated player properties
  (`want`, plus host-owned `hunter_override`), which the probe confirmed on both peers.
- One start attempt correctly refused with `everyone needs the same map` because the
  clone had the Toymaker map selected (`client:L1`) while the host room was Mansion
  (`hostLevel=0`). The client left, switched its local map preference to Mansion,
  rejoined, and the subsequent start succeeded.

### Android emulator probe

The Android APK installed and launched on the arm64 emulator in landscape. Logcat
reported Unity `6000.6.3f1`, IL2CPP, `arm64-v8a`, Android API 37, and
`[ChromaHide] setup complete`; the only Unity error line was the known harmless
Play Asset Delivery class lookup. `aapt dump permissions` confirms
`android.permission.INTERNET` and `ACCESS_NETWORK_STATE`.

Using the real Android touch UI, the emulator joined editor-hosted room `CCH898`
by room code. Evidence from the editor host:

```text
lobby:  InLobby|players=2|host:H:L0,hider:h:L0
start:  Playing|nm=True|round=True|avatars=2
prep:   avatars=2 phase=1 alive=1 ammo=4 roles=0:H:(0.0,0.0,5.7),1:h:(0.6,0.0,-4.0)
leave:  Offline|round=False|avatars=0
```

The Android client reached the networked preparation HUD visually. When the host
left, the Android client tore down the round and returned to the menu. This
validates UGS sign-in/session join plus Relay/NGO connectivity from the Android
build, not only editor MPPM.

The final patched APK (`Builds/ChromaHide.apk`, 82,929,969 bytes) was rebuilt,
installed, and smoke-tested on the emulator. Its real touch UI created cloud room
`6CFP9L` and auto-transitioned into the lobby, confirming the lobby visibility
fix in the shipping player. The build result was successful; the only editor
error entry was the known nonfatal licensing validation line.

### MPPM reproduction notes

`editor.playmode start` starts only the main Editor. To reproduce the two-process
probe, first activate the scenario while MPPM is idle:

```bash
unity command editor.playmode set_active_scenario --path Assets/Settings/PlayMode/NetTest.asset
unity command editor.playmode start_scenario
unity command editor.playmode get_scenario_status
```

Address the clone by the `projectPath` shown for its reachable player entry (under
`Library/VP/...`), not by a hardcoded port.

### Fixes after the first Android probe

- The multiplayer lobby now auto-opens when `CreateRoom`/`JoinRoom` reaches
  `InLobby`; the first Android build joined successfully but remained visually on
  the join panel because the session layer had no UI completion callback path.
- Desktop mouse fire input is routed through the same network-mediated request as
  the touch fire button instead of being blocked by `CanFire=false`.
- Remote player hider visuals now use `GameConfig.PlayerCharacterScale`, matching
  the local player body used for hit validation and camouflage parity.
- Disconnect handling now ends the round if the hunter drops and awards the round
  to the hunter when the last remaining hider drops.
- The hunter's unused local hider body is hidden in multiplayer prep.

## Remaining verification gaps

- A complete 90 s prep + 150 s hunt match has not yet been run to expiration.
- Results scoreboard presentation was not visually inspected, although the replicated
  results state, winner, ammo, hit count and caught flag matched on both MPPM processes.
- Android input automation did not produce a measurable joystick movement sample during
  the connectivity probe. Touch UI navigation, room join, networked prep and host-departure
  teardown were verified; joystick movement on Android remains to be checked manually.
- Relay lock state was exercised as part of `StartMatch`, but post-start join rejection
  has not been explicitly tested.
