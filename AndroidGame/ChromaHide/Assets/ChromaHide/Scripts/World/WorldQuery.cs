using System.Collections.Generic;
using UnityEngine;

namespace ChromaHide
{
    public class WorldQuery
    {
        public const int WorldMask = 1 << GameConfig.WorldLayer;
        private readonly RaycastHit[] buffer = new RaycastHit[8];

        public bool FirstHit(Vector3 origin, Vector3 direction, float maxDistance, out RaycastHit hit)
        {
            hit = default;
            float best = float.MaxValue;
            bool found = false;
            int count = Physics.RaycastNonAlloc(origin, direction.normalized, buffer, maxDistance, WorldMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (buffer[i].distance < best)
                {
                    best = buffer[i].distance;
                    hit = buffer[i];
                    found = true;
                }
            }
            return found;
        }

        public bool Blocked(Vector3 origin, Vector3 target, float margin = 0.08f)
        {
            Vector3 dir = target - origin;
            float dist = dir.magnitude;
            if (dist < 0.001f) return false;
            return FirstHit(origin, dir / dist, dist - margin, out _);
        }

        public Color ColorAt(RaycastHit hit, Color fallback)
        {
            if (hit.collider == null) return fallback;
            MeshRenderer renderer = hit.collider.GetComponent<MeshRenderer>();
            if (renderer == null) return fallback;
            return MaterialLibrary.BaseColorOf(renderer.sharedMaterial, fallback);
        }

        public Color SampleSurface(Vector3 origin, Vector3 direction, float maxDistance, Color fallback)
        {
            if (FirstHit(origin, direction, maxDistance, out RaycastHit hit)) return ColorAt(hit, fallback);
            return fallback;
        }
    }

    /// <summary>
    /// Third-person camera arm collision shared by the hider, hunter and spectator rigs. A camera
    /// may never sit behind a wall: when geometry is closer than the wanted boom length the arm
    /// shortens past the normal comfort minimum, and the smoothed position is re-clamped so fast
    /// swings cannot lag the camera into a doorway frame or bookcase.
    /// </summary>
    public static class CameraArm
    {
        public const float MinDistance = 0.16f;

        public static float SafeDistance(WorldQuery query, Vector3 pivot, Vector3 dir, float wanted, float skin = 0.2f)
        {
            if (query == null) return wanted;
            if (query.FirstHit(pivot, -dir, wanted + 0.3f, out RaycastHit hit))
            {
                float safe = hit.distance - skin;
                return Mathf.Clamp(Mathf.Min(wanted, safe), MinDistance, wanted);
            }
            return wanted;
        }

        public static Vector3 ClampLineOfSight(WorldQuery query, Vector3 pivot, Vector3 cameraPos, float skin = 0.12f)
        {
            if (query == null) return cameraPos;
            Vector3 toCam = cameraPos - pivot;
            float len = toCam.magnitude;
            if (len < 0.001f) return cameraPos;
            Vector3 dir = toCam / len;
            if (query.FirstHit(pivot, dir, len + 0.1f, out RaycastHit hit))
            {
                float safe = Mathf.Clamp(hit.distance - skin, MinDistance, len);
                return pivot + dir * safe;
            }
            return cameraPos;
        }
    }

    public class NavGrid
    {
        public readonly float Cell = 0.35f;
        public readonly float MinX;
        public readonly float MinZ;
        public readonly int Cols;
        public readonly int Rows;
        private readonly byte[] blocked;
        private readonly List<Rect2> rects;

        public struct Rect2
        {
            public float X1, X2, Z1, Z2;

            public Rect2(float x1, float x2, float z1, float z2)
            {
                X1 = x1;
                X2 = x2;
                Z1 = z1;
                Z2 = z2;
            }
        }

        private struct Node
        {
            public int Index;
            public float F;
        }

        private class MinHeap
        {
            private readonly List<Node> items = new List<Node>(256);

            public int Count => items.Count;

            public void Push(Node node)
            {
                items.Add(node);
                int i = items.Count - 1;
                while (i > 0)
                {
                    int p = (i - 1) >> 1;
                    if (items[p].F <= items[i].F) break;
                    (items[p], items[i]) = (items[i], items[p]);
                    i = p;
                }
            }

            public Node Pop()
            {
                Node top = items[0];
                int last = items.Count - 1;
                items[0] = items[last];
                items.RemoveAt(last);
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1;
                    int r = l + 1;
                    int m = i;
                    if (l < items.Count && items[l].F < items[m].F) m = l;
                    if (r < items.Count && items[r].F < items[m].F) m = r;
                    if (m == i) break;
                    (items[m], items[i]) = (items[i], items[m]);
                    i = m;
                }
                return top;
            }
        }

