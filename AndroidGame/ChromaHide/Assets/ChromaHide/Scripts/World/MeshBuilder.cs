using System.Collections.Generic;
using UnityEngine;

namespace ChromaHide
{
    /// <summary>
    /// Accumulates procedural geometry into one mesh. Every primitive is transformed by the
    /// current matrix stack so props can be authored in local space and stamped into the
    /// material batches of the mansion.
    /// </summary>
    /// <summary>
    /// Transform shared by every material batch in a Builder so a prop can be authored once
    /// in local space and stamped into several material meshes with matching transforms.
    /// </summary>
    public class TransformState
    {
        public Matrix4x4 Matrix = Matrix4x4.identity;
        public Matrix4x4 Normal = Matrix4x4.identity;
        private readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();

        public void Push(Matrix4x4 m)
        {
            stack.Push(Matrix);
            Matrix = Matrix * m;
            Normal = Matrix.inverse.transpose;
        }

        public void Pop()
        {
            Matrix = stack.Count > 0 ? stack.Pop() : Matrix4x4.identity;
            Normal = Matrix.inverse.transpose;
        }

        public void Reset()
        {
            stack.Clear();
            Matrix = Matrix4x4.identity;
            Normal = Matrix4x4.identity;
        }
    }

    public class MeshBuilder
    {
        public readonly List<Vector3> Vertices = new List<Vector3>(1024);
        public readonly List<Vector3> Normals = new List<Vector3>(1024);
        public readonly List<Vector2> Uvs = new List<Vector2>(1024);
        public readonly List<Color> Colors = new List<Color>(1024);
        public readonly List<int> Triangles = new List<int>(2048);
        public readonly TransformState Transform;

        public MeshBuilder(TransformState transform = null)
        {
            Transform = transform ?? new TransformState();
        }

        public int VertexCount => Vertices.Count;

        public void Push(Vector3 position, Quaternion rotation, Vector3 scale)
        {
            Transform.Push(Matrix4x4.TRS(position, rotation, scale));
        }

        public void Push(Matrix4x4 m)
        {
            Transform.Push(m);
        }

        public void Pop()
        {
            Transform.Pop();
        }

        public void ResetTransform()
        {
            Transform.Reset();
        }

        public int AddVertex(Vector3 p, Vector3 n, Vector2 uv, Color c)
        {
            int index = Vertices.Count;
            Vertices.Add(Transform.Matrix.MultiplyPoint3x4(p));
            Normals.Add(Transform.Normal.MultiplyVector(n).normalized);
            Uvs.Add(uv);
            Colors.Add(c);
            return index;
        }

