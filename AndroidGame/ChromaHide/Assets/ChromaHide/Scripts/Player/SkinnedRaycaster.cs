using UnityEngine;

namespace ChromaHide
{
    /// <summary>
    /// Bakes a skinned character into a snapshot mesh and raycasts it analytically. The body
    /// is only ~1.6k triangles, so a CPU ray test is cheaper than keeping a mesh collider in
    /// sync every frame and works while the rig is posed.
    /// </summary>
    public class BakedBody
    {
        private Mesh mesh;
        private Vector3[] vertices;
        private int[] triangles;
        private Vector2[] uvs;

        public void Bake(SkinnedMeshRenderer renderer)
        {
            if (mesh == null) mesh = new Mesh { name = "baked body" };
            renderer.BakeMesh(mesh, true);
            vertices = mesh.vertices;
            triangles = mesh.triangles;
            uvs = mesh.uv;
        }

        public bool Raycast(Ray worldRay, Matrix4x4 localToWorld, out Vector3 worldPoint, out Vector2 uv, out string part, out Vector3 normal)
        {
            worldPoint = Vector3.zero;
            uv = Vector2.zero;
            part = "torso";
            normal = Vector3.up;
            if (vertices == null || triangles == null || uvs == null) return false;

            Matrix4x4 worldToLocal = localToWorld.inverse;
            Vector3 origin = worldToLocal.MultiplyPoint3x4(worldRay.origin);
            Vector3 dir = worldToLocal.MultiplyVector(worldRay.direction).normalized;
            float best = float.MaxValue;
            int bestTri = -1;
            float bestU = 0f;
            float bestV = 0f;

            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = vertices[triangles[i]];
                Vector3 b = vertices[triangles[i + 1]];
                Vector3 c = vertices[triangles[i + 2]];
                if (RayTriangle(origin, dir, a, b, c, out float t, out float u, out float v) && t > 0.001f && t < best)
                {
                    best = t;
                    bestTri = i;
                    bestU = u;
                    bestV = v;
                }
            }

            if (bestTri >= 0)
            {
                WriteHit(localToWorld, origin + dir * best, bestTri, bestU, bestV,
                    out worldPoint, out uv, out part, out normal);
                return true;
            }

            return ProximityRaycast(origin, dir, localToWorld, out worldPoint, out uv, out part, out normal);
        }

