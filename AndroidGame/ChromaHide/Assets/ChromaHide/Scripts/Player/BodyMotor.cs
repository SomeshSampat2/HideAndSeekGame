using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChromaHide
{
    /// <summary>
    /// Kinematic body shared by the hider and the hunter. It walks, steps onto low edges, falls,
    /// and grips any wall or object it keeps pushing into: from there the stick climbs, shuffles
    /// sideways and hangs in place, and reaching the top mantles onto it.
    /// </summary>
    public class BodyMotor
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public bool Grounded = true;
        public bool Climbing;
        public Vector2 Face;
        public float BodyYaw;
        public float ClimbMoveSpeed;
        public float Radius = GameConfig.PlayerRadius;

        public Action<bool> OnClimbChanged;
        public Action OnLanded;

        private BoxCollider3D gripped;
        public BoxCollider3D Gripped => gripped;
        private float grip;
        private float lostTimer;
        private float regrip;

        public float HorizontalSpeed => Mathf.Sqrt(Velocity.x * Velocity.x + Velocity.z * Velocity.z);

        public void Teleport(Vector3 position)
        {
            Position = position;
            Velocity = Vector3.zero;
            Grounded = true;
            grip = 0f;
            regrip = 0f;
            ClimbMoveSpeed = 0f;
            if (Climbing)
            {
                Climbing = false;
                gripped = null;
                OnClimbChanged?.Invoke(false);
            }
        }

        public void Step(float dt, Vector2 move, float yaw, float maxSpeed, bool release, bool canClimb, float height, List<BoxCollider3D> cols)
        {
            Vector3 before = Position;
            if (regrip > 0f) regrip -= dt;
            if (Climbing) StepClimb(dt, move, release, maxSpeed, height, cols);
            else StepFree(dt, move, yaw, maxSpeed, canClimb, height, cols);
            float x = Position.x;
            float z = Position.z;
            Collision.ClampToZone(before, ref x, ref z);
            Position.x = x;
            Position.z = z;
        }

        private void StepFree(float dt, Vector2 move, float yaw, float maxSpeed, bool canClimb, float height, List<BoxCollider3D> cols)
        {
            Vector3 forward = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
            Vector3 right = new Vector3(Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));
            Vector3 wish = forward * move.y + right * move.x;
            Vector3 target = wish * maxSpeed;
            float k = Grounded ? 12f : 2.5f;
            Velocity.x = MathX.Damp(Velocity.x, target.x, k, dt);
            Velocity.z = MathX.Damp(Velocity.z, target.z, k, dt);
            if (Mathf.Abs(Velocity.x) < 0.005f) Velocity.x = 0f;
            if (Mathf.Abs(Velocity.z) < 0.005f) Velocity.z = 0f;

            float dx = Velocity.x * dt;
            float dz = Velocity.z * dt;
            MoveResult m = default;
            if (dx != 0f || dz != 0f)
            {
                m = Collision.MoveCapsule(Position.x, Position.z, dx, dz, Position.y, Radius, height, cols);
                float nx = m.X;
                float nz = m.Z;
                if ((m.HitX || m.HitZ) && Grounded)
                {
                    MoveResult up = Collision.MoveCapsule(Position.x, Position.z, dx, dz, Position.y + GameConfig.StepHeight, Radius, height, cols);
                    float gain = Mathf.Abs(up.X - Position.x) + Mathf.Abs(up.Z - Position.z) - Mathf.Abs(m.X - Position.x) - Mathf.Abs(m.Z - Position.z);
                    if (gain > 0.0005f)
                    {
                        float top = Collision.FloorUnder(up.X, up.Z, Position.y + GameConfig.StepHeight, Radius, cols);
                        if (Collision.CanStand(up.X, top, up.Z, Radius, height, cols))
                        {
                            nx = up.X;
                            nz = up.Z;
                            m = default;
                        }
                    }
                }
                if (m.HitX) Velocity.x = 0f;
                if (m.HitZ) Velocity.z = 0f;
                Position.x = nx;
                Position.z = nz;
            }

            float limit = Position.y + (Grounded ? GameConfig.StepHeight : 0.02f);
            float floor = Collision.FloorUnder(Position.x, Position.z, limit, Radius, cols);
            if (Grounded)
            {
                if (Position.y - floor > GameConfig.StepHeight + 0.02f) Grounded = false;
                else Position.y = floor;
            }
            if (!Grounded)
            {
                Velocity.y -= GameConfig.Gravity * dt;
                float ny = Position.y + Velocity.y * dt;
                if (ny <= floor + 0.0005f)
                {
                    ny = floor;
                    if (Velocity.y < -3f) OnLanded?.Invoke();
                    Velocity.y = 0f;
                    Grounded = true;
                }
                Position.y = ny;
            }
            else
            {
                Velocity.y = 0f;
            }

            // A light stick deflection is enough to take hold once the body is pressed into a
            // climbable face, so partial joystick input on touch does not stall the grip.
            if (canClimb && regrip <= 0f && wish.sqrMagnitude > 0.06f && (m.HitX || m.HitZ))
            {
                Vector2 n = Vector2.zero;
                BoxCollider3D c = null;
                if (m.HitX && (!m.HitZ || Mathf.Abs(wish.x) >= Mathf.Abs(wish.z)))
                {
                    c = m.BlockerX;
                    n = new Vector2(dx > 0f ? -1f : 1f, 0f);
                }
                else if (m.HitZ)
                {
                    c = m.BlockerZ;
                    n = new Vector2(0f, dz > 0f ? -1f : 1f);
                }
                if (c != null && c.Climbable && c.MaxY > Position.y + GameConfig.StepHeight + 0.05f
                    && Vector2.Dot(new Vector2(wish.x, wish.z).normalized, -n) > 0.5f)
                {
                    grip += dt;
                    if (grip >= GameConfig.ClimbGripTime) BeginClimb(c, n);
                }
                else
                {
                    grip = 0f;
                }
            }
            else
            {
                grip = Mathf.Max(0f, grip - dt * 3f);
            }
        }

        private void BeginClimb(BoxCollider3D c, Vector2 n)
        {
            gripped = c;
            Face = n;
            Climbing = true;
            Grounded = false;
            Velocity = Vector3.zero;
            grip = 0f;
            lostTimer = 0f;
            BodyYaw = Mathf.Atan2(-n.x, -n.y);
            OnClimbChanged?.Invoke(true);
        }

        private void EndClimb(bool grounded, bool pushOff)
        {
            Climbing = false;
            gripped = null;
            Grounded = grounded;
            ClimbMoveSpeed = 0f;
            regrip = 0.55f;
            Velocity = pushOff ? new Vector3(Face.x * 1.1f, 0f, Face.y * 1.1f) : Vector3.zero;
            OnClimbChanged?.Invoke(false);
        }

        private void StepClimb(float dt, Vector2 move, bool release, float maxSpeed, float height, List<BoxCollider3D> cols)
        {
            Vector3 f = new Vector3(-Face.x, 0f, -Face.y);
            Vector3 r = new Vector3(f.z, 0f, -f.x);
            float postureScale = Mathf.Clamp01(maxSpeed / GameConfig.WalkSpeed);
            float vert = Mathf.Clamp(move.y, -1f, 1f) * GameConfig.ClimbSpeed * postureScale;
            float lat = Mathf.Clamp(move.x, -1f, 1f) * GameConfig.ClimbSideSpeed * postureScale;
            float moveSpeed = Mathf.Sqrt(vert * vert + lat * lat);
            ClimbMoveSpeed = MathX.Damp(ClimbMoveSpeed, moveSpeed, 10f, dt);
            Velocity = Vector3.zero;
            if (release)
            {
                EndClimb(false, true);
                return;
            }

            float ox = Position.x;
            float oz = Position.z;
            if (Mathf.Abs(lat) > 0.01f)
            {
                MoveResult m = Collision.MoveCapsule(Position.x, Position.z, r.x * lat * dt, r.z * lat * dt, Position.y, Radius, height, cols);
                Position.x = m.X;
                Position.z = m.Z;
            }
            if (!Reattach(height, cols))
            {
                Position.x = ox;
                Position.z = oz;
                if (!Reattach(height, cols))
                {
                    lostTimer += dt;
                    if (lostTimer > 0.2f) EndClimb(false, false);
                    return;
                }
            }
            lostTimer = 0f;

            if (Mathf.Abs(vert) <= 0.01f) return;
            float y = Position.y;
            if (vert > 0f)
            {
                float head = Collision.HeadLimit(Position.x, Position.z, y, height, Radius, cols);
                float ny = Mathf.Min(y + vert * dt, head - height - 0.001f);
                Position.y = Mathf.Max(y, ny);
                if (gripped != null && Position.y >= gripped.MaxY - 0.32f && TryMantle(f, height, cols)) return;
            }
            else
            {
                float ny = y + vert * dt;
                float floor = Collision.FloorUnder(Position.x, Position.z, y + 0.02f, Radius, cols);
                if (ny <= floor)
                {
                    Position.y = floor;
                    EndClimb(true, false);
                    return;
                }
                Position.y = ny;
            }
            Reattach(height, cols);
        }

        private bool Reattach(float height, List<BoxCollider3D> cols)
        {
            float gap = Collision.ProbeFace(Position.x, Position.y, Position.z, -Face.x, -Face.y, Radius, height, GameConfig.ClimbReach, cols, out BoxCollider3D hit);
            if (gap < 0f) return false;
            gripped = hit;
            if (gap > 0.002f)
            {
                Position.x += -Face.x * (gap - 0.001f);
                Position.z += -Face.y * (gap - 0.001f);
            }
            return true;
        }

        private bool TryMantle(Vector3 f, float height, List<BoxCollider3D> cols)
        {
            float top = gripped.MaxY;
            float step = Radius + 0.08f;
            float tx = Position.x + f.x * step;
            float tz = Position.z + f.z * step;
            if (!Collision.CanStand(tx, top, tz, Radius, height, cols)) return false;
            Position = new Vector3(tx, top, tz);
            EndClimb(true, false);
            return true;
        }
    }
}
