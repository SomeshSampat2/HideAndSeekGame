using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace ChromaHide
{
    public class GameManager : MonoBehaviour
    {
        public GameState State = GameState.Boot;
        public PlayerRole Role = PlayerRole.Hider;
        public LevelId Level = LevelId.Mansion;
        private LevelDefinition LevelDef = LevelCatalog.Mansion;

        private Camera cam;
        private Transform worldRoot;
        private MaterialLibrary materials;
        private ILevelWorld world;
        private WorldQuery query;
        private Character playerCharacter;
        private PlayerController player;
        private Seeker seeker;
        private HunterController hunter;
        private readonly List<Hider> hiders = new List<Hider>();
        private UIRoot ui;
        private TouchInput touch;
        private AudioEngine audio;
        private AdManager ads;

        // ---- Multiplayer wiring ----
        private MultiplayerGameMode mp;
        public bool MultiplayerActive => mp != null && mp.Active;

        /// <summary>
        /// Hands the scene's live objects to the multiplayer orchestrator. Solo state is left
        /// intact; while the mode is active the solo round simulation is bypassed in Update.
        /// </summary>
        public MultiplayerGameMode EnableMultiplayer()
        {
            if (mp == null) mp = gameObject.AddComponent<MultiplayerGameMode>();
            mp.Cam = cam;
            mp.World = world;
            mp.Query = query;
            mp.Materials = materials;
            mp.WorldRoot = worldRoot;
            mp.PlayerCharacter = playerCharacter;
            mp.LocalPlayer = player;
            mp.SeekerVisual = seeker;
            mp.LocalHunter = hunter;
            mp.Ui = ui;
            mp.Touch = touch;
            mp.Audio = audio;
            mp.Active = true;
            return mp;
        }

        public void DisableMultiplayer()
        {
            if (mp == null || !mp.Active) return;
            mp.Teardown();
            if (State != GameState.Menu) ToMenu();
        }
        private Volume volume;
        private Bloom bloom;
        private Vignette vignette;
        private FilmGrain grain;
        private ColorAdjustments colorAdjustments;
        private WhiteBalance whiteBalance;
        private LiftGammaGain liftGammaGain;
        private ReflectionProbe probe;
        private ParticleSystem footstepPuffs;
        private readonly Camouflage camo = new Camouflage();

        private float phaseTime;
        private float phaseTotal;
        private float menuAngle = 0.7f;
        private float blendTimer;
        private float blend;
        private float closeCallTimer;
        private float caughtTimer;
        private float huntStartTime;
        private float alertCooldown;
        private bool paintOpen;
        private bool photoMode;
        private bool watching;
        private Spectator spectator;
        private SpectateSubject seekerSubject;
        private bool watchDemo;
        private bool debugBlind;
        private readonly List<SpectateSubject> watchExtras = new List<SpectateSubject>();
        private GameState resumeState = GameState.Prep;
        private bool transitioning;
        private bool hunterVictoryPending;
        private float hunterVictoryTimer;
        private int hunterShots;
        private int hunterHits;
        private int hunterFound;
        private readonly HashSet<PoseName> posesUsed = new HashSet<PoseName>();
        private float bestBlend;
        private int closeCalls;
        private QualityLevel quality = QualityLevel.Balanced;
        private bool atmosphere = true;
        private float volumeValue = 0.8f;
        private float sensitivity = 1f;
        private bool invert;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.vSyncCount = 0;
            Role = PlayerPrefs.GetInt(GameConfig.RoleKey, 0) == 1 ? PlayerRole.Hunter : PlayerRole.Hider;
            Level = LevelCatalog.Sanitize(PlayerPrefs.GetInt(GameConfig.LevelKey, 0));
            if (HasArg("-toymaker")) Level = LevelId.Toymaker;
            if (HasArg("-mansion")) Level = LevelId.Mansion;
            LevelDef = LevelCatalog.Get(Level);
            volumeValue = PlayerPrefs.GetFloat("chroma-volume", 0.8f);
            sensitivity = PlayerPrefs.GetFloat("chroma-sensitivity", 1f);
            invert = PlayerPrefs.GetInt("chroma-invert", 0) == 1;
            atmosphere = PlayerPrefs.GetInt("chroma-atmosphere", 1) == 1;
            quality = PlayerPrefs.HasKey("chroma-quality") ? (QualityLevel)PlayerPrefs.GetInt("chroma-quality", 1) : (SystemInfo.systemMemorySize < 4500 ? QualityLevel.Low : QualityLevel.Balanced);
            if (HasArg("-qualityhigh")) quality = QualityLevel.High;
        }

        private void Start()
        {
            if (HasArg("-bootcapture")) StartCoroutine(BootCaptureRoutine());
            StartCoroutine(SetupRoutine());
        }

        private IEnumerator BootCaptureRoutine()
        {
            yield return new WaitForSecondsRealtime(0.8f);
            ScreenCapture.CaptureScreenshot("/tmp/chroma-loading-boot.png");
            yield return new WaitForSecondsRealtime(0.8f);
            Application.Quit();
        }

        private IEnumerator SetupRoutine()
        {
            touch = gameObject.AddComponent<TouchInput>();
            touch.Sensitivity = sensitivity;
            touch.InvertY = invert;

            ads = AdManager.Ensure();
            ads.Init();

            ui = gameObject.AddComponent<UIRoot>();
            ui.Build();
            ui.SetLoading(0.04f, LevelDef.LoadingLine);
            Debug.Log("[ChromaHide] UI built");
            yield return null;

            materials = new MaterialLibrary();
            Debug.Log("[ChromaHide] materials built");
            ui.SetLoading(0.16f, Level == LevelId.Toymaker ? "Sawing the workbenches…" : "Polishing the marble…");
            yield return null;

            worldRoot = new GameObject(LevelDef.Name).transform;
            world = LevelCatalog.Create(Level, materials, worldRoot);
            world.Build();
            query = new WorldQuery();
            Debug.Log("[ChromaHide] " + LevelDef.Id + " built, colliders=" + world.GetColliders().Count);
            ui.SetLoading(0.42f, Level == LevelId.Toymaker ? "Sorting the toy blocks…" : "Hanging the portraits…");
            yield return null;

            SetupCamera();
            LogWinding();
            SetupPostProcessing();
            ui.SetLoading(0.56f, "Waking " + LevelDef.SeekerName + "…");
            yield return null;

            playerCharacter = new Character(1024, materials.WeaveNormal, materials, GameConfig.PlayerCharacterScale);
            playerCharacter.Root.transform.SetParent(worldRoot, false);
            playerCharacter.Root.transform.position = world.GetPlayerSpawn();
            player = new PlayerController(cam, playerCharacter, touch, query, world.GetColliders(), world.SurfaceAt);
            player.OnFootstep = surface =>
            {
                audio.Footstep(surface);
                FootstepPuff(player.Position, surface);
            };
            player.OnEyedropper = SampleScreenColor;
            player.OnStrokeStart = () => audio.BrushStart();
            player.OnStrokeStop = () => audio.BrushStop();
            player.OnDrip = () => audio.Drip();
            player.OnClimbChanged = on => ui.SetClimbing(on);
            player.Teleport(world.GetPlayerSpawn().x, world.GetPlayerSpawn().z, Mathf.PI);
            playerCharacter.SetPose(PoseName.Stand);
            Debug.Log("[ChromaHide] player rig built root=" + playerCharacter.Root.name + "@" + playerCharacter.Root.transform.position + " active=" + playerCharacter.Root.activeSelf + " mat=" + playerCharacter.Rig.Renderer.sharedMaterials[0].name);

            seeker = new Seeker(worldRoot, world.GetNav(), world.GetColliders(), query, world.GetWaypoints(), materials);
            Debug.Log("[ChromaHide] seeker rig built root=" + seeker.Root.name + "@" + seeker.Root.transform.position + " active=" + seeker.Root.activeSelf + " mat=" + seeker.Rig.Renderer.sharedMaterials[0].name);
            seeker.OnFootstep = distance =>
            {
                Vector3 to = seeker.Position - cam.transform.position;
                to.y = 0f;
                float pan = to.sqrMagnitude > 0.001f ? Vector3.Dot(to.normalized, cam.transform.right) : 0f;
                string surface = world.SurfaceAt(seeker.Position.x, seeker.Position.z);
                float heard = watching ? Vector3.Distance(seeker.Position, cam.transform.position) : distance;
                audio.SeekerFootstep(heard, surface, pan);
                if (distance < 12f) FootstepPuff(seeker.Position, surface);
            };
            seeker.OnAlert = () =>
            {
                if (alertCooldown > 0f) return;
                alertCooldown = 8f;
                audio.Alert();
                ui.ShowToast(LevelDef.SeekerName + " has noticed something.", 2.4f);
            };
            seeker.OnShot = (from, to, hit) =>
            {
                audio.ShotAt(from);
                player.AddShake(hit ? 0.09f : 0.04f);
            };
            seeker.OnCaught = Caught;

            spectator = new Spectator(cam, query);
            spectator.OnCut = () => world.Update(0f);
            seekerSubject = new SpectateSubject { Key = seeker, Kind = SpectateKind.Hunter, Name = LevelDef.SeekerName.ToUpperInvariant() };

            for (int i = 0; i < GameConfig.HiderCount; i++)
            {
                Hider hider = new Hider(worldRoot, world.GetNav(), world.GetColliders(), query, i, materials, world.GetHiderPlans(), world.GetAlternateSpots());
                hider.OnBreath = (pos, loud) => audio.BreathAt(pos, loud);
                hider.OnFootstep = (pos, loud) =>
                {
                    string surface = world.SurfaceAt(pos.x, pos.z);
                    audio.HiderStep(pos, loud, surface);
                    if (loud > 0.25f) FootstepPuff(pos, surface);
                };
                hider.OnBolt = () =>
                {
                    audio.Bolt();
                    ui.ShowToast("A hider bolted for another corner.", 2f);
                };
                hiders.Add(hider);
                hider.ResetForMenu();
            }

            hunter = new HunterController(cam, seeker, touch, query, world.GetColliders(), world.SurfaceAt);
            hunter.OnFootstep = surface =>
            {
                audio.Footstep(surface);
                FootstepPuff(hunter.Position, surface);
            };
            hunter.OnShot = OnHunterShot;
            hunter.OnReload = () => audio.Reload();
            hunter.OnEmpty = () => audio.Empty();
            hunter.OnBump = hider =>
            {
                audio.Bolt();
                ui.ShowToast("You bumped a hider. They are running.", 2f);
            };
            hunter.OnClimbChanged = on => ui.SetClimbing(on);

            Debug.Log("[ChromaHide] characters and AI built");
            audio = new AudioEngine();
            audio.Init(gameObject);
            audio.SetVolume(volumeValue);
            SetupFootstepPuffs();
            Debug.Log("[ChromaHide] audio built");

            ui.SetLoading(0.78f, Level == LevelId.Toymaker ? "Winding the music box…" : "Mixing the waltz…");
            yield return null;

            SetupReflectionProbe();
            WireUi();
            ApplyQuality(quality, false);
            ui.SetLoading(0.9f, Level == LevelId.Toymaker ? "Lighting the workshop lamps…" : "Lighting the candles…");
            yield return null;

            yield return new WaitForSecondsRealtime(0.2f);
            ui.SetLoading(1f, "Ready");
            Debug.Log("[ChromaHide] setup complete");
            yield return new WaitForSecondsRealtime(0.25f);
            ToMenu();
            if (HasArg("-posecheck")) { StartCoroutine(PoseCheckRoutine()); yield break; }
            if (HasArg("-autocapture")) gameObject.AddComponent<AutoCapture>().Game = this;
        }

        /// <summary>Diagnostic (-posecheck): logs each pose's rendered bounds against the floor (y = 0).</summary>
        private IEnumerator PoseCheckRoutine()
        {
            yield return new WaitForSecondsRealtime(0.6f);
            foreach (PoseName pose in Poses.PlayerPoses)
            {
                playerCharacter.SetPose(pose);
                yield return new WaitForSecondsRealtime(1.0f);
                Renderer r = playerCharacter.Rig.Renderer;
                Bounds b = r.bounds;
                CharacterRig rig = playerCharacter.Rig;
                Debug.Log("[ChromaHide] POSE " + pose + " minY=" + b.min.y.ToString("0.000") + " maxY=" + b.max.y.ToString("0.000") + " depthMinZ=" + b.min.z.ToString("0.000") + " depthMaxZ=" + b.max.z.ToString("0.000") + " logicalHeight=" + playerCharacter.GetHeight().ToString("0.000") +
                    " hipsY=" + rig.HipsPivot.position.y.ToString("0.00") + " chestY=" + rig.Bone(2).position.y.ToString("0.00") + " headY=" + rig.Bone(3).position.y.ToString("0.00") +
                    " kneeY=" + rig.Bone(9).position.y.ToString("0.00") + " ankleY=" + rig.Bone(10).position.y.ToString("0.00") + " elbowY=" + rig.Bone(5).position.y.ToString("0.00"));
            }
            Application.Quit();
        }

        private void LogWinding()
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh cm = cube.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] cv = cm.vertices;
            Vector3[] cn = cm.normals;
            int[] ct = cm.triangles;
            float dot = Vector3.Dot(Vector3.Cross(cv[ct[1]] - cv[ct[0]], cv[ct[2]] - cv[ct[0]]), cn[ct[0]]);
            Debug.Log("[ChromaHide] CUBE winding dot=" + dot + " normal=" + cn[ct[0]] + " tri=" + ct[0] + "," + ct[1] + "," + ct[2]);
            Destroy(cube);

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Mesh qm = quad.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] qv = qm.vertices;
            Vector3[] qn = qm.normals;
            int[] qt = qm.triangles;
            float qdot = Vector3.Dot(Vector3.Cross(qv[qt[1]] - qv[qt[0]], qv[qt[2]] - qv[qt[0]]), qn[qt[0]]);
            Debug.Log("[ChromaHide] QUAD winding dot=" + qdot + " normal=" + qn[qt[0]]);
            Destroy(quad);
        }

        private void SetupCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                GameObject go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.015f, 0.014f, 0.013f);
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 90f;
            cam.fieldOfView = 60f;
            cam.allowHDR = true;
            cam.allowMSAA = true;
            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.None;
            data.antialiasingQuality = AntialiasingQuality.High;
            cam.transform.position = new Vector3(0f, 2.2f, -10f);
            cam.transform.rotation = Quaternion.identity;

            GameObject fillGo = new GameObject("Camera Fill");
            fillGo.transform.SetParent(cam.transform, false);
            fillGo.transform.localPosition = new Vector3(0f, 0.15f, 0.6f);
            Light fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = new Color(1f, 0.9f, 0.76f);
            fill.range = 4.2f;
            fill.intensity = 0.38f;
            fill.shadows = LightShadows.None;
        }

        private void SetupFootstepPuffs()
        {
            GameObject go = new GameObject("Footstep Dust");
            go.transform.SetParent(worldRoot, false);
            footstepPuffs = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = footstepPuffs.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.26f, 0.46f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.035f, 0.11f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.022f, 0.055f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, MathX.Tau);
            main.maxParticles = 48;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.012f;
            ParticleSystem.EmissionModule emission = footstepPuffs.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = footstepPuffs.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;
            ParticleSystem.VelocityOverLifetimeModule velocity = footstepPuffs.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.025f, 0.025f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.015f, 0.055f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.025f, 0.025f);
            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = materials.Dust;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.maxParticleSize = 0.05f;
        }

        private void FootstepPuff(Vector3 position, string surface)
        {
            if (footstepPuffs == null) return;
            Color color = surface == "rug"
                ? new Color(0.42f, 0.28f, 0.18f, 0.09f)
                : surface == "wood"
                    ? new Color(0.56f, 0.38f, 0.22f, 0.11f)
                    : new Color(0.78f, 0.74f, 0.66f, 0.13f);
            footstepPuffs.transform.position = position + Vector3.up * 0.045f;
            ParticleSystem.MainModule main = footstepPuffs.main;
            main.startColor = new ParticleSystem.MinMaxGradient(color);
            footstepPuffs.Emit(surface == "rug" ? 1 : 3);
        }

        private void SetupPostProcessing()
        {
            GameObject go = new GameObject("Post Processing");
            go.transform.SetParent(transform, false);
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.profile = profile;

            bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(0.25f);
            bloom.scatter.Override(0.68f);
            bloom.highQualityFiltering.Override(true);

            Tonemapping tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);

            vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.62f);
            vignette.color.Override(new Color(0.02f, 0.015f, 0.01f));

            grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.045f);
            grain.response.Override(0.8f);

            colorAdjustments = profile.Add<ColorAdjustments>(true);
            colorAdjustments.postExposure.Override(Level == LevelId.Toymaker ? 0.12f : 0.56f);
            colorAdjustments.contrast.Override(Level == LevelId.Toymaker ? 15f : 11f);
            colorAdjustments.saturation.Override(Level == LevelId.Toymaker ? 14f : 6f);

            whiteBalance = profile.Add<WhiteBalance>(true);
            whiteBalance.temperature.Override(Level == LevelId.Toymaker ? 6f : 0f);
            whiteBalance.tint.Override(0f);

            liftGammaGain = profile.Add<LiftGammaGain>(true);
            if (Level == LevelId.Toymaker)
            {
                liftGammaGain.lift.Override(new Vector4(0.985f, 1f, 1.035f, 0.01f));
                liftGammaGain.gamma.Override(new Vector4(1.02f, 1f, 0.975f, 0.016f));
                liftGammaGain.gain.Override(new Vector4(1.035f, 1.01f, 0.975f, 0f));
            }
            else
            {
                liftGammaGain.lift.Override(new Vector4(1f, 1f, 1.02f, 0f));
                liftGammaGain.gamma.Override(new Vector4(1f, 1f, 1f, 0f));
                liftGammaGain.gain.Override(new Vector4(1.01f, 1f, 0.99f, 0f));
            }

            SplitToning splitToning = profile.Add<SplitToning>(true);
            splitToning.shadows.Override(Level == LevelId.Toymaker ? new Color(0.44f, 0.52f, 0.72f) : new Color(0.46f, 0.54f, 0.74f));
            splitToning.highlights.Override(Level == LevelId.Toymaker ? new Color(0.68f, 0.56f, 0.4f) : new Color(0.66f, 0.56f, 0.44f));
            splitToning.balance.Override(Level == LevelId.Toymaker ? 0.06f : 0f);
        }

        private void SetupReflectionProbe()
        {
            GameObject go = new GameObject("Reflection Probe");
            go.transform.SetParent(worldRoot, false);
            go.transform.position = new Vector3(0f, 3f, -3f);
            probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.size = new Vector3(36f, 14f, 36f);
            probe.resolution = 128;
            probe.cullingMask = 1 << GameConfig.WorldLayer;
            probe.hdr = true;
            probe.importance = 1;
            probe.RenderProbe();
        }

        private bool LocalIsHunter()
        {
            return MultiplayerActive ? mp.IsHunter : Role == PlayerRole.Hunter;
        }

        private bool HunterControlsActive()
        {
            if (MultiplayerActive) return mp.IsHunter && mp.Phase == RoundState.PhaseHunt;
            return Role == PlayerRole.Hunter && State == GameState.Hunt;
        }

        private void WireUi()
        {
            ui.Touch = touch;
            ui.OnPlay = StartRound;
            ui.OnRole = role =>
            {
                Role = role;
                PlayerPrefs.SetInt(GameConfig.RoleKey, role == PlayerRole.Hunter ? 1 : 0);
                ui.SetRole(role);
                audio.UI();
            };
            ui.OnPause = Pause;
            ui.OnResume = Resume;
            ui.OnRestart = () =>
            {
                ui.HideModals();
                Time.timeScale = 1f;
                StartRound();
            };
            ui.OnQuit = () =>
            {
                ui.HideModals();
                Time.timeScale = 1f;
                ToMenu();
            };
            ui.OnRetry = () =>
            {
                ui.HideModals();
                if (MultiplayerActive)
                {
                    if (MultiplayerSessionManager.Instance != null) MultiplayerSessionManager.Instance.Leave();
                    return;
                }
                StartRound();
            };
            ui.OnMenu = () =>
            {
                ui.HideModals();
                if (MultiplayerActive)
                {
                    if (MultiplayerSessionManager.Instance != null) MultiplayerSessionManager.Instance.Leave();
                    return;
                }
                ToMenu();
            };
            ui.OnMap = selected =>
            {
                LevelId chosen = LevelCatalog.Sanitize((int)selected);
                if (chosen == Level)
                {
                    ui.SetLevel(chosen);
                    audio.UI();
                    return;
                }
                PlayerPrefs.SetInt(GameConfig.LevelKey, (int)chosen);
                PlayerPrefs.Save();
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            };
            ui.OnQuality = q => ApplyQuality(q, true);
            ui.OnVolume = v =>
            {
                volumeValue = v;
                audio.SetVolume(v);
                PlayerPrefs.SetFloat("chroma-volume", v);
            };
            ui.OnSensitivity = v =>
            {
                sensitivity = v;
                touch.Sensitivity = v;
                PlayerPrefs.SetFloat("chroma-sensitivity", v);
            };
            ui.OnInvert = on =>
            {
                invert = on;
                touch.InvertY = on;
                PlayerPrefs.SetInt("chroma-invert", on ? 1 : 0);
            };
            ui.OnAtmosphere = on =>
            {
                atmosphere = on;
                world.SetAtmosphere(on);
                PlayerPrefs.SetInt("chroma-atmosphere", on ? 1 : 0);
            };
            ui.OnPaintOpen = OpenPaint;
            ui.OnPaintDone = ClosePaint;
            ui.OnPaintTurn = () =>
            {
                player.TurnPaintCamera(Mathf.PI);
                audio.UI();
            };
            ui.OnPaintReset = () =>
            {
                playerCharacter.Paint.Reset();
                playerCharacter.Paint.SetColor(ui.EyedropperOn ? playerCharacter.Paint.BrushColor : MathX.Hex("#45C6FF"));
                audio.DripBig();
            };
            ui.OnPaintColor = color => playerCharacter.Paint.SetColor(color);
            ui.OnPaintValue = v => { };
            ui.OnBrushSize = size => playerCharacter.Paint.SetBrushSize(size);
            ui.OnPaintOpacity = v => playerCharacter.Paint.SetOpacity(v);
            ui.OnRoughness = v => playerCharacter.Paint.SetRoughness(v);
            ui.OnMetalness = v => playerCharacter.Paint.SetMetalness(v);
            ui.OnEyedropperToggle = on =>
            {
                player.Eyedropper = on;
                audio.UI();
            };
            ui.OnPoseOpen = () =>
            {
                if ((State != GameState.Prep && State != GameState.Hunt) || Role != PlayerRole.Hider || paintOpen) return;
                ui.ShowPoseWheel(true);
                audio.UI();
            };
            ui.OnPose = pose =>
            {
                if (player.SetPose(pose))
                {
                    ui.SetPose(pose);
                    ui.SetCurrentPose(pose);
                    posesUsed.Add(pose);
                    audio.UI();
                }
                else
                {
                    ui.ShowToast("Not enough room to stand.", 1.6f);
                }
            };
            ui.OnCrouch = ToggleCrouch;
            ui.OnRelease = () =>
            {
                if (LocalIsHunter()) hunter.RequestRelease();
                else player.RequestRelease();
            };
            ui.OnFire = () =>
            {
                if (!HunterControlsActive()) return;
                if (MultiplayerActive) mp.RequestFire();
                else hunter.FireNow(hiders);
            };
            ui.OnReload = () =>
            {
                if (!HunterControlsActive()) return;
                if (MultiplayerActive) mp.RequestReload();
                else hunter.Reload();
            };
            ui.OnAim = aiming =>
            {
                if (!HunterControlsActive()) return;
                hunter.TouchAimLock = aiming;
                hunter.SetAiming(aiming);
                ui.SetAiming(aiming);
            };
            ui.OnWatch = () =>
            {
                audio.UI();
                if (MultiplayerActive) mp.BeginWatch();
                else BeginWatch();
            };
            ui.OnWatchExit = () =>
            {
                audio.UI();
                if (MultiplayerActive) mp.EndWatch();
                else EndWatch(true);
            };
            ui.OnWatchCycle = direction =>
            {
                audio.UI();
                if (MultiplayerActive) mp.CycleWatch(direction);
                else CycleWatch(direction);
            };
            ui.OnPrivacyOptions = () => ads?.ShowPrivacyOptions();

            ui.SetRole(Role);
            ui.SetLevel(Level);
            ui.SetVolume(volumeValue);
            ui.SetSensitivity(sensitivity);
            ui.SetInvert(invert);
            ui.SetAtmosphere(atmosphere);
            ui.SetQuality(quality);
        }

        private void ToMenu()
        {
            EndWatch(false);
            State = GameState.Menu;
            Time.timeScale = 1f;
            player.SetCursorLocked(false);
            player.CancelStroke();
            hunter.SetAiming(false);
            hunter.TouchAimLock = false;
            ui.SetAiming(false);
            audio.BrushStop();
            paintOpen = false;
            ui.ShowPaint(false);
            ui.ShowPoseWheel(false);
            ui.SetState(GameState.Menu);
            ui.SetRole(Role);
            ui.SetBlind(false, 0f);
            ui.SetClimbing(false);
            ui.SetPaintAvailable(false);
            ui.SetWatchAvailable(false);
            ui.SetSpectating(false);
            world.ResetBarrier();
            seeker.Stop();
            hunter.CanFire = false;
            foreach (Hider hider in hiders) hider.ResetForMenu();
            playerCharacter.Root.SetActive(true);
            Debug.Log("[ChromaHide] ToMenu playerRoot=" + playerCharacter.Root.name + "@" + playerCharacter.Root.transform.position + " playerActive=" + playerCharacter.Root.activeSelf + " seekerActive=" + seeker.Root.activeSelf + " seekerPos=" + seeker.Root.transform.position);
            playerCharacter.Root.transform.position = world.GetPlayerSpawn();
            playerCharacter.Root.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            playerCharacter.SetPose(PoseName.Stand);
            playerCharacter.Paint.Reset();
            player.PaintMode = false;
            touch.SetPaintMode(false);
            player.Teleport(world.GetPlayerSpawn().x, world.GetPlayerSpawn().z, Mathf.PI);
            player.ResetCamera();
            audio.PlayPrepMusic();
            ui.ShowToast("", 0.01f);
        }

        private void StartRound()
        {
            if (transitioning) return;
            transitioning = true;
            StartCoroutine(StartRoundRoutine());
        }

        private IEnumerator StartRoundRoutine()
        {
            ui.HideModals();
            ui.SetState(GameState.Boot);
            ui.SetLoading(0.5f, LevelDef.EnteringLine);
            yield return new WaitForSecondsRealtime(0.25f);
            EndWatch(false);
            State = GameState.Prep;
            Time.timeScale = 1f;
            paintOpen = false;
            ui.ShowPaint(false);
            player.ExitPaintMode();
            touch.SetPaintMode(false);
            ui.ShowPoseWheel(false);
            ui.SetState(GameState.Prep);
            ui.SetRole(Role);
            world.ResetBarrier();
            world.SetAtmosphere(atmosphere);
            posesUsed.Clear();
            posesUsed.Add(PoseName.Stand);
            bestBlend = 0f;
            closeCalls = 0;
            blend = 0f;
            hunterShots = 0;
            hunterHits = 0;
            hunterFound = 0;
            hunterVictoryPending = false;
            alertCooldown = 0f;
            closeCallTimer = 0f;
            caughtTimer = 0f;

            if (Role == PlayerRole.Hider)
            {
                phaseTime = GameConfig.PrepTime;
                phaseTotal = GameConfig.PrepTime;
                playerCharacter.Root.SetActive(true);
                playerCharacter.SetPose(PoseName.Stand);
                playerCharacter.Paint.Reset();
                player.Teleport(world.GetPlayerSpawn().x, world.GetPlayerSpawn().z, Mathf.PI);
                player.Pitch = PlayerController.DefaultPitch;
                player.ResetCamera();
                // Desktop players get free mouse-look; touch devices keep their cursor untouched.
                player.SetCursorLocked(!touch.IsMobile);
                seeker.Stop();
                hunter.CanFire = false;
                foreach (Hider hider in hiders) hider.ResetForMenu();
                ui.SetPaintAvailable(true);
                ui.SetBlind(false, 0f);
                ui.SetObjective(Level == LevelId.Toymaker ? "Explore the clutter. Borrow a toy colour. Open the Paint Studio and disappear." : "Explore. Find a surface. Open the Paint Studio and disappear.");
                ui.SetPose(PoseName.Stand);
                ui.SetCurrentPose(PoseName.Stand);
                ui.SetBlend(0f, playerCharacter.Paint.BrushColor);
                ui.SetDanger(0f);
            }
            else
            {
                phaseTime = GameConfig.HunterPrepTime;
                phaseTotal = GameConfig.HunterPrepTime;
                playerCharacter.Root.SetActive(false);
                seeker.Stop();
                // The hunter waits in a sealed room and only enters the arena when the hunt starts.
                hunter.Spawn(HoldingRoom.Spawn, HoldingRoom.SpawnYaw);
                world.Update(0f);
                ui.SetBlind(true, phaseTime);
                hunter.CanFire = false;
                hunter.SetAiming(false);
                hunter.TouchAimLock = false;
                ui.SetAiming(false);
                player.SetCursorLocked(!touch.IsMobile);
                for (int i = 0; i < hiders.Count; i++) hiders[i].Reset(i);
                ui.SetPaintAvailable(false);
                int prepSeconds = Mathf.RoundToInt(GameConfig.HunterPrepTime);
                ui.SetObjective(Level == LevelId.Toymaker
                    ? "The curtain lifts in " + prepSeconds + " seconds. Three hiders are hiding among the toys."
                    : "The doors open in " + prepSeconds + " seconds. Three hiders are painting themselves in.");
                ui.SetAmmo(hunter.MaxAmmo, hunter.MaxAmmo, false);
                ui.SetHiders(GameConfig.HiderCount);
                ui.SetAiming(false);
                ui.SetDanger(0f);
            }

            audio.FadeOutMusic();
            ui.ShowToast(Role == PlayerRole.Hider ? LevelDef.PrepToast : LevelDef.HunterToast, 2.6f);
            transitioning = false;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            alertCooldown = Mathf.Max(0f, alertCooldown - dt);

            if (MultiplayerActive)
            {
                // The network round owns pacing, hits and results; solo simulation is bypassed.
                world.Update(dt);
                Role = mp.IsHunter ? PlayerRole.Hunter : PlayerRole.Hider;
                if (ui.Role != Role) ui.SetRole(Role);
                if (ui.State != State) State = ui.State;
                if (!mp.IsHunter && player.PaintMode) ui.SetPaintTime(mp.CurrentPhaseRemaining);
                HandleMultiplayerKeys();
                return;
            }

            if (State == GameState.Menu)
            {
                UpdateMenu(dt);
                return;
            }

            if (State == GameState.Paused || State == GameState.Results || State == GameState.Boot)
            {
                return;
            }

            if (State == GameState.Caught)
            {
                caughtTimer -= Time.unscaledDeltaTime;
                // Let the slow-motion beat actually play out: dust, fire flicker and breathing keep
                // moving while the camera holds the moment.
                world.Update(dt);
                playerCharacter.Update(dt, 0f, Time.time);
                seeker.UpdateVisualOnly(dt, 0f);
                ui.SetDanger(1f);
                if (caughtTimer <= 0f)
                {
                    Time.timeScale = 1f;
                    ShowResults(false);
                }
                return;
            }

            HandleKeyboard();

            world.Update(dt);
            if (State == GameState.Prep || State == GameState.Hunt)
            {
                phaseTime -= dt;
                if (phaseTime <= 0f)
                {
                    phaseTime = 0f;
                    if (State == GameState.Prep) BeginHunt();
                    else if (State == GameState.Hunt) EndHunt();
                }
            }

            if (State == GameState.Prep || State == GameState.Hunt)
            {
                if (Role == PlayerRole.Hider) UpdateHiderRound(dt);
                else UpdateHunterRound(dt);
                UpdateHud(dt);
            }

            if (hunterVictoryPending)
            {
                hunterVictoryTimer -= dt;
                if (hunterVictoryTimer <= 0f)
                {
                    hunterVictoryPending = false;
                    ShowResults(true);
                }
            }
        }

        private void UpdateMenu(float dt)
        {
            menuAngle += dt * 0.22f;
            Vector3 center = Level == LevelId.Toymaker ? new Vector3(0f, 1.35f, -0.8f) : new Vector3(0f, 1.5f, -4.0f);
            float radius = Level == LevelId.Toymaker ? 6.4f : 5.4f;
            float orbit = Mathf.Sin(menuAngle) * 0.42f;
            Vector3 pos = center + new Vector3(Mathf.Sin(orbit) * radius, 1.0f, Mathf.Cos(orbit) * radius);
            cam.transform.position = MathX.Damp(cam.transform.position, pos, 6f, dt);
            cam.transform.rotation = Quaternion.LookRotation(center - cam.transform.position);
            cam.fieldOfView = MathX.Damp(cam.fieldOfView, 50f, 4f, dt);
            playerCharacter.Update(dt, 0f, Time.time);
            Vector3 viewForward = center - cam.transform.position;
            viewForward.y = 0f;
            if (viewForward.sqrMagnitude < 0.001f) viewForward = Vector3.forward;
            viewForward.Normalize();
            Vector3 screenRight = Vector3.Cross(Vector3.up, viewForward).normalized;
            Vector3 hero = center - viewForward * 1.35f + screenRight * (Level == LevelId.Toymaker ? 1.75f : 1.9f);
            hero.y = 0f;
            playerCharacter.Root.transform.position = hero;
            Vector3 look = cam.transform.position - hero;
            float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
            playerCharacter.Root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (seeker != null) seeker.UpdateVisualOnly(dt, 0f);
            world.Update(dt);
            audio.SetHeartbeat(0f);
        }

        private void UpdateHiderRound(float dt)
        {
            if (!photoMode)
            {
                player.Suspended = watching;
                player.Update(dt);
            }
            if (player.PaintMode) ui.SetPaintTime(phaseTime);

            if (State == GameState.Hunt)
            {
                seeker.Update(dt, debugBlind ? new Vector3(999f, 0f, 999f) : player.Position, player.Speed, playerCharacter, playerCharacter.Paint);
                if (watching) UpdateWatch(dt);
                float proximity = Mathf.Clamp01(1f - seeker.DistanceToPlayer / 12f);
                float danger = Mathf.Max(seeker.Danger, proximity * 0.55f);
                ui.SetDanger(danger);
                audio.SetHeartbeat(danger);

                if (seeker.DistanceToPlayer < 4f && seeker.Suspicion > 0.15f)
                {
                    closeCallTimer -= dt;
                    if (closeCallTimer <= 0f)
                    {
                        closeCallTimer = 7f;
                        closeCalls++;
                        ui.ShowToast("A close call. Hold still.", 1.6f);
                    }
                }
                else
                {
                    closeCallTimer = Mathf.Max(0f, closeCallTimer - dt);
                }

                blendTimer -= dt;
                if (blendTimer <= 0f && !watching)
                {
                    blendTimer = 0.24f;
                    CamoResult result = camo.Evaluate(playerCharacter, playerCharacter.Paint, cam.transform.position, query);
                    // If the third-person camera is jammed against a wall, most samples are
                    // occluded and Evaluate reports a perfect score with almost no coverage.
                    // Ignoring those frames stops the gauge and the rating from spiking to 100%.
                    if (result.Coverage >= 0.3f)
                    {
                        blend = Mathf.Lerp(blend, result.Score, 0.55f);
                        bestBlend = Mathf.Max(bestBlend, blend);
                        ui.SetBlend(blend, playerCharacter.Paint.BrushColor);
                    }
                }
            }
            else
            {
                ui.SetDanger(0f);
                audio.SetHeartbeat(0f);
                blendTimer -= dt;
                if (blendTimer <= 0f)
                {
                    blendTimer = 0.3f;
                    CamoResult result = camo.Evaluate(playerCharacter, playerCharacter.Paint, cam.transform.position, query);
                    if (result.Coverage >= 0.3f)
                    {
                        blend = Mathf.Lerp(blend, result.Score, 0.5f);
                        bestBlend = Mathf.Max(bestBlend, blend);
                        ui.SetBlend(blend, playerCharacter.Paint.BrushColor);
                    }
                }
            }
        }

        private void UpdateHunterRound(float dt)
        {
            hunter.Update(dt, hiders);
            bool huntActive = State == GameState.Hunt;
            Vector3 eye = hunter.Eye;
            Vector3 forward = hunter.Forward;
            foreach (Hider hider in hiders)
            {
                hider.Update(dt, hunter.Position, eye, forward, huntActive);
            }

            if (Time.frameCount % 90 == 0)
                Debug.Log("[ChromaHide] HUNTER pos=" + hunter.Position + " cam=" + cam.transform.position + " aiming=" + hunter.Aiming + " camDist=" + Vector3.Distance(cam.transform.position, hunter.Position) + " playerActive=" + playerCharacter.Root.activeSelf);
            ui.SetAmmo(hunter.Ammo, hunter.MaxAmmo, hunter.Reloading);
            int remaining = 0;
            foreach (Hider hider in hiders) if (hider.Alive) remaining++;
            ui.SetHiders(remaining);
            // Mirror right-mouse aiming too, not only the AIM button, so the crosshair tightens
            // for desktop players as well.
            if (ui.AimHeld != hunter.Aiming) ui.SetAiming(hunter.Aiming);
            ui.SetDanger(hunter.Noise * 0.2f);
            audio.SetHeartbeat(0f);
        }

        private void UpdateHud(float dt)
        {
            ui.SetPhase(State == GameState.Prep ? "PREPARATION" : "THE HUNT", phaseTime, phaseTotal);
            if (Role == PlayerRole.Hunter && State == GameState.Prep) ui.SetBlindTime(phaseTime);
            Vector3 position = photoMode ? cam.transform.position : Role == PlayerRole.Hider ? player.Position : hunter.Position;
            ui.SetRoom(world.ZoneLabelAt(position.x, position.z));
        }

        /// <summary>
        /// Desktop hotkeys that also work while an online round is running. The network round owns
        /// simulation and pausing, so Escape only closes the studio instead of freezing the match.
        /// </summary>
        private void HandleMultiplayerKeys()
        {
            bool hider = Role == PlayerRole.Hider;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape))
            {
                if (ui.PoseWheelOpen) ui.ShowPoseWheel(false);
                else if (paintOpen) ClosePaint();
                else if (State == GameState.Prep || State == GameState.Hunt) ui.ShowToast("ONLINE MATCHES CAN'T BE PAUSED", 1.6f);
            }
            if (State != GameState.Prep && State != GameState.Hunt) return;
            if (hider && mp.Phase == RoundState.PhaseHunt && UnityEngine.Input.GetKeyDown(KeyCode.V))
            {
                if (mp.Watching) mp.EndWatch();
                else mp.BeginWatch();
            }
            if (mp.Watching)
            {
                if (UnityEngine.Input.GetKeyDown(KeyCode.LeftArrow)) mp.CycleWatch(-1);
                if (UnityEngine.Input.GetKeyDown(KeyCode.RightArrow)) mp.CycleWatch(1);
                return;
            }
            if (UnityEngine.Input.GetKeyDown(KeyCode.F) && hider)
            {
                if (paintOpen) ClosePaint();
                else OpenPaint();
            }
            if (UnityEngine.Input.GetKeyDown(KeyCode.R))
            {
                if (hider && !paintOpen) ui.ShowPoseWheel(!ui.PoseWheelOpen);
                else if (!hider) mp.RequestReload();
            }
            if (UnityEngine.Input.GetKeyDown(KeyCode.E) && paintOpen)
            {
                ui.SetEyedropper(!ui.EyedropperOn);
                player.Eyedropper = ui.EyedropperOn;
            }
            if (paintOpen)
            {
                if (UnityEngine.Input.GetKeyDown(KeyCode.LeftBracket))
                {
                    float size = Mathf.Max(0.01f, playerCharacter.Paint.BrushSize - 0.01f);
                    playerCharacter.Paint.SetBrushSize(size);
                    ui.SetBrushSize(size);
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.RightBracket))
                {
                    float size = Mathf.Min(0.3f, playerCharacter.Paint.BrushSize + 0.01f);
                    playerCharacter.Paint.SetBrushSize(size);
                    ui.SetBrushSize(size);
                }
            }
            if (hider && !paintOpen && UnityEngine.Input.GetKeyDown(KeyCode.LeftControl)) ToggleCrouch();
        }

        private void HandleKeyboard()
        {
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape))
            {
                if (ui.PoseWheelOpen)
                {
                    ui.ShowPoseWheel(false);
                }
                else if (paintOpen)
                {
                    ClosePaint();
                }
                else if (State == GameState.Paused)
                {
                    Resume();
                }
                else
                {
                    Pause();
                }
            }

            if (State != GameState.Prep && State != GameState.Hunt) return;

            if (Role == PlayerRole.Hider && State == GameState.Hunt)
            {
                if (UnityEngine.Input.GetKeyDown(KeyCode.V))
                {
                    if (watching) EndWatch(true);
                    else BeginWatch();
                }
                if (watching)
                {
                    if (UnityEngine.Input.GetKeyDown(KeyCode.LeftArrow)) CycleWatch(-1);
                    if (UnityEngine.Input.GetKeyDown(KeyCode.RightArrow)) CycleWatch(1);
                    return;
                }
            }

            if (UnityEngine.Input.GetKeyDown(KeyCode.F) && Role == PlayerRole.Hider)
            {
                if (paintOpen) ClosePaint();
                else OpenPaint();
            }
            if (UnityEngine.Input.GetKeyDown(KeyCode.R) && Role == PlayerRole.Hider && !paintOpen)
            {
                ui.ShowPoseWheel(!ui.PoseWheelOpen);
            }
            if (UnityEngine.Input.GetKeyDown(KeyCode.E) && paintOpen)
            {
                ui.SetEyedropper(!ui.EyedropperOn);
                player.Eyedropper = ui.EyedropperOn;
            }
            if (paintOpen)
            {
                if (UnityEngine.Input.GetKeyDown(KeyCode.LeftBracket))
                {
                    float size = Mathf.Max(0.01f, playerCharacter.Paint.BrushSize - 0.01f);
                    playerCharacter.Paint.SetBrushSize(size);
                    ui.SetBrushSize(size);
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.RightBracket))
                {
                    float size = Mathf.Min(0.3f, playerCharacter.Paint.BrushSize + 0.01f);
                    playerCharacter.Paint.SetBrushSize(size);
                    ui.SetBrushSize(size);
                }
            }
            if (Role == PlayerRole.Hider && !paintOpen && UnityEngine.Input.GetKeyDown(KeyCode.LeftControl))
            {
                ToggleCrouch();
            }
            if (Role == PlayerRole.Hunter && State == GameState.Hunt && UnityEngine.Input.GetKeyDown(KeyCode.R))
            {
                if (MultiplayerActive) mp.RequestReload();
                else hunter.Reload();
            }
        }

        private bool CanWatch()
        {
            return !MultiplayerActive && Role == PlayerRole.Hider && State == GameState.Hunt && !paintOpen && !photoMode;
        }

        private void BeginWatch()
        {
            if (watching || !CanWatch()) return;
            RefreshWatchRoster();
            if (!spectator.Begin(seekerSubject)) return;
            watching = true;
            player.Suspended = true;
            player.CancelStroke();
            ui.SetWatching(true, true);
            UpdateWatch(0f);
        }

        private void EndWatch(bool restoreCamera)
        {
            if (!watching) return;
            watching = false;
            watchDemo = false;
            spectator.End();
            player.Suspended = false;
            ui.SetWatching(false, false);
            if (!restoreCamera) return;
            player.SnapCamera();
            world.Update(0f);
        }

        private void CycleWatch(int direction)
        {
            if (watching) spectator.Cycle(direction);
        }

        private void UpdateWatch(float dt)
        {
            RefreshWatchRoster();
            if (spectator.Update(dt)) ui.SetWatchTarget(spectator.Current, spectator.Index, spectator.Count);
            ui.SetWatchWarning(seeker.DistanceToPlayer < GameConfig.SpectateWarnDistance);
        }

        /// <summary>The Curator is the only hunter in a solo round; his view mirrors what a hunter's camera would show.</summary>
        private void RefreshWatchRoster()
        {
            bool aiming = seeker.State == SeekerState.Aim;
            float pitch = 0.1f;
            if (aiming)
            {
                Vector3 to = player.Position + Vector3.up * GameConfig.PlayerChestHeight - (seeker.Position + Vector3.up * GameConfig.SeekerEyeHeight);
                pitch = Mathf.Atan2(-to.y, Mathf.Max(0.01f, Mathf.Sqrt(to.x * to.x + to.z * to.z)));
            }
            seekerSubject.Position = seeker.Position;
            seekerSubject.Yaw = seeker.Yaw;
            seekerSubject.Pitch = pitch;
            seekerSubject.Aiming = aiming;
            spectator.Roster.Clear();
            spectator.Roster.Add(seekerSubject);
            if (!watchDemo) return;
            for (int i = 0; i < watchExtras.Count; i++)
            {
                SpectateSubject extra = watchExtras[i];
                Hider hider = (Hider)extra.Key;
                hider.Character.Update(Time.deltaTime, 0f, Time.time);
                extra.Position = hider.Position;
                extra.Yaw = hider.Yaw;
                extra.Height = hider.Character.GetHeight();
                spectator.Roster.Add(extra);
            }
        }

        private void ToggleCrouch()
        {
            if (Role != PlayerRole.Hider || paintOpen) return;
            PoseName pose = playerCharacter.GetPose();
            PoseName target = pose == PoseName.Stand ? PoseName.Crouch : PoseName.Stand;
            if (player.SetPose(target))
            {
                ui.SetPose(target);
                ui.SetCurrentPose(target);
                posesUsed.Add(target);
            }
        }

        private void OpenPaint()
        {
            if (Role != PlayerRole.Hider || (State != GameState.Prep && State != GameState.Hunt) || paintOpen) return;
            EndWatch(false);
            paintOpen = true;
            player.SetCursorLocked(false);
            player.EnterPaintMode();
            ui.ShowPaint(true);
            ui.SetPaintPhase(State == GameState.Hunt);
            ui.SetPaintTime(phaseTime);
            ui.SetPaintColor(playerCharacter.Paint.BrushColor);
            ui.SetBrushSize(playerCharacter.Paint.BrushSize);
            audio.DuckMusic(0.55f);
            audio.UI();
        }

        private void ClosePaint()
        {
            if (!paintOpen) return;
            paintOpen = false;
            player.ExitPaintMode();
            ui.ShowPaint(false);
            ui.SetEyedropper(false);
            player.Eyedropper = false;
            audio.DuckMusic(1f);
            audio.BrushStop();
            audio.UI();
            bool roundLive = State == GameState.Prep || State == GameState.Hunt;
            bool caughtOnline = MultiplayerActive && mp.Caught;
            if (!touch.IsMobile && roundLive && !watching && !caughtOnline) player.SetCursorLocked(true);
        }

        private void Pause()
        {
            if (MultiplayerActive)
            {
                ui.ShowToast("ONLINE MATCHES CAN'T BE PAUSED", 1.8f);
                return;
            }
            if (State != GameState.Prep && State != GameState.Hunt) return;
            resumeState = State;
            State = GameState.Paused;
            Time.timeScale = 0f;
            ui.SetState(GameState.Paused);
            player.CancelStroke();
            audio.BrushStop();
            audio.DuckMusic(0.4f);
            audio.UI();
            player.SetCursorLocked(false);
        }

        private void Resume()
        {
            if (State != GameState.Paused) return;
            State = resumeState;
            Time.timeScale = 1f;
            ui.SetState(State);
            ui.ShowPaint(paintOpen);
            audio.DuckMusic(paintOpen ? 0.55f : 1f);
            audio.UI();
            if (!touch.IsMobile && !paintOpen) player.SetCursorLocked(true);
        }

        private void BeginHunt()
        {
            State = GameState.Hunt;
            phaseTime = Role == PlayerRole.Hider ? GameConfig.HuntTime : GameConfig.HunterHuntTime;
            phaseTotal = phaseTime;
            huntStartTime = Time.time;
            world.RemoveBarrier();
            audio.PlayHuntMusic();
            ui.SetState(GameState.Hunt);
            ui.SetPhase("THE HUNT", phaseTime, phaseTotal);
            if (Role == PlayerRole.Hider)
            {
                seeker.Start(world.GetSeekerSpawn(), Mathf.PI);
                ui.SetPaintAvailable(true);
                ui.SetWatchAvailable(true);
                ui.SetObjective("Hold still. Watch the lantern. Paint if you still need to.");
                if (paintOpen)
                {
                    ui.ShowPaint(true);
                    ui.SetPaintPhase(true);
                    ui.SetPaintTime(phaseTime);
                }
                else
                {
                    ui.ShowToast("THE DOORS OPEN  ·  THE STUDIO STAYS OPEN", 2.8f);
                }
                audio.Alarm();
            }
            else
            {
                ui.SetBlind(false, 0f);
                hunter.Spawn(world.GetHunterSpawn(), Mathf.PI);
                world.Update(0f);
                hunter.CanFire = true;
                foreach (Hider hider in hiders) hider.BeginHunt();
                ui.SetObjective("Find three painted hiders. Six rounds. Make them count.");
                ui.ShowToast("THE DOORS OPEN  ·  THE HUNT BEGINS", 2.4f);
                audio.Alarm();
            }
        }

        private void EndHunt()
        {
            if (Role == PlayerRole.Hider) ShowResults(true);
            else ShowResults(hunterFound >= GameConfig.HiderCount);
        }

        private void Caught()
        {
            if (State != GameState.Hunt) return;
            if (paintOpen) ClosePaint();
            EndWatch(true);
            ui.SetWatchAvailable(false);
            State = GameState.Caught;
            caughtTimer = 1.6f;
            Time.timeScale = 0.35f;
            player.AddShake(0.16f);
            audio.StopMusic();
            ui.ShowToast("CAUGHT", 2f);
            ui.SetDanger(1f);
        }

        private void OnHunterShot(HunterShot shot)
        {
            hunterShots++;
            audio.Shot();
            if (shot.Hit != null)
            {
                hunterHits++;
                ui.HitMarker();
                if (shot.Hit.Hit())
                {
                    hunterFound++;
                    audio.Alarm();
                    ui.ShowToast("HIDER FOUND", 1.8f);
                    ui.SetHiders(GameConfig.HiderCount - hunterFound);
                    if (hunterFound >= GameConfig.HiderCount && !hunterVictoryPending)
                    {
                        hunterVictoryPending = true;
                        hunterVictoryTimer = 1.4f;
                        hunter.CanFire = false;
                    }
                }
            }
            else
            {
                ui.ShowToast("MISS", 0.9f);
            }
        }

        private void ShowResults(bool win)
        {
            if (paintOpen) ClosePaint();
            EndWatch(false);
            hunterVictoryPending = false;
            State = GameState.Results;
            Time.timeScale = 1f;
            hunter.SetAiming(false);
            hunter.TouchAimLock = false;
            ui.SetAiming(false);
            ui.SetBlind(false, 0f);
            audio.StopMusic();
            audio.SetHeartbeat(0f);
            player.SetCursorLocked(false);
            ui.SetState(GameState.Results);
            ui.SetDanger(0f);
            if (win) audio.Win();
            else audio.Lose();

            if (Role == PlayerRole.Hider)
            {
                string rating = win ? (bestBlend > 0.78f && closeCalls >= 1 ? "S" : bestBlend > 0.62f ? "A" : "B") : (bestBlend > 0.6f ? "C" : "D");
                string title = win ? "UNSEEN" : "FOUND";
                string subtitle = win
                    ? (Level == LevelId.Toymaker
                        ? "The Toymaker looked straight through you and saw only toys."
                        : "The Curator walked past you and saw nothing.")
                    : (Level == LevelId.Toymaker
                        ? "The workshop lamp found the shape that did not belong."
                        : "The lantern found the shape that did not belong.");
                ui.ShowResults(win, title, subtitle, rating,
                    new[] { "BEST BLEND", "CLOSE CALLS", "POSES USED", "TIME SURVIVED" },
                    new[]
                    {
                        Mathf.RoundToInt(bestBlend * 100f) + "%",
                        closeCalls.ToString(),
                        posesUsed.Count.ToString(),
                        MathX.FormatTime(win ? phaseTotal : phaseTotal - phaseTime)
                    });
            }
            else
            {
                int accuracy = hunterShots > 0 ? Mathf.RoundToInt(hunterHits * 100f / hunterShots) : 0;
                float timeTaken = phaseTotal - phaseTime;
                string rating = hunterFound >= 3
                    ? (accuracy >= 60 && timeTaken < 80f ? "S" : accuracy >= 40 ? "A" : "B")
                    : hunterFound == 2 ? "C" : "D";
                string title = win ? "HOUSE CLEAR" : "OUTLASTED";
                string subtitle = win
                    ? (Level == LevelId.Toymaker
                        ? "Three runaway toys, wound down and brought back to the bench."
                        : "Three painted shapes, dragged back into the light.")
                    : (Level == LevelId.Toymaker
                        ? "The clock ran out. The workshop kept its secrets."
                        : "The clock ran out. The house kept its secrets.");
                ui.ShowResults(win, title, subtitle, rating,
                    new[] { "HIDERS FOUND", "SHOTS FIRED", "ACCURACY", "TIME TAKEN" },
                    new[]
                    {
                        hunterFound + " / " + GameConfig.HiderCount,
                        hunterShots.ToString(),
                        accuracy + "%",
                        MathX.FormatTime(timeTaken)
                    });
            }
            if (!MultiplayerActive) ads?.OnRoundCompleted(false);
        }

        private void SampleScreenColor(Vector2 screenPosition)
        {
            if (!paintOpen) return;
            StartCoroutine(SampleColorRoutine(screenPosition));
        }

        private IEnumerator SampleColorRoutine(Vector2 screenPosition)
        {
            yield return new WaitForEndOfFrame();
            Color sampled = Color.black;
            bool ok = false;
            try
            {
                int x = Mathf.Clamp(Mathf.RoundToInt(screenPosition.x) - 2, 0, Mathf.Max(0, Screen.width - 5));
                int y = Mathf.Clamp(Mathf.RoundToInt(screenPosition.y) - 2, 0, Mathf.Max(0, Screen.height - 5));
                Texture2D tex = new Texture2D(5, 5, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(x, y, 5, 5), 0, 0);
                tex.Apply();
                Color sum = Color.black;
                for (int py = 0; py < 5; py++)
                for (int px = 0; px < 5; px++) sum += tex.GetPixel(px, py);
                sampled = sum / 25f;
                Destroy(tex);
                ok = sampled.maxColorComponent > 0.02f;
            }
            catch
            {
                ok = false;
            }

            if (!ok)
            {
                Ray ray = cam.ScreenPointToRay(screenPosition);
                if (query.FirstHit(ray.origin, ray.direction, 40f, out RaycastHit hit))
                    sampled = query.ColorAt(hit, new Color(0.55f, 0.5f, 0.42f));
                else
                    sampled = new Color(0.55f, 0.5f, 0.42f);
            }

            sampled.a = 1f;
            playerCharacter.Paint.SetColor(sampled);
            ui.SetPaintColor(sampled);
            audio.DripBig();
            ui.ShowToast("SAMPLED  " + MathX.ToHex(sampled), 1.2f);
        }

        private void ApplyQuality(QualityLevel level, bool save)
        {
            quality = level;
            UniversalRenderPipelineAsset urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                float targetHeight = level == QualityLevel.Low ? 864f : level == QualityLevel.High ? 1440f : 1080f;
                urp.renderScale = Mathf.Clamp(targetHeight / (float)Screen.height, 0.5f, 1f);
                if (level == QualityLevel.Low)
                {
                    urp.mainLightShadowmapResolution = 512;
                    urp.additionalLightsShadowmapResolution = 1024;
                    urp.shadowDistance = 16f;
                    urp.shadowCascadeCount = 2;
                    urp.msaaSampleCount = 1;
                }
                else if (level == QualityLevel.Balanced)
                {
                    urp.mainLightShadowmapResolution = 1024;
                    urp.additionalLightsShadowmapResolution = 2048;
                    urp.shadowDistance = 26f;
                    urp.shadowCascadeCount = 3;
                    urp.msaaSampleCount = 2;
                }
                else
                {
                    urp.mainLightShadowmapResolution = 2048;
                    urp.additionalLightsShadowmapResolution = 2048;
                    urp.shadowDistance = 34f;
                    urp.shadowCascadeCount = 3;
                    urp.msaaSampleCount = 4;
                }
            }
            if (cam != null)
            {
                // MSAA resolves geometry edges; FXAA only stays on the Low tier where MSAA is off.
                UniversalAdditionalCameraData camData = cam.GetUniversalAdditionalCameraData();
                camData.antialiasing = level == QualityLevel.Low ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;
                camData.antialiasingQuality = AntialiasingQuality.High;
            }

            SetAmbientOcclusion(level != QualityLevel.Low);
            world.SetShadowQuality(level == QualityLevel.Low ? "off" : level == QualityLevel.High ? "high" : "low");
            if (bloom != null)
            {
                float toyBloom = level == QualityLevel.High ? 0.58f : 0.42f;
                float baseBloom = level == QualityLevel.High ? 0.46f : 0.34f;
                bloom.intensity.Override(level == QualityLevel.Low ? 0f : Level == LevelId.Toymaker ? toyBloom : baseBloom);
                bloom.threshold.Override(Level == LevelId.Toymaker ? 0.92f : 1.0f);
                bloom.highQualityFiltering.Override(level == QualityLevel.High);
                bloom.active = level != QualityLevel.Low;
            }
            if (grain != null) grain.active = level == QualityLevel.High;
            if (whiteBalance != null) whiteBalance.active = true;
            if (liftGammaGain != null) liftGammaGain.active = true;
            if (vignette != null) vignette.active = true;
            if (colorAdjustments != null) colorAdjustments.active = true;
            if (ui != null) ui.SetQuality(level);
            PlayerPrefs.SetInt("chroma-quality", (int)level);
            if (save) PlayerPrefs.Save();
        }

        private static void SetAmbientOcclusion(bool on)
        {
            foreach (UniversalRendererData data in Resources.FindObjectsOfTypeAll<UniversalRendererData>())
            {
                foreach (ScriptableRendererFeature feature in data.rendererFeatures)
                    if (feature is ScreenSpaceAmbientOcclusion) feature.SetActive(on);
            }
        }

        public bool HasArg(string arg)
        {
            foreach (string a in System.Environment.GetCommandLineArgs())
                if (a == arg) return true;
            return false;
        }

        public string ArgValue(string arg, string fallback)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == arg) return args[i + 1];
            return fallback;
        }

        public void DebugStartRound() { StartRound(); }
        public void DebugStartHunter()
        {
            Role = PlayerRole.Hunter;
            PlayerPrefs.SetInt(GameConfig.RoleKey, 1);
            ui.SetRole(Role);
            StartRound();
        }
        public void DebugTeleportPlayer(float x, float z, float yaw)
        {
            player.Teleport(x, z, yaw);
            player.Pitch = 0.12f;
            player.ResetCamera();
        }
        public void DebugTeleportHunter(float x, float z, float yaw)
        {
            hunter.Position = new Vector3(x, 0f, z);
            hunter.Yaw = yaw;
            hunter.Pitch = 0.05f;
            hunter.SetAiming(true);
            hunter.TouchAimLock = true;
            ui.SetAiming(true);
        }
        public void DebugAimAtHider(int index)
        {
            if (index < 0 || index >= hiders.Count) return;
            Hider h = hiders[index];
            // Aim at the baked mesh's own bounds centre: a curled body folds forward of its
            // root and sits far lower than the standing chest height this used to target.
            Renderer body = h.Character.Rig.Renderer;
            Vector3 target = body != null ? body.bounds.center : h.Position + Vector3.up * (h.Character.GetHeight() * 0.5f);
            for (int iteration = 0; iteration < 6; iteration++)
            {
                Vector3 to = target - cam.transform.position;
                float len = Mathf.Max(0.1f, to.magnitude);
                hunter.Yaw = Mathf.Atan2(to.x, to.z);
                hunter.Pitch = Mathf.Asin(Mathf.Clamp(-to.y / len, -1f, 1f));
                hunter.SetAiming(true);
                hunter.SnapCamera();
            }
            ui.SetAiming(true);
            Vector3 tp = target - cam.transform.position;
            float tt = Vector3.Dot(tp, cam.transform.forward);
            Vector3 closest = cam.transform.position + cam.transform.forward * tt;
            Debug.Log("[ChromaHide] AIM hider=" + index + " cam=" + cam.transform.position + " fwd=" + cam.transform.forward + " target=" + target + " miss=" + Vector3.Distance(closest, target).ToString("0.000") + " dist=" + tt.ToString("0.00"));
        }
        public void DebugFire() { if (Role == PlayerRole.Hunter) hunter.FireNow(hiders); }
        public void DebugClickAim() { ui.DebugClickAim(); }
        public void DebugDumpButtons() { ui.DebugDumpButtons(); }
        public bool DebugAiming => hunter != null && hunter.Aiming;
        public void DebugHiderStates()
        {
            for (int i = 0; i < hiders.Count; i++)
            {
                Renderer r = hiders[i].Character.Rig.Renderer;
                Debug.Log("[ChromaHide] HIDER " + i + " alive=" + hiders[i].Alive + " state=" + hiders[i].State + " pos=" + hiders[i].Position + " pose=" + hiders[i].Character.GetPose() + " height=" + hiders[i].Character.GetHeight().ToString("0.00") + " paint=" + hiders[i].PaintHex +
                    " boundsCenter=" + (r != null ? r.bounds.center.ToString() : "-") + " boundsSize=" + (r != null ? r.bounds.size.ToString() : "-"));
            }
        }
        public int DebugHiderCount => hiders.Count;
        public Vector3 DebugHiderPosition(int index) => index >= 0 && index < hiders.Count ? hiders[index].Position : Vector3.zero;
        public float DebugHiderYaw(int index) => index >= 0 && index < hiders.Count ? hiders[index].Yaw : 0f;
        public string DebugHiderPaint(int index) => index >= 0 && index < hiders.Count ? hiders[index].PaintHex : "";
        public void DebugOpenPaint() { OpenPaint(); }
        public void DebugClosePaint() { ClosePaint(); }
        public void DebugPaintOrbit(float yaw, float pitch, float dist) { player.SetPaintOrbit(yaw, pitch, dist); }
        public void DebugPaintParts()
        {
            PaintSystem p = playerCharacter.Paint;
            p.FillBody("#D8D2C4");
            p.FillPart("head", "#C23A3A");
            p.FillPart("torso", "#2F7A4A");
            p.FillPart("armL", "#2F5FA8");
            p.FillPart("armR", "#D9C04A");
            p.FillPart("legL", "#8A4AA8");
            p.FillPart("legR", "#C96A3A");
            p.FillPart("handL", "#1A1816");
            p.FillPart("handR", "#F2E8D5");
            p.FillPart("footL", "#3E5A3A");
            p.FillPart("footR", "#7A2A2A");
            p.Flush(true);
        }
        /// <summary>Paints the player body in the tones of the active map's hiding surfaces, the way a careful hider would.</summary>
        public void DebugCamouflagePlayer(LevelId level)
        {
            PaintSystem p = playerCharacter.Paint;
            string wallHex = level == LevelId.Toymaker ? "#E4D3B4" : "#37402F";
            string lowHex = level == LevelId.Toymaker ? "#2F6461" : "#2A3527";
            string floorHex = level == LevelId.Toymaker ? "#A97747" : "#232E22";
            p.Reset();
            p.SetRoughness(0.82f);
            p.SetMetalness(0f);
            p.SetOpacity(0.9f);
            p.FillBody(wallHex);
            p.SetRoughness(0.64f);
            p.FillPart("legL", lowHex);
            p.FillPart("legR", lowHex);
            p.SetRoughness(0.48f);
            p.FillPart("footL", floorHex);
            p.FillPart("footR", floorHex);
            p.Flush(true);
        }
        public void DebugPaintStroke()
        {
            PaintSystem p = playerCharacter.Paint;
            p.SetColor("#E8C878");
            p.SetBrushSize(0.09f);
            p.SetOpacity(0.9f);
            PartDef torso = BodyAtlas.Parts["torso"];
            for (int i = 0; i <= 24; i++)
            {
                float t = i / 24f;
                Vector2 uv = BodyAtlas.TileUV(torso, 0.12f + t * 0.76f, 0.16f + t * 0.68f, p.Atlas);
                p.Stamp("torso", uv);
            }
            p.Flush(true);
        }
        public void DebugTeleportPhoto(float x, float z, float yaw, float pitch)
        {
            player.Teleport(x, z, yaw);
            player.Pitch = pitch;
            player.ResetCamera();
        }
        public void DebugPhotoCamera(float x, float y, float z, float tx, float ty, float tz, float fov)
        {
            photoMode = true;
            playerCharacter.Root.SetActive(false);
            Vector3 position = new Vector3(x, y, z);
            cam.transform.position = position;
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(tx, ty, tz) - position);
            cam.fieldOfView = fov;
            photoCamPos = position;
            photoCamRot = cam.transform.rotation;
            photoCamFov = fov;
        }
        private Vector3 photoCamPos;
        private Quaternion photoCamRot;
        private float photoCamFov;
        private void LateUpdate()
        {
            if (!photoMode || cam == null) return;
            cam.transform.position = photoCamPos;
            cam.transform.rotation = photoCamRot;
            cam.fieldOfView = photoCamFov;
        }
        public void DebugEndPhoto()
        {
            photoMode = false;
            playerCharacter.Root.SetActive(true);
            player.ResetCamera();
        }
        public void DebugPose(PoseName pose) { ui.OnPose?.Invoke(pose); }
        public void DebugDriveInput(float x, float y) { touch.DebugMove = new Vector2(x, y); }
        public void DebugReleaseClimb() { ui.OnRelease?.Invoke(); }
        public void DebugClimbReport(string label)
        {
            bool hunterRole = Role == PlayerRole.Hunter;
            Vector3 p = hunterRole ? hunter.Position : player.Position;
            bool climbing = hunterRole ? hunter.Climbing : player.Climbing;
            bool grounded = hunterRole ? hunter.Motor.Grounded : player.Motor.Grounded;
            Debug.Log("[ChromaHide] CLIMB " + label + " role=" + Role + " climbing=" + climbing + " grounded=" + grounded + " pos=" + p);
        }
        public void DebugHunterReport()
        {
            Debug.Log("[ChromaHide] HUNTER pos=" + hunter.Position + " state=" + State + " holding=" + (hunter.Position.x > 100f));
        }
        public void DebugSkipToHunt() { phaseTime = 0.05f; }
        public bool DebugWatching => watching;
        public void DebugSeekerBlind(bool on) { debugBlind = on; }
        public void DebugTeleportPlayerFar()
        {
            HiderPlan[] plans = world.GetHiderPlans();
            float best = -1f;
            HidingSpot pick = default;
            for (int i = 0; i < plans.Length; i++)
            {
                float d = MathX.HorizontalDistance(new Vector3(plans[i].Spot.X, 0f, plans[i].Spot.Z), seeker.Position);
                if (d <= best) continue;
                best = d;
                pick = plans[i].Spot;
            }
            if (best < 0f) return;
            float x = pick.X;
            float z = pick.Z;
            NavGrid nav = world.GetNav();
            Vector2Int? cell = nav != null ? nav.NearestFree(x, z) : null;
            if (cell.HasValue)
            {
                Vector2 w = nav.ToWorld(cell.Value.x, cell.Value.y);
                x = w.x;
                z = w.y;
            }
            player.Teleport(x, z, pick.Yaw);
            player.ResetCamera();
        }
        public void DebugWatch(bool on)
        {
            if (on) BeginWatch();
            else EndWatch(true);
            DebugWatchReport(on ? "begin" : "end");
        }
        public void DebugWatchCycle(int direction)
        {
            CycleWatch(direction);
            DebugWatchReport("cycle " + direction);
        }
        public void DebugWatchDemo()
        {
            if (!watching) return;
            watchDemo = true;
            watchExtras.Clear();
            for (int i = 0; i < 2 && i < hiders.Count; i++)
            {
                hiders[i].Reset(i);
                watchExtras.Add(new SpectateSubject { Key = hiders[i], Kind = SpectateKind.Hider, Name = "HIDER " + (i + 2), Order = i + 1, Pitch = 0.2f });
            }
        }
        public void DebugWatchReport(string label = "poll")
        {
            SpectateSubject s = spectator != null ? spectator.Current : null;
            Debug.Log("[ChromaHide] WATCH " + label + " watching=" + watching + " subject=" + (s != null ? s.Name + "/" + s.Kind : "none") +
                " index=" + (spectator != null ? spectator.Index : -1) + "/" + (spectator != null ? spectator.Count : 0) +
                " cam=" + cam.transform.position + " subjectPos=" + (s != null ? s.Position.ToString() : "-") +
                " camDist=" + (s != null ? Vector3.Distance(cam.transform.position, s.Position).ToString("0.00") : "-") +
                " playerSuspended=" + player.Suspended);
        }
        public void DebugForceAlert() { if (seeker != null) seeker.ForceAlert(player.Position); }
        public void DebugSetPaintColor(string hex) { playerCharacter.Paint.SetColor(hex); ui.SetPaintColor(MathX.Hex(hex)); }
        public void DebugDump()
        {
            Debug.Log("[ChromaHide] PLAYER active=" + playerCharacter.Root.activeInHierarchy + " children=" + playerCharacter.Root.transform.childCount);
            foreach (Transform t in playerCharacter.Root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.Contains("Hat") || t.name.Contains("Tail") || t.name.Contains("Shirt") || t.name.Contains("Lantern") || t.name.Contains("Rifle") || t.name.Contains("Body") || t.name.Contains("CharacterRig"))
                    Debug.Log("[ChromaHide] PLAYER TREE " + t.name + " parent=" + (t.parent != null ? t.parent.name : "null") + " active=" + t.gameObject.activeSelf);
            }
            Debug.Log("[ChromaHide] SEEKER active=" + seeker.Root.activeInHierarchy + " pos=" + seeker.Root.transform.position);
            foreach (Transform t in seeker.Root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.Contains("Hat") || t.name.Contains("Tail") || t.name.Contains("Shirt") || t.name.Contains("Lantern") || t.name.Contains("Rifle") || t.name.Contains("Body") || t.name.Contains("CharacterRig"))
                    Debug.Log("[ChromaHide] SEEKER TREE " + t.name + " parent=" + (t.parent != null ? t.parent.name : "null") + " active=" + t.gameObject.activeSelf);
            }
        }

        public void DebugUi()
        {
            Material pm = playerCharacter.Rig.Renderer.sharedMaterials[0];
            Texture baseTex = pm.GetTexture("_BaseMap");
            Debug.Log("[ChromaHide] PAINT MAT name=" + pm.name + " shader=" + pm.shader.name + " baseColor=" + pm.GetColor("_BaseColor") + " baseTex=" + (baseTex != null ? baseTex.name : "null") + " mesh=" + playerCharacter.Rig.Renderer.sharedMesh.name + " verts=" + playerCharacter.Rig.Renderer.sharedMesh.vertexCount);
            Font f = UITheme.BodyBold;
            if (f != null && f.material != null && f.material.mainTexture is Texture2D ft)
            {
                Debug.Log("[ChromaHide] font=" + f.name + " tex=" + ft.name + " size=" + ft.width + "x" + ft.height + " format=" + ft.format + " readable=" + ft.isReadable);
                try
                {
                    RenderTexture rt = RenderTexture.GetTemporary(ft.width, ft.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    Graphics.Blit(ft, rt);
                    RenderTexture.active = rt;
                    Texture2D copy = new Texture2D(ft.width, ft.height, TextureFormat.RGBA32, false);
                    copy.ReadPixels(new Rect(0, 0, ft.width, ft.height), 0, 0);
                    copy.Apply();
                    System.IO.File.WriteAllBytes("/tmp/font_atlas.png", copy.EncodeToPNG());
                    RenderTexture.active = null;
                    RenderTexture.ReleaseTemporary(rt);
                    Object.Destroy(copy);
                }
                catch (System.Exception e) { Debug.Log("font save failed " + e.Message); }
            }
            foreach (Transform t in ui.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "paint")
                {
                    Image img = t.GetComponent<Image>();
                    Debug.Log("[ChromaHide] paint button image=" + (img != null ? img.color.ToString() : "none") + " sprite=" + (img != null && img.sprite != null ? img.sprite.name : "none"));
                    foreach (Transform c in t)
                    {
                        Image ci = c.GetComponent<Image>();
                        Text ct = c.GetComponent<Text>();
                        Debug.Log("[ChromaHide]   child " + c.name + " img=" + (ci != null ? ci.color.ToString() : "none") + " text=" + (ct != null ? ct.text : ""));
                    }
                }
            }
        }

        public void DebugLabelTest(bool hide)
        {
            foreach (Transform t in ui.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "paint")
                {
                    Text label = t.GetComponentInChildren<Text>(true);
                    if (label != null) label.enabled = !hide;
                }
            }
        }

        public void DebugButtonDetail()
        {
            foreach (Transform t in ui.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "paint") continue;
                Debug.Log("[ChromaHide] BTN components: " + string.Join(",", System.Array.ConvertAll(t.GetComponents<Component>(), x => x.GetType().Name)));
                foreach (Transform c in t)
                {
                    string comps = string.Join(",", System.Array.ConvertAll(c.GetComponents<Component>(), x => x.GetType().Name));
                    Debug.Log("[ChromaHide] BTN child " + c.name + " comps=" + comps + " rect=" + c.GetComponent<RectTransform>().rect);
                    Text ct = c.GetComponent<Text>();
                    if (ct != null) Debug.Log("[ChromaHide]   text color=" + ct.color + " font=" + ct.font.name + " mat=" + ct.material.name + " shader=" + ct.material.shader.name);
                    Image ci = c.GetComponent<Image>();
                    if (ci != null) Debug.Log("[ChromaHide]   image color=" + ci.color + " sprite=" + (ci.sprite != null ? ci.sprite.name : "null") + " fillCenter=" + ci.fillCenter + " type=" + ci.type);
                }
            }
        }

        public void DebugSavePaint()
        {
            byte[] png = playerCharacter.Paint.ColorTexture.EncodeToPNG();
            System.IO.File.WriteAllBytes("/tmp/paint_atlas.png", png);
            Debug.Log("[ChromaHide] saved paint atlas");
        }
        public void DebugExportAudio() { audio.ExportSamples("/tmp/chroma-audio"); }
        public void DebugSetRoleHider()
        {
            Role = PlayerRole.Hider;
            PlayerPrefs.SetInt(GameConfig.RoleKey, 0);
            ui.SetRole(Role);
        }
        public void DebugSetRoleHunter()
        {
            Role = PlayerRole.Hunter;
            PlayerPrefs.SetInt(GameConfig.RoleKey, 1);
            ui.SetRole(Role);
        }
        public void DebugQuit() { Application.Quit(); }
        public void DebugShowHowTo() { ui.ShowHowTo(); }
        public void DebugShowSettings() { ui.ShowSettings(); }
        public void DebugHideModals() { ui.HideModals(); }
        public void DebugHideHud() { if (ui != null) ui.SetHudVisible(false); }
        public void DebugPauseGame() { Pause(); }
        public void DebugResumeGame() { Resume(); }
        public void DebugShowResults(bool win) { ShowResults(win); }
        public Vector3 DebugPlayerPosition => player != null ? player.Position : Vector3.zero;
        public float DebugPhaseTime => phaseTime;
        public GameState DebugState => State;
    }

    public class AutoCapture : MonoBehaviour
    {
        public GameManager Game;
        private string dir;

        private System.Collections.IEnumerator Start()
        {
            dir = Game.ArgValue("-shotdir", "/tmp/chroma-shots");
            System.IO.Directory.CreateDirectory(dir);
            if (Game.HasArg("-tourcapture"))
            {
                yield return TourCapture();
                Application.Quit();
                yield break;
            }
            if (Game.HasArg("-watchcapture"))
            {
                yield return WatchCapture();
                Application.Quit();
                yield break;
            }
            if (Game.HasArg("-storecapture"))
            {
                yield return StoreCapture();
                Application.Quit();
                yield break;
            }
            yield return new WaitForSecondsRealtime(6f);
            yield return Capture("01-menu");
            Game.DebugShowHowTo();
            yield return new WaitForSecondsRealtime(0.35f);
            yield return Capture("01b-how-to");
            Game.DebugHideModals();
            Game.DebugShowSettings();
            yield return new WaitForSecondsRealtime(0.35f);
            yield return Capture("01c-settings");
            Game.DebugHideModals();
            Game.DebugExportAudio();

            // Hider round: paint studio and environment tour.
            Game.DebugSetRoleHider();
            Game.DebugStartRound();
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Capture("02-prep");
            Game.DebugPauseGame();
            yield return new WaitForSecondsRealtime(0.25f);
            yield return Capture("02b-pause");
            Game.DebugResumeGame();
            Game.DebugOpenPaint();
            yield return new WaitForSecondsRealtime(1.2f);
            Game.DebugSavePaint();
            yield return Capture("03-paint-studio");
            Game.DebugPaintParts();
            yield return new WaitForSecondsRealtime(0.7f);
            yield return Capture("04-paint-parts");
            Game.DebugPaintStroke();
            yield return new WaitForSecondsRealtime(0.7f);
            yield return Capture("05-paint-stroke");
            Game.DebugClosePaint();
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Capture("06-after-paint");

            if (Game.Level == LevelId.Toymaker)
            {
                Game.DebugPhotoCamera(0f, 3.1f, -7.7f, 0f, 1.1f, 1.4f, 55f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("10-workshop-wide");
                Game.DebugPhotoCamera(3.8f, 2.3f, -2.7f, 0f, 0.9f, 1.1f, 52f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("11-worktables");
                Game.DebugPhotoCamera(-5.2f, 2.3f, -3.8f, -9.1f, 0.9f, -6.6f, 52f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("12-doll-corner");
                Game.DebugPhotoCamera(4.5f, 2.3f, -3.8f, 8.2f, 0.6f, -6.0f, 52f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("13-train-rug");
                Game.DebugPhotoCamera(-3.7f, 2.2f, -4.5f, -6.6f, 0.9f, -1.8f, 52f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("14-block-castle");
                Game.DebugPhotoCamera(1.8f, 2.2f, 8.4f, -3.8f, 0.8f, 6.6f, 52f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("15-packing-nook");
                Game.DebugPhotoCamera(8.8f, 2.4f, 5.0f, 7.3f, 1.0f, 2.3f, 52f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("16-paint-bench");
                Game.DebugPhotoCamera(0f, 2.1f, -3.4f, 0f, 3.4f, 8.8f, 58f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("17-workshop-windows");
                Game.DebugPhotoCamera(-12.6f, 2.5f, -8.8f, -19f, 0.9f, 1.5f, 58f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("18-west-wing");
                Game.DebugPhotoCamera(12.6f, 2.5f, -8.8f, 19f, 0.7f, 0.5f, 58f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("19-east-wing");
                Game.DebugPhotoCamera(0f, 2.5f, -10.6f, 0f, 1.2f, -19.5f, 58f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("1a-south-wing");
                Game.DebugPhotoCamera(0f, 2.5f, 10.6f, 0f, 1.3f, 19f, 58f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("1b-north-wing");
                Game.DebugPhotoCamera(-3f, 2.5f, 8.4f, -12f, 1.2f, 3f, 62f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("1c-hall-west");
            }
            else
            {
                Game.DebugPhotoCamera(0f, 3.4f, 1.4f, 0f, 2.2f, -7f, 55f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("10-ballroom");
                Game.DebugPhotoCamera(-11.5f, 2.8f, 7.2f, -11.5f, 1.8f, -8f, 55f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("11-hallway");
                Game.DebugPhotoCamera(-9.0f, 2.9f, -12.4f, -13.6f, 1.6f, -18.5f, 55f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("12-library");
                Game.DebugPhotoCamera(8.9f, 2.9f, -5.4f, 13.6f, 1.4f, -11.2f, 55f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("13-dining");
                Game.DebugPhotoCamera(8.7f, 2.8f, 3.5f, 13.8f, 1.3f, -2.2f, 55f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("14-parlor");
                Game.DebugPhotoCamera(0f, 2.7f, 8.5f, 0f, 2.5f, 2.2f, 55f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("15-foyer");
                Game.DebugPhotoCamera(0f, 2.5f, 3.6f, 0f, 2.8f, -6f, 50f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("16-ballroom-arch");
                Game.DebugPhotoCamera(0f, 2f, -2f, 0f, 6.9f, -6.2f, 60f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("17-ballroom-ceiling");
                Game.DebugPhotoCamera(-3.5f, 2.4f, -5f, -7.9f, 2.5f, -5f, 62f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("18-ballroom-west-wall");
                Game.DebugPhotoCamera(0f, 2.6f, -12.8f, 0f, 1.6f, -22f, 62f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("19-gallery");
                Game.DebugPhotoCamera(6.8f, 2.4f, -13.4f, -7f, 2.2f, -20f, 62f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("1a-gallery-b");
                Game.DebugPhotoCamera(-8.9f, 2.3f, -22.2f, -13.6f, 1.4f, -27.4f, 62f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("1b-study");
                Game.DebugPhotoCamera(0f, 2.6f, -24.9f, 0f, 0.8f, -31f, 62f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("1c-billiard");
                Game.DebugPhotoCamera(8.9f, 2.4f, -25f, 14f, 1.1f, -31f, 62f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("1d-cellar");
                Game.DebugPhotoCamera(9.1f, 2.5f, -15f, 12.6f, 1f, -21.5f, 62f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("1e-pantry");
                Game.DebugPhotoCamera(15.9f, 2.8f, -6f, 22f, 1.1f, -16f, 62f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("1f-kitchen");
                Game.DebugPhotoCamera(-12.6f, 2.4f, 6.5f, -13.5f, 1.8f, -6f, 58f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("1g-hallway-west");
            }
            Game.DebugEndPhoto();

            Game.DebugSkipToHunt();
            yield return new WaitForSecondsRealtime(0.5f);
            Game.DebugOpenPaint();
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Capture("30b-hunt-paint-studio");
            Game.DebugClosePaint();
            yield return new WaitForSecondsRealtime(2.2f);
            yield return Capture("30-hunt");
            // Keep the Curator blind while the watch-roster shots are taken, otherwise the idle
            // player is shot mid-capture and the WATCH flow is never actually exercised.
            Game.DebugSeekerBlind(true);
            Game.DebugWatch(true);
            yield return new WaitForSecondsRealtime(1.2f);
            Game.DebugWatchReport();
            yield return Capture("32-watch-curator");
            Game.DebugWatchDemo();
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Capture("33-watch-roster");
            Game.DebugWatchCycle(1);
            yield return new WaitForSecondsRealtime(0.8f);
            Game.DebugWatchReport();
            yield return Capture("34-watch-hider");
            Game.DebugWatch(false);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Capture("35-watch-exit");
            Game.DebugSeekerBlind(false);
            Game.DebugForceAlert();
            yield return new WaitForSecondsRealtime(2f);
            yield return Capture("31-alert");
            Game.DebugWatch(true);
            yield return new WaitForSecondsRealtime(1.5f);
            Game.DebugWatchReport();
            yield return Capture("36-watch-chase");

            // Hunter round: carry, aim, shot.
            Game.DebugSetRoleHunter();
            Game.DebugStartRound();
            yield return new WaitForSecondsRealtime(2.5f);
            Game.DebugHunterReport();
            yield return Capture("20-hunter-prep");
            Game.DebugSkipToHunt();
            yield return new WaitForSecondsRealtime(3f);
            Game.DebugHunterReport();
            yield return Capture("21-hunter-carry");
            Game.DebugDumpButtons();
            Game.DebugClickAim();
            yield return new WaitForSecondsRealtime(0.6f);
            Debug.Log("[ChromaHide] aim after click=" + Game.DebugAiming);
            yield return Capture("21b-hunter-aim-click");
            Game.DebugHiderStates();
            if (Game.Level == LevelId.Toymaker) Game.DebugTeleportHunter(-7.6f, -7.1f, -1.57f);
            else Game.DebugTeleportHunter(-11.5f, -17.5f, 0f);
            // In the workshop the hider is close enough to bolt after ~0.7 s of being watched, so
            // line up and fire promptly instead of letting the target flee before the test shot.
            yield return new WaitForSecondsRealtime(Game.Level == LevelId.Toymaker ? 0.15f : 0.6f);
            Game.DebugAimAtHider(0);
            yield return new WaitForSecondsRealtime(Game.Level == LevelId.Toymaker ? 0.25f : 0.35f);
            yield return Capture("22-hunter-aim");
            Game.DebugFire();
            yield return new WaitForSecondsRealtime(0.25f);
            yield return Capture("23-hunter-shot");
            Game.DebugHiderStates();
            yield return new WaitForSecondsRealtime(1f);
            Debug.Log("[ChromaHide] autocapture finished state=" + Game.DebugState + " time=" + Game.DebugPhaseTime);

            // The hunter climbs too: walk into a wall and keep pushing.
            if (Game.Level == LevelId.Toymaker) Game.DebugTeleportHunter(-11.0f, 9.0f, -1.5708f);
            else Game.DebugTeleportHunter(-7.2f, 6.0f, -1.5708f);
            Game.DebugDriveInput(0f, 1f);
            yield return new WaitForSecondsRealtime(2.2f);
            Game.DebugClimbReport("hunter-mid");
            yield return Capture("24-hunter-climb");
            Game.DebugDriveInput(0f, 0f);
            Game.DebugReleaseClimb();
            yield return new WaitForSecondsRealtime(1.2f);
            Game.DebugClimbReport("hunter-released");

            // Hider climbing: a wall, then a piece of furniture to mantle onto.
            Game.DebugSetRoleHider();
            Game.DebugStartRound();
            yield return new WaitForSecondsRealtime(1.5f);
            // Face a solid hall wall: the old workshop spot (-4.25, -2.4) is open floor now that
            // the workbenches moved, so the hider simply walked forward instead of gripping.
            if (Game.Level == LevelId.Toymaker) Game.DebugTeleportPlayer(10.2f, 7.8f, 1.5708f);
            else Game.DebugTeleportPlayer(-7.2f, -6f, -1.5708f);
            Game.DebugDriveInput(0f, 1f);
            yield return new WaitForSecondsRealtime(2.2f);
            Game.DebugClimbReport("hider-mid");
            yield return Capture("60-hider-climb");
            Game.DebugPose(PoseName.Crouch);
            yield return new WaitForSecondsRealtime(0.65f);
            yield return Capture("60b-hider-climb-crouch");
            Game.DebugPose(PoseName.Curl);
            yield return new WaitForSecondsRealtime(0.45f);
            yield return Capture("60c-hider-climb-curl");
            Game.DebugPose(PoseName.Stand);
            yield return new WaitForSecondsRealtime(0.65f);
            yield return Capture("60d-hider-climb-stand");
            yield return new WaitForSecondsRealtime(2.4f);
            Game.DebugClimbReport("hider-high");
            yield return Capture("61-hider-climb-high");
            Game.DebugDriveInput(0f, 0f);
            Game.DebugReleaseClimb();
            yield return new WaitForSecondsRealtime(1.6f);
            Game.DebugClimbReport("hider-released");
            yield return Capture("62-hider-released");

            // The studio must survive the transition into the hunt.
            Game.DebugSetRoleHider();
            Game.DebugStartRound();
            yield return new WaitForSecondsRealtime(1.5f);
            Game.DebugOpenPaint();
            yield return new WaitForSecondsRealtime(0.4f);
            Game.DebugSkipToHunt();
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("40-studio-survives-hunt");
            Game.DebugClosePaint();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("41-hunt-hud-after-studio");

            Game.DebugShowResults(true);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("50-results-win");
            Game.DebugShowResults(false);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("51-results-lose");
            Application.Quit();
        }

        /// <summary>Fast environment tour for art iteration (-autocapture -tourcapture -toymaker).</summary>
        private System.Collections.IEnumerator TourCapture()
        {
            yield return new WaitForSecondsRealtime(6f);
            Game.DebugSetRoleHider();
            Game.DebugStartRound();
            yield return new WaitForSecondsRealtime(4.2f);
            Game.DebugHideHud();
            yield return new WaitForSecondsRealtime(0.2f);
            Game.DebugPhotoCamera(0f, 3.1f, -7.7f, 0f, 1.1f, 1.4f, 55f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("10-workshop-wide");
            Game.DebugPhotoCamera(3.8f, 2.3f, -2.7f, 0f, 0.9f, 1.1f, 52f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("11-worktables");
            Game.DebugPhotoCamera(-5.2f, 2.3f, -3.8f, -9.1f, 0.9f, -6.6f, 52f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("12-doll-corner");
            Game.DebugPhotoCamera(4.5f, 2.3f, -3.8f, 8.2f, 0.6f, -6.0f, 52f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("13-train-rug");
            Game.DebugPhotoCamera(-3.7f, 2.2f, -4.5f, -6.6f, 0.9f, -1.8f, 52f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("14-block-castle");
            Game.DebugPhotoCamera(1.8f, 2.2f, 8.4f, -3.8f, 0.8f, 6.6f, 52f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("15-packing-nook");
            Game.DebugPhotoCamera(8.8f, 2.4f, 5.0f, 7.3f, 1.0f, 2.3f, 52f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("16-paint-bench");
            Game.DebugPhotoCamera(0f, 2.1f, -3.4f, 0f, 3.4f, 8.8f, 58f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("17-workshop-windows");
            Game.DebugPhotoCamera(-12.6f, 2.5f, -8.8f, -19f, 0.9f, 1.5f, 58f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("18-west-wing");
            Game.DebugPhotoCamera(12.6f, 2.5f, -8.8f, 19f, 0.7f, 0.5f, 58f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("19-east-wing");
            Game.DebugPhotoCamera(0f, 2.5f, -10.6f, 0f, 1.2f, -19.5f, 58f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("1a-south-wing");
            Game.DebugPhotoCamera(0f, 2.5f, 10.6f, 0f, 1.3f, 19f, 58f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("1b-north-wing");
            Game.DebugPhotoCamera(-3f, 2.5f, 8.4f, -12f, 1.2f, 3f, 62f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("1c-hall-west");
            Game.DebugPhotoCamera(0f, 2.7f, -13.0f, 0f, 1.9f, -19.0f, 55f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("20-puppet-stage");
            Game.DebugPhotoCamera(0f, 2.7f, 11.6f, 0f, 1.5f, 16.0f, 55f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("21-carousel");
            Game.DebugPhotoCamera(7.2f, 2.2f, 5.0f, 10.2f, 1.3f, 7.8f, 52f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("22-nutcracker");
            Game.DebugPhotoCamera(-16.5f, 2.2f, 1.0f, -22.8f, 1.3f, 3.2f, 55f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("23-easel");
            Game.DebugPhotoCamera(0f, 2.2f, -3.5f, 0f, 2.4f, -9.9f, 60f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("24-hall-south");
            Game.DebugPhotoCamera(0f, 2.2f, 2.6f, 0f, 2.2f, 9.9f, 60f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("25-hall-north");
            Game.DebugPhotoCamera(15.5f, 1.4f, -6.9f, 18.6f, 0.5f, -7.1f, 45f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("26-train-close");
            Game.DebugPhotoCamera(1.7f, 1.25f, 14.2f, 0f, 1.05f, 16.0f, 50f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("27-carousel-close");
            Game.DebugEndPhoto();
        }

        /// <summary>Short WATCH-only run (-autocapture -watchcapture): the Curator cannot see the player until the chase step.</summary>
        private System.Collections.IEnumerator WatchCapture()
        {
            yield return new WaitForSecondsRealtime(6f);
            Game.DebugSetRoleHider();
            Game.DebugStartRound();
            yield return new WaitForSecondsRealtime(2f);
            Game.DebugSkipToHunt();
            yield return new WaitForSecondsRealtime(0.8f);
            Game.DebugSeekerBlind(true);
            yield return new WaitForSecondsRealtime(3f);
            yield return Capture("40w-hunt-own-view");
            Game.DebugWatch(true);
            yield return new WaitForSecondsRealtime(1.5f);
            Game.DebugWatchReport();
            yield return Capture("41w-watch-curator");
            yield return new WaitForSecondsRealtime(2f);
            Game.DebugWatchReport();
            yield return Capture("42w-watch-curator-later");
            Game.DebugWatchDemo();
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Capture("43w-watch-roster");
            Game.DebugWatchCycle(1);
            yield return new WaitForSecondsRealtime(1f);
            Game.DebugWatchReport();
            yield return Capture("44w-watch-hider-a");
            Game.DebugWatchCycle(1);
            yield return new WaitForSecondsRealtime(1f);
            Game.DebugWatchReport();
            yield return Capture("45w-watch-hider-b");
            Game.DebugWatchCycle(1);
            yield return new WaitForSecondsRealtime(0.8f);
            Game.DebugWatchReport();
            Game.DebugWatch(false);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("46w-watch-exit");
            Game.DebugSeekerBlind(false);
            Game.DebugTeleportPlayerFar();
            Game.DebugWatch(true);
            Game.DebugForceAlert();
            for (int i = 0; i < 16 && Game.DebugState == GameState.Hunt; i++)
            {
                yield return new WaitForSecondsRealtime(1f);
                Game.DebugWatchReport();
                yield return Capture("47w-watch-chase-" + i);
            }
            yield return new WaitForSecondsRealtime(1.2f);
            Game.DebugWatchReport();
            yield return Capture("48w-after-chase");
            Debug.Log("[ChromaHide] watch capture finished state=" + Game.DebugState + " watching=" + Game.DebugWatching);
        }

        /// <summary>Marketing shots (-autocapture -storecapture): real camouflaged hiders framed the way a hunter discovers them.</summary>
        private System.Collections.IEnumerator StoreCapture()
        {
            yield return new WaitForSecondsRealtime(6f);

            // Hunter round: the three hiders walk to their spots and paint themselves for real.
            Game.DebugSetRoleHunter();
            Game.DebugStartRound();
            yield return new WaitForSecondsRealtime(2f);
            Game.DebugSkipToHunt();
            yield return new WaitForSecondsRealtime(38f);
            Game.DebugHiderStates();

            Vector3 mapCenter = Game.Level == LevelId.Toymaker ? new Vector3(0f, 0f, 0f) : new Vector3(0f, 0f, -4f);
            int bestHider = 0;
            float bestLuma = 1f;
            for (int i = 0; i < Game.DebugHiderCount; i++)
            {
                string hex = Game.DebugHiderPaint(i);
                if (hex.Length >= 7)
                {
                    int r = System.Convert.ToInt32(hex.Substring(1, 2), 16);
                    int g = System.Convert.ToInt32(hex.Substring(3, 2), 16);
                    int b = System.Convert.ToInt32(hex.Substring(5, 2), 16);
                    float luma = (r * 0.3f + g * 0.55f + b * 0.15f) / 255f;
                    if (luma < bestLuma) { bestLuma = luma; bestHider = i; }
                }
            }
            Debug.Log("[ChromaHide] store best hider=" + bestHider + " luma=" + bestLuma);

            for (int i = 0; i < Game.DebugHiderCount; i++)
            {
                Vector3 pos = Game.DebugHiderPosition(i);
                Vector3 inward = mapCenter - pos;
                inward.y = 0f;
                inward = inward.sqrMagnitude < 0.01f ? Vector3.forward : inward.normalized;
                Vector3 side = new Vector3(inward.z, 0f, -inward.x);
                Vector3 lookAt = pos + Vector3.up * 0.55f;
                Debug.Log("[ChromaHide] store frame hider=" + i + " pos=" + pos + " paint=" + Game.DebugHiderPaint(i));
                // Frame from the room side, the direction a hunter actually approaches from.
                Vector3 closeCam = pos + inward * 2.6f + side * 0.8f + Vector3.up * 1.5f;
                Game.DebugPhotoCamera(closeCam.x, closeCam.y, closeCam.z, lookAt.x, lookAt.y, lookAt.z, 44f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("s1-spot-hider-" + i);
                Vector3 wideCam = pos + inward * 4.6f + side * 1.7f + Vector3.up * 1.9f;
                Game.DebugPhotoCamera(wideCam.x, wideCam.y, wideCam.z, lookAt.x, lookAt.y, lookAt.z, 52f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("s2-room-hider-" + i);
            }
            Game.DebugEndPhoto();

            // The aim shot: the hunter closes in on the best-camouflaged hider, rifle up.
            Vector3 targetPos = Game.DebugHiderPosition(bestHider);
            Vector3 approach = mapCenter - targetPos;
            approach.y = 0f;
            approach = approach.sqrMagnitude < 0.01f ? Vector3.forward : approach.normalized;
            Vector3 standPos = targetPos + approach * 2.3f;
            float faceYaw = Mathf.Atan2(targetPos.x - standPos.x, targetPos.z - standPos.z);
            Game.DebugTeleportHunter(standPos.x, standPos.z, faceYaw);
            yield return new WaitForSecondsRealtime(1f);
            Game.DebugClickAim();
            yield return new WaitForSecondsRealtime(0.3f);
            Game.DebugAimAtHider(bestHider);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("s3-hunter-aim-painted");
            Game.DebugFire();
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("s4-hunter-shot");

            // Your own paint job hiding you: the player painted for the room, tucked into a corner, hunt HUD live.
            Game.DebugSetRoleHider();
            Game.DebugStartRound();
            yield return new WaitForSecondsRealtime(2f);
            Game.DebugCamouflagePlayer(Game.Level);
            if (Game.Level == LevelId.Toymaker) Game.DebugTeleportPlayer(14.6f, 2.4f, 0.6f);
            else Game.DebugTeleportPlayer(-13.4f, -19.2f, -2.3f);
            Game.DebugPose(PoseName.Curl);
            yield return new WaitForSecondsRealtime(1f);
            Game.DebugSkipToHunt();
            yield return new WaitForSecondsRealtime(5.5f);
            yield return Capture("s5-player-camouflaged");
            Debug.Log("[ChromaHide] store capture finished");
        }

        private System.Collections.IEnumerator Capture(string name)
        {
            Camera captureCam = Camera.main;
            if (captureCam != null && Physics.Raycast(captureCam.transform.position, captureCam.transform.forward, out RaycastHit centerHit, 40f))
            {
                MeshRenderer hitRenderer = centerHit.collider.GetComponent<MeshRenderer>();
                Debug.Log("[ChromaHide] center hit " + name + " collider=" + centerHit.collider.name + " material=" + (hitRenderer != null && hitRenderer.sharedMaterial != null ? hitRenderer.sharedMaterial.name : "none") + " point=" + centerHit.point);
            }
            int visibleRenderers = 0;
            long visibleTriangles = 0;
            foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!r.isVisible) continue;
                visibleRenderers++;
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                for (int sub = 0; sub < mf.sharedMesh.subMeshCount; sub++) visibleTriangles += mf.sharedMesh.GetIndexCount(sub) / 3;
            }
            Debug.Log("[ChromaHide] visible " + name + " renderers=" + visibleRenderers + " tris=" + visibleTriangles);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, name + ".png"));
            yield return null;
            yield return new WaitForEndOfFrame();
            Debug.Log("[ChromaHide] captured " + name);
        }
    }
}
