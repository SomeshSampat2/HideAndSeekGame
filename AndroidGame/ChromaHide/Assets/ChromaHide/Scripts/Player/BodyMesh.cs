using System.Collections.Generic;
using UnityEngine;

namespace ChromaHide
{
    public struct PartDef
    {
        public int Col;
        public int Row;
        public float PxPerM;

        public PartDef(int col, int row, float pxPerM)
        {
            Col = col;
            Row = row;
            PxPerM = pxPerM;
        }
    }

    public static class BodyAtlas
    {
        public const int Grid = 4;
        public const int Pad = 14;

        public static readonly Dictionary<string, PartDef> Parts = new Dictionary<string, PartDef>
        {
            ["head"] = new PartDef(0, 0, 700f),
            ["torso"] = new PartDef(1, 0, 460f),
            ["armL"] = new PartDef(2, 0, 1000f),
            ["handL"] = new PartDef(3, 0, 1800f),
            ["armR"] = new PartDef(0, 1, 1000f),
            ["handR"] = new PartDef(1, 1, 1800f),
            ["legL"] = new PartDef(2, 1, 850f),
            ["footL"] = new PartDef(3, 1, 1700f),
            ["legR"] = new PartDef(0, 2, 850f),
            ["footR"] = new PartDef(1, 2, 1700f)
        };

        public static string PartFromUV(float u, float v)
        {
            int col = Mathf.Clamp(Mathf.FloorToInt(u * Grid), 0, Grid - 1);
            int row = Mathf.Clamp(Mathf.FloorToInt(v * Grid), 0, Grid - 1);
            foreach (KeyValuePair<string, PartDef> pair in Parts)
            {
                if (pair.Value.Col == col && pair.Value.Row == row) return pair.Key;
            }
            return "torso";
        }

        public static Vector2 TileUV(PartDef part, float u, float v, int atlas)
        {
            float tile = atlas / (float)Grid;
            float pad = Mathf.Max(2f, Mathf.Round(Pad * atlas / 2048f));
            float u0 = (part.Col * tile + pad) / atlas;
            float u1 = ((part.Col + 1) * tile - pad) / atlas;
            // Atlas rows run bottom-up: tile row 0 occupies the bottom quarter, matching
            // Texture2D.SetPixels32 and the CPU stamp buffers.
            float v0 = (part.Row * tile + pad) / atlas;
            float v1 = ((part.Row + 1) * tile - pad) / atlas;
            return new Vector2(u0 + u * (u1 - u0), v0 + v * (v1 - v0));
        }

        public static Rect TileRect(PartDef part, int atlas)
        {
            float tile = atlas / (float)Grid;
            float pad = Mathf.Max(2f, Mathf.Round(Pad * atlas / 2048f));
            float x = part.Col * tile + pad;
            float y = part.Row * tile + pad;
            return new Rect(x, y, tile - pad * 2f, tile - pad * 2f);
        }
    }

    public class BodyMesh
    {
        public Mesh Mesh;
        public readonly Dictionary<string, List<int>> PartTriangles = new Dictionary<string, List<int>>();

        private class Ring
        {
            public float T;
            public float Cx;
            public float Cy;
            public float Cz;
            public float Ra;
            public float Rb;
            public string Part;
            public int BoneA;
            public float WeightA;
            public int BoneB;
            public float WeightB;

            public Ring(float t, float cx, float cy, float cz, float ra, float rb, string part, int boneA, float weightA, int boneB, float weightB)
            {
                T = t;
                Cx = cx;
                Cy = cy;
                Cz = cz;
                Ra = ra;
                Rb = rb;
                Part = part;
                BoneA = boneA;
                WeightA = weightA;
                BoneB = boneB;
                WeightB = weightB;
            }
        }

        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<BoneWeight> weights = new List<BoneWeight>();
        private readonly List<int> triangles = new List<int>();
        private readonly List<string> triangleParts = new List<string>();
        private readonly int atlas;

        public const int BoneHips = 0;
        public const int BoneSpine = 1;
        public const int BoneChest = 2;
        public const int BoneHead = 3;
        public const int BoneShoulderL = 4;
        public const int BoneElbowL = 5;
        public const int BoneShoulderR = 6;
        public const int BoneElbowR = 7;
        public const int BoneHipL = 8;
        public const int BoneKneeL = 9;
        public const int BoneAnkleL = 10;
        public const int BoneHipR = 11;
        public const int BoneKneeR = 12;
        public const int BoneAnkleR = 13;

        public BodyMesh(int atlas)
        {
            this.atlas = atlas;
        }

        public static float[] PoseHeight = null;

