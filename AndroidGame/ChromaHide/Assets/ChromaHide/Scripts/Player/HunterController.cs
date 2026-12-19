using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChromaHide
{
    public struct HunterShot
    {
        public Hider Hit;
        public Vector3 Point;
        public Vector3 Direction;
        public float Distance;
    }

    public class HunterController
    {
        // Positive pitch lifts the over-the-shoulder camera higher behind the hunter and tilts the
        // view slightly down over him (about 11.5 degrees) instead of sitting nearly level.
        public const float DefaultPitch = 0.20f;

        public readonly Camera Camera;
        public readonly Seeker Seeker;
        public readonly TouchInput Input;
        public Vector3 Position;
        public Vector3 Velocity;
        public Vector3 Eye;
        public Vector3 Forward;
        public float Yaw;
        public float Pitch = DefaultPitch;
        public float Speed;
        public bool Aiming;
        public bool CanFire = true;
        public int Ammo = 6;
        public int MaxAmmo = 6;
        public bool Reloading;
        public float ReloadTimer;
        public float Noise;

        public readonly BodyMotor Motor = new BodyMotor();
        public bool Climbing => Motor.Climbing;
        public float BodyYaw => bodyYawSmooth;
        public Action<bool> OnClimbChanged;
        public Action<string> OnFootstep;
        public Action<HunterShot> OnShot;
        public Action OnFireRequest;
        public Action OnReload;
        public Action OnReloaded;
        public Action OnEmpty;
        public Action<Hider> OnBump;

        private readonly WorldQuery query;
        private readonly List<BoxCollider3D> colliders;
        private readonly Func<float, float, string> surfaceLookup;
        private readonly List<BoxCollider3D> moveColliders = new List<BoxCollider3D>();
        private readonly BakedBody[] bakes = new BakedBody[4];
        private Vector3 pivot;
        private Vector3 smoothPivot;
        private Vector3 desiredCam;
        private Vector3 currentCam;
        private float cooldown;
        private float stepAccum;
        private float shake;
        private float cameraDistance = 3.1f;
        private float baseFov = 60f;
        private float bodyYawSmooth;
        private bool releaseRequested;

        public HunterController(Camera camera, Seeker seeker, TouchInput input, WorldQuery query, List<BoxCollider3D> colliders, Func<float, float, string> surfaceLookup)
        {
            Camera = camera;
            Seeker = seeker;
            Input = input;
            this.query = query;
            this.colliders = colliders;
            this.surfaceLookup = surfaceLookup;
            Motor.Radius = GameConfig.HunterRadius;
            Motor.OnClimbChanged = climbing =>
            {
                Seeker.SetClimbing(climbing);
                OnClimbChanged?.Invoke(climbing);
            };
            for (int i = 0; i < bakes.Length; i++) bakes[i] = new BakedBody();
        }

        public void RequestRelease()
        {
            releaseRequested = true;
        }

        public void Spawn(Vector3 pos, float yaw = 0f)
        {
            Position = pos;
            Velocity = Vector3.zero;
            Motor.Teleport(pos);
            bodyYawSmooth = yaw;
            Seeker.SetClimbing(false);
            Yaw = yaw;
            Pitch = DefaultPitch;
            Speed = 0f;
            Noise = 0f;
            Aiming = false;
            CanFire = true;
            Ammo = MaxAmmo;
            Reloading = false;
            ReloadTimer = 0f;
            cooldown = 0f;
            stepAccum = 0f;
            shake = 0f;
            Seeker.Possess(pos, yaw);
            UpdateCamera(0.016f, true);
        }

        public void SetAiming(bool aiming)
        {
            Aiming = aiming;
            Seeker.SetAim(aiming, Pitch);
        }

        public void Update(float dt, List<Hider> hiders)
        {
            if (Input.LookDelta.sqrMagnitude > 0f)
            {
                // TouchInput already applies the sensitivity setting to the raw drag.
                Yaw += Input.LookDelta.x * 0.0022f;
                Pitch -= (Input.InvertY ? -1f : 1f) * Input.LookDelta.y * 0.0022f;
                Pitch = Mathf.Clamp(Pitch, -0.55f, 0.95f);
            }
            if (CanFire && Input.GetMouseButton(1)) Aiming = true;
            else if (!CanFire || (!Input.IsMobile && !Input.GetMouseButton(1) && !TouchAimLock)) Aiming = false;

            cooldown = Mathf.Max(0f, cooldown - dt);

            if (Reloading)
            {
                ReloadTimer -= dt;
                if (ReloadTimer <= 0f)
                {
                    Reloading = false;
                    Ammo = MaxAmmo;
                    OnReloaded?.Invoke();
                }
            }

            bool sprint = Input.Key(KeyCode.LeftShift) || Input.Key(KeyCode.RightShift);
            float maxSpeed = Aiming ? 1.35f : sprint ? 3.75f : 2.7f;
            Vector2 move = Input.Move + Input.DebugMove;
            if (Input.Key(KeyCode.W)) move.y += 1f;
            if (Input.Key(KeyCode.S)) move.y -= 1f;
            if (Input.Key(KeyCode.D)) move.x += 1f;
            if (Input.Key(KeyCode.A)) move.x -= 1f;
            if (move.sqrMagnitude > 1f) move = move.normalized;

            List<BoxCollider3D> solids = hiders != null && hiders.Count > 0 ? BuildColliders(hiders) : colliders;
            bool release = releaseRequested || Input.KeyDown(KeyCode.Space);
            releaseRequested = false;
            Motor.Position = Position;
            Motor.Velocity = Velocity;
            Motor.Step(dt, move, Yaw, maxSpeed, release, true, GameConfig.HunterHeight, solids);
            Position = Motor.Position;
            Velocity = Motor.Velocity;

            Speed = Motor.Climbing ? Motor.ClimbMoveSpeed : Motor.HorizontalSpeed;
            Noise = Mathf.Clamp01(Speed / 3.75f);

            if (Motor.Climbing)
            {
                bodyYawSmooth = MathX.DampAngle(bodyYawSmooth, Motor.BodyYaw, 14f, dt);
                if (!Input.LookActive) Yaw = MathX.DampAngle(Yaw, Motor.BodyYaw, 2.6f, dt);
            }
            else
            {
                bodyYawSmooth = Yaw;
            }

            if (Speed > 0.08f && Motor.Grounded)
            {
                stepAccum += Speed * dt;
                float stride = sprint ? 1.05f : 0.9f;
                if (stepAccum > stride)
                {
                    stepAccum = 0f;
                    OnFootstep?.Invoke(SurfaceAt(Position.x, Position.z));
                }
            }

            foreach (Hider hider in hiders)
            {
                if (!hider.Alive) continue;
                float d = MathX.HorizontalDistance(hider.Position, Position);
                if (d < 0.62f && Position.y < 0.7f)
                {
                    hider.Startle();
                    OnBump?.Invoke(hider);
                }
            }

            Eye = new Vector3(Position.x, Position.y + GameConfig.HunterEyeHeight, Position.z);
            Forward = new Vector3(Mathf.Sin(Yaw) * Mathf.Cos(Pitch), -Mathf.Sin(Pitch), Mathf.Cos(Yaw) * Mathf.Cos(Pitch));

            Seeker.Position = Position;
            Seeker.Yaw = bodyYawSmooth;
            Seeker.SetAim(Aiming, Pitch);
            Seeker.SetReloading(Reloading);
            Seeker.Root.transform.position = Position;
            Seeker.Root.transform.rotation = Quaternion.Euler(0f, bodyYawSmooth * Mathf.Rad2Deg, 0f);

            Seeker.UpdateVisualOnly(dt, Speed);
            UpdateCamera(dt, false);
            UpdateRifleAimTarget();

            if (CanFire && Input.GetMouseButtonDown(0) && !Input.PaintMode && !Input.IsMobile)
            {
                if (OnFireRequest != null) OnFireRequest();
                else TryFire(hiders);
            }
        }

        public bool TouchAimLock { get; set; }

        public void SnapCamera()
        {
            UpdateCamera(0.016f, true);
        }

        public void Reload()
        {
            if (Reloading || Ammo >= MaxAmmo) return;
            Reloading = true;
            ReloadTimer = GameConfig.HunterReloadTime;
            OnReload?.Invoke();
        }

        public void FireNow(List<Hider> hiders)
        {
            TryFire(hiders);
        }

        private void TryFire(List<Hider> hiders)
        {
            if (!CanFire || Reloading || cooldown > 0f) return;
            if (Ammo <= 0)
            {
                OnEmpty?.Invoke();
                return;
            }

            Ammo--;
            cooldown = 0.45f;
            shake = 0.045f;

            Ray crosshairRay = Camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            float spread = Aiming ? 0.0022f : 0.007f;
            Vector3 dir = (crosshairRay.direction +
                Camera.transform.right * ((UnityEngine.Random.value - 0.5f) * spread) +
                Camera.transform.up * ((UnityEngine.Random.value - 0.5f) * spread)).normalized;
            Pitch = Mathf.Clamp(Pitch - (0.012f + UnityEngine.Random.value * 0.008f), -0.55f, 0.95f);

            Vector3 origin = crosshairRay.origin;
            Hider hitHider = null;
            Vector3 hitPoint = Vector3.zero;
            float hitDistance = float.MaxValue;

            for (int i = 0; i < hiders.Count; i++)
            {
                Hider hider = hiders[i];
                if (!hider.Alive) continue;
                BakedBody bake = bakes[Mathf.Min(i, bakes.Length - 1)];
                bake.Bake(hider.Character.Rig.Renderer);
                Ray ray = new Ray(origin, dir);
                if (!bake.Raycast(ray, hider.Character.Rig.Renderer.transform.localToWorldMatrix, out Vector3 point, out _, out _, out _))
                    continue;
                float distance = Vector3.Distance(origin, point);
                if (distance >= hitDistance) continue;
                // Occlude from the crosshair ray's own origin so the gun can never shoot through
                // a wall the camera is looking past.
                Vector3 toHit = point - origin;
                float shotLength = toHit.magnitude;
                if (shotLength > 0.01f && query.FirstHit(origin, toHit / shotLength, shotLength - 0.05f, out _)) continue;
                hitHider = hider;
                hitPoint = point;
                hitDistance = distance;
            }

            Vector3 endpoint;
            if (hitHider != null)
            {
                endpoint = hitPoint;
            }
            else
            {
                endpoint = query.FirstHit(origin, dir, 35f, out RaycastHit wall) ? wall.point : origin + dir * 30f;
            }

            Seeker.Kick(0.055f);
            Seeker.SetRifleTarget(endpoint);
            Seeker.ShotVisual(endpoint);
            OnShot?.Invoke(new HunterShot
            {
                Hit = hitHider,
                Point = endpoint,
                Direction = dir,
                Distance = hitHider != null ? hitDistance : 0f
            });

            if (Ammo <= 0 && CanFire) Reload();
        }

        private void UpdateRifleAimTarget()
        {
            Ray ray = Camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            Vector3 target = query.FirstHit(ray.origin, ray.direction, 14f, out RaycastHit hit)
                ? hit.point
                : ray.GetPoint(14f);
            Seeker.SetRifleTarget(target);
        }

        private List<BoxCollider3D> BuildColliders(List<Hider> hiders)
        {
            moveColliders.Clear();
            moveColliders.AddRange(colliders);
            foreach (Hider hider in hiders)
            {
                BoxCollider3D c = hider.GetCollider();
                if (c != null) moveColliders.Add(c);
            }
            return moveColliders;
        }

        private void UpdateCamera(float dt, bool snap)
        {
            Vector3 right = new Vector3(Mathf.Cos(Yaw), 0f, -Mathf.Sin(Yaw));
            float shoulder = Aiming ? 0.68f : 0.5f;
            Vector3 shoulderOrigin = new Vector3(Position.x, Position.y + GameConfig.HunterCameraHeight, Position.z);
            float offset = shoulder;
            if (query.FirstHit(shoulderOrigin, right, shoulder + 0.25f, out RaycastHit shoulderHit))
                offset = Mathf.Max(0f, shoulderHit.distance - 0.18f);
            pivot = shoulderOrigin + right * offset;

            if (snap || smoothPivot.sqrMagnitude < 0.0001f) smoothPivot = pivot;
            else
            {
                smoothPivot.x = MathX.Damp(smoothPivot.x, pivot.x, 20f, dt);
                smoothPivot.y = MathX.Damp(smoothPivot.y, pivot.y, 14f, dt);
                smoothPivot.z = MathX.Damp(smoothPivot.z, pivot.z, 20f, dt);
            }

            float wanted = Aiming ? 2f : cameraDistance;
            Vector3 dir = new Vector3(
                Mathf.Sin(Yaw) * Mathf.Cos(Pitch),
                -Mathf.Sin(Pitch),
                Mathf.Cos(Yaw) * Mathf.Cos(Pitch)).normalized;
            // Keep the arm inside the room, but never let the comfort minimum push it through a
            // wall: in corridors the arm shortens all the way to just in front of the obstacle.
            float dist = CameraArm.SafeDistance(query, smoothPivot, dir, wanted, 0.22f);
            desiredCam = smoothPivot - dir * dist;

            if (snap || currentCam.sqrMagnitude < 0.0001f) currentCam = desiredCam;
            else
            {
                float k = (desiredCam - smoothPivot).sqrMagnitude < (currentCam - smoothPivot).sqrMagnitude ? 34f : 24f;
                currentCam.x = MathX.Damp(currentCam.x, desiredCam.x, k, dt);
                currentCam.y = MathX.Damp(currentCam.y, desiredCam.y, k, dt);
                currentCam.z = MathX.Damp(currentCam.z, desiredCam.z, k, dt);
            }
            if (!snap) currentCam = CameraArm.ClampLineOfSight(query, smoothPivot, currentCam, 0.14f);

            Camera.transform.position = currentCam;
            Camera.transform.rotation = Quaternion.LookRotation(currentCam + dir * 10f - currentCam);
            float fov = Aiming ? 50f : Speed > 3f ? 66f : baseFov;
            Camera.fieldOfView = MathX.Damp(Camera.fieldOfView, fov, 8f, dt);

            if (shake > 0.0001f)
            {
                Camera.transform.position += new Vector3(
                    (UnityEngine.Random.value - 0.5f) * shake,
                    (UnityEngine.Random.value - 0.5f) * shake,
                    (UnityEngine.Random.value - 0.5f) * shake);
                shake = MathX.Damp(shake, 0f, 16f, dt);
            }
        }

        private string SurfaceAt(float x, float z)
        {
            return surfaceLookup != null ? surfaceLookup(x, z) : "wood";
        }
    }
}
