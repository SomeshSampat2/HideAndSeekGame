using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace ChromaHide
{
    /// <summary>
    /// Per-peer multiplayer round orchestration. Binds the local controllers to the owned
    /// avatar, interpolates remote visuals, applies authoritative phase state, and keeps
    /// every presentation effect derived locally from replicated causes.
    /// </summary>
    public class MultiplayerGameMode : MonoBehaviour
    {
        public static MultiplayerGameMode Instance;

        public bool Active;
        public bool RoundRunning;
        [System.NonSerialized] public WorldQuery Query;

        // Wired from GameManager when multiplayer takes over the scene.
        [System.NonSerialized] public Camera Cam;
        [System.NonSerialized] public ILevelWorld World;
        [System.NonSerialized] public MaterialLibrary Materials;
        [System.NonSerialized] public Transform WorldRoot;
        [System.NonSerialized] public Character PlayerCharacter;
        [System.NonSerialized] public PlayerController LocalPlayer;
        [System.NonSerialized] public Seeker SeekerVisual;
        [System.NonSerialized] public HunterController LocalHunter;
        [System.NonSerialized] public UIRoot Ui;
        [System.NonSerialized] public TouchInput Touch;
        [System.NonSerialized] public AudioEngine Audio;

        public PlayerAvatar OwnAvatar;
        public bool IsHunter;
        public byte Phase;
        public bool Caught;
        public float SpectateAngle;
        public float CurrentPhaseRemaining;

        private readonly Dictionary<ulong, Character> remoteHiders = new Dictionary<ulong, Character>();
        private readonly Dictionary<ulong, InterpState> interp = new Dictionary<ulong, InterpState>();
        private readonly PaintOps.Writer paintWriter = new PaintOps.Writer();
        private readonly List<byte[]> paintBatches = new List<byte[]>(8);
        private readonly Dictionary<ulong, float> remoteSteps = new Dictionary<ulong, float>();
        private readonly List<ulong> staleVisuals = new List<ulong>();
        private readonly Camouflage camo = new Camouflage();
        private float sendTimer;
        private float paintTimer;
        private float lastFireRequest = -99f;
        private bool reloadAudioPlayed;
        private float startCountdown = -1f;
        private float loadingElapsed;
        private float blendTimer;
        private float blend;
        private readonly List<ulong> spawnedFor = new List<ulong>();
        private int slotsAssigned;
        private byte appliedPhase = 255;
        private bool networkObjectsSpawned;

        private class InterpState
        {
            public Vector3 Pos;
            public float Yaw;
            public float LookYaw;
            public float Pitch;
            public bool Init;
        }

        private class MpSubject : SpectateSubject
        {
            public FixedString32Bytes RawName;
            public bool Named;
        }

        [System.NonSerialized] private Spectator watcher;
        private readonly Dictionary<ulong, MpSubject> spectateSubjects = new Dictionary<ulong, MpSubject>();
        private static readonly System.Comparison<SpectateSubject> SubjectOrder = (a, b) => a.Order.CompareTo(b.Order);

        public bool Watching
        {
            get { return watcher != null && watcher.Active; }
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Host spawns one avatar per connected client and the shared round state.</summary>
        public void HostSpawnNetworkObjects(GameObject avatarPrefab, GameObject roundPrefab)
        {
            if (!NetworkManager.Singleton.IsServer || networkObjectsSpawned) return;
            networkObjectsSpawned = true;
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
            foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
                OnClientConnected(clientId);
            if (RoundState.Instance == null)
            {
                GameObject round = Instantiate(roundPrefab);
                round.GetComponent<NetworkObject>().Spawn();
                RoundState.Instance.Level.Value = (byte)(World != null ? (int)World.Definition.Id : 0);
                RoundState.Instance.HunterAmmo.Value = GameConfig.MpHunterAmmo;
            }
        }

        private void OnClientConnected(ulong clientId)
        {
            if (!NetworkManager.Singleton.IsServer || spawnedFor.Contains(clientId)) return;
            if (MultiplayerSessionManager.AvatarPrefab == null) return;
            spawnedFor.Add(clientId);
            GameObject go = Instantiate(MultiplayerSessionManager.AvatarPrefab);
            go.GetComponent<NetworkObject>().SpawnWithOwnership(clientId);
        }

        private void OnClientDisconnected(ulong clientId)
        {
            if (!NetworkManager.Singleton.IsServer) return;
            // A dropped hider is eliminated in v1; a dropped hunter or host ends the round.
            // Recount from the remaining avatars rather than decrementing: the leaving client's
            // own objects may already be despawned (or still present) when this callback fires.
            foreach (PlayerAvatar avatar in PlayerAvatar.All)
                if (avatar.OwnerClientId == clientId && !avatar.IsHunter) avatar.Alive.Value = false;
            RoundState round = RoundState.Instance;
            if (round == null) return;
            if (round.Phase.Value != RoundState.PhasePrep && round.Phase.Value != RoundState.PhaseHunt) return;
            int hiders = 0;
            int hunters = 0;
            foreach (PlayerAvatar avatar in PlayerAvatar.All)
            {
                if (avatar.OwnerClientId == clientId) continue;
                if (avatar.IsHunter) hunters++;
                else if (avatar.Alive.Value) hiders++;
            }
            bool hunterDropped = hunters == 0;
            round.AliveHiders.Value = hiders;
            if (hunterDropped)
            {
                round.Winner.Value = 1;
                round.Phase.Value = RoundState.PhaseResults;
            }
            else if (hiders <= 0)
            {
                round.Winner.Value = 2;
                round.Phase.Value = RoundState.PhaseResults;
            }
        }

        private void Update()
        {
            if (!Active) return;
            float dt = Time.deltaTime;
            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsConnectedClient) return;

            BindOwnAvatar();
            if (OwnAvatar != null)
            {
                IsHunter = OwnAvatar.IsHunter;
                if (!IsHunter && OwnAvatar.HiderVisual == null) OwnAvatar.HiderVisual = PlayerCharacter;
                SyncLocalRoleUi();
            }
            BindRemoteVisuals(dt);

            if (nm.IsServer) HostTick(dt);

            RoundState round = RoundState.Instance;
            if (round == null) return;
            ApplyPhase(round, dt);
            if (Phase == RoundState.PhasePrep || Phase == RoundState.PhaseHunt)
                TickRound(dt, round);
        }

        private void BindOwnAvatar()
        {
            if (OwnAvatar != null) return;
            foreach (PlayerAvatar avatar in PlayerAvatar.All)
            {
                if (!avatar.IsOwner) continue;
                OwnAvatar = avatar;
                IsHunter = avatar.IsHunter;
                MultiplayerSessionManager session = MultiplayerSessionManager.Instance;
                if (session != null)
                {
                    avatar.SessionPlayerId.Value = session.PlayerId ?? "";
                    avatar.DisplayName.Value = session.LocalName ?? "player";
                }
                // Wire paint capture on the local hider character.
                if (PlayerCharacter != null)
                {
                    PlayerCharacter.Paint.OnPaintOp = OnLocalPaintOp;
                }
                break;
            }
        }

        private void SyncLocalRoleUi()
        {
            if (Ui == null || OwnAvatar == null) return;
            PlayerRole role = IsHunter ? PlayerRole.Hunter : PlayerRole.Hider;
            if (Ui.Role != role) Ui.SetRole(role);
        }

        private void OnLocalPaintOp(PaintMutation op)
        {
            if (OwnAvatar == null || IsHunter) return;
            if (PlayerCharacter == null) return;
            paintWriter.WriteBrushIfChanged(PlayerCharacter.Paint);
            paintWriter.WriteMutation(op);
        }

        private void HostTick(float dt)
        {
            RoundState round = RoundState.Instance;
            if (round == null) return;
            if (round.Phase.Value != RoundState.PhaseLoading) return;

            // Assign slots and roles once every session player has an avatar that reported its id.
            MultiplayerSessionManager session = MultiplayerSessionManager.Instance;
            if (session == null) return;
            int matched = 0;
            int hiderCount = 0;
            foreach (PlayerAvatar avatar in PlayerAvatar.All)
            {
                string pid = avatar.SessionPlayerId.Value.ToString();
                if (string.IsNullOrEmpty(pid)) continue;
                if (avatar.Slot.Value < 0)
                {
                    bool hunter = session.IsHunterPlayer(pid);
                    avatar.Role.Value = hunter ? (byte)1 : (byte)0;
                    avatar.Slot.Value = slotsAssigned++;
                    avatar.Alive.Value = true;
                }
                matched++;
                if (!avatar.IsHunter) hiderCount++;
            }
            int expected = session.PlayerCount;
            if (expected < 2) return;
            loadingElapsed += dt;
            // Normally everyone reports in within a second; if one client never manages to spawn
            // its avatar, start with the peers that did instead of hanging on the loading screen.
            bool allIn = matched >= expected;
            bool timedOut = loadingElapsed > 8f && matched >= 2;
            if (allIn || timedOut)
            {
                if (round.AliveHiders.Value == 0) round.AliveHiders.Value = hiderCount;
                if (startCountdown < 0f)
                {
                    startCountdown = 3f;
                    Ui?.ShowToast("EVERYONE IS IN  ·  THE HOUSE IS SEALED", 2.2f);
                }
            }
            if (startCountdown > 0f)
            {
                startCountdown -= dt;
                if (startCountdown <= 0f)
                {
                    round.RoundId.Value++;
                    round.ServerBeginPrep(GameConfig.MpPrepTime);
                }
            }
        }

        private void ApplyPhase(RoundState round, float dt)
        {
            Phase = round.Phase.Value;
            if (Phase == appliedPhase) return;
            appliedPhase = Phase;

            if (Phase == RoundState.PhasePrep)
            {
                BeginPrepLocal();
            }
            else if (Phase == RoundState.PhaseHunt)
            {
                BeginHuntLocal();
            }
            else if (Phase == RoundState.PhaseResults)
            {
                ShowResultsLocal(round);
            }
        }

        private void BeginPrepLocal()
        {
            RoundRunning = true;
            Caught = false;
            ResetSpectate();
            SyncLocalRoleUi();
            World?.ResetBarrier();
            if (IsHunter)
            {
                // The hunter waits in a sealed room, out of sight of the arena, while hiders hide.
                if (LocalHunter != null)
                {
                    LocalHunter.Spawn(HoldingRoom.Spawn, HoldingRoom.SpawnYaw);
                    LocalHunter.OnFireRequest = RequestFire;
                    LocalHunter.CanFire = false;
                    LocalHunter.TouchAimLock = false;
                    LocalHunter.SetAiming(false);
                    World?.Update(0f);
                }
                if (PlayerCharacter != null) PlayerCharacter.Root.SetActive(false);
                Ui?.SetPaintAvailable(false);
                Ui?.SetBlind(true, GameConfig.MpPrepTime);
                Ui?.SetObjective("The hiders are hiding. The doors open when the clock ends.");
                Ui?.SetAmmo(GameConfig.MpHunterAmmo, GameConfig.MpHunterAmmo, false);
                Ui?.SetAiming(false);
                Audio?.SetHeartbeat(0f);
            }
            else
            {
                PlayerCharacter.Root.SetActive(true);
                PlayerCharacter.SetPose(PoseName.Stand);
                PlayerCharacter.Paint.Reset();
                blend = 0f;
                blendTimer = 0f;
                Vector3 spawn = HiderSpawnForSlot(OwnAvatar != null ? Mathf.Max(0, OwnAvatar.Slot.Value) : 0);
                LocalPlayer.Teleport(spawn.x, spawn.z, Mathf.PI);
                LocalPlayer.Pitch = PlayerController.DefaultPitch;
                LocalPlayer.ResetCamera();
                Ui?.SetPaintAvailable(true);
                Ui?.SetObjective("Paint yourself into the room before the hunter is released.");
                Ui?.SetBlind(false, 0f);
                Ui?.SetAiming(false);
                Ui?.SetPose(PoseName.Stand);
                Ui?.SetCurrentPose(PoseName.Stand);
                Ui?.SetBlend(0f, PlayerCharacter.Paint.BrushColor);
                Ui?.SetDanger(0f);
                Audio?.SetHeartbeat(0f);
            }
            Ui?.SetClimbing(false);
            Ui?.SetState(GameState.Prep);
            if (Touch != null && !Touch.IsMobile && LocalPlayer != null) LocalPlayer.SetCursorLocked(true);
            Audio?.FadeOutMusic();
        }

        private void BeginHuntLocal()
        {
            World?.RemoveBarrier();
            Audio?.Alarm();
            Audio?.PlayHuntMusic();
            SyncLocalRoleUi();
            Ui?.SetState(GameState.Hunt);
            Ui?.SetBlind(false, 0f);
            if (IsHunter)
            {
                if (LocalHunter != null)
                {
                    LocalHunter.Spawn(World.GetHunterSpawn(), Mathf.PI);
                    LocalHunter.CanFire = true; // firing is network-mediated; input still flows
                    LocalHunter.SetAiming(false);
                    LocalHunter.TouchAimLock = false;
                    World?.Update(0f);
                }
                Ui?.SetAiming(false);
                Ui?.SetObjective("Find three painted hiders. Six rounds. Make them count.");
                Ui?.ShowToast("THE DOORS OPEN  ·  THE HUNT BEGINS", 2.4f);
            }
            else
            {
                // The studio must survive the phase change: SetState just hid it, so reopen it if
                // the player was mid-stroke, otherwise their input would be stuck in paint mode.
                if (LocalPlayer != null && LocalPlayer.PaintMode)
                {
                    Ui?.ShowPaint(true);
                    Ui?.SetPaintPhase(true);
                    Ui?.SetPaintTime(CurrentPhaseRemaining > 0f ? CurrentPhaseRemaining : GameConfig.MpHuntTime);
                }
                else
                {
                    Ui?.ShowToast("THE DOORS OPEN  ·  THE STUDIO STAYS OPEN", 2.6f);
                }
                Ui?.SetObjective("Hold still. Watch the lantern. Paint if you still need to.");
                Ui?.SetWatchAvailable(!Caught);
            }
        }

        private void ShowResultsLocal(RoundState round)
        {
            RoundRunning = false;
            if (LocalPlayer != null && LocalPlayer.PaintMode) Ui?.OnPaintDone?.Invoke();
            ResetSpectate();
            if (LocalHunter != null) LocalHunter.SetAiming(false);
            if (Touch != null && !Touch.IsMobile && LocalPlayer != null) LocalPlayer.SetCursorLocked(false);
            Ui?.SetBlind(false, 0f);
            Ui?.SetAiming(false);
            Ui?.SetDanger(0f);
            Ui?.SetState(GameState.Results);
            Audio?.StopMusic();
            Audio?.SetHeartbeat(0f);
            bool hunterWin = round.Winner.Value == 2;
            if ((IsHunter && hunterWin) || (!IsHunter && !hunterWin && !Caught)) Audio?.Win();
            else Audio?.Lose();
            Ui?.ShowMpScoreboard(round, hunterWin);
            AdManager.Instance?.OnRoundCompleted(true);
        }

        /// <summary>Deterministic ring of hider spawns around the player spawn, nav-resolved.</summary>
        public Vector3 HiderSpawnForSlot(int slot)
        {
            Vector3 baseSpawn = World.GetPlayerSpawn();
            float angle = (slot % 4) * (Mathf.PI * 0.5f) + Mathf.PI * 0.25f;
            float radius = 0.9f + (slot / 4) * 0.8f;
            float x = baseSpawn.x + Mathf.Sin(angle) * radius;
            float z = baseSpawn.z + Mathf.Cos(angle) * radius;
            NavGrid nav = World.GetNav();
            if (nav != null)
            {
                Vector2Int? cell = nav.NearestFree(x, z);
                if (cell.HasValue)
                {
                    Vector2 w = nav.ToWorld(cell.Value.x, cell.Value.y);
                    x = w.x;
                    z = w.y;
                }
            }
            return new Vector3(x, 0f, z);
        }

        private void TickRound(float dt, RoundState round)
        {
            double remaining = round.PhaseEndTime.Value - NetworkManager.Singleton.ServerTime.Time;
            CurrentPhaseRemaining = Mathf.Max(0f, (float)remaining);
            Ui?.SetPhase(Phase == RoundState.PhasePrep ? "PREPARATION" : "THE HUNT",
                Mathf.Max(0f, (float)remaining), Phase == RoundState.PhasePrep ? GameConfig.MpPrepTime : GameConfig.MpHuntTime);
            if (IsHunter)
            {
                Ui?.SetBlindTime(Mathf.Max(0f, (float)remaining));
                if (LocalHunter != null)
                {
                    if (Phase == RoundState.PhaseHunt)
                    {
                        bool serverReloading = round.HunterReloading.Value;
                        if (serverReloading && !LocalHunter.Reloading)
                        {
                            // The server owns the magazine; mirror its reload for sound, animation and input blocking.
                            LocalHunter.Reloading = true;
                            LocalHunter.ReloadTimer = GameConfig.HunterReloadTime;
                            if (!reloadAudioPlayed)
                            {
                                reloadAudioPlayed = true;
                                Audio?.Reload();
                            }
                        }
                        else if (!serverReloading)
                        {
                            if (LocalHunter.Reloading)
                            {
                                // The server clock is authoritative: end the local reload the moment the
                                // server flag drops, otherwise network latency keeps swallowing shots
                                // for a few frames after the magazine is already full.
                                LocalHunter.Reloading = false;
                                LocalHunter.ReloadTimer = 0f;
                                LocalHunter.Ammo = GameConfig.MpHunterAmmo;
                            }
                            reloadAudioPlayed = false;
                        }
                        LocalHunter.Ammo = round.HunterAmmo.Value;
                    }
                    // The hunter can still look and walk around the sealed waiting room during prep.
                    LocalHunter.Update(dt, emptyHiders);
                }
                Ui?.SetAmmo(round.HunterAmmo.Value, GameConfig.MpHunterAmmo, round.HunterReloading.Value);
                Ui?.SetHiders(round.AliveHiders.Value);
                if (LocalHunter != null && Ui != null && Ui.AimHeld != LocalHunter.Aiming) Ui.SetAiming(LocalHunter.Aiming);
                Ui?.SetDanger((LocalHunter != null ? LocalHunter.Noise : 0f) * 0.2f);
                Audio?.SetHeartbeat(0f);
                if (World != null && LocalHunter != null) Ui?.SetRoom(World.ZoneLabelAt(LocalHunter.Position.x, LocalHunter.Position.z));
            }
            else
            {
                LocalPlayer.Suspended = Caught || Watching;
                LocalPlayer.Update(dt);
                if (Phase == RoundState.PhaseHunt) UpdateSpectate(dt);
                UpdateHiderFeedback(dt);
            }

            // Owner-authored state out at a fixed rate.
            sendTimer -= dt;
            if (sendTimer <= 0f)
            {
                sendTimer = 1f / GameConfig.MpAvatarSendRate;
                WriteOwnerState();
            }
            paintTimer -= dt;
            if (paintTimer <= 0f)
            {
                paintTimer = 1f / GameConfig.MpPaintSendRate;
                FlushPaint();
            }

        }

        /// <summary>
        /// Mirrors the solo hider's HUD feedback for an online round: the BLEND camouflage meter,
        /// the danger vignette and the heartbeat driven by the hunter's replicated position.
        /// </summary>
        private void UpdateHiderFeedback(float dt)
        {
            if (PlayerCharacter == null || LocalPlayer == null) return;
            blendTimer -= dt;
            if (blendTimer <= 0f && !Watching && !Caught && Cam != null && Query != null)
            {
                blendTimer = 0.26f;
                CamoResult result = camo.Evaluate(PlayerCharacter, PlayerCharacter.Paint, Cam.transform.position, Query);
                // Skip frames where the camera is jammed against geometry and most samples are
                // occluded (Evaluate treats a hidden body as a perfect match).
                if (result.Coverage >= 0.3f)
                {
                    blend = Mathf.Lerp(blend, result.Score, 0.5f);
                    Ui?.SetBlend(blend, PlayerCharacter.Paint.BrushColor);
                }
            }
            float danger = 0f;
            if (Phase == RoundState.PhaseHunt)
            {
                float nearest = 99f;
                foreach (PlayerAvatar avatar in PlayerAvatar.All)
                {
                    if (!avatar.IsHunter) continue;
                    Vector3 pos = avatar.Pos.Value;
                    if (interp.TryGetValue(avatar.NetworkObjectId, out InterpState state) && state.Init) pos = state.Pos;
                    nearest = Mathf.Min(nearest, MathX.HorizontalDistance(pos, LocalPlayer.Position));
                }
                danger = Mathf.Clamp01(1f - nearest / 12f) * 0.55f;
                if (Caught) danger = 1f;
            }
            Ui?.SetDanger(danger);
            Audio?.SetHeartbeat(danger);
            if (World != null) Ui?.SetRoom(World.ZoneLabelAt(LocalPlayer.Position.x, LocalPlayer.Position.z));
        }

        private void OrbitArena(float dt)
        {
            SpectateAngle += dt * 0.12f;
            Vector3 center = World.GetPlayerSpawn();
            Vector3 pos = center + new Vector3(Mathf.Sin(SpectateAngle) * 8f, 3.4f, Mathf.Cos(SpectateAngle) * 8f);
            Cam.transform.position = pos;
            Cam.transform.rotation = Quaternion.LookRotation(center + Vector3.up - pos);
        }

        private static readonly List<Hider> emptyHiders = new List<Hider>();

        private void WriteOwnerState()
        {
            if (OwnAvatar == null) return;
            if (IsHunter)
            {
                if (LocalHunter == null) return;
                OwnAvatar.Pos.Value = LocalHunter.Position;
                OwnAvatar.Yaw.Value = LocalHunter.BodyYaw;
                OwnAvatar.LookYaw.Value = LocalHunter.Yaw;
                OwnAvatar.Pitch.Value = LocalHunter.Pitch;
                OwnAvatar.Speed.Value = LocalHunter.Speed;
                OwnAvatar.Pose.Value = (byte)(LocalHunter.Aiming ? PoseName.Aim : PoseName.Stand);
                OwnAvatar.Climbing.Value = LocalHunter.Climbing;
                OwnAvatar.Aiming.Value = LocalHunter.Aiming;
                OwnAvatar.AimPitch.Value = LocalHunter.Pitch;
                OwnAvatar.Reloading.Value = LocalHunter.Reloading;
            }
            else
            {
                OwnAvatar.Pos.Value = LocalPlayer.Position;
                OwnAvatar.Yaw.Value = LocalPlayer.BodyYaw;
                OwnAvatar.LookYaw.Value = LocalPlayer.Yaw;
                OwnAvatar.Pitch.Value = LocalPlayer.Pitch;
                OwnAvatar.Speed.Value = LocalPlayer.Speed;
                OwnAvatar.Pose.Value = (byte)PlayerCharacter.GetPose();
                OwnAvatar.Climbing.Value = LocalPlayer.Climbing;
                OwnAvatar.InPaintMode.Value = LocalPlayer.PaintMode;
            }
        }

        private void FlushPaint()
        {
            if (OwnAvatar == null || IsHunter || paintWriter.OpCount == 0)
            {
                if (paintWriter.OpCount > 0) paintWriter.Reset();
                return;
            }
            // Pack the queued ops into whole-op batches: a busy stroke can easily produce more
            // than one RPC's worth of bytes in 1/8 s, and dropping the overflow made remote
            // players miss parts of the paint job.
            paintWriter.TakeBatches(GameConfig.MpMaxPaintBatch, paintBatches);
            for (int i = 0; i < paintBatches.Count; i++)
                OwnAvatar.SubmitPaintOpsServerRpc(paintBatches[i]);
            paintBatches.Clear();
        }

        private void CleanupStaleVisuals()
        {
            if (remoteHiders.Count == 0) return;
            staleVisuals.Clear();
            foreach (KeyValuePair<ulong, Character> pair in remoteHiders)
            {
                bool present = false;
                for (int i = 0; i < PlayerAvatar.All.Count; i++)
                {
                    if (PlayerAvatar.All[i].NetworkObjectId == pair.Key)
                    {
                        present = true;
                        break;
                    }
                }
                if (!present) staleVisuals.Add(pair.Key);
            }
            for (int i = 0; i < staleVisuals.Count; i++)
            {
                ulong id = staleVisuals[i];
                if (remoteHiders.TryGetValue(id, out Character orphan) && orphan != null && orphan.Root != null)
                    Destroy(orphan.Root);
                remoteHiders.Remove(id);
                interp.Remove(id);
                spectateSubjects.Remove(id);
                remoteSteps.Remove(id);
            }
            staleVisuals.Clear();
        }

        private void RemoteFootstep(PlayerAvatar avatar, Vector3 pos, float speed, bool climbing, bool hunter, float dt)
        {
            ulong id = avatar.NetworkObjectId;
            remoteSteps.TryGetValue(id, out float accum);
            if (speed > 0.45f && !climbing)
            {
                accum += speed * dt;
                float stride = hunter ? 0.9f : 0.74f;
                if (accum >= stride)
                {
                    accum = 0f;
                    string surface = World != null ? World.SurfaceAt(pos.x, pos.z) : "wood";
                    if (hunter)
                    {
                        if (Audio == null || Cam == null) return;
                        Vector3 to = pos - Cam.transform.position;
                        to.y = 0f;
                        float dist = to.magnitude;
                        float pan = dist > 0.01f ? Vector3.Dot(to / dist, Cam.transform.right) : 0f;
                        Audio.SeekerFootstep(dist, surface, pan);
                    }
                    else
                    {
                        Audio?.HiderStep(pos, 0.8f, surface);
                    }
                }
            }
            else
            {
                accum = 0f;
            }
            remoteSteps[id] = accum;
        }

        private void BindRemoteVisuals(float dt)
        {
            CleanupStaleVisuals();
            foreach (PlayerAvatar avatar in PlayerAvatar.All)
            {
                if (avatar.IsOwner) continue;
                if (!avatar.IsHunter)
                {
                    Character visual;
                    if (!remoteHiders.TryGetValue(avatar.NetworkObjectId, out visual))
                    {
                        visual = new Character((int)GameConfig.PlayerAtlasSize, Materials.WeaveNormal, Materials, GameConfig.PlayerCharacterScale);
                        visual.Root.transform.SetParent(WorldRoot, false);
                        remoteHiders[avatar.NetworkObjectId] = visual;
                        avatar.HiderVisual = visual;
                        avatar.FlushPendingPaint();
                    }
                    Interp(avatar, dt, out Vector3 pos, out float yaw, out float pitch);
                    visual.Root.transform.position = pos;
                    visual.Root.transform.rotation = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);
                    PoseName pose = avatar.Alive.Value ? (PoseName)avatar.Pose.Value : PoseName.Lie;
                    if (visual.GetPose() != pose) visual.SetPose(pose);
                    visual.SetShadowVisible(!avatar.Climbing.Value);
                    visual.Update(dt, avatar.Speed.Value, Time.time);
                    bool hiddenFromHunter = IsHunter && Phase == RoundState.PhasePrep;
                    if (visual.Root.activeSelf == hiddenFromHunter) visual.Root.SetActive(!hiddenFromHunter);
                    if (!avatar.Alive.Value)
                    {
                        visual.Root.transform.position = pos + Vector3.down * 0.1f;
                    }
                    if (avatar.Alive.Value) RemoteFootstep(avatar, pos, avatar.Speed.Value, avatar.Climbing.Value, false, dt);
                }
                if (avatar.IsHunter && SeekerVisual != null)
                {
                    // The one hunter in the room is drawn through the seeker rig on every peer.
                    Interp(avatar, dt, out Vector3 pos, out float yaw, out float pitch);
                    SeekerVisual.Position = pos;
                    SeekerVisual.Yaw = yaw;
                    SeekerVisual.SetClimbing(avatar.Climbing.Value);
                    SeekerVisual.SetAim(avatar.Aiming.Value, avatar.AimPitch.Value);
                    SeekerVisual.SetReloading(avatar.Reloading.Value);
                    if (!SeekerVisual.Root.activeSelf) SeekerVisual.Possess(pos, yaw);
                    if (!IsHunter)
                    {
                        SeekerVisual.UpdateVisualOnly(dt, avatar.Speed.Value);
                        RemoteFootstep(avatar, pos, avatar.Speed.Value, avatar.Climbing.Value, true, dt);
                    }
                }
            }
        }

        private void Interp(PlayerAvatar avatar, float dt, out Vector3 pos, out float yaw, out float pitch)
        {
            InterpState state;
            if (!interp.TryGetValue(avatar.NetworkObjectId, out state))
            {
                state = new InterpState();
                interp[avatar.NetworkObjectId] = state;
            }
            Vector3 targetPos = avatar.Pos.Value;
            float targetYaw = avatar.Yaw.Value;
            if (!state.Init)
            {
                state.Init = true;
                state.Pos = targetPos;
                state.Yaw = targetYaw;
                state.LookYaw = avatar.LookYaw.Value;
                state.Pitch = avatar.Pitch.Value;
            }
            float k = 1f - Mathf.Exp(-12f * dt);
            if ((state.Pos - targetPos).sqrMagnitude > 400f) state.Pos = targetPos;
            state.Pos = Vector3.Lerp(state.Pos, targetPos, k);
            state.Yaw = Mathf.LerpAngle(state.Yaw * Mathf.Rad2Deg, targetYaw * Mathf.Rad2Deg, k) * Mathf.Deg2Rad;
            state.LookYaw = Mathf.LerpAngle(state.LookYaw * Mathf.Rad2Deg, avatar.LookYaw.Value * Mathf.Rad2Deg, k) * Mathf.Deg2Rad;
            state.Pitch = Mathf.Lerp(state.Pitch, avatar.Pitch.Value, k);
            pos = state.Pos;
            yaw = state.Yaw;
            pitch = state.Pitch;
        }

        /// <summary>The hunter's own client sends fire requests; everyone renders confirmed shots.</summary>
        public void RequestFire()
        {
            if (!IsHunter || OwnAvatar == null || Phase != RoundState.PhaseHunt) return;
            if (LocalHunter == null) return;
            RoundState round = RoundState.Instance;
            if (round == null) return;
            // The server owns both the magazine and the reload clock; never let the locally
            // mirrored reload animation veto a shot the server would accept.
            if (round.HunterReloading.Value) return;
            if (round.HunterAmmo.Value <= 0) { Audio?.Empty(); return; }
            if (Time.unscaledTime - lastFireRequest < 0.45f) return;
            lastFireRequest = Time.unscaledTime;
            Ray ray = Cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            Vector3 dir = ray.direction.normalized;
            OwnAvatar.FireServerRpc(ray.origin, dir);
            Audio.Shot();
            LocalHunter.Pitch = Mathf.Clamp(LocalHunter.Pitch - 0.016f, -0.55f, 0.95f);
        }

        /// <summary>The reload button asks the server; the magazine refills when the timer ends there.</summary>
        public void RequestReload()
        {
            if (!IsHunter || OwnAvatar == null || Phase != RoundState.PhaseHunt) return;
            RoundState round = RoundState.Instance;
            if (round == null || round.HunterReloading.Value) return;
            if (round.HunterAmmo.Value >= GameConfig.MpHunterAmmo) return;
            OwnAvatar.ReloadServerRpc();
        }

        public void OnShotFired(ulong shooterNetId, Vector3 origin, Vector3 endpoint, ulong victimNetId, bool kill)
        {
            bool ownShot = OwnAvatar != null && shooterNetId == OwnAvatar.NetworkObjectId;
            if (!ownShot) Audio?.ShotAt(origin);
            if (SeekerVisual != null)
            {
                SeekerVisual.Kick(0.055f);
                SeekerVisual.SetRifleTarget(endpoint);
                SeekerVisual.ShotVisual(endpoint);
            }
            foreach (PlayerAvatar avatar in PlayerAvatar.All)
            {
                if (avatar.NetworkObjectId != victimNetId) continue;
                // Skip if the shot already ended the round and the scoreboard is up; otherwise the
                // caught banner and spectate state would be drawn on top of the results screen.
                if (avatar.IsOwner && !avatar.IsHunter && Phase == RoundState.PhaseHunt) EnterCaught();
            }
            if (kill && IsHunter)
            {
                Ui?.HitMarker();
                Ui?.ShowToast("HIDER FOUND", 1.8f);
            }
            else if (kill && Watching && watcher.Current != null && watcher.Current.Kind == SpectateKind.Hunter)
            {
                Ui?.HitMarker();
            }
        }

        private Spectator EnsureSpectator()
        {
            if (watcher == null && Cam != null && Query != null)
            {
                watcher = new Spectator(Cam, Query);
                watcher.OnCut = () => World?.Update(0f);
            }
            return watcher;
        }

        /// <summary>A living hider steps out of their own view to follow the hunter or another hider.</summary>
        public void BeginWatch()
        {
            if (IsHunter || Caught || Watching || OwnAvatar == null || Phase != RoundState.PhaseHunt) return;
            if (LocalPlayer == null || LocalPlayer.PaintMode) return;
            Spectator spec = EnsureSpectator();
            if (spec == null) return;
            SyncSpectateSubjects();
            if (!spec.Begin())
            {
                Ui?.ShowToast("NOBODY TO WATCH YET", 1.4f);
                return;
            }
            LocalPlayer.CancelStroke();
            Ui?.SetWatching(true, true);
            spec.Update(0f);
            PushWatchUi();
        }

        public void EndWatch()
        {
            if (!Watching || Caught) return;
            watcher.End();
            Ui?.SetWatching(false, false);
            if (LocalPlayer == null) return;
            LocalPlayer.Suspended = false;
            LocalPlayer.SnapCamera();
            World?.Update(0f);
        }

        public void CycleWatch(int direction)
        {
            if (Watching) watcher.Cycle(direction);
        }

        /// <summary>A caught hider keeps playing as a spectator and cannot return to their body.</summary>
        private void EnterCaught()
        {
            if (Phase != RoundState.PhaseHunt) return;
            Caught = true;
            Ui?.OnPaintDone?.Invoke();
            Ui?.SetWatchAvailable(false);
            LocalPlayer?.CancelStroke();
            if (PlayerCharacter != null)
            {
                PlayerCharacter.SetPose(PoseName.Lie);
                PlayerCharacter.SetShadowVisible(true);
            }
            Ui?.ShowToast("CAUGHT  ·  SPECTATING", 2.4f);
            Ui?.SetSpectating(true);
            Audio?.Lose();
            Spectator spec = EnsureSpectator();
            if (spec == null) return;
            SyncSpectateSubjects();
            if (spec.Active || spec.Begin()) Ui?.SetWatching(true, false);
            PushWatchUi();
        }

        private void UpdateSpectate(float dt)
        {
            if (!Caught && !Watching) return;
            Spectator spec = EnsureSpectator();
            if (spec == null) return;
            SyncSpectateSubjects();
            if (Caught && !spec.Active && spec.Begin()) Ui?.SetWatching(true, false);
            if (spec.Active && spec.Update(dt)) PushWatchUi();
            else if (Caught) OrbitArena(dt);
        }

        /// <summary>Refreshes the roster from the replicated avatars: the hunter first, then living hiders by slot.</summary>
        private void SyncSpectateSubjects()
        {
            Spectator spec = EnsureSpectator();
            if (spec == null) return;
            spec.Roster.Clear();
            foreach (PlayerAvatar avatar in PlayerAvatar.All)
            {
                if (avatar.IsOwner) continue;
                bool hunter = avatar.IsHunter;
                if (!hunter && !avatar.Alive.Value) continue;
                ulong id = avatar.NetworkObjectId;
                if (!interp.TryGetValue(id, out InterpState state) || !state.Init) continue;
                if (!spectateSubjects.TryGetValue(id, out MpSubject subject))
                {
                    subject = new MpSubject { Key = id };
                    spectateSubjects[id] = subject;
                }
                subject.Kind = hunter ? SpectateKind.Hunter : SpectateKind.Hider;
                subject.Order = hunter ? -1 : Mathf.Max(0, avatar.Slot.Value);
                subject.Position = state.Pos;
                subject.Yaw = state.LookYaw;
                subject.Pitch = state.Pitch;
                subject.Aiming = hunter && avatar.Aiming.Value;
                subject.Climbing = avatar.Climbing.Value;
                subject.Painting = !hunter && avatar.InPaintMode.Value;
                subject.Height = !hunter && avatar.HiderVisual != null ? avatar.HiderVisual.GetHeight() : 1f;
                if (!subject.Named || !avatar.DisplayName.Value.Equals(subject.RawName))
                {
                    subject.RawName = avatar.DisplayName.Value;
                    string label = subject.RawName.ToString().Trim();
                    if (label.Length == 0) label = hunter ? "THE HUNTER" : "HIDER " + (subject.Order + 1);
                    subject.Name = label.ToUpperInvariant();
                    subject.Named = true;
                }
                spec.Roster.Add(subject);
            }
            spec.Roster.Sort(SubjectOrder);
        }

        private void PushWatchUi()
        {
            Spectator spec = watcher;
            if (Ui == null || spec == null || spec.Current == null) return;
            Ui.SetWatchTarget(spec.Current, spec.Index, spec.Count);
            bool close = false;
            if (!Caught && LocalPlayer != null)
            {
                for (int i = 0; i < spec.Roster.Count && !close; i++)
                {
                    SpectateSubject s = spec.Roster[i];
                    close = s.Kind == SpectateKind.Hunter && MathX.HorizontalDistance(s.Position, LocalPlayer.Position) < GameConfig.SpectateWarnDistance;
                }
            }
            Ui.SetWatchWarning(close);
        }

        private void ResetSpectate()
        {
            if (watcher != null) watcher.End();
            spectateSubjects.Clear();
            Ui?.SetWatching(false, false);
            Ui?.SetWatchAvailable(false);
            Ui?.SetSpectating(false);
            if (LocalPlayer != null) LocalPlayer.Suspended = false;
        }

        /// <summary>Full teardown when the session ends or the player leaves.</summary>
        public void Teardown()
        {
            ResetSpectate();
            watcher = null;
            foreach (KeyValuePair<ulong, Character> pair in remoteHiders)
                if (pair.Value != null && pair.Value.Root != null) Destroy(pair.Value.Root);
            remoteHiders.Clear();
            interp.Clear();
            remoteSteps.Clear();
            paintWriter.Reset();
            paintBatches.Clear();
            if (PlayerCharacter != null) PlayerCharacter.Paint.OnPaintOp = null;
            if (LocalHunter != null) LocalHunter.OnFireRequest = null;
            OwnAvatar = null;
            Active = false;
            RoundRunning = false;
            Caught = false;
            appliedPhase = 255;
            networkObjectsSpawned = false;
            spawnedFor.Clear();
            slotsAssigned = 0;
            startCountdown = -1f;
            loadingElapsed = 0f;
            blend = 0f;
            blendTimer = 0f;
            reloadAudioPlayed = false;
            lastFireRequest = -99f;
            Phase = RoundState.PhaseLoading;
            if (Touch != null && !Touch.IsMobile && LocalPlayer != null) LocalPlayer.SetCursorLocked(false);
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
                NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
            }
        }
    }
}