        private int AddVertex(Vector3 p, Vector3 n, Vector2 uv, int boneA, float wa, int boneB, float wb)
        {
            int index = vertices.Count;
            vertices.Add(p);
            normals.Add(n);
            uvs.Add(uv);
            BoneWeight bw = new BoneWeight
            {
                boneIndex0 = boneA,
                weight0 = wa,
                boneIndex1 = boneB,
                weight1 = wb,
                boneIndex2 = 0,
                weight2 = 0f,
                boneIndex3 = 0,
                weight3 = 0f
            };
            float total = wa + wb;
            if (total <= 0.0001f)
            {
                bw.weight0 = 1f;
                bw.weight1 = 0f;
            }
            else
            {
                bw.weight0 = wa / total;
                bw.weight1 = wb / total;
            }
            weights.Add(bw);
            return index;
        }

        private void AddTriangle(string part, int a, int b, int c, Vector3 normal)
        {
            Vector3 pa = vertices[a];
            Vector3 pb = vertices[b];
            Vector3 pc = vertices[c];
            if (Vector3.Dot(Vector3.Cross(pb - pa, pc - pa), normal) < 0f)
            {
                (b, c) = (c, b);
            }
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
            triangleParts.Add(part);
        }

        private static float SmoothStep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        private static void Mix(int a, int b, float t, out int boneA, out float wa, out int boneB, out float wb)
        {
            float w = Mathf.Clamp01(t);
            boneA = a;
            wa = 1f - w;
            boneB = b;
            wb = w;
        }

        private static void TorsoWeights(float y, out int boneA, out float wa, out int boneB, out float wb)
        {
            if (y >= 1.3f) { boneA = BoneChest; wa = 1f; boneB = BoneChest; wb = 0f; return; }
            if (y >= 1.02f) { Mix(BoneChest, BoneSpine, SmoothStep(1.3f, 1.02f, y), out boneA, out wa, out boneB, out wb); return; }
            if (y >= 0.86f) { boneA = BoneSpine; wa = 1f; boneB = BoneSpine; wb = 0f; return; }
            if (y >= 0.68f) { Mix(BoneSpine, BoneHips, SmoothStep(0.86f, 0.68f, y), out boneA, out wa, out boneB, out wb); return; }
            boneA = BoneHips; wa = 1f; boneB = BoneHips; wb = 0f;
        }

        private static void ArmWeights(float y, bool left, out int boneA, out float wa, out int boneB, out float wb)
        {
            int sh = left ? BoneShoulderL : BoneShoulderR;
            int el = left ? BoneElbowL : BoneElbowR;
            if (y >= 1.331f) { boneA = sh; wa = 0.55f; boneB = BoneChest; wb = 0.45f; return; }
            if (y >= 1.237f)
            {
                float t = SmoothStep(1.331f, 1.237f, y);
                boneA = sh; wa = 0.55f + 0.45f * t;
                boneB = BoneChest; wb = 0.45f * (1f - t);
                return;
            }
            if (y >= 1.15f) { boneA = sh; wa = 1f; boneB = sh; wb = 0f; return; }
            if (y >= 1.021f) { Mix(sh, el, SmoothStep(1.15f, 1.021f, y), out boneA, out wa, out boneB, out wb); return; }
            boneA = el; wa = 1f; boneB = el; wb = 0f;
        }

        private static void LegWeights(float y, bool left, out int boneA, out float wa, out int boneB, out float wb)
        {
            int hp = left ? BoneHipL : BoneHipR;
            int kn = left ? BoneKneeL : BoneKneeR;
            int an = left ? BoneAnkleL : BoneAnkleR;
            if (y >= 0.734f) { boneA = hp; wa = 0.6f; boneB = BoneHips; wb = 0.4f; return; }
            if (y >= 0.465f) { boneA = hp; wa = 1f; boneB = hp; wb = 0f; return; }
            if (y >= 0.298f) { Mix(hp, kn, SmoothStep(0.465f, 0.298f, y), out boneA, out wa, out boneB, out wb); return; }
            if (y >= 0.189f) { boneA = kn; wa = 1f; boneB = kn; wb = 0f; return; }
            Mix(kn, an, SmoothStep(0.189f, 0.11f, y), out boneA, out wa, out boneB, out wb);
        }

        private Vector3 RingPoint(Ring r, int j, int radial, bool yAxis)
        {
            float a = j / (float)radial * MathX.Tau;
            float cos = Mathf.Cos(a);
            float sin = Mathf.Sin(a);
            if (yAxis) return new Vector3(r.Cx + cos * r.Ra, r.T, r.Cz + sin * r.Rb);
            return new Vector3(r.Cx + cos * r.Ra, r.Cy + sin * r.Rb, r.T);
        }

