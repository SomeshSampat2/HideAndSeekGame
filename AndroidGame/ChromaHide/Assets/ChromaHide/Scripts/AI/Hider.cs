using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChromaHide
{
    public enum HiderState
    {
        Move,
        Hide,
        Flee,
        Dying,
        Dead
    }

    public struct HidingSpot
    {
        public float X;
        public float Z;
        public float Yaw;
        public PoseName Pose;

        public HidingSpot(float x, float z, float yaw, PoseName pose)
        {
            X = x;
            Z = z;
            Yaw = yaw;
            Pose = pose;
        }
    }

    public struct HiderPlan
    {
        public Vector2 Spawn;
        public HidingSpot Spot;

        public HiderPlan(Vector2 spawn, HidingSpot spot)
        {
            Spawn = spawn;
            Spot = spot;
        }
    }

    public class Hider
    {
        public static readonly HiderPlan[] Plans =
        {
            new HiderPlan(new Vector2(-11.5f, -16.5f), new HidingSpot(-10.5f, -19.3f, 0f, PoseName.Curl)),
            new HiderPlan(new Vector2(9.2f, -9f), new HidingSpot(13.8f, -13.4f, 0f, PoseName.Curl)),
            new HiderPlan(new Vector2(10.8f, 2f), new HidingSpot(14f, -4.3f, 0f, PoseName.Curl))
        };

        private static readonly HidingSpot[] AltSpots =
        {
            new HidingSpot(-9f, -13.6f, -Mathf.PI * 0.5f, PoseName.Lie),
            new HidingSpot(-13.9f, -8f, Mathf.PI * 0.5f, PoseName.Curl),
            new HidingSpot(-13.9f, -1.5f, Mathf.PI * 0.5f, PoseName.Curl),
            new HidingSpot(8.9f, -13.4f, 0f, PoseName.Curl),
            new HidingSpot(13.2f, -5.8f, -Mathf.PI * 0.5f, PoseName.Lie),
            new HidingSpot(12.9f, 3.4f, Mathf.PI, PoseName.Lie),
            new HidingSpot(6.3f, -11.4f, 0f, PoseName.Curl),
            new HidingSpot(-5.8f, -11.4f, 0f, PoseName.Curl)
        };

        public readonly Character Character;
        public readonly int Index;
        public Vector3 Position;
        public float Yaw;
        public HiderState State = HiderState.Move;
        public bool Alive = true;
        public float Tension;
        public string PaintHex = GameConfig.CharacterBaseHex;

        public Action<Vector3, float> OnBreath;
        public Action<Vector3, float> OnFootstep;
        public Action OnBolt;

        private readonly NavGrid nav;
        private readonly List<BoxCollider3D> colliders;
        private readonly WorldQuery query;
        private HidingSpot spot;
        private List<Vector2> path = new List<Vector2>();
        private int pathIndex;
        private float speed;
        private float time;
        private float stepAccum;
        private float breathTimer = 2f;
        private float deathTimer;
        private Color paintColor = MathX.Hex(GameConfig.CharacterBaseHex);
        private Vector3 lastHunterPosition;

        public Hider(Transform parent, NavGrid nav, List<BoxCollider3D> colliders, WorldQuery query, int index, MaterialLibrary library)
        {
            this.nav = nav;
            this.colliders = colliders;
            this.query = query;
            Index = index;
            Character = new Character(512, library.WeaveNormal, library);
            Character.Root.transform.SetParent(parent, false);
            Character.Root.SetActive(false);
        }

        public void Reset(int planIndex)
        {
            HiderPlan plan = Plans[planIndex % Plans.Length];
            Alive = true;
            State = HiderState.Move;
            Tension = 0f;
            speed = 0f;
            deathTimer = 0f;
            stepAccum = 0f;
            breathTimer = 1.5f + UnityEngine.Random.value * 2f;
            PaintHex = GameConfig.CharacterBaseHex;
            paintColor = MathX.Hex(PaintHex);

            Character.Paint.Reset();
            Character.SetPose(PoseName.Stand);
            Character.Root.transform.localScale = Vector3.one;

            Vector2 spawn = Resolve(plan.Spawn.x, plan.Spawn.y);
            Position = new Vector3(spawn.x, 0f, spawn.y);
            Vector2 resolvedSpot = Resolve(plan.Spot.X, plan.Spot.Z);
            spot = new HidingSpot(resolvedSpot.x, resolvedSpot.y, plan.Spot.Yaw, plan.Spot.Pose);
            Yaw = plan.Spot.Yaw;
            Character.Root.SetActive(true);
            Character.Root.transform.position = Position;
            Character.Root.transform.rotation = Quaternion.Euler(0f, Yaw * Mathf.Rad2Deg, 0f);
            path = nav.FindPath(Position.x, Position.z, spot.X, spot.Z);
            pathIndex = 0;
            if (path.Count == 0) Settle();
        }

        public void ResetForMenu()
        {
            Alive = false;
            State = HiderState.Dead;
            Character.Root.SetActive(false);
        }

        public void BeginHunt()
        {
            if (!Alive) return;
            if (State != HiderState.Hide) Settle();
            Tension = 0f;
        }

        public BoxCollider3D GetCollider()
        {
            if (!Alive) return null;
            float r = 0.3f;
            return new BoxCollider3D(Position.x - r, Position.x + r, 0f, Character.GetHeight(), Position.z - r, Position.z + r, "hider");
        }

        public Color GetPaintColor()
        {
            return paintColor;
        }

        public void Startle()
        {
            if (!Alive || State != HiderState.Hide) return;
            Tension = 1.1f;
            Bolt();
        }

        public bool Hit()
        {
            if (!Alive) return false;
            Alive = false;
            State = HiderState.Dying;
            deathTimer = 0.9f;
            speed = 0f;
            Character.SetPose(PoseName.Lie);
            return true;
        }

        public void Update(float dt, Vector3 hunterPos, Vector3 hunterEye, Vector3 hunterForward, bool huntActive)
        {
            time += dt;
            if (State == HiderState.Dead) return;

            if (State == HiderState.Dying)
            {
                deathTimer -= dt;
                float t = Mathf.Clamp01(deathTimer / 0.9f);
                Character.Root.transform.position = new Vector3(Position.x, -(1f - t) * 0.35f, Position.z);
                Character.Root.transform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, t);
                Character.Update(dt * 0.6f, 0f, time);
                if (deathTimer <= 0f)
                {
                    State = HiderState.Dead;
                    Character.Root.SetActive(false);
                }
                return;
            }

            float dx = hunterPos.x - Position.x;
            float dz = hunterPos.z - Position.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            lastHunterPosition = hunterPos;

            if (State == HiderState.Move || State == HiderState.Flee)
            {
                bool arrived = FollowPath(dt, State == HiderState.Flee ? 3.05f : 2.35f);
                if (arrived) Settle();
            }
            else if (State == HiderState.Hide)
            {
                if (huntActive)
                {
                    bool looking = HunterLooking(hunterPos, hunterForward);
                    Vector3 chest = new Vector3(Position.x, Character.GetHeight() * 0.55f, Position.z);
                    bool los = !query.Blocked(hunterEye, chest, 0.12f);
                    if (los && dist < 3.3f)
                    {
                        float pressure = Mathf.Clamp01(1f - dist / 3.3f);
                        if (looking || dist < 1.15f) Tension += dt * (0.45f + pressure * 1.9f);
                    }
                    else
                    {
                        Tension -= dt * 0.55f;
                    }
                    Tension = Mathf.Clamp(Tension, 0f, 1.2f);
                    if (Tension > 1f) Bolt();
                }
                else
                {
                    Tension = 0f;
                }

                breathTimer -= dt;
                if (breathTimer <= 0f && dist < 8f)
                {
                    breathTimer = 2.1f + UnityEngine.Random.value * 2.6f;
                    OnBreath?.Invoke(Position, Mathf.Clamp(1f - dist / 8f, 0.08f, 1f));
                }
            }

            Character.Root.transform.position = Position;
            Character.Root.transform.rotation = Quaternion.Euler(0f, Yaw * Mathf.Rad2Deg, 0f);
            Character.Update(dt, speed, time);
        }

        private bool HunterLooking(Vector3 hunterPos, Vector3 forward)
        {
            float fx = forward.x;
            float fz = forward.z;
            float len = Mathf.Sqrt(fx * fx + fz * fz);
            if (len < 1e-6f) return false;
            float dx = Position.x - hunterPos.x;
            float dz = Position.z - hunterPos.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            if (dist < 0.001f) return true;
            return ((dx / dist) * fx + (dz / dist) * fz) / len > 0.18f;
        }

        private bool FollowPath(float dt, float speedValue)
        {
            if (pathIndex >= path.Count) return true;
            Vector2 target = path[pathIndex];
            Vector3 delta = new Vector3(target.x - Position.x, 0f, target.y - Position.z);
            float dist = delta.magnitude;
            if (dist < 0.25f)
            {
                pathIndex++;
                return pathIndex >= path.Count;
            }
            delta /= dist;
            Yaw = MathX.DampAngle(Yaw, Mathf.Atan2(delta.x, delta.z), 9f, dt);
            MoveResult moved = Collision.MoveCapsule(Position.x, Position.z, delta.x * speedValue * dt, delta.z * speedValue * dt,
                0f, GameConfig.HiderRadius, 1.52f, colliders);
            Position.x = moved.X;
            Position.z = moved.Z;
            speed = speedValue;
            if (moved.HitX || moved.HitZ) pathIndex = Mathf.Min(path.Count, pathIndex + 1);
            stepAccum += speedValue * dt;
            if (stepAccum > 0.72f)
            {
                stepAccum = 0f;
                OnFootstep?.Invoke(Position, 0.9f);
            }
            return false;
        }

        private void Settle()
        {
            Position = new Vector3(spot.X, 0f, spot.Z);
            Yaw = spot.Yaw;
            speed = 0f;
            State = HiderState.Hide;
            Tension = 0f;
            pathIndex = path.Count;
            Character.SetPose(spot.Pose);
            Character.Root.transform.position = Position;
            Character.Root.transform.rotation = Quaternion.Euler(0f, Yaw * Mathf.Rad2Deg, 0f);
            PaintForSpot();
        }

        private void Bolt()
        {
            HidingSpot? chosen = PickEscapeSpot();
            if (!chosen.HasValue)
            {
                Tension = 0f;
                return;
            }
            spot = chosen.Value;
            State = HiderState.Flee;
            Tension = 0f;
            Character.SetPose(PoseName.Stand);
            path = nav.FindPath(Position.x, Position.z, spot.X, spot.Z);
            pathIndex = 0;
            OnBolt?.Invoke();
            if (path.Count == 0) Settle();
        }

        private HidingSpot? PickEscapeSpot()
        {
            HidingSpot? best = null;
            float bestScore = float.NegativeInfinity;
            Vector3 hunter = lastHunterPosition;
            foreach (HidingSpot raw in AltSpots)
            {
                Vector2 p = Resolve(raw.X, raw.Z);
                float dHunter = Mathf.Sqrt((p.x - hunter.x) * (p.x - hunter.x) + (p.y - hunter.z) * (p.y - hunter.z));
                float dSelf = Mathf.Sqrt((p.x - Position.x) * (p.x - Position.x) + (p.y - Position.z) * (p.y - Position.z));
                if (dHunter < 5.5f || dSelf < 3.5f) continue;
                float score = dSelf * 0.35f + dHunter * 0.65f + UnityEngine.Random.value * 1.5f;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = new HidingSpot(p.x, p.y, raw.Yaw, raw.Pose);
                }
            }
            return best;
        }

        private void PaintForSpot()
        {
            Color wall = SampleSurface("wall");
            Color low = SampleSurface("low");
            Color floor = SampleSurface("floor");
            string wallHex = MathX.ToHex(wall);
            string lowHex = MathX.ToHex(low);
            string floorHex = MathX.ToHex(floor);
            PaintSystem p = Character.Paint;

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

            p.SetBrushSize(0.08f);
            Mottle("torso", wall, 12);
            Mottle("head", wall, 4);
            Mottle("armL", wall, 3);
            Mottle("armR", wall, 3);
            Mottle("legL", low, 4);
            Mottle("legR", low, 4);
            p.SetOpacity(0.55f);
            p.SetBrushSize(0.05f);
            p.Flush(true);

            PaintHex = wallHex;
            paintColor = wall;
        }

        private void Mottle(string partName, Color baseColor, int count)
        {
            if (!BodyAtlas.Parts.TryGetValue(partName, out PartDef part)) return;
            PaintSystem p = Character.Paint;
            MathX.Hsv(baseColor, out float h, out float s, out float l);
            for (int i = 0; i < count; i++)
            {
                Color c = MathX.Hsv(
                    Mathf.Repeat(h + (UnityEngine.Random.value - 0.5f) * 0.02f, 1f),
                    Mathf.Clamp01(s + (UnityEngine.Random.value - 0.5f) * 0.08f),
                    Mathf.Clamp01(l + (UnityEngine.Random.value - 0.5f) * 0.1f));
                p.SetColor(c);
                p.SetBrushSize(0.04f + UnityEngine.Random.value * 0.08f);
                p.SetOpacity(0.12f + UnityEngine.Random.value * 0.18f);
                p.Stamp(partName, BodyAtlas.TileUV(part, 0.2f + UnityEngine.Random.value * 0.6f, 0.2f + UnityEngine.Random.value * 0.6f, p.Atlas));
            }
        }

        private Color SampleSurface(string kind)
        {
            float y = kind == "floor" ? 0.9f : kind == "low" ? 0.5f : 1.05f;
            Vector3 origin = new Vector3(Position.x, y, Position.z);
            if (kind == "floor")
            {
                if (query.FirstHit(origin, Vector3.down, 1.5f, out RaycastHit hit))
                {
                    return query.ColorAt(hit, new Color(0.23f, 0.2f, 0.16f));
                }
                return new Color(0.23f, 0.2f, 0.16f);
            }

            Vector3 back = new Vector3(-Mathf.Sin(spot.Yaw), 0f, -Mathf.Cos(spot.Yaw));
            foreach (float angle in new[] { 0f, 0.5f, -0.5f, 1f, -1f, 1.55f, -1.55f })
            {
                Vector3 dir = Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f) * back;
                if (query.FirstHit(origin, dir, 3.2f, out RaycastHit hit))
                {
                    return query.ColorAt(hit, kind == "low" ? new Color(0.16f, 0.15f, 0.12f) : new Color(0.2f, 0.19f, 0.16f));
                }
            }
            return kind == "low" ? new Color(0.16f, 0.15f, 0.12f) : new Color(0.2f, 0.19f, 0.16f);
        }

        private Vector2 Resolve(float x, float z)
        {
            Vector2Int? cell = nav.NearestFree(x, z);
            if (!cell.HasValue) return new Vector2(x, z);
            return nav.ToWorld(cell.Value.x, cell.Value.y);
        }
    }
}
