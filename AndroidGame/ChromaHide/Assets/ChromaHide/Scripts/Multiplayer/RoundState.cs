using Unity.Netcode;
using UnityEngine;

namespace ChromaHide
{
    /// <summary>
    /// Host-owned canonical round state. Phase transitions, the shared clock, ammo,
    /// hit results and the winner live here; every client derives presentation locally.
    /// </summary>
    public class RoundState : NetworkBehaviour
    {
        public static RoundState Instance;

        public const byte PhaseLoading = 0;
        public const byte PhasePrep = 1;
        public const byte PhaseHunt = 2;
        public const byte PhaseResults = 3;

        public readonly NetworkVariable<byte> Phase = new NetworkVariable<byte>(PhaseLoading);
        public readonly NetworkVariable<byte> Level = new NetworkVariable<byte>(0);
        public readonly NetworkVariable<byte> Winner = new NetworkVariable<byte>(0);
        public readonly NetworkVariable<double> PhaseEndTime = new NetworkVariable<double>(0.0);
        public readonly NetworkVariable<int> AliveHiders = new NetworkVariable<int>(0);
        public readonly NetworkVariable<int> HunterAmmo = new NetworkVariable<int>(GameConfig.MpHunterAmmo);
        public readonly NetworkVariable<bool> HunterReloading = new NetworkVariable<bool>(false);
        public readonly NetworkVariable<int> HunterShots = new NetworkVariable<int>(0);
        public readonly NetworkVariable<int> HunterHits = new NetworkVariable<int>(0);
        public readonly NetworkVariable<int> RoundId = new NetworkVariable<int>(0);

        private float lastFireTime = -99f;
        private double reloadEndTime;
        private readonly BakedBody[] hitBakes = new BakedBody[4];

        public override void OnNetworkSpawn()
        {
            Instance = this;
            for (int i = 0; i < hitBakes.Length; i++) hitBakes[i] = new BakedBody();
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!IsServer) return;
            if (HunterReloading.Value && NetworkManager.ServerTime.Time >= reloadEndTime)
            {
                HunterReloading.Value = false;
                HunterAmmo.Value = GameConfig.MpHunterAmmo;
            }
            if (Phase.Value != PhasePrep && Phase.Value != PhaseHunt) return;
            double now = NetworkManager.ServerTime.Time;
            if (now < PhaseEndTime.Value) return;
            if (Phase.Value == PhasePrep)
            {
                BeginHuntServer();
            }
            else
            {
                Winner.Value = AliveHiders.Value > 0 ? (byte)1 : (byte)2;
                Phase.Value = PhaseResults;
            }
        }

        public void ServerBeginPrep(float prepSeconds)
        {
            if (!IsServer) return;
            Phase.Value = PhasePrep;
            PhaseEndTime.Value = NetworkManager.ServerTime.Time + prepSeconds;
            HunterAmmo.Value = GameConfig.MpHunterAmmo;
            HunterReloading.Value = false;
            HunterShots.Value = 0;
            HunterHits.Value = 0;
            lastFireTime = -99f;
        }

        /// <summary>The server starts the hunter's reload; clients mirror it for sound and animation.</summary>
        public void ServerRequestReload(PlayerAvatar shooter)
        {
            if (!IsServer || shooter == null || !shooter.IsHunter) return;
            if (HunterReloading.Value || HunterAmmo.Value >= GameConfig.MpHunterAmmo) return;
            HunterReloading.Value = true;
            reloadEndTime = NetworkManager.ServerTime.Time + GameConfig.HunterReloadTime;
        }

        private void BeginHuntServer()
        {
            Phase.Value = PhaseHunt;
            PhaseEndTime.Value = NetworkManager.ServerTime.Time + GameConfig.MpHuntTime;
        }

        /// <summary>
        /// Validates the hunter's fire request and resolves it against the static world
        /// and the replicated hider bodies as the host sees them.
        /// </summary>
        public void ServerResolveShot(PlayerAvatar shooter, Vector3 origin, Vector3 dir)
        {
            if (!IsServer || shooter == null) return;
            if (Phase.Value != PhaseHunt) return;
            if (!shooter.IsHunter || !shooter.Alive.Value) return;
            if (HunterAmmo.Value <= 0) return;
            if (HunterReloading.Value) return;
            float now = Time.unscaledTime;
            if (now - lastFireTime < 0.4f) return;
            if (dir.sqrMagnitude < 0.5f) return;
            // The shot origin is the hunter's camera, which sits a few metres behind the body.
            // Reject anything sent from across the map.
            if ((origin - shooter.Pos.Value).sqrMagnitude > 100f) return;
            dir.Normalize();
            lastFireTime = now;

            HunterAmmo.Value--;
            HunterShots.Value++;
            if (HunterAmmo.Value <= 0) ServerRequestReload(shooter);

            MultiplayerGameMode mode = MultiplayerGameMode.Instance;
            Vector3 endpoint = origin + dir * 30f;
            PlayerAvatar victim = null;
            Vector3 victimPoint = Vector3.zero;
            float victimDistance = float.MaxValue;

            if (mode != null && mode.Query != null)
            {
                int bakeIndex = 0;
                foreach (PlayerAvatar avatar in PlayerAvatar.All)
                {
                    if (avatar.IsHunter || !avatar.Alive.Value) continue;
                    Character visual = avatar.HiderVisual;
                    if (visual == null || visual.Rig == null || visual.Rig.Renderer == null) continue;
                    BakedBody bake = hitBakes[Mathf.Min(bakeIndex++, hitBakes.Length - 1)];
                    bake.Bake(visual.Rig.Renderer);
                    Ray ray = new Ray(origin, dir);
                    if (!bake.Raycast(ray, visual.Rig.Renderer.transform.localToWorldMatrix, out Vector3 point, out _, out _, out _)) continue;
                    float distance = Vector3.Distance(origin, point);
                    if (distance >= victimDistance || distance > GameConfig.ShotRange) continue;
                    Vector3 eye = origin;
                    Vector3 toHit = point - eye;
                    float len = toHit.magnitude;
                    if (len > 0.01f && mode.Query.FirstHit(eye, toHit / len, len - 0.05f, out _)) continue;
                    victim = avatar;
                    victimPoint = point;
                    victimDistance = distance;
                }

                if (victim == null)
                {
                    endpoint = mode.Query.FirstHit(origin, dir, 35f, out RaycastHit wall) ? wall.point : origin + dir * 30f;
                }
                else
                {
                    endpoint = victimPoint;
                }
            }

            bool kill = false;
            if (victim != null)
            {
                HunterHits.Value++;
                victim.Alive.Value = false;
                kill = true;
                AliveHiders.Value = Mathf.Max(0, AliveHiders.Value - 1);
                if (AliveHiders.Value <= 0)
                {
                    Winner.Value = 2;
                    Phase.Value = PhaseResults;
                }
            }

            ulong victimId = victim != null ? victim.NetworkObjectId : 0UL;
            ShotFiredClientRpc(shooter.NetworkObjectId, origin, endpoint, victimId, kill);
        }

        [ClientRpc]
        private void ShotFiredClientRpc(ulong shooterNetId, Vector3 origin, Vector3 endpoint, ulong victimNetId, bool kill)
        {
            MultiplayerGameMode mode = MultiplayerGameMode.Instance;
            if (mode != null) mode.OnShotFired(shooterNetId, origin, endpoint, victimNetId, kill);
        }
    }
}
