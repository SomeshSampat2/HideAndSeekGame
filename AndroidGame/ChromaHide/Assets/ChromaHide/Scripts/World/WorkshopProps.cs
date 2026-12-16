using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ChromaHide
{
    /// <summary>
    /// Painted storybook props for the Toymaker's Workshop: chunky furniture, plush toys,
    /// the puppet theatre, the train sets, the carousel and the ceiling decorations.
    /// Everything is stamped into the room material batches through Builder.
    /// </summary>
    public static class WorkshopProps
    {
        // ------------------------------------------------------------------
        // Low level helpers
        // ------------------------------------------------------------------

        private static Color Col(Builder b, Material mat) { return b.Materials.BaseColor(mat); }

        private static void Box(Builder b, Material mat, float x, float y, float z, float w, float h, float d, float uv = 1f)
        {
            b.Batch(mat).Box(new Vector3(x, y, z), new Vector3(w, h, d), uv, Col(b, mat));
        }

        private static void BoxRot(Builder b, Material mat, float x, float y, float z, float w, float h, float d, Quaternion rot, float uv = 1f)
        {
            b.Batch(mat).Box(new Vector3(x, y, z), new Vector3(w, h, d), rot, uv, Col(b, mat));
        }

        private static void RBox(Builder b, Material mat, float x, float y, float z, float w, float h, float d,
            float radius = 0.03f, float uv = 1f, int steps = 1)
        {
            float vertical = Mathf.Min(radius, h * 0.35f);
            b.Batch(mat).RoundedBox(new Vector3(x, y, z), new Vector3(w, h, d), new Vector3(radius, vertical, radius),
                uv, Col(b, mat), steps);
        }

        private static void Cyl(Builder b, Material mat, float x, float y, float z, float rTop, float rBottom, float height,
            int segments = 10, float uv = 1f, bool capTop = true, bool capBottom = true)
        {
            b.Batch(mat).Cylinder(new Vector3(x, y, z), rTop, rBottom, height, segments, uv, Col(b, mat), capTop, capBottom);
        }

        private static void Sph(Builder b, Material mat, float x, float y, float z, float r, int segments = 10, int rings = 7)
        {
            b.Batch(mat).Sphere(new Vector3(x, y, z), r, segments, rings, Col(b, mat));
        }

        private static void Ell(Builder b, Material mat, float x, float y, float z, float rx, float ry, float rz,
            int segments = 12, int rings = 8)
        {
            b.Batch(mat).Ellipsoid(new Vector3(x, y, z), new Vector3(rx, ry, rz), segments, rings, Col(b, mat));
        }

        private static void Torus(Builder b, Material mat, float x, float y, float z, float major, float minor,
            int majorSeg = 14, int minorSeg = 5)
        {
            b.Batch(mat).Torus(new Vector3(x, y, z), major, minor, majorSeg, minorSeg, Col(b, mat));
        }

        private static void TorusArc(Builder b, Material mat, float x, float y, float z, float major, float minor,
            float startDeg, float endDeg, int majorSeg = 16, int minorSeg = 6)
        {
            b.Batch(mat).TorusArc(new Vector3(x, y, z), major, minor, startDeg, endDeg, majorSeg, minorSeg, Col(b, mat));
        }

        private static void Rod(Builder b, Material mat, Vector3 a, Vector3 c, float ra, float rb, int segments = 8, bool caps = true)
        {
            b.Batch(mat).CylinderBetween(a, c, ra, rb, segments, 1f, Col(b, mat), caps);
        }

        private static void Lathe(Builder b, Material mat, Vector3 center, Vector2[] profile, int segments = 14,
            float uv = 1f, bool capBottom = false, bool capTop = false)
        {
            b.Batch(mat).Lathe(center, profile, segments, uv, Col(b, mat), capBottom, capTop);
        }

        private static void PushScaled(Builder b, Vector3 pos, Quaternion rot, float scale)
        {
            b.Batch(b.Materials.WoodPlywood).Push(pos, rot, Vector3.one * scale);
        }

        private static void PopScaled(Builder b)
        {
            b.Batch(b.Materials.WoodPlywood).Pop();
        }

        private static void Push(Builder b, Vector3 pos, Quaternion rot)
        {
            b.Push(pos, rot);
        }

        private static void Pop(Builder b)
        {
            b.Pop();
        }

        /// <summary>Quad facing a world direction, mapped to the full 0..1 texture.</summary>
        public static void Quad(Builder b, Material mat, Vector3 center, float width, float height, Vector3 normal)
        {
            normal.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, -normal);
            if (right.sqrMagnitude < 0.001f) right = Vector3.right;
            right.Normalize();
            Vector3 up = Vector3.up;
            Vector3 a = center - right * (width * 0.5f) - up * (height * 0.5f);
            Vector3 bb = center - right * (width * 0.5f) + up * (height * 0.5f);
            Vector3 c = center + right * (width * 0.5f) + up * (height * 0.5f);
            Vector3 d = center + right * (width * 0.5f) - up * (height * 0.5f);
            b.Batch(mat).AddQuadN(a, bb, c, d, normal,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), Col(b, mat));
        }

        /// <summary>Horizontal textured quad (skylights and ceiling panels), full 0..1 texture.</summary>
        public static void SkyPanel(Builder b, Material mat, Vector3 center, float width, float depth, bool faceDown)
        {
            Vector3 n = faceDown ? Vector3.down : Vector3.up;
            float hw = width * 0.5f, hd = depth * 0.5f;
            Vector3 a, bb, c, d;
            Vector2 ua, ub, uc, ud;
            if (faceDown)
            {
                a = center + new Vector3(-hw, 0f, -hd); bb = center + new Vector3(hw, 0f, -hd);
                c = center + new Vector3(hw, 0f, hd); d = center + new Vector3(-hw, 0f, hd);
                ua = new Vector2(0f, 0f); ub = new Vector2(1f, 0f); uc = new Vector2(1f, 1f); ud = new Vector2(0f, 1f);
            }
            else
            {
                a = center + new Vector3(-hw, 0f, -hd); bb = center + new Vector3(-hw, 0f, hd);
                c = center + new Vector3(hw, 0f, hd); d = center + new Vector3(hw, 0f, -hd);
                ua = new Vector2(0f, 0f); ub = new Vector2(0f, 1f); uc = new Vector2(1f, 1f); ud = new Vector2(1f, 0f);
            }
            b.Batch(mat).AddQuadN(a, bb, c, d, n, ua, ub, uc, ud, Col(b, mat));
        }

        public static void ToyKnight(Builder b, MaterialLibrary m, float x, float z, float yawDeg, float scale, Material color)
        {
            Push(b, new Vector3(x, 0f, z), Quaternion.Euler(0f, yawDeg, 0f));
            // boots, body, head, helmet, plume, shield and lance
            Cyl(b, m.Iron, -0.05f * scale, 0.08f * scale, 0f, 0.035f * scale, 0.045f * scale, 0.16f * scale, 8);
            Cyl(b, m.Iron, 0.05f * scale, 0.08f * scale, 0f, 0.035f * scale, 0.045f * scale, 0.16f * scale, 8);
            Cyl(b, color, 0f, 0.3f * scale, 0f, 0.075f * scale, 0.095f * scale, 0.28f * scale, 10);
            Sph(b, m.CeramicWhite, 0f, 0.52f * scale, 0f, 0.085f * scale, 10, 7);
            Cyl(b, m.Silver, 0f, 0.6f * scale, 0f, 0.07f * scale, 0.095f * scale, 0.13f * scale, 10);
            Sph(b, m.Gold, 0f, 0.69f * scale, 0f, 0.035f * scale, 6, 5);
            Ell(b, m.ToyRed, 0f, 0.7f * scale, -0.04f * scale, 0.04f * scale, 0.09f * scale, 0.09f * scale, 8, 5);
            Push(b, new Vector3(-0.12f * scale, 0.32f * scale, 0.02f * scale), Quaternion.Euler(0f, 0f, 0f));
            WheelZ(b, color, Vector3.zero, 0.09f * scale, 0.03f * scale, 12);
            WheelZ(b, m.Gold, new Vector3(0f, 0f, 0.02f * scale), 0.03f * scale, 0.03f * scale, 8);
            Pop(b);
            Rod(b, m.WoodPlywood, new Vector3(0.13f * scale, 0.1f * scale, 0.02f * scale), new Vector3(0.13f * scale, 0.72f * scale, 0.02f * scale), 0.012f * scale, 0.012f * scale, 6);
            Sph(b, m.Silver, 0.13f * scale, 0.75f * scale, 0.02f * scale, 0.03f * scale, 6, 5);
            Pop(b);
        }

        private static void Tri(Builder b, Material mat, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 normal, bool doubleSided = false)
        {
            Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
            if (Vector3.Dot(n, normal) < 0f) { Vector3 t = p1; p1 = p2; p2 = t; }
            MeshBuilder mb = b.Batch(mat);
            Color c = Col(b, mat);
            int i = mb.AddVertex(p0, normal, new Vector2(0f, 0f), c);
            int j = mb.AddVertex(p1, normal, new Vector2(1f, 0f), c);
            int k = mb.AddVertex(p2, normal, new Vector2(0.5f, 1f), c);
            mb.AddTriangle(i, j, k);
            if (doubleSided)
            {
                int i2 = mb.AddVertex(p0, -normal, new Vector2(0f, 0f), c);
                int j2 = mb.AddVertex(p2, -normal, new Vector2(1f, 0f), c);
                int k2 = mb.AddVertex(p1, -normal, new Vector2(0.5f, 1f), c);
                mb.AddTriangle(i2, j2, k2);
            }
        }

        public static void AddRotatedCollider(Builder b, float x, float z, float width, float depth, float height, float yawDeg, string tag, float y = 0f)
        {
            float rad = yawDeg * Mathf.Deg2Rad;
            float c = Mathf.Abs(Mathf.Cos(rad));
            float s = Mathf.Abs(Mathf.Sin(rad));
            float w = width * c + depth * s;
            float d = width * s + depth * c;
            b.AddCollider(x - w * 0.5f, x + w * 0.5f, y, y + height, z - d * 0.5f, z + d * 0.5f, tag);
        }

        private static void SpinCylinder(Builder b, Material mat, Vector3 pos, float radius, float thickness, Quaternion rot, int segments = 14)
        {
            MeshBuilder mb = b.Batch(mat);
            mb.Push(pos, rot, Vector3.one);
            mb.Cylinder(Vector3.zero, radius, radius, thickness, segments, 1f, Col(b, mat));
            mb.Pop();
        }

        private static void WheelZ(Builder b, Material mat, Vector3 pos, float radius, float thickness, int segments = 10)
        {
            SpinCylinder(b, mat, pos, radius, thickness, Quaternion.Euler(90f, 0f, 0f), segments);
        }

        private static void WheelX(Builder b, Material mat, Vector3 pos, float radius, float thickness, int segments = 10)
        {
            SpinCylinder(b, mat, pos, radius, thickness, Quaternion.Euler(0f, 0f, 90f), segments);
        }

        // ------------------------------------------------------------------
        // Rugs, decals
        // ------------------------------------------------------------------

        public static void QuiltRug(Builder b, MaterialLibrary m, Material quilt, float x, float z, float width, float depth, float yawDeg = 0f)
        {
            Push(b, new Vector3(x, 0f, z), Quaternion.Euler(0f, yawDeg, 0f));
            // soft edge shadow / thickness
            Box(b, m.WoodBeam, 0f, 0.012f, 0f, width + 0.05f, 0.016f, depth + 0.05f, 1f);
            MeshBuilder mb = b.Batch(quilt);
            float hw = width * 0.5f, hd = depth * 0.5f;
            Vector3 a = new Vector3(-hw, 0.036f, -hd);
            Vector3 bb = new Vector3(-hw, 0.036f, hd);
            Vector3 c = new Vector3(hw, 0.036f, hd);
            Vector3 d = new Vector3(hw, 0.036f, -hd);
            mb.AddQuadN(a, bb, c, d, Vector3.up,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), Col(b, quilt));
            // braided edge binding
            Box(b, m.ToyCream, 0f, 0.042f, -hd - 0.02f, width + 0.06f, 0.018f, 0.05f, 1f);
            Box(b, m.ToyCream, 0f, 0.042f, hd + 0.02f, width + 0.06f, 0.018f, 0.05f, 1f);
            Box(b, m.ToyCream, -hw - 0.02f, 0.042f, 0f, 0.05f, 0.018f, depth + 0.06f, 1f);
            Box(b, m.ToyCream, hw + 0.02f, 0.042f, 0f, 0.05f, 0.018f, depth + 0.06f, 1f);
            // tassels at the corners
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                Sph(b, m.ToyMustard, sx * (hw + 0.01f), 0.048f, sz * (hd + 0.01f), 0.035f, 8, 6);
                Rod(b, m.ToyMustard, new Vector3(sx * (hw + 0.01f), 0.038f, sz * (hd + 0.01f)),
                    new Vector3(sx * (hw + 0.06f), 0.026f, sz * (hd + 0.08f)), 0.018f, 0.006f, 6);
            }
            Pop(b);
        }

        public static void SunPatch(Builder b, MaterialLibrary m, float x, float z, float width, float depth, float yawDeg = 0f)
        {
            Push(b, new Vector3(x, 0.044f, z), Quaternion.Euler(0f, yawDeg, 0f));
            MeshBuilder mb = b.Batch(m.SunPatch);
            float hw = width * 0.5f, hd = depth * 0.5f;
            mb.AddQuadN(new Vector3(-hw, 0f, -hd), new Vector3(-hw, 0f, hd), new Vector3(hw, 0f, hd), new Vector3(hw, 0f, -hd),
                Vector3.up, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), Col(b, m.SunPatch));
            Pop(b);
        }

        public static void PaintSplat(Builder b, MaterialLibrary m, float x, float z, float size, float yawDeg = 0f)
        {
            Push(b, new Vector3(x, 0.048f, z), Quaternion.Euler(0f, yawDeg, 0f));
            MeshBuilder mb = b.Batch(m.PaintSplats);
            float h = size * 0.5f;
            mb.AddQuadN(new Vector3(-h, 0f, -h), new Vector3(-h, 0f, h), new Vector3(h, 0f, h), new Vector3(h, 0f, -h),
                Vector3.up, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), Color.white);
            Pop(b);
        }

        // ------------------------------------------------------------------
        // Workbench + pegboard
        // ------------------------------------------------------------------

        public static void Workbench(Builder b, MaterialLibrary m, float x, float z, float width, float depth, int variant, bool hero = false)
        {
            Push(b, new Vector3(x, 0f, z), Quaternion.identity);
            float hw = width * 0.5f, hd = depth * 0.5f;
            // top
            RBox(b, m.WoodPlywood, 0f, 0.90f, 0f, width, 0.12f, depth, 0.05f, 1.1f, 1);
            RBox(b, m.WoodBeam, 0f, 0.825f, 0f, width * 0.97f, 0.045f, depth * 0.95f, 0.02f, 1.1f, 1);
            // painted legs with brass feet and cream collars
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                float lx = sx * (hw - 0.16f), lz = sz * (hd - 0.15f);
                RBox(b, m.ToyTeal, lx, 0.42f, lz, 0.13f, 0.82f, 0.13f, 0.035f, 1f, 1);
                Cyl(b, m.Brass, lx, 0.035f, lz, 0.085f, 0.09f, 0.07f, 12);
                RBox(b, m.ToyCream, lx, 0.78f, lz, 0.155f, 0.06f, 0.155f, 0.02f, 1f, 1);
            }
            // apron with drawers on both long faces
            foreach (float face in new[] { -1f, 1f })
            {
                float az = face * (hd - 0.055f);
                RBox(b, m.ToyCream, 0f, 0.735f, az, width * 0.82f, 0.15f, 0.06f, 0.02f, 1f, 1);
                int drawers = Mathf.Max(2, Mathf.RoundToInt(width / 1.15f));
                for (int i = 0; i < drawers; i++)
                {
                    float dx = -width * 0.30f + (drawers == 1 ? 0f : i * (width * 0.60f / (drawers - 1)));
                    RBox(b, m.ToyTeal, dx, 0.735f, az + face * 0.03f, width * 0.22f, 0.105f, 0.025f, 0.012f, 1f, 1);
                    Sph(b, m.Brass, dx, 0.735f, az + face * 0.055f, 0.024f, 8, 6);
                }
            }
            // lower shelf with storage
            RBox(b, m.WoodPlywood, 0f, 0.30f, 0f, width * 0.86f, 0.05f, depth * 0.74f, 0.02f, 1.1f, 1);
            RBox(b, m.ToySage, -width * 0.22f, 0.45f, 0f, 0.42f, 0.24f, 0.36f, 0.03f, 1f, 1);
            Box(b, m.Paper, -width * 0.22f, 0.46f, -0.185f, 0.2f, 0.09f, 0.01f, 1f);
            RBox(b, m.ToyMustard, width * 0.2f, 0.43f, 0.02f, 0.36f, 0.2f, 0.32f, 0.03f, 1f, 1);
            RBox(b, m.ToyRed, width * 0.12f, 0.56f, -0.02f, 0.24f, 0.14f, 0.22f, 0.025f, 1f, 1);

            // back hutch with colourful bins
            float hutchZ = hd - 0.04f;
            RBox(b, m.WoodBeam, 0f, 1.2f, hutchZ, width * 0.72f, 0.42f, 0.06f, 0.02f, 1.1f, 1);
            RBox(b, m.WoodPlywood, 0f, 1.02f, hutchZ - 0.09f, width * 0.70f, 0.04f, 0.2f, 0.012f, 1.1f, 1);
            int bins = Mathf.Clamp(Mathf.RoundToInt(width / 0.55f), 3, 6);
            for (int bin = 0; bin < bins; bin++)
            {
                float bx = -width * 0.28f + bin * (width * 0.56f / Mathf.Max(1, bins - 1));
                Material binMat = m.Balloons[(bin + variant * 2 + 1) % m.Balloons.Length];
                RBox(b, binMat, bx, 1.13f, hutchZ - 0.19f, 0.28f, 0.17f, 0.26f, 0.03f, 1f, 1);
                Box(b, m.Paper, bx, 1.14f, hutchZ - 0.325f, 0.15f, 0.07f, 0.012f, 1f);
                Sph(b, m.WoodPlywood, bx, 1.235f, hutchZ - 0.2f, 0.045f, 8, 6);
            }

            // ---- items on the tabletop (surface at y = 0.96)
            float topY = 0.96f;
            // bench vise
            float vx = -width * 0.36f, vz = -hd * 0.45f;
            RBox(b, m.Iron, vx, topY + 0.07f, vz, 0.26f, 0.14f, 0.22f, 0.02f, 1f, 1);
            RBox(b, m.Iron, vx, topY + 0.16f, vz, 0.3f, 0.05f, 0.24f, 0.015f, 1f, 1);
            RBox(b, m.Silver, vx, topY + 0.2f, vz - 0.07f, 0.12f, 0.09f, 0.06f, 0.012f, 1f, 1);
            Rod(b, m.Silver, new Vector3(vx - 0.2f, topY + 0.13f, vz + 0.08f), new Vector3(vx + 0.2f, topY + 0.13f, vz + 0.08f), 0.016f, 0.016f, 8);
            Sph(b, m.Iron, vx - 0.21f, topY + 0.13f, vz + 0.08f, 0.03f, 8, 6);

            // paint pots with brushes
            for (int i = 0; i < 4; i++)
            {
                float px = width * 0.08f + i * 0.2f;
                float pz = hd * 0.42f;
                Material paint = m.Balloons[(i + variant) % m.Balloons.Length];
                Cyl(b, m.CeramicWhite, px, topY + 0.07f, pz, 0.075f, 0.065f, 0.14f, 12);
                Cyl(b, paint, px, topY + 0.145f, pz, 0.062f, 0.062f, 0.014f, 12);
                Brush(b, m, new Vector3(px + 0.02f, topY + 0.15f, pz - 0.01f), new Vector3(px + 0.13f, topY + 0.38f, pz - 0.07f), paint);
            }
            // blueprint sheet, ruler, pencil and paper offcuts
            float bx0 = -width * 0.09f, bz0 = -hd * 0.05f;
            BoxRot(b, m.Paper, bx0, topY + 0.008f, bz0, 0.95f, 0.014f, 0.58f, Quaternion.Euler(0f, 8f, 0f), 1f);
            BoxRot(b, m.ToyCobalt, bx0 - 0.02f, topY + 0.017f, bz0 + 0.02f, 0.5f, 0.006f, 0.045f, Quaternion.Euler(0f, 8f, 0f), 1f);
            BoxRot(b, m.ToyRed, bx0 + 0.1f, topY + 0.018f, bz0 - 0.12f, 0.32f, 0.006f, 0.035f, Quaternion.Euler(0f, 8f, 0f), 1f);
            BoxRot(b, m.WoodOakLight, bx0 - 0.05f, topY + 0.024f, bz0 - 0.25f, 0.72f, 0.025f, 0.055f, Quaternion.Euler(0f, 16f, 0f), 1f);
            Rod(b, m.ToyMustard, new Vector3(bx0 + 0.3f, topY + 0.025f, bz0 + 0.2f), new Vector3(bx0 + 0.46f, topY + 0.025f, bz0 + 0.25f), 0.012f, 0.012f, 6);

            // a half-finished wooden toy car
            float tx = width * 0.32f, tz = -hd * 0.32f;
            RBox(b, m.WoodOakLight, tx, topY + 0.065f, tz, 0.38f, 0.09f, 0.18f, 0.035f, 1f, 1);
            RBox(b, m.ToyRed, tx - 0.03f, topY + 0.135f, tz, 0.18f, 0.075f, 0.16f, 0.03f, 1f, 1);
            foreach (float wx in new[] { -0.12f, 0.12f })
            {
                WheelZ(b, m.ToyCream, new Vector3(tx + wx, topY + 0.045f, tz + 0.095f), 0.05f, 0.035f, 12);
                WheelZ(b, m.ToyCream, new Vector3(tx + wx, topY + 0.045f, tz - 0.095f), 0.05f, 0.035f, 12);
            }
            // stacking blocks
            BoxRot(b, m.ToyCobalt, tx + 0.33f, topY + 0.05f, tz + 0.12f, 0.1f, 0.1f, 0.1f, Quaternion.Euler(0f, 18f, 0f), 1f);
            BoxRot(b, m.ToyMustard, tx + 0.33f, topY + 0.15f, tz + 0.12f, 0.09f, 0.09f, 0.09f, Quaternion.Euler(0f, -12f, 0f), 1f);
            // wood shavings
            for (int i = 0; i < 3; i++)
            {
                Push(b, new Vector3(tx - 0.28f - i * 0.05f, topY + 0.02f, tz - 0.05f + i * 0.05f), Quaternion.Euler(0f, 30f * i, 0f));
                TorusArc(b, m.WoodOakLight, 0f, 0f, 0f, 0.05f, 0.012f, 20f, 200f, 10, 5);
                Pop(b);
            }

            // little teal desk lamp on most benches
            if (hero || variant % 2 == 0)
            {
                float lx = width * 0.36f, lz = hd * 0.30f;
                Cyl(b, m.Brass, lx, topY + 0.025f, lz, 0.075f, 0.085f, 0.05f, 12);
                Rod(b, m.Brass, new Vector3(lx, topY + 0.05f, lz), new Vector3(lx - 0.04f, topY + 0.32f, lz - 0.04f), 0.016f, 0.014f, 8);
                Rod(b, m.Brass, new Vector3(lx - 0.04f, topY + 0.32f, lz - 0.04f), new Vector3(lx + 0.08f, topY + 0.42f, lz + 0.02f), 0.014f, 0.012f, 8);
                Push(b, new Vector3(lx + 0.1f, topY + 0.36f, lz + 0.03f), Quaternion.Euler(0f, 0f, -38f));
                Lathe(b, m.ToyTeal, Vector3.zero, new[]
                {
                    new Vector2(0.11f, 0.0f), new Vector2(0.095f, 0.05f), new Vector2(0.06f, 0.13f), new Vector2(0.035f, 0.16f)
                }, 14, 1f, true, true);
                Sph(b, m.WarmBulb, 0f, 0.03f, 0f, 0.05f, 8, 6);
                Pop(b);
            }
            Pop(b);
        }

        private static void Brush(Builder b, MaterialLibrary m, Vector3 from, Vector3 to, Material paint)
        {
            Vector3 dir = (to - from);
            float len = dir.magnitude;
            if (len < 0.001f) return;
            Vector3 mid = from + dir * 0.72f;
            Rod(b, m.WoodPlywood, from, mid, 0.011f, 0.013f, 6);
            Vector3 ferrule = from + dir * 0.84f;
            Rod(b, m.Silver, mid, ferrule, 0.015f, 0.015f, 6);
            Rod(b, paint, ferrule, to, 0.017f, 0.008f, 6);
        }

        public static void Pegboard(Builder b, MaterialLibrary m, float x, float y, float z, float width, float height, Vector3 normal)
        {
            Push(b, new Vector3(x, y, z), Quaternion.LookRotation(normal));
            float hw = width * 0.5f, hh = height * 0.5f;
            // frame and board
            RBox(b, m.WoodBeam, 0f, 0f, 0f, width + 0.14f, height + 0.14f, 0.07f, 0.025f, 1.1f, 1);
            RBox(b, m.WoodOakLight, 0f, 0f, 0.045f, width, height, 0.035f, 0.012f, 1.2f, 1);
            // peg grid
            for (int py = 0; py < 5; py++)
            for (int px = 0; px < 11; px++)
            {
                float gx = -hw + 0.22f + px * ((width - 0.44f) / 10f);
                float gy = -hh + 0.2f + py * ((height - 0.4f) / 4f);
                Cyl(b, m.Brass, gx, gy, 0.075f, 0.018f, 0.022f, 0.035f, 6, 1f, true, false);
            }
            // saw
            float sawX = -hw * 0.62f;
            RBox(b, m.Silver, sawX, hh * 0.12f, 0.11f, 0.09f, 0.52f, 0.028f, 0.01f, 1f, 1);
            RBox(b, m.WoodPlywood, sawX, -hh * 0.35f, 0.11f, 0.15f, 0.26f, 0.05f, 0.03f, 1f, 1);
            for (int i = 0; i < 7; i++) Box(b, m.Silver, sawX + 0.05f, -hh * 0.2f + i * 0.055f, 0.125f, 0.03f, 0.03f, 0.02f, 1f);
            // hammer
            float hamX = -hw * 0.12f;
            RBox(b, m.WoodPlywood, hamX, hh * 0.12f, 0.11f, 0.06f, 0.48f, 0.04f, 0.02f, 1f, 1);
            RBox(b, m.Iron, hamX + 0.04f, hh * 0.34f, 0.12f, 0.24f, 0.1f, 0.07f, 0.02f, 1f, 1);
            // wrench
            float wrX = hw * 0.22f;
            RBox(b, m.Silver, wrX, hh * 0.08f, 0.11f, 0.07f, 0.44f, 0.03f, 0.012f, 1f, 1);
            Torus(b, m.Silver, wrX, hh * 0.32f, 0.11f, 0.07f, 0.022f, 12, 5);
            Torus(b, m.Silver, wrX, -hh * 0.16f, 0.11f, 0.055f, 0.02f, 12, 5);
            // ruler and three paintbrushes
            RBox(b, m.ToyMustard, hw * 0.62f, hh * 0.1f, 0.105f, 0.11f, 0.62f, 0.025f, 0.01f, 1f, 1);
            for (int i = 0; i < 4; i++) Box(b, m.ToyRed, hw * 0.62f, -hh * 0.15f + i * 0.1f, 0.12f, 0.08f, 0.025f, 0.01f, 1f);
            for (int i = 0; i < 3; i++)
            {
                float px = -hw * 0.36f + i * 0.09f;
                Brush(b, m, new Vector3(px, -hh * 0.62f, 0.12f), new Vector3(px + 0.02f, -hh * 0.18f, 0.12f), m.Balloons[i * 2]);
            }
            // little shelf with paint tins
            RBox(b, m.WoodPlywood, 0f, -hh - 0.07f, 0.16f, width * 0.9f, 0.05f, 0.22f, 0.015f, 1.1f, 1);
            for (int i = 0; i < 3; i++)
            {
                float jx = -hw * 0.55f + i * 0.24f;
                Cyl(b, m.Iron, jx, -hh + 0.02f, 0.17f, 0.075f, 0.075f, 0.13f, 12);
                Cyl(b, m.Balloons[(i + 2) % m.Balloons.Length], jx, -hh + 0.085f, 0.17f, 0.065f, 0.065f, 0.015f, 12);
            }
            // coil of rope
            Torus(b, m.ToyCream, hw * 0.45f, -hh * 0.45f, 0.11f, 0.13f, 0.025f, 16, 6);
            Pop(b);
        }

        // ------------------------------------------------------------------
        // Shelving and its toys
        // ------------------------------------------------------------------

        public static void ToyShelf(Builder b, MaterialLibrary m, float x, float z, float yawDeg, float width, float height, int variant, uint seed)
        {
            Push(b, new Vector3(x, 0f, z), Quaternion.Euler(0f, yawDeg, 0f));
            const float depth = 0.58f;
            // back panel, sides, crown and plinth
            Box(b, m.WainscotTeal, 0f, height * 0.5f, -depth * 0.5f + 0.035f, width - 0.08f, height - 0.1f, 0.04f, 1.1f);
            RBox(b, m.WoodPlywood, -width * 0.5f + 0.035f, height * 0.5f, 0f, 0.07f, height, depth, 0.015f, 1.1f, 1);
            RBox(b, m.WoodPlywood, width * 0.5f - 0.035f, height * 0.5f, 0f, 0.07f, height, depth, 0.015f, 1.1f, 1);
            RBox(b, m.WoodPlywood, 0f, height + 0.035f, 0.02f, width + 0.12f, 0.09f, depth + 0.08f, 0.025f, 1.1f, 1);
            RBox(b, m.ToyTeal, 0f, 0.075f, 0.01f, width + 0.05f, 0.15f, depth + 0.05f, 0.025f, 1f, 1);
            RBox(b, m.Brass, 0f, 0.15f, depth * 0.5f + 0.035f, width + 0.06f, 0.025f, 0.02f, 0.008f, 1f, 1);

            int shelfCount = 4;
            float bottomY = 0.36f;
            float topY = height - 0.48f;
            float step = (topY - bottomY) / (shelfCount - 1);
            for (int s = 0; s < shelfCount; s++)
            {
                float sy = bottomY + s * step;
                RBox(b, m.WoodPlywood, 0f, sy, 0.02f, width - 0.12f, 0.055f, depth - 0.05f, 0.015f, 1.1f, 1);
                Box(b, m.ToyCream, 0f, sy + 0.005f, depth * 0.5f - 0.015f, width - 0.1f, 0.04f, 0.025f, 1f);
                Rng rng = new Rng((uint)(seed + variant * 131 + s * 37 + 11));
                float itemBase = sy + 0.03f;
                float space = Mathf.Min(step - 0.08f, 0.46f);
                for (int slot = 0; slot < 4; slot++)
                {
                    if (rng.Chance(0.04f)) continue;
                    float ix = -width * 0.365f + slot * width * 0.243f + rng.Range(-0.04f, 0.04f);
                    int type = (variant * 7 + s * 5 + slot * 3 + (int)(seed % 11)) % 15;
                    float scale = Mathf.Clamp(space / 0.62f, 0.7f, 1.02f);
                    ShelfToy(b, m, type, new Vector3(ix, itemBase, rng.Range(-0.02f, 0.05f)), scale, rng.Range(-16f, 16f));
                }
            }
            Pop(b);
            AddRotatedCollider(b, x, z, width, depth, height, yawDeg, "toy shelf");
        }

        private static void ShelfToy(Builder b, MaterialLibrary m, int type, Vector3 p, float scale, float yaw)
        {
            Push(b, p, Quaternion.Euler(0f, yaw, 0f));
            switch (type)
            {
                case 0: BuildTeddy(b, m, Vector3.zero, 0.2f * scale, 0f, 1); break;
                case 1: StackingRings(b, m, scale); break;
                case 2: MiniTrain(b, m, scale); break;
                case 3: AlphabetBlocks(b, m, scale); break;
                case 4: SpinningTop(b, m, scale); break;
                case 5: ToyRobot(b, m, scale); break;
                case 6: BuildDoll(b, m, Vector3.zero, 0.55f * scale, 0f, m.Balloons[4], m.BookBrown); break;
                case 7: PaintJars(b, m, scale); break;
                case 8: ShelfBooks(b, m, scale); break;
                case 9: ToyBall(b, m, scale); break;
                case 10: MiniDrum(b, m, scale); break;
                case 11: ToyCar(b, m, scale); break;
                case 12: WrappedGift(b, m, new Vector3(0f, 0f, 0f), 0.24f * scale, 0.18f * scale, 0.2f * scale, 0f,
                    m.GiftWrapStripes, m.ToyMustard); break;
                case 13: WoodenDuck(b, m, scale); break;
                default: MiniPlane(b, m, scale); break;
            }
            Pop(b);
        }

        private static void StackingRings(Builder b, MaterialLibrary m, float s)
        {
            Cyl(b, m.WoodPlywood, 0f, 0.02f * s, 0f, 0.115f * s, 0.125f * s, 0.04f * s, 10);
            Cyl(b, m.WoodPlywood, 0f, 0.16f * s, 0f, 0.022f * s, 0.026f * s, 0.3f * s, 6);
            Material[] cols = { m.ToyRed, m.ToyMustard, m.ToyTeal, m.ToyCobalt };
            for (int i = 0; i < 4; i++)
            {
                float r = (0.1f - i * 0.014f) * s;
                float y = (0.07f + i * 0.065f) * s;
                b.Batch(cols[i]).Torus(new Vector3(0f, y, 0f), r, 0.035f * s, 10, 4, Col(b, cols[i]));
            }
            Sph(b, m.ToyCream, 0f, 0.33f * s, 0f, 0.045f * s, 8, 5);
        }

        private static void MiniTrain(Builder b, MaterialLibrary m, float s)
        {
            Push(b, new Vector3(-0.03f * s, 0.14f * s, 0f), Quaternion.Euler(0f, 0f, 90f));
            Cyl(b, m.ToyRed, 0f, 0f, 0f, 0.07f * s, 0.07f * s, 0.24f * s, 8);
            Pop(b);
            Box(b, m.ToyTeal, -0.17f * s, 0.16f * s, 0f, 0.13f * s, 0.17f * s, 0.15f * s, 1f);
            Box(b, m.ToyMustard, -0.17f * s, 0.255f * s, 0f, 0.15f * s, 0.04f * s, 0.17f * s, 1f);
            Cyl(b, m.Iron, 0.08f * s, 0.25f * s, 0f, 0.028f * s, 0.035f * s, 0.1f * s, 6);
            Cyl(b, m.Gold, 0.08f * s, 0.3f * s, 0f, 0.04f * s, 0.04f * s, 0.025f * s, 6);
            Sph(b, m.Gold, -0.05f * s, 0.22f * s, 0f, 0.035f * s, 6, 4);
            foreach (float wx in new[] { -0.17f, -0.04f, 0.09f })
            foreach (float wz in new[] { -0.085f, 0.085f })
                WheelZ(b, m.ToyCream, new Vector3(wx * s, 0.07f * s, wz * s), 0.065f * s, 0.03f * s, 8);
            Box(b, m.Iron, 0.2f * s, 0.055f * s, 0f, 0.09f * s, 0.05f * s, 0.14f * s, 1f);
        }

        private static void AlphabetBlocks(Builder b, MaterialLibrary m, float s)
        {
            Material[] cols = { m.ToyRed, m.ToyCobalt, m.ToyMustard };
            for (int i = 0; i < 3; i++)
            {
                float bx = (i == 0 ? -0.07f : i == 1 ? 0.07f : 0f) * s;
                float by = (i == 2 ? 0.2f : 0.05f) * s;
                float yaw = i == 0 ? 12f : i == 1 ? -16f : 6f;
                Push(b, new Vector3(bx, by, 0f), Quaternion.Euler(0f, yaw, 0f));
                Box(b, cols[i], 0f, 0f, 0f, 0.1f * s, 0.1f * s, 0.1f * s, 1f);
                Box(b, m.ToyCream, 0f, 0f, 0.0505f * s, 0.062f * s, 0.062f * s, 0.006f * s, 1f);
                Box(b, cols[i], 0f, 0f, 0.0545f * s, 0.036f * s, 0.012f * s, 0.004f * s, 1f);
                Box(b, cols[i], 0f, 0f, 0.0545f * s, 0.012f * s, 0.036f * s, 0.004f * s, 1f);
                Pop(b);
            }
        }

        private static void SpinningTop(Builder b, MaterialLibrary m, float s)
        {
            Push(b, new Vector3(0f, 0.01f * s, 0f), Quaternion.Euler(0f, 0f, 0f));
            Lathe(b, m.ToyRed, Vector3.zero, new[]
            {
                new Vector2(0.005f * s, 0.0f), new Vector2(0.07f * s, 0.08f * s), new Vector2(0.115f * s, 0.14f * s),
                new Vector2(0.10f * s, 0.17f * s), new Vector2(0.04f * s, 0.185f * s)
            }, 14, 1f, true, true);
            Torus(b, m.ToyCream, 0f, 0.145f * s, 0f, 0.105f * s, 0.018f * s, 16, 5);
            Cyl(b, m.ToyMustard, 0f, 0.23f * s, 0f, 0.016f * s, 0.02f * s, 0.1f * s, 8);
            Sph(b, m.ToyCobalt, 0f, 0.29f * s, 0f, 0.028f * s, 8, 6);
            Pop(b);
        }

        private static void ToyRobot(Builder b, MaterialLibrary m, float s)
        {
            foreach (float sx in new[] { -1f, 1f })
            {
                Box(b, m.Iron, sx * 0.045f * s, 0.06f * s, 0f, 0.05f * s, 0.1f * s, 0.07f * s, 1f);
                Box(b, m.ToyRed, sx * 0.045f * s, 0.015f * s, 0.02f * s, 0.07f * s, 0.035f * s, 0.11f * s, 1f);
            }
            Box(b, m.ToyTeal, 0f, 0.19f * s, 0f, 0.16f * s, 0.17f * s, 0.11f * s, 1f);
            Box(b, m.ToyCream, 0f, 0.2f * s, 0.058f * s, 0.09f * s, 0.07f * s, 0.01f * s, 1f);
            Sph(b, m.ToyMustard, -0.022f * s, 0.2f * s, 0.065f * s, 0.012f * s, 5, 4);
            Sph(b, m.ToyRed, 0.022f * s, 0.2f * s, 0.065f * s, 0.012f * s, 5, 4);
            Box(b, m.ToyCream, 0f, 0.315f * s, 0f, 0.13f * s, 0.095f * s, 0.105f * s, 1f);
            Sph(b, m.BlackFabric, -0.032f * s, 0.32f * s, 0.055f * s, 0.014f * s, 5, 4);
            Sph(b, m.BlackFabric, 0.032f * s, 0.32f * s, 0.055f * s, 0.014f * s, 5, 4);
            Cyl(b, m.Silver, 0f, 0.39f * s, 0f, 0.007f * s, 0.007f * s, 0.06f * s, 5);
            Sph(b, m.WarmBulb, 0f, 0.43f * s, 0f, 0.018f * s, 5, 4);
            foreach (float sx in new[] { -1f, 1f })
            {
                Rod(b, m.Iron, new Vector3(sx * 0.08f * s, 0.25f * s, 0f), new Vector3(sx * 0.14f * s, 0.16f * s, 0.02f * s), 0.014f * s, 0.012f * s, 5);
                Sph(b, m.ToyRed, sx * 0.145f * s, 0.15f * s, 0.02f * s, 0.025f * s, 6, 4);
            }
        }

        private static void PaintJars(Builder b, MaterialLibrary m, float s)
        {
            Material[] lids = { m.ToyRed, m.ToyCobalt, m.ToyTeal };
            for (int i = 0; i < 3; i++)
            {
                float jx = (i - 1) * 0.11f * s;
                float h = (0.16f + (i % 2) * 0.05f) * s;
                Cyl(b, i == 1 ? m.CeramicBlue : m.CeramicWhite, jx, h * 0.5f, 0f, 0.055f * s, 0.062f * s, h, 12);
                Cyl(b, lids[i], jx, h + 0.014f * s, 0f, 0.058f * s, 0.058f * s, 0.028f * s, 12);
                Box(b, m.Paper, jx, h * 0.55f, 0.062f * s, 0.06f * s, 0.05f * s, 0.008f * s, 1f);
            }
            Brush(b, m, new Vector3(0.12f * s, 0.13f * s, -0.02f * s), new Vector3(0.2f * s, 0.34f * s, 0.02f * s), m.ToyRed);
        }

        private static void ShelfBooks(Builder b, MaterialLibrary m, float s)
        {
            Material[] cols = { m.BookRed, m.BookGreen, m.BookBlue, m.BookGold, m.BookOchre, m.BookNavy };
            float x = -0.17f * s;
            for (int i = 0; i < 6; i++)
            {
                float w = (0.055f + (i % 3) * 0.012f) * s;
                float h = (0.24f + ((i * 7) % 5) * 0.02f) * s;
                float lean = i == 5 ? 12f : 0f;
                Push(b, new Vector3(x + w * 0.5f, h * 0.5f, 0f), Quaternion.Euler(0f, 0f, lean));
                Box(b, cols[i % cols.Length], 0f, 0f, 0f, w, h, 0.16f * s, 1f);
                Box(b, m.BookGold, 0f, h * 0.22f, 0f, w + 0.004f, 0.022f * s, 0.164f * s, 1f);
                Box(b, m.BookGold, 0f, -h * 0.22f, 0f, w + 0.004f, 0.016f * s, 0.164f * s, 1f);
                Pop(b);
                x += w + 0.006f * s;
            }
        }

        private static void ToyBall(Builder b, MaterialLibrary m, float s)
        {
            Sph(b, m.ToyRed, 0f, 0.12f * s, 0f, 0.12f * s, 12, 8);
            Torus(b, m.ToyCream, 0f, 0.12f * s, 0f, 0.121f * s, 0.018f * s, 14, 5);
            Push(b, new Vector3(0f, 0.12f * s, 0f), Quaternion.Euler(90f, 0f, 0f));
            Torus(b, m.ToyMustard, 0f, 0f, 0f, 0.121f * s, 0.018f * s, 14, 5);
            Pop(b);
            Sph(b, m.ToyCream, 0f, 0.12f * s, 0.12f * s, 0.03f * s, 8, 6);
        }

        private static void MiniDrum(Builder b, MaterialLibrary m, float s)
        {
            Cyl(b, m.ToyRed, 0f, 0.1f * s, 0f, 0.115f * s, 0.115f * s, 0.16f * s, 12);
            Cyl(b, m.ToyCream, 0f, 0.185f * s, 0f, 0.125f * s, 0.125f * s, 0.025f * s, 12);
            Cyl(b, m.ToyCream, 0f, 0.015f * s, 0f, 0.125f * s, 0.125f * s, 0.025f * s, 12);
            Torus(b, m.Gold, 0f, 0.185f * s, 0f, 0.118f * s, 0.012f * s, 10, 4);
            Torus(b, m.Gold, 0f, 0.015f * s, 0f, 0.118f * s, 0.012f * s, 10, 4);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * MathX.Tau;
                Rod(b, m.ToyCream, new Vector3(Mathf.Cos(a) * 0.12f * s, 0.03f * s, Mathf.Sin(a) * 0.12f * s),
                    new Vector3(Mathf.Cos(a + 0.9f) * 0.12f * s, 0.17f * s, Mathf.Sin(a + 0.9f) * 0.12f * s), 0.008f * s, 0.008f * s, 5);
            }
        }

        private static void ToyCar(Builder b, MaterialLibrary m, float s)
        {
            Material body = m.Balloons[3];
            Box(b, body, 0f, 0.085f * s, 0f, 0.3f * s, 0.085f * s, 0.16f * s, 1f);
            Box(b, m.ToyCream, -0.02f * s, 0.15f * s, 0f, 0.15f * s, 0.07f * s, 0.14f * s, 1f);
            Box(b, m.ToyCobalt, -0.02f * s, 0.155f * s, 0.071f * s, 0.1f * s, 0.04f * s, 0.006f * s, 1f);
            foreach (float wx in new[] { -0.09f, 0.09f })
            foreach (float wz in new[] { -0.085f, 0.085f })
            {
                WheelZ(b, m.Iron, new Vector3(wx * s, 0.055f * s, wz * s), 0.055f * s, 0.035f * s, 8);
                WheelZ(b, m.ToyMustard, new Vector3(wx * s, 0.055f * s, wz * s * 1.03f), 0.028f * s, 0.038f * s, 8);
            }
            Sph(b, m.WarmBulb, 0.145f * s, 0.09f * s, 0.045f * s, 0.018f * s, 5, 4);
            Sph(b, m.WarmBulb, 0.145f * s, 0.09f * s, -0.045f * s, 0.018f * s, 5, 4);
        }

        private static void WoodenDuck(Builder b, MaterialLibrary m, float s)
        {
            Ell(b, m.ToyMustard, 0f, 0.115f * s, 0f, 0.14f * s, 0.1f * s, 0.11f * s, 14, 9);
            Ell(b, m.ToyMustard, 0.06f * s, 0.24f * s, 0f, 0.07f * s, 0.085f * s, 0.065f * s, 12, 8);
            Cyl(b, m.ToyMustard, 0.045f * s, 0.18f * s, 0f, 0.045f * s, 0.06f * s, 0.1f * s, 10);
            Push(b, new Vector3(0.14f * s, 0.235f * s, 0f), Quaternion.Euler(0f, 0f, -80f));
            Cyl(b, m.ToyOrange, 0f, 0f, 0f, 0.01f * s, 0.035f * s, 0.075f * s, 10);
            Pop(b);
            Sph(b, m.BlackFabric, 0.09f * s, 0.26f * s, 0.045f * s, 0.014f * s, 6, 5);
            Sph(b, m.BlackFabric, 0.09f * s, 0.26f * s, -0.045f * s, 0.014f * s, 6, 5);
            Ell(b, m.ToyOrange, -0.01f * s, 0.12f * s, 0.07f * s, 0.07f * s, 0.055f * s, 0.045f * s, 10, 6);
        }

        private static void MiniPlane(Builder b, MaterialLibrary m, float s)
        {
            Push(b, new Vector3(0f, 0.2f * s, 0f), Quaternion.Euler(0f, 0f, 10f));
            RBox(b, m.ToyRed, 0f, 0f, 0f, 0.07f * s, 0.08f * s, 0.34f * s, 0.025f * s, 1f, 1);
            RBox(b, m.ToyCream, 0f, 0.055f * s, 0.02f * s, 0.44f * s, 0.018f * s, 0.11f * s, 0.012f * s, 1f, 1);
            RBox(b, m.ToyCream, 0f, -0.035f * s, 0.02f * s, 0.36f * s, 0.016f * s, 0.09f * s, 0.012f * s, 1f, 1);
            RBox(b, m.ToyCream, 0f, 0.02f * s, -0.16f * s, 0.2f * s, 0.014f * s, 0.06f * s, 0.01f * s, 1f, 1);
            RBox(b, m.ToyRed, 0f, 0.075f * s, -0.16f * s, 0.02f * s, 0.1f * s, 0.08f * s, 0.01f * s, 1f, 1);
            Cyl(b, m.ToyMustard, 0f, 0f, 0.175f * s, 0.05f * s, 0.05f * s, 0.03f * s, 10);
            Push(b, new Vector3(0f, 0f, 0.195f * s), Quaternion.Euler(0f, 0f, 30f));
            Box(b, m.WoodPlywood, 0f, 0f, 0f, 0.22f * s, 0.022f * s, 0.008f * s, 1f);
            Pop(b);
            Pop(b);
        }

        // ------------------------------------------------------------------
        // Crates, barrels, paint buckets, wrapping station
        // ------------------------------------------------------------------

        public static void CrateStack(Builder b, MaterialLibrary m, float x, float z, float scale, uint seed)
        {
            Rng rng = new Rng(seed);
            Crate(b, m, new Vector3(x, 0f, z), 0.82f * scale, rng.Range(-6f, 6f), seed, false);
            Crate(b, m, new Vector3(x + 0.44f * scale, 0f, z + rng.Range(-0.08f, 0.08f) * scale), 0.72f * scale, rng.Range(-10f, 10f), seed + 7, false);
            Crate(b, m, new Vector3(x - 0.16f * scale, 0.78f * scale, z + 0.06f * scale), 0.64f * scale, rng.Range(-18f, 18f), seed + 13, true);
            b.AddColliderCentered(x, z, 1.75f * scale, 1.55f * scale, 1.55f * scale, "crates");
        }

        private static void Crate(Builder b, MaterialLibrary m, Vector3 pos, float size, float yawDeg, uint seed, bool openTop)
        {
            Rng rng = new Rng(seed + 5);
            Push(b, pos, Quaternion.Euler(0f, yawDeg, 0f));
            float h = size;
            // dark interior
            Box(b, m.WoodBeam, 0f, h * 0.5f, 0f, size * 0.86f, h * 0.86f, size * 0.86f, 1.1f);
            // corner posts
            float off = size * 0.5f - 0.035f;
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                RBox(b, m.WoodBeam, sx * off, h * 0.5f, sz * off, 0.07f, h, 0.07f, 0.015f, 1.1f, 1);
            // horizontal slats on four sides
            foreach (float face in new[] { -1f, 1f })
            {
                foreach (float level in new[] { 0.16f, 0.5f, 0.84f })
                {
                    float sy = h * level;
                    if (openTop && level > 0.7f) continue;
                    Box(b, m.WoodPlywood, 0f, sy, face * (size * 0.5f - 0.012f), size - 0.1f, 0.115f, 0.03f, 1.1f);
                    Box(b, m.WoodPlywood, face * (size * 0.5f - 0.012f), sy, 0f, 0.03f, 0.115f, size - 0.1f, 1.1f);
                }
            }
            // diagonal brace on the front
            BoxRot(b, m.WoodPlywood, 0f, h * 0.5f, -(size * 0.5f - 0.02f), 0.075f, size * 1.05f, 0.025f,
                Quaternion.Euler(0f, 0f, 38f), 1.1f);
            // top planks or open tissue paper
            if (!openTop)
            {
                Box(b, m.WoodPlywood, 0f, h - 0.02f, 0f, size * 0.98f, 0.05f, size * 0.98f, 1.1f);
                Box(b, m.WoodBeam, 0f, h + 0.012f, 0f, size * 0.12f, 0.02f, size * 1.0f, 1.1f);
            }
            else
            {
                Ell(b, m.Paper, -0.06f, h * 0.92f, 0.05f, 0.24f * size / 0.64f, 0.12f, 0.2f, 10, 7);
                Ell(b, m.ToyRose, 0.16f, h * 0.9f, -0.1f, 0.16f, 0.1f, 0.15f, 10, 7);
                Ell(b, m.Paper, 0.1f, h * 0.95f, 0.14f, 0.16f, 0.1f, 0.14f, 10, 7);
                Sph(b, m.ToyCobalt, -0.08f, h * 1.02f, -0.02f, 0.1f, 12, 8);
            }
            // shipping label
            if (rng.Chance(0.75f))
            {
                float lx = rng.Range(-0.15f, 0.15f) * size;
                Box(b, m.Paper, lx, h * 0.55f, -(size * 0.5f + 0.006f), 0.22f, 0.15f, 0.012f, 1f);
                Box(b, m.Balloons[(int)(seed % 11)], lx, h * 0.55f + 0.03f, -(size * 0.5f + 0.014f), 0.1f, 0.03f, 0.008f, 1f);
                Box(b, m.ToyRed, lx, h * 0.55f - 0.02f, -(size * 0.5f + 0.014f), 0.14f, 0.02f, 0.008f, 1f);
            }
            Pop(b);
        }

        public static void PaintBuckets(Builder b, MaterialLibrary m, float x, float z, uint seed)
        {
            Rng rng = new Rng(seed);
            Material[] paints = { m.ToyRed, m.ToyTeal, m.ToyMustard, m.ToyCobalt, m.ToyPlum };
            for (int i = 0; i < 4; i++)
            {
                float px = x + (i % 2) * 0.42f - 0.21f + rng.Range(-0.02f, 0.02f);
                float pz = z + (i / 2) * 0.42f - 0.21f + rng.Range(-0.02f, 0.02f);
                Material paint = paints[(i + (int)(seed % 5)) % paints.Length];
                Lathe(b, m.Silver, new Vector3(px, 0f, pz), new[]
                {
                    new Vector2(0.145f, 0f), new Vector2(0.155f, 0.03f), new Vector2(0.165f, 0.3f), new Vector2(0.175f, 0.32f),
                    new Vector2(0.16f, 0.32f), new Vector2(0.15f, 0.29f)
                }, 16, 1f, true, false);
                Torus(b, m.Iron, px, 0.32f, pz, 0.17f, 0.012f, 18, 5);
                Cyl(b, paint, px, 0.285f, pz, 0.148f, 0.148f, 0.012f, 16);
                // handle arc
                Push(b, new Vector3(px, 0.33f, pz), Quaternion.Euler(0f, rng.Range(-30f, 30f), 0f));
                TorusArc(b, m.Brass, 0f, 0f, 0f, 0.17f, 0.012f, 190f, 350f, 14, 5);
                Pop(b);
                // paint drip on the outside
                if (i % 2 == 0)
                {
                    Push(b, new Vector3(px + 0.1f, 0.25f, pz + 0.11f), Quaternion.Euler(0f, 45f, 0f));
                    Box(b, paint, 0f, 0f, 0f, 0.05f, 0.14f, 0.02f, 1f);
                    Sph(b, paint, 0f, -0.075f, 0f, 0.03f, 8, 5);
                    Pop(b);
                }
                // brush in the bucket
                Brush(b, m, new Vector3(px + 0.03f, 0.28f, pz), new Vector3(px + 0.17f, 0.62f, pz - 0.08f), paint);
            }
            // leaning lids
            Push(b, new Vector3(x - 0.46f, 0.08f, z + 0.18f), Quaternion.Euler(0f, 0f, 74f));
            Cyl(b, m.Silver, 0f, 0f, 0f, 0.17f, 0.17f, 0.025f, 16);
            Cyl(b, m.ToyTeal, 0f, 0.015f, 0f, 0.12f, 0.12f, 0.012f, 14);
            Pop(b);
            PaintSplat(b, m, x + 0.1f, z - 0.15f, 1.6f, seed * 13f);
            b.AddColliderCentered(x, z, 1.0f, 1.0f, 0.4f, "paint cans");
        }

        public static void WrappingStation(Builder b, MaterialLibrary m, float x, float z, float yawDeg)
        {
            Push(b, new Vector3(x, 0f, z), Quaternion.Euler(0f, yawDeg, 0f));
            float topY = 0.62f;
            // table
            RBox(b, m.WoodPlywood, 0f, topY - 0.04f, 0f, 2.6f, 0.08f, 1.0f, 0.035f, 1.1f, 1);
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                RBox(b, m.ToyTeal, sx * 1.1f, 0.28f, sz * 0.38f, 0.11f, 0.56f, 0.11f, 0.03f, 1f, 1);
            // gingham tablecloth
            RBox(b, m.GinghamRed, 0f, topY + 0.018f, 0f, 2.64f, 0.03f, 1.04f, 0.015f, 0.8f, 1);
            RBox(b, m.GinghamRed, 0f, topY - 0.11f, -0.52f, 2.64f, 0.24f, 0.03f, 0.012f, 0.8f, 1);
            RBox(b, m.GinghamRed, -1.32f, topY - 0.11f, 0f, 0.03f, 0.24f, 1.04f, 0.012f, 0.8f, 1);
            RBox(b, m.GinghamRed, 1.32f, topY - 0.11f, 0f, 0.03f, 0.24f, 1.04f, 0.012f, 0.8f, 1);
            // paper roll rack: two A-frame ends and a dowel with rolls
            float rackY = topY + 0.34f;
            foreach (float sx in new[] { -0.95f, 0.95f })
            {
                RBox(b, m.WoodPlywood, sx, topY + 0.17f, 0.06f, 0.07f, 0.36f, 0.07f, 0.02f, 1f, 1);
                RBox(b, m.WoodPlywood, sx, topY + 0.035f, 0.06f, 0.16f, 0.06f, 0.36f, 0.02f, 1f, 1);
            }
            Rod(b, m.Brass, new Vector3(-1.0f, rackY, 0.06f), new Vector3(1.0f, rackY, 0.06f), 0.022f, 0.022f, 8);
            Material[] wraps = { m.GiftWrapStripes, m.GiftWrapDots, m.GiftWrapStars, m.GinghamTeal, m.ToyMustard };
            for (int i = 0; i < 5; i++)
            {
                float rx = -0.72f + i * 0.36f;
                Push(b, new Vector3(rx, rackY, 0.06f), Quaternion.Euler(0f, 0f, 90f));
                Cyl(b, wraps[i], 0f, 0f, 0f, 0.085f, 0.085f, 0.3f, 14, 0.5f);
                Cyl(b, m.Paper, 0f, 0.155f, 0f, 0.03f, 0.03f, 0.012f, 8);
                Cyl(b, m.Paper, 0f, -0.155f, 0f, 0.03f, 0.03f, 0.012f, 8);
                Pop(b);
            }
            // rolls standing in a bin
            RBox(b, m.WoodPlywood, 1.02f, topY + 0.12f, -0.24f, 0.42f, 0.2f, 0.4f, 0.025f, 1f, 1);
            for (int i = 0; i < 3; i++)
                Cyl(b, wraps[(i + 1) % wraps.Length], 0.88f + i * 0.14f, topY + 0.42f, -0.24f + (i % 2) * 0.08f, 0.07f, 0.07f, 0.6f, 12, 0.5f);
            // ribbon spools, scissors, tape, tags
            for (int i = 0; i < 3; i++)
            {
                Cyl(b, m.WoodPlywood, -0.65f + i * 0.16f, topY + 0.045f, -0.3f, 0.055f, 0.055f, 0.035f, 12);
                Cyl(b, m.Balloons[i * 3], -0.65f + i * 0.16f, topY + 0.065f, -0.3f, 0.04f, 0.04f, 0.04f, 12);
            }
            Push(b, new Vector3(0.2f, topY + 0.05f, -0.3f), Quaternion.Euler(0f, 25f, 0f));
            RBox(b, m.Silver, 0f, 0f, 0f, 0.26f, 0.02f, 0.04f, 0.008f, 1f, 1);
            Torus(b, m.ToyTeal, -0.15f, 0f, 0f, 0.055f, 0.018f, 12, 5);
            Torus(b, m.ToyTeal, 0.15f, 0f, 0f, 0.055f, 0.018f, 12, 5);
            Pop(b);
            Push(b, new Vector3(-0.2f, topY + 0.04f, -0.26f), Quaternion.Euler(0f, 0f, 0f));
            Torus(b, m.ToyCream, 0f, 0.02f, 0f, 0.055f, 0.022f, 16, 6);
            Pop(b);
            // stacked wrapped gifts
            WrappedGift(b, m, new Vector3(0.62f, topY + 0.035f, -0.24f), 0.34f, 0.24f, 0.28f, 14f, m.GiftWrapStars, m.ToyRed);
            WrappedGift(b, m, new Vector3(0.66f, topY + 0.275f, -0.22f), 0.24f, 0.18f, 0.22f, -10f, m.GiftWrapDots, m.ToyMustard);
            WrappedGift(b, m, new Vector3(-0.98f, topY + 0.035f, -0.18f), 0.26f, 0.3f, 0.24f, -18f, m.GiftWrapStripes, m.ToyTeal);
            Pop(b);
            AddRotatedCollider(b, x, z, 2.7f, 1.1f, 0.75f, yawDeg, "wrapping table");
        }

        public static void WrappedGift(Builder b, MaterialLibrary m, Vector3 pos, float w, float h, float d, float yawDeg, Material wrap, Material ribbon)
        {
            Push(b, pos, Quaternion.Euler(0f, yawDeg, 0f));
            RBox(b, wrap, 0f, h * 0.5f, 0f, w, h, d, 0.018f, 0.42f, 1);
            float band = Mathf.Min(w, d) * 0.16f;
            Box(b, ribbon, 0f, h * 0.5f + 0.002f, 0f, band, h + 0.014f, d + 0.014f, 1f);
            Box(b, ribbon, 0f, h * 0.5f + 0.002f, 0f, w + 0.014f, h + 0.014f, band, 1f);
            // bow loops
            Ell(b, ribbon, -band * 0.7f, h + 0.05f, 0f, band * 0.9f, band * 0.55f, band * 0.45f, 8, 6);
            Ell(b, ribbon, band * 0.7f, h + 0.05f, 0f, band * 0.9f, band * 0.55f, band * 0.45f, 8, 6);
            Sph(b, ribbon, 0f, h + 0.045f, 0f, band * 0.55f, 8, 6);
            // gift tag
            Box(b, m.Paper, w * 0.3f, h * 0.55f, d * 0.5f + 0.006f, 0.075f, 0.045f, 0.008f, 1f);
            Pop(b);
        }

        // ------------------------------------------------------------------
        // Wall decor
        // ------------------------------------------------------------------

        public static void BlueprintFrame(Builder b, MaterialLibrary m, Material blueprint, float x, float y, float z, float width, float height, Vector3 normal)
        {
            Push(b, new Vector3(x, y, z), Quaternion.LookRotation(normal));
            RBox(b, m.WoodBeam, 0f, 0f, 0f, width + 0.12f, height + 0.12f, 0.06f, 0.02f, 1.1f, 1);
            Box(b, m.ToyCream, 0f, 0f, 0.032f, width + 0.02f, height + 0.02f, 0.015f, 1f);
            Quad(b, blueprint, new Vector3(0f, 0f, 0.045f), width, height, Vector3.forward);
            // brass corner pins
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sy in new[] { -1f, 1f })
                Sph(b, m.Brass, sx * (width * 0.5f + 0.035f), sy * (height * 0.5f + 0.035f), 0.045f, 0.018f, 6, 5);
            Pop(b);
        }

        public static void SignPanel(Builder b, MaterialLibrary m, Material sign, float x, float y, float z, float width, float height, Vector3 normal)
        {
            Push(b, new Vector3(x, y, z), Quaternion.LookRotation(normal));
            RBox(b, m.WoodBeam, 0f, 0f, 0f, width + 0.14f, height + 0.14f, 0.08f, 0.03f, 1.1f, 1);
            RBox(b, m.ToyCream, 0f, 0f, 0.03f, width + 0.05f, height + 0.05f, 0.035f, 0.02f, 1f, 1);
            Quad(b, sign, new Vector3(0f, 0f, 0.055f), width, height, Vector3.forward);
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sy in new[] { -1f, 1f })
                Sph(b, m.Brass, sx * (width * 0.5f + 0.035f), sy * (height * 0.5f + 0.035f), 0.055f, 0.022f, 6, 5);
            Pop(b);
        }

        public static void WallShelf(Builder b, MaterialLibrary m, float x, float y, float z, float width, Vector3 normal, int variant)
        {
            Push(b, new Vector3(x, y, z), Quaternion.LookRotation(normal));
            RBox(b, m.WoodPlywood, 0f, 0f, 0.14f, width, 0.055f, 0.28f, 0.015f, 1.1f, 1);
            RBox(b, m.ToyCream, 0f, -0.055f, 0.26f, width * 0.94f, 0.06f, 0.04f, 0.012f, 1f, 1);
            foreach (float sx in new[] { -1f, 1f })
            {
                Box(b, m.Brass, sx * (width * 0.5f - 0.12f), -0.11f, 0.16f, 0.03f, 0.16f, 0.2f, 1f);
            }
            float yTop = 0.03f;
            if (variant % 3 == 0)
            {
                // ceramic jars and paint tins
                for (int i = 0; i < 4; i++)
                {
                    float jx = -width * 0.33f + i * width * 0.22f;
                    Material body = i % 2 == 0 ? m.CeramicWhite : m.CeramicBlue;
                    float h = 0.16f + (i % 2) * 0.05f;
                    Cyl(b, body, jx, yTop + h * 0.5f, 0.14f, 0.055f, 0.06f, h, 12);
                    Cyl(b, m.Balloons[(i + variant) % m.Balloons.Length], jx, yTop + h + 0.012f, 0.14f, 0.058f, 0.058f, 0.026f, 12);
                }
            }
            else if (variant % 3 == 1)
            {
                // leaning books and a small toy
                Material[] cols = { m.BookRed, m.BookGreen, m.BookBlue, m.BookGold, m.BookNavy };
                for (int i = 0; i < 5; i++)
                {
                    float bw = 0.055f + (i % 2) * 0.012f;
                    float bh = 0.22f + (i % 3) * 0.025f;
                    Push(b, new Vector3(-width * 0.32f + i * 0.075f, yTop + bh * 0.5f, 0.14f), Quaternion.Euler(0f, 0f, i == 4 ? 10f : 0f));
                    Box(b, cols[i % cols.Length], 0f, 0f, 0f, bw, bh, 0.16f, 1f);
                    Pop(b);
                }
                BuildTeddy(b, m, new Vector3(width * 0.28f, yTop, 0.14f), 0.17f, 12f, 0);
            }
            else
            {
                // small potted plant and a spinning top
                Lathe(b, m.ToyOrange, new Vector3(-width * 0.25f, yTop, 0.14f), new[]
                {
                    new Vector2(0.07f, 0f), new Vector2(0.095f, 0.14f), new Vector2(0.11f, 0.15f), new Vector2(0.09f, 0.15f)
                }, 12, 1f, true, false);
                for (int i = 0; i < 6; i++)
                {
                    float a = i / 6f * MathX.Tau;
                    Push(b, new Vector3(-width * 0.25f + Mathf.Cos(a) * 0.05f, yTop + 0.2f, 0.14f + Mathf.Sin(a) * 0.05f),
                        Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f) * Quaternion.Euler(28f, 0f, 0f));
                    Ell(b, m.ToySage, 0f, 0.06f, 0f, 0.035f, 0.09f, 0.012f, 8, 5);
                    Pop(b);
                }
                Push(b, new Vector3(width * 0.2f, yTop, 0.14f), Quaternion.identity);
                SpinningTop(b, m, 0.8f);
                Pop(b);
            }
            Pop(b);
        }

        // ------------------------------------------------------------------
        // Plush toys and dolls
        // ------------------------------------------------------------------

        public static void TeddyBear(Builder b, MaterialLibrary m, float x, float z, float scale, float yawDeg, int variant)
        {
            Push(b, new Vector3(x, 0f, z), Quaternion.Euler(0f, yawDeg, 0f));
            BuildTeddy(b, m, Vector3.zero, scale, 0f, variant);
            Pop(b);
            AddRotatedCollider(b, x, z, 1.0f * scale, 0.75f * scale, 1.55f * scale, yawDeg, "teddy");
        }

        public static void BuildTeddy(Builder b, MaterialLibrary m, Vector3 pos, float scale, float yawDeg, int variant)
        {
            bool lo = scale < 0.55f;
            int s1 = lo ? 8 : 16, r1 = lo ? 6 : 11;
            int s2 = lo ? 6 : 12, r2 = lo ? 4 : 8;
            Push(b, pos, Quaternion.Euler(0f, yawDeg, 0f));
            Material fur = m.FurBrown;
            Material belly = m.FurCream;
            Material bow = variant % 2 == 0 ? m.ToyRed : m.ToyTeal;
            // body + belly
            Ell(b, fur, 0f, 0.55f, 0f, 0.44f, 0.52f, 0.4f, s1, r1);
            Ell(b, belly, 0f, 0.54f, 0.22f, 0.27f, 0.33f, 0.2f, s1 - 2, r1 - 2);
            // head
            Ell(b, fur, 0f, 1.12f, 0.03f, 0.38f, 0.35f, 0.36f, s1, r1);
            // ears + inner ears
            foreach (float sx in new[] { -1f, 1f })
            {
                Sph(b, fur, sx * 0.29f, 1.39f, 0f, 0.145f, s2, r2);
                Sph(b, belly, sx * 0.29f, 1.4f, 0.075f, 0.075f, s2 - 2, r2 - 1);
            }
            // muzzle, nose, eyes, smile
            Ell(b, belly, 0f, 1.04f, 0.3f, 0.17f, 0.13f, 0.14f, s2, r2);
            Ell(b, m.BlackFabric, 0f, 1.09f, 0.425f, 0.055f, 0.042f, 0.04f, 8, 6);
            foreach (float sx in new[] { -1f, 1f })
            {
                Sph(b, m.BlackFabric, sx * 0.145f, 1.2f, 0.305f, 0.042f, 8, 6);
                if (!lo)
                {
                    Sph(b, m.ToyCream, sx * 0.145f - 0.012f, 1.215f, 0.338f, 0.014f, 6, 5);
                    Ell(b, m.ToyRose, sx * 0.25f, 1.1f, 0.27f, 0.055f, 0.035f, 0.03f, 8, 5);
                }
            }
            if (!lo)
            {
                Rod(b, m.BlackFabric, new Vector3(-0.05f, 1.01f, 0.42f), new Vector3(0f, 0.985f, 0.43f), 0.012f, 0.012f, 5);
                Rod(b, m.BlackFabric, new Vector3(0.05f, 1.01f, 0.42f), new Vector3(0f, 0.985f, 0.43f), 0.012f, 0.012f, 5);
            }
            // arms tucked into the shoulders
            foreach (float sx in new[] { -1f, 1f })
            {
                Push(b, new Vector3(sx * 0.37f, 0.74f, 0.07f), Quaternion.Euler(0f, 0f, sx * -18f));
                Ell(b, fur, 0f, 0f, 0f, 0.15f, 0.29f, 0.16f, s2, r2);
                Ell(b, belly, sx * 0.015f, -0.17f, 0.095f, 0.088f, 0.075f, 0.07f, s2 - 2, r2 - 1);
                Pop(b);
            }
            // legs and paw pads
            foreach (float sx in new[] { -1f, 1f })
            {
                Ell(b, fur, sx * 0.27f, 0.25f, 0.2f, 0.2f, 0.24f, 0.34f, s2, r2);
                Ell(b, belly, sx * 0.27f, 0.22f, 0.47f, 0.13f, 0.145f, 0.075f, s2 - 2, r2 - 1);
                if (!lo)
                    foreach (float tx in new[] { -0.055f, 0f, 0.055f })
                        Sph(b, fur, sx * 0.27f + tx, 0.3f, 0.53f, 0.028f, 6, 5);
            }
            // bow tie
            Ell(b, bow, -0.14f, 0.9f, 0.33f, 0.14f, 0.105f, 0.055f, s2, r2);
            Ell(b, bow, 0.14f, 0.9f, 0.33f, 0.14f, 0.105f, 0.055f, s2, r2);
            Sph(b, bow, 0f, 0.9f, 0.36f, 0.065f, s2 - 2, r2 - 1);
            // stitched heart patch on the belly
            if (variant % 3 == 0 && !lo)
            {
                Push(b, new Vector3(0f, 0.58f, 0.425f), Quaternion.Euler(0f, 0f, 0f));
                Ell(b, m.ToyRed, -0.028f, 0.015f, 0f, 0.04f, 0.04f, 0.012f, 8, 5);
                Ell(b, m.ToyRed, 0.028f, 0.015f, 0f, 0.04f, 0.04f, 0.012f, 8, 5);
                Tri(b, m.ToyRed, new Vector3(-0.062f, 0f, 0f), new Vector3(0.062f, 0f, 0f), new Vector3(0f, -0.075f, 0f), Vector3.forward, true);
                Pop(b);
            }
            Pop(b);
        }

        public static void BuildDoll(Builder b, MaterialLibrary m, Vector3 pos, float scale, float yawDeg, Material dress, Material hair)
        {
            bool lo = scale < 0.6f;
            Push(b, pos, Quaternion.Euler(0f, yawDeg, 0f));
            // dress
            Lathe(b, dress, new Vector3(0f, 0f, 0f), new[]
            {
                new Vector2(0.19f, 0f), new Vector2(0.18f, 0.04f), new Vector2(0.14f, 0.16f), new Vector2(0.11f, 0.28f),
                new Vector2(0.09f, 0.36f)
            }, lo ? 9 : 12, 1f, true, true);
            // pinafore / collar
            Torus(b, m.ToyCream, 0f, 0.36f, 0f, 0.1f, 0.022f, lo ? 9 : 14, lo ? 4 : 5);
            Ell(b, m.ToyCream, 0f, 0.22f, 0.09f, 0.085f, 0.13f, 0.05f, lo ? 7 : 10, lo ? 5 : 7);
            // arms
            foreach (float sx in new[] { -1f, 1f })
            {
                Rod(b, m.CeramicWhite, new Vector3(sx * 0.09f, 0.33f, 0f), new Vector3(sx * 0.22f, 0.17f, 0.03f), 0.028f, 0.024f, lo ? 5 : 7);
                Sph(b, m.CeramicWhite, sx * 0.23f, 0.155f, 0.03f, 0.032f, lo ? 5 : 8, lo ? 4 : 6);
            }
            // head
            Sph(b, m.CeramicWhite, 0f, 0.48f, 0f, 0.135f, lo ? 9 : 12, lo ? 6 : 8);
            // hair cap, bun and fringe
            Ell(b, hair, 0f, 0.53f, -0.02f, 0.145f, 0.125f, 0.14f, lo ? 9 : 12, lo ? 6 : 8);
            Ell(b, hair, 0f, 0.49f, 0.1f, 0.13f, 0.05f, 0.06f, lo ? 7 : 10, lo ? 5 : 6);
            Sph(b, hair, 0f, 0.62f, -0.08f, 0.075f, lo ? 7 : 10, lo ? 5 : 7);
            // face
            foreach (float sx in new[] { -1f, 1f })
            {
                Sph(b, m.BlackFabric, sx * 0.048f, 0.49f, 0.122f, 0.017f, 5, 4);
                Ell(b, m.ToyRose, sx * 0.078f, 0.455f, 0.105f, 0.025f, 0.018f, 0.012f, 5, 4);
            }
            Sph(b, m.ToyRed, 0f, 0.435f, 0.128f, 0.016f, 5, 4);
            Pop(b);
        }

        public static void DollHouse(Builder b, MaterialLibrary m, float x, float z, float yawDeg, int variant)
        {
            Push(b, new Vector3(x, 0f, z), Quaternion.Euler(0f, yawDeg, 0f));
            Material wall = variant == 0 ? m.ToyCream : variant == 1 ? m.ToyRose : m.ToySage;
            Material roof = variant == 0 ? m.ToyTeal : variant == 1 ? m.ToyCobalt : m.ToyRed;
            Material trim = m.ToyCream;
            // base
            RBox(b, m.WoodWalnut, 0f, 0.06f, 0f, 1.72f, 0.12f, 0.82f, 0.03f, 1.1f, 1);
            // main body (two storeys)
            RBox(b, wall, 0f, 0.76f, 0f, 1.5f, 1.3f, 0.56f, 0.025f, 1f, 1);
            // corner posts and floor bands
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                Box(b, trim, sx * 0.72f, 0.76f, sz * 0.26f, 0.08f, 1.32f, 0.08f, 1f);
            Box(b, trim, 0f, 0.77f, 0f, 1.56f, 0.07f, 0.62f, 1f);
            Box(b, trim, 0f, 1.4f, 0f, 1.56f, 0.06f, 0.62f, 1f);
            // gable walls + roof
            Tri(b, wall, new Vector3(-0.75f, 1.41f, 0.28f), new Vector3(0.75f, 1.41f, 0.28f), new Vector3(0f, 1.95f, 0.28f), Vector3.forward, true);
            Tri(b, wall, new Vector3(-0.75f, 1.41f, -0.28f), new Vector3(0.75f, 1.41f, -0.28f), new Vector3(0f, 1.95f, -0.28f), Vector3.back, true);
            foreach (float sx in new[] { -1f, 1f })
            {
                Push(b, new Vector3(sx * 0.42f, 1.71f, 0f), Quaternion.Euler(0f, 0f, sx * -36f));
                RBox(b, roof, 0f, 0f, 0f, 1.0f, 0.08f, 0.74f, 0.025f, 1f, 1);
                // shingle rows
                for (int r = 0; r < 3; r++)
                    Box(b, roof, 0f, 0.045f, -0.22f + r * 0.22f, 0.96f, 0.025f, 0.11f, 1f);
                Pop(b);
            }
            RBox(b, m.Gold, 0f, 1.98f, 0f, 0.09f, 0.07f, 0.8f, 0.025f, 1f, 1);
            // chimney
            RBox(b, m.ToyRed, 0.48f, 1.92f, -0.08f, 0.2f, 0.52f, 0.2f, 0.02f, 1f, 1);
            RBox(b, trim, 0.48f, 2.2f, -0.08f, 0.27f, 0.07f, 0.27f, 0.02f, 1f, 1);
            // front door and porch
            RBox(b, m.ToyRed, 0f, 0.52f, 0.285f, 0.28f, 0.5f, 0.04f, 0.03f, 1f, 1);
            Box(b, trim, 0f, 0.8f, 0.31f, 0.36f, 0.06f, 0.05f, 1f);
            foreach (float sx in new[] { -1f, 1f }) Box(b, trim, sx * 0.16f, 0.52f, 0.31f, 0.05f, 0.52f, 0.05f, 1f);
            Sph(b, m.Brass, 0.08f, 0.52f, 0.315f, 0.028f, 8, 6);
            RBox(b, roof, 0f, 0.86f, 0.42f, 0.52f, 0.06f, 0.32f, 0.02f, 1f, 1);
            foreach (float sx in new[] { -1f, 1f })
                RBox(b, trim, sx * 0.21f, 0.76f, 0.5f, 0.05f, 0.24f, 0.05f, 0.015f, 1f, 1);
            // windows with shutters and flower boxes
            float[] wx = { -0.44f, 0.44f };
            float[] wy = { 0.48f, 1.08f };
            foreach (float px in wx)
            foreach (float py in wy)
            {
                RBox(b, trim, px, py, 0.295f, 0.32f, 0.38f, 0.04f, 0.015f, 1f, 1);
                Box(b, m.Mirror, px, py, 0.32f, 0.23f, 0.29f, 0.015f, 1f);
                Box(b, trim, px, py, 0.33f, 0.03f, 0.3f, 0.012f, 1f);
                Box(b, trim, px, py, 0.33f, 0.24f, 0.03f, 0.012f, 1f);
                Box(b, roof, px - 0.2f, py, 0.3f, 0.09f, 0.36f, 0.03f, 1f);
                Box(b, roof, px + 0.2f, py, 0.3f, 0.09f, 0.36f, 0.03f, 1f);
                if (py < 0.6f)
                {
                    RBox(b, m.WoodPlywood, px, py - 0.24f, 0.34f, 0.34f, 0.08f, 0.12f, 0.015f, 1f, 1);
                    for (int f = 0; f < 4; f++)
                    {
                        float fx = px - 0.12f + f * 0.08f;
                        Sph(b, m.ToySage, fx, py - 0.19f, 0.37f, 0.045f, 7, 5);
                        Sph(b, f % 2 == 0 ? m.ToyRose : m.ToyMustard, fx, py - 0.15f, 0.39f, 0.035f, 7, 5);
                    }
                }
            }
            // side windows
            foreach (float sx in new[] { -1f, 1f })
            {
                RBox(b, trim, sx * 0.755f, 1.02f, 0f, 0.04f, 0.34f, 0.3f, 0.015f, 1f, 1);
                Box(b, m.Mirror, sx * 0.78f, 1.02f, 0f, 0.015f, 0.25f, 0.21f, 1f);
            }
            Pop(b);
            AddRotatedCollider(b, x, z, 1.7f, 0.74f, 1.9f, yawDeg, "dollhouse");
        }

        public static void RockingHorse(Builder b, MaterialLibrary m, float x, float z, float yawDeg)
        {
            Push(b, new Vector3(x, 0f, z), Quaternion.Euler(0f, yawDeg, 0f));
            // rockers (arcs in XY plane)
            foreach (float sz in new[] { -0.26f, 0.26f })
            {
                Push(b, new Vector3(0f, 0.64f, sz), Quaternion.Euler(90f, 0f, 0f));
                TorusArc(b, m.ToyRed, 0f, 0f, 0f, 0.62f, 0.042f, 24f, 156f, 22, 7);
                Pop(b);
            }
            // legs running down to the rockers
            foreach (float sx in new[] { -0.34f, 0.34f })
            foreach (float sz in new[] { -0.26f, 0.26f })
            {
                Rod(b, m.WoodPlywood, new Vector3(sx, 0.11f, sz), new Vector3(sx * 0.9f, 0.9f, sz * 0.84f), 0.048f, 0.058f, 8);
                Sph(b, m.ToyMustard, sx * 0.9f, 0.91f, sz * 0.84f, 0.068f, 8, 6);
                Sph(b, m.ToyRed, sx, 0.12f, sz, 0.055f, 8, 6);
            }
            // body
            Ell(b, m.ToyCream, 0f, 0.98f, 0f, 0.44f, 0.25f, 0.23f, 16, 10);
            // neck + head
            Push(b, new Vector3(0.34f, 1.2f, 0f), Quaternion.Euler(0f, 0f, -28f));
            Ell(b, m.ToyCream, 0f, 0f, 0f, 0.16f, 0.32f, 0.15f, 12, 8);
            Pop(b);
            Ell(b, m.ToyCream, 0.56f, 1.44f, 0f, 0.24f, 0.15f, 0.135f, 14, 9);
            Ell(b, m.ToyCream, 0.76f, 1.37f, 0f, 0.11f, 0.095f, 0.095f, 10, 7);
            // ears, eyes, nostrils
            foreach (float sz in new[] { -0.075f, 0.075f })
            {
                Push(b, new Vector3(0.45f, 1.6f, sz), Quaternion.Euler(0f, 0f, -8f));
                Cyl(b, m.ToyCream, 0f, 0f, 0f, 0.005f, 0.045f, 0.12f, 8);
                Pop(b);
                Sph(b, m.BlackFabric, 0.62f, 1.48f, sz * 1.5f, 0.024f, 8, 6);
            }
            Sph(b, m.BlackFabric, 0.845f, 1.38f, 0.045f, 0.016f, 6, 5);
            Sph(b, m.BlackFabric, 0.845f, 1.38f, -0.045f, 0.016f, 6, 5);
            // mane
            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f;
                Ell(b, m.ToyMustard, Mathf.Lerp(0.3f, 0.5f, t), Mathf.Lerp(1.3f, 1.58f, t), 0f, 0.075f, 0.075f, 0.06f, 8, 6);
            }
            // tail
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f;
                Ell(b, m.ToyMustard, Mathf.Lerp(-0.42f, -0.64f, t), Mathf.Lerp(1.02f, 0.58f, t) + Mathf.Sin(t * Mathf.PI) * 0.06f, 0f,
                    0.075f - t * 0.02f, 0.1f, 0.075f, 8, 6);
            }
            // saddle, blanket and girth
            RBox(b, m.ToyTeal, 0.02f, 1.21f, 0f, 0.42f, 0.045f, 0.5f, 0.02f, 1f, 1);
            RBox(b, m.ToyRed, 0.02f, 1.25f, 0f, 0.3f, 0.06f, 0.34f, 0.025f, 1f, 1);
            Box(b, m.ToyMustard, 0.02f, 1.29f, 0f, 0.04f, 0.02f, 0.36f, 1f);
            foreach (float sz in new[] { -0.23f, 0.23f })
                Box(b, m.ToyMustard, 0.02f, 1.02f, sz, 0.06f, 0.42f, 0.02f, 1f);
            // brass handle bar
            Rod(b, m.Brass, new Vector3(0.58f, 1.54f, -0.19f), new Vector3(0.58f, 1.54f, 0.19f), 0.022f, 0.022f, 8);
            foreach (float sz in new[] { -0.19f, 0.19f }) Sph(b, m.Brass, 0.58f, 1.54f, sz, 0.035f, 8, 6);
            // stirrups
            foreach (float sz in new[] { -0.26f, 0.26f })
            {
                Rod(b, m.ToyMustard, new Vector3(0.02f, 1.14f, sz), new Vector3(0.02f, 0.86f, sz * 1.05f), 0.012f, 0.012f, 5);
                Push(b, new Vector3(0.02f, 0.83f, sz * 1.05f), Quaternion.Euler(90f, 0f, 0f));
                Torus(b, m.Brass, 0f, 0f, 0f, 0.05f, 0.014f, 12, 5);
                Pop(b);
            }
            Pop(b);
            AddRotatedCollider(b, x, z, 1.25f, 0.72f, 1.35f, yawDeg, "rocking horse");
        }

        public static void JackInTheBox(Builder b, MaterialLibrary m, float x, float z, float scale, float yawDeg)
        {
            Push(b, new Vector3(x, 0f, z), Quaternion.Euler(0f, yawDeg, 0f));
            // box with wrapping paper and gold trim
            RBox(b, m.GiftWrapStars, 0f, 0.29f, 0f, 0.62f, 0.56f, 0.62f, 0.03f, 0.4f, 1);
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                Box(b, m.Gold, sx * 0.3f, 0.29f, sz * 0.3f, 0.05f, 0.58f, 0.05f, 1f);
            Box(b, m.Gold, 0f, 0.58f, 0f, 0.66f, 0.035f, 0.66f, 1f);
            RBox(b, m.ToyRed, 0f, 0.63f, 0f, 0.66f, 0.08f, 0.66f, 0.025f, 1f, 1);
            // front emblem
            Box(b, m.ToyCream, 0f, 0.32f, 0.317f, 0.3f, 0.24f, 0.02f, 1f);
            Push(b, new Vector3(0f, 0.32f, 0.33f), Quaternion.Euler(0f, 0f, 45f));
            Box(b, m.ToyMustard, 0f, 0f, 0f, 0.1f, 0.1f, 0.012f, 1f);
            Pop(b);
            // crank
            Rod(b, m.Brass, new Vector3(0.32f, 0.32f, 0f), new Vector3(0.44f, 0.32f, 0f), 0.022f, 0.022f, 8);
            Rod(b, m.Brass, new Vector3(0.44f, 0.32f, 0f), new Vector3(0.44f, 0.44f, 0f), 0.018f, 0.018f, 8);
            Sph(b, m.ToyRed, 0.44f, 0.47f, 0f, 0.055f, 10, 7);
            // spring
            for (int i = 0; i < 4; i++)
            {
                Push(b, new Vector3(Mathf.Sin(i * 1.7f) * 0.03f, 0.72f + i * 0.075f, 0f), Quaternion.Euler(8f, i * 22f, 8f));
                Torus(b, i % 2 == 0 ? m.Gold : m.ToyRed, 0f, 0f, 0f, 0.12f - i * 0.012f, 0.02f, 16, 5);
                Pop(b);
            }
            // jester head
            float hy = 1.06f;
            Sph(b, m.CeramicWhite, 0f, hy, 0f, 0.17f, 14, 10);
            foreach (float sx in new[] { -1f, 1f })
            {
                Sph(b, m.BlackFabric, sx * 0.06f, hy + 0.025f, 0.15f, 0.025f, 8, 6);
                Ell(b, m.ToyRose, sx * 0.1f, hy - 0.035f, 0.135f, 0.035f, 0.025f, 0.02f, 8, 5);
            }
            Sph(b, m.ToyRed, 0f, hy - 0.05f, 0.165f, 0.03f, 8, 6);
            // ruff collar
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * MathX.Tau;
                Ell(b, i % 2 == 0 ? m.ToyCream : m.ToyMustard, Mathf.Cos(a) * 0.16f, 0.86f, Mathf.Sin(a) * 0.16f, 0.09f, 0.045f, 0.09f, 8, 5);
            }
            // three-point jester hat with bells
            Material[] hatCols = { m.ToyRed, m.ToyTeal, m.ToyMustard };
            for (int i = 0; i < 3; i++)
            {
                float a = i * MathX.Tau / 3f + Mathf.PI * 0.5f;
                Vector3 dir = new Vector3(Mathf.Cos(a) * 0.22f, 0.32f, Mathf.Sin(a) * 0.22f);
                Vector3 basePos = new Vector3(Mathf.Cos(a) * 0.07f, hy + 0.1f, Mathf.Sin(a) * 0.07f);
                Rod(b, hatCols[i], basePos, basePos + dir, 0.08f, 0.012f, 10);
                Sph(b, m.Gold, basePos.x + dir.x, basePos.y + dir.y + 0.02f, basePos.z + dir.z, 0.045f, 8, 6);
            }
            Cyl(b, m.ToyRed, 0f, hy + 0.135f, 0f, 0.12f, 0.17f, 0.08f, 14);
            // tiny gloved hands
            foreach (float sx in new[] { -1f, 1f })
            {
                Rod(b, m.ToyRed, new Vector3(sx * 0.14f, 0.8f, 0.06f), new Vector3(sx * 0.24f, 0.92f, 0.12f), 0.03f, 0.025f, 7);
                Sph(b, m.ToyCream, sx * 0.25f, 0.94f, 0.13f, 0.055f, 8, 6);
            }
            Pop(b);
            AddRotatedCollider(b, x, z, 0.72f * scale, 0.72f * scale, 1.2f * scale, yawDeg, "jack in the box");
        }

        public static void ToyDrum(Builder b, MaterialLibrary m, float x, float z, float scale)
        {
            Push(b, new Vector3(x, 0f, z), Quaternion.identity);
            float r = 0.38f * scale, h = 0.55f * scale;
            Cyl(b, m.ToyRed, 0f, 0.05f * scale + h * 0.5f, 0f, r, r, h, 20);
            Cyl(b, m.ToyCream, 0f, 0.05f * scale + h + 0.02f * scale, 0f, r + 0.025f * scale, r + 0.025f * scale, 0.05f * scale, 20);
            Cyl(b, m.ToyCream, 0f, 0.05f * scale - 0.01f * scale, 0f, r + 0.025f * scale, r + 0.025f * scale, 0.05f * scale, 20);
            Cyl(b, m.Paper, 0f, 0.05f * scale + h + 0.047f * scale, 0f, r - 0.03f * scale, r - 0.03f * scale, 0.012f * scale, 20);
            Torus(b, m.Gold, 0f, 0.05f * scale + h + 0.02f * scale, 0f, r + 0.03f * scale, 0.018f * scale, 22, 6);
            Torus(b, m.Gold, 0f, 0.05f * scale - 0.01f * scale, 0f, r + 0.03f * scale, 0.018f * scale, 22, 6);
            // painted zigzag band
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * MathX.Tau;
                Push(b, new Vector3(Mathf.Cos(a) * (r + 0.005f), 0.05f * scale + h * 0.5f, Mathf.Sin(a) * (r + 0.005f)),
                    Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f));
                Box(b, m.ToyCream, 0f, 0f, 0f, 0.075f * scale, 0.085f * scale, 0.015f * scale, 1f);
                Pop(b);
            }
            // top emblem
            Push(b, new Vector3(0f, 0.05f * scale + h + 0.055f * scale, 0f), Quaternion.identity);
            Torus(b, m.ToyMustard, 0f, 0f, 0f, 0.14f * scale, 0.02f * scale, 16, 5);
            Ell(b, m.ToyMustard, 0f, 0f, 0f, 0.08f * scale, 0.008f * scale, 0.08f * scale, 10, 5);
            Pop(b);
            // rope lacing
            for (int i = 0; i < 10; i++)
            {
                float a0 = i / 10f * MathX.Tau;
                float a1 = (i + 1) / 10f * MathX.Tau;
                Rod(b, m.ToyCream, new Vector3(Mathf.Cos(a0) * (r + 0.015f), 0.05f * scale + 0.03f * scale, Mathf.Sin(a0) * (r + 0.015f)),
                    new Vector3(Mathf.Cos(a1) * (r + 0.015f), 0.05f * scale + h - 0.03f * scale, Mathf.Sin(a1) * (r + 0.015f)), 0.012f * scale, 0.012f * scale, 5);
            }
            // drumsticks
            Rod(b, m.WoodPlywood, new Vector3(-0.3f * scale, 0.72f * scale, -0.18f * scale), new Vector3(0.25f * scale, 0.95f * scale, 0.16f * scale), 0.018f * scale, 0.018f * scale, 6);
            Sph(b, m.WoodPlywood, 0.27f * scale, 0.96f * scale, 0.17f * scale, 0.055f * scale, 8, 6);
            Rod(b, m.WoodPlywood, new Vector3(-0.26f * scale, 0.95f * scale, 0.2f * scale), new Vector3(0.28f * scale, 0.72f * scale, -0.14f * scale), 0.018f * scale, 0.018f * scale, 6);
            Sph(b, m.WoodPlywood, -0.28f * scale, 0.96f * scale, 0.21f * scale, 0.055f * scale, 8, 6);
            Pop(b);
            AddRotatedCollider(b, x, z, 0.85f * scale, 0.85f * scale, 0.72f * scale, 0f, "toy drum");
        }

        public static void SpoolCluster(Builder b, MaterialLibrary m, float x, float z)
        {
            Push(b, new Vector3(x, 0f, z), Quaternion.identity);
            Material[] threads = { m.ToyRed, m.ToyTeal, m.ToyMustard };
            for (int i = 0; i < 3; i++)
            {
                float px = (i - 1) * 0.44f;
                float pz = i == 1 ? 0.24f : 0f;
                Cyl(b, m.WoodOakLight, px, 0.09f, pz, 0.2f, 0.2f, 0.08f, 18);
                Cyl(b, m.WoodOakLight, px, 0.51f, pz, 0.2f, 0.2f, 0.08f, 18);
                Cyl(b, m.Brass, px, 0.08f, pz, 0.045f, 0.045f, 0.02f, 10);
                Cyl(b, threads[i], px, 0.3f, pz, 0.145f, 0.145f, 0.36f, 18);
                for (int k = 0; k < 3; k++)
                    Torus(b, threads[i], px, 0.17f + k * 0.13f, pz, 0.147f, 0.016f, 18, 5);
                // loose thread curl
                TorusArc(b, threads[i], px + 0.16f, 0.09f, pz + 0.04f, 0.1f, 0.01f, 20f, 210f, 12, 5);
            }
            // a small spool lying on its side
            Push(b, new Vector3(0.42f, 0.12f, 0.36f), Quaternion.Euler(90f, 0f, 0f));
            Cyl(b, m.WoodOakLight, 0f, 0f, 0f, 0.11f, 0.11f, 0.05f, 14);
            Cyl(b, m.ToyCobalt, 0f, 0.07f, 0f, 0.08f, 0.08f, 0.14f, 14);
            Cyl(b, m.WoodOakLight, 0f, 0.16f, 0f, 0.11f, 0.11f, 0.05f, 14);
            Pop(b);
            // giant button leaning against the spools
            Push(b, new Vector3(-0.5f, 0.19f, -0.28f), Quaternion.Euler(72f, 25f, 0f));
            Cyl(b, m.ToyCobalt, 0f, 0f, 0f, 0.19f, 0.19f, 0.04f, 20);
            Torus(b, m.ToyCobalt, 0f, 0.01f, 0f, 0.13f, 0.02f, 18, 5);
            foreach (float hx in new[] { -0.04f, 0.04f })
            {
                Cyl(b, m.BlackFabric, hx, 0.022f, 0f, 0.018f, 0.018f, 0.01f, 8);
                Cyl(b, m.BlackFabric, hx, -0.022f, 0f, 0.018f, 0.018f, 0.01f, 8);
            }
            Pop(b);
            Pop(b);
            AddRotatedCollider(b, x, z, 1.35f, 0.72f, 0.58f, 0f, "thread spools");
        }

        public static void Xylophone(Builder b, MaterialLibrary m, float x, float y, float z)
        {
            Push(b, new Vector3(x, y, z), Quaternion.identity);
            Box(b, m.WoodPlywood, 0f, 0.03f, 0f, 1.15f, 0.06f, 0.42f, 1f);
            Box(b, m.WoodBeam, 0f, 0.0f, 0.17f, 1.15f, 0.04f, 0.07f, 1f);
            Box(b, m.WoodBeam, 0f, 0.0f, -0.17f, 1.15f, 0.04f, 0.07f, 1f);
            Material[] keys = { m.ToyRed, m.ToyMustard, m.ToyTeal, m.ToyCobalt, m.ToyPlum, m.ToyOrange };
            for (int i = 0; i < keys.Length; i++)
            {
                float px = -0.43f + i * 0.17f;
                RBox(b, keys[i], px, 0.085f, 0f, 0.13f, 0.05f, 0.36f - i * 0.025f, 0.015f, 1f, 1);
                Sph(b, m.Brass, px, 0.115f, 0.14f, 0.018f, 6, 5);
                Sph(b, m.Brass, px, 0.115f, -0.14f, 0.018f, 6, 5);
            }
            Rod(b, m.WoodPlywood, new Vector3(-0.56f, 0.14f, -0.28f), new Vector3(-0.18f, 0.22f, 0.22f), 0.014f, 0.014f, 6);
            Sph(b, m.ToyRed, -0.16f, 0.23f, 0.24f, 0.045f, 8, 6);
            Rod(b, m.WoodPlywood, new Vector3(-0.5f, 0.16f, -0.32f), new Vector3(-0.1f, 0.2f, 0.18f), 0.014f, 0.014f, 6);
            Sph(b, m.ToyCobalt, -0.08f, 0.21f, 0.2f, 0.045f, 8, 6);
            Pop(b);
        }

        // ------------------------------------------------------------------
        // Train sets
        // ------------------------------------------------------------------

        public static void TrainSet(Builder b, MaterialLibrary m, float x, float z, uint seed, int variant)
        {
            Push(b, new Vector3(x, 0f, z), Quaternion.identity);
            float hx = 2.15f, hz = 1.25f, r = 0.55f;
            List<Vector3> pts = TrackLoop(hx, hz, r, 0.24f);
            // roadbed
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 p = pts[i];
                Vector3 q = pts[(i + 1) % pts.Count];
                Vector3 d = q - p;
                float len = d.magnitude;
                if (len < 0.001f) continue;
                Quaternion rot = Quaternion.LookRotation(d / len);
                Vector3 mid = (p + q) * 0.5f;
                b.Batch(m.WoodPlywood).Box(new Vector3(mid.x, 0.012f, mid.z), new Vector3(0.34f, 0.024f, len * 1.06f), rot, 1f, Col(b, m.WoodPlywood));
                if (i % 1 == 0)
                {
                    b.Batch(m.WoodWalnut).Box(new Vector3(mid.x, 0.032f, mid.z), new Vector3(0.3f, 0.03f, len * 0.62f), rot, 1f, Col(b, m.WoodWalnut));
                }
                Vector3 perp = new Vector3(-d.z, 0f, d.x) / len;
                Vector3 a1 = p + perp * 0.105f, a2 = q + perp * 0.105f;
                Vector3 b1 = p - perp * 0.105f, b2 = q - perp * 0.105f;
                Rod(b, m.Brass, new Vector3(a1.x, 0.058f, a1.z), new Vector3(a2.x, 0.058f, a2.z), 0.021f, 0.021f, 6);
                Rod(b, m.Brass, new Vector3(b1.x, 0.058f, b1.z), new Vector3(b2.x, 0.058f, b2.z), 0.021f, 0.021f, 6);
            }
            // pond in the middle with a little duck (kept off the quilted hall rug)
            if (variant != 0)
            {
                Ell(b, m.ToyCobalt, 0.35f, 0.02f, 0.05f, 0.62f, 0.014f, 0.36f, 16, 7);
                Ell(b, m.Glass, 0.35f, 0.028f, 0.05f, 0.52f, 0.01f, 0.28f, 14, 6);
                Push(b, new Vector3(0.2f, 0.03f, 0.02f), Quaternion.Euler(0f, 20f, 0f));
                WoodenDuck(b, m, 0.6f);
                Pop(b);
            }
            // wooden trees around the loop
            for (int i = 0; i < 4; i++)
            {
                float tx = (i % 2 == 0 ? -1f : 1f) * (hx + 0.42f);
                float tz = (i < 2 ? -1f : 1f) * 0.55f;
                ToyTree(b, m, new Vector3(tx, 0f, tz), 0.7f + (i % 2) * 0.2f, i % 2 == 0 ? m.ToySage : m.ToyTeal);
            }
            // station platform on the +z straight
            Push(b, new Vector3(-0.7f, 0f, hz + 0.42f), Quaternion.identity);
            RBox(b, m.WoodPlywood, 0f, 0.09f, 0f, 1.1f, 0.18f, 0.46f, 0.02f, 1.1f, 1);
            RBox(b, m.ToyCream, 0f, 0.2f, 0.05f, 0.72f, 0.28f, 0.3f, 0.025f, 1f, 1);
            RBox(b, m.ToyRed, 0f, 0.38f, 0.05f, 0.84f, 0.07f, 0.4f, 0.025f, 1f, 1);
            Box(b, m.Mirror, 0f, 0.23f, 0.205f, 0.3f, 0.14f, 0.015f, 1f);
            Box(b, m.ToyMustard, 0f, 0.12f, 0.235f, 0.4f, 0.06f, 0.01f, 1f);
            foreach (float sx in new[] { -0.58f, 0.58f })
                RBox(b, m.WoodBeam, sx, 0.38f, 0.08f, 0.05f, 0.62f, 0.05f, 0.012f, 1f, 1);
            RBox(b, m.ToyRed, 0f, 0.72f, 0.08f, 1.3f, 0.07f, 0.5f, 0.025f, 1f, 1);
            Pop(b);
            // signal post
            Push(b, new Vector3(hx + 0.35f, 0f, 0.0f), Quaternion.identity);
            Cyl(b, m.WoodBeam, 0f, 0.42f, 0f, 0.035f, 0.045f, 0.84f, 8);
            RBox(b, m.ToyRed, 0f, 0.8f, 0f, 0.16f, 0.28f, 0.08f, 0.02f, 1f, 1);
            Sph(b, m.ToyCream, 0f, 0.86f, 0.045f, 0.035f, 8, 6);
            Sph(b, m.ToyTeal, 0f, 0.74f, 0.045f, 0.035f, 8, 6);
            Pop(b);
            Pop(b);
        }

        private static List<Vector3> TrackLoop(float hx, float hz, float r, float spacing)
        {
            List<Vector3> pts = new List<Vector3>();
            float cx = hx - r, cz = hz - r;
            void Straight(Vector3 a, Vector3 c, bool includeStart)
            {
                float len = Vector3.Distance(a, c);
                int n = Mathf.Max(1, Mathf.RoundToInt(len / spacing));
                for (int i = includeStart ? 0 : 1; i <= n; i++)
                {
                    float t = i / (float)n;
                    pts.Add(Vector3.Lerp(a, c, t));
                }
            }
            void Arc(float ox, float oz, float a0, float a1, bool includeStart)
            {
                float len = Mathf.Abs(a1 - a0) * Mathf.Deg2Rad * r;
                int n = Mathf.Max(2, Mathf.RoundToInt(len / spacing));
                for (int i = includeStart ? 0 : 1; i <= n; i++)
                {
                    float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad;
                    pts.Add(new Vector3(ox + Mathf.Cos(a) * r, 0f, oz + Mathf.Sin(a) * r));
                }
            }
            // start at the left end of the front straight (z = -hz), running +X
            Straight(new Vector3(-cx, 0f, -hz), new Vector3(cx, 0f, -hz), true);
            Arc(cx, -cz, -90f, 0f, false);
            Straight(new Vector3(hx, 0f, -cz), new Vector3(hx, 0f, cz), false);
            Arc(cx, cz, 0f, 90f, false);
            Straight(new Vector3(cx, 0f, hz), new Vector3(-cx, 0f, hz), false);
            Arc(-cx, cz, 90f, 180f, false);
            Straight(new Vector3(-hx, 0f, cz), new Vector3(-hx, 0f, -cz), false);
            Arc(-cx, -cz, 180f, 270f, false);
            return pts;
        }

        private static void ToyTree(Builder b, MaterialLibrary m, Vector3 pos, float height, Material foliage)
        {
            Push(b, pos, Quaternion.identity);
            Cyl(b, m.WoodWalnut, 0f, height * 0.16f, 0f, 0.045f, 0.06f, height * 0.32f, 8);
            Lathe(b, foliage, new Vector3(0f, height * 0.28f, 0f), new[]
            {
                new Vector2(0.22f, 0f), new Vector2(0.16f, height * 0.26f), new Vector2(0.11f, height * 0.44f), new Vector2(0.005f, height * 0.72f)
            }, 12, 1f, true, false);
            Lathe(b, foliage, new Vector3(0f, height * 0.5f, 0f), new[]
            {
                new Vector2(0.16f, 0f), new Vector2(0.11f, height * 0.18f), new Vector2(0.005f, height * 0.42f)
            }, 12, 1f, true, false);
            Pop(b);
        }

        public static void TrainConsist(Builder b, MaterialLibrary m, float x, float z, float yawDeg, float scale)
        {
            // Locomotive + three carriages, built along local +X.
            PushScaled(b, new Vector3(x, 0f, z), Quaternion.Euler(0f, yawDeg, 0f), scale);
            // --- locomotive centered at local x = 0
            // chassis
            RBox(b, m.Iron, 0f, 0.22f, 0f, 0.92f, 0.07f, 0.3f, 0.02f, 1f, 1);
            RBox(b, m.ToyRed, 0.46f, 0.22f, 0f, 0.08f, 0.14f, 0.34f, 0.02f, 1f, 1);
            RBox(b, m.ToyMustard, 0.5f, 0.21f, 0f, 0.06f, 0.04f, 0.3f, 0.01f, 1f, 1);
            // boiler
            Push(b, new Vector3(0.14f, 0.42f, 0f), Quaternion.Euler(0f, 0f, 90f));
            Cyl(b, m.ToyRed, 0f, 0f, 0f, 0.16f, 0.16f, 0.52f, 16);
            Cyl(b, m.Iron, 0f, 0.28f, 0f, 0.165f, 0.165f, 0.05f, 16);
            Cyl(b, m.Gold, 0f, 0.31f, 0f, 0.085f, 0.085f, 0.025f, 14);
            Cyl(b, m.ToyRed, 0f, 0.2f, 0f, 0.162f, 0.162f, 0.025f, 16);
            Pop(b);
            // smokebox front, smokestack, dome, whistle
            Cyl(b, m.ToyMustard, 0.4f, 0.42f, 0f, 0.17f, 0.17f, 0.05f, 16);
            Lathe(b, m.Iron, new Vector3(0.36f, 0.55f, 0f), new[]
            {
                new Vector2(0.075f, 0f), new Vector2(0.06f, 0.06f), new Vector2(0.05f, 0.16f), new Vector2(0.085f, 0.2f), new Vector2(0.09f, 0.23f)
            }, 14, 1f, true, true);
            Torus(b, m.Gold, 0.36f, 0.66f, 0f, 0.075f, 0.018f, 14, 5);
            Sph(b, m.Gold, 0.06f, 0.6f, 0f, 0.075f, 12, 8);
            Cyl(b, m.Gold, 0.06f, 0.63f, 0f, 0.055f, 0.07f, 0.06f, 12);
            Cyl(b, m.Brass, -0.06f, 0.62f, 0.09f, 0.02f, 0.022f, 0.1f, 8);
            // cab
            RBox(b, m.ToyTeal, -0.27f, 0.48f, 0f, 0.32f, 0.42f, 0.36f, 0.03f, 1f, 1);
            RBox(b, m.ToyMustard, -0.27f, 0.72f, 0f, 0.4f, 0.06f, 0.42f, 0.025f, 1f, 1);
            RBox(b, m.WoodBeam, -0.27f, 0.48f, 0.185f, 0.18f, 0.2f, 0.02f, 0.015f, 1f, 1);
            Box(b, m.Mirror, -0.27f, 0.48f, 0.196f, 0.13f, 0.15f, 0.008f, 1f);
            Box(b, m.ToyCream, -0.27f, 0.48f, 0.2f, 0.02f, 0.17f, 0.008f, 1f);
            Box(b, m.ToyCream, -0.27f, 0.48f, 0.2f, 0.15f, 0.02f, 0.008f, 1f);
            foreach (float sz in new[] { -0.187f, 0.187f })
            {
                Box(b, m.ToyCream, -0.27f, 0.5f, sz, 0.2f, 0.17f, 0.01f, 1f);
                Box(b, m.Mirror, -0.27f, 0.5f, sz * 1.015f, 0.15f, 0.12f, 0.006f, 1f);
            }
            // bell and handrail
            Sph(b, m.Gold, -0.1f, 0.66f, 0.13f, 0.04f, 8, 6);
            Rod(b, m.Gold, new Vector3(-0.42f, 0.55f, 0.19f), new Vector3(0.0f, 0.55f, 0.19f), 0.012f, 0.012f, 6);
            // wheels with gold hubs and connecting rods
            foreach (float wx in new[] { -0.22f, 0.1f, 0.28f })
            foreach (float wz in new[] { -0.175f, 0.175f })
            {
                WheelZ(b, m.ToyMustard, new Vector3(wx, 0.13f, wz), 0.115f, 0.045f, 16);
                WheelZ(b, m.ToyRed, new Vector3(wx, 0.13f, wz * 1.08f), 0.065f, 0.05f, 12);
                WheelZ(b, m.Gold, new Vector3(wx, 0.13f, wz * 1.12f), 0.025f, 0.055f, 8);
            }
            foreach (float wz in new[] { -0.205f, 0.205f })
                Rod(b, m.Gold, new Vector3(-0.22f, 0.13f, wz), new Vector3(0.28f, 0.13f, wz), 0.012f, 0.012f, 6);
            // cowcatcher
            RBox(b, m.Iron, 0.54f, 0.1f, 0f, 0.14f, 0.09f, 0.28f, 0.02f, 1f, 1);

            // --- carriages at x = -0.78, -1.42, -2.06
            Material[] bodies = { m.ToyCobalt, m.ToyMustard, m.ToySage };
            Material[] roofs = { m.ToyCream, m.ToyRed, m.ToyCream };
            for (int c = 0; c < 3; c++)
            {
                float cx0 = -0.76f - c * 0.62f;
                RBox(b, m.Iron, cx0, 0.22f, 0f, 0.56f, 0.06f, 0.28f, 0.015f, 1f, 1);
                RBox(b, bodies[c], cx0, 0.39f, 0f, 0.5f, 0.3f, 0.32f, 0.03f, 1f, 1);
                RBox(b, roofs[c], cx0, 0.56f, 0f, 0.56f, 0.06f, 0.38f, 0.025f, 1f, 1);
                if (c == 2)
                {
                    // open wagon with toy blocks and a gift
                    Box(b, m.ToyCobalt, cx0 - 0.08f, 0.56f, 0.02f, 0.1f, 0.1f, 0.1f, 1f);
                    Box(b, m.ToyRed, cx0 + 0.06f, 0.55f, -0.04f, 0.09f, 0.09f, 0.09f, 1f);
                    Sph(b, m.ToyMustard, cx0 + 0.12f, 0.54f, 0.07f, 0.06f, 8, 6);
                }
                else
                {
                    foreach (float sz in new[] { -0.163f, 0.163f })
                    {
                        Box(b, m.ToyCream, cx0 - 0.12f, 0.42f, sz, 0.13f, 0.15f, 0.012f, 1f);
                        Box(b, m.Mirror, cx0 - 0.12f, 0.42f, sz * 1.05f, 0.095f, 0.11f, 0.01f, 1f);
                        Box(b, m.ToyCream, cx0 + 0.12f, 0.42f, sz, 0.13f, 0.15f, 0.012f, 1f);
                        Box(b, m.Mirror, cx0 + 0.12f, 0.42f, sz * 1.05f, 0.095f, 0.11f, 0.01f, 1f);
                    }
                    Box(b, m.ToyMustard, cx0, 0.37f, 0f, 0.5f, 0.04f, 0.33f, 1f);
                }
                foreach (float wx in new[] { -0.17f, 0.17f })
                foreach (float wz in new[] { -0.17f, 0.17f })
                {
                    WheelZ(b, m.ToyMustard, new Vector3(cx0 + wx, 0.11f, wz), 0.085f, 0.035f, 14);
                    WheelZ(b, m.ToyRed, new Vector3(cx0 + wx, 0.11f, wz * 1.08f), 0.045f, 0.04f, 10);
                }
                Rod(b, m.Gold, new Vector3(cx0 + 0.27f, 0.22f, 0f), new Vector3(cx0 + 0.34f, 0.22f, 0f), 0.02f, 0.02f, 6);
            }
            PopScaled(b);
        }

        // ------------------------------------------------------------------
        // Puppet theatre
        // ------------------------------------------------------------------

        public static void PuppetStage(Builder b, MaterialLibrary m, float x, float z)
        {
            Push(b, new Vector3(x, 0f, z), Quaternion.identity);
            // stage platform
            RBox(b, m.WoodPlywood, 0f, 0.45f, 0f, 6.0f, 0.9f, 3.0f, 0.05f, 1.1f, 1);
            // front skirt panels
            Box(b, m.ToyRed, 0f, 0.83f, 1.515f, 6.04f, 0.12f, 0.06f, 1f);
            Box(b, m.Gold, 0f, 0.77f, 1.52f, 6.04f, 0.035f, 0.06f, 1f);
            Box(b, m.ToyTeal, 0f, 0.12f, 1.515f, 6.04f, 0.24f, 0.06f, 1f);
            for (int i = 0; i < 5; i++)
            {
                float px = -2.2f + i * 1.1f;
                RBox(b, m.ToyCream, px, 0.42f, 1.525f, 0.82f, 0.42f, 0.045f, 0.025f, 1f, 1);
                Push(b, new Vector3(px, 0.42f, 1.56f), Quaternion.Euler(0f, 0f, 45f));
                Box(b, m.ToyMustard, 0f, 0f, 0f, 0.14f, 0.14f, 0.015f, 1f);
                Pop(b);
                Push(b, new Vector3(px, 0.42f, 1.57f), Quaternion.Euler(0f, 0f, 45f));
                Box(b, m.ToyRed, 0f, 0f, 0f, 0.07f, 0.07f, 0.012f, 1f);
                Pop(b);
            }
            // backdrop wall and painted scene
            RBox(b, m.WoodBeam, 0f, 2.12f, -1.38f, 5.5f, 2.5f, 0.12f, 0.03f, 1.1f, 1);
            Quad(b, m.PuppetBackdrop, new Vector3(0f, 2.13f, -1.30f), 4.7f, 2.08f, Vector3.forward);
            Box(b, m.Gold, 0f, 3.18f, -1.27f, 4.86f, 0.07f, 0.06f, 1f);
            Box(b, m.Gold, 0f, 1.09f, -1.27f, 4.86f, 0.07f, 0.06f, 1f);
            Box(b, m.Gold, -2.42f, 2.13f, -1.27f, 0.07f, 2.1f, 0.06f, 1f);
            Box(b, m.Gold, 2.42f, 2.13f, -1.27f, 0.07f, 2.1f, 0.06f, 1f);
            // side wings with little stars
            foreach (float sx in new[] { -1f, 1f })
            {
                RBox(b, m.ToyCream, sx * 2.66f, 2.15f, -1.15f, 0.42f, 2.1f, 0.08f, 0.02f, 1f, 1);
                for (int k = 0; k < 3; k++)
                {
                    Push(b, new Vector3(sx * 2.66f, 1.5f + k * 0.55f, -1.1f), Quaternion.Euler(0f, 0f, 45f));
                    Box(b, k % 2 == 0 ? m.ToyMustard : m.ToyRed, 0f, 0f, 0f, 0.11f, 0.11f, 0.015f, 1f);
                    Pop(b);
                }
            }
            // curtains: pleated velvet drapes at the sides
            foreach (float sx in new[] { -1f, 1f })
            {
                foreach (float dz in new[] { -0.1f, 0.04f, 0.18f })
                {
                    Cyl(b, m.VelvetRed, sx * (2.3f + (dz + 0.1f) * 0.18f), 2.15f, 0.95f + dz, 0.11f, 0.13f, 2.25f, 12);
                }
                RBox(b, m.Gold, sx * 2.32f, 1.48f, 1.0f, 0.42f, 0.07f, 0.48f, 0.02f, 1f, 1);
                Sph(b, m.Gold, sx * 2.46f, 1.34f, 1.18f, 0.07f, 8, 6);
                Cyl(b, m.Gold, sx * 2.46f, 1.22f, 1.18f, 0.055f, 0.02f, 0.2f, 8);
            }
            // scalloped top valance
            for (int i = 0; i < 9; i++)
            {
                float px = -2.4f + i * 0.6f;
                RBox(b, i % 2 == 0 ? m.VelvetRed : m.GinghamRed, px, 3.16f, 1.28f, 0.64f, 0.34f, 0.1f, 0.09f, 0.8f, 1);
                Box(b, m.Gold, px, 3.0f, 1.33f, 0.66f, 0.035f, 0.03f, 1f);
                Sph(b, m.Gold, px + 0.3f, 3.02f, 1.33f, 0.045f, 8, 6);
                Cyl(b, m.Gold, px + 0.3f, 2.9f, 1.33f, 0.035f, 0.015f, 0.16f, 8);
            }
            // proscenium pillars
            foreach (float sx in new[] { -1f, 1f })
            {
                RBox(b, m.ToyCream, sx * 2.95f, 2.1f, 1.35f, 0.32f, 2.4f, 0.32f, 0.04f, 1f, 1);
                RBox(b, m.ToyTeal, sx * 2.95f, 1.0f, 1.35f, 0.42f, 0.2f, 0.42f, 0.03f, 1f, 1);
                RBox(b, m.ToyTeal, sx * 2.95f, 3.24f, 1.35f, 0.42f, 0.18f, 0.42f, 0.03f, 1f, 1);
                Box(b, m.Gold, sx * 2.95f, 1.12f, 1.35f, 0.44f, 0.035f, 0.44f, 1f);
                foreach (float dx in new[] { -0.09f, 0f, 0.09f })
                    RBox(b, m.ToyTeal, sx * 2.95f + dx, 2.1f, 1.515f, 0.035f, 1.85f, 0.02f, 0.01f, 1f, 1);
            }
            // header and sign
            RBox(b, m.WoodBeam, 0f, 3.44f, 1.35f, 6.2f, 0.32f, 0.3f, 0.05f, 1.1f, 1);
            Box(b, m.Gold, 0f, 3.3f, 1.51f, 6.1f, 0.04f, 0.04f, 1f);
            RBox(b, m.WoodBeam, 0f, 3.9f, 1.32f, 3.55f, 0.82f, 0.12f, 0.04f, 1.1f, 1);
            RBox(b, m.ToyCream, 0f, 3.9f, 1.36f, 3.45f, 0.74f, 0.04f, 0.02f, 1f, 1);
            Quad(b, m.SignTheatre, new Vector3(0f, 3.9f, 1.395f), 3.2f, 0.8f, Vector3.forward);
            // marquee bulbs on the header
            for (int i = 0; i < 13; i++)
            {
                float px = -2.88f + i * 0.48f;
                Cyl(b, m.Brass, px, 3.44f, 1.52f, 0.05f, 0.05f, 0.03f, 10);
                Sph(b, m.WarmBulb, px, 3.44f, 1.56f, 0.045f, 8, 6);
            }
            // footlights
            for (int i = 0; i < 5; i++)
            {
                float px = -1.6f + i * 0.8f;
                Cyl(b, m.Brass, px, 0.93f, 1.36f, 0.055f, 0.075f, 0.06f, 10);
                Sph(b, m.WarmBulb, px, 1.0f, 1.36f, 0.05f, 8, 6);
            }
            // marionettes hanging in front of the backdrop
            Marionette(b, m, new Vector3(-1.15f, 2.62f, -0.25f), 1f, 0);
            Marionette(b, m, new Vector3(0.0f, 2.7f, -0.2f), 1.08f, 1);
            Marionette(b, m, new Vector3(1.15f, 2.62f, -0.25f), 1f, 2);
            Pop(b);
            b.AddColliderCentered(x, z, 6.0f, 3.0f, 0.9f, "puppet stage");
            foreach (float s in new[] { -1f, 1f })
                b.AddColliderCentered(x + s * 2.95f, z + 1.35f, 0.3f, 0.3f, 2.0f, "post", 0.9f);
        }

        private static void Marionette(Builder b, MaterialLibrary m, Vector3 top, float scale, int variant)
        {
            Push(b, top, Quaternion.Euler(0f, variant == 0 ? 12f : variant == 2 ? -14f : 0f, 0f));
            float s = scale;
            // control bar
            Box(b, m.WoodPlywood, 0f, 0.02f, 0f, 0.54f * s, 0.04f * s, 0.045f * s, 1f);
            Box(b, m.WoodPlywood, 0f, 0.035f, 0f, 0.045f * s, 0.035f * s, 0.42f * s, 1f);
            // strings
            Material stringMat = m.ToyCream;
            Vector3 head = new Vector3(0f, -0.38f * s, 0f);
            Vector3 handL = new Vector3(-0.21f * s, -0.74f * s, 0.03f * s);
            Vector3 handR = new Vector3(0.21f * s, -0.74f * s, 0.03f * s);
            Vector3 footL = new Vector3(-0.1f * s, -1.02f * s, 0.02f * s);
            Vector3 footR = new Vector3(0.1f * s, -1.02f * s, 0.02f * s);
            Rod(b, stringMat, new Vector3(-0.24f * s, 0.02f, 0f), handL, 0.006f * s, 0.006f * s, 4);
            Rod(b, stringMat, new Vector3(0.24f * s, 0.02f, 0f), handR, 0.006f * s, 0.006f * s, 4);
            Rod(b, stringMat, new Vector3(0f, 0.02f, 0f), head + new Vector3(0f, 0.1f * s, 0f), 0.006f * s, 0.006f * s, 4);
            Rod(b, stringMat, new Vector3(0f, 0.02f, -0.18f * s), footL, 0.005f * s, 0.005f * s, 4);
            Rod(b, stringMat, new Vector3(0f, 0.02f, 0.18f * s), footR, 0.005f * s, 0.005f * s, 4);

            Material coat, accent, hair;
            if (variant == 0) { coat = m.ToyRed; accent = m.ToyTeal; hair = m.BookOchre; }
            else if (variant == 1) { coat = m.ToyCobalt; accent = m.ToyRed; hair = m.ToyCream; }
            else { coat = m.ToyRose; accent = m.ToyCream; hair = m.BookBrown; }

            // head
            Sph(b, m.CeramicWhite, head.x, head.y, head.z, 0.11f * s, 14, 10);
            foreach (float sx in new[] { -1f, 1f })
            {
                Sph(b, m.BlackFabric, head.x + sx * 0.04f * s, head.y + 0.015f * s, head.z + 0.098f * s, 0.016f * s, 6, 5);
                Ell(b, m.ToyRose, head.x + sx * 0.066f * s, head.y - 0.025f * s, head.z + 0.085f * s, 0.022f * s, 0.015f * s, 0.012f * s, 6, 5);
            }
            Sph(b, m.ToyRed, head.x, head.y - 0.035f * s, head.z + 0.105f * s, 0.018f * s, 6, 5);
            if (variant == 0)
            {
                // jester hat with bells
                for (int i = 0; i < 3; i++)
                {
                    float a = i * MathX.Tau / 3f + Mathf.PI * 0.5f;
                    Vector3 dir = new Vector3(Mathf.Cos(a) * 0.14f, 0.2f, Mathf.Sin(a) * 0.14f) * s;
                    Vector3 bp = head + new Vector3(Mathf.Cos(a) * 0.045f, 0.075f, Mathf.Sin(a) * 0.045f) * s;
                    Rod(b, i == 0 ? m.ToyTeal : m.ToyMustard, bp, bp + dir, 0.055f * s, 0.008f * s, 8);
                    Sph(b, m.Gold, bp.x + dir.x, bp.y + dir.y, bp.z + dir.z, 0.03f * s, 6, 5);
                }
            }
            else if (variant == 1)
            {
                Cyl(b, m.ToyRed, head.x, head.y + 0.19f * s, head.z, 0.105f * s, 0.11f * s, 0.24f * s, 12);
                Cyl(b, m.ToyRed, head.x, head.y + 0.075f * s, head.z, 0.14f * s, 0.14f * s, 0.03f * s, 12);
                Cyl(b, m.Gold, head.x, head.y + 0.11f * s, head.z, 0.112f * s, 0.112f * s, 0.03f * s, 12);
            }
            else
            {
                Ell(b, hair, head.x, head.y + 0.04f * s, head.z - 0.02f * s, 0.12f * s, 0.105f * s, 0.115f * s, 12, 8);
                Sph(b, hair, head.x, head.y + 0.13f * s, head.z - 0.08f * s, 0.06f * s, 8, 6);
                Ell(b, hair, head.x, head.y + 0.04f * s, head.z + 0.085f * s, 0.1f * s, 0.045f * s, 0.045f * s, 8, 6);
            }
            // collar / ruff
            Torus(b, accent, head.x, head.y - 0.12f * s, head.z, 0.085f * s, 0.028f * s, 14, 5);
            // body
            Lathe(b, coat, new Vector3(0f, -0.86f * s, 0f), new[]
            {
                new Vector2(0.135f * s, 0f), new Vector2(0.12f * s, 0.06f * s), new Vector2(0.085f * s, 0.24f * s), new Vector2(0.075f * s, 0.34f * s)
            }, 12, 1f, true, true);
            if (variant == 1)
            {
                for (int i = 0; i < 3; i++) Sph(b, m.Gold, 0f, (-0.62f + i * 0.08f) * s, 0.085f * s, 0.018f * s, 6, 5);
            }
            else if (variant == 2)
            {
                // tutu
                Push(b, new Vector3(0f, -0.66f * s, 0f), Quaternion.identity);
                Torus(b, m.ToyCream, 0f, 0f, 0f, 0.16f * s, 0.035f * s, 18, 5);
                Pop(b);
            }
            // arms and legs
            foreach (float sx in new[] { -1f, 1f })
            {
                Vector3 shoulder = new Vector3(sx * 0.085f * s, -0.54f * s, 0f);
                Vector3 hand = new Vector3(sx * 0.21f * s, -0.74f * s, 0.03f * s);
                Rod(b, coat, shoulder, Vector3.Lerp(shoulder, hand, 0.55f), 0.035f * s, 0.03f * s, 6);
                Rod(b, m.CeramicWhite, Vector3.Lerp(shoulder, hand, 0.55f), hand, 0.028f * s, 0.025f * s, 6);
                Sph(b, m.CeramicWhite, hand.x, hand.y, hand.z, 0.035f * s, 8, 6);
                Vector3 hip = new Vector3(sx * 0.05f * s, -0.86f * s, 0f);
                Vector3 foot = new Vector3(sx * 0.1f * s, -1.0f * s, 0.02f * s);
                Rod(b, variant == 1 ? m.ToyCream : m.BookBrown, hip, foot, 0.035f * s, 0.03f * s, 6);
                Ell(b, m.ToyRed, foot.x, foot.y - 0.02f * s, foot.z + 0.03f * s, 0.04f * s, 0.03f * s, 0.065f * s, 8, 6);
            }
            Pop(b);
        }

        public static void TheatreBench(Builder b, MaterialLibrary m, float x, float z, float yawDeg, Material cushion)
        {
            Push(b, new Vector3(x, 0f, z), Quaternion.Euler(0f, yawDeg, 0f));
            // seat cushion and frame
            RBox(b, cushion, 0f, 0.46f, 0.02f, 1.3f, 0.14f, 0.46f, 0.05f, 1f, 2);
            RBox(b, m.WoodPlywood, 0f, 0.37f, 0.02f, 1.38f, 0.06f, 0.52f, 0.02f, 1.1f, 1);
            // backrest with buttons
            RBox(b, cushion, 0f, 0.82f, -0.22f, 1.3f, 0.52f, 0.12f, 0.05f, 1f, 2);
            RBox(b, m.WoodPlywood, 0f, 1.09f, -0.22f, 1.4f, 0.07f, 0.16f, 0.025f, 1.1f, 1);
            foreach (float bx in new[] { -0.38f, 0f, 0.38f })
                Sph(b, m.Gold, bx, 0.82f, -0.155f, 0.03f, 8, 6);
            // armrests
            foreach (float sx in new[] { -1f, 1f })
            {
                RBox(b, m.ToyTeal, sx * 0.68f, 0.62f, -0.02f, 0.1f, 0.05f, 0.5f, 0.02f, 1f, 1);
                RBox(b, m.ToyTeal, sx * 0.68f, 0.44f, 0.12f, 0.09f, 0.36f, 0.09f, 0.02f, 1f, 1);
                RBox(b, m.ToyTeal, sx * 0.68f, 0.24f, -0.16f, 0.09f, 0.46f, 0.09f, 0.02f, 1f, 1);
                Sph(b, m.Brass, sx * 0.68f, 0.66f, 0.21f, 0.055f, 8, 6);
            }
            Pop(b);
            AddRotatedCollider(b, x, z, 1.4f, 0.55f, 1.0f, yawDeg, "bench");
        }

        // ------------------------------------------------------------------
        // Hero props
        // ------------------------------------------------------------------

        public static void Nutcracker(Builder b, MaterialLibrary m, float x, float z, float yawDeg)
        {
            Push(b, new Vector3(x, 0f, z), Quaternion.Euler(0f, yawDeg, 0f));
            // pedestal
            Cyl(b, m.WoodWalnut, 0f, 0.07f, 0f, 0.44f, 0.5f, 0.14f, 20);
            Torus(b, m.Gold, 0f, 0.14f, 0f, 0.44f, 0.03f, 22, 6);
            // boots
            foreach (float sx in new[] { -1f, 1f })
            {
                RBox(b, m.BlackFabric, sx * 0.11f, 0.26f, 0.03f, 0.15f, 0.26f, 0.24f, 0.04f, 1f, 1);
                RBox(b, m.BlackFabric, sx * 0.11f, 0.17f, 0.12f, 0.16f, 0.1f, 0.16f, 0.035f, 1f, 1);
                Cyl(b, m.ToyCream, sx * 0.11f, 0.55f, 0f, 0.085f, 0.095f, 0.34f, 12);
                Cyl(b, m.ToyRed, sx * 0.11f, 0.73f, 0f, 0.09f, 0.09f, 0.03f, 12);
            }
            // jacket and belt
            RBox(b, m.ToyRed, 0f, 0.9f, 0f, 0.44f, 0.4f, 0.3f, 0.05f, 1f, 1);
            RBox(b, m.BlackFabric, 0f, 0.79f, 0f, 0.46f, 0.075f, 0.32f, 0.02f, 1f, 1);
            RBox(b, m.Gold, 0f, 0.79f, 0.165f, 0.13f, 0.095f, 0.025f, 0.02f, 1f, 1);
            for (int i = 0; i < 4; i++)
                Sph(b, m.Gold, 0f, 0.87f + i * 0.06f, 0.158f, 0.028f, 8, 6);
            // gold braid trim
            Box(b, m.Gold, 0f, 1.06f, 0f, 0.46f, 0.04f, 0.32f, 1f);
            foreach (float sx in new[] { -1f, 1f })
                Box(b, m.Gold, sx * 0.17f, 0.93f, 0.155f, 0.035f, 0.3f, 0.02f, 1f);
            // arms, cuffs, hands
            foreach (float sx in new[] { -1f, 1f })
            {
                Rod(b, m.ToyRed, new Vector3(sx * 0.25f, 1.04f, 0f), new Vector3(sx * 0.31f, 0.72f, 0.06f), 0.075f, 0.065f, 10);
                Cyl(b, m.Gold, sx * 0.31f, 0.73f, 0.06f, 0.075f, 0.075f, 0.045f, 10);
                Sph(b, m.ToyCream, sx * 0.32f, 0.65f, 0.08f, 0.085f, 12, 8);
                RBox(b, m.Gold, sx * 0.24f, 1.09f, 0f, 0.2f, 0.07f, 0.22f, 0.03f, 1f, 1);
                Cyl(b, m.Gold, sx * 0.3f, 1.13f, 0f, 0.02f, 0.02f, 0.05f, 6);
            }
            // head
            Sph(b, m.ToyCream, 0f, 1.25f, 0f, 0.2f, 16, 11);
            foreach (float sx in new[] { -1f, 1f })
            {
                Sph(b, m.BlackFabric, sx * 0.075f, 1.29f, 0.175f, 0.028f, 8, 6);
                Sph(b, m.ToyCream, sx * 0.075f - 0.008f, 1.3f, 0.198f, 0.01f, 6, 5);
                Ell(b, m.ToyRose, sx * 0.12f, 1.22f, 0.16f, 0.04f, 0.03f, 0.025f, 8, 5);
                // mustache
                Push(b, new Vector3(sx * 0.075f, 1.19f, 0.19f), Quaternion.Euler(0f, 0f, sx * 16f));
                Ell(b, m.ToyCream, 0f, 0f, 0f, 0.09f, 0.038f, 0.04f, 10, 6);
                Pop(b);
            }
            Sph(b, m.ToyRose, 0f, 1.24f, 0.205f, 0.045f, 10, 7);
            // beard
            Ell(b, m.ToyCream, 0f, 1.05f, 0.12f, 0.17f, 0.18f, 0.13f, 14, 9);
            Ell(b, m.ToyCream, -0.11f, 1.0f, 0.14f, 0.09f, 0.12f, 0.09f, 10, 7);
            Ell(b, m.ToyCream, 0.11f, 1.0f, 0.14f, 0.09f, 0.12f, 0.09f, 10, 7);
            // teeth
            RBox(b, m.CeramicWhite, 0f, 1.13f, 0.185f, 0.1f, 0.035f, 0.025f, 0.01f, 1f, 1);
            // tall hat
            Cyl(b, m.ToyCobalt, 0f, 1.56f, 0f, 0.2f, 0.19f, 0.34f, 18);
            Cyl(b, m.ToyCobalt, 0f, 1.39f, 0f, 0.235f, 0.235f, 0.045f, 18);
            Cyl(b, m.Gold, 0f, 1.44f, 0f, 0.205f, 0.205f, 0.055f, 18);
            Push(b, new Vector3(0f, 1.56f, 0.19f), Quaternion.Euler(0f, 0f, 45f));
            Box(b, m.Gold, 0f, 0f, 0f, 0.1f, 0.1f, 0.025f, 1f);
            Pop(b);
            Cyl(b, m.Gold, 0f, 1.74f, 0f, 0.03f, 0.05f, 0.05f, 10);
            Sph(b, m.Gold, 0f, 1.79f, 0f, 0.055f, 10, 7);
            // staff
            Rod(b, m.WoodWalnut, new Vector3(0.34f, 0.14f, 0.14f), new Vector3(0.34f, 1.55f, 0.14f), 0.028f, 0.024f, 8);
            Sph(b, m.Gold, 0.34f, 1.6f, 0.14f, 0.075f, 10, 7);
            Torus(b, m.Gold, 0.34f, 1.5f, 0.14f, 0.05f, 0.018f, 12, 5);
            Pop(b);
            AddRotatedCollider(b, x, z, 0.62f, 0.62f, 1.8f, yawDeg, "nutcracker");
        }

        public static void Carousel(Builder b, MaterialLibrary m, float x, float z)
        {
            Push(b, new Vector3(x, 0f, z), Quaternion.identity);
            // plinth and platform
            Cyl(b, m.WoodWalnut, 0f, 0.06f, 0f, 1.0f, 1.04f, 0.12f, 24);
            Cyl(b, m.ToyCream, 0f, 0.16f, 0f, 0.86f, 0.92f, 0.1f, 24);
            Cyl(b, m.ToyRed, 0f, 0.215f, 0f, 0.88f, 0.88f, 0.035f, 24);
            Torus(b, m.Gold, 0f, 0.235f, 0f, 0.88f, 0.025f, 24, 5);
            // centre pole
            Cyl(b, m.Gold, 0f, 0.96f, 0f, 0.06f, 0.075f, 1.46f, 14);
            foreach (float py in new[] { 0.62f, 1.02f, 1.42f })
                Torus(b, m.ToyRed, 0f, py, 0f, 0.075f, 0.022f, 14, 5);
            // striped tent canopy
            int wedges = 14;
            float rimY = 1.62f, rimR = 0.99f, midY = 1.88f, midR = 0.62f, apexY = 2.18f;
            for (int i = 0; i < wedges; i++)
            {
                float a0 = i / (float)wedges * MathX.Tau;
                float a1 = (i + 1) / (float)wedges * MathX.Tau;
                Material mat = i % 2 == 0 ? m.ToyRed : m.ToyCream;
                Vector3 r0 = new Vector3(Mathf.Cos(a0) * rimR, rimY, Mathf.Sin(a0) * rimR);
                Vector3 r1 = new Vector3(Mathf.Cos(a1) * rimR, rimY, Mathf.Sin(a1) * rimR);
                Vector3 m0 = new Vector3(Mathf.Cos(a0) * midR, midY, Mathf.Sin(a0) * midR);
                Vector3 m1 = new Vector3(Mathf.Cos(a1) * midR, midY, Mathf.Sin(a1) * midR);
                Vector3 apex = new Vector3(0f, apexY, 0f);
                Vector3 nOut = new Vector3(Mathf.Cos((a0 + a1) * 0.5f), 0.65f, Mathf.Sin((a0 + a1) * 0.5f));
                Tri(b, mat, r0, r1, m1, nOut, true);
                Tri(b, mat, r0, m1, m0, nOut, true);
                Tri(b, mat, m0, m1, apex, nOut, true);
            }
            Cyl(b, m.ToyCream, 0f, rimY - 0.015f, 0f, rimR - 0.02f, rimR - 0.02f, 0.035f, 24);
            Torus(b, m.Gold, 0f, rimY, 0f, rimR, 0.035f, 24, 5);
            // scalloped valance and rim bulbs
            for (int i = 0; i < wedges; i++)
            {
                float a = (i + 0.5f) / wedges * MathX.Tau;
                float px = Mathf.Cos(a) * (rimR - 0.015f);
                float pz = Mathf.Sin(a) * (rimR - 0.015f);
                Push(b, new Vector3(px, rimY - 0.085f, pz), Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f));
                RBox(b, i % 2 == 0 ? m.ToyCream : m.ToyRed, 0f, 0f, 0f, 0.3f, 0.15f, 0.045f, 0.06f, 1f, 1);
                Box(b, m.Gold, 0f, -0.07f, 0.026f, 0.26f, 0.02f, 0.02f, 1f);
                Pop(b);
                float ba = i / (float)wedges * MathX.Tau;
                Sph(b, m.WarmBulb, Mathf.Cos(ba) * (rimR + 0.01f), rimY + 0.055f, Mathf.Sin(ba) * (rimR + 0.01f), 0.045f, 7, 5);
            }
            // apex finial and flag
            Sph(b, m.Gold, 0f, apexY + 0.03f, 0f, 0.085f, 10, 7);
            Cyl(b, m.Gold, 0f, apexY + 0.24f, 0f, 0.012f, 0.016f, 0.42f, 8);
            Tri(b, m.ToyMustard, new Vector3(0f, apexY + 0.44f, 0f), new Vector3(0.3f, apexY + 0.36f, 0f), new Vector3(0f, apexY + 0.28f, 0f), Vector3.forward, true);
            Pop(b);
            b.AddColliderCentered(x, z, 1.9f, 1.9f, 2.2f, "carousel");

            // slowly turning ring of four painted horses
            GameObject ring = new GameObject("Carousel Horse Ring");
            ring.layer = GameConfig.WorldLayer;
            ring.transform.SetParent(b.Root, false);
            ring.transform.position = new Vector3(x, 0f, z);
            MeshBuilder hb = new MeshBuilder();
            Color cream = MathX.Hex("#F6EAD0");
            Color chestnut = MathX.Hex("#C98E58");
            Color grey = MathX.Hex("#D7D4CE");
            Color red = MathX.Hex("#C63F32");
            Color teal = MathX.Hex("#2F8B86");
            Color mustard = MathX.Hex("#E0A63A");
            Color plum = MathX.Hex("#8B5A8E");
            Color gold = MathX.Hex("#E2B65A");
            Color mane = MathX.Hex("#7A4A2A");
            Color hoof = MathX.Hex("#4A3226");
            Color black = MathX.Hex("#221A16");
            Color[] bodies = { cream, chestnut, grey, cream };
            Color[] saddles = { red, teal, mustard, plum };
            for (int i = 0; i < 4; i++)
            {
                float a = i / 4f * MathX.Tau;
                Vector3 pos = new Vector3(Mathf.Cos(a) * 0.64f, 0f, Mathf.Sin(a) * 0.64f);
                Vector3 tangent = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                hb.Push(pos, Quaternion.LookRotation(tangent), Vector3.one);
                // brass pole
                hb.Cylinder(new Vector3(0f, 0.93f, 0f), 0.03f, 0.034f, 1.4f, 8, 1f, gold);
                Color body = bodies[i];
                Color saddle = saddles[i];
                // body, neck, head
                hb.Ellipsoid(new Vector3(0f, 0.92f, 0f), new Vector3(0.15f, 0.18f, 0.33f), 12, 8, body);
                hb.CylinderBetween(new Vector3(0f, 1.0f, 0.23f), new Vector3(0f, 1.27f, 0.4f), 0.085f, 0.065f, 8, 1f, body);
                hb.Ellipsoid(new Vector3(0f, 1.32f, 0.46f), new Vector3(0.085f, 0.095f, 0.16f), 10, 7, body);
                // ears
                hb.CylinderBetween(new Vector3(-0.045f, 1.39f, 0.38f), new Vector3(-0.05f, 1.48f, 0.37f), 0.03f, 0.006f, 6, 1f, body);
                hb.CylinderBetween(new Vector3(0.045f, 1.39f, 0.38f), new Vector3(0.05f, 1.48f, 0.37f), 0.03f, 0.006f, 6, 1f, body);
                // eyes and nostrils
                hb.Sphere(new Vector3(-0.073f, 1.35f, 0.53f), 0.016f, 6, 4, black);
                hb.Sphere(new Vector3(0.073f, 1.35f, 0.53f), 0.016f, 6, 4, black);
                // mane and tail
                hb.Ellipsoid(new Vector3(0f, 1.2f, 0.26f), new Vector3(0.055f, 0.14f, 0.1f), 8, 6, mane);
                hb.Ellipsoid(new Vector3(0f, 0.94f, -0.37f), new Vector3(0.06f, 0.16f, 0.1f), 8, 6, mane);
                // legs and hooves
                foreach (float sz in new[] { -0.22f, 0.21f })
                foreach (float sx in new[] { -0.09f, 0.09f })
                {
                    hb.CylinderBetween(new Vector3(sx, 0.84f, sz), new Vector3(sx * 1.05f, 0.62f, sz + (sz > 0f ? 0.03f : -0.02f)), 0.042f, 0.032f, 6, 1f, body);
                    hb.Sphere(new Vector3(sx * 1.05f, 0.6f, sz + (sz > 0f ? 0.03f : -0.02f)), 0.036f, 6, 4, hoof);
                }
                // saddle blanket and saddle
                hb.RoundedBox(new Vector3(0f, 1.05f, 0f), new Vector3(0.27f, 0.035f, 0.36f), 0.015f, 1f, gold, 1);
                hb.RoundedBox(new Vector3(0f, 1.08f, 0f), new Vector3(0.24f, 0.055f, 0.29f), 0.02f, 1f, saddle, 1);
                hb.Pop();
            }
            GameObject horses = new GameObject("Carousel Horses");
            horses.layer = GameConfig.WorldLayer;
            horses.transform.SetParent(ring.transform, false);
            horses.AddComponent<MeshFilter>().sharedMesh = hb.Build("carousel horses");
            MeshRenderer horseRenderer = horses.AddComponent<MeshRenderer>();
            horseRenderer.sharedMaterial = b.Materials.VertexColored;
            horseRenderer.shadowCastingMode = ShadowCastingMode.On;
            horses.AddComponent<CarouselAnim>();
        }

        public static void CuckooClock(Builder b, MaterialLibrary m, float x, float y, float z, float yawDeg)
        {
            Push(b, new Vector3(x, y, z), Quaternion.Euler(0f, yawDeg, 0f));
            // body board
            RBox(b, m.WoodBeam, 0f, 0f, 0f, 1.0f, 1.12f, 0.12f, 0.04f, 1.1f, 1);
            RBox(b, m.WoodPlywood, 0f, 0.06f, 0.07f, 0.86f, 0.86f, 0.06f, 0.025f, 1.1f, 1);
            // roof
            foreach (float sx in new[] { -1f, 1f })
            {
                Push(b, new Vector3(sx * 0.27f, 0.64f, 0f), Quaternion.Euler(0f, 0f, sx * -34f));
                RBox(b, m.WoodBeam, 0f, 0f, 0f, 0.66f, 0.09f, 0.24f, 0.03f, 1.1f, 1);
                Pop(b);
                // carved leaves
                Ell(b, m.WoodPlywood, sx * 0.38f, 0.78f, 0.06f, 0.11f, 0.05f, 0.04f, 8, 5);
            }
            Sph(b, m.WoodPlywood, 0f, 0.86f, 0.06f, 0.09f, 8, 6);
            // clock face
            Push(b, new Vector3(0f, 0.02f, 0.1f), Quaternion.Euler(90f, 0f, 0f));
            Cyl(b, m.CeramicWhite, 0f, 0f, 0f, 0.27f, 0.27f, 0.035f, 24);
            Pop(b);
            Push(b, new Vector3(0f, 0.02f, 0.12f), Quaternion.Euler(90f, 0f, 0f));
            Torus(b, m.Gold, 0f, 0f, 0f, 0.27f, 0.035f, 26, 6);
            Pop(b);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * 360f;
                Push(b, new Vector3(0f, 0.02f, 0.13f), Quaternion.Euler(0f, 0f, -a));
                Box(b, m.BlackFabric, 0f, 0.21f, 0f, i % 3 == 0 ? 0.035f : 0.022f, i % 3 == 0 ? 0.07f : 0.045f, 0.012f, 1f);
                Pop(b);
            }
            // hands
            Push(b, new Vector3(0f, 0.02f, 0.14f), Quaternion.Euler(0f, 0f, 55f));
            Box(b, m.BlackFabric, 0f, 0.08f, 0f, 0.028f, 0.18f, 0.012f, 1f);
            Pop(b);
            Push(b, new Vector3(0f, 0.02f, 0.15f), Quaternion.Euler(0f, 0f, -30f));
            Box(b, m.BlackFabric, 0f, 0.1f, 0f, 0.022f, 0.22f, 0.012f, 1f);
            Pop(b);
            Sph(b, m.Gold, 0f, 0.02f, 0.16f, 0.035f, 8, 6);
            // cuckoo door with a little bird
            RBox(b, m.ToyRed, 0f, 0.43f, 0.085f, 0.2f, 0.18f, 0.035f, 0.035f, 1f, 1);
            Sph(b, m.CeramicWhite, 0f, 0.43f, 0.125f, 0.06f, 10, 7);
            Push(b, new Vector3(0f, 0.43f, 0.17f), Quaternion.Euler(90f, 0f, 0f));
            Cyl(b, m.ToyOrange, 0f, 0f, 0f, 0.008f, 0.03f, 0.07f, 8);
            Pop(b);
            Sph(b, m.BlackFabric, -0.025f, 0.45f, 0.175f, 0.012f, 6, 5);
            Sph(b, m.BlackFabric, 0.025f, 0.45f, 0.175f, 0.012f, 6, 5);
            Ell(b, m.CeramicWhite, 0.055f, 0.42f, 0.14f, 0.04f, 0.055f, 0.025f, 8, 5);
            // chains and weights
            foreach (float sx in new[] { -0.2f, 0.2f })
            {
                Rod(b, m.Brass, new Vector3(sx, -0.3f, 0.08f), new Vector3(sx, -0.86f, 0.08f), 0.014f, 0.014f, 6);
                Lathe(b, m.WoodPlywood, new Vector3(sx, -1.06f, 0.08f), new[]
                {
                    new Vector2(0.045f, 0f), new Vector2(0.07f, 0.06f), new Vector2(0.055f, 0.14f), new Vector2(0.02f, 0.2f)
                }, 12, 1f, true, true);
                Sph(b, m.Brass, sx, -0.84f, 0.08f, 0.03f, 8, 6);
            }
            // pendulum
            Push(b, new Vector3(0f, -0.42f, 0.1f), Quaternion.Euler(0f, 0f, -14f));
            Rod(b, m.Brass, new Vector3(0f, 0f, 0f), new Vector3(0f, -0.42f, 0f), 0.012f, 0.012f, 6);
            Push(b, new Vector3(0f, -0.5f, 0f), Quaternion.Euler(90f, 0f, 0f));
            Cyl(b, m.Gold, 0f, 0f, 0f, 0.1f, 0.1f, 0.025f, 18);
            Torus(b, m.ToyRed, 0f, 0.015f, 0f, 0.065f, 0.014f, 14, 5);
            Pop(b);
            Pop(b);
            Pop(b);
        }

        public static void HangingBiplane(Builder b, MaterialLibrary m, float x, float y, float z, float yawDeg, float rollDeg)
        {
            // wire to the ceiling beam
            Rod(b, m.Brass, new Vector3(x, y + 0.26f, z), new Vector3(x, 4.3f, z), 0.008f, 0.008f, 5, false);
            Push(b, new Vector3(x, y, z), Quaternion.Euler(0f, yawDeg, rollDeg));
            // fuselage
            RBox(b, m.ToyRed, 0f, 0f, 0f, 0.16f, 0.18f, 0.72f, 0.07f, 1f, 2);
            Cyl(b, m.ToyCream, 0f, 0f, 0.38f, 0.095f, 0.095f, 0.08f, 12);
            Push(b, new Vector3(0f, 0f, 0.44f), Quaternion.Euler(0f, 0f, 24f));
            RBox(b, m.WoodPlywood, 0f, 0f, 0f, 0.64f, 0.065f, 0.025f, 0.02f, 1f, 1);
            Pop(b);
            Sph(b, m.Gold, 0f, 0f, 0.45f, 0.045f, 8, 6);
            // wings
            RBox(b, m.ToyCream, 0f, 0.16f, 0.06f, 1.02f, 0.035f, 0.25f, 0.03f, 1f, 1);
            RBox(b, m.ToyMustard, 0f, -0.06f, 0.06f, 0.86f, 0.03f, 0.21f, 0.025f, 1f, 1);
            foreach (float sx in new[] { -0.32f, 0.32f })
            {
                Rod(b, m.WoodPlywood, new Vector3(sx, -0.05f, 0.04f), new Vector3(sx, 0.15f, 0.04f), 0.014f, 0.014f, 6);
                Rod(b, m.WoodPlywood, new Vector3(sx, -0.05f, 0.13f), new Vector3(sx, 0.15f, 0.13f), 0.014f, 0.014f, 6);
            }
            // tail
            RBox(b, m.ToyCream, 0f, 0.02f, -0.35f, 0.44f, 0.03f, 0.17f, 0.02f, 1f, 1);
            RBox(b, m.ToyRed, 0f, 0.15f, -0.35f, 0.035f, 0.25f, 0.19f, 0.02f, 1f, 1);
            // cockpit + pilot
            Cyl(b, m.ToyCobalt, 0f, 0.1f, 0.02f, 0.085f, 0.085f, 0.035f, 12);
            Sph(b, m.ToyCream, 0f, 0.16f, -0.02f, 0.07f, 10, 7);
            foreach (float sx in new[] { -0.028f, 0.028f })
            {
                Push(b, new Vector3(sx, 0.185f, 0.045f), Quaternion.Euler(90f, 0f, 0f));
                Torus(b, m.Brass, 0f, 0f, 0f, 0.02f, 0.008f, 10, 5);
                Pop(b);
            }
            RBox(b, m.ToyRed, 0.08f, 0.18f, -0.14f, 0.05f, 0.02f, 0.26f, 0.01f, 1f, 1);
            // landing gear
            foreach (float sx in new[] { -0.13f, 0.13f })
            {
                Rod(b, m.WoodPlywood, new Vector3(sx * 0.5f, -0.08f, 0.08f), new Vector3(sx, -0.19f, 0.08f), 0.012f, 0.012f, 5);
                WheelZ(b, m.ToyRed, new Vector3(sx, -0.21f, 0.08f), 0.065f, 0.035f, 12);
                WheelZ(b, m.Gold, new Vector3(sx, -0.21f, 0.08f), 0.025f, 0.04f, 8);
            }
            Pop(b);
        }

        public static void Kite(Builder b, MaterialLibrary m, float x, float y, float z, float yawDeg, int variant)
        {
            Rod(b, m.Brass, new Vector3(x, y + 0.55f, z), new Vector3(x, 4.3f, z), 0.008f, 0.008f, 5, false);
            Push(b, new Vector3(x, y, z), Quaternion.Euler(0f, yawDeg, 0f));
            Material a = variant % 2 == 0 ? m.ToyRed : m.ToyTeal;
            Material c = variant % 2 == 0 ? m.ToyMustard : m.ToyRose;
            Material d = m.ToyCream;
            Vector3 top = new Vector3(0f, 0.55f, 0f), right = new Vector3(0.38f, 0f, 0f), bottom = new Vector3(0f, -0.62f, 0f), left = new Vector3(-0.38f, 0f, 0f), center = Vector3.zero;
            Tri(b, a, top, right, center, Vector3.forward, true);
            Tri(b, d, right, bottom, center, Vector3.forward, true);
            Tri(b, c, bottom, left, center, Vector3.forward, true);
            Tri(b, a, left, top, center, Vector3.forward, true);
            // spars
            BoxRot(b, m.WoodPlywood, 0f, 0f, 0.012f, 0.02f, 1.22f, 0.018f, Quaternion.identity, 1f);
            BoxRot(b, m.WoodPlywood, 0f, 0f, 0.012f, 0.8f, 0.02f, 0.018f, Quaternion.identity, 1f);
            // ribbon tail
            Vector3 prev = bottom;
            for (int i = 1; i <= 6; i++)
            {
                float t = i / 6f;
                Vector3 p = bottom + new Vector3(Mathf.Sin(t * 4.2f + variant) * 0.16f, -t * 0.95f, 0f);
                Rod(b, m.ToyCream, prev, p, 0.012f, 0.012f, 5);
                if (i % 2 == 0)
                {
                    Vector3 side = new Vector3(0.1f, 0f, 0f);
                    Tri(b, i % 4 == 0 ? m.ToyTeal : m.ToyMustard, p - side, p + side, p + new Vector3(0f, -0.14f, 0f), Vector3.forward, true);
                }
                prev = p;
            }
            Pop(b);
        }

        public static void PendantLamp(Builder b, MaterialLibrary m, float x, float z, Material shade)
        {
            // ceiling rose, rod, enamel shade and glowing bulb
            Cyl(b, m.Brass, x, 4.53f, z, 0.1f, 0.12f, 0.05f, 14);
            Rod(b, m.Brass, new Vector3(x, 4.5f, z), new Vector3(x, 3.34f, z), 0.014f, 0.014f, 6);
            Lathe(b, shade, new Vector3(x, 3.06f, z), new[]
            {
                new Vector2(0.36f, 0f), new Vector2(0.33f, 0.05f), new Vector2(0.25f, 0.14f),
                new Vector2(0.15f, 0.23f), new Vector2(0.11f, 0.28f)
            }, 20, 1f, true, true);
            Torus(b, m.Gold, x, 3.06f, z, 0.36f, 0.022f, 22, 6);
            Cyl(b, m.Brass, x, 3.37f, z, 0.07f, 0.1f, 0.07f, 14);
            Sph(b, m.WarmBulb, x, 3.02f, z, 0.06f, 8, 6);
        }

        public static void PaperLantern(Builder b, MaterialLibrary m, float x, float y, float z, float radius)
        {
            float top = y + radius * 1.1f;
            Rod(b, m.Brass, new Vector3(x, top, z), new Vector3(x, 4.3f, z), 0.008f, 0.008f, 5, false);
            Ell(b, m.LanternPaper, x, y, z, radius * 0.86f, radius * 1.02f, radius * 0.86f, 18, 12);
            foreach (float fy in new[] { -0.5f, 0f, 0.5f })
            {
                float rr = radius * 0.86f * Mathf.Sqrt(Mathf.Max(0.05f, 1f - fy * fy));
                Torus(b, m.Gold, x, y + fy * radius, z, rr, 0.012f, 20, 5);
            }
            Cyl(b, m.WoodBeam, x, y + radius * 1.08f, z, radius * 0.34f, radius * 0.34f, radius * 0.16f, 12);
            Cyl(b, m.WoodBeam, x, y - radius * 1.08f, z, radius * 0.34f, radius * 0.34f, radius * 0.16f, 12);
            Cyl(b, m.ToyRed, x, y - radius * 1.35f, z, 0.03f, 0.045f, 0.16f, 8);
            for (int i = 0; i < 4; i++)
            {
                float a = i / 4f * MathX.Tau;
                Rod(b, m.ToyMustard, new Vector3(x + Mathf.Cos(a) * 0.025f, y - radius * 1.42f, z + Mathf.Sin(a) * 0.025f),
                    new Vector3(x + Mathf.Cos(a) * 0.045f, y - radius * 1.78f, z + Mathf.Sin(a) * 0.045f), 0.012f, 0.006f, 5);
            }
        }

        public static void FairyLights(Builder b, MaterialLibrary m, Vector3 a, Vector3 c, float sag, float spacing = 0.62f)
        {
            float length = Vector3.Distance(a, c);
            int count = Mathf.Max(4, Mathf.RoundToInt(length / spacing));
            Vector3 prev = a;
            for (int i = 1; i <= count; i++)
            {
                float t = i / (float)count;
                Vector3 p = MathX.Bezier(a, (a + c) * 0.5f + Vector3.down * sag, c, t);
                Rod(b, m.WoodBeam, prev, p, 0.012f, 0.012f, 4, false);
                // tiny bulb hanging under the wire
                Vector3 bp = Vector3.Lerp(prev, p, 0.5f) + Vector3.down * 0.05f;
                Cyl(b, m.Brass, bp.x, bp.y + 0.028f, bp.z, 0.016f, 0.022f, 0.04f, 5);
                Sph(b, i % 3 == 0 ? m.WarmBulb : m.FairyLight, bp.x, bp.y - 0.008f, bp.z, 0.031f, 6, 4);
                prev = p;
            }
        }

        public static void BuntingLine(Builder b, MaterialLibrary m, Vector3 a, Vector3 c, float sag, int count)
        {
            Material[] flags = { m.GinghamRed, m.ToyCream, m.ToyTeal, m.ToyMustard, m.GinghamTeal, m.ToyCobalt };
            Vector3 prev = a;
            for (int i = 1; i <= count; i++)
            {
                float t = i / (float)count;
                Vector3 p = MathX.Bezier(a, (a + c) * 0.5f + Vector3.down * sag, c, t);
                Rod(b, m.WoodBeam, prev, p, 0.01f, 0.01f, 4, false);
                if (i < count)
                {
                    Vector3 mid = Vector3.Lerp(prev, p, 0.5f);
                    Vector3 dir = (c - a).normalized;
                    Vector3 side = Vector3.Cross(dir, Vector3.up).normalized;
                    Vector3 tip = mid + Vector3.down * 0.34f;
                    Material mat = flags[(i - 1) % flags.Length];
                    Tri(b, mat, mid - side * 0.13f, mid + side * 0.13f, tip, Vector3.Cross(dir, Vector3.down).normalized, true);
                }
                prev = p;
            }
        }

        // ------------------------------------------------------------------
        // Windows and easel
        // ------------------------------------------------------------------

        public static void WorkshopWindow(Builder b, MaterialLibrary m, float x, float y, float z, float width, float height,
            Vector3 normal, Material curtain, int variant)
        {
            Push(b, new Vector3(x, y, z), Quaternion.LookRotation(normal));
            float hw = width * 0.5f, hh = height * 0.5f;
            // sky and glass sheen
            Quad(b, m.DaySky, new Vector3(0f, 0f, 0.01f), width, height, Vector3.forward);
            Quad(b, m.WindowGlass, new Vector3(0f, 0f, 0.02f), width, height, Vector3.forward);
            // casing and mullions
            Box(b, m.ToyCream, 0f, hh + 0.055f, 0.05f, width + 0.26f, 0.11f, 0.12f, 1f);
            Box(b, m.ToyCream, 0f, -hh - 0.055f, 0.05f, width + 0.26f, 0.11f, 0.12f, 1f);
            Box(b, m.ToyCream, -hw - 0.055f, 0f, 0.05f, 0.11f, height + 0.22f, 0.12f, 1f);
            Box(b, m.ToyCream, hw + 0.055f, 0f, 0.05f, 0.11f, height + 0.22f, 0.12f, 1f);
            for (int i = 1; i <= 2; i++)
                Box(b, m.ToyCream, -hw + width * i / 3f, 0f, 0.045f, 0.045f, height, 0.06f, 1f);
            Box(b, m.ToyCream, 0f, 0f, 0.045f, width, 0.045f, 0.06f, 1f);
            // deep sill
            RBox(b, m.WoodPlywood, 0f, -hh - 0.13f, 0.15f, width + 0.36f, 0.09f, 0.3f, 0.025f, 1.1f, 1);
            foreach (float sx in new[] { -1f, 1f })
                RBox(b, m.ToyTeal, sx * (hw - 0.02f), -hh - 0.22f, 0.2f, 0.07f, 0.16f, 0.16f, 0.02f, 1f, 1);
            // curtain rod
            Rod(b, m.Brass, new Vector3(-hw - 0.3f, hh + 0.2f, 0.17f), new Vector3(hw + 0.3f, hh + 0.2f, 0.17f), 0.026f, 0.026f, 8);
            foreach (float sx in new[] { -1f, 1f }) Sph(b, m.Brass, sx * (hw + 0.32f), hh + 0.2f, 0.17f, 0.05f, 8, 6);
            // tied-back curtains
            foreach (float sx in new[] { -1f, 1f })
            {
                float cx = sx * (hw + 0.13f);
                for (int k = 0; k < 3; k++)
                {
                    float ox = (k - 1) * 0.07f;
                    Cyl(b, curtain, cx + ox, hh - 0.05f, 0.14f + k * 0.025f, 0.075f, 0.1f, height + 0.15f, 10);
                }
                Torus(b, m.Gold, cx, -0.05f, 0.17f, 0.13f, 0.03f, 14, 5);
                Cyl(b, m.Gold, cx, -0.22f, 0.17f, 0.05f, 0.02f, 0.16f, 8);
            }
            // sill dressing: potted plant or toy soldier
            if (variant % 2 == 0)
            {
                Lathe(b, m.ToyOrange, new Vector3(-hw * 0.45f, -hh - 0.085f, 0.18f), new[]
                {
                    new Vector2(0.06f, 0f), new Vector2(0.085f, 0.13f), new Vector2(0.1f, 0.145f), new Vector2(0.08f, 0.145f)
                }, 12, 1f, true, false);
                for (int i = 0; i < 6; i++)
                {
                    float a = i / 6f * MathX.Tau;
                    Push(b, new Vector3(-hw * 0.45f + Mathf.Cos(a) * 0.045f, -hh + 0.16f, 0.18f + Mathf.Sin(a) * 0.045f),
                        Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f) * Quaternion.Euler(26f, 0f, 0f));
                    Ell(b, m.ToySage, 0f, 0.06f, 0f, 0.032f, 0.09f, 0.012f, 8, 5);
                    Pop(b);
                }
                Sph(b, m.ToyRose, -hw * 0.45f, -hh + 0.31f, 0.18f, 0.045f, 8, 6);
            }
            else
            {
                // little wooden soldier
                float px = hw * 0.45f, py = -hh - 0.085f;
                Cyl(b, m.ToyCobalt, px, py + 0.09f, 0.18f, 0.045f, 0.055f, 0.16f, 10);
                Sph(b, m.ToyCream, px, py + 0.2f, 0.18f, 0.055f, 10, 7);
                Cyl(b, m.ToyRed, px, py + 0.29f, 0.18f, 0.055f, 0.06f, 0.12f, 10);
                Cyl(b, m.ToyRed, px, py + 0.36f, 0.18f, 0.065f, 0.065f, 0.02f, 10);
                Sph(b, m.Gold, px, py + 0.26f, 0.18f, 0.02f, 6, 5);
            }
            Pop(b);
        }

        public static void Easel(Builder b, MaterialLibrary m, float x, float z, float yawDeg)
        {
            Push(b, new Vector3(x, 0f, z), Quaternion.Euler(0f, yawDeg, 0f));
            // legs
            foreach (float sx in new[] { -1f, 1f })
                Rod(b, m.WoodPlywood, new Vector3(sx * 0.42f, 0f, 0.12f), new Vector3(sx * 0.32f, 1.9f, 0.02f), 0.035f, 0.03f, 8);
            Rod(b, m.WoodPlywood, new Vector3(0f, 0f, -0.45f), new Vector3(0f, 1.72f, -0.04f), 0.035f, 0.03f, 8);
            Rod(b, m.WoodPlywood, new Vector3(-0.34f, 1.45f, 0.06f), new Vector3(0.34f, 1.45f, 0.06f), 0.028f, 0.028f, 8);
            // tray
            RBox(b, m.WoodPlywood, 0f, 0.86f, 0.12f, 0.94f, 0.06f, 0.16f, 0.02f, 1.1f, 1);
            // canvas board
            RBox(b, m.WoodBeam, 0f, 1.35f, 0.09f, 0.86f, 1.1f, 0.06f, 0.02f, 1.1f, 1);
            Quad(b, m.EaselPainting, new Vector3(0f, 1.35f, 0.125f), 0.78f, 1.0f, Vector3.forward);
            // paint pots on the tray
            for (int i = 0; i < 3; i++)
            {
                float px = -0.3f + i * 0.24f;
                Cyl(b, m.CeramicWhite, px, 0.95f, 0.15f, 0.05f, 0.045f, 0.12f, 10);
                Cyl(b, m.Balloons[i * 3], px, 1.015f, 0.15f, 0.042f, 0.042f, 0.012f, 10);
                Brush(b, m, new Vector3(px + 0.02f, 1.02f, 0.15f), new Vector3(px + 0.12f, 1.24f, 0.1f), m.Balloons[i * 3]);
            }
            Pop(b);
            AddRotatedCollider(b, x, z, 1.0f, 0.65f, 1.9f, yawDeg, "easel");
        }

        public static void Barrel(Builder b, MaterialLibrary m, float x, float z, float scale = 1f)
        {
            Push(b, new Vector3(x, 0f, z), Quaternion.identity);
            Lathe(b, m.WoodPlywood, Vector3.zero, new[]
            {
                new Vector2(0.3f * scale, 0f), new Vector2(0.37f * scale, 0.28f * scale), new Vector2(0.4f * scale, 0.5f * scale),
                new Vector2(0.37f * scale, 0.72f * scale), new Vector2(0.3f * scale, 0.98f * scale)
            }, 18, 1.1f, true, true);
            foreach (float hy in new[] { 0.14f, 0.5f, 0.84f })
            {
                float r = hy < 0.2f ? 0.33f : hy > 0.8f ? 0.33f : 0.405f;
                Torus(b, m.Iron, 0f, hy * scale, 0f, r * scale, 0.022f * scale, 20, 5);
            }
            Cyl(b, m.WoodWalnut, 0f, 0.985f * scale, 0f, 0.29f * scale, 0.29f * scale, 0.03f * scale, 16);
            Pop(b);
            b.AddColliderCentered(x, z, 0.82f * scale, 0.82f * scale, 1.0f * scale, "barrel");
        }
    }
}
