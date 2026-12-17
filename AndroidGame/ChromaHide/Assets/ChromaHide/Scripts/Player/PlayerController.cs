using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChromaHide
{
    public class PlayerController
    {
        public readonly Camera Camera;
        public readonly Character Character;
        public readonly TouchInput Input;

        private const float DefaultCameraDistance = 2.7f;
        // Positive pitch raises the camera above the character and tilts the view slightly down at
        // it (about 11.5 degrees). It used to sit level with the body and look straight ahead.
        public const float DefaultPitch = 0.20f;

        public Vector3 Position = new Vector3(0f, 0f, -3.2f);
        public Vector3 Velocity;
        public float Yaw;
        public float Pitch = DefaultPitch;
        public float CameraDistance = DefaultCameraDistance;
        public bool PaintMode;
        public bool Eyedropper;
        public bool Suspended;
        public float Speed;
        public bool CursorLocked;
        public readonly BodyMotor Motor = new BodyMotor();
        public bool Climbing => Motor.Climbing;
        public float BodyYaw => Character.Root.transform.eulerAngles.y * Mathf.Deg2Rad;

        public Action<bool> OnClimbChanged;
        public Action<string> OnFootstep;
        public Action<Vector2> OnEyedropper;
        public Action OnStrokeStart;
        public Action OnStrokeStop;
        public Action OnDrip;

        private readonly WorldQuery query;
        private readonly List<BoxCollider3D> colliders;
        private readonly Func<float, float, string> surfaceLookup;
        private readonly BakedBody baked = new BakedBody();
        private bool bakedValid;
        private float bakeTimer;
        private const float BakeInterval = 1f / 30f;
        private Vector3 pivot;
        private Vector3 smoothPivot;
        private Vector3 desiredCam;
        private Vector3 currentCam;
        private float stepAccum;
        private float shake;
        private float paintYaw;
        private float paintPitch = 0.24f;
        private float paintDist = 2.05f;
        private float paintTurnGoal;
        private bool paintTurning;
        private bool orbiting;
        private int dragMode; // 0 none, 1 paint, 2 orbit
        private bool pressMoved;
        private Vector2 pressPos;
        private float orbitAccum;
        private string lastHitPart;
        private Vector2 lastUV;
        private bool painting;
        private float dripTimer;
        private float dripSound;
        private float moteTimer;
        private float visualDrop;
        private float baseFov = 60f;
        private readonly GameObject ring;
        private readonly LineRenderer ringLine;
        private readonly ParticleSystem paintMotes;

        public PlayerController(Camera camera, Character character, TouchInput input, WorldQuery query, List<BoxCollider3D> colliders, Func<float, float, string> surfaceLookup)
        {
            Camera = camera;
            Character = character;
            Input = input;
            this.query = query;
            this.colliders = colliders;
            this.surfaceLookup = surfaceLookup;
            Motor.Radius = GameConfig.PlayerRadius;
            Motor.OnClimbChanged = HandleClimbChanged;

            ring = new GameObject("Brush Ring");
            ringLine = ring.AddComponent<LineRenderer>();
            ringLine.useWorldSpace = false;
            ringLine.loop = true;
            ringLine.positionCount = 40;
            ringLine.startWidth = 0.08f;
            ringLine.endWidth = 0.08f;
            ringLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ringLine.receiveShadows = false;
            ringLine.material = new Material(Shaders.Unlit);
            ringLine.material.SetFloat("_Surface", 1f);
            ringLine.material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            ringLine.material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            ringLine.material.SetFloat("_ZWrite", 0f);
            ringLine.material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            ringLine.material.renderQueue = 3100;
            for (int i = 0; i < 40; i++)
            {
                float a = i / 40f * MathX.Tau;
                ringLine.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f));
            }
            ring.SetActive(false);

            GameObject motes = new GameObject("Paint Motes");
            paintMotes = motes.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = paintMotes.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.34f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.034f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, MathX.Tau);
            main.gravityModifier = 0.18f;
            main.maxParticles = 96;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = paintMotes.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = paintMotes.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 34f;
            shape.radius = 0.018f;
            ParticleSystemRenderer renderer = paintMotes.GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(Shaders.Unlit);
            renderer.material.SetTexture("_BaseMap", CreateDotTexture());
            renderer.material.SetFloat("_Surface", 1f);
            renderer.material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            renderer.material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            renderer.material.SetFloat("_ZWrite", 0f);
            renderer.material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            renderer.material.renderQueue = 3050;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            Character.Root.transform.rotation = Quaternion.Euler(0f, Yaw * Mathf.Rad2Deg, 0f);
        }

        private bool snapCameraNext;

        public void ResetCamera()
        {
            currentCam = Vector3.zero;
            smoothPivot = Vector3.zero;
            // The next UpdateCamera call must place the rig instantly. Previously the zeroed
            // pivot was damped toward the body over ~0.3 s, so every round start, teleport and
            // watch exit made the camera visibly swoop in from the world origin.
            snapCameraNext = true;
            CameraDistance = DefaultCameraDistance;
            shake = 0f;
            Velocity = Vector3.zero;
            Motor.Velocity = Vector3.zero;
        }

        public void SnapCamera()
        {
            ResetCamera();
            UpdateCamera(0.016f, Character.GetHeight());
        }

        private bool releaseRequested;

        public void RequestRelease()
        {
            releaseRequested = true;
        }

        private void HandleClimbChanged(bool climbing)
        {
            Character.SetShadowVisible(!climbing);
            bakedValid = false;
            bakeTimer = 0f;
            OnClimbChanged?.Invoke(climbing);
        }

        private void SetPainting(bool active)
        {
            if (painting == active) return;
            painting = active;
            if (active) OnStrokeStart?.Invoke();
            else OnStrokeStop?.Invoke();
        }

        public void CancelStroke()
        {
            SetPainting(false);
            dragMode = 0;
            pressMoved = false;
            ring.SetActive(false);
        }

        public void Teleport(float x, float z, float? yaw = null, float y = 0f)
        {
            Position = new Vector3(x, y, z);
            Velocity = Vector3.zero;
            visualDrop = 0f;
            Motor.Teleport(Position);
            if (yaw.HasValue)
            {
                Yaw = yaw.Value;
                Character.Root.transform.rotation = Quaternion.Euler(0f, Yaw * Mathf.Rad2Deg, 0f);
            }
        }

        public bool SetPose(PoseName pose)
        {
            float height = Poses.Height(pose) * Character.Rig.Scale / GameConfig.BaseCharacterScale;
            if (height > Character.GetHeight() + 0.01f)
            {
                if (!Collision.CanStand(Position.x, Position.y, Position.z, GameConfig.PlayerRadius, height, colliders, Motor.Climbing ? Motor.Gripped : null)) return false;
            }
            Character.SetPose(pose);
            bakedValid = false;
            bakeTimer = 0f;
            return true;
        }

        public void EnterPaintMode()
        {
            PaintMode = true;
            Input.SetPaintMode(true);
            paintYaw = Yaw;
            paintPitch = Pitch;
            paintDist = CameraDistance;
            paintTurning = false;
            Velocity = Vector3.zero;
            Motor.Velocity = Vector3.zero;
            dragMode = 0;
            pressMoved = false;
            ring.SetActive(false);
            Camera.fieldOfView = baseFov;
            baked.Bake(Character.Rig.Renderer);
            bakedValid = true;
            bakeTimer = BakeInterval;
        }

        public void SetPaintOrbit(float yaw, float pitch, float dist)
        {
            paintYaw = yaw;
            paintPitch = pitch;
            paintDist = Mathf.Clamp(dist, 0.8f, 4f);
            paintTurning = false;
            currentCam = Vector3.zero;
        }

        public void TurnPaintCamera(float radians)
        {
            if (!PaintMode) return;
            paintTurnGoal = (paintTurning ? paintTurnGoal : paintYaw) + radians;
            paintTurning = true;
        }

        public void ExitPaintMode()
        {
            if (!PaintMode)
            {
                CancelStroke();
                Input.SetPaintMode(false);
                Eyedropper = false;
                return;
            }
            PaintMode = false;
            Input.SetPaintMode(false);
            CancelStroke();
            Eyedropper = false;
            dragMode = 0;
            Yaw = paintYaw;
            Pitch = paintPitch;
            CameraDistance = DefaultCameraDistance;
        }

        public void AddShake(float amount)
        {
            shake = Mathf.Max(shake, amount);
        }

        public void Update(float dt)
        {
            float height = Character.GetHeight();
            if (!PaintMode)
            {
                if (!Suspended && Input.LookDelta.sqrMagnitude > 0f)
                {
                    // TouchInput already applies the sensitivity setting to the raw drag.
                    Yaw += Input.LookDelta.x * 0.0022f;
                    Pitch -= (Input.InvertY ? -1f : 1f) * Input.LookDelta.y * 0.0022f;
                    Pitch = Mathf.Clamp(Pitch, -0.45f, 1.05f);
                }

                Vector2 move = Vector2.zero;
                if (!Suspended)
                {
                    move = Input.Move + Input.DebugMove;
                    if (Input.Key(KeyCode.W)) move.y += 1f;
                    if (Input.Key(KeyCode.S)) move.y -= 1f;
                    if (Input.Key(KeyCode.D)) move.x += 1f;
                    if (Input.Key(KeyCode.A)) move.x -= 1f;
                    if (move.sqrMagnitude > 1f) move = move.normalized;
                }

                PoseName pose = Character.GetPose();
                float maxSpeed = pose == PoseName.Stand ? GameConfig.WalkSpeed
                    : pose == PoseName.Crouch ? GameConfig.CrouchSpeed
                    : pose == PoseName.Sit ? GameConfig.SitSpeed
                    : pose == PoseName.Lie ? GameConfig.ProneSpeed
                    : GameConfig.CurlSpeed;
                bool release = !Suspended && (releaseRequested || Input.KeyDown(KeyCode.Space));
                releaseRequested = false;
                bool canClimb = true;

                float beforeY = Position.y;
                Motor.Position = Position;
                Motor.Velocity = Velocity;
                Motor.Step(dt, move, Yaw, maxSpeed, release, canClimb, height, colliders);
                Position = Motor.Position;
                Velocity = Motor.Velocity;
                height = Character.GetHeight();
                // Ease the visual body up/down when a step-up or ledge-drop snapped the collider,
                // instead of teleporting the mesh a third of a metre in a single frame.
                float stepDy = Position.y - beforeY;
                if (Motor.Grounded && !Motor.Climbing && Mathf.Abs(stepDy) > 0.015f && Mathf.Abs(stepDy) < 0.5f)
                    visualDrop = Mathf.Clamp(visualDrop - stepDy, -0.45f, 0.45f);

                Speed = Motor.Climbing ? Motor.ClimbMoveSpeed : Motor.HorizontalSpeed;
                if (Motor.Climbing)
                {
                    Character.Root.transform.rotation = Quaternion.Euler(0f,
                        MathX.DampAngle(Character.Root.transform.eulerAngles.y * Mathf.Deg2Rad, Motor.BodyYaw, 14f, dt) * Mathf.Rad2Deg, 0f);
                    if (!Input.LookActive) Yaw = MathX.DampAngle(Yaw, Motor.BodyYaw, 2.6f, dt);
                }
                else if (Speed > 0.08f)
                {
                    float targetYaw = Mathf.Atan2(Velocity.x, Velocity.z);
                    Character.Root.transform.rotation = Quaternion.Euler(0f,
                        MathX.DampAngle(Character.Root.transform.eulerAngles.y * Mathf.Deg2Rad, targetYaw, 12f, dt) * Mathf.Rad2Deg, 0f);
                    if (Motor.Grounded)
                    {
                        stepAccum += Speed * dt;
                        float stride = pose == PoseName.Crouch ? 0.55f : pose == PoseName.Lie ? 0.45f : 0.85f;
                        if (stepAccum > stride)
                        {
                            stepAccum = 0f;
                            OnFootstep?.Invoke(SurfaceAt(Position.x, Position.z));
                        }
                    }
                }
            }
            else
            {
                Speed = 0f;
                UpdatePaintMode(dt);
            }

            visualDrop = MathX.Damp(visualDrop, 0f, 18f, dt);
            if (Mathf.Abs(visualDrop) < 0.001f) visualDrop = 0f;
            Character.Root.transform.position = Position + Vector3.up * visualDrop;
            Character.Update(dt, Speed, Time.time);
            if (PaintMode)
            {
                bakeTimer -= dt;
                if (bakeTimer <= 0f)
                {
                    baked.Bake(Character.Rig.Renderer);
                    bakedValid = true;
                    bakeTimer = BakeInterval;
                }
            }
            if (!Suspended) UpdateCamera(dt, height);
        }

        private string SurfaceAt(float x, float z)
        {
            return surfaceLookup != null ? surfaceLookup(x, z) : "wood";
        }

        private void UpdatePaintMode(float dt)
        {
            if (!bakedValid)
            {
                baked.Bake(Character.Rig.Renderer);
                bakedValid = true;
            }

            if (Input.Key(KeyCode.LeftAlt) || Input.Key(KeyCode.RightAlt))
            {
                dragMode = 2;
            }

            if (Input.PrimaryPressed)
            {
                pressMoved = false;
                orbitAccum = 0f;
                pressPos = Input.PrimaryPosition;
                if (Eyedropper)
                {
                    OnEyedropper?.Invoke(Input.PrimaryPosition);
                    dragMode = 0;
                    return;
                }
                if (TryPaintRay(Input.PrimaryPosition, out _, out _, out _))
                {
                    dragMode = 1;
                    SetPainting(false);
                }
                else
                {
                    dragMode = 2;
                }
            }

            if (dragMode == 2 && Input.PrimaryDown)
            {
                if ((Input.PrimaryPosition - pressPos).sqrMagnitude > 25f) pressMoved = true;
                // A stroke that has not turned into a camera orbit yet may still start painting
                // the moment the brush touches the body, so rubbing in from the silhouette works.
                if (orbitAccum < 18f && TryPaintRay(Input.PrimaryPosition, out _, out _, out _))
                {
                    dragMode = 1;
                    SetPainting(false);
                }
            }

            bool orbit = !Input.PinchActive && (Input.LookActive || (Input.PrimaryDown && dragMode == 2));
            orbiting = orbit;
            if (orbit)
            {
                Vector2 delta = Input.PrimaryDown && dragMode == 2 ? Input.PrimaryDelta : Input.LookDelta;
                if (delta.sqrMagnitude > 0.01f) paintTurning = false;
                paintYaw -= delta.x * 0.004f;
                paintPitch += delta.y * 0.003f;
                paintPitch = Mathf.Clamp(paintPitch, -1.15f, 1.35f);
                orbitAccum += Mathf.Abs(delta.x) + Mathf.Abs(delta.y);
            }
            if (paintTurning)
            {
                paintYaw = Mathf.Lerp(paintYaw, paintTurnGoal, 1f - Mathf.Exp(-9f * dt));
                if (Mathf.Abs(paintTurnGoal - paintYaw) < 0.002f)
                {
                    paintYaw = paintTurnGoal;
                    paintTurning = false;
                }
            }
            if (Mathf.Abs(Input.PinchDelta) > 0.01f)
            {
                paintDist = Mathf.Clamp(paintDist - Input.PinchDelta * 0.004f, 0.8f, 4f);
            }

            if (Eyedropper)
            {
                ring.SetActive(false);
                SetPainting(false);
                lastHitPart = null;
                return;
            }

            Vector3 point = Vector3.zero;
            Vector2 uv = Vector2.zero;
            string part = "torso";
            Vector3 normal = Vector3.up;
            bool hit = !Input.PinchActive && TryPaintRay(Input.PrimaryPosition, out point, out uv, out part, out normal);
            if (dragMode == 1 && Input.PrimaryDown && hit)
            {
                if (!painting || lastHitPart != part)
                {
                    Character.Paint.Stamp(part, uv, 0.9f);
                    SetPainting(true);
                    lastHitPart = part;
                    dripTimer = 0f;
                    moteTimer = 0f;
                    EmitPaintMotes(point, normal, 5);
                }
                else
                {
                    Character.Paint.Stroke(part, lastUV, uv, 1f);
                    dripTimer += dt;
                    moteTimer += dt;
                    if (dripTimer > 0.045f) dripTimer = 0f;
                    if (moteTimer > 0.04f)
                    {
                        moteTimer = 0f;
                        EmitPaintMotes(point, normal, 2);
                    }
                }
                lastUV = uv;
                SpreadAcrossJoints(point, normal, part);
                dripSound += dt;
                if (dripSound > 0.22f)
                {
                    dripSound = 0f;
                    OnDrip?.Invoke();
                }
                ShowRing(point, uv, part);
            }
            else if (!Input.IsMobile && hit && !Input.PrimaryDown && !orbit)
            {
                // Hover preview so the brush always reads as a tool, not a cursor.
                ShowRing(point, uv, part);
                SetPainting(false);
                lastHitPart = null;
            }
            else
            {
                SetPainting(false);
                lastHitPart = null;
                ring.SetActive(false);
            }

            if (Input.PrimaryReleased && dragMode != 0)
            {
                if (dragMode == 2 && !pressMoved && !Eyedropper)
                {
                    OnEyedropper?.Invoke(Input.PrimaryPosition);
                }
                if (painting || dragMode == 1) Character.Paint.Flush(true);
                dragMode = 0;
                SetPainting(false);
                lastHitPart = null;
            }
        }

        private static Texture2D CreateDotTexture()
        {
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
            tex.Apply(false, false);
            return tex;
        }

        private void EmitPaintMotes(Vector3 point, Vector3 normal, int count)
        {
            if (paintMotes == null) return;
            paintMotes.transform.position = point + normal * 0.018f;
            paintMotes.transform.rotation = Quaternion.LookRotation(normal);
            ParticleSystem.MainModule main = paintMotes.main;
            Color c = Character.Paint.BrushColor;
            c.a = 0.78f;
            main.startColor = new ParticleSystem.MinMaxGradient(c);
            paintMotes.Emit(count);
        }

        private bool TryPaintRay(Vector2 screenPosition, out Vector3 point, out Vector2 uv, out string part)
        {
            return TryPaintRay(screenPosition, out point, out uv, out part, out _);
        }

        private bool TryPaintRay(Vector2 screenPosition, out Vector3 point, out Vector2 uv, out string part, out Vector3 normal)
        {
            point = Vector3.zero;
            uv = Vector2.zero;
            part = "torso";
            normal = Vector3.up;
            Ray ray = Camera.ScreenPointToRay(screenPosition);
            Matrix4x4 localToWorld = Character.Rig.Renderer.transform.localToWorldMatrix;
            if (!baked.Raycast(ray, localToWorld, out point, out uv, out part, out normal)) return false;
            return true;
        }

        private void SpreadAcrossJoints(Vector3 point, Vector3 normal, string directPart)
        {
            Matrix4x4 localToWorld = Character.Rig.Renderer.transform.localToWorldMatrix;
            Character.Paint.MuteCapture();
            try
            {
                baked.StampAdjacentParts(point, normal, directPart, Character.Paint.BrushSize,
                    localToWorld, Character.Paint, 0.38f);
            }
            finally
            {
                Character.Paint.UnmuteCapture();
            }
        }

        private void ShowRing(Vector3 point, Vector2 uv, string part)
        {
            ring.SetActive(true);
            ring.transform.position = point;
            Ray ray = Camera.ScreenPointToRay(Input.PrimaryPosition);
            Matrix4x4 localToWorld = Character.Rig.Renderer.transform.localToWorldMatrix;
            baked.Raycast(ray, localToWorld, out _, out _, out _, out Vector3 normal);
            ring.transform.rotation = Quaternion.FromToRotation(Vector3.forward, normal);
            float radius = Character.Paint.BrushSize;
            ring.transform.localScale = Vector3.one * radius;
            ringLine.widthMultiplier = Mathf.Max(0.002f, radius * 0.09f) / Mathf.Max(0.001f, radius);
            Color c = Character.Paint.BrushColor;
            ringLine.startColor = c;
            ringLine.endColor = c;
            ringLine.material.SetColor("_BaseColor", c);
        }

        private void UpdateCamera(float dt, float height)
        {
            float camYaw = PaintMode ? paintYaw : Yaw;
            float camPitch = PaintMode ? paintPitch : Pitch;
            float camDistance = PaintMode ? paintDist : CameraDistance;

            float pivotY = Position.y + height * 0.66f;
            pivot = new Vector3(Position.x, pivotY, Position.z);
            bool snap = snapCameraNext || smoothPivot.sqrMagnitude < 0.0001f;
            if (snap)
            {
                smoothPivot = pivot;
                snapCameraNext = false;
            }
            else
            {
                smoothPivot.x = MathX.Damp(smoothPivot.x, pivot.x, 18f, dt);
                smoothPivot.y = MathX.Damp(smoothPivot.y, pivot.y, 12f, dt);
                smoothPivot.z = MathX.Damp(smoothPivot.z, pivot.z, 18f, dt);
            }

            Vector3 dir = new Vector3(
                Mathf.Sin(camYaw) * Mathf.Cos(camPitch),
                -Mathf.Sin(camPitch),
                Mathf.Cos(camYaw) * Mathf.Cos(camPitch));
            float dist = CameraArm.SafeDistance(query, smoothPivot, dir, camDistance, 0.22f);
            desiredCam = smoothPivot - dir * dist;
            if (snap || currentCam.sqrMagnitude < 0.0001f) currentCam = desiredCam;
            else
            {
                // Pull in faster than we ease out so a doorframe or pillar never ends up between the
                // camera and the body while turning.
                float k = PaintMode ? 14f : 20f;
                if ((desiredCam - smoothPivot).sqrMagnitude < (currentCam - smoothPivot).sqrMagnitude) k = 34f;
                currentCam = MathX.Damp(currentCam, desiredCam, k, dt);
                currentCam = CameraArm.ClampLineOfSight(query, smoothPivot, currentCam, 0.14f);
            }
            Camera.transform.position = currentCam;
            Camera.transform.rotation = Quaternion.LookRotation(smoothPivot - currentCam);
            if (!PaintMode)
            {
                float speedFov = baseFov + Mathf.Clamp01(Speed / GameConfig.WalkSpeed) * 2.8f;
                Camera.fieldOfView = MathX.Damp(Camera.fieldOfView, speedFov, 7f, dt);
            }
            ApplyShake(dt);
        }

        private void ApplyShake(float dt)
        {
            if (shake <= 0.0001f) return;
            Camera.transform.position += new Vector3(
                (UnityEngine.Random.value - 0.5f) * shake,
                (UnityEngine.Random.value - 0.5f) * shake,
                (UnityEngine.Random.value - 0.5f) * shake);
            shake = MathX.Damp(shake, 0f, 14f, dt);
        }

        public void SetCursorLocked(bool locked)
        {
            CursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