        public void AddTriangle(int a, int b, int c)
        {
            Triangles.Add(a);
            Triangles.Add(b);
            Triangles.Add(c);
        }

        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Color color)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            AddQuadN(a, b, c, d, n, ua, ub, uc, ud, color);
        }

        /// <summary>
        /// Adds a quad with an explicit outward normal and fixes the winding so the face is
        /// visible from the outside under Unity's clockwise front-face convention.
        /// </summary>
        public void AddQuadN(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal,
            Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Color color)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f)
            {
                (b, d) = (d, b);
                (ub, ud) = (ud, ub);
            }
            int ia = AddVertex(a, normal, ua, color);
            int ib = AddVertex(b, normal, ub, color);
            int ic = AddVertex(c, normal, uc, color);
            int id = AddVertex(d, normal, ud, color);
            AddTriangle(ia, ib, ic);
            AddTriangle(ia, ic, id);
        }

        public void AddQuadSmooth(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd,
            Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Color color)
        {
            int ia = AddVertex(a, na, ua, color);
            int ib = AddVertex(b, nb, ub, color);
            int ic = AddVertex(c, nc, uc, color);
            int id = AddVertex(d, nd, ud, color);
            AddTriangle(ia, ib, ic);
            AddTriangle(ia, ic, id);
        }

        public void Box(Vector3 center, Vector3 size, float uvScale, Color color)
        {
            Vector3 h = size * 0.5f;
            // uvScale is metres per texture tile, matching the original web build.
            float s = 1f / Mathf.Max(0.01f, uvScale);
            Vector2 uvA = new Vector2(-h.z * s, -h.y * s);
            Vector2 uvB = new Vector2(-h.z * s, h.y * s);
            Vector2 uvC = new Vector2(h.z * s, h.y * s);
            Vector2 uvD = new Vector2(h.z * s, -h.y * s);
            // +X
            AddQuadN(center + new Vector3(h.x, -h.y, -h.z), center + new Vector3(h.x, h.y, -h.z),
                     center + new Vector3(h.x, h.y, h.z), center + new Vector3(h.x, -h.y, h.z), Vector3.right,
                     uvA, uvB, uvC, uvD, color);
            // -X
            AddQuadN(center + new Vector3(-h.x, -h.y, h.z), center + new Vector3(-h.x, h.y, h.z),
                     center + new Vector3(-h.x, h.y, -h.z), center + new Vector3(-h.x, -h.y, -h.z), Vector3.left,
                     uvA, uvB, uvC, uvD, color);
            // +Y
            Vector2 uvTopA = new Vector2(-h.x * s, -h.z * s);
            Vector2 uvTopB = new Vector2(-h.x * s, h.z * s);
            Vector2 uvTopC = new Vector2(h.x * s, h.z * s);
            Vector2 uvTopD = new Vector2(h.x * s, -h.z * s);
            AddQuadN(center + new Vector3(-h.x, h.y, -h.z), center + new Vector3(-h.x, h.y, h.z),
                     center + new Vector3(h.x, h.y, h.z), center + new Vector3(h.x, h.y, -h.z), Vector3.up,
                     uvTopA, uvTopB, uvTopC, uvTopD, color);
            // -Y
            AddQuadN(center + new Vector3(-h.x, -h.y, h.z), center + new Vector3(-h.x, -h.y, -h.z),
                     center + new Vector3(h.x, -h.y, -h.z), center + new Vector3(h.x, -h.y, h.z), Vector3.down,
                     uvTopA, uvTopB, uvTopC, uvTopD, color);
            // +Z
            Vector2 uvFrontA = new Vector2(-h.x * s, -h.y * s);
            Vector2 uvFrontB = new Vector2(-h.x * s, h.y * s);
            Vector2 uvFrontC = new Vector2(h.x * s, h.y * s);
            Vector2 uvFrontD = new Vector2(h.x * s, -h.y * s);
            AddQuadN(center + new Vector3(-h.x, -h.y, h.z), center + new Vector3(-h.x, h.y, h.z),
                     center + new Vector3(h.x, h.y, h.z), center + new Vector3(h.x, -h.y, h.z), Vector3.forward,
                     uvFrontA, uvFrontB, uvFrontC, uvFrontD, color);
            // -Z
            AddQuadN(center + new Vector3(h.x, -h.y, -h.z), center + new Vector3(h.x, h.y, -h.z),
                     center + new Vector3(-h.x, h.y, -h.z), center + new Vector3(-h.x, -h.y, -h.z), Vector3.back,
                     uvFrontA, uvFrontB, uvFrontC, uvFrontD, color);
        }

        public void Box(Vector3 center, Vector3 size, Quaternion rotation, float uvScale, Color color)
        {
            Push(center, rotation, Vector3.one);
            Box(Vector3.zero, size, uvScale, color);
            Pop();
        }

        private void Panel(Vector3 center, Vector3 normal, Vector3 axisU, Vector3 axisV, float uvScale, Color color)
        {
            float scale = 1f / Mathf.Max(0.01f, uvScale);
            Vector3 a = center - axisU - axisV;
            Vector3 b = center - axisU + axisV;
            Vector3 c = center + axisU + axisV;
            Vector3 d = center + axisU - axisV;
            float u = axisU.magnitude * scale;
            float v = axisV.magnitude * scale;
            AddQuadN(a, b, c, d, normal, new Vector2(-u, -v), new Vector2(-u, v), new Vector2(u, v), new Vector2(u, -v), color);
        }

        private void AddSmoothQuadIndices(int a, int b, int c, int d)
        {
            Vector3 geometric = Vector3.Cross(Vertices[b] - Vertices[a], Vertices[c] - Vertices[a]);
            Vector3 desired = Normals[a] + Normals[b] + Normals[c] + Normals[d];
            if (Vector3.Dot(geometric, desired) < 0f) (b, d) = (d, b);
            AddTriangle(a, b, c);
            AddTriangle(a, c, d);
        }

        private void RoundedEdgeX(Vector3 center, Vector3 h, Vector3 radius, int sy, int sz, int steps, Color color)
        {
            float cx0 = center.x - h.x + radius.x;
            float cx1 = center.x + h.x - radius.x;
            float cy = center.y + sy * (h.y - radius.y);
            float cz = center.z + sz * (h.z - radius.z);
            int row = steps + 1;
            int baseIndex = Vertices.Count;
            for (int end = 0; end <= 1; end++)
            {
                float x = end == 0 ? cx0 : cx1;
                for (int j = 0; j <= steps; j++)
                {
                    float t = j / (float)steps * Mathf.PI * 0.5f;
                    float cos = Mathf.Cos(t);
                    float sin = Mathf.Sin(t);
                    Vector3 offset = new Vector3(0f, sy * radius.y * cos, sz * radius.z * sin);
                    Vector3 n = new Vector3(0f, sy * cos / Mathf.Max(0.001f, radius.y), sz * sin / Mathf.Max(0.001f, radius.z)).normalized;
                    AddVertex(new Vector3(x, cy, cz) + offset, n, new Vector2(j / (float)steps, end), color);
                }
            }
            for (int j = 0; j < steps; j++)
            {
                int a = baseIndex + j;
                int b = baseIndex + j + 1;
                int c = baseIndex + row + j + 1;
                int d = baseIndex + row + j;
                AddSmoothQuadIndices(a, b, c, d);
            }
        }

        private void RoundedEdgeY(Vector3 center, Vector3 h, Vector3 radius, int sx, int sz, int steps, Color color)
        {
            float cx = center.x + sx * (h.x - radius.x);
            float cy0 = center.y - h.y + radius.y;
            float cy1 = center.y + h.y - radius.y;
            float cz = center.z + sz * (h.z - radius.z);
            int row = steps + 1;
            int baseIndex = Vertices.Count;
            for (int end = 0; end <= 1; end++)
            {
                float y = end == 0 ? cy0 : cy1;
                for (int j = 0; j <= steps; j++)
                {
                    float t = j / (float)steps * Mathf.PI * 0.5f;
                    float cos = Mathf.Cos(t);
                    float sin = Mathf.Sin(t);
                    Vector3 offset = new Vector3(sx * radius.x * cos, 0f, sz * radius.z * sin);
                    Vector3 n = new Vector3(sx * cos / Mathf.Max(0.001f, radius.x), 0f, sz * sin / Mathf.Max(0.001f, radius.z)).normalized;
                    AddVertex(new Vector3(cx, y, cz) + offset, n, new Vector2(j / (float)steps, end), color);
                }
            }
            for (int j = 0; j < steps; j++)
            {
                int a = baseIndex + j;
                int b = baseIndex + j + 1;
                int c = baseIndex + row + j + 1;
                int d = baseIndex + row + j;
                AddSmoothQuadIndices(a, b, c, d);
            }
        }

        private void RoundedEdgeZ(Vector3 center, Vector3 h, Vector3 radius, int sx, int sy, int steps, Color color)
        {
            float cx = center.x + sx * (h.x - radius.x);
            float cy = center.y + sy * (h.y - radius.y);
            float cz0 = center.z - h.z + radius.z;
            float cz1 = center.z + h.z - radius.z;
            int row = steps + 1;
            int baseIndex = Vertices.Count;
            for (int end = 0; end <= 1; end++)
            {
                float z = end == 0 ? cz0 : cz1;
                for (int j = 0; j <= steps; j++)
                {
                    float t = j / (float)steps * Mathf.PI * 0.5f;
                    float cos = Mathf.Cos(t);
                    float sin = Mathf.Sin(t);
                    Vector3 offset = new Vector3(sx * radius.x * cos, sy * radius.y * sin, 0f);
                    Vector3 n = new Vector3(sx * cos / Mathf.Max(0.001f, radius.x), sy * sin / Mathf.Max(0.001f, radius.y), 0f).normalized;
                    AddVertex(new Vector3(cx, cy, z) + offset, n, new Vector2(j / (float)steps, end), color);
                }
            }
            for (int j = 0; j < steps; j++)
            {
                int a = baseIndex + j;
                int b = baseIndex + j + 1;
                int c = baseIndex + row + j + 1;
                int d = baseIndex + row + j;
                AddSmoothQuadIndices(a, b, c, d);
            }
        }

        private void RoundedCorner(Vector3 center, Vector3 h, Vector3 radius, int sx, int sy, int sz, int steps, Color color)
        {
            Vector3 c0 = center + new Vector3(sx * (h.x - radius.x), sy * (h.y - radius.y), sz * (h.z - radius.z));
            int row = steps + 1;
            int baseIndex = Vertices.Count;
            for (int ip = 0; ip <= steps; ip++)
            {
                float phi = ip / (float)steps * Mathf.PI * 0.5f;
                for (int it = 0; it <= steps; it++)
                {
                    float theta = it / (float)steps * Mathf.PI * 0.5f;
                    Vector3 unit = new Vector3(
                        sx * Mathf.Sin(phi) * Mathf.Cos(theta),
                        sy * Mathf.Cos(phi),
                        sz * Mathf.Sin(phi) * Mathf.Sin(theta));
                    Vector3 offset = Vector3.Scale(unit, radius);
                    Vector3 n = new Vector3(
                        unit.x / Mathf.Max(0.001f, radius.x),
                        unit.y / Mathf.Max(0.001f, radius.y),
                        unit.z / Mathf.Max(0.001f, radius.z)).normalized;
                    AddVertex(c0 + offset, n, new Vector2(it / (float)steps, ip / (float)steps), color);
                }
            }
            for (int ip = 0; ip < steps; ip++)
            {
                for (int it = 0; it < steps; it++)
                {
                    int a = baseIndex + ip * row + it;
                    int b = a + 1;
                    int d = baseIndex + (ip + 1) * row + it;
                    int c = d + 1;
                    AddSmoothQuadIndices(a, b, c, d);
                }
            }
        }

        /// <summary>
        /// Adds a closed rounded box made from inset planar faces, smooth quarter-cylinder edges,
        /// and eighth-sphere corners. Radii are per-axis, so thin tabletops and cushions can still
        /// have visibly rounded horizontal corners without becoming excessively thick.
        /// </summary>
        public void RoundedBox(Vector3 center, Vector3 size, Vector3 radius, float uvScale, Color color, int smoothSteps = 2)
        {
            Vector3 h = size * 0.5f;
            radius.x = Mathf.Clamp(radius.x, 0f, h.x * 0.45f);
            radius.y = Mathf.Clamp(radius.y, 0f, h.y * 0.45f);
            radius.z = Mathf.Clamp(radius.z, 0f, h.z * 0.45f);
            smoothSteps = Mathf.Clamp(smoothSteps, 1, 4);
            if (radius.x < 0.001f || radius.y < 0.001f || radius.z < 0.001f ||
                h.x < 0.004f || h.y < 0.004f || h.z < 0.004f)
            {
                Box(center, size, uvScale, color);
                return;
            }

            float xr = h.x - radius.x;
            float yr = h.y - radius.y;
            float zr = h.z - radius.z;
            Panel(center + Vector3.right * h.x, Vector3.right, Vector3.up * yr, Vector3.forward * zr, uvScale, color);
            Panel(center - Vector3.right * h.x, Vector3.left, Vector3.up * yr, Vector3.forward * zr, uvScale, color);
            Panel(center + Vector3.up * h.y, Vector3.up, Vector3.right * xr, Vector3.forward * zr, uvScale, color);
            Panel(center - Vector3.up * h.y, Vector3.down, Vector3.right * xr, Vector3.forward * zr, uvScale, color);
            Panel(center + Vector3.forward * h.z, Vector3.forward, Vector3.right * xr, Vector3.up * yr, uvScale, color);
            Panel(center - Vector3.forward * h.z, Vector3.back, Vector3.right * xr, Vector3.up * yr, uvScale, color);

            for (int sy = -1; sy <= 1; sy += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                RoundedEdgeX(center, h, radius, sy, sz, smoothSteps, color);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                RoundedEdgeY(center, h, radius, sx, sz, smoothSteps, color);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
                RoundedEdgeZ(center, h, radius, sx, sy, smoothSteps, color);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                RoundedCorner(center, h, radius, sx, sy, sz, smoothSteps, color);
        }

        public void RoundedBox(Vector3 center, Vector3 size, float radius, float uvScale, Color color, int smoothSteps = 2)
        {
            RoundedBox(center, size, new Vector3(radius, radius, radius), uvScale, color, smoothSteps);
        }

        public void RoundedBox(Vector3 center, Vector3 size, Quaternion rotation, float radius, float uvScale, Color color, int smoothSteps = 2)
        {
            Push(center, rotation, Vector3.one);
            RoundedBox(Vector3.zero, size, radius, uvScale, color, smoothSteps);
            Pop();
        }

        public void Plane(Vector3 center, Vector2 size, Quaternion rotation, float uvScale, Color color)
        {
            Push(center, rotation, Vector3.one);
            Vector3 h = new Vector3(size.x * 0.5f, 0f, size.y * 0.5f);
            float s = 1f / Mathf.Max(0.01f, uvScale);
            AddQuadN(new Vector3(-h.x, 0f, -h.z), new Vector3(-h.x, 0f, h.z), new Vector3(h.x, 0f, h.z), new Vector3(h.x, 0f, -h.z),
                Vector3.up,
                new Vector2(-h.x * s, -h.z * s), new Vector2(-h.x * s, h.z * s),
                new Vector2(h.x * s, h.z * s), new Vector2(h.x * s, -h.z * s), color);
            Pop();
        }

        public void Cylinder(Vector3 center, float radiusTop, float radiusBottom, float height, int segments,
            float uvScale, Color color, bool capTop = true, bool capBottom = true, bool smooth = true)
        {
            int baseIndex = Vertices.Count;
            float half = height * 0.5f;
            float s = 1f / Mathf.Max(0.01f, uvScale);
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float a = t * MathX.Tau;
                float cos = Mathf.Cos(a);
                float sin = Mathf.Sin(a);
                Vector3 normal = new Vector3(cos, 0f, sin);
                float u = t * MathX.Tau * Mathf.Max(radiusTop, radiusBottom) * s;
                AddVertex(center + new Vector3(cos * radiusBottom, -half, sin * radiusBottom), normal, new Vector2(u, 0f), color);
                AddVertex(center + new Vector3(cos * radiusTop, half, sin * radiusTop), normal, new Vector2(u, height * s), color);
            }
            for (int i = 0; i < segments; i++)
            {
                int a = baseIndex + i * 2;
                int b = baseIndex + i * 2 + 1;
                int c = baseIndex + i * 2 + 2;
                int d = baseIndex + i * 2 + 3;
                AddTriangle(a, b, c);
                AddTriangle(b, d, c);
            }
            if (capTop && radiusTop > 0.0001f)
            {
                int centerIndex = AddVertex(center + Vector3.up * half, Vector3.up, new Vector2(0.5f, 0.5f), color);
                int ringStart = Vertices.Count;
                for (int i = 0; i <= segments; i++)
                {
                    float a = i / (float)segments * MathX.Tau;
                    AddVertex(center + new Vector3(Mathf.Cos(a) * radiusTop, half, Mathf.Sin(a) * radiusTop), Vector3.up,
                        new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f), color);
                }
                for (int i = 0; i < segments; i++) AddTriangle(centerIndex, ringStart + i + 1, ringStart + i);
            }
            if (capBottom && radiusBottom > 0.0001f)
            {
                int centerIndex = AddVertex(center - Vector3.up * half, Vector3.down, new Vector2(0.5f, 0.5f), color);
                int ringStart = Vertices.Count;
                for (int i = 0; i <= segments; i++)
                {
                    float a = i / (float)segments * MathX.Tau;
                    AddVertex(center + new Vector3(Mathf.Cos(a) * radiusBottom, -half, Mathf.Sin(a) * radiusBottom), Vector3.down,
                        new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f - Mathf.Sin(a) * 0.5f), color);
                }
                for (int i = 0; i < segments; i++) AddTriangle(centerIndex, ringStart + i, ringStart + i + 1);
            }
        }

        public void CylinderBetween(Vector3 a, Vector3 b, float radiusA, float radiusB, int segments, float uvScale, Color color,
            bool caps = true)
        {
            Vector3 dir = b - a;
            float len = dir.magnitude;
            if (len < 0.0001f) return;
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, dir / len);
            Push((a + b) * 0.5f, rot, Vector3.one);
            Cylinder(Vector3.zero, radiusB, radiusA, len, segments, uvScale, color, caps, caps);
            Pop();
        }

        public void Sphere(Vector3 center, float radius, int segments, int rings, Color color)
        {
            int baseIndex = Vertices.Count;
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float phi = v * Mathf.PI;
                float y = Mathf.Cos(phi);
                float sinPhi = Mathf.Sin(phi);
                for (int s = 0; s <= segments; s++)
                {
                    float u = s / (float)segments;
                    float theta = u * MathX.Tau;
                    Vector3 n = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), y, Mathf.Sin(phi) * Mathf.Sin(theta));
                    AddVertex(center + n * radius, n, new Vector2(u, 1f - v), color);
                }
            }
            int cols = segments + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = baseIndex + r * cols + s;
                    int b = a + 1;
                    int c = a + cols + 1;
                    int d = a + cols;
                    AddTriangle(a, b, c);
                    AddTriangle(a, c, d);
                }
            }
        }

        public void Sphere(Vector3 center, float radius, int segments, int rings, float uvScale, Color color)
        {
            int baseIndex = Vertices.Count;
            Sphere(center, radius, segments, rings, color);
            float s = MathX.Tau * radius / Mathf.Max(0.01f, uvScale);
            for (int i = baseIndex; i < Vertices.Count; i++)
            {
                Uvs[i] = Uvs[i] * s;
            }
        }

        public void Ellipsoid(Vector3 center, Vector3 radii, int segments, int rings, Color color)
        {
            int baseIndex = Vertices.Count;
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float phi = v * Mathf.PI;
                float y = Mathf.Cos(phi);
                float sinPhi = Mathf.Sin(phi);
                for (int s = 0; s <= segments; s++)
                {
                    float u = s / (float)segments;
                    float theta = u * MathX.Tau;
                    Vector3 unit = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), y, Mathf.Sin(phi) * Mathf.Sin(theta));
                    Vector3 p = center + Vector3.Scale(unit, radii);
                    Vector3 n = new Vector3(unit.x / Mathf.Max(0.001f, radii.x), unit.y / Mathf.Max(0.001f, radii.y), unit.z / Mathf.Max(0.001f, radii.z)).normalized;
                    AddVertex(p, n, new Vector2(u, 1f - v), color);
                }
            }
            int cols = segments + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = baseIndex + r * cols + s;
                    int b = a + 1;
                    int c = a + cols + 1;
                    int d = a + cols;
                    AddTriangle(a, b, c);
                    AddTriangle(a, c, d);
                }
            }
        }

        public void Cone(Vector3 center, float radius, float height, int segments, Color color)
        {
            int baseIndex = Vertices.Count;
            float half = height * 0.5f;
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * MathX.Tau;
                float cos = Mathf.Cos(a);
                float sin = Mathf.Sin(a);
                Vector3 n = new Vector3(cos, radius / Mathf.Max(0.01f, height), sin).normalized;
                AddVertex(center + new Vector3(cos * radius, -half, sin * radius), n, new Vector2(i / (float)segments, 0f), color);
            }
            int tip = AddVertex(center + Vector3.up * half, Vector3.up, new Vector2(0.5f, 1f), color);
            for (int i = 0; i < segments; i++) AddTriangle(baseIndex + i, tip, baseIndex + i + 1);
            int capCenter = AddVertex(center - Vector3.up * half, Vector3.down, new Vector2(0.5f, 0.5f), color);
            int ring = Vertices.Count;
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * MathX.Tau;
                AddVertex(center + new Vector3(Mathf.Cos(a) * radius, -half, Mathf.Sin(a) * radius), Vector3.down, new Vector2(0.5f, 0.5f), color);
            }
            for (int i = 0; i < segments; i++) AddTriangle(capCenter, ring + i, ring + i + 1);
        }

        public void Torus(Vector3 center, float major, float minor, int majorSegments, int minorSegments, Color color)
        {
            int baseIndex = Vertices.Count;
            for (int i = 0; i <= majorSegments; i++)
            {
                float u = i / (float)majorSegments;
                float a = u * MathX.Tau;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (int j = 0; j <= minorSegments; j++)
                {
                    float v = j / (float)minorSegments;
                    float b = v * MathX.Tau;
                    Vector3 n = dir * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    AddVertex(center + dir * major + n * minor, n, new Vector2(u, v), color);
                }
            }
            int cols = minorSegments + 1;
            for (int i = 0; i < majorSegments; i++)
            {
                for (int j = 0; j < minorSegments; j++)
                {
                    int a = baseIndex + i * cols + j;
                    int b = a + 1;
                    int c = a + cols + 1;
                    int d = a + cols;
                    AddTriangle(a, b, c);
                    AddTriangle(a, c, d);
                }
            }
        }

        public void Lathe(Vector3 center, Vector2[] profile, int segments, float uvScale, Color color, bool capBottom = false, bool capTop = false)
        {
            if (profile == null || profile.Length < 2) return;
            int rows = profile.Length;
            int cols = segments + 1;
            int baseIndex = Vertices.Count;
            float s = 1f / Mathf.Max(0.01f, uvScale);
            float maxR = 0.01f;
            for (int i = 0; i < rows; i++) maxR = Mathf.Max(maxR, profile[i].x);
            for (int i = 0; i < rows; i++)
            {
                Vector2 prev = profile[Mathf.Max(0, i - 1)];
                Vector2 next = profile[Mathf.Min(rows - 1, i + 1)];
                Vector2 tangent = next - prev;
                if (tangent.sqrMagnitude < 1e-8f) tangent = new Vector2(0f, 1f);
                tangent.Normalize();
                Vector2 n2 = new Vector2(tangent.y, -tangent.x);
                for (int k = 0; k < cols; k++)
                {
                    float t = k / (float)segments;
                    float a = t * MathX.Tau;
                    float cos = Mathf.Cos(a);
                    float sin = Mathf.Sin(a);
                    Vector3 p = center + new Vector3(cos * profile[i].x, profile[i].y, sin * profile[i].x);
                    Vector3 n = new Vector3(cos * n2.x, n2.y, sin * n2.x);
                    AddVertex(p, n, new Vector2(t * MathX.Tau * maxR * s, profile[i].y * s), color);
                }
            }
            for (int i = 0; i < rows - 1; i++)
            {
                for (int k = 0; k < segments; k++)
                {
                    int a = baseIndex + i * cols + k;
                    int b = baseIndex + (i + 1) * cols + k;
                    int c = a + 1;
                    int d = b + 1;
                    AddTriangle(a, b, c);
                    AddTriangle(b, d, c);
                }
            }
            if (capBottom && profile[0].x > 0.0001f)
                CapDisc(center + new Vector3(0f, profile[0].y, 0f), profile[0].x, segments, Vector3.down, color, false);
            if (capTop && profile[rows - 1].x > 0.0001f)
                CapDisc(center + new Vector3(0f, profile[rows - 1].y, 0f), profile[rows - 1].x, segments, Vector3.up, color, true);
        }

        private void CapDisc(Vector3 center, float radius, int segments, Vector3 normal, Color color, bool flip)
        {
            int centerIndex = AddVertex(center, normal, new Vector2(0.5f, 0.5f), color);
            int ringStart = Vertices.Count;
            for (int k = 0; k <= segments; k++)
            {
                float a = k / (float)segments * MathX.Tau;
                Vector3 p = center + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                AddVertex(p, normal, new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f), color);
            }
            for (int k = 0; k < segments; k++)
            {
                if (flip) AddTriangle(centerIndex, ringStart + k + 1, ringStart + k);
                else AddTriangle(centerIndex, ringStart + k, ringStart + k + 1);
            }
        }

        public void TorusArc(Vector3 center, float major, float minor, float startDeg, float endDeg, int majorSegments, int minorSegments, Color color)
        {
            int baseIndex = Vertices.Count;
            float span = (endDeg - startDeg) * Mathf.Deg2Rad;
            float start = startDeg * Mathf.Deg2Rad;
            for (int i = 0; i <= majorSegments; i++)
            {
                float u = i / (float)majorSegments;
                float a = start + u * span;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (int j = 0; j <= minorSegments; j++)
                {
                    float v = j / (float)minorSegments;
                    float b = v * MathX.Tau;
                    Vector3 n = dir * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    AddVertex(center + dir * major + n * minor, n, new Vector2(u, v), color);
                }
            }
            int cols = minorSegments + 1;
            for (int i = 0; i < majorSegments; i++)
            {
                for (int j = 0; j < minorSegments; j++)
                {
                    int a = baseIndex + i * cols + j;
                    int b = a + 1;
                    int c = a + cols + 1;
                    int d = a + cols;
                    AddTriangle(a, b, c);
                    AddTriangle(a, c, d);
                }
            }
        }

        public void AddMesh(Mesh mesh, Matrix4x4 m, Color color, float uvScale = 1f)
        {
            Transform.Push(m);
            Vector3[] verts = mesh.vertices;
            Vector3[] norms = mesh.normals;
            Vector2[] uvs = mesh.uv;
            int[] tris = mesh.triangles;
            int baseIndex = Vertices.Count;
            float s = 1f / Mathf.Max(0.01f, uvScale);
            for (int i = 0; i < verts.Length; i++)
            {
                AddVertex(verts[i], norms.Length > i ? norms[i] : Vector3.up, uvs.Length > i ? uvs[i] * s : Vector2.zero, color);
            }
            for (int i = 0; i < tris.Length; i += 3)
            {
                AddTriangle(baseIndex + tris[i], baseIndex + tris[i + 1], baseIndex + tris[i + 2]);
            }
            Transform.Pop();
        }

        public Mesh Build(string name)
        {
            Mesh mesh = new Mesh();
            mesh.name = name;
            if (Vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(Vertices);
            mesh.SetNormals(Normals);
            mesh.SetUVs(0, Uvs);
            mesh.SetColors(Colors);
            mesh.SetTriangles(Triangles, 0, true);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }
    }
}