        private Vector3 RingNormal(Ring r, int j, int radial, bool yAxis)
        {
            float a = j / (float)radial * MathX.Tau;
            float cos = Mathf.Cos(a);
            float sin = Mathf.Sin(a);
            if (yAxis) return new Vector3(cos, 0f, sin).normalized;
            return new Vector3(cos, sin, 0f).normalized;
        }

        private void AddLoft(List<Ring> rings, int radial, bool yAxis)
        {
            int start = 0;
            while (start < rings.Count)
            {
                string part = rings[start].Part;
                int end = start + 1;
                while (end < rings.Count && rings[end].Part == part) end++;

                List<int> run = new List<int>();
                if (start > 0) run.Add(start - 1);
                for (int i = start; i < end; i++) run.Add(i);

                PartDef def = BodyAtlas.Parts[part];
                int cols = radial + 1;
                int baseIndex = vertices.Count;
                for (int i = 0; i < run.Count; i++)
                {
                    Ring ring = rings[run[i]];
                    float v = run.Count == 1 ? 0f : i / (float)(run.Count - 1);
                    for (int j = 0; j <= radial; j++)
                    {
                        Vector3 p = RingPoint(ring, j % radial, radial, yAxis);
                        Vector3 n = RingNormal(ring, j % radial, radial, yAxis);
                        Vector2 uv = BodyAtlas.TileUV(def, j / (float)radial, v, atlas);
                        AddVertex(p, n, uv, ring.BoneA, ring.WeightA, ring.BoneB, ring.WeightB);
                    }
                }
                for (int i = 0; i < run.Count - 1; i++)
                {
                    for (int j = 0; j < radial; j++)
                    {
                        int a = baseIndex + i * cols + j;
                        int b = baseIndex + i * cols + j + 1;
                        int c = baseIndex + (i + 1) * cols + j + 1;
                        int d = baseIndex + (i + 1) * cols + j;
                        Ring r = rings[run[i]];
                        Vector3 normal = (RingNormal(r, j, radial, yAxis) + RingNormal(r, j + 1, radial, yAxis)).normalized;
                        AddTriangle(part, a, b, c, normal);
                        AddTriangle(part, a, c, d, normal);
                    }
                }
                start = end;
            }
        }

        private void AddCap(Vector3 center, List<Ring> rings, int ringIndex, int radial, bool yAxis, string part, Vector3 normal,
            int boneA, float wa, int boneB, float wb)
        {
            Ring ring = rings[ringIndex];
            PartDef def = BodyAtlas.Parts[part];
            int baseIndex = vertices.Count;
            Vector2 centerUv = BodyAtlas.TileUV(def, 0.5f, 0.5f, atlas);
            AddVertex(center, normal, centerUv, boneA, wa, boneB, wb);
            for (int j = 0; j <= radial; j++)
            {
                Vector3 p = RingPoint(ring, j % radial, radial, yAxis);
                Vector2 uv = BodyAtlas.TileUV(def, j / (float)radial, ringIndex == 0 ? 0f : 1f, atlas);
                AddVertex(p, normal, uv, boneA, wa, boneB, wb);
            }
            for (int j = 0; j < radial; j++)
            {
                AddTriangle(part, baseIndex, baseIndex + 1 + j, baseIndex + 1 + j + 1, normal);
            }
        }

