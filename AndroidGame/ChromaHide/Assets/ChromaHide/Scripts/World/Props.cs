using System.Collections.Generic;
using UnityEngine;

namespace ChromaHide
{
    /// <summary>
    /// Procedural furniture. Every prop is authored in metres in local space and stamped into
    /// the mansion's material batches, with an axis-aligned collider for movement and AI.
    /// </summary>
    public static class Props
    {
        public static bool HighDetail = false;

        public static void SetDetail(bool high)
        {
            HighDetail = high;
        }

        private static void Prop(Builder b, float x, float z, float yaw)
        {
            b.Batch(b.Materials.WoodDark).Push(new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f), Vector3.one);
        }

        private static void End(Builder b)
        {
            b.Batch(b.Materials.WoodDark).Pop();
        }

        private static void Collider(Builder b, float x, float z, float yaw, float width, float depth, float height, string tag = "furniture")
        {
            float c = Mathf.Abs(Mathf.Cos(yaw));
            float s = Mathf.Abs(Mathf.Sin(yaw));
            float w = width * c + depth * s;
            float d = width * s + depth * c;
            b.AddCollider(x - w * 0.5f, x + w * 0.5f, 0f, height, z - d * 0.5f, z + d * 0.5f, tag);
        }

        private static void Box(Builder b, Material m, float x, float y, float z, float w, float h, float d, float uv = 1f)
        {
            b.Batch(m).Box(new Vector3(x, y, z), new Vector3(w, h, d), uv, b.Materials.BaseColor(m));
        }

        private static void RBox(Builder b, Material m, float x, float y, float z, float w, float h, float d,
            float radius = 0.02f, float uv = 1f, int smoothSteps = 1)
        {
            float vertical = Mathf.Min(radius, h * 0.35f);
            b.Batch(m).RoundedBox(new Vector3(x, y, z), new Vector3(w, h, d), new Vector3(radius, vertical, radius),
                uv, b.Materials.BaseColor(m), smoothSteps);
        }

        private static void SoftBox(Builder b, Material m, float x, float y, float z, float w, float h, float d,
            float radius = 0.045f, float uv = 1f)
        {
            RBox(b, m, x, y, z, w, h, d, radius, uv, 2);
        }

        private static void Cyl(Builder b, Material m, float x, float y, float z, float rTop, float rBottom, float h, int seg = 12, float uv = 1f)
        {
            b.Batch(m).Cylinder(new Vector3(x, y, z), rTop, rBottom, h, seg, uv, b.Materials.BaseColor(m));
        }

        private static void Sphere(Builder b, Material m, float x, float y, float z, float r, int seg = 12, int rings = 8)
        {
            b.Batch(m).Sphere(new Vector3(x, y, z), r, seg, rings, b.Materials.BaseColor(m));
        }

        private static void Legs(Builder b, Material m, float w, float d, float height, float thickness)
        {
            float hx = w * 0.5f - thickness;
            float hz = d * 0.5f - thickness;
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Cyl(b, m, sx * hx, height * 0.5f, sz * hz, thickness * 0.42f, thickness * 0.31f, height, 8);
        }