        public NavGrid(float x1, float x2, float z1, float z2, List<Rect2> roomRects, List<BoxCollider3D> colliders,
            float radius = 0.3f, float height = 1.7f)
        {
            MinX = x1;
            MinZ = z1;
            Cols = Mathf.CeilToInt((x2 - x1) / Cell);
            Rows = Mathf.CeilToInt((z2 - z1) / Cell);
            rects = roomRects;
            blocked = new byte[Cols * Rows];
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    float x = MinX + (c + 0.5f) * Cell;
                    float z = MinZ + (r + 0.5f) * Cell;
                    bool isBlocked = !InsideRects(x, z);
                    if (!isBlocked)
                    {
                        for (int i = 0; i < colliders.Count; i++)
                        {
                            BoxCollider3D col = colliders[i];
                            if (col.Tag == "player-barrier") continue;
                            if (col.OverlapsCapsule(x, 0.05f, z, radius, height))
                            {
                                isBlocked = true;
                                break;
                            }
                        }
                    }
                    blocked[r * Cols + c] = isBlocked ? (byte)1 : (byte)0;
                }
            }
        }

        private bool InsideRects(float x, float z)
        {
            for (int i = 0; i < rects.Count; i++)
            {
                Rect2 r = rects[i];
                if (x >= r.X1 && x <= r.X2 && z >= r.Z1 && z <= r.Z2) return true;
            }
            return false;
        }

        public Vector2Int ToCell(float x, float z)
        {
            return new Vector2Int(Mathf.FloorToInt((x - MinX) / Cell), Mathf.FloorToInt((z - MinZ) / Cell));
        }

        public Vector2 ToWorld(int c, int r)
        {
            return new Vector2(MinX + (c + 0.5f) * Cell, MinZ + (r + 0.5f) * Cell);
        }

        public bool IsFree(int c, int r)
        {
            if (c < 0 || r < 0 || c >= Cols || r >= Rows) return false;
            return blocked[r * Cols + c] == 0;
        }

        public bool IsFreeWorld(float x, float z)
        {
            Vector2Int cell = ToCell(x, z);
            return IsFree(cell.x, cell.y);
        }

        public Vector2Int? NearestFree(float x, float z)
        {
            Vector2Int start = ToCell(x, z);
            if (IsFree(start.x, start.y)) return start;
            for (int radius = 1; radius < 16; radius++)
            {
                for (int dr = -radius; dr <= radius; dr++)
                {
                    for (int dc = -radius; dc <= radius; dc++)
                    {
                        if (Mathf.Abs(dr) != radius && Mathf.Abs(dc) != radius) continue;
                        if (IsFree(start.x + dc, start.y + dr)) return new Vector2Int(start.x + dc, start.y + dr);
                    }
                }
            }
            return null;
        }

        public bool LineWalkable(float ax, float az, float bx, float bz)
        {
            float dist = Mathf.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az));
            int steps = Mathf.CeilToInt(dist / (Cell * 0.45f));
            for (int i = 0; i <= steps; i++)
            {
                float t = steps == 0 ? 0f : i / (float)steps;
                if (!IsFreeWorld(ax + (bx - ax) * t, az + (bz - az) * t)) return false;
            }
            return true;
        }

        public List<Vector2> FindPath(float startX, float startZ, float goalX, float goalZ)
        {
            List<Vector2> path = new List<Vector2>();
            Vector2Int? s = NearestFree(startX, startZ);
            Vector2Int? g = NearestFree(goalX, goalZ);
            if (!s.HasValue || !g.HasValue) return path;
            int startIdx = s.Value.y * Cols + s.Value.x;
            int goalIdx = g.Value.y * Cols + g.Value.x;
            if (startIdx == goalIdx)
            {
                path.Add(ToWorld(g.Value.x, g.Value.y));
                return path;
            }

            int total = Cols * Rows;
            float[] gScore = new float[total];
            int[] came = new int[total];
            byte[] closed = new byte[total];
            for (int i = 0; i < total; i++)
            {
                gScore[i] = float.PositiveInfinity;
                came[i] = -1;
            }
            MinHeap open = new MinHeap();
            gScore[startIdx] = 0f;
            open.Push(new Node { Index = startIdx, F = Heuristic(s.Value.x, s.Value.y, g.Value.x, g.Value.y) });

            int[] dc = { 1, -1, 0, 0, 1, 1, -1, -1 };
            int[] dr = { 0, 0, 1, -1, 1, -1, 1, -1 };
            float[] cost = { 1f, 1f, 1f, 1f, 1.4142f, 1.4142f, 1.4142f, 1.4142f };

            while (open.Count > 0)
            {
                Node node = open.Pop();
                if (closed[node.Index] != 0) continue;
                if (node.Index == goalIdx) break;
                closed[node.Index] = 1;
                int c = node.Index % Cols;
                int r = node.Index / Cols;
                for (int d = 0; d < 8; d++)
                {
                    int nc = c + dc[d];
                    int nr = r + dr[d];
                    if (!IsFree(nc, nr)) continue;
                    if (dc[d] != 0 && dr[d] != 0 && (!IsFree(c + dc[d], r) || !IsFree(c, r + dr[d]))) continue;
                    int ni = nr * Cols + nc;
                    if (closed[ni] != 0) continue;
                    float ng = gScore[node.Index] + cost[d];
                    if (ng < gScore[ni])
                    {
                        gScore[ni] = ng;
                        came[ni] = node.Index;
                        open.Push(new Node { Index = ni, F = ng + Heuristic(nc, nr, g.Value.x, g.Value.y) * 1.02f });
                    }
                }
            }

            if (came[goalIdx] == -1) return path;
            List<Vector2> raw = new List<Vector2>();
            int cur = goalIdx;
            while (cur != -1)
            {
                raw.Add(ToWorld(cur % Cols, cur / Cols));
                if (cur == startIdx) break;
                cur = came[cur];
            }
            raw.Reverse();
            if (raw.Count <= 2)
            {
                path.AddRange(raw);
                return path;
            }

            path.Add(raw[0]);
            int i2 = 0;
            while (i2 < raw.Count - 1)
            {
                int j = raw.Count - 1;
                for (; j > i2 + 1; j--)
                {
                    if (LineWalkable(raw[i2].x, raw[i2].y, raw[j].x, raw[j].y)) break;
                }
                path.Add(raw[j]);
                i2 = j;
            }
            return path;
        }

        private static float Heuristic(int c, int r, int gc, int gr)
        {
            float dx = c - gc;
            float dr = r - gr;
            return Mathf.Sqrt(dx * dx + dr * dr);
        }
    }
}
