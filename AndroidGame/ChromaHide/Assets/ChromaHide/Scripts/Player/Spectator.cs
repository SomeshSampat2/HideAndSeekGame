using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChromaHide
{
    public enum SpectateKind
    {
        Hunter,
        Hider
    }

    /// <summary>
    /// Live view data for one watchable player. Whoever owns the player (the multiplayer avatar
    /// binding, or the solo seeker) refreshes it in place every frame.
    /// </summary>
    public class SpectateSubject
    {
        public object Key;
        public string Name = "";
        public SpectateKind Kind;
        public int Order;
        public Vector3 Position;
        public float Yaw;
        public float Pitch;
        public bool Aiming;
        public bool Climbing;
        public bool Painting;
        public float Height = 1f;

        public string Status
        {
            get { return Aiming ? "AIMING" : Painting ? "PAINTING" : Climbing ? "CLIMBING" : ""; }
        }
    }

    /// <summary>
    /// Follows another player with the same camera rig that player uses on their own screen, so
    /// a spectator sees exactly their point of view: the hunter's over-the-shoulder rifle camera
    /// or a hider's third-person chase camera. Targets come from <see cref="Roster"/>, which the
    /// owning mode refills every frame.
    /// </summary>
    public class Spectator
    {
        private const float HiderArm = 2.7f;
        private const float HunterArm = 3.1f;
        private const float HunterAimArm = 2f;

        public readonly List<SpectateSubject> Roster = new List<SpectateSubject>();
        public Action OnCut;

        public bool Active { get; private set; }
        public SpectateSubject Current { get; private set; }
        public int Count => Roster.Count;
        public int Index => Current != null ? Roster.IndexOf(Current) : -1;

        private readonly Camera camera;
        private readonly WorldQuery query;
        private Vector3 smoothPivot;
        private Vector3 currentCam;
        private Vector3 lastPosition;
        private float viewYaw;
        private float viewPitch;
        private float speed;
        private bool snap;
        private bool hasLast;

        public Spectator(Camera camera, WorldQuery query)
        {
            this.camera = camera;
            this.query = query;
        }

        /// <summary>Starts following the subject with this key, or the first subject on the roster.</summary>
        public bool Begin(object preferredKey = null)
        {
            if (Roster.Count == 0) return false;
            SpectateSubject pick = Roster[0];
            if (preferredKey != null)
            {
                for (int i = 0; i < Roster.Count; i++)
                    if (Equals(Roster[i].Key, preferredKey)) { pick = Roster[i]; break; }
            }
            Active = true;
            Follow(pick);
            return true;
        }

        public void End()
        {
            Active = false;
            Current = null;
            hasLast = false;
        }

        public void Cycle(int direction)
        {
            if (!Active || Roster.Count <= 1) return;
            int index = Mathf.Max(0, Index);
            index = (index + (direction >= 0 ? 1 : -1) + Roster.Count) % Roster.Count;
            Follow(Roster[index]);
        }

        private void Follow(SpectateSubject subject)
        {
            Current = subject;
            snap = true;
            hasLast = false;
            speed = 0f;
        }

        /// <summary>Moves the camera onto the current subject. Returns false when there is nobody to follow.</summary>
        public bool Update(float dt)
        {
            if (!Active) return false;
            if (Current != null && !Roster.Contains(Current)) Current = null;
            if (Current == null)
            {
                if (Roster.Count == 0) return false;
                Follow(Roster[0]);
            }

            SpectateSubject s = Current;
            Vector3 flat = s.Position;
            if (hasLast && dt > 0.0001f)
            {
                float dx = flat.x - lastPosition.x;
                float dz = flat.z - lastPosition.z;
                speed = MathX.Damp(speed, Mathf.Sqrt(dx * dx + dz * dz) / dt, 8f, dt);
            }
            lastPosition = flat;
            hasLast = true;

            if (snap)
            {
                viewYaw = s.Yaw;
                viewPitch = s.Pitch;
            }
            else
            {
                viewYaw = MathX.DampAngle(viewYaw, s.Yaw, 22f, dt);
                viewPitch = MathX.Damp(viewPitch, s.Pitch, 22f, dt);
            }

            if (s.Kind == SpectateKind.Hunter) FollowHunter(s, dt);
            else FollowHider(s, dt);

            if (snap)
            {
                snap = false;
                OnCut?.Invoke();
            }
            return true;
        }

        private static Vector3 Direction(float yaw, float pitch)
        {
            return new Vector3(
                Mathf.Sin(yaw) * Mathf.Cos(pitch),
                -Mathf.Sin(pitch),
                Mathf.Cos(yaw) * Mathf.Cos(pitch)).normalized;
        }

        private void FollowHunter(SpectateSubject s, float dt)
        {
            Vector3 right = new Vector3(Mathf.Cos(viewYaw), 0f, -Mathf.Sin(viewYaw));
            float shoulder = s.Aiming ? 0.68f : 0.5f;
            Vector3 shoulderOrigin = new Vector3(s.Position.x, s.Position.y + GameConfig.HunterCameraHeight, s.Position.z);
            float offset = shoulder;
            if (query.FirstHit(shoulderOrigin, right, shoulder + 0.25f, out RaycastHit shoulderHit))
                offset = Mathf.Max(0f, shoulderHit.distance - 0.18f);
            Vector3 pivot = shoulderOrigin + right * offset;

            if (snap || smoothPivot.sqrMagnitude < 0.0001f) smoothPivot = pivot;
            else
            {
                smoothPivot.x = MathX.Damp(smoothPivot.x, pivot.x, 20f, dt);
                smoothPivot.y = MathX.Damp(smoothPivot.y, pivot.y, 14f, dt);
                smoothPivot.z = MathX.Damp(smoothPivot.z, pivot.z, 20f, dt);
            }

            float wanted = s.Aiming ? HunterAimArm : HunterArm;
            Vector3 dir = Direction(viewYaw, viewPitch);
            float dist = CameraArm.SafeDistance(query, smoothPivot, dir, wanted, 0.22f);
            Vector3 desired = smoothPivot - dir * dist;

            if (snap || currentCam.sqrMagnitude < 0.0001f) currentCam = desired;
            else
            {
                float k = (desired - smoothPivot).sqrMagnitude < (currentCam - smoothPivot).sqrMagnitude ? 34f : 24f;
                currentCam.x = MathX.Damp(currentCam.x, desired.x, k, dt);
                currentCam.y = MathX.Damp(currentCam.y, desired.y, k, dt);
                currentCam.z = MathX.Damp(currentCam.z, desired.z, k, dt);
            }
            if (!snap) currentCam = CameraArm.ClampLineOfSight(query, smoothPivot, currentCam, 0.14f);

            camera.transform.position = currentCam;
            camera.transform.rotation = Quaternion.LookRotation(dir);
            float fov = s.Aiming ? 50f : speed > 3f ? 66f : 60f;
            camera.fieldOfView = snap ? fov : MathX.Damp(camera.fieldOfView, fov, 8f, dt);
        }

        private void FollowHider(SpectateSubject s, float dt)
        {
            Vector3 pivot = new Vector3(s.Position.x, s.Position.y + s.Height * 0.66f, s.Position.z);
            if (snap || smoothPivot.sqrMagnitude < 0.0001f) smoothPivot = pivot;
            else
            {
                smoothPivot.x = MathX.Damp(smoothPivot.x, pivot.x, 18f, dt);
                smoothPivot.y = MathX.Damp(smoothPivot.y, pivot.y, 12f, dt);
                smoothPivot.z = MathX.Damp(smoothPivot.z, pivot.z, 18f, dt);
            }

            Vector3 dir = Direction(viewYaw, viewPitch);
            float dist = CameraArm.SafeDistance(query, smoothPivot, dir, HiderArm, 0.22f);
            Vector3 desired = smoothPivot - dir * dist;

            if (snap || currentCam.sqrMagnitude < 0.0001f) currentCam = desired;
            else
            {
                float k = (desired - smoothPivot).sqrMagnitude < (currentCam - smoothPivot).sqrMagnitude ? 34f : 20f;
                currentCam = MathX.Damp(currentCam, desired, k, dt);
            }
            if (!snap) currentCam = CameraArm.ClampLineOfSight(query, smoothPivot, currentCam, 0.14f);

            camera.transform.position = currentCam;
            camera.transform.rotation = Quaternion.LookRotation(smoothPivot - currentCam);
            float fov = 60f + Mathf.Clamp01(speed / GameConfig.WalkSpeed) * 2.8f;
            camera.fieldOfView = snap ? fov : MathX.Damp(camera.fieldOfView, fov, 7f, dt);
        }
    }
}