        public static void Rug(Builder b, Material m, float x, float z, float w, float d, float yaw = 0f, float y = 0.006f)
        {
            // Persian rugs are authored as a single framed picture: map the whole 0..1 texture
            // over the rug, with the taller texture axis running along the rug's long side.
            MeshBuilder mb = b.Batch(m);
            mb.Push(new Vector3(x, y, z), Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f), Vector3.one);
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            Color color = b.Materials.BaseColor(m);
            Vector3 a = new Vector3(-hw, 0f, -hd);
            Vector3 bb = new Vector3(-hw, 0f, hd);
            Vector3 c = new Vector3(hw, 0f, hd);
            Vector3 dd = new Vector3(hw, 0f, -hd);
            if (d >= w)
                mb.AddQuadN(a, bb, c, dd, Vector3.up, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), color);
            else
                mb.AddQuadN(a, bb, c, dd, Vector3.up, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), color);
            mb.Pop();
        }

        /// <summary>A vertical quad facing local +Z with upright UVs, for canvases and skies.</summary>
        private static void VerticalPlane(MeshBuilder mb, Vector3 center, float width, float height, Color color)
        {
            float hw = width * 0.5f;
            float hh = height * 0.5f;
            mb.AddQuadN(center + new Vector3(-hw, -hh, 0f), center + new Vector3(-hw, hh, 0f),
                center + new Vector3(hw, hh, 0f), center + new Vector3(hw, -hh, 0f), Vector3.forward,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), color);
        }

        public static void PendantLamp(Builder b, MaterialLibrary m, float x, float z, float y, float ceiling, float scale = 1f)
        {
            Prop(b, x, z, 0f);
            Color gold = m.BaseColor(m.ChandelierGold);
            float s = scale;
            // ceiling rose and slender rod
            Cyl(b, m.ChandelierGold, 0f, ceiling - 0.04f, 0f, 0.13f * s, 0.09f * s, 0.08f, 14);
            Sphere(b, m.ChandelierGold, 0f, ceiling - 0.095f, 0f, 0.042f * s, 8, 5);
            Cyl(b, m.ChandelierGold, 0f, (y + 0.18f + ceiling - 0.08f) * 0.5f, 0f, 0.012f * s, 0.012f * s, ceiling - y - 0.26f, 6);
            int beads = Mathf.Clamp(Mathf.RoundToInt((ceiling - y - 0.3f) / 0.32f), 1, 6);
            for (int i = 1; i <= beads; i++)
            {
                float ly = Mathf.Lerp(y + 0.28f, ceiling - 0.18f, i / (float)(beads + 1));
                Sphere(b, m.ChandelierGold, 0f, ly, 0f, 0.028f * s, 6, 4);
            }
            // brass cap, flared shade, rolled rim and glowing glass bulb
            Cyl(b, m.ChandelierGold, 0f, y + 0.2f, 0f, 0.032f * s, 0.048f * s, 0.07f, 12);
            Sphere(b, m.ChandelierGold, 0f, y + 0.165f, 0f, 0.04f * s, 8, 5);
            Cyl(b, m.ChandelierGold, 0f, y + 0.115f, 0f, 0.055f * s, 0.175f * s, 0.13f, 16);
            Cyl(b, m.ChandelierGold, 0f, y + 0.048f, 0f, 0.175f * s, 0.186f * s, 0.026f, 16);
            b.Batch(m.ChandelierGold).Torus(new Vector3(0f, y + 0.038f, 0f), 0.184f * s, 0.013f * s, 18, 5, gold);
            Sphere(b, m.LanternGlow, 0f, y + 0.005f, 0f, 0.066f * s, 10, 7);
            Sphere(b, m.ChandelierGold, 0f, y - 0.075f, 0f, 0.022f * s, 6, 4);
            End(b);
        }

        public static void Chandelier(Builder b, MaterialLibrary m, float x, float y, float z, float scale, float ceiling = 0f)
        {
            Prop(b, x, z, 0f);
            float s = scale;
            Color gold = m.BaseColor(m.ChandelierGold);

            // ceiling canopy, slim rod and turned beads along the drop
            if (ceiling > y + 0.15f)
            {
                Cyl(b, m.ChandelierGold, 0f, ceiling - 0.045f, 0f, 0.17f, 0.11f, 0.09f, 14);
                Cyl(b, m.ChandelierGold, 0f, ceiling - 0.13f, 0f, 0.085f, 0.12f, 0.08f, 14);
                Cyl(b, m.ChandelierGold, 0f, (y + ceiling) * 0.5f, 0f, 0.013f, 0.013f, ceiling - y - 0.04f, 6);
                int beads = Mathf.Clamp(Mathf.RoundToInt((ceiling - y) / 0.34f), 1, 10);
                for (int i = 1; i <= beads; i++)
                {
                    float ly = Mathf.Lerp(y + 0.12f, ceiling - 0.18f, i / (float)(beads + 1));
                    Sphere(b, m.ChandelierGold, 0f, ly, 0f, 0.036f, 6, 4);
                }
            }

            // turned baluster stem
            Cyl(b, m.ChandelierGold, 0f, y - 0.03f, 0f, 0.045f, 0.065f, 0.06f, 12);
            Cyl(b, m.ChandelierGold, 0f, y - 0.13f, 0f, 0.05f, 0.11f, 0.14f, 12);
            Sphere(b, m.ChandelierGold, 0f, y - 0.24f, 0f, 0.082f, 10, 6);
            Cyl(b, m.ChandelierGold, 0f, y - 0.36f, 0f, 0.03f, 0.03f, 0.2f, 8);
            b.Batch(m.ChandelierGold).Torus(new Vector3(0f, y - 0.36f, 0f), 0.085f, 0.02f, 16, 5, gold);
            Cyl(b, m.ChandelierGold, 0f, y - 0.52f, 0f, 0.085f, 0.15f, 0.16f, 14);
            Cyl(b, m.ChandelierGold, 0f, y - 0.63f, 0f, 0.19f, 0.115f, 0.1f, 14);
            Sphere(b, m.ChandelierGold, 0f, y - 0.72f, 0f, 0.062f, 10, 6);
            // crystal stem drop and bottom finial
            Cyl(b, m.Crystal, 0f, y - 0.83f, 0f, 0.028f, 0.062f, 0.14f, 8);
            Sphere(b, m.Crystal, 0f, y - 0.94f, 0f, 0.03f, 8, 5);
            if (HighDetail) b.Batch(m.Crystal).Torus(new Vector3(0f, y - 0.65f, 0f), 0.235f * s, 0.016f, 20, 4, Color.white);

            int arms = HighDetail ? 10 : 8;
            float radius = 0.82f * s;
            float armY = y - 0.52f;
            Vector3[] tips = new Vector3[arms];
            for (int i = 0; i < arms; i++)
            {
                float a = i / (float)arms * MathX.Tau + 0.18f;
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);
                Vector3 p0 = new Vector3(ca * 0.08f * s, y - 0.6f, sa * 0.08f * s);
                Vector3 p1 = new Vector3(ca * radius * 0.52f, y - 0.94f, sa * radius * 0.52f);
                Vector3 p2 = new Vector3(ca * radius, armY, sa * radius);
                tips[i] = p2;
                Vector3 prev = p0;
                const int steps = 4;
                for (int k = 1; k <= steps; k++)
                {
                    float t = k / (float)steps;
                    Vector3 cur = MathX.Bezier(p0, p1, p2, t);
                    float r0 = Mathf.Lerp(0.034f, 0.016f, (k - 1f) / steps);
                    float r1 = Mathf.Lerp(0.034f, 0.016f, k / (float)steps);
                    b.Batch(m.ChandelierGold).CylinderBetween(prev, cur, r0, r1, 6, 1f, gold);
                    prev = cur;
                }
                // scrolled inner curl gives the arm a classic S silhouette from below
                if (HighDetail)
                {
                    Vector3 curl = new Vector3(ca * radius * 0.36f, y - 0.6f, sa * radius * 0.36f);
                    Vector3 curl2 = new Vector3(ca * radius * 0.5f, y - 0.66f, sa * radius * 0.5f);
                    b.Batch(m.ChandelierGold).CylinderBetween(curl, curl2, 0.02f, 0.014f, 5, 1f, gold);
                    Sphere(b, m.ChandelierGold, curl.x, curl.y, curl.z, 0.026f, 6, 4);
                }
                // bobeche, drip rim and candle sleeve
                Cyl(b, m.ChandelierGold, p2.x, armY + 0.025f, p2.z, 0.045f, 0.075f, 0.05f, 10);
                Cyl(b, m.ChandelierGold, p2.x, armY + 0.06f, p2.z, 0.078f, 0.07f, 0.022f, 10);
                Cyl(b, m.Candle, p2.x, armY + 0.165f, p2.z, 0.024f, 0.027f, 0.19f, 8);
                Cyl(b, m.ChandelierGold, p2.x, armY + 0.09f, p2.z, 0.032f, 0.032f, 0.02f, 8);
                Sphere(b, m.Flame, p2.x, armY + 0.295f, p2.z, 0.038f, 6, 5);
                // crystal drop beneath each cup
                Cyl(b, m.Crystal, p2.x, armY - 0.1f, p2.z, 0.01f, 0.03f, 0.09f, 6);
                Sphere(b, m.Crystal, p2.x, armY - 0.155f, p2.z, 0.02f, 6, 4);
            }

            // crystal swags linking the arms on the high detail tier
            if (HighDetail && arms >= 4)
            {
                for (int i = 0; i < arms; i++)
                {
                    Vector3 from = tips[i] + new Vector3(0f, 0.02f, 0f);
                    Vector3 to = tips[(i + 1) % arms] + new Vector3(0f, 0.02f, 0f);
                    Vector3 mid = (from + to) * 0.5f + new Vector3(0f, -0.3f, 0f);
                    Vector3 prev = from;
                    for (int k = 1; k <= 4; k++)
                    {
                        Vector3 cur = MathX.Bezier(from, mid, to, k / 4f);
                        b.Batch(m.ChandelierGold).CylinderBetween(prev, cur, 0.006f, 0.006f, 4, 1f, gold, false);
                        prev = cur;
                    }
                    foreach (float t in new[] { 0.3f, 0.5f, 0.7f })
                    {
                        Vector3 p = MathX.Bezier(from, mid, to, t);
                        Sphere(b, m.Crystal, p.x, p.y - 0.035f, p.z, 0.024f, 6, 4);
                    }
                }
            }
            End(b);
        }

        public static void GrandPiano(Builder b, MaterialLibrary m, float x, float z, float yaw)
        {
            Prop(b, x, z, yaw);
            // curved case approximated with a wide box and a rounded tail
            RBox(b, m.WoodBlack, 0f, 0.72f, 0f, 1.45f, 0.28f, 2.0f, 0.045f, 1.2f);
            b.Batch(m.WoodBlack).Push(new Vector3(0f, 0.72f, -0.85f), Quaternion.identity, Vector3.one);
            b.Batch(m.WoodBlack).Cylinder(new Vector3(0f, 0f, 0f), 0.72f, 0.72f, 0.28f, 20, 1.2f, m.BaseColor(m.WoodBlack));
            b.Batch(m.WoodBlack).Pop();
            RBox(b, m.WoodBlack, 0f, 0.9f, 0.8f, 1.35f, 0.08f, 0.42f, 0.018f, 1.2f);
            for (int i = 0; i < 24; i++)
            {
                float kx = -0.6f + i * 0.052f;
                Box(b, m.Candle, kx, 0.95f, 0.82f, 0.042f, 0.02f, 0.18f);
                Box(b, m.WoodBlack, kx, 0.955f, 0.7f, 0.036f, 0.012f, 0.06f);
            }
            // open lid
            b.Batch(m.WoodBlack).Push(new Vector3(0f, 0.86f, -0.1f), Quaternion.Euler(-18f, 0f, 0f), Vector3.one);
            b.Batch(m.WoodBlack).RoundedBox(new Vector3(0f, 0.02f, 0.62f), new Vector3(1.35f, 0.035f, 1.15f), 0.012f, 1.2f, m.BaseColor(m.WoodBlack), 1);
            b.Batch(m.WoodBlack).Pop();
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                if (sz < 0) continue;
                Cyl(b, m.WoodBlack, sx * 0.55f, 0.35f, sz * 0.65f, 0.05f, 0.06f, 0.7f, 8);
            }
            Cyl(b, m.WoodBlack, 0f, 0.35f, -0.72f, 0.06f, 0.07f, 0.7f, 8);
            Box(b, m.Brass, 0f, 0.62f, 1.0f, 0.5f, 0.02f, 0.14f);
            // bench
            RBox(b, m.WoodBlack, 0f, 0.48f, 1.45f, 0.75f, 0.08f, 0.35f, 0.018f);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                RBox(b, m.WoodBlack, sx * 0.3f, 0.24f, 1.45f + sz * 0.13f, 0.06f, 0.48f, 0.06f, 0.012f);
            SoftBox(b, m.VelvetCream, 0f, 0.54f, 1.45f, 0.68f, 0.05f, 0.3f, 0.024f);
            End(b);
            Collider(b, x, z, yaw, 1.7f, 2.2f, 0.95f, "piano");
        }

        public static void RoundTable(Builder b, MaterialLibrary m, float x, float z, Material cloth)
        {
            Prop(b, x, z, 0f);
            Cyl(b, m.WoodWalnut, 0f, 0.74f, 0f, 0.72f, 0.72f, 0.05f, 20);
            Cyl(b, cloth, 0f, 0.77f, 0f, 0.7f, 0.7f, 0.015f, 20);
            Cyl(b, m.WoodWalnut, 0f, 0.37f, 0f, 0.07f, 0.09f, 0.74f, 10);
            Cyl(b, m.WoodWalnut, 0f, 0.04f, 0f, 0.3f, 0.34f, 0.08f, 12);
            Cyl(b, m.CeramicWhite, 0f, 0.86f, 0f, 0.12f, 0.14f, 0.16f, 10);
            Sphere(b, m.Flame, 0f, 0.98f, 0f, 0.03f, 6, 4);
            End(b);
            Collider(b, x, z, 0f, 1.45f, 1.45f, 0.8f, "table");
        }

        public static void ConsoleTable(Builder b, MaterialLibrary m, float x, float z, float yaw, float width)
        {
            Prop(b, x, z, yaw);
            RBox(b, m.WoodWalnut, 0f, 0.85f, 0f, width, 0.06f, 0.36f, 0.02f);
            RBox(b, m.WoodWalnut, 0f, 0.62f, 0f, width * 0.92f, 0.18f, 0.3f, 0.025f);
            Box(b, m.Brass, 0f, 0.7f, 0.16f, 0.05f, 0.03f, 0.02f);
            Legs(b, m.WoodWalnut, width, 0.34f, 0.54f, 0.035f);
            End(b);
            Collider(b, x, z, yaw, width, 0.4f, 0.9f, "console");
        }

        public static void Staircase(Builder b, MaterialLibrary m, float x, float z, float width)
        {
            Prop(b, x, z, 0f);
            int steps = 12;
            float rise = 0.18f;
            float run = 0.3f;
            for (int i = 0; i < steps; i++)
            {
                float sy = i * rise;
                float sz = -i * run;
                RBox(b, m.WoodWalnut, 0f, sy + rise * 0.5f, sz, width, rise, run + 0.02f, 0.016f, 1.4f);
                Box(b, m.VelvetRed, 0f, sy + rise + 0.006f, sz, width * 0.55f, 0.012f, run * 0.92f);
                Box(b, m.Brass, 0f, sy + rise + 0.014f, sz + run * 0.46f, width * 0.55f, 0.012f, 0.02f);
            }
            // landing
            RBox(b, m.WoodWalnut, 0f, steps * rise + 0.06f, -steps * run - 0.21f, width, 0.12f, 0.7f, 0.02f, 1.4f);
            // balustrades
            for (int side = -1; side <= 1; side += 2)
            {
                float bx = side * (width * 0.5f - 0.08f);
                for (int i = 0; i < steps; i += 1)
                {
                    float sy = i * rise + 0.5f;
                    float sz = -i * run;
                    Cyl(b, m.Brass, bx, sy, sz, 0.025f, 0.035f, 0.85f, 8);
                }
                b.Batch(m.WoodDark).Push(new Vector3(bx, steps * rise + 0.9f, -steps * run * 0.5f), Quaternion.Euler(-Mathf.Atan2(steps * rise, steps * run) * Mathf.Rad2Deg, 0f, 0f), Vector3.one);
                b.Batch(m.WoodDark).RoundedBox(Vector3.zero, new Vector3(0.1f, 0.1f, Mathf.Sqrt(steps * run * steps * run + steps * rise * steps * rise)), 0.018f, 1.2f, m.BaseColor(m.WoodDark), 1);
                b.Batch(m.WoodDark).Pop();
            }
            // newel posts
            for (int side = -1; side <= 1; side += 2)
            {
                RBox(b, m.WoodDark, side * (width * 0.5f - 0.08f), 0.65f, 0.12f, 0.14f, 1.3f, 0.14f, 0.02f);
                Sphere(b, m.Gold, side * (width * 0.5f - 0.08f), 1.34f, 0.12f, 0.09f, 10, 6);
            }
            End(b);
            // One box per tread so the flight is walkable (0.18 m rises are within the step height).
            for (int i = 0; i < steps; i++)
                b.AddCollider(x - width * 0.5f, x + width * 0.5f, 0f, (i + 1) * rise, z - i * run - run * 0.5f, z - i * run + run * 0.5f, "stair");
            b.AddCollider(x - width * 0.5f, x + width * 0.5f, 0f, steps * rise + 0.12f, z - steps * run - 0.56f, z - steps * run + 0.14f, "stair");
        }

        public static void Desk(Builder b, MaterialLibrary m, float x, float z, float yaw)
        {
            Prop(b, x, z, yaw);
            RBox(b, m.WoodWalnut, 0f, 0.76f, 0f, 1.7f, 0.07f, 0.85f, 0.02f, 1.2f);
            for (int side = -1; side <= 1; side += 2)
            {
                RBox(b, m.WoodDark, side * 0.68f, 0.37f, 0f, 0.38f, 0.72f, 0.74f, 0.02f, 1.2f);
                for (int i = 0; i < 3; i++) Box(b, m.Brass, side * 0.68f, 0.2f + i * 0.2f, 0.38f, 0.1f, 0.02f, 0.02f);
            }
            RBox(b, m.WoodDark, 0f, 0.55f, -0.3f, 0.9f, 0.3f, 0.04f, 0.01f);
            Box(b, m.LeatherGreen, 0f, 0.797f, 0f, 1.0f, 0.012f, 0.55f);
            Box(b, m.Paper, -0.25f, 0.81f, 0.05f, 0.3f, 0.01f, 0.22f);
            Candelabra(b, m, 0.55f, 0.795f, -0.2f, 0.5f);
            End(b);
            Collider(b, x, z, yaw, 1.8f, 0.95f, 0.8f, "desk");
        }

        public static void BilliardTable(Builder b, MaterialLibrary m, float x, float z, float yaw)
        {
            Prop(b, x, z, yaw);
            RBox(b, m.WoodDark, 0f, 0.72f, 0f, 2.9f, 0.2f, 1.7f, 0.04f, 1.2f);
            Box(b, m.VelvetGreen, 0f, 0.835f, 0f, 2.5f, 0.02f, 1.3f);
            foreach (float sz in new[] { -1f, 1f })
                RBox(b, m.WoodWalnut, 0f, 0.87f, sz * 0.75f, 2.9f, 0.1f, 0.2f, 0.03f, 1.2f);
            foreach (float sx in new[] { -1f, 1f })
                RBox(b, m.WoodWalnut, sx * 1.35f, 0.87f, 0f, 0.2f, 0.1f, 1.3f, 0.03f, 1.2f);
            foreach (float sx in new[] { -1f, 0f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                Cyl(b, m.BlackFabric, sx * (sx == 0f ? 0f : 1.22f), 0.842f, sz * 0.62f, 0.07f, 0.07f, 0.012f, 10);
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                RBox(b, m.WoodDark, sx * 1.2f, 0.34f, sz * 0.62f, 0.22f, 0.68f, 0.22f, 0.04f, 1.2f);
            Material[] balls = { m.BookRed, m.BookGold, m.BookBlue, m.BookGreen, m.BookBrown, m.BookNavy, m.BookCream };
            for (int i = 0; i < 7; i++)
                Sphere(b, balls[i], 0.35f + (i % 3) * 0.075f, 0.862f, -0.2f + (i / 3) * 0.13f, 0.032f, 8, 6);
            End(b);
            Collider(b, x, z, yaw, 3.0f, 1.8f, 0.92f, "billiard table");
        }

        public static void Barrel(Builder b, MaterialLibrary m, float x, float z, float scale = 1f)
        {
            Prop(b, x, z, 0f);
            Cyl(b, m.WoodDark, 0f, 0.14f * scale, 0f, 0.36f * scale, 0.31f * scale, 0.28f * scale, 14);
            Cyl(b, m.WoodDark, 0f, 0.5f * scale, 0f, 0.38f * scale, 0.38f * scale, 0.44f * scale, 14);
            Cyl(b, m.WoodDark, 0f, 0.86f * scale, 0f, 0.31f * scale, 0.36f * scale, 0.28f * scale, 14);
            foreach (float hy in new[] { 0.16f, 0.5f, 0.84f })
            {
                float r = (hy == 0.5f ? 0.385f : 0.34f) * scale;
                b.Batch(m.Iron).Torus(new Vector3(0f, hy * scale, 0f), r, 0.016f, 20, 5, b.Materials.BaseColor(m.Iron));
            }
            Cyl(b, m.WoodWalnut, 0f, 1.005f * scale, 0f, 0.3f * scale, 0.3f * scale, 0.02f, 14);
            End(b);
            Collider(b, x, z, 0f, 0.8f * scale, 0.8f * scale, 1.0f * scale, "barrel");
        }

        public static void WineRack(Builder b, MaterialLibrary m, float x, float z, float yaw, float width)
        {
            Prop(b, x, z, yaw);
            Box(b, m.WoodDark, 0f, 1f, -0.18f, width, 2f, 0.04f, 1.2f);
            for (int side = -1; side <= 1; side += 2)
                RBox(b, m.WoodDark, side * (width * 0.5f - 0.03f), 1f, 0f, 0.06f, 2f, 0.4f, 0.01f, 1.2f);
            int cols = Mathf.Max(3, Mathf.FloorToInt((width - 0.2f) / 0.26f));
            for (int r = 0; r < 6; r++)
            {
                float sy = 0.12f + r * 0.34f;
                RBox(b, m.WoodWalnut, 0f, sy, 0f, width - 0.08f, 0.03f, 0.4f, 0.008f, 1.2f);
                for (int c = 0; c < cols; c++)
                {
                    float cx = -(width - 0.3f) * 0.5f + c * (width - 0.3f) / Mathf.Max(1, cols - 1);
                    Material glass = (r + c) % 3 == 0 ? m.BookGreen : (r + c) % 3 == 1 ? m.BookBrown : m.BookRed;
                    b.Batch(glass).CylinderBetween(new Vector3(cx, sy + 0.07f, -0.16f), new Vector3(cx, sy + 0.07f, 0.12f), 0.05f, 0.05f, 8, 1f, b.Materials.BaseColor(glass));
                    b.Batch(glass).CylinderBetween(new Vector3(cx, sy + 0.07f, 0.12f), new Vector3(cx, sy + 0.07f, 0.19f), 0.02f, 0.02f, 6, 1f, b.Materials.BaseColor(glass));
                }
            }
            RBox(b, m.WoodDark, 0f, 2.03f, 0f, width + 0.08f, 0.06f, 0.46f, 0.014f, 1.2f);
            End(b);
            Collider(b, x, z, yaw, width, 0.42f, 2.05f, "wine rack");
        }

        public static void Counter(Builder b, MaterialLibrary m, float x, float z, float yaw, float length, float depth = 0.7f)
        {
            Prop(b, x, z, yaw);
            RBox(b, m.WoodDark, 0f, 0.42f, 0f, length, 0.84f, depth, 0.02f, 1.2f);
            RBox(b, m.MarbleCream, 0f, 0.88f, 0f, length + 0.06f, 0.05f, depth + 0.06f, 0.012f, 1.2f);
            int doors = Mathf.Max(2, Mathf.RoundToInt(length / 0.6f));
            for (int i = 0; i < doors; i++)
            {
                float cx = -length * 0.5f + (i + 0.5f) * length / doors;
                RBox(b, m.WoodWalnut, cx, 0.42f, depth * 0.5f + 0.006f, length / doors - 0.05f, 0.7f, 0.02f, 0.008f, 1.2f);
                Box(b, m.Brass, cx, 0.62f, depth * 0.5f + 0.025f, 0.03f, 0.03f, 0.02f);
            }
            Cyl(b, m.Iron, -length * 0.3f, 1.0f, 0f, 0.13f, 0.11f, 0.2f, 12);
            Cyl(b, m.CeramicWhite, length * 0.25f, 0.97f, 0.02f, 0.12f, 0.1f, 0.14f, 12);
            End(b);
            Collider(b, x, z, yaw, length, depth, 0.92f, "counter");
        }

        public static void Stove(Builder b, MaterialLibrary m, float x, float z, float yaw)
        {
            Prop(b, x, z, yaw);
            RBox(b, m.Iron, 0f, 0.45f, 0f, 1.3f, 0.9f, 0.75f, 0.03f, 1f);
            RBox(b, m.WoodBlack, 0f, 0.4f, 0.385f, 0.9f, 0.5f, 0.02f, 0.01f);
            Box(b, m.Brass, 0f, 0.7f, 0.4f, 0.7f, 0.025f, 0.02f);
            for (int i = 0; i < 4; i++)
                Cyl(b, m.BlackFabric, (i % 2 == 0 ? -0.3f : 0.3f), 0.915f, (i < 2 ? -0.15f : 0.15f), 0.11f, 0.11f, 0.03f, 12);
            Cyl(b, m.Iron, 0.3f, 1.0f, 0.15f, 0.12f, 0.1f, 0.18f, 12);
            RBox(b, m.Iron, 0f, 2.35f, -0.05f, 1.3f, 0.5f, 0.7f, 0.04f, 1f);
            Cyl(b, m.Iron, 0f, 3.2f, -0.1f, 0.17f, 0.17f, 1.4f, 10);
            End(b);
            Collider(b, x, z, yaw, 1.3f, 0.8f, 0.92f, "stove");
        }

        public static void CrateStack(Builder b, MaterialLibrary m, float x, float z, float yaw, int count = 3)
        {
            Prop(b, x, z, yaw);
            Material[] woods = { m.WoodOak, m.WoodWalnut, m.WoodDark };
            float top = 0f;
            for (int i = 0; i < count; i++)
            {
                float size = 0.8f - i * 0.1f;
                float ox = i == 1 ? 0.06f : i == 2 ? -0.05f : 0f;
                RBox(b, woods[i % woods.Length], ox, top + size * 0.5f, 0f, size, size, size, 0.012f, 1.1f);
                Box(b, m.Iron, ox, top + size * 0.5f, size * 0.5f + 0.004f, size * 0.9f, 0.05f, 0.008f);
                top += size;
            }
            End(b);
            Collider(b, x, z, yaw, 0.95f, 0.95f, top, "crates");
        }

        public static void Column(Builder b, MaterialLibrary m, float x, float z, float height, float radius)
        {
            Prop(b, x, z, 0f);
            float r = radius;

            // square plinth and stepped attic base, kept inside the collider footprint
            RBox(b, m.MarbleCream, 0f, 0.09f, 0f, r * 2.7f, 0.18f, r * 2.7f, 0.022f, 1.2f);
            Cyl(b, m.MarbleCream, 0f, 0.22f, 0f, r * 1.25f, r * 1.32f, 0.08f, 20);
            b.Batch(m.Gold).Torus(new Vector3(0f, 0.275f, 0f), r * 1.16f, 0.026f, 20, 6, m.BaseColor(m.Gold));
            Cyl(b, m.MarbleCream, 0f, 0.335f, 0f, r * 1.12f, r * 1.2f, 0.09f, 20);
            b.Batch(m.MarbleCream).Torus(new Vector3(0f, 0.395f, 0f), r * 1.0f, 0.038f, 20, 6, m.BaseColor(m.MarbleCream));

            // tall tapered shaft with a gilded necking ring under the capital
            float shaftBottom = 0.42f;
            float shaftTop = height - 0.62f;
            Cyl(b, m.MarbleCream, 0f, (shaftBottom + shaftTop) * 0.5f, 0f, r * 0.86f, r, shaftTop - shaftBottom, 24);
            b.Batch(m.Gold).Torus(new Vector3(0f, shaftTop - 0.025f, 0f), r * 0.89f, 0.024f, 20, 6, m.BaseColor(m.Gold));

            // bell-shaped capital with gilt corner volutes, abacus and top gold band
            Cyl(b, m.MarbleCream, 0f, shaftTop + 0.08f, 0f, r * 0.98f, r * 0.86f, 0.16f, 20);
            Cyl(b, m.MarbleCream, 0f, shaftTop + 0.215f, 0f, r * 1.26f, r * 0.98f, 0.13f, 20);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Sphere(b, m.Gold, sx * r * 1.0f, shaftTop + 0.2f, sz * r * 1.0f, 0.05f, 8, 5);
            RBox(b, m.MarbleCream, 0f, height - 0.11f, 0f, r * 2.7f, 0.17f, r * 2.7f, 0.022f, 1.2f);
            Box(b, m.Gold, 0f, height - 0.03f, 0f, r * 2.74f, 0.035f, r * 2.74f, 0.8f);
            End(b);
            Collider(b, x, z, 0f, radius * 2.8f, radius * 2.8f, height, "column");
        }

        public static void Painting(Builder b, MaterialLibrary m, float x, float y, float z, float yaw, float w, float h, int variant)
        {
            Prop(b, x, z, yaw);
            const float fw = 0.085f;
            const float slip = 0.025f;
            const float rail = fw - slip;
            // dark backing board, recessed canvas, a slim brass slip and a proud stepped gilt frame
            Box(b, m.WoodBlack, 0f, y, 0.008f, w + 0.1f, h + 0.1f, 0.016f, 1f);
            Box(b, m.Gold, 0f, y + h * 0.5f + slip + rail * 0.5f, 0.0425f, w + fw * 2f, rail, 0.045f, 1.2f);
            Box(b, m.Gold, 0f, y - h * 0.5f - slip - rail * 0.5f, 0.0425f, w + fw * 2f, rail, 0.045f, 1.2f);
            Box(b, m.Gold, -w * 0.5f - slip - rail * 0.5f, y, 0.0425f, rail, h + slip * 2f, 0.045f, 1.2f);
            Box(b, m.Gold, w * 0.5f + slip + rail * 0.5f, y, 0.0425f, rail, h + slip * 2f, 0.045f, 1.2f);
            Box(b, m.Brass, 0f, y + h * 0.5f + slip * 0.5f, 0.031f, w + slip * 2f, slip, 0.042f, 0.8f);
            Box(b, m.Brass, 0f, y - h * 0.5f - slip * 0.5f, 0.031f, w + slip * 2f, slip, 0.042f, 0.8f);
            Box(b, m.Brass, -w * 0.5f - slip * 0.5f, y, 0.031f, slip, h, 0.042f, 0.8f);
            Box(b, m.Brass, w * 0.5f + slip * 0.5f, y, 0.031f, slip, h, 0.042f, 0.8f);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
                Sphere(b, m.Gold, sx * (w * 0.5f + fw - 0.028f), y + sy * (h * 0.5f + fw - 0.028f), 0.05f, 0.034f, 8, 5);
            MeshBuilder canvas = b.Batch(m.Paintings[variant % m.Paintings.Length]);
            canvas.Push(new Vector3(0f, y, 0.048f), Quaternion.identity, Vector3.one);
            VerticalPlane(canvas, Vector3.zero, w, h, Color.white);
            canvas.Pop();
            End(b);
        }

        public static void Mirror(Builder b, MaterialLibrary m, float x, float y, float z, float yaw, float w, float h)
        {
            Prop(b, x, z, yaw);
            Box(b, m.Gold, 0f, y, 0f, w + 0.12f, h + 0.12f, 0.05f);
            Box(b, m.Mirror, 0f, y, 0.028f, w, h, 0.015f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 0.7f + 0.3f;
                Box(b, m.Gold, Mathf.Cos(a) * w * 0.42f, y + Mathf.Sin(a) * h * 0.42f, 0.04f, 0.025f, 0.025f, 0.01f);
            }
            End(b);
        }

        public static void WallSconce(Builder b, MaterialLibrary m, float x, float y, float z, float yaw)
        {
            Prop(b, x, z, yaw);
            Box(b, m.Brass, 0f, y - 0.18f, 0.06f, 0.05f, 0.36f, 0.03f);
            b.Batch(m.Brass).Push(new Vector3(0f, y - 0.02f, 0.12f), Quaternion.Euler(90f, 0f, 0f), Vector3.one);
            b.Batch(m.Brass).Torus(Vector3.zero, 0.1f, 0.012f, 12, 6, m.BaseColor(m.Brass));
            b.Batch(m.Brass).Pop();
            Cyl(b, m.Candle, 0f, y + 0.04f, 0.17f, 0.022f, 0.022f, 0.12f, 8);
            Sphere(b, m.Flame, 0f, y + 0.13f, 0.17f, 0.03f, 6, 4);
            End(b);
        }

        public static void Statue(Builder b, MaterialLibrary m, float x, float z, float yaw)
        {
            Prop(b, x, z, yaw);
            Cyl(b, m.MarbleDark, 0f, 0.15f, 0f, 0.34f, 0.4f, 0.3f, 12);
            Cyl(b, m.MarbleCream, 0f, 0.5f, 0f, 0.28f, 0.32f, 0.4f, 12);
            // stylised figure
            Cyl(b, m.WhiteStatue, 0f, 1.0f, 0f, 0.15f, 0.2f, 0.62f, 10);
            Sphere(b, m.WhiteStatue, 0f, 1.42f, 0f, 0.13f, 10, 8);
            b.Batch(m.WhiteStatue).Push(new Vector3(0f, 1.15f, 0f), Quaternion.Euler(0f, 0f, 25f), Vector3.one);
            b.Batch(m.WhiteStatue).Cylinder(Vector3.zero, 0.055f, 0.07f, 0.5f, 8, 1f, m.BaseColor(m.WhiteStatue));
            b.Batch(m.WhiteStatue).Pop();
            b.Batch(m.WhiteStatue).Push(new Vector3(0f, 1.15f, 0f), Quaternion.Euler(0f, 0f, -60f), Vector3.one);
            b.Batch(m.WhiteStatue).Cylinder(new Vector3(0.02f, 0.1f, 0f), 0.05f, 0.065f, 0.42f, 8, 1f, m.BaseColor(m.WhiteStatue));
            b.Batch(m.WhiteStatue).Pop();
            End(b);
            Collider(b, x, z, yaw, 0.75f, 0.75f, 1.6f, "statue");
        }

        public static void GrandfatherClock(Builder b, MaterialLibrary m, float x, float z, float yaw)
        {
            Prop(b, x, z, yaw);
            RBox(b, m.WoodDark, 0f, 0.06f, 0f, 0.62f, 0.12f, 0.38f, 0.025f);
            RBox(b, m.WoodDark, 0f, 1.0f, 0f, 0.52f, 1.9f, 0.3f, 0.03f, 1.2f);
            RBox(b, m.WoodWalnut, 0f, 2.12f, 0f, 0.62f, 0.35f, 0.38f, 0.03f, 1.2f);
            RBox(b, m.WoodDark, 0f, 2.35f, 0f, 0.68f, 0.1f, 0.42f, 0.02f);
            Sphere(b, m.Candle, 0f, 2.1f, 0.16f, 0.18f, 16, 8);
            Box(b, m.WoodBlack, 0f, 2.1f, 0.165f, 0.03f, 0.14f, 0.01f);
            Box(b, m.WoodBlack, 0f, 2.1f, 0.165f, 0.11f, 0.025f, 0.01f);
            Box(b, m.Glass, 0f, 1.1f, 0.14f, 0.34f, 1.1f, 0.01f);
            Cyl(b, m.Gold, 0f, 1.15f, 0.12f, 0.06f, 0.06f, 0.02f, 12);
            Box(b, m.Gold, 0f, 0.85f, 0.13f, 0.015f, 0.55f, 0.01f);
            Sphere(b, m.Gold, 0f, 0.58f, 0.13f, 0.05f, 8, 6);
            End(b);
            Collider(b, x, z, yaw, 0.7f, 0.45f, 2.4f, "clock");
        }

        public static void CoatRack(Builder b, MaterialLibrary m, float x, float z, float yaw = 0f)
        {
            Prop(b, x, z, yaw);
            Cyl(b, m.WoodWalnut, 0f, 0.9f, 0f, 0.03f, 0.035f, 1.8f, 8);
            Cyl(b, m.WoodWalnut, 0f, 0.03f, 0f, 0.28f, 0.32f, 0.06f, 12);
            for (int i = 0; i < 4; i++)
            {
                float a = i * MathX.Tau / 4f;
                float hx = Mathf.Cos(a) * 0.12f;
                float hz = Mathf.Sin(a) * 0.12f;
                b.Batch(m.Brass).Push(new Vector3(0f, 1.62f, 0f), Quaternion.identity, Vector3.one);
                b.Batch(m.Brass).CylinderBetween(Vector3.zero, new Vector3(hx, -0.08f, hz), 0.018f, 0.014f, 6, 1f, m.BaseColor(m.Brass));
                b.Batch(m.Brass).Pop();
                Sphere(b, m.Brass, hx * 1.1f, 1.56f, hz * 1.1f, 0.035f, 8, 6);
            }
            SoftBox(b, m.BlackFabric, 0.12f, 1.25f, 0f, 0.28f, 0.7f, 0.18f, 0.028f);
            End(b);
            Collider(b, x, z, yaw, 0.5f, 0.5f, 1.9f, "coatrack");
        }

        public static void FoldingScreen(Builder b, MaterialLibrary m, float x, float z, float yaw)
        {
            Prop(b, x, z, yaw);
            for (int i = -1; i <= 1; i++)
            {
                b.Batch(m.WoodDark).Push(new Vector3(i * 0.52f, 0f, 0f), Quaternion.Euler(0f, i * 18f, 0f), Vector3.one);
                b.Batch(m.WoodDark).RoundedBox(new Vector3(0f, 0.85f, 0f), new Vector3(0.06f, 1.7f, 0.05f), 0.009f, 1.2f, m.BaseColor(m.WoodDark), 1);
                b.Batch(m.WoodDark).RoundedBox(new Vector3(0f, 0.85f, 0.9f), new Vector3(0.06f, 1.7f, 0.05f), 0.009f, 1.2f, m.BaseColor(m.WoodDark), 1);
                b.Batch(m.VelvetBlue).RoundedBox(new Vector3(0f, 0.85f, 0.45f), new Vector3(0.02f, 1.55f, 0.85f), 0.012f, 1f, m.BaseColor(m.VelvetBlue), 1);
                b.Batch(m.Gold).Box(new Vector3(0f, 1.64f, 0.46f), new Vector3(0.015f, 0.035f, 0.87f), 0.8f, m.BaseColor(m.Gold));
                b.Batch(m.WoodDark).Pop();
            }
            End(b);
            Collider(b, x, z, yaw, 1.7f, 1.2f, 1.75f, "screen");
        }

        public static void Plant(Builder b, MaterialLibrary m, float x, float z, float scale)
        {
            Prop(b, x, z, 0f);
            Cyl(b, m.CeramicBlue, 0f, 0.24f * scale, 0f, 0.22f * scale, 0.18f * scale, 0.48f * scale, 12);
            Cyl(b, m.WoodDark, 0f, 0.5f * scale, 0f, 0.035f, 0.045f, 0.7f * scale, 8);
            Rng rng = new Rng((uint)(x * 131f + z * 71f + 1000f));
            for (int i = 0; i < 14; i++)
            {
                float a = rng.Range(0f, MathX.Tau);
                float h = rng.Range(0.55f, 1.25f) * scale;
                float r = rng.Range(0.18f, 0.42f) * scale;
                Vector3 p = new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r);
                b.Batch(m.LeatherGreen).Push(p, Quaternion.Euler(rng.Range(-35f, 35f), rng.Range(0f, 360f), rng.Range(-35f, 35f)), new Vector3(1f, 0.35f, 0.55f));
                b.Batch(m.LeatherGreen).Sphere(Vector3.zero, 0.2f * scale, 8, 6, m.BaseColor(m.LeatherGreen));
                b.Batch(m.LeatherGreen).Pop();
            }
            End(b);
            Collider(b, x, z, 0f, 0.55f * scale, 0.55f * scale, 0.6f * scale, "plant");
        }

        public static void BalloonCluster(Builder b, MaterialLibrary m, float x, float y, float z, int count, float scale, List<GameObject> dynamic)
        {
            GameObject go = new GameObject("Balloons");
            go.transform.SetParent(b.Root, false);
            go.transform.position = new Vector3(x, y, z);
            go.layer = GameConfig.WorldLayer;
            MeshBuilder mb = new MeshBuilder();
            Rng rng = new Rng((uint)(x * 271f + z * 13f + 500f));
            Color[] palette =
            {
                MathX.Hex("#9e3a35"), MathX.Hex("#4a7a55"), MathX.Hex("#c0932f"), MathX.Hex("#3f6a96"),
                MathX.Hex("#7a4e72"), MathX.Hex("#b0622a"), MathX.Hex("#6f8a4a"), MathX.Hex("#5a5f8a")
            };
            for (int i = 0; i < count; i++)
            {
                float a = rng.Range(0f, MathX.Tau);
                float r = rng.Range(0f, 0.62f) * scale;
                float h = rng.Range(-0.12f, 0.66f) * scale;
                Vector3 p = new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r);
                Color color = palette[i % palette.Length];
                float radius = rng.Range(0.17f, 0.225f) * Mathf.Max(0.9f, scale);
                mb.Ellipsoid(p, new Vector3(radius * 0.9f, radius * 1.14f, radius * 0.9f), 12, 8, color);
                mb.Cone(p + Vector3.down * radius * 1.17f, radius * 0.18f, radius * 0.28f, 7, Color.Lerp(color, Color.black, 0.18f));
                mb.CylinderBetween(p + Vector3.down * radius * 1.28f, new Vector3(p.x * 0.2f, -y + 0.05f, p.z * 0.2f), 0.0018f, 0.0018f, 4, 1f, new Color(0.94f, 0.88f, 0.72f));
            }
            Mesh mesh = mb.Build("balloons");
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = m.VertexColored;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            BalloonAnim anim = go.AddComponent<BalloonAnim>();
            anim.BaseY = y;
            anim.Phase = rng.Range(0f, MathX.Tau);
            dynamic.Add(go);
        }

        public static void Bunting(Builder b, MaterialLibrary m, Vector3 a, Vector3 c, float sag, int count)
        {
            Vector3 prev = a;
            for (int i = 1; i <= count; i++)
            {
                float t = i / (float)count;
                Vector3 p = MathX.Bezier(a, (a + c) * 0.5f + Vector3.down * sag, c, t);
                b.Batch(m.Gold).Push(Vector3.zero, Quaternion.identity, Vector3.one);
                b.Batch(m.Gold).CylinderBetween(prev, p, 0.006f, 0.006f, 4, 1f, m.BaseColor(m.Gold), false);
                b.Batch(m.Gold).Pop();
                if (i % 2 == 0 && i < count)
                {
                    Material mat = m.Bunting[(i / 2) % m.Bunting.Length];
                    Vector3 dir = (c - a).normalized;
                    Vector3 side = Vector3.Cross(dir, Vector3.up).normalized;
                    Vector3 tip = p + Vector3.down * 0.3f;
                    MeshBuilder mb = b.Batch(mat);
                    mb.AddVertex(p - side * 0.13f, Vector3.forward, Vector2.zero, m.BaseColor(mat));
                    mb.AddVertex(p + side * 0.13f, Vector3.forward, Vector2.right, m.BaseColor(mat));
                    mb.AddVertex(tip, Vector3.forward, new Vector2(0.5f, 1f), m.BaseColor(mat));
                    int baseIndex = mb.VertexCount;
                    mb.AddTriangle(baseIndex - 3, baseIndex - 2, baseIndex - 1);
                }
                prev = p;
            }
        }



        private static Mesh flamePlaneMesh;
        private static Mesh flameSolidMesh;

        private static Mesh FlamePlanes()
        {
            if (flamePlaneMesh != null) return flamePlaneMesh;
            List<Vector3> vertices = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();
            for (int plane = 0; plane < 3; plane++)
            {
                float a = plane * 60f * Mathf.Deg2Rad;
                Vector3 right = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                int start = vertices.Count;
                vertices.Add(right * -0.5f);
                vertices.Add(right * 0.5f);
                vertices.Add(right * -0.5f + Vector3.up);
                vertices.Add(right * 0.5f + Vector3.up);
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(0f, 1f));
                uvs.Add(new Vector2(1f, 1f));
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
                triangles.Add(start + 2); triangles.Add(start + 1); triangles.Add(start + 3);
                triangles.Add(start + 2); triangles.Add(start + 1); triangles.Add(start);
                triangles.Add(start + 3); triangles.Add(start + 1); triangles.Add(start + 2);
            }
            flamePlaneMesh = new Mesh { name = "crossed flame planes" };
            flamePlaneMesh.SetVertices(vertices);
            flamePlaneMesh.SetUVs(0, uvs);
            flamePlaneMesh.SetTriangles(triangles, 0);
            flamePlaneMesh.RecalculateNormals();
            flamePlaneMesh.RecalculateBounds();
            return flamePlaneMesh;
        }


        private static Mesh FlameSolid()
        {
            if (flameSolidMesh != null) return flameSolidMesh;
            const int segments = 12;
            const int rings = 9;
            List<Vector3> vertices = new List<Vector3>();
            List<int> triangles = new List<int>();
            for (int ring = 0; ring <= rings; ring++)
            {
                float v = ring / (float)rings;
                float open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(v / 0.16f));
                float taper = Mathf.Pow(Mathf.Max(0f, 1f - v), 0.62f);
                float radius = (0.035f + 0.47f * open) * taper;
                float bendX = Mathf.Sin(v * 2.7f) * 0.07f * v;
                float bendZ = Mathf.Sin(v * 3.4f + 0.8f) * 0.035f * v;
                for (int seg = 0; seg < segments; seg++)
                {
                    float a = seg / (float)segments * MathX.Tau;
                    vertices.Add(new Vector3(bendX + Mathf.Cos(a) * radius, v, bendZ + Mathf.Sin(a) * radius));
                }
            }
            for (int ring = 0; ring < rings; ring++)
            for (int seg = 0; seg < segments; seg++)
            {
                int next = (seg + 1) % segments;
                int a = ring * segments + seg;
                int b = ring * segments + next;
                int c = (ring + 1) * segments + seg;
                int d = (ring + 1) * segments + next;
                triangles.Add(a); triangles.Add(c); triangles.Add(b);
                triangles.Add(b); triangles.Add(c); triangles.Add(d);
                triangles.Add(b); triangles.Add(c); triangles.Add(a);
                triangles.Add(d); triangles.Add(c); triangles.Add(b);
            }
            flameSolidMesh = new Mesh { name = "solid flame teardrop" };
            flameSolidMesh.SetVertices(vertices);
            flameSolidMesh.SetTriangles(triangles, 0);
            flameSolidMesh.RecalculateNormals();
            flameSolidMesh.RecalculateBounds();
            return flameSolidMesh;
        }

        private static void AddFlameSolid(Transform parent, Material material, Vector3 localPosition, float width, float height, float phase, float speed, float sway)
        {
            GameObject flame = new GameObject("Animated Flame Core");
            flame.layer = GameConfig.WorldLayer;
            flame.transform.SetParent(parent, false);
            flame.transform.localPosition = localPosition;
            flame.transform.localScale = new Vector3(width, height, width);
            MeshFilter filter = flame.AddComponent<MeshFilter>();
            filter.sharedMesh = FlameSolid();
            MeshRenderer renderer = flame.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            FlameAnim anim = flame.AddComponent<FlameAnim>();
            anim.Phase = phase;
            anim.Speed = speed;
            anim.Sway = sway;
        }

        private static void AddFlamePlane(Transform parent, Material material, Vector3 localPosition, float width, float height, float phase, float speed, float sway)
        {
            GameObject flame = new GameObject("Animated Flame");
            flame.layer = GameConfig.WorldLayer;
            flame.transform.SetParent(parent, false);
            flame.transform.localPosition = localPosition;
            flame.transform.localScale = new Vector3(width, height, 1f);
            MeshFilter filter = flame.AddComponent<MeshFilter>();
            filter.sharedMesh = FlamePlanes();
            MeshRenderer renderer = flame.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            FlameAnim anim = flame.AddComponent<FlameAnim>();
            anim.Phase = phase;
            anim.Speed = speed;
            anim.Sway = sway;
        }

        private static void CreateFireVisual(Builder b, MaterialLibrary m, float x, float z, float yaw, float scale, float baseY, float forward, int sparkCount, string name)
        {
            GameObject root = new GameObject(name);
            root.layer = GameConfig.WorldLayer;
            root.transform.SetParent(b.Root, false);
            root.transform.position = new Vector3(x, 0f, z);
            root.transform.rotation = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);
            Rng rng = new Rng((uint)(x * 389f + z * 197f + scale * 1000f + 33f));
            AddFlameSolid(root.transform, m.FlameShell, new Vector3(0f, baseY + 0.01f * scale, forward), 0.56f * scale, 0.96f * scale, rng.Range(0f, 6f), 3.45f, 0.025f * scale);
            AddFlameSolid(root.transform, m.FlameCoreInner, new Vector3(0.035f * scale, baseY + 0.045f * scale, forward + 0.015f * scale), 0.31f * scale, 0.68f * scale, rng.Range(0f, 6f), 4.2f, 0.018f * scale);
            AddFlameSolid(root.transform, m.FlameShell, new Vector3(-0.15f * scale, baseY, forward - 0.01f * scale), 0.28f * scale, 0.48f * scale, rng.Range(0f, 6f), 4.65f, 0.016f * scale);
            AddFlamePlane(root.transform, m.FlameOuter, new Vector3(0f, baseY, forward), 0.82f * scale, 1.08f * scale, rng.Range(0f, 6f), 3.1f, 0.04f * scale);
            AddFlamePlane(root.transform, m.FlameInner, new Vector3(0.025f * scale, baseY + 0.025f * scale, forward + 0.012f * scale), 0.46f * scale, 0.76f * scale, rng.Range(0f, 6f), 3.8f, 0.026f * scale);
            AddFlamePlane(root.transform, m.FlameOuter, new Vector3(-0.16f * scale, baseY - 0.01f * scale, forward - 0.02f * scale), 0.4f * scale, 0.58f * scale, rng.Range(0f, 6f), 4.25f, 0.025f * scale);
            AddFlamePlane(root.transform, m.FlameInner, new Vector3(0.17f * scale, baseY - 0.015f * scale, forward + 0.01f * scale), 0.32f * scale, 0.48f * scale, rng.Range(0f, 6f), 4.6f, 0.02f * scale);
            for (int i = 0; i < sparkCount; i++)
            {
                GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                spark.name = "Rising Ember";
                spark.layer = GameConfig.WorldLayer;
                spark.transform.SetParent(root.transform, false);
                float a = rng.Range(0f, MathX.Tau);
                float r = rng.Range(0.03f, 0.2f) * scale;
                spark.transform.localPosition = new Vector3(Mathf.Cos(a) * r, baseY + 0.15f * scale, forward + Mathf.Sin(a) * r);
                spark.transform.localScale = Vector3.one * rng.Range(0.018f, 0.034f) * scale;
                Collider col = spark.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
                MeshRenderer renderer = spark.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = m.LanternGlow;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                FireSparkAnim anim = spark.AddComponent<FireSparkAnim>();
                anim.Phase = rng.Range(0f, 1f);
                anim.Rise = rng.Range(0.7f, 1.25f) * scale;
                anim.Drift = rng.Range(0.05f, 0.13f) * scale;
                anim.Speed = rng.Range(0.32f, 0.55f);
            }
            b.Dynamic.Add(root);
        }


        private static GameObject DynamicMesh(string name, Transform parent, MeshBuilder builder, Material material)
        {
            GameObject go = new GameObject(name);
            go.layer = GameConfig.WorldLayer;
            go.transform.SetParent(parent, false);
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = builder.Build(name);
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return go;
        }

        public static void PedestalFan(Builder b, MaterialLibrary m, float x, float z, float yaw)
        {
            GameObject root = new GameObject("Oscillating Pedestal Fan");
            root.layer = GameConfig.WorldLayer;
            root.transform.SetParent(b.Root, false);
            root.transform.position = new Vector3(x, 0f, z);
            root.transform.rotation = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);
            Color iron = MathX.Hex("#202226");
            Color darkIron = MathX.Hex("#111318");
            Color brass = MathX.Hex("#a97732");
            Color brightBrass = MathX.Hex("#d0a24e");
            Color steel = MathX.Hex("#8f969b");

            MeshBuilder baseMesh = new MeshBuilder();
            baseMesh.Cylinder(new Vector3(0f, 0.045f, 0f), 0.27f, 0.35f, 0.09f, 20, 1f, darkIron);
            baseMesh.Torus(new Vector3(0f, 0.095f, 0f), 0.235f, 0.018f, 28, 6, brass);
            baseMesh.Cylinder(new Vector3(0f, 0.55f, 0f), 0.038f, 0.052f, 0.96f, 14, 1f, iron);
            baseMesh.Cylinder(new Vector3(0f, 0.73f, 0f), 0.062f, 0.055f, 0.16f, 14, 1f, brass);
            baseMesh.Ellipsoid(new Vector3(0f, 1.045f, 0f), new Vector3(0.09f, 0.075f, 0.09f), 12, 7, brass);
            DynamicMesh("Fan Base", root.transform, baseMesh, m.VertexColored);

            GameObject head = new GameObject("Fan Head");
            head.layer = GameConfig.WorldLayer;
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.2f, 0f);

            MeshBuilder cage = new MeshBuilder();
            cage.Ellipsoid(new Vector3(0f, 0f, -0.1f), new Vector3(0.13f, 0.13f, 0.17f), 14, 9, iron);
            cage.Ellipsoid(new Vector3(0f, 0f, -0.19f), new Vector3(0.075f, 0.075f, 0.055f), 12, 7, brass);
            cage.CylinderBetween(new Vector3(0f, 0f, -0.08f), new Vector3(0f, 0f, 0.15f), 0.022f, 0.018f, 12, 1f, steel);
            for (int ring = 0; ring < 4; ring++)
            {
                float radius = 0.14f + ring * 0.055f;
                float zz = 0.15f + ring * 0.006f;
                cage.Push(new Vector3(0f, 0f, zz), Quaternion.Euler(90f, 0f, 0f), Vector3.one);
                cage.Torus(Vector3.zero, radius, 0.0055f, 36, 5, steel);
                cage.Pop();
            }
            cage.Push(new Vector3(0f, 0f, 0.145f), Quaternion.Euler(90f, 0f, 0f), Vector3.one);
            cage.Torus(Vector3.zero, 0.315f, 0.009f, 40, 6, darkIron);
            cage.Pop();
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * MathX.Tau;
                Vector3 end = new Vector3(Mathf.Cos(a) * 0.31f, Mathf.Sin(a) * 0.31f, 0.17f);
                cage.CylinderBetween(new Vector3(0f, 0f, 0.14f), end, 0.0035f, 0.0035f, 5, 1f, steel, false);
            }
            DynamicMesh("Fan Cage", head.transform, cage, m.VertexColored);

            GameObject rotor = new GameObject("Fan Rotor");
            rotor.layer = GameConfig.WorldLayer;
            rotor.transform.SetParent(head.transform, false);
            rotor.transform.localPosition = new Vector3(0f, 0f, 0.105f);
            MeshBuilder blades = new MeshBuilder();
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f;
                float rad = a * Mathf.Deg2Rad;
                Vector3 centre = new Vector3(Mathf.Sin(rad) * 0.135f, Mathf.Cos(rad) * 0.135f, 0f);
                blades.Push(centre, Quaternion.Euler(13f, 0f, -a + 18f), Vector3.one);
                blades.Ellipsoid(Vector3.zero, new Vector3(0.072f, 0.165f, 0.018f), 12, 7, brightBrass);
                blades.Pop();
            }
            blades.Ellipsoid(Vector3.zero, new Vector3(0.07f, 0.07f, 0.045f), 12, 8, brass);
            DynamicMesh("Fan Blades", rotor.transform, blades, m.VertexColored);

            FanAnim anim = root.AddComponent<FanAnim>();
            anim.Head = head.transform;
            anim.Rotor = rotor.transform;
            anim.OscillationDegrees = 32f;
            anim.OscillationSpeed = 0.115f;
            anim.SpinSpeed = 760f;
            b.Dynamic.Add(root);
            Collider(b, x, z, yaw, 0.72f, 0.72f, 1.55f, "fan");
        }

        public static void GiftCluster(Builder b, MaterialLibrary m, float x, float z, float yaw, int count)
        {
            Prop(b, x, z, yaw);
            MeshBuilder mb = b.Batch(m.VertexColored);
            Rng rng = new Rng((uint)(x * 197f + z * 149f + 44f));
            Color[] palette =
            {
                MathX.Hex("#9e3a35"), MathX.Hex("#4a7a55"), MathX.Hex("#c0932f"), MathX.Hex("#3f6a96"),
                MathX.Hex("#7a4e72"), MathX.Hex("#b0622a")
            };
            for (int i = 0; i < count; i++)
            {
                float px = rng.Range(-0.42f, 0.42f);
                float pz = rng.Range(-0.34f, 0.34f);
                float w = rng.Range(0.22f, 0.38f);
                float h = rng.Range(0.18f, 0.34f);
                float d = rng.Range(0.2f, 0.34f);
                float rot = rng.Range(-24f, 24f);
                Color c = palette[(i + count) % palette.Length];
                mb.Push(new Vector3(px, h * 0.5f, pz), Quaternion.Euler(0f, rot, 0f), Vector3.one);
                mb.RoundedBox(Vector3.zero, new Vector3(w, h, d), 0.018f, 1f, c, 1);
                mb.Box(new Vector3(0f, 0.004f, 0f), new Vector3(w * 0.16f, h + 0.012f, d + 0.012f), 1f, MathX.Hex("#c9a64a"));
                mb.Box(new Vector3(0f, 0.004f, 0f), new Vector3(w + 0.012f, h + 0.014f, d * 0.16f), 1f, MathX.Hex("#c9a64a"));
                mb.Box(new Vector3(0f, h * 0.52f + 0.025f, 0f), new Vector3(w * 0.42f, 0.05f, d * 0.16f), 1f, MathX.Hex("#c9bfa3"));
                mb.Pop();
            }
            End(b);
            Collider(b, x, z, yaw, 1.0f, 0.85f, 0.45f, "gifts");
        }

        public static void Confetti(Builder b, MaterialLibrary m, float x, float z, float radius, int count, uint seed)
        {
            MeshBuilder mb = b.Batch(m.VertexColored);
            Rng rng = new Rng(seed);
            Color[] palette =
            {
                MathX.Hex("#9e3a35"), MathX.Hex("#4a7a55"), MathX.Hex("#c0932f"), MathX.Hex("#3f6a96"),
                MathX.Hex("#7a4e72"), MathX.Hex("#b0622a"), MathX.Hex("#c9bfa3")
            };
            for (int i = 0; i < count; i++)
            {
                float a = rng.Range(0f, MathX.Tau);
                float r = Mathf.Sqrt(rng.Next()) * radius;
                Vector3 p = new Vector3(x + Mathf.Cos(a) * r, 0.016f + rng.Range(0f, 0.004f), z + Mathf.Sin(a) * r);
                mb.Push(p, Quaternion.Euler(0f, rng.Range(0f, 360f), 0f), Vector3.one);
                mb.Box(Vector3.zero, new Vector3(rng.Range(0.025f, 0.055f), 0.004f, rng.Range(0.012f, 0.026f)), 1f, palette[i % palette.Length]);
                mb.Pop();
            }
        }

        public static void Bookshelf(Builder b, MaterialLibrary m, float x, float z, float yaw, float width, float height)
        {
            Prop(b, x, z, yaw);
            float depth = 0.36f;
            Box(b, m.WoodDark, 0f, height * 0.5f, -depth * 0.5f + 0.02f, width, height, 0.04f, 1.2f);
            for (int side = -1; side <= 1; side += 2)
                RBox(b, m.WoodDark, side * (width * 0.5f - 0.03f), height * 0.5f, 0f, 0.06f, height, depth, 0.014f, 1.2f);
            RBox(b, m.WoodDark, 0f, height, 0f, width + 0.08f, 0.08f, depth + 0.06f, 0.018f, 1.2f);
            RBox(b, m.WoodDark, 0f, 0.04f, 0f, width + 0.08f, 0.08f, depth + 0.06f, 0.018f, 1.2f);
            int shelves = 5;
            Rng rng = new Rng((uint)(x * 97f + z * 43f + 77f));
            for (int s = 0; s < shelves; s++)
            {
                float sy = 0.12f + s * (height - 0.24f) / (shelves - 1);
                RBox(b, m.WoodWalnut, 0f, sy, 0f, width - 0.08f, 0.035f, depth - 0.02f, 0.012f, 1.2f);
                if (s == shelves - 1) continue;
                float cursor = -width * 0.5f + 0.1f;
                int limit = HighDetail ? 46 : 22;
                for (int i = 0; i < limit && cursor < width * 0.5f - 0.16f; i++)
                {
                    float bw = rng.Range(0.035f, 0.085f);
                    float bh = rng.Range(0.2f, 0.32f);
                    Material book = m.BookRed;
                    int pick = rng.Range(0, 8);
                    book = pick == 0 ? m.BookRed : pick == 1 ? m.BookGreen : pick == 2 ? m.BookBlue : pick == 3 ? m.BookGold :
                        pick == 4 ? m.BookBrown : pick == 5 ? m.BookCream : pick == 6 ? m.BookNavy : m.BookOchre;
                    float bookDepth = rng.Range(0.18f, 0.27f);
                    float lean = HighDetail && rng.Chance(0.12f) ? rng.Range(-0.09f, 0.09f) : 0f;
                    if (lean != 0f)
                    {
                        b.Batch(book).Push(new Vector3(cursor + bw * 0.5f, sy + bh * 0.5f + 0.02f, 0.01f), Quaternion.Euler(0f, 0f, lean * Mathf.Rad2Deg), Vector3.one);
                        b.Batch(book).Box(Vector3.zero, new Vector3(bw, bh, bookDepth), 1f, m.BaseColor(book));
                        b.Batch(book).Pop();
                    }
                    else
                    {
                        Box(b, book, cursor + bw * 0.5f, sy + bh * 0.5f + 0.02f, 0.01f, bw, bh, bookDepth);
                    }
                    cursor += bw + (rng.Chance(0.08f) ? rng.Range(0.025f, 0.075f) : 0.006f);
                }
            }
            // cornice
            RBox(b, m.WoodDark, 0f, height + 0.06f, 0f, width + 0.12f, 0.06f, depth + 0.1f, 0.016f, 1.2f);
            End(b);
            Collider(b, x, z, yaw, width, depth, height, "bookshelf");
        }

        public static void Ladder(Builder b, MaterialLibrary m, float x, float z, float yaw, float height)
        {
            Prop(b, x, z, yaw);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Batch(m.WoodWalnut).Push(new Vector3(side * 0.22f, height * 0.5f, 0f), Quaternion.Euler(-12f, 0f, 0f), Vector3.one);
                b.Batch(m.WoodWalnut).Box(Vector3.zero, new Vector3(0.06f, height, 0.05f), 1.2f, m.BaseColor(m.WoodWalnut));
                b.Batch(m.WoodWalnut).Pop();
            }
            for (int i = 0; i < 7; i++)
            {
                float y = 0.35f + i * 0.34f;
                b.Batch(m.Brass).Push(new Vector3(0f, y, -y * 0.21f), Quaternion.identity, Vector3.one);
                b.Batch(m.Brass).CylinderBetween(new Vector3(-0.24f, 0f, 0f), new Vector3(0.24f, 0f, 0f), 0.018f, 0.018f, 6, 1f, m.BaseColor(m.Brass));
                b.Batch(m.Brass).Pop();
            }
            End(b);
            Collider(b, x, z, yaw, 0.55f, 0.5f, height, "ladder");
        }

        public static void Fireplace(Builder b, MaterialLibrary m, float x, float z, float yaw)
        {
            Prop(b, x, z, yaw);
            Color iron = m.BaseColor(m.Iron);

            // raised dark-marble hearth with a slim gilt inlay along its front lip
            RBox(b, m.MarbleDark, 0f, 0.07f, 0.05f, 2.0f, 0.14f, 0.66f, 0.028f, 1.2f);
            Box(b, m.Gold, 0f, 0.075f, 0.383f, 1.72f, 0.022f, 0.012f, 0.8f);

            // soot-black firebox recess behind the stone surround
            Box(b, m.WoodBlack, 0f, 0.63f, -0.25f, 1.5f, 1.08f, 0.06f);
            Box(b, m.WoodBlack, -0.64f, 0.63f, -0.03f, 0.08f, 1.0f, 0.46f);
            Box(b, m.WoodBlack, 0.64f, 0.63f, -0.03f, 0.08f, 1.0f, 0.46f);
            Box(b, m.WoodBlack, 0f, 1.115f, -0.05f, 1.34f, 0.08f, 0.5f);

            // carved cream-marble pilasters with brass inlay and gilt paterae
            for (int side = -1; side <= 1; side += 2)
            {
                float px = side * 0.79f;
                RBox(b, m.MarbleCream, px, 0.22f, 0.075f, 0.4f, 0.16f, 0.33f, 0.02f, 1.2f);
                RBox(b, m.MarbleCream, px, 0.66f, 0.055f, 0.34f, 0.76f, 0.27f, 0.022f, 1.2f);
                RBox(b, m.MarbleCream, px, 1.09f, 0.085f, 0.42f, 0.12f, 0.32f, 0.02f, 1.2f);
                Box(b, m.Brass, px, 0.66f, 0.193f, 0.024f, 0.56f, 0.012f, 0.8f);
                Sphere(b, m.Gold, px, 1.09f, 0.245f, 0.036f, 8, 5);
            }

            // marble frieze with a central tablet, gilt crown band and walnut mantel shelf
            RBox(b, m.MarbleCream, 0f, 1.21f, 0.06f, 1.94f, 0.18f, 0.28f, 0.022f, 1.2f);
            Box(b, m.Gold, 0f, 1.21f, 0.205f, 0.34f, 0.125f, 0.02f, 0.8f);
            Box(b, m.WoodBlack, 0f, 1.21f, 0.216f, 0.24f, 0.07f, 0.008f, 1f);
            RBox(b, m.Gold, 0f, 1.31f, 0.08f, 1.96f, 0.028f, 0.33f, 0.01f, 0.8f);
            RBox(b, m.WoodWalnut, 0f, 1.365f, 0.085f, 2.06f, 0.09f, 0.42f, 0.024f, 1.2f);

            // glowing ember bed and charred logs
            b.Batch(m.Ember).Push(new Vector3(0f, 0.2f, 0f), Quaternion.identity, new Vector3(1f, 0.38f, 0.65f));
            b.Batch(m.Ember).Sphere(Vector3.zero, 0.32f, 10, 6, m.BaseColor(m.Ember));
            b.Batch(m.Ember).Pop();
            for (int i = 0; i < 4; i++)
            {
                Material wood = i % 2 == 0 ? m.WoodBlack : m.WoodDark;
                float lz = i % 2 == 0 ? -0.05f : 0.07f;
                b.Batch(wood).Push(new Vector3(-0.25f + i * 0.165f, 0.225f + (i % 2) * 0.03f, lz), Quaternion.Euler((i - 1.5f) * 6f, (i - 1.5f) * 10f, 90f + (i - 1.5f) * 7f), Vector3.one);
                b.Batch(wood).Cylinder(Vector3.zero, 0.05f, 0.05f, 0.58f, 7, 1f, m.BaseColor(wood));
                b.Batch(wood).Pop();
            }

            // cast-iron fire basket across the front of the firebox
            for (int sx = -1; sx <= 1; sx += 2)
            {
                b.Batch(m.Iron).CylinderBetween(new Vector3(sx * 0.44f, 0.14f, 0.19f), new Vector3(sx * 0.44f, 0.48f, 0.19f), 0.022f, 0.02f, 6, 1f, iron);
                Sphere(b, m.Gold, sx * 0.44f, 0.495f, 0.19f, 0.036f, 8, 5);
            }
            b.Batch(m.Iron).CylinderBetween(new Vector3(-0.5f, 0.38f, 0.19f), new Vector3(0.5f, 0.38f, 0.19f), 0.016f, 0.016f, 6, 1f, iron, false);
            b.Batch(m.Iron).CylinderBetween(new Vector3(-0.5f, 0.24f, 0.19f), new Vector3(0.5f, 0.24f, 0.19f), 0.014f, 0.014f, 6, 1f, iron, false);

            // mantel garniture: porcelain vases flanking a small walnut mantel clock
            Cyl(b, m.CeramicWhite, -0.72f, 1.475f, 0.09f, 0.052f, 0.08f, 0.13f, 12);
            Cyl(b, m.CeramicWhite, -0.72f, 1.552f, 0.09f, 0.032f, 0.04f, 0.03f, 10);
            Cyl(b, m.CeramicWhite, -0.72f, 1.573f, 0.09f, 0.05f, 0.038f, 0.016f, 12);
            Cyl(b, m.CeramicBlue, 0.72f, 1.475f, 0.09f, 0.052f, 0.08f, 0.13f, 12);
            Cyl(b, m.CeramicBlue, 0.72f, 1.552f, 0.09f, 0.032f, 0.04f, 0.03f, 10);
            Cyl(b, m.CeramicBlue, 0.72f, 1.573f, 0.09f, 0.05f, 0.038f, 0.016f, 12);
            RBox(b, m.WoodWalnut, 0f, 1.5f, 0.1f, 0.34f, 0.18f, 0.14f, 0.02f, 1.2f);
            RBox(b, m.WoodWalnut, 0f, 1.595f, 0.1f, 0.24f, 0.04f, 0.12f, 0.015f, 1.2f);
            MeshBuilder bezel = b.Batch(m.Gold);
            bezel.Push(new Vector3(0f, 1.5f, 0.172f), Quaternion.Euler(90f, 0f, 0f), Vector3.one);
            bezel.Cylinder(Vector3.zero, 0.068f, 0.072f, 0.014f, 16, 1f, m.BaseColor(m.Gold));
            bezel.Pop();
            MeshBuilder dial = b.Batch(m.Candle);
            dial.Push(new Vector3(0f, 1.5f, 0.178f), Quaternion.Euler(90f, 0f, 0f), Vector3.one);
            dial.Cylinder(Vector3.zero, 0.055f, 0.055f, 0.008f, 16, 1f, m.BaseColor(m.Candle));
            dial.Pop();
            Box(b, m.WoodBlack, 0f, 1.52f, 0.184f, 0.01f, 0.048f, 0.006f);
            Box(b, m.WoodBlack, 0.018f, 1.5f, 0.184f, 0.042f, 0.01f, 0.006f);
            End(b);
            CreateFireVisual(b, m, x, z, yaw, 0.74f, 0.2f, 0.12f, 5, "Animated Fireplace");
            Collider(b, x, z, yaw, 2.1f, 0.8f, 1.5f, "fireplace");
        }

        public static void Armchair(Builder b, MaterialLibrary m, float x, float z, float yaw, Material fabric)
        {
            Prop(b, x, z, yaw);
            SoftBox(b, fabric, 0f, 0.44f, 0f, 0.85f, 0.18f, 0.8f, 0.05f);
            SoftBox(b, fabric, 0f, 0.82f, -0.32f, 0.85f, 0.62f, 0.16f, 0.045f);
            for (int side = -1; side <= 1; side += 2)
                SoftBox(b, fabric, side * 0.38f, 0.62f, 0f, 0.14f, 0.5f, 0.72f, 0.04f);
            SoftBox(b, fabric, 0f, 0.53f, 0.02f, 0.6f, 0.08f, 0.6f, 0.04f);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Cyl(b, m.WoodWalnut, sx * 0.32f, 0.17f, sz * 0.3f, 0.026f, 0.018f, 0.34f, 8);
            End(b);
            Collider(b, x, z, yaw, 0.95f, 0.9f, 1.1f, "chair");
        }

        public static void Sofa(Builder b, MaterialLibrary m, float x, float z, float yaw, Material fabric, float width)
        {
            Prop(b, x, z, yaw);
            SoftBox(b, fabric, 0f, 0.42f, 0f, width, 0.22f, 0.9f, 0.055f);
            SoftBox(b, fabric, 0f, 0.78f, -0.36f, width, 0.62f, 0.18f, 0.05f);
            for (int side = -1; side <= 1; side += 2)
                SoftBox(b, fabric, side * (width * 0.5f - 0.08f), 0.6f, 0f, 0.16f, 0.5f, 0.9f, 0.045f);
            int cushions = Mathf.Max(2, Mathf.RoundToInt(width / 0.55f));
            for (int i = 0; i < cushions; i++)
            {
                float cx = -width * 0.5f + (i + 0.5f) * width / cushions;
                SoftBox(b, fabric, cx, 0.56f, 0.04f, width / cushions - 0.04f, 0.1f, 0.72f, 0.045f);
                b.Batch(fabric).Push(new Vector3(cx, 0.76f, -0.22f), Quaternion.Euler(-12f, 0f, 0f), Vector3.one);
                b.Batch(fabric).RoundedBox(Vector3.zero, new Vector3(width / cushions - 0.08f, 0.42f, 0.16f), 0.04f, 1f, m.BaseColor(fabric), 2);
                b.Batch(fabric).Pop();
            }
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Cyl(b, m.WoodWalnut, sx * (width * 0.5f - 0.1f), 0.16f, sz * 0.34f, 0.03f, 0.021f, 0.32f, 8);
            End(b);
            Collider(b, x, z, yaw, width, 1.0f, 1.15f, "sofa");
        }

        public static void CoffeeTable(Builder b, MaterialLibrary m, float x, float z, float yaw = 0f)
        {
            Prop(b, x, z, yaw);
            RBox(b, m.WoodWalnut, 0f, 0.42f, 0f, 1.1f, 0.06f, 0.62f, 0.02f, 1.2f);
            RBox(b, m.WoodWalnut, 0f, 0.18f, 0f, 0.9f, 0.04f, 0.5f, 0.016f, 1.2f);
            Legs(b, m.WoodWalnut, 1.0f, 0.54f, 0.4f, 0.045f);
            Box(b, m.BookRed, -0.2f, 0.48f, 0f, 0.24f, 0.04f, 0.18f);
            Box(b, m.BookGreen, -0.17f, 0.52f, 0.02f, 0.2f, 0.03f, 0.15f);
            Cyl(b, m.CeramicWhite, 0.25f, 0.52f, 0f, 0.09f, 0.07f, 0.12f, 10);
            End(b);
            Collider(b, x, z, yaw, 1.2f, 0.7f, 0.5f, "table");
        }

        public static void LongTable(Builder b, MaterialLibrary m, float x, float z, float yaw, float length)
        {
            Prop(b, x, z, yaw);
            RBox(b, m.WoodWalnut, 0f, 0.76f, 0f, length, 0.08f, 1.1f, 0.024f, 1.4f);
            Box(b, m.VelvetCream, 0f, 0.81f, 0f, length - 0.3f, 0.02f, 0.95f);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Cyl(b, m.WoodWalnut, sx * (length * 0.5f - 0.25f), 0.36f, sz * 0.42f, 0.042f, 0.03f, 0.72f, 8);
            // chairs
            int chairs = Mathf.Max(3, Mathf.RoundToInt(length / 0.75f));
            for (int i = 0; i < chairs; i++)
            {
                float cx = -length * 0.5f + (i + 0.5f) * length / chairs;
                for (int side = -1; side <= 1; side += 2)
                {
                    float cz = side * 0.95f;
                    SoftBox(b, m.VelvetRed, cx, 0.46f, cz, 0.45f, 0.09f, 0.45f, 0.028f);
                    SoftBox(b, m.VelvetRed, cx, 0.9f, cz + side * 0.2f, 0.34f, 0.48f, 0.055f, 0.026f);
                    RBox(b, m.WoodWalnut, cx, 1.17f, cz + side * 0.2f, 0.43f, 0.07f, 0.075f, 0.014f);
                    for (int post = -1; post <= 1; post += 2)
                        RBox(b, m.WoodWalnut, cx + post * 0.19f, 0.88f, cz + side * 0.2f, 0.045f, 0.68f, 0.065f, 0.009f);
                    for (int sx = -1; sx <= 1; sx += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                        Cyl(b, m.WoodWalnut, cx + sx * 0.18f, 0.22f, cz + sz * 0.18f, 0.02f, 0.014f, 0.44f, 7);
                }
            }
            // candelabra centrepiece
            Candelabra(b, m, 0f, 0.86f, 0f, 0.55f);
            End(b);
            Collider(b, x, z, yaw, length, 2.4f, 1.2f, "table");
        }

        public static void ChinaCabinet(Builder b, MaterialLibrary m, float x, float z, float yaw)
        {
            Prop(b, x, z, yaw);
            RBox(b, m.WoodDark, 0f, 1.05f, 0f, 1.5f, 2.1f, 0.5f, 0.03f, 1.2f);
            RBox(b, m.WoodDark, 0f, 2.14f, 0f, 1.6f, 0.12f, 0.56f, 0.022f);
            for (int side = -1; side <= 1; side += 2)
                Box(b, m.Glass, side * 0.42f, 1.35f, 0.26f, 0.6f, 1.2f, 0.02f);
            for (int s = 0; s < 3; s++)
            {
                float sy = 0.85f + s * 0.4f;
                RBox(b, m.WoodWalnut, 0f, sy, 0.23f, 1.3f, 0.03f, 0.2f, 0.01f);
                for (int i = 0; i < 5; i++)
                    Cyl(b, m.CeramicWhite, -0.48f + i * 0.24f, sy + 0.06f, 0.25f, 0.09f, 0.07f, 0.03f, 12);
            }
            Box(b, m.Gold, 0f, 0.62f, 0.26f, 0.06f, 0.06f, 0.02f);
            End(b);
            Collider(b, x, z, yaw, 1.55f, 0.55f, 2.2f, "cabinet");
        }

        public static void Sideboard(Builder b, MaterialLibrary m, float x, float z, float yaw, float width)
        {
            Prop(b, x, z, yaw);
            RBox(b, m.WoodWalnut, 0f, 0.86f, 0f, width, 0.06f, 0.48f, 0.02f, 1.2f);
            RBox(b, m.WoodDark, 0f, 0.45f, 0f, width * 0.95f, 0.76f, 0.44f, 0.03f, 1.2f);
            for (int i = 0; i < 3; i++)
            {
                RBox(b, m.WoodWalnut, -width * 0.3f + i * width * 0.3f, 0.45f, 0.23f, width * 0.26f, 0.64f, 0.02f, 0.012f);
                Box(b, m.Brass, -width * 0.3f + i * width * 0.3f, 0.45f, 0.25f, 0.02f, 0.12f, 0.02f);
            }
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Cyl(b, m.WoodBlack, sx * (width * 0.43f), 0.055f, sz * 0.16f, 0.035f, 0.026f, 0.11f, 8);
            Cyl(b, m.CeramicBlue, -width * 0.25f, 1.02f, 0f, 0.11f, 0.08f, 0.26f, 10);
            Cyl(b, m.CeramicWhite, width * 0.28f, 0.98f, 0f, 0.08f, 0.06f, 0.18f, 10);
            End(b);
            Collider(b, x, z, yaw, width, 0.55f, 1.1f, "sideboard");
        }

        public static void Globe(Builder b, MaterialLibrary m, float x, float z, float yaw)
        {
            Prop(b, x, z, yaw);
            Cyl(b, m.WoodWalnut, 0f, 0.03f, 0f, 0.24f, 0.28f, 0.06f, 12);
            Cyl(b, m.Brass, 0f, 0.55f, 0f, 0.025f, 0.025f, 1.0f, 8);
            Sphere(b, m.Brass, 0f, 1.05f, 0f, 0.02f, 6, 4);
            b.Batch(m.CeramicBlue).Push(new Vector3(0f, 1.1f, 0f), Quaternion.Euler(0f, 0f, 23f), Vector3.one);
            b.Batch(m.CeramicBlue).Sphere(Vector3.zero, 0.28f, 16, 10, m.BaseColor(m.CeramicBlue));
            b.Batch(m.CeramicBlue).Pop();
            b.Batch(m.Gold).Push(new Vector3(0f, 1.1f, 0f), Quaternion.Euler(0f, 0f, 23f), Vector3.one);
            b.Batch(m.Gold).Torus(Vector3.zero, 0.31f, 0.012f, 24, 5, m.BaseColor(m.Gold));
            b.Batch(m.Gold).Pop();
            End(b);
            Collider(b, x, z, yaw, 0.6f, 0.6f, 1.4f, "globe");
        }

        public static void BooksStack(Builder b, MaterialLibrary m, float x, float z)
        {
            Prop(b, x, z, 0f);
            Rng rng = new Rng((uint)(x * 17f + z * 89f + 300f));
            float y = 0.03f;
            for (int i = 0; i < 5; i++)
            {
                float h = rng.Range(0.03f, 0.06f);
                float w = rng.Range(0.22f, 0.34f);
                float d = rng.Range(0.16f, 0.24f);
                Material book = m.BookRed;
                int pick = rng.Range(0, 5);
                book = pick == 0 ? m.BookRed : pick == 1 ? m.BookGreen : pick == 2 ? m.BookBlue : pick == 3 ? m.BookBrown : m.BookCream;
                Box(b, book, rng.Range(-0.02f, 0.02f), y + h * 0.5f, rng.Range(-0.02f, 0.02f), w, h, d);
                y += h;
            }
            End(b);
        }

        public static void Candelabra(Builder b, MaterialLibrary m, float x, float y, float z, float scale)
        {
            b.Batch(m.Brass).Push(new Vector3(x, y, z), Quaternion.identity, Vector3.one);
            b.Batch(m.Brass).Cylinder(Vector3.zero, 0.05f * scale, 0.09f * scale, 0.04f * scale, 10, 1f, m.BaseColor(m.Brass));
            b.Batch(m.Brass).Cylinder(new Vector3(0f, 0.18f * scale, 0f), 0.014f * scale, 0.018f * scale, 0.34f * scale, 8, 1f, m.BaseColor(m.Brass));
            for (int i = -1; i <= 1; i++)
            {
                b.Batch(m.Brass).CylinderBetween(new Vector3(0f, 0.32f * scale, 0f), new Vector3(i * 0.18f * scale, 0.4f * scale, 0f), 0.01f * scale, 0.008f * scale, 6, 1f, m.BaseColor(m.Brass));
                b.Batch(m.Candle).Cylinder(new Vector3(i * 0.18f * scale, 0.48f * scale, 0f), 0.016f * scale, 0.016f * scale, 0.16f * scale, 8, 1f, m.BaseColor(m.Candle));
                b.Batch(m.Flame).Sphere(new Vector3(i * 0.18f * scale, 0.58f * scale, 0f), 0.025f * scale, 6, 5, m.BaseColor(m.Flame));
            }
            b.Batch(m.Brass).Pop();
        }

        public static void Gramophone(Builder b, MaterialLibrary m, float x, float z, float yaw)
        {
            Prop(b, x, z, yaw);
            RBox(b, m.WoodWalnut, 0f, 0.45f, 0f, 0.62f, 0.9f, 0.5f, 0.028f, 1.2f);
            RBox(b, m.WoodBlack, 0f, 0.94f, 0f, 0.64f, 0.08f, 0.52f, 0.016f);
            b.Batch(m.Brass).Push(new Vector3(0f, 1.12f, -0.1f), Quaternion.Euler(-25f, 0f, 0f), Vector3.one);
            b.Batch(m.Brass).Cone(Vector3.zero, 0.3f, 0.36f, 20, m.BaseColor(m.Brass));
            b.Batch(m.Brass).Pop();
            Cyl(b, m.Brass, 0.22f, 1.0f, 0.05f, 0.09f, 0.09f, 0.02f, 16);
            Box(b, m.Brass, 0.36f, 0.85f, 0f, 0.02f, 0.18f, 0.02f);
            End(b);
            Collider(b, x, z, yaw, 0.7f, 0.6f, 1.2f, "gramophone");
        }

        public static void Vase(Builder b, MaterialLibrary m, float x, float z, float y, Material mat, bool flowers)
        {
            Prop(b, x, z, 0f);
            float[] radii = { 0.09f, 0.13f, 0.15f, 0.12f, 0.07f, 0.08f, 0.1f };
            float y0 = y;
            for (int i = 0; i < radii.Length - 1; i++)
            {
                Cyl(b, mat, 0f, y0 + 0.04f, 0f, radii[i + 1], radii[i], 0.09f, 12);
                y0 += 0.085f;
            }
            if (flowers)
            {
                Rng rng = new Rng((uint)(x * 53f + z * 31f + 7f));
                for (int i = 0; i < 7; i++)
                {
                    float a = rng.Range(0f, MathX.Tau);
                    float h = rng.Range(0.25f, 0.55f);
                    float r = rng.Range(0.05f, 0.18f);
                    Vector3 p = new Vector3(Mathf.Cos(a) * r, y + 0.55f + h, Mathf.Sin(a) * r);
                    b.Batch(m.LeatherGreen).Push(new Vector3(0f, y + 0.6f, 0f), Quaternion.identity, Vector3.one);
                    b.Batch(m.LeatherGreen).CylinderBetween(Vector3.zero, p - new Vector3(0f, y + 0.6f, 0f), 0.004f, 0.003f, 4, 1f, m.BaseColor(m.LeatherGreen));
                    b.Batch(m.LeatherGreen).Pop();
                    b.Batch(m.BookRed).Push(p, Quaternion.identity, Vector3.one);
                    b.Batch(m.BookRed).Sphere(Vector3.zero, 0.055f, 8, 6, new Color(0.55f, 0.12f, 0.16f));
                    b.Batch(m.BookRed).Pop();
                }
            }
            End(b);
        }

        public static void Bench(Builder b, MaterialLibrary m, float x, float z, float yaw, Material fabric)
        {
            Prop(b, x, z, yaw);
            SoftBox(b, fabric, 0f, 0.46f, 0f, 1.3f, 0.14f, 0.45f, 0.04f);
            SoftBox(b, fabric, 0f, 0.8f, -0.2f, 1.3f, 0.5f, 0.1f, 0.035f);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Cyl(b, m.WoodWalnut, sx * 0.55f, 0.23f, sz * 0.16f, 0.03f, 0.021f, 0.46f, 8);
            End(b);
            Collider(b, x, z, yaw, 1.4f, 0.55f, 1.0f, "bench");
        }

        public static void UmbrellaStand(Builder b, MaterialLibrary m, float x, float z)
        {
            Prop(b, x, z, 0f);
            Cyl(b, m.Brass, 0f, 0.28f, 0f, 0.16f, 0.18f, 0.56f, 12, 1f);
            b.Batch(m.Brass).Push(new Vector3(0f, 0.56f, 0f), Quaternion.identity, Vector3.one);
            b.Batch(m.Brass).Torus(Vector3.zero, 0.16f, 0.012f, 16, 5, m.BaseColor(m.Brass));
            b.Batch(m.Brass).Pop();
            for (int i = 0; i < 3; i++)
            {
                b.Batch(m.BlackFabric).Push(new Vector3(-0.06f + i * 0.06f, 0.7f, 0.02f), Quaternion.Euler(0f, 0f, -8f + i * 8f), Vector3.one);
                b.Batch(m.BlackFabric).Cylinder(Vector3.zero, 0.02f, 0.015f, 1.0f, 6, 1f, m.BaseColor(m.BlackFabric));
                b.Batch(m.BlackFabric).Pop();
            }
            End(b);
            Collider(b, x, z, 0f, 0.4f, 0.4f, 1.1f, "stand");
        }

        public static void DoorPanel(Builder b, MaterialLibrary m, float x, float z, float width, float height, int variant)
        {
            Prop(b, x, z, 0f);
            RBox(b, m.WoodDark, 0f, height * 0.5f, 0f, width, height, 0.1f, 0.025f, 1.2f);
            for (int i = 0; i < 2; i++)
            {
                RBox(b, m.WoodWalnut, 0f, 0.65f + i * 1.1f, 0.06f, width * 0.72f, 0.8f, 0.02f, 0.01f, 1.2f);
                Box(b, m.Gold, 0f, 0.65f + i * 1.1f, 0.075f, width * 0.5f, 0.56f, 0.01f);
            }
            Cyl(b, m.Brass, variant == 0 ? width * 0.3f : -width * 0.3f, 1.5f, 0.09f, 0.02f, 0.02f, 0.16f, 8);
            End(b);
        }

        public static void WindowDressing(Builder b, MaterialLibrary m, float x, float y, float z, float yaw, float width, float height, Material curtain)
        {
            Prop(b, x, z, yaw);
            // deep night sky behind the glass so the windows read as windows, not voids
            MeshBuilder sky = b.Batch(m.NightSky);
            sky.Push(new Vector3(0f, y + height * 0.5f, -0.09f), Quaternion.identity, Vector3.one);
            VerticalPlane(sky, Vector3.zero, width + 0.12f, height + 0.12f, Color.white);
            sky.Pop();
            Box(b, m.WindowGlass, 0f, y + height * 0.5f, 0.04f, width, height, 0.02f);
            for (int i = -1; i <= 1; i++)
                Box(b, m.WoodDark, i * width / 3f, y + height * 0.5f, 0.065f, 0.045f, height, 0.045f);
            Box(b, m.WoodDark, 0f, y + height * 0.5f, 0.065f, width, 0.045f, 0.045f);
            Box(b, m.WoodDark, 0f, y + height * 0.32f, 0.065f, width, 0.03f, 0.03f);
            Box(b, m.WoodDark, 0f, y + height * 0.68f, 0.065f, width, 0.03f, 0.03f);
            Box(b, m.MarbleCream, 0f, y - 0.05f, 0.16f, width + 0.36f, 0.08f, 0.34f);
            // brass rod, finials and pelmet
            Box(b, m.Brass, 0f, y + height + 0.17f, 0.21f, width + 0.86f, 0.045f, 0.045f);
            for (int side = -1; side <= 1; side += 2)
                Sphere(b, m.Gold, side * (width * 0.5f + 0.45f), y + height + 0.17f, 0.21f, 0.06f, 8, 6);
            Box(b, curtain, 0f, y + height + 0.28f, 0.21f, width + 0.86f, 0.22f, 0.1f);
            Box(b, m.Gold, 0f, y + height + 0.165f, 0.27f, width + 0.86f, 0.02f, 0.022f);
            // gathered curtain panels with a tieback, plus a sheer inner layer
            for (int side = -1; side <= 1; side += 2)
            {
                float cx = side * (width * 0.5f + 0.18f);
                for (int i = 0; i < 5; i++)
                {
                    float fold = (i - 2) * 0.078f;
                    Cyl(b, curtain, cx + fold, y + height * 0.5f, 0.17f, 0.05f + Mathf.Abs(fold) * 0.25f, 0.078f, height, 6);
                }
                Cyl(b, m.Gold, cx, y + height * 0.42f, 0.17f, 0.105f, 0.105f, 0.06f, 10);
                Box(b, m.Sheer, side * (width * 0.5f - 0.13f), y + height * 0.5f, 0.11f, 0.26f, height - 0.08f, 0.012f);
            }
            End(b);
        }

        /// <summary>A shallow gold-framed wall recess for a bust or a vase.</summary>
        public static void WallNiche(Builder b, MaterialLibrary m, float x, float y, float z, float yaw, float width, float height)
        {
            Prop(b, x, z, yaw);
            Box(b, m.BlackFabric, 0f, y + height * 0.5f, -0.02f, width, height, 0.02f);
            Box(b, m.Gold, -width * 0.5f, y + height * 0.5f, 0.035f, 0.075f, height + 0.16f, 0.09f);
            Box(b, m.Gold, width * 0.5f, y + height * 0.5f, 0.035f, 0.075f, height + 0.16f, 0.09f);
            Box(b, m.Gold, 0f, y + height + 0.04f, 0.035f, width + 0.15f, 0.075f, 0.09f);
            Box(b, m.Gold, 0f, y - 0.04f, 0.05f, width + 0.18f, 0.08f, 0.13f);
            Box(b, m.Gold, 0f, y + height + 0.13f, 0.06f, 0.22f, 0.16f, 0.13f);
            Box(b, m.MarbleCream, 0f, y - 0.005f, 0.1f, width + 0.3f, 0.05f, 0.24f);
            End(b);
        }

        public static void Bust(Builder b, MaterialLibrary m, float x, float z, float yaw, float scale = 1f)
        {
            Prop(b, x, z, yaw);
            RBox(b, m.MarbleDark, 0f, 0.45f * scale, 0f, 0.38f * scale, 0.9f * scale, 0.38f * scale, 0.025f * scale);
            RBox(b, m.MarbleCream, 0f, 0.92f * scale, 0f, 0.44f * scale, 0.06f * scale, 0.44f * scale, 0.015f * scale);
            b.Batch(m.WhiteStatue).Push(new Vector3(0f, 1.08f * scale, 0f), Quaternion.identity, new Vector3(0.34f, 0.2f, 0.22f) * scale);
            b.Batch(m.WhiteStatue).Sphere(Vector3.zero, 0.5f, 12, 8, m.BaseColor(m.WhiteStatue));
            b.Batch(m.WhiteStatue).Pop();
            Cyl(b, m.WhiteStatue, 0f, 1.18f * scale, 0f, 0.055f * scale, 0.065f * scale, 0.12f * scale, 10);
            Sphere(b, m.WhiteStatue, 0f, 1.33f * scale, 0.008f * scale, 0.115f * scale, 14, 10);
            Sphere(b, m.WhiteStatue, 0f, 1.39f * scale, -0.01f * scale, 0.105f * scale, 12, 8);
            End(b);
            Collider(b, x, z, yaw, 0.6f * scale, 0.6f * scale, 1.5f * scale, "bust");
        }

        public static void Sign(Builder b, MaterialLibrary m, float x, float z, string text)
        {
            Prop(b, x, z, 0f);
            RBox(b, m.WoodDark, 0f, 0.9f, 0f, 0.7f, 0.4f, 0.04f, 0.015f);
            Box(b, m.Gold, 0f, 0.9f, 0.025f, 0.62f, 0.32f, 0.01f);
            RBox(b, m.WoodDark, 0f, 0.35f, 0f, 0.06f, 0.7f, 0.06f, 0.012f);
            End(b);
        }
    }

    public class BalloonAnim : MonoBehaviour
    {
        public float BaseY;
        public float Phase;

        private void Update()
        {
            float t = Time.time;
            transform.position = new Vector3(transform.position.x, BaseY + Mathf.Sin(t * 0.55f + Phase) * 0.06f, transform.position.z);
            transform.rotation = Quaternion.Euler(0f, Mathf.Sin(t * 0.2f + Phase) * 3f, 0f);
        }
    }
}
