using System.Collections.Generic;
using Unity.Netcode;
using Unity.Collections;
using UnityEngine;

namespace ChromaHide
{
    /// <summary>
    /// Network shell for one participant. The owner writes movement/pose/paint input;
    /// the host writes identity, role and alive state. Visual rigs are bound locally by
    /// the MultiplayerGameMode, never replicated as objects.
    /// </summary>
    public class PlayerAvatar : NetworkBehaviour
    {
        public static readonly List<PlayerAvatar> All = new List<PlayerAvatar>();

        // Owner-written state
        public readonly NetworkVariable<Vector3> Pos = new NetworkVariable<Vector3>(Vector3.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<float> Yaw = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<float> LookYaw = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<float> Pitch = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<float> Speed = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<byte> Pose = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<bool> Climbing = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<bool> InPaintMode = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<float> AimPitch = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<bool> Aiming = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<bool> Reloading = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<FixedString64Bytes> SessionPlayerId = new NetworkVariable<FixedString64Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<FixedString32Bytes> DisplayName = new NetworkVariable<FixedString32Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        // Host-written state
        public readonly NetworkVariable<byte> Role = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<bool> Alive = new NetworkVariable<bool>(true, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> Slot = new NetworkVariable<int>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        // Local visual binding, assigned by MultiplayerGameMode on each peer. Never replicated.
        [System.NonSerialized] public Character HiderVisual;
        public bool VisualReady;
        [System.NonSerialized] public readonly List<byte[]> PendingPaint = new List<byte[]>();

        public override void OnNetworkSpawn()
        {
            if (!All.Contains(this)) All.Add(this);
        }

        public override void OnNetworkDespawn()
        {
            All.Remove(this);
        }

        public bool IsHunter => Role.Value == 1;

        [ServerRpc]
        public void SubmitPaintOpsServerRpc(byte[] batch)
        {
            if (batch == null || batch.Length == 0 || batch.Length > GameConfig.MpMaxPaintBatch) return;
            PaintOpsClientRpc(batch);
        }

        [ClientRpc]
        public void PaintOpsClientRpc(byte[] batch)
        {
            if (IsOwner) return;
            if (HiderVisual != null)
            {
                PaintOps.Apply(batch, HiderVisual.Paint);
            }
            else
            {
                if (PendingPaint.Count < 24) PendingPaint.Add(batch);
            }
        }

        public void FlushPendingPaint()
        {
            if (HiderVisual == null) return;
            foreach (byte[] batch in PendingPaint) PaintOps.Apply(batch, HiderVisual.Paint);
            PendingPaint.Clear();
        }

        [ServerRpc]
        public void FireServerRpc(Vector3 origin, Vector3 dir)
        {
            RoundState round = RoundState.Instance;
            if (round != null) round.ServerResolveShot(this, origin, dir);
        }

        [ServerRpc]
        public void ReloadServerRpc()
        {
            RoundState round = RoundState.Instance;
            if (round != null) round.ServerRequestReload(this);
        }
    }
}