        private void AddSphere(Vector3 center, float radius, int segments, int rings, string part, int bone, Vector3 scale)
        {
            PartDef def = BodyAtlas.Parts[part];
            int baseIndex = vertices.Count;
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
                    Vector3 unit = new Vector3(sinPhi * Mathf.Cos(theta), y, sinPhi * Mathf.Sin(theta));
                    Vector3 p = center + Vector3.Scale(unit, scale) * radius;
                    Vector3 n = new Vector3(unit.x / scale.x, unit.y / scale.y, unit.z / scale.z).normalized;
                    Vector2 uv = BodyAtlas.TileUV(def, u, 1f - v, atlas);
                    AddVertex(p, n, uv, bone, 1f, bone, 0f);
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
                    Vector3 normal = normals[a] + normals[c];
                    AddTriangle(part, a, b, c, normal);
                    AddTriangle(part, a, c, d, normal);
                }
            }
        }

        private void WeldDuplicateVertexNormals()
        {
            Vector3[] baked = Mesh.normals;
            Dictionary<long, List<int>> groups = new Dictionary<long, List<int>>();
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector3 v = vertices[i];
                long x = Mathf.RoundToInt(v.x * 10000f);
                long y = Mathf.RoundToInt(v.y * 10000f);
                long z = Mathf.RoundToInt(v.z * 10000f);
                long key = (x << 42) ^ (y << 21) ^ z;
                if (!groups.TryGetValue(key, out List<int> list))
                {
                    list = new List<int>();
                    groups[key] = list;
                }
                list.Add(i);
            }
            foreach (List<int> group in groups.Values)
            {
                if (group.Count < 2) continue;
                Vector3 average = Vector3.zero;
                foreach (int index in group) average += baked[index];
                average.Normalize();
                foreach (int index in group) baked[index] = average;
            }
            Mesh.normals = baked;
        }

        public void Build()
        {
            // Torso: neck to crotch as one continuous surface.
            float[,] torsoProfile =
            {
                { 1.452f, 0.076f, 0.074f }, { 1.412f, 0.094f, 0.088f }, { 1.376f, 0.205f, 0.126f },
                { 1.344f, 0.254f, 0.146f }, { 1.308f, 0.258f, 0.156f }, { 1.252f, 0.252f, 0.158f },
                { 1.176f, 0.238f, 0.158f }, { 1.086f, 0.216f, 0.148f }, { 0.986f, 0.196f, 0.14f },
                { 0.886f, 0.196f, 0.146f }, { 0.786f, 0.212f, 0.156f }, { 0.706f, 0.212f, 0.152f },
                { 0.636f, 0.17f, 0.124f }, { 0.58f, 0.096f, 0.078f }
            };
            List<Ring> torso = new List<Ring>();
            for (int i = 0; i < torsoProfile.GetLength(0); i++)
            {
                float y = torsoProfile[i, 0];
                TorsoWeights(y, out int ba, out float wa, out int bb, out float wb);
                torso.Add(new Ring(y, 0f, 0f, 0f, torsoProfile[i, 1], torsoProfile[i, 2], "torso", ba, wa, bb, wb));
            }
            AddLoft(torso, 12, true);
            Ring torsoTop = torso[0];
            AddCap(new Vector3(0f, torsoTop.T, 0f), torso, 0, 12, true, "torso", Vector3.up, torsoTop.BoneA, torsoTop.WeightA, torsoTop.BoneB, torsoTop.WeightB);
            AddCap(new Vector3(0f, 0.554f, 0f), torso, torso.Count - 1, 12, true, "torso", Vector3.down, BoneHips, 1f, BoneHips, 0f);

            float[,] armProfile =
            {
                { 1.342f, 0.016f }, { 1.33f, 0.036f }, { 1.316f, 0.054f }, { 1.3f, 0.066f },
                { 1.232f, 0.062f }, { 1.16f, 0.057f }, { 1.09f, 0.054f }, { 1.01f, 0.049f },
                { 0.93f, 0.045f }, { 0.892f, 0.044f }, { 0.856f, 0.049f }, { 0.81f, 0.054f },
                { 0.756f, 0.042f }, { 0.712f, 0.014f }
            };
            string[] armParts = { "arm", "arm", "arm", "arm", "arm", "arm", "arm", "arm", "arm", "arm", "hand", "hand", "hand", "hand" };

            float[,] legProfile =
            {
                { 0.79f, 0.056f }, { 0.756f, 0.078f }, { 0.71f, 0.084f }, { 0.646f, 0.084f },
                { 0.57f, 0.078f }, { 0.494f, 0.072f }, { 0.43f, 0.068f }, { 0.38f, 0.066f },
                { 0.32f, 0.062f }, { 0.25f, 0.057f }, { 0.18f, 0.052f }, { 0.115f, 0.048f },
                { 0.06f, 0.045f }
            };

            float[,] footProfile =
            {
                { -0.058f, 0.018f, 0.021f }, { -0.036f, 0.038f, 0.043f }, { 0f, 0.048f, 0.052f },
                { 0.045f, 0.052f, 0.052f }, { 0.095f, 0.05f, 0.045f }, { 0.14f, 0.045f, 0.036f },
                { 0.18f, 0.036f, 0.025f }, { 0.205f, 0.018f, 0.013f }
            };
            float footCy = 0.07f;
            float footCz = 0.02f;

            for (int side = 0; side < 2; side++)
            {
                bool left = side == 0;
                float sx = left ? 1f : -1f;
                string suffix = left ? "L" : "R";

                List<Ring> arm = new List<Ring>();
                for (int i = 0; i < armProfile.GetLength(0); i++)
                {
                    float y = armProfile[i, 0];
                    ArmWeights(y, left, out int ba, out float wa, out int bb, out float wb);
                    arm.Add(new Ring(y, sx * 0.208f, 0f, 0f, armProfile[i, 1], armProfile[i, 1] * 0.97f, armParts[i] + suffix, ba, wa, bb, wb));
                }
                AddLoft(arm, 8, true);
                Ring armTop = arm[0];
                Ring armBottom = arm[arm.Count - 1];
                AddCap(new Vector3(armTop.Cx, armTop.T, armTop.Cz), arm, 0, 8, true, armTop.Part, Vector3.up, armTop.BoneA, armTop.WeightA, armTop.BoneB, armTop.WeightB);
                AddCap(new Vector3(armBottom.Cx, armBottom.T, armBottom.Cz), arm, arm.Count - 1, 8, true, armBottom.Part, Vector3.down, armBottom.BoneA, armBottom.WeightA, armBottom.BoneB, armBottom.WeightB);

                List<Ring> leg = new List<Ring>();
                for (int i = 0; i < legProfile.GetLength(0); i++)
                {
                    float y = legProfile[i, 0];
                    LegWeights(y, left, out int ba, out float wa, out int bb, out float wb);
                    leg.Add(new Ring(y, sx * 0.118f, 0f, 0f, legProfile[i, 1], legProfile[i, 1] * 0.98f, "leg" + suffix, ba, wa, bb, wb));
                }
                AddLoft(leg, 8, true);
                Ring legTop = leg[0];
                Ring legBottom = leg[leg.Count - 1];
                AddCap(new Vector3(legTop.Cx, legTop.T, legTop.Cz), leg, 0, 8, true, legTop.Part, Vector3.up, legTop.BoneA, legTop.WeightA, legTop.BoneB, legTop.WeightB);
                AddCap(new Vector3(legBottom.Cx, legBottom.T, legBottom.Cz), leg, leg.Count - 1, 8, true, legBottom.Part, Vector3.down, legBottom.BoneA, legBottom.WeightA, legBottom.BoneB, legBottom.WeightB);

                List<Ring> foot = new List<Ring>();
                int ankle = left ? BoneAnkleL : BoneAnkleR;
                for (int i = 0; i < footProfile.GetLength(0); i++)
                {
                    foot.Add(new Ring(footCz + footProfile[i, 0], sx * 0.125f, footCy, 0f, footProfile[i, 1], footProfile[i, 2],
                        "foot" + suffix, ankle, 1f, ankle, 0f));
                }
                AddLoft(foot, 8, false);
                AddCap(new Vector3(sx * 0.118f, footCy, footCz - 0.058f), foot, 0, 8, false, "foot" + suffix, Vector3.back, ankle, 1f, ankle, 0f);
                AddCap(new Vector3(sx * 0.118f, footCy, footCz + 0.205f), foot, foot.Count - 1, 8, false, "foot" + suffix, Vector3.forward, ankle, 1f, ankle, 0f);
            }

            AddSphere(new Vector3(0f, 1.51f, 0f), 0.17f, 12, 9, "head", BoneHead, new Vector3(1f, 1.04f, 0.98f));

            Mesh = new Mesh();
            Mesh.name = "body";
            Mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            Mesh.SetVertices(vertices);
            Mesh.SetNormals(normals);
            Mesh.SetUVs(0, uvs);
            Mesh.boneWeights = weights.ToArray();
            Mesh.SetTriangles(triangles, 0, true);
            Mesh.RecalculateNormals();
            WeldDuplicateVertexNormals();
            Mesh.RecalculateBounds();
            int bad = 0;
            int total = 0;
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector3 v = vertices[i];
                if (v.y < 0.6f || v.y > 1.42f || Mathf.Abs(v.x) > 0.3f || Mathf.Abs(v.z) > 0.25f) continue;
                Vector3 outward = new Vector3(v.x, 0f, v.z).normalized;
                if (outward.sqrMagnitude < 0.01f) continue;
                total++;
                if (Vector3.Dot(Mesh.normals[i], outward) < -0.1f) bad++;
            }
            Debug.Log("[ChromaHide] body torso normals bad=" + bad + "/" + total);

            for (int i = 0; i < triangleParts.Count; i++)
            {
                string part = triangleParts[i];
                if (!PartTriangles.TryGetValue(part, out List<int> list))
                {
                    list = new List<int>();
                    PartTriangles[part] = list;
                }
                list.Add(triangles[i * 3]);
                list.Add(triangles[i * 3 + 1]);
                list.Add(triangles[i * 3 + 2]);
            }
        }
    }
}