        private bool ProximityRaycast(Vector3 origin, Vector3 dir, Matrix4x4 localToWorld,
            out Vector3 worldPoint, out Vector2 uv, out string part, out Vector3 normal)
        {
            worldPoint = Vector3.zero;
            uv = Vector2.zero;
            part = "torso";
            normal = Vector3.up;
            const float slop = 0.028f;
            float bestDistSq = slop * slop;
            float bestT = 0f;
            int bestTri = -1;
            Vector3 bestPoint = Vector3.zero;

            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = vertices[triangles[i]];
                Vector3 b = vertices[triangles[i + 1]];
                Vector3 c = vertices[triangles[i + 2]];
                Vector3 center = (a + b + c) / 3f;
                float t = Vector3.Dot(center - origin, dir);
                if (t < 0.001f) continue;
                Vector3 rayPoint = origin + dir * t;
                Vector3 close = ClosestPointOnTriangle(rayPoint, a, b, c);
                t = Vector3.Dot(close - origin, dir);
                if (t < 0.001f) continue;
                rayPoint = origin + dir * t;
                close = ClosestPointOnTriangle(rayPoint, a, b, c);
                float distSq = (close - rayPoint).sqrMagnitude;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    bestT = t;
                    bestTri = i;
                    bestPoint = close;
                }
            }

            if (bestTri < 0) return false;
            Barycentric(bestPoint, vertices[triangles[bestTri]], vertices[triangles[bestTri + 1]], vertices[triangles[bestTri + 2]],
                out float weightA, out float weightB, out float weightC);
            WriteHit(localToWorld, bestPoint, bestTri, weightB, weightC, out worldPoint, out uv, out part, out normal);
            return true;
        }

        private void WriteHit(Matrix4x4 localToWorld, Vector3 localPoint, int tri, float u, float v,
            out Vector3 worldPoint, out Vector2 uv, out string part, out Vector3 normal)
        {
            worldPoint = localToWorld.MultiplyPoint3x4(localPoint);
            Vector3 wa = vertices[triangles[tri]];
            Vector3 wb = vertices[triangles[tri + 1]];
            Vector3 wc = vertices[triangles[tri + 2]];
            Vector3 localNormal = Vector3.Cross(wb - wa, wc - wa).normalized;
            normal = localToWorld.MultiplyVector(localNormal).normalized;
            Vector2 ua = uvs[triangles[tri]];
            Vector2 ub = uvs[triangles[tri + 1]];
            Vector2 uc = uvs[triangles[tri + 2]];
            uv = ua * (1f - u - v) + ub * u + uc * v;
            part = BodyAtlas.PartFromUV(uv.x, uv.y);
        }

        private static void Barycentric(Vector3 p, Vector3 a, Vector3 b, Vector3 c, out float u, out float v, out float w)
        {
            Vector3 v0 = b - a;
            Vector3 v1 = c - a;
            Vector3 v2 = p - a;
            float d00 = Vector3.Dot(v0, v0);
            float d01 = Vector3.Dot(v0, v1);
            float d11 = Vector3.Dot(v1, v1);
            float d20 = Vector3.Dot(v2, v0);
            float d21 = Vector3.Dot(v2, v1);
            float denom = d00 * d11 - d01 * d01;
            if (Mathf.Abs(denom) < 1e-8f)
            {
                u = 1f;
                v = 0f;
                w = 0f;
                return;
            }
            v = (d11 * d20 - d01 * d21) / denom;
            w = (d00 * d21 - d01 * d20) / denom;
            u = 1f - v - w;
        }

        private static Vector3 ClosestPointOnTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a;
            Vector3 ac = c - a;
            Vector3 ap = p - a;
            float d1 = Vector3.Dot(ab, ap);
            float d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f) return a;

            Vector3 bp = p - b;
            float d3 = Vector3.Dot(ab, bp);
            float d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0f && d4 <= d3) return b;

            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));

            Vector3 cp = p - c;
            float d5 = Vector3.Dot(ab, cp);
            float d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0f && d5 <= d6) return c;

            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));

            float va = d3 * d6 - d5 * d4;
            if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f)
            {
                float w = (d4 - d3) / ((d4 - d3) + (d5 - d6));
                return b + (c - b) * w;
            }

            float denom = 1f / (va + vb + vc);
            float v = vb * denom;
            float w2 = vc * denom;
            return a + ab * v + ac * w2;
        }


        /// <summary>
        /// Stamps UV islands belonging to neighbouring body parts when their baked surfaces fall
        /// inside the same world-space brush disc. The lofted body deliberately overlaps at the
        /// neck, shoulders, wrists and ankles; painting only the ray-hit island leaves those
        /// overlapping rings unpainted even though they are part of the same visible stroke.
        /// </summary>
        public int StampAdjacentParts(Vector3 worldPoint, Vector3 worldNormal, string directPart, float radius,
            Matrix4x4 localToWorld, PaintSystem paint, float alphaMul)
        {
            if (vertices == null || uvs == null || paint == null || radius <= 0.0001f) return 0;
            Vector3 normal = worldNormal.sqrMagnitude > 0.0001f ? worldNormal.normalized : Vector3.up;
            float radiusSq = radius * radius;
            float depthLimit = Mathf.Max(0.018f, radius * 0.55f);
            int stamped = 0;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 wp = localToWorld.MultiplyPoint3x4(vertices[i]);
                Vector3 delta = wp - worldPoint;
                float along = Vector3.Dot(delta, normal);
                if (Mathf.Abs(along) > depthLimit) continue;
                float planarSq = delta.sqrMagnitude - along * along;
                if (planarSq > radiusSq) continue;
                Vector2 uv = uvs[i];
                string part = BodyAtlas.PartFromUV(uv.x, uv.y);
                if (part == directPart) continue;
                float planar = Mathf.Sqrt(Mathf.Max(0f, planarSq)) / radius;
                float depthFade = 1f - Mathf.Abs(along) / depthLimit * 0.35f;
                float weight = alphaMul * (0.42f + 0.58f * (1f - planar)) * depthFade;
                paint.Stamp(part, uv, weight);
                stamped++;
                if (stamped >= 28) break;
            }
            return stamped;
        }

        private static bool RayTriangle(Vector3 origin, Vector3 dir, Vector3 a, Vector3 b, Vector3 c,
            out float t, out float u, out float v)
        {
            t = 0f;
            u = 0f;
            v = 0f;
            Vector3 e1 = b - a;
            Vector3 e2 = c - a;
            Vector3 p = Vector3.Cross(dir, e2);
            float det = Vector3.Dot(e1, p);
            if (Mathf.Abs(det) < 1e-8f) return false;
            float invDet = 1f / det;
            Vector3 tv = origin - a;
            u = Vector3.Dot(tv, p) * invDet;
            if (u < 0f || u > 1f) return false;
            Vector3 q = Vector3.Cross(tv, e1);
            v = Vector3.Dot(dir, q) * invDet;
            if (v < 0f || u + v > 1f) return false;
            t = Vector3.Dot(e2, q) * invDet;
            return true;
        }
    }
}
